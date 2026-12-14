param(
    [string]$Fuente = 'C:\Users\josea\repos\ASSISTENTE-O-NS\c00lgui.ps1',
    [string]$Salida = (Join-Path $PSScriptRoot 'intros_ps')
)
# Saca de c00lgui.ps1 la intro de cada estilo (la Transicion-* que llama Efecto-Entrada) a intros_ps\<estilo>.txt:
#  - la función Transicion-* entera, con los comentarios y variables que tiene justo encima
#  - las funciones que llama y que solo usan las intros de ese estilo (siguiendo las llamadas)
#  - las funciones generales a las que llama se nombran, no se copian
$ErrorActionPreference = 'Stop'
$texto = [IO.File]::ReadAllText($Fuente)
$lineas = $texto -split "`r?`n"
$tok = $null; $err = $null
$ast = [System.Management.Automation.Language.Parser]::ParseInput($texto, [ref]$tok, [ref]$err)
$funcs = @{}; $orden = @()
foreach ($f in $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true)) { $funcs[$f.Name] = $f; $orden += $f }
$orden = @($orden | Sort-Object { $_.Extent.StartLineNumber })
function Llamadas($nodo) {
    $r = New-Object System.Collections.Generic.HashSet[string]
    foreach ($c in $nodo.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] }, $true)) {
        $nom = $c.GetCommandName(); if ($nom -and $funcs.ContainsKey($nom)) { [void]$r.Add($nom) }
    }
    , $r
}
# estilo -> Transicion-* según el switch de Efecto-Entrada
$ee = $funcs['Efecto-Entrada']
$mapa = [ordered]@{}
foreach ($sw in $ee.FindAll({ param($n) $n -is [System.Management.Automation.Language.SwitchStatementAst] }, $true)) {
    foreach ($cl in $sw.Clauses) {
        $e = $cl.Item1.Extent.Text.Trim("'", '"')
        $ll = @(Llamadas $cl.Item2); if ($ll.Count) { $mapa[$e] = $ll[0] }
    }
}
# funciones "de intro": entre la sección de transiciones y la lógica (10810-14610), salvo la base
$base = @('Intro-Overlay', 'Saltar-Intro', 'Dibujar-Cubriendo', 'Yt-Pastilla', 'Glitch', 'Decir', 'Decir-Fijo')
# (zona de skins + zona de intros; fuera quedan los ajustes del principio, las discusiones y la lógica general)
function EsDeIntro($n) { $l = $funcs[$n].Extent.StartLineNumber; ($l -ge 2547 -and $l -lt 14610) -and -not ($l -ge 10179 -and $l -lt 10810) -and ($base -notcontains $n) }
# texto de una función con el bloque de comentarios/variables que tiene justo encima (hasta la función anterior)
function ConCabecera($f) {
    $ini = $f.Extent.StartLineNumber; $prev = 0
    foreach ($o in $orden) { if ($o.Extent.EndLineNumber -lt $ini) { $prev = $o.Extent.EndLineNumber } else { break } }
    $desde = [Math]::Max($prev + 1, $ini - 40)
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("##### $($f.Name) — líneas $desde-$($f.Extent.EndLineNumber)")
    for ($i = $desde; $i -le $f.Extent.EndLineNumber; $i++) { [void]$sb.AppendLine($lineas[$i - 1]) }
    $sb.ToString()
}
# cuántas intros usan cada función
$alc = @{}
foreach ($e in $mapa.Keys) {
    $set = New-Object System.Collections.Generic.HashSet[string]; $gen = New-Object System.Collections.Generic.HashSet[string]
    $pend = New-Object System.Collections.Queue; $pend.Enqueue($mapa[$e])
    while ($pend.Count) {
        $n = $pend.Dequeue()
        if (-not (EsDeIntro $n)) { [void]$gen.Add($n); continue }
        if ($set.Add($n)) { foreach ($m in (Llamadas $funcs[$n].Body)) { $pend.Enqueue($m) } }
    }
    $alc[$e] = @($set, $gen)
}
$cuenta = @{}; foreach ($e in $mapa.Keys) { foreach ($n in $alc[$e][0]) { $cuenta[$n] = 1 + [int]$cuenta[$n] } }
New-Item -ItemType Directory -Force $Salida | Out-Null
$res = @()
foreach ($e in $mapa.Keys) {
    $sb = New-Object System.Text.StringBuilder
    $propias = @($alc[$e][0] | Where-Object { $cuenta[$_] -le 1 } | Sort-Object { $funcs[$_].Extent.StartLineNumber })
    $compart = @($alc[$e][0] | Where-Object { $cuenta[$_] -gt 1 } | Sort-Object)
    [void]$sb.AppendLine("##### INTRO del estilo '$e' = $($mapa[$e]) — extraído de c00lgui.ps1 (los números son líneas del original)")
    [void]$sb.AppendLine("##### Base ya portada en EXE (no copiar): Intro-Overlay = P.IntroOverlay(total, pintar(g,W,H,paso), alTick(ov,paso), final); Saltar-Intro = P.SaltarIntro() + gancho AlSaltarIntro(); `$script:iDespues = P.IDespues; `$script:iRecursos = P.IRecursos; `$script:reproductores = P.IReproductores; `$script:iPaso = P.IPaso; `$script:iOv = P.IOv")
    [void]$sb.AppendLine("##### Funciones de intro compartidas con otras intros (portar una vez en src\Estilos\Compartido\Intros.cs si no existen): " + ($compart -join ', '))
    [void]$sb.AppendLine("##### Funciones generales a las que llama (ver CHULETA.md): " + (@($alc[$e][1] | Sort-Object) -join ', '))
    [void]$sb.AppendLine()
    foreach ($n in $propias) { [void]$sb.AppendLine((ConCabecera $funcs[$n])) }
    [IO.File]::WriteAllText((Join-Path $Salida "$e.txt"), $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
    $res += '{0,-10} {1,-22} {2,5} líneas  compartidas={3}' -f $e, $mapa[$e], ($sb.ToString() -split "`n").Count, $compart.Count
}
# las compartidas, juntas en un archivo
$todas = @($cuenta.Keys | Where-Object { $cuenta[$_] -gt 1 } | Sort-Object { $funcs[$_].Extent.StartLineNumber })
$sc = New-Object System.Text.StringBuilder
[void]$sc.AppendLine("##### FUNCIONES DE INTRO COMPARTIDAS (las usa más de una intro)")
foreach ($n in $todas) { [void]$sc.AppendLine("##### usada por $($cuenta[$n]) intros"); [void]$sc.AppendLine((ConCabecera $funcs[$n])) }
[IO.File]::WriteAllText((Join-Path $Salida '_compartidas.txt'), $sc.ToString(), (New-Object System.Text.UTF8Encoding($false)))
$res; "compartidas: $($todas.Count) funciones -> _compartidas.txt"
