// La skin Asha fuera de la pantalla: una foto por cada cosa que hace, en %TEMP%\exe_pruebas\asha. Va en una carpeta aislada: bash pruebas/asha.sh <carpeta nueva>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaAsha
    {
        [STAThread]
        public static void Main()
        {
            var sal = Path.Combine(Path.GetTempPath(), @"exe_pruebas\asha"); Directory.CreateDirectory(sal); var log = new List<string>(); int fallos = 0;
            void Mira(bool ok, string t) { if (!ok) fallos++; log.Add((ok ? "bien   " : "FALLO  ") + t); }
            Programa.Iniciar(); var aj = App.Aj; aj.Sonido = false; aj.Posicion = false; aj.Guia = true; aj.Intros = false; aj.Epilepsia = false; VentanaPanel.Arrancar = pi => { };
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            void Foto(string n) { using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(sal, n + ".png")); } }
            int paso = 0, espera = 0; var t = new Timer { Interval = 60 };
            t.Tick += (s, e) =>
            {
                try
                {
                    p.Location = new Point(-5000, 100); if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                    if (App.Ahora < espera || p.Ocupado) return;
                    switch (paso++)
                    {
                        case 0: p.SkinNombre = "Asha"; p.Construir(); p.Es.Llegar(null); Mira(p.Es is Asha, "la skin usa su estilo"); espera = App.Ahora + 2600; break;
                        case 1: Foto("1 saludo"); p.Es.ClicActor("A"); espera = App.Ahora + 900; break;
                        case 2: Foto("2 caricia"); for (int i = 0; i < 5; i++) p.Es.ClicActor("A"); espera = App.Ahora + 2600; break;
                        case 3: Foto("3 enfado"); Mira(p.Sk.L("Enfado").Exists(x => x.StartsWith(p.Status.Text.TrimEnd()) && p.Status.Text.Length > 5), "a la sexta caricia se enfada: " + p.Status.Text); espera = App.Ahora + 8500; break;
                        case 4: p.Es.AlAbrirApp(App.Botones[0], p.Sk.Frases[1]); espera = App.Ahora + 2600; break;
                        case 5: Foto("4 vende"); p.Pestana = 1; p.MostrarPagina(); p.Es.Idle(0); espera = App.Ahora + 3500; break;
                        case 6:
                            Foto("5 suspira"); using (var b = new Bitmap(p.Width, p.Height)) using (var g = Graphics.FromImage(b))
                            {
                                g.ScaleTransform(App.K, App.K); p.Es.PintarEscena(g, 760, 320); var sw = Stopwatch.StartNew(); for (int i = 0; i < 100; i++) p.Es.PintarEscena(g, 760, 320);
                                double ms = sw.ElapsedMilliseconds / 100.0; Mira(ms < 25, $"pinta la escena en {ms:0.0} ms");
                            }
                            break;
                        case 7: aj.Epilepsia = true; espera = App.Ahora + 8000; break;
                        case 8:
                            using (var a = new Bitmap(p.Width, p.Height)) using (var b = new Bitmap(p.Width, p.Height))
                            {
                                void Pinta(Bitmap m) { using (var g = Graphics.FromImage(m)) { g.ScaleTransform(App.K, App.K); p.Es.PintarEscena(g, 760, 320); } }
                                Pinta(a); System.Threading.Thread.Sleep(700); Pinta(b); int dif = 0; for (int y = 60; y < a.Height; y += 3) for (int x = 410; x < a.Width; x += 3) if (a.GetPixel(x, y) != b.GetPixel(x, y)) dif++;
                                Mira(dif == 0, $"con epilepsia está quieta ({dif} puntos distintos)");
                            }
                            break;
                        default: t.Stop(); p.Close(); break;
                    }
                }
                catch (Exception ex) { fallos++; log.Add("ERROR " + ex); t.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => t.Start(); Application.Run(p);
            log.Add(fallos + " fallos"); File.WriteAllLines(Path.Combine(sal, "resultado.txt"), log);
        }
    }
}
