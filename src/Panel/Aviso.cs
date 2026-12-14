// =====================================================================
//  AVISO DE EPILEPSIA: sale cada vez que se abre el panel (como en c00lgui).
//  Fondo negro con skins\logo\aviso.jpg muy oscurecida, el aviso en grande y dos botones:
//  activar/desactivar el modo seguro y continuar. Mientras está, el panel cuenta como ocupado.
// =====================================================================
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        Panel avisoOv; Image avisoImg; Button avisoB1, avisoB2;
        public bool AvisoAbierto => avisoOv != null;

        public void MostrarAviso()
        {
            Transicion = true;
            avisoImg = G.Img(@"skins\logo\aviso.jpg");
            var ov = new Panel { Location = Point.Empty, Size = ClientSize, BackColor = Color.Black };
            G.DobleBuffer(ov);
            ov.Paint += (s, e) => { e.Graphics.ScaleTransform((float)App.K, (float)App.K); PintarAviso(e.Graphics, (int)(ov.Width / App.K), (int)(ov.Height / App.K)); };
            int W = (int)(ov.Width / App.K), H = (int)(ov.Height / App.K);
            avisoB1 = new Button(); avisoB2 = new Button();
            foreach (var b in new[] { avisoB1, avisoB2 })
            {
                b.FlatStyle = FlatStyle.Flat; b.Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold); b.Cursor = Cursors.Hand;
                b.FlatAppearance.BorderSize = Math.Max(1, (int)(2 * App.K));
                b.Size = new Size((int)(210 * App.K), (int)(34 * App.K));
            }
            avisoB1.Location = new Point((int)((W / 2 - 220) * App.K), (int)((H - 52) * App.K));
            avisoB2.Location = new Point((int)((W / 2 + 10) * App.K), (int)((H - 52) * App.K));
            AvisoBotones();
            avisoB1.Click += (s, e) => { App.Aj.Epilepsia = !App.Aj.Epilepsia; App.Aj.Guardar(); AvisoBotones(); avisoOv?.Invalidate(); };
            avisoB2.Click += (s, e) => CerrarAviso();
            ov.Controls.AddRange(new Control[] { avisoB1, avisoB2 });
            Controls.Add(ov); ov.BringToFront();
            avisoOv = ov;
        }

        void AvisoBotones()
        {
            if (App.Aj.Epilepsia)
            {
                avisoB1.Text = "✔  MODO SEGURO: SÍ"; avisoB1.BackColor = Color.FromArgb(40, 140, 70); avisoB1.ForeColor = Color.White;
                avisoB1.FlatAppearance.BorderColor = Color.FromArgb(140, 230, 160);
            }
            else
            {
                avisoB1.Text = "ACTIVAR MODO SEGURO"; avisoB1.BackColor = Color.FromArgb(255, 210, 40); avisoB1.ForeColor = Color.Black;
                avisoB1.FlatAppearance.BorderColor = Color.White;
            }
            avisoB2.Text = "CONTINUAR  ▶"; avisoB2.BackColor = Color.FromArgb(24, 24, 28); avisoB2.ForeColor = Color.White;
            avisoB2.FlatAppearance.BorderColor = Color.White;
        }

        // imagen que cubre todo (como Dibujar-Cubriendo con z = 1)
        static void DibujarCubriendo(Graphics g, Image img, int W, int H)
        {
            float s = Math.Max((float)W / img.Width, (float)H / img.Height);
            g.DrawImage(img, (W - img.Width * s) / 2, (H - img.Height * s) / 2, img.Width * s, img.Height * s);
        }

        void PintarAviso(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(Color.Black);
            if (avisoImg != null) DibujarCubriendo(g, avisoImg, W, H);
            using (var os = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(os, 0, 0, W, H);
            // franjas de peligro amarillas y negras arriba y abajo
            using (var am = new SolidBrush(Color.FromArgb(255, 210, 40)))
                foreach (var y in new[] { 0, H - 8 })
                {
                    g.FillRectangle(am, 0, y, W, 8);
                    for (int x = -10; x < W; x += 22)
                        g.FillPolygon(Brushes.Black, new[] { new PointF(x, y + 8), new PointF(x + 8, y), new PointF(x + 16, y), new PointF(x + 8, y + 8) });
                }
            using (var f1 = G.FntP("Segoe UI Symbol", 30, FontStyle.Bold))
            using (var am = new SolidBrush(Color.FromArgb(255, 210, 40)))
            {
                const string t1 = "⚠  ALERTA  ⚠";
                g.DrawString(t1, f1, am, W / 2f - g.MeasureString(t1, f1).Width / 2, 18);
            }
            using (var f2 = G.FntP("Arial Black", 15))
            {
                const string t2 = "EPILEPSIA FOTOSENSIBLE";
                g.DrawString(t2, f2, Brushes.White, W / 2f - g.MeasureString(t2, f2).Width / 2, 72);
            }
            const string msg = "Este programa tiene luces que parpadean, destellos de colores y pantallas que tiemblan. Su creador NO puede controlarlos.\n\nSi tienes epilepsia o te molestan las luces, activa el MODO SEGURO.";
            using (var fm = new StringFormat { Alignment = StringAlignment.Center })
            using (var fm1 = G.FntP("Segoe UI", 11, FontStyle.Bold))
            using (var fm2 = G.FntP("Segoe UI", 8.5, FontStyle.Italic))
            using (var c1 = new SolidBrush(Color.FromArgb(236, 236, 236)))
            using (var c2 = new SolidBrush(Color.FromArgb(170, 170, 170)))
            {
                g.DrawString(msg, fm1, c1, new RectangleF(30, 106, W - 60, H - 176), fm);
                g.DrawString("Puedes cambiarlo cuando quieras en Ajustes.", fm2, c2, new RectangleF(30, H - 76, W - 60, 18), fm);
            }
        }

        public void CerrarAviso()
        {
            if (avisoOv != null) { Controls.Remove(avisoOv); avisoOv.Dispose(); avisoOv = null; }
            if (avisoImg != null) { avisoImg.Dispose(); avisoImg = null; }
            Transicion = false;
            Arranque();
        }

        // lo que pasa al abrir el panel, después del aviso.
        // Arranque de c00lgui: logo de inicio + inactividad + intro de la skin; en modo seguro o sin intros, la entrada normal.
        // TODO: la guía del panda la primera vez ($guiaInicio, si no App.Aj.Guia) aún no está portada.
        void Arranque() => Seguro(() => { if (App.Aj.Intros && !App.Aj.Epilepsia) LogoInicio(); else Es.Llegar(null); });
    }
}
