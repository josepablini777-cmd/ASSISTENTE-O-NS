// c00lgui (Estilo 'knight'): Roaring Knight (Deltarune). Cada app es una Fuente Oscura: sube la barra ROARING; al llenarse el Knight ruge.
// Botón FIGHT = el minijuego (un combate de Deltarune, overlay Kg-*). La intro "Transicion-Knight" queda fuera de este port.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("knight")]
    public class RoaringKnight : Estilo
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        static bool Tecla(int vk) { try { return (GetAsyncKeyState(vk) & 0x8000) != 0; } catch { return false; } }

        // ---- estado de la skin (como $script:kn) ----
        int fuentes, titanes, fx; double roaring;
        const int SubePorApp = 14;
        static readonly int[] FightR = { 612, 240, 96, 26 };
        bool sobreAntes;

        // ---- tiempos del minijuego ($KgTiempos) ----
        const int Espadas1 = 1800, Estrellas = 11000, Explota = 13800, Lluvia = 15600, Espadas2 = 22000, TajoFinal = 26200, FinT = 28400;
        const int Dano = 40, HPMax = 160, CosteCura = 50, FilaCada = 900;
        const double Vel = 140, Cura = 64, Caida = 100;
        const int CX = 222, CY = 84, CW = 156, CH = 156;

        class Espada { public int Nace, Sigue; public double Ang, PX, PY; public string Estado = "espera"; }
        class Estrella { public double X, Y, VX, VY, R; public int Retraso; }
        class Trozo { public double X, Y, VX, VY, Vida; }
        class Fila { public int Nace, Hueco; public double Y; }
        class Num { public double X, Y; public int T0; public string Txt; public Color Col; }
        class Combate
        {
            public int T0, Ultimo, Inv, UltRoce, RoceT, Sacude, FinT, TxtT0, CuraFlash, Nivel, Golpes, Curas;
            public double X, Y, HP, TP, RX, RY, Fac;
            public string Fin = null, Txt = "";
            public bool Raton, EstrellasHechas, Explotadas, TeclaCura, TfHecho;
            public bool TfVert; public int TfLado; public bool Tf;
            public List<Espada> Espadas = new List<Espada>(); public List<Estrella> Estrellas = new List<Estrella>(); public List<Trozo> Trozos = new List<Trozo>();
            public List<Fila> Filas = new List<Fila>(); public List<Num> Nums = new List<Num>();
        }
        Combate kg; Panel kgOv; Button kgCurar; Timer kgTimer;
        Dictionary<string, Image> kgImgs = new Dictionary<string, Image>(); Dictionary<string, (int n, int[] del)> kgInfo = new Dictionary<string, (int, int[])>();

        public override void Entrar()
        {
            fuentes = 0; roaring = 0; titanes = 0; fx = 0;
        }
        public override void Salir()
        {
            KgSalir(false);
            Sacudidor.Parar();
        }

        // ================= intro: Transicion-Knight =================
        const int KiTexto = 500, KiRugido = 3000, KiFin = 4700;
        public override bool Intro(string msg)
        {
            var ent = G.Img("skins\\knight\\entrada.gif"); var roar = G.Img("skins\\knight\\roar.gif");
            var ie = ent != null ? G.GifInfo(ent) : (0, new int[0]); var ir = roar != null ? G.GifInfo(roar) : (0, new int[0]);
            if (ent != null) P.IRecursos.Add(ent); if (roar != null) P.IRecursos.Add(roar);
            int t0 = 0; bool rugido = false;
            const string txt = "* The Roaring Knight appeared.";
            P.IntroOverlay(400, (g, W, H, p) =>
            {
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                g.Clear(Color.Black);
                float desp = (ms / 50) % 32;
                using (var pg = new Pen(C(52, 18, 82), 1))
                {
                    for (float x = -32 + desp; x < W; x += 32) g.DrawLine(pg, x, 0, x, H);
                    for (float y = -32 + desp; y < H; y += 32) g.DrawLine(pg, 0, y, W, y);
                }
                bool rug = ms >= KiRugido;
                if (rug)
                {
                    double q = Math.Max(0.0, 1 - (ms - KiRugido) / 1500.0);
                    using (var br = new SolidBrush(Color.FromArgb((int)(150 * q), 200, 0, 20))) g.FillRectangle(br, 0, 0, W, H);
                    using (var pr = new Pen(Color.FromArgb((int)(230 * q), 255, 70, 70), 5))
                        for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7 + ms / 600.0; g.DrawLine(pr, (float)(W * 0.62), 120, (float)(W * 0.62 + Math.Cos(a) * 700), (float)(120 + Math.Sin(a) * 700)); }
                }
                var img = rug ? roar : ent; var inf = rug ? ir : ie;
                if (img != null)
                {
                    int mm; if (rug) mm = ms; else { int tot = 0; foreach (var d in inf.Item2) tot += d; mm = Math.Min(ms, tot - 1); }
                    G.GifFrame(img, inf, mm);
                    var im0 = g.InterpolationMode; var po0 = g.PixelOffsetMode;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                    float s = rug ? 1.5f : 0.95f, iw = img.Width * s, ih = img.Height * s;
                    g.DrawImage(img, (float)(W * 0.62 - iw / 2), (H - 90) - ih, iw, ih);
                    g.InterpolationMode = im0; g.PixelOffsetMode = po0;
                }
                int n = Math.Max(0, Math.Min(txt.Length, (ms - KiTexto) / 45));
                g.FillRectangle(Brushes.Black, 30, H - 82, W - 60, 66);
                using (var pen = new Pen(Color.White, 3)) g.DrawRectangle(pen, 30, H - 82, W - 60, 66);
                using (var f = FntP("Consolas", 18, FontStyle.Bold)) g.DrawString(txt.Substring(0, n), f, Brushes.White, 50, H - 66);
                if (ms > KiFin - 500) using (var br = new SolidBrush(Color.FromArgb((int)Math.Min(255, (ms - KiFin + 500) / 2), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
            }, (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; Sonido("encuentro"); }
                int ms = Environment.TickCount - t0;
                if (ms >= KiRugido && !rugido) { rugido = true; Sonido("rugido"); }
                if (ms > KiFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            }, msg);
            return true;
        }

        // ================= fondo y HUD =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(Color.Black);
            using (var p1 = new Pen(C(52, 18, 82), 1)) using (var p2 = new Pen(C(26, 8, 42), 1))
            {
                for (int x = 0; x < W; x += 32) { g.DrawLine(p1, x, 54, x, H); g.DrawLine(p2, x + 16, 54, x + 16, H); }
                for (int y = 54; y < H; y += 32) { g.DrawLine(p1, 0, y, W, y); g.DrawLine(p2, 0, y + 16, W, y + 16); }
            }
            g.FillRectangle(Brushes.Black, 8, 60, 394, H - 66);
            using (var pen = new Pen(Color.White, 3)) g.DrawRectangle(pen, 8, 60, 394, H - 66);
            g.FillRectangle(Brushes.Black, 0, 0, W, 52);
            g.FillRectangle(Brushes.White, 0, 51, W, 2);
            using (var fu = new LinearGradientBrush(new Rectangle(640, 56, 40, H - 56), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(70, 120, 60, 200), 90f))
                g.FillRectangle(fu, 640, 56, 40, H - 56);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);

            // el rugido: luz roja que sale del Knight
            if (fx > 0)
            {
                double q = Math.Min(1.0, fx / 20.0);
                using (var br = new SolidBrush(Color.FromArgb((int)(110 * q), 200, 0, 20))) g.FillRectangle(br, 404, 56, W - 404, H - 56);
                using (var pr = new Pen(Color.FromArgb((int)(200 * q), 255, 60, 60), 3))
                    for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5 + fx / 10.0; g.DrawLine(pr, 648, 140, (float)(648 + Math.Cos(a) * 260), (float)(140 + Math.Sin(a) * 260)); }
            }
            // botón FIGHT
            bool sobre = SobreFight();
            var colF = sobre ? C(255, 255, 0) : C(255, 160, 64);
            g.FillRectangle(Brushes.Black, FightR[0], FightR[1], FightR[2], FightR[3]);
            using (var pen = new Pen(colF, 2)) g.DrawRectangle(pen, FightR[0], FightR[1], FightR[2], FightR[3]);
            using (var br = new SolidBrush(colF))
            {
                if (sobre) Corazon(g, FightR[0] + 13, FightR[1] + 13, 6, Color.Red);
                else using (var f = FntP("Segoe UI Symbol", 11, FontStyle.Bold)) g.DrawString("⚔", f, br, FightR[0] + 4, FightR[1] + 2);
                using (var f = FntP("Consolas", 13, FontStyle.Bold)) g.DrawString("FIGHT", f, br, FightR[0] + 28, FightR[1] + 3);
            }
            // abajo: Fuentes, barra ROARING, Titanes y victorias
            Caja(g, 16, 280, 382, 24);
            using (var fb = FntP("Consolas", 8, FontStyle.Bold))
            {
                g.DrawString("FUENTES " + fuentes, fb, Brushes.White, 22, 286);
                using (var br = new SolidBrush(C(255, 80, 80))) g.DrawString("ROARING", fb, br, 110, 286);
                using (var br = new SolidBrush(C(60, 0, 0))) g.FillRectangle(br, 162, 288, 80, 9);
                using (var br = new SolidBrush(C(220, 30, 30))) g.FillRectangle(br, 162, 288, (float)(80 * roaring / 100.0), 9);
                g.DrawString("TITANES " + titanes, fb, Brushes.White, 250, 286);
                using (var br = new SolidBrush(C(255, 255, 0))) g.DrawString("WIN " + App.Aj.KnightVictorias, fb, br, 336, 286);
            }
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }
        void Burbuja(Graphics g)
        {
            var b = K.Burbuja; if (b.IsEmpty) return;
            float x = b.X - 6, y = b.Y - 4, w = b.Width + 12, h = b.Height + 8;
            g.FillRectangle(Brushes.Black, x, y, w, h);
            using (var pen = new Pen(Color.White, 2)) g.DrawRectangle(pen, x, y, w, h);
            using (var pen = new Pen(C(120, 120, 120), 1)) g.DrawRectangle(pen, x + 3, y + 3, w - 6, h - 6);
        }
        static void Caja(Graphics g, float x, float y, float w, float h)
        {
            g.FillRectangle(Brushes.Black, x, y, w, h);
            using (var pen = new Pen(Color.White, 2)) g.DrawRectangle(pen, x, y, w, h);
        }
        // el ALMA: el corazón rojo de Deltarune
        static void Corazon(Graphics g, double x, double y, double s, Color col)
        {
            using (var p = new GraphicsPath())
            {
                p.AddBezier((float)x, (float)(y + s * 0.9), (float)(x - s * 1.2), (float)(y + s * 0.1), (float)(x - s * 0.9), (float)(y - s * 0.9), (float)x, (float)(y - s * 0.35));
                p.AddBezier((float)x, (float)(y - s * 0.35), (float)(x + s * 0.9), (float)(y - s * 0.9), (float)(x + s * 1.2), (float)(y + s * 0.1), (float)x, (float)(y + s * 0.9));
                using (var br = new SolidBrush(col)) g.FillPath(br, p);
            }
        }

        bool SobreFight()
        {
            try
            {
                if (P == null || P.IsDisposed) return false;
                var pt = P.PointToClient(Cursor.Position); double x = pt.X / App.K, y = pt.Y / App.K;
                return x >= FightR[0] && x <= FightR[0] + FightR[2] && y >= FightR[1] && y <= FightR[1] + FightR[3];
            }
            catch { return false; }
        }
        public override bool Pulsable(PointF p) => p.X >= FightR[0] && p.X <= FightR[0] + FightR[2] && p.Y >= FightR[1] && p.Y <= FightR[1] + FightR[3];
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (b != MouseButtons.Left || !Pulsable(p) || P.Ocupado) return false;
            Combatir(); return true;
        }

        // botón negro con borde blanco; al pasar el ratón, amarillo
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(Color.Black);
            var col = hover ? C(255, 255, 0) : Color.White;
            using (var pen = new Pen(col, 2 * Z)) g.DrawRectangle(pen, 2 * Z, 2 * Z, W - 5 * Z, H - 5 * Z);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(col)) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }

        // ================= apps, clics, idle =================
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            fuentes++; roaring = Math.Min(100.0, roaring + SubePorApp);
            if (roaring >= 100)
            {
                roaring = 0; titanes++; fx = 34;
                Sonido("rugido"); P.ActorPose("K", "roar", 1700); Sacudidor.Sacudir(10);
                DecirFijo(Azar(K.L("Roaring")));
            }
            else { Sonido("tajo"); P.ActorPose("K", "apunta", 900); Decir(linea); }
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"* No tienes {b.Nombre}. * Te abro la web. * La sombra de la Fuente llega igual.");
        public override void NoEncontrada(BotonDef b) { P.ActorPose("K", "risa", 1500); Decir($"* {b.Nombre} no está. * El Knight se lo ha llevado por la Gran Puerta. * Como a Undyne."); }
        public override void ClicActor(string id) { Sonido("roce"); P.ActorPose("K", "risa", 1500); Decir(Azar(K.Clic)); }
        public override void Idle(int r)
        {
            if (r < 30) { P.ActorPose("K", "risa", 2500); Decir(Azar(K.Idle)); }
            else if (r < 42) { P.ActorPose("K", "tajo", 800); Sonido("tajo"); Decir("* El Knight corta el aire. * Solo para que lo oigas."); }
            else Decir(Azar(K.Idle));
        }
        public override void Tick(int dt)
        {
            if (fx > 0) { fx--; Invalidar(); }
            bool s = SobreFight(); if (s != sobreAntes) { sobreAntes = s; Invalidar(); }
        }

        // ================= el minijuego =================
        void Combatir()
        {
            if (P.Ocupado) return;
            P.Transicion = true;
            int nv = Math.Min(5, App.Aj.KnightVictorias); double fac = 1 - 0.06 * nv;
            int ahora = Environment.TickCount;
            kg = new Combate { T0 = ahora, Ultimo = ahora, X = CX + CW / 2.0, Y = CY + CH / 2.0, HP = HPMax, Nivel = nv + 1, Fac = fac };
            int t = Espadas1; foreach (int s0 in new[] { 1000, 940, 880, 820, 760, 700, 640, 580 }) { int s = (int)(s0 * fac); NuevaEspada(t, s); t += s + 260; }
            t = Espadas2; foreach (int s0 in new[] { 560, 540, 520, 500, 480, 460, 440, 420, 400, 380 }) { int s = (int)(s0 * fac); NuevaEspada(t, s); t += (int)(s * 0.62); }
            int hueco = Rnd.Next(6);
            for (int r = 0; r < 7; r++)
            {
                kg.Filas.Add(new Fila { Nace = Lluvia + r * (int)(FilaCada * fac), Hueco = hueco, Y = CY - 18 });
                hueco = Math.Max(0, Math.Min(5, hueco + Rnd.Next(-2, 3)));
            }
            LiberarImgs();
            foreach (var n in new[] { "knight", "roar", "apunta", "risa" }) { var im = Img("skins\\knight\\" + n + ".gif"); if (im != null) { kgImgs[n] = im; kgInfo[n] = GifInfo(im); } }
            var br = Img("skins\\knight\\brazos.png"); if (br != null) { kgImgs["brazos"] = br; kgInfo["brazos"] = (1, new[] { 100 }); }

            var ov = new Panel { Location = new Point(0, 0), Size = P.ClientSize, BackColor = Color.Black };
            DobleBuffer(ov);
            ov.Paint += (s, e) => { try { e.Graphics.ScaleTransform(App.K, App.K); PintarCombate(e.Graphics, (int)(ov.Width / App.K), (int)(ov.Height / App.K)); } catch (Exception ex) { App.Log("knight", ex); } };
            ov.MouseDown += (s, e) =>
            {
                if (kg == null) return;
                if (kg.Fin != null) { if (Environment.TickCount - kg.FinT > 600) KgSalir(true); }
                else { kg.Raton = true; kg.RX = e.X / App.K; kg.RY = e.Y / App.K; }
            };
            ov.MouseMove += (s, e) => { if (kg != null && kg.Raton) { kg.RX = e.X / App.K; kg.RY = e.Y / App.K; } };
            ov.MouseUp += (s, e) => { if (kg != null) kg.Raton = false; };
            var bs = new List<Button>();
            foreach (var d in new[] { ("HUIR", 12), ("CURAR", 90) })
            {
                var b = new Button { Text = d.Item1, FlatStyle = FlatStyle.Flat, Font = Fnt("Consolas", 9, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Black, Cursor = Cursors.Hand, TabStop = false };
                b.FlatAppearance.BorderColor = Color.White; b.FlatAppearance.MouseOverBackColor = C(60, 40, 0);
                b.Size = new Size((int)(70 * App.K), (int)(24 * App.K));
                b.Location = new Point(ov.Width - (int)((d.Item2 + 70) * App.K), ov.Height - b.Height - (int)(10 * App.K));
                ov.Controls.Add(b); bs.Add(b);
            }
            bs[0].Click += (s, e) => KgSalir(true);
            bs[1].Click += (s, e) => Curar();
            kgCurar = bs[1];
            P.Controls.Add(ov); ov.BringToFront(); ov.Focus();
            kgOv = ov;
            Sonido("encuentro"); Sonido("rugido");
            kgTimer = new Timer { Interval = 20 };
            kgTimer.Tick += (s, e) =>
            {
                try { if (kg != null) { KgTick(); kgOv?.Invalidate(); } }
                catch (Exception ex) { App.Log("knight", ex); KgSalir(true); }
            };
            kgTimer.Start();
        }
        void NuevaEspada(int nace, int sigue) => kg.Espadas.Add(new Espada { Nace = nace, Sigue = sigue, Ang = Rnd.Next(8) * Math.PI / 4 });
        void NumeroFlot(string txt, Color col) => kg.Nums.Add(new Num { X = kg.X, Y = kg.Y - 10, T0 = Environment.TickCount, Txt = txt, Col = col });

        void Golpeado()
        {
            var e = kg; int ahora = Environment.TickCount;
            if (ahora < e.Inv || e.Fin != null) return;
            e.HP = Math.Max(0, e.HP - Dano); e.Inv = ahora + 1000; e.Golpes++;
            NumeroFlot("-" + Dano, C(255, 60, 60));
            Sonido("golpe"); if (!App.Aj.Epilepsia) e.Sacude = 8;
            if (e.HP <= 0) { e.Fin = "derrota"; e.FinT = ahora; }
        }
        void Roce()
        {
            var e = kg; int ahora = Environment.TickCount;
            if (ahora < e.Inv || e.Fin != null) return;
            e.TP = Math.Min(100.0, e.TP + 1.5); e.RoceT = ahora;
            if (ahora - e.UltRoce > 220) { e.UltRoce = ahora; Sonido("roce"); }
        }
        void Curar()
        {
            var e = kg; if (e == null || e.Fin != null) return;
            if (e.TP < CosteCura || e.HP >= HPMax) return;
            e.TP -= CosteCura; double cura = Math.Min(Cura, HPMax - e.HP); e.HP += cura; e.Curas++;
            e.CuraFlash = Environment.TickCount;
            NumeroFlot("+" + (int)cura, C(80, 255, 120)); Sonido("estrella");
            kgOv?.Focus();
        }

        void KgTick()
        {
            var e = kg; if (e == null) return;
            int ahora = Environment.TickCount, t = ahora - e.T0; double dt = Math.Min(60, ahora - e.Ultimo) / 1000.0; e.Ultimo = ahora;
            if (e.Sacude > 0) e.Sacude--;
            for (int i = e.Nums.Count - 1; i >= 0; i--) if (ahora - e.Nums[i].T0 > 800) e.Nums.RemoveAt(i);
            if (kgCurar != null)
            {
                bool listo = e.Fin == null && e.TP >= CosteCura && e.HP < HPMax;
                kgCurar.ForeColor = listo ? C(80, 255, 120) : C(90, 90, 90); kgCurar.FlatAppearance.BorderColor = kgCurar.ForeColor;
            }
            if (e.Fin != null) { if (ahora - e.FinT > 6000) KgSalir(true); return; }
            // mover el ALMA
            int vx = 0, vy = 0; bool despacio = false;
            if (Form.ActiveForm == P)
            {
                if (Tecla(0x25) || Tecla(0x41)) vx--;
                if (Tecla(0x27) || Tecla(0x44)) vx++;
                if (Tecla(0x26) || Tecla(0x57)) vy--;
                if (Tecla(0x28) || Tecla(0x53)) vy++;
                despacio = Tecla(0x10) || Tecla(0x58);
                if (Tecla(0x1B)) { KgSalir(true); return; }
                bool cur = Tecla(0x5A) || Tecla(0x20) || Tecla(0x0D);
                if (cur && !e.TeclaCura) Curar();
                e.TeclaCura = cur;
            }
            double vel = Vel * (despacio ? 0.5 : 1.0);
            if (vx != 0 || vy != 0) { double n = Math.Sqrt(vx * vx + vy * vy); e.X += vx / n * vel * dt; e.Y += vy / n * vel * dt; }
            else if (e.Raton)
            {
                double dx = e.RX - e.X, dy = e.RY - e.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 1) { double paso = Math.Min(d, vel * 1.3 * dt); e.X += dx / d * paso; e.Y += dy / d * paso; }
            }
            e.X = Math.Max(CX + 8, Math.Min(CX + CW - 8, e.X)); e.Y = Math.Max(CY + 8, Math.Min(CY + CH - 8, e.Y));
            // espadas que te persiguen
            foreach (var s in e.Espadas)
            {
                if (t < s.Nace || s.Estado == "fin") continue;
                int f = t - s.Nace;
                if (f < s.Sigue) { s.Estado = "sigue"; s.PX = e.X + Math.Cos(s.Ang) * 58; s.PY = e.Y + Math.Sin(s.Ang) * 58; }
                else if (f < s.Sigue + 220) { if (s.Estado != "rojo") { s.Estado = "rojo"; Sonido("aviso"); } }
                else if (f < s.Sigue + 400)
                {
                    if (s.Estado != "tajo") { s.Estado = "tajo"; Sonido("tajo"); }
                    double dl = Math.Abs((e.X - s.PX) * Math.Sin(s.Ang) - (e.Y - s.PY) * Math.Cos(s.Ang));
                    if (dl < 6) Golpeado(); else if (dl < 20) Roce();
                }
                else s.Estado = "fin";
            }
            // estrellas
            if (t >= Estrellas && !e.EstrellasHechas)
            {
                e.EstrellasHechas = true; Sonido("estrella");
                for (int i = 0; i < 7; i++)
                {
                    double ox = 486, oy = 118, tx = CX + 14 + Rnd.Next(CW - 28), ty = CY + 14 + Rnd.Next(CH - 28);
                    e.Estrellas.Add(new Estrella { X = ox, Y = oy, VX = (tx - ox) / 2.3, VY = (ty - oy) / 2.3, R = 3.0, Retraso = i * 160 });
                }
            }
            if (e.EstrellasHechas && !e.Explotadas)
            {
                foreach (var st in e.Estrellas)
                {
                    if (t - Estrellas < st.Retraso) continue;
                    if (t < Explota - 800) { st.X += st.VX * dt; st.Y += st.VY * dt; st.R = Math.Min(10.0, st.R + 4 * dt); }
                    else { st.X -= st.VX * 0.25 * dt; st.Y -= st.VY * 0.25 * dt; }
                    double d = Math.Sqrt((e.X - st.X) * (e.X - st.X) + (e.Y - st.Y) * (e.Y - st.Y));
                    if (d < 4) Golpeado(); else if (d < 16) Roce();
                }
                if (t >= Explota)
                {
                    e.Explotadas = true; Sonido("explota");
                    foreach (var st in e.Estrellas) { double gir = Rnd.NextDouble(); for (int k = 0; k < 6; k++) { double a = (k + gir) * Math.PI / 3; e.Trozos.Add(new Trozo { X = st.X, Y = st.Y, VX = Math.Cos(a) * 46, VY = Math.Sin(a) * 46, Vida = 1600 }); } }
                    e.Estrellas.Clear();
                }
            }
            for (int i = e.Trozos.Count - 1; i >= 0; i--)
            {
                var tr = e.Trozos[i]; tr.X += tr.VX * dt; tr.Y += tr.VY * dt; tr.Vida -= dt * 1000;
                if (tr.Vida <= 0) { e.Trozos.RemoveAt(i); continue; }
                double d = Math.Sqrt((e.X - tr.X) * (e.X - tr.X) + (e.Y - tr.Y) * (e.Y - tr.Y));
                if (d < 5) Golpeado(); else if (d < 15) Roce();
            }
            // lluvia de espadas
            double caida = Caida * (1 + 0.08 * (e.Nivel - 1));
            foreach (var fi in e.Filas)
            {
                if (t < fi.Nace || fi.Y > CY + CH + 24) continue;
                if (fi.Y == CY - 18) Sonido("tajo");
                fi.Y += caida * dt;
                for (int k = 0; k < 7; k++)
                {
                    if (k == fi.Hueco || k == fi.Hueco + 1) continue;
                    double sx = CX + 11 + k * 22, dx = Math.Abs(e.X - sx);
                    if (e.Y > fi.Y - 14 && e.Y < fi.Y + 16) { if (dx < 5) Golpeado(); else if (dx < 13) Roce(); }
                }
            }
            // tajo final
            if (t >= TajoFinal && !e.Tf)
            {
                bool vert = Rnd.Next(2) == 0;
                int lado = vert ? (e.X < CX + CW / 2.0 ? -1 : 1) : (e.Y < CY + CH / 2.0 ? -1 : 1);
                e.Tf = true; e.TfVert = vert; e.TfLado = lado; Sonido("aviso"); Sonido("rugido");
            }
            if (e.Tf && t >= TajoFinal + 1000 && t < TajoFinal + 1300)
            {
                if (!e.TfHecho) { e.TfHecho = true; Sonido("tajo"); if (!App.Aj.Epilepsia) e.Sacude = 10; }
                bool dentro = e.TfVert ? ((e.X - (CX + CW / 2.0)) * e.TfLado) > -8 : ((e.Y - (CY + CH / 2.0)) * e.TfLado) > -8;
                if (dentro) Golpeado();
            }
            // aguantar hasta el final = victoria
            if (t >= FinT && e.HP > 0)
            {
                e.Fin = "victoria"; e.FinT = ahora; Sonido("victoria");
                App.Aj.KnightVictorias = App.Aj.KnightVictorias + 1; App.Aj.Guardar();
            }
        }

        void PintarCombate(Graphics g, int W, int H)
        {
            var e = kg; if (e == null) return;
            int ahora = Environment.TickCount, t = ahora - e.T0;
            g.Clear(Color.Black);
            int ox = 0, oy = 0; if (e.Sacude > 0) { ox = Rnd.Next(-3, 4); oy = Rnd.Next(-3, 4); }
            g.TranslateTransform(ox, oy);
            using (var pg = new Pen(C(38, 12, 60), 1))
            {
                double desp = (t / 60) % 30;
                for (double x = -30 + desp; x < W; x += 30) g.DrawLine(pg, (float)x, 0, (float)x, H);
                for (double y = -30 + desp; y < H; y += 30) g.DrawLine(pg, 0, (float)y, W, (float)y);
            }
            string pose = e.Fin == "victoria" ? "brazos" : e.Fin == "derrota" ? "risa" : t < Espadas1 ? "roar"
                : ((t >= Estrellas - 300 && t < Explota + 600) || (e.Tf && t < TajoFinal + 1400)) ? "apunta" : "knight";
            if (kgImgs.TryGetValue(pose, out var img) && img != null)
            {
                GifFrame(img, kgInfo[pose], t);
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                double s = Math.Min(1.5, 190.0 / img.Height), iw = img.Width * s, ih = img.Height * s;
                g.DrawImage(img, (float)(600 - iw / 2), (float)(258 - ih), (float)iw, (float)ih);
                g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Default;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillRectangle(Brushes.Black, CX, CY, CW, CH);
            if (e.Tf && e.Fin == null && t < TajoFinal + 1300)
            {
                double q = t < TajoFinal + 1000 ? 70 + 50 * Math.Abs(Math.Sin(t / 90.0)) : 230;
                if (App.Aj.Epilepsia) q = 90;
                var col = t < TajoFinal + 1000 ? Color.FromArgb((int)q, 255, 0, 0) : Color.FromArgb((int)q, 255, 255, 255);
                float hw = CW / 2f, hh = CH / 2f;
                using (var br = new SolidBrush(col))
                {
                    if (e.TfVert) { float rx = e.TfLado < 0 ? CX : CX + hw; g.FillRectangle(br, rx, CY, hw, CH); }
                    else { float ry = e.TfLado < 0 ? CY : CY + hh; g.FillRectangle(br, CX, ry, CW, hh); }
                }
            }
            var verde = ahora - e.CuraFlash < 300 ? C(140, 255, 140) : C(0, 200, 0);
            using (var pen = new Pen(verde, 3)) g.DrawRectangle(pen, CX, CY, CW, CH);
            if (e.Fin == null)
            {
                using (var br = new SolidBrush(C(40, 40, 40))) g.FillRectangle(br, CX, CY - 12, CW, 5);
                using (var br = new SolidBrush(C(255, 255, 0))) g.FillRectangle(br, CX, CY - 12, (float)(CW * Math.Min(1.0, t / (double)FinT)), 5);
            }
            using (var blanco = new Pen(Color.White, 1.5f)) using (var rojoP = new Pen(C(255, 40, 40), 1.5f))
            {
                if (e.Fin == null)
                {
                    foreach (var s in e.Espadas)
                    {
                        if (s.Estado == "sigue" || s.Estado == "rojo")
                        {
                            double dx = -Math.Cos(s.Ang), dy = -Math.Sin(s.Ang), nx = -dy, ny = dx;
                            var pts = new[] { new PointF((float)(s.PX + dx * 17), (float)(s.PY + dy * 17)), new PointF((float)(s.PX + nx * 3.5), (float)(s.PY + ny * 3.5)), new PointF((float)(s.PX - dx * 12), (float)(s.PY - dy * 12)), new PointF((float)(s.PX - nx * 3.5), (float)(s.PY - ny * 3.5)) };
                            bool rojo = s.Estado == "rojo"; var pn = rojo ? rojoP : blanco;
                            using (var br = new SolidBrush(rojo ? C(120, 0, 0) : Color.Black)) g.FillPolygon(br, pts);
                            g.DrawPolygon(pn, pts);
                            double gx = s.PX - dx * 8, gy = s.PY - dy * 8;
                            g.DrawLine(pn, (float)(gx + nx * 7), (float)(gy + ny * 7), (float)(gx - nx * 7), (float)(gy - ny * 7));
                        }
                        else if (s.Estado == "tajo")
                        {
                            double q = Math.Max(0.0, Math.Min(1.0, 1 - (t - s.Nace - s.Sigue - 220) / 180.0));
                            g.SetClip(new RectangleF(CX, CY, CW, CH));
                            using (var pt = new Pen(Color.FromArgb((int)(255 * q), 255, 255, 255), (float)(2 + 9 * q)))
                            { double cx = Math.Cos(s.Ang), cy = Math.Sin(s.Ang); g.DrawLine(pt, (float)(s.PX - cx * 400), (float)(s.PY - cy * 400), (float)(s.PX + cx * 400), (float)(s.PY + cy * 400)); }
                            g.ResetClip();
                        }
                    }
                    g.SetClip(new RectangleF(CX, CY, CW, CH));
                    foreach (var fi in e.Filas)
                    {
                        if (t < fi.Nace || fi.Y > CY + CH + 24) continue;
                        for (int k = 0; k < 7; k++)
                        {
                            if (k == fi.Hueco || k == fi.Hueco + 1) continue;
                            float sx = CX + 11 + k * 22, sy = (float)fi.Y;
                            var pts = new[] { new PointF(sx, sy + 16), new PointF(sx + 3.5f, sy), new PointF(sx, sy - 12), new PointF(sx - 3.5f, sy) };
                            g.FillPolygon(Brushes.Black, pts); g.DrawPolygon(blanco, pts);
                            g.DrawLine(blanco, sx - 6, sy - 6, sx + 6, sy - 6);
                        }
                    }
                    g.ResetClip();
                    bool rojas = t >= Explota - 800;
                    foreach (var st in e.Estrellas)
                    {
                        if (t - Estrellas < st.Retraso) continue;
                        var pts = new PointF[12];
                        for (int k = 0; k < 12; k++) { double r = k % 2 == 0 ? st.R : st.R * 0.5; double a = k * Math.PI / 6 + t / 400.0; pts[k] = new PointF((float)(st.X + Math.Cos(a) * r), (float)(st.Y + Math.Sin(a) * r)); }
                        g.FillPolygon(Brushes.Black, pts); g.DrawPolygon(rojas ? rojoP : blanco, pts);
                        g.FillEllipse(Brushes.White, (float)(st.X - 1.5), (float)(st.Y - 1.5), 3, 3);
                    }
                    foreach (var tr in e.Trozos)
                    {
                        int al = (int)Math.Max(0, Math.Min(255, tr.Vida / 4));
                        using (var br = new SolidBrush(Color.FromArgb(al, 255, 255, 255))) g.FillEllipse(br, (float)(tr.X - 3), (float)(tr.Y - 3), 6, 6);
                    }
                    bool inv = ahora < e.Inv;
                    if (ahora - e.RoceT < 120) Corazon(g, e.X, e.Y, 9.5, Color.White);
                    if (inv && App.Aj.Epilepsia) Corazon(g, e.X, e.Y, 7, Color.FromArgb(140, 255, 0, 0));
                    else if (!inv || ((int)(ahora / 90) % 2 == 0)) Corazon(g, e.X, e.Y, 7, Color.Red);
                }
            }
            foreach (var nu in e.Nums)
            {
                double q = (ahora - nu.T0) / 800.0; int al = (int)Math.Max(0, Math.Min(255, 255 * (1 - q)));
                using (var f = FntP("Consolas", 11, FontStyle.Bold)) using (var br = new SolidBrush(Color.FromArgb(al, nu.Col.R, nu.Col.G, nu.Col.B)))
                    g.DrawString(nu.Txt, f, br, (float)(nu.X + 8), (float)(nu.Y - 22 * q));
            }
            g.ResetTransform(); g.ScaleTransform(App.K, App.K);
            // TP
            using (var f = FntP("Consolas", 11, FontStyle.Bold)) g.DrawString("TP", f, Brushes.White, 30, 66);
            using (var br = new SolidBrush(C(60, 20, 0))) g.FillRectangle(br, 36, 90, 16, 160);
            bool lleno = e.TP >= CosteCura;
            using (var br = new SolidBrush(lleno ? C(255, 200, 64) : C(255, 160, 64))) g.FillRectangle(br, 36, (float)(90 + 160 * (1 - e.TP / 100.0)), 16, (float)(160 * e.TP / 100.0));
            g.DrawRectangle(Pens.White, 36, 90, 16, 160);
            float ym = (float)(90 + 160 * (1 - CosteCura / 100.0));
            using (var pen = new Pen(C(80, 255, 120), 2)) g.DrawLine(pen, 32, ym, 56, ym);
            using (var f = FntP("Consolas", 9, FontStyle.Bold)) using (var br = new SolidBrush(C(255, 160, 64))) g.DrawString((int)e.TP + "%", f, br, 28, 254);
            using (var f = FntP("Consolas", 7.5, FontStyle.Bold)) using (var br = new SolidBrush(lleno ? C(80, 255, 120) : C(150, 150, 150))) g.DrawString(lleno ? "Z: CURAR" : "roza los\nataques", f, br, 60, 230);
            // la vida de Kris
            Caja(g, 150, 266, 300, 40);
            using (var f = FntP("Consolas", 12, FontStyle.Bold)) using (var br = new SolidBrush(C(0, 200, 255))) g.DrawString("KRIS", f, br, 160, 270);
            using (var f = FntP("Consolas", 8, FontStyle.Bold)) g.DrawString("LV " + e.Nivel, f, Brushes.White, 162, 288);
            using (var f = FntP("Consolas", 9, FontStyle.Bold)) g.DrawString("HP", f, Brushes.White, 226, 280);
            using (var br = new SolidBrush(C(120, 0, 0))) g.FillRectangle(br, 250, 282, 110, 10);
            using (var br = new SolidBrush(e.HP <= 40 ? C(255, 220, 0) : C(0, 200, 255))) g.FillRectangle(br, 250, 282, (float)(110 * Math.Min(1.0, e.HP / HPMax)), 10);
            using (var f = FntP("Consolas", 10, FontStyle.Bold)) g.DrawString((int)e.HP + "/" + HPMax, f, Brushes.White, 368, 278);
            // texto del combate
            string txt = "* Tu vista se estrecha. ...El mundo gira a tu alrededor.";
            if (e.Fin == "victoria") txt = "* ¡Has aguantado! * El Knight cruza los brazos... y se va volando.";
            else if (e.Fin == "derrota") txt = "* Kris quedó DOWN. * El Knight se ríe.";
            else if (t < Espadas1) txt = "* The Roaring Knight appeared. (LV " + e.Nivel + ")";
            else if (t < Estrellas) txt = "* Notas algo flotando justo detrás de tu cabeza...";
            else if (t < Lluvia) txt = "* Te mareas. Ves estrellas doradas...";
            else if (t < Espadas2) txt = "* Llueven espadas. * Busca el hueco.";
            else if (t >= TajoFinal) txt = "* El Knight levanta la espada... * ¡APÁRTATE!";
            if (txt != e.Txt) { e.Txt = txt; e.TxtT0 = ahora; }
            int nl = (int)Math.Min(txt.Length, Math.Max(0, (ahora - e.TxtT0) / 28));
            Caja(g, 12, 10, W - 24, 50);
            using (var f = FntP("Consolas", 11, FontStyle.Bold)) g.DrawString(txt.Substring(0, nl), f, Brushes.White, new RectangleF(22, 16, W - 44, 42));
            if (e.Fin != null)
            {
                bool gana = e.Fin == "victoria";
                Caja(g, 160, 76, 280, 168);
                string big = gana ? "VICTORIA" : "DOWN";
                float tw = AnchoTexto(big, "Consolas", 30);
                TextoColor(g, big, "Consolas", 30, 300 - tw / 2, 86, gana ? C(255, 255, 0) : C(255, 40, 40), C(0, 0, 0), 5);
                string lin = gana
                    ? $"golpes recibidos: {e.Golpes}   curas: {e.Curas}\nHP restante: {(int)e.HP}/{HPMax}\nvictorias contra el Knight: {App.Aj.KnightVictorias}\nsiguiente combate: LV {Math.Min(6, e.Nivel + 1)}"
                    : $"has aguantado {Math.Round((e.FinT - e.T0) / 1000.0, 1)} de {Math.Round(FinT / 1000.0, 1)} s\nvictorias contra el Knight: {App.Aj.KnightVictorias}\nconsejo: roza los ataques para\nllenar el TP y cúrate con Z";
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    using (var f = FntP("Consolas", 9, FontStyle.Bold)) g.DrawString(lin, f, Brushes.White, new RectangleF(164, 136, 272, 76), sf);
                    using (var f = FntP("Consolas", 8)) using (var br = new SolidBrush(C(170, 170, 170))) g.DrawString("(clic para salir)", f, br, new RectangleF(164, 222, 272, 16), sf);
                }
            }
            else using (var f = FntP("Consolas", 7)) using (var br = new SolidBrush(C(150, 150, 150)))
                g.DrawString("flechas / WASD · Mayús = despacio · arrastra con el ratón · Z = curar · ESC", f, br, 150, 248);
        }

        void LiberarImgs() { foreach (var im in kgImgs.Values) if (im != null) im.Dispose(); kgImgs.Clear(); kgInfo.Clear(); }
        void KgSalir(bool hablar)
        {
            if (kgTimer != null) { kgTimer.Stop(); kgTimer.Dispose(); kgTimer = null; }
            if (kgOv != null) { try { P.Controls.Remove(kgOv); } catch { } kgOv.Dispose(); kgOv = null; }
            kgCurar = null;
            LiberarImgs();
            var e = kg; kg = null;
            if (e == null && !hablar) return;
            P.Transicion = false;
            if (!hablar) return;
            if (e != null && e.Fin == "victoria") { P.ActorPose("K", "risa", 2500); Decir(Azar(K.L("Gana"))); }
            else if (e != null && e.Fin == "derrota") { P.ActorPose("K", "risa", 2500); Decir(Azar(K.L("Pierde"))); }
            else Decir("* Has huido del combate. * El Knight ni se ha movido.");
            Invalidar();
        }
    }
}
