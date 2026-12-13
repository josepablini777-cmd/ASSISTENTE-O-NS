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
