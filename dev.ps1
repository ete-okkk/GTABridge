#Requires -Version 5.1
<#
.SYNOPSIS
    Bucle de desarrollo: vigila el codigo, compila, despliega y (re)lanza GTA Vice City.

.DESCRIPTION
    Sustituye el ciclo manual "parar el juego -> build -> -t:Deploy -> arrancar ->
    cargar partida" por un solo comando:

      1. compila el proyecto indicado (una vez al arrancar);
      2. vigila los fuentes (*.cs, *.csproj, *.props, ...) ignorando bin/obj/.git/docs;
      3. agrupa las rafagas de cambios (debounce), vuelve a compilar y desplegar;
      4. si el juego esta abierto, lo cierra ANTES de copiar (mantiene los DLL
         bloqueados) y lo relanza al terminar. Guarda la partida antes de cambiar
         codigo: el cierre no pregunta. -NoRestart deja que lo cierres tu.

    No hay hot-reload real: los assemblies viven en el AppDomain por defecto y .NET
    Framework no los puede descargar. Ver PLAN.md §1.1 (Fase 8).

    La carpeta de destino es la de PLUGINS (<juego>\GTABridge), la misma que usa
    `Deploy`. Se lee de local.props (tiene prioridad) o de GTABRIDGE_GAME_FOLDER; el
    ejecutable se deduce como la carpeta padre + gta-vc.exe.

.PARAMETER Project
    Proyecto o solucion a compilar. Por defecto la solucion gestionada completa, para
    que un cambio en el SDK se vea tambien en los mods.

.PARAMETER Configuration
    Debug (por defecto) o Release.

.PARAMETER GameExe
    Ruta a gta-vc.exe. Solo hace falta si el ejecutable no esta en la carpeta padre de
    la carpeta de plugins (o si se usa una instalacion portatil con otro nombre).

.PARAMETER Once
    Compila, despliega y sale, sin vigilar. Si el juego esta abierto, lo cierra para
    poder copiar (salvo -NoRestart) y lo relanza. Util para CI o para probar el script.

.PARAMETER NoLaunch
    Compila y despliega, pero no arranca el juego. Implica no reiniciarlo tampoco.

.PARAMETER NoRestart
    Si el juego esta abierto, no lo cierra: avisa y deja que lo cierres tu. El deploy
    fallara mientras siga abierto; al cerrarlo, pulsa Enter para reintentarlo.

.PARAMETER Smoke
    Arranca el juego con GTABRIDGE_SMOKE=1 (el plugin de smoke se ejecuta solo).

.PARAMETER Debounce
    Segundos de silencio antes de compilar, para no compilar en cada pulsacion. 1.5
    por defecto.

.EXAMPLE
    .\dev.ps1

.EXAMPLE
    .\dev.ps1 -Project VCTrainer\VCTrainer.csproj -NoLaunch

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

# Solo ASCII: Windows PowerShell 5.1 lee los .ps1 sin BOM como ANSI y los acentos se rompen.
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
    $previousSmoke = $env:GTABRIDGE_SMOKE
    try {
        if ($Smoke) { $env:GTABRIDGE_SMOKE = "1" }
        $started = Start-Process -FilePath $script:gameExe `
            -WorkingDirectory (Split-Path -Parent $script:gameExe) -PassThru
        Say "juego iniciado (PID $($started.Id))" Green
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
    $script:deployBlocked = $false
    $started = Get-Date
    Say "compilando $Project ($Configuration)..." Cyan

    # 1) Solo compilar: si hay un error, el juego sigue abierto y no se toca nada.
    & dotnet build $script:projectPath -c $Configuration --nologo -v:minimal | Out-Host
    if ($LASTEXITCODE -ne 0) {
        $seconds = [int]((Get-Date) - $started).TotalSeconds
        Say "build FALLIDO en ${seconds}s; el juego no se ha tocado" Red
        return $false
    }

    # 2) Desplegar. gta-vc.exe mantiene los DLL abiertos, asi que hay que cerrarlo
    #    antes de copiar; -NoRestart/-NoLaunch dejan esa decision al usuario.
    $stopped = $false
    if (Get-GameProcesses) {
        if ($NoLaunch) {
            Say "el juego esta abierto y -NoLaunch no lo cierra: el deploy puede fallar" Yellow
        }
        elseif ($NoRestart) {
            Say "el juego esta abierto (-NoRestart): cierralo y pulsa Enter para reintentar el deploy" Yellow
        }
        else {
            Say "cerrando el juego para poder desplegar (guarda antes de cambiar codigo)" Yellow
            Stop-Game
            $stopped = $true
        }
    }

    & dotnet build $script:projectPath -c $Configuration -t:Deploy --nologo -v:minimal | Out-Host
    $exitCode = $LASTEXITCODE
    $seconds = [int]((Get-Date) - $started).TotalSeconds

    if ($exitCode -ne 0) {
        Say "deploy FALLIDO en ${seconds}s" Red
        $script:deployBlocked = [bool](Get-GameProcesses)
        if ($stopped) {
            Say "relanzando la version anterior" Yellow
            Start-Game
        }
        return $false
    }

    $script:deployBlocked = $false
    Say "build + deploy OK en ${seconds}s -> $script:pluginsFolder" Green
    return $true
}

function Read-EnterKey {
    # En una consola redirigida ([Console]::KeyAvailable lanza) no hay teclado que leer.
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
                if (Read-EnterKey) {
                    if ($script:deployBlocked) {
                        if (Get-GameProcesses) {
                            Say "el juego sigue abierto; cierralo y pulsa Enter para reintentar el deploy" Yellow
                        }
                        else {
                            Say "reintentando el despliegue..." Cyan
                            if (Invoke-Build) { Start-Game }
                        }
                    }
                    elseif (Get-GameProcesses) {
                        Say "el juego ya esta abierto" Yellow
                    }
                    else {
                        Start-Game
                    }
                }
                continue
            }

            if (-not (Test-Relevant $change.Name)) { continue }

            Say "cambio detectado: $($change.Name)" DarkGray
            # Esperar a que la rafaga termine: cada evento reinicia la cuenta.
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
    Fail "GTABRIDGE_GAME_FOLDER no esta definido. Crea local.props (ver local.props.example) o exporta la variable apuntando a la carpeta de plugins (<juego>\GTABridge)."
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

if (-not (Test-Path -LiteralPath $script:pluginsFolder)) {
    Say "aviso: la carpeta de plugins no existe todavia; Deploy la crea: $script:pluginsFolder" Yellow
}
if (-not $NoLaunch -and -not (Test-Path -LiteralPath $script:gameExe)) {
    Fail "no encuentro '$script:gameExe'. Pasa -GameExe <ruta a gta-vc.exe> o usa -NoLaunch."
}

Say "GTABridge dev loop" Cyan
Say "  proyecto  $script:projectPath ($Configuration)"
Say "  plugins   $script:pluginsFolder"
Say "  juego     $script:gameExe"
Say "  vigila    *.cs *.csproj *.props *.targets *.config *.resx *.slnf (Ctrl+C para salir)"
if ($Once) { Say "  modo      una sola pasada (-Once)" }
if ($NoRestart) { Say "  reinicio  manual (-NoRestart): cierra el juego y pulsa Enter para reintentar el deploy" }

$script:deployBlocked = $false
$firstBuildOk = Invoke-Build
if ($firstBuildOk) { Start-Game }

if ($Once) {
    if ($firstBuildOk) { exit 0 }
    exit 1
}

Watch
