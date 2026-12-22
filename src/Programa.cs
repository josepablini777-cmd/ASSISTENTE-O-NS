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
            // solo uno abierto: si ya está (por ejemplo escondido junto al reloj), se enseña ese y este se cierra
            if (!Bandeja.SoyElPrimero()) return;
            Iniciar();
            var p = App.Panel = new VentanaPanel();
            Bandeja.Crear();
            // --segundo-plano = al encender el ordenador: solo el icono junto al reloj, sin aviso ni intro
            if (Array.IndexOf(args, "--segundo-plano") >= 0) p.EsconderAlArrancar(); else p.Show();
            Escritorio.AlArrancar();   // si había un fondo animado puesto, vuelve
            Torrent.AlArrancar();      // torrents a medias: siguen bajando
            Drivers.AlArrancar();      // si "instalar solos" ha puesto drivers nuevos, lo dice
            Voz.Arrancar();            // Ctrl+Alt+V (y la palabra mágica si está puesta)
            Clips.AlArrancar();        // si los clips están activados, empieza a mirar si juegas
            JuegosGratis.AlArrancar(); // mira si regalan juegos (al minuto y cada 6 horas)
            var ctx = new ApplicationContext();
            p.FormClosed += (s, e) => { Voz.Parar(); try { Clips.CerrarTodo(); JuegosGratis.CerrarTodo(); } catch (Exception ex) { App.Log("clips salir", ex); } try { Aria2.Parar(); } catch (Exception ex) { App.Log("aria2 salir", ex); } Bandeja.Quitar(); ctx.ExitThread(); };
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
