// Prueba de la disposición del panel (24/12/2026): pestañas, buscador, teclas, rueda, CPU/RAM, intro y glitch de c00lgui, epilepsia y lo que gasta.
// EXE_PES = a (pestañas, buscador y teclas), b (intro, glitch y epilepsia, con fotos), c (gasto de c00lgui, quieto y SeaDrive). Se usa con pruebas/pestanas.sh
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Reflection; using System.Threading.Tasks; using System.Windows.Forms;
namespace Exe.Pruebas
{
    public static class PruebaPestanas
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "pestanas"); static readonly List<string> log = new List<string>(); static VentanaPanel p;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool b, string t) => L((b ? "OK    " : "FALLO ") + t);
        static async Task<bool> Esperar(Func<bool> q, int ms) { int t = Environment.TickCount; while (Environment.TickCount - t < ms) { if (q()) return true; await Task.Delay(40); } return q(); }
        static Bitmap Foto(string n = null) { var b = new Bitmap(p.Width, p.Height); p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); if (n != null) b.Save(Path.Combine(Sal, n + ".png")); return b; }
        static void Letras(string s) { var m = typeof(VentanaPanel).GetMethod("OnKeyPress", BindingFlags.NonPublic | BindingFlags.Instance); foreach (var c in s) if (c == ' ') p.TeclaPanel(Keys.Space); else m.Invoke(p, new object[] { new KeyPressEventArgs(c) }); }
        static List<string> Bot() => p.Grid.Controls.OfType<Button>().Select(b => (b.Tag as BotonDef)?.Nombre ?? b.Text).ToList();
        static int Campo(string n) => (int)typeof(Hacker).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p.Es);
        [STAThread] static void Main()
        {
            Directory.CreateDirectory(Sal); var q = Environment.GetEnvironmentVariable("EXE_PES") ?? "a"; File.WriteAllText("skin.txt", "c00lgui"); Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Posicion = false; App.Aj.Intros = q == "b";
            p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            p.Shown += async (s, e) =>
            {
                try { await Esperar(() => p.AvisoAbierto, 3000); App.Aj.Intros = false; p.CerrarAviso(); await Esperar(() => !p.Ocupado && !p.IntroActiva, 15000); p.Location = new Point(-5000, 100); await (q == "a" ? A() : q == "b" ? B() : C()); L("fin"); }
                catch (Exception ex) { L("FALLO excepción: " + ex); }
                Application.ExitThread();
            };
            Application.Run(p);
        }
        static async Task A()
        {
            Ok(p.SkinNombre == "c00lgui" && Bot().Count == 12, "MÁS USADOS con 12 botones"); var vistos = new HashSet<string>();
            for (int i = 1; i < Temas.Todos.Length; i++) { p.IrPestana(i); var pri = Bot(); int n = 0; do { foreach (var b in Bot()) vistos.Add(b); p.IrPestana(i, true); n++; } while (n < 9 && !Bot().SequenceEqual(pri)); L($"      {p.NombrePestana(i)}: {n} hoja(s)"); Foto("a_tema" + i).Dispose(); }
            Ok(App.Botones.All(b => vistos.Contains(b.Nombre)), "todos los botones salen en alguna pestaña" + string.Join(", ", App.Botones.Where(b => !vistos.Contains(b.Nombre)).Select(b => b.Nombre)));
            p.IrPestana(0); p.TeclaPanel(Keys.Tab); Ok(p.Pestana == 1, "Tab pasa a VÍDEO"); p.TeclaPanel(Keys.Shift | Keys.Tab); p.TeclaPanel(Keys.Shift | Keys.Tab); Ok(p.Pestana == 4, "Mayús+Tab da la vuelta hasta WEB");
            var en = new Point(p.Grid.Left + 9, p.Grid.Top + 9); p.Rueda(en, -120); Ok(p.Pestana == 0, "la rueda cambia de pestaña"); p.Rueda(new Point(5, 5), -120); Ok(p.Pestana == 0, "la rueda fuera de los botones no hace nada");
            Letras("desc"); Ok(p.Busca == "desc" && Bot().FirstOrDefault() == "Descargar vídeos", "«desc» -> " + string.Join(", ", Bot())); Foto("a_busca").Dispose();
            p.TeclaPanel(Keys.Back); Ok(p.Busca == "des", "borrar quita una letra"); p.TeclaPanel(Keys.Escape); Ok(p.Busca == "" && Bot().Count == 12, "Esc vuelve a los de siempre");
            Letras("musica"); Ok(Bot().Contains("Música"), "sin tilde también lo encuentra"); p.TeclaPanel(Keys.Escape); Letras("foto sin"); Ok(p.Busca == "foto sin" && Bot().Count == 1, "con espacio"); p.TeclaPanel(Keys.Escape);
            Letras("zzz"); Ok(Bot().Count == 0 && p.Barra.Pista.StartsWith("no hay"), "«zzz»: " + p.Barra.Pista); Foto("a_nada").Dispose(); p.TeclaPanel(Keys.Enter); p.TeclaPanel(Keys.Escape);
            Letras("taller"); p.TeclaPanel(Keys.Enter); Ok(await Esperar(() => Taller.Ventana != null && Taller.Ventana.Visible, 4000) && p.Busca == "", "escribir taller + Intro lo abre y vacía el buscador"); Taller.Ventana?.Hide(); await Esperar(() => !p.Ocupado, 4000);
            int k = Bot().IndexOf("Taller"); if (k >= 0 && k < 9) { Letras((k + 1).ToString()); Ok(await Esperar(() => Taller.Ventana.Visible, 4000), "la tecla " + (k + 1) + " abre Taller"); Taller.Ventana.Hide(); await Esperar(() => !p.Ocupado, 4000); }
            p.TeclaPanel(Keys.Right); p.TeclaPanel(Keys.Down); Ok((p.Elegido?.Tag as BotonDef)?.Nombre == Bot()[3], "flechas: elegido " + (p.Elegido?.Tag as BotonDef)?.Nombre + ", dice: " + p.Barra.Pista); Foto("a_flechas").Dispose();
            await Task.Delay(1800); Ok(GastoPc.Ram > 0 && GastoPc.Ram <= 100 && GastoPc.Cpu >= 0 && GastoPc.Cpu <= 100, $"CPU {GastoPc.Cpu} % y RAM {GastoPc.Ram} %");
            p.ModoSkins = true; p.PagSkins = 0; p.MostrarPagina(); Foto("a_skins").Dispose(); p.TeclaPanel(Keys.Tab); Ok(p.PagSkins == 1, "en Skins, Tab pasa de grupo"); Letras("cl"); Ok(!p.ModoSkins && p.Busca == "cl", "escribir en Skins busca herramientas"); p.TeclaPanel(Keys.Escape);
            App.Aj.OrdenBotones = "mano"; p.IrPestana(1); p.IrPestana(0); Ok(p.NombrePestana(0).StartsWith("MIS BOTONES"), "con orden a mano: " + p.NombrePestana(0)); App.Aj.OrdenBotones = "uso";
            foreach (var sk in new[] { "SeaDrive", "Static Miku", "Sebastian Solace", "Roaring Knight", "c00lgui" }) { p.AplicarSkin(sk); await Esperar(() => !p.Ocupado && !p.IntroActiva, 12000); Letras("clip"); Ok(p.SkinNombre == sk && Bot().FirstOrDefault() == "Clips", sk + ": cambia y el buscador va"); Foto("a_b_" + sk).Dispose(); p.TeclaPanel(Keys.Escape); }
        }
        static async Task B()
        {
            App.Aj.Intros = true; int t = Environment.TickCount; p.Es.Llegar(null); Ok(p.IntroActiva, "la pantalla de carga sale"); foreach (var (ms, n) in new[] { (450, "b_i1"), (1800, "b_i2"), (3500, "b_i3") }) { await Esperar(() => Environment.TickCount - t >= ms, 9000); using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
            Ok(await Esperar(() => !p.IntroActiva && !p.Ocupado, 9000), $"acaba sola a los {(Environment.TickCount - t) / 1000.0:0.0} s"); p.Es.Llegar(null); await Task.Delay(500); p.IClic(); Ok(await Esperar(() => !p.IntroActiva, 2500), "un clic la salta"); await Esperar(() => !p.Ocupado, 5000); App.Aj.Intros = false;
            Ok(await Esperar(() => Campo("pasosT") > 0, 5000), "glitch del título"); Foto("b_glitch").Dispose(); Ok(await Esperar(() => Campo("pasosB") > 0, 7000), "glitch de un botón"); Foto("b_glitchb").Dispose(); await Task.Delay(9000); Foto("b_codigo").Dispose();
            App.Aj.Epilepsia = true; p.Construir(); await Task.Delay(1500); int alto = (int)(372 * App.K), dif = 0; using (var a = Foto("b_quieto")) { await Task.Delay(5000); using (var b = Foto()) for (int y = 0; y < alto; y += 2) for (int x = 0; x < a.Width; x += 2) if (a.GetPixel(x, y) != b.GetPixel(x, y)) dif++; } Ok(dif == 0, "con epilepsia no se mueve nada (" + dif + ")");
        }
        static async Task C()
        {
            var yo = Process.GetCurrentProcess(); async Task Mide(string n) { await Task.Delay(2500); yo.Refresh(); var a = yo.TotalProcessorTime; var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 9000) { await Task.Delay(100); } yo.Refresh(); L($"      {n}: {100 * (yo.TotalProcessorTime - a).TotalMilliseconds / w.ElapsedMilliseconds:0.0} % de un núcleo, {yo.PrivateMemorySize64 >> 20} MB"); }
            await Mide("c00lgui"); App.Aj.Epilepsia = true; p.Construir(); await Mide("c00lgui quieto"); App.Aj.Epilepsia = false; p.AplicarSkin("SeaDrive"); await Esperar(() => !p.Ocupado, 9000); await Mide("SeaDrive");
        }
    }
}
