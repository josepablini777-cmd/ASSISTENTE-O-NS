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
        public static void Main()
        {
            Iniciar();
            Application.Run(App.Panel = new VentanaPanel());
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
