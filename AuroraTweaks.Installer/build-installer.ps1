#Requires -Version 5.1
<#
.SYNOPSIS
    Builds the Aurora Tweaks self-contained app and its Inno Setup installer.

.DESCRIPTION
    Publishes AuroraTweaks.csproj for win-x64, checks the output for AuroraTweaks.exe,
    then runs Inno Setup 6.7+ (ISCC.exe) against AuroraTweaks.iss.

.PARAMETER Configuration
    Build configuration for dotnet publish. Default: Release.

.PARAMETER Runtime
    Target runtime identifier. Default: win-x64.

.PARAMETER IsccPath
    Full path to ISCC.exe. If omitted, common install locations and PATH are searched.

.PARAMETER SkipPublish
    Reuse the existing artifacts\publish folder instead of publishing again.

.EXAMPLE
    .\build-installer.ps1

.EXAMPLE
    .\build-installer.ps1 -IsccPath "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
#>
[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$IsccPath = "",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"

$installerDir = $PSScriptRoot
$repoRoot = Split-Path -Parent $installerDir
$project = Join-Path $repoRoot "AuroraTweaks\AuroraTweaks.csproj"
$publishDir = Join-Path $repoRoot "artifacts\publish"
$issFile = Join-Path $installerDir "AuroraTweaks.iss"

if (-not (Test-Path -LiteralPath $project)) {
    throw "Aurora Tweaks project was not found at: $project"
}

if (-not $SkipPublish) {
    if (-not (Get-Command "dotnet" -ErrorAction SilentlyContinue)) {
        throw ".NET 10 SDK was not found. Install it and make sure 'dotnet' is on PATH."
    }

    if (Test-Path -LiteralPath $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $publishDir -Force | Out-Null

    Write-Host "Publishing Aurora Tweaks ($Configuration, $Runtime)..."
    & dotnet publish $project -c $Configuration -r $Runtime --self-contained true -o $publishDir
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }
}

$appExe = Join-Path $publishDir "AuroraTweaks.exe"
if (-not (Test-Path -LiteralPath $appExe)) {
    throw "Publish output is incomplete. Missing: $appExe"
}

if ([string]::IsNullOrWhiteSpace($IsccPath)) {
    $candidates = @()
    if (${env:ProgramFiles(x86)}) {
        $candidates += (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe")
    }
    if ($env:ProgramFiles) {
        $candidates += (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
    }
    $command = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
    if ($command) {
        $candidates += $command.Source
    }
    $IsccPath = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}

if ([string]::IsNullOrWhiteSpace($IsccPath) -or -not (Test-Path -LiteralPath $IsccPath)) {
    throw "ISCC.exe was not found. Install Inno Setup 6.7 or newer (https://jrsoftware.org/isdl.php) or pass -IsccPath."
}

# The script uses WizardBackColor and the built-in dark wizard, added in Inno Setup 6.7.
# Some CI images ship ISCC.exe without version metadata (ProductVersion 0.0.0.0). In that
# case, continue and let ISCC validate the script: an older compiler will reject the
# 6.7-only directives with a clear error.
$versionText = (Get-Item -LiteralPath $IsccPath).VersionInfo.ProductVersion
if ($versionText -and $versionText -match '^(\d+)\.(\d+)') {
    $major = [int]$Matches[1]
    $minor = [int]$Matches[2]
    if ($major -ge 1 -and ($major -lt 6 -or ($major -eq 6 -and $minor -lt 7))) {
        throw "Inno Setup 6.7 or newer is required for dark mode and WizardBackColor. Found $versionText at $IsccPath."
    }
    if ($major -eq 0) {
        Write-Host "ISCC.exe has no usable version metadata (reported $versionText); continuing and letting ISCC validate the script."
    }
}

Write-Host "Compiling installer with: $IsccPath"
$previousErrorAction = $ErrorActionPreference
$ErrorActionPreference = "Continue"
$isccOutput = & $IsccPath "/DMyAppSource=$publishDir" $issFile 2>&1 | ForEach-Object { "$_" }
$isccExit = $LASTEXITCODE
$ErrorActionPreference = $previousErrorAction
$isccOutput | ForEach-Object { Write-Host $_ }
if ($isccExit -ne 0) {
    $tail = ($isccOutput | Select-Object -Last 8) -join " | "
    throw "ISCC failed with exit code $isccExit. Output: $tail"
}

$output = Join-Path $installerDir "Output\AuroraTweaks-Setup.exe"
if (-not (Test-Path -LiteralPath $output)) {
    throw "ISCC reported success but the installer was not found at: $output"
}

$sizeMb = [math]::Round((Get-Item -LiteralPath $output).Length / 1MB, 1)
Write-Host "Installer created: $output ($sizeMb MB)"
