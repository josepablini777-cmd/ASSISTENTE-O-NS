// =====================================================================
//  EL MICRO DE LA PERSONA (28/12/2026, lo pidió el usuario: «poder elegir el micro manualmente»): uno para todo c00lgui.
//  Antes las órdenes de voz guardaban uno (VozMicro), Tu voz en directo otro (vozviva.json) y Clips usaba siempre el de Windows.
//   - Se guarda en ajustes.txt: MicroId (el código que le da Windows) y MicroNombre. Vacío = el que tenga puesto Windows.
//   - Si no está enchufado se usa el de Windows y se dice; al volver a enchufarlo vale otra vez. Si cambia de USB, se reconoce por el nombre.
//   - Algo nuevo que use el micro: el aparato es MiMicro.Vale(), y en su ventana va MiMicro.Boton. Si lo tiene abierto mucho rato, se reabre en Aplicar.
//  El editor elige el suyo en su ventana de grabar (lo abre Edge), pero la primera vez propone este.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class MiMicro
    {
        public static event Action Cambio; public static volatile int Cambios; static bool mirado;
        public static List<(string id, string nombre)> Lista() => VozViva.PruebaAparatos != null ? VozViva.PruebaAparatos(false) : Altavoz.Lista(false);
        /// lo elegido antes de haber uno solo para todo
        static void DeAntes()
        {
            if (mirado) return; mirado = true; if (App.Aj.MicroId != "") return; var l = Lista(); string id = App.Aj.VozMicro == "" ? null : l.FirstOrDefault(m => m.nombre.StartsWith(App.Aj.VozMicro, StringComparison.OrdinalIgnoreCase)).id;
            if (id == null && File.Exists(Lab.Ruta("vozviva.json"))) id = l.FirstOrDefault(m => m.id == VozViva.D_.Micro).id; if (id != null) Apunta(id, l);
        }
        static void Apunta(string id, List<(string id, string nombre)> l) { App.Aj.MicroId = id; App.Aj.MicroNombre = l.FirstOrDefault(m => m.id == id).nombre ?? ""; App.Aj.VozMicro = ""; App.Aj.Guardar(); }
        static string Cual(List<(string id, string nombre)> l) => App.Aj.MicroId == "" ? "" : l.Any(m => m.id == App.Aj.MicroId) ? App.Aj.MicroId : l.FirstOrDefault(m => m.nombre == App.Aj.MicroNombre).id ?? "";
        /// el aparato que hay que abrir ahora mismo. "" = el que tenga puesto Windows
        public static string Vale() { DeAntes(); return App.Aj.MicroId == "" ? "" : Cual(Lista()); }
        public static string Nombre => App.Aj.MicroId == "" ? "" : App.Aj.MicroNombre;
        /// lo elige la persona: vale desde ya en todo lo que esté escuchando
        public static void Poner(string id) { mirado = true; Apunta(id ?? "", Lista()); Aplicar(); }
        static void Aplicar()
        {
            Cambios++; void Haz(Action a) { try { a(); } catch (Exception ex) { App.Log("cambiar de micro", ex); } }
            Haz(Micro.Cambiar); Haz(VozViva.OtroMicroYa); Haz(Personaje.OtroMicroYa); Haz(Cantar.OtroMicroYa); Haz(() => Cambio?.Invoke());   // Clips lo mira él solo (GrabaSonido)
        }

        // ---------- para las ventanas ----------
        static string Corto(string t, int n) => t.Length > n ? t.Substring(0, n - 1).TrimEnd() + "…" : t;
        public static string Dice(int n = 36) { DeAntes(); return "MICRO: " + (App.Aj.MicroId == "" ? "EL DE WINDOWS" : Vale() == "" ? Corto(App.Aj.MicroNombre, n - 14) + " (NO ESTÁ)" : Corto(App.Aj.MicroNombre, n)) + "  ▾"; }
        /// un botón que dice qué micro se usa y deja elegir otro
        public static Button Boton(int x, int y, int w, int h, double tam = 8.5) { Button b = null; b = HBoton.Nuevo(Dice(w / 9), x, y, w, h, () => Menu(b), tam); int n = w / 9; Action al = () => { try { if (!b.IsDisposed) b.Text = Dice(n); } catch (ObjectDisposedException) { } }; Cambio += al; b.Disposed += (s, e) => Cambio -= al; return b; }
        public static ContextMenuStrip Menu(Control c)
        {
            var l = Lista(); var va = Vale(); var m = new ContextMenuStrip(); void P(string t, bool si, string id) { var i = new ToolStripMenuItem(t.Replace("&", "&&")) { Checked = si }; i.Click += (s, e) => Poner(id); m.Items.Add(i); }
            P("El que tenga puesto Windows", App.Aj.MicroId == "", ""); m.Items.Add(new ToolStripSeparator()); foreach (var (id, n) in l) P(n, va == id, id); if (l.Count == 0) m.Items.Add(new ToolStripMenuItem("No hay ningún micro enchufado") { Enabled = false }); if (App.Aj.MicroId != "" && va == "") m.Items.Add(new ToolStripMenuItem(App.Aj.MicroNombre.Replace("&", "&&") + " (no está enchufado)") { Enabled = false, Checked = true });
            m.Closed += (s, e) => { if (m.IsHandleCreated) m.BeginInvoke((Action)m.Dispose); }; if (!Lab.Prueba) m.Show(c, new Point(0, c.Height)); return m;
        }
        /// la barrita que se mueve al hablar. El micro solo está abierto mientras se prueba (medio minuto como mucho)
        public class Prueba : Control
        {
            readonly Timer t = new Timer { Interval = 50 }; int de; float n; public bool Va { get; private set; } public event Action Cambia; public string Mal = "";
            public Prueba() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); t.Tick += (s, e) => { if (!Visible || unchecked(App.Ahora - de) > 30000) { Poner(false); return; } n = Math.Max(Micro.Nivel, n * 0.85f); Mal = Micro.Mudo ? "No llega nada. ¿Está en silencio?" : ""; Invalidate(); }; }
            public void Poner(bool si) { if (si == Va) return; Mal = ""; if (si && !Micro.Usar("ajustes", true)) { Micro.Usar("ajustes", false); Mal = Micro.Problema; Invalidate(); return; } if (!si) Micro.Usar("ajustes", false); Va = si; de = App.Ahora; n = 0; t.Enabled = si; Invalidate(); Cambia?.Invoke(); }
            protected override void Dispose(bool d) { if (d) { Cambia = null; Poner(false); t.Dispose(); } base.Dispose(d); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; float k = App.K; using (var f = new SolidBrush(Tema.TC(45))) g.FillRectangle(f, 0, 0, Width, 8 * k); if (Va) using (var b = new SolidBrush(n > 0.03f ? Color.FromArgb(70, 220, 110) : Tema.TC(120))) g.FillRectangle(b, 0, 0, Width * Math.Min(1, (float)Math.Sqrt(n)), 8 * k);
                var q = Mal != "" ? Mal : Va ? "Habla: la barra se tiene que mover." : "El mismo para todo: voz, dictar, clips, karaoke…"; using (var f = G.Fnt("Segoe UI", 8.5)) TextRenderer.DrawText(g, q, f, new Rectangle(0, (int)(12 * k), Width, Height - (int)(12 * k)), Mal != "" ? Color.FromArgb(255, 170, 90) : Mando.Gris, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }
    }
}
