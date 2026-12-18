// TORRENTS, el motor: aria2 (https://github.com/aria2/aria2, GPL-2.0), un programa de descargas pequeño y muy rápido.
// Se baja la primera vez de su GitHub oficial (versión fija 1.37.0, con su huella SHA-256: la misma que publica Scoop)
// a herramientas\aria2. c00lgui lo arranca escondido y le habla por JSON-RPC en 127.0.0.1 (puerto libre + clave al azar).
// Las descargas a medias se guardan en una "sesión" (%LOCALAPPDATA%\ASSISTENTE-O-NS\torrent) y siguen al volver a abrir.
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
        public static bool Hay => File.Exists(Exe);
        /// sesión, DHT...: fuera de la carpeta del programa (en pruebas, EXE_TOR_DATOS)
        public static string Datos => Environment.GetEnvironmentVariable("EXE_TOR_DATOS") is string d && d.Length > 0 ? d
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "torrent");
        static string Sesion => Path.Combine(Datos, "sesion.txt");
        public static bool HaySesion { get { try { return File.Exists(Sesion) && new FileInfo(Sesion).Length > 0; } catch { return false; } } }

        // trackers públicos que se añaden a cada torrent: más gente con la que conectar = baja más rápido
        static readonly string[] Trackers =
        {
            "udp://tracker.opentrackr.org:1337/announce", "udp://open.demonii.com:1337/announce", "udp://open.stealth.si:80/announce",
            "udp://tracker.torrent.eu.org:451/announce", "udp://exodus.desync.com:6969/announce", "udp://tracker.openbittorrent.com:6969/announce",
            "udp://explodie.org:6969/announce", "udp://tracker.dler.org:6969/announce", "https://tracker.tamersunion.org:443/announce",
        };

        public static bool Instalando { get; private set; }
        /// baja aria2 a herramientas\aria2. estado = textos para enseñar; fin(true) si ha ido bien
        public static async Task<bool> Instalar(Action<string> estado)
        {
            if (Instalando) return false;
            Instalando = true;
            try
            {
                Directory.CreateDirectory(Dir);
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                estado?.Invoke("bajando el motor de torrents (aria2, 2,4 MB) de GitHub...");
                byte[] zip;
                using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) }) zip = await http.GetByteArrayAsync(Url);
                string huella;
                using (var s = SHA256.Create()) huella = BitConverter.ToString(s.ComputeHash(zip)).Replace("-", "").ToLowerInvariant();
                if (huella != Sha) { estado?.Invoke("la huella del motor no coincide: no se instala (por seguridad)."); return false; }
                using (var ms = new MemoryStream(zip))
                using (var z = new ZipArchive(ms))
                    foreach (var e in z.Entries)
                    {
                        var n = e.Name;
                        if (n == "aria2c.exe" || n == "COPYING" || n == "LICENSE.OpenSSL") e.ExtractToFile(Path.Combine(Dir, n), true);
                    }
                bool ok = Hay;
                estado?.Invoke(ok ? "motor de torrents listo ✓" : "no se pudo sacar aria2c.exe del zip");
                return ok;
            }
            catch (Exception ex) { App.Log("aria2 instalar", ex); estado?.Invoke("no se pudo bajar el motor: " + ex.Message); return false; }
            finally { Instalando = false; }
        }

        // ---------- el proceso ----------
        static Process proc;
        static int puerto;
        static string clave;
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        static readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public static bool Vivo { get { try { return proc != null && !proc.HasExited; } catch { return false; } } }
        public static string Problema = "";

        /// arranca aria2 (si no lo está ya). Las opciones de compartir y límite van con los ajustes de ahora.
        public static bool Arrancar()
        {
            if (Vivo) return true;
            if (!Hay) { Problema = "falta el motor de torrents"; return false; }
            try
            {
                Directory.CreateDirectory(Datos);
                var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); puerto = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
                clave = Guid.NewGuid().ToString("N");
                if (!File.Exists(Sesion)) File.WriteAllText(Sesion, "");
                var a = new List<string>
                {
                    "--enable-rpc=true", "--rpc-listen-all=false", "--rpc-listen-port=" + puerto, "--rpc-secret=" + clave,
                    "--stop-with-process=" + Process.GetCurrentProcess().Id,
                    "--dir=" + Carpeta(),
                    "--input-file=" + Sesion, "--save-session=" + Sesion, "--save-session-interval=20", "--force-save=false",
                    "--continue=true", "--max-concurrent-downloads=5", "--file-allocation=none", "--disk-cache=64M",
                    "--enable-dht=true", "--enable-dht6=true", "--dht-file-path=" + Path.Combine(Datos, "dht.dat"), "--dht-file-path6=" + Path.Combine(Datos, "dht6.dat"),
                    "--bt-enable-lpd=true", "--enable-peer-exchange=true", "--bt-max-peers=0", "--bt-request-peer-speed-limit=50M",
                    "--bt-tracker=" + string.Join(",", Trackers), "--bt-save-metadata=false", "--follow-torrent=mem",
                    "--seed-ratio=0.0", "--seed-time=" + Math.Max(0, App.Aj.TorCompartir),
                    "--max-overall-download-limit=" + (App.Aj.TorLimite > 0 ? App.Aj.TorLimite + "K" : "0"),
                    "--max-overall-upload-limit=" + (App.Aj.TorSubida > 0 ? App.Aj.TorSubida + "K" : "0"),
                    "--console-log-level=error", "--summary-interval=0", "--quiet=true", "--auto-file-renaming=true",
                };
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
                var t = Task.Run(async () => { try { await Rpc("saveSession"); await Rpc("shutdown"); } catch { } });
                t.Wait(3000);
                if (!proc.WaitForExit(4000)) proc.Kill();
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
                foreach (var it in await Lista())
                    if (it.Estado == "active" || it.Estado == "waiting" || it.Estado == "paused")
                        try { await Rpc("changeOption", it.Gid, new Dictionary<string, object> { ["seed-time"] = SeedTime }); } catch { }
            }
            catch (Exception ex) { App.Log("aria2 opciones compartir", ex); }
        }
        /// minutos compartiendo al acabar ("siempre" = muchísimos)
        static string SeedTime => App.Aj.TorCompartir < 0 ? "99999999" : Math.Max(0, App.Aj.TorCompartir).ToString();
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
            Exception ultimo = null;
            for (int i = 0; i < 25; i++)   // recién arrancado tarda un poco en escuchar
            {
                try
                {
                    using (var r = await http.PostAsync($"http://127.0.0.1:{puerto}/jsonrpc", new StringContent(cuerpo, Encoding.UTF8, "application/json")))
                    {
                        var txt = await r.Content.ReadAsStringAsync();
                        var d = json.Deserialize<Dictionary<string, object>>(txt);
                        if (d.TryGetValue("error", out var err) && err is Dictionary<string, object> ed) throw new InvalidOperationException(ed.TryGetValue("message", out var m) ? m?.ToString() : "error de aria2");
                        return d.TryGetValue("result", out var res) ? res : null;
                    }
                }
                catch (HttpRequestException ex) { ultimo = ex; if (!Vivo) break; await Task.Delay(200); }
            }
            throw ultimo ?? new InvalidOperationException("el motor no contesta");
        }

        /// añade un magnet, un enlace a un .torrent o la ruta de un .torrent. Devuelve el gid.
        public static async Task<string> Añadir(string que)
        {
            if (!Arrancar()) throw new InvalidOperationException(Problema);
            var o = new Dictionary<string, object> { ["dir"] = Carpeta(), ["seed-time"] = SeedTime };
            que = que.Trim().Trim('"');
            if (File.Exists(que)) return (await Rpc("addTorrent", Convert.ToBase64String(File.ReadAllBytes(que)), new object[0], o))?.ToString();
            return (await Rpc("addUri", new object[] { que }, o))?.ToString();
        }
        public static bool EsMagnet(string s) => (s ?? "").Trim().StartsWith("magnet:?", StringComparison.OrdinalIgnoreCase);
        public static bool EsTorrent(string s) => (s ?? "").Trim().Trim('"').EndsWith(".torrent", StringComparison.OrdinalIgnoreCase);

        // ---------- la lista ----------
        public class Item
        {
            public string Gid, Nombre, Estado, Error, Dir, Sigue, Info;
            public long Total, Hecho, Vel, Subida, Subido;
            public int Semillas, Conexiones, Archivos;
            public List<string> Rutas = new List<string>();   // los archivos que baja (para CANCELAR: borrar lo bajado a medias)
            public bool Semilla, SoloInfo;
            public double Parte => Total > 0 ? Math.Min(1.0, Hecho / (double)Total) : 0;
            public bool Acabado => Estado == "complete" || (Total > 0 && Hecho >= Total && !SoloInfo);
            public string Carpeta => Archivos > 1 && Nombre != null ? Path.Combine(Dir ?? "", Nombre) : Dir;
        }
        static readonly object[] Claves = { "gid", "status", "totalLength", "completedLength", "downloadSpeed", "uploadSpeed", "uploadLength", "numSeeders", "connections", "errorMessage", "dir", "files", "bittorrent", "followedBy", "seeder", "infoHash" };
        public static async Task<List<Item>> Lista()
        {
            var r = new List<Item>();
            if (!Vivo) return r;
            var todos = new List<object>();
            foreach (var t in new[] { await Rpc("tellActive", (object)Claves), await Rpc("tellWaiting", 0, 200, Claves), await Rpc("tellStopped", 0, 200, Claves) })
                if (t is object[] arr) todos.AddRange(arr); else if (t is System.Collections.ArrayList al) todos.AddRange(al.Cast<object>());
            foreach (var o in todos.OfType<Dictionary<string, object>>())
            {
                string S(string k) => o.TryGetValue(k, out var v) ? v?.ToString() : null;
                long L(string k) => long.TryParse(S(k), out var n) ? n : 0;
                var it = new Item
                {
                    Gid = S("gid"), Estado = S("status"), Error = S("errorMessage"), Dir = S("dir"),
                    Total = L("totalLength"), Hecho = L("completedLength"), Vel = L("downloadSpeed"), Subida = L("uploadSpeed"), Subido = L("uploadLength"),
                    Semillas = (int)L("numSeeders"), Conexiones = (int)L("connections"), Semilla = S("seeder") == "true",
                };
                if (o.TryGetValue("followedBy", out var fb) && fb is System.Collections.IEnumerable fe && !(fb is string)) it.Sigue = fe.Cast<object>().FirstOrDefault()?.ToString();
                if (o.TryGetValue("bittorrent", out var bt) && bt is Dictionary<string, object> btd && btd.TryGetValue("info", out var inf) && inf is Dictionary<string, object> infd && infd.TryGetValue("name", out var nm))
                    it.Nombre = nm?.ToString();
                if (o.TryGetValue("files", out var fs) && fs is System.Collections.IEnumerable fl)
                {
                    var lista = fl.Cast<object>().OfType<Dictionary<string, object>>().ToList();
                    it.Archivos = lista.Count;
                    foreach (var fd in lista) if (fd.TryGetValue("path", out var rp) && rp is string rs && rs.Length > 0 && !rs.StartsWith("[METADATA]")) it.Rutas.Add(rs.Replace('/', '\\'));
                    object pv = null; var d0 = lista.FirstOrDefault(); var p0 = d0 != null && d0.TryGetValue("path", out pv) ? pv?.ToString() : "";
                    if (string.IsNullOrEmpty(it.Nombre))
                    {
                        if (p0 != null && p0.StartsWith("[METADATA]")) { it.SoloInfo = true; it.Nombre = "magnet: buscando la información…"; }
                        else if (!string.IsNullOrEmpty(p0)) it.Nombre = Path.GetFileName(p0);
                    }
                }
                if (string.IsNullOrEmpty(it.Nombre)) it.Nombre = "(sin nombre todavía)";
                r.Add(it);
            }
            // un magnet ya resuelto (tiene "followedBy") no se enseña: se enseña el torrent de verdad
            return r.Where(i => i.Sigue == null || !r.Any(x => x.Gid == i.Sigue)).ToList();
        }
        /// CANCELAR: la para, la quita y borra lo bajado a medias (solo los archivos de esa descarga, dentro de su carpeta)
        public static async Task<int> Cancelar(Item it)
        {
            await Quitar(it);
            await Task.Delay(600);   // que aria2 suelte los archivos
            int borrados = 0;
            var baseDir = Path.GetFullPath(string.IsNullOrEmpty(it.Dir) ? Carpeta() : it.Dir).TrimEnd('\\') + "\\";
            var carpetas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in it.Rutas)
            {
                string full; try { full = Path.GetFullPath(r); } catch { continue; }
                if (!full.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)) continue;   // nunca fuera de su carpeta
                foreach (var a in new[] { full, full + ".aria2" })
                    for (int i = 0; i < 5; i++) { try { if (File.Exists(a)) { File.Delete(a); if (a == full) borrados++; } break; } catch { await Task.Delay(300); } }
                var d = Path.GetDirectoryName(full);
                while (d != null && d.Length + 1 > baseDir.Length && !string.Equals(d + "\\", baseDir, StringComparison.OrdinalIgnoreCase)) { carpetas.Add(d); d = Path.GetDirectoryName(d); }
            }
            // el .aria2 del torrent entero (varios archivos) y las carpetas que se hayan quedado vacías
            if (!string.IsNullOrEmpty(it.Nombre)) try { var c = Path.Combine(baseDir, it.Nombre + ".aria2"); if (File.Exists(c)) File.Delete(c); } catch { }
            foreach (var d in carpetas.OrderByDescending(x => x.Length)) try { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { }
            return borrados;
        }
        public static Task Pausar(string gid) => Rpc("pause", gid);
        public static Task Seguir(string gid) => Rpc("unpause", gid);
        public static async Task Quitar(Item it)
        {
            try
            {
                if (it.Estado == "active" || it.Estado == "waiting" || it.Estado == "paused") await Rpc("forceRemove", it.Gid);
            }
            catch (Exception ex) { App.Log("aria2 quitar", ex); }
            for (int i = 0; i < 10; i++) { try { await Rpc("removeDownloadResult", it.Gid); break; } catch { await Task.Delay(200); } }
            try { await Rpc("saveSession"); } catch { }
        }
    }
}
