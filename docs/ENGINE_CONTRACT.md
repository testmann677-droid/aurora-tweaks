# Aurora Tweaks engine contract

Read this before you add tweaks, services, or pages.

## Projects

- `AuroraTweaks.Core` — `net10.0` library. Engine, providers, services, and the full tweak catalog.
- `AuroraTweaks` — WPF app (`net10.0-windows10.0.17763.0`, `UseWPF=true`, `EnableWindowsTargeting=true`), WPF-UI 4.1.0, MVVM.
- `AuroraTweaks.Tests` — xUnit tests (`net10.0`), references Core.
- `AuroraTweaks.Installer` — Inno Setup script and assets.

Build with `/tmp/dotnet/dotnet` (the SDK is not on PATH). On Linux only compilation and Core tests run.
During parallel work use an isolated artifacts folder so builds do not collide:

```
/tmp/dotnet/dotnet build AuroraTweaks.Core/AuroraTweaks.Core.csproj --artifacts-path /tmp/artifacts-<yourname>
```

## Tweaks

Every tweak is a public, non-abstract class in `AuroraTweaks.Core.Catalog` that extends `BaseOptimization`
and has a public parameterless constructor. `TweakDiscovery` finds it by reflection.
Do not register tweaks in a list.

```csharp
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;
using Microsoft.Win32;

namespace AuroraTweaks.Core.Catalog;

public sealed class DisableGameDvrTweak : BaseOptimization
{
    public override string Key => "perf.disable-game-dvr";             // unique, lowercase, stable
    public override string Name => "Disable Game DVR";
    public override string ShortDescription => "Stops Xbox Game DVR from recording game clips in the background.";
    public override string Details =>
        "HKCU\\System\\GameConfigStore\\GameDVR_Enabled = 0 (DWORD)\n" +
        "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\GameDVR\\AppCaptureEnabled = 0 (DWORD)";
    public override TweakCategory Category => TweakCategory.Performance;
    public override RiskLevel Risk => RiskLevel.Safe;
    public override IReadOnlyList<string> Tags => ["Gaming", "FPS", "Latency"];
    public override string? RiskNote => null;                           // REQUIRED for Risky, recommended for Moderate
    public override TweakCondition? Condition => null;                  // optional, see below

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0, ct);
        await ctx.SetRegistryDwordAsync(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, ct);
    }
}
```

Rules:

- `Key` must be unique. Use the prefixes from your assignment (`perf.`, `gpu.`, `net.`, etc.).
- `Details` must be non-empty and list the exact registry path/value, service name, task path/name, AppX name, or shell command.
- `RiskNote` must be non-empty for every `RiskLevel.Risky` tweak. It states the cost in plain English.
- `Tags` must contain at least one tag. Add `"Gaming"` to every tweak that belongs on the Gaming page (FPS/latency/input/GPU tweaks).
- Do not duplicate a tweak that another agent owns. Check existing files before adding.
- `ApplyCoreAsync` MUST make changes through the recording helpers so each change gets a revert step:
  - `await ctx.SetRegistryDwordAsync(hive, subKey, valueName, intValue, ct)`
  - `await ctx.SetRegistryQwordAsync(...)`, `SetRegistryStringAsync(...)`, `SetRegistryExpandStringAsync(...)`, `SetRegistryBinaryAsync(hive, subKey, name, byte[], ct)`
  - `await ctx.DeleteRegistryValueAsync(hive, subKey, valueName, ct)`
  - `await ctx.SetServiceStartupAsync("ServiceName", ServiceStartupType.Disabled, ct)`
  - `await ctx.SetScheduledTaskAsync(@"\Path\", "TaskName", enabled: false, ct)`
  - `await ctx.RunShellWithUndoAsync(applyCommand, undoCommand, timeoutSeconds, ct)` for a custom shell change
  - `await ctx.SetDataAsync("key", "value", ct)` + override `RevertCoreAsync` for fully custom changes.
- Registry paths are passed WITHOUT the hive: `@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"`.
  Use `RegistryHive.CurrentUser` / `RegistryHive.LocalMachine`.
- Read live values with `ctx.Registry.GetDword(hive, subKey, name)`, `GetString(...)`, `GetValue(...)`.
- To show live state, override:
  ```csharp
  protected override async Task<TweakState> ReadStateAsync(ApplyContext ctx, CancellationToken ct)
  {
      var applied = ctx.Registry.GetDword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled") == 0
                    && await ctx.Runtime.Reverts.ExistsAsync(Id, ct);
      return new TweakState(Id, applied, true, null, applied ? "Applied" : "Not applied");
  }
  ```
  The default implementation reports whether a revert record exists. Overriding is optional but good for high-value toggles.
- `TweakCondition` factories: `TweakCondition.NotX3D()`, `.GpuVendor("NVIDIA")`, `.WindowsBuildAtLeast(22621)`, `.DesktopOnly()`, `.MinRam(16)`. Unknown host data fails open.
- Never make a tweak with no revert path. If you cannot revert it, do not add it.
- Never set IFEO process priority to High or Realtime; use `Below Normal` (`5`) or `Normal` (`2`) only for game executables. (`CpuPriorityClass`: 1 = Idle, 2 = Normal, 3 = High, 4 = Realtime, 5 = Below Normal.)
- No TODO/placeholder code. No fake tweaks. Every tweak must map to a real Windows setting.
- For Fortnite/power/debloat custom classes extend `BaseOptimization` and override `RevertCoreAsync`; still save custom data with `ctx.SetDataAsync` before the custom change.

### Service/task helper behavior

`SetServiceStartupAsync` and `SetScheduledTaskAsync` throw when the service/task is missing. That is intentional:
the card shows a clear failure instead of claiming success. Use real names/paths on Windows 10/11.

### Categories and counts

| Category | Enum | Minimum |
|---|---|---|
| Performance / Latency / FPS | `Performance` | 35 |
| Network / Ping / QoS | `Network` | 25 |
| Power | `Power` | 15 |
| Debloat (AppX) | `Debloat` | 30 |
| Services | `Services` | 20 |
| Scheduled Tasks | `ScheduledTasks` | 10 |
| GPU | `Gpu` | 12 |
| Privacy / Telemetry / AI | `Privacy` | 15 |
| User Experience | `UserExperience` | 10 |
| Fortnite / game presets | `Fortnite` | 8 |

## Services for the UI

- `IPingWallService` (`AuroraTweaks.Core.Abstractions`, models in `Models/PingModels.cs`) is implemented by
  `AuroraTweaks.Core.Services.PingWallService`. Constructor signature: `PingWallService(NetworkService? network = null)`.
- `ISystemMonitor` (`Abstractions/ISystemMonitor.cs`) is implemented by
  `AuroraTweaks.Core.Services.SystemMonitorService`. Constructor signature:
  `SystemMonitorService(RegistryService registry, PowerPlanService power, ShellService? shell = null)`.
- The engine is `TweakEngine(TweakRuntime runtime, IEnumerable<IOptimization>? tweaks = null)`.
  `TweakRuntime.Current = runtime;` must be set before calling tweaks.
- Snackbar messages come from `ApplyResult.Message` (for example `"Disable Game DVR applied. Daily restore point limit reached — registry backup created instead."`).

## Test runtime

Tests use `InMemoryRegistryBackend : IRegistryBackend`, subclasses of `ShellService` / `ServiceProcessService` /
`ScheduledTaskService` / `PowerPlanService` / `AppxService` for fakes, `AppPaths` with a temp folder, and
`TweakRuntime`. Set `TweakRuntime.Current = runtime`. Every test must use its own temp folder and clean it up.

## Status bar / palette (UI)

Palette: `#0A0A0A` background, `#141414` card, `#1C1C1C` elevated, `#2A2A2A` border, `#262626` hover,
`#FFFFFF` primary text, `#A0A0A0` secondary, `#6E6E6E` muted. No blue/colored accent. Risk markers:
Safe = white dot, Moderate = gray dot, Risky = outlined white ring + `RISKY` label.
