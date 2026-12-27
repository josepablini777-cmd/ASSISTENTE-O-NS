// =====================================================================
//  VARIAS PANTALLAS (27/12/2026, el usuario puso un segundo monitor). Con una sola, todo sale donde siempre.
//  Juego = la ventana del último juego que se ha visto delante (lo apunta Clips.JuegoDelante). Se recuerda aunque se haga clic en la otra pantalla, y se olvida al cerrarlo o minimizarlo.
//  DelJuego = donde van las cosas de jugar (cronómetro, personaje, disco). Avisos = donde van los avisos y el personaje de la barra (ajuste PantallaAvisos).
// =====================================================================
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static class Pantallas
    {
        static IntPtr juego;
        /// hay un juego delante: se apunta su ventana
        public static void Vista(IntPtr h) { if (h != IntPtr.Zero) juego = h; }
        public static IntPtr Juego { get { if (juego != IntPtr.Zero && (!IsWindow(juego) || !IsWindowVisible(juego) || IsIconic(juego))) juego = IntPtr.Zero; return juego; } }
        /// ¿se sigue viendo esa ventana porque lo que se usa ahora está en OTRA pantalla?
        public static bool SeSigueViendo(IntPtr h) { var f = GetForegroundWindow(); return h != IntPtr.Zero && f != IntPtr.Zero && f != h && IsWindow(h) && IsWindowVisible(h) && !IsIconic(h) && MonitorFromWindow(h, 2) != MonitorFromWindow(f, 2); }
        /// elegida = la pantalla donde lo dejó la persona a propósito ("" = la del juego)
        public static Rectangle DelJuego(string elegida = "")
        {
            try { if (!string.IsNullOrEmpty(elegida) && Screen.AllScreens.FirstOrDefault(s => s.DeviceName == elegida) is Screen e) return e.Bounds; var j = Juego; if (j != IntPtr.Zero) return Screen.FromHandle(j).Bounds; } catch (Exception ex) { App.Log("pantallas", ex); }
            return Capa.PantallaDelante();
        }
        /// lo que se guarda al arrastrar algo hasta ese punto: solo se apunta la pantalla si no es la del juego
        public static string Dejada(Point p) { var s = Screen.FromPoint(p); return Screen.AllScreens.Length < 2 || s.Bounds == DelJuego() ? "" : s.DeviceName; }

        /// auto = la principal, menos cuando se juega en ella (entonces, la otra); principal; otra
        public static int Elige(int cuantas, int principal, int delJuego, string modo) => cuantas < 2 || modo == "principal" || modo != "otra" && delJuego != principal ? principal : principal == 0 ? 1 : 0;
        public static Screen Avisos()
        {
            try
            {
                var l = Screen.AllScreens; int pr = Math.Max(0, Array.FindIndex(l, s => s.Primary)); var h = Juego; int ju = h == IntPtr.Zero ? -1 : Array.FindIndex(l, s => s.DeviceName == Screen.FromHandle(h).DeviceName);
                return l[Elige(l.Length, pr, ju, App.Aj?.PantallaAvisos ?? "auto")];
            }
            catch (Exception ex) { App.Log("pantallas", ex); return Screen.PrimaryScreen; }
        }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    }
}
