// LO QUE HAY EN EL PC, para el buscador: los programas (los mismos del menú Inicio, también los de la Tienda), tus juegos y tus archivos.
// Solo nombres y rutas, en la memoria: no abre los archivos ni guarda la lista. Se mira al abrir el buscador y otra vez a los 10 minutos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static class Indice
    {
        public class Archivo { public string Nombre, Ruta, Llano; public bool Carpeta; }
        public class Programa { public string Nombre, Id, Llano; }
        public static List<Archivo> Archivos = new List<Archivo>(); public static List<Programa> Programas = new List<Programa>(); public static List<Disco.Juego> Juegos = new List<Disco.Juego>();
        static int mirado; static Task en; public static bool Mirando => en != null; public static event Action Listo; public static int Tardo; public static string PruebaCarpeta; const int Tope = 400000;
        static readonly HashSet<string> No = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "node_modules", ".git", "AppData", "__pycache__", "$RECYCLE.BIN", ".venv", "venv", "obj", ".gradle", ".cache" };

        // SOLO LO QUE UNA PERSONA BUSCARÍA (29/12, «siguen saliendo cosas raras»): 1) solo los tipos de archivo de esta lista, 2) no se entra en las tripas de un programa, de un proyecto de código, de una web guardada ni de una copia de c00lgui. La carpeta en sí y su .exe sí salen
        static readonly HashSet<string> Tipos = new HashSet<string>((".pdf .doc .docx .odt .rtf .txt .xls .xlsx .ods .csv .ppt .pptx .odp .epub .cbz .cbr .jpg .jpeg .png .gif .webp .bmp .heic .svg .psd .kra .xcf .ai .clip .mp4 .mkv .avi .mov .webm .wmv .m4v .mp3 .wav .flac .ogg .m4a .opus .aac .wma .mid .srt .lrc .zip .rar .7z .iso .torrent .exe .msi .lnk .url .html .htm " +
            ".blend .fbx .obj .stl .vrm .unitypackage .rbxl .rbxlx .rbxm .prproj .aep .flp .als .aup3 .ttf .otf .jar .mrpack .apk").Split(' '), StringComparer.OrdinalIgnoreCase);
        /// carpeta de un programa o de código: lo de dentro no es de la persona
        static bool Tripas(string d, FileSystemInfo[] l)
        {
            if (EsC00lgui(d)) return true; bool exe = false, dll = false;
            foreach (var x in l) { var n = x.Name.ToLowerInvariant(); switch (n) { case ".git": case "package.json": case "pyproject.toml": case "setup.py": case "requirements.txt": case "cargo.toml": case "cmakelists.txt": case "_internal": case "unityplayer.dll": return true; } if (n.EndsWith(".sln") || n.EndsWith(".slnx") || n.EndsWith(".csproj") || n.EndsWith(".vcxproj")) return true; exe |= n.EndsWith(".exe"); dll |= n.EndsWith(".dll"); }
            return exe && dll;
        }
        static bool WebGuardada(string n) => n.EndsWith("_files", StringComparison.OrdinalIgnoreCase) || n.EndsWith("_archivos", StringComparison.OrdinalIgnoreCase);
        static bool EsC00lgui(string d) => Directory.Exists(Path.Combine(d, "skins")) && Directory.Exists(Path.Combine(d, "dialogos")) && Directory.Exists(Path.Combine(d, "lore"));

        public static void Mirar(bool ya = false)
        {
            if (en != null || !ya && mirado != 0 && unchecked(App.Ahora - mirado) < 600000) return; var ctx = SynchronizationContext.Current; int t = App.Ahora;
            var tc = new TaskCompletionSource<bool>(); en = tc.Task;
            var h = new Thread(() =>
            {
                try { var p = Apps(); Programas = p; } catch (Exception ex) { App.Log("índice: programas", ex); }
                try { if (PruebaCarpeta == null) Juegos = Disco.BuscarJuegos().Where(j => !j.Programa && j.Jugar != "").GroupBy(j => j.Nombre, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList(); } catch (Exception ex) { App.Log("índice: juegos", ex); }
                try { Archivos = Recorrer(); } catch (Exception ex) { App.Log("índice: archivos", ex); }
                Tardo = unchecked(App.Ahora - t); mirado = App.Ahora | 1; en = null; tc.TrySetResult(true); if (ctx != null) ctx.Post(_ => Listo?.Invoke(), null);
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; h.SetApartmentState(ApartmentState.STA); h.Start();
        }
        static List<Archivo> Recorrer()
        {
            var raices = PruebaCarpeta != null ? new[] { PruebaCarpeta } : new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic }.Select(Environment.GetFolderPath).Concat(new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") }).Where(d => d != "" && Directory.Exists(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var l = new List<Archivo>(); var cola = new Queue<(string d, int n)>(raices.Select(r => (r, 0))); var vistas = new HashSet<string>(raices, StringComparer.OrdinalIgnoreCase);
            while (cola.Count > 0 && l.Count < Tope)
            {   // por capas: lo de arriba (lo que más se busca) entra seguro aunque se llegue al tope
                var (d, n) = cola.Dequeue();
                try
                {
                    var dentro = new DirectoryInfo(d).GetFileSystemInfos(); bool tripas = n > 0 && Tripas(d, dentro);
                    foreach (var x in dentro)
                    {
                        if ((x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue; bool c = (x.Attributes & FileAttributes.Directory) != 0; if (x.Name[0] == '.' || c && WebGuardada(x.Name) || tripas && (c || !x.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) || !c && !Tipos.Contains(x.Extension)) continue;
                        l.Add(new Archivo { Nombre = x.Name, Ruta = x.FullName, Llano = Temas.Llano(x.Name), Carpeta = c }); if (l.Count >= Tope) break;
                        if (c && n < 12 && !No.Contains(x.Name) && ((x.Attributes & FileAttributes.ReparsePoint) == 0 || EsNube(x)) && vistas.Add(x.FullName)) cola.Enqueue((x.FullName, n + 1));
                    }
                }
                catch (UnauthorizedAccessException) { } catch (IOException) { }
            }
            return l;
        }
        /// las carpetas de OneDrive también llevan la marca de los atajos, pero son de verdad (0x9000…A). Los atajos a otras carpetas no se siguen: se harían vueltas
        static bool EsNube(FileSystemInfo x) => x.FullName.IndexOf("OneDrive", StringComparison.OrdinalIgnoreCase) >= 0 && ((int)x.Attributes & 0x440000) != 0 | (x.Attributes & FileAttributes.Offline) != 0;
        /// shell:AppsFolder = «todas las aplicaciones» del menú Inicio
        static List<Programa> Apps()
        {
            var l = new List<Programa>(); var t = Type.GetTypeFromProgID("Shell.Application"); dynamic sh = Activator.CreateInstance(t); dynamic f = sh.NameSpace("shell:AppsFolder"); if (f == null) return l;
            foreach (dynamic it in f.Items()) { string n = it.Name, id = it.Path; if (string.IsNullOrEmpty(n) || string.IsNullOrEmpty(id) || id.StartsWith("http") || System.Text.RegularExpressions.Regex.IsMatch(n, @"uninstall|desinstalar|readme|manual|website|sitio web|release notes", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue; l.Add(new Programa { Nombre = n, Id = id, Llano = Temas.Llano(n) }); }
            return l;
        }

        /// 0 = empieza así, 1 = una palabra empieza así, 2 = lo lleva dentro; 9 = no
        public static int Nota(string llano, string[] ps)
        {
            int peor = 0; foreach (var p in ps) { int i = llano.IndexOf(p, StringComparison.Ordinal); if (i < 0) return 9; int n = i == 0 ? 0 : 2; while (n == 2 && i >= 0) { if (!char.IsLetterOrDigit(llano[i - 1])) { n = 1; break; } i = llano.IndexOf(p, i + 1, StringComparison.Ordinal); } if (n > peor) peor = n; } return peor;
        }
        public static List<Programa> BuscarProgramas(string t, int max) { var ps = Partes(t); return ps.Length == 0 ? new List<Programa>() : Programas.Select(p => (p, n: Nota(p.Llano, ps))).Where(x => x.n < (t.Length < 3 ? 2 : 9)).OrderBy(x => x.n).ThenBy(x => x.p.Nombre.Length).Take(max).Select(x => x.p).ToList(); }
        public static List<Archivo> BuscarArchivos(string t, int max, int peor = 2)
        {
            var ps = Partes(t); if (ps.Length == 0 || ps.All(p => p.Length < 2)) return new List<Archivo>(); var r = new List<(Archivo a, int n)>();
            foreach (var a in Archivos) { int n = Nota(a.Llano, ps); if (n <= peor) r.Add((a, n * 1000 + a.Ruta.Count(c => c == '\\') * 12 + a.Nombre.Length / 4 + (a.Carpeta ? -4 : 0))); }
            return r.OrderBy(x => x.n).Take(max).Select(x => x.a).ToList();
        }
        static string[] Partes(string t) => Temas.Llano(t).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
