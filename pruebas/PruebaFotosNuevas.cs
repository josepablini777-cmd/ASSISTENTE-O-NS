// Fotos para las notas del parche (la v9.2 y siguientes). Fuera de la pantalla, con carpetas de mentira: nada del usuario.
//   EXE_FOTOS_PARTE=0/3, 1/3, 2/3 : el panel con cada skin.   n : clips, juegos gratis, torrents, qué gasta, menú y pantalla completa.
//   h : hablar con SeaDrive y c00lgui (necesita la IA: EXE_IA_DIR; respuestas de verdad) y la instalación (demo).
// Uso: bash pruebas/fotos.sh <carpeta nueva>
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
    public static class PruebaFotosNuevas
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_FOTOS_PARTE") ?? "n", Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "fotosn");
        const string Falsa = @"C:\c00lgui_fotos";
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = App.Ahora + ms; while (!c()) { if (App.Ahora > t) return false; await Task.Delay(100); } return true; }
        static readonly ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
        static void Foto(Control f, string n)
        {
            if (f == null || f.IsDisposed) { L("sin foto: " + n); return; }
            using (var b = new Bitmap(f.Width, f.Height)) using (var ps = new EncoderParameters(1))
            { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); ps.Param[0] = new EncoderParameter(Encoder.Quality, 90L); b.Save(Path.Combine(Sal, n + ".jpg"), jpg, ps); }
        }
        static string Limpio(string n) => new string(n.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_').ToArray());
        static async Task Skin(VentanaPanel p, string n) { p.AplicarSkin(n); await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000); await Task.Delay(1500); }

        static async Task Paneles(VentanaPanel p)
        {
            var q = Parte.Split('/').Select(int.Parse).ToArray(); int i = 0;
            foreach (var n in App.OrdenSkins.Where(n => !App.Archivadas.Contains(n))) if (i++ % q[1] == q[0]) { await Skin(p, n); Foto(p, "panel_" + Limpio(n)); }
        }
        static async Task Nuevas(VentanaPanel p)
        {
            Clips.Mostrar(); JuegosGratis.Mostrar(); Torrent.Mostrar(); VentanaAjustes.Mostrar("gasta");
            await JuegosGratis.Mirar(); await Task.Delay(9000);
            foreach (var s in new[] { "c00lgui", "SeaDrive", "Static Miku" })
            {
                await Skin(p, s); App.Aj.ClipActivo = true;
                Clips.Ventana?.Close(); Clips.Mostrar(); await Task.Delay(1500); Foto(Clips.Ventana, "ventana_clips_" + Limpio(s)); App.Aj.ClipActivo = false;
                Foto(JuegosGratis.Ventana, "ventana_juegos_" + Limpio(s));
                VentanaAjustes.VAj?.Close(); VentanaAjustes.Mostrar("gasta"); await Task.Delay(4500); Foto(VentanaAjustes.VAj, "ventana_gasta_" + Limpio(s));
                // la lista es inventada: se pone, se pinta y se quita sin soltar el hilo (el motor no llega a verla)
                var d = Path.Combine(Falsa, "Torrents"); long G = 1L << 30, M = 1L << 20; var antes = TorrentLista.Fichas;
                TorrentLista.Fichas = new List<FichaTor>
                {
                    new FichaTor { Hash = new string('a', 40), Nombre = "ubuntu-26.04-desktop-amd64.iso", Dir = d, Estado = "bajando", Total = 6 * G, Quiere = 6 * G, Hecho = (long)(3.9 * G), Vel = 21 * M, Media = 21 * M, Semillas = 214, Conexiones = 48, Archivos = 1, Gid = "1" },
                    new FichaTor { Hash = new string('b', 40), Nombre = "Big Buck Bunny", Dir = d, Estado = "pausa", Total = 276 * M, Quiere = 263 * M, Hecho = 120 * M, Archivos = 3, Sel = new List<int> { 1, 2 } },
                    new FichaTor { Hash = new string('c', 40), Nombre = "Sintel", Dir = d, Estado = "hecho", Total = 129 * M, Quiere = 129 * M, Hecho = 129 * M, Archivos = 11, Fecha = DateTime.Now.Ticks },
                };
                foreach (var v in new[] { 9, 14, 18, 17, 20, 19, 22, 21, 20, 21, 23, 21 }) TorrentLista.Fichas[0].Historia.Add(v * M);
                Torrent.Elegir(new string('a', 40)); Torrent.Refrescar(); Foto(Torrent.Ventana, "ventana_torrents_" + Limpio(s)); TorrentLista.Fichas = antes; Torrent.Refrescar();
            }
            await Skin(p, "c00lgui"); p.Controls.OfType<Button>().First(b => b.Text == "Skins").PerformClick(); await Task.Delay(500); Foto(p, "menu_skins"); p.Controls.OfType<Button>().First(b => b.Text == "Skins").PerformClick();
            foreach (var s in new[] { "Static Miku", "SeaDrive", "Angela" })
            {
                await Skin(p, s); Grande.Abrir(); await Task.Delay(4000); Foto(Grande.Ventana, "grande_" + Limpio(s));
                if (s == "SeaDrive")
                    foreach (var t in new[] { "SKINS", "CAMBIAR COSAS" })
                    {
                        var z = Grande.Ventana.Mapa().First(x => x.que == t).r; var m = new MouseEventArgs(MouseButtons.Left, 1, z.X + z.Width / 2, z.Y + z.Height / 2, 0);
                        foreach (var ev in new[] { "OnMouseDown", "OnMouseUp" }) typeof(VentanaGrande).GetMethod(ev, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(Grande.Ventana, new object[] { m });
                        await Task.Delay(900); Foto(Grande.Ventana, "grande_" + Limpio(t));
                    }
                Grande.Cerrar(); await Task.Delay(500);
            }
        }

        // m = lo de la v9.4 que no sale en otras pruebas: Vault, version OG, menu de skins, buscador y Ajustes (Panel, Discord)
        static async Task Panel94(VentanaPanel p)
        {
            await Skin(p, "c00lgui"); var sk = p.Controls.OfType<Button>().First(b => b.Text == "Skins"); sk.PerformClick(); await Task.Delay(600); Foto(p, "menu_skins"); sk.PerformClick(); await Task.Delay(400);
            foreach (var s in new[] { "c00lgui", "SeaDrive" })
            {
                await Skin(p, s); VentanaAjustes.VAr?.Close(); VentanaAjustes.MostrarVault(); VentanaAjustes.VAr.Left = -5000; VentanaAjustes.VaultElegir("Kalo"); await Task.Delay(900); Foto(VentanaAjustes.VAr, "ventana_vault_" + Limpio(s)); VentanaAjustes.VAr.Close();
                foreach (var a in new[] { "panel", "discord" }) { VentanaAjustes.VAj?.Close(); VentanaAjustes.Mostrar(a); VentanaAjustes.VAj.Left = -5000; await Task.Delay(700); Foto(VentanaAjustes.VAj, "ajustes_" + a + "_" + Limpio(s)); }
                VentanaAjustes.VAj.Close();
            }
            App.Aj.PanelAspecto = "og"; foreach (var s in new[] { "c00lgui", "SeaDrive", "Static Miku" }) { await Skin(p, "Tetra"); await Skin(p, s); Foto(p, "og_" + Limpio(s)); }
            App.Aj.PanelAspecto = "nuevo";
        }

        static async Task Charlas(VentanaPanel p)
        {
            async Task Abre() { Herramientas.Abrir("hablar", null); Hablar.Ventana.Location = new Point(-5000, 50); await Task.Delay(500); }
            async Task Di(string t) { Hablar.Texto.Text = t; Hablar.Enviar(); await Esperar(() => !Cerebro.Pensando, 30000); await Task.Delay(300); L("> " + t + "\n    " + Cerebro.Charla(Hablar.Skin).Last().Texto); }
            await Skin(p, "SeaDrive"); await Abre(); await Esperar(() => Cerebro.Listo, 60000); await Di("no sé qué cenar"); await Di("mándame un meme"); Hablar.HowTo.Ir(0); Foto(Hablar.Ventana, "hablar_seadrive"); Hablar.HowTo.AlFinal(); Foto(Hablar.Ventana, "hablar_seadrive_2"); Hablar.Nuevo(); await Di("haz algo guay"); await Task.Delay(700); Foto(Hablar.Ventana, "hablar_seadrive_guay");
            await Skin(p, "c00lgui"); await Esperar(() => Hablar.Terminal != null, 5000); Hablar.Ventana.Location = new Point(-5000, 50); await Di("he perdido 8 partidas seguidas"); await Di("no sé qué cenar"); await Di("eres coolkid?"); Foto(Hablar.Ventana, "hablar_c00lgui"); await Di("haz algo guay"); await Task.Delay(700); Foto(Hablar.Ventana, "hablar_c00lgui_guay"); await Task.Delay(6000);
            Hablar.Texto.Text = "demo instalar"; Hablar.Enviar(); await Esperar(() => Hablar.Elegir != null, 5000); Hablar.Ventana.Location = new Point(-5000, 50); await Task.Delay(900); Foto(Hablar.Ventana, "hablar_elegir"); foreach (var s in new[] { "c00lgui", "SeaDrive" }) { Hablar.Elegir?.Pulsar("ELEGIR OTRA VEZ"); await Task.Delay(400); Hablar.Elegir?.Pulsar(s); await Task.Delay(7000); Foto(Hablar.Ventana, "hablar_instalar_" + Limpio(s)); }
        }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) Directory.Delete(Sal, true); Directory.CreateDirectory(Sal); var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            foreach (var (k, v) in new[] { ("EXE_UNICO", "EXE-fotosn-" + Parte.Replace("/", "")), ("EXE_USUARIO", "jugador"), ("EXE_VOZ_PRUEBA", "1"), ("EXE_SENTADO_PRUEBA", "1"), ("EXE_GRANDE_PRUEBA", "1920x1080"), ("EXE_CLIP_DIR", Path.Combine(Falsa, "Clips c00lgui")), ("EXE_JUE_DIR", Path.Combine(Sal, "jue")), ("EXE_TOR_DATOS", Path.Combine(Sal, "tor")), ("EXE_YT_DIR", Path.Combine(Sal, "yt")), ("EXE_YT_PRUEBA", "1"), ("EXE_YT_MUDO", "1"), ("EXE_HAB_DIR", Path.Combine(Sal, "nombre")) }) Environment.SetEnvironmentVariable(k, v);
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; App.Aj.TorCarpeta = Path.Combine(Falsa, "Torrents"); App.Aj.Tamano = 1.2; App.K = (float)(App.DpiBase * 1.2);
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var reloj = new Timer { Interval = 300 };
            reloj.Tick += async (s, e) =>
            {
                var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; }
                if (ya || p.Ocupado || p.IntroActiva) return; ya = true; reloj.Stop();
                try { if (Parte == "n") await Nuevas(p); else if (Parte == "m") await Panel94(p); else if (Parte == "h") await Charlas(p); else await Paneles(p); } catch (Exception ex) { L("excepción: " + ex); }
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos"); L("FIN"); Grande.Cerrar(); p.Close(); Application.ExitThread();
            };
            p.Shown += (s, e) => reloj.Start(); Application.Run(p); Bandeja.Quitar();
        }
    }
}
