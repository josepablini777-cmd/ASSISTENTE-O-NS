// =====================================================================
//  PARTIDAS GUARDADAS (29/12/2026, la eligió el usuario; botón c00lgui:partidas). Al cerrar un juego guarda una copia de tu partida; si se estropea, se vuelve atrás con un clic.
//  Motor: Ludusavi 0.32.2, de mtkennerly (MIT): se baja de su GitHub con huella fija. Sabe dónde guarda cada juego (su lista sale de PCGamingWiki; se renueva cada semana). No sube nada: la nube va siempre apagada.
//  Viene APAGADO. Encendido, no avisa ni pregunta (solo la primera copia enseña una tarjeta).
//  LO QUE NO HAY QUE ROMPER:
//   - Ludusavi lee la entrada: si no se cierra, se queda esperando para siempre (Lud la cierra).
//   - Preguntar por UN juego tarda medio segundo; por todos, quince. Al cerrar un juego se pregunta solo por ese.
//   - Antes de recuperar se guarda cómo está ahora, con el tope de copias subido: con el normal, esa copia borraría la más vieja, que puede ser justo la que se quiere recuperar.
//   - Con el juego abierto no se recupera (al cerrarlo la volvería a pisar).
//   - Juegos que arrastran mods o mundos enormes (Barotrauma: 1 GB): por encima de GORDO no se copian solos.
//  Las copias van a «Partidas guardadas» de Windows (no a la carpeta del programa: si se borra c00lgui, siguen). Pruebas: Propios = juegos inventados.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public static class Partidas
    {
        const string Num = "0.32.2", ShaZip = "75bcbfa61330b3b4b730e4bacaa67a226a7ae5416d890e45490ea597fcf4ba54", ShaExe = "1a7fa12cb66c43420316838c2c97af2a974b2e4018b0390f239e35e37a980b05", Url = "https://github.com/mtkennerly/ludusavi/releases/download/v" + Num + "/ludusavi-v" + Num + "-win64.zip";
        const long GORDO = 300L << 20; const int COPIAS = 10, COPIAS_GRANDE = 3;
        static string Dir => Lab.Ruta("partidas"); public static string Motor_ => Path.Combine(Dir, "ludusavi.exe"); static string ListaJuegos => Path.Combine(Dir, "manifest.yaml");
        public static string Carpeta => Lab.Prueba ? Path.Combine(Dir, "copias") : Path.Combine(Guardados(), "c00lgui");
        static string Guardados() { try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders")) if (k?.GetValue("{4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4}") is string s && s.Length > 3) return s; } catch { } return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games"); }

        public class Ficha { public string Nombre = "", Cuando = "", Estado = ""; public long Tam; public bool Grande; }   // Estado: bien, nada (no hay partida en el PC), grande
        public class Datos { public bool Activo, Contado; public string Lista = ""; public List<Ficha> Juegos = new List<Ficha>(); }
        static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("partidas.json"); static void Guarda() => Almacen.Guardar("partidas.json", D_);
        public static bool Hay => File.Exists(Motor_) && File.Exists(ListaJuegos);
        /// en pruebas: juegos inventados (nombre, carpeta) y cuál está delante (nombre, pid, exe)
        public static List<(string nombre, string carpeta)> Propios = new List<(string, string)>(); public static Func<(string nombre, int pid, string exe)?> PruebaJuego; public static int Respiro = 8000;

        // ---------- el motor ----------
        static readonly SemaphoreSlim una = new SemaphoreSlim(1, 1); static CancellationTokenSource corta = new CancellationTokenSource(); static bool mirado; static bool bajando; static double pct; static string haciendo = "";
        static async Task Preparar()
        {
            if (File.Exists(Motor_) && !mirado) { if (await Task.Run(() => Almacen.Sha256(File.ReadAllBytes(Motor_))) != ShaExe) File.Delete(Motor_); else mirado = true; }
            if (!File.Exists(Motor_))
            {
                var z = Path.Combine(Dir, "ludusavi.zip"); await Piezas.Bajar(Url, ShaZip, z, p => pct = p); var parte = Motor_ + ".parte";
                await Task.Run(() => { using (var a = System.IO.Compression.ZipFile.OpenRead(z)) using (var s = a.Entries.First(x => x.Name == "ludusavi.exe").Open()) using (var f = File.Create(parte)) s.CopyTo(f); File.Delete(z); if (Almacen.Sha256(File.ReadAllBytes(parte)) != ShaExe) { File.Delete(parte); throw new Web.Error(0, "lo que ha llegado no es lo que tenía que ser. Lo he tirado."); } File.Move(parte, Motor_); }); mirado = true;
            }
            // la lista de juegos: si no se puede renovar, vale la que haya
            bool vieja = !DateTime.TryParse(D_.Lista, out var cu) || (DateTime.Now - cu).TotalDays > 7; if (File.Exists(ListaJuegos) && !vieja) return;
            try { var (c, _, mal) = await Lud("manifest", "update"); if (c != 0) throw new Exception(mal); D_.Lista = DateTime.Now.ToString("s"); Guarda(); } catch (Exception ex) when (File.Exists(ListaJuegos) && !(ex is OperationCanceledException)) { App.Log("partidas: lista", ex); }
            if (!File.Exists(ListaJuegos)) throw new Web.Error(0, "no me ha llegado la lista de juegos. Mira tu internet y prueba otra vez.");
        }
        static string Y(string s) => "'" + s.Replace('\\', '/').Replace("'", "''") + "'";
        static void Config()
        {
            var s = new StringBuilder("release:\n  check: false\n"); var ra = new List<(string t, string r)>();
            if (!Lab.Prueba) foreach (var j in Disco.BuscarJuegos()) { if (j.Programa || j.Rutas.Count == 0) continue; var r = j.Rutas[0]; if (j.De == "Steam") { int i = r.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase); if (i > 0) ra.Add(("steam", r.Substring(0, i))); } else if (j.De == "Epic Games" || j.De == "GOG" || j.De == "EA" || j.De == "Ubisoft") ra.Add((j.De == "GOG" ? "gog" : j.De == "EA" ? "ea" : j.De == "Ubisoft" ? "uplay" : "epic", Path.GetDirectoryName(r))); }
            var di = ra.Where(x => !string.IsNullOrEmpty(x.r) && x.r.Length > 3).GroupBy(x => x.r, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList(); if (di.Count == 0) s.Append("roots: []\n"); else { s.Append("roots:\n"); foreach (var (t, r) in di) s.Append("  - store: " + t + "\n    path: " + Y(r) + "\n"); }
            s.Append("backup:\n  path: " + Y(Carpeta) + "\n  filter:\n    excludeStoreScreenshots: true\nrestore:\n  path: " + Y(Carpeta) + "\n"); if (Propios.Count > 0) { s.Append("customGames:\n"); foreach (var (n, c) in Propios) s.Append("  - name: " + Y(n) + "\n    files:\n      - " + Y(c) + "\n"); }
            Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, "config.yaml"), s.ToString(), new UTF8Encoding(false));
        }
        static bool configurado;
        static async Task<(int cod, string sale, string mal)> Lud(params string[] a)
        {
            await una.WaitAsync(corta.Token).ConfigureAwait(false);
            try
            {
                return await Task.Run(() =>
                {
                    if (!configurado) { Config(); configurado = true; }
                    var i = new ProcessStartInfo(Motor_, Util.Args(new[] { "--config", Dir, "--no-manifest-update", "--no-interactive" }.Concat(a))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = Dir };
                    using (var p = Process.Start(i)) using (corta.Token.Register(() => { try { p.Kill(); } catch { } }))
                    {
                        p.StandardInput.Close(); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } var mal = p.StandardError.ReadToEndAsync(); var sale = p.StandardOutput.ReadToEndAsync();
                        if (!p.WaitForExit(300000)) { try { p.Kill(); } catch { } throw new TimeoutException("timed out"); } p.WaitForExit(); corta.Token.ThrowIfCancellationRequested(); return (p.ExitCode, sale.Result, mal.Result);
                    }
                }).ConfigureAwait(false);
            }
            finally { una.Release(); }
        }
        static Dictionary<string, object> Js(string t) { try { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(t) as Dictionary<string, object> ?? new Dictionary<string, object>(); } catch { return new Dictionary<string, object>(); } }
        static Dictionary<string, object> Dic(object o, string k) => o is Dictionary<string, object> d && d.TryGetValue(k, out var v) && v is Dictionary<string, object> r ? r : new Dictionary<string, object>();
        static long Pesa(Dictionary<string, object> juego, out int n) { long t = 0; n = Dic(juego, "registry").Count; foreach (var f in Dic(juego, "files").Values) if (f is Dictionary<string, object> d && d.TryGetValue("bytes", out var b)) { t += Convert.ToInt64(b); n++; } return t; }
        static bool Fallo(Dictionary<string, object> juego) => Dic(juego, "files").Values.OfType<Dictionary<string, object>>().Any(f => f.TryGetValue("failed", out var x) && x is bool b && b);

        // ---------- qué juego es ----------
        static readonly Dictionary<string, string> sabidos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// el nombre con el que lo conoce Ludusavi. null = no lo conoce. Primero el número de Steam (no falla); si no, el nombre, solo si se parece casi del todo
        public static async Task<string> Conocido(string titulo, string exe)
        {
            var k = titulo + "|" + exe; if (sabidos.TryGetValue(k, out var ya)) return ya; string r = null; var pro = Propios.FirstOrDefault(p => p.nombre.Equals(titulo, StringComparison.OrdinalIgnoreCase)).nombre; if (pro != null) return pro;
            var m = Regex.Match(exe ?? "", @"^(.+\\steamapps)\\common\\([^\\]+)\\", RegexOptions.IgnoreCase); var nombres = new List<string>();
            if (m.Success) foreach (var f in Directory.GetFiles(m.Groups[1].Value, "appmanifest_*.acf")) { var t = File.ReadAllText(f); string V(string c) => Regex.Match(t, "\"" + c + "\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value; if (!V("installdir").Equals(m.Groups[2].Value, StringComparison.OrdinalIgnoreCase)) continue; r = Mejor(await Lud("find", "--api", "--steam-id", V("appid"))); nombres.Add(V("name")); break; }
            if (Path.GetFileName(exe ?? "").StartsWith("java", StringComparison.OrdinalIgnoreCase) && titulo.StartsWith("Minecraft")) nombres.Add("Minecraft: Java Edition"); nombres.Add(titulo);
            foreach (var n in nombres.Where(n => n.Trim().Length > 1).Distinct()) { if (r != null) break; r = Mejor(await Lud("find", "--api", "--normalized", "--", n)); } return sabidos[k] = r;
        }
        static string Mejor((int cod, string sale, string mal) x) => x.cod != 0 ? null : Dic(Js(x.sale), "games").Select(g => (g.Key, s: g.Value is Dictionary<string, object> d && d.TryGetValue("score", out var v) && v != null ? Convert.ToDouble(v) : 1)).Where(g => g.s >= 0.9).OrderByDescending(g => g.s).Select(g => g.Key).FirstOrDefault();
        static Ficha De(string n) { var f = D_.Juegos.FirstOrDefault(x => x.Nombre == n); if (f == null) D_.Juegos.Add(f = new Ficha { Nombre = n }); return f; }

        // ---------- guardar ----------
        /// "bien" (guardada), "igual" (no ha cambiado), "nada" (no hay partida en el PC), "grande"
        public static async Task<string> Copiar(string juego, bool aunqueGrande = false, int tope = 0)
        {
            var g = Dic(Dic(Js((await Lud("backup", "--preview", "--api", "--", juego)).sale), "games"), juego); long tam = Pesa(g, out int n); var f = De(juego); if (aunqueGrande) f.Grande = true;
            if (n == 0) { if (f.Estado == "") f.Estado = "nada"; Guarda(); return "nada"; } f.Tam = tam; if (tam > GORDO && !f.Grande) { if (f.Estado != "bien") f.Estado = "grande"; Guarda(); return "grande"; }
            var d = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Carpeta))); if (d.AvailableFreeSpace < tam + (1L << 30)) throw new Web.Error(0, "queda muy poco sitio en el disco para guardar la copia.");
            var (cod, sale, mal) = await Lud("backup", "--api", "--force", "--no-cloud-sync", "--format", "zip", "--compression", "deflate", "--full-limit", (tope > 0 ? tope : tam > 50 << 20 ? COPIAS_GRANDE : COPIAS).ToString(), "--differential-limit", "0", "--path", Carpeta, "--", juego);
            var h = Dic(Dic(Js(sale), "games"), juego); if (cod != 0 || h.Count == 0 || Fallo(h)) { App.Log("partidas: " + juego, new Exception(cod + " " + mal)); throw new Web.Error(0, "algún archivo de «" + juego + "» no se dejaba copiar. ¿Sigue abierto el juego?"); }
            f.Estado = "bien"; f.Cuando = DateTime.Now.ToString("s"); Guarda(); return h.TryGetValue("change", out var ch) && (ch as string) == "Same" ? "igual" : "bien";
        }
        public static async Task<List<(string id, DateTime cuando, long tam)>> Copias(string juego)
        {
            var g = Dic(Dic(Js((await Lud("backups", "--api", "--path", Carpeta, "--", juego)).sale), "games"), juego); var l = new List<(string, DateTime, long)>(); var dir = g.TryGetValue("backupPath", out var bp) ? bp as string : null; if (dir == null || !(g.TryGetValue("backups", out var o) && o is object[] a)) return l;
            foreach (var b in a.OfType<Dictionary<string, object>>()) { var id = b["name"] as string; if (!DateTimeOffset.TryParse(b["when"] as string, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var c)) continue; var r = Path.Combine(dir, id); l.Add((id, c.LocalDateTime, File.Exists(r) ? new FileInfo(r).Length : 0)); } return l.OrderByDescending(x => x.Item2).ToList();
        }
        // ---------- volver atrás ----------
        public static async Task Recuperar(string juego, string id)
        {
            if (vivos.Values.Any(v => v.juego == juego && !v.fin) || EstaAbierto(juego)) throw new Web.Error(0, "cierra antes «" + juego + "»: si está abierto, volvería a pisar la partida.");
            await Copiar(juego, true, 255);   // cómo está ahora, por si acaso (si ya no hay partida, no hay nada que guardar)
            if (!(await Copias(juego)).Any(c => c.id == id)) throw new Web.Error(0, "esa copia ya no está.");
            var (cod, sale, mal) = await Lud("restore", "--api", "--force", "--no-cloud-sync", "--path", Carpeta, "--backup", id, "--", juego); var g = Dic(Dic(Js(sale), "games"), juego);
            if (cod != 0 || g.Count == 0 || Fallo(g)) { App.Log("partidas: recuperar " + juego, new Exception(cod + " " + mal)); throw new Web.Error(0, "no he podido poner esa partida. La de antes sigue guardada."); }
        }
        static bool EstaAbierto(string juego) { try { var j = PruebaJuego != null ? PruebaJuego() : Lab.Prueba || Clips.NombreJuego == null ? null : ((string, int, string)?)(Clips.NombreJuego, Clips.PidJuego, Clips.RutaJuego); return j != null && sabidos.TryGetValue(j.Value.Item1 + "|" + j.Value.Item3, out var n) && n == juego; } catch { return false; } }

        // ---------- mirar qué se cierra ----------
        class Vivo { public string titulo, exe, juego; public bool fin; } static readonly Dictionary<int, Vivo> vivos = new Dictionary<int, Vivo>(); static Timer reloj;
        public static void AlArrancar() { if (Lab.Prueba) return; reloj = new Timer { Interval = 5000 }; reloj.Tick += (s, e) => { try { Mirar(); } catch (Exception ex) { App.Log("partidas", ex); } }; if (D_.Activo) reloj.Start(); }
        static bool Sigue(int pid) { try { using (var p = Process.GetProcessById(pid)) return true; } catch (ArgumentException) { return false; } catch { return true; } }
        public static void Mirar()
        {
            if (!D_.Activo || !Hay) return; var n = PruebaJuego != null ? null : Clips.NombreJuego; var j = PruebaJuego != null ? PruebaJuego() : n == null ? null : ((string nombre, int pid, string exe)?)(n, Clips.PidJuego, Clips.RutaJuego);
            if (j != null && j.Value.pid > 0 && !vivos.ContainsKey(j.Value.pid)) { var v = new Vivo { titulo = j.Value.nombre, exe = j.Value.exe }; vivos[j.Value.pid] = v; _ = Nombra(v); }
            foreach (var p in vivos.Where(x => !x.Value.fin && !Sigue(x.Key)).ToList()) { p.Value.fin = true; _ = AlCerrar(p.Key, p.Value); }
        }
        static async Task Nombra(Vivo v) { try { v.juego = await Conocido(v.titulo, v.exe); } catch (Exception ex) { App.Log("partidas: qué juego es", ex); } }
        static async Task AlCerrar(int pid, Vivo v)
        {
            try
            {
                await Task.Delay(Respiro);   // hay juegos que acaban de escribir la partida un momento después
                v.juego ??= await Conocido(v.titulo, v.exe); if (v.juego == null || vivos.Any(x => x.Key != pid && !x.Value.fin && x.Value.juego == v.juego)) return;   // lo han vuelto a abrir
                await Preparar(); var r = await Copiar(v.juego); if (r == "bien" && !D_.Contado) { D_.Contado = true; Guarda(); Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Partida guardada", Texto = "He copiado la de " + v.juego + ". Desde ahora lo hago solo, sin avisar.", Ms = 9000, Botones = new (string, Action)[] { ("VERLA", Mostrar) } }); }
            }
            catch (OperationCanceledException) { } catch (Exception ex) { App.Log("partidas: al cerrar", ex); } finally { vivos.Remove(pid); if (V.SeVe) V.Construir(); }
        }

        // ---------- la ventana ----------
        public static readonly Vista V = new Vista("Partidas guardadas", 680, 600, Construir) { Pie = () => D_.Activo ? "Las copias se quedan en tu PC." : "" }; static string abierto = ""; static List<(string id, DateTime cuando, long tam)> suyas;
        public static void Mostrar() { abierto = ""; V.Mostrar(); } public static void CerrarTodo() { reloj?.Stop(); corta.Cancel(); V.Cerrar(); }
        static async Task Con(string que, Func<Task> a) { if (haciendo != "") { V.Di("Espera, que estoy acabando otra cosa.", true); return; } haciendo = que; V.Construir(); try { await a(); } finally { haciendo = ""; V.Construir(); } }
        static async Task Activar() { bajando = true; pct = 0; _ = Late(); try { await Con("Preparándolo…", Preparar); D_.Activo = true; Guarda(); if (!Lab.Prueba) reloj?.Start(); } finally { bajando = false; V.Construir(); } V.Di("Listo. Al cerrar un juego guardaré tu partida."); }
        static async Task Late() { while (bajando) { await Task.Delay(500); if (bajando) V.Construir(); } }
        /// mira todos los juegos que conoce (unos 15 s) y copia los que tengan partida
        public static async Task Buscar()
        {
            await Preparar(); configurado = false; var g = Dic(Js((await Lud("backup", "--preview", "--api")).sale), "games"); int i = 0, bien = 0, mal = 0; var con = g.Where(x => x.Value is Dictionary<string, object> d && Pesa(d, out int k) >= 0 && k > 0).Select(x => x.Key).ToList();
            foreach (var n in con) { haciendo = "Copiando " + ++i + " de " + con.Count + ": " + n; V.Construir(); try { var r = await Copiar(n); if (r == "bien" || r == "igual") bien++; } catch (Web.Error) { mal++; } }
            V.Di(con.Count == 0 ? "No he encontrado ninguna partida en este PC." : "He guardado las de " + bien + (bien == 1 ? " juego." : " juegos.") + (mal > 0 ? " De " + mal + " no he podido." : ""), mal > 0);
        }
        static string Hace(DateTime d) { var t = DateTime.Now - d; return t.TotalMinutes < 2 ? "ahora mismo" : t.TotalHours < 1 ? "hace " + (int)t.TotalMinutes + " min" : d.Date == DateTime.Today ? "hoy a las " + d.ToString("H:mm") : d.Date == DateTime.Today.AddDays(-1) ? "ayer a las " + d.ToString("H:mm") : d.ToString(d.Year == DateTime.Now.Year ? "d 'de' MMMM 'a las' H:mm" : "d/M/yyyy H:mm", new System.Globalization.CultureInfo("es-ES")); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; bool oc = haciendo != "";
            if (!D_.Activo && D_.Juegos.Count == 0)
            {
                y = V.Parrafo("Al cerrar un juego, guardo una copia de tu partida. Si se borra o se estropea, vuelves atrás con un clic.", 6, y, w, 13, Color.White, true) + 6; y = V.Parrafo("Conoce miles de juegos y va solo: no tienes que hacer nada ni te avisa cada vez. Guarda las " + COPIAS + " últimas de cada juego.", 6, y, w, 10.5, Vista.Gris) + 10;
                V.B(bajando ? "PREPARÁNDOLO…  " + (pct > 0 ? (int)(pct * 100) + " %" : "") : "ACTIVAR", 6, y, 260, 44, () => V.Hacer(Activar), 13, true, oc); y += 58;
                y = V.Parrafo("La primera vez baja un programa libre, Ludusavi, y su lista de juegos: unos 35 MB.", 6, y, w, 9.5, Vista.Gris) + 4; V.Parrafo("Hay juegos que guardan la partida en sus servidores, como Fortnite. De esos no hay nada que copiar.", 6, y, w, 9.5, Vista.Gris); return;
            }
            V.Si("Guardar la partida al cerrar cada juego", D_.Activo, 4, y, 296, on => { if (on && !Hay) { V.Hacer(Activar); return; } D_.Activo = on; Guarda(); if (!Lab.Prueba) { if (on) reloj?.Start(); else reloj?.Stop(); } V.F?.Invalidate(); });
            V.B("BUSCAR MIS PARTIDAS", w - 306, y, 176, 32, () => V.Hacer(() => Con("Mirando en qué juegos tienes partida… (unos 20 segundos)", Buscar)), 9, false, oc); V.B("LA CARPETA", w - 124, y, 124, 32, () => { Directory.CreateDirectory(Carpeta); Vista.Abrir(Carpeta); }, 9); y += 44;
            if (oc) y = V.Parrafo(haciendo, 6, y, w, 10.5, Vista.Acento, true) + 4;
            var con = D_.Juegos.Where(j => j.Estado == "bien").OrderByDescending(j => j.Cuando, StringComparer.Ordinal).ToList(); if (con.Count == 0 && !oc) y = V.Parrafo("Aún no hay ninguna copia. Juega un rato y cierra el juego, o pulsa BUSCAR MIS PARTIDAS para copiar ya las que tengas.", 6, y, w, 11, Color.White) + 6;
            foreach (var j in con)
            {
                var q = j; bool ab = abierto == j.Nombre; V.T(j.Nombre, 6, y, w - 310, 20, 11, Color.White, true); V.T((DateTime.TryParse(j.Cuando, out var c) ? Hace(c) : "") + "  ·  " + Util.Tam(j.Tam), 6, y + 20, w - 310, 18, 9, Vista.Gris);
                V.B("COPIAR AHORA", w - 296, y + 2, 130, 32, () => V.Hacer(() => Con("Copiando " + q.Nombre + "…", async () => { var r = await Copiar(q.Nombre); if (abierto == q.Nombre) suyas = await Copias(q.Nombre); V.Di(r == "igual" ? "No ha cambiado desde la última copia." : r == "nada" ? "Ahora no hay partida de " + q.Nombre + " en el PC. Las copias siguen aquí." : r == "grande" ? "Ha crecido mucho: " + Util.Tam(q.Tam) + ". No la copio sola." : "Copiada."); })), 8.5, false, oc);
                V.B(ab ? "CERRAR" : "VOLVER ATRÁS", w - 160, y + 2, 160, 32, () => { if (abierto == q.Nombre) { abierto = ""; V.Construir(); return; } V.Hacer(async () => { suyas = await Copias(q.Nombre); abierto = q.Nombre; V.Construir(); }); }, 9, ab, oc); y += 44;
                if (!ab || suyas == null) continue; y = V.Parrafo("Elige a cuál quieres volver. Antes guardo la de ahora, por si te arrepientes.", 22, y, w - 24, 9.5, Vista.Gris);
                foreach (var (id, cu, ta) in suyas.Take(30)) { var i = id; var k = "volver " + id; V.T(Hace(cu), 22, y + 6, 260, 20, 10.5, Vista.Blanco); V.T(Util.Tam(ta), 290, y + 6, 100, 20, 9, Vista.Gris); V.B(V.Pregunta(k) ? "¿SEGURO?" : "PONER ESTA", w - 160, y, 160, 28, () => { if (!V.Seguro(k)) return; V.Hacer(() => Con("Poniendo la partida de " + q.Nombre + "…", async () => { await Recuperar(q.Nombre, i); suyas = await Copias(q.Nombre); V.Di("Hecho. Si Steam pregunta, elige los archivos de este PC."); })); }, 9, V.Pregunta(k), oc); y += 33; } if (suyas.Count == 0) y = V.Parrafo("No encuentro sus copias. ¿Se han borrado de la carpeta?", 22, y, w - 24, 10, Vista.Ambar); y += 8;
            }
            foreach (var j in D_.Juegos.Where(j => j.Estado == "grande")) { var q = j; V.T(j.Nombre, 6, y, w - 180, 20, 11, Color.White, true); V.T("ocupa " + Util.Tam(j.Tam) + ": no la copio si no me lo dices", 6, y + 20, w - 180, 18, 9, Vista.Ambar); V.B("COPIAR IGUAL", w - 160, y + 2, 160, 32, () => V.Hacer(() => Con("Copiando " + q.Nombre + "…", async () => { await Copiar(q.Nombre, true); V.Di("Copiada. De este juego guardo solo las " + COPIAS_GRANDE + " últimas."); })), 9, false, oc); y += 44; }
            var na = D_.Juegos.Where(j => j.Estado == "nada").Select(j => j.Nombre).ToList(); if (na.Count > 0) V.Parrafo("Sin partida en este PC (seguramente la guarda el propio juego en internet): " + string.Join(", ", na.Take(12)) + ".", 6, y + 4, w, 9.5, Vista.Gris);
        }
    }
}
