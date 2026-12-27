using System.Xml.Linq;

namespace AuroraTweaks.Core.Providers;

/// <summary>Reads and toggles scheduled tasks using schtasks.exe with XML output (locale independent).</summary>
public class ScheduledTaskService
{
    private readonly ShellService _shell;

    public ScheduledTaskService(ShellService? shell = null) => _shell = shell ?? new ShellService();

    /// <summary>Returns null when the task does not exist.</summary>
    public virtual async Task<bool?> GetEnabledAsync(string taskPath, string taskName, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var fullName = Combine(taskPath, taskName);
        var result = await _shell.RunAsync($"schtasks.exe /Query /TN \"{Escape(fullName)}\" /XML", 30, ct).ConfigureAwait(false);
        if (!result.Success || string.IsNullOrWhiteSpace(result.StdOut)) return null;
        try
        {
            var xml = XDocument.Parse(result.StdOut);
            var enabled = xml.Descendants().FirstOrDefault(e => e.Name.LocalName == "Enabled")?.Value;
            return !string.Equals(enabled?.Trim(), "false", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return null;
        }
    }

    public virtual async Task<bool> SetEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var fullName = Combine(taskPath, taskName);
        var flag = enabled ? "/ENABLE" : "/DISABLE";
        var result = await _shell.RunAsync($"schtasks.exe /Change /TN \"{Escape(fullName)}\" {flag}", 30, ct).ConfigureAwait(false);
        return result.Success;
    }

    public static string Combine(string taskPath, string taskName)
    {
        var path = string.IsNullOrWhiteSpace(taskPath) ? "\\" : taskPath.Trim();
        if (!path.StartsWith('\\')) path = "\\" + path;
        if (!path.EndsWith('\\')) path += "\\";
        return path + taskName.Trim();
    }

    private static string Escape(string text) => text.Replace("\"", "\\\"");
}
