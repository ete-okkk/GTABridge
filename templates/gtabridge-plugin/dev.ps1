#Requires -Version 5.1
<#
.SYNOPSIS
    Bucle de desarrollo del plugin: vigila, compila con Deploy y relanza GTA Vice City.

.DESCRIPTION
    Sustituye el ciclo manual "cerrar el juego -> dotnet build -t:Deploy -> abrir ->
    cargar partida" por un solo comando. Cada vez que guardas un fuente:

      1. compila y despliega en la carpeta de plugins (target Deploy del paquete);
      2. si el juego esta abierto, lo cierra antes de copiar (mantiene el DLL bloqueado)
         y lo relanza al terminar. Guarda la partida antes de cambiar codigo.
      3. si el build falla, el juego se queda como estaba y el siguiente cambio reintenta.

    La carpeta de destino es la de PLUGINS (<juego>\GTABridge). Se lee de local.props
    (tiene prioridad) o de GTABRIDGE_GAME_FOLDER; el ejecutable se deduce como la carpeta
    padre + gta-vc.exe.

    No hay hot-reload real: .NET Framework no puede descargar un assembly del AppDomain.
    El plugin nuevo se carga al relanzar el juego.

.PARAMETER Project
    Proyecto a compilar. Por defecto el del plugin (MiMod.csproj).

.PARAMETER GameExe
    Ruta a gta-vc.exe. Solo hace falta si no esta en la carpeta padre de la de plugins.

.PARAMETER Once
    Compila, despliega y sale (util para probar el script).

.PARAMETER NoLaunch
    Compila y despliega, pero no arranca el juego.

.PARAMETER NoRestart
    Si el juego esta abierto, no lo cierra: avisa y deja que lo cierres tu.

.PARAMETER Debounce
    Segundos de silencio antes de compilar. 1.5 por defecto.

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

# Solo ASCII: Windows PowerShell 5.1 lee los .ps1 sin BOM como ANSI y los acentos se rompen.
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
            Fail "local.props no es XML valido: $($_.Exception.Message)"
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

    Say "lanzando $($script:processName).exe..." Cyan
    $started = Start-Process -FilePath $script:gameExe `
        -WorkingDirectory (Split-Path -Parent $script:gameExe) -PassThru
    Say "juego iniciado (PID $($started.Id))" Green
}

function Stop-Game {
    foreach ($process in Get-GameProcesses) {
        Say "cerrando $($process.ProcessName).exe (PID $($process.Id))..." Yellow
        try { $null = $process.CloseMainWindow() } catch { }
        if (-not $process.WaitForExit(5000)) {
            Say "no cerro en 5 s; terminando el proceso" Yellow
            try { $process.Kill() } catch { }
            $null = $process.WaitForExit(3000)
        }
    }
}

function Invoke-Build {
    $started = Get-Date
    Say "compilando $Project..." Cyan

    & dotnet build $script:projectPath --nologo -v:minimal | Out-Host
    if ($LASTEXITCODE -ne 0) {
        Say "build FALLIDO; el juego no se ha tocado" Red
        return $false
    }

    if (Get-GameProcesses) {
        if ($NoLaunch) {
            Say "el juego esta abierto y -NoLaunch no lo cierra: el deploy puede fallar" Yellow
        }
        elseif ($NoRestart) {
            Say "el juego esta abierto (-NoRestart): cierralo y pulsa Enter para reintentar" Yellow
        }
        else {
            Say "cerrando el juego para poder desplegar (guarda antes de cambiar codigo)" Yellow
            Stop-Game
        }
    }

    & dotnet build $script:projectPath -t:Deploy --nologo -v:minimal | Out-Host
    $seconds = [int]((Get-Date) - $started).TotalSeconds

    if ($LASTEXITCODE -ne 0) {
        Say "deploy FALLIDO en ${seconds}s (esta el juego abierto?)" Red
        return $false
    }

    Say "build + deploy OK en ${seconds}s -> $script:pluginsFolder" Green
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
                Say "aviso del watcher: $($_.Exception.Message)" Yellow
                continue
            }

            if ($change.TimedOut) {
                if ((Read-EnterKey) -and -not (Get-GameProcesses)) {
                    Start-Game
                }
                continue
            }

            if (-not (Test-Relevant $change.Name)) { continue }

            Say "cambio detectado: $($change.Name)" DarkGray
            while ($true) {
                $next = $watcher.WaitForChanged([IO.WatcherChangeTypes]::All, $debounceMilliseconds)
                if ($next.TimedOut) { break }
            }

            if (Invoke-Build) {
                Start-Game
            }
            else {
                Say "corrige el error y guarda; el siguiente cambio reintenta" Yellow
            }
        }
    }
    finally {
        $watcher.EnableRaisingEvents = $false
        $watcher.Dispose()
    }
}

# --------------------------------------------------------------------- inicio

$pluginsFolder = Resolve-GameFolder
if (-not $pluginsFolder) {
    Fail "GTABRIDGE_GAME_FOLDER no esta definido. Copia local.props.example a local.props o exporta la variable apuntando a <juego>\GTABridge."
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
    Fail "no encuentro el proyecto '$Project'. Pasa una ruta valida en -Project."
}

if (-not $NoLaunch -and -not (Test-Path -LiteralPath $script:gameExe)) {
    Fail "no encuentro '$script:gameExe'. Pasa -GameExe <ruta a gta-vc.exe> o usa -NoLaunch."
}

Say "GTABridge dev loop" Cyan
Say "  proyecto  $script:projectPath"
Say "  plugins   $script:pluginsFolder"
Say "  juego     $script:gameExe"
Say "  vigila    *.cs *.csproj *.props *.targets *.config *.resx (Ctrl+C para salir)"
if ($Once) { Say "  modo      una sola pasada (-Once)" }

$firstBuildOk = Invoke-Build
if ($firstBuildOk) { Start-Game }

if ($Once) {
    if ($firstBuildOk) { exit 0 }
    exit 1
}

Watch
