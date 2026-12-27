using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Core.Services;
using Microsoft.Win32;

namespace AuroraTweaks.Tests;

/// <summary>Integration checks for real catalog tweaks that use the fake providers.</summary>
public sealed class PowerAndDebloatTests
{
    private const string AuroraKey = "power.aurora-powerplan";
    private const string ServiceKey = "svc.diagtrack.disabled";
    private const string TaskKey = "task.appraiser.disabled";
    private const string DebloatKey = "debloat.xbox-app";
    private const string PerformanceKey = "perf.disable-game-dvr";

    private static AuroraTweaks.Core.Abstractions.IOptimization Find(string key)
    {
        var tweaks = TweakDiscovery.DiscoverAll().Where(t => t.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Single(tweaks);
        return tweaks[0];
    }

    private static Guid NewId(string dataKey, RevertRecord record)
    {
        Assert.True(record.Data.TryGetValue(dataKey, out var text), $"Revert data is missing '{dataKey}'.");
        return Guid.Parse(text!);
    }

    [Fact]
    public async Task Aurora_PowerPlan_installs_activates_tunes_and_reverts_to_previous_plan()
    {
        using var host = new TestHost(tweaks: [Find(AuroraKey)]);
        var tweak = host.Engine.Tweaks.Single();
        var previous = host.Power.ActiveId;
        Assert.Equal(PowerSettingGuids.Balanced, previous);

        var apply = await host.Engine.ApplyAsync(tweak);
        Assert.True(apply.Success, apply.Message);
        Assert.Equal(PowerSettingGuids.Balanced, previous);
        Assert.NotEqual(previous, host.Power.ActiveId);

        var record = await host.Runtime.Reverts.GetAsync(tweak.Id);
        Assert.NotNull(record);
        Assert.Equal(previous.ToString("D"), record!.Data["previousPlan"]);
        var auroraId = NewId("auroraPlan", record);

        var active = await host.Power.GetActiveAsync();
        Assert.NotNull(active);
        Assert.Equal("Aurora PowerPlan", active!.Name);
        Assert.Equal(auroraId, active.Id);
        Assert.True(host.Power.Plans.ContainsKey(auroraId));
        Assert.Equal("Aurora PowerPlan", host.Power.Plans[auroraId]);
        Assert.Equal(1, host.Power.DuplicateCount);

        Assert.Equal((100, 5), host.Power.Values[(auroraId, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.ProcessorMinState)]);
        Assert.Equal((0, 0), host.Power.Values[(auroraId, PowerSettingGuids.ProcessorSubgroup, PowerSettingGuids.CoreParkingMin)]);
        Assert.Equal((0, 0), host.Power.Values[(auroraId, PowerSettingGuids.UsbSubgroup, PowerSettingGuids.UsbSelectiveSuspend)]);
        Assert.Equal((0, 20), host.Power.Values[(auroraId, PowerSettingGuids.DiskSubgroup, PowerSettingGuids.DiskSleep)]);
        Assert.Equal((0, 0), host.Power.Values[(auroraId, PowerSettingGuids.PcieSubgroup, PowerSettingGuids.PcieAspm)]);
        Assert.Equal((0, 0), host.Power.Values[(auroraId, PowerSettingGuids.SleepSubgroup, PowerSettingGuids.WakeTimers)]);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.Equal(previous, host.Power.ActiveId);
        Assert.False(host.Power.Plans.ContainsKey(auroraId), "Aurora PowerPlan should be deleted on revert.");
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Real_service_tweak_disables_diagtrack_and_restores_original_startup()
    {
        using var host = new TestHost(tweaks: [Find(ServiceKey)]);
        host.Services.Startups["DiagTrack"] = ServiceStartupType.Automatic;
        var tweak = host.Engine.Tweaks.Single();

        var apply = await host.Engine.ApplyAsync(tweak);
        Assert.True(apply.Success, apply.Message);
        Assert.Equal(ServiceStartupType.Disabled, host.Services.Startups["DiagTrack"]);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.Equal(ServiceStartupType.Automatic, host.Services.Startups["DiagTrack"]);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Real_scheduled_task_tweak_disables_appraiser_and_re_enables_it()
    {
        using var host = new TestHost(tweaks: [Find(TaskKey)]);
        var key = ScheduledTaskService.Combine(@"\Microsoft\Windows\Application Experience\", "Microsoft Compatibility Appraiser");
        host.Tasks.Tasks[key] = true;
        var tweak = host.Engine.Tweaks.Single();
        Assert.Equal(TweakCategory.ScheduledTasks, tweak.Category);

        var apply = await host.Engine.ApplyAsync(tweak);
        Assert.True(apply.Success, apply.Message);
        Assert.False(host.Tasks.Tasks[key]);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.True(host.Tasks.Tasks[key]);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    [Fact]
    public async Task Real_debloat_tweak_removes_xbox_app_and_re_registers_captured_manifest()
    {
        var root = Path.Combine(Path.GetTempPath(), "AuroraTweaksTests", Guid.NewGuid().ToString("N"));
        var paths = new AppPaths(root);
        var shell = new FakeShellService();
        var registry = new RegistryService(new InMemoryRegistryBackend());
        var appx = new RecordingAppxService();
        var runtime = new TweakRuntime(
            paths,
            registry,
            shell,
            new FakeServiceProcessService(),
            new FakeScheduledTaskService(),
            new FakePowerPlanService(),
            appx,
            new FakeNetworkService(),
            new JsonRevertStore(paths.Reverts),
            new BackupService(paths, shell),
            new SystemProfileService(registry, shell));
        TweakRuntime.Current = runtime;

        try
        {
            var tweak = Find(DebloatKey);
            Assert.Equal(TweakCategory.Debloat, tweak.Category);
            var engine = new TweakEngine(runtime, [tweak]);

            var apply = await engine.ApplyAsync(tweak);
            Assert.True(apply.Success, apply.Message);
            Assert.Contains("Microsoft.XboxApp", appx.RemovedInstalled);
            var record = await runtime.Reverts.GetAsync(tweak.Id);
            Assert.NotNull(record);
            Assert.Contains("Microsoft.XboxApp", record!.Data["manifests"]);
            Assert.Equal(0, appx.RestoreCallCount);

            var revert = await engine.RevertAsync(tweak);
            Assert.True(revert.Success, revert.Message);
            Assert.Equal(1, appx.RestoreCallCount);
            Assert.NotNull(appx.LastRestoredJson);
            Assert.Contains("Microsoft.XboxApp", appx.LastRestoredJson!);
            Assert.Null(await runtime.Reverts.GetAsync(tweak.Id));
        }
        finally
        {
            if (ReferenceEquals(TweakRuntime.Current, runtime)) TweakRuntime.Current = null;
            try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); } catch { /* best effort */ }
        }
    }

    [Fact]
    public async Task Real_performance_game_dvr_tweak_applies_registry_values_and_reverts_them()
    {
        using var host = new TestHost(tweaks: [Find(PerformanceKey)]);
        var tweak = host.Engine.Tweaks.Single();
        Assert.Equal(TweakCategory.Performance, tweak.Category);

        host.RegistryBackend.SetValue(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 1, RegistryValueKind.DWord);

        var apply = await host.Engine.ApplyAsync(tweak);
        Assert.True(apply.Success, apply.Message);
        Assert.Equal(0, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled").Value);
        Assert.Equal(0, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled").Value);
        Assert.Equal(0, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "HistoricalCaptureEnabled").Value);
        Assert.Equal(0, host.RegistryBackend.GetValue(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR").Value);
        Assert.True((await host.Engine.GetStateAsync(tweak)).IsApplied);

        var revert = await host.Engine.RevertAsync(tweak);
        Assert.True(revert.Success, revert.Message);
        Assert.Equal(1, host.RegistryBackend.GetValue(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled").Value);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled").Exists);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "HistoricalCaptureEnabled").Exists);
        Assert.False(host.RegistryBackend.GetValue(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR").Exists);
        Assert.Null(await host.Runtime.Reverts.GetAsync(tweak.Id));
    }

    private sealed class RecordingAppxService : FakeAppxService
    {
        public int RestoreCallCount { get; private set; }
        public string? LastRestoredJson { get; private set; }

        public override Task<bool> RestoreFromManifestsAsync(string manifestsJson, CancellationToken ct = default)
        {
            RestoreCallCount++;
            LastRestoredJson = manifestsJson;
            return base.RestoreFromManifestsAsync(manifestsJson, ct);
        }
    }
}
