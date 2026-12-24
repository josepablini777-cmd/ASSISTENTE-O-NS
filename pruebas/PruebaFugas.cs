// ¿Se queda algo sin soltar? EXE_FUGAS = s (3 vueltas por las skins), v (rehacer las ventanas 16 veces), j (abrir y cerrar Ajustes 20 veces).
// Lo que importa es lo que sube de una vuelta a la siguiente: la primera siempre sube. Windows cierra un programa con 10.000 objetos GDI.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Windows.Forms;
namespace Exe.Pruebas
{
    static class PruebaFugas
    {
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr h, int q);
        static void Mide(string n)
        {
            for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); Application.DoEvents(); }
            using (var p = Process.GetCurrentProcess()) Console.WriteLine($"{n,-14} dibujo {GetGuiResources(p.Handle, 0),5}  ventanas {GetGuiResources(p.Handle, 1),5}  abiertos {p.HandleCount,5}  hilos {p.Threads.Count,3}  memoria {p.PrivateMemorySize64 >> 20,4} MB  propia {GC.GetTotalMemory(false) >> 20,3} MB");
        }
        [STAThread]
        static void Main()
        {
            string D(string n) { var r = Path.Combine(Path.GetTempPath(), "exe_pruebas", "fugas", n); Directory.CreateDirectory(r); return r; }
            foreach (var (k, v) in new[] { ("EXE_UNICO", "fugas"), ("EXE_VOZ_PRUEBA", "1"), ("EXE_YT_PRUEBA", "1"), ("EXE_FONDO_PRUEBA", "1"), ("EXE_NAV_PRUEBA", "1"), ("EXE_TRA_PRUEBA", "1"), ("EXE_LET_DIR", D("let")), ("EXE_ARR_REG", @"Software\EXE-prueba-fugas"), ("EXE_ARR_DIR", D("arr")),
                ("EXE_WIN_REG", @"Software\EXE-prueba-fugas"), ("EXE_WIN_DIR", D("win")), ("EXE_CLIP_DIR", D("clip")), ("EXE_TOR_DATOS", D("tor")), ("EXE_IA_DIR", D("ia")), ("EXE_HAB_DIR", D("hab")), ("EXE_TRA_DIR", D("tra")), ("EXE_EDI_PRUEBA", "1"), ("EXE_EDI_DIR", D("edi")) }) Environment.SetEnvironmentVariable(k, v);
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Posicion = false; App.Aj.Intros = false; VentanaPanel.Arrancar = pi => { };
            var modo = Environment.GetEnvironmentVariable("EXE_FUGAS") ?? "s"; var skins = App.OrdenSkins.Where(x => !App.Archivadas.Contains(x)).ToList();
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            int n = 0, vuelta = 0, espera = 0; var r = new Timer { Interval = 40 };
            void Fuera() { foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f.Visible && f.Left > -3000) f.Location = new Point(-5000, 100); }
            r.Tick += (s, e) =>
            {
                try
                {
                    Fuera(); if (p.AvisoAbierto) { p.CerrarAviso(); return; } if (App.Ahora < espera || p.Ocupado) return;
                    if (modo == "s")
                    {
                        if (n == skins.Count) { n = 0; Mide("vuelta " + ++vuelta); if (vuelta == 4) { r.Stop(); p.Close(); } return; }
                        p.AplicarSkin(skins[n++]); espera = App.Ahora + 120; return;
                    }
                    if (modo == "v")
                    {
                        if (n == 0)
                        {
                            foreach (var (q, a) in new (string, Action)[] { ("descargador", Descargador.Mostrar), ("musica", Musica.Mostrar), ("taller", () => Taller.Mostrar()), ("editor", () => Editor.Mostrar()), ("fondo", Fondo.Mostrar), ("escaner", Escaner.Mostrar), ("voz", VozVentana.Mostrar), ("navegadores", Navegadores.Mostrar), ("clips", Clips.Mostrar),
                                ("letra", Letra.Mostrar), ("arranque", Arranques.Mostrar), ("atexto", () => ATexto.Mostrar()), ("foto", () => FotoLimpia.Mostrar()), ("clave", Filtrada.Mostrar), ("limpio", WindowsLimpio.Mostrar), ("traductor", Traductor.Mostrar), ("hablar", Hablar.Mostrar) })
                                try { a(); Fuera(); } catch (Exception ex) { Console.WriteLine("no abre " + q + ": " + ex.Message); }
                            Console.WriteLine("ventanas abiertas: " + Application.OpenForms.Count);
                        }
                        n++; App.Aj.Tamano = n % 2 == 0 ? 1.0 : 1.2; App.K = (float)(App.DpiBase * App.Aj.Tamano); p.Construir(); Herramientas.Reescalar(); Fuera(); espera = App.Ahora + 500;
                        if (n % 4 == 0) Mide("rehechas " + n); if (n == 16) { r.Stop(); p.Close(); } return;
                    }
                    r.Stop(); n++; VentanaAjustes.Mostrar(); Fuera(); foreach (var q in new[] { "panel", "personaje", "sonido", "barra", "voz", "luces", "discord", "abrir", "descargas", "gasta", "ayuda" }) { try { VentanaAjustes.Mostrar(q); } catch { } Application.DoEvents(); Fuera(); }
                    VentanaAjustes.MostrarVault(); Application.DoEvents(); Fuera(); foreach (var f in Application.OpenForms.Cast<Form>().Where(f => f != p).ToList()) f.Close(); espera = App.Ahora + 150;
                    if (n % 5 == 0) Mide("ajustes " + n); if (n == 20) p.Close(); else r.Start();
                }
                catch (Exception ex) { Console.WriteLine("FALLA " + ex); r.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => r.Start(); Application.Run(p);
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\EXE-prueba-fugas", false);
            var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); Console.WriteLine("errores internos: " + (File.Exists(er) ? File.ReadAllText(er) : "0"));
        }
    }
}
