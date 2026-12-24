// Prueba de las intros de Kalo, Lei Heng, Valencina y Malkuth (+ VICTORY de Kalo), FUERA de la pantalla.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaIntrosB
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "introsB");
        static readonly List<string> log = new List<string>();
        static string Id(string s) { switch (s) { case "Angela": return "lobo"; case "Velvet": return "arana"; case "Cordero y Cabra": return "culto"; case "Pyrophina y Zaratana": return "kaiju"; default: return "zorro"; } }
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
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
                // (skin, duración aproximada ms)
                var plan = new List<(string, int, bool)> { ("Angela", 9800, false), ("Velvet", 10800, false), ("Cordero y Cabra", 3100, false), ("Pyrophina y Zaratana", 3500, false), ("Averi", 2600, false), ("Angela", 0, true), ("Velvet", 0, true), ("Cordero y Cabra", 0, true), ("Pyrophina y Zaratana", 0, true), ("Averi", 0, true) };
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
                        { if (p.Ocupado || p.IntroActiva) return;
                            if (++i >= plan.Count) { reloj.Stop(); p.Close(); return; }
                            var (sk, dur, saltar) = plan[i];
                            if (dur == -1)
                            {
                                // VICTORY de Kalo
                                var m = p.Es.GetType().GetMethod("Victoria", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                                bool ok = false; m.Invoke(p.Es, new object[] { 2, (Action)(() => ok = true) });
                                L("VICTORY tipo 2 puesta activa=" + p.IntroActiva); t0 = ahora; shots = 0; fase = 3; reloj.Tag = (Func<bool>)(() => ok); return;
                            }
                            if (p.SkinNombre == sk) { p.AplicarSkin(sk == "Averi" ? "Hacker" : "Averi"); p.IntroQuitar(false); }
                            p.AplicarSkin(sk); t0 = ahora; shots = 0; fase = 1;
                            L($"{sk}{(saltar ? " (SALTAR)" : "")}: intro activa={p.IntroActiva}"); return;
                        }
                        int ms = ahora - t0;
                        var plan_i = plan[i];
                        if (fase == 1)
                        {
                            if (!p.IntroActiva && ms > 500) { L($"  terminada a {ms} ms, texto='{p.Status?.Text}'"); fase = 0; return; }
                            if (plan_i.Item3) { if (ms > 1500) { p.SaltarIntro(); L("  SALTAR pulsado"); fase = 2; } return; }
                            int[] marcas = { plan_i.Item2 / 5, plan_i.Item2 / 2, plan_i.Item2 * 17 / 20 };
                            if (shots < 3 && ms > marcas[shots]) { Foto(p, Id(plan_i.Item1) + "_" + (shots + 1)); shots++; }
                            if (ms > 40000) { L("  TIMEOUT"); fase = 0; }
                        }
                        else if (fase == 2) { if (!p.IntroActiva) { L($"  tras SALTAR terminada a {ms} ms"); fase = 0; } else if (ms > 20000) { L("  TIMEOUT tras SALTAR"); fase = 0; } }
                        else if (fase == 3)
                        {
                            if (shots < 3 && ms > 600 + shots * 1500) { Foto(p, "VICTORY_" + (shots + 1)); shots++; }
                            if (!p.IntroActiva && ms > 500) { L($"  VICTORY terminada a {ms} ms; IDespues ejecutado=" + ((Func<bool>)reloj.Tag)()); fase = 0; }
                            else if (ms > 20000) { L("  TIMEOUT VICTORY"); fase = 0; }
                        }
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


