using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace AuroraTweaks.Tests;

// ---------------------------------------------------------------- test tweaks

internal sealed class RegistryDwordTweak : BaseOptimization
{
    public const string KeyPath = @"Software\AuroraTweaksTests\Engine";
    public const string ValueName = "DwordValue";
    public const int NewValue = 42;

    public override string Key => "test.engine.registry-dword";
    public override string Name => "Test registry DWORD";
    public override string ShortDescription => "Sets one test DWORD for engine tests.";
    public override string Details => "HKCU\\Software\\AuroraTweaksTests\\Engine\\DwordValue = 42 (DWORD)";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Test"];

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, KeyPath, ValueName, NewValue, ct);
}

internal sealed class TwoStepOrderTweak : BaseOptimization
{
    public const string KeyPath = @"Software\AuroraTweaksTests\Engine";
    public const string ValueName = "OrderValue";

    public override string Key => "test.engine.two-step-order";
    public override string Name => "Test two-step order";
    public override string ShortDescription => "Writes the same value twice to verify reverse revert order.";
    public override string Details => "HKCU\\Software\\AuroraTweaksTests\\Engine\\OrderValue = 11 then 22 (DWORD)";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, KeyPath, ValueName, 11, ct);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, KeyPath, ValueName, 22, ct);
    }
}

internal sealed class FailingAfterWriteTweak : BaseOptimization
{
    public const string KeyPath = @"Software\AuroraTweaksTests\Engine";
    public const string ValueName = "FailValue";

    public override string Key => "test.engine.fail-after-write";
    public override string Name => "Test failing tweak";
    public override string ShortDescription => "Writes a value and then throws to test rollback.";
    public override string Details => "HKCU\\Software\\AuroraTweaksTests\\Engine\\FailValue = 99 (DWORD), then fails";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, KeyPath, ValueName, 99, ct);
        throw new InvalidOperationException("deliberate failure after the first write");
    }
}

internal sealed class RiskyRegistryTweak : BaseOptimization
{
    public override string Key => "test.engine.risky";
    public override string Name => "Test risky tweak";
    public override string ShortDescription => "A risky tweak used to test the confirmation gate.";
    public override string Details => "HKCU\\Software\\AuroraTweaksTests\\Engine\\RiskyValue = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Risky;
    public override string? RiskNote => "Test-only risk note.";

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, "RiskyValue", 1, ct);
}

internal sealed class UnsupportedConditionTweak : BaseOptimization
{
    public override string Key => "test.engine.unsupported-condition";
    public override string Name => "Test unsupported condition";
    public override string ShortDescription => "Never applicable; tests skip behavior.";
    public override string Details => "HKCU\\Software\\AuroraTweaksTests\\Engine\\NeverWritten = 1 (DWORD)";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override TweakCondition? Condition => TweakCondition.When("Host is never supported in this test.", _ => false);

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, "NeverWritten", 1, ct);
}

internal sealed class ShellUndoTweak : BaseOptimization
{
    public override string Key => "test.engine.shell-undo";
    public override string Name => "Test shell undo";
    public override string ShortDescription => "Runs a fake shell command with an undo command.";
    public override string Details => "shell: apply-marker; undo: undo-marker";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
        => ctx.RunShellWithUndoAsync("apply-marker", "undo-marker", 30, ct);
}

internal sealed class ShellUndoTweakB : BaseOptimization
{
    public override string Key => "test.engine.shell-undo-b";
    public override string Name => "Test shell undo B";
    public override string ShortDescription => "Second fake shell command used to verify revert-all order.";
    public override string Details => "shell: apply-marker-b; undo: undo-marker-b";
    public override TweakCategory Category => TweakCategory.UserExperience;
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
        => ctx.RunShellWithUndoAsync("apply-marker-b", "undo-marker-b", 30, ct);
}

internal sealed class ServiceStartupTestTweak : BaseOptimization
{
    public override string Key => "test.engine.service";
    public override string Name => "Test service startup";
    public override string ShortDescription => "Disables DiagTrack and restores its startup type.";
    public override string Details => "Service DiagTrack: startup type -> Disabled";
    public override TweakCategory Category => TweakCategory.Services;
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetServiceStartupAsync("DiagTrack", ServiceStartupType.Disabled, ct);
}

internal sealed class ScheduledTaskTestTweak : BaseOptimization
{
    public const string TaskPath = @"\Microsoft\Windows\Application Experience\";
    public const string TaskName = "Microsoft Compatibility Appraiser";

    public override string Key => "test.engine.scheduled-task";
    public override string Name => "Test scheduled task";
    public override string ShortDescription => "Disables one scheduled task and re-enables it on revert.";
    public override string Details => @"Task \Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser -> disabled";
    public override TweakCategory Category => TweakCategory.ScheduledTasks;
    public override RiskLevel Risk => RiskLevel.Safe;

    protected override Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct) =>
        ctx.SetScheduledTaskAsync(TaskPath, TaskName, enabled: false, ct);
}

// ---------------------------------------------------------------- tests

public sealed class EngineBehaviorTests
{
    private static int CheckpointCalls(TestHost host) =>
        host.Shell.Commands.Count(c => c.Contains("Checkpoint-Computer", StringComparison.OrdinalIgnoreCase));

    [Fact]
    public async Task Apply_writes_registry_and_creates_revert_json_then_revert_restores_exact_value()
    {
        using var host = new TestHost(tweaks: [new RegistryDwordTweak()]);
        var tweak = host.Engine.Tweaks.Single();

        host.RegistryBackend.SetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName, 7, RegistryValueKind.DWord);

        var result = await host.Engine.ApplyAsync(tweak);
        Assert.True(result.Success, result.Message);
        Assert.Equal(RegistryDwordTweak.NewValue, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName).Value);

        var revertFile = Path.Combine(host.Paths.Reverts, tweak.Id + ".json");
        Assert.True(File.Exists(revertFile), "Revert JSON was not written.");
        var json = await File.ReadAllTextAsync(revertFile);
        Assert.Contains("\"Existed\": true", json);
        Assert.Contains("\"Value\": \"7\"", json);

        var record = await host.Runtime.Reverts.GetAsync(tweak.Id);
        Assert.NotNull(record);
        Assert.Single(record!.Steps);
        Assert.Equal(RevertStepKind.RegistryValue, record.Steps[0].Kind);
        Assert.Equal("HKCU", record.Steps[0].Hive);
        Assert.Equal("7", record.Steps[0].Value);
        Assert.True((await host.Engine.GetStateAsync(tweak)).IsApplied);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.Equal(7, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName).Value);
        Assert.False(File.Exists(revertFile), "Revert JSON should be removed after a successful revert.");
        Assert.False((await host.Engine.GetStateAsync(tweak)).IsApplied);
    }

    [Fact]
    public async Task Revert_deletes_values_that_did_not_exist_before_apply()
    {
        using var host = new TestHost(tweaks: [new RegistryDwordTweak()]);
        var tweak = host.Engine.Tweaks.Single();
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName).Exists);

        Assert.True((await host.Engine.ApplyAsync(tweak)).Success);
        Assert.True(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName).Exists);

        Assert.True((await host.Engine.RevertAsync(tweak)).Success);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName).Exists);
    }

    [Fact]
    public async Task Multi_step_tweak_reverts_in_reverse_order_and_restores_both_states()
    {
        using var host = new TestHost(tweaks: [new TwoStepOrderTweak()]);
        var tweak = host.Engine.Tweaks.Single();
        host.RegistryBackend.SetValue(RegistryHive.CurrentUser, TwoStepOrderTweak.KeyPath, TwoStepOrderTweak.ValueName, 5, RegistryValueKind.DWord);

        Assert.True((await host.Engine.ApplyAsync(tweak)).Success);
        Assert.Equal(22, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, TwoStepOrderTweak.KeyPath, TwoStepOrderTweak.ValueName).Value);
        var record = await host.Runtime.Reverts.GetAsync(tweak.Id);
        Assert.Equal(2, record!.Steps.Count);

        Assert.True((await host.Engine.RevertAsync(tweak)).Success);
        // Reverse order: step 2 restores 11, then step 1 restores the original 5. Forward order would leave 11.
        Assert.Equal(5, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, TwoStepOrderTweak.KeyPath, TwoStepOrderTweak.ValueName).Value);
    }

    [Fact]
    public async Task Revert_all_restores_newest_first_and_removes_every_record()
    {
        using var host = new TestHost(tweaks: [new ShellUndoTweak(), new ShellUndoTweakB()]);
        var first = host.Engine.Tweaks.Single(t => t.Key == "test.engine.shell-undo");
        var second = host.Engine.Tweaks.Single(t => t.Key == "test.engine.shell-undo-b");

        Assert.True((await host.Engine.ApplyAsync(first)).Success);
        Assert.True((await host.Engine.ApplyAsync(second)).Success);

        // Make the ordering deterministic regardless of clock resolution.
        var firstRecord = (await host.Runtime.Reverts.GetAsync(first.Id))!;
        var secondRecord = (await host.Runtime.Reverts.GetAsync(second.Id))!;
        firstRecord.AppliedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5);
        secondRecord.AppliedAtUtc = DateTimeOffset.UtcNow;
        await host.Runtime.Reverts.SaveAsync(firstRecord);
        await host.Runtime.Reverts.SaveAsync(secondRecord);

        var result = await host.Engine.RevertAllAsync();

        Assert.Equal(2, result.Attempted);
        Assert.Equal(2, result.Reverted);
        Assert.Equal(0, result.Failed);
        Assert.Empty(result.Errors);
        Assert.Empty(await host.Runtime.Reverts.GetAllAsync());

        var undoB = host.Shell.Commands.ToList().IndexOf("undo-marker-b");
        var undoA = host.Shell.Commands.ToList().IndexOf("undo-marker");
        Assert.True(undoB >= 0, "Undo for the second tweak did not run.");
        Assert.True(undoA >= 0, "Undo for the first tweak did not run.");
        Assert.True(undoB < undoA, "Revert All should revert the newest record first.");
    }

    [Fact]
    public async Task Risky_tweak_is_refused_without_confirmation_and_allowed_with_it()
    {
        using var host = new TestHost(tweaks: [new RiskyRegistryTweak()]);
        var tweak = host.Engine.Tweaks.Single();

        var refused = await host.Engine.ApplyAsync(tweak);
        Assert.False(refused.Success);
        Assert.False(refused.Skipped);
        Assert.Contains("Risky", refused.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, "RiskyValue").Exists);
        Assert.Empty(await host.Runtime.Reverts.GetAllAsync());
        Assert.Equal(0, CheckpointCalls(host));

        var allowed = await host.Engine.ApplyAsync(tweak, confirmRisky: true);
        Assert.True(allowed.Success, allowed.Message);
        Assert.Equal(1, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, "RiskyValue").Value);
    }

    [Fact]
    public async Task Unsupported_condition_skips_the_tweak_without_writing()
    {
        using var host = new TestHost(tweaks: [new UnsupportedConditionTweak()]);
        var tweak = host.Engine.Tweaks.Single();

        var state = await host.Engine.GetStateAsync(tweak);
        Assert.False(state.IsApplied);
        Assert.False(state.IsSupported);

        var result = await host.Engine.ApplyAsync(tweak);
        Assert.False(result.Success);
        Assert.True(result.Skipped);
        Assert.Contains("Not applicable", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, "NeverWritten").Exists);
        Assert.Empty(await host.Runtime.Reverts.GetAllAsync());
    }

    [Fact]
    public async Task Restore_point_is_attempted_once_per_session()
    {
        using var host = new TestHost(tweaks: [new RegistryDwordTweak(), new TwoStepOrderTweak()]);
        var first = host.Engine.Tweaks.Single(t => t.Key == "test.engine.registry-dword");
        var second = host.Engine.Tweaks.Single(t => t.Key == "test.engine.two-step-order");

        Assert.True((await host.Engine.ApplyAsync(first)).Success);
        Assert.True((await host.Engine.ApplyAsync(second)).Success);
        Assert.NotNull(host.Runtime.RestorePoints.SessionOutcome);

        if (OperatingSystem.IsWindows())
        {
            // The real Checkpoint-Computer command is sent to powershell.exe through the fake shell.
            Assert.Equal(1, CheckpointCalls(host));
        }
        else
        {
            // RestorePointService only invokes the shell on Windows. On this host the once-per-session
            // guard is observable through the single fallback backup batch.
            Assert.Equal(0, CheckpointCalls(host));
            Assert.Single(Directory.GetDirectories(host.Paths.Backups, "restorepoint-fallback-*"));
        }
    }

    [Fact]
    public async Task Failed_restore_point_uses_registry_backup_fallback_message_and_folder()
    {
        using var host = new TestHost(checkpointSucceeds: false, tweaks: [new RegistryDwordTweak()]);
        var tweak = host.Engine.Tweaks.Single();

        var result = await host.Engine.ApplyAsync(tweak);

        Assert.True(result.Success, result.Message);
        Assert.Contains("Daily restore point limit reached — registry backup created instead.", result.Message);
        var fallbackDirs = Directory.GetDirectories(host.Paths.Backups, "restorepoint-fallback-*");
        Assert.NotEmpty(fallbackDirs);
        Assert.Equal(RegistryDwordTweak.NewValue, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, RegistryDwordTweak.KeyPath, RegistryDwordTweak.ValueName).Value);
        Assert.NotNull(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Failing_tweak_rolls_back_partial_changes_and_leaves_no_record()
    {
        using var host = new TestHost(tweaks: [new FailingAfterWriteTweak()]);
        var tweak = host.Engine.Tweaks.Single();
        host.RegistryBackend.SetValue(RegistryHive.CurrentUser, FailingAfterWriteTweak.KeyPath, FailingAfterWriteTweak.ValueName, 5, RegistryValueKind.DWord);

        var result = await host.Engine.ApplyAsync(tweak);

        Assert.False(result.Success);
        Assert.Contains("deliberate failure", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(5, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, FailingAfterWriteTweak.KeyPath, FailingAfterWriteTweak.ValueName).Value);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
        Assert.False(File.Exists(Path.Combine(host.Paths.Reverts, tweak.Id + ".json")));
        Assert.False((await host.Engine.GetStateAsync(tweak)).IsApplied);
    }

    [Fact]
    public async Task Service_startup_tweak_records_and_restores_original_startup_type()
    {
        using var host = new TestHost(tweaks: [new ServiceStartupTestTweak()]);
        host.Services.Startups["DiagTrack"] = ServiceStartupType.Automatic;
        var tweak = host.Engine.Tweaks.Single();

        Assert.True((await host.Engine.ApplyAsync(tweak)).Success);
        Assert.Equal(ServiceStartupType.Disabled, host.Services.Startups["DiagTrack"]);
        var record = await host.Runtime.Reverts.GetAsync(tweak.Id);
        Assert.Equal(RevertStepKind.ServiceStartup, Assert.Single(record!.Steps).Kind);
        Assert.Equal("Automatic", record.Steps[0].Value);

        Assert.True((await host.Engine.RevertAsync(tweak)).Success);
        Assert.Equal(ServiceStartupType.Automatic, host.Services.Startups["DiagTrack"]);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Scheduled_task_tweak_disables_and_re_enables_the_task()
    {
        using var host = new TestHost(tweaks: [new ScheduledTaskTestTweak()]);
        var taskKey = AuroraTweaks.Core.Providers.ScheduledTaskService.Combine(ScheduledTaskTestTweak.TaskPath, ScheduledTaskTestTweak.TaskName);
        host.Tasks.Tasks[taskKey] = true;
        var tweak = host.Engine.Tweaks.Single();

        Assert.True((await host.Engine.ApplyAsync(tweak)).Success);
        Assert.False(host.Tasks.Tasks[taskKey]);
        var record = await host.Runtime.Reverts.GetAsync(tweak.Id);
        Assert.Equal(RevertStepKind.ScheduledTask, Assert.Single(record!.Steps).Kind);

        Assert.True((await host.Engine.RevertAsync(tweak)).Success);
        Assert.True(host.Tasks.Tasks[taskKey]);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Shell_tweak_runs_its_apply_and_undo_commands()
    {
        using var host = new TestHost(tweaks: [new ShellUndoTweak()]);
        var tweak = host.Engine.Tweaks.Single();

        Assert.True((await host.Engine.ApplyAsync(tweak)).Success);
        Assert.Contains("apply-marker", host.Shell.Commands);

        Assert.True((await host.Engine.RevertAsync(tweak)).Success);
        Assert.Contains("undo-marker", host.Shell.Commands);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Change_log_records_apply_and_revert_actions()
    {
        using var host = new TestHost(tweaks: [new RegistryDwordTweak()]);
        var tweak = host.Engine.Tweaks.Single();

        Assert.True((await host.Engine.ApplyAsync(tweak)).Success);
        Assert.True((await host.Engine.RevertAsync(tweak)).Success);

        var log = await host.Engine.GetRecentChangesAsync(10);
        Assert.Contains(log, e => e.Action == "Applied" && e.Success && e.TweakKey == tweak.Key && e.TweakName == tweak.Name);
        Assert.Contains(log, e => e.Action == "Reverted" && e.Success && e.TweakKey == tweak.Key && e.TweakName == tweak.Name);
    }
}
