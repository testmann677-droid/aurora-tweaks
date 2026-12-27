using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Engine;

public sealed record RevertExecutionResult(bool Success, IReadOnlyList<string> Errors)
{
    public static RevertExecutionResult Ok { get; } = new(true, []);
}

/// <summary>Replays recorded revert steps in reverse order. Every step type maps to one provider call.</summary>
public class RevertExecutor
{
    public virtual async Task<RevertExecutionResult> ExecuteStepsAsync(ApplyContext ctx, RevertRecord record, CancellationToken ct = default)
    {
        var errors = new List<string>();
        for (var i = record.Steps.Count - 1; i >= 0; i--)
        {
            ct.ThrowIfCancellationRequested();
            var step = record.Steps[i];
            try
            {
                await ExecuteStepAsync(ctx, step, ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                errors.Add($"{step.Describe()} ({ex.Message})");
            }
        }
        return new RevertExecutionResult(errors.Count == 0, errors);
    }

    protected virtual async Task ExecuteStepAsync(ApplyContext ctx, RevertStep step, CancellationToken ct)
    {
        switch (step.Kind)
        {
            case RevertStepKind.RegistryValue:
            {
                var hive = RegistryHiveNames.Parse(step.Hive ?? throw new InvalidOperationException("Registry step has no hive."));
                var name = step.Name ?? "";
                if (step.Existed)
                {
                    var (value, kind) = RegistryService.DeserializeValue(step.Value, step.ValueType);
                    ctx.Registry.SetValue(hive, step.Target, name, value, kind);
                }
                else
                {
                    ctx.Registry.DeleteValue(hive, step.Target, name);
                }
                break;
            }
            case RevertStepKind.ServiceStartup:
            {
                if (!DomainExtensions.TryParseServiceStartupType(step.Value, out var startup))
                    throw new InvalidOperationException($"Invalid original startup type '{step.Value}'.");
                var ok = await ctx.Services.SetStartupTypeAsync(step.Target, startup, ct).ConfigureAwait(false);
                if (!ok) throw new InvalidOperationException($"Could not restore service '{step.Target}'.");
                break;
            }
            case RevertStepKind.ScheduledTask:
            {
                if (!bool.TryParse(step.Value, out var enabled))
                    throw new InvalidOperationException($"Invalid original task state '{step.Value}'.");
                var ok = await ctx.Tasks.SetEnabledAsync(step.Target, step.Name ?? "", enabled, ct).ConfigureAwait(false);
                if (!ok) throw new InvalidOperationException($"Could not restore task '{step.Target}{step.Name}'.");
                break;
            }
            case RevertStepKind.ShellUndo:
            {
                if (string.IsNullOrWhiteSpace(step.UndoCommand))
                    throw new InvalidOperationException("Undo command is empty.");
                var result = await ctx.Shell.RunAsync(step.UndoCommand, 120, ct).ConfigureAwait(false);
                if (!result.Success)
                    throw new InvalidOperationException($"Undo command failed (exit {result.ExitCode}): {FirstLine(result.Combined)}");
                break;
            }
            case RevertStepKind.FileRestore:
            {
                if (string.IsNullOrWhiteSpace(step.BackupPath) || !File.Exists(step.BackupPath))
                    throw new InvalidOperationException($"Backup file '{step.BackupPath}' is missing.");
                var dir = Path.GetDirectoryName(step.Target);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.Copy(step.BackupPath, step.Target, overwrite: true);
                break;
            }
            case RevertStepKind.AppxReinstall:
            {
                var ok = await ctx.Appx.RestoreFromManifestsAsync(step.Target, ct).ConfigureAwait(false);
                if (!ok) throw new InvalidOperationException("Package manifest backup is missing or empty.");
                break;
            }
            default:
                throw new InvalidOperationException($"Unknown revert step kind {step.Kind}.");
        }
    }

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "no output";
        var line = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? text;
        return line.Length > 200 ? line[..200] + "…" : line.Trim();
    }
}
