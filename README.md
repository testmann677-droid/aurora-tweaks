# Aurora Tweaks

**Tune. Debloat. Dominate.**

Aurora Tweaks is a Windows 10/11 tweaking panel built with WPF on .NET 10. It has a dark, sidebar-driven
interface, live dashboard statistics, a Ping Wall, a revertible tweak engine, an Aurora PowerPlan, and a
catalog of **252 tweaks** discovered by reflection.

The interface uses a strict black, dark-gray, and white palette. No colored accent is shipped.


## Download the installer

[Download AuroraTweaks-Setup.exe](https://github.com/testmann677-droid/aurora-tweaks/releases/latest/download/AuroraTweaks-Setup.exe) · [SHA256SUMS.txt](https://github.com/testmann677-droid/aurora-tweaks/releases/latest/download/SHA256SUMS.txt)

The installer is built by GitHub Actions on a Windows runner with Inno Setup 6.7+ from the source in this repository. Each push to `main` rebuilds and replaces the `v1.0.0` release assets. Download the files from the latest release page:

- `AuroraTweaks-Setup.exe` — x64 installer for Windows 10 (1809 or newer) and Windows 11.
- `SHA256SUMS.txt` — SHA-256 checksum of the installer.

The installer is not code-signed, so Windows SmartScreen may show a warning. Check the checksum before you run it. To verify in PowerShell:

```powershell
Get-FileHash .\AuroraTweaks-Setup.exe -Algorithm SHA256
```

Workflow: [`.github/workflows/build-installer.yml`](.github/workflows/build-installer.yml) runs the 41 tests, publishes the app for `win-x64`, compiles `AuroraTweaks.iss`, and uploads the installer and checksum to the release. The installer itself has not been run on Windows from this workspace; the CI run compiles it and checks that `AuroraTweaks-Setup.exe` exists.

## Pages

| Page | What it does |
|---|---|
| **Dashboard** | Live CPU, RAM, GPU, disk, network and ping readouts with canvas graphs; active power plan; applied tweak count; pending-reboot indicator; onboarding checklist; recent changes; restore point and Revert All quick actions. |
| **Optimize** | All 252 tweaks as cards. Search, category chips, risk filter, tag filter. Each card shows name, description, risk marker, tags, live state, expandable exact Details, and Apply/Revert. |
| **Gaming** | Every tweak tagged `Gaming` (92 tweaks): FPS, latency, input, timers, GPU, power, network, and Fortnite items. |
| **Network** | Ping Wall (gateway, 1.1.1.1, 8.8.8.8, and a user host) with live RTT, jitter, p95, loss, graph, and a bufferbloat-under-load test with an A/B/C/D grade. Below it: 34 network tweaks and a collapsible adapter advanced-properties editor (read properties, edit the value, apply, refresh). |
| **Power** | Aurora PowerPlan install/activate/revert plus hibernation, Fast Startup, USB suspend, processor state, core parking, disk sleep, PCIe ASPM, wake timers, and timeouts. |
| **Debloat** | 53 debloat tweaks, 36 service tweaks, 19 scheduled-task tweaks, and an installed AppX package checklist. Microsoft Store, WinGet, runtime libraries, and shell components are protected from the checklist. Checklist removals go through the engine, get a revert record, and are covered by Revert All. |
| **Tools** | Create a restore point, list and restore backups, Revert All, export a JSON system report, run a synthetic CPU/memory benchmark, and run a ping test. |
| **Settings** | Dark-only theme, language preference, backup and revert folder paths, reset settings to defaults. The UI ships in English; the selected language is saved. |

A separate Inno Setup installer project provides a dark wizard, installs to `{autopf}\Aurora Tweaks`,
offers Desktop and Start Menu shortcuts, and can launch the app after install. See [Installer](#installer).

## Palette

| Token | Value |
|---|---|
| Deep background | `#0A0A0A` |
| Panel / card | `#141414` |
| Elevated surface | `#1C1C1C` |
| Border | `#2A2A2A` |
| Hover | `#262626` |
| Primary text | `#FFFFFF` |
| Secondary text | `#A0A0A0` |
| Muted text | `#6E6E6E` |
| Selected | `#FFFFFF` text on `#2A2A2A`, or a 1px `#FFFFFF` border |

Risk markers stay readable without color: Safe = white dot, Moderate = gray dot, Risky = outlined white ring
plus a `RISKY` label.

## Architecture

```
AuroraTweaks.slnx                 Solution (Core, WPF app, tests)
AuroraTweaks.Core/                net10.0 library: engine, models, providers, services, catalog
  Abstractions/                   IOptimization, stores, ping and system-monitor interfaces
  Engine/                         BaseOptimization, ApplyContext, TweakEngine, discovery,
                                  revert store/executor, restore point and backup services
  Models/                         Risk/category enums, revert records, ping models, paths
  Providers/                      Registry, shell, service, scheduled-task, power-plan, AppX, network
  Services/                       PingWallService, SystemProfileService
  Catalog/                        252 reflection-discovered tweaks in 12 files + ad-hoc checklist helper
AuroraTweaks/                     WPF app (net10.0-windows10.0.17763.0, WPF-UI 4.1.0, MVVM, DI)
  Views/, ViewModels/, Controls/  Pages, view models, canvas sparkline control
  Themes/AuroraTheme.xaml         Monochrome brushes and control styles
  Services/SystemMonitorService   PerformanceCounter/WMI dashboard sampler
  app.manifest                    requireAdministrator
AuroraTweaks.Tests/               xUnit tests for Core
AuroraTweaks.Installer/           Inno Setup 6 script and assets (outside the solution)
docs/ENGINE_CONTRACT.md           How to add a tweak or service
docs/SOURCES.md                   Reference repositories and attribution
TWEAK_CATALOG.md                  All 252 tweaks with category, risk, tags, reboot flag, source file
```

Key design points:

- **Reflection discovery.** `TweakDiscovery.DiscoverAll()` finds every non-abstract `BaseOptimization`
  subclass with a parameterless constructor. No registration list exists.
- **Template engine.** `BaseOptimization.ApplyAsync` saves a provisional revert JSON record, runs
  `ApplyCoreAsync`, and rolls back recorded steps if apply fails. `RevertAsync` replays steps in reverse,
  then calls `RevertCoreAsync` for custom work.
- **Recording helpers.** Tweaks change settings through `ApplyContext` helpers such as
  `SetRegistryDwordAsync`, `SetServiceStartupAsync`, `SetScheduledTaskAsync`, and
  `RunShellWithUndoAsync`. Each helper persists the previous value before the mutation.
- **Conditions fail open.** Optional conditions (Windows build, GPU vendor, RAM, laptop, X3D CPU) hide a
  tweak only when host data is known and the condition returns false. Evaluation errors never hide a card.
- **Dependency injection.** The WPF app builds `TweakRuntime`, providers, services, view models, and windows
  with `Microsoft.Extensions.DependencyInjection`.
- **No third-party tweaking binaries.** Actions use Windows built-in PowerShell, `reg.exe`, `sc.exe`,
  `schtasks.exe`, `powercfg.exe`, and AppX/NetTCPIP cmdlets.

Tweak counts: Performance 41, Network 34, Power 16, Debloat 53, Services 36, Scheduled Tasks 19, GPU 13,
Privacy & AI 18, User Experience 13, Fortnite 9. Risk split: 130 Safe, 113 Moderate, 9 Risky. 44 tweaks
are flagged as requiring a reboot. See [TWEAK_CATALOG.md](TWEAK_CATALOG.md).

## Requirements

- Windows 10 version 1809 (build 17763) or newer, or Windows 11, x64.
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) to build.
- .NET 10 Desktop Runtime for a framework-dependent build, or publish self-contained.
- Administrator rights. `app.manifest` requests `requireAdministrator`, so Windows shows a UAC prompt.
- Windows PowerShell 5.1 and the built-in Windows tools listed above for applying tweaks.
- [Inno Setup 6.7 or newer](https://jrsoftware.org/isinfo.php) only if you build the installer (the script uses native dark wizard options).

## Build and run

On Windows:

```powershell
dotnet restore AuroraTweaks.slnx
dotnet build AuroraTweaks.slnx -c Release
dotnet run --project AuroraTweaks -c Release
```

The built executable is `AuroraTweaks\bin\Release\net10.0-windows10.0.17763.0\AuroraTweaks.exe`.
The manifest requests elevation, so start it from an elevated context or accept the UAC prompt.

On Linux, the solution compiles because `EnableWindowsTargeting=true` is set, but the WPF app cannot run:

```bash
dotnet build AuroraTweaks.slnx -c Release
```

Self-contained publish for a clean Windows machine or the installer:

```powershell
dotnet publish AuroraTweaks\AuroraTweaks.csproj -c Release -r win-x64 --self-contained true -o publish
```

## Tests

```powershell
dotnet test AuroraTweaks.Tests\AuroraTweaks.Tests.csproj -c Release
```

Tests run on any .NET 10 platform. They use an in-memory registry, fake shell, fake service/task/power/AppX/
network providers, and temporary folders, so they do not change the host. See
[Verification status](#verification-status) for what was actually run.

## Installer

The Inno Setup source is in `AuroraTweaks.Installer/`. It is not part of `AuroraTweaks.slnx` because Inno
Setup compiles `.iss` scripts separately. See [AuroraTweaks.Installer/README.md](AuroraTweaks.Installer/README.md)
for installer details.

Build on Windows with Inno Setup 6.7 or newer:

```powershell
.\AuroraTweaks.Installer\build-installer.ps1
```

The script publishes the app to `artifacts\publish` (self-contained, `win-x64`), checks for
`AuroraTweaks.exe`, finds `ISCC.exe` (or pass `-IsccPath`), and compiles
`AuroraTweaks.Installer\AuroraTweaks.iss`. The setup executable is written to
`AuroraTweaks.Installer\Output\AuroraTweaks-Setup.exe`.

On Linux, `AuroraTweaks.Installer/build-installer.sh` can run the publish step and then stops with instructions
unless `ISCC_PATH` points to ISCC under Wine or a native wrapper. Inno Setup itself is a Windows program.

Installer behavior:

- Elevates with `PrivilegesRequired=admin` and installs to `{autopf}\Aurora Tweaks` (normally
  `C:\Program Files\Aurora Tweaks`). Inno Setup has no `AllowDirChange` directive; the script uses
  `DisableDirPage=no` so the destination page stays visible and the folder can be changed.
- Shows a custom options page with checkboxes for a Desktop shortcut, a Start Menu shortcut, launching
  Aurora Tweaks after install, and an optional post-install restore point.
- Uses Inno Setup's dark wizard with `#0A0A0A` / `#141414` surfaces, monochrome wizard bitmaps, and a
  multi-size icon. High-contrast mode keeps system colors.
- Uninstaller removes installed files and shortcuts; `%localappdata%\AuroraTweaks` backups and revert records
  are kept and the user is told where to find them.

## Safety and revert model

**Restore point before the first apply in a session.** `RestorePointService.EnsureSessionAsync` runs:

```powershell
Checkpoint-Computer -Description 'Aurora Tweaks' -RestorePointType 'MODIFY_SETTINGS'
```

Windows allows one System Restore checkpoint per day. If the command fails (daily limit, System Restore
disabled, or another error), the tweak is **not** blocked. Instead:

1. A timestamped batch folder is created under `%localappdata%\AuroraTweaks\Backups\restorepoint-fallback-<timestamp>\`.
2. Before the first write to each touched registry key, that key is exported with `reg.exe export` into the
   batch folder under `<tweak-key>\*.reg`. Export failures are collected as backup warnings.
3. A per-tweak revert JSON file is written.
4. The UI shows: `Daily restore point limit reached — registry backup created instead.`

The status bar shows `Restore point: yes/no` for the current session. The Dashboard, Tools page, and first-run
flow have a "Create restore point" button. The Tools page lists backup folders and `.reg` files and can import
a chosen backup.

**Per-tweak revert record.** Every tweak writes `%localappdata%\AuroraTweaks\Revert\{id}.json`. `{id}` is a
deterministic RFC 4122 v5 GUID derived from the tweak `Key`, so the same tweak always uses the same file.
A provisional record exists before the first change, and each recorded step (registry value, service startup
type, scheduled-task enabled state, shell undo command, file restore, or AppX reinstall) is saved before its
mutation. If apply fails, recorded changes are rolled back in reverse order and the record is removed.

**Revert All.** Tools and Dashboard call `TweakEngine.RevertAllAsync()`. It sorts revert records newest first,
reverts each tweak, logs the result, and continues after failures. Failed items keep their revert records and
are reported.

**Risky tweaks need a second confirmation.** The UI shows a confirmation dialog with the tweak's `RiskNote`.
`TweakEngine.ApplyAsync` also refuses Risky tweaks unless `confirmRisky: true` is passed. Risky tweaks include
VBS/memory integrity, Spectre/Meltdown mitigations, dynamic tick, selected GPU changes, and turning off
Microsoft Defender real-time protection.

**Safe game priority only.** IFEO `CpuPriorityClass` must use `5` (Below Normal) for game executables. `3` is High,
not Below Normal. The Performance catalog uses `5` for Fortnite and VALORANT. No game executable may be set
to High or Realtime.

**AppX revert caveat.** Debloat checks capture each package's install location before removal. Revert calls
`Add-AppxPackage -Register <InstallLocation>\AppxManifest.xml -DisableDevelopmentMode`. This restores the app
for the current user while the package files remain. Removal of **provisioned** copies can stop new accounts
from getting the app and cannot be fully undone offline if the package payload is gone; those tweaks are
separate and marked Moderate. Microsoft Store and protected system packages are excluded. The Debloat
checklist also protects Store, WinGet, runtime, and shell packages. Checklist removals create an ad-hoc
`AppxChecklistRemovalTweak` record (key prefix `debloat.checklist-`) through the engine, so they are logged
and covered by Revert All; the engine rehydrates that record from its revert JSON.

**Reboot flags.** 44 tweaks set `RequiresReboot = true`; the card and pending-reboot indicator tell you when
a restart is needed. The indicator also reads Windows' pending-reboot registry keys.

**Backups.** Tools lists registry backup folders and files. First-run and manual restore point creation are
best-effort; a failed checkpoint never blocks safety backups.

## Aurora PowerPlan

The tweak key is `power.aurora-powerplan` (name: "Install and activate Aurora PowerPlan", risk: Safe).

What it does:

1. Reads the active plan and saves its GUID in revert data.
2. If a plan named exactly `Aurora PowerPlan` already exists, activates it and saves `created=false`.
3. Otherwise duplicates Ultimate Performance (`e9a42b02-d5df-448d-aa00-03f14749eb61`) if present, else the
   active plan, and renames the new scheme to exactly `Aurora PowerPlan` with description
   `Tune. Debloat. Dominate.`.
4. Applies AC/DC values with `powercfg -setacvalueindex` and `-setdcvalueindex`:

   | Setting | AC | DC |
   |---|---:|---:|
   | Processor minimum state | 100% | 5% |
   | Core parking minimum | 0% | 0% |
   | USB selective suspend | 0 (disabled) | 0 (disabled) |
   | Hard disk sleep | 0 (never) | 20 |
   | PCIe ASPM | 0 (off) | 0 (off) |
   | Wake timers | 0 (disabled) | 0 (disabled) |

5. Saves the new plan GUID before activation, adds an undo command, and sets the plan active.

Revert switches back to the previous plan. If Aurora created the plan, revert deletes it; if Aurora only
reactivated an existing plan, revert keeps it. A failed apply during installation switches back and deletes
the half-configured plan on a best-effort basis.

## Ping Wall and bufferbloat

`PingWallService` (Core) implements `IPingWallService`:

- Targets: the IPv4 default gateway (when found), `1.1.1.1` (Cloudflare), `8.8.8.8` (Google), and an optional
  user host. The UI also offers a fourth custom host.
- ICMP probes use `System.Net.NetworkInformation.Ping`. Timeouts and unreachable hosts return failed samples
  and never throw.
- Rolling stats: sent, received, loss %, last/min/max/avg RTT, jitter (mean absolute difference of consecutive
  successful RTTs), and p95 (nearest-rank).
- Bufferbloat test: measures idle p95, then starts a large HTTP download (Cloudflare speed endpoint, fallback
  OVH test file) to saturate the link, keeps probing for the chosen duration (default 10 s), and compares idle
  and loaded p95. Added latency under 5 ms = A, under 20 ms = B, under 60 ms = C, 60 ms or more = D.
- If no replies arrive or the download leg fails, the result returns grade `N/A` with an explanatory summary.

The Network page runs the wall and the bufferbloat test. The service was tested with fakes; live network
behavior was not measured on this Linux host.

## Data locations

All app data stays under `%localappdata%\AuroraTweaks` (resolved through `Environment.SpecialFolder.LocalApplicationData`):

| Path | Contents |
|---|---|
| `Revert\{id}.json` | One revert record per applied tweak, including original values and custom data |
| `Backups\restorepoint-fallback-<timestamp>\` | Registry `.reg` exports used when the daily restore point fails |
| `Backups\fortnite-<label>-<timestamp>-<suffix>.ini` | Original Fortnite INI files before a config tweak |
| `Backups\reports\AuroraReport-<timestamp>.json` | Exported system reports from Tools |
| `Logs\changes.jsonl` | Append-only change log (applied/reverted/failed/restore point) |
| `settings.json` | Language, dark theme, first-run state |
| `onboarding.json` | Onboarding checklist progress |

No data is written to `Program Files` by the app. The installer places binaries there; user data stays in
`%localappdata%`.

## Adding a tweak

1. Add a public, non-abstract class in `AuroraTweaks.Core/Catalog` that extends `BaseOptimization` and has a
   public parameterless constructor.
2. Implement `Key`, `Name`, `ShortDescription`, `Details`, `Category`, and `Risk`. Add `Tags`, `RiskNote`,
   `RequiresReboot`, and a `TweakCondition` when needed.
3. In `ApplyCoreAsync`, use the `ApplyContext` recording helpers. Do not write registry values directly.
4. Override `ReadStateAsync` if the card should read the live setting instead of the revert record. Override
   `RevertCoreAsync` only for changes that cannot be expressed as revert steps, and save custom data with
   `SetDataAsync` first.
5. Add a test, rebuild, and update `TWEAK_CATALOG.md` if the catalog changed.

The full contract and examples are in [docs/ENGINE_CONTRACT.md](docs/ENGINE_CONTRACT.md).

## Verification status

Verified on the Linux build host for this snapshot:

- `dotnet build AuroraTweaks.slnx` completed with **0 errors** (WPF app, Core, and tests).
- `TweakDiscovery.DiscoverAll()` found **252** tweaks with 252 unique keys and 252 unique GUIDs.
- All 252 have non-empty `Details` and at least one tag; all 9 Risky tweaks have a `RiskNote`.
- Core tests passed, including ICMP statistics and bufferbloat logic with injected test seams and network
  tweak apply/revert checks. See the test project for the current count.
- The catalog metadata in `TWEAK_CATALOG.md` was generated from the compiled assembly.
- IFEO priorities in the Performance and Fortnite catalogs use `5` (Below Normal); no game process is set
  to High (`3`) or Realtime (`4`).
- The test suite passes all 41 tests (14 network, 24 catalog/engine/power/debloat, 3 regression tests for
  checklist rehydration, already-set service state, and continuous bufferbloat load).

Not verified on this host:

- The WPF UI was **not launched or viewed**. Linux cannot run WPF. XAML compiles, but layout, navigation,
  dialogs, snackbars, theming, and visual polish need a check on Windows.
- The app was not run elevated on a live Windows 10/11 machine. Real registry, service, scheduled-task,
  AppX, NetTCPIP, QoS, powercfg, restore-point, and Fortnite file operations were not executed against
  Windows. Their correctness relies on the catalog definitions, provider commands, and fake-provider tests.
- Live dashboard sampling, real ping/bufferbloat measurements, and the bufferbloat download endpoints were
  not exercised on this host.
- The Inno Setup installer was not compiled or installed on this host, and the Windows installer flow
  (Program Files install, shortcuts, uninstall, post-install launch) is unverified.
- No performance improvement claims are made; no before/after benchmarks were run on Windows.
- Fortnite launch arguments per GPU vendor and the Performance Mode rendering mode are **not automated**:
  Epic stores them in the Epic Games Launcher UI, not in a supported config file, so Aurora leaves them for
  manual entry (`-d3d12 -FeatureLevelEs31` for Performance mode, per Epic support). The Fortnite INI tweaks,
  safe IFEO priorities, fullscreen optimization, and GPU preference are automated.
- MSI mode is automated for the display adapter only. Separate NIC/NVMe MSI toggles and per-device interrupt
  affinity suggestions are not shipped; changing storage or NIC interrupt mode from an unverified generic
  script was judged too risky.
- The Settings language selector is a saved preference with English as the only shipped UI language; the UI is
  not translated yet. The backup folder is fixed at `%localappdata%\AuroraTweaks` and can be opened, not moved.

## Tweak catalog and sources

- [TWEAK_CATALOG.md](TWEAK_CATALOG.md) — all 252 tweaks, counts, risk, tags, reboot flag, source file, and
  reference group.
- [docs/SOURCES.md](docs/SOURCES.md) — reference repositories, URLs, and attribution method.
- [docs/ENGINE_CONTRACT.md](docs/ENGINE_CONTRACT.md) — engine and catalog contract for contributors.
