using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosH
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas_H");
        static readonly List<string> log = new List<string>();
        static void P(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "vivo.txt"), log); }
        static void Foto(VentanaPanel p, string n)
        {
            using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); using (var h = Environment.GetEnvironmentVariable("EXE_FULL") == "1" ? new Bitmap(b) : new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); }
        }
        [STAThread]
        public static void Main(string[] args)
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var skinTxt = Path.Combine(App.Raiz, "skin.txt"); var guardado = File.Exists(skinTxt) ? File.ReadAllBytes(skinTxt) : null;
            var ajTxt = Path.Combine(App.Raiz, "ajustes.txt"); var aj = File.Exists(ajTxt) ? File.ReadAllBytes(ajTxt) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Intros = false; App.Aj.Posicion = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var lista = args.Length > 0 ? args.ToList() : new List<string> { "Kalo", "Lei Heng", "Valencina", "Malkuth" };
                int i = -1, fase = 0, espera = 0, t0 = App.Ahora, sub = 0;
                var reloj = new Timer { Interval = 150 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1500 || ahora < espera || p.Ocupado) return;
                        if (fase == 0)
                        {
                            if (++i >= lista.Count) { reloj.Stop(); p.Close(); return; }
                            p.AplicarSkin(lista[i]);
                            P($"{lista[i]} estilo={p.Sk.Estilo} portado={Estilo.Portado(p.Sk.Estilo)} actores={string.Join(",", p.ActorIds)}");
                            fase = 1; espera = ahora + 2500; return;
                        }
                        if (fase == 1) { Foto(p, $"{i}_reposo"); fase = 2; sub = 0; return; }
                        if (fase == 2)
                        {
                            var ids = p.ActorIds.ToList();
                            if (sub < ids.Count) { p.Es.ClicActor(ids[sub]); sub++; espera = ahora + 500; if (sub == 1) Foto(p, $"{i}_clic"); return; }
                            fase = 3; return;
                        }
                        if (fase == 3)
                        {
                            for (int r = 0; r < 100; r += 17) p.Es.Idle(r);
                            espera = ahora + 800; fase = 4; return;
                        }
                        if (fase == 4)
                        {
                            var bd = App.Botones.First(x => x.Abrir != null && !x.Abrir.StartsWith("c00lgui:"));
                            for (int r = 0; r < 6; r++) p.Es.AlAbrirApp(bd, "linea de prueba");
                            p.Es.AbreWeb(bd); p.Es.NoEncontrada(bd);
                            espera = ahora + 800; fase = 5; return;
                        }
                        if (fase == 5) { Foto(p, $"{i}_app"); fase = 6; sub = 0; espera = ahora + 300; return; }
                        if (fase == 6)
                        {
                            // partida entera: muchos clics en todos los actores y apps (Kalo: hasta la victoria)
                            for (int n = 0; n < 6; n++) foreach (var id in p.ActorIds.ToList()) { p.Es.ClicActor(id); }
                            var bd2 = App.Botones.First(x => x.Abrir != null && !x.Abrir.StartsWith("c00lgui:"));
                            for (int n = 0; n < 3; n++) p.Es.AlAbrirApp(bd2, "x");
                            if (++sub >= 40) { Foto(p, $"{i}_fin"); fase = 0; } else { espera = ahora + 200; if (sub == 20) Foto(p, $"{i}_mitad"); }
                        }
                    }
                    catch (Exception ex) { P("ERROR prueba: " + ex); reloj.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { P("ERROR fatal: " + ex); }
            finally
            {
                if (guardado != null) File.WriteAllBytes(skinTxt, guardado); else if (File.Exists(skinTxt)) File.Delete(skinTxt);
                if (aj != null) File.WriteAllBytes(ajTxt, aj); else if (File.Exists(ajTxt)) File.Delete(ajTxt);
                P(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "errores internos: 0");
                P("FIN");
            }
        }
    }
}
