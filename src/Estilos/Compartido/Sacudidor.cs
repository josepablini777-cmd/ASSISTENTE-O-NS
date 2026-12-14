// Sacudir (c00lgui): hace temblar la ventana del panel unos ticks. Respeta el modo seguro (Epilepsia).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Exe
{
    public static class Sacudidor
    {
        static Timer t; static Form f; static Point baseLoc; static int ticks;
        /// true mientras se arrastra la ventana (en c00lgui Sacudir no hace nada con $script:drag)
        public static bool Suprimir;

        public static void Sacudir(int n)
        {
            if (App.Aj.Epilepsia || Suprimir) return;
            var p = App.Panel; if (p == null || p.IsDisposed || p.Glitching) return;
            if (t != null && t.Enabled) { ticks = Math.Max(ticks, n); return; }
            f = p; baseLoc = p.Location; ticks = n;
            if (t == null) { t = new Timer { Interval = 30 }; t.Tick += Paso; }
            t.Start();
        }
        static void Paso(object s, EventArgs e)
        {
            try
            {
                if (f == null || f.IsDisposed) { t.Stop(); return; }
                ticks--;
                if (ticks <= 0) { f.Location = baseLoc; t.Stop(); return; }
                int a = (int)(4 * App.K);
                f.Location = new Point(baseLoc.X + App.Rnd.Next(-a, a + 1), baseLoc.Y + App.Rnd.Next(-a, a + 1));
            }
            catch { }
        }
        /// al salir de la skin: para el temblor y deja la ventana donde estaba
        public static void Parar()
        {
            if (t != null && t.Enabled) { t.Stop(); try { if (f != null && !f.IsDisposed) f.Location = baseLoc; } catch { } }
        }
    }
}
