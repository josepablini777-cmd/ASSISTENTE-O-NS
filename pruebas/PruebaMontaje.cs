// Letra flotante, modo MONTAJE: hojas con los tres (cartel, postal, recortes), que nada se salga, cuánto tarda y quieto con epilepsia. No abre ventanas.
// Uso: bash pruebas/montaje.sh <carpeta nueva>. Hojas en <carpeta>\fotos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace Exe.Pruebas
{
    public static class PruebaMontaje
    {
        static int fallos; static void Ok(bool b, string t) { Console.WriteLine((b ? "ok    " : "FALLO ") + t); if (!b) fallos++; }
        static readonly string[] Frases = { "Otra noche sin dormir pensando en ti", "y el silencio me grita", "Corre", "No me digas que mañana será diferente porque ya no te creo nada", "We were dancing in the thunder", "¡Que se caiga el mundo!", "Bajo la lluvia encontré", "mi corazón de papel", "I'm falling once again into the dark", "la la la la", "東京の夜", "Fin" };
        static List<Letra.Linea> Lineas()
        {
            var l = new List<Letra.Linea>(); double t = 0; foreach (var f in Frases) { var li = new Letra.Linea { T = t, Texto = f }; int i = 0; double p = t; foreach (var w in f.Split(' ')) { li.Pals.Add((p, i)); p += 0.14 + w.Length * 0.05; i += w.Length + 1; } li.Fin = p; l.Add(li); t = p + 0.6; }
            return l;
        }
        static Bitmap Cuadro(LetraPintor p, LetraEstilo e, List<Letra.Linea> ls, int n, double seg, double t, int w, int h, float em, bool fondo)
        {
            var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) { if (fondo) using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(24, 26, 38), Color.FromArgb(150, 185, 210), 0f)) g.FillRectangle(br, 0, 0, w, h); p.Pintar(g, w, h, em, e, ls, n, seg, t, Color.Cyan); }
            return b;
        }
        static Rectangle Tinta(Bitmap b)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var v = new int[b.Width * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, v, 0, v.Length); b.UnlockBits(d);
            int x0 = 9999, x1 = -1, y0 = 9999, y1 = -1; for (int i = 0; i < v.Length; i++) if ((uint)v[i] >> 24 > 20) { int x = i % b.Width, y = i / b.Width; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1, y1);
        }
        [STAThread] static int Main(string[] a)
        {
            var sal = Path.GetFullPath(a[0]); Directory.CreateDirectory(sal); Programa.Iniciar(); LetraPintor.PruebaSkin = Environment.GetEnvironmentVariable("SKIN") ?? "SeaDrive"; App.Aj.Epilepsia = false; var ls = Lineas(); const int W = 998, H = 239; float em = 34 * 1.3f;
            foreach (var nom in a.Skip(1).Select(x => x.Replace("_", " ")))
            {
                var e = LetraEstilo.Hechos.First(x => x.Nombre == nom); em = 34 * e.Tam / 100f; int h = LetraPintor.Alto(e, em); using (var p = new LetraPintor())
                {
                    // 1) todas las frases ya cantadas, a la mitad de tamaño
                    using (var hoja = new Bitmap(W, h / 2 * 6)) using (var g = Graphics.FromImage(hoja)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; for (int i = 0; i < 12; i++) using (var b = Cuadro(p, e, ls, i, ls[i].Fin + 0.1, 1, W, h, em, true)) g.DrawImage(b, i % 2 * W / 2, i / 2 * (h / 2), W / 2, h / 2); hoja.Save(Path.Combine(sal, nom + "_frases.png")); }
                    // 2) una frase entera, por momentos
                    using (var hoja = new Bitmap(1500, h * 500 / W * 7)) using (var g = Graphics.FromImage(hoja)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; int al = h * 500 / W; for (int i = 0; i < 21; i++) { double s = ls[0].T + (ls[1].T - ls[0].T) * i / 20.5; using (var b = Cuadro(p, e, ls, 0, s, s, W, h, em, true)) g.DrawImage(b, i % 3 * 500, i / 3 * al, 500, al); } hoja.Save(Path.Combine(sal, nom + "_momentos.png")); }
                    // 3) que no toque los bordes en ningún momento (mirado cada 40 ms)
                    var peor = new List<string>(); for (int i = 0; i < ls.Count; i++) for (double s = ls[i].T; s < (i + 1 < ls.Count ? ls[i + 1].T : ls[i].Fin + 1); s += 0.08) using (var b = Cuadro(p, e, ls, i, s, s, W, h, em, false)) { var r = Tinta(b); if (!r.IsEmpty && (r.Left < 1 || r.Top < 1 || r.Right > W - 3 || r.Bottom > h - 3)) { peor.Add($"«{Frases[i]}» {s - ls[i].T:0.00}s {r}"); break; } }
                    Ok(peor.Count == 0, nom + ": nada se sale " + string.Join(" | ", peor));
                    // 4) al empezar la siguiente ya no queda nada, y nada desaparece a mitad de cantarla
                    using (var b = Cuadro(p, e, ls, 0, ls[1].T - 0.005, 1, W, h, em, false)) Ok(LetraPintor.Sigue(e.Corte) || Tinta(b).IsEmpty, nom + ": se ha ido antes de la siguiente"); using (var b = Cuadro(p, e, ls, 0, ls[0].Fin, 1, W, h, em, false)) Ok(!Tinta(b).IsEmpty, nom + ": sigue entera al acabar de cantarla");
                    // 5) cuánto tarda (con la frase ya hecha)
                    using (var b = new Bitmap(W, h, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b)) { p.Pintar(g, W, h, em, e, ls, 3, ls[3].Fin, 1, Color.Cyan); var yo = Process.GetCurrentProcess(); var c0 = yo.TotalProcessorTime; for (int i = 0; i < 200; i++) { g.Clear(Color.Transparent); p.Pintar(g, W, h, em, e, ls, 3, ls[3].T + i * 0.02, i * 0.02, Color.Cyan); } yo.Refresh(); double ms = (yo.TotalProcessorTime - c0).TotalMilliseconds / 200; Ok(ms < 10, $"{nom}: {ms:0.0} ms de procesador por cuadro"); }
                    // 6) con epilepsia, ya cantada, el dibujo no cambia
                    App.Aj.Epilepsia = true; double z = ls[3].Fin; using (var b = Cuadro(p, e, ls, 3, z + 0.02, 1, W, h, em, false)) using (var c = Cuadro(p, e, ls, 3, z + 0.2, 7.3, W, h, em, false)) { bool ig = true; for (int y = 0; y < h && ig; y += 2) for (int x = 0; x < W; x += 2) if (b.GetPixel(x, y) != c.GetPixel(x, y)) { ig = false; break; } Ok(ig, nom + ": quieta con epilepsia"); } App.Aj.Epilepsia = false;
                }
            }
            if (a.Contains("DIÁLOGO")) { var e = LetraEstilo.Hechos.First(x => x.Nombre == "DIÁLOGO"); var sk = App.OrdenSkins.ToList(); em = 34 * e.Tam / 100f; int h = LetraPintor.Alto(e, em), al = h * 400 / W; using (var hoja = new Bitmap(1600, al * ((sk.Count + 3) / 4))) using (var g = Graphics.FromImage(hoja)) using (var p = new LetraPintor()) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; for (int i = 0; i < sk.Count; i++) { LetraPintor.PruebaSkin = sk[i]; using (var b = Cuadro(p, e, ls, 0, ls[0].Fin, 1, W, h, em, true)) g.DrawImage(b, i % 4 * 400, i / 4 * al, 400, al); } hoja.Save(Path.Combine(sal, "caras.png")); } }
            Console.WriteLine("fallos: " + fallos); return fallos;
        }
    }
}
