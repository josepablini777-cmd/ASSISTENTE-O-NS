// Prueba: sonidos que salen solos y skins archivadas en las opiniones. FUERA de la pantalla. (Ajustes > Descargas: PruebaExtensiones)
// No baja nada de internet: EXE_MOTOR apunta a una carpeta falsa con archivos de mentira.
// compilar.ps1 -Salida pruebas\bin\PruebaDescargas.exe -Extra pruebas\PruebaDescargas.cs -Main Exe.Pruebas.PruebaDescargas
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaDescargas
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "descargas");
        static readonly string Mot = Path.Combine(Path.GetTempPath(), "exe_pruebas", "descargas_motor");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static void Falso(string rel, int kb) { var p = Path.Combine(Mot, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllBytes(p, new byte[kb * 1024]); }
        static void Foto(Form f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static Control Buscar(Control c, string texto) { foreach (Control h in c.Controls) { if (h.Text == texto) return h; var r = Buscar(h, texto); if (r != null) return r; } return null; }
        static IEnumerable<Control> Todos(Control c) { foreach (Control h in c.Controls) { yield return h; foreach (var x in Todos(h)) yield return x; } }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            if (Directory.Exists(Mot)) Directory.Delete(Mot, true);
            Environment.SetEnvironmentVariable("EXE_MOTOR", Mot);
            // motor a medias (sin deno) y la IA de fondos entera
            Falso("yt-dlp.exe", 300); Falso(@"ffmpeg\ffmpeg.exe", 900); Falso(@"ffmpeg\ffprobe.exe", 400);
            Falso(@"ia\venv\Scripts\python.exe", 2048); Falso(@"ia\python\lib.dll", 1024); Falso(@"ia\fondo.ok", 1); Falso(@"ia\modelos\birefnet-lite.onnx", 3072);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int paso = 0;
                Form d = null;
                var reloj = new Timer { Interval = 800 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (p.Ocupado) return;
                        switch (paso++)
                        {
                            case 0:
                                // sonidos que salen solos
                                App.Aj.Sonido = true; App.Aj.SonidosAzar = false;
                                Sonidos.Azar = true; Ok(Sonidos.Mudo, "con la casilla quitada, lo que sale solo no suena");
                                Sonidos.Azar = false; Ok(!Sonidos.Mudo, "lo que haces tú sí suena");
                                App.Aj.SonidosAzar = true; Sonidos.Azar = true; Ok(!Sonidos.Mudo, "con la casilla puesta, suena todo");
                                Sonidos.Azar = false; App.Aj.Sonido = false;
                                // Kennyoung archivado: nadie opina de él al azar
                                Ok(App.Archivadas.Contains("Kennyoung"), "Kennyoung está archivado");
                                var deKenny = new HashSet<string>(p.Sk.Opina("Kennyoung"));
                                int salen = 0; for (int i = 0; i < 400; i++) if (deKenny.Contains(p.OpinionAzar())) salen++;
                                L($"opiniones de {p.SkinNombre} sobre Kennyoung: {deKenny.Count}");
                                Ok(deKenny.Count == 0 || salen == 0, "las frases sobre Kennyoung no salen (400 intentos)");
                                break;
                            default:
                                L(File.Exists(errores) ? "ERRORES:\n" + File.ReadAllText(errores) : "0 errores internos");
                                L("FALLOS " + fallos);
                                reloj.Stop(); d?.Close(); VentanaAjustes.CerrarAjustes(); Herramientas.CerrarTodo(); p.Close();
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
                if (skG != null) File.WriteAllBytes(skT, skG); else if (File.Exists(skT)) File.Delete(skT);
                if (ajG != null) File.WriteAllBytes(ajT, ajG); else if (File.Exists(ajT)) File.Delete(ajT);
            }
        }
    }
}
