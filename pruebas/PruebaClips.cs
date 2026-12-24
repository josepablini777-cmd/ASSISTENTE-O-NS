// Prueba de «¡Clipéalo!» y «Juegos gratis». Fuera de la pantalla, sin tocar el portapapeles, la tecla ni las webs.
//   EXE_CLIP_PARTE=v : graba una ventana mía de mentira (destellos + un pitido de 16 kHz bajísimo a la vez), guarda clips y mide si
//                      imagen y sonido cuadran, cuánto dura, cuánto gasta, Discord, la papelera no (borra en su carpeta) y el editor.
//   EXE_CLIP_PARTE=j : juegos gratis con un servidor de mentira, avisos, y capturas de las dos ventanas con varias skins.
// Capturas en %TEMP%\exe_pruebas\clips_<parte>\. Uso: reg.sh / carpeta aislada (como pruebas\extensiones.sh).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaClips
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_CLIP_PARTE") ?? "v";
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "clips_" + Parte);
        static readonly List<string> log = new List<string>(); static int fallos;
        static void L(string t) { log.Add(t); Console.WriteLine(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(50); } return true; }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png"), ImageFormat.Png); } }
        static IEnumerable<Button> Bot(Control c) => c.Controls.OfType<Control>().SelectMany(k => (k is Button b ? new[] { b } : new Button[0]).Concat(Bot(k)));
        static Button B(Control c, string t) => Bot(c).FirstOrDefault(b => b.Text.Contains(t));

        // ---------- el «juego»: se pone blanco 150 ms cada 1,5 s y pita a la vez ----------
        class Juego : Form
        {
            readonly Timer t = new Timer { Interval = 5 }; readonly Stopwatch r = Stopwatch.StartNew(); long ant = -1; bool blanco; readonly System.Media.SoundPlayer sp; int k;
            public Juego()
            {
                FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ClientSize = new Size(1280, 720); Location = new Point(100, 100); Opacity = 0.01;   // fuera de la pantalla Windows no la dibuja: va dentro, pero no se ve ni se puede pulsar
                ShowInTaskbar = false; Text = "Juego: de/prueba"; BackColor = Color.Black; DoubleBuffered = true;
                var w = new MemoryStream(); var f = new BinaryWriter(w); int n = 48000 * 150 / 1000 * 4;
                f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n); f.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(48000); f.Write(192000); f.Write((short)4); f.Write((short)16); f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n);
                for (int i = 0; i < n / 4; i++) { var v = (short)(300 * Math.Sin(2 * Math.PI * 16000 * i / 48000.0 + .4)); f.Write(v); f.Write(v); }
                w.Position = 0; sp = new System.Media.SoundPlayer(w); sp.Load();
                t.Tick += (s, e) => { long c = r.ElapsedMilliseconds / 1500; bool b = r.ElapsedMilliseconds % 1500 < 150; if (c != ant) { ant = c; sp.Play(); } if (b != blanco) blanco = b; k++; Invalidate(); }; t.Start();
            }
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x20 | 0x80; return cp; } }
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
            protected override void OnShown(EventArgs e) { base.OnShown(e); SetWindowPos(Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); }
            protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(blanco ? Color.White : Color.Black); e.Graphics.FillRectangle(Brushes.DimGray, k * 7 % 1200, 600, 60, 60); e.Graphics.FillRectangle(Brushes.Black, 1276, 0, 4, 720); }
        }
        static byte[] Sacar(string clip, params string[] a)
        {
            using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, Util.Args(new[] { "-loglevel", "error", "-i", clip }.Concat(a).Concat(new[] { "pipe:1" }))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
            { var m = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(m); p.WaitForExit(); return m.ToArray(); }
        }
        /// cuándo empieza cada destello y cada pitido
        static (List<double> v, List<double> a) Marcas(string clip)
        {
            var v = new List<double>(); var img = Sacar(clip, "-vf", "crop=iw:ih/2:0:0,scale=4:4:flags=area,format=gray,fps=120", "-f", "rawvideo"); bool on = false;
            for (int i = 0; i < img.Length / 16; i++) { bool b = img[i * 16 + 5] > 128; if (b && !on && i > 0) v.Add(i / 120.0); on = b; }
            var a = new List<double>(); var s = Sacar(clip, "-map", "0:a", "-ac", "1", "-ar", "48000", "-f", "s16le"); int q = 240; on = false; double max = 0; var niv = new double[s.Length / 2 / q];
            for (int i = 0; i < niv.Length; i++) { double re = 0, im = 0; for (int k = 0; k < q; k++) { double x = BitConverter.ToInt16(s, (i * q + k) * 2), w = 2 * Math.PI * 16000 * k / 48000; re += x * Math.Cos(w); im += x * Math.Sin(w); } niv[i] = Math.Sqrt(re * re + im * im) / q; max = Math.Max(max, niv[i]); }
            int calla = 99; for (int i = 0; i < niv.Length; i++) { bool b = niv[i] > max * .4 && max > 5; if (b && calla > 40 && i > 0) a.Add(i * q / 48000.0); calla = b ? 0 : calla + 1; }
            L($"   pitido: nivel {max:0}"); return (v, a);
        }

        static async Task Video(VentanaPanel p)
        {
            var aj = App.Aj; var j = new Juego(); j.Show(); aj.ClipSeg = 15; aj.ClipFps = 60; aj.ClipCalidad = "720"; aj.ClipSiempre = false; aj.ClipAbrir = true; aj.ClipActivo = false; aj.ClipMicro = false;
            Ok(await Clips.Guardar() == null && Clips.UltimoAviso.Contains("apagados"), "apagado: lo dice y no guarda nada"); Tarjeta.Quitar();
            Clips.PruebaJugando = true; Clips.PruebaObjetivo = new Objetivo { Hwnd = j.Handle, Tam = j.ClientSize, Nombre = Clips.Limpio(j.Text) };
            int t0 = Environment.TickCount; Clips.Activar(true);
            Ok(await Esperar(() => Clips.Grabando, 20000), $"empieza a grabar la ventana en {(Environment.TickCount - t0) / 1000.0:0.0} s, con {Clips.ConQue}  {Clips.Problema}");
            Ok(await Esperar(() => Clips.Segundos > 18.5, 30000), "recuerda más de 15 s"); await Task.Delay(3500);
            Ok(Clips.Segundos < 19.5, $"pero no más de lo necesario: {Clips.Segundos:0.0} s, {Clips.Memoria >> 20} MB");
            var ffs = Process.GetProcessesByName("ffmpeg").Where(x => { try { return x.StartTime > DateTime.Now.AddMinutes(-2); } catch { return false; } }).ToList();
            var c0 = ffs.Sum(x => x.TotalProcessorTime.TotalMilliseconds); var y0 = Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds; await Task.Delay(4000);
            L($"   gasto: ffmpeg {(ffs.Sum(x => { x.Refresh(); return x.TotalProcessorTime.TotalMilliseconds; }) - c0) / 40:0.0} % de un núcleo, {ffs.Sum(x => x.WorkingSet64) >> 20} MB; c00lgui (con el juego de mentira) {(Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - y0) / 40:0.0} %");
            t0 = Environment.TickCount; var c = await Clips.Guardar(); L($"   guardado en {Environment.TickCount - t0} ms: {Clips.UltimoAviso}");
            Ok(c != null && File.Exists(c), "¡clipéalo! guarda el archivo: " + Path.GetFileName(c)); if (c == null) return;
            Ok(Path.GetFileName(c).StartsWith("Juego de prueba 20"), "con el nombre del juego, sin caracteres raros"); if (Tarjeta.Visible) Foto(Tarjeta.Ventana, "1_tarjeta");
            var i = Medio.Info(c); Ok(i.Dur >= 14.9 && i.Dur < 17 && i.W == 1280 && i.H == 720 && i.ACod == "aac", $"dura {i.Dur:0.00} s, {i.W}x{i.H}, {i.Fps:0.0} fps, {i.VCod}+{i.ACod}, {Util.Tam(i.Tam)}");
            var (v, a) = Marcas(c); L("   destellos: " + string.Join(" ", v.Select(x => x.ToString("0.000")))); L("   pitidos:   " + string.Join(" ", a.Select(x => x.ToString("0.000"))));
            var dif = v.Select(x => a.Count == 0 ? 9 : a.OrderBy(y => Math.Abs(y - x)).First() - x).ToList();
            Ok(v.Count >= 9, "se ven todos los destellos: " + v.Count); Ok(dif.Count > 0 && dif.All(x => x > -.05 && x < .13), $"imagen y sonido cuadran: de {dif.DefaultIfEmpty(9).Min() * 1000:0} a {dif.DefaultIfEmpty(9).Max() * 1000:0} ms");
            Ok(Clips.PorAbrir == 1 && Clips.UltimoAbierto == null, "jugando: el editor espera a que se cierre el juego");
            // «siempre»: la pantalla (solo en memoria: no se guarda ni se mira)
            Clips.PruebaObjetivo = null; aj.ClipSiempre = true; Clips.Rehacer(); Ok(await Esperar(() => Clips.Grabando && Clips.QueGraba == "Pantalla" && Clips.Segundos > 1.5, 12000), "SIEMPRE: graba la pantalla (solo en memoria). " + Clips.Problema);
            aj.ClipSiempre = false; Clips.Rehacer(); await Task.Delay(1500); Ok(!Clips.Grabando, "sin juego no graba nada");
            // vuelve el juego, con micro y si ffmpeg se muere
            Clips.PruebaObjetivo = new Objetivo { Hwnd = j.Handle, Tam = j.ClientSize, Nombre = "Juego de prueba" }; aj.ClipFps = 30;
            Ok(await Esperar(() => Clips.Segundos > 3, 12000), "vuelve a grabar"); var gr = Process.GetProcessesByName("ffmpeg").Where(x => { try { return x.StartTime > DateTime.Now.AddSeconds(-12); } catch { return false; } }).OrderByDescending(x => x.StartTime).FirstOrDefault(); gr?.Kill();
            Ok(await Esperar(() => !Clips.Grabando, 4000) && await Esperar(() => Clips.Segundos > 6, 25000), "si el motor se muere, vuelve solo");
            Tarjeta.Quitar(); aj.ClipAbrir = false; var c2 = await Clips.Guardar(); i = c2 == null ? new MedioInfo() : Medio.Info(c2); Ok(c2 != null && i.Dur > 5 && i.Dur < 13, $"con pocos segundos grabados guarda los que hay: {i.Dur:0.0} s"); Ok(Clips.PorAbrir == 1, "sin ABRIR EN EL EDITOR no se apunta para abrir");
            // la lista y Discord
            Clips.Mostrar(); await Esperar(() => B(Clips.Ventana, "EDITAR") != null, 3000); await Task.Delay(400); Clips.Ventana.Refresh(); Foto(Clips.Ventana, "2_ventana_grabando");
            Ok(Bot(Clips.Ventana).Count(b => b.Text == "EDITAR") == 2, "la lista enseña los 2 clips");
            B(Clips.Ventana, "DISCORD").PerformClick(); Ok(await Esperar(() => Clips.UltimoCopiado != null, 5000) && Clips.UltimoCopiado == c2, "Discord: uno pequeño se copia tal cual");
            var gordo = Path.Combine(Clips.Carpeta, "Gordo.mp4"); Sacar(c, "-t", "1", "-f", "null");
            using (var f = Process.Start(new ProcessStartInfo(Motor.Ff, Util.Args(new[] { "-y", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc2=s=1920x1080:r=60,noise=alls=40:allf=t", "-f", "lavfi", "-i", "sine", "-t", "12", "-c:v", "libx264", "-preset", "ultrafast", "-pix_fmt", "yuv420p", "-b:v", "40M", "-c:a", "aac", gordo })) { UseShellExecute = false, CreateNoWindow = true })) await Task.Run(() => f.WaitForExit());
            Clips.UltimoCopiado = null; Clips.ParaDiscord(gordo); Ok(await Esperar(() => Clips.UltimoCopiado != null, 60000), "Discord: uno gordo se encoge"); if (Clips.UltimoCopiado != null) { var g = Medio.Info(Clips.UltimoCopiado); Ok(g.Tam <= 20000000 && g.Tam > 12000000 && Math.Abs(g.Dur - 12) < .3, $"{Util.Tam(new FileInfo(gordo).Length)} → {Util.Tam(g.Tam)}, {g.W}x{g.H}, {g.Dur:0.0} s"); }
            // se cierra el juego: el clip aparece en el editor, puesto en la línea
            Clips.PruebaJugando = false; Clips.PruebaObjetivo = null; j.Close(); Ok(await Esperar(() => Clips.UltimoAbierto == c, 5000), "al cerrar el juego se abre en el editor"); 
            if (EditorNuevo.Disponible) { Ok(await Esperar(() => EditorNuevo.Vista != null, 15000), "el editor se abre"); string n = ""; for (int k = 0; k < 60 && n != "\"1\""; k++) { await Task.Delay(500); try { n = await EditorNuevo.Vista.Js("window.ED && document.body.dataset.listo ? String(ED.S.p.items.filter(i=>i.tipo==='video').length) : ''"); } catch { } } Ok(n.Trim('"') == "1", "y el clip ya está puesto en la línea: " + n); EditorNuevo.CerrarTodo(); }
            Clips.Activar(false); await Task.Delay(800); Ok(!Process.GetProcessesByName("ffmpeg").Any(x => { try { return x.MainModule.FileName == Motor.Ff && x.StartTime > Process.GetCurrentProcess().StartTime; } catch { return false; } }), "al apagarlo no queda ningún ffmpeg");
            var tmp = Path.Combine(Path.GetTempPath(), "c00lgui_clips"); Ok(!Directory.Exists(tmp) || Directory.GetFiles(tmp).Length == 0, "ni archivos a medias");
        }

        static string Json(bool nuevo)
        {
            string F(int d) => DateTime.Now.AddDays(d).ToString("yyyy-MM-dd") + " 23:59:00"; string u = Url;
            string J(int id, string t, string w, string pl, string fin, string url = null) => $"{{\"id\":{id},\"title\":\"{t}\",\"worth\":\"{w}\",\"thumbnail\":\"{u}/f{id}.jpg\",\"description\":\"x\",\"open_giveaway_url\":\"{url ?? u + "/open/" + id}\",\"end_date\":\"{fin}\",\"platforms\":\"{pl}\",\"type\":\"Game\"}}";
            var l = new List<string> { J(1, "Dungeon Clawler (Epic Games) Giveaway", "$14.99", "PC, Epic Games Store", F(1)), J(2, "Tom &amp; Jerry: el juego con el nombre larguísimo de verdad (Steam) Giveaway", "$6.99", "PC, Steam", F(12)), J(3, "Solo Móvil (Mobile) Giveaway", "$5.99", "Epic Games Store, Android, iOS", F(3)),
                J(4, "Dwarven Realms (Steam) Key Giveaway", "$9.99", "PC, Steam", "N/A"), J(5, "Caducado (GOG) Giveaway", "$9.99", "PC, GOG", F(-2)), J(6, "Trampa (Epic Games) Giveaway", "N/A", "PC, Epic Games Store", F(3), "https://malo.example/x"), J(7, "Clásico (GOG) Giveaway", "N/A", "PC, GOG, DRM-Free", F(0)) };
            if (nuevo) l.Insert(0, J(8, "Recién Salido (Epic Games) Giveaway", "$59.99", "PC, Epic Games Store", F(7))); return "[" + string.Join(",", l) + "]";
        }
        static string Url = "", respuesta = ""; static int pedidas;
        static void Servidor()
        {
            var t = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); t.Start(); int pu = ((IPEndPoint)t.LocalEndpoint).Port; t.Stop(); Url = "http://127.0.0.1:" + pu;
            var h = new HttpListener(); h.Prefixes.Add(Url + "/"); h.Start();
            Task.Run(() => { while (true) { var c = h.GetContext(); byte[] b; if (c.Request.Url.AbsolutePath == "/api") { pedidas++; if (respuesta == "") { c.Response.StatusCode = 503; b = new byte[0]; } else b = Encoding.UTF8.GetBytes(respuesta); }
                else using (var i = new Bitmap(300, 140)) using (var g = Graphics.FromImage(i)) using (var m = new MemoryStream()) { g.Clear(Color.FromArgb(30 + c.Request.Url.AbsolutePath.GetHashCode() & 127, 60, 140)); g.DrawString("FOTO " + c.Request.Url.AbsolutePath, SystemFonts.CaptionFont, Brushes.White, 20, 50); i.Save(m, ImageFormat.Jpeg); b = m.ToArray(); }
                try { c.Response.OutputStream.Write(b, 0, b.Length); c.Response.Close(); } catch { } } });
        }

        static async Task Juegos(VentanaPanel p)
        {
            Ok(Botones.DeSerie.Any(b => b.Abrir == "c00lgui:clips") && Botones.DeSerie.Any(b => b.Abrir == "c00lgui:juegos"), "botones Clips y Juegos gratis en los de serie");
            // un botones.txt viejo los gana una vez
            File.WriteAllText(App.Ruta("botones.txt"), "Editor | c00lgui:editor\r\nMío | notepad.exe\r\n"); App.Aj.BotonesV = 5; Ok(string.Join("|", Botones.Cargar().Select(b => b.Nombre)) == "Editor|Clips|Juegos gratis|Avísame si baja|¿A qué juego?|Traductor|¿Está caído?|Mío|Mi disco|Hablar|Windows sin anuncios|Letra flotante|Audio a texto|Foto sin ubicación|¿Contraseña robada?|¿Qué arranca?", "un botones.txt viejo los recibe junto al Editor"); 
            File.WriteAllText(App.Ruta("botones.txt"), "Mío | notepad.exe\r\n"); Ok(Botones.Cargar().Count == 1, "y si los quitas, no vuelven"); File.Delete(App.Ruta("botones.txt"));
            foreach (var o in new[] { "clipéalo", "guarda el clip", "juegos gratis", "abre los clips" }) Ok(Voz.Ordenes().Any(x => x.Frases.Contains(o)), "voz: «" + o + "»");
            Ok(Clips.EscribirTecla(Keys.Control | Keys.Alt | Keys.G) == "Ctrl+Alt+G" && Clips.EscribirTecla(Keys.G) == null && Clips.EscribirTecla(Keys.F8) == "F8" && Clips.EscribirTecla(Keys.Shift | Keys.W) == null && Clips.EscribirTecla(Keys.Alt | Keys.D5) == "Alt+5" && Clips.EscribirTecla(Keys.ControlKey | Keys.Control) == null, "teclas: valen las combinaciones y las F, no una letra sola");
            foreach (var t in new[] { "Ctrl+Alt+G", "F8", "Alt+5", "Ctrl+Mayús+Oemplus" }) { var (m, k) = Clips.LeerTecla(t); var todo = k | ((m & 1) != 0 ? Keys.Alt : 0) | ((m & 2) != 0 ? Keys.Control : 0) | ((m & 4) != 0 ? Keys.Shift : 0); Ok(Clips.EscribirTecla(todo) == t, "la tecla se guarda y se lee igual: " + t); }
            // sin internet
            await JuegosGratis.Vuelta(); Ok(JuegosGratis.Error != "" && JuegosGratis.UltimoAviso == null, "si la web falla, lo dice en la ventana y no molesta: " + JuegosGratis.Error); int pe = pedidas; await JuegosGratis.Vuelta(); Ok(pedidas == pe, "y no insiste cada minuto");
            respuesta = "{\"status\":0,\"status_message\":\"No active giveaways\"}"; await JuegosGratis.Mirar(); Ok(JuegosGratis.Error == "" && JuegosGratis.Todos.Count == 0, "«no hay regalos» no es un error");
            respuesta = Json(false); await JuegosGratis.Mirar(); L("   " + string.Join(" · ", JuegosGratis.Todos.Select(j => $"{j.Nombre} [{j.Tienda}{(j.Clave ? ", clave" : "")}] {j.Precio} {JuegosGratis.Acaba(j)}")));
            Ok(string.Join(",", JuegosGratis.Todos.Select(j => j.Id)) == "7,1,2,4", "fuera los de móvil, los caducados y las direcciones raras; primero lo que acaba antes, las claves al final");
            Ok(JuegosGratis.Todos[2].Nombre.StartsWith("Tom & Jerry") && JuegosGratis.Todos[1].Precio == "14,99 $" && JuegosGratis.Acaba(JuegosGratis.Todos[0]) == "acaba HOY" && JuegosGratis.Acaba(JuegosGratis.Todos[1]) == "acaba mañana", "nombres, precios y fechas bien");
            NoMolestar.Poner(0); Ok(JuegosGratis.Avisar() == null, "en «No molestar» no avisa"); NoMolestar.Quitar();
            Clips.PruebaJugando = true; Ok(JuegosGratis.Avisar() == null, "jugando no avisa"); Clips.PruebaJugando = false; Sentado.PruebaCompleta = "video"; Ok(JuegosGratis.Avisar() == null, "con un vídeo a pantalla completa tampoco"); Sentado.PruebaCompleta = "";
            await Esperar(() => !p.Ocupado, 8000); var av = JuegosGratis.Avisar(); L("   " + av); Ok(av != null && av.Contains("3 juegos gratis"), "la primera vez, un solo aviso con todos (sin las claves)"); await Task.Delay(500); if (Tarjeta.Visible) Foto(Tarjeta.Ventana, "1_tarjeta_varios");
            Ok(B(Tarjeta.Ventana, "VERLOS") != null, "con botón VERLOS"); Tarjeta.Quitar(); Ok(JuegosGratis.Avisar() == null, "no repite lo ya dicho");
            respuesta = Json(true); await JuegosGratis.Mirar(); await Esperar(() => !p.Ocupado, 8000); av = JuegosGratis.Avisar(); L("   " + av); Ok(av != null && av.Contains("Recién Salido está gratis en Epic Games"), "sale uno nuevo: avisa solo de ese"); await Task.Delay(400); Foto(Tarjeta.Ventana, "1_tarjeta_uno"); Foto(p, "1_panel_avisa");
            B(Tarjeta.Ventana, "IR A POR ÉL").PerformClick(); Ok(JuegosGratis.UltimoAbierto == Url + "/open/8" && !Tarjeta.Visible, "IR A POR ÉL abre su página y la tarjeta se va");
            App.Aj.JuegosAviso = false; File.Delete(Path.Combine(Path.Combine(Sal, "juegos"), "vistos.txt")); Ok(JuegosGratis.Avisar() == null, "con los avisos apagados, nada"); App.Aj.JuegosAviso = true;
            foreach (var n in new[] { "c00lgui", "SeaDrive", "Static Miku", "Kasane Teto" })
            {
                if (!App.Skins.ContainsKey(n)) { L("   no está " + n); continue; } if (p.SkinNombre != n) p.AplicarSkin(n); await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000);
                Herramientas.Abrir("juegos", null); Herramientas.Abrir("clips", null); JuegosGratis.Ventana.Location = new Point(-5000, 100); Clips.Ventana.Location = new Point(-4000, 100); await Task.Delay(500); foreach (var f in new[] { JuegosGratis.Ventana, Clips.Ventana }) f.Refresh();
                Foto(JuegosGratis.Ventana, "3_juegos_" + n.Replace(" ", "_")); Foto(Clips.Ventana, "3_clips_" + n.Replace(" ", "_"));
                Tarjeta.Poner(new Tarjeta.Datos { Titulo = "¡Juego gratis!", Texto = "Recién Salido\nEpic Games · antes 59,99 $ · acaba mañana", Foto = Path.Combine(Sal, "juegos", "8.jpg"), Botones = new (string, Action)[] { ("VER TODOS", null), ("IR A POR ÉL", null) } }); await Task.Delay(200); Foto(Tarjeta.Ventana, "3_tarjeta_" + n.Replace(" ", "_")); Tarjeta.Quitar();
            }
            var cv = Clips.Ventana; void Pulsa(Keys k) => typeof(Control).GetMethod("OnKeyDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(cv, new object[] { new KeyEventArgs(k) });
            B(cv, "Ctrl+Alt+G").Focus(); Bot(cv).First(b => b.Text == "Ctrl+Alt+G").PerformClick(); Pulsa(Keys.Escape); Ok(cv.Visible && App.Aj.ClipTecla == "Ctrl+Alt+G", "eligiendo tecla, Esc solo cancela"); Bot(cv).First(b => b.Text == "Ctrl+Alt+G").PerformClick(); Pulsa(Keys.G); Pulsa(Keys.F8); Ok(App.Aj.ClipTecla == "F8" && Bot(cv).Any(b => b.Text == "F8"), "y se cambia pulsando otra"); Pulsa(Keys.Escape); Ok(!cv.Visible, "después, Esc cierra la ventana"); Clips.Mostrar();
            using (var h = new System.Net.WebClient { Encoding = Encoding.UTF8 }) try { var real = h.DownloadString("https://www.gamerpower.com/api/filter?platform=epic-games-store.steam.gog&type=game"); var l = JuegosGratis.Leer(real); Ok(l.Count > 0, "la web de verdad se entiende: " + string.Join(" · ", l.Select(j => j.Nombre + " (" + j.Tienda + ", " + JuegosGratis.Acaba(j) + (j.Clave ? ", clave" : "") + ")"))); } catch (WebException ex) { L("   sin internet: " + ex.Message); }
            App.Aj.Tamano = 1.8; App.K = (float)(App.DpiBase * 1.8); Herramientas.Reescalar(); await Task.Delay(500); JuegosGratis.Ventana.Location = new Point(-5000, 100); Clips.Ventana.Location = new Point(-3500, 100); await Task.Delay(300); Foto(JuegosGratis.Ventana, "4_juegos_grande"); Foto(Clips.Ventana, "4_clips_grande");
            Ok(Bot(JuegosGratis.Ventana).Count(b => b.Text == "IR A POR ÉL") == 4, "a tamaño enorme siguen los 4 botones");
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) Directory.Delete(Sal, true); Directory.CreateDirectory(Sal); var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            Servidor();
            foreach (var (k, v) in new[] { ("EXE_CLIP_DIR", Path.Combine(Sal, "clips")), ("EXE_JUE_DIR", Path.Combine(Sal, "juegos")), ("EXE_JUE_URL", Url + "/api"), ("EXE_EDI_DIR", Path.Combine(Sal, "editor")), ("EXE_EDI_PRUEBA", "1"), ("EXE_VOZ_PRUEBA", "1"), ("EXE_UNICO", "EXE-prueba-clips-" + Parte), ("EXE_SENTADO_PRUEBA", "1") }) Environment.SetEnvironmentVariable(k, v);
            var guard = new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }.ToDictionary(a => Path.Combine(App.Raiz, a), a => Copia(Path.Combine(App.Raiz, a)));
            try
            {
                Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; App.Aj.Tamano = 1.2; App.K = (float)(App.DpiBase * 1.2);
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false;
                var reloj = new Timer { Interval = 300 };
                reloj.Tick += async (s, e) =>
                {
                    var cont = Bot(p).FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; reloj.Stop();
                    try { if (Parte == "j") await Juegos(p); else await Video(p); } catch (Exception ex) { Ok(false, "excepción: " + ex); }
                    try { Clips.CerrarTodo(); JuegosGratis.CerrarTodo(); EditorNuevo.CerrarTodo(); } catch (Exception ex) { Ok(false, "cerrar: " + ex.Message); }
                    L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos"); L($"FIN: {fallos} fallos"); p.Close(); Application.ExitThread();
                };
                p.Shown += (s, e) => reloj.Start(); Application.Run(p);
            }
            finally { foreach (var kv in guard) if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); Bandeja.Quitar(); }
        }
    }
}
