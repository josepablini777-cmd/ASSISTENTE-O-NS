# Lo que calculó c00lgui (guardado en el .xlsx) contra lo que calcula el Excel de verdad, celda a celda. Excel va escondido; si el usuario lo tiene abierto, no hace nada.
param([string]$doc)
$ErrorActionPreference = 'Stop'
if (Get-Process EXCEL -ErrorAction SilentlyContinue) { 'Excel ya esta abierto: no lo toco'; exit 1 }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [IO.Compression.ZipFile]::OpenRead($doc)
function Read-Parte($n) { $q = $z.GetEntry($n); if (!$q) { return $null }; $r = New-Object IO.StreamReader($q.Open()); $t = $r.ReadToEnd(); $r.Close(); [xml]$t }
$x = Read-Parte 'xl/worksheets/sheet1.xml'; $z.Dispose()
$er = @{ -2146826281 = '#DIV/0!'; -2146826246 = '#N/A'; -2146826259 = '#NAME?'; -2146826288 = '#NULL!'; -2146826252 = '#NUM!'; -2146826265 = '#REF!'; -2146826273 = '#VALUE!' }
$e = New-Object -ComObject Excel.Application; $e.Visible = $false; $e.DisplayAlerts = $false
try {
  $b = $e.Workbooks.Open($doc, 0, $true); $e.CalculateFull(); $h = $b.Worksheets.Item(1); $n = 0; $mal = 0
  foreach ($c in $x.GetElementsByTagName('c')) { if (!$c.f) { continue }; $n++; $q = $h.Range($c.r); $v = $q.Value2; $m = [string]$c.v
    if ($v -is [int] -and $er.ContainsKey($v)) { $v = $er[$v] } elseif ($v -is [bool]) { $v = [string][int]$v }
    $ok = if ($v -is [double]) { $w = 0.0; [double]::TryParse($m, 'Float', [Globalization.CultureInfo]::InvariantCulture, [ref]$w) -and [Math]::Abs($w - $v) -le 1e-9 * [Math]::Max(1, [Math]::Abs($v)) } else { [string]$v -ceq $m }
    if (!$ok) { $mal++; "{0} {1}: Excel {2} / c00lgui {3}" -f $c.r, $q.Formula, $v, $m } }
  "$n formulas, $mal distintas"; $b.Close($false)
} finally { $e.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($e) }
