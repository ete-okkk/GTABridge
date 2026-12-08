#Requires -Version 5.1
<#
.SYNOPSIS
    Builds the GTABridge NuGet packages (SDK and template).

.DESCRIPTION
    Builds GTABridge in Release with XML documentation (IntelliSense in the package)
    and packages:
      - GTABridge.VC            -> GTABridge.dll + build/ (Deploy target)
      - GTABridge.VC.Templates  -> `dotnet new gtabridge-plugin` template

.EXAMPLE
    .\pack.ps1
    .\pack.ps1 -Version 1.0.0 -Output D:\nuget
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
    $versionArg = @()
    if ($Version) { $versionArg = @("-p:Version=$Version") }

    Write-Host "[pack] GTABridge ($Configuration)" -ForegroundColor Cyan
    dotnet build "GTABridge\GTABridge.csproj" -c $Configuration `
        -p:GenerateDocumentationFile=true -p:NoWarn=1591 @versionArg `
        --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed ($LASTEXITCODE)" }

    $xml = Join-Path $root "GTABridge\bin\$Configuration\GTABridge.xml"
    if (-not (Test-Path $xml)) {
        throw "GTABridge.xml was not generated. The package would ship without IntelliSense."
    }

    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    # With an explicit version the previous package is deleted: `dotnet pack` is incremental and,
    # if the project did not change, it reuses the .nupkg with the old commit/metadata.
    if ($Version) {
        Get-ChildItem $outDir -Filter "GTABridge.*.$Version.nupkg" -ErrorAction SilentlyContinue |
            Remove-Item -Force
    }

    Write-Host "[pack] GTABridge.VC" -ForegroundColor Cyan
    $loader = Join-Path $root "GTABridgeLoader\prebuilt\GTABridgeLoader.asi"
    if (-not (Test-Path $loader)) {
        Write-Host "  warning: GTABridgeLoader\prebuilt\GTABridgeLoader.asi is missing; the package will ship without the loader." -ForegroundColor Yellow
    }
    dotnet pack "packaging\GTABridge.VC\GTABridge.VC.csproj" -c $Configuration `
        -o $outDir @versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack (SDK) failed ($LASTEXITCODE)" }

    Write-Host "[pack] GTABridge.VC.Templates" -ForegroundColor Cyan
    dotnet pack "packaging\GTABridge.VC.Templates\GTABridge.VC.Templates.csproj" -c $Configuration `
        -o $outDir @versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack (templates) failed ($LASTEXITCODE)" }

    Write-Host ""
    Get-ChildItem $outDir -Filter *.nupkg | ForEach-Object {
        Write-Host ("  {0}  ({1:N0} KB)" -f $_.Name, ($_.Length / 1KB)) -ForegroundColor Green
    }

    $templates = Get-ChildItem $outDir -Filter "GTABridge.VC.Templates.*.nupkg" |
        Sort-Object LastWriteTime | Select-Object -Last 1
    if ($templates) {
        Write-Host ""
        Write-Host "Template ready. To install it from these local packages:" -ForegroundColor Cyan
        Write-Host "  dotnet new install `"$($templates.FullName)`""
        Write-Host "  dotnet new gtabridge-plugin -n MyMod --Artifacts `"$outDir`""
    }
}
finally {
    Pop-Location
}
