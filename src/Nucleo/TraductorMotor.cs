// =====================================================================
//  El motor de «Traducir la pantalla»: el traductor de Firefox (Bergamot, de Mozilla, MPL-2.0). Todo en el PC y con el procesador:
//  no usa la gráfica (la IA de hablar se apaga al jugar; esto tiene que ir justo entonces) y no manda a internet lo que lees.
//  Es WebAssembly: corre en una página escondida (carpeta traductor\) dentro de WebView2. Se cierra solo a los 3 minutos sin usarlo.
//  Extensión «traducir» de Ajustes > Descargas = motor + inglés (42 MB). Los demás idiomas (40-70 MB) se bajan desde la ventana del traductor.
//  Todo pasa por el inglés: japonés -> español = jaen + enes. Archivos y huellas: los que usa Firefox (colección translations-models).
//  Solo este archivo usa WebView2: si faltan sus DLL, lo demás abre igual. En pruebas: EXE_TRA_DIR (otra carpeta para los modelos).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public class IdiomaT { public string Id, Nombre, Ocr, Pieza; public bool Pegado; }   // Ocr = lector de Windows; Pieza = el que hay que añadir a Windows; Pegado = sin espacios

    public static class TraductorMotor
    {
        public static readonly IdiomaT[] Idiomas =
        {
            new IdiomaT { Id = "en", Nombre = "Inglés", Ocr = "latino" }, new IdiomaT { Id = "ja", Nombre = "Japonés", Ocr = "ja", Pieza = "ja-JP", Pegado = true }, new IdiomaT { Id = "ko", Nombre = "Coreano", Ocr = "ko", Pieza = "ko-KR" },
            new IdiomaT { Id = "zh", Nombre = "Chino", Ocr = "zh-Hans", Pieza = "zh-CN", Pegado = true }, new IdiomaT { Id = "ru", Nombre = "Ruso", Ocr = "ru", Pieza = "ru-RU" }, new IdiomaT { Id = "fr", Nombre = "Francés", Ocr = "latino" },
            new IdiomaT { Id = "de", Nombre = "Alemán", Ocr = "latino" }, new IdiomaT { Id = "it", Nombre = "Italiano", Ocr = "latino" }, new IdiomaT { Id = "pt", Nombre = "Portugués", Ocr = "latino" },
        };
        public static IdiomaT De(string id) => Idiomas.FirstOrDefault(i => i.Id == id) ?? Idiomas[0];

        // ---------- lo que se baja ----------
        const string Web = "https://firefox-settings-attachments.cdn.mozilla.net/main-workspace/";
        class Pieza { public string A, Url, Sha; public long Tam; public Pieza(string a, long t, string s, string u) { A = a; Tam = t; Sha = s; Url = Web + u; } }
        static readonly Pieza[] piezas =
        {
            new Pieza("motor.wasm", 4960506, "a3a89d9ad0a4ed8f27bf3e403701b23f5709816f6376438503f2fa5b0182c2dc", "translations-wasm/05082c31-aee8-4249-9e01-c1865afd7520.wasm"),
            new Pieza("enes.lex", 4198436, "7d51237c0a07027dcd61643cfbbb0f8c48597d19907ef53d2cae9d6bec2cf25c", "translations-models/1834a61e-0331-4c4a-bbc0-dda02afa8188.bin"),
            new Pieza("enes.model", 31561787, "3b1c399511c01c84c36fae5c0524df44096288efdc8236e182b5c97d7ad2244c", "translations-models/a4ba0e94-16de-4058-9a44-5bbbbb3c8640.bin"),
            new Pieza("enes.vocab", 816054, "5ae254fa9b15aa182e70fd2a6186b1333c63a29a48043a9224c6aa4fcac058ad", "translations-models/170634fd-511a-4a28-b723-0a1025c67feb.spm"),
            new Pieza("deen.lex", 4945796, "113b98460468360cca68c042e1cddf49c4e1931cbb975ed04349c9a3bd607010", "translations-models/d0e4efcb-6145-43db-a69e-568904cc2925.bin"),
            new Pieza("deen.model", 31561787, "3e6f7c2c2425d10824797270b382bee718ff34af2cab9308841c82ca46dc6f20", "translations-models/f44b1b1b-9df6-4ece-971e-0e5ce96fae54.bin"),
            new Pieza("deen.vocab", 810073, "69f730becafa48e3bb2c244eab66456877c08959a02f2bd5519b5a3088b62f9c", "translations-models/8ad4d93e-21e6-4862-81d5-c1c3a7d0767b.spm"),
            new Pieza("fren.lex", 4824120, "87c6752ea908f5f0347c10ac0cf7d80d9c2f4f20c81c90168f3e8230b56d4440", "translations-models/c4d99496-81bf-480f-b0bb-3aebacdcbe8e.bin"),
            new Pieza("fren.model", 31561787, "15f997bc0d13808b0b0fbd0786e684a3c8a52adcd8071844b76123fdacbf2b90", "translations-models/8ef78b1c-df6c-49fc-8cae-cf8c0c2a6630.bin"),
            new Pieza("fren.vocab", 814404, "783abf3abe075afdf8d85d233994bef2c3a064e935ab1bed946820aff6ac002a", "translations-models/11ecb9da-60dd-4b39-aa12-27883099294b.spm"),
            new Pieza("iten.lex", 4713616, "0700d6d70b30490e68ff9deca0b45b80310745b491855bde3a13e1692d0cbce1", "translations-models/122ac310-0f7b-40d5-b49d-bcee81077c85.bin"),
            new Pieza("iten.model", 31561787, "21b70978ce2f3b4da7a06b5de86a09abe3acd30b9eee1b2ebb3582b9bad790bf", "translations-models/a6e3de84-6612-4546-a4ef-b658ee23ca08.bin"),
            new Pieza("iten.vocab", 812724, "3ef0211d4ae6db21440892f180f2019fe2bfc110a330ffa9d2eca9665e4f2bc5", "translations-models/51b5a437-9daa-481e-a9bc-311f2b3f490c.spm"),
            new Pieza("jaen.lex", 9346816, "8f858a72fcbaa476c582577b04d6f5f89d645d2335b0b4a794c2706d4b1f75ff", "translations-models/3531750e-147d-444f-b75f-dd077904aaa8.bin"),
            new Pieza("jaen.model", 59504955, "a9bf800679bba570520e1161d7b4fbfcb957add32ca35812134add85689752ad", "translations-models/48d2ba29-c156-44b6-be26-d7ae1192a01b.bin"),
            new Pieza("jaen.vocab", 1443222, "5cb217758bae05877bb3f0c2f612e4e7c1e4cb03c10db11f4a47098d7ae62919", "translations-models/ca178452-791a-489e-ba83-b90b9bfe6665.spm"),
            new Pieza("koen.lex", 8617080, "471cd980c4ba08c240246f9361f64eb5d627848a135b5731d665f9efaa1e26ae", "translations-models/9256bedc-fb5d-4a9c-8a20-476fc246a7cb.bin"),
            new Pieza("koen.model", 59504955, "1c902d6f7a8d7e3efe6ff4f7d4960a369957bca4ce2ce4a6e8572c231d525090", "translations-models/df186f1f-866e-4a67-af59-6470c3677938.bin"),
            new Pieza("koen.vocab", 1410063, "1c72b740ab793cdc3a8f16913dd6b4e806c77421077dd2d85edeb7be38418598", "translations-models/b82773e2-0043-4160-86de-310155d111fb.spm"),
            new Pieza("pten.lex", 4634492, "2685d8b6530be92a4db4cc61f15a097eb114552be15cb6c1699e9d2d99d24470", "translations-models/3a6531f9-2ab9-4164-852e-29d5242ceeaa.bin"),
            new Pieza("pten.model", 31561787, "7b854f1ec5a485dd33efd7c1bc01dd7d5a57f566957c5e47722af333f0ce9157", "translations-models/6a2cb71f-cf08-431a-a4a2-22e450750408.bin"),
            new Pieza("pten.vocab", 816726, "d9f46182823d5bbc84201252b2dfcac28f63e561f0ec827ed858f241864c9def", "translations-models/9f79e7dc-18ca-4ee7-ad79-2935e46b7d9a.spm"),
            new Pieza("ruen.lex", 4397908, "c944e753f298bbdf6506388de7257fb48cbd12c83e2807e2c284fc323771895b", "translations-models/20260901210100--fd808a7b-0081-427d-83a5-7043bdd97a87--215ca362-0436-495d-b89d-542187b696cb.bin"),
            new Pieza("ruen.model", 31561787, "aa0efa194b3dbd2da129ba0b8db8ef139126cb0914e57072f62061294746f1e2", "translations-models/20260901210056--9781ee2a-d15e-4fe8-893d-687193373fff--37b65106-c6cd-4ed2-a28e-3acd72725429.bin"),
            new Pieza("ruen.vocab", 952371, "de8af5f87e231ee4016cec4bb482e6b584cb1ca34dcb624fc7b8398f25bb35df", "translations-models/20260901210058--222363ca-4a98-48a9-9162-65acdffc2572--ba370dc8-709d-42cd-b68c-83b912bd3e38.spm"),
            new Pieza("zhen.lex", 9220016, "cdcad3592dc2bc4676c34c4d37203f7649ee989195cf083cbb60f1ea011f976b", "translations-models/645c720c-6920-470d-9bb7-3f9a6b0a9cae.bin"),
            new Pieza("zhen.model", 59504955, "3535442962ec8f4a553cc19b206befcac689ee9cddaea44fa91e21527fc30ac2", "translations-models/052699bf-6f88-4c74-bb14-e49a943b4f59.bin"),
            new Pieza("zhen.vocab", 1359697, "dff594318ab7d8b7b60b844ab98ebe6b932ae8045fab15235404c787715965b3", "translations-models/88a4925d-ff4a-4c76-8813-95e2ac600b14.spm"),
            // del español a otros (Dictar.cs)
            new Pieza("esen.lex", 4636248, "e2610211d3b9577d012638fe7e7e74ed7b4b708ce96b9e792e67c282a6492daa", "translations-models/a55a9cf2-8a8c-4942-a528-91e93d081746.bin"),
            new Pieza("esen.model", 31561787, "4aed7734152ae0045d1a69ae49c86cfda18f53c61f90e95e1d1de1c7c7c3b033", "translations-models/d7256ea9-7731-4f15-866c-62998eef93b9.bin"),
            new Pieza("esen.vocab", 816054, "5ae254fa9b15aa182e70fd2a6186b1333c63a29a48043a9224c6aa4fcac058ad", "translations-models/8695cc3d-7897-4c29-808b-bc983a93d1cd.spm"),
            new Pieza("enfr.lex", 4372936, "2585ed98d3af0bc949865aedeb390493d591f56870814376e73e4144c41ed059", "translations-models/293d1823-ff05-48c9-837b-cff8fd33f197.bin"),
            new Pieza("enfr.model", 31561787, "6322e296d4fecfe395a8d5723da4ec37ecbe6d7613bb1dfcf4b28e2a47498b68", "translations-models/e0d7f3ee-163a-4b0a-8e44-8b208b39477d.bin"),
            new Pieza("enfr.vocab", 814404, "783abf3abe075afdf8d85d233994bef2c3a064e935ab1bed946820aff6ac002a", "translations-models/c7c1bcf3-71f6-425a-a6ed-403bd9a0a759.spm"),
            new Pieza("ende.lex", 4347672, "7ed39f1cffbd68a27ddf05bbfe068de2060f1d7e69f1a20e27ae923551dd7393", "translations-models/bc072b1a-7749-43f7-9fe0-34a6dff10c4a.bin"),
            new Pieza("ende.model", 31561787, "8df29d9494d19f47fd5d97c6a73474c6f657e9f81c1a607c431d02befdf3810f", "translations-models/23db71e7-b6d9-45eb-a47d-0290d7d8ef63.bin"),
            new Pieza("ende.vocab", 810073, "69f730becafa48e3bb2c244eab66456877c08959a02f2bd5519b5a3088b62f9c", "translations-models/261225ea-5a52-455b-981c-7d09c6e6da3c.spm"),
            new Pieza("enit.lex", 4133192, "8b21914804625b2777dae7fdb636eb78f02a3eb8b7bceaa50f29ac740961da93", "translations-models/3730ff60-2291-4c87-888d-2dc4593b20db.bin"),
            new Pieza("enit.model", 31561787, "248f47568788ecc351da7e5e07064d4153b4f71e011364ae2c931ffeec4d1cc2", "translations-models/29ae0d70-5e37-49e8-8da6-3e2c58da61d1.bin"),
            new Pieza("enit.vocab", 812724, "3ef0211d4ae6db21440892f180f2019fe2bfc110a330ffa9d2eca9665e4f2bc5", "translations-models/d9d5ffa9-b919-4491-9ab6-3dec34459768.spm"),
            new Pieza("enpt.lex", 3970340, "ccb4c31c9e1899d77a200e71a86958e6ef6c8649627d0bbf3f873b57d9f236bd", "translations-models/c4192576-e76a-4edc-9346-1f90af10f6ae.bin"),
            new Pieza("enpt.model", 31561787, "07892fd2544ee79dcb643615d8f2debb9793fae16842e87c328e27a3dd26a770", "translations-models/357d1004-e004-4f93-bbb5-b6b90641e9b4.bin"),
            new Pieza("enpt.vocab", 816726, "d9f46182823d5bbc84201252b2dfcac28f63e561f0ec827ed858f241864c9def", "translations-models/e5688e52-a5c1-458b-9dbb-459fdcec0b7d.spm"),
        };
        public static string Dir => Environment.GetEnvironmentVariable("EXE_TRA_DIR") is string d && d != "" ? d : Path.Combine(Motor.Dir, "traductor");
        static bool Hay(Pieza p) { try { var f = new FileInfo(Path.Combine(Dir, p.A)); return f.Exists && f.Length == p.Tam; } catch { return false; } }
        /// «>fr» = del español al francés, pasando por el inglés
        static IEnumerable<Pieza> Las(string id) => id[0] == '>' ? piezas.Where(p => p.A == "motor.wasm" || p.A.StartsWith("esen.") || id != ">en" && p.A.StartsWith("en" + id.Substring(1) + ".")) : piezas.Where(p => p.A == "motor.wasm" || p.A.StartsWith("enes.") || id != "en" && p.A.StartsWith(id + "en."));
        public static bool Lista(string id) => Las(id).All(Hay);
        public static bool HayAlgo => Directory.Exists(Dir);
        static long Falta(string id) => Las(id).Where(p => !Hay(p)).Sum(p => p.Tam);
        public static int Mb(string id) => (int)Math.Ceiling((Falta(id) > 0 ? Falta(id) : Las(id).Sum(p => p.Tam)) / 1048576.0);
        public static string Texto => Lista("en") ? "idiomas: " + string.Join(", ", Idiomas.Where(i => Lista(i.Id)).Select(i => i.Nombre.ToLower())) : "";
        public static string Instalando { get; private set; } = ""; public static double Pct { get; private set; } public static string Detalle { get; private set; } = ""; public static string UltimoError { get; private set; } = "";
        static CancellationTokenSource corta; public static void Cancelar() { try { corta?.Cancel(); } catch (ObjectDisposedException) { } }
        public static async Task<bool> Instalar(string id)
        {
            if (Instalando != "") return false; Instalando = id; UltimoError = ""; Pct = 0; Detalle = "Empezando..."; var c = corta = new CancellationTokenSource();
            try
            {
                Directory.CreateDirectory(Dir); long todo = Falta(id), antes = 0; if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Dir))).AvailableFreeSpace < todo + (200L << 20)) throw new IOException("espacio en disco");
                foreach (var p in Las(id).Where(p => !Hay(p)).ToList())
                {
                    long a = antes; await Subs.Bajar(p.Url, Path.Combine(Dir, p.A), p.Tam, p.Sha, l => { Pct = Math.Min(1, (a + l) / (double)Math.Max(1, todo)); Detalle = $"Bajando: {Util.Tam(a + l)} de {Util.Tam(todo)}"; }, c.Token); antes += p.Tam;
                }
                return true;
            }
            catch (Exception) when (c.IsCancellationRequested) { UltimoError = "cancelado"; return false; }
            catch (Exception ex) { App.Log("traductor: instalar", ex); UltimoError = Red.Explicar(ex); return false; }
            finally { Instalando = ""; corta = null; c.Dispose(); }
        }

        // ---------- la página escondida ----------
        const string Origen = "https://traductor.c00l/"; public static int CerrarMs = 180000;
        static Form casa; static object vista, entorno; static Task abriendo; static int cuenta, usado; static Timer reloj; static readonly Dictionary<int, TaskCompletionSource<string[]>> espera = new Dictionary<int, TaskCompletionSource<string[]>>();
        public static bool Vivo => casa != null; static readonly System.Web.Script.Serialization.JavaScriptSerializer json = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 20000000 };
        static async Task Abrir()
        {
            var f = casa = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-9000, -9000), Size = new Size(20, 20) }; var h = f.Handle; var listo = new TaskCompletionSource<bool>();
            try
            {
                var wv = new WebView2 { Size = new Size(10, 10) }; vista = wv; f.Controls.Add(wv);
                var datos = Path.Combine(Path.GetTempPath(), "c00lgui_traductor"); if (Environment.GetEnvironmentVariable("EXE_TRA_DIR") is null or "") datos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Lab.Datos, "traductor");
                var env = await CoreWebView2Environment.CreateAsync(null, datos, new CoreWebView2EnvironmentOptions("--disable-gpu --disable-background-networking --disable-sync --disable-default-apps --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=msSmartScreenProtection")); entorno = env;
                await wv.EnsureCoreWebView2Async(env); var c = wv.CoreWebView2; c.Settings.AreDevToolsEnabled = false; c.IsMuted = true;
                c.SetVirtualHostNameToFolderMapping("traductor.c00l", App.Ruta("traductor"), CoreWebView2HostResourceAccessKind.Deny); c.SetVirtualHostNameToFolderMapping("modelos.c00l", Dir, CoreWebView2HostResourceAccessKind.Allow);
                c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(Origen)) e.Cancel = true; }; c.NewWindowRequested += (o, e) => e.Handled = true;
                c.ProcessFailed += (o, e) => { App.Log("traductor WebView2", new Exception(e.ProcessFailedKind.ToString())); f.BeginInvoke((Action)Cerrar); };
                c.WebMessageReceived += (o, e) =>
                {
                    var d = json.DeserializeObject(e.WebMessageAsJson) as Dictionary<string, object>; int id = Convert.ToInt32(d["id"]); if (id == 0) { if (d.ContainsKey("listo")) listo.TrySetResult(true); else { var x = new Exception(d["error"] as string); listo.TrySetException(x); Fallan(x); } return; }
                    if (!espera.TryGetValue(id, out var t)) return; espera.Remove(id); if (d.ContainsKey("error")) t.TrySetException(new Exception(d["error"] as string)); else t.TrySetResult(((object[])d["textos"]).Select(x => x as string ?? "").ToArray());
                };
                c.Navigate(Origen + "motor.html"); if (await Task.WhenAny(listo.Task, Task.Delay(15000)) != listo.Task) throw new TimeoutException("el traductor no arranca"); await listo.Task;
                reloj = new Timer { Interval = 5000 }; reloj.Tick += (s, e) => { if (espera.Count == 0 && unchecked(App.Ahora - usado) > CerrarMs) Cerrar(); }; reloj.Start();
            }
            catch { if (casa == f) Cerrar(); throw; }
        }
        static void Fallan(Exception x) { var l = espera.Values.ToList(); espera.Clear(); foreach (var t in l) t.TrySetException(x); }
        public static void Cerrar() { reloj?.Dispose(); reloj = null; abriendo = null; var f = casa; casa = null; entorno = null; try { (vista as Control)?.Dispose(); } catch { } vista = null; try { f?.Dispose(); } catch { } Fallan(new OperationCanceledException("el traductor se ha cerrado")); }
        public static int[] Procesos() { try { return entorno == null ? new int[0] : LosDe(); } catch { return new int[0]; } }
        static int[] LosDe() => ((CoreWebView2Environment)entorno).GetProcessInfos().Select(p => p.ProcessId).ToArray();

        // lo típico de los menús: suelto y sin contexto lo traduce mal («Quit to Desktop» = «Dejar de escritorio»)
        static readonly Dictionary<string, string> chuleta = "new game=Nueva partida;continue=Continuar;load game=Cargar partida;load=Cargar;save game=Guardar partida;save=Guardar;save & quit=Guardar y salir;save and quit=Guardar y salir;quit to desktop=Salir al escritorio;exit to desktop=Salir al escritorio;quit to main menu=Salir al menú principal;return to main menu=Volver al menú principal;main menu=Menú principal;quit game=Salir del juego;exit game=Salir del juego;quit=Salir;exit=Salir;options=Opciones;settings=Ajustes;controls=Controles;graphics=Gráficos;audio=Sonido;sound=Sonido;video=Vídeo;gameplay=Juego;display=Pantalla;language=Idioma;subtitles=Subtítulos;resume=Seguir;resume game=Seguir jugando;restart=Reiniciar;retry=Reintentar;back=Atrás;apply=Aplicar;accept=Aceptar;cancel=Cancelar;play=Jugar;start=Empezar;start game=Empezar a jugar;press any key=Pulsa cualquier tecla;press start=Pulsa Start;press any button=Pulsa cualquier botón;multiplayer=Multijugador;singleplayer=Un jugador;single player=Un jugador;credits=Créditos;extras=Extras;achievements=Logros;inventory=Inventario;equipment=Equipo;skills=Habilidades;quests=Misiones;quest log=Diario de misiones;map=Mapa;journal=Diario;crafting=Fabricación;health=Vida;stamina=Aguante;mana=Maná;level up=Subes de nivel;game over=Fin de la partida;you died=Has muerto;loading=Cargando;easy=Fácil;normal=Normal;hard=Difícil;difficulty=Dificultad;host game=Crear partida;join game=Unirse a una partida;friends=Amigos;store=Tienda;shop=Tienda;buy=Comprar;sell=Vender;equip=Equipar;drop=Soltar;use=Usar;yes=Sí;no=No;on=Sí;off=No"
            .Split(';').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);
        static string Chuleta(string de, string t) => de == "en" && chuleta.TryGetValue(t.Trim().TrimEnd('.', '…', ':').ToLowerInvariant(), out var e) ? e : null;
        /// al español (o, con «>en», del español a otro), en el mismo orden. Se llama siempre desde el hilo de las ventanas
        public static async Task<string[]> Traducir(string de, string[] textos)
        {
            if (textos.Length == 0) return textos; usado = App.Ahora; if (abriendo == null || abriendo.IsFaulted) abriendo = Abrir(); await abriendo;
            // TODO EN MAYÚSCULAS lo traduce fatal: se le da en minúsculas y se le devuelven
            var may = textos.Select(t => t.Any(char.IsLetter) && t.ToUpperInvariant() == t && t.ToLowerInvariant() != t).ToArray();
            int id = ++cuenta; var tc = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously); espera[id] = tc;
            var ped = json.Serialize(new Dictionary<string, object> { ["id"] = id, ["de"] = de, ["textos"] = textos.Select((t, i) => may[i] ? t.Substring(0, 1) + t.Substring(1).ToLowerInvariant() : t).ToArray() }); Mandar(ped);
            if (await Task.WhenAny(tc.Task, Task.Delay(40000)) != tc.Task) { espera.Remove(id); throw new TimeoutException("el traductor tarda demasiado"); }
            var r = await tc.Task; usado = App.Ahora; return r.Select((t, i) => { var q = Chuleta(de, textos[i]) ?? t; return may[i] ? q.ToUpper() : q; }).ToArray();
        }
        static void Mandar(string j) => ((WebView2)vista).CoreWebView2.PostWebMessageAsJson(j);
    }
}
