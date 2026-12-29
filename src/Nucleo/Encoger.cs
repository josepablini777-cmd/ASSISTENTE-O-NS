// =====================================================================
//  ENCOGER JUEGOS (29/12/2026, lo eligió el usuario; Mi disco > JUEGOS > ENCOGER JUEGOS). Los archivos ocupan menos y el juego los lee igual: es la compresión de Windows 10/11 para programas (la de «compact /exe»), sin administrador.
//  Se llama a Windows archivo a archivo (WofUtil.dll) y no a compact.exe: así se sabe por dónde va, se puede PARAR y no depende del idioma. Forma XPRESS16K: LZX gana algo más, pero le cuesta más al procesador mientras juegas.
//  LO QUE GANARÍAS no se inventa: se comprimen en memoria 300 trocitos al azar del juego, con las mismas cuentas que usa Windows. Lo ganado se mide en el disco.
//  NO SE TOCAN (PorQueNo): los que usan DirectStorage (leen el disco a su manera: irían peor o se cerrarían), los que llevan antitrampas, los que se cambian solos cada poco (Roblox, Minecraft, Xbox), los que se están actualizando y los abiertos.
//  Cuando un juego se actualiza, lo nuevo llega sin encoger: sale REPETIR. Con un juego abierto (cualquiera) se espera: esto gasta procesador.
//  Cada archivo se cambia entero o no se cambia (lo garantiza Windows): si se va la luz, no se queda a medias. Prueba: PARTES=e bash pruebas/disco.sh <carpeta nueva>. Nunca se prueba con un juego de verdad del usuario.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Exe
{
    public static class Encoger
    {
        /// lo que se sabe de un juego. Ganado = lo que ya ahorra; Puede = lo que ahorraría lo que queda sin encoger
        public class Ficha { public Disco.Juego J; public string No = ""; public bool Mirado; public long Tam, Ocupa, Ganado, Puede; public bool Merece => Puede > Tam / 33 && (Puede > 100L << 20 || Disco.Prueba); }
        class Arch { public string Ruta; public long Tam; public bool Ya; }
        public class Guardado { public Dictionary<string, long> Ganado = new Dictionary<string, long>(); }

        static Guardado datos; static readonly object cerrojo = new object();
        static Guardado D_ { get { lock (cerrojo) return datos ??= Almacen.Leer<Guardado>("encogidos.json"); } }
        static void Apunta(string carpeta, long ganado) { var d = D_; lock (cerrojo) { d.Ganado.TryGetValue(carpeta, out var antes); if (antes == ganado) return; if (ganado > 0) d.Ganado[carpeta] = ganado; else d.Ganado.Remove(carpeta); Almacen.Guardar("encogidos.json", d); } }
        /// «Mi disco» suma lo que miden los archivos; aquí se le resta lo que ya no ocupan
        public static void Cuentas(Disco.Resultado r) { KeyValuePair<string, long>[] l; var d = D_; lock (cerrojo) l = d.Ganado.ToArray(); foreach (var k in l) Disco.Encogido(r, k.Key, k.Value); }

        // ---------- cuáles no ----------
        static readonly string[] Anti = { "easyanticheat", "battleye", "beservice", "eaanticheat", "vgk.sys", "gameguard", "nprotect", "punkbuster", "xigncode", "mhyprot", "equ8", "anticheatexpert", "nteprotect" };
        static readonly HashSet<string> Prietos = new HashSet<string>(("mp4 m4v mkv webm avi mov wmv bik bk2 usm ogg ogv opus mp3 m4a aac wma flac wem jpg jpeg png webp gif zip rar 7z gz xz zst lz4 br jar apk cab msi pdf docx xlsx").Split(' ').Select(x => "." + x), StringComparer.OrdinalIgnoreCase);
        static string Quieto(Disco.Juego j) => j.De == "Roblox" || j.Nombre == "Roblox" ? "se actualiza solo cada pocos días" : j.De == "Mojang" ? "tus mundos cambian todo el rato: no serviría" : j.De == "Xbox" ? "Windows protege los juegos de Xbox" : j.De == "Riot" ? "lleva antitrampas: mejor no tocarlo" : "";
        static string Steam(Disco.Juego j)
        {
            var m = Regex.Match(j.Quitar ?? "", @"^steam://uninstall/(\d+)$"); if (!m.Success) return "";
            foreach (var r in j.Rutas) { int i = r.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase); if (i < 0) continue; var f = r.Substring(0, i) + @"\steamapps\appmanifest_" + m.Groups[1].Value + ".acf"; try { var s = Regex.Match(File.ReadAllText(f), "\"StateFlags\"\\s+\"(\\d+)\""); if (s.Success && s.Groups[1].Value != "4") return "Steam lo está actualizando o le falta algo"; } catch { } return ""; }
            return "";
        }
        static bool Ntfs(string r) { try { return new DriveInfo(Path.GetPathRoot(r)).DriveFormat.Equals("NTFS", StringComparison.OrdinalIgnoreCase); } catch { return false; } }
        public static bool Abierto(Disco.Juego j)
        {
            var de = j.Rutas.Select(r => r.TrimEnd('\\') + "\\").ToList();
            foreach (var p in Process.GetProcesses()) using (p) { var h = OpenProcess(0x1000, false, p.Id); if (h == IntPtr.Zero) continue; try { var sb = new StringBuilder(1000); int n = 1000; if (QueryFullProcessImageName(h, 0, sb, ref n)) { var s = sb.ToString(); if (de.Any(d => s.StartsWith(d, StringComparison.OrdinalIgnoreCase))) return true; } } finally { CloseHandle(h); } }
            return false;
        }

        // ---------- mirar ----------
        static IEnumerable<string> Carpetas(Disco.Juego j) => j.Rutas.Where(r => r.IndexOf(@"\steamapps\downloading\", StringComparison.OrdinalIgnoreCase) < 0 && Directory.Exists(r));
        static List<Arch> Archivos(string raiz, CancellationToken ct, Action<string, bool> nombre)
        {
            var l = new List<Arch>(); var pila = new Stack<string>(); pila.Push(raiz);
            while (pila.Count > 0)
            {
                ct.ThrowIfCancellationRequested(); FileSystemInfo[] q; try { q = new DirectoryInfo(pila.Pop()).GetFileSystemInfos(); } catch { continue; }
                foreach (var f in q)
                {
                    try
                    {
                        var a = f.Attributes; nombre?.Invoke(f.Name, f is DirectoryInfo); if (f is DirectoryInfo) { if ((a & FileAttributes.ReparsePoint) == 0) pila.Push(f.FullName); continue; }
                        long t = ((FileInfo)f).Length; if (t <= 8192 || (a & (FileAttributes.ReparsePoint | FileAttributes.Compressed | FileAttributes.SparseFile | FileAttributes.Encrypted | (FileAttributes)0x401000)) != 0) continue;
                        l.Add(new Arch { Ruta = f.FullName, Tam = t, Ya = EnDisco(f.FullName, t) < t });
                    }
                    catch { }
                }
            }
            return l;
        }
        static long EnDisco(string f, long si) { uint b = GetCompressedFileSize(f, out var a); return b == 0xFFFFFFFF && Marshal.GetLastWin32Error() != 0 ? si : (long)a << 32 | b; }
        static long Redondo(long t) => (t + 4095) / 4096 * 4096;

        public static Ficha Mirar(Disco.Juego j, CancellationToken ct)
        {
            var f = new Ficha { J = j, No = Quieto(j) }; if (f.No != "") { f.Mirado = true; return f; }
            var quedan = new List<Arch>(); bool ds = false, anti = false;
            foreach (var c in Carpetas(j))
            {
                if (!Ntfs(c)) { f.No = "su disco no lo permite (no es NTFS)"; break; }
                var l = Archivos(c, ct, (n, carpeta) => { if (n.StartsWith("dstorage", StringComparison.OrdinalIgnoreCase)) ds = true; if (!anti && (carpeta || n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".sys", StringComparison.OrdinalIgnoreCase)) && Anti.Any(x => n.Replace(" ", "").Replace("_", "").IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)) anti = true; });
                long g = 0; foreach (var a in l) { f.Tam += a.Tam; if (a.Ya) g += Math.Max(0, Redondo(a.Tam) - Redondo(EnDisco(a.Ruta, a.Tam))); else if (!Prietos.Contains(Path.GetExtension(a.Ruta))) quedan.Add(a); }
                f.Ganado += g; Apunta(c, g);
            }
            f.Ocupa = f.Tam - f.Ganado; if (f.No == "") f.No = ds ? "lee el disco a su manera (DirectStorage): iría peor" : anti ? "lleva antitrampas: mejor no tocarlo" : Steam(j);
            if (f.No == "") f.Puede = Prueba(quedan, 300, ct); f.Mirado = true; return f;
        }
        /// comprime en memoria trocitos al azar y saca la cuenta
        static long Prueba(List<Arch> l, int trozos, CancellationToken ct)
        {
            long total = l.Sum(a => a.Tam); if (total == 0) return 0; var az = new Random(7); var c = new Compresor(); double ent = 0, sal = 0;
            var puntos = Enumerable.Range(0, trozos).Select(_ => (long)(az.NextDouble() * total)).OrderBy(x => x).ToList(); int k = 0; long van = 0;
            foreach (var a in l)
            {
                if (k >= puntos.Count) break; if (puntos[k] >= van + a.Tam) { van += a.Tam; continue; } ct.ThrowIfCancellationRequested();
                try { using (var s = new FileStream(a.Ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1)) for (; k < puntos.Count && puntos[k] < van + a.Tam; k++) { int n = c.Lee(s, (puntos[k] - van) / 16384 * 16384); if (n <= 0) continue; ent += n; sal += c.Mide(n); } }
                catch { while (k < puntos.Count && puntos[k] < van + a.Tam) k++; }
                van += a.Tam;
            }
            return ent == 0 ? 0 : Math.Max(0, (long)(total * (1 - sal / ent) * 0.98));
        }
        class Compresor
        {
            readonly byte[] e = new byte[16384], s = new byte[32768], w; public Compresor() { RtlGetCompressionWorkSpaceSize(4, out var a, out var b); w = new byte[Math.Max(a, b)]; }
            public int Lee(Stream f, long en) { f.Position = en; int n = 0, r; while (n < e.Length && (r = f.Read(e, n, e.Length - n)) > 0) n += r; return n; }
            public int Mide(int n) => RtlCompressBuffer(4, e, n, s, s.Length, 4096, out var q, w) == 0 ? Math.Min(n, q) : n;
        }
        static bool Apretado(Arch a, Compresor c) { if (a.Tam < 262144) return false; try { double en = 0, sa = 0; using (var s = new FileStream(a.Ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 1)) for (int i = 0; i < 8; i++) { int n = c.Lee(s, a.Tam / 8 * i / 16384 * 16384); en += n; sa += c.Mide(n); } return sa > en * 0.97; } catch { return false; } }

        // ---------- encoger y deshacer ----------
        public class Marcha { public Ficha F; public bool Deshacer; public long Total, Hecho, Gana; public string Espera = "", Fallo = ""; public int Saltados; public CancellationTokenSource Corta = new CancellationTokenSource(); public double Parte => Total > 0 ? Math.Min(1, Hecho / (double)Total) : 0; }
        /// se llama desde un hilo aparte. Devuelve la ficha medida otra vez
        public static Ficha Hacer(Marcha m)
        {
            var j = m.F.J; var ct = m.Corta.Token; if (Abierto(j)) { m.Fallo = "Cierra el juego primero."; return m.F; }
            if (!m.Deshacer) { var no = Quieto(j) + Steam(j); if (no != "") { m.Fallo = "Ahora no: " + no + "."; return m.F; } }
            var l = new List<Arch>(); try { foreach (var c in Carpetas(j)) l.AddRange(Archivos(c, ct, null).Where(a => a.Ya == m.Deshacer && (m.Deshacer || !Prietos.Contains(Path.GetExtension(a.Ruta))))); } catch (OperationCanceledException) { return m.F; }
            m.Total = l.Sum(a => a.Tam); var raiz = Path.GetPathRoot(j.Rutas[0]); long Libre() { try { return new DriveInfo(raiz).AvailableFreeSpace; } catch { return long.MaxValue; } }
            const long Aire = 1L << 30; if (m.Deshacer && Libre() < m.F.Ganado + Aire) { m.Fallo = $"No cabe: para deshacerlo hacen falta {Util.Tam(m.F.Ganado + Aire)} libres."; return m.F; }
            var cola = new Queue<Arch>(l.OrderBy(a => a.Tam)); bool para = false;   // de pequeño a grande: con el disco lleno, lo ganado va haciendo sitio
            void Hilo()
            {
                var comp = new Compresor(); while (true)
                {
                    Arch a; lock (cola) { if (para || ct.IsCancellationRequested || cola.Count == 0) return; a = cola.Dequeue(); }
                    while (m.Espera != "" && !ct.IsCancellationRequested) Thread.Sleep(200); if (ct.IsCancellationRequested) return;
                    if (!m.Deshacer && Libre() < a.Tam + (Aire >> 1)) { lock (cola) { if (m.Fallo == "") m.Fallo = "Paro aquí: queda muy poco sitio libre para seguir."; para = true; } return; }
                    try { long antes = Redondo(EnDisco(a.Ruta, a.Tam)); if (!m.Deshacer && Apretado(a, comp)) { } else if (Cambia(a.Ruta, m.Deshacer, ct)) Interlocked.Add(ref m.Gana, antes - Redondo(EnDisco(a.Ruta, a.Tam))); else Interlocked.Increment(ref m.Saltados); } catch (Exception ex) { App.Log("encoger", ex); Interlocked.Increment(ref m.Saltados); }
                    Interlocked.Add(ref m.Hecho, a.Tam);
                }
            }
            var hs = Enumerable.Range(0, Math.Max(1, Math.Min(4, Environment.ProcessorCount / 3))).Select(_ => { var t = new Thread(Hilo) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "encoger" }; t.Start(); return t; }).ToList();
            int vez = 0; foreach (var t in hs) while (!t.Join(250)) if (++vez % 8 == 0 && !para) { if (Abierto(j)) { m.Fallo = "Has abierto el juego: lo dejo aquí. Puedes seguir luego."; para = true; } else m.Espera = Clips.Jugando ? "espero a que acabes de jugar" : ""; }
            m.Espera = ""; return Mirar(j, CancellationToken.None);
        }
        /// true = hecho, o no había nada que ganar. false = no se ha podido (abierto, sin permiso…)
        static bool Cambia(string f, bool deshacer, CancellationToken ct)
        {
            using (var h = CreateFile(@"\\?\" + f, deshacer ? 0xC0000000u : 0x80000000u, 1, IntPtr.Zero, 3, 0x08000000, IntPtr.Zero))
            {
                if (h.IsInvalid) return false;
                using (ct.Register(() => { try { CancelIoEx(h, IntPtr.Zero); } catch { } }))
                {
                    if (deshacer) return DeviceIoControl(h, 0x90314, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero);
                    var i = new Info { Forma = 3 }; int r = WofSetFileDataLocation(h, 2, ref i, 8); return r == 0 || r == unchecked((int)0x80070158);   // 344 = «no se gana nada»
                }
            }
        }
        struct Info { public uint Forma, Marcas; }
        [DllImport("WofUtil.dll")] static extern int WofSetFileDataLocation(SafeFileHandle h, uint prov, ref Info i, uint n);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string f, uint acc, uint comp, IntPtr s, uint modo, uint at, IntPtr t);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(SafeFileHandle h, uint c, IntPtr a, int na, IntPtr b, int nb, out int n, IntPtr o);
        [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h, IntPtr o);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "GetCompressedFileSizeW")] static extern uint GetCompressedFileSize(string f, out uint alto);
        [DllImport("ntdll.dll")] static extern uint RtlGetCompressionWorkSpaceSize(ushort f, out int a, out int b);
        [DllImport("ntdll.dll")] static extern uint RtlCompressBuffer(ushort f, byte[] e, int ne, byte[] s, int ns, int t, out int q, byte[] w);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, int pid); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    }
}
