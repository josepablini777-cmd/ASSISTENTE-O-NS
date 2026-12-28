// =====================================================================
//  LAS VOCES EN DIRECTO (27/12/2026): los mismos pasos que el cambiador de voz del editor, hechos muestra a muestra. Los lee de editor\voces.js (una sola lista para los dos: una voz nueva allí sale también aquí).
//  El tono va aparte (PonerTono): busca el tono de la voz y la rehace trocito a trocito (PSOLA), así cambia el tono sin cambiar la garganta; f = cuánto cambia la garganta (sin f = k, como una cinta acelerada). Retrasa 43 ms.
//  Todo en mono y a 48 kHz. Se llama desde el hilo del sonido: nada de reservar memoria ni esperar.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Exe
{
    public static class VozLista
    {
        public class Voz { public string Id, Nombre, Cat; public object[] Pasos; }
        static List<Voz> l; public static readonly (string id, string n)[] Cats = { ("personas", "PERSONAS"), ("tono", "TONO"), ("monstruos", "MONSTRUOS"), ("robots", "ROBOTS"), ("aparatos", "APARATOS"), ("lugares", "LUGARES"), ("raros", "RAROS") };
        public static List<Voz> Todas => l ??= Leer(); public static Voz De(string id) => Todas.FirstOrDefault(v => v.Id == id) ?? VozMias.De(id);
        static List<Voz> Leer() { try { return Regex.Matches(File.ReadAllText(App.Ruta("editor\\voces.js"), Encoding.UTF8), @"^\s*V\('(\w+)', '([^']+)', '[^']+', '(\w+)', (\[.*\])\),", RegexOptions.Multiline).Cast<Match>().Select(m => new Voz { Id = m.Groups[1].Value, Nombre = m.Groups[2].Value, Cat = m.Groups[3].Value, Pasos = D.Arr(Web.Js.DeserializeObject(m.Groups[4].Value.Replace('\'', '"'))) }).ToList(); } catch (Exception ex) { App.Log("voces", ex); return new List<Voz>(); } }
    }
    public class VozEfectos
    {
        const double SR = 48000; interface IPaso { void Va(float[] x, int n); } readonly List<IPaso> pasos = new List<IPaso>(); public bool HayTono { get; private set; }
        /// semis = tono extra, en semitonos (se junta con el de la voz)
        public VozEfectos(VozLista.Voz v, double semis = 0)
        {
            double k = Math.Pow(2, semis / 12); var l = (v?.Pasos ?? new object[0]).Select(D.Arr).ToList(); if (Math.Abs(k - 1) > 1e-4) { var t = l.FirstOrDefault(p => D.Str(p[0]) == "tono"); if (t == null) l.Insert(0, new object[] { "tono", k, 1.0 }); else { var t2 = (object[])t.Clone(); t2[1] = D.Num(t[1]) * k; l[l.IndexOf(t)] = t2; } }
            foreach (var p in l) { double N(int i, double d = 0) => p.Length > i ? D.Num(p[i]) : d; switch (D.Str(p[0])) { case "tono": { double q = Math.Min(3, Math.Max(0.35, N(1))); pasos.Add(new Tono(q, p.Length > 2 ? N(2) : q, N(3))); HayTono = true; break; } case "hp": case "lp": case "bp": case "pico": case "graves": case "agudos": { var t = D.Str(p[0]); pasos.Add(new Filtro(t, N(1), t == "bp" || t == "pico" ? N(2, 0.7071) : 0.7071, t == "pico" ? N(3) : t == "graves" || t == "agudos" ? N(2) : 0)); break; } case "susurro": pasos.Add(new Susurro(N(1))); break; case "gan": pasos.Add(new Gana(N(1))); break; case "dist": pasos.Add(new Dist(N(1))); break; case "bits": pasos.Add(new Bits(N(1), (int)N(2))); break; case "ruido": pasos.Add(new Ruido(N(1))); break; case "anillo": pasos.Add(new Ola(N(1), 1 - N(2), N(2))); break; case "tremolo": pasos.Add(new Ola(N(1), 1 - N(2) / 2, -N(2) / 2)); break; case "vibrato": pasos.Add(new Retrasos(0, 1, new[] { (0.0, 1.0, N(1), N(2)) })); break; case "eco": pasos.Add(new Retrasos(N(1), N(2), D.Arr(p[3]).Select(D.Arr).Select(e => (D.Num(e[0]), D.Num(e[1]), 0.0, 0.0)).ToArray())); break; case "coro": pasos.Add(new Retrasos(N(1), N(2), D.Arr(p[3]).Select(D.Arr).Select(e => (D.Num(e[0]), D.Num(e[1]), D.Num(e[2]), D.Num(e[3]))).ToArray())); break; } }
        }
        public void Va(float[] x, int n) { foreach (var p in pasos) p.Va(x, n); for (int i = 0; i < n; i++) { float v = x[i]; if (float.IsNaN(v) || float.IsInfinity(v)) v = 0; x[i] = Math.Abs(v) < 0.8f ? v : Math.Sign(v) * (0.8f + 0.2f * (float)Math.Tanh((Math.Abs(v) - 0.8f) / 0.2f)); } }   // al final, un tope suave: nunca revienta

        class Gana : IPaso { readonly float g; public Gana(double g) { this.g = (float)g; } public void Va(float[] x, int n) { for (int i = 0; i < n; i++) x[i] *= g; } }
        class Dist : IPaso { readonly double k, t; public Dist(double k) { this.k = k; t = Math.Tanh(k); } public void Va(float[] x, int n) { for (int i = 0; i < n; i++) x[i] = (float)(Math.Tanh(k * x[i]) / t); } }
        class Bits : IPaso { readonly double q; readonly int h; int c; float v; public Bits(double b, int h) { q = Math.Pow(2, b - 1); this.h = Math.Max(1, h); } public void Va(float[] x, int n) { for (int i = 0; i < n; i++) { if (c++ % h == 0) v = (float)(Math.Round(x[i] * q) / q); x[i] = v; } if (c > 1 << 28) c %= h; } }
        class Ruido : IPaso { readonly float a; uint s = 12345; public Ruido(double a) { this.a = (float)a; } public void Va(float[] x, int n) { for (int i = 0; i < n; i++) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; x[i] += a * (s / 2147483648f - 1); } } }
        class Ola : IPaso { readonly double w, s, m; double f; public Ola(double hz, double seco, double mod) { w = 2 * Math.PI * hz / SR; s = seco; m = mod; } public void Va(float[] x, int n) { for (int i = 0; i < n; i++) { x[i] *= (float)(s + m * Math.Sin(f)); f += w; } f %= 2 * Math.PI; } }
        class Filtro : IPaso
        {
            readonly double b0, b1, b2, a1, a2; double x1, x2, y1, y2;   // las mismas cuentas que coef() en voces.js
            public Filtro(string t, double f, double q, double db) { double w = 2 * Math.PI * Math.Min(f, SR * 0.45) / SR, c = Math.Cos(w), s = Math.Sin(w), A = Math.Pow(10, db / 40), al = s / (2 * q), a0; if (t == "lp") { b0 = b2 = (1 - c) / 2; b1 = 1 - c; a0 = 1 + al; a1 = -2 * c; a2 = 1 - al; } else if (t == "hp") { b0 = b2 = (1 + c) / 2; b1 = -(1 + c); a0 = 1 + al; a1 = -2 * c; a2 = 1 - al; } else if (t == "bp") { b0 = al; b1 = 0; b2 = -al; a0 = 1 + al; a1 = -2 * c; a2 = 1 - al; } else if (t == "pico") { b0 = 1 + al * A; b1 = -2 * c; b2 = 1 - al * A; a0 = 1 + al / A; a1 = -2 * c; a2 = 1 - al / A; } else { al = s / 2 * Math.Sqrt(2); double r = 2 * Math.Sqrt(A) * al, g = t == "graves" ? 1 : -1; b0 = A * (A + 1 - g * (A - 1) * c + r); b1 = 2 * g * A * (A - 1 - g * (A + 1) * c); b2 = A * (A + 1 - g * (A - 1) * c - r); a0 = A + 1 + g * (A - 1) * c + r; a1 = -2 * g * (A - 1 + g * (A + 1) * c); a2 = A + 1 + g * (A - 1) * c - r; } b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0; }
            public void Va(float[] x, int n) { for (int i = 0; i < n; i++) { double v = x[i], y = b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = v; y2 = y1; y1 = Math.Abs(y) < 1e-20 ? 0 : y; x[i] = (float)y; } }
        }
        /// eco, coro y vibrato: la suma de lo de ahora y varias copias retrasadas (con o sin vaivén)
        class Retrasos : IPaso
        {
            const int M = (1 << 17) - 1; readonly float[] b = new float[M + 1]; int w; readonly double e, s; readonly (double d, double g, double w, double a)[] l; readonly double[] f; public Retrasos(double entra, double sale, (double ms, double g, double hz, double va)[] v) { e = entra; s = sale; l = v.Select(q => (q.ms * SR / 1000 + (q.va > 0 ? 0.0025 * SR * q.va : 0), q.g, 2 * Math.PI * q.hz / SR, 0.0025 * SR * q.va)).ToArray(); f = new double[l.Length]; }
            public void Va(float[] x, int n) { for (int i = 0; i < n; i++) { b[w] = x[i]; double y = x[i] * e; for (int k = 0; k < l.Length; k++) { double d = l[k].d; if (l[k].a > 0) { d += l[k].a * Math.Sin(f[k]); f[k] += l[k].w; if (f[k] > 6.283185307) f[k] -= 6.283185307; } int di = (int)d; double r = d - di; y += l[k].g * (b[(w - di) & M] * (1 - r) + b[(w - di - 1) & M] * r); } x[i] = (float)(y * s); w = (w + 1) & M; } }
        }
        /// susurro: a cada trocito se le revuelven las fases. Queda lo que se dice, sin las cuerdas vocales. Retrasa 11 ms
        class Susurro : IPaso
        {
            const int N = 512, S = 128; readonly double m; readonly float[] e = new float[N], s = new float[N]; readonly double[] re = new double[N], im = new double[N], v = new double[N], cs = new double[N / 2], sn = new double[N / 2]; int c; uint az = 2463534242;
            public Susurro(double m) { this.m = m; for (int i = 0; i < N; i++) v[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N); for (int i = 0; i < N / 2; i++) { cs[i] = Math.Cos(2 * Math.PI * i / N); sn[i] = -Math.Sin(2 * Math.PI * i / N); } }
            void Fou() { for (int i = 1, j = 0; i < N; i++) { int b = N >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } } for (int l = 2; l <= N; l <<= 1) for (int i = 0, h = l / 2, p = N / l; i < N; i += l) for (int j = 0; j < h; j++) { double a = re[i + j + h] * cs[j * p] - im[i + j + h] * sn[j * p], b = re[i + j + h] * sn[j * p] + im[i + j + h] * cs[j * p]; re[i + j + h] = re[i + j] - a; im[i + j + h] = im[i + j] - b; re[i + j] += a; im[i + j] += b; } }
            public void Va(float[] x, int n)
            {
                for (int k = 0; k < n; k++)
                {
                    float seco = e[c]; e[c] = x[k]; float y = s[c]; s[c] = 0; c = (c + 1) & (N - 1); x[k] = (float)(seco * (1 - m) + y * m); if ((c & (S - 1)) != 0) continue;
                    for (int i = 0; i < N; i++) { re[i] = e[(c + i) & (N - 1)] * v[i]; im[i] = 0; } Fou(); im[0] = 0; re[N / 2] = 0; im[N / 2] = 0; re[0] = 0;
                    for (int i = 1; i < N / 2; i++) { az ^= az << 13; az ^= az >> 17; az ^= az << 5; double q = Math.Sqrt(re[i] * re[i] + im[i] * im[i]) * (i < 6 ? 0.4 : 2.3), f = az / 4294967296.0 * 2 * Math.PI; re[i] = re[N - i] = q * Math.Cos(f); im[i] = -q * Math.Sin(f); im[N - i] = -im[i]; }
                    Fou(); for (int i = 0; i < N; i++) s[(c + i) & (N - 1)] += (float)(re[i] / N * v[i] / 1.5);
                }
            }
        }
        public class Tono : IPaso
        {
            const int M = 65535, Ret = 2048; readonly float[] x = new float[M + 1], y = new float[M + 1]; long w; long o = -Ret; double ts; long marca, marcaAntes; int P = 240; bool voz; readonly double k, f, g, afina; double kk; int nota = -1; int hasta; readonly float[] dz = new float[640]; public double Hz => voz ? SR / P : 0;
            /// afina (0 a 1) = autotune: la voz salta a la nota más cercana de una escala que siempre suena bien (do re mi sol la)
            public Tono(double k, double f, double afina = 0) { this.k = kk = k; this.afina = Math.Max(0, Math.Min(1, afina)); this.f = Math.Max(0.5, Math.Min(2.6, f)); g = Math.Pow(this.f / k, 0.5); }
            public void Va(float[] b, int n)
            {
                for (int d = 0; d < n; d += 240) { int m = Math.Min(240, n - d); for (int i = 0; i < m; i++) x[(w + i) & M] = b[d + i]; w += m; hasta += m; if (hasta >= 480) { hasta = 0; Buscar(); if (afina > 0) Afinar(); } Granos(o + m); for (int i = 0; i < m; i++) { long q = (o + i) & M; b[d + i] = y[q]; y[q] = 0; } o += m; }
            }
            /// el tono de ahora mismo: a qué distancia se repite la onda (de 70 a 500 Hz), mirándola a 12 kHz
            void Buscar()
            {
                const int L = 384, Mx = 171, Mn = 24; int t = L + Mx; double e = 0; for (int i = 0; i < t; i++) { long q = w - (t - i) * 4; dz[i] = (x[q & M] + x[(q + 1) & M] + x[(q + 2) & M] + x[(q + 3) & M]) / 4; } for (int i = 0; i < L; i++) e += dz[i + Mx] * dz[i + Mx]; if (e / L < 4e-6) { voz = false; P = 240; return; }
                var r = rr; double mejor = 0; for (int g = Mn; g <= Mx; g++) { double s = 0, e2 = 0; for (int i = 0; i < L; i += 2) { float a = dz[i + Mx], c = dz[i + Mx - g]; s += a * c; e2 += c * c; } r[g] = s * 2 / Math.Sqrt(e * e2 * 2 + 1e-12); if (r[g] > mejor) mejor = r[g]; } if (mejor < 0.5) { voz = false; P = 240; return; }
                int z = 0; for (int g = Mn + 1; g < Mx; g++) if (r[g] >= mejor * 0.88 && r[g] >= r[g - 1] && r[g] >= r[g + 1]) { z = g; break; } if (z == 0) { voz = false; P = 240; return; } double den = r[z - 1] - 2 * r[z] + r[z + 1], mas = Math.Abs(den) < 1e-9 ? 0 : 0.5 * (r[z - 1] - r[z + 1]) / den; P = Math.Max(96, Math.Min(685, (int)Math.Round((z + mas) * 4))); voz = true;
            }
            static readonly int[] escala = { 0, 2, 4, 7, 9 };
            void Afinar() { if (!voz) { nota = -1; kk = k; return; } double n = 69 + 12 * Math.Log(SR / P * k / 440, 2); int me = -1; double di = 99; for (int i = (int)n - 4; i <= (int)n + 5; i++) if (Array.IndexOf(escala, ((i % 12) + 12) % 12) >= 0) { double d = Math.Abs(i - n) - (i == nota ? 0.35 : 0); if (d < di) { di = d; me = i; } } nota = me; kk = k * Math.Pow(2, (me - n) * afina / 12); }
            readonly double[] rr = new double[180];
            void Granos(long fin)
            {
                while (true)
                {
                    int p = P, H = (int)Math.Min(p / f, 900); if (ts - H > fin) return; while (marca < ts) { marcaAntes = marca; long c = marca + p; if (voz) c = Cuadra(marca, c, p); marca = Math.Max(marca + 48, c); if (marca < ts - 6000) { marca = marcaAntes = (long)ts; } } long ta = ts - marcaAntes < marca - ts ? marcaAntes : marca; if (ta + p >= w) ta = w - p - 1;
                    long t0 = (long)Math.Round(ts); double ang = Math.PI / H; for (int j = -H; j <= H; j++) { double q = j * f; if (q <= -p || q >= p) continue; double v = 0.5 + 0.5 * Math.Cos(ang * j); long a = ta + (long)Math.Floor(q); float u = (float)(q - Math.Floor(q)); if (t0 + j >= o) y[(t0 + j) & M] += (float)(g * v * (x[a & M] * (1 - u) + x[(a + 1) & M] * u)); } ts += p / kk;
                }
            }
            /// la marca siguiente, donde la onda se parece más a la de la marca de antes
            long Cuadra(long m, long c, int p) { int r = p / 5, h = p / 2; double mj = double.MinValue; long de = c; for (int d = -r; d <= r; d += 3) { if (c + d + h >= w) break; double s = 0; for (int i = -h; i < h; i += 5) s += x[(m + i) & M] * x[(c + d + i) & M]; s *= 1 - 0.15 * Math.Abs(d) / (double)r; if (s > mj) { mj = s; de = c + d; } } return de; }
        }
    }
}
