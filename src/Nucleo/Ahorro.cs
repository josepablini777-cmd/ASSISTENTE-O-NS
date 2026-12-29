// =====================================================================
//  AHORRAR MEMORIA (23/12/2026) y QUÉ GASTA.
//  Lo que más pesa de c00lgui son sus dos webs (YouTube Music y el Browser integrado: 450-650 MB). Aquí se decide cada segundo cuánto gastan:
//   0 = normal (la estás viendo)   1 = poca memoria (no la ves pero suena; o está tapada / hay un juego, y en pausa)   2 = dormida (cerrada o minimizada, y en pausa)
//  YouTube Music dormida 10 min se cierra del todo y al volver abre la misma canción, en pausa y por donde iba (Musica.YtSoltar).
//  NUNCA se corta algo que suena. Se despierta al momento con Ya() (al enseñar la ventana). Ajuste AhorroMemoria.
//  «Qué gasta» (Ajustes): Partes() = cada cosa con sus procesos. Memoria = la del Administrador de tareas (privada en RAM).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Ahorro
    {
        public static int CerrarMs = 600000, EsperaMs = 5000, TapadaMs = 30000;     // (las pruebas los acortan)
        public static bool? PruebaTapada, PruebaJuego;
        class Web { public Func<YtVista> V; public Func<Form> F; public Func<bool> Pestaña, Libre; public Action Soltar; public int PausaDesde, TapadaDesde, DormidaDesde; public YtVista Era; }
        static readonly Web[] webs =
        {
            new Web { V = () => Musica.YtV, F = () => Musica.Ventana, Pestaña = () => Musica.ModoYt, Libre = () => !Musica.YtOcupada, Soltar = () => Musica.YtSoltar() },
            new Web { V = () => YouTube.Vista, F = () => YouTube.Ventana, Pestaña = () => true, Libre = () => !YouTube.Ocupada },
        };
        static Timer reloj; static bool mirando, otra;
        static int Hace(int t) => unchecked(App.Ahora - t);

        /// se llama al abrir cualquiera de las dos webs
        public static void Empezar() { if (reloj != null) return; reloj = new Timer { Interval = 1000 }; reloj.Tick += (s, e) => Ya(); reloj.Start(); }
        public static async void Ya()
        {
            if (mirando) { otra = true; return; } mirando = true;
            try { do { otra = false; foreach (var w in webs) await Mirar(w); } while (otra); if (webs.All(w => w.V() == null)) { reloj?.Dispose(); reloj = null; } }
            catch (Exception ex) { App.Log("ahorro", ex); } finally { mirando = false; }
        }
        static async Task Mirar(Web w)
        {
            var v = w.V(); if (v != w.Era) { w.Era = v; w.PausaDesde = w.TapadaDesde = w.DormidaDesde = 0; } if (v == null || !v.Listo) return;
            var f = w.F(); bool abierta = f != null && !f.IsDisposed && f.Visible && f.WindowState != FormWindowState.Minimized && w.Pestaña();
            if (!App.Aj.AhorroMemoria) { if (v.Nivel != 0) await v.Ahorrar(0, false); return; }
            bool tapada = abierta && (PruebaTapada ?? Tapada(f)); if (!tapada) w.TapadaDesde = 0; else if (w.TapadaDesde == 0) w.TapadaDesde = App.Ahora | 1;
            bool juego = abierta && (PruebaJuego ?? Clips.Jugando);
            if (abierta && !tapada && !juego) { w.PausaDesde = 0; w.DormidaDesde = 0; await v.Ahorrar(0, false); return; }
            if (!w.Libre()) return;
            if (v.Nivel < 2 && await v.Suena()) { w.PausaDesde = 0; await v.Ahorrar(abierta ? 0 : 1, !abierta); return; }
            if (w.PausaDesde == 0) w.PausaDesde = App.Ahora | 1;
            if (abierta) { if (juego || Hace(w.TapadaDesde) > TapadaMs) await v.Ahorrar(1, false); return; }
            if (Hace(w.PausaDesde) < EsperaMs) return;
            if (v.Nivel != 2) { w.DormidaDesde = App.Ahora | 1; await v.Ahorrar(2, true); }
            else if (w.Soltar != null && w.DormidaDesde != 0 && Hace(w.DormidaDesde) > CerrarMs) w.Soltar();
        }
        /// ¿para qué dibujar? Minimizada, o tapada entera por otras. Fuera de las pantallas (las pruebas) cuenta como que se ve
        public static bool NoSeVe(Form f) { if (f == null || f.IsDisposed || !f.IsHandleCreated) return false; if (f.WindowState == FormWindowState.Minimized || !f.Visible) return true; if (PruebaTapada != null) return PruebaTapada.Value; return Screen.AllScreens.Any(s => s.Bounds.Contains(f.Bounds)) && Tapada(f); }
        // ¿otras ventanas la tapan entera? (9 puntos)
        static bool Tapada(Form f)
        {
            var r = f.Bounds; for (int i = 0; i < 9; i++) { var h = WindowFromPoint(new Point(r.Left + r.Width * (1 + 2 * (i % 3)) / 6, r.Top + r.Height * (1 + 2 * (i / 3)) / 6)); if (h != IntPtr.Zero && GetAncestor(h, 2) == f.Handle) return false; }
            return true;
        }
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p); [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);

        // ---------- qué gasta ----------
        public class Parte { public string Nombre, Estado = "", Boton; public bool Abierta; public double MB, Cpu; public Action Hacer; internal HashSet<int> P = new HashSet<int>(); }
        static readonly Dictionary<int, double> cpuAntes = new Dictionary<int, double>(); static int cpuCuando;
        /// cada parte de c00lgui con lo que gasta ahora mismo (el procesador, en % de todo el PC, desde la última vez que se preguntó)
        public static async Task<List<Parte>> Partes()
        {
            var yt = Musica.YtV; var br = YouTube.Vista; var l = new List<Parte>();
            var yo = new Parte { Nombre = "El panel", Abierta = true }; yo.P.Add(Process.GetCurrentProcess().Id); l.Add(yo);
            var a = new Parte { Nombre = "YouTube Music", Abierta = yt != null, Boton = "CERRAR", Estado = Dice(yt), Hacer = () => Musica.YtSoltar(true) }; if (yt != null) a.P.UnionWith(yt.Procesos()); l.Add(a);
            var b = new Parte { Nombre = "Browser integrado", Abierta = br != null, Boton = "CERRAR", Estado = Dice(br), Hacer = YouTube.CerrarTodo }; if (br != null && yt == null) b.P.UnionWith(br.Procesos()); l.Add(b);
            if (yt != null && br != null) { a.Estado = "junto con el Browser"; b.Estado = "sumado en YouTube Music"; }   // comparten procesos
            var e = EditorNuevo.Vista; l.Add(new Parte { Nombre = "Editor de vídeo", Abierta = e != null, Boton = "CERRAR", Hacer = () => EditorNuevo.Ventana?.Close() }); if (e != null) l[3].P.UnionWith(e.Procesos());
            var c = new Parte { Nombre = "Clips", Abierta = Clips.Pid != 0, Boton = "APAGAR", Hacer = () => Clips.Activar(false) }; if (Clips.Pid != 0) c.P.Add(Clips.Pid); l.Add(c);
            bool tra = TorrentLista.HayTrabajo; var t = new Parte { Nombre = "Torrents", Abierta = Aria2.Pid != 0, Boton = tra ? "PAUSAR" : "CERRAR", Hacer = () => _ = TorrentLista.PararTodo() }; if (Aria2.Pid != 0) t.P.Add(Aria2.Pid); l.Add(t);
            int pf = (Escritorio.Fuente as VideoFondo)?.Pid ?? 0; var fo = new Parte { Nombre = "Fondo animado", Abierta = Escritorio.Activo, Boton = "QUITAR", Estado = Escritorio.Activo && pf == 0 ? "sumado en el panel" : "", Hacer = () => Escritorio.Quitar() }; if (pf != 0) fo.P.Add(pf); l.Add(fo);
            var ia = new Parte { Nombre = "IA de hablar", Abierta = Cerebro.Vivo, Boton = "DORMIR", Hacer = Cerebro.Parar }; if (Cerebro.Vivo) ia.P.Add(Cerebro.Pid); l.Add(ia);
            if (VozLee.Pid != 0) { var vo = new Parte { Nombre = "IA de las voces", Abierta = true, Boton = "CERRAR", Hacer = VozLee.Cerrar }; vo.P.Add(VozLee.Pid); l.Add(vo); }
            if (LucesMotor.Hay) { var lu = new Parte { Nombre = "Luces LED", Abierta = LucesMotor.Vivo, Boton = "APAGAR", Hacer = () => { App.Aj.LucesActivo = false; App.Aj.Guardar(); Luces.Aplicar(); } }; if (LucesMotor.Vivo) lu.P.Add(LucesMotor.Pid); l.Add(lu); }
            if (TraductorMotor.Vivo) { var tr = new Parte { Nombre = "Traductor", Abierta = true, Boton = "CERRAR", Hacer = TraductorMotor.Cerrar }; tr.P.UnionWith(TraductorMotor.Procesos()); l.Add(tr); }
            if (VerJuntos.R != null) { var ju = new Parte { Nombre = "Ver juntos", Abierta = true, Boton = "CERRAR", Hacer = () => VerJuntos.R?.Cerrar() }; ju.P.UnionWith(VerJuntos.R.Procesos()); l.Add(ju); }
            if (Oficina.Ventanas.Count > 0) { var of = new Parte { Nombre = "Documentos, hojas y presentaciones", Abierta = true, Boton = "CERRAR", Hacer = Oficina.CerrarTodo }; of.P.UnionWith(Oficina.Procesos()); l.Add(of); }
            foreach (var ms in McServidor.Todos.Where(x => x.Pid != 0)) { var m = new Parte { Nombre = "Minecraft: " + ms.F.Nombre, Abierta = true, Boton = "APAGAR", Hacer = ms.Apagar }; m.P.Add(ms.Pid); l.Add(m); }
            var ot = new Parte { Nombre = "Otros trabajos", Estado = "descargas, conversiones…" }; l.Add(ot);
            await Task.Run(() =>
            {
                // los hijos de cada proceso van con él; los que quedan sueltos, a «otros»
                var padre = Padres(); int raiz = yo.P.First();
                foreach (var id in padre.Keys.Where(x => x != raiz).ToList())
                {
                    int q = id; Parte de = null; for (int i = 0; i < 12 && q != 0 && q != raiz; i++) { de = l.FirstOrDefault(x => x != yo && x != ot && x.P.Contains(q)); if (de != null) break; q = padre.TryGetValue(q, out var pp) ? pp : 0; }
                    if (de != null) de.P.Add(id); else if (q == raiz) ot.P.Add(id);
                }
                double seg = cpuCuando == 0 ? 0 : Hace(cpuCuando) / 1000.0; var ahora = new Dictionary<int, double>();
                foreach (var x in l) foreach (var id in x.P) try
                        {
                            using (var p = Process.GetProcessById(id))
                            {
                                x.MB += Memoria(p) / 1048576.0; double cpu = p.TotalProcessorTime.TotalSeconds; ahora[id] = cpu;
                                if (seg > 0.2 && cpuAntes.TryGetValue(id, out var an)) x.Cpu += Math.Max(0, (cpu - an) / seg * 100 / Environment.ProcessorCount);
                            }
                        }
                        catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { }   // se acaba de cerrar
                cpuAntes.Clear(); foreach (var k in ahora) cpuAntes[k.Key] = k.Value; cpuCuando = App.Ahora | 1;
            });
            ot.Abierta = ot.MB > 0; return l;
        }
        static string Dice(YtVista v) => v == null ? "" : v.Nivel == 2 ? "dormido" : v.Nivel == 1 ? "ahorrando" : "";

        static long Memoria(Process p)
        {
            var m = new long[12]; m[0] = 96;   // PROCESS_MEMORY_COUNTERS_EX2 (cb y fallos van juntos en el primero; el 11.º es la memoria privada en RAM)
            return GetProcessMemoryInfo(p.Handle, m, 96) && m[10] > 0 ? m[10] : p.WorkingSet64;
        }
        [DllImport("psapi.dll", SetLastError = true)] static extern bool GetProcessMemoryInfo(IntPtr h, [In, Out] long[] m, int n);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Entrada { public int Tam, Uso, Id; public IntPtr Heap; public int Mod, Hilos, Padre, Pri, Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Exe; }
        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint f, int id); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr h, ref Entrada e); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr h, ref Entrada e); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        static Dictionary<int, int> Padres()
        {
            var d = new Dictionary<int, int>(); var h = CreateToolhelp32Snapshot(2, 0); if (h == (IntPtr)(-1)) return d;
            try { var e = new Entrada { Tam = Marshal.SizeOf(typeof(Entrada)) }; if (Process32FirstW(h, ref e)) do d[e.Id] = e.Padre; while (Process32NextW(h, ref e)); } finally { CloseHandle(h); } return d;
        }
    }
}
