#Requires -Version 5.1
<#
.SYNOPSIS
    Prepares a GTABridge release: tests, packages, installable zip and tag.

.DESCRIPTION
    Does all the mechanical work of a release, in this order:
      1. checks that the tree is clean and on the expected branch;
      2. runs the tests (GTABridge.Tests, outside the game);
      3. packages GTABridge.VC and the template with the requested version;
      4. publishes GTABridge Studio (the version from the .csproj) and leaves its zip;
      5. publishes GTABridge Designer (the version from its .csproj) and leaves its zip;
      6. leaves the "player" zip with GTABridgeLoader.asi and the GTABridge\ folder
         (full runtime, without factory mods);
      7. optionally creates the tag and the draft release on GitHub.

    With -Update no tag is created: the artifacts are rebuilt and, with -Publish,
    the assets of an existing release are replaced (gh release upload --clobber).

    It publishes nothing to nuget.org or GitHub without -Publish. The in-game
    checklist (GTABridge.Smoke) is still manual: a person signs off the release.

.PARAMETER Version
    Version of the release, without the "v" prefix (e.g. 1.0.0). It is passed to MSBuild
    as -p:Version, so the banner and the log will show that version.

.PARAMETER Configuration
    Debug or Release. Release by default.

.PARAMETER SkipTests
    Does not run the tests (only to repackage an already validated release).

.PARAMETER Tag
    Creates the annotated tag v<Version> on the current commit.

.PARAMETER Publish
    With -Tag, also creates the draft release on GitHub with "gh" and attaches the artifacts.
    With -Update, replaces the assets of the existing release.

.PARAMETER Update
    Updates the assets of an existing tag/release. Does not create tags. Meant to
    fix the composition of an already published release without changing the version.

.EXAMPLE
    .\release.ps1 -Version 1.0.0

.EXAMPLE
    .\release.ps1 -Version 1.0.0 -Tag -Publish
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [string]$Configuration = "Release",

    [switch]$SkipTests,
    [switch]$Tag,
    [switch]$Publish,
    [switch]$Update,

    # Branch the release may be published from.
    [string]$Branch = "master",

    # Artifacts folder (relative to the repo root).
    [string]$Output = "artifacts"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Push-Location $root

function Step([string]$text) {
    Write-Host ""
    Write-Host "== $text" -ForegroundColor Cyan
}

function Fail([string]$text) {
    Write-Host "[release] $text" -ForegroundColor Red
    exit 1
}

try {
    # ---------------------------------------------------------------- version
    if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z\.\-]+)?$') {
        Fail "Version '$Version' does not look like a version (expected X.Y.Z or X.Y.Z-suffix)."
    }
    if ($Version.StartsWith("v")) {
        Fail "The version goes without the 'v'. The tag is created as v$Version."
    }

    $tagName = "v$Version"
    $versionArg = "-p:Version=$Version"

    # ------------------------------------------------------------------- git
    Step "Repository status"
    $branchNow = (git rev-parse --abbrev-ref HEAD).Trim()
    if ($branchNow -ne $Branch) {
        Fail "You are on '$branchNow'; a release is cut from '$Branch'."
    }

    $dirty = git status --porcelain
    if ($dirty) {
        Write-Host $dirty
        Fail "There are uncommitted changes: the release must come from a clean tree."
    }

    if ($Update) {
        if ($Tag) {
            Fail "-Update replaces the assets of an existing release; do not combine it with -Tag."
        }
        if (-not (git rev-parse --verify --quiet "refs/tags/$tagName")) {
            Fail "Tag $tagName does not exist: -Update only updates an already published release."
        }
        if ($Publish -and -not (Get-Command gh -ErrorAction SilentlyContinue)) {
            Fail "gh is not installed: cannot update release $tagName."
        }
        if ($Publish) {
            gh release view $tagName *> $null
            if ($LASTEXITCODE -ne 0) { Fail "Release $tagName does not exist on GitHub." }
        }
    }
    elseif (git rev-parse --verify --quiet "refs/tags/$tagName") {
        Fail "Tag $tagName already exists. Use -Update to replace the assets of that release."
    }

    $head = (git rev-parse --short HEAD).Trim()
    Write-Host "  branch $branchNow @ $head"

    # ----------------------------------------------------------------- tests
    if (-not $SkipTests) {
        Step "Tests (GTABridge.Tests)"
        dotnet test "GTABridge.Tests\GTABridge.Tests.csproj" -c $Configuration --nologo
        if ($LASTEXITCODE -ne 0) { Fail "The tests failed: a broken release is not published." }
    }
    else {
        Write-Host "  (tests skipped with -SkipTests)" -ForegroundColor Yellow
    }

    # ------------------------------------------------------------------- output
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    # ----------------------------------------------------------------- studio
    # The SDK release always ships the Studio of the current .csproj version.
    Step "GTABridge Studio"
    & "$root\pack-studio.ps1" -Configuration $Configuration -Output $Output
    if ($LASTEXITCODE -ne 0) { Fail "pack-studio.ps1 failed." }
    [xml]$studioProject = Get-Content (Join-Path $root "tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj")
    $studioVersion = ($studioProject.Project.PropertyGroup | Where-Object { $_.Version } |
        Select-Object -First 1).Version
    if (-not $studioVersion) { Fail "The Studio .csproj does not declare <Version>." }
    $studioZip = Join-Path $outDir "GTABridge.Studio-$studioVersion.zip"
    if (-not (Test-Path $studioZip)) {
        Fail "GTABridge.Studio-$studioVersion.zip was not generated; the release would ship without Studio."
    }
    Write-Host ("  {0}  ({1:N0} KB)" -f (Split-Path $studioZip -Leaf), ((Get-Item $studioZip).Length / 1KB))

    # --------------------------------------------------------------- designer
    # The SDK release also ships the x86 designer of the current .csproj version.
    Step "GTABridge Designer"
    & "$root\pack-designer.ps1" -Configuration $Configuration -Output $Output
    if ($LASTEXITCODE -ne 0) { Fail "pack-designer.ps1 failed." }
    [xml]$designerProject = Get-Content (Join-Path $root "tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj")
    $designerVersion = ($designerProject.Project.PropertyGroup | Where-Object { $_.Version } |
        Select-Object -First 1).Version
    if (-not $designerVersion) { Fail "The designer .csproj does not declare <Version>." }
    $designerZip = Join-Path $outDir "GTABridge.Designer-$designerVersion.zip"
    if (-not (Test-Path $designerZip)) {
        Fail "GTABridge.Designer-$designerVersion.zip was not generated; the release would ship without the designer."
    }
    Write-Host ("  {0}  ({1:N0} KB)" -f (Split-Path $designerZip -Leaf), ((Get-Item $designerZip).Length / 1KB))

    # ---------------------------------------------------------------- devconsole
    # External interactive terminal tool (net10.0 x64, Terminal.Gui 2.6.0).
    Step "GTABridge DevConsole"
    & "$root\pack-console.ps1" -Configuration $Configuration -Output $Output
    if ($LASTEXITCODE -ne 0) { Fail "pack-console.ps1 failed." }
    [xml]$consoleProject = Get-Content (Join-Path $root "tools\DevConsole\GTABridge.DevConsole\GTABridge.DevConsole.csproj")
    $consoleVersion = ($consoleProject.Project.PropertyGroup | Where-Object { $_.Version } |
        Select-Object -First 1).Version
    if (-not $consoleVersion) { Fail "The DevConsole .csproj does not declare <Version>." }
    $consoleZip = Join-Path $outDir "GTABridge.DevConsole-$consoleVersion.zip"
    if (-not (Test-Path $consoleZip)) {
        Fail "GTABridge.DevConsole-$consoleVersion.zip was not generated; the release would ship without the DevConsole."
    }
    Write-Host ("  {0}  ({1:N0} KB)" -f (Split-Path $consoleZip -Leaf), ((Get-Item $consoleZip).Length / 1KB))

    # ----------------------------------------------------------------- loader
    Step "Prebuilt loader"
    $prebuiltLoader = Join-Path $root "GTABridgeLoader\prebuilt\GTABridgeLoader.asi"
    $builtLoader = @(
        (Join-Path $root "GTABridgeLoader\bin\$Configuration\GTABridgeLoader.asi"),
        (Join-Path $root "GTABridgeLoader\x86\$Configuration\GTABridgeLoader.asi")
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($builtLoader) {
        New-Item -ItemType Directory -Force (Split-Path $prebuiltLoader) | Out-Null
        Copy-Item $builtLoader $prebuiltLoader -Force
        Write-Host "  $builtLoader -> prebuilt"
    }
    if (-not (Test-Path $prebuiltLoader)) {
        Fail "Missing GTABridgeLoader\prebuilt\GTABridgeLoader.asi: the package and the zip would ship without the loader. Build it with MSBuild (docs/build.md) or leave a valid copy in prebuilt."
    }
    Write-Host ("  {0}  ({1:N0} KB)" -f (Split-Path $prebuiltLoader -Leaf), ((Get-Item $prebuiltLoader).Length / 1KB))

    # ----------------------------------------------------------------- pack
    Step "NuGet packages"
    & "$root\pack.ps1" -Configuration $Configuration -Output $Output -Version $Version
    if ($LASTEXITCODE -ne 0) { Fail "pack.ps1 failed." }

    # --------------------------------------------------------- installable zip
    Step "Installable zip (player)"
    # The runtime is built once more with the final version so the banner and the
    # FileVersion in the zip match those of the package.
    dotnet build "GTABridge\GTABridge.csproj" -c $Configuration $versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { Fail "dotnet build (runtime) failed." }

    $binDir = Join-Path $root "GTABridge\bin\$Configuration"
    $stage = Join-Path $outDir "runtime-$Version"
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    $stagePlugins = Join-Path $stage "GTABridge"
    New-Item -ItemType Directory -Force -Path $stagePlugins | Out-Null

    # What the player copies to <game>\GTABridge\: the full runtime, without .pdb.
    $runtimeFiles = @(
        "GTABridge.dll", "GTABridge.dll.config",
        "EasyHook.dll", "EasyHook32.dll", "EasyHook32Svc.exe", "EasyLoad32.dll",
        "System.Buffers.dll", "System.Collections.Immutable.dll", "System.Memory.dll",
        "System.Numerics.Vectors.dll", "System.Runtime.CompilerServices.Unsafe.dll"
    )
    foreach ($name in $runtimeFiles) {
        $source = Join-Path $binDir $name
        if (-not (Test-Path $source)) { Fail "Missing $name in $binDir; the zip would be incomplete." }
        Copy-Item $source (Join-Path $stagePlugins $name)
    }

    # The loader goes to the game root and the runtime in GTABridge\. Zero factory mods:
    # the zip carries neither the smoke nor the test projects of the repository.
    $prebuiltLoader = Join-Path $root "GTABridgeLoader\prebuilt\GTABridgeLoader.asi"
    if (-not (Test-Path $prebuiltLoader)) { Fail "Missing $prebuiltLoader." }
    Copy-Item $prebuiltLoader (Join-Path $stage "GTABridgeLoader.asi")

    # Legal notices and README inside the runtime folder (MIT and third parties).
    foreach ($doc in @("LICENSE", "THIRD-PARTY.md", "README.md")) {
        $source = Join-Path $root $doc
        if (Test-Path $source) { Copy-Item $source (Join-Path $stagePlugins $doc) }
    }

    $mods = @(Get-ChildItem $stage -Recurse -File -Filter "*.net.dll")
    if ($mods.Count -gt 0) {
        Fail ("The zip must not carry factory mods: " + (($mods | ForEach-Object { $_.Name }) -join ", "))
    }

    $loaderAsset = Join-Path $outDir "GTABridgeLoader.asi"
    Copy-Item $prebuiltLoader $loaderAsset -Force

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $zip = Join-Path $outDir "GTABridge.VC-$Version.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }

    # Zip with '/' separators (not '\'): Windows Explorer, 7-Zip and Linux/macOS read it the same.
    $zipStream = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in Get-ChildItem $stage -Recurse -File) {
            $relative = $file.FullName.Substring($stage.Length).TrimStart([char[]]@('\', '/')) -replace '\\', '/'
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zipStream, $file.FullName, $relative) | Out-Null
        }
    }
    finally {
        $zipStream.Dispose()
    }
    Remove-Item $stage -Recurse -Force

    # Check of the zip contract: loader at the root, runtime in GTABridge\ and
    # not a single factory plugin.
    $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entries = @($archive.Entries | ForEach-Object { $_.FullName -replace '\\', '/' })
        foreach ($required in @(
            "GTABridgeLoader.asi",
            "GTABridge/GTABridge.dll",
            "GTABridge/GTABridge.dll.config",
            "GTABridge/EasyHook.dll",
            "GTABridge/EasyHook32.dll",
            "GTABridge/README.md",
            "GTABridge/LICENSE",
            "GTABridge/THIRD-PARTY.md"
        )) {
            if ($entries -notcontains $required) { Fail "The zip does not contain $required." }
        }
        $unexpected = @($entries | Where-Object { $_ -like "*.net.dll" })
        if ($unexpected.Count -gt 0) { Fail ("The zip contains mods: " + ($unexpected -join ", ")) }
    }
    finally {
        $archive.Dispose()
    }
    Write-Host ("  {0}  ({1:N1} MB)" -f (Split-Path $zip -Leaf), ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green

    # ------------------------------------------------------------------ tag
    if ($Tag) {
        Step "Tag $tagName"
        git tag -a $tagName -m "GTABridge $Version"
        if ($LASTEXITCODE -ne 0) { Fail "git tag failed." }
        Write-Host "  created $tagName (published with -Publish or with: git push origin $tagName)"
    }

    # -------------------------------------------------------------- publish
    if ($Publish) {
        if (-not $Update -and -not $Tag) { Fail "-Publish needs -Tag (or -Update for an existing release)." }

        Step "Push of the tag"
        if (-not $Update) {
            # git writes its progress to stderr. With ErrorActionPreference=Stop that
            # becomes a terminating NativeCommandError even when the push worked, so
            # the exit code is checked explicitly.
            $previousEap = $ErrorActionPreference
            $ErrorActionPreference = 'Continue'
            git push origin $tagName
            $pushExit = $LASTEXITCODE
            $ErrorActionPreference = $previousEap
            if ($pushExit -ne 0) { Fail "git push of the tag failed." }
        }
        else {
            Write-Host "  (-Update: tag $tagName already exists; it is not touched)"
        }

        Step "GitHub release"
        if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
            Fail "gh is not installed: create the release by hand and attach $zip, Studio, the designer, the DevConsole and the loader."
        }
        if (-not $env:GH_TOKEN -and -not (gh auth status 2>$null)) {
            Fail "gh is not authenticated (gh auth login or GH_TOKEN)."
        }

        $assets = @()
        $assets += @(Get-ChildItem $outDir -Filter "GTABridge.VC.$Version.nupkg" | ForEach-Object { $_.FullName })
        $assets += @(Get-ChildItem $outDir -Filter "GTABridge.VC.Templates.$Version.nupkg" | ForEach-Object { $_.FullName })
        $assets += $zip
        $assets += $studioZip
        $assets += $designerZip
        $assets += $consoleZip
        $assets += $loaderAsset
        $assets = @($assets | Where-Object { Test-Path $_ })

        if ($Update) {
            gh release upload $tagName $assets --clobber
            if ($LASTEXITCODE -ne 0) { Fail "gh release upload failed." }
        }
        else {
            gh release create $tagName $assets --draft --title "GTABridge $Version" --generate-notes
            if ($LASTEXITCODE -ne 0) { Fail "gh release create failed." }
        }
    }

    Step "Done"
    Write-Host "  version  $Version"
    Write-Host "  artifacts in $outDir"
    Write-Host "  zip      $(Split-Path $zip -Leaf)  (GTABridgeLoader.asi + GTABridge\)"
    Write-Host "  studio   $(Split-Path $studioZip -Leaf)"
    Write-Host "  designer $(Split-Path $designerZip -Leaf)"
    Write-Host "  console  $(Split-Path $consoleZip -Leaf)"
    Write-Host "  loader   $(Split-Path $loaderAsset -Leaf)"
    Write-Host ""
    Write-Host "  The zip carries no mods: only the loader and the runtime." -ForegroundColor Green
    Write-Host ""
    Write-Host "  Before publishing, in game with a development build (GTABRIDGE_SMOKE=1):" -ForegroundColor Yellow
    Write-Host "    - GTABridge.Smoke writes 'SMOKE OK' to logs\gtabridge-<date>.log"
    Write-Host "    - save/load the game and enter/exit a cutscene (manual checklist)"
    Write-Host "    - the smoke is an internal tool: it does not travel in the release zip"
}
finally {
    Pop-Location
}
