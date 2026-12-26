// ¿Aguanta la skin? EXE_TK = r (en reposo: cuánto procesador gasta), m (machacarla: clics, apps, frases, breakcore), s (cambiar de skin con su intro), d (milisegundos por cuadro).
// EXE_TK_SKIN = Token. Con el sonido encendido y el volumen a 0 (no se oye): como lo tenía el usuario el 26/12/2026. «pausa» = lo más que la ventana ha estado sin contestar.
using System; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Windows.Forms;
namespace Exe.Pruebas
{
    static class PruebaTokenAguante
    {
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr h, int q);
        [STAThread]
        static void Main()
        {
            foreach (var (k, v) in new[] { ("EXE_UNICO", "tk" + Process.GetCurrentProcess().Id), ("EXE_VOZ_PRUEBA", "1"), ("EXE_FONDO_PRUEBA", "1"), ("EXE_YT_PRUEBA", "1") }) Environment.SetEnvironmentVariable(k, v);
            string modo = Environment.GetEnvironmentVariable("EXE_TK") ?? "r", skin = Environment.GetEnvironmentVariable("EXE_TK_SKIN") ?? "Token"; int seg = int.Parse(Environment.GetEnvironmentVariable("EXE_TK_SEG") ?? "40");
            Programa.Iniciar(); var aj = App.Aj; aj.Sonido = true; aj.Volumen = 0; aj.Guia = true; aj.Posicion = false; aj.Intros = modo == "s"; aj.Epilepsia = false; aj.Tamano = 1.2; App.K = (float)(App.DpiBase * 1.2); VentanaPanel.Arrancar = pi => { };
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; var web = App.Botones.First(b => !b.Abrir.StartsWith("c00lgui:"));
            var yo = Process.GetCurrentProcess(); var az = new Random(5); long n = 0, ult = 0, t0 = 0; double cpu0 = 0, peor = 0; bool listo = false; var reloj = Stopwatch.StartNew(); long mide = 0;
            var t = new Timer { Interval = 45 };
            void Di(string q) { yo.Refresh(); Console.WriteLine($"{q} {skin}: procesador {(yo.TotalProcessorTime.TotalMilliseconds - cpu0) / (reloj.ElapsedMilliseconds - t0) * 100:0} % de un nucleo, pausa {peor:0} ms, dibujo {GetGuiResources(yo.Handle, 0)}, ventanas {GetGuiResources(yo.Handle, 1)}, abiertos {yo.HandleCount}, hilos {yo.Threads.Count}, memoria {yo.PrivateMemorySize64 >> 20} MB, acciones {n}"); }
            t.Tick += (s, e) =>
            {
                try
                {
                    if (p.Left > -3000) p.Location = new Point(-5000, 100); if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                    long a = reloj.ElapsedMilliseconds;
                    if (!listo) { if (p.IntroActiva) { p.SaltarIntro(); return; } if (p.Ocupado) return; if (p.SkinNombre != skin) { p.AplicarSkin(skin); return; } if (t0 == 0) { t0 = a; return; } if (a - t0 < 3000) return; listo = true; yo.Refresh(); cpu0 = yo.TotalProcessorTime.TotalMilliseconds; t0 = ult = mide = a; return; }
                    peor = Math.Max(peor, a - ult); ult = a;
                    if (a - mide > seg * 500) { mide = a; Di("  va"); }
                    if (a - t0 > seg * 1000) { t.Stop(); Di("FIN " + modo); p.Close(); Application.ExitThread(); return; }
                    if (modo == "d")   // lo que cuesta dibujar: panel, breakcore y pantalla completa; las fotos, para comparar dos versiones
                    {
                        t.Stop(); int an = (int)(p.ClientSize.Width / App.K), al = (int)(p.ClientSize.Height / App.K) - p.Es.Disp.Barra;
                        void Pinta(string q, float z, float dx, float dy)
                        {
                            foreach (var ac in p.Actores.Values) { ac.OX = ac.OY = 0; ac.Flash = 0; }
                            using (var b = new Bitmap((int)(an * z) + 40, (int)(al * z) + 40)) using (var g = Graphics.FromImage(b))
                            {
                                g.TranslateTransform(dx, dy); g.ScaleTransform(z, z); var ms = new System.Collections.Generic.List<double>();
                                for (int i = 0; i < 40; i++) { var w = Stopwatch.StartNew(); p.Es.PintarEscena(g, an, al); g.Flush(); ms.Add(w.Elapsed.TotalMilliseconds); }
                                Console.WriteLine($"{q}: primero {ms[0]:0.0} ms, normal {ms.OrderBy(x => x).ElementAt(20):0.0} ms"); b.Save(q + ".png");
                            }
                        }
                        Pinta("panel", App.K, 0, 0); Pinta("grande", 3.1f, 7.4f, 5.7f); for (int i = 0; i < 5; i++) p.Es.ClicActor("K"); Pinta("breakcore", App.K, 0, 0); p.Close(); Application.ExitThread(); return;
                    }
                    if (modo == "m") { n++; int q = az.Next(10); if (q < 5) p.Es.ClicActor("K"); else if (q < 7) p.Lanzar(web); else if (q == 7) p.Es.NoEncontrada(web); else if (q == 8) p.Es.Idle(az.Next(100)); else p.Es.RatonAbajo(new PointF(az.Next(400, 750), az.Next(60, 300)), MouseButtons.Left); }
                    else if (modo == "s" && !p.Ocupado && az.Next(12) == 0) { n++; for (int i = 0; i < 5 && p.SkinNombre == skin; i++) p.Es.ClicActor("K"); p.AplicarSkin(p.SkinNombre == skin ? "Tetra" : skin); }
                    else if (modo == "s" && p.IntroActiva && az.Next(70) == 0) p.SaltarIntro();
                }
                catch (Exception ex) { Console.WriteLine("FALLA " + ex); t.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => t.Start(); Application.Run(p);
            var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); Console.WriteLine("errores internos: " + (File.Exists(er) ? File.ReadAllText(er) : "0"));
        }
    }
}
