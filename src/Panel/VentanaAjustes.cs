// =====================================================================
//  VENTANA DE AJUSTES (c00lgui: Mostrar-Ajustes, Aj-Casilla, Aj-Etiqueta, Aj-Lista, Aj-Barra, Aplicar-Ajustes,
//  Iniciar-Con-Windows, Opacidad-Base) y los ayudantes de las ventanitas de esta zona (Ventana-Boton, Ventana-Texto, Nueva-Ventana).
//  Las otras ventanas: Archivadas.cs, EditorBotones.cs, Tutorial.cs.
// =====================================================================
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VAj;           // la ventana abierta ($script:vAj)
        static Form ajF; static int ajY;
        static readonly Color Amarillo = G.C(255, 200, 90);

        public static void Mostrar()
        {
            if (VAj != null && !VAj.IsDisposed) { VAj.Activate(); return; }
            var p = App.Panel;
            var f = new Form { Text = "Ajustes", FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false };
            f.BackColor = Tema.Subir(Tema.F, 26); f.ForeColor = G.C(236, 236, 242); f.Font = G.Fnt("Segoe UI", 9);
            f.Owner = p; f.TopMost = App.Aj.Encima;
            ajF = f; ajY = 12;
            ajY = 8;
            Casilla("Sonido activado", "Sonido");
            Casilla("Sonidos que salen solos (el error de c00lgui...)", "SonidosAzar");
            Barra("Volumen", "Volumen", 0, 100);
            Casilla("Discusiones con invitados", "Invitados");
            Casilla("Intros al cambiar de skin", "Intros");
            Casilla("Modo seguro (epilepsia): sin destellos ni temblores", "Epilepsia");
            var charla = Lista("Frases solas", "Charla", new[] { "Muchas", "Normal", "Pocas", "Nunca" }, new object[] { "mucha", "normal", "poca", "nunca" });
            charla.SelectedIndexChanged += (s, e) => Seguro(() => { Poner("Charla", charla.SelectedIndex >= 0 ? new[] { "mucha", "normal", "poca", "nunca" }[charla.SelectedIndex] : "normal"); App.Aj.Guardar(); Aplicar(); });
            var tam = Lista("Tamaño", "Tamano", new[] { "Pequeño", "Normal", "Grande", "Enorme" }, new object[] { 1.0, 1.2, 1.5, 1.8 });
            tam.SelectedIndexChanged += (s, e) => Seguro(() =>
            {
                double nuevo = new[] { 1.0, 1.2, 1.5, 1.8 }[Math.Max(0, tam.SelectedIndex)];
                if (nuevo == App.Aj.Tamano || App.Panel.Ocupado) return;
                App.Aj.Tamano = nuevo; App.Aj.Guardar();
                App.K = (float)(App.DpiBase * nuevo);
                App.Panel.Construir(); Aplicar(); App.Panel.Decir("Tamaño cambiado.", "abiertos");
                // las ventanas ya abiertas se hicieron con la escala de antes: se rehacen a la nueva
                // (en c00lgui se quedaban con los botones del tamaño viejo y los dibujos del nuevo, y se veían rotas)
                Herramientas.Reescalar();
                if (VDes != null && !VDes.IsDisposed) { var pd = VDes.Location; VDes.Close(); MostrarDescargas(); VDes.Location = pd; }
                var vieja = VAj; var pos = vieja.Location;
                App.Panel.BeginInvoke(new Action(() =>
                {
                    try { vieja.Close(); vieja.Dispose(); } catch { }
                    VAj = null; Mostrar(); if (VAj != null) VAj.Location = pos;
                }));
            });
            Barra("Opacidad", "Opacidad", 40, 100);
            Casilla("Siempre encima de las demás ventanas", "Encima");
            Casilla("Recordar dónde dejé la ventana", "Posicion");
            Casilla("Abrir al encender (escondido junto al reloj)", "Inicio");
            var alCerrar = Lista("Al pulsar la X", "AlCerrar", new[] { "Esconder junto al reloj", "Salir del todo" }, new object[] { "esconder", "salir" });
            alCerrar.SelectedIndexChanged += (s, e) => Seguro(() => { Poner("AlCerrar", alCerrar.SelectedIndex == 1 ? "salir" : "esconder"); App.Aj.Guardar(); });
            var orden = Lista("Ordenar botones", "OrdenBotones", new[] { "A mano", "Por uso" }, new object[] { "mano", "uso" });
            orden.SelectedIndexChanged += (s, e) => Seguro(() =>
            {
                Poner("OrdenBotones", orden.SelectedIndex == 1 ? "uso" : "mano"); App.Aj.Guardar();
                if (!App.Panel.ModoSkins && !App.Panel.Ocupado) { App.Panel.Pagina = 0; App.Panel.MostrarPagina(); }
            });
            // personalizar los botones del panel (orden y botones propios) y su tutorial
            var bEd = Boton("Editar botones...", 16, ajY + 6, 170, () => MostrarEditorBotones(), Tema.TC(255));
            var bTu = Boton("Tutorial", 196, ajY + 6, 118, () => MostrarTutorial(), Tema.Subir(Tema.F, 80));
            bEd.ForeColor = Tema.Txt; f.Controls.AddRange(new Control[] { bEd, bTu }); ajY += 42;
            // la guía del panda rojo (la que sale la primera vez)
            var bGu = Boton("Guía del panda", 16, ajY + 2, 298, () => { VAj.Close(); App.Panel.AbrirGuia(); }, G.C(232, 110, 40));
            bGu.ForeColor = Color.White; f.Controls.Add(bGu); ajY += 38;
            // lo que se baja de internet (motor de vídeos, IA): ver qué hay, bajarlo o borrarlo. Las herramientas siguen en el panel.
            var bDes = Boton("Descargas", 16, ajY + 2, 298, () => MostrarDescargas(), Tema.TC(130));
            bDes.ForeColor = Color.White; bDes.FlatAppearance.BorderColor = Tema.TC(255); f.Controls.Add(bDes); ajY += 38;
            // skins archivadas: no salen en el menú Skins; solo se ponen desde aquí
            f.Controls.Add(Boton($"Skins archivadas ({App.Archivadas.Count})...", 16, ajY + 2, 298, () => MostrarArchivadas(), Tema.Subir(Tema.F, 62))); ajY += 38;
            var cerrar = new Button { Text = "Cerrar", FlatStyle = FlatStyle.Flat, BackColor = Tema.Subir(Tema.F, 52), Location = new Point(120, ajY + 6), Size = new Size(90, 30) };
            cerrar.Click += (s, e) => VAj.Close(); f.Controls.Add(cerrar);
            f.ClientSize = new Size(330, ajY + 48);
            Vestir(f, "Ajustes");
            G.Escalar(f);
            // al lado del panel, donde quepa
            var wa = Screen.FromControl(p).WorkingArea;
            int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
            f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            // skins con marco propio (Aero, Miku, tiempo, MVP): el dibujo de fondo se ve detrás de las etiquetas
            if (Tema.ConMarco)
            {
                foreach (Control c in f.Controls) if (c is Label || c is CheckBox) c.BackColor = Color.Transparent;
                foreach (var tb in f.Controls.OfType<TrackBar>()) tb.BackColor = Tema.F;
            }
            VAj = f;
            f.FormClosed += (s, e) => { if (VAj == f) VAj = null; };
            f.Show();
        }
        public static void CerrarAjustes() { if (VAj != null && !VAj.IsDisposed) VAj.Close(); }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("ajustes", ex); } }

        // ---- ayudantes ----
        static void Poner(string clave, object v) { var f = typeof(Ajustes).GetField(clave); if (f != null) f.SetValue(App.Aj, v); }
        static object Leer(string clave) => typeof(Ajustes).GetField(clave)?.GetValue(App.Aj);

        static void Casilla(string texto, string clave)
        {
            var c = new CheckBox { Text = texto, Checked = (bool)Leer(clave), Tag = clave, Location = new Point(16, ajY), Size = new Size(300, 24), FlatStyle = FlatStyle.Flat };
            c.CheckedChanged += (s, e) => Seguro(() => { Poner(clave, c.Checked); App.Aj.Guardar(); Aplicar(); });
            ajF.Controls.Add(c); ajY += 28;
        }
        static void Etiqueta(string texto) => ajF.Controls.Add(new Label { Text = texto, Location = new Point(16, ajY + 3), Size = new Size(120, 22) });
        static ComboBox Lista(string texto, string clave, string[] opciones, object[] valores)
        {
            Etiqueta(texto);
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Location = new Point(140, ajY), Size = new Size(170, 24) };
            foreach (var o in opciones) cb.Items.Add(o);
            int idx = Array.FindIndex(valores, v => Equals(v, Leer(clave))); if (idx < 0) idx = 1;
            cb.SelectedIndex = idx; cb.Tag = clave;
            ajF.Controls.Add(cb); ajY += 32; return cb;
        }
        static TrackBar Barra(string texto, string clave, int min, int max)
        {
            Etiqueta(texto);
            var tb = new TrackBar { Minimum = min, Maximum = max, TickFrequency = 10, Tag = clave };
            tb.Value = Math.Max(min, Math.Min(max, (int)Leer(clave)));
            tb.Location = new Point(134, ajY - 2); tb.Size = new Size(182, 30);
            tb.ValueChanged += (s, e) => Seguro(() => { Poner(clave, tb.Value); App.Aj.Guardar(); Aplicar(); });
            ajF.Controls.Add(tb); ajY += 36; return tb;
        }

        // ---- ventanitas (Ventana-Boton, Ventana-Texto, Nueva-Ventana) ----
        public static Button Boton(string texto, int x, int y, int w, Action accion, Color? fondo = null)
        {
            var b = new Button { Text = texto, FlatStyle = FlatStyle.Flat, BackColor = fondo ?? Tema.Subir(Tema.F, 52), Location = new Point(x, y), Size = new Size(w, 30) };
            b.FlatAppearance.BorderColor = Tema.Subir(Tema.F, 80);
            b.Click += (s, e) => Seguro(accion);
            return b;
        }
        public static Label Texto(string texto, int x, int y, int w, bool gris = false, int alto = 20)
        {
            var l = new Label { Text = texto, AutoSize = false, Location = new Point(x, y), Size = new Size(w, alto) };
            if (gris) l.ForeColor = G.C(160, 160, 176);
            return l;
        }
        public static Form Nueva(string titulo, int w, int h)
        {
            var f = new Form { Text = titulo, FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual };
            f.BackColor = Tema.Subir(Tema.F, 26); f.ForeColor = G.C(236, 236, 242); f.Font = G.Fnt("Segoe UI", 9); f.TopMost = App.Aj.Encima;
            f.ClientSize = new Size(w, h);
            Vestir(f, titulo);
            return f;
        }
        // ---- Vestir: las ventanas de Ajustes sin el marco gris de Windows, a juego con la skin (como las herramientas) ----
        public const int CabA = 46;
        /// cabecera de la skin (o su marco: Aero, Miku...), nombre de la ventana + el de la skin, X, se arrastra y Esc cierra.
        /// Se llama con la ventana ya hecha a tamaño base y antes de G.Escalar; al abrirse, baja los controles CabA y la alarga.
        public static void Vestir(Form f, string titulo)
        {
            f.FormBorderStyle = FormBorderStyle.None; f.KeyPreview = true;
            G.DobleBuffer(f);
            var x = HBoton.Nuevo("X", f.ClientSize.Width - 38, 9, 28, 28, () => f.Close(), 10); x.ForeColor = Tema.TC(255); x.Tag = "cabecera";
            f.Controls.Add(x);
            bool bajado = false;
            f.Load += (s, e) => Seguro(() =>
            {
                if (bajado) return; bajado = true;
                int d = (int)Math.Round(CabA * App.K);
                foreach (Control c in f.Controls) if (!Equals(c.Tag, "cabecera")) c.Top += d;
                f.ClientSize = new Size(f.ClientSize.Width, f.ClientSize.Height + d);
            });
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) f.Close(); };
            Point? arr = null;
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left && e.Y < CabA * App.K) arr = e.Location; };
            f.MouseMove += (s, e) => { if (arr != null && e.Button == MouseButtons.Left) { f.Left += e.X - arr.Value.X; f.Top += e.Y - arr.Value.Y; } };
            f.MouseUp += (s, e) => arr = null;
            f.Paint += (s, e) => Seguro(() =>
            {
                var g = e.Graphics; g.ScaleTransform(App.K, App.K);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float w = f.ClientSize.Width / App.K, h = f.ClientSize.Height / App.K;
                if (Tema.ConMarco) Tema.Marco(g, w, h, CabA); else Tema.Cabecera(g, w, CabA);
                var ac = Tema.TC(255);
                using (var pen = new Pen(Tema.TC(90), 1)) g.DrawLine(pen, 10, CabA, w - 10, CabA);
                using (var pen = new Pen(ac, 2)) g.DrawRectangle(pen, 1, 1, w - 2, h - 2);
                var (ft, ty) = Tema.FuenteNombre(g, titulo, w - 150);
                using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(ac)) using (var os = new SolidBrush(Tema.TC(140))) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
                {
                    g.DrawString(titulo, ft, Tema.PincelSombra(sombra), 14, ty + 2);
                    g.DrawString(titulo, ft, Tema.PincelNombre(br), 12, ty);
                    float wt = g.MeasureString(titulo, ft).Width;
                    if (12 + wt + 60 < w - 44) g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 12 + wt, 23);
                }
            });
        }

        // CenterScreen de c00lgui; si el panel está fuera de la pantalla (pruebas), se centra en el panel
        public static void Centrar(Form f, Form dueno = null)
        {
            var p = dueno ?? App.Panel;
            Rectangle area;
            if (p != null && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(p.Bounds))) area = dueno != null ? p.Bounds : Screen.FromControl(p).WorkingArea;
            else if (p != null) area = p.Bounds;
            else area = Screen.PrimaryScreen.WorkingArea;
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(area.Left + (area.Width - f.Width) / 2, area.Top + (area.Height - f.Height) / 2);
        }

        // ---- Aplicar-Ajustes ----
        public static double OpacidadBase => App.Panel != null ? App.Panel.OpacidadBase : 1.0;
        public static void Aplicar()
        {
            var p = App.Panel; if (p == null) return;
            if (VAj != null && !VAj.IsDisposed) VAj.TopMost = App.Aj.Encima;
            p.AplicarAjustesPanel();
            IniciarConWindows(App.Aj.Inicio);
        }

        // acceso directo en la carpeta Inicio de Windows. EXE_INICIO cambia la carpeta (las pruebas no tocan la real).
        public static string CarpetaInicio => Environment.GetEnvironmentVariable("EXE_INICIO") is string s && s.Length > 0 ? s : Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        public static void IniciarConWindows(bool si)
        {
            try
            {
                var lnk = Path.Combine(CarpetaInicio, "ASSISTENTE-O-NS.lnk");   // otro nombre que el de c00lgui, para no pisarse
                if (si)
                {
                    Directory.CreateDirectory(CarpetaInicio);
                    var t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t);
                    object a = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                    var ta = a.GetType();
                    var exe = Application.ExecutablePath;
                    ta.InvokeMember("TargetPath", BindingFlags.SetProperty, null, a, new object[] { exe });
                    ta.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, a, new object[] { App.Raiz });
                    ta.InvokeMember("Arguments", BindingFlags.SetProperty, null, a, new object[] { "--segundo-plano" });   // arranca escondido junto al reloj
                    ta.InvokeMember("Save", BindingFlags.InvokeMethod, null, a, null);
                }
                else if (File.Exists(lnk)) File.Delete(lnk);
            }
            catch { }
        }
    }
}
