#Requires -Version 5.1
<#
.SYNOPSIS
    Prepara una release de GTABridge: tests, paquetes, zip instalable y tag.

.DESCRIPTION
    Hace todo lo mecanico de una release, en este orden:
      1. comprueba que el arbol esta limpio y en la rama esperada;
      2. pasa los tests (GTABridge.Tests, fuera del juego);
      3. empaqueta GTABridge.VC y la plantilla con la version pedida;
      4. deja un zip "de jugador" con el runtime completo (+ el loader si existe);
      5. opcionalmente crea el tag y el borrador de release en GitHub.

    No publica nada en nuget.org ni en GitHub sin -Publish. La lista de comprobacion en
    partida (GTABridge.Smoke) sigue siendo manual: la release la firma una persona.

.PARAMETER Version
    Version de la release, sin el prefijo "v" (p. ej. 1.0.0). Se pasa a MSBuild como
    -p:Version, asi que el banner y el log diran esa version.

.PARAMETER Configuration
    Debug o Release. Por defecto Release.

.PARAMETER SkipTests
    No ejecuta los tests (solo para reempaquetar una release ya validada).

.PARAMETER Tag
    Crea el tag anotado v<Version> en el commit actual.

.PARAMETER Publish
    Con -Tag, ademas crea el borrador de release en GitHub con "gh" y adjunta los artefactos.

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

    # Rama desde la que se permite publicar.
    [string]$Branch = "master",

    # Carpeta de artefactos (relativa a la raiz del repo).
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
        Fail "Version '$Version' no parece una version (se espera X.Y.Z o X.Y.Z-sufijo)."
    }
    if ($Version.StartsWith("v")) {
        Fail "La version va sin 'v'. El tag se crea como v$Version."
    }

    $tagName = "v$Version"
    $versionArg = "-p:Version=$Version"

    # ------------------------------------------------------------------- git
    Step "Estado del repositorio"
    $branchNow = (git rev-parse --abbrev-ref HEAD).Trim()
    if ($branchNow -ne $Branch) {
        Fail "Estas en '$branchNow'; una release se corta desde '$Branch'."
    }

    $dirty = git status --porcelain
    if ($dirty) {
        Write-Host $dirty
        Fail "Hay cambios sin commitear: la release tiene que salir de un arbol limpio."
    }

    if (git rev-parse --verify --quiet "refs/tags/$tagName") {
        Fail "El tag $tagName ya existe."
    }

    $head = (git rev-parse --short HEAD).Trim()
    Write-Host "  rama $branchNow @ $head"

    # ----------------------------------------------------------------- tests
    if (-not $SkipTests) {
        Step "Tests (GTABridge.Tests)"
        dotnet test "GTABridge.Tests\GTABridge.Tests.csproj" -c $Configuration --nologo
        if ($LASTEXITCODE -ne 0) { Fail "Los tests fallaron: no se publica una release rota." }
    }
    else {
        Write-Host "  (tests omitidos con -SkipTests)" -ForegroundColor Yellow
    }

    # ----------------------------------------------------------------- loader
    Step "Loader precompilado"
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
        Fail "Falta GTABridgeLoader\prebuilt\GTABridgeLoader.asi: el paquete y el zip saldrian sin loader. Compilalo con MSBuild (docs/build.md) o deja una copia valida en prebuilt."
    }
    Write-Host ("  {0}  ({1:N0} KB)" -f (Split-Path $prebuiltLoader -Leaf), ((Get-Item $prebuiltLoader).Length / 1KB))

    # ----------------------------------------------------------------- pack
    Step "Paquetes NuGet"
    & "$root\pack.ps1" -Configuration $Configuration -Output $Output -Version $Version
    if ($LASTEXITCODE -ne 0) { Fail "pack.ps1 fallo." }

    # --------------------------------------------------------- zip instalable
    Step "Zip instalable (jugador)"
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    # El runtime se compila una vez mas con la version final para que el banner y el
    # FileVersion del zip coincidan con los del paquete.
    dotnet build "GTABridge\GTABridge.csproj" -c $Configuration $versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { Fail "dotnet build (runtime) fallo." }

    $binDir = Join-Path $root "GTABridge\bin\$Configuration"
    $stage = Join-Path $outDir "runtime-$Version"
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $stage | Out-Null

    # Lo que el jugador copia a <juego>\GTABridge\: el runtime completo, sin .pdb.
    $runtimeFiles = @(
        "GTABridge.dll", "GTABridge.dll.config",
        "EasyHook.dll", "EasyHook32.dll", "EasyLoad32.dll",
        "System.Buffers.dll", "System.Collections.Immutable.dll", "System.Memory.dll",
        "System.Numerics.Vectors.dll", "System.Runtime.CompilerServices.Unsafe.dll"
    )
    foreach ($name in $runtimeFiles) {
        $source = Join-Path $binDir $name
        if (Test-Path $source) { Copy-Item $source (Join-Path $stage $name) }
    }

    # Plugins de ejemplo/smoke: opcionales, pero el smoke es la puerta en partida.
    foreach ($mod in @("GTABridge.Smoke", "VCTest", "VCTrainer", "VCVehicleSpawner", "VCGameplayDemo")) {
        $dll = Join-Path $root "$mod\bin\$Configuration\$mod.net.dll"
        if (Test-Path $dll) { Copy-Item $dll (Join-Path $stage "$mod.net.dll") }
    }

    # El loader ya esta verificado en el paso anterior; se prefiere la copia versionada.
    $loaderCandidates = @(
        (Join-Path $root "GTABridgeLoader\prebuilt\GTABridgeLoader.asi"),
        (Join-Path $root "GTABridgeLoader\bin\$Configuration\GTABridgeLoader.asi"),
        (Join-Path $root "GTABridgeLoader\x86\$Configuration\GTABridgeLoader.asi"),
        (Join-Path $root "artifacts\GTABridgeLoader.asi")
    )
    $loader = $loaderCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($loader) {
        Copy-Item $loader (Join-Path $stage "GTABridgeLoader.asi")
    }
    else {
        Write-Host "  aviso: no hay GTABridgeLoader.asi compilado; el zip sale sin loader." -ForegroundColor Yellow
    }

    # Avisos legales y README junto al runtime (MIT del SDK y licencias de terceros).
    foreach ($doc in @("LICENSE", "THIRD-PARTY.md", "README.md")) {
        $source = Join-Path $root $doc
        if (Test-Path $source) { Copy-Item $source (Join-Path $stage $doc) }
    }

    $zip = Join-Path $outDir "GTABridge.VC-$Version.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
    Remove-Item $stage -Recurse -Force
    Write-Host ("  {0}  ({1:N1} MB)" -f (Split-Path $zip -Leaf), ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green

    # ------------------------------------------------------------------ tag
    if ($Tag) {
        Step "Tag $tagName"
        git tag -a $tagName -m "GTABridge $Version"
        if ($LASTEXITCODE -ne 0) { Fail "git tag fallo." }
        Write-Host "  creado $tagName (se publica con -Publish o con: git push origin $tagName)"
    }

    # -------------------------------------------------------------- publish
    if ($Publish) {
        if (-not $Tag) { Fail "-Publish necesita -Tag." }

        Step "Push del tag"
        git push origin $tagName
        if ($LASTEXITCODE -ne 0) { Fail "git push del tag fallo." }

        Step "Borrador de release en GitHub"
        if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
            Fail "gh no esta instalado: crea el borrador a mano y adjunta $zip y los .nupkg."
        }
        if (-not $env:GH_TOKEN -and -not (gh auth status 2>$null)) {
            Fail "gh no esta autenticado (gh auth login o GH_TOKEN)."
        }

        $assets = @(Get-ChildItem $outDir -Filter "*.nupkg" | ForEach-Object { $_.FullName }) + $zip
        # Studio se versiona aparte; si su zip ya esta en artifacts, viaja en la misma release.
        $assets += @(Get-ChildItem $outDir -Filter "GTABridge.Studio-*.zip" | ForEach-Object { $_.FullName })
        gh release create $tagName $assets --draft --title "GTABridge $Version" --generate-notes
        if ($LASTEXITCODE -ne 0) { Fail "gh release create fallo." }
    }

    Step "Hecho"
    Write-Host "  version  $Version"
    Write-Host "  artefactos en $outDir"
    Write-Host ""
    Write-Host "  Antes de publicar, en partida (GTABRIDGE_SMOKE=1):" -ForegroundColor Yellow
    Write-Host "    - GTABridge.Smoke escribe 'SMOKE OK' en logs\gtabridge-<fecha>.log"
    Write-Host "    - los mods de ejemplo cargan a la vez (incluido VCGameplayDemo) y los cutscenes siguen bien"
    Write-Host "    - guardar/cargar partida y entrar/salir de una cutscene (checklist manual)"
}
finally {
    Pop-Location
}
