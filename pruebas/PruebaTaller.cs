// Prueba del taller de archivos FUERA de la pantalla: genera vídeo, audio e imagen de prueba con ffmpeg en
// %TEMP%\exe_pruebas\taller, los abre en el taller y hace varias operaciones (convertir, GIF, comprimir, sin fondo...).
// Comprueba cada resultado con ffprobe y guarda capturas en %TEMP%\exe_pruebas\taller_*.png.
// Guarda y devuelve skin.txt, ajustes.txt y botones.txt.
// Compilar:  compilar.ps1 -Salida pruebas\bin\PruebaTaller.exe -Extra pruebas\PruebaTaller.cs -Main Exe.Pruebas.PruebaTaller
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaTaller
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas");
        static readonly string Dir = Path.Combine(Sal, "taller");
        static readonly List<string> log = new List<string>();
        static int fallos; static string logTaller = "";
        static void P(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "taller_vivo.txt"), log); }
        static void Ok(bool si, string que) { if (!si) fallos++; P((si ? "OK    " : "FALLO ") + que); }

        static string Correr(string exe, params string[] a)
        {
            var psi = new ProcessStartInfo(exe, Util.Args(a)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
            using (var p = Process.Start(psi)) { var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEnd(); p.WaitForExit(); if (p.ExitCode != 0) P("  ! " + exe + ": " + e.Trim()); return o.Result.Trim(); }
        }
        static string Sonda(string ruta, string campos) => Correr(Motor.Fp, "-v", "error", "-show_entries", campos, "-of", "csv=p=0", ruta);
        static void Foto(string nombre)
        {
            try { using (var b = Taller.Captura()) b.Save(Path.Combine(Sal, "taller_" + nombre + ".png")); }
            catch (Exception ex) { P("captura " + nombre + ": " + ex.Message); }
        }

        [STAThread]
        public static void Main()
        {
            Environment.SetEnvironmentVariable("EXE_MOTOR", @"C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas");
            Directory.CreateDirectory(Sal);
            if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Sal, "taller_*")) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var copias = new Dictionary<string, byte[]>();
            foreach (var n in new[] { "skin.txt", "ajustes.txt", "botones.txt" }) { var r = Path.Combine(App.Raiz, n); copias[r] = File.Exists(r) ? File.ReadAllBytes(r) : null; }
            var py = Path.Combine(Motor.Dir, @"ia\c00lgui_ia.py"); var pyAntes = File.Exists(py) ? File.GetLastWriteTimeUtc(py) : DateTime.MinValue;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false; App.Aj.Epilepsia = false;
                App.Aj.TalModo = "convertir"; App.Aj.TalTam = 10; App.Aj.TalGif = "ligero";
                P("ffmpeg = " + Motor.Ff); P("ffprobe = " + Motor.Fp);

                // material de prueba
                string video = Path.Combine(Dir, "video prueba.mp4"), audio = Path.Combine(Dir, "audio.wav"), img = Path.Combine(Dir, "imagen.png");
                var sw = Stopwatch.StartNew();
                Correr(Motor.Ff, "-y", "-v", "error", "-f", "lavfi", "-i", "testsrc2=size=1280x720:rate=30,noise=alls=30:allf=t", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=44100",
                    "-t", "20", "-c:v", "libx264", "-preset", "ultrafast", "-crf", "20", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "128k", "-shortest", video);
                Correr(Motor.Ff, "-y", "-v", "error", "-f", "lavfi", "-i", "sine=frequency=660:sample_rate=44100:duration=5", audio);
                Correr(Motor.Ff, "-y", "-v", "error", "-f", "lavfi", "-i", "color=c=white:s=320x240,drawbox=x=100:y=60:w=120:h=120:color=red:t=fill", "-frames:v", "1", img);
                P($"material: vídeo {Util.Tam(new FileInfo(video).Length)}, audio {Util.Tam(new FileInfo(audio).Length)}, imagen {Util.Tam(new FileInfo(img).Length)} ({sw.ElapsedMilliseconds} ms)");

                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                // pasos: (qué hacer, qué comprobar al acabar)
                var pasos = new List<(string nombre, Action hacer, Action comprobar)>();
                string Ult() => Taller.UltimaSalida;
                void Cargar(string r) { Taller.Mostrar(r); }
                pasos.Add(("abrir vídeo", () => Cargar(video), () =>
                {
                    Ok(Taller.TipoActual == "video", "vídeo reconocido como 'video' (" + Taller.TipoActual + ")");
                    Ok(Taller.TextoGo == "CONVERTIR A MP4", "botón grande = '" + Taller.TextoGo + "'");
                    Foto("1_video");
                }));
                pasos.Add(("vídeo -> MP3", () => { Taller.ElegirModo("convertir"); Taller.PonerFormato("MP3"); Taller.Pulsar(); }, () =>
                {
                    Ok(Taller.FaseActual == "listo" && Ult().EndsWith("video prueba (c00l).mp3"), "MP3 creado: " + Ult());
                    var s = Sonda(Ult(), "stream=codec_name"); Ok(s == "mp3", "ffprobe MP3: " + s);
                    Foto("2_mp3");
                }));
                pasos.Add(("vídeo -> MKV (copia)", () => { Taller.PonerFormato("MKV"); Taller.Pulsar(); }, () =>
                {
                    Ok(Taller.FaseActual == "listo" && Ult().EndsWith(".mkv"), "MKV creado: " + Ult());
                    var s = Sonda(Ult(), "stream=codec_name").Replace("\r", "").Replace("\n", ","); Ok(s == "h264,aac", "ffprobe MKV: " + s);
                    Ok(Taller.TextoLog.Contains("se copia tal cual"), "avisa de que se copia sin recodificar");
                }));
                pasos.Add(("vídeo -> WEBM", () => { Taller.PonerFormato("WEBM"); Taller.Pulsar(); }, () =>
                {
                    var s = Sonda(Ult(), "stream=codec_name").Replace("\r", "").Replace("\n", ","); Ok(Taller.FaseActual == "listo" && s == "vp9,opus", "WEBM: " + s);
                }));
                pasos.Add(("GIF mal escrito", () => { Taller.ElegirModo("gif"); Taller.PonerTrozo("abc", ""); Taller.Pulsar(); }, () =>
                {
                    Ok(Taller.TextoLog.Contains("No entiendo el tiempo"), "tiempo mal escrito avisado");
                }));
                pasos.Add(("GIF 0:02 -> 0:05", () => { Taller.PonerTrozo("0:02", "0:05"); Taller.Pulsar(); }, () =>
                {
                    var s = Sonda(Ult(), "stream=codec_name,width"); Ok(Taller.FaseActual == "listo" && s == "gif,320", "GIF ligero: " + s);
                    Foto("3_gif");
                }));
                bool fotoComp = false;
                pasos.Add(("comprimir a 10 MB", () => { Taller.ElegirModo("comprimir"); Taller.Pulsar(); fotoComp = false; }, () =>
                {
                    long tam = File.Exists(Ult()) ? new FileInfo(Ult()).Length : -1;
                    var s = Sonda(Ult(), "stream=codec_name").Replace("\r", "").Replace("\n", ",");
                    Ok(Taller.FaseActual == "listo" && tam > 0 && tam <= 10000000 && s == "h264,aac", $"comprimido: {Util.Tam(tam)} {s}");
                    Ok(!File.Exists(Path.Combine(Path.GetTempPath(), "exe_pase-0.log")), "registro de dos pasadas borrado");
                    Foto("5_comprimido");
                }));
                pasos.Add(("cancelar", () => { Taller.ElegirModo("convertir"); Taller.PonerFormato("MP4"); Taller.Pulsar(); Taller.Pulsar(); }, () =>
                {
                    Ok(Taller.FaseActual == "cancelado", "cancelado (fase=" + Taller.FaseActual + ")");
                    Ok(!File.Exists(Path.Combine(Dir, "video prueba (c00l 2).mp4")), "la salida a medias se borra al cancelar");
                }));
                pasos.Add(("abrir audio", () => Cargar(audio), () =>
                {
                    Ok(Taller.TipoActual == "audio", "audio reconocido (" + Taller.TipoActual + ")");
                    Taller.ElegirModo("gif"); Ok(Taller.TextoLog.Contains("Un GIF necesita vídeo"), "GIF con audio rechazado");
                }));
                pasos.Add(("audio -> FLAC", () => { Taller.ElegirModo("convertir"); Taller.PonerFormato("FLAC"); Taller.Pulsar(); }, () =>
                {
                    var s = Sonda(Ult(), "stream=codec_name"); Ok(Taller.FaseActual == "listo" && s == "flac", "FLAC: " + s);
                    Foto("6_audio");
                }));
                pasos.Add(("abrir imagen", () => Cargar(img), () =>
                {
                    Ok(Taller.TipoActual == "imagen", "imagen reconocida (" + Taller.TipoActual + ")");
                    Ok(Taller.TextoGo == "CONVERTIR A PNG", "botón = " + Taller.TextoGo);
                }));
                foreach (var (fmt, cod) in new[] { ("JPG", "mjpeg"), ("WEBP", "webp"), ("ICO", "bmp"), ("BMP", "bmp") })
                    pasos.Add(("imagen -> " + fmt, () => { Taller.PonerFormato(fmt); Taller.Pulsar(); }, () =>
                    {
                        var s = Sonda(Ult(), "stream=codec_name"); Ok(Taller.FaseActual == "listo" && Ult().EndsWith("." + fmt.ToLower()) && s.StartsWith(cod), $"{fmt}: {Path.GetFileName(Ult())} {s}");
                        if (fmt == "WEBP") Foto("7_imagen");
                    }));
                pasos.Add(("SIN FONDO (IA)", () => { Taller.ElegirModo("fondo"); P("  botón: " + Taller.TextoGo); Foto("8_fondo_antes"); Taller.Pulsar(); }, () =>
                {
                    var s = Sonda(Ult(), "stream=codec_name,pix_fmt"); Ok(Taller.FaseActual == "listo" && s == "png,rgba", "sin fondo: " + Path.GetFileName(Ult()) + " " + s);
                    if (Taller.FaseActual != "listo") P(Taller.TextoLog);
                    Foto("9_fondo");
                }));

                int i = -1, espera = 0, t0 = App.Ahora; bool enMarcha = false; int inicio = 0;
                var reloj = new Timer { Interval = 150 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (Taller.Ventana != null && !Taller.Ventana.IsDisposed && Taller.Ventana.Left > -4000) Taller.Ventana.Location = new Point(-5000, 600);
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1500 || ahora < espera) return;
                        if (enMarcha)
                        {
                            if (Taller.Trabajando)
                            {
                                if (pasos[i].nombre.StartsWith("comprimir") && !fotoComp && ahora - inicio > 2500) { Foto("4_comprimiendo"); fotoComp = true; }
                                if (ahora - inicio > 300000) { P("FALLO tiempo agotado en " + pasos[i].nombre); fallos++; Taller.Pulsar(); }
                                return;
                            }
                            P($"  ({pasos[i].nombre}: {ahora - inicio} ms)");
                            pasos[i].comprobar(); enMarcha = false; espera = ahora + 300; return;
                        }
                        if (++i >= pasos.Count) { reloj.Stop(); logTaller = Taller.TextoLog; Herramientas.CerrarTodo(); p.Close(); return; }
                        P("--- " + pasos[i].nombre);
                        inicio = ahora; pasos[i].hacer(); enMarcha = true; espera = ahora + 400;
                    }
                    catch (Exception ex) { P("ERROR prueba: " + ex); fallos++; reloj.Stop(); try { Herramientas.CerrarTodo(); } catch { } p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { P("ERROR fatal: " + ex); fallos++; }
            finally
            {
                foreach (var kv in copias) { if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); }
                Ok(!File.Exists(py) || File.GetLastWriteTimeUtc(py) == pyAntes, "c00lgui_ia.py de c00lgui sin tocar");
                P("log del taller:\n" + logTaller);
                P(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "errores internos: 0");
                P($"FIN · fallos: {fallos}");
            }
        }
    }
}
