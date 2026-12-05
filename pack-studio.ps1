#Requires -Version 5.1
<#
.SYNOPSIS
    Publica GTABridge Studio y deja el zip listo para el release.

.DESCRIPTION
    Compila Studio en Release (framework-dependent, win-x64), lo publica en una carpeta
    temporal, anade README/LICENSE y genera:

      artifacts\GTABridge.Studio-<version>.zip

    La version por defecto es la del .csproj de Studio (0.1.0), independiente de la del SDK.

.PARAMETER Configuration
    Debug o Release. Por defecto Release.

.PARAMETER Output
    Carpeta de artefactos (relativa a la raiz del repo). Por defecto artifacts.

.PARAMETER Version
    Version a publicar. Por defecto la del .csproj.

.PARAMETER Release
    Crea el tag anotado studio-v<version>. No publica nada sin -Publish.

.PARAMETER Publish
    Con -Release: sube el tag y crea la release de GitHub (studio-v<version>) con el zip.

.EXAMPLE
    .\pack-studio.ps1

.EXAMPLE
    .\pack-studio.ps1 -Version 0.1.0 -Release -Publish
#>
[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Output = "artifacts",
    [string]$Version,
    [switch]$Release,
    [switch]$Publish
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Push-Location $root
try {
    $project = Join-Path $root "tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj"
    if (-not (Test-Path -LiteralPath $project)) {
        throw "No existe $project"
    }

    if (-not $Version) {
        [xml]$projectXml = Get-Content -LiteralPath $project
        $versionNode = $projectXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1
        if (-not $versionNode) {
            throw "El .csproj de Studio no declara <Version>; pasa -Version."
        }
        $Version = $versionNode.Version
    }

    if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z\.\-]+)?$') {
        throw "Version '$Version' no parece una version (se espera X.Y.Z o X.Y.Z-sufijo)."
    }

    Write-Host "[studio] publicando $Version ($Configuration)" -ForegroundColor Cyan
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    $stage = Join-Path $outDir "studio-$Version"
    if (Test-Path -LiteralPath $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }

    dotnet publish $project -c $Configuration -r win-x64 --self-contained false `
        -p:Version=$Version -o $stage --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish fallo ($LASTEXITCODE)"
    }

    foreach ($doc in @("LICENSE", "THIRD-PARTY.md")) {
        $source = Join-Path $root $doc
        if (Test-Path -LiteralPath $source) {
            Copy-Item -LiteralPath $source -Destination $stage
        }
    }

    $readme = Join-Path $root "tools\Studio\README.md"
    if (Test-Path -LiteralPath $readme) {
        Copy-Item -LiteralPath $readme -Destination (Join-Path $stage "README.md")
    }

    $zip = Join-Path $outDir "GTABridge.Studio-$Version.zip"
    if (Test-Path -LiteralPath $zip) {
        Remove-Item -LiteralPath $zip -Force
    }

    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
    Remove-Item -LiteralPath $stage -Recurse -Force

    Write-Host ("  {0}  ({1:N1} MB)" -f (Split-Path $zip -Leaf), ((Get-Item -LiteralPath $zip).Length / 1MB)) `
        -ForegroundColor Green

    if ($Release) {
        $tag = "studio-v$Version"
        if (git rev-parse --verify --quiet "refs/tags/$tag") {
            throw "El tag $tag ya existe."
        }

        git tag -a $tag -m "GTABridge Studio $Version"
        if ($LASTEXITCODE -ne 0) {
            throw "git tag fallo."
        }
        Write-Host "  creado $tag (se publica con -Publish o con: git push origin $tag)"

        if ($Publish) {
            if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
                throw "gh no esta instalado: crea la release a mano y adjunta $zip."
            }

            git push origin $tag
            if ($LASTEXITCODE -ne 0) {
                throw "git push del tag fallo."
            }

            gh release create $tag $zip --title "GTABridge Studio $Version" --generate-notes
            if ($LASTEXITCODE -ne 0) {
                throw "gh release create fallo."
            }
        }
    }
    elseif ($Publish) {
        throw "-Publish necesita -Release."
    }

    Write-Host ""
    Write-Host "  zip: $zip" -ForegroundColor Green
}
finally {
    Pop-Location
}
