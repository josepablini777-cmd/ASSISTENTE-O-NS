// LA DISPOSICIÓN DEL PANEL (24/12/2026, la eligió el usuario con maquetas): igual en todas las skins, con los colores de cada una.
//   Pestañas por tema arriba de los botones (antes, páginas con < y >) · 12 botones · abajo, un buscador (se escribe en cualquier momento) y CPU / RAM.
//   Teclas: escribir = buscar; Intro abre; Esc borra; Tab cambia de pestaña; flechas = moverse; 1-9 y 0 = abrir ese botón (sin nada escrito).
//   La rueda del ratón también cambia de pestaña. Si un tema tiene más de 12, se pulsa otra vez su pestaña.
// Dónde va cada cosa: Estilo.Disp (c00lgui tiene la suya, más grande). PintarEscena recibe el alto SIN la barra de abajo.
// Un botón nuevo del panel: su tema en Temas.De y su explicación en Temas.Que.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Exe
{
    public class Disposicion
    {
        /// Ajustes > Panel > «Aspecto del panel: OG»: como era antes (páginas con < y > debajo de los botones, sin buscador ni CPU/RAM)
        public static bool Og => App.Aj != null && App.Aj.PanelAspecto == "og";
        public int Flecha = 60;   // ancho de < y >
        public Rectangle Pestanas; public Point Grid; public Size Boton = new Size(120, 36); public int PasoX = 128, PasoY = 44, Barra = 34;
        public Size TamGrid => new Size(2 * PasoX + Boton.Width, 3 * PasoY + Boton.Height);
    }
    public partial class Estilo
    {
        /// dónde van las pestañas, los botones y la barra de abajo (tamaño base)
        public Disposicion Disp => Disposicion.Og ? new Disposicion { Pestanas = new Rectangle(16, 242 + K.Top, 376, 28), Grid = new Point(16, 66 + K.Top), Flecha = 120, Barra = 0 } : DispNueva;
        protected virtual Disposicion DispNueva => new Disposicion { Pestanas = new Rectangle(16, 64 + K.Top, 376, 26), Grid = new Point(16, 98 + K.Top) };
        /// lo que sale delante de lo que se escribe en el buscador
        public virtual string Consola => ">";
        /// true = la intro ocupa también el sitio de la barra de abajo
        public virtual bool IntroEntera => false;
    }

    public static class Temas
    {
        public static readonly string[] Todos = { "MÁS USADOS", "VÍDEO", "JUEGOS", "MI PC", "WEB" };
        static readonly Dictionary<string, string> de = new Dictionary<string, string>
        {
            ["editor"] = "VÍDEO", ["clips"] = "VÍDEO JUEGOS", ["musica"] = "VÍDEO", ["letra"] = "VÍDEO", ["descargador"] = "VÍDEO", ["taller"] = "VÍDEO", ["atexto"] = "VÍDEO", ["fotolimpia"] = "VÍDEO", ["fondos"] = "VÍDEO",
            ["ruleta"] = "JUEGOS", ["juegos"] = "JUEGOS", ["precios"] = "JUEGOS", ["caido"] = "JUEGOS", ["traductor"] = "JUEGOS",
            ["youtube"] = "WEB", ["navegadores"] = "WEB", ["torrent"] = "WEB"
        };
        static readonly Dictionary<string, string> que = new Dictionary<string, string>
        {
            ["youtube"] = "YouTube sin anuncios", ["navegadores"] = "abre tu navegador con tu cuenta", ["descargador"] = "baja vídeos de casi cualquier web", ["torrent"] = "baja torrents", ["musica"] = "tus canciones y YouTube Music",
            ["letra"] = "la letra de la canción, al ritmo", ["taller"] = "convierte, comprime y quita fondos", ["atexto"] = "te escribe una grabación", ["fotolimpia"] = "copia que no dice dónde se hizo", ["editor"] = "corta y monta tus vídeos",
            ["clips"] = "guarda lo que acaba de pasar jugando", ["juegos"] = "lo que regalan hoy", ["precios"] = "vigila precios de Steam", ["ruleta"] = "elige un juego por ti", ["traductor"] = "pone el juego en español",
            ["caido"] = "¿son ellos o eres tú?", ["fondos"] = "fondo animado en el escritorio", ["escaner"] = "busca virus", ["clave"] = "mira si sale en robos", ["drivers"] = "mira si falta algo por actualizar", ["arranque"] = "lo que se abre al encender",
            ["disco"] = "qué lo llena", ["hablar"] = "charla con los personajes", ["dns"] = "quita anuncios en todo el PC", ["limpio"] = "apaga los anuncios de Windows", ["voz"] = "maneja el panel hablando"
        };
        static string Clave(BotonDef b) => b.Abrir.StartsWith("c00lgui:") ? b.Abrir.Substring(8) : null;
        public static bool Es(BotonDef b, string tema)
        {
            var c = Clave(b); if (c != null) return (Nuevas.De(c)?.Tema is string tn ? tn.Contains(tema) : (de.TryGetValue(c, out var t) ? t : "MI PC").Contains(tema));
            var a = b.Abrir.ToLowerInvariant();
            if (a.StartsWith("steam:") || a.Contains("epicgames") || a.StartsWith("roblox") || a.Contains(@"\steamapps\")) return tema == "JUEGOS";
            // las páginas y las apps de Office (que tienen su versión web) van con WEB; los demás programas, archivos y carpetas, con MI PC
            bool web = a.StartsWith("http") || !string.IsNullOrEmpty(b.Web) || a == "msaccess.exe" || a == "mspub.exe"; return tema == (web ? "WEB" : "MI PC");
        }
        public static string Que(BotonDef b) { if (b.Que != null) return b.Que; var c = Clave(b); if (Nuevas.De(c) is HerrNueva h) return h.Que; return c != null && que.TryGetValue(c, out var t) ? t : "abre " + b.Nombre; }
        // LO BÁSICO (27/12/2026, para que al principio se vea poco): lo que enseña cada pestaña a quien acaba de llegar. Lo demás, con VER MÁS, buscando, o solo en cuanto se usa una vez.
        static readonly string[] basicos = { "youtube", "musica", "descargador", "editor", "clips", "juegos", "documentos", "letra", "fondos", "taller", "fps", "minecraft", "vozviva", "hojas", "presentaciones", "calculadora", "disco", "escaner", "navegadores", "velocidad" };
        static HashSet<string> serie;
        public static bool Basico(BotonDef b) => Clave(b) is string c && basicos.Contains(c);
        /// de serie, sin usar en 30 días y no es de lo básico. Los que pone la persona se ven siempre
        public static bool Guardado(BotonDef b) => !Basico(b) && (serie ??= new HashSet<string>(Botones.DeSerie.Select(x => x.Nombre + "|" + x.Abrir))).Contains(b.Nombre + "|" + b.Abrir) && Usos.Puntos(b.Nombre) == 0;
        /// MÁS USADOS de quien empieza: lo que ya ha usado y, hasta 9, lo básico
        public static List<BotonDef> Primeros(List<BotonDef> porUso, int max)
        {
            var l = porUso.Where(b => Usos.Puntos(b.Nombre) > 0).Take(max).ToList();
            l.AddRange(porUso.Where(b => Basico(b) && !l.Contains(b)).OrderBy(b => Array.IndexOf(basicos, Clave(b))).Take(Math.Max(0, 9 - l.Count))); return l;
        }
        /// sin tildes, sin mayúsculas y sin ¿?
        public static string Llano(string s) => new string(s.ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && c != '¿' && c != '?').ToArray());
        /// lo que encaja con lo escrito: primero los que empiezan así, luego los que lo llevan en el nombre y luego en la explicación
        public static List<BotonDef> Buscar(IEnumerable<BotonDef> l, string t)
        {
            t = Llano(t).Trim(); if (t == "") return new List<BotonDef>();
            int Nota(BotonDef b) { var n = Llano(b.Nombre); return n.StartsWith(t) ? 0 : n.Split(' ', '-').Any(p => p.StartsWith(t)) ? 1 : n.Contains(t) ? 2 : t.Length > 2 && Llano(Que(b)).Contains(t) ? 3 : 9; }
            return l.Select(b => (b, n: Nota(b))).Where(x => x.n < 9).OrderBy(x => x.n).Select(x => x.b).ToList();
        }
    }

    /// Las pestañas. Se pintan aquí con los colores de los botones de la skin; la elegida, al revés (así siempre se lee).
    public class PestanasPanel : Control
    {
        int sobre = -1; readonly List<RectangleF> rs = new List<RectangleF>(); public event Action<int> Pulsada;
        public PestanasPanel() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true); SetStyle(ControlStyles.Selectable, false); TabStop = false; BackColor = Color.Transparent; Cursor = Cursors.Hand; }
        int En(Point p) => rs.FindIndex(r => r.Contains(p.X / App.K, p.Y / App.K));
        public RectangleF Hueco(int i) => i < rs.Count ? rs[i] : RectangleF.Empty;
        protected override void OnMouseMove(MouseEventArgs e) { int i = En(e.Location); if (i != sobre) { sobre = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { sobre = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { int i = En(e.Location); if (e.Button == MouseButtons.Left && i >= 0) Pulsada?.Invoke(i); base.OnMouseDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var p = App.Panel; var k = p.Sk; var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float w = Width / App.K, h = Height / App.K; var ts = Temas.Todos.Select((t, i) => p.NombrePestana(i)).ToArray(); var pal = D.Arr(k["Paleta"]);
                var est = k.Fuente == "Impact" ? FontStyle.Regular : FontStyle.Bold; float pt = 9.5f, hueco = 3; float[] an;
                // la letra más grande con la que caben todas
                for (; ; pt -= .25f) { using (var f = G.FntP(k.Fuente, pt, est)) { an = ts.Select(t => g.MeasureString(t, f).Width).ToArray(); if (pt <= 6 || an.Sum() + ts.Length * 4 + (ts.Length - 1) * hueco <= w && f.GetHeight(g) / App.K <= h - 2) break; } }
                float sobra = (w - an.Sum() - (ts.Length - 1) * hueco) / ts.Length, x = 0; rs.Clear();
                using (var f = G.FntP(k.Fuente, pt, est)) using (var cen = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip })
                    for (int i = 0; i < ts.Length; i++)
                    {
                        var r = new RectangleF(x, 0, an[i] + sobra, h); rs.Add(r); x = r.Right + hueco; bool el = p.Pestana == i && p.Busca == "";
                        var fo = pal.Length > 0 ? D.Col(pal[i % pal.Length]) : k.BtnFondo; var tx = k.BtnTexto; if (el) { var c = fo; fo = tx; tx = c; } else if (sobre == i) fo = Mezcla(fo, tx, .18f);
                        g.SmoothingMode = SmoothingMode.None; using (var b = new SolidBrush(fo)) g.FillRectangle(b, r); using (var pe = new Pen(el ? fo : k.BtnBorde, 1)) g.DrawRectangle(pe, r.X, r.Y, r.Width - 1, r.Height - 1);
                        using (var b = new SolidBrush(tx)) g.DrawString(ts[i], f, b, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), cen);
                    }
            }
            catch (Exception ex) { App.Log("pestañas", ex); }
        }
        public static Color Mezcla(Color a, Color b, float t) => Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    /// La barra de abajo: el buscador y lo que gasta el PC.
    public class BarraPanel : Control
    {
        public string Pista = ""; bool luz = true;
        public BarraPanel() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); TabStop = false; Cursor = Cursors.IBeam; }
        public void Latir() { luz = App.Aj.Epilepsia || !luz; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var p = App.Panel; var k = p.Sk; var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float w = Width / App.K, h = Height / App.K;
                // fondo oscuro o claro según los botones de la skin; el texto, el suyo
                Color fo = k.BtnFondo, tx = k.BtnTexto; var pal = D.Arr(k["Paleta"]); if (pal.Length > 0) fo = Color.White;
                g.Clear(fo); using (var pe = new Pen(k.Borde, 2)) g.DrawLine(pe, 0, 1, w, 1);
                bool hack = k.Estilo == "hacker"; var flojo = PestanasPanel.Mezcla(tx, fo, .38f); var ac = hack ? k.Borde : tx;
                float cy = hack ? h - 32 : 2, ch = h - cy, xm = hack ? w : w - 252;
                using (var f = G.FntP("Consolas", hack ? 11 : 10, FontStyle.Bold)) using (var f2 = G.FntP("Consolas", hack ? 10 : 9)) using (var bt = new SolidBrush(tx)) using (var ba = new SolidBrush(ac)) using (var bf = new SolidBrush(hack ? Color.FromArgb(255, 102, 102) : flojo))
                using (var iz = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces, Trimming = StringTrimming.EllipsisCharacter })
                {
                    float x = 14; void Pon(string s, Font fu, Brush b) { float a = g.MeasureString(s, fu, 2000, iz).Width; g.DrawString(s, fu, b, new RectangleF(x, cy, Math.Max(1, Math.Min(a + 2, xm - x - 8)), ch), iz); x += a; }
                    Pon(p.Es.Consola + " ", f, ba); if (p.Busca != "") Pon(p.Busca, f, bt);
                    if (luz) g.FillRectangle(ba, x + 1, cy + ch / 2 - 7, 7, 14); x += 14; Pon(Pista, f2, bf);
                    // CPU y RAM
                    void Gasto(string n, int v, float gx, float gy, float gh)
                    {
                        if (hack) { int q = (int)Math.Round(v / 10.0); g.DrawString($"{n} [{new string('#', q)}{new string('-', 10 - q)}] {v}%", f2, bf, new RectangleF(gx, gy, 220, gh), iz); return; }
                        g.DrawString(n, f2, bf, new RectangleF(gx, gy, 30, gh), iz); var r = new RectangleF(gx + 26, gy + gh / 2 - 5, 50, 10);
                        using (var pe = new Pen(ac, 1)) g.DrawRectangle(pe, r.X, r.Y, r.Width, r.Height); g.FillRectangle(ba, r.X + 2, r.Y + 2, (r.Width - 3) * v / 100f, r.Height - 3); g.DrawString(v + "%", f2, bt, new RectangleF(r.Right + 5, gy, 36, gh), iz);
                    }
                    if (hack)
                    {
                        using (var pe = new Pen(k.Borde, 2)) g.DrawLine(pe, 0, cy, w, cy); Gasto("CPU", GastoPc.Cpu, 14, 2, cy - 3); Gasto("RAM", GastoPc.Ram, w / 2 - 70, 2, cy - 3);
                        var hh = DateTime.Now.ToString("HH:mm"); g.DrawString(hh, f2, bf, new RectangleF(w - 14 - g.MeasureString(hh, f2, 200, iz).Width, 2, 60, cy - 3), iz);
                    }
                    else { using (var pe = new Pen(PestanasPanel.Mezcla(fo, tx, .3f), 1)) g.DrawLine(pe, xm, 8, xm, h - 7); Gasto("CPU", GastoPc.Cpu, xm + 10, cy, ch); Gasto("RAM", GastoPc.Ram, xm + 130, cy, ch); }
                }
            }
            catch (Exception ex) { App.Log("barra panel", ex); }
        }
    }

    /// Cuánto trabajan el procesador y la memoria del PC (lo mismo que el Administrador de tareas).
    public static class GastoPc
    {
        public static int Cpu, Ram; static long idle0, todo0;
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long nucleo, out long usuario);
        [StructLayout(LayoutKind.Sequential)] struct Mem { public uint L, Carga; public ulong a, b, c, d, e, f, g; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
        public static void Medir()
        {
            if (GetSystemTimes(out var i, out var n, out var u)) { long todo = n + u; if (todo0 > 0 && todo > todo0) Cpu = Math.Max(0, Math.Min(100, (int)Math.Round(100.0 * (1 - (i - idle0) / (double)(todo - todo0))))); idle0 = i; todo0 = todo; }
            var m = new Mem { L = (uint)Marshal.SizeOf(typeof(Mem)) }; if (GlobalMemoryStatusEx(ref m)) Ram = (int)m.Carga;
        }
    }

    public partial class VentanaPanel
    {
        public PestanasPanel Tabs; public BarraPanel Barra; public int Pestana; public string Busca = "";
        bool verMas; public static bool SoloBasico => App.Aj.PanelBotones == "basico" && !Disposicion.Og;
        Button bAnt, bSig, teclado; Timer barraTimer; int barraTick;
        /// el alto de la escena de la skin: el panel sin la barra de abajo (tamaño base)
        public int AltoEscena => (int)(ClientSize.Height / App.K) - Es.Disp.Barra;
        public Button Elegido => teclado;

        void MontarDisposicion()
        {
            var d = Es.Disp; int w = Sk.Ancho, h = Sk.Alto; Busca = ""; teclado = null; Tabs = null; Barra = null; if (Disposicion.Og) { Pestana = 0; return; }
            Tabs = new PestanasPanel { Location = d.Pestanas.Location, Size = d.Pestanas.Size };
            Tabs.Pulsada += i => Seguro(() => IrPestana(i, true));
            Barra = new BarraPanel { Location = new Point(2, h), Size = new Size(w - 4, d.Barra - 2) }; Barra.MouseDown += (s, e) => { ActiveControl = null; Focus(); };
            Controls.Add(Tabs); Controls.Add(Barra);
            if (barraTimer != null) return;
            KeyPreview = true; Action otra = () => Seguro(() => { if (Busca != "" && !Escondido && !Ocupado) MostrarPagina(); }); Indice.Listo += otra; Cuentas.LlegaCambio += otra; GastoPc.Medir(); barraTimer = new Timer { Interval = 550 };
            barraTimer.Tick += (s, e) => Seguro(() => { if (Escondido || !Visible || WindowState == FormWindowState.Minimized || Barra == null || IntroActiva) return; if (barraTick++ % 3 == 0) GastoPc.Medir(); Barra.Latir(); }); barraTimer.Start();
        }

        /// los botones de la pestaña puesta (o lo que se está buscando)
        public List<BotonDef> BotonesDeAhora()
        {
            if (Disposicion.Og) return BotonesEnOrden();
            if (Busca != "")
            {   // lo claro (cuentas, avisos, órdenes), los botones, y si queda sitio skins, juegos, programas y archivos
                Indice.Mirar(); var a = Listo.ParaPanel(Busca, 0); var bs = Temas.Buscar(App.Botones, Busca); a.AddRange(bs.Take(PorPagina - a.Count)); if (Busca.Length > 1) a.AddRange(Listo.ParaPanelDetras(Busca, Math.Min(6, PorPagina - a.Count))); return a;
            }
            var l = BotonesEnOrden(); if (Pestana == 0) return App.Aj.OrdenBotones != "uso" ? l : SoloBasico ? Temas.Primeros(l, PorPagina) : l.Take(PorPagina).ToList();
            l = App.Botones.Where(b => Temas.Es(b, Temas.Todos[Pestana])).ToList();   // sin orden por uso: así cada cosa está siempre en su sitio
            if (!SoloBasico || verMas) return l;
            var ve = l.Where(b => !Temas.Guardado(b)).ToList(); int faltan = l.Count - ve.Count; if (faltan < 2) return l;
            ve.Add(new BotonDef("VER " + faltan + " MÁS", "") { Que = "enseña todo lo de esta pestaña", Hacer = () => BeginInvoke((Action)(() => Seguro(() => { verMas = true; Pagina = 0; MostrarPagina(); }))) }); return ve;
        }
        public string NombrePestana(int i)
        {
            var n = i == 0 && App.Aj.OrdenBotones != "uso" ? "MIS BOTONES" : Temas.Todos[i];
            return i == Pestana && Busca == "" && TotalPaginas > 1 ? $"{n} {Pagina + 1}/{TotalPaginas}" : n;
        }
        /// otra = se ha pulsado: si ya estaba puesta, pasa a sus siguientes botones
        public void IrPestana(int i, bool otra = false)
        {
            if (Disposicion.Og || Ocupado || ModoSkins) return; int n = Temas.Todos.Length; i = (i % n + n) % n;
            if (i == Pestana && Busca == "") { if (otra && TotalPaginas > 1) Pagina = (Pagina + 1) % TotalPaginas; } else { Pestana = i; Pagina = 0; verMas = false; }
            Busca = ""; MostrarPagina();
        }
        void Escribe(string t) { if (ModoSkins) ModoSkins = false; Busca = t.Length > 30 ? t.Substring(0, 30) : t; Pagina = 0; MostrarPagina(); }
        List<Button> Rejilla => Grid.Controls.OfType<Button>().ToList();
        void Elegir(Button b) { var a = teclado; teclado = b; a?.Invalidate(); b?.Invalidate(); PonerPista(b); }

        /// lo que dice la barra: qué hace el botón de debajo del ratón, o lo que se va a abrir
        void PonerPista(Button b)
        {
            if (Barra == null) return; var d = b?.Tag as BotonDef; string t;
            if (Busca != "") { d = d ?? Rejilla.Select(x => x.Tag as BotonDef).FirstOrDefault(x => x != null); t = d == null ? "no hay nada con eso" : d.Hacer != null ? (Temas.Que(d).Contains("Intro") ? "" : "Intro: ") + Temas.Que(d) : "Intro abre " + d.Nombre + ": " + Temas.Que(d); }
            else t = d != null ? Temas.Que(d) : ModoSkins ? "elige una skin" : "escribe: botón, juego, =cuenta";
            if (Barra.Pista != t) { Barra.Pista = t; Barra.Invalidate(); }
        }

        bool TeclasLibres => !Disposicion.Og && !Ocupado && !IntroActiva && !AvisoAbierto && !GuiaAbierta && Grid != null && !(ActiveControl is TextBoxBase);
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e); if (e.Handled || !TeclasLibres || char.IsControl(e.KeyChar) || e.KeyChar == ' ') return;
            e.Handled = true; Seguro(() =>
            {
                if (Busca == "" && !ModoSkins && char.IsDigit(e.KeyChar)) { int i = e.KeyChar == '0' ? 9 : e.KeyChar - '1'; var r = Rejilla; if (i < r.Count && r[i].Tag is BotonDef) r[i].PerformClick(); return; }
                Escribe(Busca + e.KeyChar);
            });
        }
        /// teclas que Windows usaría para otra cosa (Intro pulsa el botón con el foco, Tab lo mueve...). true = ya está
        public bool TeclaPanel(Keys k)
        {
            if (!TeclasLibres) return false; var r = Rejilla; int i = r.IndexOf(teclado);
            switch (k)
            {
                case Keys.Enter: { var b = teclado != null && r.Contains(teclado) ? teclado : Busca != "" ? r.FirstOrDefault() : null; if (b != null) Seguro(() => { b.PerformClick(); if (Busca != "" && !ModoSkins) Escribe(""); }); return true; }
                case Keys.Escape: if (Busca != "") Escribe(""); else if (ModoSkins) { ModoSkins = false; MostrarPagina(); } else Elegir(null); return true;
                case Keys.Back: if (Busca != "") Escribe(Busca.Substring(0, Busca.Length - 1)); return true;
                case Keys.Space: if (Busca != "") Escribe(Busca + " "); return true;
                case Keys.Tab: case Keys.Shift | Keys.Tab: { int s = k == Keys.Tab ? 1 : -1; if (ModoSkins) (s > 0 ? bSig : bAnt).PerformClick(); else IrPestana(Pestana + s); return true; }
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                    if (r.Count == 0) return true; int m = k == Keys.Left ? -1 : k == Keys.Right ? 1 : k == Keys.Up ? -3 : 3, q = i < 0 ? 0 : i + m; if (q >= 0 && q < r.Count) Elegir(r[q]); return true;
            }
            return false;
        }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Rueda(PointToClient(Cursor.Position), e.Delta); }
        public void Rueda(Point p, int delta)
        {
            if (Tabs == null || Ocupado || IntroActiva || Grid == null || !Grid.Visible) return;
            if (!Rectangle.Union(Grid.Bounds, Tabs.Bounds).Contains(p)) return; int s = delta > 0 ? -1 : 1;
            Seguro(() => { if (ModoSkins) (s > 0 ? bSig : bAnt).PerformClick(); else IrPestana(Pestana + s); });
        }
        /// el numerito de la tecla que lo abre
        void PintarNumero(Graphics g, Button b)
        {
            if (Disposicion.Og || Busca != "" || ModoSkins || b.Parent != Grid || !(b.Tag is BotonDef)) return; int i = Grid.Controls.IndexOf(b); if (i > 9 || i < 0) return;
            var st = g.Save(); g.ResetTransform(); g.ScaleTransform(App.K, App.K); using (var f = G.FntP("Consolas", 6.5, FontStyle.Bold)) using (var br = new SolidBrush(Color.FromArgb(170, b.ForeColor))) g.DrawString(i == 9 ? "0" : (i + 1).ToString(), f, br, 1.5f, 1); g.Restore(st);
        }
    }
}
