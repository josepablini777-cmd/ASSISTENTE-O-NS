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
        System.Windows.Media.MediaPlayer musica; Image img; string clave = "";
        readonly Dictionary<string, Image> caras = new Dictionary<string, Image>();

        double Volumen => Math.Max(0.0, Math.Min(1.0, 0.5 * App.Aj.Volumen / 100.0));
        void MusicaOn(int desde = -1)
        {
            if (!App.Aj.Sonido || Musica.Sonando) return;
            if (musica == null)
            {
                try { var mp = new System.Windows.Media.MediaPlayer(); mp.Open(new Uri(App.Ruta("skins\\triplebaka\\cancion.mp3"))); mp.Volume = Volumen; mp.Play(); musica = mp; } catch { musica = null; return; }
            }
            if (desde >= 0) { try { musica.Position = TimeSpan.FromMilliseconds(desde); musica.Play(); } catch { } }
        }
        void MusicaOff() { if (musica != null) { try { musica.Stop(); musica.Close(); } catch { } musica = null; } }
        double Ms() { if (musica != null) { try { return musica.Position.TotalMilliseconds; } catch { } } return Environment.TickCount; }

        public override void Entrar() { MusicaOn(); }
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
            int idx = escena == "trio" && musica != null && triple > 0 ? Math.Max(0, (int)Math.Floor((Ms() - 1000) / 100.0)) : (int)Math.Floor((ahora - t0) / 100.0);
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
