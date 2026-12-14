// c00lgui (Estilo 'arana'): Velvet, la araña de Gunsaw. Guarida con telarañas, seda para escupir sobre los botones, hambre que
// envuelve visitantes en capullos, confianza que acaba en trampa (el "abracito") y seis ojos que brillan.
// (La intro "Transicion-Velvet" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("arana")]
    public class Velvet : Estilo
    {
        // estado que sobrevive al cambio de skin (el $script:vv de c00lgui)
        static double Seda = 6.0, Hambre = 30.0, Confianza = 0.0;
        static int Capullos, Visitas, TrampaT, Mueve = -1, MueveT, Fx;
        static readonly MusicaFondo musica = new MusicaFondo("skins\\velvet\\creeps.mp3", 0.6);
        static BotonDef telarana; static int telas;
        static Timer telTimer;

        const double SedaMax = 8, SedaRegen = 0.005, HambreSola = 0.008;
        const int Escupir = 2, HambreApp = 14, ConfianzaPaso = 18, Trampa = 80, TrampaFin = 34;
        static readonly int[][] PosCapullos = { new[] { 432, 128 }, new[] { 470, 160 }, new[] { 508, 118 }, new[] { 452, 206 }, new[] { 496, 196 } };

        int acc;
        static double Volumen => Math.Max(0.0, Math.Min(1.0, 0.6 * App.Aj.Volumen / 100.0));

        // ================= intro (Transicion-Velvet) =================
        int viT0; readonly HashSet<string> viHechos = new HashSet<string>();
        const int VFicha = 1500, VRed = 4900, VBaja = 6200, VNombre = 7300, VFin = 9800;
        static void TextoMarcadoV(Graphics g, string txt, Font f, float x, float y)
        {
            var col = C(226, 222, 230); float px = x;
            using (var sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                foreach (var trozo in System.Text.RegularExpressions.Regex.Split(txt, @"(\{[rgb]\})"))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(trozo, @"^\{([rgb])\}$");
                    if (m.Success) { col = m.Groups[1].Value == "r" ? C(230, 40, 50) : m.Groups[1].Value == "g" ? C(40, 220, 60) : C(226, 222, 230); continue; }
                    if (trozo.Length == 0) continue;
                    using (var br = new SolidBrush(col)) g.DrawString(trozo, f, br, px, y, sf);
                    px += g.MeasureString(trozo, f, new PointF(0, 0), sf).Width;
                }
            }
        }
        public override bool Intro(string msg)
        {
            var carga = Img(K.S("Carga")); var vel = Img("skins\\velvet\\velvet.png");
            P.IRecursos.Add(carga); P.IRecursos.Add(vel);
            viT0 = 0; viHechos.Clear();
            var lineas = K.L("IntroLineas");
            var stats = new List<string>(K.L("IntroStats")); stats.AddRange(K.L("IntroPie"));
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                int ms = viT0 > 0 ? Environment.TickCount - viT0 : 0;
                g.Clear(C(12, 5, 10));
                using (var blanco = new SolidBrush(C(222, 218, 226)))
                {
                    if (ms < VRed)
                    {
                        using (var lin = new Pen(C(18, 255, 255, 255), 1)) for (int y = 0; y < H; y += 3) g.DrawLine(lin, 0, y, W, y);
                        if (carga != null)
                        {
                            double ch = H * 0.9, cw = carga.Width * ch / carga.Height;
                            var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)Math.Min(1.0, ms / 700.0) };
                            using (var ia = new System.Drawing.Imaging.ImageAttributes())
                            {
                                ia.SetColorMatrix(cm);
                                g.DrawImage(carga, new Rectangle((int)(W - cw - 30), (int)((H - ch) / 2), (int)cw, (int)ch), 0, 0, carga.Width, carga.Height, GraphicsUnit.Pixel, ia);
                            }
                        }
                        int n = Math.Min(6, Math.Max(0, (ms - 150) / 80));
                        TextoColor(g, "GUNSAW".Substring(0, n), "Consolas", 30, 26, 14, C(230, 30, 50), C(20, 4, 8), 4);
                        if (ms < VFicha)
                        {
                            using (var f = FntP("Consolas", 10)) using (var b = new SolidBrush(C(150, 140, 156)))
                                g.DrawString("cargando" + new string('.', (ms / 300) % 4), f, b, 30, 64);
                        }
                        else
                        {
                            using (var f = FntP("Consolas", 20, FontStyle.Bold)) g.DrawString("VELVET", f, blanco, 28, 56);
                            using (var f9 = FntP("Consolas", 9))
                            {
                                for (int i = 0; i < lineas.Count; i++)
                                {
                                    int t0 = VFicha + 300 + i * 380; if (ms < t0) break;
                                    int nn = Math.Min(lineas[i].Length, (ms - t0) / 12);
                                    g.DrawString(lineas[i].Substring(0, nn), f9, blanco, 30, 96 + i * 16);
                                }
                                int tStats = VFicha + 300 + lineas.Count * 380;
                                if (ms >= tStats) { int j = 0; foreach (var s in stats) { TextoMarcadoV(g, s, f9, 30, 200 + j * 16); j++; } }
                            }
                        }
                    }
                    else
                    {
                        double q = Math.Min(1.0, (ms - VRed) / 1200.0);
                        Red(g, (float)(W * 0.6), 0, (float)(H * 1.5 * q), C(190, 230, 225, 235), 13, 8, 172, Math.Max(1, (int)(8 * q)));
                        Red(g, 0, 0, (float)(H * 0.8 * q), C(120, 230, 225, 235), 6, 0, 90, Math.Max(1, (int)(5 * q)));
                        if (ms >= VBaja && vel != null)
                        {
                            double q2 = Math.Min(1.0, (ms - VBaja) / 900.0), ee = 1 - Math.Pow(1 - q2, 3);
                            double vh = H * 0.92, vw = vel.Width * vh / vel.Height;
                            double vx = W * 0.74 - vw / 2 + Math.Sin(ms / 700.0) * 3, vy = (1 - ee) * (-vh) + ee * (H - vh);
                            using (var pen = new Pen(C(200, 230, 225, 235), 1.5f)) g.DrawLine(pen, (float)(vx + vw * 0.47), 0, (float)(vx + vw * 0.47), (float)(vy + vh * 0.06));
                            g.DrawImage(vel, (float)vx, (float)vy, (float)vw, (float)vh);
                            double al = Math.Max(0.0, Math.Min(1.0, (ms - VBaja - 900) / 400.0));
                            if (al > 0)
                                foreach (var oo in D.Arr(K["Ojos"]))
                                {
                                    var o = D.Arr(oo); if (o.Length < 3) continue;
                                    double ox = vx + D.Num(o[0], 0) * vw, oy = vy + D.Num(o[1], 0) * vh, rad = 12 * D.Num(o[2], 1);
                                    using (var gp = new GraphicsPath())
                                    {
                                        gp.AddEllipse((float)(ox - rad), (float)(oy - rad), (float)(2 * rad), (float)(2 * rad));
                                        using (var br = new PathGradientBrush(gp) { CenterColor = C((int)(230 * al), 255, 40, 60), SurroundColors = new[] { C(0, 255, 0, 30) } })
                                            g.FillPath(br, gp);
                                    }
                                }
                        }
                        if (ms >= VNombre)
                        {
                            double q3 = Math.Min(1.0, (ms - VNombre) / 400.0), ee = 1 - Math.Pow(1 - q3, 3);
                            TextoColor(g, "VELVET", "Consolas", 54, (float)(36 - (1 - ee) * 320), 60, C(236, 228, 232), C(140, 10, 30), 8);
                            if (ms >= VNombre + 450) TextoColor(g, "Arachnid  ·  14/14 species  ·  Gunsaw", "Consolas", 13, 42, 132, C(230, 60, 80), C(20, 4, 8), 4);
                            if (ms >= VNombre + 1000)
                            {
                                string txt = "Hola, cielo... ¿te has perdido?"; int n = Math.Min(txt.Length, (ms - VNombre - 1000) / 60);
                                TextoColor(g, txt.Substring(0, n), "Segoe UI", 19, 44, 170, C(255, 255, 255), C(90, 10, 30), 5);
                            }
                        }
                    }
                }
                if (ms < 400) using (var b = new SolidBrush(Color.FromArgb((int)(255 * (1 - ms / 400.0)), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { viT0 = Environment.TickCount; MusicaOn(); }
                int ms = Environment.TickCount - viT0;
                foreach (var ev in new[] { Tuple.Create(VRed, "escupe"), Tuple.Create(VBaja, "siseo"), Tuple.Create(VBaja + 900, "latido") })
                    if (ms >= ev.Item1 && viHechos.Add(ev.Item2)) Sonido(ev.Item2);
                if (ms > VFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(400, pintar, alTick, msg);
            return true;
        }

        public override void Entrar() { acc = 0; TrampaT = 0; Mueve = -1; }
        public override void Salir()
        {
            MusicaOff();
            if (telTimer != null) { telTimer.Stop(); telTimer.Dispose(); telTimer = null; }
            telarana = null;
            TrampaT = 0; Mueve = -1;
        }

        void MusicaOn() { musica.On(); }
        static void MusicaOff() { musica.Off(); }
        static string Fmt(string f, params object[] a) { try { return string.Format(f ?? "", a); } catch { return f; } }

        // ================= telarañas sobre botones =================
        void InvalidarBotones() { if (P.Grid != null) foreach (Control c in P.Grid.Controls) c.Invalidate(); }
        string EscupirBoton()
        {
            var btns = new List<Button>();
            if (P.Grid != null) foreach (Control c in P.Grid.Controls) if (c is Button bt && bt.Tag is BotonDef) btns.Add(bt);
            if (btns.Count == 0) return null;
            var b = btns[Rnd.Next(btns.Count)];
            telarana = (BotonDef)b.Tag; telas++;
            InvalidarBotones();
            if (telTimer == null)
            {
                telTimer = new Timer { Interval = 25000 };
                telTimer.Tick += (s, e) => { telTimer.Stop(); telarana = null; InvalidarBotones(); };
            }
            telTimer.Stop(); telTimer.Start();
            Invalidar();
            return b.Text;
        }
        string Escupe()
        {
            if (Seda < Escupir || telarana != null) return null;
            var presa = EscupirBoton();
            if (presa != null) { Seda -= Escupir; Sonido("escupe"); }
            return presa;
        }
        public override bool AntesDeAbrir(BotonDef b)
        {
            if (telarana == null || !ReferenceEquals(telarana, b)) return false;
            telarana = null; if (telTimer != null) telTimer.Stop();
            InvalidarBotones();
            Decir("*Rompes la telaraña.* Qué fuerte eres, cielo... vuelve a pulsar para abrirlo.");
            return true;
        }

        // ================= acciones =================
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            string esp = Azar(K.L("Especies")); Visitas++;
            Hambre = Math.Min(100.0, Hambre + HambreApp);
            P.NuevoFlotante("+1 " + esp, 420, 236, C(255, 90, 110), 13, "Consolas");
            if (Hambre >= 100.0) { NuevoCapullo(esp); return; }
            if (Rnd.Next(100) < 25) { var p = Escupe(); if (p != null) { Decir(Fmt(Azar(K.L("EscupeApp")), p)); return; } }
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}, cielo. Te abro la web. La web... qué palabra tan bonita. Es mi especialidad.");
        public override void NoEncontrada(BotonDef b) { Sonido("siseo"); Decir($"{b.Nombre} no está, cariño. Se habrá escapado de la telaraña. *Se relame.* Ya volverá. Siempre vuelven."); }

        void NuevoCapullo(string esp)
        {
            Capullos++; Hambre = 0.0; Fx = 14;
            Sonido("capullo");
            DecirFijo(Fmt(Azar(K.L("Capullo")), esp));
            Invalidar();
        }
        public override void ClicActor(string id)
        {
            if (TrampaT > 0) return;
            Confianza = Math.Min(100.0, Confianza + ConfianzaPaso);
            if (Confianza >= 100.0) { HacerTrampa(); return; }
            Sonido("abrazo");
            for (int i = 0; i < 2; i++) P.NuevoFlotante("♥", 580 + Rnd.Next(0, 120), 90 + Rnd.Next(0, 80), C(230, 40, 70), 20, "Segoe UI Symbol");
            if (Confianza >= 60.0) { Sonido("latido"); Decir(Azar(K.L("Abrazo3"))); }
            else if (Confianza >= 30.0) Decir(Azar(K.L("Abrazo2")));
            else Decir(Azar(K.L("Abrazo1")));
        }
        void HacerTrampa()
        {
            TrampaT = Trampa; Confianza = 0.0;
            Sonido("lunge");
            Sacudidor.Sacudir(10);
            InvalidarBotones();
            DecirFijo(Azar(K.L("Trampa")), "x", 500);
        }
        public override void Idle(int r)
        {
            if (TrampaT > 0) return;
            if (r < 52) { var p = Escupe(); if (p != null) Decir(Fmt(Azar(K.L("Escupe")), p)); else Decir(Azar(K.Idle)); }
            else if (Hambre >= 70 && r < 76) { Sonido("siseo"); Decir(Azar(K.L("Hambrienta"))); }
            else Decir(Azar(K.Idle));
        }

        // ================= capullos con el ratón =================
        static int CapulloEn(PointF p)
        {
            int n = Math.Min(5, Capullos);
            for (int i = 0; i < n; i++) { var c = PosCapullos[i]; if (p.X >= c[0] - 12 && p.X <= c[0] + 12 && p.Y >= c[1] - 36 && p.Y <= c[1] + 2) return i; }
            return -1;
        }
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (b != MouseButtons.Left) return false;
            int i = CapulloEn(p); if (i < 0) return false;
            Mueve = i; MueveT = 20; Sonido("siseo"); Decir(Azar(K.L("CapulloClic")));
            return true;
        }
        public override bool Pulsable(PointF p) => CapulloEn(p) >= 0;

        // ================= reloj (Vv-Tick, cada 50 ms) =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            int ahora = Environment.TickCount;
            if (!App.Aj.Sonido) MusicaOff();
            else if (!musica.Activa) MusicaOn();
            else musica.Tick();
            if (Seda < SedaMax) Seda = Math.Min(SedaMax, Seda + SedaRegen);
            if (TrampaT == 0 && Hambre < 100.0) Hambre = Math.Min(99.9, Hambre + HambreSola);
            if (Confianza > 0.0) Confianza = Math.Max(0.0, Confianza - 0.03);
            if (TrampaT > 0)
            {
                TrampaT--;
                if (TrampaT == TrampaFin) { DecirFijo(Azar(K.L("TrampaFin")), "x"); InvalidarBotones(); }
            }
            if (MueveT > 0) { MueveT--; if (MueveT == 0) Mueve = -1; }
            if (Fx > 0) Fx--;
            if (P.Actores.TryGetValue("V", out var a))
            {
                int q = Trampa - TrampaT;
                if (TrampaT > 0 && q < 16) { a.OX = -(float)Math.Sin(q / 16.0 * Math.PI) * 90; a.OY = -(float)Math.Sin(q / 16.0 * Math.PI) * 14; }
                else { a.OX = (float)Math.Sin(ahora / 900.0) * 4; a.OY = (float)Math.Sin(ahora / 650.0) * 2.5f; }
            }
            P.InvalidarEscena();
            float Z = App.K;
            P.Invalidate(new Rectangle(0, (int)(270 * Z), (int)(410 * Z), (int)(50 * Z)));
        }

        // ================= pintura =================
        static void Rc(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        static void Tx(Graphics g, string s, string fam, double tam, FontStyle st, Color c, float x, float y)
        { using (var f = FntP(fam, tam, st)) using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y); }

        // telaraña en abanico colgada de un punto (ángulos en grados; 90 = hacia abajo)
        static void Red(Graphics g, float cx, float cy, float radio, Color col, int n, double a1, double a2, int anillos)
        {
            using (var pen = new Pen(col, 1.1f))
            {
                var pts = new double[n][];
                for (int i = 0; i < n; i++)
                {
                    double an = (a1 + (a2 - a1) * i / (n - 1)) * Math.PI / 180;
                    pts[i] = new[] { Math.Cos(an), Math.Sin(an) };
                    g.DrawLine(pen, cx, cy, (float)(cx + Math.Cos(an) * radio), (float)(cy + Math.Sin(an) * radio));
                }
                for (int r = 1; r <= anillos; r++)
                {
                    double f = r / (anillos + 0.4);
                    for (int i = 0; i < n - 1; i++)
                    {
                        var p1 = pts[i]; var p2 = pts[i + 1]; double cmb = f * (0.92 + 0.08 * ((i + r) % 2));
                        g.DrawLine(pen, (float)(cx + p1[0] * radio * f), (float)(cy + p1[1] * radio * f), (float)(cx + p2[0] * radio * cmb), (float)(cy + p2[1] * radio * cmb));
                    }
                }
            }
        }

        static void Brillo(Graphics g, float ox, float oy, float rad, int alfa)
        {
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(ox - rad, oy - rad, 2 * rad, 2 * rad);
                using (var pgb = new PathGradientBrush(gp) { CenterColor = C(Math.Max(0, Math.Min(255, alfa)), 255, 60, 70), SurroundColors = new[] { C(0, 255, 0, 30) } }) g.FillPath(pgb, gp);
            }
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Degradado(g, 0, 0, W, H, C(36, 14, 32), C(8, 4, 8), 90);
            var rn = new Random(11);
            using (var roca = new SolidBrush(C(14, 6, 12)))
            {
                for (int i = 0; i < 9; i++)
                {
                    int rx = 400 + i * 44 + rn.Next(-8, 8); int rh = rn.Next(18, 46);
                    g.FillPolygon(roca, new[] { new PointF(rx - 30, H), new PointF(rx + rn.Next(-10, 10), H - rh), new PointF(rx + 34, H) });
                }
                for (int i = 0; i < 8; i++)
                {
                    int rx = 400 + i * 50 + rn.Next(-10, 10);
                    var p1 = new PointF(rx - 18, 56); var p2 = new PointF(rx + rn.Next(-6, 6), 56 + rn.Next(12, 34)); var p3 = new PointF(rx + 20, 56);
                    g.FillPolygon(roca, new[] { p1, p2, p3 });
                }
            }
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(520, 70, 260, 260);
                using (var pgb = new PathGradientBrush(gp) { CenterColor = C(70, 200, 20, 40), SurroundColors = new[] { C(0, 200, 20, 40) } }) g.FillPath(pgb, gp);
            }
            Red(g, 470, 58, 250, C(95, 230, 225, 235), 11, 12, 168, 7);
            Red(g, W, 56, 150, C(70, 230, 225, 235), 6, 90, 180, 5);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(200, 20, 8, 16))) g.FillPath(b, pan);
                using (var pen = new Pen(C(200, 24, 44), 2)) g.DrawPath(pen, pan);
            }
            Red(g, 9, 61, 60, C(60, 230, 225, 235), 5, 0, 90, 4);
            using (var b = new SolidBrush(C(130, 0, 0, 0))) g.FillEllipse(b, 590, 306, 140, 14);
            using (var lin = new Pen(C(14, 255, 255, 255), 1)) for (int y = 56; y < H; y += 3) g.DrawLine(lin, 404, y, W, y);
            Rc(g, C(10, 4, 8), 0, 0, W, 52);
            Rc(g, C(200, 24, 44), 0, 52, W, 3);
            {
                float sx = 500, sy = 26;
                using (var pat = new Pen(C(200, 24, 44), 2))
                    foreach (int lado in new[] { -1, 1 })
                        for (int j = 0; j <= 3; j++)
                            g.DrawLines(pat, new[] { new PointF(sx, sy - 3 + j * 3), new PointF(sx + lado * (9 + j), sy - 9 + j * 5), new PointF(sx + lado * (15 + j * 2), sy + 2 + j * 5) });
                using (var b = new SolidBrush(C(30, 8, 16))) g.FillEllipse(b, sx - 6, sy - 7, 12, 16);
                using (var pen = new Pen(C(200, 24, 44), 1.5f)) g.DrawEllipse(pen, sx - 6, sy - 7, 12, 16);
                using (var pen = new Pen(C(150, 230, 225, 235), 1)) g.DrawLine(pen, sx, 0, sx, sy - 7);
            }

            P.PintarActores(g);
            Superposicion(g, W, H);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            using (var s = RutaRedonda(x + 3, y + 3, w, h, 8)) using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillPath(b, s);
            using (var r = RutaRedonda(x, y, w, h, 8))
            {
                using (var b = new SolidBrush(C(232, 22, 10, 18))) g.FillPath(b, r);
                using (var pen = new Pen(C(200, 24, 44), 1.6f)) g.DrawPath(pen, r);
            }
            Red(g, x + w, y, 22, C(120, 230, 225, 235), 4, 90, 180, 3);
        }

        static void Capullo(Graphics g, float x, float y, int menea)
        {
            float ox = menea > 0 ? (float)Math.Sin(menea * 1.3) * 4 : 0;
            using (var pen = new Pen(C(150, 230, 225, 235), 1)) g.DrawLine(pen, x, 58, x + ox, y - 34);
            using (var b = new SolidBrush(C(90, 0, 0, 0))) g.FillEllipse(b, x - 9 + ox + 3, y - 34 + 3, 18, 36);
            using (var b = new SolidBrush(C(222, 214, 220))) g.FillEllipse(b, x - 9 + ox, y - 34, 18, 36);
            using (var hilo = new Pen(C(160, 150, 136, 150), 1))
                for (int j = 0; j < 5; j++) { float yy = y - 30 + j * 6.5f; g.DrawBezier(hilo, x - 9 + ox, yy, x - 3 + ox, yy + 4, x + 3 + ox, yy - 2, x + 9 + ox, yy + 3); }
            using (var pen = new Pen(C(120, 100, 116), 1)) g.DrawEllipse(pen, x - 9 + ox, y - 34, 18, 36);
        }

        void Superposicion(Graphics g, int W, int H)
        {
            int nc = Math.Min(5, Capullos);
            for (int i = 0; i < nc; i++) { var c = PosCapullos[i]; Capullo(g, c[0], c[1], Mueve == i ? MueveT : 0); }
            if (Capullos > 5) Tx(g, "+" + (Capullos - 5), "Consolas", 8, FontStyle.Bold, C(222, 214, 220), 520, 196);
            if (Fx > 0) Rc(g, C(Math.Min(255, Fx * 6), 180, 10, 30), 404, 56, W - 404, H - 56);
            int tr = TrampaT;
            if (tr > 0)
            {
                double q = Trampa - tr, al = Math.Min(1.0, q / 8.0) * Math.Min(1.0, tr / 10.0);
                Rc(g, C((int)(150 * al), 10, 0, 6), 404, 56, W - 404, H - 56);
                Red(g, 404, 56, 420, C((int)(200 * al), 240, 235, 240), 9, 0, 90, 7);
                Red(g, W, 56, 380, C((int)(170 * al), 240, 235, 240), 8, 90, 180, 6);
            }
            double inten = tr > 0 ? 1.0 : Math.Max(0.0, (Hambre - 55.0) / 45.0);
            if (P.Actores.TryGetValue("V", out var a) && inten > 0.02 && a.Actual != null)
            {
                var img = a.Actual; var r = a.Rect;
                double s = Math.Min((double)r.Width / img.Width, (double)r.Height / img.Height), iw = img.Width * s, ih = img.Height * s;
                double ix = r.X + (r.Width - iw) / 2 + a.OX, iy = r.Y + r.Height - ih + a.OY;
                double lat = App.Aj.Epilepsia ? 1.0 : 0.8 + 0.2 * Math.Sin(Environment.TickCount / 260.0);
                foreach (var oo in D.Arr(K["Ojos"]))
                {
                    var o = D.Arr(oo); if (o.Length < 3) continue;
                    double o0 = D.Num(o[0], 0), o1 = D.Num(o[1], 0), o2 = D.Num(o[2], 1);
                    Brillo(g, (float)(ix + o0 * iw), (float)(iy + o1 * ih), (float)(14 * o2), (int)(255 * Math.Min(1.0, inten * 1.3) * lat));
                }
            }
            // abajo: SEDA (8 hilos), HAMBRE y la CONFIANZA (el abracito)
            Color osc = C(230, 26, 10, 20), cl = C(236, 228, 232), roj = C(230, 40, 60);
            YtPastilla(g, 16, 280, 140, 24, osc, null, Color.Empty, 8);
            Tx(g, "SEDA", "Consolas", 7.5, FontStyle.Bold, cl, 26, 285);
            int sd = (int)Math.Floor(Seda);
            for (int i = 0; i < (int)SedaMax; i++)
            {
                float px = 62 + i * 11;
                using (var pen = new Pen(i < sd ? C(236, 228, 232) : C(70, 50, 62), 2))
                {
                    g.DrawLine(pen, px, 286, px + 4, 298); g.DrawLine(pen, px + 4, 286, px, 298);
                }
            }
            YtPastilla(g, 162, 280, 124, 24, osc, null, Color.Empty, 8);
            Tx(g, "HAMBRE", "Consolas", 7.5, FontStyle.Bold, cl, 170, 285);
            using (var p1 = RutaRedonda(214, 287, 64, 10, 5)) using (var b = new SolidBrush(C(50, 20, 34))) g.FillPath(b, p1);
            if (Hambre > 1) using (var p2 = RutaRedonda(214, 287, (float)Math.Max(10.0, 64.0 * Hambre / 100.0), 10, 5)) using (var b = new SolidBrush(roj)) g.FillPath(b, p2);
            YtPastilla(g, 292, 280, 106, 24, osc, null, Color.Empty, 8);
            Tx(g, "♥", "Segoe UI Symbol", 9, FontStyle.Bold, roj, 300, 283);
            using (var p1 = RutaRedonda(322, 287, 68, 10, 5)) using (var b = new SolidBrush(C(50, 20, 34))) g.FillPath(b, p1);
            if (Confianza > 1) using (var p2 = RutaRedonda(322, 287, (float)Math.Max(10.0, 68.0 * Confianza / 100.0), 10, 5)) using (var b = new SolidBrush(C(255, 130, 160))) g.FillPath(b, p2);
        }

        // ================= botones =================
        static void TelaranaBoton(Graphics g, float W, float H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(C(55, 255, 255, 255))) g.FillRectangle(b, 0, 0, W, H);
            using (var seda = new Pen(C(215, 245, 245, 250), 1.2f * App.K))
            {
                float cx = W / 2, cy = H / 2; int n = 10;
                var d = new double[n][];
                for (int i = 0; i < n; i++) { double a = 2 * Math.PI * i / n; d[i] = new[] { Math.Cos(a), Math.Sin(a) }; }
                foreach (var v in d) g.DrawLine(seda, cx, cy, (float)(cx + v[0] * W * 0.62), (float)(cy + v[1] * H * 0.9));
                foreach (double f in new[] { 0.25, 0.5, 0.78 })
                {
                    var pts = new PointF[n];
                    for (int i = 0; i < n; i++) pts[i] = new PointF((float)(cx + d[i][0] * W * 0.62 * f), (float)(cy + d[i][1] * H * 0.9 * f));
                    g.DrawPolygon(seda, pts);
                }
            }
        }

        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(10, 4, 8) : C(21, 9, 17));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 6 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(150, 16, 36) : C(30, 13, 24))) g.FillPath(br, rr);
                using (var pen = new Pen(C(200, 24, 44), 1.6f * Z)) g.DrawPath(pen, rr);
            }
            if (!enBarra)
                using (var tp = new Pen(C(90, 230, 225, 235), 0.8f * Z))
                {
                    for (int q = 1; q <= 3; q++) g.DrawArc(tp, -q * 5 * Z, -q * 5 * Z, q * 10 * Z, q * 10 * Z, 0, 90);
                    g.DrawLine(tp, 0, 0, 14 * Z, 6 * Z); g.DrawLine(tp, 0, 0, 6 * Z, 14 * Z);
                }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(236, 228, 232))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            var def = b.Tag as BotonDef;
            if (telarana != null && def != null && ReferenceEquals(def, telarana)) TelaranaBoton(g, W, H);
            else if (TrampaT > TrampaFin && b.Parent == P.Grid) TelaranaBoton(g, W, H);
            return true;
        }
    }
}
