// =====================================================================
//  TORRENTS, la lista (23/12/2026). c00lgui lleva su propia lista (torrents.json + meta\<huella>.torrent en Aria2.Datos) y aria2 solo baja:
//  así nada se pierde si el motor se cierra, los acabados se recuerdan y se puede elegir archivos, comprobar o reintentar.
//  Estados de una ficha: info (magnet: pidiendo la lista de archivos), elegir, bajando, pausa, sitio (no cabe en el disco), hecho, error.
//  - Archivos GRANDES: antes de bajar se crean «huecos» (sparse, Hueco). Si no, Windows rellena de ceros todo lo anterior cada vez que llega
//    un trozo del final, y aria2 se queda mudo (medido: 4 s con 2,5 GB; con 200 GB, minutos). Al acabar se les quita la marca.
//  - Motor mudo NO es motor parado: Ocupado = true, se dice que sigue y se borra solo en cuanto contesta.
//  - Sitio: no se empieza si no cabe; si el disco baja de Reserva se para, y sigue sola cuando hay sitio.
//  - Nunca se escribe encima de un archivo que ya estaba y no es del torrent; CANCELAR no borra lo que ya estaba (NoBorrar).
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

namespace Exe
{
    /// lo que dice un archivo .torrent
    public class MetaTor
    {
        public class Archivo { public string Ruta; public long Tam; }
        public string Hash = "", Nombre = ""; public long Total; public bool Privado; public List<Archivo> Archivos = new List<Archivo>();
        byte[] b; int i, ini, fin;
        public static MetaTor Leer(byte[] datos)
        {
            var m = new MetaTor { b = datos }; Dictionary<string, object> d;
            try { d = m.Valor(0) as Dictionary<string, object>; } catch (Exception ex) when (ex is IndexOutOfRangeException || ex is FormatException || ex is ArgumentException || ex is OverflowException) { d = null; }
            if (d == null || !(d.TryGetValue("info", out var io) && io is Dictionary<string, object> inf)) throw new InvalidDataException("ese archivo no es un torrent o está dañado");
            if (!inf.ContainsKey("pieces")) throw new InvalidDataException("ese torrent es de un tipo nuevo (v2) que el motor todavía no sabe bajar");
            using (var sha = SHA1.Create()) m.Hash = string.Concat(sha.ComputeHash(datos, m.ini, m.fin - m.ini).Select(x => x.ToString("x2")));
            m.Nombre = Txt(inf, "name"); m.Privado = inf.TryGetValue("private", out var pv) && pv is long pl && pl == 1;
            if (inf.TryGetValue("files", out var fo) && fo is List<object> fl)
                foreach (var f in fl.OfType<Dictionary<string, object>>())
                {
                    var p = f.TryGetValue("path.utf-8", out var pu) ? pu : f.TryGetValue("path", out var pp) ? pp : null;
                    m.Archivos.Add(new Archivo { Ruta = string.Join("\\", (p as List<object> ?? new List<object>()).OfType<byte[]>().Select(Encoding.UTF8.GetString)), Tam = f.TryGetValue("length", out var l) ? (long)l : 0 });
                }
            else m.Archivos.Add(new Archivo { Ruta = m.Nombre, Tam = inf.TryGetValue("length", out var l) ? (long)l : 0 });
            m.Total = m.Archivos.Sum(x => x.Tam); m.b = null; if (m.Archivos.Count == 0) throw new InvalidDataException("ese torrent no tiene archivos"); return m;
        }
        static string Txt(Dictionary<string, object> d, string k) => (d.TryGetValue(k + ".utf-8", out var u) ? u : d.TryGetValue(k, out var v) ? v : null) is byte[] x ? Encoding.UTF8.GetString(x) : "(sin nombre)";
        object Valor(int hondo)
        {
            if (hondo > 60) throw new FormatException(); char c = (char)b[i];
            if (c == 'i') { int f = Array.IndexOf(b, (byte)'e', i); var n = long.Parse(Encoding.ASCII.GetString(b, i + 1, f - i - 1)); i = f + 1; return n; }
            if (c == 'l') { i++; var l = new List<object>(); while (b[i] != 'e') l.Add(Valor(hondo + 1)); i++; return l; }
            if (c == 'd')
            {
                i++; var d = new Dictionary<string, object>();
                while (b[i] != 'e') { var k = Encoding.UTF8.GetString((byte[])Valor(hondo + 1)); int a = i; d[k] = Valor(hondo + 1); if (hondo == 0 && k == "info") { ini = a; fin = i; } }
                i++; return d;
            }
            int dp = Array.IndexOf(b, (byte)':', i, Math.Min(12, b.Length - i)); int n2 = int.Parse(Encoding.ASCII.GetString(b, i, dp - i)); if (n2 < 0 || dp + 1 + n2 > b.Length) throw new FormatException();
            var r = new byte[n2]; Buffer.BlockCopy(b, dp + 1, r, 0, n2); i = dp + 1 + n2; return r;
        }
    }

    public class FichaTor
    {
        // lo que se guarda
        public string Hash = "", Nombre = "", Magnet = "", Dir = "", Estado = "", Error = ""; public long Total, Quiere, Hecho, Subido, Fecha;
        public int Archivos; public List<int> Sel; public List<string> Rutas, NoBorrar;   // Sel: qué archivos (desde 1); null = todos
        // lo de ahora mismo
        [ScriptIgnore] public string Gid; [ScriptIgnore] public long Vel, Subida, Comprobado; [ScriptIgnore] public double Media; [ScriptIgnore] public int Semillas, Conexiones, SinNadie, Vueltas;
        [ScriptIgnore] public bool Comparte, Comprobando, Empezando, Preguntado; [ScriptIgnore] public readonly List<long> Historia = new List<long>();
        [ScriptIgnore] public bool Acabado => Estado == "hecho";
        [ScriptIgnore] public bool Activo => Estado == "bajando" || Estado == "info";
        [ScriptIgnore] public double Parte => Acabado ? 1 : Quiere > 0 ? Math.Min(1, Hecho / (double)Quiere) : 0;
        [ScriptIgnore] public string Carpeta => Archivos > 1 && Directory.Exists(Path.Combine(Dir, Nombre)) ? Path.Combine(Dir, Nombre) : Dir;
    }

    public static class TorrentLista
    {
        public static List<FichaTor> Fichas = new List<FichaTor>();
        public static bool Ocupado { get; private set; }                  // el motor está vivo pero no contesta (escribe en el disco)
        public static event Action<FichaTor> AlAcabar, AlElegir;          // terminado / hay que elegir archivos
        public static event Action<string> AlAvisar;
        public const long Reserva = 1L << 30;                             // siempre se deja 1 GB libre
        static readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly HttpClient web = new HttpClient { Timeout = TimeSpan.FromSeconds(40), MaxResponseContentBufferSize = 64 << 20 };
        static string Archivo => Path.Combine(Aria2.Datos, "torrents.json");
        static string DirMeta => Path.Combine(Aria2.Datos, "meta");
        static string RutaMeta(string hash) => Path.Combine(DirMeta, hash + ".torrent");
        static bool leida, pidiendo; static int vueltas; static readonly Queue<int> arranques = new Queue<int>();
        static void Avisar(string t) => AlAvisar?.Invoke(t);

        // ---------- guardar ----------
        public static void Leer()
        {
            if (leida) return; leida = true;
            try { if (File.Exists(Archivo)) Fichas = json.Deserialize<List<FichaTor>>(App.Leer(Archivo)) ?? new List<FichaTor>(); }
            catch (Exception ex) { App.Log("torrents.json", ex); try { File.Copy(Archivo, Archivo + ".mal", true); } catch { } }
            try { DeAntes(); } catch (Exception ex) { App.Log("torrents de antes", ex); }
        }
        public static void Guardar()
        {
            try
            {
                if (App.SinLeer(Archivo)) return; Directory.CreateDirectory(Aria2.Datos); var tmp = Archivo + ".tmp"; File.WriteAllText(tmp, json.Serialize(Fichas), new UTF8Encoding(false));
                if (File.Exists(Archivo)) File.Replace(tmp, Archivo, null); else File.Move(tmp, Archivo);
            }
            catch (Exception ex) { App.Log("torrents guardar", ex); }
        }
        // la «sesión» de aria2 que usaban las versiones de antes: se pasa a la lista una vez
        static void DeAntes()
        {
            var s = Path.Combine(Aria2.Datos, "sesion.txt"); if (!File.Exists(s)) return; FichaTor f = null;
            foreach (var l in File.ReadAllLines(s))
            {
                if (l.Trim() == "") continue;
                if (!char.IsWhiteSpace(l[0]))
                {
                    f = null; var u = l.Split('\t')[0].Trim();
                    if (Aria2.EsMagnet(u)) f = DeMagnet(u); else if (File.Exists(u)) try { f = DeBytes(File.ReadAllBytes(u)); f.Estado = "bajando"; } catch (Exception ex) { App.Log("torrent de antes", ex); }
                    if (f != null && !Fichas.Any(x => x.Hash == f.Hash)) Fichas.Add(f);
                }
                else if (f != null)
                {
                    var o = l.Trim(); if (o.StartsWith("dir=")) f.Dir = o.Substring(4).Replace('/', '\\'); else if (o == "pause=true" && f.Estado == "bajando") f.Estado = "pausa";
                    if (f.Rutas == null && f.Estado != "info") f.Rutas = new List<string>();   // ya había empezado: lo que hay en el disco es suyo
                }
            }
            Guardar(); File.Delete(s + ".viejo"); File.Move(s, s + ".viejo");
        }

        // ---------- añadir ----------
        public static async Task<FichaTor> Añadir(string que)
        {
            Leer(); que = que.Trim().Trim('"'); FichaTor f;
            if (Aria2.EsMagnet(que)) { f = DeMagnet(que); if (File.Exists(RutaMeta(f.Hash))) f = DeBytes(File.ReadAllBytes(RutaMeta(f.Hash))); }
            else if (File.Exists(que)) f = DeBytes(File.ReadAllBytes(que));
            else
            {
                byte[] b; try { b = await web.GetByteArrayAsync(que); } catch (Exception ex) { throw new InvalidOperationException("no se ha podido bajar el .torrent: " + (ex.Message.Contains("403") || ex.Message.Contains("429") ? "esa web no me deja. Bájalo con tu navegador y suelta el archivo aquí." : Red.Explicar(ex))); }
                f = DeBytes(b);
            }
            var ya = Fichas.FirstOrDefault(x => x.Hash == f.Hash);
            if (ya != null)
            {
                if (ya.Estado == "info" && f.Estado == "elegir") Fichas[Fichas.IndexOf(ya)] = f;   // teníamos el magnet y ahora llega el archivo
                else { Avisar("Ese ya está en la lista."); return ya; }
                await Aria2.Fuera(ya.Gid);
            }
            else Fichas.Insert(0, f);
            Guardar(); if (f.Estado == "elegir") await Decidir(f); else await Lanzar(f);
            return f;
        }
        static FichaTor DeMagnet(string m)
        {
            var h = System.Text.RegularExpressions.Regex.Match(m, @"xt=urn:btih:([0-9a-fA-F]{40}|[A-Za-z2-7]{32})(?=&|$)"); if (!h.Success) throw new InvalidOperationException("ese magnet está incompleto (cópialo entero) o es de un tipo que el motor no conoce");
            var x = h.Groups[1].Value; if (x.Length == 32) x = Base32(x); var n = System.Text.RegularExpressions.Regex.Match(m, @"[?&]dn=([^&]+)");
            return new FichaTor { Hash = x.ToLowerInvariant(), Magnet = m, Nombre = n.Success ? Uri.UnescapeDataString(n.Groups[1].Value.Replace('+', ' ')) : "magnet", Dir = Aria2.Carpeta(), Estado = "info", Fecha = DateTime.UtcNow.Ticks };
        }
        static string Base32(string s)
        {
            var sb = new StringBuilder(); int v = 0, n = 0; foreach (var c in s.ToUpperInvariant()) { v = (v << 5 | "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".IndexOf(c)) & 0xFFFF; n += 5; if (n >= 8) { n -= 8; sb.Append((v >> n & 0xFF).ToString("x2")); } }
            return sb.ToString();
        }
        static FichaTor DeBytes(byte[] b)
        {
            var m = MetaTor.Leer(b); Directory.CreateDirectory(DirMeta); File.WriteAllBytes(RutaMeta(m.Hash), b);
            return new FichaTor { Hash = m.Hash, Nombre = m.Nombre, Dir = Aria2.Carpeta(), Estado = "elegir", Total = m.Total, Quiere = m.Total, Archivos = m.Archivos.Count, Fecha = DateTime.UtcNow.Ticks };
        }
        public static MetaTor Meta(FichaTor f) { try { return MetaTor.Leer(File.ReadAllBytes(RutaMeta(f.Hash))); } catch (Exception ex) { App.Log("torrent meta", ex); return null; } }
        // un solo archivo que cabe: empieza ya. Si no, se pregunta qué bajar y dónde
        static async Task Decidir(FichaTor f)
        {
            if (f.Archivos == 1 && NoCabe(f.Dir, f.Quiere) == "") { await Empezar(f); return; }
            f.Preguntado = true; AlElegir?.Invoke(f);
        }
        /// lo que se ha elegido en la ventanita (o al cambiarlo después). sel null = todo
        public static async Task Elegido(FichaTor f, List<int> sel, string dir)
        {
            var m = Meta(f); if (m == null) return; if (sel != null && sel.Count == m.Archivos.Count) sel = null;
            await Aria2.Fuera(f.Gid); f.Gid = null; if (f.Rutas == null) f.Dir = dir;   // ya empezada: no se cambia de carpeta
            f.Sel = sel; f.Quiere = sel == null ? m.Total : sel.Sum(i => m.Archivos[i - 1].Tam); await Empezar(f);
        }

        // ---------- sitio en el disco ----------
        public static long Libre(string dir) { try { return GetDiskFreeSpaceEx(Existe(dir), out long l, out _, out _) ? l : -1; } catch { return -1; } }
        static string Existe(string d) { while (!string.IsNullOrEmpty(d) && !Directory.Exists(d)) d = Path.GetDirectoryName(d); return (d ?? "C:\\").TrimEnd('\\') + "\\"; }
        /// "" si cabe; si no, por qué
        public static string NoCabe(string dir, long falta, FichaTor salvo = null)
        {
            var l = Libre(dir); if (l < 0) return ""; var r = Path.GetPathRoot(dir);
            // lo que ya está bajando en ese disco también va a ocupar
            long otros = Fichas.Where(x => x != salvo && x.Estado == "bajando" && string.Equals(Path.GetPathRoot(x.Dir), r, StringComparison.OrdinalIgnoreCase)).Sum(x => Math.Max(0, x.Quiere - x.Hecho));
            long f = falta + otros + Reserva - l; return f <= 0 ? "" : $"No cabe: necesita {Util.Tam(falta)}, y en {r} hay {Util.Tam(l)} libres" + (otros > 0 ? $" (y {Util.Tam(otros)} ya están pedidos por otras)" : "") + $". Te faltan {Util.Tam(f)}.";
        }

        // ---------- empezar, pausar, seguir... ----------
        static async Task Lanzar(FichaTor f)
        {
            if (f.Empezando) return;
            if (f.Estado != "info") { await Empezar(f); return; }
            f.Empezando = true;
            try
            {
                if (!Aria2.Arrancar()) throw new InvalidOperationException(Aria2.Problema); Directory.CreateDirectory(DirMeta); await Aria2.Fuera(await Aria2.GidDe(f.Hash));
                f.Gid = (await Aria2.Rpc("addUri", new object[] { f.Magnet }, new Dictionary<string, object> { ["dir"] = DirMeta, ["bt-save-metadata"] = "true", ["bt-metadata-only"] = "true", ["bt-tracker"] = Aria2.Publicos }))?.ToString();
            }
            catch (Exception ex) { Mal(f, ex); }
            finally { f.Empezando = false; }
        }
        // mudo o cerrado de golpe no es un fallo del torrent: se vuelve a intentar solo
        static void Mal(FichaTor f, Exception ex) { if (!(ex is TaskCanceledException || ex is HttpRequestException && f.Activo)) { f.Estado = "error"; f.Error = Explicar("", ex.Message); if (!(ex is InvalidOperationException)) App.Log("torrent " + f.Hash, ex); Guardar(); } }
        public static async Task Empezar(FichaTor f, bool comprobar = false)
        {
            if (f.Empezando) return; f.Empezando = true;
            try
            {
                f.Error = ""; f.SinNadie = 0; f.Media = 0; await Aria2.Fuera(f.Gid); f.Gid = null;
                if (f.Estado == "hecho" && !comprobar) f.Hecho = Math.Min(f.Hecho, f.Quiere);
                var no = NoCabe(f.Dir, Math.Max(0, f.Quiere - f.Hecho), f); if (no != "" && !comprobar) { f.Estado = "sitio"; f.Error = no; Guardar(); return; }
                if (!Aria2.Arrancar()) throw new InvalidOperationException(Aria2.Problema);
                Directory.CreateDirectory(f.Dir); var fmt = ""; try { fmt = new DriveInfo(Path.GetPathRoot(f.Dir)).DriveFormat; } catch { }
                var m = Meta(f) ?? throw new InvalidOperationException("se ha perdido el .torrent: vuelve a añadirlo"); var quiero = new HashSet<int>(f.Sel ?? Enumerable.Range(1, m.Archivos.Count).ToList());
                if (fmt.StartsWith("FAT", StringComparison.OrdinalIgnoreCase) && quiero.Any(i => m.Archivos[i - 1].Tam >= 1L << 32)) throw new InvalidOperationException("ese disco es FAT32 y no admite archivos de más de 4 GB: elige otra carpeta");
                var o = new Dictionary<string, object> { ["dir"] = f.Dir, ["seed-time"] = Aria2.SeedTime, ["pause"] = "true", ["allow-overwrite"] = "true" }; if (!m.Privado) o["bt-tracker"] = Aria2.Publicos; if (f.Sel != null) o["select-file"] = string.Join(",", f.Sel);
                await Aria2.Fuera(await Aria2.GidDe(f.Hash));   // por si se quedó a medias de un intento anterior
                var gid = (await Aria2.Rpc("addTorrent", Convert.ToBase64String(File.ReadAllBytes(RutaMeta(f.Hash))), new object[0], o))?.ToString();
                // dónde va a escribir de verdad (los nombres los decide aria2)
                var rutas = Aria2.Filas(await Aria2.Rpc("getFiles", gid)).Select(x => (x.TryGetValue("path", out var p) ? p?.ToString() ?? "" : "").Replace('/', '\\')).ToList(); var raiz = Path.GetFullPath(f.Dir).TrimEnd('\\') + "\\";
                string malo = rutas.Count != m.Archivos.Count || rutas.Any(r => !Path.GetFullPath(r).StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) ? "ese torrent quiere escribir fuera de su carpeta: no se baja" : "";
                bool control = File.Exists((m.Archivos.Count == 1 && rutas.Count == 1 ? rutas[0] : Path.Combine(f.Dir, m.Nombre)) + ".aria2"), mia = f.Rutas != null; bool revisar = comprobar;
                if (malo == "")
                    await Task.Run(() =>
                    {
                        var estaban = new List<string>();
                        for (int i = 0; i < rutas.Count; i++)
                        {
                            var fi = new FileInfo(rutas[i]); bool si = quiero.Contains(i + 1); if (fi.Exists && !mia) estaban.Add(rutas[i]);
                            // también los NO elegidos: los trozos de la frontera entre dos archivos escriben en los dos
                            if (fi.Exists && fi.Length > 0 && !control) { if (!mia && fi.Length != m.Archivos[i].Tam) { malo = "ya hay otro archivo que se llama «" + fi.Name + "» en esa carpeta: elige otra"; return; } revisar |= si; }
                            if (!si) continue;
                            if (!fi.Exists && control && f.Hecho > 0 && m.Archivos[i].Tam > 0) revisar = true;   // lo han borrado por fuera
                            if (!fi.Exists && m.Archivos[i].Tam > 64 << 20) Hueco(rutas[i], true, true);
                        }
                        if (!mia) f.NoBorrar = estaban;
                    });
                if (malo != "") { await Aria2.Fuera(gid); throw new InvalidOperationException(malo); }
                f.Rutas = rutas; if (revisar) await Aria2.Rpc("changeOption", gid, new Dictionary<string, object> { ["check-integrity"] = "true" });
                f.Gid = gid; f.Estado = "bajando"; f.Comparte = false; Guardar(); await Aria2.Rpc("unpause", gid);
            }
            catch (Exception ex) { Mal(f, ex); }
            finally { f.Empezando = false; }
        }
        public static async Task Pausar(FichaTor f)
        {
            if (!f.Activo && !(f.Acabado && f.Comparte)) return; bool acabado = f.Acabado; var g = f.Gid; f.Vel = f.Subida = 0; f.Media = 0;
            if (acabado) { f.Comparte = false; f.Gid = null; await Aria2.Fuera(g); return; }   // acabado: deja de compartir
            f.Estado = f.Estado == "info" ? "error" : "pausa"; if (f.Estado == "error") f.Error = "parado por ti"; if (f.Estado == "error") { f.Gid = null; await Aria2.Fuera(g); } else if (g != null) try { await Aria2.Rpc("forcePause", g); } catch (Exception ex) { App.Log("torrent pausar", ex); }
            Guardar();
        }
        public static async Task Seguir(FichaTor f)
        {
            if (f.Estado == "elegir") { AlElegir?.Invoke(f); return; }
            if (f.Estado == "error" && f.Total == 0 && f.Magnet != "") { f.Estado = "info"; f.Error = ""; f.SinNadie = 0; await Lanzar(f); return; }
            if (f.Estado == "pausa" && f.Gid != null && Aria2.Vivo)
            {
                var no = NoCabe(f.Dir, Math.Max(0, f.Quiere - f.Hecho), f); if (no != "") { f.Estado = "sitio"; f.Error = no; return; }
                try { await Aria2.Rpc("unpause", f.Gid); f.Estado = "bajando"; f.SinNadie = 0; Guardar(); return; } catch (InvalidOperationException) { }
            }
            await Empezar(f);
        }
        /// fuera de la lista. borrar = también lo bajado (solo sus archivos, dentro de su carpeta, y nunca los que ya estaban)
        public static async Task<bool> Quitar(FichaTor f, bool borrar)
        {
            await Aria2.Fuera(f.Gid); Fichas.Remove(f); Guardar(); try { File.Delete(RutaMeta(f.Hash)); } catch (IOException) { }
            if (!borrar || f.Rutas == null || f.Rutas.Count == 0) return false; await Task.Delay(600);   // que aria2 suelte los archivos
            return await Task.Run(() =>
            {
                bool algo = false; var raiz = Path.GetFullPath(f.Dir).TrimEnd('\\') + "\\"; var no = new HashSet<string>(f.NoBorrar ?? new List<string>(), StringComparer.OrdinalIgnoreCase); var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var r in f.Rutas.Concat(new[] { f.Rutas[0] + ".aria2", Path.Combine(f.Dir, f.Nombre) + ".aria2" }))
                {
                    var p = Path.GetFullPath(r); if (!p.StartsWith(raiz, StringComparison.OrdinalIgnoreCase) || no.Contains(r)) continue;
                    for (int i = 0; i < 8 && File.Exists(p); i++) try { File.Delete(p); algo = true; } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Threading.Thread.Sleep(250); }
                    for (var d = Path.GetDirectoryName(p); d != null && d.Length >= raiz.Length; d = Path.GetDirectoryName(d)) dirs.Add(d);
                }
                foreach (var d in dirs.OrderByDescending(x => x.Length)) try { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch (IOException) { }
                return algo;
            });
        }

        // ---------- cada segundo ----------
        static readonly object[] Claves = { "gid", "status", "totalLength", "completedLength", "downloadSpeed", "uploadSpeed", "uploadLength", "numSeeders", "connections", "errorCode", "errorMessage", "seeder", "verifiedLength", "verifyIntegrityPending" };
        /// ¿hay algo que necesite el motor?
        public static bool HayTrabajo { get { Leer(); return Fichas.Any(f => f.Activo || f.Comparte || f.Acabado && App.Aj.TorCompartir < 0 && f.Vueltas == 0); } }
        public static async Task Actualizar()
        {
            if (pidiendo) return; pidiendo = true; vueltas++;
            try
            {
                if (!Aria2.Vivo)
                {
                    Ocupado = false; foreach (var f in Fichas) { f.Gid = null; f.Vel = f.Subida = 0; f.Comparte = false; }
                    if (EsperanSitio && Aria2.Hay && vueltas % 5 == 0) await SiHaySitio();
                    if (Aria2.Vivo || !HayTrabajo || !Aria2.Hay) return;
                    // se ha cerrado solo (o es el arranque): se vuelve a abrir, pero no sin parar
                    while (arranques.Count > 0 && unchecked(App.Ahora - arranques.Peek()) > 600000) arranques.Dequeue();
                    if (arranques.Count >= 5) { foreach (var f in Fichas.Where(x => x.Activo)) { f.Estado = "error"; f.Error = "el motor se cierra solo todo el rato (¿el antivirus?). Mira Ajustes > Descargas"; } Guardar(); return; }
                    arranques.Enqueue(App.Ahora); if (!Aria2.Arrancar()) return;
                }
                foreach (var f in Fichas.Where(x => x.Gid == null && !x.Empezando).ToList())
                    if (f.Activo) await Lanzar(f);
                    else if (f.Acabado && f.Vueltas++ == 0 && App.Aj.TorCompartir < 0) await VolverACompartir(f);
                var por = new Dictionary<string, Dictionary<string, object>>();
                foreach (var x in Aria2.Filas(await Aria2.Rpc("tellActive", (object)Claves)).Concat(Aria2.Filas(await Aria2.Rpc("tellWaiting", 0, 1000, Claves))).Concat(Aria2.Filas(await Aria2.Rpc("tellStopped", 0, 1000, Claves)))) por[x["gid"].ToString()] = x;
                Ocupado = false;
                foreach (var f in Fichas.Where(x => x.Gid != null && !x.Empezando).ToList())
                    if (por.TryGetValue(f.Gid, out var d)) await Una(f, d); else if (!f.Acabado) f.Gid = null; else { f.Gid = null; f.Comparte = false; }
                ocioso = HayTrabajo || Fichas.Any(x => x.Empezando) ? 0 : ocioso + 1; if (ocioso > OciosoMax) { ocioso = 0; await Aria2.Apagar(); foreach (var f in Fichas) f.Gid = null; return; }
                if (vueltas % 5 == 0) await Sitio(); if (vueltas % 20 == 0 && Fichas.Any(f => f.Activo)) Guardar();
                if (App.Aj.TorDespierto && Fichas.Any(f => f.Estado == "bajando" && f.Vel > 0)) SetThreadExecutionState(1);   // que el PC no se duerma a medias
            }
            catch (Exception ex) when (ex is TaskCanceledException || ex is HttpRequestException) { Ocupado = Aria2.Vivo; }   // mudo, pero sigue
            catch (Exception ex) { App.Log("torrents", ex); }
            finally { pidiendo = false; }
        }
        public static int OciosoMax = 180; static int ocioso;   // segundos sin nada que hacer antes de cerrar el motor
        /// de «Qué gasta»: pausa lo que baja, deja de compartir y cierra el motor
        public static async Task PararTodo() { foreach (var f in Fichas.ToList()) try { await Pausar(f); } catch (Exception ex) { App.Log("torrent parar todo", ex); } await Aria2.Apagar(); }
        static async Task Una(FichaTor f, Dictionary<string, object> d)
        {
            string S(string k) => d.TryGetValue(k, out var v) ? v?.ToString() ?? "" : ""; long N(string k) => long.TryParse(S(k), out var n) ? n : 0; var st = S("status");
            f.Vel = N("downloadSpeed"); f.Subida = N("uploadSpeed"); f.Semillas = (int)N("numSeeders"); f.Conexiones = (int)N("connections"); if (N("uploadLength") > 0) f.Subido = N("uploadLength");
            f.Historia.Add(f.Vel); if (f.Historia.Count > 120) f.Historia.RemoveAt(0); f.Media = f.Media <= 0 ? f.Vel : f.Media * .9 + f.Vel * .1; f.SinNadie = f.Conexiones > 0 || f.Vel > 0 ? 0 : f.SinNadie + 1;
            f.Comprobando = S("verifyIntegrityPending") == "true" || d.ContainsKey("verifiedLength"); f.Comprobado = N("verifiedLength"); if (f.Comprobando) f.SinNadie = 0;
            if (f.Estado == "info")
            {
                if (st == "complete" || File.Exists(RutaMeta(f.Hash)))
                {
                    var g = f.Gid; f.Gid = null; await Aria2.Fuera(g);
                    try { var n = DeBytes(File.ReadAllBytes(RutaMeta(f.Hash))); n.Dir = f.Dir; n.Magnet = f.Magnet; n.Fecha = f.Fecha; Fichas[Fichas.IndexOf(f)] = n; Guardar(); await Decidir(n); } catch (Exception ex) { Mal(f, ex); }
                }
                else if (st == "error") { f.Estado = "error"; f.Error = Explicar(S("errorCode"), S("errorMessage")); }
                return;
            }
            if (st == "error")
            {
                f.Estado = S("errorCode") == "9" ? "sitio" : "error"; f.Error = f.Estado == "sitio" ? "El disco se ha llenado. Lo bajado está guardado: sigue sola cuando haya sitio." : Explicar(S("errorCode"), S("errorMessage")); f.Vel = f.Subida = 0; await Aria2.Fuera(f.Gid); f.Gid = null; Guardar(); return;
            }
            bool fin = st == "complete";
            if (!f.Comprobando && !f.Acabado)
            {
                if (f.Sel == null) { f.Hecho = N("completedLength"); fin |= f.Hecho >= f.Total && f.Total > 0; }
                else if (vueltas % 3 == 0 || fin)   // solo algunos archivos: aria2 cuenta el torrent entero, así que se suman los elegidos
                {
                    var l = Aria2.Filas(await Aria2.Rpc("getFiles", f.Gid)); f.Hecho = f.Sel.Where(i => i <= l.Count).Sum(i => long.TryParse(l[i - 1]["completedLength"].ToString(), out var n) ? n : 0); fin |= f.Hecho >= f.Quiere;
                }
            }
            if (fin && !f.Acabado)
            {
                f.Estado = "hecho"; f.Hecho = f.Quiere; f.Fecha = DateTime.UtcNow.Ticks; f.Vueltas = 1; Guardar(); var rs = f.Rutas.ToList(); _ = Task.Run(() => { foreach (var r in rs) if (File.Exists(r) && (File.GetAttributes(r) & FileAttributes.SparseFile) != 0) Hueco(r, false, false); });
                AlAcabar?.Invoke(f);
            }
            if (f.Acabado) { f.Comparte = st == "active"; if (!f.Comparte) { var g = f.Gid; f.Gid = null; await Aria2.Fuera(g); } }
        }
        // compartir «siempre»: al volver a abrir, lo acabado sigue compartiéndose (si los archivos siguen enteros en su sitio)
        static async Task VolverACompartir(FichaTor f)
        {
            var m = Meta(f); if (m == null || f.Rutas == null || f.Sel != null || f.Rutas.Count != m.Archivos.Count) return; for (int i = 0; i < f.Rutas.Count; i++) { var fi = new FileInfo(f.Rutas[i]); if (!fi.Exists || fi.Length != m.Archivos[i].Tam) return; }
            try { f.Gid = (await Aria2.Rpc("addTorrent", Convert.ToBase64String(File.ReadAllBytes(RutaMeta(f.Hash))), new object[0], new Dictionary<string, object> { ["dir"] = f.Dir, ["seed-time"] = Aria2.SeedTime, ["bt-seed-unverified"] = "true", ["allow-overwrite"] = "true" }))?.ToString(); } catch (InvalidOperationException ex) { App.Log("torrent compartir", ex); }
        }
        static async Task Sitio()
        {
            foreach (var f in Fichas.Where(x => x.Estado == "bajando" && x.Gid != null && !x.Comprobando).ToList())
            {
                var l = Libre(f.Dir); if (l < 0 || l > Reserva / 2 || f.Quiere - f.Hecho < l / 2) continue;
                f.Estado = "sitio"; f.Error = $"Parada: solo quedan {Util.Tam(l)} libres en {Path.GetPathRoot(f.Dir)}. Sigue sola cuando haya sitio."; f.Vel = f.Subida = 0; var g = f.Gid; f.Gid = null; await Aria2.Fuera(g); Guardar(); Avisar("Torrent parado: el disco está casi lleno.");
            }
            await SiHaySitio();
        }
        /// las que esperaban sitio
        public static async Task SiHaySitio() { foreach (var f in Fichas.Where(x => x.Estado == "sitio" && !x.Empezando).ToList()) if (f.Rutas != null && NoCabe(f.Dir, Math.Max(0, f.Quiere - f.Hecho) + Reserva, f) == "") await Empezar(f); }
        public static bool EsperanSitio => Fichas.Any(f => f.Estado == "sitio" && f.Rutas != null);

        static string Explicar(string cod, string m)
        {
            m = m ?? ""; if (cod == "9" || m.IndexOf("not enough disk space", StringComparison.OrdinalIgnoreCase) >= 0) return "no queda sitio en el disco";
            if (cod == "15" || cod == "16" || cod == "17" || cod == "18") return "no se puede escribir en esa carpeta (¿permisos, antivirus o el archivo abierto?)";
            if (m.IndexOf("shutting down", StringComparison.OrdinalIgnoreCase) >= 0) return "el motor se estaba cerrando: pulsa SEGUIR"; return m == "" ? "ha fallado sin decir por qué: pulsa SEGUIR para volver a intentarlo" : m;
        }

        // ---------- archivos «huecos» (sparse) ----------
        static void Hueco(string r, bool si, bool crear)
        {
            try
            {
                if (crear) Directory.CreateDirectory(Path.GetDirectoryName(r));
                using (var fs = new FileStream(r, crear ? FileMode.CreateNew : FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[] { (byte)(si ? 1 : 0) }; DeviceIoControl(fs.SafeFileHandle, 0x900C4, b, 1, IntPtr.Zero, 0, out _, IntPtr.Zero); }   // FSCTL_SET_SPARSE; si el disco no sabe, va como antes
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }   // aria2 lo creará a su manera
        }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(SafeFileHandle h, uint c, byte[] i, int ni, IntPtr o, int no, out int r, IntPtr ov);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetDiskFreeSpaceEx(string d, out long libre, out long total, out long todo);
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
    }
}
