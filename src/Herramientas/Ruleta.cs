// =====================================================================
//  ¿A QUÉ JUEGO? (botón del panel, c00lgui:ruleta): una ruleta con los juegos que tienes instalados; el que salga se abre con ¡JUGAR!
//  La lista sale de Disco.BuscarJuegos (fichas de Steam, Epic, GOG, Xbox, Riot…). Solo lee: no toca los juegos ni se conecta a nada.
//  Cómo se abre cada uno: Juego.Jugar (lo da su tienda); si no hay, su acceso directo del menú Inicio; si tampoco, se enseña su carpeta.
//  Cuándo jugaste solo lo sabe Steam: por eso OLVIDADOS (más de 1 mes o nunca) son solo juegos de Steam.
//  Con el modo epilepsia la ruleta no gira: sale el juego directamente. Quitados por ti: ajuste RulNo (nombres separados por |).
//  Pruebas: EXE_DIS_RAIZ (disco de mentira de Disco); no abre nada, apunta UltimoAbierto.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Exe
{
    public static class Ruleta
    {
        const int RW = 640, RH = 520, CW = 132, CH = 198, HUECO = 14;   // carátulas de Steam: 2 de ancho por 3 de alto
        public static Form Ventana; static bool saliendo, olvidados; static Carrete carrete; static Button bGirar, bJugar, bNo, bTodos, bOlv, bVolver; static LinkLabel lQuitados;
        public static List<Disco.Juego> Juegos; public static Disco.Juego Elegido; public static bool Mirando; public static string UltimoAbierto = ""; static string aviso = "";
        static readonly Dictionary<Disco.Juego, Image> fotos = new Dictionary<Disco.Juego, Image>();
        // cosas que las tiendas guardan como si fueran juegos
        static readonly Regex NoEsJuego = new Regex(@"^(Steamworks|Minecraft Launcher$|Proton\b|Steam Linux|SteamVR|Wallpaper Engine|Launcher$|DirectXRedist|Riot Client|Blender$|OBS Studio|Soundpad|Virtual Desktop)|Dedicated Server|\bSDK\b|Soundtrack", RegexOptions.IgnoreCase);

        static HashSet<string> Quitados => new HashSet<string>(App.Aj.RulNo.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
        static string Clave(Disco.Juego j) => j.Nombre.Replace("|", " ").Trim();
        public static bool Olvidado(Disco.Juego j) => j.De == "Steam" && (j.Jugado == null || (DateTime.Now - j.Jugado.Value).TotalDays > 30);
        public static List<Disco.Juego> Bombo { get { var q = Quitados; return (Juegos ?? new List<Disco.Juego>()).Where(j => !q.Contains(Clave(j)) && (!olvidados || Olvidado(j))).ToList(); } }
        public static string Hace(Disco.Juego j)
        {
            if (j.Jugado == null) return j.De == "Steam" ? "Steam dice que nunca lo has abierto" : ""; int d = (int)(DateTime.Now.Date - j.Jugado.Value.Date).TotalDays;
            return d <= 0 ? "has jugado hoy" : d == 1 ? "jugaste ayer" : d < 31 ? $"jugaste hace {d} días" : d < 60 ? "hace 1 mes que no lo tocas" : d < 365 ? $"hace {d / 30} meses que no lo tocas" : d < 730 ? "hace más de 1 año que no lo tocas" : $"hace más de {d / 365} años que no lo tocas";
        }

        // ---------- mirar qué hay ----------
        static async Task Mirar()
        {
            if (Mirando) return; Mirando = true; aviso = ""; Refrescar(); float k = App.K;
            try
            {
                var (l, f) = await Task.Run(() =>
                {
                    var js = Disco.BuscarJuegos().Where(j => !j.Programa && !NoEsJuego.IsMatch(j.Nombre)).GroupBy(j => j.Nombre, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
                    if (!Disco.Prueba) { var at = Accesos(); foreach (var j in js) if (j.Jugar == "" && at.TryGetValue(Pelado(j.Nombre), out var a)) j.Jugar = a; }
                    var fs = new Dictionary<Disco.Juego, Image>(); foreach (var j in js) { var im = Caratula(j.Foto, (int)(CW * k), (int)(CH * k)); if (im != null) fs[j] = im; }
                    return (js, fs);
                });
                Soltar(); Juegos = l; foreach (var x in f) fotos[x.Key] = x.Value;
            }
            catch (Exception ex) { App.Log("ruleta", ex); aviso = "No he podido mirar tus juegos. Cierra la ventana y prueba otra vez."; }
            finally { Mirando = false; if (carrete != null && !carrete.IsDisposed) carrete.Parado(Bombo); Refrescar(); }
        }
        static Image Caratula(string r, int w, int h)
        {
            using (var i = Tarjeta.Leer(r)) { if (i == null) return null; var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; G.DibujarCubriendo(g, i, w, h); } return b; }
        }
        static string Pelado(string n) => Regex.Replace(n.ToLowerInvariant(), @"[^\p{L}\d]", "");
        /// los accesos directos del menú Inicio, por nombre
        static Dictionary<string, string> Accesos()
        {
            var d = new Dictionary<string, string>();
            foreach (var c in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
                try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(c), "*.*", SearchOption.AllDirectories)) if (Regex.IsMatch(f, @"\.(lnk|url)$", RegexOptions.IgnoreCase)) { var n = Pelado(Path.GetFileNameWithoutExtension(f)); if (!d.ContainsKey(n)) d[n] = f; } } catch { }
            return d;
        }
        static void Soltar() { foreach (var i in fotos.Values) i.Dispose(); fotos.Clear(); }

        // ---------- girar ----------
        public static bool Girando => carrete != null && carrete.Girando;
        public static void Girar()
        {
            if (Mirando || Girando) return; var b = Bombo; if (b.Count == 0) { Refrescar(); return; }
            var sale = b.Count == 1 ? b[0] : App.Azar(b.Where(j => j != Elegido).ToList()); Elegido = null; aviso = "";   // nunca el mismo dos veces seguidas
            carrete.Girar(b, sale, () => { Elegido = sale; Refrescar(); }); Refrescar();
        }
        public static void Jugar()
        {
            var j = Elegido; if (j == null || Girando) return; bool sabe = j.Jugar != ""; UltimoAbierto = sabe ? j.Jugar : j.Rutas[0];
            if (!Disco.Prueba) try { Process.Start(sabe ? new ProcessStartInfo(j.Jugar) { UseShellExecute = true, WorkingDirectory = File.Exists(j.Jugar) ? Path.GetDirectoryName(j.Jugar) : "" } : new ProcessStartInfo("explorer.exe", "\"" + j.Rutas[0] + "\"")); } catch (Exception ex) { App.Log("ruleta abrir", ex); aviso = "No se ha podido abrir. Ábrelo desde " + j.De + "."; Refrescar(); return; }
            aviso = sabe ? "¡A jugar! Lo estoy abriendo…" : "No sé abrirlo yo solo: te enseño su carpeta."; Refrescar();
        }
        static void NoQuiero() { var j = Elegido; if (j == null || Girando) return; App.Aj.RulNo = string.Join("|", Quitados.Concat(new[] { Clave(j) })); App.Aj.Guardar(); Elegido = null; carrete.Parado(Bombo); aviso = "Vale, " + j.Nombre + " ya no sale."; Refrescar(); }
        static void Devolver() { App.Aj.RulNo = ""; App.Aj.Guardar(); aviso = "Han vuelto todos."; if (!Girando) carrete.Parado(Bombo); Refrescar(); }
        static void Filtro(bool o) { if (Girando || olvidados == o) return; olvidados = o; Elegido = null; aviso = ""; carrete.Parado(Bombo); Refrescar(); }

        // ---------- la ventana ----------
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("¿A qué juego?", RW, RH, Pintar, () => saliendo);
                bTodos = HBoton.Nuevo("TODOS", 16, 58, 100, 30, () => Filtro(false), 8.5); bOlv = HBoton.Nuevo("OLVIDADOS", 124, 58, 120, 30, () => Filtro(true), 8.5); f.Controls.Add(bTodos); f.Controls.Add(bOlv);
                var tip = new ToolTip(); tip.SetToolTip(bOlv, "Juegos de Steam que llevas más de un mes sin tocar, o que nunca has abierto."); var mir = HBoton.Nuevo("↻", RW - 48, 58, 32, 30, () => _ = Mirar(), 11); tip.SetToolTip(mir, "Volver a mirar qué juegos tienes"); f.Controls.Add(mir);
                carrete = new Carrete { Location = new Point(12, 100), Size = new Size(RW - 24, CH + 32), BackColor = Tema.F }; f.Controls.Add(carrete);
                bGirar = HBoton.Nuevo("", 16, RH - 92, 190, 42, Girar, 12); bJugar = HBoton.Nuevo("", 216, RH - 92, 190, 42, Jugar, 12); bNo = HBoton.Nuevo("ESTE NO ME LO PONGAS", 416, RH - 92, 208, 42, NoQuiero, 9); f.Controls.Add(bGirar); f.Controls.Add(bJugar); f.Controls.Add(bNo);
                bVolver = HBoton.Nuevo("", 416, RH - 42, 208, 26, Devolver, 8); f.Controls.Add(bVolver);
                f.Disposed += (s, e) => { tip.Dispose(); if (Ventana == f) Ventana = null; };
                Ventana = f; VentanaHerr.Colocar(f); if (Juegos != null) { Elegido = null; Mirando = false; }
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); if (Juegos == null || fotos.Count == 0 || !carrete.Tiene) _ = Mirar();
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; Soltar(); }
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; int n = Bombo.Count, q = Quitados.Count; bool hay = Elegido != null && !Girando;
            HBoton.Marcar(bTodos, !olvidados); HBoton.Marcar(bOlv, olvidados);
            bGirar.Text = Girando ? "GIRANDO…" : hay ? "OTRA VEZ" : "¡GIRAR!"; HBoton.Marcar(bGirar, !hay && !Girando && n > 0, n == 0 || Girando || Mirando);
            bJugar.Text = hay && Elegido.Jugar == "" ? "VER SU CARPETA" : "¡JUGAR!"; HBoton.Marcar(bJugar, hay, !hay); HBoton.Marcar(bNo, false, !hay);
            bVolver.Visible = q > 0; bVolver.Text = q == 1 ? "DEVOLVER EL QUITADO" : $"DEVOLVER LOS {q} QUITADOS"; Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var fg = G.FntP("Arial", 15, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var cl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ac = new SolidBrush(Tema.TC(255)))
            using (var ce = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                int n = Bombo.Count; g.DrawString(Mirando ? "Mirando qué juegos tienes…" : Juegos == null ? "" : n == 1 ? "1 juego en la ruleta" : n + " juegos en la ruleta", fp, gr, 256, 66);
                string t = "", s = aviso; var j = Elegido;
                if (j != null && !Girando) { t = j.Nombre; if (s == "") s = j.De + (Hace(j) != "" ? "  ·  " + Hace(j) : ""); }
                else if (!Mirando && !Girando && Juegos != null && n == 0 && s == "") s = Juegos.Count == 0 ? "No he encontrado juegos instalados en este PC." : olvidados ? "No tienes ninguno olvidado. ¡Bien!" : "Los has quitado todos.";
                g.DrawString(t, fg, cl, new RectangleF(16, RH - 178, RW - 32, 28), ce); g.DrawString(s, fp, aviso != "" ? ac : gr, new RectangleF(16, RH - 148, RW - 32, 20), ce);
                g.DrawString("Solo Steam apunta cuándo jugaste.", fp, gr, 16, RH - 34);
            }
        }

        /// la tira de carátulas que pasa por el centro
        public class Carrete : Control
        {
            List<Disco.Juego> tira = new List<Disco.Juego>(); double pos; int desde; const int MS = 3600; Action fin; readonly Timer t = new Timer { Interval = 15 }; int meta;
            public bool Girando { get; private set; } public bool Tiene => tira.Count > 0; public Disco.Juego EnMedio => tira.Count == 0 ? null : tira[(int)Math.Round(pos) % tira.Count];
            public Carrete() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); t.Tick += (s, e) => Paso(); }
            protected override void Dispose(bool d) { if (d) t.Dispose(); Girando = false; base.Dispose(d); }
            static List<Disco.Juego> Baraja(List<Disco.Juego> l) => l.OrderBy(x => App.Rnd.Next()).ToList();
            public void Parado(List<Disco.Juego> l) { t.Stop(); Girando = false; tira = Baraja(l); pos = Math.Min(2, Math.Max(0, tira.Count / 2)); Invalidate(); }
            public void Girar(List<Disco.Juego> l, Disco.Juego sale, Action alAcabar)
            {
                var n = new List<Disco.Juego>(); var antes = EnMedio; if (antes != null) n.Add(antes); while (n.Count < 34) n.AddRange(Baraja(l)); n = n.Take(34).ToList(); while (n.Count < 34) n.Add(sale);
                meta = 30; n[meta] = sale; for (int v = 1; v <= 2; v++) foreach (var i in new[] { meta - v, meta + v }) if (n[i] == sale && l.Count > 1) n[i] = l.First(x => x != sale); tira = n; fin = alAcabar;
                if (App.Aj.Epilepsia) { pos = meta; Invalidate(); fin(); return; }
                pos = 0; desde = Environment.TickCount; Girando = true; t.Start();
            }
            void Paso()
            {
                double x = Math.Min(1, unchecked(Environment.TickCount - desde) / (double)MS); pos = meta * (1 - Math.Pow(1 - x, 3.4)); if (x >= 1) { pos = meta; t.Stop(); Girando = false; Invalidate(); fin?.Invoke(); return; } Invalidate();
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                try
                {
                    var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; float w = Width / App.K, h = Height / App.K, paso = CW + HUECO;
                    using (var fo = new SolidBrush(Tema.Subir(Tema.F, 12))) g.FillRectangle(fo, 0, 0, w, h);
                    int c0 = (int)Math.Floor(pos) - 3;
                    for (int i = Math.Max(0, c0); i <= c0 + 7 && i < tira.Count; i++)
                    {
                        var j = tira[i]; float x = (float)(w / 2 - CW / 2.0 + (i - pos) * paso), y = 16;
                        if (fotos.TryGetValue(j, out var im)) g.DrawImage(im, x, y, CW, CH);
                        else
                        {   // sin carátula: una con su nombre
                            var r = new RectangleF(x, y, CW, CH); using (var b = new LinearGradientBrush(r, Tema.TC(95), Tema.TC(30), 60f)) g.FillRectangle(b, r);
                            using (var f = G.FntP("Arial", 12, FontStyle.Bold)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) g.DrawString(j.Nombre, f, Brushes.White, new RectangleF(x + 6, y + 10, CW - 12, CH - 20), sf);
                        }
                        double lejos = Math.Abs(i - pos); if (lejos > 0.5) using (var so = new SolidBrush(Color.FromArgb((int)Math.Min(150, 90 + 20 * lejos), 0, 0, 0))) g.FillRectangle(so, x, y, CW, CH);
                    }
                    if (tira.Count > 0) using (var p = new Pen(Tema.TC(255), 3)) g.DrawRectangle(p, w / 2 - CW / 2f - 4, 12, CW + 8, CH + 8);
                    using (var b = new SolidBrush(Tema.TC(255))) g.FillPolygon(b, new[] { new PointF(w / 2 - 9, 0), new PointF(w / 2 + 9, 0), new PointF(w / 2, 11) });
                }
                catch (Exception ex) { App.Log("carrete", ex); }
            }
        }
    }
}
