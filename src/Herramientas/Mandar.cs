// =====================================================================
//  MANDAR ARCHIVOS (27/12/2026, lo eligió el usuario: «de tu PC al de tu amigo, directo»; botón c00lgui:mandar). Sueltas algo, sale un código, tu amigo lo pega en su c00lgui y le baja. Sin web, sin límite y cifrado.
//  Motor: sendme 0.37.3, de n0 (MIT / Apache 2.0; por dentro, iroh): se baja de su GitHub con huella fija. Va directo de PC a PC; si las dos redes no se dejan, pasa cifrado por un intermediario. Por qué no croc: siempre pasa por su servidor.
//  EL CÓDIGO: «c00l-» + el ticket de sendme (de tipo relay: NO lleva la IP, porque la gente lo pega en Discord) + nombre y tamaño, para enseñarlos antes de aceptar. Todo lo que trae un código es de otra persona: no se cree nada.
//  Al llegar: carpeta propia (.recibiendo\<clave>) y luego se pasa a la buena sin pisar nada. Hace falta el DOBLE de sitio un momento (el motor copia). Se le pone la marca de «viene de internet» para que Windows avise si es un programa.
//  Si se corta, SEGUIR lo retoma donde estaba. Pruebas: EXE_MAN_LOCAL=1 (solo este PC: ni aviso del cortafuegos).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Mandar
    {
        const string Num = "0.37.3", ShaZip = "7df6a301323ec5c39036054cbaec9ba5791a46bc00587773adb03d50973accce", ShaExe = "63c021de5a6a7b5b95625a6bdb71e6404933ff985fcef7adbc323b1bedbaa4d1", Url = "https://github.com/n0-computer/sendme/releases/download/v" + Num + "/sendme-v" + Num + "-windows-x86_64.zip";
        static string Dir => Lab.Ruta("mandar"); public static string Motor_ => Path.Combine(Dir, "sendme.exe"); static bool Local => Environment.GetEnvironmentVariable("EXE_MAN_LOCAL") == "1";
        public class Datos { public string Carpeta = ""; public bool Visto; public List<Espera> Medias = new List<Espera>(); } public class Espera { public string Codigo = "", Nombre = ""; public long Tam; public string Clave = "", Carpeta = ""; }
        static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("mandar.json"); static void Guardar() => Almacen.Guardar("mandar.json", D_);
        public static string Carpeta => D_.Carpeta != "" && Directory.Exists(D_.Carpeta) ? D_.Carpeta : Path.Combine(Util.Carpeta(), "De mis amigos");

        public class Envio { public bool Llega; public string Nombre = "", Ruta = "", Codigo = "", Estado = "", Fallo = "", Como = ""; public long Tam; public double Pct, Vel; public bool Acabado, Entregado; internal Consola C; internal bool Parado; internal Espera E; internal readonly Dictionary<int, (double h, double k)> Trozos = new Dictionary<int, (double, double)>(); internal string Pide = "", PideVisto = ""; internal double Llevo { get { lock (Trozos) return Trozos.Values.Sum(x => x.h); } } public bool Vivo => C != null && C.Viva; }
        public static readonly List<Envio> L = new List<Envio>(); static readonly System.Windows.Forms.Timer reloj = Reloj(); static System.Windows.Forms.Timer Reloj() { var t = new System.Windows.Forms.Timer { Interval = 400 }; t.Tick += (s, e) => { try { Mira(); } catch (Exception ex) { App.Log("mandar", ex); } }; return t; }
        static bool bajando; static double pct;

        // ---------- el código ----------
        const string A32 = "abcdefghijklmnopqrstuvwxyz234567";
        internal static byte[] De32(string s) { var r = new List<byte>(); int b = 0, n = 0; foreach (var c in s) { int v = A32.IndexOf(c); if (v < 0) return null; b = b << 5 | v; n += 5; if (n >= 8) { n -= 8; r.Add((byte)(b >> n)); b &= (1 << n) - 1; } } return r.ToArray(); }
        internal static string A32De(byte[] d) { var r = new StringBuilder(); int b = 0, n = 0; foreach (var x in d) { b = b << 8 | x; n += 8; while (n >= 5) { n -= 5; r.Append(A32[b >> n & 31]); b &= (1 << n) - 1; } } if (n > 0) r.Append(A32[b << 5 - n & 31]); return r.ToString(); }
        public static string Codigo(string ticket, string nombre, long tam) { var t = De32(ticket.Substring(4)); var n = Encoding.UTF8.GetBytes(nombre.Length > 120 ? nombre.Substring(0, 120) : nombre); var b = new[] { (byte)1, (byte)(t.Length >> 8), (byte)t.Length }.Concat(t).Concat(BitConverter.GetBytes(tam)).Concat(n).ToArray(); return "c00l-" + Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
        /// null si no es un código nuestro. El nombre sale limpio: sirve para enseñarlo, nunca como ruta
        public static (string ticket, string nombre, long tam)? Leer(string c)
        {
            try
            {
                var m = Regex.Match(c ?? "", @"c00l-([A-Za-z0-9_-]{60,2000})"); if (!m.Success) return null; var s = m.Groups[1].Value.Replace('-', '+').Replace('_', '/'); var b = Convert.FromBase64String(s.PadRight((s.Length + 3) / 4 * 4, '=')); if (b[0] != 1) return null; int n = b[1] << 8 | b[2]; if (n < 40 || n > b.Length - 11) return null;
                long tam = BitConverter.ToInt64(b, 3 + n); if (tam < 0 || tam > 1L << 50) return null; var nom = new string(Encoding.UTF8.GetString(b, 11 + n, b.Length - 11 - n).Where(x => !char.IsControl(x) && char.GetUnicodeCategory(x) != System.Globalization.UnicodeCategory.Format && "\\/:*?\"<>|".IndexOf(x) < 0).ToArray()).Trim(' ', '.'); return ("blob" + A32De(b.Skip(3).Take(n).ToArray()), nom == "" ? "archivo" : nom, tam);
            }
            catch { return null; }
        }

        // ---------- el motor ----------
        public static bool Hay => File.Exists(Motor_); static bool mirado;
        static async Task Preparar()
        {
            if (Hay && !mirado) { if (!string.Equals(await Task.Run(() => Almacen.Sha256(File.ReadAllBytes(Motor_))), ShaExe, StringComparison.OrdinalIgnoreCase)) File.Delete(Motor_); else mirado = true; } if (Hay) return; if (bajando) throw new Web.Error(0, "ya lo estoy preparando. Espera un momento."); bajando = true; pct = 0; V.Construir();
            try { var z = Path.Combine(Dir, "sendme.zip"); await Piezas.Bajar(Url, ShaZip, z, p => pct = p); using (var a = System.IO.Compression.ZipFile.OpenRead(z)) using (var s = a.Entries.First(x => x.Name == "sendme.exe").Open()) using (var f = File.Create(Motor_ + ".parte")) s.CopyTo(f); File.Delete(z); if (!string.Equals(Almacen.Sha256(File.ReadAllBytes(Motor_ + ".parte")), ShaExe, StringComparison.OrdinalIgnoreCase)) throw new Exception("el programa ha llegado mal. Prueba otra vez."); File.Move(Motor_ + ".parte", Motor_); mirado = true; } finally { bajando = false; V.Construir(); }
        }
        static IEnumerable<string> Aislado => Local ? new[] { "--magic-ipv4-addr", "127.0.0.1:0", "--magic-ipv6-addr", "[::1]:0" } : new string[0];
        static long Peso(string r) => File.Exists(r) ? new FileInfo(r).Length : new DirectoryInfo(r).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);

        public static async Task Manda(string[] rutas)
        {
            rutas = rutas.Where(r => File.Exists(r) || Directory.Exists(r)).Select(Path.GetFullPath).ToArray(); if (rutas.Length == 0) return; if (rutas.Any(r => Path.GetPathRoot(r) == r)) throw new Web.Error(0, "un disco entero no. Elige una carpeta."); string ruta = rutas[0], junta = null; V.Di("Preparando… Con archivos grandes tarda un poco."); await Preparar(); if (rutas.Length > 1) { junta = Path.Combine(Dir, "juntos", Guid.NewGuid().ToString("N").Substring(0, 8), "Archivos " + DateTime.Now.ToString("d-M HH.mm")); await Task.Run(() => Junta(rutas, junta)); ruta = junta; }
            var tmp = Path.Combine(Dir, "tmp"); Directory.CreateDirectory(tmp); var e = new Envio { Nombre = Path.GetFileName(ruta), Ruta = ruta, Tam = await Task.Run(() => Peso(ruta)), Estado = "Preparando…" }; e.C = new Consola(Motor_, new[] { "send", "--ticket-type", "relay" }.Concat(Aislado).Concat(new[] { ruta }), tmp); e.C.AlPintar = () => Sirve(e); L.Insert(0, e); reloj.Start(); V.Construir();
        }
        /// varios archivos sueltos: una carpeta con «enlaces» a ellos, que no ocupa nada. Si están en otro disco no se puede
        static void Junta(string[] rs, string d) { Directory.CreateDirectory(d); foreach (var r in rs) { if (Directory.Exists(r)) foreach (var f in Directory.EnumerateFiles(r, "*", SearchOption.AllDirectories)) Une(f, Path.Combine(d, Path.GetFileName(r), f.Substring(r.Length).TrimStart('\\'))); else Une(r, Path.Combine(d, Path.GetFileName(r))); } }
        static void Une(string f, string a) { Directory.CreateDirectory(Path.GetDirectoryName(a)); a = Piezas.Libre(a); if (!CreateHardLink(a, f, IntPtr.Zero)) throw new Web.Error(0, "de varios a la vez solo puedo si están en el mismo disco que Windows. Mételos en una carpeta y suelta la carpeta."); }

        public static async Task Recibe(string codigo)
        {
            var c = Leer(codigo); if (c == null) throw new Web.Error(0, Sala.LeeCodigo(codigo) != null ? "ese código es de «Ver juntos». Ábrelo y pégalo allí." : "eso no es un código de c00lgui. Pídele que lo copie entero."); var (tk, nom, tam) = c.Value; if (L.Any(x => x.Llega && x.Vivo && x.Codigo == codigo.Trim())) throw new Web.Error(0, "ese ya está bajando."); var ca = Carpeta; Directory.CreateDirectory(ca); long libre = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(ca))).AvailableFreeSpace; if (libre < tam * 2 + (200L << 20)) throw new Web.Error(0, "no cabe: ocupa " + Util.Tam(tam) + " y mientras baja hace falta el doble. Te quedan " + Util.Tam(libre) + ".");
            await Preparar(); var clave = Almacen.Sha256(Encoding.UTF8.GetBytes(nom + "|" + tam)).Substring(0, 16); var d = Path.Combine(ca, ".recibiendo", clave); if (L.Any(x => x.Llega && x.Vivo && x.E.Clave == clave)) throw new Web.Error(0, "ese ya está bajando."); Directory.CreateDirectory(d); try { File.SetAttributes(Path.Combine(ca, ".recibiendo"), FileAttributes.Directory | FileAttributes.Hidden); } catch { }
            foreach (var x in Directory.GetFileSystemEntries(d).Where(x => !Path.GetFileName(x).StartsWith(".sendme-recv-"))) if (Directory.Exists(x)) Directory.Delete(x, true); else File.Delete(x);   // de una vez que se cortó justo al copiar: si no, el motor no sigue
            var es = new Espera { Codigo = codigo.Trim(), Nombre = nom, Tam = tam, Clave = clave, Carpeta = ca }; D_.Medias.RemoveAll(m => m.Clave == clave); D_.Medias.Add(es); Guardar(); L.RemoveAll(x => x.Llega && !x.Vivo && x.E?.Clave == clave); var e = new Envio { Llega = true, Nombre = nom, Tam = tam, Codigo = es.Codigo, E = es, Estado = "Buscando a tu amigo…" }; e.C = new Consola(Motor_, new[] { "receive" }.Concat(Aislado).Concat(new[] { tk }), d); L.Insert(0, e); reloj.Start(); V.Construir();
        }

        // ---------- por dónde va ----------
        static readonly Regex barra = new Regex(@"([\d.,]+) (B|KiB|MiB|GiB|TiB)/([\d.,]+) (B|KiB|MiB|GiB|TiB)(?: ([\d.,]+) (B|KiB|MiB|GiB|TiB)/s)?"); static double By(string n, string u) => Util.Num(n.Replace(",", "")) * Math.Pow(1024, Array.IndexOf(new[] { "B", "KiB", "MiB", "GiB", "TiB" }, u));
        static void Mira()
        {
            bool cambia = false; foreach (var e in L.Where(x => x.C != null && !x.Acabado).ToList())
            {
                var ls = e.C.Lineas(); var antes = e.Estado; var b = ls.Select(x => barra.Match(x)).LastOrDefault(m => m.Success);
                if (e.Llega)
                {
                    foreach (var l in ls) if (l.Contains("connected directly")) e.Como = "Directo, de PC a PC"; else if (l.Contains("connected via relay")) e.Como = "Por un intermediario (cifrado)";
                    if (b != null && ls.Any(l => l.Contains("Downloading"))) { e.Pct = Math.Min(1, By(b.Groups[1].Value, b.Groups[2].Value) / Math.Max(1, By(b.Groups[3].Value, b.Groups[4].Value))); e.Vel = b.Groups[5].Success ? By(b.Groups[5].Value, b.Groups[6].Value) : 0; e.Estado = "Bajando"; } else if (e.Pct > 0.5 && ls.Any(l => l.Contains("exporting"))) e.Estado = "Guardándolo…";
                    if (!e.C.Viva) { cambia = true; if (e.C.Codigo == 0) Termina(e); else { e.Acabado = true; e.Vel = 0; if (!e.Parado) { e.Fallo = Porque(ls); App.Log("mandar: motor", new Exception(string.Join(" | ", ls.Where(l => l != "").Skip(Math.Max(0, ls.Count(l => l != "") - 4)).Select(l => Regex.Replace(l, "blob[a-z2-7]{40,}", "…"))))); } } }
                }
                else
                {
                    if (e.Codigo == "") { var t = ls.Select(l => Regex.Match(l, @"sendme receive (blob[a-z2-7]+)")).FirstOrDefault(m => m.Success); if (t != null) { e.Codigo = Codigo(t.Groups[1].Value, e.Nombre, e.Tam); e.Estado = "Esperando a tu amigo"; cambia = true; V.Di("Listo. Copia el código y pásaselo."); } else if (b != null) e.Pct = By(b.Groups[1].Value, b.Groups[2].Value) / Math.Max(1, By(b.Groups[3].Value, b.Groups[4].Value)); }
                    else { var y = ls.FirstOrDefault(l => Regex.IsMatch(l, @" r \d+/\d+ i \d+ ") && barra.IsMatch(l)); if (y != null) { e.Estado = "Mandando"; e.Entregado = false; e.Pct = Math.Min(1, e.Llevo / Math.Max(1, e.Tam)); } else if (e.Estado == "Mandando" || e.Pide != e.PideVisto) { e.PideVisto = e.Pide; e.Pct = Math.Min(1, e.Llevo / Math.Max(1, e.Tam)); e.Entregado = e.Pct > 0.95 || e.Tam - e.Llevo < 8 << 20;   /* el último trozo casi nunca llega a enseñarlo */ e.Estado = e.Entregado ? "Parece que ya lo tiene" : "Ha dejado de bajar. Pregúntale si lo tiene; si no, que pulse SEGUIR"; cambia = true; if (e.Entregado) Gratis.Avisar("Tu amigo ya tiene «" + e.Nombre + "»."); } }
                    if (!e.C.Viva && !e.Parado) { e.Acabado = true; e.Fallo = Porque(ls); cambia = true; }
                }
                if (antes != e.Estado) cambia = true;
            }
            if (L.Any(e => e.Vivo && (e.Estado == "Bajando" || e.Estado == "Mandando"))) SetThreadExecutionState(1);   // que el PC no se duerma a medias
            if (!L.Any(e => e.Vivo && !e.Acabado)) reloj.Stop(); if (cambia) V.Construir(); else foreach (var c in barras) if (!c.IsDisposed) c.Invalidate();
        }
        static readonly Regex sirve = new Regex(@" r (\d+/\d+) i (\d+) ");
        /// lo que lleva mandado. El motor lo enseña archivo por archivo (i = cuál) y lo borra al acabar: hay que mirarlo cada vez que escribe
        static void Sirve(Envio e) { foreach (var l in e.C.Lineas()) { var s = sirve.Match(l); if (!s.Success) continue; var m = barra.Match(l); if (!m.Success) continue; double h = By(m.Groups[1].Value, m.Groups[2].Value), k = By(m.Groups[3].Value, m.Groups[4].Value); int i = int.Parse(s.Groups[2].Value); lock (e.Trozos) { if (e.Pide != s.Groups[1].Value) { e.Pide = s.Groups[1].Value; e.Trozos.Clear(); } if (!e.Trozos.TryGetValue(i, out var a) || h > a.h) e.Trozos[i] = (h, k); } } }
        static string Porque(string[] ls) { var t = string.Join(" ", ls); return Regex.IsMatch(t, "not enough space|os error 112") ? "No queda sitio en el disco." : Regex.IsMatch(t, "already exists") ? "Ya había algo con ese nombre. Pulsa SEGUIR." : Regex.IsMatch(t, "timed out|connect|No addressing|closed|lost|reset", RegexOptions.IgnoreCase) ? "No encuentro a tu amigo. Tiene que tener su c00lgui abierto y el envío puesto." : "Se ha parado. Pulsa SEGUIR y continúa donde estaba."; }
        static void Termina(Envio e)
        {
            e.Acabado = true; e.Vel = 0; var d = Path.Combine(e.E.Carpeta, ".recibiendo", e.E.Clave); try
            {
                var x = Directory.GetFileSystemEntries(d).FirstOrDefault(f => !Path.GetFileName(f).StartsWith(".sendme-")); if (x == null) { e.Fallo = "Ha llegado vacío."; return; } var a = Piezas.Libre(Path.Combine(e.E.Carpeta, Path.GetFileName(x))); if (Directory.Exists(x)) Directory.Move(x, a); else File.Move(x, a);
                foreach (var f in File.Exists(a) ? new[] { a } : Directory.EnumerateFiles(a, "*", SearchOption.AllDirectories).ToArray()) Marca(f); try { Directory.Delete(d, true); var r = Path.Combine(e.E.Carpeta, ".recibiendo"); if (!Directory.EnumerateFileSystemEntries(r).Any()) Directory.Delete(r); } catch { }
                e.Ruta = a; e.Nombre = Path.GetFileName(a); e.Pct = 1; e.Estado = "Aquí lo tienes"; D_.Medias.RemoveAll(m => m.Clave == e.E.Clave); Guardar(); Gratis.Avisar("Ha llegado «" + e.Nombre + "».");
            }
            catch (Exception ex) { App.Log("mandar: acabar", ex); e.Fallo = "Ha llegado, pero no lo he podido guardar: " + Red.Explicar(ex); }
        }
        /// «viene de internet»: así Windows pregunta antes de abrir un programa
        static void Marca(string f) { var h = CreateFile(f + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0x80, IntPtr.Zero); if (h.IsInvalid) return; using (var s = new FileStream(h, FileAccess.Write)) { var b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n"); s.Write(b, 0, b.Length); } }
        static async Task Quita(Envio e) { e.Parado = true; e.Acabado = true; if (e.C != null) await e.C.Parar(); if (!e.Llega) { Junto(e); L.Remove(e); } else { e.Fallo = ""; e.Estado = "En pausa"; } V.Construir(); }
        static void Junto(Envio e) { var j = Path.Combine(Dir, "juntos") + "\\"; try { if (e.Ruta.StartsWith(j)) Directory.Delete(Path.GetDirectoryName(e.Ruta), true); } catch { } }   // son enlaces: lo de la persona sigue en su sitio
        static void Tira(Espera m) { try { var d = Path.Combine(m.Carpeta, ".recibiendo", m.Clave); if (m.Clave.Length == 16 && Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception ex) { App.Log("mandar: tirar", ex); } D_.Medias.Remove(m); Guardar(); L.RemoveAll(x => x.E?.Clave == m.Clave); }

        // ---------- ventana ----------
        public static readonly Vista V = new Vista("Mandar archivos", 700, 600, Construir) { Pie = () => L.Any(e => e.Vivo && !e.Llega) ? "No cierres c00lgui ni apagues el PC hasta que lo tenga." : "De tu PC al suyo, cifrado. No se guarda en ninguna web.", Soltar = a => { pag = "m"; V.Hacer(() => Manda(a)); } };
        static string pag = "m", pega = ""; static readonly List<Lienzo> barras = new List<Lienzo>();
        public static void Mostrar() => V.Mostrar(); public static void MostrarCon(string[] r) { pag = "m"; V.Mostrar(); V.Hacer(() => Manda(r)); }
        public static void CerrarTodo() { reloj.Stop(); foreach (var e in L) { e.Parado = true; try { if (e.Vivo) e.C.Parar().Wait(5000); } catch { } if (!e.Llega) Junto(e); } L.Clear(); V.Cerrar(); }
        static void Construir()
        {
            barras.Clear(); int w = V.Ancho - 24, y = 6; V.Sitio = pag; V.Fila(new[] { ("m", "MANDAR"), ("r", "RECIBIR") }, pag, 4, y, 150, v => pag = v, 34); y += 48;
            if (bajando) { V.T("Preparando el motor (4 MB, solo la primera vez)…", 6, y, w, 22, 10.5, Vista.Blanco); y += 30; }
            if (pag == "m")
            {
                V.B("ELEGIR ARCHIVOS", 4, y, 200, 40, () => { using (var d = new OpenFileDialog { Multiselect = true, Title = "¿Qué le mandas?" }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Manda(d.FileNames)); }, 10.5, true); V.B("UNA CARPETA", 212, y, 150, 40, () => { using (var d = new FolderBrowserDialog { Description = "¿Qué carpeta le mandas?" }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Manda(new[] { d.SelectedPath })); }, 9.5); V.T("o suéltalo aquí encima", 376, y + 11, 250, 20, 10, Vista.Gris); y += 54;
                var l = L.Where(e => !e.Llega).ToList(); foreach (var e in l) y = Ficha(e, y, w); if (l.Count == 0) { y = V.Parrafo("1.  Elige lo que quieras mandar. Da igual lo que ocupe.\n2.  Copia el código y pásaselo a tu amigo, por Discord o por donde sea.\n3.  Tu amigo lo pega en su c00lgui, en RECIBIR, y le empieza a bajar.", 6, y, w, 10.5, Vista.Blanco) + 6; y = V.Parrafo("Los dos tenéis que tener el PC encendido hasta que acabe. La velocidad depende de tu subida.", 6, y, w, 9.5, Vista.Gris); y = V.Parrafo("Quien tenga el código puede bajarlo mientras lo tengas puesto. Al ir directo, tu amigo podría ver tu dirección de internet: mándalo solo a gente de confianza.", 6, y, w, 9.5, Vista.Gris); }
            }
            else
            {
                V.Caja("codigo", pega, "Pega aquí el código que te ha pasado", 4, y, 440, 3000, t => { bool a = Leer(pega) != null; pega = t; if (a != (Leer(t) != null)) V.F.BeginInvoke((Action)V.Construir); }, t => V.Hacer(Recibir)); V.B("PEGAR", 452, y, 90, 30, () => { try { pega = Lab.Prueba ? pega : Clipboard.GetText(); } catch { } V.Construir(); }, 9); y += 40; var c = Leer(pega);
                if (c != null) { V.T("Te mandan  «" + c.Value.nombre + "»  ·  " + Util.Tam(c.Value.tam), 6, y, w - 160, 40, 11, Color.White, true); V.B("BAJARLO", 500, y - 2, 150, 36, () => V.Hacer(Recibir), 10.5, true); y += 44; y = V.Parrafo("Acéptalo solo si sabes quién te lo manda.", 6, y, w, 9.5, Vista.Ambar); }
                foreach (var e in L.Where(e => e.Llega).ToList()) y = Ficha(e, y + 4, w); foreach (var m in D_.Medias.Where(m => !L.Any(x => x.E?.Clave == m.Clave)).ToList()) { var q = m; V.T(m.Nombre, 10, y + 6, w - 290, 20, 10.5, Color.White, true); V.T("A medias  ·  " + Util.Tam(m.Tam), 10, y + 26, 300, 18, 9, Vista.Gris); V.B("SEGUIR", w - 236, y + 8, 110, 30, () => V.Hacer(() => Recibe(q.Codigo)), 9, true); V.B(V.Pregunta("t" + m.Clave) ? "¿SEGURO?" : "TIRAR", w - 118, y + 8, 110, 30, () => { if (V.Seguro("t" + q.Clave)) { Tira(q); V.Construir(); } }, 9); y += 56; }
                y += 6; V.T("Se guarda en:  " + Carpeta, 6, y + 5, w - 250, 20, 9.5, Vista.Gris); V.B("CAMBIAR", w - 206, y, 96, 28, () => { using (var d = new FolderBrowserDialog { SelectedPath = Carpeta }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) { D_.Carpeta = d.SelectedPath; Guardar(); V.Construir(); } }, 8.5); V.B("ABRIRLA", w - 104, y, 96, 28, () => { Directory.CreateDirectory(Carpeta); Vista.Abrir(Carpeta); }, 8.5); y += 36;
            }
            if (!D_.Visto && !Local) y = V.Parrafo("La primera vez, Windows puede preguntar si deja que «sendme» use la red. Dile que sí: es lo que lleva el archivo.", 6, y + 6, w, 9.5, Vista.Ambar);
        }
        static async Task Recibir() { var c = pega; await Recibe(c); pega = ""; V.Construir(); }
        static int Ficha(Envio e, int y, int w)
        {
            V.T(e.Nombre, 10, y + 4, w - 190, 20, 11, Color.White, true); V.T(Util.Tam(e.Tam), w - 170, y + 5, 160, 18, 9.5, Vista.Gris); y += 26; bool en = !e.Acabado && (e.Estado == "Bajando" || e.Estado == "Mandando" || e.Estado.StartsWith("Prep"));
            if (en) { barras.Add(V.Pinta(8, y, w - 16, 20, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 16, 20); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)((w - 16) * Math.Max(0, Math.Min(1, e.Pct))), 20); using (var f = G.FntP("Arial", 9, FontStyle.Bold)) { double falta = e.Vel > 0 ? e.Tam * (1 - e.Pct) / e.Vel : 0; g.DrawString(e.Estado + "  " + (e.Pct * 100).ToString("0") + " %" + (e.Vel > 0 ? "   ·   " + Util.Tam(e.Vel) + " por segundo   ·   faltan " + Util.Reloj(falta) : ""), f, Brushes.White, 6, 2); } })); y += 26; if (e.Como != "") { V.T(e.Como, 10, y, w - 20, 18, 9, Vista.Gris); y += 20; } }
            else { V.T(e.Fallo != "" ? e.Fallo : e.Estado, 10, y, w - 20, 20, 10, e.Fallo != "" ? Vista.Ambar : e.Entregado || e.Llega && e.Pct >= 1 ? Vista.Verde : Vista.Blanco); y += 24; }
            if (e.Llega) { if (!e.Acabado) V.B("PAUSAR", 8, y, 120, 30, () => V.Hacer(() => Quita(e)), 9); else if (e.Pct >= 1 && e.Fallo == "") { V.B("VERLO", 8, y, 120, 30, () => { Vista.UltimoAbierto = e.Ruta; if (!Lab.Prueba) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + e.Ruta + "\""); }, 9, true); V.B("BUSCAR VIRUS", 136, y, 140, 30, () => { if (!Lab.Prueba) Escaner.Mostrar(new[] { e.Ruta }); }, 9); V.B("QUITAR DE AQUÍ", 284, y, 140, 30, () => { L.Remove(e); V.Construir(); }, 9); } else { V.B("SEGUIR", 8, y, 120, 30, () => V.Hacer(() => Recibe(e.Codigo)), 9, true); V.B(V.Pregunta("t" + e.E.Clave) ? "¿SEGURO?" : "TIRAR", 136, y, 120, 30, () => { if (V.Seguro("t" + e.E.Clave)) { Tira(e.E); V.Construir(); } }, 9); } }
            else { if (e.Codigo != "" && !e.Acabado) V.B("COPIAR EL CÓDIGO", 8, y, 190, 32, () => { D_.Visto = true; Guardar(); V.Copiar(e.Codigo, "Copiado. Pégaselo a tu amigo."); }, 9.5, true); V.B(e.Acabado ? "QUITAR DE AQUÍ" : "DEJAR DE MANDARLO", e.Codigo != "" && !e.Acabado ? 206 : 8, y, 180, 32, () => V.Hacer(() => Quita(e)), 9); }
            return y + 46;
        }
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateHardLink(string n, string f, IntPtr a);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string n, uint a, uint s, IntPtr sa, uint c, uint f, IntPtr t);
    }
}
