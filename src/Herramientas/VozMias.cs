// TUS PROPIAS VOCES Y «¿CÓMO SUENO?» (28/12/2026). Dos cosas dentro de Tu voz en directo (VozViva.cs):
//   - LAS TUYAS > HACER UNA: unas barras (grave/aguda, robot, eco...) que se convierten en los mismos pasos que las demás voces (Nucleo\VozEfectos.cs). Si la voz está encendida, se oye mientras se arrastra. Se guardan en vozmias.json.
//   - ¿CÓMO SUENO?: graba 4 segundos en la memoria (nunca en un archivo) y te los pone con la voz elegida; al cambiar de voz, los vuelve a poner sin hablar otra vez. Para probar sin cable, sin amigos y sin que pite.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class VozMias
    {
        public class Mia { public string Id = "", Nombre = ""; public int[] P = new int[N_]; } public class Datos { public List<Mia> L = new List<Mia>(); }
        static Datos d; public static Datos D_ { get { if (d == null) { d = Almacen.Leer<Datos>("vozmias.json"); d.L.RemoveAll(m => m == null || string.IsNullOrEmpty(m.Id)); foreach (var m in d.L) { var p = m.P ?? new int[0]; Array.Resize(ref p, N_); for (int i = 0; i < N_; i++) p[i] = Math.Max(Barras[i].min, Math.Min(Barras[i].max, p[i])); m.P = p; } } return d; } } static void Guarda() => Almacen.Guardar("vozmias.json", D_); public const int MAX = 40;
        const int N_ = 11; public static readonly (string n, string izq, string der, int min, int max)[] Barras = { ("TONO", "grave", "aguda", -12, 12), ("TAMAÑO", "gigante", "ratoncito", -10, 10), ("ROBOT", "", "", 0, 100), ("ROTA", "", "", 0, 100), ("8 BITS", "", "", 0, 100), ("POR UN TELÉFONO", "", "", 0, 100), ("CUEVA", "", "", 0, 100), ("TEMBLOR", "", "", 0, 100), ("SOIS VARIOS", "", "", 0, 100), ("AUTOTUNE", "", "", 0, 100), ("SUSURRO", "", "", 0, 100) };
        /// las barras → los pasos de la voz. Lo que está a cero no se pone
        public static object[] Pasos(int[] p)
        {
            if (p.Length < N_) Array.Resize(ref p, N_); var l = new List<object[]>(); double Q(int i) => p[i] / 100.0; double gan = 1; if (p[0] != 0 || p[1] != 0 || p[9] > 0) l.Add(new object[] { "tono", Math.Pow(2, p[0] / 12.0), Math.Pow(2, p[1] / 14.0), Q(9) }); if (p[10] > 0) l.Add(new object[] { "susurro", Q(10) });
            if (p[2] > 0) l.Add(new object[] { "anillo", 45 + 60 * Q(2), 0.25 + 0.7 * Q(2) }); if (p[8] > 0) { l.Add(new object[] { "coro", 1.0, 1 - 0.4 * Q(8), new object[] { new object[] { 14.0, 0.75 * Q(8), 0.7, 0.8 }, new object[] { 27.0, 0.65 * Q(8), 1.1, 0.9 }, new object[] { 41.0, 0.5 * Q(8), 0.4, 1.0 } } }); }
            if (p[3] > 0) { double k = 1 + 9 * Q(3); l.Add(new object[] { "dist", k }); gan *= Math.Pow(0.2 * Math.Tanh(k) / Math.Tanh(k * 0.2), 0.9); }   // romperla la sube: se baja lo mismo
            if (p[4] > 0) l.Add(new object[] { "bits", 9 - 5.5 * Q(4), (double)(1 + (int)(7 * Q(4))) }); if (p[5] > 0) { l.Add(new object[] { "hp", 100 + 600 * Q(5) }); l.Add(new object[] { "lp", 9000 * Math.Pow(0.3, Q(5)) }); gan *= 1 + 0.5 * Q(5); }
            if (p[7] > 0) { l.Add(new object[] { "vibrato", 5.5, 0.7 * Q(7) }); l.Add(new object[] { "tremolo", 6.0, 0.5 * Q(7) }); } if (p[6] > 0) l.Add(new object[] { "eco", 1.0, 1 - 0.3 * Q(6), new object[] { new object[] { 60 + 100 * Q(6), 0.55 * Q(6), }, new object[] { 130 + 210 * Q(6), 0.4 * Q(6) }, new object[] { 210 + 330 * Q(6), 0.25 * Q(6) }, new object[] { 310 + 460 * Q(6), 0.14 * Q(6) } } });
            if (Math.Abs(gan - 1) > 0.01) l.Add(new object[] { "gan", gan }); return l.ToArray();
        }
        public static VozLista.Voz De(string id) { var m = id != null && id.StartsWith("mia_") ? D_.L.FirstOrDefault(x => x.Id == id) : null; return m == null ? null : new VozLista.Voz { Id = m.Id, Nombre = m.Nombre, Cat = "mias", Pasos = Pasos(m.P) }; }
        static Vista V => VozViva.V; static Mia edita; static bool seguro;
        // ---- la lista ----
        public static int Lista(int y, int w)
        {
            V.B("HACER UNA", 4, y, 150, 34, () => Nueva(null), 9.5); if (D_.L.Count == 0) { V.Parrafo("Mueve unas barras y sale una voz que no tiene nadie. Se guarda aquí.", 166, y + 8, w - 170, 10, Vista.Gris); return y + 46; } y += 42; int c = 0, bw = (w - 18) / 3; foreach (var m in D_.L.ToList()) { var q = m; int bx = 4 + c % 3 * (bw + 6), by = y + c / 3 * 40; V.B(m.Nombre, bx, by, bw - 34, 34, () => VozViva.Pon(q.Id), 9, VozViva.D_.Voz == m.Id); V.B("✎", bx + bw - 32, by, 30, 34, () => Abrir(q), 10); c++; } return y + (c + 2) / 3 * 40;
        }
        public static void Nueva(int[] p) { if (D_.L.Count >= MAX) { V.Di("Ya tienes " + MAX + " voces: borra alguna.", true); return; } int n = 1; while (D_.L.Any(x => x.Nombre == "Mi voz " + n)) n++; var m = new Mia { Id = "mia_" + Guid.NewGuid().ToString("N").Substring(0, 8), Nombre = "Mi voz " + n }; if (p != null) m.P = (int[])p.Clone(); else m.P[0] = 4; D_.L.Add(m); Guarda(); Abrir(m); }
        static void Abrir(Mia m) { edita = m; seguro = false; VozViva.D_.Cat = "mias"; V.Sitio = "mia"; VozViva.Pon(m.Id); }
        // ---- el editor ----
        public static void Editor(int y, int w)
        {
            var m = edita; if (m == null || !D_.L.Contains(m)) { V.Sitio = ""; VozViva.Construir(); return; }
            V.Caja("nombre", m.Nombre, "ponle nombre", 4, y, 260, 22, t => { m.Nombre = t.Trim() == "" ? "Sin nombre" : t.Trim(); Guarda(); }); V.B("AL AZAR", 274, y, 100, 30, () => { Azar(m); VozViva.Pon(m.Id); }, 9); V.B(seguro ? "¿SEGURO?" : "BORRAR", 380, y, 100, 30, () => { if (!seguro) { seguro = true; V.Construir(); return; } D_.L.Remove(m); Guarda(); seguro = false; edita = null; V.Sitio = ""; VozViva.Pon("chica"); }, 9); V.B("LISTO", 486, y, w - 486, 30, () => { V.Sitio = ""; V.Construir(); }, 9, true); y += 42;
            for (int i = 0; i < N_; i++) { Barra(m, i, y, w); y += 29; } y += 4; Probador(y, w); }
        public static void Azar(Mia m) { var r = new Random(Guid.NewGuid().GetHashCode()); m.P = new int[N_]; m.P[0] = r.Next(-9, 10); m.P[1] = Math.Max(-10, Math.Min(10, m.P[0] / 2 + r.Next(-4, 5))); foreach (var i in Enumerable.Range(2, N_ - 2).OrderBy(_ => r.Next()).Take(r.Next(1, 4))) m.P[i] = r.Next(20, 85); Guarda(); }
        static void Barra(Mia m, int i, int y, int w)
        {
            var b = Barras[i]; V.T(b.n, 6, y + 5, 150, 20, 9, Vista.Blanco, true); int x0 = 160, an = w - x0 - 70; const int M = 10; Lienzo c = null; float X(double v) => (float)(M + (v - b.min) / (b.max - b.min) * (an - 2 * M)); string Dice() => m.P[i] == 0 ? "nada" : (b.min < 0 && m.P[i] > 0 ? "+" : "") + m.P[i];
            c = V.Pinta(x0, y, an, 28, g => { float cy = 14, x = X(m.P[i]), z = X(Math.Max(b.min, 0)); if (b.izq != "") { using (var f = new Font("Arial", 11, GraphicsUnit.Pixel)) using (var br = new SolidBrush(Color.FromArgb(150, Vista.Gris))) { g.DrawString(b.izq, f, br, M - 4, 16); var s = g.MeasureString(b.der, f); g.DrawString(b.der, f, br, an - M - s.Width + 4, 16); } cy = 9; } using (var p = new Pen(Tema.TC(70), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, M, cy, an - M, cy); if (Math.Abs(x - z) > 1) using (var p = new Pen(Vista.Acento, 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, z, cy, x, cy); using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, x - 7, cy - 7, 14, 14); });
            var dice = V.T(Dice(), w - 62, y + 5, 60, 20, 9, Vista.Acento, true); c.Cursor = Cursors.Hand; bool baja = false; void Va(int px) { double q = (px / App.K - M) / (an - 2 * M); int v = (int)Math.Round(b.min + Math.Max(0, Math.Min(1, q)) * (b.max - b.min)); if (b.max == 100) v = v < 4 ? 0 : v; if (v == m.P[i]) return; m.P[i] = v; dice.Text = Dice(); c.Invalidate(); VozViva.Refresca(); }
            c.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { baja = true; Va(e.X); } else if (e.Button == MouseButtons.Right) { m.P[i] = 0; dice.Text = Dice(); c.Invalidate(); VozViva.Refresca(); Guarda(); Otra(); } }; c.MouseMove += (s, e) => { if (baja) Va(e.X); }; c.MouseUp += (s, e) => { if (!baja) return; baja = false; Guarda(); Otra(); };
        }
        // ---- ¿cómo sueno? ----
        public const int SEG = 4; static float[] clip; static int va, total; static volatile float[] suena; static Oreja oreja; static Altavoz alt; static Timer reloj; static volatile int fase; static Label dice; static Lienzo tira; public static int Fase => fase; public static float[] Suena => suena;   // fase: 0 nada, 1 grabando, 2 sonando
        public static Func<int, float[]> PruebaMicro; public static bool HayClip => clip != null;
        public static void Probador(int y, int w)
        {
            V.B(fase == 1 ? "HABLA…" : clip == null ? "¿CÓMO SUENO?" : "GRABAR OTRA", 4, y, 150, 32, Grabar, 9.5, fase == 1); if (clip != null && fase != 1) V.B(fase == 2 ? "PARAR" : "OÍRLO", 160, y, 100, 32, () => { if (fase == 2) Parar(); else Oir(); V.Construir(); }, 9.5, fase == 2); int x = clip != null && fase != 1 ? 270 : 166;
            dice = V.T(Texto(), x, y + 2, w - x, 18, 9, Vista.Gris); tira = V.Pinta(x + 2, y + 22, w - x - 8, 8, g => { int an = w - x - 8; using (var b = new SolidBrush(Tema.TC(45))) g.FillRectangle(b, 0, 0, an, 8); if (fase != 0 && total > 0) using (var b = new SolidBrush(fase == 1 ? Vista.Rojo : Vista.Verde)) g.FillRectangle(b, 0, 0, an * Math.Min(1f, va / (float)total), 8); });
        }
        static string Texto() => fase == 1 ? "Di algo: te escucho " + SEG + " segundos." : fase == 2 ? "Así te oyen." : clip == null ? "Hablas " + SEG + " segundos y te lo pongo con esta voz. No se guarda." : "Cambia de voz y te lo pongo otra vez, sin hablar.";
        public static void Grabar()
        {
            Parar(); clip = null; var f = new float[SEG * 48000]; total = f.Length; va = 0; if (PruebaMicro != null) { var q = PruebaMicro(total); Array.Copy(q, f, Math.Min(q.Length, total)); va = total; } else { var mi = VozViva.MicroBueno(); if (mi == null) { V.Di("No encuentro ningún micro enchufado.", true); return; } oreja = new Oreja((b, n) => { for (int i = 0; i < n && va < total; i++) f[va++] = (b[i * 2] + b[i * 2 + 1]) / 65536f; }, mi); }
            fase = 1; graba = f; sinNada = App.Ahora; Late(); V.Construir();
        }
        static float[] graba; static long sinNada;
        static void Late() { if (reloj == null) { reloj = new Timer { Interval = 50 }; reloj.Tick += (s, e) => { try { Tic(); } catch (Exception ex) { App.Log("cómo sueno", ex); Parar(); } }; } reloj.Start(); }
        static void Tic()
        {
            tira?.Invalidate(); if (fase == 1 && va >= total) { oreja?.Parar(); oreja = null; fase = 0; if (graba.Max(x => Math.Abs(x)) < 0.003f) { graba = null; V.Di("No te he oído nada. ¿El micro está silenciado?", true); V.Construir(); return; } clip = graba; graba = null; V.Di("", false); Oir(); V.Construir(); }
            else if (fase == 1 && va == 0 && App.Ahora - sinNada > 4000) { Parar(); V.Di("No puedo oír tu micro. Mira que esté enchufado y que Windows deje usarlo.", true); V.Construir(); }
            else if (fase == 2 && va >= total) { Parar(); if (V.SeVe) V.Construir(); }
        }
        /// lo grabado, pasado por la voz de ahora
        public static float[] Pasar(float[] c, VozLista.Voz voz, int semis, QuitaRuido qr) { var x = new float[c.Length + 36000]; Array.Copy(c, x, c.Length); var f = new VozEfectos(voz, semis); var t = new float[480]; for (int i = 0; i + 480 <= x.Length; i += 480) { Array.Copy(x, i, t, 0, 480); qr?.Va(t, 480); f.Va(t, 480); Array.Copy(t, 0, x, i, 480); } return x; }
        public static void Oir()
        {
            if (clip == null) return; Parar(); var x = Pasar(clip, VozLista.De(VozViva.D_.Voz), VozViva.D_.Semis, VozViva.OtroQuita()); suena = x; total = x.Length; va = 0; fase = 2; if (!Lab.Prueba) alt = new Altavoz((b, n) => { var s = suena; for (int i = 0; i < n; i++) { float v = s != null && va < s.Length ? s[va++] : 0; b[i * 2] = b[i * 2 + 1] = (short)(Math.Max(-1f, Math.Min(1f, v)) * 32767); } }); Late();
        }
        /// al cambiar de voz, lo mismo otra vez con la nueva (si ya hay algo grabado)
        public static void Otra() { if (clip != null && fase != 1 && V.SeVe && !VozViva.Viva) { Oir(); V.Construir(); } }
        public static void Parar() { oreja?.Parar(); oreja = null; alt?.Parar(); alt = null; suena = null; graba = null; fase = 0; reloj?.Stop(); }
        public static void CerrarTodo() { Parar(); clip = null; }
    }
}
