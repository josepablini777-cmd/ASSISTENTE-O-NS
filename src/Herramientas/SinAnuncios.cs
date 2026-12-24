// =====================================================================
//  DNS SIN ANUNCIOS ("c00lgui dns", FUTURO.md #8): cambia el DNS de Windows a uno que bloquea anuncios
//  (AdGuard), también familiar, solo protección (Cloudflare 1.1.1.2) o rápido (1.1.1.1), o el que escribas.
//   - Necesita administrador: se lanza un PowerShell con "¿Permitir cambios?" de Windows (exe_dns.ps1).
//   - ANTES de cambiar nada guarda cómo estaba cada adaptador (dns_copia.txt, junto al programa: automático
//     o sus direcciones fijas). "COMO ESTABA" lo deja igual que antes y borra la copia.
//   - Después comprueba (en el mismo PowerShell) que internet sigue yendo; si no, lo deja como estaba él solo.
//   - Afecta a todo el PC. NO quita los anuncios de YouTube. Si el navegador tiene su "DNS seguro", se lo salta.
//  Pruebas: EXE_DNS_SIMULAR = el script corre sin administrador y con -WhatIf (no cambia nada).
// =====================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class SinAnuncios
    {
        public const int NW = 560, NH = 560;
        public class Opcion { public string Id, Boton, Nombre, Texto; public string[] V4, V6; }
        // direcciones oficiales (comprobadas el 17/12/2026 en adguard-dns.io, cloudflare y quad9)
        public static readonly Opcion[] Opciones =
        {
            new Opcion { Id = "adguard", Boton = "SIN ANUNCIOS", Nombre = "AdGuard", Texto = "Quita anuncios y rastreadores en todo el PC.",
                V4 = new[] { "94.140.14.14", "94.140.15.15" }, V6 = new[] { "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" } },
            new Opcion { Id = "familiar", Boton = "+ FAMILIAR", Nombre = "AdGuard familiar", Texto = "Lo mismo y además bloquea webs para adultos.",
                V4 = new[] { "94.140.14.15", "94.140.15.16" }, V6 = new[] { "2a10:50c0::bad1:ff", "2a10:50c0::bad2:ff" } },
            new Opcion { Id = "proteccion", Boton = "SOLO PROTECCIÓN", Nombre = "Cloudflare (protección)", Texto = "Bloquea webs con virus y estafas, no anuncios.",
                V4 = new[] { "1.1.1.2", "1.0.0.2" }, V6 = new[] { "2606:4700:4700::1112", "2606:4700:4700::1002" } },
            new Opcion { Id = "quad9", Boton = "PROTECCIÓN (QUAD9)", Nombre = "Quad9", Texto = "Igual, de una fundación sin ánimo de lucro.",
                V4 = new[] { "9.9.9.9", "149.112.112.112" }, V6 = new[] { "2620:fe::fe", "2620:fe::9" } },
            new Opcion { Id = "rapido", Boton = "RÁPIDO", Nombre = "Cloudflare", Texto = "Sin filtro: solo suele ir más rápido.",
                V4 = new[] { "1.1.1.1", "1.0.0.1" }, V6 = new[] { "2606:4700:4700::1111", "2606:4700:4700::1001" } },
        };

        public static Form Ventana;
        static readonly List<Button> botones = new List<Button>();
        static Button bComo, bPers;
        static TextBox tPers;
        static Point? arrastre;
        static bool saliendo;
        public static bool Trabajando { get; private set; }
        public static string Resultado = "";        // lo último que ha pasado (para la línea de abajo)
        public static bool ResultadoMal;
        static string Copia => App.Ruta("dns_copia.txt");
        public static bool HayCopia => File.Exists(Copia);
        static bool Simular => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_DNS_SIMULAR"));

        public static void Mostrar()
        {
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Refrescar(); return; }
            saliendo = false;
            Tema.Recolorear();
            var f = new Form
            {
                Text = "c00lgui dns", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(NW, NH)
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", NW - 40, 10, 28, 28, () => Ventana.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            botones.Clear();
            int y = 104;
            bComo = HBoton.Nuevo("COMO ESTABA", 16, y, 190, 34, () => Volver()); y += 42;
            foreach (var o in Opciones) { var oo = o; botones.Add(HBoton.Nuevo(o.Boton, 16, y, 190, 34, () => Poner(oo.V4, oo.V6, oo.Nombre))); y += 42; }
            bPers = HBoton.Nuevo("EL MÍO", 16, y, 190, 34, PonerPropio);
            var mc = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(216, y + 3), Size = new Size(328, 28) };
            var dc = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(326, 26) };
            tPers = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(7, 5), Size = new Size(312, 18) };
            dc.Controls.Add(tPers); mc.Controls.Add(dc);
            var todos = new List<Control> { cerrar, bComo, bPers, mc };
            todos.AddRange(botones);
            f.Controls.AddRange(todos.ToArray());
            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("sinanuncios ventana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { Ventana.Left += e.X - arrastre.Value.X; Ventana.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Ventana.Hide(); };
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Ventana.Hide(); } };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
            G.Escalar(f);
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else { var wa = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2); }
            Ventana = f;
            Herramientas.Registrar(f);
            Resultado = ""; ResultadoMal = false;
            Refrescar();
            f.Show();
        }

        public static void CerrarTodo()
        {
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("sinanuncios", ex); } }

        // ---------- qué DNS hay ahora ----------
        /// los DNS de los adaptadores conectados a internet (sin administrador)
        public static List<string> Actuales()
        {
            var l = new List<string>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var ip = ni.GetIPProperties();
                    if (!ip.GatewayAddresses.Any(g => !g.Address.Equals(IPAddress.Any) && !g.Address.Equals(IPAddress.IPv6Any))) continue;
                    foreach (var d in ip.DnsAddresses)
                    {
                        if (d.IsIPv6SiteLocal) continue;   // fec0:0:0:ffff::1 (de relleno de Windows)
                        var s = d.ToString().Split('%')[0];
                        if (!l.Contains(s)) l.Add(s);
                    }
                }
            }
            catch (Exception ex) { App.Log("sinanuncios actuales", ex); }
            return l;
        }
        /// "AdGuard" si los DNS de ahora son de una opción; si no, null
        public static Opcion OpcionActual()
        {
            var a = Actuales();
            if (a.Count == 0) return null;
            return Opciones.FirstOrDefault(o => a.All(x => o.V4.Contains(x) || o.V6.Any(v => IgualV6(v, x))));
        }
        static bool IgualV6(string a, string b) => IPAddress.TryParse(a, out var x) && IPAddress.TryParse(b, out var y) && x.Equals(y);

        // ---------- cambiar ----------
        static void PonerPropio()
        {
            var partes = (tPers.Text ?? "").Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
            var v4 = new List<string>(); var v6 = new List<string>();
            foreach (var p in partes)
            {
                if (!IPAddress.TryParse(p, out var ip)) { Resultado = $"«{p}» no es una dirección (ejemplo: 94.140.14.14, 94.140.15.15)."; ResultadoMal = true; Refrescar(); return; }
                (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? v6 : v4).Add(ip.ToString());
            }
            if (v4.Count == 0 && v6.Count == 0) { Resultado = "Escribe las direcciones de tu DNS en la caja (separadas por comas)."; ResultadoMal = true; Refrescar(); return; }
            Poner(v4.ToArray(), v6.ToArray(), "el tuyo (" + string.Join(", ", v4.Concat(v6)) + ")");
        }

        public static void Poner(string[] v4, string[] v6, string nombre) => Lanzar("poner", v4, v6, nombre);
        public static void Volver() => Lanzar("volver", new string[0], new string[0], "como estaba");

        static void Lanzar(string modo, string[] v4, string[] v6, string nombre)
        {
            if (Trabajando) return;
            Trabajando = true; ResultadoMal = false;
            Resultado = Simular ? "Simulando (prueba)..." : "Esperando el permiso de Windows (¿Permitir cambios? → Sí)...";
            Refrescar();
            var ui = (Control)Ventana ?? App.Panel;
            Task.Run(() =>
            {
                string r; bool mal;
                try { (r, mal) = Ejecutar(modo, v4, v6, nombre); }
                catch (Exception ex) { App.Log("sinanuncios", ex); r = "Algo ha fallado: " + ex.Message; mal = true; }
                Trabajando = false; Resultado = r; ResultadoMal = mal;
                try
                {
                    if (ui != null && !ui.IsDisposed && ui.IsHandleCreated) ui.BeginInvoke(new Action(() => Seguro(() =>
                    {
                        Refrescar();
                        if (!mal && App.Panel != null && !App.Panel.Escondido && !App.Panel.Ocupado) App.Panel.Decir(r);
                    })));
                }
                catch { }
            });
        }

        public static string UltimoScript, UltimoLog = "";   // para las pruebas
        static (string, bool) Ejecutar(string modo, string[] v4, string[] v6, string nombre)
        {
            var dir = Path.Combine(Path.GetTempPath(), "exe_dns"); Directory.CreateDirectory(dir);
            var ps1 = Path.Combine(dir, "exe_dns.ps1"); var log = Path.Combine(dir, "resultado.txt");
            File.WriteAllText(ps1, Script, new UTF8Encoding(true));
            if (File.Exists(log)) File.Delete(log);
            UltimoScript = ps1;
            var args = Util.Args(new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-File", ps1,
                "-Modo", modo, "-V4", string.Join(",", v4), "-V6", string.Join(",", v6), "-Copia", Copia, "-Log", log });
            if (Simular) args += " -Simular";
            var psi = new ProcessStartInfo("powershell.exe", args) { WindowStyle = ProcessWindowStyle.Hidden };
            if (Simular) { psi.UseShellExecute = false; psi.CreateNoWindow = true; }
            else { psi.UseShellExecute = true; psi.Verb = "runas"; }   // "¿Permitir cambios?" de Windows
            try
            {
                using (var p = Process.Start(psi))
                    if (!p.WaitForExit(90000)) { try { p.Kill(); } catch { } return ("Windows ha tardado demasiado. No sé si ha cambiado: mira arriba qué DNS tienes ahora.", true); }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { return ("Cancelado: no has dado permiso, no se ha cambiado nada.", true); }
            var res = File.Exists(log) ? File.ReadAllText(log, Encoding.UTF8).Trim() : ""; UltimoLog = res;
            if (res.StartsWith("OK"))
            {
                if (modo == "volver") return ("DNS como estaba antes. Todo igual que al principio.", false);
                bool bloquea = res.Contains("bloquea=si");
                string extra = Opciones.Any(o => o.Nombre == nombre && (o.Id == "adguard" || o.Id == "familiar"))
                    ? (bloquea ? " Comprobado: los anuncios ya no cargan." : " (No he podido comprobar el bloqueo; puede tardar unos minutos.)") : "";
                return ($"DNS cambiado a {nombre}. Internet sigue yendo.{extra}", false);
            }
            if (res.StartsWith("VUELTO")) return ("Con ese DNS internet no iba, así que lo he dejado como estaba.", true);
            if (res.StartsWith("ERROR")) return ("No se ha podido: " + res.Substring(5).Trim(), true);
            return ("No sé qué ha pasado (Windows no ha contestado).", true);
        }

        // el PowerShell que corre como administrador. Copia -> cambio -> comprobación -> (si no va) vuelta atrás
        const string Script = @"param([string]$Modo, [string]$V4 = '', [string]$V6 = '', [string]$Copia, [string]$Log, [switch]$Simular)
$ErrorActionPreference = 'Stop'
function Escribir([string]$t) { [IO.File]::WriteAllText($Log, $t, [Text.Encoding]::UTF8) }
function Adaptadores {
    # los que salen a internet (con puerta de enlace) y están conectados
    @(Get-NetIPConfiguration | Where-Object { ($_.IPv4DefaultGateway -or $_.IPv6DefaultGateway) -and $_.NetAdapter.Status -eq 'Up' })
}
function Fijos([string]$guid, [string]$pila) {
    $k = ""HKLM:\SYSTEM\CurrentControlSet\Services\$pila\Parameters\Interfaces\$guid""
    try { $v = (Get-ItemProperty -Path $k -Name NameServer -ErrorAction Stop).NameServer } catch { $v = '' }
    if ($v) { ($v -split '[ ,]+' | Where-Object { $_ }) -join ',' } else { '' }
}
function Volver {
    if (Test-Path $Copia) {
        foreach ($l in Get-Content $Copia) {
            $p = $l -split '\|'
            if ($p.Count -lt 4) { continue }
            $i = [int]$p[0]
            $dirs = @(($p[2] -split ',') + ($p[3] -split ',') | Where-Object { $_ })
            if ($dirs.Count -eq 0) { Set-DnsClientServerAddress -InterfaceIndex $i -ResetServerAddresses -WhatIf:$Simular -ErrorAction SilentlyContinue }
            else { Set-DnsClientServerAddress -InterfaceIndex $i -ResetServerAddresses -WhatIf:$Simular -ErrorAction SilentlyContinue; Set-DnsClientServerAddress -InterfaceIndex $i -ServerAddresses $dirs -WhatIf:$Simular -ErrorAction SilentlyContinue }
        }
        if (-not $Simular) { Remove-Item $Copia -Force }
    } else {
        foreach ($a in Adaptadores) { Set-DnsClientServerAddress -InterfaceIndex $a.InterfaceIndex -ResetServerAddresses -WhatIf:$Simular }
    }
    Clear-DnsClientCache -WhatIf:$Simular
}
function Contesta([string]$s) { try { [void](Resolve-DnsName 'www.microsoft.com' -Server $s -Type A -DnsOnly -QuickTimeout -ErrorAction Stop); return $true } catch { return $false } }
function Funciona([string]$n) {
    try { $r = Resolve-DnsName $n -DnsOnly -QuickTimeout -ErrorAction Stop; return [bool]($r | Where-Object { $_.IPAddress }) } catch { return $false }
}
try {
    if ($Modo -eq 'volver') { Volver; Escribir 'OK'; exit 0 }
    # los de IPv6, solo si contestan: en un PC sin IPv6, Windows los prueba antes y espera 11 segundos con cada web nueva (24/12/2026)
    $seis = @($V6 -split ',' | Where-Object { $_ }); if ($seis.Count -gt 0 -and -not ($seis | Where-Object { Contesta $_ } | Select-Object -First 1)) { $seis = @() }
    $dirs = @(@($V4 -split ',') + $seis | Where-Object { $_ })
    if ($dirs.Count -eq 0) { Escribir 'ERROR ese DNS no contesta desde tu PC'; exit 1 }
    $ads = Adaptadores
    if ($ads.Count -eq 0) { Escribir 'ERROR no hay ninguna conexión a internet'; exit 1 }
    # la copia de cómo estaba: solo la primera vez (así 'como estaba' es siempre lo de antes de c00lgui)
    if (-not (Test-Path $Copia)) {
        $l = foreach ($a in $ads) { '{0}|{1}|{2}|{3}' -f $a.InterfaceIndex, $a.InterfaceAlias, (Fijos $a.NetAdapter.InterfaceGuid 'Tcpip'), (Fijos $a.NetAdapter.InterfaceGuid 'Tcpip6') }
        [IO.File]::WriteAllLines($Copia, [string[]]$l, (New-Object Text.UTF8Encoding $true))
    }
    # primero se quitan los de antes: al poner solo IPv4, los de IPv6 se quedarían
    foreach ($a in $ads) { Set-DnsClientServerAddress -InterfaceIndex $a.InterfaceIndex -ResetServerAddresses -WhatIf:$Simular; Set-DnsClientServerAddress -InterfaceIndex $a.InterfaceIndex -ServerAddresses $dirs -WhatIf:$Simular }
    Clear-DnsClientCache -WhatIf:$Simular
    if ($Simular) { Escribir ""OK simulado adaptadores=$($ads.Count) dns=$($dirs -join ',')""; exit 0 }
    Start-Sleep -Milliseconds 800
    $va = (Funciona 'www.google.com') -or (Funciona 'www.wikipedia.org') -or (Funciona 'www.microsoft.com')
    if (-not $va) { Volver; Escribir 'VUELTO'; exit 1 }
    $bloquea = $false
    try { $r = Resolve-DnsName 'doubleclick.net' -DnsOnly -QuickTimeout -Type A -ErrorAction Stop; $bloquea = [bool]($r | Where-Object { $_.IPAddress -eq '0.0.0.0' }) } catch { $bloquea = $true }
    Escribir (""OK bloquea="" + $(if ($bloquea) { 'si' } else { 'no' }))
    exit 0
} catch {
    Escribir ('ERROR ' + $_.Exception.Message)
    exit 1
}
";

        // ---------- dibujo ----------
        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, NW, NH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, NW - 2, NH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, NW - 12, 46); g.DrawLine(pen, 12, 396, NW - 12, 396); }
            var nombre = "Anti-anuncios PC";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, NW - 210);
            var act = Actuales(); var op = OpcionActual();
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fe = G.FntP("Consolas", 9, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8))
            using (var fpp = G.FntP("Arial", 7.5))
            using (var gris = new SolidBrush(Color.FromArgb(140, 140, 140))) using (var claro = new SolidBrush(Color.FromArgb(220, 220, 220)))
            using (var verde = new SolidBrush(Color.FromArgb(70, 220, 110))) using (var rojo = new SolidBrush(Color.FromArgb(255, 90, 90)))
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                // ahora
                g.DrawString("AHORA", fe, br, 14, 58);
                string ahora = act.Count == 0 ? "sin conexión a internet" : op != null ? op.Nombre + "  (" + string.Join(", ", act.Take(2)) + ")" :
                    (HayCopia ? "el tuyo: " : "el de tu compañía / router: ") + string.Join(", ", act.Take(3));
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(ahora, fe, op != null ? verde : claro, new RectangleF(84, 58, NW - 100, 18), sf);
                g.DrawString(HayCopia ? "c00lgui lo ha cambiado. COMO ESTABA lo deja igual que antes." : "Sin cambiar (como venía).", fpp, gris, 84, 78);
                // la explicación de cada botón
                int y = 104;
                g.DrawString(HayCopia ? "Vuelve a lo que tenías antes de c00lgui." : "Lo que tienes ahora (no hay nada que deshacer).", fp, gris, 216, y + 10); y += 42;
                foreach (var o in Opciones) { g.DrawString(o.Nombre, fs, op == o ? verde : claro, 216, y + 3); g.DrawString(o.Texto, fp, gris, 216, y + 18); y += 42; }
                // abajo: resultado y avisos
                if (Resultado != "")
                    using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                        g.DrawString(Resultado, fe, Trabajando ? claro : ResultadoMal ? rojo : verde, new RectangleF(16, 404, NW - 32, 36), sf);
                int yy = 446;
                foreach (var t in new[]
                {
                    "· Cambia el DNS de todo el PC. Windows pedirá permiso (¿Permitir cambios? → Sí).",
                    "· Antes de cambiar, c00lgui guarda cómo estaba; si internet deja de ir, lo deja como estaba él solo.",
                    "· No quita los anuncios de YouTube: para eso, el botón «Browser integrado».",
                    "· Si el navegador tiene «DNS seguro» o usas una VPN, el navegador se lo salta.",
                    "· Alguna web rara puede fallar: pulsa COMO ESTABA y listo.",
                }) { g.DrawString(t, fpp, gris, 16, yy); yy += 18; }
            }
        }

        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return;
            var op = OpcionActual();
            for (int i = 0; i < Opciones.Length; i++) HBoton.Marcar(botones[i], op == Opciones[i], Trabajando);
            HBoton.Marcar(bComo, !HayCopia && op == null, Trabajando);
            HBoton.Marcar(bPers, false, Trabajando);
            Ventana.Invalidate();
        }
    }
}
