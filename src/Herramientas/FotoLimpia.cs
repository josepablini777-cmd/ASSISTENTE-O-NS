// =====================================================================
//  QUITAR LA UBICACIÓN DE UNA FOTO (botón «Foto sin ubicación», c00lgui:fotolimpia; voz «quita la ubicación»; soltar una foto en el panel)
//  Hace una COPIA sin nada escondido: dónde se hizo, fecha, móvil, autor, miniatura vieja, textos. La original no se toca.
//  La imagen no se vuelve a comprimir: se copian los trozos del archivo menos los que llevan datos, así que no pierde calidad.
//   JPG  = fuera APP1 (Exif, XMP), APP13 y comentarios; se quedan los colores (ICC) y, si la foto está girada, un Exif nuevo solo con el giro.
//          Se corta donde acaba la imagen: las «fotos en movimiento» llevan detrás un vídeo con la ubicación otra vez.
//   PNG  = solo los trozos que hacen falta para pintarla.   WebP = fuera EXIF y XMP.
//   HEIC / AVIF (iPhone) = los datos se machacan en su sitio, sin mover nada (el índice apunta a posiciones del archivo). El giro va aparte (irot).
//  Al acabar se vuelve a leer la copia: si queda algo, o la imagen no es la misma, se borra y se dice. El tipo se mira por dentro, no por el nombre.
//  Todo pasa en el PC. No quita lo que se VE en la foto (un cartel, una matrícula).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class FotoLimpia
    {
        public static readonly string[] Ext = { ".jpg", ".jpeg", ".jfif", ".png", ".webp", ".heic", ".heif", ".avif" };
        public class Datos { public string Tipo = "", Camara = "", Fecha = ""; public double? Lat, Lon; public int Giro = 1; public bool Algo, Sitio; }
        public class NoVale : Exception { public NoVale(string t) : base(t) { } }

        // ---------- números ----------
        static int B2(byte[] b, long p) => b[p] << 8 | b[p + 1];
        static long B4(byte[] b, long p) => (long)b[p] << 24 | (long)b[p + 1] << 16 | (long)b[p + 2] << 8 | b[p + 3];
        static long BN(byte[] b, long p, int n) { long v = 0; for (int i = 0; i < n; i++) v = v << 8 | b[p + i]; return v; }
        static string T4(byte[] b, long p) => Encoding.ASCII.GetString(b, (int)p, 4);
        static bool Es(byte[] b, long p, string t) { if (p + t.Length > b.Length) return false; for (int i = 0; i < t.Length; i++) if (b[p + i] != t[i]) return false; return true; }
        static bool Tiene(byte[] b, string t) { var x = Encoding.ASCII.GetBytes(t); for (int i = Array.IndexOf(b, x[0]); i >= 0 && i + x.Length <= b.Length; i = Array.IndexOf(b, x[0], i + 1)) { int k = 1; while (k < x.Length && b[i + k] == x[k]) k++; if (k == x.Length) return true; } return false; }
        public static string TipoDe(byte[] b)
        {
            if (b.Length > 12) { if (b[0] == 0xFF && b[1] == 0xD8) return "jpg"; if (Es(b, 1, "PNG\r\n")) return "png"; if (Es(b, 0, "RIFF") && Es(b, 8, "WEBP")) return "webp"; if (Es(b, 4, "ftyp") && new[] { "heic", "heix", "heim", "heis", "mif1", "msf1", "hevc", "avif", "avis" }.Contains(T4(b, 8))) return "heic"; }
            return "";
        }

        // ---------- lo que dice el Exif ----------
        static void Exif(byte[] t, Datos d)
        {
            try
            {
                if (t.Length < 8) return; bool le = t[0] == 'I'; if (!le && t[0] != 'M') return;
                int U2(long p) => p < 0 || p + 2 > t.Length ? 0 : le ? t[p] | t[p + 1] << 8 : B2(t, p); long U4(long p) => p < 0 || p + 4 > t.Length ? 0 : le ? t[p] | (long)t[p + 1] << 8 | (long)t[p + 2] << 16 | (long)t[p + 3] << 24 : B4(t, p);
                string Texto(long e) { long n = U4(e + 4), p = n <= 4 ? e + 8 : U4(e + 8); return p + n > t.Length || n > 400 ? "" : Encoding.UTF8.GetString(t, (int)p, (int)n).Split('\0')[0].Trim(); }
                Dictionary<int, long> Hoja(long p) { var r = new Dictionary<int, long>(); if (p < 8) return r; int n = U2(p); for (int i = 0; i < n && p + 14 + i * 12 <= t.Length; i++) r[U2(p + 2 + i * 12)] = p + 2 + i * 12; return r; }
                var h = Hoja(U4(4)); string marca = h.TryGetValue(0x10F, out var e1) ? Texto(e1) : "", mod = h.TryGetValue(0x110, out var e2) ? Texto(e2) : "";
                if (marca != "" || mod != "") d.Camara = marca != "" && !mod.StartsWith(marca, StringComparison.OrdinalIgnoreCase) ? (marca + " " + mod).Trim() : mod;
                if (h.TryGetValue(0x112, out var e3) && U2(e3 + 8) is var g && g >= 1 && g <= 8) d.Giro = g; if (h.TryGetValue(0x132, out var e4)) d.Fecha = Texto(e4);
                if (h.TryGetValue(0x8769, out var e5) && Hoja(U4(e5 + 8)).TryGetValue(0x9003, out var e6) && Texto(e6) is var f && f != "") d.Fecha = f;
                if (h.TryGetValue(0x8825, out var e7))
                {
                    var s = Hoja(U4(e7 + 8)); double? Grados(int k, int r, char neg)
                    {
                        if (!s.TryGetValue(k, out var e) || U4(e + 4) != 3) return null; long p = U4(e + 8); if (p + 24 > t.Length) return null; double v = 0, div = 1;
                        for (int i = 0; i < 3; i++) { double c = U4(p + i * 8 + 4); if (c != 0) v += U4(p + i * 8) / c / div; div *= 60; }
                        return s.TryGetValue(r, out var er) && char.ToUpperInvariant((char)t[er + 8]) == neg ? -v : v;
                    }
                    d.Lat = Grados(2, 1, 'S'); d.Lon = Grados(4, 3, 'W'); if (s.Keys.Any(k => k != 0)) d.Sitio = true;
                }
                if (h.Keys.Any(k => k != 0x112)) d.Algo = true;   // solo el giro no dice nada de nadie
            }
            catch (IndexOutOfRangeException) { d.Algo = true; }
        }
        static void Xmp(byte[] b, Datos d) { d.Algo = true; if (Tiene(b, "GPSLatitude") || Tiene(b, "GPSLongitude")) d.Sitio = true; }
        static byte[] Trozo(byte[] b, long p, long n) { if (n < 0 || p < 0 || p + n > b.Length) throw new NoVale("La foto está estropeada o a medias."); var r = new byte[n]; Array.Copy(b, p, r, 0, n); return r; }
        static byte[] SinCabeza(byte[] b) => Es(b, 0, "Exif\0\0") ? Trozo(b, 6, b.Length - 6) : b;

        // ---------- cada tipo: mira y, si sal no es null, escribe la copia ----------
        static void Jpg(byte[] b, Datos d, Stream sal)
        {
            var cab = new List<byte[]>(); var resto = new MemoryStream(); long p = 2; bool fin = false;
            while (!fin)
            {
                if (p + 2 > b.Length) { if (resto.Length == 0) throw new NoVale("La foto está estropeada o a medias."); break; }   // sin marca de fin: se abre igual
                if (b[p] != 0xFF) throw new NoVale("La foto está estropeada o a medias."); int m = b[p + 1]; if (m == 0xFF) { p++; continue; }
                if (m == 0xD9) { p += 2; fin = true; break; } if (m == 1 || m >= 0xD0 && m <= 0xD7) { p += 2; continue; }
                if (p + 4 > b.Length) throw new NoVale("La foto está estropeada o a medias."); int n = B2(b, p + 2) + 2; var t = Trozo(b, p, n); p += n;
                if (m == 0xE1 && Es(t, 4, "Exif\0\0")) Exif(Trozo(t, 10, t.Length - 10), d);
                else if (m == 0xE1) Xmp(t, d);
                else if (m == 0xE0 || m == 0xEE && Es(t, 4, "Adobe") || m == 0xE2 && Es(t, 4, "ICC_PROFILE")) cab.Add(t);
                else if (m >= 0xE0 && m <= 0xEF) { if (m != 0xE2) d.Algo = true; }   // lo de cada fabricante. E2 sin color = índice de las fotos de detrás
                else if (m == 0xFE) d.Algo = true;
                else
                {
                    resto.Write(t, 0, t.Length); if (m != 0xDA) continue;
                    long a = p; while (p + 1 < b.Length && !(b[p] == 0xFF && b[p + 1] != 0 && b[p + 1] != 0xFF && (b[p + 1] < 0xD0 || b[p + 1] > 0xD7))) p++; if (p + 1 >= b.Length) p = b.Length;
                    resto.Write(b, (int)a, (int)(p - a));
                }
            }
            if (fin && p < b.Length - 64) { d.Algo = true; var de = Trozo(b, p, b.Length - p); if (Tiene(de, "GPSLatitude") || Tiene(de, "\u00a9xyz") || Lleva(de, new byte[] { 0xA9, 0x78, 0x79, 0x7A })) d.Sitio = true; }
            if (sal == null) return; sal.Write(new byte[] { 0xFF, 0xD8 }, 0, 2); foreach (var t in cab.Where(x => x[1] == 0xE0)) sal.Write(t, 0, t.Length);
            if (d.Giro > 1) { var g = new byte[] { 0xFF, 0xE1, 0, 34, 0x45, 0x78, 0x69, 0x66, 0, 0, 0x4D, 0x4D, 0, 0x2A, 0, 0, 0, 8, 0, 1, 1, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)d.Giro, 0, 0, 0, 0, 0, 0 }; sal.Write(g, 0, g.Length); }
            foreach (var t in cab.Where(x => x[1] != 0xE0)) sal.Write(t, 0, t.Length); resto.WriteTo(sal); sal.Write(new byte[] { 0xFF, 0xD9 }, 0, 2);
        }
        static bool Lleva(byte[] b, byte[] x) { for (int i = 0; i + x.Length <= b.Length; i++) { int k = 0; while (k < x.Length && b[i + k] == x[k]) k++; if (k == x.Length) return true; } return false; }
        static readonly HashSet<string> PngVale = new HashSet<string> { "IHDR", "PLTE", "IDAT", "IEND", "tRNS", "gAMA", "cHRM", "sRGB", "iCCP", "sBIT", "pHYs", "bKGD", "hIST", "sPLT", "acTL", "fcTL", "fdAT", "cICP", "mDCV", "cLLI" };
        static void Png(byte[] b, Datos d, Stream sal)
        {
            sal?.Write(b, 0, 8); long p = 8;
            while (true)
            {
                if (p + 12 > b.Length) throw new NoVale("La foto está estropeada o a medias."); long n = B4(b, p) + 12; var t = T4(b, p + 4); if (p + n > b.Length) throw new NoVale("La foto está estropeada o a medias.");
                if (PngVale.Contains(t)) sal?.Write(b, (int)p, (int)n);
                else if (t == "eXIf") Exif(Trozo(b, p + 8, n - 12), d); else if (t == "iTXt" || t == "tEXt" || t == "zTXt") Xmp(Trozo(b, p + 8, n - 12), d); else if (t != "tIME") d.Algo = true;
                p += n; if (t == "IEND") break;
            }
            if (p < b.Length) d.Algo = true;
        }
        static void Webp(byte[] b, Datos d, Stream sal)
        {
            var m = new MemoryStream(); long p = 12, fin = Math.Min(b.Length, 8 + (b[4] | (long)b[5] << 8 | (long)b[6] << 16 | (long)b[7] << 24));
            while (p + 8 <= fin)
            {
                long n = b[p + 4] | (long)b[p + 5] << 8 | (long)b[p + 6] << 16 | (long)b[p + 7] << 24; var t = T4(b, p); var c = Trozo(b, p, Math.Min(8 + n + (n & 1), b.Length - p)); if (c.Length < 8 + n) throw new NoVale("La foto está estropeada o a medias.");
                if (t == "EXIF") Exif(SinCabeza(Trozo(c, 8, n)), d); else if (t == "XMP ") Xmp(c, d);
                else if (t == "VP8X") { c[8] &= 0xF3; m.Write(c, 0, c.Length); } else if (t == "VP8 " || t == "VP8L" || t == "ALPH" || t == "ANIM" || t == "ANMF" || t == "ICCP") m.Write(c, 0, c.Length); else d.Algo = true;
                p += c.Length;
            }
            if (p < b.Length) d.Algo = true;
            if (sal == null) return; sal.Write(b, 0, 4); sal.Write(BitConverter.GetBytes((uint)(m.Length + 4)), 0, 4); sal.Write(b, 8, 4); m.WriteTo(sal);
        }
        static IEnumerable<(string t, long ini, long cuerpo, long fin)> Cajas(byte[] b, long p, long fin)
        {
            while (p + 8 <= fin)
            {
                long n = B4(b, p), c = p + 8; var t = T4(b, p + 4); if (n == 1 && p + 16 <= fin) { n = BN(b, p + 8, 8); c = p + 16; } else if (n == 0) n = fin - p;
                if (n < c - p || n > fin - p) throw new NoVale("La foto está estropeada o a medias."); yield return (t, p, c, p + n); p += n;
            }
        }
        static void Heic(byte[] b0, Datos d, Stream sal)
        {
            var b = (byte[])b0.Clone(); var ids = new Dictionary<long, string>(); long idat = -1; (long c, long f) iloc = (0, 0);
            foreach (var x in Cajas(b, 0, b.Length))
            {
                if (x.t == "meta") { foreach (var y in Cajas(b, x.cuerpo + 4, x.fin))
                    if (y.t == "idat") idat = y.cuerpo; else if (y.t == "iloc") iloc = (y.cuerpo, y.fin);
                    else if (y.t == "iinf") foreach (var z in Cajas(b, y.cuerpo + (b[y.cuerpo] == 0 ? 6 : 8), y.fin))
                    {
                        if (z.t != "infe" || b[z.cuerpo] < 2) continue; bool g = b[z.cuerpo] > 2; long q = z.cuerpo + 4; long id = g ? B4(b, q) : B2(b, q); q += g ? 6 : 4; var tipo = T4(b, q);
                        if (tipo == "Exif" || tipo == "mime" || tipo == "uri ") ids[id] = tipo;
                    } }
                else if (!new[] { "ftyp", "mdat", "moov", "free", "skip" }.Contains(x.t))
                {   // el vídeo de las fotos en movimiento (mpvd) y lo de cada fabricante
                    if (Lleva(Trozo(b, x.cuerpo, x.fin - x.cuerpo), new byte[] { 0xA9, 0x78, 0x79, 0x7A })) d.Sitio = true; d.Algo = true; Encoding.ASCII.GetBytes("free").CopyTo(b, x.ini + 4); Array.Clear(b, (int)x.cuerpo, (int)(x.fin - x.cuerpo));
                }
            }
            if (iloc.c == 0) throw new NoVale("No entiendo cómo está hecha esta foto.");
            long p = iloc.c; int v = b[p]; p += 4; int so = b[p] >> 4, sl = b[p] & 15, sb = b[p + 1] >> 4, si = v > 0 ? b[p + 1] & 15 : 0; p += 2; long cuantos = v < 2 ? B2(b, p) : B4(b, p); p += v < 2 ? 2 : 4; int hechos = 0;
            for (long i = 0; i < cuantos; i++)
            {
                if (p + 8 > iloc.f) throw new NoVale("La foto está estropeada o a medias."); long id = v < 2 ? B2(b, p) : B4(b, p); p += v < 2 ? 2 : 4; int modo = 0; if (v > 0) { modo = B2(b, p) & 15; p += 2; } p += 2; long bas = BN(b, p, sb); p += sb; int ne = B2(b, p); p += 2;
                for (int e = 0; e < ne; e++)
                {
                    p += si; long de = bas + BN(b, p, so); p += so; long n = BN(b, p, sl); p += sl; if (!ids.TryGetValue(id, out var tipo)) continue;
                    if (modo == 1 && idat >= 0) de += idat; else if (modo != 0) throw new NoVale("No entiendo cómo está hecha esta foto."); var t = Trozo(b, de, n);
                    if (t.All(z => z == 0 || z == 32)) { hechos++; continue; }
                    if (tipo == "Exif") { long salta = n > 4 ? 4 + B4(t, 0) : 0; if (salta < n && !EsVacio(t)) Exif(Trozo(t, salta, n - salta), d); } else Xmp(t, d);
                    Array.Clear(b, (int)de, (int)n); if (tipo != "Exif") for (long k = de; k < de + n; k++) b[k] = 32; else if (n >= Vacio.Length) Vacio.CopyTo(b, de); hechos++;
                }
            }
            if (hechos < ids.Count) throw new NoVale("No entiendo cómo está hecha esta foto."); sal?.Write(b, 0, b.Length);
        }
        static readonly byte[] Vacio = { 0, 0, 0, 0, 0x4D, 0x4D, 0, 0x2A, 0, 0, 0, 8, 0, 0, 0, 0, 0, 0 };   // un Exif que no dice nada
        static bool EsVacio(byte[] t) { for (int i = 0; i < t.Length; i++) if (t[i] != (i < Vacio.Length ? Vacio[i] : 0)) return false; return true; }
        static void Pasar(byte[] b, Datos d, Stream sal)
        {
            d.Tipo = TipoDe(b);
            try { if (d.Tipo == "jpg") Jpg(b, d, sal); else if (d.Tipo == "png") Png(b, d, sal); else if (d.Tipo == "webp") Webp(b, d, sal); else if (d.Tipo == "heic") Heic(b, d, sal); else throw new NoVale("Este tipo de archivo no lo sé limpiar. Valen JPG, PNG, WebP, HEIC y AVIF."); }
            catch (IndexOutOfRangeException) { throw new NoVale("La foto está estropeada o a medias."); }
            if (d.Lat != null || d.Lon != null) d.Sitio = true; if (d.Sitio || d.Camara != "" || d.Fecha != "") d.Algo = true;
        }
        static byte[] LeerArchivo(string r) { if (new FileInfo(r).Length > 300L << 20) throw new NoVale("Es demasiado grande para ser una foto."); return File.ReadAllBytes(r); }

        public static Datos Mirar(string ruta) { var d = new Datos(); Pasar(LeerArchivo(ruta), d, null); return d; }
        // la misma imagen: mismo tamaño y mismos colores en 400 puntos (solo JPG y PNG: los demás Windows no los abre así)
        static bool Igual(byte[] a, byte[] b)
        {
            using (var ma = new MemoryStream(a)) using (var mb = new MemoryStream(b)) using (var x = new Bitmap(ma)) using (var y = new Bitmap(mb))
            { if (x.Size != y.Size) return false; for (int i = 0; i < 400; i++) { int px = (int)((i * 7919L) % x.Width), py = (int)((i * 104729L) % x.Height); if (x.GetPixel(px, py) != y.GetPixel(px, py)) return false; } return true; }
        }
        /// hace la copia limpia al lado y devuelve su ruta
        public static string Limpiar(string ruta)
        {
            var b = LeerArchivo(ruta); var d = new Datos(); byte[] n; using (var m = new MemoryStream()) { Pasar(b, d, m); n = m.ToArray(); }
            var r = new Datos(); Pasar(n, r, null); if (r.Algo) throw new NoVale("No he podido quitarlo todo, así que no he hecho la copia."); if ((d.Tipo == "jpg" || d.Tipo == "png") && !Igual(b, n)) throw new NoVale("La copia no salía igual, así que no la he hecho.");
            string dir = Path.GetDirectoryName(ruta), nom = Path.GetFileNameWithoutExtension(ruta), ext = Path.GetExtension(ruta);
            for (int i = 1; ; i++) { var s = Path.Combine(dir, nom + " (sin ubicación" + (i > 1 ? " " + i : "") + ")" + ext); try { using (var f = new FileStream(s, FileMode.CreateNew)) f.Write(n, 0, n.Length); return s; } catch (IOException) when (File.Exists(s) && i < 500) { } }
        }

        // ---------- la ventana ----------
        class Foto { public string Ruta, Copia, Error = ""; public Datos D; public Image Mini; }
        const int W = 620, H = 520, FILA = 74; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel lista; static readonly List<Foto> fotos = new List<Foto>(); static Button bHacer, bCopiar, bCarpeta; static int trabajando; static string dicho = "";
        public static bool Ocupado => trabajando > 0; public static int Cuantas => fotos.Count; public static List<string> Copias => fotos.Where(f => f.Copia != null).Select(f => f.Copia).ToList();
        public static void Mostrar() => Mostrar(null);
        public static void Mostrar(string[] rutas)
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Foto sin ubicación", W, H, Pintar, () => saliendo); f.AllowDrop = true;
                f.Controls.Add(HBoton.Nuevo("ELEGIR FOTOS…", 16, 58, 150, 32, Elegir, 9)); f.Controls.Add(HBoton.Nuevo("VACIAR", W - 96, 58, 80, 32, () => { if (Ocupado) return; Vaciar(); dicho = ""; Construir(); }, 8.5));
                lista = VentanaHerr.Zona(12, 100, W - 24, H - 100 - 96); f.Controls.Add(lista);
                bHacer = HBoton.Nuevo("", 16, H - 86, 250, 36, () => _ = Hacer(), 9.5); bCopiar = HBoton.Nuevo("COPIAR PARA PEGARLAS", 276, H - 86, 200, 36, Copiar, 8.5); bCarpeta = HBoton.Nuevo("CARPETA", 486, H - 86, 118, 36, Carpeta, 8.5); f.Controls.AddRange(new Control[] { bHacer, bCopiar, bCarpeta });
                VentanaHerr.Soltable(f, a => _ = Añadir(a)); f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f); Construir();
            }
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); if (rutas != null) _ = Añadir(rutas);
        }
        static void Vaciar() { foreach (var f in fotos) f.Mini?.Dispose(); fotos.Clear(); }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Elegir() { using (var o = new OpenFileDialog { Title = "Elige las fotos", Multiselect = true, Filter = "Fotos|" + string.Join(";", Ext.Select(x => "*" + x)) }) if (o.ShowDialog(Ventana) == DialogResult.OK) _ = Añadir(o.FileNames); }
        public static async Task Añadir(string[] rutas)
        {
            var l = rutas.Where(File.Exists).Where(r => !fotos.Any(f => f.Ruta.Equals(r, StringComparison.OrdinalIgnoreCase))).Select(r => new Foto { Ruta = r }).ToList(); if (l.Count == 0) { if (rutas.Any(Directory.Exists)) { dicho = "Suelta las fotos, no la carpeta."; Construir(); } return; }
            fotos.AddRange(l); trabajando++; dicho = ""; Construir();
            try { await Task.Run(() => { foreach (var f in l) { try { f.D = Mirar(f.Ruta); f.Mini = Miniatura(f.Ruta, f.D.Giro); } catch (NoVale ex) { f.Error = ex.Message; } catch (Exception ex) { App.Log("foto limpia mirar", ex); f.Error = "No he podido leerla."; } } }); } finally { trabajando--; }
            Construir();
        }
        static Image Miniatura(string r, int giro)
        {
            try
            {
                using (var m = new MemoryStream(File.ReadAllBytes(r))) using (var i = Image.FromStream(m, false, false))
                {
                    double k = Math.Min(1, 200.0 / Math.Max(i.Width, i.Height)); var b = new Bitmap(Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k))); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear; g.DrawImage(i, 0, 0, b.Width, b.Height); }
                    if (giro > 1) b.RotateFlip(new[] { RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipX, RotateFlipType.Rotate180FlipNone, RotateFlipType.RotateNoneFlipY, RotateFlipType.Rotate90FlipX, RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX, RotateFlipType.Rotate270FlipNone }[giro]); return b;
                }
            }
            catch (Exception) { return null; }   // WebP y HEIC: Windows no los abre así; sale el nombre del tipo
        }
        static IEnumerable<Foto> Faltan => fotos.Where(f => f.Copia == null && f.Error == "" && f.D != null && f.D.Algo);
        public static async Task Hacer()
        {
            var l = Faltan.ToList(); if (Ocupado || l.Count == 0) return; trabajando++; dicho = "Haciendo las copias…"; Construir();
            try { await Task.Run(() => { foreach (var f in l) try { f.Copia = Limpiar(f.Ruta); } catch (NoVale ex) { f.Error = ex.Message; } catch (Exception ex) { App.Log("foto limpia", ex); f.Error = "No se ha podido guardar la copia: " + ex.Message; } }); } finally { trabajando--; }
            int n = l.Count(f => f.Copia != null); dicho = n == 0 ? "" : (n == 1 ? "Hecho: la copia está al lado de la original. Manda esa." : "Hecho: " + n + " copias, al lado de las originales. Manda esas."); Construir();
        }
        static void Copiar() { var c = Copias; if (c.Count == 0) return; var s = new StringCollection(); s.AddRange(c.ToArray()); try { Clipboard.SetFileDropList(s); dicho = "Copiado. Ahora pégalo con Ctrl+V en el chat."; } catch (Exception ex) { App.Log("foto copiar", ex); dicho = "Windows no me ha dejado copiar. Prueba otra vez."; } Ventana.Invalidate(); }
        static void Carpeta() { var c = Copias.FirstOrDefault(File.Exists); if (c != null) Process.Start("explorer.exe", "/select,\"" + c + "\""); }
        static void Construir()
        {
            if (Ventana == null || Ventana.IsDisposed) return; int n = Faltan.Count(); bool hay = Copias.Count > 0; bHacer.Text = trabajando > 0 ? "ESPERA…" : n > 1 ? "HACER " + n + " COPIAS LIMPIAS" : "HACER COPIA LIMPIA"; HBoton.Marcar(bHacer, n > 0 && !Ocupado, n == 0 || Ocupado); HBoton.Marcar(bCopiar, hay && n == 0, !hay); HBoton.Marcar(bCarpeta, false, !hay);
            lista.SuspendLayout(); VentanaHerr.Vaciar(lista); int y = 2; var verde = Color.FromArgb(120, 230, 130); var rojo = Color.FromArgb(255, 130, 120);
            if (fotos.Count == 0) lista.Controls.Add(VentanaHerr.Texto("Suelta aquí tus fotos.\n\nLas del móvil suelen llevar escondido dónde se hicieron, a veces tu casa. Hago una copia igual, sin eso, para que mandes esa. Tu foto original no se toca.", 6, 14, 560, 110, 10.5, Color.White));
            foreach (var f in fotos)
            {
                if (f.Mini != null) lista.Controls.Add(new PictureBox { Location = new Point(4, y), Size = new Size(92, 64), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Image = new Bitmap(f.Mini) }); else { var t = VentanaHerr.Texto(Path.GetExtension(f.Ruta).TrimStart('.').ToUpper(), 4, y, 92, 64, 11, Color.White, FontStyle.Bold); t.TextAlign = ContentAlignment.MiddleCenter; t.BackColor = Tema.Subir(Tema.F, 30); lista.Controls.Add(t); }
                lista.Controls.Add(VentanaHerr.Texto(Path.GetFileName(f.Ruta), 106, y, 468, 18, 10, Color.White, FontStyle.Bold)); string a, z = ""; Color c;
                if (f.Error != "") { a = f.Error; c = rojo; } else if (f.D == null) { a = "Mirando…"; c = VentanaHerr.Gris; } else if (!f.D.Algo) { a = "No lleva ubicación ni datos. Puedes mandarla tal cual."; c = verde; }
                else
                {
                    a = f.D.Sitio ? "LLEVA DÓNDE SE HIZO" + (f.D.Lat != null && f.D.Lon != null ? ": " + f.D.Lat.Value.ToString("0.0000", CultureInfo.InvariantCulture) + ", " + f.D.Lon.Value.ToString("0.0000", CultureInfo.InvariantCulture) : "") : "No lleva ubicación, pero sí otros datos."; c = f.D.Sitio ? rojo : Color.FromArgb(255, 205, 90);
                    z = string.Join("  ·  ", new[] { f.D.Camara != "" ? "Hecha con " + f.D.Camara : "", Fecha(f.D.Fecha) }.Where(x => x != "")); if (f.Copia != null) { a = "✔ Copia limpia: " + Path.GetFileName(f.Copia); c = verde; }
                }
                lista.Controls.Add(VentanaHerr.Texto(a, 106, y + 21, 468, 18, 9.5, c, FontStyle.Bold)); if (z != "") lista.Controls.Add(VentanaHerr.Texto(z, 106, y + 42, 468, 18, 9, VentanaHerr.Gris)); y += FILA;
            }
            VentanaHerr.EscalarNuevos(lista); lista.ResumeLayout(); Ventana.Invalidate();
        }
        static string Fecha(string f) => DateTime.TryParseExact(f, "yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("d/M/yyyy H:mm") : "";
        static void Pintar(Graphics g)
        {
            using (var fp = G.FntP("Arial", 9)) using (var fb = G.FntP("Arial", 9.5, FontStyle.Bold)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ve = new SolidBrush(Color.FromArgb(120, 230, 130))) using (var pen = new Pen(Tema.TC(90), 1))
            {
                g.DrawString("Quita la ubicación, la fecha y el modelo del móvil.", fp, gr, new RectangleF(176, 66, W - 280, 18)); g.DrawLine(pen, 12, H - 92, W - 12, H - 92);
                if (dicho != "") g.DrawString(dicho, fb, ve, new RectangleF(14, H - 42, W - 28, 32)); else g.DrawString("Todo se hace en tu PC. Lo que se ve en la foto (un cartel, una matrícula) sigue ahí: eso míralo tú.", fp, gr, new RectangleF(14, H - 42, W - 28, 32));
            }
        }
    }
}
