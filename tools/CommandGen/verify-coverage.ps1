#Requires -Version 5.1
<#
.SYNOPSIS
    Independent audit of the coverage of the Vice City Sanny catalog.

.DESCRIPTION
    It does not trust the generator: it cross-checks three sources and fails if anything does not add up.

      1. tools/CommandGen/data/natives.json  (the 1,436 natives from vc.json)
      2. docs/comandos-vc.md                 (the published table, opcode by opcode)
      3. code: [Sanny] in Generated/Commands/*.g.cs and CoveredBy in EmitCommands.cs,
         with the real signature of the curated member checked by reflection.

    It checks that:
      - the 828 natives with a class are all in the table;
      - the 18 excluded by decision are exactly Credits (3) and Math (15);
      - the 810 in scope have a generated wrapper or a CoveredBy (637 + 173);
      - every wrapper and every CoveredBy exists and matches its command;
      - every declared curated signature really exists in GTABridge.dll;
      - the 90 Verified have an entry with a log in spec/verified.json;
      - the snapshot only brings the `default` extension (no opcode >= 0A00:
        the CLEO Redux extensions are not part of the catalog).

    Requires a GTABridge build (Debug or Release). The assembly is net48/x86:
    the script relaunches itself in 32-bit PowerShell.

.EXAMPLE
    .\tools\CommandGen\verify-coverage.ps1
    .\tools\CommandGen\verify-coverage.ps1 -AssemblyPath GTABridge\bin\Release\GTABridge.dll
#>
[CmdletBinding()]
param(
    [string]$AssemblyPath = ""
)

$ErrorActionPreference = 'Stop'

# GTABridge is x86: it must be loaded in a 32-bit process.
if ([IntPtr]::Size -ne 4) {
    $wow = Join-Path $env:SystemRoot 'SysWOW64\WindowsPowerShell\v1.0\powershell.exe'
    if (-not (Test-Path $wow)) { throw "Cannot find 32-bit PowerShell: $wow" }
    $argList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"")
    if ($AssemblyPath) { $argList += @('-AssemblyPath', "`"$AssemblyPath`"") }
    & $wow @argList
    exit $LASTEXITCODE
}

$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$fail = 0
function Bad($msg) { Write-Output ("FALLO: " + $msg); $script:fail++ }
function Ok($msg)  { Write-Output ("ok: " + $msg) }

if (-not $AssemblyPath) {
    foreach ($candidate in @(
        (Join-Path $root 'GTABridge\bin\Release\GTABridge.dll'),
        (Join-Path $root 'GTABridge\bin\Debug\GTABridge.dll'))) {
        if (Test-Path $candidate) { $AssemblyPath = $candidate; break }
    }
}
if (-not $AssemblyPath -or -not (Test-Path $AssemblyPath)) {
    throw "Cannot find GTABridge.dll. Build the SDK or pass -AssemblyPath."
}

# ---------------------------------------------------------------- natives
$snap = Get-Content (Join-Path $root 'tools\CommandGen\data\natives.json') -Raw | ConvertFrom-Json
$all = @($snap.commands)
$withClass = @($all | Where-Object { $_.class })
$withoutClass = @($all | Where-Object { -not $_.class })
Ok ("nativos=" + $all.Count + " conClase=" + $withClass.Count + " sinClase=" + $withoutClass.Count)
Ok ("snapshot: " + $snap.source + " v" + $snap.sannyVersion + " @" + $snap.sannyCommit.Substring(0, 12))

# The CLEO Redux extensions (audio, imgui, file, ini, clipboard, bitwise, memory)
# start at 0A00 and are not stored: the snapshot only has `default`.
$ext = @($all | Where-Object { [Convert]::ToInt32($_.id, 16) -ge 0x0A00 })
if ($ext.Count -ne 0) { Bad ("hay opcodes de extension (>=0A00): " + $ext.Count) } else { Ok 'sin opcodes >= 0A00: solo la extension default (CLEO queda fuera por decision)' }

# ---------------------------------------------------------------- tabla publicada
$rows = New-Object System.Collections.ArrayList
foreach ($line in Get-Content (Join-Path $root 'docs\comandos-vc.md')) {
    if ($line -match '^\| `([0-9A-F]{4})` \| `([^`]+)` \| ([^|]*) \| ([^|]*) \| ([^|]*) \| ([^|]*) \| (.*) \|$') {
        [void]$rows.Add([pscustomobject]@{
            Opcode = $matches[1]; Sanny = $matches[2]; Class = $matches[3].Trim()
            Member = $matches[4].Trim(); Kind = $matches[5].Trim()
            Status = $matches[6].Trim(); Args = $matches[7].Trim()
        })
    }
}
if ($rows.Count -ne $all.Count) { Bad ("la tabla tiene " + $rows.Count + " filas; esperaba " + $all.Count) } else { Ok ("tabla publicada: " + $rows.Count + " filas, una por nativo") }

$byOpcode = @{}
foreach ($c in $all) { $byOpcode[$c.id] = $c }
$docByOpcode = @{}
foreach ($r in $rows) { $docByOpcode[$r.Opcode] = $r }

$docMismatch = @($rows | Where-Object { -not $byOpcode.ContainsKey($_.Opcode) -or $byOpcode[$_.Opcode].name -ne $_.Sanny })
if ($docMismatch.Count -gt 0) { Bad ("filas que no cuadran con natives.json: " + $docMismatch.Count) } else { Ok 'cada fila (opcode + nombre) cuadra con natives.json' }

# ---------------------------------------------------------------- excluded by decision
$excludedClasses = @{ 'Credits' = 3; 'Math' = 15 }
foreach ($cls in $excludedClasses.Keys) {
    $n = @($withClass | Where-Object { $_.class -eq $cls }).Count
    if ($n -ne $excludedClasses[$cls]) { Bad ("clase excluida " + $cls + ": " + $n + " comandos, esperaba " + $excludedClasses[$cls]) }
}
$excludedCount = ($excludedClasses.Values | Measure-Object -Sum).Sum
$inScope = @($withClass | Where-Object { -not $excludedClasses.ContainsKey($_.class) })
if ($inScope.Count -ne 810) { Bad ("en alcance deberia haber 810 comandos, hay " + $inScope.Count) } else { Ok ("excluidos por decision: " + $excludedCount + " (Credits 3 + Math 15); en alcance: " + $inScope.Count) }

$docWithClass = @($rows | Where-Object { $_.Class -ne '' -and $_.Status -ne '-' })
if ($docWithClass.Count -ne $inScope.Count) { Bad ("filas con wrapper=" + $docWithClass.Count + " vs alcance=" + $inScope.Count) }
$st = $docWithClass | Group-Object Status
Ok ("estados publicados: " + (($st | ForEach-Object { $_.Name + '=' + $_.Count }) -join ', '))

$sinClaseConEstado = @($rows | Where-Object { $_.Class -eq '' -and $_.Status -ne '-' })
if ($sinClaseConEstado.Count -ne 0) { Bad ("comandos sin clase con wrapper: " + $sinClaseConEstado.Count) } else { Ok ("los " + $withoutClass.Count + " comandos sin clase quedan fuera (C# cubre if/while/variables/Math)") }

# ---------------------------------------------------------------- wrappers generados
$gen = New-Object System.Collections.ArrayList
foreach ($f in Get-ChildItem (Join-Path $root 'GTABridge\Gameplay\Generated\Commands') -Filter *.g.cs) {
    foreach ($line in Get-Content $f.FullName) {
        if ($line -match '\[Sanny\("([^"]+)", 0x([0-9A-Fa-f]+), ClassName = "([^"]+)"\)\]') {
            [void]$gen.Add([pscustomobject]@{ Sanny = $matches[1]; Opcode = $matches[2].ToUpper(); Class = $matches[3]; File = $f.Name })
        }
    }
}
Ok ("atributos [Sanny] en Generated/Commands: " + $gen.Count)

$genKey = @{}
foreach ($g in $gen) {
    $k = $g.Class + '|' + $g.Opcode
    if ($genKey.ContainsKey($k)) { Bad ("wrapper duplicado " + $k) } else { $genKey[$k] = $g }
}
$genBad = @()
foreach ($g in $gen) {
    if (-not $byOpcode.ContainsKey($g.Opcode)) { $genBad += ($g.Opcode + ' no existe'); continue }
    $c = $byOpcode[$g.Opcode]
    if ($c.name -ne $g.Sanny -or $c.class -ne $g.Class) { $genBad += ($g.Opcode + ' ' + $c.class + '.' + $c.name + ' != ' + $g.Class + '.' + $g.Sanny) }
}
if ($genBad.Count -gt 0) { Bad ("wrappers que no cuadran: " + $genBad.Count + ' / ' + (($genBad | Select-Object -First 4) -join '; ')) } else { Ok 'los 637 wrappers cuadran (opcode, nombre, clase) con natives.json' }

# ---------------------------------------------------------------- CoveredBy
$blockLines = New-Object System.Collections.ArrayList
$inBlock = $false
foreach ($line in Get-Content (Join-Path $root 'tools\CommandGen\EmitCommands.cs')) {
    if ($line -match 'CuratedCommandCoverage\s*=') { $inBlock = $true; continue }
    if ($inBlock -and $line -match '^\s*\};') { $inBlock = $false; continue }
    if ($inBlock) { [void]$blockLines.Add($line) }
}
$map = [ordered]@{}
foreach ($m in [regex]::Matches(($blockLines -join "`n"), '\{\s*"([^"]+)"\s*,\s*"([^"]+)"\s*\}')) {
    if ($map.Contains($m.Groups[1].Value)) { Bad ("CoveredBy duplicado: " + $m.Groups[1].Value) }
    $map[$m.Groups[1].Value] = $m.Groups[2].Value
}
Ok ("entradas CoveredBy: " + $map.Count)

$mapBad = @()
foreach ($k in $map.Keys) {
    $parts = $k.Split('.')
    if ($parts.Count -ne 2) { $mapBad += ("clave rara " + $k); continue }
    if (@($all | Where-Object { $_.class -eq $parts[0] -and $_.member -eq $parts[1] }).Count -eq 0) { $mapBad += ("sin nativo " + $k) }
}
if ($mapBad.Count -gt 0) { Bad ("CoveredBy sin comando Sanny: " + ($mapBad -join '; ')) } else { Ok 'cada CoveredBy corresponde a un comando Sanny real' }

$uncovered = @()
foreach ($c in $inScope) {
    $isCurated = $map.Contains($c.class + '.' + $c.member)
    $hasGen = $genKey.ContainsKey($c.class + '|' + $c.id)
    if (-not $isCurated -and -not $hasGen) { $uncovered += ($c.id + ' ' + $c.class + '.' + $c.member) }
    if ($isCurated -and $hasGen) { $uncovered += ($c.id + ' ' + $c.class + '.' + $c.member + ' (duplicado logico)') }
}
if ($uncovered.Count -gt 0) { Bad ("comandos en alcance sin wrapper ni CoveredBy: " + $uncovered.Count + ' / ' + (($uncovered | Select-Object -First 6) -join '; ')) } else { Ok '810/810: cada comando en alcance tiene wrapper generado o CoveredBy' }
if (($gen.Count + $map.Count) -ne $inScope.Count) { Bad ("637+" + $map.Count + " != " + $inScope.Count) }

# ---------------------------------------------------------------- firmas curadas reales
$asm = [Reflection.Assembly]::LoadFrom($AssemblyPath)
try { $types = $asm.GetTypes() } catch [Reflection.ReflectionTypeLoadException] { $types = @($_.Exception.Types | Where-Object { $_ }) }
Ok ("tipos cargados por reflexion desde " + (Split-Path $AssemblyPath -Leaf) + ": " + $types.Count)

$norm = @{ 'int'='Int32'; 'uint'='UInt32'; 'short'='Int16'; 'ushort'='UInt16'; 'byte'='Byte'; 'sbyte'='SByte'; 'bool'='Boolean'; 'float'='Single'; 'double'='Double'; 'long'='Int64'; 'ulong'='UInt64'; 'char'='Char'; 'string'='String'; 'object'='Object'; 'void'='Void' }
function NormName($n) {
    $n = $n.Trim()
    if ($norm.ContainsKey($n)) { return $norm[$n] }
    if ($n.Contains('.')) { $n = $n.Substring($n.LastIndexOf('.') + 1) }
    return $n
}

$sigBad = @()
foreach ($k in $map.Keys) {
    $target = $map[$k]
    $m = [regex]::Match($target, '^(?<type>[\w\.]+)\.(?<method>\w+)(?:\((?<args>.*)\))?$')
    if (-not $m.Success) { $sigBad += ("firma ilegible " + $k + ' -> ' + $target); continue }
    $typeName = $m.Groups['type'].Value
    $methodName = $m.Groups['method'].Value
    $type = @($types | Where-Object { $_.Name -eq $typeName -and ($_.Namespace -eq 'GTABridge.Gameplay' -or $_.Namespace -eq 'GTABridge.ViceCity' -or $_.Namespace -eq 'GTABridge') })
    if ($type.Count -eq 0) { $sigBad += ("tipo no encontrado " + $target); continue }
    $members = @($type[0].GetMembers([Reflection.BindingFlags]'Public,Static,Instance') | Where-Object { $_.Name -eq $methodName })
    if ($members.Count -eq 0) { $sigBad += ("miembro no encontrado " + $target); continue }
    if (-not $m.Groups['args'].Success) { continue }
    $want = @($m.Groups['args'].Value.Split(',') | ForEach-Object { NormName $_ } | Where-Object { $_ -ne '' })
    $match = $false
    foreach ($mem in $members) {
        if ($mem -isnot [Reflection.MethodInfo]) { continue }
        $ps = @($mem.GetParameters())
        if ($ps.Count -ne $want.Count) { continue }
        $okAll = $true
        for ($i = 0; $i -lt $ps.Count; $i++) {
            if ((NormName $ps[$i].ParameterType.Name) -ne $want[$i]) { $okAll = $false; break }
        }
        if ($okAll) { $match = $true; break }
    }
    if (-not $match) { $sigBad += ("firma distinta " + $k + ' -> ' + $target) }
}
if ($sigBad.Count -gt 0) { Bad ("CoveredBy con destino inexistente o firma distinta: " + $sigBad.Count); $sigBad | ForEach-Object { Write-Output ('   ' + $_) } } else { Ok 'cada CoveredBy apunta a un miembro publico real con la firma declarada' }

# ---------------------------------------------------------------- estados coherentes
$statusBad = @()
foreach ($r in $docWithClass) {
    $isCurated = $map.Contains($r.Class + '.' + $byOpcode[$r.Opcode].member)
    $hasGen = $genKey.ContainsKey($r.Class + '|' + $r.Opcode)
    if ($r.Status -eq 'Ported' -and -not $isCurated) { $statusBad += ($r.Opcode + ' Ported sin CoveredBy') }
    if ($r.Status -eq 'Ported' -and $hasGen) { $statusBad += ($r.Opcode + ' Ported y ademas generado') }
    if ($r.Status -eq 'Generated' -and -not $hasGen) { $statusBad += ($r.Opcode + ' Generated sin wrapper') }
    if ($r.Status -eq 'Verified' -and -not ($hasGen -or $isCurated)) { $statusBad += ($r.Opcode + ' Verified sin wrapper') }
}
if ($statusBad.Count -gt 0) { Bad ("estados incoherentes: " + $statusBad.Count); $statusBad | Select-Object -First 10 | ForEach-Object { Write-Output ('   ' + $_) } } else { Ok 'estados Generated/Ported/Verified coherentes con el codigo' }

# ---------------------------------------------------------------- verified.json
$v = Get-Content (Join-Path $root 'tools\CommandGen\spec\verified.json') -Raw | ConvertFrom-Json
$vNames = @($v.commands | ForEach-Object { $_.sanny })
Ok ("verified.json: " + $vNames.Count + " entradas")
$dups = @($vNames | Group-Object | Where-Object Count -gt 1)
if ($dups.Count -gt 0) { Bad ("verified.json con duplicados: " + (($dups | ForEach-Object Name) -join ', ')) }
$vBad = @()
foreach ($n in $vNames) {
    $c = @($all | Where-Object { $_.name -eq $n })
    if ($c.Count -eq 0) { $vBad += ("no existe " + $n); continue }
    if (-not $c[0].class) { $vBad += ("sin clase " + $n); continue }
    if ($excludedClasses.ContainsKey($c[0].class)) { $vBad += ("clase excluida " + $n) }
    if ($docByOpcode[$c[0].id].Status -ne 'Verified') { $vBad += ($n + ' no sale Verified en la tabla') }
}
if ($vBad.Count -gt 0) { Bad ("verified.json incoherente: " + ($vBad -join '; ')) } else { Ok 'las 90 entradas de verified.json existen, tienen clase y salen Verified en la tabla' }

$missingV = @($docWithClass | Where-Object { $_.Status -eq 'Verified' -and $vNames -notcontains $_.Sanny })
if ($missingV.Count -gt 0) { Bad ("Verified sin entrada en verified.json: " + (($missingV | ForEach-Object Sanny) -join ', ')) } else { Ok 'todas las filas Verified tienen log en verified.json' }

Write-Output ''
if ($fail -eq 0) { Write-Output '=== AUDITORIA OK ===' } else { Write-Output ('=== AUDITORIA CON ' + $fail + ' FALLOS ==='); exit 1 }
