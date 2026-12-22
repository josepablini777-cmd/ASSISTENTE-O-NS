// Prueba: herramientas abiertas antes y después de cambiar el tamaño (Ajustes > Tamaño), FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaTamanoHerr.exe -Extra pruebas\PruebaTamanoHerr.cs -Main Exe.Pruebas.PruebaTamanoHerr
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaTamanoHerr
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "tamano_herr");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Foto(Form f, string n)
        {
            if (f == null || f.IsDisposed) { L(n + ": sin ventana"); return; }
            f.Location = new Point(-5000, 600);
            using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(Sal, n + ".png")); }
            L($"{n}: {f.Width}x{f.Height}");
        }
        static Form Ventana(int i) => i == 0 ? Descargador.vDsc : i == 1 ? Musica.Ventana : i == 2 ? Taller.Ventana : Editor.V;
        static void Abrir(int i) { if (i == 0) Descargador.Mostrar(); else if (i == 1) Musica.Mostrar(); else if (i == 2) Taller.Mostrar(); else Editor.Mostrar(); }
        static readonly string[] Nombres = { "descargador", "musica", "taller", "editor" };

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Tamano = 1.2; App.K = (float)(App.DpiBase * 1.2);
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int paso = 0, t0 = Environment.TickCount;
                var reloj = new Timer { Interval = 700 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (p.Ocupado) return;
                        // 0: abrir las 4 a 1.2; 1: fotos y esconder; 2: cambiar a 1.5; 3: abrir otra vez; 4: fotos; 5: cambiar a 1.0 y abrir; 6: fotos; fin
                        if (paso == 0) for (int i = 0; i < 4; i++) Abrir(i);
                        else if (paso == 1) for (int i = 0; i < 4; i++) { Foto(Ventana(i), Nombres[i] + "_a_1.2"); if (i % 2 == 1) Ventana(i)?.Hide(); }
                        else if (paso == 2) { App.Aj.Tamano = 1.5; App.K = (float)(App.DpiBase * 1.5); p.Construir(); Herramientas.Reescalar(); for (int i = 0; i < 4; i++) L($"  tras reescalar {Nombres[i]}: visible={Ventana(i)?.Visible} {Ventana(i)?.Width}x{Ventana(i)?.Height}"); }
                        else if (paso == 3) for (int i = 0; i < 4; i++) Abrir(i);
                        else if (paso == 4) for (int i = 0; i < 4; i++) { Foto(Ventana(i), Nombres[i] + "_b_1.5"); Ventana(i)?.Hide(); }
                        else if (paso == 5) { App.Aj.Tamano = 1.0; App.K = (float)(App.DpiBase * 1.0); p.Construir(); Herramientas.Reescalar(); for (int i = 0; i < 4; i++) Abrir(i); }
                        else if (paso == 6) for (int i = 0; i < 4; i++) Foto(Ventana(i), Nombres[i] + "_c_1.0");
                        else if (paso == 7) { VentanaAjustes.Mostrar(); var cb = VentanaAjustes.VAj.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Opciones>()).First(c => (string)c.Tag == "Tamano"); L("ajustes antes: " + VentanaAjustes.VAj.Width + "x" + VentanaAjustes.VAj.Height); cb.Elegido = 2; }
                        else if (paso == 8) { var a = VentanaAjustes.VAj; L("ajustes después: " + (a == null ? "null" : a.Width + "x" + a.Height + " visible=" + a.Visible)); if (a != null) Foto(a, "ajustes_1.5"); }
                        else { L(File.Exists(errores) ? "ERRORES:\n" + File.ReadAllText(errores) : "0 errores internos"); reloj.Stop(); Herramientas.CerrarTodo(); p.Close(); return; }
                        paso++;
                    }
                    catch (Exception ex) { L("EXC paso " + paso + ": " + ex.Message); paso++; }
                };
                reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("EXCEPCIÓN: " + ex); }
            finally
            {
                if (skG != null) File.WriteAllBytes(skT, skG); else if (File.Exists(skT)) File.Delete(skT);
                if (ajG != null) File.WriteAllBytes(ajT, ajG); else if (File.Exists(ajT)) File.Delete(ajT);
            }
        }
    }
}
