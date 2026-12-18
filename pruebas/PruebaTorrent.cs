// Torrents: instala aria2 (de verdad, de GitHub) en una carpeta de prueba, baja un torrent legal y pequeño (una grabación
// de 1930 de dominio público en archive.org, sin compartir al acabar), un magnet (que se queda buscando), pausar, quitar,
// que lo que va a medias se guarda al cerrar y vuelve, el botón del panel y la orden de voz. Todo fuera de la pantalla.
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
                Ok(await Esperar(() => Aria2.Vivo, 15000), "el motor arranca (escondido)");
                var items = new List<Aria2.Item>();
                bool foto2 = false;
                await EsperarA(async () =>
                {
                    items = await Aria2.Lista();
                    if (!foto2 && items.Any(i => i.Hecho > 0)) { foto2 = true; Foto(Torrent.Ventana, "2_bajando"); }
                    return items.Any(i => i.Acabado && !i.SoloInfo);
                }, 240000);
                var hecho = items.FirstOrDefault(i => i.Acabado);
                L($"  lista: {string.Join(" | ", items.Select(i => $"{i.Nombre} {i.Estado} {i.Hecho}/{i.Total} err={i.Error}"))}");
                Ok(hecho != null, $"el torrent se baja entero ({hecho?.Nombre}, {Util.Tam(hecho?.Total ?? 0)})");
                var archivos = Directory.Exists(bajadas) ? Directory.GetFiles(bajadas, "*", SearchOption.AllDirectories) : new string[0];
                L("  archivos: " + string.Join(", ", archivos.Select(Path.GetFileName).Take(8)));
                Ok(archivos.Any(a => a.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && new FileInfo(a).Length > 100000), "el .mp3 está en la carpeta elegida");
                await Torrent.Actualizar(); await Task.Delay(1500); await Torrent.Actualizar();
                Foto(Torrent.Ventana, "3_acabado");
                Ok(hecho != null && await EsperarA(async () => (await Aria2.Lista()).Any(i => i.Gid == hecho.Gid && i.Estado == "complete"), 15000), "con «compartir: nada», al acabar deja de compartir");
                var mp3 = Directory.GetFiles(bajadas, "*.mp3", SearchOption.AllDirectories);

                // 2) un magnet sin nadie que lo tenga: se queda buscando; pausar; se guarda al cerrar y vuelve; quitar
                // límite de subida: el botón lo cambia en el motor en marcha
                Torrent.Ventana.Controls.OfType<Button>().First(b => b.Text == "200 KB/s").PerformClick();
                await Task.Delay(500);
                var go = await Aria2.Rpc("getGlobalOption") as Dictionary<string, object>;
                Ok(App.Aj.TorSubida == 200 && go != null && go.TryGetValue("max-overall-upload-limit", out var lim) && lim?.ToString() == "204800", "LÍMITE DE SUBIDA 200 KB/s llega al motor (" + (go != null && go.ContainsKey("max-overall-upload-limit") ? go["max-overall-upload-limit"] : "?") + ")");
                Torrent.Ventana.Controls.OfType<Button>().Last(b => b.Text == "SIN LÍMITE").PerformClick();
                // compartir al acabar: el botón cambia el motor al momento
                Torrent.Ventana.Controls.OfType<Button>().First(b => b.Text == "2 HORAS").PerformClick();
                await Task.Delay(600);
                var go2 = await Aria2.Rpc("getGlobalOption") as Dictionary<string, object>;
                Ok(go2 != null && go2.TryGetValue("seed-time", out var st) && st?.ToString() == "120", "AL ACABAR, COMPARTIR 2 HORAS llega al motor al momento");
                Torrent.Ventana.Controls.OfType<Button>().First(b => b.Text == "NADA").PerformClick();
                await Task.Delay(600);
                Torrent.Añadir(Magnet);
                Ok(await EsperarA(async () => (await Aria2.Lista()).Any(i => i.SoloInfo), 15000), "un magnet sale como «buscando la información»");
                var mg = (await Aria2.Lista()).First(i => i.SoloInfo);
                await Aria2.Pausar(mg.Gid);
                Ok(await EsperarA(async () => (await Aria2.Lista()).Any(i => i.Gid == mg.Gid && i.Estado == "paused"), 8000), "PAUSAR lo pone en pausa");
                await Aria2.Seguir(mg.Gid);
                await Torrent.Actualizar(); Foto(Torrent.Ventana, "4_magnet");
                Aria2.Parar();
                var ses = Path.Combine(Aria2.Datos, "sesion.txt");
                Ok(!Aria2.Vivo && File.Exists(ses) && File.ReadAllText(ses).Contains("0123456789abcdef"), "al cerrar, el magnet a medias queda guardado");
                Ok(Aria2.Arrancar() && await EsperarA(async () => (await Aria2.Lista()).Any(i => i.Nombre.Contains("buscando") || i.Nombre.Contains("prueba")), 15000),
                    "al volver a abrir, sigue en la lista");
                foreach (var it in await Aria2.Lista()) await Aria2.Quitar(it);
                Ok(await EsperarA(async () => (await Aria2.Lista()).Count == 0, 10000), "QUITAR los quita de la lista");
                Ok(mp3.Length > 0 && mp3.All(File.Exists), "quitar de la lista no borra lo ya bajado");
                // 2b) CANCELAR una descarga a medias (a 50 KB/s para que no acabe): dos clics, desaparece y se borra lo bajado
                var bajadas2 = Path.Combine(Sal, "bajadas2"); Directory.CreateDirectory(bajadas2);
                App.Aj.TorCarpeta = bajadas2; App.Aj.TorLimite = 50; await Aria2.Opciones();
                Torrent.Añadir(Url);
                Aria2.Item amedias = null;
                Ok(await EsperarA(async () => { amedias = (await Aria2.Lista()).FirstOrDefault(i => !i.Acabado && i.Hecho > 100000 && !i.SoloInfo); return amedias != null; }, 60000), "una descarga a medias para cancelar");
                await Torrent.Actualizar();
                Torrent.Elegir(amedias.Gid);
                var bq = Torrent.Ventana.Controls.OfType<Button>().First(b => b.Text == "CANCELAR DESCARGA");
                Ok(true, "el botón dice «CANCELAR DESCARGA» con una a medias elegida");
                bq.PerformClick(); await Task.Delay(300);
                Ok(bq.Text.StartsWith("¿SEGURO?") && (await Aria2.Lista()).Any(i => i.Gid == amedias.Gid), "el primer clic solo pregunta (" + bq.Text + ")");
                Foto(Torrent.Ventana, "5_cancelar");
                var antes = Directory.GetFiles(bajadas2, "*", SearchOption.AllDirectories).Length;
                bq.PerformClick();
                Ok(await EsperarA(async () => !(await Aria2.Lista()).Any(i => i.Gid == amedias.Gid), 10000), "el segundo clic la cancela (sale de la lista)");
                await Task.Delay(1500);
                var quedan2 = Directory.GetFiles(bajadas2, "*", SearchOption.AllDirectories);
                L($"  archivos antes {antes}, después {quedan2.Length}: {string.Join(", ", quedan2.Select(Path.GetFileName))}");
                Ok(antes > 0 && quedan2.Length == 0, "y borra lo bajado a medias");
                Ok(mp3.All(File.Exists), "lo de otras descargas no se toca");
                App.Aj.TorLimite = 0; await Aria2.Opciones();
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
