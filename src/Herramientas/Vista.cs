// =====================================================================
//  Lo común de las herramientas del 27/12/2026 (sacado de la ventana de Minecraft): Vista = una ventana que se rehace entera cada vez que algo cambia; Web = pedir cosas a internet; Almacen = guardar en .json.
//  Una herramienta nueva: static readonly Vista V = new Vista("Título", w, h, Construir) y dentro de Construir, V.T(...), V.B(...), V.Caja(...).
//  En pruebas (Lab.Prueba) no se abre ninguna web (Vista.UltimoAbierto) y Web.Falso puede contestar en lugar de internet.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public class Vista
    {
        public static readonly Color Verde = Color.FromArgb(110, 225, 125), Rojo = Color.FromArgb(255, 130, 120), Ambar = Color.FromArgb(255, 200, 90), Blanco = Color.FromArgb(232, 232, 232); public static Color Gris => VentanaHerr.Gris; public static Color Acento => Tema.TC(255);
        public static string UltimoAbierto = "";
        public readonly string Titulo; public readonly int W, H; readonly Action hacer; public Form F; public System.Windows.Forms.Panel Z; bool saliendo; string aviso = "", seguro = "", donde = ""; bool mal; int quita;
        /// lo que se ve abajo cuando no hay ningún aviso · en qué apartado está (al cambiar de apartado se vuelve arriba del todo)
        public Func<string> Pie = () => ""; public string Sitio = ""; public Action<string[]> Soltar; public Action AlEsconder; public Action<KeyEventArgs> Tecla; public string Aviso => aviso; public bool Mal => mal;
        public int Ancho => W - 24;
        public Vista(string titulo, int w, int h, Action construir) { Titulo = titulo; W = w; H = h; hacer = construir; }
        public bool SeVe => F != null && !F.IsDisposed && F.Visible;

        public void Mostrar()
        {
            if (F == null || F.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva(Titulo, W, H, Pintar, () => saliendo); Z = VentanaHerr.Zona(12, 54, Ancho, H - 54 - 38); f.Controls.Add(Z); f.Disposed += (s, e) => { if (F == f) { F = null; Z = null; } }; f.VisibleChanged += (s, e) => { if (!f.Visible) try { AlEsconder?.Invoke(); } catch (Exception ex) { App.Log(Titulo, ex); } };
                if (Tecla != null) { f.KeyPreview = true; f.KeyDown += (s, e) => { try { Tecla(e); } catch (Exception ex) { App.Log(Titulo, ex); } }; } if (Soltar != null) VentanaHerr.Soltable(f, a => Soltar(a)); F = f; VentanaHerr.Colocar(f);
            }
            Construir(); F.Show(); VentanaHerr.AlaVista(F); F.Activate();
        }
        public void Cerrar() { if (F != null && !F.IsDisposed) { saliendo = true; try { F.Close(); F.Dispose(); } catch { } } F = null; Z = null; }
        public void Di(string t, bool malo = false) { aviso = t; mal = malo; quita = App.Ahora + 12000; F?.Invalidate(); }
        /// lo de los botones que tarda: si falla, se dice abajo
        public async void Hacer(Func<Task> a) { try { await a(); } catch (OperationCanceledException) { Di("Cancelado."); } catch (Exception ex) { Di("No he podido: " + Web.Explicar(ex), true); if (!(ex is Web.Error)) App.Log(Titulo, ex); } }
        public static void Abrir(string u) { UltimoAbierto = u; if (Lab.Prueba) return; if (!u.StartsWith("https://") && !Directory.Exists(u) && !File.Exists(u) && !u.StartsWith("steam://")) return; try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch (Exception ex) { App.Log("abrir", ex); } }
        public void Copiar(string t, string dicho = "Copiado.") { if (Lab.Prueba) { UltimoAbierto = "copiado:" + t; Di(dicho); return; } try { Clipboard.SetText(t); Di(dicho); } catch (Exception ex) { App.Log("portapapeles", ex); Di("Windows no me deja copiar ahora. Prueba otra vez.", true); } }
        /// el primer clic pregunta y el segundo lo hace. El botón mira Pregunta(que) para poner «¿SEGURO?»
        public bool Seguro(string que) { if (seguro == que) { seguro = ""; return true; } seguro = que; Construir(); return false; }
        public bool Pregunta(string que) => seguro == que;

        void Pintar(Graphics g)
        {
            if (aviso != "" && !mal && unchecked(App.Ahora - quita) > 0) aviso = "";
            using (var fp = G.FntP("Arial", 9.5)) using (var pen = new Pen(Tema.TC(90), 1)) using (var b = new SolidBrush(aviso == "" ? Gris : mal ? Rojo : Verde)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            { g.DrawLine(pen, 12, H - 34, W - 12, H - 34); g.DrawString(aviso != "" ? aviso : Pie(), fp, b, new RectangleF(16, H - 26, W - 32, 18), sf); }
        }
        /// rehace lo de dentro. No se rehace mientras se escribe en una caja: quien cambie algo con lo escrito, que no llame aquí
        public void Construir()
        {
            if (F == null || F.IsDisposed || Z == null || Z.IsDisposed) return; if (F.InvokeRequired) { try { F.BeginInvoke((Action)Construir); } catch { } return; }
            int baja = -Z.AutoScrollPosition.Y; string foco = (Buscar(Z, c => c is TextBox && c.Focused) as TextBox)?.Name; Z.SuspendLayout(); VentanaHerr.Vaciar(Z); try { hacer(); } catch (Exception ex) { App.Log(Titulo + ": construir", ex); }
            VentanaHerr.EscalarNuevos(Z); Z.ResumeLayout(); if (baja > 0 && Sitio == donde) Z.AutoScrollPosition = new Point(0, baja); donde = Sitio; try { Tema.Transparentar(); } catch { }
            if (!string.IsNullOrEmpty(foco) && Buscar(Z, c => c is TextBox && c.Name == foco) is TextBox t) { t.Focus(); t.SelectionStart = t.TextLength; } F.Invalidate();
        }
        static Control Buscar(Control c, Func<Control, bool> vale) { foreach (Control h in c.Controls) { if (vale(h)) return h; var x = Buscar(h, vale); if (x != null) return x; } return null; }

        // ---------- piezas (a tamaño base) ----------
        /* Teclado: Intro, Espacio y las flechas van a Tecla aunque haya un botón con el foco (si no, Windows se las queda) */ public bool Teclado; public T Mete<T>(T c) where T : Control { Z.Controls.Add(c); if (Teclado && !(c is System.Windows.Forms.Panel)) c.PreviewKeyDown += (s, e) => { if (e.KeyCode is Keys.Enter or Keys.Space or Keys.Left or Keys.Right) e.IsInputKey = true; }; return c; }
        public Label T(string t, int x, int y, int w, int h, double tam, Color c, bool negrita = false) => Mete(VentanaHerr.Texto(t, x, y, w, h, tam, c, negrita ? FontStyle.Bold : FontStyle.Regular));
        /// un párrafo del alto que haga falta. Devuelve la y de lo siguiente
        public int Parrafo(string t, int x, int y, int w, double tam, Color c, bool negrita = false, int hueco = 6) { int h; using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) { var f = G.Fnt("Arial", tam, negrita ? FontStyle.Bold : FontStyle.Regular); h = (int)Math.Ceiling(g.MeasureString(t, f, (int)((w - 8) * App.K)).Height / App.K) + 3; } T(t, x, y, w, h, tam, c, negrita); return y + h + hueco; }
        public Button B(string t, int x, int y, int w, int h, Action a, double tam = 9, bool si = false, bool gris = false) { var b = HBoton.Nuevo(t, x, y, w, h, a, tam); if (si || gris) HBoton.Marcar(b, si, gris); return Mete(b); }
        public TextBox Caja(string nombre, string texto, string pista, int x, int y, int w, int max, Action<string> cambia, Action<string> intro = null)
        {
            var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(x, y), Size = new Size(w, 30) }; var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(w - 2, 28) };
            var t = new TextBox { Name = nombre, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(8, 6), Size = new Size(w - 18, 18), MaxLength = max, Text = texto }; if (cambia != null) t.TextChanged += (s, e) => cambia(t.Text);
            t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; try { intro?.Invoke(t.Text); } catch (Exception ex) { App.Log(Titulo + ": intro", ex); } } }; t.HandleCreated += (s, e) => SendMessage(t.Handle, 0x1501, (IntPtr)1, pista); db.Controls.Add(t); mb.Controls.Add(db); Mete(mb); return t;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
        /// una fila de opciones: la elegida, rellena. Devuelve la x donde acaba
        public int Fila(IEnumerable<(string id, string n)> ops, string cual, int x, int y, int w, Action<string> pon, int h = 28) { foreach (var (id, n) in ops) { var i = id; B(n, x, y, w, h, () => { pon(i); Construir(); }, 8.5, id == cual); x += w + 6; } return x; }
        public Interruptor Si(string t, bool puesto, int x, int y, int w, Action<bool> pon) { var i = new Interruptor { Text = t, Checked = puesto, Location = new Point(x, y), Size = new Size(w, 30), BackColor = Tema.F }; i.CheckedChanged += (s, e) => pon(i.Checked); return Mete(i); }
        /// un trozo pintado a mano. dibuja(g) a tamaño base
        public Lienzo Pinta(int x, int y, int w, int h, Action<Graphics> dibuja, Action clic = null) { var c = new Lienzo { Location = new Point(x, y), Size = new Size(w, h), Dibuja = dibuja, BackColor = Tema.F }; if (clic != null) { c.Cursor = Cursors.Hand; c.Click += (s, e) => { try { clic(); } catch (Exception ex) { App.Log(Titulo, ex); } }; } return Mete(c); }
        /// una foto de internet (o la inicial, mientras llega)
        public Lienzo Foto(string url, string nombre, int x, int y, int w, int h, Action clic = null)
        {
            Lienzo c = null; c = Pinta(x, y, w, h, g =>
            {
                var i = Web.FotoYa(url); if (i != null) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; G.DibujarCubriendo(g, i, w, h); return; }
                using (var b = new SolidBrush(Tema.TC(45))) g.FillRectangle(b, 0, 0, w, h); using (var fu = G.FntP("Arial", Math.Min(20, h * 0.32), FontStyle.Bold)) using (var b = new SolidBrush(Tema.TC(255))) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(nombre.Length > 0 ? nombre.Substring(0, 1).ToUpper() : "?", fu, b, new RectangleF(0, 0, w, h), sf);
            }, clic); if (Web.FotoYa(url) == null) _ = Llega(url, c); return c;
        }
        static async Task Llega(string url, Lienzo c) { if (await Web.Foto(url) != null && !c.IsDisposed) c.Invalidate(); }
    }
    public class Lienzo : Control
    {
        public Action<Graphics> Dibuja; public Lienzo() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true); SetStyle(ControlStyles.Selectable, false); }
        protected override void OnPaint(PaintEventArgs e) { try { var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; Dibuja?.Invoke(g); } catch (Exception ex) { App.Log("lienzo", ex); } }
    }

    /// pedir cosas a internet: siempre https, con tope de tamaño y de tiempo, y sin mandar nada de la persona
    public static class Web
    {
        public class Error : Exception { public int Codigo; public Error(int c, string t) : base(t) { Codigo = c; } }
        static readonly HttpClient http = Nuevo(); static HttpClient Nuevo() { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var h = new HttpClient(new HttpClientHandler { MaxConnectionsPerServer = 8, AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate }) { Timeout = TimeSpan.FromSeconds(100) }; h.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "c00lgui/" + EstaVersion.Num); return h; }
        /// en pruebas: contesta en lugar de internet (null = que pregunte de verdad). Si lanza, es como si fallara la red
        public static Func<string, string, string> Falso;
        public static JavaScriptSerializer Js => new JavaScriptSerializer { MaxJsonLength = 60000000, RecursionLimit = 200 };
        public static async Task<byte[]> Bytes(string url, HttpContent cuerpo = null, int tope = 20 << 20, int seg = 25, CancellationToken ct = default, params (string, string)[] cabeceras)
        {
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) throw new Exception("esa dirección no es segura."); using (var fin = CancellationTokenSource.CreateLinkedTokenSource(ct)) using (var p = new HttpRequestMessage(cuerpo == null ? HttpMethod.Get : HttpMethod.Post, url) { Content = cuerpo })
            {
                fin.CancelAfter(seg * 1000); foreach (var (k, v) in cabeceras) p.Headers.TryAddWithoutValidation(k, v);
                try
                {
                    using (var r = await http.SendAsync(p, HttpCompletionOption.ResponseHeadersRead, fin.Token).ConfigureAwait(false))
                    {
                        if (!r.IsSuccessStatusCode) throw new Error((int)r.StatusCode, "error " + (int)r.StatusCode); using (var s = await r.Content.ReadAsStreamAsync().ConfigureAwait(false)) using (var m = new MemoryStream()) { var b = new byte[65536]; int n; while ((n = await s.ReadAsync(b, 0, b.Length, fin.Token).ConfigureAwait(false)) > 0) { m.Write(b, 0, n); if (m.Length > tope) throw new Exception("lo que manda esa web es demasiado grande."); } return m.ToArray(); }
                    }
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new Error(0, "la web tarda demasiado en contestar."); }
            }
        }
        public static async Task<string> Texto(string url, string json = null, CancellationToken ct = default, params (string, string)[] cabeceras) { var f = Falso?.Invoke(url, json); if (f != null) return f; return Encoding.UTF8.GetString(await Bytes(url, json == null ? null : new StringContent(json, Encoding.UTF8, "application/json"), 40 << 20, 25, ct, cabeceras)).TrimStart('\uFEFF'); }
        public static async Task<object> Json(string url, string json = null, CancellationToken ct = default, params (string, string)[] cabeceras) { var t = await Texto(url, json, ct, cabeceras); try { return await Task.Run(() => Js.DeserializeObject(t)); } catch (Exception) { throw new Error(-1, "la web ha contestado algo raro. Prueba en un rato."); } }
        /// el error, en cristiano
        public static string Explicar(Exception ex)
        {
            while (ex is AggregateException && ex.InnerException != null) ex = ex.InnerException; if (ex is Error e) return e.Codigo == 429 ? "esa web pide que esperes un poco. Prueba en un minuto." : e.Codigo == 404 ? "esa web no lo tiene." : e.Codigo == 403 ? "esa web no me deja mirarlo ahora." : e.Codigo >= 500 ? "esa web está fallando ahora. Prueba en un rato." : e.Message; return Red.Explicar(ex);
        }
        // ---- fotos (se guardan en memoria; como mucho 200) ----
        static readonly Dictionary<string, Image> fotos = new Dictionary<string, Image>(); static readonly Dictionary<string, int> malas = new Dictionary<string, int>(); /* cuándo falló: al minuto se prueba otra vez */ static readonly Dictionary<string, Task<Image>> llegando = new Dictionary<string, Task<Image>>();
        public static Image FotoYa(string url) { lock (fotos) return url != null && fotos.TryGetValue(url, out var i) ? i : null; }
        public static Task<Image> Foto(string url)
        {
            lock (fotos) { if (string.IsNullOrEmpty(url) || malas.TryGetValue(url, out var fallo) && unchecked(App.Ahora - fallo) < 60000) return Task.FromResult<Image>(null); if (fotos.TryGetValue(url, out var i)) return Task.FromResult(i); if (llegando.TryGetValue(url, out var t)) return t; t = Traer(url); if (!t.IsCompleted) llegando[url] = t; return t; }
        }
        static async Task<Image> Traer(string url)
        {
            Image r = null; try { var b = url.StartsWith("https:") ? await Bytes(url, null, 6 << 20, 20).ConfigureAwait(false) : File.ReadAllBytes(url); r = await Task.Run(() => Leer(b)).ConfigureAwait(false); } catch { }
            lock (fotos) { llegando.Remove(url); if (r == null) malas[url] = App.Ahora; else { malas.Remove(url); if (fotos.Count >= 200) fotos.Clear(); fotos[url] = r; } } return r;   // las de antes las suelta el recolector: puede haber un Lienzo pintándolas
        }
        /// JPG, PNG, WebP…: las lee Windows. Se achican a 480 de ancho como mucho
        public static Image Leer(byte[] b, int tope = 480)
        {
            try { using (var m = new MemoryStream(b)) { var f = System.Windows.Media.Imaging.BitmapDecoder.Create(m, System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[0]; var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(f)); using (var o = new MemoryStream()) { e.Save(o); using (var i = Image.FromStream(o)) { double k = Math.Min(1, (double)tope / Math.Max(i.Width, i.Height)); return new Bitmap(i, Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k))); } } } } catch { return null; }
        }
    }

    /// guardar y leer una cosa en un .json de los datos del programa. Si no se puede leer, se aparta con .roto y se empieza de cero: no se pierde
    public static class Almacen
    {
        public static T Leer<T>(string nombre) where T : class, new() { var r = Lab.Ruta(nombre); try { if (File.Exists(r)) return Web.Js.Deserialize<T>(App.Leer(r)) ?? new T(); } catch (Exception ex) { App.Log(nombre, ex); try { File.Copy(r, r + ".roto", true); } catch { } } return new T(); }
        public static void Guardar(string nombre, object o) { var r = Lab.Ruta(nombre); try { Directory.CreateDirectory(Path.GetDirectoryName(r)); App.Escribir(r, new[] { Web.Js.Serialize(o) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log(nombre, ex); } }
        public static string Sha256(byte[] b) { using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); }
    }
}
