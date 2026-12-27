// Prueba de los estilos de la letra D (pizza, gran, punk, enfosi, abismo) FUERA de la pantalla.
// Compilar: compilar.ps1 -Salida pruebas\bin\PruebaEstilosD.exe -Extra pruebas\PruebaEstilosD.cs -Main Exe.Pruebas.PruebaEstilosD
// Capturas a MEDIO tamaño en %TEMP%\exe_pruebasD
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosD
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebasD");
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
        static void Priv(object o, string campo, object v) => o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).SetValue(o, v is int && o.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).FieldType == typeof(double) ? (object)(double)(int)v : v);
        static void Llama(object o, string m, params object[] a) => o.GetType().GetMethod(m, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Invoke(o, a);
        static void Mouse(Control c, string ev, MouseButtons b) =>
            typeof(Control).GetMethod(ev, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).Invoke(c, new object[] { new MouseEventArgs(b, 1, 60, 50, 0) });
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

                Apl("Kevin");
                S("pizza reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("pizza_reposo"); });
                S("pizza comer", 400, () => { for (int i = 0; i < 3; i++) p.Es.AlAbrirApp(Boton(), "Ñam."); p.Es.ClicActor("V"); });
                S("pizza comer shot", 500, () => Shot("pizza_comer"));
                S("pizza tocar1", 300, () => { p.Es.RatonAbajo(new PointF(452, 224), MouseButtons.Left); });
                S("pizza tocar1 shot", 600, () => Shot("pizza_toque1"));
                S("pizza tocar2", 300, () => { p.Es.RatonAbajo(new PointF(452, 224), MouseButtons.Left); });
                S("pizza tocar2 shot", 600, () => Shot("pizza_toque2"));
                S("pizza tocar3", 300, () => { p.Es.RatonAbajo(new PointF(452, 224), MouseButtons.Left); });
                S("pizza fuego shot", 1500, () => Shot("pizza_fuego"));
                S("pizza fin fuego", 2500, () => { });
                S("pizza vaciar", 300, () => { for (int i = 0; i < 9; i++) p.Es.AlAbrirApp(Boton(), "Ñam."); });
                S("pizza vacia shot", 600, () => Shot("pizza_vacia"));
                S("pizza queso", 3500, () => { Priv(p.Es, "trozos", 8); Llama(p.Es, "Queso"); });
                S("pizza queso shot", 600, () => Shot("pizza_queso"));
                S("pizza quitar", 300, () => { p.Es.RatonAbajo(new PointF(452, 224), MouseButtons.Left); p.Es.Idle(10); p.Es.Idle(55); p.Es.Idle(65); p.Es.Idle(72); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("pizza clics", 300, () => { for (int i = 0; i < 12; i++) p.Es.ClicActor("V"); });

                Apl("Gran");
                S("gran reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("gran_reposo"); });
                S("gran apps", 300, () => { for (int i = 0; i < 10; i++) p.Es.AlAbrirApp(Boton(), "Sujeto."); p.Es.ClicActor("G"); });
                S("gran apps shot", 500, () => Shot("gran_sujetos"));
                S("gran idle", 300, () => { p.Es.Idle(10); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("gran fin", 6500, () => { });
                S("gran destapada shot", 100, () => Shot("gran_destapada"));

                Apl("Kennyoung");
                S("punk reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("punk_reposo"); });
                S("punk animado", 300, () => { Priv(p.Es, "energia", 100.0); Priv(p.Es, "compania", 100.0); Priv(p.Es, "cambioT", 0); Priv(p.Es, "ult", App.Ahora); });
                S("punk animado espera", 2500, () => { });
                S("punk animado shot", 100, () => Shot("punk_animado"));
                S("punk clics", 300, () => { for (int i = 0; i < 5; i++) p.Es.RatonAbajo(new PointF(500, 150), MouseButtons.Left); });
                S("punk explota shot", 300, () => Shot("punk_explota"));
                S("punk cansado", 300, () => { Priv(p.Es, "energia", 10.0); Priv(p.Es, "cambioT", 0); p.Es.AlAbrirApp(Boton(), "x"); });
                S("punk cansado espera", 2500, () => Shot("punk_cansado"));
                S("punk agobiado", 300, () => { Priv(p.Es, "agobio", 90.0); Priv(p.Es, "cambioT", 0); p.Es.Idle(10); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("punk agobiado espera", 2500, () => Shot("punk_agobiado"));
                S("punk solo", 300, () => { Priv(p.Es, "agobio", 0.0); Priv(p.Es, "energia", 70.0); Priv(p.Es, "compania", 5.0); Priv(p.Es, "cambioT", 0); });
                S("punk solo espera", 2500, () => { p.Es.ClicActor("main"); Shot("punk_solo"); });

                Apl("Enfosi");
                S("enfosi reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("enfosi_reposo"); });
                S("enfosi llega", 300, () => { p.Es.AlAbrirApp(Boton(), "Llega."); });
                S("enfosi llega shot", 1200, () => Shot("enfosi_glaggle"));
                S("enfosi clic", 300, () => { p.Es.ClicActor("W"); });
                S("enfosi clic shot", 600, () => Shot("enfosi_clic"));
                S("enfosi forzar strike", 300, () => { for (int n = 0; n < 5; n++) { var w = Priv(p.Es, "w"); if (w == null) { Llama(p.Es, "Llega"); w = Priv(p.Es, "w"); } if (w == null) break; w.GetType().GetField("Falso").SetValue(w, 0); p.Es.ClicActor("W"); } });
                S("enfosi strike shot", 400, () => Shot("enfosi_strike"));
                S("enfosi jefe", 3000, () => { Priv(p.Es, "w", null); Priv(p.Es, "cartel", null); Priv(p.Es, "ola", 2); Llama(p.Es, "Jefe"); });
                S("enfosi jefe shot", 800, () => Shot("enfosi_jefe"));
                S("enfosi golpes", 300, () => { for (int i = 0; i < 4; i++) p.Es.ClicActor("W"); p.Es.ClicActor("E"); p.Es.Idle(10); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("enfosi cartel", 1500, () => { Priv(p.Es, "w", null); Llama(p.Es, "FinOla"); });
                S("enfosi cartel shot", 600, () => Shot("enfosi_cartel"));
                S("enfosi derrota", 300, () => { Priv(p.Es, "cartel", null); Llama(p.Es, "Derrota"); });
                S("enfosi gameover shot", 600, () => Shot("enfosi_gameover"));
                S("enfosi fin", 3500, () => { });

                Apl("Nanachi");
                S("abismo reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("abismo_reposo"); });
                S("abismo apps", 300, () => { for (int i = 0; i < 5; i++) p.Es.AlAbrirApp(Boton(), "Ingrediente."); });
                S("abismo estofado shot", 600, () => Shot("abismo_estofado"));
                S("abismo mimos", 300, () => { for (int i = 0; i < 12; i++) p.Es.ClicActor("N"); });
                S("abismo mimos shot", 600, () => Shot("abismo_mimos"));
                S("abismo mitty", 300, () => { p.Es.ClicActor("M"); p.Es.Idle(10); p.Es.Idle(35); p.Es.Idle(45); p.Es.Idle(55); p.Es.Idle(65); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("abismo mitty shot", 600, () => Shot("abismo_mitty"));

                // un cambio de skin al final para comprobar el Salir()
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
