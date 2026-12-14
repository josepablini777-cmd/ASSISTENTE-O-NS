// c00lgui (Estilo 'mathew'): Mathew (panda rojo, vídeo de Homelander). Luz dorada, panel azul de cuadros, botones de camisa de cuadros
// y salto del personaje al clic y al abrir apps. (La intro "Transicion-Mathew" es a pantalla completa: fuera de este port.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("mathew")]
    public class Mathew : Estilo
    {
        // ---- Transicion-Mathew (Mw-Explosion, Mw-Cinta): alarma, el usuario, el video y Mathew; todo por el reloj ----
        const int MwUsuario = 3200, MwVideo = 7800, MwFinal = 24700, MwFin = 30200, MwFotos = 254, MwFps = 15;
        static readonly (int ms, double x, double y, int r)[] MwBooms = {
            (900, 0.2, 0.35, 70), (1500, 0.8, 0.6, 80), (2200, 0.5, 0.5, 110), (2700, 0.12, 0.75, 60), (2900, 0.88, 0.25, 60),
            (3250, 0.5, 0.5, 140), (5300, 0.15, 0.3, 70), (5600, 0.85, 0.7, 70), (6900, 0.5, 0.5, 120), (7400, 0.25, 0.75, 90), (7500, 0.75, 0.25, 90),
            (24700, 0.5, 0.55, 190), (24900, 0.2, 0.4, 90), (25000, 0.8, 0.4, 90), (26300, 0.1, 0.25, 50), (26450, 0.32, 0.25, 50), (26600, 0.5, 0.25, 50),
            (26750, 0.68, 0.25, 50), (26900, 0.9, 0.25, 50), (27400, 0.5, 0.3, 120), (28200, 0.15, 0.7, 70), (28500, 0.85, 0.7, 70) };

        static void MwExplosion(Graphics g, double x, double y, double r, double q, int sem)
        {
            if (q < 0 || q > 1) return;
            double al = 1 - q; var rg = new Random(1000 + sem);
            for (int i = 0; i < 7; i++)
            {
                double an = rg.NextDouble() * 6.283, dd = r * (0.3 + 0.9 * q) * rg.NextDouble(), rr = r * (0.35 + 0.5 * q) * (0.7 + 0.5 * rg.NextDouble());
                using (var b = new SolidBrush(C((int)(120 * al), 50, 40, 38))) g.FillEllipse(b, (float)(x + Math.Cos(an) * dd - rr), (float)(y + Math.Sin(an) * dd - rr - r * 0.8 * q), (float)(2 * rr), (float)(2 * rr));
            }
            var cap = new[] { (1.0, 190, 40, 10), (0.78, 245, 100, 20), (0.55, 255, 170, 40), (0.32, 255, 235, 140) };
            foreach (var c in cap)
            {
                int alc = (int)(245 * al * (c.Item1 < 0.5 ? Math.Max(0.0, 1 - q * 1.6) : 1.0));
                if (alc <= 0) continue;
                using (var b = new SolidBrush(C(alc, c.Item2, c.Item3, c.Item4)))
                    for (int i = 0; i < 9; i++)
                    {
                        double an = i * 0.698 + sem, dd = r * 0.45 * c.Item1 * (0.5 + 0.5 * Math.Sin(i * 2.3 + sem)) * (0.6 + 0.8 * Math.Sqrt(q));
                        double rr = r * 0.55 * c.Item1 * (0.7 + 0.6 * Math.Sqrt(q)) * (0.75 + 0.35 * ((i * 7 + sem) % 5) / 5.0);
                        g.FillEllipse(b, (float)(x + Math.Cos(an) * dd - rr), (float)(y + Math.Sin(an) * dd * 0.8 - rr - r * 0.3 * q), (float)(2 * rr), (float)(2 * rr));
                    }
            }
            if (q < 0.6) { double ro = r * (0.6 + 3.0 * q); using (var pen = new Pen(C((int)(180 * (1 - q / 0.6)), 255, 240, 210), 3)) g.DrawEllipse(pen, (float)(x - ro), (float)(y - ro * 0.45), (float)(2 * ro), (float)(0.9 * ro)); }
            for (int i = 0; i < 16; i++)
            {
                double an = rg.NextDouble() * 6.283, v = r * (1.2 + 1.6 * rg.NextDouble()), px = x + Math.Cos(an) * v * q, py = y + Math.Sin(an) * v * q + 60 * q * q;
                using (var b = new SolidBrush(C((int)(255 * al), 255, 180 + i * 4, 60))) g.FillEllipse(b, (float)(px - 2), (float)(py - 2), 4, 4);
            }
        }

        static void MwCinta(Graphics g, double y, double W, double alto, double ms)
        {
            using (var b = new SolidBrush(C(255, 210, 0))) g.FillRectangle(b, 0, (float)y, (float)W, (float)alto);
            using (var neg = new SolidBrush(C(20, 20, 20)))
            {
                double off = (ms / 8.0) % 40; if (off < 0) off += 40;
                for (double x = -60; x < W + 40; x += 40)
                    g.FillPolygon(neg, new[] { new PointF((float)(x + off), (float)y), new PointF((float)(x + off + 20), (float)y), new PointF((float)(x + off + 20 - alto), (float)(y + alto)), new PointF((float)(x + off - alto), (float)(y + alto)) });
            }
        }

        public override bool Intro(string msg)
        {
            var disc = Img(K.S("DiscordImg")); var fur = Img(K.S("Gif")); var fondo = Img(K.S("FondoImg"));
            Image vid = null; int vidIdx = -1, t0 = 0; var hechos = new System.Collections.Generic.HashSet<string>();
            P.IRecursos.Add(new Intros.Lib(() => { disc?.Dispose(); fur?.Dispose(); fondo?.Dispose(); vid?.Dispose(); vid = null; }));
            P.IntroOverlay(800, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                double tb = 0;
                foreach (var b in MwBooms) { int d = ms - b.ms; if (d >= 0 && d < 350 && b.r >= 80) tb = Math.Max(tb, (1 - d / 350.0) * b.r / 10.0); }
                var gs0 = g.Save();
                if (tb > 0) g.TranslateTransform((float)((Rnd.NextDouble() * 2 - 1) * tb), (float)((Rnd.NextDouble() * 2 - 1) * tb));
                g.Clear(C(10, 2, 2));
                if (ms < MwUsuario)
                {
                    bool par = (int)Math.Floor(ms / 220.0) % 2 == 0;
                    using (var b = new SolidBrush(par ? C(150, 0, 0) : C(40, 0, 0))) g.FillRectangle(b, -20, -20, W + 40, H + 40);
                    Intros.SxSirena(g, 70, 70, ms); Intros.SxSirena(g, W - 70, 70, ms + 180); Intros.SxSirena(g, 70, H - 60, ms + 90); Intros.SxSirena(g, W - 70, H - 60, ms + 270);
                    MwCinta(g, 0, W, 26, ms); MwCinta(g, H - 26, W, 26, -ms);
                    float esc = (float)(1.0 + 0.08 * Math.Sin(ms / 90.0));
                    var gs = g.Save(); g.TranslateTransform(W / 2f, H / 2f - 30); g.ScaleTransform(esc, esc);
                    TextoContorno(g, "⚠ ALERTA DE AUTOINSERT ⚠", "Arial Black", 34, -300, -26, par ? C(255, 255, 255) : C(255, 230, 0), 8);
                    g.Restore(gs);
                    if (ms > 1100)
                    {
                        string tx = "SE HA DETECTADO UN FURRY EN EL PANEL";
                        using (var fs = FntP("Arial Black", 13))
                        {
                            float tw = g.MeasureString(tx, fs).Width;
                            using (var b = new SolidBrush(C(200, 0, 0, 0))) g.FillRectangle(b, (W - tw) / 2 - 10, H / 2f + 22, tw + 20, 30);
                            using (var b = new SolidBrush(C(255, 230, 0))) g.DrawString(tx, fs, b, (W - tw) / 2, H / 2f + 26);
                        }
                    }
                    if (ms > 2000) TextoContorno(g, "NIVEL DE AMENAZA: MÁXIMO", "Arial Black", 14, W / 2f - 130, H / 2f + 62, C(255, 255, 255), 4);
                }
                else if (ms < MwVideo)
                {
                    int q = ms - MwUsuario;
                    using (var b = new SolidBrush(C(30, 4, 4))) g.FillRectangle(b, -20, -20, W + 40, H + 40);
                    using (var b = new SolidBrush(C(40, 255, 40, 40)))
                        for (int i = 0; i < 14; i++) { double an = ms / 900.0 + i * Math.PI / 7; g.FillPie(b, W / 2f - 600, H / 2f - 600, 1200, 1200, (float)(an * 180 / Math.PI), 12); }
                    float cw = 420, ch = 78, zoom = (float)(1.0 + 0.6 * Math.Max(0.0, 1 - q / 250.0) + (q > 2400 && q < 2700 ? 0.25 * (1 - (q - 2400) / 300.0) : 0));
                    var gs = g.Save(); g.TranslateTransform(W / 2f, H / 2f); g.ScaleTransform(zoom, zoom);
                    if (disc != null)
                    {
                        using (var b = new SolidBrush(C(30, 31, 34))) g.FillRectangle(b, -cw / 2 - 8, -ch / 2 - 8, cw + 16, ch + 16);
                        g.DrawImage(disc, -cw / 2, -ch / 2, cw, ch);
                    }
                    g.Restore(gs);
                    if (q > 500) Intros.SxCirculo(g, W / 2 + 30, H / 2 - 8, 150, 36, Math.Min(1.0, (q - 500) / 400.0));
                    if (q > 1400) Intros.SxCirculo(g, W / 2 + 26, H / 2 - 6, 170, 52, Math.Min(1.0, (q - 1400) / 400.0));
                    int n = Math.Min(40, q / 90);
                    for (int i = 0; i < n; i++)
                    {
                        double an = i * 2.399 + 0.3, dist = 120 + (i * 37) % 140;
                        double tx = W / 2.0 + 30 + Math.Cos(an) * 70, ty = H / 2.0 - 8 + Math.Sin(an) * 26;
                        double px = tx + Math.Cos(an) * (dist - 100), py = ty + Math.Sin(an) * (dist - 100) * 0.6, bote = 6 * Math.Sin(ms / 110.0 + i);
                        Intros.SxFlecha(g, px + Math.Cos(an) * bote, py + Math.Sin(an) * bote, an, 60 + (i % 5) * 14, 0.7 + (i % 3) * 0.25);
                    }
                    if (q > 1000) TextoContorno(g, "100% REAL NO FAKE", "Arial Black", 22, 30, 26, C(255, 230, 0), 6);
                    if (q > 1800) TextoContorno(g, "¡¿ES ÉL?!", "Arial Black", 30, W - 230, H - 74, C(255, 255, 255), 7);
                    if (q > 2400) TextoContorno(g, "joselitoo79", "Arial Black", 18, 30, H - 52, C(255, 80, 80), 5);
                }
                else if (ms < MwFinal)
                {
                    int vm = ms - MwVideo; int idx = Math.Min(MwFotos - 1, (int)Math.Floor(vm * MwFps / 1000.0));
                    if (idx != vidIdx)
                    {
                        var nueva = Img("skins\\mathew\\video\\" + (idx + 1).ToString("000") + ".jpg");
                        if (nueva != null) { vid?.Dispose(); vid = nueva; vidIdx = idx; }
                    }
                    g.Clear(Color.Black);
                    if (vid != null)
                    {
                        DibujarCubriendo(g, vid, W, H, 1f, 0.5f, 0.5f);
                        using (var b = new SolidBrush(C(175, 0, 0, 0))) g.FillRectangle(b, -20, -20, W + 40, H + 40);
                        float vw = (float)H * vid.Width / vid.Height;
                        g.DrawImage(vid, (W - vw) / 2, 0, vw, H);
                        using (var pen = new Pen(C(255, 210, 120), 2)) g.DrawRectangle(pen, (W - vw) / 2, 0, vw, H);
                    }
                }
                else
                {
                    int q = ms - MwFinal;
                    if (fondo != null) DibujarCubriendo(g, fondo, W, H, (float)(1.2 + q / 40000.0), 0.5f, 0.5f);
                    using (var b = new SolidBrush(C(90, 40, 10, 0))) g.FillRectangle(b, -20, -20, W + 40, H + 40);
                    using (var b = new SolidBrush(C(50, 255, 240, 190)))
                        for (int i = 0; i < 18; i++) { double an = ms / 1400.0 + i * Math.PI / 9; g.FillPie(b, (float)(W * 0.3 - 700), (float)(H * 0.55 - 700), 1400, 1400, (float)(an * 180 / Math.PI), 8); }
                    if (fur != null)
                    {
                        double qs = Math.Min(1.0, q / 500.0), cae = (1 - qs) * (1 - qs), nh = H * 1.02, nw = fur.Width * nh / fur.Height;
                        g.DrawImage(fur, (float)(W * 0.3 - nw * 0.38), (float)(H - nh - cae * H * 1.2 + 6), (float)nw, (float)nh);
                    }
                    string letras = "MATHEW";
                    for (int i = 0; i < letras.Length; i++)
                    {
                        int ti = q - 1600 - i * 150; if (ti < 0) continue;
                        float sc = (float)(1.0 + 1.5 * Math.Max(0.0, 1 - ti / 180.0));
                        var gs = g.Save(); g.TranslateTransform((float)(W * 0.52 + i * 52), (float)(H * 0.42)); g.ScaleTransform(sc, sc);
                        TextoContorno(g, letras[i].ToString(), "Arial Black", 64, -22, -40, C(255, 140, 30), 10);
                        g.Restore(gs);
                    }
                    if (q > 2800) TextoContorno(g, "self insert de joselitoo79", "Arial Black", 15, (float)(W * 0.53), (float)(H * 0.42 + 52), C(255, 255, 255), 5);
                    if (q > 3000)
                        for (int f = 0; f < 4; f++)
                        {
                            double fq = ((q - 3000 + f * 350) % 1400) / 1400.0, fx = W * (0.55 + 0.11 * f), fy = H * (0.12 + 0.05 * (f % 2));
                            int[] cr = { 255, 120, 255, 90 }, cg = { 80, 220, 220, 255 }, cb = { 80, 255, 80, 120 };
                            using (var b = new SolidBrush(C((int)(255 * (1 - fq)), cr[f], cg[f], cb[f])))
                                for (int i = 0; i < 14; i++) { double an = i * Math.PI / 7, dd = 50 * fq; g.FillEllipse(b, (float)(fx + Math.Cos(an) * dd), (float)(fy + Math.Sin(an) * dd + 20 * fq * fq), 4, 4); }
                        }
                    double qf = (ms - (MwFin - 500)) / 500.0;
                    if (qf > 0) using (var b = new SolidBrush(C((int)(255 * Math.Min(1.0, qf)), 255, 255, 255))) g.FillRectangle(b, -20, -20, W + 40, H + 40);
                }
                if (ms < MwVideo || ms >= MwFinal)
                    for (int i = 0; i < MwBooms.Length; i++) { var b = MwBooms[i]; MwExplosion(g, W * b.x, H * b.y, b.r, (ms - b.ms) / 900.0, i); }
                foreach (var b in MwBooms)
                {
                    int d = ms - b.ms;
                    if (b.r >= 110 && d >= 0 && d < 200) using (var br = new SolidBrush(C((int)(230 * (1 - d / 200.0)), 255, 255, 240))) g.FillRectangle(br, -20, -20, W + 40, H + 40);
                }
                g.Restore(gs0);
            }, (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; Sonido("sirena"); Sonido("alarma"); }
                int ms = Environment.TickCount - t0;
                var evs = new System.Collections.Generic.List<(int, string)> { (1600, "alarma"), (MwUsuario, "golpe"), (MwUsuario + 900, "flecha"), (MwUsuario + 1800, "flecha"), (MwUsuario + 3000, "subida"), (MwVideo, "video"), (MwFinal + 1600, "golpe"), (MwFinal + 2800, "tada") };
                foreach (var b in MwBooms) evs.Add((b.ms, b.r >= 110 ? "boom" : "explosion"));
                foreach (var ev in evs) if (ms >= ev.Item1 && hechos.Add(ev.Item1 + ev.Item2)) Sonido(ev.Item2);
                if (ms > MwFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) { vid?.Dispose(); vid = null; ov.Top -= ov.Height / 5; }
            }, msg);
            return true;
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (P.Actores.TryGetValue("M", out var a)) a.Salto = 10;
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. ¡Te abro la web!");
        public override void NoEncontrada(BotonDef b) => Decir($"No encuentro {b.Nombre}. *Mira debajo de la cola.* Tampoco está aquí.");
        public override void ClicActor(string id)
        {
            if (P.Actores.TryGetValue("M", out var a)) a.Salto = 12;
            Decir(Azar(K.Clic));
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            // la luz dorada del vídeo de Homelander, con un panel azul de cuadros (su camisa) detrás de los botones
            g.Clear(C(60, 30, 20));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.5f);
            Degradado(g, 0, 0, 420, H, C(210, 30, 20, 30), C(160, 30, 20, 30), 0);
            Degradado(g, 420, 0, 90, H, C(160, 30, 20, 30), C(0, 30, 20, 30), 0);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 10))
            {
                using (var b = new SolidBrush(C(190, 40, 48, 78))) g.FillPath(b, pan);
                using (var cl = new Pen(C(60, 20, 24, 40), 6))
                {
                    for (int x = 20; x < 400; x += 26) g.DrawLine(cl, x, 62, x, H - 8);
                    for (int y = 70; y < H; y += 26) g.DrawLine(cl, 10, y, 400, y);
                }
                using (var pen = new Pen(C(230, 120, 50), 2)) g.DrawPath(pen, pan);
            }
            // barra de arriba: naranja de panda rojo con los anillos de su cola
            Degradado(g, 0, 0, W, 52, C(214, 100, 40), C(150, 56, 26), 90);
            using (var an = new SolidBrush(C(90, 90, 30, 14))) for (int x = 0; x < W; x += 60) g.FillRectangle(an, x, 0, 22, 52);
            using (var b = new SolidBrush(C(255, 230, 200))) g.FillRectangle(b, 0, 50, W, 2);
            using (var b = new SolidBrush(C(60, 20, 10))) g.FillRectangle(b, 0, 52, W, 3);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // bocadillo crema con borde naranja
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            using (var r = RutaRedonda(bb.X, bb.Y, bb.Width, bb.Height, 10))
            {
                using (var b = new SolidBrush(C(245, 255, 248, 240))) g.FillPath(b, r);
                using (var pen = new Pen(C(230, 120, 50), 2)) g.DrawPath(pen, r);
            }
        }

        // botón de cuadros azules (su camisa) con borde naranja; al pasar el ratón, naranja
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(150, 56, 26) : C(40, 48, 78));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 7 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(240, 140, 60) : enBarra ? C(120, 44, 20) : C(50, 60, 98))) g.FillPath(br, rr);
                if (!hover && !enBarra)
                    using (var cl = new Pen(C(50, 10, 14, 30), 4 * Z)) for (float x = 10 * Z; x < W; x += 18 * Z) g.DrawLine(cl, x, 0, x, H);
                using (var pen = new Pen(C(230, 120, 50), 1.8f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(40, 20, 10) : C(255, 255, 255))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
