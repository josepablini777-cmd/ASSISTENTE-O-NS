// Más partes de PruebaNoche (28/12/2026, segunda tanda): busca, pistas...  Las pruebas de sonido usan tonos de -60 dB: no se oyen.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static partial class PruebaNoche
    {
        static void FotoF(Form f, string n) { f.Update(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }

        // ---------- el buscador: recientes y otras palabras ----------
        static async Task busca()
        {
            var ab = new List<string>(); Listo.Abrir = (q, a) => ab.Add(q + " " + a); async Task Es(string t) { Buscador.Caja.Text = t; await Task.Delay(130); }
            var malas = Sinonimos.Claves.Where(c => !App.Botones.Any(b => b.Abrir == "c00lgui:" + c) && Nuevas.De(c) == null).ToList(); Ok(malas.Count == 0, "todas las claves existen: " + string.Join(" ", malas)); Ok(Sinonimos.Claves.Distinct().Count() == Sinonimos.Claves.Count(), "sin repetidas");
            foreach (var h in Nuevas.Todas.Where(h => !h.SinBoton && h.Clave != "buscador" && !Sinonimos.Claves.Contains(h.Clave))) Ok(false, "sin sinónimos: " + h.Clave);
            foreach (var (t, c) in new[] { ("bajar vídeo", "descargador"), ("quiero bajar un vídeo de youtube", "descargador"), ("editar vídeos", "editor"), ("grabando el juego", "clips"), ("soundboard", "botonera"), ("voicemod", "vozviva"), ("shazam", "cancion"), ("me va lento", "fps"), ("quitar la voz de una canción", "partes"), ("excel", "hojas"), ("pantallazo", "recorte"), ("wetransfer", "mandar"), ("anuncios", "dns"), ("captura de pantalla", "recorte"), ("no sé a qué jugar", "ruleta"), ("espacio en el disco", "disco") })
            { var l = Sinonimos.Buscar(t); Ok(l.Take(2).Contains(c), "«" + t + "» → " + string.Join(", ", l.Take(3))); }
            foreach (var t in new[] { "zzzxqy", "el", "a", "de la", "" }) Ok(Sinonimos.Buscar(t).Count == 0, "«" + t + "» no se inventa nada");
            Buscador.Mostrar(); var f = Buscador.Ventana; Ok(f.Left < -4000 && Buscador.Lista.Count == 0, "vacío al principio"); await Es("bajar vídeo"); Ok(Buscador.Lista.Any(x => x.Nombre == "Descargar vídeos"), "sale en la lista: " + string.Join(" | ", Buscador.Lista.Select(x => x.Nombre))); FotoF(f, "bus1");
            await Es("seadri"); int i = Buscador.Lista.FindIndex(x => x.Tipo == "skin"); while (Buscador.Elegida != i) Buscador.Tecla(Keys.Down); Buscador.Tecla(Keys.Enter); Ok(Recientes.Lista.Count == 1 && Recientes.Lista[0].Clave == "skin:SeaDrive", "lo apunta"); await Esperar(() => !App.Panel.Ocupado, 8000);
            var arch = Path.Combine(Tmp, "trabajo de historia.pdf"); File.WriteAllText(arch, "x"); Recientes.Apuntar(Listo.DeArchivo(arch, "trabajo de historia.pdf", false), "histo"); Recientes.Apuntar(new Cosa { Tipo = "cuenta", Nombre = "= 12" }, "20% de 60"); Ok(Recientes.Lista.Count == 2, "las cuentas no se apuntan");
            Buscador.Mostrar(); await Task.Delay(100); Ok(Buscador.Lista.Count == 2 && Buscador.Lista[0].Nombre.StartsWith("trabajo"), "al abrir sale lo último"); FotoF(f, "bus2"); Buscador.Tecla(Keys.Enter); Ok(ab.Count == 1 && ab[0].Contains("trabajo de historia.pdf"), "Intro lo vuelve a abrir"); Buscador.Mostrar(); await Es("his"); Ok(Buscador.Lista[0].Ruta == arch, "aprende: «his» lo saca el primero");
            await Es("20% de 60"); Ok(Buscador.Lista[0].Nombre == "= 12", "las cuentas siguen mandando"); File.Delete(arch); await Es(""); Ok(Buscador.Lista.Count == 1, "borrado el archivo, ya no sale"); Ok(Buscador.Tecla(Keys.Delete) && Buscador.Lista.Count == 0, "Supr lo quita"); await Es("ab"); Ok(!Buscador.Tecla(Keys.Delete), "escribiendo, Supr borra letras"); Recientes.Olvidar(); Ok(Recientes.Lista.Count == 1, "se guarda en el disco"); Buscador.CerrarTodo();
        }

        // ---------- clips: los amigos en otra pista ----------
        static short[] Tono(double hz, int seg, double amp) { var a = new short[48000 * seg * 2]; for (int i = 0; i < a.Length / 2; i++) a[i * 2] = a[i * 2 + 1] = (short)Math.Round(amp * Math.Sin(2 * Math.PI * hz * i / 48000)); return a; }
        static double Cuanto(IList<int> a, double hz) { double re = 0, im = 0; int n = a.Count / 2; for (int i = 0; i < n; i++) { double w = 2 * Math.PI * hz * i / 48000; re += a[i * 2] * Math.Cos(w); im += a[i * 2] * Math.Sin(w); } return 2 * Math.Sqrt(re * re + im * im) / n; }
        static void EscribeWav(string r, short[] a) { using (var f = new BinaryWriter(File.Create(r))) { int n = a.Length * 2; f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n); f.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(48000); f.Write(192000); f.Write((short)4); f.Write((short)16); f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n); foreach (var x in a) f.Write(x); } }
        static async Task pistas()
        {
            Ok(SonidoDe.SePuede, "este Windows puede"); const double J = 15000, A = 17000, AMP = 30; var wav = Path.Combine(Tmp, "amigo.wav"); EscribeWav(wav, Tono(A, 30, AMP)); var tj = Tono(J, 1, AMP); int pj = 0;
            var amigo = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(New-Object Media.SoundPlayer '" + wav + "').PlaySync()\"") { UseShellExecute = false, CreateNoWindow = true }); var juego = new Altavoz((b, n) => { for (int i = 0; i < n * 2; i++) { b[i] = tj[pj]; pj = (pj + 1) % tj.Length; } });
            var fon = new Falsa { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, Opacity = 0.01, StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(100, 100, 640, 360), BackColor = Color.DarkBlue };
            try
            {
                await Task.Delay(1500); long q0 = GrabaSonido.Ahora100(); var solo = new GrabaSonido(amigo.Id, false, q0, 20); var menos = new GrabaSonido(amigo.Id, true, q0, 20); var todo = new GrabaSonido(true, q0, 20); await Task.Delay(3500);
                Ok(solo.Error == "" && menos.Error == "" && solo.Recibidas > 48000 && menos.Recibidas > 48000, "llegan: " + solo.Recibidas + " y " + menos.Recibidas + " " + solo.Error + menos.Error); int[] S(GrabaSonido g) { var a = new int[48000 * 2]; g.Sumar(a, 1.5); return a; }
                double sa = Cuanto(S(solo), A), sj = Cuanto(S(solo), J), ma = Cuanto(S(menos), A), mj = Cuanto(S(menos), J), ta = Cuanto(S(todo), A), tj2 = Cuanto(S(todo), J); L($"      amigo: solo {sa:0.0}, menos {ma:0.0}, todo {ta:0.0}; juego: solo {sj:0.0}, menos {mj:0.0}, todo {tj2:0.0}");
                Ok(sa > 5 && sj < sa / 20, "«solo» lleva al amigo y no al juego"); Ok(mj > 5 && ma < mj / 20, "«menos» lleva el juego y no al amigo"); Ok(ta > 5 && tj2 > 5, "la de siempre lleva los dos"); solo.Parar(); menos.Parar(); todo.Parar();
                // un clip entero: graba una ventana mía que no se ve
                var mu = new Timer { Interval = 30 }; int kk = 0; mu.Tick += (s, e) => { if (fon.IsDisposed) { mu.Dispose(); return; } fon.BackColor = Color.FromArgb(0, 0, kk++ % 200 + 20); }; mu.Start(); fon.Show(); var aj = App.Aj; aj.ClipSeg = 15; aj.ClipFps = 30; aj.ClipCalidad = "720"; aj.ClipAbrir = false; aj.ClipMicro = false; Ok(aj.ClipPistas, "puesto de serie"); Clips.PruebaAmigos = () => amigo.HasExited ? 0 : amigo.Id; Clips.PruebaJugando = true; Clips.PruebaObjetivo = new Objetivo { Hwnd = fon.Handle, Tam = fon.ClientSize, Nombre = "Juego de prueba" }; Clips.Activar(true);
                Ok(await Esperar(() => Clips.AmigosAparte && Clips.Segundos > 5, 25000), "graba con las pistas " + Clips.Problema); var c = await Clips.Guardar(); Ok(c != null, "guarda: " + Clips.UltimoAviso); if (c == null) return; Ok(string.Join(",", Clips.PistasDe(c)) == "Juego,Amigos", "pistas: " + string.Join(",", Clips.PistasDe(c)));
                List<int> Pista(string r, int n) { using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, $"-v error -i \"{r}\" -map 0:a:{n} -f s16le -ar 48000 -ac 2 pipe:1") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })) { var m = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(m); p.WaitForExit(); var b = m.ToArray(); int k = b.Length / 4 / 3; return Enumerable.Range(k * 2, k * 2).Select(i => (int)BitConverter.ToInt16(b, i / 2 * 4)).ToList(); } }
                foreach (var (n, qj, qa) in new[] { (0, true, true), (1, true, false), (2, false, true) }) { double x = Cuanto(Pista(c, n), J), y = Cuanto(Pista(c, n), A); Ok((x > 4) == qj && (y > 4) == qa, $"pista {n}: juego {x:0.0}, amigo {y:0.0}"); }
                var sin = await Clips.OtroSonido(c, 1, 0, "sin amigos"); Ok(sin != null && File.Exists(sin) && File.Exists(c), "sin amigos: " + Path.GetFileName(sin)); { double x = Cuanto(Pista(sin, 0), J), y = Cuanto(Pista(sin, 0), A); Ok(x > 4 && y < 2 && Math.Abs(Medio.Info(sin).Dur - Medio.Info(c).Dur) < .2, $"solo queda el juego: {x:0.0}, {y:0.0}"); } Ok(Clips.PistasDe(sin).Length == 0, "el nuevo ya no se puede separar");
                Clips.Mostrar(); await Task.Delay(500); FotoF(Clips.Ventana, "pis1"); Ok(Todos(Clips.Ventana).OfType<Button>().Count(b => b.Text == "SONIDO") == 1, "botón SONIDO en el que toca");
                amigo.Kill(); amigo.WaitForExit(); await Task.Delay(500); Ok(await Esperar(() => !Clips.AmigosAparte, 12000), "se cierra Discord: sigue sin pistas"); Ok(Clips.Grabando, "y sigue grabando");
            }
            finally { juego.Parar(); try { if (!amigo.HasExited) amigo.Kill(); } catch { } Clips.Activar(false); fon.Close(); Clips.CerrarTodo(); }
        }

        // ---------- vídeo con la gráfica ----------
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        static Bitmap FotoGpu(Control f) { var b = new Bitmap(f.Width, f.Height); using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(f.Handle, dc, 2); g.ReleaseHdc(dc); } return b; }
        static void Haz(string a) { using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, "-v error -y " + a) { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(); }
        static async Task videogpu()
        {
            string R(string n) => Path.Combine(Tmp, n); Haz($"-f lavfi -i color=red:s=640x720:r=30:d=3 -f lavfi -i color=blue:s=640x720:r=30:d=3 -f lavfi -i sine=d=3 -filter_complex \"[0][1]hstack\" -map 2:a -c:v libx264 -pix_fmt yuv420p \"{R("rojoazul.mp4")}\""); Haz($"-f lavfi -i testsrc2=s=1920x1080:r=60:d=6 -c:v libx264 -preset ultrafast -pix_fmt yuv420p \"{R("hd.mp4")}\""); Haz($"-f lavfi -i testsrc2=s=640x360:r=30:d=3 -c:v libvpx-vp9 -deadline realtime -cpu-used 8 \"{R("v.webm")}\""); File.WriteAllText(R("roto.mp4"), "esto no es un vídeo");
            var f = new Falsa { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(-5000, 100, 800, 800), BackColor = Color.Black }; f.Show();
            using (var v = new VideoGpu(f.Handle, R("rojoazul.mp4"), 1)) { Ok(await Esperar(() => v.Listo, 5000) && v.Tam == new Size(1280, 720), "se ve " + v.Tam + " " + v.Fallo); await Task.Delay(300); using (var b = FotoGpu(f)) { b.Save(Path.Combine(Sal, "gpu.png")); Ok(Color_(b, 300, 400) == "rojo" && Color_(b, 500, 400) == "azul", "con sus colores"); } }
            using (var v = new VideoGpu(f.Handle, R("rojoazul.mp4"), 1)) { double ma = 0; bool vuelta = false; for (int i = 0; i < 50; i++) { await Task.Delay(100); double s = v.Segundo; if (s < ma - 1) vuelta = true; ma = Math.Max(ma, s); } Ok(vuelta, "da la vuelta solo, llegó a " + ma.ToString("0.0")); v.Pausar(true); await Task.Delay(300); double p = v.Segundo; await Task.Delay(400); Ok(v.Parado && Math.Abs(v.Segundo - p) < .05, "se pausa"); v.Pausar(false); await Task.Delay(500); Ok(!v.Parado, "y sigue"); }
            using (var v = new VideoGpu(f.Handle, R("roto.mp4"), 1)) Ok(await Esperar(() => v.Fallo != "", 5000), "roto: " + v.Fallo); using (var v = new VideoGpu(f.Handle, R("v.webm"), 1)) { await Esperar(() => v.Fallo != "" || v.Listo, 5000); L("      webm: " + (v.Listo ? "vale" : v.Fallo)); }
            // lo que gasta cada camino
            var yo = Process.GetCurrentProcess(); double Cpu(Process x) { try { x.Refresh(); return x.TotalProcessorTime.TotalMilliseconds; } catch { return 0; } } f.ClientSize = new Size(1920, 1080); var suyo = Environment.GetEnvironmentVariable("EXE_NOC_VIDEO");
            foreach (var r in new[] { R("hd.mp4"), suyo }.Where(x => !string.IsNullOrEmpty(x)))
            {
                double g; using (var v = new VideoGpu(f.Handle, r, 1)) { await Esperar(() => v.Listo, 4000); double a = Cpu(yo); await Task.Delay(4000); g = (Cpu(yo) - a) / 40; }
                double me, ex; using (var v = VideoFondo.Abrir(r, 1920, 1080)) { void Pi(object s, PaintEventArgs e) => v.Pintar(e.Graphics, new RectangleF(0, 0, 1920, 1080), "cubrir"); f.Paint += Pi; int w = -1; var t = new Timer { Interval = 15 }; t.Tick += (s, e) => { if (v.Version != w) { w = v.Version; f.Invalidate(); } }; t.Start(); await Task.Delay(1000); var pf = Process.GetProcessById(v.Pid); double a = Cpu(yo), b = Cpu(pf); await Task.Delay(4000); me = (Cpu(yo) - a) / 40; ex = (Cpu(pf) - b) / 40; t.Dispose(); f.Paint -= Pi; }
                L($"      {(r == suyo ? "el del usuario" : "1080p")}: con la gráfica {g:0.0} % de un núcleo; antes {me:0.0} + {ex:0.0} %"); Ok(g < (me + ex) / 2, "gasta menos de la mitad");
            }
            f.Close();
        }
        static string Color_(Bitmap b, int x, int y) { var c = b.GetPixel(x, y); return c.R > 150 && c.B < 90 ? "rojo" : c.B > 150 && c.R < 90 ? "azul" : c.R + c.G + c.B < 40 ? "negro" : c.ToString(); }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr FindWindow(string c, string n);
        /// el fondo de verdad, enganchado al escritorio, pequeño y fuera de la pantalla (y un segundo en una esquina, detrás de todo, para ver que Windows lo enseña)
        static async Task fondogpu()
        {
            const int EX = 1300, EY = 640; Environment.SetEnvironmentVariable("EXE_FONDO_PRUEBA", EX + "," + EY); string R(string n) => Path.Combine(Tmp, n); Haz($"-f lavfi -i color=red:s=640x720:r=30:d=3 -f lavfi -i color=blue:s=640x720:r=30:d=3 -filter_complex \"[0][1]hstack\" -c:v libx264 -pix_fmt yuv420p \"{R("rojoazul.mp4")}\""); Haz($"-f lavfi -i color=red:s=200x300:r=30:d=2 -f lavfi -i color=blue:s=200x300:r=30:d=2 -filter_complex \"[0][1]vstack\" -c:v libx264 -pix_fmt yuv420p \"{R("alto.mp4")}\""); File.WriteAllText(R("roto.mp4"), "esto no");
            async Task<string> Mira(params (int x, int y)[] ps) { await Task.Delay(350); var vs = SystemInformation.VirtualScreen; using (var b = new Bitmap(320, 180)) using (var todo = new Bitmap(vs.Width, vs.Height)) { using (var gr = Graphics.FromImage(todo)) { var dc = gr.GetHdc(); PrintWindow(FindWindow("Progman", null), dc, 2); gr.ReleaseHdc(dc); } using (var gr = Graphics.FromImage(b)) gr.DrawImage(todo, new Rectangle(0, 0, 320, 180), new Rectangle(EX - vs.X, EY - vs.Y, 320, 180), GraphicsUnit.Pixel); b.Save(Path.Combine(Sal, "fgpu_" + App.Aj.FonModo + "_" + Path.GetFileNameWithoutExtension(Escritorio.Fuente.Ruta) + ".png")); return string.Join(" ", ps.Select(p => Color_(b, p.x, p.y))); } }
            App.Aj.FonModo = "cubrir"; Ok(Escritorio.Poner(R("rojoazul.mp4")), "se pone " + Escritorio.Error); var g = Escritorio.Fuente as FondoGpu; Ok(g != null && await Esperar(() => g.SeVe, 6000), "con la gráfica: " + Escritorio.Fuente.Info); string m = await Mira((20, 20), (300, 160), (20, 160), (300, 20)); Ok(m == "rojo azul rojo azul", "cubrir: " + m);
            Ok(Escritorio.Poner(R("alto.mp4")), "otro vídeo"); g = (FondoGpu)Escritorio.Fuente; Ok(await Esperar(() => g.SeVe, 6000), "se ve: " + g.Info + " " + string.Join(" ", g.Videos.Select(q => q.Listo + q.Fallo + q.Tam + q.Segundo.ToString("0.0"))) + " " + (Escritorio.Fuente == g)); m = await Mira((2, 2), (318, 2), (2, 177), (160, 80), (160, 100)); Ok(m == "rojo rojo azul rojo azul", "uno alto, recortado: " + m); App.Aj.FonModo = "ajustar"; Escritorio.Refrescar(); m = await Mira((10, 90), (160, 20), (160, 170), (310, 90)); Ok(m == "negro rojo azul negro", "ajustar: " + m);
            App.Aj.FonModo = "estirar"; Escritorio.Refrescar(); Ok(Escritorio.Fuente is VideoFondo, "estirar va por el camino de siempre"); await Task.Delay(700); m = await Mira((10, 20), (310, 160)); Ok(m == "rojo azul", "estirar: " + m); App.Aj.FonModo = "cubrir"; Escritorio.Refrescar(); g = Escritorio.Fuente as FondoGpu; Ok(g != null && await Esperar(() => g.SeVe, 6000), "y al quitarlo vuelve la gráfica");
            Fondo.Mostrar(); await Task.Delay(400); FotoF(Fondo.Ventana, "fgpu_ventana"); var v = g.Videos.First(); g.Pausar(true); await Task.Delay(300); Ok(v.Parado, "se pausa"); g.Pausar(false); await Task.Delay(300); Ok(!v.Parado, "sigue"); App.Aj.FonVelocidad = 200; Escritorio.Refrescar(); double a = v.Segundo; App.Aj.FonVelocidad = 100;
            Escritorio.Poner(R("roto.mp4")); await Task.Delay(1500); Ok(!(Escritorio.Fuente is FondoGpu), "uno roto no se queda: " + Escritorio.Error); File.Delete(Path.Combine(Tmp, "exe_errores.txt")); /* ese fallo se apunta, y está bien */ Escritorio.Quitar(); Ok(!Escritorio.Activo, "se quita"); Fondo.CerrarTodo();
        }
    }
}
