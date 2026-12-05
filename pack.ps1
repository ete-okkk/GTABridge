#Requires -Version 5.1
<#
.SYNOPSIS
    Construye los paquetes NuGet de GTABridge (SDK y plantilla).

.DESCRIPTION
    Compila GTABridge en Release con documentacion XML (IntelliSense en el paquete)
    y empaqueta:
      - GTABridge.VC            -> GTABridge.dll + build/ (target Deploy)
      - GTABridge.VC.Templates  -> plantilla `dotnet new gtabridge-plugin`

.EJEMPLO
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
    if ($LASTEXITCODE -ne 0) { throw "dotnet build fallo ($LASTEXITCODE)" }

    $xml = Join-Path $root "GTABridge\bin\$Configuration\GTABridge.xml"
    if (-not (Test-Path $xml)) {
        throw "No se genero GTABridge.xml. El paquete se empaquetaria sin IntelliSense."
    }

    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    # Con version explicita se borra el paquete previo: `dotnet pack` es incremental y, si el
    # proyecto no cambio, reutiliza el .nupkg con el commit/metadatos viejos.
    if ($Version) {
        Get-ChildItem $outDir -Filter "GTABridge.*.$Version.nupkg" -ErrorAction SilentlyContinue |
            Remove-Item -Force
    }

    Write-Host "[pack] GTABridge.VC" -ForegroundColor Cyan
    $loader = Join-Path $root "GTABridgeLoader\prebuilt\GTABridgeLoader.asi"
    if (-not (Test-Path $loader)) {
        Write-Host "  aviso: falta GTABridgeLoader\prebuilt\GTABridgeLoader.asi; el paquete saldra sin loader." -ForegroundColor Yellow
    }
    dotnet pack "packaging\GTABridge.VC\GTABridge.VC.csproj" -c $Configuration `
        -o $outDir @versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack (SDK) fallo ($LASTEXITCODE)" }

    Write-Host "[pack] GTABridge.VC.Templates" -ForegroundColor Cyan
    dotnet pack "packaging\GTABridge.VC.Templates\GTABridge.VC.Templates.csproj" -c $Configuration `
        -o $outDir @versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack (templates) fallo ($LASTEXITCODE)" }

    Write-Host ""
    Get-ChildItem $outDir -Filter *.nupkg | ForEach-Object {
        Write-Host ("  {0}  ({1:N0} KB)" -f $_.Name, ($_.Length / 1KB)) -ForegroundColor Green
    }

    $templates = Get-ChildItem $outDir -Filter "GTABridge.VC.Templates.*.nupkg" |
        Sort-Object LastWriteTime | Select-Object -Last 1
    if ($templates) {
        Write-Host ""
        Write-Host "Plantilla lista. Para instalarla desde estos paquetes locales:" -ForegroundColor Cyan
        Write-Host "  dotnet new install `"$($templates.FullName)`""
        Write-Host "  dotnet new gtabridge-plugin -n MiMod --Artifacts `"$outDir`""
    }
}
finally {
    Pop-Location
}
