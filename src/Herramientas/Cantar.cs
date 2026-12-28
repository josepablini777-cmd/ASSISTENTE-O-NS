// KARAOKE CON PUNTOS (28/12/2026; botón PUNTOS del karaoke, tecla P): el micro oye en qué nota cantas y la compara con la del cantante (la saca MusicaSinVoz.cs al quitar la voz: karaoke\<clave>.notas).
//   - Da igual cantarla una octava más arriba o más abajo. Se perdona hasta 0,25 s de retraso (micro y altavoces tardan). Cada momento de la canción cuenta una vez; las notas DORADAS (las más largas) valen el doble.
//   - De dos (tecla D): POR TURNOS con el mismo micro (dos frases cada uno, cada cual con su color) o con 2 MICROS a la vez, si hay dos enchufados.
//   - Vale sin cascos: Nucleo\Eco.cs le resta al micro lo que suena por los altavoces. Pone SIN VOZ solo, para que el cantante no te haga los puntos.
//   - No se graba ni se guarda nada de lo que se oye: solo la mejor puntuación de cada canción cantando solo (karaoke.json). El micro solo está abierto con los puntos puestos.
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
        const double S = Afinador.PASO / (double)Afinador.HZ, TARDA = 0.25; public static bool Puesto { get; private set; } public static string Dice { get; private set; } = "";
        public enum Modos { Solo, Turnos, Micros } public static Modos Modo { get; private set; } static bool Dos => Modo != Modos.Solo; public static string PruebaOtro;

        // ---- cada uno que canta: su micro y sus puntos ----
        class Cantante
        {
            Oreja oreja; EcoVivo eco; readonly float[] x = new float[Afinador.CABE]; int llevo; float su; int cu; float[] tr = new float[0]; readonly double[] tres = new double[3]; readonly object ll = new object(); double nota_, vol_;
            public double Nota { get { lock (ll) return nota_; } set { lock (ll) nota_ = value; } } public double Vol => vol_; public string Error => oreja?.Error ?? ""; public double Tarde => eco != null ? EcoVivo.TARDA : 0;
            public void Abrir(string mi) { eco = new EcoVivo(Oye); Oreja o = null; o = new Oreja((b, n) => Llega(b, n, o?.Hora ?? 0), mi); oreja = o; } public void Cerrar() { oreja?.Parar(); oreja = null; eco?.Parar(); eco = null; lock (ll) nota_ = vol_ = 0; llevo = 0; }
            /// 48 kHz estéreo → 12 kHz mono, sin lo de los altavoces
            public void Llega(short[] b, int n, long qpc)
            {
                if (tr.Length < n / 4 + 1) tr = new float[n / 4 + 1]; int m = 0; for (int i = 0; i < n; i++) { su += b[i * 2] + b[i * 2 + 1]; if (++cu < 4) continue; tr[m++] = su / (8 * 32768f); su = 0; cu = 0; } var e = eco; if (m == 0) return; if (e != null && qpc > 0) e.Llega(tr, m, qpc); else Oye(tr, m);
            }
            void Oye(float[] b, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    if (llevo == x.Length) { Array.Copy(x, Afinador.PASO, x, 0, x.Length - Afinador.PASO); llevo -= Afinador.PASO; } x[llevo++] = b[i]; if (llevo < x.Length) continue;
                    var (no, v) = Afinador.De(x, 0); if (v < 0.006) no = 0; tres[0] = tres[1]; tres[1] = tres[2]; tres[2] = no; double m = tres.Count(q => q > 0) < 2 ? 0 : Math.Max(Math.Min(tres[0], tres[1]), Math.Min(Math.Max(tres[0], tres[1]), tres[2])); if (m <= 0 && tres.Count(q => q > 0) >= 2) m = tres.Where(q => q > 0).Min(); lock (ll) { nota_ = m; vol_ = Math.Max(v, vol_ * 0.8); }
                }
            }
            public readonly List<(double t, double n)> Mia = new List<(double, double)>(); public byte[] Hecho; public double Bien, BienF, TotF; public int Total; public string Grito = ""; public int GritoT;
            public void Olvida() { Mia.Clear(); Hecho = null; Bien = BienF = TotF = 0; Total = 0; Grito = ""; }
            public int Puntos => Total == 0 ? 0 : (int)Math.Round(Math.Min(1, Bien / Total * 1.1) * 1000) * 10;
        }
        static readonly Cantante uno = new Cantante(), dos = new Cantante(); static Cantante De(int i) => i == 0 ? uno : dos;
        static string de = ""; static float[] cur; static byte[] peso, turno; static List<(double a, double b, double nota)> notas = new List<(double, double, double)>(); static readonly HashSet<int> oro = new HashSet<int>(); static int total, frase = -1; static double dado, ultimo = -1; static bool fin, record; static int finT; static string cortado = "-";
        public static int Puntos => uno.Puntos; public static int Puntos2 => dos.Puntos; public static bool Acabada => fin; public static string Grito => uno.Grito; public static int Estrellas => EstrellasDe(Puntos); static int EstrellasDe(int p) => p >= 8500 ? 5 : p >= 7000 ? 4 : p >= 5000 ? 3 : p >= 3000 ? 2 : 1; public static double Nivel => uno.Vol; public static int Doradas => oro.Count;
        public static void Llega(short[] b, int n) => uno.Llega(b, n, 0);

        public static void Poner(bool si)
        {
            Dice = ""; if (!si) { Puesto = false; uno.Cerrar(); dos.Cerrar(); Olvida(); return; }
            var mi = Lab.Prueba ? "" : VozViva.MicroBueno(); if (mi == null) { Dice = "No encuentro ningún micro enchufado."; return; } if (!Musica.SinVoz) { Musica.PonerSinVoz(true); if (!Musica.SinVoz) return; } Puesto = true; Olvida(); if (Modo == Modos.Micros && Otro(mi) == null) Modo = Modos.Turnos; if (Lab.Prueba) return; uno.Abrir(mi); if (Modo == Modos.Micros) dos.Abrir(Otro(mi));
        }
        static string Otro(string mi) => Lab.Prueba ? PruebaOtro : VozViva.OtroMicro(mi);
        /// solo → por turnos → dos micros (si los hay) → solo. Se empieza a contar otra vez
        public static void OtroMicroYa() { if (!Puesto || Lab.Prueba) return; uno.Cerrar(); dos.Cerrar(); Poner(true); }
        public static void Cambiar() { if (!Puesto) return; Modo = Modo == Modos.Solo ? Modos.Turnos : Modo == Modos.Turnos && Otro(Lab.Prueba ? "" : VozViva.MicroBueno()) != null ? Modos.Micros : Modos.Solo; uno.Cerrar(); dos.Cerrar(); Poner(true); }
        static void Olvida() { de = ""; cur = null; notas = new List<(double, double, double)>(); oro.Clear(); total = 0; frase = -1; dado = 0; ultimo = -1; fin = record = false; cortado = "-"; uno.Olvida(); dos.Olvida(); }

        /// de quién es cada momento. cortes = cuándo empieza cada frase; sin letra, 10 segundos cada uno
        static void Reparte(double[] cortes)
        {
            var q = Modo + "|" + cortes.Length + "|" + (cortes.Length > 0 ? cortes[0].ToString("0.0") + cortes[cortes.Length - 1].ToString("0.0") : ""); if (q == cortado) return; cortado = q; int t1 = 0, t2 = 0; for (int i = 0; i < cur.Length; i++) { turno[i] = (byte)(Modo == Modos.Turnos ? DeQuien(i * S + 0.1, cortes) : 0); if (cur[i] <= 0) continue; if (turno[i] == 0) t1 += peso[i]; else t2 += peso[i]; } uno.Total = Modo == Modos.Micros ? total : t1; dos.Total = Modo == Modos.Micros ? total : t2; quien = cortes;
        }
        static double[] quien = new double[0]; static int DeQuien(double t, double[] c) { if (c.Length < 2) return (int)(t / 10) % 2; int n = Array.BinarySearch(c, t); if (n < 0) n = Math.Max(0, ~n - 1); return (c.Length < 6 ? n : n / 2) % 2; }
        /// el color de quien canta en ese segundo (por turnos); si no, el de siempre
        public static Color ColorDe(double t, Color ac) => Puesto && Modo == Modos.Turnos && DeQuien(t + 0.1, quien) == 1 ? Color2(ac) : ac; public static bool PorTurnos => Puesto && Modo == Modos.Turnos;
        static Color Color2(Color ac) { float h = ac.GetHue(); return ac.GetSaturation() > 0.15f && (h < 70 || h > 300) ? Color.FromArgb(110, 205, 255) : Color.FromArgb(255, 165, 95); }

        /// a cada cuadro del karaoke. seg = segundo de la canción; n = la frase que toca; cortes = cuándo empieza cada frase
        public static void Paso(string ruta, double seg, bool suena, int n, double[] cortes = null)
        {
            if (!Puesto) return; if (!Musica.SinVoz) { Poner(false); return; } if (ruta != de) { Olvida(); de = ruta; }
            if (cur == null) { if (ruta == "" || Musica.QuitandoVoz) return; var c = Afinador.Leer(Musica.NotasDe(ruta)); if (c == null) return; Pon(c); ultimo = seg; if (c.Count(q => q > 0) < 80) Dice = "En esta casi no hay voz: no puedo dar puntos."; return; } Reparte(cortes ?? new double[0]);
            var er = uno.Error != "" ? uno.Error : dos.Error; if (er != "") Dice = "No puedo oír " + (uno.Error != "" ? "tu" : "el segundo") + " micro. Mira que esté enchufado y que Windows deje usarlo."; else if (Dice.StartsWith("No puedo oír")) Dice = "";
            if (!suena) { ultimo = seg; return; } if (seg < ultimo - 0.3 || seg > ultimo + 1) { uno.Mia.Clear(); dos.Mia.Clear(); ultimo = seg; } if (seg < 1 && fin) { var r = de; Olvida(); de = r; return; }
            double a = uno.Nota, b = Modo == Modos.Micros ? dos.Nota : 0; if (a > 0 && b > 0 && Math.Abs(a - b) < 0.6) { if (uno.Vol < dos.Vol * 0.35) a = 0; else if (dos.Vol < uno.Vol * 0.35) b = 0; }   // al que calla le llega la voz del otro
            foreach (var (c, yo) in new[] { (uno, a), (dos, b) }) { if (yo > 0) c.Mia.Add((seg - c.Tarde, yo)); if (c.Mia.Count > 400) c.Mia.RemoveRange(0, 200); }
            for (int i = Math.Max(0, (int)((ultimo - TARDA) / S)); i < cur.Length && i * S < seg - TARDA; i++)
            {
                if (cur[i] <= 0) continue; if (Modo == Modos.Micros) { if (Cuenta(uno, uno, i)) dado++; Cuenta(dos, dos, i); } else if (Cuenta(uno, De(turno[i]), i)) dado++;
            }
            ultimo = seg; if (n != frase) { foreach (var c in new[] { uno, dos }) { if (c.TotF >= 14) { double r = c.BienF / c.TotF; c.Grito = r > 0.85 ? "¡PERFECTO!" : r > 0.68 ? "¡MUY BIEN!" : r > 0.48 ? "BIEN" : r > 0.2 ? "CASI" : ""; c.GritoT = App.Ahora; } c.BienF = c.TotF = 0; } frase = n; }
            if (!fin && cur.Count(q => q > 0) is int hay && hay >= 80 && dado > hay * 0.6 && !notas.Any(q => q.b > seg - 0.6)) { fin = true; finT = App.Ahora; if (Dos) return; var k = Musica.KarClave(ruta); D_.Mejor.TryGetValue(k, out int m); record = Puntos > m; if (record) { D_.Mejor[k] = Puntos; Almacen.Guardar("karaoke.json", D_); } }
        }
        static bool Cuenta(Cantante oye, Cantante gana, int i)
        {
            if (gana.Hecho[i] != 0) return false; gana.Hecho[i] = 1; int p = peso[i]; gana.TotF += p; double t = i * S, dif = 99; bool canta = false; foreach (var (mt, mn) in oye.Mia) if (mt >= t - 0.05 && mt <= t + TARDA) { canta = true; double q = Math.Abs(mn - cur[i]) % 12; dif = Math.Min(dif, Math.Min(q, 12 - q)); }
            double g = dif <= 1.1 ? 1 : dif <= 2.1 ? 0.6 : canta ? 0.2 : 0; if (g >= 0.6) gana.Hecho[i] = 2; gana.Bien += g * p; gana.BienF += g * p; return true;
        }
        static void Pon(float[] c)
        {
            cur = c; notas = Afinador.Notas(c); peso = c.Select(q => (byte)(q > 0 ? 1 : 0)).ToArray(); turno = new byte[c.Length]; uno.Hecho = new byte[c.Length]; dos.Hecho = new byte[c.Length]; oro.Clear();
            // doradas: de las largas, repartidas por la canción
            foreach (var i in Enumerable.Range(0, notas.Count).Where(i => notas[i].b - notas[i].a >= 0.45).OrderByDescending(i => notas[i].b - notas[i].a)) { if (oro.Count >= Math.Max(2, notas.Count / 11)) break; if (oro.Any(j => Math.Abs(notas[j].a - notas[i].a) < 5)) continue; oro.Add(i); for (int k = (int)(notas[i].a / S); k < Math.Min(c.Length, (int)(notas[i].b / S) + 1); k++) if (peso[k] == 1) peso[k] = 2; }
            total = peso.Sum(q => q); cortado = "-";
        }
        public static int MejorDe(string ruta) { try { return D_.Mejor.TryGetValue(Musica.KarClave(ruta), out int m) ? m : 0; } catch { return 0; } }

        // ---- dibujo (en las medidas del karaoke: 1080 de alto) ----
        static readonly Color ORO = Color.FromArgb(255, 210, 75);
        public static void Pintar(Graphics g, RectangleF z, double seg, Color ac, Font f, Font chica)
        {
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(b, z); if (cur == null) { using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(Dice != "" ? Dice : "Cuando esté sin voz salen aquí las notas. Las doradas valen el doble.", chica, Brushes.White, z, sf); return; }
            const double VE = 7, ANT = 2; double t0 = seg - ANT, t1 = t0 + VE; float X(double t) => z.X + (float)((t - t0) / VE * z.Width); var ve = Enumerable.Range(0, notas.Count).Where(i => notas[i].b > t0 && notas[i].a < t1).ToList(); double lo = ve.Count > 0 ? ve.Min(i => notas[i].nota) - 3 : 55, hi = ve.Count > 0 ? ve.Max(i => notas[i].nota) + 3 : 67; if (hi - lo < 12) { double m = (hi + lo) / 2; lo = m - 6; hi = m + 6; } vLo += (lo - vLo) * (vLo == 0 ? 1 : 0.08); vHi += (hi - vHi) * (vHi == 0 ? 1 : 0.08); float Y(double n) => z.Bottom - 12 - (float)(Math.Max(0, Math.Min(1, (n - vLo) / (vHi - vLo))) * (z.Height - 24));
            var ac2 = Color2(ac); var antes = g.Save(); g.SetClip(z, CombineMode.Intersect); using (var pe = new Pen(Color.FromArgb(120, 255, 255, 255), 3)) g.DrawLine(pe, X(seg), z.Y, X(seg), z.Bottom);
            foreach (var k in ve)
            {
                var (a, b, no) = notas[k]; bool de2 = Modo == Modos.Turnos && turno[Math.Min(turno.Length - 1, (int)((a + b) / 2 / S))] == 1, or = oro.Contains(k); float y = Y(no) - 7, an = Math.Max(5, X(b) - X(a) - 3); if (or) { using (var ha = new SolidBrush(Color.FromArgb(55, ORO))) g.FillRectangle(ha, X(a) - 5, y - 5, an + 10, 24); } using (var flo = new SolidBrush(or ? Color.FromArgb(150, ORO) : Modo == Modos.Turnos ? Color.FromArgb(120, Mezcla(de2 ? ac2 : ac)) : Color.FromArgb(90, 255, 255, 255))) g.FillRectangle(flo, X(a), y, an, 14);
                if (Modo == Modos.Micros) { Llena(uno, ac, y, 7); Llena(dos, ac2, y + 7, 7); } else Llena(De(de2 ? 1 : 0), or ? ORO : de2 ? ac2 : ac, y, 14); if (or) using (var p = Estrella(X(a) + 1, y + 7, 13)) using (var bl = new SolidBrush(Color.FromArgb(255, 246, 205))) g.FillPath(bl, p);
                void Llena(Cantante c, Color co, float yy, float al) { using (var si = new SolidBrush(co)) { int i0 = (int)(a / S), i1 = Math.Min(c.Hecho.Length, (int)(b / S)); for (int i = i0; i < i1;) { if (c.Hecho[i] != 2) { i++; continue; } int j = i; while (j < i1 && c.Hecho[j] == 2) j++; g.FillRectangle(si, X(i * S), yy, X(j * S) - X(i * S) + 1, al); i = j; } } }
            }
            Linea(uno, Modo == Modos.Micros ? Mezcla(ac) : Color.FromArgb(255, 235, 120)); if (Modo == Modos.Micros) Linea(dos, Mezcla(ac2)); g.Restore(antes);
            // la voz de cada uno, llevada a la octava del cantante
            void Linea(Cantante c, Color co)
            {
                PointF? ant = null; double antT = 0; using (var pe = new Pen(Color.FromArgb(235, co), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) foreach (var (mt, mn) in c.Mia) { if (mt < t0) continue; double r = Cerca(mt, notas); double q = mn; if (r > 0) { while (q - r > 6) q -= 12; while (r - q > 6) q += 12; } var p = new PointF(X(mt), Y(q)); if (ant is PointF o && mt - antT < 0.15 && Math.Abs(o.Y - p.Y) < 60) g.DrawLine(pe, o, p); ant = p; antT = mt; }
                if (ant is PointF u && seg - antT < 0.2) g.FillEllipse(Brushes.White, u.X - 8, u.Y - 8, 16, 16);
            }
            using (var sf = new StringFormat { Alignment = StringAlignment.Far })
            {
                if (!Dos) { g.DrawString(Miles(Puntos), f, Brushes.White, new RectangleF(z.Right - 400, z.Y - 62, 400, 60), sf); Grita(uno, ac, z.X); }
                else { using (var b1 = new SolidBrush(Mezcla(ac))) using (var b2 = new SolidBrush(Mezcla(ac2))) { g.DrawString("1   " + Miles(uno.Puntos), f, b1, z.X, z.Y - 62); g.DrawString(Miles(dos.Puntos) + "   2", f, b2, new RectangleF(z.Right - 400, z.Y - 62, 400, 60), sf); } using (var sc = new StringFormat { Alignment = StringAlignment.Center }) { var c = unchecked(uno.GritoT - dos.GritoT) >= 0 ? uno : dos; if (c.Grito != "" && unchecked(App.Ahora - c.GritoT) < 1800) using (var b = new SolidBrush(c == uno ? ac : ac2)) g.DrawString(c.Grito, f, b, new RectangleF(z.X, z.Y - 62, z.Width, 60), sc); } }
            }
            void Grita(Cantante c, Color co, float gx) { if (c.Grito != "" && unchecked(App.Ahora - c.GritoT) < 1800) using (var b = new SolidBrush(co)) g.DrawString(c.Grito, f, b, gx, z.Y - 62); }
            if (Nivel < 0.002 && !Lab.Prueba && seg > 8) g.DrawString("No te oigo. ¿Está el micro en silencio?", chica, Brushes.White, z.X + 14, z.Y + 10);
        }
        static Color Mezcla(Color c) => Color.FromArgb((c.R * 2 + 255) / 3, (c.G * 2 + 255) / 3, (c.B * 2 + 255) / 3);
        static double vLo, vHi; static double Cerca(double t, List<(double a, double b, double nota)> l) { double m = 99, r = 0; foreach (var (a, b, no) in l) { double q = t < a ? a - t : t > b ? t - b : 0; if (q < m) { m = q; r = no; } } return r; }
        static string Miles(int n) => n.ToString("#,0", new System.Globalization.CultureInfo("es-ES"));
        /// el resultado, encima de todo durante unos segundos
        public static bool PintarFin(Graphics g, float vw, float vh, Color ac)
        {
            if (!fin || unchecked(App.Ahora - finT) > 14000) return false; double e = App.Aj.Epilepsia ? 1 : Math.Min(1, unchecked(App.Ahora - finT) / 900.0); using (var b = new SolidBrush(Color.FromArgb((int)(222 * e), 0, 0, 0))) g.FillRectangle(b, 0, 0, vw, vh); float cy = vh * 0.36f; bool pie = vh > vw; float mal = pie ? 0.62f : 1;
            using (var f = new Font("Arial Black", 120 * mal, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 38, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f3 = new Font("Arial Black", 64, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                if (!Dos) { Estrellas_(vw / 2, 1, Puntos, ac); g.DrawString(Miles((int)(Puntos * e / 10) * 10), f, Brushes.White, new RectangleF(0, cy + 90, vw, 180), sf); g.DrawString(record ? "¡TU MEJOR PUNTUACIÓN!" : "Tu mejor: " + Miles(MejorDe(de)), f2, Brushes.White, new RectangleF(0, cy + 280, vw, 60), sf); return true; }
                var ac2 = Color2(ac); int p1 = uno.Puntos, p2 = dos.Puntos; foreach (var (c, co, x, nom) in new[] { (uno, ac, vw * 0.27f, "1"), (dos, ac2, vw * 0.73f, "2") }) { Estrellas_(x, pie ? 0.5f : 0.6f, c.Puntos, co); using (var b = new SolidBrush(Mezcla(co))) { g.DrawString(nom, f3, b, new RectangleF(x - 200, cy - 170, 400, 90), sf); g.DrawString(Miles((int)(c.Puntos * e / 10) * 10), f, b, new RectangleF(x - vw * 0.25f, cy + 60, vw * 0.5f, 180), sf); } }
                if (e >= 1) using (var b = new SolidBrush(Math.Abs(p1 - p2) < 100 ? Color.White : Mezcla(p1 > p2 ? ac : ac2))) g.DrawString(Math.Abs(p1 - p2) < 100 ? "¡EMPATE!" : "¡GANA EL " + (p1 > p2 ? 1 : 2) + "!", f3, b, new RectangleF(0, cy + 260, vw, 100), sf); return true;
            }
            void Estrellas_(float cx, float k, int pts, Color co)
            {
                int es = EstrellasDe(pts); float paso = 150 * k; for (int i = 0; i < 5; i++) { double q = App.Aj.Epilepsia ? 1 : Math.Max(0, Math.Min(1, (unchecked(App.Ahora - finT) - 500 - i * 260) / 260.0)); float ex = cx + (i - 2) * paso; using (var p = Estrella(ex, cy, 58 * k)) { using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillPath(b, p); if (i < es && q > 0) using (var p2 = Estrella(ex, cy, (float)(58 * k * (q < 0.7 ? q / 0.7 * 1.2 : 1.2 - (q - 0.7) / 0.3 * 0.2)))) using (var b = new SolidBrush(co)) g.FillPath(b, p2); } }
            }
        }
        static GraphicsPath Estrella(float x, float y, float r) { var p = new GraphicsPath(); p.AddPolygon(Enumerable.Range(0, 10).Select(i => { double a = -Math.PI / 2 + i * Math.PI / 5, q = i % 2 == 0 ? r : r * 0.45; return new PointF(x + (float)(Math.Cos(a) * q), y + (float)(Math.Sin(a) * q)); }).ToArray()); return p; }
        /// para las pruebas: cantar esa nota (n2 = el segundo)
        public static void PruebaNota(double n, double n2 = 0) { uno.Nota = n; dos.Nota = n2; } public static double PruebaOye => uno.Nota;
    }
}
