#Requires -Version 5.1
<#
.SYNOPSIS
    Publishes GTABridge Studio and leaves the zip ready for the release.

.DESCRIPTION
    Builds Studio in Release (framework-dependent, win-x64), publishes it into a temporary
    folder, adds README/LICENSE and generates:

      artifacts\GTABridge.Studio-<version>.zip

    The default version is the one from the Studio .csproj, independent of the SDK one.

.PARAMETER Configuration
    Debug or Release. Release by default.

.PARAMETER Output
    Artifacts folder (relative to the repo root). artifacts by default.

.PARAMETER Version
    Version to publish. The .csproj one by default.

.PARAMETER Release
    Creates the annotated tag studio-v<version>. Publishes nothing without -Publish.

.PARAMETER Publish
    With -Release: pushes the tag and creates the GitHub release (studio-v<version>) with the zip.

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
        throw "$project does not exist"
    }

    if (-not $Version) {
        [xml]$projectXml = Get-Content -LiteralPath $project
        $versionNode = $projectXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1
        if (-not $versionNode) {
            throw "The Studio .csproj does not declare <Version>; pass -Version."
        }
        $Version = $versionNode.Version
    }

    if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z\.\-]+)?$') {
        throw "Version '$Version' does not look like a version (expected X.Y.Z or X.Y.Z-suffix)."
    }

    # The window title reads the version of the Core assembly: if the two projects disagree, the
    # zip is named one thing and the exe says another (0.4.0 shipped with "Studio 0.3.0").
    $coreProject = Join-Path $root "tools\Studio\GTABridge.Studio.Core\GTABridge.Studio.Core.csproj"
    [xml]$coreXml = Get-Content -LiteralPath $coreProject
    $coreVersionNode = $coreXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1
    if (-not $coreVersionNode) {
        throw "GTABridge.Studio.Core does not declare <Version>."
    }
    if ($coreVersionNode.Version -ne $Version) {
        throw ("Version mismatch: Studio $Version, Core $($coreVersionNode.Version). " +
               "Bump both (the window title reads the Core assembly).")
    }

    Write-Host "[studio] publishing $Version ($Configuration)" -ForegroundColor Cyan
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    $stage = Join-Path $outDir "studio-$Version"
    if (Test-Path -LiteralPath $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }

    dotnet publish $project -c $Configuration -r win-x64 --self-contained false `
        -p:Version=$Version -o $stage --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed ($LASTEXITCODE)"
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
            throw "Tag $tag already exists."
        }

        git tag -a $tag -m "GTABridge Studio $Version"
        if ($LASTEXITCODE -ne 0) {
            throw "git tag failed."
        }
        Write-Host "  created $tag (published with -Publish or with: git push origin $tag)"

        if ($Publish) {
            if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
                throw "gh is not installed: create the release by hand and attach $zip."
            }

            git push origin $tag
            if ($LASTEXITCODE -ne 0) {
                throw "git push of the tag failed."
            }

            gh release create $tag $zip --title "GTABridge Studio $Version" --generate-notes
            if ($LASTEXITCODE -ne 0) {
                throw "gh release create failed."
            }
        }
    }
    elseif ($Publish) {
        throw "-Publish needs -Release."
    }

    Write-Host ""
    Write-Host "  zip: $zip" -ForegroundColor Green
}
finally {
    Pop-Location
}
