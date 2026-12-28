// =====================================================================
//  ESTUDIO DE DOBLAJE, segunda parte: las páginas del cómic y el vídeo (28/12/2026).
//  Las páginas se copian (achicadas si son enormes) a doblaje\<id>\p-*.jpg. Cada frase guarda su página y su viñeta en partes de 1; sin viñeta propia, la de la frase de antes.
//  Viñetas: Busca las encuentra por los pasillos lisos que hay entre ellas (un clic la coge); si no, se marca un cuadro con el ratón.
//  Hacer: un .mp4 en Vídeos\Doblajes, con cada viñeta mientras dura su frase. Los fotogramas se pintan aquí y van a ffmpeg por la entrada, como en Enséñalo.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using WI = System.Windows.Media.Imaging;
using WM = System.Windows.Media;

namespace Exe
{
    public static partial class Doblaje
    {
        // ---------- las páginas ----------
        const int MAXPAG = 300; const double PIX = 16e6; static readonly string[] EXT = { ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif", ".avif", ".jfif" }; static int pagina; static double baja; static bool parar; static Process ff;
        static readonly Regex suya = new Regex(@"^p-[0-9a-f]{8}\.jpg$");
        static bool Mete(byte[] b, string sale)
        {
            try
            {
                WI.BitmapSource s; using (var m = new MemoryStream(b)) s = WI.BitmapDecoder.Create(m, WI.BitmapCreateOptions.IgnoreColorProfile, WI.BitmapCacheOption.OnLoad).Frames[0]; double k = Math.Min(1, Math.Sqrt(PIX / ((double)s.PixelWidth * s.PixelHeight))); if (Math.Min(s.PixelWidth, s.PixelHeight) < 16) return false; if (k < 1) s = new WI.TransformedBitmap(s, new WM.ScaleTransform(k, k));
                // lo transparente, en blanco: un .jpg lo dejaría negro
                s = new WI.FormatConvertedBitmap(s, WM.PixelFormats.Pbgra32, null, 0); int w = s.PixelWidth, h = s.PixelHeight; var p = new byte[w * h * 4]; s.CopyPixels(p, w * 4, 0); for (int i = 0; i < p.Length; i += 4) { int f = 255 - p[i + 3]; if (f > 0) { p[i] = (byte)Math.Min(255, p[i] + f); p[i + 1] = (byte)Math.Min(255, p[i + 1] + f); p[i + 2] = (byte)Math.Min(255, p[i + 2] + f); } }
                var e = new WI.JpegBitmapEncoder { QualityLevel = 94 }; e.Frames.Add(WI.BitmapFrame.Create(WI.BitmapSource.Create(w, h, 96, 96, WM.PixelFormats.Bgr32, null, p, w * 4))); using (var o2 = File.Create(sale)) e.Save(o2); return true;
            }
            catch (NotSupportedException) { return false; } /* no es una imagen */ catch (FileFormatException) { return false; } catch (Exception ex) { App.Log("doblaje: página", ex); return false; }
        }
        /// fotos sueltas, o un cómic entero en .cbz (que es un .zip de fotos). Entran por orden de nombre
        public static async Task Paginas(string[] rutas, bool ver = true)
        {
            if (o == null || haciendo != "") return; var ob = o; int mal_ = 0, antes = ob.Fotos.Count; try
            {
                foreach (var r in rutas.OrderBy(x => Path.GetFileName(x), new Natural()))
                {
                    var ex = Path.GetExtension(r).ToLowerInvariant(); if (EXT.Contains(ex)) { if (new FileInfo(r).Length > 80 << 20) { mal_++; continue; } await Una(() => File.ReadAllBytes(r)); }
                    else if (ex == ".cbz") { using (var z = ZipFile.OpenRead(r)) foreach (var en in z.Entries.Where(x => EXT.Contains(Path.GetExtension(x.Name).ToLowerInvariant()) && !x.FullName.Contains("__MACOSX")).OrderBy(x => x.FullName, new Natural())) { if (en.Length > 80 << 20) { mal_++; continue; } var q = en; await Una(() => { using (var s = q.Open()) using (var m = new MemoryStream()) { var tr = new byte[81920]; int n; while ((n = s.Read(tr, 0, tr.Length)) > 0) { m.Write(tr, 0, n); if (m.Length > 80 << 20) throw new InvalidDataException("página enorme"); } return m.ToArray(); } }); } }
                    else mal_++;
                }
            }
            finally { haciendo = ""; Guarda(); } if (ob.Fotos.Count > antes) { pagina = antes; baja = 0; if (ver) pag = "fotos"; } V.Di(ob.Fotos.Count == antes ? "Ahí no hay ninguna imagen que pueda abrir." : mal_ > 0 ? "Hay " + mal_ + " que no he podido abrir." : "", ob.Fotos.Count == antes); V.Construir();
            async Task Una(Func<byte[]> lee) { if (ob.Fotos.Count >= MAXPAG) return; haciendo = "Abriendo la página " + (ob.Fotos.Count + 1) + "…"; V.F?.Invalidate(); var n = "p-" + Nuevo() + ".jpg"; bool ok = await Task.Run(() => { try { Directory.CreateDirectory(Dir(ob)); return Mete(lee(), Path.Combine(Dir(ob), n)); } catch (Exception e) { App.Log("doblaje: página", e); return false; } }); if (ok) ob.Fotos.Add(n); else mal_++; }
        }
        /// «2.png» antes que «10.png»
        class Natural : IComparer<string> { public int Compare(string a, string b) { string N(string x) => Regex.Replace(x ?? "", @"\d+", m => m.Value.PadLeft(12, '0')); return string.Compare(N(a), N(b), StringComparison.CurrentCultureIgnoreCase); } }
        static void QuitaPagina() { if (pagina >= o.Fotos.Count) return; var n = o.Fotos[pagina]; o.Fotos.RemoveAt(pagina); foreach (var f in o.L.Where(x => x.Foto == n)) { f.Foto = ""; f.R = null; } pagina = Math.Max(0, Math.Min(pagina, o.Fotos.Count - 1)); Guarda(); if (suya.IsMatch(n)) try { File.Delete(Path.Combine(Dir(o), n)); } catch { } }

        static string abiertaDe = ""; static Bitmap abierta; static List<RectangleF> huecos = new List<RectangleF>(); static readonly Dictionary<string, Bitmap> minis = new Dictionary<string, Bitmap>();
        static Bitmap Abierta(string n) { if (n == abiertaDe && abierta != null) return abierta; Suelta(false); try { abierta = Carga(Path.Combine(Dir(o), n)); abiertaDe = n; huecos = Busca(abierta); } catch (Exception ex) { App.Log("doblaje: abrir página", ex); abierta = null; } return abierta; }
        static Bitmap Carga(string r) { using (var m = new MemoryStream(File.ReadAllBytes(r))) using (var i = Image.FromStream(m)) { var b = new Bitmap(i.Width, i.Height, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) g.DrawImage(i, 0, 0, i.Width, i.Height); return b; } }
        static void Suelta(bool todo = true) { abierta?.Dispose(); abierta = null; abiertaDe = ""; huecos = new List<RectangleF>(); if (todo) { foreach (var b in minis.Values) b?.Dispose(); minis.Clear(); } }
        /// qué se ve mientras se dice la frase i: la suya, o la de la última que tenga una
        public static (string n, RectangleF r)? Vineta(int i) { for (int k = i; k >= 0; k--) if (Tiene(o.L[k])) return (o.L[k].Foto, Cuadro(o.L[k])); var s = o.L.FirstOrDefault(Tiene); if (s != null) return (s.Foto, Cuadro(s)); return o.Fotos.Count > 0 ? (o.Fotos[0], new RectangleF(0, 0, 1, 1)) : ((string, RectangleF)?)null; }
        static bool Tiene(Frase f) => f.Foto != "" && o.Fotos.Contains(f.Foto); static RectangleF Cuadro(Frase f) { if (f.R == null || f.R.Length != 4) return new RectangleF(0, 0, 1, 1); float x = Math.Max(0, Math.Min(.99f, (float)f.R[0])), y = Math.Max(0, Math.Min(.99f, (float)f.R[1])); return new RectangleF(x, y, Math.Max(.005f, Math.Min(1 - x, (float)f.R[2])), Math.Max(.005f, Math.Min(1 - y, (float)f.R[3]))); }
        static Rectangle EnPixeles(RectangleF r, Size s) { int x = (int)(r.X * s.Width), y = (int)(r.Y * s.Height); return new Rectangle(x, y, Math.Max(2, Math.Min(s.Width - x, (int)Math.Round(r.Width * s.Width))), Math.Max(2, Math.Min(s.Height - y, (int)Math.Round(r.Height * s.Height)))); }
        static Bitmap Mini(int i, int w, int h) { var v = Vineta(i); if (v == null) return null; var k = v.Value.n + v.Value.r + w + "x" + h; if (minis.TryGetValue(k, out var b)) return b; var p = Abierta(v.Value.n); if (p == null) return null; if (minis.Count > 30) { foreach (var x in minis.Values) x?.Dispose(); minis.Clear(); } var c = EnPixeles(v.Value.r, p.Size); double e = Math.Min(w / (double)c.Width, h / (double)c.Height); return minis[k] = Trozo(p, c, Math.Max(1, (int)(c.Width * e)), Math.Max(1, (int)(c.Height * e))); }
        static Bitmap Trozo(Bitmap p, Rectangle c, int w, int h) { var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) using (var a = new ImageAttributes()) { a.SetWrapMode(WrapMode.TileFlipXY); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(p, new Rectangle(0, 0, w, h), c.X, c.Y, c.Width, c.Height, GraphicsUnit.Pixel, a); } return b; }

        // ---------- encontrar las viñetas ----------
        /// corta la página por las franjas lisas del color del borde: primero a lo ancho, luego a lo alto, y otra vez dentro de cada trozo
        public static List<RectangleF> Busca(Bitmap b)
        {
            double k = Math.Min(1, 700.0 / b.Width); if (b.Height * k > 9000) k = 9000.0 / b.Height; int w = Math.Max(8, (int)(b.Width * k)), h = Math.Max(8, (int)(b.Height * k)); var g = new byte[w * h]; using (var m = Trozo(b, new Rectangle(0, 0, b.Width, b.Height), w, h))
            {
                var d = m.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var p = new byte[w * h * 4]; Marshal.Copy(d.Scan0, p, 0, p.Length); m.UnlockBits(d); for (int i = 0; i < g.Length; i++) g[i] = (byte)((p[i * 4] * 29 + p[i * 4 + 1] * 150 + p[i * 4 + 2] * 77) >> 8);
            }
            var hi = new int[256]; for (int y = 0; y < h; y++) { hi[g[y * w + 1]]++; hi[g[y * w + w - 2]]++; } for (int x = 0; x < w; x++) { hi[g[w + x]]++; hi[g[(h - 2) * w + x]]++; } int fo = Enumerable.Range(0, 256).OrderByDescending(i => Enumerable.Range(Math.Max(0, i - 6), 13).Where(j => j < 256).Sum(j => hi[j])).First();
            bool Liso(int x, int y, int n, int paso) { int malos = 0, tope = Math.Max(0, n / 90); for (int i = 0, p = y * w + x; i < n; i++, p += paso) if (Math.Abs(g[p] - fo) > 26 && ++malos > tope) return false; return true; }
            var l = new List<RectangleF>(); int min = Math.Max(2, w / 160);
            void Corta(int x0, int y0, int x1, int y1, int hondo)
            {
                while (y0 < y1 && Liso(x0, y0, x1 - x0, 1)) y0++; while (y1 > y0 && Liso(x0, y1 - 1, x1 - x0, 1)) y1--; while (x0 < x1 && Liso(x0, y0, y1 - y0, w)) x0++; while (x1 > x0 && Liso(x1 - 1, y0, y1 - y0, w)) x1--; if (x1 - x0 < w * .08 || y1 - y0 < w * .06) return;
                List<(int, int)> Partes(int a, int c, Func<int, bool> li) { var r = new List<(int, int)>(); int ini = a, i = a; while (i < c) { if (!li(i)) { i++; continue; } int j = i; while (j < c && li(j)) j++; if (j - i >= min) { r.Add((ini, i)); ini = j; } i = j; } r.Add((ini, c)); return r; }
                if (hondo < 7) { var f = Partes(y0, y1, y => Liso(x0, y, x1 - x0, 1)); if (f.Count > 1) { foreach (var (a, c) in f) Corta(x0, a, x1, c, hondo + 1); return; } f = Partes(x0, x1, x => Liso(x, y0, y1 - y0, w)); if (f.Count > 1) { foreach (var (a, c) in f) Corta(a, y0, c, y1, hondo + 1); return; } }
                /* un pelín hacia dentro, sin el filo del pasillo */ if (x1 - x0 > 20 && y1 - y0 > 20 && hondo > 0) { x0++; y0++; x1--; y1--; } l.Add(new RectangleF(x0 / (float)w, y0 / (float)h, (x1 - x0) / (float)w, (y1 - y0) / (float)h));
            }
            Corta(0, 0, w, h, 0); return l;
        }

        // ---------- la pantalla de las viñetas ----------
        static void Pon(RectangleF r) { var f = o.L[o.Va]; f.Foto = o.Fotos[pagina]; f.R = new double[] { r.X, r.Y, r.Width, r.Height }; Guarda(); if (o.Va < o.L.Count - 1) o.Va++; else V.Di("Esa era la última frase. Ya puedes hacer el vídeo."); if (Tiene(o.L[o.Va]) && o.L[o.Va].Foto != o.Fotos[pagina]) { pagina = o.Fotos.IndexOf(o.L[o.Va].Foto); baja = 0; } V.Construir(); }
        static OpenFileDialog Abrir() => new OpenFileDialog { Multiselect = true, Title = "Las páginas del cómic", Filter = "Imágenes o cómic|*.cbz;" + string.Join(";", EXT.Select(e => "*" + e)) };
        static void Elegir() { using (var d = Abrir()) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Paginas(d.FileNames)); }
        static void Fotos_()
        {
            int w = V.Ancho - 24, y = 4; V.B("‹ VOLVER", 4, y, 100, 28, () => A("graba"), 8.5); V.B("AÑADIR PÁGINAS", 110, y, 140, 28, Elegir, 8.5, o.Fotos.Count == 0); if (o.Fotos.Count == 0) { y = V.Parrafo("Suelta aquí las páginas del cómic (o un .cbz entero).\n\nLuego pinchas la viñeta de cada frase: la verás mientras grabas y saldrá en el vídeo.", 6, 60, w, 12, Vista.Blanco); return; }
            pagina = Math.Max(0, Math.Min(o.Fotos.Count - 1, pagina)); int np = o.Fotos.Count; V.B("‹", 268, y, 34, 28, () => { pagina--; baja = 0; V.Construir(); }, 11, false, pagina == 0); V.T("Página " + (pagina + 1) + " de " + np, 308, y + 5, 118, 20, 10, Color.White, true); V.B("›", 428, y, 34, 28, () => { pagina++; baja = 0; V.Construir(); }, 11, false, pagina == np - 1); V.B(V.Pregunta("pagina") ? "¿SEGURO?" : "QUITAR", 466, y, 66, 28, () => { if (V.Seguro("pagina")) { QuitaPagina(); V.Construir(); } }, 8.5); V.B("HACER EL VÍDEO", w - 136, y, 140, 28, () => A("video"), 9, o.L.Any(Tiene)); y += 36;
            var f = o.L[o.Va]; V.B("‹", 4, y, 34, 40, () => Salta(-1), 12, false, o.Va == 0); V.B("›", w - 30, y, 34, 40, () => Salta(1), 12, false, o.Va == o.L.Count - 1); V.T("PINCHA LA VIÑETA DE ESTA FRASE  ·  " + (o.Va + 1) + " de " + o.L.Count + (Tiene(f) ? "  ·  ya tiene" : ""), 48, y, w - 90, 18, 9, Tiene(f) ? Vista.Verde : Vista.Gris, true); var tx = f.Quien + ": " + f.Texto; V.T(tx.Length > 82 ? tx.Substring(0, 80) + "…" : tx, 48, y + 19, w - 90, 22, 11.5, Color.White, true); y += 48;
            var b = Abierta(o.Fotos[pagina]); int ch = V.H - 92 - y - 30, cw = w; if (b == null) { V.T("No puedo abrir esta página.", 6, y, w, 20, 10, Vista.Ambar); return; } double k = Math.Min(cw / (double)b.Width, ch / (double)b.Height); bool larga = b.Height > b.Width * 2.2; if (larga) k = Math.Min(420.0 / b.Width, 1.5); double vw = b.Width * k, vh = b.Height * k, x0 = (cw - vw) / 2, tope = Math.Max(0, vh - ch); baja = Math.Max(0, Math.Min(tope, baja)); PointF? ini = null; PointF ra = new PointF(-1, -1); var de = new List<(RectangleF r, int i)>(); for (int i = 0; i < o.L.Count; i++) if (o.L[i].Foto == o.Fotos[pagina]) de.Add((Cuadro(o.L[i]), i));
            RectangleF Pt(RectangleF r) => new RectangleF((float)(x0 + r.X * vw), (float)(r.Y * vh - baja), (float)(r.Width * vw), (float)(r.Height * vh)); PointF Aqui(MouseEventArgs e) => new PointF((float)Math.Max(0, Math.Min(1, (e.X / App.K - x0) / vw)), (float)Math.Max(0, Math.Min(1, (e.Y / App.K + baja) / vh))); RectangleF Entre(PointF a, PointF c) => RectangleF.FromLTRB(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y), Math.Max(a.X, c.X), Math.Max(a.Y, c.Y)); RectangleF? Hueco(PointF p) { var q = huecos.Where(r => r.Contains(p)).ToList(); return q.Count > 0 ? q[0] : (RectangleF?)null; }
            Bitmap vista = null; Lienzo c = null; c = V.Pinta(4, y, cw, ch, g =>
            {
                float esc = g.Transform.Elements[0]; if (vista == null) vista = Trozo(b, new Rectangle(0, 0, b.Width, b.Height), Math.Max(1, (int)(vw * esc)), Math.Max(1, (int)(vh * esc))); g.DrawImage(vista, Pt(new RectangleF(0, 0, 1, 1))); g.SmoothingMode = SmoothingMode.AntiAlias;
                foreach (var gr in de.GroupBy(d => d.r)) { var r = Pt(gr.Key); bool es = gr.Any(d => d.i == o.Va); using (var p = new Pen(es ? Color.White : Tema.TC(255), es ? 3 : 2)) g.DrawRectangle(p, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2); var n = string.Join(", ", gr.Select(d => d.i + 1).Take(6)); using (var fu = G.FntP("Arial", 11, FontStyle.Bold)) { var z = g.MeasureString(n, fu); using (var q = new SolidBrush(es ? Color.White : Tema.TC(255))) g.FillRectangle(q, r.X, r.Y, z.Width + 6, 19); g.DrawString(n, fu, es ? Brushes.Black : (Tema.TC(255).GetBrightness() > .6 ? Brushes.Black : Brushes.White), r.X + 3, r.Y + 2); } }
                RectangleF? s = ini != null ? Entre(ini.Value, ra) : ra.X < 0 ? null : Hueco(ra); if (s != null) { var r = Pt(s.Value); using (var q = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(q, r); using (var p = new Pen(Color.White, 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
            });
            c.Cursor = Cursors.Cross; c.Disposed += (s, e) => vista?.Dispose(); c.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ini = ra = Aqui(e); c.Focus(); } }; c.MouseMove += (s, e) => { ra = Aqui(e); c.Invalidate(); }; c.MouseLeave += (s, e) => { if (ini == null) { ra = new PointF(-1, -1); c.Invalidate(); } };
            c.MouseUp += (s, e) => { if (ini == null || e.Button != MouseButtons.Left) return; var r = Entre(ini.Value, Aqui(e)); ini = null; bool cuadro = r.Width * vw > 14 && r.Height * vh > 14; var q = cuadro ? r : Hueco(Aqui(e)) ?? new RectangleF(0, 0, 1, 1); V.F.BeginInvoke((Action)(() => Pon(q))); };
            if (tope > 0) { c.MouseEnter += (s, e) => c.Focus(); c.MouseWheel += (s, e) => { baja = Math.Max(0, Math.Min(tope, baja - e.Delta * .8)); ra = Aqui(e); c.Invalidate(); }; } y += ch + 6;
            V.T((huecos.Count > 1 ? "He encontrado " + huecos.Count + " viñetas. Si una no va bien, arrastra y márcala tú." : "Arrastra para marcar la viñeta, o pincha para coger la página entera.") + (tope > 0 ? " Con la rueda bajas." : ""), 6, y, w, 18, 9.5, Vista.Gris);
        }
        static void Salta(int d) { o.Va = Math.Max(0, Math.Min(o.L.Count - 1, o.Va + d)); Guarda(); if (Tiene(o.L[o.Va])) { int p = o.Fotos.IndexOf(o.L[o.Va].Foto); if (p != pagina) baja = 0; pagina = p; } V.Construir(); }

        // ---------- el vídeo ----------
        public static bool Montando => ff != null; static double pct; public static string UltimoVideo = "";
        static Size Lado => o.DePie ? new Size(1080, 1920) : new Size(1920, 1080);
        static void Video_()
        {
            int w = V.Ancho - 24, y = 4; V.B("‹ VOLVER", 4, y, 100, 28, () => A("graba"), 8.5, false, haciendo != ""); V.B("LAS VIÑETAS", 110, y, 120, 28, () => A("fotos"), 8.5, false, haciendo != ""); int fa = o.L.Count(x => !Hecha(x)); if (fa > 0) V.T(fa == 1 ? "Falta una frase por grabar: no saldrá." : "Faltan " + fa + " frases por grabar: no saldrán.", 244, y + 5, w - 246, 20, 9.5, Vista.Ambar); y += 40;
            V.Fila(new[] { ("no", "TUMBADO"), ("si", "DE PIE (MÓVIL)") }, o.DePie ? "si" : "no", 4, y, 130, v => { o.DePie = v == "si"; Guarda(); }); V.Si("Subtítulos", o.Subs, 290, y - 1, 140, v => { o.Subs = v; Guarda(); V.Construir(); }); V.Si("Que se mueva un poco", o.Mueve, 450, y - 1, 220, v => { o.Mueve = v; Guarda(); }); y += 42;
            bool hm = o.Musica != "" && File.Exists(o.Musica); V.B("MÚSICA DE FONDO", 4, y, 150, 28, () => { using (var d = new OpenFileDialog { Title = "Música de fondo", Filter = "Música|" + string.Join(";", VentanaPanel.ExtAudio.Select(e => "*" + e)) }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) PonMusica(d.FileName); }, 8.5, false, haciendo != ""); if (hm) { var nm = Path.GetFileNameWithoutExtension(o.Musica); V.T(nm.Length > 34 ? nm.Substring(0, 33) + "…" : nm, 164, y + 5, 250, 20, 10, Color.White); V.Fila(new[] { ("0", "FLOJA"), ("1", "NORMAL"), ("2", "FUERTE") }, o.Fuerza.ToString(), w - 256, y, 68, f => { o.Fuerza = int.Parse(f); Guarda(); }); V.B("✖", w - 30, y, 34, 28, () => { o.Musica = ""; Guarda(); V.Construir(); }, 9); } else V.T(o.Musica != "" ? "Ya no encuentro esa canción." : "Baja sola cuando alguien habla. O suéltala aquí.", 164, y + 5, w - 166, 20, 9.5, Vista.Gris); y += 38;
            int al = V.H - 92 - y - 54; var L = Lado; double k = Math.Min(w / (double)L.Width, al / (double)L.Height); int pw = (int)(L.Width * k), ph = (int)(L.Height * k); Bitmap m = null; var c = V.Pinta(4 + (w - pw) / 2, y, pw, ph, g => { if (m == null) { m = new Bitmap(L.Width / 2, L.Height / 2, PixelFormat.Format32bppPArgb); using (var q = Graphics.FromImage(m)) { q.ScaleTransform(.5f, .5f); try { using (var e = new Escena(o.Va, L, o.Subs, Abierta)) using (var st = o.Subs ? Letrero(o.L[o.Va].Texto, L, e.Bajo) : null) { e.Pinta(q, 1, 0); if (st != null) q.DrawImage(st, 0, 0, L.Width, L.Height); } } catch (Exception ex) { App.Log("doblaje: muestra", ex); } } } g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(m, 0, 0, pw, ph); }); c.Disposed += (s, e) => m?.Dispose(); y += al + 8;
            if (ff != null || haciendo != "") { barra = V.Pinta(4, y, w - 140, 38, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 140, 38); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)((w - 140) * pct), 38); using (var f = G.FntP("Arial", 11, FontStyle.Bold)) g.DrawString("Haciendo el vídeo…  " + (pct * 100).ToString("0") + " %", f, Brushes.White, 10, 10); }); V.B("PARAR", w - 126, y, 130, 38, () => { parar = true; }, 10); }
            else { V.B("HACER EL VÍDEO", 4, y, 220, 38, () => V.Hacer(Hacer), 12, true, fa == o.L.Count); V.B("‹", 240, y, 38, 38, () => Salta(-1), 12, false, o.Va == 0); V.B("›", 284, y, 38, 38, () => Salta(1), 12, false, o.Va == o.L.Count - 1); if (UltimoVideo != "" && File.Exists(UltimoVideo)) V.B("VER EL ÚLTIMO", w - 156, y, 160, 38, () => Vista.Abrir(UltimoVideo), 9.5); }
        }
        static void PonMusica(string r) { o.Musica = r; Guarda(); V.Construir(); } static bool EsMusica(string r) => VentanaPanel.ExtAudio.Contains(Path.GetExtension(r).ToLowerInvariant());
        static Lienzo barra;
        /// una viñeta lista para el vídeo: el fondo (ella misma, borrosa y oscura) y el dibujo a su tamaño
        class Escena : IDisposable
        {
            public double A, B; readonly Bitmap fondo, dib; readonly Size L; readonly RectangleF sitio; public float Bajo => dib == null ? L.Height : sitio.Bottom; const float MAS = 1.05f;
            public Escena(int i, Size l, bool subs, Func<string, Bitmap> abre)
            {
                L = l; var v = Vineta(i); Bitmap p = v == null ? null : abre(v.Value.n); fondo = new Bitmap(l.Width, l.Height, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(fondo)) g.Clear(Color.FromArgb(14, 14, 18)); if (p == null) return; var c = EnPixeles(v.Value.r, p.Size);
                using (var ch = Trozo(p, c, 24, Math.Max(2, Math.Min(200, 24 * c.Height / c.Width)))) using (var g = Graphics.FromImage(fondo)) using (var at = new ImageAttributes()) { at.SetWrapMode(WrapMode.TileFlipXY); g.InterpolationMode = InterpolationMode.HighQualityBicubic; double e = Math.Max(l.Width / (double)ch.Width, l.Height / (double)ch.Height) * 1.15; int fw = (int)(ch.Width * e), fh = (int)(ch.Height * e); g.DrawImage(ch, new Rectangle((l.Width - fw) / 2, (l.Height - fh) / 2, fw, fh), 0, 0, ch.Width, ch.Height, GraphicsUnit.Pixel, at); using (var b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(b, 0, 0, l.Width, l.Height); }
                bool pie = l.Height > l.Width; double aw = l.Width * (pie ? .93 : .9), ah = l.Height * (pie ? (subs ? .72 : .88) : subs ? .78 : .9), k = Math.Min(aw / c.Width, ah / c.Height); float dw = (float)(c.Width * k), dh = (float)(c.Height * k), cy = l.Height * (subs ? pie ? .43f : .425f : .5f); sitio = new RectangleF((l.Width - dw) / 2, cy - dh / 2, dw, dh); dib = Trozo(p, c, Math.Max(2, (int)(dw * MAS)), Math.Max(2, (int)(dh * MAS)));
            }
            public void Pinta(Graphics g, float zoom, float dx) { g.DrawImage(fondo, dx, 0, L.Width, L.Height); if (dib == null) return; float w = sitio.Width * zoom, h = sitio.Height * zoom, x = sitio.X + dx - (w - sitio.Width) / 2, y = sitio.Y - (h - sitio.Height) / 2; using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(b, x + 8, y + 10, w, h); g.InterpolationMode = InterpolationMode.Bilinear; g.DrawImage(dib, x, y, w, h); }
            public void Dispose() { fondo?.Dispose(); dib?.Dispose(); }
        }
        /// el subtítulo, blanco con borde negro, en una capa transparente
        static Bitmap Letrero(string t, Size l, float bajo)
        {
            var b = new Bitmap(l.Width, l.Height, PixelFormat.Format32bppPArgb); bool pie = l.Height > l.Width; var r = new RectangleF(l.Width * .06f, l.Height * (pie ? .81f : .825f), l.Width * .88f, l.Height * (pie ? .13f : .155f)); /* de pie, pegado al dibujo aunque sea bajito */ if (pie) r.Y = Math.Min(r.Y, bajo + l.Height * .025f); using (var g = Graphics.FromImage(b)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) using (var fa = new FontFamily("Segoe UI"))
            {
                sf.FormatFlags &= ~StringFormatFlags.LineLimit; g.SmoothingMode = SmoothingMode.AntiAlias; float em = l.Width * (pie ? .058f : .03f); for (; em > 20; em -= 3) using (var f = new Font(fa, em, FontStyle.Bold, GraphicsUnit.Pixel)) if (g.MeasureString(t, f, new SizeF(r.Width, 9999), sf).Height <= r.Height) break; using (var p = new GraphicsPath()) { p.AddString(t, fa, (int)FontStyle.Bold, em, r, sf); using (var pe = new Pen(Color.Black, em * .2f) { LineJoin = LineJoin.Round }) g.DrawPath(pe, p); g.FillPath(Brushes.White, p); }
            } return b;
        }
        public static async Task Hacer()
        {
            if (haciendo != "" || ff != null || o == null) return; PararTodo(); parar = false; pct = 0; string wav = null, sal = null, tmp = null; bool bien = false; try
            {
                var (s, ts) = await Junto(0); if (ts.Count == 0) { V.Di("Graba antes alguna frase.", true); return; } haciendo = "Haciendo el vídeo…"; V.Construir(); const double PRE = .5, POST = 1; double dur = PRE + s.Length / 2.0 / HZ - HUECO + POST; var con = new short[(int)(PRE * HZ) * 2 + s.Length]; Array.Copy(s, 0, con, (int)(PRE * HZ) * 2, s.Length); wav = Path.Combine(Path.GetTempPath(), "exe-dob-" + Nuevo() + ".wav"); await Task.Run(() => Exe.Ultimo.Wav(wav, con));
                string raiz = Path.Combine(Lab.Prueba ? Path.GetTempPath() : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Doblajes"), nb = Movil.Limpio(o.Nombre); Directory.CreateDirectory(raiz); sal = Path.Combine(raiz, nb + ".mp4"); for (int i = 2; File.Exists(sal); i++) sal = Path.Combine(raiz, nb + " (" + i + ").mp4"); var reb = new Timer { Interval = 200 }; reb.Tick += (x, e) => { barra?.Invalidate(); }; reb.Start();
                Suelta(); var fs = ts.Select(x => (i: o.L.IndexOf(x.f), a: x.a + PRE, b: x.b + PRE)).ToList(); var tam = Lado; bool sb = o.Subs, mu = o.Mueve; string mus = o.Musica != "" && File.Exists(o.Musica) ? o.Musica : null; int fu = o.Fuerza; /* se hace aparte y se lleva acabado: si se corta la luz no queda medio vídeo en su carpeta */ tmp = Path.ChangeExtension(wav, ".mp4"); try { await Task.Run(() => Monta(fs, tam, dur, sb, mu, wav, mus, fu, tmp)); } finally { reb.Dispose(); Suelta(); } if (parar) { V.Di("Parado."); return; } haciendo = "Guardando…"; await Task.Run(() => File.Move(tmp, sal)); bien = true; UltimoVideo = sal; V.Di("¡Hecho! Está en Vídeos, carpeta «Doblajes»."); Vista.Abrir(sal);
            }
            finally { haciendo = ""; ff = null; try { if (wav != null) File.Delete(wav); if (!bien && tmp != null) File.Delete(tmp); } catch { } V.Construir(); }
        }
        static void Monta(List<(int i, double a, double b)> fs, Size t, double dur, bool subs, bool mueve, string wav, string mus, int fuerza, string sal)
        {
            // frases seguidas en la misma viñeta = una sola escena
            var es = new List<(int i, double a, double b)>(); for (int k = 0; k < fs.Count; k++) { double a = k == 0 ? 0 : (fs[k - 1].b + fs[k].a) / 2; if (k > 0 && Equals(Vineta(fs[k].i), Vineta(es[es.Count - 1].i))) continue; if (es.Count > 0) { var u = es[es.Count - 1]; es[es.Count - 1] = (u.i, u.a, a); } es.Add((fs[k].i, a, dur)); }
            string N(double x) => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); var arg = $"-y -hide_banner -loglevel error -f rawvideo -pix_fmt bgra -s {t.Width}x{t.Height} -r 30 -i - -i \"{wav}\" " + (mus == null ? "-map 0:v -map 1:a -af \"apad,alimiter=limit=0.84:level=disabled\"" : $"-stream_loop -1 -i \"{mus}\" -filter_complex \"[1:a]apad,asplit[v][k];[2:a]loudnorm=I={new[] { -34, -28, -22 }[Math.Max(0, Math.Min(2, fuerza))]}:TP=-6,aresample=48000,aformat=channel_layouts=stereo[m];[m][k]sidechaincompress=threshold=0.02:ratio=5:attack=20:release=450[d];[v][d]amix=2:normalize=0,afade=t=in:d=0.4,afade=t=out:st={N(dur - 1.2)}:d=1.2,alimiter=limit=0.84:level=disabled[a]\" -map 0:v -map \"[a]\"") + $" -c:a aac -b:a 192k -vf \"scale=out_color_matrix=bt709:out_range=tv,format=yuv420p\" -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:v libx264 -preset veryfast -crf 19 -t {N(dur)} -movflags +faststart \"{sal}\"";
            using (var q = ff = Process.Start(new ProcessStartInfo(Motor.Ff, arg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true }))
            {
                var err = q.StandardError.ReadToEndAsync(); int n = (int)Math.Round(dur * 30), va = 0, li = -2; const double PASO = .34; var m = new byte[t.Width * t.Height * 4]; Escena ya = null, otra = null; Bitmap letra = null; bool igual = false; /* sus propias páginas: la ventana usa las suyas en otro hilo */ string de = ""; Bitmap pg = null; Bitmap Pg(string x) { if (x == de) return pg; pg?.Dispose(); de = x; return pg = File.Exists(Path.Combine(Dir(o), x)) ? Carga(Path.Combine(Dir(o), x)) : null; } try
                {
                    ya = new Escena(es[0].i, t, subs, Pg); using (var b = new Bitmap(t.Width, t.Height, PixelFormat.Format32bppPArgb)) for (int k = 0; k < n && !parar; k++)
                    {
                        double s = k / 30.0; if (va + 1 < es.Count && s >= es[va + 1].a - PASO / 2 && otra == null) otra = new Escena(es[va + 1].i, t, subs, Pg); if (otra != null && s >= es[va + 1].a + PASO / 2) { ya.Dispose(); ya = otra; otra = null; va++; igual = false; }
                        int l = subs ? fs.FindIndex(f => s >= f.a - .05 && s <= f.b + .12) : -1; if (l != li) { letra?.Dispose(); letra = l < 0 ? null : Letrero(o.L[fs[l].i].Texto, t, (otra ?? ya).Bajo); li = l; igual = false; }
                        if (!igual)
                        {
                            float Z(int e) => !mueve ? 1 : 1 + .05f * (float)Math.Max(0, Math.Min(1, (s - es[e].a + PASO / 2) / Math.Max(2.5, es[e].b - es[e].a + PASO))); using (var g = Graphics.FromImage(b)) { if (otra == null) ya.Pinta(g, Z(va), 0); else { double x = Math.Max(0, Math.Min(1, (s - es[va + 1].a + PASO / 2) / PASO)); x = x * x * (3 - 2 * x); ya.Pinta(g, Z(va), (float)Math.Round(-x * t.Width)); otra.Pinta(g, Z(va + 1), (float)Math.Round((1 - x) * t.Width)); } if (letra != null) g.DrawImage(letra, 0, 0, t.Width, t.Height); }
                            var d = b.LockBits(new Rectangle(Point.Empty, t), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(d.Scan0, m, 0, m.Length); b.UnlockBits(d); igual = !mueve && otra == null;
                        }
                        q.StandardInput.BaseStream.Write(m, 0, m.Length); pct = (k + 1.0) / n;
                    }
                    q.StandardInput.Close(); if (parar) return; if (!q.WaitForExit(120000)) throw new Exception("ffmpeg no acaba"); if (q.ExitCode != 0) throw new Exception("ffmpeg " + q.ExitCode + ": " + err.Result);
                }
                catch (IOException) when (q.HasExited || q.WaitForExit(2000)) { throw new Exception("ffmpeg " + q.ExitCode + ": " + err.Result); }
                finally { ya?.Dispose(); otra?.Dispose(); letra?.Dispose(); pg?.Dispose(); try { if (!q.HasExited) { q.Kill(); q.WaitForExit(3000); } } catch { } }
            }
        }
    }
}
