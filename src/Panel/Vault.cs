// VAULT DE SKINS (Ajustes > Personaje > Vault de skins): las skins guardadas (archivadas.txt). No salen en el menú Skins ni en las charlas,
// pero no se borra nada. Parece una caja fuerte: arriba dos pestañas (en el vault / en el menú) y el aviso de que las guardadas pueden estar
// rotas (lo pidió el usuario); a la izquierda una ficha por skin (las guardadas, apagadas y con candado); a la derecha la elegida, en grande,
// con PONÉRMELA y SACAR / GUARDAR. Doble clic en una ficha = ponérsela. La rueda gira al mover una (con epilepsia, no).
// Las fotos están en skins\vault\<skin>.jpg (400x225). Una skin nueva sin foto sale con su nombre en grande.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    /// Lo común de las piezas pintadas del Vault.
    public abstract class PiezaVault : Control
    {
        public static readonly Color Ambar = Color.FromArgb(255, 204, 0);
        protected PiezaVault() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true); SetStyle(ControlStyles.Selectable, false); TabStop = false; }
        protected abstract void Pinta(Graphics g, float w, float h);
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.AntiAlias;
                Pinta(g, Width / App.K, Height / App.K);
            }
            catch (Exception ex) { App.Log("vault pintar", ex); }
        }
        /// las que hace la persona llevan la suya en sus datos (MisSkins)
        public static string Ruta(string skin) => App.Skins.TryGetValue(skin, out var k) && k.S("VaultFoto") is string v ? v : @"skins\vault\" + skin + ".jpg";
        public static Image Foto(string skin)
        {
            var rel = Ruta(skin); if (!File.Exists(App.Ruta(rel))) return null;
            try { return G.Img(rel); } catch (Exception ex) { App.Log("vault foto " + skin, ex); return null; }
        }
        public static string Origen(string skin) => App.OrdenGrupos.Select(g => App.Grupos[g].TryGetValue(skin, out var o) ? o : null).FirstOrDefault(o => !string.IsNullOrEmpty(o)) ?? "";
        /// escribe en una línea, achicando la letra si no cabe
        protected static void Linea(Graphics g, string t, float pt, FontStyle st, Color c, float x, float y, float w, StringAlignment al = StringAlignment.Near)
        {
            for (float p = pt; ; p -= .25f) using (var f = G.FntP("Segoe UI", p, st))
            {
                if (p > 6 && g.MeasureString(t, f).Width > w) continue;
                using (var b = new SolidBrush(c)) using (var fm = new StringFormat { Alignment = al, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter }) g.DrawString(t, f, b, new RectangleF(x, y + (pt - p) * .7f, w, pt * 2.2f), fm); return;
            }
        }
        protected static void Remache(Graphics g, float x, float y)
        {
            using (var a = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillEllipse(a, x - 3, y - 2.5f, 7, 7);
            using (var b = new LinearGradientBrush(new RectangleF(x - 4, y - 4, 8, 8), Color.FromArgb(220, 226, 232), Color.FromArgb(92, 98, 108), 60f)) g.FillEllipse(b, x - 3, y - 3, 6, 6);
        }
        /// 👀 dibujado a mano (GDI+ pinta los emojis en blanco y negro). Las pupilas miran al ratón; con epilepsia, quietas.
        protected void Ojos(Graphics g, float x, float y, float h)
        {
            float w = h * .52f, dx = -.7f, dy = .25f;
            if (!App.Aj.Epilepsia && IsHandleCreated) { var c = PointToScreen(new Point((int)((x + w) * App.K), (int)((y + h / 2) * App.K))); float a = Cursor.Position.X - c.X, b = Cursor.Position.Y - c.Y, l = (float)Math.Sqrt(a * a + b * b); if (l > 1) { l = Math.Max(l, 40); dx = a / l; dy = b / l; } }
            using (var bl = new LinearGradientBrush(new RectangleF(x, y - 1, w * 2, h + 2), Color.White, Color.FromArgb(206, 212, 222), 90f)) using (var bo = new Pen(Color.FromArgb(40, 42, 50), Math.Max(1, h / 18))) using (var pu = new SolidBrush(Color.FromArgb(44, 32, 30)))
                for (int i = 0; i < 2; i++)
                {
                    var r = new RectangleF(x + i * w * 1.04f, y, w * .94f, h); g.FillEllipse(bl, r); g.DrawEllipse(bo, r);
                    float pw = r.Width * .5f, ph = r.Height * .42f, cx = r.X + r.Width / 2 + dx * r.Width * .19f, cy = r.Y + r.Height / 2 + dy * r.Height * .24f;
                    g.FillEllipse(pu, cx - pw / 2, cy - ph / 2, pw, ph); g.FillEllipse(Brushes.White, cx - pw * .28f, cy - ph * .34f, pw * .3f, ph * .28f);
                }
        }
        /// el trozo que hay que repintar cuando se mueve el ratón (vacío = nada)
        public virtual RectangleF DondeOjos => RectangleF.Empty;
        public void Mirar() { var r = DondeOjos; if (!r.IsEmpty) Invalidate(Rectangle.Ceiling(new RectangleF(r.X * App.K - 2, r.Y * App.K - 2, r.Width * App.K + 4, r.Height * App.K + 4))); }
        protected static void Candado(Graphics g, float x, float y, Color c)
        {
            using (var p = new Pen(c, 2)) g.DrawArc(p, x + 3, y, 8, 10, 180, 180);
            using (var b = new SolidBrush(c)) g.FillRectangle(b, x + 1, y + 6, 12, 9); using (var n = new SolidBrush(Color.FromArgb(20, 20, 24))) g.FillRectangle(n, x + 6, y + 9, 2, 3);
        }
    }

    /// Una skin en la lista: apagada y con candado si está guardada; se enciende al pasar el ratón o elegirla.
    public class FichaVault : PiezaVault
    {
        public const int An = 122, Al = 88;
        public readonly string Skin; public readonly bool Guardada; readonly Image foto; public event Action Elegir, Ponerse; bool encima, elegida;
        public bool TieneFoto => foto != null;
        public bool Elegida { get => elegida; set { if (elegida != value) { elegida = value; Invalidate(); } } }
        public FichaVault(string skin, bool guardada) { Skin = skin; Guardada = guardada; Size = new Size(An, Al); Cursor = Cursors.Hand; AccessibleName = skin; foto = Foto(skin); }
        protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { encima = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Elegir?.Invoke(); base.OnMouseDown(e); }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Ponerse?.Invoke(); base.OnMouseDoubleClick(e); }
        public override RectangleF DondeOjos => Guardada ? new RectangleF(5, Al - 41, 21, 20) : RectangleF.Empty;
        protected override void Pinta(Graphics g, float w, float h)
        {
            bool puesta = App.Panel != null && App.Panel.SkinNombre == Skin, luz = encima || elegida || puesta; var ac = Tema.TC(255); var r = new RectangleF(0, 0, An, Al - 19);
            g.Clear(Color.FromArgb(16, 17, 20));
            if (foto != null) { var st = g.Save(); g.SetClip(r); G.ImagenCubrir(g, foto, r.X, r.Y, r.Width, r.Height); g.Restore(st); }
            else Linea(g, Skin, 11, FontStyle.Bold, ac, 4, 24, An - 8, StringAlignment.Center);
            if (Guardada && !luz) using (var b = new SolidBrush(Color.FromArgb(140, 8, 9, 12))) g.FillRectangle(b, r);
            if (Guardada) { using (var b = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(b, An - 21, 0, 21, 21); Candado(g, An - 17, 3, luz ? PiezaVault.Ambar : Color.FromArgb(190, 194, 202)); }
            if (Guardada) Ojos(g, 6, Al - 40, 17);
            if (puesta) { using (var b = new SolidBrush(ac)) g.FillRectangle(b, 0, 0, 50, 14); Linea(g, "PUESTA", 7, FontStyle.Bold, Tema.Txt, 0, 1, 50, StringAlignment.Center); }
            Linea(g, Skin, 8.5f, FontStyle.Bold, luz ? Color.White : Color.FromArgb(186, 190, 200), 3, Al - 18, An - 6, StringAlignment.Center);
            g.SmoothingMode = SmoothingMode.None; float a = elegida ? 2 : 1;
            using (var p = new Pen(elegida ? ac : encima ? Tema.TC(170) : Color.FromArgb(70, 74, 84), a)) g.DrawRectangle(p, a / 2, a / 2, An - a, Al - a);
        }
        protected override void Dispose(bool d) { if (d) foto?.Dispose(); base.Dispose(d); }
    }

    /// La elegida, en grande, como una plancha de metal con remaches.
    public class DetalleVault : PiezaVault
    {
        public override RectangleF DondeOjos => skin != null && App.Archivadas.Contains(skin) ? new RectangleF(Width / App.K - 90, (Width / App.K - 28) * 9 / 16 + 14 + 32, 80, 24) : RectangleF.Empty;
        string skin; Image foto; public string Skin { get => skin; set { skin = value; foto?.Dispose(); foto = value == null ? null : Foto(value); Invalidate(); } }
        protected override void Pinta(Graphics g, float w, float h)
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, h + 2), Color.FromArgb(58, 62, 70), Color.FromArgb(30, 32, 38), 90f)) g.FillRectangle(b, 0, 0, w, h);
            using (var p = new Pen(Color.FromArgb(10, 255, 255, 255), 1)) for (float y = 2; y < h; y += 3) g.DrawLine(p, 0, y, w, y);   // metal cepillado
            float fh = (w - 28) * 9 / 16; var r = new RectangleF(14, 14, w - 28, fh);
            using (var b = new SolidBrush(Color.FromArgb(12, 13, 16))) g.FillRectangle(b, r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6);
            if (skin == null) Linea(g, "Aquí no hay ninguna", 11, FontStyle.Bold, Color.FromArgb(150, 154, 164), r.X, r.Y + fh / 2 - 12, r.Width, StringAlignment.Center);
            else
            {
                bool guardada = App.Archivadas.Contains(skin), puesta = App.Panel != null && App.Panel.SkinNombre == skin;
                if (foto != null) { var st = g.Save(); g.SetClip(r); G.ImagenCubrir(g, foto, r.X, r.Y, r.Width, r.Height); g.Restore(st); } else Linea(g, skin, 16, FontStyle.Bold, Tema.TC(255), r.X, r.Y + fh / 2 - 16, r.Width, StringAlignment.Center);
                using (var p = new Pen(Tema.TC(255), 1.5f)) g.DrawRectangle(p, r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4);
                Linea(g, skin, 14, FontStyle.Bold, Color.White, 12, r.Bottom + 8, w - 24); Linea(g, Origen(skin), 9, FontStyle.Regular, Color.FromArgb(196, 200, 210), 13, r.Bottom + 34, w - 26);
                Linea(g, guardada ? "⚠ Puede estar rota" : "Sale en el menú Skins", 9, FontStyle.Bold, guardada ? Ambar : Color.FromArgb(150, 220, 160), 13, r.Bottom + 53, w - 26);
                if (guardada) for (int i = 0; i < 3; i++) Ojos(g, w - 88 + i * 26, r.Bottom + 33, 20);
                if (puesta) Linea(g, "La llevas puesta", 9, FontStyle.Bold, Color.White, 13, r.Bottom + 53, w - 26, StringAlignment.Far);
            }
            foreach (var x in new[] { 6f, w - 6 }) foreach (var y in new[] { 6f, h - 6 }) Remache(g, x, y);
            using (var p = new Pen(Color.FromArgb(120, 126, 138), 1)) g.DrawRectangle(p, .5f, .5f, w - 1.5f, h - 1.5f);
        }
        protected override void Dispose(bool d) { if (d) foto?.Dispose(); base.Dispose(d); }
    }

    /// La franja de arriba: con rayas de peligro (pueden estar rotas) o normal.
    public class AvisoVault : PiezaVault
    {
        public string Titulo = ""; public bool Peligro; public override RectangleF DondeOjos => Peligro ? new RectangleF(40, 0, Width / App.K - 80, Height / App.K) : RectangleF.Empty;
        protected override void Pinta(Graphics g, float w, float h)
        {
            g.Clear(Color.FromArgb(18, 18, 20)); float x = 12;
            if (Peligro)
            {
                x = 48; using (var b = new SolidBrush(Ambar)) foreach (var ini in new[] { 0f, w - 40 })
                { var st = g.Save(); g.SetClip(new RectangleF(ini, 0, 40, h)); for (float q = -h; q < 60 + h; q += 18) g.FillPolygon(b, new[] { new PointF(ini + q, h), new PointF(ini + q + 9, h), new PointF(ini + q + 9 + h, 0), new PointF(ini + q + h, 0) }); g.Restore(st); }
            }
            if (Peligro) for (int i = 0; i < 3; i++) { Ojos(g, 46 + i * 31, 8, 24); Ojos(g, w - 46 - 25 - i * 31, 8, 24); }
            Linea(g, Titulo, 10, FontStyle.Bold, Peligro ? Ambar : Color.White, x, Peligro ? 3 : 4, w - 2 * x, Peligro ? StringAlignment.Center : StringAlignment.Near);
            Linea(g, Text, 8.5f, FontStyle.Regular, Color.FromArgb(226, 228, 234), x, 21, w - 2 * x, Peligro ? StringAlignment.Center : StringAlignment.Near);
            using (var p = new Pen(Peligro ? Ambar : Color.FromArgb(90, 95, 106), 1)) g.DrawRectangle(p, .5f, .5f, w - 1.5f, h - 1.5f);
        }
    }

    /// Un hueco lleno de 👀 (lo pidió el usuario: «spamea el emoji de los ojos»).
    public class OjosVault : PiezaVault
    {
        public float Tam = 24; public OjosVault() { BackColor = Color.Transparent; }
        public override RectangleF DondeOjos => new RectangleF(0, 0, Width / App.K, Height / App.K);
        protected override void Pinta(Graphics g, float w, float h)
        {
            float px = Tam * 1.34f, py = Tam * 1.25f; int nx = Math.Max(1, (int)((w - Tam * 1.06f) / px) + 1), ny = Math.Max(1, (int)((h - Tam) / py) + 1);
            float x0 = (w - (nx - 1) * px - Tam * 1.06f) / 2, y0 = (h - (ny - 1) * py - Tam) / 2;
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) Ojos(g, x0 + i * px, y0 + j * py, Tam);
        }
    }

    /// La rueda de la caja fuerte. Gira media vuelta al sacar o guardar.
    public class RuedaVault : PiezaVault
    {
        float ang; int t0; readonly Timer t = new Timer { Interval = 30 };
        public RuedaVault() { BackColor = Color.Transparent; t.Tick += (s, e) => { float p = Math.Min(1, (App.Ahora - t0) / 700f); ang = 180 * (1 - (1 - p) * (1 - p)); if (p >= 1) { ang = 0; t.Stop(); } Invalidate(); }; }
        public void Girar() { if (App.Aj.Epilepsia) return; t0 = App.Ahora; t.Start(); }
        protected override void Pinta(Graphics g, float w, float h)
        {
            float r = Math.Min(w, h) / 2 - 1; g.TranslateTransform(w / 2, h / 2); g.RotateTransform(ang);
            using (var o = new Pen(Color.FromArgb(24, 26, 30), 6)) using (var m = new Pen(Color.FromArgb(186, 192, 202), 3))
            {
                foreach (var p in new[] { o, m }) { for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; g.DrawLine(p, 0, 0, (float)Math.Cos(a) * (r - 4), (float)Math.Sin(a) * (r - 4)); } g.DrawEllipse(p, -r * .62f, -r * .62f, r * 1.24f, r * 1.24f); }
                for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; Remache(g, (float)Math.Cos(a) * (r - 4), (float)Math.Sin(a) * (r - 4)); }
            }
            using (var b = new SolidBrush(Tema.TC(255))) g.FillEllipse(b, -5, -5, 10, 10); using (var p = new Pen(Color.FromArgb(24, 26, 30), 1.5f)) g.DrawEllipse(p, -5, -5, 10, 10);
        }
        protected override void Dispose(bool d) { if (d) t.Dispose(); base.Dispose(d); }
    }

    public static partial class VentanaAjustes
    {
        public static Form VAr; public static bool VaultMenu; public static Button BVault;
        static Panel vaZona; static Label vaDice; static Button vaDentro, vaFuera, vaPoner, vaMover; static DetalleVault vaDet; static AvisoVault vaAviso; static RuedaVault vaRueda; static OjosVault vaOjos;
        public static string TextoVault => $"Vault de skins ({App.Archivadas.Count})...";
        public static List<FichaVault> VaultFichas => vaZona == null ? new List<FichaVault>() : vaZona.Controls.OfType<FichaVault>().ToList();
        public static string VaultDice => vaDice?.Text; public static string VaultElegida => vaDet?.Skin; public static AvisoVault VaultAviso => vaAviso;
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);

        public static void MostrarVault() { if (VAr != null && !VAr.IsDisposed) { VentanaHerr.AlaVista(VAr); VAr.Activate(); return; } VaultMenu = false; AbrirVault(null, null); }
        static void AbrirVault(Point? donde, string elegida)
        {
            int w = 720, h = Math.Min(430, (int)((App.Panel == null ? Screen.PrimaryScreen : Screen.FromControl(App.Panel)).WorkingArea.Height / App.K) - CabA - 20), dx = 432, dw = w - dx - 12, dh = h - 108;
            var f = Nueva("VAULT DE SKINS", w, h); VAr = f;
            vaDentro = HBoton.Nuevo("", 14, 10, 160, 32, () => VaultPestana(false)); vaFuera = HBoton.Nuevo("", 182, 10, 160, 32, () => VaultPestana(true));
            vaDice = Texto("", 354, 17, w - 354 - 66); vaDice.BackColor = Color.Transparent; vaDice.ForeColor = Color.White; vaDice.Font = G.Fnt("Segoe UI", 9, FontStyle.Bold);
            vaOjos = new OjosVault { Location = new Point(352, 12), Size = new Size(w - 352 - 66, 28) };
            vaRueda = new RuedaVault { Location = new Point(w - 58, 3), Size = new Size(44, 44) };
            vaAviso = new AvisoVault { Location = new Point(12, 50), Size = new Size(w - 24, 40) };
            vaZona = VentanaHerr.Zona(12, 98, dx - 20, h - 108); vaZona.BackColor = Color.FromArgb(24, 25, 29);
            vaZona.HandleCreated += (s, e) => { try { SetWindowTheme(((Control)s).Handle, "DarkMode_Explorer", null); } catch { } };   // barra de desplazamiento oscura
            vaDet = new DetalleVault { Location = new Point(dx, 98), Size = new Size(dw, dh) };
            vaPoner = HBoton.Nuevo("PONÉRMELA", 12, dh - 82, dw - 24, 32, () => VaultPoner(vaDet.Skin));
            vaMover = HBoton.Nuevo("", 12, dh - 45, dw - 24, 32, () => { if (vaDet.Skin != null) VaultMover(vaDet.Skin); });
            f.Controls.AddRange(new Control[] { vaDentro, vaFuera, vaDice, vaOjos, vaRueda, vaAviso, vaZona, vaDet }); vaDet.Controls.AddRange(new Control[] { vaPoner, vaMover });
            G.Escalar(f);
            // al ponerse una skin (o cambiar el tamaño) la ventana se rehace con los colores nuevos, en su sitio
            string skin = App.Panel.SkinNombre; float k = App.K; var t = new Timer { Interval = 300 };
            t.Tick += (s, e) => Seguro(() =>
            {
                if (App.Panel == null || App.Panel.Ocupado || App.Panel.IntroActiva || App.Panel.SkinNombre == skin && App.K == k) return;
                t.Stop(); var p = f.Location; var el = vaDet.Skin; f.Close(); AbrirVault(p, el);
            });
            // los ojos siguen al ratón
            var mira = new Timer { Interval = 60 }; var raton = Point.Empty;
            mira.Tick += (s, e) => { if (Cursor.Position == raton || App.Aj.Epilepsia || !f.Visible || vaZona == null) return; raton = Cursor.Position; foreach (var x in f.Controls.OfType<PiezaVault>().Concat(vaZona.Controls.OfType<PiezaVault>())) if (x.Visible) x.Mirar(); };
            mira.Start();
            f.FormClosed += (s, e) => { t.Dispose(); mira.Dispose(); if (VAr == f) { VAr = null; vaZona = null; } };
            Refrescar(); if (elegida != null) VaultElegir(elegida);
            if (donde == null) Centrar(f); else f.Location = donde.Value;
            f.Show(); if (donde != null) VentanaHerr.AlaVista(f);
            t.Start();
        }
        public static void VaultPestana(bool menu) { VaultMenu = menu; vaDet.Skin = null; vaZona.AutoScrollPosition = Point.Empty; Refrescar(); }
        public static void VaultElegir(string n)
        {
            if (n != null && !VaultFichas.Any(x => x.Skin == n)) return;
            foreach (var x in VaultFichas) x.Elegida = x.Skin == n;
            if (vaDet.Skin != n) vaDet.Skin = n; else vaDet.Invalidate();
            vaPoner.Visible = vaMover.Visible = n != null; bool puesta = n != null && App.Panel.SkinNombre == n;
            vaPoner.Text = puesta ? "LA LLEVAS PUESTA" : "PONÉRMELA"; vaMover.Text = VaultMenu ? "GUARDAR EN EL VAULT" : "SACAR DEL VAULT";
        }
        static void VaultPoner(string n) { if (n == null || App.Panel.Ocupado || App.Panel.SkinNombre == n) return; App.Panel.ModoSkins = false; App.Panel.AplicarSkin(n); }

        public static void Refrescar()
        {
            if (BVault != null && !BVault.IsDisposed) BVault.Text = TextoVault;
            // el menú Skins cambia: si está abierto, se vuelve a dibujar
            if (App.Panel != null && App.Panel.ModoSkins) App.Panel.MostrarPagina();
            if (vaZona == null) return;
            var l = App.OrdenSkins.Where(n => App.Archivadas.Contains(n) != VaultMenu).ToList();
            vaDentro.Text = $"EN EL VAULT ({App.Archivadas.Count})"; vaFuera.Text = $"EN EL MENÚ ({App.Skins.Count - App.Archivadas.Count})"; HBoton.Marcar(vaDentro, !VaultMenu); HBoton.Marcar(vaFuera, VaultMenu);
            VaultDecir(""); vaAviso.Peligro = !VaultMenu;
            vaAviso.Titulo = VaultMenu ? "Las que salen en el menú Skins" : "⚠ OJO: ESTAS SKINS PUEDEN ESTAR ROTAS";
            vaAviso.Text = VaultMenu ? "Si guardas una en el vault, deja de salir en el menú y en las charlas. No se borra nada." : "No se ponen al día como las demás: algo puede verse mal o fallar."; vaAviso.Invalidate();
            int sc = -vaZona.AutoScrollPosition.Y, antes = Math.Max(0, VaultFichas.FindIndex(x => x.Skin == vaDet.Skin)); vaZona.SuspendLayout();
            foreach (var c in vaZona.Controls.Cast<Control>().ToList()) { vaZona.Controls.Remove(c); c.Dispose(); }
            vaZona.AutoScrollPosition = Point.Empty; int i = 0;
            foreach (var n in l)
            {
                var c = new FichaVault(n, !VaultMenu) { Location = new Point(6 + i % 3 * (FichaVault.An + 7), 6 + i / 3 * (FichaVault.Al + 7)) }; i++;
                c.Elegir += () => Seguro(() => VaultElegir(n)); c.Ponerse += () => Seguro(() => VaultPoner(n));
                G.Escalar(c); vaZona.Controls.Add(c);
            }
            // el hueco que queda en la última fila
            if (!VaultMenu && i % 3 > 0) { var o = new OjosVault { Tam = 30, Location = new Point(6 + i % 3 * (FichaVault.An + 7), 6 + i / 3 * (FichaVault.Al + 7)), Size = new Size((3 - i % 3) * (FichaVault.An + 7) - 7, FichaVault.Al) }; G.Escalar(o); vaZona.Controls.Add(o); }
            vaZona.ResumeLayout(); vaZona.AutoScrollPosition = new Point(0, sc);
            // si la elegida se ha ido, la que ocupa su sitio
            VaultElegir(l.Contains(vaDet.Skin) ? vaDet.Skin : l.Count == 0 ? null : l[Math.Min(antes, l.Count - 1)]);
        }
        // arriba: el mensaje, y si no hay, ojos
        static void VaultDecir(string t) { if (vaDice == null) return; vaDice.Text = t; vaDice.Visible = t != ""; vaOjos.Visible = t == "" && !VaultMenu; }
        /// Mete o saca una skin del vault. En el menú siempre se queda una por lo menos.
        public static void VaultMover(string n)
        {
            if (!App.Skins.ContainsKey(n)) return; bool sacar = App.Archivadas.Contains(n);
            if (!sacar && App.Skins.Count - App.Archivadas.Count <= 1) { VaultDecir("Es la última del menú: tiene que quedar una."); return; }
            if (sacar) App.Archivadas.Remove(n); else App.Archivadas.Add(n);
            Cargador.GuardarArchivadas(); Refrescar(); if (vaZona == null) return;
            VaultDecir(sacar ? $"✔ {n} vuelve al menú." : $"✔ {n}, guardada."); vaRueda.Girar();
        }
    }
}
