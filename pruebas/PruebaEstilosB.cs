// Prueba de las skins de la letra B (Angela, Velvet, Cordero y Cabra, Pyrophina y Zaratana, Averi) fuera de la pantalla.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosB
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas_B");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "log.txt"), log); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var skinTxt = Path.Combine(App.Raiz, "skin.txt"); var sk = File.Exists(skinTxt) ? File.ReadAllBytes(skinTxt) : null;
            var ajTxt = Path.Combine(App.Raiz, "ajustes.txt"); var aj = File.Exists(ajTxt) ? File.ReadAllBytes(ajTxt) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var pasos = new List<Action>();
                int n = 0;
                Action<string> foto = nom => { using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, nom + ".png")); } };
                Action<string> skin = nom => pasos.Add(() => { p.AplicarSkin(nom); L("skin " + nom + " estilo=" + p.Sk.Estilo + " portado=" + Estilo.Portado(p.Sk.Estilo)); });
                Action espera = () => pasos.Add(() => { });
                Action<Action> hacer = a => pasos.Add(() => { try { a(); } catch (Exception ex) { L("EXC " + ex); } });
                Action abrirApp = () => hacer(() => { var b = App.Botones.FirstOrDefault(x => !x.Abrir.StartsWith("c00lgui:")); if (b != null) p.Lanzar(b); });

                // Angela
                skin("Angela"); espera(); espera();
                hacer(() => foto("angela_reposo"));
                hacer(() => { foreach (var id in p.ActorIds.ToList()) p.Es.ClicActor(id); });
                for (int i = 0; i < 6; i++) { abrirApp(); espera(); }
                hacer(() => foto("angela_trabajos"));
                // fuerza una brecha: abre apps hasta que salga
                for (int i = 0; i < 30; i++) abrirApp();
                hacer(() => foto("angela_tras_apps"));
                hacer(() => { p.Es.Idle(10); });
                espera(); hacer(() => foto("angela_filtro"));
                hacer(() => { p.Es.RatonAbajo(new PointF(450, 100), MouseButtons.Left); });
                espera(); hacer(() => foto("angela_monitor"));
                // Velvet
                skin("Velvet"); espera(); espera();
                hacer(() => foto("velvet_reposo"));
                hacer(() => { p.Es.ClicActor("V"); p.Es.ClicActor("V"); });
                for (int i = 0; i < 8; i++) { abrirApp(); }
                hacer(() => p.Es.Idle(10));
                espera(); hacer(() => foto("velvet_apps_telarana"));
                hacer(() => { for (int i = 0; i < 6; i++) p.Es.ClicActor("V"); });
                espera(); hacer(() => foto("velvet_trampa"));
                // Cordero y Cabra
                skin("Cordero y Cabra"); espera(); espera();
                hacer(() => foto("culto_reposo"));
                hacer(() => { p.Es.ClicActor("L"); p.Es.ClicActor("C"); });
                for (int i = 0; i < 5; i++) abrirApp();
                espera(); hacer(() => foto("culto_ritual"));
                hacer(() => p.Es.Idle(60));
                // Pyrophina y Zaratana
                skin("Pyrophina y Zaratana"); espera(); espera();
                hacer(() => foto("kaiju_reposo"));
                hacer(() => { foreach (var id in p.ActorIds.ToList()) p.Es.ClicActor(id); });
                for (int i = 0; i < 12; i++) { hacer(() => p.Es.ClicActor("P")); espera(); }
                hacer(() => foto("kaiju_combate"));
                for (int i = 0; i < 20; i++) { hacer(() => p.Es.ClicActor("Z")); }
                espera(); hacer(() => foto("kaiju_ko"));
                hacer(() => p.Es.Idle(10));
                // Averi
                skin("Averi"); espera(); espera();
                hacer(() => foto("averi_reposo"));
                hacer(() => { foreach (var id in p.ActorIds.ToList()) p.Es.ClicActor(id); });
                abrirApp(); abrirApp();
                hacer(() => p.Es.Idle(65));
                espera(); hacer(() => foto("averi_corazones"));

                var reloj = new Timer { Interval = 350 };
                reloj.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                    if (p.Ocupado) return;
                    if (n >= pasos.Count) { reloj.Stop(); p.Close(); return; }
                    try { L("paso " + n); pasos[n++](); } catch (Exception ex) { L("EXC paso " + n + ": " + ex); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("FATAL " + ex); }
            finally
            {
                if (sk != null) File.WriteAllBytes(skinTxt, sk); else if (File.Exists(skinTxt)) File.Delete(skinTxt);
                if (aj != null) File.WriteAllBytes(ajTxt, aj); else if (File.Exists(ajTxt)) File.Delete(ajTxt);
                var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(err) ? "ERRORES INTERNOS:\n" + File.ReadAllText(err) : "errores internos: 0");
                L("FIN");
            }
        }
    }
}
