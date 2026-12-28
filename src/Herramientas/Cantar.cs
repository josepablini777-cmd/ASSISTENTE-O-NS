// KARAOKE CON PUNTOS (28/12/2026; botón PUNTOS del karaoke, tecla P): el micro oye en qué nota cantas y la compara con la del cantante (la saca MusicaSinVoz.cs al quitar la voz: karaoke\<clave>.notas).
//   - Da igual cantarla una octava más arriba o más abajo. Se perdona hasta 0,25 s de retraso (micro y altavoces tardan). Cada momento de la canción cuenta una vez.
//   - No se graba ni se guarda nada de lo que se oye: solo la mejor puntuación de cada canción (karaoke.json). El micro solo está abierto con los puntos puestos.
//   - Pone SIN VOZ solo: con altavoces, si suena el cantante, el micro le oiría a él. Mejor con cascos.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;

namespace Exe
{
    public static class Cantar
    {
        public class Datos { public Dictionary<string, int> Mejor = new Dictionary<string, int>(); }
        static Datos d; static Datos D_ => d ??= Almacen.Leer<Datos>("karaoke.json");
        const double S = Afinador.PASO / (double)Afinador.HZ, TARDA = 0.25; static Oreja oreja; public static bool Puesto { get; private set; } public static string Dice { get; private set; } = "";
        static string de = ""; static float[] cur; static List<(double a, double b, double nota)> notas = new List<(double, double, double)>(); static byte[] hecho; static int total, frase = -1; static double bien, dado, bienF, totF; static readonly List<(double t, double n)> mia = new List<(double, double)>(); static double ultimo = -1; static string grito = ""; static int gritoT; static bool fin, record; static int finT;
        public static int Puntos => total == 0 ? 0 : (int)Math.Round(Math.Min(1, bien / total * 1.1) * 1000) * 10; public static bool Acabada => fin; public static string Grito => grito; public static int Estrellas => Puntos >= 8500 ? 5 : Puntos >= 7000 ? 4 : Puntos >= 5000 ? 3 : Puntos >= 3000 ? 2 : 1;
        // ---- el micro (hilo del sonido) ----
        static readonly float[] x = new float[Afinador.CABE]; static int llevo; static float su; static int cu; static double ahora_, vol_; static readonly object ll = new object(); public static double Nivel => vol_; static readonly double[] tres = new double[3];
        public static void Llega(short[] b, int n)
        {
            for (int i = 0; i < n; i++)
            {
                su += b[i * 2] + b[i * 2 + 1]; if (++cu < 4) continue; if (llevo == x.Length) { Array.Copy(x, Afinador.PASO, x, 0, x.Length - Afinador.PASO); llevo -= Afinador.PASO; } x[llevo++] = su / (8 * 32768f); su = 0; cu = 0; if (llevo < x.Length) continue;
                var (no, v) = Afinador.De(x, 0); if (v < 0.006) no = 0; tres[0] = tres[1]; tres[1] = tres[2]; tres[2] = no; double m = tres.Count(q => q > 0) < 2 ? 0 : Math.Max(Math.Min(tres[0], tres[1]), Math.Min(Math.Max(tres[0], tres[1]), tres[2])); if (m <= 0) m = tres.Where(q => q > 0).DefaultIfEmpty(0).Min(); if (tres.Count(q => q > 0) < 2) m = 0; lock (ll) { ahora_ = m; vol_ = Math.Max(v, vol_ * 0.8); }
            }
        }
        public static void Poner(bool si)
        {
            Dice = ""; if (!si) { Puesto = false; oreja?.Parar(); oreja = null; lock (ll) ahora_ = vol_ = 0; llevo = 0; Olvida(); return; }
            var mi = Lab.Prueba ? "" : VozViva.MicroBueno(); if (mi == null) { Dice = "No encuentro ningún micro enchufado."; return; } if (!Musica.SinVoz) { Musica.PonerSinVoz(true); if (!Musica.SinVoz) return; } Puesto = true; Olvida(); if (!Lab.Prueba) oreja = new Oreja(Llega, mi);
        }
        static void Olvida() { de = ""; cur = null; notas = new List<(double, double, double)>(); hecho = null; total = 0; frase = -1; bien = dado = bienF = totF = 0; mia.Clear(); ultimo = -1; grito = ""; fin = record = false; }
        /// a cada cuadro del karaoke. seg = segundo de la canción; n, a, b = la frase que toca y cuándo empieza y acaba
        public static void Paso(string ruta, double seg, bool suena, int n)
        {
            if (!Puesto) return; if (!Musica.SinVoz) { Poner(false); return; } if (ruta != de) { Olvida(); de = ruta; }
            if (cur == null) { if (ruta == "" || Musica.QuitandoVoz) return; var c = Afinador.Leer(Musica.NotasDe(ruta)); if (c == null) return; cur = c; notas = Afinador.Notas(c); hecho = new byte[c.Length]; total = c.Count(q => q > 0); ultimo = seg; if (total < 80) Dice = "En esta casi no hay voz: no puedo dar puntos."; return; }
            if (oreja?.Error is string er && er != "") Dice = "No puedo oír tu micro. Mira que esté enchufado y que Windows deje usarlo."; else if (Dice.StartsWith("No puedo oír")) Dice = "";
            if (!suena) { ultimo = seg; return; } if (seg < ultimo - 0.3 || seg > ultimo + 1) { mia.Clear(); ultimo = seg; } if (seg < 1 && fin) { var r = de; Olvida(); de = r; return; } double yo; lock (ll) yo = ahora_; if (yo > 0) mia.Add((seg, yo)); if (mia.Count > 400) mia.RemoveRange(0, 200);
            for (int i = Math.Max(0, (int)((ultimo - TARDA) / S)); i < cur.Length && i * S < seg - TARDA; i++)
            {
                if (hecho[i] != 0 || cur[i] <= 0) continue; hecho[i] = 1; dado++; totF++; double t = i * S, dif = 99; bool canta = false; foreach (var (mt, mn) in mia) if (mt >= t - 0.05 && mt <= t + TARDA) { canta = true; double q = Math.Abs(mn - cur[i]) % 12; dif = Math.Min(dif, Math.Min(q, 12 - q)); }
                double g = dif <= 1.1 ? 1 : dif <= 2.1 ? 0.6 : canta ? 0.2 : 0; if (g >= 0.6) hecho[i] = 2; bien += g; bienF += g;
            }
            ultimo = seg; if (n != frase) { if (totF >= 14) { double r = bienF / totF; grito = r > 0.85 ? "¡PERFECTO!" : r > 0.68 ? "¡MUY BIEN!" : r > 0.48 ? "BIEN" : r > 0.2 ? "CASI" : ""; gritoT = App.Ahora; bienF = totF = 0; } frase = n; }
            if (!fin && total >= 80 && dado > total * 0.6 && !notas.Any(q => q.b > seg - 0.6)) { fin = true; finT = App.Ahora; var k = Musica.KarClave(ruta); D_.Mejor.TryGetValue(k, out int m); record = Puntos > m; if (record) { D_.Mejor[k] = Puntos; Almacen.Guardar("karaoke.json", D_); } }
        }
        public static int MejorDe(string ruta) { try { return D_.Mejor.TryGetValue(Musica.KarClave(ruta), out int m) ? m : 0; } catch { return 0; } }

        // ---- dibujo (en las medidas del karaoke: 1080 de alto) ----
        public static void Pintar(Graphics g, RectangleF z, double seg, Color ac, Font f, Font chica)
        {
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(b, z); if (cur == null) { using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(Dice != "" ? Dice : "Cuando esté sin voz salen aquí las notas. Mejor con cascos: por los altavoces, el micro oye la canción.", chica, Brushes.White, z, sf); return; }
            const double VE = 7, ANT = 2; double t0 = seg - ANT, t1 = t0 + VE; float X(double t) => z.X + (float)((t - t0) / VE * z.Width); var ve = notas.Where(q => q.b > t0 && q.a < t1).ToList(); double lo = ve.Count > 0 ? ve.Min(q => q.nota) - 3 : 55, hi = ve.Count > 0 ? ve.Max(q => q.nota) + 3 : 67; if (hi - lo < 12) { double m = (hi + lo) / 2; lo = m - 6; hi = m + 6; } vLo += (lo - vLo) * (vLo == 0 ? 1 : 0.08); vHi += (hi - vHi) * (vHi == 0 ? 1 : 0.08); float Y(double n) => z.Bottom - 12 - (float)(Math.Max(0, Math.Min(1, (n - vLo) / (vHi - vLo))) * (z.Height - 24));
            var antes = g.Save(); g.SetClip(z, CombineMode.Intersect); using (var pe = new Pen(Color.FromArgb(120, 255, 255, 255), 3)) g.DrawLine(pe, X(seg), z.Y, X(seg), z.Bottom);
            using (var flo = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) using (var si = new SolidBrush(ac)) foreach (var (a, b, no) in ve)
                {
                    float y = Y(no) - 7; g.FillRectangle(flo, X(a), y, Math.Max(5, X(b) - X(a) - 3), 14); int i0 = (int)(a / S), i1 = Math.Min(hecho.Length, (int)(b / S)); for (int i = i0; i < i1;) { if (hecho[i] != 2) { i++; continue; } int j = i; while (j < i1 && hecho[j] == 2) j++; g.FillRectangle(si, X(i * S), y, X(j * S) - X(i * S) + 1, 14); i = j; }
                }
            // tu voz, llevada a la octava del cantante
            PointF? ant = null; double antT = 0; using (var pe = new Pen(Color.FromArgb(235, 255, 235, 120), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) foreach (var (mt, mn) in mia) { if (mt < t0) continue; double r = Cerca(mt, notas); double q = mn; if (r > 0) { while (q - r > 6) q -= 12; while (r - q > 6) q += 12; } var p = new PointF(X(mt), Y(q)); if (ant is PointF o && mt - antT < 0.15 && Math.Abs(o.Y - p.Y) < 60) g.DrawLine(pe, o, p); ant = p; antT = mt; }
            if (ant is PointF u && seg - antT < 0.2) g.FillEllipse(Brushes.White, u.X - 8, u.Y - 8, 16, 16); g.Restore(antes);
            using (var sf = new StringFormat { Alignment = StringAlignment.Far }) { g.DrawString(Miles(Puntos), f, Brushes.White, new RectangleF(z.Right - 400, z.Y - 62, 400, 60), sf); if (grito != "" && unchecked(App.Ahora - gritoT) < 1800) using (var b = new SolidBrush(ac)) g.DrawString(grito, f, b, z.X, z.Y - 62); }
            if (Nivel < 0.002 && !Lab.Prueba && seg > 8) g.DrawString("No te oigo. ¿Está el micro en silencio?", chica, Brushes.White, z.X + 14, z.Y + 10);
        }
        static double vLo, vHi; static double Cerca(double t, List<(double a, double b, double nota)> l) { double m = 99, r = 0; foreach (var (a, b, no) in l) { double q = t < a ? a - t : t > b ? t - b : 0; if (q < m) { m = q; r = no; } } return r; }
        static string Miles(int n) => n.ToString("#,0", new System.Globalization.CultureInfo("es-ES"));
        /// el resultado, encima de todo durante unos segundos
        public static bool PintarFin(Graphics g, float vw, float vh, Color ac)
        {
            if (!fin || unchecked(App.Ahora - finT) > 14000) return false; double e = App.Aj.Epilepsia ? 1 : Math.Min(1, unchecked(App.Ahora - finT) / 900.0); using (var b = new SolidBrush(Color.FromArgb((int)(190 * e), 0, 0, 0))) g.FillRectangle(b, 0, 0, vw, vh); int es = Estrellas; float cy = vh * 0.36f, paso = 150, x0 = vw / 2 - paso * 2;
            for (int i = 0; i < 5; i++) { double q = App.Aj.Epilepsia ? 1 : Math.Max(0, Math.Min(1, (unchecked(App.Ahora - finT) - 500 - i * 260) / 260.0)); using (var p = Estrella(x0 + i * paso, cy, 58)) { using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillPath(b, p); if (i < es && q > 0) using (var p2 = Estrella(x0 + i * paso, cy, (float)(58 * (q < 0.7 ? q / 0.7 * 1.2 : 1.2 - (q - 0.7) / 0.3 * 0.2)))) using (var b = new SolidBrush(ac)) g.FillPath(b, p2); } }
            using (var f = new Font("Arial Black", 120, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 38, FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center }) { g.DrawString(Miles((int)(Puntos * e / 10) * 10), f, Brushes.White, new RectangleF(0, cy + 90, vw, 180), sf); g.DrawString(record ? "¡TU MEJOR PUNTUACIÓN!" : "Tu mejor: " + Miles(MejorDe(de)), f2, Brushes.White, new RectangleF(0, cy + 280, vw, 60), sf); } return true;
        }
        static GraphicsPath Estrella(float x, float y, float r) { var p = new GraphicsPath(); p.AddPolygon(Enumerable.Range(0, 10).Select(i => { double a = -Math.PI / 2 + i * Math.PI / 5, q = i % 2 == 0 ? r : r * 0.45; return new PointF(x + (float)(Math.Cos(a) * q), y + (float)(Math.Sin(a) * q)); }).ToArray()); return p; }
        /// para las pruebas: cantar esa nota
        public static void PruebaNota(double n) { lock (ll) ahora_ = n; }
    }
}
