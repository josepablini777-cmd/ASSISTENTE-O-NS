// LETRA FLOTANTE, modo MONTAJE: las ESCENAS (25/12/2026). Aquí la letra no va suelta: pasa algo alrededor.
//  "cubo" (GEOMETRY DASH): cada palabra es un bloque y un cubo salta a ella justo cuando se canta.   "dialogo": caja de juego de rol; la dice la skin puesta (Caras = dónde tiene la cara en su foto del vault).
//  "chat": burbujas a un lado y a otro; las de antes suben.   "galaxia": las frases se alejan hacia las estrellas.   "vhs": cinta vieja, con colores corridos y tirones.
//  Colores: Color1 = lo cantado, Sin = lo que falta, Otras = lo que acompaña, ColFondo = bloques / caja / burbuja del otro, ColBorde = borde.
//  "dialogo", "chat" y "galaxia" siguen de una frase a otra (Sigue): no se vacían al acabar la frase. Todo sale del segundo de la canción; con epilepsia nada se mueve.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;

namespace Exe
{
    public partial class LetraPintor
    {
        public static bool Escena(string c) => c == "cubo" || Sigue(c) || c == "vhs";
        /// las que no se vacían entre frase y frase
        public static bool Sigue(string c) => c == "dialogo" || c == "chat" || c == "galaxia";

        class Voz_ { public string S; public GraphicsPath P; public float X, An; public double T0, T1; public int Ren; }
        class Escrita : IDisposable { public List<Voz_> L = new List<Voz_>(); public float An, Em; public int Ren; public float[] Anchos; public void Dispose() { foreach (var v in L) v.P.Dispose(); } }
        readonly Dictionary<(Letra.Linea, int), Escrita> escritas = new Dictionary<(Letra.Linea, int), Escrita>();
        void VaciarEscritas() { foreach (var x in escritas.Values) x.Dispose(); escritas.Clear(); cara?.Dispose(); cara = null; caraDe = null; }

        /// la frase en palabras, en los renglones que quepan; si no cabe, letra más pequeña. Cada palabra con su línea de base en y = 0. hueco = lo que separa dos palabras (en letras); mas = lo que añade cada palabra a los lados
        Escrita Escribir(Letra.Linea l, float tam, float sitio, int maxRen, float hueco = 0.3f, float mas = 0)
        {
            int clave = maxRen * 100000 + (int)sitio; if (escritas.TryGetValue((l, clave), out var r)) return r; if (escritas.Count > 24) { foreach (var x in escritas.Values) x.Dispose(); escritas.Clear(); }
            r = new Escrita(); escritas[(l, clave)] = r; var fam0 = LetraFuentes.De(e.Fuente); int i = 0, k = 0;
            foreach (var s0 in l.Texto.Split(' '))
            {
                if (s0 != "")
                {
                    var (a, _, _) = l.Cuando(i, 1); var (_, b, _) = l.Cuando(i + s0.Length - 1, 1); if (l.Pals.Count == 0) { a = l.T + k * 0.06; b = a + 0.2; }
                    var s = e.Mayus ? s0.ToUpper(new CultureInfo("es-ES")) : s0; var fam = LetraFuentes.Para(fam0, s); var st = LetraFuentes.Estilo(fam, e.Negrita, e.Cursiva); var p = new GraphicsPath(FillMode.Winding); p.AddString(s, fam, (int)st, 100, new PointF(0, -fam.GetCellAscent(st) / (float)fam.GetEmHeight(st) * 100), StringFormat.GenericTypographic);
                    var q = p.GetBounds(); if (q.Width > 0) using (var m = new Matrix()) { m.Translate(-q.X, 0); p.Transform(m); } r.L.Add(new Voz_ { S = s, P = p, An = Math.Max(10, q.Width), T0 = a, T1 = Math.Max(b, a + 0.05) }); k++;
                }
                i += s0.Length + 1;
            }
            if (r.L.Count == 0) { r.Ren = 0; r.Anchos = new float[0]; r.Em = tam; return r; }
            float A(Voz_ v) => v.An / 100 + mas * 2;   // en letras
            for (; ; tam *= 0.94f)
            {
                float cabe = sitio / tam, total = r.L.Sum(A) + hueco * (r.L.Count - 1); bool bien = r.L.All(v => A(v) <= cabe);
                int Partir(float meta) { int z = 0; float x = 0; foreach (var v in r.L) { float an = A(v); if (x > 0 && x + an > meta) { z++; x = 0; } v.Ren = z; v.X = x + mas; x += an + hueco; } return z; }
                int ren = Partir(cabe); if (ren > 0) for (float m = total / (ren + 1); m < cabe; m += cabe * 0.02f) if (Partir(m) <= ren) break; else Partir(cabe);   // renglones parejos: que no quede una palabra sola abajo
                if (bien && ren < maxRen || tam < 6) { r.Ren = ren + 1; break; }
            }
            r.Em = tam; using (var m = new Matrix()) { m.Scale(tam / 100, tam / 100); foreach (var v in r.L) { v.P.Transform(m); v.An *= tam / 100; v.X *= tam; } }
            r.Anchos = Enumerable.Range(0, r.Ren).Select(z => { var u = r.L.Last(v => v.Ren == z); return u.X + u.An + mas * tam; }).ToArray(); r.An = r.Anchos.Max(); return r;
        }
        Color Uno => e.Modo == "skin" ? skin : Hex(e.Color1);
        static Color Mezcla(Color a, Color b, double k) { k = Lim(k); return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }

        void Escena_(Graphics g, IList<Letra.Linea> ls, int n, double dura, double seg, double t, bool hayMas)
        {
            var l = ls[n]; double lleva = Math.Max(0, seg - l.T), op = e.Opaco / 100.0, sig = l.T + dura, va = hayMas ? SeVa(l, sig) : double.MaxValue, fuera = hayMas ? Lim((seg - va) / Math.Max(0.05, sig - 0.02 - va)) : 0;
            switch (e.Corte)
            {
                case "cubo": Cubo(g, l, n, seg, lleva, fuera, op); break;
                case "dialogo": Dialogo(g, l, n, seg, lleva, t, op); break;
                case "chat": Chat(g, ls, n, seg, lleva, op); break;
                case "galaxia": Galaxia(g, ls, n, dura, seg, lleva, t, op); break;
                default: Vhs(g, l, seg, lleva, fuera, t, op); break;
            }
            g.ResetTransform();
        }

        // ---------- GEOMETRY DASH ----------
        void Cubo(Graphics g, Letra.Linea l, int n, double seg, double lleva, double fuera, double op)
        {
            const float MX = 0.32f; bool q = Quieto; double f = Math.Min(1.3, e.Fuerza / 100.0); var x = Escribir(l, em, W - em * 2.4f, 2, 0.52f, MX); if (x.L.Count == 0) return; float E = x.Em, alto = E * 1.12f, lado = em * 0.74f, paso = alto + lado * 1.5f, suelo = H - em * 0.48f - alto; if (x.Ren == 1) suelo = H / 2 + em * 0.6f;
            float Yr(int r) => suelo - (x.Ren - 1 - r) * paso;   // lo de arriba de los bloques de ese renglón
            float Xr(int r) => e.Alinear == 0 ? em * 1.2f : e.Alinear == 2 ? W - em * 1.2f - x.Anchos[r] : (W - x.Anchos[r]) / 2;
            PointF Sitio(int i) { var v = x.L[i]; return new PointF(Xr(v.Ren) + v.X + v.An / 2, Yr(v.Ren)); }
            double sale = Suave(lleva / 0.25), a0 = op * (1 - fuera); if (a0 <= 0.01) return; var cu = Uno; var bo = Hex(e.ColBorde); var fo = Hex(e.ColFondo); float gr = Math.Max(1.2f, em * 0.055f);
            int va = -1; for (int i = 0; i < x.L.Count; i++) if (seg >= x.L[i].T0) va = i;
            // los pinchos, en los huecos
            using (var bp = new SolidBrush(Con(fo, a0 * sale))) using (var pp = new Pen(Con(bo, a0 * sale), gr) { LineJoin = LineJoin.Round })
                for (int i = 0; i + 1 < x.L.Count; i++) { var v = x.L[i]; var w = x.L[i + 1]; if (v.Ren != w.Ren) continue; double ap = q ? 1 : Suave((lleva - (i + 1) * 0.03) / 0.2); bp.Color = Con(fo, a0 * ap); pp.Color = Con(bo, a0 * ap); float x0 = Xr(v.Ren) + v.X + v.An + E * MX, x1 = Xr(v.Ren) + w.X - E * MX, y = Yr(v.Ren) + alto; var tr = new[] { new PointF(x0 + gr, y), new PointF((x0 + x1) / 2, y - alto * 0.42f), new PointF(x1 - gr, y) }; g.FillPolygon(bp, tr); g.DrawPolygon(pp, tr); }
            // los bloques: apagados hasta que el cubo los pisa
            for (int i = 0; i < x.L.Count; i++)
            {
                var v = x.L[i]; double k = q ? (seg >= v.T0 ? 1 : 0) : Lim((seg - v.T0) / 0.08), h = seg - v.T0, hunde = q || h < 0 || h > 0.3 ? 0 : Math.Sin(Math.PI * h / 0.3) * 0.12 * f, cae = q ? 0 : fuera * fuera * em * 0.15f, ap = q ? 1 : Suave((lleva - i * 0.03) / 0.2), a = a0 * ap; if (a <= 0.01) continue;
                float y = Yr(v.Ren) + (float)(hunde * em + cae), x0 = Xr(v.Ren) + v.X - E * MX; var r = new RectangleF(x0, y, v.An + E * MX * 2, alto); var c0 = Mezcla(fo, cu, k * 0.85);
                using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Con(c0, a), Con(Mezcla(c0, Color.Black, 0.45), a), LinearGradientMode.Vertical)) g.FillRectangle(b, r); using (var p = new Pen(Con(bo, a), gr)) g.DrawRectangle(p, r.X + gr / 2, r.Y + gr / 2, r.Width - gr, r.Height - gr);
                var st = g.Save(); g.TranslateTransform(Xr(v.Ren) + v.X, y + alto * 0.5f + E * 0.27f); using (var p = new Pen(Con(Color.Black, a * 0.75), E * 0.13f * e.Borde / 50f) { LineJoin = LineJoin.Round }) if (e.Borde > 0) g.DrawPath(p, v.P); using (var b = new SolidBrush(Con(Mezcla(Hex(e.Sin), Color.White, k), a))) g.FillPath(b, v.P); g.Restore(st);
                if (!q && h >= 0 && h < 0.35) { double z = h / 0.35; using (var p = new Pen(Con(cu, a * (1 - z)), gr)) { float s = (float)(z * em * 0.2); g.DrawRectangle(p, r.X - s, r.Y - s, r.Width + s * 2, r.Height + s * 2); } }
            }
            // el cubo: cae al empezar, salta para llegar justo a cada palabra y da un cuarto de vuelta por salto
            (PointF p, float giro, bool aire) Donde(double s)
            {
                int i = -1; for (int j = 0; j < x.L.Count; j++) if (s >= x.L[j].T0) i = j; int sg = i + 1; var de = i < 0 ? new PointF(Math.Max(em * 0.9f, Sitio(0).X - em * 3), Yr(0)) : Sitio(i); if (sg >= x.L.Count) return (de, sg * 90, false);
                var a = Sitio(sg); double ini = Math.Max(i < 0 ? l.T - 0.25 : x.L[i].T0, x.L[sg].T0 - 0.42), d = Math.Max(0.04, x.L[sg].T0 - ini), k = Lim((s - ini) / d); if (k <= 0) return (de, sg * 90, false);
                float sube = (float)Math.Min(em * 0.95, em * (0.35 + d * 1.6)); sube = Math.Max(em * 0.1f, Math.Min(sube, Math.Min(de.Y, a.Y) - lado * 1.45f)); float y = (float)(de.Y + (a.Y - de.Y) * k - sube * 4 * k * (1 - k)); return (new PointF((float)(de.X + (a.X - de.X) * k), Math.Max(lado * 0.8f, y)), (float)((sg + k) * 90), true);
            }
            if (q) { if (va < 0) va = 0; var s = Sitio(va); PintaCubo(g, s, 0, lado, cu, bo, a0); return; }
            for (int j = 5; j > 0; j--) { double s = seg - j * 0.035; if (s < l.T) continue; var (p, _, ai) = Donde(s); if (!ai) continue; float z = lado * (0.42f - j * 0.05f); using (var b = new SolidBrush(Con(cu, a0 * (0.5 - j * 0.08)))) g.FillRectangle(b, p.X - z / 2 - lado * 0.2f, p.Y - lado * 0.35f - z / 2, z, z); }
            var (pp0, gi, _) = Donde(seg); double hu = va >= 0 && seg - x.L[va].T0 < 0.3 ? Math.Sin(Math.PI * (seg - x.L[va].T0) / 0.3) * 0.12 * f * em : 0; PintaCubo(g, new PointF(pp0.X, pp0.Y + (float)hu - (float)(fuera * em * 0.5)), gi, lado, cu, bo, a0 * Lim(lleva / 0.08));
        }
        static void PintaCubo(Graphics g, PointF p, float giro, float l, Color c, Color bo, double a)
        {
            var st = g.Save(); g.TranslateTransform(p.X, p.Y - l / 2); g.RotateTransform(giro % 360); float m = l / 2, u = l / 8; using (var b = new SolidBrush(Con(c, a))) g.FillRectangle(b, -m, -m, l, l); using (var pe = new Pen(Con(Color.Black, a), u)) g.DrawRectangle(pe, -m + u / 2, -m + u / 2, l - u, l - u);
            using (var b = new SolidBrush(Con(Color.Black, a))) { g.FillRectangle(b, -u * 2.4f, -u * 2.2f, u * 1.7f, u * 1.7f); g.FillRectangle(b, u * 0.7f, -u * 2.2f, u * 1.7f, u * 1.7f); g.FillRectangle(b, -u * 2.4f, u * 0.6f, u * 4.8f, u * 1.6f); } using (var b = new SolidBrush(Con(Mezcla(c, Color.White, 0.75), a))) { g.FillRectangle(b, -u * 2f, -u * 1.8f, u * 0.9f, u * 0.9f); g.FillRectangle(b, u * 1.1f, -u * 1.8f, u * 0.9f, u * 0.9f); g.FillRectangle(b, -u * 1.9f, u * 1.05f, u * 3.8f, u * 0.7f); }
            using (var pe = new Pen(Con(bo, a), Math.Max(1, u * 0.4f))) g.DrawRectangle(pe, -m, -m, l, l); g.Restore(st);
        }

        // ---------- DIÁLOGO ----------
        /// dónde está la cara en skins\vault\<skin>.jpg: centro x, centro y, lado. Una skin nueva sin su línea = el centro de la foto
        static readonly Dictionary<string, (int x, int y, int l)> Caras = new Dictionary<string, (int, int, int)> { ["Angela"] = (275, 95, 150), ["Artful"] = (195, 95, 100), ["Asha"] = (170, 20, 120), ["Averi"] = (160, 125, 190), ["Capri"] = (215, 60, 115), ["Cordero y Cabra"] = (100, 120, 135), ["Dune"] = (125, 80, 140), ["Dybbuk"] = (215, 125, 160), ["Ellie"] = (325, 48, 90), ["Enfosi"] = (60, 125, 110), ["Evil Scary"] = (228, 122, 95), ["Gran"] = (215, 95, 185), ["Guillotina"] = (205, 80, 140), ["Kalo"] = (290, 75, 110), ["Kasane Teto"] = (200, 80, 90), ["Kennyoung"] = (232, 75, 140), ["Kevin"] = (245, 115, 140), ["Lei Heng"] = (290, 60, 105), ["Malkuth"] = (315, 48, 90), ["Mathew"] = (230, 48, 95), ["Mikaela"] = (200, 125, 190), ["Nanachi"] = (325, 105, 120), ["Painter"] = (342, 72, 88), ["Pursuer"] = (225, 45, 85), ["Pyrophina y Zaratana"] = (125, 75, 120), ["Roaring Knight"] = (270, 100, 160), ["SeaDrive"] = (190, 140, 170), ["Sebastian Solace"] = (215, 100, 165), ["Shedletsky"] = (120, 68, 100), ["Silix y Pendeja"] = (312, 55, 95), ["Soft Fuzzy Man"] = (345, 68, 100), ["Static Miku"] = (212, 155, 110), ["Tetra"] = (110, 112, 105), ["Todd Howard"] = (222, 72, 130), ["Token"] = (175, 95, 120), ["Triple Baka"] = (195, 150, 140), ["Valencina"] = (285, 68, 105), ["Velvet"] = (260, 65, 115), ["Weathergirl"] = (255, 115, 145), ["Zodiac"] = (190, 65, 125) };
        Bitmap cara; string caraDe; public static string PruebaSkin;
        static string SkinPuesta => PruebaSkin ?? App.Panel?.Sk?.Nombre ?? "";
        Bitmap Cara_(int lado)
        {
            var s = SkinPuesta; if (caraDe == s + lado) return cara; caraDe = s + lado; cara?.Dispose(); cara = null; if (s == "" || lado < 4) return null;
            try
            {   // c00lgui: su foto del vault es el panel, así que va la de c00lkidd
                using (var im = G.Img(s == "c00lgui" ? @"skins\c00lgui\cielo.jpg" : @"skins\vault\" + s + ".jpg"))
                {
                    if (im == null) return null; float k = s == "c00lgui" ? 1 : im.Width / 400f; var (x, y, l) = s == "c00lgui" ? (210, 72, 128) : Caras.TryGetValue(s, out var c) ? c : ((int)(im.Width / k / 2), (int)(im.Height / k / 2), (int)(Math.Min(im.Width, im.Height) / k)); float L = Math.Min(l * k, Math.Min(im.Width, im.Height)), X = Math.Max(0, Math.Min(im.Width - L, x * k - L / 2)), Y = Math.Max(0, Math.Min(im.Height - L, y * k - L / 2));
                    cara = new Bitmap(lado, lado, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(cara)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(im, new Rectangle(0, 0, lado, lado), X, Y, L, L, GraphicsUnit.Pixel); }
                }
            }
            catch (Exception ex) { App.Log("letra cara", ex); }
            return cara;
        }
        void Dialogo(Graphics g, Letra.Linea l, int n, double seg, double lleva, double t, double op)
        {
            bool q = Quieto; var cu = Uno; float gr = Math.Max(2, (float)Math.Round(em * 0.1f)), an = Math.Min(W - em * 0.6f, em * 19), alto = em * 3.7f, x0 = e.Alinear == 0 ? em * 0.3f : e.Alinear == 2 ? W - em * 0.3f - an : (W - an) / 2, y0 = H - alto - em * 0.3f; var r = new RectangleF((int)x0, (int)y0, (int)an, (int)alto);
            void Marco(RectangleF z, double fo) { using (var b = new SolidBrush(Hex(e.ColFondo, (int)(255 * fo * op)))) g.FillRectangle(b, z); using (var ne = new SolidBrush(Con(Color.Black, op))) using (var b = new SolidBrush(Con(Hex(e.ColBorde), op))) { void Aro(float d, float w, Brush br) { g.FillRectangle(br, z.X + d + w, z.Y + d, z.Width - (d + w) * 2, w); g.FillRectangle(br, z.X + d + w, z.Bottom - d - w, z.Width - (d + w) * 2, w); g.FillRectangle(br, z.X + d, z.Y + d + w, w, z.Height - (d + w) * 2); g.FillRectangle(br, z.Right - d - w, z.Y + d + w, w, z.Height - (d + w) * 2); } Aro(0, gr, ne); Aro(gr, gr, b); } }   // esquinas mordidas, como en un juego viejo
            var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None; Marco(r, e.FondoOpaco / 100.0); float m = gr * 2 + em * 0.28f, la = alto - m * 2; var ca = Cara_((int)la); bool hay = ca != null; float tx = r.X + m;
            var x = Escribir(l, em * 0.92f, an - m * 2 - (hay ? la + em * 0.45f : 0) - em * 0.2f, 3); bool canta = !q && x.L.Any(v => seg >= v.T0 && seg < v.T1);
            if (hay) { float bo = canta ? (float)Math.Round(Math.Abs(Math.Sin(seg * 11)) * em * 0.1f * Math.Min(1.5, e.Fuerza / 100.0)) : 0; var fr = new RectangleF((int)tx, (int)(r.Y + m), (int)la, (int)la); var st = g.Save(); g.SetClip(fr, CombineMode.Intersect); ConOpaco(g, ca, fr.X, fr.Y, op); if (bo > 0) ConOpaco(g, ca, fr.X, fr.Y - bo, op); g.Restore(st); using (var p = new Pen(Con(cu, op), gr)) g.DrawRectangle(p, fr.X, fr.Y, fr.Width, fr.Height); tx += la + em * 0.45f; }
            // el nombre, en su plaquita montada en el borde
            var nom = SkinPuesta; if (nom != "") using (var fo = new Font(LetraFuentes.De(e.Fuente), em * 0.5f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap }) { float na = g.MeasureString(nom, fo, 9999, sf).Width; var z = new RectangleF((int)(r.X + em * 0.6f), (int)(r.Y - em * 0.55f), (int)(na + em * 0.8f), (int)(em * 0.92f)); using (var b = new SolidBrush(Con(Color.Black, op))) g.FillRectangle(b, z); using (var p = new Pen(Con(cu, op), Math.Max(1, gr * 0.7f))) g.DrawRectangle(p, z.X, z.Y, z.Width, z.Height); g.TextRenderingHint = TextRenderingHint.AntiAlias; using (var b = new SolidBrush(Con(cu, op))) g.DrawString(nom, fo, b, z.X + em * 0.4f, z.Y + em * 0.14f, sf); }
            g.SmoothingMode = sm; if (x.L.Count == 0) return; float ren = Math.Min(x.Em * 1.22f, (alto - m * 2) / x.Ren), yb = r.Y + alto / 2 - (x.Ren - 1) * ren / 2 + x.Em * 0.33f; int de = x.L.FindLastIndex(v => seg >= v.T0);
            // escribiéndose: cada palabra se descubre de izquierda a derecha al cantarse; la que suena va en color
            for (int i = 0; i < x.L.Count; i++)
            {
                var v = x.L[i]; if (seg < v.T0) break; double k = q ? 1 : Lim((seg - v.T0) / Math.Min(0.3, v.T1 - v.T0)); int le = Math.Max(1, v.S.Length); k = Math.Ceiling(k * le) / le; var st = g.Save(); g.TranslateTransform(tx + v.X, yb + v.Ren * ren); if (k < 1) g.SetClip(new RectangleF(-2, -x.Em * 1.3f, (v.An + 2) * (float)k, x.Em * 2), CombineMode.Intersect);
                double c = q ? 0 : i == de ? 1 - Lim((seg - v.T1) / 0.25) : 0; g.TranslateTransform(gr * 0.6f, gr * 0.6f); using (var b = new SolidBrush(Con(Color.Black, op * 0.8))) g.FillPath(b, v.P); g.TranslateTransform(-gr * 0.6f, -gr * 0.6f); using (var b = new SolidBrush(Con(Mezcla(Hex(e.Otras), cu, c), op))) g.FillPath(b, v.P); g.Restore(st);
            }
            if (seg >= x.L[x.L.Count - 1].T1) { float s = em * 0.2f, fx = r.Right - em * 0.75f, fy = r.Bottom - em * 0.6f + (q ? 0 : (int)(t * 2.5) % 2 * em * 0.09f); using (var b = new SolidBrush(Con(cu, op))) g.FillPolygon(b, new[] { new PointF(fx - s, fy - s * 0.5f), new PointF(fx + s, fy - s * 0.5f), new PointF(fx, fy + s * 0.7f) }); }
        }

        // ---------- CHAT ----------
        void Chat(Graphics g, IList<Letra.Linea> ls, int n, double seg, double lleva, double op)
        {
            bool q = Quieto; double k = q ? 1 : Suave(lleva / 0.28); float an = Math.Min(W - em, em * 17), x0 = e.Alinear == 0 ? em * 0.5f : e.Alinear == 2 ? W - em * 0.5f - an : (W - an) / 2, mx = em * 0.5f, my = em * 0.32f, abajo = H - em * 0.45f;
            for (int j = n; j >= Math.Max(0, n - 4); j--)
            {
                var x = Escribir(ls[j], em * 0.78f, an * 0.74f - mx * 2, 2, 0.28f); if (x.L.Count == 0) continue; bool yo = j % 2 == 0; float ren = x.Em * 1.18f, w = x.An + mx * 2 + (yo ? em * 0.5f : 0), h = x.Ren * ren + my * 2; if (j == n) abajo += (float)((1 - k) * (h + em * 0.22f));
                float y = abajo - h, x1 = yo ? x0 + an - w : x0; abajo = y - em * 0.22f; double a = op * (j == n ? Lim(k * 1.4) : 1) * Lim((y - em * 0.15f) / (em * 0.7f)) * (j == n ? 1 : j == n - 1 ? 0.9 : 0.72); if (a <= 0.01) { if (y < 0) break; continue; }
                var fo = yo ? Uno : Hex(e.ColFondo); var ti = fo.R * 0.3 + fo.G * 0.59 + fo.B * 0.11 > 150 ? Hex(e.ColTinta) : Color.White; var st = g.Save(); if (y + h > H - 2) g.SetClip(new RectangleF(0, 0, W, H - 4), CombineMode.Intersect);
                if (j == n && !q && k < 1) { float s = (float)(0.6 + 0.4 * Rebote(lleva / 0.28)), px = yo ? x1 + w : x1, py = y + h; s = Math.Min(s, 1.04f); g.TranslateTransform(px, py); g.ScaleTransform(s, s); g.TranslateTransform(-px, -py); }
                using (var p = new GraphicsPath(FillMode.Winding)) { Redonda(p, new RectangleF(x1, y, w, h), em * 0.95f); float px = yo ? x1 + w : x1, d = yo ? 1 : -1; var cola = new List<PointF>(new[] { new PointF(px - d * em * 0.7f, y + h), new PointF(px + d * em * 0.24f, y + h), new PointF(px, y + h - em * 0.62f), new PointF(px - d * em * 0.7f, y + h - em * 0.62f) }); if (yo) cola.Reverse(); p.AddPolygon(cola.ToArray()); if (e.Sombra > 0) { g.TranslateTransform(0, em * 0.07f); using (var b = new SolidBrush(Con(Color.Black, a * e.Sombra / 200.0))) g.FillPath(b, p); g.TranslateTransform(0, -em * 0.07f); } using (var b = new SolidBrush(Con(fo, a))) g.FillPath(b, p); }
                foreach (var v in x.L) { double c = j < n ? 1 : q ? seg >= v.T0 ? 1 : 0 : Lim((seg - v.T0) / 0.1); float sal = j == n && !q && seg > v.T0 ? (float)(Math.Sin(Math.PI * Lim((seg - v.T0) / 0.22)) * em * 0.09 * e.Fuerza / 100) : 0; var s2 = g.Save(); g.TranslateTransform(x1 + mx + v.X, y + my + v.Ren * ren + ren * 0.5f + x.Em * 0.27f - sal); using (var b = new SolidBrush(Con(ti, a * (0.3 + 0.7 * c)))) g.FillPath(b, v.P); g.Restore(s2); }
                // las dos rayitas de leído
                bool leido = j < n || seg >= x.L[x.L.Count - 1].T1; if (yo && leido) using (var p = new Pen(Con(ti, a * 0.75), Math.Max(1, em * 0.055f)) { LineJoin = LineJoin.Round }) for (int z = 0; z < 2; z++) { float cx = x1 + w - em * 0.72f + z * em * 0.15f, cy = y + h - em * 0.27f, u = em * 0.1f; g.DrawLines(p, new[] { new PointF(cx - u, cy), new PointF(cx, cy + u), new PointF(cx + u * 2, cy - u * 1.4f) }); }
                g.Restore(st);
            }
        }

        // ---------- GALAXIA ----------
        void Galaxia(Graphics g, IList<Letra.Linea> ls, int n, double dura, double seg, double lleva, double t, double op)
        {
            bool q = Quieto; float yh = -em * 1.5f, yb = H - em * 1.5f, sitio = W * 0.8f; var cu = Uno; double k = q ? 0 : Lim(lleva / Math.Max(0.3, dura));
            using (var b = new SolidBrush(Color.White)) for (int i = 0; i < 34; i++) { double br = 0.35 + 0.5 * Azar(i * 7 + 2) + (q ? 0 : 0.15 * Math.Sin(t * (0.8 + Azar(i * 7 + 5)) + i)); float s = Math.Max(1, em * (0.03f + 0.06f * (float)Azar(i * 7 + 3))); b.Color = Con(Color.White, op * Lim(br)); g.FillEllipse(b, em * 0.2f + (W - em * 0.5f) * (float)Azar(i * 7 + 1), em * 0.2f + (H - em * 0.5f) * (float)Azar(i * 7 + 4), s, s); }
            Escrita X(int i) => Escribir(ls[i], em, sitio, 2, 0.32f); double Lugar(int i) => Math.Max(1, X(i).Ren) + 0.25;
            // la frase que toca va del principio de su sitio al de la siguiente; las de antes, detrás
            double lejos = k * Lugar(n); for (int j = n; j >= Math.Max(0, n - 6); j--)
            {
                var x = X(j); if (j < n) lejos += Lugar(j); if (lejos - x.Ren > 7) break; for (int r = 0; r < x.Ren; r++)
                {
                    double d = lejos - r * 1.0; if (d > 6.5) continue; double a = op * (j == n ? 1 : 0.85) * Lim((6.2 - d) / 3.2) * (j == n && !q ? Lim(lleva / 0.25) : 1); if (a <= 0.01) continue; float xr = -x.Anchos[r] / 2;
                    PointF Pr(float px, float py) { double z = Math.Max(-0.6, d - py / (em * 1.2)); float s = (float)(1 / (1 + 0.27 * z)); return new PointF(W / 2 + px * s, yh + (yb - yh) * s); }
                    foreach (var v in x.L) if (v.Ren == r)
                    {
                        if (v.P.PointCount == 0) continue; var da = v.P.PathData; var pts = new PointF[da.Points.Length]; for (int i = 0; i < pts.Length; i++) pts[i] = Pr(xr + v.X + da.Points[i].X, da.Points[i].Y); double c = j < n ? 1 : q ? seg >= v.T0 ? 1 : 0 : Lim((seg - v.T0) / 0.15); var co = Mezcla(Hex(e.Sin), cu, c);
                        using (var p = new GraphicsPath(pts, da.Types, FillMode.Winding)) { if (e.Borde > 0 && d < 4) using (var pe = new Pen(Con(Hex(e.ColBorde), a), em * 0.16f * e.Borde / 100f * (float)(1 / (1 + 0.27 * Math.Max(0, d)))) { LineJoin = LineJoin.Round }) g.DrawPath(pe, p); using (var b = new SolidBrush(Con(co, a))) g.FillPath(b, p); }
                    }
                }
            }
        }

        // ---------- VHS ----------
        void Vhs(Graphics g, Letra.Linea l, double seg, double lleva, double fuera, double t, double op)
        {
            bool q = Quieto; double f = Math.Min(1.5, e.Fuerza / 100.0); var x = Escribir(l, em, W - em * 2.6f, 2, 0.32f); if (x.L.Count == 0 || fuera >= 1) return; float ren = x.Em * 1.25f, y0 = H / 2 - (x.Ren - 1) * ren / 2 + x.Em * 0.35f; double a = op * (q ? 1 - fuera : 1); int tic = (int)(t * 12);
            // tirón: al entrar, al irse y a ratos
            double tiron = q ? 0 : Math.Max(Math.Max(1 - lleva / 0.25, fuera), Azar((int)Math.Floor(t * 1.4) * 13 + 5) < 0.22 && t * 1.4 % 1 < 0.22 ? 0.45 : 0) * f; float corre = em * (0.055f + 0.1f * (float)Lim(tiron)); if (q) corre = em * 0.05f;
            float Xr(int r) => e.Alinear == 0 ? em * 1.3f : e.Alinear == 2 ? W - em * 1.3f - x.Anchos[r] : (W - x.Anchos[r]) / 2;
            void Letras(double al)
            {
                foreach (var v in x.L)
                {
                    double k = q ? seg >= v.T0 ? 1 : 0 : Lim((seg - v.T0) / 0.07); if (k <= 0) continue; double b0 = al * k; float X = Xr(v.Ren) + v.X, Y = y0 + v.Ren * ren; void En(float dx, float dy, Color c, double o) { var m = g.Transform; g.TranslateTransform(X + dx, Y + dy); using (var b = new SolidBrush(Con(c, b0 * o))) g.FillPath(b, v.P); g.Transform = m; }
                    if (e.Sombra > 0) En(em * 0.07f, em * 0.08f, Color.Black, e.Sombra / 100.0); En(-corre, 0, Hex(e.ColBrillo == "" ? "28F0FF" : e.ColBrillo), 0.85); En(corre, 0, Hex(e.Color2), 0.85); En(0, 0, Uno, 1);
                }
            }
            if (fuera > 0 && !q) a *= 1 - fuera * fuera; if (tiron <= 0.02) Letras(a);
            else
            {   // a tiras, cada una corrida a su lado
                float ar = Math.Max(0, y0 - x.Em * 1.3f), ab = Math.Min(H, y0 + (x.Ren - 1) * ren + x.Em * 0.6f), y = ar; int c = 0; while (y < ab) { float h = Math.Min(ab - y, em * (0.12f + 0.4f * (float)Azar(tic * 31 + c * 7))); float dx = (float)((Azar(tic * 17 + c * 11) - 0.5) * em * 1.6 * Lim(tiron)); var st = g.Save(); g.SetClip(new RectangleF(2, y, W - 6, h), CombineMode.Intersect); g.TranslateTransform(dx, 0); Letras(a); g.Restore(st); y += h; c++; }
            }
            // la raya de nieve que baja, y lo que escribe el vídeo
            float x0 = Math.Max(em * 0.4f, Enumerable.Range(0, x.Ren).Min(Xr) - em * 0.6f), x1 = Math.Min(W - em * 0.4f, Enumerable.Range(0, x.Ren).Max(r => Xr(r) + x.Anchos[r]) + em * 0.6f), arr = y0 - x.Em * 0.95f, aba = y0 + (x.Ren - 1) * ren + x.Em * 0.45f; if (x1 - x0 < em * 8) { float falta = Math.Min(em * 8, W - em) - (x1 - x0); x0 = Math.Max(em * 0.4f, x0 - falta / 2); x1 = Math.Min(W - em * 0.4f, x1 + falta / 2); }
            if (!q) { float yn = arr + (aba - arr) * (float)(t * 0.23 % 1); using (var b = new SolidBrush(Color.White)) for (int i = 0; i < 26; i++) { float w = em * (0.1f + 0.7f * (float)Azar(tic * 41 + i * 3)), xx = x0 + (x1 - x0 - w) * (float)Azar(tic * 43 + i * 5); b.Color = Con(Color.White, a * (0.25 + 0.5 * Azar(tic * 47 + i))); g.FillRectangle(b, xx, yn + em * 0.3f * (float)(Azar(tic * 53 + i * 7) - 0.5), w, Math.Max(1, em * 0.035f)); } }
            using (var fo = new Font(LetraFuentes.De("Consolas"), em * 0.44f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap }) using (var b = new SolidBrush(Con(Hex(e.Otras), a))) using (var so = new SolidBrush(Con(Color.Black, a * 0.8)))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias; void Pon(string s, float X, float Y) { g.DrawString(s, fo, so, X + em * 0.04f, Y + em * 0.04f, sf); g.DrawString(s, fo, b, X, Y, sf); } int sg = (int)(q ? l.T : seg); string ho = $"SP  {sg / 3600}:{sg / 60 % 60:00}:{sg % 60:00}"; float yt = Math.Max(em * 0.15f, arr - em * 0.55f), y2 = Math.Min(H - em * 0.7f, aba + em * 0.12f), z = em * 0.17f;
                Pon("PLAY", x0, yt); float px = x0 + g.MeasureString("PLAY", fo, 9999, sf).Width + em * 0.25f, py = yt + em * 0.24f; g.FillPolygon(b, new[] { new PointF(px, py - z), new PointF(px + z * 1.6f, py), new PointF(px, py + z) }); Pon(ho, x1 - g.MeasureString(ho, fo, 9999, sf).Width, y2);
            }
        }
    }
}
