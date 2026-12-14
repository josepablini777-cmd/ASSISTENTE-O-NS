// Prueba del arranque nuevo (logo JOSEPABLINI + vídeo del samurái + logo c00lgui "AHORA EN C#") FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaSamurai.exe -Extra pruebas\PruebaSamurai.cs -Main Exe.Pruebas.PruebaSamurai
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaSamurai
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "samurai");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Foto(VentanaPanel p, string n)
        {
            if (p.IOv == null) return;
            using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); }
        }
        static int SmT0(VentanaPanel p) => (int)typeof(VentanaPanel).GetField("smT0", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p);

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = true; App.Aj.Epilepsia = false; App.Aj.Guia = true;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int[] tomas = { 800, 3000, 5000, 7500, 9300, 9900, 10150, 10500, 11300, 12300, 13000 };
                int run = 0, fase = 0, shot = 0, t0 = 0, tIni = Environment.TickCount; bool visto = false;
                var reloj = new Timer { Interval = 50 };
                reloj.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    int ahora = Environment.TickCount;
                    if (ahora - tIni > 120000) { L("TIMEOUT run=" + run + " fase=" + fase); reloj.Stop(); p.Close(); return; }
                    if (fase == 0)
                    {
                        if (!p.AvisoAbierto && (p.Ocupado || p.IntroActiva)) return;
                        if (run >= 2) { L(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "0 errores internos"); reloj.Stop(); p.Close(); return; }
                        if (!p.AvisoAbierto) { p.MostrarAviso(); return; }
                        p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick();
                        fase = 1; t0 = ahora; shot = 0; visto = false; return;
                    }
                    bool sam = p.IntroActiva && p.ITotal == 400 && SmT0(p) != 0;
                    if (run == 0)
                    {
                        if (sam) { visto = true; int ms = ahora - SmT0(p); if (shot < tomas.Length && ms >= tomas[shot]) { Foto(p, $"{shot:00}_{tomas[shot]}"); shot++; } }
                        if (visto && !p.IntroActiva && !p.Ocupado) { L($"run 0: secuencia completa, {shot} capturas, después: '{p.Status.Text}'"); run++; fase = 0; }
                    }
                    else if (run == 1)
                    {
                        // saltar el logo y luego el vídeo
                        if (p.IntroActiva && p.ITotal == 130 && ahora - t0 > 800) { p.IOv.Controls.OfType<Button>().First().PerformClick(); t0 = ahora; }
                        if (sam && ahora - SmT0(p) > 2000 && !visto) { visto = true; p.IOv.Controls.OfType<Button>().First().PerformClick(); L("run 1: SALTAR en el vídeo"); t0 = ahora; }
                        if (visto && !p.IntroActiva && !p.Ocupado) { L($"run 1: acabó tras SALTAR en {ahora - t0} ms; vídeo soltado = {SmT0(p) == 0}"); run++; fase = 0; }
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
