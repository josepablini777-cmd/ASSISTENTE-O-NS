// Estilo 'tendera': la tienda de Asha, de Rabbit and Steel (mino_dev). Los dibujos de Asha son los originales del juego, sin tocar
// (skins\asha: base, orejas, caras, cola y boca, todas de 733x880, se ponen una encima de otra). El fondo de la tienda y las frases son nuestros.
//  - Parpadea, mueve orejas y cola, y mueve la boca mientras escribe.
//  - Clic = caricia. Si te pasas (6 seguidas en 7 s) se enfada un rato.
//  - Los botones son etiquetas de precio. Con epilepsia nada se mueve solo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("tendera")]
    public class Asha : Estilo
    {
        const float X0 = 489, Y0 = 14, E = .37f;   // dónde va el dibujo de 733x880 y a qué tamaño
        static readonly Color Crema = C(244, 239, 180), Noche = C(21, 24, 26);
        readonly Dictionary<string, (Bitmap b, Point p)> piezas = new Dictionary<string, (Bitmap, Point)>(); readonly Dictionary<float, Bitmap> fondos = new Dictionary<float, Bitmap>(); float escala;   // por tamaño: en pantalla completa el panel pequeño sigue vivo detrás
        string cara = "neutral"; int caraHasta, enfadoHasta, parpadeo, sigParpadeo, oreja, sigOreja, acc; readonly List<int> caricias = new List<int>(); string antes = "";
        static bool Quieta => App.Aj.Epilepsia;
        bool Enfadada => App.Ahora < enfadoHasta;

        public override void Entrar() { int a = App.Ahora; sigParpadeo = a + 2500; sigOreja = a + 4000; antes = ""; }
        public override void Salir() => Soltar();
        // las telas originales de la tienda (tejido y cenefa bordada), detrás de los botones; por tamaño, como lo demás
        readonly Dictionary<float, Bitmap> telas = new Dictionary<float, Bitmap>(); const int TW = 403;
        Bitmap Tela(float z, int H)
        {
            if (telas.TryGetValue(z, out var b)) return b;
            b = new Bitmap((int)Math.Ceiling(TW * z), Math.Max(1, (int)Math.Ceiling(H * z)), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b)) using (var tela = Img(@"skins\asha\tela.png")) using (var cen = Img(@"skins\asha\cenefa.png")) using (var ia = new System.Drawing.Imaging.ImageAttributes())
            {
                g.Clear(K.Fondo); if (tela == null || cen == null) return telas[z] = b; g.ScaleTransform(z, z); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix00 = 1.7f, Matrix11 = 1.8f, Matrix22 = 1.8f }); ia.SetWrapMode(WrapMode.TileFlipXY);   // un poco más claras: en el panel casi no se veían
                for (int y = 0; y < H; y += 100) for (int x = 0; x < TW; x += 100) g.DrawImage(tela, new Rectangle(x, y, 100, 100), 0, 0, tela.Width, tela.Height, GraphicsUnit.Pixel, ia);
                int ch = 34, cw = Math.Max(1, cen.Width * ch / cen.Height); for (int x = 0; x < TW; x += cw) g.DrawImage(cen, new Rectangle(x, H - ch, cw, ch), 0, 0, cen.Width, cen.Height, GraphicsUnit.Pixel, ia);
            }
            return telas[z] = b;
        }
        void Soltar() { foreach (var x in piezas.Values) x.b?.Dispose(); piezas.Clear(); foreach (var b in fondos.Values) b.Dispose(); fondos.Clear(); foreach (var b in telas.Values) b.Dispose(); telas.Clear(); }

        // cada pieza se reduce una sola vez al tamaño del panel: pintar la grande en cada cuadro es lento
        // y solo se guarda el trozo que tiene dibujo (una cara es la vigésima parte de la lámina)
        (Bitmap b, Point p) Pieza(string n)
        {
            var k = n + "@" + escala; if (piezas.TryGetValue(k, out var ya)) return ya;
            (Bitmap b, Point p) r = (null, Point.Empty);
            using (var i = Img($@"skins\asha\{n}.png"))
                if (i != null)
                    using (var t = new Bitmap((int)Math.Round(733 * E * escala), (int)Math.Round(880 * E * escala), System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
                    {
                        using (var g = Graphics.FromImage(t)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(i, 0, 0, t.Width, t.Height); }
                        var l = t.LockBits(new Rectangle(0, 0, t.Width, t.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, t.PixelFormat); var d = new byte[l.Stride * l.Height];
                        System.Runtime.InteropServices.Marshal.Copy(l.Scan0, d, 0, d.Length); t.UnlockBits(l); int x0 = t.Width, y0 = t.Height, x1 = -1, y1 = -1;
                        for (int y = 0; y < t.Height; y++) for (int x = 0; x < t.Width; x++) if (d[y * l.Stride + x * 4 + 3] > 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                        if (x1 >= 0) r = (t.Clone(new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), t.PixelFormat), new Point(x0, y0));
                    }
            return piezas[k] = r;
        }

        // ---- la escena ----
        public override void PintarEscena(Graphics g, int W, int H)
        {
            float z = Math.Abs(g.Transform.Elements[0]); if (z <= 0) z = App.K;
            z = (float)Math.Round(z, 3); if (!fondos.ContainsKey(z) && fondos.Count >= 2) Soltar(); escala = z;
            int fw = W - 404, fh = H - 53;
            if (!fondos.TryGetValue(z, out var fondo)) fondos[z] = fondo = Tienda(fw, fh, z);
            var im = g.InterpolationMode; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingQuality = CompositingQuality.HighSpeed;   // ya está todo a su tamaño
            g.DrawImage(fondo, new RectangleF(404, 53, fw, fh)); g.DrawImage(Tela(z, fh), new RectangleF(0, 53, TW, fh));
            var clip = g.Clip; g.SetClip(new Rectangle(404, 53, fw, fh), CombineMode.Intersect);
            foreach (var n in Capas()) { var (b, q) = Pieza(n); if (b != null) g.DrawImage(b, new RectangleF(X0 + q.X / escala, Y0 + q.Y / escala, b.Width / escala, b.Height / escala)); }
            g.Clip = clip; clip.Dispose(); g.InterpolationMode = im;
            P.PintarBurbujaGenerica(g); P.PintarFlotantes(g);
            using (var pen = new Pen(K.Borde, 2)) { g.DrawLine(pen, 0, 52, W, 52); g.DrawLine(pen, 403, 52, 403, H); }
        }
        string Actual => Enfadada ? "angry" : App.Ahora < caraHasta ? cara : "neutral";
        int Cola => Quieta ? 0 : new[] { 0, 2, 1, 2 }[App.Ahora / (Enfadada ? 160 : 520) % 4];
        IEnumerable<string> Capas()
        {
            yield return $"tail_{Cola:00}"; yield return "base_00"; yield return $"face{Actual}_{parpadeo:00}";
            if (P.Escribiendo && !Quieta && parpadeo == 0) { int b = App.Ahora / 110 % 5; if (b < 4) yield return $"talking_{b:00}"; }
            yield return Enfadada ? "ears_01" : $"ears_{oreja:00}";
        }

        // la tienda: pared oscura, estanterías con frascos y cajas, y dos farolillos
        static Bitmap Tienda(int W, int H, float z)
        {
            var b = new Bitmap(Math.Max(1, (int)Math.Ceiling(W * z)), Math.Max(1, (int)Math.Ceiling(H * z)), System.Drawing.Imaging.PixelFormat.Format32bppPArgb); var r = new Random(7);
            using (var g = Graphics.FromImage(b))
            {
                g.ScaleTransform(z, z); g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H + 1), C(38, 66, 62), C(16, 26, 27), 90f)) g.FillRectangle(br, 0, 0, W, H);
                using (var l = new Pen(Color.FromArgb(40, 0, 0, 0), 1)) for (int x = 0; x < W; x += 30) g.DrawLine(l, x, 0, x, H);
                Color[] tonos = { C(70, 112, 104), C(92, 86, 78), C(120, 116, 92), C(58, 82, 92), C(88, 66, 70) };
                foreach (var y in new[] { 72, 146 })
                    foreach (var (a, f) in new[] { (6, 122), (W - 78, W - 6) })
                    {
                        for (int x = a + 5; x < f - 14;)
                        {
                            int an = r.Next(12, 22), al = r.Next(18, 40);
                            using (var br = new SolidBrush(tonos[r.Next(tonos.Length)])) using (var pe = new Pen(C(14, 18, 19), 2))
                                if (r.Next(3) > 0)
                                {   // frasco: cuerpo redondo, cuello y tapón
                                    using (var c = RutaRedonda(x, y - al + 8, an, al - 8, 8)) { g.FillPath(br, c); g.DrawPath(pe, c); }
                                    g.FillRectangle(br, x + an / 2f - 3, y - al, 6, 9); g.DrawRectangle(pe, x + an / 2f - 3, y - al, 6, 9);
                                }
                                else { g.FillRectangle(br, x, y - al * .7f, an, al * .7f); g.DrawRectangle(pe, x, y - al * .7f, an, al * .7f); g.DrawLine(pe, x + an / 2f, y - al * .7f, x + an / 2f, y); }
                            x += an + r.Next(3, 9);
                        }
                        using (var br = new SolidBrush(C(58, 50, 44))) g.FillRectangle(br, a, y, f - a, 6);
                        using (var pe = new Pen(C(14, 18, 19), 2)) g.DrawRectangle(pe, a, y, f - a, 6);
                    }
                foreach (var x in new[] { 34, 116 })
                {
                    using (var pe = new Pen(C(14, 18, 19), 2)) g.DrawLine(pe, x, 0, x, 20);
                    using (var c = new GraphicsPath()) { c.AddEllipse(x - 52, -24, 104, 104); using (var br = new PathGradientBrush(c) { CenterColor = Color.FromArgb(120, Crema), SurroundColors = new[] { Color.FromArgb(0, Crema) } }) g.FillPath(br, c); }
                    using (var c = RutaRedonda(x - 8, 19, 16, 20, 8)) using (var br = new SolidBrush(Crema)) using (var pe = new Pen(C(14, 18, 19), 2)) { g.FillPath(br, c); g.DrawPath(pe, c); }
                }
                // el mostrador sigue a los lados del dibujo
                float yM = Y0 + 680 * E - 53; using (var br = new SolidBrush(C(28, 28, 29))) g.FillRectangle(br, 0, yM, W, H - yM); using (var pe = new Pen(C(8, 8, 9), 3)) g.DrawLine(pe, 0, yM, W, yM);
            }
            return b;
        }

        // ---- la intro: el lago (captura del usuario) y el logo de la zona (del juego), y se abre la tienda ----
        //  0-3,2 s la cámara baja del cielo al agua · 1,9-5,4 s el logo · 5,4-7 s se acerca al agua y oscurece · 7-8,3 s se abre la tienda en círculo
        public static int PruebaMs = -1;   // en pruebas: el momento que se pinta
        public override bool IntroEntera => true;
        static float Suave(double t) { t = Math.Max(0, Math.Min(1, t)); return (float)(t * t * (3 - 2 * t)); }
        static Bitmap Medida(Image i, int w, int h)
        {
            var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(i, 0, 0, w, h); }
            return b;
        }
        public override bool Intro(string msg)
        {
            int PW = P.ClientSize.Width, PH = P.ClientSize.Height; Bitmap lago, logo; var tienda = new Bitmap(Math.Max(PW, P.Width), Math.Max(PH, P.Height));
            using (var a = Img(@"skins\asha\lago.jpg")) using (var b = Img(@"skins\asha\logo.png"))
            {
                if (a == null || b == null) { tienda.Dispose(); return false; }
                int lw = (int)(PW * 1.06f); lago = Medida(a, lw, lw * 850 / 1600); int gw = (int)(PW * .74f); logo = Medida(b, gw, gw * 600 / 1400);
            }
            P.DrawToBitmap(tienda, new Rectangle(0, 0, P.Width, P.Height)); P.IRecursos.Add(lago); P.IRecursos.Add(logo); P.IRecursos.Add(tienda);
            var brillos = new List<(float x, float y, float v, float f)>(); for (int i = 0; i < 26; i++) brillos.Add(((float)Rnd.NextDouble(), (float)Rnd.NextDouble(), .02f + (float)Rnd.NextDouble() * .05f, (float)Rnd.NextDouble() * 6));
            int t0 = App.Ahora; const int fin = 8300; int Ms() => PruebaMs >= 0 ? PruebaMs : App.Ahora - t0;
            P.IntroOverlay(fin / 30, (g, W, H, paso) =>
            {
                g.ResetTransform(); int ms = Ms(); float z = App.K, s = ms / 1000f; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                float baja = Suave(s / 3.2), cerca = Suave((s - 5.4) / 1.6); int ox = (lago.Width - PW) / 2, oy = (int)((lago.Height - PH) * baja), agua = lago.Height * 556 / 850;   // ahí empieza el agua en la captura
                if (s < 7.05f)
                {
                    var st = g.Save(); if (cerca > 0) { float e = 1 + cerca * .9f; g.InterpolationMode = InterpolationMode.Bilinear; g.TranslateTransform(PW / 2f, agua - oy); g.ScaleTransform(e, e); g.TranslateTransform(-PW / 2f, -(agua - oy) - cerca * 60 * z); }
                    g.DrawImage(lago, new Rectangle(0, 0, PW, agua - oy + 1), new Rectangle(ox, oy, PW, agua - oy + 1), GraphicsUnit.Pixel);
                    // el agua, a tiras: cuanto más cerca, más se mueve
                    int an = Math.Max(2, (int)(3 * z)); for (int y = agua; y < oy + PH; y += an)
                    {
                        int h = Math.Min(an, lago.Height - y); if (h <= 0) break; float lejos = (y - agua) / (float)Math.Max(1, lago.Height - agua); int dx = (int)Math.Round(Math.Sin(s * 2.1 + y / (5 * z)) * (1 + 5 * lejos) * z);
                        dx = Math.Max(-ox, Math.Min(lago.Width - PW - ox, dx)); g.DrawImage(lago, new Rectangle(0, y - oy, PW, h), new Rectangle(ox + dx, y, PW, h), GraphicsUnit.Pixel);
                    }
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    foreach (var b in brillos)
                    {
                        float bx = (b.x + (float)Math.Sin(s * .7 + b.f) * .012f) * PW, by = ((b.y - s * b.v + 2) % 1) * PH, r = (1.6f + (b.f % 2)) * z; int al = (int)(150 * (.5 + .5 * Math.Sin(s * 1.8 + b.f)));
                        using (var br = new SolidBrush(Color.FromArgb(al, 150, 255, 205))) g.FillPolygon(br, new[] { new PointF(bx, by - r * 1.8f), new PointF(bx + r, by), new PointF(bx, by + r * 1.8f), new PointF(bx - r, by) });
                    }
                    g.Restore(st);
                    float negro = Math.Max(1 - Suave(s / 1.1), cerca); if (negro > 0) using (var br = new SolidBrush(Color.FromArgb((int)(255 * negro), 6, 18, 18))) g.FillRectangle(br, 0, 0, PW, PH);
                    float ve = Suave((s - 1.9) / .9) * (1 - Suave((s - 4.9) / .6));
                    if (ve > 0)
                    {
                        using (var br = new SolidBrush(Color.FromArgb((int)(70 * ve), 4, 16, 18))) g.FillRectangle(br, 0, 0, PW, PH);
                        float sube = (1 - Suave((s - 1.9) / 1.1)) * 26 * z; var de = new Rectangle((PW - logo.Width) / 2 + (int)(PW * .043f), (int)((PH - logo.Height) / 2f + sube), logo.Width, logo.Height);
                        using (var ia = new System.Drawing.Imaging.ImageAttributes()) { ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = ve }); g.DrawImage(logo, de, 0, 0, logo.Width, logo.Height, GraphicsUnit.Pixel, ia); }
                    }
                }
                else
                {
                    g.Clear(C(6, 18, 18)); float ab = Suave((s - 7.05) / 1.15), cx = 580 * z, cy = 170 * z, r = ab * (float)Math.Sqrt(cx * cx + PH * PH); if (r < 1) return;
                    using (var c = new GraphicsPath()) { c.AddEllipse(cx - r, cy - r, 2 * r, 2 * r); var st = g.Save(); g.SetClip(c); g.DrawImage(tienda, 0, 0, tienda.Width, tienda.Height); g.Restore(st); g.SmoothingMode = SmoothingMode.AntiAlias; using (var pe = new Pen(Color.FromArgb((int)(255 * (1 - ab)), Crema), 3 * z)) g.DrawPath(pe, c); }
                }
            }, (ov, paso) => { int ms = Ms(); if (ms >= fin) P.IPaso = P.ITotal - 1; else P.IPaso = Math.Min(P.IPaso, P.ITotal - 3); ov.Invalidate(); }, msg);
            return true;
        }

        // ---- los botones, como etiquetas de precio: esquina cortada y su agujerito ----
        public override float MargenBoton => 13;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width - 1, H = b.Height - 1; bool barra = EnBarra(b) || b.Text.Length <= 2; var fo = hover ? Crema : barra ? C(46, 52, 54) : K.BtnFondo;
            g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Noche);
            if (!barra && b.Parent != null && telas.TryGetValue((float)Math.Round(Z, 3), out var te)) g.DrawImageUnscaled(te, -b.Parent.Left - b.Left, (int)(53 * Z) - b.Parent.Top - b.Top);   // en la esquina cortada se ve la tela
            float c = barra ? 0 : 9 * Z; var pt = new[] { new PointF(1, 1), new PointF(W - 1 - c, 1), new PointF(W - 1, 1 + c), new PointF(W - 1, H - 1 - c), new PointF(W - 1 - c, H - 1), new PointF(1, H - 1) };
            using (var br = new SolidBrush(fo)) g.FillPolygon(br, pt);
            using (var pe = new Pen(hover ? Color.White : Color.FromArgb(150, 146, 112), 1.3f * Z)) { g.DrawPolygon(pe, pt); if (!barra) using (var br = new SolidBrush(Noche)) { g.FillEllipse(br, W - 10 * Z, H / 2 - 2.5f * Z, 5 * Z, 5 * Z); g.DrawEllipse(pe, W - 10 * Z, H / 2 - 2.5f * Z, 5 * Z, 5 * Z); } }
            using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var br = new SolidBrush(hover ? Noche : K.BtnTexto)) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), f);
            return true;
        }

        // ---- lo que hace ----
        void Poner(string c, int ms) { cara = c; caraHasta = App.Ahora + ms; P.Invalidate(); }
        public override void ClicActor(string id)
        {
            int a = App.Ahora;
            if (Enfadada) { Decir(Azar(K.L("SigueEnfadada"))); return; }
            caricias.RemoveAll(t => a - t > 7000); caricias.Add(a);
            if (caricias.Count >= 6) { caricias.Clear(); enfadoHasta = a + 9000; DecirFijo(Azar(K.L("Enfado")), null, 1500); P.Invalidate(); return; }
            Poner("comfy", 2600); Decir(Azar(K.Clic));
        }
        public override void AlAbrirApp(BotonDef b, string linea) { Poner(Rnd.Next(3) == 0 ? "smug" : "happy", 3500); Decir(linea); }
        public override void NoEncontrada(BotonDef b) { Poner("sigh", 4000); Decir($"{b.Nombre}... no me queda. Mira a ver si lo tienes instalado."); }
        public override void AbreWeb(BotonDef b) { Poner("smug", 3500); Decir($"{b.Nombre} no lo tienes. Te abro su web. El paseo es gratis."); }
        public override void Idle(int r) { Poner(r % 3 == 0 ? "sigh" : r % 3 == 1 ? "smug" : "neutral", 4000); Decir(Azar(K.Idle)); }
        public override void Tick(int dt)
        {
            acc += dt; if (acc < 80) return; acc = 0; int a = App.Ahora;
            if (Quieta) { parpadeo = 0; oreja = 0; }
            else
            {
                if (a >= sigParpadeo) { int p = (a - sigParpadeo) / 80; parpadeo = p == 0 || p == 2 ? 1 : p == 1 ? 2 : 0; if (p > 2) sigParpadeo = a + Rnd.Next(2200, 6000); }
                if (a >= sigOreja) { int p = (a - sigOreja) / 130; oreja = p < 4 ? new[] { 3, 1, 3, 2 }[p] : 0; if (p >= 4) sigOreja = a + Rnd.Next(3500, 9000); }
            }
            var ya = string.Join(",", Capas()); if (ya == antes) return; antes = ya;   // solo se repinta si algo ha cambiado
            float Z = App.K; P.Invalidate(new Rectangle((int)(404 * Z), (int)(53 * Z), (int)(354 * Z), (int)(225 * Z)));
        }
    }
}
