// Recorta los fotogramas del personaje sentado (FUTURO #9) y los guarda como PNG con fondo transparente.
// Idea: los dibujos tienen un contorno negro grueso. Se rellena el fondo desde los bordes del recorte por todo lo que
// NO es casi negro (la "pared" es el contorno, engordado unos píxeles para que no se cuele por un hueco), después se
// recupera el borde del fondo que quedó pegado al contorno, y se queda solo la mancha más grande (el personaje).
// Todos los fotogramas de una animación comparten el mismo marco (la unión de sus cajas) para que no bailen.
//
// Compilar:  powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas\bin\Recortar.exe -Extra herramientas_port\RecortarSentado.cs -Main Exe.Pruebas.RecortarSentado
// Usar:      Recortar.exe <carpeta con PNG> <x,y,w,h | todo> <salida> <prefijo> <alto final (0 = igual)> <modo: negro | color | blanco> [pared o tolerancia=70] [engorde=2] [huecos=0]
//   color  = el fondo son los colores del borde del recorte (fondos lisos); huecos = quita también las manchas encerradas de
//            ese mismo color de más de N píxeles (entre una coleta y la cabeza...). 0 = no (si la ropa es del color del fondo)
//   negro  = el fondo es todo lo que no es casi negro (vídeos con contorno negro: Static Miku)
//   blanco = el fondo es blanco puro (pixel art sobre blanco: SeaDrive); se escala sin suavizar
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
    public static class RecortarSentado
    {
        public static int Main(string[] a)
        {
            if (a.Length < 6) { Console.WriteLine("uso: <entrada> <x,y,w,h|todo> <salida> <prefijo> <alto> <negro|blanco> [pared] [engorde]"); return 1; }
            string ent = a[0], sal = a[2], pre = a[3], modo = a[5];
            int alto = int.Parse(a[4]);
            int pared = a.Length > 6 ? int.Parse(a[6]) : 70, eng = a.Length > 7 ? int.Parse(a[7]) : 2, huecos = a.Length > 8 ? int.Parse(a[8]) : 0;
            Directory.CreateDirectory(sal);
            foreach (var v in Directory.GetFiles(sal, pre + "_*.png")) File.Delete(v);
            var archivos = Directory.GetFiles(ent, "*.png").OrderBy(x => x).ToList();
            var mascaras = new List<(int w, int h, int[] px, bool[] alfa)>();
            Rectangle union = Rectangle.Empty;
            foreach (var f in archivos)
            {
                using (var org = new Bitmap(f))
                {
                    var r = a[1] == "todo" ? new Rectangle(0, 0, org.Width, org.Height) : Rect(a[1]);
                    using (var c = org.Clone(r, PixelFormat.Format32bppArgb))
                    {
                        var px = Leer(c);
                        var alfa = modo == "blanco" ? FondoBlanco(px, c.Width, c.Height)
                                 : modo == "color" ? FondoColor(px, c.Width, c.Height, pared, eng, huecos)
                                 : FondoNegro(px, c.Width, c.Height, pared, eng);
                        alfa = MasGrande(alfa, c.Width, c.Height);
                        var caja = Caja(alfa, c.Width, c.Height);
                        if (caja.IsEmpty) { Console.WriteLine("vacío: " + f); continue; }
                        union = union.IsEmpty ? caja : Rectangle.Union(union, caja);
                        mascaras.Add((c.Width, c.Height, px, alfa));
                    }
                }
            }
            union.Inflate(2, 2);
            int n = 0;
            foreach (var (w, h, px, alfa) in mascaras)
            {
                using (var b = new Bitmap(union.Width, union.Height, PixelFormat.Format32bppArgb))
                {
                    var o = new int[union.Width * union.Height];
                    for (int y = 0; y < union.Height; y++)
                        for (int x = 0; x < union.Width; x++)
                        {
                            int sx = union.X + x, sy = union.Y + y;
                            if (sx < 0 || sy < 0 || sx >= w || sy >= h) continue;
                            int i = sy * w + sx;
                            o[y * union.Width + x] = alfa[i] ? (px[i] | unchecked((int)0xFF000000)) : 0;
                        }
                    Escribir(b, o);
                    var fin = alto > 0 && alto != union.Height ? Escalar(b, alto, modo == "blanco") : (Bitmap)b.Clone();
                    fin.Save(Path.Combine(sal, $"{pre}_{n:00}.png"), ImageFormat.Png);
                    if (n == 0) Console.WriteLine($"{pre}: {mascaras.Count} fotogramas, marco {union.Width}x{union.Height} -> {fin.Width}x{fin.Height}");
                    fin.Dispose();
                    n++;
                }
            }
            return 0;
        }

        static Rectangle Rect(string s) { var p = s.Split(',').Select(int.Parse).ToArray(); return new Rectangle(p[0], p[1], p[2], p[3]); }

        static int[] Leer(Bitmap b)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[b.Width * b.Height];
            for (int y = 0; y < b.Height; y++) Marshal.Copy(d.Scan0 + y * d.Stride, px, y * b.Width, b.Width);
            b.UnlockBits(d); return px;
        }
        static void Escribir(Bitmap b, int[] px)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < b.Height; y++) Marshal.Copy(px, y * b.Width, d.Scan0 + y * d.Stride, b.Width);
            b.UnlockBits(d);
        }
        static int Max(int c) => Math.Max((c >> 16) & 255, Math.Max((c >> 8) & 255, c & 255));
        static int Min(int c) => Math.Min((c >> 16) & 255, Math.Min((c >> 8) & 255, c & 255));

        // fondo = lo que se alcanza desde el borde sin cruzar la pared (casi negro, engordado); luego el fondo crece
        // otra vez "eng" píxeles por lo que no es casi negro (se come el halo que queda junto al contorno)
        static bool[] FondoNegro(int[] px, int w, int h, int pared, int eng)
        {
            int n = w * h;
            var negro = new bool[n];
            for (int i = 0; i < n; i++) negro[i] = Max(px[i]) < pared;
            var muro = Engordar(negro, w, h, eng);
            var fondo = Rellenar(muro, w, h);
            for (int k = 0; k < eng + 1; k++)
            {
                var nuevo = (bool[])fondo.Clone();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (fondo[i] || negro[i]) continue;
                        if ((x > 0 && fondo[i - 1]) || (x < w - 1 && fondo[i + 1]) || (y > 0 && fondo[i - w]) || (y < h - 1 && fondo[i + w])) nuevo[i] = true;
                    }
                fondo = nuevo;
            }
            var alfa = new bool[n];
            for (int i = 0; i < n; i++) alfa[i] = !fondo[i];
            return alfa;
        }

        // fondo de colores lisos: los colores del fondo se sacan del borde del recorte; el relleno solo pasa por lo que se
        // parece a ellos (distancia < tol). La pared = lo que NO se parece, engordada "eng" píxeles (cierra rayas con huecos);
        // luego el fondo vuelve a crecer eng+1 píxeles, solo por lo que se parece al fondo.
        static bool[] FondoColor(int[] px, int w, int h, int tol, int eng, int huecos)
        {
            int n = w * h;
            // colores del borde, agrupados
            var grupos = new Dictionary<int, (long r, long g, long b, int c)>();
            int total = 0;
            void Sumar(int c)
            {
                int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255, k = (r >> 5) << 6 | (g >> 5) << 3 | (b >> 5);
                grupos.TryGetValue(k, out var v); grupos[k] = (v.r + r, v.g + g, v.b + b, v.c + 1); total++;
            }
            for (int x = 0; x < w; x++) { Sumar(px[x]); Sumar(px[(h - 1) * w + x]); }
            for (int y = 0; y < h; y++) { Sumar(px[y * w]); Sumar(px[y * w + w - 1]); }
            var refs = grupos.Values.Where(v => v.c >= total * 0.02).Select(v => ((int)(v.r / v.c), (int)(v.g / v.c), (int)(v.b / v.c))).ToList();
            var parecido = new bool[n];
            int t2 = tol * tol;
            for (int i = 0; i < n; i++)
            {
                int r = (px[i] >> 16) & 255, g = (px[i] >> 8) & 255, b = px[i] & 255;
                foreach (var (rr, gg, bb) in refs) { int d = (r - rr) * (r - rr) + (g - gg) * (g - gg) + (b - bb) * (b - bb); if (d < t2) { parecido[i] = true; break; } }
            }
            var distinto = new bool[n];
            for (int i = 0; i < n; i++) distinto[i] = !parecido[i];
            var fondo = Rellenar(Engordar(distinto, w, h, eng), w, h);
            if (huecos > 0)
            {
                // manchas encerradas casi del color exacto del fondo (tolerancia estrecha: la piel o los mofletes no entran)
                const int estrecha = 45 * 45;
                var exacto = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    if (fondo[i]) continue;
                    int r = (px[i] >> 16) & 255, g = (px[i] >> 8) & 255, b = px[i] & 255;
                    foreach (var (rr, gg, bb) in refs) { int d = (r - rr) * (r - rr) + (g - gg) * (g - gg) + (b - bb) * (b - bb); if (d < estrecha) { exacto[i] = true; break; } }
                }
                // ¿dónde está el centro del personaje? el lazo amarillo (siempre bajo la barbilla, en la mitad de arriba);
                // si no hay amarillo, el centro del recorte. Los huecos de las coletas están a los lados de la cabeza;
                // la cara, en el centro (y es del mismo color que el fondo: no se puede saber por el color)
                long sx = 0; int cuantos = 0;
                for (int y = 0; y < h * 6 / 10; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int c = px[y * w + x], r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
                        if (r > 200 && g > 190 && b < 120) { sx += x; cuantos++; }
                    }
                int eje = cuantos > 200 ? (int)(sx / cuantos) : w / 2, lejos = h * 7 / 100;
                var visto = new bool[n]; var pila = new Stack<int>(); var mancha = new List<int>();
                for (int s = 0; s < n; s++)
                {
                    if (!exacto[s] || visto[s]) continue;
                    mancha.Clear(); visto[s] = true; pila.Push(s);
                    while (pila.Count > 0)
                    {
                        int i = pila.Pop(), x = i % w, y = i / w; mancha.Add(i);
                        void Ver(int j) { if (exacto[j] && !visto[j]) { visto[j] = true; pila.Push(j); } }
                        if (x > 0) Ver(i - 1); if (x < w - 1) Ver(i + 1); if (y > 0) Ver(i - w); if (y < h - 1) Ver(i + w);
                    }
                    if (mancha.Count < huecos) continue;
                    int cx = (int)(mancha.Sum(i => (long)(i % w)) / mancha.Count), cy = (int)(mancha.Sum(i => (long)(i / w)) / mancha.Count);
                    bool quitar = Math.Abs(cx - eje) > lejos;
                    if (Environment.GetEnvironmentVariable("RECORTAR_VER") == "1") Console.WriteLine($"   mancha {mancha.Count,6} px en ({cx},{cy}) eje {eje} -> {(quitar ? "fuera" : "se queda")}");
                    if (quitar) foreach (var i in mancha) fondo[i] = true;
                }
            }
            for (int k = 0; k < eng + 1; k++)
            {
                var nuevo = (bool[])fondo.Clone();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (fondo[i] || !parecido[i]) continue;
                        if ((x > 0 && fondo[i - 1]) || (x < w - 1 && fondo[i + 1]) || (y > 0 && fondo[i - w]) || (y < h - 1 && fondo[i + w])) nuevo[i] = true;
                    }
                fondo = nuevo;
            }
            var alfa = new bool[n];
            for (int i = 0; i < n; i++) alfa[i] = !fondo[i];
            return alfa;
        }

        // color medio de la mancha sin sus bordes (solo los píxeles con los 4 vecinos a 2 px también en la mancha)
        static (int, int, int) ColorMedio(List<int> mancha, int[] px, bool[] es, int w, int h)
        {
            long r = 0, g = 0, b = 0; int c = 0;
            foreach (var i in mancha)
            {
                int x = i % w, y = i / w;
                if (x < 2 || y < 2 || x >= w - 2 || y >= h - 2) continue;
                if (!es[i - 2] || !es[i + 2] || !es[i - 2 * w] || !es[i + 2 * w]) continue;
                r += (px[i] >> 16) & 255; g += (px[i] >> 8) & 255; b += px[i] & 255; c++;
            }
            if (c == 0) foreach (var i in mancha) { r += (px[i] >> 16) & 255; g += (px[i] >> 8) & 255; b += px[i] & 255; c++; }
            return ((int)(r / c), (int)(g / c), (int)(b / c));
        }

        // ¿la mancha rodea algo? (una cara rodea los ojos, la boca y los mofletes; un hueco de fondo está vacío)
        // Dentro de su caja se rellena desde el borde por lo que no es mancha: lo que no se alcanza está encerrado.
        static bool TieneCosasDentro(List<int> mancha, int w, int h)
        {
            int x0 = w, y0 = h, x1 = 0, y1 = 0;
            foreach (var i in mancha) { int x = i % w, y = i / w; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            int bw = x1 - x0 + 3, bh = y1 - y0 + 3;          // un píxel de margen alrededor
            var es = new bool[bw * bh];
            foreach (var i in mancha) es[(i / w - y0 + 1) * bw + (i % w - x0 + 1)] = true;
            var fuera = Rellenar(es, bw, bh);
            int dentro = 0;
            for (int i = 0; i < es.Length; i++) if (!es[i] && !fuera[i]) dentro++;
            return dentro > 80;
        }

        // pixel art sobre blanco: fondo = blanco (casi puro) unido al borde
        static bool[] FondoBlanco(int[] px, int w, int h)
        {
            int n = w * h;
            var muro = new bool[n];
            for (int i = 0; i < n; i++) muro[i] = !(Min(px[i]) > 242 || ((px[i] >> 24) & 255) < 128);
            var fondo = Rellenar(muro, w, h);
            var alfa = new bool[n];
            for (int i = 0; i < n; i++) alfa[i] = !fondo[i] && ((px[i] >> 24) & 255) >= 128;
            return alfa;
        }

        static bool[] Engordar(bool[] m, int w, int h, int r)
        {
            if (r <= 0) return (bool[])m.Clone();
            var o = new bool[m.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!m[y * w + x]) continue;
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            if (dx * dx + dy * dy > r * r) continue;
                            int xx = x + dx, yy = y + dy;
                            if (xx >= 0 && yy >= 0 && xx < w && yy < h) o[yy * w + xx] = true;
                        }
                }
            return o;
        }

        // relleno desde todo el borde por lo que no es muro (4 vecinos)
        static bool[] Rellenar(bool[] muro, int w, int h)
        {
            var f = new bool[w * h];
            var pila = new Stack<int>();
            void Meter(int x, int y) { int i = y * w + x; if (!muro[i] && !f[i]) { f[i] = true; pila.Push(i); } }
            for (int x = 0; x < w; x++) { Meter(x, 0); Meter(x, h - 1); }
            for (int y = 0; y < h; y++) { Meter(0, y); Meter(w - 1, y); }
            while (pila.Count > 0)
            {
                int i = pila.Pop(), x = i % w, y = i / w;
                if (x > 0) Meter(x - 1, y); if (x < w - 1) Meter(x + 1, y);
                if (y > 0) Meter(x, y - 1); if (y < h - 1) Meter(x, y + 1);
            }
            return f;
        }

        // solo la mancha más grande (8 vecinos): fuera subtítulos, motas y trocitos sueltos
        static bool[] MasGrande(bool[] a, int w, int h)
        {
            var etiqueta = new int[a.Length]; int mejor = 0, mejorTam = 0, sig = 0;
            var pila = new Stack<int>();
            for (int s = 0; s < a.Length; s++)
            {
                if (!a[s] || etiqueta[s] != 0) continue;
                sig++; int tam = 0; etiqueta[s] = sig; pila.Push(s);
                while (pila.Count > 0)
                {
                    int i = pila.Pop(), x = i % w, y = i / w; tam++;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                            int j = yy * w + xx;
                            if (a[j] && etiqueta[j] == 0) { etiqueta[j] = sig; pila.Push(j); }
                        }
                }
                if (tam > mejorTam) { mejorTam = tam; mejor = sig; }
            }
            var o = new bool[a.Length];
            for (int i = 0; i < a.Length; i++) o[i] = etiqueta[i] == mejor && mejor != 0;
            return o;
        }

        static Rectangle Caja(bool[] a, int w, int h)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (a[y * w + x]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }

        static Bitmap Escalar(Bitmap b, int alto, bool pixel)
        {
            int ancho = (int)Math.Round(b.Width * (double)alto / b.Height);
            var o = new Bitmap(ancho, alto, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(o))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = pixel ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = pixel ? PixelOffsetMode.Half : PixelOffsetMode.HighQuality;
                using (var at = new ImageAttributes()) { at.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(b, new Rectangle(0, 0, ancho, alto), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, at); }
            }
            return o;
        }
    }
}
