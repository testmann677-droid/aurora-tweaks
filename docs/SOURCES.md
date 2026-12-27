# Sources and attribution

Aurora Tweaks uses public Windows tweaking projects as design and setting references. The catalog code in
`AuroraTweaks.Core/Catalog` is original C# built for this project. The reference projects below were used
to check registry paths, service names, scheduled-task names, power-setting GUIDs, AppX package names, and
command patterns. Each upstream project has its own license; review that license before reusing its code.

## How attribution works

The catalog files do not carry a source comment on each tweak class. `TWEAK_CATALOG.md` therefore attributes
tweaks by **catalog group**. A group lists the main repositories that informed that group. This is not a
claim that a specific tweak or line came from one specific repository.

| Code | Catalog group | Source files | Primary references |
|---|---|---|---|
| `PERF` | Performance | `PerformanceTweaks.cs`, `PerformanceTweaks.Shell.cs`, `ExtraSecurityTweaks.cs` | optimizerDuck, unknownutility, KozyTweaks, suedmusoge/Windows-Tweaks, Sophia Script |
| `NET` | Network | `NetworkTweaks.cs` | optimizerDuck (Network), NetOptimize, NetPriority, Sophia Script, winutil, NetTCPIP documentation |
| `POWER` | Power | `PowerTweaks.cs` | optimizerDuck (PowerManagement), Sophia Script, winutil, `powercfg` documentation |
| `DEBLOAT` | Debloat | `DebloatTweaks.cs`, `ChecklistDebloatTweak.cs` (ad-hoc helper) | Winhance, Sophia Script, winutil, optimizerDuck (BloatwareAndServices), AppX cmdlet documentation |
| `SERVICES` | Services | `ServiceTweaks.cs` | winutil, Sophia Script, optimizerDuck (BloatwareAndServices), `sc.exe` documentation |
| `TASKS` | Scheduled Tasks | `ScheduledTaskTweaks.cs` | winutil, Sophia Script, optimizerDuck (BloatwareAndServices), Task Scheduler documentation |
| `GPU` | GPU | `GpuTweaks.cs` | optimizerDuck (`Gpu.cs`), KOS-Tools, DEVICE-TWEAKER |
| `PRIVACY` | Privacy & AI | `PrivacyTweaks.cs` | optimizerDuck (SecurityAndPrivacy/AI), Sophia Script, winutil |
| `UX` | User Experience | `UserExperienceTweaks.cs` | optimizerDuck (UserExperience), Sophia Script |
| `FORTNITE` | Fortnite | `FortniteTweaks.cs` | Fortnite-Optimized-Settings, samm-tweaks, fortnite-fps-tweaks, unknownutility |

## Reference repositories

### Architecture and main catalog references

- **optimizerDuck** — <https://github.com/itsfatduck/optimizerDuck>  
  Architecture blueprint: reflection-discovered optimizations, categories, risk levels, revert JSON model,
  Aurora-style power plan, WPF UI Fluent design. Also used for Performance, Network, PowerManagement,
  BloatwareAndServices, GPU, SecurityAndPrivacy/AI, and UserExperience settings.
- **Sophia Script for Windows** — <https://github.com/farag2/Sophia-Script-for-Windows>  
  Broad Windows 10/11 tweak and restore-function reference.
- **winutil** — <https://github.com/ChrisTitusTech/winutil>  
  Declarative registry, service, task, and debloat tweak catalog.
- **Winhance** — <https://github.com/memstechtips/Winhance>  
  AppX package lists, Windows Update/performance tweaks, and debloat reference.
- **KOS-Tools** — <https://github.com/vzsxytsxs/KOS-Tools>  
  Power plans, services, devices/IRQs, network adapters, NVIDIA tuning, startup, and cleanup.
- **VishalXOpt** — <https://github.com/vishalcodes16/VishalXOpt>  
  Tweak catalog structure, MSI mode, IRQ affinity, network adapter editing, and power-plan management.
- **unknownutility** — <https://github.com/unknownaimer/unknownutility>  
  Fortnite/VALORANT tiers, timer resolution, core parking, safe IFEO priorities, and live ping graphs.
- **KozyTweaks** — <https://github.com/mrKozy/KozyTweaks>  
  MMCSS prioritization and latency/frametime tuning.
- **Windows-Tweaks (suedmusoge)** — <https://github.com/suedmusoge/Windows-Tweaks>  
  Scheduler, kernel, timer, and USB latency references.
- **TorniX0/OpenTimerResolution** — <https://github.com/TorniX0/OpenTimerResolution>  
  Timer resolution reference found through GitHub search.

### Network, latency, and priority references

- **NetOptimize** — <https://github.com/oklo0/NetOptimize>  
  RTT, jitter, p95, packet-loss, and bufferbloat testing concepts.
- **NetPriority** — <https://github.com/damarant/NetPriority>  
  QoS/DSCP 46 application priority reference.
- **TweakHub** — <https://github.com/PrimeBuild-pc/TweakHub>  
  Latency/input catalog, MSI mode, and interrupt-affinity references.
- **MsiAffinityUtility-v9** — <https://github.com/anti-zero-gravity/MsiAffinityUtility-v9>  
  MSI mode, CPU affinity, and registry backup/rollback reference.
- **DEVICE-TWEAKER** — <https://github.com/arsenzaaa/DEVICE-TWEAKER>  
  MSI/MSI-X, IRQ priority, ReservedCpuSets, and RSS references.
- **ZeroHook** — <https://github.com/GS-ZeroHook/ZeroHook>  
  Diagnostics, DPC/latency, and MSI mode reference.

### Game-specific references

- **Fortnite-Optimized-Settings** — <https://github.com/DalxyonTikTok/Fortnite-Optimized-Settings>  
  `GameUserSettings.ini` reference.
- **samm-tweaks** — <https://github.com/samuuzxz/samm-tweaks>  
  Fortnite tweaks and anti-cheat-safe IFEO reference.
- **fortnite-fps-tweaks** — <https://github.com/JadeSCRIPTZ/fortnite-fps-tweaks>  
  GPU, CPU, and Fortnite FPS tweak list.

VishalXOpt, TweakHub, MsiAffinityUtility-v9, Windows-Tweaks, and ZeroHook are supporting references for
device, interrupt, and latency tuning. They are not mapped as primary repositories for a shipped catalog
group in `TWEAK_CATALOG.md`.

## Microsoft documentation

Windows behavior and command syntax were checked against Microsoft Learn and built-in Windows tools:

- [`Checkpoint-Computer`](https://learn.microsoft.com/powershell/module/microsoft.powershell.management/checkpoint-computer)
- [`powercfg` command-line options](https://learn.microsoft.com/windows-hardware/design/device-experiences/powercfg-command-line-options)
- [`Appx` module](https://learn.microsoft.com/powershell/module/appx/) — `Get-AppxPackage`, `Remove-AppxPackage`, `Get-AppxProvisionedPackage`, `Remove-AppxProvisionedPackage`, `Add-AppxPackage`
- [`NetTCPIP` module](https://learn.microsoft.com/powershell/module/nettcpip/) — `Get-NetAdapter`, `Set-NetAdapterAdvancedProperty`, `Set-DnsClientServerAddress`, `New-NetQosPolicy`
- [Task Scheduler](https://learn.microsoft.com/windows/win32/taskschd/task-scheduler-start-page) and `schtasks.exe`
- [Services](https://learn.microsoft.com/windows/win32/services/services) and `sc.exe`
- [Registry](https://learn.microsoft.com/windows/win32/sysinfo/registry) and `reg.exe`

## Scope note

Third-party repository names and URLs are included only to document where the tweak catalog came from.
Aurora Tweaks does not download, bundle, execute, or redistribute code from those repositories. The shipped
app uses only Windows built-in tools and PowerShell cmdlets.
