// Saca del videoclip «Top 10 Things To Do Before You Die» (YonKaGor) las piezas de la página HowTo de SeaDrive -> skins\seadrive\howto\.
// Uso: RecortarHowTo.exe <carpeta con los fotogramas de 1920x1080> <carpeta de salida>. Los fotogramas (segundo del vídeo): t0.30, t6.0, t173, a2 (10), a5 (165.5), a7 (39.5), a8 (111.5),
// m\<seg> (10, 30, 64.5, 100.5, 109.5, 156.5) y n\02 (40.2), n\04 (75), n\05 (111.9), n\10 (120.6), n\16 (129.5), n\18 (134.6).
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO; using System.Linq; using System.Collections.Generic;
namespace Exe.Pruebas
{
    public static class RecortarHowTo
    {
        static string E, S;
        static Bitmap F(string n) { using (var i = new Bitmap(Path.Combine(E, n + ".png"))) return i.Clone(new Rectangle(0, 0, i.Width, i.Height), PixelFormat.Format32bppArgb); }
        static void Png(Bitmap b, string n) { b.Save(Path.Combine(S, n + ".png"), ImageFormat.Png); Console.WriteLine($"{n} {b.Width}x{b.Height}"); }
        static void Jpg(string f, Rectangle r, string n)
        {
            using (var s = F(f)) { float k = Math.Min(1, 820f / r.Width); using (var b = new Bitmap((int)(r.Width * k), (int)(r.Height * k))) { using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(s, new Rectangle(0, 0, b.Width, b.Height), r, GraphicsUnit.Pixel); }
                var p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L); b.Save(Path.Combine(S, n + ".jpg"), ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg"), p); Console.WriteLine($"{n} {b.Width}x{b.Height}"); } }
        }
        static double Dist(Color a, Color b) => Math.Sqrt((a.R - b.R) * (a.R - b.R) + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B));
        // color sobre fondo -> transparencia
        static Bitmap Alfa(Bitmap s, Rectangle r, Color fondo, Func<int, int, Color> tinta)
        {
            var o = new Bitmap(r.Width, r.Height); for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++) { var t = tinta(x, y); double a = Dist(s.GetPixel(r.X + x, r.Y + y), fondo) / Dist(t, fondo); a = (Math.Min(1, a) - 0.12) / 0.88; if (a > 0) o.SetPixel(x, y, Color.FromArgb((int)(a * 255), t)); }
            return o;
        }
        static Bitmap Pez(Bitmap s, Rectangle r)
        {
            var b = s.Clone(r, PixelFormat.Format32bppArgb); var q = new Queue<Point>(); var v = new bool[r.Width, r.Height]; void M(int x, int y) { if (x < 0 || y < 0 || x >= r.Width || y >= r.Height || v[x, y]) return; v[x, y] = true; if (b.GetPixel(x, y).GetBrightness() > 0.62) q.Enqueue(new Point(x, y)); }
            for (int x = 0; x < r.Width; x++) { M(x, 0); M(x, r.Height - 1); } for (int y = 0; y < r.Height; y++) { M(0, y); M(r.Width - 1, y); }
            while (q.Count > 0) { var p = q.Dequeue(); b.SetPixel(p.X, p.Y, Color.Transparent); M(p.X + 1, p.Y); M(p.X - 1, p.Y); M(p.X, p.Y + 1); M(p.X, p.Y - 1); }
            // el borde mezclado con el blanco: del color del contorno
            for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++) { var c = b.GetPixel(x, y); if (c.A == 0) continue; bool orilla = x == 0 || y == 0 || x == r.Width - 1 || y == r.Height - 1 || b.GetPixel(x - 1, y).A == 0 || b.GetPixel(x + 1, y).A == 0 || b.GetPixel(x, y - 1).A == 0 || b.GetPixel(x, y + 1).A == 0; if (orilla && c.GetBrightness() > 0.3) b.SetPixel(x, y, Color.FromArgb(60, 50, 72)); }
            return b;
        }
        static int Centro(Bitmap s, int x0, int x1, int y0, int y1) { int a = -1, b = -1; for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { var c = s.GetPixel(x, y); if (c.R < 225 && c.G > 200) { if (a < 0) a = y; b = y; break; } } return (a + b) / 2; }
        static void Main(string[] a)
        {
            E = a[0]; S = a[1]; Directory.CreateDirectory(S);
            var osc = Color.FromArgb(63, 79, 53); using (var s = F("a5"))
            {
                var ver = s.GetPixel(960, 20); Console.WriteLine("verde " + ver + " fondo " + s.GetPixel(230, 420) + " icono " + s.GetPixel(22, 520));
                using (var l = Alfa(s, new Rectangle(32, 36, 242, 66), ver, (x, y) => x < 158 ? osc : Color.White)) Png(l, "logo");
                var red = new Rectangle(30, 1008, 268, 48); using (var o = new Bitmap(red.Width, red.Height)) { using (var g = Graphics.FromImage(o)) { g.SmoothingMode = SmoothingMode.AntiAlias; using (var t = new TextureBrush(s)) { t.TranslateTransform(-red.X, -red.Y); foreach (var cx in new[] { 55f, 109.5f, 164, 218.5f, 273 }) g.FillEllipse(t, cx - red.X - 21.5f, 1032.5f - red.Y - 21.5f, 43, 43); } } Png(o, "redes"); }
                using (var z = F("t173"))
                {
                    // dos filas de cada fotograma: correo + marcador, y fotos + disquete
                    int c0 = Centro(s, 320, 500, 165, 420), c1 = Centro(s, 10, 170, 430, 700), z1 = Centro(z, 10, 170, 165, 400), z2 = Centro(z, 310, 515, z1 + 130, z1 + 390), z3 = Centro(z, 10, 200, z2 + 130, z2 + 390); Console.WriteLine($"filas {c0} {c1} | {z1} {z2} {z3}");
                    int paso = c1 - c0, h = z2 - z1; var ic = Color.FromArgb(206, 237, 192); var fo = Color.FromArgb(252, 254, 247); int per = 1159; long mejor = long.MaxValue; for (int p = 1150; p < 1170; p++) { long d = 0; for (int y = 170; y < 910; y += 5) for (int x = 0; x < 700; x += 3) d += Math.Abs(s.GetPixel(x, y).R - s.GetPixel(x + p, y).R); if (d < mejor) { mejor = d; per = p; } }
                    Console.WriteLine($"paso {paso} {h} periodo {per}"); var t = new Bitmap(per, 4 * h);
                    using (var g = Graphics.FromImage(t)) { int m = h / 2; void Fila(Bitmap b, int c, int n) { using (var q = Alfa(b, new Rectangle(0, c - m, per, h), fo, (x, y) => ic)) g.DrawImage(q, new Rectangle(0, n * h, per, h)); } Fila(s, Math.Max(c0, 160 + m), 0); Fila(s, c1, 1); Fila(z, z2, 2); Fila(z, z3, 3); }
                    Png(t, "patron");
                }
            }
            using (var s = F("t0.30")) using (var b = s.Clone(new Rectangle(440, 0, 780, 480), PixelFormat.Format24bppRgb)) Png(b, "verde"); using (var s = F("t6.0")) using (var b = s.Clone(new Rectangle(170, 290, 1000, 760), PixelFormat.Format24bppRgb)) Png(b, "crema");
            using (var s = F("a2")) { using (var b = Pez(s, new Rectangle(1646, 648, 150, 74))) Png(b, "pez1"); using (var b = Pez(s, new Rectangle(1282, 796, 162, 84))) Png(b, "pez2"); }
            var pan = new Rectangle(201, 289, 911, 680);
            Jpg("m/10", pan, "adios"); Jpg("m/30", pan, "donar"); Jpg("a7", pan, "cartera"); Jpg("m/64.5", pan, "facturas"); Jpg("m/100.5", pan, "sofa"); Jpg("m/109.5", pan, "papeleo"); Jpg("n/04", new Rectangle(474, 198, 964, 720), "mirada");
            Jpg("a8", new Rectangle(171, 269, 746, 768), "pukis"); Jpg("n/02", new Rectangle(66, 264, 1136, 610), "spam"); Jpg("n/05", new Rectangle(670, 68, 1184, 632), "owo");
            Jpg("n/10", new Rectangle(700, 0, 1080, 570), "risa"); Jpg("n/16", new Rectangle(560, 36, 1290, 500), "lupa"); Jpg("n/18", new Rectangle(50, 50, 830, 690), "patitas"); Jpg("m/156.5", new Rectangle(330, 40, 1290, 900), "encoger");
        }
    }
}
