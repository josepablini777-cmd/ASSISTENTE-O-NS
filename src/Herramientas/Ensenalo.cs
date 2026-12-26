// =====================================================================
//  ENSÉÑALO (26/12/2026; botón c00lgui:ensenalo). Una foto o un vídeo corto del panel, ya puesto bonito y del tamaño de TikTok, Discord o YouTube.
//  Grabar = fotos del panel (DrawToBitmap, en JPG y en memoria) y después Componer cuadro a cuadro en otro hilo, hacia ffmpeg. Componer es el único que pinta: la vista previa sale igual.
//  Mientras la ventana está abierta, los personajes no dicen el nombre de usuario de Windows (Estilo.SinNombre): el vídeo es para enseñarlo.
//  La música es Clips.Ritmo, hecha con cuentas (sin derechos). Se guarda en Vídeos\c00lgui; en pruebas, en EXE_LAB_DIR. No sube nada a ningún sitio.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Ensenalo
    {
        public static string Forma = "movil", Frase = "mi PC ahora habla", Ultimo = ""; public static int Segundos = 6; public static bool Musica_ = true, Firma = true;
        public static string Carpeta => Lab.Prueba ? Lab.Ruta("ensenalo") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "c00lgui");
        static Size Tam => Forma == "movil" ? new Size(1080, 1920) : Forma == "cuadrado" ? new Size(1080, 1080) : new Size(1920, 1080);
        public static bool Trabajando => estado != ""; static string estado = "", dicho = ""; static double va; static bool mal, parar; static Process ff;

        static Bitmap Foto(VentanaPanel p) { var b = new Bitmap(p.ClientSize.Width, p.ClientSize.Height, PixelFormat.Format32bppPArgb); p.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); return b; }
        static string PorQueNo() { var p = App.Panel; return p == null || p.IsDisposed || !p.Visible || p.WindowState == FormWindowState.Minimized ? "Abre el panel: lo tengo que ver para grabarlo." : p.Ocupado || p.IntroActiva ? "Espera a que acabe la intro." : null; }

        // ---- el dibujo: panel en el centro, tu frase arriba y la firma abajo. t = segundos (la foto usa 1)
        public static void Componer(Graphics g, int W, int H, Image panel, double t, string frase, bool firma, Color ac)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            Color Os(double k) => Color.FromArgb((int)(ac.R * k), (int)(ac.G * k), (int)(ac.B * k)); float u = Math.Min(W, H) / 1080f;
            using (var b = new LinearGradientBrush(new Rectangle(0, 0, W, H), Os(.20), Os(.05), 90f)) g.FillRectangle(b, 0, 0, W, H);
            using (var p = new Pen(Color.FromArgb(34, ac), 2 * u)) { float paso = 90 * u, d = (float)(t * 22 * u % paso); for (float x = -H + d; x < W; x += paso) g.DrawLine(p, x, H, x + H, 0); }
            bool pie = H > W; float arr = frase == "" ? 60 * u : (pie ? 420 : W > H ? 170 : 190) * u, aba = (firma ? (pie ? 330 : 110) : 60) * u, hueco = H - arr - aba;
            double e = Math.Min((W - 70 * u) / (double)panel.Width, (hueco - 30 * u) / panel.Height); e *= .965 + .035 * (1 - Math.Pow(1 - Math.Min(1, t / 1.0), 3)); float w = (float)(panel.Width * e), h = (float)(panel.Height * e), x0 = (W - w) / 2, y0 = arr + (hueco - h) / 2;
            for (int i = 5; i > 0; i--) using (var b = new SolidBrush(Color.FromArgb(16, ac))) g.FillRectangle(b, x0 - i * 9 * u, y0 - i * 9 * u, w + i * 18 * u, h + i * 18 * u);
            g.DrawImage(panel, x0, y0, w, h);
            if (frase != "") Letra(g, frase, "Arial Black", (pie ? 104 : 84) * u, W - 90 * u, W / 2f, arr / 2 + (pie ? 60 * u : 8 * u), Color.White, pie ? 2 : 1, 13 * u);
            if (firma) { Letra(g, "c00lgui", "Arial Black", (pie ? 76 : 44) * u, W, W / 2f - (pie ? 0 : 330 * u), H - aba / 2 - (pie ? 40 * u : 0), Color.FromArgb(255, 45, 45), 1, 9 * u); Letra(g, "gratis para Windows · join the revolution", "Consolas", (pie ? 40 : 30) * u, W, W / 2f + (pie ? 0 : 130 * u), H - aba / 2 + (pie ? 38 * u : 2 * u), Color.White, 1, 6 * u); }
        }
        /// letra con borde negro, centrada; si no cabe, primero parte en renglones y luego encoge
        static void Letra(Graphics g, string s, string fuente, float em, float max, float cx, float cy, Color c, int filas, float borde)
        {
            using (var fa = new FontFamily(fuente)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap })
            {
                float An(string x) { using (var q = new GraphicsPath()) { q.AddString(x, fa, 1, em, PointF.Empty, sf); return q.GetBounds().Width; } }
                var l = new List<string> { s }; var pa = s.Split(' '); if (filas > 1 && pa.Length > 1 && An(s) > max) { int n = Enumerable.Range(1, pa.Length - 1).OrderBy(i => Math.Abs(string.Join(" ", pa.Take(i)).Length - string.Join(" ", pa.Skip(i)).Length)).First(); l = new List<string> { string.Join(" ", pa.Take(n)), string.Join(" ", pa.Skip(n)) }; }
                float k = Math.Min(1, max / Math.Max(1, l.Max(An))), alto = em * k * 1.15f;
                for (int i = 0; i < l.Count; i++) using (var p = new GraphicsPath(FillMode.Winding))
                { p.AddString(l[i], fa, 1, em * k, PointF.Empty, sf); var r = p.GetBounds(); if (r.Width < 1) continue; using (var m = new Matrix()) { m.Translate(cx - r.X - r.Width / 2, cy + (i - (l.Count - 1) / 2f) * alto - em * k * .68f); p.Transform(m); } using (var pe = new Pen(Color.FromArgb(225, 0, 0, 0), borde) { LineJoin = LineJoin.Round }) g.DrawPath(pe, p); using (var b = new SolidBrush(c)) g.FillPath(b, p); }
            }
        }
        static string Nombre(string ext) { Directory.CreateDirectory(Carpeta); var sk = new string((App.Panel?.SkinNombre ?? "panel").Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray()); return Path.Combine(Carpeta, $"{sk} {DateTime.Now:yyyy-MM-dd HH.mm.ss}{ext}"); }

        public static void HacerFoto()
        {
            if (Trabajando) return; var no = PorQueNo(); if (no != null) { Di(no, true); return; }
            try { var t = Tam; using (var pa = Foto(App.Panel)) using (var b = new Bitmap(t.Width, t.Height, PixelFormat.Format24bppRgb)) { using (var g = Graphics.FromImage(b)) Componer(g, t.Width, t.Height, pa, 1, Frase.Trim(), Firma, Tema.TC(255)); var r = Nombre(".png"); b.Save(r, ImageFormat.Png); Ultimo = r; } Di("Foto guardada y copiada. Pégala donde quieras con Ctrl+V.", false); Copiar(); }
            catch (Exception ex) { App.Log("enséñalo foto", ex); Di("No he podido guardar la foto.", true); }
            Refrescar();
        }
        static void Copiar() { if (Ultimo == "" || !File.Exists(Ultimo) || Lab.Prueba) return; try { Clipboard.SetFileDropList(new StringCollection { Ultimo }); } catch { Di("Guardado, pero otro programa no me deja copiarlo.", true); } }

        public static async Task Grabar()
        {
            if (Trabajando) return; var no = PorQueNo(); if (no != null) { Di(no, true); return; } if (Motor.Ff == "") { Di("Para el vídeo falta el motor: Ajustes > Descargas. La foto sí va.", true); return; }
            var p = App.Panel; var skin = p.SkinNombre; var t = Tam; double dur = Segundos; var ac = Tema.TC(255); string frase = Frase.Trim(), sal = Nombre(".mp4"), wav = Musica_ ? Path.Combine(Path.GetTempPath(), "c00lgui_ens_" + Guid.NewGuid().ToString("N") + ".wav") : null; bool firma = Firma, hecho = false; parar = false; mal = false; va = 0;
            estado = "GRABANDO"; Refrescar();
            try
            {
                var jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg"); var fotos = new List<(double t, Task<byte[]> d)>(); p.DecirFijo(App.Azar(p.Sk.Clic) is string f1 && f1 != "" ? f1 : p.Sk.Hola.FirstOrDefault() ?? "", null, 500); bool otra = false; var sw = Stopwatch.StartNew();
                while (sw.Elapsed.TotalSeconds < dur && !parar)
                {
                    if (p.IsDisposed || !p.Visible || p.SkinNombre != skin || p.Ocupado) throw new Aviso("El panel ha cambiado mientras grababa. Prueba otra vez."); double a = sw.Elapsed.TotalSeconds; va = a / dur * .5;
                    if (!otra && a > dur * .55) { otra = true; var f2 = App.Azar(p.Sk.Clic); if (f2 != "") p.DecirFijo(f2, null, 300); }
                    var b = Foto(p); fotos.Add((a, Task.Run(() => { using (b) using (var ps = new EncoderParameters(1)) using (var m = new MemoryStream()) { ps.Param[0] = new EncoderParameter(Encoder.Quality, 95L); b.Save(m, jpg, ps); return m.ToArray(); } })));
                    PintaVista(); await Task.Delay(Math.Max(5, 33 - (int)((sw.Elapsed.TotalSeconds - a) * 1000)));
                }
                if (parar) { Di("Cancelado.", false); return; }
                estado = "MONTANDO"; Refrescar(); var rj = new Timer { Interval = 150 }; rj.Tick += (s, e) => Ventana?.Invalidate(); rj.Start();
                try { await Task.Run(() => Montar(fotos, t, dur, frase, firma, ac, wav, sal)); } finally { rj.Dispose(); }
                if (parar) { Di("Cancelado.", false); return; }
                hecho = true; Ultimo = sal; Copiar(); Di("Vídeo listo y copiado. Pégalo en Discord o súbelo desde la carpeta.", false);
            }
            catch (Aviso a) { Di(a.Message, true); }
            catch (Exception ex) { App.Log("enséñalo vídeo", ex); Di("No ha salido bien. Prueba otra vez.", true); }
            finally { estado = ""; ff = null; try { if (wav != null) File.Delete(wav); if (!hecho) File.Delete(sal); } catch { } Refrescar(); }
        }
        class Aviso : Exception { public Aviso(string m) : base(m) { } }
        static void Montar(List<(double t, Task<byte[]> d)> fotos, Size t, double dur, string frase, bool firma, Color ac, string wav, string sal)
        {
            if (wav != null) Clips.Wav(wav, Clips.Ritmo(dur, new List<int>(), Math.Abs(sal.GetHashCode())));
            string S(double x) => x.ToString("0.###", CultureInfo.InvariantCulture);
            var a = $"-y -hide_banner -loglevel error -f rawvideo -pix_fmt bgra -s {t.Width}x{t.Height} -r 30 -i - " + (wav != null ? $"-i \"{wav}\" -af \"volume=-3dB,afade=t=out:st={S(dur - .6)}:d=0.6\" -c:a aac -b:a 192k " : "") + $"-vf \"scale=out_color_matrix=bt709:out_range=tv,format=yuv420p\" -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:v libx264 -preset veryfast -crf 18 -t {S(dur)} -movflags +faststart \"{sal}\"";
            using (var q = ff = Process.Start(new ProcessStartInfo(Motor.Ff, a) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true }))
            {
                var err = q.StandardError.ReadToEndAsync(); int n = (int)Math.Round(dur * 30), j = -1; Image pa = null; var m = new byte[t.Width * t.Height * 4];
                try
                {
                    using (var b = new Bitmap(t.Width, t.Height, PixelFormat.Format32bppPArgb)) for (int k = 0; k < n && !parar; k++)
                    {
                        int i = j < 0 ? 0 : j; while (i + 1 < fotos.Count && fotos[i + 1].t <= k / 30.0) i++; if (i != j) { pa?.Dispose(); j = i; using (var ms = new MemoryStream(fotos[i].d.Result)) using (var x = Image.FromStream(ms)) pa = new Bitmap(x); }
                        using (var g = Graphics.FromImage(b)) Componer(g, t.Width, t.Height, pa, k / 30.0, frase, firma, ac); var d = b.LockBits(new Rectangle(Point.Empty, t), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(d.Scan0, m, 0, m.Length); b.UnlockBits(d); q.StandardInput.BaseStream.Write(m, 0, m.Length); va = .5 + .5 * k / n;
                    }
                    q.StandardInput.Close(); if (!q.WaitForExit(60000)) throw new Exception("ffmpeg no acaba"); if (!parar && q.ExitCode != 0) throw new Exception("ffmpeg " + q.ExitCode + ": " + err.Result);
                }
                finally { pa?.Dispose(); try { if (!q.HasExited) { q.Kill(); q.WaitForExit(3000); } } catch { } }
            }
        }

        // ---- la ventana
        const int EW = 660, EH = 520; public static Form Ventana; static bool saliendo; static readonly List<(Button b, Func<bool> si)> marcas = new List<(Button, Func<bool>)>(); static Button bVid, bCarp; static TextBox caja; static Timer vista; static Bitmap prev; static readonly Rectangle RV = new Rectangle(16, 60, 300, 410);
        static void Di(string s, bool m) { dicho = s; mal = m; Ventana?.Invalidate(); }
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; marcas.Clear(); dicho = ""; var f = VentanaHerr.Nueva("Enséñalo", EW, EH, Pinta, () => saliendo); const int X = 334; void B(string t, int x, int y, int w, Func<bool> si, Action a) { var b = HBoton.Nuevo(t, x, y, w, 30, () => { if (Trabajando) return; a(); Refrescar(); PintaVista(); }, 8.5); marcas.Add((b, si)); f.Controls.Add(b); }
                caja = new TextBox { Location = new Point(X, 84), Size = new Size(310, 26), BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Arial", 11), Text = Frase, MaxLength = 60 }; caja.TextChanged += (s, e) => { Frase = caja.Text; PintaVista(); }; f.Controls.Add(caja);
                B("MÓVIL", X, 148, 98, () => Forma == "movil", () => Forma = "movil"); B("CUADRADO", X + 106, 148, 98, () => Forma == "cuadrado", () => Forma = "cuadrado"); B("TUMBADO", X + 212, 148, 98, () => Forma == "tumbado", () => Forma = "tumbado");
                int i = 0; foreach (var n in new[] { 4, 6, 10, 15 }) { int nn = n; B(n + " s", X + i++ * 80, 212, 70, () => Segundos == nn, () => Segundos = nn); }
                B("CON MÚSICA", X, 276, 151, () => Musica_, () => Musica_ = !Musica_); B("CON FIRMA", X + 159, 276, 151, () => Firma, () => Firma = !Firma);
                f.Controls.Add(HBoton.Nuevo("FOTO", X, 326, 100, 42, HacerFoto, 11)); bVid = HBoton.Nuevo("GRABAR VÍDEO", X + 108, 326, 202, 42, () => { if (Trabajando) { parar = true; try { ff?.Kill(); } catch { } } else _ = Grabar(); }, 11); f.Controls.Add(bVid);
                bCarp = HBoton.Nuevo("ABRIR SU CARPETA", X, 440, 310, 30, () => { if (File.Exists(Ultimo)) VentanaPanel.Arrancar(new ProcessStartInfo("explorer.exe", "/select,\"" + Ultimo + "\"") { UseShellExecute = false }); }, 9); f.Controls.Add(bCarp);
                vista = new Timer { Interval = 200 }; vista.Tick += (s, e) => { if (estado == "") PintaVista(); }; f.VisibleChanged += (s, e) => { Estilo.SinNombre = f.Visible; vista.Enabled = f.Visible; if (f.Visible && App.Panel != null && !App.Panel.Ocupado) App.Panel.DecirFijo("Sonríe, que esto lo va a ver gente.", null, 0); }; f.Disposed += (s, e) => { vista.Dispose(); Estilo.SinNombre = false; if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); PintaVista(); Ventana.Activate();
        }
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed) return; foreach (var (b, si) in marcas) HBoton.Marcar(b, si()); bVid.Text = Trabajando ? "CANCELAR" : "GRABAR VÍDEO"; bCarp.Visible = Ultimo != ""; Ventana.Invalidate(); }
        static void PintaVista()
        {
            if (Ventana == null || Ventana.IsDisposed || !Ventana.Visible || PorQueNo() != null) return;
            try { var t = Tam; double k = Math.Min(RV.Width / (double)t.Width, RV.Height / (double)t.Height) * App.K; var b = new Bitmap(Math.Max(2, (int)(t.Width * k)), Math.Max(2, (int)(t.Height * k)), PixelFormat.Format32bppPArgb); using (var pa = Foto(App.Panel)) using (var g = Graphics.FromImage(b)) Componer(g, b.Width, b.Height, pa, 1, Frase.Trim(), Firma, Tema.TC(255)); prev?.Dispose(); prev = b; Ventana.Invalidate(new Rectangle(G.Z(RV.X), G.Z(RV.Y), G.Z(RV.Width) + 2, G.Z(RV.Height) + 2)); if (Trabajando) Ventana.Invalidate(); } catch (Exception ex) { App.Log("enséñalo vista", ex); vista?.Stop(); }
        }
        static void Pinta(Graphics g)
        {
            if (prev != null) { float w = prev.Width / App.K, h = prev.Height / App.K; g.DrawImage(prev, RV.X + (RV.Width - w) / 2, RV.Y + (RV.Height - h) / 2, w, h); }
            using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9.5, FontStyle.Bold)) using (var fc = G.FntP("Arial", 8.5)) using (var ac = new SolidBrush(Tema.TC(255))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ro = new SolidBrush(Color.FromArgb(255, 150, 130)))
            {
                g.DrawString("Tu frase (o déjala vacía)", fb, ac, 332, 60); g.DrawString("Para dónde", fb, ac, 332, 125); g.DrawString("Cuánto dura el vídeo", fb, ac, 332, 189); g.DrawString("Extras", fb, ac, 332, 253);
                if (Trabajando) { g.DrawString(estado + "  " + (int)(va * 100) + " %", fp, Brushes.White, 332, 382); using (var p = new Pen(Tema.TC(255), 1)) g.DrawRectangle(p, 334, 404, 310, 12); g.FillRectangle(ac, 334, 404, (float)(310 * va), 12); }
                else g.DrawString(dicho != "" ? dicho : PorQueNo() ?? "Sale el panel como lo tengas puesto. Mira que no se vea nada tuyo.", fp, mal ? ro : Brushes.White, new RectangleF(332, 380, 314, 54));
                g.DrawString("Se guarda en Vídeos\\c00lgui. No se sube a ningún sitio. Los personajes no dirán tu nombre de Windows.", fc, gr, 14, 492);
            }
        }
        public static void CerrarTodo() { parar = true; try { ff?.Kill(); } catch { } if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; prev?.Dispose(); prev = null; }
    }
}
