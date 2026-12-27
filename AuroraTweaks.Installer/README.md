# Aurora Tweaks Installer

Inno Setup script, dark-mode helper code, and monochrome branding for **Aurora Tweaks 1.0.0**.

## Download the built installer

The GitHub Actions workflow (`.github/workflows/build-installer.yml`) builds this installer on a Windows runner and attaches it to the repository release:

- [AuroraTweaks-Setup.exe](https://github.com/testmann677-droid/aurora-tweaks/releases/latest/download/AuroraTweaks-Setup.exe)
- [SHA256SUMS.txt](https://github.com/testmann677-droid/aurora-tweaks/releases/latest/download/SHA256SUMS.txt)

The local build steps below are for reproducing the installer on your own Windows machine.

## Requirements

- **Inno Setup 6.7 or newer** (Unicode). The script uses the built-in dark wizard (`WizardStyle=modern dark`)
  and `WizardBackColor`, which were added in 6.7. It is written for 6.7.4.
- **.NET 10 SDK** for the `dotnet publish` step.
- **Windows 10 version 1809 (build 17763) or newer, x64**, to run the installer.
- The app targets `net10.0-windows10.0.17763.0` with `UseWPF=true` and is published self-contained,
  so the target PC does not need a separate .NET runtime.

## Build

From a Windows PowerShell prompt in this folder:

```powershell
.\build-installer.ps1
```

The script:

1. Runs `dotnet publish AuroraTweaks\AuroraTweaks.csproj -c Release -r win-x64 --self-contained true -o artifacts\publish`
   from the repository root.
2. Checks that `artifacts\publish\AuroraTweaks.exe` exists.
3. Finds `ISCC.exe` (or uses `-IsccPath`), checks that it is version 6.7+,
   and compiles `AuroraTweaks.iss`.
4. Writes `Output\AuroraTweaks-Setup.exe`.

Options:

```powershell
.\build-installer.ps1 -IsccPath "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
.\build-installer.ps1 -SkipPublish
.\build-installer.ps1 -Configuration Release -Runtime win-x64
```

Direct compile (after publishing):

```bat
ISCC.exe /DMyAppSource="C:\path\to\repo\artifacts\publish" AuroraTweaks.iss
```

### Linux / macOS helper

`build-installer.sh` publishes the app with `dotnet publish` and then looks for an Inno Setup compiler.
Inno Setup is a Windows program, so on Linux the script stops with instructions unless `ISCC_PATH`
points to a native wrapper or to `ISCC.exe` with Wine installed. Either build on Windows, run ISCC under
Wine, or copy the repository (including `artifacts/publish`) to a Windows build host.

```bash
DOTNET=/path/to/dotnet ./build-installer.sh
```

## What the installer does

- Installs to `{autopf}\Aurora Tweaks` (normally `C:\Program Files\Aurora Tweaks`), with 64-bit mode on x64.
- Keeps the destination page visible (`DisableDirPage=no`) so the folder can be changed.
  **Note:** Inno Setup has no `AllowDirChange` directive; `DisableDirPage=no` is the supported way to allow changes.
- Requests administrator rights (`PrivilegesRequired=admin`). The app also requires elevation through `app.manifest`.
- Collapses the Program Group page; creates top-level shortcuts directly under Desktop and/or Start Menu.
- Shows a custom **Installation options** page with four checkboxes:
  - Create a Desktop shortcut (default: on)
  - Create a Start Menu shortcut (default: on)
  - Launch Aurora Tweaks after installation (default: on for interactive installs, never for silent installs)
  - Create a System Restore checkpoint after installation (default: off; runs `Checkpoint-Computer`, non-fatal)
- Uses the built-in Inno dark wizard with `#0A0A0A` backgrounds, plus custom 24-bit monochrome wizard bitmaps
  and a multi-size monochrome `setup.ico`. When Setup falls back to a non-dark style (for example `/NOSTYLE`),
  `ApplyAuroraPalette` in `[Code]` paints wizard surfaces `#0A0A0A` / `#141414` with white and gray text.
  High-contrast mode keeps the user's system colors.
- Installs all publish output except `.pdb` files, with recursive subdirectories.
- Uninstaller removes installed files and shortcuts. It does **not** delete `%localappdata%\AuroraTweaks`:
  revert records, registry backups, tools backups, logs, and settings stay there. A message after uninstall
  tells the user where to find them.

### Silent install

```bat
AuroraTweaks-Setup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

Silent installs keep both shortcuts on and skip the restore point and app launch. Override with
`/MERGETASKS` only if tasks are added later; this script uses custom-page checkboxes (`Check:` functions)
instead of `[Tasks]`.

## Files

| Path | Purpose |
|---|---|
| `AuroraTweaks.iss` | Inno Setup script |
| `Assets\wizard.bmp` | 164x314 24-bit left wizard panel |
| `Assets\wizard-small.bmp` | 55x55 24-bit top-right wizard mark |
| `Assets\setup.ico` | Multi-size 32-bit icon (16, 32, 48, 64, 256) |
| `tools\generate_assets.py` | Reproducible artwork generator (standard-library Python only) |
| `build-installer.ps1` | Windows publish + compile script |
| `build-installer.sh` | Linux/macOS publish helper and ISCC/Wine check |
| `Output\` | Created by ISCC; contains `AuroraTweaks-Setup.exe` |

Regenerate artwork:

```bash
python3 tools/generate_assets.py
```

## Verification status

- Verified locally: script sections and referenced files, `[Setup]` directive names against the Inno Setup 6.7.4
  help index, Pascal Script property names against the 6.7.4 `Setup.WizardForm.pas` / `isxclasses.pas` definitions,
  BMP headers/dimensions/bit depth, and ICO directory entries.
- Not run: `ISCC.exe` compilation and the installer UI, because Inno Setup is not installed in this Linux workspace.
  Run `build-installer.ps1` on Windows with Inno Setup 6.7+ to confirm the compiled wizard and test install/uninstall.
