// =====================================================================
//  La terminal roja de c00lgui: el aspecto que tiene «Hablar» con él. Ojo: habla el PANEL (c00lgui), no c00lkidd; su ficha está en lore\personajes\c00lgui.md.
//  - Abajo se escribe, como en una consola. Lo que hace en el PC sale con [ OK ] o [FALLO].
//  - «cls», «ayuda», «guardar» y «exit» son de la ventana: no van a la IA (Orden).
//  - Al contestar, el título tiembla un momento (con el modo epilepsia, no).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    public class PaginaTerminal : PaginaHablar
    {
        const int Cab = 46, PieH = 94; int Pie => H - PieH; internal const string Quien = "c00lgui";
        internal static readonly Color Rojo = Color.FromArgb(255, 48, 48), Vivo = Color.FromArgb(255, 0, 0), Oscuro = Color.FromArgb(96, 0, 0), Apagado = Color.FromArgb(205, 84, 84), Raya = Color.FromArgb(22, 0, 0), Claro = Color.FromArgb(255, 214, 214), Ambar = Color.FromArgb(255, 176, 60);
        readonly Consola con; int glitch; string dijo = ""; bool pensaba; internal static Font Mono(float t, FontStyle e = FontStyle.Regular) => G.FntP("Consolas", t, e);
        static string Yo { get { var n = Nombre.Es != "" ? Regex.Replace(Nombre.Es.ToLowerInvariant(), @"\s+", "_") : "tu"; return (n.Length > 14 ? n.Substring(0, 14).TrimEnd('_', '.') : n) + "@c00lgui:~$"; } }

        public PaginaTerminal(int alto) : base(alto, Color.Black, 90, Cab)
        {
            Texto = new Caja { Pista = App.Azar(new[] { "escribe algo. no muerdo. es un panel.", "pídeme música, un vídeo, abrir algo…", "\"ayuda\" si te pierdes", "hackea algo. o di hola." }), ColorPista = Oscuro, Size = new Size(500, 22), Location = new Point(180, Pie + 13), BorderStyle = BorderStyle.None, BackColor = Color.Black, ForeColor = Color.White, Font = G.Fnt("Consolas", 12), MaxLength = 1000 }; Controls.Add(Texto);
            Texto.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Hablar.Enviar(); } else if (e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown) { e.SuppressKeyPress = true; con.Mover(e.KeyCode == Keys.PageUp ? -260 : 260); } }; Texto.MouseWheel += (s, e) => con.Mover(-e.Delta / 2f);
            con = new Consola(this) { Location = new Point(12, Cab + 6), Size = new Size(W - 24, Pie - Cab - 14) }; Controls.Add(con);
            Z(W - 40, 9, 28, 28, "X", "menu", Hide); Z(W - 138, 9, 90, 28, "AYUDA", "menu", Hablar.Ayuda); Z(W - 236, 9, 90, 28, "NUEVA", "menu", Hablar.Nuevo);
            Z(W - 122, Pie + 6, 108, 34, "ENVIAR", "enviar", () => { if (Cerebro.Pensando) Cerebro.Callar(); else Hablar.Enviar(); }); Z(W - 190, Pie + 6, 60, 34, "MICRO", "micro", Hablar.PulsarMicro);
            Z(16, Pie + 62, 172, 24, "guardar charla", "guardar", Hablar.AlternarGuardar); Z(196, Pie + 62, 126, 24, "abrir carpeta", "pie", Apuntes.Abrir); Z(330, Pie + 62, 148, 24, "respuesta mala", "mala", Hablar.Mala);
        }
        public override void AlFinal() => con.AlFinal(); public override void Medir() => con.Medir(); public override bool EnElFinal => con.EnElFinal; protected override void Rueda(float d) => con.Mover(d); public float Altura => con.Total; public void Ir(float y) => con.Ir(y);
        public override void Refrescar()
        {
            using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) using (var f = Mono(12)) { int x = (int)(24 + g.MeasureString(Yo, f).Width); Texto.SetBounds(G.Z(x), G.Z(Pie + 13), G.Z(W - 202 - x), Texto.Height); } con.Medir(); Invalidate();
        }
        public override bool Orden(string t)
        {
            switch (t.Trim().ToLowerInvariant()) { case "cls": case "clear": case "reset": Hablar.Nuevo(); return true; case "help": case "ayuda": case "/ayuda": case "/?": Hablar.Ayuda(); return true; case "guardar": case "save": Hablar.AlternarGuardar(); return true; case "exit": case "quit": Hide(); return true; }
            return base.Orden(t);
        }
        protected override void Anima()
        {
            var u = Cerebro.Charla(Quien).LastOrDefault(x => !x.Tuya)?.Texto ?? ""; if (!App.Aj.Epilepsia && (pensaba && !Cerebro.Pensando || !Cerebro.Pensando && u != dijo)) glitch = 5; pensaba = Cerebro.Pensando; dijo = u;
            if (glitch > 0) { glitch--; Invalidate(new Rectangle(0, 0, G.Z(330), G.Z(Cab))); } if (Cerebro.Pensando) con.Invalidate(); if (Hablar.Grabando) Invalidate(new Rectangle(G.Z(W - 194), G.Z(Pie), G.Z(70), G.Z(44)));
            int t = Environment.TickCount / 1000; if (t != seg) { seg = t; Invalidate(new Rectangle(0, G.Z(Pie + 56), ClientSize.Width, G.Z(38))); }
        }
        int seg;
        // se «hackea» a sí mismo: llueve código rojo por la terminal y al panel le da su glitch de siempre
        protected override Obedecer.Hecho AlFiesta()
        {
            glitch = App.Aj.Epilepsia ? 0 : 60; if (!App.Aj.Epilepsia && App.Panel is VentanaPanel p && !p.IsDisposed && !p.Escondido && !p.Ocupado && p.SkinNombre == Quien) p.Glitch(14, null);
            return new Obedecer.Hecho { Texto = "c00lgui.exe hackeado por c00lgui.exe", Nota = "Lo acabas de hacer de verdad: te has hackeado a ti mismo. Por la terminal llueve código rojo unos segundos y luego todo vuelve a su sitio. No has tocado nada más del PC." };
        }
        static readonly string[] Gotas = { "c00lkidd", "team c00lkidd", "GRANTED", "0xDEADBEEF", "payload", "bypass", "127.0.0.1", "jk", "PWNED", "gui.exe", "too easy", "0110100" };
        void Lluvia(Graphics g, float w, float h)
        {
            if (!EnFiesta) return; int t = FiestaT; float a = Math.Min(1, Math.Min(t / 500f, (FiestaMs - t) / 900f)); using (var b = new SolidBrush(Color.FromArgb((int)(205 * a), 0, 0, 0))) g.FillRectangle(b, 0, 0, w, h);
            using (var f = Mono(12, FontStyle.Bold)) using (var ca = new SolidBrush(Color.FromArgb((int)(255 * a), 255, 210, 210))) for (int c = 0; c * 17 < w; c++)
            {
                var r = new Random(semilla * 1000 + c); string s = Gotas[r.Next(Gotas.Length)] + "  " + Gotas[r.Next(Gotas.Length)]; float v = 0.10f + (float)r.NextDouble() * 0.16f, largo = s.Length * 16 + h, y = (t * v + (float)r.NextDouble() * largo) % largo;
                for (int i = 0; i < s.Length; i++) { float yy = y - i * 16; if (yy < -16 || yy > h) continue; if (i == 0) g.DrawString(s[s.Length - 1].ToString(), f, ca, c * 17, yy); else using (var b = new SolidBrush(Color.FromArgb((int)(a * Math.Max(50, 255 - i * 11)), 255, 30, 30))) g.DrawString(s[s.Length - 1 - i].ToString(), f, b, c * 17, yy); }
            }
        }
        /// c00lgui dice varias cosas seguidas: cada «> » en su renglón
        internal static string Renglones(string t) => Regex.Replace(t, @"(?<=[.!?…:)""»]) > ", "\n> ");
        internal static void Lineas(Graphics g, float w, float h, float desde = 0) { using (var p = new Pen(Raya, 1)) for (float y = desde; y < h; y += 4) g.DrawLine(p, 0, y, w, y); }
        internal static void Titulo(Graphics g, string t, float x, float y, float tam, int temblor)
        {
            using (var f = G.FntP("Arial Black", tam, FontStyle.Bold)) using (var so = new SolidBrush(Color.FromArgb(110, 0, 0))) using (var ro = new SolidBrush(Vivo)) using (var ci = new SolidBrush(Color.FromArgb(150, 0, 255, 255))) using (var bl = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
            { if (temblor > 0) { g.DrawString(t, f, ci, x + App.Rnd.Next(-temblor, temblor + 1), y); g.DrawString(t, f, bl, x + App.Rnd.Next(-temblor, temblor + 1), y + App.Rnd.Next(-1, 2)); } g.DrawString(t, f, so, x + 2, y + 2); g.DrawString(t, f, ro, x + (temblor > 0 ? App.Rnd.Next(-1, 2) : 0), y); }
        }
        protected override void Pinta(Graphics g, Rectangle clip)
        {
            g.Clear(Color.Black); g.ScaleTransform(K, K); g.TextRenderingHint = TextRenderingHint.AntiAlias; Lineas(g, W, H, Cab + 2); using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, 0, 0, W, Cab); using (var p = new Pen(Vivo, 2)) { g.DrawLine(p, 0, Cab, W, Cab); g.DrawRectangle(p, 1, 1, W - 2, H - 2); }
            Titulo(g, Quien, 12, 4, 19, glitch); using (var f = Mono(10)) using (var fe = Mono(12)) using (var fb = Mono(10.5f, FontStyle.Bold)) using (var ap = new SolidBrush(Apagado)) using (var ro = new SolidBrush(Rojo)) using (var ne = new SolidBrush(Color.Black)) using (var bl = new SolidBrush(Color.White)) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var iz = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString("terminal · team c00lkidd join today!", f, ap, 150, 18);
                // donde se escribe
                var caja = new RectangleF(14, Pie + 6, W - 14 - 196, 34); g.FillRectangle(ne, caja); using (var p = new Pen(Rojo, 1)) g.DrawRectangle(p, caja.X, caja.Y, caja.Width, caja.Height); g.DrawString(Yo, fe, ro, 20, Pie + 12);
                foreach (var z in zonas)
                {
                    bool en = z == encima, graba = z.Clase == "micro" && Hablar.Grabando, on = z.Clase == "guardar" && Apuntes.Activo; if (z.Clase == "guardar" || z.Clase == "pie" || z.Clase == "mala") { g.DrawString(z.Clase == "guardar" ? (on ? "[x] " : "[ ] ") + z.Txt : "[" + z.Txt + "]", f, en ? bl : on ? ro : ap, z.R.X, z.R.Y + 4); continue; }
                    g.FillRectangle(graba || en ? ro : ne, z.R); using (var p = new Pen(Rojo, 1)) g.DrawRectangle(p, z.R.X, z.R.Y, z.R.Width, z.R.Height); g.DrawString(z.Clase == "enviar" && Cerebro.Pensando ? "PARAR" : z.Txt, fb, graba || en ? ne : ro, z.R, ce);
                    if (graba) { float ni = Math.Min(1, Micro.Nivel * 2) * (z.R.Width - 6); g.FillRectangle(bl, z.R.X + 3, z.R.Bottom - 6, ni, 3); }
                }
                g.DrawString("estado: " + Hablar.Estado().ToLowerInvariant(), f, Cerebro.Jugando ? Brushes.Orange : ap, new RectangleF(16, Pie + 46, 520, 17), iz); using (var de = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap }) { g.DrawString("ia en tu pc. a veces se inventa cosas.", f, ap, new RectangleF(W - 460, Pie + 46, 446, 17), de); g.DrawString(Hablar.Privado.ToLowerInvariant(), f, ap, new RectangleF(W - 460, Pie + 66, 446, 17), de); }
            }
        }

        class Consola : Rollo
        {
            class Trozo { public float Y, H; public Cerebro.Linea L; } readonly List<Trozo> l = new List<Trozo>(); const float Mx = 8; float Ancho => An - Mx - 26;
            static string Arranque => "c00lgui [versión " + EstaVersion.Num + "]  (c) team c00lkidd. ningún derecho reservado.\nia: local · internet: no hace falta · antivirus: llorando\nescribe \"ayuda\" para ver lo que hago. \"cls\" para borrar las pruebas.";
            readonly PaginaTerminal T; public Consola(PaginaTerminal p) : base(p) { T = p; BackColor = Color.Black; }
            static string De(Cerebro.Linea x) => x.Tuya ? Yo + " " + x.Texto : x.Mal ? "[FALLO] " + x.Texto : Renglones(x.Texto.StartsWith(">") || x.Texto == "" ? x.Texto : "> " + x.Texto); static string DeH(Obedecer.Hecho h) => (h.Bien ? "[ OK ] " : "[FALLO] ") + h.Texto;
            float Alto(Graphics g, Font f, string t) => t == "" ? 20 : g.MeasureString(t, f, (int)Ancho).Height;
            public override void Medir()
            {
                l.Clear(); using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) using (var f = Mono(11.5f)) { g.TextRenderingHint = TextRenderingHint.AntiAlias; float y = 8 + Alto(g, f, Arranque) + 14; foreach (var x in Cerebro.Charla(Quien).ToList()) { if (x.Tuya) y += 10; float h = Alto(g, f, De(x)) + 3 + x.Hechos.Where(q => q.Texto != "").Sum(q => Alto(g, f, DeH(q)) + 2); l.Add(new Trozo { Y = y, H = h, L = x }); y += h; } Medido(y + 12); }
            }
            protected override void Pinta(Graphics g)
            {
                g.Clear(Color.Black); g.ScaleTransform(K, K); g.TextRenderingHint = TextRenderingHint.AntiAlias; Lineas(g, An, Vh, 2); g.TranslateTransform(0, -y0);
                using (var f = Mono(11.5f)) using (var ap = new SolidBrush(Apagado)) using (var ro = new SolidBrush(Rojo)) using (var bl = new SolidBrush(Color.White)) using (var cl = new SolidBrush(Claro)) using (var am = new SolidBrush(Ambar))
                {
                    if (y0 < 90) g.DrawString(Arranque, f, ap, new RectangleF(Mx, 8, Ancho, 200)); int t = Environment.TickCount & int.MaxValue;
                    foreach (var z in l)
                    {
                        if (z.Y + z.H < y0 - 10 || z.Y > y0 + Vh) continue; var x = z.L; float y = z.Y; foreach (var h in x.Hechos) if (h.Texto != "") { float a = Alto(g, f, DeH(h)); g.DrawString(DeH(h), f, h.Bien ? cl : am, new RectangleF(Mx, y, Ancho, a + 4)); y += a + 2; }
                        bool vivo = Cerebro.Pensando && z == l[l.Count - 1]; var s = De(x); var r = new RectangleF(Mx, y, Ancho, z.Y + z.H - y + 6);
                        if (x.Texto == "") { if (vivo) { int n = t / 180 % 9; g.DrawString("> " + (Cerebro.Listo ? "pensando" : "arrancando") + " [" + new string('■', n) + new string('·', 8 - n) + "]", f, ap, Mx, y); } continue; }
                        if (x.Tuya) { g.DrawString(Yo, f, ap, Mx, y); g.DrawString(new string(' ', Yo.Length + 1) + x.Texto, f, bl, r); } else g.DrawString(s, f, x.Mal ? am : x.Local ? ap : ro, r);
                        if (x.Mala) using (var p = new Pen(Ambar, 2)) g.DrawLine(p, 2, y + 2, 2, z.Y + z.H - 3);
                        if (vivo) using (var sf = new StringFormat()) { sf.SetMeasurableCharacterRanges(new[] { new CharacterRange(s.Length - 1, 1) }); var u = g.MeasureCharacterRanges(s, f, r, sf)[0].GetBounds(g); if (u.Width > 0) g.FillRectangle(ro, u.Right + 2, u.Y + 1, 9, u.Height - 3); }
                    }
                }
                g.TranslateTransform(0, y0); Barra(g, Vivo, 0); T.Lluvia(g, An, Vh);
            }
        }
    }
}
