// Dibujos del personaje de la barra (FUTURO #9), segunda versión. Sustituye a RecortarSentado.cs (que dejaba halos).
//   SeaDrive: su GIF es pixel art de 105x105 ampliado a 250 (cuadrícula de 2,38). Aquí se recupera el tamaño original, se quita
//     el blanco de fuera y los huecos encerrados, y se dibujan las caras: mira a los lados, ojos cerrados, contenta y hablando.
//       Recortar2.exe seadrive <carpeta con los fotogramas del GIF f_01.png...> <salida>
//   Static Miku: fotogramas del videoclip a 1080p. El fondo se rellena desde el borde hasta tropezar con el contorno negro
//     (lo de fuera del contorno, halo de la tele incluido, se va) y se reduce al final: bordes suaves.
//       Recortar2.exe contorno <carpeta> <x,y,w,h> <salida> <prefijo> <alto> <negro 0..255> <cierre px>
// Compilar: compilar.ps1 -Salida pruebas\bin\Recortar2.exe -Extra herramientas_port\RecortarSentado2.cs -Main Exe.Pruebas.RecortarSentado2 -Consola
// Fotogramas: ffmpeg -i skins\seadrive\seadrive.gif -fps_mode passthrough f_%02d.png
//             ffmpeg -ss 31.8 -i <videoclip> -t 4 -r 12 f_%02d.png
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Exe.Pruebas
{
    public static class RecortarSentado2
    {
        public static int Main(string[] a)
        {
            if (a.Length >= 3 && a[0] == "seadrive") { SeaDrive(a[1], a[2]); return 0; }
            if (a.Length >= 8 && a[0] == "contorno")
            {
                var r = a[2].Split(',').Select(int.Parse).ToArray();
                Contorno(a[1], new Rectangle(r[0], r[1], r[2], r[3]), a[3], a[4], int.Parse(a[5]), int.Parse(a[6]), int.Parse(a[7])); return 0;
            }
            Console.WriteLine("ver la cabecera del archivo"); return 1;
        }

        // ---------------- SeaDrive ----------------
        const int N = 107;
        static void SeaDrive(string ent, string sal)
        {
            Directory.CreateDirectory(sal);
            foreach (var v in Directory.GetFiles(sal, "*.png")) File.Delete(v);
            int[] cuales = { 1, 5, 10, 14 };   // los 4 dibujos distintos del GIF
            for (int n = 0; n < 4; n++)
            {
                var px = Nativo(Path.Combine(ent, $"f_{cuales[n]:00}.png"));
                int eo = n == 0 ? 0 : -2, eb = n == 0 ? 0 : -3;   // en los otros tres la cabeza está más arriba
                foreach (var ojos in new[] { "normal", "izq", "der", "cerrados", "feliz" })
                    foreach (var habla in new[] { false, true })
                    {
                        var o = (int[])px.Clone();
                        Ojos(o, ojos, eo);
                        if (habla) Boca(o, eb);
                        Fondo(o);
                        using (var b = new Bitmap(N, N, PixelFormat.Format32bppArgb))
                        {
                            Escribir(b, o);
                            using (var c = b.Clone(new Rectangle(17, 0, 73, N - 1), PixelFormat.Format32bppArgb))
                                c.Save(Path.Combine(sal, $"{ojos}{(habla ? "-habla" : "")}_{n:00}.png"), ImageFormat.Png);
                        }
                    }
            }
        }
        static int[] Nativo(string f)
        {
            const double s = 2.380, ox = 0.8 - s, oy = 0.2 - s;
            var o = new int[N * N];
            using (var org = new Bitmap(f)) using (var b = org.Clone(new Rectangle(0, 0, org.Width, org.Height), PixelFormat.Format32bppArgb))
            {
                var p = Leer(b); int w = b.Width, h = b.Height;
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    var cta = new Dictionary<int, int>();
                    for (int j = (int)Math.Round(oy + y * s); j < (int)Math.Round(oy + (y + 1) * s); j++)
                        for (int i = (int)Math.Round(ox + x * s); i < (int)Math.Round(ox + (x + 1) * s); i++)
                            if (i >= 0 && j >= 0 && i < w && j < h) { cta.TryGetValue(p[j * w + i], out int v); cta[p[j * w + i]] = v + 1; }
                    int c = cta.Count > 0 ? cta.OrderByDescending(q => q.Value).First().Key : -1;
                    o[y * N + x] = ((c >> 24) & 255) < 128 ? -1 : c;
                }
            }
            return o;
        }
        const int Blanco = -1, Verde = unchecked((int)0xFF0B6B14), Gris = unchecked((int)0xFF93A3B8), Rojo = unchecked((int)0xFF8C2F3A), Lengua = unchecked((int)0xFFE8796A);
        static bool EsVerde(int c) { int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255; return g > r + 12 && g > b + 12; }
        static void Ojos(int[] o, string cual, int dy)
        {
            if (cual == "normal") return;
            foreach (int x0 in new[] { 41, 59 })
            {
                if (cual == "izq" || cual == "der")
                {
                    int d = cual == "izq" ? -1 : 1;
                    for (int y = 39 + dy; y <= 46 + dy; y++)
                    {
                        var fila = new int[6]; for (int i = 0; i < 6; i++) fila[i] = o[y * N + x0 + i];
                        for (int i = 0; i < 6; i++) o[y * N + x0 + i] = Blanco;
                        for (int i = 0; i < 6; i++) o[y * N + x0 + i + d] = fila[i];
                    }
                    continue;
                }
                // cerrados o contentos: fuera el ojo (arriba se funde con la sombra del flequillo) y una rayita
                for (int y = 37 + dy; y <= 46 + dy; y++)
                    for (int x = x0 - 1; x <= x0 + 6; x++)
                        if (y >= 39 + dy) { if (EsVerde(o[y * N + x]) || (x >= x0 && x < x0 + 6)) o[y * N + x] = Blanco; }
                        else if (EsVerde(o[y * N + x])) o[y * N + x] = Blanco;
                void P(int x, int y) => o[(y + dy) * N + x0 + x] = Verde;
                if (cual == "cerrados") { P(0, 42); P(1, 43); P(2, 43); P(3, 43); P(4, 43); P(5, 42); }
                else { P(0, 43); P(0, 42); P(1, 41); P(2, 40); P(3, 40); P(4, 41); P(5, 42); P(5, 43); }
            }
        }
        static void Boca(int[] o, int dy)
        {
            void P(int x, int y, int c) => o[(y + dy) * N + x] = c;
            for (int x = 49; x <= 56; x++) { P(x, 49, Blanco); P(x, 50, Blanco); }
            for (int x = 50; x <= 55; x++) P(x, 49, Gris);
            for (int x = 51; x <= 54; x++) P(x, 50, Rojo);
            P(50, 50, Gris); P(55, 50, Gris); P(51, 51, Gris); P(54, 51, Gris); P(52, 51, Lengua); P(53, 51, Lengua);
        }
        // fuera el blanco: desde el borde, y los dos huecos encerrados (entre el pelo y el brazo, y sobre la diadema)
        static void Fondo(int[] o)
        {
            bool B(int c) => ((c >> 16) & 255) > 225 && ((c >> 8) & 255) > 225 && (c & 255) > 225;
            var pila = new Stack<int>(); var f = new bool[N * N];
            void Meter(int x, int y) { if (x < 0 || y < 0 || x >= N || y >= N) return; int i = y * N + x; if (!f[i] && B(o[i])) { f[i] = true; pila.Push(i); } }
            for (int i = 0; i < N; i++) { Meter(i, 0); Meter(i, N - 1); Meter(0, i); Meter(N - 1, i); }
            void Vaciar() { while (pila.Count > 0) { int i = pila.Pop(), x = i % N, y = i / N; Meter(x - 1, y); Meter(x + 1, y); Meter(x, y - 1); Meter(x, y + 1); } }
            Vaciar();
            // hueco del brazo: x 34..42, y 53..60. Se entra por cada blanco de esa caja (la manga blanca queda más abajo)
            for (int y = 51; y <= 58; y++) for (int x = 34; x <= 43; x++) if (B(o[y * N + x]) && !f[y * N + x]) MancharPequena(o, f, x, y, B);
            for (int y = 10; y <= 15; y++) for (int x = 38; x <= 46; x++) if (B(o[y * N + x]) && !f[y * N + x]) MancharPequena(o, f, x, y, B);
            for (int i = 0; i < f.Length; i++) if (f[i]) o[i] = 0;
        }
        // una mancha blanca encerrada solo se quita si es pequeña (la cara y el pelo son una mancha enorme)
        static void MancharPequena(int[] o, bool[] f, int x0, int y0, Func<int, bool> B)
        {
            var v = new HashSet<int> { y0 * N + x0 }; var q = new Queue<int>(v);
            while (q.Count > 0) { int i = q.Dequeue(); foreach (int j in new[] { i - 1, i + 1, i - N, i + N }) if (j >= 0 && j < o.Length && !f[j] && B(o[j]) && v.Add(j)) q.Enqueue(j); if (v.Count > 90) return; }
            foreach (int i in v) f[i] = true;
        }

        // ---------------- contorno negro ----------------
        static void Contorno(string ent, Rectangle r, string sal, string pre, int alto, int negro, int cierre)
        {
            Directory.CreateDirectory(sal);
            foreach (var v in Directory.GetFiles(sal, pre + "_*.png")) File.Delete(v);
            var todos = new List<(int[] px, bool[] m)>(); var union = Rectangle.Empty;
            int w = r.Width, h = r.Height;
            foreach (var f in Directory.GetFiles(ent, "*.png").OrderBy(x => x))
                using (var org = new Bitmap(f)) using (var c = org.Clone(r, PixelFormat.Format32bppArgb))
                {
                    var px = Leer(c); var osc = new bool[w * h];
                    for (int i = 0; i < osc.Length; i++)
                    {
                        int R = (px[i] >> 16) & 255, G = (px[i] >> 8) & 255, B = px[i] & 255;
                        osc[i] = Math.Max(R, Math.Max(G, B)) < negro || (R < 95 && G < 80 && B > R + 25);   // negro, o el azul de la chaqueta (a la derecha no tiene raya negra)
                    }
                    // el contorno, engordado para tapar sus huecos; se rellena desde fuera y luego se recupera lo engordado
                    var fuera = Rellenar(Crecer(osc, w, h, cierre), w, h);
                    var gordo = Crecer(fuera, w, h, cierre);
                    var m = new bool[w * h];
                    for (int i = 0; i < m.Length; i++) m[i] = !(gordo[i] && !osc[i]) && !fuera[i];
                    m = Crecer(m.Select(z => !z).ToArray(), w, h, 1).Select(z => !z).ToArray();   // un píxel menos: el filo sucio del contorno
                    m = MasGrande(m, w, h);
                    var caja = Caja(m, w, h); union = union.IsEmpty ? caja : Rectangle.Union(union, caja);
                    todos.Add((px, m));
                }
            union.Inflate(3, 3); union.Intersect(new Rectangle(0, 0, w, h));
            int ancho = (int)Math.Round(union.Width * (double)alto / union.Height), n = 0;
            foreach (var (px, m) in todos)
            {
                // reducir por áreas con el alfa multiplicado: borde suave y sin colores de fuera
                var o = new int[ancho * alto]; double k = union.Height / (double)alto;
                for (int y = 0; y < alto; y++) for (int x = 0; x < ancho; x++)
                {
                    double A = 0, R = 0, G = 0, B = 0, T = 0;
                    for (int j = (int)(y * k); j < (y + 1) * k; j++) for (int i = (int)(x * k); i < (x + 1) * k; i++)
                    {
                        double p = (Math.Min(j + 1, (y + 1) * k) - Math.Max(j, y * k)) * (Math.Min(i + 1, (x + 1) * k) - Math.Max(i, x * k));
                        int X = union.X + i, Y = union.Y + j; T += p; if (X >= w || Y >= h) continue;
                        int q = Y * w + X; if (!m[q]) continue;
                        A += p; R += p * ((px[q] >> 16) & 255); G += p * ((px[q] >> 8) & 255); B += p * (px[q] & 255);
                    }
                    if (A > 0) o[y * ancho + x] = (int)Math.Round(255 * A / T) << 24 | (int)(R / A) << 16 | (int)(G / A) << 8 | (int)(B / A);
                }
                using (var b = new Bitmap(ancho, alto, PixelFormat.Format32bppArgb)) { Escribir(b, o); b.Save(Path.Combine(sal, $"{pre}_{n++:00}.png"), ImageFormat.Png); }
            }
            Console.WriteLine($"{pre}: {n} fotogramas, {union.Width}x{union.Height} -> {ancho}x{alto}");
        }

        static int[] Leer(Bitmap b)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px;
        }
        static void Escribir(Bitmap b, int[] px)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d);
        }
        static bool[] Crecer(bool[] m, int w, int h, int r)
        {
            var o = (bool[])m.Clone(); if (r <= 0) return o;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (m[y * w + x])
                for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++)
                { int X = x + i, Y = y + j; if (i * i + j * j <= r * r && X >= 0 && Y >= 0 && X < w && Y < h) o[Y * w + X] = true; }
            return o;
        }
        static bool[] Rellenar(bool[] muro, int w, int h)
        {
            var f = new bool[w * h]; var p = new Stack<int>();
            void M(int x, int y) { if (x < 0 || y < 0 || x >= w || y >= h) return; int i = y * w + x; if (!muro[i] && !f[i]) { f[i] = true; p.Push(i); } }
            for (int x = 0; x < w; x++) { M(x, 0); M(x, h - 1); } for (int y = 0; y < h; y++) { M(0, y); M(w - 1, y); }
            while (p.Count > 0) { int i = p.Pop(), x = i % w, y = i / w; M(x - 1, y); M(x + 1, y); M(x, y - 1); M(x, y + 1); }
            return f;
        }
        static bool[] MasGrande(bool[] a, int w, int h)
        {
            var visto = new bool[a.Length]; var mejor = new List<int>();
            for (int s = 0; s < a.Length; s++)
            {
                if (!a[s] || visto[s]) continue;
                var l = new List<int> { s }; visto[s] = true;
                for (int k = 0; k < l.Count; k++) { int x = l[k] % w, y = l[k] / w; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; int q = Y * w + X; if (a[q] && !visto[q]) { visto[q] = true; l.Add(q); } } }
                if (l.Count > mejor.Count) mejor = l;
            }
            var o = new bool[a.Length]; foreach (int i in mejor) o[i] = true; return o;
        }
        static Rectangle Caja(bool[] a, int w, int h)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int i = 0; i < a.Length; i++) if (a[i]) { int x = i % w, y = i / w; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }
    }
}
