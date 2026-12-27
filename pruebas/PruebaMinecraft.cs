// Prueba de «Servidor de Minecraft». Partes (EXE_MCP): a = cuentas y seguridad, sin internet · s = la vida de un servidor (uno de mentira, Java de verdad)
// i = instala de verdad normal, Paper y Fabric y los arranca hasta donde piden las normas · g = Forge y NeoForge · j = versiones viejas · m = mods, dependencias y archivo para amigos · k = un pack · v = la ventana con varias skins
// Todo en EXE_MC_DIR y con EXE_MC_LOCAL=1: nada escucha fuera del PC. No se aceptan las normas de Minecraft: los de verdad se paran ahí, a propósito (salvo EXE_MC_EULA=1).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static partial class PruebaMinecraft
    {
        static readonly string Tmp = Path.GetTempPath(), Sal = Path.Combine(Tmp, "exe_pruebas", "minecraft"), Parte = Environment.GetEnvironmentVariable("EXE_MCP") ?? "a"; static readonly bool Normas = Environment.GetEnvironmentVariable("EXE_MC_EULA") == "1";
        static readonly List<string> log = new List<string>(); static int fallos; static readonly string Dir = Environment.GetEnvironmentVariable("EXE_MC_DIR");
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = App.Ahora + ms; while (!c()) { if (App.Ahora > t) return false; await Task.Delay(40); } return true; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(System.IntPtr h, System.IntPtr dc, int f);
        /// la terminal (RichTextBox) sale negra con DrawToBitmap
        static void Foto(Form f, string n) { f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { if (n.StartsWith("p3") || n.StartsWith("p7")) using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(f.Handle, dc, 2); g.ReleaseHdc(dc); } else f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static void Clic(string t, int n = 0) { var b = Todos(Minecraft.Ventana).OfType<Button>().Where(x => x.Text.Contains(t)).ElementAtOrDefault(n); if (b == null) { Ok(false, "no está el botón " + t); return; } typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, new object[] { EventArgs.Empty }); }
        static bool Hay(string t) => Todos(Minecraft.Ventana).Any(c => c.Text.Contains(t));
        static async Task<string> Falla(Func<Task> a) { try { await a(); return ""; } catch (Exception ex) { return ex.Message; } }
        static void Zip(string r, params (string n, string t)[] fs) { using (var f = new FileStream(r, FileMode.Create)) using (var z = new ZipArchive(f, ZipArchiveMode.Create)) foreach (var (n, t) in fs) using (var w = new StreamWriter(z.CreateEntry(n).Open())) w.Write(t); }

        static async Task A()
        {
            Colores();
            Ok(McWeb.Comparar("1.9", "1.10") < 0 && McWeb.Comparar("1.21.11", "26.1") < 0 && McWeb.Comparar("1.20", "1.20.0") == 0, "orden de versiones");
            foreach (var (v, m) in new[] { ("20.2.93", "1.20.2"), ("21.0.167", "1.21"), ("21.1.200", "1.21.1"), ("21.11.3-beta", "1.21.11"), ("26.1.0.5-beta", "26.1"), ("26.1.2.7", "26.1.2") }) Ok(McWeb.NeoMc(v) == m, "NeoForge " + v + " = " + McWeb.NeoMc(v));
            var d = Path.Combine(Dir, "x"); foreach (var n in new[] { "../fuera.exe", "..\\fuera.exe", "C:\\fuera.exe", "/../../a", "a/../../b", "c:a", "" }) Ok(McWeb.Dentro(d, n) == null || McWeb.Dentro(d, n).StartsWith(Path.GetFullPath(d) + "\\"), "no se sale: " + n); Ok(McWeb.Dentro(d, "mods/a.jar") == Path.GetFullPath(d) + "\\mods\\a.jar", "dentro sí");
            Ok(McWeb.SitioDePack("https://cdn.modrinth.com/a") && !McWeb.SitioDePack("http://cdn.modrinth.com/a") && !McWeb.SitioDePack("https://cdn.modrinth.com.malo.es/a"), "sitios de packs"); foreach (var (n, b) in new[] { ("Pepe_12", true), ("a b", false), ("x\nstop", false), ("", false), ("demasiadolargo1234", false) }) Ok(McServidor.NombreBien(n) == b, "nombre " + n.Replace("\n", "\\n"));
            // mundos
            var w = Path.Combine(Dir, "saves", "Mi mundo"); Directory.CreateDirectory(Path.Combine(w, "region")); File.WriteAllText(Path.Combine(w, "level.dat"), "x"); File.WriteAllText(Path.Combine(w, "session.lock"), "x"); File.WriteAllText(Path.Combine(w, "region", "r.mca"), "y"); var a = Path.Combine(Dir, "w1");
            Ok(McServidor.EsMundo(w) && !McServidor.EsMundo(Sal), "sabe qué es un mundo"); McServidor.MeterMundo(w, a); Ok(File.Exists(Path.Combine(a, "region", "r.mca")) && !File.Exists(Path.Combine(a, "session.lock")), "copia el mundo");
            var z = Path.Combine(Dir, "m.zip"); Zip(z, ("Mapa guay/level.dat", "x"), ("Mapa guay/region/r.mca", "y"), ("LEEME.txt", "z"), ("Mapa guay/../../malo.txt", "m")); a = Path.Combine(Dir, "w2", "world"); McServidor.MeterMundo(z, a); Ok(File.Exists(Path.Combine(a, "level.dat")) && File.Exists(Path.Combine(a, "region", "r.mca")) && !File.Exists(Path.Combine(a, "LEEME.txt")) && !File.Exists(Path.Combine(Dir, "malo.txt")), "mundo desde .zip, sin salirse");
            // server.properties
            var s = new McServidor(new McFicha { Id = "p", Nombre = "Año ñ \\ «guay»", Mc = "1.21.1", Semilla = "-123", Comparte = "casa" }, Path.Combine(Dir, "p")); Directory.CreateDirectory(s.Juego); var pr = Path.Combine(s.Juego, "server.properties"); File.WriteAllText(pr, "#cosa\nresource-pack=mio\nonline-mode=false\ngamemode=creative\n"); s.Propiedades(); var t = File.ReadAllText(pr);
            Ok(t.Contains("resource-pack=mio") && t.Contains("online-mode=true") && t.Contains("gamemode=survival") && t.Contains("motd=A\\u00f1o \\u00f1 \\\\ \\u00abguay\\u00bb") && t.Contains("server-ip=127.0.0.1") && t.Contains("level-seed=-123"), "server.properties: respeta lo demás"); s.F.Mc = "1.12.2"; s.F.Dificultad = "hard"; s.Propiedades(); t = File.ReadAllText(pr); Ok(t.Contains("gamemode=0") && t.Contains("difficulty=3"), "versiones viejas: con números");
            // por qué se cae
            foreach (var (q, e) in new[] { ("[main/ERROR]: Incompatible mods found!\n - Mod 'Create' (create) 0.5 requires version 0.90 or later of mod 'Fabric API' (fabric-api), which is missing!", "Al mod Create le falta otro: Fabric API."), ("Mod 'Sodium Extra' (sodium-extra) 0.5 requires any version of sodium, which is missing!", "le falta otro: sodium."), ("Mod ID: 'geckolib', Requested by: 'mowzies', Expected range: '[4,)', Actual version: '[MISSING]'", "geckolib"), ("java.lang.NoClassDefFoundError: net/minecraft/client/gui/screens/Screen", "solo para jugar"), ("**** FAILED TO BIND TO PORT!", "otro servidor"), ("java.lang.OutOfMemoryError", "memoria"), ("nada", "No ha llegado") }) Ok(McServidor.Porque(q, true, 1).Contains(e), McServidor.Porque(q, true, 1));
            // packs malos
            async Task<string> Pk(string ix, params (string, string)[] mas) { var r = Path.Combine(Dir, "malo.mrpack"); Zip(r, new[] { ("modrinth.index.json", ix) }.Concat(mas).ToArray()); return await Falla(async () => { var f = new McFicha { Nombre = "malo", Eula = true }; var x = McServidor.LeerPack(r); McServidor.PonDelPack(f, x); await (Task)typeof(McServidor).GetMethod("MeterPack", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(new McServidor(f, Path.Combine(Dir, "mp")), new object[] { r, x, (Action<string>)(q => { }), CancellationToken.None }); }); }
            string Ix(string p, string u) => "{\"name\":\"n\",\"versionId\":\"1\",\"dependencies\":{\"minecraft\":\"1.20.1\",\"fabric-loader\":\"0.16.0\"},\"files\":[{\"path\":\"" + p + "\",\"hashes\":{\"sha512\":\"ab\"},\"downloads\":[\"" + u + "\"],\"fileSize\":1}]}";
            Ok((await Pk(Ix("../../malo.jar", "https://cdn.modrinth.com/a.jar"))).Contains("fuera de su carpeta"), "pack que se sale: no"); Ok((await Pk(Ix("mods/a.jar", "https://malo.example/a.jar"))).Contains("no es de fiar"), "pack de un sitio raro: no"); Ok((await Falla(() => { McServidor.LeerPack(z); return Task.CompletedTask; })).Contains("no es un pack"), "zip que no es un pack"); Directory.CreateDirectory(Path.Combine(Dir, "mp", "juego"));
            Ok(await Pk("{\"name\":\"n\",\"dependencies\":{\"minecraft\":\"1.20.1\"},\"files\":[]}", ("overrides/config/a.txt", "1"), ("overrides/eula.txt", "eula=true"), ("overrides/x.exe", "1"), ("overrides/../../sale.txt", "1"), ("server-overrides/config/a.txt", "2")) == "" && File.ReadAllText(Path.Combine(Dir, "mp", "juego", "config", "a.txt")) == "2" && !File.Exists(Path.Combine(Dir, "mp", "juego", "eula.txt")) && !File.Exists(Path.Combine(Dir, "mp", "juego", "x.exe")), "archivos del pack: el del servidor gana, y ni normas ni programas");
            Ok((await Falla(() => McServidor.Crear(new McFicha { Nombre = "sin" }, "", "", q => { }, CancellationToken.None))).Contains("normas"), "sin aceptar las normas no se crea");
        }

        /// un servidor de mentira, ya creado
        static McServidor Falso(string id, string tipo = "vanilla", string mc = "1.20.1")
        {
            var f = new McFicha { Id = id, Nombre = id == "uno" ? "Los colegas" : id, Tipo = tipo, Mc = mc, Java = 17, Ram = 512, Eula = true, Arranca = new List<string> { "-jar", "server.jar" } }; var s = new McServidor(f, Path.Combine(Dir, "servidores", id)); Directory.CreateDirectory(s.Juego); File.Copy(Path.Combine(Dir, "falso.jar"), Path.Combine(s.Juego, "server.jar"), true); s.Propiedades(); s.Guardar(); McServidor.Cargar(); McServidor.Todos.RemoveAll(x => x.F.Id == id); McServidor.Todos.Add(s); return s;
        }
        static string Ordenes(McServidor s) { var r = Path.Combine(s.Juego, "ordenes.txt"); try { if (!File.Exists(r)) return ""; using (var l = new StreamReader(new FileStream(r, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))) return l.ReadToEnd(); } catch { return ""; } }
        static async Task S()
        {
            var s = Falso("uno"); s.F.Comparte = "casa"; s.F.Mensaje = "¡Hola, año nuevo!"; s.Invitar("Pepe", true); s.Admin("Jefa_1", true); s.Invitar("Viejo", true); s.Invitar("Viejo", false); s.Invitar("mal nombre", true); Ok(s.F.Invitados.Count == 1 && s.F.Quitar.Contains("Viejo"), "la lista de gente"); await s.Encender(); Ok(await Esperar(() => s.Estado == "encendido", 90000), "se enciende (y baja Java 17)" + s.Error);
            string Dicho() { lock (s.Lineas) return string.Join("\n", s.Lineas); } Ok(Dicho().Contains("MOTD=¡Hola, año nuevo! IP=127.0.0.1 PUERTO=25565") || Dicho().Contains("PUERTO=2556"), "tildes y solo dentro del PC: " + s.Lineas[1]); Ok(await Esperar(() => Ordenes(s).Contains("op Jefa_1"), 4000) && Ordenes(s).Contains("whitelist remove Viejo") && Ordenes(s).Contains("whitelist add Pepe"), "al encender apunta a la gente");
            s.Manda("entra Pepe"); s.Manda("chat x"); s.Manda("entra Ana_2"); Ok(await Esperar(() => s.Dentro.Count == 2, 4000) && !s.Dentro.Contains("Malo"), "entra gente, y nadie se cuela por el chat: " + string.Join(",", s.Dentro)); s.Manda("sale Ana_2"); Ok(await Esperar(() => s.Dentro.Count == 1, 4000), "sale gente"); s.Manda("say hola\nstop"); await Task.Delay(500); Ok(s.Estado == "encendido" && Ordenes(s).Contains("say hola stop"), "una orden no se parte en dos");
            var c = await s.Copiar(false); var o = Ordenes(s); Ok(File.Exists(c) && o.IndexOf("save-off") < o.IndexOf("save-all flush") && await Esperar(() => Ordenes(s).Contains("save-on"), 3000), "copia con gente dentro"); using (var z = ZipFile.OpenRead(c)) Ok(z.Entries.Any(e => e.FullName == "world/region/r.0.0.mca") && !z.Entries.Any(e => e.Name == "session.lock"), "la copia lleva el mundo");
            Ok((await Falla(() => s.Volver(c))).Contains("apágalo"), "encendido no se cambia el mundo"); var s2 = Falso("dos"); await s2.Encender(); Ok(await Esperar(() => s2.Estado == "encendido", 30000) && s2.Puerto > s.Puerto && s2.Tuya == "localhost:" + s2.Puerto, "dos a la vez, con otro puerto: " + s2.Tuya);
            s.Apagar(); Ok(s.Estado == "parando", "guardando…"); Ok(await Esperar(() => s.Estado == "apagado" && s.Haciendo == "", 15000) && s.Error == "", "se apaga bien"); Ok(File.ReadAllText(Path.Combine(s.Mundo, "level.dat")) == "guardado", "guarda el mundo"); Ok(await Esperar(() => s.LasCopias().Count == 2, 5000), "hace una copia sola al apagar");
            File.WriteAllText(Path.Combine(s.Mundo, "nuevo.txt"), "x"); await s.Volver(c); Ok(File.ReadAllText(Path.Combine(s.Mundo, "level.dat")) == "nivel" && !File.Exists(Path.Combine(s.Mundo, "nuevo.txt")) && s.LasCopias().Count == 3, "vuelve a la copia, y guarda la de ahora"); File.WriteAllText(Path.Combine(s.Copias, "mala.zip"), "no"); Ok(await Falla(() => s.Volver(Path.Combine(s.Copias, "mala.zip"))) != "" && File.Exists(Path.Combine(s.Mundo, "level.dat")), "una copia estropeada no se lleva el mundo");
            s2.Manda("cae"); Ok(await Esperar(() => s2.Estado == "apagado", 8000) && s2.Error.Contains("memoria"), "si se cae, dice por qué: " + s2.Error); File.WriteAllText(Path.Combine(s2.Juego, "modo.txt"), "puerto"); await s2.Encender(); Ok(await Esperar(() => s2.Estado == "apagado", 15000) && s2.Error.Contains("otro servidor"), s2.Error);
            File.WriteAllText(Path.Combine(s2.Juego, "modo.txt"), "lento"); await s2.Encender(); await Esperar(() => s2.Estado == "encendido", 20000); int pid = s2.Pid, t = App.Ahora; McServidor.CerrarTodo(); bool vivo; try { using (var p = System.Diagnostics.Process.GetProcessById(pid)) vivo = !p.HasExited; } catch { vivo = false; } Ok(!vivo && App.Ahora - t > 2000 && File.ReadAllText(Path.Combine(s2.Mundo, "level.dat")) == "guardado", "al salir de c00lgui espera a que guarde (" + (App.Ahora - t) + " ms)");
            await Mas(); await Task.Delay(500); var n = McServidor.Todos.Count; await s2.Eliminar(); Ok(McServidor.Todos.Count == n - 1 && !Directory.Exists(s2.Dir), "borrar"); var f = File.ReadAllText(Path.Combine(s.Dir, "ficha.json")); Ok(f.Contains("Jefa_1") && !f.Contains("ConMods"), "la ficha se guarda");
        }

        static async Task<McServidor> Pon(string tipo, string mc, string pack = "", bool arranca = true)
        {
            int t = App.Ahora; var pasos = new List<string>(); McServidor s = null; var e = await Falla(async () => s = await McServidor.Crear(new McFicha { Nombre = "Prueba " + tipo + " " + mc, Tipo = tipo, Mc = mc, Eula = true, Ram = 3072 }, "", pack, q => pasos.Add(q), CancellationToken.None)); Ok(s != null, $"{tipo} {mc}: instalado en {(App.Ahora - t) / 1000} s, {s?.F.Cargador}, Java {s?.F.Java} {e}"); if (s == null) return null; L("      " + string.Join(" ", s.F.Extra.Concat(s.F.Arranca)));
            if (!arranca) return s; if (!Normas) File.Delete(Path.Combine(s.Juego, "eula.txt")); t = App.Ahora; await s.Encender(); if (Normas) { Ok(await Esperar(() => s.Estado == "encendido" || s.Estado == "apagado", 240000) && s.Estado == "encendido", $"{tipo} {mc}: ENCENDIDO en {(App.Ahora - t) / 1000} s {s.Error}"); return s; }
            Ok(await Esperar(() => s.Estado == "apagado", 150000), $"{tipo} {mc}: arranca ({(App.Ahora - t) / 1000} s)"); var todo = string.Join("\n", s.Lineas); Ok(todo.Contains("EULA") || todo.Contains("eula"), $"{tipo} {mc}: llega hasta pedir las normas. {s.Error}"); File.WriteAllLines(Path.Combine(Sal, "consola_" + tipo + "_" + mc + ".txt"), s.Lineas); return s;
        }
        static async Task Para(McServidor s) { if (s == null || !s.Vivo) return; s.Apagar(); Ok(await Esperar(() => s.Estado == "apagado", 60000) && s.Error == "", s.F.Nombre + ": se apaga bien"); File.WriteAllLines(Path.Combine(Sal, "consola_" + s.F.Id + ".txt"), s.Lineas); }
        static async Task I()
        {
            foreach (var (t, _, _) in Minecraft.Tipos) { List<string> l = null; var e = await Falla(async () => l = await McWeb.Versiones(t)); Ok(l != null && l.Count > 5, $"{t}: {l?.Count} versiones, {string.Join(" ", l?.Take(4) ?? new string[0])} … {l?.Last()} {e}"); }
            await Para(await Pon("vanilla", (await McWeb.Versiones("vanilla"))[0])); await Para(await Pon("paper", "1.21.11")); await Para(await Pon("fabric", "1.20.1"));
        }
        static async Task G_() { await Para(await Pon("forge", "1.20.1")); await Para(await Pon("neoforge", "1.21.1")); }
        static async Task J() { await Para(await Pon("forge", "1.12.2")); await Para(await Pon("vanilla", "1.8.9")); await Para(await Pon("forge", "1.7.10")); }
        static async Task M()
        {
            var s = await Pon("fabric", "1.20.1", "", false); if (s == null) return; var l = await McWeb.Buscar("create", "mod", "fabric", "1.20.1"); Ok(l.Count > 3, "busca: " + string.Join(", ", l.Take(4).Select(x => x.Nombre))); var h = l.First(x => x.Slug == "create-fabric"); var p = await s.Poner(h); Ok(p.Contains(h.Nombre) && s.Tiene(h.Id), "pone " + string.Join(" + ", p)); var n = s.Puestos().Count; await s.Poner(h); Ok(s.Puestos().Count == n, "no lo pone dos veces");
            var li = (await McWeb.Buscar("lithium", "mod", "fabric", "1.20.1")).First(x => x.Slug == "lithium"); await s.Poner(li); var m = s.Puestos().First(x => x.Nombre == li.Nombre); s.ApagarMod(m); Ok(s.Puestos().First(x => x.Nombre == li.Nombre).Apagado, "apagar un mod"); s.ApagarMod(s.Puestos().First(x => x.Nombre == li.Nombre)); File.WriteAllText(Path.Combine(Dir, "suelto.jar"), "x"); s.PonerArchivos(new[] { Path.Combine(Dir, "suelto.jar") }); Ok(s.Puestos().Any(x => x.Nombre == "suelto"), "uno a mano");
            var r = await Task.Run(() => s.PackAmigos(Dir)); var ix = McServidor.LeerPack(r); var f = new McFicha(); McServidor.PonDelPack(f, ix); using (var z = ZipFile.OpenRead(r)) Ok(f.Tipo == "fabric" && f.Mc == "1.20.1" && D.Arr(D.Get(ix, "files")).Length >= 1 && z.GetEntry("overrides/mods/suelto.jar") != null, "archivo para amigos: " + D.Arr(D.Get(ix, "files")).Length + " mods + 1 suelto"); s.QuitarMod(s.Puestos().First(x => x.Nombre == "suelto")); Ok(await s.PonerAlDia() == 0, "ya están al día");
            var pa = await McWeb.Buscar("", "mod", "paper", "1.21.11"); Ok(pa.Count > 5, "plugins: " + string.Join(", ", pa.Take(4).Select(x => x.Nombre))); if (Normas) { await s.Encender(); Ok(await Esperar(() => s.Estado == "encendido" || s.Estado == "apagado", 240000) && s.Estado == "encendido", "ENCENDIDO con Create " + s.Error); await Para(s); }
            else { File.Delete(Path.Combine(s.Juego, "eula.txt")); await s.Encender(); await Esperar(() => s.Estado == "apagado", 150000); var t = string.Join("\n", s.Lineas); Ok(t.Contains("Loading") && t.Contains("create") && t.ToLower().Contains("eula"), "carga los mods y pide las normas. " + s.Error); File.WriteAllLines(Path.Combine(Sal, "consola_mods.txt"), s.Lineas); }
        }
        static async Task K()
        {
            var l = await McWeb.Buscar("", "modpack", "", ""); Ok(l.Count > 10, "packs: " + string.Join(", ", l.Take(5).Select(x => x.Nombre))); var h = await McWeb.Proyecto(Environment.GetEnvironmentVariable("EXE_MC_PACK") ?? "adrenaserver"); var v = await McWeb.Ultima(h.Id, "", ""); var r = Path.Combine(Dir, "p.mrpack"); await McWeb.Archivo(v.Url, r, "sha512", v.Sha512, null, CancellationToken.None); L("      " + h.Nombre + " " + v.VersionNombre);
            var s = await Pon("", "", r); if (s != null) Ok(s.Puestos().Count > 0 && s.F.Mods.All(m => m.Sha512 != ""), $"pack puesto: {s.F.Pack} {s.F.PackVersion}, {s.F.Tipo} {s.F.Mc}, {s.Puestos().Count} mods"); await Para(s);
        }
        static async Task V()
        {
            var skins = (Environment.GetEnvironmentVariable("EXE_MC_SKINS") ?? "c00lgui,SeaDrive,Static Miku").Split(','); Minecraft.Mostrar(); var f = Minecraft.Ventana; Foto(f, "v0_vacia"); Clic("NUEVO SERVIDOR"); Ok(await Esperar(() => Hay("MÁS…"), 20000), "salen las versiones"); Foto(f, "v1_nuevo"); Clic("MODS · FABRIC"); Ok(await Esperar(() => Hay("1.20.1") && Hay("MÁS…"), 20000), "versiones de Fabric"); Clic("MÁS…"); Foto(f, "v2_fabric"); Clic("CREAR"); Ok(McServidor.Todos.Count == 0, "sin aceptar las normas no hace nada");
            var s = Falso("uno"); s.F.ToString(); var m = Falso("Mundo de Create", "fabric"); Directory.CreateDirectory(m.CarpetaMods); foreach (var n in new[] { "create-fabric-0.5.1", "fabric-api-0.92", "lithium-0.11", "un mod con un nombre larguísimo que no cabe en su sitio-1.0.0" }) File.WriteAllText(Path.Combine(m.CarpetaMods, n + ".jar"), "x"); m.F.Comparte = "radmin"; s.F.Comparte = "playit"; s.F.Playit = "guay-perro.joinmc.link"; s.Invitar("Pepe", true); s.Admin("Jefa_1", true);
            Minecraft.Ir("lista"); Foto(f, "v3_lista"); Minecraft.Ir("servidor", s); Foto(f, "v4_apagado"); await s.Encender(); Ok(await Esperar(() => s.Estado == "encendido", 90000), "encendido"); s.Manda("entra Pepe"); await Esperar(() => s.Dentro.Count == 1, 4000); await Task.Delay(300); Foto(f, "v5_encendido"); Ok(Hay("REINICIAR") && Hay("DE DÍA"), "la ventana se entera sola"); await Pantallas(f, s);
            Minecraft.Ir("servidor", m); Foto(f, "va_radmin"); L("      " + Minecraft.Mensaje(m).Replace("\n", " / ").Replace(m.DeAmigos == "" ? "~" : m.DeAmigos, "(dirección)")); Minecraft.Ir("servidor", m, "mods"); Ok(await Esperar(() => Hay("PONER") && Hay("descargas"), 20000), "mods más bajados"); await Task.Delay(3000); Foto(f, "vb_mods"); Minecraft.Ir("packs"); Ok(await Esperar(() => Hay("USAR"), 20000), "packs"); await Task.Delay(3000); Foto(f, "vc_packs");
            s.Manda("cae"); await Esperar(() => s.Estado == "apagado", 8000); int i = 0; foreach (var k in skins.Skip(1)) { App.Archivadas.Remove(k); App.Panel.AplicarSkin(k); await Task.Delay(1500); Minecraft.Mostrar(); f = Minecraft.Ventana; Minecraft.Ir("servidor", s); await Task.Delay(200); Foto(f, "vs" + ++i + "_" + k.Replace(" ", "")); Minecraft.Ir("nuevo"); await Task.Delay(1500); Foto(f, "vs" + i + "n_" + k.Replace(" ", "")); }
        }

        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); Directory.CreateDirectory(Dir); var err = Path.Combine(Tmp, "exe_errores.txt"); try { File.Delete(err); } catch { }
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; var p = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; bool ya = false; var t = new System.Windows.Forms.Timer { Interval = 200 };
            t.Tick += async (o, e) =>
            {
                if (ya) return; var c = Todos(p).OfType<Button>().FirstOrDefault(b => b.Text.StartsWith("CONTINUAR") && b.Visible); if (c != null) { typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { EventArgs.Empty }); return; } if (p.Ocupado || p.IntroActiva) return; ya = true; t.Stop();
                try { await (Parte == "a" ? A() : Parte == "s" ? S() : Parte == "i" ? I() : Parte == "g" ? G_() : Parte == "j" ? J() : Parte == "m" ? M() : Parte == "k" ? K() : Parte == "t" ? T_() : Parte == "u" ? U() : Parte == "w" ? W() : Parte == "x" ? X() : Parte == "y" ? Y() : Parte == "z" ? Z_() : V()); } catch (Exception ex) { Ok(false, "se ha roto: " + ex); }
                Ok(!File.Exists(err), "sin errores internos" + (File.Exists(err) ? "\n" + File.ReadAllText(err) : "")); L("FALLOS: " + fallos); try { Minecraft.CerrarTodo(); McServidor.CerrarTodo(); } catch { } p.Hide(); Application.ExitThread();
            };
            t.Start(); Application.Run(p); Environment.Exit(fallos);
        }
    }
}
