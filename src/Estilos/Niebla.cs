// c00lgui (Estilo 'niebla'): Soft Fuzzy Man (Lemon Demon · Aimkid), "I need to feel like I exist".
// La barra EXISTENCIA baja sola y él se vuelve transparente; cada app le hace caso (+12); clic en él: la mano le atraviesa;
// clic en Orange Cat: se asusta. Cada 6 apps, "step into the mist": la niebla rosa lo llena todo.
// (La intro "Transicion-Fuzzy" es una intro a pantalla completa: fuera de este port; al llegar solo se despeja la niebla.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("niebla")]
    public class Niebla : Estilo
    {
        class Sf { public double Existe = 80, Vis = 80; public int Apps, Manos, Gato, NieblaHasta, NieblaDur = 1, NieblaTope = 150, Prox; public bool Avisado; }
        const int Olvido = 2500, CadaNiebla = 6;
        static Sf sf; // sobrevive mientras la skin esté puesta (como $script:sf)
        static int Ahora => Environment.TickCount;
        static Sf Reset() { if (sf == null) sf = new Sf { Prox = Ahora + Olvido }; return sf; }

        public override void Entrar() { Reset(); }
        public override void Salir() { sf = null; }
        public override void Llegar(string prev)
        {
            var msg = P.MensajeEntrada(prev);
            if (App.Aj.Intros && !App.Aj.Epilepsia && Intro(msg)) return;
            Decir(msg); Niebla_(1800, 255);
        }

        // ================= Transicion-Fuzzy: el principio de la animación de Aimkid hasta la espiral rosa; la niebla lo tapa todo =================
        const int SfNiebla = 12000, SfFin = 13600;
        Image fiImg; int fiIdx = -1, fiT0;
        class Cierra : IDisposable { public Action A; public void Dispose() { A?.Invoke(); } }
        public override bool Intro(string msg)
        {
            Reset(); fiImg = null; fiIdx = -1; fiT0 = 0;
            P.IRecursos.Add(new Cierra { A = () => { fiImg?.Dispose(); fiImg = null; } });
            int fotos = K.I("IntroFotos"), fps = K.I("IntroFps"); string carpeta = K.S("IntroCarpeta");
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.SmoothingMode = SmoothingMode.AntiAlias;
                int ms = fiT0 > 0 ? Environment.TickCount - fiT0 : 0;
                g.Clear(C(82, 31, 135));
                int idx = Math.Min(fotos - 1, (int)Math.Floor(ms * fps / 1000.0));
                if (idx != fiIdx)
                {
                    var nueva = Img(carpeta + "\\" + (idx + 1).ToString("000") + ".jpg");
                    if (nueva != null) { fiImg?.Dispose(); fiImg = nueva; fiIdx = idx; }
                }
                if (fiImg != null)
                {
                    double z = 1.0; if (ms > SfNiebla) z = 1.0 + Math.Pow((double)(ms - SfNiebla) / (SfFin - SfNiebla), 2) * 2.5;
                    double ih = H * z, iw = ih * fiImg.Width / fiImg.Height;
                    g.DrawImage(fiImg, (float)(W / 2.0 - iw / 2), (float)(H / 2.0 - ih / 2), (float)iw, (float)ih);
                }
                if (ms > SfNiebla)
                {
                    double q = Math.Min(1.0, (double)(ms - SfNiebla) / (SfFin - SfNiebla - 200));
                    PintarNiebla(g, 0, W, H, 1.6 * q);
                    using (var br = new SolidBrush(Color.FromArgb((int)(255 * q * q), 255, 186, 244))) g.FillRectangle(br, 0, 0, W, H);
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { fiT0 = Environment.TickCount; Sonido("intro"); }
                int ms = Environment.TickCount - fiT0;
                if (ms > SfFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
                if (P.IPaso >= P.ITotal - 1) Niebla_(1800, 255);
            };
            P.IntroOverlay(400, pintar, alTick, msg);
            return true;
        }

        static void Existir(double n)
        {
            var e = Reset(); e.Existe = Math.Max(0, Math.Min(100, e.Existe + n));
            if (e.Existe > 30) e.Avisado = false;
        }
        static void Niebla_(int ms, int tope) { var e = Reset(); e.NieblaHasta = Ahora + ms; e.NieblaDur = ms; e.NieblaTope = tope; }
        static double Espesor()
        {
            var e = sf; if (e == null) return 0;
            double q = (e.NieblaHasta - Ahora) / (double)e.NieblaDur;
            return Math.Max(0, Math.Min(1, q / 0.6));
        }

        void SfApp(string linea)
        {
            var e = Reset(); e.Apps++; Existir(12);
            if (e.Apps % CadaNiebla == 0)
            {
                Existir(100); Niebla_(3500, 150); Sonido("viento"); P.ActorPose("F", "brazos", 2600);
                DecirFijo(Azar(K.L("Niebla")));
            }
            else { Sonido("brillo"); P.ActorPose("F", "brazos", 1800); Decir(linea); }
            Invalidar();
        }
        public override void AlAbrirApp(BotonDef b, string linea) => SfApp(linea);
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Internet es como yo: está en todas partes y no se puede tocar.");
        public override void NoEncontrada(BotonDef b) { P.ActorPose("F", "cara", 1500); Decir($"No encuentro {b.Nombre}. Se habrá vuelto niebla. Me pasa a mí también."); }

        public override void ClicActor(string id)
        {
            var e = Reset();
            if (id == "G")
            {
                e.Gato++; Sonido("boing");
                if (P.Actores.TryGetValue("G", out var a)) a.Temblor = 10;
                P.NuevoFlotante("<3", 480 + Rnd.Next(-20, 20), 110, C(255, 120, 200), 14);
                Decir(Azar(K.L("Gato")));
            }
            else
            {
                e.Manos++; Existir(5); Sonido("puff"); P.ActorPose("F", "cara", 1300);
                P.NuevoFlotante("FSSSH~", 600 + Rnd.Next(-30, 30), 90, C(255, 190, 250), 20, "Segoe Print");
                Decir(Azar(K.Clic));
            }
            Invalidar();
        }

        public override void Idle(int r)
        {
            if (r < 30) { P.ActorPose("F", "brazos", 2200); Decir(Azar(K.Idle)); }
            else if (r < 42) { Sonido("puff"); Niebla_(1500, 90); Decir("*Suelta una nubecita rosa.* Perdona. Es que me emociono."); }
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            var e = Reset(); int ahora = Ahora;
            if (ahora >= e.Prox) { e.Prox = ahora + Olvido; Existir(-1); }
            if (e.Existe < 15 && !e.Avisado) { e.Avisado = true; Decir(Azar(K.L("Invisible"))); }
            e.Vis += (e.Existe - e.Vis) * 0.1;
            if (P.Actores.TryGetValue("F", out var a))
            {
                a.Alfa = (float)(0.18 + 0.82 * e.Vis / 100.0);
                if (a.Pose == "main") a.Rect = new Rectangle((int)(574 + Math.Sin(ahora / 2300.0) * 18), (int)(64 + Math.Sin(ahora / 1300.0) * 6), 176, 210);
                else a.Rect = new Rectangle(500, 44, 258, 236);
            }
            P.Invalidate();
        }

        // nubes de niebla rosa que pasan despacio
        static void PintarNiebla(Graphics g, float x0, float W, float H, double fuerza)
        {
            if (fuerza <= 0.01) return;
            double t = Ahora / 1000.0;
            for (int i = 0; i < 7; i++)
            {
                double r = 70 + (i * 37) % 60, span = W - x0 + 2 * r;
                double x = x0 - r + ((i * 131 + t * (8 + i * 3)) % span);
                double y = 60 + (i * 53) % Math.Max(1, H - 90) + Math.Sin(t * 0.7 + i) * 10;
                using (var p = new GraphicsPath())
                {
                    p.AddEllipse((float)(x - r * 1.4), (float)(y - r * 0.7), (float)(r * 2.8), (float)(r * 1.4));
                    using (var br = new PathGradientBrush(p))
                    {
                        br.CenterColor = Color.FromArgb((int)Math.Min(255, 150 * fuerza), 255, 180, 240);
                        br.SurroundColors = new[] { Color.FromArgb(0, 255, 180, 240) };
                        g.FillPath(br, p);
                    }
                }
            }
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(40, 16, 70));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.55f);
            using (var b = new SolidBrush(C(45, 70, 0, 110))) g.FillRectangle(b, 0, 0, W, H);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // panel morado translúcido con borde rosa detrás de los botones
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 12))
            {
                using (var b = new SolidBrush(C(175, 46, 18, 80))) g.FillPath(b, pan);
                using (var p = new Pen(C(255, 90, 230), 2)) g.DrawPath(p, pan);
            }
            // barra de arriba morada con nubecitas rosas
            Degradado(g, 0, 0, W, 52, C(74, 28, 124), C(40, 14, 72), 90);
            using (var nube = new SolidBrush(C(60, 255, 180, 240)))
                foreach (int nx in new[] { 330, 470, 610, 700 }) { g.FillEllipse(nube, nx, 14, 40, 20); g.FillEllipse(nube, nx + 18, 6, 36, 26); g.FillEllipse(nube, nx + 40, 16, 34, 18); }
            using (var b = new SolidBrush(C(255, 90, 230))) g.FillRectangle(b, 0, 50, W, 3);

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);

            var e = sf;
            PintarNiebla(g, 404, W, H, 0.35);
            double q = Espesor();
            if (q > 0)
            {
                PintarNiebla(g, 0, W, H, q);
                using (var b = new SolidBrush(Color.FromArgb((int)(e.NieblaTope * q), 255, 186, 244))) g.FillRectangle(b, 0, 0, W, H);
            }
            // abajo: la barra de EXISTENCIA, manos que le han atravesado y sustos de Orange Cat
            var osc = C(225, 50, 20, 86); var cl = C(255, 225, 250);
            YtPastilla(g, 16, 280, 196, 24, osc, null, cl, 8);
            using (var f = FntP("Segoe UI", 7.5, FontStyle.Bold)) using (var b = new SolidBrush(cl)) g.DrawString("EXISTENCIA", f, b, 24, 285);
            double ev = e != null ? e.Vis : 70;
            using (var b = new SolidBrush(C(30, 10, 50))) g.FillRectangle(b, 100, 287, 104, 10);
            var colE = ev < 20 ? C(150, 120, 160) : ev < 50 ? C(230, 140, 220) : C(255, 120, 240);
            using (var b = new SolidBrush(colE)) g.FillRectangle(b, 100, 287, (float)(104 * ev / 100.0), 10);
            YtPastilla(g, 218, 280, 86, 24, osc, "manos: " + (e != null ? e.Manos : 0), cl, 8.5f);
            YtPastilla(g, 310, 280, 88, 24, osc, "♥ cat: " + (e != null ? e.Gato : 0), cl, 8.5f);
        }

        // bocadillo morado con borde rosa neón que brilla un poco (Pintar-Burbuja)
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float bh = bu.Height + 8; using (var r = RutaRedonda(bu.X - 6, bu.Y - 4, bu.Width + 12, bh, Math.Min(14, bh / 2f)))
            {
                using (var b = new SolidBrush(C(225, 60, 24, 100))) g.FillPath(b, r);
                using (var p = new Pen(C(70, 255, 90, 230), 5)) g.DrawPath(p, r);
                using (var p = new Pen(C(255, 90, 230), 1.6f)) g.DrawPath(p, r);
            }
        }

        // botón morado con borde rosa neón; al pasar el ratón, rosa como él
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(58, 22, 98) : C(46, 18, 80));
            using (var r = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 9 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(255, 160, 245) : C(66, 26, 112))) g.FillPath(br, r);
                using (var p = new Pen(C(255, 90, 230), 1.6f * Z)) g.DrawPath(p, r);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(40, 10, 60) : C(255, 225, 250))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
