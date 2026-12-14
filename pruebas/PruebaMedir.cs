// Medición: cuánto tarda en salir la ventana y cuánta memoria usa (reposo, tras las 40 skins, con las 4 herramientas).
// Igual que la medición de c00lgui (PowerShell): sin sonido, sin intros, FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaMedir.exe -Extra pruebas\PruebaMedir.cs -Main Exe.Pruebas.PruebaMedir
// Argumento: "todo" = también pasa por las skins y abre las herramientas. Escribe en %TEMP%\exe_pruebas\medir\exe.txt
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaMedir
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "medir");
        static void P(string t) => File.AppendAllText(Path.Combine(Sal, "exe.txt"), t + Environment.NewLine);
        static string Mem() { var pr = Process.GetCurrentProcess(); pr.Refresh(); return $"{Math.Round(pr.WorkingSet64 / 1048576.0)};{Math.Round(pr.PrivateMemorySize64 / 1048576.0)}"; }

        [STAThread]
        public static void Main(string[] args)
        {
            Directory.CreateDirectory(Sal);
            bool todo = args.Contains("todo");
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                p.Shown += (s, e) => P("ventana_ms=" + Math.Round((DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds));
                var lista = App.Skins.Keys.ToList();
                int fase = 0, i = -1, espera = 0;
                var reloj = new Timer { Interval = 200 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f != p && f.Left > -3000) f.Left = -5000;
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (Environment.TickCount - espera < 0 || p.Ocupado || p.IntroActiva) return;
                        switch (fase)
                        {
                            case 0: fase = 1; espera = Environment.TickCount + 15000; break;
                            case 1: P("reposo=" + Mem()); fase = todo ? 2 : 9; break;
                            case 2:
                                if (++i >= lista.Count) { P("skins=" + Mem()); fase = 3; break; }
                                p.AplicarSkin(lista[i]); espera = Environment.TickCount + 1200; break;
                            case 3: Descargador.Mostrar(); Musica.Mostrar(); Taller.Mostrar(); Editor.Mostrar(); fase = 4; espera = Environment.TickCount + 4000; break;
                            case 4: P("herramientas=" + Mem()); fase = 9; break;
                            default: reloj.Stop(); Herramientas.CerrarTodo(); p.Close(); break;
                        }
                    }
                    catch (Exception ex) { P("ERROR " + ex.Message); fase = 9; }
                };
                reloj.Start();
                Application.Run(p);
            }
            finally
            {
                if (skG != null) File.WriteAllBytes(skT, skG); else if (File.Exists(skT)) File.Delete(skT);
                if (ajG != null) File.WriteAllBytes(ajT, ajG); else if (File.Exists(ajT)) File.Delete(ajT);
            }
        }
    }
}
