// =====================================================================
//  McWeb: de dónde sale todo lo del Servidor de Minecraft. Siempre de su sitio oficial y comprobando la huella cuando la dan:
//    Mojang (normal), PaperMC (plugins), FabricMC, Forge y NeoForged (mods), Adoptium (Java) y Modrinth (mods, plugins y packs).
//  No hace falta ninguna cuenta ni clave. CurseForge no: pide clave; sus mods se arrastran a mano.
//  Trampas: Java 16 no tiene versión para bajar (vale el 17) · Forge 1.7.10 repite el número de Minecraft al final del nombre ·
//  NeoForge no dice para qué Minecraft es cada versión: se saca de su número (21.1.x = 1.21.1, 26.1.2.x = 26.1.2).
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Exe
{
    public static class McWeb
    {
        public class Hallado { public string Id = "", Nombre = "", Que = "", Autor = "", Foto = "", Cliente = "", Slug = ""; public int Bajadas; }
        /// un archivo de Modrinth listo para bajar
        public class Fich { public string Proyecto = "", Version = "", VersionNombre = "", Archivo = "", Url = "", Sha512 = ""; public long Tam; public List<string> Pide = new List<string>(); }

        static readonly HttpClient http = Nuevo();
        static HttpClient Nuevo() { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; System.Net.ServicePointManager.DefaultConnectionLimit = Math.Max(12, System.Net.ServicePointManager.DefaultConnectionLimit); var h = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }; h.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "c00lgui/" + EstaVersion.Num); return h; }
        static object Lee(string t) => new JavaScriptSerializer { MaxJsonLength = 60000000, RecursionLimit = 200 }.DeserializeObject(t);

        // ---------- pedir ----------
        public static async Task<string> Texto(string u, CancellationToken ct = default)
        {
            for (int vez = 1; ; vez++)
            {
                try { using (var c = CancellationTokenSource.CreateLinkedTokenSource(ct)) { c.CancelAfter(25000); using (var r = await http.GetAsync(u, c.Token)) { if (!r.IsSuccessStatusCode) throw new Exception("(" + (int)r.StatusCode + ") " + new Uri(u).Host); return await r.Content.ReadAsStringAsync(); } } }
                catch (Exception ex) when (vez < 3 && !ct.IsCancellationRequested && !Regex.IsMatch(ex.Message, @"^\(4(?!29)\d\d\)")) { }
                await Task.Delay(1200 * vez, ct);
            }
        }
        public static async Task<object> Json(string u, CancellationToken ct = default) => Lee(await Texto(u, ct));
        static async Task<Dictionary<string, object>> Dic(string u, CancellationToken ct = default) => D.Dic(await Json(u, ct)) ?? throw new Exception("la web oficial no ha contestado bien.");

        public static string Huella(string archivo, string tipo)
        {
            using (HashAlgorithm h = tipo == "sha1" ? SHA1.Create() : tipo == "sha512" ? (HashAlgorithm)SHA512.Create() : SHA256.Create()) using (var f = File.OpenRead(archivo)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }
        /// baja a destino (primero a .part). huella "" = su web no la da. va(bajado, total)
        public static async Task Archivo(string u, string destino, string tipo, string huella, Action<long, long> va, CancellationToken ct)
        {
            if (!u.StartsWith("https://")) throw new Exception("ese enlace no es seguro (no es https).");
            var tmp = destino + ".part"; Directory.CreateDirectory(Path.GetDirectoryName(destino));
            for (int vez = 1; ; vez++)
            {
                try
                {
                    using (var r = await http.GetAsync(u, HttpCompletionOption.ResponseHeadersRead, ct))
                    {
                        if (!r.IsSuccessStatusCode) throw new Exception("(" + (int)r.StatusCode + ") " + new Uri(u).Host);
                        long tot = r.Content.Headers.ContentLength ?? 0, van = 0; if (tot > 0) Cabe(destino, tot);
                        using (var s = await r.Content.ReadAsStreamAsync()) using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                        {
                            var b = new byte[81920];
                            while (true)
                            {
                                var lee = s.ReadAsync(b, 0, b.Length, ct); if (await Task.WhenAny(lee, Task.Delay(30000, ct)) != lee) { ct.ThrowIfCancellationRequested(); throw new Exception("internet no responde"); }
                                int n = await lee; if (n == 0) break; await f.WriteAsync(b, 0, n, ct); van += n; va?.Invoke(van, tot);
                            }
                        }
                        if (tot > 0 && van != tot) throw new Exception("internet se ha cortado (no responde)");
                    }
                    if (!string.IsNullOrEmpty(huella) && await Task.Run(() => Huella(tmp, tipo)) != huella.Trim().ToLowerInvariant()) throw new Exception("lo que ha llegado no es el archivo oficial (su huella no coincide). No se instala, por seguridad.");
                    if (File.Exists(destino)) File.Delete(destino); File.Move(tmp, destino); return;
                }
                catch (Exception ex)
                {
                    try { File.Delete(tmp); } catch { }
                    if (vez >= 3 || ct.IsCancellationRequested || ex is SinSitio || Regex.IsMatch(ex.Message, @"^\(4(?!29)\d\d\)")) throw;
                }
                await Task.Delay(1500 * vez, ct);
            }
        }
        public class SinSitio : Exception { public SinSitio(string t) : base(t) { } }
        /// deja siempre 1 GB libre
        public static void Cabe(string ruta, long bytes)
        {
            long libre; try { libre = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(ruta))).AvailableFreeSpace; } catch { return; }
            if (libre - bytes < 1L << 30) throw new SinSitio("no queda sitio en el disco: hacen falta " + Util.Tam(bytes) + " y conviene dejar 1 GB libre.");
        }

        // ---------- versiones ----------
        /// compara números de versión: 1.9 < 1.10 < 1.21.11 < 26.1
        public static int Comparar(string a, string b)
        {
            int[] N(string s) => Regex.Matches(s ?? "", @"\d+").Cast<Match>().Select(m => int.TryParse(m.Value, out var n) ? n : int.MaxValue).ToArray(); var x = N(a); var y = N(b);
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++) { int c = (i < x.Length ? x[i] : 0).CompareTo(i < y.Length ? y[i] : 0); if (c != 0) return c; }
            return 0;
        }
        static readonly Dictionary<string, List<string>> listas = new Dictionary<string, List<string>>(); static readonly Dictionary<string, string> fichas = new Dictionary<string, string>();   // versión -> su ficha en Mojang
        static async Task Mojang(CancellationToken ct)
        {
            if (fichas.Count > 0) return; var d = await Dic("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json", ct);
            foreach (var o in D.Arr(D.Get(d, "versions"))) { var v = D.Dic(o); if (D.Str(D.Get(v, "type")) == "release") fichas[D.Str(D.Get(v, "id"))] = D.Str(D.Get(v, "url")); }
            if (fichas.Count == 0) throw new Exception("Mojang no ha contestado bien. Prueba en un rato.");
        }
        /// las versiones de Minecraft que hay para ese tipo, de la más nueva a la más vieja
        public static async Task<List<string>> Versiones(string tipo, CancellationToken ct = default)
        {
            if (listas.TryGetValue(tipo, out var ya)) return ya; await Mojang(ct); IEnumerable<string> l;
            if (tipo == "paper") l = (D.Dic(D.Get(await Dic("https://fill.papermc.io/v3/projects/paper", ct), "versions")) ?? new Dictionary<string, object>()).Values.SelectMany(D.Lista);
            else if (tipo == "fabric") l = D.Arr(await Json("https://meta.fabricmc.net/v2/versions/game", ct)).Select(D.Dic).Where(x => D.Bool(D.Get(x, "stable"))).Select(x => D.Str(D.Get(x, "version")));
            else if (tipo == "forge") l = (await Promos(ct)).Keys.Select(k => Regex.Replace(k, "-(latest|recommended)$", "")).Where(v => Comparar(v, "1.7.10") >= 0);
            else if (tipo == "neoforge") l = (await Neos(ct)).Select(NeoMc);
            else l = fichas.Keys.Where(v => Comparar(v, "1.2.5") >= 0);   // antes no había servidor para bajar
            var r = l.Where(v => v != null && fichas.ContainsKey(v)).Distinct().ToList(); r.Sort((a, b) => Comparar(b, a)); if (r.Count == 0) throw new Exception("la web oficial no ha contestado bien. Prueba en un rato.");
            return listas[tipo] = r;
        }
        static Dictionary<string, object> promos; static async Task<Dictionary<string, object>> Promos(CancellationToken ct) => promos ??= D.Dic(D.Get(await Dic("https://files.minecraftforge.net/net/minecraftforge/forge/promotions_slim.json", ct), "promos")) ?? throw new Exception("la web de Forge no ha contestado bien.");
        static List<string> neos; static async Task<List<string>> Neos(CancellationToken ct) => neos ??= D.Lista(D.Get(await Dic("https://maven.neoforged.net/api/maven/versions/releases/net/neoforged/neoforge", ct), "versions")).Where(v => Regex.IsMatch(v, @"^\d+\.\d+\.\d+(\.\d+)?(-beta)?$") && !v.StartsWith("0.")).ToList();
        /// de qué Minecraft es una versión de NeoForge
        public static string NeoMc(string v) { var p = v.Split('-')[0].Split('.'); return int.Parse(p[0]) >= 26 ? p[0] + "." + p[1] + (p.Length > 3 && p[2] != "0" ? "." + p[2] : "") : "1." + p[0] + (p[1] != "0" ? "." + p[1] : ""); }
        /// la versión del cargador de mods que toca: la recomendada o, si no hay, la última
        public static async Task<string> Cargador(string tipo, string mc, CancellationToken ct = default)
        {
            if (tipo == "forge") { var p = await Promos(ct); return D.Str(D.Get(p, mc + "-recommended")) ?? D.Str(D.Get(p, mc + "-latest")) ?? throw new Exception("Forge no tiene versión para Minecraft " + mc + "."); }
            if (tipo == "neoforge") { var l = (await Neos(ct)).Where(v => NeoMc(v) == mc).ToList(); l.Sort(Comparar); return l.LastOrDefault(v => !v.Contains("beta")) ?? l.LastOrDefault() ?? throw new Exception("NeoForge no tiene versión para Minecraft " + mc + "."); }
            if (tipo == "fabric") { var l = D.Arr(await Json("https://meta.fabricmc.net/v2/versions/loader/" + mc, ct)).Select(x => D.Dic(D.Get(D.Dic(x), "loader"))).ToList(); return D.Str(D.Get(l.FirstOrDefault(x => D.Bool(D.Get(x, "stable"))) ?? l.FirstOrDefault(), "version")) ?? throw new Exception("Fabric no tiene versión para Minecraft " + mc + "."); }
            return "";
        }

        // ---------- bajar el servidor ----------
        static Action<long, long> Dice(Action<string> di, string que) { int ult = -1; return (a, t) => { int p = t > 0 ? (int)(a * 100 / t) : (int)(a >> 20); if (p != ult) { ult = p; di(que + (t > 0 ? " · " + p + " %" : " · " + p + " MB")); } }; }
        /// Java que pide esa versión de Minecraft
        public static async Task<int> JavaQuePide(string mc, CancellationToken ct) { await Mojang(ct); if (!fichas.TryGetValue(mc, out var u)) throw new Exception("no conozco la versión " + mc + " de Minecraft."); int n = D.Int(D.Get(D.Dic(D.Get(await Dic(u, ct), "javaVersion")), "majorVersion"), 8); return n == 16 ? 17 : n; }
        /// deja en dir lo que haga falta para arrancar. Devuelve los argumentos de java (después de la memoria)
        public static async Task<List<string>> Servidor(string tipo, string mc, string cargador, string dir, string java, Action<string> di, CancellationToken ct)
        {
            await Mojang(ct); Directory.CreateDirectory(dir); var jar = Path.Combine(dir, "server.jar");
            if (tipo == "vanilla")
            {
                var s = D.Dic(D.Get(D.Dic(D.Get(await Dic(fichas[mc], ct), "downloads")), "server")) ?? throw new Exception("Mojang no tiene servidor para la versión " + mc + ".");
                await Archivo(D.Str(D.Get(s, "url")), jar, "sha1", D.Str(D.Get(s, "sha1")), Dice(di, "Bajando el servidor de Minecraft " + mc), ct); return new List<string> { "-jar", "server.jar" };
            }
            if (tipo == "paper")
            {
                var b = await Dic("https://fill.papermc.io/v3/projects/paper/versions/" + mc + "/builds/latest", ct); var s = D.Dic(D.Get(D.Dic(D.Get(b, "downloads")), "server:default")) ?? throw new Exception("Paper no tiene servidor para la versión " + mc + ".");
                await Archivo(D.Str(D.Get(s, "url")), jar, "sha256", D.Str(D.Get(D.Dic(D.Get(s, "checksums")), "sha256")), Dice(di, "Bajando Paper " + mc), ct); return new List<string> { "-jar", "server.jar" };
            }
            if (tipo == "fabric")
            {
                var i = D.Arr(await Json("https://meta.fabricmc.net/v2/versions/installer", ct)).Select(D.Dic).ToList(); var ins = D.Str(D.Get(i.FirstOrDefault(x => D.Bool(D.Get(x, "stable"))) ?? i.FirstOrDefault(), "version"));
                await Archivo($"https://meta.fabricmc.net/v2/versions/loader/{mc}/{cargador}/{ins}/server/jar", jar, "", "", Dice(di, "Bajando Fabric"), ct); return new List<string> { "-jar", "server.jar" };   // el juego lo baja él solo al encender
            }
            // Forge y NeoForge: su instalador (tarda un par de minutos)
            var inst = Path.Combine(dir, "instalador.jar"); bool neo = tipo == "neoforge"; string bien = null; Exception mal = null;
            foreach (var n in neo ? new[] { cargador } : new[] { mc + "-" + cargador, mc + "-" + cargador + "-" + mc })
            {
                var u = neo ? $"https://maven.neoforged.net/releases/net/neoforged/neoforge/{n}/neoforge-{n}-installer.jar" : $"https://maven.minecraftforge.net/net/minecraftforge/forge/{n}/forge-{n}-installer.jar";
                try { var h = Regex.Match(await Texto(u + ".sha1", ct), "[0-9a-fA-F]{40}").Value; if (h == "") throw new Exception("la web oficial no da la huella del instalador. No se instala, por seguridad."); await Archivo(u, inst, "sha1", h, Dice(di, "Bajando " + (neo ? "NeoForge" : "Forge")), ct); bien = n; break; }
                catch (Exception ex) when (!ct.IsCancellationRequested && ex.Message.StartsWith("(404)")) { mal = ex; }
            }
            if (bien == null) throw mal ?? new Exception("no lo encuentro en su web oficial.");
            di("Instalando " + (neo ? "NeoForge" : "Forge") + "… (tarda un par de minutos)"); var ult = "";
            var psi = new System.Diagnostics.ProcessStartInfo(java, "-Djava.awt.headless=true -jar instalador.jar --installServer") { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using (var p = new System.Diagnostics.Process { StartInfo = psi })
            {
                p.OutputDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) ult = e.Data; }; p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) ult = e.Data; };
                p.Start(); Cerebro.Job(p); p.BeginOutputReadLine(); p.BeginErrorReadLine(); try { p.PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch { }
                for (int i = 0; !p.HasExited; i++) { if (ct.IsCancellationRequested || i > 15 * 60 * 2) { try { p.Kill(); } catch { } ct.ThrowIfCancellationRequested(); throw new Exception("el instalador no acaba (15 minutos)."); } await Task.Delay(500); }
                if (p.ExitCode != 0) throw new Exception("el instalador de " + (neo ? "NeoForge" : "Forge") + " ha fallado: " + ult);
            }
            try { File.Delete(inst); File.Delete(Path.Combine(dir, "instalador.jar.log")); } catch { }
            return Arranque(dir) ?? throw new Exception("el instalador ha acabado, pero no encuentro qué arrancar.");
        }
        /// lo que dejan los instaladores de Forge y NeoForge: win_args.txt (los modernos) o un .jar (los viejos)
        public static List<string> Arranque(string dir)
        {
            var lib = Path.Combine(dir, "libraries"); var w = Directory.Exists(lib) ? Directory.GetFiles(lib, "win_args.txt", SearchOption.AllDirectories).FirstOrDefault() : null;
            if (w != null) return new List<string> { "@" + w.Substring(dir.TrimEnd('\\').Length + 1).Replace('\\', '/') };
            var j = Directory.GetFiles(dir, "forge-*.jar").Where(x => !x.Contains("installer")).OrderByDescending(x => x.Contains("shim")).FirstOrDefault(); return j == null ? null : new List<string> { "-jar", Path.GetFileName(j) };
        }
        /// el agujero de log4j (2021) en versiones viejas: Mojang da un archivo que lo tapa. Paper, Fabric y los Forge de ahora ya vienen arreglados
        public static async Task<List<string>> Parche(string mc, string dir, CancellationToken ct)
        {
            var l = new List<string> { "-Dlog4j2.formatMsgNoLookups=true" }; if (Comparar(mc, "1.7") < 0 || Comparar(mc, "1.17") >= 0) return l; bool v = Comparar(mc, "1.12") < 0;
            var (h, n) = v ? ("dd2b723346a8dcd48e7f4d245f6bf09e98db9696", "log4j2_17-111.xml") : ("02937d122c86ce73319ef9975b58896fc1b491d1", "log4j2_112-116.xml");
            await Archivo("https://launcher.mojang.com/v1/objects/" + h + "/" + n, Path.Combine(dir, n), "sha1", h, null, ct); l.Add("-Dlog4j.configurationFile=" + n); return l;
        }

        // ---------- Java ----------
        public static async Task<string> Java(int cual, string dir, Action<string> di, CancellationToken ct)
        {
            var d = Path.Combine(dir, cual.ToString()); var exe = Path.Combine(d, "bin", "java.exe"); if (File.Exists(exe) && File.Exists(Path.Combine(d, "listo.txt"))) return exe;
            Dictionary<string, object> pk = null; int hay = cual;
            foreach (var n in new[] { cual }.Concat(new[] { 8, 11, 17, 21, 25, 29 }.Where(x => x > cual)))
            { var a = D.Arr(await Json($"https://api.adoptium.net/v3/assets/latest/{n}/hotspot?architecture=x64&image_type=jre&os=windows&vendor=eclipse", ct)); pk = D.Dic(D.Get(D.Dic(D.Get(D.Dic(a.FirstOrDefault()), "binary")), "package")); if (pk != null) { hay = n; break; } }
            if (pk == null) throw new Exception("no encuentro el Java " + cual + " en su web oficial."); var zip = Path.Combine(dir, "java" + cual + ".zip"); var nueva = d + ".nueva";
            await Archivo(D.Str(D.Get(pk, "link")), zip, "sha256", D.Str(D.Get(pk, "checksum")) ?? throw new Exception("la web de Java no da la huella. No se instala, por seguridad."), Dice(di, "Bajando Java " + hay + " (solo la primera vez)"), ct);
            di("Preparando Java…"); await Task.Run(() => { if (Directory.Exists(nueva)) Directory.Delete(nueva, true); Sacar(zip, nueva, n => { int i = n.IndexOf('/'); return i < 0 ? null : n.Substring(i + 1); }); File.WriteAllText(Path.Combine(nueva, "listo.txt"), "Java " + hay); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.Move(nueva, d); File.Delete(zip); });
            if (!File.Exists(exe)) throw new Exception("Java ha llegado incompleto."); return exe;
        }
        /// saca un zip sin dejar que nada se salga de la carpeta. nombre(entrada) = dónde va dentro, o null para saltarla
        public static void Sacar(string zip, string dir, Func<string, string> nombre)
        {
            Directory.CreateDirectory(dir); using (var z = ZipFile.OpenRead(zip))
            {
                Cabe(dir, z.Entries.Sum(e => e.Length));
                foreach (var e in z.Entries) { var n = nombre(e.FullName.Replace('\\', '/')); if (string.IsNullOrEmpty(n) || n.EndsWith("/")) continue; var r = Dentro(dir, n); if (r == null) continue; Directory.CreateDirectory(Path.GetDirectoryName(r)); e.ExtractToFile(r, true); }
            }
        }
        /// la ruta de n dentro de dir, o null si se sale («../../algo.exe»)
        public static string Dentro(string dir, string n)
        {
            try { if (n.IndexOf(':') >= 0) return null; var b = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; var r = Path.GetFullPath(Path.Combine(b, n.Replace('/', '\\'))); return r.StartsWith(b, StringComparison.OrdinalIgnoreCase) && r.Length > b.Length ? r : null; } catch { return null; }
        }

        // ---------- Modrinth ----------
        const string MR = "https://api.modrinth.com/v2/";
        static string Cargadores(string tipo) => tipo == "paper" ? "paper,spigot,bukkit" : tipo;
        static string L(IEnumerable<string> x) => "[" + string.Join(",", x.Select(s => "\"" + s + "\"")) + "]";
        /// que = mod | modpack. Con la caja vacía salen los más bajados
        public static async Task<List<Hallado>> Buscar(string texto, string que, string tipo, string mc, CancellationToken ct = default)
        {
            var f = new List<string> { L(new[] { "project_type:" + (que == "mod" && tipo == "paper" ? "plugin" : que) }) }; if (tipo != "") f.Add(L(Cargadores(tipo).Split(',').Select(c => "categories:" + c))); else f.Add(L(new[] { "categories:fabric", "categories:forge", "categories:neoforge" }));
            if (mc != "") f.Add(L(new[] { "versions:" + mc })); if (tipo != "paper") f.Add(L(new[] { "server_side:required", "server_side:optional" }));
            var d = await Dic(MR + "search?limit=30&index=" + (texto.Trim() == "" ? "downloads" : "relevance") + "&query=" + Uri.EscapeDataString(texto.Trim()) + "&facets=" + Uri.EscapeDataString("[" + string.Join(",", f) + "]"), ct);
            return D.Arr(D.Get(d, "hits")).Select(D.Dic).Where(x => x != null).Select(x => new Hallado { Id = D.Str(D.Get(x, "project_id")) ?? "", Slug = D.Str(D.Get(x, "slug")) ?? "", Nombre = D.Str(D.Get(x, "title")) ?? "", Que = D.Str(D.Get(x, "description")) ?? "", Autor = D.Str(D.Get(x, "author")) ?? "", Foto = D.Str(D.Get(x, "icon_url")) ?? "", Cliente = D.Str(D.Get(x, "client_side")) ?? "", Bajadas = D.Int(D.Get(x, "downloads")) }).ToList();
        }
        public static async Task<Hallado> Proyecto(string id, CancellationToken ct = default) { var x = await Dic(MR + "project/" + Uri.EscapeDataString(id), ct); return new Hallado { Id = D.Str(D.Get(x, "id")) ?? id, Slug = D.Str(D.Get(x, "slug")) ?? "", Nombre = D.Str(D.Get(x, "title")) ?? id, Que = D.Str(D.Get(x, "description")) ?? "", Cliente = D.Str(D.Get(x, "client_side")) ?? "" }; }
        /// la última versión de un mod (o de un pack) que vale para ese servidor; null = no hay
        public static async Task<Fich> Ultima(string proyecto, string tipo, string mc, CancellationToken ct = default)
        {
            var q = new List<string>(); if (tipo != "") q.Add("loaders=" + Uri.EscapeDataString(L(Cargadores(tipo).Split(',')))); if (mc != "") q.Add("game_versions=" + Uri.EscapeDataString(L(new[] { mc })));
            var l = D.Arr(await Json(MR + "project/" + Uri.EscapeDataString(proyecto) + "/version?" + string.Join("&", q), ct)).Select(D.Dic).Where(x => x != null).ToList(); return De(l.FirstOrDefault(x => D.Str(D.Get(x, "version_type")) == "release") ?? l.FirstOrDefault());
        }
        /// todas las versiones que dicen valer para ese servidor, de la más nueva a la más vieja
        public static async Task<List<Fich>> Todas(string proyecto, string tipo, string mc, CancellationToken ct = default) => D.Arr(await Json(MR + "project/" + Uri.EscapeDataString(proyecto) + "/version?loaders=" + Uri.EscapeDataString(L(Cargadores(tipo).Split(','))) + "&game_versions=" + Uri.EscapeDataString(L(new[] { mc })), ct)).Select(D.Dic).Where(x => x != null && D.Str(D.Get(x, "version_type")) == "release").Select(De).Where(x => x != null && x.Url != "").ToList();
        public static async Task<Fich> Version(string id, CancellationToken ct = default) => De(await Dic(MR + "version/" + Uri.EscapeDataString(id), ct));
        static Fich De(Dictionary<string, object> v)
        {
            if (v == null) return null; var fs = D.Arr(D.Get(v, "files")).Select(D.Dic).Where(x => x != null).ToList(); var f = fs.FirstOrDefault(x => D.Bool(D.Get(x, "primary"))) ?? fs.FirstOrDefault(); if (f == null) return null;
            return new Fich
            {
                Proyecto = D.Str(D.Get(v, "project_id")) ?? "", Version = D.Str(D.Get(v, "id")) ?? "", VersionNombre = D.Str(D.Get(v, "version_number")) ?? "", Archivo = D.Str(D.Get(f, "filename")) ?? "", Url = D.Str(D.Get(f, "url")) ?? "", Tam = (long)D.Num(D.Get(f, "size")), Sha512 = D.Str(D.Get(D.Dic(D.Get(f, "hashes")), "sha512")) ?? "",
                Pide = D.Arr(D.Get(v, "dependencies")).Select(D.Dic).Where(x => D.Str(D.Get(x, "dependency_type")) == "required").Select(x => D.Str(D.Get(x, "project_id"))).Where(x => !string.IsNullOrEmpty(x)).ToList()
            };
        }
        /// los sitios de donde puede bajar cosas un pack (los mismos que deja Modrinth)
        public static bool SitioDePack(string u) => Uri.TryCreate(u, UriKind.Absolute, out var x) && x.Scheme == "https" && new[] { "cdn.modrinth.com", "github.com", "raw.githubusercontent.com", "gitlab.com" }.Contains(x.Host);
        static readonly Dictionary<string, byte[]> fotos = new Dictionary<string, byte[]>();
        public static async Task<byte[]> Foto(string u) { if (!u.StartsWith("https://cdn.modrinth.com/")) return null; lock (fotos) if (fotos.TryGetValue(u, out var b)) return b; try { using (var c = new CancellationTokenSource(12000)) using (var r = await http.GetAsync(u, c.Token)) { var b = r.IsSuccessStatusCode && (r.Content.Headers.ContentLength ?? 0) < 3000000 ? await r.Content.ReadAsByteArrayAsync() : null; lock (fotos) fotos[u] = b; return b; } } catch { return null; } }
    }
}
