# Compila EXE.exe (C# 9, .NET Framework 4.8: viene con Windows 10/11, no hay que instalar nada para usarlo).
# Uso:  powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1                        -> EXE.exe
#       ... -File compilar.ps1 -Salida pruebas\bin\Prueba.exe -Extra pruebas\PruebaX.cs -Main Exe.Pruebas.PruebaX
#   -Extra: archivos .cs de más (pruebas); -Main: clase con el Main que manda (si hay dos Main); -Consola: exe con consola.
param([string]$Salida = 'EXE.exe', [string[]]$Extra = @(), [string]$Main = '', [switch]$Consola, [string]$Version = '')
$ErrorActionPreference = 'Stop'
$R = $PSScriptRoot
# 1) el compilador: el kit oficial de .NET si está; si no, el Roslyn que trae Unity 2021+
function Buscar-Csc {
    foreach ($d in @("$env:USERPROFILE\.dotnet", "$env:ProgramFiles\dotnet")) {
        $sdk = Get-ChildItem (Join-Path $d 'sdk') -Directory -ErrorAction SilentlyContinue | Sort-Object Name -Descending | Select-Object -First 1
        if ($sdk -and (Test-Path "$($sdk.FullName)\Roslyn\bincore\csc.dll")) { return @("$d\dotnet.exe", "$($sdk.FullName)\Roslyn\bincore\csc.dll") }
    }
    foreach ($u in (Get-ChildItem "$env:ProgramFiles\Unity\Hub\Editor" -Directory -ErrorAction SilentlyContinue | Sort-Object Name -Descending)) {
        $c = "$($u.FullName)\Editor\Data\DotNetSdkRoslyn\csc.dll"; $n = "$($u.FullName)\Editor\Data\NetCoreRuntime\dotnet.exe"
        if ((Test-Path $c) -and (Test-Path $n)) { return @($n, $c) }
    }
    throw 'No encuentro un compilador de C#: instala el .NET SDK (https://dot.net) o Unity 2021+.'
}
$csc = Buscar-Csc
# 2) las referencias de .NET Framework (4.7.1 o más nueva)
$ref = Get-ChildItem "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework" -Directory -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '^v4\.(7|8)' } | Sort-Object Name -Descending | Select-Object -First 1
$refDir = $(if ($ref) { $ref.FullName } else { "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319" })
$wpf = $(if ($ref) { $refDir } else { "$refDir\WPF" })
$dlls = @('mscorlib', 'System', 'System.Core', 'System.Drawing', 'System.Windows.Forms', 'System.Web.Extensions', 'System.Xml', 'System.Xml.Linq', 'System.Net.Http', 'Microsoft.CSharp') | ForEach-Object { "$refDir\$_.dll" }
$dlls += @('PresentationCore', 'PresentationFramework', 'WindowsBase', 'WindowsFormsIntegration', 'System.Xaml') | ForEach-Object { "$wpf\$_.dll" }
$dlls += @('System.IO.Compression', 'System.IO.Compression.FileSystem', 'System.Speech') | ForEach-Object { "$refDir\$_.dll" }
# el navegador mini de YouTube (WebView2 de Microsoft): sus DLL van junto a EXE.exe y solo se cargan al abrirlo
$dlls += @('Microsoft.Web.WebView2.Core', 'Microsoft.Web.WebView2.WinForms') | ForEach-Object { "$R\$_.dll" }
# leer texto de la pantalla (OCR de Windows 10/11): viene con Windows, solo hace falta para compilar
$dlls += @('Foundation', 'Globalization', 'Graphics', 'Media', 'Storage') | ForEach-Object { "$env:SystemRoot\System32\WinMetadata\Windows.$_.winmd" }
$fac = $(if (Test-Path "$refDir\Facades") { "$refDir\Facades" } else { $refDir }); $dlls += @('System.Runtime', 'System.Runtime.InteropServices.WindowsRuntime') | ForEach-Object { "$fac\$_.dll" }
$dlls += "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.WindowsRuntime.dll"
$fuentes = @(Get-ChildItem "$R\src" -Recurse -Filter *.cs | ForEach-Object { $_.FullName }) + @($Extra | ForEach-Object { $_ -split "," } | ForEach-Object { (Resolve-Path $_).Path })
if ($Version) { $vf = Join-Path $env:TEMP "exe_version_$PID.cs"; [IO.File]::WriteAllText($vf, "namespace Exe { public static class EstaVersion { public const string Num = `"$Version`"; } }"); $fuentes = @($fuentes | Where-Object { $_ -notlike "*\Nucleo\Version.cs" }) + $vf }   # solo pruebas: como si fuera otra versión
$out = $(if ([IO.Path]::IsPathRooted($Salida)) { $Salida } else { Join-Path $R $Salida })
[void](New-Item -ItemType Directory -Force (Split-Path $out))
$args2 = @('-nologo', '-nostdlib+', "-target:$(if ($Consola) { 'exe' } else { 'winexe' })", '-langversion:9', '-optimize+', '-debug:portable', '-utf8output', '-nowarn:1701,1702,8632',
    "-out:$out") + @($dlls | ForEach-Object { "-r:$_" })
$args2 += "-pathmap:$R=."  # sin rutas de este PC dentro del .exe
if ($Main) { $args2 += "-main:$Main" }
if (Test-Path "$R\icono.ico") { $args2 += "-win32icon:$R\icono.ico" }
if (Test-Path "$R\app.manifest") { $args2 += "-win32manifest:$R\app.manifest" }   # Windows 8+ (para el fondo animado)
$rsp = Join-Path $env:TEMP "exe_csc_$PID.rsp"
[IO.File]::WriteAllLines($rsp, @($args2 + $fuentes | ForEach-Object { '"' + $_ + '"' }))
$sw = [Diagnostics.Stopwatch]::StartNew()
& $csc[0] $csc[1] -noconfig "@$rsp"
$cod = $LASTEXITCODE; Remove-Item $rsp -ErrorAction SilentlyContinue; if ($Version) { Remove-Item $vf -ErrorAction SilentlyContinue }
if ($cod -ne 0) { Write-Host "FALLO al compilar ($cod)"; exit $cod }
# las DLL de WebView2 tienen que estar junto al .exe (las pruebas van en otra carpeta)
$dest = Split-Path $out
if ((Resolve-Path $dest).Path -ne (Resolve-Path $R).Path) { foreach ($d in 'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll') { Copy-Item "$R\$d" $dest -Force } }
"compilado: $out  ($([Math]::Round((Get-Item $out).Length / 1KB)) KB, $([Math]::Round($sw.Elapsed.TotalSeconds, 1)) s, $($fuentes.Count) archivos)"
