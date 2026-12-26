// La intro de Asha: la pinta a 25 cuadros por segundo sin esperar al reloj (EXE_ASHA_CUADROS = carpeta) y luego la deja correr de verdad para ver que acaba sola y SALTAR va.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Windows.Forms;
namespace Exe.Pruebas
{
    public static class PruebaAshaIntro
    {
        [STAThread]
        public static void Main()
        {
            var sal = Path.Combine(Path.GetTempPath(), @"exe_pruebas\asha"); Directory.CreateDirectory(Path.Combine(sal, "c")); var log = new List<string>(); int fallos = 0; void Mira(bool ok, string x) { if (!ok) fallos++; log.Add((ok ? "bien   " : "FALLO  ") + x); }
            Programa.Iniciar(); var aj = App.Aj; aj.Sonido = false; aj.Posicion = false; aj.Guia = true; aj.Intros = false; aj.Epilepsia = false; VentanaPanel.Arrancar = pi => { };
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; int paso = 0, t0 = 0, espera = 0; var t = new Timer { Interval = 40 };
            t.Tick += (s, e) =>
            {
                try
                {
                    p.Location = new Point(-5000, 100); if (p.AvisoAbierto) { p.CerrarAviso(); return; } if (App.Ahora < espera) return;
                    if (paso == 0) { if (p.Ocupado) return; p.SkinNombre = "Asha"; p.Construir(); espera = App.Ahora + 500; paso = 1; }
                    else if (paso == 1)
                    {
                        t.Stop(); aj.Intros = true; Asha.PruebaMs = 0; p.Es.Llegar(null); Mira(p.IntroActiva, "sale la intro"); double peor = 0, suma = 0; int n = 0;
                        for (int ms = 0; ms < 8300; ms += 40, n++) { Asha.PruebaMs = ms; using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { var w = Stopwatch.StartNew(); p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); double m = w.Elapsed.TotalMilliseconds; suma += m; peor = Math.Max(peor, m); b.Save(Path.Combine(sal, "c", $"{n:000}.jpg"), ImageFormat.Jpeg); } }
                        Mira(suma / n < 30, $"cada cuadro {suma / n:0.0} ms (el peor {peor:0})"); Asha.PruebaMs = -1; p.IntroQuitar(false); p.Es.Llegar(null); t0 = App.Ahora; paso = 2; t.Start();
                    }
                    else if (paso == 2) { if (p.IntroActiva && App.Ahora - t0 < 14000) return; int d = App.Ahora - t0; Mira(!p.IntroActiva && d > 7800 && d < 10000, $"acaba sola a los {d} ms"); p.Es.Llegar(null); espera = App.Ahora + 1500; paso = 3; }
                    else if (paso == 3) { p.SaltarIntro(); espera = App.Ahora + 600; paso = 4; }
                    else if (paso == 4) { Mira(!p.IntroActiva, "SALTAR la quita"); espera = App.Ahora + 1500; paso = 5; }
                    else { Mira(p.Status.Text.Length > 5, "y saluda: " + p.Status.Text); t.Stop(); p.Close(); }
                }
                catch (Exception ex) { fallos++; log.Add("ERROR " + ex); t.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => t.Start(); Application.Run(p); log.Add(fallos + " fallos"); File.WriteAllLines(Path.Combine(sal, "resultado.txt"), log);
        }
    }
}
