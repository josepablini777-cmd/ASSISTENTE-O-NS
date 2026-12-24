// Prueba de los estilos de la letra A (web, tele, mew, mlg, oeste, gunsaw) FUERA de la pantalla.
// Compilar: compilar.ps1 -Salida pruebas\bin\PruebaEstilosA.exe -Extra pruebas\PruebaEstilosA.cs -Main Exe.Pruebas.PruebaEstilosA
// Capturas a MEDIO tamaño en %TEMP%\exe_pruebasA
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosA
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebasA");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "vivo.txt"), log); }
        static VentanaPanel p;
        static void Shot(string n)
        {
            using (var b = new Bitmap(p.Width, p.Height))
            {
                p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height));
                using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png"));
            }
            L("captura " + n + "  bocadillo='" + p.Status.Text + "'");
        }
        static object Priv(object o, string campo) => o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).GetValue(o);
        static void Priv(object o, string campo, object v) => o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).SetValue(o, v);
        static void Llama(object o, string m, params object[] a) => o.GetType().GetMethod(m, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Invoke(o, a);
        static void Mouse(Control c, string ev, MouseButtons b) =>
            typeof(Control).GetMethod(ev, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { new MouseEventArgs(b, 1, 60, 50, 0) });
        static BotonDef Boton() => App.Botones.First(x => !x.Abrir.StartsWith("c00lgui:"));

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var skinTxt = Path.Combine(App.Raiz, "skin.txt"); var ajTxt = Path.Combine(App.Raiz, "ajustes.txt");
            var gSkin = File.Exists(skinTxt) ? File.ReadAllBytes(skinTxt) : null; var gAj = File.Exists(ajTxt) ? File.ReadAllBytes(ajTxt) : null;
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); long errIni = File.Exists(errores) ? new FileInfo(errores).Length : 0;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false;
                p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var pasos = new List<(string n, Action a, int ms)>();
                void S(string n, int ms, Action a) => pasos.Add((n, a, ms));
                void Apl(string skin) { S("aplicar " + skin, 600, () => p.AplicarSkin(skin)); }
                S("base", 300, () => { p.SkinNombre = "c00lgui"; p.Construir(); });

                // ---- SeaDrive ----
                Apl("SeaDrive");
                S("web transicion", 1500, () => Shot("web_transicion"));
                S("web reposo", 1500, () => { while (p.Ocupado) { Application.DoEvents(); } Shot("web_reposo"); });
                S("web acciones", 1200, () => { p.Es.ClicActor("main"); p.Es.AlAbrirApp(Boton(), "Abriendo esa cosa."); });
                S("web accion", 800, () => Shot("web_clic"));

                // ---- Static Miku ----
                Apl("Static Miku");
                S("tele transicion", 1300, () => Shot("tele_transicion"));
                S("tele esperar", 3500, () => { });
                S("tele reposo", 1500, () => Shot("tele_reposo"));
                S("tele ruido", 100, () => p.Es.AlAbrirApp(Boton(), "Canal abierto."));
                S("tele ruido shot", 800, () => Shot("tele_ruido"));
                S("tele clic", 600, () => { p.Es.ClicActor("main"); p.Es.Idle(10); });
                S("tele clic shot", 800, () => Shot("tele_clic_idle"));
                S("tele idle2", 800, () => { p.Es.Idle(40); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });

                // ---- Guillotina ----
                Apl("Guillotina");
                S("mew reposo", 1500, () => Shot("mew_reposo"));
                S("mew golpes", 700, () => { for (int i = 0; i < 3; i++) p.Es.ClicActor("G"); });
                S("mew golpes shot", 800, () => Shot("mew_golpes"));
                S("mew fase2", 700, () => { int n = 0; while (!(bool)Priv(p.Es, "fase2") && n++ < 30) p.Es.ClicActor("G"); });
                S("mew fase2 shot", 1200, () => Shot("mew_fase2"));
                S("mew idle", 800, () => { p.Es.Idle(40); p.Es.Idle(55); p.Es.AlAbrirApp(Boton(), "Se lo come."); });
                S("mew idle shot", 800, () => Shot("mew_ataques"));
                S("mew ko", 700, () => { int n = 0; while ((bool)Priv(p.Es, "vivo") && n++ < 60) p.Es.ClicActor("G"); });
                S("mew ko shot", 1000, () => Shot("mew_ko"));

                // ---- Mikaela ----
                Apl("Mikaela");
                S("mlg reposo", 1500, () => Shot("mlg_reposo"));
                S("mlg apuntar", 100, () => { Mouse(p.Pb, "OnMouseDown", MouseButtons.Left); });
                S("mlg apuntar espera", 2600, () => { });
                S("mlg apuntar shot", 100, () => { p.Pb.Invalidate(); Shot("mlg_snipe"); });
                S("mlg disparo", 100, () => { Mouse(p.Pb, "OnMouseUp", MouseButtons.Left); });
                S("mlg disparo shot", 150, () => Shot("mlg_hit"));
                S("mlg dew", 400, () => { for (int i = 0; i < 4; i++) p.Es.AlAbrirApp(Boton(), "Disparo."); p.Es.NoEncontrada(Boton()); });
                S("mlg dew shot", 300, () => Shot("mlg_dew"));
                S("mlg humo", 500, () => { p.Es.Idle(10); p.Es.Idle(45); });
                S("mlg humo shot", 300, () => Shot("mlg_humo"));
                S("mlg fin humo", 3300, () => { });

                // ---- Zodiac ----
                Apl("Zodiac");
                S("oeste reposo", 1500, () => Shot("oeste_reposo"));
                S("oeste disparos", 500, () => { p.Es.AlAbrirApp(Boton(), "Pum."); p.Es.AlAbrirApp(Boton(), "Pum."); p.Es.Idle(10); });
                S("oeste disparos shot", 400, () => Shot("oeste_disparos"));
                S("oeste mover", 500, () => { p.Es.RatonAbajo(new PointF(100, 100), MouseButtons.Left); });
                S("oeste vaciar", 500, () => { while ((int)Priv(p.Es, "balas") > 0) p.Es.AlAbrirApp(Boton(), "x"); p.Es.AlAbrirApp(Boton(), "x"); });
                S("oeste vacio shot", 600, () => Shot("oeste_vacio"));
                S("oeste recarga", 500, () => p.Es.ClicActor("Z"));
                S("oeste duelo", 200, () => { Llama(p.Es, "IniciarDuelo"); });
                S("oeste duelo espera shot", 300, () => Shot("oeste_duelo_espera"));
                S("oeste duelo forzar draw", 150, () => { var d = Priv(p.Es, "duelo"); if (d != null) d.GetType().GetField("T").SetValue(d, 1); });
                S("oeste duelo esperar draw", 250, () => { });
                S("oeste draw shot", 50, () => Shot("oeste_duelo_draw"));
                S("oeste duelo gana", 600, () => p.Es.ClicActor("Z"));
                S("oeste gana shot", 600, () => Shot("oeste_duelo_gana"));
                S("oeste lento", 400, () => { Llama(p.Es, "IniciarDuelo"); });
                S("oeste lento esperar", 6500, () => { });
                S("oeste idle", 400, () => { p.Es.Idle(45); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });

                // ---- Dune ----
                Apl("Dune");
                S("dune reposo", 1500, () => Shot("dune_reposo"));
                S("dune hambre", 500, () => { Priv(p.Es, "hambre", 100f); p.Invalidate(); });
                S("dune hambre shot", 600, () => Shot("dune_hambre"));
                S("dune comer", 300, () => { p.Es.ClicActor("main"); p.Es.AlAbrirApp(Boton(), "Abre."); p.Es.Idle(10); });
                S("dune comer shot", 500, () => Shot("dune_comer"));

                int idx = 0, espera = 0, t0 = App.Ahora;
                var reloj = new Timer { Interval = 100 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1500 || ahora < espera) return;
                        if (idx >= pasos.Count) { reloj.Stop(); p.Close(); return; }
                        var paso = pasos[idx++];
                        try { paso.a(); } catch (Exception ex) { L("ERROR en paso '" + paso.n + "': " + (ex.InnerException ?? ex)); }
                        L("paso " + paso.n);
                        espera = App.Ahora + paso.ms;
                    }
                    catch (Exception ex) { L("ERROR prueba: " + ex); reloj.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("ERROR fatal: " + ex); }
            finally
            {
                if (gSkin != null) File.WriteAllBytes(skinTxt, gSkin); else if (File.Exists(skinTxt)) File.Delete(skinTxt);
                if (gAj != null) File.WriteAllBytes(ajTxt, gAj); else if (File.Exists(ajTxt)) File.Delete(ajTxt);
                try
                {
                    if (File.Exists(errores) && new FileInfo(errores).Length > errIni)
                    {
                        using (var fs = new FileStream(errores, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { fs.Seek(errIni, SeekOrigin.Begin); L("ERRORES INTERNOS NUEVOS:\n" + new StreamReader(fs).ReadToEnd()); }
                    }
                    else L("errores internos nuevos: 0");
                }
                catch { }
                L("FIN");
            }
        }
    }
}
