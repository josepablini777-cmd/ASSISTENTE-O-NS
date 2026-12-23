// =====================================================================
//  CAMBIAZO: cambiar los archivos de c00lgui por los de la versión nueva (la ventana y la descarga: Herramientas\Actualizar.cs).
//  Un programa abierto no se puede cambiar a sí mismo: lo hace una copia suya, actualizar\ayudante.exe, cuando el panel ya se ha cerrado.
//  Todo pasa en la carpeta «actualizar» de c00lgui (mismo disco):  nueva\ = lo descomprimido · anterior\ = copia de lo cambiado · diario.txt = por dónde va
//  Estados del diario (primera línea: estado|de|a|motivo; luego R|archivo que se cambia, N|archivo que no estaba):
//    preparada -> copiando (guarda lo viejo; aún no se ha tocado nada) -> cambiando -> puesta (abierta, falta que diga que va) -> bien
//    Si algo falla, o la nueva no llega a abrir, deshaciendo -> mal (o «vuelta», si lo ha pedido el usuario). EXE.exe se cambia el último.
//    Si se va la luz en «cambiando» o «deshaciendo», al abrir c00lgui se deja como estaba (AlEmpezar).
//  Nunca se tocan herramientas\ (la IA, los motores) ni los archivos del usuario (Tuyos). Los que ya son iguales, tampoco.
//  OJO: toda versión publicada tiene que llamar a Confirmar() al abrir; si no, el ayudante cree que no va y vuelve a la vieja.
//  Pruebas: EXE_ACT_PRUEBA (sin avisos en la pantalla), EXE_ACT_ESPERA (segundos), EXE_ACT_CORTE y EXE_ACT_CORTE2 (se corta tras N archivos al cambiar / al deshacer, como si se fuera la luz)
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Exe
{
    public static class Cambiazo
    {
        static string raizAyudante; static string Raiz => raizAyudante ?? App.Raiz.TrimEnd('\\');
        public static string Dir => Path.Combine(Raiz, "actualizar"); static string Nueva => Path.Combine(Dir, "nueva"); static string Anterior => Path.Combine(Dir, "anterior"); static string Ayudante => Path.Combine(Dir, "ayudante.exe");
        static string Diario => Path.Combine(Dir, "diario.txt"); static string Exe => Path.Combine(Raiz, "EXE.exe");
        public static bool Prueba => Environment.GetEnvironmentVariable("EXE_ACT_PRUEBA") == "1";
        static int Espera => int.TryParse(Environment.GetEnvironmentVariable("EXE_ACT_ESPERA"), out var n) ? n * 1000 : 60000;
        static readonly HashSet<string> Tuyos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "skin.txt", "ajustes.txt", "botones.txt", "archivadas.txt", "usos.txt", "vt_cache.txt", "dns_copia.txt", "musica.cache" };
        static readonly string[] Jamas = { "herramientas", "actualizar", ".git" }, DelCodigo = { "src", "pruebas", "capturas", "herramientas_port" };   // las del código, solo si ya las tenía
        static bool Es(string[] l, string x) => l.Contains(x, StringComparer.OrdinalIgnoreCase);

        // ---------- el diario ----------
        public class Libro { public string Estado = "", De = "", A = "", Motivo = ""; public List<(bool nuevo, string rel)> Lista = new List<(bool, string)>(); }
        public static Libro Leer()
        {
            for (int i = 0; ; i++)
                try
                {
                    if (!File.Exists(Diario)) return null; var l = File.ReadAllLines(Diario, Encoding.UTF8); if (l.Length == 0) return null; var c = (l[0] + "|||").Split('|');
                    var b = new Libro { Estado = c[0], De = c[1], A = c[2], Motivo = c[3] }; foreach (var x in l.Skip(1)) if (x.Length > 2) b.Lista.Add((x[0] == 'N', x.Substring(2))); return b;
                }
                catch (IOException) when (i < 20) { Thread.Sleep(50); }   // el otro programa lo está escribiendo
        }
        static void Apuntar(Libro b)
        {
            Directory.CreateDirectory(Dir); var t = Diario + ".tmp"; var d = Encoding.UTF8.GetBytes(string.Join("\r\n", new[] { $"{b.Estado}|{b.De}|{b.A}|{b.Motivo.Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ')}" }.Concat(b.Lista.Select(x => (x.nuevo ? "N|" : "R|") + x.rel))));
            using (var f = File.Create(t)) { f.Write(d, 0, d.Length); f.Flush(true); } Insistir(() => { if (File.Exists(Diario)) File.Replace(t, Diario, null); else File.Move(t, Diario); });
        }
        /// el antivirus o algo que tarda en cerrarse tiene el archivo cogido un momento: se insiste
        static void Insistir(Action a, int ms = 12000) { for (int t = Environment.TickCount; ; Thread.Sleep(200)) try { a(); return; } catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && unchecked(Environment.TickCount - t) < ms) { } }
        static void Copiar(string de, string a) { Directory.CreateDirectory(Path.GetDirectoryName(a)); using (var x = File.OpenRead(de)) using (var y = File.Create(a)) { x.CopyTo(y); y.Flush(true); } }
        /// pone «de» en el sitio de «a» de una vez: nunca queda a medio escribir
        static void Mover(string de, string a)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(a)); if (!File.Exists(a)) { File.Move(de, a); return; }
            var at = File.GetAttributes(a); if ((at & FileAttributes.ReadOnly) != 0) File.SetAttributes(a, at & ~FileAttributes.ReadOnly); File.Replace(de, a, null, true);
        }
        static bool Iguales(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false; using (var h = SHA256.Create()) using (var x = File.OpenRead(a)) using (var y = File.OpenRead(b)) return h.ComputeHash(x).SequenceEqual(h.ComputeHash(y));
        }
        static void BorrarDir(string d) { if (Directory.Exists(d)) Insistir(() => { if (Directory.Exists(d)) Directory.Delete(d, true); }); }

        // ---------- en el panel ----------
        /// descomprime la nueva y mira qué cambia. Devuelve cuántos archivos
        public static int Preparar(string zip, string version, CancellationToken ct)
        {
            BorrarDir(Nueva); Directory.CreateDirectory(Nueva); var fin = Path.GetFullPath(Nueva) + "\\";
            using (var z = ZipFile.OpenRead(zip))
                foreach (var e in z.Entries)
                {
                    ct.ThrowIfCancellationRequested(); var rel = e.FullName.Replace('/', '\\'); if (rel.EndsWith("\\")) continue;
                    if (rel.IndexOf(':') >= 0 || Path.IsPathRooted(rel) || rel.Split('\\').Any(x => x == ".." || x == "")) throw new InvalidDataException("el .zip trae una ruta rara (" + rel + "). No se instala, por seguridad.");
                    var de = rel.Split('\\')[0]; if (rel.Contains("\\") && (Es(Jamas, de) || Es(DelCodigo, de) && !Directory.Exists(Path.Combine(Raiz, de)))) continue;
                    var a = Path.GetFullPath(Path.Combine(Nueva, rel)); if (!a.StartsWith(fin, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("el .zip trae una ruta rara. No se instala, por seguridad.");
                    Directory.CreateDirectory(Path.GetDirectoryName(a)); e.ExtractToFile(a, true);
                }
            if (new[] { "EXE.exe", @"datos\skins.json" }.Any(x => !File.Exists(Path.Combine(Nueva, x))) || !Directory.Exists(Path.Combine(Nueva, "skins")) || !Directory.Exists(Path.Combine(Nueva, "dialogos"))) throw new InvalidDataException("el .zip no parece de c00lgui: le faltan archivos.");
            var b = Mirar(version); Apuntar(b); return b.Lista.Count;
        }
        static Libro Mirar(string version)
        {
            var b = new Libro { Estado = "preparada", De = EstaVersion.Num, A = version };
            foreach (var f in Directory.GetFiles(Nueva, "*", SearchOption.AllDirectories))
            {
                var rel = f.Substring(Nueva.Length + 1); var a = Path.Combine(Raiz, rel); bool hay = File.Exists(a);
                if (Tuyos.Contains(rel) && (hay || rel != "archivadas.txt") || hay && Iguales(f, a)) continue; b.Lista.Add((!hay, rel));
            }
            b.Lista = b.Lista.OrderBy(x => x.rel.Equals("EXE.exe", StringComparison.OrdinalIgnoreCase)).ToList(); return b;
        }
        /// la versión que ya está bajada y descomprimida, esperando a reiniciar ("" = ninguna)
        public static string Preparada { get { var b = Leer(); return b != null && b.Estado == "preparada" && File.Exists(Path.Combine(Nueva, "EXE.exe")) ? b.A : ""; } }
        /// la versión a la que se puede volver ("" = ninguna)
        public static string LaDeAntes { get { var b = Leer(); return b != null && b.Estado == "bien" && b.A == EstaVersion.Num && File.Exists(Path.Combine(Anterior, "EXE.exe")) ? b.De : ""; } }
        /// lanza el ayudante, que espera a que este programa se cierre. Después hay que salir
        public static void Lanzar(bool volver, bool escondido)
        {
            if (!volver) Apuntar(Mirar(Leer().A));   // se mira otra vez: puede haber pasado un rato
            Insistir(() => File.Copy(Application.ExecutablePath, Ayudante, true)); Soltar(volver ? "volver" : "poner", Process.GetCurrentProcess().Id, escondido);
        }
        static void Soltar(string modo, int pid, bool escondido) => Process.Start(new ProcessStartInfo(Ayudante, $"--ayudante {modo} {pid}{(escondido ? " --segundo-plano" : "")}") { UseShellExecute = false, WorkingDirectory = Raiz }).Dispose();

        /// lo primero de todo al abrir. true = hay que cerrarse ya
        public static bool AlEmpezar(string[] args)
        {
            if (args.Length >= 3 && args[0] == "--ayudante") { try { Ayudar(args[1], int.Parse(args[2]), args.Contains("--segundo-plano")); } catch (Exception ex) { App.Log("ayudante", ex); } return true; }
            Libro b; try { b = Leer(); } catch (Exception ex) { App.Log("diario", ex); return false; } if (b == null) return false;
            using (var m = Candado(out bool libre)) { if (!libre) { Decir("c00lgui se está actualizando. Espera unos segundos: se abre solo."); return true; } m.ReleaseMutex(); }
            if (b.Estado != "cambiando" && b.Estado != "deshaciendo") return false;
            // se fue la luz a medias: el ayudante lo deja como estaba y lo vuelve a abrir
            try { if (!File.Exists(Ayudante)) File.Copy(Application.ExecutablePath, Ayudante); Soltar("deshacer", Process.GetCurrentProcess().Id, args.Contains("--segundo-plano")); return true; } catch (Exception ex) { App.Log("deshacer", ex); return false; }
        }
        /// la nueva dice que ha abierto bien. Devuelve lo que ha pasado con la última actualización (una vez): bien / mal / vuelta
        public static Libro Confirmar()
        {
            var b = Leer(); if (b == null) return null; if (b.Estado == "puesta" && b.A == EstaVersion.Num) { b.Estado = "bien"; Apuntar(b); return b; }
            if (b.Estado == "mal" || b.Estado == "vuelta") { File.Delete(Diario); return b; } return null;
        }
        /// quita lo que ya no hace falta (la copia de la anterior se queda)
        public static void Limpiar()
        {
            var b = Leer(); if (b != null && b.Estado != "bien") return;
            foreach (var a in new Action[] { () => { if (Directory.Exists(Nueva)) Directory.Delete(Nueva, true); }, () => File.Delete(Ayudante), () => { if (b == null && Directory.Exists(Anterior)) Directory.Delete(Anterior, true); } }) try { if (Directory.Exists(Dir)) a(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }   // ya se quitará la próxima vez
        }

        // ---------- el ayudante ----------
        static Mutex Candado(out bool libre)
        {
            string n; using (var h = MD5.Create()) n = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(Raiz.ToLowerInvariant()))).Replace("-", ""); var m = new Mutex(false, "c00lgui-actualizar-" + n);
            try { libre = m.WaitOne(0); } catch (AbandonedMutexException) { libre = true; } return m;
        }
        static void Decir(string t) { if (Prueba) App.Log("AVISO " + t); else MessageBox.Show(t, "c00lgui", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        static void Ayudar(string modo, int pid, bool escondido)
        {
            raizAyudante = Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')); if (!string.Equals(Path.GetFileName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')), "actualizar", StringComparison.OrdinalIgnoreCase)) return;
            bool puesta = false; Libro b;
            using (var m = Candado(out bool libre))
            {
                if (!libre) return;
                try { using (var p = Process.GetProcessById(pid)) if (string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase) && !p.WaitForExit(40000)) { p.Kill(); p.WaitForExit(5000); } } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { }   // ya se había cerrado
                b = Leer(); if (b == null) { m.ReleaseMutex(); return; }
                if (modo == "poner") try { Poner(b); puesta = true; } catch (Exception ex) { App.Log("actualizar", ex); if (!Deshacer(b, "mal", Red.Explicar(ex))) { m.ReleaseMutex(); return; } }
                else if (!Deshacer(b, modo == "volver" ? "vuelta" : "mal", modo == "volver" ? "" : "se cortó a medias")) { m.ReleaseMutex(); return; }
                m.ReleaseMutex();
            }
            var n = Abrir(escondido); if (!puesta) return;
            for (int t = Environment.TickCount; unchecked(Environment.TickCount - t) < Espera; Thread.Sleep(250)) { if (Leer()?.Estado == "bien") return; if (n == null || n.HasExited) { Thread.Sleep(300); if (Leer()?.Estado == "bien") return; break; } }
            using (var m = Candado(out bool libre)) { if (!libre) return; try { if (n != null && !n.HasExited) { n.Kill(); n.WaitForExit(5000); } } catch (Exception ex) when (ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { } bool va = Deshacer(b, "mal", "la nueva no llegaba a abrirse"); m.ReleaseMutex(); if (!va) return; }
            Abrir(escondido);
        }
        static Process Abrir(bool escondido) { try { return Process.Start(new ProcessStartInfo(Exe, escondido ? "--segundo-plano" : "") { UseShellExecute = false, WorkingDirectory = Raiz }); } catch (Exception ex) { App.Log("abrir tras actualizar", ex); return null; } }
        static void Poner(Libro b)
        {
            BorrarDir(Anterior); b.Estado = "copiando"; Apuntar(b);
            foreach (var (nuevo, rel) in b.Lista) { if (!nuevo) Insistir(() => Copiar(Path.Combine(Raiz, rel), Path.Combine(Anterior, rel))); using (var f = new FileStream(Path.Combine(Nueva, rel), FileMode.Open, FileAccess.ReadWrite)) f.Flush(true); }
            b.Estado = "cambiando"; Apuntar(b); int corte = int.TryParse(Environment.GetEnvironmentVariable("EXE_ACT_CORTE"), out var c) ? c : -1;
            foreach (var (_, rel) in b.Lista) { if (corte-- == 0) Process.GetCurrentProcess().Kill(); Insistir(() => Mover(Path.Combine(Nueva, rel), Path.Combine(Raiz, rel))); }
            b.Estado = "puesta"; Apuntar(b);
        }
        /// deja los archivos como estaban. Se puede repetir las veces que haga falta
        static bool Deshacer(Libro b, string estado, string motivo)
        {
            try
            {
                if (b.Estado != "preparada" && b.Estado != "copiando")   // en esas dos aún no se había cambiado nada
                {
                    b.Estado = "deshaciendo"; Apuntar(b); int corte = int.TryParse(Environment.GetEnvironmentVariable("EXE_ACT_CORTE2"), out var cc) ? cc : -1;
                    foreach (var (nuevo, rel) in Enumerable.Reverse(b.Lista))
                    {
                        if (corte-- == 0) Process.GetCurrentProcess().Kill(); var a = Path.Combine(Raiz, rel);
                        if (nuevo) { if (!Tuyos.Contains(rel) && File.Exists(a)) { Insistir(() => File.Delete(a)); for (var c = Path.GetDirectoryName(a); c.Length > Raiz.Length && !Directory.EnumerateFileSystemEntries(c).Any(); c = Path.GetDirectoryName(c)) Directory.Delete(c); } continue; }
                        var g = Path.Combine(Anterior, rel); if (File.Exists(a) && Iguales(a, g)) continue; Insistir(() => { Copiar(g, a + ".tmp"); Mover(a + ".tmp", a); });
                    }
                }
                b.Estado = estado; b.Motivo = motivo; Apuntar(b); return true;
            }
            catch (Exception ex) { App.Log("deshacer", ex); Decir("No he podido dejar c00lgui como estaba. Baja el .zip de GitHub (josepablini777-cmd/ASSISTENTE-O-NS) y ponlo encima de esta carpeta: tus ajustes no se pierden."); return false; }
        }
    }
}
