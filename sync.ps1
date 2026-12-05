#Requires -Version 5.1
<#
.SYNOPSIS
    Diagnostica y sincroniza los worktrees de GTASDK.NET con origin/master.

.DESCRIPTION
    Regla del proyecto: ningun worktree puede trabajar sobre un HEAD desfasado.
    Este script:

      1. hace `git fetch --prune` (salvo -NoFetch);
      2. recorre los worktrees (o solo el actual) y muestra rama, cambios sin
         commitear y commits ahead/behind respecto de su upstream (o origin/master);
      3. con -Pull, avanza por fast-forward los worktrees limpios que solo estan
         detras;
      4. con -Push, publica el HEAD del worktree actual en origin/master;
      5. con -InstallHooks, instala los hooks locales de aviso.

    No hace merge commits, no rebasea y nunca usa --force: si hay divergencia,
    avisa y deja la decision a la persona.

.PARAMETER All
    Aplica el diagnostico (y -Pull) a todos los worktrees, no solo al actual.

.PARAMETER Pull
    Fast-forward de los worktrees limpios que estan detras y no tienen commits
    propios. Un worktree sucio o con commits propios no se toca.

.PARAMETER Push
    Publica el HEAD del worktree actual. Si la rama no tiene upstream, la
    configura contra origin/master.

.PARAMETER SetUpstream
    Configura el upstream del worktree actual a origin/master (util para ramas
    de sesion que nacieron sin tracking).

.PARAMETER InstallHooks
    Instala tools\git-hooks\* en el directorio de hooks comun del repo. Los
    hooks bloquean commits desde un worktree desfasado y avisan de commits sin
    pushear.

.PARAMETER NoFetch
    No contacta con el remoto; usa las referencias locales.

.PARAMETER Remote
    Remoto a usar. Por defecto origin.

.PARAMETER Branch
    Rama de integracion. Por defecto master.

.EXAMPLE
    .\sync.ps1
    Diagnostico del worktree actual.

.EXAMPLE
    .\sync.ps1 -All
    Diagnostico de todos los worktrees.

.EXAMPLE
    .\sync.ps1 -All -Pull
    Sincroniza por fast-forward los worktrees limpios que solo estan detras.

.EXAMPLE
    .\sync.ps1 -Push
    Publica el commit actual en origin/master.

.EXAMPLE
    .\sync.ps1 -InstallHooks
    Instala los hooks locales (una vez por clon).
#>
[CmdletBinding()]
param(
    [switch]$All,
    [switch]$Pull,
    [switch]$Push,
    [switch]$SetUpstream,
    [switch]$InstallHooks,
    [switch]$NoFetch,
    [string]$Remote = "origin",
    [string]$Branch = "master"
)

$ErrorActionPreference = "Continue"

function Say([string]$text, [string]$color = "Gray") {
    Write-Host "[sync] $text" -ForegroundColor $color
}

function Fail([string]$text) {
    Write-Host "[sync] ERROR: $text" -ForegroundColor Red
    exit 2
}

function Normalize-Path([string]$path) {
    return ([System.IO.Path]::GetFullPath($path)).TrimEnd('\', '/')
}

function Get-Worktrees {
    $list = @()
    $current = $null
    $lines = @(& git worktree list --porcelain 2>$null)
    if ($LASTEXITCODE -ne 0) {
        Fail "no se pudieron listar los worktrees"
    }

    foreach ($line in $lines) {
        if ($line -like "worktree *") {
            if ($null -ne $current) { $list += [pscustomobject]$current }
            $current = @{
                Path = $line.Substring(9)
                Head = ""
                Branch = ""
                Detached = $false
            }
        }
        elseif ($null -ne $current -and $line -like "HEAD *") {
            $current.Head = $line.Substring(5)
        }
        elseif ($null -ne $current -and $line -like "branch refs/heads/*") {
            $current.Branch = $line.Substring(7).Replace("refs/heads/", "")
        }
        elseif ($null -ne $current -and $line -eq "detached") {
            $current.Detached = $true
        }
    }

    if ($null -ne $current) { $list += [pscustomobject]$current }
    return $list
}

function Get-State($worktree) {
    $path = $worktree.Path

    $dirtyLines = @(& git -C $path status --porcelain 2>$null)
    $dirty = @($dirtyLines | Where-Object { $_ -ne "" }).Count

    $upstream = $null
    if ($worktree.Branch) {
        # for-each-ref devuelve vacio (exit 0) si la rama no tiene upstream; rev-parse '@{u}'
        # escribe en stderr y en PowerShell 5.1 eso se convierte en un error nativo.
        $ref = "refs/heads/" + $worktree.Branch
        $upstreamLines = @(& git -C $path for-each-ref --format='%(upstream:short)' $ref 2>$null)
        if ($LASTEXITCODE -eq 0 -and $upstreamLines.Count -gt 0 -and $upstreamLines[0]) {
            $upstream = ([string]$upstreamLines[0]).Trim()
        }
    }

    $base = if ($upstream) { $upstream } else { "$Remote/$Branch" }
    $ahead = 0
    $behind = 0
    $countsOk = $false

    $verify = @(& git -C $path rev-parse --verify --quiet $base 2>$null)
    if ($LASTEXITCODE -eq 0 -and $verify.Count -gt 0) {
        $countLines = @(& git -C $path rev-list --left-right --count "HEAD...$base" 2>$null)
        if ($LASTEXITCODE -eq 0 -and $countLines.Count -gt 0) {
            $parts = ([string]$countLines[0]).Trim() -split "\s+"
            if ($parts.Count -ge 2) {
                $ahead = [int]$parts[0]
                $behind = [int]$parts[1]
                $countsOk = $true
            }
        }
    }

    return [pscustomobject]@{
        Path = $path
        Branch = $worktree.Branch
        Head = $worktree.Head
        Detached = $worktree.Detached
        Dirty = $dirty
        Upstream = $upstream
        Base = $base
        Ahead = $ahead
        Behind = $behind
        CountsOk = $countsOk
    }
}

function Write-State($state, [bool]$isCurrent) {
    $mark = if ($isCurrent) { "*" } else { " " }
    $branch = if ($state.Detached) { "(detached)" } else { $state.Branch }
    $upstream = if ($state.Upstream) { $state.Upstream } else { "(sin upstream; base $($state.Base))" }

    Write-Host ("{0} {1}" -f $mark, $state.Path) -ForegroundColor Cyan
    Write-Host ("    rama: {0}   upstream: {1}" -f $branch, $upstream)
    Write-Host ("    sin commitear: {0}   ahead: {1}   behind: {2}" -f `
        $state.Dirty, $state.Ahead, $state.Behind)
}

function Test-Ok($state) {
    if ($state.Detached) { return $false }
    if (-not $state.CountsOk) { return $false }
    if ($state.Ahead -gt 0) { return $false }
    if ($state.Behind -gt 0) { return $false }
    if (-not $state.Upstream) { return $false }
    return $true
}

function Install-Hooks {
    $common = (git rev-parse --git-common-dir).Trim()
    if (-not $common) { Fail "no se pudo localizar el directorio comun de git" }
    if (-not [System.IO.Path]::IsPathRooted($common)) {
        $common = Join-Path (Get-Location) $common
    }

    $sourceDir = Join-Path $PSScriptRoot "tools\git-hooks"
    if (-not (Test-Path $sourceDir)) { Fail "no existe $sourceDir" }

    $hooksDir = Join-Path $common "hooks"
    New-Item -ItemType Directory -Force -Path $hooksDir | Out-Null

    foreach ($name in @("pre-commit", "post-commit")) {
        $source = Join-Path $sourceDir $name
        $target = Join-Path $hooksDir $name
        if (-not (Test-Path $source)) { Fail "no existe $source" }

        # Los hooks se ejecutan con sh: forzar LF aunque el checkout use CRLF.
        $text = [System.IO.File]::ReadAllText($source) -replace "`r`n", "`n"
        [System.IO.File]::WriteAllText($target, $text)

        if (Get-Command chmod -ErrorAction SilentlyContinue) {
            & chmod +x $target 2>$null
        }
    }

    Say "hooks instalados en $hooksDir" "Green"
}

# --------------------------------------------------------------------------- main

if ($InstallHooks) {
    Install-Hooks
    if (-not ($All -or $Pull -or $Push -or $SetUpstream)) {
        return
    }
}

if (-not $NoFetch) {
    Say "git fetch $Remote --prune" "Cyan"
    & git fetch $Remote --prune
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "no se pudo hacer fetch de $Remote; se usan las referencias locales"
    }
}

$currentPath = Normalize-Path ((git rev-parse --show-toplevel).Trim())
if ($LASTEXITCODE -ne 0) { Fail "esto no parece un worktree de git" }

$worktrees = @(Get-Worktrees)
$selected = if ($All) {
    $worktrees
} else {
    @($worktrees | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })
}
if ($selected.Count -eq 0) { Fail "no se encontro el worktree actual en 'git worktree list'" }

$states = @($selected | ForEach-Object { Get-State $_ })

Say "worktrees: $($states.Count) (Remote=$Remote Branch=$Branch)" "Cyan"
foreach ($state in $states) {
    $isCurrent = (Normalize-Path $state.Path) -ieq $currentPath
    Write-State $state $isCurrent
}

if ($SetUpstream) {
    $current = @($states | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })
    if ($current.Count -eq 0) { Fail "no se encontro el worktree actual" }
    if ($current[0].Detached) { Fail "HEAD detached: crea una rama antes de configurar upstream" }

    & git -C $currentPath branch --set-upstream-to="$Remote/$Branch"
    if ($LASTEXITCODE -ne 0) { Fail "no se pudo configurar el upstream a $Remote/$Branch" }
    Say "upstream de $($current[0].Branch) -> $Remote/$Branch" "Green"

    $states = @($selected | ForEach-Object { Get-State $_ })
    $currentState = @($states | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })[0]
    Write-State $currentState $true
}

if ($Pull) {
    for ($i = 0; $i -lt $states.Count; $i++) {
        $state = $states[$i]
        if ($state.Behind -eq 0) { continue }

        if ($state.Detached) {
            Say "no se toca $($state.Path): HEAD detached" "Yellow"
            continue
        }
        if (-not $state.CountsOk) {
            Say "no se toca $($state.Path): falta la referencia $($state.Base)" "Yellow"
            continue
        }
        if ($state.Ahead -gt 0) {
            Say "no se toca $($state.Path): tiene $($state.Ahead) commit(s) propios (rebase manual)" "Yellow"
            continue
        }
        if ($state.Dirty -gt 0) {
            Say "no se toca $($state.Path): hay $($state.Dirty) cambio(s) sin commitear" "Yellow"
            continue
        }

        Say "fast-forward $($state.Path) -> $($state.Base)" "Cyan"
        & git -C $state.Path merge --ff-only $state.Base
        if ($LASTEXITCODE -ne 0) { Fail "fallo el fast-forward de $($state.Path)" }
    }

    $states = @($selected | ForEach-Object { Get-State $_ })
    Say "estado tras -Pull:" "Cyan"
    foreach ($state in $states) {
        Write-State $state ((Normalize-Path $state.Path) -ieq $currentPath)
    }
}

if ($Push) {
    if ($All) { Fail "-Push publica solo el worktree actual; no lo combines con -All" }

    $current = @($states | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })
    if ($current.Count -eq 0) { Fail "no se encontro el worktree actual" }
    $state = $current[0]

    if ($state.Detached) { Fail "HEAD detached: crea una rama antes de pushear" }
    if (-not $state.CountsOk) { Fail "no se pudo comparar con $($state.Base)" }
    if ($state.Behind -gt 0) {
        Fail "estas $($state.Behind) commit(s) detras de $($state.Base); sincroniza antes de pushear"
    }
    if ($state.Ahead -eq 0) {
        Say "nada que pushear: HEAD ya esta en $($state.Base)" "Green"
    }
    else {
        if ($state.Upstream) {
            # La rama local puede llamarse distinto que su upstream (p.ej. ete-okkk/SDK ->
            # origin/master). `git push` a secas falla con push.default=simple; usar el
            # refspec explicito del upstream configurado.
            $ref = "refs/heads/" + $state.Branch
            $upRemote = ([string](@(& git -C $state.Path for-each-ref `
                --format='%(upstream:remotename)' $ref 2>$null))[0]).Trim()
            $upRef = ([string](@(& git -C $state.Path for-each-ref `
                --format='%(upstream:remoteref)' $ref 2>$null))[0]).Trim()
            $upBranch = $upRef -replace '^refs/heads/', ''
            if (-not $upRemote) { $upRemote = $Remote }
            if (-not $upBranch) { $upBranch = $Branch }

            Say "git push $upRemote HEAD:$upBranch" "Cyan"
            & git -C $state.Path push $upRemote "HEAD:$upBranch"
        }
        else {
            Say "git push -u $Remote HEAD:$Branch" "Cyan"
            & git -C $state.Path push -u $Remote "HEAD:$Branch"
        }
        if ($LASTEXITCODE -ne 0) {
            Fail "push rechazado; sincroniza (.\sync.ps1 -All -Pull), rebasea y reintenta"
        }
        Say "commit publicado en $Remote/$Branch" "Green"
    }

    $states = @($selected | ForEach-Object { Get-State $_ })
    foreach ($state in $states) {
        Write-State $state ((Normalize-Path $state.Path) -ieq $currentPath)
    }
}

$problems = @($states | Where-Object { -not (Test-Ok $_) })
if ($problems.Count -gt 0) {
    Say "hay $($problems.Count) worktree(s) con desfase o sin upstream" "Yellow"
    Say "sincroniza: .\sync.ps1 -All -Pull   |   publica: .\sync.ps1 -Push   |   upstream: .\sync.ps1 -SetUpstream" "Yellow"
    exit 1
}

Say "todo sincronizado con $Remote/$Branch" "Green"
exit 0
