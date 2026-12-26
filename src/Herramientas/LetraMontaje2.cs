// LETRA FLOTANTE, modo MONTAJE: los dos que mueven letra a letra (lo demás está en LetraMontaje.cs).
//  "memoria" (como «Memory Merge»): las letras caen sueltas y desordenadas; un hilo rojo con chinchetas cruza por detrás; la clave a veces va en trocitos de periódico y a ratos se rompe a tiras.
//  "pixel" (como «Top 10 Things To Do Before You Die»): letra de píxeles que salta desde abajo en ola, chispas y el número de la frase (1 a 10) en su cuadradito. Al irse, los renglones se caen.
//  Colores de "pixel": ColBorde = el borde, ColFondo = la sombra, Sin = el cuadradito. Los píxeles se sacan de la fuente elegida: vale cualquiera.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;

namespace Exe
{
    public partial class LetraPintor
    {
        const float PxAlto = 11;   // la fuente se dibuja así de pequeña y cada punto se vuelve un cuadrado
        static IEnumerable<string> Sueltas(string s) { var en = StringInfo.GetTextElementEnumerator(s); while (en.MoveNext()) yield return en.GetTextElement(); }

        /// los cuadraditos de una letra, con la línea de base en y = 0 y la tinta empezando en x = 0. Ancho en píxeles
        static (List<Rectangle> r, int an) Puntos(string s, FontFamily fam)
        {
            float al = s[0] >= 0x2E80 ? 16 : PxAlto; var st = LetraFuentes.Estilo(fam, true, false); const int L = 48; int bas = 8 + (int)Math.Round(fam.GetCellAscent(st) / (float)fam.GetEmHeight(st) * al); var v = new int[L * L];
            using (var b = new Bitmap(L, L, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) using (var fo = new Font(fam, al, st, GraphicsUnit.Pixel)) { g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; g.DrawString(s, fo, Brushes.White, 10, 8, StringFormat.GenericTypographic); }
                var d = b.LockBits(new Rectangle(0, 0, L, L), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); Marshal.Copy(d.Scan0, v, 0, v.Length); b.UnlockBits(d);
            }
            bool On(int x, int y) => (v[y * L + x] & 0xFF) > 128; int x0 = L, x1 = -1; for (int y = 0; y < L; y++) for (int x = 0; x < L; x++) if (On(x, y)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); }
            var r = new List<Rectangle>(); if (x1 < 0) return (r, 3); for (int y = 0; y < L; y++) for (int x = x0; x <= x1; x++) if (On(x, y)) { int a = x; while (x <= x1 && On(x, y)) x++; r.Add(new Rectangle(a - x0, y - bas, x - a, 1)); }
            return (r, x1 - x0 + 1);
        }
        /// la palabra en letras sueltas: cada una con su dibujo y su sitio. Devuelve lo que ocupa y lo alta que es sin tildes
        (GraphicsPath p, float alta, List<Pieza> l) EnLetras(string s, FontFamily fam, FontStyle st, float tam, bool pixel, float separa)
        {
            var todo = new GraphicsPath(FillMode.Winding); var l = new List<Pieza>(); float x = 0, alta = 0;
            if (pixel)
            {
                float px = tam / PxAlto; foreach (var c in Sueltas(s))
                {
                    var (r, an) = Puntos(c, LetraFuentes.Para(fam, c)); var p = new GraphicsPath(FillMode.Winding); foreach (var q in r) p.AddRectangle(new RectangleF(x + q.X * px, q.Y * px, q.Width * px, q.Height * px));
                    var z = new Pieza { P = p, X0 = x, X1 = x + an * px }; if (r.Count > 0) { BajoPixel(z, px); todo.AddPath(p, false); } l.Add(z); x += (an + 1) * px;
                    var sin = c.Normalize(System.Text.NormalizationForm.FormD).Substring(0, 1); if (char.IsLetterOrDigit(sin[0])) { var (r2, _) = Puntos(sin, LetraFuentes.Para(fam, sin)); if (r2.Count > 0) alta = Math.Max(alta, -r2.Min(q => q.Y) * px); }
                }
                return (todo, alta > 0 ? alta : tam * 0.6f, l);
            }
            using (var bm = new Bitmap(1, 1)) using (var g = Graphics.FromImage(bm)) using (var fo = new Font(fam, 100, st, GraphicsUnit.Pixel))
            {
                float sube = fam.GetCellAscent(st) / (float)fam.GetEmHeight(st) * tam; bool pri = true; foreach (var c in Sueltas(s))
                {
                    float an = g.MeasureString(c, fo, PointF.Empty, StringFormat.GenericTypographic).Width * tam / 100; var p = new GraphicsPath(FillMode.Winding); p.AddString(c, fam, (int)st, tam, new PointF(x, -sube), StringFormat.GenericTypographic);
                    var b = p.GetBounds(); if (pri && b.Width > 0) { using (var m = new Matrix()) { m.Translate(-b.X, 0); p.Transform(m); } x -= b.X; pri = false; }
                    var z = new Pieza { P = p, X0 = x, X1 = x + an }; if (separa <= 0) Bajo(z, tam, true); if (b.Width > 0) todo.AddPath(p, false); l.Add(z); x += an + separa;
                }
            }
            return (todo, SinTildes(s, fam, st, tam), l);
        }
        /// borde de un píxel y sombra dura en diagonal
        void BajoPixel(Pieza z, float px)
        {
            var r = z.P.GetBounds(); float pad = px * 3 + 2; z.Bajo = new Bitmap((int)Math.Ceiling(r.Width + pad * 2), (int)Math.Ceiling(r.Height + pad * 2), PixelFormat.Format32bppPArgb); z.Bx = r.X - pad; z.By = r.Y - pad;
            using (var gordo = new GraphicsPath(FillMode.Winding)) using (var g = Graphics.FromImage(z.Bajo)) using (var bo = new SolidBrush(Hex(e.ColBorde))) using (var so = new SolidBrush(Hex(e.ColFondo)))
            {
                var pt = z.P.PathPoints; for (int i = 0; i + 3 < pt.Length; i += 4) { var q = RectangleF.FromLTRB(pt[i].X, pt[i].Y, pt[i + 2].X, pt[i + 2].Y); q.Inflate(px * e.Borde / 100f, px * e.Borde / 100f); gordo.AddRectangle(q); }
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TranslateTransform(-z.Bx, -z.By); float k = px * e.Sombra / 100f; if (k > 0) for (int i = 4; i > 0; i--) { g.TranslateTransform(k * i / 4, k * i / 4); g.FillPath(so, gordo); g.TranslateTransform(-k * i / 4, -k * i / 4); } g.FillPath(bo, gordo);
            }
        }

        /// pinta la palabra letra a letra. donde = cuánto se aparta cada una: (x, y, giro, opaca). Primero todos los bordes y luego los rellenos: si no, el borde de una taparía a la de al lado
        void PintaLetras(Graphics g, Matrix k, Palabra_ w, double a, double t, Func<int, (float x, float y, float g, double a)> donde)
        {
            var clave = e.Modo == "skin" ? skin : Hex(e.Color1); int n = w.Le.Count; var d = new (float x, float y, float g, double a)[n]; for (int i = 0; i < n; i++) d[i] = donde == null ? (0, 0, 0, 1) : donde(i);
            void Ir(int i) { var z = w.Le[i]; using (var m = k.Clone()) { m.Translate(d[i].x, d[i].y); if (d[i].g != 0) m.RotateAt(d[i].g, new PointF((z.X0 + z.X1) / 2, -w.Em * 0.3f)); g.Transform = m; } }
            for (int i = 0; i < n; i++)
            {
                double o = a * d[i].a; if (o <= 0.01) continue; Ir(i); var z = w.Le[i]; if (z.Bajo != null) ConOpaco(g, z.Bajo, z.Bx, z.By, o);
                if (w.Trozos) { var q = Teja(w, i); using (var so = new SolidBrush(Con(Hex(e.ColBorde), o * 0.7))) { var q2 = q.Select(p => new PointF(p.X + w.Em * 0.03f, p.Y + w.Em * 0.04f)).ToArray(); g.FillPolygon(so, q2); } using (var b = new SolidBrush(Con(i % 2 == 0 ? clave : Hex(e.Otras), o))) g.FillPolygon(b, q); }
            }
            for (int i = 0; i < n; i++)
            {
                double o = a * d[i].a; if (o <= 0.01) continue; Ir(i); if (w.Trozos) { using (var b = new SolidBrush(Con(i % 2 == 0 ? Hex(e.Otras) : clave, o))) g.FillPath(b, w.Le[i].P); continue; }
                using (var b = Transparente(w.Rol == 2 ? Pincel(w.F, t) : new SolidBrush(w.Tinta), w.Rol == 2 ? clave : w.Tinta, o)) g.FillPath(b, w.Le[i].P);
            }
        }
        static void ConOpaco(Graphics g, Bitmap b, float x, float y, double a)
        {
            if (a >= 0.99) { g.DrawImage(b, x, y, b.Width, b.Height); return; }
            using (var ia = new ImageAttributes()) { ia.SetColorMatrix(new ColorMatrix { Matrix33 = (float)a }); g.DrawImage(b, new[] { new PointF(x, y), new PointF(x + b.Width, y), new PointF(x, y + b.Height) }, new RectangleF(0, 0, b.Width, b.Height), GraphicsUnit.Pixel, ia); }
        }
        /// el trocito de periódico de una letra
        static PointF[] Teja(Palabra_ w, int i)
        {
            var z = w.Le[i]; float m = w.Em * 0.035f, y0 = -w.Alto - w.Em * 0.09f, y1 = w.Bajo_ + w.Em * 0.09f; float J(int q) => (float)(Azar(w.Sem + i * 13 + q) - 0.5) * w.Em * 0.09f;
            return new[] { new PointF(z.X0 - m, y0 + J(1)), new PointF(z.X1 + m, y0 + J(2)), new PointF(z.X1 + m + J(5) * 0.4f, y1 + J(3)), new PointF(z.X0 - m + J(6) * 0.4f, y1 + J(4)) };
        }

        // ---------- cómo entran, están y se van ----------
        /// salta desde abajo, se pasa y se asienta. A = desde cuánto
        static double Muelle(double s) => s <= 0 ? 1 : s > 1.1 ? 0 : Math.Exp(-5.2 * s) * Math.Cos(9 * s);
        void PalabraPixel(Graphics g, Matrix k, Palabra_ w, double op, double pasa, double fuera, float suelo, double t, double f)
        {
            int n = w.Le.Count; double cada = Math.Min(0.045, 0.32 / n); float A = Math.Max(0, Math.Min(em * 2.6f * (float)Math.Min(1.3, f), suelo)), cae = Math.Min(em * 2.4f, suelo);
            if (w.Rol == 4)
            {   // el cuadradito del número: sale de golpe
                using (var m = k.Clone()) { float s = (float)Math.Max(0.05, Rebote(pasa / 0.25)); m.Translate(w.An / 2, -w.Alta / 2 + (float)(fuera * fuera) * cae); m.Scale(s, s); m.Translate(-w.An / 2, w.Alta / 2); g.Transform = m; using (var b = new SolidBrush(Con(w.Papel.Value, op * (1 - fuera)))) g.FillPolygon(b, w.Hoja); PintaLetras(g, m, w, op * (1 - fuera), t, null); } return;
            }
            PintaLetras(g, k, w, op, t, i => { double s = pasa - i * cada; if (s < 0) return (0, 0, 0, 0); return (0, (float)(A * Muelle(s) + fuera * fuera * cae), 0, Lim(s / 0.07) * (1 - fuera * fuera)); });
        }
        void PalabraMemoria(Graphics g, Matrix k, Palabra_ w, double op, double pasa, double fuera, double t, double f)
        {
            int n = w.Le.Count; double cada = Math.Min(0.04, 0.3 / n); var turno = Enumerable.Range(0, n).OrderBy(i => i * 0.45 + Azar(w.Sem + i * 7) * 3).ToList();   // desordenadas, pero más o menos de izquierda a derecha
            (float, float, float, double) D(int i) { double s = Lim((pasa - turno.IndexOf(i) * cada) / 0.2), r = 1 - Suave(s); if (pasa < turno.IndexOf(i) * cada) return (0, 0, 0, 0); return ((float)(r * (Azar(w.Sem + i * 3) - 0.5) * w.Em * 0.5 * f), (float)(r * (Azar(w.Sem + i * 5) - 0.5) * w.Em * 1.1 * f + (w.Rol == 2 ? (Azar(w.Sem + i * 11) - 0.5) * w.Em * 0.05 : 0)), (float)(r * (Azar(w.Sem + i * 9) - 0.5) * 60 * f), Lim(s * 4)); }
            // a tiras: al irse, y la clave también de vez en cuando
            int tic = (int)Math.Floor(t * 9); double roto = fuera > 0 ? 0.4 + fuera : w.Rol == 2 && pasa > 0.5 && Azar((int)Math.Floor(t * 1.6) * 31 + w.Sem) < 0.3 && t * 1.6 % 1 < 0.35 ? 0.35 : 0; op *= 1 - fuera * fuera;
            if (roto <= 0) { PintaLetras(g, k, w, op, t, D); return; }
            float y0 = -w.Em * 1.5f, y1 = w.Em * 0.8f; int c = 0; for (float y = y0; y < y1; c++) { float al = w.Em * (0.09f + 0.22f * (float)Azar(tic * 13 + c * 7)); var st = g.Save(); g.Transform = k; g.SetClip(new RectangleF(-em * 3, y, w.An + em * 6, Math.Min(al, y1 - y)), CombineMode.Intersect); using (var m = k.Clone()) { m.Translate(Azar(tic * 17 + c * 11) < 0.6 ? (float)((Azar(tic * 19 + c * 5) - 0.5) * em * 0.9 * roto * f) : 0, 0); PintaLetras(g, m, w, op, t, D); } g.Restore(st); y += al; }
        }

        /// el hilo rojo: cuelga entre dos chinchetas y se va tendiendo
        void Hilos(Graphics g, Montado mo, int sem, double lleva, double op, double t)
        {
            var c = e.Modo == "skin" ? skin : Hex(e.Color1); var r = mo.R; for (int h = 0; h < 2; h++)
            {
                double k = Quieto ? 1 : Suave((lleva - h * 0.18) / 0.7); if (k <= 0) continue; float lado = Azar(sem + 3) < 0.5 == (h == 0) ? 1 : -1, mx = r.X + r.Width / 2, dx = r.Width / 2 + em * (0.9f + 0.7f * (float)Azar(sem + h)), v = Quieto ? 0 : (float)Math.Sin(t * 1.3 + h * 2) * em * 0.12f;
                PointF a = new PointF(mx - lado * dx, r.Y + r.Height * (h == 0 ? 0.1f : 0.8f)), b = new PointF(mx + lado * dx, r.Y + r.Height * (h == 0 ? 0.62f : 0.25f)); float cu = em * (h == 0 ? 1.1f : 0.8f) + v; PointF P(double s) => new PointF((float)(a.X + (b.X - a.X) * s), (float)(a.Y + (b.Y - a.Y) * s + 4 * s * (1 - s) * cu));
                var pts = Enumerable.Range(0, 25).Select(i => P(k * i / 24)).ToArray(); using (var so = new Pen(Color.FromArgb((int)(90 * op), 0, 0, 0), em * 0.07f) { LineJoin = LineJoin.Round }) using (var p = new Pen(Con(c, op * (h == 0 ? 0.95 : 0.6)), em * (h == 0 ? 0.055f : 0.035f)) { LineJoin = LineJoin.Round }) { if (h == 0) { g.TranslateTransform(0, em * 0.05f); g.DrawLines(so, pts); g.TranslateTransform(0, -em * 0.05f); } g.DrawLines(p, pts); }
                using (var br = new SolidBrush(Con(c, op))) using (var bl = new SolidBrush(Con(Color.White, op * 0.8))) foreach (var q in k > 0.98 ? new[] { a, b } : new[] { a }) { float ra = em * (h == 0 ? 0.12f : 0.08f); g.FillEllipse(br, q.X - ra, q.Y - ra, ra * 2, ra * 2); g.FillEllipse(bl, q.X - ra * 0.5f, q.Y - ra * 0.6f, ra * 0.6f, ra * 0.6f); }
            }
        }
        /// chispas de píxeles: una cruz que se abre y se deshace en cuatro puntos
        void ChispasPixel(Graphics g, Montado mo, int sem, double lleva, double op)
        {
            float px = em * 0.1f; var r = mo.R; using (var b1 = new SolidBrush(Con(e.Modo == "skin" ? skin : Hex(e.Color1), op))) using (var b2 = new SolidBrush(Con(Hex(e.Otras), op)))
                for (int i = 0; i < 7; i++)
                {
                    double p = (lleva - 0.35 - i * 0.13) / 0.95; if (p < 0) continue; int vez = (int)p; double v = p - vez; if (v > 0.55) continue; int fase = (int)(v / 0.11), s = sem + i * 101 + vez * 37; bool lado = Azar(s) < 0.4;
                    float x = lado ? (Azar(s + 1) < 0.5 ? r.Left - em * 0.5f : r.Right + em * 0.5f) : r.Left + r.Width * (float)Azar(s + 2), y = lado ? r.Top + r.Height * (float)Azar(s + 3) : Azar(s + 4) < 0.5 ? r.Top - em * 0.35f : r.Bottom + em * 0.35f; var b = i % 2 == 0 ? b1 : b2; void Pu(int a, int c) => g.FillRectangle(b, x + a * px - px / 2, y + c * px - px / 2, px, px);
                    if (fase == 0) { Pu(0, 0); Pu(1, 0); Pu(-1, 0); Pu(0, 1); Pu(0, -1); } else if (fase < 3) for (int q = fase; q <= fase + 1; q++) { Pu(q, 0); Pu(-q, 0); Pu(0, q); Pu(0, -q); } else { int q = fase - 1; Pu(q, q); Pu(-q, q); Pu(q, -q); Pu(-q, -q); }
                }
        }
    }
}
