// Ayudantes comunes de las skins de Limbus Company / Library of Ruina (Kalo, Lei Heng, Valencina, Malkuth).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    public static class Limbus
    {
        // atajos de dibujo (PS: New-Object SolidBrush(...) cada vez)
        public static void R(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        public static void E(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x, y, w, h); }
        public static void T(Graphics g, string s, string fam, double pt, FontStyle st, Color c, float x, float y)
        { using (var f = FntP(fam, pt, st)) using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y); }

        /// Fondo de la escena de Kalo / Lei Heng / Valencina: la imagen, oscurecida a la izquierda para los botones.
        public static void Fondo(Graphics g, int W, int H, Image img, int a1, int a2)
        {
            g.Clear(C(30, 12, 14));
            ImagenCubrir(g, img, 0, 0, W, H, 0.5f, 0.5f);
            Degradado(g, 0, 0, 420, H, C(a1, 24, 8, 10), C(a2, 24, 8, 10), 0);
            Degradado(g, 420, 0, 90, H, C(a2, 24, 8, 10), C(0, 24, 8, 10), 0);
            Degradado(g, 400, 200, W - 400, H - 200, C(0, 16, 6, 6), C(190, 16, 6, 6), 90);
        }
        /// Panel rojo vino con ribete dorado detrás de los botones.
        public static void PanelVino(Graphics g, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            using (var b = new SolidBrush(C(185, 46, 12, 16))) using (var pen = new Pen(C(200, 160, 90), 2)) { g.FillPath(b, pan); g.DrawPath(pen, pan); }
        }
        /// Barra de arriba: rojo vino y negro con un filete dorado.
        public static void BarraVino(Graphics g, int W)
        {
            Degradado(g, 0, 0, W, 52, C(74, 16, 22), C(26, 6, 8), 90);
            R(g, C(214, 176, 100), 0, 50, W, 2); R(g, C(10, 2, 4), 0, 52, W, 3);
        }

        /// Cuadro de diálogo de Limbus: negro rojizo translúcido, filete dorado y franja roja a la izquierda (ojo, tigre, capo).
        public static void Burbuja(Graphics g)
        {
            var bb = App.Panel.Sk.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            R(g, C(120, 0, 0, 0), x + 3, y + 3, w, h); R(g, C(232, 24, 10, 12), x, y, w, h);
            using (var p = new Pen(C(200, 160, 90), 1.4f)) g.DrawRectangle(p, x, y, w, h);
            R(g, C(170, 30, 36), x, y, 4, h);
        }
        /// Botón de gabardina: rojo vino con ribete dorado y dos botones dorados (ojo, tigre, capo).
        public static void Boton(Graphics g, Button b, bool hover, bool enBarra)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(74, 16, 22) : C(34, 10, 12));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 3 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(222, 184, 106) : enBarra ? C(96, 22, 30) : C(110, 24, 32))) g.FillPath(br, rr);
                using (var p = new Pen(C(214, 176, 100), 1.6f * Z)) g.DrawPath(p, rr);
            }
            if (!enBarra)
                using (var bo = new SolidBrush(hover ? C(110, 24, 32) : C(214, 176, 100)))
                    foreach (float by in new[] { H / 2f - 6 * Z, H / 2f + 2 * Z }) g.FillEllipse(bo, 7 * Z, by, 4 * Z, 4 * Z);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(40, 10, 12) : C(246, 230, 200))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
        }

        /// Fondo-Escena de c00lgui: se pinta una vez en un bitmap a tamaño base y luego se estira (así no salen costuras entre degradados).
        public static void FondoCache(Graphics g, ref Bitmap bmp, int W, int H, Action<Graphics> pintar, bool listo = true)
        {
            if (!listo) { pintar(g); return; }
            FondoCache2(g, ref bmp, W, H, pintar);
        }
        static void FondoCache2(Graphics g, ref Bitmap bmp, int W, int H, Action<Graphics> pintar)
        {
            if (bmp == null || bmp.Width != W || bmp.Height != H)
            {
                bmp?.Dispose(); bmp = new Bitmap(W, H);
                using (var gb = Graphics.FromImage(bmp)) pintar(gb);
            }
            g.DrawImage(bmp, 0, 0, W, H);
        }

        /// Los botones de aplicación de la cuadrícula.
        public static List<Button> Botones()
        {
            var p = App.Panel; if (p?.Grid == null) return new List<Button>();
            return p.Grid.Controls.OfType<Button>().Where(b => b.Tag is BotonDef d && !string.IsNullOrEmpty(d.Nombre)).ToList();
        }
        /// Rectángulo de un botón en coordenadas de la escena (sin escalar).
        public static float[] RectBoton(Button b)
        {
            float Z = App.K; var gr = App.Panel.Grid;
            return new[] { (gr.Left + b.Left) / Z, (gr.Top + b.Top) / Z, b.Width / Z, b.Height / Z };
        }
        /// Invalida la zona de escena (derecha).
        public static void InvalidarEscena() => App.Panel.InvalidarEscena();
        /// Invalida la barra de abajo (HUD de la izquierda).
        public static void InvalidarHud()
        {
            float Z = App.K; App.Panel.Invalidate(new Rectangle(0, (int)(264 * Z), (int)(410 * Z), (int)(56 * Z)));
        }
        public static void DibujarAlfa(Graphics g, Image img, Rectangle r, float a)
        {
            if (img == null) return;
            var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = a };
            using (var ia = new System.Drawing.Imaging.ImageAttributes())
            { ia.SetColorMatrix(cm); g.DrawImage(img, r, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia); }
        }
    }
}
