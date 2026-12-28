// QUITAR EL RUIDO DEL MICRO EN DIRECTO CON UNA RED NEURONAL (28/12/2026; Herramientas\VozViva.cs). Es RNNoise (Jean-Marc Valin, Xiph.Org, licencia BSD) escrito en C#,
//   con el mismo modelo que ya usa el editor de voz (editor\ia\sh.rnnn): da lo mismo que el filtro arnndn de ffmpeg (prueba «ruido»). Mono a 48 kHz, de 480 en 480 muestras; retrasa 10 ms.
//   Mira 22 bandas del sonido y el tono de la voz, la red dice cuánto dejar pasar de cada una, y entre los armónicos de la voz también se limpia.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Exe
{
    public class QuitaRuido
    {
        const int F = 480, W = 960, B = 22, PMAX = 768, PBUF = 1728; static readonly int[] eb = { 0, 4, 8, 12, 16, 20, 24, 28, 32, 40, 48, 56, 64, 80, 96, 112, 136, 160, 192, 240, 312, 400 };
        static readonly float[] ven = Enumerable.Range(0, F).Select(i => { double s = Math.Sin(.5 * Math.PI * (i + .5) / F); return (float)Math.Sin(.5 * Math.PI * s * s); }).ToArray();
        static readonly float[] cosenos = Enumerable.Range(0, B * B).Select(k => (float)(Math.Cos((k / B + .5) * (k % B) * Math.PI / B) * (k % B == 0 ? Math.Sqrt(.5) : 1) * Math.Sqrt(2.0 / B))).ToArray();
        // ---- la red ----
        class Capa { public int M, N, Act; public float[] W, U, S; } readonly Capa entra, gVoz, gRuido, gLimpia, sale, hayVoz; readonly float[] sVoz, sRuido, sLimpia;
        public double Voz { get; private set; }
        public QuitaRuido(string modelo)
        {
            var l = File.ReadAllLines(modelo); if (l.Length < 21 || !l[0].StartsWith("rnnoise-nu model file version 1")) throw new InvalidDataException("no es un modelo de RNNoise"); int p = 1;
            float[] Fila(int n) { var q = l[p++].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (q.Length != n) throw new InvalidDataException("al modelo le falta un trozo"); return q.Select(x => int.Parse(x, CultureInfo.InvariantCulture) / 256f).ToArray(); }
            Capa Lee(int m, int n, bool gru) { var c = l[p++].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray(); if (c[0] != m || c[1] != n) throw new InvalidDataException("el modelo es de otro tamaño"); int k = gru ? 3 : 1; return new Capa { M = m, N = n, Act = c[2], W = Fila(m * n * k), U = gru ? Fila(n * n * 3) : null, S = Fila(n * k) }; }
            entra = Lee(42, 24, false); gVoz = Lee(24, 24, true); gRuido = Lee(90, 48, true); gLimpia = Lee(114, 96, true); sale = Lee(96, B, false); hayVoz = Lee(24, 1, false); sVoz = new float[24]; sRuido = new float[48]; sLimpia = new float[96];
        }
        static float Activa(int a, float x) => a == 0 ? (float)Math.Tanh(x) : a == 1 ? (float)(1 / (1 + Math.Exp(-x))) : Math.Max(0, x);
        static float[] Densa(Capa c, float[] x) { var o = (float[])c.S.Clone(); Suma(o, 0, c.N, c.W, c.N, 0, x); for (int i = 0; i < c.N; i++) o[i] = Activa(c.Act, o[i]); return o; }
        static void Suma(float[] o, int en, int n, float[] w, int paso, int des, float[] x) { for (int j = 0; j < x.Length; j++) { float v = x[j]; if (v == 0) continue; int k = j * paso + des; for (int i = 0; i < n; i++) o[en + i] += w[k + i] * v; } }
        static void Gru(Capa c, float[] s, float[] x)
        {
            int N = c.N; var o = (float[])c.S.Clone(); Suma(o, 0, 3 * N, c.W, 3 * N, 0, x); Suma(o, 0, 2 * N, c.U, 3 * N, 0, s); var t = new float[N]; for (int i = 0; i < N; i++) t[i] = s[i] * Activa(1, o[N + i]); Suma(o, 2 * N, N, c.U, 3 * N, 2 * N, t);
            for (int i = 0; i < N; i++) { float z = Activa(1, o[i]); s[i] = z * s[i] + (1 - z) * Activa(c.Act, o[2 * N + i]); if (Math.Abs(s[i]) < 1e-15f) s[i] = 0; }
        }
        // ---- Fourier de 960 (2·2·2·2·2·2·3·5) ----
        static readonly double[] wr = Enumerable.Range(0, W).Select(i => Math.Cos(2 * Math.PI * i / W)).ToArray(), wi = Enumerable.Range(0, W).Select(i => -Math.Sin(2 * Math.PI * i / W)).ToArray(); static readonly int[] fac = { 4, 4, 4, 3, 5 };
        static void Fou(double[] ir, double[] ii, int io, int paso, double[] or, double[] oi, int oo, int n, int nf)
        {
            if (n == 1) { or[oo] = ir[io]; oi[oo] = ii[io]; return; } int f = fac[nf], m = n / f; for (int k = 0; k < f; k++) Fou(ir, ii, io + k * paso, paso * f, or, oi, oo + k * m, m, nf + 1);
            var a = new double[f]; var b = new double[f]; for (int u = 0; u < m; u++) { for (int k = 0; k < f; k++) { int w = u * k * paso % W, q = oo + k * m + u; a[k] = or[q] * wr[w] - oi[q] * wi[w]; b[k] = or[q] * wi[w] + oi[q] * wr[w]; } for (int j = 0; j < f; j++) { double r = 0, i = 0; int s = j * m * paso; for (int k = 0; k < f; k++) { int w = s * k % W; r += a[k] * wr[w] - b[k] * wi[w]; i += a[k] * wi[w] + b[k] * wr[w]; } or[oo + j * m + u] = r; oi[oo + j * m + u] = i; } }
        }
        readonly double[] fr = new double[W], fi = new double[W], gr = new double[W], gi = new double[W];
        void Ida(float[] x, float[] re, float[] im) { for (int i = 0; i < W; i++) { fr[i] = x[i] * ven[i < F ? i : W - 1 - i] / W; fi[i] = 0; } Fou(fr, fi, 0, 1, gr, gi, 0, W, 0); for (int i = 0; i <= F; i++) { re[i] = (float)gr[i]; im[i] = (float)gi[i]; } }
        // ---- las bandas ----
        static void Junta(float[] o, float[] ar, float[] ai, float[] br, float[] bi) { Array.Clear(o, 0, B); for (int i = 0; i < B - 1; i++) { int n = eb[i + 1] - eb[i]; for (int j = 0; j < n; j++) { float q = (float)j / n, t = ar[eb[i] + j] * br[eb[i] + j] + ai[eb[i] + j] * bi[eb[i] + j]; o[i] += (1 - q) * t; o[i + 1] += q * t; } } o[0] *= 2; o[B - 1] *= 2; }
        static void Reparte(float[] g, float[] b) { Array.Clear(g, 0, F + 1); for (int i = 0; i < B - 1; i++) { int n = eb[i + 1] - eb[i]; for (int j = 0; j < n; j++) { float q = (float)j / n; g[eb[i] + j] = (1 - q) * b[i] + q * b[i + 1]; } } }
        static void Coseno(float[] o, float[] x) { for (int i = 0; i < B; i++) { float s = 0; for (int j = 0; j < B; j++) s += x[j] * cosenos[j * B + i]; o[i] = s; } }
        // ---- a qué distancia se repite la voz ----
        static float Por(float[] a, int i, float[] b, int j, int n) { float s = 0; for (int k = 0; k < n; k++) s += a[i + k] * b[j + k]; return s; }
        static void Mejores(float[] xc, float[] y, int n, int max, int[] me) { float s = 1, n0 = -1, n1 = -1, d0 = 0, d1 = 0; me[0] = 0; me[1] = 1; for (int j = 0; j < n; j++) s += y[j] * y[j]; for (int i = 0; i < max; i++) { if (xc[i] > 0) { float x = xc[i] * 1e-12f, q = x * x; if (q * d1 > n1 * s) { if (q * d0 > n0 * s) { n1 = n0; d1 = d0; me[1] = me[0]; n0 = q; d0 = s; me[0] = i; } else { n1 = q; d1 = s; me[1] = i; } } } s = Math.Max(1, s + y[i + n] * y[i + n] - y[i] * y[i]); } }
        static int Lado(float a, float b, float c) => c - a > .7f * (b - a) ? 1 : a - c > .7f * (b - c) ? -1 : 0;
        readonly float[] lp = new float[PBUF / 2]; int antesT; float antesG;
        void Mitad()
        {
            var x = pitch; int n = PBUF / 2; for (int i = 1; i < n; i++) lp[i] = .5f * (.5f * (x[2 * i - 1] + x[2 * i + 1]) + x[2 * i]); lp[0] = .5f * (.5f * x[1] + x[0]); var ac = new float[5]; for (int k = 0; k < 5; k++) ac[k] = Por(lp, 0, lp, k, n - k); ac[0] *= 1.0001f; for (int i = 1; i < 5; i++) ac[i] -= ac[i] * (.008f * i) * (.008f * i);
            var c = new float[4]; if (ac[0] != 0) { float er = ac[0]; for (int i = 0; i < 4; i++) { float rr = ac[i + 1]; for (int j = 0; j < i; j++) rr += c[j] * ac[i - j]; float r = -rr / er; c[i] = r; for (int j = 0; j < (i + 1) >> 1; j++) { float a = c[j], b = c[i - 1 - j]; c[j] = a + r * b; c[i - 1 - j] = b + r * a; } er -= r * r * er; if (er < .001f * ac[0]) break; } }
            float t = 1; for (int i = 0; i < 4; i++) { t *= .9f; c[i] *= t; } var d = new[] { c[0] + .8f, c[1] + .8f * c[0], c[2] + .8f * c[1], c[3] + .8f * c[2], .8f * c[3] }; for (int i = n - 1; i >= 0; i--) { float s = lp[i]; for (int k = 0; k < 5 && k < i; k++) s += d[k] * lp[i - 1 - k]; lp[i] = s; }
        }
        int Busca()
        {
            const int max = PMAX - 180; int ini = PMAX / 2; var x4 = new float[240]; var y4 = new float[(W + max) / 4]; for (int i = 0; i < 240; i++) x4[i] = lp[ini + 2 * i]; for (int i = 0; i < y4.Length; i++) y4[i] = lp[2 * i]; var xc = new float[max / 2]; var me = new int[2]; for (int i = 0; i < max / 4; i++) xc[i] = Por(x4, 0, y4, i, 240); Mejores(xc, y4, 240, max / 4, me);
            int a = 2 * me[0], b = 2 * me[1]; for (int i = 0; i < max / 2; i++) xc[i] = Math.Abs(i - a) > 2 && Math.Abs(i - b) > 2 ? 0 : Math.Max(-1, Por(lp, ini, lp, i, F)); Mejores(xc, lp, F, max / 2, me); int m = me[0]; return 2 * m - (m > 0 && m < max / 2 - 1 ? Lado(xc[m - 1], xc[m], xc[m + 1]) : 0);
        }
        static readonly int[] otra = { 0, 0, 3, 2, 3, 2, 5, 2, 3, 2, 3, 2, 5, 2, 3, 2 };
        /// que no se confunda con el doble o el triple de la distancia buena
        float SinDobles(ref int T_)
        {
            const int max = PMAX / 2, min = 30; int x = max, T0 = Math.Min(T_ / 2, max - 1), T = T0, pre = antesT / 2; float Gan(float a, float b, float c) => (float)(a / Math.Sqrt(1 + b * c)); float xx = Por(lp, x, lp, x, F), xy = Por(lp, x, lp, x - T0, F), yy = xx; var ta = new float[max + 1]; ta[0] = xx; for (int i = 1; i <= max; i++) { yy = yy + lp[x - i] * lp[x - i] - lp[x + F - i] * lp[x + F - i]; ta[i] = Math.Max(0, yy); }
            yy = ta[T0]; float bxy = xy, byy = yy, g0 = Gan(xy, xx, yy), g = g0;
            for (int k = 2; k <= 15; k++) { int T1 = (2 * T0 + k) / (2 * k); if (T1 < min) break; int Tb = k == 2 ? T1 + T0 > max ? T0 : T0 + T1 : (2 * otra[k] * T0 + k) / (2 * k); xy = .5f * (Por(lp, x, lp, x - T1, F) + Por(lp, x, lp, x - Tb, F)); yy = .5f * (ta[T1] + ta[Tb]); float g1 = Gan(xy, xx, yy), co = Math.Abs(T1 - pre) <= 1 ? antesG : Math.Abs(T1 - pre) <= 2 && 5 * k * k < T0 ? .5f * antesG : 0, um = Math.Max(.3f, .7f * g0 - co); if (T1 < 3 * min) um = Math.Max(.4f, .85f * g0 - co); else if (T1 < 2 * min) um = Math.Max(.5f, .9f * g0 - co); if (g1 > um) { bxy = xy; byy = yy; T = T1; g = g1; } }
            bxy = Math.Max(0, bxy); float pg = byy <= bxy ? 1 : bxy / (byy + 1); var c = new float[3]; for (int k = 0; k < 3; k++) c[k] = Por(lp, x, lp, x - (T + k - 1), F); T_ = Math.Max(60, 2 * T + Lado(c[0], c[1], c[2])); return Math.Min(pg, g);
        }
        // ---- un trocito de 480 ----
        readonly float[] pitch = new float[PBUF], ana = new float[F], sin = new float[F], x = new float[F], ult = new float[B], xw = new float[W], Xr = new float[F + 1], Xi = new float[F + 1], Pr = new float[F + 1], Pi = new float[F + 1], Ex = new float[B], Ep = new float[B], Ec = new float[B], gf = new float[F + 1], tb = new float[B], ca = new float[42]; readonly float[][] ceps = Enumerable.Range(0, 8).Select(_ => new float[B]).ToArray(); int ic; double h0, h1;
        bool Rasgos()
        {
            Array.Copy(ana, 0, xw, 0, F); Array.Copy(x, 0, xw, F, F); Array.Copy(x, ana, F); Ida(xw, Xr, Xi); Junta(Ex, Xr, Xi, Xr, Xi); Array.Copy(pitch, F, pitch, 0, PBUF - F); Array.Copy(x, 0, pitch, PBUF - F, F); Mitad(); int T = PMAX - Busca(); antesG = SinDobles(ref T); antesT = T;
            Array.Copy(pitch, PBUF - W - T, xw, 0, W); Ida(xw, Pr, Pi); Junta(Ep, Pr, Pi, Pr, Pi); Junta(Ec, Xr, Xi, Pr, Pi); for (int i = 0; i < B; i++) Ec[i] = (float)(Ec[i] / Math.Sqrt(.001 + Ex[i] * Ep[i])); Coseno(tb, Ec); for (int i = 0; i < 6; i++) ca[34 + i] = tb[i]; ca[34] -= 1.3f; ca[35] -= .9f; ca[40] = .01f * (T - 300);
            float lm = -2, si = -2, E = 0; var ly = new float[B]; for (int i = 0; i < B; i++) { ly[i] = Math.Max(lm - 7, Math.Max(si - 1.5f, (float)Math.Log10(1e-2 + Ex[i]))); lm = Math.Max(lm, ly[i]); si = Math.Max(si - 1.5f, ly[i]); E += Ex[i]; } if (E < .04f) return false; Coseno(tb, ly); Array.Copy(tb, ca, B); ca[0] -= 12; ca[1] -= 4;
            var c0 = ceps[ic]; var c1 = ceps[(ic + 7) % 8]; var c2 = ceps[(ic + 6) % 8]; Array.Copy(ca, c0, B); ic = (ic + 1) % 8; for (int i = 0; i < 6; i++) { ca[i] = c0[i] + c1[i] + c2[i]; ca[22 + i] = c0[i] - c2[i]; ca[28 + i] = c0[i] - 2 * c1[i] + c2[i]; }
            float va = 0; for (int i = 0; i < 8; i++) { float mi = 1e15f; for (int j = 0; j < 8; j++) if (j != i) { float di = 0; for (int k = 0; k < B; k++) { float q = ceps[i][k] - ceps[j][k]; di += q * q; } mi = Math.Min(mi, di); } va += mi; } ca[41] = va / 8 - 2.1f; return true;
        }
        /// limpia 480 muestras (de -1 a 1) en su sitio; salen 480 más tarde
        public void Trozo(float[] b, int ini)
        {
            for (int i = 0; i < F; i++) { double e = b[ini + i] * 32768.0; if (double.IsNaN(e) || double.IsInfinity(e)) e = 0; double y = e + h0; h0 = h1 + (-2 * e + 1.99599 * y); h1 = e - .99600 * y; x[i] = (float)y; }
            if (Rasgos())
            {
                var d = Densa(entra, ca); Gru(gVoz, sVoz, d); Voz = Densa(hayVoz, sVoz)[0]; Gru(gRuido, sRuido, d.Concat(sVoz).Concat(ca).ToArray()); Gru(gLimpia, sLimpia, sVoz.Concat(sRuido).Concat(ca).ToArray()); var g = Densa(sale, sLimpia);
                for (int i = 0; i < B; i++) { double c = Ec[i], q = g[i], r = c > q ? 1 : c * c * (1 - q * q) / (.001 + q * q * (1 - c * c)); tb[i] = (float)(Math.Sqrt(Math.Max(0, Math.Min(1, r))) * Math.Sqrt(Ex[i] / (1e-8 + Ep[i]))); } Reparte(gf, tb); for (int i = 0; i <= F; i++) { Xr[i] += gf[i] * Pr[i]; Xi[i] += gf[i] * Pi[i]; }
                Junta(tb, Xr, Xi, Xr, Xi); for (int i = 0; i < B; i++) tb[i] = (float)Math.Sqrt(Ex[i] / (1e-8 + tb[i])); Reparte(gf, tb); for (int i = 0; i <= F; i++) { Xr[i] *= gf[i]; Xi[i] *= gf[i]; }
                for (int i = 0; i < B; i++) ult[i] = g[i] = Math.Max(g[i], .6f * ult[i]); Reparte(gf, g); for (int i = 0; i <= F; i++) { Xr[i] *= gf[i]; Xi[i] *= gf[i]; }
            }
            else Voz = 0;
            for (int i = 0; i <= F; i++) { fr[i] = Xr[i]; fi[i] = -Xi[i]; if (i > 0 && i < F) { fr[W - i] = Xr[i]; fi[W - i] = Xi[i]; } } fi[0] = fi[F] = 0; Fou(fr, fi, 0, 1, gr, gi, 0, W, 0); for (int i = 0; i < F; i++) { b[ini + i] = (float)((gr[i] * ven[i] + sin[i]) / 32768); sin[i] = (float)(gr[F + i] * ven[F - 1 - i]); }
        }
        // ---- para el directo: trozos de cualquier tamaño ----
        readonly float[] cola = new float[F]; int hay; readonly Queue<float> listo = new Queue<float>();
        public void Va(float[] m, int n) { for (int i = 0; i < n; i++) { cola[hay++] = m[i]; if (hay == F) { Trozo(cola, 0); foreach (var v in cola) listo.Enqueue(v); hay = 0; } } int falta = Math.Max(0, n - listo.Count); for (int i = 0; i < n; i++) m[i] = i < falta ? 0 : listo.Dequeue(); }
    }
}
