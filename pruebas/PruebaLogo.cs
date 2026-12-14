// Prueba del arranque (logo + inactividad + intro de la skin) FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaLogo.exe -Extra pruebas\PruebaLogo.cs -Main Exe.Pruebas.PruebaLogo
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaLogo
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "logo");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Foto(VentanaPanel p, string n)
        {
            if (p.IOv == null) return;
            using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); }
        }
        static int InT0(VentanaPanel p) => (int)typeof(VentanaPanel).GetField("inT0", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p);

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
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = true; App.Aj.Epilepsia = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                // corridas: 0 completa con capturas, 1 SALTAR en el logo, 2 SALTAR en la inactividad (dos veces), 3 modo seguro
                int tIn = 0, shotIn = 0, run = 0, fase = 0, t0 = 0, tIni = Environment.TickCount, shot = 0, cerrado = 0; bool inactSeen = false;
                int[] tomas = { 2500, 5000 }; int[] tomasIn = { 1500, 6500, 12000, 19000, 26000, 32000, 38000 };
                var reloj = new Timer { Interval = 100 };
                Action<string> Siguiente = (msg) => { L(msg); run++; fase = 0; shot = 0; inactSeen = false; };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        int ahora = Environment.TickCount;
                        if (ahora - tIni > 400000) { L("TIMEOUT run=" + run + " fase=" + fase); reloj.Stop(); p.Close(); return; }
                        if (fase == 0)
                        {
                            if (!p.AvisoAbierto && (p.Ocupado || p.IntroActiva)) return;
                            if (run >= 4) { reloj.Stop(); p.Close(); return; }
                            if (run == 3) App.Aj.Epilepsia = true; else App.Aj.Epilepsia = false;
                            if (!p.AvisoAbierto) { p.MostrarAviso(); return; }
                            var b = p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR"));
                            b.PerformClick(); t0 = ahora; fase = 1;
                            L($"run {run}: continuar -> introActiva={p.IntroActiva} total={p.ITotal}");
                            if (run == 3) { L("  modo seguro: sin intro=" + !p.IntroActiva); Siguiente("run 3 ok"); }
                            return;
                        }
                        if (fase == 1)
                        {
                            bool logo = p.IntroActiva && p.ITotal == 130, inact = p.IntroActiva && p.ITotal == 2000 && InT0(p) != 0;
                            if (inact) inactSeen = true;
                            if (run == 0)
                            {
                                if (logo && shot < tomas.Length && ahora - t0 > tomas[shot]) { Foto(p, "1_logo" + shot); shot++; }
                                if (inact) { if (tIn == 0) tIn = ahora; if (shotIn < tomasIn.Length && ahora - tIn > tomasIn[shotIn]) { Foto(p, "2_inact" + shotIn); shotIn++; } }
                                if (inactSeen && !p.IntroActiva && !p.Ocupado) { L("run 0: terminó la secuencia completa. Estado: '" + p.Status.Text + "' capturas=" + shot + "+" + shotIn); Siguiente("run 0 ok"); }
                            }
                            else if (run == 1)
                            {
                                if (logo && ahora - t0 > 1500) { var sk = p.IOv.Controls.OfType<Button>().First(); L("run 1: SALTAR en el logo"); sk.PerformClick(); fase = 2; t0 = ahora; }
                            }
                            else if (run == 2)
                            {
                                if (logo && ahora - t0 > 1000) { p.IOv.Controls.OfType<Button>().First().PerformClick(); L("run 2: SALTAR en el logo (para llegar a la inactividad)"); fase = 3; t0 = ahora; }
                            }
                            return;
                        }
                        if (fase == 2)
                        {
                            // tras saltar el logo debe venir la inactividad y no el final
                            if (p.IntroActiva && p.ITotal == 2000 && InT0(p) != 0) { L("  tras saltar el logo: empieza la inactividad"); p.IOv.Controls.OfType<Button>().First().PerformClick(); L("run 1: SALTAR en la inactividad"); fase = 4; t0 = ahora; }
                            return;
                        }
                        if (fase == 3)
                        {
                            if (p.IntroActiva && p.ITotal == 2000 && InT0(p) != 0 && ahora - t0 > 8000) { L("  inactividad activa 8 s tras empezar"); Foto(p, "3_antes_de_saltar"); p.IOv.Controls.OfType<Button>().First().PerformClick(); L("run 2: SALTAR en la inactividad"); fase = 4; t0 = ahora; }
                            return;
                        }
                        if (fase == 4)
                        {
                            // al saltar la inactividad debe pasar a la intro de la skin / saludo
                            if (ahora - t0 < 800) return;
                            if (!p.IntroActiva && !p.Ocupado) { L("  acabó sin bloquear; estado '" + p.Status.Text + "'; IDespues=" + (p.IDespues == null)); Siguiente("run " + run + " ok"); }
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
            }
            L(File.Exists(errores) ? "ERRORES: " + File.ReadAllText(errores) : "0 errores internos");
        }
    }
}
