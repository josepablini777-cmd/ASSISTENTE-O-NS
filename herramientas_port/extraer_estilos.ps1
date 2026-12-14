param(
    [string]$Fuente = 'C:\Users\josea\repos\ASSISTENTE-O-NS\c00lgui.ps1',
    [string]$Salida = (Join-Path $PSScriptRoot 'estilos_ps')
)
# Saca de c00lgui.ps1 todo el código de cada estilo de skin a un archivo pequeño (estilos_ps\<estilo>.txt),
# para que quien lo porte a C# no tenga que leer las 21.000 líneas. Usa el analizador (AST) de PowerShell:
#  1) las ramas 'estilo' de todos los switch (pintar escena, pintar botón, clic en personaje...)
#  2) las funciones a las que llaman esas ramas, siguiendo las llamadas (solo las de ese estilo)
#  3) las secciones "# ===== ... =====" donde viven esas funciones, enteras (variables y timers incluidos)
#  4) las líneas con  Estilo -eq / -in / -ne 'estilo'  y algo de contexto
# Las funciones que usan 3 estilos o más se apuntan como "compartidas" (solo el nombre).
$ErrorActionPreference = 'Stop'
$texto = [IO.File]::ReadAllText($Fuente)
$lineas = $texto -split "`r?`n"
$tok = $null; $err = $null
$ast = [System.Management.Automation.Language.Parser]::ParseInput($texto, [ref]$tok, [ref]$err)

# funciones del archivo
$funcs = @{}
foreach ($f in $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true)) { $funcs[$f.Name] = $f }
function Llamadas($nodo) {
    $r = New-Object System.Collections.Generic.HashSet[string]
    foreach ($c in $nodo.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] }, $true)) {
        $nom = $c.GetCommandName(); if ($nom -and $funcs.ContainsKey($nom)) { [void]$r.Add($nom) }
    }
    , $r
}

# secciones por cabecera
$cabs = @(); for ($i = 0; $i -lt $lineas.Count; $i++) { if ($lineas[$i] -match '^# =================') { $cabs += $i + 1 } }
function SeccionDe([int]$linea) {
    $ini = 1; $fin = $lineas.Count
    foreach ($c in $cabs) { if ($c -le $linea) { $ini = $c } elseif ($c -gt $linea) { $fin = $c - 1; break } }
    , @($ini, $fin)
}

# estilos = los de $Skins
$estilos = @([regex]::Matches($texto, "Estilo = '([a-z]+)'") | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)

# ramas de switch por estilo
$ramas = @{}; foreach ($e in $estilos) { $ramas[$e] = New-Object System.Collections.ArrayList }
foreach ($sw in $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.SwitchStatementAst] }, $true)) {
    foreach ($cl in $sw.Clauses) {
        $v = $cl.Item1.Extent.Text.Trim("'", '"')
        foreach ($e in $estilos) { if ($v -eq $e) { [void]$ramas[$e].Add(@($cl.Item1, $cl.Item2, $sw)) } }
    }
}

# funciones alcanzadas por cada estilo (cierre transitivo desde sus ramas y sus líneas Estilo -eq)
# funciones de las zonas generales del panel (discusiones, lógica, herramientas, guía, ajustes, ventana): no se sigue dentro
function EsGeneral($n) { $l = $funcs[$n].Extent.StartLineNumber; ($l -ge 10179 -and $l -le 10869) -or $l -ge 14610 }
$generales = @{}; foreach ($e in $estilos) { $generales[$e] = New-Object System.Collections.Generic.HashSet[string] }
# título de cada estilo: las secciones cuya cabecera empieza por su primera palabra van enteras
$titulo = @{}; foreach ($m in [regex]::Matches($texto, "Estilo = '([a-z]+)'; Titulo = '([^']+)'")) { $titulo[$m.Groups[1].Value] = $m.Groups[2].Value }
$alc = @{}
foreach ($e in $estilos) {
    $set = New-Object System.Collections.Generic.HashSet[string]
    $pend = New-Object System.Collections.Queue
    foreach ($r in $ramas[$e]) { foreach ($n in (Llamadas $r[1])) { $pend.Enqueue($n) } }
    foreach ($m in [regex]::Matches($texto, "Estilo -(eq|ne) '$e'[^\r\n]*")) {
        foreach ($w in [regex]::Matches($m.Value, '\b([A-Z][A-Za-z]+-[A-Za-z0-9-]+)')) { if ($funcs.ContainsKey($w.Value)) { $pend.Enqueue($w.Value) } }
    }
    while ($pend.Count) {
        $n = $pend.Dequeue()
        if (EsGeneral $n) { [void]$generales[$e].Add($n); continue }   # zonas generales del panel: solo se nombran
        if ($set.Add($n)) { foreach ($m in (Llamadas $funcs[$n].Body)) { $pend.Enqueue($m) } }
    }
    $alc[$e] = $set
}
$cuenta = @{}; foreach ($e in $estilos) { foreach ($n in $alc[$e]) { $cuenta[$n] = 1 + [int]$cuenta[$n] } }

New-Item -ItemType Directory -Force $Salida | Out-Null
$resumen = @()
foreach ($e in $estilos) {
    $sb = New-Object System.Text.StringBuilder
    $propias = @($alc[$e] | Where-Object { $cuenta[$_] -le 2 } | Sort-Object)
    $compart = @($alc[$e] | Where-Object { $cuenta[$_] -gt 2 } | Sort-Object)
    [void]$sb.AppendLine("##### ESTILO '$e' — extraído de c00lgui.ps1 (los números son líneas del original)")
    [void]$sb.AppendLine("##### Funciones compartidas que usa (portar como ayudante común si no existen en EXE): " + ($compart -join ', '))
    [void]$sb.AppendLine("##### Funciones generales del panel a las que llama (ya existen o existirán en VentanaPanel/Herramientas; no se copian): " + (@($generales[$e] | Sort-Object) -join ', '))
    [void]$sb.AppendLine()
    # 1) ramas de switch
    foreach ($r in $ramas[$e]) {
        $fn = $r[2]; $p = $fn.Parent; $donde = ''
        while ($p) { if ($p -is [System.Management.Automation.Language.FunctionDefinitionAst]) { $donde = "function $($p.Name)"; break }; $p = $p.Parent }
        if (-not $donde) { $donde = 'nivel superior (p. ej. $form.Add_Paint)' }
        [void]$sb.AppendLine("##### RAMA del switch en $donde — línea $($r[0].Extent.StartLineNumber)")
        [void]$sb.AppendLine("'$e' " + $r[1].Extent.Text); [void]$sb.AppendLine()
    }
    # 2+3) secciones con sus funciones propias (enteras, una vez cada una)
    $hechas = @{}
    # secciones con el nombre de la skin en la cabecera (p. ej. "ROARING KNIGHT: EL MINIJUEGO")
    $pal = @(($titulo[$e] -split '[^\p{L}0-9]+') | Where-Object { $_.Length -ge 4 } | Select-Object -First 1)
    if ($pal.Count) {
        $patron = '^# =+ ' + [regex]::Escape($pal[0].ToUpper()) + '\b'
        foreach ($c in $cabs) {
            if ($c -ge 2547 -and $c -lt 14610 -and $lineas[$c - 1] -match $patron) {
                $s = SeccionDe $c; if ($hechas["$($s[0])"]) { continue }; $hechas["$($s[0])"] = $true
                [void]$sb.AppendLine("##### SECCIÓN líneas $($s[0])-$($s[1])")
                for ($i = $s[0]; $i -le $s[1]; $i++) { [void]$sb.AppendLine($lineas[$i - 1]) }
                [void]$sb.AppendLine()
            }
        }
    }
    foreach ($n in $propias) {
        $s = SeccionDe $funcs[$n].Extent.StartLineNumber
        $clave = "$($s[0])"
        if ($hechas[$clave]) { continue }; $hechas[$clave] = $true
        # si la sección es enorme y compartida, solo la función
        if (($s[1] - $s[0]) -gt 1200) {
            [void]$sb.AppendLine("##### FUNCIÓN $n — líneas $($funcs[$n].Extent.StartLineNumber)-$($funcs[$n].Extent.EndLineNumber)")
            [void]$sb.AppendLine($funcs[$n].Extent.Text); [void]$sb.AppendLine(); $hechas[$clave] = $false; continue
        }
        [void]$sb.AppendLine("##### SECCIÓN líneas $($s[0])-$($s[1])")
        for ($i = $s[0]; $i -le $s[1]; $i++) { [void]$sb.AppendLine($lineas[$i - 1]) }
        [void]$sb.AppendLine()
    }
    # 4) líneas sueltas con el estilo
    [void]$sb.AppendLine("##### LÍNEAS SUELTAS que mencionan el estilo (±2 de contexto)")
    for ($i = 0; $i -lt $lineas.Count; $i++) {
        if ($lineas[$i] -match "Estilo -(eq|ne|in)[^\r\n]*'$e'" -or $lineas[$i] -match "'$e'\s*(,|\))" -and $lineas[$i] -match 'Estilo') {
            [void]$sb.AppendLine("--- línea $($i + 1)")
            for ($j = [Math]::Max(0, $i - 2); $j -le [Math]::Min($lineas.Count - 1, $i + 2); $j++) { [void]$sb.AppendLine($lineas[$j]) }
        }
    }
    $ruta = Join-Path $Salida "$e.txt"
    [IO.File]::WriteAllText($ruta, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
    $resumen += '{0,-10} {1,6} líneas  propias={2,3} compartidas={3,3}' -f $e, ($sb.ToString() -split "`n").Count, $propias.Count, $compart.Count
}
$resumen
