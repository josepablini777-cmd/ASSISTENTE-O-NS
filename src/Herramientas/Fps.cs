// =====================================================================
//  FPS EN PANTALLA (27/12/2026; botón c00lgui:fps). Apagado de serie (FpsActivo). Con un juego delante (el ojo de Clips), sale en una esquina: FPS, el 1 % peor y los tirones; al cerrarlo, un resumen de la partida.
//  Cuenta PresentMon (Intel, MIT, 1 MB, firmado y con huella fija): mira los avisos que da Windows (ETW) desde FUERA; no entra en el juego ni en su memoria.
//  PERMISO: Windows solo deja mirar eso a los administradores y al grupo «Usuarios del registro de rendimiento» (S-1-5-32-559). El botón DAR PERMISO mete a la persona en ese grupo (runas, una vez; vale al volver a iniciar sesión), igual que la Game Bar. QUITAR lo deshace.
//  No se ve en un juego a «pantalla completa exclusiva» (nada que no se meta dentro del juego puede): hay que ponerlo en ventana sin bordes.
//  Pruebas: Medidor.Linea() con líneas de verdad; Fps.PruebaPid.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Fps
    {
        const string Num = "2.6.1", Sha = "809c339627136cb618b1c702a330045614d90bed42a9a4c74f0d817d8142845a", Url = "https://github.com/GameTechDev/PresentMon/releases/download/v" + Num + "/PresentMon-" + Num + "-x64.exe";
        static string Exe_ => Lab.Ruta("fps", "presentmon-" + Num + ".exe"); public static bool Hay => File.Exists(Exe_);

        // ================= las cuentas =================
        /// lo que va diciendo PresentMon, una línea por fotograma. Un juego puede tener varias «pantallas» (un aviso por encima, un vídeo): manda la que más fotogramas lleva
        public class Medidor
        {
            class Cadena { public double T; public readonly Queue<(double t, float ms)> Q = new Queue<(double, float)>(); public readonly Queue<double> Tiron = new Queue<double>(); }
            readonly Dictionary<string, Cadena> cadenas = new Dictionary<string, Cadena>(); int iMs = -1, iCad = -1, iApp = -1; public int Ultima = -1000000; double reloj; Cadena mejor;
            // toda la partida, por milisegundos (de 0,1 en 0,1 hasta 500): así no crece aunque dure horas
            readonly int[] cubos = new int[5001]; public int Total; public double Suma; public int Tirones;
            public void Linea(string l)
            {
                var c = l.TrimStart('\uFEFF').Split(','); if (iMs < 0) { for (int i = 0; i < c.Length; i++) { var n = c[i].Trim(); if (n.Equals("msBetweenPresents", StringComparison.OrdinalIgnoreCase)) iMs = i; else if (n == "FrameTime" && iMs < 0) iMs = i; else if (n == "SwapChainAddress") iCad = i; else if (n == "Application") iApp = i; } return; }
                if (iCad < 0 || c.Length <= Math.Max(iMs, iCad) || !double.TryParse(c[iMs], NumberStyles.Float, CultureInfo.InvariantCulture, out var ms) || ms <= 0 || double.IsNaN(ms)) return; if (ms > 5000) return;   // el primero, o vuelve de una carga: no es un fotograma
                if (!cadenas.TryGetValue(c[iCad], out var k)) cadenas[c[iCad]] = k = new Cadena { T = reloj }; k.T += ms; if (k.T > reloj) reloj = k.T; double med = k.Q.Count > 20 ? Mediana(k) : 0; k.Q.Enqueue((k.T, (float)ms)); while (k.Q.Count > 1 && k.T - k.Q.Peek().t > 30000) k.Q.Dequeue(); Ultima = App.Ahora;
                if (mejor == null || !ReferenceEquals(mejor, k) && Cuantos(k) > Cuantos(mejor) * 1.2) mejor = k; if (!ReferenceEquals(k, mejor)) return;
                Total++; Suma += ms; cubos[(int)Math.Min(5000, ms * 10)]++; if (med > 0 && ms > med * 2.5 && ms > med + 12) { Tirones++; k.Tiron.Enqueue(k.T); } while (k.Tiron.Count > 0 && k.T - k.Tiron.Peek() > 60000) k.Tiron.Dequeue();
            }
            int Cuantos(Cadena k) => k.Q.Count(x => reloj - x.t < 2000); double medEra; int medCada; Cadena medDe;
            double Mediana(Cadena k) { if (ReferenceEquals(medDe, k) && ++medCada % 30 != 0) return medEra; medDe = k; var l = k.Q.Select(x => x.ms).OrderBy(x => x).ToList(); return medEra = l[l.Count / 2]; }
            /// ahora mismo (el último segundo). -1 = el juego no está sacando fotogramas
            public double Ahora { get { if (mejor == null || App.Ahora - Ultima > 1800) return -1; double s = 0; int n = 0; foreach (var (t, ms) in mejor.Q.Reverse()) { s += ms; n++; if (s >= 1000) break; } return n == 0 ? -1 : n * 1000 / s; } }
            /// los FPS del 1 % de fotogramas más lentos de los últimos 30 s
            public double Peor { get { if (mejor == null || mejor.Q.Count < 100) return -1; var l = mejor.Q.Select(x => x.ms).OrderByDescending(x => x).Take(Math.Max(1, mejor.Q.Count / 100)).ToList(); return 1000 / l.Average(); } }
            public int TironesMin => mejor?.Tiron.Count ?? 0; public double Media => Total == 0 ? -1 : Total * 1000 / Suma;
            public double PeorTotal { get { if (Total < 300) return -1; int q = Math.Max(1, Total / 100), n = 0; double s = 0; for (int i = 5000; i >= 0 && n < q; i--) { int x = Math.Min(cubos[i], q - n); s += x * (i + 0.5) / 10; n += x; } return n * 1000 / s; } }
            public float[] Ultimos(int n) => mejor == null ? new float[0] : mejor.Q.Skip(Math.Max(0, mejor.Q.Count - n)).Select(x => x.ms).ToArray();
        }

        // ================= en marcha =================
        public class Partida { public string Juego = "", Dia = ""; public int Seg, Media, Peor, Tirones; } public class Datos { public List<Partida> L = new List<Partida>(); } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("fps/partidas.json");
        public static Medidor M; static Process proc; static int pid, desde, reintento; static string juego = "", error = ""; static Timer reloj; static Cartel cartel; static IntPtr ventana; public static int PruebaPid; public static string Error => error;
        public static void AlArrancar() { if (App.Aj.FpsActivo && !Lab.Prueba) Poner(); }
        public static void Poner() { if (reloj != null) return; reloj = new Timer { Interval = 500 }; reloj.Tick += (s, e) => { try { Mirar(); } catch (Exception ex) { App.Log("fps", ex); } }; reloj.Start(); }
        public static void Quitar() { reloj?.Dispose(); reloj = null; Acabar(); cartel?.Dispose(); cartel = null; }
        public static void Alternar() { if (App.Aj.FpsActivo) { App.Aj.FpsActivo = false; App.Aj.Guardar(); Quitar(); V.Construir(); } else V.Hacer(Encender); }
        static async Task Encender() { if (!Hay) { V.Di("Bajando el contador (1 MB)…"); await Bajar(); } App.Aj.FpsActivo = true; App.Aj.Guardar(); error = ""; reintento = 0; if (!Lab.Prueba) Poner(); V.Di(Permiso ? "Listo: abre un juego y salen en la esquina." : ""); V.Construir(); }
        static async Task Bajar() { var b = await Red.Bajar(Url, Sha); Directory.CreateDirectory(Path.GetDirectoryName(Exe_)); File.WriteAllBytes(Exe_ + ".part", b); if (File.Exists(Exe_)) File.Delete(Exe_); File.Move(Exe_ + ".part", Exe_); }

        static void Mirar()
        {
            bool delante = Clips.NombreJuego != null; int p = delante ? Clips.PidJuego : 0; if (delante) ventana = GetForegroundWindow();
            if (delante && p != pid && p > 0) { Acabar(); pid = p; juego = Clips.NombreJuego; desde = App.Ahora; Empezar(); }
            if (pid != 0 && !Vive(pid)) { Acabar(); return; } if (pid != 0 && proc == null && Permiso && App.Ahora - reintento > 0) Empezar();   // se había cerrado: otra vez, como mucho cada 10 s
            Ver(pid != 0 && M != null && (p == pid || !delante && Pantallas.SeSigueViendo(ventana)));   // clic en la otra pantalla: el juego se sigue viendo, y los FPS también
        }
        static bool Vive(int p) { try { using (var x = Process.GetProcessById(p)) return !x.HasExited; } catch (ArgumentException) { return false; } catch { return true; } }
        static void Empezar()
        {
            reintento = App.Ahora + 10000; if (!Hay || !Permiso) return; if (!string.Equals(Almacen.Sha256(File.ReadAllBytes(Exe_)), Sha, StringComparison.OrdinalIgnoreCase)) { error = "El contador está estropeado. Apágalo y enciéndelo para bajarlo otra vez."; try { File.Delete(Exe_); } catch { } return; }
            M ??= new Medidor(); var m = M; var psi = new ProcessStartInfo(Exe_, "--process_id " + pid + " --output_stdout --no_console_stats --no_track_input --no_track_gpu --stop_existing_session --session_name c00lguiFPS") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
            var p = new Process { StartInfo = psi, EnableRaisingEvents = true }; var err = new StringBuilder(); p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (m) m.Linea(e.Data); }; p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (err) if (err.Length < 2000) err.AppendLine(e.Data); };
            p.Exited += (s, e) => Ui(() => { if (proc != p) return; proc = null; string t; lock (err) t = err.ToString(); error = t.IndexOf("access denied", StringComparison.OrdinalIgnoreCase) >= 0 ? "Windows aún no me deja: cierra sesión y vuelve a entrar." : "El contador se ha cerrado. Lo intento otra vez."; App.Log("fps: " + t.Trim()); V.Construir(); });
            proc = p; p.Start(); Cerebro.Job(p); p.BeginOutputReadLine(); p.BeginErrorReadLine(); error = "";
        }
        static void Ui(Action a) { var p = App.Panel; if (p == null || p.IsDisposed || !p.IsHandleCreated) return; try { p.BeginInvoke(a); } catch { } }
        static void Acabar()
        {
            var p = proc; proc = null; if (p != null) try { if (!p.HasExited) p.Kill(); p.Dispose(); } catch { } if (p != null && Hay) try { using (var q = Process.Start(new ProcessStartInfo(Exe_, "--terminate_existing_session --session_name c00lguiFPS") { UseShellExecute = false, CreateNoWindow = true })) q.WaitForExit(1500); } catch { }   // matarlo deja la escucha de Windows abierta: se cierra
            var m = M; M = null; int seg = (App.Ahora - desde) / 1000; if (m != null && pid != 0) lock (m) Apuntar(m, juego, seg); pid = 0; Ver(false);
        }
        public static void Apuntar(Medidor m, string j, int seg) { if (seg < 60 || m.Total < 600) return; D_.L.Insert(0, new Partida { Juego = j, Dia = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Seg = seg, Media = (int)Math.Round(m.Media), Peor = (int)Math.Round(m.PeorTotal), Tirones = m.Tirones }); if (D_.L.Count > 40) D_.L.RemoveRange(40, D_.L.Count - 40); Almacen.Guardar("fps/partidas.json", D_); V.Construir(); }

        // ================= el permiso =================
        const string Grupo = "S-1-5-32-559"; public static bool? PruebaPermiso;
        public static bool Permiso { get { if (PruebaPermiso != null) return PruebaPermiso.Value; try { using (var w = WindowsIdentity.GetCurrent()) return w.Groups != null && w.Groups.Any(g => g.Value == Grupo) || new WindowsPrincipal(w).IsInRole(WindowsBuiltInRole.Administrator); } catch { return false; } } }
        /// ya está en el grupo, pero falta volver a iniciar sesión. Se mira en Windows (sin administrador), no en un papel nuestro
        public static bool Pedido { get { if (PruebaPermiso != null) return App.Aj.FpsPedido; try { using (var w = WindowsIdentity.GetCurrent()) return EnGrupo(w.Name); } catch { return false; } } }
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)] static extern int NetUserGetLocalGroups(string srv, string usr, int nivel, int flags, out IntPtr buf, int max, out int n, out int tot); [DllImport("netapi32.dll")] static extern int NetApiBufferFree(IntPtr b);
        static bool EnGrupo(string usuario)
        {
            var nom = new SecurityIdentifier(Grupo).Translate(typeof(NTAccount)).Value; nom = nom.Substring(nom.IndexOf('\\') + 1); if (NetUserGetLocalGroups(null, usuario, 0, 0, out var b, -1, out int n, out _) != 0) return false;
            try { for (int i = 0; i < n; i++) if (Marshal.PtrToStringUni(Marshal.ReadIntPtr(b, i * IntPtr.Size)) == nom) return true; return false; } finally { NetApiBufferFree(b); }
        }
        static async Task Pedir(bool dar)
        {
            string sid; using (var w = WindowsIdentity.GetCurrent()) sid = w.User.Value; var s = (dar ? "try{Add" : "try{Remove") + "-LocalGroupMember -SID '" + Grupo + "' -Member '" + sid + "' -ErrorAction Stop;exit 0}catch{if($_.FullyQualifiedErrorId -match '" + (dar ? "MemberExists" : "MemberNotFound") + "'){exit 0};exit 5}"; if (Lab.Prueba) { App.Aj.FpsPedido = dar; V.Construir(); return; }
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(s))) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden }; int c;
            try { using (var p = Process.Start(psi)) c = await Task.Run(() => { p.WaitForExit(60000); return p.HasExited ? p.ExitCode : 1; }); } catch (System.ComponentModel.Win32Exception) { V.Di("Sin el permiso no puedo contar los FPS. No ha cambiado nada."); return; }
            V.Construir(); V.Di(c == 0 ? (dar ? "Hecho. Vale en cuanto reinicies el PC o cierres sesión." : "Quitado. Vale al volver a iniciar sesión.") : "Windows no ha dejado cambiarlo.", c != 0);
        }

        // ================= el cartelito =================
        static readonly (string, string)[] Sitios = { ("ai", "ARRIBA IZQ."), ("ad", "ARRIBA DER."), ("bi", "ABAJO IZQ."), ("bd", "ABAJO DER.") }, Ques = { ("solo", "SOLO LOS FPS"), ("mas", "+ TIRONES"), ("todo", "+ GRÁFICA") }, Tams = { ("1", "PEQUEÑO"), ("2", "NORMAL"), ("3", "GRANDE") };
        static Size Medida => App.Aj.FpsQue == "solo" ? new Size(92, 30) : App.Aj.FpsQue == "mas" ? new Size(150, 62) : new Size(170, 100); static float Escala => App.Aj.FpsTam == "1" ? 0.8f : App.Aj.FpsTam == "3" ? 1.5f : 1.1f;
        public static Color ColorDe(double f) => f < 0 ? Color.FromArgb(170, 170, 170) : f >= 55 ? Color.FromArgb(120, 240, 130) : f >= 30 ? Color.FromArgb(255, 210, 80) : Color.FromArgb(255, 110, 100);
        public static void Dibujar(Graphics g, double ahora, double peor, int tirones, float[] ult)
        {
            var t = Medida; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.SmoothingMode = SmoothingMode.AntiAlias; using (var f1 = new Font("Arial", 19, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(ColorDe(ahora))) using (var gr = new SolidBrush(Color.FromArgb(215, 215, 215)))
            {
                g.DrawString(ahora < 0 ? "—" : Math.Round(ahora).ToString(), f1, b, 5, 4); g.DrawString("FPS", f2, gr, 58, 10); if (App.Aj.FpsQue == "solo") return;
                g.DrawString("en lo peor", f2, gr, 5, 29); using (var c = new SolidBrush(ColorDe(peor))) g.DrawString(peor < 0 ? "—" : Math.Round(peor).ToString(), f2, c, 102, 29); g.DrawString("tirones/min", f2, gr, 5, 44); using (var c = new SolidBrush(tirones == 0 ? ColorDe(60) : tirones < 6 ? ColorDe(40) : ColorDe(1))) g.DrawString(tirones.ToString(), f2, c, 102, 44); if (App.Aj.FpsQue != "todo" || ult.Length < 2) return;
                float w = t.Width - 12, max = Math.Max(34, ult.Max()); var ps = ult.Select((m, i) => new PointF(6 + w * i / (ult.Length - 1), 95 - 30 * Math.Min(1, m / Math.Min(max, 120)))).ToArray(); using (var pen = new Pen(b.Color, 1.4f)) g.DrawLines(pen, ps);
            }
        }
        class Cartel : Form
        {
            public Cartel() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Color.FromArgb(12, 12, 14); TopMost = true; Opacity = 0.82; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); }
            protected override bool ShowWithoutActivation => true; protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8 | 0x20; return cp; } }   // los clics lo atraviesan y nunca coge el foco
            protected override void OnPaint(PaintEventArgs e) { try { var m = M; double a = -1, p = -1; int t = 0; var u = new float[0]; if (m != null) lock (m) { a = m.Ahora; if (App.Aj.FpsQue != "solo") { p = m.Peor; t = m.TironesMin; } if (App.Aj.FpsQue == "todo") u = m.Ultimos(150); } float k = Escala * DeviceDpi / 96f; e.Graphics.ScaleTransform(k, k); Dibujar(e.Graphics, a, p, t, u); } catch (Exception ex) { App.Log("fps pintar", ex); } }
        }
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr tras, int x, int y, int w, int alto, uint f); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rectangle r); [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point p);
        static void Ver(bool si)
        {
            if (!si) { if (cartel != null && cartel.Visible) cartel.Hide(); return; } cartel ??= new Cartel(); var h = ventana; if (!GetClientRect(h, out var r)) return; var o = Point.Empty; ClientToScreen(h, ref o); r = new Rectangle(o, new Size(r.Width, r.Height)); float k = Escala * cartel.DeviceDpi / 96f; var t = Medida; int w = (int)(t.Width * k), a = (int)(t.Height * k), m = 8; var s = App.Aj.FpsSitio;
            int x = s.EndsWith("d") ? r.Right - w - m : r.Left + m, y = s.StartsWith("b") ? r.Bottom - a - m : r.Top + m; if (!cartel.Visible) cartel.Show(); SetWindowPos(cartel.Handle, (IntPtr)(-1), x, y, w, a, 0x10); cartel.Invalidate();
        }

        // ================= la ventana =================
        public static readonly Vista V = new Vista("FPS en pantalla", 620, 560, Construir) { Pie = () => error != "" ? error : "Cuenta desde fuera, con PresentMon (de Intel): no entra en el juego." };
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() { Quitar(); V.Cerrar(); }
        static void Construir()
        {
            var a = App.Aj; int y = 6; bool per = Permiso, ped = !per && Pedido; V.B(a.FpsActivo ? "ENCENDIDO" : "ENCENDER", 4, y, 170, 40, Alternar, 11, a.FpsActivo); V.T(a.FpsActivo ? per ? "Abre un juego: salen solos y se van al cerrarlo." : "Encendido, pero falta el permiso de Windows." : "Los FPS y los tirones, en una esquina mientras juegas.", 186, y + 11, 390, 22, 10, Vista.Blanco); y += 54;
            if (!per)
            {
                V.T(ped ? "FALTA UN PASO" : "UN PERMISO, UNA SOLA VEZ", 6, y, 400, 20, 10, Vista.Ambar, true); y += 22;
                V.T(ped ? "El permiso ya está dado. Windows lo hace valer cuando reinicies el PC (o cierres sesión y vuelvas a entrar)." : "Windows no deja contar los FPS a cualquier programa. El permiso apunta tu usuario en un grupo que solo puede medir el rendimiento (es lo mismo que hace la Game Bar).", 6, y, 560, 40, 9.5, Vista.Blanco); y += 44; if (!ped) { V.B("DAR PERMISO", 4, y, 150, 32, () => V.Hacer(() => Pedir(true)), 9, true); y += 42; }
            }
            void Op(string t, (string, string)[] l, string cual, int w, Action<string> pon) { V.T(t, 6, y + 6, 90, 18, 9, Vista.Gris, true); V.Fila(l, cual, 100, y, w, v => { pon(v); a.Guardar(); }); y += 36; }
            Op("DÓNDE", Sitios, a.FpsSitio, 112, v => a.FpsSitio = v); Op("QUÉ SALE", Ques, a.FpsQue, 130, v => a.FpsQue = v); Op("TAMAÑO", Tams, a.FpsTam, 130, v => a.FpsTam = v); y += 4;
            var md = Medida; float k = Escala; V.Pinta(100, y, (int)(md.Width * k), (int)(md.Height * k), g => { g.Clear(Color.FromArgb(12, 12, 14)); g.ScaleTransform(k, k); Dibujar(g, 143.6, 96, 2, Enumerable.Range(0, 150).Select(i => i == 70 ? 24f : i == 118 ? 19f : 7f + (float)Math.Sin(i * 0.7) * 0.6f).ToArray()); }); V.T("ASÍ SE VE", 6, y + 6, 90, 18, 9, Vista.Gris, true); y += (int)(md.Height * k) + 14;
            V.T("Si no los ves en un juego, ponlo en «ventana sin bordes» en sus opciones de vídeo.", 6, y, 570, 20, 9, Vista.Gris); y += 28;
            if (D_.L.Count > 0)
            {
                V.T("TUS ÚLTIMAS PARTIDAS", 6, y, 300, 20, 10, Color.White, true); y += 26; V.T("FPS", 300, y - 22, 50, 16, 8, Vista.Gris, true); V.T("EN LO PEOR", 360, y - 22, 80, 16, 8, Vista.Gris, true); V.T("TIRONES", 460, y - 22, 80, 16, 8, Vista.Gris, true);
                foreach (var p in D_.L.Take(12)) { V.T(p.Juego, 6, y, 200, 20, 10, Color.White); V.T(Jugado.Horas(p.Seg), 212, y + 1, 84, 18, 9, Vista.Gris); V.T(p.Media.ToString(), 300, y, 50, 20, 10, ColorDe(p.Media), true); V.T(p.Peor < 0 ? "—" : p.Peor.ToString(), 360, y, 60, 20, 10, ColorDe(p.Peor), true); V.T(p.Tirones.ToString(), 460, y, 80, 20, 10, Vista.Blanco); y += 24; }
                y += 8;
            }
            if (per || ped) V.B("QUITAR EL PERMISO", 4, y, 160, 26, () => { if (V.Seguro("permiso")) V.Hacer(() => Pedir(false)); }, 8).Text = V.Pregunta("permiso") ? "¿SEGURO?" : "QUITAR EL PERMISO";
        }
    }
}
