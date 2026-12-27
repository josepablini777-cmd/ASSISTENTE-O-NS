// AJUSTES, lo del 26/12/2026: el buscador de ajustes (arriba de las secciones), Teclas y Copia de lo tuyo. Sigue en VentanaAjustes.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        // ---------- buscar un ajuste ----------
        class EnLista { public string Texto, Explica, Seccion; public Control Donde; }
        static readonly List<EnLista> indice = new List<EnLista>(); static string haciendo = "";
        static void Apuntar(string texto, string explica, Control donde) => indice.Add(new EnLista { Texto = texto, Explica = explica ?? "", Seccion = haciendo, Donde = donde });
        // palabras de la calle -> lo que pone en el ajuste
        static readonly (string dice, string es)[] Sinonimos = { ("silencio", "no molestar"), ("musica", "sonido"), ("letra grande", "tamaño"), ("zoom", "tamaño"), ("transparente", "opacidad"), ("atajo", "teclas"), ("hotkey", "teclas"), ("arrancar", "abrir al encender"), ("inicio de windows", "abrir al encender"), ("led", "luces"), ("rgb", "luces"), ("destellos", "epilepsia"), ("memoria", "ahorrar memoria"), ("backup", "copia"), ("actualizar", "version"), ("mascota", "barra"), ("microfono", "voz"), ("anuncios", "ublock"), ("tema", "skin") };
        public static TextBox CajaBusca; static System.Windows.Forms.Panel pagBusca; static string antesDeBuscar = "panel";
        public static List<string> Encontrados => pagBusca == null ? new List<string>() : pagBusca.Controls.OfType<Button>().Select(b => b.Text).ToList();
        static void PonerBuscador(Form f)
        {
            CajaBusca = new TextBox { Location = new Point(12, 14), Size = new Size(NavW, 24), BackColor = Tema.Subir(Tema.F, 40), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Segoe UI", 9.5) }; CajaBusca.HandleCreated += (s, e) => SendMessage(CajaBusca.Handle, 0x1501, (IntPtr)1, "Buscar un ajuste");
            pagBusca = new System.Windows.Forms.Panel { Location = new Point(PagX, 12), Size = new Size(PagW, PagH), BackColor = Tema.ConMarco ? Tema.F : Tema.Subir(Tema.F, 10), Visible = false, AutoScroll = true };
            CajaBusca.TextChanged += (s, e) => Seguro(BuscarAjuste); CajaBusca.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; pagBusca.Controls.OfType<Button>().FirstOrDefault()?.PerformClick(); } else if (e.KeyCode == Keys.Escape && CajaBusca.Text != "") { e.Handled = e.SuppressKeyPress = true; CajaBusca.Text = ""; } };
            f.Controls.Add(CajaBusca); f.Controls.Add(pagBusca);
        }
        static void BuscarAjuste()
        {
            var t = Temas.Llano(CajaBusca.Text.Trim()); foreach (Control c in pagBusca.Controls.Cast<Control>().ToList()) c.Dispose();
            if (t == "") { if (pagBusca.Visible) IrA(antesDeBuscar); return; }
            if (!pagBusca.Visible) { antesDeBuscar = seccion; foreach (var p in paginas.Values) p.Visible = false; foreach (var b in nav.Values) HBoton.Marcar(b, false); pagBusca.Visible = true; }
            var ps = new List<string> { t }; ps.AddRange(Sinonimos.Where(s => t.Length > 2 && s.dice.StartsWith(t)).Select(s => Temas.Llano(s.es)));
            int Nota_(EnLista x) { int mejor = 99; foreach (var q in ps) { var w = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); string a = Temas.Llano(x.Texto), b = a + " " + Temas.Llano(x.Explica) + " " + Temas.Llano(Secciones.FirstOrDefault(s => s.clave == x.Seccion).nombre ?? ""); if (a.StartsWith(q)) mejor = Math.Min(mejor, 0); else if (w.All(a.Contains)) mejor = Math.Min(mejor, 1); else if (w.All(b.Contains)) mejor = Math.Min(mejor, 2); } return mejor; }
            var l = indice.Select(x => (x, n: Nota_(x))).Where(y => y.n < 99).OrderBy(y => y.n).Take(9).ToList(); float K = App.K; int yy = 10; void Pon(Control c) { c.Scale(new SizeF(K, K)); pagBusca.Controls.Add(c); }
            if (l.Count == 0) Pon(new Label { Text = "No hay ningún ajuste con eso.", Location = new Point(16, 16), Size = new Size(PagW - 32, 24), ForeColor = Mando.Gris });
            foreach (var (x, _) in l)
            {
                var e = x; Pon(HBoton.Nuevo(Corto(e.Texto, 38), 16, yy, PagW - 150, 30, () => Ensenar(e), 9)); Pon(new Label { Text = Secciones.First(s => s.clave == e.Seccion).nombre, Location = new Point(PagW - 126, yy + 6), Size = new Size(110, 20), ForeColor = Mando.Gris, UseMnemonic = false }); yy += 38;
            }
        }
        static string Corto(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1).TrimEnd() + "…";
        /// lleva a su sección y lo señala un momento (sin parpadear)
        static void Ensenar(EnLista x)
        {
            CajaBusca.Text = ""; IrA(x.Seccion); var c = x.Donde; if (c == null || c.IsDisposed) return; var p = c.Parent; float K = App.K; var raya = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Bounds = new Rectangle((int)(5 * K), c.Top, (int)(5 * K), c.Height), Tag = "senal" }; p.Controls.Add(raya); raya.BringToFront();
            var t = new Timer { Interval = 2500 }; t.Tick += (s, e) => { t.Dispose(); if (!raya.IsDisposed) raya.Dispose(); }; t.Start(); if (c.CanFocus) c.Focus();
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);

        // ---------- teclas ----------
        /// una casilla que espera a que pulses la combinación
        class CajaTecla : Button
        {
            public Teclas.Tecla T; public Action<string> Elegida; public bool Espera;
            public CajaTecla() { FlatStyle = FlatStyle.Flat; Cursor = Cursors.Hand; }
            protected override bool IsInputKey(Keys k) => Espera || base.IsInputKey(k);
            protected override bool ProcessCmdKey(ref Message m, Keys k) { if (!Espera) return base.ProcessCmdKey(ref m, k); Pulsada(k); return true; }
            public void Pulsada(Keys k)
            {
                var c = k & Keys.KeyCode; if (c == Keys.ControlKey || c == Keys.Menu || c == Keys.ShiftKey || c == Keys.LWin || c == Keys.RWin) return; if (c == Keys.Escape) { Elegida(null); return; }
                bool f = c >= Keys.F1 && c <= Keys.F24, ctrl = (k & Keys.Control) != 0, alt = (k & Keys.Alt) != 0; if (!f && !ctrl && !alt && !(T.Clave.StartsWith("cro") && c >= Keys.NumPad0 && c <= Keys.Divide)) { Elegida("!Tiene que llevar Ctrl o Alt (o ser una F)."); return; } if (f && c == Keys.F12 && !ctrl && !alt) { Elegida("!F12 se la guarda Windows."); return; }
                Elegida((ctrl ? "Ctrl+" : "") + (alt ? "Alt+" : "") + ((k & Keys.Shift) != 0 ? "Mayús+" : "") + (c >= Keys.D0 && c <= Keys.D9 ? c.ToString().Substring(1) : c.ToString()));
            }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); if (Espera) Elegida(null); }
        }
        public static void PruebaTecla(string clave, Keys k) { var c = paginas["teclas"].Controls.OfType<CajaTecla>().First(x => x.T.Clave == clave); c.Espera = true; c.Pulsada(k); }
        static void PagTeclas()
        {
            Nota("Funcionan en cualquier sitio, también jugando. Pulsa una y luego la combinación que quieras.", 34);
            foreach (var t in Teclas.Todas)
            {
                var te = t; var n = new Label { Text = te.Nombre, Location = new Point(16, ajY + 6), Size = new Size(166, 22), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5), UseMnemonic = false }; pag.Controls.Add(n);
                var c = new CajaTecla { T = te, Location = new Point(184, ajY), Size = new Size(196, 30), BackColor = Tema.Subir(Tema.F, 40), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold), AccessibleName = te.Nombre }; c.FlatAppearance.BorderColor = Tema.TCL(20); Button x = null;
                Action leer = () => { if (c.Espera) return; var v = Teclas.Leer(te); c.Text = Teclas.Bonita(v); c.ForeColor = v == "" ? Mando.Gris : !Teclas.Va(te) ? Rojo : Color.White; if (x != null && x.Visible != (v != "")) x.Visible = v != ""; };
                c.Click += (s, e) => { c.Espera = true; c.Text = "pulsa las teclas…"; c.ForeColor = Amarillo; c.Focus(); };
                c.Elegida = v => Seguro(() => { c.Espera = false; if (v != null && v.StartsWith("!")) AvisoAj(v.Substring(1)); else if (v != null) AvisoAj(Teclas.Cambiar(te, v) ?? te.Nombre + ": " + Teclas.Bonita(v) + "."); leer(); });
                pag.Controls.Add(c); x = HBoton.Nuevo("✕", 388, ajY, 34, 30, () => { Teclas.Cambiar(te, ""); leer(); AvisoAj("Sin tecla."); }, 9); pag.Controls.Add(x); leer(); releer.Add(leer); deSerie.Add(() => { Teclas.Cambiar(te, (string)Serie(te.Campo)); leer(); }); Apuntar(te.Nombre + " (tecla)", "tecla atajo", c); ajY += 38;
            }
            pag.Controls.Add(new Label { Text = "Hablarme (órdenes de voz)", Location = new Point(16, ajY + 6), Size = new Size(166, 22), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5) }); pag.Controls.Add(new Label { Text = Teclas.Bonita(Voz.Tecla) + "  (fija)", Location = new Point(188, ajY + 6), Size = new Size(200, 22), ForeColor = Mando.Gris, Font = G.Fnt("Segoe UI", 9.5) }); ajY += 38;
            Nota("En rojo: esa tecla ya la usa otro programa. " + (Lab.Todo ? "La del portapapeles va cuando lo enciendes. " : "") + "Las de la letra, los clips y el traductor solo funcionan si los usas. AltGr cuenta como Ctrl+Alt: evita las que usas para escribir @ # €.", 66);
        }

        // ---------- copia de lo tuyo ----------
        public static string PruebaZip;
        static void PagCopia()
        {
            Nota("Tus ajustes, botones, horas de juego, canciones más escuchadas y estilos de letra, en un solo archivo. Guárdalo por si cambias de PC o se estropea algo.", 50);
            Botones2(("GUARDAR UNA COPIA", () =>
            {
                var z = PruebaZip; if (z == null) using (var d = new SaveFileDialog { FileName = Copia.NombreHoy, Filter = "Copia de c00lgui|*.zip", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }) { if (d.ShowDialog(VAj) != DialogResult.OK) return; z = d.FileName; }
                try { int n = Copia.Hacer(z); AvisoAj("Guardada, con " + n + " cosas dentro."); } catch (Exception ex) { App.Log("copia", ex); AvisoAj("No se ha podido: " + Red.Explicar(ex)); }
            }), ("RECUPERAR UNA COPIA", () => { var z = PruebaZip; if (z == null) using (var d = new OpenFileDialog { Filter = "Copia de c00lgui|*.zip" }) { if (d.ShowDialog(VAj) != DialogResult.OK) return; z = d.FileName; } var mal = Copia.Recuperar(z); if (mal != null) AvisoAj(mal); }));
            Nota("Al recuperar, c00lgui se cierra y se abre otra vez con todo puesto. Antes guarda cómo lo tenías, por si te arrepientes.", 34);
            var l = Poner(new Label { Size = new Size(PagW - 32, 40), ForeColor = Color.White, UseMnemonic = false }, 46); Action leer = () => { if (seccion != "copia") return; var s = Copia.Solas(); l.Text = "Además hago una sola cada semana" + (s.Count == 0 ? "." : ": la última, el " + s[0].LastWriteTime.ToString("d 'de' MMMM", new System.Globalization.CultureInfo("es-ES")) + "."); }; releer.Add(leer);
            Botones2(("Ver las de cada semana", () => { Directory.CreateDirectory(Copia.Dir); Listo.Abrir("explorer.exe", "\"" + Copia.Dir + "\""); }));
            Nota("No lleva lo privado: ni lo que hablas con los personajes, ni la clave de VirusTotal.", 34);
        }
    }
}
