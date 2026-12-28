// Estado global del programa: lo que en c00lgui.ps1 eran las variables $script: y las rutas.
// Todo lo que haya que compartir entre partes (panel, skins, herramientas) se busca aquí.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Exe
{
    public static class App
    {
        // carpeta con skins\ y dialogos\: la del .exe, o la primera de arriba que las tenga (para los exe de prueba en pruebas\bin)
        public static readonly string Raiz = BuscarRaiz();
        public static readonly Random Rnd = new Random();
        public static float K = 1.2f;              // escala de la pantalla × tamaño elegido (como $script:K)
        public static float DpiBase = 1f;
        // ¿puede sonar algo de las skins? (el ajuste Sonido, y que no esté puesto "No molestar")
        public static bool Sonido => Aj.Sonido && !NoMolestar.Activo;
        public static Ajustes Aj;
        public static Dictionary<string, Skin> Skins;      // en el orden del archivo
        public static List<string> OrdenSkins;
        public static Dictionary<string, Dictionary<string, string>> Grupos;   // grupo -> (skin -> de dónde viene)
        public static List<string> OrdenGrupos;
        public static Dictionary<string, List<string>> OrdenEnGrupo = new Dictionary<string, List<string>>();
        public static Dictionary<string, object> DatosExtra;   // tablas sueltas de skins.json (EnfosiTipos, SxSerif...)
        public static List<List<string[]>> Charlas = new List<List<string[]>>();   // cada charla: lista de [quién, qué dice]
        public static HashSet<string> Archivadas = new HashSet<string>();
        public static List<BotonDef> Botones;
        public static VentanaPanel Panel;           // la ventana principal (null hasta que se crea). OJO: no se llama Panel para no chocar con WinForms

        public static string Ruta(string rel) => string.IsNullOrEmpty(rel) ? null : Path.Combine(Raiz, rel);

        static string BuscarRaiz()
        {
            var d = AppDomain.CurrentDomain.BaseDirectory;
            for (var x = new DirectoryInfo(d); x != null; x = x.Parent)
                if (Directory.Exists(Path.Combine(x.FullName, "skins")) && Directory.Exists(Path.Combine(x.FullName, "dialogos"))) return x.FullName;
            return d;
        }

        // un elemento al azar de una lista (o "" si está vacía), como Azar
        public static string Azar(IList<string> l) => l == null || l.Count == 0 ? "" : l[Rnd.Next(l.Count)];
        public static T Azar<T>(IList<T> l) => l == null || l.Count == 0 ? default : l[Rnd.Next(l.Count)];

        /// los ms de un reloj propio. No se usa Environment.TickCount: a los 25 días de PC encendido (Windows «apaga» hibernando y no lo pone a cero)
        /// se vuelve negativo, y todo lo que compara horas se atasca: el panel no volvía a hablar
        public static int Ahora => (int)((10000000 + relojMs.ElapsedMilliseconds) & 0x7fffffff);
        static readonly System.Diagnostics.Stopwatch relojMs = System.Diagnostics.Stopwatch.StartNew();

        /// guarda un archivo del usuario de una vez: primero en otro y luego se cambia. Si se va la luz a medias, queda el de antes entero
        public static object LlaveEscribir => llaveEscribir; public static bool SinEscribir;   // al recuperar una copia: ya no se guarda nada hasta abrir otra vez
        /// leer algo del usuario. Si otro programa (antivirus, copia de seguridad) lo tiene cogido, espera medio segundo. Si ni así, da el error y se apunta: Escribir ya no lo pisa con los valores de serie
        public static string Leer(string ruta) => Cogido(ruta, () => File.ReadAllText(ruta, System.Text.Encoding.UTF8));
        public static string[] Lineas(string ruta) => Cogido(ruta, () => File.ReadAllLines(ruta, System.Text.Encoding.UTF8));
        static readonly HashSet<string> sinLeer = new HashSet<string>(StringComparer.OrdinalIgnoreCase); public static bool SinLeer(string ruta) { lock (sinLeer) return sinLeer.Contains(Path.GetFullPath(ruta)); }
        static T Cogido<T>(string ruta, Func<T> lee)
        {
            for (int i = 0; ; i++)
                try { var r = lee(); lock (sinLeer) sinLeer.Remove(Path.GetFullPath(ruta)); return r; }
                catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && !(ex is FileNotFoundException) && !(ex is DirectoryNotFoundException))
                { if (i >= 10) { lock (sinLeer) sinLeer.Add(Path.GetFullPath(ruta)); throw; } System.Threading.Thread.Sleep(50); }
        }
        public static void Escribir(string ruta, IEnumerable<string> lineas, System.Text.Encoding enc)
        {
            lock (llaveEscribir)
            {
                if (SinEscribir) return; if (SinLeer(ruta)) { Log("no se guarda, porque al abrir no se pudo leer: " + Path.GetFileName(ruta)); return; }
                var l = lineas.ToList(); var tmp = ruta + ".tmp";
                try
                {
                    using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write)) { using (var w = new StreamWriter(fs, enc, 4096, true)) foreach (var x in l) w.WriteLine(x); fs.Flush(true); }
                    for (int i = 0; ; i++) try { if (File.Exists(ruta)) File.Replace(tmp, ruta, null, true); else File.Move(tmp, ruta); break; } catch (Exception ex) when (i < 4 && File.Exists(tmp) && (ex is IOException || ex is UnauthorizedAccessException)) { System.Threading.Thread.Sleep(40); }   // cogido un momento por otro programa
                }
                catch (Exception) { try { File.Delete(tmp); } catch { } File.WriteAllLines(ruta, l, enc); }   // carpeta rara (red, OneDrive): como siempre
            }
        }
        static readonly object llaveEscribir = new object(), llaveLog = new object(); static string ultimoLog = ""; static int repes;

        // errores internos: se apuntan en %TEMP%\exe_errores.txt (el panel nunca enseña la ventana de error de .NET)
        public static void Log(string que, Exception ex = null)
        {
            try
            {
                lock (llaveLog)
                {
                    // el mismo error sin parar (al pintar, 25 veces por segundo) se apunta 5 veces y ya; y el archivo no pasa de 1 MB
                    var t = $"{que} {ex}"; if (t == ultimoLog) { if (++repes >= 5) return; } else { ultimoLog = t; repes = 0; }
                    var f = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); var fi = new FileInfo(f);
                    if (fi.Exists && fi.Length > 1 << 20) { var viejo = f + ".viejo"; File.Delete(viejo); File.Move(f, viejo); }
                    File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {t}\r\n");
                }
            }
            catch { }
        }
    }
}
