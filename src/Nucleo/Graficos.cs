// Fuentes, colores, imágenes y escalado (lo que en c00lgui eran Fnt, FntP, Familia, C, Escalar, Cargar-Img, Doble-Buffer).
// ESCALADO: todo se diseña a tamaño base y se escala una vez. Fnt = fuente ya escalada (controles);
// FntP = fuente a tamaño base (para dibujar dentro de un Paint que hace g.ScaleTransform(K, K)).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe
{
    public static class G
    {
        static readonly PrivateFontCollection pfc = new PrivateFontCollection();
        static readonly Dictionary<string, FontFamily> privadas = new Dictionary<string, FontFamily>();
        static readonly Dictionary<string, FontFamily> cache = new Dictionary<string, FontFamily>();

        // fuentes que vienen con las skins (las de Mewgenics)
        public static void CargarFuentes()
        {
            foreach (var ttf in new[] { @"skins\kaijus\edmund.ttf", @"skins\kaijus\tika.ttf" })
            {
                var r = App.Ruta(ttf); if (File.Exists(r)) try { pfc.AddFontFile(r); } catch { }
            }
            foreach (var f in pfc.Families) { privadas[f.Name] = f; privadas[f.Name.Replace(" Regular", "")] = f; }
        }
        public static bool EsPrivada(string n) => n != null && privadas.ContainsKey(n);
        public static FontFamily Familia(string n)
        {
            if (n == null) return FontFamily.GenericSansSerif;
            if (privadas.TryGetValue(n, out var p)) return p;
            if (cache.TryGetValue(n, out var c)) return c;
            try { c = new FontFamily(n); } catch { c = FontFamily.GenericSansSerif; }
            return cache[n] = c;
        }
        // tamaños en puntos, como en c00lgui (pt * 96 / 72 px)
        public static Font Fnt(string fam, double pt, FontStyle st = FontStyle.Regular) => new Font(Familia(fam), (float)(pt * 96 / 72 * App.K), st, GraphicsUnit.Pixel);
        public static Font FntP(string fam, double pt, FontStyle st = FontStyle.Regular) => new Font(Familia(fam), (float)(pt * 96 / 72), st, GraphicsUnit.Pixel);

        // ---- letras que caben: cada fuente mide distinto (Comic Sans es más alta, Arial Black más ancha) ----
        static readonly Graphics medidor = Graphics.FromImage(new Bitmap(1, 1));
        /// ¿cabe el texto en w x h (píxeles de pantalla) sin cortar líneas ni partir palabras? Mide como pinta DrawString.
        public static bool Cabe(string t, Font f, float w, float h)
        {
            if (string.IsNullOrEmpty(t)) return true;
            if (medidor.MeasureString(t, f, new SizeF(w, 100000)).Height > h) return false;
            foreach (var p in t.Split(' ', '\n')) if (p.Length > 0 && medidor.MeasureString(p, f).Width > w) return false;
            return true;
        }
        /// la misma fuente, más pequeña (de medio en medio píxel) solo si hace falta para que quepa
        public static Font Encajar(string t, Font f, float w, float h)
        {
            if (Cabe(t, f, w, h)) return f;
            float min = 6 * 96f / 72 * App.K; Font r = f;
            for (float s = f.Size - 0.5f; ; s -= 0.5f)
            {
                if (r != f) r.Dispose();
                r = new Font(f.FontFamily, Math.Max(s, min), f.Style, f.Unit);
                if (s <= min || Cabe(t, r, w, h)) return r;
            }
        }

        public static Color C(int r, int g, int b) => Color.FromArgb(r, g, b);
        public static Color C(int a, int r, int g, int b) => Color.FromArgb(a, r, g, b);

        public static void Escalar(Control c) => c.Scale(new SizeF(App.K, App.K));
        public static int Z(double v) => (int)Math.Round(v * App.K);

        public static void DobleBuffer(Control c) =>
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(c, true, null);

        // imagen de la carpeta del programa (null si no está). FromFile deja el archivo abierto: igual que en c00lgui.
        public static Image Img(string rel)
        {
            if (string.IsNullOrEmpty(rel)) return null;
            var r = App.Ruta(rel);
            try { return File.Exists(r) ? Image.FromFile(r) : null; } catch { return null; }
        }

        public static GraphicsPath RutaRedonda(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            p.AddArc(x, y, r, r, 180, 90); p.AddArc(x + w - r, y, r, r, 270, 90);
            p.AddArc(x + w - r, y + h - r, r, r, 0, 90); p.AddArc(x, y + h - r, r, r, 90, 90);
            p.CloseFigure(); return p;
        }

        // texto con contorno negro (daños, carteles): como Texto-Contorno
        public static void TextoContorno(Graphics g, string txt, string fuente, float tam, float x, float y, Color color, float grosor, int alfa = 255)
        {
            using (var path = new GraphicsPath())
            {
                path.AddString(txt, Familia(fuente), 0, tam, new PointF(x, y), StringFormat.GenericDefault);
                using (var pen = new Pen(Color.FromArgb(alfa, 0, 0, 0), grosor) { LineJoin = LineJoin.Round })
                using (var br = new SolidBrush(Color.FromArgb(alfa, color.R, color.G, color.B)))
                { g.DrawPath(pen, path); g.FillPath(br, path); }
            }
        }

        // fotogramas de un GIF y su duración (ms)
        public static (int n, int[] del) GifInfo(Image img)
        {
            try
            {
                var dim = new FrameDimension(img.FrameDimensionsList[0]);
                int n = img.GetFrameCount(dim);
                if (n <= 1) return (1, new[] { 100 });
                var pi = img.GetPropertyItem(0x5100); var del = new int[n];
                for (int i = 0; i < n; i++) { int d = BitConverter.ToInt32(pi.Value, i * 4) * 10; del[i] = d < 20 ? 100 : d; }
                return (n, del);
            }
            catch { return (1, new[] { 100 }); }
        }

        // Gif-Frame: pone el fotograma que toca en el milisegundo ms (en bucle)
        public static void GifFrame(Image img, (int n, int[] del) info, int ms)
        {
            if (img == null || info.n <= 1) return;
            int tot = 0; foreach (var d in info.del) tot += d;
            int t = ((ms % tot) + tot) % tot, i = 0;
            while (i < info.n - 1 && t >= info.del[i]) { t -= info.del[i]; i++; }
            img.SelectActiveFrame(new FrameDimension(img.FrameDimensionsList[0]), i);
        }

        // Imagen-Cubrir: la imagen llena el rectángulo recortando lo que sobre (ax, ay = 0..1 de dónde se recorta)
        public static void ImagenCubrir(Graphics g, Image img, float x, float y, float w, float h, float ax = 0.5f, float ay = 0.5f)
        {
            if (img == null || Reducida(g, img, null, x, y, w, h, ax, ay)) return;
            float s = Math.Max(w / img.Width, h / img.Height), sw = w / s, sh = h / s;
            g.DrawImage(img, new RectangleF(x, y, w, h), new RectangleF((img.Width - sw) * ax, (img.Height - sh) * ay, sw, sh), GraphicsUnit.Pixel);
        }
        public static void ImagenCubrir(Graphics g, string rel, float x, float y, float w, float h, float ax = 0.5f, float ay = 0.5f)
        {
            if (string.IsNullOrEmpty(rel) || Reducida(g, null, rel, x, y, w, h, ax, ay)) return;
            using (var img = Img(rel)) if (img != null) { float s = Math.Max(w / img.Width, h / img.Height), sw = w / s, sh = h / s; g.DrawImage(img, new RectangleF(x, y, w, h), new RectangleF((img.Width - sw) * ax, (img.Height - sh) * ay, sw, sh), GraphicsUnit.Pixel); }
        }

        // Las fotos de fondo ya reducidas (24/12/2026). Reducir una foto de 1280x720 cuesta unos 20 ms y se hacía en CADA repintado
        // (y 7 skins además la leían del disco cada vez). La segunda vez que se pide igual, se guarda reducida; luego cuesta menos de 1 ms.
        // Solo las 6 últimas; los GIF no, porque cambian de cuadro.
        class Hecha { public WeakReference De; public string Rel; public float X, Y, W, H, Ax, Ay; public Bitmap B; }
        [ThreadStatic] static List<Hecha> hechas;
        static bool Reducida(Graphics g, Image img, string rel, float x, float y, float w, float h, float ax, float ay)
        {
            float[] m; using (var t = g.Transform) m = t.Elements;
            if (m[1] != 0 || m[2] != 0 || m[0] <= 0 || m[3] <= 0) return false;   // girada: a la manera de siempre
            float X = x * m[0] + m[4], Y = y * m[3] + m[5], W = w * m[0], H = h * m[3];
            int px = (int)Math.Floor(X + 0.001f), py = (int)Math.Floor(Y + 0.001f); float fx = Math.Max(0, X - px), fy = Math.Max(0, Y - py);
            if (fx < 0.01f) fx = 0; if (fy < 0.01f) fy = 0;
            int bw = (int)Math.Ceiling(fx + W - 0.01f), bh = (int)Math.Ceiling(fy + H - 0.01f);
            if (bw < 1 || bh < 1 || bw > 4000 || bh > 4000) return false;
            bool Igual(float a, float b) => Math.Abs(a - b) < 0.02f;
            hechas ??= new List<Hecha>();
            var e = hechas.Find(q => (rel != null ? q.Rel == rel : q.De != null && ReferenceEquals(q.De.Target, img)) && Igual(q.X, fx) && Igual(q.Y, fy) && Igual(q.W, W) && Igual(q.H, H) && q.Ax == ax && q.Ay == ay);
            if (e == null)
            {
                if (img != null && img.RawFormat.Guid == ImageFormat.Gif.Guid) return false;
                hechas.Insert(0, new Hecha { De = img == null ? null : new WeakReference(img), Rel = rel, X = fx, Y = fy, W = W, H = H, Ax = ax, Ay = ay });
                while (hechas.Count > 6) { hechas[6].B?.Dispose(); hechas.RemoveAt(6); }
                return false;
            }
            if (hechas[0] != e) { hechas.Remove(e); hechas.Insert(0, e); }
            if (e.B == null)
            {
                var im = img ?? Img(rel); if (im == null) return true;
                try
                {
                    if (im.RawFormat.Guid == ImageFormat.Gif.Guid) return false;
                    var b = new Bitmap(bw, bh, PixelFormat.Format32bppPArgb);
                    float s = Math.Max(W / im.Width, H / im.Height), sw = W / s, sh = H / s, ox = (im.Width - sw) * ax, oy = (im.Height - sh) * ay;
                    using (var gb = Graphics.FromImage(b)) using (var at = new ImageAttributes())
                    {
                        gb.InterpolationMode = InterpolationMode.HighQualityBicubic; gb.PixelOffsetMode = PixelOffsetMode.HighQuality; at.SetWrapMode(WrapMode.TileFlipXY);
                        gb.DrawImage(im, new[] { new PointF(fx, fy), new PointF(fx + W, fy), new PointF(fx, fy + H) }, new RectangleF(ox, oy, sw, sh), GraphicsUnit.Pixel, at);
                    }
                    e.B = b;
                }
                finally { if (img == null) im.Dispose(); }
            }
            var st = g.Save();
            try { g.ResetTransform(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(e.B, new Rectangle(px, py, bw, bh), 0, 0, bw, bh, GraphicsUnit.Pixel); }
            finally { g.Restore(st); }
            return true;
        }

        // Dibujar-Cubriendo: la imagen cubre W×H con zoom z alrededor del punto (fx, fy); devuelve escala y posición
        public static (float S, float X, float Y) DibujarCubriendo(Graphics g, Image img, float W, float H, float z = 1f, float fx = 0.5f, float fy = 0.5f)
        {
            float s0 = Math.Max(W / img.Width, H / img.Height), s = s0 * z;
            float px = (W - img.Width * s0) / 2 + fx * img.Width * s0, py = (H - img.Height * s0) / 2 + fy * img.Height * s0;
            float x = px - fx * img.Width * s, y = py - fy * img.Height * s;
            g.DrawImage(img, x, y, img.Width * s, img.Height * s);
            return (s, x, y);
        }

        // Degradado: rectángulo con degradado lineal (ang en grados, como LinearGradientBrush)
        public static void Degradado(Graphics g, float x, float y, float w, float h, Color c1, Color c2, float ang)
        {
            if (w <= 0 || h <= 0) return;
            using (var br = new LinearGradientBrush(new RectangleF(x, y, w, h), c1, c2, ang) { WrapMode = WrapMode.TileFlipXY }) g.FillRectangle(br, x, y, w, h);
        }

        // Texto-Color: texto con relleno y borde de colores (tam en píxeles, como GraphicsPath.AddString)
        public static void TextoColor(Graphics g, string txt, string fuente, float tam, float x, float y, Color relleno, Color borde, float grosor)
        {
            using (var path = new GraphicsPath())
            using (var pen = new Pen(borde, grosor) { LineJoin = LineJoin.Round })
            using (var br = new SolidBrush(relleno))
            {
                path.AddString(txt, Familia(fuente), 0, tam, new PointF(x, y), StringFormat.GenericDefault);
                g.DrawPath(pen, path); g.FillPath(br, path);
            }
        }

        // Ancho-Texto: ancho del texto dibujado con TextoColor / TextoContorno
        public static float AnchoTexto(string txt, string fuente, float tam)
        {
            using (var path = new GraphicsPath())
            {
                path.AddString(txt, Familia(fuente), 0, tam, new PointF(0, 0), StringFormat.GenericDefault);
                return path.GetBounds().Right;
            }
        }

        // Yt-Pastilla: píldora redondeada con texto centrado (botones de las intros y HUD)
        public static void YtPastilla(Graphics g, float x, float y, float w, float h, Color fondo, string texto, Color colTexto, float tam)
        {
            using (var r = RutaRedonda(x, y, w, h, h / 2)) using (var br = new SolidBrush(fondo)) g.FillPath(br, r);
            if (string.IsNullOrEmpty(texto)) return;
            using (var f = FntP("Segoe UI Symbol", tam, FontStyle.Bold)) using (var bt = new SolidBrush(colTexto))
            {
                var tw = g.MeasureString(texto, f).Width;
                g.DrawString(texto, f, bt, x + w / 2 - tw / 2, y + h / 2 - f.Height / 2);
            }
        }

        // una tira horizontal de fotogramas (PNG) -> fotogramas sueltos
        public static Bitmap[] CortarTira(string rel, int n, int[] orden = null)
        {
            var t = Img(rel); if (t == null) return null;
            int w = t.Width / n, h = t.Height;
            orden ??= Enumerable.Range(0, n).ToArray();
            var res = new Bitmap[orden.Length];
            for (int k = 0; k < orden.Length; k++)
            {
                var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(b)) g.DrawImage(t, new Rectangle(0, 0, w, h), orden[k] * w, 0, w, h, GraphicsUnit.Pixel);
                res[k] = b;
            }
            t.Dispose(); return res;
        }
    }
}
