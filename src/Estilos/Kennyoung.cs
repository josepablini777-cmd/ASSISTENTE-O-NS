// c00lgui (Estilo 'punk'): Kennyoung. Vive en los escenarios de sus videoclips y su ANIMO (energia, compania, agobio) decide en cual
// esta, con la cancion de ese video. Clic en "animado" = toca (el ampli sube y al 100 % la guitarra explota).
// (La intro "Transicion-Punk" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("punk")]
    public class Kennyoung : Estilo
    {
        class Esc { public string Img, Musica, Cancion, Nombre; }
        static readonly Dictionary<string, Esc> Escenas = new Dictionary<string, Esc>
        {
            { "animado",  new Esc { Img = @"skins\kennyoung\escenas\animado.jpg",  Musica = "readytosay", Cancion = "Ready To Say", Nombre = "con ganas de tocar" } },
            { "tranquilo",new Esc { Img = @"skins\kennyoung\escenas\tranquilo.jpg",Musica = "iusedto",    Cancion = "I Used To",    Nombre = "tranquilo" } },
            { "solo",     new Esc { Img = @"skins\kennyoung\escenas\solo.jpg",     Musica = "loner",      Cancion = "Loner",        Nombre = "solo" } },
            { "cansado",  new Esc { Img = @"skins\kennyoung\escenas\cansado.jpg",  Musica = "lethargy",   Cancion = "Lethargy",     Nombre = "sin energía" } },
            { "agobiado", new Esc { Img = @"skins\kennyoung\escenas\agobiado.jpg", Musica = "getaway",    Cancion = "Get Away",     Nombre = "agobiado" } },
        };
        const double EnergiaApp = 5.0, CompaniaApp = 3.0, AgobioApp = 18.0, CompaniaClic = 9.0;
        const int Descanso = 40000, CambioMin = 6000, Fundido = 900;

        // el estado sobrevive a los cambios de skin (en c00lgui vivia en $script:ky)
        static string escena = "tranquilo", antes; static int cambioT, ult = Environment.TickCount, rotas, fx, flash;
        static double energia = 70.0, compania = 60.0, agobio = 0.0, amp = 0.0;
        static readonly Dictionary<string, double> posiciones = new Dictionary<string, double>();
        static MusicaFondo mus, musVieja; static string musNom = ""; static double desde, fade = 1.0; static int desdeT;

        readonly Dictionary<string, Image> imgs = new Dictionary<string, Image>();
        Bitmap fondoBmp; int fondoW, fondoH; int acc;

        static double Vol => Math.Max(0.0, Math.Min(1.0, 0.45 * App.Aj.Volumen / 100.0));
        static string Cap(string s) => char.ToUpper(s[0]) + s.Substring(1);

        public override void Entrar() { }
        public override void Salir()
        {
            MusicaOff();
            foreach (var im in imgs.Values) if (im != null) im.Dispose();
            imgs.Clear();
            if (fondoBmp != null) { fondoBmp.Dispose(); fondoBmp = null; }
            Sacudidor.Parar();
        }

        // ================= música =================
        static void MusicaOff()
        {
            foreach (var m in new[] { mus, musVieja }) if (m != null) m.Off();
            mus = null; musVieja = null; musNom = "";
        }
        // cambia de canción con un fundido; cada canción sigue por donde se dejó
        static void PonerMusica(string nombre, double? desdeMs)
        {
            if (desdeMs == null && mus != null && musNom == nombre) return;
            if (mus != null)
            {
                posiciones[musNom] = mus.Posicion.TotalMilliseconds;
                if (musVieja != null) musVieja.Off();
                musVieja = mus; mus = null;
            }
            musNom = nombre;
            if (!App.Aj.Sonido || Musica.Sonando) return;
            double d = desdeMs ?? (posiciones.TryGetValue(nombre, out var pp) ? pp : 0);
            desde = 0;
            var m = new MusicaFondo(@"skins\kennyoung\musica\" + nombre + ".mp3", 0.45) { Factor = 0.0 };
            if (d > 0) { m.Inicio = TimeSpan.FromMilliseconds(d); desde = d; desdeT = Environment.TickCount; }
            m.On();
            if (m.Activa) { mus = m; fade = 0.0; } else mus = null;
        }

        // ================= ánimo =================
        static string EscenaDeseada()
        {
            if (agobio >= 70.0) return "agobiado";
            if (energia < 25.0) return "cansado";
            if (compania < 25.0) return "solo";
            if (energia >= 60.0 && compania >= 55.0) return "animado";
            return "tranquilo";
        }
        void Cambiar(string esc)
        {
            antes = escena; escena = esc; cambioT = Environment.TickCount;
            if (!P.Transicion) PonerMusica(Escenas[esc].Musica, null);
            if (!P.Ocupado && !P.Discutiendo) Decir(Azar(K.L("Entra" + Cap(esc))));
            Invalidar();
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            energia = Math.Max(0.0, energia - EnergiaApp); compania = Math.Min(100.0, compania + CompaniaApp);
            agobio = Math.Min(100.0, agobio + AgobioApp); ult = Environment.TickCount;
            Sonido("acorde");
            if (escena == "agobiado") { Decir(Azar(K.L("AppAgobiado"))); return; }
            if (escena == "cansado") { Decir(Azar(K.L("AppCansado"))); return; }
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Como cuando no tienes la guitarra y tocas con la de un amigo.");
        public override void NoEncontrada(BotonDef b) => Decir($"No encuentro {b.Nombre}. Como mis canciones sin terminar: igual algún día aparece.");

        public override void ClicActor(string id) => Clic();
        void Clic()
        {
            ult = Environment.TickCount; compania = Math.Min(100.0, compania + CompaniaClic);
            switch (escena)
            {
                case "animado":
                    amp = Math.Min(100.0, amp + 22);
                    Sonido("acorde");
                    var cols = new[] { C(255, 255, 255), C(255, 80, 160), C(110, 235, 140) };
                    for (int i = 0; i < 2; i++) P.NuevoFlotante(Azar(new[] { "♪", "♫", "★" }), 560 + Rnd.Next(0, 180), 80 + Rnd.Next(0, 90), cols[Rnd.Next(3)], 22, "Segoe UI Symbol");
                    if (amp >= 100.0)
                    {
                        amp = 0.0; rotas++; fx = 50; if (!App.Aj.Epilepsia) flash = 8;
                        energia = Math.Max(0.0, energia - 15);
                        Sonido("kaboom"); Sacudidor.Sacudir(14);
                        DecirFijo(Azar(K.L("Kaboom")));
                    }
                    else if (amp >= 70.0) Decir(Azar(K.L("AmpAlto")));
                    else Decir(Azar(K.Clic));
                    break;
                case "agobiado": agobio = Math.Max(0.0, agobio - 15); Decir(Azar(K.L("ClicAgobiado"))); break;
                case "cansado": energia = Math.Min(100.0, energia + 3); Decir(Azar(K.L("ClicCansado"))); break;
                case "solo": compania = Math.Min(100.0, compania + 6); P.NuevoFlotante("♥", 640, 120, C(255, 150, 190), 20, "Segoe UI Symbol"); Decir(Azar(K.L("ClicSolo"))); break;
                default: Decir(Azar(K.L("ClicTranquilo"))); break;
            }
            Invalidar();
        }
        public override void Idle(int r)
        {
            if (r < 60) Decir(Azar(K.L("Idle" + Cap(escena)))); else Decir(Azar(K.Idle));
        }

        // Kenny forma parte de la imagen: el clic en la escena cuenta como clic en él
        static bool EnEscena(PointF p) => p.X >= 404 && p.X <= 756 && p.Y >= 96 && p.Y <= 278;
        public override bool Pulsable(PointF p) => !P.Ocupado && EnEscena(p);
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (b == MouseButtons.Left && !P.Ocupado && EnEscena(p)) { Clic(); return true; }
            return false;
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            int ahora = Environment.TickCount;
            if (P.Actores.TryGetValue("Y", out var a) && a.Visible) a.Visible = false;   // Kenny ya sale en cada escena
            bool descansa = (ahora - ult) > Descanso;
            if (descansa) { energia = Math.Min(100.0, energia + 0.05); compania = Math.Max(0.0, compania - 0.02); }
            else { energia = Math.Max(0.0, energia - 0.01); compania = Math.Max(0.0, compania - 0.006); }
            agobio = Math.Max(0.0, agobio - 0.06);
            if (!P.Transicion)
            {
                var quiere = EscenaDeseada();
                if (quiere != escena && (ahora - cambioT) > CambioMin) Cambiar(quiere);
            }
            // la música: la de su escena (con fundido), sigue el volumen y se repite al acabar
            if (!App.Aj.Sonido) MusicaOff();
            else if (!P.Transicion && musNom != Escenas[escena].Musica) PonerMusica(Escenas[escena].Musica, null);
            if (mus != null)
            {
                if (fade < 1.0) fade = Math.Min(1.0, fade + 0.05);
                mus.Factor = fade;
                if (desde > 0)
                {
                    int pasado = ahora - desdeT;
                    if (pasado > 3000) desde = 0;
                    else if (mus.Duracion != null)
                    {
                        double quiero = desde + pasado;
                        if (Math.Abs(mus.Posicion.TotalMilliseconds - quiero) > 250.0) mus.Posicion = TimeSpan.FromMilliseconds(quiero);
                    }
                }
                mus.Tick();
            }
            if (musVieja != null)
            {
                musVieja.Factor -= 0.07;
                if (musVieja.Factor <= 0) { musVieja.Off(); musVieja = null; } else musVieja.Tick();
            }
            if (amp > 0) amp = Math.Max(0.0, amp - 0.4);
            if (fx > 0) { fx--; if (fx % 8 == 0) Sacudidor.Sacudir(3); }
            if (flash > 0) flash--;
            if (App.Aj.Epilepsia) flash = 0;
            Invalidar();
        }

        // ================= escena =================
        Image EscImg(string esc)
        {
            if (!imgs.TryGetValue(esc, out var im)) { im = Img(Escenas[esc].Img); imgs[esc] = im; }
            return im;
        }

        // una escena llenando el hueco, con un zoom lento (como una cámara que respira)
        void DibujarEscena(Graphics g, string esc, double alfa)
        {
            var img = EscImg(esc); if (img == null) return;
            double t = Environment.TickCount / 1000.0;
            double z = 1.03 + 0.025 * Math.Sin(t / 6.0);
            float x0 = 404, y0 = 56, an = 352, al = 222;
            float w2 = (float)(an * z), h2 = (float)(al * z), dx = (an - w2) / 2 + (float)(Math.Sin(t / 9.0) * 3), dy = (al - h2) / 2;
            if (alfa >= 0.999) g.DrawImage(img, x0 + dx, y0 + dy, w2, h2);
            else
            {
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = (float)alfa });
                    g.DrawImage(img, new Rectangle((int)(x0 + dx), (int)(y0 + dy), (int)w2, (int)h2), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                }
            }
        }

        // los detalles que se mueven en cada escena
        static void Ambiente(Graphics g, string esc)
        {
            double t = Environment.TickCount / 1000.0; var rn = new Random(17);
            switch (esc)
            {
                case "tranquilo":   // motas de polvo flotando en la luz de la ventana
                    for (int i = 0; i < 18; i++)
                    {
                        double px = 560 + rn.Next(0, 190) + Math.Sin(t / 2.0 + i) * 6; double py = 70 + (((rn.Next(0, 180) - t * (4 + i % 5)) % 180) + 180) % 180; double s = 1.5 + (i % 3);
                        using (var b = new SolidBrush(C((int)(90 + 60 * Math.Sin(t + i)), 255, 244, 220))) g.FillEllipse(b, (float)px, (float)py, (float)s, (float)s);
                    }
                    break;
                case "solo":   // la luz del portátil respira y cae un polvillo azul
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddEllipse(400, 150, 170, 130);
                        using (var pg = new PathGradientBrush(gp) { CenterColor = C((int)(40 + 20 * Math.Sin(t * 1.3)), 180, 210, 255), SurroundColors = new[] { C(0, 180, 210, 255) } }) g.FillPath(pg, gp);
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        double px = 410 + rn.Next(0, 340); double py = 60 + ((rn.Next(0, 210) + t * (3 + i % 4)) % 210);
                        using (var b = new SolidBrush(C(70, 170, 200, 255))) g.FillEllipse(b, (float)px, (float)py, 2, 2);
                    }
                    break;
                case "cansado":   // pétalos rosas que caen despacio
                    for (int i = 0; i < 10; i++)
                    {
                        double px = 420 + rn.Next(0, 320) + Math.Sin(t / 1.5 + i) * 10; double py = 56 + ((rn.Next(0, 222) + t * (6 + i % 4)) % 222);
                        using (var b = new SolidBrush(C(110, 245, 170, 180))) g.FillEllipse(b, (float)px, (float)py, 5, 3);
                    }
                    break;
                case "agobiado":   // humo que pasa por delante
                    for (int i = 0; i < 6; i++)
                    {
                        double px = 404 + (((rn.Next(0, 420) + t * (10 + i * 3)) % 460) - 60); double py = 120 + rn.Next(0, 140) + Math.Sin(t / 2 + i) * 8; double s = 60 + rn.Next(0, 50);
                        using (var b = new SolidBrush(C(28, 200, 200, 200))) g.FillEllipse(b, (float)px, (float)py, (float)s, (float)(s * 0.5));
                    }
                    break;
                case "animado":   // destellos del sol
                    for (int i = 0; i < 8; i++)
                    {
                        int al = (int)(60 + 80 * Math.Abs(Math.Sin(t * 1.2 + i))); int px = 410 + rn.Next(0, 160), py = 60 + rn.Next(0, 90);
                        using (var b = new SolidBrush(C(al, 255, 236, 190))) g.FillEllipse(b, px, py, 3, 3);
                    }
                    break;
            }
        }

        // lo que no cambia: atardecer, panel de pegatina, barra de cuadros, púa y pegatina PUNK RULZZZ
        void PintarFijo(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C(250, 190, 150));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.5f);
            Pegatina(g, 12, 66, 386, H - 76, C(215, 255, 246, 236));
            Cuadros(g, 0, 0, W, 50);
            using (var b = new SolidBrush(C(110, 235, 140))) g.FillRectangle(b, 0, 50, W, 4);
            using (var b = new SolidBrush(C(46, 34, 30))) g.FillRectangle(b, 0, 54, W, 2);
            using (var pua = new GraphicsPath())
            {
                pua.AddBezier(12, 16, 22, 10, 32, 10, 38, 16); pua.AddBezier(38, 16, 38, 26, 30, 34, 25, 40); pua.AddBezier(25, 40, 20, 34, 12, 26, 12, 16);
                using (var b = new SolidBrush(C(110, 235, 140))) g.FillPath(b, pua);
                using (var pen = new Pen(C(46, 34, 30), 2)) g.DrawPath(pen, pua);
            }
            var st = g.Save(); g.TranslateTransform(440, 26); g.RotateTransform(-5);
            using (var pg = RutaRedonda(-64, -13, 128, 26, 6))
            {
                using (var b = new SolidBrush(C(110, 235, 140))) g.FillPath(b, pg);
                using (var pen = new Pen(C(46, 34, 30), 2.5f)) g.DrawPath(pen, pg);
            }
            float tw = AnchoTexto("PUNK RULZZZ", "Arial Black", 13);
            TextoContorno(g, "PUNK RULZZZ", "Arial Black", 13, -tw / 2, -10, C(255, 255, 255), 3);
            g.Restore(st);
        }

        void AsegurarFondo(int W, int H)
        {
            int pw = (int)Math.Round(W * App.K), ph = (int)Math.Round(H * App.K);
            if (fondoBmp != null && fondoBmp.Width == pw && fondoBmp.Height == ph) return;
            if (fondoBmp != null) fondoBmp.Dispose();
            fondoBmp = new Bitmap(pw, ph);
            using (var gb = Graphics.FromImage(fondoBmp)) { gb.ScaleTransform(App.K, App.K); PintarFijo(gb, W, H); }
            fondoW = W; fondoH = H;
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            AsegurarFondo(W, H);
            var st0 = g.Save(); g.ResetTransform(); g.DrawImageUnscaled(fondoBmp, 0, 0); g.Restore(st0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            Escenario(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Escenario(Graphics g)
        {
            int ahora = Environment.TickCount;
            g.SetClip(new Rectangle(404, 56, 352, 222));
            double q = antes != null ? Math.Min(1.0, (ahora - cambioT) / (double)Fundido) : 1.0;
            if (q < 1.0 && antes != null) { DibujarEscena(g, antes, 1.0); DibujarEscena(g, escena, q); }
            else DibujarEscena(g, escena, 1.0);
            Ambiente(g, escena);
            // la guitarra explota: destello y humo
            if (flash > 0) using (var b = new SolidBrush(C(Math.Min(255, flash * 30), 255, 230, 160))) g.FillRectangle(b, 404, 56, 352, 222);
            if (fx > 0)
            {
                var rh = new Random(4);
                for (int i = 0; i < 8; i++)
                {
                    double qq = 50 - fx, hx = 470 + rh.Next(0, 160), hy = 260 - qq * (1.5 + rh.NextDouble()), hr = 14 + qq * 0.7;
                    if (hy > 56) using (var b = new SolidBrush(C((int)(Math.Min(1.0, fx / 20.0) * 120), 80, 70, 70))) g.FillEllipse(b, (float)(hx - hr / 2), (float)hy, (float)hr, (float)hr);
                }
            }
            g.ResetClip();
            // cómo está y qué suena (pegatina arriba a la izquierda de la escena)
            string txt = "Kenny está " + Escenas[escena].Nombre, son = "♪ " + Escenas[escena].Cancion;
            using (var f1 = FntP("Segoe UI", 7.5f, FontStyle.Bold)) using (var f2 = FntP("Segoe UI Symbol", 6.8f))
            {
                float tw = Math.Max(g.MeasureString(txt, f1).Width, g.MeasureString(son, f2).Width) + 14;
                using (var p = RutaRedonda(413, 65, tw, 30, 8)) using (var b = new SolidBrush(C(150, 46, 34, 30))) g.FillPath(b, p);
                using (var p = RutaRedonda(410, 62, tw, 30, 8))
                {
                    using (var b = new SolidBrush(C(235, 255, 248, 240))) g.FillPath(b, p);
                    using (var pen = new Pen(C(70, 50, 45), 1.4f)) g.DrawPath(pen, p);
                }
                using (var b = new SolidBrush(C(46, 34, 30))) g.DrawString(txt, f1, b, 416, 64);
                using (var b = new SolidBrush(C(120, 100, 94))) g.DrawString(son, f2, b, 416, 77);
            }
            // su ánimo, en pastillas marrones abajo
            var osc = C(235, 80, 60, 54);
            var barras = new[] { ("⚡", energia, C(255, 214, 90), 20), ("♥", compania, C(255, 140, 180), 116), ("☁", agobio, C(170, 180, 200), 212) };
            foreach (var b in barras)
            {
                YtPastilla(g, b.Item4, 280, 92, 24, osc, null, C(0, 0, 0), 9);
                using (var f = FntP("Segoe UI Symbol", 9, FontStyle.Bold)) using (var br = new SolidBrush(b.Item3)) g.DrawString(b.Item1, f, br, b.Item4 + 7, 283);
                using (var br = new SolidBrush(C(120, 100, 94))) g.FillRectangle(br, b.Item4 + 26, 289, 58, 6);
                using (var br = new SolidBrush(b.Item3)) g.FillRectangle(br, b.Item4 + 26, 289, (float)(58 * b.Item2 / 100.0), 6);
            }
            YtPastilla(g, 308, 280, 84, 24, osc, null, C(0, 0, 0), 9);
            if (escena == "animado")
            {
                using (var f = FntP("Segoe UI", 7.5f, FontStyle.Bold)) g.DrawString("AMP", f, Brushes.White, 314, 285);
                for (int i = 0; i < 6; i++)
                {
                    float bh = 5 + i * 1.8f, bx2 = 342 + i * 7.5f; bool on = amp >= (i + 1) * 16.6 - 6;
                    var colA = i >= 4 ? C(255, 60, 60) : i >= 3 ? C(255, 210, 60) : C(110, 235, 140);
                    using (var br = new SolidBrush(on ? colA : C(120, 100, 94))) g.FillRectangle(br, bx2, 298 - bh, 5, bh);
                }
            }
            else using (var f = FntP("Segoe UI Symbol", 7.5f, FontStyle.Bold)) g.DrawString("⚡ rotas: " + rotas, f, Brushes.White, 314, 285);
        }

        // bocadillo crema con borde marrón y sombra verde, como una pegatina
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X, y = bb.Y, w = bb.Width, h = bb.Height;
            using (var s = RutaRedonda(x + 3, y + 3, w, h, 12)) using (var b = new SolidBrush(C(110, 235, 140))) g.FillPath(b, s);
            using (var r = RutaRedonda(x, y, w, h, 12))
            {
                using (var b = new SolidBrush(C(255, 248, 240))) g.FillPath(b, r);
                using (var pen = new Pen(C(70, 50, 45), 2)) g.DrawPath(pen, r);
            }
        }

        // panel con el borde verde en zigzag de sus pegatinas
        static void Pegatina(Graphics g, float x, float y, float w, float h, Color relleno)
        {
            var pts = new List<PointF>(); int paso = 13, sal = 7;
            for (int i = 0; i <= (int)(w / paso); i++) pts.Add(new PointF(x + i * paso, y - (i % 2 == 0 ? sal : 2)));
            for (int i = 0; i <= (int)(h / paso); i++) pts.Add(new PointF(x + w + (i % 2 == 0 ? sal : 2), y + i * paso));
            for (int i = 0; i <= (int)(w / paso); i++) pts.Add(new PointF(x + w - i * paso, y + h + (i % 2 == 0 ? sal : 2)));
            for (int i = 0; i <= (int)(h / paso); i++) pts.Add(new PointF(x - (i % 2 == 0 ? sal : 2), y + h - i * paso));
            var som = pts.ConvertAll(p => new PointF(p.X + 3, p.Y + 3)).ToArray();
            using (var b = new SolidBrush(C(120, 110, 235, 140))) g.FillPolygon(b, som);
            using (var b = new SolidBrush(C(110, 235, 140))) g.FillPolygon(b, pts.ToArray());
            using (var r = RutaRedonda(x, y, w, h, 10))
            {
                using (var b = new SolidBrush(relleno)) g.FillPath(b, r);
                using (var pen = new Pen(C(70, 50, 45), 2)) g.DrawPath(pen, r);
            }
        }

        // los cuadros marrones de su camisa
        static void Cuadros(Graphics g, int x, int y, int w, int h)
        {
            using (var b = new SolidBrush(C(96, 74, 68))) g.FillRectangle(b, x, y, w, h);
            using (var cl = new SolidBrush(C(90, 190, 168, 160))) using (var os = new Pen(C(70, 40, 28, 24), 2))
            {
                for (int cy = y + 4; cy < y + h; cy += 14)
                    for (double cx = x + 4 + ((cy / 14.0) % 2) * 7; cx < x + w; cx += 14) g.FillRectangle(cl, (float)cx, cy, 7, 7);
                for (int cx = x; cx < x + w; cx += 28) g.DrawLine(os, cx, y, cx, y + h);
            }
        }

        // botón crema con borde marrón (como el bocadillo); al pasar el ratón, verde de pegatina
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(96, 74, 68) : C(255, 246, 236));
            if (fondoBmp != null)
            {
                // el trozo de fondo que queda detrás del botón (para que las esquinas redondas no se vean cuadradas)
                var pf = P.PointToClient(b.PointToScreen(Point.Empty));
                g.DrawImageUnscaled(fondoBmp, -pf.X, -pf.Y);
            }
            using (var r = RutaRedonda(1 * Z, 1 * Z, W - 3 * Z, H - 3 * Z, Math.Min((H - 3 * Z) / 2, 12 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(110, 235, 140) : C(255, 248, 240))) g.FillPath(br, r);
                using (var pen = new Pen(C(70, 50, 45), 2 * Z)) g.DrawPath(pen, r);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(70, 50, 45))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }

        // ===== Transicion-Punk: tablero de pegatinas al ritmo de Ready To Say =====
        class KyPeg { public string Esc; public int T; public float X, Y, Rot; }
        class KyPal { public string Txt; public int T; public int[] Col; public float Rot; }
        const int KFlexo = 700, KLuz = 860, KKenny = 7300, KNombre = 7640, KFin = 10400;
        static readonly KyPeg[] KPeg = {
            new KyPeg { Esc = "animado", T = 1960, X = 0.15f, Y = 0.24f, Rot = -9f }, new KyPeg { Esc = "tranquilo", T = 2820, X = 0.85f, Y = 0.25f, Rot = 7f },
            new KyPeg { Esc = "solo", T = 3340, X = 0.18f, Y = 0.73f, Rot = 5f }, new KyPeg { Esc = "cansado", T = 4540, X = 0.83f, Y = 0.74f, Rot = -6f },
            new KyPeg { Esc = "agobiado", T = 5580, X = 0.31f, Y = 0.47f, Rot = -13f } };
        static readonly KyPal[] KPal = {
            new KyPal { Txt = "MUSIC", T = 8340, Col = new[] { 255, 110, 170 }, Rot = -6f }, new KyPal { Txt = "ART", T = 8860, Col = new[] { 110, 235, 140 }, Rot = 4f },
            new KyPal { Txt = "VIDEO", T = 9020, Col = new[] { 255, 236, 200 }, Rot = -3f } };

        static void KyPegatinaBorde(Graphics g, float x, float y, float w, float h, Color relleno)
        {
            var pts = new List<PointF>(); int paso = 13, sal = 7;
            for (int i = 0; i <= (int)(w / paso); i++) pts.Add(new PointF(x + i * paso, y - (i % 2 == 0 ? sal : 2)));
            for (int i = 0; i <= (int)(h / paso); i++) pts.Add(new PointF(x + w + (i % 2 == 0 ? sal : 2), y + i * paso));
            for (int i = 0; i <= (int)(w / paso); i++) pts.Add(new PointF(x + w - i * paso, y + h + (i % 2 == 0 ? sal : 2)));
            for (int i = 0; i <= (int)(h / paso); i++) pts.Add(new PointF(x - (i % 2 == 0 ? sal : 2), y + h - i * paso));
            var sombra = pts.ConvertAll(q => new PointF(q.X + 3, q.Y + 3)).ToArray();
            using (var b = new SolidBrush(C(120, 110, 235, 140))) g.FillPolygon(b, sombra);
            using (var b = new SolidBrush(C(110, 235, 140))) g.FillPolygon(b, pts.ToArray());
            using (var r = RutaRedonda(x, y, w, h, 10))
            {
                using (var b = new SolidBrush(relleno)) g.FillPath(b, r);
                using (var pen = new Pen(C(70, 50, 45), 2)) g.DrawPath(pen, r);
            }
        }
        static void KyCuadros(Graphics g, int x, int y, int w, int h)
        {
            using (var b = new SolidBrush(C(96, 74, 68))) g.FillRectangle(b, x, y, w, h);
            using (var cl = new SolidBrush(C(90, 190, 168, 160))) using (var os = new Pen(C(70, 40, 28, 24), 2))
            {
                for (int cy = y + 4; cy < y + h; cy += 14) for (int cx = x + 4 + ((cy / 14) % 2) * 7; cx < x + w; cx += 14) g.FillRectangle(cl, cx, cy, 7, 7);
                for (int cx = x; cx < x + w; cx += 28) g.DrawLine(os, cx, y, cx, y + h);
            }
        }
        static Bitmap KySombra(Bitmap bmp, int dx, int dy, float alfa)
        {
            int m = 4 + Math.Max(Math.Abs(dx), Math.Abs(dy));
            var o = new Bitmap(bmp.Width + 2 * m, bmp.Height + 2 * m);
            using (var g = Graphics.FromImage(o))
            using (var ia = new ImageAttributes())
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                ia.SetColorMatrix(new ColorMatrix { Matrix00 = 0, Matrix11 = 0, Matrix22 = 0, Matrix33 = alfa });
                g.DrawImage(bmp, new Rectangle(m + dx, m + dy, bmp.Width, bmp.Height), 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, ia);
                g.DrawImage(bmp, m, m, bmp.Width, bmp.Height);
            }
            bmp.Dispose(); return o;
        }
        static Bitmap KyPegatinaEscena(Image img, int w, int h, string texto)
        {
            int m = 12; var bmp = new Bitmap(w + 2 * m, h + 2 * m + 6);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                KyPegatinaBorde(g, m, m, w, h, Color.White);
                using (var r = RutaRedonda(m + 4, m + 4, w - 8, h - 8, 7))
                {
                    if (img != null) { g.SetClip(r); g.DrawImage(img, m + 4, m + 4, w - 8, h - 8); g.ResetClip(); }
                    using (var pen = new Pen(C(70, 50, 45), 1.5f)) g.DrawPath(pen, r);
                }
                using (var f = FntP("Segoe Print", 7.5, FontStyle.Bold))
                {
                    float tw = g.MeasureString(texto, f).Width;
                    using (var et = RutaRedonda(m + 8, m + h - 16, tw + 8, 20, 6))
                    {
                        using (var b = new SolidBrush(C(255, 250, 240))) g.FillPath(b, et);
                        using (var pen = new Pen(C(70, 50, 45), 1.5f)) g.DrawPath(pen, et);
                    }
                    using (var b = new SolidBrush(C(70, 50, 45))) g.DrawString(texto, f, b, m + 12, m + h - 17);
                }
            }
            return KySombra(bmp, 4, 5, 0.35f);
        }
        static Bitmap KyRecorte(Image img, float hh)
        {
            int w = (int)(img.Width * hh / img.Height), h = (int)hh, m = 10;
            var bmp = new Bitmap(w + 2 * m, h + 2 * m);
            using (var g = Graphics.FromImage(bmp))
            using (var ia = new ImageAttributes())
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                ia.SetColorMatrix(new ColorMatrix { Matrix00 = 0, Matrix11 = 0, Matrix22 = 0, Matrix40 = 110 / 255f, Matrix41 = 235 / 255f, Matrix42 = 140 / 255f });
                for (int i = 0; i < 16; i++)
                {
                    double an = i * Math.PI / 8; int ox = (int)(Math.Cos(an) * 7), oy = (int)(Math.Sin(an) * 7);
                    g.DrawImage(img, new Rectangle(m + ox, m + oy, w, h), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                }
                g.DrawImage(img, m, m, w, h);
            }
            return KySombra(bmp, 5, 6, 0.35f);
        }
        static Bitmap KyNombre(string txt, float tam)
        {
            using (var path = new GraphicsPath())
            {
                path.AddString(txt, Familia("Arial Black"), 0, tam, new PointF(0, 0), StringFormat.GenericTypographic);
                var bb = path.GetBounds(); int m = 14;
                var bmp = new Bitmap((int)(bb.Width + 2 * m), (int)(bb.Height + 2 * m));
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.TranslateTransform(m - bb.X, m - bb.Y);
                    foreach (var pp in new[] { (16f, C(110, 235, 140)), (5f, C(70, 50, 45)) })
                        using (var pn = new Pen(pp.Item2, pp.Item1) { LineJoin = LineJoin.Round }) g.DrawPath(pn, path);
                    using (var b = new SolidBrush(C(255, 244, 246))) g.FillPath(b, path);
                }
                return KySombra(bmp, 4, 5, 0.35f);
            }
        }
        static Bitmap KyEtiqueta(string txt, int[] col)
        {
            int tw;
            using (var f = FntP("Arial Black", 11)) using (var tmp = new Bitmap(1, 1)) using (var gt = Graphics.FromImage(tmp)) tw = (int)gt.MeasureString(txt, f).Width;
            var bmp = new Bitmap(tw + 22, 34);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (var r = RutaRedonda(2, 2, tw + 16, 28, 6))
                {
                    using (var b = new SolidBrush(C(col[0], col[1], col[2]))) g.FillPath(b, r);
                    using (var pen = new Pen(C(70, 50, 45), 2)) g.DrawPath(pen, r);
                }
                using (var f = FntP("Arial Black", 11)) using (var b = new SolidBrush(C(46, 34, 30))) g.DrawString(txt, f, b, 9, 6);
            }
            return KySombra(bmp, 3, 4, 0.35f);
        }
        static void KyPegar(Graphics g, Bitmap bmp, float cx, float cy, float rot, double ms, double t0, float escala)
        {
            double d = ms - t0; if (d < -140 || bmp == null) return;
            double s, al;
            if (d < 0) { double q = -d / 140.0; s = 1 + 0.9 * q * q; al = 1 - 0.75 * q; rot = (float)(rot - 18 * q); }
            else { s = 1 + 0.06 * Math.Sin(d / 28.0) * Math.Exp(-d / 90.0); al = 1.0; }
            s *= escala;
            var st = g.Save(); g.TranslateTransform(cx, cy); g.RotateTransform(rot); g.ScaleTransform((float)s, (float)s);
            int w = bmp.Width, h = bmp.Height;
            if (al >= 0.999) g.DrawImage(bmp, -w / 2f, -h / 2f, w, h);
            else using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(new ColorMatrix { Matrix33 = (float)al });
                g.DrawImage(bmp, new Rectangle(-w / 2, -h / 2, w, h), 0, 0, w, h, GraphicsUnit.Pixel, ia);
            }
            g.Restore(st);
        }
        static void KyChispas(Graphics g, float cx, float cy, double d, int n, double rad)
        {
            if (d < 0 || d > 520) return;
            double q = d / 520.0, avance = 1 - Math.Pow(1 - q, 3); int al = (int)(230 * (1 - q));
            for (int i = 0; i < n; i++)
            {
                double an = i * 2 * Math.PI / n + 0.4, r = rad + 46 * avance;
                double x = cx + Math.Cos(an) * r * 1.5, y = cy + Math.Sin(an) * r;
                var col = (i % 3) == 0 ? C(al, 255, 110, 170) : (i % 3) == 1 ? C(al, 110, 235, 140) : C(al, 255, 244, 200);
                float sz = (float)(7 * (1 - q) + 2);
                using (var b = new SolidBrush(col)) g.FillEllipse(b, (float)(x - sz / 2), (float)(y - sz / 2), sz, sz);
            }
        }
        static void KyFlexo(Graphics g, int W, int H, double ms, int oscuro)
        {
            float cx = (float)(W * 0.5 + Math.Sin(ms / 900.0) * 18), cy = H * 0.12f, rx = W * 0.62f, ry = H * 0.95f;
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - rx, cy - ry, 2 * rx, 2 * ry);
                var modo = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
                using (var rg = new Region(new RectangleF(-20, -20, W + 40, H + 40)))
                {
                    rg.Exclude(gp);
                    using (var b = new SolidBrush(C(oscuro, 12, 8, 10))) g.FillRegion(b, rg);
                }
                using (var pg = new PathGradientBrush(gp))
                {
                    pg.CenterPoint = new PointF(cx, cy); pg.CenterColor = C(0, 255, 210, 150); pg.SurroundColors = new[] { C(oscuro, 12, 8, 10) };
                    pg.FocusScales = new PointF(0.35f, 0.35f);
                    g.FillPath(pg, gp);
                }
                g.SmoothingMode = modo;
            }
            using (var pen = new Pen(C(40, 30, 28), 2)) g.DrawLine(pen, cx, 0, cx, 14);
            var pts = new[] { new PointF(cx - 9, 13), new PointF(cx + 9, 13), new PointF(cx + 24, 31), new PointF(cx - 24, 31) };
            using (var b = new SolidBrush(C(110, 235, 140))) g.FillPolygon(b, pts);
            using (var pen = new Pen(C(46, 34, 30), 2)) g.DrawPolygon(pen, pts);
            using (var b = new SolidBrush(C(255, 246, 210))) g.FillEllipse(b, cx - 8, 26, 16, 10);
        }

        public override bool Intro(string msg)
        {
            int W0 = (int)(P.ClientSize.Width / App.K), H0 = (int)(P.ClientSize.Height / App.K);
            var pared = new Bitmap(W0 + 24, H0 + 24);
            using (var gp = Graphics.FromImage(pared)) KyCuadros(gp, 0, 0, W0 + 24, H0 + 24);
            int pw = (int)(W0 * 0.2), ph = (int)(pw * 444 / 712);
            var peg = new Bitmap[KPeg.Length];
            for (int i = 0; i < KPeg.Length; i++) peg[i] = KyPegatinaEscena(EscImg(KPeg[i].Esc), pw, ph, Escenas[KPeg[i].Esc].Nombre);
            Bitmap kenny = null;
            using (var ik = Img(@"skins\kennyoung\intro_kenny.png")) if (ik != null) kenny = KyRecorte(ik, H0 * 0.86f);
            var nombre = KyNombre("KENNYOUNG", 50 * W0 / 760f);
            var pal = new Bitmap[KPal.Length];
            for (int i = 0; i < KPal.Length; i++) pal[i] = KyEtiqueta(KPal[i].Txt, KPal[i].Col);
            P.IRecursos.Add(pared); if (kenny != null) P.IRecursos.Add(kenny); P.IRecursos.Add(nombre);
            foreach (var b in peg) P.IRecursos.Add(b); foreach (var b in pal) P.IRecursos.Add(b);
            // sonidos: el clic del flexo y un golpe por cada pegatina
            var ev = new List<(int T, string Id, string Son)> { (KFlexo, "flexo", "flexo") };
            for (int i = 0; i < KPeg.Length; i++) ev.Add((KPeg[i].T, "p" + i, "pegar"));
            ev.Add((KKenny, "kenny", "pegar")); ev.Add((KNombre, "nombre", "pegar"));
            for (int i = 0; i < KPal.Length; i++) ev.Add((KPal[i].T, "w" + i, "pegar"));
            int t0 = 0; var hechos = new HashSet<string>();
            // el reloj: la posición de la canción (si aún no suena, espera hasta 1,5 s)
            Func<double> reloj = () =>
            {
                if (t0 <= 0) return 0.0;
                double t = Environment.TickCount - t0;
                if (mus != null) { double pos = mus.Posicion.TotalMilliseconds; if (pos > 30) t = pos; else if (t < 1500) t = 0.0; }
                return t;
            };
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double ms = reloj();
                g.Clear(Color.Black);
                if (ms < KFlexo || (ms >= KFlexo + 60 && ms < KLuz)) return;
                double sh = 0;
                foreach (var e in ev)
                {
                    double d = ms - e.T;
                    if (e.Id != "flexo" && d >= 0 && d < 160) { double amp2 = e.Id == "kenny" ? 9 : 3.5; sh += amp2 * (1 - d / 160.0) * Math.Sin(d / 14.0); }
                }
                var st0 = g.Save(); g.TranslateTransform((float)sh, (float)(sh * 0.5));
                g.DrawImage(pared, -12, -12, W + 24, H + 24);
                for (int i = 0; i < KPeg.Length; i++)
                {
                    var pg = KPeg[i]; float cx = W * pg.X, cy = H * pg.Y;
                    KyPegar(g, peg[i], cx, cy, pg.Rot, ms, pg.T, 1f);
                    KyChispas(g, cx, cy, ms - pg.T, 8, peg[i].Height * 0.42);
                }
                if (kenny != null)
                {
                    double kd = ms - KKenny, pulso = 1.0;
                    if (kd > 300) pulso = 1 + 0.02 * Math.Exp(-((kd % 690) / 110.0));
                    KyPegar(g, kenny, W * 0.5f, H - kenny.Height / 2f + 14, 0f, ms, KKenny, (float)pulso);
                    KyChispas(g, W * 0.5f, H * 0.5f, kd, 14, H * 0.36);
                }
                KyPegar(g, nombre, W * 0.5f, H * 0.79f, -4f, ms, KNombre, 1f);
                for (int i = 0; i < KPal.Length; i++) KyPegar(g, pal[i], W * 0.5f + (i - 1) * 86, H * 0.93f, KPal[i].Rot, ms, KPal[i].T, 1f);
                g.Restore(st0);
                int osc = 225;
                if (ms >= KKenny) osc = (int)(225 - 95 * Math.Min(1.0, (ms - KKenny) / 400.0));
                KyFlexo(g, W, H, ms, osc);
                double fd = ms - KKenny;
                if (fd >= 0 && fd < 220 && !App.Aj.Epilepsia) using (var b = new SolidBrush(C((int)(150 * (1 - fd / 220.0)), 255, 255, 255))) g.FillRectangle(b, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; if (t0 == 0) t0 = 1; PonerMusica("readytosay", 0); }
                double ms = reloj();
                foreach (var e in ev)
                    if (ms >= e.T - 30 && hechos.Add(e.Id)) Sonido(e.Son);
                if (ms > KFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= (int)(ov.Height / 5);
            };
            P.IntroOverlay(400, pintar, alTick, msg);
            return true;
        }
    }
}
