// c00lgui (Estilo 'clima'): Weathergirl (FLAVOR FOLEY ft. Eleanor Forte), el parte del tiempo.
// El tiempo es el de verdad (wttr.in, sin bloquear el panel); sin conexión se lo inventa y lo dice. La escena cambia con el cielo.
// "Palabras sin decir" (0-6): cada app es algo que calla; al llegar a 6 llora (tormenta, AVISO ROJO); 3 clics la consuelan (cielos vivos).
// Si llueve sale un paraguas en la escena: clic y se lo das.
// (La intro "Transicion-Clima" es una intro a pantalla completa: fuera de este port; la canción de fondo empieza desde el principio.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("clima")]
    public class Clima : Estilo
    {
        class Gota { public double X, Y, V; public int L; }
        class Lagrima { public double FX, FY, D; }
        class Letra { public string Txt; public double X, Y; public int T, Vida, Tam; }
        class Wg
        {
            public string Cielo = "nubes", Desc = "Nublado", Lugar = "", MDesc = "Nublado", MCielo = "nubes", Ticker = "EN DIRECTO · EL PARTE DEL TIEMPO CON ELEANOR FORTE", Pintado = "";
            public bool Real, Avisado;
            public int Temp = 15, Max = 17, Min = 10;
            public Task<string> Pedido; public int PedidoT, Consulta;
            public int Palabras, Clics, ClicT, Tormenta, Consuelo, Vivos, Paraguas, Rayo, RayoX = 600, TruenoT, Fx, LetraT;
            public double TickerX, TickerW = 400;
            public List<Gota> Gotas = new List<Gota>();
            public List<Lagrima> Lagrimas = new List<Lagrima>();
            public List<Letra> Letras = new List<Letra>();
        }

        const int PalabrasMax = 6, Sincera = 3, ConsueloN = 3, TormentaMs = 45000, VivosMs = 90000, ParaguasMs = 180000, ConsultaMs = 1800000, Espera = 15000, ClicReset = 6000;
        static readonly int[] Tarjeta = { 412, 62, 122, 138 };
        static readonly int[] ParaguasBtn = { 412, 206, 122, 26 };
        static readonly double[][] Ojos = { new[] { 0.393, 0.25 }, new[] { 0.538, 0.238 } };
        static readonly Dictionary<string, string> Nombres = new Dictionary<string, string> { { "sol", "Despejado" }, { "nubes", "Nublado" }, { "lluvia", "Lluvia" }, { "tormenta", "Tormenta" }, { "nieve", "Nieve" }, { "niebla", "Niebla" }, { "vivos", "Cielos vivos" } };

        static Wg wg; // sobrevive a los cambios de skin
        static int Ahora => Environment.TickCount;
        MusicaFondo musica = new MusicaFondo(@"skins\weathergirl\cancion.mp3", 0.5);
        Image portada;

        static Wg Reset() { if (wg == null) wg = new Wg(); return wg; }
        static bool Llora => wg != null && Ahora < wg.Tormenta;
        static bool EsNoche { get { int h = DateTime.Now.Hour; return h >= 21 || h < 7; } }
        static string Cielo()
        {
            var e = wg; if (e == null) return "nubes";
            int ahora = Ahora;
            if (ahora < e.Tormenta) return "tormenta";
            if (ahora < e.Vivos) return "vivos";
            return e.Cielo;
        }
        static string Codigo(int c)
        {
            if (c == 113) return "sol";
            if (new[] { 116, 119, 122 }.Contains(c)) return "nubes";
            if (new[] { 143, 248, 260 }.Contains(c)) return "niebla";
            if (new[] { 200, 386, 389, 392, 395 }.Contains(c)) return "tormenta";
            if (new[] { 179, 182, 185, 227, 230, 281, 284, 311, 314, 317, 320, 323, 326, 329, 332, 335, 338, 350, 362, 365, 368, 371, 374, 377 }.Contains(c)) return "nieve";
            return "lluvia";
        }

        // frase al azar de una lista de la skin (vacía = cadena vacía)
        string Az(string clave) { var l = K.L(clave); return l.Count == 0 ? "" : Azar(l); }
        string Fmt(string clave, params object[] a) { var s = Az(clave); try { return string.Format(s, a); } catch { return s; } }

        public override void Entrar() { Reset().Pintado = ""; }

        // ================= Transicion-Clima: la intro del videoclip (el reloj es el audio) =================
        class Cierra : IDisposable { public Action A; public void Dispose() { A?.Invoke(); } }
        const int WgCorteMs = 4500, WgSegundoDesde = 153000, WgDesfase = 60;
        Image wiImg; (int n, int[] del) wiInfo; int wiMs, wiT0, wiFin = -1; bool wiSaltar;
        System.Windows.Media.MediaPlayer wiAudio;

        double WiMs()
        {
            if (wiT0 <= 0) return 0;
            double ms = Environment.TickCount - wiT0;
            if (wiAudio != null) { try { double pa = wiAudio.Position.TotalMilliseconds; if (pa > 0) ms = pa; } catch { } }
            return ms;
        }
        void WiTerminar()
        {
            if (wiFin >= 0 || wiT0 <= 0) return;
            double ms = Math.Min(WiMs(), wiMs); wiFin = (int)ms;
            if (wiAudio != null) { try { wiAudio.Stop(); wiAudio.Close(); } catch { } wiAudio = null; }
            double mv = ms < WgCorteMs ? ms : WgSegundoDesde + (ms - WgCorteMs);
            musica.Off(); musica.Inicio = TimeSpan.FromMilliseconds(Math.Max(0.0, mv - WgDesfase)); musica.On(); musica.Inicio = TimeSpan.Zero;
        }
        public override void AlSaltarIntro() { wiSaltar = true; }

        public override bool Intro(string msg)
        {
            wiImg = G.Img(K.S("IntroImg"));
            wiInfo = wiImg != null ? G.GifInfo(wiImg) : (1, new[] { 100 });
            wiMs = 0; foreach (var d in wiInfo.del) wiMs += d;
            wiT0 = 0; wiSaltar = false; wiAudio = null; wiFin = -1;
            P.IRecursos.Add(wiImg == null ? null : new Cierra { A = () => { var i = wiImg; wiImg = null; i.Dispose(); } });
            P.IRecursos.Add(new Cierra { A = () => { WiTerminar(); } });
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.Clear(Color.Black);
                var img = wiImg; if (img == null) return;
                double ms = WiMs();
                G.GifFrame(img, wiInfo, (int)Math.Max(0.0, Math.Min(ms, wiMs - 1)));
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double sc = Math.Max((double)W / img.Width, (double)H / img.Height), cw = img.Width * sc, ch = img.Height * sc;
                g.DrawImage(img, (float)((W - cw) / 2), (float)((H - ch) / 2), (float)cw, (float)ch);
                using (var br = new SolidBrush(G.C(170, 40, 48, 86))) g.FillRectangle(br, 0, 0, W, H);
                double s = Math.Min((double)W / img.Width, (double)H / img.Height), vw = img.Width * s, vh = img.Height * s;
                g.DrawImage(img, (float)((W - vw) / 2), (float)((H - vh) / 2), (float)vw, (float)vh);
                double a = 0;
                if (ms < 300) a = 1 - ms / 300.0;
                double resta = wiMs - ms; if (resta < 400) a = 1 - resta / 400.0;
                a = Math.Max(0.0, Math.Min(1.0, a));
                if (a > 0) using (var br = new SolidBrush(G.C((int)(255 * a), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (wiSaltar || WiMs() >= wiMs) { WiTerminar(); if (P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1; }
            };
            wiT0 = Environment.TickCount;
            if (App.Sonido)
            {
                try
                {
                    var mp = new System.Windows.Media.MediaPlayer();
                    mp.Open(new Uri(App.Ruta(K.S("IntroAudio")))); mp.Volume = Math.Max(0.0, Math.Min(1.0, 0.5 * App.Aj.Volumen / 100.0)); mp.Play();
                    wiAudio = mp; P.IReproductores.Add(mp);
                }
                catch { wiAudio = null; }
            }
            P.IntroOverlay(2000, pintar, alTick, msg);
            P.IClic = () => { wiSaltar = true; };
            P.IOv.Cursor = Cursors.Hand;
            return true;
        }
        public override void Salir()
        {
            musica.Off();
            if (portada != null) { portada.Dispose(); portada = null; }
        }

        // ================= el tiempo de verdad =================
        void Pedir()
        {
            var e = wg; if (e.Pedido != null) return;
            e.Consulta = Ahora;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var wc = new WebClient { Encoding = System.Text.Encoding.UTF8 };
                wc.Headers.Add("User-Agent", "curl/8.4.0");
                // en otro hilo: WebClient busca el proxy y el DNS ANTES de ir en segundo plano, y con internet lento congelaba el panel
                e.Pedido = Task.Run(() => wc.DownloadStringTaskAsync("https://wttr.in/?format=j1&lang=es"));
                e.PedidoT = Ahora;
            }
            catch { e.Pedido = null; if (!e.Real) Inventar(); }
        }
        static string Valor(object lang) { var a = D.Arr(lang); if (a.Length == 0) return ""; var d = D.Dic(a[0]); return d != null ? (D.Str(d.ContainsKey("value") ? d["value"] : null) ?? "") : ""; }
        void Revisar()
        {
            var e = wg; var t = e.Pedido;
            if (t == null) return;
            if (!t.IsCompleted)
            {
                if (Ahora - e.PedidoT > Espera) { e.Pedido = null; if (!e.Real) Inventar(); PrimerParte(); }
                return;
            }
            e.Pedido = null;
            bool ok = false;
            if (t.Status == TaskStatus.RanToCompletion)
            {
                try
                {
                    var j = D.Dic(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(t.Result));
                    var cc = D.Dic(D.Arr(j["current_condition"])[0]);
                    e.Temp = D.Int(cc["temp_C"]);
                    e.Cielo = Codigo(D.Int(cc["weatherCode"]));
                    var d = cc.ContainsKey("lang_es") ? Valor(cc["lang_es"]).Trim() : "";
                    e.Desc = d.Length > 0 ? d : Nombres[e.Cielo];
                    var ar = D.Dic(D.Arr(j["nearest_area"])[0]); e.Lugar = Valor(ar["areaName"]);
                    var dias = D.Arr(j["weather"]);
                    if (dias.Length >= 2)
                    {
                        var mn = D.Dic(dias[1]); e.Max = D.Int(mn["maxtempC"]); e.Min = D.Int(mn["mintempC"]);
                        var hr = D.Arr(mn["hourly"]); var h4 = D.Dic(hr[Math.Min(4, hr.Length - 1)]);
                        e.MCielo = Codigo(D.Int(h4["weatherCode"]));
                        var md = h4.ContainsKey("lang_es") ? Valor(h4["lang_es"]).Trim() : "";
                        e.MDesc = md.Length > 0 ? md : Nombres[e.MCielo];
                    }
                    e.Real = true; ok = true;
                }
                catch { ok = false; }
            }
            if (!ok && !e.Real) Inventar();
            PrimerParte();
        }
        void PrimerParte()
        {
            var e = wg;
            if (e.Avisado || P.Ocupado) return;
            e.Avisado = true; Parte();
        }
        void Inventar()
        {
            var e = wg;
            string c = Azar(new[] { "nubes", "nubes", "nubes", "lluvia", "lluvia", "lluvia", "sol", "sol", "niebla", "tormenta" });
            e.Cielo = c; e.Desc = Nombres[c]; e.Temp = Rnd.Next(8, 25); e.Lugar = "";
            e.MCielo = Azar(new[] { "nubes", "lluvia", "sol" }); e.MDesc = Nombres[e.MCielo];
            e.Min = e.Temp - Rnd.Next(2, 6); e.Max = e.Temp + Rnd.Next(1, 5);
            e.Real = false;
        }
        static void Ticker(string txt) { wg.Ticker = txt; wg.TickerX = 0; }
        void Parte()
        {
            var e = Reset(); string lugar = e.Lugar.Length > 0 ? e.Lugar : "tu zona";
            Sonido("noticia");
            Ticker($"EL TIEMPO · {lugar.ToUpper()}: {e.Desc.ToUpper()}, {e.Temp}° · MAÑANA: {e.MDesc.ToUpper()}, DE {e.Min}° A {e.Max}°");
            if (e.Real) Decir(Fmt("Pronostico", e.Desc.ToLower(), e.Temp, lugar));
            else Decir(Fmt("PronosticoInventado", e.Desc.ToLower(), e.Temp));
        }
        void Manana() { var e = Reset(); Decir(Fmt("Manana", e.MDesc.ToLower(), e.Min, e.Max)); }

        // ================= apps, tormenta, clics =================
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            var e = Reset(); string nombre = b.Nombre;
            Sonido("tele");
            if (Llora) { Ticker($"AVISO ROJO · SE ABRE {nombre.ToUpper()} ENTRE LÁGRIMAS · {Az("TitularesTormenta")}"); Decir(Az("LloraApp")); return; }
            Ticker($"ÚLTIMA HORA · SE ABRE {nombre.ToUpper()} · {Az("Titulares")}");
            e.Palabras = Math.Min(PalabrasMax, e.Palabras + 1);
            if (e.Palabras >= PalabrasMax) { Tormenta(); return; }
            if (e.Palabras >= 4 && Rnd.Next(100) < 45) { Decir(Fmt("Callada", nombre)); return; }
            if (Rnd.Next(100) < 50) { Decir(Fmt("AppTiempo", nombre)); return; }
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) { Sonido("tele"); Decir($"No tienes {b.Nombre}. Te abro la web... *Mira a cámara.* Conectamos en directo con internet."); }
        public override void NoEncontrada(BotonDef b) { Sonido("trueno"); Decir($"No encuentro {b.Nombre}... *Revisa el guion.* Aquí pone que hoy habría claros. Se ve que no."); }

        void Tormenta()
        {
            var e = wg;
            e.Tormenta = Ahora + TormentaMs; e.Consuelo = 0; e.Vivos = 0; e.TruenoT = Ahora + 4000;
            Rayo();
            Ticker("AVISO ROJO · TORMENTA EN EL PLATÓ · " + Az("TitularesTormenta"));
            DecirFijo(Az("Tormenta"));
        }
        void Rayo()
        {
            var e = wg; Sonido("trueno");
            if (!App.Aj.Epilepsia) e.Rayo = 6;
            e.RayoX = 430 + Rnd.Next(0, 300);
        }
        public override void ClicActor(string id)
        {
            var e = Reset(); int ahora = Ahora;
            if (Llora)
            {
                e.Consuelo++;
                P.NuevoFlotante("♥", 600 + Rnd.Next(0, 90), 110 + Rnd.Next(0, 60), C(150, 190, 255), 20, "Segoe UI Symbol");
                if (e.Consuelo >= ConsueloN) { Vivos(); return; }
                Decir(Az("Consuelo")); return;
            }
            if (ahora - e.ClicT > ClicReset) e.Clics = 0;
            e.ClicT = ahora; e.Clics++;
            if (e.Clics >= Sincera)
            {
                e.Clics = 0; e.Palabras = Math.Max(0, e.Palabras - 2);
                P.NuevoFlotante("♥", 640, 120, C(120, 160, 255), 22, "Segoe UI Symbol");
                DecirFijo(Az("Sincera")); return;
            }
            Decir(Azar(K.Clic));
        }
        void Vivos()
        {
            var e = wg;
            e.Tormenta = 0; e.Consuelo = 0; e.Palabras = 0; e.Lagrimas.Clear();
            e.Vivos = Ahora + VivosMs;
            if (!App.Aj.Epilepsia) e.Fx = 20;
            Sonido("sol");
            Ticker("ÚLTIMA HORA · CIELOS VIVOS EN TODA LA REGIÓN · " + Az("TitularesSol"));
            NuevaLetra("vivid skies"); NuevaLetra("trust the sky");
            DecirFijo(Az("CielosVivos"));
        }
        void NuevaLetra(string txt) { wg.Letras.Add(new Letra { Txt = txt, X = Rnd.Next(420, 640), Y = Rnd.Next(66, 236), T = 0, Vida = 96, Tam = 10 + Rnd.Next(0, 6) }); }

        // el paraguas: se ve cuando llueve y ella no tiene
        static bool ParaguasVisible { get { var e = wg; if (e == null) return false; var c = Cielo(); return (c == "lluvia" || c == "tormenta") && Ahora >= e.Paraguas; } }
        bool ParaguasEnPunto(PointF p) => !P.Ocupado && ParaguasVisible && p.X >= ParaguasBtn[0] && p.X <= ParaguasBtn[0] + ParaguasBtn[2] && p.Y >= ParaguasBtn[1] && p.Y <= ParaguasBtn[1] + ParaguasBtn[3];
        bool ParaguasEnRaton()
        {
            var pt = P.PointToClient(Cursor.Position); return ParaguasEnPunto(new PointF(pt.X / App.K, pt.Y / App.K));
        }
        public override bool Pulsable(PointF p) => ParaguasEnPunto(p);
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (b != MouseButtons.Left || !ParaguasEnPunto(p)) return false;
            wg.Paraguas = Ahora + ParaguasMs; Sonido("paraguas"); Decir(Az("Paraguas"));
            Invalidar(); return true;
        }

        public override void Idle(int r)
        {
            var e = wg; var cl = Cielo();
            if (Llora) Decir(Az("LloraIdle"));
            else if (r < 26) Parte();
            else if (r < 36) Manana();
            else if (e != null && ParaguasVisible && r < 50) Decir(Az("SinParaguas"));
            else if (e != null && e.Palabras >= 3 && r < 62) Decir(Az("Palabras"));
            else if (cl == "vivos") Decir(Az("VivosIdle"));
            else if (r < 74)
            {
                if (EsNoche) Decir(Az("IdleNoche"));
                else { var l = K.L("Idle" + char.ToUpper(cl[0]) + cl.Substring(1)); Decir(l.Count > 0 ? Azar(l) : Azar(K.Idle)); }
            }
            else Decir(Azar(K.Idle));
        }

        // ================= Wg-Tick =================
        public override void Tick(int dt)
        {
            var e = Reset(); int ahora = Ahora;
            if (!P.IntroActiva) musica.Tick();
            if (e.Pedido == null && (e.Consulta == 0 || ahora - e.Consulta > ConsultaMs)) Pedir();
            Revisar();
            if (!e.Avisado && e.Pedido == null && e.Consulta != 0) PrimerParte();
            if (e.Tormenta != 0)
            {
                if (ahora >= e.Tormenta) { e.Tormenta = 0; e.Palabras = 3; e.Lagrimas.Clear(); if (!P.Ocupado) Decir(Az("SeCalma")); }
                else if (ahora >= e.TruenoT) { Rayo(); e.TruenoT = ahora + 5000 + Rnd.Next(0, 5000); }
            }
            else if (e.Cielo == "tormenta" && ahora >= e.Vivos && Rnd.Next(500) == 0) Rayo();
            if (e.Vivos != 0 && ahora >= e.Vivos) { e.Vivos = 0; if (!P.Ocupado) Decir(Az("SeNubla")); }
            if (e.Rayo > 0) e.Rayo--;
            if (e.Fx > 0) e.Fx--;
            var cielo = Cielo(); string clave = cielo + "|" + EsNoche;
            if (e.Pintado != clave) { e.Pintado = clave; Invalidar(); }
            // lluvia o nieve
            int n = cielo == "lluvia" ? 70 : cielo == "tormenta" ? 120 : cielo == "nieve" ? 50 : 0;
            while (e.Gotas.Count < n) e.Gotas.Add(new Gota { X = Rnd.Next(404, 790), Y = Rnd.Next(30, 276), V = 7.0 + Rnd.NextDouble() * 5, L = 8 + Rnd.Next(0, 10) });
            while (e.Gotas.Count > n) e.Gotas.RemoveAt(e.Gotas.Count - 1);
            double viento = cielo == "tormenta" ? -4.0 : -1.8;
            foreach (var d in e.Gotas)
            {
                if (cielo == "nieve") { d.Y += d.V * 0.16; d.X += Math.Sin(ahora / 700.0 + d.L) * 0.5; }
                else { d.Y += d.V; d.X += viento * d.V / 9.0; }
                if (d.Y > 278) { d.Y = 40.0 - Rnd.Next(0, 30); d.X = Rnd.Next(404, 800); }
                if (d.X < 404) d.X += 380;
            }
            // lágrimas
            if (Llora && Rnd.Next(3) == 0) { var o = Ojos[Rnd.Next(2)]; e.Lagrimas.Add(new Lagrima { FX = o[0] + (Rnd.NextDouble() - 0.5) * 0.04, FY = o[1] + 0.035, D = 0 }); }
            for (int i = e.Lagrimas.Count - 1; i >= 0; i--) { var l = e.Lagrimas[i]; l.D += 0.011; if (l.D > 0.2) e.Lagrimas.RemoveAt(i); }
            // las palabras de la canción que flotan
            int cada = Llora ? 1800 : 5500; var letras = K.L("Letras");
            if (ahora - e.LetraT > cada && e.Letras.Count < 4 && letras.Count > 0) { e.LetraT = ahora; NuevaLetra(Azar(letras)); }
            for (int i = e.Letras.Count - 1; i >= 0; i--) { var p = e.Letras[i]; p.T++; p.Y -= 0.12; if (p.T >= p.Vida) e.Letras.RemoveAt(i); }
            // el rótulo de última hora avanza
            e.TickerX += 1.6;
            if (e.TickerX > e.TickerW + 360) e.TickerX = 0;
            // respira (y si llora, solloza)
            if (P.Actores.TryGetValue("W", out var a))
            {
                if (Llora) { a.OX = (float)(Math.Sin(ahora / 90.0) * 1.2); a.OY = (float)(2 + Math.Abs(Math.Sin(ahora / 260.0)) * 2.5); }
                else { a.OX = (float)(Math.Sin(ahora / 1300.0) * 2); a.OY = (float)(Math.Sin(ahora / 800.0) * 1.8); }
            }
            P.InvalidarEscena();
        }

        // ================= dibujo =================
        static Color Oscurecer(Color c) => C((int)(c.R * 0.36), (int)(c.G * 0.4), (int)(c.B * 0.56));
        static void Nube(Graphics g, float x, float y, float s, Brush br)
        {
            g.FillEllipse(br, x, y + 0.3f * s, 1.2f * s, 0.6f * s);
            g.FillEllipse(br, x + 0.35f * s, y, 0.8f * s, 0.8f * s);
            g.FillEllipse(br, x + 0.8f * s, y + 0.2f * s, 0.9f * s, 0.65f * s);
            g.FillEllipse(br, x + 0.1f * s, y + 0.45f * s, 1.5f * s, 0.42f * s);
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            Reset();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PintarFondo(g, W, H);
            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            PintarTodo(g, W, H);
            P.PintarFlotantes(g);
        }

        // rótulo de la tele: papel blanco con una franja azul a la izquierda
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4, w = bu.Width + 12, h = bu.Height + 8;
            using (var b = new SolidBrush(C(90, 10, 14, 40))) g.FillRectangle(b, x + 3, y + 3, w, h);
            using (var b = new SolidBrush(C(242, 248, 249, 253))) g.FillRectangle(b, x, y, w, h);
            using (var b = new SolidBrush(C(63, 91, 217))) g.FillRectangle(b, x, y, 5, h);
            using (var p = new Pen(C(38, 48, 92), 1)) g.DrawRectangle(p, x, y, w, h);
        }

        void PintarFondo(Graphics g, int W, int H)
        {
            string cielo = Cielo(); bool noche = EsNoche && cielo != "vivos";
            Degradado(g, 0, 0, W, H, C(106, 122, 168), C(76, 90, 138), 90);
            var rn = new Random(7);
            using (var pl = new Pen(C(46, 255, 255, 255), 1))
                for (int i = 0; i < 70; i++) { int x = rn.Next(0, 400), y = rn.Next(40, H), l = rn.Next(6, 14); g.DrawLine(pl, x, y, x - 1, y + l); }
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(64, 255, 255, 255))) g.FillPath(b, pan);
                using (var p = new Pen(C(190, 255, 255, 255), 1.2f)) g.DrawPath(p, pan);
            }
            Color c1, c2;
            switch (cielo)
            {
                case "sol": c1 = C(96, 150, 226); c2 = C(186, 212, 244); break;
                case "lluvia": c1 = C(72, 86, 130); c2 = C(118, 132, 172); break;
                case "tormenta": c1 = C(30, 36, 64); c2 = C(72, 82, 120); break;
                case "nieve": c1 = C(150, 164, 196); c2 = C(216, 224, 240); break;
                case "niebla": c1 = C(146, 154, 178); c2 = C(200, 204, 218); break;
                case "vivos": c1 = C(54, 120, 236); c2 = C(170, 220, 255); break;
                default: c1 = C(106, 122, 168); c2 = C(160, 172, 204); break;
            }
            if (noche) { c1 = Oscurecer(c1); c2 = Oscurecer(c2); }
            int X0 = 404, Y0 = 56, SW = W - 408, SH = 222;
            g.SetClip(new Rectangle(X0, Y0, SW, SH));
            Degradado(g, X0, Y0, SW, SH, c1, c2, 90);
            if (cielo == "vivos")
            {
                var arco = new[] { C(255, 90, 90), C(255, 170, 70), C(255, 230, 90), C(110, 220, 120), C(90, 170, 255), C(150, 110, 240) };
                for (int i = 0; i < arco.Length; i++)
                { float r = 190 - i * 9; using (var pa = new Pen(C(150, arco[i].R, arco[i].G, arco[i].B), 9)) g.DrawArc(pa, 600 - r, 300 - r, 2 * r, 2 * r, 180, 180); }
            }
            if (cielo == "sol" || cielo == "vivos" || cielo == "nubes")
            {
                if (noche)
                {
                    using (var b = new SolidBrush(C(230, 236, 240, 255))) g.FillEllipse(b, 724, 64, 26, 26);
                    using (var b = new SolidBrush(c1)) g.FillEllipse(b, 732, 60, 26, 26);
                }
                else if (cielo != "nubes")
                {
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddEllipse(700, 44, 76, 76);
                        using (var pgb = new PathGradientBrush(gp) { CenterColor = C(150, 255, 248, 210), SurroundColors = new[] { C(0, 255, 248, 210) } }) g.FillPath(pgb, gp);
                    }
                    using (var b = new SolidBrush(C(255, 246, 214))) g.FillEllipse(b, 724, 68, 28, 28);
                }
            }
            int nn; Color cn;
            switch (cielo)
            {
                case "sol": nn = 2; cn = C(170, 255, 255, 255); break;
                case "vivos": nn = 2; cn = C(150, 255, 255, 255); break;
                case "lluvia": nn = 7; cn = C(225, 140, 150, 182); break;
                case "tormenta": nn = 8; cn = C(235, 50, 56, 86); break;
                case "nieve": nn = 5; cn = C(220, 236, 240, 250); break;
                case "niebla": nn = 3; cn = C(150, 230, 232, 240); break;
                default: nn = 6; cn = C(205, 226, 230, 242); break;
            }
            if (noche) cn = Color.FromArgb(cn.A, (int)(cn.R * 0.45), (int)(cn.G * 0.48), (int)(cn.B * 0.6));
            rn = new Random(3);
            using (var bn = new SolidBrush(cn))
                for (int i = 0; i < nn; i++) Nube(g, X0 - 30 + rn.Next(0, SW), 44 + rn.Next(0, 70), 46 + rn.Next(0, 40), bn);
            // edificios, con ventanas encendidas de noche o con tormenta
            rn = new Random(21);
            using (var bb = new SolidBrush(noche ? C(14, 18, 34) : C(34, 40, 70))) using (var luz = new SolidBrush(C(200, 255, 226, 150)))
            {
                int x = X0 - 6;
                while (x < W)
                {
                    int bw = rn.Next(26, 54), bh = rn.Next(28, 96), top = 262 - bh;
                    g.FillRectangle(bb, x, top, bw, bh + 20);
                    if (noche || cielo == "tormenta")
                        for (int wy = top + 6; wy < 256; wy += 9) for (int wx = x + 4; wx < x + bw - 5; wx += 8) if (rn.Next(4) == 0) g.FillRectangle(luz, wx, wy, 3, 4);
                    x += bw + rn.Next(0, 6);
                }
            }
            if (cielo == "niebla") for (int i = 0; i < 4; i++) Degradado(g, X0, 120 + i * 36, SW, 30, C(0, 236, 238, 244), C(120, 236, 238, 244), 90);
            g.ResetClip();
            using (var p = new Pen(C(200, 255, 255, 255), 1.4f)) g.DrawRectangle(p, X0, Y0, SW, SH);
        }

        // icono del tiempo (líneas gruesas, como los del vídeo)
        static void Icono(Graphics g, string cielo, bool noche, float x, float y, float s, Color col)
        {
            using (var br = new SolidBrush(col)) using (var pen = new Pen(col, Math.Max(1.5f, s / 14f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                Action<float> nube = dy => Nube(g, x + 0.05f * s, y + dy, 0.62f * s, br);
                switch (cielo)
                {
                    case "sol": case "vivos":
                        if (noche && cielo == "sol")
                        {
                            g.FillEllipse(br, x + 0.2f * s, y + 0.15f * s, 0.6f * s, 0.6f * s);
                            g.FillEllipse(Brushes.White, x + 0.38f * s, y + 0.06f * s, 0.6f * s, 0.6f * s);
                        }
                        else
                        {
                            float cx = x + 0.5f * s, cy = y + 0.45f * s;
                            g.FillEllipse(br, cx - 0.2f * s, cy - 0.2f * s, 0.4f * s, 0.4f * s);
                            for (int i = 0; i < 8; i++)
                            {
                                double an = i * Math.PI / 4;
                                g.DrawLine(pen, (float)(cx + Math.Cos(an) * 0.28 * s), (float)(cy + Math.Sin(an) * 0.28 * s), (float)(cx + Math.Cos(an) * 0.42 * s), (float)(cy + Math.Sin(an) * 0.42 * s));
                            }
                        }
                        break;
                    case "nubes": nube(0.15f * s); break;
                    case "lluvia":
                        nube(0);
                        for (int i = 0; i < 3; i++) { float lx = x + (0.3f + 0.2f * i) * s; g.DrawLine(pen, lx, y + 0.62f * s, lx - 0.08f * s, y + 0.88f * s); }
                        break;
                    case "tormenta":
                        nube(0);
                        g.FillPolygon(br, new[] { new PointF(x + 0.52f * s, y + 0.55f * s), new PointF(x + 0.38f * s, y + 0.78f * s), new PointF(x + 0.5f * s, y + 0.78f * s), new PointF(x + 0.42f * s, y + 0.98f * s), new PointF(x + 0.64f * s, y + 0.7f * s), new PointF(x + 0.52f * s, y + 0.7f * s) });
                        break;
                    case "nieve":
                        nube(0);
                        for (int i = 0; i < 3; i++) g.FillEllipse(br, x + (0.28f + 0.2f * i) * s, y + (0.68f + 0.1f * (i % 2)) * s, 0.09f * s, 0.09f * s);
                        break;
                    case "niebla":
                        for (int i = 0; i < 3; i++) g.DrawLine(pen, x + (0.12f + 0.06f * (i % 2)) * s, y + (0.3f + 0.2f * i) * s, x + (0.88f - 0.06f * (i % 2)) * s, y + (0.3f + 0.2f * i) * s);
                        break;
                }
            }
        }

        // un paraguas azul oscuro sobre su cabeza
        static void DibujarParaguas(Graphics g, float cx, float cy, float ancho)
        {
            float r = ancho / 2f, alto = r * 0.5f; int n = 6;
            var pts = new List<PointF>();
            for (int i = 0; i <= 24; i++) { double an = Math.PI + i * Math.PI / 24; pts.Add(new PointF((float)(cx + Math.Cos(an) * r), (float)(cy + alto + Math.Sin(an) * alto))); }
            for (int i = n; i >= 0; i--)
            {
                float bx = cx - r + 2 * r * i / n;
                pts.Add(new PointF(bx, cy + alto));
                if (i > 0) pts.Add(new PointF(bx - r / n, cy + alto * 0.82f));
            }
            var arr = pts.ToArray();
            using (var b = new SolidBrush(C(70, 0, 0, 20))) g.FillPolygon(b, arr.Select(q => new PointF(q.X + 3, q.Y + 4)).ToArray());
            using (var b = new SolidBrush(C(38, 50, 96))) g.FillPolygon(b, arr);
            using (var vp = new Pen(C(150, 150, 170, 230), 1.2f)) for (int i = 0; i <= n; i++) g.DrawLine(vp, cx, cy, cx - r + 2 * r * i / n, cy + alto);
            using (var p = new Pen(C(20, 26, 56), 1.4f)) g.DrawPolygon(p, arr);
            using (var p = new Pen(C(20, 26, 56), 2)) g.DrawLine(p, cx, cy - 7, cx, cy);
        }

        void PintarTodo(Graphics g, int W, int H)
        {
            var e = wg; int ahora = Ahora;
            string cielo = Cielo(); bool noche = EsNoche && cielo != "vivos"; bool llora = Llora;
            float ax = 540, ay = 98, aw = 220, ah = 220;
            if (P.Actores.TryGetValue("W", out var a)) { ax = a.Rect.X + a.OX; ay = a.Rect.Y + a.OY; aw = a.Rect.Width; ah = a.Rect.Height; }
            bool bajo = ahora < e.Paraguas;
            g.SetClip(new Rectangle(404, 56, W - 408, 222));
            if (bajo) DibujarParaguas(g, ax + aw * 0.5f, ay - 30, aw * 0.86f);
            if (llora && e.Lagrimas.Count > 0)
                using (var bl = new SolidBrush(C(225, 120, 175, 255)))
                    foreach (var l in e.Lagrimas) { double lx2 = ax + l.FX * aw, ly2 = ay + (l.FY + l.D) * ah; g.FillEllipse(bl, (float)(lx2 - 2), (float)(ly2 - 3), 4f, 6.5f); }
            if (e.Gotas.Count > 0)
            {
                if (cielo == "nieve")
                    using (var bn = new SolidBrush(C(225, 255, 255, 255))) foreach (var d in e.Gotas) { int s = 2 + d.L % 3; g.FillEllipse(bn, (float)d.X, (float)d.Y, s, s); }
                else
                {
                    using (var pl = new Pen(C(cielo == "tormenta" ? 170 : 125, 235, 240, 255), 1.1f))
                    {
                        double vx = cielo == "tormenta" ? -4.0 : -1.8, pa1 = ax + aw * 0.07, pa2 = ax + aw * 0.93, pay = ay - 8;
                        foreach (var d in e.Gotas)
                        {
                            if (bajo && d.X > pa1 && d.X < pa2 && d.Y > pay) continue;
                            g.DrawLine(pl, (float)d.X, (float)d.Y, (float)(d.X + vx * d.L / 8.0), (float)(d.Y + d.L));
                        }
                    }
                }
            }
            if (e.Rayo > 0)
            {
                using (var b = new SolidBrush(C(Math.Min(255, 24 * e.Rayo), 230, 235, 255))) g.FillRectangle(b, 404, 56, W - 408, 222);
                if (e.Rayo > 3)
                {
                    var rr = new Random(e.RayoX); int px = e.RayoX, py = 56;
                    using (var pr = new Pen(C(230, 250, 250, 255), 2))
                        while (py < 190) { int nx = px + rr.Next(-14, 15), ny = py + rr.Next(14, 26); g.DrawLine(pr, px, py, nx, ny); px = nx; py = ny; }
                }
            }
            if (e.Fx > 0) using (var b = new SolidBrush(C(Math.Min(255, 6 * e.Fx), 255, 250, 220))) g.FillRectangle(b, 404, 56, W - 408, 222);
            foreach (var pal in e.Letras)
            {
                double q = pal.T / (double)pal.Vida;
                int al = (int)(215 * Math.Max(0, Math.Min(1, Math.Min(q * 4.0, (1.0 - q) * 3.0))));
                if (al <= 0) continue;
                using (var f = FntP("Georgia", pal.Tam, FontStyle.Italic))
                {
                    using (var b = new SolidBrush(C((int)(al * 0.35), 20, 26, 56))) g.DrawString(pal.Txt, f, b, (float)pal.X + 1, (float)pal.Y + 1);
                    using (var b = new SolidBrush(C(al, 255, 255, 255))) g.DrawString(pal.Txt, f, b, (float)pal.X, (float)pal.Y);
                }
            }
            g.ResetClip();

            // la tarjeta del tiempo
            int tx = Tarjeta[0], ty = Tarjeta[1], tw = Tarjeta[2], th = Tarjeta[3];
            using (var b = new SolidBrush(C(70, 10, 14, 40))) g.FillRectangle(b, tx + 3, ty + 3, tw, th);
            using (var b = new SolidBrush(C(238, 248, 249, 253))) g.FillRectangle(b, tx, ty, tw, th);
            Color cab; string txtCab;
            if (llora) { cab = C(196, 40, 52); txtCab = "AVISO ROJO"; } else if (cielo == "vivos") { cab = C(63, 91, 217); txtCab = "CIELOS VIVOS"; } else { cab = C(38, 48, 92); txtCab = "EL TIEMPO"; }
            using (var b = new SolidBrush(cab)) g.FillRectangle(b, tx, ty, tw, 17);
            using (var fc = FntP("Georgia", 7.5, FontStyle.Bold)) g.DrawString(txtCab, fc, Brushes.White, tx + 5, ty + 2);
            bool on = App.Aj.Epilepsia || (ahora / 700) % 2 == 0;
            if (on) using (var b = new SolidBrush(C(255, 70, 70))) g.FillEllipse(b, tx + tw - 36, ty + 5, 7f, 7f);
            using (var f = FntP("Consolas", 6.5, FontStyle.Bold)) g.DrawString("REC", f, Brushes.White, tx + tw - 27, ty + 3);
            var tinta = C(30, 38, 74);
            if (llora)
            {
                if (portada == null) portada = Img(K.S("Portada"));
                if (portada != null) ImagenCubrir(g, portada, tx + 4, ty + 21, tw - 8, th - 54, 0.5f, 0.4f);
                using (var f = FntP("Georgia", 7, FontStyle.Bold)) using (var b = new SolidBrush(C(196, 40, 52))) g.DrawString("TORMENTA EN EL PLATÓ", f, b, tx + 5, ty + th - 31);
            }
            else
            {
                Icono(g, cielo, noche, tx + 6, ty + 22, 44, C(38, 48, 92));
                using (var f = FntP("Georgia", 22, FontStyle.Bold)) using (var b = new SolidBrush(tinta)) g.DrawString(e.Temp + "°", f, b, tx + 52, ty + 22);
                string desc = cielo == "vivos" ? "Cielos vivos" : e.Desc;
                using (var f = FntP("Georgia", 7.5, FontStyle.Italic)) using (var b = new SolidBrush(tinta)) g.DrawString(desc, f, b, new RectangleF(tx + 5, ty + 66, tw - 10, 24));
                string lug = e.Lugar.Length > 0 ? e.Lugar : e.Pedido != null ? "conectando..." : "sin conexión: a ojo";
                using (var f = FntP("Segoe UI", 6.5)) using (var b = new SolidBrush(C(110, 118, 150))) g.DrawString(lug, f, b, new RectangleF(tx + 5, ty + 89, tw - 10, 12));
                Icono(g, e.MCielo, false, tx + 5, ty + 101, 16, C(63, 91, 217));
                using (var f = FntP("Georgia", 7)) using (var b = new SolidBrush(tinta)) g.DrawString($"mañana  {e.Min}° / {e.Max}°", f, b, tx + 24, ty + 103);
            }
            using (var f = FntP("Georgia", 6.5, FontStyle.Italic)) using (var b = new SolidBrush(C(110, 118, 150))) g.DrawString("sin decir:", f, b, tx + 5, ty + th - 15);
            for (int i = 0; i < PalabrasMax; i++)
            {
                float gx = tx + 50 + i * 7.5f, gy = ty + th - 12;
                var col = i < e.Palabras ? (llora ? C(196, 40, 52) : C(63, 91, 217)) : C(210, 214, 228);
                using (var b = new SolidBrush(col)) g.FillEllipse(b, gx, gy, 5.5f, 7f);
            }
            // el paraguas para dárselo
            if (ParaguasVisible)
            {
                var r = ParaguasBtn; bool hover = ParaguasEnRaton();
                using (var b = new SolidBrush(C(70, 10, 14, 40))) g.FillRectangle(b, r[0] + 2, r[1] + 2, r[2], r[3]);
                using (var b = new SolidBrush(hover ? C(63, 91, 217) : C(238, 248, 249, 253))) g.FillRectangle(b, r[0], r[1], r[2], r[3]);
                var tc = hover ? Color.White : tinta;
                using (var b = new SolidBrush(tc))
                {
                    using (var f = FntP("Segoe UI Symbol", 12)) g.DrawString("☂", f, b, r[0] + 3, r[1] + 2);
                    using (var f = FntP("Georgia", 8, FontStyle.Italic)) g.DrawString("dale el paraguas", f, b, r[0] + 24, r[1] + 6);
                }
            }
            // el rótulo de última hora
            int by = 262, bx = 404, bw = W - 408;
            using (var b = new SolidBrush(C(238, 22, 28, 56))) g.FillRectangle(b, bx, by, bw, 15);
            string lab = llora ? "AVISO" : "ÚLTIMA HORA";
            using (var fl = FntP("Segoe UI", 7, FontStyle.Bold)) using (var ft = FntP("Segoe UI", 7))
            {
                float lw = g.MeasureString(lab, fl).Width + 8;
                g.SetClip(new Rectangle((int)(bx + lw), by, (int)(bw - lw), 15));
                e.TickerW = g.MeasureString(e.Ticker, ft).Width;
                g.DrawString(e.Ticker, ft, Brushes.White, (float)(bx + bw - e.TickerX), by + 1);
                g.ResetClip();
                using (var b = new SolidBrush(llora ? C(196, 40, 52) : C(63, 91, 217))) g.FillRectangle(b, bx, by, lw, 15);
                g.DrawString(lab, fl, Brushes.White, bx + 4, by + 1);
            }
        }

        // papel de periódico con letra de imprenta; al pasar el ratón, azul eléctrico
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(100, 116, 162) : C(136, 148, 182));
            using (var br = new SolidBrush(C(80, 10, 14, 40))) g.FillRectangle(br, 3 * Z, 3 * Z, W - 4 * Z, H - 4 * Z);
            using (var br = new SolidBrush(hover ? C(63, 91, 217) : enBarra ? C(38, 48, 92) : C(248, 249, 253))) g.FillRectangle(br, Z, Z, W - 4 * Z, H - 4 * Z);
            using (var p = new Pen(C(38, 48, 92), Z)) g.DrawRectangle(p, Z, Z, W - 4 * Z, H - 4 * Z);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover || enBarra ? Color.White : C(30, 38, 74))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
