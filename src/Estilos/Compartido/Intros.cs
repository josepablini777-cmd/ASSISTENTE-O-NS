// Funciones de intro compartidas (c00lgui): Proelium-Pintar y Proelium-Soltar. Otros agentes añaden aquí con Edit pequeños.
using System;
using System.Drawing;

namespace Exe
{
    public static partial class Intros
    {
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
