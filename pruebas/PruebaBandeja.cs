// Prueba del segundo plano (icono junto al reloj) y de "Abrir al encender", FUERA de la pantalla.
// El icono se crea invisible (sin icono ni globos en la pantalla del usuario) y el acceso directo va a una carpeta temporal.
// compilar.ps1 -Salida pruebas\bin\PruebaBandeja.exe -Extra pruebas\PruebaBandeja.cs -Main Exe.Pruebas.PruebaBandeja
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaBandeja
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "bandeja");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static bool TimerOn(VentanaPanel p, string n) => ((Timer)typeof(VentanaPanel).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p)).Enabled;
        static string Texto(VentanaPanel p) => (string)typeof(VentanaPanel).GetField("twTexto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p);
        static void Continuar(VentanaPanel p) => p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick();

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var inicio = Path.Combine(Sal, "inicio"); Environment.SetEnvironmentVariable("EXE_INICIO", inicio);
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba");   // candado propio: no toca el programa que el usuario tenga abierto
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Ok(Bandeja.SoyElPrimero(), "el primero coge el candado");
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.AlCerrar = "esconder";
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                // como al encender el ordenador: arranca escondido
                p.EsconderAlArrancar();
                Ok(p.Escondido && !p.Visible, "arranca escondido (sin ventana)");
                Ok(!TimerOn(p, "actTimer") && !TimerOn(p, "idleTimer"), "escondido: sin animación ni frases");
                bool cerrado = false; p.FormClosed += (s, e) => cerrado = true;
                int paso = 0;
                var reloj = new Timer { Interval = 600 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        switch (paso)
                        {
                            case 0: Ok(!p.Visible, "sigue escondido sin hacer nada"); p.Reaparecer(); break;   // doble clic en el icono
                            case 1: Ok(p.Visible && !p.Escondido, "doble clic en el icono: se enseña"); Ok(p.AvisoAbierto, "la primera vez sale el aviso de epilepsia"); Continuar(p); break;
                            case 2: Ok(!p.AvisoAbierto && TimerOn(p, "actTimer"), "tras el aviso, el panel va normal"); break;
                            case 3: p.CerrarConX(); Ok(p.Escondido && !p.Visible && !cerrado, "X con 'esconder': se esconde, no se cierra"); Ok(!TimerOn(p, "twTimer") && !TimerOn(p, "idleTimer"), "escondido: timers parados"); break;
                            case 4: bool otro = true; var hOtro = new System.Threading.Thread(() => otro = Bandeja.SoyElPrimero()); hOtro.Start(); hOtro.Join(5000); // desde otro hilo, como si fuera otro programa (al suyo el candado siempre le deja)
                                Ok(!otro, "abrir otra vez el programa: el segundo no arranca"); break;
                            case 5: Ok(p.Visible && !p.Escondido, "...y el primero se enseña solo"); Ok(!p.AvisoAbierto, "la segunda vez no sale el aviso"); break;
                            case 6: Ok(!string.IsNullOrEmpty(Texto(p)), "al volver saluda: '" + Texto(p) + "'"); p.AplicarSkin(App.OrdenSkins.First(n => App.Skins[n].Estilo == "lobo")); break;
                            case 7: p.CerrarConX(); Ok(p.Escondido, "Angela escondida"); break;
                            case 8: p.Reaparecer(); Ok(p.Visible && p.SkinNombre == "Angela", "vuelve con la misma skin"); break;
                            case 9:
                                // el acceso directo de Inicio
                                App.Aj.Inicio = true; VentanaAjustes.IniciarConWindows(true);
                                var lnk = Path.Combine(inicio, "ASSISTENTE-O-NS.lnk");
                                Ok(File.Exists(lnk), "Abrir al encender: crea ASSISTENTE-O-NS.lnk");
                                var t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t);
                                object a = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                                string args = (string)a.GetType().InvokeMember("Arguments", BindingFlags.GetProperty, null, a, null);
                                string dest = (string)a.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, a, null);
                                Ok(args == "--segundo-plano", "el acceso directo arranca escondido (" + args + ")");
                                L("      apunta a: " + dest);
                                App.Aj.Inicio = false; VentanaAjustes.IniciarConWindows(false);
                                Ok(!File.Exists(lnk), "quitarlo: lo borra");
                                break;
                            case 10: App.Aj.AlCerrar = "salir"; p.CerrarConX(); break;
                            case 11:
                                Ok(cerrado, "X con 'salir': se cierra del todo");
                                L(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "0 errores internos");
                                L($"FALLOS {fallos}");
                                reloj.Stop(); Bandeja.Quitar(); Application.ExitThread(); return;
                        }
                        paso++;
                    }
                    catch (Exception ex) { L("EXC paso " + paso + ": " + ex); paso = 11; }
                };
                reloj.Start();
                Application.Run();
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
