// Ajustes y Descargas abiertos mientras se cambia de skin: se rehacen con los colores nuevos, en su sitio y en la misma seccion (fotos r_*.png, 20 s)
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Windows.Forms;
namespace Exe.Pruebas
{
    static class PruebaRecolor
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
            string D(string n) { var r = Path.Combine(Path.GetTempPath(), "exe_pruebas", "recolor", n); Directory.CreateDirectory(r); return r; }
            foreach (var (k, v) in new[] { ("EXE_UNICO", "recolor"), ("EXE_VOZ_PRUEBA", "1"), ("EXE_YT_PRUEBA", "1"), ("EXE_FONDO_PRUEBA", "1"), ("EXE_NAV_PRUEBA", "1"), ("EXE_TRA_PRUEBA", "1"), ("EXE_LET_DIR", D("let")), ("EXE_ARR_REG", @"Software\EXE-prueba-recolor"), ("EXE_ARR_DIR", D("arr")),
                ("EXE_WIN_REG", @"Software\EXE-prueba-recolor"), ("EXE_WIN_DIR", D("win")), ("EXE_CLIP_DIR", D("clip")), ("EXE_TOR_DATOS", D("tor")), ("EXE_IA_DIR", D("ia")), ("EXE_HAB_DIR", D("hab")), ("EXE_TRA_DIR", D("tra")), ("EXE_EDI_PRUEBA", "1"), ("EXE_EDI_DIR", D("edi")) }) Environment.SetEnvironmentVariable(k, v);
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
                    var fs = Application.OpenForms.Cast<Form>().Where(f => f != p && f.Visible && f.Width > 300).ToList();
                    if (n == 0) { VentanaAjustes.Mostrar("sonido"); Fuera(); VentanaAjustes.MostrarDescargas(); Fuera(); }
                    else
                    {
                        int q = 0; foreach (var f in fs) using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(D("fotos"), "r_" + n + "_" + q++ + ".png")); }
                        Console.WriteLine(p.SkinNombre + ": ventanas " + fs.Count + " en " + string.Join(" ", fs.Select(f => f.Location.ToString())));
                        if (n == 5) { r.Stop(); p.Close(); return; }
                    }
                    p.AplicarSkin(new[] { "c00lgui", "SeaDrive", "Static Miku", "Mikaela", "Sebastian Solace" }[n++]); espera = App.Ahora + 2600;
                }
                catch (Exception ex) { Console.WriteLine("FALLA " + ex); r.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => r.Start(); Application.Run(p);
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\EXE-prueba-recolor", false);
            var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); Console.WriteLine("errores internos: " + (File.Exists(er) ? File.ReadAllText(er) : "0"));
        }
    }
}
