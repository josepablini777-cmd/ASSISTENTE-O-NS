// =====================================================================
//  AGRANDAR FOTOS (27/12/2026, lo eligió el usuario; botón c00lgui:agrandar). Una foto pequeña o borrosa, más grande y nítida. Todo en el PC, con la gráfica (Vulkan: vale NVIDIA, AMD e Intel).
//  Motor: Real-ESRGAN ncnn 0.2.5.0 (de xinntao; programa MIT, modelos BSD-3): 45 MB de su GitHub con huella fija. FOTO = realesrgan-x4plus; DIBUJO = realesrgan-x4plus-anime. Los dos hacen siempre x4; x2 y «mismo tamaño» = x4 y luego se reduce bien.
//  Antes se pasa la foto a un PNG derecho: el motor no entiende HEIC ni el giro de las fotos del móvil. La foto original no se toca nunca. La IA se inventa detalles: se dice en la ventana.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WI = System.Windows.Media.Imaging;
using WM = System.Windows.Media;

namespace Exe
{
    public static class Agrandar
    {
        const string Url = "https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.5.0/realesrgan-ncnn-vulkan-20220424-windows.zip", Sha = "abc02804e17982a3be33675e4d471e91ea374e65b70167abc09e31acb412802d"; static readonly string[] piezas = { "realesrgan-ncnn-vulkan.exe", "vcomp140.dll", "models/realesrgan-x4plus.bin", "models/realesrgan-x4plus.param", "models/realesrgan-x4plus-anime.bin", "models/realesrgan-x4plus-anime.param" };
        static string Dir => Lab.Ruta("agrandar"); static string Exe_ => Path.Combine(Dir, piezas[0]); public static bool Hay => piezas.All(p => File.Exists(Path.Combine(Dir, p.Replace('/', '\\')))); public static readonly string[] Ext = { ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".heic", ".avif", ".tif", ".tiff", ".jfif" };
        public class Foto { public string Ruta = "", Sale = "", Fallo = ""; public int W, H, W2, H2; public bool Hecha; } public static readonly List<Foto> L = new List<Foto>(); static Foto cual; static Bitmap antes, luego; static CancellationTokenSource corta; static double pct; static string fase = ""; public static bool Trabajando => corta != null;
        static string modo = "foto", tam = "4"; static float raya = 0.5f; static Lienzo barra; public const double Mega = 6e6;

        public static async Task Poner(string[] rs)
        {
            if (Trabajando) throw new Web.Error(0, "espera a que acabe con las de ahora."); foreach (var r in rs.Where(x => Ext.Contains(Path.GetExtension(x).ToLowerInvariant()) && File.Exists(x) && !L.Any(f => f.Ruta == x)).Take(50)) { var f = new Foto { Ruta = r }; try { await Task.Run(() => { using (var s = File.OpenRead(r)) { var c = WI.BitmapDecoder.Create(s, WI.BitmapCreateOptions.DelayCreation, WI.BitmapCacheOption.None).Frames[0]; f.W = c.PixelWidth; f.H = c.PixelHeight; if (Giro(c) is int g && (g == 90 || g == 270)) (f.W, f.H) = (f.H, f.W); } }); } catch { f.Fallo = "No sé abrir esta foto."; } L.Add(f); cual = cual == null || cual.Hecha ? f : cual; }
            await Ver(cual); V.Construir();
        }
        static int Giro(WI.BitmapFrame c) { try { var m = c.Metadata as WI.BitmapMetadata; if (m?.GetQuery("System.Photo.Orientation") is ushort o) return o == 6 ? 90 : o == 3 ? 180 : o == 8 ? 270 : 0; } catch { } return 0; }
        static WI.BitmapSource Derecha(string r) { using (var s = File.OpenRead(r)) return Derecha(s); }
        internal static WI.BitmapSource Derecha(Stream s) { { var c = WI.BitmapDecoder.Create(s, WI.BitmapCreateOptions.IgnoreColorProfile, WI.BitmapCacheOption.OnLoad).Frames[0]; int g = Giro(c); WI.BitmapSource b = c; if (g != 0) b = new WI.TransformedBitmap(c, new WM.RotateTransform(g)); b = new WI.FormatConvertedBitmap(b, WM.PixelFormats.Bgra32, null, 0); b.Freeze(); return b; } }
        static bool Transparente(WI.BitmapSource b) { var p = new byte[b.PixelWidth * 4]; for (int y = 0; y < b.PixelHeight; y++) { b.CopyPixels(new System.Windows.Int32Rect(0, y, b.PixelWidth, 1), p, p.Length, 0); for (int i = 3; i < p.Length; i += 4) if (p[i] < 250) return true; } return false; }
        static void Png(WI.BitmapSource b, string r) { var e = new WI.PngBitmapEncoder(); e.Frames.Add(WI.BitmapFrame.Create(b)); using (var s = File.Create(r)) e.Save(s); }

        static async Task Preparar(CancellationToken ct)
        {
            if (Hay) return; fase = "Bajando la IA (45 MB, solo la primera vez)"; pct = 0; V.Construir(); var z = Path.Combine(Dir, "motor.zip"); await Piezas.Bajar(Url, Sha, z, p => { pct = p; barra?.Invalidate(); }, ct);
            await Task.Run(() => { using (var a = System.IO.Compression.ZipFile.OpenRead(z)) foreach (var p in piezas) { var r = Path.Combine(Dir, p.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(r)); using (var s = a.GetEntry(p).Open()) using (var f = File.Create(r + ".parte")) s.CopyTo(f); if (File.Exists(r)) File.Delete(r); File.Move(r + ".parte", r); } File.Delete(z); });
        }
        public static async Task Empezar()
        {
            if (Trabajando) { corta.Cancel(); return; } var hay = L.Where(f => f.Fallo == "" && !f.Hecha).ToList(); if (hay.Count == 0) { foreach (var f in L.Where(f => f.W > 0)) { f.Hecha = false; f.Sale = ""; f.Fallo = ""; } hay = L.Where(f => f.W > 0).ToList(); } if (hay.Count == 0) throw new Web.Error(0, "pon antes una foto."); corta = new CancellationTokenSource(); var ct = corta.Token; int bien = 0;
            try { await Preparar(ct); foreach (var f in hay) { cual = f; await Ver(f); try { await Una(f, hay.IndexOf(f), hay.Count, ct); bien++; await Ver(f); } catch (OperationCanceledException) { throw; } catch (Exception ex) { f.Fallo = ex is Web.Error ? ex.Message : Red.Explicar(ex); if (!(ex is Web.Error)) App.Log("agrandar", ex); } V.Construir(); } if (bien > 0) { V.Di(bien == 1 ? "Listo. Está al lado de la original." : "Listas " + bien + ". Están al lado de las originales."); Gratis.Avisar(bien == 1 ? "La foto ya está agrandada." : "Las " + bien + " fotos ya están agrandadas."); } }
            finally { corta = null; fase = ""; V.Construir(); }
        }
        static async Task Una(Foto f, int i, int n, CancellationToken ct)
        {
            double px = (double)f.W * f.H; if (px > Mega && tam != "1") throw new Web.Error(0, "Ya es grande (" + f.W + " x " + f.H + "). Prueba con MISMO TAMAÑO."); fase = n > 1 ? "Foto " + (i + 1) + " de " + n : "Mejorando la foto"; pct = 0; V.Construir(); var tmp = Path.Combine(Dir, "tmp" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(tmp); string a = Path.Combine(tmp, "a.png"), b = Path.Combine(tmp, "b.png"); try
            {
                bool tr = false; await Task.Run(() => { var o = Derecha(f.Ruta); tr = Transparente(o); if (px > Mega) { double k = Math.Sqrt(Mega / px); var e = new WI.TransformedBitmap(o, new WM.ScaleTransform(k, k)); e.Freeze(); o = e; } if (!tr) { var c = new WI.FormatConvertedBitmap(o, WM.PixelFormats.Bgr24, null, 0); c.Freeze(); o = c; } Png(o, a); }, ct); if (File.Exists(b)) File.Delete(b);
                var (cod, dijo) = await Piezas.Correr(Exe_, new[] { "-i", a, "-o", b, "-n", modo == "foto" ? "realesrgan-x4plus" : "realesrgan-x4plus-anime", "-s", "4", "-m", Path.Combine(Dir, "models") }, Dir, l => { var m = Regex.Match(l, @"^([\d.,]+)%"); if (m.Success) { pct = Util.Num(m.Groups[1].Value.Replace(',', '.')) / 100; barra?.Invalidate(); } }, ct);
                if (cod != 0 || !File.Exists(b)) { App.Log("agrandar: motor", new Exception(cod + ": " + dijo)); throw new Web.Error(0, Regex.IsMatch(dijo, "vkCreateInstance|no vulkan|invalid gpu", RegexOptions.IgnoreCase) ? "Tu gráfica no vale para esto (le falta Vulkan). Prueba a actualizar su driver." : Regex.IsMatch(dijo, "vkAllocate|out of", RegexOptions.IgnoreCase) ? "La gráfica se ha quedado sin memoria. Cierra el juego y prueba otra vez." : "La gráfica no ha podido con esta foto."); }
                bool jpg = !tr && Regex.IsMatch(Path.GetExtension(f.Ruta), "jpe?g|jfif|heic|avif", RegexOptions.IgnoreCase); int w2 = tam == "4" ? f.W * 4 : tam == "2" ? f.W * 2 : f.W, h2 = tam == "4" ? f.H * 4 : tam == "2" ? f.H * 2 : f.H; string sal = null; await Task.Run(() =>
                {
                    WI.BitmapSource s; using (var q = File.OpenRead(b)) s = WI.BitmapDecoder.Create(q, WI.BitmapCreateOptions.None, WI.BitmapCacheOption.OnLoad).Frames[0]; if (s.PixelWidth != w2 || s.PixelHeight != h2) { var v = new WM.DrawingVisual(); WM.RenderOptions.SetBitmapScalingMode(v, WM.BitmapScalingMode.Fant); using (var d = v.RenderOpen()) d.DrawImage(s, new System.Windows.Rect(0, 0, w2, h2)); var rt = new WI.RenderTargetBitmap(w2, h2, 96, 96, WM.PixelFormats.Pbgra32); rt.Render(v); s = rt; }
                    if (!tr) s = new WI.FormatConvertedBitmap(s, WM.PixelFormats.Bgr24, null, 0); sal = Piezas.Libre(Path.Combine(Path.GetDirectoryName(f.Ruta), Path.GetFileNameWithoutExtension(f.Ruta) + (tam == "1" ? " (mejorada)" : " (x" + tam + ")") + (jpg ? ".jpg" : ".png"))); if (jpg) { var e = new WI.JpegBitmapEncoder { QualityLevel = 95 }; e.Frames.Add(WI.BitmapFrame.Create(s)); using (var o = File.Create(sal)) e.Save(o); } else Png(s, sal);
                }); f.W2 = w2; f.H2 = h2; f.Sale = sal; f.Hecha = true;
            }
            finally { foreach (var x in new[] { a, b }) try { File.Delete(x); } catch { } try { Directory.Delete(tmp); } catch { } }
        }
        static async Task Ver(Foto f) { var (a, b) = await Task.Run(() => (f == null || f.Fallo != "" ? null : Mini(f.Ruta), f == null || f.Sale == "" ? null : Mini(f.Sale))); var (x, y) = (antes, luego); antes = a; luego = b; x?.Dispose(); y?.Dispose(); V.Construir(); }
        /// para la ventana: el trozo del medio, para que se note la diferencia
        static Bitmap Mini(string r) { try { WI.BitmapSource s = Derecha(r); int w = s.PixelWidth, h = s.PixelHeight; double k = 1; if (w > 2400 || h > 2400) k = 2400.0 / Math.Max(w, h); if (k < 1) { var t = new WI.TransformedBitmap(s, new WM.ScaleTransform(k, k)); s = t; } using (var m = new MemoryStream()) { var e = new WI.PngBitmapEncoder(); e.Frames.Add(WI.BitmapFrame.Create(s)); e.Save(m); using (var i = Image.FromStream(m)) return new Bitmap(i); } } catch { return null; } }

        // ---------- ventana ----------
        public static readonly Vista V = new Vista("Agrandar fotos", 720, 640, Construir) { Pie = () => "Se hace en tu PC. La original no se toca.", Soltar = a => V.Hacer(() => Poner(a)) };
        public static void Mostrar() => V.Mostrar(); public static void MostrarCon(string[] r) { V.Mostrar(); V.Hacer(() => Poner(r)); } public static void CerrarTodo() { corta?.Cancel(); V.Cerrar(); antes?.Dispose(); luego?.Dispose(); antes = luego = null; L.Clear(); cual = null; }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; barra = null; V.B("ELEGIR FOTOS", 4, y, 150, 36, () => { using (var d = new OpenFileDialog { Multiselect = true, Filter = "Fotos|" + string.Join(";", Ext.Select(e => "*" + e)) }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Poner(d.FileNames)); }, 10, L.Count == 0, Trabajando);
            if (L.Count == 0) { V.T("o suéltalas aquí encima", 168, y + 9, 300, 20, 10, Vista.Gris); V.Parrafo("Para fotos pequeñas, borrosas o muy comprimidas: salen más grandes y más nítidas.\n\nLa IA se imagina los detalles que faltan. En caras muy pequeñas o en letras puede inventarse cosas.", 6, y + 60, w, 10.5, Vista.Blanco); return; }
            V.Fila(new[] { ("foto", "ES UNA FOTO"), ("dibujo", "ES UN DIBUJO") }, modo, 176, y + 4, 128, v => modo = v); V.B("VACIAR", w - 88, y + 4, 90, 28, () => { if (Trabajando) return; L.Clear(); cual = null; V.Hacer(() => Ver(null)); }, 8.5, false, Trabajando); y += 46; int x = V.Fila(new[] { ("2", "EL DOBLE"), ("4", "x4"), ("1", "MISMO TAMAÑO") }, tam, 4, y, 122, v => tam = v);
            if (cual != null) V.T(cual.W + " x " + cual.H + "   →   " + (tam == "1" ? cual.W + " x " + cual.H : cual.W * int.Parse(tam) + " x " + cual.H * int.Parse(tam)), x + 10, y + 5, 260, 20, 10, Vista.Gris); y += 38;
            Lienzo c = null; c = V.Pinta(4, y, w, 340, g => Pinta(g, w, 340)); c.Cursor = Cursors.SizeWE; c.MouseMove += (s, e) => { if (luego == null) return; raya = Math.Max(0, Math.Min(1, e.X / (float)c.Width)); c.Invalidate(); }; y += 350;
            if (Trabajando) { barra = V.Pinta(4, y, w - 140, 34, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 140, 34); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)((w - 140) * pct), 34); using (var f = G.FntP("Arial", 10, FontStyle.Bold)) g.DrawString(fase + "  " + (pct * 100).ToString("0") + " %", f, Brushes.White, 8, 8); }); V.B("PARAR", w - 126, y, 130, 34, () => corta?.Cancel(), 10); }
            else { bool toda = L.All(f => f.Hecha || f.Fallo != ""); V.B(toda ? "OTRA VEZ, ASÍ" : L.Count(f => !f.Hecha && f.Fallo == "") > 1 ? "MEJORAR LAS " + L.Count(f => !f.Hecha && f.Fallo == "") : "MEJORARLA", 4, y, 220, 36, () => V.Hacer(Empezar), 11, !toda); if (cual != null && cual.Hecha) V.B("VERLA EN SU CARPETA", 234, y, 210, 36, () => { Vista.UltimoAbierto = cual.Sale; if (!Lab.Prueba) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + cual.Sale + "\""); }, 9.5, true); } y += 44;
            if (cual != null && cual.Fallo != "") y = V.Parrafo(cual.Fallo, 6, y, w, 10, Vista.Ambar); if (L.Count > 1) foreach (var f in L) { var q = f; V.B(Path.GetFileName(f.Ruta), 4, y, 380, 26, () => { cual = q; V.Hacer(() => Ver(q)); }, 8.5, f == cual); V.T(f.Fallo != "" ? "✖ " + f.Fallo : f.Hecha ? "✔ hecha" : "esperando", 394, y + 5, w - 396, 18, 9, f.Fallo != "" ? Vista.Ambar : f.Hecha ? Vista.Verde : Vista.Gris); y += 30; }
        }
        static void Pinta(Graphics g, int w, int h)
        {
            using (var b = new SolidBrush(Tema.TC(25))) g.FillRectangle(b, 0, 0, w, h); if (antes == null) return; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; float k = Math.Min(w / (float)antes.Width, h / (float)antes.Height); var r = new RectangleF((w - antes.Width * k) / 2, (h - antes.Height * k) / 2, antes.Width * k, antes.Height * k); g.DrawImage(antes, r); if (luego == null) return;
            float x = w * raya; g.SetClip(new RectangleF(x, 0, w - x, h)); g.DrawImage(luego, r); g.ResetClip(); using (var p = new Pen(Color.White, 2)) g.DrawLine(p, x, 0, x, h); using (var f = G.FntP("Arial", 9, FontStyle.Bold)) using (var b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) { g.FillRectangle(b, 6, 6, 58, 20); g.DrawString("ANTES", f, Brushes.White, 10, 9); g.FillRectangle(b, w - 76, 6, 70, 20); g.DrawString("DESPUÉS", f, Brushes.White, w - 74, 9); }
        }
    }
}
