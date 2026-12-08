#Requires -Version 5.1
<#
.SYNOPSIS
    Diagnoses and synchronizes the GTABridge worktrees with origin/master.

.DESCRIPTION
    Project rule: no worktree may work on an out-of-date HEAD.
    This script:

      1. runs `git fetch --prune` (unless -NoFetch);
      2. walks the worktrees (or only the current one) and shows branch, uncommitted
         changes and commits ahead/behind with respect to its upstream (or origin/master);
      3. with -Pull, fast-forwards the clean worktrees that are only
         behind;
      4. with -Push, publishes the HEAD of the current worktree to origin/master;
      5. with -InstallHooks, installs the local notice hooks.

    It does not make merge commits, does not rebase and never uses --force: on divergence
    it warns and leaves the decision to the person.

.PARAMETER All
    Applies the diagnosis (and -Pull) to all worktrees, not only the current one.

.PARAMETER Pull
    Fast-forward of the clean worktrees that are behind and have no commits of their
    own. A dirty worktree or one with its own commits is not touched.

.PARAMETER Push
    Publishes the HEAD of the current worktree. If the branch has no upstream, it
    configures it against origin/master.

.PARAMETER SetUpstream
    Configures the upstream of the current worktree to origin/master (useful for
    session branches that were born without tracking).

.PARAMETER InstallHooks
    Installs tools\git-hooks\* in the common hooks directory of the repo. The
    hooks block commits from an out-of-date worktree and warn about unpushed
    commits.

.PARAMETER NoFetch
    Does not contact the remote; uses the local references.

.PARAMETER Remote
    Remote to use. origin by default.

.PARAMETER Branch
    Integration branch. master by default.

.EXAMPLE
    .\sync.ps1
    Diagnosis of the current worktree.

.EXAMPLE
    .\sync.ps1 -All
    Diagnosis of all worktrees.

.EXAMPLE
    .\sync.ps1 -All -Pull
    Fast-forwards the clean worktrees that are only behind.

.EXAMPLE
    .\sync.ps1 -Push
    Publishes the current commit to origin/master.

.EXAMPLE
    .\sync.ps1 -InstallHooks
    Installs the local hooks (once per clone).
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
        Fail "could not list the worktrees"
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
        # for-each-ref returns empty (exit 0) if the branch has no upstream; rev-parse '@{u}'
        # writes to stderr and in PowerShell 5.1 that becomes a native error.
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
    $upstream = if ($state.Upstream) { $state.Upstream } else { "(no upstream; base $($state.Base))" }

    Write-Host ("{0} {1}" -f $mark, $state.Path) -ForegroundColor Cyan
    Write-Host ("    branch: {0}   upstream: {1}" -f $branch, $upstream)
    Write-Host ("    uncommitted: {0}   ahead: {1}   behind: {2}" -f `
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
    if (-not $common) { Fail "could not locate the common git directory" }
    if (-not [System.IO.Path]::IsPathRooted($common)) {
        $common = Join-Path (Get-Location) $common
    }

    $sourceDir = Join-Path $PSScriptRoot "tools\git-hooks"
    if (-not (Test-Path $sourceDir)) { Fail "$sourceDir does not exist" }

    $hooksDir = Join-Path $common "hooks"
    New-Item -ItemType Directory -Force -Path $hooksDir | Out-Null

    foreach ($name in @("pre-commit", "post-commit")) {
        $source = Join-Path $sourceDir $name
        $target = Join-Path $hooksDir $name
        if (-not (Test-Path $source)) { Fail "$source does not exist" }

        # The hooks run with sh: force LF even if the checkout uses CRLF.
        $text = [System.IO.File]::ReadAllText($source) -replace "`r`n", "`n"
        [System.IO.File]::WriteAllText($target, $text)

        if (Get-Command chmod -ErrorAction SilentlyContinue) {
            & chmod +x $target 2>$null
        }
    }

    Say "hooks installed in $hooksDir" "Green"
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
        Write-Warning "could not fetch from $Remote; using the local references"
    }
}

$currentPath = Normalize-Path ((git rev-parse --show-toplevel).Trim())
if ($LASTEXITCODE -ne 0) { Fail "this does not look like a git worktree" }

$worktrees = @(Get-Worktrees)
$selected = if ($All) {
    $worktrees
} else {
    @($worktrees | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })
}
if ($selected.Count -eq 0) { Fail "the current worktree was not found in 'git worktree list'" }

$states = @($selected | ForEach-Object { Get-State $_ })

Say "worktrees: $($states.Count) (Remote=$Remote Branch=$Branch)" "Cyan"
foreach ($state in $states) {
    $isCurrent = (Normalize-Path $state.Path) -ieq $currentPath
    Write-State $state $isCurrent
}

if ($SetUpstream) {
    $current = @($states | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })
    if ($current.Count -eq 0) { Fail "the current worktree was not found" }
    if ($current[0].Detached) { Fail "detached HEAD: create a branch before configuring upstream" }

    & git -C $currentPath branch --set-upstream-to="$Remote/$Branch"
    if ($LASTEXITCODE -ne 0) { Fail "could not configure the upstream to $Remote/$Branch" }
    Say "upstream of $($current[0].Branch) -> $Remote/$Branch" "Green"

    $states = @($selected | ForEach-Object { Get-State $_ })
    $currentState = @($states | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })[0]
    Write-State $currentState $true
}

if ($Pull) {
    for ($i = 0; $i -lt $states.Count; $i++) {
        $state = $states[$i]
        if ($state.Behind -eq 0) { continue }

        if ($state.Detached) {
            Say "not touching $($state.Path): detached HEAD" "Yellow"
            continue
        }
        if (-not $state.CountsOk) {
            Say "not touching $($state.Path): reference $($state.Base) is missing" "Yellow"
            continue
        }
        if ($state.Ahead -gt 0) {
            Say "not touching $($state.Path): it has $($state.Ahead) commit(s) of its own (manual rebase)" "Yellow"
            continue
        }
        if ($state.Dirty -gt 0) {
            Say "not touching $($state.Path): there are $($state.Dirty) uncommitted change(s)" "Yellow"
            continue
        }

        Say "fast-forward $($state.Path) -> $($state.Base)" "Cyan"
        & git -C $state.Path merge --ff-only $state.Base
        if ($LASTEXITCODE -ne 0) { Fail "fast-forward of $($state.Path) failed" }
    }

    $states = @($selected | ForEach-Object { Get-State $_ })
    Say "state after -Pull:" "Cyan"
    foreach ($state in $states) {
        Write-State $state ((Normalize-Path $state.Path) -ieq $currentPath)
    }
}

if ($Push) {
    if ($All) { Fail "-Push publishes only the current worktree; do not combine it with -All" }

    $current = @($states | Where-Object { (Normalize-Path $_.Path) -ieq $currentPath })
    if ($current.Count -eq 0) { Fail "the current worktree was not found" }
    $state = $current[0]

    if ($state.Detached) { Fail "detached HEAD: create a branch before pushing" }
    if (-not $state.CountsOk) { Fail "could not compare with $($state.Base)" }
    if ($state.Behind -gt 0) {
        Fail "you are $($state.Behind) commit(s) behind $($state.Base); synchronize before pushing"
    }
    if ($state.Ahead -eq 0) {
        Say "nothing to push: HEAD is already at $($state.Base)" "Green"
    }
    else {
        if ($state.Upstream) {
            # The local branch may have a different name than its upstream (e.g. ete-okkk/SDK ->
            # origin/master). A plain `git push` fails with push.default=simple; use the
            # explicit refspec of the configured upstream.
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
            Fail "push rejected; synchronize (.\sync.ps1 -All -Pull), rebase and retry"
        }
        Say "commit published to $Remote/$Branch" "Green"
    }

    $states = @($selected | ForEach-Object { Get-State $_ })
    foreach ($state in $states) {
        Write-State $state ((Normalize-Path $state.Path) -ieq $currentPath)
    }
}

$problems = @($states | Where-Object { -not (Test-Ok $_) })
if ($problems.Count -gt 0) {
    Say "there are $($problems.Count) worktree(s) out of date or without upstream" "Yellow"
    Say "synchronize: .\sync.ps1 -All -Pull   |   publish: .\sync.ps1 -Push   |   upstream: .\sync.ps1 -SetUpstream" "Yellow"
    exit 1
}

Say "everything synchronized with $Remote/$Branch" "Green"
exit 0
