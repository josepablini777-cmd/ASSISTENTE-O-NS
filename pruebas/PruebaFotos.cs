// Fotos para el README / la página de GitHub: el panel con cada skin, momentos de intros, el menú de skins
// y cada ventana de herramienta con varias skins. Todo fuera de la pantalla, sin sonido.
// Las carpetas que salen en las ventanas son de mentira (C:\c00lgui_fotos\...), para no enseñar nada del usuario.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaFotos
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "fotos");
        const string Falsa = @"C:\c00lgui_fotos";
        const string Url = "https://archive.org/download/1930-sam-lanin-exactly-like-you-smith-ballew-vocal/1930-sam-lanin-exactly-like-you-smith-ballew-vocal_archive.torrent";
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }
        static Bitmap Foto(Control f)
        {
            if (f == null || f.IsDisposed || f.Width < 2) return null;
            var b = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
            return b;
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
        static Bitmap Impresa(Control f)
        {
            var b = new Bitmap(f.Width, f.Height);
            using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(f.Handle, dc, 2); g.ReleaseHdc(dc); }
            return b;
        }
        static ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
        static void Guardar(Bitmap b, string nombre)
        {
            if (b == null) { L("sin foto: " + nombre); return; }
            using (var ps = new EncoderParameters(1)) { ps.Param[0] = new EncoderParameter(Encoder.Quality, 88L); b.Save(Path.Combine(Sal, nombre + ".jpg"), jpg, ps); }
        }
        static string Limpio(string n) => new string(n.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_').ToArray());

        static readonly (string id, string nombre, Func<Form> v)[] Herr =
        {
            ("descargador", "descargar", () => Descargador.vDsc), ("musica", "musica", () => Musica.Ventana), ("taller", "taller", () => Taller.Ventana),
            ("editor", "editor", () => Editor.V), ("fondos", "fondos", () => Fondo.Ventana), ("escaner", "escaner", () => Escaner.Ventana),
            ("dns", "antianuncios", () => SinAnuncios.Ventana), ("voz", "voz", () => VozVentana.Ventana), ("torrent", "torrents", () => Torrent.Ventana),
            ("youtube", "browser", () => YouTube.Ventana),
        };

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                var lista = App.OrdenSkins.Where(n => !App.Archivadas.Contains(n)).ToList();
                L("skins: " + string.Join(", ", lista));
                // 1) el panel con cada skin
                foreach (var n in lista)
                {
                    await Esperar(() => !p.Ocupado && !p.IntroActiva, 20000);
                    if (p.SkinNombre != n) p.AplicarSkin(n);
                    await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000);
                    await Task.Delay(1500);
                    using (var b = Foto(p)) Guardar(b, "panel_" + Limpio(n));
                }
                // mosaico de todas
                var fotos = lista.Select(n => Path.Combine(Sal, "panel_" + Limpio(n) + ".jpg")).Where(File.Exists).ToList();
                const int col = 6, tw = 300;
                using (var una = Image.FromFile(fotos[0]))
                {
                    int th = una.Height * tw / una.Width, filas = (fotos.Count + col - 1) / col;
                    using (var m = new Bitmap(col * (tw + 6) + 6, filas * (th + 6) + 6))
                    using (var g = Graphics.FromImage(m))
                    {
                        g.Clear(Color.FromArgb(18, 18, 18)); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        for (int i = 0; i < fotos.Count; i++)
                            using (var im = Image.FromFile(fotos[i])) g.DrawImage(im, 6 + i % col * (tw + 6), 6 + i / col * (th + 6), tw, th);
                        Guardar(m, "todas_las_skins");
                    }
                }
                // 2) el menú de skins
                p.AplicarSkin("c00lgui");
                await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado && !p.IntroActiva, 20000);
                await Task.Delay(800);
                p.Controls.OfType<Button>().First(b => b.Text == "Skins").PerformClick();
                await Task.Delay(800);
                using (var b = Foto(p)) Guardar(b, "menu_skins");
                p.Controls.OfType<Button>().First(b => b.Text == "Skins").PerformClick();
                await Task.Delay(500);

                // 3) las ventanas de herramientas
                App.Aj.TorLimite = 40; Aria2.Opciones();
                Herramientas.Abrir("torrent", null);
                await Task.Delay(1500);
                Torrent.Añadir(Url);
                foreach (var h in Herr)
                {
                    try { Herramientas.Abrir(h.id, null); } catch (Exception ex) { L("no abre " + h.id + ": " + ex.Message); }
                    await Task.Delay(300);
                }
                VentanaAjustes.Mostrar();
                await Task.Delay(8000); // que el torrent arranque y YouTube cargue
                foreach (var n in new[] { "c00lgui", "SeaDrive", lista[lista.Count / 3], lista[2 * lista.Count / 3] })
                {
                    await Esperar(() => !p.Ocupado && !p.IntroActiva, 20000);
                    if (p.SkinNombre != n) p.AplicarSkin(n);
                    await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000);
                    await Task.Delay(1200);
                    try { VentanaAjustes.VAj?.Close(); VentanaAjustes.Mostrar(); } catch (Exception ex) { L("ajustes: " + ex.Message); }
                    foreach (var h in Herr) { var v = h.v(); if (v != null && !v.IsDisposed) { if (!v.Visible) v.Show(); v.Location = new Point(-5000, 100); } }
                    await Task.Delay(1500);
                    foreach (var h in Herr)
                    {
                        var v = h.v();
                        using (var b = v == null ? null : (h.id == "youtube" ? Impresa(v) : Foto(v))) Guardar(b, $"ventana_{h.nombre}_{Limpio(n)}");
                    }
                    using (var b = Foto(VentanaAjustes.VAj)) Guardar(b, $"ventana_ajustes_{Limpio(n)}");
                }
                Torrent.Parar();
                await Task.Delay(1000);

                // 4) momentos de intros
                App.Aj.Intros = true;
                foreach (var n in lista.Where((x, i) => i % 3 == 1))
                {
                    await Esperar(() => !p.Ocupado && !p.IntroActiva, 30000);
                    p.AplicarSkin(n);
                    if (!await Esperar(() => p.IntroActiva, 5000)) { L("sin intro: " + n); continue; }
                    int t0 = Environment.TickCount;
                    foreach (var ms in new[] { 1800, 4000 })
                    {
                        while (Environment.TickCount - t0 < ms) await Task.Delay(50);
                        if (!p.IntroActiva) break;
                        using (var b = Foto(p)) Guardar(b, $"intro_{Limpio(n)}_{ms / 1000.0:0.0}".Replace(",", "_").Replace(".", "_"));
                    }
                    await Esperar(() => !p.IntroActiva, 40000);
                }
                App.Aj.Intros = false;
            }
            catch (Exception ex) { L("excepción: " + ex); }
            finally
            {
                try { Torrent.Parar(); } catch { }
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L("FIN");
                p.Close();
                Application.ExitThread();
            }
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) { try { Directory.Delete(Sal, true); } catch { } }
            Directory.CreateDirectory(Sal);
            var torPrueba = Path.Combine(Path.GetTempPath(), "exe_pruebas", "torrent", "motor");
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-fotos");
            Environment.SetEnvironmentVariable("EXE_USUARIO", "jugador");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_MUDO", "1");
            Environment.SetEnvironmentVariable("EXE_FONDO_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_MOTOR", torPrueba);
            Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Sal, "tor_datos"));
            Environment.SetEnvironmentVariable("EXE_YT_DIR", Path.Combine(Path.GetTempPath(), "exe_pruebas", "temas_perfil_yt"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                // canciones de mentira (sonidos de las skins con nombres inventados)
                var mus = Path.Combine(Falsa, "Música"); Directory.CreateDirectory(mus);
                var mp3 = Directory.GetFiles(App.Ruta("skins"), "*.mp3", SearchOption.AllDirectories).Take(6).ToArray();
                var titulos = new[] { "Noche de neón", "Tetris en el metro", "Lluvia en la ciudad", "Samurái 2077", "Aero azul", "Último jefe" };
                for (int i = 0; i < mp3.Length; i++) File.Copy(mp3[i], Path.Combine(mus, titulos[i] + ".mp3"), true);
                Directory.CreateDirectory(Path.Combine(Falsa, "Vídeos")); Directory.CreateDirectory(Path.Combine(Falsa, "Torrents"));

                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.YtAyuda = true;
                App.Aj.DscCarpeta = Path.Combine(Falsa, "Vídeos"); App.Aj.MusCarpeta = mus; App.Aj.MusUltCarpeta = ""; App.Aj.TorCarpeta = Path.Combine(Falsa, "Torrents"); App.Aj.TorCompartir = 0;
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                bool empezado = false;
                var reloj = new Timer { Interval = 300 };
                reloj.Tick += (s, e) =>
                {
                    var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR"));
                    if (cont != null) { cont.PerformClick(); return; }
                    if (!empezado && !p.Ocupado && !p.IntroActiva) { empezado = true; reloj.Stop(); _ = Pasos(p); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            finally
            {
                foreach (var kv in guard) Devolver(kv.Key, kv.Value);
                Bandeja.Quitar();
                try { Directory.Delete(Falsa, true); } catch { }
            }
        }
    }
}
