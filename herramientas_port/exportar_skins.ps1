# Saca los datos de las skins ($Skins, $GruposSkins y las tablas de datos de alrededor) de c00lgui.ps1 a datos\skins.json.
# Uso: powershell -NoProfile -ExecutionPolicy Bypass -File herramientas_port\exportar_skins.ps1 [ruta de c00lgui.ps1]
# Colores -> "#AARRGGBB". Si alguna skin tuviera código dentro (scriptblock) sale como {"$script": "..."} y hay que portarlo a mano.
param([string]$Origen = 'C:\Users\josea\repos\ASSISTENTE-O-NS\c00lgui.ps1')
$ErrorActionPreference = 'Stop'
$Destino = Join-Path (Split-Path $PSScriptRoot) 'datos\skins.json'
$lineas = [IO.File]::ReadAllLines($Origen)
$ini = [Array]::FindIndex($lineas, [Predicate[string]] { param($l) $l.StartsWith('# ================= SKINS =================') })
$fin = [Array]::FindIndex($lineas, [Predicate[string]] { param($l) $l.StartsWith('# ================= SKINS ARCHIVADAS') })
Add-Type -AssemblyName System.Drawing
$Raiz = Split-Path $Origen
. ([scriptblock]::Create(($lineas[$ini..($fin - 1)] -join "`n")))
$script:scripts = 0
$sb = New-Object System.Text.StringBuilder
function Esc($t) { $t = [string]$t; return '"' + $t.Replace('\', '\\').Replace('"', '\"').Replace("`r", '\r').Replace("`n", '\n').Replace("`t", '\t') + '"' }
function J($v, $ind) {
    $sig = $ind + '  '
    if ($null -eq $v) { [void]$sb.Append('null'); return }
    if ($v -is [bool]) { [void]$sb.Append($(if ($v) { 'true' } else { 'false' })); return }
    if ($v -is [System.Drawing.Color]) { [void]$sb.Append((Esc ('#{0:X2}{1:X2}{2:X2}{3:X2}' -f $v.A, $v.R, $v.G, $v.B))); return }
    if ($v -is [string] -or $v -is [char]) { [void]$sb.Append((Esc $v)); return }
    if ($v -is [int] -or $v -is [long] -or $v -is [double] -or $v -is [single] -or $v -is [decimal]) { [void]$sb.Append(([double]$v).ToString('R', [Globalization.CultureInfo]::InvariantCulture)); return }
    if ($v -is [scriptblock]) { $script:scripts++; [void]$sb.Append('{"$script": ' + (Esc $v.ToString()) + '}'); return }
    if ($v -is [System.Collections.IDictionary]) {
        [void]$sb.Append("{`n"); $n = 0
        foreach ($k in $v.Keys) { if ($n++) { [void]$sb.Append(",`n") }; [void]$sb.Append($sig + (Esc $k) + ': '); J $v[$k] $sig }
        [void]$sb.Append("`n$ind}"); return
    }
    if ($v -is [array] -or $v -is [System.Collections.IList]) {
        [void]$sb.Append('['); $n = 0
        foreach ($x in $v) { if ($n++) { [void]$sb.Append(', ') }; J $x $sig }
        [void]$sb.Append(']'); return
    }
    throw "tipo no previsto: $($v.GetType().FullName)"
}
$datos = [ordered]@{}
foreach ($n in @('EnfosiTipos', 'EnfosiNombre', 'EnfosiVel', 'EnfosiVida', 'EnfosiDanio', 'EnfosiTexto', 'EnfosiFallo', 'EnfosiJefes', 'EnfosiPoses', 'SxSerif', 'SkinsPorPagina')) {
    $var = Get-Variable -Name $n -ErrorAction SilentlyContinue; if ($var) { $datos[$n] = $var.Value }
}
$todo = [ordered]@{ _origen = "exportado de c00lgui.ps1 (líneas $($ini + 1)-$fin) el $(Get-Date -Format 'yyyy-MM-dd HH:mm')"; Skins = $Skins; Grupos = $GruposSkins; Datos = $datos }
J $todo ''
[void](New-Item -ItemType Directory -Force (Split-Path $Destino))
[IO.File]::WriteAllText($Destino, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
"skins: $($Skins.Count)  grupos: $($GruposSkins.Count)  datos: $($datos.Keys -join ', ')  scripts dentro: $($script:scripts)"
"-> $Destino  ($([Math]::Round((Get-Item $Destino).Length / 1KB)) KB)"
