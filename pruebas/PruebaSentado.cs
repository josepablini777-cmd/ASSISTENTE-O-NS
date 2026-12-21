// Prueba del personaje sentado en la barra (FUTURO #9): SeaDrive y Static Miku. Sale fuera de la pantalla
// (EXE_SENTADO_PRUEBA); lo que pinta (Sentado.Cuadro) se pega sobre un escritorio de mentira con su barra de tareas
// para mirarlo. Capturas en %TEMP%\exe_pruebas\sentado\. Sin sonido.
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
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }

        // el cuadro del personaje sobre un escritorio de mentira (fondo + barra de tareas de 48 px)
        static void Foto(string n, bool oscuro = false)
        {
            var c = Sentado.Cuadro; if (c == null) { L("  (sin cuadro para " + n + ")"); return; }
            int W = 560, H = Math.Max(420, c.Height + 80), barra = 48;
            using (var b = new Bitmap(W, H))
            using (var g = Graphics.FromImage(b))
            {
                using (var fondo = new LinearGradientBrush(new Rectangle(0, 0, W, H), oscuro ? Color.FromArgb(20, 24, 40) : Color.FromArgb(90, 150, 200), oscuro ? Color.FromArgb(50, 20, 60) : Color.FromArgb(200, 225, 240), 90f))
                    g.FillRectangle(fondo, 0, 0, W, H);
                using (var tb = new SolidBrush(Color.FromArgb(235, 32, 32, 36))) g.FillRectangle(tb, 0, H - barra, W, barra);
                using (var f = new Font("Segoe UI", 9)) g.DrawString("12:34\n21/12/2026", f, Brushes.White, W - 70, H - barra + 6);
                int pie = H - barra + 3;
                g.DrawImage(c, W - c.Width - 40, pie - c.Height, c.Width, c.Height);
                b.Save(Path.Combine(Sal, n + ".png"), ImageFormat.Png);
            }
        }

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                Ok(Sentado.TieneSkin("SeaDrive") && Sentado.TieneSkin("Static Miku"), "SeaDrive y Static Miku tienen personaje sentado");
                Ok(!Sentado.TieneSkin("c00lgui"), "c00lgui todavía no");
                Ok(Bandeja.PersonajeMenu != null && Bandeja.PersonajeMenu.DropDownItems.Count >= 3, "menú del icono: Personaje en la barra");
                // ---- SeaDrive ----
                Ok(!Sentado.Visible, "con el panel a la vista no sale (modo «cuando escondo el panel»)");
                p.Esconder();
                Ok(await Esperar(() => Sentado.Visible, 3000), "al esconder el panel, SeaDrive se sienta en la barra");
                Ok(Sentado.Texto.Contains("Haz clic en mí"), "la primera vez explica cómo se usa: " + Sentado.Texto);
                await Task.Delay(400); Foto("1_seadrive_hablando");
                await Task.Delay(1500); Foto("1b_seadrive_hablando_entero");
                var t0 = Sentado.Cuadro?.Size ?? Size.Empty; L("  ventana: " + Sentado.Ventana.Size + ", cuadro " + t0);
                Ok(Sentado.PintadoOk, "Windows acepta la ventana transparente (UpdateLayeredWindow)");
                await Esperar(() => Sentado.Texto == "", 20000);
                Foto("2_seadrive_quieta");
                Bandeja.Globo("¡Descarga terminada! «Static ft. Hatsune Miku.mp4» ya está en tu carpeta.");
                Ok(Sentado.Texto.Contains("Descarga terminada"), "los avisos (antes globo junto al reloj) los dice el personaje");
                await Task.Delay(3500); Foto("3_seadrive_aviso");
                // ---- cambiar a Static Miku (desde el panel, como el usuario) ----
                p.Reaparecer();
                Ok(await Esperar(() => !Sentado.Visible, 3000), "al abrir el panel, se va de la barra");
                p.AplicarSkin("Static Miku");
                await Esperar(() => p.SkinNombre == "Static Miku" && !p.Ocupado && !p.IntroActiva, 20000);
                p.Esconder();
                Ok(await Esperar(() => Sentado.Visible, 3000), "Static Miku se sienta en la barra");
                Ok(!Sentado.Texto.Contains("Haz clic en mí"), "la explicación solo se dice una vez por sesión");
                for (int i = 0; i < 4; i++) { await Task.Delay(330); Foto("4_miku_" + i, i % 2 == 1); }
                Sentado.Decir("Una canción clásica, ¿no? 1, 2, 3...");
                await Task.Delay(2000); Foto("5_miku_hablando");
                await Esperar(() => Sentado.Texto == "", 20000);
                Ok(Sentado.Raro(), "Static Miku se da la vuelta (momento raro)");
                await Task.Delay(90); Foto("6_miku_estatica", true);
                await Task.Delay(1200); Foto("7_miku_espaldas", true);
                Ok(Sentado.DeEspaldas, "sigue de espaldas un rato");
                Ok(await Esperar(() => !Sentado.DeEspaldas, 6000), "y vuelve a mirar de frente");
                Foto("8_miku_vuelve", true);
                // ---- modos ----
                Sentado.Poner("siempre");
                p.Reaparecer();
                await Task.Delay(500);
                Ok(Sentado.Visible, "modo «siempre»: sigue en la barra con el panel abierto");
                Sentado.Poner("escondido");
                Ok(!Sentado.Visible, "modo «cuando escondo el panel»: con el panel abierto se va");
                p.AplicarSkin("c00lgui");
                await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado && !p.IntroActiva, 20000);
                p.Esconder(); await Task.Delay(800);
                Ok(!Sentado.Visible, "skin sin personaje sentado (c00lgui): no sale");
                p.Reaparecer();
                p.AplicarSkin("SeaDrive");
                await Esperar(() => p.SkinNombre == "SeaDrive" && !p.Ocupado && !p.IntroActiva, 20000);
                Sentado.Poner("nunca");
                p.Esconder(); await Task.Delay(800);
                Ok(!Sentado.Visible, "modo «nunca»: no sale");
                Sentado.Poner("escondido");
                Ok(await Esperar(() => Sentado.Visible, 3000), "lo vuelves a poner y sale");
                // modo seguro: al darse la vuelta no hay estática
                p.Reaparecer(); p.AplicarSkin("Static Miku");
                await Esperar(() => p.SkinNombre == "Static Miku" && !p.Ocupado && !p.IntroActiva, 20000);
                p.Esconder(); await Esperar(() => Sentado.Visible, 3000);
                App.Aj.Epilepsia = true;
                Sentado.Raro(); await Task.Delay(90); Foto("9_miku_sin_estatica_modo_seguro", true);
                App.Aj.Epilepsia = false;
                await Esperar(() => !Sentado.DeEspaldas, 6000);
                // ---- acariciar y "¡Haz algo!" (clic derecho) ----
                await Esperar(() => Sentado.Texto == "", 20000);
                Sentado.Acariciar();
                Ok(Sentado.Acariciando && Sentado.Texto != "", "acariciar: corazones y dice algo: " + Sentado.Texto);
                await Task.Delay(200); Foto("10_miku_caricia_encoge");
                await Task.Delay(500); Foto("11_miku_caricia_corazones");
                Ok(await Esperar(() => !Sentado.Acariciando, 3000), "los corazones se van solos");
                await Esperar(() => Sentado.Texto == "", 20000);
                bool salto = false, raroHecho = false;
                for (int i = 0; i < 12 && !(salto && raroHecho); i++)
                {
                    Sentado.HazAlgo();
                    if (Sentado.Saltando) { if (!salto) { await Task.Delay(260); Foto("12_miku_salto"); } salto = true; }
                    if (Sentado.DeEspaldas) raroHecho = true;
                    await Esperar(() => !Sentado.Saltando && !Sentado.DeEspaldas, 6000);
                    await Esperar(() => Sentado.Texto == "", 20000);
                }
                Ok(salto, "«¡Haz algo!» a veces salta y dice una frase");
                Ok(raroHecho, "«¡Haz algo!» a veces hace su momento raro");
                Sentado.PonerJuegos(false); Ok(!App.Aj.SentadoJuegos, "ajuste «encima de juegos» se quita");
                Sentado.PonerJuegos(true); Ok(App.Aj.SentadoJuegos, "y se vuelve a poner");
                p.Reaparecer(); p.AplicarSkin("SeaDrive");
                await Esperar(() => p.SkinNombre == "SeaDrive" && !p.Ocupado && !p.IntroActiva, 20000);
                p.Esconder(); await Esperar(() => Sentado.Visible, 3000);
                await Esperar(() => Sentado.Texto == "", 20000);
                Sentado.Acariciar();
                Ok(Sentado.Texto != "", "SeaDrive también: " + Sentado.Texto);
                await Task.Delay(650); Foto("13_seadrive_caricia");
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
