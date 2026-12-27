// =====================================================================
//  «AHORA ESTÁ SONANDO» (27/12/2026, lo pidió el usuario): al cambiar de canción (Música, YouTube Music o la Radio), arriba en la esquina sale la portada con su disco girando y el nombre. Unos segundos y se va.
//  De serie, solo jugando (SueCuando = jugar / siempre / no). No se pulsa ni quita el foco (Capa). No sale con un vídeo a pantalla completa ni con «No molestar». Con epilepsia, el disco no gira.
//  La ventana de opciones se abre desde Música (DISCO) y con la voz «ahora suena». Los colores salen de la portada.
// =====================================================================
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Suena
    {
        class Que { public string Titulo = "", Artista = "", Foto = ""; public Bitmap Ya; public double Dura, Va; public string Clave => Titulo + "|" + Artista; }
        static Timer reloj; static Capa capa; static string antes = "", viendo = ""; static int cambio, sale; static Que actual; static Bitmap disco, tapa; static Color tinte = Color.FromArgb(255, 90, 90), oscuro = Color.FromArgb(18, 18, 22);
        public static bool SeVe => capa != null && capa.Visible; public static Bitmap Prueba => capa?.Ultima; public static bool? PruebaJugando;
        public static void AlArrancar() { reloj = new Timer { Interval = 500 }; reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("ahora suena", ex); } }; reloj.Start(); }
        static Que Ahora()
        {
            if (Radio.Suena) { var t = Radio.Titulo; if (t == "") return null; int i = t.IndexOf(" - "); return new Que { Titulo = i > 0 ? t.Substring(i + 3) : t, Artista = i > 0 ? t.Substring(0, i) : Radio.Puesta.Nombre, Foto = Radio.Puesta.Foto }; }
            var c = Letra.Ahora(); return c == null || !c.Suena || c.Titulo == "" ? DeFuera() : new Que { Titulo = Musica.Bonito(c.Titulo), Artista = c.Artista, Ya = c.Ruta != "" ? Musica.Portada : null, Foto = Letra.DeGoogle(c.Foto) ? c.Foto : "", Dura = c.Dura, Va = c.Va };
        }
        static MediosWin.Cosa fuera; static int fueraVez; static bool fueraMira; public static MediosWin.Cosa PruebaOtro;
        /// Spotify y los demás: se pregunta cada 2 segundos y en otro hilo
        static Que DeFuera()
        {
            if (!App.Aj.SueOtros) return null; if (PruebaOtro != null) fuera = PruebaOtro; else if (!fueraMira && unchecked(App.Ahora - fueraVez) > 2000 && Toca()) { fueraMira = true; fueraVez = App.Ahora; Task.Run(() => { try { fuera = MediosWin.Mirar(); } finally { fueraMira = false; } }); }
            var f = fuera; return f == null ? null : new Que { Titulo = f.Titulo, Artista = f.Artista, Ya = f.Foto };
        }
        static bool Toca() { if (App.Aj.SueCuando == "no" || NoMolestar.Activo) return false; if (PruebaJugando != null) return PruebaJugando.Value || App.Aj.SueCuando == "siempre"; var c = Sentado.Completa(); if (c == "video") return false; return App.Aj.SueCuando == "siempre" || Clips.Jugando || c != ""; }
        static void Paso()
        {
            if (sale != 0) { Cuadro(); return; } if (App.Aj.SueCuando == "no") return; var q = Ahora(); if (q == null) return; if (q.Clave != viendo) { viendo = q.Clave; cambio = App.Ahora; return; }
            if (q.Clave == antes || unchecked(App.Ahora - cambio) < 900) return;   // casi un segundo quieta: el título, el artista y la foto no cambian a la vez
            antes = q.Clave; if (Toca()) Sacar(q);
        }
        static async void Sacar(Que q)
        {
            try { Image f = q.Ya; Task<Image> viene = null; if (f == null && q.Foto != "") { viene = Web.Foto(q.Foto); await Task.WhenAny(viene, Task.Delay(1500)); if (viene.IsCompleted) { f = viene.Result; viene = null; } } Preparar(f); actual = q; sale = App.Ahora | 1; reloj.Interval = 33; if (capa == null || capa.IsDisposed) capa = new Capa("Ahora suena"); if (viene != null) { f = await viene; if (f != null && actual == q) Preparar(f); }   /* si la foto tarda, sale sin ella y se pone al llegar */ } catch (Exception ex) { App.Log("ahora suena", ex); }
        }
        /// el disco y la tapa se hacen una vez por canción; al girar solo se da la vuelta al dibujo
        static void Preparar(Image f)
        {
            disco?.Dispose(); tapa?.Dispose(); const int D = 240; tapa = new Bitmap(D, D); disco = new Bitmap(D, D); LetraPaleta pa = null; try { if (f != null) lock (f) pa = LetraPaleta.Sacar(f); } catch { } tinte = pa?.A ?? Tema.TC(255); oscuro = pa?.Oscuro ?? Color.FromArgb(18, 18, 22); while (tinte.GetBrightness() < 0.6f) tinte = Color.FromArgb(Math.Min(255, tinte.R + 10), Math.Min(255, tinte.G + 10), Math.Min(255, tinte.B + 10));
            using (var g = Graphics.FromImage(tapa)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; if (f != null) lock (f) Cuadrada(g, f, D); else { using (var b = new LinearGradientBrush(new Rectangle(0, 0, D, D), tinte, oscuro, 45f)) g.FillRectangle(b, 0, 0, D, D); using (var fu = new Font("Segoe UI Symbol", 110, GraphicsUnit.Pixel)) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString("♪", fu, Brushes.White, new RectangleF(0, 0, D, D), ce); } }
            using (var g = Graphics.FromImage(disco))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; using (var b = new SolidBrush(Color.FromArgb(14, 14, 16))) g.FillEllipse(b, 1, 1, D - 2, D - 2); for (int r = 116; r > 56; r -= 5) using (var p = new Pen(Color.FromArgb(r % 2 == 0 ? 46 : 28, 255, 255, 255), 1)) g.DrawEllipse(p, 120 - r, 120 - r, r * 2, r * 2);
                foreach (var a in new[] { 20, 200 }) using (var br = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPie(br, 6, 6, D - 12, D - 12, a, 34);   // el brillo: es lo que hace ver que gira
                using (var pa2 = new GraphicsPath()) { pa2.AddEllipse(68, 68, 104, 104); g.SetClip(pa2); g.DrawImage(tapa, 68, 68, 104, 104); g.ResetClip(); } using (var p = new Pen(tinte, 3)) g.DrawEllipse(p, 68, 68, 104, 104); using (var b = new SolidBrush(oscuro)) g.FillEllipse(b, 113, 113, 14, 14);
            }
        }
        static void Cuadrada(Graphics g, Image f, int d) { int l = Math.Min(f.Width, f.Height); double pr = f.Width / (double)f.Height; if (pr > 1.31 && pr < 1.35) l = (int)(f.Height * 0.74);   // las fotos 4:3 de YouTube llevan rayas negras arriba y abajo
            g.DrawImage(f, new Rectangle(0, 0, d, d), new Rectangle((f.Width - l) / 2, (f.Height - l) / 2, l, l), GraphicsUnit.Pixel); }
        const int W = 372, H = 92; static float Escala => App.Aj.SueTam == "1" ? 0.8f : App.Aj.SueTam == "3" ? 1.35f : 1f; static float Suave(double t) { t = Math.Max(0, Math.Min(1, t)); return (float)(1 - Math.Pow(1 - t, 3)); }
        static void Cuadro()
        {
            double t = unchecked(App.Ahora - sale) / 1000.0, total = Math.Max(3, App.Aj.SueSeg); bool fin = t >= total; if (fin || actual == null) { sale = 0; capa?.Hide(); reloj.Interval = 500; return; }
            var p = Capa.PantallaDelante(); float k = Escala * App.K; int w = (int)(W * k), h = (int)(H * k), m = (int)(16 * k); var s = App.Aj.SueSitio; bool der = s.EndsWith("d"); float v = App.Aj.Epilepsia ? 1 : Suave(t / 0.55) * Suave((total - t) / 0.45); int y = s.StartsWith("b") ? p.Bottom - h - m : p.Top + m; if (App.Aj.FpsActivo && App.Aj.FpsSitio == s) y += s.StartsWith("b") ? -(int)(130 * k) : (int)(130 * k);   // no se pone encima de los FPS
            int corre = (int)((1 - v) * 60 * k), x = der ? p.Right - w - m + corre : p.Left + m - corre; capa.Opaca = (byte)(255 * v); capa.Pinta(x, y, w, h, g => { g.ScaleTransform(k, k); Dibujar(g, t, actual); });
        }
        static void Dibujar(Graphics g, double t, Que q)
        {
            using (var c = Capa.Redondo(new RectangleF(1, 1, W - 2, H - 2), 16)) using (var b = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(238, oscuro), Color.FromArgb(226, (oscuro.R + 14) / 2, (oscuro.G + 14) / 2, (oscuro.B + 16) / 2), 0f)) using (var pe = new Pen(Color.FromArgb(120, tinte), 1.4f)) { g.FillPath(b, c); g.DrawPath(pe, c); }
            float fuera = App.Aj.Epilepsia ? 1 : Suave((t - 0.35) / 0.7); double gira = App.Aj.Epilepsia ? 0 : t * 200; var st = g.Save(); g.TranslateTransform(48 + 38 * fuera, 46); g.RotateTransform((float)(gira % 360)); g.DrawImage(disco, -35, -35, 70, 70); g.Restore(st);   // 33 vueltas por minuto = 200 grados por segundo
            using (var c = Capa.Redondo(new RectangleF(10, 10, 72, 72), 8)) { g.SetClip(c); g.DrawImage(tapa, 10, 10, 72, 72); g.ResetClip(); using (var pe = new Pen(Color.FromArgb(70, 0, 0, 0), 1)) g.DrawPath(pe, c); }
            const float X = 134, An = W - X - 14; using (var f0 = new Font("Arial", 10, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f1 = new Font("Arial", 18, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 13, GraphicsUnit.Pixel)) using (var b0 = new SolidBrush(tinte)) using (var b2 = new SolidBrush(Color.FromArgb(205, 205, 212)))
            {
                g.DrawString("AHORA ESTÁ SONANDO", f0, b0, X, 14); if (!App.Aj.Epilepsia) for (int i = 0; i < 4; i++) { float a = 2 + 7 * (float)Math.Abs(Math.Sin(t * (3.1 + i * 0.9) + i)); g.FillRectangle(b0, X + 126 + i * 4, 25 - a, 2.6f, a); }
                Linea(g, q.Titulo, f1, Brushes.White, X, 29, An, 24, t); Linea(g, q.Artista, f2, b2, X, 53, An, 18, t); if (q.Dura > 0) { float d = (float)Math.Max(0, Math.Min(1, (q.Va + t) / q.Dura)); using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(b, X + 2, 77, An - 6, 2.5f); g.FillRectangle(b0, X + 2, 77, (An - 6) * d, 2.5f); }
            }
        }
        /// si no cabe, se desliza hasta el final y vuelve
        static void Linea(Graphics g, string s, Font f, Brush b, float x, float y, float w, float h, double t)
        {
            float an = g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width + 1, sobra = an - w; if (sobra <= 0) { g.DrawString(s, f, b, x, y); return; } if (App.Aj.Epilepsia) { using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(s, f, b, new RectangleF(x, y, w, h + 4), sf); return; }
            double va = Math.Max(0, t - 1.4) * 45, ci = va % (2 * sobra + 90); float d = (float)(ci < sobra ? ci : ci < sobra + 45 ? sobra : ci < 2 * sobra + 45 ? 2 * sobra + 45 - ci : 0); var st = g.Save(); g.SetClip(new RectangleF(x, y - 2, w, h + 6)); g.DrawString(s, f, b, x - d, y); g.Restore(st);
        }

        // ---------- opciones ----------
        public static readonly Vista V = new Vista("Ahora está sonando", 600, 420, Construir) { Pie = () => "En un juego se ve si va en «ventana sin bordes». No se pulsa ni te quita el foco." };
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() { V.Cerrar(); sale = 0; if (reloj != null) reloj.Interval = 500; capa?.Dispose(); capa = null; }
        public static void Ensenar() { var q = Ahora() ?? new Que { Titulo = "El nombre de tu canción", Artista = "Quien la canta" }; antes = viendo = q.Clave; Sacar(q); }
        static void Construir()
        {
            var a = App.Aj; int y = 8; y = V.Parrafo("Cuando cambia la canción, sale un momento la portada con su disco girando. Vale para tu música, YouTube Music y la Radio.", 6, y, V.Ancho - 24, 10.5, Vista.Blanco) + 8;
            void Op(string t, (string, string)[] l, string cual, int w, Action<string> pon) { V.T(t, 6, y + 6, 90, 18, 9, Vista.Gris, true); V.Fila(l, cual, 100, y, w, z => { pon(z); a.Guardar(); }); y += 38; }
            Op("CUÁNDO", new[] { ("jugar", "SOLO JUGANDO"), ("siempre", "SIEMPRE"), ("no", "NUNCA") }, a.SueCuando, 130, z => a.SueCuando = z); Op("DÓNDE", new[] { ("ai", "ARRIBA IZQ."), ("ad", "ARRIBA DER."), ("bi", "ABAJO IZQ."), ("bd", "ABAJO DER.") }, a.SueSitio, 108, z => a.SueSitio = z); Op("TAMAÑO", new[] { ("1", "PEQUEÑO"), ("2", "NORMAL"), ("3", "GRANDE") }, a.SueTam, 130, z => a.SueTam = z); Op("DURA", new[] { ("4", "4 s"), ("7", "7 s"), ("12", "12 s"), ("20", "20 s") }, a.SueSeg.ToString(), 90, z => a.SueSeg = int.Parse(z)); V.Si("También Spotify y otros programas", a.SueOtros, 100, y, 330, z => { a.SueOtros = z; a.Guardar(); }); y += 38; y += 6; V.B("VER CÓMO QUEDA", 100, y, 200, 38, Ensenar, 10.5, true);
        }
    }
}
