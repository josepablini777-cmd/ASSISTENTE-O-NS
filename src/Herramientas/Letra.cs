// =====================================================================
//  LETRA FLOTANTE (botón «Letra flotante», c00lgui:letra; voz «pon la letra»): la letra de lo que suena en Música (tu música o YouTube Music), al ritmo,
//  encima de todo y sin caja. Apagada de serie (LetActivo): para buscarla se manda a lrclib.net el título, el artista y cuánto dura. Nada más.
//  De dónde sale: un .lrc al lado de la canción → lo ya buscado (%LOCALAPPDATA%\ASSISTENTE-O-NS\letras) → LRCLIB (gratis, sin clave).
//  Solo vale si dura lo mismo (4 s de margen): la de otra versión iría a destiempo, y es mejor decirlo que ponerla mal.
//  Los clics la atraviesan siempre, salvo con MOVERLA. Solo se repinta al cambiar de línea. No se ve en pausa ni con un vídeo a pantalla completa.
//  Pruebas: EXE_LET_DIR, EXE_LET_URL, PruebaFuente (una canción de mentira), PruebaFuera (fuera de la pantalla).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Letra
    {
        public class Linea { public double T; public string Texto = ""; }
        public class Cancion { public string Titulo = "", Artista = "", Ruta = ""; public double Dura, Va; public bool Suena; public string Clave => Titulo + "|" + Artista + "|" + Ruta; }
        public class Guardada { public string Lrc = "", Estado = ""; public double Ajuste; }

        static readonly string DirPrueba = Environment.GetEnvironmentVariable("EXE_LET_DIR") ?? "", Web = Environment.GetEnvironmentVariable("EXE_LET_URL") ?? "https://lrclib.net";
        static string Dir => DirPrueba != "" ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "letras");
        public static Func<Cancion> PruebaFuente; public static bool PruebaFuera;
        static readonly HttpClient http = Cliente();
        static HttpClient Cliente() { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 8000000 }; h.DefaultRequestHeaders.UserAgent.ParseAdd("letras-escritorio/1.0"); return h; }

        // ---------- qué suena ----------
        public static Cancion Ahora()
        {
            if (PruebaFuente != null) return PruebaFuente();
            var c = Musica.Actual; var y = Musica.YtAhora;
            if (c != null && (Musica.SonandoLocal || !y.Suena)) return new Cancion { Titulo = c.Titulo ?? "", Artista = c.Artista ?? "", Ruta = c.Ruta ?? "", Dura = Musica.Dur, Va = Musica.Posicion, Suena = Musica.SonandoLocal };
            if (y.Id != "" && y.Titulo != "") return new Cancion { Titulo = y.Titulo, Artista = y.Artista, Dura = Musica.YtDura, Va = Musica.YtVaPor, Suena = y.Suena };
            return null;
        }

        // ---------- leer un .lrc ----------
        public static List<Linea> Leer(string lrc)
        {
            var l = new List<Linea>(); double mueve = 0; if (string.IsNullOrEmpty(lrc)) return l;
            foreach (var r in lrc.Replace("\r", "").Split('\n'))
            {
                var of = Regex.Match(r, @"^\s*\[offset:\s*([+-]?\d+)\s*\]", RegexOptions.IgnoreCase); if (of.Success) { mueve = double.Parse(of.Groups[1].Value, CultureInfo.InvariantCulture) / 1000; continue; }
                var m = Regex.Match(r, @"^\s*((?:\[\d{1,3}:\d{1,2}(?:[.:]\d{1,3})?\]\s*)+)(.*)$"); if (!m.Success) continue;
                var t = Regex.Replace(m.Groups[2].Value, @"<\d{1,3}:\d{1,2}(?:[.:]\d{1,3})?>", ""); t = Regex.Replace(t, @"\s+", " ").Trim();
                foreach (Match x in Regex.Matches(m.Groups[1].Value, @"\[(\d+):(\d+)(?:[.:](\d+))?\]"))
                    l.Add(new Linea { T = int.Parse(x.Groups[1].Value) * 60 + int.Parse(x.Groups[2].Value) + (x.Groups[3].Success ? double.Parse("0." + x.Groups[3].Value, CultureInfo.InvariantCulture) : 0), Texto = t });
            }
            foreach (var x in l) x.T = Math.Max(0, x.T - mueve);   // en un .lrc, offset positivo = la letra sale antes
            return l.OrderBy(x => x.T).ToList();
        }
        /// la línea que toca en ese segundo (-1 = todavía no ha empezado)
        public static int Toca(List<Linea> l, double seg) { int a = 0, b = l.Count; while (a < b) { int m = (a + b) / 2; if (l[m].T <= seg) a = m + 1; else b = m; } return a - 1; }

        // ---------- buscarla ----------
        /// «Canción (Official Video) [4K] ft. Fulano» → «Canción»
        public static string Limpio(string t)
        {
            var r = Regex.Replace(t ?? "", @"[\(\[【][^\)\]】]*(official|oficial|video|v[ií]deo|audio|lyric|letra|visuali[sz]er|remaster|\bMV\b|\bHD\b|\bHQ\b|\b4K\b|explicit|prod\.|\bft\b|feat)[^\)\]】]*[\)\]】]", " ", RegexOptions.IgnoreCase);
            r = Regex.Replace(r, @"\s+(ft\.?|feat\.?|featuring)\s+.*$", "", RegexOptions.IgnoreCase); r = Regex.Replace(r, @"\s+", " ").Trim(' ', '-', '|'); return r == "" ? (t ?? "").Trim() : r;
        }
        static string ArtistaLimpio(string a) => Regex.Replace(Regex.Replace(a ?? "", @"\s+-\s+Topic$|VEVO$", "", RegexOptions.IgnoreCase), @"\s*(,| y | & | x | feat\.? | ft\.? ).*$", "", RegexOptions.IgnoreCase).Trim();
        static string Archivo(Cancion c)
        {
            using (var s = System.Security.Cryptography.SHA256.Create()) return Path.Combine(Dir, BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(Pedido.Plano(c.Titulo) + "|" + Pedido.Plano(c.Artista) + "|" + Math.Round(c.Dura / 5)))).Replace("-", "").Substring(0, 24).ToLowerInvariant() + ".json");
        }
        static Guardada Abrir(Cancion c)
        {
            try
            {
                var f = Archivo(c); if (!File.Exists(f)) return null; var g = new JavaScriptSerializer { MaxJsonLength = 4000000 }.Deserialize<Guardada>(File.ReadAllText(f, Encoding.UTF8));
                return g == null || string.IsNullOrEmpty(g.Lrc) && (DateTime.Now - File.GetLastWriteTime(f)).TotalDays > 7 ? null : g;   // las que no estaban se vuelven a mirar a la semana
            }
            catch { return null; }
        }
        static void Guardar(Cancion c, Guardada g) { try { Directory.CreateDirectory(Dir); File.WriteAllText(Archivo(c), new JavaScriptSerializer { MaxJsonLength = 4000000 }.Serialize(g), Encoding.UTF8); } catch (Exception ex) { App.Log("letra guardar", ex); } }

        static double Num(object o) { try { return o == null ? 0 : Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return 0; } }
        static async Task<object> Pedir(string que)
        {
            using (var r = await http.GetAsync(Web + que))
            {
                if (r.StatusCode == System.Net.HttpStatusCode.NotFound) return null; r.EnsureSuccessStatusCode();
                return new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(await r.Content.ReadAsStringAsync());
            }
        }
        static bool Parecido(string a, string b) { a = Pedido.Plano(a); b = Pedido.Plano(b); return a != "" && b != "" && (a == b || Math.Min(a.Length, b.Length) >= 4 && ((" " + a + " ").Contains(" " + b + " ") || (" " + b + " ").Contains(" " + a + " "))); }
        /// de lo que ofrece LRCLIB, la que dura lo mismo. otra = hay letra de esa canción, pero de una versión que dura distinto
        public static string Elegir(object[] l, string ti, string ar, double dura, out bool otra)
        {
            otra = false; string mejor = null; double dif = 4.01;
            foreach (var o in l ?? new object[0])
            {
                var d = D.Dic(o); if (d == null) continue; var s = D.Str(D.Get(d, "syncedLyrics")) ?? ""; if (s == "") continue;
                if (!Parecido(Limpio(D.Str(D.Get(d, "trackName"))), ti) || ar != "" && !Parecido(D.Str(D.Get(d, "artistName")), ar)) continue;
                var x = Math.Abs(Num(D.Get(d, "duration")) - dura); if (x < dif) { dif = x; mejor = s; } else if (mejor == null) otra = true;
            }
            if (mejor != null) otra = false; return mejor;
        }
        public static async Task<Guardada> Buscar(Cancion c)
        {
            string ti = Limpio(c.Titulo), ar = ArtistaLimpio(c.Artista); int i = ti.IndexOf(" - ", StringComparison.Ordinal);
            // en los vídeos de YouTube el título suele ser «Artista - Canción», y el «artista», el canal
            if (i > 0) { ar = ArtistaLimpio(ti.Substring(0, i)); ti = Limpio(ti.Substring(i + 3)); }
            string q = "track_name=" + Uri.EscapeDataString(ti) + (ar != "" ? "&artist_name=" + Uri.EscapeDataString(ar) : ""); bool instrumental = false, otra = false;
            if (ar != "")
            {
                var d = D.Dic(await Pedir("/api/get?" + q + "&duration=" + Math.Round(c.Dura).ToString(CultureInfo.InvariantCulture)));
                if (d != null) { var s = D.Str(D.Get(d, "syncedLyrics")) ?? ""; if (s != "") return new Guardada { Lrc = s }; instrumental = D.Get(d, "instrumental") is bool b && b; }
            }
            var l = Elegir(await Pedir("/api/search?" + q) as object[], ti, ar, c.Dura, out otra); if (l != null) return new Guardada { Lrc = l };
            return new Guardada { Estado = instrumental ? "Esta canción no tiene letra: es instrumental." : otra ? "Hay letra, pero de otra versión que dura distinto: iría a destiempo." : "No he encontrado la letra de esta canción." };
        }

        // ---------- lo que se ve ----------
        static readonly Timer reloj = new Timer { Interval = 60 }; static Capa capa;
        static string clave = "", estado = ""; static int desde, vista = int.MinValue, parada, mirado; static bool pedida, tapada; static Cancion actual; static Guardada guardada; static List<Linea> lineas = new List<Linea>();
        public static string Estado => estado; public static List<Linea> Lineas => lineas; public static double Ajuste => guardada?.Ajuste ?? 0; public static Form Flotante => capa; public static bool SeVe => capa != null && !capa.IsDisposed && capa.Visible; public static bool Moviendo => capa != null && capa.Moviendo; public static string EnPantalla => capa?.Dicho ?? "";
        static Letra() { reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("letra", ex); reloj.Interval = 2000; } }; }

        public static void AlArrancar() { if (App.Aj.LetActivo) reloj.Start(); }
        public static void Poner(bool si)
        {
            App.Aj.LetActivo = si; App.Aj.Guardar(); clave = ""; estado = ""; reloj.Interval = 60;
            if (si) reloj.Start(); else { reloj.Stop(); Mover(false); Olvidar(); capa?.Hide(); } Refrescar();
        }
        static void Olvidar() { lineas = new List<Linea>(); guardada = null; pedida = false; vista = int.MinValue; actual = null; }
        static void Di(string t) { if (estado == t) return; estado = t; Ventana?.Invalidate(); }
        static void Paso()
        {
            var c = Ahora(); int ya = Environment.TickCount;
            if (c == null) { if (clave != "") { clave = ""; Olvidar(); } Di("Ahora no suena nada. Pon algo en Música."); Esconder(); return; }
            if (c.Clave != clave) { clave = c.Clave; Olvidar(); desde = ya; actual = c; Di("Suena: " + Nombre(c)); }
            actual = c;
            // un segundo y medio quieta: al pasar de canción, el título y la duración no cambian a la vez
            if (!pedida && c.Dura > 0 && c.Suena && unchecked(ya - desde) > 1500) { pedida = true; _ = Traer(c); }
            if (c.Suena) parada = ya;
            if (unchecked(ya - mirado) > 1000) { mirado = ya; var p = Sentado.Completa(); tapada = p == "video" || !App.Aj.LetJuegos && (p != "" || Clips.Jugando); if (SeVe) capa.Encima(); }
            if (Moviendo) return;
            if (lineas.Count == 0 || tapada || unchecked(ya - parada) > 2500) { Esconder(); return; }
            int n = Toca(lineas, c.Va + 0.12 + Ajuste); if (n == vista && SeVe) return; vista = n;
            Capa_().Pintar(n < 0 ? "" : T(n - 1), n < 0 ? "♪ " + Nombre(c) + " ♪" : T(n) == "" ? "♪" : T(n), T(n + 1)); capa.Ver();
        }
        static string T(int i) => i >= 0 && i < lineas.Count ? lineas[i].Texto : "";
        static string Nombre(Cancion c) { var a = Regex.Replace(c.Artista, @"\s+-\s+Topic$", ""); return Limpio(c.Titulo) + (a != "" ? " — " + a : ""); }
        static void Esconder() { if (SeVe && !Moviendo) capa.Hide(); vista = int.MinValue; }
        static Capa Capa_() { if (capa == null || capa.IsDisposed) capa = new Capa(); return capa; }

        static async Task Traer(Cancion c)
        {
            var k = c.Clave; Guardada g = null; Di("Buscando la letra de " + Nombre(c) + "…");
            try
            {
                var lrc = c.Ruta != "" ? Path.ChangeExtension(c.Ruta, ".lrc") : ""; g = Abrir(c);
                if (lrc != "" && File.Exists(lrc)) { var t = File.ReadAllText(lrc); if (Leer(t).Count > 0) g = new Guardada { Lrc = t, Ajuste = g?.Ajuste ?? 0 }; }
                if (g == null) { g = await Buscar(c); Guardar(c, g); }
            }
            catch (Exception ex) { if (k == clave) { Di("No he podido buscar la letra: " + (ex is HttpRequestException && Regex.IsMatch(ex.Message, @"\b(4|5)\d\d\b") ? "la web de letras no contesta bien ahora." : Red.Explicar(ex))); await Task.Delay(60000); if (k == clave) pedida = false; } return; }
            if (k != clave) return;   // ya suena otra
            guardada = g; lineas = Leer(g.Lrc); vista = int.MinValue; Di(lineas.Count > 0 ? "Letra puesta: " + Nombre(c) : g.Estado != "" ? g.Estado : "No he encontrado la letra de esta canción."); Refrescar();
        }
        /// la letra va tarde (+) o se adelanta (-): se recuerda para esa canción
        public static void Ajustar(double seg) { if (guardada == null || lineas.Count == 0 || actual == null) return; guardada.Ajuste = Math.Round(Math.Max(-10, Math.Min(10, guardada.Ajuste + seg)), 2); Guardar(actual, guardada); vista = int.MinValue; Refrescar(); }

        public static void Mover(bool si)
        {
            if (si == Moviendo) return;
            if (si) { var c = Capa_(); c.Coger(true); c.Pintar("Arrástrame a donde quieras", "Aquí saldrá la letra", "Doble clic para dejarla aquí"); c.Ver(); }
            else { capa.Coger(false); capa.Hide(); vista = int.MinValue; } Refrescar();
        }
        public static void ASuSitio() { App.Aj.LetX = App.Aj.LetY = -1; App.Aj.Guardar(); vista = int.MinValue; if (Moviendo) capa.Repintar(); }
        public static void Tam(double t) { App.Aj.LetTam = t; App.Aj.Guardar(); vista = int.MinValue; if (Moviendo) capa.Repintar(); Refrescar(); }

        /// la ventana transparente. Se dibuja en un mapa con transparencia de verdad (UpdateLayeredWindow): los bordes de las letras salen suaves
        class Capa : Form
        {
            public bool Moviendo; public string Dicho = ""; string a = "", b = "", c = ""; Point? coge;
            public Capa()
            {
                FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Letra flotante"; Location = new Point(-5000, 0); Size = new Size(10, 10);
                MouseDown += (s, e) => { if (Moviendo && e.Button == MouseButtons.Left) coge = e.Location; };
                MouseMove += (s, e) => { if (coge is Point p) Location = new Point(Left + e.X - p.X, Top + e.Y - p.Y); };
                MouseUp += (s, e) => { if (coge == null) return; coge = null; Apuntar(); };
                DoubleClick += (s, e) => Mover(false);
            }
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8 | (Moviendo ? 0 : 0x20); return cp; } }   // LAYERED, TOOLWINDOW, NOACTIVATE, TOPMOST y TRANSPARENT (los clics la atraviesan)
            public void Coger(bool si) { Moviendo = si; coge = null; int e = GetWindowLong(Handle, -20); SetWindowLong(Handle, -20, si ? e & ~0x20 : e | 0x20); Cursor = si ? Cursors.SizeAll : Cursors.Default; }
            void Apuntar() { var s = Screen.FromRectangle(Bounds).Bounds; var pr = Screen.PrimaryScreen.Bounds; App.Aj.LetX = (Left + Width / 2.0 - pr.Left) / pr.Width; App.Aj.LetY = (Top + Height / 2.0 - pr.Top) / pr.Height; App.Aj.Guardar(); }
            public void Encima() => SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
            public void Ver() { if (!Visible) { Show(); Repintar(); } }
            public void Repintar() => Pintar(a, b, c);

            static FontFamily Familia(string t)
            {   // la letra normal no trae japonés, chino ni coreano
                foreach (var n in Regex.IsMatch(t, @"[\uAC00-\uD7AF\u1100-\u11FF]") ? new[] { "Malgun Gothic", "Segoe UI" } : Regex.IsMatch(t, @"[\u3040-\u30FF\u4E00-\u9FFF]") ? new[] { "Yu Gothic UI", "Meiryo UI", "Microsoft YaHei UI", "Segoe UI" } : new[] { "Segoe UI" }) try { return new FontFamily(n); } catch { }
                return new FontFamily("Arial");
            }
            static void Escribe(Graphics g, string t, float y, float tam, float ancho, Color col, float borde)
            {
                if (string.IsNullOrEmpty(t)) return;
                using (var p = new GraphicsPath()) using (var f = Familia(t))
                {
                    p.AddString(t, f, (int)(f.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular), tam, PointF.Empty, StringFormat.GenericTypographic); var r = p.GetBounds(); if (r.Width <= 0) return;
                    float k = Math.Min(1, (ancho - 24) / r.Width);   // las frases largas, más pequeñas para que quepan
                    using (var m = new Matrix()) { m.Translate(ancho / 2, y + tam * (1 - k) / 2); m.Scale(k, k); m.Translate(-r.X - r.Width / 2, 0); p.Transform(m); }
                    using (var so = new Pen(Color.FromArgb(col.A * 90 / 255, 0, 0, 0), borde * 2.1f) { LineJoin = LineJoin.Round }) using (var pen = new Pen(Color.FromArgb(col.A * 235 / 255, 0, 0, 0), borde) { LineJoin = LineJoin.Round }) using (var br = new SolidBrush(col)) { g.DrawPath(so, p); g.DrawPath(pen, p); g.FillPath(br, p); }
                }
            }
            public void Pintar(string antes, string ahora, string luego)
            {
                a = antes; b = ahora; c = luego; Dicho = ahora; var sc = Screen.PrimaryScreen; float k = (float)(App.K * App.Aj.LetTam); int w = Math.Min((int)(980 * k), sc.Bounds.Width * 9 / 10), h = (int)(128 * k); if (coge != null) return;
                double x = App.Aj.LetX, y = App.Aj.LetY; var pt = x < 0 && y < 0 ? new Point(sc.WorkingArea.Left + (sc.WorkingArea.Width - w) / 2, sc.WorkingArea.Bottom - h - G.Z(24)) : new Point(sc.Bounds.Left + (int)(x * sc.Bounds.Width) - w / 2, sc.Bounds.Top + (int)(y * sc.Bounds.Height) - h / 2);
                // en la pantalla donde la dejó, y siempre dentro
                var wa = Screen.FromPoint(new Point(pt.X + w / 2, pt.Y + h / 2)).Bounds; pt = new Point(Math.Max(wa.Left, Math.Min(pt.X, wa.Right - w)), Math.Max(wa.Top, Math.Min(pt.Y, wa.Bottom - h))); if (PruebaFuera) pt = new Point(-5000, 300);
                using (var bm = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
                {
                    using (var g = Graphics.FromImage(bm))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        if (Moviendo) using (var f = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) using (var pe = new Pen(Tema.TC(255), 2)) { g.FillRectangle(f, 0, 0, w, h); g.DrawRectangle(pe, 1, 1, w - 2, h - 2); }
                        Escribe(g, antes, 6 * k, 19 * k, w, Color.FromArgb(150, 255, 255, 255), 3 * k); Escribe(g, ahora, 36 * k, 34 * k, w, Claro(), 5 * k); Escribe(g, luego, 92 * k, 19 * k, w, Color.FromArgb(190, 255, 255, 255), 3 * k);
                    }
                    Poner(bm, pt); Ultima?.Dispose(); Ultima = DirPrueba != "" ? new Bitmap(bm) : null;
                }
            }
            public Bitmap Ultima;
            void Poner(Bitmap bm, Point pt)
            {
                IntPtr dc = CreateCompatibleDC(IntPtr.Zero), hb = bm.GetHbitmap(Color.FromArgb(0)), vieja = SelectObject(dc, hb);
                try { var t = new SIZE { cx = bm.Width, cy = bm.Height }; var o = new POINT(); var p = new POINT { x = pt.X, y = pt.Y }; var m = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 }; UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref t, dc, ref o, 0, ref m, 2); }
                finally { SelectObject(dc, vieja); DeleteObject(hb); DeleteDC(dc); }
            }
        }
        /// el color de la skin, aclarado hasta que se lea sobre cualquier cosa
        static Color Claro() { var c = Tema.TC(255); while (c.GetBrightness() < 0.72f) c = Color.FromArgb(Math.Min(255, c.R + 12), Math.Min(255, c.G + 12), Math.Min(255, c.B + 12)); return c; }
        public static Bitmap PruebaImagen => capa?.Ultima;

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT p, ref SIZE s, IntPtr src, ref POINT ps, int key, ref BLENDFUNCTION b, int fl);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr tras, int x, int y, int w, int a, uint fl);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr h, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);

        // ---------- la ventana de mandos ----------
        const int LW = 560, LH = 410; public static Form Ventana; static bool saliendo; static Button bOn, bP, bN, bG, bMover, bJuego, bTarde, bAntes;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Letra flotante", LW, LH, Pinta, () => saliendo); var tip = new ToolTip();
                bOn = HBoton.Nuevo("", 16, 104, 260, 40, () => Poner(!App.Aj.LetActivo), 11); f.Controls.Add(bOn); f.Controls.Add(HBoton.Nuevo("ABRIR LA MÚSICA", 286, 104, 258, 40, Musica.Mostrar, 9.5));
                bP = HBoton.Nuevo("PEQUEÑA", 16, 204, 100, 30, () => Tam(0.7), 8.5); bN = HBoton.Nuevo("NORMAL", 122, 204, 100, 30, () => Tam(1), 8.5); bG = HBoton.Nuevo("GRANDE", 228, 204, 100, 30, () => Tam(1.4), 8.5); foreach (var b in new[] { bP, bN, bG }) f.Controls.Add(b);
                bMover = HBoton.Nuevo("", 16, 242, 206, 30, () => Mover(!Moviendo), 8.5); f.Controls.Add(bMover); f.Controls.Add(HBoton.Nuevo("A SU SITIO", 228, 242, 100, 30, ASuSitio, 8.5));
                bJuego = HBoton.Nuevo("", 338, 204, 206, 30, () => { App.Aj.LetJuegos = !App.Aj.LetJuegos; App.Aj.Guardar(); mirado = 0; Refrescar(); }, 8.5); f.Controls.Add(bJuego);
                bTarde = HBoton.Nuevo("VA TARDE", 338, 312, 100, 30, () => Ajustar(0.25), 8.5); bAntes = HBoton.Nuevo("VA ANTES", 444, 312, 100, 30, () => Ajustar(-0.25), 8.5); f.Controls.Add(bTarde); f.Controls.Add(bAntes);
                tip.SetToolTip(bTarde, "La letra sale después de que lo canten: la adelanto un cuarto de segundo"); tip.SetToolTip(bAntes, "La letra sale antes de que lo canten: la retraso un cuarto de segundo");
                f.Disposed += (s, e) => { tip.Dispose(); if (Ventana == f) Ventana = null; }; f.VisibleChanged += (s, e) => { if (!f.Visible) Mover(false); }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        public static void CerrarTodo() { reloj.Stop(); if (capa != null) { capa.Dispose(); capa = null; } if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed || bOn == null) return; bool on = App.Aj.LetActivo, hay = lineas.Count > 0;
            bOn.Text = on ? "APAGAR LA LETRA" : "ENCENDER LA LETRA"; HBoton.Marcar(bOn, !on); HBoton.Marcar(bP, App.Aj.LetTam < 0.9); HBoton.Marcar(bN, App.Aj.LetTam >= 0.9 && App.Aj.LetTam < 1.2); HBoton.Marcar(bG, App.Aj.LetTam >= 1.2);
            bMover.Text = Moviendo ? "LISTO, DÉJALA AHÍ" : "MOVERLA"; HBoton.Marcar(bMover, Moviendo); bJuego.Text = (App.Aj.LetJuegos ? "✔ " : "") + "TAMBIÉN JUGANDO"; HBoton.Marcar(bJuego, App.Aj.LetJuegos); HBoton.Marcar(bTarde, false, !hay); HBoton.Marcar(bAntes, false, !hay); Ventana.Invalidate();
        }
        static void Pinta(Graphics g)
        {
            using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var cl = new SolidBrush(Color.FromArgb(230, 230, 230))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ac = new SolidBrush(Tema.TC(255))) using (var pen = new Pen(Tema.TC(90), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString("La letra de lo que suena, encima de todo y al ritmo.", fb, cl, 14, 58); g.DrawString("Con la música del botón Música: la tuya y la de YouTube Music.", fp, gr, 14, 79);
                g.DrawString(!App.Aj.LetActivo ? "Está apagada." : estado == "" ? "Encendida." : estado, fp, App.Aj.LetActivo && lineas.Count > 0 ? ac : cl, new RectangleF(16, 154, LW - 32, 18), sf);
                g.DrawString("Tamaño y sitio", fb, ac, 14, 182); g.DrawString("¿No cuadra con la música?", fb, ac, 14, 290);
                g.DrawString("Pulsa hasta que cuadre. Se recuerda para esa canción." + (Ajuste != 0 ? "\nMovida " + Ajuste.ToString("+0.##;-0.##", new CultureInfo("es-ES")) + " s." : ""), fp, gr, new RectangleF(14, 312, 318, 34));
                g.DrawLine(pen, 12, LH - 52, LW - 12, LH - 52); g.DrawString("Para buscarla se manda a lrclib.net el título, el artista y cuánto dura. Nada más, y solo si está encendida. No todas las canciones están.", fp, gr, new RectangleF(14, LH - 45, LW - 28, 34));
            }
        }
    }
}
