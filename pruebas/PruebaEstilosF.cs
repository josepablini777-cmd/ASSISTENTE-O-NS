// Prueba de los estilos de la letra F (knight, boneyard, corrupta, silix, sfoth) FUERA de la pantalla. Capturas a medio tamano en %TEMP%\exe_pruebasF
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosF
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebasF");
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
        static void ShotOv(string n) { var ov = (Control)Priv(p.Es, "kgOv"); using (var b0 = new Bitmap(ov.Width, ov.Height)) ov.DrawToBitmap(b0, new Rectangle(0, 0, b0.Width, b0.Height)); { var e0 = Priv(p.Es, "kg"); Priv(e0, "TxtT0", (int)Priv(e0, "TxtT0") - 5000); } using (var b = new Bitmap(ov.Width, ov.Height)) { ov.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); } }
        static object Priv(object o, string campo) => o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).GetValue(o);
        static void Priv(object o, string campo, object v) => o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).SetValue(o, v);
        static void Llama(object o, string m, params object[] a) => o.GetType().GetMethod(m, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Invoke(o, a);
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
                string solo = Environment.GetEnvironmentVariable("EXE_EST") ?? "", grupo = ""; void S(string n, int ms, Action a) { if (solo == "" || grupo == "" || grupo == "c00lgui" || grupo.StartsWith(solo)) pasos.Add((n, a, ms)); }   // EXE_EST = solo esa skin
                void Apl(string skin) { grupo = skin; S("aplicar " + skin, 700, () => p.AplicarSkin(skin)); }
                S("base", 300, () => { p.SkinNombre = "c00lgui"; p.Construir(); });

                Apl("Roaring Knight");
                S("knight reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("knight_reposo"); });
                S("knight clics", 300, () => { p.Es.ClicActor("K"); p.Es.Idle(10); p.Es.Idle(35); p.Es.Idle(60); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("knight apps", 300, () => { for (int i = 0; i < 8; i++) p.Es.AlAbrirApp(Boton(), "Hecho."); });
                S("knight roar shot", 500, () => Shot("knight_roar"));
                S("knight fight", 300, () => { p.Es.RatonAbajo(new PointF(650, 250), MouseButtons.Left); });
                S("knight fight shot1", 2500, () => ShotOv("knight_fight1"));
                S("knight tiempo", 1500, () => { var e = Priv(p.Es, "kg"); Priv(e, "T0", App.Ahora - 12000); });
                S("knight fight shot2", 1500, () => { { var e0 = Priv(p.Es, "kg"); L("txt=[" + Priv(e0, "Txt") + "] t0=" + Priv(e0, "TxtT0") + " now=" + App.Ahora); } ShotOv("knight_ov"); var ov = (Control)Priv(p.Es, "kgOv"); L("z=" + p.Controls.IndexOf(ov) + " vis=" + ov.Visible + " size=" + ov.Size + " panelsize=" + p.ClientSize); using (var b = new Bitmap(ov.Width, ov.Height)) { ov.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, "knight_ov.png")); } Shot("knight_fight2"); });
                S("knight lluvia", 300, () => { var e = Priv(p.Es, "kg"); Priv(e, "T0", App.Ahora - 17500); });
                S("knight fight shot3", 600, () => ShotOv("knight_fight3"));
                S("knight victoria", 300, () => { var e = Priv(p.Es, "kg"); Priv(e, "T0", App.Ahora - 28450); });
                S("knight victoria shot", 1200, () => ShotOv("knight_victoria"));
                S("knight salir", 300, () => { var ov = (Control)Priv(p.Es, "kgOv"); Llama(p.Es, "KgSalir", true); });

                Apl("Dybbuk");
                S("dybbuk reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("dybbuk_reposo"); });
                S("dybbuk clics", 300, () => { for (int i = 0; i < 4; i++) p.Es.ClicActor("D"); p.Es.Idle(10); p.Es.Idle(55); p.Es.Idle(62); p.Es.Idle(80); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("dybbuk apps", 300, () => { for (int i = 0; i < 5; i++) p.Es.AlAbrirApp(Boton(), "Hecho."); });
                S("dybbuk wisps shot", 800, () => Shot("dybbuk_wisps"));
                S("dybbuk posee", 300, () => { Priv(p.Es, "hp", 1); Priv(p.Es, "wispsHasta", 0); p.Es.ClicActor("D"); p.Es.ClicActor("D"); });
                S("dybbuk posee shot", 4000, () => Shot("dybbuk_posee"));

                Apl("Ellie");
                S("ellie reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("ellie_reposo"); });
                S("ellie clics", 300, () => { p.Es.ClicActor("E"); p.Es.ClicActor("N"); p.Es.Idle(10); p.Es.Idle(55); p.Es.Idle(80); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); p.Es.AlAbrirApp(Boton(), "x"); });
                S("ellie rabia", 300, () => { Priv(p.Es, "rabia", 70.0); });
                S("ellie rabia shot", 700, () => Shot("ellie_rabia"));
                S("ellie glitch", 300, () => { Priv(p.Es, "rabia", 99.9); });
                S("ellie glitch shot", 900, () => Shot("ellie_glitch"));

                Apl("Silix y Pendeja");
                S("silix reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("silix_reposo"); });
                S("silix clics", 300, () => { p.Es.ClicActor("S"); p.Es.ClicActor("P"); p.Es.Idle(10); p.Es.Idle(80); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); p.Es.AlAbrirApp(Boton(), "x"); });
                S("silix tanque", 300, () => { Priv(p.Es, "s", 99.0); p.Es.ClicActor("S"); });
                S("silix tanque shot", 1500, () => Shot("silix_tanque"));
                S("silix fin tanque", 7500, () => { });
                S("silix furia", 300, () => { Priv(p.Es, "p", 99.0); p.Es.ClicActor("P"); });
                S("silix furia shot", 800, () => Shot("silix_furia"));

                Apl("Shedletsky");
                S("shed reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("shed_reposo"); });
                S("shed clics", 300, () => { p.Es.ClicActor("S"); p.Es.ClicActor("P"); p.Es.Idle(10); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("shed duelo", 300, () => { p.Es.AlAbrirApp(Boton(), "x"); });
                S("shed duelo shot", 1100, () => Shot("shed_duelo"));
                S("shed ko", 1200, () => { });
                S("shed ko shot", 100, () => Shot("shed_ko"));
                S("shed malo", 300, () => { Llama(p.Es, "AparecerMalo"); });
                S("shed malo shot", 800, () => Shot("shed_malo"));

                Apl("c00lgui");
                bool dentro = false; int malos = 0, idx = 0, espera = 0, t0 = App.Ahora;
                var reloj = new Timer { Interval = 100 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1500 || ahora < espera) return;
                        if (idx >= pasos.Count) { if (dentro) return; L("FALLOS EN PASOS: " + malos); reloj.Stop(); p.Close(); return; }
                        if (dentro) return;                        var paso = pasos[idx++]; dentro = true;   // un paso que espera con DoEvents no deja entrar al siguiente
                        try { paso.a(); } catch (Exception ex) { malos++; L("ERROR en paso '" + paso.n + "': " + (ex.InnerException ?? ex)); }
                        L("paso " + paso.n); dentro = false;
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
                        using (var fs = new FileStream(errores, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { fs.Seek(errIni, SeekOrigin.Begin); L("ERRORES INTERNOS NUEVOS:\n" + new StreamReader(fs).ReadToEnd()); }
                    else L("errores internos nuevos: 0");
                }
                catch { }
                L("FIN");
            }
        }
    }
}
