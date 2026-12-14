# Mide c00lgui (PowerShell) y EXE (C#) igual: 3 arranques en reposo + 1 vuelta completa (skins + herramientas) de cada uno.
$ErrorActionPreference = 'Stop'
$Sal = Join-Path $env:TEMP 'exe_pruebas\medir'
[void](New-Item -ItemType Directory -Force $Sal)
Remove-Item (Join-Path $Sal '*.txt') -ErrorAction SilentlyContinue
$R = 'C:\Users\josea\repos\ASSISTENTE-O-NS'
$E = 'C:\Users\josea\repos\EXE'
$cola = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'cola.ps1'))
$fuente = [IO.File]::ReadAllText((Join-Path $R 'c00lgui.ps1'))
$k = $fuente.LastIndexOf('[void]$form.ShowDialog()')
$prueba = Join-Path $R '_medir.ps1'
$guard = @{}
foreach ($d in @($R, $E)) { foreach ($a in @('skin.txt', 'ajustes.txt', 'botones.txt')) { $p = Join-Path $d $a; if (Test-Path $p) { $guard[$p] = [IO.File]::ReadAllBytes($p) } } }
try {
    foreach ($d in @($R, $E)) { [IO.File]::WriteAllText((Join-Path $d 'skin.txt'), 'c00lgui', (New-Object System.Text.UTF8Encoding($true))) }
    foreach ($ronda in 1..4) {
        $todo = if ($ronda -eq 4) { '1' } else { '0' }
        # --- c00lgui ---
        Add-Content (Join-Path $Sal 'ps.txt') "--- ronda $ronda" -Encoding UTF8
        [IO.File]::WriteAllText($prueba, ($fuente.Substring(0, $k) + $cola.Replace('__SAL__', $Sal).Replace('__TODO__', $todo)).Replace("`r`n", "`n").Replace("`n", "`r`n"), (New-Object System.Text.UTF8Encoding($true)))
        $p = Start-Process powershell -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$prueba`"" -PassThru -WindowStyle Hidden
        if (-not $p.WaitForExit(300000)) { Stop-Process -Id $p.Id -Force; Add-Content (Join-Path $Sal 'ps.txt') 'PARADO' }
        # --- EXE ---
        Add-Content (Join-Path $Sal 'exe.txt') "--- ronda $ronda"
        $argu = if ($todo -eq '1') { 'todo' } else { 'nada' }
        $p = Start-Process (Join-Path $E 'pruebas\bin\PruebaMedir.exe') -ArgumentList $argu -PassThru
        if (-not $p.WaitForExit(300000)) { Stop-Process -Id $p.Id -Force; Add-Content (Join-Path $Sal 'exe.txt') 'PARADO' }
    }
} finally {
    Remove-Item $prueba -ErrorAction SilentlyContinue
    foreach ($p in $guard.Keys) { [IO.File]::WriteAllBytes($p, $guard[$p]) }
}
'== c00lgui (PowerShell) =='; Get-Content (Join-Path $Sal 'ps.txt')
'== EXE (C#) =='; Get-Content (Join-Path $Sal 'exe.txt')
