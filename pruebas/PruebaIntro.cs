// Prueba de la base de las intros (IntroOverlay / SaltarIntro / IntroQuitar), FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaIntro.exe -Extra pruebas\PruebaIntro.cs -Main Exe.Pruebas.PruebaIntro
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaIntro
    {
        [STAThread]
        public static void Main()
        {
            var res = new List<string>(); var sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "intro"); Directory.CreateDirectory(sal);
            var aj = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(aj) ? File.ReadAllBytes(aj) : null;
            var sk = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(sk) ? File.ReadAllBytes(sk) : null;
            try
            {
                Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Posicion = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int paso = 0, pasosVistos = 0;
                var t = new Timer { Interval = 300 };
                t.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    try
                    {
                        switch (paso++)
                        {
                            case 0: if (p.AvisoAbierto) p.CerrarAviso(); break;
                            case 3:
                                p.IntroOverlay(200, (g, W, H, n) => { g.Clear(Color.DarkRed); using (var f = G.FntP("Segoe UI", 20)) g.DrawString("INTRO " + n, f, Brushes.White, 40, 40); },
                                    (ov, n) => pasosVistos++, "fin de la intro");
                                res.Add($"intro puesta: activa={p.IntroActiva} ocupado={p.Ocupado} delante={p.Controls.GetChildIndex(p.IOv) == 0}");
                                break;
                            case 5:
                                res.Add($"avanza: paso={p.IPaso} ticks={pasosVistos}");
                                using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(Path.Combine(sal, "intro.png")); }
                                p.SaltarIntro(); res.Add($"tras SALTAR: paso={p.IPaso}/{p.ITotal}");
                                break;
                            case 7: res.Add($"terminada: activa={p.IntroActiva} ocupado={p.Ocupado} texto='{p.Status?.Text}'"); break;
                            case 8:
                                bool hecho = false; p.IntroOverlay(3, (g, W, H, n) => { }, null, "no debe decirse"); p.IDespues = () => hecho = true;
                                res.Add("intro con IDespues puesta"); t.Tag = (Func<bool>)(() => hecho); break;
                            case 10: res.Add($"IDespues ejecutado={((Func<bool>)t.Tag)()} activa={p.IntroActiva}"); break;
                            case 11: t.Stop(); p.Close(); break;
                        }
                    }
                    catch (Exception ex) { res.Add("FALLO: " + ex); t.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => t.Start();
                Application.Run(p);
            }
            catch (Exception ex) { res.Add("FALLO: " + ex); }
            finally
            {
                if (ajG != null) File.WriteAllBytes(aj, ajG); else if (File.Exists(aj)) File.Delete(aj);
                if (skG != null) File.WriteAllBytes(sk, skG); else if (File.Exists(sk)) File.Delete(sk);
            }
            File.WriteAllLines(Path.Combine(sal, "resultado.txt"), res);
        }
    }
}
