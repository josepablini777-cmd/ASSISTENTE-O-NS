// =====================================================================
//  RECORTAR PANTALLA (26/12/2026; botón c00lgui:recorte; tecla TecRecorte, de serie Ctrl+Alt+S). La pantalla se queda quieta, marcas un trozo y eliges:
//  COPIAR, GUARDAR, TEXTO (lo lee LectorOcr y lo copia), CLAVAR (se queda flotando encima de todo) y, antes, FLECHA, MARCO y TAPAR (pixela nombres o caras).
//  Mientras marcas hay una lupa con el color de debajo: la C lo copia. Clic sin arrastrar = la ventana que haya debajo. Esc sale.
//  Es una foto: no toca el programa de debajo. Todo en el PC. Pruebas: Recorte.PruebaFoto y los métodos públicos (la vista va fuera de la pantalla).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Recorte
    {
        public static VistaRecorte Vista; public static Func<Bitmap> PruebaFoto; public static string Ultimo = ""; public static readonly List<Form> Clavadas = new List<Form>();
        public static string Carpeta { get { var d = App.Aj.RecCarpeta; return d != "" && Directory.Exists(d) ? d : Lab.Prueba ? Lab.Ruta("capturas") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Capturas c00lgui"); } }
        static Timer respiro;
        public static void Mostrar()
        {
            if (Vista != null) { Cerrar(); return; }
            // desde el botón del panel: un respiro para que no salga el botón apretado
            respiro?.Dispose(); respiro = new Timer { Interval = 150 }; respiro.Tick += (s, e) => { respiro.Dispose(); respiro = null; try { Ya(); } catch (Exception ex) { App.Log("recorte", ex); Cerrar(); } }; respiro.Start();
        }
        public static void Ya()
        {
            var r = SystemInformation.VirtualScreen; Bitmap f; List<Rectangle> v;
            if (PruebaFoto != null) { f = PruebaFoto(); r = new Rectangle(-9000, 0, f.Width, f.Height); v = new List<Rectangle>(); } else { v = Ventanas(r); f = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(f)) g.CopyFromScreen(r.Location, Point.Empty, r.Size); }
            Vista = new VistaRecorte(f, r, v); Vista.Show(); if (PruebaFoto == null) Vista.Activate();
        }
        public static void Cerrar() { var v = Vista; Vista = null; try { v?.Dispose(); } catch { } }
        public static void CerrarTodo() { respiro?.Dispose(); respiro = null; Cerrar(); foreach (var c in Clavadas.ToList()) try { c.Dispose(); } catch { } Clavadas.Clear(); }

        public static void Copiar(Bitmap b) { Ultimo = $"copiado {b.Width}x{b.Height}"; if (!Lab.Prueba) { var d = new DataObject(); d.SetImage(b); var m = new MemoryStream(); b.Save(m, ImageFormat.Png); d.SetData("PNG", false, m); Clipboard.SetDataObject(d, true, 5, 60); } Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Copiado", Texto = $"Un trozo de {b.Width} × {b.Height}. Pégalo con Ctrl+V.", Ms = 2500 }); }
        public static string Guardar(Bitmap b)
        {
            Directory.CreateDirectory(Carpeta); var r = Path.Combine(Carpeta, "Captura " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png"); for (int i = 2; File.Exists(r); i++) r = Path.Combine(Carpeta, "Captura " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + " (" + i + ").png"); b.Save(r, ImageFormat.Png); Ultimo = "guardado " + r;
            Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Captura guardada", Texto = Path.GetFileName(r), Foto = r, Botones = new (string, Action)[] { ("VER CARPETA", () => Listo.Enseñar(r)) } }); return r;
        }
        public static async Task<string> Texto(Bitmap b)
        {
            try
            {
                if (!LectorOcr.Hay("latino")) { Tarjeta.Poner(new Tarjeta.Datos { Titulo = "No puedo leerlo", Texto = "A este Windows le falta el lector de texto.", Mal = true }); return null; }
                var l = await LectorOcr.LeerLineas(b); var s = string.Join("\r\n", l); Ultimo = "texto " + s; if (s.Trim() == "") { Tarjeta.Poner(new Tarjeta.Datos { Titulo = "No veo texto ahí", Texto = "Marca un trozo un poco más grande.", Mal = true }); return ""; }
                Listo.Copiar(s); Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Texto copiado", Texto = s.Length > 120 ? s.Substring(0, 120) + "…" : s, Ms = 6000 }); return s;
            }
            catch (Exception ex) { App.Log("recorte texto", ex); Tarjeta.Poner(new Tarjeta.Datos { Titulo = "No ha salido", Texto = "No he podido leer el texto.", Mal = true }); return null; } finally { b.Dispose(); }
        }
        /// la foto se queda encima de todo: se arrastra, la rueda la agranda, doble clic la quita
        public static Form Clavar(Bitmap b, Point donde)
        {
            var f = new Clavada(b, donde); Clavadas.Add(f); f.Disposed += (s, e) => Clavadas.Remove(f); f.Show(); Ultimo = "clavado"; return f;
        }
        class Clavada : Form
        {
            readonly Bitmap b; float k = 1; Point? cog; protected override bool ShowWithoutActivation => true; protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }
            public Clavada(Bitmap b, Point d)
            {
                this.b = b; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Location = d; ClientSize = new Size(b.Width + 4, b.Height + 4); DoubleBuffered = true; Cursor = Cursors.SizeAll; KeyPreview = true;
                var m = new ContextMenuStrip(); m.Items.Add("Copiar", null, (s, e) => Copiar(b)); m.Items.Add("Guardar", null, (s, e) => Guardar(b)); m.Items.Add("Medio transparente", null, (s, e) => Opacity = Opacity < 1 ? 1 : 0.55); m.Items.Add("Quitar (doble clic)", null, (s, e) => Dispose()); ContextMenuStrip = m;
            }
            protected override void Dispose(bool d) { if (d) b.Dispose(); base.Dispose(d); }
            protected override void OnPaint(PaintEventArgs e) { e.Graphics.InterpolationMode = k == 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic; e.Graphics.DrawImage(b, 2, 2, ClientSize.Width - 4, ClientSize.Height - 4); using (var p = new Pen(Tema.TC(255), 2)) e.Graphics.DrawRectangle(p, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2); }
            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) cog = e.Location; } protected override void OnMouseUp(MouseEventArgs e) => cog = null; protected override void OnMouseMove(MouseEventArgs e) { if (cog != null) Location = new Point(Left + e.X - cog.Value.X, Top + e.Y - cog.Value.Y); }
            protected override void OnMouseWheel(MouseEventArgs e) { k = Math.Max(0.2f, Math.Min(4, k * (e.Delta > 0 ? 1.1f : 1 / 1.1f))); if (Math.Abs(k - 1) < 0.04f) k = 1; ClientSize = new Size((int)(b.Width * k) + 4, (int)(b.Height * k) + 4); Invalidate(); } protected override void OnDoubleClick(EventArgs e) => Dispose(); protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Dispose(); }
        }

        // ---------- las ventanas que hay (para el clic sin arrastrar) ----------
        static List<Rectangle> Ventanas(Rectangle todo)
        {
            var l = new List<Rectangle>(); EnumWindows((h, p) => { if (IsWindowVisible(h) && !IsIconic(h) && (DwmGetWindowAttribute(h, 14, out int oculta, 4) != 0 || oculta == 0) && DwmGetWindowAttribute(h, 9, out RECT r, 16) == 0) { var q = Rectangle.Intersect(todo, Rectangle.FromLTRB(r.L, r.T, r.R, r.B)); if (q.Width > 60 && q.Height > 40) l.Add(new Rectangle(q.X - todo.X, q.Y - todo.Y, q.Width, q.Height)); } return true; }, IntPtr.Zero); return l;
        }
        delegate bool Cada(IntPtr h, IntPtr p); [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [DllImport("user32.dll")] static extern bool EnumWindows(Cada c, IntPtr p); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t); [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int t);
    }

    public class VistaRecorte : Form
    {
        class Trazo { public string Q; public Point A, B; }
        readonly Bitmap foto; readonly List<Rectangle> ventanas; public Rectangle Zona; Point? desde; Point raton; bool listo, moviendo; string modo = ""; readonly List<Trazo> trazos = new List<Trazo>(); Trazo ahora; readonly List<(RectangleF r, string t, Action h)> botones = new List<(RectangleF, string, Action)>(); int sobre = -1; Rectangle debajo;
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }
        public VistaRecorte(Bitmap f, Rectangle r, List<Rectangle> v) { foto = f; ventanas = v; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Bounds = r; DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.Cross; raton = r.X < -8000 ? new Point(60, 60) : PointToClient(Cursor.Position); }
        protected override void Dispose(bool d) { if (d) foto.Dispose(); base.Dispose(d); }
        static Rectangle Entre(Point a, Point b) => Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        public void Marcar(Rectangle r) { Zona = Rectangle.Intersect(r, new Rectangle(Point.Empty, foto.Size)); listo = Zona.Width > 3 && Zona.Height > 3; trazos.Clear(); modo = ""; Colocar(); Invalidate(); }
        public void Anadir(string q, Point a, Point b) { trazos.Add(new Trazo { Q = q, A = a, B = b }); Invalidate(); }
        /// el trozo marcado, con lo pintado encima
        public Bitmap Sacar()
        {
            var b = new Bitmap(Zona.Width, Zona.Height, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) { g.DrawImage(foto, new Rectangle(0, 0, b.Width, b.Height), Zona, GraphicsUnit.Pixel); g.TranslateTransform(-Zona.X, -Zona.Y); g.SetClip(Zona); foreach (var t in trazos) Pintar(g, t); } return b;
        }
        void Pintar(Graphics g, Trazo t)
        {
            float gr = Math.Max(3, 3 * App.K);
            if (t.Q == "tapar")
            {   // píxeles gordos de verdad: cada cuadro es una media de los suyos, no se puede deshacer
                var r = Rectangle.Intersect(Entre(t.A, t.B), new Rectangle(Point.Empty, foto.Size)); if (r.Width < 4 || r.Height < 4) return; int c = Math.Max(10, Math.Min(r.Width, r.Height) / 5), w = Math.Max(1, r.Width / c), h = Math.Max(1, r.Height / c); var st = g.Save(); g.SetClip(r, CombineMode.Intersect);
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int x0 = r.X + x * r.Width / w, x1 = r.X + (x + 1) * r.Width / w, y0 = r.Y + y * r.Height / h, y1 = r.Y + (y + 1) * r.Height / h; long R = 0, G_ = 0, B = 0, n = 0; for (int yy = y0; yy < y1; yy += Math.Max(1, (y1 - y0) / 6)) for (int xx = x0; xx < x1; xx += Math.Max(1, (x1 - x0) / 6)) { var p = foto.GetPixel(xx, yy); R += p.R; G_ += p.G; B += p.B; n++; } using (var b = new SolidBrush(Color.FromArgb((int)(R / n), (int)(G_ / n), (int)(B / n)))) g.FillRectangle(b, x0, y0, x1 - x0, y1 - y0); }
                g.Restore(st); return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias; using (var so = new Pen(Color.FromArgb(150, 0, 0, 0), gr + 3)) using (var pe = new Pen(Color.FromArgb(255, 60, 50), gr)) foreach (var p in new[] { so, pe }) if (t.Q == "marco") { p.LineJoin = LineJoin.Round; var r = Entre(t.A, t.B); g.DrawRectangle(p, r); } else { double an = Math.Atan2(t.B.Y - t.A.Y, t.B.X - t.A.X), l = gr * 5; p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, t.A, t.B); foreach (var d in new[] { 0.5, -0.5 }) g.DrawLine(p, t.B, new PointF((float)(t.B.X - l * Math.Cos(an + d)), (float)(t.B.Y - l * Math.Sin(an + d)))); }
            g.SmoothingMode = SmoothingMode.Default;
        }
        void Colocar()
        {
            botones.Clear(); if (!listo) return; var l = new (string t, float w, Action h)[] { ("COPIAR", 74, () => Acaba(Recorte.Copiar)), ("GUARDAR", 82, () => Acaba(b => Recorte.Guardar(b))), ("TEXTO", 66, () => { var b = Sacar(); Recorte.Cerrar(); _ = Recorte.Texto(b); }), ("CLAVAR", 74, () => { var b = Sacar(); var p = new Point(Left + Zona.X, Top + Zona.Y); Recorte.Cerrar(); Recorte.Clavar(b, p); }), ("FLECHA", 74, () => Modo("flecha")), ("MARCO", 70, () => Modo("marco")), ("TAPAR", 68, () => Modo("tapar")), ("✕", 32, Recorte.Cerrar) };
            float k = App.K, w = l.Sum(x => x.w + 5) * k, h = 30 * k; var pan = PantallaDe(); float x0 = Math.Max(pan.Left + 6, Math.Min(Zona.Right - w, pan.Right - w - 6)), y0 = Zona.Bottom + 8 * k; if (y0 + h > pan.Bottom - 4) y0 = Zona.Top - h - 8 * k; if (y0 < pan.Top + 4) y0 = Zona.Bottom - h - 8 * k; foreach (var (t, an, ha) in l) { botones.Add((new RectangleF(x0, y0, an * k, h), t, ha)); x0 += (an + 5) * k; }
        }
        Rectangle PantallaDe() { if (Left < -8000) return new Rectangle(0, 0, Width, Height); var s = Screen.FromPoint(new Point(Left + Zona.X + Zona.Width / 2, Top + Zona.Bottom - 1)).Bounds; s.Offset(-Left, -Top); return s; }
        void Acaba(Action<Bitmap> h) { using (var b = Sacar()) { Recorte.Cerrar(); try { h(b); } catch (Exception ex) { App.Log("recorte", ex); Tarjeta.Poner(new Tarjeta.Datos { Titulo = "No ha salido", Texto = Red.Explicar(ex), Mal = true }); } } }
        public void Modo(string m) { modo = modo == m ? "" : m; Invalidate(); }
        public void Pulsar(string t) => botones.First(b => b.t == t).h();
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { if (trazos.Count > 0) { trazos.RemoveAt(trazos.Count - 1); Invalidate(); } else if (listo) { listo = false; Zona = Rectangle.Empty; botones.Clear(); Invalidate(); } else Recorte.Cerrar(); return; }
            int i = botones.FindIndex(b => b.r.Contains(e.Location)); if (i >= 0) { botones[i].h(); return; } if (listo && modo != "" && Zona.Contains(e.Location)) { ahora = new Trazo { Q = modo, A = e.Location, B = e.Location }; return; } if (listo && Zona.Contains(e.Location)) { moviendo = true; desde = e.Location; return; }
            desde = e.Location; listo = false; botones.Clear(); trazos.Clear(); modo = ""; Zona = Rectangle.Empty; Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            raton = e.Location; if (ahora != null) ahora.B = e.Location; else if (moviendo && desde != null) { int dx = e.X - desde.Value.X, dy = e.Y - desde.Value.Y; dx = Math.Max(-Zona.X, Math.Min(foto.Width - Zona.Right, dx)); dy = Math.Max(-Zona.Y, Math.Min(foto.Height - Zona.Bottom, dy)); Zona.Offset(dx, dy); foreach (var t in trazos) { t.A.Offset(dx, dy); t.B.Offset(dx, dy); } desde = e.Location; Colocar(); }
            else if (desde != null) Zona = Entre(desde.Value, e.Location); else if (!listo) debajo = ventanas.FirstOrDefault(v => v.Contains(e.Location)); sobre = botones.FindIndex(b => b.r.Contains(e.Location)); Cursor = sobre >= 0 ? Cursors.Hand : listo && modo == "" && Zona.Contains(e.Location) ? Cursors.SizeAll : Cursors.Cross; Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (ahora != null) { if (Math.Abs(ahora.A.X - ahora.B.X) + Math.Abs(ahora.A.Y - ahora.B.Y) > 6) trazos.Add(ahora); ahora = null; } else if (moviendo) moviendo = false; else if (desde != null) { if (Zona.Width < 5 && Zona.Height < 5 && !debajo.IsEmpty) Zona = debajo; Zona = Rectangle.Intersect(Zona, new Rectangle(Point.Empty, foto.Size)); listo = Zona.Width > 3 && Zona.Height > 3; Colocar(); } desde = null; Invalidate();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Recorte.Cerrar(); else if (e.Control && e.KeyCode == Keys.C && listo) Pulsar("COPIAR"); else if (e.Control && e.KeyCode == Keys.S && listo) Pulsar("GUARDAR"); else if (e.Control && e.KeyCode == Keys.Z && trazos.Count > 0) { trazos.RemoveAt(trazos.Count - 1); Invalidate(); } else if (e.KeyCode == Keys.Enter && listo) Pulsar("COPIAR"); else if (e.KeyCode == Keys.C && !e.Control && !listo) { var h = Hexa(); Recorte.Cerrar(); Listo.Copiar(h); Recorte.Ultimo = "color " + h; Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Color copiado: " + h, Texto = "Pégalo donde quieras.", Ms = 2500 }); }
        }
        public string Hexa() { var p = foto.GetPixel(Math.Max(0, Math.Min(foto.Width - 1, raton.X)), Math.Max(0, Math.Min(foto.Height - 1, raton.Y))); return $"#{p.R:X2}{p.G:X2}{p.B:X2}"; }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.DrawImage(foto, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel); g.CompositingMode = CompositingMode.SourceOver; var z = Zona.Width > 0 ? Zona : !listo && desde == null ? debajo : Rectangle.Empty;
                using (var re = new Region(new Rectangle(Point.Empty, foto.Size))) using (var os = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) { re.Exclude(z); g.FillRegion(os, re); }
                if (listo) { var st = g.Save(); g.SetClip(Zona); foreach (var t in trazos) Pintar(g, t); if (ahora != null) Pintar(g, ahora); g.Restore(st); }
                float k = App.K; var ac = Tema.TC(255); using (var pe = new Pen(ac, 2) { DashStyle = listo ? DashStyle.Solid : DashStyle.Dash }) if (!z.IsEmpty) g.DrawRectangle(pe, z);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; using (var f = G.FntP("Arial", 9 * k, FontStyle.Bold)) using (var ne = new SolidBrush(Color.FromArgb(225, 15, 15, 20))) using (var ba = new SolidBrush(ac)) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    if (Zona.Width > 0) { var t = Zona.Width + " × " + Zona.Height; var m = g.MeasureString(t, f); float y = Zona.Y - m.Height - 6; if (y < 0) y = Zona.Y + 4; g.FillRectangle(ne, Zona.X, y, m.Width + 6, m.Height + 2); g.DrawString(t, f, Brushes.White, Zona.X + 3, y + 1); }
                    for (int i = 0; i < botones.Count; i++) { var (r, t, _) = botones[i]; bool si = t.ToLower() == modo; g.FillRectangle(si || i == sobre ? ba : ne, r); using (var pe = new Pen(ac, 1)) g.DrawRectangle(pe, r.X, r.Y, r.Width, r.Height); using (var tx = new SolidBrush(si || i == sobre ? Tema.Txt : Color.White)) g.DrawString(t, f, tx, r, ce); }
                    if (!listo) Lupa(g, f, ne, ac, k);
                }
            }
            catch (Exception ex) { App.Log("recorte pintar", ex); }
        }
        void Lupa(Graphics g, Font f, Brush ne, Color ac, float k)
        {
            int n = 15, c = (int)(8 * k), l = n * c, h = l + (int)(40 * k); int x = raton.X + (int)(22 * k), y = raton.Y + (int)(22 * k); var pan = PantallaRaton(); if (x + l > pan.Right) x = raton.X - l - (int)(22 * k); if (y + h > pan.Bottom) y = raton.Y - h - (int)(22 * k); g.FillRectangle(ne, x - 3, y - 3, l + 6, h + 6);
            var st = g.Save(); g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(foto, new Rectangle(x, y, l, l), new Rectangle(raton.X - n / 2, raton.Y - n / 2, n, n), GraphicsUnit.Pixel); g.Restore(st); using (var pe = new Pen(ac, 2)) { g.DrawRectangle(pe, x - 3, y - 3, l + 6, h + 6); g.DrawRectangle(pe, x + n / 2 * c, y + n / 2 * c, c, c); }
            var hx = Hexa(); using (var b = new SolidBrush(ColorTranslator.FromHtml(hx))) g.FillRectangle(b, x + 2, y + l + 5, 14 * k, 14 * k); g.DrawString(hx, f, Brushes.White, x + 20 * k, y + l + 4); using (var fp = G.FntP("Arial", 7.5 * k)) g.DrawString("C copia el color", fp, Brushes.Silver, x, y + l + 22 * k);
        }
        Rectangle PantallaRaton() { if (Left < -8000) return new Rectangle(0, 0, Width, Height); var s = Screen.FromPoint(new Point(Left + raton.X, Top + raton.Y)).Bounds; s.Offset(-Left, -Top); return s; }
    }
}
