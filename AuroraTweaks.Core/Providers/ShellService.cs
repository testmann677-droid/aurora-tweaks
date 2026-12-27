using AuroraTweaks.Core.Models;
using System.Diagnostics;
using System.Text;

namespace AuroraTweaks.Core.Providers;

/// <summary>Runs PowerShell (Windows) or bash (non-Windows, for tests only) and captures output.</summary>
public class ShellService
{
    public virtual async Task<ShellResult> RunAsync(string command, int timeoutSeconds = 120, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command))
            return new ShellResult(1, "", "Command is empty.");

        var (fileName, arguments) = BuildStartInfo(command);
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        try
        {
            using var process = new Process { StartInfo = psi };
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();
            process.OutputDataReceived += (_, e) => { if (e.Data is not null) stdout.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data is not null) stderr.AppendLine(e.Data); };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 1, 1800)));
            try
            {
                await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
                process.WaitForExit();
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                try { process.Kill(entireProcessTree: true); } catch { /* process already ended */ }
                return new ShellResult(-1, stdout.ToString().Trim(), stderr.ToString().Trim(), TimedOut: true);
            }

            return new ShellResult(process.ExitCode, stdout.ToString().Trim(), stderr.ToString().Trim());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new ShellResult(-1, "", ex.Message);
        }
    }

    private static (string FileName, string Arguments) BuildStartInfo(string command)
    {
        if (OperatingSystem.IsWindows())
        {
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(
                "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; " + command));
            return ("powershell.exe", $"-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}");
        }

        var escaped = command.Replace("\"", "\\\"");
        return ("/bin/bash", $"-c \"{escaped}\"");
    }
}
