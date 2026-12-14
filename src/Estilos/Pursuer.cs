// c00lgui (Estilo 'dod'): Pursuer, de Die of Death. Bosque de noche, zarpazos, sangre, aullido, acecho invisible (solo se ven
// sus ojos verdes), presas y estamina. Intro "Transicion-DoD": la presentación del juego y su logo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("dod")]
    public class Pursuer : Estilo
    {
        class Efecto { public double X, Y, VX, VY, R; public int A, T; }

        // estado que sobrevive al cambio de skin
        static int presas, rojoFx; static double estamina = 110.0; static bool acechando;
        static readonly List<Efecto> zarpas = new List<Efecto>(), ondas = new List<Efecto>(), gotas = new List<Efecto>();

        Timer acechoTimer; Image logo; int acc;

        public override void Entrar()
        {
            logo = Img(K.S("TituloImg"));
            acechoTimer = new Timer { Interval = 5000 };
            acechoTimer.Tick += (s, e) => P.Seguro(() => { acechoTimer.Stop(); if (acechando) Desacecho(); });
        }
        public override void Salir()
        {
            if (acechoTimer != null) { acechoTimer.Stop(); acechoTimer.Dispose(); acechoTimer = null; }
            if (logo != null) { logo.Dispose(); logo = null; }
            Sacudidor.Parar();
            acechando = false; zarpas.Clear(); ondas.Clear(); gotas.Clear(); rojoFx = 0;
        }

        // ================= la intro (Transicion-DoD) =================
        public override bool Intro(string msg)
        {
            var dGif = Img(K.S("IntroImg")); var dLogo = Img(K.S("TituloImg"));
            var info = dGif != null ? GifInfo(dGif) : (1, new[] { 100 });
            int dur = 0; foreach (var d in info.Item2) dur += d;
            int dFin = (int)(Math.Min(4200, dur) / 45);
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.Clear(Color.Black);
                if (dGif != null)
                {
                    int ms = Math.Min(p, dFin) * 45, ac = 0, fr = 0;
                    for (int i = 0; i < info.Item1; i++) { ac += info.Item2[i]; if (ac > ms) { fr = i; break; } fr = i; }
                    if (info.Item1 > 1) dGif.SelectActiveFrame(new System.Drawing.Imaging.FrameDimension(dGif.FrameDimensionsList[0]), fr);
                    ImagenCubrir(g, dGif, 0, 0, W, H, 0.5f, 0.5f);
                }
                g.FillRectangle(Brushes.Black, 0, 0, W, 26); g.FillRectangle(Brushes.Black, 0, H - 26, W, 26);
                if (p >= dFin)
                {
                    int q = p - dFin;
                    using (var b = new SolidBrush(Color.FromArgb(Math.Min(200, q * 25), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                    if (dLogo != null)
                    {
                        double esc = Math.Max(1.0, 2.2 - q * 0.25), lw = 420 * esc, lh = lw * dLogo.Height / dLogo.Width;
                        int sx = 0; if (q < 6) sx = Rnd.Next(-6, 7);
                        g.DrawImage(dLogo, (float)(W / 2.0 - lw / 2 + sx), (float)(80 - lh / 2 + 30), (float)lw, (float)lh);
                    }
                    const string fr2 = "\"AHH, FRESH MEAT!\"";
                    if (q >= 5) TextoContorno(g, fr2, "Arial Black", 30, W / 2f - AnchoTexto(fr2, "Arial Black", 30) / 2, 200, C(255, 52, 41), 6);
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) Sonido("intro");
                if (p == dFin) Sonido("aullido");
                if (p > dFin + 22) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(dFin + 28, pintar, alTick, msg);
            P.IRecursos.Add(dGif); P.IRecursos.Add(dLogo);
            return true;
        }

        // ================= la caza =================
        void Zarpas(int n) { for (int i = 0; i < n; i++) zarpas.Add(new Efecto { X = Rnd.Next(430, 700), Y = Rnd.Next(80, 200), A = Rnd.Next(-35, 35), T = 32 }); }
        void Sangre(int n) { for (int i = 0; i < n; i++) gotas.Add(new Efecto { X = Rnd.Next(450, 700), Y = Rnd.Next(90, 190), VX = (Rnd.NextDouble() - 0.5) * 4, VY = -Rnd.NextDouble() * 4, T = 30 }); }
        Actor Pur => P.Actores.TryGetValue("P", out var a) ? a : null;

        void Ataque(string tipo, string texto = null)
        {
            if (P.Ocupado) return;
            if (acechando) { Desacecho(); return; }
            if (estamina < 20 && tipo != "presa") { Decir("*Jadea. Necesita recuperar el aliento.*"); return; }
            var a = Pur;
            switch (tipo)
            {
                case "zarpazo":
                    estamina -= 15; Sonido("zarpazo"); Zarpas(1); if (a != null) a.Dash = 10;
                    Decir(texto ?? "*Zarpazo.* Sus garras cortan como cuchillas.");
                    break;
                case "espada":
                    estamina -= 30; Sonido("espada"); Sonido("corte"); Zarpas(3); Sangre(10); rojoFx = 8; if (a != null) a.Dash = 14;
                    Decir(texto ?? "*Desenvaina la espada negra.* ¡CORTE! *La herida sangra.*");
                    break;
                case "aullido":
                    estamina -= 25; Sonido("aullido"); Sonido("onda");
                    ondas.Add(new Efecto { R = 10.0, T = 34 }); Sacudidor.Sacudir(16);
                    Decir(texto ?? "*AÚLLA.* Nada se atreve a responder a su llamada.");
                    break;
                case "presa":
                    presas++; Sonido("corte"); Zarpas(2); Sangre(6);
                    P.NuevoFlotante("+1 PRESA", 470, 100, C(255, 52, 41), 26, "Arial Black");
                    Decir(texto);
                    break;
            }
            estamina = Math.Max(0, estamina);
            Invalidar();
        }
        void Acecho()
        {
            if (acechando || P.Ocupado) return;
            acechando = true;
            var a = Pur; if (a != null) a.Alfa = 0.06f;
            Sonido("acecho"); Decir("...te veo. *Desaparece entre los árboles.*");
            acechoTimer.Stop(); acechoTimer.Interval = Rnd.Next(3500, 7000); acechoTimer.Start();
            P.InvalidarEscena();
        }
        void Desacecho()
        {
            acechando = false; acechoTimer.Stop();
            var a = Pur; if (a != null) { a.Alfa = 1f; a.Dash = 14; }
            Sonido("zarpazo"); Sonido("corte"); Zarpas(3); Sangre(12); rojoFx = 10; Sacudidor.Sacudir(10);
            P.NuevoFlotante("¡CARNE FRESCA!", 440, 90, C(255, 52, 41), 32, "Arial Black");
            Decir("¡AHH, CARNE FRESCA!");
        }

        public override void ClicActor(string id) => Ataque(Azar(new[] { "zarpazo", "zarpazo", "espada", "aullido" }));
        public override void AlAbrirApp(BotonDef b, string linea) => Ataque("presa", linea);
        public override void Idle(int r)
        {
            if (r < 52) Acecho();
            else if (r < 62) Ataque("aullido");
            else Decir(Azar(K.Idle));
        }

        // Efectos-Caza (la parte de Pursuer), cada 50 ms como el temporizador del fondo
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50;
                bool hay = false;
                for (int i = zarpas.Count - 1; i >= 0; i--) { zarpas[i].T--; hay = true; if (zarpas[i].T <= 0) zarpas.RemoveAt(i); }
                for (int i = ondas.Count - 1; i >= 0; i--) { var o = ondas[i]; o.T--; o.R += 11; hay = true; if (o.T <= 0) ondas.RemoveAt(i); }
                for (int i = gotas.Count - 1; i >= 0; i--) { var o = gotas[i]; o.T--; o.X += o.VX; o.Y += o.VY; o.VY += 0.6; hay = true; if (o.T <= 0) gotas.RemoveAt(i); }
                if (rojoFx > 0) { rojoFx--; hay = true; }
                if (estamina < 110) { estamina = Math.Min(110.0, estamina + 0.3); hay = true; }
                if (acechando) hay = true;
                if (hay) { P.InvalidarEscena(); P.Invalidate(new Rectangle(0, (int)(268 * App.K), (int)(400 * App.K), (int)(40 * App.K))); }
            }
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // el bosque del mapa Treehouse de Die of Death, de noche
            g.Clear(C(6, 12, 8));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.55f, 0.6f);
            using (var b = new SolidBrush(C(120, 4, 14, 18))) g.FillRectangle(b, 0, 0, W, H);
            Degradado(g, 0, 150, W, H - 150, C(0, 160, 200, 180), C(60, 160, 200, 180), 90);
            Degradado(g, 0, 0, 420, H, C(230, 4, 10, 6), C(165, 4, 10, 6), 0);
            Degradado(g, 420, 0, 70, H, C(165, 4, 10, 6), C(0, 4, 10, 6), 0);
            Degradado(g, 400, 210, W - 400, H - 210, C(0, 2, 6, 4), C(200, 2, 6, 4), 90);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillEllipse(b, 535, 252, 140, 16);
            // barra negra con el logo del juego
            using (var b = new SolidBrush(C(245, 4, 8, 6))) g.FillRectangle(b, 0, 0, W, 52);
            using (var b = new SolidBrush(C(0, 130, 91))) g.FillRectangle(b, 0, 52, W, 3);
            using (var b = new SolidBrush(C(255, 52, 41))) g.FillRectangle(b, 0, 55, W, 1);
            if (logo != null) g.DrawImage(logo, 8, 3, 141, 47);

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Pursuer invisible: solo se ven sus ojos verdes
            if (acechando)
            {
                int al = (int)(40 + Math.Sin(Environment.TickCount / 300.0) * 30);
                using (var b = new SolidBrush(Color.FromArgb(al, 60, 255, 190))) foreach (int ex in new[] { 590, 618 }) g.FillEllipse(b, ex, 92, 14, 9);
            }
            // aullido: ondas que se expanden
            foreach (var o in ondas)
            {
                int al = Math.Max(0, Math.Min(255, o.T * 8));
                using (var pen = new Pen(Color.FromArgb(al, 120, 255, 200), 4)) g.DrawEllipse(pen, (float)(605 - o.R), (float)(130 - o.R * 0.6), (float)(2 * o.R), (float)(1.2 * o.R));
            }
            // zarpazos
            foreach (var z in zarpas)
            {
                int al = Math.Max(0, Math.Min(255, z.T * 10));
                var st = g.Save(); g.TranslateTransform((float)z.X, (float)z.Y); g.RotateTransform((float)z.A);
                foreach (int dx in new[] { -14, 0, 14 })
                {
                    using (var p = new Pen(Color.FromArgb(al, 120, 0, 0), 7)) g.DrawLine(p, dx, -40, dx + 10, 40);
                    using (var p = new Pen(Color.FromArgb(al, 255, 70, 60), 3)) g.DrawLine(p, dx, -40, dx + 10, 40);
                }
                g.Restore(st);
            }
            foreach (var o in gotas) using (var b = new SolidBrush(Color.FromArgb(Math.Min(255, o.T * 10), 190, 10, 20))) g.FillEllipse(b, (float)o.X, (float)o.Y, 6, 8);
            if (rojoFx > 0) using (var b = new SolidBrush(Color.FromArgb(Math.Min(255, rojoFx * 14), 200, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
            // presas y estamina
            TextoContorno(g, "PRESAS: " + presas, "Arial Black", 14, 16, 276, C(255, 80, 70), 3);
            TextoContorno(g, "ESTAMINA", "Arial Black", 11, 140, 279, C(120, 255, 200), 3);
            using (var b = new SolidBrush(C(10, 30, 22))) g.FillRectangle(b, 222, 281, 160, 11);
            using (var b = new SolidBrush(C(40, 220, 150))) g.FillRectangle(b, 222, 281, (int)(160 * estamina / 110), 11);
            using (var p = new Pen(C(0, 130, 91), 1.5f)) g.DrawRectangle(p, 222, 281, 160, 11);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // bocadillo de texto de Die of Death: negro con borde verde
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4, w = bu.Width + 12, h = bu.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var r = RutaRedonda(x, y, w, h, 14))
            {
                using (var b = new SolidBrush(C(230, 2, 6, 4))) g.FillPath(b, r);
                using (var p = new Pen(C(0, 160, 110), 2.5f)) g.DrawPath(p, r);
            }
            using (var b = new SolidBrush(C(0, 160, 110))) g.FillPolygon(b, new[] { new PointF(x + w * 0.62f, y + 1), new PointF(x + w * 0.68f, y - 12), new PointF(x + w * 0.72f, y + 1) });
        }

        // botón negro con borde verde, como la interfaz de Die of Death
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(4, 8, 6) : C(6, 12, 8));
            using (var r = RutaRedonda(Z, Z, W - 3 * Z, H - 3 * Z, 8 * Z))
            {
                using (var br = new SolidBrush(hover ? C(0, 110, 78) : C(8, 14, 10))) g.FillPath(br, r);
                using (var p = new Pen(C(0, 160, 110), 2 * Z)) g.DrawPath(p, r);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(255, 255, 255) : C(200, 255, 230))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
