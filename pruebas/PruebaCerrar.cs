// Cerrar el programa en mitad de una intro (EXE_CER_SKIN, EXE_CER_MS): tiene que acabar, no quedarse colgado.
using System; using System.Drawing; using System.IO; using System.Threading; using System.Windows.Forms;
namespace Exe.Pruebas
{
    static class PruebaCerrar
    {
        [STAThread]
        static void Main()
        {
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Posicion = false; App.Aj.Intros = true; VentanaPanel.Arrancar = pi => { };
            var skin = Environment.GetEnvironmentVariable("EXE_CER_SKIN") ?? "c00lgui"; int ms = int.Parse(Environment.GetEnvironmentVariable("EXE_CER_MS") ?? "700");
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            int fase = 0, paso = 0, t0 = App.Ahora; bool fin = false; var principal = Thread.CurrentThread;
            var r = new System.Windows.Forms.Timer { Interval = 50 };
            r.Tick += (s, e) =>
            {
                p.Location = new Point(-5000, 100);
                if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                if (fase == 0) { if (p.IntroActiva) { p.SaltarIntro(); return; } if (p.Ocupado) return; if (paso == 0) { paso = 1; p.AplicarSkin("Angela"); return; } if (p.SkinNombre != "Angela") return; p.AplicarSkin(skin); fase = 1; t0 = App.Ahora; Console.WriteLine("pedida " + skin); return; }
                if (App.Ahora - t0 > ms) { r.Stop(); Console.WriteLine("cierro, intro=" + p.IntroActiva + " ocupado=" + p.Ocupado); p.Close(); Console.WriteLine("Close vuelve"); }
            };
            p.Shown += (s, e) => r.Start();
            new Thread(() => { Thread.Sleep(25000); if (fin) return;
#pragma warning disable 618
                principal.Suspend(); Console.WriteLine("FALLA colgado en:\n" + new System.Diagnostics.StackTrace(principal, false)); Environment.Exit(3);
#pragma warning restore 618
            }) { IsBackground = true }.Start();
            Application.Run(p); fin = true; Console.WriteLine("OK acaba");
        }
    }
}
