// Prueba de los estilos de la letra D (pizza, gran, punk, enfosi, abismo) FUERA de la pantalla.
// Compilar: compilar.ps1 -Salida pruebas\bin\PruebaEstilosE.exe -Extra pruebas\PruebaEstilosE.cs -Main Exe.Pruebas.PruebaEstilosE
// Capturas a MEDIO tamaño en %TEMP%\exe_pruebasE
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEstilosE
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebasE");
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
                Apl("Soft Fuzzy Man");
                S("niebla reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("niebla_reposo"); });
                S("niebla clics", 300, () => { p.Es.ClicActor("F"); p.Es.ClicActor("G"); p.Es.Idle(10); p.Es.Idle(35); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("niebla clic shot", 500, () => Shot("niebla_clic"));
                S("niebla apps", 300, () => { for (int i = 0; i < 6; i++) p.Es.AlAbrirApp(Boton(), "Hecho."); });
                S("niebla niebla shot", 700, () => Shot("niebla_niebla"));
                S("niebla fin", 3500, () => { });
                Apl("Evil Scary");
                S("evil reposo", 1800, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("evil_reposo"); });
                S("evil clic", 300, () => { p.Es.ClicActor("E"); p.Es.AlAbrirApp(Boton(), "Ruido."); p.Es.Idle(45); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("evil clic shot", 500, () => Shot("evil_clic"));
                S("evil stall", 300, () => { var e = Priv(p.Es, "es"); Priv(e, "Fase", "aviso"); Priv(e, "Prox", App.Ahora + 100000); Priv(e, "Dist", 40.0); Priv(e, "Gigante", true); });
                S("evil stall shot", 800, () => Shot("evil_stall"));
                S("evil carga", 300, () => { var e = Priv(p.Es, "es"); Priv(e, "Fase", "carga"); });
                S("evil carga shot", 600, () => Shot("evil_carga"));
                S("evil susto", 300, () => { var e = Priv(p.Es, "es"); Priv(e, "Fase", "lento"); Priv(e, "Dist", 1.0); Priv(e, "Prox", App.Ahora + 100000); p.Es.AlAbrirApp(Boton(), "x"); });
                S("evil susto shot", 250, () => Shot("evil_susto"));
                S("evil fin", 2500, () => { });
                Apl("Weathergirl");
                S("clima reposo", 2500, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("clima_reposo"); });
                S("clima clics", 300, () => { p.Es.ClicActor("W"); p.Es.Idle(10); p.Es.Idle(30); p.Es.Idle(45); p.Es.Idle(70); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("clima lluvia", 300, () => { var e = Priv(p.Es, "wg"); Priv(e, "Cielo", "lluvia"); Priv(e, "Paraguas", 0); });
                S("clima lluvia shot", 1200, () => Shot("clima_lluvia"));
                S("clima paraguas", 300, () => { p.Es.RatonAbajo(new PointF(430, 215), MouseButtons.Left); });
                S("clima paraguas shot", 700, () => Shot("clima_paraguas"));
                S("clima llorar", 300, () => { for (int i = 0; i < 6; i++) p.Es.AlAbrirApp(Boton(), "Mm."); });
                S("clima llora shot", 1800, () => Shot("clima_tormenta"));
                S("clima consuelo", 300, () => { for (int i = 0; i < 3; i++) p.Es.ClicActor("W"); });
                S("clima vivos shot", 800, () => Shot("clima_vivos"));
                Apl("Painter");
                S("pintor reposo", 2500, () => { while (p.Ocupado && !p.IsDisposed) Application.DoEvents(); Shot("pintor_reposo"); });
                S("pintor dibuja", 3000, () => { Priv(Priv(p.Es, "pr"), "DibProx", 0); });
                S("pintor dibuja shot", 100, () => Shot("pintor_dibuja"));
                S("pintor clics", 300, () => { p.Es.ClicActor("P"); p.Es.Idle(10); p.Es.Idle(40); p.Es.Idle(65); p.Es.Idle(90); p.Es.NoEncontrada(Boton()); p.Es.AbreWeb(Boton()); });
                S("pintor apps", 300, () => { for (int i = 0; i < 3; i++) p.Es.AlAbrirApp(Boton(), "Hecho."); });
                S("pintor paisaje shot", 1500, () => Shot("pintor_paisaje"));
                S("pintor mina", 300, () => { for (int i = 0; i < 3; i++) p.Es.AlAbrirApp(Boton(), "Hecho."); });
                S("pintor mina shot", 1200, () => Shot("pintor_mina"));
                S("pintor mina fin", 8000, () => { });
                S("pintor fin shot", 100, () => Shot("pintor_triste"));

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
