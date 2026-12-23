// c00lgui (Estilo 'mew'): Guillotina, la jefa de Mewgenics. Callejón nocturno, barra de vida de jefa, golpes, furia en fase 2,
// ataques de reposo (come, lanza, digiere, barriga) y botones de papel con borde de tinta.
// (La intro "Transicion-Boss" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("mew")]
    public class Guillotina : Estilo
    {
        public override int BordePanel => 4;
        const string FuenteE = "EdmundMcMillen_INTLv4";

        // estado que sobrevive al cambio de skin (los $script:gHP, gMax, gFase2, gVivo, gComidos de c00lgui)
        static int hp = 400, hpMax = 400, comidos; static bool fase2, vivo = true;
        static float fase; int acc;
        Timer revTimer;
        Image fondo;

        public override void Entrar()
        {
            acc = 0;
            fondo = Img(K.S("FondoImg"));
            revTimer = new Timer { Interval = 5000 };
            revTimer.Tick += (s, e) => P.Seguro(Revivir);
        }
        public override void Salir()
        {
            if (revTimer != null) { revTimer.Stop(); revTimer.Dispose(); revTimer = null; }
            Sacudidor.Parar();
            if (fondo != null) { fondo.Dispose(); fondo = null; }
        }

        // ================= la intro (Transicion-Boss): callejón, cartel y mandíbula =================
        const int TCambioFoto = 800, TJefa = 8000, TCae = 8350, TAterriza = 8600, TCartel = 12000, TMordisco = 14800, TFin = 16300;
        const float FarolaX = 0.764f, FarolaSuelo = 0.577f, FarolaAlto = 0.407f;

        // la mandíbula: dientes negros que bajan desde arriba y suben desde abajo (c = 0 abierta, 1 cerrada)
        static void DibujarMandibula(Graphics g, float W, float H, double c)
        {
            int n = 9; float tw = W / n, th = 46;
            var modo = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
            float yb = (float)(-th + c * (H / 2 - th / 2 + th)), yt = (float)(H + th - c * (H / 2 - th / 2 + th));
            g.FillRectangle(Brushes.Black, 0, 0, W, Math.Max(0, yb));
            g.FillRectangle(Brushes.Black, 0, yt, W, Math.Max(0, H - yt));
            for (int i = -1; i <= n; i++)
            {
                float x = i * tw;
                g.FillPolygon(Brushes.Black, new[] { new PointF(x, yb), new PointF(x + tw, yb), new PointF(x + tw / 2, yb + th) });
                float x2 = x + tw / 2;
                g.FillPolygon(Brushes.Black, new[] { new PointF(x2, yt), new PointF(x2 + tw, yt), new PointF(x2 + tw / 2, yt - th) });
            }
            if (c >= 0.999) g.FillRectangle(Brushes.Black, 0, 0, W, H);
            g.SmoothingMode = modo;
        }
        // cuánto está cerrada la mandíbula: muerde, se abre un poco y vuelve a morder
        static double CierreMandibula(int t)
        {
            if (t < 0) return 0.0;
            if (t < 220) { double q = t / 220.0; return q * q; }
            if (t < 380) return 1.0 - 0.45 * ((t - 220) / 160.0);
            if (t < 560) return 0.55 + 0.45 * ((t - 380) / 180.0);
            return 1.0;
        }

        public override void AlSaltarIntro() { Sonidos.Callar(); }   // corta la radio (bAudio en c00lgui)

        public override bool Intro(string msg)
        {
            var k = K;
            var fotos = new List<Image>();
            foreach (var f in k.L("IntroFotos")) { var im = Img(f); if (im != null) fotos.Add(im); }
            var jefa = Img(k.S("IntroJefa")); var gui = Img(k.S("IntroGuillotina")); var cartel = Img(k.S("IntroCartel")); var marco = Img(k.S("IntroMarco"));
            foreach (var im in fotos) P.IRecursos.Add(im);
            P.IRecursos.Add(jefa); P.IRecursos.Add(gui); P.IRecursos.Add(cartel); P.IRecursos.Add(marco);
            int t0 = 0; var hechos = new HashSet<string>();
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = t0 != 0 ? Environment.TickCount - t0 : 0;
                g.Clear(Color.Black);
                // temblor: al cambiar de foto, al aterrizar ella y al caer el cartel
                int sx = 0, sy = 0;
                bool temblor = (ms < TJefa && (ms % TCambioFoto) < 120) || (ms >= TAterriza && ms < TAterriza + 450) || (ms >= TCartel && ms < TCartel + 350);
                if (temblor) { sx = Rnd.Next(-7, 8); sy = Rnd.Next(-5, 6); }
                var st = g.Save(); g.TranslateTransform(sx, sy);
                if (ms < TJefa)
                {
                    // 1) las fotos del callejón pasan rápido, cada una con un poco de zoom
                    if (fotos.Count > 0)
                    {
                        int i = (ms / TCambioFoto) % fotos.Count; double q = (ms % TCambioFoto) / (double)TCambioFoto;
                        DibujarCubriendo(g, fotos[i], W, H, (float)(1.03 + 0.07 * q), 0.5f, 0.5f);
                    }
                    if ((ms % TCambioFoto) < 70) using (var br = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.FillRectangle(br, -10, -10, W + 20, H + 20);
                }
                else if (jefa != null)
                {
                    // 2) el callejón de la jefa, acercándose poco a poco a la farola; ella cae bajo la luz
                    float z = 1.02f + (float)Math.Min(1.0, (ms - TJefa) / 7000.0) * 0.14f;
                    var m = DibujarCubriendo(g, jefa, W, H, z, FarolaX, 0.5f);
                    if (gui != null && ms >= TCae)
                    {
                        float gh = FarolaAlto * jefa.Height * m.S, gw = gui.Width * gh / gui.Height;
                        float cx = m.X + FarolaX * jefa.Width * m.S, suelo = m.Y + FarolaSuelo * jefa.Height * m.S;
                        double tc = Math.Min(1.0, (ms - TCae) / (double)(TAterriza - TCae)); float caida = (float)((1 - tc * tc) * (suelo + 20));
                        using (var br = new SolidBrush(Color.FromArgb((int)(110 * tc), 0, 0, 0))) g.FillEllipse(br, cx - gw * 0.45f, suelo - 9, gw * 0.9f, 16);
                        g.DrawImage(gui, cx - gw / 2, suelo - gh - caida, gw, gh);
                        // polvo al aterrizar
                        if (ms >= TAterriza && ms < TAterriza + 600)
                        {
                            double q = (ms - TAterriza) / 600.0;
                            foreach (int dx in new[] { -1, 1 })
                                for (int j = 0; j < 3; j++)
                                {
                                    float r = (float)(10 + q * 22 + j * 5);
                                    using (var br = new SolidBrush(Color.FromArgb((int)(120 * (1 - q)), 200, 200, 200)))
                                        g.FillEllipse(br, (float)(cx + dx * (gw * 0.42 + q * 40 + j * 14) - r / 2), suelo - r * 0.8f, r, r * 0.7f);
                                }
                        }
                    }
                }
                // el marco de cables, postes y basura por delante de todo
                if (marco != null) DibujarCubriendo(g, marco, W, H, 1f, 0.5f, 0.5f);
                g.Restore(st);
                // 3) el cartel de papel cae de golpe
                if (cartel != null && ms >= TCartel)
                {
                    double q = (ms - TCartel) / 160.0; float esc = (float)(1.0 + 0.9 * Math.Max(0.0, 1 - q));
                    using (var br = new SolidBrush(Color.FromArgb((int)(Math.Min(1.0, q) * 120), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                    float ch = H * 0.74f, cw = cartel.Width * ch / cartel.Height;
                    var st2 = g.Save(); g.TranslateTransform(W / 2f + sx, H / 2f + sy); g.RotateTransform(-2); g.ScaleTransform(esc, esc);
                    g.DrawImage(cartel, -cw / 2, -ch / 2, cw, ch);
                    g.Restore(st2);
                }
                // 4) la mandíbula se come la pantalla
                if (ms >= TMordisco) DibujarMandibula(g, W, H, CierreMandibula(ms - TMordisco));
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; Sonido("radio"); }   // la radio
                int ms = Environment.TickCount - t0;
                foreach (var ev in new[] { Tuple.Create(TAterriza, "golpe"), Tuple.Create(TCartel, "intro"), Tuple.Create(TMordisco + 220, "mordisco"), Tuple.Create(TMordisco + 560, "mordisco2") })
                    if (ms >= ev.Item1 && hechos.Add(ev.Item2)) Sonido(ev.Item2.TrimEnd('2'));
                if (ms >= TFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            };
            P.IntroOverlay(2000, pintar, alTick, msg);
            // un clic salta la intro
            P.IClic = () => P.SaltarIntro();
            if (P.IOv != null) P.IOv.Cursor = Cursors.Hand;
            return true;
        }

        void Revivir()
        {
            revTimer.Stop();
            hp = 400; hpMax = 400; fase2 = false; vivo = true;
            if (P.Actores.TryGetValue("G", out var a)) { a.Visible = true; a.Alfa = 1f; a.Base = "main"; P.ActorPose("G", "clic", 2600); }
            Sonido("intro"); Sacudidor.Sacudir(10);
            Decir("WMEW 99.9: ¡Guillotina ha vuelto, buscando venganza!");
            Invalidar();
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; fase += 0.14f; }
            if (fase2 && vivo) P.InvalidarEscena();   // el callejón late en rojo
        }

        // ================= golpes y ataques =================
        public override void ClicActor(string id) => Golpe();

        void Golpe()
        {
            if (!vivo) { Decir("*Ya no está. Pero volverá.*"); return; }
            int d = Rnd.Next(15, 41);
            hp -= d;
            P.ActorGolpe("G");
            P.NuevoFlotante("-" + d, Rnd.Next(540, 620), Rnd.Next(90, 130), C(255, 90, 70), 32, FuenteE);
            if (!fase2 && hp <= 200)
            {
                // igual que en el juego: se enfurece, cura 50 y gana 100 de vida máxima
                fase2 = true; hp += 50; hpMax += 100;
                if (P.Actores.TryGetValue("G", out var a)) a.Base = "furiosa";
                Sonido("furia"); Sonido("intro"); Cara("clic", 2600); Sacudidor.Sacudir(14);
                P.NuevoFlotante("¡FURIOSA!", 500, 96, C(255, 60, 40), 42, FuenteE);
                Decir("WMEW 99.9: ¡Está FURIOSA! ¡Recupera 50 de vida y crece todavía más!");
            }
            else if (hp <= 0)
            {
                hp = 0; vivo = false;
                Sonido("muere");
                if (P.Actores.TryGetValue("G", out var a)) a.Visible = false;
                P.NuevoFlotante("K.O.", 540, 110, C(255, 60, 50), 48, FuenteE);
                Decir("*Guillotina cae rodando...* ¡La has derrotado! Por ahora.");
                revTimer.Start();
            }
            else
            {
                Sonido(fase2 ? "golpef" : "golpe");
                Cara("herida", 1300);
                Decir($"-{d} HP. {Azar(K.Clic)}");
            }
            Invalidar();
        }

        void Ataque(string tipo, string texto)
        {
            if (!vivo || P.Ocupado) return;
            switch (tipo)
            {
                case "come":
                    comidos++;
                    Cara(fase2 ? "inhalaf" : "inhala", 2600);
                    Sonido("comer"); P.NuevoFlotante("*ÑAM*", 470, 100, C(255, 236, 200), 30, FuenteE);
                    break;
                case "lanza": Cara("lanza", 2200); Sonido("lanza"); P.NuevoFlotante("¡ALLÁ VA!", 520, 90, C(255, 236, 200), 26, FuenteE); break;
                case "digiere": Cara("digiere", 2600); Sonido("digiere"); P.NuevoFlotante("*BURP*", 560, 110, C(200, 240, 140), 28, FuenteE); break;
                case "barriga": Cara("barriga", 2000); Sonido("barriga"); Sacudidor.Sacudir(12); P.NuevoFlotante("¡BUM!", 540, 150, C(255, 120, 60), 40, FuenteE); break;
            }
            if (!string.IsNullOrEmpty(texto)) Decir(texto);
            Invalidar();
        }

        public override void AlAbrirApp(BotonDef b, string linea) => Ataque("come", linea);
        public override void AbreWeb(BotonDef b) => Decir($"*No encuentra {b.Nombre}. Se come la versión web.*");
        public override void NoEncontrada(BotonDef b) => Decir($"*Busca {b.Nombre} por todas partes. No está. Se enfada.*");
        public override void Idle(int r)
        {
            if (r < 50 && vivo) Ataque(Azar(new[] { "lanza", "digiere", "come" }), Azar(K.Idle));
            else if (r < 62 && vivo && fase2) Ataque("barriga", "*Se golpea la barriga. Tiembla todo el callejón.*");
            else Decir(Azar(K.Idle));
        }

        // ================= escena =================
        static void Rc(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            var k = K;
            // el callejón nocturno de la cinemática de Guillotina, con la farola
            g.Clear(C(20, 16, 18));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.62f, 0.55f);
            Rc(g, C(50, 60, 10, 20), 0, 0, W, H);
            Degradado(g, 0, 0, 420, H, C(225, 28, 20, 24), C(160, 28, 20, 24), 0);
            Degradado(g, 420, 0, 70, H, C(160, 28, 20, 24), C(0, 28, 20, 24), 0);
            Degradado(g, 400, 210, W - 400, H - 210, C(0, 14, 8, 10), C(200, 14, 8, 10), 90);
            // sombra bajo Guillotina
            using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillEllipse(b, 470, 236, 250, 26);
            // barra de tinta con arañazos y borde rojo
            Rc(g, C(245, 28, 21, 24), 0, 0, W, 52);
            Rc(g, C(170, 40, 35), 0, 52, W, 4);
            using (var ar = new Pen(C(150, 60, 50), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                for (int i = 0; i < 3; i++) g.DrawLine(ar, W - 228 + i * 12, 10, W - 240 + i * 12, 42);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);

            // fase 2: el callejón late en rojo
            if (fase2 && vivo)
            {
                int al = (int)(45 + Math.Sin(fase * 2) * 30);
                Rc(g, Color.FromArgb(al, 200, 20, 20), 400, 56, W - 400, H - 56);
            }
            // barra de vida de jefa con calavera
            int hx = 432, hy = 62, hw = 314;
            using (var placa = RutaRedonda(hx - 4, hy - 3, hw + 8, 28, 12))
            {
                using (var b = new SolidBrush(Color.FromArgb(230, 24, 18, 20))) g.FillPath(b, placa);
                using (var pen = new Pen(C(120, 40, 35), 2.5f)) g.DrawPath(pen, placa);
            }
            using (var b = new SolidBrush(C(240, 228, 200))) g.FillEllipse(b, hx, hy, 22, 22);
            g.FillEllipse(Brushes.Black, hx + 5, hy + 7, 5, 6); g.FillEllipse(Brushes.Black, hx + 12, hy + 7, 5, 6);
            g.FillRectangle(Brushes.Black, hx + 8, hy + 16, 6, 2);
            int bx = hx + 28, bw = hw - 32;
            Rc(g, C(70, 22, 22), bx, hy + 3, bw, 16);
            double frac = hpMax > 0 ? Math.Max(0, hp) / (double)hpMax : 0;
            Rc(g, fase2 ? C(240, 90, 30) : C(200, 35, 35), bx, hy + 3, (int)(bw * frac), 16);
            Rc(g, Color.FromArgb(70, 255, 255, 255), bx, hy + 3, (int)(bw * frac), 5);
            string etq = !vivo ? "GUILLOTINA  DERROTADA" : fase2 ? $"¡GUILLOTINA FURIOSA!  {hp}/{hpMax}" : $"GUILLOTINA  {hp}/{hpMax}";
            TextoContorno(g, etq, FuenteE, 14, bx + 6, hy + 2, C(255, 250, 235), 3);
            // radio y gatos engullidos
            TextoContorno(g, "WMEW 99.9", FuenteE, 15, 16, 277, C(215, 75, 60), 3);
            TextoContorno(g, $"GATOS ENGULLIDOS: {comidos}", FuenteE, 14, 128, 278, C(240, 228, 200), 3);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // nota de papel con borde de tinta irregular, como la interfaz de Mewgenics
        void Burbuja(Graphics g)
        {
            var b = K.Burbuja; if (b.IsEmpty) return;
            float x = b.X - 6, y = b.Y - 4, w = b.Width + 12, h = b.Height + 8;
            var pts = new[] { new PointF(x + 2, y + 1), new PointF(x + w * 0.5f, y - 2), new PointF(x + w - 1, y + 2), new PointF(x + w + 1, y + h - 2), new PointF(x + w * 0.4f, y + h + 1), new PointF(x - 1, y + h - 1) };
            var somb = new PointF[pts.Length];
            for (int i = 0; i < pts.Length; i++) somb[i] = new PointF(pts[i].X + 4, pts[i].Y + 4);
            using (var br = new SolidBrush(C(14, 8, 10))) g.FillPolygon(br, somb);
            using (var br = new SolidBrush(C(246, 236, 210))) g.FillPolygon(br, pts);
            using (var tinta = new Pen(C(20, 14, 16), 3) { LineJoin = LineJoin.Round }) g.DrawPolygon(tinta, pts);
            using (var br = new SolidBrush(C(160, 200, 60, 50))) g.FillRectangle(br, x + w - 40, y - 8, 30, 12);
        }

        // tarjeta de papel con borde de tinta irregular y sombra
        public override float MargenBoton => 6;
        public override float SombraBoton => 3;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C(46, 33, 40));
            var r = new Random((b.Text.GetHashCode() & 0x7fffffff) % 9973);
            Func<float> j = () => (float)((r.NextDouble() - 0.5) * 3 * Z);
            float x1 = 2 * Z, y1 = 2 * Z, x2 = W - 5 * Z, y2 = H - 5 * Z;
            var pts = new PointF[4];
            pts[0] = new PointF(x1 + j(), y1 + j()); pts[1] = new PointF(x2 + j(), y1 + j());
            pts[2] = new PointF(x2 + j(), y2 + j()); pts[3] = new PointF(x1 + j(), y2 + j());
            var somb = new PointF[4];
            for (int i = 0; i < 4; i++) somb[i] = new PointF(pts[i].X + 3 * Z, pts[i].Y + 3 * Z);
            using (var br = new SolidBrush(C(18, 10, 12))) g.FillPolygon(br, somb);
            using (var br = new SolidBrush(hover ? C(228, 96, 72) : C(246, 236, 210))) g.FillPolygon(br, pts);
            using (var tinta = new Pen(C(20, 14, 16), 2.5f * Z) { LineJoin = LineJoin.Round }) g.DrawPolygon(tinta, pts);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(25, 18, 20))) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), fmt);
            return true;
        }
    }
}
