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

        public static int Ahora => Environment.TickCount;

        // errores internos: se apuntan en %TEMP%\exe_errores.txt (el panel nunca enseña la ventana de error de .NET)
        public static void Log(string que, Exception ex = null)
        {
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "exe_errores.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {que} {ex}\r\n"); } catch { }
        }
    }
}
