// Prueba de "Mis navegadores": con navegadores de mentira (EXE_NAV_DIR) lee sus perfiles del "Local State" (JSON sin cifrar),
// los enseña en la ventana y al pulsar un perfil "abriría" el navegador real con --profile-directory (EXE_NAV_PRUEBA no abre nada,
// solo apunta Navegadores.UltimoLanzado). Fuera de la pantalla y sin sonido. Capturas en %TEMP%\exe_pruebas\navegadores\.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaNavegadores
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "navegadores");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }
        static void Foto(Control f, string n)
        {
            using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png"), ImageFormat.Png); }
        }
        static IEnumerable<Button> Botones() => Navegadores.Ventana.Controls.OfType<System.Windows.Forms.Panel>()
            .SelectMany(pa => pa.Controls.OfType<Button>());

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                // ---- detección sin ventana ----
                var navs = Navegadores.Detectar();
                L("navegadores de mentira detectados: " + string.Join(", ", navs.Select(n => n.Nombre + "(" + n.Perfiles.Count + ")")));
                Ok(navs.Count == 3, "detecta los 3 navegadores de mentira (Brave, Chrome, Firefox): " + navs.Count);
                var brave = navs.FirstOrDefault(n => n.Nombre.Contains("Brave"));
                Ok(brave != null && brave.Perfiles.Count == 2, "Brave tiene 2 perfiles");
                Ok(brave != null && brave.Perfiles[0].Nombre == "Personal" && brave.Perfiles[0].Dir == "Default", "primer perfil = Personal (Default), en orden");
                Ok(brave != null && brave.Perfiles[0].Cuenta == "josepablini@example.com", "lee la cuenta del perfil Personal");
                Ok(brave != null && brave.Perfiles[1].Nombre == "Trabajo" && brave.Perfiles[1].Dir == "Profile 1", "segundo perfil = Trabajo (Profile 1)");
                var chrome = navs.FirstOrDefault(n => n.Nombre.Contains("Chrome"));
                Ok(chrome != null && chrome.Perfiles.Count == 1 && chrome.Perfiles[0].Nombre == "Mi Chrome", "Chrome: 1 perfil «Mi Chrome»");
                var fox = navs.FirstOrDefault(n => n.Nombre.Contains("Firefox"));
                Ok(fox != null && fox.TipoArg == "firefox", "Firefox detectado (tipo de arranque -P)");
                Ok(fox != null && fox.Perfiles.Count == 2, "Firefox: 2 perfiles de profiles.ini: " + fox?.Perfiles.Count);
                Ok(fox != null && fox.Perfiles.Any(p => p.Nombre == "default-release") && fox.Perfiles.Any(p => p.Nombre == "otro-perfil"), "lee los nombres de los perfiles de Firefox");

                // ---- despacho y voz ----
                Ok(Exe.Botones.DeSerie.Any(b => b.Abrir == "c00lgui:navegadores"), "botón Mis navegadores en los de serie");
                Ok(Voz.Ordenes().Any(o => o.Frases.Contains("abre mis navegadores")), "orden de voz «abre mis navegadores»");
                Herramientas.Abrir("navegadores", null);
                var v = Navegadores.Ventana; Ok(v != null, "la ventana se abre");
                v.Location = new Point(-5000, 100);
                await Task.Delay(500);
                Foto(v, "1_lista");
                var bots = Botones().Where(b => b.Text.StartsWith("▶")).ToList();
                L("botones de perfil: " + string.Join(" | ", bots.Select(b => b.Text)));
                Ok(bots.Count == 5, "hay 5 botones de perfil (2 Brave + 1 Chrome + 2 Firefox): " + bots.Count);

                // ---- abrir un perfil (no lanza nada de verdad, EXE_NAV_PRUEBA) ----
                var bTrabajo = bots.FirstOrDefault(b => b.Text.Contains("Trabajo"));
                Ok(bTrabajo != null, "está el botón del perfil Trabajo");
                Navegadores.UltimoLanzado = null;
                bTrabajo?.PerformClick();
                await Task.Delay(300);
                L("lanzado: " + Navegadores.UltimoLanzado);
                Ok(Navegadores.UltimoLanzado != null && Navegadores.UltimoLanzado.Contains("--profile-directory=\"Profile 1\""), "al pulsar Trabajo usa --profile-directory=\"Profile 1\"");
                Foto(v, "2_tras_pulsar");

                var bPersonal = bots.FirstOrDefault(b => b.Text.Contains("Personal"));
                Navegadores.UltimoLanzado = null; bPersonal?.PerformClick(); await Task.Delay(200);
                Ok(Navegadores.UltimoLanzado != null && Navegadores.UltimoLanzado.Contains("--profile-directory=\"Default\""), "al pulsar Personal usa --profile-directory=\"Default\"");

                var bFox = bots.FirstOrDefault(b => b.Text.Contains("default-release"));
                Navegadores.UltimoLanzado = null; bFox?.PerformClick(); await Task.Delay(200);
                L("lanzado firefox: " + Navegadores.UltimoLanzado);
                Ok(Navegadores.UltimoLanzado != null && Navegadores.UltimoLanzado.Contains("-P \"default-release\""), "al pulsar un perfil de Firefox usa -P \"default-release\"");

                // ---- se ve bien con varias skins ----
                foreach (var n in new[] { "c00lgui", "SeaDrive", "Static Miku" })
                {
                    if (!App.Skins.ContainsKey(n)) { L("no está la skin " + n); continue; }
                    if (p.SkinNombre != n) p.AplicarSkin(n);
                    await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000);
                    await Task.Delay(500);
                    v.Refresh();
                    Foto(v, "3_skin_" + n.Replace(" ", "_"));
                }

                // ---- tamaño grande (Ajustes > Tamaño): se reescala sin descolocarse ----
                p.AplicarSkin("c00lgui");
                await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado && !p.IntroActiva, 20000);
                App.Aj.Tamano = 1.5; App.K = (float)(App.DpiBase * 1.5);
                Herramientas.Reescalar();
                await Task.Delay(500);
                v = Navegadores.Ventana; v.Location = new Point(-5000, 100);
                await Task.Delay(300); v.Refresh();
                Ok(v != null && Botones().Count(b => b.Text.StartsWith("▶")) == 5, "a tamaño grande siguen los 5 botones de perfil");
                Foto(v, "4_tamano_grande");
                var bgTrabajo = Botones().FirstOrDefault(b => b.Text.Contains("Trabajo"));
                Navegadores.UltimoLanzado = null; bgTrabajo?.PerformClick(); await Task.Delay(200);
                Ok(Navegadores.UltimoLanzado != null && Navegadores.UltimoLanzado.Contains("Profile 1"), "a tamaño grande el botón sigue abriendo bien");
            }
            catch (Exception ex) { fallos++; L("excepción: " + ex); }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
                p.Close();
                Application.ExitThread();
            }
        }

        static void Falso(string baseDir, string carpeta, string localState)
        {
            var ud = Path.Combine(baseDir, carpeta, "User Data");
            Directory.CreateDirectory(ud);
            File.WriteAllText(Path.Combine(ud, "Local State"), localState, System.Text.Encoding.UTF8);
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
            if (File.Exists(errores)) File.Move(errores, Path.Combine(Path.GetTempPath(), "exe_errores_viejo_" + DateTime.Now.ToString("HHmmss") + ".txt"));

            var navsDir = Path.Combine(Sal, "navs");
            if (Directory.Exists(navsDir)) try { Directory.Delete(navsDir, true); } catch { }
            Directory.CreateDirectory(navsDir);
            Falso(navsDir, "Brave de mentira",
                "{\"profile\":{\"profiles_order\":[\"Default\",\"Profile 1\"],\"info_cache\":{" +
                "\"Profile 1\":{\"name\":\"Trabajo\",\"gaia_name\":\"Cuenta Trabajo\"}," +
                "\"Default\":{\"name\":\"Personal\",\"user_name\":\"josepablini@example.com\"}}}}");
            Falso(navsDir, "Chrome de mentira",
                "{\"profile\":{\"info_cache\":{\"Default\":{\"name\":\"Mi Chrome\",\"user_name\":\"otra@example.com\"}}}}");
            // Firefox de mentira: un profiles.ini con 2 perfiles
            var ffDir = Path.Combine(Sal, "firefox"); Directory.CreateDirectory(ffDir);
            File.WriteAllText(Path.Combine(ffDir, "profiles.ini"),
                "[Profile0]\nName=default-release\nIsRelative=1\nPath=Profiles/aaa.default-release\nDefault=1\n\n[Profile1]\nName=otro-perfil\nIsRelative=1\nPath=Profiles/bbb.otro\n\n[Install0]\nDefault=Profiles/aaa.default-release\n",
                System.Text.Encoding.UTF8);
            Environment.SetEnvironmentVariable("EXE_NAV_FF_INI", Path.Combine(ffDir, "profiles.ini"));
            Environment.SetEnvironmentVariable("EXE_NAV_DIR", navsDir);
            Environment.SetEnvironmentVariable("EXE_NAV_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-navegadores");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");

            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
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
