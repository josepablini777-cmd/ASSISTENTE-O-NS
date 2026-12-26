# Hace la muestra powerpoint.pptx con el PowerPoint de verdad, escondido (no toca nada si el usuario lo tiene abierto).
param([string]$sale, [string]$foto)
$ErrorActionPreference = 'Stop'
if (Get-Process POWERPNT -ErrorAction SilentlyContinue) { 'PowerPoint ya esta abierto: no lo toco'; exit 1 }
$a = New-Object -ComObject PowerPoint.Application
try {
  $p = $a.Presentations.Add(0); $n = 0
  $s = $p.Slides.Add(1, 1); $s.Shapes(1).TextFrame.TextRange.Text = 'Muestra de PowerPoint'; $s.Shapes(2).TextFrame.TextRange.Text = 'Hecha con el de verdad'; $s.SlideShowTransition.EntryEffect = 3844
  $s = $p.Slides.Add(2, 2); $s.Shapes(1).TextFrame.TextRange.Text = 'Una lista'; $t = $s.Shapes(2).TextFrame.TextRange; $t.Text = "Primero`rDentro`rTercero con color"; $t.Paragraphs(2).IndentLevel = 2; $t.Paragraphs(3).Characters(12, 9).Font.Color.RGB = 255; $t.Paragraphs(3).Characters(12, 9).Font.Bold = -1; $s.NotesPage.Shapes.Placeholders(2).TextFrame.TextRange.Text = 'Notas de la dos'
  [void]$s.TimeLine.MainSequence.AddEffect($s.Shapes(2), 10, 0, 1)
  $s = $p.Slides.Add(3, 12); $x = $s.Shapes.AddShape(5, 60, 60, 200, 120); $x.TextFrame.TextRange.Text = 'Redondeada'; $x.Rotation = 15; $x.Shadow.Visible = -1; $y = $s.Shapes.AddShape(92, 320, 60, 150, 150); $y.Fill.TwoColorGradient(1, 1); $z = $s.Shapes.AddLine(520, 80, 800, 200); $z.Line.EndArrowheadStyle = 2; $z.Line.Weight = 4; [void]$s.Shapes.AddPicture($foto, 0, -1, 60, 260, 240, 160); $g1 = $s.Shapes.AddShape(9, 380, 280, 90, 90); $g2 = $s.Shapes.AddShape(1, 480, 300, 120, 60); $g = $s.Shapes.Range(@($g1.Name, $g2.Name)).Group(); $g.Rotation = 20; $w = $s.Shapes.AddTextEffect(3, 'WordArt', 'Impact', 40, 0, 0, 640, 300)
  $s = $p.Slides.Add(4, 11); $s.Shapes(1).TextFrame.TextRange.Text = 'Tabla'; $t = $s.Shapes.AddTable(4, 3, 60, 150, 800, 200).Table; for ($i = 1; $i -le 4; $i++) { for ($j = 1; $j -le 3; $j++) { $t.Cell($i, $j).Shape.TextFrame.TextRange.Text = "f$i c$j" } }; $t.Cell(2, 1).Merge($t.Cell(3, 1))
  $s = $p.Slides.Add(5, 2); $s.Shapes(1).TextFrame.TextRange.Text = 'Mucho texto que hay que encoger'; $s.Shapes(2).TextFrame2.AutoSize = 2; $s.Shapes(2).TextFrame.TextRange.Text = (1..14 | ForEach-Object { "Linea numero $_ con unas cuantas palabras para llenar" }) -join "`r"
  $p.SaveAs($sale, 24); $p.SaveAs(($sale -replace '\.pptx$', '_pdf.pdf'), 32); for ($i = 1; $i -le $p.Slides.Count; $i++) { $p.Slides($i).Export(($sale -replace '\.pptx$', "_ppt$i.png"), 'PNG', 960, 540) }; $p.Close()
} finally { $a.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($a); [GC]::Collect() }
