#Requires -Version 5.1
<#
.SYNOPSIS
    Publishes GTABridge DevConsole (self-contained win-x64) and leaves the zip ready.

.DESCRIPTION
    Builds tools\DevConsole\GTABridge.DevConsole (Terminal.Gui 2.6.0, net10.0 x64), publishes
    it self-contained for win-x64 into a staging folder, verifies the PE machine (x64), the
    FileVersion and the runtimeconfig, copies LICENSE/THIRD-PARTY/README and creates:

      artifacts\GTABridge.DevConsole-<version>.zip

    The version is the one declared in the DevConsole .csproj (independent of the SDK
    version). Install the extracted folder at <game>\GTABridge\DevConsole\ and let the SDK
    launch it (GTABRIDGE_CONSOLE_HOST=auto|external) or run it manually with --pid/--pipe.

.PARAMETER Configuration
    Debug or Release. Release by default.

.PARAMETER Output
    Artifacts folder (relative to the repo root). artifacts by default.

.PARAMETER Version
    Version to publish. The .csproj one by default.
#>
[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Output = "artifacts",
    [string]$Version
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Push-Location $root
try {
    $project = Join-Path $root "tools\DevConsole\GTABridge.DevConsole\GTABridge.DevConsole.csproj"
    if (-not (Test-Path -LiteralPath $project)) {
        throw "$project does not exist"
    }

    if (-not $Version) {
        [xml]$projectXml = Get-Content -LiteralPath $project
        $versionNode = $projectXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1
        if (-not $versionNode) {
            throw "The DevConsole .csproj does not declare <Version>; pass -Version."
        }
        $Version = $versionNode.Version
    }
    if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z\.\-]+)?$') {
        throw "Version '$Version' does not look like a version (expected X.Y.Z or X.Y.Z-suffix)."
    }

    $coreProject = Join-Path $root "tools\DevConsole\GTABridge.DevConsole.Core\GTABridge.DevConsole.Core.csproj"
    [xml]$coreXml = Get-Content -LiteralPath $coreProject
    $coreNode = $coreXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1
    if (-not $coreNode -or $coreNode.Version -ne $Version) {
        throw "Version mismatch: DevConsole $Version, Core $($coreNode.Version). Bump both."
    }

    Write-Host "[console] publishing $Version ($Configuration, self-contained win-x64)" -ForegroundColor Cyan
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    $stage = Join-Path $outDir "console-$Version"
    if (Test-Path -LiteralPath $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }

    dotnet publish $project -c $Configuration -r win-x64 --self-contained true `
        -p:Version=$Version -o $stage --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed ($LASTEXITCODE)"
    }

    $exe = Join-Path $stage "GTABridge.DevConsole.exe"
    $core = Join-Path $stage "GTABridge.DevConsole.Core.dll"
    $runtimeConfig = Join-Path $stage "GTABridge.DevConsole.runtimeconfig.json"
    foreach ($required in @($exe, $core, $runtimeConfig)) {
        if (-not (Test-Path -LiteralPath $required)) {
            throw "Published output is missing $(Split-Path $required -Leaf)"
        }
    }

    $bytes = [System.IO.File]::ReadAllBytes($exe)
    $peOffset = [BitConverter]::ToInt32($bytes, 0x3C)
    $machine = [BitConverter]::ToUInt16($bytes, $peOffset + 4)
    if ($machine -ne 0x8664) {
        throw ("GTABridge.DevConsole.exe is not x64 (PE machine 0x{0:X4})" -f $machine)
    }
    $fileVersion = (Get-Item -LiteralPath $exe).VersionInfo.FileVersion
    if ($fileVersion -ne $Version -and $fileVersion -ne "$Version.0") {
        throw "GTABridge.DevConsole.exe FileVersion '$fileVersion' does not match '$Version'"
    }
    $configText = Get-Content -LiteralPath $runtimeConfig -Raw
    if ($configText -notmatch '"includedFrameworks"') {
        throw "The publish is not self-contained (runtimeconfig has no includedFrameworks)."
    }

    foreach ($doc in @("LICENSE", "THIRD-PARTY.md")) {
        $source = Join-Path $root $doc
        if (Test-Path -LiteralPath $source) {
            Copy-Item -LiteralPath $source -Destination $stage
        }
    }
    $readme = Join-Path $root "tools\DevConsole\README.md"
    if (Test-Path -LiteralPath $readme) {
        Copy-Item -LiteralPath $readme -Destination (Join-Path $stage "README.md")
    }

    $zip = Join-Path $outDir "GTABridge.DevConsole-$Version.zip"
    if (Test-Path -LiteralPath $zip) {
        Remove-Item -LiteralPath $zip -Force
    }
    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
    Remove-Item -LiteralPath $stage -Recurse -Force

    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    Write-Host ("  {0}  ({1:N1} MB)" -f (Split-Path $zip -Leaf), ((Get-Item -LiteralPath $zip).Length / 1MB)) -ForegroundColor Green
    Write-Host "  version $Version  PE x64  runtimeconfig self-contained"
    Write-Host "  sha256  $hash"
    Write-Host ""
    Write-Host "  zip: $zip" -ForegroundColor Green
}
finally {
    Pop-Location
}
