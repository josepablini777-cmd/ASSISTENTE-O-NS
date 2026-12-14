// c00lgui (Estilo 'teto'): Kasane Teto, BIRDBRAIN. El videoclip (fotos de skins\teto\<escena>\NNN.jpg a 10 fps) en un marco blanco,
// pajaritos que se posan en el borde (el quinto es BIRDBRAIN), voz según lo que dice, canción de fondo y botones blancos y rojos.
// Intro "Transicion-Teto": el videoclip entero en un marco blanco con la canción, la bandada y el cartel final.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("teto")]
    public class Teto : Estilo
    {
        class Pajaro { public double X, Y, TX, TY, F; public string Est; public int Dir, P; public bool Cab; }
        class Video { public string Esc; public int Ini, N, T0, Fin; }

        static readonly Dictionary<string, int> Escenas = new Dictionary<string, int> { { "baila", 187 }, { "mira", 75 }, { "titulo", 15 }, { "risa", 44 } };
        static readonly Dictionary<string, int[]> Trozos = new Dictionary<string, int[]> { { "mira", new[] { 1, 16, 31, 46, 61 } }, { "risa", new[] { 1, 16, 31 } } };
        static readonly int[][] Posaderos = { new[] { 430, 62 }, new[] { 474, 62 }, new[] { 690, 62 }, new[] { 734, 62 }, new[] { 438, 284 }, new[] { 726, 284 } };
        static readonly string[][] Palabras =
        {
            new[] { "buenos días|good morning", "morning" }, new[] { "buenas noches|good night|a dormir", "goodnight" }, new[] { "birdbrain|cerebro de pájaro", "birdbrain" },
            new[] { "hiii|hi hi", "hola" }, new[] { @"baguette|\bpan\b", "baguette" }, new[] { "♪|canta|tararea|la la", "canta" }, new[] { @"pajarit|pájaro|\bpío", "tweet" },
            new[] { "bye|adiós|hasta luego|nos vemos", "seeya" }, new[] { "oh,? no", "ohno" }, new[] { "¡ay[!,]", "ow" }, new[] { "perdón|lo siento", "sorry" }, new[] { @"\bups\b|\buy\b", "oops2" },
            new[] { "espera", "wait" }, new[] { @"¿qué\?|¿eh\?", "what" }, new[] { @"\bhola\b|\bhey\b|\boye\b", "hey" }, new[] { "vamos|let's go", "letsgo" }, new[] { @"¡sí|\bsí[,!.]", "yes" },
            new[] { "no, no|¡no!", "nonono" }, new[] { @"\bric[oa]\b|ñam", "yummy" }, new[] { @"\bmon[oa]\b|guap|adorable", "cute" }, new[] { @"\bwow\b|\bhala\b", "wow" },
            new[] { "yupi|genial|ta-chán|yay", "alegre" }, new[] { "feliz|content[oa]", "happy" }, new[] { @"\bteto\b", "teto" }, new[] { @"okay|\bvale\b", "okay" }, new[] { @"\?", "huh" }
        };
        static readonly Dictionary<string, string> VozApp = new Dictionary<string, string> { { "YouTube", "youtube" }, { "Word", "word" }, { "Excel", "excel" }, { "Teams", "teams" } };

        MusicaFondo musica = new MusicaFondo(@"skins\teto\cancion.mp3", 0.42);
        Video tv; Image tetoImg; string tetoClave = "";
        readonly List<Pajaro> pajaros = new List<Pajaro>();
        int birdbrains, tetoVozT, tetoArrastre, tetoRisa, acc, ultimoSonido;
        readonly List<int> clics = new List<int>();

        void Son(string c) { ultimoSonido = Environment.TickCount; Sonido(c); }
        static int Ahora => Environment.TickCount;

        public override void Entrar() { }
        public override void Salir()
        {
            musica.Off(); if (tiImg != null) { tiImg.Dispose(); tiImg = null; }
            if (tetoImg != null) { tetoImg.Dispose(); tetoImg = null; }
            tetoClave = ""; tv = null;
            pajaros.Clear(); birdbrains = 0;
            Sacudidor.Parar();
        }

        // Saludo de c00lgui: a veces dice "good morning / good night" según la hora
        public override void Llegar(string prev)
        {
            var m = prev != null ? K.AlVenirDe(prev) : null;
            if (string.IsNullOrEmpty(m) && Rnd.Next(2) == 0)
            {
                int h = DateTime.Now.Hour;
                if (h >= 6 && h < 13) m = "¡Good morning! ...es \"buenos días\" en inglés. ¡Buenos días!";
                else if (h >= 21 || h < 6) m = "¡Good night! ...ah, no, que acabas de llegar. ¡Buenas noches igual! ¿No deberías dormir?";
            }
            var msg = string.IsNullOrEmpty(m) ? P.MensajeEntrada(prev) : m;
            if (App.Aj.Intros && !App.Aj.Epilepsia && Intro(msg)) return;
            Decir(msg);
        }

        // ================= la intro (Transicion-Teto) =================
        // el videoclip entero en un marco blanco sobre el rosa de rayas, con la canción (fotos en skins\teto\intro\NNN.jpg, 100 ms cada una)
        const int TiPaso = 100, TiSalto = 5920, TiEstribillo = 37380, TiTitulo = 12600, TiFin = 15600, TiFotos = 159, TiMW = 512, TiMH = 288;
        int tiT0; Image tiImg; string tiClave = ""; bool tiSalto;

        Image IntroFoto(int idx)
        {
            string clave = idx.ToString();
            if (clave != tiClave)
            {
                var nueva = Img(@"skins\teto\intro\" + idx.ToString("000") + ".jpg");
                if (nueva != null) { if (tiImg != null) tiImg.Dispose(); tiImg = nueva; tiClave = clave; }
            }
            return tiImg;
        }
        // milisegundos de la intro según la canción (después del salto, la canción va por el estribillo)
        double IntroMs()
        {
            double ms = tiT0 > 0 ? Environment.TickCount - tiT0 : 0;
            if (musica.Activa)
            {
                double pm = musica.Posicion.TotalMilliseconds;
                if (pm >= TiEstribillo - 500) ms = TiSalto + (pm - TiEstribillo); else if (pm > 100 && pm < TiSalto + 400) ms = pm;
            }
            return ms;
        }

        public override bool Intro(string msg)
        {
            tiT0 = 0; tiClave = ""; tiSalto = false;
            if (tiImg != null) { tiImg.Dispose(); tiImg = null; }
            var r = new Random(11);
            var bandada = new List<double[]>();   // D, Y, V, E, F
            for (int i = 0; i < 18; i++) bandada.Add(new[] { r.Next(0, 500), 10 + r.Next(0, 290), 1.05 + r.NextDouble() * 0.35, 1.3 + r.NextDouble() * 1.0, r.NextDouble() * 6 });
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double ms = IntroMs();
                Degradado(g, 0, 0, W, H, C(253, 228, 232), C(246, 204, 212), 90);
                using (var ray = new Pen(C(90, 255, 255, 255), 16))
                {
                    double d = (ms / 25.0) % 46;
                    for (int x = -H - 60; x < W; x += 46) g.DrawLine(ray, (float)(x + d), 0, (float)(x + H + d), H);
                }
                double q = Math.Min(1.0, ms / 500.0), sc = 0.85 + 0.15 * (1 - Math.Pow(1 - q, 3));
                double vw = TiMW * sc, vh = TiMH * sc, vx = (W - vw) / 2, vy = (H - vh) / 2;
                using (var b = new SolidBrush(C(70, 150, 20, 40))) g.FillRectangle(b, (float)(vx + 7), (float)(vy + 8), (float)vw, (float)vh);
                var img = IntroFoto(Math.Max(0, Math.Min(TiFotos, (int)Math.Floor(ms / TiPaso))));
                if (img != null) g.DrawImage(img, (float)vx, (float)vy, (float)vw, (float)vh);
                using (var pn = new Pen(Color.White, 6)) g.DrawRectangle(pn, (float)vx, (float)vy, (float)vw, (float)vh);
                if (ms < 400) using (var b = new SolidBrush(C((int)(255 * (1 - ms / 400.0)), 253, 228, 232))) g.FillRectangle(b, 0, 0, W, H);
                // la bandada cruza justo en el salto al estribillo
                double qb = ms - (TiSalto - 700);
                if (qb > 0 && qb < 2200)
                    foreach (var b in bandada)
                    {
                        double x = -90 + (qb - b[0]) * b[2];
                        if (x < -90 || x > W + 90) continue;
                        Pajarito(g, (float)x, (float)(b[1] + Math.Sin(qb / 90.0 + b[4]) * 8), (float)b[3], true, qb / 55.0 + b[4], 1);
                    }
                // al final: su nombre, la pegatina y los créditos
                if (ms >= TiTitulo)
                {
                    double qq0 = ms - TiTitulo, tt = Math.Min(1.0, qq0 / 600.0), e = 1 - Math.Pow(1 - tt, 3), nx = -420 + e * 440;
                    foreach (var lin in new[] { Tuple.Create("KASANE", 150), Tuple.Create("TETO", 212) })
                        using (var path = new GraphicsPath())
                        {
                            path.AddString(lin.Item1, Familia("Arial Black"), 0, 56, new PointF((float)nx, lin.Item2), StringFormat.GenericDefault);
                            using (var m = new Matrix()) using (var sombra = (GraphicsPath)path.Clone())
                            {
                                m.Translate(5, 6); sombra.Transform(m);
                                using (var b = new SolidBrush(C(110, 120, 20, 40))) g.FillPath(b, sombra);
                            }
                            using (var pb = new Pen(Color.White, 12) { LineJoin = LineJoin.Round }) g.DrawPath(pb, path);
                            using (var b = new SolidBrush(C(214, 40, 64))) g.FillPath(b, path);
                        }
                    if (qq0 >= 700)
                    {
                        double qq = (qq0 - 700) / 100.0, esc = qq < 3 ? Math.Max(0.05, qq / 3.0 * 1.2) : qq < 6 ? 1.2 - (qq - 3) / 3.0 * 0.2 : 1.0;
                        var st = g.Save(); g.TranslateTransform(W - 150, 70); g.RotateTransform(7); g.ScaleTransform((float)esc, (float)esc);
                        using (var rp = RutaRedonda(-118, -30, 236, 60, 30)) g.FillPath(Brushes.White, rp);
                        using (var rp = RutaRedonda(-112, -24, 224, 48, 24)) using (var b = new SolidBrush(C(246, 204, 60))) g.FillPath(b, rp);
                        float tw2 = AnchoTexto("BIRDBRAIN", "Arial Black", 26);
                        TextoContorno(g, "BIRDBRAIN", "Arial Black", 26, -tw2 / 2, -17, C(176, 24, 48), 1);
                        g.Restore(st);
                    }
                    if (qq0 >= 1300)
                    {
                        const string cr = "Jamie Paige ft. OK Glass";
                        TextoContorno(g, cr, "Arial Black", 13, W - AnchoTexto(cr, "Arial Black", 13) - 26, H - 40, C(255, 255, 255), 4, (int)(255 * Math.Min(1.0, (qq0 - 1300) / 400.0)));
                    }
                }
                double resta = TiFin - ms;
                if (resta < 450) using (var b = new SolidBrush(C((int)(255 * Math.Max(0.0, Math.Min(1.0, 1 - resta / 450.0))), 255, 255, 255))) g.FillRectangle(b, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { tiT0 = Environment.TickCount; musica.On(); musica.Posicion = TimeSpan.Zero; }
                int reloj = Environment.TickCount - tiT0;
                if (reloj >= TiSalto && !tiSalto)
                {
                    tiSalto = true; Sonido("pio");
                    if (musica.Activa) musica.Posicion = TimeSpan.FromMilliseconds(TiEstribillo + (reloj - TiSalto));
                }
                if (IntroMs() >= TiFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            };
            P.IntroOverlay(2000, pintar, alTick, msg);
            P.IDespues = () => { if (tiImg != null) { tiImg.Dispose(); tiImg = null; } tiClave = ""; Decir(msg, "abiertos"); };
            return true;
        }

        // ================= el videoclip =================
        void Escena(string esc, int ini, int n, int ms) { tv = new Video { Esc = esc, Ini = ini, N = n, T0 = Ahora, Fin = Ahora + ms }; }
        void EscenaTrozo(string esc, int ms)
        {
            var tr = Trozos[esc]; int i = tr[Rnd.Next(tr.Length)];
            if (esc == "risa") { i = tr[tetoRisa % tr.Length]; tetoRisa++; }
            Escena(esc, i, 15, ms);
        }
        string Clave()
        {
            int ahora = Ahora;
            if (tv != null && ahora < tv.Fin)
            {
                int k = Math.Min(tv.N - 1, (int)Math.Floor((ahora - tv.T0) / 100.0));
                return tv.Esc + "\\" + (tv.Ini + k).ToString("000");
            }
            return "baila\\" + (1 + Math.Abs((int)Math.Floor(ahora / 100.0)) % Escenas["baila"]).ToString("000");
        }
        void PintarVideo(Graphics g)
        {
            var clave = Clave();
            if (clave != tetoClave)
            {
                var nueva = Img(@"skins\teto\" + clave + ".jpg");
                if (nueva != null) { if (tetoImg != null) tetoImg.Dispose(); tetoImg = nueva; tetoClave = clave; }
            }
            if (tetoImg != null) g.DrawImage(tetoImg, 404, 64, 352, 220);
            using (var p = new Pen(Color.White, 4)) g.DrawRectangle(p, 404, 64, 352, 220);
            using (var p = new Pen(C(214, 40, 64), 1.5f)) g.DrawRectangle(p, 401, 61, 358, 226);
        }
        void InvalidarVideo() { float Z = App.K; P.Invalidate(new Rectangle((int)(398 * Z), (int)(58 * Z), (int)(364 * Z), (int)(232 * Z))); }

        // ================= pajaritos =================
        int Vivos => pajaros.Count(b => b.Est != "huye");
        void NuevoPajaro()
        {
            int n = Vivos; if (n >= 5) return;
            int lado = Rnd.Next(2) == 0 ? 1 : -1, sx = lado == 1 ? 400 : 760;
            int[] t; bool cab; int pi = -1;
            if (n == 4) { t = new[] { 582, 62 }; cab = true; }
            else
            {
                var usados = pajaros.Where(b => b.Est != "huye").Select(b => b.P).ToList();
                var libres = Enumerable.Range(0, Posaderos.Length).Where(i => !usados.Contains(i)).ToList();
                pi = libres[Rnd.Next(libres.Count)]; t = Posaderos[pi]; cab = false;
            }
            pajaros.Add(new Pajaro { X = sx, Y = Rnd.Next(60, 120), TX = t[0], TY = t[1], Est = "vuela", Dir = lado, F = Rnd.NextDouble() * 6, P = cab ? -1 : pi, Cab = cab });
            Son("pio");
            if (!cab) EscenaTrozo("mira", 2200);
        }
        void Birdbrain()
        {
            birdbrains++;
            Son("birdbrain"); tetoVozT = Ahora;
            Escena("titulo", 1, 15, 3200);
            DecirFijo(Azar(new[] { "¡Un pajarito en la cabeza! Ahora sí que tengo cerebro de pájaro. ¡BIRDBRAIN!", "¡Hiii~! ...¿por qué me miráis todos? ¿Tengo algo en el pelo?", "¡Cinco pajaritos! Uno se ha quedado a vivir aquí arriba. Se llama Pan." }));
            Invalidar();
        }

        // ================= voz =================
        public override void AlDecir(string texto, string cara)
        {
            int ahora = Ahora;
            if (ahora - tetoVozT < 1500 || ahora - ultimoSonido < 600) return;
            string clave = null;
            foreach (var p in Palabras) if (Regex.IsMatch(texto ?? "", p[0], RegexOptions.IgnoreCase)) { clave = p[1]; break; }
            if (clave == null) { if (Rnd.Next(2) == 0) clave = Azar(new[] { "hehe", "hi", "hey" }); else return; }
            tetoVozT = ahora;
            Sonidos.De("Kasane Teto", clave);
        }

        // ================= clics y eventos =================
        public override void ClicActor(string id)
        {
            if (P.Actores.TryGetValue("T", out var a)) a.Salto = 12;
            int ahora = Ahora; clics.Add(ahora);
            while (clics.Count > 0 && ahora - clics[0] > 2500) clics.RemoveAt(0);
            if (clics.Count >= 4)
            {
                clics.Clear(); Son("ow"); tetoVozT = ahora;
                P.NuevoFlotante("@_@", 600, 80, C(214, 40, 64), 26, "Arial Black");
                Decir(Azar(new[] { "¡Ay! ¡Que me mareo de tanto saltar! *Da vueltas como una peonza.*", "¡Ay, ay! ¡Para! Veo pajaritos. ...ah, no, son los de siempre." }));
                Invalidar(); return;
            }
            var cols = new[] { C(214, 40, 64), C(246, 170, 30), C(255, 255, 255) };
            for (int i = 0; i < 3; i++) P.NuevoFlotante("♪", 580 + i * 40, 90 + Rnd.Next(30), cols[i], 22, "Segoe UI Symbol");
            EscenaTrozo("risa", 2000);
            if (Vivos > 0)
            {
                // al saltar, los pájaros salen volando
                foreach (var b in pajaros) if (b.Est != "huye") { b.Est = "huye"; b.Dir = b.X < 600 ? -1 : 1; }
                Son("pio"); Son("byebye");
                Decir(Azar(new[] { "¡Bye-bye, pajaritos! ...¡ay, no, volved!", "¡Hiii! *Los pájaros salen volando.* Bueno, ya volverán. Siempre vuelven.", "*Salta de alegría y espanta a todos los pájaros.* ¡Ups!" }));
            }
            else
            {
                var voces = D.Arr(K["Voces"]); var v = D.Arr(voces[Rnd.Next(voces.Length)]);
                Son(D.Str(v[1])); Decir(D.Str(v[0]));
            }
            Invalidar();
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            NuevoPajaro();
            if (VozApp.TryGetValue(b.Nombre, out var nv)) Son(nv); else Son(Azar(new[] { "okay", "letsgo", "yay" }));
            tetoVozT = Ahora;
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) { Son("oops"); Decir($"¡No encuentro {b.Nombre}! Te abro la web. ...¿qué estábamos buscando?"); }
        public override void NoEncontrada(BotonDef b) { Son("uhoh"); Decir($"¡{b.Nombre} se ha ido volando! Como un pájaro. Igual vuelve."); }

        public override void Idle(int r)
        {
            if (r < 18) { NuevoPajaro(); Decir("¡Mira, un pajarito! ...¿de dónde salen todos?"); }
            else if (r < 32) { Son(Azar(new[] { "hi", "hehe", "huh" })); tetoVozT = Ahora; Decir(Azar(K.Idle)); }
            else if (r < 50)
            {
                Son("canta"); tetoVozT = Ahora;
                if (P.Actores.TryGetValue("T", out var a)) a.Salto = 12;
                var cols = new[] { C(214, 40, 64), C(246, 170, 30), C(255, 255, 255), C(214, 40, 64) };
                for (int i = 0; i < 4; i++) P.NuevoFlotante(Azar(new[] { "♪", "♫" }), 480 + i * 34, 80 + Rnd.Next(60), cols[i], 22, "Segoe UI Symbol");
                Decir(Azar(new[] { "♪ La la la~ ♪ *Canta sola en medio del escritorio.*", "♪ Lu lu lu~ ♪ Me la acabo de inventar. ¡Ya se me ha olvidado!", "♪ Na na na~ ♪ *Baila y canta a la vez. Casi se cae.*", "♪ Du du du~ ♪ ¿Te gusta? ¡Es mi nuevo single!" }));
            }
            else Decir(Azar(K.Idle));
        }

        // al arrastrar la ventana
        public override void AlMover()
        {
            if (P.Ocupado || Ahora - tetoArrastre <= 8000) return;
            tetoArrastre = Ahora; Son("wheee"); tetoVozT = tetoArrastre;
            Decir(Azar(new[] { "¡Wheee~! ¡Me llevas de paseo!", "¡Wheee! ¡Más rápido! ...no, más despacio, que me mareo.", "¡Wheee~! ¡Como en el metro, pero sin metro!" }));
        }

        // ================= Teto-Tick =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50;
                if (!P.Transicion || musica.Activa) musica.Tick();
                if (Clave() != tetoClave) InvalidarVideo();
                if (pajaros.Count == 0) continue;
                for (int i = pajaros.Count - 1; i >= 0; i--)
                {
                    var b = pajaros[i]; b.F += 0.9;
                    switch (b.Est)
                    {
                        case "vuela":
                            if (b.Cab) { b.TX = 582; b.TY = 62; }
                            double dx = b.TX - b.X, dy = b.TY - b.Y, d = Math.Sqrt(dx * dx + dy * dy);
                            if (d < 8)
                            {
                                b.X = b.TX; b.Y = b.TY;
                                if (b.Cab) { b.Est = "cabeza"; Birdbrain(); }
                                else { b.Est = "posado"; if (Rnd.Next(3) == 0) { Son("tweet"); tetoVozT = Ahora; } }
                            }
                            else { double v = Math.Min(9, d); b.X += dx / d * v; b.Y += dy / d * v - Math.Sin(b.F) * 1.2; b.Dir = dx >= 0 ? 1 : -1; }
                            break;
                        case "cabeza": b.X = 582; b.Y = 62; break;
                        case "huye":
                            b.X += b.Dir * 12; b.Y -= 3;
                            if (b.Y < 68 || b.X < 410 || b.X > 738) pajaros.RemoveAt(i);
                            break;
                    }
                }
                P.InvalidarEscena();
                P.Invalidate(new Rectangle(0, (int)(290 * App.K), (int)(400 * App.K), (int)(46 * App.K)));
            }
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // el rosa del videoclip de BIRDBRAIN
            Degradado(g, 0, 0, W, H, C(252, 226, 230), C(247, 208, 214), 90);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ray = new Pen(C(70, 255, 255, 255), 12)) for (int x = -H; x < W; x += 40) g.DrawLine(ray, x, 56, x + H, H + 56);
            // barra roja de arriba con franjas amarillas, como sus medias
            using (var b = new SolidBrush(C(214, 40, 64))) g.FillRectangle(b, 0, 0, W, 52);
            using (var b = new SolidBrush(C(176, 24, 48))) g.FillRectangle(b, 0, 48, W, 4);
            using (var b1 = new SolidBrush(C(246, 204, 60))) using (var b2 = new SolidBrush(C(252, 232, 150)))
                for (int x = 0; x < W; x += 24) { g.FillRectangle(b1, x, 52, 12, 6); g.FillRectangle(b2, x + 12, 52, 12, 6); }
            // panel suave detrás de los botones
            using (var pan = RutaRedonda(8, 62, 392, H - 70, 22))
            {
                using (var b = new SolidBrush(C(150, 255, 255, 255))) g.FillPath(b, pan);
                using (var p = new Pen(C(140, 214, 40, 64), 2)) g.DrawPath(p, pan);
            }
            // sombra del marco del vídeo
            using (var b = new SolidBrush(C(70, 150, 20, 40))) g.FillRectangle(b, 410, 71, 352, 220);

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            PintarVideo(g);
            // pajaritos posados o volando
            foreach (var p in pajaros) Pajarito(g, (float)p.X, (float)p.Y, 1f, p.Est == "vuela" || p.Est == "huye", p.F, p.Dir);
            // contador de pajaritos (cinco = ¡birdbrain!)
            TextoContorno(g, "PAJARITOS", "Arial Black", 13, 18, 302, C(255, 255, 255), 4);
            int vivos = pajaros.Count(p => p.Est == "posado" || p.Est == "cabeza");
            for (int i = 0; i < 5; i++)
            {
                if (i < vivos) Pajarito(g, 124 + i * 28, 318, 0.8f, false, 0, 1);
                else using (var b = new SolidBrush(C(90, 176, 24, 48))) g.FillEllipse(b, 116 + i * 28, 306, 14, 9);
            }
            if (birdbrains > 0) TextoContorno(g, "BIRDBRAIN x" + birdbrains, "Arial Black", 12, 268, 303, C(246, 204, 60), 4);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // bocadillo blanco con borde rojo y piquito hacia Teto
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4, w = bu.Width + 12, h = bu.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var s = RutaRedonda(x + 3, y + 4, w, h, 16)) using (var b = new SolidBrush(C(70, 176, 24, 48))) g.FillPath(b, s);
            using (var r = RutaRedonda(x, y, w, h, 16))
            {
                var pk = new[] { new PointF(x + w * 0.66f, y + 2), new PointF(x + w * 0.74f, y - 11), new PointF(x + w * 0.78f, y + 2) };
                g.FillPath(Brushes.White, r);
                g.FillPolygon(Brushes.White, pk);
                using (var p = new Pen(C(214, 40, 64), 2.5f)) { g.DrawPath(p, r); g.DrawLines(p, pk); }
                g.FillRectangle(Brushes.White, x + w * 0.665f, y - 1, w * 0.11f, 4);
            }
            using (var b = new SolidBrush(C(246, 204, 60))) g.FillEllipse(b, x + w - 16, y + 5, 8, 8);
        }

        // paloma dibujada: cuerpo gris, cuello brillante, pico naranja; aletea si vuela
        static void Pajarito(Graphics g, float x, float y, float esc, bool vuela, double fase, int dir)
        {
            var st = g.Save();
            g.TranslateTransform(x, y); g.ScaleTransform(esc * dir, esc);
            using (var gris = new SolidBrush(C(150, 160, 178))) using (var osc = new SolidBrush(C(104, 112, 132)))
            {
                g.FillPolygon(osc, new[] { new PointF(-9, -5), new PointF(-17, -8), new PointF(-16, -1) });
                g.FillEllipse(gris, -11, -10, 21, 12);
                using (var b = new SolidBrush(C(110, 176, 160))) g.FillEllipse(b, 4, -11, 7, 6);
                g.FillEllipse(osc, 6, -17, 10, 9);
                using (var b = new SolidBrush(C(240, 150, 40))) g.FillPolygon(b, new[] { new PointF(15, -14), new PointF(20, -12), new PointF(15, -11) });
                g.FillEllipse(Brushes.Black, 11, -15, 2.6f, 2.6f);
                if (vuela)
                {
                    float al = (float)(Math.Sin(fase) * 11);
                    g.FillPolygon(osc, new[] { new PointF(-6, -7), new PointF(4, -7), new PointF(-4, -8 - al) });
                }
                else
                {
                    g.FillEllipse(osc, -7, -8, 13, 7);
                    using (var pata = new Pen(C(220, 90, 70), 1.6f)) { g.DrawLine(pata, -2, 1, -2, 6); g.DrawLine(pata, 3, 1, 3, 6); }
                }
            }
            g.Restore(st);
        }

        // botón blanco y rojo; al pasar el ratón se pone amarillo como sus medias
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(214, 40, 64) : C(252, 236, 238));
            using (var r = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 14 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(255, 232, 140) : C(255, 250, 248))) g.FillPath(br, r);
                using (var p = new Pen(C(214, 40, 64), 2 * Z)) g.DrawPath(p, r);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(176, 24, 48))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
