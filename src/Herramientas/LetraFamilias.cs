// =====================================================================
//  Los estilos de la letra flotante, por categorías (27/12/2026, lo pidió el usuario: «estilo yonkagor, kennyoung, etc.»).
//  Un estilo nuevo en LetraEstilo.Hechos = apuntarlo aquí en su familia (la prueba avisa si falta). Caben 8 por familia.
//  Cada tarjeta enseña su nombre dibujado con ese estilo: lo pinta LetraPintor, el mismo de la pantalla, y se guarda hecho.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Letra
    {
        public static readonly (string id, string que, string[] son)[] Familias =
        {
            ("SENCILLAS", "Se leen bien y no molestan.", new[] { "CLÁSICA", "KARAOKE", "RODANTE", "CINE", "DISCRETA", "TRÁILER", "PROFUNDA", "ESTÉREO" }),
            ("YONKAGOR", "Inspiradas en sus videoclips. Hechas por fans, no son oficiales.", new[] { "MEMORY MERGE", "TOP 10", "CARTEL", "POSTAL", "RECORTES" }),
            ("KENNYOUNG", "Una por cada videoclip suyo. Hechas por fans, no son oficiales.", new[] { "IDGAS", "IDGAS BROCHA", "LONER", "PEOPLE ONLINE", "SEE YOU!", "I USED TO", "BULLET" }),
            ("JUEGOS", "Como en tus juegos.", new[] { "RABBIT AND STEEL", "GEOMETRY DASH", "MINECRAFT", "DIÁLOGO", "ARCADE", "MLG" }),
            ("BONITAS", "Con colores y cosas flotando.", new[] { "KAWAII", "SAKURA", "ACUARIO", "DORADA", "ARCOÍRIS", "CÓMIC", "LO-FI", "NIEVE" }),
            ("DE NOCHE", "Con luz, para fondos oscuros.", new[] { "NEÓN", "DISCOTECA", "FANTASMA", "TERROR", "GALAXIA", "FUEGO" }),
            ("PANTALLAS", "Como si saliera en otro aparato.", new[] { "C00LGUI", "TERMINAL", "CHAT", "VHS" }),
        };
        static string familia = "";   // la que se está mirando; vacía = la del estilo puesto
        public static string FamiliaDe(string estilo) => Familias.FirstOrDefault(f => f.son.Contains(estilo)).id ?? Familias[0].id;
        public static void IrAFamilia(string f) { familia = f; pestana = "estilos"; Pestana(); }
        static void PestanaEstilos(int W)
        {
            if (familia == "") familia = FamiliaDe(Estilo.Nombre); var fa = Familias.First(f => f.id == familia); int an = (W - 4 - 6 * 6) / 7, x = 4;
            foreach (var f in Familias) { var i = f.id; var b = HBoton.Nuevo(f.id, x, 2, an, 26, () => IrAFamilia(i), 8); HBoton.Marcar(b, i == familia); hoja.Controls.Add(b); x += an + 6; }
            hoja.Controls.Add(VentanaHerr.Texto(fa.que + "  Elige una y retócala en las otras pestañas.", 4, 33, W - 4, 16, 9, VentanaHerr.Gris)); int w = (W - 4 - 3 * 6) / 4, n = 0;
            foreach (var s in fa.son) { var h = LetraEstilo.Hechos.FirstOrDefault(q => q.Nombre == s); if (h == null) continue; var c = new FichaEstilo(h) { Location = new Point(4 + n % 4 * (w + 6), 52 + n / 4 * 70), Size = new Size(w, 64) }; c.Click += (o, e) => PonerHecho(h); hoja.Controls.Add(c); n++; }
        }

        /// la tarjeta de un estilo
        class FichaEstilo : Button
        {
            static readonly Dictionary<string, Bitmap> hechas = new Dictionary<string, Bitmap>(); readonly LetraEstilo h; bool encima;
            public FichaEstilo(LetraEstilo e) { h = e; Text = e.Nombre; TabStop = false; UseMnemonic = false; Cursor = Cursors.Hand; FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
            protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { encima = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; bool puesta = Estilo.Nombre == h.Nombre; int pie = G.Z(17), w = Width, a = Height - pie;
                try
                {
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, w, Height), Color.FromArgb(30, 33, 48), Color.FromArgb(92, 112, 140), 20f)) g.FillRectangle(b, 0, 0, w, Height); var m = Muestra(w - G.Z(14), a - G.Z(6)); if (m != null) g.DrawImage(m, (w - m.Width) / 2, G.Z(3) + (a - G.Z(6) - m.Height) / 2, m.Width, m.Height);
                    using (var b = new SolidBrush(puesta ? Tema.TC(255) : Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(b, 0, a, w, pie); using (var f = G.Fnt("Arial", 7.5, FontStyle.Bold)) TextRenderer.DrawText(g, (puesta ? "✔ " : "") + h.Nombre, f, new Rectangle(0, a, w, pie), puesta ? Tema.Txt : Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    using (var p = new Pen(puesta || encima ? Tema.TC(255) : Tema.TC(90), puesta ? 2 : 1)) g.DrawRectangle(p, puesta ? 1 : 0, puesta ? 1 : 0, w - (puesta ? 2 : 1), Height - (puesta ? 2 : 1));
                }
                catch (Exception ex) { App.Log("letra ficha", ex); }
            }
            /// su nombre, ya cantado, recortado y al tamaño que quepa
            Bitmap Muestra(int w, int al)
            {
                if (w < 8 || al < 8) return null; var k = h.Nombre + "|" + w + "x" + al + "|" + Claro().ToArgb() + "|" + App.Panel?.Sk?.Nombre; if (hechas.TryGetValue(k, out var ya)) return ya; if (hechas.Count > 120) { foreach (var v in hechas.Values) v?.Dispose(); hechas.Clear(); }
                var es = h.Copia(); es.Lineas = 1; es.Ancho = h.Fondo == "caja" || h.Fondo == "franja" ? 40 : 100; if (es.Reparto != "montaje") es.Reparto = "uno"; es.Particulas = "nada"; float em = 44; int W = 900, H = LetraPintor.Alto(es, em); var li = new Linea { T = 0, Texto = Frase(h) }; int i = 0; double t = 0.1; foreach (var p in li.Texto.Split(' ')) { li.Pals.Add((t, i)); t += 0.3; i += p.Length + 1; } li.Fin = t;
                Bitmap r = null; using (var pi = new LetraPintor()) using (var b = new Bitmap(W, H, PixelFormat.Format32bppPArgb))
                {
                    using (var g = Graphics.FromImage(b)) pi.Pintar(g, W, H, em, es, new List<Linea> { li }, 0, h.Corte == "galaxia" && h.Reparto == "montaje" ? t - 0.2 : t + 0.6, 1, Claro()); var c = Tinta(b); if (h.Corte == "galaxia" && h.Reparto == "montaje") c = TintaColor(b, LetraPintor.Hex(h.Color1));
                    if (!c.IsEmpty) { float z = Math.Min(Math.Min((float)w / c.Width, (float)al / c.Height), 1.4f); r = new Bitmap(Math.Max(1, (int)(c.Width * z)), Math.Max(1, (int)(c.Height * z)), PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(r)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(b, new Rectangle(0, 0, r.Width, r.Height), c, GraphicsUnit.Pixel); } }
                }
                return hechas[k] = r;
            }
            static string Frase(LetraEstilo e) => e.Nombre == "TOP 10" || e.Nombre.Length < 5 ? e.Nombre + " canta" : e.Nombre.Substring(0, 1) + e.Nombre.Substring(1).ToLowerInvariant();
            /// solo la letra, sin las estrellas de alrededor
            static Rectangle TintaColor(Bitmap b, Color q) { int x0 = 9999, x1 = -1, y0 = 9999, y1 = -1; for (int y = 0; y < b.Height; y += 2) for (int x = 0; x < b.Width; x += 2) { var c = b.GetPixel(x, y); if (c.A > 60 && Math.Abs(c.GetHue() - q.GetHue()) < 20 && c.GetSaturation() > .25f) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } } if (x1 < 0) return Tinta(b); var r = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); r.Inflate(8, 8); r.Intersect(new Rectangle(0, 0, b.Width, b.Height)); return r; }
            static Rectangle Tinta(Bitmap b)
            {
                var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var v = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, v, 0, v.Length); b.UnlockBits(d); int x0 = int.MaxValue, x1 = -1, y0 = int.MaxValue, y1 = -1;
                for (int i = 0; i < v.Length; i++) if ((uint)v[i] >> 24 > 24) { int x = i % b.Width, y = i / b.Width; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; } return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
            }
        }
    }
}
