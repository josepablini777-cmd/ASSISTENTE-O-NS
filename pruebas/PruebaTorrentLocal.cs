// Torrents SIN internet: un tracker de mentira y otro aria2 que comparte, los dos en 127.0.0.1 (EXE_TOR_LOCAL=1). Partes (EXE_TORL_PARTE):
//  a = elegir archivos, bajar, motor congelado (no puede decir que ha fallado) y motor que se muere.   b = pausar y volver tras cerrar,
//      comprobar y arreglar, cancelar sin tocar lo que ya estaba.   c = no cabe, .torrent de más de 2 MB, magnet, lista de antes, 3 skins.
//  g = un archivo de 1,5 GB: cuánto tarda el motor en contestar mientras escribe, y que acaba bien.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe.Pruebas
{
    public static class PruebaTorrentLocal
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "torrentl"), Sem = Path.Combine(Sal, "semilla"), Baj = Path.Combine(Sal, "bajadas"), Parte = Environment.GetEnvironmentVariable("EXE_TORL_PARTE") ?? "a";
        static readonly List<string> log = new List<string>(); static int fallos, pTracker; static Process sem; static readonly HashSet<string> pares = new HashSet<string>();
        static void L(string t) { lock (log) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static Button Bot(Form f, string t) => f.Controls.OfType<Button>().First(b => b.Text.StartsWith(t));
        static FichaTor F(string nombre) => TorrentLista.Fichas.FirstOrDefault(f => f.Nombre == nombre);
        [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr h); [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr h);

        // ---------- hacer torrents ----------
        static byte[] B(string s) => Encoding.UTF8.GetBytes(s);
        static string Hacer(string nombre, (string ruta, long tam)[] archivos, int trozo, Func<long, byte[]> hash)   // devuelve la ruta del .torrent
        {
            var m = new MemoryStream(); void W(byte[] b) => m.Write(b, 0, b.Length); void S(string s) { var b = B(s); W(B(b.Length + ":")); W(b); }
            W(B("d")); S("announce"); S($"http://127.0.0.1:{pTracker}/announce"); S("info"); W(B("d"));
            if (archivos.Length > 1) { S("files"); W(B("l")); foreach (var a in archivos) { W(B("d")); S("length"); W(B($"i{a.tam}e")); S("path"); W(B("l")); foreach (var p in a.ruta.Split('\\')) S(p); W(B("ee")); } W(B("e")); } else { S("length"); W(B($"i{archivos[0].tam}e")); }
            S("name"); S(nombre); S("piece length"); W(B($"i{trozo}e")); S("pieces"); long tot = archivos.Sum(a => a.tam), n = (tot + trozo - 1) / trozo; W(B(n * 20 + ":")); for (long i = 0; i < n; i++) W(hash(i)); S("private"); W(B("i1e")); W(B("ee"));
            var r = Path.Combine(Sal, nombre + ".torrent"); File.WriteAllBytes(r, m.ToArray()); return r;
        }
        static string HacerDe(string nombre, int trozo, params (string ruta, int tam)[] l)   // con archivos de verdad en la semilla
        {
            var rnd = new Random(nombre.GetHashCode()); var todo = new MemoryStream();
            foreach (var (ruta, tam) in l) { var b = new byte[tam]; rnd.NextBytes(b); var p = l.Length > 1 ? Path.Combine(Sem, nombre, ruta) : Path.Combine(Sem, nombre); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllBytes(p, b); todo.Write(b, 0, tam); }
            var t = todo.ToArray(); using (var sha = SHA1.Create()) return Hacer(nombre, l.Select(x => (x.ruta, (long)x.tam)).ToArray(), trozo, i => sha.ComputeHash(t, (int)i * trozo, Math.Min(trozo, t.Length - (int)i * trozo)));
        }
        static bool Igual(string a, string b) => File.Exists(a) && File.Exists(b) && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        static void Tracker()
        {
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); pTracker = ((IPEndPoint)l.LocalEndpoint).Port;
            new Thread(() =>
            {
                while (true) try
                    {
                        using (var c = l.AcceptTcpClient()) using (var s = c.GetStream())
                        {
                            c.ReceiveTimeout = 2000; var b = new byte[8192]; int n = s.Read(b, 0, b.Length); var m = Regex.Match(Encoding.ASCII.GetString(b, 0, n), @"[?&]port=(\d+)"); if (m.Success) lock (pares) pares.Add(m.Groups[1].Value);
                            var ps = new List<byte>(); lock (pares) foreach (var p in pares) { int q = int.Parse(p); ps.AddRange(new byte[] { 127, 0, 0, 1, (byte)(q >> 8), (byte)q }); }
                            var cu = B("d8:intervali3e12:min intervali3e5:peers" + ps.Count + ":").Concat(ps).Concat(B("e")).ToArray(); var ca = B($"HTTP/1.1 200 OK\r\nContent-Length: {cu.Length}\r\nConnection: close\r\n\r\n"); s.Write(ca, 0, ca.Length); s.Write(cu, 0, cu.Length);
                        }
                    }
                    catch (IOException) { }
            }) { IsBackground = true }.Start();
        }
        static void Semilla(string limite, params string[] t)
        {
            sem = Process.Start(new ProcessStartInfo(Aria2.Exe, "--quiet=true --enable-dht=false --enable-dht6=false --bt-enable-lpd=false --enable-peer-exchange=false --seed-ratio=0.0 --bt-seed-unverified=true --check-integrity=false --max-concurrent-downloads=20 --bt-tracker-interval=3 --max-overall-upload-limit=" + limite + " --stop-with-process=" + Process.GetCurrentProcess().Id + " --dir=" + Util.Arg(Sem) + " " + string.Join(" ", t.Select(Util.Arg))) { UseShellExecute = false, CreateNoWindow = true });
        }
        static Process Motor2() => Process.GetProcessesByName("aria2c").First(x => x.Id != sem.Id && x.MainModule.FileName.Equals(Aria2.Exe, StringComparison.OrdinalIgnoreCase));

        static async Task ParteA(VentanaPanel p)
        {
            var tPack = HacerDe("Juego de prueba", 65536, ("datos\\grande.bin", Parte == "a" ? 26000000 : 900000), ("extras\\música.bin", 700000), ("léeme.txt", 300)); var tUno = HacerDe("pelicula.bin", 65536, ("pelicula.bin", 14000000)); var tMag = HacerDe("magnet.bin", 32768, ("magnet.bin", 500000));
            Semilla("1500K", tPack, tUno, tMag); Torrent.Mostrar(); var V = Torrent.Ventana; Ok(V.Left < -4000, "la ventana sale fuera de la pantalla en las pruebas"); await Task.Delay(300); Foto(V, "1_vacia");

            FichaTor u = null; if (Parte == "a")
            {
            // elegir archivos
            Torrent.Añadir(tPack); Ok(await Esperar(() => Torrent.Elige != null, 8000), "un torrent con varios archivos pregunta qué bajar"); var e = Torrent.Elige; var cl = e.Controls.OfType<CheckedListBox>().First(); Ok(cl.Items.Count == 3 && cl.CheckedItems.Count == 3, "salen los 3 archivos marcados");
            cl.SetItemChecked(1, false); await Task.Delay(200); Foto(e, "2_elegir"); Bot(e, "BAJAR").PerformClick(); var pk = F("Juego de prueba");
            Ok(await Esperar(() => pk.Estado == "bajando" && pk.Hecho > 1000000, 20000), "empieza a bajar"); await Task.Delay(1200); Foto(V, "3_bajando"); Ok(pk.Quiere == 26000300, "solo cuenta lo elegido (" + Util.Tam(pk.Quiere) + ")");

            // el fallo del usuario: el motor mudo mientras escribe
            var mo = Motor2(); NtSuspendProcess(mo.Handle); bool mudo = await Esperar(() => TorrentLista.Ocupado, 14000); Color c; Torrent.Refrescar(); var fr = Torrent.Frase(out c); Foto(V, "4_ocupado"); NtResumeProcess(mo.Handle);
            Ok(mudo && fr.StartsWith("Sigue bajando"), "motor mudo: dice «" + fr + "»"); Ok(TorrentLista.Fichas.Count == 1 && pk.Estado == "bajando", "y la lista sigue ahí"); Ok(await Esperar(() => !TorrentLista.Ocupado, 9000) && await Esperar(() => Torrent.Frase(out _).StartsWith("Bajando"), 4000), "en cuanto contesta el aviso se quita solo: «" + Torrent.Frase(out _) + "»");
            // el motor se muere
            Motor2().Kill(); await Task.Delay(300); Ok(await Esperar(() => pk.Gid != null && Aria2.Vivo && pk.Conexiones > 0 || pk.Acabado, 20000), "si el motor se cierra de golpe, vuelve a arrancar solo y sigue");
            Ok(await Esperar(() => pk.Acabado, 40000), "acaba (" + pk.Estado + " " + pk.Error + ")"); Ok(Igual(Path.Combine(Baj, "Juego de prueba", "datos\\grande.bin"), Path.Combine(Sem, "Juego de prueba", "datos\\grande.bin")) && Igual(Path.Combine(Baj, "Juego de prueba", "léeme.txt"), Path.Combine(Sem, "Juego de prueba", "léeme.txt")), "los elegidos son iguales al original");

            }
            if (Parte == "b")
            {
            // cerrar a medias y volver
            Torrent.Añadir(tUno); Ok(await Esperar(() => (u = F("pelicula.bin")) != null && u.Hecho > 3000000, 20000), "uno de un solo archivo empieza sin preguntar"); await TorrentLista.Pausar(u); await Task.Delay(1300); long h = u.Hecho; Ok(u.Estado == "pausa", "PAUSAR"); await TorrentLista.Seguir(u); Ok(await Esperar(() => u.Vel > 0 || u.Hecho > h, 15000), "SEGUIR");
            Torrent.Parar(); Ok(!Aria2.Vivo, "al salir se cierra el motor"); TorrentLista.Fichas.Clear(); typeof(TorrentLista).GetField("leida", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, false);
            Torrent.AlArrancar(); u = F("pelicula.bin"); Ok(TorrentLista.Fichas.Count == 1 && u != null, "al volver a abrir sigue en la lista"); Torrent.Mostrar(); V = Torrent.Ventana;
            Ok(await Esperar(() => u.Gid != null && u.Hecho >= h - 200000 && u.Vel > 0, 15000), $"sigue por donde iba ({Util.Tam(h)} → {Util.Tam(u.Hecho)})"); Ok(await Esperar(() => u.Acabado, 40000) && Igual(Path.Combine(Baj, "pelicula.bin"), Path.Combine(Sem, "pelicula.bin")), "y acaba bien");

            // comprobar y arreglar
            using (var fs = new FileStream(Path.Combine(Baj, "pelicula.bin"), FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) { fs.Position = 5000000; fs.Write(new byte[90000], 0, 90000); }
            Torrent.Elegir(u.Hash); Bot(V, "COMPROBAR").PerformClick(); await Task.Delay(400); Ok(await Esperar(() => u.Acabado && !u.Empezando, 40000) && Igual(Path.Combine(Baj, "pelicula.bin"), Path.Combine(Sem, "pelicula.bin")), "COMPROBAR arregla un archivo estropeado");

            File.WriteAllText(Path.Combine(Baj, "otra cosa.txt"), "mía");
            // cancelar no borra lo que ya estaba; nunca escribe encima de otro
            await TorrentLista.Quitar(u, false); Ok(File.Exists(Path.Combine(Baj, "pelicula.bin")), "QUITAR DE LA LISTA deja el archivo"); File.WriteAllText(Path.Combine(Baj, "pelicula.bin"), "mis notas"); Torrent.Añadir(tUno); Ok(await Esperar(() => F("pelicula.bin")?.Estado == "error", 8000) && File.ReadAllText(Path.Combine(Baj, "pelicula.bin")) == "mis notas", "no escribe encima de un archivo tuyo: " + F("pelicula.bin")?.Error);
            u = F("pelicula.bin"); Torrent.Elegir(u.Hash); await Task.Delay(1200); Foto(V, "5_fallo"); await TorrentLista.Quitar(u, true); Ok(File.Exists(Path.Combine(Baj, "pelicula.bin")), "y al quitarlo tampoco lo borra"); File.Delete(Path.Combine(Baj, "pelicula.bin"));
            Torrent.Añadir(tUno); await Esperar(() => (u = F("pelicula.bin")) != null && u.Hecho > 500000, 20000); Torrent.Elegir(u.Hash); await Task.Delay(1100); var bq = Bot(V, "CANCELAR"); bq.PerformClick(); await Task.Delay(200); Ok(bq.Text.StartsWith("¿SEGURO") && F("pelicula.bin") != null, "CANCELAR pregunta antes"); Foto(V, "6_cancelar"); bq.PerformClick();
            Ok(await Esperar(() => F("pelicula.bin") == null, 10000), "el segundo clic la cancela"); await Task.Delay(1800); Ok(!Directory.GetFiles(Baj, "pelicula*").Any() && File.Exists(Path.Combine(Baj, "otra cosa.txt")), "borra lo bajado a medias y nada más");

            }
            if (Parte != "c") return;
            // no cabe / .torrent de más de 2 MB
            var cero = new byte[20]; var gordo = Hacer("Juego enorme", new[] { ("a.bin", 190L << 30), ("b.bin", 20L << 30) }, 1 << 20, i => cero); Ok(new FileInfo(gordo).Length > 4000000, "un .torrent de 4 MB (210 GB)"); Torrent.Añadir(gordo); Ok(await Esperar(() => Torrent.Elige != null, 8000), "lo abre"); await Task.Delay(300);
            var aviso = Torrent.Elige.Controls.OfType<Label>().Select(x => x.Text).FirstOrDefault(x => x.StartsWith("No cabe")); Ok(aviso != null || TorrentLista.Libre(Baj) > 212L << 30, "avisa ANTES de que no cabe: " + aviso); Foto(Torrent.Elige, "7_no_cabe"); Bot(Torrent.Elige, "BAJAR").PerformClick(); await Task.Delay(300); Ok(aviso == null || F("Juego enorme").Estado == "elegir", "y no deja empezar"); Torrent.Elige?.Close(); await TorrentLista.Quitar(F("Juego enorme"), false);
            try { Aria2.Arrancar(); var g = (await Aria2.Rpc("addTorrent", Convert.ToBase64String(File.ReadAllBytes(gordo)), new object[0], new Dictionary<string, object> { ["pause"] = "true", ["dir"] = Baj }))?.ToString(); Ok(g != null, "el motor acepta el .torrent de 4 MB"); await Aria2.Fuera(g); } catch (Exception ex) { Ok(false, "el motor acepta el .torrent de 4 MB: " + ex.Message); }

            // magnet
            var mt = MetaTor.Leer(File.ReadAllBytes(tMag)); Torrent.Añadir($"magnet:?xt=urn:btih:{mt.Hash}&dn=magnet.bin&tr=http%3A%2F%2F127.0.0.1%3A{pTracker}%2Fannounce"); await Task.Delay(500); Foto(V, "8_magnet"); Ok(await Esperar(() => F("magnet.bin")?.Acabado == true, 30000) && Igual(Path.Combine(Baj, "magnet.bin"), Path.Combine(Sem, "magnet.bin")), "un magnet: pide los datos y baja (" + F("magnet.bin")?.Estado + " " + F("magnet.bin")?.Error + ")");
            Torrent.Añadir("magnet:?xt=urn:btih:0123456789abcdef0123456789abcdef01234567&dn=nadie+lo+tiene"); await Task.Delay(1500); await Task.Delay(4000); Ok(F("nadie lo tiene")?.Estado == "info", "un magnet sin nadie se queda pidiendo datos (" + F("nadie lo tiene")?.Error + ")");
            Ok(MetaTor.Leer(File.ReadAllBytes(tPack)).Privado, "reconoce los torrents privados"); try { MetaTor.Leer(B("esto no es")); Ok(false, "archivo falso"); } catch (InvalidDataException) { Ok(true, "un archivo que no es un torrent se rechaza"); }

            // la sesión de las versiones de antes
            File.WriteAllText(Path.Combine(Aria2.Datos, "sesion.txt"), "magnet:?xt=urn:btih:aaaaaaaaaabbbbbbbbbbccccccccccdddddddddd&dn=de+antes\n gid=0123456789abcdef\n dir=" + Baj.Replace('\\', '/') + "\n"); typeof(TorrentLista).GetField("leida", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, false); TorrentLista.Leer(); Ok(F("de antes") != null, "lo que quedó a medias con la versión de antes pasa a la lista");

            // capturas
            Torrent.Añadir(tUno); await Esperar(() => F("pelicula.bin")?.Hecho > 2000000, 20000); u = F("pelicula.bin");
            foreach (var s in new[] { "c00lgui", "SeaDrive", "Static Miku" }) { Ok(F("nadie lo tiene").Estado == "info", "el magnet sin nadie sigue pidiendo datos"); p.AplicarSkin(s); await Esperar(() => p.SkinNombre == s && !p.Ocupado && !p.IntroActiva, 10000); Torrent.Elegir(u.Hash); await Task.Delay(1000); Foto(V, "9_" + s.Replace(' ', '_')); }
            Bot(V, "OPCIONES").PerformClick(); await Task.Delay(300); Foto(V, "10_opciones"); var op = V.Controls.OfType<System.Windows.Forms.Panel>().First(x => x.Controls.Count > 8); op.Controls.OfType<Button>().First(b => b.Text == "200 KB/s").PerformClick(); await Task.Delay(500);
            var go = await Aria2.Rpc("getGlobalOption") as Dictionary<string, object>; Ok(go["max-overall-upload-limit"].ToString() == "204800", "el límite de subida llega al motor");
        }

        static async Task ParteG(VentanaPanel p)
        {
            const long T = 1536L << 20; const int tr = 4 << 20; byte[] h; using (var sha = SHA1.Create()) h = sha.ComputeHash(new byte[tr]); var t = Hacer("dato.bin", new[] { ("dato.bin", T) }, tr, i => h); var r = Path.Combine(Sem, "dato.bin");
            Directory.CreateDirectory(Sem); File.Create(r).Dispose(); Process.Start(new ProcessStartInfo("fsutil", "sparse setflag " + Util.Arg(r)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }).WaitForExit(); using (var fs = File.OpenWrite(r)) fs.SetLength(T);
            Semilla("0", t); Torrent.Mostrar(); Torrent.Añadir(t); await Esperar(() => F("dato.bin") != null, 5000); var f = F("dato.bin"); double peor = 0; bool ocup = false; int t0 = Environment.TickCount;
            while (!f.Acabado && f.Estado != "error" && Environment.TickCount - t0 < 75000) { var sw = Stopwatch.StartNew(); if (Aria2.Vivo) try { await Aria2.Rpc("getGlobalStat"); } catch { } peor = Math.Max(peor, sw.Elapsed.TotalSeconds); ocup |= TorrentLista.Ocupado; await Task.Delay(100); }
            Ok(f.Acabado, $"1,5 GB en {(Environment.TickCount - t0) / 1000.0:0.0} s ({f.Estado} {f.Error})"); Ok(peor < 3 && !ocup, $"lo más que tarda el motor en contestar: {peor:0.00} s"); await Task.Delay(1500);
            var d = Path.Combine(Baj, "dato.bin"); Ok(File.Exists(d) && new FileInfo(d).Length == T, "el archivo está entero"); L("  sigue marcado como «hueco»: " + ((File.GetAttributes(d) & FileAttributes.SparseFile) != 0)); Foto(Torrent.Ventana, "g_acabado");
        }

        static async Task Pasos(VentanaPanel p)
        {
            try { await (Parte == "g" ? ParteG(p) : ParteA(p)); } catch (Exception ex) { Ok(false, "excepción: " + ex); }
            finally
            {
                try { Torrent.Parar(); } catch (Exception ex) { L("parar: " + ex.Message); } try { sem?.Kill(); } catch { } await Task.Delay(700); foreach (var d in new[] { Sem, Baj }) try { Directory.Delete(d, true); } catch (Exception ex) { L("borrar: " + ex.Message); }
                Ok(!Process.GetProcessesByName("aria2c").Any(x => { try { return x.MainModule.FileName.StartsWith(Aria2.Dir, StringComparison.OrdinalIgnoreCase); } catch { return false; } }), "no queda ningún motor abierto");
                var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); L(File.Exists(er) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(er) : "0 errores internos"); L($"FIN: {fallos} fallos"); p.Close(); Application.ExitThread();
            }
        }

        [STAThread]
        public static void Main()   // solo en carpeta aislada (torrent.sh): escribe skin.txt y ajustes.txt al lado del exe
        {
            Directory.CreateDirectory(Baj); Directory.CreateDirectory(Sem); Environment.SetEnvironmentVariable("EXE_TOR_LOCAL", "1"); Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Sal, "datos")); Tracker();
            Programa.Iniciar(); var a = App.Aj; a.Sonido = false; a.Posicion = false; a.Intros = false; a.Guia = true; a.Invitados = false; a.Charla = "nunca"; a.TorCarpeta = Baj; a.TorCompartir = 0; a.TorLimite = a.TorSubida = 0; File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var re = new Timer { Interval = 300 };
            re.Tick += (s, e) => { var c = p.Controls.OfType<Control>().SelectMany(x => new[] { x }.Concat(x.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (c != null) { c.PerformClick(); return; } if (!ya && !p.Ocupado && !p.IntroActiva) { ya = true; re.Stop(); _ = Pasos(p); } };
            p.Shown += (s, e) => re.Start(); Application.Run(p); Bandeja.Quitar();
        }
    }
}
