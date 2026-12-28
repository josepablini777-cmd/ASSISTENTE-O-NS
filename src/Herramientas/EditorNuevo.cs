// =====================================================================
//  EDITOR DE VÍDEO (el nuevo): la pantalla, la línea de tiempo y el pintor son una página web (carpeta editor\)
//  que corre en WebView2, el motor de Edge que ya trae Windows. Esto es la parte de C#:
//   - un servidor pequeño en 127.0.0.1 (puerto libre + clave al azar en la dirección) que da a la página sus archivos,
//     los vídeos del usuario, las copias, las miniaturas y las ondas, y guarda lo que exporta
//   - los encargos de la página (Atender): elegir archivos, proyectos, separar voz con IA, acabar la exportación con ffmpeg...
//  Los tipos de WebView2 están SOLO en EditorVista.cs. Si falta algo (WebView2, ffmpeg, la carpeta editor\), se abre
//  el editor clásico (Editor.cs), que sigue entero y también se abre desde MENÚ > Abrir el editor clásico.
//  Pruebas: EXE_EDI_DIR (carpeta de datos), EXE_EDI_PRUEBA (fuera de la pantalla, mudo y sin abrir el Explorador).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static partial class EditorNuevo
    {
        public static VentanaEditor Ventana;
        static EditorVista vista;
        public static EditorVista Vista => vista;
        public static bool EnPrueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_EDI_PRUEBA"));
        public static string Datos
        {
            get
            {
                var d = Environment.GetEnvironmentVariable("EXE_EDI_DIR");
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Lab.Datos, "editor");
                Directory.CreateDirectory(d); return d;
            }
        }
        static string Sub(string n) { var d = Path.Combine(Datos, n); Directory.CreateDirectory(d); return d; }
        static string Proyectos => Sub("proyectos");
        static string Cache => Sub("cache");
        static string Pagina => App.Ruta("editor");
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly JavaScriptSerializer Js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 300 };

        // sin ffmpeg también se abre: la página avisa y lo instala. Antes salía el clásico, que no admitía imágenes, y se quedaba ahí
        public static bool HayMotor => Motor.Ff != "" && Motor.Fp != "";
        public static bool Disponible => File.Exists(Path.Combine(Pagina, "index.html"))
            && new[] { "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll" }.All(d => File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, d)));

        // ---------- abrir y cerrar ----------
        static string[] pendientes = new string[0];   // archivos con los que se abre (los pide la página al empezar)
        static bool listo;
        public static async void Mostrar(string ruta = null)
        {
            try
            {
                if (!Disponible) { Editor.Mostrar(ruta); return; }
                if (Ventana != null && !Ventana.IsDisposed)
                {
                    if (Ventana.WindowState == FormWindowState.Minimized) Ventana.WindowState = FormWindowState.Normal;
                    Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
                    if (!string.IsNullOrEmpty(ruta)) { if (listo) Enviar("medios", await Registrar(new[] { ruta })); else pendientes = pendientes.Concat(new[] { ruta }).ToArray(); }
                    return;
                }
                listo = false; pendientes = string.IsNullOrEmpty(ruta) ? new string[0] : new[] { ruta };
                _ = Task.Run((Action)Limpiar);
                var url = Servidor();
                var f = new VentanaEditor(); Ventana = f;
                f.FormClosed += (s, e) => { if (Ventana == f) { Ventana = null; Parar(); } };
                f.Show();
                try { await AbrirVista(f, url); }
                catch (Exception ex)
                {
                    App.Log("editor nuevo", ex); f.CerrarYa(); Editor.Mostrar(ruta);   // sin WebView2: el clásico
                }
            }
            catch (Exception ex) { App.Log("editor nuevo Mostrar", ex); }
        }
        // aparte: así las DLL de WebView2 solo se cargan aquí
        static Task AbrirVista(VentanaEditor f, string url) { vista = new EditorVista(); return vista.Iniciar(f, Sub("edge"), url, EnPrueba); }
        static void Parar()
        {
            listo = false; Cancelar(); PararBajadas(); CerrarTrozos(true);
            try { vista?.Cerrar(); } catch { }
            vista = null;
            CerrarServidores();
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) Ventana.CerrarYa(); }
        public static bool Trabajando => proceso != null || exportando;
        public static void Enviar(string ev, object d)
        {
            var v = Ventana; if (v == null || v.IsDisposed || !v.IsHandleCreated) return;
            try { v.BeginInvoke(new Action(() => { try { vista?.Enviar(Js.Serialize(new Dictionary<string, object> { ["ev"] = ev, ["d"] = d })); } catch (Exception ex) { App.Log("editor enviar", ex); } })); } catch { }
        }
        public static void Recolorear() { if (listo) Enviar("tema", TemaJs()); }
        static string Hex(Color c) => $"#{c.R:x2}{c.G:x2}{c.B:x2}";
        static object TemaJs()
        {
            var t = new Dictionary<string, object> { ["acento"] = Hex(Tema.TC(255)), ["fondo"] = Hex(Tema.F), ["txt"] = Hex(Tema.Txt), ["aero"] = Tema.Aero, ["nombre"] = Tema.Nombre() };
            if (!Tema.Aero && Tema.ColorTitulo() is Color c && c != Color.Empty && App.Panel != null && App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out var k))
            {
                t["titulo"] = Hex(c); t["barra1"] = Hex(k.Col("Barra1")); t["barra2"] = Hex(D.EsCol(k["Barra2"]) ? k.Col("Barra2") : k.Col("Barra1"));
            }
            return t;
        }
        // copias, miniaturas y ondas que no se usan desde hace 60 días
        static void Limpiar()
        {
            try { foreach (var r in Directory.GetFiles(Cache)) if (File.GetLastWriteTime(r) < DateTime.Now.AddDays(-60)) File.Delete(r); } catch (Exception ex) { App.Log("editor limpiar", ex); }
        }

        // ---------- los medios (archivos del usuario): id -> ruta ----------
        static readonly Dictionary<string, string> rutas = new Dictionary<string, string>();
        static string RutaDe(string id) { lock (rutas) return id != null && rutas.TryGetValue(id, out var r) ? r : null; }
        static string Huella(string s) { using (var h = SHA1.Create()) return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(s)).Take(9).Select(b => b.ToString("x2"))); }
        // nombre base en la caché: cambia si el archivo cambia
        static string Base(string ruta) { var f = new FileInfo(ruta); return Path.Combine(Cache, Huella(ruta.ToLowerInvariant() + "|" + (f.Exists ? f.Length + "|" + f.LastWriteTimeUtc.Ticks : "x"))); }
        static string Copia(string ruta) => new[] { ".mp4", ".webm", ".m4a", ".png" }.Select(e => Base(ruta) + "_copia" + e).FirstOrDefault(File.Exists);
        static bool Separado(string ruta) => File.Exists(Base(ruta) + "_voz.wav") && File.Exists(Base(ruta) + "_musica.wav");
        static void Tocar(string ruta) { try { var b = Path.GetFileName(Base(ruta)); foreach (var r in Directory.GetFiles(Cache, b + "_*")) File.SetLastWriteTime(r, DateTime.Now); } catch { } }

        static async Task<object[]> Registrar(IEnumerable<string> lista)
        {
            var l = new List<string>();
            foreach (var r in lista)
                if (Directory.Exists(r)) l.AddRange(Directory.GetFiles(r).Where(x => Vale(x)).OrderBy(x => x).Take(200)); else l.Add(r);
            return await Task.Run(() => l.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(Uno).ToArray());
        }
        static bool Vale(string r) => Medio.DelEditor.Contains(Path.GetExtension(r).ToLowerInvariant());
        // un «vídeo» de un solo fotograma (GIF que no se mueve, TGA) es una foto
        static MedioInfo Info(string r) { var i = Medio.Info(r); if (i.Tipo == "video" && i.ACod == "" && i.Dur <= 0.1) i.Tipo = "imagen"; return i; }
        static object Uno(string ruta)
        {
            var nombre = Path.GetFileName(ruta);
            if (!File.Exists(ruta)) return new Dictionary<string, object> { ["error"] = $"No encuentro «{nombre}»." };
            var i = Info(ruta);
            if (i.Error.Contains("falta ffprobe")) return new Dictionary<string, object> { ["error"] = "Falta el motor de vídeos: ábrelo otra vez y dale a INSTALAR." };
            if (i.Tipo == "" ) return new Dictionary<string, object> { ["error"] = $"«{nombre}» no es un vídeo, una imagen ni un sonido que entienda." };
            var id = Huella(ruta.ToLowerInvariant());
            lock (rutas) rutas[id] = ruta;
            bool gira = Math.Abs(i.Giro) % 180 == 90;
            return new Dictionary<string, object>
            {
                ["id"] = id, ["ruta"] = ruta, ["nombre"] = nombre, ["tipo"] = i.Tipo, ["dur"] = i.Tipo == "imagen" ? 0 : i.Dur, ["w"] = gira ? i.H : i.W, ["h"] = gira ? i.W : i.H,
                ["fps"] = i.Fps, ["audio"] = i.ACod != "", ["copia"] = Copia(ruta) != null, ["separado"] = Separado(ruta)
            };
        }

        // ---------- los encargos de la página ----------
        public static async void Mensaje(string json, List<string> archivos)
        {
            object id = null;
            try
            {
                var d = D.Dic(Js.DeserializeObject(json)); id = D.Get(d, "id");
                object r = null; string error = null;
                try { r = await Atender(D.Str(D.Get(d, "que")), d, archivos); }
                catch (Exception ex) { error = ex.Message; if (!(ex is Aviso)) App.Log("editor " + D.Str(D.Get(d, "que")), ex); }
                vista?.Enviar(Js.Serialize(error == null ? new Dictionary<string, object> { ["id"] = id, ["r"] = r } : new Dictionary<string, object> { ["id"] = id, ["error"] = error }));
            }
            catch (Exception ex) { App.Log("editor mensaje", ex); }
        }
        class Aviso : Exception { public Aviso(string m) : base(m) { } }   // fallo normal (se enseña, no se apunta)

        static async Task<object> Atender(string que, Dictionary<string, object> d, List<string> archivos)
        {
            string S(string k) => D.Str(D.Get(d, k)) ?? "";
            string R() => RutaDe(S("medio")) ?? throw new Aviso("no encuentro el archivo");
            switch (que)
            {
                case "hola":
                    {
                        var p = HayMotor ? pendientes : new string[0]; if (HayMotor) pendientes = new string[0];
                        var ult = new DirectoryInfo(Proyectos).GetFiles("*.json").OrderByDescending(f => f.LastWriteTime).FirstOrDefault();
                        return new Dictionary<string, object>
                        {
                            ["motor"] = HayMotor, ["prueba"] = EnPrueba, ["decir"] = true, ["tema"] = TemaJs(), ["epilepsia"] = App.Aj.Epilepsia, ["puertas"] = puertas, ["prefs"] = File.Exists(Path.Combine(Datos, "prefs.json")) ? File.ReadAllText(Path.Combine(Datos, "prefs.json")) : "{}", ["carpeta"] = Carpeta, ["ultimo"] = ult == null ? null : Path.GetFileNameWithoutExtension(ult.Name),
                            ["fuentes"] = await Task.Run(() => { using (var f = new System.Drawing.Text.InstalledFontCollection()) return f.Families.Select(x => x.Name).Where(x => x != "").ToArray(); }),
                            ["medios"] = p.Length > 0 ? await Registrar(p) : null
                        };
                    }
                case "listo": listo = true; return null;
                case "motor": await InstalarMotor(); return null;
                case "pendientes": { var p = pendientes; pendientes = new string[0]; return await Registrar(p); }
                case "niveles": await HacerNiveles(R()); return true;
                case "golpes": await HacerGolpes(R()); return true;
                case "velocidad": return await Velocidad(R(), D.Num(D.Get(d, "a")), D.Num(D.Get(d, "b")), D.Arr(D.Get(d, "tramos")).Select(x => D.Arr(x).Select(y => D.Num(y)).ToArray()).ToList());
                case "alreves": return await AlReves(R(), D.Num(D.Get(d, "a")), D.Num(D.Get(d, "b")));
                case "cancionDe": { var r = R(); return await Task.Run(() => CancionDe(r)); }
                case "letras": return await LetrasDe(S("titulo"), S("artista"), D.Num(D.Get(d, "dura")));
                case "letraPend": { var l = letraPend; letraPend = null; return l; }
                case "subsHay": await Task.Run((Action)Subs.Mirar); return new Dictionary<string, object> { ["listo"] = Subs.HayModelo(Subs.De(S("modelo"))) && !Subs.FaltaFf, ["mb"] = Subs.Mb(Subs.De(S("modelo"))) };
                case "subsInstalar": await InstalarSubs(S("modelo")); return true;
                case "transcribir": return await Transcribir(R(), S("voz"), D.Num(D.Get(d, "a")), D.Num(D.Get(d, "b")), S("idioma"), S("modelo"));
                case "leerVoces": return new Dictionary<string, object> { ["voces"] = (await Task.Run(() => (VozLee.HayNaturales ? VozLee.Naturales : new VozLee.Lector[0]).Concat(VozLee.DeWindows).ToList())).Select(v => new[] { v.Id, v.Nombre + (v.Natural ? " (natural)" : v.Ingles ? " (inglés)" : "") }).ToArray(), ["faltan"] = !VozLee.HayNaturales, ["mb"] = VozLee.MB, ["cual"] = Decir.Lector?.Id ?? "" };
                case "leerVoz":   // un texto dicho por una voz (Nucleo\VozLee.cs). Es del usuario: no se borra solo
                    {
                        var t = S("texto"); var s = Botonera.Igualar(await VozLee.Todo(VozLee.Cual(S("voz")), t, Math.Max(0.5, Math.Min(2, D.Num(D.Get(d, "vel")))))); if (s.Length == 0) throw new Aviso("ahí no hay nada que decir"); var no = Regex.Replace(new string(t.Take(40).Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()), " +", " ").Trim(); string ba = Path.Combine(Sub("grabaciones"), no == "" ? "Voz" : no), sa = ba + ".wav"; for (int n = 2; File.Exists(sa); n++) sa = $"{ba} ({n}).wav"; await Task.Run(() => Ultimo.Wav(sa, s)); return Uno(sa);
                    }
                case "microPermiso": vista?.PedirMicro(D.Get(d, "si") is bool si && si); return MiMicro.Nombre;
                case "microAjustes": if (!EnPrueba) Process.Start(new ProcessStartInfo("ms-settings:privacy-microphone") { UseShellExecute = true }); return null;
                case "prefs": Escribir(Path.Combine(Datos, "prefs.json"), S("json")); return null;
                case "error": App.Log("editor página", new Exception(S("texto"))); return null;
                case "elegir":
                    using (var o = new OpenFileDialog { Title = "Añadir al proyecto", Multiselect = true, Filter = "Vídeos, música e imágenes|*" + string.Join(";*", Medio.DelEditor) + "|Todos los archivos|*.*" })
                        return o.ShowDialog(Ventana) == DialogResult.OK ? await Registrar(o.FileNames) : new object[0];
                case "soltados": return await Registrar(archivos ?? new List<string>());
                case "rebuscar":
                    using (var o = new OpenFileDialog { Title = "¿Dónde está ahora?" })
                    {
                        if (o.ShowDialog(Ventana) != DialogResult.OK) return null;
                        var m = D.Dic((await Registrar(new[] { o.FileName }))[0]);
                        if (m.ContainsKey("error")) throw new Aviso((string)m["error"]);
                        lock (rutas) rutas[S("medio")] = o.FileName;
                        return m;
                    }
                case "copia": await HacerCopia(R()); return true;
                case "separar": await Separar(R()); return true;
                case "cancelarTrabajo": Cancelar(); Subs.Cancelar(); if (motorDesdeAqui) Descargador.CancelarInstalacion(); return true;
                case "procesar": return await Procesar(R(), S("clave"), S("voz"), S("limpia"), S("filtro"));
                case "bajarHay": case "bajarMotor": case "buscarYt": case "bajar": case "bajarCancelar": case "guardarSeparado": return await Bajar(que, d);
                case "verArchivo": Explorador(R()); return null;
                case "verRuta": Explorador(S("ruta")); return null;
                case "abrirRuta": if (S("ruta") == ultimaSalida && File.Exists(ultimaSalida) && !EnPrueba) Process.Start(new ProcessStartInfo(ultimaSalida) { UseShellExecute = true }); return null;
                case "elegirCarpeta":
                    using (var o = new FolderBrowserDialog { SelectedPath = Carpeta, Description = "¿Dónde se guardan los vídeos?" })
                    {
                        if (o.ShowDialog(Ventana) != DialogResult.OK) return null;
                        Carpeta = o.SelectedPath; return Carpeta;
                    }
                case "elegirTexto":
                    using (var o = new OpenFileDialog { Title = "Abrir subtítulos", Filter = "Subtítulos|*.srt;*.vtt|Todos|*.*" })
                        return o.ShowDialog(Ventana) == DialogResult.OK ? LeerTexto(o.FileName) : null;
                case "guardarTexto":
                    using (var o = new SaveFileDialog { Title = "Guardar subtítulos", FileName = Nombre(S("nombre")), InitialDirectory = Carpeta, Filter = "Subtítulos|*.srt" })
                    {
                        if (o.ShowDialog(Ventana) != DialogResult.OK) return false;
                        File.WriteAllText(o.FileName, S("texto"), new UTF8Encoding(true)); return true;
                    }
                case "guardar":
                    {
                        var r = RutaP(S("pid")); Salvar(r, false); Escribir(r, S("json"));
                        if (S("mini") != "") File.WriteAllBytes(Path.ChangeExtension(r, ".jpg"), Convert.FromBase64String(S("mini")));
                        return true;
                    }
                case "abrir":
                    {
                        var r = RutaP(S("pid")); if (!File.Exists(r)) throw new Aviso("ese proyecto ya no está");
                        var ms = new List<object>(); object rec = null; if (LeerP(r) == null) rec = Rescatar(r); else Salvar(r, false); var json = File.ReadAllText(r);
                        foreach (var mo in D.Arr(D.Get(D.Dic(Js.DeserializeObject(json)), "medios")))
                        {
                            var m = D.Dic(mo); string mid = D.Str(D.Get(m, "id")), ruta = D.Str(D.Get(m, "ruta")) ?? ""; bool esta = File.Exists(ruta);
                            if (esta) { lock (rutas) rutas[mid] = ruta; Tocar(ruta); }
                            ms.Add(new Dictionary<string, object> { ["id"] = mid, ["esta"] = esta, ["copia"] = esta && Copia(ruta) != null, ["separado"] = esta && Separado(ruta) });
                        }
                        File.SetLastWriteTime(r, DateTime.Now);   // el último abierto es el que vuelve la próxima vez
                        return new Dictionary<string, object> { ["json"] = json, ["medios"] = ms, ["recuperado"] = rec };
                    }
                case "proyectos": return await Task.Run(() => ListaProyectos());
                case "versiones": { var r = RutaP(S("pid")); return await Task.Run(() => (object)CopiasDe(r).Select(f => new { f, p = LeerP(f.FullName) }).Where(x => x.p != null).Select(x => new Dictionary<string, object> { ["id"] = x.f.Name, ["t"] = Ms(x.f.LastWriteTimeUtc), ["dur"] = Dura(x.p), ["n"] = D.Arr(D.Get(x.p, "items")).Length }).ToList()); }
                case "volver":
                    {
                        var r = RutaP(S("pid")); var c = CopiasDe(r).FirstOrDefault(f => f.Name == S("copia")); if (c == null || LeerP(c.FullName) == null) throw new Aviso("esa copia ya no está");
                        var txt = File.ReadAllText(c.FullName); Salvar(r, true); Escribir(r, txt); return true;
                    }
                case "copiarProyecto":
                    {
                        var r = RutaP(S("pid")); var p = D.Dic(Js.DeserializeObject(File.ReadAllText(r))); var nid = Guid.NewGuid().ToString("N").Substring(0, 12);
                        p["id"] = nid; p["nombre"] = D.Str(D.Get(p, "nombre")) + " (copia)"; File.WriteAllText(RutaP(nid), Js.Serialize(p), new UTF8Encoding(false));
                        if (File.Exists(Path.ChangeExtension(r, ".jpg"))) File.Copy(Path.ChangeExtension(r, ".jpg"), Path.ChangeExtension(RutaP(nid), ".jpg"));
                        return nid;
                    }
                case "borrarProyecto":
                    for (int i = 0; ; i++)   // la lista puede estar leyéndolo justo ahora
                        try { foreach (var e in new[] { ".jpg", ".json" }) File.Delete(Path.ChangeExtension(RutaP(S("pid")), e)); if (Directory.Exists(DirCopias(RutaP(S("pid"))))) Directory.Delete(DirCopias(RutaP(S("pid"))), true); return true; }
                        catch (IOException) when (i < 10) { await Task.Delay(100); }   // los vídeos del usuario no se tocan
                case "expEmpezar": return ExpEmpezar(S("nombre"), S("carpeta"), S("ext"));
                case "expFin": return await ExpFin(d);
                case "expCancelar": Cancelar(); CerrarTrozos(true); return true;
                case "ventana": Ventana?.Orden(S("v")); return null;
                case "cerrado": Ventana?.CerrarYa(); return null;
                case "clasico": Editor.Mostrar(); return null;
                default: throw new Exception("encargo desconocido: " + que);
            }
        }
        // el motor de vídeos (ffmpeg...) desde el propio editor, con su barra
        static bool motorDesdeAqui;
        static async Task InstalarMotor()
        {
            if (HayMotor) return; if (Descargador.EstaOcupado && !Descargador.Instalando) throw new Aviso("el Descargador está trabajando: espera a que acabe");
            motorDesdeAqui = true;
            try
            {
                if (!Descargador.Instalando) Descargador.InstalarMotor(false);
                while (Descargador.Instalando) { Enviar("avance", new Dictionary<string, object> { ["pct"] = Descargador.Avance, ["txt"] = Descargador.Detalle }); await Task.Delay(200); }
            }
            finally { motorDesdeAqui = false; }
            if (!HayMotor) throw new Aviso(Descargador.UltimoError != "" ? "No se ha podido instalar: " + Descargador.UltimoError : "cancelado");
            lock (haciendo) fallan.Clear();
        }
        static string RutaP(string pid) => Regex.IsMatch(pid ?? "", @"^[\w-]{1,60}$") ? Path.Combine(Proyectos, pid + ".json") : throw new Exception("proyecto raro");
        // --- copias de seguridad: proyectos\copias\<id>\<fecha>.json, una cada 5 minutos mientras se guarda, las 10 últimas ---
        static double Ms(DateTime utc) => (utc - new DateTime(1970, 1, 1)).TotalMilliseconds;
        static double Dura(Dictionary<string, object> p) => D.Arr(D.Get(p, "items")).Select(D.Dic).Select(i => D.Num(D.Get(i, "pos")) + D.Num(D.Get(i, "dur"))).DefaultIfEmpty(0).Max();
        static string DirCopias(string r) => Path.Combine(Proyectos, "copias", Path.GetFileNameWithoutExtension(r));
        static List<FileInfo> CopiasDe(string r) { var d = new DirectoryInfo(DirCopias(r)); return d.Exists ? d.GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).ToList() : new List<FileInfo>(); }
        // el proyecto, o null si el archivo está dañado (vacío, a medias, lleno de ceros...)
        static Dictionary<string, object> LeerP(string r)
        {
            try { var p = Js.DeserializeObject(File.ReadAllText(r)) as Dictionary<string, object>; return p != null && new[] { "items", "pistas", "medios" }.All(k => D.Get(p, k) is object[]) ? p : null; }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return null; }
        }
        // hasta que no está escrito del todo en el disco no sustituye al de antes (si se va la luz, queda uno entero)
        static void Escribir(string r, string json)
        {
            var tmp = r + ".tmp"; using (var f = new FileStream(tmp, FileMode.Create)) { var b = new UTF8Encoding(false).GetBytes(json); f.Write(b, 0, b.Length); f.Flush(true); }
            if (File.Exists(r)) File.Replace(tmp, r, null); else File.Move(tmp, r);
        }
        static void Salvar(string r, bool ya)
        {
            try
            {
                if (!File.Exists(r)) return; var l = CopiasDe(r); if (!ya && l.Count > 0 && Math.Abs((DateTime.UtcNow - l[0].LastWriteTimeUtc).TotalMinutes) < 5 || LeerP(r) == null) return;
                Directory.CreateDirectory(DirCopias(r)); var c = Path.Combine(DirCopias(r), DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".json"); File.Copy(r, c, true); File.SetLastWriteTimeUtc(c, DateTime.UtcNow);
                foreach (var f in CopiasDe(r).Skip(10)) f.Delete();
            }
            catch (Exception ex) { App.Log("editor copia de seguridad", ex); }   // sin copia, pero se guarda igual
        }
        // dañado: vuelve la última copia buena (el dañado se aparta, no se borra)
        static object Rescatar(string r)
        {
            var c = CopiasDe(r).FirstOrDefault(f => LeerP(f.FullName) != null); if (c == null) throw new Aviso("ese proyecto se ha dañado y no hay ninguna copia");
            File.Copy(r, Path.Combine(DirCopias(r), "danado.mal"), true); Escribir(r, File.ReadAllText(c.FullName)); return Ms(c.LastWriteTimeUtc);
        }
        static object ListaProyectos()
        {
            var l = new List<object>();
            foreach (var f in new DirectoryInfo(Proyectos).GetFiles("*.json").OrderByDescending(x => x.LastWriteTime))
                try
                {
                    var p = LeerP(f.FullName); var mini = Path.ChangeExtension(f.FullName, ".jpg"); string mal = ""; if (p == null) { p = CopiasDe(f.FullName).Select(x => LeerP(x.FullName)).FirstOrDefault(x => x != null); mal = p == null ? "si" : "copia"; }   // dañado: se enseña igual
                    double dur = p == null ? 0 : Dura(p);
                    l.Add(new Dictionary<string, object> { ["id"] = Path.GetFileNameWithoutExtension(f.Name), ["nombre"] = p == null ? "Proyecto dañado" : D.Str(D.Get(p, "nombre")), ["mal"] = mal, ["dur"] = dur, ["tocado"] = (f.LastWriteTimeUtc - new DateTime(1970, 1, 1)).TotalMilliseconds, ["mini"] = File.Exists(mini) ? Convert.ToBase64String(File.ReadAllBytes(mini)) : "" });
                }
                catch (Exception ex) { App.Log("editor proyecto " + f.Name, ex); }
            return l;
        }
        static string LeerTexto(string r) { var b = File.ReadAllBytes(r); try { return new UTF8Encoding(false, true).GetString(b); } catch { return Encoding.Default.GetString(b); } }
        static string Nombre(string n) { n = Regex.Replace(n ?? "", "[\\\\/:*?\"<>|\\x00-\\x1f]", " ").Trim().TrimEnd('.'); return n == "" ? "vídeo" : n.Length > 120 ? n.Substring(0, 120) : n; }
        static string Carpeta
        {
            get { try { var c = File.ReadAllText(Path.Combine(Datos, "carpeta.txt")).Trim(); if (Directory.Exists(c)) return c; } catch { } return Util.Carpeta(); }
            set { try { File.WriteAllText(Path.Combine(Datos, "carpeta.txt"), value); } catch { } }
        }
        static void Explorador(string r) { if (!EnPrueba && File.Exists(r)) Process.Start("explorer.exe", $"/select,\"{r}\""); }

        // ---------- procesos ----------
        static Process proceso; static volatile bool cancelado; static bool exportando;   // el trabajo largo (uno a la vez)
        static Process Nuevo(string exe, IEnumerable<string> args)
        {
            var p = new ProcessStartInfo(exe, Util.Args(args)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            p.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; p.EnvironmentVariables["PYTHONUTF8"] = "1";
            return new Process { StartInfo = p };
        }
        static void Matar(Process p) { try { if (p != null && !p.HasExited) using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", $"/T /F /PID {p.Id}") { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit(8000); } catch { } }
        static void Cancelar() { cancelado = true; Matar(proceso); }
        static async Task Largo(string exe, List<string> args, double dur, string txt, string carpeta = null, double desde = 0, double hasta = 1)
        {
            if (proceso != null) throw new Aviso("ya hay otro trabajo en marcha: espera a que acabe");
            cancelado = false; var err = new List<string>(); int visto = 0;
            using (var p = Nuevo(exe, args))
            {
                if (carpeta != null) p.StartInfo.WorkingDirectory = carpeta;
                proceso = p; string det = txt; double pct = 0;
                try
                {
                    p.OutputDataReceived += (s, e) =>
                    {
                        var l = e.Data; if (l == null) return; Match m;
                        if ((m = Regex.Match(l, @"^out_time_(us|ms)=(\d+)")).Success) { if (dur > 0) pct = Math.Min(1, double.Parse(m.Groups[2].Value, Inv) / 1e6 / dur); }
                        else if (l.StartsWith("C00LPCT|")) pct = Util.Num(l.Substring(8));
                        else if ((m = Regex.Match(l, @"^C00LIA\|([^|]*)\|(.*)$")).Success) { pct = Util.Num(m.Groups[1].Value); det = m.Groups[2].Value; }
                        else if (l.StartsWith("C00LLOG|")) det = l.Substring(8); else if (l.StartsWith("C00LINFO|")) det = l.Substring(9);
                        if (unchecked(App.Ahora - visto) > 120) { visto = App.Ahora; Enviar("avance", new Dictionary<string, object> { ["pct"] = desde + (hasta - desde) * Math.Max(0, Math.Min(1, pct)), ["txt"] = det }); }
                    };
                    p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) lock (err) err.Add(e.Data.Trim()); };
                    p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                    await Task.Run(() => p.WaitForExit());
                    if (cancelado) throw new Aviso("cancelado");
                    if (p.ExitCode != 0) throw new Exception(string.Join(" | ", err.Skip(Math.Max(0, err.Count - 3))));
                }
                finally { proceso = null; }
            }
        }
        // ffmpeg corto de fondo (copias, miniaturas, ondas): dos a la vez. Escribe en un temporal y lo renombra al acabar
        static readonly SemaphoreSlim Turno = new SemaphoreSlim(2);
        static async Task<string> Ff(string salida, params string[] args)
        {
            await Turno.WaitAsync();
            var tmp = Path.Combine(Path.GetDirectoryName(salida), "_" + Guid.NewGuid().ToString("N").Substring(0, 8) + Path.GetExtension(salida));
            try
            {
                return await Task.Run(() =>
                {
                    using (var p = Nuevo(Motor.Ff, new[] { "-y", "-nostdin", "-v", "error" }.Concat(args).Concat(new[] { tmp })))
                    {
                        p.Start(); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                        var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEnd(); p.WaitForExit();
                        if (p.ExitCode != 0 || !File.Exists(tmp) || new FileInfo(tmp).Length == 0) throw new Aviso(e.Trim().Split('\n').LastOrDefault() ?? "ffmpeg ha fallado");
                        if (File.Exists(salida)) File.Delete(salida); File.Move(tmp, salida); return salida;
                    }
                });
            }
            finally { Turno.Release(); try { File.Delete(tmp); } catch { } }
        }
        // lo que Edge no abre: una copia buena (sirve también para exportar). Los GIF, en WebM para no perder la transparencia
        static async Task HacerCopia(string r)
        {
            if (Copia(r) != null) return;
            var i = await Task.Run(() => Info(r)); var b = Base(r) + "_copia"; const string par = "scale=trunc(iw/2)*2:trunc(ih/2)*2";
            if (i.Tipo == "imagen") await Ff(b + ".png", "-i", r, "-frames:v", "1");
            else if (i.Tipo == "audio") await Ff(b + ".m4a", "-i", r, "-vn", "-c:a", "aac", "-b:a", "256k");
            else if (Path.GetExtension(r).ToLowerInvariant() == ".gif") await Ff(b + ".webm", "-i", r, "-an", "-vf", par, "-c:v", "libvpx-vp9", "-pix_fmt", "yuva420p", "-crf", "18", "-b:v", "0", "-g", "15", "-auto-alt-ref", "0", "-row-mt", "1", "-cpu-used", "4");
            else await Ff(b + ".mp4", "-i", r, "-map", "0:v:0", "-map", "0:a:0?", "-vf", par, "-c:v", "libx264", "-preset", "veryfast", "-crf", "18", "-g", "30", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart");
        }
        static readonly HashSet<string> haciendo = new HashSet<string>(), fallan = new HashSet<string>();
        // miniatura, tira u onda: si no está, se hace por detrás y se avisa a la página
        static string Derivado(string clase, string id)
        {
            var r = RutaDe(id); if (r == null || !File.Exists(r)) return null;
            var sal = Base(r) + "_" + clase + (clase == "onda" ? ".bin" : ".jpg"); if (File.Exists(sal)) return sal;
            lock (haciendo) { if (fallan.Contains(sal) || !haciendo.Add(sal)) return null; }
            Task.Run(async () =>
            {
                try
                {
                    var i = Info(r);
                    if (clase == "onda")
                    {
                        var raw = await Ff(sal + ".raw", "-i", r, "-vn", "-ac", "1", "-ar", "4000", "-f", "s16le");
                        var p = EdiOnda.Picos(File.ReadAllBytes(raw), 200).Select(x => (byte)Math.Min(255, x * 255)).ToArray(); File.Delete(raw); File.WriteAllBytes(sal, p);
                    }
                    else
                    {
                        var a = new List<string>(); bool im = i.Tipo == "imagen", tira = clase == "tira"; int n = im ? 1 : (int)Math.Max(4, Math.Min(120, i.Dur * 1.5)); double paso = Math.Max(0.02, i.Dur / n);
                        if (tira && !im && i.Dur > 120) a.AddRange(new[] { "-skip_frame", "nokey" });
                        if (!tira && !im) a.AddRange(new[] { "-ss", Math.Min(i.Dur * 0.2, 5).ToString("0.###", Inv) });
                        a.AddRange(new[] { "-i", r, "-an" });
                        var cubre = tira ? "scale=96:54:force_original_aspect_ratio=increase,crop=96:54" : "scale=224:126:force_original_aspect_ratio=increase,crop=224:126";
                        a.AddRange(new[] { "-vf", tira && !im ? $"fps={(1 / paso).ToString("0.######", Inv)}:round=up,{cubre},tile={n}x1" : cubre, "-frames:v", "1", "-q:v", "4" });
                        await Ff(sal, a.ToArray());
                    }
                    Enviar("lista", new Dictionary<string, object> { ["medio"] = id, ["clase"] = clase });
                }
                catch (Exception ex) { lock (haciendo) fallan.Add(sal); App.Log("editor " + clase, ex); }
                finally { lock (haciendo) haciendo.Remove(sal); }
            });
            return null;
        }
        static async Task Separar(string r)
        {
            if (Separado(r)) return;
            EdiIa.Escribir();
            if (!EdiIa.Lista())
            {
                if (EdiIa.Instalando || Taller.InstalandoKit != null) throw new Aviso("la IA ya se está instalando (Ajustes > Descargas): espera a que acabe");
                EdiIa.Instalando = true;
                try
                {
                await Largo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"),
                    new List<string> { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", EdiIa.Instalador, "-Dir", EdiIa.Dir, "-Paquetes", EdiIa.Paquetes, "-Modelos", EdiIa.Modelos, "-Marca", "voz.ok" }, 0, $"primera vez: bajando la IA (~{EdiIa.Mb} MB, solo una vez)…");
                    Taller.IaRota = false;   // el instalador la ha probado
                }
                catch (Aviso) { throw; }
                catch (Exception ex) { App.Log("editor IA", ex); throw new Aviso("no se ha podido instalar la IA: " + Taller.ExplicarIa(ex.Message.Split(new[] { " | " }, StringSplitOptions.None))); }
                finally { EdiIa.Instalando = false; }
                if (!EdiIa.Lista()) throw new Aviso("no se ha podido instalar la IA. ¿Hay internet?");
            }
            string b = Base(r), v = b + "_voz.wav", m = b + "_musica.wav", tv = b + "_v.tmp.wav", tm = b + "_m.tmp.wav";
            try
            {
                await Largo(EdiIa.Python, new List<string> { EdiIa.Trabajador, "voz", Path.Combine(EdiIa.Dir, "modelos", EdiIa.Modelo), Motor.Ff, r, tv, tm }, 0, "separando la voz y la música…");
                if (!File.Exists(tv) || !File.Exists(tm)) throw new Aviso("la IA no ha dejado los archivos");
                File.Delete(v); File.Delete(m); File.Move(tv, v); File.Move(tm, m); Gratis.Avisar("Voz y música separadas.");
            }
            finally { File.Delete(tv); File.Delete(tm); }
        }

        // ---------- exportar: la página manda el vídeo a trozos; aquí se le pone el sonido ----------
        static FileStream trozos; static string trozosRuta = "", salida = "", ultimaSalida = "";
        static void CerrarTrozos(bool borrar) { lock (Cerrojo) { try { trozos?.Dispose(); } catch { } trozos = null; if (borrar && trozosRuta != "") { try { File.Delete(trozosRuta); } catch { } trozosRuta = ""; } if (borrar) exportando = false; } }
        static readonly object Cerrojo = new object();
        static object ExpEmpezar(string nombre, string carpeta, string ext)
        {
            if (!new[] { "mp4", "gif", "mp3", "wav" }.Contains(ext)) throw new Exception("tipo raro: " + ext);
            if (proceso != null) throw new Aviso("ya hay otro trabajo en marcha");
            CerrarTrozos(true); var c = Directory.Exists(carpeta) ? carpeta : Carpeta; nombre = Nombre(nombre); int n = 1;
            do { salida = Path.Combine(c, nombre + (n == 1 ? "" : $" ({n})") + "." + ext); n++; } while (File.Exists(salida));
            foreach (var v in Directory.GetFiles(Datos, "exp_*.mp4")) try { File.Delete(v); } catch { }
            exportando = true;
            if (ext == "mp4" || ext == "gif") { trozosRuta = Path.Combine(Datos, "exp_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mp4"); trozos = new FileStream(trozosRuta, FileMode.Create, FileAccess.ReadWrite); }
            return Path.GetFileName(salida);
        }
        static string RutaFiltro(string r) => r.Replace('\\', '/').Replace(":", "\\\\:").Replace("'", "\\\\\\'").Replace(" ", "\\ ").Replace(",", "\\,").Replace("[", "\\[").Replace("]", "\\]").Replace(";", "\\;");
        static async Task<object> ExpFin(Dictionary<string, object> d)
        {
            var tmp = new List<string>();
            try
            {
                CerrarTrozos(false); string ext = D.Str(D.Get(d, "ext")), filtro = D.Str(D.Get(d, "filtro")), sal = salida; double dur = D.Num(D.Get(d, "dur"));
                string Tmp(string e) { var r = Path.Combine(Datos, "exp_" + Guid.NewGuid().ToString("N").Substring(0, 8) + e); tmp.Add(r); return r; }
                bool vid = ext == "mp4", gif = ext == "gif"; var a = new List<string> { "-y", "-nostdin", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1" };
                if (gif)
                {
                    int w = D.Int(D.Get(d, "w")), fps = D.Int(D.Get(d, "fps"));
                    a.AddRange(new[] { "-i", trozosRuta, "-vf", $"fps={fps},split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4", "-loop", "0", sal });
                }
                else
                {
                    int bas = 0; if (vid) { a.AddRange(new[] { "-i", trozosRuta }); bas = 1; }
                    var ent = new List<string>(); var idx = new List<int>(); string ini = "";
                    foreach (var eo in D.Arr(D.Get(d, "entradas")))
                    {
                        var e = D.Dic(eo); var r = RutaDe(D.Str(D.Get(e, "medio"))) ?? throw new Aviso("falta un archivo del proyecto"); var voz = D.Str(D.Get(e, "voz"));
                        var pr = D.Str(D.Get(e, "pr")) ?? "";
                        if (Regex.IsMatch(pr, "^[0-9a-z]{8,40}$")) r = Procesado(r, pr);
                        else if (voz == "solovoz" || voz == "sinvoz") r = Base(r) + (voz == "solovoz" ? "_voz.wav" : "_musica.wav");
                        if (!File.Exists(r)) throw new Aviso($"no encuentro «{Path.GetFileName(r)}»");
                        int k = ent.IndexOf(r); if (k < 0) { k = ent.Count; ent.Add(r); }
                        idx.Add(k);
                    }
                    // un archivo usado varias veces: se reparte con asplit (cada salida de ffmpeg se puede usar una vez)
                    var veces = new Dictionary<int, int>();
                    for (int k = 0; k < ent.Count; k++) { int n = idx.Count(x => x == k); if (n > 1) ini += $"[{k + bas}:a:0]asplit={n}" + string.Concat(Enumerable.Range(0, n).Select(q => $"[e{k}_{q}]")) + ";\n"; }
                    for (int q = idx.Count - 1; q >= 0; q--)
                    {
                        int k = idx[q], n = idx.Count(x => x == k); veces.TryGetValue(k, out var u); veces[k] = u + 1;
                        filtro = filtro.Replace($"[ENT{q}:a:0]", n > 1 ? $"[e{k}_{u}]" : $"[{k + bas}:a:0]");
                    }
                    int o = 0; var ords = D.Arr(D.Get(d, "ordenes")); for (o = ords.Length - 1; o >= 0; o--) { var r = Tmp(".cmd"); File.WriteAllText(r, D.Str(ords[o]), new UTF8Encoding(false)); filtro = filtro.Replace("ORDENES" + o + ",", RutaFiltro(r) + ","); }
                    foreach (var r in ent) a.AddRange(new[] { "-i", r });
                    var fr = Tmp(".txt"); File.WriteAllText(fr, ini + filtro, new UTF8Encoding(false)); a.AddRange(new[] { "-/filter_complex", fr });
                    double cabe = D.Num(D.Get(d, "cabe"), 0);
                    if (vid && cabe > 0) { await QueQuepa(a, sal, dur, cabe, D.Num(D.Get(d, "bv")), D.Num(D.Get(d, "ba")), Path.Combine(Datos, "exp_pasadas_" + Guid.NewGuid().ToString("N").Substring(0, 8))); a = null; }
                    else if (vid) a.AddRange(new[] { "-map", "0:v:0", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", sal });
                    else a.AddRange(ext == "mp3" ? new[] { "-map", "[a]", "-c:a", "libmp3lame", "-b:a", "320k", sal } : new[] { "-map", "[a]", "-c:a", "pcm_s16le", sal });
                }
                try { if (a != null) await Largo(Motor.Ff, a, dur, "mezclando el sonido…"); } catch { try { File.Delete(sal); } catch { } throw; }
                if (!File.Exists(sal)) throw new Aviso("ffmpeg no ha dejado el archivo");
                ultimaSalida = sal; Gratis.Avisar("Vídeo exportado: " + Path.GetFileName(sal));
                return new Dictionary<string, object> { ["ruta"] = sal, ["nombre"] = Path.GetFileName(sal), ["tam"] = Util.Tam(new FileInfo(sal).Length) };
            }
            finally { CerrarTrozos(true); foreach (var r in tmp) try { File.Delete(r); } catch { } }
        }

        // QUE QUEPA EN X MB: x264 en dos pasadas (reparte los bits mejor que la gráfica). Se mide lo que sale y, si se pasa, se repite con menos
        static async Task QueQuepa(List<string> entradas, string sal, double dur, double bytes, double bv, double ba, string pasadas)
        {
            string N(double v) => ((long)v).ToString(Inv); var pre = dur > 600 ? "veryfast" : dur > 180 ? "fast" : "medium"; if (!(bv > 0) || !(ba > 0)) throw new Exception("sin calidad");
            try
            {
                await Largo(Motor.Ff, new List<string> { "-y", "-nostdin", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1", "-i", trozosRuta, "-an", "-c:v", "libx264", "-preset", pre, "-pix_fmt", "yuv420p", "-b:v", N(bv), "-pass:v", "1", "-passlogfile:v", pasadas, "-f", "null", "NUL" }, dur, "ajustando el tamaño (1 de 2)…", null, 0, 0.4);
                for (int vez = 1; ; vez++)
                {
                    var a = new List<string>(entradas); a.AddRange(new[] { "-map", "0:v:0", "-map", "[a]", "-c:v", "libx264", "-preset", pre, "-pix_fmt", "yuv420p", "-b:v", N(bv), "-maxrate", N(bv * 2.5), "-bufsize", N(bv * 4), "-pass:v", "2", "-passlogfile:v", pasadas, "-c:a", "aac", "-b:a", N(ba), "-movflags", "+faststart", sal });
                    await Largo(Motor.Ff, a, dur, vez == 1 ? "ajustando el tamaño (2 de 2)…" : "se pasaba un poco: otra vez con menos…", null, 0.4, 1);
                    long sale = new FileInfo(sal).Length; if (sale <= bytes) return;
                    if (vez >= 4) throw new Aviso("no hay manera de que quepa: prueba con más MB o con un trozo más corto");
                    bv = Math.Max(20000, (bytes * 0.97 - (sale - bv * dur / 8)) * 8 / dur);
                }
            }
            finally { foreach (var f in Directory.GetFiles(Path.GetDirectoryName(pasadas), Path.GetFileName(pasadas) + "*")) try { File.Delete(f); } catch { } }
        }

        // ---------- el servidor de 127.0.0.1 ----------
        static string clave = "";
        static string Servidor()
        {
            var b = new byte[16]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
            clave = string.Concat(b.Select(x => x.ToString("x2")));
            CerrarServidores(); string url = null;
            // Edge solo abre 6 conexiones a la vez por dirección y cada <video> se queda con una: con muchos vídeos se atascaba.
            // Por eso hay varias puertas: la primera da la página y el resto se reparten los vídeos (motor.js, puerta)
            for (int intento = 0; servidores.Count < 13 && intento < 60; intento++)
            {
                int puerto; var t = new TcpListener(IPAddress.Loopback, 0); t.Start(); puerto = ((IPEndPoint)t.LocalEndpoint).Port; t.Stop();
                var s = new HttpListener { IgnoreWriteExceptions = true }; s.Prefixes.Add($"http://127.0.0.1:{puerto}/");
                try { s.Start(); } catch (Exception) { continue; }
                servidores.Add(s); _ = Escuchar(s); if (url == null) { origen = $"http://127.0.0.1:{puerto}"; url = $"{origen}/{clave}/app/index.html"; } else puertas.Add($"http://127.0.0.1:{puerto}");
            }
            return url ?? throw new Exception("no se ha podido abrir el servidor interno");
        }
        static readonly List<HttpListener> servidores = new List<HttpListener>(); static readonly List<string> puertas = new List<string>(); static string origen = "";
        static void CerrarServidores() { foreach (var s in servidores) try { s.Close(); } catch { } servidores.Clear(); puertas.Clear(); }
        static async Task Escuchar(HttpListener s)
        {
            while (s.IsListening)
            {
                HttpListenerContext c; try { c = await s.GetContextAsync().ConfigureAwait(false); } catch { break; }
                _ = Task.Run(async () =>
                {
                    try { await Responder(c); }
                    catch (HttpListenerException) { }   // la página ha dejado de leer (normal al saltar en un vídeo)
                    catch (ObjectDisposedException) { }
                    catch (Exception ex) { App.Log("editor servidor", ex); try { c.Response.StatusCode = 500; } catch { } }
                    finally { try { c.Response.Close(); } catch { } }
                });
            }
        }
        static string TipoMime(string r) => Path.GetExtension(r).ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8", ".css" => "text/css; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".mjs" => "text/javascript; charset=utf-8", ".mp4" => "video/mp4", ".m4v" => "video/mp4", ".mov" => "video/mp4", ".webm" => "video/webm", ".mkv" => "video/x-matroska",
            ".mp3" => "audio/mpeg", ".m4a" => "audio/mp4", ".wav" => "audio/wav", ".flac" => "audio/flac", ".ogg" => "audio/ogg", ".opus" => "audio/ogg", ".aac" => "audio/aac", ".png" => "image/png", ".jpg" => "image/jpeg", ".jpeg" => "image/jpeg", ".webp" => "image/webp", ".bmp" => "image/bmp", _ => "application/octet-stream"
        };
        static async Task Responder(HttpListenerContext c)
        {
            var q = c.Request; var r = c.Response; var p = q.Url.AbsolutePath.Split(new[] { '/' }, 4); r.Headers["Cache-Control"] = "no-store"; r.Headers["X-Content-Type-Options"] = "nosniff";
            r.Headers["Access-Control-Allow-Origin"] = origen; r.Headers["Access-Control-Expose-Headers"] = "Content-Range, Content-Length, Accept-Ranges"; r.Headers["Access-Control-Allow-Headers"] = "range"; r.Headers["Access-Control-Max-Age"] = "86400"; if (q.HttpMethod == "OPTIONS") { r.StatusCode = 204; return; }
            if (p.Length < 3 || p[1] != clave) { r.StatusCode = 404; return; }
            string resto = p.Length > 3 ? Uri.UnescapeDataString(p[3]) : "", f = null;
            switch (p[2])
            {
                case "app": { var b = Path.GetFullPath(Pagina) + "\\"; f = Path.GetFullPath(Path.Combine(b, resto)); if (!f.StartsWith(b, StringComparison.OrdinalIgnoreCase)) f = null; break; }
                case "m": f = RutaDe(resto); break;
                case "p": { var m = RutaDe(resto); f = m == null ? null : Copia(m); break; }
                case "v": case "s": { var m = RutaDe(resto); f = m == null ? null : Base(m) + (p[2] == "v" ? "_voz.wav" : "_musica.wav"); break; }
                case "pr": { var x = resto.Split('~'); var m = x.Length == 2 && Regex.IsMatch(x[1], "^[0-9a-z]{8,40}$") ? RutaDe(x[0]) : null; f = m == null ? null : Procesado(m, x[1]); break; }
                case "niv": { var m = RutaDe(resto); f = m == null ? null : RutaNiveles(m); break; }
                case "gol": { var m = RutaDe(resto); f = m == null ? null : RutaGolpes(m); break; }
                case "voz" when q.HttpMethod == "POST":   // lo que se graba con el micro: un WAV que hace la página. Es del usuario: no se borra solo
                    {
                        object j;
                        try
                        {
                            string bas = Path.Combine(Sub("grabaciones"), "Mi voz " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss")), sal = bas + ".wav"; for (int n = 2; File.Exists(sal); n++) sal = $"{bas} ({n}).wav";
                            using (var s = File.Create(sal)) await q.InputStream.CopyToAsync(s); j = Uno(sal);
                        }
                        catch (Exception ex) { App.Log("editor grabar voz", ex); j = new Dictionary<string, object> { ["error"] = "No se ha podido guardar tu voz: " + Red.Explicar(ex) }; }
                        var b = Encoding.UTF8.GetBytes(Js.Serialize(j)); r.ContentType = "application/json; charset=utf-8"; r.ContentLength64 = b.Length; await r.OutputStream.WriteAsync(b, 0, b.Length); return;
                    }
                case "tira": case "onda": case "mini": f = Derivado(p[2], resto); break;
                case "trozo" when q.HttpMethod == "POST":
                    {
                        var ms = new MemoryStream(); await q.InputStream.CopyToAsync(ms); long pos = long.Parse(q.QueryString["pos"], Inv);
                        lock (Cerrojo) { if (trozos == null) { r.StatusCode = 409; return; } trozos.Position = pos; ms.Position = 0; ms.CopyTo(trozos); }
                        r.StatusCode = 204; return;
                    }
                case "sonido" when q.HttpMethod == "POST":   // un efecto de sonido hecho en la página: se guarda una vez y se reutiliza
                    {
                        var sal = Path.Combine(Sub("sonidos"), Nombre(q.QueryString["n"]) + ".wav"); var ms = new MemoryStream(); await q.InputStream.CopyToAsync(ms);
                        if (!File.Exists(sal)) { var tmp = sal + "." + Guid.NewGuid().ToString("N") + ".tmp"; File.WriteAllBytes(tmp, ms.ToArray()); try { File.Move(tmp, sal); } catch (IOException) { File.Delete(tmp); } }
                        var b = Encoding.UTF8.GetBytes(Js.Serialize(Uno(sal))); r.ContentType = "application/json; charset=utf-8"; r.ContentLength64 = b.Length; await r.OutputStream.WriteAsync(b, 0, b.Length); return;
                    }
                case "foto" when q.HttpMethod == "POST":
                case "captura" when q.HttpMethod == "POST":
                    {
                        object j;
                        try
                        {
                            bool foto = p[2] == "foto"; string dirf = foto ? Sub("fotos") : Carpeta, bas = foto ? "fotograma " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") : Nombre(q.QueryString["n"]), sal; int n = 1;
                            do { sal = Path.Combine(dirf, bas + (n == 1 ? "" : $" ({n})") + ".png"); n++; } while (File.Exists(sal));
                            using (var s = File.Create(sal)) await q.InputStream.CopyToAsync(s);
                            j = foto ? Uno(sal) : new Dictionary<string, object> { ["ruta"] = sal, ["nombre"] = Path.GetFileName(sal) };
                        }
                        catch (Exception ex) { App.Log("editor foto", ex); j = new Dictionary<string, object> { ["error"] = "No se ha podido guardar: " + ex.Message }; }
                        var b = Encoding.UTF8.GetBytes(Js.Serialize(j)); r.ContentType = "application/json; charset=utf-8"; r.ContentLength64 = b.Length; await r.OutputStream.WriteAsync(b, 0, b.Length); return;
                    }
            }
            if (f == null || !File.Exists(f)) { r.StatusCode = 404; return; }
            using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536, true))
            {
                long tot = s.Length, a = 0, z = tot - 1; r.ContentType = TipoMime(f); r.Headers["Accept-Ranges"] = "bytes";
                var m = Regex.Match(q.Headers["Range"] ?? "", @"^bytes=(\d*)-(\d*)$");
                if (m.Success && (m.Groups[1].Value != "" || m.Groups[2].Value != ""))
                {
                    if (m.Groups[1].Value == "") a = Math.Max(0, tot - long.Parse(m.Groups[2].Value)); else { a = long.Parse(m.Groups[1].Value); if (m.Groups[2].Value != "") z = Math.Min(z, long.Parse(m.Groups[2].Value)); }
                    if (a >= tot || a > z) { r.StatusCode = 416; r.Headers["Content-Range"] = $"bytes */{tot}"; return; }
                    r.StatusCode = 206; r.Headers["Content-Range"] = $"bytes {a}-{z}/{tot}";
                }
                r.ContentLength64 = z - a + 1; if (q.HttpMethod == "HEAD") return;
                s.Position = a; var buf = new byte[131072]; long q2 = z - a + 1;
                while (q2 > 0) { int n = await s.ReadAsync(buf, 0, (int)Math.Min(buf.Length, q2)); if (n <= 0) break; await r.OutputStream.WriteAsync(buf, 0, n); q2 -= n; }
            }
        }
    }

    // la ventana: sin marco de Windows (la cabecera es la de la página) pero se puede agrandar por los bordes
    public class VentanaEditor : Form
    {
        bool seguro; const int Borde = 5;
        public VentanaEditor()
        {
            Text = "c00lgui · Editor de vídeo"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; BackColor = Tema.F; MinimumSize = new Size(900, 560); Padding = new Padding(Borde); ShowInTaskbar = !EditorNuevo.EnPrueba;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var sc = App.Panel != null && !App.Panel.IsDisposed && App.Panel.Visible ? Screen.FromControl(App.Panel) : Screen.PrimaryScreen; var wa = sc.WorkingArea; float k = DeviceDpi / 96f;
            Size = new Size((int)Math.Min(wa.Width * 0.92, 1500 * k), (int)Math.Min(wa.Height * 0.92, 900 * k));
            Location = EditorNuevo.EnPrueba ? new Point(-5000, 100) : new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
        }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.Style |= 0x20000 | 0x10000; return c; } }   // minimizar y maximizar desde la barra de tareas
        protected override bool ShowWithoutActivation => EditorNuevo.EnPrueba;
        public void Orden(string v)
        {
            if (v == "min") WindowState = FormWindowState.Minimized;
            else if (v == "cerrar") Close();
            else if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else WindowState = FormWindowState.Maximized;
        }
        protected override void OnResize(EventArgs e) { Padding = new Padding(WindowState == FormWindowState.Maximized ? 0 : Borde); base.OnResize(e); }
        public void CerrarYa() { seguro = true; try { Close(); Dispose(); } catch { } }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // primero la página guarda el proyecto (contesta «cerrado»); si no contesta en 4 s, se cierra igual
            if (!seguro && e.CloseReason == CloseReason.UserClosing && EditorNuevo.Vista != null && EditorNuevo.Vista.Listo)
            {
                e.Cancel = true; EditorNuevo.Enviar("cerrar", null);
                if (!EditorNuevo.Trabajando) { var t = new System.Windows.Forms.Timer { Interval = 4000 }; t.Tick += (s, a) => { t.Dispose(); if (!IsDisposed && !EditorNuevo.Trabajando) CerrarYa(); }; t.Start(); }
                return;
            }
            base.OnFormClosing(e);
        }
        [StructLayout(LayoutKind.Sequential)] struct MINMAX { public Point r, tam, pos, min, max; }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x24)   // WM_GETMINMAXINFO: maximizada no tapa la barra de tareas (en cualquier monitor)
            {
                base.WndProc(ref m); var s = Screen.FromHandle(Handle); var i = (MINMAX)Marshal.PtrToStructure(m.LParam, typeof(MINMAX));
                i.pos = new Point(s.WorkingArea.X - s.Bounds.X, s.WorkingArea.Y - s.Bounds.Y); i.tam = new Point(s.WorkingArea.Width, s.WorkingArea.Height); i.max = new Point(Math.Max(i.max.X, i.tam.X), Math.Max(i.max.Y, i.tam.Y)); Marshal.StructureToPtr(i, m.LParam, true); return;
            }
            base.WndProc(ref m);
            if (m.Msg == 0x84 && (int)m.Result == 1 && WindowState == FormWindowState.Normal)
            {
                long l = m.LParam.ToInt64(); var p = PointToClient(new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF))); int e = Borde * 2;
                bool iz = p.X < e, de = p.X >= Width - e, ar = p.Y < e, ab = p.Y >= Height - e;
                int h = ar && iz ? 13 : ar && de ? 14 : ab && iz ? 16 : ab && de ? 17 : iz ? 10 : de ? 11 : ar ? 12 : ab ? 15 : 1; m.Result = (IntPtr)h;
            }
        }
    }
}
