// c00lgui (Estilo 'mago'): Artful (Die of Death), EL GRAN ESPECTÁCULO. Teatro con telones, un truco por app (muro y caja de música
// en botones), aplausómetro que lleva a SHOWTIME, truco de cartas al clic y plátanos. Música: tema y SHOWTIME.
// (La intro "Transicion-Artful" es a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("mago")]
    public class Artful : Estilo
    {
        const int TMuro = 9000, TCaja = 9000, TShow = 30000, TCarta = 2600; const double Aplauso = 22, Baja = 0.4;
        class Truco { public string Clave, Pose, Sonido, Nombre; public int Ms; }
        static readonly Truco[] Trucos = {
            new Truco { Clave = "Swing", Pose = "tajo", Ms = 1100, Sonido = "varita", Nombre = "SWING" },
            new Truco { Clave = "Implement", Pose = "muro", Ms = 2500, Sonido = "muro", Nombre = "IMPLEMENT" },
            new Truco { Clave = "Copywrite", Pose = "caja", Ms = 2600, Sonido = "cajita", Nombre = "COPYWRITE" },
            new Truco { Clave = "Titeres", Pose = "titeres", Ms = 5300, Sonido = "magia", Nombre = "MARIONETAS" },
            new Truco { Clave = "Reuso", Pose = "reuso", Ms = 2100, Sonido = "magia", Nombre = "REPURPOSE" } };
        static readonly (string, bool)[] Palos = { ("♠", false), ("♥", true), ("♦", true), ("♣", false) };
        static readonly string[] Valores = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        class Conf { public double X, Y, V, F; public int C; }

        int trucos, turno, show; double aplauso;
        readonly Dictionary<string, int> muros = new Dictionary<string, int>(), cajas = new Dictionary<string, int>();
        bool hayCarta; int cartaT0; string cartaPalo, cartaValor; bool cartaRojo;
        int platanos;
        string bannerTxt; int bannerT0;
        readonly List<Conf> confeti = new List<Conf>();
        string hudClave = "";
        System.Windows.Media.MediaPlayer musica; string pista = "";

        double Volumen => Math.Max(0.0, Math.Min(1.0, 0.5 * App.Aj.Volumen / 100.0));
        void MusicaOn()
        {
            if (!App.Aj.Sonido || Musica.Sonando) return;
            string p = show > 0 ? "skins\\artful\\showtime.mp3" : "skins\\artful\\tema.mp3";
            if (musica != null && pista == p) return;
            MusicaOff();
            try { var mp = new System.Windows.Media.MediaPlayer(); mp.Open(new Uri(App.Ruta(p))); mp.Volume = Volumen; mp.Play(); musica = mp; pista = p; } catch { musica = null; }
        }
        void MusicaOff() { if (musica != null) { try { musica.Stop(); musica.Close(); } catch { } musica = null; } pista = ""; }

        void Base()
        {
            if (!P.Actores.TryGetValue("A", out var a)) return;
            string nueva = show > 0 ? "show" : "main";
            a.Base = nueva; if (a.Pose != nueva && a.Hasta == 0) P.ActorPose("A", nueva, 0);
        }

        public override void Entrar() { Base(); MusicaOn(); }
        public override void Salir() { MusicaOff(); }

        void InvalidarTodo() { P.InvalidarEscena(); P.Invalidate(new Rectangle(0, (int)(264 * App.K), (int)(410 * App.K), (int)(56 * App.K))); }
        IEnumerable<Button> Botones() => P.Grid == null ? Enumerable.Empty<Button>() : P.Grid.Controls.OfType<Button>().Where(c => c.Tag is BotonDef bd && bd.Nombre != null);

        void Aplaudir(double n)
        {
            if (show > 0) return;
            aplauso = Math.Min(100.0, aplauso + n);
            if (aplauso >= 100)
            {
                aplauso = 100.0; show = Environment.TickCount + TShow;
                Sonido("aplausos"); Base(); MusicaOn();
                bannerTxt = "SHOWTIME!"; bannerT0 = Environment.TickCount;
                DecirFijo(Azar(K.L("Showtime")), "x");
            }
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            int ahora = Environment.TickCount;
            var t = Trucos[turno % Trucos.Length]; turno++; trucos++;
            P.ActorPose("A", t.Pose, t.Ms); Sonido(t.Sonido);
            bannerTxt = t.Nombre; bannerT0 = ahora;
            var bs = Botones().ToList();
            if (t.Clave == "Implement" && bs.Count > 0) { var bt = bs[Rnd.Next(bs.Count)]; muros[((BotonDef)bt.Tag).Nombre] = ahora; bt.Invalidate(); }
            if (t.Clave == "Copywrite" && bs.Count > 0) { var bt = bs[Rnd.Next(bs.Count)]; cajas[((BotonDef)bt.Tag).Nombre] = ahora; bt.Invalidate(); }
            if (Rnd.Next(100) < 65) Decir(Azar(K.L(t.Clave))); else Decir(linea);
            Aplaudir(Aplauso);
            InvalidarTodo();
        }
        public override void AbreWeb(BotonDef b) => Decir($"¿{b.Nombre} no está? ¡Lo haré aparecer! ...En la web. Voilà.");
        public override void NoEncontrada(BotonDef b) => Decir($"{b.Nombre} ha desaparecido. Y esta vez no he sido yo. Creo.");

        public override void ClicActor(string id)
        {
            int ahora = Environment.TickCount;
            if (id != "A" || hayCarta) return;
            if (Rnd.Next(100) < 22)
            {
                platanos = ahora; P.ActorPose("A", "aturdido", 3000); Sonido("resbalon");
                DecirFijo(Azar(K.L("Platano")), "x"); InvalidarTodo(); return;
            }
            var p = Palos[Rnd.Next(4)];
            hayCarta = true; cartaT0 = ahora; cartaPalo = p.Item1; cartaRojo = p.Item2; cartaValor = Valores[Rnd.Next(Valores.Length)];
            Sonido("carta"); Decir(Azar(K.L("Carta")));
            Aplaudir(8);
            InvalidarTodo();
        }

        public override void Idle(int r)
        {
            if (hayCarta || platanos > 0) { }
            else if (show > 0) Decir(Azar(K.L("Aplauso")));
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount;
            if (!App.Aj.Sonido) MusicaOff();
            else if (musica == null) MusicaOn();
            else
            {
                try
                {
                    var mp = musica; if (Math.Abs(mp.Volume - Volumen) > 0.01) mp.Volume = Volumen;
                    if (mp.NaturalDuration.HasTimeSpan && mp.Position >= mp.NaturalDuration.TimeSpan - TimeSpan.FromMilliseconds(120)) { mp.Position = TimeSpan.Zero; mp.Play(); }
                }
                catch { }
            }
            bool anim = false;
            if (show > 0)
            {
                anim = true;
                if (ahora >= show) { show = 0; aplauso = 0.0; Base(); MusicaOn(); DecirFijo(Azar(K.L("FinShow")), "x"); }
                else if (confeti.Count < 70 && !App.Aj.Epilepsia) confeti.Add(new Conf { X = 404 + Rnd.Next(0, 352), Y = 50.0, V = 40 + Rnd.Next(0, 60), C = Rnd.Next(5), F = Rnd.NextDouble() * 6 });
            }
            else if (aplauso > 0) aplauso = Math.Max(0.0, aplauso - Baja * 0.05);
            for (int i = confeti.Count - 1; i >= 0; i--) { var c = confeti[i]; c.Y += c.V * 0.05; c.F += 0.2; if (c.Y > 280) confeti.RemoveAt(i); }
            if (confeti.Count > 0) anim = true;
            if (hayCarta) { if (ahora - cartaT0 > TCarta) hayCarta = false; anim = true; }
            if (platanos > 0) { if (ahora - platanos > 2600) platanos = 0; anim = true; }
            if (bannerTxt != null) { if (ahora - bannerT0 > 1800) bannerTxt = null; anim = true; }
            // muros y cajas de música en los botones: caducan
            bool cambio = false;
            foreach (var n in muros.Keys.ToList()) if (ahora - muros[n] > TMuro) { muros.Remove(n); cambio = true; }
            foreach (var n in cajas.Keys.ToList()) if (ahora - cajas[n] > TCaja) { cajas.Remove(n); cambio = true; }
            if (cambio || cajas.Count > 0 || (muros.Count > 0 && ahora % 500 < 60))
                foreach (var b in Botones()) { string n = ((BotonDef)b.Tag).Nombre; if (cambio || cajas.ContainsKey(n) || muros.ContainsKey(n)) b.Invalidate(); }
            if (anim) InvalidarTodo();
            string clave = trucos + "|" + (int)aplauso + "|" + (show > 0);
            if (clave != hudClave) { hudClave = clave; InvalidarTodo(); }
        }

        // ---- botones ----
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(30, 30, 34) : C(16, 16, 20));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 4 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(245, 245, 245) : C(26, 26, 30))) g.FillPath(br, rr);
                if (!hover && !enBarra) using (var br = new SolidBrush(C(235, 235, 235))) g.FillRectangle(br, 8 * Z, 4 * Z, 4 * Z, H - 8 * Z);
                using (var pen = new Pen(C(220, 176, 70), 1.6f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(20, 20, 20) : C(245, 245, 245))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            if (b.Tag is BotonDef bd) EfectosBoton(g, bd, W, H);
            return true;
        }

        // el muro (Implement) y la caja de música (Copywrite) dentro de los botones
        void EfectosBoton(Graphics g, BotonDef bd, int bw, int bh)
        {
            string nom = bd.Nombre ?? ""; float Z = App.K; int ahora = Environment.TickCount;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (muros.TryGetValue(nom, out int tm))
            {
                double q = (ahora - tm) / (double)TMuro, sube = Math.Min(1.0, (ahora - tm) / 700.0);
                float mh = (float)(bh * sube), my = bh - mh;
                using (var br = new SolidBrush(C(235, 236, 236, 240))) g.FillRectangle(br, 0, my, bw, mh);
                using (var pl = new Pen(C(120, 150, 150, 160), 1 * Z)) for (float yy = bh - 6 * Z; yy > my; yy -= 7 * Z) g.DrawLine(pl, 0, yy, bw, yy);
                using (var br = new SolidBrush(C(60, 60, 60))) g.FillRectangle(br, 4 * Z, 3 * Z, bw - 8 * Z, 4 * Z);
                using (var br = new SolidBrush(C(90, 210, 90))) g.FillRectangle(br, 4 * Z, 3 * Z, (float)((bw - 8 * Z) * (1 - q)), 4 * Z);
                if (sube >= 1) using (var f = FntP("Arial Black", 7)) using (var br = new SolidBrush(C(70, 70, 80))) g.DrawString("MURO", f, br, bw / 2f - 16 * Z, bh / 2f - 6 * Z);
            }
            if (cajas.TryGetValue(nom, out int tc))
            {
                double q = (ahora - tc) / 1000.0;
                using (var pen = new Pen(C((int)(150 + 100 * Math.Sin(q * 6)), 120, 190, 255), 2.5f * Z)) g.DrawRectangle(pen, 1.5f * Z, 1.5f * Z, bw - 4 * Z, bh - 4 * Z);
                float cx = bw - 14 * Z, cy = bh / 2f;
                using (var br = new SolidBrush(C(240, 240, 240))) g.FillRectangle(br, cx - 6 * Z, cy - 5 * Z, 12 * Z, 10 * Z);
                using (var pen = new Pen(C(30, 30, 30), Z)) g.DrawRectangle(pen, cx - 6 * Z, cy - 5 * Z, 12 * Z, 10 * Z);
                for (int i = 0; i < 2; i++)
                {
                    double u = (q * 0.7 + i * 0.5) % 1.0;
                    TextoContorno(g, "♪", "Segoe UI Symbol", 10 * Z, cx - 18 * Z - 10 * Z * i, (float)(cy - 6 * Z - 14 * Z * u), C(120, 190, 255), 2, (int)(255 * (1 - u)));
                }
            }
        }

        // ---- escena ----
        public override void PintarEscena(Graphics g, int W, int H)
        {
            var k = K;
            // el teatro: su render oficial, muy oscurecido detrás de los botones
            g.Clear(C(30, 10, 14));
            ImagenCubrir(g, k.S("FondoImg"), 0, 0, W, H, 0.5f, 0.35f);
            using (var b = new SolidBrush(C(150, 10, 4, 6))) g.FillRectangle(b, 0, 0, W, H);
            Degradado(g, 0, 0, 420, H, C(220, 14, 6, 8), C(180, 14, 6, 8), 0);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(200, 16, 16, 20))) g.FillPath(b, pan);
                using (var pen = new Pen(C(220, 176, 70), 2)) g.DrawPath(pen, pan);
            }
            // suelo del escenario debajo de la escena
            Degradado(g, 404, 270, W - 404, H - 270, C(80, 46, 24), C(40, 22, 12), 90);
            // barra de arriba: negro y blanco como su traje, con un ribete dorado
            Degradado(g, 0, 0, W, 52, C(30, 30, 34), C(8, 8, 10), 90);
            using (var b = new SolidBrush(C(245, 245, 245))) g.FillRectangle(b, 0, 46, W, 4);
            using (var b = new SolidBrush(C(220, 176, 70))) g.FillRectangle(b, 0, 50, W, 2);
            using (var b = new SolidBrush(C(0, 0, 0))) g.FillRectangle(b, 0, 52, W, 3);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            Escenario(g, W, H);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // bocadillo blanco con borde negro
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            using (var r = RutaRedonda(bb.X, bb.Y, bb.Width, bb.Height, 9))
            {
                using (var b = new SolidBrush(C(248, 255, 255, 255))) g.FillPath(b, r);
                using (var pen = new Pen(C(20, 20, 20), 2)) g.DrawPath(pen, r);
            }
        }

        void Escenario(Graphics g, int W, int H)
        {
            int ahora = Environment.TickCount; g.SmoothingMode = SmoothingMode.AntiAlias;
            // SHOWTIME: focos que barren y confeti
            if (show > 0)
            {
                for (int s = 0; s < 2; s++)
                {
                    double an = Math.Sin(ahora / 700.0 + s * 3) * 0.5; float x0 = 470 + s * 220, x1 = (float)(x0 + Math.Sin(an) * 260);
                    using (var b = new SolidBrush(C(55, 255, 245, 200))) g.FillPolygon(b, new[] { new PointF(x0 - 6, 56), new PointF(x0 + 6, 56), new PointF(x1 + 50, 276), new PointF(x1 - 50, 276) });
                }
                var cols = new[] { C(255, 80, 80), C(255, 220, 80), C(90, 200, 255), C(120, 255, 140), C(230, 120, 255) };
                foreach (var c in confeti) using (var b = new SolidBrush(cols[c.C])) g.FillRectangle(b, (float)(c.X + Math.Sin(c.F) * 6), (float)c.Y, (float)(3 + 2 * Math.Abs(Math.Cos(c.F))), 5);
            }
            // telones rojos a los lados y bambalina arriba, con flecos dorados
            for (int lado = 0; lado < 2; lado++)
            {
                int x0 = lado == 0 ? 400 : W - 46;
                using (var br = new LinearGradientBrush(new Rectangle(x0, 0, 46, 10), C(120, 10, 16), C(200, 30, 36), lado == 0 ? 0f : 180f)) g.FillRectangle(br, x0, 54, 46, 224);
                using (var pl = new Pen(C(90, 60, 0, 4), 3)) for (int i = 0; i < 4; i++) g.DrawLine(pl, x0 + 6 + i * 11, 54, x0 + 4 + i * 11, 278);
            }
            using (var br = new LinearGradientBrush(new Rectangle(400, 54, 10, 24), C(200, 30, 36), C(110, 8, 14), 90f)) g.FillRectangle(br, 400, 54, W - 400, 22);
            using (var br = new SolidBrush(C(150, 14, 20))) for (int x = 404; x < W; x += 22) g.FillPie(br, x, 64, 22, 22, 0, 180);
            using (var br = new SolidBrush(C(220, 176, 70))) g.FillRectangle(br, 400, 74, W - 400, 3);
            // el nombre del truco
            if (bannerTxt != null)
            {
                double q = (ahora - bannerT0) / 1800.0; int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, Math.Min(q * 8, (1 - q) * 4))));
                float sc = (float)(1.0 + 0.4 * Math.Max(0.0, 1 - q * 6));
                var gs = g.Save(); g.TranslateTransform(580, 100); g.ScaleTransform(sc, sc);
                TextoContorno(g, bannerTxt, "Georgia", 24, -90, -16, C(255, 226, 120), 6, al);
                g.Restore(gs);
            }
            // el truco de las cartas
            if (hayCarta)
            {
                double q = (ahora - cartaT0) / (double)TCarta;
                float ancho = (float)(70 * Math.Abs(Math.Cos(Math.Min(1.0, q * 2.2) * Math.PI))), cx = 470, cy = 170, ch = 100;
                bool cara = q > 0.23;
                using (var rr = RutaRedonda(cx - ancho / 2, cy - ch / 2, Math.Max(1, ancho), ch, 7))
                {
                    using (var br = new SolidBrush(cara ? C(252, 250, 244) : C(150, 20, 30))) g.FillPath(br, rr);
                    using (var pen = new Pen(C(30, 30, 30), 2)) g.DrawPath(pen, rr);
                }
                if (cara && ancho > 30)
                {
                    var col = cartaRojo ? C(210, 30, 30) : C(20, 20, 20);
                    using (var f = FntP("Georgia", 12, FontStyle.Bold)) using (var br = new SolidBrush(col)) g.DrawString(cartaValor, f, br, cx - ancho / 2 + 4, cy - ch / 2 + 3);
                    TextoContorno(g, cartaPalo, "Segoe UI Symbol", 40, cx - 18, cy - 30, col, 1);
                }
                else if (!cara && ancho > 20) TextoContorno(g, "?", "Georgia", 30, cx - 9, cy - 22, C(255, 220, 120), 3);
                if (q > 0.35) TextoContorno(g, "Est-ce ta carte?", "Georgia", 13, cx - 56, cy + 54, C(255, 255, 255), 4);
            }
            // plátanos que caen
            if (platanos > 0)
            {
                double q = (ahora - platanos) / 2600.0;
                for (int i = 0; i < 9; i++)
                {
                    float x = 420 + ((i * 41) % 330), y = (float)(60 + ((q * 1.4 + i * 0.13) % 1.0) * 210);
                    var gs = g.Save(); g.TranslateTransform(x, y); g.RotateTransform((float)(q * 400 + i * 50));
                    using (var br = new SolidBrush(C(250, 214, 40))) g.FillPie(br, -12, -6, 24, 16, 200, 140);
                    using (var br = new SolidBrush(C(90, 60, 20))) g.FillRectangle(br, 9, -2, 4, 3);
                    g.Restore(gs);
                }
            }
            // abajo: trucos y aplausómetro
            if (g.IsVisible(new RectangleF(8, 264, 402, 54)))
            {
                TextoContorno(g, "LE GRAND SPECTACLE D'ARTFUL", "Georgia", 12, 14, 266, C(255, 226, 140), 3);
                using (var f = FntP("Georgia", 8, FontStyle.Bold))
                {
                    using (var br = new SolidBrush(C(240, 230, 210))) g.DrawString("TRUCOS: " + trucos, f, br, 14, 288);
                    using (var br = new SolidBrush(show > 0 ? C(255, 214, 80) : C(240, 230, 210))) g.DrawString(show > 0 ? "SHOWTIME!" : "APLAUSOS", f, br, 110, 288);
                }
                using (var br = new SolidBrush(C(40, 10, 12))) g.FillRectangle(br, 186, 290, 200, 11);
                double q = show > 0 ? Math.Max(0.0, (show - ahora) / (double)TShow) : aplauso / 100.0;
                if (q > 0) using (var br = new LinearGradientBrush(new Rectangle(186, 290, 200, 11), C(200, 40, 40), C(255, 214, 80), 0f)) g.FillRectangle(br, 187, 291, (float)(198 * q), 9);
                using (var pen = new Pen(C(220, 176, 70), 1.2f)) g.DrawRectangle(pen, 186, 290, 200, 11);
                using (var f = FntP("Georgia", 7, FontStyle.Italic)) using (var br = new SolidBrush(C(200, 180, 150))) g.DrawString("Clic en Artful: truco de cartas", f, br, 14, 303);
            }
        }
    }
}
