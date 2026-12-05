#Requires -Version 5.1
<#
.SYNOPSIS
    Construye los paquetes NuGet de GTASDK.NET (SDK y plantilla).

.DESCRIPTION
    Compila GTASDKNET en Release con documentacion XML (IntelliSense en el paquete)
    y empaqueta:
      - GTASDK.NET.VC            -> GTASDKNET.dll + build/ (target Deploy)
      - GTASDK.NET.VC.Templates  -> plantilla `dotnet new gtasdk-vc-plugin`

.EJEMPLO
    .\pack.ps1
    .\pack.ps1 -Version 1.2.0 -Output D:\nuget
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

    Write-Host "[pack] GTASDKNET ($Configuration)" -ForegroundColor Cyan
    dotnet build "GTASDKNET\GTASDKNET.csproj" -c $Configuration `
        -p:GenerateDocumentationFile=true -p:NoWarn=1591 @versionArg `
        --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet build fallo ($LASTEXITCODE)" }

    $xml = Join-Path $root "GTASDKNET\bin\$Configuration\GTASDKNET.xml"
    if (-not (Test-Path $xml)) {
        throw "No se genero GTASDKNET.xml. El paquete se empaquetaria sin IntelliSense."
    }

    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    Write-Host "[pack] GTASDK.NET.VC" -ForegroundColor Cyan
    dotnet pack "packaging\GTASDK.NET.VC\GTASDK.NET.VC.csproj" -c $Configuration `
        -o $outDir @versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack (SDK) fallo ($LASTEXITCODE)" }

    Write-Host "[pack] GTASDK.NET.VC.Templates" -ForegroundColor Cyan
    dotnet pack "packaging\GTASDK.NET.VC.Templates\GTASDK.NET.VC.Templates.csproj" -c $Configuration `
        -o $outDir @versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack (templates) fallo ($LASTEXITCODE)" }

    Write-Host ""
    Get-ChildItem $outDir -Filter *.nupkg | ForEach-Object {
        Write-Host ("  {0}  ({1:N0} KB)" -f $_.Name, ($_.Length / 1KB)) -ForegroundColor Green
    }

    $templates = Get-ChildItem $outDir -Filter "GTASDK.NET.VC.Templates.*.nupkg" |
        Sort-Object LastWriteTime | Select-Object -Last 1
    if ($templates) {
        Write-Host ""
        Write-Host "Plantilla lista. Para instalarla desde estos paquetes locales:" -ForegroundColor Cyan
        Write-Host "  dotnet new install `"$($templates.FullName)`""
        Write-Host "  dotnet new gtasdk-vc-plugin -n MiMod --Artifacts `"$outDir`""
    }
}
finally {
    Pop-Location
}
