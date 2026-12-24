// Prueba (letra C) de pressure, dod, teto, femta, pop: fuera de pantalla, capturas a mitad de tamaño en %TEMP%\exe_pruebas_C.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosC
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas_C");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "log.txt"), log); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            string[] resp = { "skin.txt", "ajustes.txt" };
            var guardados = resp.ToDictionary(n => n, n => File.Exists(Path.Combine(App.Raiz, n)) ? File.ReadAllBytes(Path.Combine(App.Raiz, n)) : null);
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                string[] skins = { "Sebastian Solace", "Pursuer", "Kasane Teto", "Token", "Tetra" };
                var pasos = new List<Action>();
                Action<string> foto = n => { using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); } L("foto " + n); };
                Action<string, Action> seguro = (n, a) => { try { a(); } catch (Exception ex) { L("EXCEPCION " + n + ": " + ex); } };
                var bd = new BotonDef("Word", "winword.exe", "");

                foreach (var sk in skins)
                {
                    var s = sk;
                    pasos.Add(() => seguro("aplicar " + s, () => { p.AplicarSkin(s); L("skin " + s + " estilo=" + p.Sk.Estilo + " portado=" + Estilo.Portado(p.Sk.Estilo)); }));
                    pasos.Add(() => { });
                    pasos.Add(() => seguro("reposo " + s, () => foto(s.Replace(' ', '_') + "_reposo")));
                    pasos.Add(() => seguro("clic " + s, () => { foreach (var id in p.ActorIds.ToList()) p.Es.ClicActor(id); }));
                    pasos.Add(() => seguro("app " + s, () => { p.Es.AlAbrirApp(bd, "linea app"); p.Es.AbreWeb(bd); p.Es.NoEncontrada(bd); p.Es.AlMover(); }));
                    pasos.Add(() => seguro("idle " + s, () => { foreach (int r in new[] { 5, 20, 40, 55, 90 }) { p.Es.Idle(r); } }));
                    pasos.Add(() => { });
                    pasos.Add(() => seguro("foto " + s, () => foto(s.Replace(' ', '_') + "_accion")));
                    if (s == "Sebastian Solace")
                    {
                        pasos.Add(() => seguro("tienda", () => { p.Es.ClicActor("S"); }));
                        pasos.Add(() => { });
                        pasos.Add(() => seguro("tienda foto", () =>
                        {
                            L("botones tienda=" + p.Grid.Controls.Count + " lbl=" + p.LblPag.Text);
                            foreach (Button b in p.Grid.Controls.Cast<Button>().Take(7).ToList()) b.PerformClick();
                            foto("Sebastian_tienda");
                        }));
                        pasos.Add(() => seguro("clic tienda", () => { for (int i = 0; i < 8; i++) p.Es.ClicActor("S"); }));
                        pasos.Add(() => { });
                        pasos.Add(() => seguro("enfado", () => foto("Sebastian_enfado")));
                        pasos.Add(() => seguro("salir tienda", () => { var sal = p.Grid.Controls.Cast<Button>().FirstOrDefault(b => b.Text == "Salir"); sal?.PerformClick(); L("salir=" + (sal != null)); }));
                    }
                    if (s == "Pursuer") { pasos.Add(() => seguro("acecho", () => { p.Es.Idle(10); })); pasos.Add(() => { }); pasos.Add(() => seguro("acecho foto", () => foto("Pursuer_acecho"))); }
                    if (s == "Kasane Teto") { for (int i = 0; i < 5; i++) pasos.Add(() => seguro("pajaro", () => p.Es.AlAbrirApp(bd, "x"))); pasos.Add(() => { }); pasos.Add(() => { }); pasos.Add(() => { }); pasos.Add(() => { }); pasos.Add(() => seguro("pajaros foto", () => foto("Teto_pajaros"))); }
                    if (s == "Token") { for (int i = 0; i < 5; i++) pasos.Add(() => seguro("clic", () => p.Es.ClicActor("K"))); pasos.Add(() => { }); pasos.Add(() => seguro("breakcore foto", () => foto("Token_breakcore"))); }
                    if (s == "Tetra") { for (int i = 0; i < 3; i++) pasos.Add(() => seguro("clic", () => p.Es.ClicActor("E"))); pasos.Add(() => { }); pasos.Add(() => seguro("dnd foto", () => foto("Tetra_dnd"))); }
                }
                pasos.Add(() => seguro("cambio", () => { p.AplicarSkin("c00lgui"); p.AplicarSkin("Tetra"); p.AplicarSkin("Kasane Teto"); p.AplicarSkin("Sebastian Solace"); }));
                pasos.Add(() => { });

                int k = 0, t0 = App.Ahora;
                var reloj = new Timer { Interval = 400 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                        if (App.Ahora - t0 < 1500 || p.Ocupado) return;
                        if (k >= pasos.Count) { reloj.Stop(); L("FIN"); Application.Exit(); return; }
                        pasos[k++]();
                    }
                    catch (Exception ex) { L("EXCEPCION reloj: " + ex); }
                };
                reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("FATAL " + ex); }
            finally
            {
                foreach (var n in resp)
                {
                    var f = Path.Combine(App.Raiz, n);
                    try { if (guardados[n] != null) File.WriteAllBytes(f, guardados[n]); else if (File.Exists(f)) File.Delete(f); } catch { }
                }
            }
        }
    }
}
