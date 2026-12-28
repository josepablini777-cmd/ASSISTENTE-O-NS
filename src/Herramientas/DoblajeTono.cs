// =====================================================================
//  ESTUDIO DE DOBLAJE, quinta parte: repartir las frases de un vídeo sin preguntar (28/12/2026).
//  Mide: de cada frase, lo grave o aguda que es la voz (Frase.Tono, en Hz), solo con la voz ya separada de la música. 0 = no se sabe.
//  Reparte: como mucho dos grupos, grave y aguda. Dos personas con la voz parecida salen juntas: se dice en la pantalla.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Exe
{
    public static partial class Doblaje
    {
        const int HT = 8000; public const string GRAVE = "Voz grave", AGUDA = "Voz aguda";
        static async Task Mide(string voces, string tmp, List<Frase> l)
        {
            var raw = Path.Combine(tmp, "tono.raw"); await Ffmpeg(new[] { "-v", "error", "-y", "-i", voces, "-ac", "1", "-ar", HT.ToString(), "-f", "s16le", raw }); var b = File.ReadAllBytes(raw); var x = new short[b.Length / 2]; Buffer.BlockCopy(b, 0, x, 0, x.Length * 2); await Task.Run(() => { foreach (var f in l) f.Tono = Tono(x, (int)(f.T0 * HT), (int)(f.T1 * HT)); });
        }
        /// la nota de en medio de una voz: a cada trocito de 40 ms, cada cuánto se repite la onda
        public static double Tono(short[] x, int a, int b)
        {
            const int N = 320, SALTO = 160, L0 = HT / 420, L1 = HT / 65; a = Math.Max(0, a); b = Math.Min(x.Length, b); var no = new List<double>(); var c = new double[L1 + 2]; double top = 0; for (int i = a; i < b; i++) top = Math.Max(top, Math.Abs((int)x[i])); if (top < 150) return 0;
            for (int i = a; i + N + L1 + 1 < b; i += SALTO)
            {
                double e0 = 0; for (int k = 0; k < N; k++) e0 += (double)x[i + k] * x[i + k]; if (Math.Sqrt(e0 / N) < top * .06) continue; double mx = 0; for (int q = L0 - 1; q <= L1 + 1; q++) { double s = 0, e1 = 0; for (int k = 0; k < N; k++) { s += (double)x[i + k] * x[i + k + q]; e1 += (double)x[i + k + q] * x[i + k + q]; } c[q] = s / Math.Sqrt(e0 * e1 + 1); if (q >= L0 && q <= L1) mx = Math.Max(mx, c[q]); }
                if (mx < .6) continue; for (int q = L0; q <= L1; q++) if (c[q] > mx * .88 && c[q] >= c[q - 1] && c[q] >= c[q + 1]) { double d = c[q - 1] - 2 * c[q] + c[q + 1], p = d == 0 ? 0 : .5 * (c[q - 1] - c[q + 1]) / d; no.Add(HT / (q + p)); break; }
            }
            if (no.Count < 5) return 0; no.Sort(); return no[no.Count / 2];
        }
        /// el nombre de cada frase, o null si no se ha podido medir ninguna
        public static string[] Grupos(IList<double> hz)
        {
            var v = hz.Where(h => h > 0).Select(h => 12 * Math.Log(h, 2)).ToList(); if (v.Count == 0) return null; double lo = v.Min(), hi = v.Max(), c = (lo + hi) / 2; for (int i = 0; i < 20; i++) { var g = v.Where(z => z <= c).ToList(); var h = v.Where(z => z > c).ToList(); if (g.Count == 0 || h.Count == 0) break; lo = g.Average(); hi = h.Average(); c = (lo + hi) / 2; }
            string De(double z) => z < 12 * Math.Log(165, 2) ? GRAVE : AGUDA; double Ancho(IEnumerable<double> q, double m) => Math.Sqrt(q.Select(z => (z - m) * (z - m)).DefaultIfEmpty(0).Average()); int graves = v.Count(z => z <= c); /* con muchos actores no hay dos montones claros: vale si hay bastantes de cada lado y son de verdad grave y aguda */ bool mezcla = lo < 12 * Math.Log(150, 2) && hi > 12 * Math.Log(185, 2) && Math.Min(graves, v.Count - graves) >= Math.Max(2, v.Count * .15); bool dos = hi - lo > 4.5 && (mezcla || hi - lo > 1.8 * (Ancho(v.Where(z => z <= c), lo) + Ancho(v.Where(z => z > c), hi))); var solo = De(v.OrderBy(z => z).ElementAt(v.Count / 2));
            var r = new string[hz.Count]; for (int i = 0; i < r.Length; i++) r[i] = hz[i] <= 0 ? null : !dos ? solo : 12 * Math.Log(hz[i], 2) <= c ? GRAVE : AGUDA; for (int i = 1; i < r.Length; i++) r[i] = r[i] ?? r[i - 1]; for (int i = r.Length - 2; i >= 0; i--) r[i] = r[i] ?? r[i + 1]; return r;
        }
        static bool HayTono => Peli && o.L.Any(f => f.Tono > 0) && o.L.All(f => f.Quien == SIN);
        static void Reparte()
        {
            var g = Grupos(o.L.Select(f => f.Tono).ToList()); if (g == null) return; for (int i = 0; i < g.Length; i++) o.L[i].Quien = g[i]; foreach (var q in g.Distinct()) { if (!nuevos.Contains(q)) nuevos.Add(q); ultimo = q; } Escribir(); int n = g.Distinct().Count(); V.Di(n == 1 ? "Suena una sola voz. Si hay más, cámbialas una a una." : "Repartidas en dos voces. Repásalas con las flechas."); V.Construir();
        }
        /// el cómic entero leído por una voz: de las páginas al vídeo sin contestar nada
        static void Narra()
        {
            var v = VozLee.HayNaturales ? VozLee.Naturales[0] : VozLee.DeWindows.FirstOrDefault(x => !x.Ingles); if (v == null) { V.Di("Antes hay que bajar las voces naturales."); Decir.Mostrar(); return; } const string q = "Narración"; foreach (var f in o.L) f.Quien = q; if (!nuevos.Contains(q)) nuevos.Add(q); o.P[q] = new Papel { Lee = v.Id }; o.Va = 0; Escribir(); A("video"); V.Di("Lo lee " + v.Nombre + ". Dale a HACER EL VÍDEO." + (v.Natural ? "" : " Hay voces que suenan mejor en «Que lo diga»."));
        }
        /// todo con las voces que leen: del vídeo al doblaje sin grabar nada
        static void Solo_()
        {
            if (!VozLee.HayNaturales) { V.Di("Antes hay que bajar las voces naturales."); Decir.Mostrar(); return; } Reparte(); foreach (var q in o.L.Select(f => f.Quien).Distinct()) o.P[q] = new Papel { Lee = q == GRAVE ? "em_alex" : "ef_dora" }; o.Va = 0; Escribir(); A("video"); V.Di("Ya tiene voces. Dale a HACER EL VÍDEO.");
        }
    }
}
