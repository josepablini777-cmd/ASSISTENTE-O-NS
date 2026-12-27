// CAPA: una ventanita con transparencia de verdad (bordes suaves) encima de todo, que nunca coge el foco. La usan el disco de «Ahora está sonando», el cronómetro y el personaje que habla.
// Pinta(x, y, w, h, dibuja) la dibuja entera cada vez; Clics = true para poder cogerla con el ratón. En pruebas (Fuera) se pinta igual, pero lejos de la pantalla.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public class Capa : Form
    {
        public static bool Fuera => Lab.Prueba || App.Panel != null && App.Panel.Left < -4000; IntPtr dc, hb, vieja; Bitmap bm; bool clics; public Point Donde; public byte Opaca = 255;
        public Capa(string nombre) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = nombre; Location = new Point(-5000, 0); Size = new Size(10, 10); }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8 | (clics ? 0 : 0x20); return cp; } }   // LAYERED, TOOLWINDOW, NOACTIVATE, TOPMOST y TRANSPARENT (los clics la atraviesan)
        public bool Clics { get => clics; set { if (clics == value) return; clics = value; if (IsHandleCreated) { int e = GetWindowLong(Handle, -20); SetWindowLong(Handle, -20, value ? e & ~0x20 : e | 0x20); } } }
        public void Encima() => SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
        public Bitmap Ultima => bm == null ? null : new Bitmap(bm);
        void Soltar() { bm?.Dispose(); bm = null; if (dc != IntPtr.Zero) { SelectObject(dc, vieja); DeleteObject(hb); DeleteDC(dc); dc = IntPtr.Zero; } }
        protected override void Dispose(bool d) { Soltar(); base.Dispose(d); }
        public void Pinta(int x, int y, int w, int h, Action<Graphics> dibuja)
        {
            if (bm == null || bm.Width != w || bm.Height != h) { Soltar(); var bi = new BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 }; dc = CreateCompatibleDC(IntPtr.Zero); hb = CreateDIBSection(dc, ref bi, 0, out var bits, IntPtr.Zero, 0); vieja = SelectObject(dc, hb); bm = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); }
            using (var g = Graphics.FromImage(bm)) { g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; dibuja(g); }
            Donde = new Point(x, y); if (!Visible) { Show(); Encima(); } var t = new SIZE { cx = w, cy = h }; var o = new POINT(); var p = new POINT { x = Fuera ? x - 12000 : x, y = y }; var m = new BLENDFUNCTION { SourceConstantAlpha = Opaca, AlphaFormat = 1 }; UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref t, dc, ref o, 0, ref m, 2);
        }
        /// la pantalla donde está lo que se usa ahora (el juego)
        public static Rectangle PantallaDelante() { try { var h = GetForegroundWindow(); if (h != IntPtr.Zero) return Screen.FromHandle(h).Bounds; } catch { } return Screen.PrimaryScreen.Bounds; }
        /// un rectángulo de esquinas redondas
        public static GraphicsPath Redondo(RectangleF r, float k) { var p = new GraphicsPath(); k = Math.Min(k * 2, Math.Min(r.Width, r.Height)); p.AddArc(r.X, r.Y, k, k, 180, 90); p.AddArc(r.Right - k, r.Y, k, k, 270, 90); p.AddArc(r.Right - k, r.Bottom - k, k, k, 0, 90); p.AddArc(r.X, r.Bottom - k, k, k, 90, 90); p.CloseFigure(); return p; }

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER b, uint u, out IntPtr bits, IntPtr s, uint o);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr h, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT p, ref SIZE s, IntPtr src, ref POINT ps, int key, ref BLENDFUNCTION b, int fl);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr tras, int x, int y, int w, int a, uint fl);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    }
}
