// Prueba: la pestaña YOUTUBE MUSIC del reproductor. Fuera de la pantalla y SIN sonido (EXE_YT_MUDO, volumen 0).
// Abre music.youtube.com en la ventana de Música, busca, pone una canción (que lo tuyo se pause y al revés), la baja en MP3
// de verdad (el vídeo "Me at the zoo", 19 s) a una carpeta de prueba y mira que al cerrar no quede el navegador.
// Necesita internet y el motor (EXE_MOTOR = la carpeta herramientas con yt-dlp y ffmpeg).
// Resultado en %TEMP%\exe_pruebas\musicayt\resultado.txt y fotos (PrintWindow: también lo de WebView2).
// Compilar:  compilar.ps1 -Salida pruebas\bin\PruebaMusicaYt.exe -Extra pruebas\PruebaMusicaYt.cs -Main Exe.Pruebas.PruebaMusicaYt
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaMusicaYt
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "musicayt");
        static readonly string Tonos = Path.Combine(Path.GetTempPath(), "exe_pruebas", "musica");
        const string Zoo = "jNQXAC9IVRw";
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { lock (log) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
        static void Foto(string n)
        {
            var f = Musica.Ventana; if (f == null) return;
            using (var b = new Bitmap(f.Width, f.Height))
            {
                using (var g = Graphics.FromImage(b)) { var hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                b.Save(Path.Combine(Sal, n + ".png"));
            }
            L("foto " + n);
        }
        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t0 = App.Ahora; while (!c()) { if (App.Ahora - t0 > ms) return false; await Task.Delay(250); } return true; }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) { try { Directory.Delete(Sal, true); } catch { } }
            Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-musicayt");
            Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_MUDO", "1");
            Environment.SetEnvironmentVariable("EXE_YT_DIR", Path.Combine(Sal, "perfil"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "musica.cache" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.MusCarpeta = Tonos; App.Aj.MusUltCarpeta = ""; App.Aj.MusVolumen = 0; App.Aj.MusFundido = 0;
                App.Aj.YtUblock = true; App.Aj.YtMirado = "";
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var fuera = new Timer { Interval = 100 };
                fuera.Tick += (s, e) => { p.Location = new Point(-5000, 100); if (Musica.Ventana != null) Musica.Ventana.Location = new Point(-5000, 700); if (App.Aj.MusVolumen != 0) App.Aj.MusVolumen = 0; };
                p.Shown += async (s, e) =>
                {
                    fuera.Start();
                    try { await Correr(); }
                    catch (Exception ex) { Ok(false, "excepción: " + ex); }
                    finally { fuera.Stop(); p.Close(); }
                };
                Application.Run(p);
                Ok(Musica.Ventana == null && Musica.YtV == null, "al cerrar el panel no queda ni la ventana ni el navegador");
            }
            catch (Exception ex) { Ok(false, "ERROR fatal: " + ex); }
            finally
            {
                foreach (var kv in guard) { try { Devolver(kv.Key, kv.Value); } catch (Exception ex) { L("no se pudo devolver " + kv.Key + ": " + ex.Message); } }
                L(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
            }
        }

        static async Task Correr()
        {
            await Task.Delay(1200);
            Musica.Mostrar();
            Ok(Musica.Ventana != null && !Musica.ModoYt, "se abre en MI MÚSICA");
            Musica.TocarLista(Musica.Vista, 0);
            await Task.Delay(1500);
            Ok(Musica.SonandoLocal, "suena lo tuyo: " + Musica.Actual?.Titulo);
            Foto("1_mimusica");

            // la pestaña
            Musica.Modo(true);
            Ok(Musica.ModoYt, "pestaña YOUTUBE MUSIC");
            bool listo = await Esperar(() => Musica.YtV != null && Musica.YtV.Listo && Musica.YtV.Direccion.Contains("music.youtube.com"), 90000);
            Ok(listo, "abre music.youtube.com: " + Musica.YtV?.Direccion + " (WebView2 " + Musica.YtV?.Motor + ")");
            if (!listo) { L("problema: " + Musica.YtProblema); return; }
            await Task.Delay(4000);
            if (Musica.YtV.Direccion.Contains("consent."))
            {
                // perfil nuevo en Europa: primero el aviso de cookies de Google (el usuario lo ve una vez)
                Foto("2a_cookies");
                var r = await Musica.YtV.Js("(function(){var b=[...document.querySelectorAll('button')].find(x=>/Rechazar todo|Reject all/.test(x.textContent));if(b){b.click();return 'rechazadas'}return 'no hay botón'})()");
                L("aviso de cookies: " + r);
                Ok(await Esperar(() => Musica.YtV.Direccion.StartsWith("https://music.youtube.com"), 20000), "tras el aviso de cookies, YouTube Music: " + Musica.YtV.Direccion);
            }
            await Esperar(() => Musica.YtV.UBlockActivo, 60000);
            await Task.Delay(6000);
            Foto("2_inicio");
            L("uBlock: " + (Musica.YtV.UBlockActivo ? "activo " + Musica.YtV.UBlockTag : "no") + " | estado: " + Musica.YtEstado);

            Musica.BuscarYt("me at the zoo");
            await Task.Delay(6000);
            Ok(Musica.YtV.Direccion.Contains("music.youtube.com/search?q="), "BUSCAR va a la búsqueda de YouTube Music: " + Musica.YtV.Direccion);
            Foto("3_buscar");

            // poner una canción: lo tuyo se pausa
            var cancion = Environment.GetEnvironmentVariable("EXE_MUSYT_ID") is string ci && ci != "" ? ci : "dQw4w9WgXcQ";
            Musica.YtV.Ir("https://music.youtube.com/watch?v=" + cancion);
            bool suena = await Esperar(() => Musica.YtAhora.Id == cancion && Musica.YtAhora.Suena, 40000);
            if (!suena) L("el reproductor dice: " + await Musica.YtV.Js("(function(){try{var p=document.getElementById('movie_player');var r=p.getPlayerResponse();return JSON.stringify(r.playabilityStatus).slice(0,600)}catch(e){return '?'+e}})()"));
            Ok(suena, $"suena en YouTube Music: id={Musica.YtAhora.Id} «{Musica.YtAhora.Titulo}» de «{Musica.YtAhora.Artista}»");
            await Task.Delay(1500);
            Ok(!Musica.SonandoLocal && Musica.Sonando, "lo tuyo se ha pausado (y Musica.Sonando sigue en true para que las skins callen)");
            L("anuncios quitados: " + Musica.YtV.Quitados + ", peticiones cortadas: " + Musica.YtV.Bloqueados);
            Foto("4_suena");

            // volver a MI MÚSICA con YouTube Music sonando: se sigue sabiendo por dónde va (letra flotante, Discord)
            Musica.Modo(false); await Task.Delay(1500);
            double va0 = Musica.YtVaPor; await Task.Delay(3500);
            Ok(Musica.YtAhora.Suena && Musica.YtVaPor > va0 + 1.5, $"en MI MÚSICA se sigue lo que suena en YouTube Music ({va0:0.0} -> {Musica.YtVaPor:0.0} s)");
            // por voz: «pausa» la pausa a ella y no pone lo tuyo encima; «pon música» la sigue
            Action<string> voz = t => Voz.Ordenes().First(o => o.Frases.Contains(t)).Hacer("");
            voz("pausa la música"); await Task.Delay(2500);
            Ok(!Musica.YtAhora.Suena && !Musica.SonandoLocal, "«pausa la música» pausa YouTube Music y no pone lo tuyo");
            voz("pon música"); await Task.Delay(3500);
            Ok(Musica.YtAhora.Suena && !Musica.SonandoLocal, "«pon música» sigue YouTube Music");
            Musica.Modo(true); await Task.Delay(500);

            // y al revés: ▶ de lo tuyo pausa YouTube Music
            Musica.PlayPausa();
            await Task.Delay(2500);
            Ok(Musica.SonandoLocal && !Musica.YtAhora.Suena, "▶ de MI MÚSICA pausa YouTube Music");
            Musica.PlayPausa();

            // bajar la que suena (de verdad)
            L("motor: " + Motor.Yt + " | " + Motor.Ff);
            var bajadas = Path.Combine(Sal, "bajadas"); Directory.CreateDirectory(bajadas);
            var t = Musica.DescargarYt(Zoo, bajadas, "Me at the zoo");
            await Task.Delay(2500);
            Ok(Musica.Bajando.Count == 1, "se ve que está bajando");
            Foto("5_bajando");
            var fin = await t;
            Ok(fin != null && File.Exists(fin) && fin.EndsWith(".mp3") && new FileInfo(fin).Length > 50000, "MP3 bajado: " + fin + (fin != null && File.Exists(fin) ? $" ({new FileInfo(fin).Length / 1024} KB)" : "") + " | " + Musica.YtEstado);
            if (fin != null)
            {
                var (tit, art) = Musica.Datos(fin);
                Ok(tit != "" && art != "", $"la biblioteca lo lee: título «{tit}», artista «{art}»");
                Ok(Musica.LeerPortada(fin) != null, "lleva portada");
            }
            Ok(Musica.YtBajadas.Contains(Zoo), "el botón pasa a «YA ESTÁ EN TU MÚSICA»");
            Foto("6_bajada");
            Ok(await Musica.DescargarYt("", bajadas) == null && Musica.YtEstado.Contains("Pon una canción"), "sin canción no baja nada y lo dice");

            Musica.Modo(false);
            await Task.Delay(800);
            Ok(!Musica.ModoYt, "vuelta a MI MÚSICA");
            Foto("7_vuelta");
        }
    }
}
