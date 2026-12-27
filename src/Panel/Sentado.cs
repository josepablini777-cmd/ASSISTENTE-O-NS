// =====================================================================
//  PERSONAJE EN LA BARRA DE TAREAS (FUTURO.md #9) · versión 2 (22/12/2026)
//  El personaje de la skin, de pie encima de la barra de tareas. Solo skins con "Sentado" en skins.json.
//   - Cuándo sale (ajuste Sentado): "escondido" (con el panel escondido, de serie), "siempre" o "nunca".
//   - Nunca tapa tus ventanas: si una ocupa su sitio se agacha y solo asoma la cabeza (SentadoAsoma; si no, se esconde
//     del todo). Asomado se puede coger y pulsar; al hacerle caso sale entero 10 s (Salir). SentadoHuye (apagado de serie):
//     se esconde al acercar el ratón. Así era al principio y el usuario no podía cogerlo.
//   - Pantalla completa: en vídeos (navegadores y reproductores) se va; en juegos sale si SentadoJuegos.
//   - Se coge con el ratón, se lanza y cae rebotando. Si lo sueltas encima de una ventana, se queda de pie en su borde y la
//     sigue cuando la mueves (si la cierras, minimizas o tapas, se cae a la barra).
//   - Clic = reacciona. Doble clic = abre el panel. Clic derecho = menú. Frotar = acariciar.
//   - Vida propia: parpadea, mira hacia el ratón, mueve la boca al hablar, se duerme si no tocas el PC en 4 minutos,
//     baila con tu música (al ritmo si se sabe el BPM) y celebra lo que termina (Avisar, desde Bandeja.Globo).
//  Datos: { "Carpeta", "Alto" (px a 100 %), "Fps", "Vaiven", "Pixel" (pixel art), "Asoma" (parte que asoma, 0..1),
//           "Raro": "tele" (interferencias), "RaroSeg", "Caricias" }
//  Dibujos: skins\<skin>\barra\<cara>_NN.png. Obligatoria "normal"; las demás si las hay: izq, der, cerrados, feliz, y cada
//           una con "-habla" (boca abierta). Se hacen con herramientas_port\RecortarSentado2.cs.
//  Por dentro: X, Y = los pies en la pantalla. Una ventana "layered" (alfa por píxel; lo transparente deja pasar el clic),
//  sin foco (NOACTIVATE) ni Alt+Tab (TOOLWINDOW). El dibujo va directo a un DIB fijo: no se crea nada en cada cuadro.
//  Pruebas: EXE_SENTADO_PRUEBA = se pinta 7000 px a la izquierda y no mira ni el ratón ni las ventanas de verdad: usa
//           PruebaRaton, PruebaVentanas, PruebaInactivo, PruebaCompleta y PruebaMusica.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public class VentanaSentado : Form
    {
        public VentanaSentado()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Text = "c00lgui sentado";
        }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 /*LAYERED*/ | 0x80 /*TOOLWINDOW*/ | 0x08000000 /*NOACTIVATE*/ | 0x8 /*TOPMOST*/; return cp; }
        }
        protected override bool ShowWithoutActivation => true;
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }   // WM_MOUSEACTIVATE → MA_NOACTIVATE: un clic no le quita el foco a lo tuyo
            base.WndProc(ref m);
        }
    }

    public static class Sentado
    {
        class Flota { public string Txt; public double X, Y, VX, VY; public int T0, Ms; public float Tam; public Color Col; }
        public struct Vent { public IntPtr H; public Rectangle R; }

        // ---- a la vista de las pruebas ----
        public static VentanaSentado Ventana;
        public static Bitmap Cuadro => lienzo;       // lo último que se pintó (es el lienzo vivo: hay que copiarlo)
        public static bool PintadoOk;                // Windows aceptó el último cuadro (UpdateLayeredWindow)
        public static int Pintados;                  // cuántos cuadros se han pintado
        public static Point? PruebaRaton; public static List<Vent> PruebaVentanas = new List<Vent>(); public static int PruebaInactivo;
        public static string PruebaCompleta = ""; public static bool PruebaMusica;
        public static double X, Y;                   // los pies, en la pantalla
        public static double Hundido = 1;            // 0 = entero, 1 = escondido detrás de la barra
        public static string Cara = "normal";
        public static bool EnAire, Dormido, Bailando, Cogido, Tapado;
        public static bool SobreVentana => apoyo != IntPtr.Zero;
        public static int AltoSprite, AnchoSprite;

        static readonly Dictionary<string, List<Bitmap>> caras = new Dictionary<string, List<Bitmap>>();
        static string skinCargada; static double tamCargado;
        static int fps = 12, raroMs = 3000; static bool vaiven, tele; static double asoma = 0.46;
        static Timer reloj, vigia;
        static readonly Stopwatch sw = Stopwatch.StartNew(); static double ultimo;
        static double vx, vy, fase; static IntPtr apoyo; static Rectangle apoyoR; static bool soloSuelo, guardarAlCaer;
        static double aplasta, vAplasta, angulo;     // muelle: aplasta > 0 = más bajo y ancho
        static bool pulsado; static Point raton0; static double cogX, cogY; static readonly Queue<(double t, Point p)> rastro = new Queue<(double, Point)>();
        static string texto = ""; static List<string> lineas = new List<string>(); static float anchoTexto; static int inicioTexto, finTexto;
        static int proxFrase, proxRaro, proxParpadeo, finParpadeo, finFeliz, finRaro, inicioRaro, inicioGiro = -1, huyeHasta, enteroHasta, proxMirar, proxNota, proxMundo, saltitos, dirSalto = 1;
        static string mira = "normal"; static double hundidoMeta;
        static readonly List<Flota> flotan = new List<Flota>();
        static bool dichoHola, enJuego; static Screen pantalla; static string ultimaClave = "";
        static int frotarX, frotarDir, frotarAcum, frotarN, frotarIni;
        static List<Vent> ventanas = new List<Vent>();
        static readonly Random azar = new Random();
        const double Gravedad = 2600; const int DormirMs = 240000, Lejos = 7000;

        static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_SENTADO_PRUEBA"));
        static float Dpi => Math.Max(1f, App.DpiBase);
        static int Ahora => App.Ahora;

        public static bool Visible => Ventana != null && !Ventana.IsDisposed && Ventana.Visible;
        public static string Texto => texto;
        public static bool Raro_ => Ahora - finRaro < 0;
        public static bool Feliz => Ahora - finFeliz < 0;
        /// se le ve por lo menos la cabeza (si no, los avisos salen en el globo de Windows)
        public static bool SeVe => Visible && Hundido < 0.8;
        public static Dictionary<string, object> Datos(string skin) =>
            skin != null && App.Skins != null && App.Skins.TryGetValue(skin, out var k) ? D.Dic(k["Sentado"]) : null;
        public static bool TieneSkin(string skin) => Datos(skin) != null;

        // ================= cuándo sale =================
        /// mira si tiene que estar (skin, ajuste, panel escondido, pantalla completa) y lo pone o lo quita
        public static void Actualizar()
        {
            try
            {
                var p = App.Panel;
                string modo = App.Aj?.Sentado ?? "escondido", completa = PantallaCompleta(); var pa = Pantallas.Avisos(); bool cambia = pantalla != null && pa.DeviceName != pantalla.DeviceName; pantalla = pa;
                if (completa != "" && !Prueba && Screen.FromHandle(GetForegroundWindow()).DeviceName != pa.DeviceName) completa = "";   // lo de pantalla completa está en la otra: aquí no molesta
                enJuego = completa == "juego" && App.Aj.SentadoJuegos;
                bool quiere = p != null && !p.IsDisposed && modo != "nunca" && TieneSkin(p.SkinNombre)
                              && (modo == "siempre" || p.Escondido) && (completa == "" || enJuego);
                if (!quiere) { if (Visible) { Soltar(); Ventana.Hide(); } return; }
                if (skinCargada != p.SkinNombre || tamCargado != Tam) Cargar(p.SkinNombre);
                if (!caras.ContainsKey("normal")) { if (Visible) Ventana.Hide(); return; }
                if (Ventana == null || Ventana.IsDisposed) Crear();
                if (cambia && Ventana.Visible && !Cogido) { ALaEsquina(); Mundo(true); }   // se muda a la otra pantalla
                if (!Ventana.Visible)
                {
                    ALaEsquina(); Hundido = 1; enteroHasta = Ahora; Dormido = false; flotan.Clear(); texto = "";
                    Mundo(true);
                    Ventana.Show(); ultimo = sw.Elapsed.TotalSeconds; Pintar(true); reloj.Start();
                }
            }
            catch (Exception ex) { App.Log("sentado", ex); }
        }
        static double Tam => Math.Max(0.5, Math.Min(2, App.Aj?.SentadoTam ?? 1));

        /// dice algo en el bocadillo si está a la vista (true = lo ha dicho)
        public static bool Decir(string t)
        {
            if (!Visible || string.IsNullOrEmpty(t)) return false;
            t = t.Replace("{usuario}", Estilo.PcUsuario).Replace("\r", "").Replace("\n", " ");
            Partir(t);
            texto = string.Join("\n", lineas); inicioTexto = Ahora;
            finTexto = inicioTexto + texto.Length * 28 + 3500 + texto.Length * 45;
            Pintar(true);
            return true;
        }
        public static bool DecirUnaVez(string t) { if (dichoHola || !Visible) return false; dichoHola = true; return Decir(t); }

        /// un aviso del programa (descarga terminada...): lo dice y, si es bueno, lo celebra
        public static bool Avisar(string t)
        {
            if (!SeVe || !Decir(t)) return false;
            Despertar(false);
            var m = t.ToLowerInvariant();
            if (new[] { "terminad", "descargad", "listo", "exportad", "extraíd", "separad", "gratis" }.Any(m.Contains) && !new[] { "sospechoso", "error", "fallo", "no se ha" }.Any(m.Contains))
            {
                finFeliz = Ahora + 2600; Saltar(46);
                for (int i = 0; i < 7; i++) Flotar("★", (azar.NextDouble() - 0.5) * AnchoSprite, -AltoSprite * (0.4 + azar.NextDouble() * 0.5), (azar.NextDouble() - 0.5) * 160, -90 - azar.Next(70), 1100, 17, Color.FromArgb(255, 205, 40), i * 70);
            }
            return true;
        }

        // ================= lo que hace =================
        static readonly string[] CariciasDeSerie = { "¡Jiji! Eso hace cosquillas.", "Otra vez, otra vez.", "Vale, vale, ya me caes bien.", "Mmm... qué a gusto." };
        public static void Acariciar()
        {
            if (!Visible) return; Salir();
            Despertar(false);
            bool ya = Feliz; finFeliz = Ahora + 1900; vAplasta += 1.6;
            for (int i = 0; i < 5; i++) Flotar("♥", ((i * 3) % 5 - 2) * 0.2 * AnchoSprite, -AltoSprite * 0.75, 0, -75, 1100, 20 + i % 3 * 5, Color.FromArgb(255, 70, 120), i * 150);
            if (!ya) { var l = D.Lista(D.Get(Datos(skinCargada), "Caricias")); Decir(App.Azar(l.Count > 0 ? l : CariciasDeSerie.ToList())); }
        }

        /// un clic: salta, gira o se alegra, y a veces dice una de sus frases de clic
        public static void Toque()
        {
            if (!Visible) return; Salir();
            if (Dormido) { Despertar(true); return; }
            int r = azar.Next(3);
            if (r == 0) Saltar(34); else if (r == 1) Girar(); else { finFeliz = Ahora + 1300; vAplasta += 2.2; }
            if (Ahora - finTexto > 0 || texto == "")
            {
                var k = App.Panel?.Sk; var l = k?.Clic?.Count > 0 ? k.Clic : k?.Idle;
                if (l != null && l.Count > 0) Decir(App.Azar(l));
            }
        }

        /// "¡Haz algo!": saltitos, un salto con vuelta o su momento raro
        public static void HazAlgo()
        {
            if (!Visible) return; Salir();
            Despertar(false);
            int r = azar.Next(tele ? 3 : 2);
            if (r == 2) { Raro(); return; }
            if (r == 0) { saltitos = 4; dirSalto = X > Zona().Left + Zona().Width / 2.0 ? -1 : 1; Saltito(); }
            else { Saltar(80); Girar(); }
            var k = App.Panel?.Sk; var l = k?.Idle?.Count > 0 ? k.Idle : k?.Frases;
            if (l != null && l.Count > 0) Decir(App.Azar(l));
            proxFrase = Ahora + azar.Next(180, 420) * 1000;
        }

        /// Static Miku: interferencias de tele (en blanco y negro y a trozos). Modo seguro: solo en blanco y negro
        public static bool Raro()
        {
            if (!Visible || !tele || Raro_) return false;
            inicioRaro = Ahora; finRaro = inicioRaro + raroMs; texto = "";
            proxRaro = finRaro + azar.Next(300, 900) * 1000;
            return true;
        }
        /// le has hecho caso: sale entero un rato aunque haya una ventana en su sitio
        static void Salir() { enteroHasta = Ahora + 10000; }
        static void Girar() { if (inicioGiro < 0) inicioGiro = Ahora; }
        static void Saltar(double alto) { if (EnAire || Cogido || Hundido > 0.3) { vAplasta -= 2; return; } vy = -Math.Sqrt(2 * Gravedad * alto * Dpi); EnAire = true; }
        static void Saltito() { if (Hundido > 0.3) { saltitos = 0; return; } saltitos--; Saltar(16); vx = dirSalto * 95 * Dpi; }
        static void Despertar(bool habla)
        {
            if (!Dormido) return;
            Dormido = false; Saltar(22); Flotar("!", 0, -AltoSprite * 1.02, 0, -30, 700, 30, Color.FromArgb(255, 205, 40));
            if (habla && !NoMolestar.Activo) Decir(App.Azar(new List<string> { "¿Eh? No estaba durmiendo.", "Cinco minutitos más...", "¡Ah! Ya estás aquí.", "Zzz... ¿qué? ¿Qué pasa?" }));
        }
        static void Flotar(string t, double x, double y, double fx, double fy, int ms, float tam, Color c, int retraso = 0) =>
            flotan.Add(new Flota { Txt = t, X = x, Y = y, VX = fx, VY = fy, T0 = Ahora + retraso, Ms = ms, Tam = tam, Col = c });

        // ================= cogerlo con el ratón =================
        public static void Coger(Point p) { pulsado = true; raton0 = p; cogX = X - p.X; cogY = Y - p.Y; rastro.Clear(); }
        public static void Mover(Point p)
        {
            if (!pulsado) return;
            if (!Cogido)
            {
                if (Math.Abs(p.X - raton0.X) < 6 && Math.Abs(p.Y - raton0.Y) < 6) return;
                Cogido = true; Dormido = false; EnAire = false; apoyo = IntPtr.Zero; saltitos = 0; vx = vy = 0;
                cogY += Hundido * AltoSprite; Hundido = 0;   // si estaba asomado, sale entero
            }
            rastro.Enqueue((sw.Elapsed.TotalSeconds, p));
            while (rastro.Count > 2 && sw.Elapsed.TotalSeconds - rastro.Peek().t > 0.1) rastro.Dequeue();
            X = p.X + cogX; Y = p.Y + cogY; Encerrar();
        }
        /// lo suelta. true = era un clic (no se había movido)
        public static bool Soltar()
        {
            if (!pulsado) return false;
            pulsado = false;
            if (!Cogido) return true;
            Cogido = false; EnAire = true; soloSuelo = false; guardarAlCaer = true; Salir();
            if (rastro.Count > 1)
            {
                var a = rastro.Peek(); var b = rastro.Last(); double dt = Math.Max(0.02, sw.Elapsed.TotalSeconds - a.t), max = 2200 * Dpi;
                vx = Math.Max(-max, Math.Min(max, (b.p.X - a.p.X) / dt)); vy = Math.Max(-max, Math.Min(max, (b.p.Y - a.p.Y) / dt));
            }
            return false;
        }
        static void Frotar(Point p)
        {
            int dx = p.X - frotarX, dir = Math.Sign(dx); frotarX = p.X; if (dx == 0) return;
            if (Ahora - frotarIni > 1500) { frotarN = 0; frotarIni = Ahora; }
            if (dir == frotarDir) { frotarAcum += Math.Abs(dx); return; }
            if (frotarAcum >= (int)(6 * Dpi)) frotarN++;
            frotarDir = dir; frotarAcum = Math.Abs(dx);
            if (frotarN >= 4) { frotarN = 0; Acariciar(); }
        }

        // ================= montar =================
        public static void Quitar()
        {
            try { reloj?.Stop(); vigia?.Stop(); } catch { }
            if (Ventana != null && !Ventana.IsDisposed) { try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null; SoltarLienzo();
        }

        static void Cargar(string skin)
        {
            foreach (var l in caras.Values) foreach (var b in l) b.Dispose();
            caras.Clear(); skinCargada = skin; tamCargado = Tam; texto = ""; ultimaClave = ""; finRaro = Ahora; Dormido = false; EnAire = false; apoyo = IntPtr.Zero; saltitos = 0;
            var d = Datos(skin); if (d == null) return;
            fps = Math.Max(1, D.Int(D.Get(d, "Fps"), 12)); vaiven = D.Bool(D.Get(d, "Vaiven")); asoma = D.Num(D.Get(d, "Asoma"), 0.46);
            tele = D.Str(D.Get(d, "Raro")) == "tele"; raroMs = (int)(D.Num(D.Get(d, "RaroSeg"), 3) * 1000);
            AltoSprite = (int)Math.Round(D.Num(D.Get(d, "Alto"), 150) * Dpi * Tam);
            var carpeta = App.Ruta(D.Str(D.Get(d, "Carpeta")) ?? "");
            if (!Directory.Exists(carpeta)) return;
            // se leen todas y se recortan por la misma caja (los pies quedan justo en el borde de abajo)
            var crudas = new List<(string cara, int[] px, int w, int h)>(); var caja = Rectangle.Empty;
            foreach (var f in Directory.GetFiles(carpeta, "*.png").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                try
                {
                    var nom = Path.GetFileNameWithoutExtension(f); int g = nom.LastIndexOf('_'); if (g < 0) continue;
                    using (var org = new Bitmap(f)) using (var b = org.Clone(new Rectangle(0, 0, org.Width, org.Height), PixelFormat.Format32bppArgb))
                    {
                        var px = Leer(b); int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
                        for (int i = 0; i < px.Length; i++) if (((px[i] >> 24) & 255) > 40) { int x = i % b.Width, y = i / b.Width; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                        if (x1 < 0) continue;
                        var c = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); caja = caja.IsEmpty ? c : Rectangle.Union(caja, c);
                        crudas.Add((nom.Substring(0, g), px, b.Width, b.Height));
                    }
                }
                catch (Exception ex) { App.Log("sentado cuadro " + f, ex); }
            if (crudas.Count == 0) return;
            AnchoSprite = Math.Max(1, (int)Math.Round(caja.Width * (double)AltoSprite / caja.Height));
            foreach (var (cara, px, w, h) in crudas)
            {
                if (!caras.TryGetValue(cara, out var l)) caras[cara] = l = new List<Bitmap>();
                l.Add(PorAreas(px, w, h, caja, AnchoSprite, AltoSprite));
            }
            proxFrase = Ahora + azar.Next(150, 300) * 1000; proxRaro = Ahora + azar.Next(240, 600) * 1000; proxParpadeo = Ahora + 2000;
            if (Ventana != null && !Ventana.IsDisposed) { HacerLienzo(); ALaEsquina(); }
        }

        static int[] Leer(Bitmap b)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px;
        }
        // cambiar de tamaño por áreas (alfa premultiplicado): el pixel art sale nítido a cualquier tamaño y lo demás con el borde suave
        static Bitmap PorAreas(int[] px, int w, int h, Rectangle r, int W, int H)
        {
            var o = new int[W * H]; double kx = r.Width / (double)W, ky = r.Height / (double)H, area = kx * ky;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double A = 0, R = 0, G = 0, B = 0, y0 = y * ky, y1 = y0 + ky, x0 = x * kx, x1 = x0 + kx;
                    for (int j = (int)y0; j < y1 && r.Y + j < h; j++)
                    {
                        double py = Math.Min(j + 1, y1) - Math.Max(j, y0); if (py <= 0) continue;
                        for (int i = (int)x0; i < x1 && r.X + i < w; i++)
                        {
                            double p = (Math.Min(i + 1, x1) - Math.Max(i, x0)) * py; if (p <= 0) continue;
                            int c = px[(r.Y + j) * w + r.X + i]; double a = p * ((c >> 24) & 255) / 255.0; if (a == 0) continue;
                            A += a; R += a * ((c >> 16) & 255); G += a * ((c >> 8) & 255); B += a * (c & 255);
                        }
                    }
                    if (A > 0) o[y * W + x] = Oct(255 * A / area) << 24 | Oct(R / area) << 16 | Oct(G / area) << 8 | Oct(B / area);
                }
            var b = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
            var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(o, 0, d.Scan0, o.Length); b.UnlockBits(d);
            return b;
        }
        static int Oct(double v) => Math.Max(0, Math.Min(255, (int)Math.Round(v)));

        static void Crear()
        {
            Ventana = new VentanaSentado();
            HacerLienzo();
            Ventana.MouseDown += (s, e) => Seguro(() =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (e.Clicks == 2) { pulsado = false; Abrir(); return; }
                Coger(Cursor.Position);
            });
            Ventana.MouseMove += (s, e) => Seguro(() => { if (e.Button == MouseButtons.None) Frotar(Cursor.Position); else if (e.Button == MouseButtons.Left) Mover(Cursor.Position); });
            Ventana.MouseUp += (s, e) => Seguro(() =>
            {
                if (e.Button == MouseButtons.Right) { Menu(); return; }
                if (e.Button == MouseButtons.Left && Soltar()) Toque();
            });
            Ventana.MouseCaptureChanged += (s, e) => Seguro(() => { if (Cogido && !Ventana.Capture) Soltar(); });
            if (reloj != null) { reloj.Dispose(); vigia.Dispose(); }
            reloj = new Timer { Interval = 30 };
            reloj.Tick += (s, e) => Seguro(Paso);
            vigia = new Timer { Interval = 1000 };
            vigia.Tick += (s, e) => Seguro(Vigilar);
            vigia.Start();
        }

        static Rectangle Zona() => (pantalla ?? Screen.PrimaryScreen).WorkingArea;
        static int Suelo => enJuego ? (pantalla ?? Screen.PrimaryScreen).Bounds.Bottom : Zona().Bottom;
        static void ALaEsquina()
        {
            var z = Zona();
            X = App.Aj.SentadoX >= 0 && App.Aj.SentadoX <= 1 ? z.Left + App.Aj.SentadoX * z.Width : z.Right - AnchoSprite / 2.0 - 40 * Dpi;
            Y = Suelo; vx = vy = 0; EnAire = false; apoyo = IntPtr.Zero; saltitos = 0; Encerrar();
        }
        static void Encerrar()
        {
            var z = Zona(); double m = AnchoSprite * 0.5;
            X = Math.Max(z.Left + m, Math.Min(X, z.Right - m)); Y = Math.Max(z.Top + AltoSprite * 0.5, Math.Min(Y, Suelo));
        }
        static void Abrir() { var p = App.Panel; if (p == null || p.IsDisposed) return; p.Reaparecer(); Actualizar(); }

        static void Menu()
        {
            var m = new ContextMenuStrip { ShowCheckMargin = true, ShowImageMargin = false };
            var negrita = new Font(m.Font, FontStyle.Bold);
            m.Items.Add("♥ Acariciar", null, (s, e) => Seguro(Acariciar)).Font = negrita;
            m.Items.Add("¡Haz algo!", null, (s, e) => Seguro(HazAlgo)).Font = negrita;
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Abrir el panel (doble clic)", null, (s, e) => Seguro(Abrir));
            var cuando = new ToolStripMenuItem("¿Cuándo sale?");
            foreach (var (t, v) in new[] { ("Cuando escondo el panel", "escondido"), ("Siempre", "siempre") })
            { var vv = v; cuando.DropDownItems.Add(new ToolStripMenuItem(t, null, (s, e) => Seguro(() => Poner(vv))) { Checked = App.Aj.Sentado == v }); }
            m.Items.Add(cuando);
            var tam = new ToolStripMenuItem("Tamaño");
            foreach (var (t, v) in new[] { ("Pequeño", 0.7), ("Normal", 1.0), ("Grande", 1.4) })
            { var vv = v; tam.DropDownItems.Add(new ToolStripMenuItem(t, null, (s, e) => Seguro(() => PonerTam(vv))) { Checked = Math.Abs(App.Aj.SentadoTam - v) < 0.01 }); }
            m.Items.Add(tam);
            m.Items.Add(new ToolStripMenuItem("Asomarme cuando una ventana ocupa mi sitio", null, (s, e) => Seguro(() => PonerAsoma(!App.Aj.SentadoAsoma))) { Checked = App.Aj.SentadoAsoma });
            m.Items.Add(new ToolStripMenuItem("Esconderme si acercas el ratón (cuando me asomo)", null, (s, e) => Seguro(() => { App.Aj.SentadoHuye = !App.Aj.SentadoHuye; App.Aj.Guardar(); })) { Checked = App.Aj.SentadoHuye });
            m.Items.Add(new ToolStripMenuItem("Salir también encima de juegos", null, (s, e) => Seguro(() => PonerJuegos(!App.Aj.SentadoJuegos))) { Checked = App.Aj.SentadoJuegos });
            m.Items.Add("Volver a la esquina", null, (s, e) => Seguro(() => { App.Aj.SentadoX = -1; App.Aj.Guardar(); ALaEsquina(); Pintar(true); }));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Quitar el personaje de la barra", null, (s, e) => Seguro(() => Poner("nunca")));
            m.Closed += (s, e) => { try { Ventana?.BeginInvoke((Action)(() => { m.Dispose(); negrita.Dispose(); })); } catch { } };
            m.Show(Cursor.Position);
        }

        public static void Poner(string modo)
        {
            App.Aj.Sentado = modo; App.Aj.Guardar(); Actualizar();
            if (modo == "nunca") Bandeja.Globo("Vale, me voy de la barra. Me vuelves a poner desde el icono del reloj → Personaje en la barra.");
        }
        public static void PonerJuegos(bool si) { App.Aj.SentadoJuegos = si; App.Aj.Guardar(); Actualizar(); }
        public static void PonerAsoma(bool si) { App.Aj.SentadoAsoma = si; App.Aj.Guardar(); Mundo(true); }
        public static void PonerTam(double t) { App.Aj.SentadoTam = t; App.Aj.Guardar(); Actualizar(); if (Visible) Pintar(true); }

        // ================= lo que hay alrededor =================
        static Point Raton => Prueba ? PruebaRaton ?? new Point(0, 0) : Cursor.Position;
        static int Inactivo
        {
            get
            {
                if (Prueba) return PruebaInactivo;
                var u = new LASTINPUTINFO { cbSize = 8 }; return GetLastInputInfo(ref u) ? unchecked(Environment.TickCount - (int)u.dwTime) : 0;
            }
        }
        static bool Musica_ => Prueba ? PruebaMusica : Musica.Sonando;

        // cada 250 ms: qué ventanas hay y si alguna ocupa su sitio
        static void Mundo(bool ya = false)
        {
            if (!ya && Ahora - proxMundo < 0) return;
            proxMundo = Ahora + 250;
            ventanas = enJuego ? new List<Vent>() : Prueba ? PruebaVentanas.ToList() : LeerVentanas();
            if (apoyo != IntPtr.Zero)
            {
                int i = ventanas.FindIndex(v => v.H == apoyo);
                bool bien = i >= 0 && Cabe(ventanas[i], i) && !ventanas.Take(i).Any(v => v.R.IntersectsWith(Cuerpo(Y)));
                if (!bien && !Cogido) { apoyo = IntPtr.Zero; EnAire = true; soloSuelo = true; vx = 0; }
            }
            Tapado = ventanas.Any(v => v.R.IntersectsWith(Cuerpo(Suelo)));
        }
        static Rectangle Cuerpo(double pies) { int w = (int)(AnchoSprite * 0.6); return new Rectangle((int)X - w / 2, (int)pies - AltoSprite, w, AltoSprite - (int)(4 * Dpi)); }
        // ¿se puede estar de pie en el borde de arriba de esta ventana, aquí? (i = su puesto: las de antes están por encima)
        static bool Cabe(Vent v, int i) =>
            v.R.Top - Zona().Top >= AltoSprite + 60 * Dpi && X > v.R.Left + 8 && X < v.R.Right - 8 && v.R.Top < Suelo - 20 && !ventanas.Take(i).Any(o => o.R.Contains((int)X, v.R.Top + 2));

        static List<Vent> LeerVentanas()
        {
            var l = new List<Vent>(); var mia = Ventana != null && Ventana.IsHandleCreated ? Ventana.Handle : IntPtr.Zero;
            var sb = new System.Text.StringBuilder(80);
            EnumWindows((h, _) =>
            {
                if (h == mia || !IsWindowVisible(h) || IsIconic(h) || GetWindowTextLength(h) == 0) return true;
                if ((GetWindowLong(h, -20) & (0x80 | 0x08000000 | 0x20)) != 0) return true;      // herramienta, sin foco o que deja pasar el clic (menús, capas de juegos)
                if (DwmGetWindowAttribute(h, 14, out int oculta, 4) == 0 && oculta != 0) return true;   // apps de la Tienda dormidas, otros escritorios
                sb.Length = 0; GetClassName(h, sb, 80); var c = sb.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow") return true;
                var r = Marco(h); if (r.Width < 120 || r.Height < 60) return true;
                l.Add(new Vent { H = h, R = r });
                return true;
            }, IntPtr.Zero);
            return l;
        }
        static Rectangle Marco(IntPtr h)   // sin la sombra invisible de Windows
        {
            if (DwmGetWindowAttribute(h, 9, out RECT r, 16) != 0 && !GetWindowRect(h, out r)) return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        // "" = no hay nada a pantalla completa en ninguna pantalla; "video" o "juego"
        internal static readonly HashSet<string> DeVideo = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "msedgewebview2", "vlc", "mpv", "mpc-hc", "mpc-hc64", "mpc-be64", "PotPlayerMini64", "Microsoft.Media.Player", "Video.UI", "wmplayer", "Netflix", "ApplicationFrameHost", "POWERPNT", "PhotosApp", "Photos" };
        static IntPtr ultimaFg; static string ultimaClase = "";
        /// lo mismo, para otros (los avisos de juegos gratis esperan)
        public static string Completa() => PantallaCompleta();
        static string PantallaCompleta()
        {
            if (Prueba) return PruebaCompleta;
            try
            {
                if (SHQueryUserNotificationState(out int estado) == 0) { if (estado == 3) return "juego"; if (estado == 4) return "video"; }   // DirectX en exclusiva; presentación
                var fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || (Ventana != null && Ventana.IsHandleCreated && fg == Ventana.Handle) || !IsWindowVisible(fg)) return "";
                var sb = new System.Text.StringBuilder(80); GetClassName(fg, sb, 80); var c = sb.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow") return "";
                if (!GetWindowRect(fg, out RECT r)) return "";
                var sc = Screen.FromHandle(fg).Bounds;
                if (r.Left > sc.Left || r.Top > sc.Top || r.Right < sc.Right || r.Bottom < sc.Bottom) { ultimaFg = IntPtr.Zero; return ""; }
                if (fg != ultimaFg)
                {
                    ultimaFg = fg; GetWindowThreadProcessId(fg, out int pid);
                    using (var yo = Process.GetCurrentProcess()) using (var p = Process.GetProcessById(pid))
                        ultimaClase = pid == yo.Id || DeVideo.Contains(p.ProcessName) ? "video" : "juego";
                }
                return ultimaClase;
            }
            catch { return ""; }
        }

        // cada segundo: pantalla completa, frases sueltas, momento raro, dormirse
        static void Vigilar()
        {
            Actualizar();
            if (!Visible) { reloj.Stop(); return; }
            if (!Prueba) SetWindowPos(Ventana.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // siempre encima (ya se agacha él si molesta)
            bool libre = texto == "" && !Cogido && !Dormido && !Raro_;
            if (Ahora - proxFrase > 0)
            {
                proxFrase = Ahora + azar.Next(180, 420) * 1000;
                if (libre && !NoMolestar.Activo && Hundido < 0.1)
                {
                    var k = App.Panel?.Sk; var l = k?.Idle?.Count > 0 ? k.Idle : k?.Frases;
                    if (l != null && l.Count > 0) Decir(App.Azar(l));
                }
            }
            if (tele && Ahora - proxRaro > 0) { proxRaro = Ahora + azar.Next(300, 900) * 1000; if (libre) Raro(); }
        }

        // ================= un paso de la animación =================
        static void Paso()
        {
            if (!Visible) return;
            double t = sw.Elapsed.TotalSeconds, dt = Math.Max(0.001, Math.Min(0.05, t - ultimo)); ultimo = t;
            Mundo();
            Moverse(dt);
            Agacharse(dt);
            Animo(dt);
            Pintar(false);
            bool rapido = Cogido || EnAire || inicioGiro >= 0 || Math.Abs(aplasta) > 0.004 || Math.Abs(vAplasta) > 0.05 || Math.Abs(Hundido - hundidoMeta) > 0.003 || flotan.Count > 0;
            int iv = rapido ? 15 : Dormido ? 60 : 30;
            if (reloj.Interval != iv) reloj.Interval = iv;
        }

        static void Moverse(double dt)
        {
            if (Cogido)
            {
                double v = rastro.Count > 1 ? (rastro.Last().p.X - rastro.Peek().p.X) / Math.Max(0.03, sw.Elapsed.TotalSeconds - rastro.Peek().t) : 0;
                angulo += (Math.Max(-24, Math.Min(24, v * 0.03 / Dpi)) - angulo) * Math.Min(1, dt * 9);
                while (rastro.Count > 0 && sw.Elapsed.TotalSeconds - rastro.Peek().t > 0.15) rastro.Dequeue();
                return;
            }
            angulo += -angulo * Math.Min(1, dt * 12); if (Math.Abs(angulo) < 0.3) angulo = 0;
            if (apoyo != IntPtr.Zero && !EnAire)   // va con la ventana
            {
                int i = Prueba ? PruebaVentanas.FindIndex(v => v.H == apoyo) : -1;
                var r = Prueba ? (i >= 0 ? PruebaVentanas[i].R : Rectangle.Empty) : IsWindowVisible(apoyo) && !IsIconic(apoyo) ? Marco(apoyo) : Rectangle.Empty;
                if (r.IsEmpty) { apoyo = IntPtr.Zero; EnAire = true; soloSuelo = true; }
                else { X += r.Left - apoyoR.Left; Y = r.Top; if (r.Left != apoyoR.Left) Encerrar(); apoyoR = r; }
            }
            else if (!EnAire) Y = Suelo;
            if (!EnAire) return;
            double y0 = Y; vy += Gravedad * Dpi * dt; X += vx * dt; Y += vy * dt;
            var z = Zona(); double m = AnchoSprite * 0.5;
            if (X < z.Left + m) { X = z.Left + m; vx = Math.Abs(vx) * 0.5; } else if (X > z.Right - m) { X = z.Right - m; vx = -Math.Abs(vx) * 0.5; }
            if (Y < z.Top + AltoSprite * 0.5) { Y = z.Top + AltoSprite * 0.5; vy = Math.Abs(vy) * 0.3; }
            double piso = Suelo; IntPtr en = IntPtr.Zero; var enR = Rectangle.Empty;
            if (vy > 0)
                if (apoyo != IntPtr.Zero) { if (X > apoyoR.Left && X < apoyoR.Right) { piso = apoyoR.Top; en = apoyo; enR = apoyoR; } }
                else if (!soloSuelo) for (int i = 0; i < ventanas.Count; i++) { var v = ventanas[i]; if (y0 <= v.R.Top + 1 && Y >= v.R.Top && Cabe(v, i)) { piso = v.R.Top; en = v.H; enR = v.R; break; } }
            if (Y < piso || vy <= 0) return;
            // toca el suelo: rebota si venía fuerte
            Y = piso; vAplasta += Math.Min(5, vy / (320 * Dpi)); apoyo = en; apoyoR = enR;
            if (vy > 520 * Dpi && saltitos == 0) { vy = -vy * 0.34; vx *= 0.6; return; }
            vy = 0; vx = 0; EnAire = false; soloSuelo = false;
            if (guardarAlCaer) { guardarAlCaer = false; if (apoyo == IntPtr.Zero) { App.Aj.SentadoX = Math.Round((X - z.Left) / z.Width, 4); App.Aj.Guardar(); } }
            Mundo(true);
            if (saltitos > 0) Saltito();
        }

        // detrás de la barra: entero (0), asomado o escondido (1)
        static void Agacharse(double dt)
        {
            bool abajo = !EnAire && !Cogido && apoyo == IntPtr.Zero && Tapado && !enJuego;
            hundidoMeta = 0;
            if (abajo)
            {
                var p = Raton; bool entero = Ahora - enteroHasta < 0; int marg = (int)((App.Aj.SentadoHuye && !entero ? 45 : 4) * Dpi), visto = (int)(AltoSprite * (entero ? 1 : asoma));
                bool cerca = new Rectangle((int)X - AnchoSprite / 2 - marg, Suelo - visto - marg, AnchoSprite + 2 * marg, visto + marg + (int)(8 * Dpi)).Contains(p);
                if (cerca && entero) enteroHasta = Math.Max(enteroHasta, Ahora + 3000);   // mientras juegas con él no se agacha
                else if (cerca && App.Aj.SentadoHuye) huyeHasta = Ahora + 1200;
                hundidoMeta = entero ? 0 : App.Aj.SentadoAsoma && Ahora - huyeHasta > 0 ? 1 - asoma : 1;
            }
            Hundido += (hundidoMeta - Hundido) * Math.Min(1, dt * (hundidoMeta > Hundido ? 16 : 7));
            if (Math.Abs(Hundido - hundidoMeta) < 0.003) Hundido = hundidoMeta;
        }

        static double golpe;   // 0..1 = parte del compás (bailando)
        static int compas;
        static void Animo(double dt)
        {
            vAplasta += (-aplasta * 420 - vAplasta * 17) * dt; aplasta = Math.Max(-0.18, Math.Min(0.24, aplasta + vAplasta * dt));   // muelle
            if (Math.Abs(aplasta) < 0.002 && Math.Abs(vAplasta) < 0.03) aplasta = vAplasta = 0;
            int inact = Inactivo;
            Bailando = Musica_ && !Cogido && !EnAire && !Raro_;
            if (!Dormido && !Bailando && !Cogido && !EnAire && texto == "" && inact > DormirMs) { Dormido = true; proxNota = Ahora + 800; }
            else if (Dormido && (inact < 1500 || Musica_)) Despertar(Hundido < 0.1 && azar.Next(3) == 0);
            if (Bailando)
            {
                double b = Prueba ? sw.Elapsed.TotalSeconds * 2 : Musica.Golpes(); compas = (int)Math.Floor(b); golpe = b - compas;
                if (Ahora - proxNota > 0) { proxNota = Ahora + 1400 + azar.Next(1200); Flotar(azar.Next(2) == 0 ? "♪" : "♫", (azar.Next(2) * 2 - 1) * AnchoSprite * 0.45, -AltoSprite * 0.7, azar.Next(-20, 21), -45, 1300, 20, Tema.TC(255)); }
            }
            else if (Dormido && Ahora - proxNota > 0) { proxNota = Ahora + 1700; Flotar("z", AnchoSprite * 0.25, -AltoSprite * 0.85, 14, -26, 1900, 19, Color.White); }
            fase += dt * fps * (Bailando ? 1.5 : Dormido ? 0.35 : 1);
            if (Ahora - proxParpadeo > 0) { finParpadeo = Ahora + 130; proxParpadeo = Ahora + (azar.Next(6) == 0 ? 300 : azar.Next(2400, 6000)); }
            if (Ahora - proxMirar > 0)
            {
                proxMirar = Ahora + 250; double dx = Raton.X - X;
                mira = Math.Abs(dx) < AnchoSprite * 0.8 ? "normal" : dx < 0 ? "izq" : "der";
            }
            flotan.RemoveAll(f => Ahora - f.T0 > f.Ms);
            if (texto != "" && Ahora - finTexto > 0) texto = "";
            if (inicioGiro >= 0 && Ahora - inicioGiro > 480) inicioGiro = -1;
        }

        // ================= pintar =================
        static Bitmap lienzo; static IntPtr dcLienzo, dib, viejoDib;
        static int MargenAbajo => (int)(8 * Dpi);
        static int AnchoB => (int)(250 * Dpi);   // el bocadillo, como mucho

        static void HacerLienzo()
        {
            SoltarLienzo();
            int W = Math.Max(2 * AnchoB, (int)(AnchoSprite * 1.6)), H = (int)(AltoSprite * 1.15) + (int)(130 * Dpi) + MargenAbajo;
            var bi = new BITMAPINFOHEADER { biSize = 40, biWidth = W, biHeight = -H, biPlanes = 1, biBitCount = 32 };
            dcLienzo = CreateCompatibleDC(IntPtr.Zero);
            dib = CreateDIBSection(dcLienzo, ref bi, 0, out IntPtr bits, IntPtr.Zero, 0);
            viejoDib = SelectObject(dcLienzo, dib);
            lienzo = new Bitmap(W, H, W * 4, PixelFormat.Format32bppPArgb, bits);
            Ventana.Size = new Size(W, H); ultimaClave = "";
        }
        static void SoltarLienzo()
        {
            lienzo?.Dispose(); lienzo = null;
            if (dcLienzo != IntPtr.Zero) { SelectObject(dcLienzo, viejoDib); DeleteObject(dib); DeleteDC(dcLienzo); dcLienzo = dib = IntPtr.Zero; }
        }

        static string QueCara()
        {
            string c = Dormido || (Ahora - finParpadeo < 0 && !Feliz) ? "cerrados" : Feliz || Bailando ? "feliz" : Cogido || EnAire ? "normal" : mira;
            bool boca = (texto != "" && Letras() < texto.Length && Ahora / 95 % 2 == 0) || (Cogido && !Feliz);
            if (!caras.ContainsKey(c)) c = "normal";
            return boca && caras.ContainsKey(c + "-habla") ? c + "-habla" : c;
        }
        static int Letras() => texto == "" ? 0 : Math.Min(texto.Length, (Ahora - inicioTexto) / 28 + 1);

        static void Pintar(bool forzar)
        {
            if (!Visible || lienzo == null || !caras.ContainsKey("normal")) return;
            Cara = QueCara(); var l = caras[Cara]; int n = l.Count, k = (int)(fase % 1e6), idx = k % n;
            if (vaiven && n > 1) { int per = 2 * (n - 1), i = k % per; idx = i < n ? i : per - i; }
            // bailar: un botecito por golpe y, con pixel art, se da la vuelta cada 4
            double bote = Bailando ? Math.Sin(Math.PI * golpe) : 0;
            double sy = 1 - aplasta - (Bailando ? 0.05 * (1 - bote) : 0), sx = 1 + aplasta * 0.7 + (Bailando ? 0.03 * (1 - bote) : 0), dy = -bote * 5 * Dpi;
            if (Bailando && !vaiven && compas / 4 % 2 == 1) sx = -sx;
            if (inicioGiro >= 0) sx *= Math.Cos(2 * Math.PI * Math.Min(1, (Ahora - inicioGiro) / 480.0));
            if (Math.Abs(sx) < 0.06) sx = 0.06;
            int letras = Letras(); bool raro = Raro_;
            string clave = $"{Cara}{idx}|{letras}|{texto.Length}|{(int)X},{(int)Y}|{Hundido:0.000}|{sx:0.000},{sy:0.000},{dy:0.0},{angulo:0.0}|{(raro ? Ahora / 60 : 0)}|{(flotan.Count > 0 ? Ahora / 15 : 0)}";
            if (!forzar && clave == ultimaClave) return;
            ultimaClave = clave; Pintados++;

            int W = lienzo.Width, H = lienzo.Height; float cx = W / 2f, pies = H - MargenAbajo;
            using (var g = Graphics.FromImage(lienzo))
            {
                g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias;
                double alto = Math.Max(0, (apoyo != IntPtr.Zero ? apoyoR.Top : Suelo) - Y);
                if (Hundido < 0.02 && !Cogido) Sombra(g, cx, pies + (float)alto, H, alto);
                var antes = g.Save();
                if (Hundido > 0.001) g.SetClip(new RectangleF(0, 0, W, pies));   // lo que queda detrás de la barra no se pinta
                float baja = (float)(Hundido * AltoSprite + dy);
                var c = l[idx]; Bitmap tmp = null;
                if (raro) c = tmp = Interferencias(c);
                if (sx == 1 && sy == 1 && angulo == 0) g.DrawImageUnscaled(c, (int)Math.Round(cx - c.Width / 2f), (int)Math.Round(pies + baja) - c.Height);
                else
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TranslateTransform(cx, pies + baja);
                    if (angulo != 0) { g.TranslateTransform(0, -c.Height * 0.8f); g.RotateTransform((float)angulo); g.TranslateTransform(0, c.Height * 0.8f); }
                    g.ScaleTransform((float)sx, (float)sy);
                    g.DrawImage(c, new RectangleF(-c.Width / 2f, -c.Height, c.Width, c.Height));
                }
                tmp?.Dispose(); g.Restore(antes);
                foreach (var f in flotan) PintarFlota(g, f, cx, pies + (float)(Hundido * AltoSprite));
                if (letras > 0) Bocadillo(g, letras, cx, pies - (float)(AltoSprite * (1 - Hundido)) - 2 * Dpi);
            }
            var pt = new POINT { x = (int)Math.Round(X) - W / 2 - (Prueba ? Lejos : 0), y = (int)Math.Round(Y) - (H - MargenAbajo) };
            var tam = new SIZE { cx = W, cy = H }; var cero = new POINT(); var mezcla = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
            GdiFlush();
            PintadoOk = UpdateLayeredWindow(Ventana.Handle, IntPtr.Zero, ref pt, ref tam, dcLienzo, ref cero, 0, ref mezcla, 2);
        }

        static void Sombra(Graphics g, float cx, float y, int H, double alto)
        {
            if (y > H - 1) return;   // está muy alto: la sombra queda fuera del lienzo
            float f = (float)Math.Max(0.4, 1 - alto / (140 * Dpi)), w = AnchoSprite * 0.6f * f, h = 7 * Dpi * f;
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - w / 2, y - h / 2, w, h);
                using (var b = new PathGradientBrush(p) { CenterColor = Color.FromArgb((int)(120 * f), 0, 0, 0), SurroundColors = new[] { Color.Transparent } }) g.FillPath(b, p);
            }
        }

        static void PintarFlota(Graphics g, Flota f, float cx, float pies)
        {
            double s = (Ahora - f.T0) / 1000.0, t = (Ahora - f.T0) / (double)f.Ms; if (t < 0 || t > 1) return;
            float x = cx + (float)(f.X + f.VX * Dpi * s + Math.Sin(s * 5 + f.X) * 4 * Dpi), y = pies + (float)(f.Y + f.VY * Dpi * s);
            int a = (int)(255 * (t < 0.65 ? 1 : (1 - t) / 0.35));
            using (var p = new GraphicsPath()) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                p.AddString(f.Txt, G.Familia("Segoe UI Symbol"), (int)FontStyle.Bold, (float)(f.Tam * Dpi * Math.Min(1, 0.5 + t * 4)), new PointF(x, y), sf);
                using (var pen = new Pen(Color.FromArgb(a, 30, 20, 40), 3f * Dpi) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
                using (var b = new SolidBrush(Color.FromArgb(a, f.Col))) g.FillPath(b, p);
            }
        }

        // interferencias de tele: ruido al entrar y al salir; en medio, blanco y negro con rayas y trozos corridos
        static Bitmap Interferencias(Bitmap c)
        {
            int W = c.Width, H = c.Height; var r = new Rectangle(0, 0, W, H); var px = new int[W * H]; var o = new int[W * H];
            var d = c.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(d.Scan0, px, 0, px.Length); c.UnlockBits(d);
            bool seguro = App.Aj.Epilepsia, ruido = !seguro && (Ahora - inicioRaro < 250 || finRaro - Ahora < 250);
            int corre = 0, raya = Ahora / 25 % H;
            for (int y = 0; y < H; y++)
            {
                if (!seguro && azar.Next(14) == 0) corre = azar.Next(4) == 0 ? azar.Next(-(int)(12 * Dpi), (int)(12 * Dpi) + 1) : 0;
                for (int x = 0; x < W; x++)
                {
                    int q = x + corre; if (q < 0 || q >= W) continue;
                    int p = px[y * W + q], a = (p >> 24) & 255; if (a == 0) continue;
                    int v = ruido ? azar.Next(256) * a / 255 : (((p >> 16) & 255) * 30 + ((p >> 8) & 255) * 59 + (p & 255) * 11) / 100;
                    if (!ruido && y % 3 == 0) v = v * 7 / 10;
                    if (!ruido && Math.Abs(y - raya) < 3) v = Math.Min(a, v + 60);
                    o[y * W + x] = a << 24 | v << 16 | v << 8 | v;
                }
            }
            var b = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
            d = b.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(o, 0, d.Scan0, o.Length); b.UnlockBits(d);
            return b;
        }

        // ---------------- bocadillo ----------------
        static Font Letra() => new Font(G.Familia(App.Panel?.Sk?.BurFuente ?? "Segoe UI"), 12.5f * Dpi, FontStyle.Bold, GraphicsUnit.Pixel);
        // parte el texto en líneas antes de escribirlo: las palabras no saltan de línea mientras sale (6 líneas como mucho)
        static void Partir(string t)
        {
            lineas = new List<string>(); anchoTexto = 0; float max = AnchoB - 30 * Dpi;
            using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) using (var f = Letra())
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                float An(string s) => g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width;
                string lin = "";
                foreach (var pal in t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var p = pal;
                    if (An(lin == "" ? p : lin + " " + p) <= max) { lin = lin == "" ? p : lin + " " + p; continue; }
                    if (lin != "") { lineas.Add(lin); lin = ""; }
                    while (An(p) > max) { int n = p.Length - 1; while (n > 1 && An(p.Substring(0, n)) > max) n--; lineas.Add(p.Substring(0, n)); p = p.Substring(n); }   // nombres de archivo larguísimos
                    lin = p;
                }
                if (lin != "") lineas.Add(lin);
                if (lineas.Count > 6) { lineas = lineas.Take(6).ToList(); var u = lineas[5]; lineas[5] = u.Substring(0, Math.Max(1, u.Length - 2)) + "…"; }
                foreach (var s in lineas) anchoTexto = Math.Max(anchoTexto, An(s));
            }
        }
        static void Bocadillo(Graphics g, int letras, float cx, float base_)
        {
            var k = App.Panel?.Sk; Color fondo = k?.Col("BurFondo", Color.White) ?? Color.White, letra = k?.BurTexto ?? Color.Black;
            if (fondo.A < 200 || fondo.GetBrightness() < 0.15f && letra.GetBrightness() < 0.15f) { fondo = Color.White; letra = Color.Black; }
            fondo = Color.FromArgb(255, fondo);
            using (var f = Letra())
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                float lh = f.GetHeight(g), cola = 8 * Dpi, w = anchoTexto + 22 * Dpi, h = lineas.Count * lh + 10 * Dpi, x = cx - w / 2, y = base_ - cola - h;
                // no se sale de la pantalla por los lados: se corre, y el pico sigue señalando al personaje
                var z = Zona(); float izq = (float)X - w / 2, corre = Math.Max(0, z.Left + 4 - izq) - Math.Max(0, izq + w - (z.Right - 4)); x += corre;
                float pico = Math.Max(x + 16 * Dpi, Math.Min(cx, x + w - 16 * Dpi)), rad = 9 * Dpi;
                using (var p = new GraphicsPath())
                {
                    p.AddArc(x, y, rad * 2, rad * 2, 180, 90); p.AddArc(x + w - rad * 2, y, rad * 2, rad * 2, 270, 90); p.AddArc(x + w - rad * 2, y + h - rad * 2, rad * 2, rad * 2, 0, 90);
                    p.AddLine(pico + cola * 0.8f, y + h, pico, y + h + cola); p.AddLine(pico, y + h + cola, pico - cola * 0.8f, y + h);
                    p.AddArc(x, y + h - rad * 2, rad * 2, rad * 2, 90, 90); p.CloseFigure();
                    using (var b = new SolidBrush(fondo)) g.FillPath(b, p);
                    using (var pen = new Pen(letra, 1.5f * Dpi) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
                }
                using (var b = new SolidBrush(letra))
                    for (int i = 0, van = letras; i < lineas.Count && van > 0; van -= lineas[i].Length + 1, i++)
                        g.DrawString(lineas[i].Substring(0, Math.Min(van, lineas[i].Length)), f, b, x + (w - g.MeasureString(lineas[i], f, 9999, StringFormat.GenericTypographic).Width) / 2, y + 5 * Dpi + i * lh, StringFormat.GenericTypographic);
            }
        }

        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("sentado", ex); } }

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPels, biYPels, biClrUsed, biClrImportant; }
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO i);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int tam);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int tam);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bi, uint uso, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr hWnd, out int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder s, int max);
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int estado);
    }
}
