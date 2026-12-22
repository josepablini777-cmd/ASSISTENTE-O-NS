// Prueba del personaje de la barra (FUTURO #9): dibujos, física, ventanas, esconderse, dormir, bailar, gasto y modos. Va fuera de la
// pantalla (EXE_SENTADO_PRUEBA) con ratón y ventanas de mentira. Fotos en %TEMP%\exe_pruebas\sentado\. Sin sonido.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaSentado
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "sentado");
        static readonly List<string> log = new List<string>();
        static int fallos;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetGuiResources(IntPtr p, int q);
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }

        // un trozo de escritorio de mentira (con sus ventanas y su barra) alrededor del personaje
        static Bitmap Escena(bool oscuro = false)
        {
            var c = Sentado.Cuadro; var z = Screen.PrimaryScreen.WorkingArea; int W = 640, H = 480;
            int ox = Math.Min((int)Sentado.X - W / 2, z.Right - W), oy = z.Bottom + 48 - H;
            if (Sentado.Y < z.Bottom - 200) oy = (int)Sentado.Y - 340;
            var b = new Bitmap(W, H);
            using (var g = Graphics.FromImage(b))
            {
                using (var f = new LinearGradientBrush(new Rectangle(0, 0, W, H), oscuro ? Color.FromArgb(20, 24, 40) : Color.FromArgb(90, 150, 200), oscuro ? Color.FromArgb(50, 20, 60) : Color.FromArgb(200, 225, 240), 90f)) g.FillRectangle(f, 0, 0, W, H);
                foreach (var v in Enumerable.Reverse(Sentado.PruebaVentanas))
                { var r = v.R; r.Offset(-ox, -oy); g.FillRectangle(Brushes.WhiteSmoke, r); g.FillRectangle(Brushes.SteelBlue, r.X, r.Y, r.Width, 30); g.DrawRectangle(Pens.Gray, r); }
                using (var t = new SolidBrush(Color.FromArgb(32, 32, 36))) g.FillRectangle(t, 0, z.Bottom - oy, W, 48);
                if (Sentado.Visible) g.DrawImageUnscaled(c, (int)Math.Round(Sentado.X) - c.Width / 2 - ox, (int)Math.Round(Sentado.Y) - (c.Height - (int)(8 * Math.Max(1f, App.DpiBase))) - oy);
            }
            return b;
        }
        static void Foto(string n, bool oscuro = false) { using (var b = Escena(oscuro)) b.Save(Path.Combine(Sal, n + ".png"), ImageFormat.Png); }
        static Sentado.Vent V(int id, int x, int y, int w, int h) => new Sentado.Vent { H = (IntPtr)id, R = new Rectangle(x, y, w, h) };
        static async Task Poner(VentanaPanel p, string skin)
        {
            p.Reaparecer(); p.AplicarSkin(skin);
            await Esperar(() => p.SkinNombre == skin && !p.Ocupado && !p.IntroActiva, 20000);
            p.Esconder(); await Esperar(() => Sentado.Visible && Sentado.Hundido < 0.01, 5000);
        }
        static async Task Callado() { await Esperar(() => Sentado.Texto == "" && !Sentado.EnAire, 25000); }
        // cogerlo y llevarlo a un sitio en unos pasos (como con el ratón); se suelta quieto
        static async Task Llevar(int x, int y)
        {
            var a = new Point((int)Sentado.X, (int)Sentado.Y - 40); Sentado.Coger(a);
            for (int i = 1; i <= 12; i++) { Sentado.Mover(new Point(a.X + (x - a.X) * i / 12, a.Y + (y - 40 - a.Y) * i / 12)); await Task.Delay(20); }
            for (int i = 0; i < 8; i++) { Sentado.Mover(new Point(x, y - 40)); await Task.Delay(20); }
        }

        // EXE_SENTADO_PARTE = a (dibujos, clic, avisos), b (cogerlo y ventanas), c (dormir, música, tamaños, gasto), d (Miku y modos). Vacío = todo.
        // Se pueden lanzar las cuatro a la vez, cada una en su carpeta: pruebas\sentado.sh
        static bool Parte(string x) { var e = Environment.GetEnvironmentVariable("EXE_SENTADO_PARTE"); return string.IsNullOrEmpty(e) || e == x; }
        struct RECT { public int L, T, R, B; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                var z = Screen.PrimaryScreen.WorkingArea; int alto;
                Sentado.PruebaRaton = new Point(z.Left + 200, 200);
                if (Parte("a"))
                {
                Ok(Sentado.TieneSkin("SeaDrive") && Sentado.TieneSkin("Static Miku") && !Sentado.TieneSkin("c00lgui"), "la tienen SeaDrive y Static Miku (c00lgui no)");
                Ok(Bandeja.PersonajeMenu != null && Bandeja.PersonajeMenu.DropDownItems.Count >= 3, "menú del icono: Personaje en la barra");
                Ok(!Sentado.Visible, "con el panel a la vista no sale (modo «cuando escondo el panel»)");
                p.Esconder();
                Ok(await Esperar(() => Sentado.Visible, 3000), "al esconder el panel, sale");
                Ok(Sentado.Texto.Contains("Doble clic"), "la primera vez explica cómo se usa");
                await Task.Delay(150); Foto("01_saliendo");
                Ok(await Esperar(() => Sentado.Hundido == 0, 3000), "sube desde detrás de la barra");
                bool habla = false; await Esperar(() => habla |= Sentado.Cara.EndsWith("-habla"), 1500); Ok(habla, "mueve la boca al hablar");
                await Task.Delay(2500); Foto("02_hablando");
                Ok(Sentado.PintadoOk, "Windows acepta la ventana transparente");
                GetWindowRect(Sentado.Ventana.Handle, out RECT rv); Ok(rv.R < 0, "la prueba va fuera de la pantalla (" + rv.L + ".." + rv.R + ")");
                await Callado(); Foto("03_quieta");
                Ok(await Esperar(() => Sentado.Cara == "izq", 3000), "mira hacia el ratón (izquierda)");
                Ok(await Esperar(() => Sentado.Cara == "cerrados", 7000), "parpadea");
                // ---- caricia, clic, avisos ----
                Sentado.Acariciar(); await Task.Delay(700); Ok(Sentado.Feliz && Sentado.Cara.StartsWith("feliz"), "acariciar: ojos contentos y dice algo: " + Sentado.Texto); Foto("04_caricia");
                await Callado();
                Sentado.Coger(new Point((int)Sentado.X, (int)Sentado.Y - 40)); Ok(Sentado.Soltar(), "pulsar sin mover = clic");
                Sentado.Toque(); Ok(Sentado.Texto != "" && p.Escondido, "un clic: reacciona y NO abre el panel: " + Sentado.Texto);
                await Callado();
                Bandeja.Globo("Descarga terminada: Un_nombre_de_archivo_larguisimo_sin_espacios_que_no_cabe_en_una_linea ft. Hatsune Miku [KlTNKOnfXFk].mp4");
                Ok(Sentado.Texto.Contains("Descarga terminada") && Sentado.Feliz && Sentado.EnAire, "los avisos buenos los dice y los celebra saltando"); await Task.Delay(280); Foto("05_celebra_salto");
                await Task.Delay(4500); Foto("06_aviso_largo"); await Callado();
                }
                else { p.Esconder(); await Esperar(() => Sentado.Visible && Sentado.Hundido == 0, 5000); await Callado(); }
                alto = Sentado.AltoSprite;
                if (Parte("b"))
                {
                // ---- cogerlo, lanzarlo, ventanas ----
                await Llevar(z.Left + 900, z.Bottom - 300); Ok(Sentado.Cogido, "se coge"); Foto("07_cogida"); Sentado.Soltar();
                Ok(Sentado.EnAire, "al soltarlo cae"); Ok(await Esperar(() => !Sentado.EnAire, 4000) && Math.Abs(Sentado.Y - z.Bottom) < 1, "y acaba de pie en la barra");
                Ok(Math.Abs(App.Aj.SentadoX - (Sentado.X - z.Left) / z.Width) < 0.01, "se acuerda del sitio");
                { var a = new Point((int)Sentado.X, (int)Sentado.Y - 40); Sentado.Coger(a); for (int i = 1; i < 8; i++) { Sentado.Mover(new Point(a.X + i * 45, a.Y - i * 40)); await Task.Delay(16); } Sentado.Soltar(); double x0 = Sentado.X; await Task.Delay(200); Ok(Sentado.X > x0 + 60, "lanzado, sigue volando"); await Esperar(() => !Sentado.EnAire, 6000); Ok(Sentado.X < z.Right && Sentado.X > z.Left && Math.Abs(Sentado.Y - z.Bottom) < 1, "no se sale de la pantalla"); }
                int vx0 = z.Left + 500, vy0 = z.Bottom - 420;
                Sentado.PruebaVentanas.Add(V(1, vx0, vy0, 700, 300)); await Task.Delay(400);
                await Llevar(vx0 + 350, vy0 - 60); Sentado.Soltar();
                Ok(await Esperar(() => Sentado.SobreVentana && !Sentado.EnAire, 3000) && Math.Abs(Sentado.Y - vy0) < 1, "soltado encima de una ventana, se queda de pie en su borde"); await Task.Delay(400); Foto("08_en_ventana");
                Sentado.PruebaVentanas[0] = V(1, vx0 + 80, vy0 - 30, 700, 300); await Task.Delay(200);
                Ok(Sentado.SobreVentana && Math.Abs(Sentado.Y - (vy0 - 30)) < 1 && Math.Abs(Sentado.X - (vx0 + 430)) < 3, "si mueves la ventana, va con ella");
                Sentado.PruebaVentanas.Clear(); Ok(await Esperar(() => !Sentado.SobreVentana && !Sentado.EnAire && Math.Abs(Sentado.Y - z.Bottom) < 1, 4000), "si la cierras, se cae a la barra");
                // ---- una ventana ocupa su sitio ----
                Sentado.PruebaVentanas.Add(V(2, z.Left, z.Top, z.Width, z.Height));
                Ok(await Esperar(() => Sentado.Tapado && Math.Abs(Sentado.Hundido - 0.53) < 0.02, 14000), "con una ventana maximizada solo asoma la cabeza"); await Callado(); Foto("09_asomada");
                // asomado: el ratón encima no lo asusta, se coge, y al soltarlo se queda entero un rato
                Sentado.PruebaRaton = new Point((int)Sentado.X, z.Bottom - 60); await Task.Delay(900); Ok(Math.Abs(Sentado.Hundido - 0.53) < 0.02, "asomado, con el ratón encima NO se esconde"); Foto("09b_raton_encima");
                await Llevar((int)Sentado.X - 200, z.Bottom - 250); Ok(Sentado.Cogido && Sentado.Hundido == 0, "asomado, se puede coger y sale entero"); Sentado.PruebaRaton = new Point(z.Left + 200, 200); Sentado.Soltar();
                await Esperar(() => !Sentado.EnAire, 4000); await Task.Delay(1500); Ok(Sentado.Hundido == 0, "al soltarlo se queda entero un rato"); Ok(await Esperar(() => Math.Abs(Sentado.Hundido - 0.53) < 0.02, 12000), "y luego vuelve a asomarse");
                Sentado.Toque(); Ok(await Esperar(() => Sentado.Hundido < 0.01, 1500), "un clic asomado: sale entero"); Ok(await Esperar(() => Math.Abs(Sentado.Hundido - 0.53) < 0.02, 14000), "y se vuelve a agachar");
                App.Aj.SentadoHuye = true; Sentado.PruebaRaton = new Point((int)Sentado.X, z.Bottom - 60); Ok(await Esperar(() => Sentado.Hundido > 0.99, 2000), "con «esconderme si acercas el ratón», se agacha del todo");
                Sentado.PruebaRaton = new Point(z.Left + 200, 200); Ok(await Esperar(() => Sentado.Hundido < 0.55, 4000), "y vuelve a asomarse cuando te vas"); App.Aj.SentadoHuye = false;
                Sentado.PonerAsoma(false); Ok(await Esperar(() => Sentado.Hundido > 0.99, 2000) && !Sentado.SeVe, "sin «asomarme», se esconde del todo (y los avisos van en globo)"); Sentado.PonerAsoma(true);
                Sentado.PruebaVentanas.Clear(); Ok(await Esperar(() => Sentado.Hundido == 0, 3000), "al quitar la ventana, sale entero");
                }
                if (Parte("c"))
                {
                // ---- dormir y música ----
                await Callado(); Sentado.PruebaInactivo = 300000;
                Ok(await Esperar(() => Sentado.Dormido, 4000) , "si no tocas el PC, se duerme"); await Task.Delay(1800); Ok(Sentado.Cara == "cerrados", "con los ojos cerrados"); Foto("10_dormida", true);
                Sentado.PruebaInactivo = 0; Ok(await Esperar(() => !Sentado.Dormido, 2000), "y se despierta al volver"); await Callado();
                Sentado.PruebaMusica = true; Ok(await Esperar(() => Sentado.Bailando, 2000), "baila con la música"); await Task.Delay(2300); Foto("11_bailando"); Sentado.PruebaMusica = false; await Task.Delay(300);
                // ---- pantalla completa ----
                Sentado.PruebaCompleta = "video"; Ok(await Esperar(() => !Sentado.Visible, 2500), "en un vídeo a pantalla completa se va");
                Sentado.PruebaCompleta = "juego"; Ok(await Esperar(() => Sentado.Visible && Math.Abs(Sentado.Y - Screen.PrimaryScreen.Bounds.Bottom) < 1, 2500), "en un juego sale (abajo del todo)");
                Sentado.PonerJuegos(false); Ok(!Sentado.Visible, "salvo que lo quites"); Sentado.PonerJuegos(true); Sentado.PruebaCompleta = ""; await Esperar(() => Sentado.Visible && Sentado.Hundido == 0, 3000);
                // ---- tamaños: nítida y con los pies en el suelo ----
                foreach (var t in new[] { 0.7, 1.4, 1.0 }) { Sentado.PonerTam(t); await Task.Delay(700); Ok(Math.Abs(Sentado.AltoSprite - alto * t) < 2, $"tamaño {t}: {Sentado.AltoSprite} px"); Foto("12_tam_" + (int)(t * 10)); }
                // ---- bocadillo en la esquina ----
                App.Aj.SentadoX = 1; Sentado.PonerTam(0.7); Sentado.PonerTam(1); await Task.Delay(500); Sentado.Decir("En la esquina del todo el bocadillo no se sale de la pantalla, se corre hacia dentro."); await Task.Delay(3200); Foto("13_esquina"); App.Aj.SentadoX = -1; App.Aj.SentadoTam = 1; App.Aj.SentadoAsoma = true; App.Aj.SentadoHuye = false; App.Aj.SentadoJuegos = true; await Callado();
                // ---- gasto ----
                foreach (var (que, mus, inac) in new[] { ("quieta", false, 0), ("bailando", true, 0), ("dormida", false, 300000) })
                {
                    Sentado.PruebaMusica = mus; Sentado.PruebaInactivo = inac; await Task.Delay(1200);
                    using (var yo = System.Diagnostics.Process.GetCurrentProcess())
                    { var c0 = yo.TotalProcessorTime; int n0 = Sentado.Pintados, g0 = GetGuiResources(yo.Handle, 0); var t0 = DateTime.Now; await Task.Delay(5000); yo.Refresh(); double s = (DateTime.Now - t0).TotalSeconds, cpu = (yo.TotalProcessorTime - c0).TotalSeconds / s * 100; int g1 = GetGuiResources(yo.Handle, 0); L($"  {que}: {cpu:0.0} % de un núcleo, {(Sentado.Pintados - n0) / s:0} cuadros/s, objetos GDI {g0} -> {g1}"); Ok(cpu < 15 && g1 - g0 < 10, "gasto bajo y sin fugas (" + que + ")"); }
                }
                Sentado.PruebaMusica = false; Sentado.PruebaInactivo = 0;
                }
                if (Parte("d"))
                {
                // ---- Static Miku ----
                p.Reaparecer(); Ok(!Sentado.Visible, "al abrir el panel, se va");
                await Poner(p, "Static Miku"); await Callado(); for (int i = 0; i < 3; i++) { await Task.Delay(500); Foto("14_miku_" + i, i == 1); }
                Sentado.Acariciar(); await Task.Delay(700); Foto("15_miku_caricia"); await Callado();
                Ok(Sentado.Raro(), "momento raro: interferencias"); await Task.Delay(100); Foto("16_miku_ruido", true); await Task.Delay(900); Foto("17_miku_tele", true); Ok(await Esperar(() => !Sentado.Raro_, 4000), "y se le pasa");
                App.Aj.Epilepsia = true; Sentado.Raro(); await Task.Delay(100); Foto("18_miku_modo_seguro", true); await Esperar(() => !Sentado.Raro_, 4000); App.Aj.Epilepsia = false;
                Sentado.PruebaVentanas.Add(V(2, z.Left, z.Top, z.Width, z.Height)); await Task.Delay(1800); Foto("19_miku_asomada"); Sentado.PruebaVentanas.Clear(); await Task.Delay(900);
                for (int i = 0; i < 8; i++) { Sentado.HazAlgo(); await Task.Delay(500); } Ok(true, "¡Haz algo! muchas veces seguidas");
                await Esperar(() => !Sentado.EnAire && !Sentado.Raro_, 6000); Ok(Math.Abs(Sentado.Y - z.Bottom) < 1, "y acaba en el suelo");
                // ---- modos ----
                Sentado.Poner("siempre"); p.Reaparecer(); await Task.Delay(400); Ok(Sentado.Visible, "modo «siempre»: sigue con el panel abierto");
                Sentado.Poner("escondido"); Ok(!Sentado.Visible, "modo «cuando escondo el panel»: con el panel abierto se va");
                p.AplicarSkin("c00lgui"); await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado && !p.IntroActiva, 20000);
                p.Esconder(); await Task.Delay(600); Ok(!Sentado.Visible, "skin sin personaje: no sale");
                await Poner(p, "SeaDrive"); Ok(Sentado.Visible, "vuelve con SeaDrive");
                Sentado.Poner("nunca"); Ok(!Sentado.Visible, "modo «nunca»: no sale");
                Sentado.Poner("escondido"); Ok(Sentado.Visible, "lo vuelves a poner y sale");
                }
            }
            catch (Exception ex) { fallos++; L("excepción: " + ex); }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
                Sentado.Quitar();
                p.Close();
                Application.ExitThread();
            }
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal, "*.png")) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
            if (File.Exists(errores)) File.Move(errores, Path.Combine(Path.GetTempPath(), "exe_errores_viejo_" + DateTime.Now.ToString("HHmmss") + ".txt"));
            Environment.SetEnvironmentVariable("EXE_SENTADO_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-sentado");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.Sentado = "escondido"; App.Aj.SentadoX = -1; App.Aj.AlCerrar = "esconder";
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "SeaDrive");
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                bool empezado = false;
                var reloj = new Timer { Interval = 300 };
                reloj.Tick += (s, e) =>
                {
                    var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR"));
                    if (cont != null) { cont.PerformClick(); return; }
                    if (!empezado && !p.Ocupado && !p.IntroActiva) { empezado = true; reloj.Stop(); _ = Pasos(p); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            finally { foreach (var kv in guard) Devolver(kv.Key, kv.Value); Bandeja.Quitar(); }
        }
    }
}
