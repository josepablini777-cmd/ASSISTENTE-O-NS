
# ---- MEDICIÓN (añadido por la prueba) ----
$S = '__SAL__'
function Mostrar-Aviso { Arranque }
$script:aj.Guia = $true; $script:aj.Sonido = $false; $script:aj.Intros = $false
function MemMb { $pr = Get-Process -Id $PID; return ('{0};{1}' -f [Math]::Round($pr.WorkingSet64 / 1MB), [Math]::Round($pr.PrivateMemorySize64 / 1MB)) }
function P($t) { Add-Content (Join-Path $S 'ps.txt') $t -Encoding UTF8 }
$script:mLista = @($Skins.Keys); $script:mi = -1; $script:mfase = 0; $script:mesp = 0
$mt = New-Object System.Windows.Forms.Timer; $mt.Interval = 200
$mt.Add_Tick({
    try {
        $form.Location = New-Object System.Drawing.Point(-5000, 100)
        foreach ($v in @($script:vDsc, $script:vMus, $script:vTal, $script:vEdi)) { if ($v -and -not $v.IsDisposed) { $v.Location = New-Object System.Drawing.Point(-5000, 600) } }
        $ahora = [Environment]::TickCount
        if ($ahora -lt $script:mesp -or $script:transicion -or $script:glitching) { return }
        if ($script:mfase -eq 0) { $script:mfase = 1; $script:mesp = $ahora + 15000; return }
        if ($script:mfase -eq 1) { P ('reposo=' + (MemMb)); if ('__TODO__' -ne '1') { $script:mfase = 9; return }; $script:mfase = 2; return }
        if ($script:mfase -eq 2) {
            $script:mi++
            if ($script:mi -ge $script:mLista.Count) { P ('skins=' + (MemMb)); $script:mfase = 3; return }
            $n = $script:mLista[$script:mi]; $prev = $script:skinNombre; $script:skinNombre = $n; Construir-UI; Efecto-Entrada $prev
            $script:mesp = $ahora + 1200; return
        }
        if ($script:mfase -eq 3) { foreach ($a in @('descargador', 'musica', 'taller', 'editor')) { Lanzar @{ Nombre = $a; Abrir = "c00lgui:$a" } }; $script:mfase = 4; $script:mesp = $ahora + 4000; return }
        if ($script:mfase -eq 4) { P ('herramientas=' + (MemMb)); $script:mfase = 9; return }
        if ($script:mfase -eq 9) { $mt.Stop(); $form.Close() }
    } catch { P "ERROR: $_"; $script:mfase = 9 }
})
$form.Add_Shown({ $ms = ([DateTime]::Now - (Get-Process -Id $PID).StartTime).TotalMilliseconds; P ('ventana_ms=' + [Math]::Round($ms)); $mt.Start() })
$form.StartPosition = 'Manual'; $form.Location = New-Object System.Drawing.Point(-5000, 100)
[void]$form.ShowDialog()
