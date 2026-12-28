// ARCHIVOS REPETIDOS (28/12/2026; pestaña REPETIDOS de Herramientas\MiDisco.cs). Busca archivos IGUALES por dentro, aunque se llamen distinto. Solo lee.
//   - Dónde: Descargas, Escritorio, Documentos, Imágenes, Vídeos y Música. No entra en lo que parece un programa, un juego o un proyecto (ahí las copias hacen falta) ni lee lo que solo está en la nube.
//   - Cómo: mismo tamaño → mismo principio y mismo final (64 KB) → mismo contenido entero (SHA-256). Desde 1 MB: por debajo no compensa.
//   - El primero de cada grupo es el que se queda (el que no parece copia, no está en Descargas y es más viejo). La ventana no deja marcarlo: siempre queda uno.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

namespace Exe
{
    public static class Repetidos
    {
        public class Grupo { public long Tam; public List<FileInfo> Archivos; public long Sobra => Tam * (Archivos.Count - 1); }
        public const long MIN = 1 << 20; public static string Fase = ""; public static int Vistos;
        public static IEnumerable<string> Sitios()
        {
            var p = Disco.Perfil; if (Disco.Prueba) return new[] { "Downloads", "Desktop", "Documents", "Pictures", "Videos", "Music" }.Select(x => p + "\\" + x).Where(Directory.Exists).ToList();
            return new[] { Disco.Descargas }.Concat(new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic }.Select(Environment.GetFolderPath)).Where(x => !string.IsNullOrEmpty(x) && Directory.Exists(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        static readonly HashSet<string> fuera = new HashSet<string>("node_modules .git .svn .minecraft mods saves resourcepacks shaderpacks venv site-packages __pycache__ My_Games Saved_Games Library steamapps".Split(' ').Select(x => x.Replace('_', ' ')).Concat(new[] { "node_modules", "__pycache__" }), StringComparer.OrdinalIgnoreCase);
        /// una carpeta de un programa, un juego o un proyecto: lo repetido de ahí dentro es a propósito
        static bool DePrograma(DirectoryInfo d)
        {
            if (fuera.Contains(d.Name)) return true; bool exe = false, dll = false; foreach (var f in d.EnumerateFiles().Take(400)) { var e = f.Extension.ToLowerInvariant(); if (e == ".exe") exe = true; else if (e == ".dll") dll = true; else if (e == ".sln" || e == ".csproj" || f.Name.Equals("package.json", StringComparison.OrdinalIgnoreCase) || f.Name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase) || f.Name.Equals("instance.cfg", StringComparison.OrdinalIgnoreCase)) return true; if (exe && dll) return true; }
            return Directory.Exists(Path.Combine(d.FullName, ".git")) || Directory.Exists(Path.Combine(d.FullName, "mods"));
        }
        static void Anda(DirectoryInfo d, bool raiz, List<FileInfo> l, HashSet<string> ya, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested(); try
            {
                if ((d.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0 && !raiz || !ya.Add(d.FullName.TrimEnd('\\').ToLowerInvariant()) || !raiz && DePrograma(d)) return;
                foreach (var f in d.EnumerateFiles()) { Vistos++; if (f.Length >= MIN && (f.Attributes & (FileAttributes.System | FileAttributes.Hidden | FileAttributes.Offline | FileAttributes.ReparsePoint | (FileAttributes)0x440000)) == 0) l.Add(f); } foreach (var s in d.EnumerateDirectories()) Anda(s, false, l, ya, ct);
            }
            catch (UnauthorizedAccessException) { } catch (IOException) { }
        }
        static string Puntas(FileInfo f) { try { using (var h = SHA256.Create()) using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[131072]; int n = Lee(s, b, 0, 65536); s.Position = Math.Max(0, f.Length - 65536); n += Lee(s, b, n, 65536); return Convert.ToBase64String(h.ComputeHash(b, 0, n)); } } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return null; } }
        static int Lee(Stream s, byte[] b, int de, int n) { int k = 0; while (k < n) { int q = s.Read(b, de + k, n - k); if (q <= 0) break; k += q; } return k; }
        static string Entero(FileInfo f, Action<long> va, CancellationToken ct)
        {
            try { using (var h = SHA256.Create()) using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.SequentialScan)) { var b = new byte[1 << 20]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { ct.ThrowIfCancellationRequested(); h.TransformBlock(b, 0, n, null, 0); va(n); } h.TransformFinalBlock(b, 0, 0); return Convert.ToBase64String(h.Hash); } } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return null; }
        }
        static readonly Regex copia = new Regex(@"(\(\d+\)|\bcopia\b.*|\bcopy\b.*|_\d{1,2}|- ?\d)$", RegexOptions.IgnoreCase);
        /// cuanto más bajo, más pinta de ser el original
        static int Pinta(FileInfo f) => (copia.IsMatch(Path.GetFileNameWithoutExtension(f.Name).Trim()) ? 4 : 0) + (f.FullName.StartsWith(Disco.Descargas + "\\", StringComparison.OrdinalIgnoreCase) ? 2 : 0) + (Regex.IsMatch(f.FullName, @"\\(copias?|backup|tmp|temp)\\", RegexOptions.IgnoreCase) ? 1 : 0);
        public static List<Grupo> Buscar(CancellationToken ct, Action<double> va = null)
        {
            Vistos = 0; Fase = "Mirando tus carpetas"; var l = new List<FileInfo>(); var ya = new HashSet<string>(); foreach (var s in Sitios()) Anda(new DirectoryInfo(s), true, l, ya, ct);
            var pares = l.GroupBy(f => f.Length).Where(g => g.Count() > 1).SelectMany(g => { ct.ThrowIfCancellationRequested(); return g.Select(f => (f, k: Puntas(f))).Where(x => x.k != null).GroupBy(x => x.k).Where(x => x.Count() > 1).Select(x => x.Select(y => y.f).ToList()); }).ToList();
            Fase = "Comparando los que se parecen"; long todo = Math.Max(1, pares.Sum(g => g.Sum(f => f.Length))), hecho = 0; var r = new List<Grupo>();
            foreach (var g in pares) foreach (var q in g.Select(f => (f, k: Entero(f, n => { hecho += n; va?.Invoke(Math.Min(1, hecho / (double)todo)); }, ct))).Where(x => x.k != null).GroupBy(x => x.k)) if (q.Count() > 1) r.Add(new Grupo { Tam = q.First().f.Length, Archivos = q.Select(x => x.f).OrderBy(Pinta).ThenBy(f => f.CreationTime < f.LastWriteTime ? f.CreationTime : f.LastWriteTime).ThenBy(f => f.FullName.Length).ToList() });
            return r.OrderByDescending(g => g.Sobra).ToList();
        }
    }
}
