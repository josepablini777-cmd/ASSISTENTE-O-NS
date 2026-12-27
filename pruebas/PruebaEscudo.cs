// Prueba: arrastrar archivos al panel, vídeo de fondo, escáner de virus y DNS sin anuncios.
// - El fondo se engancha de verdad pero fuera de la pantalla (EXE_FONDO_PRUEBA).
// - VirusTotal es un servidor FALSO en 127.0.0.1 (EXE_VT_URL): no sale nada a internet.
// - El DNS se SIMULA (EXE_DNS_SIMULAR): sin administrador y con -WhatIf, no cambia nada del PC.
// compilar.ps1 -Salida pruebas\bin\PruebaEscudo.exe -Extra pruebas\PruebaEscudo.cs -Main Exe.Pruebas.PruebaEscudo
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEscudo
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "escudo");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { lock (log) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static IEnumerable<Control> Todos(Control c) { foreach (Control h in c.Controls) { yield return h; foreach (var x in Todos(h)) yield return x; } }
        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }
        static List<string> Textos(ContextMenuStrip m) => m.Items.OfType<ToolStripMenuItem>().Select(i => i.Text).ToList();

        // ---- VirusTotal falso ----
        static string shaLimpio, shaMalo;
        static int preguntasVt; static string tarde;
        static void ServidorVt(TcpListener srv)
        {
            while (true)
            {
                TcpClient c;
                try { c = srv.AcceptTcpClient(); } catch { return; }
                try
                {
                    using (c)
                    using (var s = c.GetStream())
                    {
                        var r = new StreamReader(s, Encoding.ASCII);
                        var primera = r.ReadLine() ?? "";
                        string l, clave = "";
                        while (!string.IsNullOrEmpty(l = r.ReadLine())) if (l.StartsWith("x-apikey:", StringComparison.OrdinalIgnoreCase)) clave = l.Substring(9).Trim();
                        Interlocked.Increment(ref preguntasVt);
                        var sha = primera.Split(' ')[1].Split('/').Last();
                        int cod = 200; string cuerpo;
                        long fecha = DateTimeOffset.UtcNow.AddDays(-3).ToUnixTimeSeconds();
                        if (clave != "clave-prueba") { cod = 401; cuerpo = "{\"error\":{\"code\":\"WrongCredentialsError\"}}"; }
                        else if (sha == shaLimpio) cuerpo = "{\"data\":{\"attributes\":{\"last_analysis_date\":" + fecha + ",\"last_analysis_stats\":{\"malicious\":0,\"suspicious\":0,\"undetected\":68,\"harmless\":0},\"last_analysis_results\":{\"Microsoft\":{\"category\":\"undetected\",\"result\":null}}}}}";
                        else if (sha == shaMalo) cuerpo = "{\"data\":{\"attributes\":{\"last_analysis_date\":" + fecha + ",\"last_analysis_stats\":{\"malicious\":6,\"suspicious\":1,\"undetected\":60,\"harmless\":0},\"last_analysis_results\":{\"Zillya\":{\"category\":\"malicious\",\"result\":\"Trojan.Generic\"},\"Microsoft\":{\"category\":\"malicious\",\"result\":\"Trojan:Win32/Prueba\"},\"Kaspersky\":{\"category\":\"malicious\",\"result\":\"HEUR:Trojan.Prueba\"},\"Avast\":{\"category\":\"suspicious\",\"result\":\"Sospechoso\"}}}}}";
                        else { cod = 404; cuerpo = "{\"error\":{\"code\":\"NotFoundError\"}}"; }
                        var b = Encoding.UTF8.GetBytes(cuerpo);
                        var cab = Encoding.ASCII.GetBytes($"HTTP/1.1 {cod} X\r\nContent-Type: application/json\r\nContent-Length: {b.Length}\r\nConnection: close\r\n\r\n");
                        s.Write(cab, 0, cab.Length); s.Write(b, 0, b.Length);
                    }
                }
                catch { }
            }
        }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) Directory.Delete(Sal, true); Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_FONDO_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-escudo");
            Environment.SetEnvironmentVariable("EXE_DNS_SIMULAR", "1");
            Environment.SetEnvironmentVariable("EXE_MOTOR", @"C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas");
            var srv = new TcpListener(IPAddress.Loopback, 0); srv.Start();
            Environment.SetEnvironmentVariable("EXE_VT_URL", "http://127.0.0.1:" + ((IPEndPoint)srv.LocalEndpoint).Port);
            new Thread(() => ServidorVt(srv)) { IsBackground = true }.Start();

            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "vt_cache.txt", "dns_copia.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            // archivos de prueba
            var video = Path.Combine(Sal, "clip de prueba.mp4");
            var ff = Path.Combine(Environment.GetEnvironmentVariable("EXE_MOTOR"), @"ffmpeg\ffmpeg.exe");
            using (var p = Process.Start(new ProcessStartInfo(ff, $"-hide_banner -loglevel error -f lavfi -i testsrc2=size=1280x720:rate=30 -t 4 -pix_fmt yuv420p -y \"{video}\"") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(30000);
            var carpeta = Path.Combine(Sal, "descargas raras"); Directory.CreateDirectory(carpeta);
            var limpio = Path.Combine(carpeta, "limpio.txt"); File.WriteAllText(limpio, "hola, soy un archivo normal");
            var malo = Path.Combine(carpeta, "malo.exe.txt"); File.WriteAllText(malo, "finjo ser un virus (solo para el servidor falso)");
            var raro = Path.Combine(carpeta, "nadie lo conoce.bin"); File.WriteAllBytes(raro, Enumerable.Range(0, 5000).Select(i => (byte)(i * 7)).ToArray());
            shaLimpio = Escaner.Sha256(limpio); shaMalo = Escaner.Sha256(malo);
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.FonActivo = false; App.Aj.FonRecientes = ""; App.Aj.FonModo = "cubrir"; App.Aj.FonVelocidad = 100; App.Aj.FonPausar = false;
                App.Aj.VtClave = "clave-prueba";
                foreach (var a in new[] { "vt_cache.txt", "dns_copia.txt" }) if (File.Exists(Path.Combine(App.Raiz, a))) File.Delete(Path.Combine(App.Raiz, a));
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                int paso = 0, espera = 0, leidos = 0, esperas = 0;
                VideoFondo vPrevia = null, vFondo = null;
                var reloj = new System.Windows.Forms.Timer { Interval = 400 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f != p && f.Left > -3000) f.Left = -5000;
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (App.Ahora - espera < 0 || p.Ocupado || p.IntroActiva) return;
                        if (Escaner.Trabajando || SinAnuncios.Trabajando) { if (++esperas > 300) { Ok(false, "se queda trabajando"); paso = 99; } return; }
                        esperas = 0;
                        switch (paso++)
                        {
                            // ===== 1. arrastrar al panel =====
                            case 0:
                            {
                                Ok(p.AllowDrop && p.Grid.AllowDrop && p.Grid.Controls.OfType<Button>().All(b => b.AllowDrop), "el panel y sus botones aceptan archivos");
                                var m = p.SoltarArchivos(new[] { video });
                                var t = Textos(m);
                                Ok(t.SequenceEqual(new[] { "Abrir en el Taller", "Abrir en el Editor", "Pasar a texto lo que se dice", "Poner de fondo", "Buscar virus" }), "un vídeo: " + string.Join(" / ", t));
                                t = Textos(p.SoltarArchivos(new[] { limpio }));
                                Ok(t.SequenceEqual(new[] { "Abrir en el Taller", "Abrir en Documentos", "Buscar virus" }), "un .txt: " + string.Join(" / ", t));
                                t = Textos(p.SoltarArchivos(new[] { carpeta }));
                                Ok(t.SequenceEqual(new[] { "Abrir en el Taller", "Buscar virus (todo)" }), "una carpeta: " + string.Join(" / ", t));
                                t = Textos(p.SoltarArchivos(new[] { Path.Combine(App.Raiz, @"skins\cordero\cordero_baile.gif") }));
                                Ok(t.SequenceEqual(new[] { "Abrir en el Taller", "Abrir en el Editor", "Poner de fondo", "Buscar virus" }), "un GIF: " + string.Join(" / ", t));
                                // "Poner de fondo" con el vídeo
                                p.SoltarArchivos(new[] { video }).Items.OfType<ToolStripMenuItem>().First(i => i.Text == "Poner de fondo").PerformClick();
                                Ok(Fondo.Ventana != null && Fondo.RutaPrevia == video && Fondo.Previa is VideoFondo, "«Poner de fondo» abre Fondos con el vídeo en la vista previa (" + Fondo.Aviso + ")");
                                vPrevia = Fondo.Previa as VideoFondo;
                                espera = App.Ahora + 1500;
                                break;
                            }
                            // ===== 2. vídeo de fondo =====
                            case 1:
                            {
                                Ok(vPrevia != null && vPrevia.CuadrosLeidos > 10, $"la vista previa se mueve ({vPrevia?.CuadrosLeidos} cuadros en 1,5 s, {vPrevia?.W}x{vPrevia?.H})");
                                L("info: " + vPrevia?.Info);
                                Fondo.Ventana.Left = -5000;
                                Foto(Fondo.Ventana, "1_video_previa");
                                Todos(Fondo.Ventana).OfType<Button>().First(b => b.Text == "PONER DE FONDO").PerformClick();
                                vFondo = Escritorio.Fuente as VideoFondo;
                                Ok(Escritorio.Activo && vFondo != null && vFondo.Grande, "PONER DE FONDO con un vídeo: puesto" + (Escritorio.Error != "" ? " (" + Escritorio.Error + ")" : ""));
                                Ok(vPrevia.Liberada && Fondo.Previa == vFondo, "el vídeo pequeño de la vista previa se cierra (no hay dos ffmpeg)");
                                leidos = vFondo?.CuadrosLeidos ?? 0;
                                espera = App.Ahora + 2000;
                                break;
                            }
                            case 2:
                            {
                                int n = vFondo.CuadrosLeidos - leidos;
                                Ok(n >= 40 && n <= 75, $"va a su ritmo: {n} cuadros en 2 s (el vídeo es de 30 por segundo)");
                                using (var b = new Bitmap(640, 360)) { using (var g = Graphics.FromImage(b)) Escritorio.PintarPrevia(g, new Rectangle(0, 0, 640, 360)); b.Save(Path.Combine(Sal, "2_video_escritorio.png")); }
                                var sw = Stopwatch.StartNew();
                                using (var b = new Bitmap(1920, 1080, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
                                    for (int i = 0; i < 30; i++) vFondo.Pintar(g, new RectangleF(0, 0, 1920, 1080), "cubrir");
                                L($"pintar un cuadro de vídeo a 1920x1080: {sw.Elapsed.TotalMilliseconds / 30:0.0} ms");
                                vFondo.Pausar(true); leidos = vFondo.CuadrosLeidos;
                                espera = App.Ahora + 1200;
                                break;
                            }
                            case 3:
                            {
                                Ok(vFondo.CuadrosLeidos - leidos <= 1, "en pausa no lee cuadros (" + (vFondo.CuadrosLeidos - leidos) + ")");
                                vFondo.Pausar(false);
                                // el lector del vídeo se cierra solo (suspender el PC...): se levanta; y Explorer se reinicia: el fondo vuelve
                                void Vigila() => typeof(Escritorio).GetMethod("Vigilar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
                                using (var pf = Process.GetProcessById(vFondo.Pid)) pf.Kill();
                                System.Threading.Thread.Sleep(700); int l0 = vFondo.CuadrosLeidos; Vigila(); System.Threading.Thread.Sleep(2000);
                                Ok(vFondo.CuadrosLeidos > l0 + 10, $"si ffmpeg se cierra solo, el vídeo vuelve ({vFondo.CuadrosLeidos - l0} cuadros después)");
                                typeof(Escritorio).GetMethod("Soltar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
                                bool sin = !Escritorio.Activo; Vigila(); Ok(sin && Escritorio.Activo, "si el escritorio se reinicia, el fondo vuelve a engancharse");
                                Todos(Fondo.Ventana).OfType<Button>().First(b => b.Text == "QUITAR FONDO").PerformClick();
                                Ok(!Escritorio.Activo && (vFondo.Liberada || Fondo.Previa == vFondo), "QUITAR FONDO: fuera del escritorio (el vídeo sigue solo en la vista previa)");
                                Fondo.Elegir(Path.Combine(App.Raiz, @"skins\cordero\cordero_baile.gif"));
                                Ok(vFondo.Liberada, "al elegir otra cosa, ffmpeg se cierra");
                                Fondo.Elegir(Path.Combine(Sal, "x.webp"));
                                // sin ffmpeg: aviso claro
                                Environment.SetEnvironmentVariable("EXE_MOTOR", Path.Combine(Sal, "sin_motor"));
                                var pathAntes = Environment.GetEnvironmentVariable("PATH");
                                Environment.SetEnvironmentVariable("PATH", @"C:\Windows\System32");
                                var home = Environment.GetEnvironmentVariable("USERPROFILE");
                                Fondo.Elegir(video);
                                Environment.SetEnvironmentVariable("PATH", pathAntes);
                                L("sin ffmpeg dice: «" + Fondo.Aviso + "»");
                                Environment.SetEnvironmentVariable("EXE_MOTOR", @"C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas");
                                Fondo.Ventana.Hide();
                                break;
                            }
                            // ===== 3. escáner de virus =====
                            case 4:
                            {
                                Ok(File.Exists(Escaner.MpCmdRun), "antivirus de Windows: " + Escaner.MpCmdRun);
                                p.SoltarArchivos(new[] { carpeta }).Items.OfType<ToolStripMenuItem>().First(i => i.Text.StartsWith("Buscar virus")).PerformClick();
                                Ok(Escaner.Ventana != null && Escaner.Lista.Count == 3, "«Buscar virus» con la carpeta: 3 archivos en la lista");
                                // el código 2 de Defender es «amenaza» y también «no he podido mirar»
                                Ok(!Escaner.Peligro(2, "CmdTool: Failed with hr = 0x800106ba. Check MpCmdRun.log") && !Escaner.Peligro(0, "found no threats.") && Escaner.Peligro(2, "Scanning x found 1 threats.") && Escaner.Peligro(2, ""), "Defender apagado o fallando no es «PELIGROSO»; una amenaza sí");
                                Ok(YouTube.UbVer("2026.1013.5") > YouTube.UbVer("2026.923.1500") && YouTube.UbVer("2027.105.1") > YouTube.UbVer("2026.1214.1444"), "uBlock: octubre es más nuevo que septiembre");
                                tarde = Path.Combine(Path.GetTempPath(), "exe_pruebas", "tarde.txt"); File.Copy(limpio, tarde, true); Escaner.Anadir(new[] { tarde }); Ok(Escaner.Trabajando, "se añade otro mientras analiza");
                                Escaner.Ventana.Left = -5000;
                                espera = App.Ahora + 600;
                                break;
                            }
                            case 5:
                            {
                                Ok(Escaner.Lista.First(i => i.Ruta == tarde).Estado == "hecho", "lo añadido mientras analizaba también se mira"); Escaner.Lista.RemoveAll(i => i.Ruta == tarde);
                                var it = Escaner.Lista.ToDictionary(i => i.Nombre);
                                foreach (var i in Escaner.Lista) L($"  {i.Nombre}: {i.Veredicto} · {Escaner.Detalle(i)}");
                                Ok(Escaner.Lista.All(i => i.Defender == "limpio"), "el antivirus de Windows los ha mirado (limpios)");
                                Ok(it["limpio.txt"].Veredicto == "LIMPIO" && it["limpio.txt"].Total == 68, "limpio.txt: LIMPIO (0 de 68)");
                                Ok(it["malo.exe.txt"].Veredicto == "PELIGROSO" && it["malo.exe.txt"].Motores.First().StartsWith("Microsoft"), "malo: PELIGROSO, y primero los antivirus grandes (" + string.Join(", ", it["malo.exe.txt"].Motores) + ")");
                                Ok(it["nadie lo conoce.bin"].Veredicto == "NADIE LO CONOCE", "el desconocido: NADIE LO CONOCE (no se ha subido)");
                                Ok(preguntasVt == 3, "3 preguntas a VirusTotal (" + preguntasVt + ")");
                                Ok(p.TextoBocadillo.Contains("PELIGROSO"), "el personaje avisa: «" + p.TextoBocadillo + "»");
                                Foto(Escaner.Ventana, "3_escaner");
                                // otra vez: sale de lo guardado, sin preguntar
                                Escaner.Mostrar(new[] { limpio, malo });
                                espera = App.Ahora + 600;
                                break;
                            }
                            case 6:
                            {
                                Ok(preguntasVt == 3 && Escaner.Lista.First(i => i.Nombre == "malo.exe.txt").Veredicto == "PELIGROSO", "repetido: lo saca de lo guardado (" + preguntasVt + " preguntas)");
                                App.Aj.VtClave = "mala";
                                var otro = Path.Combine(carpeta, "otro.bin"); File.WriteAllText(otro, "otro distinto " + DateTime.Now.Ticks);
                                Escaner.Mostrar(new[] { otro });
                                espera = App.Ahora + 600;
                                break;
                            }
                            case 7:
                            {
                                var it = Escaner.Lista.First(i => i.Nombre == "otro.bin");
                                Ok(it.VtError.Contains("clave"), "clave mala: «" + Escaner.Detalle(it) + "»");
                                App.Aj.VtClave = "";
                                Escaner.Mostrar(new[] { raro });
                                espera = App.Ahora + 600;
                                break;
                            }
                            case 8:
                            {
                                var it = Escaner.Lista.First(i => i.Nombre == "nadie lo conoce.bin");
                                Ok(it.Vt == "sinclave" && it.Veredicto == "LIMPIO*", "sin clave: solo Windows (" + it.Veredicto + ")");
                                Foto(Escaner.Ventana, "4_escaner_sin_clave");
                                Escaner.Ventana.Hide();
                                break;
                            }
                            // ===== 4. DNS sin anuncios (simulado) =====
                            case 9:
                            {
                                var t = Herramientas.Abrir("dns", null);
                                SinAnuncios.Ventana.Left = -5000;
                                L("DNS de ahora: " + string.Join(", ", SinAnuncios.Actuales()) + " → " + (SinAnuncios.OpcionActual()?.Nombre ?? "el de tu compañía"));
                                Ok(SinAnuncios.Actuales().Count > 0, "lee el DNS de ahora sin administrador");
                                Foto(SinAnuncios.Ventana, "5_dns");
                                Todos(SinAnuncios.Ventana).OfType<Button>().First(b => b.Text == "EL MÍO").PerformClick();
                                Ok(SinAnuncios.Resultado.Contains("Escribe") , "EL MÍO sin escribir nada: «" + SinAnuncios.Resultado + "»");
                                Todos(SinAnuncios.Ventana).OfType<Button>().First(b => b.Text == "SIN ANUNCIOS").PerformClick();
                                espera = App.Ahora + 800;
                                break;
                            }
                            case 10:
                            {
                                L("resultado: " + SinAnuncios.Resultado);
                                var cop = Path.Combine(App.Raiz, "dns_copia.txt");
                                Ok(SinAnuncios.Resultado.StartsWith("DNS cambiado a AdGuard"), "SIN ANUNCIOS (simulado, sin tocar el PC): «" + SinAnuncios.Resultado + "»");
                                var lineas = File.Exists(cop) ? File.ReadAllLines(cop) : new string[0];
                                Ok(lineas.Length > 0 && lineas.All(l => l.Split('|').Length == 4), "antes de cambiar guarda cómo estaba: " + string.Join(" ; ", lineas));
                                var res = File.ReadAllText(Path.Combine(Path.GetTempPath(), @"exe_dns\resultado.txt"));
                                Ok(res.StartsWith("OK simulado"), "el PowerShell ha corrido: " + res);
                                Todos(SinAnuncios.Ventana).OfType<Button>().First(b => b.Text == "COMO ESTABA").PerformClick();
                                espera = App.Ahora + 800;
                                break;
                            }
                            case 11:
                                Ok(SinAnuncios.Resultado.Contains("como estaba"), "COMO ESTABA (simulado): «" + SinAnuncios.Resultado + "»");
                                Foto(SinAnuncios.Ventana, "6_dns_despues");
                                break;
                            default:
                                L(File.Exists(errores) ? "ERRORES:\n" + File.ReadAllText(errores) : "0 errores internos");
                                L("FALLOS " + fallos);
                                reloj.Stop(); Herramientas.CerrarTodo(); Bandeja.Quitar(); p.Close();
                                break;
                        }
                    }
                    catch (Exception ex) { L("EXC " + ex); paso = 99; }
                };
                reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("EXCEPCIÓN: " + ex); }
            finally
            {
                try { Escritorio.CerrarTodo(); } catch { }
                try { srv.Stop(); } catch { }
                foreach (var kv in guard) Devolver(kv.Key, kv.Value);
            }
        }
    }
}
