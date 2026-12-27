// LO QUE SUENA EN OTROS PROGRAMAS (27/12/2026): Spotify, YouTube Music en el navegador… Windows lo sabe (es lo que sale al subir el volumen) y aquí solo se lee: nombre, artista y portada. Nada sale del PC.
// De los navegadores solo cuenta si trae disco (álbum): así un vídeo cualquiera no se toma por una canción. Con LectorOcr, lo único que usa WinRT: sin «await» de sus tareas, se espera mirando su estado en otro hilo.
using System;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.Control;

namespace Exe
{
    public static class MediosWin
    {
        public class Cosa { public string Titulo = "", Artista = "", Disco = "", Programa = ""; public bool Suena; public Bitmap Foto; public string Clave => Titulo + "|" + Artista; }
        static T Fin<T>(Windows.Foundation.IAsyncOperation<T> o, int ms = 3000) { var t = System.Diagnostics.Stopwatch.StartNew(); while (o.Status == Windows.Foundation.AsyncStatus.Started) { if (t.ElapsedMilliseconds > ms) { o.Cancel(); throw new TimeoutException(); } Thread.Sleep(5); } return o.GetResults(); }
        static object jefe; static bool roto; static Cosa ultima;
        /// lo que suena ahora, o null. No se llama desde el hilo de la ventana
        public static Cosa Mirar()
        {
            if (roto) return null; try { return Leer(); } catch (TypeLoadException) { roto = true; } catch (System.IO.FileNotFoundException) { roto = true; } catch (Exception) { jefe = null; } return null;
        }
        static Cosa Leer()
        {
            var m = (GlobalSystemMediaTransportControlsSessionManager)(jefe ??= Fin(GlobalSystemMediaTransportControlsSessionManager.RequestAsync())); foreach (var s in m.GetSessions())
            {
                if (s.GetPlaybackInfo()?.PlaybackStatus != GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) continue; var p = Fin(s.TryGetMediaPropertiesAsync()); if (p == null) continue; var c = new Cosa { Titulo = (p.Title ?? "").Trim(), Artista = Regex.Replace((p.Artist ?? "").Trim(), @" - Topic$", ""), Disco = p.AlbumTitle ?? "", Programa = s.SourceAppUserModelId ?? "", Suena = true }; if (!Vale(c)) continue;
                if (ultima != null && ultima.Clave == c.Clave && ultima.Foto != null) return ultima; try { if (p.Thumbnail != null) using (var f = Fin(p.Thumbnail.OpenReadAsync())) if (f.Size > 0 && f.Size < 8000000) using (var l = new Windows.Storage.Streams.DataReader(f)) { var o = l.LoadAsync((uint)f.Size); var t = System.Diagnostics.Stopwatch.StartNew(); while (o.Status == Windows.Foundation.AsyncStatus.Started && t.ElapsedMilliseconds < 3000) Thread.Sleep(5); var b = new byte[f.Size]; l.ReadBytes(b); c.Foto = Web.Leer(b) as Bitmap; } } catch { } return ultima = c;
            }
            return null;
        }
        public static bool Vale(Cosa c) { if (c.Titulo == "" || Regex.IsMatch(c.Programa, "c00lgui|EXE", RegexOptions.None)) return false; bool nav = Regex.IsMatch(c.Programa, "chrome|msedge|edge|brave|opera|vivaldi|firefox|308046B0AF4A39CB", RegexOptions.IgnoreCase); return !nav || c.Disco != ""; }
    }
}
