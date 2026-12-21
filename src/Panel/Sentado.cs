// =====================================================================
//  PERSONAJE SENTADO EN LA BARRA DE TAREAS (FUTURO.md #9)
//  El personaje de la skin, de pie / sentado justo encima de la barra de tareas (abajo a la derecha, junto al reloj).
//   - Solo las skins con "Sentado" en skins.json (de momento SeaDrive y Static Miku). Sus fotogramas son PNG con
//     fondo transparente en skins\<skin>\sentado\ (<anim>_00.png...), hechos con herramientas_port\RecortarSentado.cs.
//   - Cuándo sale (ajuste Sentado): "escondido" = cuando el panel está escondido junto al reloj (de serie),
//     "siempre", o "nunca". En pantalla completa (juego, vídeo) sigue encima si SentadoJuegos; si no, se va.
//   - Clic = abre el panel. Arrastrar = moverlo a lo largo de la barra (se recuerda en SentadoX). Clic derecho = menú (♥ Acariciar, ¡Haz algo!, opciones).
//     Frotar el ratón por encima también lo acaricia.
//   - Habla en un bocadillo: frases sueltas de la skin de vez en cuando (no con "No molestar") y los avisos que
//     antes salían en un globo junto al reloj (descargas terminadas...).
//   - Static Miku: a veces se da la vuelta (de espaldas, escondiendo algo) unos segundos, con estática de tele al
//     cambiar (sin estática en el modo seguro de epilepsia).
//   - Es una ventana "layered" con transparencia por píxel (UpdateLayeredWindow): bordes suaves y los clics en lo
//     transparente pasan a lo de detrás. No roba el foco (WS_EX_NOACTIVATE) ni sale en Alt+Tab (WS_EX_TOOLWINDOW).
//  Datos de la skin: { "Carpeta", "Alto" (px a 100 %), "Fps", "Vaiven" (ida y vuelta), "Raro" (otra animación),
//                      "RaroFps", "RaroSeg" }
//  Pruebas: EXE_SENTADO_PRUEBA = fuera de la pantalla y sin mirar la pantalla completa; Sentado.Cuadro = lo último pintado.
// =====================================================================
using System;
using System.Collections.Generic;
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
            Text = "c00lgui sentado";   // NO siempre encima: lo que abres lo tapa (encima de todo solo en juegos, Sentado.Capa)
        }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 /*LAYERED*/ | 0x80 /*TOOLWINDOW*/ | 0x08000000 /*NOACTIVATE*/; return cp; }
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
        class Anim
        {
            public List<Bitmap> Cuadros = new List<Bitmap>();
            public int Fps = 12; public bool Vaiven;
            public int Ancho => Cuadros.Count > 0 ? Cuadros[0].Width : 0;
            public int Alto => Cuadros.Count > 0 ? Cuadros[0].Height : 0;
            public int Indice(int ms)
            {
                int n = Cuadros.Count; if (n <= 1) return 0;
                int k = (int)((long)ms * Fps / 1000);
                if (!Vaiven) return k % n;
                int periodo = 2 * (n - 1), i = k % periodo;
                return i < n ? i : periodo - i;
            }
            public void Liberar() { foreach (var b in Cuadros) b.Dispose(); Cuadros.Clear(); }
        }

        public static VentanaSentado Ventana;
        public static Bitmap Cuadro;                 // lo último que se pintó (para las pruebas)
        public static bool PintadoOk;                // Windows aceptó el último cuadro (UpdateLayeredWindow)
        static Anim quieta, raro;
        static string skinCargada;
        static Timer reloj, vigia;
        static int inicio, inicioRaro = -1, finRaro, raroMs = 4000;
        static string texto = ""; static int inicioTexto, finTexto;
        static int proxFrase, proxRaro;
        static bool arrastrando, abajo; static int ratonX0, izq0;
        static string ultimaClave = "";
        static bool dichoHola;
        static bool enJuego;                         // hay un juego / vídeo a pantalla completa (y el ajuste deja salir encima)
        static int inicioCaricia = -1, inicioSalto = -1;
        const int CariciaMs = 1700, SaltoMs = 560;
        static int frotarX, frotarDir, frotarAcum, frotarN, frotarIni;   // frotar con el ratón = acariciar
        static readonly Random azar = new Random();
        static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_SENTADO_PRUEBA"));
        static float Dpi => Math.Max(1f, App.DpiBase);

        public static bool Visible => Ventana != null && !Ventana.IsDisposed && Ventana.Visible;
        public static string Texto => texto;                  // lo que dice ahora (para las pruebas)
        public static bool DeEspaldas => inicioRaro >= 0;     // en su "momento raro"
        /// está a la vista y no lo tapa ninguna ventana (mira el centro del personaje)
        public static bool SeVe
        {
            get
            {
                if (!Visible) return false;
                if (Prueba) return true;
                var c = new POINT { x = Ventana.Left + Ventana.Width / 2, y = Ventana.Bottom - AltoSprite / 2 };
                var h = WindowFromPoint(c);
                return h == Ventana.Handle;
            }
        }
        public static Dictionary<string, object> Datos(string skin) =>
            skin != null && App.Skins != null && App.Skins.TryGetValue(skin, out var k) ? D.Dic(k["Sentado"]) : null;
        public static bool TieneSkin(string skin) => Datos(skin) != null;

        // ---------------- cuándo sale ----------------
        /// mira si tiene que estar a la vista (skin, ajuste, panel escondido, pantalla completa) y lo pone o lo quita
        public static void Actualizar()
        {
            try
            {
                var p = App.Panel;
                string modo = App.Aj?.Sentado ?? "escondido";
                bool completa = PantallaCompleta();
                enJuego = completa && App.Aj.SentadoJuegos;
                bool quiere = p != null && !p.IsDisposed && modo != "nunca" && TieneSkin(p.SkinNombre)
                              && (modo == "siempre" || p.Escondido) && (!completa || enJuego);
                if (!quiere) { if (Visible) Ventana.Hide(); return; }
                if (skinCargada != p.SkinNombre) Cargar(p.SkinNombre);
                if (quieta == null || quieta.Cuadros.Count == 0) { if (Visible) Ventana.Hide(); return; }
                if (Ventana == null || Ventana.IsDisposed) Crear();
                Colocar();
                if (!Ventana.Visible) { Ventana.Show(); capa = -1; Capa(); Pintar(true); }
            }
            catch (Exception ex) { App.Log("sentado", ex); }
        }

        /// dice algo en el bocadillo si está a la vista (true = lo ha dicho)
        public static bool Decir(string t)
        {
            if (!Visible || string.IsNullOrEmpty(t)) return false;
            if (t.Contains("{usuario}")) t = t.Replace("{usuario}", Estilo.PcUsuario);
            texto = t; inicioTexto = Environment.TickCount;
            finTexto = inicioTexto + t.Length * 28 + 4500 + t.Length * 45;
            Pintar(true);
            return true;
        }
        /// la primera vez que sale en esta sesión: cómo se usa
        public static bool DecirUnaVez(string t) { if (dichoHola || !Visible) return false; dichoHola = true; return Decir(t); }

        /// Static Miku: se da la vuelta unos segundos (lo usa el reloj de vez en cuando; las pruebas lo fuerzan)
        public static bool Raro()
        {
            if (!Visible || raro == null || raro.Cuadros.Count == 0 || inicioRaro >= 0) return false;
            inicioRaro = Environment.TickCount; finRaro = inicioRaro + raroMs;
            Pintar(true);
            return true;
        }

        public static bool Acariciando => inicioCaricia >= 0;    // para las pruebas
        public static bool Saltando => inicioSalto >= 0;

        static readonly string[] CariciasDeSerie = { "¡Jiji! Eso hace cosquillas.", "♥", "Otra vez, otra vez.", "Vale, vale, ya me caes bien.", "Mmm... qué a gusto." };

        /// caricia: corazones, se encoge un poco de gusto y dice algo (frases "Caricias" de la skin)
        public static void Acariciar()
        {
            if (!Visible) return;
            int ahora = Environment.TickCount;
            bool yaEstaba = inicioCaricia >= 0;
            inicioCaricia = ahora;
            if (!yaEstaba)
            {
                var l = D.Lista(D.Get(Datos(skinCargada), "Caricias"));
                Decir(App.Azar(l.Count > 0 ? l : CariciasDeSerie.ToList()));
            }
            Pintar(true);
        }

        /// "¡Haz algo!": un salto con una frase, o su momento raro si lo tiene
        public static void HazAlgo()
        {
            if (!Visible) return;
            int ahora = Environment.TickCount;
            if (raro != null && raro.Cuadros.Count > 0 && inicioRaro < 0 && azar.Next(2) == 0)
            {
                texto = ""; Raro();
                proxRaro = ahora + azar.Next(300, 900) * 1000;
                return;
            }
            inicioSalto = ahora;
            var k = App.Panel?.Sk;
            var l = k?.Idle?.Count > 0 ? k.Idle : k?.Frases;
            if (l != null && l.Count > 0) Decir(App.Azar(l)); else Pintar(true);
            proxFrase = ahora + azar.Next(180, 420) * 1000;
        }

        // frotar con el ratón por encima (ir y venir 4 veces en 1,5 s) = acariciar
        static void Frotar()
        {
            int x = Cursor.Position.X, ahora = Environment.TickCount;
            int dx = x - frotarX; frotarX = x;
            if (dx == 0) return;
            int dir = Math.Sign(dx);
            if (ahora - frotarIni > 1500) { frotarN = 0; frotarIni = ahora; }
            if (dir == frotarDir) { frotarAcum += Math.Abs(dx); return; }
            if (frotarAcum >= (int)(6 * Dpi)) { if (frotarN == 0) frotarIni = ahora; frotarN++; }
            frotarDir = dir; frotarAcum = Math.Abs(dx);
            if (frotarN >= 4) { frotarN = 0; Acariciar(); }
        }

        public static void Quitar()
        {
            try { reloj?.Stop(); vigia?.Stop(); } catch { }
            if (Ventana != null && !Ventana.IsDisposed) { try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }

        // ---------------- montar ----------------
        static void Cargar(string skin)
        {
            quieta?.Liberar(); raro?.Liberar(); quieta = raro = null; inicioRaro = -1;
            skinCargada = skin;
            var d = Datos(skin); if (d == null) return;
            string carpeta = App.Ruta(D.Str(D.Get(d, "Carpeta")) ?? "");
            int alto = (int)Math.Round(D.Num(D.Get(d, "Alto"), 150) * Dpi);
            quieta = Leer(carpeta, "quieta", alto, D.Int(D.Get(d, "Fps"), 12), D.Bool(D.Get(d, "Vaiven")));
            var r = D.Str(D.Get(d, "Raro"));
            if (!string.IsNullOrEmpty(r)) raro = Leer(carpeta, r, alto, D.Int(D.Get(d, "RaroFps"), 12), true);
            raroMs = (int)(D.Num(D.Get(d, "RaroSeg"), 4) * 1000);
            inicio = Environment.TickCount;
            texto = ""; ultimaClave = "";
            int ahora = Environment.TickCount;
            proxFrase = ahora + azar.Next(150, 300) * 1000;
            proxRaro = ahora + azar.Next(240, 600) * 1000;
            if (Ventana != null && !Ventana.IsDisposed) Ajustar();
        }

        static Anim Leer(string carpeta, string prefijo, int alto, int fps, bool vaiven)
        {
            var a = new Anim { Fps = Math.Max(1, fps), Vaiven = vaiven };
            if (!Directory.Exists(carpeta)) return a;
            foreach (var f in Directory.GetFiles(carpeta, prefijo + "_*.png").OrderBy(x => x))
            {
                try
                {
                    using (var ms = new MemoryStream(File.ReadAllBytes(f)))
                    using (var org = new Bitmap(ms))
                    {
                        int ancho = Math.Max(1, (int)Math.Round(org.Width * (double)alto / org.Height));
                        var b = new Bitmap(ancho, alto, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(b))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            using (var at = new ImageAttributes()) { at.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(org, new Rectangle(0, 0, ancho, alto), 0, 0, org.Width, org.Height, GraphicsUnit.Pixel, at); }
                        }
                        a.Cuadros.Add(b);
                    }
                }
                catch (Exception ex) { App.Log("sentado cuadro " + f, ex); }
            }
            return a;
        }

        static int AnchoBocadillo => (int)(230 * Dpi);
        static int AltoBocadillo => (int)(96 * Dpi);
        static int AnchoSprite => Math.Max(quieta?.Ancho ?? 0, raro?.Ancho ?? 0);
        static int AltoSprite => Math.Max(quieta?.Alto ?? 0, raro?.Alto ?? 0);

        static void Crear()
        {
            Ventana = new VentanaSentado();
            Ajustar();
            Ventana.MouseDown += (s, e) => Seguro(() =>
            {
                if (e.Button != MouseButtons.Left) return;
                abajo = true; arrastrando = false; ratonX0 = Cursor.Position.X; izq0 = Ventana.Left;
            });
            Ventana.MouseMove += (s, e) => Seguro(() =>
            {
                if (e.Button == MouseButtons.None) { Frotar(); return; }
                if (!abajo || e.Button != MouseButtons.Left) return;
                int dx = Cursor.Position.X - ratonX0;
                if (!arrastrando && Math.Abs(dx) < 5) return;
                arrastrando = true;
                Ventana.Left = Limitar(izq0 + dx);
                Pintar(true);
            });
            Ventana.MouseUp += (s, e) => Seguro(() =>
            {
                if (e.Button == MouseButtons.Right) { Menu(); return; }
                if (e.Button != MouseButtons.Left) return;
                bool era = arrastrando; abajo = false; arrastrando = false;
                if (era)
                {
                    var wa = Pantalla();
                    App.Aj.SentadoX = Math.Round((Ventana.Left + Ventana.Width / 2.0 - wa.Left) / wa.Width, 4);
                    App.Aj.Guardar();
                }
                else Clic();
            });
            reloj = new Timer { Interval = 40 };
            reloj.Tick += (s, e) => Seguro(() => Pintar(false));
            reloj.Start();
            vigia = new Timer { Interval = 1000 };
            vigia.Tick += (s, e) => Seguro(Vigilar);
            vigia.Start();
        }

        // tamaño de la ventana: el sprite abajo y sitio para el bocadillo encima
        static void Ajustar()
        {
            if (Ventana == null) return;
            int w = Math.Max(AnchoSprite, AnchoBocadillo) + 8, h = AltoSprite + AltoBocadillo;
            Ventana.Size = new Size(Math.Max(10, w), Math.Max(10, h));
            Colocar();
        }

        static Rectangle Pantalla() => Screen.PrimaryScreen.WorkingArea;

        // los pies, en el borde de arriba de la barra de tareas (si la barra no está abajo, en el borde de la pantalla)
        static void Colocar()
        {
            if (Ventana == null) return;
            var wa = Pantalla();
            int pie = (enJuego ? Screen.PrimaryScreen.Bounds.Bottom : wa.Bottom) + (int)(3 * Dpi);
            int cx = App.Aj.SentadoX >= 0 && App.Aj.SentadoX <= 1
                ? wa.Left + (int)(App.Aj.SentadoX * wa.Width)
                : wa.Right - AnchoSprite / 2 - (int)(40 * Dpi);
            int x = arrastrando ? Ventana.Left : Limitar(cx - Ventana.Width / 2);
            if (Prueba) x = -5000;
            var nuevo = new Point(x, pie - Ventana.Height);
            if (Ventana.Location != nuevo) Ventana.Location = nuevo;
        }
        static int Limitar(int izq)
        {
            var wa = Pantalla();
            int margen = (Ventana.Width - AnchoSprite) / 2;   // el sprite (no la ventana entera) no se sale de la pantalla
            return Math.Max(wa.Left - margen, Math.Min(izq, wa.Right - Ventana.Width + margen));
        }

        static void Clic()
        {
            var p = App.Panel; if (p == null || p.IsDisposed) return;
            p.Reaparecer();
            Actualizar();
        }

        static void Menu()
        {
            var m = new ContextMenuStrip { ShowCheckMargin = true, ShowImageMargin = false };
            m.Items.Add("♥ Acariciar", null, (s, e) => Seguro(Acariciar)).Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add("¡Haz algo!", null, (s, e) => Seguro(HazAlgo)).Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Abrir el panel", null, (s, e) => Seguro(Clic));
            var cuando = new ToolStripMenuItem("¿Cuándo sale?");
            foreach (var (t, v) in new[] { ("Cuando escondo el panel", "escondido"), ("Siempre", "siempre") })
            {
                var vv = v;
                cuando.DropDownItems.Add(new ToolStripMenuItem(t, null, (s, e) => Seguro(() => Poner(vv))) { Checked = App.Aj.Sentado == v });
            }
            m.Items.Add(cuando);
            m.Items.Add(new ToolStripMenuItem("Salir también encima de juegos", null, (s, e) => Seguro(() => PonerJuegos(!App.Aj.SentadoJuegos))) { Checked = App.Aj.SentadoJuegos });
            m.Items.Add("Volver a la esquina", null, (s, e) => Seguro(() => { App.Aj.SentadoX = -1; App.Aj.Guardar(); Colocar(); Pintar(true); }));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Quitar el personaje de la barra", null, (s, e) => Seguro(() => Poner("nunca")));
            m.Closed += (s, e) => { try { Ventana?.BeginInvoke((Action)(() => m.Dispose())); } catch { } };
            m.Show(Cursor.Position);
        }

        /// cambiar el ajuste ("escondido" / "siempre" / "nunca")
        public static void Poner(string modo)
        {
            App.Aj.Sentado = modo; App.Aj.Guardar();
            Actualizar();
            if (modo == "nunca") Bandeja.Globo("Vale, ya no me siento en la barra. Lo vuelves a poner desde el icono del reloj → Personaje en la barra.");
        }

        /// encima de juegos y vídeos a pantalla completa, sí o no
        public static void PonerJuegos(bool si)
        {
            App.Aj.SentadoJuegos = si; App.Aj.Guardar();
            Actualizar();
        }

        // en un juego a pantalla completa: siempre encima (cada segundo, por si el juego se pone delante).
        // Si no: una ventana normal; al salir se pone delante de lo que hay, y lo que abras después lo tapa.
        static int capa = -1;
        static void Capa()
        {
            if (Prueba || !Visible) return;
            if (enJuego) { SetWindowPos(Ventana.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); capa = 1; }   // HWND_TOPMOST, sin mover ni activar
            else if (capa != 0) { SetWindowPos(Ventana.Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); capa = 0; }   // HWND_NOTOPMOST
        }

        // cada segundo: sigue la barra, se mantiene encima, se esconde en pantalla completa, frases y momento raro
        static void Vigilar()
        {
            Actualizar();
            if (!Visible) return;
            Capa();
            int ahora = Environment.TickCount;
            if (ahora - proxFrase > 0)
            {
                proxFrase = ahora + azar.Next(180, 420) * 1000;
                if (!NoMolestar.Activo && (texto == "" || ahora - finTexto > 0))
                {
                    var k = App.Panel?.Sk;
                    var l = k?.Idle?.Count > 0 ? k.Idle : k?.Frases;
                    if (l != null && l.Count > 0) Decir(App.Azar(l));
                }
            }
            if (raro != null && ahora - proxRaro > 0)
            {
                proxRaro = ahora + azar.Next(300, 900) * 1000;
                if (texto == "" || ahora - finTexto > 0) Raro();
            }
        }

        // ---------------- pintar ----------------
        static void Pintar(bool forzar)
        {
            if (!Visible || quieta == null || quieta.Cuadros.Count == 0) return;
            int ahora = Environment.TickCount;
            if (inicioRaro >= 0 && ahora - finRaro > 0) { inicioRaro = -1; forzar = true; }
            if (texto != "" && ahora - finTexto > 0) { texto = ""; forzar = true; }
            bool deEspaldas = inicioRaro >= 0;
            var anim = deEspaldas ? raro : quieta;
            int idx = anim.Indice(deEspaldas ? ahora - inicioRaro : ahora - inicio);
            // estática de tele al darse la vuelta y al volver (250 ms), salvo en el modo seguro
            bool estatica = deEspaldas && !App.Aj.Epilepsia && (ahora - inicioRaro < 250 || finRaro - ahora < 250);
            int letras = texto == "" ? 0 : Math.Min(texto.Length, (ahora - inicioTexto) / 28 + 1);
            if (inicioCaricia >= 0 && ahora - inicioCaricia > CariciaMs) { inicioCaricia = -1; forzar = true; }
            if (inicioSalto >= 0 && ahora - inicioSalto > SaltoMs) { inicioSalto = -1; forzar = true; }
            bool mueve = inicioCaricia >= 0 || inicioSalto >= 0;
            string clave = (deEspaldas ? "r" : "q") + idx + "|" + letras + "|" + texto.Length + "|" + (estatica ? ahora / 60 : 0) + "|" + Ventana.Left + "|" + (mueve ? ahora / 30 : 0);
            if (!forzar && clave == ultimaClave) return;
            ultimaClave = clave;

            int W = Ventana.Width, H = Ventana.Height;
            var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var c = anim.Cuadros[idx];
                int sx = (W - c.Width) / 2, sy = H - c.Height;
                // salto: sube y baja (media parábola de seno); caricia: se encoge un poco de gusto al empezar
                int dy = 0; double enc = 0;
                if (inicioSalto >= 0) dy = -(int)(Math.Sin(Math.PI * Math.Min(1.0, (ahora - inicioSalto) / (double)SaltoMs)) * 26 * Dpi);
                if (inicioCaricia >= 0 && ahora - inicioCaricia < 420) enc = Math.Sin(Math.PI * (ahora - inicioCaricia) / 420.0) * 0.07;
                if (estatica) using (var r = Estatica(c)) g.DrawImageUnscaled(r, sx, sy);
                else if (enc > 0 || dy != 0)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    int hh = (int)Math.Round(c.Height * (1 - enc)), ww = (int)Math.Round(c.Width * (1 + enc / 2));
                    g.DrawImage(c, new Rectangle((W - ww) / 2, H - hh + dy, ww, hh));
                }
                else g.DrawImageUnscaled(c, sx, sy);
                if (letras > 0) Bocadillo(g, texto.Substring(0, letras), W, H - AltoSprite + (int)(6 * Dpi) + dy);
                if (inicioCaricia >= 0) Corazones(g, W / 2, sy + c.Height / 4, ahora - inicioCaricia);
            }
            PonerBits(Ventana, b);
            var viejo = Cuadro; Cuadro = b; viejo?.Dispose();
        }

        // corazones que suben desde la cabeza y se desvanecen
        static void Corazones(Graphics g, int cx, int y0, int ms)
        {
            var fam = G.Familia("Segoe UI Symbol");
            for (int i = 0; i < 5; i++)
            {
                double t = (ms - i * 160) / 1000.0;
                if (t < 0 || t > 1) continue;
                float x = cx + (float)(((i * 3) % 5 - 2) * 26 * Dpi + Math.Sin(t * 6 + i) * 6 * Dpi);
                float y = y0 - (float)(t * 80 * Dpi);
                int a = (int)(255 * (t < 0.7 ? 1 : (1 - t) / 0.3));
                float tam = (float)((24 + (i % 3) * 6) * Dpi * (0.7 + 0.3 * Math.Min(1, t * 4)));
                using (var p = new GraphicsPath())
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    p.AddString("♥", fam, (int)FontStyle.Bold, tam, new PointF(x, y), sf);
                    using (var br = new SolidBrush(Color.FromArgb(Math.Max(0, a), 255, 70, 120)))
                    using (var pen = new Pen(Color.FromArgb(Math.Max(0, a), 90, 0, 30), Math.Max(1f, 1.2f * Dpi)))
                    { g.DrawPath(pen, p); g.FillPath(br, p); }
                }
            }
        }

        // ruido gris con la forma del personaje (su alfa)
        static Bitmap Estatica(Bitmap c)
        {
            var o = new Bitmap(c.Width, c.Height, PixelFormat.Format32bppArgb);
            var r = new Rectangle(0, 0, c.Width, c.Height);
            var dc = c.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var dO = o.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var px = new int[c.Width * c.Height];
            for (int y = 0; y < c.Height; y++) Marshal.Copy(dc.Scan0 + y * dc.Stride, px, y * c.Width, c.Width);
            for (int i = 0; i < px.Length; i++)
            {
                int a = (px[i] >> 24) & 255; if (a == 0) continue;
                int v = azar.Next(256);
                px[i] = (a << 24) | (v << 16) | (v << 8) | v;
            }
            for (int y = 0; y < c.Height; y++) Marshal.Copy(px, y * c.Width, dO.Scan0 + y * dO.Stride, c.Width);
            c.UnlockBits(dc); o.UnlockBits(dO);
            return o;
        }

        static void Bocadillo(Graphics g, string t, int W, int base_)
        {
            var k = App.Panel?.Sk;
            Color fondo = k?.Col("BurFondo", Color.White) ?? Color.White, letra = k?.BurTexto ?? Color.Black;
            if (fondo.A < 200 || fondo.GetBrightness() < 0.15f && letra.GetBrightness() < 0.15f) { fondo = Color.White; letra = Color.Black; }
            if (fondo.A < 255) fondo = Color.FromArgb(255, fondo);
            string fam = k?.BurFuente ?? "Segoe UI";
            using (var f = new Font(G.Familia(fam), 12f * Dpi, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord })
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                int maxW = AnchoBocadillo - (int)(16 * Dpi), maxH = AltoBocadillo - (int)(22 * Dpi);
                var med = g.MeasureString(texto, f, maxW, sf);   // el tamaño del texto entero (no crece mientras se escribe)
                int bw = (int)Math.Ceiling(med.Width) + (int)(16 * Dpi), bh = Math.Min(maxH, (int)Math.Ceiling(med.Height)) + (int)(10 * Dpi);
                int cola = (int)(8 * Dpi);
                var caja = new Rectangle((W - bw) / 2, base_ - cola - bh, bw, bh);
                using (var camino = Redondo(caja, (int)(8 * Dpi)))
                using (var pf = new SolidBrush(fondo)) using (var pb = new Pen(letra, Math.Max(1.5f, 1.5f * Dpi)))
                {
                    int cx = W / 2;
                    var pico = new[] { new Point(cx - cola, caja.Bottom - 1), new Point(cx + cola, caja.Bottom - 1), new Point(cx, caja.Bottom + cola) };
                    g.FillPath(pf, camino); g.DrawPath(pb, camino);
                    g.FillPolygon(pf, pico); g.DrawLine(pb, pico[0], pico[2]); g.DrawLine(pb, pico[1], pico[2]);
                    using (var tapa = new Pen(fondo, Math.Max(2f, 2f * Dpi))) g.DrawLine(tapa, pico[0].X + 2, caja.Bottom - 1, pico[1].X - 2, caja.Bottom - 1);
                }
                using (var bl = new SolidBrush(letra))
                    g.DrawString(t, f, bl, new RectangleF(caja.X + 8 * Dpi, caja.Y + 5 * Dpi, caja.Width - 16 * Dpi, caja.Height - 8 * Dpi), sf);
            }
        }
        static GraphicsPath Redondo(Rectangle r, int rad)
        {
            var p = new GraphicsPath(); int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        // ---------------- pantalla completa ----------------
        static bool PantallaCompleta()
        {
            if (Prueba) return false;
            try
            {
                if (SHQueryUserNotificationState(out int estado) == 0 && (estado == 2 || estado == 3 || estado == 4)) return true;   // BUSY, D3D, PRESENTACIÓN
                var fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || (Ventana != null && fg == Ventana.Handle)) return false;
                GetWindowThreadProcessId(fg, out int pid);
                if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) return false;
                var cls = new System.Text.StringBuilder(64); GetClassName(fg, cls, 64);
                var c = cls.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return false;
                if (!GetWindowRect(fg, out RECT r)) return false;
                var sc = Screen.FromHandle(fg).Bounds;
                return r.Left <= sc.Left && r.Top <= sc.Top && r.Right >= sc.Right && r.Bottom >= sc.Bottom;
            }
            catch { return false; }
        }

        // ---------------- ventana con transparencia por píxel ----------------
        static void PonerBits(Form f, Bitmap b)
        {
            IntPtr pantalla = GetDC(IntPtr.Zero), memoria = CreateCompatibleDC(pantalla), hb = IntPtr.Zero, viejo = IntPtr.Zero;
            try
            {
                hb = b.GetHbitmap(Color.FromArgb(0));
                viejo = SelectObject(memoria, hb);
                var tam = new SIZE { cx = b.Width, cy = b.Height };
                var origen = new POINT { x = 0, y = 0 };
                var sitio = new POINT { x = f.Left, y = f.Top };
                var mezcla = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                PintadoOk = UpdateLayeredWindow(f.Handle, pantalla, ref sitio, ref tam, memoria, ref origen, 0, ref mezcla, 2);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, pantalla);
                if (hb != IntPtr.Zero) { SelectObject(memoria, viejo); DeleteObject(hb); }
                DeleteDC(memoria);
            }
        }

        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("sentado", ex); } }

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr hWnd, out int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder s, int max);
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int estado);
    }
}
