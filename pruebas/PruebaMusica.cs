// Prueba del reproductor de música FUERA de la pantalla (X = -5000) y con el volumen a 0:
// carga una carpeta de tonos de prueba (%TEMP%\exe_pruebas\musica), toca, salta, pasa de canción, espera al análisis,
// prueba el fundido y el AUTOMIX, BUSCAR y las carpetas, y saca capturas %TEMP%\exe_pruebas\musica_*.png.
// Guarda y devuelve skin.txt, ajustes.txt, botones.txt y musica.cache.
// Compilar:  compilar.ps1 -Salida pruebas\bin\PruebaMusica.exe -Extra pruebas\PruebaMusica.cs -Main Exe.Pruebas.PruebaMusica
// Lanzar con EXE_MOTOR=C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas (para el ffmpeg del análisis).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaMusica
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas");
        static readonly string Dir = Path.Combine(Sal, "musica");
        static readonly List<string> log = new List<string>();
        static void P(string t) { log.Add($"{DateTime.Now:HH:mm:ss.fff} {t}"); try { File.WriteAllLines(Path.Combine(Sal, "musica_log.txt"), log); } catch { } }
        static void Foto(string n)
        {
            var v = Musica.Ventana; if (v == null) { P("sin ventana para " + n); return; }
            using (var b = new Bitmap(v.Width, v.Height)) { v.DrawToBitmap(b, new Rectangle(0, 0, v.Width, v.Height)); b.Save(Path.Combine(Sal, $"musica_{n}.png")); }
            P("captura musica_" + n + ".png");
        }
        static string Estado() => $"sonando={Musica.Sonando} actual='{Musica.Actual?.Titulo}' artista='{Musica.Actual?.Artista}' pos={Musica.Posicion:0.00}/{Musica.Dur:0.00} vol={(Musica.mp != null ? Musica.mp.Volume : -1):0.000} fundiendo={Musica.Fundiendo} cola={Musica.Pos + 1}/{Musica.Orden?.Count}";

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal, "musica_*")) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var copias = new Dictionary<string, byte[]>();
            foreach (var n in new[] { "skin.txt", "ajustes.txt", "botones.txt", "musica.cache" }) { var r = Path.Combine(App.Raiz, n); copias[r] = File.Exists(r) ? File.ReadAllBytes(r) : null; }
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false;
                App.Aj.MusCarpeta = Dir; App.Aj.MusUltCarpeta = ""; App.Aj.MusVolumen = 0;   // ¡sin sonido!
                App.Aj.MusFundido = 6; App.Aj.MusAleatorio = false; App.Aj.MusRepetir = "todas"; App.Aj.MusIgualar = true;
                P("motor ffmpeg: " + Motor.Ff);
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int paso = 0, espera = 0, t0 = App.Ahora, limite = 0;
                var reloj = new Timer { Interval = 100 };
                Action fuera = () => { if (Musica.Ventana != null) Musica.Ventana.Location = new Point(-5000, 700); };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100); fuera();
                        if (App.Aj.MusVolumen != 0) { App.Aj.MusVolumen = 0; P("AVISO: volumen distinto de 0, puesto a 0"); }
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1200 || ahora < espera) return;
                        switch (paso)
                        {
                            case 0:
                                Musica.Mostrar(); fuera();
                                P($"ventana en {Musica.Ventana.Location} tamaño {Musica.Ventana.Size}");
                                P($"biblioteca: {Musica.Todas.Count} canciones, raíz={Musica.Raiz}, sel={Musica.Sel}");
                                foreach (var c in Musica.Carpetas) P($"  carpeta niv{c.Nivel} '{c.Nombre}' N={c.N}");
                                foreach (var c in Musica.Todas) P($"  canción '{c.Titulo}' artista='{c.Artista}' rel='{c.Rel}'");
                                P($"vista={Musica.Vista.Count}  portada ID3 de Tema A: {(Musica.LeerPortada(Musica.Todas.First(x => x.Titulo == "Tema A").Ruta) != null ? "sí" : "NO")}");
                                Foto("1_biblioteca"); paso = 1; espera = ahora + 300; break;
                            case 1:
                                Musica.PlayPausa(); P("PLAY (carpeta entera)"); paso = 2; espera = ahora + 2500; break;
                            case 2:
                                P(Estado()); Foto("2_sonando");
                                Musica.Saltar(Musica.Dur / 2); P($"salto a {Musica.Dur / 2:0.0}"); paso = 3; espera = ahora + 1000; break;
                            case 3:
                                P("tras el salto: " + Estado());
                                Musica.Siguiente(false); P("SIGUIENTE"); paso = 4; espera = ahora + 2000; break;
                            case 4:
                                P("tras siguiente: " + Estado()); Foto("3_siguiente");
                                paso = 5; limite = ahora + 60000; break;
                            case 5:
                                if (Musica.AnaPendientes > 0 && ahora < limite) return;
                                P($"análisis terminado (pendientes={Musica.AnaPendientes}) en {(ahora - t0) / 1000.0:0.0} s");
                                foreach (var c in Musica.Todas)
                                {
                                    var i = Musica.Info(c);
                                    P(i == null ? $"  '{c.Titulo}': sin datos" : $"  '{c.Titulo}': ok={i.Ok} lufs={i.Lufs:0.0} ini={i.Ini:0.00} fin={i.Fin:0.00} dur={i.Dur:0.0} bpm={i.Bpm:0.00} conf={i.Conf:0.00} gIni={i.GIni:0.000} gFin={i.GFin:0.000}");
                                }
                                var cache = Path.Combine(App.Raiz, "musica.cache");
                                P($"musica.cache: {(File.Exists(cache) ? File.ReadAllLines(cache).Length + " líneas" : "NO existe")}");
                                // fundido: Tema A -> Tema B
                                Musica.TocarLista(Musica.Vista, Musica.Vista.FindIndex(x => x.Titulo == "Tema A"));
                                paso = 6; espera = ahora + 1500; break;
                            case 6:
                                P("Tema A: " + Estado());
                                Musica.Saltar(Musica.Dur - 8.5); P("salto a 8.5 s del final con FUNDIDO 6 s");
                                paso = 7; espera = ahora + 3500; break;
                            case 7:
                                P("durante el fundido: " + Estado() + $" volSale={(Musica.mpSale != null ? Musica.mpSale.Volume : -1):0.000}");
                                Foto("4_fundido"); paso = 8; espera = ahora + 6000; break;
                            case 8:
                                P("tras el fundido: " + Estado());
                                // AUTOMIX: Tema B (124) -> En Vivo #1 (128)
                                App.Aj.MusFundido = -1;
                                Musica.Saltar(13); P("AUTOMIX activado, salto al segundo 13 de Tema B");
                                paso = 9; limite = ahora + 25000; break;
                            case 9:
                                if (Musica.Mix == null && ahora < limite) return;
                                P($"mezcla lanzada: plan={Musica.Plan?.Modo} " + Estado());
                                paso = 10; espera = ahora + 3000; break;
                            case 10:
                                var mx = Musica.Mix;
                                P($"AUTOMIX: plan modo={mx?.Plan?.Modo} S={mx?.Plan?.S:0.00} rate={mx?.Plan?.Rate:0.0000} golpes={mx?.Plan?.Golpes} errores(ms)=[{(mx != null ? string.Join(",", mx.Errores) : "")}] correcciones={mx?.Corr}");
                                P("tras la mezcla: " + Estado());
                                Foto("5_automix");
                                App.Aj.MusFundido = 6;
                                // BUSCAR y carpetas
                                Musica.buscar.Text = "lento"; P($"BUSCAR 'lento' -> {Musica.Vista.Count} canciones");
                                Musica.buscar.Text = "";
                                int iRock = Musica.Carpetas.FindIndex(c => c.Nombre == "Rock");
                                Musica.carps.SelectedIndex = iRock; P($"carpeta Rock -> {Musica.Vista.Count} canciones, MusUltCarpeta='{App.Aj.MusUltCarpeta}'");
                                Musica.Aleatorio(); P($"ALEATORIO={App.Aj.MusAleatorio} orden=[{string.Join(",", Musica.Orden)}] pos={Musica.Pos}");
                                Musica.Aleatorio();
                                Musica.Repetir(); P($"REPETIR -> {App.Aj.MusRepetir}"); Musica.Repetir(); Musica.Repetir(); P($"REPETIR (vuelta) -> {App.Aj.MusRepetir}");
                                Musica.Fundido(); P($"FUNDIDO -> {App.Aj.MusFundido}"); App.Aj.MusFundido = 6;
                                Foto("6_carpeta_rock");
                                Musica.Anterior(); P("ANTERIOR (más de 3 s: vuelve al principio): " + Estado());
                                paso = 11; espera = ahora + 800; break;
                            case 11:
                                Musica.PlayPausa(); P("PAUSA: " + Estado());
                                Foto("7_pausa");
                                paso = 12; espera = ahora + 500; break;
                            case 12:
                                P("error del tick: '" + Musica.Error + "'");
                                reloj.Stop(); p.Close();
                                P($"tras cerrar el panel: ventana={(Musica.Ventana == null ? "cerrada" : "VIVA")} sonando={Musica.Sonando}");
                                break;
                        }
                    }
                    catch (Exception ex) { P("ERROR prueba: " + ex); reloj.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { P("ERROR fatal: " + ex); }
            finally
            {
                foreach (var kv in copias)
                {
                    try { if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); } catch (Exception ex) { P("no se pudo devolver " + kv.Key + ": " + ex.Message); }
                }
                P(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "errores internos: 0");
                P("FIN");
            }
        }
    }
}
