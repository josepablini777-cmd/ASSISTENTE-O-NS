// =====================================================================
//  Mi disco (botón «Mi disco», c00lgui:disco): qué lo llena y qué se puede quitar. Quien mira y borra es Nucleo\Disco.cs.
//  Pestañas: RESUMEN, JUEGOS (con cuándo jugaste; DESINSTALAR abre su desinstalador), ARCHIVOS GRANDES, DESCARGAS (por antigüedad),
//  REPETIDOS (28/12/2026), CARPETAS (se entra en ellas) y LIMPIAR (Papelera, temporales, el limpiador de Windows).
//  Regla: no se borra nada sin elegirlo y confirmarlo con otro clic, y va a la Papelera. El sitio se gana al vaciarla: se dice siempre.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public static partial class MiDisco
    {
        const int DW = 780, YP = 116, YF = 152, YL = 186; static int DH = 660;   // DH baja si la pantalla no da para tanto (Tamaño muy grande)
        public static Form Ventana; static bool saliendo; static ListaDisco lista; static Button bMirar, bBorrar, bPapelera; static readonly List<Button> filtros = new List<Button>(); static readonly Dictionary<string, Button> pest = new Dictionary<string, Button>(); static Timer reloj;
        public static Disco.Resultado Res { get; private set; } public static bool Mirando { get; private set; } public static string Pestana { get; private set; } = "resumen"; public static string UltimoAbierto = "";
        static string disco = "", error = "", msg = ""; static bool msgMal; static int msgHasta, confirma, confirmaPap, confirmaTemp, escondida; static CancellationTokenSource corta; static Disco.Nodo aqui; static bool soloVideos; static int meses; static bool borrando;
        static (long tam, long n) pap; static (long tam, int n) temp = (-1, 0);
        /// lo elegido para borrar: ruta → tamaño
        public static readonly Dictionary<string, long> Elegidos = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        static readonly Color Verde = Color.FromArgb(90, 225, 130), Ambar = Color.FromArgb(255, 200, 90), Rojo = Color.FromArgb(255, 125, 115), Claro = Color.FromArgb(225, 225, 225);
        static readonly Color CJue = Color.FromArgb(235, 90, 90), CVid = Color.FromArgb(245, 165, 60), CFot = Color.FromArgb(240, 215, 80), COtr = Color.FromArgb(95, 200, 120), CPro = Color.FromArgb(80, 160, 240), CWin = Color.FromArgb(150, 125, 235), CPap = Color.FromArgb(230, 120, 200), CSin = Color.FromArgb(125, 130, 140);

        public class Fila { public string T = "", Sub = "", Ruta, Boton; public long Tam = -1; public double Parte = -1; public Color? Col; public bool Marcable, Cab, Aviso; public Action Hacer, Clic; }

        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; pest.Clear(); filtros.Clear(); DH = Math.Max(500, Math.Min(660, (int)((App.Panel != null ? Screen.FromControl(App.Panel) : Screen.PrimaryScreen).WorkingArea.Height / App.K) - 4)); var f = VentanaHerr.Nueva("Mi disco", DW, DH, Pintar, () => saliendo);
                bMirar = HBoton.Nuevo("MIRAR OTRA VEZ", DW - 176, 58, 160, 30, () => { if (Mirando) corta?.Cancel(); else _ = Mirar(); }, 8.5); f.Controls.Add(bMirar);
                int x = 16, hu = 5; foreach (var (id, t, w) in new[] { ("resumen", "RESUMEN", 92), ("juegos", "JUEGOS", 82), ("grandes", "ARCHIVOS GRANDES", 154), ("descargas", "DESCARGAS", 108), ("repetidos", "REPETIDOS", 104), ("carpetas", "CARPETAS", 98), ("limpiar", "LIMPIAR", 80) }) { var i = id; var b = HBoton.Nuevo(t, x, YP, w, 30, () => Ir(i), 8.5); pest[id] = b; f.Controls.Add(b); x += w + hu; }
                for (int i = 0; i < 4; i++) { var b = HBoton.Nuevo("", 16 + i * 170, YF, 160, 26, null, 8); b.Visible = false; b.Click += (s, e) => { try { (b.Tag as Action)?.Invoke(); } catch (Exception ex) { App.Log("disco filtro", ex); } }; filtros.Add(b); f.Controls.Add(b); }
                lista = new ListaDisco { Location = new Point(14, YL), Size = new Size(DW - 28, DH - 290) }; lista.Marca += Marcar; f.Controls.Add(lista);
                bPapelera = HBoton.Nuevo("", 16, DH - 72, 250, 34, Vaciar, 8.5); bBorrar = HBoton.Nuevo("", DW - 366, DH - 72, 350, 34, () => _ = Borrar(), 9); f.Controls.Add(bPapelera); f.Controls.Add(bBorrar);
                reloj = new Timer { Interval = 300 }; reloj.Tick += (s, e) => Tic(); reloj.Start(); var rel = reloj; f.Disposed += (s, e) => { rel.Dispose(); if (Ventana == f) Ventana = null; };
                f.VisibleChanged += (s, e) => escondida = f.Visible ? 0 : App.Ahora | 1; Ventana = f; VentanaHerr.Colocar(f);
            }
            escondida = 0; if (disco == "") disco = Disco.Discos().FirstOrDefault() ?? @"C:\"; Construir(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); if (Res == null && !Mirando) _ = Mirar();
        }
        public static void CerrarTodo() { corta?.Cancel(); marcha?.Corta.Cancel(); OlvidaEnc(); encoger = false; if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static bool Viva => Ventana != null && !Ventana.IsDisposed;
        static void Decir(string t, bool mal = false, int ms = 12000) { msg = t; msgMal = mal; msgHasta = App.Ahora + ms; if (Viva) Ventana.Invalidate(); }
        static bool Pasado(int t) => t == 0 || App.Ahora - t > 0;
        static void Tic()
        {
            if (!Viva) return;
            if (!Ventana.Visible) { if (Res != null && !borrando && marcha == null && escondida != 0 && App.Ahora - escondida > 600000) { OlvidaEnc(); Res = null; aqui = null; Elegidos.Clear(); lista.Poner(new List<Fila>()); GC.Collect(); } return; }   // la lista de un disco entero ocupa: a los 10 min se suelta
            if (Mirando) Ventana.Invalidate(new Rectangle(0, 0, Ventana.Width, G.Z(YP))); if (Mirando && lista.Filas.Count > 0) { lista.Filas[0].Sub = Progreso(); lista.Invalidate(); }
            TicEnc(); if (msg != "" && Pasado(msgHasta)) { msg = ""; Ventana.Invalidate(); }
            if (confirma != 0 && Pasado(confirma)) { confirma = 0; Botones_(); } if (confirmaPap != 0 && Pasado(confirmaPap)) { confirmaPap = 0; Botones_(); } if (confirmaTemp != 0 && Pasado(confirmaTemp)) { confirmaTemp = 0; if (Pestana == "limpiar") Construir(); }
        }
        static string Progreso() { long us = 1; try { us = Disco.Prueba ? 200 << 20 : Math.Max(1, new DriveInfo(disco).TotalSize - new DriveInfo(disco).TotalFreeSpace); } catch { } return $"{Math.Min(99, Disco.Visto * 100 / us)} %  ·  {Disco.VistosN:N0} archivos  ·  {Util.Tam(Disco.Visto)}"; }

        public static async Task Mirar()
        {
            if (Mirando || borrando) return; if (marcha != null) { Decir("Espera a que acabe de encoger, o páralo."); return; } OlvidaEnc(); encoger = false; Mirando = true; error = ""; Elegidos.Clear(); confirma = 0; aqui = null; corta = new CancellationTokenSource(); var d = disco; Construir();
            try
            {
                var r = await Disco.Mirar(d, corta.Token); Res = r; pap = await Task.Run(() => Disco.Papelera(d)); temp = (-1, 0);
                _ = Task.Run(() => Disco.TamTemporales()).ContinueWith(t => { if (t.Status != TaskStatus.RanToCompletion) return; temp = t.Result; if (Viva && Pestana == "limpiar") Ventana.BeginInvoke((Action)Construir); });
                var p = App.Panel; var u = r.Juegos.FirstOrDefault(j => !j.Programa); if (p != null && !p.Escondido && !p.Ocupado) p.Decir(u != null ? $"Listo. Lo más gordo de tu disco: {u.Nombre}, {Util.Tam(u.Tam)}." : "Listo: ahí tienes lo que llena tu disco.");
            }
            catch (OperationCanceledException) { error = "Parado."; }
            catch (Exception ex) { App.Log("disco mirar", ex); error = "No he podido mirar el disco: " + ex.Message; }
            Mirando = false; Construir();
        }
        public static void Ir(string p) { Pestana = p; if (p == "carpetas") aqui = null; Construir(); lista.AutoScrollPosition = Point.Empty; }

        // ---------- las filas ----------
        static string Hace(DateTime d)
        {
            if (d == DateTime.MinValue) return ""; int n = (int)(DateTime.Now - d).TotalDays;
            return n <= 0 ? "hoy" : n == 1 ? "ayer" : n < 31 ? $"hace {n} días" : n < 61 ? "hace 1 mes" : n < 365 ? $"hace {n / 30} meses" : n < 730 ? "hace 1 año" : $"hace {n / 365} años";
        }
        static void Abrir(string q) { UltimoAbierto = q; if (Disco.Prueba) return; try { Process.Start(new ProcessStartInfo(q) { UseShellExecute = true }); } catch (Exception ex) { App.Log("disco abrir", ex); Decir("Windows no lo ha podido abrir.", true); } }
        static void Ver(string ruta) { UltimoAbierto = "ver " + ruta; if (Disco.Prueba) return; try { Process.Start("explorer.exe", "/select,\"" + ruta + "\""); } catch (Exception ex) { App.Log("disco ver", ex); } }
        static Fila DeRuta(string ruta, long tam, DateTime fecha, bool carpeta, bool conDonde, Color col, long max)
        {
            var no = Disco.PorQueNo(ruta); var donde = conDonde ? Path.GetDirectoryName(ruta) : carpeta ? "carpeta" : "";
            var sub = string.Join("  ·  ", new[] { Hace(fecha), no != "" ? "no se borra: " + no : Disco.DeUnPrograma(ruta) ? "ojo: la usa algún programa" : "", donde }.Where(s => !string.IsNullOrEmpty(s)));
            return new Fila { T = Path.GetFileName(ruta), Sub = sub, Ruta = ruta, Tam = tam, Parte = max > 0 ? tam / (double)max : 0, Col = no == "es de Windows" ? CWin : col, Marcable = no == "", Boton = "VER", Hacer = () => Ver(ruta) };
        }
        static List<Fila> Filas()
        {
            var l = new List<Fila>(); var r = Res;
            if (Mirando) { l.Add(new Fila { T = "Mirando tu disco…", Sub = Progreso() }); l.Add(new Fila { Cab = true, T = "Solo miro nombres y tamaños. Puedes seguir usando el PC." }); return l; }
            if (r == null) { l.Add(new Fila { T = error != "" ? error : "Pulsa MIRAR para empezar.", Aviso = error != "" }); return l; }
            switch (Pestana)
            {
                case "resumen":
                    var pa = Partes(); long mx = Math.Max(1, pa.Max(p => p.tam));
                    foreach (var (n, sub, tam, col, ir) in pa.OrderByDescending(p => p.tam)) if (tam > 0) l.Add(new Fila { T = n, Sub = sub, Tam = tam, Parte = tam / (double)mx, Col = col, Boton = ir != "" ? "VER" : null, Hacer = ir != "" ? () => Ir(ir) : (Action)null });
                    break;
                case "juegos":
                    if (encoger) { FilasEnc(l); break; }
                    foreach (bool prog in new[] { false, true })
                    {
                        var js = r.Juegos.Where(j => j.Programa == prog && j.Tam >= (Disco.Prueba ? 0 : prog ? 200L << 20 : 20L << 20)).ToList(); if (js.Count == 0) { if (!prog) l.Add(new Fila { T = "No he encontrado juegos en este disco." }); continue; }
                        l.Add(new Fila { Cab = true, T = (prog ? "PROGRAMAS" : "JUEGOS") + "  ·  " + Util.Tam(js.Sum(j => j.Tam)) }); long m = js[0].Tam;
                        foreach (var j in js)
                        {
                            var jj = j; bool viejo = j.Jugado != null && (DateTime.Now - j.Jugado.Value).TotalDays > 90;
                            l.Add(new Fila { T = j.Nombre, Sub = j.De + (j.Jugado != null ? "  ·  jugaste " + Hace(j.Jugado.Value) : j.De == "Steam" ? "  ·  sin abrir en este PC" : ""), Aviso = viejo, Tam = j.Tam, Parte = j.Tam / (double)m, Col = prog ? CPro : CJue, Boton = j.Quitar != "" ? "DESINSTALAR" : "VER", Clic = () => Ver(jj.Rutas[0]),
                                Hacer = () => { if (jj.Quitar == "") { Ver(jj.Rutas[0]); return; } Abrir(jj.Quitar); Decir(jj.De == "Steam" ? "Steam te pregunta si lo quieres quitar. Luego pulsa MIRAR OTRA VEZ." : jj.De == "Epic Games" ? "Quítalo en tu biblioteca de Epic. Luego pulsa MIRAR OTRA VEZ." : "Busca «" + jj.Nombre + "» en la lista de Windows y desinstálalo. Si no sale, mira su carpeta."); } });
                        }
                    }
                    var dp = Disco.DeProgramas(r.Raiz); if (dp.Count > 0) l.Add(new Fila { Cab = true, T = "LO QUE GUARDAN LOS PROGRAMAS  ·  " + Util.Tam(dp.Sum(n => n.Tam)) + "  ·  se vacía desde cada programa" });
                    foreach (var n in dp) { var nn = n; Action va = () => { Pestana = "carpetas"; aqui = nn; Construir(); lista.AutoScrollPosition = Point.Empty; }; l.Add(new Fila { T = n.Nombre, Sub = "AppData\\" + n.Padre.Nombre + (n.Nombre.Equals("Temp", StringComparison.OrdinalIgnoreCase) ? "  ·  temporales: mira LIMPIAR" : ""), Ruta = n.Ruta, Tam = n.Tam, Parte = n.Tam / (double)dp[0].Tam, Col = CPro, Boton = "ENTRAR", Hacer = va, Clic = va }); }
                    break;
                case "grandes":
                    var gs = r.Grandes.Where(a => a.Clase == Disco.Clase.Tuyo && (!soloVideos || Disco.EsVideo(a.Ruta))).Take(300).ToList(); if (gs.Count == 0) { l.Add(new Fila { T = soloVideos ? "No tienes vídeos de más de 50 MB." : "No tienes archivos de más de 50 MB." }); break; }
                    l.Add(new Fila { Cab = true, T = $"LOS {gs.Count} MÁS GRANDES  ·  {Util.Tam(gs.Sum(a => a.Tam))}  ·  no salen los de juegos, programas ni Windows" });
                    foreach (var a in gs) l.Add(DeRuta(a.Ruta, a.Tam, a.Fecha, false, true, Disco.EsVideo(a.Ruta) ? CVid : COtr, gs[0].Tam));
                    break;
                case "descargas":
                    var dl = new List<(string ruta, long tam, DateTime f, bool c)>(); var dn = Disco.Buscar(r.Raiz, Disco.Descargas);
                    if (dn == null) { l.Add(new Fila { T = "Tu carpeta Descargas no está en este disco." }); break; }
                    if (dn.Hijos != null) foreach (var h in dn.Hijos) dl.Add((h.Ruta, h.Tam, h.Fecha, true));
                    try { foreach (var fi in new DirectoryInfo(Disco.Descargas).GetFiles()) if ((fi.Attributes & FileAttributes.Hidden) == 0) dl.Add((fi.FullName, (fi.Attributes & (FileAttributes)0x401000) != 0 ? 0 : fi.Length, fi.CreationTime > fi.LastWriteTime ? fi.CreationTime : fi.LastWriteTime, false)); } catch (Exception ex) { App.Log("disco descargas", ex); }
                    var lim = DateTime.Now.AddDays(-30 * meses); dl = dl.Where(q => meses == 0 || q.f < lim).OrderByDescending(q => q.tam).Take(300).ToList();
                    if (dl.Count == 0) { l.Add(new Fila { T = "Aquí no hay nada tan viejo. ¡Bien!" }); break; }
                    l.Add(new Fila { Cab = true, T = $"{dl.Count} COSAS  ·  {Util.Tam(dl.Sum(q => q.tam))}" }); foreach (var q in dl) l.Add(DeRuta(q.ruta, q.tam, q.f, q.c, false, q.c ? COtr : Disco.EsVideo(q.ruta) ? CVid : CFot, dl[0].tam));
                    break;
                case "carpetas":
                    var no = aqui ?? r.Raiz; l.Add(new Fila { Cab = true, T = no.Ruta + "  ·  " + Util.Tam(no.Tam) }); long mm = Math.Max(1, no.Tam); var cc = new List<Fila>();
                    foreach (var h in (no.Hijos ?? new List<Disco.Nodo>()).Take(300)) { if (h.Tam < 1 << 20 && !Disco.Prueba && no.Padre == null) continue; var hh = h; var fi = DeRuta(h.Ruta, h.Tam, h.Fecha, true, false, ColorDe(h), mm); if (h.SinPermiso && h.Tam == 0) fi.Sub = "Windows no me deja mirar dentro"; fi.Boton = "ENTRAR"; fi.Clic = fi.Hacer = () => { aqui = hh; Construir(); lista.AutoScrollPosition = Point.Empty; }; cc.Add(fi); }
                    try { foreach (var fi in new DirectoryInfo(no.Ruta).GetFiles().Where(x => (x.Attributes & (FileAttributes)0x401000) == 0).OrderByDescending(x => x.Length).Take(200)) if (fi.Length >= 1 << 20 || Disco.Prueba) cc.Add(DeRuta(fi.FullName, fi.Length, fi.LastWriteTime, false, false, COtr, mm)); } catch { }
                    l.AddRange(cc.OrderByDescending(q => q.Tam)); if (cc.Count == 0) l.Add(new Fila { T = "Aquí no hay nada grande." });
                    break;
                case "repetidos":
                    if (buscaRep != null) { l.Add(new Fila { T = Repetidos.Fase + "…", Sub = vaRep > 0 ? $"{vaRep * 100:0} %" : $"{Repetidos.Vistos:N0} archivos", Parte = vaRep > 0 ? vaRep : -1, Col = CFot, Boton = "PARAR", Hacer = () => buscaRep?.Cancel() }); break; }
                    if (reps == null) { l.Add(new Fila { T = "¿Tienes lo mismo guardado dos veces?", Sub = "Miro Descargas, Escritorio, Documentos, Imágenes, Vídeos y Música. No borro nada", Boton = "BUSCAR", Hacer = () => _ = BuscarRep() }); if (errorRep != "") l.Add(new Fila { T = errorRep, Aviso = true }); break; }
                    var rg = reps.Select(g => (g, a: g.Archivos.Where(f => File.Exists(f.FullName)).ToList())).Where(x => x.a.Count > 1).Take(120).ToList(); if (rg.Count == 0) { l.Add(new Fila { T = "No tienes archivos repetidos de más de 1 MB. ¡Bien!", Boton = "BUSCAR", Hacer = () => _ = BuscarRep() }); break; }
                    l.Add(new Fila { Cab = true, T = $"{rg.Count} {(rg.Count == 1 ? "ARCHIVO REPETIDO" : "ARCHIVOS REPETIDOS")}  ·  SOBRAN {Util.Tam(rg.Sum(x => x.g.Tam * (x.a.Count - 1)))}  ·  son iguales por dentro" });
                    foreach (var (g, a) in rg) for (int i = 0; i < a.Count; i++) { var f = DeRuta(a[i].FullName, g.Tam, a[i].LastWriteTime, false, true, i == 0 ? CFot : COtr, rg[0].g.Tam); if (i == 0) { f.Marcable = false; f.Sub = "este se queda  ·  " + f.Sub; } else { f.T = "copia:  " + f.T; f.Parte = -1; } l.Add(f); }
                    break;
                case "limpiar":
                    l.Add(new Fila { T = "Papelera", Sub = pap.n == 0 ? "vacía" : (pap.n == 1 ? "1 cosa" : $"{pap.n:N0} cosas") + ". Hasta que no la vacías, sigue ocupando sitio", Tam = pap.tam, Col = CPap, Boton = pap.n > 0 ? "ABRIRLA" : null, Hacer = () => Abrir("shell:RecycleBinFolder") });
                    l.Add(new Fila { T = "Archivos temporales viejos", Sub = temp.tam < 0 ? "mirando…" : confirmaTemp != 0 ? "¿Seguro? Estos no van a la Papelera. Pulsa otra vez" : "restos de programas, de hace más de una semana. No se vuelven a usar", Aviso = confirmaTemp != 0, Tam = Math.Max(0, temp.tam), Col = COtr, Boton = temp.tam > 0 ? (confirmaTemp != 0 ? "¿SEGURO?" : "BORRAR") : null, Hacer = () => _ = Temporales() });
                    l.Add(new Fila { T = "Restos de Windows", Sub = "actualizaciones viejas y más cosas. Se abre el limpiador de Windows y tú marcas", Boton = "ABRIR", Hacer = () => Abrir("cleanmgr.exe") });
                    l.Add(new Fila { T = "Limpieza automática de Windows", Sub = "que Windows vacíe solo la Papelera y los temporales cada cierto tiempo", Boton = "ABRIR", Hacer = () => Abrir("ms-settings:storagepolicies") });
                    l.Add(new Fila { T = "Lo que ha bajado c00lgui", Sub = "motores e inteligencias artificiales: se quitan en Ajustes > Descargas", Tam = Disco.Buscar(r.Raiz, App.Ruta("herramientas"))?.Tam ?? -1, Col = CPro, Boton = "ABRIR", Hacer = () => { UltimoAbierto = "ajustes"; VentanaAjustes.Mostrar("descargas"); } });
                    break;
            }
            return l;
        }
        // ---- repetidos (Nucleo\Repetidos.cs) ----
        static List<Repetidos.Grupo> reps; static CancellationTokenSource buscaRep; static double vaRep; static string errorRep = ""; public static bool BuscandoRep => buscaRep != null;
        public static async Task BuscarRep()
        {
            if (buscaRep != null || borrando) return; var c = buscaRep = new CancellationTokenSource(); vaRep = 0; errorRep = ""; reps = null; foreach (var k in Elegidos.Keys.ToList()) Elegidos.Remove(k); Construir(); var re = new Timer { Interval = 300 }; re.Tick += (s, e) => { if (Viva && Pestana == "repetidos") Construir(); }; re.Start();
            try { var fin = new TaskCompletionSource<List<Repetidos.Grupo>>(); var th = new Thread(() => { try { fin.SetResult(Repetidos.Buscar(c.Token, v => vaRep = v)); } catch (OperationCanceledException) { fin.SetCanceled(); } catch (Exception ex) { fin.SetException(ex); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start(); reps = await fin.Task; }
            catch (OperationCanceledException) { errorRep = "Parado."; } catch (Exception ex) { App.Log("repetidos", ex); errorRep = "No he podido buscarlos: " + ex.Message; } finally { re.Dispose(); buscaRep = null; Construir(); }
        }
        /// todas las copias menos la que se queda. Otra vez = ninguna
        static void MarcarCopias() { var q = Filas().Where(f => f.Ruta != null && f.Marcable).ToList(); bool ya = q.All(f => Elegidos.ContainsKey(f.Ruta)); foreach (var f in q) if (ya) Elegidos.Remove(f.Ruta); else Elegidos[f.Ruta] = f.Tam; confirma = 0; Construir(); }

        static Color ColorDe(Disco.Nodo n) => n.Clase == Disco.Clase.Juegos ? CJue : n.Clase == Disco.Clase.Programas ? CPro : n.Clase == Disco.Clase.Windows ? CWin : COtr;
        static List<(string n, string sub, long tam, Color col, string ir)> Partes()
        {
            var r = Res; long pb = Disco.Buscar(r.Raiz, Path.Combine(r.Raiz.Nombre, "$Recycle.Bin"))?.Tam ?? 0, ju = r.De(Disco.Clase.Juegos), pr = r.De(Disco.Clase.Programas), wi = Math.Max(0, r.De(Disco.Clase.Windows) - pb), v = r.Raiz.Videos, f = r.Raiz.Fotos, o = Math.Max(0, r.De(Disco.Clase.Tuyo) - v - f);
            long sin = Math.Max(0, r.Usado - ju - pr - wi - v - f - o - pap.tam);
            return new List<(string, string, long, Color, string)>
            {
                ("Juegos", "Steam, Epic, Xbox y demás", ju, CJue, "juegos"), ("Vídeos", "tuyos, estén donde estén", v, CVid, "grandes"), ("Fotos y música", "", f, CFot, "carpetas"), ("Otros archivos tuyos", "descargas, documentos, proyectos…", o, COtr, "descargas"),
                ("Programas", "y lo que guardan ellos", pr, CPro, "juegos"), ("Windows", "no se toca", wi, CWin, ""), ("Papelera", "sigue ocupando hasta que la vacíes", pap.tam, CPap, "limpiar"), ("Lo que Windows no deja mirar", "copias de seguridad del sistema y restos", sin, CSin, "limpiar")
            };
        }
        public static void Construir()
        {
            if (!Viva) return; foreach (var kv in pest) HBoton.Marcar(kv.Value, kv.Key == Pestana);
            var fs = new List<(string t, bool si, Action a)>(); var ds = Disco.Discos();
            if (Res != null && !Mirando)
            {
                if (Pestana == "resumen" && ds.Length > 1) foreach (var d in ds.Take(4)) { var dd = d; fs.Add(("DISCO " + d.TrimEnd('\\'), d == disco, () => { if (disco == dd) return; if (marcha != null) { Decir("Espera a que acabe de encoger, o páralo."); return; } disco = dd; Res = null; _ = Mirar(); })); }
                if (Pestana == "juegos") { fs.Add(("MIS JUEGOS", !encoger, () => VerEncoger(false))); fs.Add(("ENCOGER JUEGOS", encoger, () => VerEncoger(true))); }
                if (Pestana == "grandes") { fs.Add(("TODOS", !soloVideos, () => { soloVideos = false; Construir(); })); fs.Add(("SOLO VÍDEOS", soloVideos, () => { soloVideos = true; Construir(); })); }
                if (Pestana == "descargas") foreach (var (t, m) in new[] { ("TODO", 0), ("MÁS DE 1 MES", 1), ("MÁS DE 6 MESES", 6), ("MÁS DE 1 AÑO", 12) }) { int q = m; fs.Add((t, meses == m, () => { meses = q; Construir(); })); }
                if (Pestana == "repetidos" && reps != null && buscaRep == null && Filas().Any(f => f.Marcable)) { fs.Add(("MARCAR LAS COPIAS", Filas().Where(f => f.Marcable).All(f => Elegidos.ContainsKey(f.Ruta)), MarcarCopias)); fs.Add(("BUSCAR OTRA VEZ", false, () => _ = BuscarRep())); }
                if (Pestana == "carpetas") { if (aqui?.Padre != null) fs.Add(("⬅ VOLVER", false, () => { aqui = aqui.Padre; Construir(); })); fs.Add(("MI CARPETA", false, () => { aqui = Disco.Buscar(Res.Raiz, Disco.Perfil); Construir(); })); }
            }
            for (int i = 0; i < filtros.Count; i++) { var b = filtros[i]; b.Visible = i < fs.Count; if (i < fs.Count) { b.Text = fs[i].t; b.Tag = fs[i].a; HBoton.Marcar(b, fs[i].si); } }
            int yl = G.Z(fs.Count > 0 ? YL : YF); if (lista.Top != yl) lista.Bounds = new Rectangle(lista.Left, yl, lista.Width, G.Z(DH - 104) - yl); bMirar.Text = Mirando ? "PARAR" : Res == null ? "MIRAR" : "MIRAR OTRA VEZ"; lista.Poner(Filas()); Botones_();
        }
        /// sin contar dos veces lo que está dentro de una carpeta también elegida
        static List<KeyValuePair<string, long>> Sueltos() => Elegidos.Where(a => !Elegidos.Keys.Any(b => a.Key.Length > b.Length && a.Key.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase))).ToList();
        static void Botones_()
        {
            if (!Viva) return; var s = Sueltos(); int n = s.Count; var t = Util.Tam(s.Sum(x => x.Value));
            bBorrar.Text = borrando ? "BORRANDO…" : n == 0 ? "ELIGE ALGO PARA BORRAR" : confirma != 0 ? $"¿SEGURO? {n} A LA PAPELERA ({t})" : $"BORRAR {(n == 1 ? "1 COSA" : n + " COSAS")} ({t})"; HBoton.Marcar(bBorrar, confirma != 0, n == 0 || borrando);
            bPapelera.Visible = pap.n > 0 && !Mirando; bPapelera.Text = confirmaPap != 0 ? "¿SEGURO? NO SE PUEDE DESHACER" : $"VACIAR PAPELERA ({Util.Tam(pap.tam)})"; HBoton.Marcar(bPapelera, confirmaPap != 0); Ventana.Invalidate();
        }
        static void Marcar(Fila f) { if (borrando || f.Ruta == null || !f.Marcable) return; if (!Elegidos.Remove(f.Ruta)) Elegidos[f.Ruta] = f.Tam; confirma = 0; Botones_(); lista.Invalidate(); }

        // ---------- borrar ----------
        public static async Task Borrar()
        {
            if (borrando || Mirando || Res == null) return; var s = Sueltos(); if (s.Count == 0) { Decir("Marca primero lo que quieras quitar, en ARCHIVOS GRANDES, DESCARGAS, REPETIDOS o CARPETAS."); return; }
            if (confirma == 0) { confirma = App.Ahora + 6000 | 1; Decir("Se va a la Papelera: " + string.Join(", ", s.OrderByDescending(x => x.Value).Take(3).Select(x => Path.GetFileName(x.Key))) + (s.Count > 3 ? $" y {s.Count - 3} más" : ""), false, 6000); Botones_(); return; }
            msg = ""; confirma = 0; borrando = true; Botones_(); int bien = 0; long tam = 0; var mal = new List<string>(); var dueño = Ventana.Handle;
            var fin = new TaskCompletionSource<bool>(); var hechos = new List<KeyValuePair<string, long>>();
            var th = new Thread(() => { foreach (var x in s) { try { if (Disco.APapelera(x.Key, dueño)) hechos.Add(x); else mal.Add(Path.GetFileName(x.Key)); } catch (Exception ex) { App.Log("disco borrar", ex); mal.Add(Path.GetFileName(x.Key)); } } fin.SetResult(true); }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start(); await fin.Task;
            foreach (var x in hechos) { bien++; tam += x.Value; Disco.Descontar(Res, x.Key, x.Value); } Elegidos.Clear(); if (aqui != null) aqui = Disco.Buscar(Res.Raiz, aqui.Ruta);
            var d = disco; pap = await Task.Run(() => Disco.Papelera(d)); borrando = false; Libre();
            if (mal.Count > 0) Decir((bien > 0 ? $"{bien} a la Papelera. " : "") + "No he podido con " + string.Join(", ", mal.Take(2)) + (mal.Count > 2 ? $" y {mal.Count - 2} más" : "") + ": ¿lo tienes abierto?", true, 20000);
            else Decir($"{Util.Tam(tam)} a la Papelera. Para ganar el sitio, vacíala. Si te arrepientes, ábrela y pulsa Restaurar.", false, 25000);
            Construir();
        }
        static void Libre() { if (Res == null || Disco.Prueba) return; try { Res.Libre = new DriveInfo(disco).TotalFreeSpace; } catch { } }
        static async void Vaciar()
        {
            if (borrando || pap.n == 0) return; if (confirmaPap == 0) { confirmaPap = App.Ahora + 6000 | 1; Botones_(); return; }
            confirmaPap = 0; borrando = true; Botones_(); var d = disco; long t = pap.tam; bool ok = false; try { ok = await Task.Run(() => Disco.VaciarPapelera(d)); pap = await Task.Run(() => Disco.Papelera(d)); } catch (Exception ex) { App.Log("disco papelera", ex); }
            borrando = false; Libre(); Decir(ok ? $"Papelera vacía: {Util.Tam(t)} libres más." : "Windows no ha podido vaciar la Papelera entera.", !ok); Construir();
        }
        static async Task Temporales()
        {
            if (borrando || temp.tam <= 0) return; if (confirmaTemp == 0) { confirmaTemp = App.Ahora + 6000 | 1; Construir(); return; }
            confirmaTemp = 0; borrando = true; Botones_(); var (t, n) = await Task.Run(() => Disco.BorrarTemporales()); temp = await Task.Run(() => Disco.TamTemporales()); borrando = false; Libre();
            Decir($"{Util.Tam(t)} de temporales fuera ({n:N0} archivos)." + (temp.n > 0 ? " Los que se están usando se quedan." : "")); Construir();
        }

        // ---------- dibujo ----------
        static void Pintar(Graphics g)
        {
            using (var fb = G.FntP("Arial", 11, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var fe = G.FntP("Arial", 9, FontStyle.Bold)) using (var cl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter }) using (var fo = new SolidBrush(Color.FromArgb(215, Tema.F)))
            {
                var r = Res; g.FillRectangle(fo, 10, 52, DW - 194, 56); if (r != null)
                {
                    double q = r.Libre / (double)Math.Max(1, r.Total); using (var lb = new SolidBrush(q < 0.05 ? Rojo : q < 0.12 ? Ambar : Verde)) { var a = $"Te quedan {Util.Tam(r.Libre)}"; g.DrawString(a, fb, lb, 14, 54); g.DrawString($"de {Util.Tam(r.Total)} en el disco {disco.TrimEnd('\\')}" + (q < 0.05 ? "  ·  muy lleno" : ""), fp, gr, new RectangleF(22 + g.MeasureString(a, fb).Width, 57, DW - 206 - 12 - g.MeasureString(a, fb).Width, 16), sf); }
                    float x = 16, w = DW - 206, an = 0; using (var ne = new SolidBrush(Color.FromArgb(45, 48, 55))) g.FillRectangle(ne, x, 78, w, 22);
                    if (!Mirando) foreach (var p in Partes().OrderByDescending(p => p.tam)) { float ww = (float)(w * p.tam / Math.Max(1.0, r.Total)); ww = Math.Min(ww, w - an); if (ww <= 0) continue; using (var b = new SolidBrush(p.col)) g.FillRectangle(b, x + an, 78, ww, 22); if (ww > 58) using (var ne = new SolidBrush(Color.FromArgb(20, 20, 24))) g.DrawString(p.n, fp, ne, new RectangleF(x + an + 3, 82, ww - 4, 15), sf); an += ww; }
                    using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255))) g.DrawRectangle(pen, x, 78, w, 22);
                }
                else { g.DrawString(Mirando ? "Mirando el disco " + disco.TrimEnd('\\') + "…" : "Qué llena tu disco", fb, cl, 14, 58); if (Mirando) g.DrawString(Progreso(), fp, gr, 14, 80); }
                g.FillRectangle(fo, 10, DH - 100, DW - 20, 24); g.FillRectangle(fo, 10, DH - 32, DW - 20, 22);
                var m = msg != "" ? msg : Pestana == "juegos" && encoger ? "Es algo que ya trae Windows. Si un juego se actualiza, lo nuevo llega sin encoger y podrás repetirlo." : Pestana == "juegos" ? "En amarillo, los que llevas más de 3 meses sin abrir. Pulsa en uno para ver su carpeta." : Pestana == "limpiar" ? "" : "Marca lo que no quieras. Nada se borra sin que lo confirmes."; using (var mb = new SolidBrush(msg == "" ? VentanaHerr.Gris : msgMal ? Rojo : Verde)) g.DrawString(m, msg != "" ? fe : fp, mb, new RectangleF(16, DH - 96, DW - 32, 18), sf);
                g.DrawString("Lo que borras va a la Papelera. Windows, los programas y los juegos no se pueden borrar desde aquí" + (r != null ? $"  ·  {r.Archivos:N0} archivos en {r.Segundos:0} s" : ""), fp, gr, new RectangleF(16, DH - 28, DW - 32, 16), sf);
            }
        }

        /// la lista, pintada a mano: cientos de filas sin crear cientos de controles
        public class ListaDisco : System.Windows.Forms.Panel
        {
            public List<Fila> Filas = new List<Fila>(); public event Action<Fila> Marca; int sobre = -1; bool sobreBoton; readonly ToolTip tt = new ToolTip(); const int A = 46, AC = 28;
            public ListaDisco() { AutoScroll = true; DoubleBuffered = true; ResizeRedraw = true; BackColor = Tema.F; }
            [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
            protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); try { SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { } }   // barra de bajar oscura
            static int Alto(Fila f) => f.Cab ? AC : A;
            public void Poner(List<Fila> l) { Filas = l; sobre = -1; AutoScrollMinSize = new Size(1, G.Z(l.Sum(Alto) + 6)); BackColor = Tema.F; Invalidate(); }
            float An => ClientSize.Width / App.K;
            /// dónde está cada cosa de la fila i (base, sin contar lo bajado)
            public RectangleF Hueco(int i) { float y = 2; for (int k = 0; k < i; k++) y += Alto(Filas[k]); return new RectangleF(0, y, An, Alto(Filas[i])); }
            public RectangleF Boton(int i) { var r = Hueco(i); return new RectangleF(An - 112, r.Y + 9, 104, 28); }
            int En(Point p, out bool boton) { boton = false; float x = p.X / App.K, y = (p.Y - AutoScrollPosition.Y) / App.K, c = 2; for (int i = 0; i < Filas.Count; i++) { int a = Alto(Filas[i]); if (y >= c && y < c + a) { boton = Filas[i].Boton != null && Boton(i).Contains(x, y); return i; } c += a; } return -1; }
            protected override void OnScroll(ScrollEventArgs e) { base.OnScroll(e); Invalidate(); }
            protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Form.ActiveForm == FindForm()) Focus(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre = -1; Invalidate(); }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e); int i = En(e.Location, out var b); if (i == sobre && b == sobreBoton) return; bool otra = i != sobre; sobre = i; sobreBoton = b; var f = i >= 0 ? Filas[i] : null; Cursor = f != null && (b || f.Marcable || f.Clic != null) ? Cursors.Hand : Cursors.Default;
                if (otra) tt.SetToolTip(this, f?.Ruta ?? ""); Invalidate();
            }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e); if (e.Button != MouseButtons.Left) return; int i = En(e.Location, out var b); if (i < 0) return; var f = Filas[i];
                try { if (b) f.Hacer?.Invoke(); else if (f.Clic != null && !(f.Marcable && e.X < 34 * App.K)) f.Clic(); else if (f.Marcable) Marca?.Invoke(f); } catch (Exception ex) { App.Log("disco fila", ex); }
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.TranslateTransform(0, AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.TextRenderingHint = TextRenderingHint.AntiAlias; float y = 2, w = An, v0 = -AutoScrollPosition.Y / App.K, v1 = v0 + Height / App.K; bool alg = Filas.Any(f => f.Marcable), bots = Filas.Any(f => f.Boton != null);
                using (var ft = G.FntP("Arial", 9.5, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var fc = G.FntP("Arial", 8.5, FontStyle.Bold)) using (var bl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var am = new SolidBrush(Ambar)) using (var ac = new SolidBrush(Tema.TC(255))) using (var pen = new Pen(Tema.TC(70), 1)) using (var pa = new Pen(Tema.TC(255), 1.5f))
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (var de = new StringFormat { Alignment = StringAlignment.Far }) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    for (int i = 0; i < Filas.Count; i++)
                    {
                        var f = Filas[i]; int a = Alto(f); if (y + a < v0 || y > v1) { y += a; continue; }
                        if (f.Cab) { g.DrawString(f.T, fc, ac, new RectangleF(6, y + 8, w - 12, 16), sf); y += a; continue; }
                        bool si = f.Ruta != null && Elegidos.ContainsKey(f.Ruta); if (si || i == sobre) using (var fo = new SolidBrush(Tema.TC(si ? 60 : 30))) g.FillRectangle(fo, 2, y, w - 4, a - 2);
                        float x = alg ? 34 : 8, der = bots ? w - 122 : w - 10, xt = der - 82;
                        if (f.Marcable) { g.DrawRectangle(pa, 9, y + 14, 16, 16); if (si) { g.FillRectangle(ac, 11, y + 16, 12.5f, 12.5f); using (var pc = new Pen(Tema.Txt, 2)) g.DrawLines(pc, new[] { new PointF(13, y + 22), new PointF(16, y + 25.5f), new PointF(21.5f, y + 18.5f) }); } }
                        bool bar = f.Parte >= 0; float xb = xt - 118, fint = bar ? xb - 8 : f.Tam >= 0 ? xt - 6 : der;
                        g.DrawString(f.T, ft, f.Aviso && f.Tam < 0 ? am : bl, new RectangleF(x, y + 5, fint - x, 18), sf); g.DrawString(f.Sub, fp, f.Aviso ? am : gr, new RectangleF(x, y + 24, fint - x, 16), sf);
                        if (bar) { using (var fo = new SolidBrush(Tema.TC(45))) g.FillRectangle(fo, xb, y + 18, 108, 9); using (var co = new SolidBrush(f.Col ?? Tema.TC(255))) g.FillRectangle(co, xb, y + 18, (float)Math.Max(2, 108 * Math.Min(1, f.Parte)), 9); }
                        if (f.Tam >= 0) g.DrawString(Util.Tam(f.Tam), ft, bl, new RectangleF(xt - 8, y + 14, 90, 18), de);
                        if (f.Boton != null) { var rb = new RectangleF(w - 112, y + 9, 104, 28); bool h = i == sobre && sobreBoton; if (h) g.FillRectangle(ac, rb); g.DrawRectangle(pa, rb.X, rb.Y, rb.Width, rb.Height); using (var tx = new SolidBrush(h ? Tema.Txt : Color.White)) g.DrawString(f.Boton, fc, tx, rb, ce); }
                        g.DrawLine(pen, 6, y + a - 1, w - 6, y + a - 1); y += a;
                    }
            }
            protected override void Dispose(bool d) { if (d) tt.Dispose(); base.Dispose(d); }
        }
    }
}
