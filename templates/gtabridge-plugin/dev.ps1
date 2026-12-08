#Requires -Version 5.1
<#
.SYNOPSIS
    Plugin development loop: watch, build with Deploy and relaunch GTA Vice City.

.DESCRIPTION
    Replaces the manual "close the game -> dotnet build -t:Deploy -> open ->
    load a save" cycle with a single command. Every time you save a source file:

      1. builds and deploys into the plugins folder (the package's Deploy target);
      2. if the game is open, closes it before copying (it keeps the DLL locked)
         and relaunches it when done. Save your game before changing code.
      3. if the build fails, the game stays as it was and the next change retries.

    The destination folder is the PLUGINS folder (<game>\GTABridge). It is read from
    local.props (takes priority) or from GTABRIDGE_GAME_FOLDER; the executable is inferred
    as the parent folder + gta-vc.exe.

    There is no real hot reload: .NET Framework cannot unload an assembly from the AppDomain.
    The new plugin is loaded when the game is relaunched.

.PARAMETER Project
    Project to build. Defaults to the plugin project (MiMod.csproj).

.PARAMETER GameExe
    Path to gta-vc.exe. Only needed if it is not in the parent folder of the plugins folder.

.PARAMETER Once
    Build, deploy and exit (useful for testing the script).

.PARAMETER NoLaunch
    Build and deploy, but do not start the game.

.PARAMETER NoRestart
    If the game is open, do not close it: warn and let you close it yourself.

.PARAMETER Debounce
    Seconds of silence before building. 1.5 by default.

.EXAMPLE
    .\dev.ps1

.EXAMPLE
    .\dev.ps1 -Once -NoLaunch
#>
[CmdletBinding()]
param(
    [string]$Project = "MiMod.csproj",

    [string]$GameExe,

    [switch]$Once,
    [switch]$NoLaunch,
    [switch]$NoRestart,

    [ValidateRange(0.2, 30.0)]
    [double]$Debounce = 1.5
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Set-Location $root

# ASCII only: Windows PowerShell 5.1 reads .ps1 files without a BOM as ANSI and accents break.
$watchedExtensions = @(".cs", ".csproj", ".props", ".targets", ".config", ".resx")
$ignoredSegments = @("\bin\", "\obj\", "\.git\", "\.vs\", "\packages\")

function Say([string]$text, [string]$color = "Gray") {
    Write-Host "[dev] $text" -ForegroundColor $color
}

function Fail([string]$text) {
    Write-Host "[dev] $text" -ForegroundColor Red
    exit 1
}

function Resolve-GameFolder {
    $localProps = Join-Path $root "local.props"
    if (Test-Path -LiteralPath $localProps) {
        try {
            [xml]$xml = Get-Content -LiteralPath $localProps
            $node = $xml.SelectSingleNode("//GTABRIDGE_GAME_FOLDER")
            if ($node -and $node.InnerText.Trim()) {
                return $node.InnerText.Trim()
            }
        }
        catch {
            Fail "local.props is not valid XML: $($_.Exception.Message)"
        }
    }
    if ($env:GTABRIDGE_GAME_FOLDER) {
        return $env:GTABRIDGE_GAME_FOLDER
    }
    return $null
}

function Test-Relevant([string]$relativePath) {
    if (-not $relativePath) { return $false }

    $full = "\" + $relativePath.Replace("/", "\")
    foreach ($segment in $ignoredSegments) {
        if ($full.IndexOf($segment, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
            return $false
        }
    }

    $extension = [IO.Path]::GetExtension($relativePath)
    if (-not $extension) { return $false }
    return $watchedExtensions -contains $extension.ToLowerInvariant()
}

function Get-GameProcesses {
    return @(Get-Process -Name $script:processName -ErrorAction SilentlyContinue)
}

function Start-Game {
    if ($NoLaunch) { return }
    if (Get-GameProcesses) { return }

    Say "launching $($script:processName).exe..." Cyan
    $started = Start-Process -FilePath $script:gameExe `
        -WorkingDirectory (Split-Path -Parent $script:gameExe) -PassThru
    Say "game started (PID $($started.Id))" Green
}

function Stop-Game {
    foreach ($process in Get-GameProcesses) {
        Say "closing $($process.ProcessName).exe (PID $($process.Id))..." Yellow
        try { $null = $process.CloseMainWindow() } catch { }
        if (-not $process.WaitForExit(5000)) {
            Say "it did not close within 5 s; terminating the process" Yellow
            try { $process.Kill() } catch { }
            $null = $process.WaitForExit(3000)
        }
    }
}

function Invoke-Build {
    $started = Get-Date
    Say "building $Project..." Cyan

    & dotnet build $script:projectPath --nologo -v:minimal | Out-Host
    if ($LASTEXITCODE -ne 0) {
        Say "build FAILED; the game was not touched" Red
        return $false
    }

    if (Get-GameProcesses) {
        if ($NoLaunch) {
            Say "the game is open and -NoLaunch does not close it: deploy may fail" Yellow
        }
        elseif ($NoRestart) {
            Say "the game is open (-NoRestart): close it and press Enter to retry" Yellow
        }
        else {
            Say "closing the game so the deploy can run (save before changing code)" Yellow
            Stop-Game
        }
    }

    & dotnet build $script:projectPath -t:Deploy --nologo -v:minimal | Out-Host
    $seconds = [int]((Get-Date) - $started).TotalSeconds

    if ($LASTEXITCODE -ne 0) {
        Say "deploy FAILED in ${seconds}s (is the game open?)" Red
        return $false
    }

    Say "build + deploy OK in ${seconds}s -> $script:pluginsFolder" Green
    return $true
}

function Read-EnterKey {
    try {
        if (-not [Console]::KeyAvailable) { return $false }
        $key = [Console]::ReadKey($true)
        return ($key.Key -eq [ConsoleKey]::Enter)
    }
    catch {
        return $false
    }
}

function Watch {
    $watcher = New-Object IO.FileSystemWatcher $root, "*.*"
    $watcher.IncludeSubdirectories = $true
    $watcher.NotifyFilter = [IO.NotifyFilters]::FileName -bor `
        [IO.NotifyFilters]::LastWrite -bor [IO.NotifyFilters]::Size
    try { $watcher.InternalBufferSize = 65536 } catch { }
    $watcher.EnableRaisingEvents = $true

    $debounceMilliseconds = [int]($Debounce * 1000)

    try {
        while ($true) {
            $change = $null
            try {
                $change = $watcher.WaitForChanged([IO.WatcherChangeTypes]::All, 250)
            }
            catch {
                Say "watcher warning: $($_.Exception.Message)" Yellow
                continue
            }

            if ($change.TimedOut) {
                if ((Read-EnterKey) -and -not (Get-GameProcesses)) {
                    Start-Game
                }
                continue
            }

            if (-not (Test-Relevant $change.Name)) { continue }

            Say "change detected: $($change.Name)" DarkGray
            while ($true) {
                $next = $watcher.WaitForChanged([IO.WatcherChangeTypes]::All, $debounceMilliseconds)
                if ($next.TimedOut) { break }
            }

            if (Invoke-Build) {
                Start-Game
            }
            else {
                Say "fix the error and save; the next change retries" Yellow
            }
        }
    }
    finally {
        $watcher.EnableRaisingEvents = $false
        $watcher.Dispose()
    }
}

# --------------------------------------------------------------------- start

$pluginsFolder = Resolve-GameFolder
if (-not $pluginsFolder) {
    Fail "GTABRIDGE_GAME_FOLDER is not set. Copy local.props.example to local.props or export the variable pointing to <game>\GTABridge."
}
$script:pluginsFolder = [IO.Path]::GetFullPath($pluginsFolder).TrimEnd("\")

if (-not $GameExe) {
    $GameExe = Join-Path (Split-Path -Parent $script:pluginsFolder) "gta-vc.exe"
}
$script:gameExe = [IO.Path]::GetFullPath($GameExe)
$script:processName = [IO.Path]::GetFileNameWithoutExtension($script:gameExe)

$script:projectPath = $Project
if (-not [IO.Path]::IsPathRooted($script:projectPath)) {
    $script:projectPath = Join-Path $root $script:projectPath
}
if (-not (Test-Path -LiteralPath $script:projectPath)) {
    Fail "cannot find project '$Project'. Pass a valid path in -Project."
}

if (-not $NoLaunch -and -not (Test-Path -LiteralPath $script:gameExe)) {
    Fail "cannot find '$script:gameExe'. Pass -GameExe <path to gta-vc.exe> or use -NoLaunch."
}

Say "GTABridge dev loop" Cyan
Say "  project   $script:projectPath"
Say "  plugins   $script:pluginsFolder"
Say "  game      $script:gameExe"
Say "  watching  *.cs *.csproj *.props *.targets *.config *.resx (Ctrl+C to exit)"
if ($Once) { Say "  mode      single pass (-Once)" }

$firstBuildOk = Invoke-Build
if ($firstBuildOk) { Start-Game }

if ($Once) {
    if ($firstBuildOk) { exit 0 }
    exit 1
}

Watch
