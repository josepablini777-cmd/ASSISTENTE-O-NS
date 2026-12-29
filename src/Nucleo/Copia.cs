// COPIA DE SEGURIDAD de lo tuyo (26/12/2026; Ajustes > Copia de lo tuyo): ajustes, botones, skin, vault, usos, notas, rutinas, avisos, horas de juego, tus estilos de letra y los precios que vigilas, en un .zip.
//   - Fuera a propósito: la clave de VirusTotal, lo hablado con los personajes y el portapapeles (son privados: el .zip se puede acabar pasando a alguien).
//   - Al recuperar: solo se sacan los nombres de Lista (nada más del .zip), antes se guarda cómo estaba todo, y c00lgui se abre otra vez.
//   - Además se hace una sola cada semana en copias\ (las 4 últimas). Algo nuevo que guardar = una línea en Lista.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Exe
{
    public static class Copia
    {
        static readonly (string dentro, Func<string> donde)[] Lista =
        {
            ("panel/ajustes.txt", () => App.Ruta("ajustes.txt")), ("panel/botones.txt", () => App.Ruta("botones.txt")), ("panel/skin.txt", () => App.Ruta("skin.txt")), ("panel/archivadas.txt", () => App.Ruta("archivadas.txt")), ("panel/usos.txt", () => App.Ruta("usos.txt")),
            ("datos/notas.json", () => Lab.Ruta("notas.json")), ("datos/rutinas.json", () => Lab.Ruta("rutinas.json")), ("datos/avisos.json", () => Lab.Ruta("avisos.json")), ("datos/jugado.json", () => Lab.Ruta("jugado.json")), ("datos/escuchado.json", () => Lab.Ruta("escuchado.json")),
            ("datos/letras/estilo.json", () => Lab.Ruta("letras", "estilo.json")), ("datos/precios/lista.json", () => Lab.Ruta("precios", "lista.json")), ("datos/chat.json", () => Lab.Ruta("chat.json")), ("datos/crono.json", () => Lab.Ruta("crono.json")), ("datos/anime.json", () => Lab.Ruta("anime.json")), ("datos/musica_listas.json", () => Lab.Ruta("musica_listas.json")), ("datos/canciones.json", () => Lab.Ruta("canciones.json")), ("datos/radio.json", () => Lab.Ruta("radio.json")), ("datos/vozviva.json", () => Lab.Ruta("vozviva.json")), ("datos/personaje.json", () => Lab.Ruta("personaje.json")), ("datos/brillo.json", () => Lab.Ruta("brillo.json")), ("datos/vozmias.json", () => Lab.Ruta("vozmias.json")), ("datos/karaoke.json", () => Lab.Ruta("karaoke.json")), ("datos/botonera.json", () => Lab.Ruta("botonera.json")), ("datos/dictar.json", () => Lab.Ruta("dictar.json")), ("datos/decir.json", () => Lab.Ruta("decir.json")), ("datos/envivo.json", () => Lab.Ruta("envivo.json")),
        };
        const string SKINS = "datos/misskins/"; const string SONIDOS = "datos/botonera/"; static string DirSon => Lab.Ruta("botonera"); const string LETRAS = "datos/letras/mias/";   // las letras oídas, pegadas o elegidas por la persona. Las que se buscan solas no hacen falta
        const long MAX = 20 << 20; public static string Dir => Lab.Ruta("copias");
        /// las pruebas ponen aquí uno que solo apunta: no se abre otro c00lgui
        public static Action Reabrir = ReabrirDeVerdad;
        public static string NombreHoy => "c00lgui - copia " + DateTime.Now.ToString("yyyy-MM-dd HH-mm") + ".zip";

        /// guarda el .zip y dice cuántas cosas lleva
        public static int Hacer(string zip)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(zip)); var tmp = zip + ".tmp"; int n = 0; App.Aj.Guardar();
            try
            {
                using (var fs = new FileStream(tmp, FileMode.Create)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create, false, Encoding.UTF8))
                {
                    void Mete(string nombre, byte[] b) { using (var s = z.CreateEntry(nombre).Open()) s.Write(b, 0, b.Length); }
                    foreach (var (dentro, donde) in Lista)
                    {
                        var r = donde(); if (!File.Exists(r) || new FileInfo(r).Length > MAX) continue; var b = File.ReadAllBytes(r);
                        if (dentro == "panel/ajustes.txt") b = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", SinClave(File.ReadAllLines(r, Encoding.UTF8))) + "\r\n")).ToArray();
                        Mete(dentro, b); n++;
                    }
                    var le = Letra.LasMias(); foreach (var r in le) Mete(LETRAS + Path.GetFileName(r), File.ReadAllBytes(r)); if (le.Count > 0) n++; long lleva = 0; if (Directory.Exists(DirSon)) foreach (var f in new DirectoryInfo(DirSon).GetFiles()) if (f.Length < MAX && (lleva += f.Length) < 10 * MAX) Mete(SONIDOS + f.Name, File.ReadAllBytes(f.FullName));
                    foreach (var u in MisSkins.Todas.Where(x => x.Borrada == "")) foreach (var f in new DirectoryInfo(MisSkins.Dir(u)).GetFiles()) if (f.Length < MAX) Mete(SKINS + u.Id + "/" + f.Name, File.ReadAllBytes(f.FullName));
                    Mete("c00lgui.txt", Encoding.UTF8.GetBytes("Copia de c00lgui " + EstaVersion.Num + ", hecha el " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + ".\r\nSe recupera en Ajustes > Copia de lo tuyo.\r\n"));
                }
                if (File.Exists(zip)) File.Delete(zip); File.Move(tmp, zip); return n;
            }
            catch { try { File.Delete(tmp); } catch { } throw; }
        }
        static IEnumerable<string> SinClave(IEnumerable<string> l) => l.Where(x => !x.TrimStart().StartsWith("VtClave"));

        /// null = recuperado (y se reabre); si no, por qué no
        public static string Recuperar(string zip)
        {
            var hay = new List<(string donde, byte[] b)>();
            try
            {
                using (var z = ZipFile.OpenRead(zip))
                {
                    if (z.GetEntry("c00lgui.txt") == null) return "Ese .zip no es una copia de c00lgui.";
                    foreach (var (dentro, donde) in Lista) { var e = z.GetEntry(dentro); if (e == null) continue; if (e.Length > MAX) return "Esa copia está estropeada."; using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); hay.Add((donde(), m.ToArray())); } }
                    foreach (var e in z.Entries.Where(x => System.Text.RegularExpressions.Regex.IsMatch(x.FullName, "^" + LETRAS + "[0-9a-f]{24}\\.json$") && x.Length < 2000000).Take(5000)) using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); hay.Add((Path.Combine(Letra.Carpeta, e.Name), m.ToArray())); }
                    foreach (var e in z.Entries.Where(x => System.Text.RegularExpressions.Regex.IsMatch(x.FullName, "^" + SKINS + "[0-9a-f]{10}/(skin\\.json|(foto|ficha)-[0-9a-f]{10}\\.(png|gif|jpg))$") && x.Length < MAX).Take(400)) using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); hay.Add((Lab.Ruta("misskins", e.FullName.Substring(SKINS.Length, 10), e.Name), m.ToArray())); }
                    foreach (var e in z.Entries.Where(x => System.Text.RegularExpressions.Regex.IsMatch(x.FullName, "^" + SONIDOS + "[0-9a-f]{10}\\.[a-z0-9]{2,4}$") && x.Length < MAX).Take(60)) using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); hay.Add((Path.Combine(DirSon, e.Name), m.ToArray())); }
                }
            }
            catch (InvalidDataException) { return "Ese archivo está estropeado."; } catch (Exception ex) { return Red.Explicar(ex); }
            if (hay.Count == 0) return "Esa copia está vacía.";
            try { Hacer(Path.Combine(Dir, "antes de recuperar " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".zip")); } catch (Exception ex) { App.Log("copia: antes", ex); return "No he podido guardar cómo está ahora, así que no cambio nada."; }
            var clave = App.Aj.VtClave;
            lock (App.LlaveEscribir)
            {
                App.SinEscribir = true;   // lo que se guarde al cerrar pisaría lo recuperado
                foreach (var (donde, b) in hay)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(donde)); File.WriteAllBytes(donde, b);
                    if (clave != "" && donde == App.Ruta("ajustes.txt")) File.AppendAllText(donde, "VtClave = " + clave + "\r\n", new UTF8Encoding(false));
                }
            }
            Reabrir(); return null;
        }
        static void ReabrirDeVerdad() { using (var yo = Process.GetCurrentProcess()) using (Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, "--tras " + yo.Id) { WorkingDirectory = App.Raiz, UseShellExecute = false })) { } App.Panel?.Salir(); }
        /// «--tras 1234» = espera a que ese c00lgui se cierre del todo antes de abrir
        public static void Esperar(string[] args) { int i = Array.IndexOf(args, "--tras"); if (i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out int pid)) return; try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(20000); } catch { } }

        public static List<FileInfo> Solas() { try { return new DirectoryInfo(Dir).GetFiles("semana *.zip").OrderByDescending(f => f.LastWriteTime).ToList(); } catch { return new List<FileInfo>(); } }
        /// una a la semana, y se quedan las 4 últimas
        public static void AlArrancar() { try { var l = Solas(); if (l.Count > 0 && DateTime.Now - l[0].LastWriteTime < TimeSpan.FromDays(7)) return; Hacer(Path.Combine(Dir, "semana " + DateTime.Now.ToString("yyyy-MM-dd") + ".zip")); foreach (var f in Solas().Skip(4)) f.Delete(); } catch (Exception ex) { App.Log("copia de la semana", ex); } }
    }
}
