// Prueba de las intros de Mathew, Artful, Triple Baka, Capri y Todd Howard, FUERA de la pantalla.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaIntrosG
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "introsG");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static string Id(string s) => s == "Mathew" ? "mathew" : s == "Artful" ? "mago" : s == "Triple Baka" ? "baka" : s == "Capri" ? "capri" : "todd";
        static void Foto(VentanaPanel p, string n)
        {
            if (p.IOv == null) return;
            using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); }
        }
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
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false; App.Aj.Intros = true; App.Aj.Epilepsia = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var plan = new List<(string, int, bool)> { ("Mathew", 30600, false), ("Artful", 18000, false), ("Triple Baka", 14700, false), ("Capri", 10700, false), ("Todd Howard", 16100, false),
                    ("Artful", 0, true), ("Triple Baka", 0, true), ("Capri", 0, true), ("Todd Howard", 0, true), ("Mathew", 0, true) };
                { var pt = (Environment.GetEnvironmentVariable("EXE_PARTE") ?? "0/1").Split('/'); int pq = int.Parse(pt[0]), pn = int.Parse(pt[1]); plan = plan.Where((_, n) => n % pn == pq).ToList(); }   // EXE_PARTE=0/4: solo ese trozo
                int i = -1, fase = 0, t0 = 0, shots = 0, cerrado = 0;
                var reloj = new Timer { Interval = 100 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); cerrado = App.Ahora; return; }
                        if (App.Ahora - cerrado < 1500) return;
                        int ahora = App.Ahora;
                        if (fase == 0)
                        {
                            if (p.Ocupado || p.IntroActiva) return;
                            if (++i >= plan.Count) { reloj.Stop(); p.Close(); return; }
                            var (sk, dur, saltar) = plan[i];
                            p.AplicarSkin(sk); t0 = ahora; shots = 0; fase = 1;
                            L($"{sk}{(saltar ? " (SALTAR)" : "")}: intro activa={p.IntroActiva}"); return;
                        }
                        int ms = ahora - t0;
                        var pl = plan[i];
                        if (fase == 1)
                        {
                            if (!p.IntroActiva && ms > 500) { L($"  terminada a {ms} ms, texto='{p.Status?.Text}'"); fase = 0; return; }
                            if (pl.Item3) { if (ms > 2500) { p.SaltarIntro(); L("  SALTAR pulsado"); fase = 2; } return; }
                            int[] marcas = { pl.Item2 / 5, pl.Item2 / 2, pl.Item2 * 17 / 20 };
                            if (shots < 3 && ms > marcas[shots]) { Foto(p, $"{Id(pl.Item1)}_{shots + 1}"); shots++; }
                            if (ms > 45000) { L("  TIMEOUT"); p.IntroQuitar(false); fase = 0; }
                        }
                        else if (fase == 2) { if (!p.IntroActiva) { L($"  tras SALTAR terminada a {ms} ms"); fase = 0; } else if (ms > 20000) { L("  TIMEOUT tras SALTAR"); p.IntroQuitar(false); fase = 0; } }
                    }
                    catch (Exception ex) { L("FALLO: " + ex); reloj.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("FALLO: " + ex); }
            finally
            {
                if (skG != null) File.WriteAllBytes(skT, skG); else if (File.Exists(skT)) File.Delete(skT);
                if (ajG != null) File.WriteAllBytes(ajT, ajG); else if (File.Exists(ajT)) File.Delete(ajT);
                var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); L("errores internos: " + (File.Exists(er) ? File.ReadAllText(er).Length + " bytes" : "0"));
            }
        }
    }
}
