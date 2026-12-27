; Aurora Tweaks - Inno Setup installer script
; Target: Inno Setup 6.7 or newer (native dark mode, per-page background colors).
; Build: run build-installer.ps1 on Windows, or build-installer.sh with ISCC available.
;
; Notes:
;   - The destination page is kept visible with DisableDirPage=no, and the default
;     directory is {autopf}\Aurora Tweaks.
;   - Setup and Uninstall use the built-in monochrome dark style, with backups left in
;     %localappdata%\AuroraTweaks after uninstall.

#define MyAppName "Aurora Tweaks"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Aurora Tweaks"
#define MyAppExeName "AuroraTweaks.exe"
#define MyAppTagline "Tune. Debloat. Dominate."

; Override with ISCC /DMyAppSource="C:\path\to\publish" if needed.
#ifndef MyAppSource
  #define MyAppSource "..\artifacts\publish"
#endif

[Setup]
; A fixed AppId keeps upgrades and uninstall entries tied to this product.
AppId={{A7E3C1B4-6D2F-4B8A-9C5E-1F0D3A6B8C2E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright=Copyright (C) 2026 {#MyAppPublisher}
VersionInfoVersion=1.0.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup - {#MyAppTagline}
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion=1.0.0.0
VersionInfoCopyright=Copyright (C) 2026 {#MyAppPublisher}

; Install location and privileges.
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableDirPage=no
DisableProgramGroupPage=yes
DisableWelcomePage=no
AllowNoIcons=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763

; Output.
OutputDir=Output
OutputBaseFilename=AuroraTweaks-Setup
Compression=lzma2/max
SolidCompression=yes
SetupLogging=yes
CloseApplications=yes
RestartApplications=no
ChangesAssociations=no

; Branding and monochrome dark wizard.
; WizardBackColor, WizardImageBackColor, and WizardSmallImageBackColor require Inno Setup 6.7+.
WizardStyle=modern dark includetitlebar hidebevels
WizardBackColor=#0A0A0A
WizardImageFile=Assets\wizard.bmp
WizardSmallImageFile=Assets\wizard-small.bmp
WizardImageBackColor=#0A0A0A
WizardSmallImageBackColor=#0A0A0A
WizardImageStretch=no
SetupIconFile=Assets\setup.ico

; Uninstall entry.
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel1=Welcome to [name]
WelcomeLabel2={#MyAppTagline}%n%nAurora Tweaks is a monochrome Windows 10/11 tweaking panel. Every change is recorded so you can revert it later.%n%nThis wizard installs [name/ver] to Program Files. Administrator rights are required. Close other tweaking tools before you continue.
SelectDirDesc=Where should [name] be installed? The default is Program Files.
FinishedHeadingLabel=Installation complete
FinishedLabel=Aurora Tweaks is installed. Tune. Debloat. Dominate.%n%nBackups, revert records and logs are kept in %%localappdata%%\AuroraTweaks and survive uninstall.

[Files]
Source: "{#MyAppSource}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Shortcut choices come from the custom options page (Check functions in [Code]).
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Comment: "{#MyAppTagline}"; Check: WantDesktopShortcut
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Comment: "{#MyAppTagline}"; Check: WantStartMenuShortcut

[Run]
; Optional post-install restore point. Checkpoint-Computer is non-fatal: Windows allows one checkpoint per day.
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -Command ""Checkpoint-Computer -Description 'Aurora Tweaks' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction SilentlyContinue"""; Flags: runhidden waituntilterminated; StatusMsg: "Creating a System Restore checkpoint (Windows allows one per day)..."; Check: WantRestorePointAfterInstall
; Launch the app only when the user selected the option and Setup is interactive.
Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Flags: nowait skipifsilent; Check: WantLaunchAfterInstall

[Code]
var
  OptionsPage: TInputOptionWizardPage;

{ Paint the wizard in the strict Aurora palette when the built-in dark style is not active
  (for example when Setup is started with /NOSTYLE). High-contrast mode keeps its own colors. }
procedure ApplyAuroraPalette;
begin
  if HighContrastActive or IsDarkInstallMode then
    Exit;

  WizardForm.Color := $000A0A0A;
  WizardForm.MainPanel.Color := $000A0A0A;
  WizardForm.WelcomePage.Color := $000A0A0A;
  WizardForm.InnerPage.Color := $000A0A0A;
  WizardForm.FinishedPage.Color := $000A0A0A;

  WizardForm.WelcomeLabel1.Font.Color := clWhite;
  WizardForm.WelcomeLabel2.Font.Color := $00A0A0A0;
  WizardForm.PageNameLabel.Font.Color := clWhite;
  WizardForm.PageDescriptionLabel.Font.Color := $00A0A0A0;
  WizardForm.FinishedHeadingLabel.Font.Color := clWhite;
  WizardForm.FinishedLabel.Font.Color := $00A0A0A0;
  WizardForm.SelectDirLabel.Font.Color := $00A0A0A0;
  WizardForm.SelectDirBrowseLabel.Font.Color := $00A0A0A0;
  WizardForm.DiskSpaceLabel.Font.Color := $006E6E6E;

  WizardForm.DirEdit.Color := $00141414;
  WizardForm.DirEdit.Font.Color := clWhite;
  WizardForm.GroupEdit.Color := $00141414;
  WizardForm.GroupEdit.Font.Color := clWhite;
  WizardForm.ReadyMemo.Color := $00141414;
  WizardForm.ReadyMemo.Font.Color := clWhite;
  WizardForm.TasksList.Color := $00141414;
  WizardForm.TasksList.Font.Color := clWhite;
  WizardForm.ComponentsList.Color := $00141414;
  WizardForm.ComponentsList.Font.Color := clWhite;

  WizardForm.NextButton.Color := $00141414;
  WizardForm.NextButton.Font.Color := clWhite;
  WizardForm.BackButton.Color := $00141414;
  WizardForm.BackButton.Font.Color := clWhite;
  WizardForm.CancelButton.Color := $00141414;
  WizardForm.CancelButton.Font.Color := clWhite;
  WizardForm.DirBrowseButton.Color := $00141414;
  WizardForm.DirBrowseButton.Font.Color := clWhite;
end;

procedure InitializeWizard;
begin
  { Custom options page: four checkboxes, placed after the destination page. }
  OptionsPage := CreateInputOptionPage(
    wpSelectDir,
    'Installation options',
    'Choose shortcuts and finishing touches',
    'Select the options you want. You can change shortcuts later by running this installer again.',
    False, False);

  OptionsPage.Add('Create a &Desktop shortcut');
  OptionsPage.Add('Create a &Start Menu shortcut');
  OptionsPage.Add('&Launch Aurora Tweaks after installation');
  OptionsPage.Add('Create a system &restore point after installation (recommended)');

  OptionsPage.Values[0] := True;
  OptionsPage.Values[1] := True;
  OptionsPage.Values[2] := not WizardSilent;
  OptionsPage.Values[3] := False;

  ApplyAuroraPalette;

  { Style the custom checklist too when the built-in dark style is not active. }
  if (not IsDarkInstallMode) and (not HighContrastActive) then
  begin
    OptionsPage.CheckListBox.Color := $00141414;
    OptionsPage.CheckListBox.Font.Color := clWhite;
    OptionsPage.SubCaptionLabel.Font.Color := $00A0A0A0;
  end;
end;

function WantDesktopShortcut: Boolean;
begin
  Result := False;
  if Assigned(OptionsPage) then
    Result := OptionsPage.Values[0];
end;

function WantStartMenuShortcut: Boolean;
begin
  Result := False;
  if Assigned(OptionsPage) then
    Result := OptionsPage.Values[1];
end;

function WantLaunchAfterInstall: Boolean;
begin
  { Never launch the app from a silent install. }
  Result := False;
  if Assigned(OptionsPage) and (not WizardSilent) then
    Result := OptionsPage.Values[2];
end;

function WantRestorePointAfterInstall: Boolean;
begin
  { Never create a checkpoint from a silent install. }
  Result := False;
  if Assigned(OptionsPage) and (not WizardSilent) then
    Result := OptionsPage.Values[3];
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and (not UninstallSilent) then
  begin
    MsgBox(
      'Aurora Tweaks has been removed.' + #13#10 + #13#10 +
      'Backups, revert records and logs were kept in:' + #13#10 +
      ExpandConstant('{localappdata}\AuroraTweaks') + #13#10 + #13#10 +
      'Remove that folder manually if you want to delete the backups too.',
      mbInformation, MB_OK);
  end;
end;
