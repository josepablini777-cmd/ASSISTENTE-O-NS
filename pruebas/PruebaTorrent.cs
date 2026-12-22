// Torrents: instala aria2 (de verdad, de GitHub) en una carpeta de prueba, baja un torrent legal y pequeño (una grabación
// de 1930 de dominio público en archive.org, sin compartir al acabar), un magnet que no tiene nadie, el botón del panel y la orden de voz. Todo fuera
// de la pantalla. Lo demás (pausar, cancelar, motor mudo, elegir archivos...) está en PruebaTorrentLocal, sin internet.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaTorrent
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "torrent");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { lock (log) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(250); } return true; }
        static async Task<bool> EsperarA(Func<Task<bool>> c, int ms) { int t = Environment.TickCount + ms; while (true) { try { if (await c()) return true; } catch { } if (Environment.TickCount > t) return false; await Task.Delay(400); } }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        const string Url = "https://archive.org/download/1930-sam-lanin-exactly-like-you-smith-ballew-vocal/1930-sam-lanin-exactly-like-you-smith-ballew-vocal_archive.torrent";
        const string Magnet = "magnet:?xt=urn:btih:0123456789abcdef0123456789abcdef01234567&dn=prueba-c00lgui";

        static async Task Pasos(VentanaPanel p)
        {
            var bajadas = Path.Combine(Sal, "bajadas");
            try
            {
                var nombres = p.Grid.Controls.OfType<Button>().Where(x => x.Tag is BotonDef).Select(x => ((BotonDef)x.Tag).Nombre).ToList();
                Ok(nombres.Contains("Torrents"), "el panel tiene el botón «Torrents»");
                var t = Voz.Emular("abre los torrents");
                Ok(t != null && Voz.Hacer(t) && Torrent.Ventana != null && Torrent.Ventana.Visible, "voz: «abre los torrents» abre la ventana");
                Torrent.Ventana.Location = new Point(-5000, 100);
                await Task.Delay(300);
                Foto(Torrent.Ventana, "1_vacia");
                Ok(!Aria2.Hay, "al empezar no hay motor (carpeta de prueba vacía)");

                // 1) añadir el .torrent: instala el motor y baja
                Directory.CreateDirectory(bajadas);
                App.Aj.TorCarpeta = bajadas; App.Aj.TorCompartir = 0; App.Aj.TorLimite = 0;
                Torrent.Añadir(Url);
                Ok(await Esperar(() => Aria2.Hay, 120000), "el motor (aria2) se baja de GitHub con su huella comprobada");

                FichaTor f = null; bool foto2 = false;
                Ok(await Esperar(() => { f = TorrentLista.Fichas.FirstOrDefault(); if (f?.Estado == "elegir" && Torrent.Elige != null) { Foto(Torrent.Elige, "2_elegir"); Torrent.Elige.Controls.OfType<Button>().First(b => b.Text == "BAJAR").PerformClick(); } if (!foto2 && f?.Vel > 0) { foto2 = true; Foto(Torrent.Ventana, "2_bajando"); } return f != null && f.Acabado; }, 150000), $"el torrent se baja entero ({f?.Nombre}, {f?.Estado} {f?.Error}, {Util.Tam(f?.Total ?? 0)})");
                var mp3 = Directory.GetFiles(bajadas, "*.mp3", SearchOption.AllDirectories); Ok(mp3.Length > 0 && new FileInfo(mp3[0]).Length > 100000, "el .mp3 está en la carpeta elegida");
                await Task.Delay(1500); Foto(Torrent.Ventana, "3_acabado"); Ok(f != null && Aria2.Vivo && await Esperar(() => !f.Comparte, 15000), "con «compartir: nada», al acabar deja de compartir");
                // un magnet que no tiene nadie se queda pidiendo datos (con trackers y DHT de verdad)
                Torrent.Añadir(Magnet); await Task.Delay(6000); var mg = TorrentLista.Fichas.First(x => x.Total == 0); Ok(mg.Estado == "info", "un magnet sin nadie sigue pidiendo datos (" + mg.Estado + " " + mg.Error + ")"); Foto(Torrent.Ventana, "4_magnet"); await TorrentLista.Quitar(mg, false);
                await TorrentLista.Quitar(f, false); Ok(mp3.All(File.Exists), "quitar de la lista no borra lo ya bajado");
                // 3) soltar un .torrent en el panel: sale en el menú
                var tor = Path.Combine(Sal, "prueba.torrent"); File.WriteAllText(tor, "x");
                var menu = p.SoltarArchivos(new[] { tor });
                Ok(menu.Items.Cast<ToolStripItem>().Any(i => i.Text.StartsWith("Descargar el torrent")), "soltar un .torrent en el panel: «Descargar el torrent»");
                menu.Dispose();
            }
            catch (Exception ex) { Ok(false, "excepción: " + ex); }
            finally
            {
                try { Aria2.Parar(); } catch { }
                await Task.Delay(500);
                var quedan = Process.GetProcessesByName("aria2c").Where(x => { try { return x.MainModule.FileName.StartsWith(Aria2.Dir, StringComparison.OrdinalIgnoreCase); } catch { return false; } }).ToList();
                Ok(quedan.Count == 0, "al final no queda ningún aria2 abierto");
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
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
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-torrent");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_MOTOR", Path.Combine(Sal, "motor"));
            Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Sal, "datos"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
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
