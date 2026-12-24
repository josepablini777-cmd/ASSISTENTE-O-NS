// Cuánto tarda en pintarse cada skin (escena) y cada intro (cuadro). EXE_PARTE=0/4 = solo ese trozo. EXE_SOLO=a,b = solo esas.
// Bien: menos de 25 ms por cuadro. El programa pinta un cuadro de intro cada 45 ms.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.Drawing.Imaging; using System.Linq; using System.Reflection; using System.Windows.Forms;
namespace Exe.Pruebas
{
    static class PruebaRapidez
    {
        [STAThread]
        static void Main()
        {
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Posicion = false; App.Aj.Intros = true; App.Aj.Epilepsia = false; VentanaPanel.Arrancar = pi => { };
            var pt = (Environment.GetEnvironmentVariable("EXE_PARTE") ?? "0/1").Split('/'); int pq = int.Parse(pt[0]), pn = int.Parse(pt[1]);
            var solo = Environment.GetEnvironmentVariable("EXE_SOLO")?.Split(',');
            var cola = new Queue<string>(App.OrdenSkins.Where(x => solo == null ? !App.Archivadas.Contains(x) : solo.Contains(x)).Where((_, n) => n % pn == pq));
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            var fPintar = typeof(VentanaPanel).GetField("iPintar", BindingFlags.NonPublic | BindingFlags.Instance);
            string sk = null; int fase = 0, t0 = 0; var ms = new List<double>(); var bmp = new Bitmap(1400, 900, PixelFormat.Format32bppPArgb);
            var r = new Timer { Interval = 60 };
            double Mide(Action<Graphics> a) { using (var g = Graphics.FromImage(bmp)) { g.ScaleTransform(App.K, App.K); var w = Stopwatch.StartNew(); a(g); return w.Elapsed.TotalMilliseconds; } }
            r.Tick += (s, e) =>
            {
                try
                {
                    p.Location = new Point(-5000, 100);
                    if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                    if (fase == 0)
                    {
                        if (p.IntroActiva) { p.SaltarIntro(); return; }
                        if (p.Ocupado) return;
                        if (cola.Count == 0) { r.Stop(); p.Close(); return; }
                        if (cola.Peek() == p.SkinNombre) { p.AplicarSkin(p.SkinNombre == "Angela" ? "SeaDrive" : "Angela"); return; }
                        sk = cola.Dequeue(); p.AplicarSkin(sk); fase = 1; t0 = App.Ahora; ms.Clear(); return;
                    }
                    if (p.IntroActiva && p.SkinNombre == sk && fPintar.GetValue(p) is Action<Graphics, int, int, int> f && App.Ahora - t0 < 22000)
                    { ms.Add(Mide(g => f(g, (int)(p.ClientSize.Width / App.K), (int)(p.ClientSize.Height / App.K), p.IPaso))); return; }
                    if (p.IntroActiva) { p.SaltarIntro(); return; }
                    if (p.Ocupado || p.SkinNombre != sk) return;
                    var es = new List<double>(); for (int i = 0; i < 15; i++) es.Add(Mide(g => p.Es.PintarEscena(g, (int)(p.ClientSize.Width / App.K), (int)(p.ClientSize.Height / App.K)))); es.Sort();
                    ms.Sort();
                    Console.WriteLine($"{sk,-20} escena {es[7],6:0.0} ms   intro {(ms.Count == 0 ? "-" : $"media {ms.Average(),6:0.0}  peor10% {ms[ms.Count * 9 / 10],6:0.0}  ({ms.Count})")}");
                    fase = 0;
                }
                catch (Exception ex) { Console.WriteLine("FALLA " + ex); r.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => r.Start(); Application.Run(p);
        }
    }
}
