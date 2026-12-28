// LO QUE ACABAN DE DECIR (28/12/2026; Botonera de sonidos): recuerda en la memoria los últimos 20 segundos de tus amigos (o de lo que suene, si no hay programa de hablar abierto). GUARDAR LO ÚLTIMO enseña la onda, marcas el trozo y es un botón más.
// Apagado de serie. Nada va al disco hasta que se guarda; al apagarlo o cerrar c00lgui se olvida.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Ultimo
    {
        public const int SEG = 20, HZ = 48000; static GrabaSonido graba; static long q0; static int pid, mira; static System.Windows.Forms.Timer reloj; public static bool Recuerda => reloj != null && reloj.Enabled; public static bool DeAmigos => pid != 0; public static Func<short[]> PruebaCoge;
        public static short[] Cogido { get; private set; } public static double A, B; static double[] onda = new double[0];
        public static void Poner(bool si) { if (si == Recuerda) return; if (!si) { reloj.Stop(); graba?.Parar(); graba = null; pid = 0; return; } q0 = GrabaSonido.Ahora100(); mira = App.Ahora - 9999; if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 1000 }; reloj.Tick += (s, e) => Mira(); } reloj.Start(); Mira(); }
        static void Mira()
        {
            if (Lab.Prueba) return; if (graba != null && unchecked(App.Ahora - mira) < 5000) return; mira = App.Ahora; int p = pid != 0 && SonidoDe.Vivo(pid) ? pid : SonidoDe.PidAmigos(); if (graba != null && p == pid) return; pid = p; graba?.Parar(); graba = p != 0 ? new GrabaSonido(p, false, q0, SEG + 2) : new GrabaSonido(true, q0, SEG + 2);
        }
        static string Que(short[] s) { Cogido = s; Mide(); return ""; }
        /// coge los últimos segundos y marca solo la última frase. "" = bien
        public static string Coger()
        {
            short[] s; if (PruebaCoge != null) s = PruebaCoge(); else { if (graba == null) return "Todavía no he oído nada."; var a = new int[SEG * HZ * 2]; graba.Sumar(a, (GrabaSonido.Ahora100() - q0) / 1e7 - SEG - 0.1); s = a.Select(v => (short)Math.Max(-32768, Math.Min(32767, v))).ToArray(); } if (!s.Any(v => Math.Abs((int)v) > 200)) return "En los últimos " + SEG + " segundos no ha sonado nada."; return Que(s);
        }
        static void Mide()
        {
            int n = 400, t = Cogido.Length / 2 / n; onda = new double[n]; for (int i = 0; i < n; i++) { int m = 0; for (int j = i * t; j < (i + 1) * t; j += 3) m = Math.Max(m, Math.Abs((int)Cogido[j * 2])); onda[i] = m / 32768.0; } double pi = onda.Max(), u = Math.Max(0.01, pi * 0.12); int b = n - 1; while (b > 0 && onda[b] < u) b--; int a = b, hueco = 0; while (a > 0 && hueco < 14 && b - a < 160) { a--; hueco = onda[a] < u ? hueco + 1 : 0; } a += hueco;
            double s = SEG / (double)n; A = Math.Max(0, a * s - 0.12); B = Math.Min(SEG, (b + 1) * s + 0.2);
        }
        /// el trozo marcado, con los bordes suaves
        public static short[] Trozo() { int a = (int)(A * HZ), n = Math.Max(1, (int)((B - A) * HZ)); n = Math.Min(n, Cogido.Length / 2 - a); var r = new short[n * 2]; for (int i = 0; i < n; i++) { double g = Math.Min(1, Math.Min(i, n - i) / (HZ * 0.02)); r[i * 2] = (short)(Cogido[(a + i) * 2] * g); r[i * 2 + 1] = (short)(Cogido[(a + i) * 2 + 1] * g); } return r; }
        public static void Soltar() { Cogido = null; onda = new double[0]; }
        public static void Wav(string f, short[] s) { using (var w = new BinaryWriter(File.Create(f))) { int l = s.Length * 2; w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + l); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(HZ); w.Write(HZ * 4); w.Write((short)4); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(l); var b = new byte[l]; Buffer.BlockCopy(s, 0, b, 0, l); w.Write(b); } }
        /// la onda para marcar con el ratón: se arrastra un borde, o se marca un trozo nuevo
        public static void Dibuja(Vista v, int x, int y, int w, Action cambia)
        {
            Lienzo c = null; int coge = 0; double ini = 0; c = v.Pinta(x, y, w, 76, g =>
            {
                using (var f = new SolidBrush(Tema.TC(28))) g.FillRectangle(f, 0, 0, w, 76); float xa = (float)(A / SEG * w), xb = (float)(B / SEG * w); using (var m = new SolidBrush(Tema.TC(60))) g.FillRectangle(m, xa, 0, xb - xa, 76); using (var si = new SolidBrush(Tema.TC(255))) using (var no = new SolidBrush(Color.FromArgb(120, 140, 140, 150))) for (int i = 0; i < onda.Length; i++) { float px = i * w / (float)onda.Length, h = (float)Math.Max(1.5, Math.Sqrt(onda[i]) * 68), se = i * SEG / (float)onda.Length; g.FillRectangle(se >= A && se <= B ? si : no, px, 38 - h / 2, Math.Max(1, w / (float)onda.Length - 0.4f), h); }
                foreach (var q in new[] { xa, xb }) { g.FillRectangle(Brushes.White, q - 1.5f, 0, 3, 76); g.FillEllipse(Brushes.White, q - 5, 33, 10, 10); }
            }); c.Cursor = Cursors.IBeam; double En(int px) => Math.Max(0, Math.Min(SEG, px / App.K / w * SEG));
            c.MouseDown += (s, e) => { double t = En(e.X), cerca = 9.0 / w * SEG; coge = Math.Abs(t - A) < cerca ? 1 : Math.Abs(t - B) < cerca ? 2 : 3; ini = t; }; c.MouseMove += (s, e) => { if (coge == 0) return; double t = En(e.X); if (coge == 1) A = Math.Min(t, B - 0.2); else if (coge == 2) B = Math.Max(t, A + 0.2); else if (Math.Abs(t - ini) > 0.15) { A = Math.Min(t, ini); B = Math.Max(t, ini); if (B - A < 0.2) B = Math.Min(SEG, A + 0.2); } A = Math.Max(0, A); B = Math.Min(SEG, B); c.Invalidate(); }; c.MouseUp += (s, e) => { coge = 0; cambia(); };
        }
    }
}
