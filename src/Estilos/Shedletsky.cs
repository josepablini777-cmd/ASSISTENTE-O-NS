// c00lgui (Estilo 'sfoth'): Shedletsky (Roblox), Sword Fights on the Heights. Cada app es un retador que viene a duelo; marcador de KOs y WOs,
// 1x1x1x1 cada 5 KOs, SLASH, pollo frito, piezas que se rompen y BLAME JOHN. Su música suena de fondo.
// (La intro "Transicion-Shed" queda fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("sfoth")]
    public class Shedletsky : Estilo
    {
        const int TSlash = 5000, TAturde = 3000, TRespawn = 3000, TEscudo = 3000, TCura = 10000;
        const double TRetador = 650, TEnemigo = 640; const int CadaKOs = 5;
        static readonly Color[] ColNoob = { C(245, 205, 48), C(13, 105, 172), C(40, 127, 71) };
        static readonly Color[] ColMalo = { C(22, 26, 24), C(30, 34, 32), C(18, 20, 19) };
        static readonly string[] Nombres = { "Noob{0}", "Guest {0}", "xXSwordMasterXx{0}", "Bloxxer{0}", "BrickBattler{0}", "Telamonfan{0}", "SFOTHpro{0}", "OofLord{0}" };
        static readonly Color[] Camisetas = { C(13, 105, 172), C(196, 40, 28), C(40, 40, 40), C(75, 151, 75), C(160, 95, 53), C(107, 50, 124) };

        class Noob { public double X = 790; public string Fase = "corre"; public int T0; public bool Gana; public string Nombre; public Color Camiseta; }
        class Malo { public double X = 745; public int Aturdido, Golpes; }
        class Pieza { public double X, Y, W, H, VX, VY, Ang, VA; public Color Col; public int T0; }
        class Pwn { public int T0; public double X, Ang; public string Extra; }

        double hp = 100; int kos, wos, racha, pollo = 2, slashT, muerto, escudo, blame, logro, tajo, ult, num, ultTick;
        Noob noob; Malo malo; string kill = "";
        int curaHasta, curaUlt; bool curando;
        Pwn pwned;
        List<Pieza> piezas = new List<Pieza>();
        Image fondo;
        MusicaFondo musica = new MusicaFondo(@"skins\shedletsky\musica.mp3", 0.45);

        public override void Entrar()
        {
            hp = 100; kos = 0; wos = 0; racha = 0; pollo = 2; slashT = 0; muerto = 0; escudo = 0; blame = 0; logro = 0; tajo = 0; num = 0; ultTick = 0;
            noob = null; malo = null; kill = ""; curando = false; pwned = null; piezas.Clear(); ult = Environment.TickCount;
            fondo = Img(K.S("FondoImg"));
            Actores();
        }
        public override void Salir()
        {
            musica.Off();
            fondo?.Dispose(); fondo = null;
        }
        // ================= intro: Transicion-Shed =================
        const int ShMapa = 2600, ShClasico = 5800, ShBlame = 8800, ShFin = 11600;
        public override bool Intro(string msg)
        {
            Image mapa = Img(K.S("IntroMapa")), clasico = Img(@"skins\shedletsky\clasico.png"), tajoI = Img(@"skins\shedletsky\tajo.png");
            foreach (var i in new[] { mapa, clasico, tajoI }) if (i != null) P.IRecursos.Add(i);
            int t0 = 0; var hechos = new HashSet<int>();
            P.IntroOverlay(400, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                if (ms < ShMapa)
                {
                    g.Clear(C(46, 46, 46));
                    double q = Math.Min(1.0, ms / (double)(ShMapa - 300));
                    float cx = W / 2, cy = H / 2 - 20;
                    if (mapa != null) { g.DrawImage(mapa, new Rectangle((int)(cx - 150), (int)(cy - 98), 132, 74)); g.DrawRectangle(Pens.White, (int)(cx - 150), (int)(cy - 98), 132, 74); }
                    using (var f = FntP("Arial", 12, FontStyle.Bold)) g.DrawString("Sword Fights on the Heights IV", f, Brushes.White, cx - 8, cy - 96);
                    using (var f = FntP("Arial", 9)) using (var br = new SolidBrush(C(200, 200, 200))) g.DrawString("por Shedletsky", f, br, cx - 8, cy - 72);
                    using (var br = new SolidBrush(C(30, 30, 30))) g.FillRectangle(br, cx - 150, cy + 10, 300, 10);
                    using (var br = new SolidBrush(C(70, 160, 255))) g.FillRectangle(br, cx - 150, cy + 10, (float)(300 * q), 10);
                    string txt = q < 0.4 ? "Conectando con el servidor..." : q < 0.8 ? "Cargando ladrillos..." : "Uniéndose a la partida...";
                    using (var f = FntP("Arial", 9, FontStyle.Bold)) g.DrawString(txt, f, Brushes.White, cx - 150, cy + 26);
                    for (int i = 0; i < 8; i++)
                    {
                        double an = i * Math.PI / 4 + ms / 160.0; int al = 60 + 24 * ((i + ms / 120) % 8);
                        using (var br = new SolidBrush(Color.FromArgb(Math.Min(255, al), 255, 255, 255))) g.FillEllipse(br, (float)(cx + 132 + Math.Cos(an) * 9), (float)(cy + 30 + Math.Sin(an) * 9), 4, 4);
                    }
                }
                else if (ms < ShClasico)
                {
                    double q = (ms - ShMapa) / (double)(ShClasico - ShMapa);
                    g.Clear(Color.Black);
                    if (mapa != null) DibujarCubriendo(g, mapa, W, H, (float)(1.05 + 0.18 * q), 0.5f, 0.4f);
                    if (ms - ShMapa < 200) using (var br = new SolidBrush(Color.FromArgb((int)(255 * (1 - (ms - ShMapa) / 200.0)), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                    int al = (int)(255 * Math.Min(1.0, Math.Max(0.0, (ms - ShMapa - 300) / 400.0)));
                    if (al > 0)
                    {
                        TextoContorno(g, "SWORD FIGHTS", "Arial Black", 44, 40, 60, C(255, 255, 255), 8, al);
                        TextoContorno(g, "ON THE HEIGHTS IV", "Arial Black", 34, 44, 112, C(255, 214, 70), 7, al);
                    }
                }
                else if (ms < ShBlame)
                {
                    int q = ms - ShClasico;
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), C(110, 170, 230), C(230, 240, 250), 90f)) g.FillRectangle(br, 0, 0, W, H);
                    using (var br = new SolidBrush(C(80, 160, 70))) g.FillRectangle(br, 0, H - 40, W, 40);
                    if (clasico != null)
                    {
                        double es = 1 - Math.Pow(1 - Math.Min(1.0, q / 500.0), 3), nh = H * 0.86, nw = clasico.Width * nh / clasico.Height;
                        g.DrawImage(clasico, (float)(W * 0.26 - nw / 2), (float)(H - 30 - nh + (1 - es) * 200), (float)nw, (float)nh);
                    }
                    var lineas = new[] { "Shedletsky", "John James Shedletsky, III", "Admin y Director Creativo de Roblox (2006-2014)", "El cuarto ingeniero que contrató Roblox", "Creador de Sword Fights on the Heights", "Campeón del concurso anual de comer pollo" };
                    float yy = 40;
                    for (int i = 0; i < lineas.Length; i++)
                    {
                        int ti = q - 300 - i * 300; if (ti < 0) break;
                        int al = (int)(255 * Math.Min(1.0, ti / 250.0));
                        if (i == 0) { TextoContorno(g, lineas[i], "Arial Black", 30, (float)(W * 0.48), yy, C(255, 255, 255), 6, al); yy += 50; }
                        else { TextoContorno(g, lineas[i], "Arial", 13, (float)(W * 0.48), yy, C(255, 255, 255), 4, al); yy += 26; }
                    }
                }
                else
                {
                    int q = ms - ShBlame;
                    g.Clear(Color.Black);
                    if (mapa != null) DibujarCubriendo(g, mapa, W, H, 1.3f, 0.6f, 0.3f);
                    using (var br = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                    if (q < 150) using (var br = new SolidBrush(Color.FromArgb((int)(255 * (1 - q / 150.0)), 255, 255, 255))) g.FillRectangle(br, 0, 0, W, H);
                    if (tajoI != null) { double nh = H * 1.0, nw = tajoI.Width * nh / tajoI.Height; g.DrawImage(tajoI, (float)(W * 0.72 - nw / 2), (float)(H - nh + 8), (float)nw, (float)nh); }
                    if (q > 500)
                    {
                        double qs = Math.Min(1.0, (q - 500) / 160.0), sc = 2.2 - 1.2 * qs;
                        var gs = g.Save(); g.TranslateTransform((float)(W * 0.3), (float)(H * 0.5)); g.RotateTransform(-12); g.ScaleTransform((float)sc, (float)sc);
                        int al = (int)(255 * qs);
                        using (var br = new SolidBrush(Color.FromArgb((int)(al * 0.4), 255, 255, 255))) g.FillRectangle(br, -160, -46, 320, 92);
                        using (var pr = new Pen(Color.FromArgb(al, 210, 30, 30), 6)) { g.DrawRectangle(pr, -160, -46, 320, 92); g.DrawRectangle(pr, -150, -36, 300, 72); }
                        using (var f = FntP("Georgia", 28, FontStyle.Bold)) using (var br = new SolidBrush(Color.FromArgb(al, 210, 30, 30))) g.DrawString("BLAME JOHN.", f, br, -146, -28);
                        g.Restore(gs);
                    }
                    double qf = (ms - (ShFin - 400)) / 400.0;
                    if (qf > 0) using (var br = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1.0, qf)), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                }
            }, (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; musica.On(); }
                int ms = Environment.TickCount - t0;
                foreach (var ev in new[] { (ShMapa, "espada"), (ShClasico, "ko"), (ShBlame, "tajo"), (ShBlame + 600, "boom") })
                    if (ms >= ev.Item1 && hechos.Add(ev.Item1)) Sonido(ev.Item2);
                if (ms > ShFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= (int)(ov.Height / 5);
            }, msg);
            return true;
        }

        void Actores() { if (P.Actores.TryGetValue("S", out var a)) a.Visible = muerto == 0; }
        void Inv() => P.InvalidarEscena();

        // ================= pintar =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(40, 40, 44));
            ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.5f);
            Degradado(g, 0, 0, 420, H, C(200, 24, 24, 28), C(150, 24, 24, 28), 0);
            Degradado(g, 420, 0, 90, H, C(150, 24, 24, 28), C(0, 24, 24, 28), 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 8))
            {
                using (var br = new SolidBrush(C(150, 0, 0, 0))) g.FillPath(br, pan);
                using (var pen = new Pen(C(160, 255, 255, 255), 1.5f)) g.DrawPath(pen, pan);
            }
            Degradado(g, 0, 0, W, 52, C(30, 90, 170), C(10, 40, 90), 90);
            using (var br = new SolidBrush(C(140, 200, 255))) g.FillRectangle(br, 0, 50, W, 2);
            using (var br = new SolidBrush(C(5, 20, 50))) g.FillRectangle(br, 0, 52, W, 3);

            P.PintarActores(g);
            Pintar(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }
        // bocadillo de chat del Roblox clásico
        void Burbuja(Graphics g)
        {
            var b = K.Burbuja; if (b.IsEmpty) return;
            float x = b.X - 6, y = b.Y - 4, w = b.Width + 12, h = b.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var r = RutaRedonda(x, y, w, h, 8))
            {
                using (var br = new SolidBrush(C(245, 255, 255, 255))) g.FillPath(br, r);
                using (var pen = new Pen(C(150, 150, 150), 1.2f)) g.DrawPath(pen, r);
            }
            using (var br = new SolidBrush(C(245, 255, 255, 255))) g.FillPolygon(br, new[] { new PointF(x + 70, y), new PointF(x + 92, y), new PointF(x + 74, y - 10) });
        }

        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(20, 60, 120) : C(30, 30, 34));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 4 * Z)))
            {
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, (int)W, (int)H), hover ? C(255, 255, 255) : C(238, 238, 238), hover ? C(214, 228, 250) : C(186, 186, 190), 90f)) g.FillPath(br, rr);
                using (var pen = new Pen(hover ? C(50, 120, 220) : C(80, 80, 84), 1.4f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(20, 20, 20))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }

        static void Bloque(Graphics g, double x, double y, double w, double h, Color c, int alfa)
        {
            using (var br = new SolidBrush(Color.FromArgb(alfa, c.R, c.G, c.B))) g.FillRectangle(br, (float)x, (float)y, (float)w, (float)h);
            using (var pen = new Pen(Color.FromArgb(alfa, 20, 20, 20), 1)) g.DrawRectangle(pen, (float)x, (float)y, (float)w, (float)h);
        }
        // un personaje de Roblox clásico (R6) dibujado a bloques: un noob o 1x1x1x1
        static void Bloxian(Graphics g, double cx, double bas, double alto, bool malo, double swing, int alfa, double paso = 0.0, Color? camiseta = null)
        {
            var col = malo ? ColMalo : ColNoob;
            if (camiseta.HasValue) col = new[] { col[0], camiseta.Value, col[2] };
            double u = alto, pz = 0.05 * u * paso;
            Bloque(g, cx - 0.19 * u, bas - 0.4 * u - pz, 0.18 * u, 0.4 * u, col[2], alfa);
            Bloque(g, cx + 0.01 * u, bas - 0.4 * u + pz, 0.18 * u, 0.4 * u, col[2], alfa);
            Bloque(g, cx - 0.19 * u, bas - 0.78 * u, 0.38 * u, 0.38 * u, col[1], alfa);
            Bloque(g, cx + 0.19 * u, bas - 0.78 * u, 0.17 * u, 0.38 * u, col[0], alfa);
            var st = g.Save(); g.TranslateTransform((float)(cx - 0.28 * u), (float)(bas - 0.76 * u)); g.RotateTransform((float)(-20 - 80 * swing));
            Bloque(g, -0.085 * u, 0, 0.17 * u, 0.38 * u, col[0], alfa);
            var hoja = malo ? Color.FromArgb(alfa, 70, 230, 90) : Color.FromArgb(alfa, 190, 196, 204);
            using (var br = new SolidBrush(Color.FromArgb(alfa, 90, 60, 30))) g.FillRectangle(br, (float)(-0.03 * u), (float)(0.36 * u), (float)(0.06 * u), (float)(0.08 * u));
            using (var br = new SolidBrush(hoja)) g.FillRectangle(br, (float)(-0.025 * u), (float)(0.44 * u), (float)(0.05 * u), (float)(0.42 * u));
            if (malo) using (var br = new SolidBrush(Color.FromArgb((int)(alfa * 0.25), 70, 255, 90))) g.FillRectangle(br, (float)(-0.06 * u), (float)(0.42 * u), (float)(0.12 * u), (float)(0.46 * u));
            g.Restore(st);
            Bloque(g, cx - 0.11 * u, bas - 1.0 * u, 0.22 * u, 0.22 * u, col[0], alfa);
            if (malo)
            {
                foreach (var ox in new[] { -0.06, 0.03 }) using (var br = new SolidBrush(Color.FromArgb(alfa, 90, 255, 110))) g.FillRectangle(br, (float)(cx + ox * u), (float)(bas - 0.92 * u), (float)(0.04 * u), (float)(0.03 * u));
                using (var pen = new Pen(Color.FromArgb((int)(alfa * 0.6), 70, 255, 90), 1.5f)) g.DrawRectangle(pen, (float)(cx - 0.2 * u), (float)(bas - 1.0 * u), (float)(0.4 * u), (float)(1.0 * u));
            }
            else
            {
                foreach (var ox in new[] { -0.05, 0.03 }) using (var br = new SolidBrush(Color.FromArgb(alfa, 20, 20, 20))) g.FillEllipse(br, (float)(cx + ox * u), (float)(bas - 0.92 * u), (float)(0.025 * u), (float)(0.04 * u));
                using (var pen = new Pen(Color.FromArgb(alfa, 20, 20, 20), 1.5f)) g.DrawArc(pen, (float)(cx - 0.05 * u), (float)(bas - 0.9 * u), (float)(0.1 * u), (float)(0.06 * u), 20, 140);
            }
        }

        void Pintar(Graphics g)
        {
            int ahora = Environment.TickCount; g.SmoothingMode = SmoothingMode.AntiAlias;
            if (malo != null)
            {
                var m = malo; int tiemb = m.Aturdido > 0 && !App.Aj.Epilepsia ? Rnd.Next(-2, 3) : 0;
                using (var br = new SolidBrush(C(60, 70, 255, 90))) g.FillEllipse(br, (float)(m.X - 50), 200, 100, 80);
                Bloxian(g, m.X + tiemb, 274, 124, true, m.Aturdido > 0 ? 0.0 : 0.4 + 0.3 * Math.Sin(ahora / 300.0), 255);
                if (m.Aturdido > 0) for (int i = 0; i < 3; i++) { double an = ahora / 250.0 + i * 2.1; TextoContorno(g, "★", "Segoe UI Symbol", 12, (float)(m.X - 6 + Math.Cos(an) * 22), (float)(138 + Math.Sin(an) * 6), C(255, 240, 120), 3); }
                using (var f = FntP("Arial Black", 7)) using (var br = new SolidBrush(C(110, 255, 130))) g.DrawString("1x1x1x1", f, br, (float)(m.X - 26), 134);
            }
            if (noob != null)
            {
                var n = noob; double sw = n.Fase == "duelo" ? Math.Min(1.0, (ahora - n.T0) / 300.0) : 0.2 + 0.2 * Math.Sin(ahora / 80.0);
                double pasoN = n.Fase == "corre" || n.Fase == "huye" ? Math.Sin(ahora / 60.0) : 0.0;
                Bloxian(g, n.X, 274, 110, false, sw, 255, pasoN, n.Camiseta);
                using (var f = FntP("Arial", 7, FontStyle.Bold)) g.DrawString(n.Nombre, f, Brushes.White, (float)(n.X - 22), 150);
            }
            if (ahora - tajo < 400)
            {
                double q = (ahora - tajo) / 400.0; int al = (int)(230 * (1 - q));
                using (var p1 = new Pen(Color.FromArgb(al, 220, 230, 255), (float)(10 * (1 - q) + 2)) { StartCap = LineCap.Round, EndCap = LineCap.ArrowAnchor })
                    g.DrawArc(p1, 480, 80, 260, 200, -70, (float)(140 * Math.Min(1.0, q * 3)));
            }
            foreach (var p in piezas)
            {
                int al = (int)(255 * Math.Max(0.0, 1 - (ahora - p.T0 - 1000) / 600.0)); if (al > 255) al = 255;
                var st = g.Save(); g.TranslateTransform((float)p.X, (float)p.Y); g.RotateTransform((float)p.Ang);
                using (var br = new SolidBrush(Color.FromArgb(al, p.Col.R, p.Col.G, p.Col.B))) g.FillRectangle(br, (float)(-p.W / 2), (float)(-p.H / 2), (float)p.W, (float)p.H);
                using (var pen = new Pen(Color.FromArgb(al, 20, 20, 20), 1)) g.DrawRectangle(pen, (float)(-p.W / 2), (float)(-p.H / 2), (float)p.W, (float)p.H);
                g.Restore(st);
            }
            if (pwned != null && ahora - pwned.T0 < 1500)
            {
                double q = (ahora - pwned.T0) / 1500.0; int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, (1 - q) * 4)));
                double sc = 1.0 + 0.7 * Math.Max(0.0, 1 - q * 7), sube = 18 * q;
                var gs = g.Save(); g.TranslateTransform((float)Math.Min(690, Math.Max(560, pwned.X)), (float)(150 - sube)); g.RotateTransform((float)pwned.Ang); g.ScaleTransform((float)sc, (float)sc);
                TextoContorno(g, "PWNED!", "Arial Black", 30, -78, -22, C(255, 214, 40), 7, al);
                if (!string.IsNullOrEmpty(pwned.Extra)) TextoContorno(g, pwned.Extra, "Arial Black", 14, -62, 14, C(255, 120, 60), 4, al);
                g.Restore(gs);
            }
            if (escudo > ahora)
            {
                double lat = App.Aj.Epilepsia ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 90.0);
                using (var br = new SolidBrush(Color.FromArgb((int)(40 + 50 * lat), 120, 170, 255))) g.FillEllipse(br, 420, 60, 210, 250);
                for (int i = 0; i < 10; i++) { double an = ahora / 300.0 + i * 0.63; g.FillEllipse(Brushes.White, (float)(525 + Math.Cos(an) * 96), (float)(186 + Math.Sin(an * 1.3) * 110), 4, 4); }
            }
            if (curando) for (int i = 0; i < 4; i++) { double u = ((ahora / 900.0) + i * 0.25) % 1.0; TextoContorno(g, "+", "Arial Black", 14, 470 + i * 28, (float)(240 - 120 * u), C(90, 230, 90), 3, (int)(255 * (1 - u))); }
            // marcador clásico de Roblox
            int lx = 612, ly = 58;
            using (var br = new SolidBrush(C(150, 0, 0, 0))) g.FillRectangle(br, lx, ly, 140, 34);
            using (var fh = FntP("Arial", 7, FontStyle.Bold))
            {
                using (var br = new SolidBrush(C(200, 200, 200))) { g.DrawString("Player", fh, br, lx + 4, ly + 2); g.DrawString("KOs   WOs", fh, br, lx + 84, ly + 2); }
                g.DrawString("Shedletsky", fh, Brushes.White, lx + 4, ly + 18);
                g.DrawString(kos.ToString(), fh, Brushes.White, lx + 88, ly + 18);
                g.DrawString(wos.ToString(), fh, Brushes.White, lx + 118, ly + 18);
            }
            if (ahora - logro < 3000)
            {
                int al = (int)(255 * Math.Min(1.0, (3000 - (ahora - logro)) / 500.0));
                using (var br = new SolidBrush(Color.FromArgb((int)(al * 0.85), 20, 20, 20))) g.FillRectangle(br, 430, 100, 300, 40);
                using (var pen = new Pen(Color.FromArgb(al, 255, 200, 60), 2)) g.DrawRectangle(pen, 430, 100, 300, 40);
                using (var f = FntP("Arial Black", 10)) using (var br = new SolidBrush(Color.FromArgb(al, 255, 214, 80))) g.DrawString("¡LOGRO: BLAME JOHN!", f, br, 444, 103);
                using (var f = FntP("Arial", 7.5, FontStyle.Bold)) using (var br = new SolidBrush(Color.FromArgb(al, 230, 230, 230))) g.DrawString("Aturde a 1x1x1x1 tres veces", f, br, 446, 123);
            }
            double qb = (ahora - blame) / 1900.0;
            if (qb >= 0 && qb < 1)
            {
                int al = (int)(255 * Math.Min(1.0, (1 - qb) * 3)); double sc = 1.0 + 0.6 * Math.Max(0.0, 1 - qb * 8);
                var st = g.Save(); g.TranslateTransform(580, 170); g.RotateTransform(-12); g.ScaleTransform((float)sc, (float)sc);
                using (var br = new SolidBrush(Color.FromArgb((int)(al * 0.35), 255, 255, 255))) g.FillRectangle(br, -150, -42, 300, 84);
                using (var pr = new Pen(Color.FromArgb(al, 210, 30, 30), 5)) { g.DrawRectangle(pr, -150, -42, 300, 84); g.DrawRectangle(pr, -142, -34, 284, 68); }
                using (var f = FntP("Georgia", 26, FontStyle.Bold)) using (var br = new SolidBrush(Color.FromArgb(al, 210, 30, 30))) g.DrawString("BLAME JOHN.", f, br, -138, -26);
                g.Restore(st);
            }
            // abajo: vida, SLASH, pollos y el último KO
            TextoContorno(g, "SWORD FIGHTS ON THE HEIGHTS IV", "Arial Black", 11, 14, 266, C(255, 255, 255), 3);
            using (var br = new SolidBrush(C(190, 20, 20))) g.FillRectangle(br, 14, 286, 200, 11);
            using (var br = new SolidBrush(C(40, 200, 40))) g.FillRectangle(br, 14, 286, (float)(200 * hp / 100.0), 11);
            using (var pen = new Pen(C(20, 20, 20), 1)) g.DrawRectangle(pen, 14, 286, 200, 11);
            using (var f = FntP("Arial", 6.5, FontStyle.Bold)) g.DrawString("Health  " + (int)hp, f, Brushes.White, 18, 285);
            double cd = Math.Max(0.0, (slashT - ahora) / (double)TSlash);
            using (var br = new SolidBrush(C(40, 40, 40))) g.FillRectangle(br, 224, 284, 70, 15);
            using (var br = new SolidBrush(cd > 0 ? C(90, 90, 90) : C(70, 140, 230))) g.FillRectangle(br, 224, 284, (float)(70 * (1 - cd)), 15);
            using (var f = FntP("Arial Black", 7))
            {
                g.DrawString("SLASH", f, Brushes.White, 238, 285);
                using (var br = new SolidBrush(C(255, 200, 110))) g.DrawString("POLLO ×" + pollo, f, br, 302, 285);
            }
            if (!string.IsNullOrEmpty(kill)) using (var f = FntP("Arial", 7, FontStyle.Bold)) using (var br = new SolidBrush(C(220, 220, 220))) g.DrawString(kill, f, br, 14, 302);
        }

        // ================= lógica =================
        void Romper(double cx, double bas, double alto, Color[] colores)
        {
            int ahora = Environment.TickCount;
            double[][] partes = { new[] { 0, -0.89, 0.22, 0.22, 0 }, new[] { 0, -0.56, 0.38, 0.38, 1 }, new[] { -0.28, -0.56, 0.18, 0.38, 0 }, new[] { 0.28, -0.56, 0.18, 0.38, 0 }, new[] { -0.1, -0.19, 0.18, 0.4, 2 }, new[] { 0.1, -0.19, 0.18, 0.4, 2 } };
            foreach (var p in partes)
                piezas.Add(new Pieza { X = cx + p[0] * alto, Y = bas + p[1] * alto, W = p[2] * alto, H = p[3] * alto, Col = colores[(int)p[4]], VX = (Rnd.NextDouble() - 0.5) * 260, VY = -120 - Rnd.NextDouble() * 200, VA = (Rnd.NextDouble() - 0.5) * 600, T0 = ahora });
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            ult = Environment.TickCount;
            if (muerto > 0 || noob != null) { Decir(linea); return; }
            num++;
            noob = new Noob { T0 = Environment.TickCount, Gana = Rnd.Next(100) < 85, Nombre = string.Format(Azar(Nombres), Rnd.Next(10, 9999)), Camiseta = Camisetas[Rnd.Next(Camisetas.Length)] };
            Sonido("espada");
            if (Rnd.Next(100) < 45) Decir(linea);
            Inv();
        }
        public override void AbreWeb(BotonDef b) => Decir($"¿No tienes {b.Nombre}? Te abro la web. ...Blame John.");
        public override void NoEncontrada(BotonDef b) => Blame();
        public override void AlRomperse() => Blame();
        void Blame()
        {
            blame = Environment.TickCount; Sonido("boom");
            Decir(Azar(K.L("Blame"))); Inv();
        }
        void AparecerMalo()
        {
            if (malo != null || muerto > 0) return;
            malo = new Malo();
            Sonido("aparece"); DecirFijo(Azar(K.L("Enemigo")), "x");
        }
        public override void ClicActor(string id)
        {
            int ahora = Environment.TickCount;
            if (muerto > 0) return;
            if (id == "P")
            {
                if (hp >= 100) { Decir(Azar(K.L("Lleno"))); return; }
                if (pollo <= 0) { Decir(Azar(K.L("SinPollo"))); return; }
                pollo--; hp = Math.Min(100.0, hp + 5); curando = true; curaHasta = ahora + TCura; curaUlt = ahora;
                P.ActorPose("S", "come", 2600); Sonido("comer");
                P.NuevoFlotante("+5", 470, 120, C(90, 230, 90), 18, "Arial Black");
                Decir(Azar(K.L("Pollo"))); Inv(); return;
            }
            if (id != "S") return;
            if (ahora < slashT) return;
            slashT = ahora + TSlash;
            P.ActorPose("S", "tajo", 900); Sonido("tajo");
            tajo = ahora;
            if (malo != null && malo.X <= 735 && malo.Aturdido == 0)
            {
                var m = malo; m.Aturdido = ahora + TAturde; m.X = Math.Min(745.0, m.X + 40); m.Golpes++;
                Sonido("aturde"); P.NuevoFlotante("ATURDIDO", 640, 90, C(120, 255, 140), 16, "Arial Black");
                if (m.Golpes >= 3)
                {
                    Romper(m.X, 274, 120, ColMalo); Sonido("romper"); malo = null; kos++; logro = ahora; kill = "Shedletsky KO'd 1x1x1x1";
                    DecirFijo(Azar(K.L("Vence")), "x");
                }
                else Decir(Azar(K.L("Slash")));
            }
            else if (Rnd.Next(100) < 50) Decir(Azar(K.L("SlashFallo")));
            Inv();
        }
        void Muere()
        {
            int ahora = Environment.TickCount;
            muerto = ahora + TRespawn; wos++; racha = 0; hp = 0; curando = false; malo = null; noob = null;
            Romper(525, 300, 200, new[] { C(245, 205, 48), C(236, 236, 236), C(40, 110, 200) });
            if (P.Actores.TryGetValue("S", out var a)) a.Visible = false;
            Sonido("romper"); DecirFijo(Azar(K.L("Wo")), "x");
        }
        public override void Idle(int r)
        {
            if (muerto > 0 || noob != null || malo != null) return;
            Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount;
            double d = ultTick != 0 ? Math.Min(0.2, (ahora - ultTick) / 1000.0) : 0.05; ultTick = ahora;
            musica.Tick();
            bool anim = false;
            if (noob != null)
            {
                var n = noob; anim = true;
                if (n.Fase == "corre")
                {
                    n.X -= 300 * d;
                    if (n.X <= TRetador) { n.X = TRetador; n.Fase = "duelo"; n.T0 = ahora; P.ActorPose("S", "tajo", 800); Sonido("lunge"); }
                }
                else if (n.Fase == "duelo" && ahora - n.T0 <= 380)
                {
                    if (P.Actores.TryGetValue("S", out var a)) a.OX = (int)(40 * Math.Sin((ahora - n.T0) / 380.0 * Math.PI));
                }
                else if (n.Fase == "duelo" && ahora - n.T0 > 380)
                {
                    if (n.Gana)
                    {
                        Romper(n.X, 274, 110, ColNoob); Sonido("romper"); Sonido("ko");
                        kos++; racha++; kill = "Shedletsky KO'd " + n.Nombre; noob = null;
                        if (P.Actores.TryGetValue("S", out var a)) a.OX = 0;
                        string extra = racha >= 8 ? "¡LEGENDARIO!" : racha >= 5 ? "¡IMPARABLE!" : racha >= 3 ? $"¡RACHA ×{racha}!" : "";
                        pwned = new Pwn { T0 = ahora, X = n.X, Extra = extra, Ang = (Rnd.NextDouble() - 0.5) * 16 };
                        if (extra != "" && (racha == 3 || racha == 5 || racha == 8)) DecirFijo(Azar(K.L("Racha")), "x"); else if (Rnd.Next(100) < 55) Decir(Azar(K.L("Ko")));
                        if (kos % CadaKOs == 0) AparecerMalo();
                    }
                    else
                    {
                        hp = Math.Max(0.0, hp - 30); P.ActorGolpe("S"); Sonido("dano"); kill = n.Nombre + " le ha dado a Shedletsky";
                        P.NuevoFlotante("-30", 480, 110, C(255, 80, 70), 20, "Arial Black"); n.Fase = "huye";
                        if (hp <= 0) Muere(); else Decir(Azar(K.L("Golpeado")));
                    }
                }
                else if (n.Fase == "huye") { n.X += 260 * d; if (n.X > 800) noob = null; }
            }
            if (malo != null)
            {
                var m = malo; anim = true;
                if (m.Aturdido > 0) { if (ahora >= m.Aturdido) m.Aturdido = 0; }
                else
                {
                    m.X -= 18 * d;
                    if (m.X <= TEnemigo)
                    {
                        hp = Math.Max(0.0, hp - 30); P.ActorGolpe("S"); Sonido("dano"); m.X = 745;
                        P.NuevoFlotante("-30 VENENO", 470, 110, C(110, 255, 110), 16, "Arial Black");
                        if (hp <= 0) Muere(); else Decir(Azar(K.L("Golpeado")));
                    }
                }
            }
            if (curando)
            {
                hp = Math.Min(100.0, hp + 25.0 * (ahora - curaUlt) / TCura); curaUlt = ahora;
                if (ahora >= curaHasta || hp >= 100) { curando = false; Sonido("curar"); }
                anim = true;
            }
            if (muerto > 0 && ahora >= muerto)
            {
                muerto = 0; hp = 100; pollo = 2; escudo = ahora + TEscudo;
                Actores(); Sonido("espada"); DecirFijo(Azar(K.L("Respawn")), "x");
            }
            for (int i = piezas.Count - 1; i >= 0; i--)
            {
                var p = piezas[i];
                if (ahora - p.T0 > 1600) { piezas.RemoveAt(i); continue; }
                p.VY += 700 * d; p.X += p.VX * d; p.Y += p.VY * d; p.Ang += p.VA * d;
                if (p.Y > 290) { p.Y = 290; p.VY = -p.VY * 0.3; p.VX *= 0.6; p.VA *= 0.5; }
            }
            if ((pwned != null && ahora - pwned.T0 < 1600) || piezas.Count > 0 || muerto > 0 || escudo > ahora || ahora - blame < 1900 || ahora - logro < 3000 || ahora - tajo < 400) anim = true;
            if (anim) Inv();
        }
    }
}
