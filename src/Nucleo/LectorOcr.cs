// Leer el texto de una imagen con el lector (OCR) que trae Windows: sin internet y sin instalar nada para los idiomas de letras normales.
// Japonés, coreano, chino y ruso necesitan su pieza de Windows (Language.OCR…, pide administrador: la pone Traductor.PonerLector).
// Solo este archivo usa las cosas de Windows (WinRT). No hay «await» de sus tareas: se espera mirando su estado, en otro hilo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    /// un trozo de texto: una línea leída, o varias que son la misma frase
    public class Trozo { public string Texto, En = ""; public RectangleF Caja; public float Alto; public int Lineas = 1; }

    public static class LectorOcr
    {
        static readonly string[] latinos = { "en", "es", "fr", "de", "it", "pt", "ca", "nl" };
        static Windows.Globalization.Language Cual(string ocr)
        {
            var l = Windows.Media.Ocr.OcrEngine.AvailableRecognizerLanguages.ToList();
            return ocr == "latino" ? latinos.Select(x => l.FirstOrDefault(y => y.LanguageTag.StartsWith(x))).FirstOrDefault(x => x != null) : l.FirstOrDefault(y => y.LanguageTag.StartsWith(ocr) || ocr == "zh-Hans" && Regex.IsMatch(y.LanguageTag, "^zh-(CN|Hans)"));
        }
        public static bool Hay(string ocr) { try { return Cual(ocr) != null; } catch { return false; } }

        /// lo que pone en la imagen, junto por frases y con su sitio (en píxeles de la imagen)
        public static Task<List<Trozo>> Leer(Bitmap b, IdiomaT i) => Task.Run(() => Juntar(Lineas(b, i), i.Pegado));
        /// línea a línea, sin juntar (se llama desde otro hilo)
        public static List<Trozo> Sueltas(Bitmap b, IdiomaT i, float amplia = 0) => Lineas(b, i, amplia);
        static List<Trozo> Lineas(Bitmap b, IdiomaT i, float amplia = 0)
        {
            // el texto pequeño de los juegos se lee mucho mejor ampliado
            float k = Math.Min(amplia > 0 ? amplia : b.Height <= 1500 ? 2f : 1f, Windows.Media.Ocr.OcrEngine.MaxImageDimension / (float)Math.Max(b.Width, b.Height)); int w = Math.Max(40, (int)(b.Width * k)), h = Math.Max(40, (int)(b.Height * k)); byte[] px;
            using (var g2 = new Bitmap(w, h, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(g2)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(b, new RectangleF(0, 0, b.Width * k, b.Height * k)); }
                var d = g2.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); px = new byte[w * h * 4]; for (int y = 0; y < h; y++) Marshal.Copy(d.Scan0 + y * d.Stride, px, y * w * 4, w * 4); g2.UnlockBits(d);
            }
            for (int x = 3; x < px.Length; x += 4) px[x] = 255;
            var dw = new Windows.Storage.Streams.DataWriter(); dw.WriteBytes(px); var l = new List<Trozo>();
            using (var sb = Windows.Graphics.Imaging.SoftwareBitmap.CreateCopyFromBuffer(dw.DetachBuffer(), Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, w, h, Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied))
            {
                var op = Windows.Media.Ocr.OcrEngine.TryCreateFromLanguage(Cual(i.Ocr)).RecognizeAsync(sb); int t = App.Ahora;
                while (op.Status == Windows.Foundation.AsyncStatus.Started) { if (unchecked(App.Ahora - t) > 20000) { op.Cancel(); throw new TimeoutException("el lector de Windows no contesta"); } Thread.Sleep(5); }
                if (op.Status != Windows.Foundation.AsyncStatus.Completed) throw op.ErrorCode ?? new Exception("el lector de Windows ha fallado");
                foreach (var li in op.GetResults().Lines)
                {
                    // una línea con mucho hueco en medio son dos cosas distintas (dos columnas, el marcador y el chat…)
                    var ps = li.Words.Select(p => (t: p.Text, r: new RectangleF((float)p.BoundingRect.X / k, (float)p.BoundingRect.Y / k, (float)p.BoundingRect.Width / k, (float)p.BoundingRect.Height / k))).OrderBy(p => p.r.X).ToList(); if (ps.Count == 0) continue;
                    var alto = ps.Select(p => p.r.Height).OrderBy(x => x).ElementAt(ps.Count / 2); var va = new List<(string t, RectangleF r)>();
                    void Echa() { if (va.Count > 0) { var s = new StringBuilder(); foreach (var p in va) { if (s.Length > 0 && !(i.Pegado && !Regex.IsMatch(p.t, "^[A-Za-z0-9]"))) s.Append(' '); s.Append(p.t); } l.Add(new Trozo { Texto = s.ToString(), Caja = va.Select(p => p.r).Aggregate(RectangleF.Union), Alto = va.Max(p => p.r.Height) }); } va.Clear(); }
                    foreach (var p in ps) { if (va.Count > 0 && p.r.X - va[va.Count - 1].r.Right > alto * 2.2f) Echa(); va.Add(p); } Echa();
                }
            }
            return l;
        }
        /// tal como está en la foto, línea a línea (para copiar el texto)
        public static Task<List<string>> LeerLineas(Bitmap b) => Task.Run(() =>
        {
            var filas = new List<List<Trozo>>(); Trozo a = null; foreach (var x in Lineas(b, new IdiomaT { Id = "es", Ocr = "latino" }).OrderBy(x => x.Caja.Y + x.Caja.Height / 2)) { if (a != null && Math.Abs(x.Caja.Y + x.Caja.Height / 2 - a.Caja.Y - a.Caja.Height / 2) < Math.Min(a.Alto, x.Alto) * 0.6f) { filas[filas.Count - 1].Add(x); } else filas.Add(new List<Trozo> { x }); a = x; }
            return filas.Select(f => string.Join("  ", f.OrderBy(x => x.Caja.X).Select(x => x.Texto))).ToList();
        });
        /// las líneas que son la misma frase, juntas (se traduce mejor). Las de un menú, no: cada opción va por su lado
        public static List<Trozo> Juntar(List<Trozo> l, bool pegado)
        {
            var r = new List<Trozo>();
            foreach (var x in l.OrderBy(x => x.Caja.Y).ThenBy(x => x.Caja.X))
            {
                var a = r.LastOrDefault(q =>
                {
                    float hueco = x.Caja.Y - q.Caja.Bottom, al = Math.Min(q.Alto, x.Alto); bool largo = pegado ? q.Texto.Length >= 8 : q.Texto.Split(' ').Length >= 4;
                    bool cuadra = Math.Abs(x.Caja.X - q.Caja.X) < al * 1.5f || Math.Abs(x.Caja.X + x.Caja.Width / 2 - q.Caja.X - q.Caja.Width / 2) < al * 1.5f;   // a la izquierda, o centrado
                    return largo && cuadra && hueco < al * 0.9f && hueco > -al * 0.5f && Math.Max(q.Alto, x.Alto) < al * 1.45f && x.Caja.Width < q.Caja.Width * 1.25f && !Regex.IsMatch(q.Texto, @"[.!?。！？:]$");
                });
                if (a == null) r.Add(new Trozo { Texto = x.Texto, Caja = x.Caja, Alto = x.Alto });
                else { a.Texto = pegado ? a.Texto + x.Texto : a.Texto.EndsWith("-") ? a.Texto.TrimEnd('-') + x.Texto : a.Texto + " " + x.Texto; a.Caja = RectangleF.Union(a.Caja, x.Caja); a.Lineas++; }
            }
            return r.Where(x => x.Texto.Count(char.IsLetter) >= (pegado ? 1 : 2)).ToList();   // números sueltos y basura, fuera
        }
    }
}
