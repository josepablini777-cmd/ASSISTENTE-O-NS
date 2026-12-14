// Funciones de intro compartidas (c00lgui): Proelium-Pintar y Proelium-Soltar. Otros agentes añaden aquí con Edit pequeños.
using System;
using System.Drawing;

namespace Exe
{
    public static partial class Intros
    {
        /// IDisposable a partir de una accion (para P.IRecursos)
        public sealed class Lib : IDisposable { readonly Action a; public Lib(Action a) { this.a = a; } public void Dispose() { a(); } }
        // PROELIUM FATALE: vídeo de 3,9 s (117 fotogramas JPG a 30 fps en skins\proelium\fotos)
        public const int ProeliumFotos = 117, ProeliumFps = 30, ProeliumMs = 3900;
        static Image pfImg; static int pfIdx = -1;
        public static void ProeliumPintar(Graphics g, int W, int H, int ms)
        {
            int idx = Math.Max(0, Math.Min(ProeliumFotos - 1, (int)Math.Floor(ms * ProeliumFps / 1000.0)));
            if (idx != pfIdx)
            {
                var nueva = G.Img("skins\\proelium\\fotos\\" + (idx + 1).ToString("000") + ".jpg");
                if (nueva != null) { pfImg?.Dispose(); pfImg = nueva; pfIdx = idx; }
            }
            g.Clear(Color.Black);
            if (pfImg != null) G.DibujarCubriendo(g, pfImg, W, H, 1f, 0.5f, 0.5f);
        }
        public static void ProeliumSoltar() { pfImg?.Dispose(); pfImg = null; pfIdx = -1; }

        // Sx-Flecha / Sx-Circulo / Sx-Sirena (usadas por las intros de Silix y Mathew)
        public static void SxFlecha(Graphics g, double px, double py, double ang, double lar, double esc)
        {
            double vx = Math.Cos(ang), vy = Math.Sin(ang), nx = -vy, ny = vx;
            double anc = 6.5 * esc, pun = 19 * esc; lar = lar * esc;
            double bx = px + vx * pun, by = py + vy * pun, ex = px + vx * lar, ey = py + vy * lar;
            var fl = new[] {
                new PointF((float)px, (float)py),
                new PointF((float)(bx + nx * anc * 2.2), (float)(by + ny * anc * 2.2)),
                new PointF((float)(bx + nx * anc), (float)(by + ny * anc)),
                new PointF((float)(ex + nx * anc), (float)(ey + ny * anc)),
                new PointF((float)(ex - nx * anc), (float)(ey - ny * anc)),
                new PointF((float)(bx - nx * anc), (float)(by - ny * anc)),
                new PointF((float)(bx - nx * anc * 2.2), (float)(by - ny * anc * 2.2)) };
            using (var b = new SolidBrush(G.C(235, 20, 20))) g.FillPolygon(b, fl);
            using (var pen = new Pen(Color.White, 2.5f)) g.DrawPolygon(pen, fl);
        }
        public static void SxCirculo(Graphics g, double cx, double cy, double rx, double ry, double q)
        {
            using (var pc = new Pen(G.C(235, 20, 20), 4.5f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                g.DrawArc(pc, (float)(cx - rx), (float)(cy - ry), (float)(rx * 2), (float)(ry * 2), -100, (float)(360 * q));
                if (q >= 1) g.DrawArc(pc, (float)(cx - rx * 0.94), (float)(cy - ry * 1.08), (float)(rx * 1.9), (float)(ry * 2.12), -70, 150);
            }
        }
        public static void SxSirena(Graphics g, double cx, double cy, double ms)
        {
            var col = ((int)Math.Floor(ms / 180.0)) % 2 == 0 ? G.C(255, 30, 30) : G.C(40, 90, 255);
            double ang = ms / 3.0;
            foreach (int d in new[] { 0, 180 }) using (var b = new SolidBrush(Color.FromArgb(70, col.R, col.G, col.B))) g.FillPie(b, (float)(cx - 170), (float)(cy - 170), 340, 340, (float)(ang + d), 40);
            using (var b = new SolidBrush(G.C(40, 40, 44))) g.FillRectangle(b, (float)(cx - 34), (float)(cy + 14), 68, 16);
            using (var b = new SolidBrush(col)) g.FillPie(b, (float)(cx - 28), (float)(cy - 26), 56, 80, 180, 180);
            using (var b = new SolidBrush(G.C(180, 255, 255, 255))) g.FillEllipse(b, (float)(cx - 14), (float)(cy - 14), 10, 16);
        }

        // Fondo-Hexagonos: malla de hexágonos (usada por la intro de Angela)
        public static Bitmap Hexagonos(int W, int H, Color color)
        {
            var bmp = new Bitmap(W, H);
            using (var g = Graphics.FromImage(bmp))
            using (var pen = new Pen(color, 1))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                double r = 13, hw = Math.Sqrt(3) * r; int j = 0;
                for (double y = 0; y < H + r; y += 1.5 * r)
                {
                    double off = (j % 2 != 0) ? hw / 2 : 0;
                    for (double x = off; x < W + hw; x += hw)
                    {
                        var pts = new PointF[6];
                        for (int q = 0; q < 6; q++) { double a = Math.PI / 180 * (60 * q - 30); pts[q] = new PointF((float)(x + r * Math.Cos(a)), (float)(y + r * Math.Sin(a))); }
                        g.DrawPolygon(pen, pts);
                    }
                    j++;
                }
            }
            return bmp;
        }
    }
}
