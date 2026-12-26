# Abre con el PowerPoint de verdad (escondido) lo guardado por c00lgui: cuenta lo que ve y saca una foto de cada diapositiva (_v01.png). Si el usuario lo tiene abierto, no hace nada.
param([string]$docs)
if (Get-Process POWERPNT -ErrorAction SilentlyContinue) { 'PowerPoint ya esta abierto: no lo toco'; exit 1 }
$w = New-Object -ComObject PowerPoint.Application; $w.DisplayAlerts = 1
try { foreach ($d in $docs -split ';') { try {
  $x = $w.Presentations.Open($d, -1, 0, 0); $n = 0; $g = 0; $a = 0; $t = 0
  foreach ($s in $x.Slides) { $n += $s.Shapes.Count; $a += $s.TimeLine.MainSequence.Count; if ($s.SlideShowTransition.EntryEffect -ne 0) { $t++ }; foreach ($f in $s.Shapes) { if ($f.HasChart) { $g++ } }; $s.Export(($d -replace '\.pptx$', ('_v{0:00}.png' -f $s.SlideIndex)), 'PNG', 640, 360) }
  "{0}: diapositivas {1} formas {2} graficos {3} animaciones {4} pasos {5}" -f (Split-Path $d -Leaf), $x.Slides.Count, $n, $g, $a, $t; $x.Close() } catch { "FALLO $d $_ (linea $($_.InvocationInfo.ScriptLineNumber):$($_.InvocationInfo.OffsetInLine))" } } }
finally { $w.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($w); [GC]::Collect() }
