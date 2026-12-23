// AHORRAR MEMORIA y QUÉ GASTA, con las webs de verdad (internet), sin sonido y fuera de la pantalla. Partes (EXE_AHO_PARTE):
//  m = YouTube Music: cerrada y sonando sigue sonando con menos; en pausa se duerme; despierta; a los «10 min» se cierra y vuelve por donde iba.
//  b = Browser: en pausa y minimizado se duerme y despierta; tapado; con un juego; con el ajuste apagado no hace nada.
//  t = el motor de torrents se cierra si no hay nada que hacer y vuelve al pedírselo; «Qué gasta» con 3 skins y sus botones.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaAhorro
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "ahorro"), Parte = Environment.GetEnvironmentVariable("EXE_AHO_PARTE") ?? "t"; static int fallos;
        static void L(string t) => File.AppendAllText(Path.Combine(Sal, "resultado.txt"), DateTime.Now.ToString("HH:mm:ss ") + t + "\r\n");
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount; while (!c()) { if (Environment.TickCount - t > ms) return false; await Task.Delay(150); } return true; }
        static async Task<string> Gasta(string n) { await Ahorro.Partes(); await Task.Delay(4000); var p = (await Ahorro.Partes()).First(x => x.Nombre == n); MB = p.MB; return $"{p.MB:0} MB, procesador {p.Cpu * Environment.ProcessorCount:0.0} % de un núcleo"; }
        static double MB;
        // Windows tarda unos 30 s en soltar la memoria de una web dormida
        static async Task Baja(string n, double antes) { int t = Environment.TickCount; string g; do { await Task.Delay(1000); g = await Gasta(n); } while (MB > antes / 4 && Environment.TickCount - t < 60000); L("  dormido: " + g); Ok(MB < antes / 4, $"dormido gasta menos de la cuarta parte (a los {(Environment.TickCount - t) / 1000} s)"); }
        static async Task Cookies(YtVista v) { await Task.Delay(2500); if (v.Direccion.Contains("consent.")) { await v.Js("(function(){var b=[...document.querySelectorAll('button')].find(x=>/Rechazar todo|Reject all/.test(x.textContent));if(b)b.click()})()"); await Esperar(() => !v.Direccion.Contains("consent."), 20000); } await Esperar(() => v.UBlockActivo, 40000); await Task.Delay(3500); }
        static async Task<double> Seg(YtVista v) { var r = await v.Js("(function(){var v=document.querySelector('video');return v?v.currentTime:-1})()"); return double.TryParse(r, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : -1; }
        static async Task<bool> Pon(YtVista v, string u) { v.Ir(u); for (int i = 0; i < 40; i++) { await Task.Delay(700); await v.Js("(function(){var v=document.querySelector('video');if(v&&v.paused)v.play()})()"); if (await Seg(v) > 1 && await v.Suena()) return true; } return false; }

        static async Task ParteM()
        {
            Musica.Mostrar(); Musica.Modo(true); await Esperar(() => Musica.YtV != null && Musica.YtV.Listo && !Musica.YtOcupada, 90000); var v = Musica.YtV; await Cookies(v);
            Ok(await Pon(v, "https://music.youtube.com/watch?v=dQw4w9WgXcQ"), "suena una canción"); L("  a la vista: " + await Gasta("YouTube Music")); double m0 = MB; Ok(v.Nivel == 0, "a la vista no se toca");
            Musica.Ventana.Hide(); Ok(await Esperar(() => v.Nivel == 1, 4000), "cerrada y sonando: poca memoria"); double s1 = await Seg(v); await Task.Delay(9000); double s2 = await Seg(v); Ok(await v.Suena() && s2 - s1 > 8, $"y sigue sonando sin cortes ({s1:0.0} → {s2:0.0} s en 9 s)"); L("  cerrada y sonando: " + await Gasta("YouTube Music")); Ok(MB < m0, "gasta menos que a la vista");
            await v.Js("document.querySelector('video').pause()"); Ok(await Esperar(() => v.Nivel == 2, 9000) && await Esperar(() => v.Dormida, 5000), "en pausa se duerme"); await Baja("YouTube Music", m0);
            int t = Environment.TickCount; Musica.Mostrar(); await Esperar(() => v.Nivel == 0 && !v.Dormida, 5000); double s3 = await Seg(v); Ok(Math.Abs(s3 - s2) < 12 && s3 > 0, $"al abrirla despierta en {Environment.TickCount - t} ms, en el mismo sitio ({s3:0.0} s)"); await v.Js("document.querySelector('video').play()"); t = Environment.TickCount; double s5 = s3; while (s5 <= s3 + 0.3 && Environment.TickCount - t < 15000) { await Task.Delay(100); s5 = await Seg(v); } Ok(await v.Suena() && s5 > s3 && Environment.TickCount - t < 6000, $"y le das al play y sigue (a los {Environment.TickCount - t} ms)"); await v.Js("document.querySelector('video').pause()"); s3 = await Seg(v);
            Ahorro.CerrarMs = 3000; Musica.Ventana.Hide(); Ok(await Esperar(() => Musica.YtV == null, 25000), "tras un rato dormida se cierra del todo"); await Task.Delay(1500); Ok(!(await Ahorro.Partes()).First(x => x.Nombre == "YouTube Music").Abierta, "y no queda nada gastando"); Ahorro.CerrarMs = 600000;
            Musica.Mostrar(); Ok(await Esperar(() => Musica.YtV != null && Musica.YtV.Listo && !Musica.YtOcupada, 40000), "al volver se abre sola"); v = Musica.YtV; await Task.Delay(2000); double s4 = await Seg(v); Ok(v.Direccion.Contains("dQw4w9WgXcQ") && !await v.Suena() && Math.Abs(s4 - s3) < 3, $"la misma canción, en pausa y por donde iba ({s3:0.0} → {s4:0.0} s)");
            Musica.YtSoltar(true); Ok(await Esperar(() => Musica.YtV == null && !Musica.ModoYt, 4000), "CERRAR desde «Qué gasta» vuelve a MI MÚSICA");
        }
        // para medir: qué forma de dormir gasta menos (EXE_AHO_PARTE=x1..x3)
        static async Task ParteX()
        {
            Ahorro.EsperaMs = int.MaxValue; Musica.Mostrar(); Musica.Modo(true); await Esperar(() => Musica.YtV != null && Musica.YtV.Listo && !Musica.YtOcupada, 90000); var v = Musica.YtV; await Cookies(v); L("suena: " + await Pon(v, "https://music.youtube.com/watch?v=dQw4w9WgXcQ")); await Task.Delay(4000); await v.Js("document.querySelector('video').pause()"); L("en pausa: " + await Gasta("YouTube Music"));
            if (Parte == "x1") await v.Ahorrar(1, false); else if (Parte == "x2") await v.Ahorrar(2, true); else { await v.Ahorrar(1, false); await Task.Delay(8000); await v.Ahorrar(2, true); }
            Musica.Ventana.Hide(); for (int i = 0; i < 5; i++) { await Task.Delay(4000); L($"  {8 * (i + 1)} s: " + await Gasta("YouTube Music") + " dormida=" + v.Dormida); }
        }
        static async Task ParteB()
        {
            Ahorro.PruebaTapada = false; Ahorro.PruebaJuego = false; YouTube.Mostrar(); await Esperar(() => YouTube.Vista != null && YouTube.Vista.Listo, 90000); var v = YouTube.Vista; await Cookies(v); await Esperar(() => !YouTube.Ocupada, 60000); L("  portada: " + await Gasta("Browser integrado"));
            bool su = await Pon(v, "https://www.youtube.com/watch?v=aqz-KE-bpKQ"); L((su ? "" : "AVISO: YouTube no ha dejado poner el vídeo; ") + "  con el vídeo: " + await Gasta("Browser integrado")); double m0 = MB;
            // con el aviso de cookies delante (perfil nuevo) YouTube lo para: se rechazan y se insiste
            for (int i = 0; su && i < 12; i++) { double x = await Seg(v); await Task.Delay(1500); if (await Seg(v) - x > 1) break; await v.Js("(function(){var b=[...document.querySelectorAll('button')].find(x=>/Rechazar todo|Reject all/.test(x.textContent));if(b)b.click()})()"); await Task.Delay(700); await v.Js("(function(){var p=document.getElementById('movie_player');if(p&&p.playVideo)p.playVideo()})()"); su = i < 11; } L("  el vídeo anda: " + su);
            if (su) { YouTube.Ventana.WindowState = FormWindowState.Minimized; await Task.Delay(3000); double a = await Seg(v); await Task.Delay(5000); double b = await Seg(v); Ok(v.Nivel == 1 && await v.Suena() && b - a > 3, $"minimizado y sonando: sigue sonando ({a:0.0} → {b:0.0}, nivel {v.Nivel}, suena {await v.Suena()}) " + await v.Js("(function(){var v=document.querySelector('video');return JSON.stringify([v.paused,v.ended,v.readyState,v.duration,document.querySelectorAll('video').length,document.visibilityState,document.title])})()")); L("  minimizado y sonando: " + await Gasta("Browser integrado")); YouTube.Ventana.WindowState = FormWindowState.Normal; await Task.Delay(800); Ok(v.Nivel == 0, "al volver, normal"); }
            await v.Js("document.querySelectorAll('video').forEach(function(x){x.pause()})"); Ahorro.PruebaTapada = true; Ahorro.TapadaMs = 1500; Ok(await Esperar(() => v.Nivel == 1, 8000) && !v.Dormida, "tapado y en pausa: poca memoria, sin dormir"); Ahorro.PruebaTapada = false; Ok(await Esperar(() => v.Nivel == 0, 3000), "destapado: normal"); Ahorro.PruebaJuego = true; Ok(await Esperar(() => v.Nivel == 1, 3000), "al abrir un juego, en pausa: ahorra al momento"); Ahorro.PruebaJuego = false; await Esperar(() => v.Nivel == 0, 3000);
            YouTube.Ventana.WindowState = FormWindowState.Minimized; Ok(await Esperar(() => v.Dormida, 12000), "minimizado y en pausa: se duerme"); await Baja("Browser integrado", m0); YouTube.Mostrar("https://www.youtube.com/results?search_query=gatos"); Ok(await Esperar(() => v.Nivel == 0 && !v.Dormida && v.Direccion.Contains("results"), 8000), "abrirle una búsqueda lo despierta y va");
            App.Aj.AhorroMemoria = false; YouTube.Ventana.WindowState = FormWindowState.Minimized; await Task.Delay(8000); Ok(!v.Dormida && v.Nivel == 0 && v.NivelMemoria == "Low", "con el ajuste apagado, como antes: minimizado solo baja la memoria"); App.Aj.AhorroMemoria = true;
        }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static async Task ParteT(VentanaPanel p)
        {
            Ok(Aria2.Arrancar(), "motor de torrents en marcha"); TorrentLista.OciosoMax = 4; Torrent.Mostrar(); await Task.Delay(1500); int pid = Aria2.Pid; Ok(pid != 0 && (await Ahorro.Partes()).First(x => x.Nombre == "Torrents").Abierta, "«Qué gasta» lo ve");
            foreach (var s in new[] { "c00lgui", "SeaDrive", "Static Miku" }) { p.AplicarSkin(s); await Esperar(() => p.SkinNombre == s && !p.Ocupado && !p.IntroActiva, 10000); if (s == "c00lgui") TorrentLista.OciosoMax = 600; VentanaAjustes.CerrarAjustes(); VentanaAjustes.Mostrar("gasta"); var a = VentanaAjustes.VAj; a.Location = new Point(-5000, 100); await Task.Delay(4500); using (var b = new Bitmap(a.Width, a.Height)) { a.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "gasta_" + s.Replace(' ', '_') + ".png")); } }
            var bt = Todos(VentanaAjustes.VAj).OfType<Button>().Where(b => b.Visible && b.Text == "CERRAR").ToList(); Ok(bt.Count == 1, "solo sale el botón de lo que está abierto (" + bt.Count + ")"); bt[0].PerformClick(); Ok(await Esperar(() => !Aria2.Vivo, 10000), "CERRAR cierra el motor");
            TorrentLista.OciosoMax = 3; Ok(Aria2.Arrancar() && await Esperar(() => !Aria2.Vivo, 15000), "sin nada que hacer, el motor se cierra solo"); Ok(Aria2.Arrancar() && Aria2.Vivo, "y vuelve en cuanto hace falta"); await Aria2.Rpc("getVersion"); var ap = Aria2.Apagar(); Ok(Aria2.Arrancar() && Aria2.Vivo, "pedírselo justo mientras se cierra también va"); await ap; Ok(Aria2.Vivo && await Aria2.Rpc("getVersion") != null, "y contesta");
        }

        [STAThread]
        public static void Main()   // solo en carpeta aislada (ahorro.sh)
        {
            Directory.CreateDirectory(Sal); foreach (var k in new[] { "EXE_YT_PRUEBA", "EXE_YT_MUDO", "EXE_VOZ_PRUEBA", "EXE_TOR_LOCAL" }) Environment.SetEnvironmentVariable(k, "1"); Environment.SetEnvironmentVariable("EXE_YT_DIR", Path.Combine(Sal, "perfil")); Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Sal, "tor"));
            Programa.Iniciar(); var a = App.Aj; a.Sonido = a.Posicion = a.Intros = a.Invitados = false; a.Guia = true; a.Charla = "nunca"; a.MusVolumen = 0; a.YtAyuda = true; a.YtMirado = ""; File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); var f = new Timer { Interval = 50 }; f.Tick += (s, e) => { if (p.Left > -4000) p.Location = new Point(-5000, 100); if (Musica.Ventana != null) Musica.Ventana.Location = new Point(-5000, 700); };
            p.Shown += async (s, e) => { f.Start(); foreach (var c in Todos(p).OfType<Button>().Where(b => b.Text.Contains("CONTINUAR")).ToList()) c.PerformClick(); await Task.Delay(1500); try { await (Parte[0] == 'x' ? ParteX() : Parte == "m" ? ParteM() : Parte == "b" ? ParteB() : ParteT(p)); } catch (Exception ex) { Ok(false, "excepción: " + ex); } f.Stop(); try { YouTube.CerrarTodo(); Musica.CerrarTodo(); Torrent.Parar(); } catch (Exception ex) { L("cerrar: " + ex.Message); } var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); L(File.Exists(er) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(er) : "0 errores internos"); L($"FIN: {fallos} fallos"); p.Close(); Application.ExitThread(); };
            Application.Run(p); Bandeja.Quitar();
        }
    }
}
