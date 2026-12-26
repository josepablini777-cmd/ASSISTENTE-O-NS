# Abre con el Word y el Excel de verdad (escondidos) los archivos guardados por c00lgui y dice qué ven. No toca los del usuario: si ya hay uno abierto, no hace nada con ese programa.
param([string[]]$docs, [string]$que = 'word')
$ErrorActionPreference = 'Stop'
$docs = $docs -split ';'
if ($que -eq 'word') {
  if (Get-Process WINWORD -ErrorAction SilentlyContinue) { 'Word ya esta abierto: no lo toco'; exit 1 }
  $w = New-Object -ComObject Word.Application; $w.Visible = $false; $w.DisplayAlerts = 0
  try { foreach ($d in $docs) { try { $x = $w.Documents.Open($d, $false, $true, $false); "{0}: parrafos {1} tablas {2} imagenes {3} notas {4} enlaces {5} listas {6} paginas {7}" -f (Split-Path $d -Leaf), $x.Paragraphs.Count, $x.Tables.Count, $x.InlineShapes.Count, $x.Footnotes.Count, $x.Hyperlinks.Count, $x.ListParagraphs.Count, $x.ComputeStatistics(2); $x.ExportAsFixedFormat(($d -replace '\.docx$', '_word.pdf'), 17); $x.Close([ref]0) } catch { "FALLO $d $_" } } } finally { $w.Quit([ref]0); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($w) }
} else {
  if (Get-Process EXCEL -ErrorAction SilentlyContinue) { 'Excel ya esta abierto: no lo toco'; exit 1 }
  $e = New-Object -ComObject Excel.Application; $e.Visible = $false; $e.DisplayAlerts = $false
  try { foreach ($d in $docs) { try { $b = $e.Workbooks.Open($d, 0, $true); $e.CalculateFull(); foreach ($h in $b.Worksheets) { "{0} [{1}] usado {2} graficos {3}" -f (Split-Path $d -Leaf), $h.Name, $h.UsedRange.Address($false, $false), $h.ChartObjects().Count; if ($h.UsedRange.Count -lt 400) { foreach ($c in $h.UsedRange.Cells) { if ($c.HasFormula) { "  {0} {1} = {2}" -f $c.Address($false, $false), $c.Formula, $c.Text } } } }; $b.Close($false) } catch { "FALLO $d $_" } } } finally { $e.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($e) }
}
