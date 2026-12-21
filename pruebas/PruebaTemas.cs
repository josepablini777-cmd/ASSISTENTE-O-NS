// Pasada visual: el panel y todas las ventanas de herramientas con cada skin, en hojas de 4 skins
// (para ver si las ventanas van a juego con la skin). Todo fuera de la pantalla.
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
    public static class PruebaTemas
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "temas");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }
        static Bitmap Foto(Control f)
        {
            if (f == null || f.IsDisposed || f.Width < 2) return null;
            var b = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
            return b;
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
        delegate bool EP(IntPtr h, IntPtr l);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, EP f, IntPtr l);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
        // como la ve Windows de verdad (con los restos que se queden pintados), no como DrawToBitmap
        static Bitmap Impresa(Control f)
        {
            var b = new Bitmap(f.Width, f.Height);
            using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(f.Handle, dc, 2); g.ReleaseHdc(dc); }
            return b;
        }
        static Form[] Ventanas() => new Form[] { VozVentana.Ventana, Descargador.vDsc, Musica.Ventana, Taller.Ventana, Editor.V, Fondo.Ventana, Escaner.Ventana, SinAnuncios.Ventana, YouTube.Ventana, Torrent.Ventana, Drivers.Ventana, VentanaAjustes.VAj };

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                var skins = Environment.GetEnvironmentVariable("EXE_TEMAS_SKINS");
                var lista = string.IsNullOrEmpty(skins) ? App.OrdenSkins.Where(n => !App.Archivadas.Contains(n)).ToList() : skins.Split(',').ToList();
                // se abren una vez; al cambiar de skin se recolorean solas (Tema.Recolorear)
                foreach (var q in new[] { "voz", "descargador", "musica", "taller", "editor", "fondos", "escaner", "dns", "youtube", "torrent", "drivers" })
                {
                    try { Herramientas.Abrir(q, null); } catch (Exception ex) { L("no abre " + q + ": " + ex.Message); }
                    await Task.Delay(200);
                }
                VentanaAjustes.Mostrar();
                await Task.Delay(500);
                int hoja = 0; var filas = new List<Bitmap>();
                foreach (var n in lista)
                {
                    await Esperar(() => !p.Ocupado && !p.IntroActiva, 20000);
                    if (p.SkinNombre != n && Environment.GetEnvironmentVariable("EXE_TEMAS_MENU") == "1")
                    {
                        // como el usuario: botón Skins → buscar la página donde sale → clic en su tarjeta
                        p.Controls.OfType<Button>().First(b => b.Text == "Skins").PerformClick();
                        await Task.Delay(400);
                        for (int pg = 0; pg < 20 && !p.Grid.Controls.OfType<Button>().Any(b => b.Text.StartsWith(n)); pg++) { p.Controls.OfType<Button>().Last(b => b.Text == ">").PerformClick(); await Task.Delay(150); }
                        Foto(p).Save(Path.Combine(Sal, $"menu_{n}.png"));
                        p.Grid.Controls.OfType<Button>().First(b => b.Text.StartsWith(n)).PerformClick();
                        await Task.Delay(2500);
                        await Esperar(() => !p.Ocupado && !p.IntroActiva, 20000);
                        await Task.Delay(800);
                        Impresa(p).Save(Path.Combine(Sal, $"tras_menu_{n}.png"));
                        // las ventanitas (controles) que Windows ve dentro del panel: no debe quedar nada de la skin de antes
                        var hijos = new List<string>();
                        EnumChildWindows(p.Handle, (h, x) => { var sb = new System.Text.StringBuilder(200); GetWindowText(h, sb, 200); hijos.Add(sb.ToString()); return true; }, IntPtr.Zero);
                        var restos = hijos.Where(t => t == "c00lgui" || t == "v8.0" || t.Contains("\n")).ToList();
                        L($"FALLO-CHECK tras el menú → {n}: {hijos.Count} controles en Windows, {p.Controls.Count} en el panel; restos de antes: {restos.Count} {(restos.Count == 0 ? "OK" : "FALLA")}");
                    }
                    if (p.SkinNombre != n) p.AplicarSkin(n);
                    await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000);
                    await Task.Delay(700);
                    try { VentanaAjustes.VAj?.Close(); VentanaAjustes.Mostrar(); } catch (Exception ex) { L("ajustes: " + ex.Message); }
                    foreach (var v in Ventanas()) if (v != null && !v.IsDisposed) { if (!v.Visible) v.Show(); v.Location = new Point(-5000, 100); }
                    await Task.Delay(300);
                    var a = Tema.Acento();
                    L($"{n}: acento #{a.R:X2}{a.G:X2}{a.B:X2}  (estilo {App.Skins[n].S("Estilo")})");
                    var fotos = new List<Bitmap> { Foto(p) };
                    fotos.AddRange(Ventanas().Select(Foto));
                    if (Environment.GetEnvironmentVariable("EXE_TEMAS_GRANDE") == n)
                        for (int i = 0; i < fotos.Count; i++) if (fotos[i] != null) fotos[i].Save(Path.Combine(Sal, $"grande_{i:00}.png"), ImageFormat.Png);
                    const int alto = 260;
                    int ancho = 140 + fotos.Where(f => f != null).Sum(f => f.Width * alto / f.Height + 6);
                    var fila = new Bitmap(ancho, alto + 4);
                    using (var g = Graphics.FromImage(fila))
                    {
                        g.Clear(Color.FromArgb(40, 40, 40));
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        using (var br = new SolidBrush(a)) g.FillRectangle(br, 4, 40, 60, 60);
                        using (var ft = new Font("Arial", 11, FontStyle.Bold)) g.DrawString(n, ft, Brushes.White, new RectangleF(4, 4, 134, 36));
                        int x = 140;
                        foreach (var f in fotos) { if (f == null) continue; int w = f.Width * alto / f.Height; g.DrawImage(f, x, 2, w, alto); x += w + 6; f.Dispose(); }
                    }
                    filas.Add(fila);
                    if (filas.Count == 4 || n == lista.Last())
                    {
                        int W = filas.Max(f => f.Width), H = filas.Sum(f => f.Height + 4);
                        using (var h = new Bitmap(W, H))
                        using (var g = Graphics.FromImage(h))
                        {
                            g.Clear(Color.FromArgb(40, 40, 40)); int y = 0;
                            foreach (var f in filas) { g.DrawImage(f, 0, y); y += f.Height + 4; f.Dispose(); }
                            h.Save(Path.Combine(Sal, $"hoja_{++hoja:00}.png"), ImageFormat.Png);
                        }
                        filas.Clear();
                    }
                }
            }
            catch (Exception ex) { L("excepción: " + ex); }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L("FIN");
                p.Close();
                Application.ExitThread();
            }
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) { try { Directory.Move(Sal, Sal + "_viejo_" + DateTime.Now.ToString("HHmmss")); } catch { } }
            Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-temas");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_MUDO", "1");
            Environment.SetEnvironmentVariable("EXE_FONDO_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Path.GetTempPath(), "exe_pruebas", "temas_tor"));
            var drvFalso = Path.Combine(Path.GetTempPath(), "exe_pruebas", "temas_drv.json");
            File.WriteAllText(drvFalso, "{\"graficas\":[{\"nombre\":\"Gráfica de prueba\",\"version\":\"1.0\",\"fecha\":\"2023-01-01\",\"fabricante\":\"NVIDIA\",\"pnp\":\"PCI\\\\X\"}],\"problemas\":[{\"nombre\":\"Aparato de prueba\",\"codigo\":28}],\"wu\":[{\"titulo\":\"Driver de prueba\",\"tipo\":2,\"tam\":1000}]}");
            Environment.SetEnvironmentVariable("EXE_DRV_FALSO", drvFalso);
            Environment.SetEnvironmentVariable("EXE_YT_DIR", Path.Combine(Path.GetTempPath(), "exe_pruebas", "temas_perfil_yt"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Move(errores, Path.Combine(Path.GetTempPath(), "exe_errores_viejo_" + DateTime.Now.ToString("HHmmss") + ".txt"));
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.YtAyuda = true;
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
            finally { foreach (var kv in guard) Devolver(kv.Key, kv.Value); Bandeja.Quitar(); }
        }
    }
}
