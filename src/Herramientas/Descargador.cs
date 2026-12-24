// ================= DESCARGADOR DE VÍDEOS (c00lgui video downl0ader) =================
// Port de la sección "DESCARGADOR DE VÍDEOS" de c00lgui.ps1 (Dsc-* y Sp-*).
// Ventana propia, con la estética de c00lgui (negro, bordes del acento, Arial Black), para bajar vídeos (MP4) o el audio (MP3)
// de YouTube y de cientos de webs más con yt-dlp. Se abre con el botón "Descargar vídeos" (Abrir = 'c00lgui:descargador').
// EL MOTOR = yt-dlp (descarga) + ffmpeg (une vídeo y audio, saca MP3) + deno (YouTube lo necesita para algunos formatos).
//   Motor.* lo busca en herramientas\ del programa, en %USERPROFILE%\herramientas y en el PATH.
//   Si falta algo, el botón grande / COMPLETAR MOTOR lo descarga de GitHub (última versión), comprueba su huella SHA-256 con
//   la que publica cada proyecto y lo guarda en herramientas\.
// Todo va por el temporizador (100 ms) en el hilo de la ventana: la descarga HTTP, la huella y la lectura de yt-dlp
//   van en segundo plano (tareas) y en cada tick se mira qué ha terminado. La ventana nunca se congela.
// Ajustes DscCarpeta, DscModo ('video'/'audio'), DscCalidad ('max','1080','720','480') y DscKbps ('0' = la mejor, '320','192','128') en ajustes.txt.
// yt-dlp escribe líneas marcadas que se leen en Salida: C00L|bytes|total|estimado|velocidad|eta, C00LTIT|título, C00LFIN|ruta.
// Enlaces de playlist de YouTube (/playlist?list=) bajan la lista entera en una carpeta; los de Spotify van por Sp* (abajo).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Descargador
    {
        // ---------- piezas del motor ----------
        internal sealed class Pieza { public string Nombre, Clave, Url, Sumas, Linea; public int Mb; public bool Zip; }
        static readonly Pieza[] Piezas =
        {
            new Pieza { Nombre = "yt-dlp", Clave = "yt", Mb = 23, Zip = false,
                Url = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe",
                Sumas = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/SHA2-256SUMS", Linea = "yt-dlp.exe" },
            new Pieza { Nombre = "ffmpeg", Clave = "ff", Mb = 88, Zip = true,
                Url = "https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl-shared.zip",
                Sumas = "https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/checksums.sha256", Linea = "ffmpeg-master-latest-win64-gpl-shared.zip" },
            new Pieza { Nombre = "deno", Clave = "de", Mb = 42, Zip = true,
                Url = "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip",
                Sumas = "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip.sha256sum", Linea = "Hash" },
        };
        const int DscW = 560, DscH = 560;
        static string MotorDir => Motor.Dir;

        // ---------- estado ($script:dsc) ----------
        internal sealed class Cancion { public int N, Dur, Intento; public string Titulo = "", Artistas = "", Artista1 = "", Estado = "cola", Final = ""; public double Pct; }
        internal sealed class Estado
        {
            public string Trabajo, Fase = "", Titulo = "", Ultimo = "", Archivo = "", Error, Motor = "", CarpetaUsada = "";
            public double Pct, Got = -1, Tot = -1, Vel = -1, Eta = -1;
            public int GlitchHasta; public bool GlitchAntes, SinYt, Cancelado, Audio, ConFf, EsLista;
            public int Parte = 1, PlOk; public double UltBytes; public DateTime Desde;
            public Process Proc; public Task<string> TOut, TErr;
            // instalar
            public List<Pieza> Cola = new List<Pieza>(); public Pieza Pz; public int NPiezas, IPieza; public string Paso = "", Tmp = "", Huella = "";
            public int VelT; public double VelB; public Task<string> ZipT; public Task<string> Hash;
            // spotify
            public List<Cancion> Canciones; public int SpI; public string SpNombre = "", SpTipo = "", SpCarpeta = "", SpAlbum = "", SpPaso = "", SpTmp = "";
            public bool SpBloqueo; public WebClient SpWc; public Task<string> SpPedido; public int SpT0, SpHasta;
        }
        // descarga HTTP por trozos (para instalar el motor)
        sealed class Http
        {
            public Task<WebResponse> T; public WebResponse Resp; public Stream S; public FileStream F; public Task Copia; public string Destino = "";
            public long Got; public long Total = -1; public string Error; public int Ult;
        }

        internal static Estado dsc;
        static Http http;
        internal static Form vDsc;
        static Point? arrastre;
        static bool saliendo;
        static readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 100 };
        static bool timerListo;

        // controles
        internal static TextBox dscUrl;
        internal static RichTextBox dscLog;
        internal static ListBox spLista;
        static Font spFnt;
        static Label dscCarpeta;
        internal static Button dscBtnGo, dscBtnVideo, dscBtnAudio, dscBtnMotor, dscTabLog, dscTabLista;
        internal static List<Button> dscBtnCal = new List<Button>();
        static System.Windows.Forms.Panel dscMarcoLog, dscMarcoLista;
        static PictureBox dscBarra;

        static void Arrancar()
        {
            if (timerListo) return;
            timerListo = true;
            timer.Tick += (s, e) =>
            {
                try { Tick(); }
                catch (Exception ex) { timer.Stop(); App.Log("descargador tick", ex); try { Fallo("Error interno del descargador: " + ex.Message); } catch { } }
            };
        }

        // ---------- motor ----------
        // ffmpeg sin su ffprobe no vale: el Taller y el Editor necesitan los dos
        static string MotorDe(string clave) => clave == "yt" ? Motor.Yt : clave == "ff" ? (Motor.Fp != "" ? Motor.Ff : "") : Motor.De;
        internal static string[] LoQueFalta => Faltan().Select(p => p.Nombre).ToArray();
        internal static int MbQueFaltan => Faltan().Sum(p => p.Mb);
        static List<Pieza> Faltan() => Piezas.Where(p => MotorDe(p.Clave) == "").ToList();
        static bool Ocupado() => dsc != null && dsc.Trabajo != null;
        internal static bool EstaOcupado => Ocupado();
        internal static bool Instalando => dsc != null && dsc.Trabajo == "instalar";
        internal static bool Actualizando => dsc != null && dsc.Trabajo == "actualizar";
        /// por qué ha fallado la última instalación o actualización ("" = no ha fallado)
        internal static string UltimoError { get; private set; } = "";
        internal static double Avance => dsc?.Pct ?? 0;
        /// lo que está haciendo al instalar, para enseñarlo en Ajustes > Descargas
        internal static string Detalle
        {
            get
            {
                var d = dsc; if (d == null || d.Trabajo == null) return "";
                if (d.Trabajo == "actualizar") return "Buscando una versión nueva de yt-dlp...";
                if (d.Trabajo != "instalar" || d.Pz == null) return "";
                var cual = d.NPiezas > 1 ? $" ({d.IPieza} de {d.NPiezas})" : "";
                if (d.Paso == "huella") return $"Comprobando {d.Pz.Nombre}{cual}...";
                if (d.Paso == "zip") return $"Descomprimiendo {d.Pz.Nombre}{cual}...";
                return $"Bajando {d.Pz.Nombre}{cual}" + (d.Tot > 0 ? $"  ·  {Util.Tam(d.Got)} de {Util.Tam(d.Tot)}" : "...") + (d.Vel > 0 ? $"  ·  {Util.Tam(d.Vel)}/s" : "");
            }
        }
        /// baja lo que falte del motor. Desde Ajustes > Descargas va sin abrir el Descargador (el progreso se ve allí)
        public static void InstalarMotor(bool ventana = true) { if (ventana) Mostrar(); else dsc ??= new Estado(); Instalar(); }
        internal static void ActualizarMotor() { dsc ??= new Estado(); Actualizar(); }
        internal static void CancelarInstalacion() { if (Instalando) Parar(); }

        // ---------- textos ----------
        // errores de yt-dlp (en inglés) a algo que se entienda
        internal static string Traducir(string m)
        {
            bool Es(string p) => Regex.IsMatch(m ?? "", p, RegexOptions.IgnoreCase);
            if (Es("confirm your age|age-restricted|age restricted")) return "El vídeo tiene restricción de edad: hace falta iniciar sesión.";
            if (Es("not a bot")) return "YouTube cree que eres un bot y pide iniciar sesión. Espera un rato o prueba con otro vídeo.";
            if (Es("No space left|Errno 28|not enough space")) return "No cabe: el disco está lleno. Haz sitio o cambia de carpeta.";
            if (Es("DRM")) return "Ese vídeo está protegido (como los de Netflix) y no se puede bajar.";
            if (Es("in your country|geo.?restrict|from your location")) return "Ese vídeo no se puede ver desde tu país.";
            if (Es("HTTP Error 429|Too Many Requests")) return "La web dice que vas muy rápido. Espera unos minutos y prueba otra vez.";
            if (Es("Private video")) return "Ese vídeo es privado.";
            if (Es("members-only|Join this channel")) return "Ese vídeo es solo para miembros del canal.";
            if (Es("live event will begin|Premieres in|is upcoming")) return "Ese directo o estreno todavía no ha empezado.";
            if (Es("unavailable|does not exist|been removed|terminated")) return "El vídeo no existe o lo han quitado.";
            if (Es("Unsupported URL")) return "Esa página no es compatible con el descargador.";
            if (Es("is not a valid URL")) return "Eso no parece un enlace.";
            if (Es("HTTP Error 403|Forbidden")) return "La web ha bloqueado la descarga. Pulsa ACTUALIZAR MOTOR y prueba otra vez.";
            if (Es("getaddrinfo|Failed to resolve|timed out|Unable to download webpage|Connection|Network")) return "No hay conexión (o la web no responde).";
            if (Es("ffmpeg|ffprobe")) return "Falta ffmpeg para este formato. Pulsa COMPLETAR MOTOR.";
            return "Algo ha fallado en la descarga.";
        }
        // para otras herramientas (la música, al elegir "BAJAR MÚSICA AQUÍ"): Dsc-Estado y Dsc-Log
        public static void Refrescar() => ActualizarEstado();
        public static void Log(string texto) => Log(texto, null);
        static void Log(string texto, string color = null)
        {
            var rt = dscLog; if (rt == null || rt.IsDisposed) return;
            Color col = color == "rojo" ? Color.FromArgb(255, 45, 45) : color == "gris" ? Color.FromArgb(125, 125, 125) : color == "oscuro" ? Tema.TC(150) : Color.FromArgb(235, 235, 235);
            if (rt.TextLength > 60000) rt.Clear();
            rt.SelectionStart = rt.TextLength; rt.SelectionLength = 0; rt.SelectionColor = col;
            rt.AppendText("> " + (texto ?? "") + "\n");
            rt.SelectionColor = rt.ForeColor;
            rt.SelectionStart = rt.TextLength; rt.ScrollToCaret();
        }
        static void Glitch(int ms = 500)
        {
            if (App.Aj.Epilepsia || dsc == null) return;
            dsc.GlitchHasta = App.Ahora + ms;
            Arrancar(); timer.Start();
        }
        // el personaje del panel comenta la descarga (si no hay una intro o un glitch en marcha)
        static void AvisarPanel(string texto) { try { var p = App.Panel; if (p != null && !p.Ocupado) p.Decir(texto); } catch { } }
        // el reproductor vuelve a mirar su carpeta (Mus-Refrescar-Si-Abierto). Musica.cs se porta aparte: si aún no tiene el método, no pasa nada.
        static void RefrescarMusica()
        {
            try { Musica.RefrescarSiAbierto(); }
            catch (Exception ex) { App.Log("Mus-Refrescar", ex); }
        }
        static void Borrar(string ruta) { try { if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta)) File.Delete(ruta); } catch { } }
        static void BorrarTemporales(string carpeta, string patron)
        {
            try { if (!string.IsNullOrEmpty(carpeta) && Directory.Exists(carpeta)) foreach (var f in Directory.GetFiles(carpeta, patron)) Borrar(f); } catch { }
        }
        // taskkill /T /F: yt-dlp lanza ffmpeg y hay que cerrar el árbol entero
        static void Matar(Process p)
        {
            try
            {
                if (p == null || p.HasExited) return;
                using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", $"/PID {p.Id} /T /F") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }))
                    k?.WaitForExit(3000);
            }
            catch { }
        }

        // ---------- descarga HTTP por trozos (para instalar el motor) ----------
        static void HttpEmpezar(string url, string destino)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "c00lgui-downloader"; req.AllowAutoRedirect = true;
            http = new Http { T = Task.Run(() => req.GetResponseAsync()), Destino = destino, Ult = App.Ahora };
        }
        static void HttpCerrar()
        {
            var h = http; if (h == null) return;
            foreach (IDisposable x in new IDisposable[] { h.F, h.S, h.Resp }) { if (x != null) try { x.Dispose(); } catch { } }
            h.F = null; h.S = null; h.Resp = null;
        }
        // true cuando ha terminado (bien o con http.Error). La copia va en una tarea aparte; aquí solo se mira cuánto lleva.
        static bool HttpTick()
        {
            var h = http;
            try
            {
                if (h.Resp == null)
                {
                    if (!h.T.IsCompleted)
                    {
                        if (App.Ahora - h.Ult > 30000) { h.Error = "GitHub no responde."; return true; }
                        return false;
                    }
                    if (h.T.IsFaulted) { h.Error = (h.T.Exception.InnerException ?? h.T.Exception).Message; return true; }
                    h.Resp = h.T.Result; h.Total = h.Resp.ContentLength;
                    h.S = h.Resp.GetResponseStream(); h.F = File.Create(h.Destino);
                    var s = h.S; var f = h.F;
                    h.Copia = Task.Run(() =>
                    {
                        var buf = new byte[262144]; int n;
                        while ((n = s.Read(buf, 0, buf.Length)) > 0) { f.Write(buf, 0, n); Interlocked.Add(ref h.Got, n); }
                        f.Flush();
                    });
                    h.Ult = App.Ahora;
                }
                if (h.Copia.IsCompleted)
                {
                    if (h.Copia.IsFaulted) h.Error = (h.Copia.Exception.InnerException ?? h.Copia.Exception).Message;
                    else if (h.Total > 0 && Interlocked.Read(ref h.Got) != h.Total) h.Error = "La descarga ha llegado incompleta.";
                    HttpCerrar(); return true;
                }
                // Ult = la última vez que llegó algo (se guarda junto a lo que se llevaba)
                long got = Interlocked.Read(ref h.Got);
                if (got != ultGot) { ultGot = got; h.Ult = App.Ahora; }
                if (App.Ahora - h.Ult > 30000) { h.Error = "La descarga se ha quedado parada."; HttpCerrar(); return true; }
            }
            catch (Exception ex) { h.Error = ex.Message; HttpCerrar(); return true; }
            return false;
        }
        static long ultGot = -1;

        // ---------- instalar el motor ----------
        static void Instalar()
        {
            if (Ocupado()) return;
            Instalar(Faltan());
        }
        static void Instalar(List<Pieza> faltan)
        {
            UltimoError = "";
            if (faltan.Count == 0) { Log("El motor ya está completo."); ActualizarEstado(); return; }
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            try { Directory.CreateDirectory(MotorDir); } catch { Fallo($"No se puede crear la carpeta {MotorDir}."); return; }
            LimpiarRestos();
            var d = dsc;
            d.Trabajo = "instalar"; d.Error = null; d.Cola = new List<Pieza>(faltan);
            d.NPiezas = faltan.Count; d.IPieza = 0; d.Pct = 0.0; d.Got = 0; d.Tot = -1; d.Vel = -1; d.Eta = -1; d.Titulo = "";
            int mb = faltan.Sum(p => p.Mb);
            Log($"instalando el motor: {string.Join(" + ", faltan.Select(p => p.Nombre))} (~{mb} MB, desde GitHub)");
            Glitch(400);
            SiguientePieza();
            ActualizarEstado(); Arrancar(); timer.Start();
        }
        // lo que pudo quedar de una instalación cortada a medias
        static void LimpiarRestos()
        {
            foreach (var p in Piezas)
            {
                foreach (var ext in new[] { ".sumas", ".zip", ".exe" }) Borrar(Path.Combine(MotorDir, "_" + p.Nombre + ext));
                BorrarCarpeta(Path.Combine(MotorDir, "_" + p.Nombre));
            }
        }
        static void BorrarCarpeta(string c) { try { if (Directory.Exists(c)) Directory.Delete(c, true); } catch { } }
        // si se corta internet, la misma pieza se intenta 3 veces antes de rendirse
        static int intento, esperaHasta;
        static bool OtraVez(string porque)
        {
            var d = dsc; Borrar(d.Tmp);
            if (++intento >= 3) return false;
            Log($"[{d.Pz.Nombre}] {porque} Lo intento otra vez...", "gris");
            esperaHasta = App.Ahora + 2000 * intento; d.Paso = "esperar"; return true;
        }
        static void PedirSumas()
        {
            var d = dsc;
            d.Paso = "sumas"; d.Pct = 0.0; d.Got = 0; d.Tot = -1; d.Vel = -1; d.Eta = -1;
            d.Tmp = Path.Combine(MotorDir, "_" + d.Pz.Nombre + ".sumas");
            ultGot = -1; HttpEmpezar(d.Pz.Sumas, d.Tmp);
        }
        // saca los archivos a una carpeta aparte y solo al final los pone en su sitio: si se corta, no queda un ffmpeg a medias
        // (antes se quedaba ffmpeg.exe sin sus .dll: salía como instalado y no arrancaba). Devuelve null si ha ido bien.
        static volatile bool pararZip;
        static string Descomprimir(string zip, string clave, string dir)
        {
            var nueva = Path.Combine(dir, clave == "ff" ? "_ffmpeg" : "_deno");
            try
            {
                BorrarCarpeta(nueva); Directory.CreateDirectory(nueva);
                using (var z = System.IO.Compression.ZipFile.OpenRead(zip))
                    foreach (var e in z.Entries)
                    {
                        if (pararZip) return "cancelado";
                        if (e.Name == "" || e.Name == "ffplay.exe" || !(clave == "ff" ? e.FullName.Contains("/bin/") : e.Name == "deno.exe")) continue;
                        System.IO.Compression.ZipFileExtensions.ExtractToFile(e, Path.Combine(nueva, e.Name), true);
                    }
                foreach (var n in clave == "ff" ? new[] { "ffmpeg.exe", "ffprobe.exe" } : new[] { "deno.exe" })
                    if (!File.Exists(Path.Combine(nueva, n))) return "el archivo de internet no trae " + n + ".";
                if (pararZip) return "cancelado";
                if (clave == "ff")
                {
                    var dest = Path.Combine(dir, "ffmpeg");
                    if (Directory.Exists(dest)) Directory.Delete(dest, true);
                    Directory.Move(nueva, dest);
                }
                else { var dest = Path.Combine(dir, "deno.exe"); if (File.Exists(dest)) File.Delete(dest); File.Move(Path.Combine(nueva, "deno.exe"), dest); }
                return null;
            }
            catch (Exception ex) { App.Log("motor: descomprimir " + clave, ex); return Red.Explicar(ex); }
            finally { BorrarCarpeta(nueva); }
        }
        static void SiguientePieza()
        {
            var d = dsc; intento = 0;
            if (d.Cola.Count == 0)
            {
                Log("MOTOR INSTALADO. Ya puedes descargar.");
                d.Trabajo = null; d.Fase = "listo"; d.Pct = 1.0; Glitch(700); ActualizarEstado();
                AvisarPanel("Motor del descargador instalado. Ya puedes bajar vídeos.");
                return;
            }
            d.Pz = d.Cola[0]; d.Cola.RemoveAt(0); d.IPieza++;
            d.Titulo = $"{d.Pz.Nombre} (última versión)";
            Log($"[{d.Pz.Nombre}] pidiendo su huella de seguridad...", "gris");
            PedirSumas();
        }
        static void TickInstalar()
        {
            var d = dsc; var pz = d.Pz;
            switch (d.Paso)
            {
                case "esperar":
                    if (unchecked(App.Ahora - esperaHasta) >= 0) PedirSumas();
                    return;
                case "sumas":
                {
                    if (!HttpTick()) return;
                    if (http.Error != null) { var ex = Red.Explicar(http.Error); if (!OtraVez(ex)) Fallo($"No se pudo bajar {pz.Nombre}: {ex}"); return; }
                    string linea = null;
                    try { linea = File.ReadAllLines(d.Tmp).FirstOrDefault(l => l.Contains(pz.Linea)); } catch { }
                    Borrar(d.Tmp);
                    var m = Regex.Match(linea ?? "", "([0-9a-fA-F]{64})");
                    if (!m.Success) { Fallo($"La huella de {pz.Nombre} no tiene el formato esperado."); return; }
                    d.Huella = m.Groups[1].Value.ToLowerInvariant();
                    d.Tmp = Path.Combine(MotorDir, "_" + pz.Nombre + (pz.Zip ? ".zip" : ".exe"));
                    d.Paso = "bajar"; d.VelT = App.Ahora; d.VelB = 0;
                    Log($"[{pz.Nombre}] descargando...");
                    ultGot = -1; HttpEmpezar(pz.Url, d.Tmp);
                    break;
                }
                case "bajar":
                {
                    bool fin = HttpTick();
                    var h = http; long got = Interlocked.Read(ref h.Got);
                    d.Got = got; d.Tot = h.Total; if (h.Total > 0) d.Pct = Math.Min(1.0, (double)got / h.Total);
                    int ahora = App.Ahora;
                    if (ahora - d.VelT >= 1000)
                    {
                        d.Vel = (got - d.VelB) * 1000.0 / (ahora - d.VelT); d.VelT = ahora; d.VelB = got;
                        d.Eta = d.Vel > 0 && h.Total > 0 ? (h.Total - got) / d.Vel : -1;
                    }
                    InvalidarBarra();
                    if (!fin) return;
                    if (h.Error != null) { var ex = Red.Explicar(h.Error); if (!OtraVez(ex)) Fallo($"No se pudo bajar {pz.Nombre}: {ex}"); return; }
                    // la huella se calcula en segundo plano (ffmpeg pesa ~90 MB)
                    d.Paso = "huella"; InvalidarBarra();
                    var ruta = d.Tmp;
                    d.Hash = Task.Run(() =>
                    {
                        using (var sha = SHA256.Create()) using (var fs = File.OpenRead(ruta))
                            return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                    });
                    break;
                }
                case "huella":
                {
                    if (!d.Hash.IsCompleted) return;
                    if (d.Hash.IsFaulted) { Borrar(d.Tmp); Fallo($"No se pudo comprobar la huella de {pz.Nombre}."); return; }
                    var hash = d.Hash.Result; d.Hash = null;
                    if (hash != d.Huella)
                    {
                        // también pasa si sacan una versión nueva justo en ese momento: por eso se vuelve a intentar
                        if (!OtraVez("La huella no coincide con la oficial.")) Fallo($"La huella de {pz.Nombre} NO coincide con la oficial: lo he borrado por seguridad."); return;
                    }
                    Log($"[{pz.Nombre}] huella SHA-256 correcta ({hash.Substring(0, 12)}...)", "gris");
                    if (!pz.Zip)
                    {
                        var dest = Path.Combine(MotorDir, "yt-dlp.exe");
                        try { if (File.Exists(dest)) File.Delete(dest); File.Move(d.Tmp, dest); }
                        catch (Exception ex) { Borrar(d.Tmp); Fallo($"No se pudo instalar {pz.Nombre}: {Red.Explicar(ex)}"); return; }
                        Motor.PonerRoto(dest, false);
                        Log($"[{pz.Nombre}] instalado"); SiguientePieza(); return;
                    }
                    d.Paso = "zip"; pararZip = false;
                    { string zip = d.Tmp, clave = pz.Clave, dir = MotorDir; d.ZipT = Task.Run(() => Descomprimir(zip, clave, dir)); }
                    Log($"[{pz.Nombre}] descomprimiendo...", "gris");
                    break;
                }
                case "zip":
                {
                    if (!d.ZipT.IsCompleted) return;
                    var mal = d.ZipT.Result; d.ZipT = null;
                    Borrar(d.Tmp);
                    if (mal != null) { Fallo($"No se pudo descomprimir {pz.Nombre}: {mal}"); return; }
                    Motor.PonerRoto(pz.Clave == "ff" ? Motor.FfPropio : Motor.DePropio, false);
                    Log($"[{pz.Nombre}] instalado"); SiguientePieza();
                    break;
                }
            }
        }

        // ---------- yt-dlp (descargar y actualizar) ----------
        static void Lanzar(string exe, IEnumerable<string> argumentos)
        {
            var psi = new ProcessStartInfo(exe, Util.Args(argumentos))
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            var p = Process.Start(psi);
            var d = dsc;
            d.Proc = p; d.TOut = p.StandardOutput.ReadLineAsync(); d.TErr = p.StandardError.ReadLineAsync();
        }
        // lee lo que haya escrito yt-dlp sin esperar; true cuando ha terminado del todo
        static bool Leer()
        {
            var d = dsc;
            for (int i = 0; i < 300; i++)
            {
                bool hubo = false;
                if (d.Proc == null) return true;
                if (d.TOut != null && d.TOut.IsCompleted)
                {
                    string l = null; try { l = d.TOut.Result; } catch { }
                    if (l == null) d.TOut = null; else { d.TOut = d.Proc.StandardOutput.ReadLineAsync(); Salida(l); hubo = true; }
                }
                if (d.Proc == null) return true;
                if (d.TErr != null && d.TErr.IsCompleted)
                {
                    string l = null; try { l = d.TErr.Result; } catch { }
                    if (l == null) d.TErr = null; else { d.TErr = d.Proc.StandardError.ReadLineAsync(); Salida(l); hubo = true; }
                }
                if (!hubo) break;
            }
            return d.TOut == null && d.TErr == null && d.Proc.HasExited;
        }
        static void Salida(string l)
        {
            var d = dsc;
            if (string.IsNullOrEmpty(l)) return;
            if (l.StartsWith("C00L|"))
            {
                var p = l.Split('|');
                double got = Util.Num(p.ElementAtOrDefault(1)), tot = Util.Num(p.ElementAtOrDefault(2)); if (tot <= 0) tot = Util.Num(p.ElementAtOrDefault(3));
                if (got >= 0 && got < d.UltBytes) d.Parte++;   // empieza otra pieza (el audio después del vídeo)
                if (got >= 0) d.UltBytes = got;
                d.Got = got; d.Tot = tot; d.Vel = Util.Num(p.ElementAtOrDefault(4)); d.Eta = Util.Num(p.ElementAtOrDefault(5));
                if (tot > 0 && got >= 0) d.Pct = Math.Min(1.0, got / tot);
                if (d.Trabajo == "spotify" && d.SpPaso == "bajar" && d.Canciones != null && d.SpI < d.Canciones.Count)
                {
                    var c = d.Canciones[d.SpI]; c.Estado = "bajando"; c.Pct = d.Pct;
                    if (spLista != null && !spLista.IsDisposed && spLista.Visible) spLista.Invalidate();
                }
                InvalidarBarra(); return;
            }
            if (l.StartsWith("C00LTIT|"))
            {
                var t = l.Substring(8);
                if (t != d.Titulo) { d.Titulo = t; d.Parte = 1; d.UltBytes = 0; Log("objetivo: " + t); }
                return;
            }
            if (l.StartsWith("C00LFIN|")) { d.Archivo = l.Substring(8); if (d.EsLista) d.PlOk++; return; }
            // con Spotify, cada canción prueba varios resultados: sus errores sueltos no cuentan (salvo el bloqueo por bot)
            if (d.Trabajo == "spotify")
            {
                if (l.Contains("not a bot")) d.SpBloqueo = true;
                if (Regex.IsMatch(l, "^(ERROR|WARNING):")) Log(l, "gris");
                return;
            }
            var m = Regex.Match(l, @"^ERROR:\s*(.*)$");
            if (m.Success)
            {
                var orig = m.Groups[1].Value; d.Error = Traducir(orig);
                Log(d.Error, "rojo"); Log("   " + orig, "gris"); return;
            }
            if (l.StartsWith("WARNING:")) { Log(l, "gris"); return; }
            Log(l, "gris");
        }
        static readonly string[] Progreso =
        {
            "--progress-template", "download:C00L|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s"
        };
        static void Descargar()
        {
            if (Ocupado()) return;
            var url = dscUrl.Text.Trim(); if (Regex.IsMatch(url, @"^[\w-]+(\.[\w-]+)+/\S+$")) dscUrl.Text = url = "https://" + url;   // copiado sin el https://
            if (!Regex.IsMatch(url, @"^https?://\S+$")) { Log("Pega primero un enlace (tiene que empezar por http).", "rojo"); Glitch(300); return; }
            var sp = SpEnlace(url);
            if (sp != null) { SpEmpezar(sp.Value.tipo, sp.Value.id); return; }
            // playlist de YouTube (enlace /playlist?list=...): la lista entera en una carpeta con su nombre
            bool esLista = Regex.IsMatch(url, @"(youtube\.com|music\.youtube\.com)/playlist\?");
            string yt = Motor.Yt, ff = Motor.Ff, de = Motor.De;
            if (yt == "") { Instalar(); return; }
            bool audio = App.Aj.DscModo == "audio";
            if (audio && ff == "") { Log("Para sacar el MP3 hace falta ffmpeg: pulsa COMPLETAR MOTOR.", "rojo"); return; }
            var carpeta = Util.Carpeta();
            try { Directory.CreateDirectory(carpeta); } catch { }
            var a = new List<string> { "--newline", "--progress", "--color", "never", "--no-simulate", "--no-mtime", "--encoding", "utf-8" };
            a.AddRange(Progreso);
            a.AddRange(new[] { "--print", "after_move:C00LFIN|%(filepath)s" });
            if (esLista)
            {
                // -i: si un vídeo de la lista no se puede bajar, sigue con los demás
                a.AddRange(new[] { "--yes-playlist", "-i", "--print", "before_dl:C00LTIT|%(playlist_index)s/%(n_entries)s · %(title)s" });
                a.AddRange(new[] { "-o", Path.Combine(carpeta, @"%(playlist_title).100B\%(playlist_index)03d - %(title).120B [%(id)s].%(ext)s") });
            }
            else
            {
                a.AddRange(new[] { "--no-playlist", "--print", "before_dl:C00LTIT|%(title)s" });
                a.AddRange(new[] { "-o", Path.Combine(carpeta, "%(title).150B [%(id)s].%(ext)s") });
            }
            if (ff != "") a.AddRange(new[] { "--ffmpeg-location", Path.GetDirectoryName(ff) });
            if (de != "") a.AddRange(new[] { "--js-runtimes", "deno:" + de });
            string que;
            if (audio)
            {
                a.AddRange(new[] { "-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", CalidadMp3, "--embed-metadata" });
                que = $"audio MP3 ({TextoKbps(App.Aj.DscKbps)})";
            }
            else if (ff != "")
            {
                // MÁX = la resolución más alta que haya (puede ser 4K); si no, el tope elegido. A igual calidad, mejor H.264 + AAC (se abre en todas partes)
                var tope = new[] { "1080", "720", "480" }.Contains(App.Aj.DscCalidad) ? ":" + App.Aj.DscCalidad : "";
                a.AddRange(new[] { "-f", "bv*+ba/b", "-S", $"res{tope},fps,vcodec:h264,acodec:m4a", "--merge-output-format", "mp4" });
                que = $"vídeo MP4 ({(tope != "" ? App.Aj.DscCalidad + "p" : "calidad máxima")})";
            }
            else
            {
                a.AddRange(new[] { "-f", "b[ext=mp4]/b" });
                que = "vídeo MP4";
                Log("sin ffmpeg la calidad está limitada: pulsa COMPLETAR MOTOR para tenerla toda.", "gris");
            }
            a.Add(url);
            var d = dsc;
            d.Trabajo = "bajar"; d.Fase = ""; d.Titulo = ""; d.Archivo = ""; d.Error = null; d.Cancelado = false;
            d.Parte = 1; d.UltBytes = 0; d.Pct = 0.0; d.Got = -1; d.Tot = -1; d.Vel = -1; d.Eta = -1; d.Audio = audio; d.ConFf = ff != "";
            d.Desde = DateTime.Now.AddSeconds(-2); d.CarpetaUsada = carpeta; d.EsLista = esLista; d.PlOk = 0;
            if (esLista) que = $"playlist de YouTube ({que})";
            Pestana("consola");
            Log($"descargando {que} en {carpeta}");
            try { Lanzar(yt, a); } catch (Exception ex) { Fallo("No se pudo arrancar yt-dlp: " + ex.Message); return; }
            Glitch(350); ActualizarEstado(); Arrancar(); timer.Start();
        }
        static void Actualizar()
        {
            if (Ocupado()) return;
            if (Faltan().Count > 0) { Instalar(); return; }
            UltimoError = "";
            var d = dsc; d.Trabajo = "actualizar"; d.Error = null; d.Cancelado = false; d.Pct = 0.0; d.Titulo = "yt-dlp"; d.Archivo = "";
            d.Got = -1; d.Tot = -1; d.Vel = -1; d.Eta = -1;
            Log("buscando una versión nueva de yt-dlp...");
            try { Lanzar(Motor.Yt, new[] { "-U" }); } catch (Exception ex) { Fallo("No se pudo arrancar yt-dlp: " + ex.Message); return; }
            ActualizarEstado(); Arrancar(); timer.Start();
        }
        static void FinProceso()
        {
            var d = dsc;
            int code = -1; try { code = d.Proc.ExitCode; } catch { }
            try { d.Proc.Dispose(); } catch { }
            d.Proc = null; var trabajo = d.Trabajo; d.Trabajo = null;
            if (trabajo == "actualizar")
            {
                if (code == 0) { Log("motor al día."); d.Fase = "listo"; }
                // el del PC a veces no se deja actualizar (winget, sin permisos): se baja uno al día para el panel, que tiene preferencia
                else if (!string.Equals(Motor.Yt, Motor.YtPropio, StringComparison.OrdinalIgnoreCase))
                { Log("el yt-dlp de tu PC no se deja actualizar: bajo uno nuevo solo para el panel.", "gris"); Instalar(Piezas.Where(p => p.Clave == "yt").ToList()); return; }
                else { d.Fase = "error"; UltimoError = "No se pudo actualizar yt-dlp. ¿Hay internet? El que tienes sigue funcionando."; Log(UltimoError, "rojo"); }
                ActualizarEstado(); return;
            }
            if (d.Cancelado)
            {
                // los trozos a medias (.part, .ytdl) que ha dejado esta descarga
                try
                {
                    // solo los nuestros, que llevan el [código] del vídeo en el nombre: Firefox también usa .part en Descargas
                    var dirs = new List<DirectoryInfo> { new DirectoryInfo(d.CarpetaUsada) }; if (d.EsLista) dirs.AddRange(dirs[0].GetDirectories().Where(x => x.LastWriteTime >= d.Desde));
                    foreach (var f in dirs.SelectMany(x => x.GetFiles()))
                        if (Regex.IsMatch(f.Name, @"\[[^\]]+\]\.") && (f.Name.EndsWith(".part", StringComparison.OrdinalIgnoreCase) || f.Name.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase) ||
                             f.Name.IndexOf(".part-Frag", StringComparison.OrdinalIgnoreCase) >= 0) && f.LastWriteTime >= d.Desde)
                            try { f.Delete(); } catch { }
                }
                catch { }
                Log("descarga cancelada (trozos a medias borrados).", "rojo"); d.Fase = "cancelado"; ActualizarEstado(); return;
            }
            if (d.EsLista && d.PlOk > 0)
            {
                d.Fase = "listo"; d.Pct = 1.0; try { d.Ultimo = Path.GetDirectoryName(d.Archivo); } catch { }
                Log($"COMPLETADO: {d.PlOk} vídeos de la playlist.", code != 0 ? "gris" : null);
                if (code != 0) Log("Algunos vídeos de la lista no se pudieron bajar (privados o borrados).", "gris");
                Glitch(700); Gratis.Avisar($"Playlist descargada: {d.PlOk} vídeos.");
            }
            else if (code == 0)
            {
                d.Fase = "listo"; d.Pct = 1.0;
                if (!string.IsNullOrEmpty(d.Archivo) && File.Exists(d.Archivo))
                {
                    d.Ultimo = d.Archivo;
                    Log("COMPLETADO: " + Path.GetFileName(d.Archivo));
                }
                else Log("COMPLETADO (puede que ya estuviera descargado).");
                Glitch(700); RefrescarMusica();
                var nombre = !string.IsNullOrEmpty(d.Titulo) ? d.Titulo : "el vídeo";
                Gratis.Avisar("Descarga terminada: " + nombre);
            }
            else
            {
                d.Fase = "error";
                if (d.Error == null) Log($"yt-dlp ha terminado con un error (código {code}).", "rojo");
                Glitch(400);
            }
            ActualizarEstado();
        }
        static void Fallo(string texto)
        {
            var d = dsc; if (d == null) return;
            if (d.Trabajo == "instalar" || d.Trabajo == null) UltimoError = texto;
            Log(texto, "rojo");
            HttpCerrar();
            if (d.Proc != null) { Matar(d.Proc); try { d.Proc.Dispose(); } catch { } d.Proc = null; }
            if (d.Trabajo == "spotify" && !string.IsNullOrEmpty(d.SpCarpeta)) BorrarTemporales(d.SpCarpeta, "_c00l_tmp_*");
            d.Trabajo = null; d.Fase = "error"; d.TOut = null; d.TErr = null;
            Glitch(400); ActualizarEstado();
        }
        // cancela lo que esté en marcha (también al cerrar el panel)
        static void Parar()
        {
            var d = dsc; if (d == null || d.Trabajo == null) return;
            if (d.Trabajo == "instalar")
            {
                HttpCerrar();
                pararZip = true; try { d.ZipT?.Wait(4000); } catch { }
                d.ZipT = null;
                if (!string.IsNullOrEmpty(d.Tmp)) Borrar(d.Tmp);
                d.Trabajo = null; d.Fase = "cancelado"; Log("instalación cancelada.", "rojo"); ActualizarEstado(); return;
            }
            d.Cancelado = true;
            if (d.Proc != null) Matar(d.Proc);
            else if (d.Trabajo == "spotify") SpTerminar(true);   // leyendo la lista o en la pausa entre canciones
        }

        static void Tick()
        {
            var d = dsc; if (d == null) { timer.Stop(); return; }
            if (d.Trabajo == "instalar") TickInstalar();
            else if (d.Trabajo != null && d.Proc != null) { if (Leer()) { if (d.Trabajo == "spotify") SpProcesoFin(); else FinProceso(); } }
            else if (d.Trabajo == "spotify") SpTick();
            int ahora = App.Ahora;
            bool vivo = vDsc != null && !vDsc.IsDisposed && vDsc.Visible;
            if (vivo)
            {
                if (ahora < d.GlitchHasta || d.GlitchAntes) vDsc.Invalidate(new Rectangle(0, 0, vDsc.Width, (int)(46 * App.K)));
                d.GlitchAntes = ahora < d.GlitchHasta;
                if (d.Trabajo != null) InvalidarBarra();
            }
            if (d.Trabajo == null && ahora >= d.GlitchHasta && !d.GlitchAntes) timer.Stop();
        }

        // ---------- SPOTIFY: playlists, álbumes y canciones ----------
        // Spotify no deja bajar su audio (DRM), así que de Spotify solo se lee la LISTA (título, artistas, duración) de su
        // reproductor para webs (open.spotify.com/embed/<tipo>/<id>, JSON en __NEXT_DATA__; sin cuenta, máx. 100 canciones).
        // Cada canción se busca en YouTube Music (5 primeros resultados de canciones; se queda con el primero cuya duración se
        // parezca a la de Spotify, ±10 s) y si no, en YouTube (±20 s). Se baja en MP3 con la portada cuadrada y ffmpeg le pone
        // título, artista, álbum y número. Las que ya existen se saltan (volver a pulsar DESCARGAR = reintentar las que fallaron).
        // Entre canción y canción hay una pausa de 1,5-3 s para que YouTube no crea que somos un bot.
        // SpPaso = lista / bajar / etiquetar / pausa / siguiente, SpI = canción actual.
        internal static (string tipo, string id)? SpEnlace(string url)
        {
            var m = Regex.Match(url ?? "", @"^https?://open\.spotify\.com/(?:intl-[a-zA-Z-]+/)?(playlist|album|track)/([A-Za-z0-9]+)");
            return m.Success ? (m.Groups[1].Value, m.Groups[2].Value) : ((string, string)?)null;
        }
        // nombre válido para un archivo o una carpeta de Windows
        internal static string SpLimpio(string s)
        {
            s = Regex.Replace(s ?? "", "[\\\\/:*?\"<>|\\x00-\\x1f]", "_");
            s = s.Trim().TrimEnd('.').Trim();
            if (s.Length > 120) s = s.Substring(0, 120).Trim();
            if (s.Length == 0) s = "sin nombre";
            return s;
        }
        static void SpEmpezar(string tipo, string id)
        {
            if (Motor.Yt == "") { Instalar(); return; }
            if (Motor.Ff == "") { Log("Para las canciones de Spotify hace falta ffmpeg: pulsa COMPLETAR MOTOR.", "rojo"); return; }
            var d = dsc;
            d.Trabajo = "spotify"; d.SpPaso = "lista"; d.Fase = ""; d.Error = null; d.Cancelado = false; d.SpBloqueo = false; d.EsLista = false;
            d.Canciones = new List<Cancion>(); d.SpI = 0; d.SpNombre = ""; d.SpTipo = tipo; d.SpCarpeta = "";
            d.Titulo = ""; d.Archivo = ""; d.Pct = 0.0; d.Got = -1; d.Tot = -1; d.Vel = -1; d.Eta = -1; d.Audio = true; d.ConFf = true;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var wc = new WebClient { Encoding = Encoding.UTF8 };
            wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
            d.SpWc = wc; d.SpT0 = App.Ahora;
            var url = $"https://open.spotify.com/embed/{tipo}/{id}";
            d.SpPedido = Task.Run(() => wc.DownloadStringTaskAsync(url)); // en otro hilo: el DNS y el proxy congelaban la ventana
            var que = tipo == "playlist" ? "la playlist" : tipo == "album" ? "el álbum" : "la canción";
            Log($"leyendo {que} de Spotify...");
            if (App.Aj.DscModo != "audio") Log("de Spotify siempre se baja el audio en MP3.", "gris");
            Pestana("canciones"); SpRefrescarLista();
            Glitch(350); ActualizarEstado(); Arrancar(); timer.Start();
        }
        static void SpLeerLista(string html)
        {
            var mm = Regex.Match(html ?? "", "<script id=\"__NEXT_DATA__\" type=\"application/json\">(.*?)</script>", RegexOptions.Singleline);
            if (!mm.Success) throw new Exception("Spotify no ha devuelto la lista.");
            var js = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 50 * 1024 * 1024 };
            var j = D.Dic(js.DeserializeObject(mm.Groups[1].Value));
            var e = D.Dic(D.Get(D.Dic(D.Get(D.Dic(D.Get(D.Dic(D.Get(D.Dic(D.Get(j, "props")), "pageProps")), "state")), "data")), "entity"));
            if (e == null) throw new Exception("No encuentro esa lista en Spotify (¿es privada o el enlace está mal?).");
            var d = dsc;
            d.SpNombre = D.Str(D.Get(e, "name")) ?? "";
            var lista = new List<(string tit, string arts, string art1, double dur)>();
            var tipo = D.Str(D.Get(e, "type"));
            if (tipo == "track")
            {
                var art = D.Arr(D.Get(e, "artists")).Select(x => D.Str(D.Get(D.Dic(x), "name")) ?? "").ToList();
                lista.Add((D.Str(D.Get(e, "name")) ?? "", string.Join(", ", art), art.FirstOrDefault() ?? "", D.Num(D.Get(e, "duration"))));
                d.SpAlbum = "";
            }
            else
            {
                foreach (var to in D.Arr(D.Get(e, "trackList")))
                {
                    var t = D.Dic(to); if (t == null) continue;
                    var art = Regex.Split((D.Str(D.Get(t, "subtitle")) ?? "").Replace(' ', ' '), @",\s*").Where(x => x.Length > 0).ToList();
                    lista.Add((D.Str(D.Get(t, "title")) ?? "", string.Join(", ", art), art.FirstOrDefault() ?? "", D.Num(D.Get(t, "duration"))));
                }
                d.SpAlbum = d.SpNombre;
            }
            if (lista.Count == 0) throw new Exception("Esa lista de Spotify está vacía.");
            int n = 0;
            foreach (var x in lista)
            {
                n++;
                d.Canciones.Add(new Cancion { N = n, Titulo = x.tit, Artistas = x.arts, Artista1 = x.art1, Dur = (int)Math.Round(x.dur / 1000), Estado = "cola" });
            }
            // una canción suelta va a la carpeta de siempre; una lista, a una carpeta con su nombre
            d.SpCarpeta = tipo == "track" ? Util.Carpeta() : Path.Combine(Util.Carpeta(), SpLimpio(d.SpNombre));
            try { Directory.CreateDirectory(d.SpCarpeta); } catch { throw new Exception($"No se puede crear la carpeta {d.SpCarpeta}."); }
            Log($"{(tipo == "album" ? "álbum" : tipo == "track" ? "canción" : "playlist")}: {d.SpNombre} ({n} canciones) → {d.SpCarpeta}");
            if (n >= 100 && tipo == "playlist") Log("Ojo: sin cuenta de Spotify solo se pueden leer las 100 primeras canciones.", "gris");
        }
        static void SpTick()
        {
            var d = dsc;
            switch (d.SpPaso)
            {
                case "lista":
                    if (!d.SpPedido.IsCompleted)
                    {
                        if (App.Ahora - d.SpT0 > 30000) { try { d.SpWc.CancelAsync(); } catch { } Fallo("Spotify no responde."); }
                        return;
                    }
                    if (d.SpPedido.IsFaulted) { Fallo("No se pudo leer Spotify: " + (d.SpPedido.Exception.InnerException ?? d.SpPedido.Exception).Message); return; }
                    if (d.SpPedido.IsCanceled) { Fallo("Spotify no responde."); return; }
                    try { SpLeerLista(d.SpPedido.Result); } catch (Exception ex) { Fallo(ex.Message); return; }
                    try { d.SpWc.Dispose(); } catch { }
                    d.SpI = 0; d.SpPaso = "siguiente"; SpRefrescarLista();
                    break;
                case "pausa": if (App.Ahora - d.SpHasta >= 0) d.SpPaso = "siguiente"; break;
                case "siguiente": SpSiguiente(); break;
            }
        }
        static void SpSiguiente()
        {
            var d = dsc;
            while (d.SpI < d.Canciones.Count)
            {
                var c = d.Canciones[d.SpI];
                // en el nombre del archivo solo va el artista principal (con todos no cabía); los demás van en las etiquetas
                var quien = !string.IsNullOrEmpty(c.Artista1) ? c.Artista1 : c.Artistas;
                c.Final = Path.Combine(d.SpCarpeta, SpLimpio($"{quien} - {c.Titulo}") + ".mp3");
                if (File.Exists(c.Final)) { c.Estado = "ya"; d.SpI++; continue; }
                SpBuscar(c, 1); return;
            }
            SpTerminar(false);
        }
        static void SpBuscar(Cancion c, int intento)
        {
            var d = dsc; string ff = Motor.Ff, de = Motor.De;
            c.Estado = "buscando"; c.Intento = intento; c.Pct = 0.0;
            d.SpPaso = "bajar"; d.Archivo = ""; d.Parte = 1; d.UltBytes = 0; d.Pct = 0.0; d.Got = -1; d.Tot = -1; d.Vel = -1; d.Eta = -1;
            d.Titulo = $"{c.Artistas} - {c.Titulo}";
            var tmp = Path.Combine(d.SpCarpeta, "_c00l_tmp_" + c.N);
            BorrarTemporales(d.SpCarpeta, "_c00l_tmp_" + c.N + ".*");
            var a = new List<string> { "--newline", "--progress", "--color", "never", "--no-simulate", "--no-mtime", "--encoding", "utf-8", "--playlist-end", "5", "--max-downloads", "1" };
            a.AddRange(Progreso);
            a.AddRange(new[] { "--print", "after_move:C00LFIN|%(filepath)s", "-o", tmp + ".%(ext)s" });
            a.AddRange(new[] { "--ffmpeg-location", Path.GetDirectoryName(ff) });
            if (de != "") a.AddRange(new[] { "--js-runtimes", "deno:" + de });
            int margen = intento == 1 ? 10 : 20;
            if (c.Dur > 0) a.AddRange(new[] { "--match-filter", $"duration>={Math.Max(1, c.Dur - margen)} & duration<={c.Dur + margen}" });
            // portada: la miniatura recortada en cuadrado (el \\, es una coma escapada para ffmpeg)
            a.AddRange(new[] { "-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", CalidadMp3, "--embed-thumbnail", "--convert-thumbnails", "jpg",
                "--ppa", @"ThumbnailsConvertor+ffmpeg_o:-c:v mjpeg -vf crop=min(iw\\,ih):min(iw\\,ih)" });
            var busca = $"{c.Artista1} {c.Titulo}";
            if (intento == 1) a.Add("https://music.youtube.com/search?q=" + Uri.EscapeDataString(busca) + "#songs");
            else a.Add($"ytsearch5:{c.Artista1} - {c.Titulo}");
            try { Lanzar(Motor.Yt, a); } catch (Exception ex) { Fallo("No se pudo arrancar yt-dlp: " + ex.Message); return; }
            SpRefrescarLista();
        }
        // termina un proceso (búsqueda/descarga o etiquetado) de la canción actual
        static void SpProcesoFin()
        {
            var d = dsc;
            try { d.Proc.Dispose(); } catch { }
            d.Proc = null;
            if (d.Cancelado) { SpTerminar(true); return; }
            var c = d.Canciones[d.SpI];
            if (d.SpPaso == "etiquetar")
            {
                if (File.Exists(c.Final)) Borrar(d.SpTmp);
                else try { File.Move(d.SpTmp, c.Final); } catch { }   // sin etiquetas, pero la canción no se pierde
                c.Estado = "hecha"; c.Pct = 1.0;
                SpPausa(); return;
            }
            if (!string.IsNullOrEmpty(d.Archivo) && File.Exists(d.Archivo))
            {
                // título, artista, álbum y número (la portada ya va dentro)
                c.Estado = "etiquetando"; d.SpPaso = "etiquetar"; d.SpTmp = d.Archivo;
                var a = new List<string> { "-v", "error", "-y", "-i", d.Archivo, "-map", "0", "-c", "copy", "-id3v2_version", "3",
                    "-metadata", "title=" + c.Titulo, "-metadata", "artist=" + c.Artistas, "-metadata", $"track={c.N}/{d.Canciones.Count}" };
                if (!string.IsNullOrEmpty(d.SpAlbum)) a.AddRange(new[] { "-metadata", "album=" + d.SpAlbum });
                a.Add(c.Final);
                try { Lanzar(Motor.Ff, a); }
                catch { try { File.Move(d.SpTmp, c.Final); } catch { } c.Estado = "hecha"; SpPausa(); }
                SpRefrescarLista(); return;
            }
            if (d.SpBloqueo)
            {
                c.Estado = "cola";
                Log("YouTube cree que eres un bot y ha bloqueado las descargas un rato. Espera y vuelve a pulsar DESCARGAR: las que ya están no se repiten.", "rojo");
                SpTerminar(false); return;
            }
            if (c.Intento == 1) { Log($"[{c.N}] no está en YouTube Music, la busco en YouTube...", "gris"); SpBuscar(c, 2); return; }
            c.Estado = "nada";
            Log($"[{c.N}] no encontrada: {c.Artistas} - {c.Titulo}", "rojo");
            SpPausa();
        }
        static void SpPausa()
        {
            var d = dsc;
            d.SpI++; d.SpPaso = "pausa"; d.SpHasta = App.Ahora + App.Rnd.Next(1500, 3000);
            SpRefrescarLista(); InvalidarBarra();
        }
        static void SpTerminar(bool cancelado)
        {
            var d = dsc;
            if (!string.IsNullOrEmpty(d.SpCarpeta)) BorrarTemporales(d.SpCarpeta, "_c00l_tmp_*");
            if (d.SpWc != null && d.SpPaso == "lista") { try { d.SpWc.CancelAsync(); d.SpWc.Dispose(); } catch { } }
            var cs = d.Canciones ?? new List<Cancion>();
            if (cancelado) foreach (var c in cs) if (c.Estado == "buscando" || c.Estado == "bajando" || c.Estado == "etiquetando") c.Estado = "cola";
            int hechas = cs.Count(c => c.Estado == "hecha"), ya = cs.Count(c => c.Estado == "ya"), nada = cs.Count(c => c.Estado == "nada"), quedan = cs.Count(c => c.Estado == "cola");
            d.Trabajo = null; d.SpPaso = ""; d.Pct = cs.Count > 0 ? (double)(hechas + ya) / cs.Count : 0;
            if (!string.IsNullOrEmpty(d.SpCarpeta)) d.Ultimo = d.SpCarpeta;
            d.Titulo = d.SpNombre;
            var res = $"{hechas} bajadas" + (ya > 0 ? $", {ya} ya estaban" : "") + (nada > 0 ? $", {nada} no encontradas" : "") + (quedan > 0 ? $", {quedan} sin bajar" : "");
            if (cancelado) { d.Fase = "cancelado"; Log($"cancelado: {res}.", "rojo"); }
            else if (d.SpBloqueo) { d.Fase = "error"; d.Error = "YouTube ha bloqueado las descargas un rato."; }
            else
            {
                d.Fase = "listo";
                Log($"TERMINADO: {res}.");
                if (nada > 0 || quedan > 0) Log("Pulsa DESCARGAR otra vez para reintentar las que faltan (las que ya están no se repiten).", "gris");
                Gratis.Avisar($"«{d.SpNombre}» descargada: {res}.");
            }
            Glitch(600); SpRefrescarLista(); ActualizarEstado(); RefrescarMusica();
        }
        // ---------- lista de canciones (pestaña CANCIONES) ----------
        static void SpRefrescarLista()
        {
            var lb = spLista; if (lb == null || lb.IsDisposed) return;
            var d = dsc; int n = d?.Canciones?.Count ?? 0;
            if (lb.Items.Count != n)
            {
                lb.BeginUpdate(); lb.Items.Clear(); for (int i = 0; i < n; i++) lb.Items.Add(i); lb.EndUpdate();
            }
            // que se vea la canción que se está bajando
            if (d.Trabajo == "spotify" && n > 0)
            {
                int vis = Math.Max(1, lb.ClientSize.Height / Math.Max(1, lb.ItemHeight));
                int i = Math.Min(d.SpI, n - 1);
                if (i < lb.TopIndex || i >= lb.TopIndex + vis) lb.TopIndex = Math.Max(0, i - 1);
            }
            lb.Invalidate();
        }
        static void SpPintarItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var d = dsc; if (d?.Canciones == null || e.Index >= d.Canciones.Count) return;
            var c = d.Canciones[e.Index]; var g = e.Graphics; var r = e.Bounds; float K = App.K;
            bool actual = d.Trabajo == "spotify" && e.Index == d.SpI;
            using (var fondo = new SolidBrush(actual ? Tema.TC(60) : Tema.TC(8))) g.FillRectangle(fondo, r);
            var f = spFnt;
            var fl = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var fr = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var num = new Rectangle(r.X + (int)(4 * K), r.Y, (int)(30 * K), r.Height);
            TextRenderer.DrawText(g, $"{c.N,3}", f, num, Color.FromArgb(120, 120, 120), fl);
            string et; Color ec;
            switch (c.Estado)
            {
                case "cola": et = "en cola"; ec = Color.FromArgb(110, 110, 110); break;
                case "buscando": et = c.Intento >= 2 ? "buscando en YouTube..." : "buscando..."; ec = Tema.TCL(70); break;
                case "bajando": et = $"bajando {c.Pct * 100:0}%"; ec = Tema.TCL(70); break;
                case "etiquetando": et = "poniendo datos..."; ec = Tema.TCL(70); break;
                case "hecha": et = "✓ hecha"; ec = Color.FromArgb(235, 235, 235); break;
                case "ya": et = "ya estaba"; ec = Color.FromArgb(140, 140, 140); break;
                case "nada": et = "✗ no encontrada"; ec = Color.FromArgb(255, 45, 45); break;
                default: et = ""; ec = Color.FromArgb(110, 110, 110); break;
            }
            int wEst = (int)(120 * K);
            var rEst = new Rectangle(r.Right - wEst - (int)(6 * K), r.Y, wEst, r.Height);
            TextRenderer.DrawText(g, et, f, rEst, ec, fr);
            int x0 = r.X + (int)(38 * K);
            var rNom = new Rectangle(x0, r.Y, rEst.X - x0 - (int)(8 * K), r.Height);
            var col = c.Estado == "ya" || c.Estado == "cola" ? Color.FromArgb(170, 170, 170) : Color.White;
            TextRenderer.DrawText(g, $"{c.Artistas} - {c.Titulo}", f, rNom, col, fl);
        }

        // ---------- la ventana ----------
        static void InvalidarBarra() { if (dscBarra != null && !dscBarra.IsDisposed) dscBarra.Invalidate(); }
        static void ActualizarEstado()
        {
            if (vDsc == null || vDsc.IsDisposed) return;
            var d = dsc;
            HBoton.Marcar(dscBtnVideo, App.Aj.DscModo != "audio");
            HBoton.Marcar(dscBtnAudio, App.Aj.DscModo == "audio");
            // las mismas 4 casillas: en vídeo la resolución, en audio los kbps del MP3
            bool au = App.Aj.DscModo == "audio";
            for (int i = 0; i < dscBtnCal.Count; i++)
            {
                dscBtnCal[i].Text = au ? TextoKbps(Kbps[i]) : TextoCalidad(Calidades[i]);
                HBoton.Marcar(dscBtnCal[i], au ? Kbps[i] == App.Aj.DscKbps : Calidades[i] == App.Aj.DscCalidad);
            }
            dscCarpeta.Text = "  " + Util.Carpeta();
            var faltan = Faltan();
            string yt = Motor.Yt, ff = Motor.Ff, de = Motor.De;
            bool sinYt = yt == ""; d.SinYt = sinYt;
            var g = dscBtnGo;
            if (d.Trabajo == "bajar" || d.Trabajo == "spotify") g.Text = "CANCELAR";
            else if (d.Trabajo == "instalar") g.Text = "CANCELAR INSTALACIÓN";
            else if (d.Trabajo != null) g.Text = "ACTUALIZANDO...";
            else if (sinYt) g.Text = $"INSTALAR MOTOR (~{faltan.Sum(p => p.Mb)} MB)";
            else g.Text = "DESCARGAR";
            dscBtnMotor.Text = faltan.Count > 0 ? "COMPLETAR MOTOR" : "ACTUALIZAR MOTOR";
            HBoton.Marcar(dscBtnMotor, false, d.Trabajo != null);
            // línea del motor (abajo)
            var ver = "";
            if (yt != "") try { ver = " " + FileVersionInfo.GetVersionInfo(yt).FileVersion; } catch { }
            d.Motor = $"motor:  yt-dlp {(yt != "" ? "✓" + ver : "✗")}   ·   ffmpeg {(ff != "" ? "✓" : "✗")}   ·   deno {(de != "" ? "✓" : "✗")}";
            vDsc.Invalidate(); InvalidarBarra();
        }
        static string TextoCalidad(string c) => c == "1080" ? "1080p" : c == "720" ? "720p" : c == "480" ? "480p" : "MÁX";
        static readonly string[] Calidades = { "max", "1080", "720", "480" };
        // MP3: "0" = la mejor de LAME (variable, ~220-260 kbps); si no, kbps fijos
        static readonly string[] Kbps = { "0", "320", "192", "128" };
        static string TextoKbps(string k) => k == "0" ? "MEJOR" : k;
        internal static string CalidadMp3 => Kbps.Contains(App.Aj.DscKbps) && App.Aj.DscKbps != "0" ? App.Aj.DscKbps + "K" : "0";
        static void ElegirCarpeta()
        {
            using (var fb = new FolderBrowserDialog { Description = "Carpeta donde se guardan las descargas", SelectedPath = Util.Carpeta() })
            {
                if (fb.ShowDialog(vDsc) == DialogResult.OK) { App.Aj.DscCarpeta = fb.SelectedPath; App.Aj.Guardar(); Log("carpeta: " + fb.SelectedPath, "gris"); }
            }
            ActualizarEstado();
        }
        static void AbrirCarpeta()
        {
            var u = dsc.Ultimo;
            if (!string.IsNullOrEmpty(u) && (File.Exists(u) || Directory.Exists(u))) Process.Start("explorer.exe", $"/select,\"{u}\"");
            else Process.Start("explorer.exe", $"\"{Util.Carpeta()}\"");
        }
        static void Pegar()
        {
            string t; try { t = (Clipboard.GetText() ?? "").Trim(); } catch { t = ""; }
            if (Regex.IsMatch(t, @"^https?://\S+$")) { dscUrl.Text = t; Log("enlace pegado.", "gris"); } else Log("En el portapapeles no hay ningún enlace.", "rojo");
        }
        internal static void Go()
        {
            var d = dsc;
            if (d.Trabajo == "bajar" || d.Trabajo == "instalar" || d.Trabajo == "spotify") { Parar(); return; }
            if (Motor.Yt == "") Instalar(); else Descargar();
        }
        internal static void Pestana(string cual)
        {
            if (dscMarcoLog == null || dscMarcoLog.IsDisposed) return;
            bool lista = cual == "canciones";
            dscMarcoLog.Visible = !lista; dscMarcoLista.Visible = lista;
            HBoton.Marcar(dscTabLog, !lista); HBoton.Marcar(dscTabLista, lista);
            if (lista) SpRefrescarLista();
        }
        static void PonerModo(string m) { App.Aj.DscModo = m; App.Aj.Guardar(); ActualizarEstado(); }
        static void PonerCalidad(int i)
        {
            if (App.Aj.DscModo == "audio") App.Aj.DscKbps = Kbps[i]; else App.Aj.DscCalidad = Calidades[i];
            App.Aj.Guardar(); ActualizarEstado();
        }

        public static void Mostrar()
        {
            Arrancar();
            if (dsc == null) dsc = new Estado();
            if (vDsc != null && !vDsc.IsDisposed)
            {
                vDsc.Show(); VentanaHerr.AlaVista(vDsc); vDsc.Activate(); ActualizarEstado(); Glitch(400); return;
            }
            saliendo = false;
            // el acento se calcula la primera vez que se pide; el panel lo pide en su constructor, cuando App.Panel aún es null
            // (y saldría el rojo de c00lgui con cualquier skin). Recolorear lo vuelve a calcular con la skin de verdad.
            Tema.Recolorear();
            var f = new Form
            {
                Text = "c00lgui video downl0ader", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(DscW, DscH)
            };
            G.DobleBuffer(f);

            var cerrar = HBoton.Nuevo("X", DscW - 40, 10, 28, 28, () => vDsc.Hide(), 10); cerrar.ForeColor = Tema.TC(255);

            // URL: caja negra con borde del acento
            var marco = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(84, 56), Size = new Size(374, 30) };
            var dentro = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(372, 28) };
            var url = new TextBox
            {
                BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10),
                Location = new Point(7, 6), Size = new Size(360, 18), AllowDrop = true
            };
            url.DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.Text)) e.Effect = DragDropEffects.Copy; };
            url.DragDrop += (s, e) => { dscUrl.Text = (Convert.ToString(e.Data.GetData(DataFormats.Text)) ?? "").Trim(); };
            url.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Seguro(Go); } };
            dentro.Controls.Add(url); marco.Controls.Add(dentro);
            dscUrl = url;
            var pegar = HBoton.Nuevo("PEGAR", 464, 56, 80, 30, Pegar);

            // modo y calidad
            dscBtnVideo = HBoton.Nuevo("VÍDEO  MP4", 84, 96, 130, 28, () => PonerModo("video"));
            dscBtnAudio = HBoton.Nuevo("SOLO AUDIO  MP3", 220, 96, 150, 28, () => PonerModo("audio"));
            dscBtnCal = new List<Button>();
            int xc = 84;
            for (int i = 0; i < Calidades.Length; i++)
            {
                int ii = i;
                dscBtnCal.Add(HBoton.Nuevo(TextoCalidad(Calidades[i]), xc, 132, 64, 28, () => PonerCalidad(ii))); xc += 70;
            }

            // carpeta
            var car = new Label
            {
                AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.F, ForeColor = Color.FromArgb(200, 200, 200),
                BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Consolas", 9), Location = new Point(84, 168), Size = new Size(282, 28), UseMnemonic = false
            };
            dscCarpeta = car;
            var bCar = HBoton.Nuevo("CAMBIAR", 372, 168, 84, 28, ElegirCarpeta);
            var bAbr = HBoton.Nuevo("ABRIR", 462, 168, 82, 28, AbrirCarpeta);

            // el botón grande
            dscBtnGo = HBoton.Nuevo("DESCARGAR", 16, 208, 528, 44, Go, 14);
            dscBtnGo.Font = G.Fnt("Arial Black", 14);

            // barra de progreso (dibujada)
            var barra = new PictureBox { BackColor = Tema.F, Location = new Point(16, 262), Size = new Size(528, 62) };
            barra.Paint += (s, e) => { try { PintarBarra(e.Graphics); } catch (Exception ex) { App.Log("Dsc barra", ex); } };
            dscBarra = barra;

            // pestañas: CONSOLA (lo que va pasando) y CANCIONES (la lista de Spotify)
            dscTabLog = HBoton.Nuevo("CONSOLA", 16, 330, 96, 22, () => Pestana("consola"), 8);
            dscTabLista = HBoton.Nuevo("CANCIONES", 116, 330, 110, 22, () => Pestana("canciones"), 8);
            var mlog = new System.Windows.Forms.Panel { BackColor = Tema.TC(120), Location = new Point(16, 356), Size = new Size(528, 158) };
            var rt = new RichTextBox
            {
                ReadOnly = true, BorderStyle = BorderStyle.None, DetectUrls = false, BackColor = Tema.TC(8), ForeColor = Color.FromArgb(235, 235, 235),
                Font = G.Fnt("Consolas", 8.5), ScrollBars = RichTextBoxScrollBars.Vertical, TabStop = false, Location = new Point(1, 1), Size = new Size(526, 156)
            };
            mlog.Controls.Add(rt); dscLog = rt; dscMarcoLog = mlog;
            var mlis = new System.Windows.Forms.Panel { BackColor = Tema.TC(120), Visible = false, Location = new Point(16, 356), Size = new Size(528, 158) };
            var lb = new ListBox
            {
                DrawMode = DrawMode.OwnerDrawFixed, BorderStyle = BorderStyle.None, IntegralHeight = false, BackColor = Tema.TC(8), TabStop = false,
                Location = new Point(1, 1), Size = new Size(526, 156)
            };
            lb.DrawItem += (s, e) => { try { SpPintarItem(e); } catch (Exception ex) { App.Log("Sp item", ex); } };
            mlis.Controls.Add(lb); spLista = lb; dscMarcoLista = mlis;
            spFnt = G.Fnt("Consolas", 8.5);

            dscBtnMotor = HBoton.Nuevo("ACTUALIZAR MOTOR", 394, 528, 150, 26, Actualizar, 8);

            var todos = new List<Control> { cerrar, marco, pegar, dscBtnVideo, dscBtnAudio };
            todos.AddRange(dscBtnCal);
            todos.AddRange(new Control[] { car, bCar, bAbr, dscBtnGo, barra, dscTabLog, dscTabLista, mlog, mlis, dscBtnMotor });
            f.Controls.AddRange(todos.ToArray());

            // dibujo de la ventana: borde, título con glitch y etiquetas
            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("Dsc ventana", ex); } };
            // se arrastra desde cualquier hueco de la ventana
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { vDsc.Left += e.X - arrastre.Value.X; vDsc.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) vDsc.Hide(); };
            // cerrar = esconder: la descarga sigue y al volver a abrirla se ve cómo va
            // (salvo al cerrar el panel: entonces CerrarTodo la cierra de verdad)
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; vDsc.Hide(); } };
            f.Disposed += (s, e) => { if (vDsc == f) vDsc = null; };

            G.Escalar(f);
            lb.ItemHeight = (int)(18 * App.K);   // Escalar no cambia el alto de las filas
            // al lado del panel, donde quepa
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else
            {
                var wa = Screen.PrimaryScreen.WorkingArea;
                f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2);
            }
            vDsc = f;
            Herramientas.Registrar(f);
            Pestana("consola");
            if (dsc.Canciones != null) SpRefrescarLista();
            f.Show();

            Log("c00lgui video downl0ader v1", "rojo");
            Log("team c00lkidd join today!", "oscuro");
            ActualizarEstado();
            Log(dsc.Motor, "gris");
            var faltan = Faltan();
            if (faltan.Count > 0)
            {
                var boton = dsc.SinYt ? "INSTALAR MOTOR" : "COMPLETAR MOTOR";
                Log($"Falta parte del motor ({string.Join(", ", faltan.Select(x => x.Nombre))}). Pulsa {boton}: se descarga de GitHub (~{faltan.Sum(x => x.Mb)} MB) y se comprueba su huella.");
            }
            else Log("Pega un enlace de YouTube (vídeo o playlist), de Spotify (playlist, álbum o canción) o de otra web y dale a DESCARGAR.");
            // si hay un enlace copiado, se pone solo
            try { var t = (Clipboard.GetText() ?? "").Trim(); if (Regex.IsMatch(t, @"^https?://\S+$")) { url.Text = t; Log("enlace del portapapeles puesto.", "gris"); } } catch { }
            Glitch(600);
        }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("descargador", ex); } }

        // al cerrar el panel: para lo que haya en marcha y cierra la ventana de verdad (Dsc-Cerrar-Todo)
        public static void CerrarTodo()
        {
            try { Parar(); } catch { }
            timer.Stop();
            if (vDsc != null && !vDsc.IsDisposed)
            {
                saliendo = true;
                try { vDsc.Close(); vDsc.Dispose(); } catch { }
            }
            vDsc = null;
        }

        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var rojo = Tema.TC(255);
            Tema.Marco(g, DscW, DscH);
            using (var pen = new Pen(rojo, 2)) g.DrawRectangle(pen, 1, 1, DscW - 2, DscH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, DscW - 12, 46); g.DrawLine(pen, 12, 522, DscW - 12, 522); }
            // título: el nombre del personaje con glitch (letras que cambian y capas desplazadas)
            var d = dsc;
            var nombre = "Descargar vídeos"; var txt = nombre; int dx = 0;
            if (d != null && App.Ahora - d.GlitchHasta < 0)
            {
                var ch = txt.ToCharArray(); const string raras = "#@$%01!?/\\";
                for (int i = 0; i < ch.Length; i++) if (App.Rnd.Next(4) == 0) ch[i] = raras[App.Rnd.Next(raras.Length)];
                txt = new string(ch); dx = App.Rnd.Next(-3, 4);
            }
            var (ft, ty) = Tema.FuenteNombre(g, nombre, DscW - 190);
            using (var sombra = new SolidBrush(Tema.TC(90)))
            using (var br = new SolidBrush(rojo))
            using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140)))
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold))
            using (var gris = new SolidBrush(Color.FromArgb(110, 110, 110)))
            using (var fp = G.FntP("Arial", 7.5))
            {
                g.DrawString(txt, ft, Tema.PincelSombra(sombra), 14 + 2 + dx, ty + 2);
                g.DrawString(txt, ft, Tema.PincelNombre(br), 14 + dx, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                // etiquetas de cada fila
                foreach (var (t, y) in new[] { ("URL >", 63), ("MODO", 102), ("CALIDAD", 138), ("CARPETA", 174) }) g.DrawString(t, fe, br, 14, y);
                var nota = App.Aj.DscModo == "audio" ? "YouTube da ~130-160 kbps" : "MÁX puede ser 4K (pesa más)";
                g.DrawString(nota, fp, gris, 368, 139);
                if (d != null) g.DrawString(d.Motor ?? "", fp, gris, 14, 533);
            }
        }
        static void PintarBarra(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var d = dsc; if (d == null) return;
            const int w = 528;
            // procesando = ya está todo bajado y ffmpeg une o convierte (no hay porcentaje)
            bool ultima = d.Audio || !d.ConFf || d.Parte >= 2;
            bool procesando = d.Trabajo == "bajar" && d.Pct >= 1.0 && string.IsNullOrEmpty(d.Archivo) && d.Got >= 0 && ultima;
            string estado = "LISTO";
            switch (d.Trabajo)
            {
                case "instalar":
                {
                    var que = d.Paso == "sumas" ? "PIDIENDO HUELLA" : d.Paso == "bajar" ? "DESCARGANDO" : d.Paso == "huella" ? "COMPROBANDO HUELLA" : d.Paso == "zip" ? "DESCOMPRIMIENDO" : "";
                    estado = $"INSTALANDO MOTOR  {d.IPieza}/{d.NPiezas}  ·  {d.Pz?.Nombre.ToUpper()}  ·  {que}";
                    break;
                }
                case "bajar":
                    if (procesando) estado = d.Audio ? "CONVIRTIENDO A MP3..." : d.ConFf ? "UNIENDO VÍDEO Y AUDIO..." : "TERMINANDO...";
                    else if (d.Got < 0) estado = "CONECTANDO...";
                    else
                    {
                        var pieza = d.Audio ? "AUDIO" : d.ConFf ? new[] { "VÍDEO", "AUDIO" }[Math.Max(0, Math.Min(1, d.Parte - 1))] : "VÍDEO";
                        estado = "DESCARGANDO " + pieza;
                    }
                    break;
                case "actualizar": estado = "ACTUALIZANDO MOTOR..."; break;
                case "spotify":
                {
                    int n = d.Canciones?.Count ?? 0;
                    var que = d.SpPaso == "lista" ? "LEYENDO LA LISTA..." : d.SpPaso == "bajar" ? (d.Got < 0 ? "BUSCANDO" : "BAJANDO") : d.SpPaso == "etiquetar" ? "PONIENDO DATOS" : "SIGUIENTE...";
                    estado = n > 0 ? $"SPOTIFY  ·  CANCIÓN {Math.Min(d.SpI + 1, n)}/{n}  ·  {que}" : "SPOTIFY  ·  " + que;
                    break;
                }
                default:
                    estado = d.Fase == "listo" ? "COMPLETADO" : d.Fase == "error" ? "ERROR" : d.Fase == "cancelado" ? "CANCELADO" : d.SinYt ? "MOTOR NO INSTALADO" : "LISTO";
                    break;
            }
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold))
            using (var rojo = new SolidBrush(Tema.TC(255)))
            using (var fb = G.FntP("Arial Black", 10))
            using (var fp = G.FntP("Consolas", 8.5))
            using (var gris = new SolidBrush(Color.FromArgb(200, 200, 200)))
            {
                g.DrawString(estado, fe, rojo, 0, 0);
                // la barra
                const int y = 18, h = 22;
                g.FillRectangle(Brushes.Black, 0, y, w, h);
                double pct = Math.Max(0.0, Math.Min(1.0, d.Pct));
                bool ocupada = (d.Trabajo == "bajar" || d.Trabajo == "actualizar") && (d.Got < 0 || procesando);
                if (d.Trabajo == "spotify")
                {
                    // la barra es la lista entera: canciones hechas + lo que lleva la actual
                    int n = d.Canciones?.Count ?? 0;
                    double act = d.SpPaso == "bajar" && d.Got >= 0 ? Math.Min(1.0, d.Pct) : d.SpPaso == "etiquetar" ? 1.0 : 0.0;
                    pct = n > 0 ? Math.Min(1.0, (d.SpI + act) / n) : 0.0;
                    ocupada = d.SpPaso == "lista";
                }
                if (ocupada && !App.Aj.Epilepsia)
                {
                    // sin porcentaje (conectando, uniendo, convirtiendo): rayas que avanzan despacio
                    g.SetClip(new RectangleF(0, y, w, h));
                    float desp = (float)((App.Ahora & int.MaxValue) / 40 % 24);
                    using (var raya = new SolidBrush(Tema.TC(120)))
                        for (int x = -24; x < w + 24; x += 24)
                            g.FillPolygon(raya, new[] { new PointF(x + desp, y), new PointF(x + desp + 12, y), new PointF(x + desp + 12 - h, y + h), new PointF(x + desp - h, y + h) });
                    g.ResetClip();
                }
                else if (pct > 0)
                {
                    float ancho = (float)(w * pct);
                    using (var deg = new LinearGradientBrush(new RectangleF(0, y, Math.Max(1f, ancho), h), Tema.TC(110), Tema.TCL(20), LinearGradientMode.Horizontal))
                        g.FillRectangle(deg, 0f, y, ancho, h);
                }
                using (var pen = new Pen(Tema.TC(255), 1)) g.DrawRectangle(pen, 0, y, w - 1, h);
                // porcentaje en el centro
                var tp = d.Trabajo != null && !ocupada ? $"{pct * 100:0}%" : d.Fase == "listo" && d.Trabajo == null ? "100%" : "";
                if (tp != "")
                {
                    var sz = g.MeasureString(tp, fb);
                    g.DrawString(tp, fb, Brushes.Black, (w - sz.Width) / 2 + 1, y + (h - sz.Height) / 2 + 1);
                    g.DrawString(tp, fb, Brushes.White, (w - sz.Width) / 2, y + (h - sz.Height) / 2);
                }
                // debajo: título a la izquierda, velocidad / tiempo / tamaño a la derecha
                var datos = new List<string>();
                if (d.Trabajo != null && d.Vel > 0) datos.Add(Util.Tam(d.Vel) + "/s");
                if (d.Trabajo != null && d.Eta >= 0) datos.Add("faltan " + Util.Reloj(d.Eta));
                if (d.Tot > 0) datos.Add($"{Util.Tam(Math.Max(0, d.Got))} / {Util.Tam(d.Tot)}");
                var der = string.Join("  ·  ", datos);
                float wd = der.Length > 0 ? g.MeasureString(der, fp).Width : 0;
                g.DrawString(der, fp, gris, w - wd, y + h + 4);
                var abajo = d.Titulo ?? ""; Brush colAbajo = Brushes.White;
                if (d.Trabajo == null && d.Fase == "error" && d.Error != null) { abajo = d.Error; colAbajo = rojo; }
                if (abajo.Length > 0)
                    using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(abajo, fp, colAbajo, new RectangleF(0, y + h + 4, Math.Max(40, w - wd - 14), 16), fmt);
            }
        }
    }
}
