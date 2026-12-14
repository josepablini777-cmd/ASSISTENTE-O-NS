// c00lgui (Estilo 'silix'): Silix y Pendeja (OC de Fox Fandubs). Dos barras de RABIA estilo Forsaken: Silix al 100 % se convierte en su
// TANQUE y dispara a los botones; la Pendeja al 100 % entra en FURIA. (La intro "Transicion-Silix" queda fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("silix")]
    public class Silix : Estilo
    {
        string Serif => App.DatosExtra != null && App.DatosExtra.ContainsKey("SxSerif") ? D.Str(App.DatosExtra["SxSerif"]) : "Garamond";
        const int ClicSilix = 14, ClicPendeja = 14, AppSilix = 6, AppPendeja = 3, Explosion = 6, Grito = 20, Calma = 6000;
        const double Baja = 1.5;
        const int TTanque = 7600, Transforma = 900, Disparo = 640, Vuelo = 200, TFuria = 6000, Marca = 9000;
        const double CanonX = 0.002, CanonY = 0.598, CaraX = 0.527, CaraY = 0.222, CaraAlto = 0.42;

        class Bala { public double X0, Y0, X1, Y1; public int T0; public double PX = double.NaN, PY; }
        class Explo { public double X, Y, R; public int T0; }
        class Marc { public double X, Y, R; public int T0, Paso = -1; }
        class Humo { public double X, Y, VX, VY, R; public int T0, Vida; }

        double s, p, retro; int ultS, ultP, tanqueHasta, proxDisparo, furiaIni, furiaHasta, fogonazo, avisoT, acc;
        bool tanque, furia; string aviso; Color avisoCol = Color.White;
        List<Bala> balas = new List<Bala>(); List<Explo> explos = new List<Explo>(); List<Marc> marcas = new List<Marc>(); List<Humo> humo = new List<Humo>();
        Image fondo, imgRabia, caraS, caraP, caraR;
        Dictionary<string, PointF[]> pinceles = new Dictionary<string, PointF[]>();

        public override void Entrar()
        {
            s = 0; p = 0; retro = 0; ultS = ultP = 0; tanque = false; furia = false; aviso = null; fogonazo = 0; acc = 0;
            balas.Clear(); explos.Clear(); marcas.Clear(); humo.Clear();
            fondo = Img(K.S("FondoImg")); imgRabia = Img(K.S("RabiaImg"));
            caraS = Img(K.S("CaraSilixImg")); caraP = Img(K.S("CaraPendejaImg")); caraR = Img(K.S("CaraRabiaImg"));
            Actores();
        }
        public override void Salir()
        {
            Sacudidor.Parar();
            foreach (var i in new[] { fondo, imgRabia, caraS, caraP, caraR }) i?.Dispose();
            fondo = imgRabia = caraS = caraP = caraR = null;
        }
        // ================= intro: Transicion-Silix =================
        const int SiSilbido = 1700, SiMisil = 2600, SiBoom = 3500, SiArdilla = 4800, SiCreador = 6200, SiZoom = 8900, SiGlitch = 10000, SiFrase = 10600, SiSilix = 12600, SiPendeja = 15300, SiFin = 18000;
        const string SiTextoFrase = "Ojalá te caiga un misil hoy.";
        static void SxFlecha(Graphics g, double px, double py, double ang, double lar, double esc)
        {
            double vx = Math.Cos(ang), vy = Math.Sin(ang), nx = -vy, ny = vx, anc = 6.5 * esc, pun = 19 * esc; lar *= esc;
            double bx = px + vx * pun, by = py + vy * pun, ex = px + vx * lar, ey = py + vy * lar;
            var fl = new[] { new PointF((float)px, (float)py), new PointF((float)(bx + nx * anc * 2.2), (float)(by + ny * anc * 2.2)), new PointF((float)(bx + nx * anc), (float)(by + ny * anc)),
                new PointF((float)(ex + nx * anc), (float)(ey + ny * anc)), new PointF((float)(ex - nx * anc), (float)(ey - ny * anc)), new PointF((float)(bx - nx * anc), (float)(by - ny * anc)),
                new PointF((float)(bx - nx * anc * 2.2), (float)(by - ny * anc * 2.2)) };
            using (var br = new SolidBrush(C(235, 20, 20))) g.FillPolygon(br, fl);
            using (var pen = new Pen(Color.White, 2.5f)) g.DrawPolygon(pen, fl);
        }
        static void SxCirculo(Graphics g, double cx, double cy, double rx, double ry, double q)
        {
            using (var pc = new Pen(C(235, 20, 20), 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(pc, (float)(cx - rx), (float)(cy - ry), (float)(rx * 2), (float)(ry * 2), -100, (float)(360 * q));
                if (q >= 1) g.DrawArc(pc, (float)(cx - rx * 0.94), (float)(cy - ry * 1.08), (float)(rx * 1.9), (float)(ry * 2.12), -70, 150);
            }
        }
        static void SxSirena(Graphics g, double cx, double cy, int ms)
        {
            var col = (ms / 180) % 2 == 0 ? C(255, 30, 30) : C(40, 90, 255);
            double ang = ms / 3.0;
            using (var br = new SolidBrush(Color.FromArgb(70, col.R, col.G, col.B))) foreach (var d in new[] { 0, 180 }) g.FillPie(br, (float)(cx - 170), (float)(cy - 170), 340, 340, (float)(ang + d), 40);
            using (var br = new SolidBrush(C(40, 40, 44))) g.FillRectangle(br, (float)(cx - 34), (float)(cy + 14), 68, 16);
            using (var br = new SolidBrush(col)) g.FillPie(br, (float)(cx - 28), (float)(cy - 26), 56, 80, 180, 180);
            using (var br = new SolidBrush(Color.FromArgb(180, 255, 255, 255))) g.FillEllipse(br, (float)(cx - 14), (float)(cy - 14), 10, 16);
        }
        void SxCartel(Graphics g, float W, float H, string nombre, double q)
        {
            float bw = W * 0.6f, bh = 76, bx = W / 2 - bw / 2, by = H * 0.80f - bh / 2; int al = (int)(255 * q);
            Pincel(g, bx, by, bw, bh, Color.FromArgb((int)(235 * q), 6, 6, 8), 41);
            foreach (int lado in new[] { -1, 1 })
            {
                float ex = lado < 0 ? bx : bx + bw;
                using (var pen = new Pen(Color.FromArgb(al, 245, 245, 245), 4) { LineJoin = LineJoin.Miter })
                    g.DrawLines(pen, new[] { new PointF(ex - lado * 34, by + 2), new PointF(ex + lado * 36, by + 5), new PointF(ex + lado * 4, by + bh * 0.32f), new PointF(ex + lado * 42, by + bh * 0.48f),
                        new PointF(ex + lado * 2, by + bh * 0.66f), new PointF(ex + lado * 38, by + bh - 5), new PointF(ex - lado * 34, by + bh - 2) });
            }
            using (var pl = new Pen(Color.FromArgb(al, 245, 245, 245), 3)) { g.DrawLine(pl, bx + 30, by + 2, bx + bw - 30, by + 3); g.DrawLine(pl, bx + 30, by + bh - 2, bx + bw - 30, by + bh - 3); }
            using (var fm = new StringFormat { Alignment = StringAlignment.Center })
            {
                using (var f = FntP(Serif, 13)) using (var br = new SolidBrush(Color.FromArgb(al, 240, 240, 240))) g.DrawString("This round's assistant is...", f, br, new RectangleF(bx, by + 6, bw, 22), fm);
                using (var f = FntP(Serif, 24)) using (var br = new SolidBrush(Color.FromArgb(al, 200, 24, 30))) g.DrawString(nombre, f, br, new RectangleF(bx, by + 22, bw, 38), fm);
                using (var f = FntP(Serif, 8)) using (var br = new SolidBrush(Color.FromArgb((int)(al * 0.7), 150, 150, 150))) g.DrawString("(Fox Fandubs)", f, br, new RectangleF(bx, by + bh - 17, bw, 14), fm);
            }
        }
        public override bool Intro(string msg)
        {
            Image Cg(string campo) { var i = Img(K.S(campo)); if (i != null) P.IRecursos.Add(i); return i; }
            var misil = Cg("MisilImg"); var misilInf = misil != null ? GifInfo(misil) : (0, new int[0]);
            var ardilla = Cg("ArdillaImg"); var canal = Cg("CanalImg"); var discord = Cg("DiscordImg"); var fon = Cg("FondoImg"); var silix = Cg("Gif"); var pendeja = Cg("PendejaImg");
            Bitmap ardFondo = null;
            if (ardilla != null)
            {
                ardFondo = new Bitmap(30, 28);
                using (var gb = Graphics.FromImage(ardFondo)) { gb.InterpolationMode = InterpolationMode.HighQualityBicubic; gb.DrawImage(ardilla, 0, 0, 30, 28); }
                P.IRecursos.Add(ardFondo);
            }
            var circulos = new[] { new[] { 261, 110, 72, 72 }, new[] { 441, 68, 112, 22 }, new[] { 455, 104, 122, 11 }, new[] { 403, 207, 150, 15 }, new[] { 325, 229, 86, 11 }, new[] { 234, 214, 24, 24 } };
            var lados = new[] { new[] { 180, 55 }, new[] { -90, 50 }, new[] { 0, 40 }, new[] { 90, 50 }, new[] { 115, 30 }, new[] { 165, 30 } };
            var rn = new Random(6);
            var flechas = new List<(double X, double Y, double Ang, double Lar, int T)>();
            for (int i = 0; i < 18; i++)
            {
                int n = i % circulos.Length; var o = circulos[n];
                double ang = (lados[n][0] + (rn.NextDouble() * 2 - 1) * lados[n][1]) * Math.PI / 180;
                flechas.Add((o[0] + Math.Cos(ang) * o[2] * 1.15, o[1] + Math.Sin(ang) * (o[3] * 1.3 + 6), ang, 60 + rn.Next(60), SiCreador + 350 + i * 125));
            }
            var motas = new List<(double X, double Y, double V, int R)>();
            for (int i = 0; i < 70; i++) motas.Add((rn.NextDouble(), rn.NextDouble(), 0.4 + rn.NextDouble(), 1 + rn.Next(4)));
            int t0 = 0; var hechos = new HashSet<string>();
            P.IntroOverlay(600, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                if (ms < SiMisil)
                {
                    double lat = 0.5 + 0.5 * Math.Sin(ms / 120.0);
                    g.Clear(Color.FromArgb(255, (int)(80 + 100 * lat), 0, (int)(6 + 12 * lat)));
                    double ang = ms / 5.0;
                    using (var br = new SolidBrush(Color.FromArgb(55, 255, 230, 210))) foreach (var desf in new[] { 0, 120, 240 }) g.FillPie(br, W / 2f - 800, H / 2f - 800, 1600, 1600, (float)(ang + desf), 34);
                    SxSirena(g, 74, H - 74, ms); SxSirena(g, W - 74, H - 74, ms + 180);
                    using (var amar = new SolidBrush(C(255, 210, 0)))
                        foreach (var cy in new[] { 0, H - 26 })
                        {
                            g.FillRectangle(amar, 0, cy, W, 26);
                            int desp = (ms / 10) % 36;
                            for (int xx = -36 + desp; xx < W + 36; xx += 36) g.FillPolygon(Brushes.Black, new[] { new PointF(xx, cy), new PointF(xx + 18, cy), new PointF(xx + 4, cy + 26), new PointF(xx - 14, cy + 26) });
                        }
                    if ((ms / 300) % 2 == 0)
                    {
                        float tw = AnchoTexto("ALERTA", "Impact", 60);
                        TextoContorno(g, "ALERTA", "Impact", 60, W / 2f - tw / 2, 34, C(255, 230, 40), 9);
                        foreach (var tx0 in new[] { W / 2f - tw / 2 - 84, W / 2f + tw / 2 + 16 })
                        {
                            var tri = new[] { new PointF(tx0 + 34, 40), new PointF(tx0 + 68, 100), new PointF(tx0, 100) };
                            using (var br = new SolidBrush(C(255, 230, 40))) g.FillPolygon(br, tri);
                            using (var pen = new Pen(Color.Black, 5)) g.DrawPolygon(pen, tri);
                            g.FillRectangle(Brushes.Black, tx0 + 30, 58, 8, 22); g.FillEllipse(Brushes.Black, tx0 + 29, 84, 10, 9);
                        }
                    }
                    float tw2 = AnchoTexto("ALERTA DE PROYECTARSE", "Impact", 34);
                    TextoContorno(g, "ALERTA DE PROYECTARSE", "Impact", 34, W / 2f - tw2 / 2, 128, C(255, 255, 255), 6);
                    int cuenta = Math.Max(1, 3 - (int)Math.Floor(ms / (SiMisil / 3.0)));
                    string ct = "IMPACTO EN " + cuenta + "..."; float tw3 = AnchoTexto(ct, "Impact", 28);
                    TextoContorno(g, ct, "Impact", 28, W / 2f - tw3 / 2, 180, C(255, 230, 40), 6);
                }
                else if (ms < SiArdilla)
                {
                    g.Clear(Color.Black);
                    int ox = 0, oy = 0; if (ms >= SiBoom && ms < SiBoom + 500) { ox = App.Rnd.Next(-12, 13); oy = App.Rnd.Next(-9, 10); }
                    if (misil != null)
                    {
                        GifFrame(misil, misilInf, Math.Min(2199, ms - SiMisil));
                        var st = g.Save(); g.TranslateTransform(ox, oy); DibujarCubriendo(g, misil, W, H, 1.06f, 0.5f, 0.5f); g.Restore(st);
                    }
                    if (ms >= SiBoom && ms < SiBoom + 140) using (var br = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillRectangle(br, 0, 0, W, H);
                    using (var br = new SolidBrush(C(200, 0, 0))) g.FillRectangle(br, 14, 12, 118, 26);
                    TextoContorno(g, "● EN DIRECTO", "Arial Black", 13, 20, 16, C(255, 255, 255), 2);
                    using (var br = new SolidBrush(Color.FromArgb(235, 255, 255, 255))) g.FillRectangle(br, 0, H - 40, W, 40);
                    using (var br = new SolidBrush(C(200, 0, 0))) g.FillRectangle(br, 0, H - 40, 150, 40);
                    const string tick = "MISIL SE ESTRELLA EN DIRECTO  ·  NADIE SABE DE DÓNDE HA SALIDO  ·  SE BUSCA AL RESPONSABLE  ·  ";
                    float off = 160 - (ms - SiMisil) / 5f;
                    g.SetClip(new RectangleF(150, H - 40, W - 150, 40));
                    using (var f = FntP("Arial Black", 13)) using (var br = new SolidBrush(C(20, 20, 20))) g.DrawString(tick + tick, f, br, off, H - 31);
                    g.ResetClip();
                    TextoContorno(g, "ÚLTIMA HORA", "Impact", 20, 14, H - 34, C(255, 255, 255), 2);
                }
                else if (ms < SiCreador)
                {
                    double q = (ms - SiArdilla) / (double)(SiCreador - SiArdilla);
                    g.Clear(C(20, 14, 10));
                    if (ardFondo != null) { DibujarCubriendo(g, ardFondo, W, H, 1f, 0.5f, 0.5f); using (var br = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H); }
                    if (ardilla != null)
                    {
                        int ox = App.Rnd.Next(-7, 8), oy = App.Rnd.Next(-5, 6);
                        double ih = H * (1.0 + 0.3 * Math.Sqrt(q)), iw = ardilla.Width * ih / ardilla.Height;
                        g.DrawImage(ardilla, (float)(W / 2 - iw * 0.55 + ox), (float)(H / 2 - ih * 0.47 + oy), (float)iw, (float)ih);
                    }
                    using (var br = new SolidBrush(Color.FromArgb(220, 120, 80, 50)))
                        foreach (var m in motas) { double mx = W * 0.62 - (W * 0.7) * ((q * m.V + m.X * 0.3) % 1.0), my = H * (0.2 + 0.6 * m.Y) - 40 * q * m.V; g.FillRectangle(br, (float)mx, (float)my, m.R, m.R); }
                    using (var br = new SolidBrush(Color.FromArgb((int)(70 * (0.5 + 0.5 * Math.Sin(ms / 60.0))), 255, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                }
                else if (ms < SiGlitch)
                {
                    g.Clear(C(16, 16, 20));
                    using (var vig = new GraphicsPath())
                    {
                        vig.AddEllipse((float)(-W * 0.2), (float)(-H * 0.4), (float)(W * 1.4), (float)(H * 1.8));
                        using (var pg = new PathGradientBrush(vig) { CenterColor = C(70, 60, 70), SurroundColors = new[] { C(16, 16, 20) } }) g.FillPath(pg, vig);
                    }
                    double zz = 1.0, zx = 403, zy = 207; int ox = 0, oy = 0;
                    if (ms >= SiZoom) zz = 1.0 + 0.9 * Math.Min(1.0, (ms - SiZoom) / 160.0);
                    if (ms >= SiZoom && ms < SiZoom + 350) { ox = App.Rnd.Next(-8, 9); oy = App.Rnd.Next(-6, 7); }
                    var st = g.Save();
                    g.TranslateTransform((float)(zx + ox), (float)(zy + oy)); g.ScaleTransform((float)zz, (float)zz); g.TranslateTransform((float)-zx, (float)-zy);
                    if (canal != null) g.DrawImage(canal, 190f, 40f, 380f, 380f * canal.Height / canal.Width);
                    if (discord != null) g.DrawImage(discord, 215f, 196f, 330f, 330f * discord.Height / discord.Width);
                    for (int i = 0; i < circulos.Length; i++)
                    {
                        int tc = SiCreador + 200 + i * 330; if (ms < tc) continue;
                        var o = circulos[i];
                        SxCirculo(g, o[0], o[1], o[2] * 1.12, o[3] * 1.25 + 6, Math.Min(1.0, (ms - tc) / 300.0));
                    }
                    foreach (var f in flechas) { if (ms < f.T) continue; SxFlecha(g, f.X, f.Y, f.Ang, f.Lar, 1.0 + 0.5 * Math.Max(0.0, 1 - (ms - f.T) / 120.0)); }
                    g.Restore(st);
                    float tw = AnchoTexto("⚠ CREADOR DETECTADO ⚠", "Impact", 26);
                    TextoContorno(g, "⚠ CREADOR DETECTADO ⚠", "Impact", 26, W / 2f - tw / 2, 4, C(255, 230, 40), 6);
                    string pie = ms >= SiZoom ? "¿ERES TÚ, FOX?" : "(100% real, no fake)"; float tw2 = AnchoTexto(pie, "Impact", 26);
                    TextoContorno(g, pie, "Impact", 26, W / 2f - tw2 / 2, H - 40, C(255, 255, 255), 6);
                    if (ms >= SiZoom && ms < SiZoom + 120) using (var br = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.FillRectangle(br, 0, 0, W, H);
                }
                else if (ms < SiFrase)
                {
                    g.Clear(Color.Black);
                    double fuerza = 1 - (ms - SiGlitch) / (double)(SiFrase - SiGlitch);
                    var cols = new[] { C(255, 40, 60), C(90, 230, 255), C(255, 230, 60), C(255, 255, 255) };
                    for (int i = 0; i < (int)(6 + 40 * fuerza); i++)
                    {
                        var cc = cols[App.Rnd.Next(4)];
                        using (var br = new SolidBrush(Color.FromArgb((int)(90 + 150 * fuerza), cc.R, cc.G, cc.B))) g.FillRectangle(br, App.Rnd.Next(-40, W), App.Rnd.Next(0, H), App.Rnd.Next(30, 260), App.Rnd.Next(2, 14));
                    }
                }
                else if (ms < SiSilix)
                {
                    g.Clear(Color.Black);
                    double q = Math.Min(1.0, (ms - SiFrase) / 1400.0); int al = (int)(255 * Math.Min(1.0, (ms - SiFrase) / 300.0));
                    var col = Color.FromArgb(al, (int)(110 + 90 * q), (int)(110 - 86 * q), (int)(110 - 80 * q));
                    using (var fm = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (var f = FntP(Serif, 22)) using (var br = new SolidBrush(col)) g.DrawString(SiTextoFrase, f, br, new RectangleF(0, 0, W, H), fm);
                }
                else
                {
                    bool esS = ms < SiPendeja; int tt = esS ? SiSilix : SiPendeja; double q = (ms - tt) / 2700.0;
                    g.Clear(Color.Black);
                    if (fon != null) DibujarCubriendo(g, fon, W, H, (float)(1.08 + 0.05 * q), esS ? 0.35f : 0.7f, 0.5f);
                    using (var br = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                    Degradado(g, 0, (int)(H * 0.4), W, (int)(H * 0.6) + 1, Color.FromArgb(0, 0, 0, 0), esS ? Color.FromArgb(80, 140, 60, 220) : Color.FromArgb(80, 230, 170, 30), 90f);
                    var img = esS ? silix : pendeja;
                    if (img != null)
                    {
                        double ih = H * (0.98 + 0.06 * q), iw = img.Width * ih / img.Height, ix = W * 0.5 - iw / 2 + (1 - Math.Min(1.0, q * 3)) * 40;
                        g.DrawImage(img, (float)ix, (float)(H * 0.04), (float)iw, (float)ih);
                    }
                    double qc = Math.Min(1.0, (ms - tt - 300) / 250.0);
                    if (qc > 0) SxCartel(g, W, H, esS ? "Silix" : "Pendeja", qc);
                    if (ms > SiFin - 500) using (var br = new SolidBrush(Color.FromArgb((int)Math.Min(255, (ms - SiFin + 500) / 2), 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
                }
            }, (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; Sonido("alarma"); }
                int ms = Environment.TickCount - t0;
                var evs = new List<(int, string, string)> { (SiSilbido, "si", "silbido"), (SiBoom, "bo", "explosion"), (SiArdilla, "ar", "grito"), (SiZoom, "zo", "boom"), (SiFrase, "fr", "latido"), (SiSilix, "s1", "forsaken"), (SiPendeja, "s2", "forsaken") };
                for (int i = 0; i < circulos.Length; i++) evs.Add((SiCreador + 200 + i * 330, "c" + i, "boom"));
                foreach (var ev in evs) if (ms >= ev.Item1 && hechos.Add(ev.Item2)) Sonido(ev.Item3);
                if (ms > SiFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            }, msg);
            return true;
        }

        void Actores()
        {
            if (P.Actores.TryGetValue("S", out var a)) a.Visible = !tanque;
            if (P.Actores.TryGetValue("T", out var t)) { t.Visible = tanque; t.OX = 0; }
        }
        // dónde se dibuja de verdad un personaje
        RectangleF? Dibujo(string id)
        {
            if (!P.Actores.TryGetValue(id, out var a)) return null;
            var img = a.Actual; if (img == null) return null;
            var r = a.Rect; double sc = Math.Min((double)r.Width / img.Width, (double)r.Height / img.Height), iw = img.Width * sc, ih = img.Height * sc;
            return new RectangleF((float)(r.X + (r.Width - iw) / 2 + a.OX), (float)(r.Y + r.Height - ih + a.OY), (float)iw, (float)ih);
        }

        // ================= rabia =================
        void Subir(char quien, double n)
        {
            int ahora = Environment.TickCount;
            if (quien == 'S') { if (tanque) return; s = Math.Min(100.0, s + n); ultS = ahora; if (s >= 100) HacerTanque(); }
            else { if (furia) return; p = Math.Min(100.0, p + n); ultP = ahora; if (p >= 100) HacerFuria(); }
        }
        void Aviso(string txt, Color col) { aviso = txt; avisoCol = col; avisoT = Environment.TickCount; }
        void HacerHumo(double x, double y, int n)
        {
            for (int i = 0; i < n; i++)
                humo.Add(new Humo { X = x + Rnd.Next(-24, 25), Y = y + Rnd.Next(-14, 15), VX = (Rnd.NextDouble() - 0.5) * 30, VY = -10 - Rnd.NextDouble() * 22, R = 8 + Rnd.Next(10), T0 = Environment.TickCount, Vida = 900 + Rnd.Next(700) });
        }
        void HacerTanque()
        {
            int ahora = Environment.TickCount;
            tanque = true; s = 100; tanqueHasta = ahora + TTanque; proxDisparo = ahora + Transforma;
            Actores(); Sonido("transforma");
            var d = Dibujo("T"); if (d != null) HacerHumo(d.Value.X + d.Value.Width * 0.5, d.Value.Y + d.Value.Height * 0.5, 10);
            Aviso("SILIX: MODO TANQUE", C(190, 120, 255));
            Invalidar();
        }
        void Disparar()
        {
            var dd = Dibujo("T"); if (dd == null) return; var d = dd.Value;
            double x0 = d.X + d.Width * CanonX, y0 = d.Y + d.Height * CanonY, x1, y1;
            var bs = P.Grid.Controls;
            if (bs.Count > 0)
            {
                var b = bs[Rnd.Next(bs.Count)];
                x1 = (P.Grid.Left + b.Left + b.Width / 2.0) / App.K + Rnd.Next(-30, 31); y1 = (P.Grid.Top + b.Top + b.Height / 2.0) / App.K + Rnd.Next(-10, 11);
            }
            else { x1 = Rnd.Next(30, 380); y1 = Rnd.Next(80, 230); }
            balas.Add(new Bala { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, T0 = Environment.TickCount });
            retro = 1.0; fogonazo = 3;
            HacerHumo(x0 + 8, y0, 3);
            Sonido("canon");
        }
        static (double x, double y) BalaPos(Bala bl, int ahora)
        {
            double q = Math.Min(1.0, (ahora - bl.T0) / (double)Vuelo);
            return (bl.X0 + (bl.X1 - bl.X0) * q, bl.Y0 + (bl.Y1 - bl.Y0) * q - Math.Sin(q * Math.PI) * 14);
        }
        void Impacto(double x, double y)
        {
            int ahora = Environment.TickCount;
            explos.Add(new Explo { X = x, Y = y, T0 = ahora, R = 26 + Rnd.Next(14) });
            marcas.Add(new Marc { X = x + Rnd.Next(-4, 5), Y = y + Rnd.Next(-3, 4), R = 16 + Rnd.Next(10), T0 = ahora });
            Sonido("impacto"); Sacudidor.Sacudir(4);
            Subir('P', Explosion);
        }
        void HacerFuria()
        {
            int ahora = Environment.TickCount;
            furia = true; p = 100; furiaIni = ahora; furiaHasta = ahora + TFuria;
            if (P.Actores.TryGetValue("P", out var a)) a.Temblor = TFuria / 40;
            Sonido("rabia"); Sacudidor.Sacudir(12);
            Aviso("PENDEJA: FURIA", C(255, 70, 60));
            Subir('S', Grito);
            Invalidar();
        }

        public override void ClicActor(string id)
        {
            P.Actores.TryGetValue(id, out var a);
            switch (id)
            {
                case "S": if (!tanque) { Sonido("toque"); if (a != null) a.Temblor = 6; P.NuevoFlotante("+" + ClicSilix, 494 + Rnd.Next(-12, 13), 66, C(230, 60, 60), 20, Serif); Subir('S', ClicSilix); } break;
                case "P": if (!furia) { Sonido("toque"); if (a != null) a.Temblor = 6; P.NuevoFlotante("+" + ClicPendeja, 680 + Rnd.Next(-12, 13), 70, C(230, 60, 60), 20, Serif); Subir('P', ClicPendeja); } break;
                case "T": if (a != null) a.Temblor = 5; break;
            }
            Invalidar();
        }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            Subir('S', AppSilix); Subir('P', AppPendeja);
            if (!string.IsNullOrEmpty(linea)) Decir(linea);
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"{b.Nombre} no está instalado: se abre la versión web.");
        public override void NoEncontrada(BotonDef b) { Subir('S', 8); Decir($"No se encuentra {b.Nombre}."); }
        public override void Idle(int r)
        {
            // todavía sin frases: de vez en cuando una de las dos da un saltito
            if (P.Actores.TryGetValue(r < 50 ? "S" : "P", out var a) && a.Visible && a.Temblor <= 0) { a.Salto = 12; P.InvalidarEscena(); }
        }

        // ================= tick =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            int ahora = Environment.TickCount;
            if (!tanque && s > 0 && ahora - ultS > Calma) s = Math.Max(0.0, s - Baja / 20.0);
            if (!furia && p > 0 && ahora - ultP > Calma) p = Math.Max(0.0, p - Baja / 20.0);
            if (tanque)
            {
                if (ahora < tanqueHasta && ahora >= proxDisparo) { Disparar(); proxDisparo = ahora + Disparo; }
                s = 100.0 * Math.Max(0.0, (tanqueHasta - ahora) / (double)TTanque);
                if (ahora >= tanqueHasta && balas.Count == 0)
                {
                    var d = Dibujo("T"); if (d != null) HacerHumo(d.Value.X + d.Value.Width * 0.5, d.Value.Y + d.Value.Height * 0.5, 10);
                    tanque = false; s = 0; ultS = ahora; Actores(); Sonido("calma"); P.InvalidarEscena();
                }
            }
            if (retro > 0) retro = Math.Max(0.0, retro - 0.25);
            if (P.Actores.TryGetValue("T", out var tq) && tq.Temblor <= 0) tq.OX = (float)(7 * retro);
            for (int i = balas.Count - 1; i >= 0; i--)
            {
                var bl = balas[i];
                if (ahora - bl.T0 >= Vuelo) { balas.RemoveAt(i); Impacto(bl.X1, bl.Y1); }
            }
            if (furia)
            {
                p = 100.0 * Math.Max(0.0, (furiaHasta - ahora) / (double)TFuria);
                if (ahora >= furiaHasta) { furia = false; p = 0; ultP = ahora; if (P.Actores.TryGetValue("P", out var a)) a.Temblor = 0; Sonido("calma"); P.InvalidarEscena(); }
            }
            for (int i = explos.Count - 1; i >= 0; i--) if (ahora - explos[i].T0 > 750) explos.RemoveAt(i);
            for (int i = humo.Count - 1; i >= 0; i--) if (ahora - humo[i].T0 > humo[i].Vida) humo.RemoveAt(i);
            for (int i = marcas.Count - 1; i >= 0; i--) if (ahora - marcas[i].T0 > Marca) marcas.RemoveAt(i);
            if (fogonazo > 0) fogonazo--;
            bool efectos = marcas.Count + explos.Count + balas.Count + humo.Count > 0;
            if (tanque || furia || efectos || retro > 0 || (aviso != null && ahora - avisoT < 2700)) P.InvalidarEscena();
            if (efectos) P.Grid.Invalidate(true);   // los botones tapan el panel: llevan sus propios efectos
        }

        // ================= pintar =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(8, 8, 10));
            ImagenCubrir(g, fondo, 0, 0, W, H, 0.6f, 0.5f);
            using (var br = new SolidBrush(C(95, 0, 0, 0))) g.FillRectangle(br, 0, 0, W, H);
            Degradado(g, W - 80, 0, 80, H, C(0, 0, 0, 0), C(170, 0, 0, 0), 0);
            Degradado(g, 0, H - 80, W, 80, C(0, 0, 0, 0), C(190, 0, 0, 0), 90);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Pincel(g, 8, 60, 394, H - 66, C(210, 10, 10, 12), 3);
            g.FillRectangle(Brushes.Black, 0, 0, W, 52);
            Pincel(g, 0, 49, W, 5, C(140, 18, 22), 7);

            P.PintarActores(g);
            Pintar(g, W, H);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }
        // burbuja de chat de Roblox (blanca y redonda)
        void Burbuja(Graphics g)
        {
            var b = K.Burbuja; if (b.IsEmpty) return;
            float x = b.X - 6, y = b.Y - 4, w = b.Width + 12, h = b.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var r = RutaRedonda(x, y, w, h, Math.Min(12, h / 2))) using (var br = new SolidBrush(C(240, 255, 255, 255))) g.FillPath(br, r);
            float cx = x + w / 2;
            using (var br = new SolidBrush(C(240, 255, 255, 255))) g.FillPolygon(br, new[] { new PointF(cx - 7, y + 1), new PointF(cx + 7, y + 1), new PointF(cx, y - 7) });
        }

        void Pincel(Graphics g, float x, float y, float w, float h, Color col, int semilla)
        {
            string clave = $"{x}|{y}|{w}|{h}|{semilla}";
            if (!pinceles.TryGetValue(clave, out var pts))
            {
                var rn = new Random(semilla); var l = new List<PointF>();
                int paso = 9; double amp = Math.Min(5.0, Math.Max(1.5, h / 6.0));
                for (int i = 0; i <= w; i += paso) l.Add(new PointF(x + i, (float)(y + rn.NextDouble() * amp)));
                for (int j = 0; j <= h; j += paso) l.Add(new PointF((float)(x + w - rn.NextDouble() * amp), y + j));
                for (int i = (int)w; i >= 0; i -= paso) l.Add(new PointF(x + i, (float)(y + h - rn.NextDouble() * amp)));
                for (int j = (int)h; j >= 0; j -= paso) l.Add(new PointF((float)(x + rn.NextDouble() * amp), y + j));
                pts = l.ToArray(); pinceles[clave] = pts;
            }
            using (var br = new SolidBrush(col)) g.FillPolygon(br, pts);
        }

        static void Venita(Graphics g, double cx, double cy, double r, Color col)
        {
            using (var pen = new Pen(col, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (var sg in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    double ax = cx + sg.Item1 * r * 0.32, ay = cy + sg.Item2 * r * 0.32;
                    g.DrawBezier(pen, (float)(ax + sg.Item1 * r * 0.7), (float)ay, (float)(ax + sg.Item1 * r * 0.12), (float)ay, (float)ax, (float)(ay + sg.Item2 * r * 0.12), (float)ax, (float)(ay + sg.Item2 * r * 0.7));
                }
        }
        // tarjeta de RABIA (como la vida de Forsaken)
        void Hud(Graphics g, float x0, float y0, string nombre, double valor, Image cara, bool activo, string txtActivo, Color colActivo, int semilla)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Pincel(g, x0, y0, 190, 40, C(215, 16, 16, 20), semilla);
            if (cara != null) g.DrawImage(cara, x0 + 4, y0 + 3, 34, 34);
            using (var pen = new Pen(C(235, 245, 245, 245), 2.2f)) g.DrawEllipse(pen, x0 + 3.5f, y0 + 2.5f, 35, 35);
            using (var pen = new Pen(C(140, 245, 245, 245), 1.2f)) g.DrawArc(pen, x0 + 2, y0 + 1.5f, 38, 37, 200, 120);
            using (var f = FntP(Serif, 9.5, FontStyle.Bold)) using (var br = new SolidBrush(C(236, 232, 226))) g.DrawString(nombre, f, br, x0 + 44, y0 + 1);
            var col = activo ? colActivo : valor >= 75 ? C(235, 50, 50) : C(214, 84, 84);
            Venita(g, x0 + 53, y0 + 27.5, 7, col);
            float bx = x0 + 64, by = y0 + 25, bw = 82;
            using (var br = new SolidBrush(C(160, 70, 70, 76))) g.FillRectangle(br, bx, by, bw, 5);
            using (var br = new SolidBrush(col)) g.FillRectangle(br, bx, by, (float)(bw * valor / 100.0), 5);
            using (var br = new SolidBrush(C(90, 255, 255, 255))) g.FillRectangle(br, bx, by, (float)(bw * valor / 100.0), 1.5f);
            using (var f = FntP(Serif, 9)) using (var br = new SolidBrush(col)) g.DrawString((int)valor + "/100", f, br, bx + bw + 2, y0 + 19);
            if (activo) using (var f = FntP(Serif, 8.5, FontStyle.Bold)) using (var br = new SolidBrush(colActivo)) g.DrawString(txtActivo, f, br, x0 + 128, y0 + 2);
        }

        // balas, explosiones, humo y quemaduras (coordenadas del panel en tamaño base); también dentro de cada botón
        void PintarEfectos(Graphics g)
        {
            int ahora = Environment.TickCount; bool seguro = App.Aj.Epilepsia;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (var m in marcas)
            {
                double q = Math.Min(1.0, Math.Max(0.0, (Marca - (ahora - m.T0)) / 1000.0));
                using (var gp = new GraphicsPath())
                {
                    gp.AddEllipse((float)(m.X - m.R), (float)(m.Y - m.R * 0.7), (float)(m.R * 2), (float)(m.R * 1.4));
                    using (var pb = new PathGradientBrush(gp) { CenterColor = Color.FromArgb((int)(210 * q), 12, 8, 6), SurroundColors = new[] { Color.FromArgb(0, 12, 8, 6) } }) g.FillPath(pb, gp);
                }
            }
            foreach (var bl in balas)
            {
                var pos = BalaPos(bl, ahora);
                using (var pen = new Pen(C(130, 255, 210, 140), 3)) g.DrawLine(pen, (float)(pos.x + 24), (float)(pos.y + 2), (float)pos.x, (float)pos.y);
                using (var br = new SolidBrush(C(40, 34, 30))) g.FillEllipse(br, (float)(pos.x - 5), (float)(pos.y - 3), 10, 6);
            }
            foreach (var ex in explos)
            {
                double q = (ahora - ex.T0) / 750.0, rad = ex.R * (0.35 + 0.65 * Math.Min(1.0, q * 3));
                int al = (int)(255 * Math.Max(0.0, 1 - q));
                Color c1, c2;
                if (seguro || q > 0.55) { c1 = Color.FromArgb((int)(al * 0.85), 70, 66, 62); c2 = Color.FromArgb((int)(al * 0.4), 46, 44, 42); }
                else { c1 = Color.FromArgb(al, 255, 240, 170); c2 = Color.FromArgb((int)(al * 0.85), 255, 100, 20); }
                using (var gp = new GraphicsPath())
                {
                    gp.AddEllipse((float)(ex.X - rad), (float)(ex.Y - rad), (float)(rad * 2), (float)(rad * 2));
                    using (var pb = new PathGradientBrush(gp) { CenterColor = c1, SurroundColors = new[] { c2 } }) g.FillPath(pb, gp);
                }
            }
            foreach (var hm in humo)
            {
                double q = (ahora - hm.T0) / (double)hm.Vida; if (q >= 1) continue;
                double hx = hm.X + hm.VX * q, hy = hm.Y + hm.VY * q * 1.6, hr = hm.R * (0.6 + q);
                using (var br = new SolidBrush(Color.FromArgb((int)(150 * (1 - q)), 70, 66, 64))) g.FillEllipse(br, (float)(hx - hr), (float)(hy - hr), (float)(hr * 2), (float)(hr * 2));
            }
        }

        void Pintar(Graphics g, int W, int H)
        {
            int ahora = Environment.TickCount; bool seguro = App.Aj.Epilepsia;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // rabia alta: un brillo rojo a los pies de quien está a punto de estallar
            foreach (var id in new[] { "S", "P" })
            {
                double rv = id == "S" ? s : p;
                if ((id == "S" && tanque) || rv < 55) continue;
                var dd = Dibujo(id); if (dd == null) continue; var d = dd.Value;
                double pul = seguro ? 0.7 : 0.6 + 0.4 * Math.Sin(ahora / 160.0);
                int al = (int)Math.Min(255.0, 120 * (rv - 55) / 45.0 * pul);
                using (var gp = new GraphicsPath())
                {
                    gp.AddEllipse(d.X - 14, d.Y + d.Height - 24, d.Width + 28, 36);
                    using (var pb = new PathGradientBrush(gp) { CenterColor = Color.FromArgb(al, 230, 30, 30), SurroundColors = new[] { Color.FromArgb(0, 230, 30, 30) } }) g.FillPath(pb, gp);
                }
            }
            if (furia)
            {
                double pul = seguro ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 110.0);
                using (var br = new SolidBrush(Color.FromArgb((int)(40 + 40 * pul), 190, 0, 0))) g.FillRectangle(br, 404, 56, W - 404, H - 56);
            }
            PintarEfectos(g);
            if (tanque && fogonazo > 0 && !seguro)
            {
                var dd = Dibujo("T");
                if (dd != null)
                {
                    var d = dd.Value; double cx = d.X + d.Width * CanonX, cy = d.Y + d.Height * CanonY;
                    using (var br = new SolidBrush(C(220, 255, 200, 90))) g.FillEllipse(br, (float)(cx - 20), (float)(cy - 10), 26, 20);
                    using (var br = new SolidBrush(C(255, 255, 250, 220))) g.FillEllipse(br, (float)(cx - 11), (float)(cy - 5), 13, 10);
                }
            }
            if (furia)
            {
                var dd = Dibujo("P");
                if (dd != null)
                {
                    var d = dd.Value;
                    if (imgRabia != null)
                    {
                        double q = Math.Min(1.0, (ahora - furiaIni) / 160.0);
                        double rh = d.Height * CaraAlto * (0.7 + 0.3 * q), rw = rh * imgRabia.Width / imgRabia.Height;
                        g.DrawImage(imgRabia, (float)(d.X + d.Width * CaraX - rw * 0.64), (float)(d.Y + d.Height * CaraY - rh * 0.62), (float)rw, (float)rh);
                    }
                    string[] lineas = { "FFFFFFF", "FFFFFFF", "FFFFFF", "FFFUU", "UUUU", "UUUU", "UUUU-" };
                    int n = Math.Min(lineas.Length, (int)Math.Floor((ahora - furiaIni) / 260.0) + 1);
                    for (int i = 0; i < n; i++)
                    {
                        float tw = AnchoTexto(lineas[i], "Impact", 17); int jx = seguro ? 0 : Rnd.Next(-2, 3);
                        TextoContorno(g, lineas[i], "Impact", 17, d.X - 4 - tw + i * 6 + jx, 66 + i * 25, C(230, 20, 20), 3);
                    }
                }
            }
            if (aviso != null && ahora - avisoT < 2600)
            {
                double q = (ahora - avisoT) / 2600.0; int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, (1 - q) * 3)));
                float tw = AnchoTexto(aviso, Serif, 19);
                TextoContorno(g, aviso, Serif, 19, 582 - tw / 2, 60, avisoCol, 4, al);
            }
            // abajo a la izquierda: las dos barras de RABIA
            Hud(g, 12, 272, "Silix", s, caraS, tanque, "TANQUE", C(190, 120, 255), 11);
            Hud(g, 208, 272, "Pendeja", p, furia ? caraR : caraP, furia, "FURIA", C(255, 70, 60), 23);
        }

        // botón oscuro con borde blanco a pincel y letra con serifa; al pasar el ratón, rojo
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(0, 0, 0) : C(12, 12, 14));
            using (var br = new SolidBrush(hover ? C(58, 14, 16) : C(26, 26, 30))) g.FillRectangle(br, 2 * Z, 2 * Z, W - 4 * Z, H - 4 * Z);
            var rn = new Random(b.Text.Length); float mg = 2 * Z;
            var pts = new[] {
                new PointF((float)(mg + rn.NextDouble() * Z), (float)(mg + rn.NextDouble() * Z)),
                new PointF((float)(W - mg - rn.NextDouble() * Z), (float)(mg + rn.NextDouble() * 1.5 * Z)),
                new PointF((float)(W - mg - rn.NextDouble() * 1.5 * Z), (float)(H - mg - rn.NextDouble() * Z)),
                new PointF((float)(mg + rn.NextDouble() * 1.5 * Z), (float)(H - mg - rn.NextDouble() * Z)) };
            using (var pen = new Pen(hover ? C(230, 50, 50) : C(210, 236, 232, 226), 1.4f * Z)) g.DrawPolygon(pen, pts);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(255, 90, 90) : C(236, 232, 226))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            // las balas, explosiones y quemaduras del tanque también se ven encima de los botones
            if (b.Parent == P.Grid && marcas.Count + explos.Count + balas.Count + humo.Count > 0)
            {
                var st = g.Save();
                g.ScaleTransform(Z, Z); g.TranslateTransform(-(P.Grid.Left + b.Left) / Z, -(P.Grid.Top + b.Top) / Z);
                PintarEfectos(g);
                g.Restore(st);
            }
            return true;
        }
    }
}
