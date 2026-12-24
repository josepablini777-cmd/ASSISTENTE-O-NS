// Prueba del editor de vídeo FUERA de la pantalla (X = -5000, vista previa sin sonido).
// Genera vídeos/audios de prueba con ffmpeg en %TEMP%\exe_pruebas\editor y repite la prueba que pasó en c00lgui:
// arrastrar un clip a VÍDEO 2, mover y recortar un audio, un WEBM en AUDIO 2 (con copia para la vista previa), un texto,
// cortar y deshacer, comprobar que los jugadores van sincronizados (±0,05 s) y exportar (854x480) comprobándolo con ffprobe.
// Capturas: %TEMP%\exe_pruebas\editor_*.png. Registro: %TEMP%\exe_pruebas\editor_vivo.txt
// Compilar:  compilar.ps1 -Salida pruebas\bin\PruebaEditor.exe -Extra pruebas\PruebaEditor.cs -Main Exe.Pruebas.PruebaEditor
// Antes:     $env:EXE_MOTOR = 'C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas'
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
    public static class PruebaEditor
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas");
        static readonly string Med = Path.Combine(Sal, "editor");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void P(string t) { log.Add(t); try { File.WriteAllLines(Path.Combine(Sal, "editor_vivo.txt"), log); } catch { } }
        static void Ok(bool si, string que) { if (!si) fallos++; P((si ? "OK    " : "FALLO ") + que); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); Directory.CreateDirectory(Med);
            foreach (var f in Directory.GetFiles(Sal, "editor_*")) File.Delete(f);
            foreach (var f in Directory.GetFiles(Med)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var copias = new Dictionary<string, byte[]>();
            foreach (var n in new[] { "skin.txt", "ajustes.txt", "botones.txt" }) { var r = Path.Combine(App.Raiz, n); copias[r] = File.Exists(r) ? File.ReadAllBytes(r) : null; }
            try
            {
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_MOTOR")))
                    Environment.SetEnvironmentVariable("EXE_MOTOR", @"C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas");
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false;
                P("ffmpeg: " + Motor.Ff);
                Generar();
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                p.Shown += (s, e) => Guion(p);
                Application.Run(p);
            }
            catch (Exception ex) { P("ERROR fatal: " + ex); fallos++; }
            finally
            {
                foreach (var kv in copias) { if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); }
                P(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "errores internos: 0");
                P($"FIN  fallos={fallos}");
            }
        }

        static string A => Path.Combine(Med, "a.mp4");
        static string B => Path.Combine(Med, "b.mp4");
        static string M => Path.Combine(Med, "m.mp3");
        static string W => Path.Combine(Med, "w.webm");
        static void Ff(params string[] a)
        {
            var psi = new ProcessStartInfo(Motor.Ff, Util.Args(new[] { "-y", "-v", "error" }.Concat(a))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            using (var pr = Process.Start(psi)) { var err = pr.StandardError.ReadToEnd(); pr.WaitForExit(); if (pr.ExitCode != 0) throw new Exception("ffmpeg: " + err); }
        }
        static void Generar()
        {
            Ff("-f", "lavfi", "-i", "testsrc=size=854x480:rate=30:duration=10", "-f", "lavfi", "-i", "sine=frequency=440:duration=10", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", A);
            Ff("-f", "lavfi", "-i", "testsrc2=size=640x360:rate=30:duration=6", "-f", "lavfi", "-i", "sine=frequency=880:duration=6", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", B);
            Ff("-f", "lavfi", "-i", "sine=frequency=330:duration=8", "-c:a", "libmp3lame", "-q:a", "4", M);
            Ff("-f", "lavfi", "-i", "smptebars=size=320x240:rate=30:duration=4", "-f", "lavfi", "-i", "sine=frequency=550:duration=4", "-c:v", "libvpx", "-b:v", "500k", "-c:a", "libvorbis", "-shortest", W);
            P("medios generados: " + string.Join(", ", new[] { A, B, M, W }.Select(x => $"{Path.GetFileName(x)} ({new FileInfo(x).Length / 1024} KB)")));
        }

        static async Task<bool> Esperar(Func<bool> c, int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms) { if (c()) return true; await Task.Delay(100); }
            return c();
        }
        static void Raton(string tipo, double xBase, double yBase)
        {
            var ev = new MouseEventArgs(MouseButtons.Left, 1, (int)Math.Round(xBase * App.K), (int)Math.Round(yBase * App.K), 0);
            Editor.LineaRaton(ev, tipo);
        }
        static double YDe(string pista) { var c = Editor.CarrilY(pista); return c.y + c.alto / 2.0; }
        // arrastrar con el ratón de un punto (tamaño base) a otro, en varios pasos
        static async Task Arrastrar(double x0, double y0, double x1, double y1)
        {
            Raton("down", x0, y0);
            for (int i = 1; i <= 5; i++) { Raton("move", x0 + (x1 - x0) * i / 5, y0 + (y1 - y0) * i / 5); await Task.Delay(30); }
            Raton("up", x1, y1);
            await Task.Delay(100);
        }
        static EdiItem Item(string ruta) => Editor.E.Items.FirstOrDefault(x => x.Clip != null && x.Clip.Ruta == ruta);

        static void Captura(string nombre)
        {
            var v = Editor.V;
            using (var b = new Bitmap(v.Width, v.Height))
            {
                v.DrawToBitmap(b, new Rectangle(0, 0, v.Width, v.Height));
                // DrawToBitmap no pinta lo de WPF: la vista previa se pinta aparte y se pone encima
                try
                {
                    var gr = Editor.Grid; var m = Editor.Marco;
                    var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(640, 360, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                    rtb.Render(gr);
                    var enc = new System.Windows.Media.Imaging.PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
                    using (var ms = new MemoryStream())
                    {
                        enc.Save(ms); ms.Position = 0;
                        using (var img = Image.FromStream(ms)) using (var g = Graphics.FromImage(b))
                        {
                            var r = new Rectangle(m.Left + 1, m.Top + 1, m.Width - 2, m.Height - 2);
                            g.DrawImage(img, r);
                        }
                    }
                }
                catch (Exception ex) { P("captura WPF: " + ex.Message); }
                var ruta = Path.Combine(Sal, nombre); b.Save(ruta); P("captura: " + ruta);
            }
        }

        static async void Guion(VentanaPanel p)
        {
            try
            {
                await Task.Delay(1500);
                Editor.Mudo = true; Editor.SitioVentana = new Point(-5000, 450);
                Editor.Mostrar(A);
                var E0 = await Esperar(() => Editor.E != null && Editor.E.Items.Count == 1, 15000);
                Ok(E0, "a.mp4 añadido a VÍDEO 1");
                var E = Editor.E;
                Ok(Editor.V.Location.X <= -4000, $"ventana fuera de la pantalla ({Editor.V.Location})");
                Ok(await Esperar(() => Item(A)?.Clip.Tira != null && Item(A)?.Clip.Picos != null, 20000), "miniaturas y onda de a.mp4");

                // ---- b.mp4 a VÍDEO 1 y luego arrastrado a VÍDEO 2 (en el segundo 3) ----
                await Editor.AnadirAsync(new[] { B });
                var b = Item(B);
                Ok(b != null && b.Pista == "V1" && Math.Abs(b.Pos - 10) < 0.01, $"b.mp4 en VÍDEO 1 detrás de a ({b?.Pista} {b?.Pos:0.00})");
                await Esperar(() => b.Clip.Tira != null, 15000);
                Editor.Ir(0, false); Editor.Ajustar();
                double agarre = 3.0;   // se coge por el medio
                await Arrastrar(Editor.X(b.Pos + agarre), YDe("V1"), Editor.X(3.0 + agarre), YDe("V2"));
                Ok(b.Pista == "V2" && Math.Abs(b.Pos - 3.0) < 0.05, $"b.mp4 arrastrado a VÍDEO 2 en {b.Pos:0.000} s");
                Ok(Math.Abs(Item(A).Pos) < 0.001 && Math.Abs(Editor.Total() - 10) < 0.01, $"VÍDEO 1 se reempaqueta (total {Editor.Total():0.00})");
                Captura("editor_1_v2.png");

                // ---- audio: a AUDIO 1, moverlo al segundo 2 y recortarle el final ----
                Editor.Ir(0, false);
                await Editor.AnadirAsync(new[] { M });
                var m = Item(M);
                Ok(m != null && m.Pista == "A1" && Math.Abs(m.Pos) < 0.01, $"m.mp3 en AUDIO 1 ({m?.Pista} {m?.Pos:0.00})");
                Editor.Ajustar();
                await Arrastrar(Editor.X(m.Pos + 4), YDe("A1"), Editor.X(2.0 + 4), YDe("A1"));
                Ok(m.Pista == "A1" && Math.Abs(m.Pos - 2.0) < 0.05, $"m.mp3 movido a {m.Pos:0.000} s");
                await Arrastrar(Editor.X(Editor.FinDe(m)), YDe("A1"), Editor.X(7.0), YDe("A1"));
                Ok(Math.Abs(m.Fin - 5.0) < 0.1 && Math.Abs(Editor.FinDe(m) - 7.0) < 0.1, $"m.mp3 recortado: Ini {m.Ini:0.00} Fin {m.Fin:0.00} (acaba en {Editor.FinDe(m):0.00})");

                // ---- webm en AUDIO 2 (en el segundo 1): Windows no lo abre -> copia MP4 para la vista previa ----
                await Editor.AnadirAsync(new[] { W }, "A2", 1.0);
                var w = Item(W);
                Ok(w != null && w.Pista == "A2" && Math.Abs(w.Pos - 1.0) < 0.01, $"w.webm en AUDIO 2 ({w?.Pista} {w?.Pos:0.00})");
                Editor.Ir(2.0, false);
                bool proxy = await Esperar(() => w.Clip.Prev.EndsWith("_vista.mp4") && File.Exists(w.Clip.Prev), 40000);
                Ok(proxy, $"copia para la vista previa del webm: Proxy={w.Clip.Proxy} Prev={Path.GetFileName(w.Clip.Prev)}  msg='{E.Msg}'");

                // ---- texto ----
                Editor.Ir(1.0, false);
                Editor.TextoNuevo();
                Editor.Txt.Text = "HOLA EXE";
                var tx = E.Items.FirstOrDefault(x => x.Pista == "T");
                Ok(tx != null && tx.Texto == "HOLA EXE" && Math.Abs(tx.Pos - 1.0) < 0.01 && Math.Abs(tx.Dur - 3) < 0.01, $"texto en 1.0 s, dura {tx?.Dur:0.0} s: '{tx?.Texto}'");
                Editor.Ir(3.5, false);
                Ok(Editor.Textos["abajo"].Text == "HOLA EXE", $"texto en la vista previa: '{Editor.Textos["abajo"].Text}'");

                // ---- cortar y deshacer ----
                var a = Item(A); E.Sel = a.Id; Editor.Ir(5.0, false);
                int antes = E.Items.Count;
                Editor.Cortar();
                var trozos = E.Items.Where(x => x.Clip?.Ruta == A).OrderBy(x => x.Pos).ToList();
                Ok(E.Items.Count == antes + 1 && trozos.Count == 2 && Math.Abs(trozos[0].Fin - 5) < 0.01 && Math.Abs(trozos[1].Ini - 5) < 0.01 && Math.Abs(trozos[1].Pos - 5) < 0.01,
                    $"cortado en 5 s: {string.Join(" | ", trozos.Select(x => $"{x.Ini:0.0}-{x.Fin:0.0}@{x.Pos:0.0}"))}  msg='{E.Msg}'");
                Editor.Deshacer();
                trozos = E.Items.Where(x => x.Clip?.Ruta == A).ToList();
                Ok(E.Items.Count == antes && trozos.Count == 1 && Math.Abs(trozos[0].Fin - 10) < 0.01, $"deshecho: {E.Items.Count} elementos, a = {trozos[0].Ini:0.0}-{trozos[0].Fin:0.0}");

                // ---- reproducir y medir la sincronía ----
                Editor.Ajustar();
                await Task.Delay(500);
                Editor.Ir(2.5, true);
                double peor = 0; int medidas = 0;
                for (int ronda = 0; ronda < 3; ronda++)
                {
                    await Task.Delay(ronda == 0 ? 1600 : 700);
                    double T = E.T0 + Editor.Reloj.Elapsed.TotalSeconds;
                    var l = new List<string>();
                    foreach (var j in Editor.Jugs)
                    {
                        if (j.Item == 0 || !j.Abierto) continue;
                        var it = Editor.En(j.Pista, T); if (it == null) continue;
                        double esperado = it.Ini + (T - it.Pos) * it.Vel, d = j.Pos - esperado;
                        l.Add($"{j.Pista}{(j.Video ? "(vídeo)" : "")}={d:+0.000;-0.000}"); peor = Math.Max(peor, Math.Abs(d)); medidas++;
                    }
                    P($"  T={T:0.000}  " + string.Join("  ", l));
                    if (ronda == 0) Captura("editor_2_play.png");
                }
                int activos = Editor.Jugs.Count(j => j.Item != 0 && j.Abierto);
                Ok(medidas >= 9 && peor <= 0.05, $"sincronía: {medidas} medidas, peor desfase {peor:0.000} s (jugadores activos al final: {activos})");
                Editor.Ir(E.T, false);
                Ok(!E.Tocando, "pausa");

                // ---- exportar ----
                Editor.Ir(3.5, false);
                Editor.Exportar();
                Ok(E.Trabajo != null && E.Trabajo.StartsWith("EXPORTANDO"), $"exportando: '{E.Trabajo}'");
                await Task.Delay(800); Captura("editor_3_exportando.png");
                bool fin = await Esperar(() => E.Trabajo == null, 180000);
                Ok(fin && E.Msg.StartsWith("hecho"), $"exportado: '{E.Msg}'");
                var sal = E.Ultimo;
                Ok(File.Exists(sal), "archivo: " + sal);
                if (File.Exists(sal))
                {
                    var info = Medio.Info(sal);
                    Ok(Math.Abs(info.Dur - 10.0) < 0.15 && info.W == 854 && info.H == 480 && info.ACod != "", $"ffprobe: {info.W}x{info.H} {info.Dur:0.000} s v={info.VCod} a={info.ACod}");
                    foreach (var t in new[] { 0.5, 3.5, 8.5 })
                    {
                        var png = Path.Combine(Sal, $"editor_fotograma_{t:0.0}.png".Replace(',', '.'));
                        Ff("-ss", t.ToString(System.Globalization.CultureInfo.InvariantCulture), "-i", sal, "-frames:v", "1", png);
                        P("fotograma: " + png);
                    }
                }
                Captura("editor_4_final.png");
            }
            catch (Exception ex) { P("ERROR prueba: " + ex); fallos++; }
            finally
            {
                try { Editor.CerrarTodo(); } catch (Exception ex) { P("CerrarTodo: " + ex); }
                p.Close();
            }
        }
    }
}
