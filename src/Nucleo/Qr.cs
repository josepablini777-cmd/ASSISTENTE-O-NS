// Códigos QR hechos a mano (27/12/2026), para «El móvil como mando». Solo lo que hace falta: texto corto (hasta 106 letras), corrección L, versiones 1 a 5 (un solo bloque) y máscara 0 fija.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Exe
{
    public static class Qr
    {
        static readonly int[] datos = { 19, 34, 55, 80, 108 }, correc = { 7, 10, 15, 20, 26 };
        /// true = negro. Sin el borde blanco: hay que dejar 4 cuadritos al pintarlo
        public static bool[,] Hacer(string t)
        {
            var b = Encoding.UTF8.GetBytes(t); int v = Array.FindIndex(datos, d => b.Length <= d - 2); if (v < 0) throw new ArgumentException("demasiado largo para el QR"); int nd = datos[v], ne = correc[v]; var bits = new List<bool>(); void Mete(int x, int n) { for (int i = n - 1; i >= 0; i--) bits.Add((x >> i & 1) == 1); }
            Mete(4, 4); Mete(b.Length, 8); foreach (var x in b) Mete(x, 8); for (int i = 0; i < 4 && bits.Count < nd * 8; i++) bits.Add(false); while (bits.Count % 8 != 0) bits.Add(false); for (int i = 0; bits.Count < nd * 8; i++) Mete(i % 2 == 0 ? 0xEC : 0x11, 8);
            var d = Enumerable.Range(0, nd).Select(i => (byte)Enumerable.Range(0, 8).Aggregate(0, (a, j) => a << 1 | (bits[i * 8 + j] ? 1 : 0))).ToArray(); var todo = d.Concat(Reed(d, ne)).ToArray();
            int n2 = 21 + v * 4; var m = new bool[n2, n2]; var fijo = new bool[n2, n2]; void Pon(int x, int y, bool s) { if (x < 0 || y < 0 || x >= n2 || y >= n2) return; m[x, y] = s; fijo[x, y] = true; }
            foreach (var (cx, cy) in new[] { (3, 3), (n2 - 4, 3), (3, n2 - 4) }) for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { int r = Math.Max(Math.Abs(x), Math.Abs(y)); Pon(cx + x, cy + y, r != 2 && r != 4); }
            for (int i = 8; i < n2 - 8; i++) { Pon(i, 6, i % 2 == 0); Pon(6, i, i % 2 == 0); } if (v > 0) for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) Pon(n2 - 7 + x, n2 - 7 + y, Math.Max(Math.Abs(x), Math.Abs(y)) != 1);
            int f = 1 << 3, re = f; for (int i = 0; i < 10; i++) re = re << 1 ^ (re >> 9) * 0x537; f = (f << 10 | re) ^ 0x5412; bool F(int i) => (f >> i & 1) == 1;   // corrección L (01) y máscara 000
            for (int i = 0; i <= 5; i++) Pon(8, i, F(i)); Pon(8, 7, F(6)); Pon(8, 8, F(7)); Pon(7, 8, F(8)); for (int i = 9; i < 15; i++) Pon(14 - i, 8, F(i)); for (int i = 0; i < 8; i++) Pon(n2 - 1 - i, 8, F(i)); for (int i = 8; i < 15; i++) Pon(8, n2 - 15 + i, F(i)); Pon(8, n2 - 8, true);
            int k = 0; for (int c = n2 - 1; c > 0; c -= 2) { if (c == 6) c = 5; for (int j = 0; j < n2; j++) for (int q = 0; q < 2; q++) { int x = c - q, y = ((c + 1) & 2) == 0 ? n2 - 1 - j : j; if (fijo[x, y]) continue; bool s = k < todo.Length * 8 && (todo[k >> 3] >> 7 - (k & 7) & 1) == 1; k++; m[x, y] = s ^ (x + y) % 2 == 0; } } return m;
        }
        static int Por(int a, int b) { int r = 0; for (int i = 7; i >= 0; i--) { r = r << 1 ^ (r >> 7) * 0x11D; r ^= (b >> i & 1) * a; } return r; }
        static byte[] Reed(byte[] d, int n) { var g = new int[n]; g[n - 1] = 1; int raiz = 1; for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) { g[j] = Por(g[j], raiz); if (j + 1 < n) g[j] ^= g[j + 1]; } raiz = Por(raiz, 2); } var r = new int[n]; foreach (var x in d) { int f = x ^ r[0]; Array.Copy(r, 1, r, 0, n - 1); r[n - 1] = 0; for (int i = 0; i < n; i++) r[i] ^= Por(g[i], f); } return r.Select(x => (byte)x).ToArray(); }
    }
}
