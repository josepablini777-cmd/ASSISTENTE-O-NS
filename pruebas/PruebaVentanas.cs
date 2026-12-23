// Prueba: una ventana que se quedó fuera de la pantalla vuelve al abrirla otra vez (Música, 23/12/2026) y al cambiar la resolución. Transparentes (Opacity 0): no se ven.
// Pásala con: bash pruebas/ventanas.sh <carpeta nueva>
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaVentanas
    {
        static int fallos;
        static void L(bool ok, string t) { if (!ok) fallos++; File.AppendAllText(Path.Combine(Path.GetTempPath(), "ventanas.txt"), (ok ? "OK    " : "FALLO ") + t + "\r\n"); }
        [STAThread]
        public static void Main()
        {
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Encima = false;
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            var reloj = new Timer { Interval = 700 };
            reloj.Tick += (s, e) =>
            {
                try
                {
                    if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                    if (p.Ocupado) return; reloj.Stop();
                    var wa = Screen.PrimaryScreen.WorkingArea;
                    foreach (var (n, abrir, vent) in new (string, Action, Func<Form>)[] { ("Música", () => Herramientas.Abrir("musica", null), () => Musica.Ventana), ("Descargar vídeos", Descargador.Mostrar, () => Descargador.vDsc), ("Taller", () => Taller.Mostrar(), () => Taller.Ventana), ("Fondos", Fondo.Mostrar, () => Fondo.Ventana), ("Voz", VozVentana.Mostrar, () => VozVentana.Ventana), ("Ajustes", () => VentanaAjustes.Mostrar(), () => VentanaAjustes.VAj) })
                    {
                        // la primera vez se colocan solas; lo que se prueba es volver a abrirlas
                        abrir(); var f = vent(); f.Opacity = 0; f.Location = new Point(-5000, 100);
                        foreach (var (caso, x, y) in new[] { ("abajo del todo (lo del usuario)", -87, 1031), ("a la derecha", wa.Right + 300, 200), ("arriba", 300, -f.Height), ("izquierda", -f.Width + 20, 100) })
                        {
                            foreach (var esc in new[] { true, false })
                            {
                                if (n == "Ajustes" && esc) continue;   // esta se cierra, no se esconde
                                f.Location = new Point(x, y); if (esc) f.Hide(); abrir(); var g = vent();
                                L(g == f && f.Visible && wa.Contains(f.Bounds), n + " " + caso + (esc ? ", escondida" : ", abierta") + ": vuelve en " + f.Bounds); f.Location = new Point(-5000, 100);
                            }
                        }
                        f.Location = new Point(40, wa.Bottom - 200); abrir(); L(f.Location == new Point(40, wa.Bottom - 200), n + " medio fuera a propósito: se queda donde estaba");
                        f.Location = new Point(-87, 1031); VentanaHerr.TraerTodas(); L(n == "Ajustes" || wa.Contains(f.Bounds), n + " al cambiar la resolución: " + f.Bounds); f.Hide();
                    }
                    var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); L(!File.Exists(err), "errores internos: " + (File.Exists(err) ? File.ReadAllText(err) : "0"));
                }
                catch (Exception ex) { L(false, ex.ToString()); }
                L(fallos == 0, "fallos: " + fallos); Herramientas.CerrarTodo(); Application.ExitThread();
            };
            reloj.Start(); Application.Run(p);
        }
    }
}
