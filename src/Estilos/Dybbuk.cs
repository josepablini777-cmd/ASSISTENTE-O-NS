// c00lgui (Estilo 'boneyard'): Dybbuk, el jefe del Boneyard de Mewgenics. Vida de jefe, volteretas, posesión del panel,
// lametazos a las apps (maná) y fuegos fatuos. (La intro "Transicion-Dybbuk" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("boneyard")]
    public class Dybbuk : Estilo
    {
        const string FuenteE = "EdmundMcMillen_INTLv4";
        const int Esquiva = 45, AnimPosee = 3300, Posesion = 6000, AnimMuerte = 6600, Vuelve = 6000, Wisps = 4000;

        int hp = 85, max = 85, fin, hasta, mana, apps, wispsHasta; string estado = "vivo";
        Image fondo, lapida, wisp;

        public override void Entrar()
        {
            hp = 85; max = 85; estado = "vivo"; fin = 0; hasta = 0; mana = 0; apps = 0; wispsHasta = 0;
            fondo = Img(K.S("FondoImg")); lapida = Img(K.S("Lapida")); wisp = Img(K.S("Wisp"));
            Base();
        }
        public override void Salir()
        {
            foreach (var i in new[] { fondo, lapida, wisp }) i?.Dispose();
            fondo = lapida = wisp = null;
        }

        // la pose de reposo según la vida: con menos de la mitad, la de poca vida del juego
        void Base()
        {
            if (!P.Actores.TryGetValue("D", out var a)) return;
            string b = hp <= max / 2 ? "herido" : "main";
            if (a.Base != b) { a.Base = b; if (a.Hasta == 0) P.ActorPose("D", b, 0); }
        }

        // ================= intro: Transicion-Dybbuk =================
        const int DyTitulo = 700, DyAsoma1 = 3200, DyColina = 6300, DyAsoma2 = 7900, DyAsoma3 = 10000, DyOscuro = 12700, DyJefe = 14200, DyLengua = 16900, DyFin = 18100;
        static void DyAsoma(Graphics g, Image img, (int n, int[] del) inf, double cx, double bas, double alto, int tt, int dur)
        {
            if (img == null || tt < 0 || tt > dur) return;
            GifFrame(img, inf, tt);
            double sube = Math.Min(1.0, Math.Min(tt / 260.0, (dur - tt) / 260.0));
            double iw = img.Width * alto / img.Height;
            g.DrawImage(img, (float)(cx - iw / 2), (float)(bas - alto * sube), (float)iw, (float)alto);
        }
        public override bool Intro(string msg)
        {
            Image Cg(string campo) { var i = Img(K.S(campo)); if (i != null) P.IRecursos.Add(i); return i; }
            var puerta = Cg("IntroPuerta"); var colina = Cg("IntroColina"); var jefe = Cg("IntroJefe"); var marco = Cg("IntroMarco");
            var asoma = Cg("IntroAsoma"); var lap = Cg("Lapida"); var wsp = Cg("Wisp");
            var asInf = asoma != null ? GifInfo(asoma) : (0, new int[0]);
            int t0 = 0; var hechos = new System.Collections.Generic.HashSet<string>();
            const string FU = "EdmundMcMillen_INTLv4";
            P.IntroOverlay(600, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                g.Clear(Color.Black);
                if (ms < DyOscuro)
                {
                    if (ms < DyColina)
                    {
                        if (puerta != null) DibujarCubriendo(g, puerta, W, H, (float)(1.0 + ((double)ms / DyColina) * 0.22), 0.5f, 0.6f);
                        DyAsoma(g, asoma, asInf, W * 0.78, H * 0.98, H * 0.42, ms - DyAsoma1, 1900);
                    }
                    else
                    {
                        if (colina != null) DibujarCubriendo(g, colina, W, H, (float)(1.10 - ((double)(ms - DyColina) / (DyOscuro - DyColina)) * 0.08), 0.5f, 0.5f);
                        if (wsp != null)
                            foreach (var q in new[] { new[] { 0.18, 0.0 }, new[] { 0.47, 2.1 }, new[] { 0.83, 4.2 } })
                            {
                                double fx = W * q[0] + Math.Sin(ms / 900.0 + q[1]) * 18, fy = H * 0.42 + Math.Sin(ms / 500.0 + q[1]) * 12;
                                ImgAlfa(g, wsp, fx, fy, 26, 40, 0.75);
                            }
                        DyAsoma(g, asoma, asInf, W * 0.17, H * 0.98, H * 0.54, ms - DyAsoma2, 1800);
                        DyAsoma(g, asoma, asInf, W * 0.80, H * 0.98, H * 0.46, ms - DyAsoma3, 2300);
                    }
                    if (marco != null) DibujarCubriendo(g, marco, W, H, 1f, 0.5f, 0.62f);
                    if (ms >= DyTitulo && ms < DyTitulo + 4600)
                    {
                        int tq = ms - DyTitulo; double al = Math.Min(1.0, Math.Min(tq / 500.0, (4600 - tq) / 600.0));
                        if (lap != null) ImgAlfa(g, lap, 22, 18, 56, 64, al);
                        TextoContorno(g, "CAPÍTULO 3", FU, 14, 88, 24, C(150, 172, 186), 3, (int)(255 * al));
                        TextoContorno(g, "THE BONEYARD", FU, 30, 86, 42, C(236, 234, 226), 5, (int)(255 * al));
                    }
                    if (ms >= DyAsoma3 + 300 && ms < DyAsoma3 + 2000) TextoContorno(g, "¡Cucú!", FU, 26, (float)(W * 0.80 - 100), (float)(H * 0.40), C(236, 234, 226), 5);
                    if (ms > DyOscuro - 700) using (var br = new SolidBrush(Color.FromArgb((int)Math.Min(255, (ms - DyOscuro + 700) * 255 / 700), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                }
                else if (ms < DyJefe)
                {
                    const string frase = "Ni la Muerte puede atraparme...";
                    int n = Math.Max(0, Math.Min(frase.Length, (ms - DyOscuro - 150) / 32));
                    float tw = AnchoTexto(frase, FU, 22);
                    TextoContorno(g, frase.Substring(0, n), FU, 22, W / 2f - tw / 2, (float)(H * 0.66), C(236, 234, 226), 3);
                    double ab = Math.Max(0.0, Math.Min(1.0, (ms - DyOscuro - 500) / 400.0));
                    foreach (var ox in new[] { -38, 38 })
                    {
                        g.FillEllipse(Brushes.WhiteSmoke, (float)(W / 2.0 + ox - 22), (float)(H * 0.40 - 10 * ab), 44, (float)(20 * ab));
                        g.FillRectangle(Brushes.Black, (float)(W / 2.0 + ox - 2), (float)(H * 0.40 - 9 * ab), 4, (float)(18 * ab));
                    }
                }
                else
                {
                    int tq = ms - DyJefe;
                    int sx = 0, sy = 0; if (tq < 450) { sx = App.Rnd.Next(-8, 9); sy = App.Rnd.Next(-6, 7); }
                    var st = g.Save(); g.TranslateTransform(sx, sy);
                    g.Clear(C(46, 50, 60));
                    double cx = W * 0.66, cy = H * 0.55;
                    using (var rayo = new SolidBrush(C(60, 66, 80)))
                        for (int i = 0; i < 12; i++)
                        {
                            double a1 = i * Math.PI / 6 + tq / 2400.0, a2 = a1 + Math.PI / 12;
                            g.FillPolygon(rayo, new[] { new PointF((float)cx, (float)cy), new PointF((float)(cx + Math.Cos(a1) * 1200), (float)(cy + Math.Sin(a1) * 1200)), new PointF((float)(cx + Math.Cos(a2) * 1200), (float)(cy + Math.Sin(a2) * 1200)) });
                        }
                    double q1 = Math.Min(1.0, tq / 380.0); double ease = 1 + 2.2 * Math.Pow(q1 - 1, 3) + 1.2 * Math.Pow(q1 - 1, 2);
                    if (jefe != null)
                    {
                        double ih = H * 0.96, iw = jefe.Width * ih / jefe.Height, bob = Math.Sin(tq / 380.0) * 4;
                        g.DrawImage(jefe, (float)(W * 0.66 - iw / 2 + (1 - ease) * W * 0.7), (float)(H - ih + 6 + bob), (float)iw, (float)ih);
                    }
                    double q2 = Math.Min(1.0, Math.Max(0.0, (tq - 150) / 320.0)); float ox2 = (float)((1 - q2) * -480);
                    using (var br = new SolidBrush(Color.FromArgb(235, 18, 18, 22)))
                        g.FillPolygon(br, new[] { new PointF(ox2, (float)(H * 0.30)), new PointF(ox2 + 430, (float)(H * 0.26)), new PointF(ox2 + 400, (float)(H * 0.70)), new PointF(ox2, (float)(H * 0.73)) });
                    TextoContorno(g, "DYBBUK", FU, 62, ox2 + 26, (float)(H * 0.30), C(236, 234, 226), 8);
                    TextoContorno(g, "JEFE  ·  THE BONEYARD", FU, 15, ox2 + 32, (float)(H * 0.53), C(226, 128, 146), 4);
                    if (tq > 900) TextoContorno(g, "\"¡Pilla pilla! ¡Te toca!\"", FU, 13, ox2 + 32, (float)(H * 0.61), C(150, 172, 186), 3);
                    g.Restore(st);
                    if (tq < 140) using (var br = new SolidBrush(Color.FromArgb((int)(200 * (1 - tq / 140.0)), 255, 255, 255))) g.FillRectangle(br, 0, 0, W, H);
                    if (ms >= DyLengua)
                    {
                        double lq = Math.Min(1.0, (ms - DyLengua) / 750.0); lq = 1 - (1 - lq) * (1 - lq);
                        float alto = H + 120, punta = (float)(W + 40 - lq * (W + alto * 0.7));
                        using (var rosa = new SolidBrush(C(222, 120, 138)))
                        {
                            g.FillEllipse(rosa, punta, -60, alto * 0.7f, alto);
                            using (var pen = new Pen(C(22, 22, 26), 6)) g.DrawEllipse(pen, punta, -60, alto * 0.7f, alto);
                            g.FillRectangle(rosa, punta + alto * 0.35f, -70, W + 100, alto + 20);
                        }
                        using (var surco = new Pen(C(186, 82, 104), 7) { StartCap = LineCap.Round }) g.DrawLine(surco, punta + 90, H / 2f, W + 60, H / 2f);
                        using (var br = new SolidBrush(Color.FromArgb(120, 255, 230, 236))) g.FillEllipse(br, punta + 40, (float)(H * 0.22), 90, 40);
                        using (var pap = new SolidBrush(C(204, 100, 120)))
                        {
                            var rn = new Random(7);
                            for (int i = 0; i < 26; i++) g.FillEllipse(pap, punta + 70 + rn.Next(0, W + 60), rn.Next(20, H - 20), 7, 6);
                        }
                    }
                }
            }, (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; Sonido("intro"); }
                int ms = Environment.TickCount - t0;
                foreach (var ev in new[] { (DyAsoma1, "a1", "flip"), (DyAsoma2, "a2", "flip"), (DyAsoma3, "a3", "flip"), (DyJefe, "jefe", "zombie"), (DyLengua, "lengua", "lame") })
                    if (ms >= ev.Item1 && hechos.Add(ev.Item2)) Sonido(ev.Item3);
                if (ms > DyFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= (int)(ov.Height / 5);
            }, msg);
            return true;
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(24, 24, 28));
            ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.45f);
            Degradado(g, 0, 0, 420, H, C(225, 26, 27, 32), C(160, 26, 27, 32), 0);
            Degradado(g, 420, 0, 70, H, C(160, 26, 27, 32), C(0, 26, 27, 32), 0);
            Degradado(g, 400, 210, W - 400, H - 210, C(0, 12, 12, 16), C(200, 12, 12, 16), 90);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(C(110, 0, 0, 0))) g.FillEllipse(br, 520, 240, 124, 15);
            using (var br = new SolidBrush(C(245, 22, 23, 28))) g.FillRectangle(br, 0, 0, W, 52);
            using (var br = new SolidBrush(C(120, 142, 156))) g.FillRectangle(br, 0, 52, W, 4);
            if (lapida != null) g.DrawImage(lapida, 344, 5, 38, 43);

            P.PintarActores(g);

            int ahora = Environment.TickCount;
            // fuegos fatuos
            if (wispsHasta > ahora)
            {
                double quedan = (wispsHasta - ahora) / (double)Wisps;
                double al = Math.Min(1.0, Math.Min((1 - quedan) * 5, quedan * 4));
                foreach (var q in new[] { (474, 0.0), (668, 1.7) })
                {
                    double fy = 128 + Math.Sin(ahora / 280.0 + q.Item2) * 10;
                    using (var gl = new GraphicsPath())
                    {
                        gl.AddEllipse((float)(q.Item1 - 6), (float)(fy + 10), 62, 62);
                        using (var pg = new PathGradientBrush(gl) { CenterColor = Color.FromArgb((int)(110 * al), 120, 200, 255), SurroundColors = new[] { Color.FromArgb(0, 120, 200, 255) } })
                            g.FillPath(pg, gl);
                    }
                    ImgAlfa(g, wisp, q.Item1, fy, 50, 78, al);
                }
            }
            // posesión: el panel se tiñe de morado fantasma
            if (estado == "posee")
            {
                double pulso = App.Aj.Epilepsia ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 320.0);
                using (var br = new SolidBrush(Color.FromArgb((int)(35 + 45 * pulso), 110, 70, 190))) g.FillRectangle(br, 404, 56, W - 404, H - 56);
                if (ahora >= fin)
                {
                    float tw = AnchoTexto("¡EL PANEL ESTÁ POSEÍDO!", FuenteE, 20);
                    TextoContorno(g, "¡EL PANEL ESTÁ POSEÍDO!", FuenteE, 20, 582 - tw / 2, 150, C(220, 200, 255), 4);
                }
            }
            // barra de vida de jefe con la lápida
            int hx = 432, hy = 62, hw = 314;
            using (var placa = RutaRedonda(hx - 4, hy - 3, hw + 8, 28, 12))
            {
                using (var br = new SolidBrush(Color.FromArgb(230, 22, 23, 28))) g.FillPath(br, placa);
                using (var pen = new Pen(C(120, 142, 156), 2.5f)) g.DrawPath(pen, placa);
            }
            if (lapida != null) g.DrawImage(lapida, hx - 2, hy - 2, 22, 25);
            int bx = hx + 28, bw = hw - 32;
            using (var br = new SolidBrush(C(70, 22, 26))) g.FillRectangle(br, bx, hy + 3, bw, 16);
            double frac = Math.Max(0, hp) / (double)max;
            using (var br = new SolidBrush(C(200, 35, 45))) g.FillRectangle(br, bx, hy + 3, (int)(bw * frac), 16);
            using (var br = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(br, bx, hy + 3, (int)(bw * frac), 5);
            string etq = estado == "muerto" ? "DYBBUK  BAJO TIERRA" : estado == "posee" ? $"¡DYBBUK POSEYENDO!  {hp}/{max}" : $"DYBBUK  {hp}/{max}";
            TextoContorno(g, etq, FuenteE, 14, bx + 6, hy + 2, C(255, 250, 235), 3);
            TextoContorno(g, "THE BONEYARD", FuenteE, 15, 16, 277, C(150, 172, 186), 3);
            TextoContorno(g, $"MANÁ LAMIDO: {mana}", FuenteE, 14, 158, 278, C(232, 234, 226), 3);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // nota de papel con borde de tinta irregular y un celo gris azulado
        void Burbuja(Graphics g)
        {
            var b = K.Burbuja; if (b.IsEmpty) return;
            float x = b.X - 6, y = b.Y - 4, w = b.Width + 12, h = b.Height + 8;
            var pts = new[] { new PointF(x + 1, y + 2), new PointF(x + w * 0.55f, y - 1), new PointF(x + w, y + 1), new PointF(x + w + 1, y + h - 1), new PointF(x + w * 0.35f, y + h + 1), new PointF(x - 1, y + h - 2) };
            var somb = pts.Select(p => new PointF(p.X + 4, p.Y + 4)).ToArray();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(C(10, 10, 14))) g.FillPolygon(br, somb);
            using (var br = new SolidBrush(C(238, 236, 226))) g.FillPolygon(br, pts);
            using (var tinta = new Pen(C(22, 22, 26), 3) { LineJoin = LineJoin.Round }) g.DrawPolygon(tinta, pts);
            using (var br = new SolidBrush(C(170, 150, 172, 186))) g.FillRectangle(br, x + 14, y - 8, 30, 12);
        }

        // tarjeta de papel con borde de tinta irregular; al pasar el ratón, rosa lengua
        public override float MargenBoton => 6;
        public override float SombraBoton => 3;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(22, 23, 28) : C(34, 36, 42));
            var r = new Random((b.Text.GetHashCode() & 0x7fffffff) % 9973);
            Func<float> j = () => (float)((r.NextDouble() - 0.5) * 3 * Z);
            float x1 = 2 * Z, y1 = 2 * Z, x2 = W - 5 * Z, y2 = H - 5 * Z;
            var pts = new PointF[4];
            pts[0] = new PointF(x1 + j(), y1 + j()); pts[1] = new PointF(x2 + j(), y1 + j());
            pts[2] = new PointF(x2 + j(), y2 + j()); pts[3] = new PointF(x1 + j(), y2 + j());
            var somb = pts.Select(p => new PointF(p.X + 3 * Z, p.Y + 3 * Z)).ToArray();
            using (var br = new SolidBrush(C(12, 12, 16))) g.FillPolygon(br, somb);
            using (var br = new SolidBrush(hover ? C(226, 128, 146) : C(238, 236, 226))) g.FillPolygon(br, pts);
            using (var tinta = new Pen(C(22, 22, 26), 2.5f * Z) { LineJoin = LineJoin.Round }) g.DrawPolygon(tinta, pts);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(22, 22, 26))) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), fmt);
            return true;
        }

        static void ImgAlfa(Graphics g, Image img, double x, double y, double iw, double ih, double alfa)
        {
            if (img == null || alfa <= 0) return;
            var cm = new ColorMatrix { Matrix33 = (float)Math.Min(1.0, alfa) };
            using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(cm);
                g.DrawImage(img, new Rectangle((int)x, (int)y, (int)iw, (int)ih), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
            }
        }

        // ================= clics, vida, estados =================
        public override void ClicActor(string id)
        {
            if (estado == "muerto") { Decir("*Solo queda tierra removida. Algo se mueve ahí debajo.*"); return; }
            if (estado == "posee") { Decir("¡Ñe-he-he! ¡Desde aquí dentro no me pillas!"); return; }
            if (hp > 1 && Rnd.Next(100) < Esquiva)
            {
                P.ActorPose("D", "flip", 800); Sonido("flip");
                P.NuevoFlotante("¡ESQUIVA!", Rnd.Next(480, 580), Rnd.Next(130, 160), C(200, 225, 240), 26, FuenteE);
                Decir(Azar(K.L("Esquiva")));
                return;
            }
            int dano = Rnd.Next(6, 15);
            P.ActorGolpe("D");
            P.NuevoFlotante("-" + dano, Rnd.Next(540, 620), Rnd.Next(120, 160), C(255, 110, 120), 32, FuenteE);
            if (hp <= 1) { Muere(); return; }
            hp -= dano;
            if (hp <= 0) { hp = 1; Posee(); return; }
            Sonidos.De("Guillotina", "golpe");
            Base();
            Decir($"-{dano} HP. {Azar(K.Clic)}");
            Invalidar();
        }
        void Posee()
        {
            int ahora = Environment.TickCount;
            estado = "posee"; fin = ahora + AnimPosee; hasta = fin + Posesion;
            P.ActorPose("D", "posee", AnimPosee + 200); Sonido("posee");
            P.NuevoFlotante("¡POSESIÓN!", 470, 150, C(200, 170, 255), 36, FuenteE);
            DecirFijo(Azar(K.L("Posee")), null, 1500);
            Invalidar();
        }
        void Muere()
        {
            int ahora = Environment.TickCount;
            hp = 0; estado = "muerto"; fin = ahora + AnimMuerte; hasta = fin + Vuelve;
            if (P.Actores.TryGetValue("D", out var a)) a.Base = "main";
            P.ActorPose("D", "muere", AnimMuerte + 300); Sonido("muere");
            P.NuevoFlotante("K.O.", 540, 150, C(255, 110, 120), 48, FuenteE);
            DecirFijo(Azar(K.L("Muere")), null, 2500);
            Invalidar();
        }
        void HacerWisps()
        {
            P.ActorPose("D", "invoca", 2880); Sonido("wisps");
            wispsHasta = Environment.TickCount + Wisps;
            P.NuevoFlotante("¡FUEGOS FATUOS!", 456, 150, C(140, 210, 255), 24, FuenteE);
            Decir(Azar(K.L("Wisps")));
        }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            apps++;
            if (estado != "vivo") { Decir(linea); return; }
            if (apps % 5 == 0) { HacerWisps(); return; }
            if (Rnd.Next(2) == 0)
            {
                int m = Rnd.Next(3, 9); mana += m;
                P.ActorPose("D", "lame", 1840); Sonido("lame");
                P.NuevoFlotante($"+{m} MANÁ", Rnd.Next(470, 540), 150, C(120, 200, 255), 24, FuenteE);
            }
            Decir(linea);
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. *Le da un lametazo mientras carga.* Así carga más rápido. Creo.");
        public override void NoEncontrada(BotonDef b) { P.ActorPose("D", "flip", 800); Decir($"No encuentro {b.Nombre}. ¡Se ha escondido! ¡Como yo detrás de una lápida! Ñe-he-he."); }
        public override void Idle(int r)
        {
            if (estado != "vivo") Decir(Azar(K.Idle));
            else if (r < 50) { P.ActorPose("D", "flip", 800); Sonido("flip"); Decir(Azar(K.Idle)); }
            else if (r < 60) { P.ActorPose("D", "lame", 1840); Sonido("lame"); Decir(Azar(K.L("Lame"))); }
            else if (r < 66) HacerWisps();
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount;
            P.Actores.TryGetValue("D", out var a);
            if (estado != "vivo")
            {
                if (a != null && a.Visible && ahora >= fin) { a.Visible = false; P.InvalidarEscena(); }
                if (ahora >= hasta)
                {
                    bool volvio = estado == "muerto";
                    if (volvio) hp = max;
                    estado = "vivo";
                    if (a != null) { a.Visible = true; a.Base = "main"; P.ActorPose("D", "flip", 800); }
                    Base();
                    if (volvio) { Sonido("zombie"); DecirFijo(Azar(K.L("Vuelve")), null, 1500); } else { Sonido("suelta"); DecirFijo(Azar(K.L("Suelta")), null, 1500); }
                    Invalidar();
                }
                if (estado == "posee") P.InvalidarEscena();
            }
            if (wispsHasta > 0) { if (ahora >= wispsHasta) wispsHasta = 0; P.InvalidarEscena(); }
        }
    }
}
