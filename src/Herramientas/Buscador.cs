// =====================================================================
//  BUSCADOR (26/12/2026; tecla TecBuscador, de serie Ctrl+Alt+Espacio; botón c00lgui:buscador). Una barra en medio de la pantalla, desde cualquier sitio:
//  escribes y sale (Listo.Todo): cuentas, avisos, botones, skins, juegos, programas, archivos y la web. ↑ ↓ eligen, Intro abre, Ctrl+Intro enseña dónde está el archivo, Esc o pinchar fuera la cierra.
//  Los números escriben (en el panel, con el buscador vacío, abren botones).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class Buscador
    {
        const int BW = 640, CAB = 58, FILA = 44, MAX = 9; public static Form Ventana; public static TextBox Caja; static List<Cosa> lista = new List<Cosa>(); static int elegida; static Timer espera; public static List<Cosa> Lista => lista; public static int Elegida => elegida;
        public static void Alternar() { if (Ventana != null && !Ventana.IsDisposed && Ventana.Visible) Esconder(); else Mostrar(); }
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed) Crear(); Tema.Recolorear(); Ventana.BackColor = Tema.F; Caja.BackColor = Tema.F; Indice.Mirar(); Caja.Text = ""; Cambia();
            var pa = App.Panel; var s = Screen.FromPoint(Cursor.Position).WorkingArea; Ventana.Location = pa != null && pa.Left < -4000 ? new Point(-5000, 100) : new Point(s.Left + (s.Width - Ventana.Width) / 2, s.Top + s.Height / 5); Ventana.Show(); Ventana.Activate(); Caja.Focus();
        }
        static void Esconder() { espera?.Stop(); Ventana?.Hide(); }
        class Vent : Form { protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; c.ClassStyle |= 0x20000; return c; } } }   // fuera de Alt+Tab, con sombra
        static void Crear()
        {
            var f = new Vent { Text = "Buscador", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, TopMost = true, KeyPreview = true, ClientSize = new Size(BW, CAB), Font = G.Fnt("Arial", 9) }; G.DobleBuffer(f);
            Caja = new TextBox { BorderStyle = BorderStyle.None, Location = new Point(52, 18), Size = new Size(BW - 70, 26), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 14) }; f.Controls.Add(Caja); G.Escalar(f);
            Caja.TextChanged += (s, e) => { espera.Stop(); espera.Start(); }; espera = new Timer { Interval = 60 }; espera.Tick += (s, e) => { espera.Stop(); Cambia(); };
            f.KeyDown += (s, e) => { if (Tecla(e.KeyData)) { e.Handled = e.SuppressKeyPress = true; } }; f.Deactivate += (s, e) => { if (!Lab.Prueba) Esconder(); }; f.Paint += Pinta;
            int En(int y) { int i = (int)((y / App.K - CAB) / FILA); return y / App.K < CAB || i >= lista.Count ? -1 : i; }
            f.MouseMove += (s, e) => { int i = En(e.Y); f.Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; if (i >= 0 && i != elegida) { elegida = i; f.Invalidate(); } }; f.MouseClick += (s, e) => { int i = En(e.Y); if (i >= 0) { elegida = i; Abrir(false); } };
            f.MouseWheel += (s, e) => { Mueve(e.Delta > 0 ? -1 : 1); }; Indice.Listo += AlListo; Cuentas.LlegaCambio += AlListo; f.Disposed += (s, e) => { Indice.Listo -= AlListo; Cuentas.LlegaCambio -= AlListo; espera.Dispose(); if (Ventana == f) Ventana = null; }; Ventana = f;
        }
        static void AlListo() { if (Ventana != null && Ventana.Visible) { int q = elegida; Cambia(); elegida = Math.Min(q, Math.Max(0, lista.Count - 1)); } }
        static bool Vacio => lista.Count == 0;
        static void Mueve(int n) { if (lista.Count == 0) return; elegida = (elegida + n + lista.Count) % lista.Count; Ventana.Invalidate(); }
        /// true = ya está
        public static bool Tecla(Keys k)
        {
            switch (k) { case Keys.Escape: if (Caja.Text != "") Caja.Text = ""; else Esconder(); return true; case Keys.Down: case Keys.Tab: Mueve(1); return true; case Keys.Up: case Keys.Shift | Keys.Tab: Mueve(-1); return true; case Keys.Enter: Abrir(false); return true; case Keys.Delete: if (Caja.Text != "" || elegida >= lista.Count) return false; { int q = elegida; Recientes.Quitar(lista[q].Clave); Cambia(); elegida = Math.Max(0, Math.Min(q, lista.Count - 1)); } return true; case Keys.Control | Keys.Enter: Abrir(true); return true; } return false;
        }
        static void Abrir(bool enseñar)
        {
            if (espera.Enabled) { espera.Stop(); Cambia(); } if (elegida >= lista.Count) return; var c = lista[elegida]; var escrito = Caja.Text; Esconder(); Recientes.Apuntar(c, escrito);
            try { if (enseñar && c.Ruta != null) Listo.Enseñar(c.Ruta); else c.Hacer?.Invoke(); } catch (Exception ex) { App.Log("buscador: abrir " + c.Tipo, ex); Tarjeta.Poner(new Tarjeta.Datos { Titulo = "No se ha podido abrir", Texto = c.Nombre, Mal = true }); }
        }
        public static void Cambia()
        {
            try { lista = Listo.Todo(Caja.Text, MAX); } catch (Exception ex) { App.Log("buscador", ex); lista = new List<Cosa>(); } elegida = 0;
            Ventana.ClientSize = new Size(G.Z(BW), G.Z(CAB + (Vacio ? 34 : lista.Count * FILA + 26))); Ventana.Invalidate();
        }
        static readonly Dictionary<string, string> dibujo = new Dictionary<string, string> { ["cuenta"] = "\uE8EF", ["aviso"] = "\uE823", ["orden"] = "\uE945", ["skin"] = "\uE77B", ["juego"] = "\uE7FC", ["programa"] = "\uE71D", ["archivo"] = "\uE8A5", ["carpeta"] = "\uE8B7", ["web"] = "\uE774", ["boton"] = "\uE8FC" };
        static void Pinta(object o, PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.ScaleTransform(App.K, App.K); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.SmoothingMode = SmoothingMode.AntiAlias; float H = Ventana.ClientSize.Height / App.K; var ac = Tema.TC(255);
                using (var b = new SolidBrush(ac)) using (var f = G.FntP("Segoe MDL2 Assets", 15)) g.DrawString("\uE721", f, b, 14, 18);
                using (var ft = G.FntP("Segoe UI", 11, FontStyle.Bold)) using (var fp = G.FntP("Segoe UI", 8.5)) using (var fi = G.FntP("Segoe MDL2 Assets", 13)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ba = new SolidBrush(ac)) using (var el = new SolidBrush(Tema.TC(60))) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisPath, FormatFlags = StringFormatFlags.NoWrap }) using (var sn = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    if (Vacio) { g.DrawString("Prueba: 20% de 60  ·  10 km en millas  ·  " + (Lab.Todo ? "pizza en 12 min  ·  " : "yt gatos  ·  ") + "el nombre de un juego o de un archivo", fp, gr, 16, CAB + 6); }
                    else
                    {
                        float y = CAB; for (int i = 0; i < lista.Count; i++)
                        {
                            var c = lista[i]; if (i == elegida) { g.FillRectangle(el, 6, y, BW - 12, FILA); g.FillRectangle(ba, 6, y + 6, 3, FILA - 12); }
                            if (c.Color != null) { using (var b = new SolidBrush(c.Color.Value)) g.FillRectangle(b, 18, y + 11, 22, 22); g.DrawRectangle(Pens.White, 18, y + 11, 22, 22); } else g.DrawString(dibujo.TryGetValue(c.Tipo, out var d) ? d : "\uE945", fi, ba, 17, y + 12);
                            g.DrawString(c.Nombre, ft, Brushes.White, new RectangleF(52, y + 4, BW - 70, 21), sn); g.DrawString(c.Que, fp, gr, new RectangleF(53, y + 24, BW - 71, 17), c.Ruta != null ? sf : sn); y += FILA;
                        }
                        g.DrawString("↑ ↓ elegir   ·   Intro abrir" + (elegida < lista.Count && lista[elegida].Ruta != null ? "   ·   Ctrl+Intro ver en su carpeta" : "") + (Caja.Text.Trim() == "" ? "   ·   Supr quitar de aquí" : "") + (Indice.Mirando ? "   ·   mirando tus archivos…" : ""), fp, gr, 16, y + 5);
                    }
                    using (var pe = new Pen(ac, 2)) g.DrawRectangle(pe, 1, 1, BW - 2, H - 2); using (var pe = new Pen(Tema.TC(80), 1)) g.DrawLine(pe, 12, CAB - 4, BW - 12, CAB - 4);
                }
            }
            catch (Exception ex) { App.Log("buscador pintar", ex); }
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) try { Ventana.Dispose(); } catch { } Ventana = null; }
    }
}
