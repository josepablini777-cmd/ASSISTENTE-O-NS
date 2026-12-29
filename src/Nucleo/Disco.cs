// =====================================================================
//  Disco: mira qué hay en un disco y cuánto ocupa (la ventana es Herramientas\MiDisco.cs).
//  - Solo lee nombres y tamaños, sin administrador, con varios hilos de poca prioridad. No sigue atajos (junctions) ni cuenta
//    lo que OneDrive solo tiene en la nube. Los archivos «hueco» (sparse) y comprimidos cuentan lo que ocupan de verdad.
//  - Cada carpeta lleva su clase (Windows, programas, juegos, tuyo): se hereda de la de arriba salvo en las rutas de «marcas».
//  - SePuede(ruta) decide qué se puede borrar: SOLO archivos del usuario. Nada de Windows, programas, juegos, AppData, OneDrive ni c00lgui.
//  - Borrar = a la Papelera (Windows pregunta él si algo no cabe en ella). Un juego nunca se borra: se abre su desinstalador.
//  En pruebas: EXE_DIS_RAIZ = carpeta que hace de disco C:, y EXE_DIS_PAPELERA = carpeta que hace de Papelera.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Exe
{
    public static class Disco
    {
        public enum Clase { Tuyo, Juegos, Programas, Windows }
        public class Nodo
        {
            public string Nombre; public Nodo Padre; public List<Nodo> Hijos; public long Tam, Sueltos, Sistema, Videos, Fotos; public int Archivos; public DateTime Fecha; public Clase Clase; public bool SinPermiso;
            public string Ruta => Padre == null ? Nombre : Path.Combine(Padre.Ruta, Nombre);
        }
        public class Archivo { public string Ruta; public long Tam; public DateTime Fecha; public Clase Clase; public bool Nube; }
        public class Juego { public string Nombre, De = "", Quitar = "", Jugar = "", Foto = ""; public List<string> Rutas = new List<string>(); public DateTime? Jugado; public long Tam; public bool Programa; }
        public class Resultado
        {
            public Nodo Raiz; public List<Archivo> Grandes; public List<Juego> Juegos; public long Total, Libre; public int SinPermiso, Archivos; public double Segundos;
            public long Usado => Total - Libre;
            public long De(Clase c) { long t = 0; void Ver(Nodo n) { if (n.Clase == c) t += n.Sueltos - n.Sistema; if (c == Clase.Windows) t += n.Sistema; if (n.Hijos != null) foreach (var h in n.Hijos) Ver(h); } Ver(Raiz); return t; }
        }
        public const long Grande = 50L << 20;

        // ---------- sitios ----------
        static string Falsa => Environment.GetEnvironmentVariable("EXE_DIS_RAIZ") ?? "";
        static string PapeleraFalsa => Environment.GetEnvironmentVariable("EXE_DIS_PAPELERA") ?? "";
        public static bool Prueba => Falsa != "";
        static string Sis => Prueba ? Falsa.TrimEnd('\\') : Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)).TrimEnd('\\');
        public static string Perfil => Prueba ? Sis + @"\Users\jugador" : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        public static string Descargas
        {
            get
            {
                if (!Prueba) try { if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out var p) == 0) { var r = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return r; } } catch { }
                return Perfil + @"\Downloads";
            }
        }
        static string Datos => Prueba ? Perfil + @"\AppData\Local" : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        static string Roaming => Prueba ? Perfil + @"\AppData\Roaming" : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        static string Windows_ => Prueba ? Sis + @"\Windows" : Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        public static string Temporal => Prueba ? Datos + @"\Temp" : Path.Combine(Datos, "Temp");
        static string Limpia(string r) => Path.GetFullPath(r).TrimEnd('\\');
        static bool Dentro(string r, string de) => r.Equals(de, StringComparison.OrdinalIgnoreCase) || r.StartsWith(de + "\\", StringComparison.OrdinalIgnoreCase);
        /// los discos de dentro del PC ("C:\", "D:\"…)
        public static string[] Discos() => Prueba ? new[] { Falsa } : DriveInfo.GetDrives().Where(d => { try { return d.DriveType == DriveType.Fixed && d.IsReady; } catch { return false; } }).Select(d => d.Name).ToArray();

        // ---------- qué se puede borrar ----------
        static List<string> prohibidas, nubes; static List<string> juegosRutas = new List<string>();
        static void Preparar()
        {
            if (prohibidas != null) return; var l = new List<string>();
            foreach (var n in new[] { "Windows", "Program Files", "Program Files (x86)", "ProgramData", "Recovery", "$Recycle.Bin", "System Volume Information", "$WinREAgent", "Boot", "EFI", "PerfLogs", "inetpub", "XboxGames", "Riot Games", "Games", @"Users\Default", @"Users\Public" }) l.Add(Sis + "\\" + n);
            l.Add(Perfil + @"\AppData"); l.Add(Windows_); l.Add(Limpia(App.Raiz));
            nubes = new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }.Select(v => Prueba ? null : Environment.GetEnvironmentVariable(v)).Where(x => !string.IsNullOrEmpty(x)).Concat(new[] { Perfil + @"\OneDrive" }).Select(Limpia).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            prohibidas = l.Select(Limpia).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        /// "" = se puede. Si no, por qué no
        public static string PorQueNo(string ruta)
        {
            Preparar(); string r; try { r = Limpia(ruta); } catch { return "no se puede tocar"; }
            if (r.Length < 4 || Path.GetPathRoot(r).TrimEnd('\\').Equals(r, StringComparison.OrdinalIgnoreCase) || r.Equals(Sis, StringComparison.OrdinalIgnoreCase)) return "es el disco entero";
            foreach (var n in nubes) if (Dentro(r, n)) return "está en OneDrive: se borraría también de la nube";
            foreach (var j in juegosRutas) if (Dentro(r, j)) return "es de un juego: desinstálalo en JUEGOS";
            foreach (var p in prohibidas) if (Dentro(r, p)) return p.Equals(Limpia(App.Raiz), StringComparison.OrdinalIgnoreCase) ? "es de c00lgui" : "es de Windows o de un programa";

            // las carpetas de siempre (Descargas, Documentos…) no; lo de dentro sí
            var usuarios = Sis + @"\Users"; var padre = Path.GetDirectoryName(r) ?? "";
            if (r.Equals(usuarios, StringComparison.OrdinalIgnoreCase) || padre.Equals(usuarios, StringComparison.OrdinalIgnoreCase)) return r.Equals(usuarios, StringComparison.OrdinalIgnoreCase) ? "es una carpeta de Windows" : "es la carpeta de un usuario";
            if (Dentro(r, usuarios) && !Dentro(r, Limpia(Perfil))) return "es de otro usuario";
            if (r.Equals(Limpia(Descargas), StringComparison.OrdinalIgnoreCase)) return "es una carpeta de Windows (lo de dentro sí se puede)";
            foreach (var p in prohibidas.Concat(juegosRutas).Concat(nubes)) if (Dentro(p, r)) return "dentro hay cosas de Windows, de un juego, de OneDrive o de c00lgui";
            if (!Prueba) foreach (var f in new[] { Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic }) { var c = Environment.GetFolderPath(f); if (c != "" && r.Equals(Limpia(c), StringComparison.OrdinalIgnoreCase)) return "es una carpeta de Windows (lo de dentro sí se puede)"; }
            if (padre.Equals(Limpia(Perfil), StringComparison.OrdinalIgnoreCase) && Path.GetFileName(r).StartsWith("NTUSER", StringComparison.OrdinalIgnoreCase)) return "es de Windows";
            try
            {
                var a = File.GetAttributes(r); if ((a & FileAttributes.System) != 0) return "es de Windows"; if ((a & FileAttributes.ReparsePoint) != 0) return "es un atajo a otra carpeta";
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException) { return "ya no está"; }
            catch { return "no tengo permiso"; }
            return "";
        }
        /// carpetas con punto delante de tu usuario (.cache, .gradle…): son tuyas y se pueden borrar, pero las usa algún programa
        public static bool DeUnPrograma(string ruta) => ruta.StartsWith(Perfil + "\\.", StringComparison.OrdinalIgnoreCase);
        public static bool SePuede(string ruta) => PorQueNo(ruta) == "";

        // ---------- juegos y programas ----------
        static string Vdf(string t, string k) { var m = Regex.Match(t, "\"" + k + "\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value.Replace(@"\\", @"\") : ""; }
        static string Reg(RegistryKey b, string k, string v) { try { using (var r = b.OpenSubKey(k)) return r?.GetValue(v) as string ?? ""; } catch { return ""; } }
        // la de pie, si está; Steam las guarda sueltas o, desde 2025, en subcarpetas y a veces con el idioma detrás
        static string CaratulaSteam(string d)
        {
            try { if (!Directory.Exists(d)) return ""; var l = Directory.GetFiles(d, "library_*.jpg", SearchOption.AllDirectories); foreach (var q in new[] { "library_600x900", "library_capsule", "library_header" }) { var f = l.FirstOrDefault(x => Path.GetFileName(x).StartsWith(q)); if (f != null) return f; } var h = Path.Combine(d, "header.jpg"); return File.Exists(h) ? h : ""; } catch { return ""; }
        }
        public static List<Juego> BuscarJuegos()
        {
            var l = new List<Juego>(); var ya = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Juego Mas(string nombre, string de, string quitar, DateTime? jugado, bool prog, params string[] rutas)
            {
                var rr = rutas.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => { try { return Limpia(x.Trim('"', ' ')); } catch { return null; } }).Where(x => x != null && x.Length > 3 && Directory.Exists(x) && !ya.Contains(x)).ToList();
                if (rr.Count == 0 || string.IsNullOrWhiteSpace(nombre)) return new Juego(); foreach (var x in rr) ya.Add(x);
                var ju = new Juego { Nombre = nombre.Trim(), De = de, Quitar = quitar, Jugado = jugado, Rutas = rr, Programa = prog }; l.Add(ju); return ju;
            }
            void Cada(string dir, string de, string quitar) { try { if (Directory.Exists(dir)) foreach (var d in Directory.GetDirectories(dir)) if (!Path.GetFileName(d).Equals("GameSave", StringComparison.OrdinalIgnoreCase)) Mas(Path.GetFileName(d), de, quitar, null, false, d); } catch { } }
            void Con(Action a) { try { a(); } catch (Exception ex) { App.Log("disco juegos", ex); } }
            // Steam: sus fichas dicen el nombre y cuándo jugaste
            Con(() =>
            {
                var st = Prueba ? Sis + @"\Program Files (x86)\Steam" : Reg(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath").Replace('/', '\\'); if (st == "") return;
                var bibl = new List<string> { st }; var lf = Path.Combine(st, @"steamapps\libraryfolders.vdf");
                if (File.Exists(lf) && !Prueba) foreach (Match m in Regex.Matches(File.ReadAllText(lf), "\"path\"\\s+\"([^\"]+)\"")) bibl.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                foreach (var b in bibl.Select(Limpia).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var sa = b + @"\steamapps"; if (!Directory.Exists(sa)) continue;
                    foreach (var f in Directory.GetFiles(sa, "appmanifest_*.acf"))
                    {
                        var t = File.ReadAllText(f); var id = Vdf(t, "appid"); if (id == "" || id == "228980" || !id.All(char.IsDigit)) continue;
                        long.TryParse(Vdf(t, "LastPlayed"), out var lp); var ins = Vdf(t, "installdir"); if (ins == "") continue;
                        var nom = Vdf(t, "name"); if (nom == "" || nom.StartsWith("appid_")) nom = ins;   // a veces Steam no apunta el nombre
                        var js = Mas(nom, "Steam", "steam://uninstall/" + id, lp > 86400 * 365 ? DateTimeOffset.FromUnixTimeSeconds(lp).LocalDateTime : (DateTime?)null, false, sa + @"\common\" + ins, sa + @"\workshop\content\" + id, sa + @"\downloading\" + id); js.Jugar = "steam://rungameid/" + id;
                        js.Foto = CaratulaSteam(st + @"\appcache\librarycache\" + id);
                    }
                }
            });
            if (!Prueba)
            {
                Con(() =>
                {
                    var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests"); if (!Directory.Exists(d)) return;
                    foreach (var f in Directory.GetFiles(d, "*.item")) { var j = Json.Leer(f) as Dictionary<string, object>; if (j == null) continue; string V(string k) => j.TryGetValue(k, out var o) ? o as string ?? "" : ""; var je = Mas(V("DisplayName"), "Epic Games", "com.epicgames.launcher://library", null, false, V("InstallLocation")); if (V("AppName") != "") je.Jugar = "com.epicgames.launcher://apps/" + (V("CatalogNamespace") != "" && V("CatalogItemId") != "" ? Uri.EscapeDataString(V("CatalogNamespace") + ":" + V("CatalogItemId") + ":" + V("AppName")) : Uri.EscapeDataString(V("AppName"))) + "?action=launch&silent=true"; }
                });
                Con(() => { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games")) if (k != null) foreach (var s in k.GetSubKeyNames()) { var jg = Mas(Reg(k, s, "gameName"), "GOG", "ms-settings:appsfeatures", null, false, Reg(k, s, "path")); var ex = Reg(k, s, "exe"); if (File.Exists(ex)) jg.Jugar = ex; } });
            }
            const string Apps = "ms-settings:appsfeatures";
            Cada(Sis + @"\XboxGames", "Xbox", Apps); Cada(Sis + @"\Riot Games", "Riot", Apps); Cada(Sis + @"\Program Files\EA Games", "EA", Apps); Cada(Sis + @"\Program Files (x86)\Ubisoft\Ubisoft Game Launcher\games", "Ubisoft", Apps); Cada(Sis + @"\Program Files\Epic Games", "Epic Games", "com.epicgames.launcher://library");
            var mc = Mas("Minecraft", "Mojang", "", null, false, Roaming + @"\.minecraft"); if (Directory.Exists(Datos + @"\Packages\Microsoft.4297127D64EC6_8wekyb3d8bbwe")) mc.Jugar = @"shell:AppsFolder\Microsoft.4297127D64EC6_8wekyb3d8bbwe!Minecraft";
            var rb = Mas("Roblox", "Roblox", Apps, null, false, Datos + @"\Roblox"); if (!Prueba) using (var k = Registry.ClassesRoot.OpenSubKey("roblox")) if (k != null) rb.Jugar = "roblox://"; Cada(Sis + @"\Games", "carpeta Games", Apps);
            // lo demás instalado
            if (!Prueba) foreach (var (b, k) in new[] { (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"), (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"), (Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall") })
                Con(() =>
                {
                    using (var r = b.OpenSubKey(k)) if (r != null) foreach (var s in r.GetSubKeyNames())
                    {
                        var donde = Reg(r, s, "InstallLocation"); if (donde == "") continue; string d; try { d = Limpia(donde.Trim('"', ' ')); } catch { continue; }
                        // fuera los que dicen una carpeta de todos, o una que contiene (o está en) otra ya apuntada
                        if (d.Count(c => c == '\\') < 2 || Dentro(d, Windows_) || Dentro(Windows_, d) || l.Any(x => x.Rutas.Any(y => Dentro(y, d) || Dentro(d, y)))) continue;
                        Mas(Reg(r, s, "DisplayName"), "programa", Apps, null, true, d);
                    }
                });
            return l;
        }

        // ---------- mirar ----------
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Dato
        {
            public uint Atr; public uint Cr1, Cr2, Ac1, Ac2, Wr1, Wr2; public uint TamA, TamB; public uint R0, R1;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Nombre; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string Corto;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr FindFirstFileEx(string f, int nivel, out Dato d, int op, IntPtr z, int fl);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool FindNextFile(IntPtr h, out Dato d);
        [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint GetCompressedFileSize(string f, out uint alto);
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint fl, IntPtr t, out IntPtr p);
        static string Larga(string r) => r.StartsWith(@"\\") ? r : @"\\?\" + r;
        static DateTime Hora(uint b, uint a) { long t = (long)a << 32 | b; try { return t <= 0 ? DateTime.MinValue : DateTime.FromFileTimeUtc(t).ToLocalTime(); } catch { return DateTime.MinValue; } }
        static readonly HashSet<string> exVideo = new HashSet<string>(".mp4 .mkv .avi .mov .wmv .webm .flv .m4v .mpg .mpeg .ts .m2ts .3gp .vob".Split(' '), StringComparer.OrdinalIgnoreCase), exFoto = new HashSet<string>(".jpg .jpeg .png .gif .bmp .webp .heic .raw .cr2 .nef .tif .tiff .psd .mp3 .wav .flac .m4a .ogg .aac .wma .opus".Split(' '), StringComparer.OrdinalIgnoreCase);
        public static bool EsVideo(string r) { try { return exVideo.Contains(Path.GetExtension(r)); } catch { return false; } }

        public static long Visto; public static int VistosN;   // para el porcentaje, mientras mira
        public static Task<Resultado> Mirar(string raiz, CancellationToken ct) => Task.Run(() =>
        {
            var t0 = System.Diagnostics.Stopwatch.StartNew(); Visto = 0; VistosN = 0; prohibidas = null; Preparar();
            var res = new Resultado { Juegos = BuscarJuegos() }; juegosRutas = res.Juegos.Where(j => !j.Programa).SelectMany(j => j.Rutas).ToList();
            var marcas = new Dictionary<string, Clase>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in new[] { "Program Files", "Program Files (x86)", "ProgramData" }) marcas[Sis + "\\" + n] = Clase.Programas; marcas[Limpia(Perfil + @"\AppData")] = Clase.Programas;
            foreach (var n in new[] { "Windows", "Recovery", "$Recycle.Bin", "System Volume Information", "$WinREAgent", "PerfLogs", "inetpub" }) marcas[Sis + "\\" + n] = Clase.Windows;
            foreach (var j in res.Juegos) foreach (var x in j.Rutas) marcas[x] = j.Programa ? Clase.Programas : Clase.Juegos;
            var rz = raiz.TrimEnd('\\'); var raizN = res.Raiz = new Nodo { Nombre = rz + "\\" };
            if (Prueba) { res.Total = 200L << 20; res.Libre = 10L << 20; } else { var di = new DriveInfo(rz + "\\"); res.Total = di.TotalSize; res.Libre = di.TotalFreeSpace; }
            var pila = new Stack<(Nodo n, string ruta)>(); pila.Push((raizN, rz)); int activos = 0; var grandes = new List<Archivo>(); int sin = 0;
            void Hilo()
            {
                var subs = new List<(Nodo, string)>();
                while (!ct.IsCancellationRequested)
                {
                    (Nodo n, string ruta) c;
                    lock (pila) { while (pila.Count == 0) { if (activos == 0) { Monitor.PulseAll(pila); return; } Monitor.Wait(pila, 200); if (ct.IsCancellationRequested) return; } c = pila.Pop(); activos++; }
                    try
                    {
                        subs.Clear(); var h = FindFirstFileEx(Larga(c.ruta + @"\*"), 1, out var d, 0, IntPtr.Zero, 2);   // sin nombres cortos y de muchos en muchos
                        if (h == new IntPtr(-1)) { if (Marshal.GetLastWin32Error() == 5) { c.n.SinPermiso = true; Interlocked.Increment(ref sin); } }
                        else
                        {
                            long suma = 0, sis = 0, vid = 0, fot = 0; int cuantos = 0;
                            do
                            {
                                if (d.Nombre == "." || d.Nombre == "..") continue; var at = (FileAttributes)d.Atr; bool atajo = (at & FileAttributes.ReparsePoint) != 0, nube = (d.Atr & 0x400000 | d.Atr & 0x1000) != 0;
                                if ((at & FileAttributes.Directory) != 0)
                                {
                                    if (atajo && (d.R0 == 0xA0000003 || d.R0 == 0xA000000C)) continue;   // junction o enlace: está contado en su sitio (OneDrive también es «reparse», pero ese sí)
                                    var r = c.ruta + "\\" + d.Nombre; var hijo = new Nodo { Nombre = d.Nombre, Padre = c.n, Clase = marcas.TryGetValue(r, out var cl) ? cl : c.n.Clase }; subs.Add((hijo, r)); continue;
                                }
                                if (atajo && d.R0 == 0xA000000C) continue;
                                long tam = (long)d.TamA << 32 | d.TamB; string ru = null;
                                if (nube) tam = 0;
                                else if (tam > 65536 && (at & (FileAttributes.SparseFile | FileAttributes.Compressed)) != 0) { uint b = GetCompressedFileSize(Larga(ru = c.ruta + "\\" + d.Nombre), out var a); if (b != 0xFFFFFFFF || Marshal.GetLastWin32Error() == 0) tam = (long)a << 32 | b; }
                                var fe = Hora(d.Wr1, d.Wr2); var cr = Hora(d.Cr1, d.Cr2); if (cr > fe) fe = cr; if (fe > c.n.Fecha) c.n.Fecha = fe;   // lo bajado guarda la fecha vieja del autor: vale la de cuando llegó
                                suma += tam; cuantos++;
                                var cla = c.n.Padre == null && (at & FileAttributes.System) != 0 ? Clase.Windows : c.n.Clase;   // pagefile, hiberfil…
                                if (cla != c.n.Clase) sis += tam; if (cla == Clase.Tuyo) { string ex = ""; int pt = d.Nombre.LastIndexOf('.'); if (pt >= 0) ex = d.Nombre.Substring(pt); if (exVideo.Contains(ex)) vid += tam; else if (exFoto.Contains(ex)) fot += tam; }
                                if (tam >= Grande || Prueba && tam >= 1 << 20) lock (grandes) grandes.Add(new Archivo { Ruta = ru ?? c.ruta + "\\" + d.Nombre, Tam = tam, Fecha = fe, Clase = cla });
                            } while (FindNextFile(h, out d));
                            FindClose(h); c.n.Sueltos = suma; c.n.Sistema = sis; c.n.Videos = vid; c.n.Fotos = fot; c.n.Archivos = cuantos; if (subs.Count > 0) c.n.Hijos = subs.Select(x => x.Item1).ToList();
                            Interlocked.Add(ref Visto, suma); Interlocked.Add(ref VistosN, cuantos);
                        }
                    }
                    catch (Exception ex) { App.Log("disco " + c.ruta, ex); }
                    lock (pila) { activos--; foreach (var s in subs) pila.Push(s); subs.Clear(); Monitor.PulseAll(pila); }
                }
            }
            var hilos = Enumerable.Range(0, Math.Max(2, Math.Min(6, Environment.ProcessorCount / 2))).Select(_ => { var t = new Thread(Hilo) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "disco" }; t.Start(); return t; }).ToList();
            foreach (var t in hilos) t.Join(); ct.ThrowIfCancellationRequested();
            Sumar(raizN); res.Grandes = grandes.OrderByDescending(a => a.Tam).ToList(); res.SinPermiso = sin; res.Archivos = VistosN;
            foreach (var j in res.Juegos) j.Tam = j.Rutas.Sum(x => Buscar(raizN, x)?.Tam ?? 0); Encoger.Cuentas(res); res.Juegos = res.Juegos.Where(j => j.Tam > 0).OrderByDescending(j => j.Tam).ToList();
            res.Segundos = t0.Elapsed.TotalSeconds; return res;
        });
        static void Sumar(Nodo n)
        {
            n.Tam = n.Sueltos; if (n.Hijos == null) return;
            foreach (var h in n.Hijos) { Sumar(h); n.Tam += h.Tam; n.Videos += h.Videos; n.Fotos += h.Fotos; n.Archivos += h.Archivos; if (h.Fecha > n.Fecha) n.Fecha = h.Fecha; }
            n.Hijos.Sort((a, b) => b.Tam.CompareTo(a.Tam));
        }
        public static Nodo Buscar(Nodo raiz, string ruta)
        {
            var b = raiz.Nombre.TrimEnd('\\'); if (!Dentro(ruta.TrimEnd('\\'), b)) return null; var n = raiz;
            foreach (var p in ruta.TrimEnd('\\').Substring(b.Length).Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries)) { n = n.Hijos?.FirstOrDefault(h => h.Nombre.Equals(p, StringComparison.OrdinalIgnoreCase)); if (n == null) return null; }
            return n;
        }
        /// una carpeta encogida (Encoger.cs) mide lo mismo pero ocupa menos
        public static void Encogido(Resultado r, string ruta, long menos)
        {
            var n = Buscar(r.Raiz, ruta); if (n == null || menos > n.Tam) return; n.Sueltos -= menos; for (var p = n; p != null; p = p.Padre) p.Tam -= menos;
            var j = r.Juegos.FirstOrDefault(x => x.Rutas.Any(y => y.Equals(ruta, StringComparison.OrdinalIgnoreCase))); if (j != null) j.Tam -= menos;
        }
        public static void Ajusta(Resultado r, Juego j, long menos) { if (menos != 0 && j.Rutas.Count > 0) Encogido(r, j.Rutas[0], menos); }
        /// quita de las cuentas algo que ya se ha borrado
        public static void Descontar(Resultado r, string ruta, long tam)
        {
            ruta = ruta.TrimEnd('\\'); var n = Buscar(r.Raiz, ruta); var padre = Buscar(r.Raiz, Path.GetDirectoryName(ruta) ?? ""); if (padre == null) return;
            long v = n?.Videos ?? (EsVideo(ruta) ? tam : 0), f = n?.Fotos ?? (exFoto.Contains(Path.GetExtension(ruta)) ? tam : 0);
            if (n != null) { tam = n.Tam; padre.Hijos.Remove(n); } else padre.Sueltos = Math.Max(0, padre.Sueltos - tam);
            for (var p = padre; p != null; p = p.Padre) { p.Tam = Math.Max(0, p.Tam - tam); p.Videos = Math.Max(0, p.Videos - v); p.Fotos = Math.Max(0, p.Fotos - f); }
            r.Grandes.RemoveAll(a => Dentro(a.Ruta, ruta));
        }

        /// lo que guardan los programas en tu usuario (AppData): suele ser mucho y no se ve en ningún sitio
        public static List<Nodo> DeProgramas(Nodo raiz) => new[] { "Local", "Roaming", "LocalLow" }.Select(x => Buscar(raiz, Perfil + @"\AppData\" + x)).Where(n => n?.Hijos != null).SelectMany(n => n.Hijos).Where(n => n.Clase != Clase.Juegos && n.Tam >= (Prueba ? 1 : 500) << 20).OrderByDescending(n => n.Tam).Take(25).ToList();

        // ---------- borrar ----------
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OpArchivo { public IntPtr hwnd; public uint f; public string de, a; public ushort fl; public bool cancelado; public IntPtr z; public string titulo; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref OpArchivo o);
        [StructLayout(LayoutKind.Sequential)] struct InfoPap { public int cb; public long tam, n; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string r, ref InfoPap i);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr h, string r, uint fl);
        /// manda a la Papelera. Devuelve true si ya no está en su sitio. Vuelve a mirar SePuede: es la última puerta
        public static bool APapelera(string ruta, IntPtr dueño)
        {
            if (!SePuede(ruta)) return false; ruta = Limpia(ruta);
            if (Prueba) { if (PapeleraFalsa == "") return false; Directory.CreateDirectory(PapeleraFalsa); var d = Path.Combine(PapeleraFalsa, Guid.NewGuid().ToString("N").Substring(0, 6) + "_" + Path.GetFileName(ruta)); if (Directory.Exists(ruta)) Directory.Move(ruta, d); else File.Move(ruta, d); return true; }
            return Mandar(ruta, dueño);
        }
        static bool Mandar(string ruta, IntPtr dueño)
        {
            // 0x40 a la Papelera, 0x10 sin preguntar, 0x4000 pero avisando si algo no cabe en ella y se iría para siempre
            var o = new OpArchivo { hwnd = dueño, f = 3, de = ruta + "\0\0", fl = 0x40 | 0x10 | 0x4000 }; int r = SHFileOperation(ref o);
            if (r != 0 || o.cancelado) { App.Log("disco papelera " + r + (o.cancelado ? " cancelado" : ""), new IOException("no se ha podido mandar a la Papelera")); }
            return !File.Exists(ruta) && !Directory.Exists(ruta);
        }
        public static (long tam, long n) Papelera(string disco)
        {
            if (Prueba) { if (!Directory.Exists(PapeleraFalsa)) return (0, 0); var f = new DirectoryInfo(PapeleraFalsa).GetFiles("*", SearchOption.AllDirectories); return (f.Sum(x => x.Length), f.Length); }
            try { var i = new InfoPap { cb = Marshal.SizeOf(typeof(InfoPap)) }; return SHQueryRecycleBin(disco, ref i) == 0 ? (i.tam, i.n) : (0, 0); } catch { return (0, 0); }
        }
        public static bool VaciarPapelera(string disco)
        {
            if (Prueba) { if (Directory.Exists(PapeleraFalsa)) Directory.Delete(PapeleraFalsa, true); return true; }
            return SHEmptyRecycleBin(IntPtr.Zero, disco, 1 | 2 | 4) == 0;
        }
        /// los temporales de más de una semana (ni creados ni cambiados desde entonces), sin entrar en atajos
        static void Temporales(DirectoryInfo d, DateTime antes, Action<FileInfo> cada)
        {
            FileSystemInfo[] l; try { l = d.GetFileSystemInfos(); } catch { return; }
            foreach (var x in l)
            {
                if ((x.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                if (x is DirectoryInfo s) Temporales(s, antes, cada); else if (x is FileInfo f) try { if (f.LastWriteTime < antes && f.CreationTime < antes) cada(f); } catch { }
            }
        }
        public static (long tam, int n) TamTemporales() { long t = 0; int n = 0; if (Directory.Exists(Temporal)) Temporales(new DirectoryInfo(Temporal), DateTime.Now.AddDays(-7), f => { t += f.Length; n++; }); return (t, n); }
        public static (long tam, int n) BorrarTemporales() { long t = 0; int n = 0; if (Directory.Exists(Temporal)) Temporales(new DirectoryInfo(Temporal), DateTime.Now.AddDays(-7), f => { long l = f.Length; try { f.Delete(); t += l; n++; } catch { } }); return (t, n); }   // los que estén en uso se quedan
    }
}
