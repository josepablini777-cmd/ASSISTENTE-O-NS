// =====================================================================
//  CALCULADORA CIENTÍFICA (26/12/2026; botón c00lgui:calculadora; la pidió el usuario). Las cuentas las hace Nucleo\Calculo.cs; esto es la ventana.
//  Se escribe con el teclado o con los botones y el resultado sale mientras escribes; Intro lo apunta en la lista de la derecha (un clic lo reutiliza).
//  INV = lo contrario (sen → asen, ln → eˣ, x² → x³...); HIP = hiperbólicas. Si la cuenta lleva una x, a la derecha sale su gráfica (rueda = acercar, arrastrar = mover).
//  Nada se guarda en el disco, menos si vas en grados o radianes (CalGrados).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class Calculadora
    {
        class Tecla { public string T, Pon, TInv, PonInv; public Action Hace; public Button B; }
        const int PW = 660, PH = 430, DX = 432, DY = 58, DW = 212, DH = 318;
        public static Form Ventana; public static TextBox Caja; static System.Windows.Forms.Panel dere; static Button bGra; static readonly List<Tecla> teclas = new List<Tecla>(); static Button bInv, bHip;
        public static readonly Calculo Cal = new Calculo(); public static readonly List<(string c, double v)> Hechas = new List<(string, double)>(); public static string Dice = ""; static string error = "", texto = "";
        static bool saliendo, inv, hip, nuevo, poniendo, grafica; static int baja, encima = -1;
        static double gx = 0, gz = 10; static Point? cogido; static double cogidoX; static Point raton = new Point(-1, -1); static string curva;

        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed) Hacer();
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Caja.Focus(); Caja.Select(Caja.TextLength, 0);
        }
        static void Hacer()
        {
            saliendo = false; teclas.Clear(); Cal.Grados = App.Aj.CalGrados; var f = VentanaHerr.Nueva("Calculadora", PW, PH, Pinta, () => saliendo);
            Caja = new TextBox { Location = new Point(16, 58), Size = new Size(404, 30), BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Consolas", 15), Text = texto, MaxLength = 2000, HideSelection = false };
            Caja.KeyPress += (s, e) => { if (e.KeyChar == '\r' || e.KeyChar == '=') { e.Handled = true; Igual(); return; } if (e.KeyChar < ' ') return; e.Handled = true; Mete(e.KeyChar == '*' ? "×" : e.KeyChar == '/' ? "÷" : e.KeyChar == '-' ? "−" : e.KeyChar == '.' ? "," : e.KeyChar.ToString()); };
            Caja.KeyDown += (s, e) => { if (e.KeyCode == Keys.Up && Hechas.Count > 0) { e.Handled = true; Pon(Hechas[Hechas.Count - 1].c); } else if (e.KeyCode == Keys.Back || e.KeyCode == Keys.Left || e.KeyCode == Keys.Right || e.KeyCode == Keys.Home) nuevo = false; };
            Caja.TextChanged += (s, e) => { if (!poniendo) nuevo = false; Mira(); }; f.Controls.Add(Caja);
            int x0 = 16, y0 = 144, w = 52, h = 34, px = 58, py = 39; void T(int c, int r, string t, string pon, string ti = null, string pi = null, Action hace = null, double tam = 10.5, int ancho = 1)
            { var k = new Tecla { T = t, Pon = pon, TInv = ti, PonInv = pi, Hace = hace }; k.B = HBoton.Nuevo(t, x0 + c * px, y0 + r * py, w + (ancho - 1) * px, h, () => { if (k.Hace != null) k.Hace(); else Mete(inv && k.PonInv != null ? k.PonInv : k.Pon); Caja.Focus(); }, tam); f.Controls.Add(k.B); teclas.Add(k); }
            void Memo(double q) { if (Vale(out double v)) { Cal.M += q * v; Mira(); } }
            T(0, 0, "GRADOS", null, hace: () => { Cal.Grados = !Cal.Grados; App.Aj.CalGrados = Cal.Grados; App.Aj.Guardar(); curva = null; Marcas(); Mira(); }, tam: 6.2); T(1, 0, "INV", null, hace: () => { inv = !inv; Marcas(); }, tam: 9); T(2, 0, "HIP", null, hace: () => { hip = !hip; Marcas(); }, tam: 9); bInv = teclas[1].B; bHip = teclas[2].B;
            T(3, 0, "MC", null, hace: () => { Cal.M = 0; Mira(); }, tam: 9); T(4, 0, "MR", "M", tam: 9); T(5, 0, "M+", null, hace: () => Memo(1), tam: 9); T(6, 0, "M−", null, hace: () => Memo(-1), tam: 9);
            T(0, 1, "sen", "sen("); T(1, 1, "cos", "cos("); T(2, 1, "tan", "tan("); T(3, 1, "(", "("); T(4, 1, ")", ")"); T(5, 1, "⌫", null, hace: Atras); T(6, 1, "C", null, hace: () => Pon(""));
            T(0, 2, "ln", "ln(", "eˣ", "e^("); T(1, 2, "log", "log(", "10ˣ", "10^("); T(2, 2, "√", "√(", "³√", "∛("); foreach (var (c, q) in new[] { (3, "7"), (4, "8"), (5, "9") }) T(c, 2, q, q, tam: 12); T(6, 2, "÷", "÷", tam: 13);
            T(0, 3, "x²", "²", "x³", "³"); T(1, 3, "xʸ", "^", "ʸ√x", "ʸ√("); T(2, 3, "x!", "!"); foreach (var (c, q) in new[] { (3, "4"), (4, "5"), (5, "6") }) T(c, 3, q, q, tam: 12); T(6, 3, "×", "×", tam: 13);
            T(0, 4, "π", "π"); T(1, 4, "e", "e"); T(2, 4, "%", "%"); foreach (var (c, q) in new[] { (3, "1"), (4, "2"), (5, "3") }) T(c, 4, q, q, tam: 12); T(6, 4, "−", "−", tam: 13);
            T(0, 5, "nCr", " nCr ", tam: 9.5); T(1, 5, "nPr", " nPr ", tam: 9.5); T(2, 5, "mod", " mod ", tam: 9); T(3, 5, "0", "0", tam: 12); T(4, 5, ",", ",", tam: 12); T(5, 5, "Ans", "Ans", tam: 9.5); T(6, 5, "+", "+", tam: 13);
            T(0, 6, "1/x", "⁻¹", tam: 9.5); T(1, 6, "|x|", "abs("); T(2, 6, "×10ˣ", "E", tam: 8.5); T(3, 6, "x", "x"); T(4, 6, "=", null, hace: Igual, tam: 13, ancho: 3);
            dere = VentanaHerr.Zona(DX, DY, DW, DH); dere.AutoScroll = false; dere.Cursor = Cursors.Hand; dere.Paint += (s, e) => { try { e.Graphics.ScaleTransform(App.K, App.K); e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; if (grafica) Curva(e.Graphics); else Lista(e.Graphics); } catch (Exception ex) { App.Log("calculadora", ex); } };
            dere.MouseWheel += (s, e) => Rueda(e.Delta, e.X / App.K); f.MouseWheel += (s, e) => { if (e.X > DX * App.K) Rueda(e.Delta, e.X / App.K - DX); }; Caja.MouseWheel += (s, e) => { if (!grafica) Rueda(e.Delta, 0); };
            dere.MouseDown += (s, e) => { if (grafica) { cogido = e.Location; cogidoX = gx; } }; dere.MouseUp += (s, e) => { cogido = null; if (!grafica && Fila(e.Y) is int k && k >= 0) { if (e.X > DW * App.K * .5 || e.Button == MouseButtons.Right) Mete(Calculo.Bonito(Hechas[k].v, false)); else Pon(Hechas[k].c); Caja.Focus(); } };
            dere.MouseMove += (s, e) => { raton = e.Location; if (grafica) { if (cogido != null) { gx = cogidoX - (e.X - cogido.Value.X) / App.K * 2 * gz / DW; curva = null; } dere.Invalidate(); } else { int k = Fila(e.Y); if (k != encima) { encima = k; dere.Invalidate(); } } }; dere.MouseLeave += (s, e) => { encima = -1; raton = new Point(-1, -1); dere.Invalidate(); }; f.Controls.Add(dere);
            bGra = HBoton.Nuevo("GRÁFICA", DX, 384, 102, 30, () => { grafica = !grafica; Marcas(); Caja.Focus(); }, 8.5); f.Controls.Add(bGra); f.Controls.Add(HBoton.Nuevo("BORRAR LISTA", DX + 110, 384, 102, 30, () => { Hechas.Clear(); baja = 0; dere.Invalidate(); Caja.Focus(); }, 8));
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; Marcas(); Mira(); VentanaHerr.Colocar(f);
        }
        static void Marcas()
        {
            foreach (var k in teclas) { var n = k.T; if (n == "sen" || n == "cos" || n == "tan") { k.Pon = (inv ? "a" : "") + n + (hip ? "h" : "") + "("; n = (inv ? "a" : "") + n + (hip ? "h" : ""); } else if (n == "GRADOS") n = Cal.Grados ? "GRADOS" : "RAD"; else if (inv && k.TInv != null) n = k.TInv; if (k.B.Text != n) k.B.Text = n; }
            HBoton.Marcar(bInv, inv); HBoton.Marcar(bHip, hip); HBoton.Marcar(bGra, grafica); dere.Invalidate();
        }
        static readonly string Opera = "+−×÷^²³!%";
        /// escribe donde está el cursor. Tras un «=», un número empieza otra cuenta y un signo sigue con el resultado (Ans: exacto, no lo redondeado)
        public static void Mete(string s)
        {
            if (nuevo) { var q = s.TrimStart(); if (Opera.IndexOf(q[0]) >= 0 || q == "⁻¹" || q == "E" || q.StartsWith("ʸ") || q.StartsWith("nCr") || q.StartsWith("nPr") || q.StartsWith("mod")) { Pon("Ans"); Caja.Select(Caja.TextLength, 0); if (q == "E") s = "×10^"; } else Pon(""); }
            nuevo = false; Caja.SelectedText = s;
        }
        static void Pon(string s) { nuevo = false; Caja.Text = s; Caja.Select(Caja.TextLength, 0); }
        static void Atras()
        {
            nuevo = false; if (Caja.SelectionLength == 0) { int a = Caja.SelectionStart; if (a == 0) return; var t = Caja.Text.Substring(0, a); int n = 1; var m = System.Text.RegularExpressions.Regex.Match(t, @"([a-z]+\d?\(|ʸ√\(|[√∛]\(|\^\(| (nCr|nPr|mod) |Ans|⁻¹)$"); if (m.Success) n = m.Length; Caja.Select(a - n, n); }
            Caja.SelectedText = "";
        }
        static bool Vale(out double v) { v = 0; try { v = nuevo ? Cal.Ans : Cal.Hacer(Caja.Text); return !Cal.UsaX; } catch (Calculo.Mal) { return false; } }
        /// el resultado mientras se escribe; los fallos solo se dicen al pulsar =
        static void Mira()
        {
            texto = Caja.Text; error = ""; if (!nuevo) { Dice = ""; if (texto.Trim() != "") try { double v = Cal.Hacer(texto); if (Cal.UsaX) { if (curva != texto) { if (!grafica) { grafica = true; Marcas(); } curva = null; } Dice = ""; } else Dice = Calculo.Bonito(v); } catch (Calculo.Mal) { if (ConX(texto)) { if (!grafica) { grafica = true; Marcas(); } curva = null; } } }
            Ventana?.Invalidate(); dere?.Invalidate();
        }
        static bool ConX(string t) { double a = Cal.X; try { foreach (var x in new[] { 1.37, -2.1, .4, 30 }) { Cal.X = x; try { Cal.Hacer(t); return Cal.UsaX; } catch (Calculo.Mal) { } } return false; } finally { Cal.X = a; } }
        public static void Igual()
        {
            if (nuevo || Caja.Text.Trim() == "") return; var t = Caja.Text.Trim(); if (ConX(t)) { grafica = true; curva = null; Marcas(); return; }
            try
            {
                double v = Cal.Hacer(t); int faltan = t.Count(c => c == '(') - t.Count(c => c == ')'); if (faltan > 0) t += new string(')', faltan); Hechas.Add((t, v)); if (Hechas.Count > 200) Hechas.RemoveAt(0); Cal.Ans = v; baja = 0; if (grafica) { grafica = false; Marcas(); }
                poniendo = true; nuevo = true; Dice = Calculo.Bonito(v); Caja.Text = Calculo.Bonito(v, false); poniendo = false; nuevo = true; Caja.Select(Caja.TextLength, 0);
            }
            catch (Calculo.Mal ex) { error = ex.Message; }
            Ventana.Invalidate(); dere.Invalidate();
        }
        static void Pinta(Graphics g)
        {
            var cf = Tema.Subir(Tema.F, 26); if (Caja.BackColor != cf) Caja.BackColor = cf;   // al cambiar de skin
            using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ro = new SolidBrush(Color.FromArgb(255, 150, 130))) using (var fp = G.FntP("Arial", 8.5)) using (var der = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap })
            {
                if (error != "") using (var fe = G.FntP("Arial", 12, FontStyle.Bold)) g.DrawString(error, fe, ro, new RectangleF(16, 100, 404, 24), der);
                else if (Dice != "") { float t = 22; while (true) { using (var fr = G.FntP("Arial", t, FontStyle.Bold)) { var s = "= " + Dice; if (t > 9 && g.MeasureString(s, fr).Width > 400) { t--; continue; } g.DrawString(s, fr, Brushes.White, new RectangleF(16, 94 + (22 - t) * .7f, 404, 40), der); break; } } }
                var abajo = nuevo && Calculo.Fraccion(Cal.Ans) is string q ? "= " + q : ""; g.DrawString(abajo, fp, gr, 16, 92); if (Cal.M != 0) g.DrawString("M = " + Calculo.Bonito(Cal.M), fp, gr, 16, 108);
            }
        }
        // ---------- la lista ----------
        const int FH = 40; static int Fila(int y) { int k = Hechas.Count - 1 - (int)((y / App.K + baja) / FH); return y >= 0 && k >= 0 && k < Hechas.Count ? k : -1; }
        static void Rueda(int d, double x) { if (grafica) { double en = gx + (x / DW * 2 - 1) * gz, k = d > 0 ? .8 : 1.25; if (gz * k < 1e-4 || gz * k > 1e6) return; gz *= k; gx = en - (x / DW * 2 - 1) * gz; curva = null; } else baja = Math.Max(0, Math.Min(Math.Max(0, Hechas.Count * FH - DH), baja - Math.Sign(d) * FH)); dere.Invalidate(); }
        static void Lista(Graphics g)
        {
            using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var fc = G.FntP("Consolas", 9)) using (var fr = G.FntP("Arial", 11, FontStyle.Bold)) using (var pen = new Pen(Tema.TC(70))) using (var br = new SolidBrush(Tema.TC(45))) using (var fp = G.FntP("Arial", 9)) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, Alignment = StringAlignment.Far })
            {
                if (Hechas.Count == 0) g.DrawString("Aquí se apuntan tus cuentas.\n\nClic a la izquierda: la vuelve a escribir. A la derecha: usa su resultado.\n\nCon una x (por ejemplo x²−3) sale su gráfica.", fp, gr, new RectangleF(8, 10, DW - 16, 200));
                for (int k = Hechas.Count - 1, y = -baja; k >= 0 && y < DH; k--, y += FH) { if (y < -FH) continue; if (k == encima) g.FillRectangle(br, 1, y, DW - 2, FH); g.DrawString(Hechas[k].c, fc, gr, new RectangleF(4, y + 4, DW - 8, 15), sf); g.DrawString("= " + Calculo.Bonito(Hechas[k].v), fr, Brushes.White, new RectangleF(4, y + 18, DW - 8, 20), sf); g.DrawLine(pen, 4, y + FH - 1, DW - 4, y + FH - 1); }
                g.DrawRectangle(pen, 0, 0, DW - 1, DH - 1);
            }
        }
        // ---------- la gráfica ----------
        static double[] ys; static double y1, y2; static bool trig; const int N = DW * 2;
        static double Vale(string t, double x) { double a = Cal.X; Cal.X = x; try { return Cal.Hacer(t); } catch (Calculo.Mal) { return double.NaN; } finally { Cal.X = a; } }
        static void Calcular()
        {
            var t = texto; if (curva == t) return; bool tr = ConX(t) && Cal.UsaTrig && Cal.Grados; if (tr != trig) { trig = tr; gx = 0; gz = tr ? 360 : 10; }   // en grados, de −360 a 360
            curva = t; ys = new double[N + 1]; for (int i = 0; i <= N; i++) ys[i] = Vale(t, gx - gz + 2 * gz * i / N); var l = ys.Where(v => !double.IsNaN(v)).OrderBy(v => v).ToList(); if (l.Count == 0) { y1 = -1; y2 = 1; return; }
            double a = l[(int)(l.Count * .03)], b = l[Math.Min(l.Count - 1, (int)(l.Count * .97))]; if (l[l.Count - 1] - l[0] < (b - a) * 3) { a = l[0]; b = l[l.Count - 1]; } if (b - a < 1e-9 * Math.Max(1, Math.Abs(a))) { a -= 1; b += 1; } double m = (b - a) * .12; y1 = a - m; y2 = b + m;
        }
        static double Paso(double ancho) { double p = Math.Pow(10, Math.Floor(Math.Log10(ancho / 5))), q = ancho / 5 / p; return trig && ancho == 2 * gz && gz >= 90 ? ancho >= 1440 ? Math.Ceiling(ancho / 1800) * 360 : ancho > 700 ? 180 : 90 : (q > 5 ? 10 : q > 2 ? 5 : q > 1 ? 2 : 1) * p; }
        static void Curva(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; float PX(double x) => (float)((x - gx + gz) / (2 * gz) * DW); float PY(double y) => (float)Math.Max(-5000, Math.Min(5000, DH - (y - y1) / (y2 - y1) * DH));
            using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var fp = G.FntP("Arial", 7.5)) using (var fb = G.FntP("Arial", 9)) using (var raya = new Pen(Tema.TC(40))) using (var eje = new Pen(Tema.TC(140))) using (var lin = new Pen(Color.White, 2) { LineJoin = LineJoin.Round })
            {
                if (texto.Trim() == "" || !ConX(texto)) { g.DrawString("Escribe una cuenta con x y sale aquí.\n\nPor ejemplo: x²−3   sen(x)   1÷x", fb, gr, new RectangleF(8, 10, DW - 16, 120)); g.DrawRectangle(raya, 0, 0, DW - 1, DH - 1); return; }
                Calcular(); double px = Paso(2 * gz), py = Paso(y2 - y1); for (double x = Math.Ceiling((gx - gz) / px) * px; x <= gx + gz; x += px) { g.DrawLine(raya, PX(x), 0, PX(x), DH); if (Math.Abs(x) > px / 2) g.DrawString(Calculo.Bonito(Math.Round(x / px) * px), fp, gr, PX(x) + 1, DH - 13); } for (double y = Math.Ceiling(y1 / py) * py; y <= y2; y += py) { g.DrawLine(raya, 0, PY(y), DW, PY(y)); if (PY(y) > 12 && PY(y) < DH - 14) g.DrawString(Calculo.Bonito(Math.Round(y / py) * py), fp, gr, 2, PY(y) - 12); }
                if (y1 < 0 && y2 > 0) g.DrawLine(eje, 0, PY(0), DW, PY(0)); if (gx - gz < 0 && gx + gz > 0) g.DrawLine(eje, PX(0), 0, PX(0), DH);
                var tr = new List<PointF>(); void Echa() { if (tr.Count > 1) g.DrawLines(lin, tr.ToArray()); tr.Clear(); }
                for (int i = 0; i <= N; i++) { if (double.IsNaN(ys[i])) { Echa(); continue; } if (i > 0 && !double.IsNaN(ys[i - 1]) && Math.Abs(ys[i] - ys[i - 1]) > (y2 - y1) * .7 && Math.Sign(ys[i]) != Math.Sign(ys[i - 1])) Echa(); tr.Add(new PointF(i * DW / (float)N, PY(ys[i]))); } Echa();
                if (raton.X >= 0 && cogido == null) { double x = gx - gz + 2 * gz * (raton.X / App.K) / DW; x = Math.Round(x / (gz / 100)) * (gz / 100); double y = Vale(texto, x); if (!double.IsNaN(y)) { using (var br = new SolidBrush(Tema.TC(255))) g.FillEllipse(br, PX(x) - 4, PY(y) - 4, 8, 8); string R(double v) => Calculo.Bonito(double.Parse(v.ToString("E3"))); var s = $"x = {R(x)}   y = {R(y)}"; using (var fo = new SolidBrush(Tema.F)) g.FillRectangle(fo, 1, 1, g.MeasureString(s, fb).Width + 6, 18); g.DrawString(s, fb, Brushes.White, 4, 3); } }
                g.DrawRectangle(raya, 0, 0, DW - 1, DH - 1);
            }
        }
        /// (pruebas)
        public static bool ConGrafica => grafica; public static void Tocar(string t) { var k = teclas.FirstOrDefault(x => x.B.Text == t); if (k == null) throw new Exception("no hay tecla " + t); k.B.PerformClick(); }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
