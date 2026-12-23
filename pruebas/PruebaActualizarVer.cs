// «Actualizar» por fuera: textos, comparar versiones, la ventana en varias skins (fotos en %TEMP%\exe_pruebas\actualizar) y la versión publicada DE VERDAD en GitHub:
// que se entiende, que su huella es la del .zip (EXE_ACT_ZIP, si lo hay) y que se descomprime y se ve qué cambiaría, sin cambiar nada. Compilar con -Version 9.1.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe.Pruebas
{
    public static class PruebaActualizarVer
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "actualizar"), Err = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); static int fallos;
        static void L(string t) => File.AppendAllText(Path.Combine(Sal, "resultado.txt"), t + "\r\n"); static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c() && Environment.TickCount < t) await Task.Delay(40); }
        static void Foto(Form f, string n) { f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                Ok(Actualizar.Comparar("9.10", "9.9") > 0 && Actualizar.Comparar("9.3", "9.3.0") == 0 && Actualizar.Comparar("9.2.1", "9.3") < 0 && Actualizar.Comparar("10.0", "9.99") > 0, "9.10 es más nueva que 9.9");
                try { Actualizar.Leer("{\"message\":\"Not Found\"}"); Ok(false, "respuesta rara"); } catch (Exception ex) { Ok(true, "respuesta rara: " + ex.Message); }
                var falsa = Actualizar.Leer("{\"tag_name\":\"v9.9\",\"assets\":[{\"name\":\"c00lgui-v9.9.zip\",\"size\":5,\"digest\":\"sha256:" + new string('a', 64) + "\",\"browser_download_url\":\"https://otra.web/c00lgui-v9.9.zip\"}]}"); Ok(falsa.Zip == "", "un .zip de otra web no vale");
                Ok(Actualizar.Avisar() == null, "sin nueva, no avisa"); await Actualizar.Mirar(); var u = Actualizar.Ultima; Ok(u != null && Actualizar.HayNueva && u.Zip != "" && u.Tam > 100 << 20, "la publicada de verdad: " + u?.Num + " " + u?.Tam + " " + Actualizar.Error); File.WriteAllText(Path.Combine(Sal, "notas.txt"), u.Notas);
                foreach (var (s, k) in new[] { ("SeaDrive", 1.0), ("Static Miku", 1.2), ("Kalo", 1.8), ("c00lgui", 1.2) })
                {
                    Actualizar.Ventana?.Dispose(); App.K = (float)k; p.AplicarSkin(s); await Esperar(() => p.SkinNombre == s && !p.Ocupado && !p.IntroActiva, 9000); Herramientas.Abrir("actualizar", null); Actualizar.Ventana.Location = new Point(-5000, 50); await Task.Delay(400); Foto(Actualizar.Ventana, "nueva_" + s); var bs = Actualizar.Ventana.Controls.OfType<Button>().Where(b => b.Visible).Select(b => b.Text).ToList(); Ok(!bs.Any(b => b.StartsWith("VOLVER")) && bs.Any(b => b.StartsWith("ACTUALIZAR (")) && bs.Contains("LUEGO"), s + ": " + string.Join(" | ", bs));
                    if (s == "Kalo") { var v = Actualizar.Ultima; Actualizar.Ultima = new Actualizar.Info { Num = "9.1", Notas = v.Notas }; Actualizar.Ventana.Dispose(); Herramientas.Abrir("actualizar", null); await Task.Delay(400); Foto(Actualizar.Ventana, "al_dia"); Actualizar.Ultima = v; }
                    if (s == "c00lgui") { VentanaAjustes.Mostrar("ayuda"); await Task.Delay(400); VentanaAjustes.VAj.Location = new Point(-5000, 50); Foto(VentanaAjustes.VAj, "ajustes"); }
                }
                var zip = Environment.GetEnvironmentVariable("EXE_ACT_ZIP"); if (File.Exists(zip))
                {
                    using (var h = SHA256.Create()) using (var f = File.OpenRead(zip)) Ok(string.Concat(h.ComputeHash(f).Select(x => x.ToString("x2"))) == u.Sha, "la huella de GitHub es la del .zip");
                    int t = Environment.TickCount; int n = await Task.Run(() => Cambiazo.Preparar(zip, u.Num, CancellationToken.None)); Ok(n > 0 && Cambiazo.Preparada == u.Num, $"se descomprime y se mira qué cambia en {(Environment.TickCount - t) / 1000.0:0.0} s: {n} archivos"); L(string.Join(", ", Cambiazo.Leer().Lista.Take(25).Select(x => (x.nuevo ? "+" : "") + x.rel)));
                }
            }
            catch (Exception ex) { Ok(false, ex.ToString()); }
            L($"FIN: {fallos} fallos, errores internos: {(File.Exists(Err) ? File.ReadAllText(Err) : "0")}"); Herramientas.CerrarTodo(); Bandeja.Quitar(); Application.Exit();
        }
        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; App.Aj.Posicion = false; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var t = new Timer { Interval = 200 };
            t.Tick += (s, e) => { var c = p.Controls.OfType<Control>().SelectMany(x => new[] { x }.Concat(x.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (c != null) { c.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; t.Stop(); _ = Pasos(p); }; p.Shown += (s, e) => t.Start(); Application.Run(p);
        }
    }
}
