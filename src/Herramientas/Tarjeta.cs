// =====================================================================
//  Tarjeta: el avisito con foto y botones junto al reloj («¡Clip guardado!», juegos gratis). No quita el foco y se va sola.
//  Si el personaje de la barra está ahí, se pone a su lado: no lo tapa.
//  VentanaHerr: lo común de las ventanas de herramientas nuevas (marco, X, arrastrar, Esc, sitio junto al panel).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class Tarjeta
    {
        public class Datos { public string Titulo, Texto, Foto; public bool Mal; public int Ms = 5000; public (string texto, Action hacer)[] Botones; }
        const int W = 420;
        static Form f; static Timer reloj; static int hasta; static Image foto;
        public static Datos Ultima; public static Form Ventana => f;
        public static bool Visible => f != null && !f.IsDisposed && f.Visible;
        static bool Fuera => App.Panel != null && App.Panel.Left < -4000;   // pruebas

        class Vent : Form
        {
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x8; return cp; } }
        }
        public static Image Leer(string r) { try { if (r != null && File.Exists(r)) using (var m = new MemoryStream(File.ReadAllBytes(r))) using (var i = Image.FromStream(m)) return new Bitmap(i); } catch { } return null; }

        public static void Poner(Datos d)
        {
            try
            {
                Quitar(); Ultima = d; Tema.Recolorear(); foto = Leer(d.Foto); bool bot = d.Botones != null && d.Botones.Length > 0; int H = bot ? 128 : 92, x = foto != null ? 142 : 16;
                var v = new Vent { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, BackColor = Tema.F, TopMost = true, ClientSize = new Size(W, H) };
                G.DobleBuffer(v); f = v;
                v.Paint += (s, e) =>
                {
                    var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    using (var pen = new Pen(d.Mal ? Color.FromArgb(230, 90, 80) : Tema.TC(255), 2)) g.DrawRectangle(pen, 1, 1, W - 2, H - 2);
                    if (foto != null) { var gs = g.Save(); g.SetClip(new Rectangle(10, 10, 120, 68)); g.TranslateTransform(10, 10); G.DibujarCubriendo(g, foto, 120, 68); g.Restore(gs); }
                    using (var ft = G.FntP("Arial", 11, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var b1 = new SolidBrush(d.Mal ? Color.FromArgb(255, 140, 130) : Tema.TC(255))) using (var b2 = new SolidBrush(Color.FromArgb(225, 225, 225)))
                    using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                    { g.DrawString(d.Titulo, ft, b1, new RectangleF(x, 10, W - x - 34, 20), sf); g.DrawString(d.Texto, fp, b2, new RectangleF(x, 31, W - x - 12, bot ? 50 : 54), sf); }
                };
                var c = HBoton.Nuevo("X", W - 30, 8, 22, 22, Quitar, 7.5); v.Controls.Add(c);
                if (bot) { int bx = W - 12; foreach (var (t, h) in d.Botones.Reverse()) { var hh = h; int w = Math.Max(90, t.Length * 9 + 24); bx -= w; v.Controls.Add(HBoton.Nuevo(t, bx, 88, w, 30, () => { Quitar(); hh?.Invoke(); }, 8.5)); bx -= 8; } }
                v.Click += (s, e) => { if (!bot) Quitar(); };
                G.Escalar(v);
                var wa = Screen.PrimaryScreen.WorkingArea; int m = G.Z(14), px = wa.Right - v.Width - m;
                if (Sentado.SeVe) { var s = Sentado.Ventana.Bounds; if (s.Right > px && s.Left < px + v.Width) px = s.Left - v.Width - 6 >= wa.Left ? s.Left - v.Width - 6 : s.Right + 6; }
                v.Location = Fuera ? new Point(-5000, 900) : new Point(px, wa.Bottom - v.Height - m);
                hasta = App.Ahora + d.Ms;
                reloj = new Timer { Interval = 250 };   // con el ratón encima no se va
                reloj.Tick += (s, e) => { if (v.Bounds.Contains(Cursor.Position)) hasta = Math.Max(hasta, App.Ahora + 1500); if (App.Ahora - hasta > 0) Quitar(); };
                v.Show(); reloj.Start();
            }
            catch (Exception ex) { App.Log("tarjeta", ex); }
        }
        public static void Quitar() { reloj?.Dispose(); reloj = null; var v = f; f = null; try { v?.Dispose(); } catch { } foto?.Dispose(); foto = null; }
    }

    public static class VentanaHerr
    {
        /// una ventana de herramienta con el aspecto de las demás. pintar(g) dibuja a tamaño base; la X y Esc la esconden
        public static Form Nueva(string titulo, int w, int h, Action<Graphics> pintar, Func<bool> saliendo)
        {
            Tema.Recolorear(); Point? arr = null;
            var f = new Form
            {
                Text = titulo, FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, BackColor = Tema.F, ForeColor = Color.White,
                Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true, ClientSize = new Size(w, h)
            };
            G.DobleBuffer(f);
            var c = HBoton.Nuevo("X", w - 40, 10, 28, 28, () => f.Hide(), 10); c.ForeColor = Tema.TC(255); f.Controls.Add(c);
            f.Paint += (s, e) =>
            {
                try
                {
                    var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = TextRenderingHint.AntiAlias; Tema.Marco(g, w, h);
                    using (var pen = new Pen(Tema.TC(255), 2)) g.DrawRectangle(pen, 1, 1, w - 2, h - 2); using (var pen = new Pen(Tema.TC(90), 1)) g.DrawLine(pen, 12, 46, w - 12, 46);
                    var (ft, ty) = Tema.FuenteNombre(g, titulo, w - 210);
                    using (var so = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(Tema.TC(255))) using (var os = new SolidBrush(Tema.TC(140))) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
                    { g.DrawString(titulo, ft, Tema.PincelSombra(so), 16, ty + 2); g.DrawString(titulo, ft, Tema.PincelNombre(br), 14, ty); g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + g.MeasureString(titulo, ft).Width, 23); }
                    pintar(g);
                }
                catch (Exception ex) { App.Log("ventana " + titulo, ex); }
            };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left && e.Y < 46 * App.K) arr = e.Location; };
            f.MouseMove += (s, e) => { if (arr != null && e.Button == MouseButtons.Left) f.Location = new Point(f.Left + e.X - arr.Value.X, f.Top + e.Y - arr.Value.Y); };
            f.MouseUp += (s, e) => arr = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && f.Tag == null) f.Hide(); };   // Tag = está cogiendo una tecla: Esc solo cancela eso
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo()) { e.Cancel = true; f.Hide(); } };
            return f;
        }
        /// letra secundaria: más clara encima del agua y los dibujos de los marcos
        public static Color Gris => Tema.ConMarco ? Color.FromArgb(205, 220, 235) : Color.FromArgb(150, 150, 150);
        /// después de poner los controles: escala, sitio (junto al panel) y registro
        public static void Colocar(Form f)
        {
            G.Escalar(f); var p = App.Panel;
            var wa = p != null && !p.IsDisposed ? Screen.FromControl(p).WorkingArea : Screen.PrimaryScreen.WorkingArea;
            if (p != null && !p.IsDisposed && p.Left < -4000) f.Location = new Point(-5000, 100);   // pruebas
            else if (p != null && !p.IsDisposed && !p.Escondido)
            {
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + Math.Max(0, (wa.Height - f.Height) / 2));
            Herramientas.Registrar(f);
        }
        /// si la ventana se ha quedado fuera de la pantalla (arrastrada abajo del todo, u otra resolución: al ver el PC desde el móvil), la trae entera. Las que se esconden recuerdan su sitio, y el botón parecía no hacer nada (23/12/2026, Música). Toda ventana que se vuelva a enseñar pasa por aquí
        public static void AlaVista(Form f)
        {
            if (f == null || f.IsDisposed || f.WindowState != FormWindowState.Normal || f.Left < -4000) return;   // -5000 = pruebas
            var arriba = new Rectangle(f.Left, f.Top, f.Width, G.Z(40));   // la cabecera: por donde se coge
            foreach (var s in Screen.AllScreens) { var c = Rectangle.Intersect(arriba, s.WorkingArea); if (c.Width >= Math.Min(f.Width, G.Z(120)) && c.Height >= G.Z(24)) return; }
            var wa = Screen.FromControl(f).WorkingArea;
            f.Location = new Point(Math.Max(wa.Left, Math.Min(f.Left, wa.Right - f.Width)), Math.Max(wa.Top, Math.Min(f.Top, wa.Bottom - f.Height)));
        }
        public static void TraerTodas() { AlaVista(App.Panel); foreach (var f in Application.OpenForms.Cast<Form>().Where(x => Herramientas.Ventanas.Contains(x)).ToList()) AlaVista(f); }
        static bool vigilando;
        /// al cambiar la resolución o quitar una pantalla: las que se hayan quedado fuera, dentro (con un respiro: Windows las mueve él también)
        public static void VigilarPantalla()
        {
            if (vigilando) return; vigilando = true;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => System.Threading.Tasks.Task.Delay(1500).ContinueWith(t =>
            {
                var p = App.Panel; if (p == null || p.IsDisposed || !p.IsHandleCreated) return;
                try { p.BeginInvoke((Action)(() => p.Seguro(TraerTodas))); } catch (Exception ex) { App.Log("VigilarPantalla", ex); }
            });
        }
        public static System.Windows.Forms.Panel Zona(int x, int y, int w, int h) { var c = new System.Windows.Forms.Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Tema.F, AutoScroll = true }; G.DobleBuffer(c); c.HandleCreated += (s, e) => { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } }; return c; }
        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);   // barra de bajar oscura
        public static void Vaciar(System.Windows.Forms.Panel c) { c.AutoScrollPosition = Point.Empty; foreach (Control k in c.Controls.Cast<Control>().ToArray()) { c.Controls.Remove(k); (k as PictureBox)?.Image?.Dispose(); k.Dispose(); } }
        public static Label Texto(string t, int x, int y, int w, int h, double tam, Color c, FontStyle e = FontStyle.Regular) =>
            new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Text = t, Location = new Point(x, y), Size = new Size(w, h), BackColor = Tema.F, ForeColor = c, Font = G.Fnt("Arial", tam, e) };
        /// soltar archivos encima de toda la ventana (también de sus controles, y de los que se pongan luego)
        public static void Soltable(Control c, Action<string[]> al)
        {
            c.AllowDrop = true; c.DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            c.DragDrop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] a && a.Length > 0) c.BeginInvoke((Action)(() => { try { al(a); } catch (Exception ex) { App.Log("soltar", ex); } })); };
            foreach (Control h in c.Controls) Soltable(h, al); c.ControlAdded += (s, e) => { if (!e.Control.AllowDrop) Soltable(e.Control, al); };
        }
        public static void EscalarNuevos(System.Windows.Forms.Panel c) { foreach (Control k in c.Controls) k.Scale(new SizeF(App.K, App.K)); }
    }
}
