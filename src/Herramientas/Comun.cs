// Lo que comparten las cuatro herramientas del panel (descargador, música, taller, editor):
//   Tema      = el color del personaje (TC/TCL de c00lgui) y el nombre de arriba de las ventanas
//   HBoton    = los botones planos de las herramientas (Dsc-Boton / Dsc-Marcar)
//   Motor     = dónde están yt-dlp, ffmpeg, ffprobe y deno (Dsc-Motor)
//   Util      = Dsc-Num, Dsc-Tam, Dsc-Reloj, Dsc-Arg, Dsc-Carpeta
//   Gratis    = el personaje celebra algo gratis (Gratis-Avisar)
//   Medio     = qué es un archivo según ffprobe (Medio-Info)
//   Herramientas = abrir/cerrar/recolorear las ventanas (cada una vive en su archivo: Descargador.cs, Musica.cs, Taller.cs, Editor.cs)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    public static class Herramientas
    {
        // las ventanas abiertas de las herramientas (para cambiarles el color al cambiar de skin)
        public static readonly List<Form> Ventanas = new List<Form>();
        public static void Registrar(Form f) { if (!Ventanas.Contains(f)) Ventanas.Add(f); f.Disposed += (s, e) => Ventanas.Remove(f); }

        // botón "c00lgui:xxx" del panel: abre la herramienta y devuelve la frase normal para el bocadillo
        public static string Abrir(string que, string ruta)
        {
            var frase = AbrirYa(que, ruta);
            try { Tema.Transparentar(); } catch (Exception ex) { App.Log("Transparentar", ex); }
            return frase;
        }
        static string AbrirYa(string que, string ruta)
        {
            if (Nuevas.De(que) is HerrNueva nu) { nu.Mostrar(); return nu.Frase; }
            switch (que)
            {
                case "descargador": Descargador.Mostrar(); return "Descargador de vídeos abierto. Pega un enlace y dale a DESCARGAR.";
                case "torrent": Torrent.Mostrar(); return "Torrents: pega un enlace magnet o suelta un .torrent. Úsalo para cosas legales.";
                case "drivers": Drivers.Mostrar(); return "Drivers y actualizaciones: miro qué le falta a tu PC. Windows Update tarda un poquito.";
                case "musica": Musica.Mostrar(); return Musica.Sonando ? "Ahí tienes el reproductor. Sigue sonando lo tuyo." : "Reproductor de música abierto. Elige una carpeta y dale al ▶.";
                case "editor": EditorNuevo.Mostrar(ruta); return "Editor abierto. Arrastra vídeos o audios y córtalos, únelos y ponles texto.";
                case "fondos": Fondo.Mostrar(); return "Fondo animado: elige un GIF o un vídeo y ponlo detrás de los iconos del escritorio.";
                case "escaner": Escaner.Mostrar(); return "Escáner de virus abierto. Arrastra archivos o carpetas: los mira el antivirus de Windows y VirusTotal (solo la huella).";
                case "dns": SinAnuncios.Mostrar(); return "Anti-anuncios para todo el PC: elige uno y Windows te pedirá permiso. COMO ESTABA lo deshace.";
                case "voz": VozVentana.Mostrar(); return "Comandos de voz: pulsa " + Voz.Tecla + " (o ESCUCHAR AHORA) y dime una orden. Ahí tienes la lista.";
                case "youtube": YouTube.Mostrar(ruta); return "Browser integrado: YouTube sin anuncios. Busca arriba o pega un enlace y pulsa Enter.";
                case "navegadores": Navegadores.Mostrar(); return "Mis navegadores: elige un perfil y lo abro en tu navegador, ya con tu cuenta iniciada.";
                case "clips": Clips.Mostrar(); return App.Aj.ClipActivo ? "Clips: pulsa " + App.Aj.ClipTecla + " jugando y guardo lo que acaba de pasar." : "Clips: actívalo, y cuando pase algo bueno jugando pulsas una tecla y lo guardo.";
                case "hablar": Hablar.Mostrar(); return Hablar.Frase;
                case "actualizar": Actualizar.Mostrar(); return "Miro si hay una versión nueva de c00lgui. Tengo la " + EstaVersion.Num + ".";
                case "disco": MiDisco.Mostrar(); return "Mi disco: miro qué lo llena y tú decides qué quitar. Tarda un poco.";
                case "ruleta": Ruleta.Mostrar(); return "¿A qué juego? Dale a GIRAR y te elijo uno de los que tienes instalados.";
                case "limpio": WindowsLimpio.Mostrar(); return "Windows sin anuncios: QUITARLO TODO y listo. DEJAR COMO ESTABA lo deshace.";
                case "traductor": Traductor.Mostrar(); return "Traductor: pulsa " + App.Aj.TraTecla + " en un juego y te pongo la pantalla en español.";
                case "letra": Letra.Mostrar(); return App.Aj.LetActivo ? "Letra flotante: está encendida. Pon música y canta." : "Letra flotante: enciéndela y verás la letra de lo que suena, al ritmo.";
                case "precios": Precios.Mostrar(); return "Avísame si baja: dime qué juegos de Steam quieres y te aviso cuando estén más baratos.";
                case "arranque": Arranques.Mostrar(); return "Qué arranca con Windows: apaga lo que no quieras. No se borra nada.";
                case "atexto": if (ruta != null) ATexto.Mostrar(new[] { ruta }); else ATexto.Mostrar(); return "Audio a texto: suelta una grabación y te la escribo. No sale de tu PC.";
                case "fotolimpia": if (ruta != null) FotoLimpia.Mostrar(new[] { ruta }); else FotoLimpia.Mostrar(); return "Foto sin ubicación: suelta la foto y te hago una copia que no dice dónde se hizo.";
                case "clave": Filtrada.Mostrar(); return "Miro si esa contraseña sale en listas de robos. La contraseña no sale de tu PC.";
                case "caido": Caido.Mostrar(); return "Miro si están fallando ellos o es cosa tuya.";
                case "juegos": JuegosGratis.Mostrar(); return "Juegos gratis: lo que regalan ahora en Epic, Steam y GOG.";
                default: Taller.Mostrar(ruta); return "Taller abierto. Arrastra un vídeo, audio o imagen y elige qué hacer.";
            }
        }
        // Ajustes > Tamaño: las herramientas ya creadas se hicieron con la escala de antes (los controles se escalan al
        // crearlos, pero lo dibujado usa App.K al pintar) y se veían rotas. Se tira la ventana y se hace otra; el trabajo
        // (descarga, música, taller, editor) vive fuera de la ventana y sigue. Las que estaban escondidas se quedan escondidas.
        public static void Reescalar()
        {
            var lista = new (Func<Form> ventana, Action mostrar)[]
            {
                (() => Descargador.vDsc, Descargador.Mostrar),
                (() => Musica.Ventana, Musica.Mostrar),
                (() => Taller.Ventana, () => Taller.Mostrar()),
                (() => Editor.V, () => Editor.Mostrar()),
                (() => Fondo.Ventana, Fondo.Mostrar),
                (() => Escaner.Ventana, Escaner.Mostrar),
                (() => SinAnuncios.Ventana, SinAnuncios.Mostrar),
                (() => VozVentana.Ventana, VozVentana.Mostrar),
                (() => Torrent.Ventana, Torrent.Mostrar),
                (() => Drivers.Ventana, Drivers.Mostrar),
                (() => Navegadores.Ventana, Navegadores.Mostrar),
                (() => Clips.Ventana, Clips.Mostrar),
                (() => JuegosGratis.Ventana, JuegosGratis.Mostrar),
                (() => MiDisco.Ventana, MiDisco.Mostrar),
                (() => Ruleta.Ventana, Ruleta.Mostrar),
                (() => Letra.Ventana, Letra.Mostrar),
                (() => Letra.Entera, Letra.MostrarEntera),
                (() => Precios.Ventana, Precios.Mostrar),
                (() => Caido.Ventana, Caido.Mostrar),
                (() => Arranques.Ventana, Arranques.Mostrar),
                (() => ATexto.Ventana, ATexto.Mostrar),
                (() => FotoLimpia.Ventana, FotoLimpia.Mostrar),
                (() => Filtrada.Ventana, Filtrada.Mostrar),
                (() => WindowsLimpio.Ventana, WindowsLimpio.Mostrar),
                (() => Traductor.Ventana, Traductor.Mostrar),
                (() => Hablar.Ventana, Hablar.Mostrar),
                (() => Actualizar.Ventana, Actualizar.Mostrar),
            }.Concat(Nuevas.Todas.Select(h => (h.Ventana, h.Mostrar))).ToArray();
            foreach (var (ventana, mostrar) in lista)
            {
                try
                {
                    var f = ventana();
                    if (f == null || f.IsDisposed) continue;
                    bool visible = f.Visible; var pos = f.Location;
                    Ventanas.Remove(f);
                    f.Dispose();
                    mostrar();
                    var n = ventana();
                    if (n == null || n.IsDisposed) continue;
                    n.Location = pos;
                    if (!visible) n.Hide();
                }
                catch (Exception ex) { App.Log("Reescalar herramientas", ex); }
            }
        }

        // al cerrar el panel: Windows no cierra solas las ventanas hijas (en c00lgui se quedaban colgadas)
        public static void CerrarTodo()
        {
            foreach (var a in new Action[] { Nuevas.CerrarTodo, Actualizar.CerrarTodo, Hablar.CerrarTodo, MiDisco.CerrarTodo, Ruleta.CerrarTodo, Letra.CerrarTodo, Precios.CerrarTodo, Caido.CerrarTodo, Arranques.CerrarTodo, ATexto.CerrarTodo, FotoLimpia.CerrarTodo, Filtrada.CerrarTodo, WindowsLimpio.CerrarTodo, Traductor.CerrarTodo, Extensiones.CerrarTodo, LucesMotor.Parar, Descargador.CerrarTodo, Musica.CerrarTodo, Taller.CerrarTodo, Editor.CerrarTodo, EditorNuevo.CerrarTodo, Fondo.CerrarTodo, Escaner.CerrarTodo, SinAnuncios.CerrarTodo, YouTube.CerrarTodo, VozVentana.CerrarTodo, VozAviso.CerrarTodo, Torrent.CerrarTodo, Drivers.CerrarTodo, Navegadores.CerrarTodo, Clips.CerrarTodo, JuegosGratis.CerrarTodo })
                try { a(); } catch (Exception ex) { App.Log("CerrarTodo", ex); }
        }
    }

    // ================= COLOR SEGÚN EL PERSONAJE =================
    // TC(n) = el acento a n/255 de brillo (TC(255) = acento puro; TC(8) = casi negro). Con c00lgui es el rojo de siempre.
    // TCL(n) = el acento aclarado hacia blanco. Tema.Txt = letra encima del acento (negra o blanca).
    // Colores nuevos en las herramientas: usa TC/TCL, nunca un rojo fijo. Al cambiar de skin, Recolorear pasa cada tono usado al nuevo.
    public static partial class Tema
    {
        static Color? a;
        public static Color Txt = Color.Black;
        static readonly HashSet<int> usa = new HashSet<int>(), usaL = new HashSet<int>();

        public static Color Acento()
        {
            Skin k = null; if (App.Panel != null) App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out k);
            Color? mejor = null; double pm = 0.25;
            if (k != null)
            {
                var pesos = new (string, double)[] { ("Acento", 1.3), ("Borde", 1.2), ("BtnBorde", 1.1), ("Barra2", 1.0), ("BtnPress", 1.0), ("BtnHover", 1.0), ("BarraBtnTexto", 1.0), ("Barra1", 0.9), ("BtnFondo", 0.9), ("Fondo", 0.9) };
                foreach (var (n, peso) in pesos)
                {
                    if (!D.EsCol(k[n])) continue;
                    var c = k.Col(n);
                    int mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B));
                    double p = (mx - mn) / 255.0 * peso;
                    if (mx >= 60 && p > pm) { pm = p; mejor = c; }
                }
                if (D.EsCol(k["Tema"])) mejor = k.Col("Tema");   // una skin puede elegir su color
            }
            if (mejor == null) return Color.FromArgb(255, 0, 0);
            var m = mejor.Value; double f = 255.0 / Math.Max(m.R, Math.Max(m.G, m.B));
            var r = Color.FromArgb((int)Math.Min(255, m.R * f), (int)Math.Min(255, m.G * f), (int)Math.Min(255, m.B * f));
            // un acento muy oscuro (azul puro de Painter) no se lee sobre el fondo oscuro: se aclara un poco hacia blanco
            double lum = 0.299 * r.R + 0.587 * r.G + 0.114 * r.B;
            if (lum < 60) { double t = (90 - lum) / (255 - lum); r = Color.FromArgb((int)(r.R + (255 - r.R) * t), (int)(r.G + (255 - r.G) * t), (int)(r.B + (255 - r.B) * t)); }
            return r;
        }
        static Color Tono(Color x, int n) => Tono(x, n, deco);
        // con marco (Aero, Miku...) los tonos van del color del campo al acento (no hacia el negro: sobre el agua quedaban verdosos)
        static Color Tono(Color x, int n, Deco d) => d != null
            ? Color.FromArgb(d.Campo.R + (x.R - d.Campo.R) * n / 255, d.Campo.G + (x.G - d.Campo.G) * n / 255, d.Campo.B + (x.B - d.Campo.B) * n / 255)
            : Color.FromArgb(x.R * n / 255, x.G * n / 255, x.B * n / 255);
        static Color Claro(Color x, int n) => Color.FromArgb(x.R + (255 - x.R) * n / 255, x.G + (255 - x.G) * n / 255, x.B + (255 - x.B) * n / 255);
        public static Color TC(int n) { if (a == null) Calcular(); usa.Add(n); return Tono(a.Value, n); }
        public static Color TCL(int n) { if (a == null) Calcular(); usaL.Add(n); return Claro(a.Value, n); }
        static void Calcular()
        {
            a = Acento(); var x = a.Value;
            deco = ElegirDeco();
            if (deco != null) { a = deco.Acento; x = deco.Acento; }
            Txt = 0.299 * x.R + 0.587 * x.G + 0.114 * x.B > 60 ? Color.Black : Color.White;
            fondo = deco != null ? deco.Campo : FondoDeSkin();
            colorTitulo = null;
        }
        // ---- el fondo de las ventanas, a juego con la skin (oscuro siempre: los textos son claros) ----
        static Color? fondo;
        // ================= estilo Frutiger Aero (SeaDrive: estilo "web") =================
        // cielo y agua con degradado, brillos, burbujas, cabecera de cristal y botones de gel. Los textos siguen claros.
        /// el fondo de la ventana entera: en Aero, cielo + agua + burbujas; si no, solo la cabecera de la skin
        public static void Marco(Graphics g, float w, float h, float cab = 46)
        {
            if (a == null) Calcular();
            if (deco == null) { Cabecera(g, w, cab); return; }
            if (deco.Pintar != null) { deco.Pintar(g, w, h, cab); return; }
            PintarAero(g, w, h, cab);
        }
        static void PintarAero(Graphics g, float w, float h, float cab)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // cuerpo: azul de agua, más claro arriba
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(0, cab, w, h - cab + 1), Color.FromArgb(22, 112, 196), Color.FromArgb(5, 40, 86), 90f))
                g.FillRectangle(br, 0, cab, w, h - cab);
            // aurora: un brillo verde-agua abajo a la derecha y uno blanco arriba a la izquierda
            using (var gp = new System.Drawing.Drawing2D.GraphicsPath())
            {
                gp.AddEllipse(w * 0.45f, h * 0.55f, w * 0.9f, h * 0.8f);
                using (var pb = new System.Drawing.Drawing2D.PathGradientBrush(gp) { CenterColor = Color.FromArgb(70, 90, 230, 160), SurroundColors = new[] { Color.FromArgb(0, 90, 230, 160) } })
                    g.FillPath(pb, gp);
            }
            using (var gp = new System.Drawing.Drawing2D.GraphicsPath())
            {
                gp.AddEllipse(-w * 0.3f, cab - h * 0.25f, w * 0.9f, h * 0.6f);
                using (var pb = new System.Drawing.Drawing2D.PathGradientBrush(gp) { CenterColor = Color.FromArgb(55, 255, 255, 255), SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) } })
                    g.FillPath(pb, gp);
            }
            // una ola de luz cruzando
            using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255), 18f))
                g.DrawBezier(pen, -20, h * 0.62f, w * 0.3f, h * 0.48f, w * 0.65f, h * 0.82f, w + 20, h * 0.6f);
            // burbujas (siempre en el mismo sitio para cada tamaño de ventana)
            var rnd = new Random(7);
            for (int i = 0; i < 16; i++)
            {
                float r = 5 + (float)rnd.NextDouble() * 22, x = (float)rnd.NextDouble() * w, y = cab + 10 + (float)rnd.NextDouble() * (h - cab - 20);
                Burbuja(g, x, y, r);
            }
            // cabecera de cristal: cielo brillante con reflejo
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(0, 0, w, cab + 1), Color.FromArgb(140, 222, 255), Color.FromArgb(24, 128, 220), 90f))
                g.FillRectangle(br, 0, 0, w, cab);
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(0, 0, w, cab / 2 + 1), Color.FromArgb(150, 255, 255, 255), Color.FromArgb(35, 255, 255, 255), 90f))
                g.FillRectangle(br, 0, 0, w, cab / 2);
            using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1)) g.DrawLine(pen, 0, cab, w, cab);
            using (var pen = new Pen(Color.FromArgb(90, 0, 40, 90), 1)) g.DrawLine(pen, 0, cab + 1, w, cab + 1);
            g.SmoothingMode = sm;
        }
        static void Burbuja(Graphics g, float x, float y, float r)
        {
            using (var gp = new System.Drawing.Drawing2D.GraphicsPath())
            {
                gp.AddEllipse(x - r, y - r, 2 * r, 2 * r);
                using (var pb = new System.Drawing.Drawing2D.PathGradientBrush(gp) { CenterColor = Color.FromArgb(10, 255, 255, 255), SurroundColors = new[] { Color.FromArgb(70, 200, 240, 255) } })
                    g.FillPath(pb, gp);
            }
            using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1)) g.DrawEllipse(pen, x - r, y - r, 2 * r, 2 * r);
            using (var br = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.FillEllipse(br, x - r * 0.55f, y - r * 0.65f, r * 0.55f, r * 0.35f);
        }
        static System.Drawing.Drawing2D.GraphicsPath Redondo(RectangleF r, float rad)
        {
            var gp = new System.Drawing.Drawing2D.GraphicsPath(); float d = rad * 2;
            gp.AddArc(r.X, r.Y, d, d, 180, 90); gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90); gp.CloseFigure();
            return gp;
        }
        /// botón de gel (Aero): redondeado, con degradado y reflejo arriba. Elegido = turquesa; apagado = más transparente
        public static void Gel(Graphics g, Button b)
        {
            var rc = new RectangleF(0, 0, b.Width - 1, b.Height - 1);
            bool elegido = b.BackColor.ToArgb() == TC(255).ToArgb();
            bool apagado = b.ForeColor.ToArgb() == Color.FromArgb(95, 95, 95).ToArgb();
            bool encima = b.ClientRectangle.Contains(b.PointToClient(Control.MousePosition));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(b.Parent?.BackColor ?? F);
            var d = deco ?? DecoAero;
            if (d.Plano != null) { PlanoBoton(g, b, d, elegido, apagado, encima); return; }
            var (c1, c2) = elegido ? d.GelElegido : apagado ? d.GelApagado : encima ? d.GelEncima : d.GelNormal;
            float rad = Math.Min(rc.Height / 2f, 7 * App.K);
            using (var gp = Redondo(rc, rad))
            {
                using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(rc, c1, c2, 90f)) g.FillPath(br, gp);
                // reflejo de la mitad de arriba
                var arriba = new RectangleF(rc.X + 2, rc.Y + 1.5f, rc.Width - 4, rc.Height * 0.48f);
                if (arriba.Height > 2)
                    using (var gr = Redondo(arriba, Math.Min(arriba.Height / 2f, rad)))
                    using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(arriba, Color.FromArgb(150, 255, 255, 255), Color.FromArgb(25, 255, 255, 255), 90f))
                        g.FillPath(br, gr);
                using (var pen = new Pen(Color.FromArgb(elegido ? 230 : 150, d.GelBorde), 1)) g.DrawPath(pen, gp);
            }
            var txt = elegido ? d.GelTxtElegido : apagado ? Color.FromArgb(160, 175, 195) : Color.White;
            TextRenderer.DrawText(g, b.Text, b.Font, Rectangle.Round(rc), txt, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
        static readonly Dictionary<string, Font> negritas = new Dictionary<string, Font>();
        /// la negrita de este botón, más pequeña si el texto no cabe en su hueco
        static Font Negrita(string t, Font f, int w, int h)
        {
            string clave = $"{f.Name}|{f.Size}|{f.Unit}|{w}x{h}|{t}";
            if (negritas.TryGetValue(clave, out var r)) return r;
            if (negritas.Count > 400) negritas.Clear();   // textos que cambian mucho (porcentajes...)
            const TextFormatFlags fl = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            var suelto = new Size(99999, 99999);
            for (float s = f.Size; ; s -= 0.5f)
            {
                r = new Font(f.FontFamily, s, FontStyle.Bold, f.Unit);
                if (s <= f.Size * 0.65f || TextRenderer.MeasureText(t, r, new Size(w, 99999), fl).Height <= h
                    && t.Split(' ', '\n').All(p => TextRenderer.MeasureText(p, r, suelto, TextFormatFlags.NoPrefix).Width <= w)) return negritas[clave] = r;
                r.Dispose();
            }
        }
        /// botón plano de dibujos animados (Static Miku): un color por botón, borde negro gordo, lado de abajo y derecho más oscuros
        static void PlanoBoton(Graphics g, Button b, Deco d, bool elegido, bool apagado, bool encima)
        {
            int W = b.Width, H = b.Height;
            int i = Math.Abs(b.Left / 10 + b.Top / 10 * 3) % d.Plano.Length;
            var c = elegido ? d.GelElegido.Item1 : apagado ? d.GelApagado.Item1 : d.Plano[i];
            if (encima && !apagado) c = Color.FromArgb(c.R + (255 - c.R) / 3, c.G + (255 - c.G) / 3, c.B + (255 - c.B) / 3);
            using (var br = new SolidBrush(c)) g.FillRectangle(br, 0, 0, W, H);
            int sb = Math.Max(2, (int)Math.Round(3 * App.K)), gr = Math.Max(2, (int)Math.Round(2 * App.K));
            using (var br = new SolidBrush(Color.FromArgb(c.R * 7 / 10, c.G * 7 / 10, c.B * 7 / 10))) { g.FillRectangle(br, 0, H - sb - gr, W, sb); g.FillRectangle(br, W - sb - gr, 0, sb, H); }
            using (var br = new SolidBrush(d.GelBorde)) { g.FillRectangle(br, 0, 0, W, gr); g.FillRectangle(br, 0, H - gr, W, gr); g.FillRectangle(br, 0, 0, gr, H); g.FillRectangle(br, W - gr, 0, gr, H); }
            // cada botón ya es de un color: el elegido se distingue por el marco blanco de dentro
            if (elegido) using (var pen = new Pen(Color.White, gr + 1)) g.DrawRectangle(pen, gr * 2, gr * 2, W - gr * 4 - sb, H - gr * 4 - sb);
            var hueco = new Rectangle(gr, gr, W - 2 * gr - sb, H - 2 * gr - sb);
            TextRenderer.DrawText(g, b.Text, Negrita(b.Text, b.Font, hueco.Width, hueco.Height), hueco, apagado ? Color.FromArgb(70, 60, 90) : Color.Black,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
        /// las etiquetas sobre el fondo de la ventana se vuelven transparentes (así se ve el cielo de Aero detrás)
        public static void Transparentar()
        {
            foreach (var w in Herramientas.Ventanas.Where(v => !v.IsDisposed).ToList())
                foreach (Control c in w.Controls)
                    if (c is Label && c.BackColor.ToArgb() == F.ToArgb()) c.BackColor = Color.Transparent;
        }
        /// un color un poco más claro (para las ventanas de Ajustes, que son algo más claras que las herramientas)
        public static Color Subir(Color c, int n) => Color.FromArgb(Math.Min(255, c.R + n), Math.Min(255, c.G + n), Math.Min(255, c.B + n));
        /// el fondo de las ventanas de herramientas: el de la skin si es oscuro (c00lgui = negro);
        /// si la skin es clara (SeaDrive), su color principal muy oscuro (azul marino...)
        public static Color F { get { if (a == null) Calcular(); return fondo.Value; } }
        static Color FondoDeSkin()
        {
            Skin k = null; if (App.Panel != null) App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out k);
            if (k == null) return Color.Black;
            if (D.EsCol(k["TemaFondo"])) return k.Col("TemaFondo");   // una skin puede elegir el fondo de sus ventanas
            Color Bajar(Color c, int max) { int m = Math.Max(c.R, Math.Max(c.G, c.B)); if (m <= max) return c; return Color.FromArgb(c.R * max / m, c.G * max / m, c.B * max / m); }
            double Sat(Color c) { int m = Math.Max(c.R, Math.Max(c.G, c.B)), n = Math.Min(c.R, Math.Min(c.G, c.B)); return m == 0 ? 0 : (m - n) / (double)m; }
            if (D.EsCol(k["Fondo"]))
            {
                var f = k.Col("Fondo");
                if (Math.Max(f.R, Math.Max(f.G, f.B)) < 110) return Bajar(Color.FromArgb(f.R, f.G, f.B), 38);
            }
            foreach (var n in new[] { "Barra2", "Borde", "Barra1", "BtnPress", "Fondo" })
            {
                if (!D.EsCol(k[n])) continue;
                var c = k.Col(n);
                if (Sat(c) > 0.3 && Math.Max(c.R, Math.Max(c.G, c.B)) > 60) { var b = Bajar(Color.FromArgb(c.R, c.G, c.B), 34); return b; }
            }
            return Color.FromArgb(14, 14, 14);
        }
        /// la barra de arriba de las ventanas: los colores de la barra del panel de la skin (degradado) con su letra
        public static void Cabecera(Graphics g, float w, float h = 46)
        {
            Skin k = null; if (App.Panel != null) App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out k);
            if (k == null || !D.EsCol(k["Barra1"])) return;
            var c1 = k.Col("Barra1"); var c2 = D.EsCol(k["Barra2"]) ? k.Col("Barra2") : c1;
            // si la barra es negra o casi (c00lgui), no se pinta nada: se queda como siempre
            if (Math.Max(c1.R, Math.Max(c1.G, c1.B)) < 40 && Math.Max(c2.R, Math.Max(c2.G, c2.B)) < 40) return;
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(255, c1), Color.FromArgb(255, c2), 0f))
                g.FillRectangle(br, 0, 0, w, h);
        }
        /// el color del nombre de la skin sobre la cabecera (el del título del panel), o null = el acento de siempre
        public static Color? ColorTitulo() => colorTitulo ??= (CalcTitulo() ?? Color.Empty);
        static Color? colorTitulo;
        static readonly Dictionary<int, SolidBrush> pinceles = new Dictionary<int, SolidBrush>();
        static Brush Pincel(Color c) { int k = c.ToArgb(); if (!pinceles.TryGetValue(k, out var b)) pinceles[k] = b = new SolidBrush(c); return b; }
        /// para el nombre de arriba: el color del título de la skin si hay cabecera de colores; si no, el de siempre
        public static Brush PincelNombre(Brush def) => ColorTitulo() is Color c && c != Color.Empty ? Pincel(c) : def;
        public static Brush PincelSombra(Brush def) => ColorTitulo() is Color c && c != Color.Empty ? Pincel(Color.FromArgb(110, 0, 0, 0)) : def;
        public static Brush PincelSub(Brush def) => ColorTitulo() is Color c && c != Color.Empty ? Pincel(Color.FromArgb(200, c)) : def;
        static Color? CalcTitulo()
        {
            if (a == null) Calcular();
            if (deco?.Titulo is Color dt) return dt;
            Skin k = null; if (App.Panel != null) App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out k);
            if (k == null || !D.EsCol(k["Barra1"])) return null;
            var c1 = k.Col("Barra1"); var c2 = D.EsCol(k["Barra2"]) ? k.Col("Barra2") : c1;
            if (Math.Max(c1.R, Math.Max(c1.G, c1.B)) < 40 && Math.Max(c2.R, Math.Max(c2.G, c2.B)) < 40) return null;
            if (D.EsCol(k["TituloColor"])) return Color.FromArgb(255, k.Col("TituloColor"));
            return Color.White;
        }
        // nombre de arriba de las ventanas: el título de la skin (o su nombre)
        public static string Nombre()
        {
            if (App.Panel == null || !App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out var k)) return "EXE";
            return string.IsNullOrEmpty(k.Titulo) ? k.Nombre : k.Titulo;
        }
        static readonly Dictionary<string, (Font, int)> tnCache = new Dictionary<string, (Font, int)>();
        // fuente para el nombre (20 pt si cabe en $max; si no, más pequeña) y su y para que siga centrada
        public static (Font f, int y) FuenteNombre(Graphics g, string txt, float max)
        {
            var llave = txt + "|" + max;
            if (tnCache.TryGetValue(llave, out var r)) return r;
            int t = 20; Font ft = null;
            while (t > 10) { ft = G.FntP("Arial Black", t); if (g.MeasureString(txt, ft).Width <= max) break; ft.Dispose(); ft = null; t--; }
            ft ??= G.FntP("Arial Black", 10);
            return tnCache[llave] = (ft, 7 + (int)((20 - t) * 0.7));
        }
        // al cambiar de skin: cada tono del acento viejo pasa al mismo tono del nuevo en todas las ventanas abiertas
        public static void Recolorear()
        {
            var viejo = a; var txtV = Txt; var fondoV = fondo; var decoV = deco;
            Calcular(); EditorNuevo.Recolorear(); Oficina.Recolorear();
            var vent = Herramientas.Ventanas.Where(w => !w.IsDisposed).ToList();
            if (vent.Count == 0) return;
            bool mismoFondo = fondoV == null || fondoV.Value.ToArgb() == fondo.Value.ToArgb();
            if ((viejo == null || viejo.Value.ToArgb() == a.Value.ToArgb()) && mismoFondo) { foreach (var w in vent) w.Invalidate(true); return; }
            var mapa = new Dictionary<int, Color>();
            foreach (var n in usa) mapa[Tono(viejo.Value, n, decoV).ToArgb()] = Tono(a.Value, n);
            foreach (var n in usaL) { var o = Claro(viejo.Value, n).ToArgb(); if (!mapa.ContainsKey(o)) mapa[o] = Claro(a.Value, n); }
            // los grises (blanco y negro incluidos) nunca son del acento
            foreach (var o in mapa.Keys.ToList()) { var c = Color.FromArgb(o); if (c.R == c.G && c.G == c.B) mapa.Remove(o); }
            if (!mismoFondo) mapa[fondoV.Value.ToArgb()] = fondo.Value;   // el fondo de la skin de antes → el de la nueva
            foreach (var w in vent) { try { Pasar(w, mapa, txtV); w.Invalidate(true); } catch (Exception ex) { App.Log("Recolorear", ex); } }
            Transparentar();
        }
        static void Pasar(Control c, Dictionary<int, Color> mapa, Color txtV)
        {
            if (mapa.TryGetValue(c.BackColor.ToArgb(), out var nb)) c.BackColor = nb;
            if (mapa.TryGetValue(c.ForeColor.ToArgb(), out var nf)) c.ForeColor = nf;
            if (c is ButtonBase bb)
            {
                var fa = bb.FlatAppearance;
                if (mapa.TryGetValue(fa.BorderColor.ToArgb(), out var x1)) fa.BorderColor = x1;
                if (mapa.TryGetValue(fa.MouseOverBackColor.ToArgb(), out var x2)) fa.MouseOverBackColor = x2;
                if (mapa.TryGetValue(fa.MouseDownBackColor.ToArgb(), out var x3)) fa.MouseDownBackColor = x3;
                if (c.BackColor.ToArgb() == a.Value.ToArgb() && c.ForeColor.ToArgb() == txtV.ToArgb()) c.ForeColor = Txt;
            }
            if (c is RichTextBox rt && rt.TextLength > 0)
            {
                // las líneas ya escritas de la consola: se cambia la tabla de colores del RTF
                var rtf = Regex.Replace(rt.Rtf, @"\\red(\d+)\\green(\d+)\\blue(\d+);", m =>
                {
                    var v = Color.FromArgb(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)).ToArgb();
                    return mapa.TryGetValue(v, out var n) ? $"\\red{n.R}\\green{n.G}\\blue{n.B};" : m.Value;
                });
                if (rtf != rt.Rtf) { rt.Rtf = rtf; rt.SelectionStart = rt.TextLength; rt.ScrollToCaret(); }
            }
            foreach (Control h in c.Controls) Pasar(h, mapa, txtV);
        }
    }

    // ================= botones de las herramientas =================
    public static class HBoton
    {
        public static Button Nuevo(string texto, int x, int y, int w, int h, Action accion, double tam = 9)
        {
            var b = new Button
            {
                Text = texto, FlatStyle = FlatStyle.Flat, TabStop = false, BackColor = Tema.F, ForeColor = Color.White, UseMnemonic = false,
                Font = G.Fnt("Arial", tam, FontStyle.Bold), Location = new Point(x, y), Size = new Size(w, h), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Tema.TC(255); b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Tema.TC(45); b.FlatAppearance.MouseDownBackColor = Tema.TC(255);
            if (accion != null) b.Click += (s, e) => { try { accion(); } catch (Exception ex) { App.Log("boton " + texto, ex); } };
            // Aero: botón de gel (se pinta encima; con otra skin no hace nada)
            b.Paint += (s, e) => { if (Tema.ConMarco) try { Tema.Gel(e.Graphics, b); } catch (Exception ex) { App.Log("gel", ex); } };
            b.MouseEnter += (s, e) => { if (Tema.ConMarco) b.Invalidate(); };
            b.MouseLeave += (s, e) => { if (Tema.ConMarco) b.Invalidate(); };
            return b;
        }
        // elegido = relleno del acento y letra negra; apagado = no cuenta ahora (gris, pero se puede pulsar).
        // OJO: no uses Enabled = false en botones planos: WinForms los deja sin texto.
        public static void Marcar(Button b, bool si, bool apagado = false)
        {
            if (apagado)
            {
                b.BackColor = si ? Tema.TC(60) : Tema.F; b.ForeColor = Color.FromArgb(95, 95, 95);
                b.FlatAppearance.BorderColor = Tema.TC(90); b.FlatAppearance.MouseOverBackColor = b.BackColor; return;
            }
            b.FlatAppearance.BorderColor = Tema.TC(255);
            if (si) { b.BackColor = Tema.TC(255); b.ForeColor = Tema.Txt; b.FlatAppearance.MouseOverBackColor = Tema.TC(255); }
            else { b.BackColor = Tema.F; b.ForeColor = Color.White; b.FlatAppearance.MouseOverBackColor = Tema.TC(45); }
        }
    }

    // ================= motor: yt-dlp, ffmpeg, ffprobe, deno =================
    // Aquí se decide DÓNDE está cada programa, y lo usan todos: las herramientas y Ajustes > Descargas. Primero el del panel
    // (herramientas\) y, si no está, el que ya tenga el PC (PATH, winget, %USERPROFILE%\herramientas).
    public static class Motor
    {
        // herramientas\ del programa (no se sube a GitHub). Para pruebas, la variable de entorno EXE_MOTOR apunta a otra carpeta.
        public static string Dir => Environment.GetEnvironmentVariable("EXE_MOTOR") is string m && m.Length > 0 ? m : Lab.Herramientas ?? App.Ruta("herramientas");
        /// pruebas: como si el PC no tuviera nada instalado
        static bool SoloPropio => Environment.GetEnvironmentVariable("EXE_MOTOR_SOLO") == "1";
        /// programas que están pero no arrancan (los apunta Extensiones al probarlos): se saltan, como si no estuvieran
        static readonly HashSet<string> rotos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static bool Roto(string ruta) { lock (rotos) return rotos.Contains(ruta); }
        public static void PonerRoto(string ruta, bool si) { lock (rotos) { if (si) rotos.Add(ruta); else rotos.Remove(ruta); } }
        public static void OlvidarRotos() { lock (rotos) rotos.Clear(); }

        // el PATH de este programa es el de cuando se abrió: si instalas algo después (winget), no sale. Por eso se mira también el del registro.
        static string[] carpetas; static int carpetasT;
        static string[] Carpetas()
        {
            var c = carpetas; if (c != null && unchecked(App.Ahora - carpetasT) < 4000) return c;
            var l = new List<string>();
            foreach (var donde in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
                try { l.AddRange((Environment.GetEnvironmentVariable("PATH", donde) ?? "").Split(';')); } catch { }
            l.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Links"));
            carpetasT = App.Ahora;
            return carpetas = l.Select(x => x.Trim().Trim('"')).Where(x => x != "").Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        static bool Vale(string ruta) { try { return File.Exists(ruta) && !Roto(ruta); } catch { return false; } }
        static IEnumerable<string> EnPath(string exe) => Carpetas().Select(p => { try { return Path.Combine(p, exe); } catch { return ""; } }).Where(Vale);
        static string Usuario(string rel) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "herramientas", rel);

        public static string YtPropio => Path.Combine(Dir, "yt-dlp.exe");
        public static string FfPropio => Path.Combine(Dir, @"ffmpeg\ffmpeg.exe");
        public static string DePropio => Path.Combine(Dir, "deno.exe");
        public static string Yt
        {
            get
            {
                if (Vale(YtPropio)) return YtPropio;
                if (SoloPropio) return "";
                var c = Usuario(@"yt-dlp\yt-dlp.exe"); if (Vale(c)) return c;
                return EnPath("yt-dlp.exe").FirstOrDefault() ?? "";
            }
        }
        static bool ConProbe(string ff) => File.Exists(Path.Combine(Path.GetDirectoryName(ff), "ffprobe.exe"));
        internal static IEnumerable<string> LosFf()
        {
            if (Vale(FfPropio)) yield return FfPropio;
            if (SoloPropio) yield break;
            foreach (var p in EnPath("ffmpeg.exe")) yield return p;
            var d = Usuario("ffmpeg"); string[] l = null;
            try { if (Directory.Exists(d)) l = Directory.GetFiles(d, "ffmpeg.exe", SearchOption.AllDirectories); } catch { }
            foreach (var p in l ?? new string[0]) if (Vale(p)) yield return p;
        }
        // el primero que tenga ffprobe al lado (el Taller y el Editor necesitan los dos); si ninguno lo tiene, el primero que haya
        public static string Ff
        {
            get
            {
                string primero = "";
                foreach (var p in LosFf()) { if (ConProbe(p)) return p; if (primero == "") primero = p; }
                return primero;
            }
        }
        // ffprobe va siempre al lado de ffmpeg
        public static string Fp { get { var f = Ff; if (f == "") return ""; var p = Path.Combine(Path.GetDirectoryName(f), "ffprobe.exe"); return File.Exists(p) ? p : ""; } }
        public static string De => Vale(DePropio) ? DePropio : SoloPropio ? "" : EnPath("deno.exe").FirstOrDefault() ?? "";
    }

    // ================= bajar cosas de internet =================
    public static class Red
    {
        /// el error de una descarga, en cristiano
        public static string Explicar(Exception ex)
        {
            while (ex is AggregateException && ex.InnerException != null) ex = ex.InnerException;
            var t = ex.Message; for (var e = ex.InnerException; e != null; e = e.InnerException) t += " " + e.Message;
            return Explicar(t);
        }
        public static string Explicar(string t)
        {
            bool Es(string p) => Regex.IsMatch(t ?? "", p, RegexOptions.IgnoreCase);
            if (Es("espacio en disco|espacio suficiente|not enough space|disk full|os error 112")) return "no queda sitio en el disco.";
            if (Es("resolver el nombre|resolve|dns error|No such host|conectar con el servidor|connect to the remote|unreachable")) return "no hay internet (o algo lo está cortando).";
            if (Es(@"\(429\)|\(403\)|429 |403 ")) return "GitHub no deja bajar más por ahora. Prueba en un rato.";
            if (Es(@"\(404\)|404 ")) return "ya no está en su web oficial.";
            if (Es(@"\(5\d\d\)|50\d ")) return "la web oficial está fallando. Prueba en un rato.";
            if (Es("canceled|cancelada|tiempo de espera|timed out|se ha agotado|no responde|parada")) return "internet va muy lento o se ha cortado.";
            if (Es("denegado|denied")) return "Windows no deja escribir en la carpeta (¿el antivirus, o el programa está en uso?).";
            if (Es("MSVCP|VCRUNTIME|DLL load failed")) return "falta el «Visual C++» de Microsoft (busca «vc_redist x64» en microsoft.com, instálalo y prueba otra vez).";
            return (t ?? "").Trim();
        }
        /// baja un archivo pequeño a memoria y comprueba su huella. Si se corta, lo intenta 3 veces
        public static async System.Threading.Tasks.Task<byte[]> Bajar(string url, string sha256)
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            for (int vez = 1; ; vez++)
            {
                try
                {
                    byte[] b;
                    using (var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(3) }) b = await http.GetByteArrayAsync(url);
                    string h; using (var s = System.Security.Cryptography.SHA256.Create()) h = BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
                    if (h != sha256) throw new Exception("lo que ha llegado no es el archivo oficial (su huella no coincide). No se instala, por seguridad.");
                    return b;
                }
                catch (Exception) when (vez < 3) { }
                await System.Threading.Tasks.Task.Delay(1500 * vez);
            }
        }
    }

    // ================= textos y números =================
    public static class Util
    {
        public static double Num(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : -1.0;
        public static string Tam(double b)
        {
            if (b < 0) return "?";
            if (b >= 1 << 30) return (b / (1 << 30)).ToString("N2") + " GB";
            if (b >= 1 << 20) return (b / (1 << 20)).ToString("N1") + " MB";
            return (b > 0 && b < 1024 ? 1 : b / 1024).ToString("N0") + " KB";
        }
        public static string Reloj(double s)
        {
            if (s < 0) return "";
            int x = (int)s;
            return x >= 3600 ? $"{x / 3600}:{x % 3600 / 60:00}:{x % 60:00}" : $"{x / 60}:{x % 60:00}";
        }
        // un argumento para la línea de comandos de Windows (comillas y barras como las entiende yt-dlp / ffmpeg)
        public static string Arg(string s)
        {
            s ??= "";
            if (s.Length > 0 && !Regex.IsMatch(s, "[\\s\"]")) return s;
            s = Regex.Replace(s, "(\\\\*)\"", "$1$1\\\"");
            s = Regex.Replace(s, "(\\\\+)$", "$1$1");
            return "\"" + s + "\"";
        }
        public static string Args(IEnumerable<string> l) => string.Join(" ", l.Select(Arg));
        // carpeta de descargas elegida (o Descargas)
        public static string Carpeta()
        {
            var c = App.Aj.DscCarpeta;
            if (!string.IsNullOrEmpty(c) && Directory.Exists(c)) return c;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
    }

    // el personaje comenta algo que normalmente cuesta dinero: usa sus frases "Gratis" (si no tiene, dice $normal)
    public static class Gratis
    {
        public static void Avisar(string normal)
        {
            Luces.Reaccion(System.Drawing.Color.FromArgb(0, 255, 220));   // ha acabado una descarga, un trabajo del Taller...
            try
            {
                // con el panel escondido: un globo junto al reloj (el personaje no está a la vista)
                if (App.Panel != null && App.Panel.Escondido) { Bandeja.Globo(normal); return; }
                var p = App.Panel; if (p == null || p.Ocupado) return;
                var l = App.Azar(p.Sk.L("Gratis"));
                if (string.IsNullOrEmpty(l)) { if (!string.IsNullOrEmpty(normal)) p.Decir(normal); return; }
                if (!p.Es.DecirHerramienta(l)) p.Decir(l);
            }
            catch (Exception ex) { App.Log("Gratis", ex); }
        }
    }

    // qué es un archivo según ffprobe: Tipo "video"/"audio"/"imagen" ("" si nada), Dur, W, H, Fps, VCod, ACod, Tam, Error
    public class MedioInfo { public string Tipo = "", VCod = "", ACod = "", Error = ""; public double Dur, Fps; public int W, H, Giro; public long Tam; }
    public static class Medio
    {
        public static readonly string[] Imagenes = { ".png", ".jpg", ".jpeg", ".jfif", ".webp", ".bmp", ".ico", ".tif", ".tiff" };   // $TalImagenes (el GIF cuenta como vídeo)
        // más formatos que ffmpeg abre y el editor acepta (el navegador no siempre: entonces se convierten solos)
        public static readonly string[] MasImagenes = { ".avif", ".heic", ".heif", ".svg", ".tga", ".jxl", ".jp2", ".apng" };
        public static readonly string[] MasAudio = { ".m4b", ".mka", ".aiff", ".aif", ".amr", ".ac3", ".mp2", ".caf", ".au", ".weba", ".oga" };
        public static readonly string[] MasVideo = { ".mpg", ".mpeg", ".3gp", ".3g2", ".m2ts", ".mts", ".vob", ".ogv", ".m2v" };
        /// todo lo que entra en el editor
        public static readonly string[] DelEditor = VentanaPanel.ExtVideo.Concat(MasVideo).Concat(new[] { ".gif" }).Concat(VentanaPanel.ExtAudio).Concat(MasAudio).Concat(Imagenes).Concat(MasImagenes).ToArray();
        public static MedioInfo Info(string ruta)
        {
            var info = new MedioInfo();
            try { info.Tam = new FileInfo(ruta).Length; } catch { }
            var fp = Motor.Fp; if (fp == "") { info.Error = "falta ffprobe"; return info; }
            try
            {
                var psi = new ProcessStartInfo(fp, Util.Args(new[] { "-v", "error", "-show_entries", "format=duration:stream=codec_type,codec_name,width,height,avg_frame_rate:stream_disposition=attached_pic:stream_side_data=rotation", "-of", "json", ruta }))
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
                using (var p = Process.Start(psi))
                {
                    var tOut = p.StandardOutput.ReadToEndAsync(); p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(8000)) { try { p.Kill(); } catch { } throw new Exception("ffprobe tarda demasiado"); }
                    var j = D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(tOut.Result));
                    info.Dur = Math.Max(0.0, D.Num(D.Get(D.Dic(D.Get(j, "format")), "duration"), 0));
                    foreach (var so in D.Arr(j.TryGetValue("streams", out var st) ? st : null))
                    {
                        var s = D.Dic(so); string tipo = D.Str(s.TryGetValue("codec_type", out var ct) ? ct : null);
                        bool portada = D.Int(D.Get(D.Dic(D.Get(s, "disposition")), "attached_pic")) == 1;
                        if (tipo == "video" && info.VCod == "" && !portada)
                        {
                            info.VCod = D.Str(s["codec_name"]) ?? ""; info.W = D.Int(s.TryGetValue("width", out var w) ? w : 0); info.H = D.Int(s.TryGetValue("height", out var h) ? h : 0);
                            var fr = (D.Str(s.TryGetValue("avg_frame_rate", out var f) ? f : "") ?? "").Split('/');
                            if (fr.Length == 2 && Util.Num(fr[1]) > 0) info.Fps = Util.Num(fr[0]) / Util.Num(fr[1]);
                            foreach (var sd in D.Arr(D.Get(s, "side_data_list"))) if (D.Get(D.Dic(sd), "rotation") != null) info.Giro = D.Int(D.Get(D.Dic(sd), "rotation"));   // vídeos de móvil
                        }
                        if (tipo == "audio" && info.ACod == "") info.ACod = D.Str(s["codec_name"]) ?? "";
                    }
                }
            }
            catch (Exception ex) { info.Error = ex.Message; }
            var ext = Path.GetExtension(ruta).ToLowerInvariant();
            if (Imagenes.Contains(ext) && info.VCod != "") info.Tipo = "imagen";
            else if (info.VCod != "" && (info.Dur > 0 || ext == ".gif")) info.Tipo = "video";
            else if (info.ACod != "") info.Tipo = "audio";
            else if (info.VCod != "") info.Tipo = "imagen";
            return info;
        }
    }
}
