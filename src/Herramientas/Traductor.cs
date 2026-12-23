// =====================================================================
//  TRADUCIR LA PANTALLA (botón «Traductor», c00lgui:traductor; tecla TraTecla, de serie Ctrl+Alt+T; voz «traduce la pantalla»).
//  Una tecla: foto de la ventana que tengas delante -> LectorOcr lee el texto -> TraductorMotor lo pasa al español -> VistaTraducida lo pinta
//  encima, en el mismo sitio. Otra vez la tecla, Esc o un clic en la foto y se va. Todo en el PC.
//  Es una FOTO, no algo metido en el juego: no toca el juego ni su memoria. Aun así, en juegos online cada uno sabe: se avisa en la ventana.
//  La vista no quita el foco (un juego a pantalla completa se minimizaría). Si el juego está en pantalla completa «exclusiva», la foto sale negra: se dice.
//  Pruebas: EXE_TRA_PRUEBA=1 (sin tecla de verdad y la vista fuera de la pantalla), Traductor.PruebaFoto (una imagen en vez de la pantalla).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Traductor
    {
        static bool Prueba => Environment.GetEnvironmentVariable("EXE_TRA_PRUEBA") == "1"; public static Func<Bitmap> PruebaFoto;
        static IdiomaT Idioma => TraductorMotor.De(App.Aj.TraDe);
        public static bool Listo => TraductorMotor.Lista(Idioma.Id) && LectorOcr.Hay(Idioma.Ocr);

        // ---------- la tecla ----------
        class TeclaGlobal : NativeWindow
        {
            readonly Action hacer; readonly int id; public bool Puesta;
            public TeclaGlobal(int id, uint mod, Keys k, Action hacer) { this.id = id; this.hacer = hacer; CreateHandle(new CreateParams()); Puesta = RegisterHotKey(Handle, id, mod | 0x4000, (uint)k); }
            public void Quitar() { try { if (Puesta) UnregisterHotKey(Handle, id); DestroyHandle(); } catch { } Puesta = false; }
            protected override void WndProc(ref Message m) { if (m.Msg == 0x0312 && (int)m.WParam == id) { try { hacer(); } catch (Exception ex) { App.Log("tecla traductor", ex); } return; } base.WndProc(ref m); }
        }
        static TeclaGlobal tecla, esc; public static bool TeclaPuesta => tecla != null && tecla.Puesta;
        public static void AlArrancar() => PonerTecla(true);
        /// solo coge la tecla si el traductor está instalado
        public static void PonerTecla(bool si)
        {
            tecla?.Quitar(); tecla = null; if (!si || Prueba || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_PRUEBA")) || !TraductorMotor.Lista("en")) return;
            var (m, k) = Clips.LeerTecla(App.Aj.TraTecla); if (k != Keys.None) tecla = new TeclaGlobal(0xC003, m, k, () => _ = Ya());
        }

        // ---------- traducir ----------
        public static VistaTraducida Vista; static bool ocupado; public static string Ultimo = "";
        public static async Task Ya()
        {
            if (Vista != null) { Quitar(); return; } if (ocupado) return;
            if (!Listo) { if (!Clips.Jugando) Mostrar(); else Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Traductor", Texto = "Falta preparar el " + Idioma.Nombre.ToLower() + ". Abre «Traductor» en el panel.", Mal = true }); return; }
            ocupado = true; Bitmap foto = null; VistaTraducida v = null; int t0 = Environment.TickCount;
            try
            {
                var r = Delante(); foto = PruebaFoto?.Invoke() ?? Sacar(r); if (PruebaFoto != null) r = new Rectangle(-6000, 0, foto.Width, foto.Height);
                bool negra = Negra(foto); v = Vista = new VistaTraducida(foto, r); v.Decir(negra ? "No veo el juego (sale negro). Ponlo en «ventana sin bordes» y prueba otra vez." : "Leyendo…", negra); v.Show();
                if (!Prueba) esc = new TeclaGlobal(0xC004, 0, Keys.Escape, Quitar);
                if (negra) { Ultimo = "negra"; return; }
                var id = Idioma; using (var copia = new Bitmap(foto)) { var l = await LectorOcr.Leer(copia, id); if (Vista != v) return; if (l.Count == 0) { Ultimo = "nada"; v.Decir("No encuentro texto en " + id.Nombre.ToLower() + ".", true); return; } v.Decir("Traduciendo…", false);
                    var es = await TraductorMotor.Traducir(id.Id, l.Select(x => x.Texto).ToArray()); if (Vista != v) return; for (int i = 0; i < l.Count; i++) l[i].En = es[i].Trim(); v.Poner(l, id); Ultimo = $"{l.Count} textos en {unchecked(Environment.TickCount - t0)} ms"; }
            }
            catch (Exception ex) { App.Log("traductor", ex); Ultimo = "error"; if (v != null && Vista == v) v.Decir("No ha salido: " + ex.Message, true); }
            finally { ocupado = false; if (v == null) foto?.Dispose(); }
        }
        public static void Quitar() { esc?.Quitar(); esc = null; var v = Vista; Vista = null; try { v?.Dispose(); } catch { } }
        /// cuenta atrás para el que no quiera usar la tecla
        static async Task EnTres()
        {
            if (!Listo || contando) return; contando = true; try { for (int i = 3; i > 0; i--) { bYa.Text = "PONTE EN EL JUEGO… " + i; await Task.Delay(1000); if (Ventana == null) return; } Ventana.Hide(); await Task.Delay(250); await Ya(); } finally { contando = false; Refrescar(); }
        }
        static bool contando;

        // ---------- la foto ----------
        /// lo que hay delante: esa ventana, o la pantalla entera si es el escritorio
        static Rectangle Delante()
        {
            var h = GetForegroundWindow(); var pan = (h == IntPtr.Zero ? Screen.PrimaryScreen : Screen.FromHandle(h)).Bounds; var cl = new StringBuilder(80); GetClassName(h, cl, 80);
            if (h == IntPtr.Zero || cl.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" || IsIconic(h) || !GetClientRect(h, out var c)) return pan;
            var p = new Point(0, 0); ClientToScreen(h, ref p); var r = Rectangle.Intersect(pan, new Rectangle(p.X, p.Y, c.Right, c.Bottom)); return r.Width < 80 || r.Height < 60 ? pan : r;
        }
        static Bitmap Sacar(Rectangle r) { var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size); return b; }
        static bool Negra(Bitmap b) { for (int y = 0; y < 30; y++) for (int x = 0; x < 40; x++) { var c = b.GetPixel((int)((x + 0.5) * b.Width / 40), (int)((y + 0.5) * b.Height / 30)); if (c.R + c.G + c.B > 12) return false; } return true; }

        // ---------- el lector de Windows (japonés, coreano, chino, ruso) ----------
        static bool poniendoLector;
        static async Task PonerLector()
        {
            var i = Idioma; if (i.Pieza == null || poniendoLector) return; poniendoLector = true; aviso = "Windows te pide permiso. Luego lo baja él: tarda un minuto o dos."; mal = false; Refrescar();
            try
            {
                if (Prueba) { aviso = "prueba"; return; }
                var ps = "$ErrorActionPreference='Stop'; try { Add-WindowsCapability -Online -Name 'Language.OCR~~~" + i.Pieza + "~0.0.1.0' | Out-Null; exit 0 } catch { exit 5 }";
                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(ps))) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
                int cod = await Task.Run(() => { using (var p = Process.Start(psi)) { if (!p.WaitForExit(600000)) return 9; return p.ExitCode; } });
                bool hay = LectorOcr.Hay(i.Ocr); mal = !hay; aviso = hay ? "¡Listo! Ya sé leer " + i.Nombre.ToLower() + "." : cod == 0 ? "Windows dice que está. Si no va, cierra c00lgui y ábrelo otra vez." : "Windows no ha podido ponerlo (error " + cod + "). ¿Tienes internet?";
            }
            catch (System.ComponentModel.Win32Exception) { mal = true; aviso = "Has dicho que no al permiso: no he cambiado nada."; }
            catch (Exception ex) { App.Log("traductor lector", ex); mal = true; aviso = ex.Message; }
            finally { poniendoLector = false; Refrescar(); }
        }

        // ---------- la ventana ----------
        const int TW = 600, TH = 462; public static Form Ventana; static bool saliendo, cogiendo, mal; static string aviso = ""; static Button bYa, bTecla, bPrepara; static readonly List<(Button b, IdiomaT i)> idiomas = new List<(Button, IdiomaT)>();
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = cogiendo = false; aviso = ""; idiomas.Clear(); var f = VentanaHerr.Nueva("Traductor", TW, TH, Pintar, () => saliendo); int x = 16, y = 140;
                foreach (var i in TraductorMotor.Idiomas) { var ii = i; var b = HBoton.Nuevo(i.Nombre.ToUpper(), x, y, 108, 30, () => { if (TraductorMotor.Instalando != "") return; App.Aj.TraDe = ii.Id; App.Aj.Guardar(); aviso = ""; Refrescar(); }, 8.5); idiomas.Add((b, i)); f.Controls.Add(b); x += 115; if (x > TW - 110) { x = 16; y += 36; } }
                bPrepara = HBoton.Nuevo("", 16, 252, TW - 32, 40, () => _ = Preparar(), 10); f.Controls.Add(bPrepara);
                bYa = HBoton.Nuevo("", 16, 346, 330, 40, () => _ = EnTres(), 10); f.Controls.Add(bYa);
                bTecla = HBoton.Nuevo("", 356, 346, 228, 40, () => { cogiendo = !cogiendo; f.Tag = cogiendo ? "tecla" : null; PonerTecla(!cogiendo); Refrescar(); }, 9); f.Controls.Add(bTecla);
                f.KeyDown += (s, e) =>
                {
                    if (!cogiendo) return; e.Handled = e.SuppressKeyPress = true; if (e.KeyCode != Keys.Escape) { var t = Clips.EscribirTecla(e.KeyData); if (t == null) return; if (t == App.Aj.ClipTecla) { aviso = "Esa ya es la de los clips. Elige otra."; mal = true; Refrescar(); return; } App.Aj.TraTecla = t; App.Aj.Guardar(); }
                    cogiendo = false; f.Tag = null; aviso = ""; PonerTecla(true); Refrescar();
                };
                f.VisibleChanged += (s, e) => { if (!f.Visible && cogiendo) { cogiendo = false; f.Tag = null; PonerTecla(true); } };
                var rel = new Timer { Interval = 300 }; string era = ""; rel.Tick += (s, e) => { if (f.Visible && (TraductorMotor.Instalando != "" || era != "")) { era = TraductorMotor.Instalando; Refrescar(); } }; rel.Start();
                f.Disposed += (s, e) => { rel.Dispose(); if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        public static void CerrarTodo() { tecla?.Quitar(); tecla = null; Quitar(); TraductorMotor.Cancelar(); if (TraductorMotor.Vivo) TraductorMotor.Cerrar(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static async Task Preparar()
        {
            if (TraductorMotor.Instalando != "") { TraductorMotor.Cancelar(); return; } var i = Idioma; aviso = "";
            if (!TraductorMotor.Lista(i.Id)) { var t = TraductorMotor.Instalar(i.Id); Refrescar(); bool ok = await t; mal = !ok; aviso = ok ? "" : TraductorMotor.UltimoError == "cancelado" ? "Cancelado." : "No se ha podido bajar: " + TraductorMotor.UltimoError; PonerTecla(true); Refrescar(); }
            else if (!LectorOcr.Hay(i.Ocr)) await PonerLector();
        }
        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; var id = Idioma; bool ba = TraductorMotor.Instalando != "", mo = TraductorMotor.Lista(id.Id), oc = LectorOcr.Hay(id.Ocr);
            foreach (var (b, i) in idiomas) HBoton.Marcar(b, i == id);
            bPrepara.Text = ba ? $"{(TraductorMotor.Pct * 100):0} %  ·  {TraductorMotor.Detalle}  ·  PARAR" : !mo ? $"BAJAR EL {id.Nombre.ToUpper()} ({TraductorMotor.Mb(id.Id)} MB)" : !oc && id.Pieza != null ? $"PONER EL LECTOR DE {id.Nombre.ToUpper()} EN WINDOWS (PIDE PERMISO)" : !oc ? "A TU WINDOWS LE FALTA EL LECTOR DE TEXTO" : "✔ " + id.Nombre.ToUpper() + " PREPARADO";
            HBoton.Marcar(bPrepara, !ba && !(mo && oc), poniendoLector || mo && oc);
            if (!contando) bYa.Text = "TRADUCIR DENTRO DE 3 SEGUNDOS"; HBoton.Marcar(bYa, mo && oc, !(mo && oc)); bTecla.Text = cogiendo ? "PULSA LA TECLA NUEVA…" : "TECLA: " + App.Aj.TraTecla; HBoton.Marcar(bTecla, cogiendo); Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var cl = new SolidBrush(Color.FromArgb(230, 230, 230))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ro = new SolidBrush(Color.FromArgb(255, 130, 120))) using (var ac = new SolidBrush(Tema.TC(255)))
            {
                g.DrawString("Pulsa " + App.Aj.TraTecla + " en el juego y verás la pantalla en español.", fb, cl, 14, 58); g.DrawString("Con la misma tecla, Esc o un clic se quita. Funciona sin internet y no usa la gráfica.", fp, gr, 14, 80);
                g.DrawString("1. ¿En qué idioma está?", fb, ac, 14, 116); g.DrawString("2. Prepararlo (una sola vez)", fb, ac, 14, 228); g.DrawString("3. Usarlo", fb, ac, 14, 322);
                if (aviso != "") g.DrawString(aviso, fp, mal ? ro : ac, new RectangleF(14, 297, TW - 28, 18));
                else if (Listo && !TeclaPuesta && !cogiendo && !Prueba) g.DrawString("Otro programa ya usa " + App.Aj.TraTecla + ": elige otra tecla.", fp, ro, 14, 297);
                g.DrawString("Hace una foto y no toca el juego. Si juegas online con antitrampas, mira antes sus normas.\nLee peor las letras raras o con dibujo detrás, y al traducir se equivoca a veces.", fp, gr, new RectangleF(14, 400, TW - 28, 48));
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk); [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h); [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r); [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    }

    /// la foto con el español pintado encima, y una barrita arriba. No quita el foco
    public class VistaTraducida : Form
    {
        readonly Bitmap foto; Bitmap hecha; List<Trozo> trozos; string texto = ""; bool mal, original; Rectangle rVer, rCopiar, rCerrar; readonly Timer adios = new Timer { Interval = 4500 };
        protected override bool ShowWithoutActivation => true; protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80 | 0x08000000 | 0x8; return c; } }
        public List<Trozo> Trozos => trozos; public Bitmap Hecha => hecha;
        public VistaTraducida(Bitmap b, Rectangle r)
        {
            foto = b; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Bounds = r; Cursor = Cursors.Default; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            adios.Tick += (s, e) => { adios.Stop(); if (Traductor.Vista == this) Traductor.Quitar(); };
        }
        protected override void Dispose(bool d) { if (d) { adios.Dispose(); foto.Dispose(); hecha?.Dispose(); hecha = null; } base.Dispose(d); }
        public void Decir(string t, bool m) { texto = t; mal = m; if (m) adios.Start(); Invalidate(); Update(); }
        public void Poner(List<Trozo> l, IdiomaT i) { trozos = l; hecha = Pintada(foto, l); texto = "Del " + i.Nombre.ToLower() + " al español"; Invalidate(); }

        /// tapa cada texto con el color de su fondo y escribe el español con el color de sus letras
        static Bitmap Pintada(Bitmap foto, List<Trozo> l)
        {
            var b = new Bitmap(foto);
            using (var g = Graphics.FromImage(b)) using (var f0 = new FontFamily("Segoe UI"))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                var sitios = new List<(Trozo t, RectangleF r, float m, Color le)>();   // primero todos los fondos: si no, el de una línea tapa las letras de la de arriba
                foreach (var t in l)
                {
                    if (t.En == "" || t.En == t.Texto) continue; float m = Math.Max(2, t.Alto * 0.18f); var r = RectangleF.Inflate(t.Caja, m * 1.6f, m); r.Intersect(new RectangleF(0, 0, b.Width, b.Height)); if (r.Width < 4 || r.Height < 4) continue;
                    var (fo, le) = Colores(foto, r); using (var br = new SolidBrush(fo)) g.FillRectangle(br, r); sitios.Add((t, r, m, le));
                }
                foreach (var (t, r, m, le) in sitios)
                {
                    using (var sf = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoClip }) using (var bl = new SolidBrush(le))
                    {
                        var hu = RectangleF.Inflate(r, -m * 0.8f, 0); float tam = t.Alto * 0.95f; Font fu = null;
                        for (; ; tam *= 0.93f) { fu?.Dispose(); fu = new Font(f0, Math.Max(8, tam), FontStyle.Bold, GraphicsUnit.Pixel); var s = g.MeasureString(t.En, fu, new SizeF(hu.Width, 9999), sf); bool parte = t.En.Split(' ').Any(p => g.MeasureString(p, fu, 9999, sf).Width > hu.Width); if (s.Height <= hu.Height * 1.06f && !parte || tam <= 8) break; }
                        g.DrawString(t.En, fu, bl, hu, sf); fu.Dispose();
                    }
                }
            }
            return b;
        }
        /// fondo = lo que más se repite en el borde; letras = lo que más se le aleja por dentro
        static (Color, Color) Colores(Bitmap b, RectangleF r)
        {
            int x0 = (int)r.X, y0 = (int)r.Y, x1 = Math.Min(b.Width - 1, (int)r.Right - 1), y1 = Math.Min(b.Height - 1, (int)r.Bottom - 1); var bo = new List<Color>(); var de = new List<Color>();
            for (int i = 0; i <= 40; i++) { int x = x0 + (x1 - x0) * i / 40, y = y0 + (y1 - y0) * i / 40; bo.Add(b.GetPixel(x, y0)); bo.Add(b.GetPixel(x, y1)); bo.Add(b.GetPixel(x0, y)); bo.Add(b.GetPixel(x1, y)); }
            int M(Func<Color, int> f) => bo.Select(f).OrderBy(v => v).ElementAt(bo.Count / 2); var fo = Color.FromArgb(M(c => c.R), M(c => c.G), M(c => c.B)); int pasoX = Math.Max(1, (x1 - x0) / 90), pasoY = Math.Max(1, (y1 - y0) / 24);
            for (int y = y0; y <= y1; y += pasoY) for (int x = x0; x <= x1; x += pasoX) de.Add(b.GetPixel(x, y));
            int D(Color c) => Math.Abs(c.R - fo.R) + Math.Abs(c.G - fo.G) + Math.Abs(c.B - fo.B); var le = de.OrderByDescending(D).Take(Math.Max(1, de.Count / 14)).ToList(); var ce = Color.FromArgb((int)le.Average(c => c.R), (int)le.Average(c => c.G), (int)le.Average(c => c.B));
            double L(Color c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; if (Math.Abs(L(ce) - L(fo)) < 90) ce = L(fo) > 128 ? Color.Black : Color.White; return (fo, ce);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.DrawImageUnscaled(original || hecha == null ? foto : hecha, 0, 0); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; float k = App.K;
                using (var f = new Font("Segoe UI", 13 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    var bot = hecha == null ? new string[0] : new[] { original ? "VER EN ESPAÑOL" : "VER ORIGINAL", "COPIAR TEXTO", "✕" }; int h = (int)(34 * k), an = (int)(g.MeasureString(texto, f).Width + 28 * k), w = an + bot.Sum(x => (int)(g.MeasureString(x, f).Width + 26 * k)), x0 = Math.Max(0, (Width - w) / 2), y = (int)(10 * k);
                    using (var p = new GraphicsPath()) { int ra = h; p.AddArc(x0, y, ra, h, 90, 180); p.AddArc(x0 + w - ra, y, ra, h, 270, 180); p.CloseFigure(); using (var br = new SolidBrush(Color.FromArgb(235, 16, 16, 20))) g.FillPath(br, p); using (var pe = new Pen(mal ? Color.FromArgb(230, 90, 80) : Tema.TC(255), 2)) g.DrawPath(pe, p); }
                    g.DrawString(texto, f, Brushes.White, new RectangleF(x0, y, an, h), sf); int xx = x0 + an; var rs = new List<Rectangle>(); using (var ac = new SolidBrush(Tema.TC(255))) foreach (var t in bot) { int bw = (int)(g.MeasureString(t, f).Width + 26 * k); var r = new Rectangle(xx, y, bw, h); g.DrawString(t, f, ac, r, sf); rs.Add(r); xx += bw; }
                    if (rs.Count == 3) { rVer = rs[0]; rCopiar = rs[1]; rCerrar = rs[2]; }
                }
            }
            catch (Exception ex) { App.Log("vista traducida", ex); }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (rVer.Contains(e.Location)) { original = !original; Invalidate(); return; }
            if (rCopiar.Contains(e.Location)) { try { Clipboard.SetText(string.Join("\r\n", trozos.Select(t => original ? t.Texto : t.En))); texto = "¡Copiado!"; } catch { texto = "No he podido copiarlo"; } Invalidate(); return; }
            Traductor.Quitar();
        }
    }
}
