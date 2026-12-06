#Requires -Version 5.1
<#
.SYNOPSIS
    Prepara una release de GTABridge: tests, paquetes, zip instalable y tag.

.DESCRIPTION
    Hace todo lo mecanico de una release, en este orden:
      1. comprueba que el arbol esta limpio y en la rama esperada;
      2. pasa los tests (GTABridge.Tests, fuera del juego);
      3. empaqueta GTABridge.VC y la plantilla con la version pedida;
      4. publica GTABridge Studio (la version del .csproj) y deja su zip;
      5. deja el zip "de jugador" con GTABridgeLoader.asi y la carpeta GTABridge\
         (runtime completo, sin mods de fabrica);
      6. opcionalmente crea el tag y el borrador de release en GitHub.

    Con -Update no se crea ningun tag: se reconstruyen los artefactos y, con -Publish,
    se reemplazan los assets de un release que ya existe (gh release upload --clobber).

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
    Con -Update, reemplaza los assets del release existente.

.PARAMETER Update
    Actualiza los assets de un tag/release que ya existe. No crea tags. Pensado para
    corregir la composicion de un release ya publicado sin cambiar la version.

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

    if ($Update) {
        if ($Tag) {
            Fail "-Update reemplaza los assets de un release existente; no combines con -Tag."
        }
        if (-not (git rev-parse --verify --quiet "refs/tags/$tagName")) {
            Fail "El tag $tagName no existe: -Update solo actualiza un release ya publicado."
        }
        if ($Publish -and -not (Get-Command gh -ErrorAction SilentlyContinue)) {
            Fail "gh no esta instalado: no se puede actualizar el release $tagName."
        }
        if ($Publish) {
            gh release view $tagName *> $null
            if ($LASTEXITCODE -ne 0) { Fail "No existe el release $tagName en GitHub." }
        }
    }
    elseif (git rev-parse --verify --quiet "refs/tags/$tagName") {
        Fail "El tag $tagName ya existe. Usa -Update para reemplazar los assets de ese release."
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

    # ---------------------------------------------------------------- salida
    $outDir = Join-Path $root $Output
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null

    # ----------------------------------------------------------------- studio
    # El release del SDK lleva siempre el Studio de la version actual del .csproj.
    Step "GTABridge Studio"
    & "$root\pack-studio.ps1" -Configuration $Configuration -Output $Output
    if ($LASTEXITCODE -ne 0) { Fail "pack-studio.ps1 fallo." }
    [xml]$studioProject = Get-Content (Join-Path $root "tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj")
    $studioVersion = ($studioProject.Project.PropertyGroup | Where-Object { $_.Version } |
        Select-Object -First 1).Version
    if (-not $studioVersion) { Fail "El .csproj de Studio no declara <Version>." }
    $studioZip = Join-Path $outDir "GTABridge.Studio-$studioVersion.zip"
    if (-not (Test-Path $studioZip)) {
        Fail "No se genero GTABridge.Studio-$studioVersion.zip; el release saldria sin Studio."
    }
    Write-Host ("  {0}  ({1:N0} KB)" -f (Split-Path $studioZip -Leaf), ((Get-Item $studioZip).Length / 1KB))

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
    # El runtime se compila una vez mas con la version final para que el banner y el
    # FileVersion del zip coincidan con los del paquete.
    dotnet build "GTABridge\GTABridge.csproj" -c $Configuration $versionArg --nologo -v:minimal
    if ($LASTEXITCODE -ne 0) { Fail "dotnet build (runtime) fallo." }

    $binDir = Join-Path $root "GTABridge\bin\$Configuration"
    $stage = Join-Path $outDir "runtime-$Version"
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    $stagePlugins = Join-Path $stage "GTABridge"
    New-Item -ItemType Directory -Force -Path $stagePlugins | Out-Null

    # Lo que el jugador copia a <juego>\GTABridge\: el runtime completo, sin .pdb.
    $runtimeFiles = @(
        "GTABridge.dll", "GTABridge.dll.config",
        "EasyHook.dll", "EasyHook32.dll", "EasyHook32Svc.exe", "EasyLoad32.dll",
        "System.Buffers.dll", "System.Collections.Immutable.dll", "System.Memory.dll",
        "System.Numerics.Vectors.dll", "System.Runtime.CompilerServices.Unsafe.dll"
    )
    foreach ($name in $runtimeFiles) {
        $source = Join-Path $binDir $name
        if (-not (Test-Path $source)) { Fail "Falta $name en $binDir; el zip saldria incompleto." }
        Copy-Item $source (Join-Path $stagePlugins $name)
    }

    # El loader va a la raiz del juego y el runtime en GTABridge\. Cero mods de fabrica:
    # el zip no lleva ni el smoke ni los proyectos de prueba del repositorio.
    $prebuiltLoader = Join-Path $root "GTABridgeLoader\prebuilt\GTABridgeLoader.asi"
    if (-not (Test-Path $prebuiltLoader)) { Fail "Falta $prebuiltLoader." }
    Copy-Item $prebuiltLoader (Join-Path $stage "GTABridgeLoader.asi")

    # Avisos legales y README dentro de la carpeta del runtime (MIT y terceros).
    foreach ($doc in @("LICENSE", "THIRD-PARTY.md", "README.md")) {
        $source = Join-Path $root $doc
        if (Test-Path $source) { Copy-Item $source (Join-Path $stagePlugins $doc) }
    }

    $mods = @(Get-ChildItem $stage -Recurse -File -Filter "*.net.dll")
    if ($mods.Count -gt 0) {
        Fail ("El zip no debe llevar mods de fabrica: " + (($mods | ForEach-Object { $_.Name }) -join ", "))
    }

    $loaderAsset = Join-Path $outDir "GTABridgeLoader.asi"
    Copy-Item $prebuiltLoader $loaderAsset -Force

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $zip = Join-Path $outDir "GTABridge.VC-$Version.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }

    # Zip con separadores '/' (no '\'): Windows Explorer, 7-Zip y Linux/macOS lo leen igual.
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

    # Comprobacion del contrato del zip: loader en la raiz, runtime en GTABridge\ y
    # ni un solo plugin de fabrica.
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
            if ($entries -notcontains $required) { Fail "El zip no contiene $required." }
        }
        $unexpected = @($entries | Where-Object { $_ -like "*.net.dll" })
        if ($unexpected.Count -gt 0) { Fail ("El zip contiene mods: " + ($unexpected -join ", ")) }
    }
    finally {
        $archive.Dispose()
    }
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
        if (-not $Update -and -not $Tag) { Fail "-Publish necesita -Tag (o -Update para un release existente)." }

        Step "Push del tag"
        if (-not $Update) {
            git push origin $tagName
            if ($LASTEXITCODE -ne 0) { Fail "git push del tag fallo." }
        }
        else {
            Write-Host "  (-Update: el tag $tagName ya existe; no se toca)"
        }

        Step "Release en GitHub"
        if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
            Fail "gh no esta instalado: crea el release a mano y adjunta $zip, Studio y el loader."
        }
        if (-not $env:GH_TOKEN -and -not (gh auth status 2>$null)) {
            Fail "gh no esta autenticado (gh auth login o GH_TOKEN)."
        }

        $assets = @()
        $assets += @(Get-ChildItem $outDir -Filter "GTABridge.VC.$Version.nupkg" | ForEach-Object { $_.FullName })
        $assets += @(Get-ChildItem $outDir -Filter "GTABridge.VC.Templates.$Version.nupkg" | ForEach-Object { $_.FullName })
        $assets += $zip
        $assets += $studioZip
        $assets += $loaderAsset
        $assets = @($assets | Where-Object { Test-Path $_ })

        if ($Update) {
            gh release upload $tagName $assets --clobber
            if ($LASTEXITCODE -ne 0) { Fail "gh release upload fallo." }
        }
        else {
            gh release create $tagName $assets --draft --title "GTABridge $Version" --generate-notes
            if ($LASTEXITCODE -ne 0) { Fail "gh release create fallo." }
        }
    }

    Step "Hecho"
    Write-Host "  version  $Version"
    Write-Host "  artefactos en $outDir"
    Write-Host "  zip      $(Split-Path $zip -Leaf)  (GTABridgeLoader.asi + GTABridge\)"
    Write-Host "  studio   $(Split-Path $studioZip -Leaf)"
    Write-Host "  loader   $(Split-Path $loaderAsset -Leaf)"
    Write-Host ""
    Write-Host "  El zip no lleva mods: solo el loader y el runtime." -ForegroundColor Green
    Write-Host ""
    Write-Host "  Antes de publicar, en partida con un build de desarrollo (GTABRIDGE_SMOKE=1):" -ForegroundColor Yellow
    Write-Host "    - GTABridge.Smoke escribe 'SMOKE OK' en logs\gtabridge-<fecha>.log"
    Write-Host "    - guardar/cargar partida y entrar/salir de una cutscene (checklist manual)"
    Write-Host "    - el smoke es una herramienta interna: no viaja en el zip del release"
}
finally {
    Pop-Location
}
