using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Engine;

public sealed record RegistryExportResult(bool Success, bool KeyMissing, string? FilePath, string? Error = null);

/// <summary>Registry (.reg) and folder backups under %localappdata%\AuroraTweaks\Backups.</summary>
public class BackupService
{
    private readonly AppPaths _paths;
    private readonly ShellService _shell;

    public BackupService(AppPaths paths, ShellService? shell = null)
    {
        _paths = paths;
        _shell = shell ?? new ShellService();
        Directory.CreateDirectory(_paths.Backups);
    }

    /// <summary>Create a timestamped folder for one fallback backup batch.</summary>
    public virtual string CreateBatchDirectory()
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dir = Path.Combine(_paths.Backups, "restorepoint-fallback-" + stamp);
        var suffix = 1;
        while (Directory.Exists(dir))
        {
            dir = Path.Combine(_paths.Backups, $"restorepoint-fallback-{stamp}-{suffix++}");
        }
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>Export a registry key to a .reg file with reg.exe. A missing key is not an error.</summary>
    public virtual async Task<RegistryExportResult> ExportRegistryKeyAsync(RegistryHive hive, string subKeyPath, string batchDirectory, string tweakKey, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows())
            return new RegistryExportResult(false, false, null, "Registry export requires Windows.");

        var fullPath = $"{RegistryHiveNames.ToName(hive)}\\{subKeyPath.Trim().TrimStart('\\')}";
        var dir = Path.Combine(batchDirectory, SafeName(tweakKey));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, SafeName(fullPath) + ".reg");
        if (File.Exists(file)) return new RegistryExportResult(true, false, file);

        var result = await _shell.RunAsync($"reg.exe export \"{fullPath}\" \"{file}\" /y", 60, ct).ConfigureAwait(false);
        if (result.Success && File.Exists(file)) return new RegistryExportResult(true, false, file);

        // reg.exe reports a missing key on stderr. Treat that as "nothing to back up".
        if (result.StdErr.Contains("unable to find", StringComparison.OrdinalIgnoreCase) ||
            result.StdErr.Contains("cannot find", StringComparison.OrdinalIgnoreCase) ||
            result.StdErr.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return new RegistryExportResult(true, true, null);

        return new RegistryExportResult(false, false, null, string.IsNullOrWhiteSpace(result.Combined) ? "Registry export failed." : result.Combined.Trim());
    }

    /// <summary>List .reg files and batch folders that contain .reg files, newest first.</summary>
    public virtual Task<IReadOnlyList<BackupInfo>> ListAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<BackupInfo>>(() =>
        {
            var list = new List<BackupInfo>();
            if (!Directory.Exists(_paths.Backups)) return list;

            foreach (var dir in Directory.EnumerateDirectories(_paths.Backups))
            {
                var regFiles = Directory.EnumerateFiles(dir, "*.reg", SearchOption.AllDirectories).ToList();
                if (regFiles.Count == 0) continue;
                var info = new DirectoryInfo(dir);
                list.Add(new BackupInfo(dir, info.Name, info.CreationTimeUtc, true, regFiles.Sum(f => new FileInfo(f).Length)));
            }

            foreach (var file in Directory.EnumerateFiles(_paths.Backups, "*.reg"))
            {
                var info = new FileInfo(file);
                list.Add(new BackupInfo(file, info.Name, info.CreationTimeUtc, false, info.Length));
            }

            return list.OrderByDescending(b => b.Timestamp).ToList();
        }, ct);
    }

    /// <summary>Import a .reg file or every .reg file in a backup folder.</summary>
    public virtual async Task<ShellResult> RestoreBackupAsync(string path, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows())
            return new ShellResult(-1, "", "Backup restore requires Windows.");
        if (string.IsNullOrWhiteSpace(path) || (!File.Exists(path) && !Directory.Exists(path)))
            return new ShellResult(-1, "", "Backup path does not exist.");

        var files = File.Exists(path)
            ? (Path.GetExtension(path).Equals(".reg", StringComparison.OrdinalIgnoreCase) ? [path] : [])
            : Directory.EnumerateFiles(path, "*.reg", SearchOption.AllDirectories).ToList();
        if (files.Count == 0) return new ShellResult(-1, "", "No .reg files found in this backup.");

        var parts = files.Select(f => $"reg.exe import \"{f}\"").ToList();
        // Run every import so one failure does not hide the rest. Capture whether any import failed.
        var command = string.Join("; ", parts.Select(p => $"& {{ {p}; if ($LASTEXITCODE -ne 0) {{ $failed = $true }} }}")) + "; if ($failed) { exit 1 } else { exit 0 }";
        return await _shell.RunAsync(command, 180, ct).ConfigureAwait(false);
    }

    private static string SafeName(string text)
    {
        var chars = text.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_').ToArray();
        var name = new string(chars).Trim('_');
        if (name.Length > 100) name = name[^100..];
        return name.Length == 0 ? "backup" : name;
    }
}
