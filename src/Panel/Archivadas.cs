// SKINS ARCHIVADAS (Ajustes > Skins archivadas): Mostrar-Archivadas, Ar-Refrescar, Ar-Poner, Ar-Devolver, Ar-Archivar.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VAr;
        static ListBox arLb; static ComboBox arCb;

        public static void MostrarArchivadas()
        {
            if (VAr != null && !VAr.IsDisposed) { VentanaHerr.AlaVista(VAr); VAr.Activate(); return; }
            var f = Nueva("Skins archivadas", 420, 330);
            var t = Texto("SKINS ARCHIVADAS", 14, 10, 390); t.Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold); t.ForeColor = Tema.TCL(60);
            var ay = Texto("No salen en el menú Skins ni en las charlas con invitados. Conservan sus frases y opiniones.", 14, 30, 390, true, 34);
            var lb = new ListBox { Location = new Point(14, 68), Size = new Size(240, 150), BackColor = Tema.F, ForeColor = G.C(236, 236, 242), BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };
            lb.DoubleClick += (s, e) => Seguro(Poner);
            arLb = lb;
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Location = new Point(14, 260), Size = new Size(240, 24) };
            arCb = cb;
            var bPoner = Boton("Ponerme esta skin", 266, 68, 140, ArPoner, Tema.TC(255)); bPoner.ForeColor = Tema.Txt;
            f.Controls.AddRange(new Control[] { t, ay, lb, cb, bPoner,
                Boton("Devolver al menú", 266, 104, 140, ArDevolver),
                Texto("Archivar otra skin:", 14, 238, 240, true),
                Boton("Archivar", 266, 257, 140, ArArchivar, G.C(120, 40, 46)),
                Boton("Cerrar", 266, 294, 140, () => VAr.Close()) });
            G.Escalar(f);
            VAr = f;
            f.FormClosed += (s, e) => { if (VAr == f) VAr = null; };
            Refrescar();
            Centrar(f);
            f.Show();
        }
        static void Poner() => ArPoner();

        public static void Refrescar()
        {
            arLb.Items.Clear(); foreach (var n in App.Archivadas) arLb.Items.Add(n);
            if (arLb.Items.Count > 0) arLb.SelectedIndex = 0;
            arCb.Items.Clear(); foreach (var n in App.Skins.Keys) if (!App.Archivadas.Contains(n)) arCb.Items.Add(n);
            if (arCb.Items.Count > 0) arCb.SelectedIndex = 0;
            // el menú Skins cambia: si está abierto, se vuelve a dibujar
            if (App.Panel != null && App.Panel.ModoSkins) App.Panel.MostrarPagina();
        }
        public static void ArPoner()
        {
            var n = arLb.SelectedItem as string; if (string.IsNullOrEmpty(n) || App.Panel.Ocupado) return;
            App.Panel.ModoSkins = false; App.Panel.AplicarSkin(n);
        }
        public static void ArDevolver()
        {
            var n = arLb.SelectedItem as string; if (string.IsNullOrEmpty(n)) return;
            App.Archivadas.Remove(n); Cargador.GuardarArchivadas(); Refrescar();
        }
        public static void ArArchivar()
        {
            var n = arCb.SelectedItem as string; if (string.IsNullOrEmpty(n)) return;
            App.Archivadas.Add(n); Cargador.GuardarArchivadas(); Refrescar();
        }
        // para las pruebas
        public static ListBox ArLista => arLb; public static ComboBox ArCombo => arCb;
    }
}
