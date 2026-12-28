// =====================================================================
//  ¡CLIPÉALO! (botón «Clips», c00lgui:clips): pulsas una tecla y se guardan los últimos segundos de lo que has jugado; luego se abre
//  en el editor. Apagado de serie: se enciende en su ventana (ClipsVentana.cs).
//  - Qué se graba (Mirar, cada segundo): con «solo jugando», la VENTANA del juego que tienes delante (a pantalla completa, o de una
//    carpeta de juegos / Roblox / Minecraft aunque sea en ventana): así al salir a Discord no se graba Discord. Con «siempre», la pantalla.
//  - El vídeo (ClipsVideo.cs) y el sonido (ClipsSonido.cs) viven en memoria. Guardar() los une en Vídeos\Clips c00lgui.
//  - Nunca se quita el foco a un juego: el editor se abre cuando el juego se cierra (porAbrir).
//  Pruebas: EXE_CLIP_DIR (carpeta de clips; no toca el portapapeles ni la tecla), PruebaObjetivo.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Clips
    {
        static readonly string DirPrueba = Environment.GetEnvironmentVariable("EXE_CLIP_DIR") ?? "";
        public static bool Prueba => DirPrueba != "";
        public static Objetivo PruebaObjetivo; public static bool PruebaJugando; public static string UltimoCopiado, UltimoAbierto, UltimoAviso = "";
        public static string Carpeta => Prueba ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Clips c00lgui");
        static string Tmp => Path.Combine(Path.GetTempPath(), "c00lgui_clips");

        static GrabaVideo video; static GrabaSonido sonido, micro;
        static System.Windows.Forms.Timer reloj; static bool mirando, preparando; static int fallos, noAntesDe;
        static readonly List<string> porAbrir = new List<string>();
        public static string Problema = "";            // por qué no se puede grabar ("" = todo bien)
        public static bool Guardando { get; private set; }
        public static bool Grabando => video != null && video.Vivo && video.Tengo > 0;
        public static string QueGraba => video?.Que.Nombre ?? "";
        public static string ConQue => video?.Con.Nombre ?? "";
        public static double Segundos => video?.Tengo ?? 0;
        public static long Memoria => video == null ? 0 : video.Bytes + (App.Aj.ClipSeg + Margen) * GrabaSonido.Hz * 4L * (1 + (micro != null ? 1 : 0) + (amigos != null ? 2 : 0));
        public static GrabaSonido SonidoVivo => sonido;
        const int Margen = 12;

        // ---------- encender y apagar ----------
        public static void AlArrancar() { try { LimpiarMomentos(); if (App.Aj.ClipActivo) Encender(); } catch (Exception ex) { App.Log("clips arrancar", ex); } }
        public static int Pid => video?.Pid ?? 0;
        public static void Activar(bool si)
        {
            App.Aj.ClipActivo = si; App.Aj.Guardar(); fallos = 0; noAntesDe = App.Ahora; Problema = "";
            if (si) Encender(); else { Apagar(); SinJuego(true); reloj?.Stop(); PonerTecla(false); AbrirPendientes(); }
        }
        static void Encender()
        {
            PonerTecla(true);
            if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 1000 }; reloj.Tick += (s, e) => Seguro(Mirar); }
            reloj.Start(); Mirar();
        }
        static void Apagar()
        {
            var v = video; var a = sonido; var m = micro; video = null; sonido = micro = null;
            a?.Parar(); m?.Parar(); if (v != null) Task.Run(() => { try { v.Parar(); } catch (Exception ex) { App.Log("clips parar", ex); } });
        }
        /// ha cambiado la calidad, los segundos...: se empieza de nuevo con lo elegido
        public static void Rehacer() { App.Aj.Guardar(); if (video != null && !Guardando) { Apagar(); fallos = 0; Seguro(Mirar); } }
        public static void CerrarTodo()
        {
            BorrarSesion(sesion); sesion = null; reloj?.Stop(); PonerTecla(false); var v = video; video = null; sonido?.Parar(); micro?.Parar(); PararPistas(); sonido = micro = null; v?.Parar();
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("clips", ex); } }

        // ---------- cada segundo: ¿qué hay que grabar? ----------
        static Size medidaVista; static int medidaVeces;
        static void Mirar()
        {
            if (mirando || !App.Aj.ClipActivo) return; mirando = true;
            try
            {
                Objetivo o = null; var act = video?.Que;
                if (PruebaObjetivo != null) o = PruebaObjetivo;
                else if (App.Aj.ClipSiempre) { var s = Screen.PrimaryScreen; o = new Objetivo { Monitor = GrabaVideo.MonitorDe(s), Tam = s.Bounds.Size, Nombre = "Pantalla" }; }
                else
                {
                    o = JuegoDelante();
                    if (act != null && act.Hwnd != IntPtr.Zero && IsWindow(act.Hwnd) && IsWindowVisible(act.Hwnd) && (o == null || o.Es(act)))
                    {
                        // sigue ahí (aunque ahora mires otra ventana). Si ha cambiado de forma (de la pantalla de carga al juego), se rehace
                        var t = Cliente(act.Hwnd); o = act;
                        if (!IsIconic(act.Hwnd) && t.Height > 100 && Math.Abs((double)t.Width / t.Height - (double)act.Tam.Width / act.Tam.Height) > 0.03)
                        {
                            medidaVeces = t == medidaVista ? medidaVeces + 1 : 0; medidaVista = t;
                            if (medidaVeces >= 2) { medidaVeces = 0; o = new Objetivo { Hwnd = act.Hwnd, Tam = t, Nombre = act.Nombre, Pid = act.Pid }; Apagar(); act = null; }
                        }
                        else medidaVeces = 0;
                    }
                }
                if (o == null) { if (video != null && !Guardando) Apagar(); if (!Jugando) { AbrirPendientes(); SinJuego(); } return; }
                if (video != null && !video.Vivo)
                {
                    // ffmpeg se ha parado: se vuelve a intentar, cada vez más tarde
                    var e = video.Error; bool enseguida = App.Ahora - video.Empezo < 15000; Apagar();
                    if (e != "") App.Log("clips ffmpeg", new Exception(e));
                    fallos = enseguida ? fallos + 1 : 1; noAntesDe = App.Ahora + Math.Min(60, fallos * 3) * 1000;
                    if (fallos >= 3) { GrabaVideo.Olvidar(); Problema = "No consigo grabar " + o.Nombre + ". Prueba con SIEMPRE o con el juego en «ventana sin bordes»."; }
                    return;
                }
                if (video != null && o.Es(video.Que)) { if (fallos > 0 && App.Ahora - video.Empezo > 15000) fallos = 0; if (video.Tengo > 1 && fallos == 0) Problema = ""; Oir(); MirarAmigos(); return; }
                if (preparando || Guardando || App.Ahora - noAntesDe < 0) return;
                Empezar(o);
            }
            finally { mirando = false; Ventana?.Invalidate(); }
        }
        static async void Empezar(Objetivo o)
        {
            preparando = true;
            try
            {
                var ff = Motor.Ff; if (ff == "") { Problema = "Falta el motor de vídeos. Pulsa INSTALAR MOTOR."; return; }
                if (Problema.StartsWith("Falta")) Problema = "";
                var f = await Task.Run(() => GrabaVideo.Buscar(ff));
                if (f == null) { Problema = "Este PC no me deja grabar la pantalla (o el motor de vídeos es viejo: repáralo en Ajustes > Descargas)."; noAntesDe = App.Ahora + 60000; return; }
                if (!App.Aj.ClipActivo) return;
                Apagar(); var aj = App.Aj; int alto = aj.ClipCalidad == "720" ? 720 : aj.ClipCalidad == "1080" ? 1080 : 0;
                video = new GrabaVideo(ff, f, o, alto, aj.ClipFps == 30 ? 30 : 60, aj.ClipSeg);
                sonido = new GrabaSonido(true, video.Q0, aj.ClipSeg + Margen); if (aj.ClipMicro) micro = new GrabaSonido(false, video.Q0, aj.ClipSeg + Margen); mirarAmigos = App.Ahora; MirarAmigos();
            }
            catch (Exception ex) { App.Log("clips empezar", ex); Problema = "No he podido empezar a grabar: " + ex.Message; noAntesDe = App.Ahora + 30000; }
            finally { preparando = false; }
        }

        // ---------- ¿hay un juego delante? ----------
        static readonly HashSet<string> NoJuegos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "explorer", "LockApp", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "Code", "Discord", "WindowsTerminal", "steamwebhelper", "steam", "EpicGamesLauncher", "EpicWebHelper", "GalaxyClient",
          "RiotClientUx", "RiotClientServices", "wallpaper32", "wallpaper64", "obs64", "Spotify", "WINWORD", "EXCEL", "Taskmgr", "RobloxStudioBeta", "UnityCrashHandler64", "CrashReportClient", "mstsc", "devenv", "blender", "Unity" };
        static readonly Regex CarpetaJuegos = new Regex(@"\\(steamapps\\common|XboxGames|Riot Games|Epic Games(?!\\Launcher)|GOG Games|GOG Galaxy\\Games|Ubisoft Game Launcher\\games|EA Games|Battle\.net\\Games)\\", RegexOptions.IgnoreCase);
        static IntPtr fgAntes; static Objetivo fgEra; static int fgCuando;
        public static bool Jugando => Prueba ? PruebaJugando : !App.Aj.ClipSiempre && video?.Que.Hwnd is IntPtr h && h != IntPtr.Zero && IsWindow(h) || JuegoDelante() != null;
        /// el juego que tienes delante (para ¿Cuánto juego? y Volumen por app). null si no hay
        public static string NombreJuego => JuegoDelante()?.Nombre; public static int PidJuego => JuegoDelante()?.Pid ?? (video?.Que?.Pid ?? 0); public static string RutaJuego { get { var o = JuegoDelante(); return o == null ? "" : RutaDe(o.Pid); } }
        static Objetivo JuegoDelante()
        {
            if (Prueba) return null;
            var h = GetForegroundWindow(); if (h == IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h)) return null;
            if (h == fgAntes && App.Ahora - fgCuando < 4000) return fgEra;
            fgAntes = h; fgCuando = App.Ahora; fgEra = EsJuego(h); if (fgEra != null) Pantallas.Vista(h); return fgEra;
        }
        static Objetivo EsJuego(IntPtr h)
        {
            var sb = new StringBuilder(260); GetClassName(h, sb, 260); var c = sb.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow") return null;
            GetWindowThreadProcessId(h, out int pid); if (pid == Process.GetCurrentProcess().Id) return null;
            var ruta = RutaDe(pid); var nom = Path.GetFileNameWithoutExtension(ruta);
            if (nom == "" || NoJuegos.Contains(nom) || Sentado.DeVideo.Contains(nom)) return null;
            if (!GetWindowRect(h, out var r)) return null;
            var p = Screen.FromHandle(h).Bounds; bool completa = r.Left <= p.Left && r.Top <= p.Top && r.Right >= p.Right && r.Bottom >= p.Bottom;
            GetWindowText(h, sb, 260); var titulo = sb.ToString().Trim(); var t = Cliente(h);
            bool conocido = CarpetaJuegos.IsMatch(ruta) || nom.StartsWith("RobloxPlayer", StringComparison.OrdinalIgnoreCase) || (nom.StartsWith("java", StringComparison.OrdinalIgnoreCase) || nom.StartsWith("Minecraft", StringComparison.OrdinalIgnoreCase)) && titulo.StartsWith("Minecraft") && !titulo.Contains("Launcher");
            if (t.Width < 640 || t.Height < 400 || !completa && !conocido) return null;
            return new Objetivo { Hwnd = h, Tam = t, Pid = pid, Nombre = Limpio(SinMarcador(titulo) is var tl && tl.Length > 1 ? tl : nom) };
        }
        /// hay juegos y emuladores que ponen los FPS en el título de la ventana («Juego | 48 fps 20.8 ms/frame»): cambia sin parar y cada cambio parecía otro juego
        public static string SinMarcador(string t)
        {
            var m = System.Text.RegularExpressions.Regex.Match(t ?? "", @"(\bfps\s*[:=]\s*\d|\d+([.,]\d+)?\s*(fps|ms)\b)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return m.Success ? t.Substring(0, m.Index).TrimEnd(' ', '|', '-', '–', '—', ':', '(', '[', '@', '·', ',', '/') : (t ?? "");
        }
        public static string Limpio(string s)
        {
            s = Regex.Replace(s, @"[\\/:*?""<>|\x00-\x1f™®©]", " "); s = Regex.Replace(s, @"\s+", " ").Trim(' ', '.'); if (s.Length > 40) s = s.Substring(0, 40).Trim(' ', '.'); return s == "" ? "Juego" : s;
        }
        static string RutaDe(int pid)
        {
            var h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return "";
            try { var sb = new StringBuilder(600); int n = 600; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : ""; } finally { CloseHandle(h); }
        }
        static Size Cliente(IntPtr h) => GetClientRect(h, out var r) ? new Size(r.Right, r.Bottom) : Size.Empty;

        // ---------- ¡clipéalo! ----------
        /// guarda los últimos segundos. Devuelve el archivo (o null si no se ha podido; el porqué sale en el aviso)
        public static async Task<string> Guardar()
        {
            if (Guardando) return null;
            var v = video; var so = sonido; var mi = micro; var am = amigos; var re = resto; var otras = new List<(string n, string wav)>();
            if (!App.Aj.ClipActivo) { Decir("Los clips están apagados", "Actívalos en el botón «Clips» del panel.", null, true); return null; }
            if (v == null || !v.Vivo || v.Tengo < 1) { Decir("No hay nada que guardar todavía", Problema != "" ? Problema : v != null ? "Acabo de empezar a grabar: espera un par de segundos." : "Solo grabo cuando estás en un juego. En «Clips» puedes poner SIEMPRE.", null, true); return null; }
            Guardando = true; Ventana?.Invalidate();
            string ts = null, wav = null, parte = null;
            try
            {
                double hasta = v.Ahora; int cuanto = App.Aj.ClipSeg; int tope = App.Ahora + 3000;
                while (v.Ultimo < hasta && v.Vivo && App.Ahora - tope < 0) await Task.Delay(30);
                await Task.Delay(120);   // el sonido llega un poquito después
                Directory.CreateDirectory(Tmp); Directory.CreateDirectory(Carpeta);
                long hace = v.Bytes; var disco = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Carpeta)));
                if (disco.AvailableFreeSpace < hace * 2 + 100000000) throw new Exception("el disco está casi lleno.");
                var nombre = v.Que.Nombre + " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"); var sal = Path.Combine(Carpeta, nombre + ".mp4");
                var id = Guid.NewGuid().ToString("N"); ts = Path.Combine(Tmp, id + ".ts"); wav = Path.Combine(Tmp, id + ".wav"); parte = Path.Combine(Tmp, id + ".mp4");
                await Task.Run(() =>
                {
                    var tr = v.Escribir(ts, hasta, cuanto) ?? throw new Exception("no había nada grabado.");
                    var a = new int[(int)((tr.b - tr.a) * GrabaSonido.Hz) * 2]; so?.Sumar(a, tr.a); mi?.Sumar(a, tr.a); Wav(wav, a);
                    foreach (var (n, s) in Pistas(so, mi, am, re, tr.a, a.Length)) { var w = Path.Combine(Tmp, id + "_" + otras.Count + ".wav"); otras.Add((n, w)); Wav(w, s); }
                    var (cod, err) = otras.Count > 0 ? UnirPistas(ts, wav, otras, parte) : Unir(ts, wav, parte); if (cod != 0 && otras.Count > 0) { App.Log("clips pistas", new Exception(err)); otras.ForEach(x => File.Delete(x.wav)); otras.Clear(); (cod, err) = Unir(ts, wav, parte); }
                    if (cod != 0 || !File.Exists(parte)) throw new Exception("el motor de vídeos ha fallado. " + err);
                    if (File.Exists(sal)) sal = Path.Combine(Carpeta, nombre + " (2).mp4");
                    File.Move(parte, sal);
                    Mini(sal); if (otras.Count > 0) File.WriteAllLines(FichaPistas(sal), otras.Select(x => x.n));
                });
                var du = Medio.Info(sal).Dur; MomentoSuyo(sal, du); Luces.Reaccion(Color.FromArgb(0, 255, 0)); Hecho(sal, du); return sal;
            }
            catch (Exception ex) { App.Log("clips guardar", ex); Decir("No se ha guardado el clip", ex.Message, null, true); return null; }
            finally { foreach (var f in new[] { ts, wav, parte }.Concat(otras.Select(x => x.wav))) try { if (f != null) File.Delete(f); } catch { } Guardando = false; Lista(); }
        }
        static void Hecho(string sal, double dur)
        {
            Sonidos.Sistema(System.Media.SystemSounds.Asterisk);
            var t = $"{Math.Round(dur)} segundos de {Regex.Replace(Path.GetFileNameWithoutExtension(sal), @" \d{4}-\d\d-\d\d.*$", "")}.";
            if (!App.Aj.ClipAbrir) { Decir("¡Clip guardado!", t, sal, false); return; }
            if (Jugando) { porAbrir.Add(sal); Decir("¡Clip guardado!", t + " Se abrirá en el editor cuando cierres el juego.", sal, false); return; }
            Decir("¡Clip guardado!", t + " Abriendo el editor…", sal, false); Editar(sal);
        }
        static void Decir(string titulo, string texto, string clip, bool mal)
        {
            UltimoAviso = titulo + " " + texto; estado = titulo + " " + texto; estadoMal = mal; estadoHasta = App.Ahora + 9000; Ventana?.Invalidate();
            Tarjeta.Poner(new Tarjeta.Datos { Titulo = titulo, Texto = texto, Foto = clip == null ? null : MiniDe(clip), Mal = mal, Ms = mal ? 6000 : 4500 });
        }
        static void AbrirPendientes()
        {
            if (porAbrir.Count == 0 || Guardando) return; var l = porAbrir.Where(File.Exists).ToList(); porAbrir.Clear();
            foreach (var r in l) Editar(r);
        }
        public static int PorAbrir => porAbrir.Count;
        public static void Editar(string r) { UltimoAbierto = r; if (Prueba && !EditorNuevo.EnPrueba) return; EditorNuevo.Mostrar(r); }

        internal static void Wav(string ruta, int[] a)
        {
            using (var f = new BinaryWriter(File.Create(ruta)))
            {
                int n = a.Length * 2; f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n); f.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(GrabaSonido.Hz); f.Write(GrabaSonido.Hz * 4); f.Write((short)4); f.Write((short)16); f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n);
                var b = new byte[n]; for (int i = 0; i < a.Length; i++) { var s = (short)Math.Max(-32768, Math.Min(32767, a[i])); b[i * 2] = (byte)s; b[i * 2 + 1] = (byte)(s >> 8); }
                f.Write(b);
            }
        }
        static (int cod, string err) Unir(string ts, string wav, string sal) => Correr(new[] { "-y", "-hide_banner", "-loglevel", "error", "-nostdin", "-i", ts, "-i", wav, "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", sal }, 60000);
        static (int cod, string err) Correr(IEnumerable<string> a, int ms, bool suave = false)
        {
            using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, Util.Args(a)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true }))
            {
                if (suave) try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                var e = p.StandardError.ReadToEndAsync(); if (!p.WaitForExit(ms)) { try { p.Kill(); } catch { } return (-1, "ha tardado demasiado."); }
                p.WaitForExit(); var t = e.Result.Trim(); return (p.ExitCode, t.Length > 200 ? t.Substring(t.Length - 200) : t);
            }
        }

        // ---------- la lista: miniatura y duración ----------
        static string DirMini => Prueba ? Path.Combine(DirPrueba, "mini") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Lab.Datos, "clips");
        public static string MiniDe(string clip) => Path.Combine(DirMini, Path.GetFileNameWithoutExtension(clip) + ".jpg");
        static void Mini(string clip)
        {
            try
            {
                Directory.CreateDirectory(DirMini); var j = MiniDe(clip); var d = Medio.Info(clip).Dur;
                File.WriteAllText(Path.ChangeExtension(j, ".txt"), d.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Correr(new[] { "-y", "-loglevel", "error", "-nostdin", "-ss", (d / 2).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), "-i", clip, "-frames:v", "1", "-vf", "scale=256:144:force_original_aspect_ratio=increase,crop=256:144", j }, 15000);
            }
            catch (Exception ex) { App.Log("clips mini", ex); }
        }

        // ---------- para Discord: que quepa en 20 MB y al portapapeles (Ctrl+V) ----------
        public const int TopeDiscord = 20;
        public static bool Copiando { get; private set; }
        public static async void ParaDiscord(string clip)
        {
            if (Copiando) return; Copiando = true; Ventana?.Invalidate();
            try
            {
                var sal = clip; double tope = TopeDiscord * 1e6;
                if (new FileInfo(clip).Length > tope)
                {
                    sal = DeDiscord(clip);
                    if (!File.Exists(sal)) { Estado("Preparando el clip para Discord (que pese menos de 20 MB)…", false, 120000); await Task.Run(() => Encoger(clip, sal, tope)); }
                }
                UltimoCopiado = sal; if (!Prueba) Clipboard.SetFileDropList(new System.Collections.Specialized.StringCollection { sal });
                Estado($"✔ Copiado ({Util.Tam(new FileInfo(sal).Length)}). Ve a Discord y pulsa Ctrl+V.", false, 15000);
            }
            catch (Exception ex) { App.Log("clips discord", ex); Estado("No se ha podido preparar: " + ex.Message, true); }
            finally { Copiando = false; Ventana?.Invalidate(); }
        }
        static string DeDiscord(string clip) => Path.Combine(Carpeta, "Para Discord", Path.GetFileName(clip));
        static void Encoger(string clip, string sal, double tope)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(sal)); var d = Medio.Info(clip); if (d.Dur <= 0) throw new Exception("el clip no se puede leer.");
            var parte = Path.Combine(Path.GetDirectoryName(sal), "~" + Path.GetFileName(sal)); double kb = tope * 8 / 1000 / d.Dur * 0.94 - 128;
            try
            {
                for (int vez = 0; vez < 3; vez++, kb *= 0.85)
                {
                    int alto = kb >= 3500 ? 1080 : kb >= 1500 ? 720 : 480; int k = (int)Math.Max(150, kb);   // con pocos bits se ve mejor más pequeño
                    var (cod, err) = Correr(new[] { "-y", "-loglevel", "error", "-nostdin", "-i", clip, "-vf", $"scale=-2:'min(ih,{alto})'" + (d.Fps > 31 && kb < 3500 ? ",fps=30" : ""), "-c:v", "libx264", "-preset", "faster", "-pix_fmt", "yuv420p", "-b:v", k + "k", "-maxrate", (int)(k * 1.3) + "k", "-bufsize", k * 2 + "k", "-c:a", "aac", "-b:a", "128k", "-movflags", "+faststart", parte }, 600000);
                    if (cod != 0) throw new Exception("el motor de vídeos ha fallado. " + err);
                    if (new FileInfo(parte).Length <= tope) { File.Move(parte, sal); return; }
                }
                throw new Exception("no consigo que quepa: recórtalo antes en el editor.");
            }
            finally { try { if (File.Exists(parte)) File.Delete(parte); } catch { } }
        }
        /// a la papelera (se puede recuperar), con su copia para Discord y su miniatura
        public static void Borrar(string clip)
        {
            foreach (var f in new[] { clip, DeDiscord(clip) }) if (File.Exists(f)) Papelera(f);
            foreach (var f in new[] { MiniDe(clip), Path.ChangeExtension(MiniDe(clip), ".txt"), FichaPistas(clip) }) try { File.Delete(f); } catch { }
            Estado(File.Exists(clip) ? "No he podido borrarlo: ¿está abierto en el editor?" : "Borrado (está en la papelera).", File.Exists(clip)); Lista();
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Oper { public IntPtr H; public uint Func; public string De, A; public ushort Marcas; public bool Abortado; public IntPtr M; public string T; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref Oper o);
        static void Papelera(string f) { var o = new Oper { Func = 3, De = f + "\0\0", Marcas = 0x40 | 0x10 | 0x4 | 0x400 }; SHFileOperation(ref o); }

        // ---------- la tecla ----------
        static TeclaClip tecla;
        public static bool TeclaPuesta => tecla != null && tecla.Puesta;
        public static void PonerTecla(bool si)
        {
            tecla?.Quitar(); tecla = null; if (!si || Prueba || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_PRUEBA"))) return;
            var (m, k) = LeerTecla(App.Aj.ClipTecla); if (k != Keys.None) tecla = new TeclaClip(m, k);
        }
        /// "Ctrl+Alt+G" -> modificadores de Windows y tecla
        public static (uint mod, Keys k) LeerTecla(string t)
        {
            uint m = 0; var k = Keys.None;
            foreach (var p in (t ?? "").Split('+').Select(x => x.Trim()))
                if (p == "Ctrl") m |= 2; else if (p == "Alt") m |= 1; else if (p == "Mayús") m |= 4;
                else if (Regex.IsMatch(p, @"^\d$")) k = Keys.D0 + (p[0] - '0'); else Enum.TryParse(p, out k);
            return (m, k);
        }
        /// lo que se acaba de pulsar, escrito; null si no vale (una letra sola se pulsaría sin querer al jugar)
        public static string EscribirTecla(Keys todo)
        {
            var k = todo & Keys.KeyCode; var l = new List<string>();
            if (k == Keys.None || k == Keys.ControlKey || k == Keys.Menu || k == Keys.ShiftKey || k == Keys.LWin || k == Keys.RWin) return null;
            if ((todo & Keys.Control) != 0) l.Add("Ctrl"); if ((todo & Keys.Alt) != 0) l.Add("Alt"); if ((todo & Keys.Shift) != 0) l.Add("Mayús");
            bool sola = k >= Keys.F1 && k <= Keys.F24 || k == Keys.Pause || k == Keys.Scroll || k == Keys.Insert;
            if (!sola && !l.Contains("Ctrl") && !l.Contains("Alt")) return null;
            l.Add(k >= Keys.D0 && k <= Keys.D9 ? ((char)('0' + (k - Keys.D0))).ToString() : k.ToString()); return string.Join("+", l);
        }
        class TeclaClip : NativeWindow
        {
            const int ID = 0xC002; public bool Puesta;
            public TeclaClip(uint mod, Keys k) { CreateHandle(new CreateParams()); Puesta = RegisterHotKey(Handle, ID, mod | 0x4000, (uint)k); }
            public void Quitar() { try { if (Puesta) UnregisterHotKey(Handle, ID); DestroyHandle(); } catch { } Puesta = false; }
            protected override void WndProc(ref Message m) { if (m.Msg == 0x0312 && (int)m.WParam == ID) { _ = Guardar(); return; } base.WndProc(ref m); }
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int a, bool b, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    }
}
