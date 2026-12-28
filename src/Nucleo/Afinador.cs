// EN QUÉ NOTA SE CANTA (28/12/2026; karaoke con puntos, Herramientas\Cantar.cs). Todo a 12 kHz mono. Las notas van en semitonos (69 = el la de 440); 0 = silencio o no se sabe.
//   De(x, ini) = la nota de un trocito. Curva(wav) = la de una voz sola, cada 25 ms. Notas(curva) = lo mismo en barras, para dibujarlo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Exe
{
    public static class Afinador
    {
        public const int HZ = 12000, PASO = 300, VENT = 512, MAX = 171, CABE = VENT + MAX; const int MIN = 12;   // de 70 a 1000 Hz
        /// la nota del trozo que empieza en ini (CABE muestras) y su volumen. Busca a qué distancia se repite la onda
        public static (double nota, double vol) De(float[] x, int ini)
        {
            double e0 = 0; for (int i = 0; i < VENT; i++) e0 += x[ini + i] * (double)x[ini + i]; double vol = Math.Sqrt(e0 / VENT); if (vol < 0.0008) return (0, vol); var c = new double[MAX + 1]; double e1 = 0; for (int i = 0; i < VENT; i++) e1 += x[ini + MIN - 1 + i] * (double)x[ini + MIN - 1 + i]; double max = 0;
            for (int l = MIN - 1; l < MAX; l++) { double s = 0; for (int i = 0; i < VENT; i++) s += x[ini + i] * x[ini + l + i]; c[l] = 2 * s / (e0 + e1 + 1e-9); e1 += x[ini + l + VENT] * (double)x[ini + l + VENT] - x[ini + l] * (double)x[ini + l]; }
            for (int l = MIN; l < MAX - 1; l++) if (c[l] > c[l - 1] && c[l] >= c[l + 1]) max = Math.Max(max, c[l]); if (max < 0.6) return (0, vol);
            for (int l = MIN; l < MAX - 1; l++) if (c[l] > c[l - 1] && c[l] >= c[l + 1] && c[l] >= max * 0.9) { double d = c[l - 1] - 2 * c[l] + c[l + 1], p = Math.Abs(d) < 1e-12 ? l : l + 0.5 * (c[l - 1] - c[l + 1]) / d; return (69 + 12 * Math.Log(HZ / p / 440, 2), vol); } return (0, vol);
        }
        /// una voz sola (.wav de 16 bits, el que deja la IA) → su nota cada 25 ms
        public static float[] Curva(string wav)
        {
            float[] x; using (var f = File.OpenRead(wav)) using (var r = new BinaryReader(f))
            {
                f.Position = 22; int ca = r.ReadInt16(), hz = r.ReadInt32(); f.Position = 36; while (new string(r.ReadChars(4)) != "data") { int k = r.ReadInt32(); f.Position += k; } long n = Math.Min(r.ReadUInt32(), f.Length - f.Position) / (2 * ca); double q = hz / (double)HZ; var l = new List<float>((int)(n / q) + 8); var b = new byte[ca * 2 * 65536]; double sig = q, su = 0; int cu = 0; long va = 0; int m;
                while ((m = f.Read(b, 0, b.Length)) > 0) for (int i = 0; i + ca * 2 <= m; i += ca * 2) { for (int k = 0; k < ca; k++) su += BitConverter.ToInt16(b, i + k * 2); cu += ca; if (++va >= sig) { l.Add((float)(su / cu / 32768)); su = 0; cu = 0; sig += q; } } x = l.ToArray();
            }
            int t = Math.Max(0, (x.Length - CABE) / PASO); var no = new float[t]; var vo = new float[t]; System.Threading.Tasks.Parallel.For(0, t, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i => { var (a, v) = De(x, i * PASO); no[i] = (float)a; vo[i] = (float)v; }); if (t == 0) return no; double lim = Math.Max(0.004, vo.OrderBy(v => v).ElementAt((int)(t * 0.95)) * 0.08);
            for (int i = 0; i < t; i++) if (vo[i] < lim) no[i] = 0; return Alisar(no);
        }
        /// quita los saltitos sueltos (una octava de más un instante) y las notas de menos de 75 ms
        static float[] Alisar(float[] a)
        {
            var r = new float[a.Length]; for (int i = 0; i < a.Length; i++) { if (a[i] <= 0) continue; var v = new List<float>(5); for (int j = Math.Max(0, i - 2); j <= Math.Min(a.Length - 1, i + 2); j++) if (a[j] > 0) v.Add(a[j]); v.Sort(); r[i] = v[v.Count / 2]; }
            for (int i = 0; i < r.Length;) { if (r[i] <= 0) { i++; continue; } int j = i; while (j < r.Length && r[j] > 0) j++; if (j - i < 3) for (int k = i; k < j; k++) r[k] = 0; i = j; } return r;
        }
        public static List<(double a, double b, double nota)> Notas(float[] c)
        {
            var l = new List<(double, double, double)>(); const double S = PASO / (double)HZ; for (int i = 0; i < c.Length;) { if (c[i] <= 0) { i++; continue; } double m = c[i], su = 0; int j = i; while (j < c.Length && c[j] > 0 && Math.Abs(c[j] - m) < 0.9) { su += c[j]; j++; m = su / (j - i); } if (j == i) j++; if (j - i >= 3) l.Add((i * S, j * S, m)); i = j; } return l;
        }
        public static void Guardar(string f, float[] c) => File.WriteAllBytes(f, new byte[] { 1 }.Concat(c.Select(x => (byte)(x <= 0 ? 0 : Math.Max(1, Math.Min(255, Math.Round((x - 24) * 4)))))).ToArray());
        public static float[] Leer(string f) { try { var b = File.ReadAllBytes(f); return b.Length < 2 || b[0] != 1 ? null : b.Skip(1).Select(x => x == 0 ? 0f : 24 + x / 4f).ToArray(); } catch { return null; } }
    }
}
