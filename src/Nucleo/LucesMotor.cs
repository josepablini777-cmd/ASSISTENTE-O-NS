// =====================================================================
//  LUCES DE MÁS MARCAS: OpenRGB metido dentro de c00lgui como extensión (clave «luces» de Descargas). Se baja de su web con huella fija a
//  herramientas\openrgb, va escondido (sin ventana), solo mientras hacen falta las luces, y Luces.OpenRgb habla con él. Es GPL: programa aparte.
//  EL CANDADO (no quitar): tal cual viene, OpenRGB busca luces en TODO, y al hacerlo escribe en la placa base (con alguna MSI, peligroso).
//   1. La primera vez se arranca con una espera de 23 días: solo apunta los nombres de lo que sabe buscar (defecto.json) y se cierra sin haber
//      mirado ningún aparato (en su código, la espera va ANTES de abrir el USB y lo demás: DetectionManager::BackgroundDetectDevices).
//   2. Cada vez que se arranca de verdad se escribe OpenRGB.json con TODO apagado menos lo que está en datos\luces_si.txt (teclados, ratones,
//      cascos y alfombrillas) y además él traía encendido. Un nombre que falte contaría como encendido: por eso se escriben todos y se comprueba (Bien).
//   3. No se sacan del .zip sus módulos .bin: son los que le dejan llegar a la RAM y a los chips de la placa.
//  Versión nueva de OpenRGB = repasar el punto 1 en su código, rehacer la lista (herramientas_port\luces_si.sh) y leerla.
//  Si la persona ya tiene su OpenRGB abierto con el servidor (6742), se usa ese y este no se abre.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Exe
{
    public static class LucesMotor
    {
        const string Url = "https://codeberg.org/OpenRGB/OpenRGB/releases/download/release_1.1/OpenRGB_1.1_Windows_64_8e16de2.zip", Sha = "63291726c6fc84eb479ef2ee752e97e1187f6ce9c49fd27eee40ded588a8172a";
        const long Tam = 22019605; public const int Mb = 21; const int Minimo = 1000;   // la 1.1 sabe buscar más de mil cosas: si salen menos, algo va mal
        public static string Dir => Path.Combine(Motor.Dir, "openrgb");
        static string Exe => Path.Combine(Dir, "OpenRGB.exe"); static string Conf => Path.Combine(Dir, "conf"); static string Defecto => Path.Combine(Dir, "defecto.json");
        static string ListaSi => Path.Combine(App.Raiz, "datos", "luces_si.txt");
        public static bool Hay => File.Exists(Exe) && File.Exists(Defecto) && File.Exists(ListaSi);
        public static bool HayAlgo => Directory.Exists(Dir);
        public static string Texto => "OpenRGB 1.1  ·  va escondido, sin ventana";
        static readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        // ---------- instalar ----------
        public static bool Instalando { get; private set; } public static double Pct { get; private set; } public static string Detalle { get; private set; } = ""; public static string UltimoError { get; private set; } = "";
        static CancellationTokenSource corta; public static void Cancelar() { try { corta?.Cancel(); } catch (ObjectDisposedException) { } }
        public static async Task<bool> Instalar()
        {
            if (Instalando) return false; Instalando = true; UltimoError = ""; Pct = 0; Detalle = "Empezando..."; var c = corta = new CancellationTokenSource();
            try
            {
                Parar(); Directory.CreateDirectory(Dir); if (!File.Exists(ListaSi)) throw new Exception("falta el archivo datos\\luces_si.txt de c00lgui.");
                var zip = Path.Combine(Dir, "openrgb.zip");
                await Subs.Bajar(Url, zip, Tam, Sha, l => { Pct = 0.9 * l / Tam; Detalle = $"Bajando: {Util.Tam(l)} de {Util.Tam(Tam)}"; }, c.Token); Detalle = "Preparándolo...";
                await Task.Run(() =>
                {
                    var raiz = Path.GetFullPath(Dir) + "\\"; if (File.Exists(Defecto)) File.Delete(Defecto);
                    using (var z = ZipFile.OpenRead(zip)) foreach (var e in z.Entries)
                        {
                            int i = e.FullName.IndexOf('/'); if (e.Name == "" || i < 0 || e.Name.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) continue;
                            var a = Path.GetFullPath(Path.Combine(Dir, e.FullName.Substring(i + 1))); if (!a.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) continue;
                            c.Token.ThrowIfCancellationRequested(); Directory.CreateDirectory(Path.GetDirectoryName(a)); e.ExtractToFile(a, true);
                        }
                    File.Delete(zip); Pct = 0.95; Apuntar(c.Token);
                });
                Pct = 1; intentos = 0; return true;
            }
            catch (Exception) when (c.IsCancellationRequested) { UltimoError = "cancelado"; return false; }
            catch (Exception ex) { App.Log("luces: instalar", ex); UltimoError = Red.Explicar(ex); return false; }
            finally { Instalando = false; corta = null; c.Dispose(); if (Hay) Luces.BuscarSiHaceFalta(); }
        }

        // ---------- el candado ----------
        static bool Diario => Environment.GetEnvironmentVariable("EXE_LUCES_DIARIO") == "1";   // pruebas: que OpenRGB apunte todo lo que mira
        /// NUNCA abras OpenRGB.exe a mano para probar: sin el candado escribe en la placa (pasó el 23/12/2026 por un script que siguió sin él). Siempre por aquí
        static Process Abrir(string conf, int puerto)
        {
            var p = new Process { StartInfo = new ProcessStartInfo(Exe, Util.Args(new[] { "--config", conf, "--noautoconnect", "--server", "--server-host", "127.0.0.1", "--server-port", puerto.ToString() }.Concat(Diario ? new[] { "--loglevel", "6" } : new string[0]).ToArray())) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Dir } };
            p.StartInfo.EnvironmentVariables["APPDATA"] = Dir;   // crea ahí una carpeta suya: que se borre con la extensión
            p.Start(); Cerebro.Job(p); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } return p;
        }
        static void Matar(Process p) { if (p == null) return; try { if (!p.HasExited) { p.Kill(); p.WaitForExit(4000); } } catch { } p.Dispose(); }
        static Dictionary<string, object> Leer(string f)
        {
            try { return ((json.DeserializeObject(File.ReadAllText(f, Encoding.UTF8)) as Dictionary<string, object>)?["Detectors"] as Dictionary<string, object>)?["detectors"] as Dictionary<string, object>; } catch { return null; }   // (a medio escribir)
        }
        static void Escribir(string f, Dictionary<string, object> nombres, int espera)
        {
            var d = new Dictionary<string, object> { ["initial_detection_delay_ms"] = espera }; if (nombres != null) d["detectors"] = nombres;
            File.WriteAllText(f, json.Serialize(new Dictionary<string, object> { ["Detectors"] = d, ["LogManager"] = new Dictionary<string, object> { ["log_file"] = Diario } }), new UTF8Encoding(false));
        }
        /// la primera vez: que apunte los nombres, sin mirar ningún aparato
        static void Apuntar(CancellationToken ct)
        {
            var conf = Path.Combine(Dir, "conf0"); if (Directory.Exists(conf)) Directory.Delete(conf, true); Directory.CreateDirectory(conf); var f = Path.Combine(conf, "OpenRGB.json"); Escribir(f, null, 2000000000);
            Process p = null; Dictionary<string, object> n = null;
            try
            {
                p = Abrir(conf, Libre()); int antes = -1;
                for (int i = 0; i < 100; i++) { ct.ThrowIfCancellationRequested(); Thread.Sleep(300); if (p.HasExited) throw new Exception("OpenRGB no arranca en este PC (puede faltar el «Visual C++» de Microsoft: busca «vc_redist x64» en microsoft.com)."); n = Leer(f); int k = n?.Count ?? 0; if (k >= Minimo && k == antes) break; antes = k; }
            }
            finally { Matar(p); }
            if (n == null || n.Count < Minimo) throw new Exception("OpenRGB no ha dicho qué sabe buscar: por seguridad no se usa.");
            File.WriteAllText(Defecto, json.Serialize(n), new UTF8Encoding(false)); try { Directory.Delete(conf, true); } catch (IOException) { }
        }
        static HashSet<string> Permitidos() => new HashSet<string>(File.ReadAllLines(ListaSi).Select(x => x.Trim()).Where(x => x != ""));
        /// OpenRGB.json con todo apagado menos lo permitido. Devuelve cuántos quedan encendidos; si algo no cuadra, lanza y no se abre
        internal static int Cerrojo(string f)
        {
            var n = json.DeserializeObject(File.ReadAllText(Defecto, Encoding.UTF8)) as Dictionary<string, object>; var si = Permitidos();
            if (n == null || n.Count < Minimo || si.Count == 0) throw new Exception("luces: la lista de OpenRGB está mal");
            var r = n.ToDictionary(x => x.Key, x => (object)(x.Value is bool b && b && si.Contains(x.Key))); Escribir(f, r, 0); return Bien(f, n, si);
        }
        static int Bien(string f, Dictionary<string, object> n, HashSet<string> si)
        {
            var l = Leer(f); if (l == null || l.Count != n.Count || n.Keys.Any(k => !l.ContainsKey(k)) || l.Any(x => !(x.Value is bool b) || b && !si.Contains(x.Key))) throw new Exception("luces: el candado de OpenRGB no ha quedado bien"); return l.Count(x => (bool)x.Value);
        }

        // ---------- abrirlo y cerrarlo (lo llama el hilo de Luces) ----------
        static Process proc; static int puerto, intentos, desde; static readonly object llave = new object(); static volatile bool quieto;
        public static bool Vivo { get { try { return proc != null && !proc.HasExited; } catch { return false; } } }
        public static int Pid { get { try { return Vivo ? proc.Id : 0; } catch { return 0; } } }
        /// 0 = el nuestro no está abierto
        public static int Puerto => Vivo ? puerto : 0;
        static bool Oye(int p) { try { return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e => e.Port == p); } catch { return false; } }
        static int Libre() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); try { return ((IPEndPoint)l.LocalEndpoint).Port; } finally { l.Stop(); } }
        public static void OtraVez() => intentos = 0;
        public static bool HaceFalta => Luces.DeVerdad && !quieto && !Instalando && (intentos < 3 || unchecked(Environment.TickCount - desde) > 600000) && !Vivo && Hay && !Oye(6742);
        /// lo abre y espera a que haya mirado los aparatos (unos segundos)
        public static bool Abrir()
        {
            lock (llave)
            {
                if (!HaceFalta) return Vivo; if (unchecked(Environment.TickCount - desde) > 600000) intentos = 0; intentos++; desde = Environment.TickCount;
                try
                {
                    Matar(proc); proc = null; Directory.CreateDirectory(Conf); Cerrojo(Path.Combine(Conf, "OpenRGB.json")); puerto = Libre(); proc = Abrir(Conf, puerto);
                    for (int i = 0; i < 60 && !Oye(puerto); i++) { if (quieto || !Vivo) throw new Exception("OpenRGB se ha cerrado"); Thread.Sleep(200); }
                    if (!Oye(puerto)) throw new Exception("OpenRGB no contesta"); return true;
                }
                catch (Exception ex) { if (!quieto) App.Log("luces motor", ex); Matar(proc); proc = null; return false; }
            }
        }
        public static void Parar() { quieto = true; try { lock (llave) { Matar(proc); proc = null; } } finally { quieto = false; } }
        /// para borrarlo: que el hilo de Luces no lo vuelva a abrir mientras tanto
        public static void Quitar(Action borrar) { quieto = true; try { lock (llave) { Matar(proc); proc = null; borrar(); } } finally { quieto = false; } }
    }
}
