// Prueba de la disposición del panel (24/12/2026): pestañas, buscador, teclas, rueda, CPU/RAM, intro y glitch de c00lgui, epilepsia y lo que gasta.
// EXE_PES = o (aspecto OG), a (pestañas, buscador y teclas), b (intro, glitch y epilepsia, con fotos), c (gasto de c00lgui, quieto y SeaDrive). Se usa con pruebas/pestanas.sh
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Reflection; using System.Threading.Tasks; using System.Windows.Forms;
namespace Exe.Pruebas
{
    public static class PruebaPestanas
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "pestanas"); static readonly List<string> log = new List<string>(); static VentanaPanel p;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool b, string t) => L((b ? "OK    " : "FALLO ") + t);
        static async Task<bool> Esperar(Func<bool> q, int ms) { int t = App.Ahora; while (App.Ahora - t < ms) { if (q()) return true; await Task.Delay(40); } return q(); }
        static Bitmap Foto(string n = null) { var b = new Bitmap(p.Width, p.Height); p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); if (n != null) b.Save(Path.Combine(Sal, n + ".png")); return b; }
        static void Letras(string s) { var m = typeof(VentanaPanel).GetMethod("OnKeyPress", BindingFlags.NonPublic | BindingFlags.Instance); foreach (var c in s) if (c == ' ') p.TeclaPanel(Keys.Space); else m.Invoke(p, new object[] { new KeyPressEventArgs(c) }); }
        static List<string> Bot() => p.Grid.Controls.OfType<Button>().Select(b => (b.Tag as BotonDef)?.Nombre ?? b.Text).ToList();
        static int Campo(string n) => (int)typeof(Hacker).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p.Es);
        [STAThread] static void Main()
        {
            Directory.CreateDirectory(Sal); var q = Environment.GetEnvironmentVariable("EXE_PES") ?? "a"; File.WriteAllText("skin.txt", "c00lgui"); Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Posicion = false; App.Aj.Intros = q == "b"; if (q != "n") App.Aj.PanelBotones = "todos";
            p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            p.Shown += async (s, e) =>
            {
                try { await Esperar(() => p.AvisoAbierto, 3000); App.Aj.Intros = false; p.CerrarAviso(); await Esperar(() => !p.Ocupado && !p.IntroActiva, 15000); p.Location = new Point(-5000, 100); await (q == "a" ? A() : q == "b" ? B() : q == "o" ? O() : q == "n" ? N() : C()); L("fin"); }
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
            Letras("musica"); Ok(Bot().Contains("Música"), "sin tilde también lo encuentra"); p.TeclaPanel(Keys.Escape); Letras("foto sin"); Ok(p.Busca == "foto sin" && Bot().FirstOrDefault() == "Foto sin ubicación", "con espacio: " + string.Join(", ", Bot())); p.TeclaPanel(Keys.Escape);
            string abre = ""; Listo.Abrir = (q, a) => abre = q; Letras("zzz"); Ok(p.Barra.Pista.Contains("Google"), "«zzz»: " + p.Barra.Pista); Foto("a_nada").Dispose(); p.TeclaPanel(Keys.Enter); Ok(abre.Contains("google") && abre.EndsWith("zzz"), "Intro lo busca en Google (de mentira): " + abre); p.TeclaPanel(Keys.Escape);
            Letras("taller"); p.TeclaPanel(Keys.Enter); Ok(await Esperar(() => Taller.Ventana != null && Taller.Ventana.Visible, 4000) && p.Busca == "", "escribir taller + Intro lo abre y vacía el buscador"); Taller.Ventana?.Hide(); await Esperar(() => !p.Ocupado, 4000);
            int k = Bot().IndexOf("Taller"); if (k >= 0 && k < 9) { Letras((k + 1).ToString()); Ok(await Esperar(() => Taller.Ventana.Visible, 4000), "la tecla " + (k + 1) + " abre Taller"); Taller.Ventana.Hide(); await Esperar(() => !p.Ocupado, 4000); }
            p.TeclaPanel(Keys.Right); p.TeclaPanel(Keys.Down); Ok((p.Elegido?.Tag as BotonDef)?.Nombre == Bot()[3], "flechas: elegido " + (p.Elegido?.Tag as BotonDef)?.Nombre + ", dice: " + p.Barra.Pista); Foto("a_flechas").Dispose();
            await Task.Delay(1800); Ok(GastoPc.Ram > 0 && GastoPc.Ram <= 100 && GastoPc.Cpu >= 0 && GastoPc.Cpu <= 100, $"CPU {GastoPc.Cpu} % y RAM {GastoPc.Ram} %");
            p.ModoSkins = true; p.PagSkins = 0; p.MostrarPagina(); Foto("a_skins").Dispose(); p.TeclaPanel(Keys.Tab); Ok(p.PagSkins == 1, "en Skins, Tab pasa de grupo"); Letras("cl"); Ok(!p.ModoSkins && p.Busca == "cl", "escribir en Skins busca herramientas"); p.TeclaPanel(Keys.Escape);
            App.Aj.OrdenBotones = "mano"; p.IrPestana(1); p.IrPestana(0); Ok(p.NombrePestana(0).StartsWith("MIS BOTONES"), "con orden a mano: " + p.NombrePestana(0)); App.Aj.OrdenBotones = "uso";
            foreach (var sk in new[] { "SeaDrive", "Static Miku", "Sebastian Solace", "Roaring Knight", "c00lgui" }) { p.AplicarSkin(sk); await Esperar(() => !p.Ocupado && !p.IntroActiva, 12000); Letras("clip"); Ok(p.SkinNombre == sk && Bot().FirstOrDefault() == "Clips", sk + ": cambia y el buscador va"); Foto("a_b_" + sk).Dispose(); p.TeclaPanel(Keys.Escape); }
        }
        // el aspecto OG (Ajustes > Panel): páginas con < y >, sin pestañas, buscador ni CPU/RAM, y c00lgui como antes; y volver
        static async Task O()
        {
            Func<string, Button> bt = t => p.Controls.OfType<Button>().FirstOrDefault(b => b.Text == t); Action<string> poner = v => { VentanaAjustes.Mostrar("panel"); var o = Hijos(VentanaAjustes.VAj).OfType<Opciones>().First(x => (string)x.Tag == "PanelAspecto"); VentanaAjustes.VAj.Location = new Point(-5000, 700); o.Elegido = v == "og" ? 1 : 0; };
            poner("og"); await Task.Delay(900); Ok(App.Aj.PanelAspecto == "og" && p.Tabs == null && p.Barra == null && p.Es is HackerOG && p.Height == (int)Math.Round(312 * App.K), "OG puesto desde Ajustes: " + p.Size); Foto("o_c00lgui").Dispose(); using (var b = new Bitmap(VentanaAjustes.VAj.Width, VentanaAjustes.VAj.Height)) { VentanaAjustes.VAj.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "o_ajustes.png")); }
            Ok(File.ReadAllText("ajustes.txt").Contains("PanelAspecto = og"), "se guarda"); int n = 1; var v0 = new HashSet<string>(Bot()); while (n < 20 && p.Pagina < p.TotalPaginas - 1) { bt(">").PerformClick(); foreach (var b in Bot()) v0.Add(b); n++; } Ok(v0.Count == App.Botones.Select(b => b.Nombre).Distinct().Count(), n + " páginas con todos los botones"); bt("<").PerformClick(); Ok(p.Pagina == n - 2, "< vuelve atrás"); p.Pagina = 0; p.MostrarPagina();
            Letras("desc3"); p.TeclaPanel(Keys.Tab); Ok(p.Busca == "" && Bot().Count == 12, "escribir no hace nada, como antes"); p.ModoSkins = true; p.PagSkins = 0; p.MostrarPagina(); bt(">").PerformClick(); Ok(p.PagSkins == 1, "menú Skins con >"); Foto("o_skins").Dispose(); p.ModoSkins = false; p.MostrarPagina();
            foreach (var sk in App.OrdenSkins.Where(s => !App.Archivadas.Contains(s))) { p.SkinNombre = sk; p.Construir(); await Task.Delay(350); if (p.Tabs != null || p.Height != (int)Math.Round(p.Sk.Alto * App.K)) Ok(false, sk + " " + p.Size); Foto("os_" + sk).Dispose(); }
            p.SkinNombre = "c00lgui"; p.Construir(); p.AbrirGuia(); await Task.Delay(300); int pasos = p.GuiaPasos; for (int i = 0; i < 40 && p.GuiaAbierta; i++) { if (p.GuiaPasoActual == 2) Foto("o_guia").Dispose(); p.GuiaAvanzar(); } Ok(!p.GuiaAbierta && pasos == 5, "guía de " + pasos + " pasos");
            await Esperar(() => !p.Ocupado, 3000); poner("nuevo"); await Task.Delay(900); Ok(p.Tabs != null && p.Barra != null && p.Es is Hacker && p.Tabs.Visible, "vuelta al nuevo"); Foto("o_vuelta").Dispose(); VentanaAjustes.VAj?.Close();
        }
        // quien lo abre por primera vez: lo básico, VER MÁS, lo usado se queda, la guía corta y el menú del reloj; y a quien ya lo tenía no se le quita nada
        static async Task N()
        {
            Ok(App.Aj.PanelBotones == "basico" && Bot().Count == 9, "nuevo: MÁS USADOS con " + string.Join(", ", Bot())); Foto("n_usados").Dispose(); int suma = 0;
            for (int i = 1; i < Temas.Todos.Length; i++)
            {
                p.IrPestana(i); var b = Bot(); var todos = App.Botones.Where(x => Temas.Es(x, Temas.Todos[i])).Select(x => x.Nombre).ToList(); suma += b.Count; Ok(b.Count <= 9 && b.Last().StartsWith("VER "), Temas.Todos[i] + ": " + string.Join(", ", b)); Foto("n_tema" + i).Dispose();
                p.Grid.Controls.OfType<Button>().Last().PerformClick(); await Task.Delay(150); Ok(p.BotonesDeAhora().Select(x => x.Nombre).SequenceEqual(todos), "VER MÁS los enseña todos: " + todos.Count); p.IrPestana(0); p.IrPestana(i); Ok(Bot().SequenceEqual(b), "al volver, lo básico");
            }
            L("      a la vista " + suma + " de " + App.Botones.Count); p.IrPestana(4); int antes = Bot().Count; Ok(!Bot().Contains("Torrents"), "Torrents guardado"); Letras("torr"); Ok(Bot().FirstOrDefault() == "Torrents", "pero se encuentra escribiendo"); p.TeclaPanel(Keys.Escape);
            Usos.Contar(App.Botones.First(x => x.Nombre == "Torrents")); p.IrPestana(0); Ok(Bot().FirstOrDefault() == "Torrents" && Bot().Count == 9, "usado: el primero de MÁS USADOS"); p.IrPestana(4); Ok(Bot().Contains("Torrents"), "y se queda en su pestaña");
            App.Botones.Add(new BotonDef("Mío", "https://ejemplo.com")); p.MostrarPagina(); Ok(Bot().Contains("Mío"), "un botón de la persona se ve siempre"); App.Botones.RemoveAt(App.Botones.Count - 1);
            foreach (var sk in App.OrdenSkins.Where(s => !App.Archivadas.Contains(s))) { p.SkinNombre = sk; p.Construir(); p.IrPestana(3); await Task.Delay(120); Foto("ns_" + sk).Dispose(); }
            p.SkinNombre = "c00lgui"; p.Construir(); p.IrPestana(0); p.AbrirGuia(); await Task.Delay(300); Ok(p.GuiaPasos == 5, "guía de " + p.GuiaPasos + " pasos"); int g = 0; while (p.GuiaAbierta && g < 20) { int k = p.GuiaPasoActual; p.GuiaAvanzar(); if (p.GuiaAbierta && p.GuiaPasoActual == k) { await Task.Delay(120); using (var b = new Bitmap(p.Controls[0].Width, p.Controls[0].Height)) { p.Controls[0].DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "n_guia" + k + ".png")); } } g++; } await Esperar(() => !p.Ocupado, 3000);
            VentanaAjustes.Mostrar("panel"); VentanaAjustes.VAj.Location = new Point(-5000, 700); await Task.Delay(400); using (var b = new Bitmap(VentanaAjustes.VAj.Width, VentanaAjustes.VAj.Height)) { VentanaAjustes.VAj.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "n_ajustes.png")); }
            var o = Hijos(VentanaAjustes.VAj).OfType<Opciones>().First(x => (string)x.Tag == "PanelBotones"); o.Elegido = 1; p.IrPestana(3); Ok(App.Aj.PanelBotones == "todos" && !Bot().Any(x => x.StartsWith("VER ")), "Todos, desde Ajustes"); VentanaAjustes.VAj.Close();
            Bandeja.Crear(false); var m = ((NotifyIcon)typeof(Bandeja).GetField("ni", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).ContextMenuStrip; var it = m.Items.OfType<ToolStripMenuItem>().ToList(); L("      menú: " + string.Join(" | ", it.Select(x => x.Text + (x.DropDownItems.Count > 0 ? " ▸" + x.DropDownItems.Count : ""))));
            var den = it.SelectMany(x => x.DropDownItems.OfType<ToolStripMenuItem>()).Select(x => x.Text).ToList(); Ok(Botones.DeSerie.Where(x => x.Abrir.StartsWith("c00lgui:")).All(x => den.Contains(x.Nombre)) && den.Contains("Ahora está sonando"), "en el menú están todas las herramientas");
            File.WriteAllText("ajustes.txt", "Guia = si\r\nTamano = 1.2\r\n"); Ok(Ajustes.Cargar().PanelBotones == "todos", "un ajustes.txt de antes: se le quedan todos"); File.WriteAllText("ajustes.txt", "PanelBotones = basico\r\n"); Ok(Ajustes.Cargar().PanelBotones == "basico", "y lo elegido se recuerda");
        }
        static IEnumerable<Control> Hijos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Hijos(x)));
        static async Task B()
        {
            App.Aj.Intros = true; int t = App.Ahora; p.Es.Llegar(null); Ok(p.IntroActiva, "la pantalla de carga sale"); foreach (var (ms, n) in new[] { (450, "b_i1"), (1800, "b_i2"), (3500, "b_i3") }) { await Esperar(() => App.Ahora - t >= ms, 9000); using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
            Ok(await Esperar(() => !p.IntroActiva && !p.Ocupado, 9000), $"acaba sola a los {(App.Ahora - t) / 1000.0:0.0} s"); p.Es.Llegar(null); await Task.Delay(500); p.IClic(); Ok(await Esperar(() => !p.IntroActiva, 2500), "un clic la salta"); await Esperar(() => !p.Ocupado, 5000); App.Aj.Intros = false;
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
