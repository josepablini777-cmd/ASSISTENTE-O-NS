// Prueba de «Mi disco». Partes (EXE_DISCO_PARTE): a = cuentas, qué se puede borrar y borrar (disco y Papelera de mentira);
// p = manda UN archivito nuestro a la Papelera de verdad (no va de serie); f = fotos de cada pestaña con varias skins y tamaños; r = mira el disco de verdad SOLO LEYENDO (fotos en %TEMP%, nunca al repo).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaDisco
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "disco"), F = Environment.GetEnvironmentVariable("EXE_DISCO_FALSO") ?? Path.Combine(Path.GetTempPath(), "falso");
        static readonly List<string> log = new List<string>(); static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = App.Ahora + ms; while (!c()) { if (App.Ahora > t) return false; await Task.Delay(50); } return true; }
        static void Foto(string n) { var f = MiDisco.Ventana; f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static string A(string r, double mb, int dias = 0) { var p = F + "\\" + r; Directory.CreateDirectory(Path.GetDirectoryName(p)); using (var s = File.Create(p)) s.SetLength((long)(mb * 1048576)); var d = DateTime.Now.AddDays(-dias); File.SetCreationTime(p, d); File.SetLastWriteTime(p, d); return p; }
        static MiDisco.ListaDisco Lista => MiDisco.Ventana.Controls.OfType<MiDisco.ListaDisco>().First();
        static Button Bot(string t) => MiDisco.Ventana.Controls.OfType<Button>().First(b => b.Text.Contains(t));
        static void Clic(string t) => typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Bot(t), new object[] { EventArgs.Empty });
        /// pulsa en la fila de verdad, por sus coordenadas
        static void Fila(string t, bool boton)
        {
            var l = Lista; int i = l.Filas.FindIndex(f => f.T.Contains(t)); if (i < 0) { Ok(false, "no hay fila " + t); return; }
            var r = boton ? l.Boton(i) : l.Hueco(i); float x = boton ? r.X + 20 : 60, y = r.Y + r.Height / 2;
            typeof(Control).GetMethod("OnMouseDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(l, new object[] { new MouseEventArgs(MouseButtons.Left, 1, (int)(x * App.K), (int)(y * App.K) + l.AutoScrollPosition.Y, 0) });
        }
        static bool Cerca(long a, double mb) => Math.Abs(a - mb * 1048576) < 4096;
        static void Crear()
        {
            Directory.CreateDirectory(F); var st = @"Program Files (x86)\Steam\steamapps\";
            A(st + @"common\Dinosaurios\juego.pak", 60); A(st + @"common\Naves\datos.bin", 12); A(st + @"workshop\content\11\mod.pak", 8); A(@"Program Files\Cosa\cosa.dll", 5);
            void Acf(string id, string n, string d, int dias) => File.WriteAllText(F + "\\" + st + "appmanifest_" + id + ".acf", "\"AppState\"\n{\n\t\"appid\"\t\t\"" + id + "\"\n\t\"name\"\t\t\"" + n + "\"\n\t\"installdir\"\t\t\"" + d + "\"\n\t\"LastPlayed\"\t\t\"" + (dias < 0 ? 0 : DateTimeOffset.Now.AddDays(-dias).ToUnixTimeSeconds()) + "\"\n}\n");
            Acf("11", "Dinosaurios: el juego con el nombre más largo que se le ha ocurrido a nadie", "Dinosaurios", 200); Acf("22", "Naves", "Naves", 2);
            A(@"Windows\System32\algo.dll", 20); A(@"Windows\peli.mp4", 2); A(@"XboxGames\Coches\c.exe", 6); A(@"Users\otro\suyo.mp4", 3);
            var u = @"Users\jugador\"; A(u + @"Videos\partida.mp4", 14, 40); A(u + @"Videos\serie\cap1.mkv", 7, 3); A(u + @"Pictures\foto.png", 2); A(u + @"Downloads\viejo.zip", 9, 400); A(u + @"Downloads\nuevo.exe", 4); A(u + @"Downloads\carpeta\dentro.iso", 6, 50); A(u + @"Documents\trabajo.docx", 1.5);
            A(u + @"AppData\Local\Temp\resto\viejo.tmp", 3, 30); A(u + @"AppData\Local\Temp\hoy.tmp", 1); A(u + @"AppData\Roaming\.minecraft\mundo.dat", 3); A(u + @"OneDrive\nube.mp4", 2);
            A(@"Cosas\copia.bak", 5, 500); File.SetAttributes(A("pagefile.sys", 4), FileAttributes.System | FileAttributes.Hidden);
            if (Environment.GetEnvironmentVariable("EXE_DISCO_PARTE") == "e")
            {
                Mundo(@"Castillos\datos\mundo.pak", 60, 1, true); Mundo(@"Castillos\datos\musica.ogg", 5, 2, false); Mundo(@"Castillos\ruido.bin", 6, 3, false); File.WriteAllText(F + "\\" + st + @"common\Castillos\leeme.txt", "hola"); Mundo(@"Apretado\todo.bin", 30, 4, false); Mundo(@"Rayos\a.pak", 8, 5, true); File.WriteAllText(F + "\\" + st + @"common\Rayos\dstorage.dll", "x"); Mundo(@"Tiros\a.pak", 7, 6, true); Directory.CreateDirectory(F + "\\" + st + @"common\Tiros\EasyAntiCheat"); Mundo(@"Medio\a.pak", 6, 7, true);
                Acf("33", "Castillos", "Castillos", 3); Acf("44", "Apretado", "Apretado", 3); Acf("55", "Rayos", "Rayos", 3); Acf("66", "Tiros", "Tiros", 3); Acf("77", "Medio", "Medio", 3); var am = F + "\\" + st + "appmanifest_77.acf"; File.WriteAllText(am, File.ReadAllText(am).Replace("\"installdir\"", "\"StateFlags\"\t\t\"1026\"\n\t\"installdir\""));
            }
            Process.Start(new ProcessStartInfo("cmd.exe", "/c mklink /J \"" + F + "\\atajo\" \"" + F + "\\Windows\"") { CreateNoWindow = true, UseShellExecute = false }).WaitForExit();
        }
        static async Task Cuentas()
        {
            var r = MiDisco.Res; string U = F + @"\Users\jugador";
            Ok(Cerca(r.De(Disco.Clase.Juegos), 89), "juegos 89 MB: " + Util.Tam(r.De(Disco.Clase.Juegos))); Ok(Cerca(r.De(Disco.Clase.Windows), 26), "Windows 26 MB, con el pagefile y, sin contar el atajo: " + Util.Tam(r.De(Disco.Clase.Windows))); Ok(Cerca(r.De(Disco.Clase.Programas), 9), "programas 9 MB: " + Util.Tam(r.De(Disco.Clase.Programas)));
            Ok(Cerca(r.Raiz.Videos, 26), "vídeos 26 MB: " + Util.Tam(r.Raiz.Videos)); Ok(Cerca(r.Raiz.Fotos, 2), "fotos"); Ok(Disco.Buscar(r.Raiz, F + @"\atajo") == null, "no entra en el atajo");
            var d = r.Juegos.First(j => j.Nombre.StartsWith("Dino")); Ok(Cerca(d.Tam, 68) && d.Jugado != null && (DateTime.Now - d.Jugado.Value).TotalDays > 199 && r.Juegos[0] == d, "el juego suma sus mods y dice cuándo se jugó");
            foreach (var x in new[] { @"\Windows\System32\algo.dll", @"\Windows", "", @"\Program Files\Cosa", @"\Program Files (x86)\Steam\steamapps\common\Naves\datos.bin", @"\XboxGames\Coches", @"\Users", @"\Users\jugador", @"\Users\jugador\Downloads", @"\Users\jugador\AppData\Local\Temp\hoy.tmp", @"\Users\jugador\AppData", @"\Users\jugador\OneDrive\nube.mp4", @"\Users\otro\suyo.mp4", @"\atajo", @"\Users\jugador\Videos\..\..\..\Windows\peli.mp4", @"\Users\jugador\no_existe.txt" }) Ok(!Disco.SePuede(F + x) && !Disco.APapelera(F + x, IntPtr.Zero), "NO se puede borrar «" + x + "»: " + Disco.PorQueNo(F + x));
            foreach (var x in new[] { @"\Users\jugador\Videos\partida.mp4", @"\Users\jugador\Videos\serie", @"\Users\jugador\Downloads\carpeta", @"\Cosas" }) Ok(Disco.SePuede(F + x), "sí se puede: " + x + " " + Disco.PorQueNo(F + x));
            // archivos grandes
            Clic("ARCHIVOS GRANDES"); Ok(!Lista.Filas.Any(f => f.T == "juego.pak" || f.T == "algo.dll") && Lista.Filas.Any(f => f.T == "partida.mp4"), "GRANDES: solo lo tuyo"); Clic("SOLO VÍDEOS"); Ok(Lista.Filas.Where(f => !f.Cab).All(f => Disco.EsVideo(f.T)), "SOLO VÍDEOS");
            Fila("nube.mp4", false); Ok(MiDisco.Elegidos.Count == 0, "lo de OneDrive no se puede marcar"); Fila("partida.mp4", false); Ok(MiDisco.Elegidos.Count == 1 && Bot("BORRAR 1 COSA") != null, "marcar uno: " + Bot("BORRAR").Text);
            Clic("BORRAR 1"); Ok(File.Exists(U + @"\Videos\partida.mp4") && Bot("¿SEGURO?") != null, "el primer clic solo pregunta"); Fila("cap1.mkv", false); Ok(Bot("BORRAR 2 COSAS") != null && File.Exists(U + @"\Videos\partida.mp4"), "si cambias lo elegido, vuelve a preguntar"); Fila("cap1.mkv", false);
            Clic("BORRAR 1"); Clic("¿SEGURO?"); Ok(await Esperar(() => !File.Exists(U + @"\Videos\partida.mp4") && MiDisco.Elegidos.Count == 0, 5000), "el segundo lo manda a la Papelera"); await Task.Delay(300);
            Ok(File.Exists(U + @"\Videos\serie\cap1.mkv"), "lo no elegido sigue"); Ok(Cerca(r.Raiz.Videos, 12), "las cuentas bajan"); Ok(!Lista.Filas.Any(f => f.T == "partida.mp4"), "ya no sale"); Ok(Bot("VACIAR PAPELERA").Visible, Bot("VACIAR").Text); Foto("a_borrado");
            // descargas
            Clic("DESCARGAS"); Clic("MÁS DE 1 MES"); Ok(Lista.Filas.Count(f => !f.Cab) == 2, "de más de 1 mes: viejo.zip y carpeta"); Clic("MÁS DE 1 AÑO"); Ok(Lista.Filas.Count(f => !f.Cab) == 1, "de más de 1 año: viejo.zip"); Clic("TODO"); Ok(Lista.Filas.Count(f => !f.Cab) == 3, "todo: 3");
            // dentro de una carpeta elegida no se cuenta dos veces
            Fila("carpeta", false); MiDisco.Elegidos[U + @"\Downloads\carpeta\dentro.iso"] = 6 << 20; Fila("viejo.zip", false); Ok(Bot("BORRAR 2 COSAS").Text.Contains(Util.Tam(15L << 20)), "carpeta + lo de dentro = una vez: " + Bot("BORRAR").Text);
            using (File.Open(U + @"\Downloads\viejo.zip", FileMode.Open, FileAccess.Read, FileShare.None)) { Clic("BORRAR 2"); Clic("¿SEGURO?"); await Esperar(() => MiDisco.Elegidos.Count == 0, 5000); await Task.Delay(400); Ok(File.Exists(U + @"\Downloads\viejo.zip") && !Directory.Exists(U + @"\Downloads\carpeta"), "lo que está abierto se queda y lo dice"); Foto("a_abierto"); }
            // carpetas
            Clic("CARPETAS"); Ok(Lista.Filas.Any(f => f.T == "Windows" && !f.Marcable && f.Sub.Contains("no se borra")), "Windows sale y dice que no se borra"); Fila("Cosas", true); Ok(Lista.Filas[0].T.Contains("Cosas") && Lista.Filas.Any(f => f.T == "copia.bak" && f.Marcable), "ENTRAR en una carpeta"); Clic("VOLVER"); Clic("MI CARPETA"); Ok(Lista.Filas[0].T.Contains("jugador"), "MI CARPETA");
            // juegos: no se borran, se abre su desinstalador
            Clic("JUEGOS"); Fila("Naves", true); Ok(MiDisco.UltimoAbierto == "steam://uninstall/22" && Directory.Exists(F + @"\Program Files (x86)\Steam\steamapps\common\Naves"), "DESINSTALAR abre Steam: " + MiDisco.UltimoAbierto); Ok(Lista.Filas.All(f => !f.Marcable), "los juegos no se marcan");
            // limpiar
            Clic("LIMPIAR"); await Esperar(() => Lista.Filas.Any(f => f.T.StartsWith("Archivos temp") && f.Boton == "BORRAR"), 4000); var tmp = Disco.Temporal; Fila("Archivos temp", true); Ok(File.Exists(tmp + @"\resto\viejo.tmp"), "temporales: el primer clic pregunta"); Fila("Archivos temp", true); await Esperar(() => !File.Exists(tmp + @"\resto\viejo.tmp"), 4000); Ok(!File.Exists(tmp + @"\resto\viejo.tmp") && File.Exists(tmp + @"\hoy.tmp"), "se va el viejo y se queda el de hoy"); await Task.Delay(300);
            var pp = Environment.GetEnvironmentVariable("EXE_DIS_PAPELERA"); Clic("VACIAR PAPELERA"); Ok(Directory.Exists(pp), "vaciar: el primer clic pregunta"); Clic("¿SEGURO?"); Ok(await Esperar(() => !Directory.Exists(pp), 4000), "el segundo la vacía"); await Task.Delay(300); Ok(!MiDisco.Ventana.Controls.OfType<Button>().Any(b => b.Visible && b.Text.Contains("PAPELERA (")), "y el botón se va");
            Ok(File.Exists(F + @"\Windows\System32\algo.dll") && File.Exists(F + @"\Program Files\Cosa\cosa.dll") && File.Exists(F + @"\Cosas\copia.bak"), "todo lo demás sigue");
        }
        /// REPETIDOS (28/12/2026)
        static async Task Rep()
        {
            var u = F + @"\Users\jugador\"; void Con(string r, int semilla, int dias, int mb = 2) { var p = u + r; Directory.CreateDirectory(Path.GetDirectoryName(p)); var b = new byte[mb << 20]; new Random(semilla).NextBytes(b); File.WriteAllBytes(p, b); var d = DateTime.Now.AddDays(-dias); File.SetCreationTime(p, d); File.SetLastWriteTime(p, d); }
            Con(@"Downloads\video.mp4", 1, 50, 6); Con(@"Downloads\video (1).mp4", 1, 60, 6); Con(@"Videos\mi video.mp4", 1, 2, 6); Con(@"Pictures\a.png", 2, 5); Con(@"Pictures\a - copia.png", 2, 9); Con(@"Pictures\b.png", 3, 5);   // b: mismo tamaño, otro contenido
            var x = new byte[3 << 20]; Con(@"Music\c.wav", 4, 1, 3); var y = File.ReadAllBytes(u + @"Music\c.wav"); y[1500000]++; File.WriteAllBytes(u + @"Music\d.wav", y);   // solo cambia un número en medio
            Con(@"Documents\Juego\juego.exe", 5, 1); Con(@"Documents\Juego\copia.exe", 5, 1); Con(@"Documents\Juego\a.dll", 5, 1); Con(@"AppData\Local\q.bin", 1, 1, 6);
            MiDisco.Ir("repetidos"); Ok(Lista.Filas.Any(f => f.Boton == "BUSCAR"), "la pestaña explica y espera"); Foto("rep0"); Fila("lo mismo guardado", true); Ok(await Esperar(() => !MiDisco.BuscandoRep, 20000), "busca"); await Task.Delay(100); foreach (var f in Lista.Filas) L("      " + f.T + "   " + f.Sub.Replace(F, "") + (f.Marcable ? "  [ ]" : ""));
            var l = Lista.Filas; Ok(l.Count(f => f.Marcable) == 3 && l.Any(f => f.T == "mi video.mp4" && !f.Marcable) && l.Any(f => f.T == "a.png" && !f.Marcable), "se queda el que no parece copia"); Ok(!l.Any(f => f.T.Contains("d.wav") || f.T.Contains("b.png") || f.T.Contains("exe")), "ni parecidos ni programas"); Foto("rep1");
            Fila("mi video", false); Ok(MiDisco.Elegidos.Count == 0, "el que se queda no se puede marcar"); Clic("MARCAR LAS COPIAS"); Ok(MiDisco.Elegidos.Count == 3 && Bot("BORRAR 3") != null, "marca las tres"); Foto("rep2"); Clic("BORRAR 3"); Clic("¿SEGURO?"); Ok(await Esperar(() => MiDisco.Elegidos.Count == 0 && !File.Exists(u + @"Downloads\video.mp4"), 6000), "a la Papelera"); await Task.Delay(400);
            Ok(File.Exists(u + @"Videos\mi video.mp4") && File.Exists(u + @"Pictures\a.png") && File.Exists(u + @"Pictures\b.png") && File.Exists(u + @"Documents\Juego\copia.exe"), "queda uno de cada"); Ok(Lista.Filas.Any(f => f.T.StartsWith("No tienes")), "ya no hay: " + Lista.Filas[0].T); Foto("rep3");
        }
        /// ENCOGER JUEGOS (29/12/2026), con juegos inventados. EXE_DIS_GORDO = MB de un archivo grande para probar PARAR
        static string Huella(string d) { using (var s = System.Security.Cryptography.SHA256.Create()) return string.Join("|", Directory.GetFiles(d, "*", SearchOption.AllDirectories).OrderBy(x => x).Select(x => Path.GetFileName(x) + File.GetLastWriteTimeUtc(x).Ticks + BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(x))))); }
        static void Mundo(string r, int mb, int semilla, bool facil)
        {
            var p = F + @"\Program Files (x86)\Steam\steamapps\common\" + r; Directory.CreateDirectory(Path.GetDirectoryName(p)); var az = new Random(semilla); var b = new byte[1 << 20]; using (var f = File.Create(p)) for (int i = 0; i < mb; i++) { az.NextBytes(b); if (facil) for (int k = 0; k < b.Length; k++) if (k % 8 > 2) b[k] = (byte)(k >> 9); f.Write(b, 0, b.Length); }
        }
        static async Task Enc()
        {
            var com = F + @"\Program Files (x86)\Steam\steamapps\common\"; MiDisco.Ir("juegos"); Foto("enc0"); long antes = MiDisco.Res.De(Disco.Clase.Juegos);
            Clic("ENCOGER JUEGOS"); Ok(await Esperar(() => !MiDisco.MirandoEnc, 20000), "mira los juegos"); await Task.Delay(100); foreach (var f in Lista.Filas) L("      " + f.T + "   " + f.Sub + "   " + (f.Tam >= 0 ? Util.Tam(f.Tam) : "") + "   [" + f.Boton + "]"); Foto("enc1");
            string No(string n) => MiDisco.Fichas.First(f => f.J.Nombre == n).No; Encoger.Ficha Fi() => MiDisco.Fichas.First(f => f.J.Nombre == "Castillos");
            Ok(No("Rayos").Contains("DirectStorage") && No("Tiros").Contains("antitrampas") && No("Medio").Contains("actualizando") && No("Coches").Contains("Xbox") && No("Minecraft") != "", "los que no se tocan, y por qué"); Ok(Lista.Filas.Where(f => f.Boton != null).All(f => f.T == "Castillos" || f.T.StartsWith("Dino") || f.T == "Naves"), "solo hay botón en los que valen"); Ok(!MiDisco.Fichas.First(f => f.J.Nombre == "Apretado").Merece, "uno que ya viene apretado no se ofrece");
            var h = Huella(com + "Castillos"); long puede = Fi().Puede; Fila("Castillos", true); await Task.Delay(120); Foto("enc2"); Ok(await Esperar(() => MiDisco.Marcha == null, 40000), "encoge"); await Task.Delay(100); Foto("enc3"); long g = Fi().Ganado;
            Ok(g > 10 << 20 && Math.Abs(g - puede) < puede / 10, $"dijo {Util.Tam(puede)} y ha ganado {Util.Tam(g)}"); Ok(Huella(com + "Castillos") == h, "los archivos son idénticos, con su fecha"); Ok(Cerca(MiDisco.Res.De(Disco.Clase.Juegos), (antes - g) / 1048576.0), "la cuenta del disco baja lo mismo");
            Ok(Lista.Filas.Any(f => f.T == "Castillos" && f.Boton == "DESHACER") && !Lista.Filas.Any(f => f.T == "Castillos" && f.Boton == "ENCOGER"), "pasa a ENCOGIDOS con DESHACER");
            await MiDisco.Mirar(); Ok(Cerca(MiDisco.Res.De(Disco.Clase.Juegos), (antes - g) / 1048576.0), "al mirar otra vez lo sigue sabiendo: " + Util.Tam(MiDisco.Res.De(Disco.Clase.Juegos)) + " de " + Util.Tam(antes));
            Mundo(@"Castillos\parche.pak", 20, 9, true); Clic("ENCOGER JUEGOS"); await Esperar(() => !MiDisco.MirandoEnc, 20000); await Task.Delay(100); Ok(Lista.Filas.Any(f => f.T == "Castillos" && f.Boton == "REPETIR") && Lista.Filas.Any(f => f.T == "Castillos" && f.Boton == "DESHACER"), "tras una actualización: REPETIR y DESHACER"); Foto("enc4"); h = Huella(com + "Castillos");
            // con el juego abierto no se toca
            File.Copy(Environment.SystemDirectory + @"\timeout.exe", com + @"Castillos\juego.exe", true); using (var pr = Process.Start(new ProcessStartInfo(com + @"Castillos\juego.exe", "/t 30 /nobreak") { UseShellExecute = false, CreateNoWindow = true })) { await Task.Delay(300); bool vive = !pr.HasExited; Fila("Castillos", true); await Esperar(() => MiDisco.Marcha == null, 8000); Ok(!vive || Fi().Ganado == g, "abierto: no lo toca (¿vivo? " + vive + ")"); Foto("enc5"); if (!pr.HasExited) pr.Kill(); pr.WaitForExit(); }
            File.Delete(com + @"Castillos\juego.exe"); int i = Lista.Filas.FindIndex(f => f.T == "Castillos" && f.Boton == "DESHACER"); Lista.Filas[i].Hacer(); Ok(await Esperar(() => MiDisco.Marcha == null, 40000), "deshace"); await Task.Delay(100); Ok(Fi().Ganado == 0 && Huella(com + "Castillos") == h, "todo como antes, e idéntico: " + Util.Tam(Fi().Ganado)); Ok(MiDisco.Marcha == null && Lista.Filas.Any(f => f.T == "Castillos" && f.Boton == "ENCOGER"), "se puede volver a encoger"); Foto("enc6");
            if (int.TryParse(Environment.GetEnvironmentVariable("EXE_DIS_GORDO"), out var mb)) { Mundo(@"Castillos\gordo.pak", mb, 3, true); await MiDisco.Mirar(); Clic("ENCOGER JUEGOS"); await Esperar(() => !MiDisco.MirandoEnc, 20000); await Task.Delay(100); Fila("Castillos", true); await Task.Delay(350); Foto("enc8"); var t0 = Stopwatch.StartNew(); Fila("Encogiendo", true); Ok(await Esperar(() => MiDisco.Marcha == null, 40000), "PARAR tarda " + t0.ElapsedMilliseconds + " ms"); await Task.Delay(100); Foto("enc7"); L("      " + Lista.Filas.First(f => f.T == "Castillos").Sub); }
        }
        static readonly string[] pes = { "resumen", "juegos", "grandes", "descargas", "carpetas", "limpiar" };
        static async Task Pasos(VentanaPanel p)
        {
            var parte = Environment.GetEnvironmentVariable("EXE_DISCO_PARTE") ?? "a";
            try
            {
                Ok(Botones.DeSerie.Any(b => b.Abrir == "c00lgui:disco"), "botón de serie"); Ok(Voz.Ordenes().Any(o => o.Frases.Contains("qué llena mi disco")), "orden de voz");
                File.WriteAllText(App.Ruta("botones.txt"), "Drivers | c00lgui:drivers\r\nMío | notepad.exe\r\n"); App.Aj.BotonesV = 6; Ok(string.Join("|", Botones.Cargar().Select(b => b.Nombre)).StartsWith("Drivers|¿Qué arranca?|Mi disco|Hablar|Mío|¿A qué juego?|Traductor|¿Está caído?|Windows sin anuncios|Letra flotante|Avísame si baja|Audio a texto|Foto sin ubicación|¿Contraseña robada?"), "un botones.txt viejo lo recibe tras Drivers");
                if (parte == "f")
                    foreach (var (sk, k) in new[] { ("c00lgui", 1.0), ("Static Miku", 1.2), ("SeaDrive", 1.0), ("Mikaela", 1.8) })
                    {
                        if (!App.Skins.ContainsKey(sk)) { Ok(false, "no hay skin " + sk); continue; }
                        MiDisco.CerrarTodo(); App.K = (float)k; p.AplicarSkin(sk); await Esperar(() => !p.Ocupado && !p.IntroActiva, 8000); Herramientas.Abrir("disco", null); MiDisco.Ventana.Location = new Point(-5000, 50); await Esperar(() => MiDisco.Res != null && !MiDisco.Mirando, 15000); await Task.Delay(300);
                        foreach (var x in pes) { MiDisco.Ir(x); if (x == "grandes") Fila("partida.mp4", false); await Task.Delay(80); Foto(sk + "_" + x); }
                    }
                else
                {
                    Herramientas.Abrir("disco", null); MiDisco.Ventana.Location = new Point(-5000, 50); if (parte == "r") { await Task.Delay(1500); Foto("r_mirando"); }
                    Ok(await Esperar(() => MiDisco.Res != null && !MiDisco.Mirando, 85000), "mirado"); await Task.Delay(500); var r = MiDisco.Res; if (r == null) return;
                    if (parte == "a") await Cuentas(); else if (parte == "c") await Rep(); else if (parte == "e") await Enc();
                    else
                    {
                        L($"{r.Segundos:0.0} s · {r.Archivos:N0} archivos · {r.SinPermiso} carpetas sin permiso · visto {Util.Tam(r.Raiz.Tam)} de {Util.Tam(r.Usado)} · memoria {Process.GetCurrentProcess().PrivateMemorySize64 >> 20} MB");
                        foreach (Disco.Clase c in Enum.GetValues(typeof(Disco.Clase))) L(c + " " + Util.Tam(r.De(c))); L("vídeos " + Util.Tam(r.Raiz.Videos) + " · fotos " + Util.Tam(r.Raiz.Fotos));
                        foreach (var x in pes) { if (x == "limpiar") await Task.Delay(3000); MiDisco.Ir(x); await Task.Delay(300); Foto("r_" + x); L("--- " + x); foreach (var f in Lista.Filas.Take(x == "juegos" ? 80 : 28)) L($"{(f.Marcable ? "[ ]" : "   ")} {(f.Tam >= 0 ? Util.Tam(f.Tam) : ""),9}  {f.T}  ·  {f.Sub}"); }
                        MiDisco.Ir("juegos"); Clic("ENCOGER JUEGOS"); var te = Stopwatch.StartNew(); await Esperar(() => !MiDisco.MirandoEnc, 60000); L($"--- encoger: {te.Elapsed.TotalSeconds:0} s"); foreach (var f in MiDisco.Fichas) L($"  {f.J.Nombre}: {Util.Tam(f.Tam)}, ganado {Util.Tam(f.Ganado)}, puede {Util.Tam(f.Puede)} {f.No} {(f.Mirado ? "" : "(sin mirar)")}"); Foto("r_encoger");
                        Ok(MiDisco.Elegidos.Count == 0, "no se ha tocado nada");
                    }
                }
            }
            catch (Exception ex) { Ok(false, ex.ToString()); }
            finally { MiDisco.CerrarTodo(); L($"FIN {parte}: {fallos} fallos, errores internos: {(File.Exists(Path.Combine(Path.GetTempPath(), "exe_errores.txt")) ? File.ReadAllText(Path.Combine(Path.GetTempPath(), "exe_errores.txt")) : "0")}"); Bandeja.Quitar(); Application.Exit(); }
        }
        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); if (Environment.GetEnvironmentVariable("EXE_DISCO_PARTE") == "p")
            {
                var x = Path.Combine(Disco.Descargas, "prueba c00lgui ñ.txt"); if (File.Exists(x)) return; File.WriteAllText(x, "prueba-c00lgui-papelera"); var a = Disco.Papelera(@"C:\"); bool b = Disco.APapelera(x, IntPtr.Zero); var d = Disco.Papelera(@"C:\");
                Ok(b && !File.Exists(x), "ya no está en Descargas"); Ok(d.n == a.n + 1, $"está en la Papelera: {a.n} → {d.n}"); return;
            }
            if ((Environment.GetEnvironmentVariable("EXE_DISCO_PARTE") ?? "a") != "r") { Environment.SetEnvironmentVariable("EXE_DIS_RAIZ", F); Environment.SetEnvironmentVariable("EXE_DIS_PAPELERA", Path.Combine(Path.GetTempPath(), "papelera")); Crear(); }
            var guard = new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }.Select(a => Path.Combine(App.Raiz, a)).ToDictionary(a => a, a => File.Exists(a) ? File.ReadAllBytes(a) : null);
            try
            {
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; App.Aj.Posicion = false; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var t = new Timer { Interval = 200 };
            t.Tick += (s, e) => { var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; t.Stop(); _ = Pasos(p); }; p.Shown += (s, e) => t.Start(); Application.Run(p);
            }
            finally { foreach (var kv in guard) if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); }
        }
    }
}
