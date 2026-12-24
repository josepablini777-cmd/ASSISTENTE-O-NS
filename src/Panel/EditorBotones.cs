// EDITOR DE BOTONES (Ajustes > Editar botones): Mostrar-Editor-Botones, Refrescar-Lista, Ed-*, Pedir-Boton, Pb-*, Normalizar-Destino.
// Se trabaja sobre una copia (edLista) y solo se guarda en botones.txt al pulsar Guardar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VEd;
        static List<BotonDef> edLista = new List<BotonDef>();
        static ListBox edLb; static Label edInfo;
        // las cajas de aviso pasan por aquí para que las pruebas puedan contestarlas sin ventanas reales
        public static Func<IWin32Window, string, string, MessageBoxButtons, MessageBoxIcon, DialogResult> Caja = (d, t, c, b, i) => MessageBox.Show(d, t, c, b, i);

        // "roblox.com" -> "https://roblox.com"; los programas, rutas y enlaces especiales se dejan como están
        public static string NormalizarDestino(string s)
        {
            s = (s ?? "").Trim().Trim('"');
            if (s.Length == 0) return "";
            if (Regex.IsMatch(s, @"^[a-zA-Z][a-zA-Z0-9+.-]*:") || Regex.IsMatch(s, @"^(\\|%|\.)")) return s;
            if (!Regex.IsMatch(s, @"\s") && Regex.IsMatch(s, @"^[\w-]+(\.[\w-]+)+(/.*)?$") && !Regex.IsMatch(s, @"\.(exe|bat|cmd|lnk|msc|txt|docx?|xlsx?|pptx?|pdf|png|jpe?g|gif|mp3|mp4|zip)$", RegexOptions.IgnoreCase)) return "https://" + s;
            return s;
        }

        static void RefrescarLista(int sel)
        {
            edLb.BeginUpdate(); edLb.Items.Clear();
            for (int i = 0; i < edLista.Count; i++) edLb.Items.Add($"{i + 1,2}.  {edLista[i].Nombre}      ({edLista[i].Abrir})");
            edLb.EndUpdate();
            if (edLb.Items.Count > 0) edLb.SelectedIndex = Math.Max(0, Math.Min(sel, edLb.Items.Count - 1));
            int pags = Math.Max(1, (int)Math.Ceiling(edLista.Count / (double)VentanaPanel.PorPagina));
            edInfo.Text = $"{edLista.Count} botones  ·  {pags} hoja(s) de {VentanaPanel.PorPagina}";
        }

        public static void MostrarEditorBotones()
        {
            if (VEd != null && !VEd.IsDisposed) { VentanaHerr.AlaVista(VEd); VEd.Activate(); return; }
            edLista = App.Botones.Select(b => b.Copia()).ToList();
            var f = Nueva("Editar botones", 470, 420);
            var t = Texto("TUS BOTONES  (el de arriba es el primero del panel)", 14, 10, 440); t.Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold); t.ForeColor = Tema.TCL(60);
            var lb = new ListBox { Location = new Point(14, 34), Size = new Size(300, 330), BackColor = Tema.F, ForeColor = G.C(236, 236, 242), BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false, HorizontalScrollbar = true };
            lb.DoubleClick += (s, e) => Seguro(EdEditar);
            edLb = lb;
            edInfo = Texto("", 14, 370, 300, true);
            int x = 326, w = 130;
            var bg = Boton("Guardar", x, 326, w, EdGuardar, Tema.TC(255)); bg.ForeColor = Tema.Txt;
            f.Controls.AddRange(new Control[] { t, lb, edInfo,
                Boton("▲  Subir", x, 34, w, () => EdMover(-1)),
                Boton("▼  Bajar", x, 70, w, () => EdMover(1)),
                Boton("+  Añadir", x, 116, w, EdAnadir, G.C(40, 110, 60)),
                Boton("Editar", x, 152, w, EdEditar),
                Boton("Quitar", x, 188, w, EdQuitar, G.C(120, 40, 46)),
                Boton("De serie", x, 234, w, EdDeSerie),
                Boton("?  Tutorial", x, 270, w, MostrarTutorial),
                bg,
                Boton("Cancelar", x, 362, w, () => VEd.Close()) });
            G.Escalar(f);
            VEd = f;
            f.FormClosed += (s, e) => { if (VEd == f) VEd = null; };
            if (App.Aj.OrdenBotones == "uso") { t.Text = "TUS BOTONES  (ahora salen primero los que más usas)"; }
            RefrescarLista(0);
            Centrar(f);
            f.Show();
        }
        public static void EdMover(int d)
        {
            int i = edLb.SelectedIndex, j = i + d;
            if (i < 0 || j < 0 || j >= edLista.Count) return;
            var tmp = edLista[i]; edLista[i] = edLista[j]; edLista[j] = tmp;
            RefrescarLista(j);
        }
        public static void EdAnadir()
        {
            var n = PedirBoton(null);
            if (n == null) return;
            // el botón nuevo va justo debajo del que está elegido (o al final)
            int i = edLb.SelectedIndex;
            if (i >= 0) { edLista.Insert(i + 1, n); RefrescarLista(i + 1); } else { edLista.Add(n); RefrescarLista(edLista.Count - 1); }
        }
        public static void EdEditar()
        {
            int i = edLb.SelectedIndex; if (i < 0) return;
            var n = PedirBoton(edLista[i]);
            if (n != null) { edLista[i] = n; RefrescarLista(i); }
        }
        public static void EdQuitar()
        {
            int i = edLb.SelectedIndex; if (i < 0) return;
            if (Caja(VEd, $"¿Quitar el botón '{edLista[i].Nombre}'?", "Quitar botón", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { edLista.RemoveAt(i); RefrescarLista(i); }
        }
        public static void EdDeSerie()
        {
            if (Caja(VEd, "¿Volver a los botones de serie? Se quitarán los tuyos y el orden que hayas puesto.", "Botones de serie", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            edLista = Botones.DeSerie.Select(b => b.Copia()).ToList();
            RefrescarLista(0);
        }
        public static void EdGuardar()
        {
            if (edLista.Count == 0) { Caja(VEd, "Tiene que quedar al menos un botón.", "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (!Botones.Guardar(edLista)) { Caja(VEd, "No se ha podido guardar botones.txt.", "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            App.Botones = edLista.Select(b => b.Copia()).ToList();
            var p = App.Panel; p.ContarPaginas(); p.Pagina = 0;
            if (!p.ModoSkins) p.MostrarPagina();
            VEd.Close();
            p.Decir(App.Aj.OrdenBotones == "uso" ? "¡Botones guardados! Los más usados salen primero; para tu orden: Ajustes, Panel, A mano." : "¡Botones guardados! Ya están en el panel, en tu orden.", "abiertos");
        }
        // para las pruebas
        public static List<BotonDef> EdListaActual => edLista; public static ListBox EdListBox => edLb;

        // ventanita para crear o editar un botón; devuelve el botón o null si se cancela
        static TextBox pbN, pbA, pbW;
        public static BotonDef PedirBoton(BotonDef b)
        {
            using (var d = Nueva(b != null ? "Editar botón" : "Botón nuevo", 400, 316))
            {
                pbN = new TextBox(); pbA = new TextBox(); pbW = new TextBox();
                foreach (var tb in new[] { pbN, pbA, pbW }) { tb.BackColor = Tema.F; tb.ForeColor = G.C(236, 236, 242); tb.BorderStyle = BorderStyle.FixedSingle; tb.Size = new Size(370, 24); }
                pbN.Location = new Point(14, 34); pbN.MaxLength = 30;
                pbA.Location = new Point(14, 92);
                pbW.Location = new Point(14, 190);
                if (b != null) { pbN.Text = b.Nombre; pbA.Text = b.Abrir; pbW.Text = b.Web; }
                var ok = Boton("Aceptar", 174, 272, 100, () => PbAceptar(d), Tema.TC(255)); ok.ForeColor = Tema.Txt;
                var no = Boton("Cancelar", 284, 272, 100, () => d.DialogResult = DialogResult.Cancel);
                d.Controls.AddRange(new Control[] {
                    Texto("Nombre (lo que pone en el botón, mejor corto)", 14, 12, 370), pbN,
                    Texto("Qué abre: una web, un programa, un archivo o una carpeta", 14, 70, 370), pbA,
                    Boton("Archivo...", 14, 122, 110, PbArchivo),
                    Boton("Carpeta...", 132, 122, 110, PbCarpeta),
                    Boton("Probar", 274, 122, 110, PbProbar, G.C(40, 110, 60)),
                    Texto("Web por si el programa no está instalado (opcional)", 14, 168, 370), pbW,
                    Texto("Ejemplos:  roblox.com  ·  notepad.exe\n%USERPROFILE%\\Downloads  ·  steam://rungameid/730", 14, 222, 370, true, 40),
                    ok, no });
                d.AcceptButton = ok; d.CancelButton = no;
                G.Escalar(d);
                var dueno = VEd != null && !VEd.IsDisposed ? (Form)VEd : App.Panel;
                Centrar(d, dueno);
                if (d.ShowDialog(dueno) != DialogResult.OK) return null;
                return new BotonDef(pbN.Text.Trim().Replace("|", "/"), NormalizarDestino(pbA.Text).Replace("|", "/"), NormalizarDestino(pbW.Text).Replace("|", "/"));
            }
        }
        static void PbAceptar(Form d)
        {
            if (pbN.Text.Trim().Length == 0) { Caja(d, "Ponle un nombre al botón.", "Falta el nombre", MessageBoxButtons.OK, MessageBoxIcon.Information); pbN.Focus(); return; }
            if (pbA.Text.Trim().Length == 0) { Caja(d, "Escribe qué tiene que abrir (o usa Archivo... / Carpeta...).", "Falta qué abre", MessageBoxButtons.OK, MessageBoxIcon.Information); pbA.Focus(); return; }
            d.DialogResult = DialogResult.OK;
        }
        static void PbArchivo()
        {
            using (var o = new OpenFileDialog { Title = "Elige el programa o el archivo", Filter = "Programas y accesos directos|*.exe;*.lnk;*.bat;*.url|Todos los archivos|*.*" })
                if (o.ShowDialog() == DialogResult.OK)
                {
                    pbA.Text = o.FileName;
                    if (pbN.Text.Trim().Length == 0) pbN.Text = Path.GetFileNameWithoutExtension(o.FileName);
                }
        }
        static void PbCarpeta()
        {
            using (var o = new FolderBrowserDialog { Description = "Elige la carpeta que abrirá el botón" })
                if (o.ShowDialog() == DialogResult.OK)
                {
                    pbA.Text = o.SelectedPath;
                    if (pbN.Text.Trim().Length == 0) pbN.Text = Path.GetFileName(o.SelectedPath.TrimEnd('\\', '/')) is string s && s.Length > 0 ? s : o.SelectedPath;
                }
        }
        static void PbProbar()
        {
            var dest = NormalizarDestino(pbA.Text);
            if (dest.Length == 0) return;
            try { Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(dest)) { UseShellExecute = true }); }
            catch { Caja(null, $"No se ha podido abrir:\n{dest}\n\nRevisa que esté bien escrito.", "Probar", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }
}
