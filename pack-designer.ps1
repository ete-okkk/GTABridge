#Requires -Version 5.1
<#
.SYNOPSIS
    Publishes GTABridge Designer and leaves the zip ready for the release.

.DESCRIPTION
    Builds the designer in Release (net48, x86), publishes it into a temporary folder,
    removes the symbols, adds README/LICENSE/THIRD-PARTY and generates:

      artifacts\GTABridge.Designer-<version>.zip

    The default version is the one from the designer .csproj, independent of the SDK one.
    The executable is checked to be x86 (PE machine 0x014C): the plugins, GTABridge.dll and
    EasyHook are marked 32BITREQUIRED, so a 64-bit designer cannot load them.

.PARAMETER Configuration
    Debug or Release. Release by default.

.PARAMETER Output
    Artifacts folder (relative to the repo root). artifacts by default.

.PARAMETER Version
    Version to publish. The .csproj one by default.

.EXAMPLE
    .\pack-designer.ps1

.EXAMPLE
    .\pack-designer.ps1 -Version 0.1.3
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
    $project = Join-Path $root "tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj"
    if (-not (Test-Path -LiteralPath $project)) {
        throw "$project does not exist"
    }

    if (-not $Version) {
        [xml]$projectXml = Get-Content -LiteralPath $project
        $versionNode = $projectXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1
        if (-not $versionNode) {
            throw "The designer .csproj does not declare <Version>; pass -Version."
        }
        $Version = $versionNode.Version
    }

    if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z\.\-]+)?$') {
        throw "Version '$Version' does not look like a version (expected X.Y.Z or X.Y.Z-suffix)."
    }

    Write-Host "[designer] publishing $Version ($Configuration)" -ForegroundColor Cyan
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    $stage = Join-Path $outDir "designer-$Version"
    if (Test-Path -LiteralPath $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }

    dotnet publish $project -c $Configuration -o $stage -p:Version=$Version --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed ($LASTEXITCODE)"
    }

    # Symbols are not shipped: the zip is an end-user tool, not a debug package.
    Get-ChildItem -LiteralPath $stage -Filter "*.pdb" | Remove-Item -Force

    $exe = Join-Path $stage "GTABridge.Designer.exe"
    if (-not (Test-Path -LiteralPath $exe)) {
        throw "GTABridge.Designer.exe was not published."
    }

    # PE machine: 0x014C is x86. A 64-bit build would run but never load the 32-bit plugin.
    $bytes = [System.IO.File]::ReadAllBytes($exe)
    $peOffset = [BitConverter]::ToInt32($bytes, 0x3C)
    $machine = [BitConverter]::ToUInt16($bytes, $peOffset + 4)
    if ($machine -ne 0x014C) {
        throw ("GTABridge.Designer.exe is not x86 (PE machine 0x{0:X4})." -f $machine)
    }

    foreach ($doc in @("LICENSE", "THIRD-PARTY.md")) {
        $source = Join-Path $root $doc
        if (Test-Path -LiteralPath $source) {
            Copy-Item -LiteralPath $source -Destination $stage
        }
    }

    $readme = Join-Path $root "tools\Designer\README.md"
    if (Test-Path -LiteralPath $readme) {
        Copy-Item -LiteralPath $readme -Destination (Join-Path $stage "README.md")
    }

    $zip = Join-Path $outDir "GTABridge.Designer-$Version.zip"
    if (Test-Path -LiteralPath $zip) {
        Remove-Item -LiteralPath $zip -Force
    }

    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
    Remove-Item -LiteralPath $stage -Recurse -Force

    Write-Host ("  {0}  ({1:N1} MB)" -f (Split-Path $zip -Leaf), ((Get-Item -LiteralPath $zip).Length / 1MB)) `
        -ForegroundColor Green
    Write-Host ""
    Write-Host "  zip: $zip" -ForegroundColor Green
}
finally {
    Pop-Location
}
