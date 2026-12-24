// MANDOS de la ventana de Ajustes, pintados con los colores de la skin (los de Windows son grises y no pegan con ninguna):
//   Interruptor = casilla en forma de interruptor, con su explicación debajo   Deslizador = barra con su número   Opciones = botones, uno elegido
// Se dibujan con App.K (como todo lo pintado a mano); el sitio y el tamaño los escala G.Escalar.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    static class Mando
    {
        public static readonly Color Gris = Color.FromArgb(172, 172, 186);
        public static void Redondo(Graphics g, Brush b, float x, float y, float w, float h)
        {
            using (var p = new GraphicsPath()) { p.AddArc(x, y, h, h, 90, 180); p.AddArc(x + w - h, y, h, h, 270, 180); p.CloseFigure(); g.FillPath(b, p); }
        }
        public static void Textos(Graphics g, string titulo, string explica, float w)
        {
            using (var f = G.FntP("Segoe UI", 9.5)) using (var fe = G.FntP("Segoe UI", 8)) using (var gris = new SolidBrush(Gris)) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(titulo, f, Brushes.White, new RectangleF(0, string.IsNullOrEmpty(explica) ? 8 : 1, w, 19), sf);
                if (!string.IsNullOrEmpty(explica)) g.DrawString(explica, fe, gris, new RectangleF(0, 19, w, 17), sf);
            }
        }
        public static Graphics Preparar(PaintEventArgs e, Control c)
        {
            var g = e.Graphics; g.Clear(c.BackColor); g.ScaleTransform(App.K, App.K); g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit; return g;
        }
    }

    public class Interruptor : CheckBox
    {
        public string Explica = "";
        public Interruptor() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; Cursor = Cursors.Hand; UseMnemonic = false; }
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var g = Mando.Preparar(e, this); float w = Width / App.K;
                Mando.Textos(g, Text, Explica, w - 52);
                float x = w - 41, y = 8;
                using (var b = new SolidBrush(Checked ? Tema.TC(255) : Tema.Subir(Tema.F, 70))) Mando.Redondo(g, b, x, y, 38, 20);
                using (var b = new SolidBrush(Checked ? Tema.Txt : Color.FromArgb(200, 200, 210))) g.FillEllipse(b, Checked ? x + 21 : x + 3, y + 3, 14, 14);
                if (Focused && ShowFocusCues) using (var p = new Pen(Color.White, 1)) g.DrawRectangle(p, x - 3, y - 3, 43, 26);
            }
            catch (Exception ex) { App.Log("interruptor", ex); }
        }
    }

    public class Deslizador : Control
    {
        public int Minimo, Maximo = 100, Paso = 5; int v; bool cogido;
        public string Explica = "";
        public event EventHandler Cambia;
        public Deslizador() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; }
        public int Valor
        {
            get => v;
            set { int n = Math.Max(Minimo, Math.Min(Maximo, value)); if (n == v) return; v = n; Invalidate(); Cambia?.Invoke(this, EventArgs.Empty); }
        }
        public void Poner(int n) { v = Math.Max(Minimo, Math.Min(Maximo, n)); Invalidate(); }   // sin avisar
        public float Bx = 210;   // donde empieza la barra (a tamaño base)
        float Bw => Width / App.K - Bx - 58;
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var g = Mando.Preparar(e, this); Mando.Textos(g, Text, Explica, Bx - 8);
                float p = (v - Minimo) / (float)(Maximo - Minimo), y = 18;
                using (var b = new SolidBrush(Tema.Subir(Tema.F, 70))) Mando.Redondo(g, b, Bx, y - 3, Bw, 6);
                using (var b = new SolidBrush(Tema.TC(255))) { if (p > 0.03f) Mando.Redondo(g, b, Bx, y - 3, Math.Max(6, Bw * p), 6); g.FillEllipse(b, Bx + Bw * p - 8, y - 8, 16, 16); }
                g.FillEllipse(Brushes.White, Bx + Bw * p - 4, y - 4, 8, 8);
                using (var f = G.FntP("Segoe UI", 9.5, FontStyle.Bold)) using (var sf = new StringFormat { Alignment = StringAlignment.Far }) g.DrawString(v + " %", f, Brushes.White, Bx + Bw + 57, y - 9, sf);
            }
            catch (Exception ex) { App.Log("deslizador", ex); }
        }
        void De(int x) { float p = (x / App.K - Bx) / Bw; int n = (int)Math.Round((Minimo + p * (Maximo - Minimo)) / Paso) * Paso; Valor = n; }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); if (e.Button == MouseButtons.Left && e.X > (Bx - 12) * App.K) { cogido = true; De(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (cogido) De(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); cogido = false; }
        protected override bool IsInputKey(Keys k) => k == Keys.Left || k == Keys.Right || base.IsInputKey(k);
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Left) Valor -= Paso; if (e.KeyCode == Keys.Right) Valor += Paso; }
    }

    /// una fila de botones con uno elegido (en vez de una lista desplegable: se ve todo y es un solo clic)
    public class Opciones : System.Windows.Forms.Panel
    {
        readonly Button[] bs; int i = -1;
        public event EventHandler Cambia;
        public Opciones(string titulo, string[] textos, int w)
        {
            Text = titulo; Size = new Size(w, 52);
            var l = new Label { Text = titulo, Location = Point.Empty, Size = new Size(w, 20), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5), UseMnemonic = false };
            Controls.Add(l);
            int hueco = 6, bw = (w - hueco * (textos.Length - 1)) / textos.Length;
            bs = textos.Select((t, n) => { int k = n; var b = HBoton.Nuevo(t, n * (bw + hueco), 22, bw, 26, () => Elegido = k, 8.5); b.TabStop = true; return b; }).ToArray();
            Controls.AddRange(bs);
        }
        public string[] Textos => bs.Select(b => b.Text).ToArray();
        public int Elegido { get => i; set { if (value == i || value < 0 || value >= bs.Length) return; Poner(value); Cambia?.Invoke(this, EventArgs.Empty); } }
        public void Poner(int n) { if (n == i) return; i = n; for (int k = 0; k < bs.Length; k++) HBoton.Marcar(bs[k], k == i); }   // sin avisar
    }
}
