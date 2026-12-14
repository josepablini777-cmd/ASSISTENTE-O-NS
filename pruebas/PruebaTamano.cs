// Prueba del cambio de tamaño (Ajustes > Tamaño) FUERA de la pantalla: captura el panel en cada tamaño.
// compilar.ps1 -Salida pruebas\bin\PruebaTamano.exe -Extra pruebas\PruebaTamano.cs -Main Exe.Pruebas.PruebaTamano
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaTamano
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "tamano");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Foto(Form p, string n)
        {
            using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(Path.Combine(Sal, n + ".png")); }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true;
                var skins = args.Length > 0 ? args.ToList() : new List<string> { "c00lgui", "Angela", "Kalo" };
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                double[] tams = { 1.2, 1.5, 1.8, 1.0, 1.2 };
                int si = 0, ti = 0, fase = 0, t0 = 0;
                var reloj = new Timer { Interval = 100 };
                reloj.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    int ahora = Environment.TickCount;
                    if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                    if (p.Ocupado || p.IntroActiva) return;
                    if (si >= skins.Count) { L(File.Exists(errores) ? "ERRORES:\n" + File.ReadAllText(errores) : "0 errores internos"); reloj.Stop(); p.Close(); return; }
                    if (fase == 0) { if (ti == 0) p.AplicarSkin(skins[si]); fase = 1; t0 = ahora; return; }
                    if (fase == 1 && ahora - t0 > 800)
                    {
                        // lo mismo que hace Ajustes > Tamaño
                        double nuevo = tams[ti];
                        if (nuevo != App.Aj.Tamano) { App.Aj.Tamano = nuevo; App.K = (float)(App.DpiBase * nuevo); p.Construir(); }
                        fase = 2; t0 = ahora; return;
                    }
                    if (fase == 2 && ahora - t0 > 1200)
                    {
                        Foto(p, $"{si}_{skins[si].Replace(" ", "")}_{ti}_{tams[ti]}");
                        L($"{skins[si]} tamaño {tams[ti]}: ventana {p.Width}x{p.Height} cliente {p.ClientSize.Width}x{p.ClientSize.Height} K={App.K}");
                        ti++; fase = 0; if (ti >= tams.Length) { ti = 0; si++; }
                    }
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
