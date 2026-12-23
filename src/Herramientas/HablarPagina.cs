// =====================================================================
//  Lo común de las páginas de «Hablar»: la ventana sin marco (PaginaHablar) y la columna que se desplaza (Rollo).
//  Hay tres páginas: HowTo (SeaDrive), Terminal (c00lgui) y Elegir (con quién hablar / instalar la IA). Hablar.cs manda; ellas pintan y recogen clics.
//  Todas miden lo mismo para que al cambiar de una a otra no salte nada. Escondidas, se paran.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public abstract class PaginaHablar : Form
    {
        public const int W = 960; public readonly int H; protected static float K => App.K;
        protected class Zona { public RectangleF R; public string Txt, Clase; public Action Hacer; public Func<bool> Si; }
        protected readonly List<Zona> zonas = new List<Zona>(); protected Zona encima; readonly Dictionary<string, Image> img = new Dictionary<string, Image>();
        /// donde se escribe (null si en esta página no se escribe)
        public TextBox Texto { get; protected set; }

        protected PaginaHablar(int alto, Color fondo, int ms, float agarre)
        {
            H = alto; Text = "Hablar"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = fondo; Owner = App.Panel; TopMost = App.Aj.Encima; KeyPreview = true; ClientSize = new Size(W, H);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Point? arr = null; MouseDown += (s, e) => { var z = En(e.Location); if (e.Button != MouseButtons.Left) return; if (z != null) { AlTexto(); Hablar.Seguro(z.Hacer); Invalidate(); } else if (e.Y < agarre * K) arr = e.Location; };
            MouseMove += (s, e) => { if (arr != null && e.Button == MouseButtons.Left) { Location = new Point(Left + e.X - arr.Value.X, Top + e.Y - arr.Value.Y); return; } var z = En(e.Location); if (z != encima) { encima = z; Cursor = z != null ? Cursors.Hand : Cursors.Default; Invalidate(); } }; MouseUp += (s, e) => arr = null; MouseLeave += (s, e) => { if (encima != null) { encima = null; Invalidate(); } }; MouseWheel += (s, e) => Rueda(-e.Delta / 2f);
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
            reloj = new Timer { Interval = ms }; reloj.Tick += (s, e) => { if (!Visible) return; if (fiesta != 0 && !EnFiesta) { fiesta = 0; reloj.Interval = ms; Invalidate(true); } Hablar.Seguro(Anima); if (EnFiesta) Invalidate(true); }; VisibleChanged += (s, e) => reloj.Enabled = Visible;
            Disposed += (s, e) => { reloj.Dispose(); foreach (var i in img.Values) i?.Dispose(); };
        }
        // «haz algo guay»: unos segundos de espectáculo en la propia página. Sin destellos: vale con el modo epilepsia
        readonly Timer reloj; int fiesta; protected const int FiestaMs = 6500; protected bool EnFiesta => fiesta != 0 && fiesta - Environment.TickCount > 0; protected int FiestaT => FiestaMs - (fiesta - Environment.TickCount); protected int semilla;
        public Obedecer.Hecho Fiesta() { semilla = App.Rnd.Next(1000); fiesta = (Environment.TickCount + FiestaMs) | 1; reloj.Interval = 40; Invalidate(true); return AlFiesta(); }
        protected virtual Obedecer.Hecho AlFiesta() => null;
        protected void AlTexto() { if (Texto != null) ActiveControl = Texto; }
        protected void Z(float x, float y, float w, float h, string t, string c, Action a, Func<bool> si = null) => zonas.Add(new Zona { R = new RectangleF(x, y, w, h), Txt = t, Clase = c, Hacer = a, Si = si });
        protected static bool Va(Zona z) => z.Si == null || z.Si();
        Zona En(Point p) => zonas.FirstOrDefault(z => Va(z) && z.R.Contains(p.X / K, p.Y / K));
        /// para las pruebas: pulsa lo que tenga ese texto o esa clase
        public virtual bool Pulsar(string t) { var z = zonas.FirstOrDefault(x => (x.Txt == t || x.Clase == t) && Va(x)); if (z == null) return false; z.Hacer(); return true; }
        public virtual void AlFinal() { } public virtual void Medir() => Invalidate(); public virtual bool EnElFinal => true; public virtual void Refrescar() => Invalidate(); public virtual void Alegre(int ms) { } protected virtual void Rueda(float d) { }
        /// algo escrito que es para la ventana y no para la IA (true = ya está hecho)
        public virtual bool Orden(string t) { if (Voz.Limpia(t) != "demo instalar") return false; PaginaElegir.VerDemo(); return true; }
        protected abstract void Anima(); protected abstract void Pinta(Graphics g, Rectangle clip);
        protected override void OnPaint(PaintEventArgs e) { try { Pinta(e.Graphics, e.ClipRectangle); } catch (Exception ex) { App.Log("hablar pintar", ex); } }

        internal Image Dibujo(string rel) { if (img.TryGetValue(rel, out var i)) return i; return img[rel] = Tarjeta.Leer(App.Ruta(@"skins\" + rel)); }
        internal static void Tapiz(Graphics g, Image i, RectangleF r, float esc) { if (i == null) return; using (var t = new TextureBrush(i, WrapMode.TileFlipXY)) { t.ScaleTransform(esc, esc); g.FillRectangle(t, r); } }
        internal static GraphicsPath Redondo(RectangleF r, float q) { var p = new GraphicsPath(); float d = q * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
        internal static void Relleno(Graphics g, Color c, RectangleF r, float q) { using (var b = new SolidBrush(c)) using (var p = Redondo(r, q)) g.FillPath(b, p); }
        internal static Bitmap Hoja(float w, float h, Action<Graphics> pinta) { var b = new Bitmap(Math.Max(1, G.Z(w)), Math.Max(1, G.Z(h)), System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) { g.ScaleTransform(K, K); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAlias; pinta(g); } return b; }

        /// caja de texto con su pista pintada dentro (la de Windows sale gris y desaparece al entrar)
        internal class Caja : TextBox
        {
            public string Pista = ""; public Color ColorPista;
            protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (TextLength < 2) Invalidate(); }
            protected override void WndProc(ref Message m) { base.WndProc(ref m); if ((m.Msg == 0xF || m.Msg == 0x317) && TextLength == 0 && Pista != "") using (var g = m.Msg == 0xF ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(m.WParam)) TextRenderer.DrawText(g, Pista, Font, new Rectangle(0, 0, Width, Height), ColorPista, BackColor, TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis); }
        }

        /// una columna con su barra para desplazarse: la charla
        internal abstract class Rollo : Control
        {
            readonly PaginaHablar P; protected float y0; public float Total { get; protected set; } float? cogeY; float cogeP; protected bool Cogida => cogeY != null; protected float Vh => Height / K; protected float An => Width / K; protected float Tope => Math.Max(0, Total - Vh);
            protected Rollo(PaginaHablar p) { P = p; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false); }
            public bool EnElFinal => y0 >= Total - Vh - 40; public void Ir(float y) { y0 = Math.Max(0, Math.Min(Tope, y)); Invalidate(); } public void Mover(float d) => Ir(y0 + d); public void AlFinal() { Medir(); Ir(Tope); } public abstract void Medir(); protected abstract void Pinta(Graphics g);
            protected void Medido(float total) { Total = total; y0 = Math.Max(0, Math.Min(Tope, y0)); Invalidate(); }
            protected override void OnMouseWheel(MouseEventArgs e) => Mover(-e.Delta / 2f);
            protected override void OnMouseDown(MouseEventArgs e) { if (Total > Vh && e.X / K > An - 18) { cogeY = e.Y / K; cogeP = y0; } P.AlTexto(); }
            protected override void OnMouseMove(MouseEventArgs e) { if (cogeY != null) Ir(cogeP + (e.Y / K - cogeY.Value) * Total / Vh); } protected override void OnMouseUp(MouseEventArgs e) => cogeY = null;
            protected override void OnPaint(PaintEventArgs e) { try { Pinta(e.Graphics); } catch (Exception ex) { App.Log("hablar charla", ex); } }
            protected void Barra(Graphics g, Color c, float redondo) { if (Total <= Vh) return; float h = Math.Max(30, Vh * Vh / Total), y = (Vh - h - 8) * y0 / Math.Max(1, Tope) + 4; var col = Color.FromArgb(Cogida ? 255 : 170, c); if (redondo > 0) Relleno(g, col, new RectangleF(An - 11, y, 6, h), redondo); else using (var b = new SolidBrush(col)) g.FillRectangle(b, An - 11, y, 6, h); }
        }
    }
}
