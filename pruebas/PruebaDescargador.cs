// Prueba del descargador FUERA de la pantalla: abre la ventana en X = -5000, pulsa modo/calidad, prueba un enlace malo,
// baja un vídeo corto (MP4 y MP3), lee una canción de Spotify y la cancela, recolorea con otra skin y cierra.
// Capturas en %TEMP%\exe_pruebas\descargador_*.png y registro en %TEMP%\exe_pruebas\descargador.txt.
// Guarda y devuelve skin.txt, ajustes.txt y botones.txt.
// Compilar:  compilar.ps1 -Salida pruebas\bin\PruebaDescargador.exe -Extra pruebas\PruebaDescargador.cs -Main Exe.Pruebas.PruebaDescargador
// Lanzar con EXE_MOTOR=C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas para que encuentre yt-dlp y ffmpeg.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaDescargador
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas");
        static readonly string Dl = Path.Combine(Sal, "dl");
        static readonly List<string> log = new List<string>();
        static void P(string t) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "descargador.txt"), log); }

        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
        static void Foto(string nombre)
        {
            var f = Descargador.vDsc; if (f == null || f.IsDisposed) { P("sin ventana para " + nombre); return; }
            f.Location = new Point(-5000, 100);
            f.Refresh();
            using (var b = new Bitmap(f.Width, f.Height))
            {
                using (var g = Graphics.FromImage(b)) { var hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                b.Save(Path.Combine(Sal, $"descargador_{nombre}.png"));
            }
            P("captura " + nombre);
        }
        static string TextoLog => Descargador.dscLog?.Text ?? "";
        static void Pulsar(Button b) { b.PerformClick(); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal, "descargador_*")) File.Delete(f);
            if (Directory.Exists(Dl)) Directory.Delete(Dl, true);
            Directory.CreateDirectory(Dl);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var copias = new Dictionary<string, byte[]>();
            foreach (var n in new[] { "skin.txt", "ajustes.txt", "botones.txt" }) { var r = Path.Combine(App.Raiz, n); copias[r] = File.Exists(r) ? File.ReadAllBytes(r) : null; }
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Encima = false;
                App.Aj.DscCarpeta = Dl; App.Aj.DscModo = "video"; App.Aj.DscCalidad = "max";
                P("motor: yt=" + Motor.Yt + " ff=" + Motor.Ff + " de=" + Motor.De);
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 900) };
                const string video = "https://www.youtube.com/watch?v=jNQXAC9IVRw";   // "Me at the zoo", 19 s
                int t0 = 0; bool fotoBajando = false;
                var pasos = new List<Func<bool>>
                {
                    () => Environment.TickCount - t0 > 1500,
                    () =>
                    {
                        p.Location = new Point(-5000, 900);
                        Descargador.Mostrar();
                        Descargador.vDsc.Location = new Point(-5000, 100);
                        P($"ventana: {Descargador.vDsc.Width}x{Descargador.vDsc.Height} en {Descargador.vDsc.Location} registrada={Herramientas.Ventanas.Contains(Descargador.vDsc)} K={App.K}");
                        P("botón grande: " + Descargador.dscBtnGo.Text + " | motor: " + Descargador.dsc.Motor);
                        return true;
                    },
                    () => { Foto("1_inicio"); P("consola:\n" + TextoLog); return true; },
                    () =>
                    {
                        Pulsar(Descargador.dscBtnAudio);
                        P($"modo tras SOLO AUDIO = {App.Aj.DscModo}  (cal. apagadas: fore={Descargador.dscBtnCal[0].ForeColor})");
                        Foto("2_audio");
                        Pulsar(Descargador.dscBtnVideo); Pulsar(Descargador.dscBtnCal[3]);
                        P($"modo={App.Aj.DscModo} calidad={App.Aj.DscCalidad}  480 marcado={Descargador.dscBtnCal[3].BackColor}");
                        Descargador.Pestana("canciones"); Foto("2b_pestana_canciones"); Descargador.Pestana("consola");
                        return true;
                    },
                    () =>
                    {
                        Descargador.dscUrl.Text = "hola"; Descargador.Go();
                        P("enlace malo -> " + (TextoLog.Contains("Pega primero un enlace") ? "OK aviso" : "FALLO"));
                        Descargador.dscUrl.Text = "https://example.com/"; Descargador.Go();
                        P("example.com -> trabajo=" + Descargador.dsc.Trabajo + " botón=" + Descargador.dscBtnGo.Text);
                        t0 = Environment.TickCount; return true;
                    },
                    () => Descargador.dsc.Trabajo == null || Environment.TickCount - t0 > 60000,
                    () =>
                    {
                        P($"example.com fin: fase={Descargador.dsc.Fase} error='{Descargador.dsc.Error}'");
                        Foto("3_error");
                        Descargador.dscUrl.Text = video; Descargador.Go(); t0 = Environment.TickCount;
                        P("vídeo 480p: trabajo=" + Descargador.dsc.Trabajo); return true;
                    },
                    () =>
                    {
                        var d = Descargador.dsc;
                        if (!fotoBajando && d.Trabajo == "bajar" && d.Got > 0) { fotoBajando = true; Foto("4_bajando"); P($"bajando: pct={d.Pct:0.00} got={d.Got} tot={d.Tot} vel={d.Vel} parte={d.Parte} tit='{d.Titulo}'"); }
                        return d.Trabajo == null || Environment.TickCount - t0 > 180000;
                    },
                    () =>
                    {
                        var d = Descargador.dsc;
                        P($"vídeo fin: fase={d.Fase} archivo='{d.Archivo}' existe={File.Exists(d.Archivo ?? "")} tam={(File.Exists(d.Archivo ?? "") ? new FileInfo(d.Archivo).Length : 0)} ultimo='{d.Ultimo}'");
                        Foto("5_listo");
                        Pulsar(Descargador.dscBtnAudio); Descargador.Go(); t0 = Environment.TickCount; fotoBajando = false;
                        P("audio MP3: trabajo=" + d.Trabajo); return true;
                    },
                    () =>
                    {
                        var d = Descargador.dsc;
                        if (!fotoBajando && d.Trabajo == "bajar" && d.Pct >= 1.0 && string.IsNullOrEmpty(d.Archivo)) { fotoBajando = true; Foto("6_convirtiendo"); }
                        return d.Trabajo == null || Environment.TickCount - t0 > 180000;
                    },
                    () =>
                    {
                        var d = Descargador.dsc;
                        P($"audio fin: fase={d.Fase} archivo='{d.Archivo}' mp3={d.Archivo?.EndsWith(".mp3")} existe={File.Exists(d.Archivo ?? "")}");
                        Foto("7_mp3");
                        Descargador.dscUrl.Text = "https://open.spotify.com/intl-es/track/4uLU6hMCjMI75M1A2tKUQC?si=x";
                        var sp = Descargador.SpEnlace(Descargador.dscUrl.Text); P("Sp-Enlace: " + sp);
                        P("SpLimpio('a/b:c?. ') = '" + Descargador.SpLimpio("a/b:c?. ") + "'");
                        Descargador.Go(); t0 = Environment.TickCount; return true;
                    },
                    () =>
                    {
                        var d = Descargador.dsc;
                        return (d.Trabajo == "spotify" && d.SpPaso == "bajar") || d.Trabajo == null || Environment.TickCount - t0 > 40000;
                    },
                    () =>
                    {
                        var d = Descargador.dsc;
                        P($"spotify: trabajo={d.Trabajo} paso={d.SpPaso} nombre='{d.SpNombre}' canciones={d.Canciones?.Count} carpeta='{d.SpCarpeta}' fase={d.Fase} err='{d.Error}'");
                        if (d.Canciones != null) foreach (var c in d.Canciones) P($"   {c.N} {c.Artistas} - {c.Titulo} ({c.Dur} s) [{c.Estado}]");
                        Foto("8_spotify");
                        if (d.Trabajo != null) { Descargador.Go(); P("cancelado pulsado"); }
                        t0 = Environment.TickCount; return true;
                    },
                    () => Descargador.dsc.Trabajo == null || Environment.TickCount - t0 > 20000,
                    () =>
                    {
                        var d = Descargador.dsc;
                        var tmp = string.IsNullOrEmpty(d.SpCarpeta) ? 0 : Directory.GetFiles(d.SpCarpeta, "_c00l_tmp_*").Length;
                        P($"tras cancelar: trabajo={d.Trabajo} fase={d.Fase} temporales={tmp} estados={string.Join(",", (d.Canciones ?? new List<Descargador.Cancion>()).Select(c => c.Estado))}");
                        Foto("9_cancelado");
                        // recolorear: otra skin con otro acento
                        var antes = Tema.Acento(); var viejaSkin = p.SkinNombre;
                        foreach (var s in App.OrdenSkins)
                        {
                            p.SkinNombre = s;
                            var a = Tema.Acento();
                            if (Math.Abs(a.R - antes.R) + Math.Abs(a.G - antes.G) + Math.Abs(a.B - antes.B) > 200) break;
                        }
                        p.Construir(); p.Location = new Point(-5000, 900);
                        P($"recolor: {viejaSkin} -> {p.SkinNombre} acento {antes} -> {Tema.Acento()}  borde URL={Descargador.dscUrl.Parent.Parent.BackColor}");
                        Descargador.Pestana("consola");
                        return true;
                    },
                    () => { Foto("10_recolor"); Descargador.Pestana("canciones"); Foto("11_recolor_canciones"); return true; },
                    () =>
                    {
                        Descargador.CerrarTodo();
                        P($"CerrarTodo: vDsc={(Descargador.vDsc == null ? "null" : "viva")} ventanas={Herramientas.Ventanas.Count}");
                        P("archivos en dl: " + string.Join(" | ", Directory.GetFiles(Dl, "*", SearchOption.AllDirectories).Select(Path.GetFileName)));
                        return true;
                    },
                };
                int i = 0;
                var reloj = new Timer { Interval = 200 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 900);
                        if (Descargador.vDsc != null && !Descargador.vDsc.IsDisposed && Descargador.vDsc.Left != -5000) Descargador.vDsc.Location = new Point(-5000, 100);
                        if (i >= pasos.Count) { reloj.Stop(); p.Close(); return; }
                        if (pasos[i]()) i++;
                    }
                    catch (Exception ex) { P("ERROR prueba (paso " + i + "): " + ex); reloj.Stop(); try { Descargador.CerrarTodo(); } catch { } p.Close(); }
                };
                p.Shown += (s, e) => { t0 = Environment.TickCount; reloj.Start(); };
                Application.Run(p);
            }
            catch (Exception ex) { P("ERROR fatal: " + ex); }
            finally
            {
                foreach (var kv in copias) { if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); }
                P(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "errores internos: 0");
                P("FIN");
            }
        }
    }
}
