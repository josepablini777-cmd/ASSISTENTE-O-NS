// TORRENTS, el motor: aria2 (https://github.com/aria2/aria2, GPL-2.0), un programa de descargas pequeño y muy rápido.
// Se baja la primera vez de su GitHub oficial (versión fija 1.37.0, con su huella SHA-256: la misma que publica Scoop)
// a herramientas\aria2. c00lgui lo arranca escondido y le habla por JSON-RPC en 127.0.0.1 (puerto libre + clave al azar).
// Solo baja: la lista (qué hay, qué se ha elegido, qué ha acabado) la lleva TorrentLista.cs.
// --stop-with-process: si c00lgui se cierra de golpe, aria2 se cierra solo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Exe
{
    public static class Aria2
    {
        public const string Version = "1.37.0";
        const string Url = "https://github.com/aria2/aria2/releases/download/release-1.37.0/aria2-1.37.0-win-64bit-build1.zip";
        const string Sha = "67d015301eef0b612191212d564c5bb0a14b5b9c4796b76454276a4d28d9b288";
        public static string Dir => Path.Combine(Motor.Dir, "aria2");
        public static string Exe => Path.Combine(Dir, "aria2c.exe");
        public static bool Hay => File.Exists(Exe) && !Motor.Roto(Exe);
        /// sesión, DHT...: fuera de la carpeta del programa (en pruebas, EXE_TOR_DATOS)
        public static string Datos => Environment.GetEnvironmentVariable("EXE_TOR_DATOS") is string d && d.Length > 0 ? d
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "torrent");


        // trackers públicos que se añaden a cada torrent: más gente con la que conectar = baja más rápido
        static readonly string[] Trackers =
        {
            "udp://tracker.opentrackr.org:1337/announce", "udp://open.demonii.com:1337/announce", "udp://open.stealth.si:80/announce",
            "udp://tracker.torrent.eu.org:451/announce", "udp://exodus.desync.com:6969/announce", "udp://tracker.openbittorrent.com:6969/announce",
            "udp://explodie.org:6969/announce", "udp://tracker.dler.org:6969/announce", "https://tracker.tamersunion.org:443/announce",
        };

        /// pruebas: EXE_TOR_LOCAL=1 = no habla con nadie de internet
        static bool Local => Environment.GetEnvironmentVariable("EXE_TOR_LOCAL") == "1";
        /// se ponen en cada torrent menos en los PRIVADOS (los de webs con cuenta, que solo admiten su propio tracker)
        public static string Publicos => Local ? "" : string.Join(",", Trackers);

        public static bool Instalando { get; private set; }
        public static string UltimoError { get; private set; } = "";
        /// baja aria2 a herramientas\aria2. estado = textos para enseñar; fin(true) si ha ido bien
        public static async Task<bool> Instalar(Action<string> estado)
        {
            if (Instalando) return false;
            Instalando = true; UltimoError = "";
            try
            {
                Directory.CreateDirectory(Dir);
                estado?.Invoke("bajando el motor de torrents (aria2, 2,4 MB) de GitHub...");
                byte[] zip = await Red.Bajar(Url, Sha);
                using (var ms = new MemoryStream(zip))
                using (var z = new ZipArchive(ms))
                    foreach (var e in z.Entries)
                    {
                        var n = e.Name;
                        if (n == "aria2c.exe" || n == "COPYING" || n == "LICENSE.OpenSSL") e.ExtractToFile(Path.Combine(Dir, n), true);
                    }
                Motor.PonerRoto(Exe, false);
                bool ok = Hay; if (!ok) UltimoError = "No se ha podido sacar aria2c.exe del zip (¿el antivirus?).";
                estado?.Invoke(ok ? "motor de torrents listo ✓" : "no se pudo sacar aria2c.exe del zip");
                return ok;
            }
            catch (Exception ex) { App.Log("aria2 instalar", ex); UltimoError = "No se ha podido bajar: " + Red.Explicar(ex); estado?.Invoke("no se pudo bajar el motor: " + Red.Explicar(ex)); return false; }
            finally { Instalando = false; }
        }

        // ---------- el proceso ----------
        static Process proc;
        static int puerto;
        static string clave;
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) }, lento = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };   // lento = añadir y parar: hay que esperar la respuesta
        static readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public static bool Vivo { get { try { return proc != null && !proc.HasExited; } catch { return false; } } }
        public static int Pid { get { try { return Vivo ? proc.Id : 0; } catch { return 0; } } }
        static Task cierre; public static Task Apagar() => cierre = Task.Run(() => Parar());
        public static string Problema = "";

        /// arranca aria2 (si no lo está ya). Las opciones de compartir y límite van con los ajustes de ahora.
        public static bool Arrancar()
        {
            var ci = cierre; if (ci != null && !ci.IsCompleted) ci.Wait(10000);   // se estaba cerrando por no hacer nada
            if (Vivo) return true;
            if (!Hay) { Problema = "falta el motor de torrents"; return false; }
            try
            {
                Directory.CreateDirectory(Datos);
                var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); puerto = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
                clave = Guid.NewGuid().ToString("N");

                var a = new List<string>
                {
                    "--enable-rpc=true", "--rpc-listen-all=false", "--rpc-listen-port=" + puerto, "--rpc-secret=" + clave,
                    "--stop-with-process=" + Process.GetCurrentProcess().Id,
                    "--dir=" + Carpeta(),
                    "--rpc-max-request-size=64M", "--rpc-save-upload-metadata=false", "--auto-save-interval=15",   // de serie rechaza los .torrent de más de 2 MB
                    "--continue=true", "--max-concurrent-downloads=50", "--file-allocation=none", "--disk-cache=64M",
                    "--enable-dht=true", "--enable-dht6=true", "--dht-file-path=" + Path.Combine(Datos, "dht.dat"), "--dht-file-path6=" + Path.Combine(Datos, "dht6.dat"),
                    "--bt-enable-lpd=true", "--enable-peer-exchange=true", "--bt-max-peers=0", "--bt-request-peer-speed-limit=50M",
                    "--bt-save-metadata=false", "--follow-torrent=mem",
                    "--seed-ratio=0.0", "--seed-time=" + Math.Max(0, App.Aj.TorCompartir),
                    "--max-overall-download-limit=" + (App.Aj.TorLimite > 0 ? App.Aj.TorLimite + "K" : "0"),
                    "--max-overall-upload-limit=" + (App.Aj.TorSubida > 0 ? App.Aj.TorSubida + "K" : "0"),
                    "--console-log-level=error", "--summary-interval=0", "--quiet=true", "--auto-file-renaming=true",
                };
                if (Local) { a.RemoveAll(x => x.StartsWith("--enable-dht") || x.StartsWith("--bt-enable-lpd") || x.StartsWith("--enable-peer")); a.AddRange(new[] { "--enable-dht=false", "--enable-dht6=false", "--bt-enable-lpd=false", "--enable-peer-exchange=false" }); }
                // compartir "siempre": sin seed-time (con seed-ratio 0 = hasta que lo quites)
                if (App.Aj.TorCompartir < 0) a.RemoveAll(x => x.StartsWith("--seed-time="));
                var psi = new ProcessStartInfo(Exe, Util.Args(a)) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Dir };
                proc = Process.Start(psi);
                Problema = "";
                return true;
            }
            catch (Exception ex) { Problema = "no arranca el motor: " + ex.Message; App.Log("aria2 arrancar", ex); return false; }
        }
        /// guarda lo que va a medias y cierra aria2
        public static void Parar()
        {
            if (!Vivo) { proc = null; return; }
            try
            {
                var t = Task.Run(async () => { try { await Rpc("forceShutdown"); } catch { } });
                t.Wait(3000);
                if (!proc.WaitForExit(6000)) proc.Kill();
            }
            catch (Exception ex) { App.Log("aria2 parar", ex); try { proc.Kill(); } catch { } }
            proc = null;
        }
        /// cambiar compartir / límites con aria2 en marcha
        public static async Task Opciones()
        {
            if (!Vivo) return;
            var o = new Dictionary<string, object>
            {
                ["max-overall-download-limit"] = App.Aj.TorLimite > 0 ? App.Aj.TorLimite + "K" : "0",
                ["max-overall-upload-limit"] = App.Aj.TorSubida > 0 ? App.Aj.TorSubida + "K" : "0",
                ["seed-time"] = SeedTime,
            };
            try { await Rpc("changeGlobalOption", o); } catch (Exception ex) { App.Log("aria2 opciones", ex); }
            // y a lo que ya está bajando o compartiendo
            try
            {
                foreach (var f in TorrentLista.Fichas.Where(x => x.Gid != null).ToList())
                    try { await Rpc("changeOption", f.Gid, new Dictionary<string, object> { ["seed-time"] = SeedTime }); } catch (InvalidOperationException) { }
            }
            catch (Exception ex) { App.Log("aria2 opciones compartir", ex); }
        }
        /// minutos compartiendo al acabar ("siempre" = muchísimos)
        public static string SeedTime => App.Aj.TorCompartir < 0 ? "99999999" : Math.Max(0, App.Aj.TorCompartir).ToString();
        public static string Carpeta()
        {
            var c = App.Aj.TorCarpeta;
            if (!string.IsNullOrEmpty(c) && Directory.Exists(c)) return c;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        // ---------- JSON-RPC ----------
        public static async Task<object> Rpc(string metodo, params object[] args)
        {
            var p = new List<object> { "token:" + clave }; p.AddRange(args);
            var cuerpo = json.Serialize(new Dictionary<string, object> { ["jsonrpc"] = "2.0", ["id"] = "c", ["method"] = "aria2." + metodo, ["params"] = p });
            Exception ultimo = null; int pu = puerto;   // el de esta clave: si se reinicia a medias, no se mezclan
            for (int i = 0; i < 25; i++)   // recién arrancado tarda un poco en escuchar
            {
                try
                {
                    using (var r = await (metodo.StartsWith("tell") || metodo.StartsWith("get") ? http : lento).PostAsync($"http://127.0.0.1:{pu}/jsonrpc", new StringContent(cuerpo, Encoding.UTF8, "application/json")))
                    {
                        var txt = await r.Content.ReadAsStringAsync();
                        var d = json.Deserialize<Dictionary<string, object>>(txt);
                        if (d.TryGetValue("error", out var err) && err is Dictionary<string, object> ed) throw new InvalidOperationException(ed.TryGetValue("message", out var m) ? m?.ToString() : "error de aria2");
                        return d.TryGetValue("result", out var res) ? res : null;
                    }
                }
                catch (HttpRequestException ex) { ultimo = ex; if (!Vivo || pu != puerto) break; await Task.Delay(200); }
            }
            throw ultimo ?? new InvalidOperationException("el motor no contesta");
        }

        public static bool EsMagnet(string s) => (s ?? "").Trim().StartsWith("magnet:?", StringComparison.OrdinalIgnoreCase);
        public static bool EsTorrent(string s) => (s ?? "").Trim().Trim('"').EndsWith(".torrent", StringComparison.OrdinalIgnoreCase);
        /// una respuesta con varias filas
        public static List<Dictionary<string, object>> Filas(object o) => ((o as System.Collections.IEnumerable)?.Cast<object>() ?? new object[0]).OfType<Dictionary<string, object>>().ToList();
        public static async Task<string> GidDe(string hash)
        {
            var c = new[] { "gid", "infoHash" }; var l = Filas(await Rpc("tellActive", (object)c)); l.AddRange(Filas(await Rpc("tellWaiting", 0, 1000, c)));
            return l.FirstOrDefault(x => x.TryGetValue("infoHash", out var h) && h?.ToString() == hash)?["gid"]?.ToString();
        }
        /// quita una descarga del motor (los archivos se quedan) y espera a que la suelte
        public static async Task Fuera(string gid)
        {
            if (gid == null || !Vivo) return;
            try { await Rpc("forceRemove", gid); } catch (InvalidOperationException) { }   // ya estaba parada
            for (int i = 0; i < 25; i++) { try { await Rpc("removeDownloadResult", gid); return; } catch (InvalidOperationException ex) { if (ex.Message.Contains("not found")) return; await Task.Delay(120); } }
        }
    }
}
