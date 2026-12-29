// Las skins que hace la persona (estilo 'mia'; ver Nucleo\MisSkins.cs). Fondo() y Foto() son los únicos que pintan: el panel, la vista previa de la ventana, la ficha del vault y la entrada salen iguales.
// La foto va suelta (recortada), con marco o redonda; se mueve un poco, da un salto al tocarla y, si hay foto hablando, abre y cierra la boca mientras escribe.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("mia")]
    public class Mia : Estilo
    {
        MisSkins.Una u; MisSkins.Colores col; Bitmap fondo; float fondoK; int boca;
        MisSkins.Una U { get { if (u == null) { u = MisSkins.De(P.SkinNombre) ?? new MisSkins.Una(); col = MisSkins.DeUna(u); } return u; } }
        public override void Salir() { fondo?.Dispose(); fondo = null; }
        public override bool TextoHover => true;

        // ---------- pintar (z = el sitio, a tamaño base) ----------
        public static void Fondo(Graphics g, MisSkins.Una u, Image foto, RectangleF z)
        {
            var c = MisSkins.DeUna(u); var st = g.Save(); g.SetClip(z, CombineMode.Intersect);
            using (var b = new LinearGradientBrush(RectangleF.Inflate(z, 1, 1), MisSkins.Mezcla(c.F, c.C, 0.12), MisSkins.Mezcla(c.F, c.C, 0.5), 90f)) g.FillRectangle(b, z);
            using (var t = new SolidBrush(Color.FromArgb(46, c.Letra))) using (var t2 = new SolidBrush(Color.FromArgb(70, c.C)))
                switch (u.Dibujo)
                {
                    case "puntos": for (int f = 0; f * 18 < z.Height + 18; f++) for (int x = 0; x * 22 < z.Width + 22; x++) g.FillEllipse(t, z.X + x * 22 + f % 2 * 11 - 3, z.Y + f * 18 - 3, 7, 7); break;
                    case "rayas": using (var p = new Pen(Color.FromArgb(34, c.Letra), 13)) for (float x = -z.Height; x < z.Width + 30; x += 34) g.DrawLine(p, z.X + x, z.Bottom + 10, z.X + x + z.Height + 20, z.Y - 10); break;
                    case "cuadros": for (int f = 0; f * 26 < z.Height; f++) for (int x = f % 2; x * 26 < z.Width; x += 2) g.FillRectangle(t, z.X + x * 26, z.Y + f * 26, 26, 26); break;
                    case "estrellas": case "corazones":
                        var r = new Random(7); for (int i = 0; i < 26; i++) { float s = 7 + (float)r.NextDouble() * 13, x = z.X + (i % 7 + (float)r.NextDouble()) * z.Width / 7, y = z.Y + (i / 7 + (float)r.NextDouble()) * z.Height / 4; using (var p = u.Dibujo == "estrellas" ? Estrella(x, y, s) : Corazon(x, y, s)) g.FillPath(i % 3 == 0 ? t2 : t, p); }
                        break;
                    case "foto":
                        if (foto == null) break;   // su propia foto, tan borrosa que solo quedan los colores
                        using (var m = new Bitmap(14, 9)) { using (var h = Graphics.FromImage(m)) { h.Clear(c.F); h.InterpolationMode = InterpolationMode.HighQualityBilinear; h.PixelOffsetMode = PixelOffsetMode.HighQuality; float k = Math.Max(14f / foto.Width, 9f / foto.Height), w = foto.Width * k, a = foto.Height * k; h.DrawImage(foto, (14 - w) / 2, (9 - a) / 2, w, a); } var im = g.InterpolationMode; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(m, z.X - z.Width * 0.08f, z.Y - z.Height * 0.12f, z.Width * 1.16f, z.Height * 1.24f); g.InterpolationMode = im; }
                        using (var v = new SolidBrush(Color.FromArgb(70, c.F))) g.FillRectangle(v, z); break;
                }
            g.Restore(st);
        }
        static GraphicsPath Estrella(float x, float y, float s) { var p = new PointF[10]; for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 == 0 ? s : s * 0.45; p[i] = new PointF(x + (float)(Math.Cos(a) * r), y + (float)(Math.Sin(a) * r)); } var g = new GraphicsPath(); g.AddPolygon(p); return g; }
        static GraphicsPath Corazon(float x, float y, float s) { var g = new GraphicsPath(); g.AddBezier(x, y + s * 0.8f, x - s * 1.5f, y - s * 0.1f, x - s * 0.7f, y - s * 1.1f, x, y - s * 0.35f); g.AddBezier(x, y - s * 0.35f, x + s * 0.7f, y - s * 1.1f, x + s * 1.5f, y - s * 0.1f, x, y + s * 0.8f); return g; }

        /// dónde cae el marco (o la foto entera, si va suelta)
        public static RectangleF Caja(MisSkins.Una u, Image i, RectangleF z)
        {
            if (u.Forma == "suelta") { float k = Math.Min(z.Width / i.Width, z.Height / i.Height) * (float)u.Zoom, w = i.Width * k, h = i.Height * k; return new RectangleF(z.X + (z.Width - w) / 2 + (float)u.X * z.Width, z.Bottom - h + (float)u.Y * z.Height, w, h); }
            float l = z.Height - 16, an = u.Forma == "redonda" ? l : Math.Max(l * 0.8f, Math.Min(z.Width - 40, l * i.Width / i.Height)); return new RectangleF(z.X + (z.Width - an) / 2, z.Y + 8, an, l);
        }
        public static void Foto(Graphics g, MisSkins.Una u, Image i, RectangleF z, float ox, float oy)
        {
            var c = MisSkins.DeUna(u); var st = g.Save(); g.SetClip(RectangleF.FromLTRB(z.Left - 9, z.Top - 21, z.Right + 7, z.Bottom + 2), CombineMode.Intersect); g.SmoothingMode = SmoothingMode.AntiAlias;
            if (i == null)
            {   // todavía sin foto: una silueta
                using (var b = new SolidBrush(Color.FromArgb(120, c.C))) { float m = z.X + z.Width / 2 + ox, h = z.Height; g.FillEllipse(b, m - h * 0.17f, z.Y + h * 0.16f + oy, h * 0.34f, h * 0.36f); g.FillEllipse(b, m - h * 0.34f, z.Y + h * 0.58f + oy, h * 0.68f, h * 0.8f); }
                g.Restore(st); return;
            }
            var r = Caja(u, i, z); r.Offset(ox, oy);
            if (u.Forma == "suelta") { g.DrawImage(i, r); g.Restore(st); return; }
            using (var p = new GraphicsPath())
            {
                if (u.Forma == "redonda") p.AddEllipse(r); else using (var q = RutaRedonda(r.X, r.Y, r.Width, r.Height, 26)) p.AddPath(q, false);
                using (var s = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) { g.TranslateTransform(3, 4); g.FillPath(s, p); g.TranslateTransform(-3, -4); } using (var b = new SolidBrush(c.F)) g.FillPath(b, p);
                float k = Math.Max(r.Width / i.Width, r.Height / i.Height) * (float)Math.Max(1, u.Zoom), sw = r.Width / k, sh = r.Height / k, cx = i.Width / 2f - (float)u.X * sw, cy = i.Height / 2f - (float)u.Y * sh; cx = Math.Max(sw / 2, Math.Min(i.Width - sw / 2, cx)); cy = Math.Max(sh / 2, Math.Min(i.Height - sh / 2, cy));
                var s2 = g.Save(); g.SetClip(p, CombineMode.Intersect); g.DrawImage(i, r, new RectangleF(cx - sw / 2, cy - sh / 2, sw, sh), GraphicsUnit.Pixel); g.Restore(s2); using (var pe = new Pen(c.C, 5)) g.DrawPath(pe, p);
            }
            g.Restore(st);
        }
        static readonly RectangleF Escena = new RectangleF(400, 52, 356, 266);

        public override void PintarEscena(Graphics g, int W, int H)
        {
            var a = P.Actores.TryGetValue("M", out var x) ? x : null; var z = new RectangleF(400, 52, W - 402, H - 53); var uu = U; using (var b = new SolidBrush(col.Cab)) g.FillRectangle(b, 0, 0, W, 52);
            float k = g.Transform.Elements[0]; if (fondo == null || fondoK != k) { fondo?.Dispose(); fondoK = k; fondo = new Bitmap(Math.Max(1, (int)Math.Ceiling(z.Width * k)), Math.Max(1, (int)Math.Ceiling(z.Height * k)), System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var f = Graphics.FromImage(fondo)) { f.ScaleTransform(k, k); f.TranslateTransform(-z.X, -z.Y); f.SmoothingMode = SmoothingMode.AntiAlias; Fondo(f, uu, a?.Actual, z); } }
            var im = g.InterpolationMode; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.DrawImage(fondo, z.X, z.Y, fondo.Width / k, fondo.Height / k); g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            Foto(g, uu, a?.Actual, MisSkins.Zona, a?.OX ?? 0, (a?.OY ?? 0) + (a?.Actual == null ? 0 : Habla)); g.InterpolationMode = im; P.PintarBurbujaGenerica(g); P.PintarFlotantes(g);
            using (var pen = new Pen(K.Borde, 2)) { g.DrawLine(pen, 0, 52, W, 52); g.DrawLine(pen, 399, 52, 399, H); }
        }
        /// sin foto hablando, da un botecito mientras escribe
        float Habla => U.Hablando != "" || !P.Escribiendo || App.Aj.Epilepsia ? 0 : -(float)Math.Abs(Math.Sin(App.Ahora / 90.0)) * 3;

        public override float MargenBoton => U.Botones == "redondos" ? 7 : 3;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            if (U.Botones != "redondos") return false; bool pulsado = hover && (Control.MouseButtons & MouseButtons.Left) != 0; float z = App.K, m = z; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(EnBarra(b) ? col.Cab : K.Fondo);
            using (var p = RutaRedonda(m, m, b.Width - 2 * m - 1, b.Height - 2 * m - 1, Math.Min(b.Height - 2 * m - 1, 18 * z))) using (var br = new SolidBrush(pulsado ? K.BtnPress : hover ? K.BtnHover : K.BtnFondo)) using (var pe = new Pen(K.BtnBorde, 1.5f * z)) { g.FillPath(br, p); g.DrawPath(pe, p); }
            using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var br = new SolidBrush(hover ? K.BtnTextoHover : K.BtnTexto)) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), f); return true;
        }

        // ---------- lo que hace ----------
        void Salto() { if (P.Actores.TryGetValue("M", out var a) && !App.Aj.Epilepsia) a.Salto = 12; }
        public override void ClicActor(string id)
        {
            Salto(); if (U.Sale != "") for (int i = 0; i < 4; i++) P.NuevoFlotante(U.Sale, Rnd.Next(470, 670), Rnd.Next(120, 220), K.Col("Acento"), Rnd.Next(18, 32), "Segoe UI Symbol"); Decir(Azar(K.Clic));
        }
        public override void AlAbrirApp(BotonDef b, string linea) { Salto(); Decir(linea); }
        public override void Tick(int dt)
        {
            if (!P.Actores.TryGetValue("M", out var a)) return; if (U.Hablando == "") { if (P.Escribiendo) P.InvalidarEscena(); return; }
            boca += dt; var va = P.Escribiendo && (App.Aj.Epilepsia || boca / 150 % 2 == 0) ? "habla" : "main"; if (a.Pose != va) P.ActorPose("M", va, 0);
        }

        // la entrada: su fondo, sube la foto y sale el nombre
        public override bool Intro(string msg)
        {
            var i = MisSkins.Abre(U, U.Foto); if (i == null) return false; P.IRecursos.Add(i); var uu = U; var c = col;
            P.IntroOverlay(46, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; Fondo(g, uu, i, new RectangleF(0, 0, W, H + 40)); double t = Math.Min(1, p / 14.0), e = 1 - Math.Pow(1 - t, 3), rebote = p > 14 ? Math.Sin((p - 14) / 3.0) * 7 * Math.Exp(-(p - 14) / 7.0) : 0;
                Foto(g, uu, i, new RectangleF(20, 16, W * 0.5f, H - 16), 0, (float)((1 - e) * H + rebote)); if (p < 10) return; double n = Math.Min(1, (p - 10) / 9.0); n = 1 - Math.Pow(1 - n, 3); float x = (float)(W * 0.54 + (1 - n) * 90), an = W - W * 0.54f - 24;
                var fu = K.S("FuenteTitulo"); float tam = 58; using (var fm = new StringFormat(StringFormat.GenericTypographic)) while (tam > 16) using (var f = new Font(Familia(fu), tam, FontStyle.Regular, GraphicsUnit.Pixel)) { if (g.MeasureString(uu.Nombre, f, 9999, fm).Width < an) break; tam -= 2; }
                TextoContorno(g, uu.Nombre, fu, tam, x, H / 2f - tam * 0.75f, c.C, Math.Max(4, tam / 8), (int)(255 * n)); if (uu.De != "") TextoContorno(g, "de " + uu.De, "Segoe UI", 20, x + 3, H / 2f + tam * 0.55f, Color.White, 4, (int)(255 * n));
            }, (ov, p) => { if (p > 40) ov.Top -= ov.Height / 5; }, msg); return true;
        }

        // ---------- el panel en pequeño, para la ventana (760 x 354) ----------
        public static void Mini(Graphics g, MisSkins.Una u, Image i, string frase)
        {
            var c = MisSkins.DeUna(u); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; using (var b = new SolidBrush(c.F)) g.FillRectangle(b, 0, 0, 760, 354); using (var b = new SolidBrush(c.Cab)) g.FillRectangle(b, 0, 0, 760, 52); Fondo(g, u, i, Escena); Foto(g, u, i, MisSkins.Zona, 0, 0);
            void Boton(string t, float x, float y, float w, float h, Color f, Color l) { using (var p = new GraphicsPath()) { if (u.Botones == "redondos") using (var q = RutaRedonda(x, y, w, h, 18)) p.AddPath(q, false); else p.AddRectangle(new RectangleF(x, y, w, h)); using (var b = new SolidBrush(f)) g.FillPath(b, p); using (var pe = new Pen(c.Borde, 2)) g.DrawPath(pe, p); } using (var fu = FntP(u.Letra, 10.5, u.Letra == "Impact" ? FontStyle.Regular : FontStyle.Bold)) using (var b = new SolidBrush(l)) using (var s = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(t, fu, b, new RectangleF(x, y, w, h), s); }
            var ti = new[] { "YouTube", "Música", "Editor", "Clips", "Juegos", "Letra", "Fondos", "Hojas", "Radio", "Taller", "Mi disco", "Voz" }; for (int k = 0; k < 12; k++) { bool es = k == 4; Boton(ti[k], 16 + k % 3 * 128, 98 + k / 3 * 44, 120, 36, es ? c.C : c.Boton, es ? MisSkins.Encima(c.C) : c.BotonLetra); }
            for (int k = 0; k < 4; k++) Boton(new[] { "VÍDEO", "JUEGOS", "MI PC", "WEB" }[k], 16 + k * 95, 62, 91, 28, k == 0 ? c.C : c.Boton, k == 0 ? MisSkins.Encima(c.C) : c.BotonLetra); Boton("Skins", 618, 12, 62, 28, c.Boton, c.BotonLetra); Boton("X", 720, 12, 28, 28, c.Boton, c.BotonLetra);
            var fuT = u.Letra == "Segoe UI" ? "Arial Black" : u.Letra; using (var f = FntP(fuT, 20, fuT == "Impact" ? FontStyle.Regular : FontStyle.Bold)) using (var b = new SolidBrush(c.Titulo)) using (var b2 = new SolidBrush(c.Sub)) using (var f2 = FntP("Segoe UI", 9, FontStyle.Bold)) { var n = u.Nombre; g.DrawString(n, f, b, 10, 6); g.DrawString(u.De == "" ? "mi skin" : "de " + u.De, f2, b2, 14 + g.MeasureString(n, f).Width, 26); }
            var r = MisSkins.Burbuja; using (var p = RutaRedonda(r.X - 6, r.Y - 4, r.Width + 12, r.Height + 8, 14)) using (var b = new SolidBrush(Color.FromArgb(225, c.Bur))) using (var pe = new Pen(c.Borde, 2)) { g.FillPath(b, p); g.DrawPath(pe, p); }
            using (var f = FntP(u.Letra == "Impact" ? "Segoe UI" : u.Letra, 9.5, FontStyle.Bold)) using (var b = new SolidBrush(c.BurLetra)) using (var s = new StringFormat { Trimming = StringTrimming.EllipsisWord }) g.DrawString(frase, f, b, new RectangleF(r.X, r.Y, r.Width, r.Height), s);
            using (var pe = new Pen(c.Borde, 3)) { g.DrawLine(pe, 0, 52, 760, 52); g.DrawLine(pe, 399, 52, 399, 320); g.DrawLine(pe, 0, 320, 760, 320); g.DrawRectangle(pe, 1, 1, 757, 351); } using (var f = FntP("Consolas", 11)) using (var b = new SolidBrush(Color.FromArgb(150, c.Letra))) g.DrawString("> escribe para buscar", f, b, 14, 328);
        }
    }
}
