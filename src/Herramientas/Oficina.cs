// =====================================================================
//  DOCUMENTOS, HOJAS DE CÁLCULO Y PRESENTACIONES (26/12/2026; botones c00lgui:documentos, hojas y presentaciones). Lo pidió el usuario: nuestro propio Word, Excel y PowerPoint.
//  La pantalla es una página web (carpeta oficina\) en WebView2; aquí solo se abren y guardan archivos. Un .docx, .xlsx o .pptx es un .zip con XML dentro (Paquete).
//  REGLA: lo que no entendemos NO se pierde. La página solo cambia las piezas que ha tocado el usuario; las demás se copian tal cual (gráficos, macros, encabezados...).
//  Guardar: se escribe aparte y se cambia al final; antes de pisar un archivo por primera vez se guarda una copia (oficina\copias, las 20 últimas).
//  Si se va la luz: borradores en oficina\borradores, y la próxima vez se ofrecen. Varias ventanas a la vez; al cerrar una se suelta su memoria.
//  Pruebas: EXE_LAB_DIR (los datos), Oficina.PruebaRuta (en vez de la ventana de elegir archivo). bash pruebas/oficina.sh <carpeta nueva>
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    /// un .docx / .xlsx por dentro: nombre de la pieza -> contenido
    public class Paquete
    {
        const long MAX = 600L << 20; public readonly Dictionary<string, byte[]> P = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase); readonly List<string> orden = new List<string>();
        public static Paquete Leer(string ruta)
        {
            var p = new Paquete(); using (var f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var c = new byte[8]; int n = f.Read(c, 0, 8); f.Position = 0;
                if (n >= 4 && c[0] == 0xD0 && c[1] == 0xCF) throw new Oficina.Aviso("Este archivo es del formato viejo (.doc, .xls o .ppt) o tiene contraseña. Ábrelo con Office y guárdalo como .docx, .xlsx o .pptx sin contraseña.");
                if (n < 4 || c[0] != 'P' || c[1] != 'K') throw new Oficina.Aviso("Este archivo está dañado o no es de Office.");
                long total = 0; try
                {
                    using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                    {
                        if (z.Entries.Count > 20000) throw new Oficina.Aviso("Este archivo es demasiado grande.");
                        foreach (var e in z.Entries)
                        {
                            if (e.FullName.EndsWith("/")) continue; using (var s = e.Open()) using (var m = new MemoryStream())
                            {
                                var b = new byte[81920]; int k; while ((k = s.Read(b, 0, b.Length)) > 0) { total += k; if (total > MAX) throw new Oficina.Aviso("Este archivo es demasiado grande."); m.Write(b, 0, k); }   // se cuenta lo leído, no lo que dice el zip
                                p.Poner(e.FullName.Replace('\\', '/'), m.ToArray());
                            }
                        }
                    }
                }
                catch (InvalidDataException) { throw new Oficina.Aviso("Este archivo está dañado: no se puede leer."); }
            }
            return p;
        }
        public void Poner(string n, byte[] b) { if (!P.ContainsKey(n)) orden.Add(n); P[n] = b; }
        public void Quitar(string n) { if (P.Remove(n)) orden.RemoveAll(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)); }
        public Paquete Copia() { var q = new Paquete(); foreach (var n in orden) q.Poner(n, P[n]); return q; }
        public void Escribir(Stream s)
        {
            using (var z = new ZipArchive(s, ZipArchiveMode.Create, true))
                foreach (var n in orden.OrderBy(x => x == "[Content_Types].xml" ? 0 : x == "_rels/.rels" ? 1 : 2)) using (var o = z.CreateEntry(n, CompressionLevel.Optimal).Open()) o.Write(P[n], 0, P[n].Length);
        }
        public static bool EsTexto(string n) { n = n.ToLowerInvariant(); return n.EndsWith(".xml") || n.EndsWith(".rels"); }
        public static string Texto(byte[] b) { using (var r = new StreamReader(new MemoryStream(b), new UTF8Encoding(false), true)) return r.ReadToEnd(); }
    }

    /// un programa de la oficina: todo lo que cambia de uno a otro
    public class OfiTipo
    {
        public string Clave, Titulo, Pagina, Nombre, Que, Ext, ExtMacros; public string[] Exts;
        public string Filtro => Titulo + "|" + string.Join(";", Exts.Select(x => "*" + x)) + "|Todos|*.*";
        public static readonly OfiTipo[] Todos = {
            new OfiTipo { Clave = "doc", Titulo = "Documentos", Pagina = "documento.html", Nombre = "Documento", Que = "Documento", Ext = ".docx", ExtMacros = ".docm", Exts = new[] { ".docx", ".docm", ".txt" } },
            new OfiTipo { Clave = "hoja", Titulo = "Hojas de cálculo", Pagina = "hoja.html", Nombre = "Libro", Que = "Hoja de cálculo", Ext = ".xlsx", ExtMacros = ".xlsm", Exts = new[] { ".xlsx", ".xlsm", ".csv" } },
            new OfiTipo { Clave = "pres", Titulo = "Presentaciones", Pagina = "presentacion.html", Nombre = "Presentación", Que = "Presentación", Ext = ".pptx", ExtMacros = ".pptm", Exts = new[] { ".pptx", ".pptm", ".ppsx" } } };
        public static OfiTipo De(string clave) => Todos.First(x => x.Clave == clave);
        public static OfiTipo DeRuta(string ruta) => Todos.FirstOrDefault(x => x.Exts.Contains(Oficina.Ext(ruta)));
    }

    public static class Oficina
    {
        public class Aviso : Exception { public Aviso(string m) : base(m) { } }   // fallo normal: se enseña, no se apunta
        public static readonly List<VentanaOficina> Ventanas = new List<VentanaOficina>();
        /// pruebas: la ruta que se «elige» en vez de abrir la ventana de Windows
        public static Func<bool, string> PruebaRuta;
        public static bool Es(string r) => OfiTipo.DeRuta(r) != null; internal static string Ext(string r) => (Path.GetExtension(r) ?? "").ToLowerInvariant();
        internal static readonly JavaScriptSerializer Js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };
        internal static string Dir(string s) { var d = Lab.Ruta("oficina", s); Directory.CreateDirectory(d); return d; }

        public static void Documentos() => Enseñar("doc"); public static void Hojas() => Enseñar("hoja"); public static void Presentaciones() => Enseñar("pres");
        static void Enseñar(string tipo) { var v = Ventanas.LastOrDefault(x => x.Tipo == tipo && !x.IsDisposed); if (v == null) { Nueva(tipo, null); return; } if (v.WindowState == FormWindowState.Minimized) v.WindowState = FormWindowState.Normal; v.Show(); VentanaHerr.AlaVista(v); v.Activate(); }
        public static void Abrir(string ruta)
        {
            var ya = Ventanas.FirstOrDefault(x => !x.IsDisposed && string.Equals(x.Ruta, ruta, StringComparison.OrdinalIgnoreCase)); if (ya != null) { if (ya.WindowState == FormWindowState.Minimized) ya.WindowState = FormWindowState.Normal; ya.Activate(); return; }
            Nueva(OfiTipo.DeRuta(ruta)?.Clave ?? "doc", ruta);
        }
        public static async void Nueva(string tipo, string ruta, string plantilla = null)
        {
            VentanaOficina f = null;
            try
            {
                if (!File.Exists(App.Ruta(@"oficina\comun.js"))) { App.Panel?.Decir("Falta la carpeta «oficina» junto a c00lgui. Vuelve a bajarlo entero."); return; }
                f = new VentanaOficina(tipo, ruta) { Plantilla = plantilla }; Ventanas.Add(f); f.FormClosed += (s, e) => Ventanas.Remove(f); f.Show(); await f.Empezar();
            }
            catch (Exception ex) { App.Log("oficina", ex); f?.CerrarYa(); App.Panel?.Decir("No he podido abrirlo: a Windows le falta WebView2 (viene con Edge)."); }
        }
        public static void Recolorear() { foreach (var v in Ventanas.ToArray()) v.Enviar("tema", TemaJs()); }
        internal static object TemaJs() { string H(Color c) => $"#{c.R:x2}{c.G:x2}{c.B:x2}"; return new Dictionary<string, object> { ["acento"] = H(Tema.TC(255)), ["fondo"] = H(Tema.F), ["txt"] = H(Tema.Txt), ["nombre"] = Tema.Nombre() }; }
        public static void CerrarTodo() { foreach (var v in Ventanas.ToArray()) v.CerrarYa(); }   // lo no guardado queda en borradores
        public static int[] Procesos() { var v = Ventanas.FirstOrDefault(x => x.V != null); return v == null ? new int[0] : v.V.Procesos(); }

        // ---------- los últimos abiertos (oficina\recientes.txt: cuándo|ruta) ----------
        static string Rec => Path.Combine(Dir(""), "recientes.txt");
        static List<string[]> LeerRecientes() { try { return File.Exists(Rec) ? File.ReadAllLines(Rec).Select(x => x.Split(new[] { '|' }, 2)).Where(x => x.Length == 2 && long.TryParse(x[0], out _)).ToList() : new List<string[]>(); } catch (IOException) { return new List<string[]>(); } }
        internal static void Apuntar(string ruta) { try { var l = LeerRecientes().Where(x => !string.Equals(x[1], ruta, StringComparison.OrdinalIgnoreCase)).ToList(); l.Insert(0, new[] { DateTime.Now.Ticks.ToString(), ruta }); App.Escribir(Rec, l.Take(60).Select(x => x[0] + "|" + x[1]).ToArray(), new UTF8Encoding(false)); } catch (Exception ex) { App.Log("oficina recientes", ex); } }
        internal static void Olvidar(string ruta) { try { App.Escribir(Rec, LeerRecientes().Where(x => !string.Equals(x[1], ruta, StringComparison.OrdinalIgnoreCase)).Select(x => x[0] + "|" + x[1]).ToArray(), new UTF8Encoding(false)); } catch (Exception ex) { App.Log("oficina recientes", ex); } }
        internal static bool EsReciente(string ruta) => LeerRecientes().Any(x => string.Equals(x[1], ruta, StringComparison.OrdinalIgnoreCase));
        internal static object Recientes(string tipo) => LeerRecientes().Where(x => OfiTipo.DeRuta(x[1])?.Clave == tipo && File.Exists(x[1])).Take(12).Select(x => { var f = new DateTime(long.Parse(x[0])); return (object)new Dictionary<string, object> { ["ruta"] = x[1], ["nombre"] = Path.GetFileName(x[1]), ["carpeta"] = Path.GetFileName(Path.GetDirectoryName(x[1])), ["cuando"] = f.Date == DateTime.Today ? "hoy, " + f.ToString("H:mm") : f.Date == DateTime.Today.AddDays(-1) ? "ayer" : f.ToString("d/M/yyyy") }; }).ToArray();

        // ---------- borradores: lo que no se llegó a guardar ----------
        internal static List<Dictionary<string, object>> Borradores(string tipo)
        {
            var l = new List<Dictionary<string, object>>(); foreach (var j in new DirectoryInfo(Dir("borradores")).GetFiles("*.json").OrderByDescending(x => x.LastWriteTime))
                try { var id = Path.GetFileNameWithoutExtension(j.Name); if (Ventanas.Any(v => v.Id == id)) continue; var d = D.Dic(Js.DeserializeObject(File.ReadAllText(j.FullName))); if (D.Str(D.Get(d, "tipo")) != tipo || !File.Exists(Path.ChangeExtension(j.FullName, ".zip"))) continue; d["id"] = id; d["cuando"] = j.LastWriteTime.ToString("d/M 'a las' H:mm"); l.Add(d); }
                catch (Exception ex) { App.Log("oficina borrador", ex); }
            return l;
        }
        internal static void QuitarBorrador(string id) { if (id.Length != 32 || !id.All(Uri.IsHexDigit)) return; foreach (var e in new[] { ".json", ".zip" }) try { File.Delete(Path.Combine(Dir("borradores"), id + e)); } catch (IOException) { } }
        internal static void CopiaAntes(string ruta)
        {
            var d = Dir("copias"); File.Copy(ruta, Path.Combine(d, Path.GetFileNameWithoutExtension(ruta) + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + Path.GetExtension(ruta)), true);
            foreach (var v in new DirectoryInfo(d).GetFiles().OrderByDescending(x => x.CreationTimeUtc).Skip(20)) try { v.Delete(); } catch (IOException) { }
        }
        /// escribe aparte y cambia al final: un corte de luz no lo deja a medias
        internal static void Escribir(string ruta, Action<Stream> pon)
        {
            var t = Path.Combine(Path.GetDirectoryName(ruta), "~c00l" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            try { using (var f = File.Create(t)) { pon(f); f.Flush(true); } if (File.Exists(ruta)) File.Replace(t, ruta, null); else File.Move(t, ruta); }
            catch (UnauthorizedAccessException) { throw new Aviso("Windows no me deja escribir ahí. Prueba con GUARDAR COMO en otra carpeta."); }
            catch (IOException ex) { throw new Aviso((ex.HResult & 0xFFFF) == 112 ? "No cabe: el disco está lleno." : "No puedo guardar: otro programa tiene ese archivo abierto. Ciérralo ahí o usa GUARDAR COMO."); }
            finally { try { if (File.Exists(t)) File.Delete(t); } catch (IOException) { } }
        }
    }

    public class VentanaOficina : Form
    {
        public readonly OfiTipo T; public string Plantilla; Rectangle antesPantalla; bool pantalla, eraMax; public readonly string Tipo, Id = Guid.NewGuid().ToString("N"); public string Ruta; public OficinaVista V; public bool Sucio; public Paquete P = new Paquete();
        bool seguro, copiado; DateTime fecha; string recupera; const int Borde = 5;
        public VentanaOficina(string tipo, string ruta)
        {
            Tipo = tipo; T = OfiTipo.De(tipo); Ruta = ruta; Text = T.Titulo; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; BackColor = Tema.F; MinimumSize = new Size(820, 520); Padding = new Padding(Borde); ShowInTaskbar = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var p = App.Panel; var wa = (p != null && !p.IsDisposed && p.Visible ? Screen.FromControl(p) : Screen.PrimaryScreen).WorkingArea; float k = DeviceDpi / 96f; int n = Oficina.Ventanas.Count * 26;
            Size = new Size((int)Math.Min(wa.Width * .9, 1240 * k), (int)Math.Min(wa.Height * .9, 860 * k)); Location = Lab.Prueba ? new Point(-5000, 100) : new Point(wa.X + (wa.Width - Width) / 2 + n, wa.Y + (wa.Height - Height) / 2 + n);
            if (!Lab.Prueba) VentanaHerr.AlaVista(this);
        }
        protected override bool ShowWithoutActivation => Lab.Prueba;
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.Style |= 0x20000 | 0x10000; return c; } }
        public Task Empezar() { V = new OficinaVista(); return V.Iniciar(this); }
        public void Enviar(string ev, object d) { if (IsDisposed || !IsHandleCreated) return; try { BeginInvoke((Action)(() => { try { V?.Enviar(Oficina.Js.Serialize(new Dictionary<string, object> { ["ev"] = ev, ["d"] = d })); } catch (Exception ex) { App.Log("oficina enviar", ex); } })); } catch (InvalidOperationException) { } }

        public async void Mensaje(string json, List<string> archivos)
        {
            object id = null; try
            {
                var d = D.Dic(Oficina.Js.DeserializeObject(json)); id = D.Get(d, "id"); object r = null; string error = null;
                try { r = await Atender(D.Str(D.Get(d, "que")), d, archivos); } catch (Exception ex) { error = ex.Message; if (!(ex is Oficina.Aviso)) { App.Log("oficina " + D.Str(D.Get(d, "que")), ex); if (ex is IOException) error = "No puedo leer ese archivo: " + ex.Message; } }
                if (id != null) V?.Enviar(Oficina.Js.Serialize(error == null ? new Dictionary<string, object> { ["id"] = id, ["r"] = r } : new Dictionary<string, object> { ["id"] = id, ["error"] = error }));
            }
            catch (Exception ex) { App.Log("oficina mensaje", ex); }
        }
        // las piezas que cambia la página
        static void Cambiar(Paquete p, Dictionary<string, object> d)
        {
            foreach (var k in D.Dic(D.Get(d, "partes")) ?? new Dictionary<string, object>()) p.Poner(k.Key, new UTF8Encoding(false).GetBytes(D.Str(k.Value)));
            foreach (var k in D.Dic(D.Get(d, "bin")) ?? new Dictionary<string, object>()) p.Poner(k.Key, Convert.FromBase64String(D.Str(k.Value)));
            foreach (var q in D.Arr(D.Get(d, "quitar"))) p.Quitar(D.Str(q));
            if (d.ContainsKey("solo")) { var solo = new HashSet<string>(D.Arr(D.Get(d, "solo")).Select(D.Str), StringComparer.OrdinalIgnoreCase); foreach (var k in p.P.Keys.Where(x => !solo.Contains(x)).ToList()) p.Quitar(k); }   // lo deshecho no se queda dentro: PowerPoint da por roto un archivo con piezas sin apuntar
        }
        string Elegir(bool guardar, string nombre, string filtro)
        {
            if (Oficina.PruebaRuta != null) return Oficina.PruebaRuta(guardar);
            using (var o = guardar ? (FileDialog)new SaveFileDialog { OverwritePrompt = true } : new OpenFileDialog()) { o.Filter = filtro; o.FileName = nombre; if (Ruta != null) o.InitialDirectory = Path.GetDirectoryName(Ruta); return o.ShowDialog(this) == DialogResult.OK ? o.FileName : null; }
        }
        async Task<object> Atender(string que, Dictionary<string, object> d, List<string> archivos)
        {
            string S(string k) => D.Str(D.Get(d, k)) ?? ""; bool B(string k) => D.Get(d, k) is bool b && b;
            switch (que)
            {
                case "hola":
                    {
                        P = new Paquete(); Sucio = false; copiado = false; string error = null, texto = null; var de = Ruta; var mapa = new Dictionary<string, object> { ["tipo"] = Tipo, ["tema"] = Oficina.TemaJs(), ["prueba"] = Lab.Prueba };
                        if (recupera != null) de = Path.Combine(Oficina.Dir("borradores"), recupera + ".zip");
                        if (de != null) try
                            {
                                if (Ruta != null && File.Exists(Ruta)) fecha = File.GetLastWriteTimeUtc(Ruta);
                                if (recupera == null && (Oficina.Ext(de) == ".txt" || Oficina.Ext(de) == ".csv")) { if (new FileInfo(de).Length > 50 << 20) throw new Oficina.Aviso("Este archivo es demasiado grande."); texto = await Task.Run(() => LeerTexto(de)); }
                                else { P = await Task.Run(() => Paquete.Leer(de)); if (recupera == null && !P.P.ContainsKey("[Content_Types].xml")) throw new Oficina.Aviso("Este archivo no es de Office."); }
                            }
                            catch (Exception ex) { error = ex is Oficina.Aviso ? ex.Message : ex is FileNotFoundException || ex is DirectoryNotFoundException ? "Ya no encuentro ese archivo." : "No puedo abrirlo: " + ex.Message; Ruta = null; P = new Paquete(); }
                        if (recupera != null) { if (error == null) { mapa["recuperado"] = true; Sucio = true; } Oficina.QuitarBorrador(recupera); recupera = null; }
                        mapa["error"] = error; mapa["texto"] = texto; mapa["ruta"] = Ruta; mapa["nombre"] = Ruta == null ? "" : Path.GetFileName(Ruta); mapa["partes"] = P.P.Where(x => Paquete.EsTexto(x.Key)).ToDictionary(x => x.Key, x => (object)Paquete.Texto(x.Value)); mapa["lista"] = P.P.Keys.ToArray();
                        if (Ruta != null) Oficina.Apuntar(Ruta); mapa["plantilla"] = Plantilla; Plantilla = null; mapa["recientes"] = Oficina.Recientes(Tipo); mapa["borradores"] = Oficina.Borradores(Tipo); mapa["fuentes"] = await Task.Run(() => { using (var f = new System.Drawing.Text.InstalledFontCollection()) return f.Families.Select(x => x.Name).Where(x => x != "").ToArray(); }); Titulo(); return mapa;
                    }
                case "nuevo": Oficina.Nueva(Tipo, null, S("plantilla") == "" ? null : S("plantilla")); return null;
                case "recientes": return Oficina.Recientes(Tipo);
                case "reciente": if (B("quitar")) { Oficina.Olvidar(S("ruta")); return null; } if (Oficina.EsReciente(S("ruta"))) { if (File.Exists(S("ruta"))) Traer(S("ruta"), B("vacia")); else throw new Oficina.Aviso("Ya no encuentro ese archivo."); } return null;
                case "pantalla": Pantalla(B("si")); return null;
                case "imagenes":
                    {
                        var r = Elegir(true, (Ruta == null ? T.Nombre : Path.GetFileNameWithoutExtension(Ruta)) + ".png", "Imagen PNG|*.png"); if (r == null) return null; var l = D.Arr(D.Get(d, "lista")).Select(x => Convert.FromBase64String(D.Str(x))).ToArray(); var b = Path.Combine(Path.GetDirectoryName(r), Path.GetFileNameWithoutExtension(r));
                        await Task.Run(() => { for (int i = 0; i < l.Length; i++) { var x = l.Length == 1 ? b + ".png" : b + " " + (i + 1).ToString("00") + ".png"; var y = l[i]; Oficina.Escribir(x, s => s.Write(y, 0, y.Length)); } }); return l.Length;
                    }
                case "abrir":
                    { var r = Elegir(false, "", T.Filtro); if (r != null) Traer(r, B("vacia")); return null; }
                case "soltados": foreach (var r in archivos ?? new List<string>()) if (Oficina.Es(r)) Oficina.Abrir(r); return null;
                case "recuperar": { var b = Oficina.Borradores(Tipo).FirstOrDefault(x => D.Str(x["id"]) == S("borrador")); if (b == null) return null; recupera = S("borrador"); var r = D.Str(D.Get(b, "ruta")); Ruta = string.IsNullOrEmpty(r) ? null : r; V.Recargar(); return null; }
                case "olvidar": Oficina.QuitarBorrador(S("borrador")); return null;
                case "sucio": Sucio = B("si"); if (!Sucio) Oficina.QuitarBorrador(Id); Titulo(); return null;
                case "borrador":
                    {
                        var c = P.Copia(); Cambiar(c, d); var b = Path.Combine(Oficina.Dir("borradores"), Id); var j = Oficina.Js.Serialize(new Dictionary<string, object> { ["tipo"] = Tipo, ["ruta"] = Ruta ?? "", ["nombre"] = Ruta == null ? "sin nombre" : Path.GetFileName(Ruta) });
                        await Task.Run(() => { Oficina.Escribir(b + ".zip", c.Escribir); File.WriteAllText(b + ".json", j); }); if (!Sucio) Oficina.QuitarBorrador(Id); return null;
                    }
                case "guardar":
                    {
                        bool texto = d.ContainsKey("texto"); var r = Ruta; bool macros = P.P.Keys.Any(x => x.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)); string ext = texto ? S("ext") : macros ? T.ExtMacros : Ruta != null && Oficina.Ext(Ruta) == ".ppsx" ? ".ppsx" : T.Ext;
                        if (r == null || B("como") || Oficina.Ext(r) != ext)
                        {
                            r = Elegir(true, (Ruta == null ? S("nombre") == "" ? T.Nombre : S("nombre") : Path.GetFileNameWithoutExtension(Ruta)) + ext, $"{T.Que} ({ext})|*{ext}"); if (r == null) return null;
                            if (Oficina.Ext(r) != ext) r += ext; copiado = false; if (Oficina.Ventanas.Any(v => v != this && string.Equals(v.Ruta, r, StringComparison.OrdinalIgnoreCase))) throw new Oficina.Aviso("Ese archivo está abierto en otra ventana.");
                        }
                        else if (File.Exists(r) && File.GetLastWriteTimeUtc(r) != fecha && !B("forzar")) return new Dictionary<string, object> { ["cambiado"] = true };
                        var c = P.Copia(); if (!texto) Cambiar(c, d); var tx = S("texto"); bool copia = !copiado && File.Exists(r);
                        await Task.Run(() => { if (copia) try { Oficina.CopiaAntes(r); } catch (IOException ex) { App.Log("oficina copia", ex); } Oficina.Escribir(r, texto ? (Action<Stream>)(s => { var b = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(tx)).ToArray(); s.Write(b, 0, b.Length); }) : c.Escribir); });
                        copiado = true; P = c; Ruta = r; Oficina.Apuntar(r); fecha = File.GetLastWriteTimeUtc(r); Titulo(); return new Dictionary<string, object> { ["ruta"] = r, ["nombre"] = Path.GetFileName(r) };
                    }
                case "pdf": { var r = Elegir(true, (Ruta == null ? S("nombre") == "" ? T.Nombre : S("nombre") : Path.GetFileNameWithoutExtension(Ruta)) + ".pdf", "PDF|*.pdf"); if (r == null) return null; if (Oficina.Ext(r) != ".pdf") r += ".pdf"; if (!await V.Pdf(r, D.Arr(D.Get(d, "hoja")).Select(x => D.Num(x)).ToArray())) throw new Oficina.Aviso("No he podido hacer el PDF. ¿Está abierto en otro programa?"); return Path.GetFileName(r); }
                case "imprimir": V.Imprimir(); return null; case "impreso": V.Fondo(false); return null;
                case "enlace": { if (Uri.TryCreate(S("url"), UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https" || u.Scheme == "mailto") && !Lab.Prueba) Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); return null; }
                case "ventana": if (S("v") == "min") WindowState = FormWindowState.Minimized; else if (S("v") == "max") WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; else Close(); return null;
                case "cerrado": Sucio = false; Oficina.QuitarBorrador(Id); BeginInvoke((Action)CerrarYa); return null;
                case "error": App.Log("oficina página", new Exception(S("texto"))); return null;
            }
            return null;
        }
        void Traer(string r, bool vacia) { if (vacia && !Sucio && (OfiTipo.DeRuta(r)?.Clave ?? "doc") == Tipo && !Oficina.Ventanas.Any(v => string.Equals(v.Ruta, r, StringComparison.OrdinalIgnoreCase))) { Ruta = r; V.Recargar(); } else Oficina.Abrir(r); }
        void Titulo() => Text = (Sucio ? "● " : "") + (Ruta == null ? "sin nombre" : Path.GetFileName(Ruta)) + " · " + T.Titulo;
        static string LeerTexto(string r) { var b = File.ReadAllBytes(r); if (b.Length > 1 && (b[0] == 0xFF && b[1] == 0xFE || b[0] == 0xFE && b[1] == 0xFF)) return Paquete.Texto(b); try { return new UTF8Encoding(false, true).GetString(b).TrimStart('\uFEFF'); } catch (DecoderFallbackException) { return Encoding.GetEncoding(1252).GetString(b); } }

        // ---------- la ventana ----------
        /// pantalla completa para presentar: ocupa todo el monitor, también la barra de tareas
        void Pantalla(bool si)
        {
            if (si == pantalla) return; pantalla = si; if (si) { eraMax = WindowState == FormWindowState.Maximized; antesPantalla = eraMax ? RestoreBounds : Bounds; var s = Screen.FromControl(this).Bounds; WindowState = FormWindowState.Normal; Bounds = Lab.Prueba ? new Rectangle(-5000, 100, 1920, 1080) : s; if (!Lab.Prueba) TopMost = true; }
            else { TopMost = false; Bounds = antesPantalla; if (eraMax) WindowState = FormWindowState.Maximized; }
            Padding = new Padding(pantalla || WindowState == FormWindowState.Maximized ? 0 : Borde);
        }
        protected override void OnResize(EventArgs e) { Padding = new Padding(pantalla || WindowState == FormWindowState.Maximized ? 0 : Borde); base.OnResize(e); }
        public void CerrarYa() { seguro = true; try { V?.Cerrar(); V = null; Close(); Dispose(); } catch (Exception ex) { App.Log("oficina cerrar", ex); } }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!seguro && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; if (Sucio && V != null && V.Listo) { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Enviar("cerrar", null); } else BeginInvoke((Action)CerrarYa); return; }   // sin guardar: pregunta la página
            base.OnFormClosing(e);
        }
        [StructLayout(LayoutKind.Sequential)] struct MINMAX { public Point r, tam, pos, min, max; }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x24) { var s = Screen.FromHandle(Handle); var i = (MINMAX)Marshal.PtrToStructure(m.LParam, typeof(MINMAX)); i.pos = new Point(s.WorkingArea.X - s.Bounds.X, s.WorkingArea.Y - s.Bounds.Y); i.tam = new Point(s.WorkingArea.Width, s.WorkingArea.Height); i.max = new Point(Math.Max(i.max.X, i.tam.X), Math.Max(i.max.Y, i.tam.Y)); Marshal.StructureToPtr(i, m.LParam, false); }
            if (m.Msg == 0x84 && (int)m.Result == 1 && WindowState == FormWindowState.Normal && !pantalla)
            {
                long l = m.LParam.ToInt64(); var p = PointToClient(new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF))); int e = Borde * 2; bool iz = p.X < e, de = p.X >= Width - e, ar = p.Y < e, ab = p.Y >= Height - e;
                m.Result = (IntPtr)(ar && iz ? 13 : ar && de ? 14 : ab && iz ? 16 : ab && de ? 17 : iz ? 10 : de ? 11 : ar ? 12 : ab ? 15 : 1);
            }
        }
    }
}
