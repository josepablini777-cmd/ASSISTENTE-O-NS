// =====================================================================
//  La página «HowTo» de SeaDrive: el aspecto que tiene «Hablar» con ella (copia la web del videoclip «Top 10 Things To Do Before You Die»,
//  de YonKaGor). Hablar.cs manda (qué se dice, micro, IA); esto solo pinta y recoge clics.
//  - El buscador de la cabecera es donde se escribe. Cada cosa que dices = un paso numerado del artículo, con su respuesta y su dibujo.
//  - Caja «Newsletter» del pie = cómo te llamas (Nombre, en Obedecer.cs).
//  - Piezas recortadas del vídeo en skins\seadrive\howto\ (las hace herramientas_port\RecortarHowTo.cs); SeaDrive = sus sprites de barra\.
//  - Lo quieto (cabecera, pie, patrón) se guarda ya a su tamaño y solo se repinta la columna de la derecha: gasta muy poco. Escondida, se para.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public class PaginaHowTo : PaginaHablar
    {
        const int Cab = 56, Cuerpo = 68, ColX = 72, ColW = 535, PieH = 58; int Pie => H - PieH;
        internal static readonly Color Verde = Color.FromArgb(141, 181, 97), VerdeOsc = Color.FromArgb(63, 79, 53), VerdeRaya = Color.FromArgb(120, 163, 80), VerdeCla = Color.FromArgb(205, 232, 160), Crema = Color.FromArgb(207, 221, 180), Papel = Color.FromArgb(252, 254, 247), Rayita = Color.FromArgb(203, 222, 178), Tinta = Color.FromArgb(38, 48, 38), Tinta2 = Color.FromArgb(68, 84, 62), Rojo = Color.FromArgb(226, 52, 66);
        Bitmap cab, pie, tejido; int patW, patH; readonly TextBox nombre; readonly Articulo art; int apuntado, contenta, parpadeo = 3000, hablaHasta; string dijo = "";

        static readonly string[] Pistas = { "tener estabilidad mental…", "pagar el alquiler…", "dejar los juegos gacha…", "ser feliz…", "saltar al siguiente vídeo…", "cerrar 47 pestañas…", "dormir ocho horas…", "beber agua de vez en cuando…" };

        public PaginaHowTo(int alto) : base(alto, Papel, 80, Cuerpo)
        {
            Texto = new Caja { Pista = App.Azar(Pistas), ColorPista = Color.FromArgb(214, 232, 184), Location = new Point(150, 16), Size = new Size(316, 24), BorderStyle = BorderStyle.None, BackColor = Verde, ForeColor = Color.White, Font = G.Fnt("Segoe UI", 12.5), MaxLength = 1000 }; Controls.Add(Texto);
            Texto.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Hablar.Enviar(); } else if (e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown) { e.SuppressKeyPress = true; art.Mover(e.KeyCode == Keys.PageUp ? -260 : 260); } }; Texto.MouseWheel += (s, e) => art.Mover(-e.Delta / 2f);
            nombre = new Caja { Pista = "tu nombre", ColorPista = Color.FromArgb(150, 160, 140), Location = new Point(726, Pie + 32), Size = new Size(126, 18), BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = Tinta, Font = G.Fnt("Segoe UI", 9.5), MaxLength = 24, Text = Nombre.Es, TabStop = false }; Controls.Add(nombre);
            nombre.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Apuntar(); } };
            art = new Articulo(this) { Location = new Point(ColX, Cuerpo), Size = new Size(ColW, Pie - 12 - Cuerpo) }; Controls.Add(art);
            Z(480, 13, 60, 30, "", "lupa", () => { if (Cerebro.Pensando) Cerebro.Callar(); else Hablar.Enviar(); }); Z(548, 13, 44, 30, "", "micro", Hablar.PulsarMicro);
            int cx = 612; foreach (var (t, w, a) in new (string, int, Action)[] { ("NUEVA", 84, Hablar.Nuevo), ("MEME", 80, () => { if (!Cerebro.Pensando) _ = Hablar.Decir("Mándame un meme."); }), ("AYUDA", 84, Hablar.Ayuda), ("CERRAR", 100, () => Hide()) }) { Z(cx, 0, w, Cab, t, "menu", a, null); cx += w; }
            Z(860, Pie + 27, 84, 24, "Apuntarme", "osc", Apuntar); Z(168, Pie + 31, 112, 20, "Guardar charla", "guardar", Hablar.AlternarGuardar); Z(290, Pie + 31, 96, 20, "Abrir carpeta", "pie", Apuntes.Abrir); Z(396, Pie + 31, 106, 20, "Respuesta mala", "mala", Hablar.Mala); for (int i = 0; i < 5; i++) { int n = i; Z(16 + i * 27.3f, Pie + 30, 22, 22, "", "red", () => Hablar.Suelta(Redes[n])); }
            Z(668, 150, 220, 330, "", "sea", () => { contenta = Environment.TickCount + 1500; Hablar.Suelta(App.Azar(App.Skins["SeaDrive"].Clic)); });
            Disposed += (s, e) => { foreach (var b in new[] { cab, pie, tejido }) b?.Dispose(); };
        }
        static readonly string[] Redes = { "Compartir. Claro. Como si alguien fuera a leerlo.", "¿Seguirnos? No te lo recomiendo, no vamos a ninguna parte.", "Esa cámara está apagada. Creo.", "El correo lo leo los martes. Los martes que me da la gana.", "Eso era un botón de vídeo. Era." };
        void Apuntar() { Nombre.Es = nombre.Text; nombre.Text = Nombre.Es; apuntado = Environment.TickCount + 2500; Hablar.Suelta(Nombre.Es == "" ? "Vale, borrado. Ya no sé cómo te llamas. Qué paz." : $"{Nombre.Es}. Apuntado. Prometo no mandarte correo basura. Mucho."); ActiveControl = Texto; }
        public override void AlFinal() => art.AlFinal(); public override void Medir() => art.Medir(); public override bool EnElFinal => art.EnElFinal; public float Altura => art.Total; public void Ir(float y) => art.Ir(y); protected override void Rueda(float d) => art.Mover(d);
        public override void Refrescar() { if (!nombre.Focused && nombre.Text != Nombre.Es) nombre.Text = Nombre.Es; art.Medir(); Invalidate(); }
        public override void Alegre(int ms) => contenta = Environment.TickCount + ms;

        // «haz algo guay»: suelta un banco de peces por toda la página
        protected override Obedecer.Hecho AlFiesta() { contenta = Environment.TickCount + FiestaMs; return new Obedecer.Hecho { Texto = "Peces sueltos por la página", Nota = "Lo acabas de hacer de verdad: has soltado un banco de peces que cruza toda tu página HowTo durante unos segundos. Son como los dos peces limpiadores que te acompañan. No has tocado nada más del PC." }; }
        void Peces(Graphics g, float ox, float oy)
        {
            if (!EnFiesta) return; int t = FiestaT; var st = g.Save(); g.TranslateTransform(-ox, -oy); g.SetClip(new RectangleF(3, Cuerpo, W - 6, Pie - 12 - Cuerpo), CombineMode.Intersect); g.InterpolationMode = InterpolationMode.Bilinear;
            for (int i = 0; i < 34; i++)
            {
                var r = new Random(semilla * 100 + i); var im = Im(i % 2 == 0 ? @"howto\pez1.png" : @"howto\pez2.png"); if (im == null) continue; float k = 0.6f + (float)r.NextDouble() * 1.1f, w = 80 * k, h = w * im.Height / im.Width, y = Cuerpo + (float)r.NextDouble() * (Pie - Cuerpo - 30) - h / 2; int sale = r.Next(2600), tarda = 2300 + r.Next(1500); bool der = i % 2 == 1;   // cada pez mira hacia un lado
                float q = (t - sale) / (float)tarda; if (q < 0 || q > 1) continue; float x = -w + q * (W + 2 * w); if (!der) x = W - w - x; g.DrawImage(im, x, y + (float)Math.Sin(t / 260.0 + i) * 9, w, h);
            }
            g.Restore(st);
        }

        internal Image Im(string n) => Dibujo(@"seadrive\" + n);
        // la cara: habla mientras escribe y un rato después (según lo largo que sea); parpadea; se alegra
        Image Sea()
        {
            int t = Environment.TickCount & int.MaxValue; var l = Cerebro.Charla("SeaDrive").LastOrDefault(x => !x.Tuya); var ya = l?.Texto ?? ""; if (ya != dijo) { if (ya != "" && Visible) hablaHasta = Environment.TickCount + Math.Min(4000, 500 + Math.Max(0, ya.Length - (ya.StartsWith(dijo) ? dijo.Length : 0)) * 45); dijo = ya; }
            bool habla = Environment.TickCount - hablaHasta < 0 && t / 140 % 2 == 0, feliz = Environment.TickCount - contenta < 0; var cara = feliz ? "feliz" : t % 4300 < 160 ? "cerrados" : "normal"; var n = (t / 260 % 4).ToString("00"); return Im($@"barra\{cara}{(habla ? "-habla" : "")}_{n}.png") ?? Im($@"barra\normal_{n}.png");
        }
        int ultima; protected override void Anima()
        {
            Invalidate(new Rectangle(G.Z(622), G.Z(Cuerpo), ClientSize.Width - G.Z(622), G.Z(Pie - 10 - Cuerpo))); Invalidate(new Rectangle(0, G.Z(Cuerpo), G.Z(58), G.Z(Pie - 10 - Cuerpo))); if (Cerebro.Pensando) art.Invalidate(); if (Hablar.Grabando) Invalidate(new Rectangle(G.Z(546), G.Z(10), G.Z(50), G.Z(36)));
            if (Environment.TickCount - ultima > 1000) { ultima = Environment.TickCount; Invalidate(new Rectangle(G.Z(160), G.Z(Pie), G.Z(500), G.Z(PieH))); }
        }

        // ---------- dibujo ----------
        void Preparar()
        {
            cab = Hoja(W, Cuerpo, g =>
            {
                g.FillRectangle(Brushes.White, 0, 0, W, Cuerpo); Tapiz(g, Im(@"howto\verde.png"), new RectangleF(0, 0, W, Cab), 0.5f); Tapiz(g, Im(@"howto\verde.png"), new RectangleF(0, Cab + 6, W, 6), 0.5f); var l = Im(@"howto\logo.png"); if (l != null) g.DrawImage(l, 20, 12, 121, 33);
                using (var p = new Pen(Color.White, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, 148, 43, 468, 42.4f); using (var p = new Pen(VerdeRaya, 5)) foreach (var z in zonas.Where(x => x.Clase == "menu")) g.DrawLine(p, z.R.X, 0, z.R.X, Cab);
            });
            pie = Hoja(W, PieH + 12, g => { g.FillRectangle(Brushes.White, 0, 0, W, PieH + 12); Tapiz(g, Im(@"howto\verde.png"), new RectangleF(0, 0, W, 6), 0.5f); Tapiz(g, Im(@"howto\verde.png"), new RectangleF(0, 12, W, PieH), 0.5f); var l = Im(@"howto\logo.png"); if (l != null) g.DrawImage(l, 16, 20, 73, 20); var r = Im(@"howto\redes.png"); if (r != null) g.DrawImage(r, 15, 42, 134, 24); Relleno(g, Color.White, new RectangleF(720, 39, 136, 24), 3); });
            // el patrón ya a su tamaño: así moverlo cuesta poquísimo
            var im = Im(@"howto\patron.png"); if (im != null) { patW = G.Z(im.Width / 2f); patH = G.Z(im.Height / 2f); tejido = new Bitmap(patW, patH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(tejido)) { g.Clear(Papel); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(im, new Rectangle(0, 0, patW, patH)); } }
        }
        protected override void Pinta(Graphics g, Rectangle clip)
        {
            if (cab == null) Preparar(); int t = Environment.TickCount & int.MaxValue; g.Clear(Papel);
            if (tejido != null) { int dy = (int)(t / 70 % patH); for (int y = G.Z(Cuerpo) - dy; y < G.Z(Pie); y += patH) for (int x = 0; x < ClientSize.Width; x += patW) if (clip.IntersectsWith(new Rectangle(x, y, patW, patH))) g.DrawImageUnscaled(tejido, x, y); }
            var est = g.Save(); g.ScaleTransform(K, K); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var b = new SolidBrush(Crema)) g.FillRectangle(b, ColX - 1, Cuerpo, ColW + 2, Pie - Cuerpo); g.FillRectangle(Brushes.White, ColX - 14, Cuerpo, 14, Pie - Cuerpo); g.FillRectangle(Brushes.White, ColX + ColW, Cuerpo, 15, Pie - Cuerpo); using (var b = new SolidBrush(Rayita)) { g.FillRectangle(b, ColX - 13, Cuerpo, 5, Pie - Cuerpo); g.FillRectangle(b, ColX + ColW + 8, Cuerpo, 5, Pie - Cuerpo); }
            // ella y sus peces
            float suelo = Pie - 26; var s = Sea(); if (s != null)
            {
                float q = Math.Max(1, (float)Math.Floor(3.4f * K)) / K, sw = s.Width * q, sh = s.Height * q, sx = 778 - sw / 2, salto = Environment.TickCount - contenta < 0 ? (float)Math.Abs(Math.Sin(t / 130.0)) * 8 : 0; var gs = g.Save(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(s, sx, suelo - sh - salto, sw, sh); g.Restore(gs);
                zonas.First(z => z.Clase == "sea").R = new RectangleF(sx, suelo - sh, sw, sh); g.InterpolationMode = InterpolationMode.HighQualityBicubic; var p1 = Im(@"howto\pez1.png"); var p2 = Im(@"howto\pez2.png"); float b1 = (float)Math.Sin(t / 700.0) * 5, b2 = (float)Math.Sin(t / 850.0 + 2) * 6;
                if (p1 != null) g.DrawImage(p1, 846 + (float)Math.Sin(t / 1900.0) * 6, suelo - sh * 0.48f + b1, 78, 38); if (p2 != null) g.DrawImage(p2, 640 + (float)Math.Sin(t / 2300.0) * 7, suelo - sh * 0.25f + b2, 81, 42);
            }
            g.Restore(est); g.DrawImageUnscaled(cab, 0, 0); g.DrawImageUnscaled(pie, 0, G.Z(Pie - 12)); g.ScaleTransform(K, K); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var fm = G.FntP("Segoe UI", 10.5)) using (var fp = G.FntP("Segoe UI", 9)) using (var fs = G.FntP("Segoe UI", 9, FontStyle.Underline)) using (var fn = G.FntP("Segoe UI", 10)) using (var bl = new SolidBrush(Color.White)) using (var os = new SolidBrush(VerdeOsc)) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var iz = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                foreach (var z in zonas)
                {
                    bool en = z == encima;
                    if (z.Clase == "menu") { if (en) using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(b, z.R.X + 3, 0, z.R.Width - 5, Cab); using (var b = new SolidBrush(Color.White)) g.DrawString(z.Txt, fm, b, new RectangleF(z.R.X + 2, 0, z.R.Width, Cab), ce); }
                    else if (z.Clase == "osc") { bool ya = Environment.TickCount - apuntado < 0; Relleno(g, en ? Color.FromArgb(86, 106, 74) : VerdeOsc, z.R, 4); g.DrawString(ya ? "¡Hecho!" : z.Txt, fp, bl, z.R, ce); }
                    else if (z.Clase == "guardar" || z.Clase == "pie" || z.Clase == "mala") { float tx = z.R.X; if (z.Clase == "guardar") { var q = new RectangleF(z.R.X + 1, z.R.Y + 3, 12, 12); Relleno(g, Color.White, q, 2); if (Apuntes.Activo) using (var p = new Pen(VerdeOsc, 2.2f)) g.DrawLines(p, new[] { new PointF(q.X + 2.5f, q.Y + 6), new PointF(q.X + 5, q.Y + 9), new PointF(q.X + 10, q.Y + 3) }); tx += 16; } g.DrawString(z.Txt, en ? fs : fp, os, tx, z.R.Y); }
                    else if (z.Clase == "red" && en) using (var p = new Pen(Color.White, 2)) g.DrawEllipse(p, z.R);

                    if (z.Clase == "lupa" || z.Clase == "micro") Relleno(g, z.Clase == "micro" && Hablar.Grabando ? Rojo : en ? Color.FromArgb(222, 243, 186) : VerdeCla, z.R, 4); float cx = z.R.X + z.R.Width / 2, cy = z.R.Y + z.R.Height / 2;
                    if (z.Clase == "lupa") { if (Cerebro.Pensando) g.FillRectangle(os, cx - 6, cy - 6, 12, 12); else using (var p = new Pen(en ? VerdeOsc : Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawEllipse(p, cx - 9, cy - 10, 13, 13); g.DrawLine(p, cx + 2.5f, cy + 1.5f, cx + 9, cy + 8); } }
                    if (z.Clase == "micro") { var c = Hablar.Grabando ? Color.White : en ? VerdeOsc : Color.White; float ni = Hablar.Grabando ? Math.Min(1, Micro.Nivel * 2) : 0; using (var p = new Pen(c, 1.8f)) using (var b = new SolidBrush(c)) using (var ca = Redondo(new RectangleF(cx - 3.5f, cy - 11, 7, 13), 3.4f)) { g.FillPath(b, ca); g.DrawArc(p, cx - 7, cy - 8, 14, 13, 0, 180); g.DrawLine(p, cx, cy + 5, cx, cy + 9); g.DrawLine(p, cx - 4, cy + 9, cx + 4, cy + 9); g.FillRectangle(b, z.R.X + 3, z.R.Bottom - 3 - (z.R.Height - 6) * ni, 3, (z.R.Height - 6) * ni); } }
                }
                g.DrawString("¿Cómo te llamo?", fn, os, 718, Pie + 7); g.DrawString(Hablar.Estado(), fn, os, new RectangleF(168, Pie + 8, 250, 20), iz); g.DrawString("Es una IA en tu PC: a veces se inventa cosas.", fp, os, new RectangleF(420, Pie + 10, 290, 18), iz); g.DrawString(Hablar.Privado, fp, os, new RectangleF(512, Pie + 31, 202, 18), iz);
                using (var p = new Pen(VerdeOsc, 2)) g.DrawRectangle(p, 1, 1, W - 2, H - 2);
            }
            Peces(g, 0, 0);
        }

        // ---------- el artículo: la charla ----------
        class Articulo : Rollo
        {
            readonly PaginaHowTo P; readonly List<Trozo> l = new List<Trozo>(); Bitmap fondo;
            class Trozo { public float Y, H, HT; public Cerebro.Linea L; public int N; }
            const float Mx = 25, TX = 66; float Ancho => An - Mx - 30;
            public Articulo(PaginaHowTo p) : base(p) { P = p; }
            protected override void Dispose(bool d) { if (d) fondo?.Dispose(); base.Dispose(d); }
            static Font F(string q) => q == "t" ? G.FntP("Segoe UI", 14, FontStyle.Bold) : q == "h" ? G.FntP("Segoe UI", 9, FontStyle.Bold) : G.FntP("Segoe UI", 11);
            const float FotoW = 340; static SizeF Foto(Image i) { float k = Math.Min(FotoW / i.Width, 255f / i.Height); return new SizeF(i.Width * k, i.Height * k); }
            Image Dib(Cerebro.Linea x) => x.Dibujo == "" || x.Texto == "" ? null : P.Im(@"howto\" + x.Dibujo + ".jpg");
            // puede ocupar varias líneas (el teléfono 024 tiene que leerse entero)
            float AltoH(Graphics g, Obedecer.Hecho h) { using (var f = F("h")) return Math.Max(26, g.MeasureString(h.Texto, f, (int)(Ancho - 24)).Height + 10); }
            public override void Medir()
            {
                l.Clear(); float y = 54; int n = 0; using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) using (var ft = F("t")) using (var fx = F("x"))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias; foreach (var x in Cerebro.Charla("SeaDrive").ToList())
                    {
                        var z = new Trozo { L = x, Y = y }; if (x.Tuya) { z.N = ++n; if (n > 1 || y > 60) { y += 12; z.Y = y; } z.HT = Math.Max(35, g.MeasureString(x.Texto, ft, (int)(An - TX - 26)).Height + 4); z.H = z.HT + 4; }
                        else { z.HT = x.Texto == "" ? 26 : g.MeasureString(x.Texto, fx, (int)(Ancho - (x.Mal ? 28 : 0))).Height; z.H = z.HT + 8 + x.Hechos.Where(h => h.Texto != "").Sum(h => AltoH(g, h)); var i = Dib(x); if (i != null) z.H += Foto(i).Height + 14; }
                        l.Add(z); y += z.H;
                    }
                }
                Medido(y + 16);
            }
            protected override void Pinta(Graphics g)
            {
                if (fondo == null) fondo = Hoja(An, Vh, q => { q.Clear(Crema); Tapiz(q, P.Im(@"howto\crema.png"), new RectangleF(0, 0, An, Vh), 0.5f); }); g.DrawImageUnscaled(fondo, 0, 0); g.ScaleTransform(K, K); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                g.TranslateTransform(0, -y0); Pixel(g, "Información para:", Mx, 14, 2, Verde); Pixel(g, Nombre.Es != "" ? Nombre.Es : "alguien que no se ha presentado", Mx, 31, 2, VerdeOsc);
                using (var ft = F("t")) using (var fx = F("x")) using (var fh = F("h")) using (var ti = new SolidBrush(Tinta)) using (var t2 = new SolidBrush(Tinta2)) using (var ro = new SolidBrush(Rojo)) using (var ve = new SolidBrush(Color.FromArgb(70, 120, 45))) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    foreach (var z in l)
                    {
                        if (z.Y + z.H < y0 - 10 || z.Y > y0 + Vh) continue; var x = z.L; float y = z.Y;
                        if (x.Tuya) { var c = new RectangleF(Mx - 3, y, 35, 35); Relleno(g, Verde, c, 5); using (var fn = G.FntP("Segoe UI", z.N > 99 ? 10 : 15, FontStyle.Bold)) g.DrawString(z.N.ToString(), fn, Brushes.White, new RectangleF(c.X - 6, c.Y, c.Width + 13, c.Height + 1), ce); g.DrawString(x.Texto, ft, ti, new RectangleF(TX, y + 4, An - TX - 26, z.HT + 10)); continue; }
                        foreach (var h in x.Hechos) if (h.Texto != "") { using (var p = new Pen(h.Bien ? ve.Color : Rojo, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) if (h.Bien) g.DrawLines(p, new[] { new PointF(Mx + 4, y + 10), new PointF(Mx + 8, y + 14), new PointF(Mx + 15, y + 5) }); else { g.DrawLine(p, Mx + 5, y + 5, Mx + 14, y + 14); g.DrawLine(p, Mx + 14, y + 5, Mx + 5, y + 14); } g.DrawString(h.Texto, fh, h.Bien ? ve : ro, new RectangleF(Mx + 22, y + 1, Ancho - 24, AltoH(g, h))); y += AltoH(g, h); }
                        // «escribiendo»: la barra verde del vídeo
                        bool vivo = Cerebro.Pensando && z == l[l.Count - 1]; if (x.Texto == "") { if (vivo) using (var b = new SolidBrush(Verde)) g.FillRectangle(b, Mx + 3, y + 3, 26 + (float)(1 + Math.Sin(Environment.TickCount / 260.0)) * 40, 18); continue; }
                        if (x.Mal) using (var p = new Pen(Rojo, 4)) { g.DrawLine(p, Mx + 3, y + 5, Mx + 17, y + 17); g.DrawLine(p, Mx + 17, y + 5, Mx + 3, y + 17); }
                        var r = new RectangleF(Mx + (x.Mal ? 28 : 0), y, Ancho - (x.Mal ? 28 : 0), z.HT + 8); g.DrawString(x.Texto, fx, x.Mal ? ro : t2, r);
                        if (vivo) using (var sf = new StringFormat()) { sf.SetMeasurableCharacterRanges(new[] { new CharacterRange(x.Texto.Length - 1, 1) }); var u = g.MeasureCharacterRanges(x.Texto, fx, r, sf)[0].GetBounds(g); if (u.Width > 0) using (var b = new SolidBrush(Verde)) g.FillRectangle(b, u.Right + 2, u.Y + 1, Math.Min(34, An - u.Right - 24), u.Height - 2); }
                        if (x.Mala) using (var p = new Pen(Rojo, 3)) g.DrawLine(p, Mx - 9, y + 3, Mx - 9, y + z.HT);
                        var i = Dib(x); if (i != null) { var s = Foto(i); var ri = new RectangleF(Mx, y + z.HT + 10, s.Width, s.Height); using (var p = Redondo(ri, 5)) using (var t = new TextureBrush(i, WrapMode.Clamp)) { t.TranslateTransform(ri.X, ri.Y); t.ScaleTransform(ri.Width / i.Width, ri.Height / i.Height); g.FillPath(t, p); } }
                    }
                g.TranslateTransform(0, y0); Barra(g, Verde, 3); P.Peces(g, ColX, Cuerpo);
            }
            /// letras de píxeles gordos, como el «Here's information for:»
            internal static void Pixel(Graphics g, string t, float x, float y, int q, Color c)
            {
                using (var f = new Font("Verdana", 9, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new Bitmap(240, 14)) { using (var h = Graphics.FromImage(b)) using (var p = new SolidBrush(c)) { h.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; h.DrawString(t, f, p, -1, 0); } var s = g.Save(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; float z = Math.Max(1, (float)Math.Round(q * 0.75f * K)) / K; g.DrawImage(b, (float)Math.Round(x * K) / K, (float)Math.Round(y * K) / K, b.Width * z, b.Height * z); g.Restore(s); }
            }
        }
    }
}
