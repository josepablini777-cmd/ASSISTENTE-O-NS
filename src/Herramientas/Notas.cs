// =====================================================================
//  NOTAS (26/12/2026; botón c00lgui:notas; en el buscador: «nota comprar pan»). Papelitos de colores en la pantalla: se arrastran, se estiran por la esquina y se guardan solos.
//  La ventana Notas los enseña todos, los esconde o los saca a la vez. Las tareas: una línea que empieza por «- » lleva casilla (Ctrl+Intro la marca).
//  Borrar una no la pierde: va a «quitadas» y RECUPERAR trae la última. Todo en notas.json, en este PC. Pruebas: EXE_LAB_DIR.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Notas
    {
        public class Nota { public string Id = Guid.NewGuid().ToString("N").Substring(0, 10), Texto = "", Color = "FFE27A"; public int X = -1, Y = -1, W = 230, H = 180; public bool Abierta = true, Encima = true; public long Cambio; }
        public class Todo_ { public List<Nota> Notas = new List<Nota>(), Quitadas = new List<Nota>(); }
        static readonly string[] Colores = { "FFE27A", "A8E6A1", "9AD4FF", "FFB3C7", "D9C2FF", "FFFFFF", "FFB870" };
        static Todo_ todo; public static Todo_ Todo => todo ??= Leer(); static string Ruta => Lab.Ruta("notas.json"); static Timer guarda; static readonly Dictionary<string, Papel> papeles = new Dictionary<string, Papel>(); public static IEnumerable<Form> Papeles => papeles.Values;
        static Todo_ Leer() { try { if (File.Exists(Ruta)) { var t = new JavaScriptSerializer { MaxJsonLength = 50000000 }.Deserialize<Todo_>(File.ReadAllText(Ruta, Encoding.UTF8)); if (t?.Notas != null) { t.Quitadas ??= new List<Nota>(); return t; } } } catch (Exception ex) { App.Log("notas", ex); try { File.Copy(Ruta, Ruta + ".roto", true); } catch { } } return new Todo_(); }
        public static void Guardar() { guarda?.Stop(); try { Directory.CreateDirectory(Path.GetDirectoryName(Ruta)); App.Escribir(Ruta, new[] { new JavaScriptSerializer { MaxJsonLength = 50000000 }.Serialize(Todo) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("notas", ex); } }
        static void Luego() { if (guarda == null) { guarda = new Timer { Interval = 700 }; guarda.Tick += (s, e) => { Guardar(); Refrescar(); }; } guarda.Stop(); guarda.Start(); }

        public static void AlArrancar() { foreach (var n in Todo.Notas.Where(n => n.Abierta).ToList()) Sacar(n, false); }
        public static Nota Nueva(string texto = "") { var n = new Nota { Texto = texto, Color = Colores[Todo.Notas.Count % (Colores.Length - 2)], Cambio = DateTime.Now.Ticks }; Todo.Notas.Add(n); Guardar(); Sacar(n, texto == ""); Refrescar(); return n; }
        public static void Sacar(Nota n, bool foco)
        {
            n.Abierta = true; if (papeles.TryGetValue(n.Id, out var p) && !p.IsDisposed) { if (foco) p.Activate(); return; } p = papeles[n.Id] = new Papel(n); p.Foco = foco; p.Show(); if (foco) p.Escribir();
        }
        public static void Esconder(Nota n) { n.Abierta = false; if (papeles.TryGetValue(n.Id, out var p)) { papeles.Remove(n.Id); p.Dispose(); } Guardar(); Refrescar(); }
        public static void Quitar(Nota n) { Esconder(n); Todo.Notas.Remove(n); if (n.Texto.Trim() != "") { Todo.Quitadas.Add(n); while (Todo.Quitadas.Count > 30) Todo.Quitadas.RemoveAt(0); } Guardar(); Refrescar(); }
        public static void Recuperar() { if (Todo.Quitadas.Count == 0) return; var n = Todo.Quitadas.Last(); Todo.Quitadas.Remove(n); Todo.Notas.Add(n); Guardar(); Sacar(n, false); Refrescar(); }

        class Papel : Form
        {
            readonly Nota n; public readonly TextBox T; Point? cog; bool listo; public bool Foco; const int CAB = 22; static int Z(double v) => G.Z(v);
            protected override bool ShowWithoutActivation => !Foco; protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; c.ClassStyle |= 0x20000; return c; } }
            public Papel(Nota n)
            {
                this.n = n; Text = "Nota"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = n.Encima; StartPosition = FormStartPosition.Manual; KeyPreview = true; DoubleBuffered = true; MinimumSize = new Size(Z(130), Z(90)); ClientSize = new Size(Z(n.W), Z(n.H));
                T = new TextBox { Multiline = true, BorderStyle = BorderStyle.None, AcceptsReturn = true, AcceptsTab = true, Font = G.Fnt("Segoe UI", 10.5), Text = n.Texto.Replace("\r\n", "\n").Replace("\n", "\r\n"), WordWrap = true }; T.Font = new Font(T.Font.FontFamily, T.Font.Size * App.K, T.Font.Style, T.Font.Unit); Controls.Add(T); T.TextChanged += (s, e) => { n.Texto = T.Text; n.Cambio = DateTime.Now.Ticks; Barras(); Luego(); };
                T.KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Marcar(); } else if (e.Control && e.KeyCode == Keys.A) T.SelectAll(); else if (e.Control && e.KeyCode == Keys.N) { e.SuppressKeyPress = true; Nueva(); } };
                var pr = App.Panel != null && App.Panel.Left < -4000; if (n.X == -1 && n.Y == -1) { var w = Screen.PrimaryScreen.WorkingArea; int i = papeles.Count % 6; n.X = w.Right - Width - Z(30 + i * 26); n.Y = w.Top + Z(60 + i * 30); } Location = pr ? new Point(-5000, 100) : new Point(n.X, n.Y);
                if (!pr && !Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(new Rectangle(Left, Top, Width, Z(CAB))))) { var w = Screen.PrimaryScreen.WorkingArea; Location = new Point(w.Right - Width - 30, w.Top + 60); }   // estaba en una pantalla que ya no está
                Pinta(); Encaja(); listo = true;
            }
            public void Escribir() { Activate(); T.Focus(); T.SelectionStart = T.TextLength; }
            void Pinta() { BackColor = T.BackColor = LetraPintor.Hex(n.Color); T.ForeColor = Color.FromArgb(35, 32, 28); Invalidate(true); }
            void Encaja() { T.SetBounds(Z(9), Z(CAB + 3), ClientSize.Width - Z(14), ClientSize.Height - Z(CAB + 12)); Barras(); }
            void Barras() { using (var g = CreateGraphics()) { bool larga = TextRenderer.MeasureText(g, T.Text + "x", T.Font, new Size(Math.Max(1, T.Width - Z(8)), 0), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height > T.Height; var q = larga ? ScrollBars.Vertical : ScrollBars.None; if (T.ScrollBars != q) { int a = T.SelectionStart; T.ScrollBars = q; T.SelectionStart = a; } } }
            /// «- » ↔ «✔ » en la línea del cursor
            void Marcar() { int l = T.GetLineFromCharIndex(T.SelectionStart), a = T.Text.LastIndexOf('\n', Math.Max(0, Math.Min(T.SelectionStart, T.TextLength) - 1)) + 1; if (T.TextLength == 0) return; if (T.SelectionStart == 0) a = 0; var r = T.Text.Substring(a); int s = T.SelectionStart; T.Text = T.Text.Substring(0, a) + (r.StartsWith("- ") ? "✔ " + r.Substring(2) : r.StartsWith("✔ ") ? "- " + r.Substring(2) : "- " + r); T.SelectionStart = Math.Min(T.TextLength, r.StartsWith("- ") || r.StartsWith("✔ ") ? s : s + 2); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.ScaleTransform(App.K, App.K); float w = ClientSize.Width / App.K, h = ClientSize.Height / App.K; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; using (var b = new SolidBrush(Color.FromArgb(28, 0, 0, 0))) g.FillRectangle(b, 0, 0, w, CAB);
                using (var f = G.FntP("Segoe MDL2 Assets", 9)) using (var b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) { g.DrawString("\uE710", f, b, 5, 5); g.DrawString("\uE790", f, b, 25, 5); g.DrawString(n.Encima ? "\uE841" : "\uE718", f, b, 45, 5); g.DrawString("\uE74D", f, b, w - 40, 5); g.DrawString("\uE921", f, b, w - 20, 5); }
                using (var p = new Pen(Color.FromArgb(90, 0, 0, 0), 1)) for (int i = 4; i <= 10; i += 3) g.DrawLine(p, w - i, h - 2, w - 2, h - i);
            }
            int seguro;
            protected override void OnMouseDown(MouseEventArgs e)
            {
                float x = e.X / App.K, y = e.Y / App.K, w = ClientSize.Width / App.K; if (e.Button != MouseButtons.Left) return;
                if (y < CAB) { if (x < 22) { Nueva(); return; } if (x < 42) { n.Color = Colores[(Array.IndexOf(Colores, n.Color) + 1) % Colores.Length]; Pinta(); Luego(); return; } if (x < 62) { n.Encima = TopMost = !n.Encima; Invalidate(); Luego(); return; } if (x > w - 22) { Esconder(n); return; } if (x > w - 43) { if (T.TextLength > 0 && unchecked(App.Ahora - seguro) > 2500) { seguro = App.Ahora; T.BackColor = Color.FromArgb(255, 190, 180); var t = new Timer { Interval = 2500 }; t.Tick += (s, a) => { t.Dispose(); if (!IsDisposed) Pinta(); }; t.Start(); return; } Quitar(n); return; } }
                cog = e.Location; Capture = true;
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                bool esq = e.X > ClientSize.Width - Z(14) && e.Y > ClientSize.Height - Z(12); Cursor = esq || estira ? Cursors.SizeNWSE : e.Y < Z(CAB) ? Cursors.SizeAll : Cursors.Default; if (cog == null) return; if (esq && !mueve) estira = true; else if (!estira) mueve = true;
                if (estira) ClientSize = new Size(Math.Max(MinimumSize.Width, e.X + 4), Math.Max(MinimumSize.Height, e.Y + 4)); else Location = new Point(Left + e.X - cog.Value.X, Top + e.Y - cog.Value.Y);
            }
            bool estira, mueve; protected override void OnMouseUp(MouseEventArgs e) { if (cog != null && (estira || mueve)) { n.X = Left; n.Y = Top; n.W = (int)Math.Round(ClientSize.Width / App.K); n.H = (int)Math.Round(ClientSize.Height / App.K); Luego(); } cog = null; estira = mueve = false; }
            protected override void OnResize(EventArgs e) { base.OnResize(e); if (listo) { Encaja(); Invalidate(); } }
        }

        // ---------- la ventana ----------
        const int NW = 520, NH = 470; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel hoja; static Button bRec, bVer;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Notas", NW, NH, Pinta, () => saliendo); f.Controls.Add(HBoton.Nuevo("NOTA NUEVA", 16, 58, 150, 32, () => Nueva(), 9.5)); bVer = HBoton.Nuevo("", 176, 58, 160, 32, () => { bool alg = Todo.Notas.Any(n => n.Abierta); foreach (var n in Todo.Notas.ToList()) if (alg) Esconder(n); else Sacar(n, false); Guardar(); Refrescar(); }, 9); bRec = HBoton.Nuevo("RECUPERAR LA ÚLTIMA", 346, 58, 158, 32, Recuperar, 8.5); f.Controls.Add(bVer); f.Controls.Add(bRec);
                hoja = VentanaHerr.Zona(16, 104, NW - 32, NH - 146); hoja.Paint += Lista; hoja.MouseClick += (s, e) => { int i = (int)((e.Y / App.K - hoja.AutoScrollPosition.Y / App.K) / FILA); if (i < 0 || i >= Todo.Notas.Count) return; var n = Todo.Notas[i]; if (n.Abierta) Esconder(n); else { Sacar(n, false); Guardar(); Refrescar(); } }; hoja.Cursor = Cursors.Hand; f.Controls.Add(hoja);
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; hoja = null; } }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        const int FILA = 46;
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed || hoja == null) return; bool alg = Todo.Notas.Any(n => n.Abierta); bVer.Text = alg ? "ESCONDERLAS TODAS" : "SACARLAS TODAS"; HBoton.Marcar(bVer, false, Todo.Notas.Count == 0); HBoton.Marcar(bRec, false, Todo.Quitadas.Count == 0); hoja.AutoScrollMinSize = new Size(0, (int)(Todo.Notas.Count * FILA * App.K)); hoja.Invalidate(); }
        static void Pinta(Graphics g) { using (var fp = G.FntP("Arial", 8.5)) using (var gr = new SolidBrush(VentanaHerr.Gris)) g.DrawString("Clic: sacarla o esconderla. En el papelito, «- » delante hace una tarea y Ctrl+Intro la tacha.", fp, gr, 14, NH - 32); }
        static void Lista(object o, PaintEventArgs e)
        {
            var g = e.Graphics; g.TranslateTransform(0, hoja.AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float w = hoja.ClientSize.Width / App.K; int y = 0;
            using (var f = G.FntP("Arial", 9.5)) using (var fp = G.FntP("Arial", 8)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var pe = new Pen(Tema.TC(60), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                if (Todo.Notas.Count == 0) g.DrawString("No tienes ninguna. Pulsa NOTA NUEVA, o escribe en el buscador «nota comprar pan».", f, gr, new RectangleF(4, 8, w - 8, 40));
                foreach (var n in Todo.Notas) { using (var b = new SolidBrush(LetraPintor.Hex(n.Color))) g.FillRectangle(b, 4, y + 8, 22, 28); var t = System.Text.RegularExpressions.Regex.Replace(n.Texto, @"\s+", " ").Trim(); g.DrawString(t == "" ? "(vacía)" : t.Length > 200 ? t.Substring(0, 200) : t, f, Brushes.White, new RectangleF(36, y + 6, w - 130, 32), sf); g.DrawString(n.Abierta ? "en pantalla" : "escondida", fp, gr, w - 78, y + 15); g.DrawLine(pe, 0, y + FILA - 1, w, y + FILA - 1); y += FILA; }
            }
        }
        public static void CerrarTodo() { if (guarda != null && guarda.Enabled) Guardar(); foreach (var p in papeles.Values.ToList()) try { p.Dispose(); } catch { } papeles.Clear(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
