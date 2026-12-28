// QUITAR DEL MICRO LO QUE SUENA POR LOS ALTAVOCES (28/12/2026; karaoke con puntos sin cascos). Todo a 12 kHz mono, a trozos de B muestras.
//   Paso(micro, lo que suena, sale): aprende solo cómo suena el cuarto (retraso, rebotes, volumen; hasta 0,3 s, que llega para altavoces Bluetooth) y lo resta. Con cascos no aprende nada y no quita nada.
//   Hay dos filtros: uno prueba y otro es el que se usa. Lo aprendido solo pasa al bueno si quita más: así, aunque se cante encima, no se estropea.
//   EcoVivo = lo mismo con lo que suena de verdad (GrabaSonido): cada trozo del micro se empareja por su hora.
using System;
using System.Linq;

namespace Exe
{
    public class Eco
    {
        public const int B = 256, HZ = 12000; const int N = 4096, L = N - B, M = N / 2 + 1; static readonly double[] co, se; static readonly int[] gira;
        static Eco() { co = new double[N / 2]; se = new double[N / 2]; gira = new int[N]; for (int i = 0; i < N / 2; i++) { co[i] = Math.Cos(2 * Math.PI * i / N); se[i] = -Math.Sin(2 * Math.PI * i / N); } for (int i = 0, b = 12; i < N; i++) { int r = 0; for (int j = 0; j < b; j++) if ((i >> j & 1) != 0) r |= 1 << (b - 1 - j); gira[i] = r; } }
        static void Fft(double[] re, double[] im, bool inv)
        {
            for (int i = 0; i < N; i++) { int j = gira[i]; if (j > i) { var a = re[i]; re[i] = re[j]; re[j] = a; a = im[i]; im[i] = im[j]; im[j] = a; } }
            for (int n = 2; n <= N; n <<= 1) { int m = n / 2, p = N / n; for (int i = 0; i < N; i += n) for (int j = 0, k = 0; j < m; j++, k += p) { int a = i + j, b = a + m; double s = inv ? -se[k] : se[k], tr = re[b] * co[k] - im[b] * s, ti = re[b] * s + im[b] * co[k]; re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti; } }
            if (inv) for (int i = 0; i < N; i++) { re[i] /= N; im[i] /= N; }
        }
        readonly double[] x = new double[N], xr = new double[N], xi = new double[N], pot = new double[M], ar = new double[N], ai = new double[N], br = new double[N], bi = new double[N]; readonly double[][] w = { new double[M], new double[M], new double[M], new double[M] };   // w[0],w[1] = el que prueba; w[2],w[3] = el bueno
        readonly double[] eP = new double[16], eB = new double[16]; int vez; double fuga = 1; bool aprendido;
        /// cuánto quita del eco (dB) y si de verdad hay eco
        public double Quita { get; private set; } public bool HayEco => aprendido && Quita > 3;
        /// los dos filtros a la vez: el eco que espera cada uno (ar = el que prueba, ai = el bueno)
        void Sale() { for (int k = 0; k < M; k++) { double pr = xr[k] * w[0][k] - xi[k] * w[1][k], pi = xr[k] * w[1][k] + xi[k] * w[0][k], qr = xr[k] * w[2][k] - xi[k] * w[3][k], qi = xr[k] * w[3][k] + xi[k] * w[2][k]; ar[k] = pr - qi; ai[k] = pi + qr; if (k > 0 && k < N / 2) { ar[N - k] = pr + qi; ai[N - k] = qr - pi; } } Fft(ar, ai, true); }
        public void Paso(float[] mic, float[] suena, float[] sale)
        {
            Array.Copy(x, B, x, 0, N - B); double pX = 0, pM = 0; for (int i = 0; i < B; i++) { x[N - B + i] = suena[i]; pM += mic[i] * (double)mic[i]; } for (int i = 0; i < N; i++) pX += x[i] * x[i];
            if (pX < 1e-6 * N) { Array.Copy(mic, sale, B); return; }   // no suena nada
            Array.Copy(x, xr, N); Array.Clear(xi, 0, N); Fft(xr, xi, false); Sale(); double sp = 0, sb = 0, sy = 0; Array.Clear(br, 0, N); Array.Clear(bi, 0, N);
            for (int i = 0; i < B; i++) { double p = mic[i] - ar[L + i], q = mic[i] - ai[L + i]; br[L + i] = p; sale[i] = (float)q; sp += p * p; sb += q * q; sy += ai[L + i] * ai[L + i]; }
            // aprender
            Fft(br, bi, false); double med = 0, paso = MU * (aprendido ? Math.Max(0.02, Math.Min(1, 2.5 * fuga * sy / (sb + 1e-12))) : 1); for (int k = 0; k < M; k++) { double p = xr[k] * xr[k] + xi[k] * xi[k]; pot[k] = Math.Max(p, pot[k] * 0.9 + p * 0.1); med += pot[k]; } med /= M; Array.Clear(ar, 0, N); Array.Clear(ai, 0, N);
            for (int k = 0; k < M; k++) { double d = paso / (pot[k] + med * 0.01 + 1e-9), r = (xr[k] * br[k] + xi[k] * bi[k]) * d, m = (xr[k] * bi[k] - xi[k] * br[k]) * d; ar[k] = r; ai[k] = m; if (k > 0 && k < N / 2) { ar[N - k] = r; ai[N - k] = -m; } }
            Fft(ar, ai, true); for (int i = L; i < N; i++) ar[i] = 0; Array.Clear(ai, 0, N); Fft(ar, ai, false); for (int k = 0; k < M; k++) { w[0][k] += ar[k]; w[1][k] += ai[k]; }
            // ¿el que prueba lo hace mejor? pues se queda. ¿Mucho peor (estás cantando encima)? se olvida
            eP[vez % 16] = sp; eB[vez % 16] = sb; vez++; double tp = eP.Sum(), tb = eB.Sum(); if (vez >= 16 && sp < sb && tp < tb * 0.94) { Array.Copy(w[0], w[2], M); Array.Copy(w[1], w[3], M); aprendido = true; for (int i = 0; i < 16; i++) eB[i] = eP[i]; } else if (tp > tb * 1.6) { Array.Copy(w[2], w[0], M); Array.Copy(w[3], w[1], M); for (int i = 0; i < 16; i++) eP[i] = eB[i]; }
            if (!aprendido) return; if (sb > pM * 1.5) { Array.Copy(mic, sale, B); return; }   // si estorba más que ayuda, fuera
            if (sy > 1e-7 * B) { double q = sb / sy; fuga = q < fuga ? fuga * 0.8 + q * 0.2 : fuga * 1.004; fuga = Math.Min(1, fuga); Quita = -10 * Math.Log10(Math.Max(1e-6, fuga)); if (fuga < 0.35 && sb < sy * Math.Max(0.002, fuga * 2)) Array.Clear(sale, 0, B); }
            if (fuga > 0.4) Array.Copy(mic, sale, B);   // lo que queda es solo el resto del eco
        }
        public static double MU = 0.7;
    }

    public class EcoVivo
    {
        readonly Eco eco = new Eco(); readonly GrabaSonido suena; readonly long q0; readonly float[] mic = new float[Eco.B * 2], a = new float[Eco.B], b = new float[Eco.B], s = new float[Eco.B]; readonly int[] tr = new int[Eco.B * 8]; int hay; double hora; readonly Action<float[], int> sale;
        public Eco E => eco; public const double TARDA = 2.0 * Eco.B / Eco.HZ;
        public EcoVivo(Action<float[], int> sale) { this.sale = sale; q0 = GrabaSonido.Ahora100(); suena = new GrabaSonido(true, q0, 4); }
        public void Parar() => suena.Parar();
        /// n muestras del micro a 12 kHz; qpc = la hora de la primera
        public void Llega(float[] d, int n, long qpc)
        {
            for (int i = 0; i < n; i++)
            {
                if (hay == mic.Length)
                {   // el trozo más viejo: lo que sonaba entonces ya ha llegado seguro
                    Array.Clear(tr, 0, tr.Length); suena.Sumar(tr, hora); for (int k = 0; k < Eco.B; k++) { int t = 0; for (int j = 0; j < 8; j++) t += tr[k * 8 + j]; b[k] = t / (8 * 32768f); }
                    Array.Copy(mic, a, Eco.B); eco.Paso(a, b, s); sale(s, Eco.B); Array.Copy(mic, Eco.B, mic, 0, Eco.B); hay -= Eco.B; hora += Eco.B / (double)Eco.HZ;
                }
                if (i == 0) { double h = (qpc - q0) / 1e7 - hay / (double)Eco.HZ; if (Math.Abs(h - hora) > 0.03) hora = h; else hora += (h - hora) * 0.002; } mic[hay++] = d[i];
            }
        }
    }
}
