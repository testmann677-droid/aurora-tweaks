# Aurora Tweaks — Tweak Catalog

This file lists every tweak that `TweakDiscovery.DiscoverAll()` finds in the compiled `AuroraTweaks.Core` assembly. The values come from the compiled catalog, not from a hand-maintained list. The ad-hoc `AppxChecklistRemovalTweak` (created per Debloat checklist removal) has no parameterless constructor and is intentionally not discovered; it is not counted below.

**Catalog snapshot:** 252 tweaks · 252 unique keys · 252 unique GUIDs · 44 require a reboot · 9 marked Risky.

All 252 entries have a non-empty `Details` string, at least one tag, and a `RiskNote` when the risk level is Risky. Every entry records revert data before it changes the system.

## Counts by category

| Category | Catalog group | Minimum in brief | Discovered | Safe | Moderate | Risky | Requires reboot |
|---|---|---:|---:|---:|---:|---:|---:|
| Performance | `PERF` | 35 | 41 | 24 | 12 | 5 | 9 |
| Network | `NET` | 25 | 34 | 24 | 9 | 1 | 21 |
| Power | `POWER` | 15 | 16 | 7 | 9 | 0 | 0 |
| Debloat | `DEBLOAT` | 30 | 53 | 19 | 34 | 0 | 1 |
| Services | `SERVICES` | 20 | 36 | 13 | 23 | 0 | 0 |
| Scheduled Tasks | `TASKS` | 10 | 19 | 13 | 6 | 0 | 0 |
| GPU | `GPU` | 12 | 13 | 0 | 10 | 3 | 13 |
| Privacy & AI | `PRIVACY` | 15 | 18 | 14 | 4 | 0 | 0 |
| User Experience | `UX` | 10 | 13 | 11 | 2 | 0 | 0 |
| Fortnite | `FORTNITE` | 8 | 9 | 5 | 4 | 0 | 0 |
| **Total** | — | **180** | **252** | **130** | **113** | **9** | **44** |

`Gaming` is a page filter, not a category. It shows every tweak tagged `Gaming` (92 at this snapshot): Performance 30, Network 22, Power 8, Services 5, Scheduled Tasks 3, GPU 13, User Experience 2, Fortnite 9.

## Reference groups

Catalog files do not carry a source comment on each class. The source attribution below is therefore by **catalog group**: each group was written against the listed reference repositories. It is not a claim that a specific line was copied from one repository. Full URLs are in [docs/SOURCES.md](docs/SOURCES.md).

| Code | Catalog group | Files | Primary reference repositories |
|---|---|---|---|
| `PERF` | Performance | `PerformanceTweaks.cs`; `PerformanceTweaks.Shell.cs`; `ExtraSecurityTweaks.cs` | optimizerDuck; unknownutility; KozyTweaks; suedmusoge/Windows-Tweaks; Sophia Script; Microsoft Defender documentation |
| `NET` | Network | `NetworkTweaks.cs` | optimizerDuck Network; NetOptimize; NetPriority; Sophia Script; winutil |
| `POWER` | Power | `PowerTweaks.cs` | optimizerDuck PowerManagement; Sophia Script; winutil |
| `DEBLOAT` | Debloat | `DebloatTweaks.cs`; `ChecklistDebloatTweak.cs` (ad-hoc helper, not discovered) | Winhance; Sophia Script; winutil; optimizerDuck BloatwareAndServices |
| `SERVICES` | Services | `ServiceTweaks.cs` | winutil; Sophia Script; optimizerDuck BloatwareAndServices |
| `TASKS` | Scheduled Tasks | `ScheduledTaskTweaks.cs` | winutil; Sophia Script; optimizerDuck BloatwareAndServices |
| `GPU` | GPU | `GpuTweaks.cs` | optimizerDuck Gpu.cs; KOS-Tools; DEVICE-TWEAKER |
| `PRIVACY` | Privacy & AI | `PrivacyTweaks.cs` | optimizerDuck SecurityAndPrivacy/AI; Sophia Script; winutil |
| `UX` | User Experience | `UserExperienceTweaks.cs` | optimizerDuck UserExperience; Sophia Script |
| `FORTNITE` | Fortnite | `FortniteTweaks.cs` | Fortnite-Optimized-Settings; samm-tweaks; fortnite-fps-tweaks; unknownutility |

## All tweaks

| # | Name | Key | Category | Risk | Tags | Reboot | Source file | Group |
|---:|---|---|---|---|---|---|---|---|
| 1 | Allow Global Timer Resolution Requests | `perf.enable-global-timer-resolution` | Performance | Safe | Gaming, Latency, Timer | yes | `PerformanceTweaks.cs` | `PERF` |
| 2 | Delay Taskbar Thumbnail Previews | `perf.disable-taskbar-thumbnail-previews` | Performance | Safe | UX, Performance, Explorer | no | `PerformanceTweaks.cs` | `PERF` |
| 3 | Disable Aero Peek Desktop Preview | `perf.disable-aero-peek` | Performance | Safe | UX, Performance, Visuals | no | `PerformanceTweaks.cs` | `PERF` |
| 4 | Disable Aero Shake | `perf.disable-aero-shake` | Performance | Safe | UX, Performance, Explorer | no | `PerformanceTweaks.cs` | `PERF` |
| 5 | Disable Filter Keys Hotkey | `perf.disable-filter-keys-hotkey` | Performance | Safe | Gaming, Input, Accessibility | no | `PerformanceTweaks.cs` | `PERF` |
| 6 | Disable Fullscreen Optimizations Globally | `perf.disable-fullscreen-optimizations` | Performance | Safe | Gaming, FPS, Latency, Fullscreen | no | `PerformanceTweaks.cs` | `PERF` |
| 7 | Disable Game DVR | `perf.disable-game-dvr` | Performance | Safe | Gaming, FPS, Capture | no | `PerformanceTweaks.cs` | `PERF` |
| 8 | Disable Microsoft Edge Startup Boost | `perf.disable-edge-startup-boost` | Performance | Safe | Performance, Browser, Startup | no | `PerformanceTweaks.cs` | `PERF` |
| 9 | Disable Mouse Acceleration | `perf.disable-mouse-acceleration` | Performance | Safe | Gaming, Input, Latency, Mouse | no | `PerformanceTweaks.cs` | `PERF` |
| 10 | Disable Multimedia Network Throttling | `perf.disable-network-throttling` | Performance | Safe | Gaming, Latency, Network, Multimedia | no | `PerformanceTweaks.cs` | `PERF` |
| 11 | Disable Sticky Keys Hotkey | `perf.disable-sticky-keys-hotkey` | Performance | Safe | Gaming, Input, Accessibility | no | `PerformanceTweaks.cs` | `PERF` |
| 12 | Disable Toggle Keys Hotkey | `perf.disable-toggle-keys-hotkey` | Performance | Safe | Gaming, Input, Accessibility | no | `PerformanceTweaks.cs` | `PERF` |
| 13 | Disable Transparency Effects | `perf.disable-transparency` | Performance | Safe | UX, Performance, Visuals | no | `PerformanceTweaks.cs` | `PERF` |
| 14 | Disable Window and Taskbar Animations | `perf.disable-windows-animations` | Performance | Safe | Gaming, UX, Performance, Visuals | no | `PerformanceTweaks.cs` | `PERF` |
| 15 | Enable Game Mode | `perf.enable-game-mode` | Performance | Safe | Gaming, FPS, Scheduler | no | `PerformanceTweaks.cs` | `PERF` |
| 16 | Hide Xbox Game Bar Startup Panel | `perf.disable-game-bar` | Performance | Safe | Gaming, FPS, Overlay | no | `PerformanceTweaks.cs` | `PERF` |
| 17 | Raise MMCSS Game GPU and CPU Priority | `perf.mmcss-game-gpu-priority` | Performance | Safe | Gaming, FPS, Latency, Multimedia | no | `PerformanceTweaks.cs` | `PERF` |
| 18 | Remove Explorer Startup Delay | `perf.disable-startup-delay` | Performance | Safe | Performance, Startup, Explorer | no | `PerformanceTweaks.cs` | `PERF` |
| 19 | Remove Menu Show Delay | `perf.reduce-menu-show-delay` | Performance | Safe | Performance, UX, Responsiveness | no | `PerformanceTweaks.cs` | `PERF` |
| 20 | Reserve No CPU for Background Multimedia | `perf.mmcss-system-responsiveness` | Performance | Safe | Gaming, Latency, Multimedia, Scheduler | no | `PerformanceTweaks.cs` | `PERF` |
| 21 | Set MMCSS Games to High Scheduling | `perf.mmcss-game-scheduling` | Performance | Safe | Gaming, FPS, Latency, Multimedia | no | `PerformanceTweaks.cs` | `PERF` |
| 22 | Set Visual Effects to Best Performance | `perf.optimize-visual-effects` | Performance | Safe | Gaming, UX, Performance, Visuals | no | `PerformanceTweaks.cs` | `PERF` |
| 23 | Show Only Window Outlines While Dragging | `perf.disable-drag-full-windows` | Performance | Safe | UX, Performance, Visuals | no | `PerformanceTweaks.cs` | `PERF` |
| 24 | Stop Microsoft Edge Background Apps | `perf.disable-edge-background-mode` | Performance | Safe | Performance, Browser, Memory, Privacy | no | `PerformanceTweaks.cs` | `PERF` |
| 25 | Block Store Apps From Running in the Background | `perf.disable-background-apps` | Performance | Moderate | Performance, Privacy, Battery, Background | no | `PerformanceTweaks.cs` | `PERF` |
| 26 | Disable CPU Core Parking | `perf.disable-core-parking` | Performance | Moderate | Gaming, FPS, Latency, Power, CPU | no | `PerformanceTweaks.Shell.cs` | `PERF` |
| 27 | Disable CPU Idle States (C-States) on AC | `perf.disable-cpu-idle-states` | Performance | Moderate | Gaming, Latency, Power, CPU | no | `PerformanceTweaks.Shell.cs` | `PERF` |
| 28 | Disable Microsoft Store App Auto-Updates | `perf.disable-store-auto-updates` | Performance | Moderate | Performance, Storage, Updates | no | `PerformanceTweaks.cs` | `PERF` |
| 29 | Disable Power Throttling | `perf.disable-power-throttling` | Performance | Moderate | Gaming, FPS, Power, Performance | no | `PerformanceTweaks.cs` | `PERF` |
| 30 | Disable Prefetch and Superfetch Caching | `perf.disable-prefetch-superfetch` | Performance | Moderate | Performance, Storage, Gaming | yes | `PerformanceTweaks.cs` | `PERF` |
| 31 | Disable Windows Memory Compression | `perf.disable-memory-compression` | Performance | Moderate | Gaming, FPS, Memory, CPU | yes | `PerformanceTweaks.Shell.cs` | `PERF` |
| 32 | Enable Hardware-Accelerated GPU Scheduling | `perf.enable-hags` | Performance | Moderate | Gaming, FPS, GPU, Latency | yes | `PerformanceTweaks.cs` | `PERF` |
| 33 | Exclude Fortnite Folders from Defender Scanning | `perf.defender-exclude-fortnite-folders` | Performance | Moderate | Gaming, FPS, Security, Defender, Fortnite | no | `ExtraSecurityTweaks.cs` | `PERF` |
| 34 | Favor the Foreground Game With Short CPU Quanta | `perf.win32-priority-separation` | Performance | Moderate | Gaming, Latency, Scheduler, CPU | yes | `PerformanceTweaks.cs` | `PERF` |
| 35 | Install 0.5 ms Timer Resolution Holder | `perf.install-timer-resolution-holder` | Performance | Moderate | Gaming, Latency, Timer, Power | no | `PerformanceTweaks.Shell.cs` | `PERF` |
| 36 | Set VALORANT Game Process to Below Normal | `perf.ifeo-valorant-priority` | Performance | Moderate | Gaming, Latency, VALORANT, IFEO | no | `PerformanceTweaks.cs` | `PERF` |
| 37 | Disable Core Isolation (Memory Integrity) | `perf.disable-core-isolation` | Performance | Risky | Gaming, FPS, Security, Virtualization | yes | `PerformanceTweaks.cs` | `PERF` |
| 38 | Disable Dynamic Tick (BCD) | `perf.disable-dynamic-tick` | Performance | Risky | Gaming, Latency, Timer, Boot | yes | `PerformanceTweaks.Shell.cs` | `PERF` |
| 39 | Disable Microsoft Defender Real-Time Protection | `perf.defender-realtime-off` | Performance | Risky | Gaming, FPS, Security, Defender, Risky | no | `ExtraSecurityTweaks.cs` | `PERF` |
| 40 | Disable Spectre and Meltdown CPU Mitigations | `perf.disable-spectre-meltdown-mitigations` | Performance | Risky | Gaming, FPS, CPU, Security | yes | `PerformanceTweaks.cs` | `PERF` |
| 41 | Disable Virtualization-Based Security (VBS) | `perf.disable-vbs` | Performance | Risky | Gaming, FPS, Security, Virtualization | yes | `PerformanceTweaks.cs` | `PERF` |
| 42 | Disable 6to4 relay | `net.disable-6to4` | Network | Safe | Network, IPv6, Security | yes | `NetworkTweaks.cs` | `NET` |
| 43 | Disable ECN capability negotiation | `net.tcp-ecn-disable` | Network | Safe | Network, Gaming, Latency, TCP | no | `NetworkTweaks.cs` | `NET` |
| 44 | Disable ICMP redirects | `net.disable-icmp-redirects` | Network | Safe | Network, Security, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 45 | Disable IP source routing | `net.disable-source-routing` | Network | Safe | Network, Security, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 46 | Disable ISATAP | `net.disable-isatap` | Network | Safe | Network, IPv6, Security | yes | `NetworkTweaks.cs` | `NET` |
| 47 | Disable LLMNR | `net.disable-llmnr` | Network | Safe | Network, DNS, Security, Privacy | yes | `NetworkTweaks.cs` | `NET` |
| 48 | Disable mDNS responder | `net.disable-mdns` | Network | Safe | Network, DNS, Privacy | yes | `NetworkTweaks.cs` | `NET` |
| 49 | Disable Nagle's algorithm | `net.nagle-disable` | Network | Safe | Network, Gaming, Latency, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 50 | Disable router discovery | `net.disable-router-discovery` | Network | Safe | Network, Security, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 51 | Disable smart multi-homed name resolution | `net.disable-smart-name-resolution` | Network | Safe | Network, DNS, Privacy, Security | yes | `NetworkTweaks.cs` | `NET` |
| 52 | Disable TCP chimney offload | `net.tcp-chimney-disable` | Network | Safe | Network, TCP, Latency | yes | `NetworkTweaks.cs` | `NET` |
| 53 | Disable TCP timestamps | `net.tcp-timestamps-disable` | Network | Safe | Network, Gaming, Latency, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 54 | Disable TCP window-scaling heuristics | `net.tcp-heuristics-disable` | Network | Safe | Network, Gaming, Latency, TCP | no | `NetworkTweaks.cs` | `NET` |
| 55 | Disable Teredo tunnel | `net.disable-teredo` | Network | Safe | Network, IPv6, Security, Gaming | yes | `NetworkTweaks.cs` | `NET` |
| 56 | Disable WPAD auto-proxy discovery | `net.disable-wpad` | Network | Safe | Network, Privacy, Security, Proxy | yes | `NetworkTweaks.cs` | `NET` |
| 57 | Enable PMTU discovery, disable black-hole detection | `net.pmtu-settings` | Network | Safe | Network, Gaming, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 58 | Expand ephemeral port range | `net.ephemeral-port-range` | Network | Safe | Network, Gaming, TCP, Ports | yes | `NetworkTweaks.cs` | `NET` |
| 59 | Mark CS2 traffic DSCP 46 | `net.qos-dscp46-cs2` | Network | Safe | Network, Gaming, QoS, DSCP, Latency | no | `NetworkTweaks.cs` | `NET` |
| 60 | Mark Fortnite traffic DSCP 46 | `net.qos-dscp46-fortnite` | Network | Safe | Network, Gaming, QoS, DSCP, Latency | no | `NetworkTweaks.cs` | `NET` |
| 61 | Mark VALORANT traffic DSCP 46 | `net.qos-dscp46-valorant` | Network | Safe | Network, Gaming, QoS, DSCP, Latency | no | `NetworkTweaks.cs` | `NET` |
| 62 | Set default packet TTL to 64 | `net.default-ttl-64` | Network | Safe | Network, Gaming, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 63 | Set DNS to Cloudflare | `net.dns-cloudflare` | Network | Safe | Network, DNS, Gaming, Latency | no | `NetworkTweaks.cs` | `NET` |
| 64 | Set DNS to Google | `net.dns-google` | Network | Safe | Network, DNS, Gaming, Latency | no | `NetworkTweaks.cs` | `NET` |
| 65 | Set DNS to Quad9 | `net.dns-quad9` | Network | Safe | Network, DNS, Security | no | `NetworkTweaks.cs` | `NET` |
| 66 | Disable dead gateway detection | `net.disable-dead-gateway-detect` | Network | Moderate | Network, Gaming, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 67 | Disable Large Send Offload (LSO) | `net.lso-disable` | Network | Moderate | Network, Gaming, Latency, Adapter | no | `NetworkTweaks.cs` | `NET` |
| 68 | Disable NetBIOS over TCP/IP | `net.netbios-disable` | Network | Moderate | Network, Security, LAN | yes | `NetworkTweaks.cs` | `NET` |
| 69 | Disable Receive Segment Coalescing (RSC) | `net.rsc-disable` | Network | Moderate | Network, Gaming, Latency, Adapter | no | `NetworkTweaks.cs` | `NET` |
| 70 | Disable receive-side scaling (RSS) | `net.tcp-rss-disable` | Network | Moderate | Network, Gaming, Latency, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 71 | Disable TCP receive-window auto-tuning | `net.tcp-window-autotuning-off` | Network | Moderate | Network, Gaming, Latency, Bufferbloat, TCP | no | `NetworkTweaks.cs` | `NET` |
| 72 | Disable TCP/IP task offload | `net.tcp-offload-disable` | Network | Moderate | Network, Gaming, Latency, TCP | yes | `NetworkTweaks.cs` | `NET` |
| 73 | Lower TCP initial retransmission timeout | `net.tcp-initial-rto` | Network | Moderate | Network, Gaming, Latency, TCP | no | `NetworkTweaks.cs` | `NET` |
| 74 | Use BBR2 congestion control | `net.tcp-bbr2` | Network | Moderate | Network, Gaming, Latency, Throughput, TCP | no | `NetworkTweaks.cs` | `NET` |
| 75 | Disable IPv6 | `net.disable-ipv6` | Network | Risky | Network, IPv6, Gaming | yes | `NetworkTweaks.cs` | `NET` |
| 76 | Disable Energy Saver policy | `power.disable-energy-saver` | Power | Safe | Power, Gaming, FPS | no | `PowerTweaks.cs` | `POWER` |
| 77 | Disable hard disk sleep on AC | `power.disable-hard-disk-sleep` | Power | Safe | Power, Disk | no | `PowerTweaks.cs` | `POWER` |
| 78 | Disable hybrid sleep | `power.disable-hybrid-sleep` | Power | Safe | Power, Sleep | no | `PowerTweaks.cs` | `POWER` |
| 79 | Disable USB selective suspend | `power.disable-usb-selective-suspend` | Power | Safe | Power, Gaming, Latency, USB | no | `PowerTweaks.cs` | `POWER` |
| 80 | Disable wake timers | `power.disable-wake-timers` | Power | Safe | Power, Sleep | no | `PowerTweaks.cs` | `POWER` |
| 81 | Install and activate Aurora PowerPlan | `power.aurora-powerplan` | Power | Safe | Power, Gaming, FPS, PowerPlan | no | `PowerTweaks.cs` | `POWER` |
| 82 | Turn off the display after 10 minutes on AC | `power.reduce-display-timeout` | Power | Safe | Power, Display | no | `PowerTweaks.cs` | `POWER` |
| 83 | Disable automatic sleep on AC | `power.disable-sleep-ac` | Power | Moderate | Power, Desktop | no | `PowerTweaks.cs` | `POWER` |
| 84 | Disable fast startup | `power.disable-fast-startup` | Power | Moderate | Power, Boot | no | `PowerTweaks.cs` | `POWER` |
| 85 | Disable hibernation | `power.disable-hibernation` | Power | Moderate | Power, Disk, Laptop | no | `PowerTweaks.cs` | `POWER` |
| 86 | Disable PCIe link state power management | `power.disable-pcie-aspm` | Power | Moderate | Power, Gaming, Latency, Laptop | no | `PowerTweaks.cs` | `POWER` |
| 87 | Keep laptop awake when the lid closes on AC | `power.lid-close-awake-ac` | Power | Moderate | Power, Laptop | no | `PowerTweaks.cs` | `POWER` |
| 88 | Keep processor at 100% minimum state on AC | `power.processor-min-state-100-ac` | Power | Moderate | Power, Gaming, FPS | no | `PowerTweaks.cs` | `POWER` |
| 89 | Set processor performance boost mode to Aggressive on AC | `power.aggressive-processor-boost` | Power | Moderate | Power, Gaming, FPS | no | `PowerTweaks.cs` | `POWER` |
| 90 | Set wireless adapter power saving to maximum performance | `power.wireless-adapter-max-performance` | Power | Moderate | Power, Gaming, Network, Latency, Laptop | no | `PowerTweaks.cs` | `POWER` |
| 91 | Use active cooling for the processor | `power.active-cooling-policy` | Power | Moderate | Power, Gaming, Thermal | no | `PowerTweaks.cs` | `POWER` |
| 92 | Remove 3D Viewer | `debloat.3d-viewer` | Debloat | Safe | Debloat, AppX, 3D | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 93 | Remove Feedback Hub | `debloat.feedback-hub` | Debloat | Safe | Debloat, AppX, Feedback | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 94 | Remove Get Help | `debloat.get-help` | Debloat | Safe | Debloat, AppX, Support | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 95 | Remove Get Started (Tips) | `debloat.get-started` | Debloat | Safe | Debloat, AppX, Tips | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 96 | Remove Microsoft 365 hub | `debloat.office-hub` | Debloat | Safe | Debloat, AppX, Office | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 97 | Remove Microsoft Solitaire Collection | `debloat.solitaire` | Debloat | Safe | Debloat, AppX, Games | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 98 | Remove Mixed Reality Portal | `debloat.mixed-reality` | Debloat | Safe | Debloat, AppX, MixedReality | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 99 | Remove Paint 3D | `debloat.paint-3d` | Debloat | Safe | Debloat, AppX, 3D | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 100 | Remove Power Automate | `debloat.power-automate` | Debloat | Safe | Debloat, AppX, Productivity | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 101 | Remove provisioned Microsoft News | `debloat.provisioned-bing-news` | Debloat | Safe | Debloat, AppX, News, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 102 | Remove provisioned Microsoft Teams (personal) | `debloat.provisioned-teams` | Debloat | Safe | Debloat, AppX, Communication, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 103 | Remove provisioned Microsoft To Do | `debloat.provisioned-todo` | Debloat | Safe | Debloat, AppX, Productivity, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 104 | Remove provisioned MSN Weather | `debloat.provisioned-bing-weather` | Debloat | Safe | Debloat, AppX, Weather, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 105 | Remove provisioned Power Automate | `debloat.provisioned-power-automate` | Debloat | Safe | Debloat, AppX, Productivity, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 106 | Remove provisioned Solitaire | `debloat.provisioned-solitaire` | Debloat | Safe | Debloat, AppX, Games, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 107 | Remove provisioned Xbox (legacy) | `debloat.provisioned-xbox-app` | Debloat | Safe | Debloat, AppX, Xbox, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 108 | Remove Xbox (legacy console companion) | `debloat.xbox-app` | Debloat | Safe | Debloat, AppX, Xbox | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 109 | Remove Xbox Speech-to-Text Overlay | `debloat.xbox-speech-overlay` | Debloat | Safe | Debloat, AppX, Xbox | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 110 | Remove Xbox widget | `debloat.xbox-widget` | Debloat | Safe | Debloat, AppX, Xbox, Widgets | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 111 | Disable Recall (optional feature) | `debloat.recall-feature` | Debloat | Moderate | Debloat, AI, Recall, OptionalFeature, Privacy | yes | `DebloatTweaks.cs` | `DEBLOAT` |
| 112 | Remove Alarms & Clock | `debloat.alarms-clock` | Debloat | Moderate | Debloat, AppX, Utilities | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 113 | Remove Bing Search app | `debloat.bing-search` | Debloat | Moderate | Debloat, AppX, Search | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 114 | Remove Camera | `debloat.camera` | Debloat | Moderate | Debloat, AppX, Media | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 115 | Remove Clipchamp | `debloat.clipchamp` | Debloat | Moderate | Debloat, AppX, Video | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 116 | Remove Copilot | `debloat.copilot` | Debloat | Moderate | Debloat, AppX, AI, Copilot | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 117 | Remove Cortana | `debloat.cortana` | Debloat | Moderate | Debloat, AppX, Assistant | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 118 | Remove Dev Home / Windows Advanced Settings | `debloat.dev-home` | Debloat | Moderate | Debloat, AppX, Developer | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 119 | Remove Media Player (Zune Music) | `debloat.media-player` | Debloat | Moderate | Debloat, AppX, Media | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 120 | Remove Microsoft Family | `debloat.family-safety` | Debloat | Moderate | Debloat, AppX, Family | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 121 | Remove Microsoft Maps | `debloat.maps` | Debloat | Moderate | Debloat, AppX, Maps | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 122 | Remove Microsoft News | `debloat.bing-news` | Debloat | Moderate | Debloat, AppX, News | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 123 | Remove Microsoft Teams (personal) | `debloat.teams-personal` | Debloat | Moderate | Debloat, AppX, Communication | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 124 | Remove Microsoft To Do | `debloat.todo` | Debloat | Moderate | Debloat, AppX, Productivity | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 125 | Remove Movies & TV (Zune Video) | `debloat.movies-tv` | Debloat | Moderate | Debloat, AppX, Media | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 126 | Remove MSN Weather | `debloat.bing-weather` | Debloat | Moderate | Debloat, AppX, Weather | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 127 | Remove new Outlook for Windows | `debloat.outlook-new` | Debloat | Moderate | Debloat, AppX, Mail | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 128 | Remove OneNote (UWP) | `debloat.onenote-uwp` | Debloat | Moderate | Debloat, AppX, Office | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 129 | Remove People | `debloat.people` | Debloat | Moderate | Debloat, AppX, Contacts | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 130 | Remove Phone Link | `debloat.phone-link` | Debloat | Moderate | Debloat, AppX, Phone | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 131 | Remove provisioned Clipchamp | `debloat.provisioned-clipchamp` | Debloat | Moderate | Debloat, AppX, Video, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 132 | Remove provisioned Copilot | `debloat.provisioned-copilot` | Debloat | Moderate | Debloat, AppX, AI, Provisioned, Copilot | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 133 | Remove provisioned Phone Link | `debloat.provisioned-phone-link` | Debloat | Moderate | Debloat, AppX, Phone, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 134 | Remove provisioned Widgets board | `debloat.provisioned-widgets` | Debloat | Moderate | Debloat, AppX, Widgets, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 135 | Remove provisioned Xbox Game Bar | `debloat.provisioned-xbox-game-bar` | Debloat | Moderate | Debloat, AppX, Xbox, Provisioned | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 136 | Remove Quick Assist | `debloat.quick-assist` | Debloat | Moderate | Debloat, AppX, Remote | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 137 | Remove Skype | `debloat.skype` | Debloat | Moderate | Debloat, AppX, Communication | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 138 | Remove Sound Recorder | `debloat.sound-recorder` | Debloat | Moderate | Debloat, AppX, Media | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 139 | Remove Sticky Notes | `debloat.sticky-notes` | Debloat | Moderate | Debloat, AppX, Notes | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 140 | Remove Widgets board | `debloat.widgets` | Debloat | Moderate | Debloat, AppX, Widgets | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 141 | Remove Xbox app (modern) | `debloat.xbox-gaming-app` | Debloat | Moderate | Debloat, AppX, Xbox | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 142 | Remove Xbox Game Bar | `debloat.xbox-game-bar` | Debloat | Moderate | Debloat, AppX, Xbox, Captures | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 143 | Remove Xbox Game Overlay | `debloat.xbox-game-overlay` | Debloat | Moderate | Debloat, AppX, Xbox, Captures | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 144 | Remove Xbox Identity Provider | `debloat.xbox-identity-provider` | Debloat | Moderate | Debloat, AppX, Xbox, SignIn | no | `DebloatTweaks.cs` | `DEBLOAT` |
| 145 | Disable AllJoyn Router Service | `svc.ajrouter.disabled` | Services | Safe | Services, Debloat, Network | no | `ServiceTweaks.cs` | `SERVICES` |
| 146 | Disable Downloaded Maps Manager | `svc.mapsbroker.disabled` | Services | Safe | Services, Debloat, Privacy | no | `ServiceTweaks.cs` | `SERVICES` |
| 147 | Disable Fax Service | `svc.fax.disabled` | Services | Safe | Services, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 148 | Disable Geolocation Service | `svc.lfsvc.disabled` | Services | Safe | Services, Privacy, Location | no | `ServiceTweaks.cs` | `SERVICES` |
| 149 | Disable Payments and NFC/SE Manager | `svc.semgrsvc.disabled` | Services | Safe | Services, Debloat, Privacy | no | `ServiceTweaks.cs` | `SERVICES` |
| 150 | Disable Phone Service | `svc.phonesvc.disabled` | Services | Safe | Services, Debloat, Privacy | no | `ServiceTweaks.cs` | `SERVICES` |
| 151 | Disable Retail Demo Service | `svc.retaildemo.disabled` | Services | Safe | Services, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 152 | Disable Telephony (TAPI) Service | `svc.tapisrv.disabled` | Services | Safe | Services, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 153 | Disable WAP Push Message Routing | `svc.dmwappushservice.disabled` | Services | Safe | Services, Privacy, Telemetry | no | `ServiceTweaks.cs` | `SERVICES` |
| 154 | Disable Windows Media Player Network Sharing | `svc.wmpnetworksvc.disabled` | Services | Safe | Services, Debloat, Network | no | `ServiceTweaks.cs` | `SERVICES` |
| 155 | Disable Xbox Accessory Management Service | `svc.xboxgipsvc.disabled` | Services | Safe | Services, Gaming, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 156 | Disable Xbox Live Auth Manager | `svc.xblauthmanager.disabled` | Services | Safe | Services, Gaming, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 157 | Disable Xbox Live Game Save | `svc.xblgamesave.disabled` | Services | Safe | Services, Gaming, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 158 | Disable Data Usage Service | `svc.dusmsvc.disabled` | Services | Moderate | Services, Privacy, Network | no | `ServiceTweaks.cs` | `SERVICES` |
| 159 | Disable Device Setup Manager | `svc.dsmsvc.disabled` | Services | Moderate | Services, Privacy, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 160 | Disable DiagTrack Telemetry Service | `svc.diagtrack.disabled` | Services | Moderate | Services, Privacy, Telemetry | no | `ServiceTweaks.cs` | `SERVICES` |
| 161 | Disable Distributed Link Tracking Client | `svc.trkwks.disabled` | Services | Moderate | Services, Privacy, Performance | no | `ServiceTweaks.cs` | `SERVICES` |
| 162 | Disable Function Discovery Resource Publication | `svc.fdrespub.disabled` | Services | Moderate | Services, Network, Privacy | no | `ServiceTweaks.cs` | `SERVICES` |
| 163 | Disable Print Spooler Service | `svc.spooler.disabled` | Services | Moderate | Services, Security | no | `ServiceTweaks.cs` | `SERVICES` |
| 164 | Disable Program Compatibility Assistant | `svc.pcasvc.disabled` | Services | Moderate | Services, Performance, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 165 | Disable Radio Management Service | `svc.rmsvc.disabled` | Services | Moderate | Services, Privacy, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 166 | Disable Smart Card Service | `svc.scardsvr.disabled` | Services | Moderate | Services, Security | no | `ServiceTweaks.cs` | `SERVICES` |
| 167 | Disable SSDP Discovery | `svc.ssdpsrv.disabled` | Services | Moderate | Services, Network, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 168 | Disable SysMain (Superfetch) | `svc.sysmain.disabled` | Services | Moderate | Services, Performance, Gaming | no | `ServiceTweaks.cs` | `SERVICES` |
| 169 | Disable TCP/IP NetBIOS Helper | `svc.lmhosts.disabled` | Services | Moderate | Services, Network, Performance | no | `ServiceTweaks.cs` | `SERVICES` |
| 170 | Disable Touch Keyboard and Handwriting Service | `svc.tabletinputservice.disabled` | Services | Moderate | Services, Performance, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 171 | Disable UPnP Device Host | `svc.upnphost.disabled` | Services | Moderate | Services, Network, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 172 | Disable Windows Biometric Service | `svc.wbiosrvc.disabled` | Services | Moderate | Services, Privacy, Security | no | `ServiceTweaks.cs` | `SERVICES` |
| 173 | Disable Windows Error Reporting Service | `svc.wersvc.disabled` | Services | Moderate | Services, Privacy, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 174 | Disable Windows Image Acquisition (WIA) | `svc.stisvc.disabled` | Services | Moderate | Services, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 175 | Disable Windows Mobile Hotspot Service | `svc.icssvc.disabled` | Services | Moderate | Services, Network, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 176 | Disable Windows Push Notifications System Service | `svc.wpnservice.disabled` | Services | Moderate | Services, Privacy, Notifications | no | `ServiceTweaks.cs` | `SERVICES` |
| 177 | Disable Windows Push To Install Service | `svc.pushtoinstall.disabled` | Services | Moderate | Services, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 178 | Disable Windows Remote Management | `svc.winrm.disabled` | Services | Moderate | Services, Security | no | `ServiceTweaks.cs` | `SERVICES` |
| 179 | Disable Windows Search Indexing Service | `svc.wsearch.disabled` | Services | Moderate | Services, Performance, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 180 | Disable Xbox Live Networking Service | `svc.xboxnetapisvc.disabled` | Services | Moderate | Services, Gaming, Debloat | no | `ServiceTweaks.cs` | `SERVICES` |
| 181 | Disable Autochk Program Compatibility Proxy | `task.autochkproxy.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 182 | Disable Customer Experience Improvement Consolidator | `task.ceipconsolidator.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 183 | Disable Disk Diagnostic Data Collector | `task.diskdiagnosticdatacollector.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Storage | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 184 | Disable Feedback Siuf DmClient | `task.dmclient.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 185 | Disable Feedback Siuf DmClientOnScenarioDownload | `task.dmclientonscenariodownload.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 186 | Disable Maps Toast Task | `task.mapstoasttask.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Debloat, Maps | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 187 | Disable Microsoft Compatibility Appraiser | `task.appraiser.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 188 | Disable Program Data Updater | `task.programdataupdater.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 189 | Disable Startup App Impact Tracking | `task.startupapptask.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Performance, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 190 | Disable USB Customer Experience Improvement Task | `task.usbceip.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Privacy, Telemetry | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 191 | Disable Windows Media Sharing Library Update | `task.mediasharing.updatelibrary.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Debloat, Network | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 192 | Disable Xbox Live Game Save Logon Task | `task.xblgamesavetasklogon.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Gaming, Debloat | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 193 | Disable Xbox Live Game Save Task | `task.xblgamesavetask.disabled` | Scheduled Tasks | Safe | ScheduledTasks, Gaming, Debloat | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 194 | Disable Automatic Disk Cleanup (SilentCleanup) | `task.silentcleanup.disabled` | Scheduled Tasks | Moderate | ScheduledTasks, Performance, Storage | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 195 | Disable Offline Maps Update Task | `task.mapsupdatetask.disabled` | Scheduled Tasks | Moderate | ScheduledTasks, Debloat, Maps | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 196 | Disable Registry Idle Backup | `task.regidlebackup.disabled` | Scheduled Tasks | Moderate | ScheduledTasks, Performance, Maintenance | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 197 | Disable Scheduled Drive Optimization | `task.scheduleddefrag.disabled` | Scheduled Tasks | Moderate | ScheduledTasks, Performance, Storage, Gaming | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 198 | Disable Windows Error Reporting Queue | `task.queuereporting.disabled` | Scheduled Tasks | Moderate | ScheduledTasks, Privacy, ErrorReporting | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 199 | Disable Windows Experience Index Assessment (WinSAT) | `task.winsat.disabled` | Scheduled Tasks | Moderate | ScheduledTasks, Performance, Maintenance | no | `ScheduledTaskTweaks.cs` | `TASKS` |
| 200 | AMD: Disable PCIe ASPM for GPU | `gpu.amd-disable-aspm` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 201 | AMD: Disable ULPS | `gpu.amd-disable-ulps` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 202 | AMD: Disable Video Clock Gating | `gpu.amd-disable-video-clock-gating` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 203 | AMD: Enable Compute Preemption | `gpu.amd-enable-compute-preemption` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 204 | Increase GPU TDR DDI Delay | `gpu.tdr-ddi-delay` | GPU | Moderate | GPU, Stability, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 205 | Increase GPU TDR Delay | `gpu.tdr-delay` | GPU | Moderate | GPU, Stability, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 206 | Intel: Disable Adaptive VSync | `gpu.intel-disable-adaptive-vsync` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 207 | Intel: Disable Async Flips | `gpu.intel-disable-async-flips` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 208 | NVIDIA: Disable Async P-States | `gpu.nvidia-disable-async-pstates` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 209 | NVIDIA: Enable Driver Preemption | `gpu.nvidia-enable-preemption` | GPU | Moderate | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 210 | AMD: Disable GPU Power Gating | `gpu.amd-disable-power-gating` | GPU | Risky | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 211 | Enable MSI Mode for the Display Adapter | `gpu.msi-mode-display` | GPU | Risky | GPU, Gaming, Latency, MSI | yes | `GpuTweaks.cs` | `GPU` |
| 212 | NVIDIA: Disable Dynamic P-States | `gpu.nvidia-disable-dynamic-pstate` | GPU | Risky | GPU, Gaming | yes | `GpuTweaks.cs` | `GPU` |
| 213 | Disable Activity History | `privacy.disable-activity-history` | Privacy & AI | Safe | Privacy, Telemetry | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 214 | Disable Advertising ID | `privacy.disable-advertising-id` | Privacy & AI | Safe | Privacy, Telemetry | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 215 | Disable App Launch Tracking | `privacy.disable-app-launch-tracking` | Privacy & AI | Safe | Privacy | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 216 | Disable Click to Do | `privacy.disable-click-to-do` | Privacy & AI | Safe | Privacy, AI, Windows11 | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 217 | Disable Clipboard Sync | `privacy.disable-clipboard-sync` | Privacy & AI | Safe | Privacy | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 218 | Disable Cloud Content Suggestions | `privacy.disable-cloud-content` | Privacy & AI | Safe | Privacy | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 219 | Disable Feedback Requests | `privacy.disable-feedback-requests` | Privacy & AI | Safe | Privacy | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 220 | Disable Inking and Typing Personalization | `privacy.disable-inking-typing` | Privacy & AI | Safe | Privacy, Input | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 221 | Disable Microsoft Edge AI Features | `privacy.disable-edge-ai` | Privacy & AI | Safe | Privacy, AI, Browser | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 222 | Disable Notepad AI Features | `privacy.disable-notepad-ai` | Privacy & AI | Safe | Privacy, AI, Windows11 | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 223 | Disable Paint AI Features | `privacy.disable-paint-ai` | Privacy & AI | Safe | Privacy, AI, Windows11 | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 224 | Disable Tailored Experiences | `privacy.disable-tailored-experiences` | Privacy & AI | Safe | Privacy | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 225 | Disable Windows Copilot | `privacy.disable-copilot` | Privacy & AI | Safe | Privacy, AI, Windows11 | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 226 | Disable Windows Telemetry | `privacy.disable-telemetry` | Privacy & AI | Safe | Privacy, Telemetry | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 227 | Disable Location Tracking | `privacy.disable-location` | Privacy & AI | Moderate | Privacy, Location | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 228 | Disable Online Speech Recognition | `privacy.disable-online-speech` | Privacy & AI | Moderate | Privacy, Voice | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 229 | Disable Recall Snapshots | `privacy.disable-recall` | Privacy & AI | Moderate | Privacy, AI, Recall, Windows11 | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 230 | Disable Windows Consumer Features | `privacy.disable-consumer-features` | Privacy & AI | Moderate | Privacy | no | `PrivacyTweaks.cs` | `PRIVACY` |
| 231 | Disable File Explorer Search History | `ux.disable-explorer-search-history` | User Experience | Safe | UX, Explorer, Privacy | no | `UserExperienceTweaks.cs` | `UX` |
| 232 | Disable Lock Screen Camera | `ux.disable-lock-screen-camera` | User Experience | Safe | UX, Privacy, LockScreen | no | `UserExperienceTweaks.cs` | `UX` |
| 233 | Disable Recent Documents | `ux.disable-recent-documents` | User Experience | Safe | UX, Explorer, Privacy | no | `UserExperienceTweaks.cs` | `UX` |
| 234 | Disable Snap Assist Suggestions | `ux.disable-snap-assist` | User Experience | Safe | UX, Multitasking, Windows11 | no | `UserExperienceTweaks.cs` | `UX` |
| 235 | Disable Start Menu Recommendations | `ux.disable-start-recommendations` | User Experience | Safe | UX, Start, Windows11 | no | `UserExperienceTweaks.cs` | `UX` |
| 236 | Disable Taskbar Animations | `ux.disable-taskbar-animations` | User Experience | Safe | UX, Visuals, Gaming | no | `UserExperienceTweaks.cs` | `UX` |
| 237 | Disable Web Results in Start Search | `ux.disable-start-web-search` | User Experience | Safe | UX, Search, Privacy, Windows11 | no | `UserExperienceTweaks.cs` | `UX` |
| 238 | Disable Window Animations | `ux.disable-window-animations` | User Experience | Safe | UX, Visuals, Gaming | no | `UserExperienceTweaks.cs` | `UX` |
| 239 | Force Dark Mode for Apps and Windows | `ux.force-dark-mode` | User Experience | Safe | UX, Theme, Visuals | no | `UserExperienceTweaks.cs` | `UX` |
| 240 | Hide Taskbar Widgets Button | `ux.disable-taskbar-widgets-button` | User Experience | Safe | UX, Taskbar, Windows11 | no | `UserExperienceTweaks.cs` | `UX` |
| 241 | Show File Extensions | `ux.show-file-extensions` | User Experience | Safe | UX, Explorer | no | `UserExperienceTweaks.cs` | `UX` |
| 242 | Show Hidden Files | `ux.show-hidden-files` | User Experience | Moderate | UX, Explorer | no | `UserExperienceTweaks.cs` | `UX` |
| 243 | Use Classic Context Menu | `ux.classic-context-menu` | User Experience | Moderate | UX, Explorer, Windows11 | no | `UserExperienceTweaks.cs` | `UX` |
| 244 | Fortnite: Disable Engine VSync | `fortnite.disable-vsync-engine` | Fortnite | Safe | Fortnite, Gaming | no | `FortniteTweaks.cs` | `FORTNITE` |
| 245 | Fortnite: Disable Motion Blur | `fortnite.disable-motion-blur` | Fortnite | Safe | Fortnite, Gaming | no | `FortniteTweaks.cs` | `FORTNITE` |
| 246 | Fortnite: Prefer High-Performance GPU | `fortnite.high-performance-gpu` | Fortnite | Safe | Fortnite, Gaming, GPU | no | `FortniteTweaks.cs` | `FORTNITE` |
| 247 | Fortnite: Safe IFEO Priority for Game Process | `fortnite.ifeo-shipping-priority` | Fortnite | Safe | Fortnite, Gaming, Priority, AntiCheat | no | `FortniteTweaks.cs` | `FORTNITE` |
| 248 | Fortnite: Safe IFEO Priority for Launcher | `fortnite.ifeo-launcher-priority` | Fortnite | Safe | Fortnite, Gaming, Priority, AntiCheat | no | `FortniteTweaks.cs` | `FORTNITE` |
| 249 | Fortnite: Competitive GameUserSettings | `fortnite.performance-game-user-settings` | Fortnite | Moderate | Fortnite, Gaming | no | `FortniteTweaks.cs` | `FORTNITE` |
| 250 | Fortnite: Disable Fullscreen Optimizations | `fortnite.disable-fullscreen-optimizations` | Fortnite | Moderate | Fortnite, Gaming, Fullscreen, Latency | no | `FortniteTweaks.cs` | `FORTNITE` |
| 251 | Fortnite: Disable Texture Streaming | `fortnite.disable-texture-streaming` | Fortnite | Moderate | Fortnite, Gaming | no | `FortniteTweaks.cs` | `FORTNITE` |
| 252 | Fortnite: Reduce One-Frame Thread Lag | `fortnite.reduce-frame-thread-lag` | Fortnite | Moderate | Fortnite, Gaming | no | `FortniteTweaks.cs` | `FORTNITE` |

## Notes on the catalog

- **Performance (41):** includes Game DVR, Game Mode, HAGS, timers, MMCSS, IFEO, fullscreen optimizations, power throttling, core parking, VBS/memory integrity, Spectre/Meltdown mitigations (Risky), a Defender folder-exclusion tweak, and Defender real-time protection off (Risky).
- **Network (34):** includes Nagle, TCP autotuning, congestion provider, DNS presets, Teredo, IPv6, LSO/RSC with captured adapter lists, NetBIOS, and DSCP 46 QoS policies.
- **Power (16):** includes `power.aurora-powerplan`, hibernation, Fast Startup, USB selective suspend, processor state, PCIe ASPM, wake timers, and timeouts.
- **Debloat (53):** 40 installed AppX removals, 12 provisioned-package removals, and the Recall optional-feature toggle. Microsoft Store and protected system packages are excluded. Checklist removals create ad-hoc revert records so Revert All restores packages whose files remain.
- **Services (36):** each records the original startup type and restores it on revert. A service already in the target state is shown as "already set" with a normal Apply action, and Revert is offered only when a revert record exists.
- **Scheduled Tasks (19):** each re-enables the task if it was enabled before.
- **GPU (13):** vendor display-class tweaks (NVIDIA, AMD, Intel), TDR delays, and MSI mode. Vendor-specific entries use conditions and fail open when hardware is unknown.
- **Privacy & AI (18):** telemetry, advertising ID, activity history, Copilot, Recall, and AI feature switches.
- **User Experience (13):** visual effects, Explorer, Start/search, and dark mode. Exact duplicates of Performance tweaks (transparency, menu delay, Aero Shake, Explorer startup delay) were removed so two cards never fight over one setting.
- **Fortnite (9):** backed-up INI edits, IFEO priority tweaks (`CpuPriorityClass = 5`, Below Normal only), fullscreen optimizations, and GPU preference. Launch arguments and the Performance Mode rendering mode are set manually in the Epic Games Launcher; Aurora does not edit anti-cheat binaries or the launcher UI.
- Some tweaks require a reboot; the UI shows that flag. Conditions (X3D, GPU vendor, build, laptop, RAM) are evaluated at runtime and fail open when host data is unknown.
