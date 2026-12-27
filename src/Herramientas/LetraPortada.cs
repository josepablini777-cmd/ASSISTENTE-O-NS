// Los colores de la letra sacados de la portada de la canción (opcional: Letra.ConPortada).
// Tu música: la portada que ya enseña el botón Música. YouTube Music: la foto que da su propia página (se baja de Google, de donde ya viene la canción).
// Se busca lo más vivo y repetido de la foto, y se aclara hasta que se lea; el borde y el fondo salen de su tono más oscuro.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Exe
{
    public class LetraPaleta
    {
        public Color A, B, Oscuro; public Color[] Tonos;
        static Color De(double h, double s, double l) { h = (h % 360 + 360) % 360; double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2; var (r, g, b) = h < 60 ? (c, x, 0.0) : h < 120 ? (x, c, 0.0) : h < 180 ? (0.0, c, x) : h < 240 ? (0.0, x, c) : h < 300 ? (x, 0.0, c) : (c, 0.0, x); return Color.FromArgb((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255)); }
        static double Brillo(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255;
        /// el mismo color, con el brillo que se pide (lo que ve el ojo: un azul puro es mucho más oscuro que un amarillo)
        static Color Hasta(Color c, double brillo, double satMax = 1) { double h = c.GetHue(), s = Math.Min(c.GetSaturation(), satMax), a = 0, b = 1; for (int i = 0; i < 14; i++) { double m = (a + b) / 2; if (Brillo(De(h, s, m)) < brillo) a = m; else b = m; } return De(h, s, (a + b) / 2); }

        public static LetraPaleta Sacar(Image foto)
        {
            const int N = 48; var cs = new List<Color>(); int lado = Math.Min(foto.Width, foto.Height);
            using (var b = new Bitmap(N, N, PixelFormat.Format32bppArgb)) { using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.Clear(Color.Black); g.DrawImage(foto, new Rectangle(0, 0, N, N), new Rectangle((foto.Width - lado) / 2, (foto.Height - lado) / 2, lado, lado), GraphicsUnit.Pixel); } for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) cs.Add(b.GetPixel(x, y)); }
            var peso = new double[24]; var su = new double[24, 3]; double todo = 0;
            foreach (var c in cs)
            {
                double max = Math.Max(c.R, Math.Max(c.G, c.B)) / 255.0, min = Math.Min(c.R, Math.Min(c.G, c.B)) / 255.0, viveza = max - min; if (viveza < 0.13) continue;
                double p = viveza * viveza; int k = (int)(c.GetHue() / 15) % 24; peso[k] += p; todo += p; su[k, 0] += c.R * p; su[k, 1] += c.G * p; su[k, 2] += c.B * p;
            }
            Color Medio(int k) => Color.FromArgb((int)(su[k, 0] / peso[k]), (int)(su[k, 1] / peso[k]), (int)(su[k, 2] / peso[k])); var os = cs.OrderBy(Brillo).Take(cs.Count / 5).ToList(); var osc = Color.FromArgb((int)os.Average(c => c.R), (int)os.Average(c => c.G), (int)os.Average(c => c.B));
            var r = new LetraPaleta(); if (todo / cs.Count < 0.0012) { r.A = Color.White; r.B = Color.FromArgb(170, 174, 184); r.Oscuro = Color.FromArgb(16, 16, 20); r.Tonos = new[] { r.A, r.B }; return r; }   // en blanco y negro
            // cada tono con sus vecinos, y los siguientes que no se le parezcan
            double Con(int k) => peso[k] + 0.6 * (peso[(k + 1) % 24] + peso[(k + 23) % 24]); var orden = Enumerable.Range(0, 24).Where(k => peso[k] > 0).OrderByDescending(Con).ToList(); var el = new List<int>(); foreach (var k in orden) if (Con(k) > Con(orden[0]) * 0.06 && el.All(j => Math.Min((k - j + 24) % 24, (j - k + 24) % 24) >= 3)) el.Add(k);
            r.A = Medio(el[0]); r.B = el.Count > 1 ? Medio(el[1]) : Hasta(r.A, 0.9, 0.8); r.Tonos = el.Take(4).Select(k => Hasta(Medio(k), 0.68)).ToArray(); if (r.Tonos.Length == 1) r.Tonos = new[] { r.Tonos[0], Hasta(r.A, 0.92) }; r.Oscuro = Brillo(osc) > 0.12 ? Hasta(osc.GetSaturation() > 0.1 ? osc : r.A, 0.09, 0.7) : osc; return r;
        }
        /// el mismo estilo con estos colores. Letra siempre clara con borde oscuro: se lee sobre cualquier cosa
        public LetraEstilo Vestir(LetraEstilo de)
        {
            var e = de.Copia(); string H(Color c) => Luces.Hexa(c); if (e.Modo == "skin") e.Modo = "fijo"; var a = Hasta(A, Math.Max(0.74, Math.Min(0.88, Brillo(A)))); e.Color1 = H(a); e.Color2 = H(Hasta(B, Math.Max(0.55, Math.Min(0.9, Brillo(B)))));
            e.Sin = H(Hasta(A, 0.46, 0.22)); e.Otras = H(Hasta(B, 0.88, 0.8)); e.ColBrillo = H(Hasta(A, 0.34)); e.ColBorde = e.ColFondo = H(Oscuro); e.Tonos = Tonos; return e;
        }
    }

    public static partial class Letra
    {
        public static LetraPaleta Paleta { get; private set; } public static Bitmap PruebaPortada; static object fotoDe; static LetraEstilo vestido, vestidoDe; static LetraPaleta vestidoCon;
        static readonly HttpClient httpFoto = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 8000000 };
        public static bool ConPortada { get { if (suyo == null) LeerEstilo(); return suyo.Portada; } }
        public static void PonerPortada(bool si) { if (suyo == null) LeerEstilo(); suyo.Portada = si; GuardarSuyo(); mirado = 0; quieta = false; if (si) MirarPortada(Ahora()); if (Moviendo) capa.Repintar(); vistaPrevia?.Invalidate(); }
        /// el estilo tal como se pinta ahora: el suyo, o con los colores de la portada. El mismo objeto mientras no cambie nada (el pintor se fija en eso)
        public static LetraEstilo Vivo { get { var e = Estilo; if (!ConPortada || Paleta == null) return e; if (vestido == null || vestidoDe != e || vestidoCon != Paleta) { vestidoDe = e; vestidoCon = Paleta; vestido = Paleta.Vestir(e); } return vestido; } }
        /// cada segundo: ¿ha cambiado la portada?
        static void MirarPortada(Cancion c)
        {
            if (!ConPortada) return; object de = c == null ? null : PruebaFuente != null ? PruebaPortada : c.Ruta != "" ? (object)Musica.Portada : c.Fuera ? c.Imagen : (object)c.Foto; if (de as string == "") de = null;
            if (c == null || Equals(de, fotoDe)) return; fotoDe = de;
            if (de is Bitmap b) lock (b) Pon(LetraPaleta.Sacar(b)); else if (de is string s) _ = Bajar(s); else Pon(null);
        }
        static void Pon(LetraPaleta p) { Paleta = p; quieta = false; vistaPrevia?.Invalidate(); Refrescar(); }
        internal static bool DeGoogle(string u) => Uri.TryCreate(u, UriKind.Absolute, out var x) && x.Scheme == "https" && Regex.IsMatch(x.Host, @"(^|\.)(googleusercontent\.com|ggpht\.com|ytimg\.com)$");
        static async Task Bajar(string u)
        {
            try { if (!DeGoogle(u)) return; var d = await httpFoto.GetByteArrayAsync(u); if (!Equals(fotoDe, u)) return; using (var m = new MemoryStream(d)) using (var i = Image.FromStream(m)) Pon(LetraPaleta.Sacar(i)); }
            catch (Exception ex) { App.Log("letra portada", ex); if (Equals(fotoDe, u)) Pon(null); }   // sin foto: los colores del estilo
        }
    }
}
