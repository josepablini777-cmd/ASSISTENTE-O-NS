// EXTENSIONES: lo que el panel baja de internet (Ajustes > Descargas). Aquí está todo menos la ventana (Panel\Descargas.cs).
//   motor   = yt-dlp + ffmpeg + deno (lo instala Descargador)      torrent = aria2 (Aria2)       7zip = 7-Zip (Siete)
//   fondo / voz = las dos IA (las instala Taller); comparten el Python de herramientas\ia, que se borra con la última.
// Regla de oro: "¿está?" se pregunta SIEMPRE a la herramienta que lo usa (Motor.*, Taller.KitListo, Aria2.Hay, Siete.Exe). Antes esta
// ventana miraba por su cuenta solo en herramientas\ y decía "falta" de cosas que funcionaban porque ya estaban en el PC.
// Se instala de una en una (cola). Cada programa se prueba de verdad (Revisar): si está pero no arranca, cuenta como que falta y se repara.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public class Extension
    {
        public string Clave, Nombre, Para, Error = "";
        public long Bytes = -1;                      // lo que ocupa en herramientas\ (-1 = sin medir)
        public bool EsIa => Clave == "fondo" || Clave == "voz";
    }

    public static class Extensiones
    {
        public static readonly Extension[] Todas =
        {
            new Extension { Clave = "motor", Nombre = "Motor de vídeos", Para = "Para bajar vídeos, y para Música, Taller y Editor." },
            new Extension { Clave = "torrent", Nombre = "Motor de torrents", Para = "Para bajar torrents." },
            new Extension { Clave = "7zip", Nombre = "Compresor (7-Zip)", Para = "Para el Taller: crear ZIP / 7Z y EXTRAER." },
            new Extension { Clave = "fondo", Nombre = "IA: quitar fondos", Para = "Para el Taller: quita el fondo de las fotos." },
            new Extension { Clave = "voz", Nombre = "IA: separar voces", Para = "Para el Editor: SIN VOZ y SOLO VOZ." },
            new Extension { Clave = "subs", Nombre = "IA: subtítulos", Para = "Para el Editor: escribe solo lo que se dice." },
            new Extension { Clave = "charla", Nombre = "IA: hablar", Para = "Para hablar con los personajes (botón Hablar)." },
            new Extension { Clave = "luces", Nombre = "Luces de más marcas", Para = "Luces LED: teclados, ratones y cascos (OpenRGB)." },
            new Extension { Clave = "traducir", Nombre = "Traductor de pantalla", Para = "Traduce los juegos al español (el de Firefox). Trae el inglés." },
        };
        public static Extension De(string clave) => Todas.First(e => e.Clave == clave);
        /// algo ha cambiado (para repintar) / un mensaje para el usuario
        public static event Action Cambio;
        public static event Action<string> Mensaje;
        static void Cambia() { try { Cambio?.Invoke(); } catch (Exception ex) { App.Log("extensiones", ex); } }
        static void Di(string t) { try { Mensaje?.Invoke(t); } catch (Exception ex) { App.Log("extensiones", ex); } }

        static string IaDir => Path.Combine(Motor.Dir, "ia");
        static string FfDir => Path.Combine(Motor.Dir, "ffmpeg");

        // ================= qué hay =================
        public static bool Lista(Extension e) => e.Clave == "motor" ? Descargador.LoQueFalta.Length == 0 : e.Clave == "torrent" ? Aria2.Hay : e.Clave == "7zip" ? Siete.Exe != "" : e.Clave == "subs" ? Subs.Lista : e.Clave == "charla" ? Cerebro.Lista : e.Clave == "luces" ? LucesMotor.Hay : e.Clave == "traducir" ? TraductorMotor.Lista("en") : Taller.KitListo(e.Clave);
        /// hay algo suyo en herramientas\ (se puede borrar)
        public static bool Propia(Extension e) =>
            e.Clave == "motor" ? File.Exists(Motor.YtPropio) || File.Exists(Motor.DePropio) || Directory.Exists(FfDir)
            : e.Clave == "torrent" ? Directory.Exists(Aria2.Dir) : e.Clave == "7zip" ? Directory.Exists(Siete.Dir) : e.Clave == "subs" ? Subs.HayAlgo : e.Clave == "charla" ? Cerebro.HayAlgo : e.Clave == "luces" ? LucesMotor.HayAlgo : e.Clave == "traducir" ? TraductorMotor.HayAlgo
            : File.Exists(Path.Combine(IaDir, e.Clave + ".ok")) || Taller.KitModelos(e.Clave).Any(m => File.Exists(Path.Combine(IaDir, "modelos", m)) || File.Exists(Path.Combine(IaDir, "modelos", m + ".part")));
        static bool EsPropio(string ruta) => ruta.StartsWith(Motor.Dir, StringComparison.OrdinalIgnoreCase);
        /// lo que usa del PC en vez de lo del panel ("yt-dlp", "ffmpeg"...)
        public static string[] DelPc(Extension e)
        {
            if (e.Clave == "7zip") return Siete.DelSistema ? new[] { "7-Zip" } : new string[0];
            if (e.Clave != "motor") return new string[0];
            return new[] { ("yt-dlp", Motor.Yt), ("ffmpeg", Motor.Ff), ("deno", Motor.De) }.Where(x => x.Item2 != "" && !EsPropio(x.Item2)).Select(x => x.Item1).ToArray();
        }
        /// está, pero no arranca (o le falta un trozo)
        public static bool Danada(Extension e) =>
            e.Clave == "motor" ? new[] { Motor.YtPropio, Motor.FfPropio, Motor.DePropio }.Any(p => Motor.Roto(p) && File.Exists(p))
            : e.Clave == "torrent" ? Motor.Roto(Aria2.Exe) && File.Exists(Aria2.Exe)
            : e.EsIa && File.Exists(Path.Combine(IaDir, e.Clave + ".ok")) && !Lista(e);
        public static int Mb(Extension e) => e.Clave == "motor" ? (Lista(e) ? 153 : Descargador.MbQueFaltan) : e.Clave == "torrent" ? 3 : e.Clave == "7zip" ? Siete.Mb : e.Clave == "subs" ? Subs.Mb(Subs.Modelos[0]) : e.Clave == "charla" ? Cerebro.Mb : e.Clave == "luces" ? LucesMotor.Mb : e.Clave == "traducir" ? TraductorMotor.Mb("en") : Taller.KitMb(e.Clave);
        /// carpeta de la IA sin ninguna IA dentro (una instalación cancelada): ocupa y no sirve
        public static bool HayRestosIa => Directory.Exists(IaDir) && !Todas.Any(e => e.EsIa && (Propia(e) || EnCurso(e) || cola.Contains(e.Clave)));

        // ================= instalar (una cosa detrás de otra) =================
        static readonly List<string> cola = new List<string>();
        static string lanzada; static bool cancelada, actualizando;
        static Timer reloj;
        public static bool EnCola(Extension e) => cola.Contains(e.Clave);
        public static bool Trabajando => lanzada != null || cola.Count > 0;
        public static bool EnCurso(Extension e) =>
            e.Clave == "motor" ? Descargador.Instalando || Descargador.Actualizando : e.Clave == "torrent" ? Aria2.Instalando : e.Clave == "7zip" ? Siete.Instalando : e.Clave == "subs" ? Subs.Instalando : e.Clave == "charla" ? Cerebro.Instalando : e.Clave == "luces" ? LucesMotor.Instalando : e.Clave == "traducir" ? TraductorMotor.Instalando != ""
            : Taller.InstalandoKit == e.Clave || e.Clave == "voz" && EdiIa.Instalando;
        /// 0..1, o -1 si no se sabe
        public static double Avance(Extension e) => e.Clave == "motor" ? (Descargador.Actualizando ? -1 : Descargador.Avance) : e.Clave == "subs" ? Subs.Pct : e.Clave == "charla" ? Cerebro.Pct : e.Clave == "luces" ? LucesMotor.Pct : e.Clave == "traducir" ? TraductorMotor.Pct : e.EsIa && Taller.InstalandoKit == e.Clave ? Taller.AvanceKit : -1;
        public static string Detalle(Extension e)
        {
            string d = e.Clave == "motor" ? Descargador.Detalle : e.Clave == "subs" ? Subs.Detalle : e.Clave == "charla" ? Cerebro.Detalle : e.Clave == "luces" ? LucesMotor.Detalle : e.Clave == "traducir" ? TraductorMotor.Detalle : e.EsIa ? (Taller.InstalandoKit == e.Clave ? Taller.DetalleKit : "La está instalando el Editor...") : "";
            if (d == "") d = "Bajando...";
            return char.ToUpper(d[0]) + d.Substring(1);
        }
        public static bool SePuedeCancelar(Extension e) => EnCola(e) || e.Clave == "motor" && Descargador.Instalando || e.Clave == "subs" && Subs.Instalando || e.Clave == "charla" && Cerebro.Instalando || e.Clave == "luces" && LucesMotor.Instalando || e.Clave == "traducir" && TraductorMotor.Instalando != "" || e.EsIa && Taller.InstalandoKit == e.Clave;
        /// por qué no se puede empezar ahora mismo (null = se puede)
        public static string Espera(Extension e)
        {
            if (e.Clave == "motor") return Descargador.EstaOcupado ? "el Descargador está trabajando" : null;
            if (e.EsIa) return Taller.Trabajando ? "el Taller está trabajando" : EdiIa.Instalando ? "el Editor está instalando la IA" : null;
            return null;
        }
        /// por qué no se puede borrar ahora mismo (null = se puede)
        public static string EnUso(Extension e)
        {
            if (EnCurso(e) || EnCola(e)) return "se está instalando";
            if (e.Clave == "charla") return Cerebro.Pensando ? "te está contestando" : null;
            if (e.Clave == "luces" || e.Clave == "traducir") return null;   // al borrar se para
            if (e.Clave == "torrent") return null;   // al borrar se para aria2 (guarda lo que va a medias)
            if (Taller.Trabajando) return "el Taller está trabajando";
            if (e.Clave == "7zip") return null;
            if (EditorNuevo.Trabajando || Editor.E != null && Editor.E.Trabajo != null) return "el Editor está trabajando";
            if (e.Clave == "subs") return null;
            if (e.EsIa) return Todas.Any(x => x.EsIa && EnCurso(x)) ? "se está instalando la otra IA" : null;
            return Descargador.EstaOcupado ? "el Descargador está trabajando" : Musica.Sonando ? "Música está sonando" : null;
        }

        /// versión de pruebas: las herramientas son las de la c00lgui de siempre. Aquí se usan, pero no se cambian
        const string AvisoPrestadas = "Esta es la versión de pruebas: usa las herramientas de tu c00lgui de siempre. Cámbialo desde la normal.";
        static bool Prestadas { get { if (Lab.Herramientas == null) return false; Di(AvisoPrestadas); return true; } }
        public static void Instalar(Extension e)
        {
            if (EnCurso(e) || EnCola(e) || Lista(e)) { Cambia(); return; }
            e.Error = ""; cola.Add(e.Clave); Arrancar(); Tick();
        }
        public static void InstalarTodo() { if (Prestadas) return; foreach (var e in Todas) if (e.Clave != "charla" && e.Clave != "luces" && e.Clave != "traducir" && !Lista(e) && !EnCurso(e) && !EnCola(e)) { e.Error = ""; cola.Add(e.Clave); } Arrancar(); Tick(); }
        /// el yt-dlp nuevo (YouTube cambia a menudo y el viejo deja de bajar)
        public static void Actualizar(Extension e)
        {
            if (e.Clave != "motor" || lanzada != null || Descargador.EstaOcupado) { Di("Ahora no: " + (Espera(e) ?? "se está instalando otra cosa") + "."); return; }
            e.Error = ""; PararSondas(); lanzada = e.Clave; actualizando = true; cancelada = false;
            Descargador.ActualizarMotor(); Arrancar(); Cambia();
        }
        public static void Cancelar(Extension e)
        {
            if (cola.Remove(e.Clave)) { Di(e.Nombre + ": quitado de la cola."); Cambia(); return; }
            if (!SePuedeCancelar(e)) return;
            cancelada = true;
            if (e.Clave == "motor") Descargador.CancelarInstalacion(); else if (e.Clave == "subs") Subs.Cancelar(); else if (e.Clave == "charla") Cerebro.Cancelar(); else if (e.Clave == "luces") LucesMotor.Cancelar(); else if (e.Clave == "traducir") TraductorMotor.Cancelar(); else Taller.CancelarKit();
            Tick();
        }
        static void Arrancar()
        {
            if (reloj == null) { reloj = new Timer { Interval = 400 }; reloj.Tick += (s, e) => { try { Tick(); } catch (Exception ex) { App.Log("extensiones", ex); } }; }
            reloj.Start();
        }
        static void Tick()
        {
            if (lanzada != null && !EnCurso(De(lanzada))) { var e = De(lanzada); lanzada = null; Acabada(e); }
            if (lanzada == null)
            {
                var sig = cola.Select(De).FirstOrDefault(x => Espera(x) == null);
                if (sig != null) { cola.Remove(sig.Clave); Lanzar(sig); }
                else if (cola.Count == 0) reloj?.Stop();
            }
            Cambia();
        }
        static void Lanzar(Extension e)
        {
            if (Lista(e)) return;
            // sin sitio en el disco, la instalación se rompía a medias: se mira antes (al descomprimir ocupa unas 3 veces más)
            try
            {
                Directory.CreateDirectory(Motor.Dir);
                long libre = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Motor.Dir))).AvailableFreeSpace, hace = (e.Clave == "charla" ? Mb(e) + 1024L : Mb(e) * 3L + 100) << 20;
                if (libre < hace) { e.Error = $"No hay sitio en el disco: quedan {Util.Tam(libre)} y hacen falta unos {Util.Tam(hace)}."; return; }
            }
            catch (IOException ex) { e.Error = Red.Explicar(ex); return; }
            catch (UnauthorizedAccessException ex) { e.Error = Red.Explicar(ex); return; }
            catch (ArgumentException) { }   // carpeta de red: no se sabe el espacio
            PararSondas(); cancelada = false; actualizando = false; lanzada = e.Clave;
            if (e.Clave == "motor") Descargador.InstalarMotor(false);
            else if (e.Clave == "torrent") { _ = Aria2.Instalar(null); }
            else if (e.Clave == "7zip") Siete.Instalar(null, null);
            else if (e.Clave == "subs") { _ = Subs.Instalar("buena"); }
            else if (e.Clave == "charla") { _ = Cerebro.Instalar(); }
            else if (e.Clave == "luces") { _ = LucesMotor.Instalar(); }
            else if (e.Clave == "traducir") { _ = TraductorMotor.Instalar("en"); }
            else Taller.InstalarKit(e.Clave, false);
            Arrancar();
        }
        static void Acabada(Extension e)
        {
            string mal = e.Clave == "motor" ? Descargador.UltimoError : e.Clave == "torrent" ? Aria2.UltimoError : e.Clave == "7zip" ? Siete.UltimoError : e.Clave == "subs" ? Subs.UltimoError : e.Clave == "charla" ? Cerebro.UltimoError : e.Clave == "luces" ? LucesMotor.UltimoError : e.Clave == "traducir" ? TraductorMotor.UltimoError : Taller.UltimoErrorKit;
            if (cancelada) { e.Error = ""; Di(e.Nombre + ": cancelado."); }
            else if (mal == "" && Lista(e)) { e.Error = ""; if (e.Clave == "traducir") Traductor.PonerTecla(true); Di(actualizando ? "yt-dlp está al día." : e.Nombre + ": listo, ya se puede usar."); if (!actualizando && Mensaje == null) Gratis.Avisar(e.Nombre + ": instalado."); }
            else e.Error = mal == "" ? "No se ha terminado de instalar. Prueba otra vez." : char.ToUpper(mal[0]) + mal.Substring(1);
            cancelada = actualizando = false;
            Medir(); Revisar();
        }

        // ================= borrar =================
        /// null = borrado; si no, por qué no
        public static string Borrar(Extension e)
        {
            var uso = EnUso(e); if (uso != null) return $"Ahora no se puede borrar: {uso}.";
            PararSondas(); e.Error = "";
            var fallos = new List<string>();
            if (e.Clave == "motor") { Fuera(Motor.YtPropio, fallos); Fuera(FfDir, fallos); Fuera(Motor.DePropio, fallos); }
            else if (e.Clave == "torrent") { Aria2.Parar(); Fuera(Aria2.Dir, fallos); }
            else if (e.Clave == "7zip") Fuera(Siete.Dir, fallos);
            else if (e.Clave == "subs") Fuera(Subs.Dir, fallos);
            else if (e.Clave == "charla") { Cerebro.Parar(); Fuera(Cerebro.Dir, fallos); }
            else if (e.Clave == "luces") LucesMotor.Quitar(() => Fuera(LucesMotor.Dir, fallos));
            else if (e.Clave == "traducir") { Traductor.Quitar(); TraductorMotor.Cerrar(); Fuera(TraductorMotor.Dir, fallos); Traductor.PonerTecla(true); }
            else
            {
                Fuera(Path.Combine(IaDir, e.Clave + ".ok"), fallos);
                foreach (var m in Taller.KitModelos(e.Clave)) { Fuera(Path.Combine(IaDir, "modelos", m), fallos); Fuera(Path.Combine(IaDir, "modelos", m + ".part"), fallos); }
                // si ya no queda ninguna IA, fuera también su Python (la carpeta entera)
                if (!Propia(De(e.Clave == "fondo" ? "voz" : "fondo"))) Fuera(IaDir, fallos);
            }
            Medir(); Cambia();
            return fallos.Count == 0 ? null : "No se ha podido borrar todo (" + string.Join(", ", fallos.Distinct()) + "): ¿está en uso? Cierra las herramientas y prueba otra vez.";
        }
        public static string BorrarRestosIa()
        {
            if (!HayRestosIa) return null; if (Prestadas) return AvisoPrestadas;
            PararSondas(); var fallos = new List<string>(); Fuera(IaDir, fallos); Medir(); Cambia();
            return fallos.Count == 0 ? null : "No se ha podido borrar todo: ¿hay algo abierto?";
        }
        static void Fuera(string p, List<string> fallos)
        {
            try { if (File.Exists(p)) File.Delete(p); else if (Directory.Exists(p)) Carpeta(p); }
            catch (Exception ex) { fallos.Add(Path.GetFileName(p)); App.Log("borrar " + p, ex); }
        }

        // Directory.Delete(p, true) falla con el enlace que deja uv en ia\python si ya no apunta a nada, y con los archivos de solo lectura
        static void Carpeta(string p)
        {
            var d = new DirectoryInfo(p);
            if ((d.Attributes & FileAttributes.ReparsePoint) != 0) { Directory.Delete(p, false); return; }   // solo el enlace, nunca lo de dentro
            foreach (var h in d.GetDirectories()) Carpeta(h.FullName);
            foreach (var f in d.GetFiles()) { if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); }
            Directory.Delete(p, false);
        }

        // ================= cuánto ocupa (en segundo plano: el Python de la IA tiene miles de archivos) =================
        public static long BytesPython = -1, BytesTotal = -1;
        static bool midiendo, otraMedida;
        public static void Medir()
        {
            if (midiendo) { otraMedida = true; return; }
            midiendo = true; string dir = Motor.Dir, ia = IaDir;
            var modelos = Todas.Where(e => e.EsIa).ToDictionary(e => e.Clave, e => Taller.KitModelos(e.Clave));
            Task.Run(() =>
            {
                var r = new Dictionary<string, long>
                {
                    ["motor"] = Tam(Path.Combine(dir, "yt-dlp.exe")) + Tam(Path.Combine(dir, "ffmpeg")) + Tam(Path.Combine(dir, "deno.exe")),
                    ["torrent"] = Tam(Path.Combine(dir, "aria2")), ["7zip"] = Tam(Path.Combine(dir, "7zip")), ["subs"] = Tam(Path.Combine(dir, "subtitulos")), ["charla"] = Tam(Path.Combine(dir, "charla")), ["luces"] = Tam(Path.Combine(dir, "openrgb")), ["traducir"] = Tam(Path.Combine(dir, "traductor")),
                };
                foreach (var kv in modelos) r[kv.Key] = kv.Value.Sum(m => Tam(Path.Combine(ia, "modelos", m)) + Tam(Path.Combine(ia, "modelos", m + ".part")));
                r["python"] = Math.Max(0, Tam(ia) - modelos.Keys.Sum(k => r[k])); r["total"] = r.Values.Sum();
                return r;
            }).ContinueWith(t => EnPantalla(() =>
            {
                midiendo = false;
                if (!t.IsFaulted) { foreach (var e in Todas) e.Bytes = t.Result[e.Clave]; BytesPython = t.Result["python"]; BytesTotal = t.Result["total"]; }
                if (otraMedida) { otraMedida = false; Medir(); }
                Cambia();
            }));
        }
        // sin entrar en los enlaces (uv deja uno en ia\python que apunta a la carpeta de al lado: se contaba dos veces)
        static long Tam(string p)
        {
            try
            {
                if (File.Exists(p)) return new FileInfo(p).Length;
                var d = new DirectoryInfo(p); if (!d.Exists || (d.Attributes & FileAttributes.ReparsePoint) != 0) return 0;
                long s = 0; foreach (var f in d.GetFiles()) s += f.Length;
                foreach (var h in d.GetDirectories()) s += Tam(h.FullName);
                return s;
            }
            catch { return 0; }
        }
        static void EnPantalla(Action a)
        {
            var p = App.Panel; if (p == null || p.IsDisposed || !p.IsHandleCreated) return;
            try { p.BeginInvoke(new Action(() => { try { a(); } catch (Exception ex) { App.Log("extensiones", ex); } })); } catch (InvalidOperationException) { }
        }

        // ================= probar que arrancan (y su versión) =================
        /// pruebas: no arrancar nada (los archivos son de mentira)
        public static bool Probar = true;
        public static bool Revisando { get; private set; }
        static readonly Dictionary<string, string> versiones = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // ruta|fecha|tamaño -> versión
        static readonly HashSet<Process> sondas = new HashSet<Process>(); static int tanda;
        static string Huella(string ruta) { try { var f = new FileInfo(ruta); return $"{ruta}|{f.LastWriteTimeUtc.Ticks}|{f.Length}"; } catch { return ruta; } }
        static string Version(string ruta) { lock (versiones) return ruta != "" && versiones.TryGetValue(Huella(ruta), out var v) ? v : ""; }
        public static string Versiones(Extension e)
        {
            if (e.Clave == "subs") return Subs.Texto; if (e.Clave == "charla") return Cerebro.Texto; if (e.Clave == "luces") return LucesMotor.Texto; if (e.Clave == "traducir") return TraductorMotor.Texto;
            IEnumerable<(string, string)> l = e.Clave == "motor" ? new[] { ("yt-dlp", Motor.Yt), ("ffmpeg", Motor.Ff), ("deno", Motor.De) } : e.Clave == "torrent" ? new[] { ("aria2", Aria2.Hay ? Aria2.Exe : "") } : e.Clave == "7zip" ? new[] { ("7-Zip", Siete.Exe) } : new (string, string)[0];
            return string.Join("  ·  ", l.Select(x => (x.Item1, Version(x.Item2))).Where(x => x.Item2 != "").Select(x => x.Item1 + " " + x.Item2));
        }
        /// arranca cada programa un momento para ver si va. deNuevo = olvida lo que ya se sabía (botón COMPROBAR)
        public static async void Revisar(bool deNuevo = false)
        {
            if (!Probar || Revisando || Trabajando) return;
            Revisando = true; int mia = ++tanda; Cambia();
            try
            {
                if (deNuevo) { lock (versiones) versiones.Clear(); Motor.OlvidarRotos(); Taller.IaRota = false; }
                // si uno no arranca se salta y se prueba el siguiente que haya (por ejemplo, el del PC)
                foreach (var (cual, args, patron) in new (Func<string>, string, string)[]
                {
                    (() => Motor.Yt, "--version", @"^\s*(\d[\d.]+)"), (() => Motor.Ff, "-version", @"ffmpeg version n?(\d+(?:\.\d+)+|N-\d+)"), (() => Motor.De, "--version", @"deno (\d[\d.]*)"),
                    (() => Aria2.Hay ? Aria2.Exe : "", "--version", @"aria2 version (\S+)"), (() => Siete.Exe, "", @"7-Zip[^\d]*(\d+\.\d+)"),
                })
                    for (int i = 0; i < 4 && mia == tanda; i++)
                    {
                        var ruta = cual(); if (ruta == "" || Version(ruta) != "") break;
                        var (va, txt) = await Task.Run(() => Sondear(ruta, args));
                        if (mia != tanda || va == null) break;
                        if (va == true) { var m = Regex.Match(txt, patron, RegexOptions.Multiline); lock (versiones) versiones[Huella(ruta)] = m.Success ? m.Groups[1].Value : "✓"; break; }
                        App.Log("extensiones: no arranca " + ruta, new Exception(txt)); Motor.PonerRoto(ruta, true); Cambia();
                        if (cual() == ruta) break;
                    }
                if (mia == tanda && Subs.HayAlgo) await Task.Run((Action)Subs.Mirar);   // ¿el ffmpeg del PC sabe hacer subtítulos?
                var py = mia == tanda && Todas.Any(e => e.EsIa && File.Exists(Path.Combine(IaDir, e.Clave + ".ok"))) ? Taller.IaPython() : "";
                if (py != "" && Version(py) == "")
                {
                    var (va, txt) = await Task.Run(() => Sondear(py, "-c \"import onnxruntime, numpy; print('va')\""));
                    if (mia == tanda && va == true) lock (versiones) versiones[Huella(py)] = "✓";
                    if (mia == tanda && va == false) { App.Log("extensiones: la IA no arranca", new Exception(txt)); Taller.IaRota = true; }
                }
            }
            catch (Exception ex) { App.Log("extensiones: revisar", ex); }
            finally { Revisando = false; Cambia(); }
        }
        // true = arranca, false = no arranca, null = no se sabe (tarda demasiado o se ha parado a propósito)
        static (bool?, string) Sondear(string exe, string args)
        {
            Process p = null;
            try
            {
                p = new Process { StartInfo = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetTempPath() } };
                int t = tanda;
                lock (sondas) { p.Start(); sondas.Add(p); }
                var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(40000)) { try { p.Kill(); } catch { } return (null, ""); }
                if (t != tanda) return (null, "");
                return (p.ExitCode == 0, o.Result + e.Result);
            }
            catch (System.ComponentModel.Win32Exception ex) { return (false, ex.Message); }
            catch (Exception ex) { return (null, ex.Message); }
            finally { if (p != null) { lock (sondas) sondas.Remove(p); p.Dispose(); } }
        }
        // antes de borrar o instalar: que ninguna prueba tenga el archivo cogido
        static void PararSondas()
        {
            tanda++;
            lock (sondas) foreach (var p in sondas) try { if (!p.HasExited) { p.Kill(); p.WaitForExit(2000); } } catch { }
        }
        /// al cerrar el programa
        public static void CerrarTodo() { reloj?.Stop(); cola.Clear(); lanzada = null; PararSondas(); }
    }
}
