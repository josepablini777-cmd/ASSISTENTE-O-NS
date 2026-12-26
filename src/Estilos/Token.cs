// c00lgui (Estilo 'femta'): Token (femtanyl). Ciudad roja con puntos de imprenta, vinilo, pegatinas blancas con sombra roja,
// cada app es una ficha, palabras de canciones que saltan, HYPE y modo BREAKCORE.
// Intro "Transicion-Token": la ficha cae, el logo en llamas, cortes con las portadas y el cartel final.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("femta")]
    public class Token : Estilo
    {
        public override int BordePanel => 4;

        class Palabra { public string Txt; public double X, Y; public int T, Rot; }
        static readonly string[] Palabras = { "CH4S3R", "P3T", "M3SS", "S33K H3LP", "KATAMARI", "ACT RIGHT", "DINNER!", "LOTTERY", "HEAD UP", "GIRL HELL 1999", "WAR GIRL", "H3Y", "REACTOR" };
        static readonly string[] Canciones = { "AND IM GONE", "DINNER!", "MAGFEST", "WEIGHTLESS!", "REACTOR", "BODY THE PISTOL", "MIX. 01 - PICKMEUP!", "MIX. 02 - BOTHERED!" };

        // estado que sobrevive al cambio de skin
        static int tkFichas, tkFx, tkCd = 1; static double tkHype;
        static readonly List<Palabra> tkPal = new List<Palabra>();

        Image fondo, logo; int acc;

        public override void Entrar()
        {
            fondo = Img(K.S("FondoImg")); logo = Img(K.S("Logo"));
            foreach (var q in quietas) q.Dispose(); quietas.Clear();   // se pudo dibujar antes de tener las fotos: hay que repetirlo
        }
        public override void Salir()
        {
            if (fondo != null) { fondo.Dispose(); fondo = null; }
            if (logo != null) { logo.Dispose(); logo = null; }
            foreach (var q in quietas) q.Dispose(); quietas.Clear();
            Sacudidor.Parar();
            tkCd = 1;
        }

        // ================= la intro (Transicion-Token) =================
        public override bool Intro(string msg)
        {
            var port = new Image[8];
            for (int i = 1; i <= 8; i++) port[i - 1] = Img(@"skins\token\portada" + i + ".jpg");
            var fuego = Img(K.S("Logo"));
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                var rn = new Random(p * 31 + 7);
                var rojo = C(230, 20, 40);
                if (p < 12)
                {
                    g.Clear(C(6, 4, 6));
                    for (int i = 0; i < 260; i++) using (var b = new SolidBrush(C(rn.Next(40, 160), 255, 255, 255))) g.FillRectangle(b, rn.Next(0, W), rn.Next(0, H), rn.Next(1, 4), 1);
                    if (p % 4 < 3) TextoColor(g, "INSERT TOKEN", "Consolas", 34, W / 2f - 128, H / 2f - 64, C(255, 255, 255), rojo, 4);
                    using (var b = new SolidBrush(C(60, 60, 66))) g.FillRectangle(b, W / 2f - 34, H / 2f + 34, 68, 10);
                    g.FillRectangle(Brushes.Black, W / 2f - 22, H / 2f + 37, 44, 4);
                    if (p < 9)
                    {
                        float cy = -30 + p * ((H / 2f + 34) / 8f);
                        using (var b = new SolidBrush(C(255, 206, 70))) g.FillEllipse(b, W / 2f - 14, cy, 28, 28);
                        using (var pn = new Pen(C(160, 110, 20), 2)) g.DrawEllipse(pn, W / 2f - 14, cy, 28, 28);
                        TextoColor(g, "T", "Arial Black", 14, W / 2f - 6, cy + 4, C(160, 110, 20), C(255, 230, 140), 1);
                    }
                    using (var f = FntP("Consolas", 12, FontStyle.Bold)) g.DrawString(p >= 9 ? "CREDIT 01" : "CREDIT 00", f, Brushes.White, W - 120, H - 28);
                }
                else if (p < 24)
                {
                    g.Clear(p == 12 || p == 13 ? C(120, 0, 14) : C(6, 4, 6));
                    if (fuego != null)
                    {
                        double e = Math.Max(1.0, 1.6 - (p - 12) * 0.12), lh = H * 0.8 * e, lw = fuego.Width * lh / fuego.Height;
                        g.DrawImage(fuego, (float)(W / 2.0 - lw / 2 + rn.Next(-5, 6)), (float)(H / 2.0 - lh / 2 + rn.Next(-4, 5)), (float)lw, (float)lh);
                    }
                    for (int i = 0; i < 5; i++) using (var b = new SolidBrush(C(120, 230, 20, 40))) g.FillRectangle(b, 0, rn.Next(0, H), W, rn.Next(1, 5));
                }
                else if (p < 52)
                {
                    int c = (p - 24) / 3; var rc = new Random(c * 7 + 3);
                    g.Clear(c % 2 == 0 ? C(6, 4, 6) : C(70, 0, 10));
                    var im = port[c % 8];
                    if (im != null)
                    {
                        int lado = 190 + rc.Next(0, 70);
                        var st = g.Save(); g.TranslateTransform((float)(W * 0.62 + rc.Next(-60, 60)), H / 2f + rc.Next(-20, 20)); g.RotateTransform(rc.Next(-9, 10));
                        using (var b = new SolidBrush(rojo)) g.FillRectangle(b, -lado / 2f + 6, -lado / 2f + 6, lado + 12, lado + 12);
                        g.FillRectangle(Brushes.White, -lado / 2f - 6, -lado / 2f - 6, lado + 12, lado + 12);
                        g.DrawImage(im, -lado / 2f, -lado / 2f, lado, lado);
                        g.Restore(st);
                    }
                    string pal = Canciones[c % 8];
                    var st2 = g.Save(); g.TranslateTransform(rc.Next(20, 120), rc.Next(50, H - 80)); g.RotateTransform(rc.Next(-10, 11));
                    TextoColor(g, pal, "Arial Black", 26 + rc.Next(0, 12), 0, 0, C(255, 255, 255), rojo, 6);
                    g.Restore(st2);
                    using (var sl = new Pen(C(60, 0, 0, 0), 1)) for (int y = 0; y < H; y += 3) g.DrawLine(sl, 0, y, W, y);
                }
                else
                {
                    g.Clear(C(6, 4, 6));
                    double cx = W * 0.7, cy = H * 0.5, rot = p * 3;
                    using (var br = new SolidBrush(C(90, 230, 20, 40)))
                        for (int i = 0; i < 14; i++)
                        {
                            double a1 = Math.PI / 180 * (rot + i * 25.7 - 6), a2 = Math.PI / 180 * (rot + i * 25.7 + 6);
                            g.FillPolygon(br, new[] { new PointF((float)cx, (float)cy), new PointF((float)(cx + 900 * Math.Cos(a1)), (float)(cy + 900 * Math.Sin(a1))), new PointF((float)(cx + 900 * Math.Cos(a2)), (float)(cy + 900 * Math.Sin(a2))) });
                        }
                    var im = port[0];
                    if (im != null)
                    {
                        float lado = H * 0.78f;
                        var st = g.Save(); g.TranslateTransform((float)cx, (float)cy); g.RotateTransform(-4);
                        using (var b = new SolidBrush(rojo)) g.FillRectangle(b, -lado / 2 + 8, -lado / 2 + 8, lado + 14, lado + 14);
                        g.FillRectangle(Brushes.White, -lado / 2 - 7, -lado / 2 - 7, lado + 14, lado + 14);
                        g.DrawImage(im, -lado / 2 + rn.Next(-2, 3), -lado / 2, lado, lado);
                        g.Restore(st);
                    }
                    double t = Math.Min(1.0, (p - 52) / 5.0), e2 = 1 - Math.Pow(1 - t, 3);
                    TextoColor(g, "TOKEN", "Arial Black", 78, (float)(-380 + e2 * 404), 56, C(255, 255, 255), rojo, 10);
                    if (p >= 56) TextoColor(g, "femtanyl", "Consolas", 26, 30, 160, C(255, 60, 70), C(0, 0, 0), 4);
                    if (p >= 59) TextoColor(g, "T0K3N 1NS3RT3D", "Consolas", 16, 32, 200, C(255, 255, 255), C(0, 0, 0), 3);
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) Sonido("glitch");
                if (p == 9) Sonido("moneda");
                if (p == 12) Sonido("golpe");
                if (p == 24) Sonido("breakcore");
                if (p == 52) Sonido("golpe");
                if (p > 68) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(74, pintar, alTick, msg);
            foreach (var i in port) P.IRecursos.Add(i);
            P.IRecursos.Add(fuego);
            return true;
        }

        void NuevaPalabra() { tkPal.Add(new Palabra { Txt = Azar(Palabras), X = Rnd.Next(416, 620), Y = Rnd.Next(70, 230), T = 24, Rot = Rnd.Next(-14, 15) }); }
        void Portada(int n)
        {
            tkCd = n;
            if (!P.Actores.TryGetValue("K", out var a)) return;
            string pose = n == 1 ? "main" : "cd" + n;
            a.Base = pose; P.ActorPose("K", pose, 0);
        }
        void Breakcore()
        {
            tkHype = 0; tkFx = 60;
            Sonido("breakcore"); Sacudidor.Sacudir(12);
            for (int i = 0; i < 4; i++) NuevaPalabra();
            DecirFijo(Azar(new[] { "¡¡BREAKCORE MODE!! *Todo tiembla. Token está feliz.*", "¡DROP! *Las ventanas vibran a 200 BPM.*", "¡¡MÁS ALTO!! *Se le cae una oreja. Se la vuelve a poner sin dejar de bailar.*" }));
        }

        public override void ClicActor(string id)
        {
            if (P.Actores.TryGetValue("K", out var a)) a.Temblor = 10;
            Portada((tkCd % 8) + 1);
            tkHype = Math.Min(100, tkHype + 22);
            Sonido("golpe"); NuevaPalabra();
            if (tkHype >= 100) Breakcore(); else Decir(Azar(K.Clic));
            Invalidar();
        }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            tkFichas++; Sonido("moneda");
            P.NuevoFlotante("+1 TOKEN", 180, 262, C(255, 60, 70), 20, "Consolas");
            if (tkFichas % 10 == 0) Breakcore(); else Decir(linea);
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) { Sonido("glitch"); Decir($"{b.Nombre} N0T F0UND. Te abro la web. A todo volumen."); }
        public override void NoEncontrada(BotonDef b)
        {
            Sonido("glitch"); if (P.Actores.TryGetValue("K", out var a)) a.Temblor = 10;
            Decir($"ERR0R: {b.Nombre} no existe. *Token le pega un cabezazo a la pantalla. Sigue sin existir.*");
        }
        public override void Idle(int r)
        {
            if (r < 25) { NuevaPalabra(); Sonido("glitch"); Decir(Azar(K.Idle)); }
            else if (r < 35)
            {
                Sonido("golpe"); if (P.Actores.TryGetValue("K", out var a)) a.Temblor = 8;
                Decir("*Le pega un cabezazo al altavoz. Suena más fuerte.* Mejor.");
            }
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50;
                bool hay = false;
                if (tkHype > 0) { tkHype = Math.Max(0.0, tkHype - 0.35); hay = true; }
                if (tkFx > 0)
                {
                    tkFx--; hay = true;
                    if (P.Actores.TryGetValue("K", out var a) && tkFx % 5 == 0) a.Temblor = 5;
                    if (tkFx % 9 == 0) NuevaPalabra();
                    if (tkFx % 3 == 0) Portada(Rnd.Next(1, 9));
                    if (tkFx % 12 == 0) Sacudidor.Sacudir(4);
                }
                for (int i = tkPal.Count - 1; i >= 0; i--) { var w = tkPal[i]; w.T--; w.Y -= 1.2; hay = true; if (w.T <= 0) tkPal.RemoveAt(i); }
                if (hay) Invalidar();
            }
        }

        // ================= escena =================
        // Lo que no se mueve (ciudad, miles de puntos, panel, vinilo, barra) se dibuja una vez y se guarda ya hecho (26/12/2026: era lo que daba lag).
        // Dos huecos: el panel y la pantalla completa se pintan a la vez a distinto tamaño.
        readonly List<Bitmap> quietas = new List<Bitmap>();
        void PintarQuieto(Graphics g, int W, int H)
        {
            float[] m; using (var t = g.Transform) m = t.Elements;
            int bw = (int)Math.Ceiling(W * m[0]) + 1, bh = (int)Math.Ceiling(H * m[3]) + 1;
            if (m[1] != 0 || m[2] != 0 || m[0] <= 0 || m[3] <= 0 || bw > 5000 || bh > 5000) { Quieto(g, W, H); return; }
            string clave = W + "|" + H + "|" + m[0] + "|" + m[3];
            var q = quietas.Find(x => (string)x.Tag == clave);
            if (q == null)
            {
                q = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb) { Tag = clave };
                using (var gq = Graphics.FromImage(q)) { gq.ScaleTransform(m[0], m[3]); Quieto(gq, W, H); }
                quietas.Insert(0, q);
                while (quietas.Count > 2) { quietas[2].Dispose(); quietas.RemoveAt(2); }
            }
            var st = g.Save();
            g.ResetTransform(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(q, new Rectangle((int)Math.Round(m[4]), (int)Math.Round(m[5]), bw, bh), 0, 0, bw, bh, GraphicsUnit.Pixel);
            g.Restore(st);
        }
        void Quieto(Graphics g, int W, int H)
        {
            // la ciudad roja de la portada de "ALL THE TIME" (femtanyl), con puntos de imprenta
            g.Clear(C(12, 6, 8));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 52, W, H - 52, 0.5f, 0.5f);
            using (var b = new SolidBrush(C(110, 40, 0, 8))) g.FillRectangle(b, 0, 52, W, H - 52);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pt = new SolidBrush(C(46, 0, 0, 0)))
                for (int y = 56; y < H; y += 6) for (double x = ((y / 6.0) % 2) * 3; x < W; x += 6) g.FillEllipse(pt, (float)x, y, 2.4f, 2.4f);
            // panel negro detrás de los botones, con borde blanco como una pegatina
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(225, 10, 6, 8))) g.FillPath(b, pan);
                using (var p = new Pen(Color.White, 2)) g.DrawPath(p, pan);
            }
            // un vinilo asomando detrás de la portada
            int vx = 668, vy = 160, vr = 94;
            using (var b = new SolidBrush(C(14, 12, 14))) g.FillEllipse(b, vx - vr, vy - vr, 2 * vr, 2 * vr);
            using (var sur = new Pen(C(50, 255, 255, 255), 0.8f)) for (int rr = 32; rr < vr - 4; rr += 6) g.DrawEllipse(sur, vx - rr, vy - rr, 2 * rr, 2 * rr);
            using (var b = new SolidBrush(C(230, 20, 40))) g.FillEllipse(b, vx - 26, vy - 26, 52, 52);
            g.FillEllipse(Brushes.White, vx - 3, vy - 3, 6, 6);
            // barra de arriba negra con línea roja y el logo en llamas (portada de MAN BITES DOG)
            g.FillRectangle(Brushes.Black, 0, 0, W, 52);
            using (var b = new SolidBrush(C(230, 20, 40))) g.FillRectangle(b, 0, 49, W, 3);
            if (logo != null) g.DrawImage(logo, 300, 2, 78, 46);
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            PintarQuieto(g, W, H);

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // palabras de canciones de femtanyl que saltan por la pantalla
            foreach (var pw in tkPal)
            {
                var st = g.Save(); g.TranslateTransform((float)pw.X, (float)pw.Y); g.RotateTransform(pw.Rot);
                int al = Math.Min(255, pw.T * 14);
                TextoColor(g, pw.Txt, "Arial Black", 20, 3, 0, C((int)(al * 0.6), 40, 230, 255), C(0, 0, 0, 0), 1);
                TextoColor(g, pw.Txt, "Arial Black", 20, 0, 0, C(al, 255, 255, 255), C(al, 230, 20, 40), 4);
                g.Restore(st);
            }
            // modo breakcore: franjas de glitch por todo el panel
            if (tkFx > 0)
            {
                var cs = new[] { C(150, 230, 20, 40), C(110, 255, 255, 255), C(110, 40, 230, 255), C(200, 0, 0, 0) };
                for (int i = 0; i < 7; i++) using (var b = new SolidBrush(cs[Rnd.Next(4)])) g.FillRectangle(b, Rnd.Next(-60, W), Rnd.Next(0, H), Rnd.Next(60, 400), Rnd.Next(2, 9));
                if (tkFx % 6 < 3) TextoColor(g, "BREAKCORE MODE", "Arial Black", 18, 470, 66, C(255, 255, 255), C(230, 20, 40), 4);
            }
            // la canción de la portada que se ve
            string tc = "♪ " + Canciones[tkCd - 1]; float tw = AnchoTexto(tc, "Arial Black", 11);
            g.FillRectangle(Brushes.Black, 572 - tw / 2 - 6, 250, tw + 12, 20);
            TextoColor(g, tc, "Arial Black", 11, 572 - tw / 2, 252, C(255, 255, 255), C(230, 20, 40), 1);
            // fichas y barra de HYPE
            TextoColor(g, "TOKENS: " + tkFichas, "Consolas", 15, 16, 284, C(255, 255, 255), C(230, 20, 40), 3);
            int bpm = 174 + (int)(tkHype * 0.66) + (tkFx > 0 ? 66 : 0);
            TextoColor(g, "BPM " + bpm, "Consolas", 15, 150, 284, C(255, 60, 70), C(0, 0, 0), 3);
            TextoColor(g, "HYPE", "Consolas", 12, 248, 286, C(255, 255, 255), C(0, 0, 0), 3);
            for (int i = 0; i < 5; i++)
            {
                bool lleno = tkHype >= (i + 1) * 20 - 10 || tkFx > 0;
                using (var b = new SolidBrush(lleno ? C(230, 20, 40) : C(50, 20, 24))) g.FillRectangle(b, 290 + i * 20, 287, 16, 14);
                using (var p = new Pen(C(255, 255, 255), 1)) g.DrawRectangle(p, 290 + i * 20, 287, 16, 14);
            }

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // pegatina blanca con contorno negro y sombra roja, como las portadas de femtanyl
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4, w = bu.Width + 12, h = bu.Height + 8;
            using (var b = new SolidBrush(C(230, 20, 40))) g.FillRectangle(b, x + 4, y + 4, w, h);
            g.FillRectangle(Brushes.White, x, y, w, h);
            using (var p = new Pen(Color.Black, 2)) g.DrawRectangle(p, x, y, w, h);
        }

        // pegatina blanca con contorno negro y sombra roja; al pasar el ratón se pone roja
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(0, 0, 0) : C(10, 6, 8));
            using (var br = new SolidBrush(C(230, 20, 40))) g.FillRectangle(br, 3 * Z, 3 * Z, W - 4 * Z, H - 4 * Z);
            using (var br = new SolidBrush(hover ? C(230, 20, 40) : C(255, 255, 255))) g.FillRectangle(br, Z, Z, W - 4 * Z, H - 4 * Z);
            using (var p = new Pen(Color.Black, 2 * Z)) g.DrawRectangle(p, Z, Z, W - 4 * Z, H - 4 * Z);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(b.Text, b.Font, hover ? Brushes.White : Brushes.Black, HuecoBoton(b), fmt);
            return true;
        }
    }
}
