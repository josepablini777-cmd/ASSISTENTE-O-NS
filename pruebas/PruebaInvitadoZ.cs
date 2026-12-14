// Prueba: la ventanita del invitado no tapa las herramientas (orden de las ventanas), FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaInvitadoZ.exe -Extra pruebas\PruebaInvitadoZ.cs -Main Exe.Pruebas.PruebaInvitadoZ
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaInvitadoZ
    {
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "invitado_z");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        // ¿está "a" por encima de "b"? (sube desde b por GW_HWNDPREV)
        static bool Encima(IntPtr a, IntPtr b) { for (var h = GetWindow(b, 3); h != IntPtr.Zero; h = GetWindow(h, 3)) if (h == a) return true; return false; }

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
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = true;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int paso = 0, intentos = 0;
                var reloj = new Timer { Interval = 700 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (paso == 0) { Taller.Mostrar(); Descargador.Mostrar(); paso++; return; }
                        if (paso == 1)
                        {
                            if (p.Ocupado || p.Discutiendo) return;
                            typeof(VentanaPanel).GetField("dFin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(p, Environment.TickCount - 100000);
                            p.IniciarDiscusion();
                            if (p.Inv == null) { if (++intentos > 10) { Ok(false, "no salió ningún invitado"); paso = 9; } return; }
                            paso++; return;
                        }
                        if (paso == 2)
                        {
                            var inv = p.Inv.Handle;
                            Ok(Encima(inv, p.Handle), "el invitado está encima del panel");
                            Ok(Encima(Taller.Ventana.Handle, inv), "el taller está encima del invitado");
                            Ok(Encima(Descargador.vDsc.Handle, inv), "el descargador está encima del invitado");
                            Ok(GetWindow(p.Handle, 3) == inv, "el invitado está justo encima del panel");
                            L("invitado: " + p.InvNombre);
                            paso = 9; return;
                        }
                        L(File.Exists(errores) ? "ERRORES:\n" + File.ReadAllText(errores) : "0 errores internos");
                        L("FALLOS " + fallos);
                        reloj.Stop(); Herramientas.CerrarTodo(); p.Close();
                    }
                    catch (Exception ex) { L("EXC " + ex); paso = 9; }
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
