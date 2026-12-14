// c00lgui (Estilo 'baka'): Triple Baka (LamazeP ft. Miku, Teto y Neru). El BAKA-ÓMETRO: la canción suena de fondo y la escena enseña
// trozos del videoclip (skins\triplebaka\<escena>\NNN.jpg, 10 fps). Cada app: una de las tres te llama BAKA; a las tres, TRIPLE BAKA.
// (La intro "Transicion-Baka" es a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("baka")]
    public class Baka : Estilo
    {
        static readonly Dictionary<string, int> Escenas = new Dictionary<string, int> { { "trio", 160 }, { "cuadros", 66 }, { "verde", 59 }, { "miku", 36 }, { "teto", 21 }, { "neru", 20 }, { "susto", 13 }, { "sonrojo", 20 }, { "palmadita", 16 }, { "senala", 28 } };
        static readonly string[] Reposo = { "trio", "cuadros", "verde" };
        static readonly string[] Reacciones = { "palmadita", "sonrojo", "susto" };
        class Chica { public string Id, Escena, Lista, Cara; public Color Col; }
        static readonly Chica[] Chicas = {
            new Chica { Id = "Neru", Escena = "neru", Lista = "BakaNeru", Col = Color.FromArgb(240, 200, 40), Cara = "skins\\triplebaka\\cara_neru.png" },
            new Chica { Id = "Miku", Escena = "miku", Lista = "BakaMiku", Col = Color.FromArgb(50, 200, 200), Cara = "skins\\triplebaka\\cara_miku.png" },
            new Chica { Id = "Teto", Escena = "teto", Lista = "BakaTeto", Col = Color.FromArgb(230, 70, 110), Cara = "skins\\triplebaka\\cara_teto.png" } };

        string escena = "trio"; int t0 = Environment.TickCount, fin = Environment.TickCount + 16000;
        readonly HashSet<string> ronda = new HashSet<string>();
        readonly Dictionary<string, int> bakas = new Dictionary<string, int> { { "Miku", 0 }, { "Teto", 0 }, { "Neru", 0 } };
        int triples, triple, reposo, reaccion, baileEn;
        string popTxt; Color popCol; int popT0, popX;
        readonly MusicaFondo musica = new MusicaFondo("skins\\triplebaka\\cancion.mp3", 0.5); Image img; string clave = "";
        readonly Dictionary<string, Image> caras = new Dictionary<string, Image>();

        void MusicaOn(int desde = -1)
        {
            if (!App.Aj.Sonido || Musica.Sonando) return;
            musica.On();
            if (desde >= 0 && musica.Activa) { musica.Posicion = TimeSpan.FromMilliseconds(desde); if (musica.Reproductor != null) { try { musica.Reproductor.Play(); } catch { } } }
        }
        void MusicaOff() { musica.Off(); }
        double Ms() { if (musica.Activa) return musica.Posicion.TotalMilliseconds; return Environment.TickCount; }

        // ---- Transicion-Baka (~14,6 s, con la cancion desde el principio) ----
        const int BiFranjas = 1300, BiFicha = 2000, BiFichaCada = 1500, BiSellos = 7200, BiSelloCada = 650, BiFinal = 10200, BiTitulo = 10700, BiFin = 14600;
        static readonly (string Nombre, string Sub, string Cara, Color Col)[] BiFichas = {
            ("AKITA NERU", "la del móvil · no te mira", "skins\\triplebaka\\cara_neru.png", Color.FromArgb(240, 200, 40)),
            ("HATSUNE MIKU", "la que manda · la del 01", "skins\\triplebaka\\cara_miku.png", Color.FromArgb(50, 200, 200)),
            ("KASANE TETO", "quimera de 31 años", "skins\\triplebaka\\cara_teto.png", Color.FromArgb(230, 70, 110)) };
        int biT0;   // 0 = la intro aun no ha arrancado (la musica de fondo no debe empezar antes)

        public override bool Intro(string msg)
        {
            biT0 = 0; var hechos = new HashSet<string>();
            var biCaras = new Image[3]; for (int i = 0; i < 3; i++) biCaras[i] = Img(BiFichas[i].Cara);
            P.IRecursos.Add(new Intros.Lib(() => { foreach (var c in biCaras) c?.Dispose(); biT0 = 0; }));
            var cols = new[] { BiFichas[0].Col, BiFichas[1].Col, BiFichas[2].Col };
            biT0 = -1;
            P.IntroOverlay(420, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double ms = biT0 > 0 ? Environment.TickCount - biT0 : 0;
                if (musica.Activa) { try { double pm = musica.Posicion.TotalMilliseconds; if (pm > 0) ms = pm; } catch { } }
                g.Clear(C(255, 230, 240));
                double d = (ms / 40.0) % 64;
                using (var cu = new SolidBrush(C(255, 214, 228)))
                    for (int x = -64; x < W + 64; x += 32) for (int y = -64; y < H + 64; y += 32) if ((((x + 64) + (y + 64)) / 32) % 2 == 0) g.FillRectangle(cu, (float)(x + d), (float)(y + d / 2), 32, 32);
                for (int i = 0; i < 3; i++)
                {
                    double q = Math.Max(0.0, Math.Min(1.0, (ms - i * 180) / 700.0));
                    double ancho = ms < BiFranjas ? 90 : Math.Max(8.0, 90 - (ms - BiFranjas) / 4.0);
                    double x0 = W + 300 - q * (W + 900);
                    if (ms < BiFranjas + 600)
                        using (var b = new SolidBrush(cols[i]))
                            g.FillPolygon(b, new[] { new PointF((float)(x0 + i * 100), 0), new PointF((float)(x0 + i * 100 + ancho), 0), new PointF((float)(x0 + i * 100 + ancho - 160), H), new PointF((float)(x0 + i * 100 - 160), H) });
                }
                if (ms >= BiFranjas)
                {
                    double q = Math.Min(1.0, (ms - BiFranjas) / 400.0);
                    for (int i = 0; i < 3; i++) using (var b = new SolidBrush(cols[i])) { g.FillRectangle(b, i * W / 3f, 0, W / 3f + 1, (float)(10 * q)); g.FillRectangle(b, i * W / 3f, (float)(H - 10 * q), W / 3f + 1, (float)(10 * q)); }
                }
                if (ms >= BiFranjas - 200)
                {
                    double q = Math.Min(1.0, (ms - BiFranjas + 200) / 450.0), sc = 0.6 + 0.4 * (1 - Math.Pow(1 - q, 3));
                    double vw = 352 * sc, vh = 220 * sc, vx = 30 + (352 - vw) / 2, vy = (H - 220) / 2.0 + (220 - vh) / 2;
                    var img = ms >= BiFinal ? Foto("senala", Math.Min(27, (int)Math.Floor((ms - BiFinal) / 100.0))) : Foto("trio", Math.Max(0, Math.Min(159, (int)Math.Floor((ms - 1000) / 100.0))));
                    using (var b = new SolidBrush(C(60, 0, 0, 0))) g.FillRectangle(b, (float)(vx + 6), (float)(vy + 7), (float)vw, (float)vh);
                    if (img != null) g.DrawImage(img, (float)vx, (float)vy, (float)vw, (float)vh);
                    using (var pen = new Pen(Color.White, 5)) g.DrawRectangle(pen, (float)vx, (float)vy, (float)vw, (float)vh);
                    if (ms < BiFinal + 150 && ms >= BiFinal - 100) g.FillRectangle(Brushes.White, (float)vx, (float)vy, (float)vw, (float)vh);
                }
                float fx = 410, fw = W - fx - 26, fh = 66, fy0 = (H - (3 * fh + 2 * 12)) / 2;
                if (ms < BiFinal + 400)
                {
                    double sale = ms >= BiFinal ? (ms - BiFinal) / 400.0 : 0.0;
                    for (int i = 0; i < 3; i++)
                    {
                        double t0 = BiFicha + i * BiFichaCada; if (ms < t0) continue;
                        double q = Math.Min(1.0, (ms - t0) / 420.0), rebote = Math.Sin(q * Math.PI) * 0.12;
                        float x = (float)(fx + (1 - q) * (W - fx + 40) - rebote * 60 + sale * (W - fx + 40)), y = fy0 + i * (fh + 12);
                        var f = BiFichas[i];
                        using (var r = RutaRedonda(x, y, fw, fh, 16))
                        {
                            using (var b = new SolidBrush(C(245, 255, 255, 255))) g.FillPath(b, r);
                            using (var pen = new Pen(f.Col, 4)) g.DrawPath(pen, r);
                        }
                        var cara = biCaras[i];
                        if (cara != null)
                        {
                            var gs = g.Save();
                            using (var cp = new GraphicsPath()) { cp.AddEllipse(x + 9, y + 7, 52, 52); g.SetClip(cp); g.DrawImage(cara, x + 9, y + 7, 52, 52); }
                            g.Restore(gs);
                            using (var pen = new Pen(f.Col, 3)) g.DrawEllipse(pen, x + 9, y + 7, 52, 52);
                        }
                        TextoContorno(g, f.Nombre, "Arial Black", 15, x + 72, y + 12, f.Col, 5);
                        using (var fs = FntP("Arial", 9.5f, FontStyle.Bold)) using (var b = new SolidBrush(C(90, 70, 90))) g.DrawString(f.Sub, fs, b, x + 74, y + 40);
                        double ts = BiSellos + i * BiSelloCada;
                        if (ms >= ts)
                        {
                            double qs = Math.Min(1.0, (ms - ts) / 160.0); float esc = (float)(2.2 - 1.2 * qs);
                            var gs = g.Save(); g.TranslateTransform(x + fw - 50, y + fh / 2 + 2); g.RotateTransform(-14 + i * 7); g.ScaleTransform(esc, esc);
                            TextoContorno(g, "BAKA!", "Arial Black", 17, -38, -14, f.Col, 5, (int)(255 * qs));
                            g.Restore(gs);
                        }
                    }
                }
                if (ms >= BiTitulo)
                {
                    int i = 0;
                    foreach (var (txt, fila) in new[] { ("TRIPLE", 0), ("BAKA!", 1) })
                    {
                        float tam = 46, x = 410 + (W - 436 - AnchoTexto(txt, "Arial Black", tam)) / 2, y = H / 2f - 92 + fila * 62;
                        foreach (char ch in txt)
                        {
                            double tl = BiTitulo + i * 70;
                            if (ms >= tl) { float sube = (float)(Math.Max(0.0, 1 - (ms - tl) / 220.0) * 40); TextoContorno(g, ch.ToString(), "Arial Black", tam, x, y - sube, cols[i % 3], 8); }
                            x += AnchoTexto(ch.ToString(), "Arial Black", tam) + 2; i++;
                        }
                    }
                    if (ms > BiTitulo + 900)
                    {
                        string cr = "LamazeP ft. Akita Neru, Hatsune Miku y Kasane Teto";
                        using (var fc = FntP("Arial", 9, FontStyle.Bold)) using (var b = new SolidBrush(C(120, 60, 90))) g.DrawString(cr, fc, b, 410 + (W - 436 - AnchoTexto(cr, "Arial", 12)) / 2, H / 2f + 44);
                    }
                }
                if (ms > BiFin - 400) using (var b = new SolidBrush(Color.FromArgb((int)(255 * Math.Max(0.0, Math.Min(1.0, (ms - BiFin + 400) / 400.0))), 255, 255, 255))) g.FillRectangle(b, 0, 0, W, H);
            }, (ov, p) =>
            {
                if (p == 1) { biT0 = Environment.TickCount; MusicaOn(0); }
                int ms = Environment.TickCount - biT0;
                var evs = new[] { (BiFicha, "f0", "pop"), (BiFicha + BiFichaCada, "f1", "pop"), (BiFicha + 2 * BiFichaCada, "f2", "pop"), (BiSellos, "s0", "pop"), (BiSellos + BiSelloCada, "s1", "pop"), (BiSellos + 2 * BiSelloCada, "s2", "pop"), (BiTitulo, "t", "triple") };
                foreach (var ev in evs) if (ms >= ev.Item1 && hechos.Add(ev.Item2)) Sonido(ev.Item3);
                if (ms > BiFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= ov.Height / 5;
            }, msg);
            return true;
        }

        public override void Entrar() { if (!(App.Aj.Intros && !App.Aj.Epilepsia)) MusicaOn(); }   // con intro, la cancion arranca con ella
        public override void Salir()
        {
            MusicaOff();
            if (img != null) { img.Dispose(); img = null; }
            clave = "";
            foreach (var i in caras.Values) if (i != null) i.Dispose();
            caras.Clear();
        }

        void Escena(string nombre, int ms) { escena = nombre; t0 = Environment.TickCount; fin = ms > 0 ? t0 + ms : 0; }
        Image Foto(string esc, int idx)
        {
            string c = esc + "/" + idx;
            if (c != clave)
            {
                var nueva = Img(string.Format("skins\\triplebaka\\{0}\\{1:000}.jpg", esc, idx + 1));
                if (nueva != null) { if (img != null) img.Dispose(); img = nueva; clave = c; }
            }
            return img;
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (triple > 0) { Decir(linea); return; }
            var faltan = Chicas.Where(c => !ronda.Contains(c.Id)).ToList();
            var ch = faltan.Count > 0 ? faltan[Rnd.Next(faltan.Count)] : Chicas[Rnd.Next(3)];
            ronda.Add(ch.Id); bakas[ch.Id]++;
            int n = Escenas[ch.Escena]; Escena(ch.Escena, Math.Max(3000, n * 100) + (n < 25 ? n * 100 : 0));
            Sonido("pop");
            popTxt = "BAKA!"; popCol = ch.Col; popT0 = Environment.TickCount; popX = 470 + Rnd.Next(0, 160);
            if (ronda.Count >= 3)
            {
                int ahora = Environment.TickCount;
                ronda.Clear(); triples++; baileEn = ahora + 2800; triple = ahora + 2800 + 16000;
                Escena("senala", 2800);
                Sonido("triple");
                popTxt = "TRIPLE BAKA!"; popCol = Color.White; popT0 = ahora; popX = 430;
                DecirFijo(Azar(K.L("Triple")), "x");
            }
            else Decir(Azar(K.L(ch.Lista)));
            P.InvalidarEscena();
        }
        public override void AbreWeb(BotonDef b) => Decir($"Miku: ¡No tienes {b.Nombre}! ¡Baka! Te abro la web.");
        public override void NoEncontrada(BotonDef b) => Decir($"Teto: {b.Nombre} no está. ¿Lo has borrado tú? ¡Baka!");

        public override void ClicActor(string id)
        {
            if (id != "B" || triple > 0) return;
            string r = Reacciones[reaccion % Reacciones.Length]; reaccion++;
            Escena(r, Escenas[r] * 200); Sonido("pop"); Decir(Azar(K.Clic)); P.InvalidarEscena();
        }

        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount;
            if (!App.Aj.Sonido) MusicaOff();
            else if (!musica.Activa) { if (biT0 == 0) MusicaOn(); }   // durante la intro no empieza antes de tiempo
            else musica.Tick();
            if (baileEn > 0 && ahora >= baileEn) { baileEn = 0; MusicaOn(0); Escena("trio", 16000); }
            else if (fin > 0 && ahora >= fin)
            {
                string rp;
                if (Array.IndexOf(Reposo, escena) >= 0) { reposo = (reposo + 1) % Reposo.Length; rp = Reposo[reposo]; } else rp = Reposo[reposo];
                Escena(rp, Escenas[rp] * 100);
            }
            if (triple > 0 && ahora >= triple) triple = 0;
            if (popTxt != null && ahora - popT0 > 1500) popTxt = null;
            P.InvalidarEscena();
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            // cuadros rosa pastel como el videoclip, con las tres franjas de color (Neru, Miku y Teto) arriba
            g.Clear(C(255, 230, 240));
            using (var cu = new SolidBrush(C(255, 214, 228)))
                for (int x = 0; x < W; x += 32) for (int y = 0; y < H; y += 32) if (((x + y) / 32) % 2 == 0) g.FillRectangle(cu, x, y, 32, 32);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 12))
            {
                using (var b = new SolidBrush(C(170, 255, 255, 255))) g.FillPath(b, pan);
                using (var pen = new Pen(C(230, 70, 110), 2)) g.DrawPath(pen, pan);
            }
            Degradado(g, 0, 0, W / 3f, 52, C(240, 200, 40), C(210, 170, 30), 90);
            Degradado(g, W / 3f, 0, W / 3f, 52, C(50, 200, 200), C(40, 170, 170), 90);
            Degradado(g, 2 * W / 3f, 0, W / 3f + 1, 52, C(230, 70, 110), C(200, 50, 90), 90);
            using (var b = new SolidBrush(C(255, 255, 255))) g.FillRectangle(b, 0, 50, W, 3);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            Video(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            using (var r = RutaRedonda(bb.X, bb.Y, bb.Width, bb.Height, 14))
            {
                using (var b = new SolidBrush(C(248, 255, 255, 255))) g.FillPath(b, r);
                using (var pen = new Pen(C(50, 200, 200), 2.5f)) g.DrawPath(pen, r);
            }
        }

        void Video(Graphics g)
        {
            int ahora = Environment.TickCount; g.SmoothingMode = SmoothingMode.AntiAlias;
            int n = Escenas[escena];
            int idx = escena == "trio" && musica.Activa && triple > 0 ? Math.Max(0, (int)Math.Floor((Ms() - 1000) / 100.0)) : (int)Math.Floor((ahora - t0) / 100.0);
            idx = ((idx % n) + n) % n;
            var im = Foto(escena, idx);
            if (im != null) g.DrawImage(im, 404, 56, 352, 220);
            using (var pen = new Pen(C(255, 255, 255), 3)) g.DrawRectangle(pen, 404, 56, 352, 220);
            // ¡BAKA! / ¡TRIPLE BAKA! que salta
            if (popTxt != null)
            {
                double q = (ahora - popT0) / 1500.0; int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, (1 - q) * 3))); float sc = (float)(1.0 + 0.8 * Math.Max(0.0, 1 - q * 6));
                var gs = g.Save(); g.TranslateTransform(popX, 130); g.RotateTransform(-8); g.ScaleTransform(sc, sc);
                if (popTxt == "TRIPLE BAKA!")
                {
                    var cols = new[] { C(240, 200, 40), C(50, 200, 200), C(230, 70, 110) }; float x = 0; int i = 0;
                    foreach (char ch in popTxt)
                    {
                        if (ch != ' ') { TextoContorno(g, ch.ToString(), "Arial Black", 30, x, -22, cols[i % 3], 7, al); i++; }
                        x += ch == ' ' ? 14 : AnchoTexto(ch.ToString(), "Arial Black", 30) + 1;
                    }
                }
                else TextoContorno(g, popTxt, "Arial Black", 32, 0, -22, popCol, 7, al);
                g.Restore(gs);
            }
            // abajo: las tres caras con cuántas veces te han llamado baka
            if (g.IsVisible(new RectangleF(8, 264, 402, 54)))
            {
                for (int i = 0; i < 3; i++)
                {
                    var c = Chicas[i]; int x = 14 + i * 92;
                    if (!caras.ContainsKey(c.Id)) caras[c.Id] = Img(c.Cara);
                    var ci = caras[c.Id]; bool on = ronda.Contains(c.Id);
                    if (ci != null) g.DrawImage(ci, x, 274, 36, 36);
                    if (!on) using (var b = new SolidBrush(C(120, 255, 255, 255))) g.FillRectangle(b, x, 274, 36, 36);
                    using (var pen = new Pen(c.Col, on ? 3 : 1.5f)) g.DrawRectangle(pen, x, 274, 36, 36);
                    TextoContorno(g, bakas[c.Id].ToString(), "Arial Black", 13, x + 42, 282, c.Col, 3);
                }
                TextoContorno(g, "TRIPLE BAKA ×" + triples, "Arial Black", 11, 280, 285, C(230, 70, 110), 3);
            }
        }

        // botón blanco redondeado; el borde cambia de color por filas (Miku, Teto, Neru); al pasar el ratón, rosa
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(230, 70, 110) : C(255, 240, 246));
            var cols = new[] { C(240, 200, 40), C(50, 200, 200), C(230, 70, 110) };
            var cb = cols[((int)(b.Top / Math.Max(1.0, b.Height + 4))) % 3];
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 12 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(230, 70, 110) : C(255, 255, 255))) g.FillPath(br, rr);
                using (var pen = new Pen(cb, 2.2f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(255, 255, 255) : C(40, 40, 50))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
