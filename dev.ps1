#Requires -Version 5.1
<#
.SYNOPSIS
    Development loop: watches the code, builds, deploys and (re)launches GTA Vice City.

.DESCRIPTION
    Replaces the manual "stop the game -> build -> -t:Deploy -> start -> load
    savegame" cycle with a single command:

      1. builds the given project (once at startup);
      2. watches the sources (*.cs, *.csproj, *.props, ...) ignoring bin/obj/.git/docs;
      3. groups bursts of changes (debounce), builds and deploys again;
      4. if the game is open, closes it BEFORE copying (it keeps the DLLs
         locked) and relaunches it when done. Save the game before changing
         code: the close does not ask. -NoRestart lets you close it yourself.

    There is no real hot-reload: assemblies live in the default AppDomain and .NET
    Framework cannot unload them. See PLAN.md section 1.1 (Phase 8).

    The destination folder is the PLUGINS one (<game>\GTABridge), the same one used by
    `Deploy`. It is read from local.props (takes priority) or from GTABRIDGE_GAME_FOLDER;
    the executable is inferred as the parent folder + gta-vc.exe.

.PARAMETER Project
    Project or solution to build. By default the whole managed solution, so
    that a change in the SDK is also picked up by the mods.

.PARAMETER Configuration
    Debug (default) or Release.

.PARAMETER GameExe
    Path to gta-vc.exe. Only needed if the executable is not in the parent folder of
    the plugins folder (or if a portable install with another name is used).

.PARAMETER Once
    Builds, deploys and exits, without watching. If the game is open, it closes it so
    it can copy (unless -NoRestart) and relaunches it. Useful for CI or to test the script.

.PARAMETER NoLaunch
    Builds and deploys, but does not start the game. It also implies not restarting it.

.PARAMETER NoRestart
    If the game is open, it does not close it: it warns and lets you close it yourself.
    The deploy will fail while it stays open; once closed, press Enter to retry.

.PARAMETER Smoke
    Starts the game with GTABRIDGE_SMOKE=1 (the smoke plugin runs by itself).

.PARAMETER Debounce
    Seconds of silence before building, so it does not build on every keystroke. 1.5
    by default.

.EXAMPLE
    .\dev.ps1

.EXAMPLE
    .\dev.ps1 -Project GTABridge.Smoke\GTABridge.Smoke.csproj -NoLaunch

.EXAMPLE
    .\dev.ps1 -Once -Smoke
#>
[CmdletBinding()]
param(
    [string]$Project = "GTABridge.Managed.slnf",

    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",

    [string]$GameExe,

    [switch]$Once,
    [switch]$NoLaunch,
    [switch]$NoRestart,
    [switch]$Smoke,

    [ValidateRange(0.2, 30.0)]
    [double]$Debounce = 1.5
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Set-Location $root

# ASCII only: Windows PowerShell 5.1 reads BOM-less .ps1 as ANSI and accents break.
$watchedExtensions = @(".cs", ".csproj", ".props", ".targets", ".config", ".resx", ".slnf")
$ignoredSegments = @("\bin\", "\obj\", "\.git\", "\.vs\", "\artifacts\", "\TestResults\", "\packages\", "\docs\")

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
    $previousSmoke = $env:GTABRIDGE_SMOKE
    try {
        if ($Smoke) { $env:GTABRIDGE_SMOKE = "1" }
        $started = Start-Process -FilePath $script:gameExe `
            -WorkingDirectory (Split-Path -Parent $script:gameExe) -PassThru
        Say "game started (PID $($started.Id))" Green
    }
    finally {
        if ($Smoke) {
            if ($null -eq $previousSmoke) { Remove-Item Env:\GTABRIDGE_SMOKE -ErrorAction SilentlyContinue }
            else { $env:GTABRIDGE_SMOKE = $previousSmoke }
        }
    }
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
    $script:deployBlocked = $false
    $started = Get-Date
    Say "building $Project ($Configuration)..." Cyan

    # 1) Build only: if there is an error, the game stays open and nothing is touched.
    & dotnet build $script:projectPath -c $Configuration --nologo -v:minimal | Out-Host
    if ($LASTEXITCODE -ne 0) {
        $seconds = [int]((Get-Date) - $started).TotalSeconds
        Say "build FAILED in ${seconds}s; the game was not touched" Red
        return $false
    }

    # 2) Deploy. gta-vc.exe keeps the DLLs open, so it has to be closed
    #    before copying; -NoRestart/-NoLaunch leave that decision to the user.
    $stopped = $false
    if (Get-GameProcesses) {
        if ($NoLaunch) {
            Say "the game is open and -NoLaunch does not close it: the deploy may fail" Yellow
        }
        elseif ($NoRestart) {
            Say "the game is open (-NoRestart): close it and press Enter to retry the deploy" Yellow
        }
        else {
            Say "closing the game so it can deploy (save before changing code)" Yellow
            Stop-Game
            $stopped = $true
        }
    }

    & dotnet build $script:projectPath -c $Configuration -t:Deploy --nologo -v:minimal | Out-Host
    $exitCode = $LASTEXITCODE
    $seconds = [int]((Get-Date) - $started).TotalSeconds

    if ($exitCode -ne 0) {
        Say "deploy FAILED in ${seconds}s" Red
        $script:deployBlocked = [bool](Get-GameProcesses)
        if ($stopped) {
            Say "relaunching the previous version" Yellow
            Start-Game
        }
        return $false
    }

    $script:deployBlocked = $false
    Say "build + deploy OK in ${seconds}s -> $script:pluginsFolder" Green
    return $true
}

function Read-EnterKey {
    # On a redirected console ([Console]::KeyAvailable throws) there is no keyboard to read.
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
                Say "watcher notice: $($_.Exception.Message)" Yellow
                continue
            }

            if ($change.TimedOut) {
                if (Read-EnterKey) {
                    if ($script:deployBlocked) {
                        if (Get-GameProcesses) {
                            Say "the game is still open; close it and press Enter to retry the deploy" Yellow
                        }
                        else {
                            Say "retrying the deploy..." Cyan
                            if (Invoke-Build) { Start-Game }
                        }
                    }
                    elseif (Get-GameProcesses) {
                        Say "the game is already open" Yellow
                    }
                    else {
                        Start-Game
                    }
                }
                continue
            }

            if (-not (Test-Relevant $change.Name)) { continue }

            Say "change detected: $($change.Name)" DarkGray
            # Wait for the burst to finish: every event restarts the countdown.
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

# ----------------------------------------------------------------------- start

$pluginsFolder = Resolve-GameFolder
if (-not $pluginsFolder) {
    Fail "GTABRIDGE_GAME_FOLDER is not defined. Create local.props (see local.props.example) or export the variable pointing to the plugins folder (<game>\GTABridge)."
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
    Fail "cannot find the project '$Project'. Pass a valid path in -Project."
}

if (-not (Test-Path -LiteralPath $script:pluginsFolder)) {
    Say "warning: the plugins folder does not exist yet; Deploy creates it: $script:pluginsFolder" Yellow
}
if (-not $NoLaunch -and -not (Test-Path -LiteralPath $script:gameExe)) {
    Fail "cannot find '$script:gameExe'. Pass -GameExe <path to gta-vc.exe> or use -NoLaunch."
}

Say "GTABridge dev loop" Cyan
Say "  project   $script:projectPath ($Configuration)"
Say "  plugins   $script:pluginsFolder"
Say "  game      $script:gameExe"
Say "  watching  *.cs *.csproj *.props *.targets *.config *.resx *.slnf (Ctrl+C to quit)"
if ($Once) { Say "  mode      single pass (-Once)" }
if ($NoRestart) { Say "  restart   manual (-NoRestart): close the game and press Enter to retry the deploy" }

$script:deployBlocked = $false
$firstBuildOk = Invoke-Build
if ($firstBuildOk) { Start-Game }

if ($Once) {
    if ($firstBuildOk) { exit 0 }
    exit 1
}

Watch
