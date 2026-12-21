// =====================================================================
//  DRIVERS Y ACTUALIZACIONES (botón "Drivers" del panel, c00lgui:drivers). Solo MIRA, sin administrador:
//   1. Windows Update: lo que falta por instalar (COM Microsoft.Update.Session; Type 2 = driver). Tarda 20-60 s:
//      va en segundo plano, con un "buscando…" que se mueve.
//   2. Componentes: gráficas (las virtuales aparte), audio, red, placa base, BIOS y procesador, con la versión y
//      fecha del driver. Más de 1 año = amarillo y un enlace a la web OFICIAL del fabricante (solo abre la web).
//   3. Aparatos con problemas (Win32_PnPEntity con ConfigManagerErrorCode <> 0), explicados en sencillo.
//  Se lee con un PowerShell escondido que devuelve JSON (dos: el rápido de componentes y el lento de Windows Update);
//  cada parte va en su try y, si falla, se dice cuál y por qué.
//  Pruebas: EXE_DRV_FALSO = ruta de un JSON de mentira (no se lanza PowerShell); EXE_DRV_ESPERA = ms que tarda el falso.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Drivers
    {
        public const int TW = 680, TH = 640;
        const int YL = 136;
        public static Form Ventana;
        static PictureBox lista;
        static Button bWu, bOpc, bOtra, bInstalar;
        static bool instalando; static int confirmar;   // confirmar = TickCount hasta el que vale el segundo clic
        static Timer anim;
        static int giro, scroll, alto;
        static bool saliendo, mirandoComp, mirandoWu;
        static Point? arrastre;
        static string estado = "";
        static readonly List<(RectangleF r, string url)> enlaces = new List<(RectangleF, string)>();

        // ---------- lo leído ----------
        public class Cosa { public string Clase = "", Nombre = "", Version = "", Fecha = "", Fabricante = "", Url = ""; public bool Virtual, Viejo; }
        public class Pendiente { public string Titulo = "", Kb = ""; public bool Driver; public double Tam; }
        public class Problema { public string Nombre = "", Clase = ""; public int Codigo; }
        public static List<Cosa> Comp = new List<Cosa>();
        public static List<Pendiente> Wu = new List<Pendiente>();
        public static List<Problema> Problemas = new List<Problema>();
        public static string ErrComp = "", ErrWu = "";
        public static bool CompListo, WuListo;

        public static void Mostrar()
        {
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); Ventana.Activate(); return; }
            saliendo = false;
            Tema.Recolorear();
            var f = new Form
            {
                Text = "Drivers y actualizaciones", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(TW, TH)
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", TW - 40, 10, 28, 28, () => Ventana.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            bWu = HBoton.Nuevo("ABRIR WINDOWS UPDATE", 16, 94, 200, 30, () => AbrirWeb("ms-settings:windowsupdate"), 8.5);
            bOpc = HBoton.Nuevo("ACTUALIZACIONES OPCIONALES", 224, 94, 236, 30, () => AbrirWeb("ms-settings:windowsupdate-optionalupdates"), 8.5);
            bOtra = HBoton.Nuevo("VOLVER A MIRAR", TW - 176, 94, 160, 30, Mirar, 8.5);
            bInstalar = HBoton.Nuevo("INSTALAR TODO", TW - 196, 56, 180, 30, Instalar, 8.5); bInstalar.Visible = false;
            lista = new PictureBox { BackColor = Tema.F, Location = new Point(16, YL), Size = new Size(TW - 32, TH - YL - 44) };
            lista.Paint += (s, e) => { try { PintarLista(e.Graphics); } catch (Exception ex) { App.Log("drivers lista", ex); } };
            lista.MouseWheel += (s, e) => { scroll = Math.Max(0, Math.Min(Math.Max(0, alto - (int)(lista.Height / App.K)), scroll - Math.Sign(e.Delta) * 60)); lista.Invalidate(); };
            lista.MouseEnter += (s, e) => lista.Focus();
            lista.MouseMove += (s, e) => lista.Cursor = EnlaceEn(e.Location) != null ? Cursors.Hand : Cursors.Default;
            lista.MouseDown += (s, e) => { var u = EnlaceEn(e.Location); if (u != null) AbrirWeb(u); };
            var tt = new ToolTip();
            tt.SetToolTip(bWu, "Abre Windows Update (Configuración) para instalar lo que falta");
            tt.SetToolTip(bOpc, "Abre «Actualizaciones opcionales»: ahí pone Windows los drivers nuevos");
            tt.SetToolTip(bOtra, "Vuelve a leer los drivers, los aparatos y Windows Update");
            tt.SetToolTip(bInstalar, "Instala con Windows Update todo lo que falta (Windows te pedirá permiso de administrador). Puede tardar y pedir reiniciar");
            f.Controls.AddRange(new Control[] { cerrar, bWu, bOpc, bOtra, bInstalar, lista });
            f.Paint += (s, e) => { try { Pintar(e.Graphics); } catch (Exception ex) { App.Log("drivers ventana", ex); } };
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
            anim = new Timer { Interval = 90 };
            anim.Tick += (s, e) => { if (bInstalar != null) { bool ver = !mirandoWu && WuListo && Wu.Count > 0; if (bInstalar.Visible != ver) bInstalar.Visible = ver; var t = instalando ? "INSTALANDO…" : Environment.TickCount < confirmar ? "¿SEGURO? OTRO CLIC" : "INSTALAR TODO"; if (bInstalar.Text != t) bInstalar.Text = t; } if (mirandoComp || mirandoWu) { giro++; Ventana?.Invalidate(new Rectangle(0, (int)(46 * App.K), Ventana.Width, (int)(46 * App.K))); lista?.Invalidate(); } };
            anim.Start();
            f.Show();
            if (!CompListo && !WuListo && !mirandoComp && !mirandoWu) Mirar();
        }

        public static void CerrarTodo()
        {
            try { anim?.Stop(); anim?.Dispose(); } catch (Exception ex) { App.Log("drivers cerrar", ex); }
            anim = null;
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch (Exception ex) { App.Log("drivers cerrar", ex); } }
            Ventana = null;
        }

        static void AbrirWeb(string u)
        {
            if (Environment.GetEnvironmentVariable("EXE_DRV_FALSO") is string x && x.Length > 0) { estado = "(prueba) se abriría: " + u; Ventana?.Invalidate(); return; }
            try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); estado = "abierto: " + u; }
            catch (Exception ex) { estado = "no se ha podido abrir " + u + ": " + ex.Message; }
            Ventana?.Invalidate();
        }
        static string EnlaceEn(Point p)
        {
            var q = new PointF(p.X / App.K, p.Y / App.K + scroll);
            foreach (var (r, u) in enlaces) if (r.Contains(q)) return u;
            return null;
        }

        // ---------- instalar (Windows Update, como administrador) ----------
        // primer clic: pide confirmar (4 s); segundo: un PowerShell con "runas" busca, baja e instala lo que falta y deja
        // el resultado en %TEMP%\exe_drivers\resultado.txt. En pruebas (EXE_DRV_FALSO) NO se instala nada: se simula.
        static async void Instalar()
        {
            if (instalando) return;
            if (Environment.TickCount >= confirmar) { confirmar = Environment.TickCount + 4000; estado = "Vas a instalar " + Wu.Count + (Wu.Count == 1 ? " actualización" : " actualizaciones") + ". Pulsa otra vez para confirmar."; Ventana?.Invalidate(); return; }
            confirmar = 0; instalando = true; estado = "Instalando… (Windows te pedirá permiso; puede tardar un buen rato)"; Ventana?.Invalidate();
            try
            {
                var (ok, txt) = await Task.Run(() => LanzarInstalar());
                estado = txt;
                if (ok) { instalando = false; Mirar(); estado = txt; }
            }
            catch (Exception ex) { estado = "No se ha podido instalar: " + ex.Message; App.Log("drivers instalar", ex); }
            instalando = false; Ventana?.Invalidate();
        }
        public static bool Simulado => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_DRV_FALSO"));
        static (bool, string) LanzarInstalar()
        {
            if (Simulado) { System.Threading.Thread.Sleep(1200); return (true, "(prueba) instalación simulada: no se ha instalado nada de verdad."); }
            var dir = Path.Combine(Path.GetTempPath(), "exe_drivers"); Directory.CreateDirectory(dir);
            var ps1 = Path.Combine(dir, "instalar.ps1"); var log = Path.Combine(dir, "resultado.txt");
            File.WriteAllText(ps1, ScriptInstalar, new UTF8Encoding(true));
            File.WriteAllText(log, "EMPEZANDO", Encoding.UTF8);
            var psi = new ProcessStartInfo("powershell.exe", Util.Args(new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-File", ps1, "-Log", log }))
            { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
            try
            {
                using (var p = Process.Start(psi))
                    if (!p.WaitForExit(3 * 3600 * 1000)) return (false, "Windows Update sigue instalando: míralo en ABRIR WINDOWS UPDATE.");
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { return (false, "Cancelado: no has dado permiso, no se ha instalado nada."); }
            var res = File.Exists(log) ? File.ReadAllText(log, Encoding.UTF8).Trim() : "";
            if (res.StartsWith("OK"))
            {
                var partes = res.Split(' ');
                bool reinicio = res.Contains("reinicio=si");
                return (true, $"Instalado: {(partes.Length > 1 ? partes[1] : "?")} de {(partes.Length > 2 ? partes[2] : "?")}." + (reinicio ? " Hay que REINICIAR el PC para terminar." : ""));
            }
            if (res.StartsWith("NADA")) return (true, "No había nada que instalar.");
            if (res.StartsWith("ERROR")) return (false, "No se ha podido instalar: " + Corto(res.Substring(5)));
            return (false, "No sé qué ha pasado (Windows no ha contestado). Míralo en ABRIR WINDOWS UPDATE.");
        }
        const string ScriptInstalar = @"param([string]$Log)
$ErrorActionPreference = 'Stop'
function Escribir([string]$t) { [IO.File]::WriteAllText($Log, $t, [Text.Encoding]::UTF8) }
try {
  $s = New-Object -ComObject Microsoft.Update.Session
  $res = $s.CreateUpdateSearcher().Search('IsInstalled=0 and IsHidden=0')
  $lista = New-Object -ComObject Microsoft.Update.UpdateColl
  for ($i = 0; $i -lt $res.Updates.Count; $i++) { $u = $res.Updates.Item($i); if (-not $u.EulaAccepted) { $u.AcceptEula() }; [void]$lista.Add($u) }
  if ($lista.Count -eq 0) { Escribir 'NADA'; exit }
  $d = $s.CreateUpdateDownloader(); $d.Updates = $lista; [void]$d.Download()
  $ins = $s.CreateUpdateInstaller(); $ins.Updates = $lista; $r = $ins.Install()
  $bien = 0; for ($i = 0; $i -lt $lista.Count; $i++) { if ($r.GetUpdateResult($i).ResultCode -eq 2) { $bien++ } }
  Escribir (""OK $bien $($lista.Count) reinicio="" + $(if ($r.RebootRequired) { 'si' } else { 'no' }))
} catch { Escribir ('ERROR ' + $_.Exception.Message) }
";

        // ---------- leer ----------
        /// lee todo otra vez: componentes (rápido) y Windows Update (lento), cada uno por su lado
        public static void Mirar()
        {
            if (mirandoComp || mirandoWu) { estado = "ya estoy mirando, espera un poco…"; Ventana?.Invalidate(); return; }
            mirandoComp = mirandoWu = true; CompListo = WuListo = false; ErrComp = ErrWu = ""; estado = "";
            Ventana?.Invalidate(true);
            _ = LeerComp(); _ = LeerWu();
        }
        static async Task LeerComp()
        {
            try
            {
                var (json, err) = await Task.Run(() => Lanzar(ScriptComp, 90000));
                if (json == null) ErrComp = err;
                else Cargar(json, true, false);
            }
            catch (Exception ex) { ErrComp = "no se ha podido leer: " + ex.Message; App.Log("drivers comp", ex); }
            mirandoComp = false; CompListo = true; Ventana?.Invalidate(true);
        }
        static async Task LeerWu()
        {
            try
            {
                var (json, err) = await Task.Run(() => Lanzar(ScriptWu, 180000));
                if (json == null) ErrWu = err;
                else Cargar(json, false, true);
            }
            catch (Exception ex) { ErrWu = "no se ha podido leer: " + ex.Message; App.Log("drivers wu", ex); }
            mirandoWu = false; WuListo = true; Ventana?.Invalidate(true);
        }

        /// lanza PowerShell escondido y devuelve su JSON (o el error explicado)
        static (string json, string err) Lanzar(string script, int ms)
        {
            var falso = Environment.GetEnvironmentVariable("EXE_DRV_FALSO");
            if (!string.IsNullOrEmpty(falso))
            {
                int.TryParse(Environment.GetEnvironmentVariable("EXE_DRV_ESPERA") ?? "", out var espera);
                if (espera > 0 && script == ScriptWu) System.Threading.Thread.Sleep(espera);
                return File.Exists(falso) ? (File.ReadAllText(falso, Encoding.UTF8), "") : (null, "no está el JSON de prueba");
            }
            var b64 = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + b64)
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WindowStyle = ProcessWindowStyle.Hidden };
            using (var p = Process.Start(psi))
            {
                var salida = p.StandardOutput.ReadToEndAsync();
                var errores = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(ms)) { try { p.Kill(); } catch (Exception ex) { App.Log("drivers kill", ex); } return (null, $"Windows ha tardado más de {ms / 1000} s en contestar"); }
                var o = salida.Result.Trim();
                int i = o.IndexOf('{');
                if (i < 0) return (null, "Windows no ha contestado nada" + (errores.Result.Trim().Length > 0 ? ": " + Corto(errores.Result) : ""));
                return (o.Substring(i), "");
            }
        }
        static string Corto(string s) { s = s.Replace("\r", " ").Replace("\n", " ").Trim(); return s.Length > 140 ? s.Substring(0, 140) + "…" : s; }

        public static void Cargar(string json, bool comp, bool wu)
        {
            var d = D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json));
            if (d == null) throw new Exception("respuesta rara");
            string S(Dictionary<string, object> x, string k) => (D.Str(D.Get(x, k)) ?? "").Trim();
            if (comp)
            {
                var c = new List<Cosa>(); var errs = new List<string>();
                foreach (var o in D.Arr(D.Get(d, "graficas")))
                {
                    var x = D.Dic(o); if (x == null) continue;
                    var n = S(x, "nombre"); var pnp = S(x, "pnp");
                    bool virt = !pnp.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase) || System.Text.RegularExpressions.Regex.IsMatch(n, "virtual|meta |parsec|remote|basic display|básico|indirect|spacedesk|citrix|vmware|virtualbox", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    c.Add(new Cosa { Clase = "GRÁFICA", Nombre = n, Version = S(x, "version"), Fecha = S(x, "fecha"), Fabricante = S(x, "fabricante"), Virtual = virt });
                }
                foreach (var o in D.Arr(D.Get(d, "otros")))
                {
                    var x = D.Dic(o); if (x == null) continue;
                    var cl = S(x, "clase").ToUpperInvariant() == "NET" ? "RED" : "AUDIO";
                    var n = S(x, "nombre");
                    if (c.Any(y => y.Nombre == n && y.Clase == cl)) continue;
                    c.Add(new Cosa { Clase = cl, Nombre = n, Version = S(x, "version"), Fecha = S(x, "fecha"), Fabricante = S(x, "fabricante") });
                }
                var placa = D.Dic(D.Get(d, "placa")); var bios = D.Dic(D.Get(d, "bios")); var cpu = D.Dic(D.Get(d, "cpu"));
                if (placa != null) c.Add(new Cosa { Clase = "PLACA BASE", Nombre = (S(placa, "fabricante") + " " + S(placa, "modelo")).Trim(), Fabricante = S(placa, "fabricante") });
                if (bios != null) c.Add(new Cosa { Clase = "BIOS", Nombre = S(bios, "fabricante"), Version = S(bios, "version"), Fecha = S(bios, "fecha"), Fabricante = placa != null ? S(placa, "fabricante") : S(bios, "fabricante") });
                if (cpu != null) c.Add(new Cosa { Clase = "PROCESADOR", Nombre = S(cpu, "nombre"), Fabricante = S(cpu, "fabricante") });
                foreach (var k in c)
                {
                    k.Viejo = !k.Virtual && DateTime.TryParse(k.Fecha, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var fe) && (DateTime.Now - fe).TotalDays > 365 && k.Clase != "PROCESADOR";
                    k.Url = k.Virtual ? "" : Web(k.Clase, k.Fabricante + " " + k.Nombre);
                }
                // las gráficas de verdad primero, las virtuales al final de las gráficas
                Comp = c.OrderBy(k => Orden(k.Clase)).ThenBy(k => k.Virtual).ToList();
                var pr = new List<Problema>();
                foreach (var o in D.Arr(D.Get(d, "problemas")))
                {
                    var x = D.Dic(o); if (x == null) continue;
                    int cod = D.Int(D.Get(x, "codigo"));
                    if (cod == 0 || cod == 45) continue;   // 45 = no está enchufado ahora: normal
                    pr.Add(new Problema { Nombre = S(x, "nombre") is string nn && nn.Length > 0 ? nn : "(aparato sin nombre)", Clase = S(x, "clase"), Codigo = cod });
                }
                Problemas = pr;
                foreach (var k in new[] { "errGraficas", "errOtros", "errPlaca", "errBios", "errCpu", "errProblemas" }) if (S(d, k) is string e && e.Length > 0) errs.Add(Nombre(k) + ": " + Corto(e));
                ErrComp = string.Join(" · ", errs);
            }
            if (wu)
            {
                var l = new List<Pendiente>();
                foreach (var o in D.Arr(D.Get(d, "wu")))
                {
                    var x = D.Dic(o); if (x == null) continue;
                    l.Add(new Pendiente { Titulo = S(x, "titulo"), Kb = S(x, "kb"), Driver = D.Int(D.Get(x, "tipo")) == 2, Tam = D.Num(D.Get(x, "tam")) });
                }
                Wu = l.OrderByDescending(p => p.Driver).ToList();
                ErrWu = S(d, "errWu") is string e && e.Length > 0 ? "Windows Update no ha contestado: " + Corto(e) : "";
            }
        }
        static string Nombre(string k) => k switch { "errGraficas" => "gráficas", "errOtros" => "audio y red", "errPlaca" => "placa base", "errBios" => "BIOS", "errCpu" => "procesador", _ => "aparatos con problemas" };
        static int Orden(string c) => c switch { "GRÁFICA" => 0, "AUDIO" => 1, "RED" => 2, "PLACA BASE" => 3, "BIOS" => 4, _ => 5 };

        /// la página OFICIAL de drivers del fabricante (solo se abre la web; nunca se baja nada)
        public static string Web(string clase, string quien)
        {
            var q = quien.ToLowerInvariant();
            if (clase == "PLACA BASE" || clase == "BIOS")
            {
                if (q.Contains("asus")) return "https://www.asus.com/es/support/download-center/";
                if (q.Contains("micro-star") || q.Contains("msi")) return "https://es.msi.com/support/download";
                if (q.Contains("gigabyte")) return "https://www.gigabyte.com/es/Support";
                if (q.Contains("asrock")) return "https://www.asrock.com/support/index.es.asp";
                if (q.Contains("dell")) return "https://www.dell.com/support/home/es-es";
                if (q.Contains("hp") || q.Contains("hewlett")) return "https://support.hp.com/es-es/drivers";
                if (q.Contains("lenovo")) return "https://pcsupport.lenovo.com/es/es";
                if (q.Contains("acer")) return "https://www.acer.com/es-es/support";
                if (q.Contains("intel")) return "https://www.intel.es/content/www/es/es/support/detect.html";
                return "";
            }
            if (q.Contains("nvidia")) return "https://www.nvidia.com/es-es/drivers/";
            if (q.Contains("amd") || q.Contains("advanced micro") || q.Contains("radeon") || q.Contains("ati ")) return "https://www.amd.com/es/support/download/drivers.html";
            if (q.Contains("intel")) return "https://www.intel.es/content/www/es/es/support/detect.html";
            if (q.Contains("realtek")) return "https://www.realtek.com/Download/Index";
            if (q.Contains("killer") || q.Contains("qualcomm")) return "https://www.intel.es/content/www/es/es/support/detect.html";
            if (q.Contains("mediatek")) return "https://www.mediatek.com/";
            return "";
        }

        /// qué le pasa al aparato (código del Administrador de dispositivos) y qué hacer, en sencillo
        public static (string que, string hacer) Codigo(int c) => c switch
        {
            1 => ("está mal configurado", "Abre Windows Update y mira las actualizaciones opcionales."),
            3 => ("su driver está dañado (o falta memoria)", "Reinicia el PC; si sigue, reinstala el driver."),
            10 => ("no puede arrancar", "Desenchúfalo y vuelve a enchufarlo, o reinstala el driver."),
            12 => ("no encuentra recursos libres", "Quita algún aparato que no uses y reinicia."),
            14 => ("necesita reiniciar el PC", "Reinicia el PC."),
            18 => ("hay que reinstalar su driver", "Busca su driver en Windows Update o en la web del fabricante."),
            19 => ("su configuración en Windows está dañada", "Reinstala el driver."),
            21 => ("Windows lo está quitando", "Espera un poco y reinicia."),
            22 => ("está desactivado", "Si lo quieres usar, actívalo en el Administrador de dispositivos."),
            24 => ("no está o no se encuentra", "Comprueba que está bien enchufado."),
            28 => ("no tiene driver", "Mira las actualizaciones opcionales de Windows Update o la web del fabricante."),
            29 => ("está desactivado en la BIOS", "Actívalo en la BIOS (al encender el PC)."),
            31 => ("no funciona bien: el driver no carga", "Reinstala el driver."),
            32 => ("su servicio está desactivado", "Reinstala el driver."),
            37 or 39 => ("su driver no carga o está dañado", "Reinstala el driver (Windows Update o la web del fabricante)."),
            43 => ("Windows lo ha parado porque dio un error", "Desenchúfalo y vuelve a enchufarlo; si sigue, actualiza su driver."),
            47 => ("está preparado para quitarlo", "Desenchúfalo y vuelve a enchufarlo."),
            48 => ("Windows lo bloquea por problemas conocidos", "Busca un driver más nuevo en la web del fabricante."),
            52 => ("Windows no puede comprobar la firma de su driver", "Busca el driver oficial en la web del fabricante."),
            _ => ($"tiene un problema (código {c})", "Mira las actualizaciones opcionales de Windows Update."),
        };

        /// cuántas cosas hay que mirar: lo que falta de Windows Update + drivers viejos + aparatos con problemas (la BIOS no cuenta: actualizarla tiene su riesgo; ni lo desactivado a propósito, código 22)
        public static int Pendientes => Wu.Count + Comp.Count(k => k.Viejo && k.Clase != "BIOS") + Problemas.Count(x => x.Codigo != 22);

        // ---------- pintar ----------
        static readonly Color Amarillo = Color.FromArgb(255, 210, 70), Verde = Color.FromArgb(90, 225, 120), Rojo = Color.FromArgb(255, 105, 105);
        static void Pintar(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, TW, TH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, TW - 2, TH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, TW - 12, 46); g.DrawLine(pen, 12, TH - 36, TW - 12, TH - 36); }
            var nombre = "Drivers y actualizaciones";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, TW - 230);
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fp = G.FntP("Arial", 7.5f)) using (var fr = G.FntP("Arial Black", 14))
            using (var gris = new SolidBrush(Color.FromArgb(170, 170, 170))) using (var claro = new SolidBrush(Color.FromArgb(225, 225, 225)))
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                // el resumen
                string txt; Color col;
                int n = Pendientes;
                if (mirandoComp && !CompListo && mirandoWu) { txt = "Mirando tu PC " + Puntos(); col = Color.FromArgb(225, 225, 225); }
                else if (n > 0) { txt = $"⚠ {n} {(n == 1 ? "cosa" : "cosas")} por actualizar" + (mirandoWu ? "  (y buscando más " + Puntos() + ")" : ""); col = Amarillo; }
                else if (mirandoWu) { txt = "Buscando en Windows Update " + Puntos(); col = Color.FromArgb(225, 225, 225); }
                else if (ErrWu.Length > 0 && ErrComp.Length > 0) { txt = "✖ No se ha podido mirar"; col = Rojo; }
                else { txt = "✔ Todo al día"; col = Verde; }
                using (var bc = new SolidBrush(Color.FromArgb(140, 0, 0, 0))) g.DrawString(txt, fr, bc, 17, 55);
                using (var bc = new SolidBrush(col)) g.DrawString(txt, fr, bc, 16, 54);
                if (mirandoComp || mirandoWu) Ruedita(g, TW - 36, 70, 11, acento);
                g.DrawString(string.IsNullOrEmpty(estado) ? "Solo mira: no instala ni baja nada. Los enlaces abren la web oficial del fabricante." : estado, fp, gris,
                    new RectangleF(16, TH - 28, TW - 32, 16), new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
            }
        }
        static string Puntos() => new string('.', 1 + giro / 4 % 3).PadRight(3);
        static void Ruedita(Graphics g, float cx, float cy, float r, Color c)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for (int i = 0; i < 10; i++)
            {
                double ang = (i + giro) * Math.PI * 2 / 10;
                int al = 40 + 215 * i / 9;
                using (var b = new SolidBrush(Color.FromArgb(al, c))) g.FillEllipse(b, cx + (float)Math.Cos(ang) * r - 2.5f, cy + (float)Math.Sin(ang) * r - 2.5f, 5, 5);
            }
            g.SmoothingMode = sm;
        }

        static void PintarLista(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            float W = lista.Width / App.K, H = lista.Height / App.K;
            var acento = Tema.TC(255);
            enlaces.Clear();
            using (var pen = new Pen(Tema.TC(120), 1)) g.DrawRectangle(pen, 0, 0, W - 1, H - 1);
            g.SetClip(new RectangleF(1, 1, W - 2, H - 2));
            g.TranslateTransform(0, -scroll);
            float y = 8;
            using (var fsec = G.FntP("Arial Black", 10)) using (var fn = G.FntP("Arial", 8.5f, FontStyle.Bold)) using (var fp = G.FntP("Arial", 7.5f)) using (var fl = G.FntP("Arial", 7.5f, FontStyle.Bold | FontStyle.Underline))
            using (var claro = new SolidBrush(Color.FromArgb(230, 230, 230))) using (var gris = new SolidBrush(Color.FromArgb(165, 165, 165)))
            using (var br = new SolidBrush(acento)) using (var am = new SolidBrush(Amarillo)) using (var ve = new SolidBrush(Verde)) using (var ro = new SolidBrush(Rojo))
            using (var fila = new SolidBrush(Color.FromArgb(Tema.ConMarco ? 70 : 255, Tema.TC(26)))) using (var lin = new Pen(Tema.TC(80), 1))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                void Seccion(string t)
                {
                    g.DrawString(t, fsec, br, 10, y); y += 22;
                    g.DrawLine(lin, 10, y, W - 10, y); y += 6;
                }
                void Linea(string t, Brush b, Font f = null) { g.DrawString(t, f ?? fp, b, new RectangleF(16, y, W - 32, 16), sf); y += 17; }
                void Enlace(string t, string url, float x, float yy)
                {
                    var sz = g.MeasureString(t, fl);
                    g.DrawString(t, fl, br, x, yy);
                    enlaces.Add((new RectangleF(x, yy, sz.Width, sz.Height), url));
                }
                // ---- 1. Windows Update ----
                Seccion("WINDOWS UPDATE");
                if (mirandoWu) { Linea("Buscando lo que falta por instalar " + Puntos() + "  (tarda entre 20 s y 1 min)", claro); Ruedita(g, W - 30, y - 9, 7, acento); }
                else if (ErrWu.Length > 0) { Linea("✖ " + ErrWu, ro); Linea("Prueba VOLVER A MIRAR, o ábrelo tú con ABRIR WINDOWS UPDATE.", gris); }
                else if (Wu.Count == 0) Linea("✔ No falta nada por instalar.", ve, fn);
                else
                {
                    var drv = Wu.Where(w => w.Driver).ToList(); var otr = Wu.Where(w => !w.Driver).ToList();
                    Linea($"DRIVERS ({drv.Count})" + (drv.Count > 0 ? "  →  están en ACTUALIZACIONES OPCIONALES" : ""), drv.Count > 0 ? (Brush)am : gris, fn);
                    foreach (var w in drv) Linea("   • " + w.Titulo + (w.Tam > 0 ? "  ·  " + Util.Tam(w.Tam) : ""), claro);
                    Linea($"EL RESTO ({otr.Count})", otr.Count > 0 ? (Brush)am : gris, fn);
                    foreach (var w in otr) Linea("   • " + w.Titulo + (w.Tam > 0 ? "  ·  " + Util.Tam(w.Tam) : ""), claro);
                }
                y += 8;
                // ---- 2. Componentes ----
                Seccion("TUS COMPONENTES Y SUS DRIVERS");
                if (mirandoComp) Linea("Leyendo " + Puntos(), claro);
                else
                {
                    if (ErrComp.Length > 0) Linea("✖ No se ha podido leer: " + ErrComp, ro);
                    foreach (var k in Comp)
                    {
                        g.FillRectangle(fila, 8, y - 2, W - 16, 38);
                        g.DrawString(k.Clase, fp, k.Virtual ? gris : br, 14, y);
                        if (k.Virtual) g.DrawString("(VIRTUAL)", fp, gris, 14, y + 17);
                        g.DrawString(k.Nombre, fn, k.Virtual ? gris : claro, new RectangleF(110, y - 1, W - 130, 16), sf);
                        string det = k.Virtual ? "pantalla o gráfica de mentira (de un programa): no necesita driver de fabricante"
                            : k.Clase == "PROCESADOR" ? "el procesador no lleva driver propio: lo pone Windows Update"
                            : k.Clase == "PLACA BASE" ? "sus drivers (chipset) están en la web del fabricante"
                            : (k.Version.Length > 0 ? "versión " + k.Version : "") + (k.Fecha.Length > 0 ? "  ·  del " + Fecha(k.Fecha) : "");
                        if (k.Viejo) det += k.Clase == "BIOS" ? "  ·  tiene más de 1 año (actualízala solo si te da problemas)" : "  ·  ⚠ más de 1 año";
                        float wd = k.Url.Length > 0 ? W - 270 : W - 130;
                        g.DrawString(det, fp, k.Viejo ? am : gris, new RectangleF(110, y + 17, wd, 16), sf);
                        if (k.Url.Length > 0) Enlace(k.Viejo ? "BUSCAR DRIVER NUEVO ›" : "WEB DEL FABRICANTE ›", k.Url, W - 150, y + 17);
                        y += 42;
                    }
                    if (Comp.Count == 0 && ErrComp.Length == 0) Linea("(no se ha encontrado nada)", gris);
                }
                y += 8;
                // ---- 3. Aparatos con problemas ----
                Seccion("APARATOS CON PROBLEMAS");
                if (mirandoComp) Linea("Leyendo " + Puntos(), claro);
                else if (Problemas.Count == 0) Linea("✔ Todos los aparatos funcionan bien.", ve, fn);
                else
                    foreach (var p in Problemas)
                    {
                        var (que, hacer) = Codigo(p.Codigo);
                        g.FillRectangle(fila, 8, y - 2, W - 16, 38);
                        g.DrawString(p.Nombre, fn, claro, new RectangleF(14, y - 1, W - 28, 16), sf);
                        g.DrawString($"⚠ {que} (código {p.Codigo}).  {hacer}", fp, p.Codigo == 22 ? gris : am, new RectangleF(14, y + 17, W - 28, 16), sf);
                        y += 42;
                    }
                y += 6;
            }
            alto = (int)y;
            g.ResetTransform(); g.ResetClip();
            // barrita de scroll
            if (alto > H)
            {
                g.ScaleTransform(App.K, App.K);
                float bh = Math.Max(30, H * H / alto), by = scroll * (H - bh) / (alto - H);
                using (var b = new SolidBrush(Tema.TC(150))) g.FillRectangle(b, W - 6, by, 4, bh);
            }
        }
        static string Fecha(string f) => DateTime.TryParse(f, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) ? d.ToString("dd/MM/yyyy") : f;

        // ---------- lo que se le pregunta a Windows ----------
        const string Cabeza = "$ErrorActionPreference='Stop'\n[Console]::OutputEncoding=[Text.Encoding]::UTF8\n$r=@{}\n" +
            "function F($d){ if($d){ try{ ([datetime]$d).ToString('yyyy-MM-dd') }catch{ '' } } else { '' } }\n";
        static readonly string ScriptComp = Cabeza +
            "try{ $r.graficas=@(Get-CimInstance Win32_VideoController | ForEach-Object { @{nombre=[string]$_.Name; version=[string]$_.DriverVersion; fecha=(F $_.DriverDate); fabricante=[string]$_.AdapterCompatibility; pnp=[string]$_.PNPDeviceID} }) }catch{ $r.errGraficas=$_.Exception.Message }\n" +
            "try{ $r.otros=@(Get-CimInstance Win32_PnPSignedDriver | Where-Object { ($_.DeviceClass -eq 'MEDIA' -or $_.DeviceClass -eq 'NET') -and $_.DeviceName -and ([string]$_.DeviceID -match '^(PCI|HDAUDIO|USB)\\\\') -and ([string]$_.Manufacturer -notmatch '^Microsoft') } | ForEach-Object { @{clase=[string]$_.DeviceClass; nombre=[string]$_.DeviceName; version=[string]$_.DriverVersion; fecha=(F $_.DriverDate); fabricante=[string]$_.Manufacturer} }) }catch{ $r.errOtros=$_.Exception.Message }\n" +
            "try{ $b=Get-CimInstance Win32_BaseBoard | Select-Object -First 1; $r.placa=@{fabricante=[string]$b.Manufacturer; modelo=[string]$b.Product} }catch{ $r.errPlaca=$_.Exception.Message }\n" +
            "try{ $b=Get-CimInstance Win32_BIOS | Select-Object -First 1; $r.bios=@{fabricante=[string]$b.Manufacturer; version=[string]$b.SMBIOSBIOSVersion; fecha=(F $b.ReleaseDate)} }catch{ $r.errBios=$_.Exception.Message }\n" +
            "try{ $c=Get-CimInstance Win32_Processor | Select-Object -First 1; $r.cpu=@{nombre=([string]$c.Name).Trim(); fabricante=[string]$c.Manufacturer} }catch{ $r.errCpu=$_.Exception.Message }\n" +
            "try{ $r.problemas=@(Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -ne 0 } | ForEach-Object { @{nombre=[string]$_.Name; codigo=[int]$_.ConfigManagerErrorCode; clase=[string]$_.PNPClass} }) }catch{ $r.errProblemas=$_.Exception.Message }\n" +
            "$r | ConvertTo-Json -Depth 5 -Compress\n";
        static readonly string ScriptWu = Cabeza +
            "try{ $s=New-Object -ComObject Microsoft.Update.Session; $q=$s.CreateUpdateSearcher(); $res=$q.Search('IsInstalled=0 and IsHidden=0'); $l=@()\n" +
            " for($i=0; $i -lt $res.Updates.Count; $i++){ $u=$res.Updates.Item($i); $l+=@{titulo=[string]$u.Title; tipo=[int]$u.Type; kb=(@($u.KBArticleIDs) -join ','); tam=[double]$u.MaxDownloadSize} }\n" +
            " $r.wu=$l }catch{ $r.errWu=$_.Exception.Message }\n" +
            "$r | ConvertTo-Json -Depth 5 -Compress\n";
    }
}
