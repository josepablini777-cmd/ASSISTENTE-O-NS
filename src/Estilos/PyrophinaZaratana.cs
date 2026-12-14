// c00lgui (Estilo 'kaiju'): Pyrophina vs Zaratana, pelea de kaijus de Mewgenics. Cada clic o app hace atacar a una; barras de vida,
// fase 2 a media vida (tormenta de fuego / meteornado), K.O. con collar para la ganadora y segundo asalto a los 7 s.
// (La intro "Transicion-Kaiju" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("kaiju")]
    public class PyrophinaZaratana : Estilo
    {
        public override int BordePanel => 4;
        const string FE = "EdmundMcMillen_INTLv4";

        class Part { public char T; public int D, V; public double X, Y, VX, VY; }

        // estado que sobrevive al cambio de skin
        static int hpP = 1000, hpZ = 1000;
        static bool faseP, faseZ, fin;
        static string ganadora = "";
        static int collarP, collarZ;
        static readonly List<Part> parts = new List<Part>();

        Timer revTimer;
        Image fondo;
        int acc; float fase;

        // ================= intro (Transicion-Kaiju) =================
        public override bool Intro(string msg)
        {
            var fnd = Img(K.S("IntroImg")); var ta = Img(K.S("Cartel")); var tb = Img(K.S("Cartel2"));
            P.IRecursos.Add(fnd); P.IRecursos.Add(ta); P.IRecursos.Add(tb);
            const string leyenda = "WMEW 99.9: \"¡OH, DIOS! ¡EL LAGARTO DEL TRUENO SE ESTÁ PELEANDO CON LA TORTUGA ESPACIAL! ¡SALGAN DE AHÍ!\"";
            bool jp = false;
            using (var ifc = new System.Drawing.Text.InstalledFontCollection()) foreach (var fa in ifc.Families) if (fa.Name == "Yu Gothic") jp = true;
            const string EM = "EdmundMcMillen_INTLv4";
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                const int choque = 16;
                int sx = 0, sy = 0; if (p >= choque && p <= choque + 9) { sx = App.Rnd.Next(-9, 10); sy = App.Rnd.Next(-7, 8); }
                if (fnd != null) ImagenCubrir(g, fnd, -12 + sx, -8 + sy, W + 24, H + 16, 0.5f, 0.6f); else g.Clear(C(60, 50, 50));
                using (var b = new SolidBrush(Color.FromArgb(70, 140, 50, 20))) g.FillRectangle(b, 0, 0, W, H);
                if (p < choque)
                {
                    using (var b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                    if ((p % 6) < 4) TextoContorno(g, "¡ÚLTIMA HORA!", EM, 34, W / 2 - 110, 24, C(255, 60, 50), 7);
                }
                double t = Math.Min(1.0, p / (double)choque), e = t * t;
                if (ta != null) g.DrawImage(ta, (int)(-260 + e * (W / 2.0 - 10) + sx), 34 + sy, 216, 276);
                if (tb != null) g.DrawImage(tb, (int)(W + 20 - e * (W / 2.0 + 30) + sx), 78 + sy, 268, 236);
                if (p >= choque && p < choque + 3) using (var b = new SolidBrush(Color.FromArgb(220, 255, 250, 230))) g.FillRectangle(b, 0, 0, W, H);
                if (p >= choque && p < choque + 20)
                {
                    int q = p - choque;
                    for (int i = 0; i < 10; i++)
                    {
                        double ang = i * 36 * Math.PI / 180, d = 20 + q * 9, s = 30 + q * 3; int al = Math.Max(0, 200 - q * 10);
                        using (var b = new SolidBrush(Color.FromArgb(al, 210, 200, 190)))
                            g.FillEllipse(b, (float)(W / 2.0 + Math.Cos(ang) * d * 1.6 - s / 2), (float)(236 + Math.Sin(ang) * d * 0.4 - s / 2), (float)s, (float)(s * 0.7));
                    }
                }
                if (p >= choque + 2)
                {
                    TextoContorno(g, "PYROPHINA", EM, 46, 16, 6, C(255, 120, 30), 8);
                    TextoContorno(g, "ZARATANA", EM, 46, W - 20 - AnchoTexto("ZARATANA", EM, 46), 6, C(200, 190, 236), 8);
                    double tam = 84 + Math.Max(0, choque + 8 - p) * 7;
                    TextoContorno(g, "VS", EM, (float)tam, (float)(W / 2 - tam * 0.42), (float)(130 - tam * 0.6), C(255, 214, 60), 9);
                }
                if (p >= choque + 6 && jp)
                    using (var f = FntP("Yu Gothic", 13, FontStyle.Bold)) using (var b = new SolidBrush(C(255, 236, 200))) using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                        g.DrawString("ピロフィナ 対 ザラタナ", f, b, new RectangleF(0, 168, W, 26), fmt);
                if (p >= 30)
                {
                    using (var b = new SolidBrush(Color.FromArgb(225, 10, 8, 12))) g.FillRectangle(b, 0, H - 54, W, 54);
                    using (var b = new SolidBrush(C(255, 200, 40))) g.FillRectangle(b, 0, H - 54, W, 3);
                    int n = Math.Min(leyenda.Length, (p - 30) * 5);
                    using (var f = FntP("TikaFont Adjusted", 11, FontStyle.Bold)) using (var b = new SolidBrush(C(255, 226, 120)))
                        g.DrawString(leyenda.Substring(0, n), f, b, new RectangleF(14, H - 48, W - 28, 46));
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) Sonido("radio"); if (p == 8) Sonido("pruge"); if (p == 12) Sonido("zruge"); if (p == 16) Sonido("pisoton");
                if (p > 70) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(76, pintar, alTick, msg);
            return true;
        }

        public override void Entrar()
        {
            acc = 0;
            fondo = Img(K.S("FondoImg"));
            revTimer = new Timer { Interval = 7000 };
            revTimer.Tick += (s, e) => P.Seguro(Reiniciar2);
            if (fin) { revTimer.Start(); }
            Ataque("P", null);   // Construir-UI 'kaiju'
        }
        public override void Salir()
        {
            if (revTimer != null) { revTimer.Stop(); revTimer.Dispose(); revTimer = null; }
            Sacudidor.Parar();
            if (fondo != null) { fondo.Dispose(); fondo = null; }
        }

        void Reiniciar2()
        {
            revTimer.Stop();
            Reiniciar();
            Sonido("intro");
            Decir("WMEW 99.9: Steven las ha vuelto a invocar. ¡Segundo asalto!");
            Invalidar();
        }
        void Reiniciar()
        {
            hpP = 1000; hpZ = 1000; faseP = false; faseZ = false; fin = false; ganadora = "";
            parts.Clear();
            foreach (var a in P.Actores.Values) { a.Visible = true; a.Alfa = 1f; }
            P.InvalidarEscena();
        }
        void Cara2(string clave, int ms) { if (P.ActorIds.Count >= 2) P.ActorPose(P.ActorIds[1], clave, ms); }
        double[] Centro(string id)
        {
            if (!P.Actores.TryGetValue(id, out var a)) return new double[] { 500, 150 };
            return new double[] { a.Rect.X + a.Rect.Width / 2.0, a.Rect.Y + a.Rect.Height * 0.45 };
        }

        // ================= ataques =================
        public override void ClicActor(string id) => Ataque(id, null);
        public override void AlAbrirApp(BotonDef b, string linea) => Ataque(Rnd.Next(2) == 0 ? "P" : "Z", linea);
        public override void AbreWeb(BotonDef b) => Decir($"WMEW 99.9: {b.Nombre} ha sido aplastado. Abriendo la versión web entre los escombros.");
        public override void NoEncontrada(BotonDef b) => Decir($"WMEW 99.9: No hay rastro de {b.Nombre}. Probablemente aplastado.");
        public override void Idle(int r)
        {
            if (r < 70) Ataque(Rnd.Next(2) == 0 ? "P" : "Z", null);
            else if (r < 80)
            {
                if (Rnd.Next(2) == 0) { Sonido("pruge"); Decir("Pyrophina: ¡GRRRRRAAAARRRGH!"); }
                else { Sonido("zruge"); Decir("Zaratana: ¡GRRRR, GRRRRR!"); }
            }
            else Decir(Azar(K.Idle));
        }

        void Ataque(string q, string texto)
        {
            if (P.Ocupado) return;
            if (q != "P" && q != "Z") q = "P";
            if (fin) { Decir("WMEW 99.9: La pelea ha terminado. Steven las está volviendo a invocar..."); return; }
            string obj = q == "P" ? "Z" : "P";
            int dmg = Rnd.Next(45, 111); if (q == "P" ? faseP : faseZ) dmg += 30;
            var co = Centro(obj); var ca = Centro(q);
            string msg;
            if (q == "P")
            {
                if (Rnd.Next(3) == 0)
                {
                    Cara("fuego", 2600); Sonido("pfuego"); msg = $"Pyrophina: ¡AAARGH! *Aliento de fuego.* Zaratana pierde {dmg}.";
                    for (int i = 0; i < 34; i++)
                    {
                        Rnd.NextDouble();
                        parts.Add(new Part { T = 'f', D = i, X = ca[0] + 40, Y = ca[1] - 30, VX = (co[0] - ca[0] - 40) / 14.0 + (Rnd.NextDouble() - 0.5) * 2, VY = (co[1] - ca[1] + 30) / 14.0 + (Rnd.NextDouble() - 0.5) * 3, V = 16 });
                    }
                }
                else { Cara("ataque", 1800); Sonido("pataque"); msg = $"Pyrophina: *Zarpazo y lanzamiento.* Zaratana pierde {dmg}."; }
            }
            else
            {
                if (Rnd.Next(3) == 0)
                {
                    Cara2("meteoros", 2600); Sonido("zmeteoros"); msg = $"Zaratana: *Bombardeo de meteoritos.* Pyrophina pierde {dmg}.";
                    for (int i = 0; i < 6; i++) { double tx = co[0] + Rnd.Next(-50, 51); parts.Add(new Part { T = 'm', D = i * 4, X = tx - 90, Y = -20, VX = 5, VY = 9, V = (int)((co[1] + 40) / 9) }); }
                }
                else { Cara2("ataque", 1500); Sonido("zataque"); msg = $"Zaratana: ¡GRRRR, GRRRRR! *Embestida.* Pyrophina pierde {dmg}."; }
            }
            if (texto != null) msg = $"{texto} (-{dmg})";
            if (obj == "P") hpP -= dmg; else hpZ -= dmg;
            int hpObj = obj == "P" ? hpP : hpZ;
            P.ActorGolpe(obj);
            P.NuevoFlotante("-" + dmg, (float)(co[0] - 18), (float)(co[1] - 70), q == "P" ? C(255, 150, 40) : C(200, 190, 255), 30, FE);
            Sacudidor.Sacudir(6);
            if (hpObj <= 0)
            {
                if (obj == "P") hpP = 0; else hpZ = 0;
                fin = true; ganadora = q; if (q == "P") collarP++; else collarZ++;
                parts.Clear();
                if (P.Actores.TryGetValue(obj, out var perd)) { perd.Alfa = 0.25f; perd.Hasta = 0; perd.Pose = "main"; }
                P.NuevoFlotante("K.O.", (float)(co[0] - 30), (float)(co[1] - 40), C(255, 60, 50), 40, FE);
                if (q == "P") { Cara("gana", 6500); Sonido("pgana"); msg = "WMEW 99.9: ¡PYROPHINA GANA! Te da las gracias... y su collar."; }
                else { Cara2("gana", 6500); Sonido("zgana"); msg = "WMEW 99.9: ¡ZARATANA GANA! Te da las gracias... y su collar."; }
                if (revTimer != null) { revTimer.Stop(); revTimer.Start(); }
            }
            else if (!(obj == "P" ? faseP : faseZ) && hpObj <= 500)
            {
                if (obj == "P") faseP = true; else faseZ = true;
                if (obj == "P") { Sonido("pruge"); msg = "WMEW 99.9: ¡Pyrophina está a media vida! ¡Desata la TORMENTA DE FUEGO!"; }
                else { Sonido("zruge"); msg = "WMEW 99.9: ¡Zaratana está a media vida! ¡Desata el METEORNADO!"; }
            }
            Decir(msg);
            Invalidar();
        }

        // ================= reloj (Kaiju-Particulas, cada 50 ms) =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; fase += 0.14f; Paso(); }
        }
        void Paso()
        {
            float Z = App.K; double W = Math.Max(700, P.ClientSize.Width / Z);
            if (!fin)
            {
                if (faseP && Rnd.Next(2) == 0) parts.Add(new Part { T = 'b', D = 0, X = Rnd.Next(380, (int)W), Y = 250, VX = (Rnd.NextDouble() - 0.5) * 2, VY = -1.5 - Rnd.NextDouble() * 2.5, V = 60 });
                if (faseZ && Rnd.Next(9) == 0) parts.Add(new Part { T = 'm', D = 0, X = Rnd.Next(300, (int)W - 60), Y = -20, VX = 4, VY = 7, V = 40 });
            }
            if (parts.Count > 0)
            {
                for (int i = parts.Count - 1; i >= 0; i--)
                {
                    var p = parts[i];
                    if (p.D > 0) { p.D--; continue; }
                    p.X += p.VX; p.Y += p.VY; p.V--;
                    if (p.V <= 0 || p.Y > 330)
                    {
                        if (p.T == 'm' && p.Y > 60 && p.Y < 260)
                        {
                            Sonido("zmeteoro");
                            for (int j = 0; j < 5; j++) parts.Add(new Part { T = 'p', D = 0, X = p.X, Y = p.Y, VX = (Rnd.NextDouble() - 0.5) * 6, VY = -Rnd.NextDouble() * 4, V = 10 });
                        }
                        parts.RemoveAt(i);
                    }
                }
                P.InvalidarEscena();
            }
            P.Invalidate(new Rectangle(0, (int)(270 * Z), (int)(200 * Z), (int)(30 * Z)));
        }

        // ================= pintura =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C(30, 26, 30));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.35f, 0.75f);
            using (var b = new SolidBrush(C(60, 120, 40, 20))) g.FillRectangle(b, 0, 0, W, H);
            Degradado(g, 0, 0, 420, H, C(228, 14, 10, 16), C(160, 14, 10, 16), 0);
            Degradado(g, 420, 0, 70, H, C(160, 14, 10, 16), C(0, 14, 10, 16), 0);
            Degradado(g, 400, 210, W - 400, H - 210, C(0, 8, 6, 10), C(200, 8, 6, 10), 90);
            foreach (var q in new[] { new[] { 498, 70 }, new[] { 666, 90 } })
                using (var b = new SolidBrush(C(110, 0, 0, 0))) g.FillEllipse(b, q[0] - q[1], 236, 2 * q[1], 20);
            using (var b = new SolidBrush(C(240, 12, 8, 10))) g.FillRectangle(b, 0, 0, W, 52);
            using (var b = new SolidBrush(C(255, 200, 40))) g.FillRectangle(b, 0, 52, W, 6);
            using (var neg = new SolidBrush(C(12, 8, 10)))
                for (int x = -10; x < W; x += 16) g.FillPolygon(neg, new[] { new PointF(x, 52), new PointF(x + 8, 52), new PointF(x + 2, 58), new PointF(x - 6, 58) });

            if (faseP && !fin)
                using (var gl = new LinearGradientBrush(new Rectangle(400, 120, W - 400, 140), C(0, 255, 120, 30), C(120, 255, 90, 20), 90f)) g.FillRectangle(gl, 400, 121, W - 400, 138);
            P.PintarActores(g);

            Particulas(g);
            Vida(g, "PYROPHINA", hpP, 420, 62, 156, C(240, 90, 30), faseP);
            Vida(g, "ZARATANA", hpZ, 590, 62, 156, C(150, 140, 210), faseZ);
            if ((int)Math.Floor(fase * 1.5) % 2 == 0) using (var b = new SolidBrush(C(240, 30, 30))) g.FillEllipse(b, 16, 283, 10, 10);
            TextoContorno(g, "EN DIRECTO", FE, 15, 32, 277, C(255, 214, 60), 3);
            TextoContorno(g, $"COLLARES  Pyrophina {collarP}  ·  Zaratana {collarZ}", FE, 13, 140, 279, C(255, 236, 200), 3);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // caja de radio: WMEW 99.9 en directo
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            using (var r = RutaRedonda(x, y, w, h, 10))
            {
                using (var b = new SolidBrush(C(230, 14, 10, 14))) g.FillPath(b, r);
                using (var pen = new Pen(C(255, 200, 40), 2)) g.DrawPath(pen, r);
            }
            using (var t = RutaRedonda(x + 10, y - 13, 98, 18, 8)) using (var b = new SolidBrush(C(255, 200, 40))) g.FillPath(b, t);
            using (var b = new SolidBrush(C(220, 30, 30))) g.FillEllipse(b, x + 16, y - 9, 9, 9);
            using (var f = FntP(FE, 8)) g.DrawString("WMEW 99.9", f, Brushes.Black, x + 28, y - 13);
        }

        static void Particulas(Graphics g)
        {
            foreach (var p in parts)
            {
                if (p.D > 0) continue;
                switch (p.T)
                {
                    case 'b':
                        using (var b = new SolidBrush(C(Math.Min(255, p.V * 5), 255, 110 + (p.V % 4) * 30, 30))) g.FillEllipse(b, (float)p.X, (float)p.Y, 4, 4);
                        break;
                    case 'f':
                        {
                            double s = 8 + (16 - p.V) * 2.2; int al = Math.Max(0, Math.Min(230, p.V * 16));
                            using (var b = new SolidBrush(C(al, 255, 90, 20))) g.FillEllipse(b, (float)(p.X - s / 2), (float)(p.Y - s / 2), (float)s, (float)s);
                            using (var b = new SolidBrush(C(al, 255, 230, 120))) g.FillEllipse(b, (float)(p.X - s / 4), (float)(p.Y - s / 4), (float)(s / 2), (float)(s / 2));
                            break;
                        }
                    case 'm':
                        using (var pen = new Pen(C(170, 255, 170, 80), 4)) g.DrawLine(pen, (float)(p.X - p.VX * 5), (float)(p.Y - p.VY * 5), (float)p.X, (float)p.Y);
                        using (var b = new SolidBrush(C(120, 112, 124))) g.FillEllipse(b, (float)(p.X - 7), (float)(p.Y - 7), 15, 15);
                        using (var pen = new Pen(C(40, 36, 44), 2)) g.DrawEllipse(pen, (float)(p.X - 7), (float)(p.Y - 7), 15, 15);
                        break;
                    case 'p':
                        using (var b = new SolidBrush(C(Math.Min(255, p.V * 25), 150, 140, 150))) g.FillEllipse(b, (float)p.X, (float)p.Y, 6, 6);
                        break;
                }
            }
        }

        // barra de vida de jefe con nombre, al estilo de Mewgenics
        static void Vida(Graphics g, string nombre, int hp, int x, int y, int w, Color col, bool fase2)
        {
            using (var placa = RutaRedonda(x - 2, y - 2, w + 4, 22, 10))
            {
                using (var b = new SolidBrush(C(220, 22, 14, 16))) g.FillPath(b, placa);
                using (var pen = new Pen(C(20, 10, 10), 2.5f)) g.DrawPath(pen, placa);
            }
            using (var b = new SolidBrush(C(70, 22, 22))) g.FillRectangle(b, x + 3, y + 3, w - 6, 14);
            Color c = fase2 ? C(255, Math.Min(255, col.R + 30), Math.Min(255, col.G + 50), Math.Min(255, col.B + 20)) : col;
            int ancho = (int)((w - 6) * Math.Max(0, hp) / 1000.0);
            using (var b = new SolidBrush(c)) g.FillRectangle(b, x + 3, y + 3, ancho, 14);
            using (var b = new SolidBrush(C(70, 255, 255, 255))) g.FillRectangle(b, x + 3, y + 3, ancho, 5);
            string txt = hp <= 0 ? nombre + "  K.O." : fase2 ? $"¡{nombre}!  {hp}" : $"{nombre}  {hp}";
            TextoContorno(g, txt, FE, 13, x + 6, y + 1, C(255, 250, 235), 3);
        }

        // cartel de película de monstruos: negro con borde naranja
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.Clear(enBarra ? C(12, 8, 10) : C(26, 16, 34));
            using (var br = new SolidBrush(hover ? C(230, 90, 20) : C(26, 18, 24))) g.FillRectangle(br, 0, 0, W, H);
            using (var br = new SolidBrush(C(70, 255, 200, 60))) g.FillRectangle(br, 2 * Z, 2 * Z, W - 4 * Z, 3 * Z);
            using (var pen = new Pen(C(255, 120, 30), 2 * Z)) g.DrawRectangle(pen, Z, Z, W - 2 * Z, H - 2 * Z);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(b.Text, b.Font, Brushes.Black, new RectangleF(1.5f * Z, 1.5f * Z, W, H), fmt);
                using (var br = new SolidBrush(hover ? C(255, 250, 230) : C(255, 236, 200))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            }
            return true;
        }
    }
}
