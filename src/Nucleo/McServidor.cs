// =====================================================================
//  McServidor: los servidores de Minecraft del usuario (27/12/2026). La ventana es Herramientas\Minecraft.cs; lo que se baja, McWeb.cs.
//  Cada servidor es una carpeta: %LOCALAPPDATA%\ASSISTENTE-O-NS\minecraft\servidores\<id>\ (juego = lo del servidor, copias, ficha.json).
//  Reglas:
//   - Las normas de Minecraft (EULA) las acepta LA PERSONA con su clic (Eula). Nunca se pone eula=true sin eso.
//   - Con «solo yo» y con playit el servidor solo escucha dentro del PC (127.0.0.1): Windows no pregunta nada y nadie más lo ve.
//   - Siempre online-mode: entra quien tiene el juego comprado (es lo que trae Minecraft de serie).
//   - Apagar = «stop» y esperar: guarda el mundo. Al salir de c00lgui también (CerrarTodo). Va en el Job: si c00lgui muere, no se queda suelto.
//   - Los nombres de la gente se miran (NombreBien) antes de ir a la consola: ahí todo es una orden.
//   - Una copia del mundo con gente dentro: save-off, guardar, copiar y save-on SIEMPRE.
//  En pruebas: EXE_MC_DIR (otra carpeta) y EXE_MC_LOCAL=1 (nunca escucha fuera del PC: ni avisos del cortafuegos).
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
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Exe
{
    public class McMod { public string Proyecto = "", Version = "", VersionNombre = "", Nombre = "", Archivo = "", Url = "", Sha512 = "", Cliente = ""; public long Tam; public bool Apagado, DePack; }
    /// lo que se guarda de cada servidor
    public class McFicha
    {
        public string Id = "", Nombre = "", Tipo = "vanilla", Mc = "", Cargador = "", Creado = "", Modo = "survival", Dificultad = "normal", Semilla = "", Mensaje = "", Comparte = "yo", Playit = "", Pack = "", PackEnlace = "", PackVersion = "", Usado = "";
        public string Bienvenida = "", TabArriba = "", TabAbajo = ""; public bool TabPing, TabAdmins = true; public Dictionary<string, bool> Reglas = new Dictionary<string, bool>(); public string Kit = "", Marcador = "", Anuncios = ""; public int CadaAnuncio, CopiaCada, Borde; public bool VidasTab, AvisaEntra; public List<McBoton> Botones = new List<McBoton>(); public List<string> KitDados = new List<string>(); public Dictionary<string, string> Nombres = new Dictionary<string, string>();   // TAB = lo que se ve al pulsar el tabulador
        public int Ram = 4096, Java = 21, Gente = 10, Ver = 10, ApagaSolo; public bool Pvp = true, SoloInvitados, Eula, CopiaSola = true, Volar, Hardcore, Comandos;
        public List<string> Arranca = new List<string>(), Extra = new List<string>(), Invitados = new List<string>(), Admins = new List<string>(), Echar = new List<string>(), Quitar = new List<string>(); public List<McMod> Mods = new List<McMod>();
        [ScriptIgnore] public bool Paper => Tipo == "paper"; [ScriptIgnore] public bool ConMods => Tipo == "fabric" || Tipo == "forge" || Tipo == "neoforge";
    }

    public partial class McServidor
    {
        public readonly McFicha F; public readonly string Dir; public string Juego => Path.Combine(Dir, "juego"); public string Mundo => Path.Combine(Juego, "world"); public string Copias => Path.Combine(Dir, "copias"); public string CarpetaMods => Path.Combine(Juego, F.Paper ? "plugins" : "mods");
        public string Estado = "apagado";   // apagado | encendiendo | encendido | parando
        public string Haciendo = "", Error = "", Por = "";   // Haciendo = trabajo en marcha (bajar, copiar) · Error = por qué se ha parado
        public readonly List<string> Dentro = new List<string>(), Lineas = new List<string>(); public int Puerto; public int Pid { get { try { return proc != null && !proc.HasExited ? proc.Id : 0; } catch { return 0; } } }
        public bool Vivo => Estado != "apagado"; Process proc; bool huboGente, pedido; TaskCompletionSource<bool> guardado; int arrancado; public CancellationTokenSource Corta;
        public McServidor(McFicha f, string dir) { F = f; Dir = dir; }

        // ================= la lista =================
        public static readonly List<McServidor> Todos = new List<McServidor>(); static bool cargado; public static event Action<McServidor> Cambia;
        static readonly string DirPrueba = Environment.GetEnvironmentVariable("EXE_MC_DIR") ?? ""; public static bool Prueba => DirPrueba != ""; static readonly bool Local = Environment.GetEnvironmentVariable("EXE_MC_LOCAL") == "1";
        public static string Base => Prueba ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Lab.Datos, "minecraft"); static string DirServ => Path.Combine(Base, "servidores"); public static string DirJava => Path.Combine(Base, "java");
        static JavaScriptSerializer Js => new JavaScriptSerializer { MaxJsonLength = 50000000 };
        public static void Avisa(McServidor s) { try { Cambia?.Invoke(s); } catch (Exception ex) { App.Log("minecraft cambia", ex); } }
        static void Ui(Action a) { var p = App.Panel; try { if (p != null && !p.IsDisposed && p.IsHandleCreated && p.InvokeRequired) p.BeginInvoke((Action)(() => { try { a(); } catch (Exception ex) { App.Log("minecraft", ex); } })); else a(); } catch (Exception ex) { App.Log("minecraft ui", ex); } }
        public static void Cargar()
        {
            if (cargado) return; cargado = true; if (!Directory.Exists(DirServ)) return;
            foreach (var d in Directory.GetDirectories(DirServ))
            {
                var r = Path.Combine(d, "ficha.json"); if (!File.Exists(r)) continue;   // una instalación que se quedó a medias
                try { var f = Js.Deserialize<McFicha>(File.ReadAllText(r, Encoding.UTF8)); if (f != null && f.Id == Path.GetFileName(d)) Todos.Add(new McServidor(f, d)); } catch (Exception ex) { App.Log("minecraft ficha " + Path.GetFileName(d), ex); }
            }
            Todos.Sort((a, b) => string.CompareOrdinal(b.F.Usado, a.F.Usado));
        }
        public void Guardar() { try { App.Escribir(Path.Combine(Dir, "ficha.json"), new[] { Js.Serialize(F) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("minecraft guardar", ex); } }
        void Dice(string t) => Ui(() => { Haciendo = t; Avisa(this); });

        // ================= crear =================
        static string IdDe(string nombre) { var b = Regex.Replace((nombre ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD), "[^a-z0-9]+", "-").Trim('-'); if (b == "" || Regex.IsMatch(b, "^(con|prn|aux|nul|com[0-9]|lpt[0-9])$")) b = "servidor"; if (b.Length > 30) b = b.Substring(0, 30).Trim('-'); var id = b; for (int i = 2; Directory.Exists(Path.Combine(DirServ, id)); i++) id = b + "-" + i; return id; }
        /// crea un servidor. mundo = carpeta o .zip de un mundo (o ""); pack = un .mrpack ya en el disco (o ""). Si algo falla, no queda nada a medias
        public static async Task<McServidor> Crear(McFicha f, string mundo, string pack, Action<string> di, CancellationToken ct)
        {
            Cargar(); if (!f.Eula) throw new Exception("antes hay que aceptar las normas de Minecraft."); f.Id = IdDe(f.Nombre); f.Creado = f.Usado = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); var dir = Path.Combine(DirServ, f.Id); var s = new McServidor(f, dir);
            try
            {
                Directory.CreateDirectory(s.Juego); McWeb.Cabe(dir, 500L << 20); Dictionary<string, object> ix = null;
                if (pack != "") { di("Leyendo el pack…"); ix = await Task.Run(() => LeerPack(pack)); PonDelPack(f, ix); }
                if (f.Cargador == "" && f.ConMods) { di("Mirando qué versión toca…"); f.Cargador = await McWeb.Cargador(f.Tipo, f.Mc, ct); }
                f.Java = await McWeb.JavaQuePide(f.Mc, ct); var java = await McWeb.Java(f.Java, DirJava, di, ct);
                f.Arranca = await McWeb.Servidor(f.Tipo, f.Mc, f.Cargador, s.Juego, java, di, ct); f.Extra = f.Tipo == "vanilla" || f.Tipo == "forge" && McWeb.Comparar(f.Mc, "1.12") < 0 ? await McWeb.Parche(f.Mc, s.Juego, ct) : new List<string> { "-Dlog4j2.formatMsgNoLookups=true" };
                if (ix != null) await s.MeterPack(pack, ix, di, ct);
                if (mundo != "") { di("Copiando el mundo…"); await Task.Run(() => MeterMundo(mundo, s.Mundo)); }
                File.WriteAllText(Path.Combine(s.Juego, "eula.txt"), "eula=true\r\n"); s.Propiedades(); s.Guardar(); ct.ThrowIfCancellationRequested();
                Todos.Insert(0, s); Avisa(s); return s;
            }
            catch { await Task.Run(() => Borra(dir)); throw; }
        }
        static void Borra(string d) { for (int i = 0; i < 4; i++) try { if (Directory.Exists(d)) Directory.Delete(d, true); return; } catch (Exception ex) { if (i == 3) App.Log("minecraft borrar", ex); Thread.Sleep(500); } }
        /// el mundo está donde esté level.dat (en la carpeta, o dentro de una del zip)
        public static void MeterMundo(string de, string a)
        {
            if (Directory.Exists(de))
            {
                var r = File.Exists(Path.Combine(de, "level.dat")) ? de : Directory.GetDirectories(de).FirstOrDefault(d => File.Exists(Path.Combine(d, "level.dat"))) ?? throw new Exception("en esa carpeta no hay ningún mundo de Minecraft (falta level.dat).");
                r = Path.GetFullPath(r).TrimEnd('\\'); var fs = Directory.GetFiles(r, "*", SearchOption.AllDirectories); McWeb.Cabe(a, fs.Sum(x => new FileInfo(x).Length));
                foreach (var f in fs) { var n = f.Substring(r.Length + 1); if (n == "session.lock") continue; var q = Path.Combine(a, n); Directory.CreateDirectory(Path.GetDirectoryName(q)); File.Copy(f, q, true); }
                return;
            }
            string raiz; using (var z = ZipFile.OpenRead(de)) raiz = z.Entries.Select(e => e.FullName.Replace('\\', '/')).Where(n => n == "level.dat" || n.EndsWith("/level.dat")).OrderBy(n => n.Length).FirstOrDefault() ?? throw new Exception("en ese .zip no hay ningún mundo de Minecraft (falta level.dat).");
            raiz = raiz.Substring(0, raiz.Length - 9); McWeb.Sacar(de, a, n => n.StartsWith(raiz) && !n.EndsWith("session.lock") ? n.Substring(raiz.Length) : null);
        }
        public static bool EsMundo(string r) { try { if (Directory.Exists(r)) return File.Exists(Path.Combine(r, "level.dat")) || Directory.GetDirectories(r).Any(d => File.Exists(Path.Combine(d, "level.dat"))); using (var z = ZipFile.OpenRead(r)) return z.Entries.Any(e => e.Name == "level.dat"); } catch { return false; } }
        /// borra el servidor entero (lo confirma la ventana)
        public async Task Eliminar() { if (Vivo) throw new Exception("primero apágalo."); Todos.Remove(this); Avisa(null); try { File.Delete(Path.Combine(Dir, "ficha.json")); } catch { } await Task.Run(() => Borra(Dir)); }

        // ================= packs de Modrinth (.mrpack) =================
        public static Dictionary<string, object> LeerPack(string r)
        {
            using (var z = ZipFile.OpenRead(r)) { var e = z.GetEntry("modrinth.index.json") ?? throw new Exception("eso no es un pack de Modrinth (.mrpack). Los de CurseForge no valen."); using (var l = new StreamReader(e.Open(), Encoding.UTF8)) return D.Dic(new JavaScriptSerializer { MaxJsonLength = 50000000 }.DeserializeObject(l.ReadToEnd())) ?? throw new Exception("el pack está estropeado."); }
        }
        public static void PonDelPack(McFicha f, Dictionary<string, object> ix)
        {
            var d = D.Dic(D.Get(ix, "dependencies")); f.Mc = D.Str(D.Get(d, "minecraft")) ?? throw new Exception("el pack no dice para qué Minecraft es."); f.Pack = D.Str(D.Get(ix, "name")) ?? "Pack"; f.PackVersion = D.Str(D.Get(ix, "versionId")) ?? "";
            foreach (var (k, t) in new[] { ("fabric-loader", "fabric"), ("forge", "forge"), ("neoforge", "neoforge") }) if (D.Str(D.Get(d, k)) is string v) { f.Tipo = t; f.Cargador = v; return; }
            if (D.Get(d, "quilt-loader") != null) throw new Exception("ese pack es de Quilt, y con Quilt todavía no sé."); f.Tipo = "vanilla"; f.Cargador = "";
        }
        async Task MeterPack(string r, Dictionary<string, object> ix, Action<string> di, CancellationToken ct)
        {
            var fs = D.Arr(D.Get(ix, "files")).Select(D.Dic).Where(x => x != null && D.Str(D.Get(D.Dic(D.Get(x, "env")), "server")) != "unsupported").ToList(); McWeb.Cabe(Dir, (long)fs.Sum(x => D.Num(D.Get(x, "fileSize")))); int van = 0; var cola = new SemaphoreSlim(5);
            using (var c = CancellationTokenSource.CreateLinkedTokenSource(ct)) await Task.WhenAll(fs.Select(async x =>
            {
                await cola.WaitAsync(c.Token); try
                {
                    var n = D.Str(D.Get(x, "path")) ?? ""; var q = McWeb.Dentro(Juego, n) ?? throw new Exception("el pack quiere escribir fuera de su carpeta. No lo instalo."); var u = D.Lista(D.Get(x, "downloads")).FirstOrDefault(McWeb.SitioDePack) ?? throw new Exception("el pack baja «" + Path.GetFileName(n) + "» de un sitio que no es de fiar. No lo instalo.");
                    var h = D.Str(D.Get(D.Dic(D.Get(x, "hashes")), "sha512")) ?? ""; if (h == "") throw new Exception("al pack le falta la huella de «" + Path.GetFileName(n) + "». No lo instalo, por seguridad."); await McWeb.Archivo(u, q, "sha512", h, null, c.Token);
                    if (Regex.IsMatch(n, @"^mods/[^/]+\.jar$")) { var m = Regex.Match(u, @"^https://cdn\.modrinth\.com/data/([^/]+)/versions/([^/]+)/"); lock (F.Mods) F.Mods.Add(new McMod { Proyecto = m.Groups[1].Value, Version = m.Groups[2].Value, Nombre = Path.GetFileNameWithoutExtension(n), Archivo = Path.GetFileName(n), Url = u, Sha512 = h, Tam = new FileInfo(q).Length, DePack = true, Cliente = D.Str(D.Get(D.Dic(D.Get(x, "env")), "client")) ?? "required" }); }
                    di($"Bajando el pack · {Interlocked.Increment(ref van)} de {fs.Count}");
                }
                catch { c.Cancel(); throw; }
                finally { cola.Release(); }
            }));
            await Task.Run(() => { foreach (var o in new[] { "overrides/", "server-overrides/" }) McWeb.Sacar(r, Juego, n => n.StartsWith(o) && n != o + "eula.txt" && !n.EndsWith(".bat") && !n.EndsWith(".exe") ? n.Substring(o.Length) : null); });
            F.Mods.Sort((a, b) => string.Compare(a.Nombre, b.Nombre, StringComparison.OrdinalIgnoreCase));
        }
        /// el archivo para los amigos: un .mrpack con los mods que necesitan ellos (se importa en la app de Modrinth o en Prism)
        public string PackAmigos(string carpeta)
        {
            var limpio = Regex.Replace(F.Nombre, @"[\\/:*?""<>|]+", " ").Trim(); if (limpio == "") limpio = "servidor"; var r = Path.Combine(carpeta, limpio + " (mods para entrar).mrpack"); for (int i = 2; File.Exists(r); i++) r = Path.Combine(carpeta, limpio + " (mods para entrar " + i + ").mrpack");
            var archivos = new List<object>(); var sueltos = new List<string>();
            foreach (var j in Jars().Where(x => !x.EndsWith(".disabled")))
            {
                var n = Path.GetFileName(j); var m = F.Mods.FirstOrDefault(x => x.Archivo == n); if (m != null && m.Cliente == "unsupported") continue; if (m == null || !McWeb.SitioDePack(m.Url)) { sueltos.Add(j); continue; }
                archivos.Add(new Dictionary<string, object> { ["path"] = "mods/" + n, ["hashes"] = new Dictionary<string, object> { ["sha1"] = McWeb.Huella(j, "sha1"), ["sha512"] = McWeb.Huella(j, "sha512") }, ["env"] = new Dictionary<string, object> { ["client"] = "required", ["server"] = "required" }, ["downloads"] = new[] { m.Url }, ["fileSize"] = new FileInfo(j).Length });
            }
            var dep = new Dictionary<string, object> { ["minecraft"] = F.Mc }; if (F.ConMods) dep[F.Tipo == "fabric" ? "fabric-loader" : F.Tipo] = F.Cargador;
            using (var fs = new FileStream(r, FileMode.CreateNew)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(z.CreateEntry("modrinth.index.json").Open(), new UTF8Encoding(false))) w.Write(Js.Serialize(new Dictionary<string, object> { ["formatVersion"] = 1, ["game"] = "minecraft", ["versionId"] = DateTime.Now.ToString("yyyy.MM.dd"), ["name"] = F.Nombre, ["files"] = archivos, ["dependencies"] = dep }));
                foreach (var j in sueltos) z.CreateEntryFromFile(j, "overrides/mods/" + Path.GetFileName(j));
            }
            return r;
        }

        // ================= mods =================
        public IEnumerable<string> Jars() => Directory.Exists(CarpetaMods) ? Directory.GetFiles(CarpetaMods).Where(x => x.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase)).OrderBy(x => Path.GetFileName(x), StringComparer.OrdinalIgnoreCase) : Enumerable.Empty<string>();
        /// lo que hay de verdad en la carpeta, con lo que se sabe de cada uno
        public List<McMod> Puestos() => Jars().Select(j => { var n = Path.GetFileName(j); bool ap = n.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase); if (ap) n = n.Substring(0, n.Length - 9); var m = F.Mods.FirstOrDefault(x => x.Archivo == n) ?? new McMod { Nombre = Path.GetFileNameWithoutExtension(n), Archivo = n }; m.Apagado = ap; m.Tam = new FileInfo(j).Length; return m; }).OrderBy(m => m.Nombre, StringComparer.OrdinalIgnoreCase).ToList();
        string Jar(McMod m) => Path.Combine(CarpetaMods, m.Archivo + (m.Apagado ? ".disabled" : ""));
        public bool Tiene(string proyecto) => proyecto != "" && F.Mods.Any(m => m.Proyecto == proyecto && (File.Exists(Path.Combine(CarpetaMods, m.Archivo)) || File.Exists(Path.Combine(CarpetaMods, m.Archivo + ".disabled"))));
        /// pone un mod y los que le hacen falta. Devuelve los nombres de lo que ha puesto
        public async Task<List<string>> Poner(McWeb.Hallado h, CancellationToken ct = default)
        {
            var puestos = new List<string>(); var vistos = new HashSet<string>(); var cola = new Queue<(string id, McWeb.Hallado h, string por)>(); cola.Enqueue((h.Id, h, "")); var bajar = new List<(McWeb.Hallado, McWeb.Fich)>();
            try
            {
            while (cola.Count > 0)
            {
                var (id, p, por) = cola.Dequeue(); if (!vistos.Add(id) || Tiene(id)) continue; if (vistos.Count > 60) throw new Exception("ese mod necesita demasiadas cosas."); Dice("Mirando qué necesita " + h.Nombre + "…");
                p ??= await McWeb.Proyecto(id, ct); var f = await McWeb.Ultima(id, F.Tipo, F.Mc, ct); if (f == null || f.Url == "") throw new Exception(por == "" ? $"{p.Nombre} no tiene versión para {Minecraft.NombreTipo(F.Tipo)} {F.Mc}." : $"{h.Nombre} necesita {p.Nombre}, y no tiene versión para {Minecraft.NombreTipo(F.Tipo)} {F.Mc}.");
                bajar.Add((p, f)); foreach (var q in f.Pide) cola.Enqueue((q, null, p.Nombre));
            }
            foreach (var (p, f) in Enumerable.Reverse(bajar)) { await Baja(p.Id, p.Nombre, p.Cliente, f, ct); puestos.Add(p.Nombre); }
            Guardar(); return puestos;
            }
            finally { Dice(""); }   // si se queda puesto, el servidor no se deja encender
        }
        async Task Baja(string id, string nombre, string cliente, McWeb.Fich f, CancellationToken ct)
        {
            var q = McWeb.Dentro(CarpetaMods, f.Archivo); if (q == null || Path.GetDirectoryName(q) != Path.GetFullPath(CarpetaMods) || !q.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) throw new Exception("el archivo de " + nombre + " no es un mod.");
            if (f.Sha512 == "" || !McWeb.SitioDePack(f.Url)) throw new Exception(nombre + " no trae huella para comprobarlo. No lo pongo, por seguridad.");
            await McWeb.Archivo(f.Url, q, "sha512", f.Sha512, (a, t) => { if (t > 2 << 20 && a % (1 << 20) < 81920) Dice($"Bajando {nombre} · {a * 100 / t} %"); }, ct);
            F.Mods.RemoveAll(m => m.Archivo == f.Archivo || m.Proyecto == id); F.Mods.Add(new McMod { Proyecto = id, Version = f.Version, VersionNombre = f.VersionNombre, Nombre = nombre, Archivo = f.Archivo, Url = f.Url, Sha512 = f.Sha512, Cliente = cliente, Tam = f.Tam });
        }
        /// los que ha arrastrado la persona (copia: su archivo se queda donde estaba)
        public int PonerArchivos(IEnumerable<string> rutas) { int n = 0; Directory.CreateDirectory(CarpetaMods); foreach (var r in rutas.Where(x => x.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) && File.Exists(x))) { File.Copy(r, Path.Combine(CarpetaMods, Path.GetFileName(r)), true); F.Mods.RemoveAll(m => m.Archivo == Path.GetFileName(r)); n++; } Guardar(); return n; }
        public void QuitarMod(McMod m) { File.Delete(Jar(m)); F.Mods.RemoveAll(x => x.Archivo == m.Archivo); Guardar(); }
        public void ApagarMod(McMod m) { var a = Jar(m); m.Apagado = !m.Apagado; File.Move(a, Jar(m)); Guardar(); }
        /// pone al día los de Modrinth. Los del pack no: un pack va con sus versiones justas
        public async Task<int> PonerAlDia(CancellationToken ct = default)
        {
            int n = 0; var l = Puestos().Where(m => m.Proyecto != "" && !m.DePack && !m.Apagado).ToList(); int i = 0;
            try { foreach (var m in l) { Dice($"Mirando {++i} de {l.Count}…"); var f = await McWeb.Ultima(m.Proyecto, F.Tipo, F.Mc, ct); if (f == null || f.Version == m.Version) continue; var viejo = Jar(m); await Baja(m.Proyecto, m.Nombre, m.Cliente, f, ct); if (f.Archivo != m.Archivo) File.Delete(viejo); n++; }
            Guardar(); return n; }
            finally { Dice(""); }
        }

        // ================= server.properties =================
        static string Escapa(string t) { var s = new StringBuilder(); foreach (var c in t ?? "") s.Append(c == '\\' ? "\\\\" : c == '\r' || c == '\n' ? " " : c < 32 || c > 126 ? "\\u" + ((int)c).ToString("x4") : c.ToString()); return s.ToString(); }
        /// escribe lo que se elige en c00lgui; lo demás del archivo no se toca
        public void Propiedades()
        {
            var r = Path.Combine(Juego, "server.properties"); var l = File.Exists(r) ? File.ReadAllLines(r, Encoding.UTF8).ToList() : new List<string>(); bool vieja = McWeb.Comparar(F.Mc, "1.14") < 0;
            void P(string k, string v) { int i = l.FindIndex(x => x.StartsWith(k + "=")); if (i >= 0) l[i] = k + "=" + v; else l.Add(k + "=" + v); }
            P("gamemode", vieja ? Math.Max(0, Array.IndexOf(new[] { "survival", "creative", "adventure" }, F.Modo)).ToString() : F.Modo); P("difficulty", vieja ? Math.Max(0, Array.IndexOf(new[] { "peaceful", "easy", "normal", "hard" }, F.Dificultad)).ToString() : F.Dificultad);
            P("level-name", "world"); P("level-seed", Escapa(F.Semilla)); P("motd", Escapa(McTexto.Parrafos(F.Mensaje == "" ? F.Nombre : F.Mensaje).Replace("\r", "").Replace("\n", "\u0001")).Replace("\\u0001", "\\n")); P("max-players", F.Gente.ToString()); P("pvp", Si(F.Pvp)); P("white-list", Si(F.SoloInvitados)); P("enforce-whitelist", Si(F.SoloInvitados)); P("allow-flight", Si(F.Volar || F.ConMods)); P("hardcore", Si(F.Hardcore)); P("enable-command-block", Si(F.Comandos)); P("view-distance", F.Ver.ToString());
            P("online-mode", "true"); P("server-port", (Puerto == 0 ? 25565 : Puerto).ToString()); P("server-ip", Fuera ? "" : "127.0.0.1"); File.WriteAllLines(r, l, new UTF8Encoding(false));
        }
        static string Si(bool b) => b ? "true" : "false";
        /// ¿lo ven otros aparatos? (con playit no hace falta: playit habla desde este mismo PC)
        public bool Fuera => !Local && (F.Comparte == "casa" || F.Comparte == "radmin");

        // ================= encender =================
        static bool Ocupado(int p) { try { return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x => x.Port == p); } catch { return false; } }
        public static double RamPc { get { var m = new MEM { l = 64 }; return GlobalMemoryStatusEx(ref m) ? m.total / 1048576.0 : 8192; } }
        public static double RamLibre { get { var m = new MEM { l = 64 }; return GlobalMemoryStatusEx(ref m) ? m.libre / 1048576.0 : 8192; } }
        [StructLayout(LayoutKind.Sequential)] struct MEM { public uint l, carga; public ulong total, libre, a, b, c, d, e; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m); [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        public async Task Encender()
        {
            if (Vivo || Haciendo != "") return; Estado = "encendiendo"; Error = ""; pedido = false; huboGente = false; otraVez = false; vacio = 0; Dentro.Clear(); Fichas.Clear(); tabDentro = TieneTab; lock (Lineas) Lineas.Clear(); Avisa(this);
            try
            {
                Corta = new CancellationTokenSource(); var java = await McWeb.Java(F.Java, DirJava, Dice, Corta.Token); Haciendo = "";
                Puerto = 25565; while (Ocupado(Puerto) && Puerto < 25600) Puerto++; await Task.Run(Propiedades); F.Usado = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); Guardar();
                if (pedido) throw new OperationCanceledException();
                var a = new List<string> { "-Xms" + Math.Min(1024, F.Ram) + "M", "-Xmx" + F.Ram + "M", "-Dfile.encoding=UTF-8", "-Dstdout.encoding=UTF-8", "-Dstderr.encoding=UTF-8", "-Dsun.stdout.encoding=UTF-8" }; a.AddRange(F.Extra); a.AddRange(F.Arranca); a.Add("nogui");
                var psi = new ProcessStartInfo(java, Util.Args(a)) { WorkingDirectory = Juego, UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
                foreach (var v in new[] { "JAVA_TOOL_OPTIONS", "_JAVA_OPTIONS", "JDK_JAVA_OPTIONS" }) psi.EnvironmentVariables.Remove(v);   // lo que tenga puesto el PC para otros Java
                var p = new Process { StartInfo = psi, EnableRaisingEvents = true }; p.OutputDataReceived += (s, e) => { if (e.Data != null) Ui(() => Linea(e.Data)); }; p.ErrorDataReceived += (s, e) => { if (e.Data != null) Ui(() => Linea(e.Data)); };
                p.Exited += (s, e) => { try { p.WaitForExit(); } catch { } int c = 0; try { c = p.ExitCode; } catch { } Ui(() => Acabado(p, c)); };
                proc = p; arrancado = App.Ahora; p.Start(); Cerebro.Job(p); p.BeginOutputReadLine(); p.BeginErrorReadLine(); Vigila(); Avisa(this);
            }
            catch (Exception ex) { Haciendo = ""; Estado = "apagado"; proc = null; if (!(ex is OperationCanceledException)) { Error = "No he podido encenderlo: " + Red.Explicar(ex); App.Log("minecraft encender", ex); } Avisa(this); }
        }
        static System.Windows.Forms.Timer despierto;
        static void Vigila() { if (despierto != null) return; despierto = new System.Windows.Forms.Timer { Interval = 45000 }; despierto.Tick += (s, e) => { if (Todos.Any(x => x.Vivo)) { SetThreadExecutionState(1); foreach (var x in Todos.ToList()) { if (!x.MiraVacio(App.Ahora)) x.MiraRato(App.Ahora); } } else { despierto.Dispose(); despierto = null; } }; despierto.Start(); }   // con el servidor en marcha, el PC no se duerme

        // ---------- lo que dice la consola ----------
        static readonly Regex Hecho = new Regex(@"\]: Done \([\d.,]+ ?s\)!"), Entra = new Regex(@"\]: (\w{1,16})(?: \(formerly known as \w+\))? joined the game$"), Sale = new Regex(@"\]: (\w{1,16}) left the game$"), Guarda = new Regex(@"\]: (?:Saved the game|Saved the world|\[?.*Saved the game\]?)$");
        void Linea(string t)
        {
            t = Regex.Replace(t, "\x1b\\[[0-9;?]*[A-Za-z]|§.", "").TrimEnd(); if (t == "" || Mira(t)) return; lock (Lineas) { Lineas.Add(t); if (Lineas.Count > 1500) Lineas.RemoveRange(0, 300); }
            Match m; if (Estado == "encendiendo" && Hecho.IsMatch(t)) { Estado = "encendido"; AlEncender(); }
            else if ((m = Entra.Match(t)).Success) { huboGente = true; if (!Dentro.Contains(m.Groups[1].Value)) { Dentro.Add(m.Groups[1].Value); HaEntrado(m.Groups[1].Value); } }
            else if ((m = Sale.Match(t)).Success) { if (Dentro.Remove(m.Groups[1].Value)) HaSalido(m.Groups[1].Value); }
            else if (guardado != null && Guarda.IsMatch(t)) guardado.TrySetResult(true);
            Avisa(this);
        }
        void AlEncender()
        {
            foreach (var n in F.Quitar) Manda("whitelist remove " + n); foreach (var n in F.Echar) Manda("deop " + n); foreach (var n in F.Invitados) Manda("whitelist add " + n); foreach (var n in F.Admins) Manda("op " + n); if (F.Quitar.Count + F.Echar.Count > 0) { F.Quitar.Clear(); F.Echar.Clear(); Guardar(); }
            if (McWeb.Comparar(F.Mc, "1.21.9") >= 0) Manda("gamerule pvp " + Si(F.Pvp));   // desde aquí ya no se elige en server.properties
            foreach (var r in F.Reglas.Keys.Where(k => Reglas.Any(q => q.id == k && McWeb.Comparar(F.Mc, q.desde) >= 0)).ToList()) Manda(OrdenRegla(r)); vacio = App.Ahora | 1; Apunta("aviso", "Servidor encendido"); AlEncenderExtras(); Minecraft.YaEsta(this);
        }
        /// una orden a la consola del servidor
        public bool Manda(string orden)
        {
            orden = Regex.Replace(orden ?? "", @"[\r\n]+", " ").Trim().TrimStart('/'); if (orden == "" || proc == null || !Vivo) return false;
            try { var b = Encoding.UTF8.GetBytes(orden + "\n"); proc.StandardInput.BaseStream.Write(b, 0, b.Length); proc.StandardInput.BaseStream.Flush(); return true; } catch (Exception ex) { App.Log("minecraft orden", ex); return false; }
        }
        public void Apagar() { if (Estado == "apagado" || Estado == "parando") return; pedido = true; Corta?.Cancel(); if (proc == null) return; Estado = "parando"; Avisa(this); if (!Manda("stop")) Forzar(); }
        /// a las malas: se pierde lo que no se haya guardado (como mucho, unos minutos)
        public void Forzar() { pedido = true; try { proc?.Kill(); } catch { } }
        public int LlevaParando => Estado == "parando" ? App.Ahora - arrancado : 0;
        async void Acabado(Process p, int codigo)
        {
            if (p != proc) return; proc = null; bool bien = pedido || codigo == 0 && Estado == "encendido", antes = Estado == "encendiendo"; Estado = "apagado"; Dentro.Clear(); guardado?.TrySetResult(false); p.Dispose();
            if (!bien) { string todo; lock (Lineas) todo = string.Join("\n", Lineas); Error = Porque(todo, antes, codigo); Minecraft.SeHaParado(this); }
            Avisa(this); if (bien && huboGente && F.CopiaSola && !saliendo) try { await Copiar(true); } catch (Exception ex) { App.Log("minecraft copia", ex); }
            if (bien && otraVez && !saliendo) { otraVez = false; await Encender(); }
        }
        /// por qué no arranca, en cristiano
        public static string Porque(string t, bool alEncender, int codigo)
        {
            bool Es(string p) => Regex.IsMatch(t, p, RegexOptions.IgnoreCase); Match m;
            if (Es("You need to agree to the EULA")) return "Falta aceptar las normas de Minecraft.";
            if (Es("FAILED TO BIND TO PORT|Address already in use")) return "Ya hay otro servidor de Minecraft abierto en este PC. Ciérralo y prueba otra vez.";
            if (Es("OutOfMemoryError|There is insufficient memory|Could not reserve enough space")) return "Se ha quedado sin memoria. Súbela en OPCIONES, o cierra otros programas.";
            if (Es("UnsupportedClassVersionError")) return "Algún mod pide un Java más nuevo: es de otra versión de Minecraft.";
            if ((m = Regex.Match(t, @"Mod '([^']+)'[^\n]*? requires [^\n]*?\bof (?:mod )?'?([^',\n(!]+)[^\n]*which is (?:missing|disabled)", RegexOptions.IgnoreCase)).Success) return "Al mod " + m.Groups[1].Value + " le falta otro: " + m.Groups[2].Value.Trim() + ". Búscalo en MODS.";
            if ((m = Regex.Match(t, @"Mod ID: '([^']+)', Requested by: '([^']+)'[^\n]*(?:Actual version: '\[MISSING\]')", RegexOptions.IgnoreCase)).Success) return "Al mod " + m.Groups[2].Value + " le falta otro: " + m.Groups[1].Value + ". Búscalo en MODS.";
            if (Es(@"net[/.]minecraft[/.]client|invalid dist DEDICATED_SERVER|environment type SERVER")) return "Hay un mod que es solo para jugar, no para servidores. Apaga el último que pusiste.";
            if (Es("Incompatible mods? (?:found|set)|Mod resolution failed|ModResolutionException|Missing or unsupported mandatory dependencies|LoadingFailedException|ModLoadingException")) return "Hay mods que no se llevan bien, o que son de otra versión. Mira la CONSOLA: dice cuáles.";
            if (Es(@"session\.lock|DirectoryLock|already locked")) return "Ese mundo ya está abierto en otro sitio.";
            if (Es("There is not enough space|espacio (?:suficiente )?en (?:el )?disco")) return "No queda sitio en el disco.";
            return alEncender ? "No ha llegado a encenderse. Si has puesto algún mod, apaga el último y prueba. En CONSOLA está todo lo que ha dicho." : "Se ha cerrado de golpe (código " + codigo + "). El mundo está guardado hasta hace unos minutos. En CONSOLA está todo lo que ha dicho.";
        }

        // ================= la gente =================
        public static bool NombreBien(string n) => Regex.IsMatch(n ?? "", "^[A-Za-z0-9_]{1,16}$");
        static void Fuera_(List<string> l, string n) => l.RemoveAll(x => x.Equals(n, StringComparison.OrdinalIgnoreCase)); static bool Esta(List<string> l, string n) => l.Any(x => x.Equals(n, StringComparison.OrdinalIgnoreCase));
        public bool EsAdmin(string n) => Esta(F.Admins, n);
        public void Invitar(string n, bool si) { if (!NombreBien(n)) return; if (si) { if (!Esta(F.Invitados, n)) F.Invitados.Add(n); Fuera_(F.Quitar, n); } else { Fuera_(F.Invitados, n); if (Estado != "encendido") F.Quitar.Add(n); } if (Estado == "encendido") Manda("whitelist " + (si ? "add " : "remove ") + n); Guardar(); Avisa(this); }
        public void Admin(string n, bool si) { if (!NombreBien(n)) return; if (si) { if (!Esta(F.Admins, n)) F.Admins.Add(n); Fuera_(F.Echar, n); } else { Fuera_(F.Admins, n); if (Estado != "encendido") F.Echar.Add(n); } if (Estado == "encendido") Manda((si ? "op " : "deop ") + n); Guardar(); if (TieneTab) try { EscribirTab(); } catch (Exception ex) { App.Log("minecraft tab", ex); } Avisa(this); }
        public void SoloInvitados(bool si) { F.SoloInvitados = si; if (Estado == "encendido") Manda("whitelist " + (si ? "on" : "off")); Guardar(); Avisa(this); }

        // ================= copias del mundo =================
        string[] Mundos() => new[] { "world", "world_nether", "world_the_end" }.Where(n => Directory.Exists(Path.Combine(Juego, n))).ToArray();
        public List<string> LasCopias() => Directory.Exists(Copias) ? Directory.GetFiles(Copias, "*.zip").OrderByDescending(File.GetLastWriteTime).ToList() : new List<string>();
        public async Task<string> Copiar(bool sola, string marca = "sola ")
        {
            if (Haciendo != "") throw new Exception("espera a que acabe lo de antes."); var ms = Mundos(); if (ms.Length == 0) throw new Exception("todavía no hay mundo: enciéndelo una vez."); Dice("Guardando una copia del mundo…"); bool quieto = false; var nom = (sola ? marca : "") + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"); var r = Path.Combine(Copias, nom + ".zip"); for (int k = 2; File.Exists(r); k++) r = Path.Combine(Copias, nom + " (" + k + ").zip");
            try
            {
                if (Estado == "encendido") { quieto = true; Manda("save-off"); guardado = new TaskCompletionSource<bool>(); Manda(McWeb.Comparar(F.Mc, "1.13") >= 0 ? "save-all flush" : "save-all"); await Task.WhenAny(guardado.Task, Task.Delay(30000)); guardado = null; }
                await Task.Run(() =>
                {
                    var fs = ms.SelectMany(n => Directory.GetFiles(Path.Combine(Juego, n), "*", SearchOption.AllDirectories)).Where(f => Path.GetFileName(f) != "session.lock").ToList(); long tam = fs.Sum(f => new FileInfo(f).Length); McWeb.Cabe(Copias, sola ? tam + (4L << 30) : tam); Directory.CreateDirectory(Copias);
                    using (var o = new FileStream(r + ".part", FileMode.Create)) using (var z = new ZipArchive(o, ZipArchiveMode.Create)) foreach (var f in fs) { var e = z.CreateEntry(f.Substring(Juego.Length + 1).Replace('\\', '/'), CompressionLevel.Fastest); try { e.LastWriteTime = File.GetLastWriteTime(f); } catch { } using (var i = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var s = e.Open()) i.CopyTo(s); }
                    File.Move(r + ".part", r); foreach (var v in LasCopias().Where(x => Path.GetFileName(x).StartsWith(marca)).Skip(sola ? 5 : int.MaxValue)) try { File.Delete(v); } catch { }   // de las que hace solo, las 5 últimas; las tuyas no se borran nunca
                });
                return r;
            }
            catch { try { File.Delete(r + ".part"); } catch { } throw; }
            finally { if (quieto) Manda("save-on"); Dice(""); }
        }
        /// vuelve a una copia. El mundo de ahora se guarda antes como otra copia
        public async Task Volver(string zip)
        {
            if (Vivo) throw new Exception("primero apágalo."); if (Mundos().Length > 0) await Copiar(false); Dice("Volviendo a la copia…"); var nueva = Path.Combine(Dir, "volviendo");
            try { await Task.Run(() => { Borra(nueva); McWeb.Sacar(zip, nueva, n => n.StartsWith("world") ? n : null); if (!File.Exists(Path.Combine(nueva, "world", "level.dat"))) throw new Exception("esa copia está estropeada. El mundo se queda como estaba."); foreach (var m in Mundos()) Borra(Path.Combine(Juego, m)); foreach (var d in Directory.GetDirectories(nueva)) Directory.Move(d, Path.Combine(Juego, Path.GetFileName(d))); }); }
            finally { await Task.Run(() => Borra(nueva)); Dice(""); }
        }

        // ================= por dónde se entra =================
        /// (en casa, por Radmin); "" = no hay
        public static (string casa, string radmin) Direcciones()
        {
            string casa = "", rad = ""; try
            {
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback))
                {
                    var p = n.GetIPProperties(); var ip = p.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString(); if (ip == null) continue;
                    if ((n.Name + n.Description).IndexOf("Radmin", StringComparison.OrdinalIgnoreCase) >= 0) rad = ip; else if (casa == "" && p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any))) casa = ip;
                }
            }
            catch (Exception ex) { App.Log("minecraft red", ex); }
            return (casa, rad);
        }
        string Con(string ip) => ip == "" ? "" : Puerto != 0 && Puerto != 25565 ? ip + ":" + Puerto : ip;
        public string Tuya => Con("localhost");
        /// la dirección para los amigos según cómo se comparte
        public string DeAmigos { get { var (c, r) = Direcciones(); return F.Comparte == "casa" ? Con(c) : F.Comparte == "radmin" ? Con(r) : F.Comparte == "playit" ? F.Playit : ""; } }

        // ================= al salir de c00lgui =================
        static bool saliendo;
        /// los apaga bien (guardan el mundo) y espera; como mucho 40 segundos
        public static void CerrarTodo()
        {
            var l = Todos.Where(s => s.Vivo).ToList(); if (l.Count == 0) return; saliendo = true; var ps = l.Select(s => s.proc).Where(p => p != null).ToList(); foreach (var s in l) { s.pedido = true; s.Corta?.Cancel(); s.Manda("stop"); }
            int t = App.Ahora; foreach (var p in ps) try { p.WaitForExit(Math.Max(100, 40000 - (App.Ahora - t))); if (!p.HasExited) p.Kill(); } catch { }
            foreach (var s in l) s.Estado = "apagado"; saliendo = false;
        }
    }
}
