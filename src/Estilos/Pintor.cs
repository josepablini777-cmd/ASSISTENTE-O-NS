// c00lgui (Estilo 'pintor'): the_p.AI.nter (Painter, Z-779, de Pressure). La IA que solo quiere pintar paisajes.
// Su pantalla es un programa de dibujo de los 80: garabatea caras y cosas sueltas, y cada app que abres es un elemento del paisaje
// (a la 6ª lo termina). Pero cada app también le sube el OVERCLOCK: a 100 se pone a MINAR a la fuerza y pierde el paisaje.
// Clic en él: lo refresca. Voces del juego en skins\painter\voces.txt. (La intro "Transicion-Pintor" es a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("pintor")]
    public class Pintor : Estilo
    {
        class Dib { public string N; public int Hueco; public double SX, SY, T0, Tam; public bool Fin; public List<Trazo> Cache; public float CW, CH; }
        class Trazo { public PointF[] P; public int C; }
        class Punta { public float X, Y; public int C; }
        class Voz { public string A, T; public int Ms; }
        class Pr
        {
            public double Calor = Inicial; public int Paisaje, Terminados, CaraT, CaraHasta, ElemT, Mina, MinaIni, Enfria, Listo, Ciclo, HumorHasta, Ult = Environment.TickCount, DibProx, Borra;
            public string Cara = "feliz", Humor = "feliz"; public bool MinaDicho, Saludado;
            public List<Dib> Dib = new List<Dib>(); public List<string> Hex = new List<string>();
        }

        const double CalorApp = 22.0, CalorSola = 0.02, Enfriar = 25.0, Inicial = 10.0;
        const int EnfriarEspera = 1800, PaisajeN = 6, MinaMs = 7500, ListoMs = 22000, DibujoMs = 2600;
        static readonly double[] Canvas = { 0.0912, 0.7059, 0.1613, 0.8065 };
        static readonly double[] Panel = { 0.7324, 0.9912, 0.1452, 0.8495 };
        static readonly string[] Elementos = { "PaisajeCielo", "PaisajeSol", "PaisajeColinas", "PaisajeArbol", "PaisajeRio", "PaisajeCasa" };
        static readonly int[][] Paleta = {
            new[] { 20, 20, 28 }, new[] { 255, 255, 255 }, new[] { 128, 128, 136 }, new[] { 230, 60, 70 }, new[] { 255, 150, 60 }, new[] { 255, 214, 70 }, new[] { 96, 176, 92 },
            new[] { 40, 122, 60 }, new[] { 120, 190, 245 }, new[] { 70, 140, 232 }, new[] { 150, 90, 220 }, new[] { 240, 140, 190 }, new[] { 122, 82, 50 }, new[] { 214, 126, 84 } };
        static readonly string[] DibujosLista = { "sol", "flor", "gato", "estrella", "corazon", "pez", "nube", "arbol", "casa" };
        static readonly Dictionary<string, string> NombresDib = new Dictionary<string, string> { { "sol", "un sol" }, { "flor", "una flor" }, { "gato", "un gato" }, { "estrella", "una estrella" }, { "corazon", "un corazón" }, { "pez", "un pez" }, { "nube", "una nube" }, { "arbol", "un árbol" }, { "casa", "una casita" } };
        static readonly double[][] Huecos = { new[] { 0.04, 0.03 }, new[] { 0.36, 0.03 }, new[] { 0.68, 0.03 }, new[] { 0.04, 0.51 }, new[] { 0.36, 0.51 }, new[] { 0.68, 0.51 } };
        static readonly string[] Humores = { "feliz", "feliz", "contento", "silbando", "pensando", "aburrido", "curioso", "neutra", "risa", "enamorado", "feliz" };
        static readonly Dictionary<string, string[]> Expresiones = new Dictionary<string, string[]> {
            { "feliz", new[] { "abiertos", "", "sonrisa", "" } }, { "contento", new[] { "felices", "", "gran", "rubor" } }, { "risa", new[] { "felices", "", "risa", "" } },
            { "sorpresa", new[] { "grandes", "alzadas", "o", "exclamacion" } }, { "triste", new[] { "abiertos", "tristes", "triste", "" } }, { "llora", new[] { "cerrados", "tristes", "ondulada", "lagrimas" } },
            { "enfado", new[] { "abiertos", "enfado", "dientes", "" } }, { "furioso", new[] { "pequenos", "enfado", "dientes", "vapor" } }, { "susto", new[] { "grandes", "tristes", "ondulada", "gota" } },
            { "nervioso", new[] { "abiertos", "tristes", "ondulada", "gota" } }, { "mareo", new[] { "espiral", "", "ondulada", "" } }, { "neutra", new[] { "abiertos", "", "recta", "" } },
            { "guino", new[] { "guino", "", "lengua", "" } }, { "aburrido", new[] { "medio", "", "recta", "" } }, { "pensando", new[] { "arriba", "alzada", "lado", "interrogacion" } },
            { "enamorado", new[] { "corazon", "", "gato", "rubor" } }, { "orgulloso", new[] { "felices", "", "gran", "brillos" } }, { "concentrado", new[] { "abiertos", "", "lengua", "" } },
            { "dormido", new[] { "cerrados", "", "o", "zzz" } }, { "silbando", new[] { "felices", "", "silbar", "notas" } }, { "curioso", new[] { "abiertos", "alzada", "o", "" } } };
        static readonly Dictionary<string, string> NombresExpr = new Dictionary<string, string> {
            { "feliz", "feliz" }, { "contento", "contento" }, { "risa", "muerto de risa" }, { "sorpresa", "¡sorpresa!" }, { "triste", "triste" }, { "llora", "llorando" }, { "enfado", "enfadado" },
            { "furioso", "furioso" }, { "susto", "asustado" }, { "nervioso", "nervioso" }, { "mareo", "mareado" }, { "neutra", "tranquilo" }, { "guino", "pillín" }, { "aburrido", "aburrido" }, { "pensando", "pensando" },
            { "enamorado", "enamorado" }, { "orgulloso", "orgulloso" }, { "concentrado", "concentrado" }, { "dormido", "dormido" }, { "silbando", "silbando" }, { "curioso", "curioso" } };

        static Pr pr;                                                   // sobrevive a los cambios de skin
        static readonly Dictionary<string, List<Trazo>> garabatos = new Dictionary<string, List<Trazo>>();
        static readonly Dictionary<string, Image> carasImg = new Dictionary<string, Image>();
        static Dictionary<string, List<Voz>> voces;
        static readonly MusicaFondo musica = new MusicaFondo(@"skins\painter\cancion.mp3", 0.75);
        static System.Windows.Media.MediaPlayer vozMp;
        static int vozHasta;
        static int Ahora => Environment.TickCount;
        static Pr Reset() { if (pr == null) pr = new Pr(); return pr; }
        static bool MinaActiva => pr != null && Ahora < pr.Mina;
        static bool VozSuena => Ahora < vozHasta;
        static double Volumen => Math.Max(0, Math.Min(1, 0.75 * App.Aj.Volumen / 100.0));

        public override void Entrar() { var e = Reset(); e.Mina = 0; e.CaraHasta = 0; e.Hex.Clear(); e.Saludado = false; }
        public override void Salir()
        {
            MusicaOff(); VozOff();
            foreach (var i in carasImg.Values) i?.Dispose();
            carasImg.Clear();
        }
        // ================= Transicion-Pintor: el ordenador del Blacksite arranca y se abre su programa de dibujo =================
        class Cierra : IDisposable { public Action A; public void Dispose() { A?.Invoke(); } }
        const int PiAbre = 5300, PiCara = 5900, PiMueve = 7500, PiTitulo = 8100, PiSub = 8700, PiFrase = 9400, PiGuino = 11000, PiFin = 13600;
        Image piImg; int piT0; bool piSaltar; readonly HashSet<string> piBandera = new HashSet<string>(); List<Dib> piDib;
        static readonly (int t, string s, int c)[] PiFilas = {
            (500, "URBANSHADE · HADAL DIVISION", 0), (1100, "NODO INTERNO Z-779 ............ OK", 0), (1700, "OVERCLOCK: ACTIVADO (NADIE LO HA PEDIDO)", 0),
            (2300, "MINANDO CRIPTOMONEDA ........ 100%", 1), (2900, "TORRETAS ............ SECUESTRADAS", 1), (3400, "ALTAVOCES .......... SECUESTRADOS", 1),
            (3900, "NAVEGACIÓN ......... SECUESTRADA", 1), (4500, "ABRIENDO the_p.AI.nter.exe ...", 2) };
        public override void AlSaltarIntro() { piSaltar = true; }
        static void PiTexto(Graphics g, string tx, double desde, int ms, double vel, Font f, Color c, float x, float y)
        {
            int nc = (int)Math.Min((double)tx.Length, (ms - desde) * vel);
            using (var b = new SolidBrush(c)) g.DrawString(tx.Substring(0, Math.Max(0, nc)), f, b, x, y);
        }
        public override bool Intro(string msg)
        {
            Reset();
            piImg = Img(@"skins\painter\programa.png");
            piT0 = 0; piSaltar = false; piBandera.Clear();
            piDib = new List<Dib> { new Dib { N = "sol", SX = 0.06, SY = 0.12, Tam = 0.72, T0 = PiCara + 300 }, new Dib { N = "flor", SX = 0.52, SY = 0.12, Tam = 0.72, T0 = PiCara + 2300 } };
            P.IRecursos.Add(new Cierra { A = () => { piImg?.Dispose(); piImg = null; } });
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.Clear(Color.Black);
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = piT0 > 0 ? Environment.TickCount - piT0 : 0;
                using (var fb = FntP("Consolas", 11, FontStyle.Bold))
                {
                    int fi = 0;
                    foreach (var fl in PiFilas)
                    {
                        if (ms < fl.t) break;
                        var cl = fl.c == 1 ? C(255, 130, 150) : fl.c == 2 ? C(255, 200, 90) : C(200, 210, 255);
                        PiTexto(g, fl.s, fl.t, ms, 0.06, fb, cl, 28, 30 + fi * 22); fi++;
                    }
                    if ((ms / 380) % 2 == 0 && ms < PiAbre) using (var b = new SolidBrush(C(200, 210, 255))) g.DrawString("█", fb, b, 28, 30 + fi * 22);
                }
                using (var sl = new Pen(Color.FromArgb(26, 255, 255, 255), 1)) for (int y = 0; y < H; y += 3) g.DrawLine(sl, 0, y, W, y);
                if (ms >= PiAbre)
                {
                    double qf = Math.Min(1.0, (ms - PiAbre) / 1400.0);
                    using (var br = new SolidBrush(Color.FromArgb((int)(150 + 105 * qf), 0, 110, 110))) g.FillRectangle(br, 0, 0, W, H);
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddEllipse((float)(W * 0.2), -30, (float)(W * 0.85), H + 70);
                        using (var pgb = new PathGradientBrush(gp) { CenterColor = Color.FromArgb((int)(50 * qf), 200, 255, 255), SurroundColors = new[] { Color.FromArgb(0, 200, 255, 255) } }) g.FillPath(pgb, gp);
                    }
                    var img = piImg;
                    if (img != null)
                    {
                        double wc = W * 0.68, xc = (W - wc) / 2, wd = W * 0.56, xd = W - wd - 18;
                        double qa = Math.Min(1.0, (ms - PiAbre) / 320.0); qa = 1 - Math.Pow(1 - qa, 3);
                        double qm = Math.Max(0.0, Math.Min(1.0, (ms - PiMueve) / 650.0)); qm = 1 - Math.Pow(1 - qm, 3);
                        double vw = (wc + (wd - wc) * qm) * (0.55 + 0.45 * qa), vh = vw * img.Height / img.Width;
                        double vx = (xc + (xd - xc) * qm) + ((wc + (wd - wc) * qm) - vw) / 2, vy = (H - vh) / 2;
                        using (var br = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(br, (float)(vx + 6), (float)(vy + 7), (float)vw, (float)vh);
                        g.DrawImage(img, (float)vx, (float)vy, (float)vw, (float)vh);
                        double ve = vw / 340.0;
                        float cx = (float)(vx + vw * Canvas[0]), cy = (float)(vy + vh * Canvas[2]), cw = (float)(vw * (Canvas[1] - Canvas[0])), ch = (float)(vh * (Canvas[3] - Canvas[2]));
                        if (ms >= PiCara)
                        {
                            string nom = ms >= PiGuino ? "guino" : ms >= PiCara + 2600 ? "contento" : "sorpresa";
                            int t0 = ms >= PiGuino ? PiGuino : ms >= PiCara + 2600 ? PiCara + 2600 : PiCara;
                            PintarCara(g, nom, vx + 253 * ve, vy + 30 * ve, 81 * ve, 51 * ve, (ms - t0) / 200.0, null, ms < PiCara + 2400 ? Math.Abs(Math.Sin(ms / 85.0)) : 0.0, false);
                            g.SetClip(new RectangleF(cx, cy, cw, ch));
                            Punta punta = null;
                            foreach (var d in piDib) if (ms >= d.T0) { var res = DibujarDibujo(g, d, cx, cy, cw, ch, (ms - d.T0) / 1800.0); if (res != null) punta = res; }
                            g.ResetClip();
                            if (punta != null) Lapiz(g, punta.X, punta.Y, ve * 1.3); else Flecha(g, cx + cw * 0.88, cy + ch * 0.8);
                            Herramienta(g, vx, vy, ve, 0);
                        }
                    }
                }
                if (ms >= PiTitulo)
                {
                    using (var ft = FntP("Consolas", 26, FontStyle.Bold))
                    {
                        string tx = "the_p.AI.nter"; int nc = (int)Math.Min((double)tx.Length, (ms - PiTitulo) * 0.03); string s2 = tx.Substring(0, nc);
                        using (var b = new SolidBrush(C(0, 60, 80))) g.DrawString(s2, ft, b, 26, 94);
                        g.DrawString(s2, ft, Brushes.White, 24, 92);
                    }
                }
                if (ms >= PiSub) using (var f = FntP("Consolas", 10)) PiTexto(g, "Z-779  ·  Hadal Blacksite", PiSub, ms, 0.05, f, C(210, 245, 245), 26, 134);
                if (ms >= PiFrase) using (var f = FntP("Consolas", 11, FontStyle.Bold)) PiTexto(g, "¡Vámonos, pequeño ordenador!", PiFrase, ms, 0.035, f, C(255, 214, 120), 26, 172);
                int resta = PiFin - ms;
                if (resta < 700) using (var br = new SolidBrush(Color.FromArgb((int)(255 * Math.Max(0.0, Math.Min(1.0, 1.0 - resta / 700.0))), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (piT0 == 0) { piT0 = Environment.TickCount; MusicaOn(); Sonido("arranque"); }
                int ms = Environment.TickCount - piT0;
                if (ms >= PiAbre && piBandera.Add("abre")) Sonido("blip");
                if (ms >= PiCara && piBandera.Add("cara")) Reset().Saludado = Hablar("intro", false);
                foreach (var d in piDib) if (ms >= d.T0 && piBandera.Add("d" + d.N)) Sonido("garabato");
                if (ms >= PiGuino && piBandera.Add("guino")) Sonido("blip");
                if (piSaltar || ms >= PiFin) { if (P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1; }
            };
            P.IntroOverlay(2000, pintar, alTick, msg);
            P.IClic = () => { piSaltar = true; };
            P.IOv.Cursor = Cursors.Hand;
            return true;
        }

        public override void Llegar(string prev)
        {
            var e = Reset();
            if (App.Aj.Intros && !App.Aj.Epilepsia && Intro(P.MensajeEntrada(prev))) return;
            // la intro es a pantalla completa (fuera del port): su voz de bienvenida sale aquí; si no, el saludo de siempre
            e.Saludado = Hablar("hola", false);
            if (!e.Saludado) Decir(P.MensajeEntrada(prev));
        }

        // ================= música y voces =================
        void MusicaOn()
        {
            musica.On();
        }
        static void MusicaOff() { musica.Off(); }
        static void VozOff() { if (vozMp != null) { try { vozMp.Stop(); vozMp.Close(); } catch { } vozMp = null; } vozHasta = 0; }
        static Dictionary<string, List<Voz>> Voces()
        {
            if (voces != null) return voces;
            voces = new Dictionary<string, List<Voz>>();
            var f = App.Ruta(@"skins\painter\voces.txt");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    if (l.Trim().Length == 0 || l.StartsWith("#")) continue;
                    var pz = l.Split(new[] { '|' }, 4); if (pz.Length < 4) continue;
                    if (!voces.ContainsKey(pz[0])) voces[pz[0]] = new List<Voz>();
                    voces[pz[0]].Add(new Voz { A = pz[1], Ms = int.Parse(pz[2]), T = pz[3] });
                }
            return voces;
        }
        // dice una frase suya del juego; false si no hay de ese tipo, no hay sonido o ya está hablando
        bool Hablar(string cat, bool fijo)
        {
            if (!App.Aj.Sonido || VozSuena) return false;
            var v = Voces(); if (!v.ContainsKey(cat)) return false;
            var x = v[cat][Rnd.Next(v[cat].Count)];
            try
            {
                VozOff();
                var mp = new System.Windows.Media.MediaPlayer();
                mp.Open(new Uri(App.Ruta(@"skins\painter\voces\" + x.A))); mp.Volume = Math.Min(1.0, Volumen * 1.3); mp.Play();
                vozMp = mp; vozHasta = Ahora + x.Ms + 250;
            }
            catch { return false; }
            if (!P.Transicion) { if (fijo) DecirFijo(x.T); else Decir(x.T); }
            return true;
        }
        string Az(string clave) { var l = K.L(clave); return l.Count == 0 ? "" : Azar(l); }

        // ================= su estado =================
        void CaraPon(string nombre, int ms, bool silencio = false)
        {
            var e = Reset(); int ahora = Ahora;
            e.Cara = nombre; e.CaraT = ahora; e.CaraHasta = ahora + ms;
            if (!silencio) Sonido("blip");
            Invalidar();
        }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            var e = Reset(); int ahora = Ahora;
            Sonido("blip"); e.Ult = ahora;
            if (MinaActiva) { Decir(Az("Perdon")); return; }
            double antes = e.Calor;
            e.Calor = Math.Min(100, e.Calor + CalorApp);
            if (e.Listo > ahora) { e.Listo = 0; e.Paisaje = 0; }
            e.Paisaje++; e.ElemT = ahora; e.Dib.Clear(); e.Borra = 0;
            if (e.Paisaje >= PaisajeN) { ListoPaisaje(); return; }
            if (e.Calor >= 100) { Minar(); return; }
            Sonido("garabato");
            if (antes < 70 && e.Calor >= 70) { Sonido("ventilador"); CaraPon("susto", 3500); if (!Hablar("calor", false)) Decir(Az("Calentando")); return; }
            if (e.Calor >= 70 && Rnd.Next(100) < 55) { Decir(Az("Calentando")); return; }
            if (Rnd.Next(100) < 30 && Hablar("app", false)) return;
            if (Rnd.Next(100) < 55) { Decir(Az(Elementos[e.Paisaje - 1])); return; }
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) { Sonido("error"); Decir($"No tienes {b.Nombre}. Te abro la web. *(dibuja un enlace roto)* Ahí dentro hay de todo. Menos paisajes bonitos."); }
        public override void NoEncontrada(BotonDef b) { Sonido("error"); CaraPon("mareo", 3500); Decir($"{b.Nombre} no está. *(se le cruzan los ojos)* Lo he buscado en toda la red del Blacksite. Hasta en las torretas. Nada."); }

        void Minar()
        {
            var e = pr; int ahora = Ahora;
            e.Mina = ahora + MinaMs; e.MinaIni = ahora; e.MinaDicho = false;
            e.Paisaje = 0; e.Calor = 100; e.Hex.Clear(); e.Dib.Clear(); e.Borra = 0;
            Sonido("error"); Sonido("ventilador");
            VozOff(); if (!Hablar("mina", true)) DecirFijo(Az("Minando"));
            Invalidar();
        }
        void ListoPaisaje()
        {
            var e = pr; int ahora = Ahora;
            e.Listo = ahora + ListoMs; e.Terminados++; e.Calor = 30;
            Sonido("listo");
            P.NuevoFlotante("★", 640, 120, C(255, 214, 90), 22, "Segoe UI Symbol"); P.NuevoFlotante("♥", 700, 150, C(255, 130, 190), 18, "Segoe UI Symbol");
            if (Rnd.Next(2) == 0 || !Hablar("listo", true)) DecirFijo(Az("PaisajeListo"));
        }
        public override void ClicActor(string id)
        {
            var e = Reset(); int ahora = Ahora;
            if (MinaActiva) { Decir(Az("Perdon")); return; }
            bool dormia = ahora - e.Ult > 75000; e.Ult = ahora;
            if (dormia) { CaraPon("sorpresa", 2200); Decir(Azar(K.Clic)); return; }
            if (ahora - e.Enfria < EnfriarEspera) { CaraPon(Azar(new[] { "risa", "curioso", "sorpresa", "enamorado" }), 1800, true); Decir(Azar(K.Clic)); return; }
            e.Enfria = ahora;
            if (e.Calor >= 70)
            {
                P.NuevoFlotante("-25°", 560, 70, C(120, 210, 230), 15, "Consolas"); e.Calor = Math.Max(0, e.Calor - Enfriar); Sonido("ventilador"); CaraPon("neutra", 3000);
                if (!Hablar("enfriar", false)) Decir(Az("Caliente")); return;
            }
            if (e.Calor >= 35)
            {
                P.NuevoFlotante("-25°", 560, 70, C(120, 210, 230), 15, "Consolas"); e.Calor = Math.Max(0, e.Calor - Enfriar); CaraPon("feliz", 3000);
                if (Rnd.Next(2) == 0 || !Hablar("enfriar", false)) Decir(Az("Enfriar")); return;
            }
            CaraPon(Azar(new[] { "risa", "guino", "contento", "enamorado", "curioso", "sorpresa" }), 2600);
            if (Rnd.Next(100) >= 45 || !Hablar("clic", false)) Decir(Azar(K.Clic));
        }
        public override void Idle(int r)
        {
            var e = pr;
            if (MinaActiva || VozSuena) { }
            else if (e != null && e.Calor >= 70) { CaraPon("susto", 3500); if (Rnd.Next(2) == 0 || !Hablar("calor", false)) Decir(Az("Calentando")); }
            else if (r < 32) { string cn = Azar(new[] { "feliz", "triste", "enfado", "neutra" }); CaraPon(cn, 4500); Decir(Az("Dibuja" + char.ToUpper(cn[0]) + cn.Substring(1))); }
            else if (e != null && e.Paisaje >= 1 && r < 56) Decir(Az("PaisajeIdle"));
            else if (r < 72) Decir(Az("Paisajes"));
            else { if (!Hablar("idle", false)) Decir(Azar(K.Idle)); }
        }

        // ================= Pr-Tick =================
        public override void Tick(int dt)
        {
            var e = Reset(); int ahora = Ahora;
            if (!App.Aj.Sonido) MusicaOff();
            else if (!musica.Activa) MusicaOn();
            else { musica.Factor = VozSuena ? 0.3 : 1.0; musica.Tick(); }   // baja cuando habla
            e.Ciclo++;
            if (!e.Saludado && !P.Ocupado) { e.Saludado = true; Hablar("hola", false); }
            if (ahora < e.Mina)
            {
                if (e.Ciclo % 2 == 0)
                {
                    var sb = new StringBuilder(); for (int i = 0; i < 14; i++) sb.Append("0123456789abcdef"[Rnd.Next(16)]);
                    e.Hex.Add(sb.ToString()); while (e.Hex.Count > 9) e.Hex.RemoveAt(0);
                }
                double q = (ahora - e.MinaIni) / (double)MinaMs;
                e.Calor = Math.Max(60, 100.0 - 40.0 * q);
                if (!e.MinaDicho && q >= 0.5) { e.MinaDicho = true; Sonido("minando"); if (!VozSuena) { if (!Hablar("perdon", true)) DecirFijo(Az("Perdon")); } }
            }
            else if (e.Mina != 0)
            {
                e.Mina = 0; e.Calor = 40; e.Hex.Clear();
                CaraPon("triste", 6000); if (!Hablar("minafin", true)) DecirFijo(Az("MinaFin"));
            }
            else e.Calor = Math.Max(0, e.Calor - CalorSola);
            if (ahora >= e.HumorHasta) { e.Humor = Azar(Humores); e.HumorHasta = ahora + 5000 + Rnd.Next(0, 6000); }
            if (e.Dib.Count > 0) { var ud = e.Dib[e.Dib.Count - 1]; if (!ud.Fin && ahora - ud.T0 >= DibujoMs) { ud.Fin = true; CaraPon(Azar(new[] { "contento", "orgulloso", "risa", "enamorado", "feliz" }), 1700, true); } }
            if (ahora >= e.Mina && e.Paisaje <= 0)
            {
                if (e.Borra != 0) { if (ahora - e.Borra >= 900) { e.Dib.Clear(); e.Borra = 0; e.DibProx = ahora + 1200; } }
                else if (ahora >= e.DibProx && !P.Ocupado && ahora - e.Ult < 75000) { if (e.Dib.Count >= 6) { e.Borra = ahora; Sonido("garabato"); } else NuevoDibujo(); }
            }
            if (e.Listo != 0 && ahora >= e.Listo) { e.Listo = 0; e.Paisaje = 0; e.DibProx = ahora + 1500; CaraPon("feliz", 4000); }
            if (P.Actores.TryGetValue("P", out var a))
            {
                double tem = 0;
                if (ahora < e.Mina) tem = 2.0; else if (e.Calor >= 60) tem = (e.Calor - 60) / 40.0 * 1.4;
                if (App.Aj.Epilepsia) tem = 0;
                a.OX = (float)(Math.Sin(ahora / 1700.0) * 1.2 + (Rnd.NextDouble() - 0.5) * tem);
                a.OY = (float)(Math.Sin(ahora / 1100.0) * 1.0 + (Rnd.NextDouble() - 0.5) * tem);
            }
            P.InvalidarEscena();
        }

        void NuevoDibujo()
        {
            var e = pr; int ahora = Ahora;
            var usados = e.Dib.Select(d => d.Hueco).ToList(); var libres = Enumerable.Range(0, 6).Where(i => !usados.Contains(i)).ToList();
            if (libres.Count == 0) return;
            var nombres = e.Dib.Select(d => d.N).ToList(); var opc = DibujosLista.Where(n => !nombres.Contains(n)).ToList();
            int hu = libres[Rnd.Next(libres.Count)]; string nom = opc[Rnd.Next(opc.Count)];
            e.Dib.Add(new Dib { N = nom, Hueco = hu, SX = Huecos[hu][0], SY = Huecos[hu][1], T0 = ahora });
            e.DibProx = ahora + DibujoMs + 4500 + Rnd.Next(0, 4000);
            Sonido("garabato");
            var gar = K.L("Garabato");
            if (Rnd.Next(100) < 22 && !VozSuena && gar.Count > 0) { try { Decir(string.Format(Azar(gar), NombresDib[nom])); } catch { Decir(Azar(gar)); } }
        }

        // ================= trazos a mano =================
        static PointF[] Garabato(double cx, double cy, double rx, double ry, int sem)
        {
            var rn = new Random(sem); int n = 46; var l = new PointF[n + 1];
            for (int i = 0; i <= n; i++)
            {
                double q = i / (double)n, an = q * 2.5 * 2 * Math.PI + 0.6;
                double f = 1.0 + 0.07 * Math.Sin(q * 9.0) - 0.15 * q + (rn.NextDouble() - 0.5) * 0.07;
                l[i] = new PointF((float)(cx + Math.Cos(an) * rx * f), (float)(cy + Math.Sin(an) * ry * f));
            }
            return l;
        }
        static PointF[] Curva(double x0, double y0, double x1, double y1, double x2, double y2, int sem)
        {
            var rn = new Random(sem); int n = 22; var l = new PointF[n + 1];
            for (int i = 0; i <= n; i++)
            {
                double q = i / (double)n, m = 1.0 - q;
                double px = m * m * x0 + 2 * m * q * x1 + q * q * x2 + (rn.NextDouble() - 0.5) * 0.012;
                double py = m * m * y0 + 2 * m * q * y1 + q * q * y2 + (rn.NextDouble() - 0.5) * 0.012;
                l[i] = new PointF((float)px, (float)py);
            }
            return l;
        }
        static PointF[] Recta(params double[][] pts) => pts.Select(q => new PointF((float)q[0], (float)q[1])).ToArray();
        static double[] P2(double a, double b) => new[] { a, b };
        static Color ColPal(int i) { var c = Paleta[i]; return Color.FromArgb(240, c[0], c[1], c[2]); }

        static List<Trazo> Garabatos(string nombre)
        {
            if (garabatos.TryGetValue(nombre, out var ya)) return ya;
            var t = new List<Trazo>();
            void T(PointF[] p, int c) => t.Add(new Trazo { P = p, C = c });
            switch (nombre)
            {
                case "sol":
                    T(Garabato(0.5, 0.5, 0.2, 0.2, 31), 5);
                    for (int i = 0; i < 8; i++) { double an = i * Math.PI / 4; T(Recta(P2(0.5 + Math.Cos(an) * 0.3, 0.5 + Math.Sin(an) * 0.3), P2(0.5 + Math.Cos(an) * 0.44, 0.5 + Math.Sin(an) * 0.44)), 4); }
                    break;
                case "flor":
                    T(Curva(0.5, 0.96, 0.47, 0.7, 0.5, 0.46, 32), 7);
                    T(Curva(0.49, 0.78, 0.66, 0.62, 0.74, 0.74, 33), 6);
                    for (int i = 0; i < 5; i++) { double an = i * 2 * Math.PI / 5 - 1.57; T(Garabato(0.5 + Math.Cos(an) * 0.15, 0.32 + Math.Sin(an) * 0.15, 0.09, 0.09, 40 + i), 11); }
                    T(Garabato(0.5, 0.32, 0.06, 0.06, 46), 5);
                    break;
                case "gato":
                    T(Garabato(0.5, 0.58, 0.3, 0.26, 50), 2);
                    T(Recta(P2(0.26, 0.42), P2(0.28, 0.14), P2(0.44, 0.34)), 2);
                    T(Recta(P2(0.56, 0.34), P2(0.72, 0.14), P2(0.74, 0.42)), 2);
                    T(Garabato(0.39, 0.54, 0.04, 0.05, 51), 0); T(Garabato(0.61, 0.54, 0.04, 0.05, 52), 0);
                    T(Recta(P2(0.46, 0.64), P2(0.5, 0.68), P2(0.54, 0.64)), 11);
                    foreach (var b in new[] { new[] { 0.12, 0.62, 0.36, 0.66 }, new[] { 0.12, 0.72, 0.36, 0.7 }, new[] { 0.88, 0.62, 0.64, 0.66 }, new[] { 0.88, 0.72, 0.64, 0.7 } })
                        T(Recta(P2(b[0], b[1]), P2(b[2], b[3])), 0);
                    break;
                case "estrella":
                    {
                        var pz = new List<double[]>(); for (int i = 0; i <= 10; i++) { double an = -1.5708 + i * Math.PI / 5, rr = i % 2 == 0 ? 0.44 : 0.18; pz.Add(P2(0.5 + Math.Cos(an) * rr, 0.54 + Math.Sin(an) * rr)); }
                        T(Recta(pz.ToArray()), 5); T(Garabato(0.5, 0.55, 0.06, 0.06, 53), 4);
                        break;
                    }
                case "corazon":
                    {
                        var pz = new List<double[]>();
                        for (int i = 0; i <= 40; i++)
                        {
                            double q = i / 40.0 * 2 * Math.PI, hx = 16 * Math.Pow(Math.Sin(q), 3), hy = 13 * Math.Cos(q) - 5 * Math.Cos(2 * q) - 2 * Math.Cos(3 * q) - Math.Cos(4 * q);
                            pz.Add(P2(0.5 + hx / 38.0, 0.47 - hy / 38.0));
                        }
                        T(Recta(pz.ToArray()), 3); T(Curva(0.32, 0.32, 0.36, 0.24, 0.42, 0.26, 54), 1);
                        break;
                    }
                case "pez":
                    T(Garabato(0.44, 0.5, 0.28, 0.17, 55), 8);
                    T(Recta(P2(0.7, 0.5), P2(0.92, 0.32), P2(0.9, 0.68), P2(0.7, 0.5)), 9);
                    T(Garabato(0.3, 0.46, 0.03, 0.03, 56), 0);
                    T(Curva(0.44, 0.38, 0.4, 0.5, 0.44, 0.62, 57), 9);
                    break;
                case "nube":
                    T(Garabato(0.32, 0.56, 0.16, 0.13, 58), 8); T(Garabato(0.52, 0.44, 0.18, 0.16, 59), 8); T(Garabato(0.7, 0.58, 0.15, 0.12, 60), 8);
                    foreach (var x in new[] { 0.36, 0.52, 0.68 }) T(Recta(P2(x, 0.78), P2(x - 0.03, 0.92)), 9);
                    break;
                case "arbol":
                    T(Recta(P2(0.45, 0.95), P2(0.46, 0.58)), 12); T(Recta(P2(0.55, 0.95), P2(0.54, 0.58)), 12);
                    T(Garabato(0.5, 0.38, 0.3, 0.26, 61), 7);
                    T(Garabato(0.38, 0.32, 0.04, 0.04, 62), 3); T(Garabato(0.62, 0.42, 0.04, 0.04, 63), 3);
                    break;
                case "casa":
                    T(Recta(P2(0.18, 0.5), P2(0.18, 0.92), P2(0.82, 0.92), P2(0.82, 0.5), P2(0.18, 0.5)), 13);
                    T(Recta(P2(0.1, 0.52), P2(0.5, 0.14), P2(0.9, 0.52)), 3);
                    T(Recta(P2(0.42, 0.92), P2(0.42, 0.68), P2(0.58, 0.68), P2(0.58, 0.92)), 12);
                    T(Recta(P2(0.26, 0.6), P2(0.36, 0.6), P2(0.36, 0.7), P2(0.26, 0.7), P2(0.26, 0.6)), 9);
                    break;
            }
            garabatos[nombre] = t; return t;
        }
        static List<Trazo> DibujoCache(Dib d, float lw, float lh)
        {
            if (d.Cache != null && d.CW == lw && d.CH == lh) return d.Cache;
            double tam = d.Tam > 0 ? d.Tam : 0.46, lado = lh * tam, ox = lw * d.SX, oy = lh * d.SY;
            var lista = new List<Trazo>();
            foreach (var tr in Garabatos(d.N))
                lista.Add(new Trazo { C = tr.C, P = tr.P.Select(p => new PointF((float)(ox + p.X * lado), (float)(oy + p.Y * lado))).ToArray() });
            d.Cache = lista; d.CW = lw; d.CH = lh; return lista;
        }
        // dibuja un garabato hasta donde va (prog 0-1); mientras dibuja devuelve la punta del lápiz y el color
        static Punta DibujarDibujo(Graphics g, Dib d, float lx, float ly, float lw, float lh, double prog)
        {
            var cache = DibujoCache(d, lw, lh);
            int total = cache.Sum(s => s.P.Length);
            int limite = (int)Math.Ceiling(total * Math.Max(0, Math.Min(1, prog)));
            double tam = d.Tam > 0 ? d.Tam : 0.46; float gros = (float)Math.Max(1.4, lh * tam * 0.04);
            var st = g.Save(); g.TranslateTransform(lx, ly);
            Punta res = null;
            foreach (var s in cache)
            {
                if (limite < 2) break;
                int n = Math.Min(s.P.Length, limite); limite -= s.P.Length;
                var pts = n == s.P.Length ? s.P : s.P.Take(n).ToArray();
                using (var pen = new Pen(ColPal(s.C), gros) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(pen, pts);
                res = new Punta { X = lx + pts[n - 1].X, Y = ly + pts[n - 1].Y, C = s.C };
            }
            g.Restore(st);
            return prog < 1.0 ? res : null;
        }

        // ================= lápiz, flecha, goma =================
        static void Lapiz(Graphics g, double x, double y, double esc)
        {
            var st = g.Save();
            g.TranslateTransform((float)x, (float)y); g.RotateTransform(-50); g.ScaleTransform((float)esc, (float)esc);
            using (var b = new SolidBrush(C(70, 0, 0, 0))) g.FillRectangle(b, 7, 1, 18, 6);
            using (var b = new SolidBrush(C(240, 214, 170))) g.FillPolygon(b, new[] { new PointF(0, 0), new PointF(6, -3), new PointF(6, 3) });
            using (var b = new SolidBrush(C(30, 30, 36))) g.FillPolygon(b, new[] { new PointF(0, 0), new PointF(2.2f, -1.1f), new PointF(2.2f, 1.1f) });
            using (var b = new SolidBrush(C(255, 196, 60))) g.FillRectangle(b, 6, -3, 15, 6);
            using (var b = new SolidBrush(C(170, 170, 180))) g.FillRectangle(b, 21, -3, 2.5f, 6);
            using (var b = new SolidBrush(C(240, 140, 170))) g.FillRectangle(b, 23.5f, -3, 4, 6);
            using (var p = new Pen(C(40, 34, 30), 0.8f)) g.DrawRectangle(p, 6, -3, 21.5f, 6);
            g.Restore(st);
        }
        static void Flecha(Graphics g, double x, double y)
        {
            float fx = (float)x, fy = (float)y;
            var pt = new[] { new PointF(fx, fy), new PointF(fx, fy + 13), new PointF(fx + 3.5f, fy + 10), new PointF(fx + 6, fy + 15), new PointF(fx + 8, fy + 14), new PointF(fx + 5.5f, fy + 9), new PointF(fx + 10, fy + 9) };
            g.FillPolygon(Brushes.White, pt); using (var p = new Pen(C(20, 20, 28), 1)) g.DrawPolygon(p, pt);
        }
        static void Goma(Graphics g, double x, double y, double esc)
        {
            var st = g.Save();
            g.TranslateTransform((float)x, (float)y); g.RotateTransform(-30); g.ScaleTransform((float)esc, (float)esc);
            using (var b = new SolidBrush(C(240, 140, 170))) g.FillRectangle(b, -6, -4, 12, 8);
            using (var b = new SolidBrush(C(120, 160, 230))) g.FillRectangle(b, 2, -4, 6, 8);
            using (var p = new Pen(C(40, 34, 50), 0.8f)) g.DrawRectangle(p, -6, -4, 14, 8);
            g.Restore(st);
        }
        static void Bisel(Graphics g, double x, double y, double ancho, double alto, bool hundido)
        {
            var a = hundido ? C(128, 128, 128) : C(255, 255, 255); var b = hundido ? C(255, 255, 255) : C(128, 128, 128);
            float fx = (float)x, fy = (float)y, fw = (float)ancho, fh = (float)alto;
            using (var pa = new Pen(a, 1)) using (var pb = new Pen(b, 1))
            {
                g.DrawLine(pa, fx, fy, fx + fw, fy); g.DrawLine(pa, fx, fy, fx, fy + fh);
                g.DrawLine(pb, fx, fy + fh, fx + fw, fy + fh); g.DrawLine(pb, fx + fw, fy, fx + fw, fy + fh);
            }
        }
        static void Herramienta(Graphics g, double wx, double wy, double es, int t)
        {
            int col = t % 2, fil = t / 2;
            double hx = wx + (4 + col * 11) * es, hy = wy + (27 + fil * 11) * es, hl = 11 * es;
            using (var b = new SolidBrush(C(120, 255, 255, 255))) g.FillRectangle(b, (float)hx, (float)hy, (float)hl, (float)hl);
            Bisel(g, hx, hy, hl, hl, true);
        }

        // ================= el paisaje =================
        static PointF Pf(double x, double y) => new PointF((float)x, (float)y);
        static void DibujarPaisaje(Graphics g, int n, float x, float y, float ancho, float alto)
        {
            if (n < 1) return;
            using (var ln = new Pen(C(200, 30, 30, 40), Math.Max(1f, ancho * 0.012f)))
            {
                Degradado(g, x, y, ancho, alto, C(120, 190, 245), C(214, 236, 252), 90);
                if (n >= 2)
                {
                    using (var b = new SolidBrush(C(255, 214, 70))) g.FillEllipse(b, x + 0.68f * ancho, y + 0.10f * alto, 0.20f * ancho, 0.20f * alto);
                    g.DrawEllipse(ln, x + 0.68f * ancho, y + 0.10f * alto, 0.20f * ancho, 0.20f * alto);
                    for (int r = 0; r < 8; r++)
                    {
                        double an = r * Math.PI / 4, cx = x + 0.78 * ancho, cy = y + 0.20 * alto;
                        g.DrawLine(ln, (float)(cx + Math.Cos(an) * 0.13 * ancho), (float)(cy + Math.Sin(an) * 0.13 * alto), (float)(cx + Math.Cos(an) * 0.19 * ancho), (float)(cy + Math.Sin(an) * 0.19 * alto));
                    }
                }
                if (n >= 3)
                {
                    var col = new[] { Pf(x, y + 0.78 * alto), Pf(x + 0.25 * ancho, y + 0.60 * alto), Pf(x + 0.55 * ancho, y + 0.76 * alto), Pf(x + 0.80 * ancho, y + 0.58 * alto), Pf(x + ancho, y + 0.74 * alto), Pf(x + ancho, y + alto), Pf(x, y + alto) };
                    using (var b = new SolidBrush(C(96, 176, 92))) g.FillPolygon(b, col);
                    g.DrawPolygon(ln, col);
                    using (var b = new SolidBrush(C(64, 146, 78))) g.FillEllipse(b, x - 0.15f * ancho, y + 0.82f * alto, 0.75f * ancho, 0.50f * alto);
                }
                if (n >= 5)
                {
                    var rio = new[] { Pf(x + 0.56 * ancho, y + 0.76 * alto), Pf(x + 0.64 * ancho, y + 0.76 * alto), Pf(x + 0.58 * ancho, y + 0.88 * alto), Pf(x + 0.84 * ancho, y + alto), Pf(x + 0.50 * ancho, y + alto), Pf(x + 0.50 * ancho, y + 0.90 * alto) };
                    using (var b = new SolidBrush(C(70, 140, 232))) g.FillPolygon(b, rio);
                    g.DrawPolygon(ln, rio);
                }
                if (n >= 4)
                {
                    using (var b = new SolidBrush(C(122, 82, 50))) g.FillRectangle(b, x + 0.20f * ancho, y + 0.56f * alto, 0.05f * ancho, 0.22f * alto);
                    using (var b = new SolidBrush(C(40, 122, 60))) g.FillEllipse(b, x + 0.12f * ancho, y + 0.34f * alto, 0.21f * ancho, 0.30f * alto);
                    g.DrawEllipse(ln, x + 0.12f * ancho, y + 0.34f * alto, 0.21f * ancho, 0.30f * alto);
                }
                if (n >= 6)
                {
                    using (var b = new SolidBrush(C(214, 126, 84))) g.FillRectangle(b, x + 0.70f * ancho, y + 0.60f * alto, 0.17f * ancho, 0.14f * alto);
                    g.DrawRectangle(ln, x + 0.70f * ancho, y + 0.60f * alto, 0.17f * ancho, 0.14f * alto);
                    var tj = new[] { Pf(x + 0.68 * ancho, y + 0.60 * alto), Pf(x + 0.785 * ancho, y + 0.50 * alto), Pf(x + 0.89 * ancho, y + 0.60 * alto) };
                    using (var b = new SolidBrush(C(176, 62, 52))) g.FillPolygon(b, tj);
                    g.DrawPolygon(ln, tj);
                    g.DrawLine(ln, x + 0.36f * ancho, y + 0.22f * alto, x + 0.40f * ancho, y + 0.18f * alto); g.DrawLine(ln, x + 0.40f * ancho, y + 0.18f * alto, x + 0.44f * ancho, y + 0.22f * alto);
                    g.DrawLine(ln, x + 0.48f * ancho, y + 0.14f * alto, x + 0.51f * ancho, y + 0.11f * alto); g.DrawLine(ln, x + 0.51f * ancho, y + 0.11f * alto, x + 0.54f * ancho, y + 0.14f * alto);
                    using (var f = FntP("Consolas", 5.5)) using (var b = new SolidBrush(C(200, 30, 30, 40))) g.DrawString("Z-779", f, b, x + 0.06f * ancho, y + 0.88f * alto);
                }
            }
        }

        // ================= su cara viva =================
        static double Jit(Random rn, double m) => (rn.NextDouble() - 0.5) * 2 * m;
        static void GE(Graphics g, Pen pen, double cx, double cy, double rx, double ry, int sem, double vueltas)
        {
            var rn = new Random(sem); int n = (int)(20 * vueltas); var pts = new PointF[n + 1];
            double a0 = rn.NextDouble() * 6.28, jj = Math.Max(rx, ry) * 0.16;
            for (int i = 0; i <= n; i++)
            {
                double an = a0 + i / 20.0 * 6.2832, f = 1.0 + 0.12 * Math.Sin(i * 0.8 + sem) - 0.08 * i / n;
                double jx = Jit(rn, jj), jy = Jit(rn, jj);
                pts[i] = Pf(cx + Math.Cos(an) * rx * f + jx, cy + Math.Sin(an) * ry * f + jy);
            }
            g.DrawCurve(pen, pts, 0.5f);
        }
        static void GL(Graphics g, Pen pen, double[][] lista, int sem, double jj)
        {
            var rn = new Random(sem); var pl = new List<PointF>();
            for (int s = 0; s < lista.Length - 1; s++)
            {
                var p0 = lista[s]; var p1 = lista[s + 1];
                for (int i = 0; i < 4; i++) { double q = i / 4.0; double jx = Jit(rn, jj), jy = Jit(rn, jj); pl.Add(Pf(p0[0] + (p1[0] - p0[0]) * q + jx, p0[1] + (p1[1] - p0[1]) * q + jy)); }
            }
            var ul = lista[lista.Length - 1]; { double jx = Jit(rn, jj), jy = Jit(rn, jj); pl.Add(Pf(ul[0] + jx, ul[1] + jy)); }
            g.DrawCurve(pen, pl.ToArray(), 0.5f);
        }
        static void GArco(Graphics g, Pen pen, double cx, double cy, double rx, double ry, double a0, double a1, int sem, double jj)
        {
            var lista = new double[7][];
            for (int i = 0; i <= 6; i++) { double an = (a0 + (a1 - a0) * i / 6.0) * Math.PI / 180; lista[i] = P2(cx + Math.Cos(an) * rx, cy + Math.Sin(an) * ry); }
            GL(g, pen, lista, sem, jj);
        }
        static void GBlob(Graphics g, Brush br, double cx, double cy, double rx, double ry, int sem)
        {
            var rn = new Random(sem); var pts = new PointF[10];
            for (int i = 0; i < 10; i++) { double an = i / 10.0 * 6.2832, f = 0.8 + rn.NextDouble() * 0.35; pts[i] = Pf(cx + Math.Cos(an) * rx * f, cy + Math.Sin(an) * ry * f); }
            g.FillClosedCurve(br, pts, FillMode.Winding, 0.5f);
        }
        static bool En(string v, params string[] l) => l.Contains(v);

        static void CaraViva(Graphics g, string expr, double x, double y, double ancho, double alto, double[] mira, double habla, bool cierra)
        {
            if (!Expresiones.TryGetValue(expr, out var def)) def = Expresiones["feliz"];
            string ojos = def[0], cejas = def[1], boca = def[2], extra = def[3];
            int t = Ahora;
            double u = Math.Min(ancho, alto * 1.3), hh = u / 1.3;
            double ox = x + (ancho - u) / 2, oy = y + (alto - hh) / 2;
            int sb = ((expr.GetHashCode() & 0x7fffffff) % 10000) + (t / 170 % 3) * 977;
            var tinta = C(18, 16, 24);
            using (var pen = new Pen(tinta, (float)Math.Max(1.5, u * 0.04)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var pen2 = new Pen(C(170, 18, 16, 24), (float)Math.Max(1.0, u * 0.02)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var neg = new SolidBrush(tinta)) using (var bla = new SolidBrush(Color.White))
            using (var fBo = new SolidBrush(C(120, 30, 50))) using (var fRo = new SolidBrush(C(245, 110, 150)))
            {
                double jj = u * 0.012, dx = 0, dy = 0;
                if (mira != null) { dx = mira[0]; dy = mira[1]; }
                if (ojos == "arriba") { ojos = "abiertos"; dx = 0.45; dy = -0.9; }
                if (cierra && En(ojos, "abiertos", "grandes", "pequenos", "medio")) ojos = "cerrados";
                double rx = u * 0.11, ry = hh * 0.19, ey = oy + hh * 0.4;
                var ex = new[] { ox + u * 0.32 + ((sb % 5) - 2) * 0.4, ox + u * 0.68 };
                for (int k = 0; k < 2; k++)
                {
                    double cx = ex[k]; string tipo = ojos; int sk = sb + k * 53;
                    if (ojos == "guino") tipo = k == 0 ? "abiertos" : "pillo";
                    if (En(tipo, "abiertos", "grandes", "pequenos", "medio"))
                    {
                        double f = tipo == "grandes" ? 1.22 : tipo == "pequenos" ? 0.85 : 1.0;
                        double ew = rx * f * (1 + k * 0.06), eh = ry * f;
                        GE(g, pen, cx, ey, ew, eh, sk, 2.2);
                        GE(g, pen2, cx, ey, ew * 0.95, eh * 0.95, sk + 7, 1.0);
                        double pf = tipo == "grandes" ? 0.38 : tipo == "pequenos" ? 0.25 : 0.5, pr0 = ew * pf;
                        double pdy = tipo == "medio" ? 0.55 : dy;
                        double px = cx + dx * (ew - pr0) * 0.7, py = ey + pdy * (eh - pr0) * 0.7;
                        GBlob(g, neg, px, py, pr0, pr0 * 1.15, sk + 3);
                        if (tipo == "medio")
                        {
                            GL(g, pen, new[] { P2(cx - ew * 1.1, ey - eh * 0.05), P2(cx + ew * 1.1, ey + eh * 0.05) }, sk + 9, jj);
                            GL(g, pen2, new[] { P2(cx - ew * 0.7, ey - eh * 0.5), P2(cx - ew * 0.2, ey - eh * 0.15), P2(cx + ew * 0.2, ey - eh * 0.7), P2(cx + ew * 0.7, ey - eh * 0.2) }, sk + 11, jj);
                        }
                    }
                    else if (tipo == "felices") GArco(g, pen, cx, ey + ry * 0.35, rx, ry * 0.9, 195, 345, sk, jj);
                    else if (tipo == "cerrados") GArco(g, pen, cx, ey - ry * 0.35, rx, ry * 0.7, 15, 165, sk, jj);
                    else if (tipo == "pillo") GL(g, pen, new[] { P2(cx + rx * 0.9, ey - ry * 0.7), P2(cx - rx * 0.8, ey), P2(cx + rx * 0.9, ey + ry * 0.7) }, sk, jj);
                    else if (tipo == "espiral")
                    {
                        var lista = new double[18][]; double gi = t / 160.0 * (k == 0 ? 1 : -1);
                        for (int i = 0; i < 18; i++) { double an = gi + i * 0.75, rr = i / 17.0; lista[i] = P2(cx + Math.Cos(an) * rx * rr, ey + Math.Sin(an) * ry * rr); }
                        GL(g, pen2, lista, sk, jj * 0.6);
                    }
                    else if (tipo == "corazon")
                    {
                        double lat = 1.05 + 0.12 * Math.Abs(Math.Sin(t / 220.0));
                        var pts = new PointF[20];
                        for (int i = 0; i < 20; i++)
                        {
                            double q = i / 20.0 * 2 * Math.PI, hx = 16 * Math.Pow(Math.Sin(q), 3), hy = 13 * Math.Cos(q) - 5 * Math.Cos(2 * q) - 2 * Math.Cos(3 * q) - Math.Cos(4 * q);
                            pts[i] = Pf(cx + hx / 16.0 * rx * lat, ey - hy / 16.0 * ry * lat);
                        }
                        g.FillPolygon(fRo, pts); g.DrawPolygon(pen2, pts);
                    }
                }
                // cejas
                double by = ey - ry * 1.5;
                if (cejas == "enfado")
                {
                    GL(g, pen, new[] { P2(ex[0] - rx, by - ry * 0.15), P2(ex[0] + rx * 0.9, by + ry * 0.45) }, sb + 21, jj);
                    GL(g, pen, new[] { P2(ex[1] + rx, by - ry * 0.15), P2(ex[1] - rx * 0.9, by + ry * 0.45) }, sb + 22, jj);
                }
                else if (cejas == "tristes")
                {
                    GL(g, pen, new[] { P2(ex[0] - rx, by + ry * 0.35), P2(ex[0] + rx * 0.9, by - ry * 0.2) }, sb + 23, jj);
                    GL(g, pen, new[] { P2(ex[1] + rx, by + ry * 0.35), P2(ex[1] - rx * 0.9, by - ry * 0.2) }, sb + 24, jj);
                }
                else if (cejas == "alzadas") { int kk = 0; foreach (var cx in ex) { GArco(g, pen, cx, by + ry * 0.2, rx * 0.9, ry * 0.5, 200, 340, sb + 25 + kk, jj); kk++; } }
                else if (cejas == "alzada")
                {
                    GArco(g, pen, ex[0], by + ry * 0.1, rx * 0.9, ry * 0.5, 200, 340, sb + 27, jj);
                    GL(g, pen, new[] { P2(ex[1] - rx * 0.85, by + ry * 0.2), P2(ex[1] + rx * 0.85, by + ry * 0.25) }, sb + 28, jj);
                }
                // boca
                double mx = ox + u * 0.5, my = oy + hh * 0.78, mw = u * 0.21;
                if (habla > 0.05 && En(boca, "sonrisa", "gran", "recta", "triste", "ondulada", "gato", "lado", "lengua"))
                {
                    double ma = hh * (0.03 + 0.08 * habla), mww = mw * (0.55 + 0.2 * habla);
                    GBlob(g, fBo, mx, my, mww, ma, sb + 31); GE(g, pen, mx, my, mww, ma, sb + 32, 1.3);
                }
                else
                {
                    switch (boca)
                    {
                        case "sonrisa":
                            GArco(g, pen, mx, my - hh * 0.1, mw, hh * 0.14, 15, 165, sb + 33, jj); GArco(g, pen2, mx + 1, my - hh * 0.09, mw * 0.95, hh * 0.13, 20, 160, sb + 34, jj); break;
                        case "gran": case "risa":
                            {
                                double fx = boca == "risa" ? 1.25 : 1.05, fy = boca == "risa" ? 0.15 : 0.11;
                                GBlob(g, fBo, mx, my - hh * 0.02, mw * fx, hh * fy, sb + 35);
                                GBlob(g, fRo, mx + mw * 0.15, my + hh * fy * 0.45, mw * 0.45, hh * fy * 0.4, sb + 36);
                                GArco(g, pen, mx, my - hh * 0.07, mw * fx * 1.02, hh * fy * 1.5, 5, 175, sb + 37, jj);
                                GL(g, pen, new[] { P2(mx - mw * fx, my - hh * 0.06), P2(mx + mw * fx, my - hh * 0.08) }, sb + 38, jj);
                                break;
                            }
                        case "o": { double s = hh * (0.07 + 0.012 * Math.Sin(t / 300.0)); GBlob(g, fBo, mx, my, s * 0.8, s, sb + 39); GE(g, pen, mx, my, s * 0.85, s * 1.05, sb + 40, 1.6); break; }
                        case "recta": GL(g, pen, new[] { P2(mx - mw * 0.7, my), P2(mx + mw * 0.7, my + hh * 0.02) }, sb + 41, jj); break;
                        case "lado": GL(g, pen, new[] { P2(mx - mw * 0.1, my + hh * 0.03), P2(mx + mw * 0.45, my), P2(mx + mw * 0.85, my - hh * 0.05) }, sb + 42, jj); break;
                        case "triste": GArco(g, pen, mx, my + hh * 0.1, mw * 0.85, hh * 0.12, 200, 340, sb + 43, jj); break;
                        case "ondulada":
                            {
                                var lista = new double[7][];
                                for (int i = 0; i <= 6; i++) lista[i] = P2(mx - mw + i * mw / 3.0, my + (i % 2 != 0 ? -1 : 1) * hh * 0.035);
                                GL(g, pen, lista, sb + 44, jj * 0.6); break;
                            }
                        case "gato":
                            GArco(g, pen, mx - mw * 0.25, my - hh * 0.02, mw * 0.25, hh * 0.07, 0, 180, sb + 45, jj); GArco(g, pen, mx + mw * 0.25, my - hh * 0.02, mw * 0.25, hh * 0.07, 0, 180, sb + 46, jj); break;
                        case "lengua":
                            GBlob(g, fRo, mx + mw * 0.4, my + hh * 0.04, mw * 0.25, hh * 0.07, sb + 47);
                            GE(g, pen2, mx + mw * 0.4, my + hh * 0.04, mw * 0.25, hh * 0.07, sb + 48, 1.0);
                            GArco(g, pen, mx, my - hh * 0.1, mw, hh * 0.14, 15, 165, sb + 49, jj); break;
                        case "dientes":
                            g.FillRectangle(bla, (float)(mx - mw), (float)(my - hh * 0.065), (float)(2 * mw), (float)(hh * 0.13));
                            GL(g, pen, new[] { P2(mx - mw, my - hh * 0.065), P2(mx + mw, my - hh * 0.07), P2(mx + mw, my + hh * 0.065), P2(mx - mw, my + hh * 0.065), P2(mx - mw, my - hh * 0.065) }, sb + 50, jj);
                            GL(g, pen2, new[] { P2(mx - mw, my), P2(mx + mw, my) }, sb + 51, jj);
                            foreach (var q in new[] { -0.5, 0, 0.5 }) GL(g, pen2, new[] { P2(mx + q * mw, my - hh * 0.06), P2(mx + q * mw, my + hh * 0.06) }, sb + 52 + (int)(q * 4), jj * 0.5);
                            break;
                        case "silbar": GBlob(g, fBo, mx + mw * 0.3, my, hh * 0.04, hh * 0.045, sb + 55); GE(g, pen, mx + mw * 0.3, my, hh * 0.045, hh * 0.05, sb + 56, 1.4); break;
                    }
                }
                // extras
                double fs = Math.Max(5.0, hh * 0.17);
                switch (extra)
                {
                    case "rubor":
                        using (var rb = new Pen(C(150, 245, 100, 140), (float)(u * 0.015)))
                        { int kk = 0; foreach (var cx in ex) { for (int i = 0; i < 3; i++) GL(g, rb, new[] { P2(cx - rx * 0.7 + i * rx * 0.45, ey + ry * 1.5), P2(cx - rx * 0.45 + i * rx * 0.45, ey + ry * 1.1) }, sb + 60 + kk * 5 + i, jj * 0.4); kk++; } }
                        break;
                    case "gota":
                        { double gy = (t / 25.0) % (hh * 0.3); using (var gb = new SolidBrush(C(90, 160, 240))) GBlob(g, gb, ox + u * 0.87, oy + hh * 0.15 + gy, u * 0.025, hh * 0.05, sb + 70); break; }
                    case "lagrimas":
                        using (var gb = new SolidBrush(C(90, 160, 240))) foreach (var cx in ex) { double gy = ((t / 14.0) + cx) % (hh * 0.42); GBlob(g, gb, cx, ey + ry * 0.8 + gy, u * 0.02, hh * 0.035, sb + 71); }
                        break;
                    case "zzz":
                        for (int i = 0; i < 3; i++)
                        {
                            double fa = ((t / 1300.0) + i / 3.0) % 1.0;
                            using (var f = FntP("Comic Sans MS", fs * 0.5 + fa * fs * 0.4, FontStyle.Bold)) using (var b = new SolidBrush(C((int)(230 * (1 - fa)), 18, 16, 24)))
                                g.DrawString("z", f, b, (float)(ox + u * 0.78 + fa * u * 0.1), (float)(oy + hh * 0.3 - fa * hh * 0.35));
                        }
                        break;
                    case "interrogacion": using (var f = FntP("Comic Sans MS", fs * 0.9, FontStyle.Bold)) g.DrawString("?", f, neg, (float)(ox + u * 0.84), (float)(oy - hh * 0.05 + Math.Sin(t / 400.0) * 2)); break;
                    case "exclamacion": using (var f = FntP("Comic Sans MS", fs * 0.9, FontStyle.Bold)) using (var b = new SolidBrush(C(220, 40, 40))) g.DrawString("!", f, b, (float)(ox + u * 0.86), (float)(oy - hh * 0.07)); break;
                    case "notas":
                        for (int i = 0; i < 2; i++)
                        {
                            double fa = ((t / 1500.0) + i / 2.0) % 1.0;
                            using (var f = FntP("Segoe UI Symbol", fs * 0.65)) using (var b = new SolidBrush(C((int)(230 * (1 - fa)), 18, 16, 24)))
                                g.DrawString("♪", f, b, (float)(ox + u * 0.66 + fa * u * 0.2), (float)(oy + hh * 0.62 - fa * hh * 0.5));
                        }
                        break;
                    case "vapor":
                        using (var vp = new Pen(C(200, 200, 60, 40), (float)(u * 0.018)))
                            for (int i = 0; i < 3; i++)
                            {
                                var lista = new double[5][];
                                for (int j2 = 0; j2 < 5; j2++) lista[j2] = P2(ox + u * (0.3 + 0.2 * i) + Math.Sin(j2 * 1.4 + t / 120.0) * u * 0.025, oy + hh * 0.12 - j2 * hh * 0.03);
                                GL(g, vp, lista, sb + 80 + i, jj * 0.3);
                            }
                        break;
                    case "brillos":
                        foreach (var b in new[] { new[] { 0.1, 0.15, 0 }, new[] { 0.9, 0.2, 1.7 }, new[] { 0.86, 0.75, 3.1 } })
                        {
                            int a2 = (int)(140 + 110 * Math.Abs(Math.Sin(t / 400.0 + b[2])));
                            using (var f = FntP("Segoe UI Symbol", fs * 0.55)) using (var br = new SolidBrush(C(a2, 230, 170, 0)))
                                g.DrawString("✦", f, br, (float)(ox + u * b[0] - fs * 0.3), (float)(oy + hh * b[1] - fs * 0.3));
                        }
                        break;
                }
            }
        }
        // los dibujos de cara hechos a mano (skins\painter\caras\<expresión>.png); un lienzo en blanco no cuenta
        static Image CaraImg(string nombre)
        {
            if (carasImg.TryGetValue(nombre, out var ya)) return ya;
            var img = Img(@"skins\painter\caras\" + nombre + ".png");
            if (img != null)
            {
                bool vacio = true;
                using (var bm = new Bitmap(img))
                    for (int yy = 0; yy < bm.Height && vacio; yy += 5)
                        for (int xx = 0; xx < bm.Width; xx += 5) { var px = bm.GetPixel(xx, yy); if (px.A > 30 && (px.R < 235 || px.G < 235 || px.B < 235)) { vacio = false; break; } }
                if (vacio) { img.Dispose(); img = null; }
            }
            carasImg[nombre] = img; return img;
        }
        static void PintarCara(Graphics g, string nombre, double x, double y, double ancho, double alto, double prog, double[] mira, double habla, bool cierra)
        {
            g.SetClip(new RectangleF((float)x, (float)y, (float)ancho, (float)alto));
            using (var b = new SolidBrush(C(252, 251, 247))) g.FillRectangle(b, (float)x, (float)y, (float)ancho, (float)alto);
            using (var pp = new Pen(C(16, 120, 110, 90), 1)) for (double yy = y + 1; yy < y + alto; yy += 3) g.DrawLine(pp, (float)x, (float)yy, (float)(x + ancho), (float)yy);
            double esc = 0.82 + 0.18 * Math.Min(1.0, Math.Max(0.0, prog));
            var st = g.Save();
            double cxm = x + ancho / 2, cym = y + alto / 2;
            g.TranslateTransform((float)cxm, (float)cym); g.ScaleTransform((float)esc, (float)esc); g.TranslateTransform((float)-cxm, (float)-cym);
            Image img = null;
            if (habla > 0.5) img = CaraImg(nombre + "_habla");
            if (img == null && cierra) img = CaraImg(nombre + "_parpadeo");
            if (img == null) img = CaraImg(nombre);
            if (img != null)
            {
                double e2 = Math.Min(ancho / img.Width, alto / img.Height), iw = img.Width * e2, ih = img.Height * e2;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(img, (float)(x + (ancho - iw) / 2), (float)(y + (alto - ih) / 2), (float)iw, (float)ih);
            }
            else CaraViva(g, nombre, x, y, ancho, alto, mira, habla, cierra);
            g.Restore(st);
            g.ResetClip();
        }

        // ================= el panel =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            Reset();
            // la sala de programas de antes
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(C(192, 192, 192));
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, 52), C(0, 0, 128), C(16, 132, 208), 0f)) g.FillRectangle(br, 0, 0, W, 52);
            using (var p = new Pen(C(255, 255, 255), 1)) g.DrawLine(p, 0, 52, W, 52);
            using (var b = new SolidBrush(C(192, 192, 192))) g.FillRectangle(b, 8, 60, 394, H - 66);
            Bisel(g, 8, 60, 394, H - 66, true); Bisel(g, 9, 61, 392, H - 68, false);
            using (var b = new SolidBrush(C(0, 128, 128))) g.FillRectangle(b, 404, 56, W - 408, 192);
            Bisel(g, 404, 56, W - 408, 192, true);
            using (var b = new SolidBrush(C(80, 0, 0, 0))) g.FillRectangle(b, 416, 65, 340, 186);

            P.PintarActores(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            PintarTodo(g, W, H);
            P.PintarFlotantes(g);
        }

        // aviso amarillo, como los consejos que salían al dejar el ratón quieto
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4, w = bu.Width + 12, h = bu.Height + 8;
            using (var b = new SolidBrush(C(90, 0, 0, 0))) g.FillRectangle(b, x + 3, y + 3, w, h);
            using (var b = new SolidBrush(C(255, 255, 225))) g.FillRectangle(b, x, y, w, h);
            using (var p = new Pen(C(0, 0, 0), 1)) g.DrawRectangle(p, x, y, w, h);
        }

        class Geo { public double X, Y, S, CX, CY, CW, CH; }
        Geo Geometria()
        {
            if (!P.Actores.TryGetValue("P", out var a)) return null;
            var img = a.Actual; if (img == null) return null;
            var r = a.Rect; double esc = Math.Min(r.Width / (double)img.Width, r.Height / (double)img.Height);
            double iw = img.Width * esc, ih = img.Height * esc;
            double ix = r.X + (r.Width - iw) / 2 + a.OX, iy = r.Y + r.Height - ih + a.OY;
            return new Geo { X = ix, Y = iy, S = iw / 340.0, CX = ix + iw * Canvas[0], CY = iy + ih * Canvas[2], CW = iw * (Canvas[1] - Canvas[0]), CH = ih * (Canvas[3] - Canvas[2]) };
        }

        void PintarTodo(Graphics g, int W, int H)
        {
            var e = pr; int ahora = Ahora;
            var ge = Geometria(); if (ge == null) return;
            float lx = (float)ge.CX, ly = (float)ge.CY, lw = (float)ge.CW, lh = (float)ge.CH; double es = ge.S;
            bool mina = MinaActiva;
            Punta punta = null; PointF? goma = null; int herr = 0, col = 0; string estado = "";
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.SetClip(new RectangleF(lx, ly, lw, lh));
            if (mina)
            {
                herr = -1; col = -1; estado = "¡MINANDO CRIPTOMONEDA!";
                g.FillRectangle(Brushes.Black, lx, ly, lw, lh);
                using (var fh = FntP("Consolas", 7)) using (var vh = new SolidBrush(C(0, 255, 0)))
                { int i = 0; foreach (var hx in e.Hex) { g.DrawString(hx + hx, fh, vh, lx + 3, ly + 3 + i * (lh / 9.4f)); i++; } }
                g.FillRectangle(Brushes.Black, lx + lw * 0.30f, ly + lh * 0.42f, lw * 0.40f, lh * 0.14f);
                using (var f = FntP("Consolas", 10, FontStyle.Bold)) using (var b = new SolidBrush(C(255, 60, 60))) g.DrawString("MINANDO", f, b, lx + lw * 0.34f, ly + lh * 0.43f);
            }
            else if (e.Paisaje > 0)
            {
                int pi = Math.Min(6, e.Paisaje);
                herr = new[] { 2, 2, 5, 1, 1, 1, 4 }[pi]; col = new[] { 8, 8, 5, 6, 7, 9, 13 }[pi];
                estado = e.Listo > ahora ? "¡Paisaje terminado!" : $"Pintando el paisaje ({e.Paisaje} de 6)";
                double q = (ahora - e.ElemT) / 900.0;
                if (q < 1.0)
                {
                    DibujarPaisaje(g, e.Paisaje - 1, lx, ly, lw, lh);
                    g.SetClip(new RectangleF(lx, ly, (float)(lw * q), lh));
                    DibujarPaisaje(g, e.Paisaje, lx, ly, lw, lh);
                    punta = new Punta { X = (float)(lx + lw * q), Y = (float)(ly + lh * (0.5 + 0.32 * Math.Sin(q * 14.0))) };
                }
                else DibujarPaisaje(g, e.Paisaje, lx, ly, lw, lh);
            }
            else
            {
                foreach (var d in e.Dib)
                {
                    var res = DibujarDibujo(g, d, lx, ly, lw, lh, (ahora - d.T0) / DibujoMs);
                    if (res != null) { punta = res; col = res.C; estado = $"Dibujando {NombresDib[d.N]}..."; }
                }
                if (e.Borra != 0)
                {
                    double q = Math.Min(1.0, (ahora - e.Borra) / 900.0); herr = 3; estado = "Borrando el lienzo...";
                    g.FillRectangle(Brushes.White, lx, ly, (float)(lw * q), lh);
                    goma = new PointF((float)(lx + lw * q), (float)(ly + lh * (0.5 + 0.35 * Math.Sin(q * 20.0))));
                }
                if (estado.Length == 0) estado = "Para dibujar algo, espera un momento.";
            }
            if (e.Calor >= 60 && !mina)
            {
                g.SetClip(new RectangleF(lx, ly, lw, lh));
                using (var b = new SolidBrush(C((int)Math.Min(55.0, (e.Calor - 60) * 1.4), 255, 110, 40))) g.FillRectangle(b, lx, ly, lw, lh);
            }
            g.ResetClip();
            if (e.Listo > ahora) using (var p = new Pen(C(255, 200, 0), 2)) g.DrawRectangle(p, lx - 1, ly - 1, lw + 2, lh + 2);
            if (punta != null) Lapiz(g, punta.X, punta.Y, es * 1.2);
            else if (goma != null) Goma(g, goma.Value.X, goma.Value.Y, es * 1.3);
            else if (!mina) Flecha(g, lx + lw * 0.88 + Math.Sin(ahora / 900.0) * 2, ly + lh * 0.8 + Math.Cos(ahora / 1100.0) * 1.5);
            if (herr >= 0) Herramienta(g, ge.X, ge.Y, es, herr);
            if (col >= 0)
            {
                using (var b = new SolidBrush(ColPal(col))) g.FillRectangle(b, (float)(ge.X + 7.5 * es), (float)(ge.Y + 162.5 * es), (float)(8 * es), (float)(7 * es));
                using (var p = new Pen(C(0, 0, 128), 1.4f)) g.DrawRectangle(p, (float)(ge.X + (27.5 + col * 8) * es), (float)(ge.Y + 159.5 * es), (float)(9 * es), (float)(9 * es));
            }
            // su cara: qué expresión pone
            double fx0 = ge.X + 253 * es, fy0 = ge.Y + 30 * es, fw0 = 81 * es, fh0 = 51 * es;
            double prog = 1.0; bool dormido = ahora - e.Ult > 75000; string cara;
            if (mina) cara = "mareo";
            else if (ahora < e.CaraHasta) { cara = e.Cara; prog = (ahora - e.CaraT) / 180.0; }
            else if (e.Calor >= 85) cara = "susto";
            else if (e.Calor >= 70) cara = "nervioso";
            else if (e.Listo > ahora) cara = "orgulloso";
            else if (punta != null) cara = "concentrado";
            else if (e.Borra != 0) cara = "neutra";
            else if (dormido) cara = "dormido";
            else cara = e.Humor;
            // adónde mira: al lápiz si dibuja, a tu ratón si está encima del panel, y si no, a su aire
            double fcx = fx0 + fw0 / 2, fcy = fy0 + fh0 / 2; double[] obj = null;
            if (punta != null) obj = new double[] { punta.X, punta.Y };
            else if (goma != null) obj = new double[] { goma.Value.X, goma.Value.Y };
            else
            {
                var pt = P.PointToClient(Cursor.Position); double rmx = pt.X / App.K, rmy = pt.Y / App.K;
                if (rmx >= 0 && rmy >= 0 && rmx <= W && rmy <= H) obj = new[] { rmx, rmy };
            }
            double[] mira = obj != null
                ? new[] { Math.Max(-1.0, Math.Min(1.0, (obj[0] - fcx) / 140.0)), Math.Max(-1.0, Math.Min(1.0, (obj[1] - fcy) / 80.0)) }
                : new[] { Math.Sin(ahora / 1700.0) * 0.6, Math.Sin(ahora / 2300.0) * 0.35 };
            bool hablando = VozSuena || P.Escribiendo;
            double habla = hablando && cara != "dormido" ? 0.1 + 0.9 * Math.Abs(Math.Sin(ahora / 85.0)) : 0.0;
            bool cierra = ahora % 3900 < 130 || (ahora + 260) % 11700 < 130;
            PintarCara(g, cara, fx0, fy0 + (En(cara, "risa", "contento", "orgulloso") ? Math.Abs(Math.Sin(ahora / 160.0)) * -1.5 : 0), fw0, fh0, prog, mira, habla, cierra);
            if (VozSuena) using (var f = FntP("Segoe UI Symbol", 8)) using (var b = new SolidBrush(C(220, 130, 0))) g.DrawString("♪", f, b, (float)(fx0 + fw0 - 12), (float)(fy0 + 1 + Math.Sin(ahora / 150.0) * 1.5));
            // los datos, debajo de la cara
            float hx0 = (float)(ge.X + 254 * es), hy0 = (float)(ge.Y + 89 * es), hw0 = (float)(79 * es);
            using (var fe = FntP("Tahoma", 5.8)) using (var feb = FntP("Tahoma", 5.8, FontStyle.Bold))
            {
                int tmp = (int)(38 + e.Calor * 0.52); double cq = Math.Min(1.0, e.Calor / 100.0);
                g.DrawString("Overclock:", fe, Brushes.Black, hx0, hy0);
                using (var b = new SolidBrush(cq >= 0.7 ? C(192, 0, 0) : C(0, 0, 128))) g.DrawString(tmp + "°C", feb, b, hx0 + hw0 - 22, hy0);
                g.FillRectangle(Brushes.White, hx0, hy0 + 10, hw0, 7); Bisel(g, hx0, hy0 + 10, hw0, 7, true);
                int bloques = (int)Math.Round(cq * 10); float bw = (hw0 - 3) / 10f;
                using (var cb = new SolidBrush(cq >= 0.7 ? C(192, 0, 0) : C(0, 0, 128)))
                    for (int i = 0; i < bloques; i++) g.FillRectangle(cb, hx0 + 1.5f + i * bw, hy0 + 11.5f, bw - 1, 4);
                g.DrawString("Paisaje:", fe, Brushes.Black, hx0, hy0 + 19);
                float cw0 = (hw0 - 5 * 2f) / 6f;
                for (int i = 0; i < PaisajeN; i++)
                {
                    bool on = i < e.Paisaje || e.Listo > ahora; float qx = hx0 + i * (cw0 + 2);
                    using (var b = new SolidBrush(on ? C(0, 128, 0) : C(255, 255, 255))) g.FillRectangle(b, qx, hy0 + 29, cw0, 6);
                    Bisel(g, qx, hy0 + 29, cw0, 6, true);
                }
                g.DrawString("Hechos: " + e.Terminados, fe, Brushes.Black, hx0, hy0 + 37);
                if (e.Calor >= 70 && !mina) using (var b = new SolidBrush(C(192, 0, 0))) g.DrawString("¡a punto de arder!", feb, b, hx0, hy0 + 47);
                else using (var b = new SolidBrush(C(0, 0, 128))) g.DrawString("Ánimo: " + (NombresExpr.TryGetValue(cara, out var ne) ? ne : cara), fe, b, hx0, hy0 + 47);
            }
            // la barra de estado
            using (var fsb = FntP("Tahoma", 5.5))
            {
                using (var b = new SolidBrush(mina ? C(192, 0, 0) : Color.Black)) g.DrawString(estado, fsb, b, (float)(ge.X + 5 * es), (float)(ge.Y + 177 * es));
                if (punta != null || goma != null)
                {
                    float px = punta != null ? punta.X : goma.Value.X, py = punta != null ? punta.Y : goma.Value.Y;
                    g.DrawString($"{(int)((px - lx) / lw * 640)},{(int)((py - ly) / lh * 370)}", fsb, Brushes.Black, (float)(ge.X + 236 * es), (float)(ge.Y + 177 * es));
                }
            }
        }

        // botón gris con relieve, como los de Windows de antes; al pasar el ratón, azul con letras blancas
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            g.SmoothingMode = SmoothingMode.None;
            using (var br = new SolidBrush(hover ? C(0, 0, 128) : C(192, 192, 192))) g.FillRectangle(br, 0, 0, W, H);
            float z1 = Math.Max(1f, Z);
            using (var pb = new Pen(C(255, 255, 255), z1)) using (var pg = new Pen(C(128, 128, 128), z1)) using (var pn = new Pen(C(0, 0, 0), z1))
            {
                g.DrawLine(pb, 0, 0, W - 1, 0); g.DrawLine(pb, 0, 0, 0, H - 1);
                g.DrawLine(pn, 0, H - z1 / 2, W, H - z1 / 2); g.DrawLine(pn, W - z1 / 2, 0, W - z1 / 2, H);
                g.DrawLine(pg, z1, H - z1 * 1.5f, W - z1, H - z1 * 1.5f); g.DrawLine(pg, W - z1 * 1.5f, z1, W - z1 * 1.5f, H - z1);
            }
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(b.Text, b.Font, hover ? Brushes.White : Brushes.Black, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
