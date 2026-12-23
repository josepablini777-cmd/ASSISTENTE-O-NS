// Prueba: YouTube sin anuncios (navegador mini con WebView2). Fuera de la pantalla y SIN sonido (EXE_YT_MUDO).
// - Entra en YouTube de verdad (un vídeo que suele llevar anuncio) y baja uBlock Origin Lite de GitHub a una carpeta de prueba.
// - Mira las dos capas: con uBlock, y con uBlock apagado (solo la de c00lgui).
// - Los enlaces de fuera NO se abren (EXE_YT_PRUEBA): solo se apuntan.
// compilar.ps1 -Salida pruebas\bin\PruebaYouTube.exe -Extra pruebas\PruebaYouTube.cs -Main Exe.Pruebas.PruebaYouTube
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaYouTube
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "youtube");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { lock (log) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
        // foto de lo que se ve de verdad (también el vídeo de WebView2), aunque esté fuera de la pantalla
        static void FotoReal(Form f, string n)
        {
            using (var b = new Bitmap(f.Width, f.Height))
            {
                using (var g = Graphics.FromImage(b)) { var hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                b.Save(Path.Combine(Sal, n + ".png"));
            }
        }
        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }
        const string Video = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        // lo que hay en la página: anuncios en el JSON, el reproductor con anuncio, la capa de c00lgui...
        const string Mirar = @"(async()=>{
 const r={};
 async function prueba(u){try{await fetch(u,{mode:'no-cors',cache:'no-store'});return 'pasa'}catch(e){return 'BLOQUEADO'}}
 r.statsAds=await prueba('https://www.youtube.com/api/stats/ads?x=1');
 r.pagead=await prueba('https://www.youtube.com/pagead/viewthroughconversion/1/?x=1');
 const p=window.ytInitialPlayerResponse||{};
 r.adPlacements=p.adPlacements?('SI '+p.adPlacements.length):'no';
 r.playerAds=p.playerAds?'SI':'no';
 const pl=document.querySelector('#movie_player');
 r.anuncio=pl?(pl.classList.contains('ad-showing')?'SI':'no'):'sin reproductor';
 const v=pl&&pl.querySelector('video'); r.video=v?(Math.round(v.currentTime)+'s/'+Math.round(v.duration)+'s '+(v.paused?'pausa':'suena')):'sin video';
 r.capa=window.__c00l===1?'si':'no';
 r.vp9=window.MediaSource?String(MediaSource.isTypeSupported('video/webm; codecs=""vp9""')):'?';
 r.titulo=document.title;
 return JSON.stringify(r);})()";

        static async Task<Dictionary<string, object>> Estado()
        {
            var v = YouTube.Vista;
            await v.Js("window.__r=null;" + Mirar + ".then(x=>window.__r=x)");
            string res = "null";
            for (int i = 0; i < 40 && (res == null || res == "null"); i++) { await Task.Delay(500); res = await v.Js("window.__r"); }
            L("página: " + res);
            try { return D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject((string)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(res))); }
            catch { return new Dictionary<string, object>(); }
        }
        static string S(Dictionary<string, object> d, string k) => D.Str(D.Get(d, k)) ?? "";
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(250); } return true; }
        // la memoria como la enseña el Administrador de tareas ("espacio de trabajo privado")
        public static long MemoriaMB(IEnumerable<int> pids)
        {
            var set = new HashSet<int>(pids);
            var datos = new PerformanceCounterCategory("Process").ReadCategory();
            var ids = datos["ID Process"]; var priv = datos["Working Set - Private"];
            long t = 0;
            foreach (InstanceData d in ids.Values)
                if (set.Contains((int)d.RawValue) && priv.Contains(d.InstanceName)) t += priv[d.InstanceName].RawValue;
            return t / (1024 * 1024);
        }
        static async Task Cookies()
        {
            var r = await YouTube.Vista.Js("(function(){var b=[...document.querySelectorAll('button')].find(x=>/Rechazar todo|Reject all/.test(x.textContent));if(b){b.click();return 'rechazadas'}return 'no hay aviso'})()");
            L("aviso de cookies: " + r);
            await Task.Delay(5000);
        }

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                // ===== qué se queda dentro =====
                Ok(YouTube.EsYouTube("https://www.youtube.com/watch?v=x") && YouTube.EsYouTube("https://youtu.be/x") && YouTube.EsYouTube("https://m.youtube.com/") && !YouTube.EsYouTube("https://notyoutube.com/") && !YouTube.EsYouTube("https://youtube.com.evil.net/"), "EsYouTube distingue bien");
                Ok(YouTube.Permitido("https://accounts.google.com/x") && YouTube.Permitido("https://www.youtube.com/") && !YouTube.Permitido("https://twitter.com/") && !YouTube.Permitido("file:///C:/x") && !YouTube.Permitido("https://youtube.com.evil.net/"), "Permitido: YouTube y Google sí, lo demás fuera");
                Ok(YouTube.HayKit, "las DLL de WebView2 están junto al exe");
                L("WebView2 Runtime: " + YouTube.Runtime());

                // ===== los botones del panel =====
                var nombres = Botones.Cargar().Select(x => x.Nombre).ToList();
                Ok(nombres.Contains("Browser integrado") && nombres.Contains("Anti-anuncios PC") && !nombres.Contains("Sin anuncios"), "el panel tiene «Browser integrado» y «Anti-anuncios PC»: " + string.Join(", ", nombres.Take(10)));
                using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "0_panel.png")); }
                // un botones.txt viejo: se renombra y se añade el nuevo (una sola vez)
                File.WriteAllLines(Path.Combine(App.Raiz, "botones.txt"), new[] { "YouTube | https://www.youtube.com", "Sin anuncios | c00lgui:dns", "Mío | notepad.exe" });
                App.Aj.BotonesV = 0;
                var lb = Botones.Cargar();
                Ok(new[] { "YouTube", "Browser integrado", "Anti-anuncios PC", "Comandos de voz", "Mío" }.All(n => lb.Count(x => x.Nombre == n) == 1) && !lb.Any(x => x.Nombre == "Sin anuncios") && App.Aj.BotonesV >= 6, "botones.txt viejo: " + string.Join(" | ", lb.Select(x => x.Nombre)));
                File.WriteAllLines(Path.Combine(App.Raiz, "botones.txt"), new[] { "YouTube | https://www.youtube.com", "Mío | notepad.exe" });
                Ok(Botones.Cargar().Count == 2, "si luego lo quita, no vuelve a salir");
                File.Delete(Path.Combine(App.Raiz, "botones.txt"));

                // ===== abrir (la primera vez baja uBlock) =====
                int t0 = Environment.TickCount;
                var bb = p.Grid.Controls.OfType<Button>().First(x => x.Tag is BotonDef d && d.Nombre == "Browser integrado");
                p.Lanzar((BotonDef)bb.Tag);
                Ok(YouTube.Ventana != null && YouTube.Ventana.Left <= -4000, "el botón «Browser integrado» abre la ventana (fuera de la pantalla)");
                Ok(YouTube.AyudaVisible, "la primera vez sale la ayuda «cómo va»");
                await Esperar(() => YouTube.Vista != null && YouTube.Vista.Listo, 30000);
                await Task.Delay(5000);
                FotoReal(YouTube.Ventana, "0_ayuda");
                YouTube.MostrarAyuda(false);
                Ok(!YouTube.AyudaVisible && App.Aj.YtAyuda, "ENTENDIDO la cierra y no vuelve a salir sola");

                bool listo = await Esperar(() => YouTube.Vista != null && YouTube.Vista.Listo, 30000);
                Ok(listo, $"el navegador arranca ({Environment.TickCount - t0} ms, motor {YouTube.Vista?.Motor})");
                if (!listo) { L("problema: " + YouTube.Problema); return; }
                YouTube.Vista.Ir(Video);
                bool ub = await Esperar(() => YouTube.Vista.UBlockActivo, 120000);
                Ok(ub, $"uBlock Origin Lite bajado y puesto ({YouTube.Vista.UBlockTag}, {Environment.TickCount - t0} ms) estado='{YouTube.Estado}'");
                await Task.Delay(12000);
                long memAviso = MemoriaMB(YouTube.Vista.Procesos());
                L($"MEMORIA (vídeo cargado, aviso de cookies delante): {memAviso} MB en {YouTube.Vista.Procesos().Length} procesos");
                await Cookies();
                await YouTube.Vista.Js("(function(){var v=document.querySelector('#movie_player video');if(v)v.play()})()");
                await Task.Delay(10000);
                var e = await Estado();
                Ok(S(e, "capa") == "si", "la capa de c00lgui está en la página");
                Ok(S(e, "adPlacements") == "no" && S(e, "playerAds") == "no", "con uBlock: el vídeo llega sin anuncios en el JSON");
                Ok(S(e, "anuncio") == "no", "con uBlock: el reproductor no pone anuncio (" + S(e, "video") + ")");
                Ok(S(e, "statsAds") == "BLOQUEADO", "las estadísticas de anuncios se cortan");
                await YouTube.Vista.Foto(Path.Combine(Sal, "1_con_ublock.png"));
                FotoReal(YouTube.Ventana, "1_ventana_entera");
                using (var b = new Bitmap(YouTube.Ventana.Width, YouTube.Ventana.Height)) { YouTube.Ventana.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "1_barra.png")); }
                long mem1 = MemoriaMB(YouTube.Vista.Procesos());
                L($"MEMORIA (vídeo sonando): {mem1} MB en {YouTube.Vista.Procesos().Length} procesos");
                Ok(S(e, "video").Contains("suena"), "el vídeo suena (" + S(e, "video") + ")");

                // ===== solo la capa de c00lgui =====
                App.Aj.YtUblock = false;
                int q0 = YouTube.Vista.Quitados;
                await YouTube.Vista.UBlockSiNo(false);
                Ok(!YouTube.Vista.UBlockActivo, "uBlock se apaga");
                await Task.Delay(8000);
                await YouTube.Vista.Js("(function(){var v=document.querySelector('#movie_player video');if(v)v.play()})()");
                await Task.Delay(8000);
                e = await Estado();
                Ok(S(e, "adPlacements") == "no" && S(e, "playerAds") == "no", "SOLO c00lgui: el JSON llega sin anuncios");
                Ok(S(e, "anuncio") == "no", "SOLO c00lgui: el reproductor no pone anuncio (" + S(e, "video") + ")");
                Ok(YouTube.Vista.Quitados > q0, $"SOLO c00lgui: el contador sube ({YouTube.Vista.Quitados} quitados, {YouTube.Vista.Bloqueados} cortados)");
                await YouTube.Vista.Foto(Path.Combine(Sal, "2_solo_c00lgui.png"));
                // la portada
                YouTube.Vista.Ir(YouTube.Inicio);
                await Task.Delay(9000);
                await YouTube.Vista.Foto(Path.Combine(Sal, "3_portada_solo_c00lgui.png"));
                App.Aj.YtUblock = true;
                await YouTube.Vista.UBlockSiNo(true);
                Ok(YouTube.Vista.UBlockActivo, "uBlock se vuelve a encender");

                // ===== enlaces de fuera =====
                YouTube.UltimoFuera = "";
                await YouTube.Vista.Js("location.href='https://example.com/'");
                await Task.Delay(2500);
                Ok(YouTube.UltimoFuera == "https://example.com/" && YouTube.EsYouTube(YouTube.Vista.Direccion), $"un enlace de fuera va al navegador normal ({YouTube.UltimoFuera}) y aquí sigue YouTube");
                YouTube.UltimoFuera = "";
                await YouTube.Vista.Js("window.open('https://example.org/','_blank')");
                await Task.Delay(1500);
                Ok(YouTube.UltimoFuera == "https://example.org/", "una ventana nueva de fuera también (" + YouTube.UltimoFuera + ")");

                // ===== H.264 =====
                App.Aj.YtH264 = true;
                await YouTube.Vista.CambiarScript();
                await Task.Delay(6000);
                e = await Estado();
                Ok(S(e, "vp9") == "false", "H.264: YouTube no puede pedir VP9");
                App.Aj.YtH264 = false;
                await YouTube.Vista.CambiarScript();
                await Task.Delay(5000);
                e = await Estado();
                Ok(S(e, "vp9") == "true", "sin H.264: VP9 vuelve");

                // ===== buscar =====
                var tb = YouTube.Ventana.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<System.Windows.Forms.Panel>()).SelectMany(x => x.Controls.OfType<TextBox>()).First();
                tb.Text = "lofi hip hop";
                YouTube.Buscar(tb.Text);
                await Task.Delay(4000);
                Ok(YouTube.Vista.Direccion.Contains("results?search_query=lofi"), "buscar va a los resultados de YouTube (" + YouTube.Vista.Direccion + ")");
                await YouTube.Vista.Foto(Path.Combine(Sal, "4_busqueda.png"));

                // ===== minimizar =====
                YouTube.Vista.Ir(Video);
                await Task.Delay(8000);
                long mem2 = MemoriaMB(YouTube.Vista.Procesos());
                YouTube.Ventana.WindowState = FormWindowState.Minimized;
                await Task.Delay(6000);
                long mem3 = MemoriaMB(YouTube.Vista.Procesos());
                Ok(YouTube.Vista.NivelMemoria == "Low", $"minimizado gasta menos (nivel {YouTube.Vista.NivelMemoria}): {mem2} MB → {mem3} MB");
                YouTube.Ventana.WindowState = FormWindowState.Normal;
                YouTube.Ventana.Location = new Point(-5000, 100);
                await Task.Delay(1000);
                Ok(YouTube.Vista.NivelMemoria == "Normal", "al volver, normal");

                // ===== cerrar del todo =====
                var pids = YouTube.Vista.Procesos();
                YouTube.Ventana.Close();
                int tc = Environment.TickCount, vivos = 0;
                Func<int> Vivos = () => pids.Count(id => { try { using (var pr = Process.GetProcessById(id)) return !pr.HasExited; } catch { return false; } });
                await Esperar(() => (vivos = Vivos()) == 0, 15000);
                Ok(YouTube.Ventana == null && YouTube.Vista == null && vivos == 0, $"al cerrar no queda nada ({vivos} de {pids.Length} procesos vivos, {Environment.TickCount - tc} ms)");

                // ===== el botón YouTube del panel =====
                App.Aj.YtPanel = true;
                var bot = p.Grid.Controls.OfType<Button>().FirstOrDefault(x => x.Tag is BotonDef d && d.Nombre == "YouTube");
                if (bot != null) { p.Lanzar((BotonDef)bot.Tag); Ok(YouTube.Ventana != null, "con el ajuste, el botón YouTube abre el navegador mini"); }
                else L("info: no hay botón YouTube en este panel (botones.txt del usuario)");
                if (YouTube.Ventana == null) YouTube.Mostrar();
                bool otra = await Esperar(() => YouTube.Vista != null && YouTube.Vista.Listo && YouTube.Vista.UBlockActivo, 30000);
                Ok(otra && YouTube.UBlockCargado() == YouTube.Vista.UBlockTag, "la segunda vez uBlock ya está (no se baja otra vez)");
                await Task.Delay(3000);
                YouTube.Ventana?.Close();
                App.Aj.YtPanel = false;
            }
            catch (Exception ex) { Ok(false, "excepción: " + ex); }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
                await Task.Delay(1500);
                Application.Exit();
            }
        }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) { try { Directory.Delete(Sal, true); } catch { } }
            Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-youtube");
            Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_MUDO", "1");
            Environment.SetEnvironmentVariable("EXE_YT_DIR", Path.Combine(Sal, "perfil"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.YtUblock = true; App.Aj.YtH264 = false; App.Aj.YtPanel = false; App.Aj.YtMirado = ""; App.Aj.YtVentana = ""; App.Aj.YtAyuda = false;
                if (File.Exists(Path.Combine(App.Raiz, "botones.txt"))) File.Delete(Path.Combine(App.Raiz, "botones.txt"));
                App.Botones = Botones.Cargar();
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                bool empezado = false;
                var reloj = new System.Windows.Forms.Timer { Interval = 400 };
                reloj.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f != p && f.Left > -3000 && f.WindowState == FormWindowState.Normal) f.Left = -5000;
                    if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                    if (empezado || p.Ocupado || p.IntroActiva) return;
                    empezado = true;
                    _ = Pasos(p);
                };
                reloj.Start();
                Application.Run(p);
            }
            finally
            {
                try { YouTube.CerrarTodo(); } catch { }
                foreach (var kv in guard) Devolver(kv.Key, kv.Value);
            }
        }
    }
}
