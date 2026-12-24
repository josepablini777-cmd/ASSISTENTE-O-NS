// Prueba del panel FUERA de la pantalla: monta todas las skins, hace clic en sus personajes, abre el menú Skins,
// pulsa un botón de herramienta y saca una captura de cada una en %TEMP%\exe_pruebas. Guarda y devuelve skin.txt.
// Compilar y lanzar:  compilar.ps1 -Salida pruebas\bin\PruebaPanel.exe -Extra pruebas\PruebaPanel.cs -Main Exe.Pruebas.PruebaPanel
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaPanel
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas");
        static readonly List<string> log = new List<string>();
        static void P(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "vivo.txt"), log); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var skinTxt = Path.Combine(App.Raiz, "skin.txt"); var guardado = File.Exists(skinTxt) ? File.ReadAllBytes(skinTxt) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Guia = true; App.Aj.Intros = false; VentanaPanel.Arrancar = pi => { };   // sin la guía del panda (en una carpeta nueva saldría y la prueba se quedaría esperando)
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var lista = App.OrdenSkins.ToList();
                // EXE_PANEL_PARTE = 0/5 ... 4/5: solo esas skins (para lanzar varias a la vez, cada una en su carpeta y con su TEMP)
                if (Environment.GetEnvironmentVariable("EXE_PANEL_PARTE") is string pt && pt.Contains("/")) { var q = pt.Split((char)47); lista = lista.Where((x, j) => j % int.Parse(q[1]) == int.Parse(q[0])).ToList(); }
                int i = -1, fase = 0, espera = 0, t0 = App.Ahora;
                var reloj = new Timer { Interval = 150 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); return; }   // el aviso de epilepsia sale al abrir: se cierra solo
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1500 || ahora < espera || p.Ocupado) return;
                        if (fase == 0)
                        {
                            if (++i >= lista.Count) { fase = 9; return; }
                            var sw = System.Diagnostics.Stopwatch.StartNew();
                            p.SkinNombre = lista[i]; p.Construir(); p.Es.Llegar(null);
                            P($"{lista[i],-24} estilo={p.Sk.Estilo,-9} portado={Estilo.Portado(p.Sk.Estilo)}  montar={sw.ElapsedMilliseconds} ms  actores={p.Actores.Count}");
                            fase = 1; espera = ahora + 900; return;
                        }
                        if (fase == 1)
                        {
                            foreach (var id in p.ActorIds.ToList()) p.Es.ClicActor(id);
                            if (p.Pb != null) p.Es.ClicActor("main");
                            fase = 2; espera = ahora + 700; return;
                        }
                        if (fase == 2)
                        {
                            using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(Sal, $"skin_{i:00}.png")); }
                            fase = 0; return;
                        }
                        if (fase == 9)
                        {
                            p.SkinNombre = "c00lgui"; p.Construir();
                            p.ModoSkins = true; p.PagSkins = 0; p.MostrarPagina();
                            P($"menú skins: páginas={p.PaginasSkins().Count} botones={p.Grid.Controls.Count} texto={p.LblPag.Text}");
                            using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(Sal, "menu_skins.png")); }
                            p.ModoSkins = false; p.MostrarPagina();
                            p.Lanzar(App.Botones.First(x => x.Abrir == "c00lgui:taller"));
                            fase = 10; espera = ahora + 2500; return;
                        }
                        if (fase == 10)
                        {
                            P($"bocadillo tras Taller: '{p.Status.Text}'");
                            using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(Sal, "c00lgui_final.png")); }
                            reloj.Stop(); p.Close();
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
                P(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "errores internos: 0");
                P("FIN");
            }
        }
    }
}
