// Clips: la ventana (encender, qué y cuánto se graba, la tecla y la lista de clips). El motor está en Clips.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Clips
    {
        const int CW = 640, CH = 740, YO = 156, YL = 400;
        public static Form Ventana; static bool saliendo, cogiendo;
        static System.Windows.Forms.Panel lista; static Button bActivar, bYa, bTecla, bMusica; static readonly List<(Button b, Func<bool> si)> marcas = new List<(Button, Func<bool>)>();
        static string estado = ""; static bool estadoMal; static int estadoHasta; static string confirmar = ""; static int nLista;
        static readonly Color Claro = Color.FromArgb(225, 225, 225), Verde = Color.FromArgb(70, 220, 110), Rojo = Color.FromArgb(255, 120, 110);
        static Color Gris => VentanaHerr.Gris;
        static void Estado(string t, bool mal, int ms = 9000) { estado = t; estadoMal = mal; estadoHasta = App.Ahora + ms; Ventana?.Invalidate(); }

        public static void Mostrar()
        {
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Refrescar(); Lista(); return; }
            saliendo = cogiendo = false; marcas.Clear();
            var f = VentanaHerr.Nueva("Clips", CW, CH, Pintar, () => saliendo);
            bActivar = HBoton.Nuevo("", 16, 58, 240, 42, () => { if (Problema.StartsWith("Falta")) { VentanaAjustes.MostrarDescargas(); return; } Activar(!App.Aj.ClipActivo); Refrescar(); }, 11);
            bYa = HBoton.Nuevo("", 266, 58, 358, 42, () => _ = Guardar(), 11); f.Controls.Add(bActivar); f.Controls.Add(bYa);
            var aj = App.Aj; int y = YO, x;
            void Fila(params (string t, int w, Func<bool> si, Action pon, string ayuda)[] l)
            {
                if (!Lab.Todo) l = l.Where(q => q.t != "AMIGOS APARTE").ToArray();
                x = 130;
                foreach (var (t, w, si, pon, ayuda) in l)
                {
                    var b = HBoton.Nuevo(t, x, y, w, 30, () => { pon(); Rehacer(); Refrescar(); }, 8.5); marcas.Add((b, si)); f.Controls.Add(b); x += w + 8;
                    if (ayuda != null) { var tip = new ToolTip(); tip.SetToolTip(b, ayuda); f.Disposed += (s, e) => tip.Dispose(); }
                }
                y += 38;
            }
            Fila(("SOLO JUGANDO", 150, () => !App.Aj.ClipSiempre, () => App.Aj.ClipSiempre = false, "Graba la ventana del juego. Lo demás (Discord, el navegador...) no sale."),
                 ("SIEMPRE", 110, () => App.Aj.ClipSiempre, () => App.Aj.ClipSiempre = true, "Graba toda la pantalla principal mientras c00lgui esté abierto."));
            Fila(new[] { (15, "15 s"), (30, "30 s"), (60, "1 min"), (120, "2 min") }.Select(q => (q.Item2, 80, (Func<bool>)(() => App.Aj.ClipSeg == q.Item1), (Action)(() => App.Aj.ClipSeg = q.Item1), (string)null)).ToArray());
            Fila(new[] { ("720", "720p"), ("1080", "1080p"), ("original", "ORIGINAL") }.Select(q => (q.Item2, 90, (Func<bool>)(() => App.Aj.ClipCalidad == q.Item1), (Action)(() => App.Aj.ClipCalidad = q.Item1), (string)null))
                .Concat(new[] { 30, 60 }.Select(q => (q + " FPS", 80, (Func<bool>)(() => App.Aj.ClipFps == q), (Action)(() => App.Aj.ClipFps = q), (string)null))).ToArray());
            Fila(("TAMBIÉN MI MICRO", 170, () => App.Aj.ClipMicro, () => App.Aj.ClipMicro = !App.Aj.ClipMicro, "Mete tu voz en el clip, con el micro que tengas puesto en Windows."),
                 ("ABRIR EN EL EDITOR", 180, () => App.Aj.ClipAbrir, () => App.Aj.ClipAbrir = !App.Aj.ClipAbrir, "Al guardar un clip se abre en el editor. Si estás jugando, espera a que cierres el juego."),
                 ("AMIGOS APARTE", 128, () => App.Aj.ClipPistas, () => App.Aj.ClipPistas = !App.Aj.ClipPistas, "El clip suena igual, pero luego puedes bajar o quitar a tus amigos: botón SONIDO de cada clip. Con Discord o TeamSpeak abiertos."));
            // el resumen de la partida (ClipsResumen.cs): no hace falta empezar a grabar de nuevo
            void Res(string t, int px, int w, Func<bool> si, Action pon, string ayuda) { var b = HBoton.Nuevo(t, px, y, w, 30, () => { pon(); App.Aj.Guardar(); Refrescar(); }, 8.5); marcas.Add((b, si)); f.Controls.Add(b); var tip = new ToolTip(); tip.SetToolTip(b, ayuda); f.Disposed += (s, e) => tip.Dispose(); }
            Res("AL ACABAR DE JUGAR", 130, 170, () => App.Aj.ClipResumen, () => App.Aj.ClipResumen = !App.Aj.ClipResumen, "Mientras juegas guardo los mejores momentos (gritos, tiros, subidones) y, al cerrar el juego, te monto un vídeo.");
            Res("TAMBIÉN DE PIE", 308, 130, () => App.Aj.ClipVertical, () => App.Aj.ClipVertical = !App.Aj.ClipVertical, "Otro vídeo igual en vertical, para TikTok, Shorts o Reels.");
            bMusica = HBoton.Nuevo("", 446, y, 178, 30, () => MenuMusica(), 8.5); f.Controls.Add(bMusica); y += 38;
            bTecla = HBoton.Nuevo("", 130, y, 230, 30, () => { cogiendo = !cogiendo; f.Tag = cogiendo ? "tecla" : null; PonerTecla(!cogiendo && App.Aj.ClipActivo); Refrescar(); }, 8.5); f.Controls.Add(bTecla);
            f.KeyDown += (s, e) =>
            {
                if (!cogiendo) return; e.Handled = e.SuppressKeyPress = true;
                if (e.KeyCode != Keys.Escape) { var t = EscribirTecla(e.KeyData); if (t == null) return; App.Aj.ClipTecla = t; App.Aj.Guardar(); }
                cogiendo = false; f.Tag = null; PonerTecla(App.Aj.ClipActivo); Refrescar();
            };
            f.VisibleChanged += (s, e) => { if (!f.Visible && cogiendo) { cogiendo = false; f.Tag = null; PonerTecla(App.Aj.ClipActivo); } };
            f.Controls.Add(HBoton.Nuevo("ABRIR CARPETA", CW - 156, YL, 140, 28, () => { Directory.CreateDirectory(Carpeta); if (!Prueba) Process.Start("explorer.exe", "\"" + Carpeta + "\""); }, 8.5));
            lista = VentanaHerr.Zona(12, YL + 36, CW - 24, CH - YL - 36 - 34); f.Controls.Add(lista);
            var rel = new Timer { Interval = 500 }; rel.Tick += (s, e) => { if (f.Visible) f.Invalidate(new Rectangle(0, 0, f.Width, G.Z(YO))); }; rel.Start();
            f.Disposed += (s, e) => { rel.Dispose(); if (Ventana == f) Ventana = null; };
            Ventana = f; Refrescar(); VentanaHerr.Colocar(f); Lista(); f.Show();
        }

        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; var aj = App.Aj;
            bActivar.Text = Problema.StartsWith("Falta") ? "INSTALAR MOTOR" : aj.ClipActivo ? "✔ CLIPS ACTIVADOS" : "ACTIVAR CLIPS"; HBoton.Marcar(bActivar, aj.ClipActivo);
            bYa.Text = "¡CLIPÉALO!  (" + aj.ClipTecla + ")"; HBoton.Marcar(bYa, false, !aj.ClipActivo);
            bMusica.Text = "MÚSICA: " + (aj.ClipMusica == "no" ? "NO" : aj.ClipMusica == "" ? "C00LGUI" : "LA TUYA");
            foreach (var (b, si) in marcas) HBoton.Marcar(b, si());
            bTecla.Text = cogiendo ? "PULSA LA TECLA NUEVA… (Esc = no)" : aj.ClipTecla; HBoton.Marcar(bTecla, cogiendo); Ventana.Invalidate();
        }

        static void MenuMusica()
        {
            var m = new ContextMenuStrip(); void P(string t, bool si, Action a) { var i = new ToolStripMenuItem(t) { Checked = si }; i.Click += (s, e) => { a(); App.Aj.Guardar(); Refrescar(); }; m.Items.Add(i); } var aj = App.Aj; bool tuya = aj.ClipMusica != "" && aj.ClipMusica != "no";
            P("La que hago yo (no te la quitan de TikTok)", aj.ClipMusica == "", () => aj.ClipMusica = "");
            P(tuya ? "La tuya: " + Path.GetFileName(aj.ClipMusica) + "…" : "Elegir una canción tuya…", tuya, () => { using (var d = new OpenFileDialog { Title = "Música para el resumen", Filter = "Música|*.mp3;*.m4a;*.wav;*.flac;*.ogg;*.opus;*.aac|Todo|*.*" }) if (d.ShowDialog(Ventana) == DialogResult.OK) aj.ClipMusica = d.FileName; });
            P("Sin música", aj.ClipMusica == "no", () => aj.ClipMusica = "no"); m.Closed += (s, e) => m.BeginInvoke((Action)m.Dispose); m.Show(bMusica, new Point(0, bMusica.Height));
        }

        static void Pintar(Graphics g)
        {
            using (var ff = G.FntP("Arial", 10, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var fe = G.FntP("Arial", 9, FontStyle.Bold)) using (var ac = new SolidBrush(Tema.TC(255))) using (var gr = new SolidBrush(Gris)) using (var cl = new SolidBrush(Claro))
            using (var ve = new SolidBrush(Verde)) using (var ro = new SolidBrush(Rojo)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                var aj = App.Aj; string a, b; Brush c = cl;
                if (!aj.ClipActivo) { a = "Apagado"; b = "Actívalo y, mientras juegas, recuerdo siempre lo último. Pulsas la tecla y se guarda."; }
                else if (Problema != "") { a = "Hay un problema"; b = Problema; c = ro; }
                else if (Grabando) { a = "● Recordando: " + QueGraba; b = $"Los últimos {Math.Min(aj.ClipSeg, (int)Segundos)} s, en la memoria ({Memoria >> 20} MB). Comprime: {ConQue}." + (AmigosAparte ? " Tus amigos van aparte." : ""); c = ve; }
                else if (preparando || video != null) { a = "Preparándome…"; b = "Un par de segundos."; }
                else { a = "Esperando a que juegues"; b = "Abre un juego. Si no lo reconozco, ponlo a pantalla completa o elige SIEMPRE."; }
                if (aj.ClipActivo && aj.ClipResumen && Problema == "") { if (aj.ClipSiempre) b += " El resumen solo va con SOLO JUGANDO."; else if (Grabando) b += $" Momentos buenos: {Momentos}."; }
                if (Montando) { a = "Montando el resumen de tu partida…"; b = "Te aviso cuando esté. Puedes seguir usando el PC."; c = ve; }
                if (Guardando) { a = "Guardando el clip…"; b = "Un momento."; }
                else if (estado != "" && App.Ahora - estadoHasta < 0) { a = estado; b = ""; c = estadoMal ? ro : ve; }
                g.DrawString(a, b == "" ? fe : ff, c, new RectangleF(16, 106, CW - 32, b == "" ? 38 : 18), sf); g.DrawString(b, fp, gr, new RectangleF(16, 126, CW - 32, 30), sf);
                int y = YO + 8; foreach (var t in new[] { "CUÁNDO", "LOS ÚLTIMOS", "CALIDAD", "EXTRAS", "RESUMEN", "LA TECLA" }) { g.DrawString(t, fe, ac, 16, y); y += 38; }
                if (aj.ClipActivo && !cogiendo && !Prueba && !TeclaPuesta) g.DrawString("⚠ Otro programa ya usa esa tecla.", fp, ro, 370, y - 37); else g.DrawString("Púlsalo y pulsa la que quieras.", fp, gr, 370, y - 37);
                using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, YL - 8, CW - 12, YL - 8); g.DrawLine(pen, 12, CH - 30, CW - 12, CH - 30); }
                g.DrawString($"TUS CLIPS ({nLista})", ff, ac, 16, YL + 6); g.DrawString((aj.ClipResumen ? "Para el resumen guardo hasta 10 momentos cortos, y luego los borro." : "No se escribe nada en el disco hasta que pulsas la tecla.") + " Todo va a Vídeos\\Clips c00lgui.", fp, gr, 16, CH - 23);
            }
        }

        /// rehace la lista (los 40 últimos)
        public static void Lista()
        {
            if (lista == null || lista.IsDisposed || Ventana == null || !Ventana.IsHandleCreated && nLista < 0) return;
            FileInfo[] l; try { l = Directory.Exists(Carpeta) ? new DirectoryInfo(Carpeta).GetFiles("*.mp4").OrderByDescending(x => x.LastWriteTime).ToArray() : new FileInfo[0]; } catch { l = new FileInfo[0]; }
            nLista = l.Length; lista.SuspendLayout(); VentanaHerr.Vaciar(lista); int y = 2; var sin = new List<string>();
            if (l.Length == 0) lista.Controls.Add(VentanaHerr.Texto("Todavía no tienes clips. Actívalo, juega, y cuando pase algo bueno pulsa " + App.Aj.ClipTecla + ".", 4, 8, 570, 40, 9, Claro));
            foreach (var c in l.Take(40))
            {
                var r = c.FullName; var mini = MiniDe(r); double d = 0;
                try { d = double.Parse(File.ReadAllText(Path.ChangeExtension(mini, ".txt")), CultureInfo.InvariantCulture); } catch { sin.Add(r); }
                var pb = new PictureBox { Location = new Point(4, y), Size = new Size(120, 68), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Image = Tarjeta.Leer(mini), Cursor = Cursors.Hand }; pb.Click += (s, e) => { if (!Prueba) Process.Start(new ProcessStartInfo(r) { UseShellExecute = true }); };
                lista.Controls.Add(pb); lista.Controls.Add(VentanaHerr.Texto(Path.GetFileNameWithoutExtension(r), 134, y, PistasDe(r).Length > 1 ? 300 : 440, 18, 9.5, Color.White, FontStyle.Bold));
                if (PistasDe(r).Length > 1) { Button bs = null; bs = HBoton.Nuevo("SONIDO", 440, y + 4, 110, 28, () => MenuSonido(r, bs), 8.5); lista.Controls.Add(bs); }
                lista.Controls.Add(VentanaHerr.Texto((d > 0 ? Util.Reloj(Math.Round(d)) + "  ·  " : "") + Util.Tam(c.Length) + "  ·  " + c.LastWriteTime.ToString("d MMM, HH:mm", new CultureInfo("es-ES")), 134, y + 18, PistasDe(r).Length > 1 ? 300 : 440, 16, 8.5, Gris));
                lista.Controls.Add(HBoton.Nuevo("EDITAR", 134, y + 38, 100, 28, () => Editar(r), 8.5));
                lista.Controls.Add(HBoton.Nuevo("COPIAR PARA DISCORD", 242, y + 38, 190, 28, () => ParaDiscord(r), 8.5));
                Button bb = null; bb = HBoton.Nuevo("BORRAR", 440, y + 38, 110, 28, () =>
                {
                    if (confirmar != r) { confirmar = r; bb.Text = "¿SEGURO?"; var t = new Timer { Interval = 3000 }; t.Tick += (s, e) => { t.Dispose(); if (confirmar == r) confirmar = ""; if (!bb.IsDisposed) bb.Text = "BORRAR"; }; t.Start(); return; }
                    confirmar = ""; Borrar(r);
                }, 8.5); lista.Controls.Add(bb);
                y += 80;
            }
            VentanaHerr.EscalarNuevos(lista); lista.ResumeLayout(); Seguro(Tema.Transparentar); Ventana.Invalidate();
            if (sin.Count > 0 && Motor.Ff != "") HacerMinis(sin);
        }
        static bool haciendo; static readonly HashSet<string> probados = new HashSet<string>();
        static async void HacerMinis(List<string> l)   // clips copiados a mano a la carpeta
        {
            l = l.Where(probados.Add).ToList(); if (haciendo || l.Count == 0) return; haciendo = true;
            try { await Task.Run(() => l.ForEach(Mini)); } finally { haciendo = false; } Lista();
        }
    }
}
