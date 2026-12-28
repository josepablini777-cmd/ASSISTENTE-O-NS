// CANTAR SIN LA VOZ (28/12/2026; botón SIN VOZ del karaoke, tecla V): la IA de separar voces (el kit «voz» del Taller y del editor, con la gráfica) quita al cantante y suena solo la música.
//   - Solo con canciones del PC. Lo que sale se guarda en la carpeta «karaoke» de los datos del programa (las 40 últimas): la segunda vez es al momento.
//   - Mientras se prepara, la canción sigue sonando normal; al acabar se cambia por donde va, sin parar. Cerrar el karaoke devuelve la voz.
//   - Musica.Sonido(ruta) = qué archivo suena de verdad. Lo demás (título, letra, volumen, golpes) sigue mirando la canción de siempre.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WMedia = System.Windows.Media;

namespace Exe
{
    public static partial class Musica
    {
        const int GUARDA = 40; static bool sinVoz; static CancellationTokenSource quitando; static string quitaDe = ""; static bool bajarVoz; static int cambioN;
        /// lo que se le dice a la persona ("" = nada) y cuánto lleva (0 a 1; -1 = no se sabe)
        public static string VozDice { get; private set; } = ""; public static double VozVa { get; private set; } = -1; public static bool SinVoz => sinVoz; public static bool QuitandoVoz => quitando != null;
        public static bool SuenaSinVoz => sinVoz && Actual != null && sonidoDe != "" && sonidoDe != Actual.Ruta; static string sonidoDe = "";
        static string DirKar => Lab.Ruta("karaoke"); public static Func<string, string, Action<double>, CancellationToken, Task> PruebaQuitar;
        /// el archivo sin voz de esa canción (exista o no). Si la canción cambia, es otro
        internal static string KarDe(string ruta) => Path.Combine(DirKar, KarClave(ruta) + ".mp3"); internal static string NotasDe(string ruta) => Path.Combine(DirKar, KarClave(ruta) + ".notas"); static string claveDe = "", clave_ = "";
        internal static string KarClave(string ruta)
        {
            if (ruta == claveDe) return clave_;
            var f = new FileInfo(ruta); using (var s = System.Security.Cryptography.SHA256.Create()) { clave_ = BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(ruta.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks))).Replace("-", "").Substring(0, 24).ToLowerInvariant(); claveDe = ruta; return clave_; }
        }
        static string Sonido(string ruta) { if (sinVoz) try { var k = KarDe(ruta); if (File.Exists(k)) { try { File.SetLastWriteTime(k, DateTime.Now); } catch { }   /* si ya está sonando no deja, y da igual */ return k; } } catch (Exception ex) { App.Log("sin voz", ex); } return ruta; }

        public static void PonerSinVoz(bool si)
        {
            if (!si) { sinVoz = false; bajarVoz = false; quitando?.Cancel(); VozDice = ""; Cambiar_(); return; }
            var c = Actual; if (c == null || !File.Exists(c.Ruta) || !SonandoLocal && YtAhora.Suena) { VozDice = YtAhora.Suena || c != null ? "Solo con canciones de tu PC. Esta la puedes bajar en Música y ponerla desde MI MÚSICA." : "Pon antes una canción de tu PC."; return; }
            if (PruebaQuitar == null && !Taller.KitListo("voz") && !File.Exists(KarDe(c.Ruta)) && !bajarVoz) { bajarVoz = true; VozDice = $"Hace falta una IA gratis ({Taller.KitMb("voz")} MB, solo la primera vez). Pulsa otra vez y la bajo."; return; }
            sinVoz = true; VozDice = ""; Mirar_();
        }
        /// se llama a cada cuadro del karaoke: si ha cambiado de canción, prepara la nueva
        public static void MirarVoz() { if (sinVoz && Actual != null && quitaDe != Actual.Ruta) Mirar_(); }
        static void Mirar_()
        {
            var c = Actual; if (c == null) return; quitaDe = c.Ruta; quitando?.Cancel(); if (!File.Exists(c.Ruta)) return; if (File.Exists(KarDe(c.Ruta))) { VozDice = ""; Cambiar_(); return; } _ = Quitar(c.Ruta);
        }
        static async Task Quitar(string ruta)
        {
            var mi = quitando = new CancellationTokenSource(); var ct = mi.Token; string tmp = Path.Combine(DirKar, "tmp" + Guid.NewGuid().ToString("N").Substring(0, 8)), sale = KarDe(ruta); void Di(string t, double v) { if (quitando == mi) { VozDice = t; VozVa = v; } }
            try
            {
                Directory.CreateDirectory(tmp); if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(tmp))).AvailableFreeSpace < 600L << 20) throw new IOException("not enough space"); var bien = Path.Combine(tmp, "sin.mp3");
                if (PruebaQuitar != null) await PruebaQuitar(ruta, bien, v => Di("Quitando la voz…", v), ct);
                else
                {
                    if (!Taller.KitListo("voz"))
                    {
                        Di("Preparando la IA (solo la primera vez)…", 0); if (Taller.InstalandoKit == null) Taller.InstalarKit("voz", false); await Task.Delay(500, ct); while (Taller.InstalandoKit != null) { Di("Preparando la IA (solo la primera vez)…", Taller.AvanceKit); await Task.Delay(300, ct); }
                        if (!Taller.KitListo("voz")) { sinVoz = false; Di("No he podido preparar la IA: " + (Taller.UltimoErrorKit == "" ? "prueba otra vez." : Taller.UltimoErrorKit), -1); return; }
                    }
                    Di("Quitando la voz…", 0); var py = Path.Combine(tmp, "quitar.py"); File.WriteAllText(py, EdiIa.Guion, new UTF8Encoding(false)); string v_ = Path.Combine(tmp, "v.wav"), m_ = Path.Combine(tmp, "m.wav");
                    var (cod, dijo) = await Piezas.Correr(EdiIa.Python, new[] { "-I", "-B", py, "voz", Path.Combine(EdiIa.Dir, "modelos", EdiIa.Modelo), Motor.Ff, ruta, v_, m_ }, tmp, l => { if (l.StartsWith("C00LPCT|")) Di("Quitando la voz…", Util.Num(l.Substring(8)) * 0.95); }, ct); if (cod != 0) throw new Exception(cod + ": " + dijo);
                    await Task.Run(() => Afinador.Guardar(Path.Combine(tmp, "sin.notas"), Afinador.Curva(v_)), ct); File.Delete(v_); (cod, dijo) = await Piezas.Correr(Motor.Ff, new[] { "-v", "error", "-y", "-i", m_, "-c:a", "libmp3lame", "-b:a", "256k", bien }, tmp, null, ct); if (cod != 0) throw new Exception(cod + ": " + dijo);
                }
                ct.ThrowIfCancellationRequested(); if (File.Exists(sale)) File.Delete(sale); File.Move(bien, sale); var no = Path.Combine(tmp, "sin.notas"); if (File.Exists(no)) File.Copy(no, NotasDe(ruta), true); foreach (var v in new DirectoryInfo(DirKar).GetFiles("*.mp3").OrderByDescending(x => x.LastWriteTime).Skip(GUARDA)) try { v.Delete(); File.Delete(Path.ChangeExtension(v.FullName, ".notas")); } catch { }
                Di("", -1); if (sinVoz && Actual != null && Actual.Ruta == ruta) Cambiar_();
            }
            catch (OperationCanceledException) { Di("", -1); }
            catch (Exception ex) { App.Log("sin voz", ex); sinVoz = false; Di(ex is IOException ? "No cabe: hace falta un poco de sitio en el disco." : "No he podido quitarle la voz a esta.", -1); }
            finally { try { Directory.Delete(tmp, true); } catch { } if (quitando == mi) quitando = null; }
        }
        /// cambia lo que suena por su otra versión, por donde va. La nueva se abre callada y entra cuando ya está en su sitio: no hay hueco
        static void Cambiar_()
        {
            var c = Actual; var viejo = mp; int n = ++cambioN; if (c == null || viejo == null) return; var f = Sonido(c.Ruta); if (f == sonidoDe) return; if (mpSale != null) CortarFundido(); SoltarPre(); Plan = null;
            var j = new WMedia.MediaPlayer { Volume = 0, IsMuted = viejo.IsMuted }; bool ido = false; void Fuera() { if (!ido) { ido = true; try { j.Close(); } catch { } } }
            j.MediaFailed += (s, e) => { App.Log("sin voz", e.ErrorException); Fuera(); if (n == cambioN && sinVoz) { sinVoz = false; VozDice = "No he podido ponerla sin voz."; } };
            j.MediaOpened += async (s, e) =>
            {
                try
                {
                    bool Vale() => n == cambioN && !ido && mp == viejo && Actual == c; if (!Vale()) { Fuera(); return; } j.Position = viejo.Position; if (sonando) j.Play(); else j.Pause();
                    if (sonando) { await Task.Delay(260); if (!Vale()) { Fuera(); return; } double d = viejo.Position.TotalSeconds - j.Position.TotalSeconds; if (Math.Abs(d) > 0.04) { j.Position = viejo.Position + TimeSpan.FromSeconds(Math.Max(-0.3, Math.Min(0.6, d))); await Task.Delay(260); if (!Vale()) { Fuera(); return; } } }
                    double vol = Vol(c); mp = j; sonidoDe = f; if (sonando) { j.Play(); for (int i = 1; i <= 6; i++) { if (mp == j) j.Volume = vol * i / 6; viejo.Volume = vol * (6 - i) / 6; await Task.Delay(25); } } else { j.Pause(); j.Volume = vol; } viejo.Stop(); viejo.Close();
                }
                catch (Exception ex) { App.Log("sin voz", ex); }
            };
            j.Open(MusUri(f));
        }
    }
}
