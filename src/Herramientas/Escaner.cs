// =====================================================================
//  ESCÁNER DE VIRUS ("c00lgui virus sc4nner", FUTURO.md #7). Dos opiniones por archivo:
//   1. El antivirus de Windows (Defender) con MpCmdRun, solo mirando (-DisableRemediation: no borra nada).
//      Sin internet, sin límite. Si el PC usa otro antivirus, Defender puede estar apagado: se dice.
//   2. VirusTotal POR HUELLA: se calcula el SHA-256 y se pregunta si alguien lo ha analizado ya.
//      EL ARCHIVO NO SE SUBE NUNCA, solo viaja la huella. Hace falta una clave gratis (Ajustes: VtClave).
//      Límite gratis: 4 preguntas por minuto -> cola automática. Las respuestas se guardan 7 días (vt_cache.txt).
//  Resultado: PELIGROSO / SOSPECHOSO / LIMPIO / NADIE LO CONOCE. Nunca "100 % seguro": "nadie lo ha marcado".
//  Pruebas: EXE_VT_URL apunta a un servidor falso (no se pregunta a internet).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Escaner
    {
        public const int EW = 600, EH = 610;
        public class Item
        {
            public string Ruta, Nombre, Sha = "";
            public long Tam;
            public string Estado = "cola";          // cola / analizando / hecho
            public string Defender = "";            // "" / limpio / peligro / apagado / error
            public string Amenaza = "";             // nombre que le da Defender
            public string Vt = "";                  // "" / ok / desconocido / sinclave / error
            public string VtError = "";
            public int Mal, Sos, Total;
            public DateTime? Fecha;                 // cuándo lo analizó VirusTotal por última vez
            public List<string> Motores = new List<string>();   // los que lo marcan ("Microsoft: Trojan:Win32/...")
            public string Veredicto
            {
                get
                {
                    if (Estado != "hecho") return Estado == "analizando" ? "ANALIZANDO" : "EN COLA";
                    if (Defender == "peligro" || (Vt == "ok" && Mal >= 4)) return "PELIGROSO";
                    if (Vt == "ok" && Mal + Sos > 0) return "SOSPECHOSO";
                    if (Vt == "ok") return "LIMPIO";
                    if (Defender == "limpio") return Vt == "desconocido" ? "NADIE LO CONOCE" : "LIMPIO*";
                    return "SIN DATOS";
                }
            }
        }

        public static Form Ventana;
        public static readonly List<Item> Lista = new List<Item>();
        static ListBox lb;
        static Button bGo;
        static TextBox tClave;
        static Point? arrastre;
        static bool saliendo;
        static volatile bool trabajando, parar;
        public static string Paso = "";            // lo que se está haciendo ahora (para la línea de abajo)
        public static bool Trabajando => trabajando;
        const int MaxArchivos = 2000;
        static readonly string[] Grandes = { "Microsoft", "Kaspersky", "ESET-NOD32", "BitDefender", "Avast", "AVG", "Malwarebytes", "Sophos", "Symantec", "TrendMicro", "McAfee", "CrowdStrike" };

        static string VtBase => Environment.GetEnvironmentVariable("EXE_VT_URL") is string u && u.Length > 0 ? u.TrimEnd('/') : "https://www.virustotal.com";

        public static void Mostrar() => Mostrar(null);
        public static void Mostrar(IEnumerable<string> rutas)
        {
            if (Ventana == null || Ventana.IsDisposed) Crear(); else { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); }
            if (rutas != null) { Anadir(rutas); if (!trabajando) Go(); }
            Refrescar();
        }

        static void Crear()
        {
            saliendo = false;
            Tema.Recolorear();
            var f = new Form
            {
                Text = "c00lgui virus sc4nner", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(EW, EH), AllowDrop = true
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", EW - 40, 10, 28, 28, () => Ventana.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            var bArch = HBoton.Nuevo("ARCHIVOS...", 84, 56, 140, 30, ElegirArchivos);
            var bCarp = HBoton.Nuevo("CARPETA...", 230, 56, 140, 30, ElegirCarpeta);
            var bLimp = HBoton.Nuevo("VACIAR LISTA", 376, 56, 208, 30, Vaciar);

            var marco = new System.Windows.Forms.Panel { BackColor = Tema.TC(120), Location = new Point(16, 96), Size = new Size(568, 300) };
            lb = new ListBox
            {
                DrawMode = DrawMode.OwnerDrawFixed, BorderStyle = BorderStyle.None, IntegralHeight = false, BackColor = Tema.TC(8), TabStop = false,
                Location = new Point(1, 1), Size = new Size(566, 298)
            };
            lb.DrawItem += (s, e) => { try { PintarFila(e); } catch (Exception ex) { App.Log("escaner fila", ex); } };
            lb.DoubleClick += (s, e) => Seguro(() => { if (lb.SelectedIndex >= 0) VerEnVt(Lista[lb.SelectedIndex]); });
            lb.MouseUp += (s, e) => Seguro(() => { if (e.Button == MouseButtons.Right) MenuFila(e.Location); });
            marco.Controls.Add(lb);

            bGo = HBoton.Nuevo("ANALIZAR", 16, 406, 568, 44, () => { if (trabajando) parar = true; else Go(); }, 14);
            bGo.Font = G.Fnt("Arial Black", 14);

            // la clave de VirusTotal
            var mc = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(150, 462), Size = new Size(264, 28) };
            var dc = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(262, 26) };
            tClave = new TextBox
            {
                BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10),
                Location = new Point(7, 5), Size = new Size(248, 18), UseSystemPasswordChar = true, Text = App.Aj.VtClave ?? ""
            };
            tClave.TextChanged += (s, e) => { App.Aj.VtClave = tClave.Text.Trim(); App.Aj.Guardar(); Ventana?.Invalidate(); };
            dc.Controls.Add(tClave); mc.Controls.Add(dc);
            var bClave = HBoton.Nuevo("CONSEGUIR GRATIS", 420, 462, 164, 28, () => Abrir("https://www.virustotal.com/gui/join-us"), 8);

            var todos = new Control[] { cerrar, bArch, bCarp, bLimp, marco, bGo, mc, bClave };
            f.Controls.AddRange(todos);
            DragEventHandler entra = (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragEventHandler suelta = (s, e) => Seguro(() => { if (e.Data.GetData(DataFormats.FileDrop) is string[] a && a.Length > 0) { Anadir(a); if (!trabajando) Go(); } });
            f.DragEnter += entra; f.DragDrop += suelta;
            foreach (var c in todos) { c.AllowDrop = true; c.DragEnter += entra; c.DragDrop += suelta; }
            lb.AllowDrop = true; lb.DragEnter += entra; lb.DragDrop += suelta;

            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("escaner ventana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { Ventana.Left += e.X - arrastre.Value.X; Ventana.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Ventana.Hide(); };
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Ventana.Hide(); } };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };

            G.Escalar(f);
            lb.ItemHeight = (int)(40 * App.K);
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else { var wa = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2); }
            Ventana = f;
            Herramientas.Registrar(f);
            RellenarLista();
            f.Show();
        }

        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("escaner", ex); } }
        static void Abrir(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { App.Log("escaner abrir", ex); } }

        public static void CerrarTodo()
        {
            parar = true;
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }

        // ---------- la lista ----------
        static void ElegirArchivos()
        {
            using (var d = new OpenFileDialog { Title = "Elige los archivos que quieres analizar", Multiselect = true, Filter = "Todos los archivos|*.*" })
                if (d.ShowDialog(Ventana) == DialogResult.OK) { Anadir(d.FileNames); if (!trabajando) Go(); }
        }
        static void ElegirCarpeta()
        {
            using (var d = new FolderBrowserDialog { Description = "Elige la carpeta que quieres analizar (con todo lo de dentro)" })
                if (d.ShowDialog(Ventana) == DialogResult.OK) { Anadir(new[] { d.SelectedPath }); if (!trabajando) Go(); }
        }
        static void Vaciar() { if (trabajando) parar = true; lock (Lista) Lista.RemoveAll(i => i.Estado != "analizando"); RellenarLista(); Refrescar(); }

        /// añade archivos (las carpetas, con todo lo de dentro). Lo que ya está en la lista y no ha cambiado no se repite.
        public static int Anadir(IEnumerable<string> rutas)
        {
            int n = 0;
            var archivos = new List<string>();
            foreach (var r in rutas)
            {
                if (File.Exists(r)) archivos.Add(r);
                else if (Directory.Exists(r))
                {
                    try { archivos.AddRange(EnumerarSeguro(r).Take(MaxArchivos)); } catch (Exception ex) { App.Log("escaner carpeta", ex); }
                }
            }
            lock (Lista)
            {
                foreach (var a in archivos.Take(MaxArchivos))
                {
                    var viejo = Lista.FirstOrDefault(i => string.Equals(i.Ruta, a, StringComparison.OrdinalIgnoreCase));
                    if (viejo != null) { if (viejo.Estado == "hecho") { Lista.Remove(viejo); } else continue; }
                    long tam = 0; try { tam = new FileInfo(a).Length; } catch { }
                    Lista.Add(new Item { Ruta = a, Nombre = Path.GetFileName(a), Tam = tam });
                    n++;
                }
            }
            RellenarLista();
            return n;
        }
        // carpetas sin permiso (System Volume Information...) se saltan en vez de parar todo
        static IEnumerable<string> EnumerarSeguro(string dir)
        {
            var pila = new Stack<string>(); pila.Push(dir);
            while (pila.Count > 0)
            {
                var d = pila.Pop();
                string[] fs = new string[0], ds = new string[0];
                try { fs = Directory.GetFiles(d); } catch { }
                try { ds = Directory.GetDirectories(d); } catch { }
                foreach (var f in fs) yield return f;
                foreach (var x in ds) pila.Push(x);
            }
        }

        static void RellenarLista()
        {
            if (lb == null || lb.IsDisposed) return;
            int n; lock (Lista) n = Lista.Count;
            lb.BeginUpdate();
            while (lb.Items.Count < n) lb.Items.Add("");
            while (lb.Items.Count > n) lb.Items.RemoveAt(lb.Items.Count - 1);
            lb.EndUpdate();
            lb.Invalidate();
        }

        // ---------- analizar (en segundo plano, de uno en uno) ----------
        static void Go()
        {
            if (trabajando) return;
            lock (Lista) if (!Lista.Any(i => i.Estado == "cola")) { Refrescar(); return; }
            trabajando = true; parar = false;
            Refrescar();
            var ui = Ventana ?? (Control)App.Panel;
            Task.Run(() =>
            {
                try
                {
                    while (!parar)
                    {
                        Item it; lock (Lista) it = Lista.FirstOrDefault(i => i.Estado == "cola"); if (it == null) break;   // también lo que se añade mientras tanto
                        it.Estado = "analizando"; EnUi(RellenarLista);
                        Analizar(it);
                        it.Estado = parar && it.Vt == "" ? "cola" : "hecho"; EnUi(RellenarLista);   // parado a medias: sigue pendiente
                    }
                }
                catch (Exception ex) { App.Log("escaner trabajo", ex); }
                finally
                {
                    lock (Lista) foreach (var i in Lista.Where(i => i.Estado == "analizando")) i.Estado = "cola";
                    trabajando = false; Paso = "";
                    EnUi(Terminado);
                }
            });
        }
        static void EnUi(Action a)
        {
            var c = (Control)Ventana ?? App.Panel;
            if (c == null || c.IsDisposed || !c.IsHandleCreated) return;
            try { c.BeginInvoke(new Action(() => Seguro(() => { a(); Refrescar(); }))); } catch { }
        }

        static void Analizar(Item it)
        {
            Paso = "huella de " + it.Nombre;
            try { it.Sha = Sha256(it.Ruta); }
            catch (Exception ex) { it.Defender = "error"; it.Vt = "error"; it.VtError = "no se puede leer (" + ex.Message + ")"; return; }
            Paso = "antivirus de Windows: " + it.Nombre;
            Defender(it);
            if (parar) return;
            Paso = "VirusTotal: " + it.Nombre;
            VirusTotal(it);
        }

        public static string Sha256(string ruta)
        {
            using (var s = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20))
            using (var h = SHA256.Create())
                return string.Concat(h.ComputeHash(s).Select(b => b.ToString("x2")));
        }

        // ----- 1. Defender -----
        public static string MpCmdRun
        {
            get
            {
                try
                {
                    var plat = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows Defender\Platform");
                    if (Directory.Exists(plat))
                    {
                        var mejor = Directory.GetDirectories(plat).Select(d => Path.Combine(d, "MpCmdRun.exe")).Where(File.Exists)
                            .OrderByDescending(d => Version.TryParse(Regex.Match(Path.GetFileName(Path.GetDirectoryName(d)), @"^[\d.]+").Value.TrimEnd('.'), out var v) ? v : new Version(0, 0)).FirstOrDefault();
                        if (mejor != null) return mejor;
                    }
                }
                catch { }
                var pf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe");
                return File.Exists(pf) ? pf : "";
            }
        }
        public static bool Peligro(int codigo, string salida) => Regex.IsMatch(salida, @"found [1-9]\d* threat", RegexOptions.IgnoreCase) || codigo == 2 && !Regex.IsMatch(salida, @"failed with hr|\[Failed\]", RegexOptions.IgnoreCase);
        static void Defender(Item it)
        {
            var mp = MpCmdRun;
            if (mp == "") { it.Defender = "apagado"; return; }
            try
            {
                var psi = new ProcessStartInfo(mp, Util.Args(new[] { "-Scan", "-ScanType", "3", "-File", it.Ruta, "-DisableRemediation" }))
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
                using (var p = Process.Start(psi))
                {
                    var tOut = p.StandardOutput.ReadToEndAsync(); p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(10 * 60 * 1000)) { try { p.Kill(); } catch { } it.Defender = "error"; return; }
                    var o = tOut.Result;
                    // el código 2 es «hay amenaza», pero también «no he podido mirar» (apagado, archivo cerrado con llave...): entonces dice «Failed with hr = 0x...»
                    if (Peligro(p.ExitCode, o))
                    {
                        it.Defender = "peligro";
                        var m = Regex.Match(o, @"Threat\s*:\s*(.+)"); it.Amenaza = m.Success ? m.Groups[1].Value.Trim() : "amenaza";
                    }
                    else if (p.ExitCode == 0) it.Defender = "limpio";
                    else if (Regex.IsMatch(o, @"0x8007000[2-5]|0x80070020", RegexOptions.IgnoreCase)) it.Defender = "error";   // no está, sin permiso o lo usa otro programa
                    else it.Defender = "apagado";   // otro antivirus manda, o Defender está desactivado
                }
            }
            catch (Exception ex) { App.Log("escaner defender", ex); it.Defender = "error"; }
        }

        // ----- 2. VirusTotal por huella -----
        static readonly Queue<DateTime> preguntas = new Queue<DateTime>();   // las de el último minuto (límite gratis: 4)
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        static string Cache => App.Ruta("vt_cache.txt");

        static void VirusTotal(Item it)
        {
            var clave = (App.Aj.VtClave ?? "").Trim();
            if (clave == "") { it.Vt = "sinclave"; return; }
            if (DeCache(it)) return;
            for (int intento = 0; intento < 2 && !parar; intento++)
            {
                EsperarTurno(it);
                if (parar) return;
                try
                {
                    var req = new HttpRequestMessage(HttpMethod.Get, VtBase + "/api/v3/files/" + it.Sha);
                    req.Headers.Add("x-apikey", clave);
                    using (var r = http.SendAsync(req).Result)
                    {
                        var cuerpo = r.Content.ReadAsStringAsync().Result;
                        int cod = (int)r.StatusCode;
                        if (cod == 404) { it.Vt = "desconocido"; Guardar(it); return; }
                        if (cod == 401 || cod == 403) { it.Vt = "error"; it.VtError = "la clave de VirusTotal no vale"; return; }
                        if (cod == 429) { Paso = "VirusTotal pide esperar un minuto"; preguntas.Clear(); for (int i = 0; i < 4; i++) preguntas.Enqueue(DateTime.Now); continue; }
                        if (cod != 200) { it.Vt = "error"; it.VtError = "VirusTotal respondió " + cod; return; }
                        Leer(it, cuerpo);
                        Guardar(it);
                        return;
                    }
                }
                catch (Exception ex) { it.Vt = "error"; it.VtError = "sin conexión con VirusTotal"; App.Log("escaner vt", ex.InnerException ?? ex); return; }
            }
        }
        static void EsperarTurno(Item it)
        {
            while (!parar)
            {
                while (preguntas.Count > 0 && (DateTime.Now - preguntas.Peek()).TotalSeconds >= 61) preguntas.Dequeue();
                if (preguntas.Count < 4) { preguntas.Enqueue(DateTime.Now); return; }
                int falta = (int)Math.Ceiling(61 - (DateTime.Now - preguntas.Peek()).TotalSeconds);
                Paso = $"esperando {falta} s (VirusTotal gratis: 4 preguntas por minuto)";
                EnUi(() => { });
                Thread.Sleep(1000);
            }
        }
        static void Leer(Item it, string json)
        {
            var j = D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json));
            var at = D.Dic(D.Get(D.Dic(D.Get(j, "data")), "attributes"));
            var st = D.Dic(D.Get(at, "last_analysis_stats"));
            int N(string k) => D.Int(D.Get(st, k));
            it.Mal = N("malicious"); it.Sos = N("suspicious");
            it.Total = N("malicious") + N("suspicious") + N("undetected") + N("harmless");
            var fecha = D.Num(D.Get(at, "last_analysis_date"), 0);
            if (fecha > 0) it.Fecha = DateTimeOffset.FromUnixTimeSeconds((long)fecha).LocalDateTime;
            it.Motores.Clear();
            foreach (var kv in D.Dic(D.Get(at, "last_analysis_results")))
            {
                var e = D.Dic(kv.Value);
                var cat = D.Str(D.Get(e, "category"));
                if (cat == "malicious" || cat == "suspicious") it.Motores.Add(kv.Key + ": " + (D.Str(D.Get(e, "result")) ?? cat));
            }
            // los grandes primero
            it.Motores = it.Motores.OrderBy(m => Grandes.Any(g => m.StartsWith(g, StringComparison.OrdinalIgnoreCase)) ? 0 : 1).ToList();
            it.Vt = "ok";
        }

        // caché: sha|consulta|vt|mal|sos|total|fecha|motores (separados por ;)
        static bool DeCache(Item it)
        {
            try
            {
                if (!File.Exists(Cache)) return false;
                var l = File.ReadAllLines(Cache, Encoding.UTF8).Select(x => x.Split('|')).LastOrDefault(x => x.Length >= 8 && x[0] == it.Sha);
                if (l == null || !DateTime.TryParse(l[1], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var cuando) || (DateTime.Now - cuando).TotalDays > 7) return false;
                it.Vt = l[2]; it.Mal = int.Parse(l[3]); it.Sos = int.Parse(l[4]); it.Total = int.Parse(l[5]);
                if (DateTime.TryParse(l[6], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var f)) it.Fecha = f;
                it.Motores = l[7].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                return true;
            }
            catch { return false; }
        }
        static void Guardar(Item it)
        {
            try
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                var linea = string.Join("|", it.Sha, DateTime.Now.ToString("s", inv), it.Vt, it.Mal, it.Sos, it.Total, it.Fecha?.ToString("s", inv) ?? "",
                    string.Join(";", it.Motores.Select(m => m.Replace("|", "/").Replace(";", ","))));
                lock (preguntas) File.AppendAllLines(Cache, new[] { linea }, new UTF8Encoding(true));
            }
            catch (Exception ex) { App.Log("escaner cache", ex); }
        }

        static void Terminado()
        {
            List<Item> hechos; lock (Lista) hechos = Lista.Where(i => i.Estado == "hecho").ToList();
            var malos = hechos.Where(i => i.Veredicto == "PELIGROSO").ToList();
            var raros = hechos.Where(i => i.Veredicto == "SOSPECHOSO").ToList();
            var p = App.Panel;
            if (malos.Count > 0)
            {
                var t = malos.Count == 1 ? $"¡Cuidado! {malos[0].Nombre} es PELIGROSO. No lo abras." : $"¡Cuidado! {malos.Count} archivos son PELIGROSOS. No los abras.";
                if (p != null && p.Escondido) Bandeja.Globo(t); else p?.DecirFijo(t);
            }
            else if (raros.Count > 0) Gratis.Avisar($"Análisis terminado: {raros.Count} sospechoso(s). Con 1-3 avisos suelen ser falsos positivos (pasa con mods y herramientas caseras).");
            else if (hechos.Count(i => i.Veredicto == "SIN DATOS") is int sin && sin > 0) Gratis.Avisar(sin == hechos.Count ? "No he podido mirar " + (sin == 1 ? "el archivo" : "los archivos") + ", así que no sé si " + (sin == 1 ? "es" : "son") + " de fiar. En la lista pone por qué." : $"Análisis terminado: {hechos.Count - sin} sin avisos, pero {sin} no he podido mirarlos.");
            else if (hechos.Count > 0) Gratis.Avisar($"Análisis terminado: nadie ha marcado nada ({hechos.Count} archivo(s)). Los antivirus de pago cobran por esto.");
            RellenarLista(); bool mas; lock (Lista) mas = Lista.Any(i => i.Estado == "cola"); if (mas && !parar) Go();   // añadido justo al acabar
        }

        // ---------- clic derecho en una fila ----------
        static void MenuFila(Point pt)
        {
            int i = lb.IndexFromPoint(pt); if (i < 0) return;
            lb.SelectedIndex = i;
            Item it; lock (Lista) { if (i >= Lista.Count) return; it = Lista[i]; }
            var m = new ContextMenuStrip();
            m.Items.Add("Mostrar en la carpeta", null, (s, e) => Seguro(() => Process.Start("explorer.exe", "/select,\"" + it.Ruta + "\"")));
            if (it.Sha != "") m.Items.Add("Ver en VirusTotal", null, (s, e) => Seguro(() => VerEnVt(it)));
            if (it.Motores.Count > 0) m.Items.Add("Qué antivirus lo marcan...", null, (s, e) => Seguro(() =>
                MessageBox.Show(Ventana, string.Join("\n", it.Motores.Take(25)) + (it.Motores.Count > 25 ? $"\n... y {it.Motores.Count - 25} más" : ""), it.Nombre)));
            if (it.Estado == "hecho") m.Items.Add("Analizar otra vez", null, (s, e) => Seguro(() => { it.Estado = "cola"; it.Defender = it.Vt = ""; BorrarDeCache(it.Sha); RellenarLista(); Go(); }));
            m.Show(lb, pt);
        }
        static void VerEnVt(Item it) { if (it.Sha != "") Abrir("https://www.virustotal.com/gui/file/" + it.Sha); }
        static void BorrarDeCache(string sha)
        {
            try { if (File.Exists(Cache)) File.WriteAllLines(Cache, File.ReadAllLines(Cache, Encoding.UTF8).Where(l => !l.StartsWith(sha + "|")), new UTF8Encoding(true)); } catch { }
        }

        // ---------- dibujo ----------
        static Color ColorDe(string v)
        {
            switch (v)
            {
                case "PELIGROSO": return Color.FromArgb(255, 60, 60);
                case "SOSPECHOSO": return Color.FromArgb(255, 190, 40);
                case "LIMPIO": case "LIMPIO*": return Color.FromArgb(70, 220, 110);
                case "NADIE LO CONOCE": return Color.FromArgb(120, 180, 255);
                default: return Color.FromArgb(140, 140, 140);
            }
        }
        public static string Detalle(Item it)
        {
            if (it.Estado != "hecho") return Util.Tam(it.Tam);
            string d;
            switch (it.Defender)
            {
                case "limpio": d = "Windows: limpio"; break;
                case "peligro": d = "Windows: " + it.Amenaza; break;
                case "apagado": d = "Windows: su antivirus no está activo"; break;
                default: d = "Windows: no ha podido mirarlo"; break;
            }
            string v;
            switch (it.Vt)
            {
                case "ok":
                    v = $"VirusTotal: {it.Mal + it.Sos} de {it.Total}";
                    if (it.Motores.Count > 0) v += " (" + string.Join(", ", it.Motores.Take(2).Select(m => m.Split(':')[0])) + (it.Motores.Count > 2 ? "..." : "") + ")";
                    if (it.Fecha != null) v += " · " + Hace(it.Fecha.Value);
                    break;
                case "desconocido": v = "VirusTotal: nadie lo ha subido nunca"; break;
                case "sinclave": v = "VirusTotal: falta la clave (abajo)"; break;
                default: v = "VirusTotal: " + (it.VtError == "" ? "no ha podido mirarlo" : it.VtError); break;
            }
            return d + "  ·  " + v;
        }
        static string Hace(DateTime f)
        {
            var d = DateTime.Now - f;
            if (d.TotalDays >= 365) return $"analizado hace {(int)(d.TotalDays / 365)} año(s)";
            if (d.TotalDays >= 30) return $"analizado hace {(int)(d.TotalDays / 30)} mes(es)";
            if (d.TotalDays >= 1) return $"analizado hace {(int)d.TotalDays} día(s)";
            return "analizado hoy";
        }
        static void PintarFila(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Item it; lock (Lista) { if (e.Index >= Lista.Count) return; it = Lista[e.Index]; }
            var g = e.Graphics; var r = e.Bounds;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (var fondo = new SolidBrush(sel ? Tema.TC(45) : (e.Index % 2 == 0 ? Tema.TC(8) : Tema.TC(16)))) g.FillRectangle(fondo, r);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            float k = App.K;
            var v = it.Veredicto; var col = ColorDe(v);
            using (var fN = G.FntP("Arial", 9, FontStyle.Bold)) using (var fV = G.FntP("Arial Black", 8.5)) using (var fD = G.FntP("Consolas", 7.5))
            using (var bN = new SolidBrush(Color.White)) using (var bV = new SolidBrush(col)) using (var bD = new SolidBrush(Color.FromArgb(150, 150, 150)))
            {
                float sx = k;   // las fuentes FntP son de tamaño base: se pinta con la escala a mano
                var st = g.Save();
                g.TranslateTransform(r.X, r.Y); g.ScaleTransform(sx, sx);
                float wv = g.MeasureString(v, fV).Width;
                float wBase = r.Width / sx;
                using (var pen = new Pen(col, 1.5f)) g.DrawRectangle(pen, wBase - wv - 14, 6, wv + 6, 16);
                g.DrawString(v, fV, bV, wBase - wv - 11, 6);
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisPath, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.DrawString(it.Nombre, fN, bN, new RectangleF(8, 5, wBase - wv - 30, 18), sf);
                    g.DrawString(Detalle(it), fD, bD, new RectangleF(8, 22, wBase - 16, 16), sf);
                }
                g.Restore(st);
            }
        }

        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, EW, EH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, EW - 2, EH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, EW - 12, 46); g.DrawLine(pen, 12, 500, EW - 12, 500); }
            var nombre = "Escáner de virus";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, EW - 210);
            List<Item> l; lock (Lista) l = Lista.ToList();
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fe = G.FntP("Consolas", 9, FontStyle.Bold)) using (var fp = G.FntP("Arial", 7.5))
            using (var gris = new SolidBrush(Color.FromArgb(130, 130, 130))) using (var claro = new SolidBrush(Color.FromArgb(215, 215, 215)))
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                g.DrawString("AÑADIR", fe, br, 14, 63);
                g.DrawString("VIRUSTOTAL", fe, br, 14, 468);
                if (l.Count == 0)
                {
                    using (var f1 = G.FntP("Arial Black", 14)) using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        g.DrawString("ARRASTRA AQUÍ ARCHIVOS O CARPETAS", f1, br, EW / 2f, 215, sf);
                        g.DrawString("también desde el panel: suéltalos encima y elige «Buscar virus»", fp, gris, EW / 2f, 245, sf);
                    }
                }
                // abajo: cómo va y la explicación
                int hechos = l.Count(i => i.Estado == "hecho");
                string l1 = trabajando ? $"Analizando {Math.Min(hechos + 1, l.Count)} de {l.Count}: {Paso}" :
                    l.Count == 0 ? "Nada en la lista." :
                    $"{hechos} de {l.Count} analizados · {l.Count(i => i.Veredicto == "PELIGROSO")} peligrosos · {l.Count(i => i.Veredicto == "SOSPECHOSO")} sospechosos";
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(l1, fe, claro, new RectangleF(16, 508, EW - 32, 18), sf);
                var clave = (App.Aj.VtClave ?? "").Trim() != "";
                g.DrawString("A VirusTotal solo se manda la HUELLA (SHA-256) del archivo, nunca el archivo.", fp, gris, 16, 532);
                g.DrawString(clave ? "Gratis: 4 archivos por minuto; c00lgui los pone en cola solo. Lo ya mirado se guarda 7 días." :
                    "Sin clave solo mira el antivirus de Windows. La clave de VirusTotal es gratis: «CONSEGUIR GRATIS».", fp, clave ? gris : br, 16, 548);
                g.DrawString("PELIGROSO = Windows o 4+ antivirus lo marcan · 1-3 avisos suelen ser falsos positivos.", fp, gris, 16, 564);
                g.DrawString("LIMPIO = nadie lo ha marcado (no es un \"100 % seguro\"). * = solo Windows. Doble clic: verlo en VirusTotal.", fp, gris, 16, 580);
            }
        }

        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return;
            bGo.Text = trabajando ? "PARAR" : Lista.Any(i => i.Estado == "cola") ? "ANALIZAR" : "ANALIZAR";
            HBoton.Marcar(bGo, trabajando);
            lb.Invalidate();
            Ventana.Invalidate();
        }
    }
}
