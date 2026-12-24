// VAULT DE SKINS (Ajustes > Personaje > Vault de skins): las skins guardadas (archivadas.txt). No salen en el menú Skins ni en las charlas,
// pero no se borra nada. Dos pestañas (en el vault / en el menú) con una ficha por skin: clic en la foto = ponérsela; el botón = sacar o guardar.
// Las fotos están en skins\vault\<skin>.jpg (320x180). Una skin nueva sin foto sale con su nombre en grande.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    /// Una skin en el Vault: foto, nombre, de dónde es y su botón.
    public class FichaVault : Control
    {
        public const int An = 190, Al = 158, FotoAl = 106;
        public readonly string Skin; public readonly bool Guardada; readonly Image foto; readonly string origen;
        public event Action Ponerse, Mover; bool enFoto, enBoton;
        static readonly RectangleF Bot = new RectangleF(An - 80, FotoAl + 14, 72, 26);
        public FichaVault(string skin, bool guardada)
        {
            Skin = skin; Guardada = guardada; Size = new Size(An, Al); Cursor = Cursors.Hand; TabStop = false; AccessibleName = skin;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false);
            origen = App.OrdenGrupos.Select(g => App.Grupos[g].TryGetValue(skin, out var o) ? o : null).FirstOrDefault(o => !string.IsNullOrEmpty(o)) ?? "";
            if (File.Exists(App.Ruta(Rel))) try { foto = G.Img(Rel); } catch (Exception ex) { App.Log("vault foto " + skin, ex); }
        }
        string Rel => @"skins\vault\" + Skin + ".jpg";
        public bool TieneFoto => foto != null;
        static float K => App.K;
        void Mirar(Point p) { bool b = Bot.Contains(p.X / K, p.Y / K), f = !b && ClientRectangle.Contains(p) && p.Y < FotoAl * K; if (b != enBoton || f != enFoto) { enBoton = b; enFoto = f; Invalidate(); } Cursor = b || f ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseMove(MouseEventArgs e) { Mirar(e.Location); base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { Mirar(new Point(-1, -1)); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Pulsar(e.X / K, e.Y / K); base.OnMouseClick(e); }
        public void Pulsar(float x, float y) { if (Bot.Contains(x, y)) Mover?.Invoke(); else if (y < FotoAl) Ponerse?.Invoke(); }
        static float Ancho(Graphics g, string t, float pt) { using (var f = G.FntP("Segoe UI", pt, FontStyle.Bold)) return g.MeasureString(t, f).Width; }
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.ScaleTransform(K, K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bool puesta = App.Panel != null && App.Panel.SkinNombre == Skin; var ac = Tema.TC(255); var fondo = Tema.Subir(Tema.F, 14);
                g.Clear(fondo);
                using (var elp = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                using (var cen = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (var fo = G.FntP("Segoe UI", 7.5)) using (var fb = G.FntP("Arial", 8, FontStyle.Bold))
                using (var bl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(Color.FromArgb(178, 178, 192))) using (var ba = new SolidBrush(ac)) using (var os = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) using (var tx = new SolidBrush(Tema.Txt))
                {
                    var rf = new RectangleF(1, 1, An - 2, FotoAl - 1);
                    if (foto != null) { var st = g.Save(); g.SetClip(rf); G.ImagenCubrir(g, foto, rf.X, rf.Y, rf.Width, rf.Height); g.Restore(st); }
                    else using (var fg = G.FntP("Segoe UI", 13, FontStyle.Bold)) g.DrawString(Skin, fg, ba, rf, cen);
                    if (enFoto || puesta)
                    {
                        var c = new RectangleF(1, FotoAl - 22, An - 2, 22); g.FillRectangle(os, c);
                        g.DrawString(puesta ? "LA LLEVAS PUESTA" : "PONÉRMELA", fb, bl, c, cen);
                    }
                    float pt = 9; while (pt > 6.5f && Ancho(g, Skin, pt) > An - 90) pt -= .25f;
                    using (var fs = G.FntP("Segoe UI", pt, FontStyle.Bold)) g.DrawString(Skin, fs, bl, new RectangleF(5, FotoAl + 8 + (9 - pt), An - 86, 18), elp); g.DrawString(origen, fo, gr, new RectangleF(5, FotoAl + 26, An - 90, 16), elp);
                    if (enBoton) g.FillRectangle(ba, Bot);
                    using (var pb = new Pen(ac, 1)) g.DrawRectangle(pb, Bot.X, Bot.Y, Bot.Width, Bot.Height);
                    g.DrawString(Guardada ? "SACAR" : "GUARDAR", fb, enBoton ? tx : bl, new RectangleF(Bot.X, Bot.Y + 1, Bot.Width, Bot.Height), cen);
                }
                using (var p = new Pen(puesta || enFoto ? ac : Tema.TC(90), puesta ? 2 : 1)) g.DrawRectangle(p, puesta ? 1 : 0.5f, puesta ? 1 : 0.5f, An - (puesta ? 2 : 1.5f), Al - (puesta ? 2 : 1.5f));
            }
            catch (Exception ex) { App.Log("vault ficha", ex); }
        }
        protected override void Dispose(bool d) { if (d) foto?.Dispose(); base.Dispose(d); }
    }

    public static partial class VentanaAjustes
    {
        public static Form VAr; public static bool VaultMenu; public static Button BVault;
        static Panel vaZona; static Label vaDice; static Button vaDentro, vaFuera;
        public static string TextoVault => $"Vault de skins ({App.Archivadas.Count})...";
        public static List<FichaVault> VaultFichas => vaZona == null ? new List<FichaVault>() : vaZona.Controls.OfType<FichaVault>().ToList();
        public static string VaultDice => vaDice?.Text;

        public static void MostrarVault() { if (VAr != null && !VAr.IsDisposed) { VentanaHerr.AlaVista(VAr); VAr.Activate(); return; } VaultMenu = false; AbrirVault(null); }
        static void AbrirVault(Point? donde)
        {
            int w = 640, h = Math.Min(430, (int)((App.Panel == null ? Screen.PrimaryScreen : Screen.FromControl(App.Panel)).WorkingArea.Height / App.K) - CabA - 20);
            var f = Nueva("VAULT DE SKINS", w, h); VAr = f;
            vaDentro = HBoton.Nuevo("", 14, 10, 200, 30, () => VaultPestana(false)); vaFuera = HBoton.Nuevo("", 222, 10, 200, 30, () => VaultPestana(true));
            vaDice = Texto("", 14, 47, w - 28, true); vaDice.BackColor = Color.Transparent; vaDice.ForeColor = G.C(232, 234, 242);
            vaZona = VentanaHerr.Zona(12, 70, w - 24, h - 82);
            f.Controls.AddRange(new Control[] { vaDentro, vaFuera, vaDice, vaZona });
            G.Escalar(f);
            // al ponerse una skin (o cambiar el tamaño) la ventana se rehace con los colores nuevos, en su sitio
            string skin = App.Panel.SkinNombre; float k = App.K; var t = new Timer { Interval = 300 };
            t.Tick += (s, e) => Seguro(() =>
            {
                if (App.Panel == null || App.Panel.Ocupado || App.Panel.IntroActiva || App.Panel.SkinNombre == skin && App.K == k) return;
                t.Stop(); var p = f.Location; f.Close(); AbrirVault(p);
            });
            f.FormClosed += (s, e) => { t.Dispose(); if (VAr == f) { VAr = null; vaZona = null; } };
            Refrescar();
            if (donde == null) Centrar(f); else f.Location = donde.Value;
            f.Show(); if (donde != null) VentanaHerr.AlaVista(f);
            t.Start();
        }
        public static void VaultPestana(bool menu) { VaultMenu = menu; vaZona.AutoScrollPosition = Point.Empty; Refrescar(); }

        public static void Refrescar()
        {
            if (BVault != null && !BVault.IsDisposed) BVault.Text = TextoVault;
            // el menú Skins cambia: si está abierto, se vuelve a dibujar
            if (App.Panel != null && App.Panel.ModoSkins) App.Panel.MostrarPagina();
            if (vaZona == null) return;
            var l = App.OrdenSkins.Where(n => App.Archivadas.Contains(n) != VaultMenu).ToList();
            vaDentro.Text = $"EN EL VAULT ({App.Archivadas.Count})"; vaFuera.Text = $"EN EL MENÚ ({App.Skins.Count - App.Archivadas.Count})"; HBoton.Marcar(vaDentro, !VaultMenu); HBoton.Marcar(vaFuera, VaultMenu);
            Decir(VaultMenu ? "Las que salen en el menú Skins. GUARDAR las mete en el vault; no se borra nada." : l.Count == 0 ? "El vault está vacío. Guarda skins desde EN EL MENÚ." : "Guardadas: no salen en el menú Skins ni en las charlas. Pulsa la foto para ponértela.");
            int sc = -vaZona.AutoScrollPosition.Y; vaZona.SuspendLayout();
            foreach (var c in vaZona.Controls.Cast<Control>().ToList()) { vaZona.Controls.Remove(c); c.Dispose(); }
            vaZona.AutoScrollPosition = Point.Empty; int i = 0;
            foreach (var n in l)
            {
                var c = new FichaVault(n, !VaultMenu) { Location = new Point(4 + i % 3 * (FichaVault.An + 8), 4 + i / 3 * (FichaVault.Al + 8)) }; i++;
                c.Ponerse += () => Seguro(() => { if (App.Panel.Ocupado || App.Panel.SkinNombre == n) return; App.Panel.ModoSkins = false; App.Panel.AplicarSkin(n); });
                // se rehace la lista después del clic: la ficha no se puede quitar a sí misma a medias
                c.Mover += () => VAr.BeginInvoke(new Action(() => Seguro(() => VaultMover(n))));
                G.Escalar(c); vaZona.Controls.Add(c);
            }
            vaZona.ResumeLayout(); vaZona.AutoScrollPosition = new Point(0, sc);
        }
        static void Decir(string t) { if (vaDice != null) vaDice.Text = t; }
        /// Mete o saca una skin del vault. En el menú siempre se queda una por lo menos.
        public static void VaultMover(string n)
        {
            if (!App.Skins.ContainsKey(n)) return; bool sacar = App.Archivadas.Contains(n);
            if (!sacar && App.Skins.Count - App.Archivadas.Count <= 1) { Decir("Esa es la última del menú: tiene que quedar una."); return; }
            if (sacar) App.Archivadas.Remove(n); else App.Archivadas.Add(n);
            Cargador.GuardarArchivadas(); Refrescar(); Decir(sacar ? $"✔ {n} vuelve al menú Skins." : $"✔ {n} guardada en el vault.");
        }
    }
}
