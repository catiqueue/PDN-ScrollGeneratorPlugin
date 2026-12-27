<#
.SYNOPSIS
Builds the Scroll Ornament plugin in Release mode, copies the merged ScrollGenerator.dll into
Paint.NET's Effects folder (with administrator privileges), and launches Paint.NET.

.DESCRIPTION
Run from any PowerShell session:
  powershell -NoProfile -ExecutionPolicy Bypass -File .\deploy-release.ps1

The script:
  1. Builds ScrollGeneratorEffect.sln in Release mode, producing the trimmed/merged single-DLL
     output bin\Release\net11.0-windows\ScrollGenerator.dll.
  2. Locates the Paint.NET installation via scripts\Find-PaintDotNet.ps1 (or -PaintDotNetDir).
  3. Stops any running Paint.NET instance so the installed plugin DLL is not locked.
  4. Requests UAC elevation only for the copy into Program Files, overwriting any existing
     ScrollGenerator.dll in the Effects folder (other files there are left untouched).
  5. Launches Paint.NET from the original non-elevated session.

.PARAMETER PaintDotNetDir
Optional explicit Paint.NET installation directory. When omitted, scripts\Find-PaintDotNet.ps1
is used to locate it.

.PARAMETER NoLaunch
Skips launching Paint.NET after the copy.
#>
[CmdletBinding()]
param(
  # Internal switch used by the elevated child process to perform only the file copy.
  [switch]$ElevatedCopy,
  # Source DLL passed to the elevated child process.
  [string]$SourcePath,
  # Destination DLL path passed to the elevated child process.
  [string]$DestinationPath,
  # Optional explicit Paint.NET installation directory.
  [string]$PaintDotNetDir,
  # Do not start Paint.NET after deploying.
  [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'

$ReleaseDllName = 'ScrollGenerator.dll'

# Copies the built DLL to the destination, creating the folder and overwriting any existing file.
function Copy-ReleaseDll {
  param(
    [Parameter(Mandatory)][string]$From,
    [Parameter(Mandatory)][string]$To
  )

  if (-not (Test-Path -LiteralPath $From -PathType Leaf)) {
    throw "Release output not found: $From"
  }

  $parent = Split-Path -Parent $To
  if (-not (Test-Path -LiteralPath $parent -PathType Container)) {
    New-Item -ItemType Directory -Path $parent -Force | Out-Null
  }

  # -Force replaces the existing installed plugin DLL every time. Only this one file is touched;
  # the Effects folder contains other plugins and must not be cleared.
  Copy-Item -LiteralPath $From -Destination $To -Force
  if (-not (Test-Path -LiteralPath $To -PathType Leaf)) {
    throw "Copy failed; destination does not exist: $To"
  }

  Write-Host 'Copied plugin DLL:'
  Write-Host "  From: $From"
  Write-Host "  To:   $To"
}

# Elevated child mode: perform only the copy and exit without building or launching Paint.NET.
if ($ElevatedCopy) {
  if ([string]::IsNullOrWhiteSpace($SourcePath) -or [string]::IsNullOrWhiteSpace($DestinationPath)) {
    throw '-ElevatedCopy requires -SourcePath and -DestinationPath.'
  }
  Copy-ReleaseDll -From $SourcePath -To $DestinationPath
  exit 0
}

$repoRoot = $PSScriptRoot
$solution = Join-Path $repoRoot 'ScrollGeneratorEffect.sln'
if (-not (Test-Path -LiteralPath $solution -PathType Leaf)) {
  throw "Solution not found: $solution"
}

$findScript = Join-Path $repoRoot 'scripts\Find-PaintDotNet.ps1'
if (-not (Test-Path -LiteralPath $findScript -PathType Leaf)) {
  throw "Paint.NET discovery script not found: $findScript"
}

# Always build Release so the single-DLL output is current before deployment.
Write-Host 'Building Release single-DLL output...'
& dotnet build $solution -c Release --nologo
if ($LASTEXITCODE -ne 0) {
  throw "Release build failed with exit code $LASTEXITCODE."
}

$releaseDll = Join-Path $repoRoot "bin\Release\net11.0-windows\$ReleaseDllName"
if (-not (Test-Path -LiteralPath $releaseDll -PathType Leaf)) {
  throw "Release single-DLL output not found: $releaseDll"
}

# Locate Paint.NET via the shared discovery script.
$findProcessArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $findScript)
if (-not [string]::IsNullOrWhiteSpace($PaintDotNetDir)) {
  $findProcessArgs += @('-PaintDotNetDir', $PaintDotNetDir)
}
$paintNetDir = (& powershell.exe @findProcessArgs | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($paintNetDir)) {
  throw 'Could not locate Paint.NET. Set PaintDotNetRuntimeDir or PAINTDOTNET_DIR, or pass -PaintDotNetDir.'
}
$paintNetDir = $paintNetDir.Trim().TrimEnd('\', '/')
Write-Host "Paint.NET directory: $paintNetDir"

$paintNetExe = Join-Path $paintNetDir 'PaintDotNet.exe'
if (-not (Test-Path -LiteralPath $paintNetExe -PathType Leaf)) {
  throw "Paint.NET executable not found: $paintNetExe"
}

$destinationDll = Join-Path $paintNetDir "Effects\$ReleaseDllName"

# Stop an existing instance so the installed plugin DLL is not locked.
$running = @(Get-Process -Name 'PaintDotNet' -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
  Write-Host 'Stopping running Paint.NET instance(s)...'
  foreach ($process in $running) {
    try {
      $null = $process.CloseMainWindow()
    } catch {
      # Ignore and force-stop below if needed.
    }
  }
  foreach ($process in $running) {
    if (-not $process.WaitForExit(5000)) {
      Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    }
  }
}

# Check whether the current session already has administrator privileges.
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if ($isAdmin) {
  Copy-ReleaseDll -From $releaseDll -To $destinationDll
} else {
  Write-Host 'Requesting administrator privileges for the copy...'
  # Quote every path because the destination folder contains spaces.
  $elevatedArgs = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -ElevatedCopy -SourcePath `"$releaseDll`" -DestinationPath `"$destinationDll`""
  try {
    $elevatedProcess = Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList $elevatedArgs -Wait -PassThru
  } catch {
    throw "Administrator elevation was cancelled or failed: $($_.Exception.Message)"
  }
  if ($elevatedProcess.ExitCode -ne 0) {
    throw "Elevated copy failed with exit code $($elevatedProcess.ExitCode)."
  }
}

if ($NoLaunch) {
  Write-Host 'Skipping Paint.NET launch (-NoLaunch).'
  exit 0
}

# Launch Paint.NET after the updated plugin DLL is in place.
Start-Process -FilePath $paintNetExe
Write-Host 'Launched Paint.NET.'
