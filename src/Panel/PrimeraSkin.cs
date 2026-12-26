// =====================================================================
//  ¿CON QUIÉN EMPIEZAS? (26/12/2026). La primera vez que se abre c00lgui, antes de la guía del panda: todas las skins con su foto (las del vault, no).
//  Un clic y te la pones; cerrar la ventana = quedarse con la que hay. Después sale la guía. Solo sale con App.Aj.Guia en false (GuiaInicioTick); una vez por sesión.
// =====================================================================
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class PrimeraSkin
    {
        const int COL = 6, PX = 130, PY = 96; public static Form Ventana; public static bool Vista;
        public static void Mostrar(Action luego)
        {
            Vista = true; var l = App.OrdenSkins.Where(n => !App.Archivadas.Contains(n)).ToList(); if (App.Panel == null || l.Count < 2) { luego(); return; }
            int fil = (l.Count + COL - 1) / COL, w = COL * PX + 24, h = 96 + fil * PY + 52; bool fin = false;
            var f = VentanaHerr.Nueva("¿Con quién empiezas?", w, h, g => { using (var fp = G.FntP("Arial", 10, FontStyle.Bold)) using (var gr = new SolidBrush(VentanaHerr.Gris)) { g.DrawString("Cada una cambia el panel entero: colores, música, frases e intro. Haz clic en la que más te guste.", fp, Brushes.White, 14, 60); g.DrawString("Luego puedes cambiar cuando quieras, en el botón Skins.", fp, gr, 14, h - 36); } }, () => true);
            void Acabar(string skin) { if (fin) return; fin = true; Ventana = null; var p = App.Panel; f.BeginInvoke((Action)(() => { try { f.Dispose(); } catch { } if (skin != null && p != null && p.SkinNombre != skin) p.AplicarSkin(skin); luego(); })); }
            for (int i = 0; i < l.Count; i++) { var n = l[i]; int fi = i / COL, en = fi == fil - 1 ? l.Count - fi * COL : COL; var c = new FichaVault(n, false) { Location = new Point(16 + (COL - en) * PX / 2 + i % COL * PX, 88 + fi * PY) }; c.Elegir += () => Acabar(n); f.Controls.Add(c); }
            f.Controls.Add(HBoton.Nuevo("SORPRÉNDEME", w - 168, h - 44, 152, 30, () => { var o = l.Where(n => n != App.Panel.SkinNombre).ToList(); Acabar(o[App.Rnd.Next(o.Count)]); }, 9.5));
            f.VisibleChanged += (s, e) => { if (!f.Visible && f.IsHandleCreated && !f.Disposing) Acabar(null); };
            Ventana = f; VentanaHerr.Colocar(f); f.Show(); VentanaHerr.AlaVista(f); f.Activate();
        }
    }
}
