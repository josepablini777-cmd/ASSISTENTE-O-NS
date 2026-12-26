// EXE: el port a C# de c00lgui (panel lanzador con skins de asistentes).
// Arranca igual que c00lgui.ps1: escalado de la pantalla, ajustes, skins + diálogos, y la ventana del panel.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static class Programa
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main(string[] args)
        {
            if (Cambiazo.AlEmpezar(args)) return;   // es el ayudante de una actualización, o hay que arreglar una que se cortó
            // solo uno abierto: si ya está (por ejemplo escondido junto al reloj), se enseña ese y este se cierra
            Copia.Esperar(args); if (!Bandeja.SoyElPrimero()) return;
            Iniciar();
            var p = App.Panel = new VentanaPanel();
            Bandeja.Crear(!Cambiazo.Prueba);
            // --segundo-plano = al encender el ordenador: solo el icono junto al reloj, sin aviso ni intro
            if (Array.IndexOf(args, "--segundo-plano") >= 0) p.EsconderAlArrancar(); else p.Show();
            Escritorio.AlArrancar();   // si había un fondo animado puesto, vuelve
            Torrent.AlArrancar();      // torrents a medias: siguen bajando
            Drivers.AlArrancar();      // si "instalar solos" ha puesto drivers nuevos, lo dice
            Voz.Arrancar();            // Ctrl+Alt+V (y la palabra mágica si está puesta)
            Clips.AlArrancar();        // si los clips están activados, empieza a mirar si juegas
            Traductor.AlArrancar();    // la tecla de traducir la pantalla, si está instalado
            JuegosGratis.AlArrancar(); // mira si regalan juegos (al minuto y cada 6 horas)
            Precios.AlArrancar();      // si vigila precios de juegos, los mira (al abrir y cada 6 horas)
            Letra.AlArrancar();        // la letra flotante, si está encendida
            Actualizar.AlArrancar();   // dice que ha abierto bien (si se acaba de actualizar) y mira si hay versión nueva
            Apagar.DeVerdad = true; Teclas.DeVerdad = true; Nuevas.AlArrancar(); Copia.AlArrancar(); NoMolestar.AlArrancar();   // lo nuevo del 26/12/2026: avisos, notas, portapapeles, teclas…
            Arranques.DeVerdad = true;   // «Qué arranca con Windows» puede cambiar el de verdad
            Luces.DeVerdad = true; Luces.AlArrancar();   // las luces LED, si están activadas
            PerfilDiscord.DeVerdad = true; PerfilDiscord.AlArrancar();   // lo que sale en su perfil de Discord, si lo ha activado
            var ctx = new ApplicationContext();
            p.FormClosed += (s, e) => { try { Cambiazo.Confirmar(); } catch (Exception ex) { App.Log("confirmar al salir", ex); } Voz.Parar(); try { Clips.CerrarTodo(); JuegosGratis.CerrarTodo(); } catch (Exception ex) { App.Log("clips salir", ex); } try { Aria2.Parar(); } catch (Exception ex) { App.Log("aria2 salir", ex); } PerfilDiscord.Parar(); Bandeja.Quitar(); ctx.ExitThread(); };
            Application.Run(ctx);
        }

        // todo lo de antes de abrir la ventana (las pruebas lo usan sin el Application.Run)
        public static void Iniciar()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(true);   // igual que PowerShell (GDI+): los textos parten las líneas como en c00lgui
            // cualquier error interno se apunta y el panel sigue (nunca la ventana de error de .NET)
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => { App.Log("sin atrapar", e.Exception); App.Panel?.AlgoRoto(); };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => App.Log("sin atrapar (fatal)", e.ExceptionObject as Exception);
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) App.DpiBase = g.DpiX / 96f;
            App.Aj = Ajustes.Cargar();
            App.K = (float)(App.DpiBase * App.Aj.Tamano);
            G.CargarFuentes();
            Cargador.Todo();
            App.Botones = Botones.Cargar();
        }
    }
}
