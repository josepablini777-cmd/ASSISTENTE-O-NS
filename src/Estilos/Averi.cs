// c00lgui (Estilo 'zorro'): Averi, la zorra de la casita. Papel pintado, polaroid, antojo de sándwich que sube solo (al llenarse
// pide comida), corazones al hacerle clic y caras que cambian según cómo habla.
// (La intro "Transicion-Zorro" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("zorro")]
    public class Averi : Estilo
    {
        // estado que sobrevive al cambio de skin
        static int antojo;
        int acc;

        // ================= intro (Transicion-Zorro) =================
        public override bool Intro(string msg)
        {
            var foto = Img("skins\\averi\\feliz.png");
            P.IRecursos.Add(foto);
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(C(255, 240, 220));
                var r = new Random(4);
                Color[] cols = { C(230, 128, 56), C(214, 90, 40), C(240, 180, 70) };
                for (int i = 0; i < 18; i++)
                {
                    int x = r.Next(0, W); double v = 3 + r.NextDouble() * 4; double y = ((r.Next(0, H) + p * v) % (H + 40)) - 20;
                    var st = g.Save(); g.TranslateTransform((float)(x + Math.Sin((p + i) / 4.0) * 10), (float)y); g.RotateTransform((float)((p * 8 + i * 40) % 360));
                    using (var b = new SolidBrush(cols[i % 3])) g.FillEllipse(b, -8, -4, 16, 8);
                    g.Restore(st);
                }
                double t = Math.Min(1.0, p / 12.0), e = 1 - Math.Pow(1 - t, 3);
                var st2 = g.Save();
                g.TranslateTransform(W / 2f, (float)(-170 + e * 310)); g.RotateTransform((float)(-20 + e * 14));
                using (var b = new SolidBrush(Color.FromArgb(60, 60, 30, 10))) g.FillRectangle(b, -104, -124, 220, 250);
                g.FillRectangle(Brushes.White, -110, -130, 220, 250);
                using (var b = new SolidBrush(C(255, 226, 190))) g.FillRectangle(b, -96, -116, 192, 152);
                if (foto != null) g.DrawImage(foto, -96, -116, 192, 152);
                using (var pen = new Pen(C(220, 200, 180), 1)) g.DrawRectangle(pen, -110, -130, 220, 250);
                if (p >= 14)
                    using (var f = FntP("Segoe Print", 13, FontStyle.Bold)) using (var b = new SolidBrush(C(110, 60, 30))) using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                        g.DrawString("¡Hola! Soy Averi", f, b, new RectangleF(-108, 46, 216, 40), fmt);
                g.Restore(st2);
                if (p >= 20)
                {
                    double t2 = Math.Min(1.0, (p - 20) / 8.0);
                    double by = -40 + t2 * 250 - Math.Abs(Math.Sin(t2 * Math.PI * 2)) * 30 * (1 - t2);
                    Sandwich(g, W / 2f + 170, (float)by, 1.8f);
                }
                if (p >= 26)
                    for (int i = 0; i < 5; i++) Corazon(g, (W / 2f - 200) + i * 100, 240 - (p - 26) * 5 - (i % 2) * 24, 12, (int)Math.Max(0, 255 - (p - 26) * 8));
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 8) Sonido("yip"); if (p == 26) Sonido("corazon"); if (p == 29) Sonido("comer");
                if (p > 50) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(56, pintar, alTick, msg);
            return true;
        }

        public override void Entrar() { acc = 0; AveriClic(); }   // Construir-UI 'zorro'

        // ================= acciones =================
        void NuevoCorazon()
        {
            if (!P.Actores.TryGetValue("A", out var a)) return;
            var r = a.Rect;
            P.NuevoFlotante("<3", r.X + Rnd.Next(20, r.Width - 20), r.Y + r.Height - Rnd.Next(10, 50), Color.Empty, Rnd.Next(9, 15), null);
        }
        static string Azar2(string a, string b) => Rnd.Next(2) == 0 ? a : b;
        void AveriClic()
        {
            if (antojo >= 40)
            {
                antojo = 0; Sonido("comer");
                for (int i = 0; i < 4; i++) NuevoCorazon();
                Decir(Azar(K.L("Comer")), "abiertos");
            }
            else
            {
                Sonido("yip"); NuevoCorazon();
                Decir(Azar(K.Clic), Azar2("cerrados", "abiertos"));
            }
            Invalidar();
        }
        public override void ClicActor(string id) => AveriClic();

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            antojo = Math.Min(100, antojo + 5); Invalidar();
            if (Rnd.Next(4) == 0) { Sonido("ups"); Decir(Azar(K.L("Torpe")), "serio"); }
            else Decir(linea, "abiertos");
        }
        public override void AbreWeb(BotonDef b) => Decir($"¡No encuentro {b.Nombre}! ...¡Te abro la web! ¿Vale? Vale.", "serio");
        public override void NoEncontrada(BotonDef b) { Sonido("ups"); Decir($"¡No encuentro {b.Nombre} por ningún lado! ¡Lo siento muchísimo!", "serio"); }

        public override void Idle(int r)
        {
            if (r < 60 && antojo >= 60) Decir("¿...huele a pollo? No huele. Pero me apetece un sándwich. (haz clic en mí)", "serio");
            else if (r < 70) { Sonido("yip"); Decir(Azar(K.Idle), "abiertos"); }
            else Decir(Azar(K.Idle), Azar2("cerrados", "abiertos"));
        }

        // la cara de Averi cambia según cómo se siente
        public override void AlDecir(string texto, string cara)
        {
            string pose = cara == "abiertos" ? "feliz" : cara == "serio" ? "antojo" : (antojo >= 100 ? "antojo" : "main");
            P.ActorPose("A", pose, 0);
        }

        // el antojo sube solo cada 4 s
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 4000)
            {
                acc -= 4000;
                int antes = antojo; antojo = Math.Min(100, antojo + 3);
                if (antes < 100 && antojo >= 100) Decir("¿...huele a pollo? No huele. Pero me apetece un sándwich. (haz clic en mí)", "serio");
                Invalidar();
            }
        }

        // ================= pintura =================
        static void Corazon(Graphics g, float x, float y, float s, int alfa)
        {
            using (var p = new GraphicsPath())
            {
                p.AddBezier(x, y + s * 0.3f, x, y - s * 0.3f, x - s * 1.1f, y - s * 0.3f, x - s * 1.1f, y + s * 0.35f);
                p.AddBezier(x - s * 1.1f, y + s * 0.35f, x - s * 1.1f, y + s * 0.8f, x - s * 0.3f, y + s * 1.0f, x, y + s * 1.35f);
                p.AddBezier(x, y + s * 1.35f, x + s * 0.3f, y + s * 1.0f, x + s * 1.1f, y + s * 0.8f, x + s * 1.1f, y + s * 0.35f);
                p.AddBezier(x + s * 1.1f, y + s * 0.35f, x + s * 1.1f, y - s * 0.3f, x, y - s * 0.3f, x, y + s * 0.3f);
                int a = Math.Max(0, Math.Min(255, alfa));
                using (var b = new SolidBrush(C(a, 240, 80, 110))) g.FillPath(b, p);
                using (var pen = new Pen(C(a, 120, 30, 50), 1.5f)) g.DrawPath(pen, p);
            }
        }
        static void Sandwich(Graphics g, float x, float y, float s)
        {
            float w = 32 * s, l = x - w / 2;
            using (var lin = new Pen(C(110, 60, 30), 1.5f * s))
            using (var pan = new SolidBrush(C(238, 196, 120)))
            {
                using (var r = RutaRedonda(l, y + 14 * s, w, 6 * s, 4 * s)) { g.FillPath(pan, r); g.DrawPath(lin, r); }
                using (var r = RutaRedonda(l + 1 * s, y + 9 * s, w - 2 * s, 6 * s, 4 * s))
                {
                    using (var b = new SolidBrush(C(214, 140, 80))) g.FillPath(b, r);
                    g.DrawPath(lin, r);
                }
                var pts = new PointF[9];
                for (int i = 0; i <= 8; i++) pts[i] = new PointF(l + i * w / 8, y + 8 * s + ((i % 2) * 3 - 1.5f) * s);
                using (var pen = new Pen(C(110, 180, 70), 3 * s)) g.DrawLines(pen, pts);
                using (var p = new GraphicsPath())
                {
                    p.AddArc(l, y - 4 * s, w, 22 * s, 180, 180); p.CloseFigure();
                    g.FillPath(pan, p); g.DrawPath(lin, p);
                }
                using (var b = new SolidBrush(C(255, 245, 220)))
                    foreach (float sx in new[] { 0.3f, 0.5f, 0.7f }) g.FillEllipse(b, l + w * sx - 1.5f * s, y, 3 * s, 2 * s);
            }
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Degradado(g, 0, 0, W, H, C(255, 246, 232), C(252, 232, 206), 90);
            using (var b = new SolidBrush(C(70, 245, 210, 170))) for (int x = 0; x < W; x += 28) g.FillRectangle(b, x, 56, 12, 190);
            using (var pu = new SolidBrush(C(120, 236, 150, 90))) for (int y = 70; y < 236; y += 28) for (int x = 20; x < W; x += 28) g.FillEllipse(pu, x, y, 5, 5);
            using (var b = new SolidBrush(C(196, 128, 80))) g.FillRectangle(b, 0, 238, W, H - 238);
            using (var b = new SolidBrush(C(168, 104, 62))) g.FillRectangle(b, 0, 238, W, 5);
            using (var lin = new Pen(C(176, 112, 70), 1.5f)) for (int x = 30; x < W; x += 60) g.DrawLine(lin, x, 246, x, H);
            using (var pan = RutaRedonda(8, 60, 392, 246, 22))
            {
                using (var b = new SolidBrush(C(150, 255, 255, 255))) g.FillPath(b, pan);
                using (var pen = new Pen(C(120, 230, 128, 56), 2)) g.DrawPath(pen, pan);
            }
            // polaroid con sombra y celo
            using (var b = new SolidBrush(C(70, 90, 40, 10))) g.FillRectangle(b, 441, 67, 216, 188);
            g.FillRectangle(Brushes.White, 436, 62, 216, 188);
            using (var pen = new Pen(C(226, 210, 190), 1)) g.DrawRectangle(pen, 436, 62, 216, 188);
            using (var b = new SolidBrush(C(255, 226, 190))) g.FillRectangle(b, 446, 72, 196, 147);
            foreach (int tx in new[] { 430, 620 })
            {
                var st = g.Save(); g.TranslateTransform(tx + 20, 64); g.RotateTransform(tx < 500 ? -32 : 32);
                using (var b = new SolidBrush(C(150, 255, 236, 150))) g.FillRectangle(b, -22, -7, 44, 14);
                g.Restore(st);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
            using (var f = FntP("Segoe Print", 11, FontStyle.Bold)) using (var b = new SolidBrush(C(150, 80, 40))) g.DrawString("Averi ♥", f, b, new RectangleF(436, 220, 216, 28), fmt);
            using (var b = new SolidBrush(C(230, 128, 56))) g.FillRectangle(b, 0, 0, W, 52);
            using (var lu = new SolidBrush(C(240, 148, 80))) for (int x = 8; x < W; x += 26) { g.FillEllipse(lu, x, 8, 6, 6); g.FillEllipse(lu, x + 13, 32, 6, 6); }
            using (var b = new SolidBrush(C(196, 100, 40))) g.FillRectangle(b, 0, 52, W, 4);

            P.PintarActores(g);

            using (var f = FntP("Trebuchet MS", 8.5, FontStyle.Bold))
            {
                using (var b = new SolidBrush(C(255, 246, 230))) g.DrawString("ANTOJO DE SÁNDWICH", f, b, 15, 279);
                using (var b = new SolidBrush(C(110, 60, 30))) g.DrawString("ANTOJO DE SÁNDWICH", f, b, 14, 278);
            }
            using (var marco = RutaRedonda(170, 281, 170, 13, 10))
            {
                using (var b = new SolidBrush(C(255, 236, 214))) g.FillPath(b, marco);
                if (antojo > 0)
                {
                    using (var rel = RutaRedonda(171, 282, (float)Math.Max(10, 168.0 * antojo / 100), 11, 10))
                    using (var b = new SolidBrush(antojo >= 100 ? C(220, 60, 60) : C(236, 140, 60))) g.FillPath(b, rel);
                }
                using (var pen = new Pen(C(150, 80, 40), 2)) g.DrawPath(pen, marco);
            }
            Sandwich(g, 370, 274, 0.8f);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Nube(g);
            // flotantes: los '<3' son corazones dibujados
            foreach (var f in P.Flotantes.ToArray())
            {
                int alfa = Math.Min(255, f.T * 22);
                if (f.Txt == "<3") Corazon(g, f.X, f.Y, f.Tam, alfa);
                else TextoContorno(g, f.Txt, f.F, f.Tam, f.X, f.Y, f.Col, Math.Max(3, f.Tam / 5), alfa);
            }
        }

        // nube de diálogo con piquito hacia la foto
        void Nube(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            using (var r = RutaRedonda(x, y, w, h, 22))
            {
                g.FillPath(Brushes.White, r);
                g.FillPolygon(Brushes.White, new[] { new PointF(x + w * 0.55f, y + 2), new PointF(x + w * 0.62f, y - 12), new PointF(x + w * 0.68f, y + 2) });
                using (var pen = new Pen(C(230, 128, 56), 2.5f)) g.DrawPath(pen, r);
                using (var pen = new Pen(C(230, 128, 56), 2.5f)) g.DrawLines(pen, new[] { new PointF(x + w * 0.55f, y), new PointF(x + w * 0.62f, y - 12), new PointF(x + w * 0.68f, y) });
            }
            g.FillRectangle(Brushes.White, x + w * 0.56f, y - 1, w * 0.11f, 4);
        }

        // pastilla crema con borde naranja
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(230, 128, 56) : C(255, 243, 226));
            using (var r = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 22 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(255, 214, 170) : C(255, 250, 240))) g.FillPath(br, r);
                using (var pen = new Pen(C(230, 128, 56), 2 * Z)) g.DrawPath(pen, r);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(110, 60, 30))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
