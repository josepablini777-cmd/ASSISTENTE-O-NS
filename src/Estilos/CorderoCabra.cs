// c00lgui (Estilo 'culto'): Cordero y Cabra, el templo. Fe del culto que baja sola, seguidores (uno por app), un ritual con
// tentáculos cada 5 apps, voces de la Cabra y balidos del Cordero, pergamino y losas con rombos dorados.
// (La intro "Transicion-Culto" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("culto")]
    public class CorderoCabra : Estilo
    {
        public override int BordePanel => 4;
        const string Pal = "Palatino Linotype";

        // estado que sobrevive al cambio de skin
        static int fe = 60, seguidores, ritualFx;
        static int ultimoSon;

        Image fondo;
        int acc50, acc4000; float fase;

        void Son(string c) { ultimoSon = Environment.TickCount; Sonido(c); }
        void Cara2(string clave, int ms) { if (P.ActorIds.Count >= 2) P.ActorPose(P.ActorIds[1], clave, ms); }

        // ================= intro (Transicion-Culto) =================
        public override bool Intro(string msg)
        {
            var fnd = Img(K.S("IntroImg")); var ca = Img(K.S("Cartel")); var cb = Img(K.S("Cartel2"));
            P.IRecursos.Add(fnd); P.IRecursos.Add(ca); P.IRecursos.Add(cb);
            const string leyenda = "\"Hay otro, viviendo más allá de tu reflejo... Ahora, joven dios. Te estaban esperando.\"";
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.Clear(C(10, 4, 6));
                if (fnd != null)
                {
                    double z = 1.12 - Math.Min(1.0, p / 60.0) * 0.12; double fw = W * z, fh = H * z;
                    ImagenCubrir(g, fnd, (float)((W - fw) / 2), (float)((H - fh) / 2), (float)fw, (float)fh, 0.5f, 0.4f);
                    using (var b = new SolidBrush(Color.FromArgb((int)(255 - Math.Min(1.0, p / 12.0) * 120), 10, 2, 4))) g.FillRectangle(b, 0, 0, W, H);
                }
                double cx = W / 2.0, cy = 132;
                if (p >= 6)
                {
                    float ang = (float)Math.Min(360, (p - 6) * 24);
                    using (var pen = new Pen(C(220, 40, 54), 4))
                    { g.DrawArc(pen, (float)(cx - 118), (float)(cy - 118), 236, 236, -90, ang); g.DrawArc(pen, (float)(cx - 104), (float)(cy - 104), 208, 208, 90, ang); }
                }
                double ab = Math.Min(1.0, p / 10.0);
                if (ab > 0)
                {
                    using (var b = new SolidBrush(C(70, 10, 16))) g.FillEllipse(b, (float)(cx - 64), (float)(cy - 38 * ab), 128, (float)(76 * ab));
                    using (var b = new SolidBrush(C(230, 34, 44))) g.FillEllipse(b, (float)(cx - 24), (float)(cy - 24 * ab), 48, (float)(48 * ab));
                    g.FillEllipse(Brushes.Black, (float)(cx - 6), (float)(cy - 18 * ab), 12, (float)(36 * ab));
                }
                if (p >= 14)
                {
                    double t = Math.Min(1.0, (p - 14) / 8.0), e = 1 - Math.Pow(1 - t, 3);
                    if (ca != null) g.DrawImage(ca, (int)(-220 + e * 270), 34, 200, 188);
                    if (cb != null) g.DrawImage(cb, (int)(W + 20 - e * 270), 34, 200, 188);
                }
                if (p >= 22) TextoContorno(g, "EL CORDERO", "Palatino Linotype", 30, 40, 214, C(236, 50, 60), 7);
                if (p >= 26) TextoContorno(g, "LA CABRA", "Palatino Linotype", 30, W - 210, 214, C(186, 126, 236), 7);
                if (p >= 30) TextoContorno(g, "ALIANZA IMPÍA", "Palatino Linotype", 26, (float)(cx - 112), 4, C(238, 226, 200), 7);
                if (p >= 34)
                {
                    using (var b = new SolidBrush(Color.FromArgb(215, 0, 0, 0))) g.FillRectangle(b, 0, H - 44, W, 44);
                    int n = Math.Min(leyenda.Length, (p - 34) * 4);
                    using (var f = FntP("Palatino Linotype", 10, FontStyle.Italic)) using (var b = new SolidBrush(C(210, 170, 240)))
                        g.DrawString(leyenda.Substring(0, n), f, b, new RectangleF(14, H - 40, W - 28, 38));
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) Sonido("templo"); if (p == 4) Sonido("invocar"); if (p == 16) Sonido("balido"); if (p == 22) Sonido("enfado"); if (p == 30) Sonido("campana");
                if (p > 62) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(68, pintar, alTick, msg);
            return true;
        }

        public override void Entrar()
        {
            acc50 = acc4000 = 0;
            fondo = Img(K.S("FondoImg"));
            CorderoClic();   // Construir-UI 'culto'
        }
        public override void Salir()
        {
            if (fondo != null) { fondo.Dispose(); fondo = null; }
        }

        // ================= clics y ritual =================
        void CorderoClic()
        {
            Son("balido"); Cara("clic", 1800);
            P.NuevoFlotante("¡BEEE!", 470, 70, C(255, 250, 240), 22, Pal);
            fe = Math.Min(100, fe + 2);
            Decir(Azar(K.Clic)); Invalidar();
        }
        void CabraClic()
        {
            if (Rnd.Next(2) == 0)
            {
                Son("grito"); Cara2("grito", 2400); if (P.ActorIds.Count >= 1) P.ActorGolpe("G");
                P.NuevoFlotante("¡AAAAH!", 616, 70, C(190, 130, 240), 24, Pal);
            }
            else
            {
                Son("risa"); Cara2("risa", 2800);
                P.NuevoFlotante("JA JA JA", 620, 74, C(190, 130, 240), 18, Pal);
            }
            Decir(Azar(K.L("Clic2")));
        }
        public override void ClicActor(string id) { if (id == "L") CorderoClic(); else CabraClic(); }

        void Ritual()
        {
            ritualFx = 44; fe = Math.Min(100, fe + 20);
            Son("ritual"); Cara("baile", 3200); Cara2("risa", 3200);
            P.NuevoFlotante("¡RITUAL!", 520, 90, C(255, 70, 80), 34, Pal);
            Decir($"¡RITUAL! {seguidores} seguidores. Cabra: *Salen tentáculos del suelo.* La fe sube. Y el miedo.");
            Invalidar();
        }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            seguidores++; fe = Math.Min(100, fe + 6);
            if (seguidores % 5 == 0) Ritual();
            else { if (Rnd.Next(2) == 0) Son("balido"); Decir(linea); Invalidar(); }
        }
        public override void AbreWeb(BotonDef b) => Decir($"Cabra: No tienes {b.Nombre}. Te abro la web. El culto proveerá.");
        public override void NoEncontrada(BotonDef b) => Decir($"Cordero: *Busca {b.Nombre} por todo el templo. No está.* · Cabra: Hereje.");

        public override void Idle(int r)
        {
            if (r < 55) { Son("balido"); Cara("clic", 1800); Decir(Azar(K.Idle)); }
            else if (r < 65) { Son("risa"); Cara2("risa", 2600); Decir("Cabra: *Se ríe sola mirando al Cordero.* Nada, nada."); }
            else Decir(Azar(K.Idle));
        }

        // la Cabra habla con sus voces reales; el Cordero bala
        public override void AlDecir(string texto, string cara)
        {
            if (Environment.TickCount - ultimoSon <= 700 || texto == null) return;
            if (texto.StartsWith("Cabra:")) { if (Regex.IsMatch(texto, "¡|!")) Sonido("enfado"); else Sonido("voz"); }
            else if (texto.StartsWith("Cordero:") && Rnd.Next(2) == 0) Sonido("balido");
        }

        // ================= reloj =================
        public override void Tick(int dt)
        {
            acc50 += dt; acc4000 += dt;
            while (acc50 >= 50)
            {
                acc50 -= 50; fase += 0.14f;
                if (ritualFx > 0) { ritualFx--; if (ritualFx == 30) Sonido("tentaculos"); Invalidar(); }
            }
            while (acc4000 >= 4000)
            {
                acc4000 -= 4000;
                int antes = fe; fe = Math.Max(0, fe - 1);
                if (antes >= 25 && fe < 25) { Sonido("campana"); Decir("Cabra: La fe está bajando. Hay disidentes. Abre algo, que se nos rebelan."); }
                Invalidar();
            }
        }

        // ================= pintura =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C(20, 8, 10));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.62f);
            Degradado(g, 0, 0, 420, H, C(225, 18, 6, 9), C(150, 18, 6, 9), 0);
            Degradado(g, 420, 0, 70, H, C(150, 18, 6, 9), C(0, 18, 6, 9), 0);
            Degradado(g, 400, 200, W - 400, H - 200, C(0, 10, 2, 4), C(190, 10, 2, 4), 90);
            foreach (int cx in new[] { 504, 668 })
                using (var p = new GraphicsPath())
                {
                    p.AddEllipse(cx - 70, 222, 140, 34);
                    using (var pg = new PathGradientBrush(p) { CenterColor = C(150, 220, 30, 40), SurroundColors = new[] { C(0, 220, 30, 40) } }) g.FillPath(pg, p);
                }
            Degradado(g, 0, 0, W, 56, C(240, 10, 4, 6), C(200, 10, 4, 6), 90);
            using (var b = new SolidBrush(C(196, 34, 48))) g.FillRectangle(b, 0, 53, W / 2, 3);
            using (var b = new SolidBrush(C(130, 70, 190))) g.FillRectangle(b, W / 2, 53, W - W / 2, 3);
            using (var b = new SolidBrush(C(60, 8, 14))) g.FillEllipse(b, W - 262, 14, 34, 22);
            using (var b = new SolidBrush(C(220, 30, 40))) g.FillEllipse(b, W - 253, 17, 16, 16);
            g.FillEllipse(Brushes.Black, W - 248, 18, 6, 14);

            P.PintarActores(g);

            // ritual: todo se tiñe de rojo y salen tentáculos del suelo
            if (ritualFx > 0)
            {
                int a = (int)(Math.Min(1.0, ritualFx / 20.0) * 110);
                using (var b = new SolidBrush(C(a, 160, 0, 20))) g.FillRectangle(b, 0, 0, W, H);
                double alto = Math.Sin(Math.Min(1.0, (44 - ritualFx) / 14.0) * Math.PI / 2) * 150;
                using (var ten = new Pen(C(235, 34, 10, 34), 11) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var ten2 = new Pen(C(200, 120, 40, 120), 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    foreach (int tx in new[] { 30, 140, 260, 420, 520, 640, 730 })
                    {
                        double o = Math.Sin(fase * 2 + tx) * 22;
                        foreach (var pn in new[] { ten, ten2 })
                            g.DrawBezier(pn, tx, H, (float)(tx + o), (float)(H - alto * 0.4), (float)(tx - o), (float)(H - alto * 0.7), (float)(tx + o * 1.5), (float)(H - alto));
                    }
            }
            // fe del culto y seguidores
            TextoContorno(g, "FE", Pal, 15, 14, 274, C(238, 206, 120), 3);
            using (var marco = RutaRedonda(46, 279, 210, 15, 10))
            {
                using (var b = new SolidBrush(C(40, 14, 18))) g.FillPath(b, marco);
                if (fe > 0)
                {
                    Color c1 = fe < 25 ? C(110, 110, 110) : C(170, 24, 34), c2 = fe < 25 ? C(160, 160, 160) : C(236, 190, 70);
                    using (var br = new LinearGradientBrush(new Rectangle(46, 279, 210, 15), c1, c2, 0f)) g.FillRectangle(br, 48, 281, (int)(206 * fe / 100.0), 11);
                }
                using (var pen = new Pen(C(214, 170, 60), 2)) g.DrawPath(pen, marco);
            }
            using (var b = new SolidBrush(C(176, 128, 214)))
            {
                g.FillEllipse(b, 272, 280, 13, 13);
                g.FillPolygon(b, new[] { new PointF(272, 284), new PointF(271, 276), new PointF(277, 281) });
                g.FillPolygon(b, new[] { new PointF(285, 284), new PointF(286, 276), new PointF(280, 281) });
            }
            TextoContorno(g, seguidores + " seguidores", Pal, 14, 290, 275, C(226, 200, 250), 3);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Pergamino(g);
            P.PintarFlotantes(g);
        }

        // pergamino con los extremos enrollados
        void Pergamino(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            using (var r = RutaRedonda(x, y, w, h, 10))
            {
                using (var b = new SolidBrush(C(236, 222, 192))) g.FillPath(b, r);
                using (var pen = new Pen(C(120, 70, 40), 2)) g.DrawPath(pen, r);
            }
            foreach (float ex in new[] { x - 6, x + w - 6 })
                using (var rr = RutaRedonda(ex, y - 3, 12, h + 6, 10))
                {
                    using (var b = new SolidBrush(C(214, 196, 160))) g.FillPath(b, rr);
                    using (var pen = new Pen(C(120, 70, 40), 2)) g.DrawPath(pen, rr);
                }
            using (var b = new SolidBrush(C(170, 24, 34))) g.FillEllipse(b, x + w - 26, y + h - 16, 16, 16);
            using (var pen = new Pen(C(110, 10, 20), 1.5f)) g.DrawEllipse(pen, x + w - 26, y + h - 16, 16, 16);
        }

        // losa del templo con borde rojo y rombos dorados
        public override float MargenBoton => 9;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(14, 8, 10) : C(30, 16, 20));
            using (var r = RutaRedonda(Z, Z, W - 3 * Z, H - 3 * Z, 8 * Z))
            {
                using (var br = new SolidBrush(hover ? C(120, 20, 30) : C(40, 26, 30))) g.FillPath(br, r);
                using (var pen = new Pen(C(150, 24, 36), 2 * Z)) g.DrawPath(pen, r);
            }
            float d = 3 * Z;
            using (var oro = new SolidBrush(C(214, 170, 60)))
                foreach (var qx in new[] { 5 * Z, W - 6 * Z })
                {
                    float qy = H / 2f;
                    g.FillPolygon(oro, new[] { new PointF(qx, qy - d), new PointF(qx + d, qy), new PointF(qx, qy + d), new PointF(qx - d, qy) });
                }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(238, 226, 200))) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), fmt);
            return true;
        }
    }
}
