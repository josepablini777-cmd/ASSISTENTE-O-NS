// =====================================================================
//  ARRANQUE: logo de JOSEPABLINI CORPORATION + animación de la INACTIVIDAD
//  (Logo-Inicio, Transicion-Inactividad y los In-* de c00lgui). Después, la intro de la skin (Es.Llegar(null)).
//  Todo va sobre IntroOverlay (pasos de 45 ms); SALTAR va directo al final de la fase en curso.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;

namespace Exe
{
    public partial class VentanaPanel
    {
        // ---- tiempos de la inactividad ($InIntro) ----
        const int InGlitch = 3800, InCartel = 5200, InCuenta = 5500, InCuentaFin = 7000, InSello = 7300, InCamarasT = 9000,
                  InOficinaT = 16400, InToken = 20400, InGrito1 = 20900, InNotis = 24900, InNotiCada = 190, InAngela = 29400,
                  InHabla = 31100, InFila = 33700, InGrito = 37100, InFin = 40300;
        const double AltoTung = 1.08;   // $AltoTung

        static readonly string[] InNotisNombres = { "Guillotina", "Static Miku", "Kennyoung", "Tetra", "Velvet", "Painter", "Weathergirl", "Malkuth", "Dybbuk", "Evil Scary", "Soft Fuzzy Man",
            "Pursuer", "Sebastian Solace", "Kasane Teto", "Token", "Zodiac", "Roaring Knight", "Valencina", "Lei Heng", "Artful", "Shedletsky", "Triple Baka", "Kevin", "Gran" };
        static readonly string[] InNotiTextos = { "QUEREMOS ACTUALIZACIÓN", "QUEREMOS ACTUALIZACIÓN", "QUEREMOS ACTUALIZACIÓN", "¿HOLA? ¿MATHEW? QUEREMOS ACTUALIZACIÓN", "UN MES. QUEREMOS ACTUALIZACIÓN" };
        class InCam { public string F, N; public int Ms; public bool Esqueleto; }
        static readonly InCam[] InCamaras = {
            new InCam { F = @"skins\guillotina\callejon.jpg", N = "CALLEJÓN · GUILLOTINA", Ms = 1000 },
            new InCam { F = @"skins\angela\fondo.jpg", N = "SALA DE MONITORES · ANGELA", Ms = 1000 },
            new InCam { F = @"skins\pursuer\bosque.jpg", N = "BOSQUE · PURSUER", Ms = 2400, Esqueleto = true },
            new InCam { F = @"skins\silix\fondo.jpg", N = "CABAÑA · SILIX Y PENDEJA", Ms = 1000 },
            new InCam { F = @"skins\malkuth\fondo.jpg", N = "BIBLIOTECA · MALKUTH", Ms = 1000 },
            new InCam { F = @"skins\zodiac\desierto.jpg", N = "DESIERTO · ZODIAC", Ms = 1000 } };
        class InPj { public string F; public double X, Y, A; }
        static readonly InPj[] InFilaPj = {
            new InPj { F = @"skins\inactividad\pj_smasher.png", X = 625, Y = 425, A = 225 },
            new InPj { F = @"skins\inactividad\pj_roblox.png", X = 735, Y = 430, A = 170 },
            new InPj { F = @"skins\inactividad\pj_soldier.png", X = 690, Y = 440, A = 180 },
            new InPj { F = @"skins\inactividad\pj_malt.png", X = 560, Y = 445, A = 170 },
            new InPj { F = @"skins\inactividad\pj_ventosa.png", X = 655, Y = 450, A = 150 } };

        readonly Dictionary<string, Image> inImgs = new Dictionary<string, Image>();
        int inT0;
        System.Windows.Media.MediaPlayer inMusica;
        readonly HashSet<string> inHechos = new HashSet<string>();
        Image lgImg, lgImg2, lgImg3;

        static int Ri(double v) => (int)Math.Round(v);   // [int] de PowerShell redondea (al par), no trunca

        // ---------------- ayudantes In-* ----------------
        Image InImg(string ruta)
        {
            if (!inImgs.TryGetValue(ruta, out var im)) inImgs[ruta] = im = System.IO.File.Exists(App.Ruta(ruta)) ? G.Img(ruta) : null;
            return im;
        }

        void InLiberar()
        {
            foreach (var i in inImgs.Values.ToList()) { try { i?.Dispose(); } catch { } }
            inImgs.Clear(); inT0 = 0;
            if (inMusica != null) { try { inMusica.Stop(); inMusica.Close(); } catch { } inMusica = null; }
        }

        System.Windows.Media.MediaPlayer InSonar(string ruta, double vol = 1.0)
        {
            if (!App.Aj.Sonido) return null;
            try
            {
                var mp = new System.Windows.Media.MediaPlayer();
                mp.Open(new Uri(App.Ruta(ruta)));
                mp.Volume = Math.Max(0.0, Math.Min(1.0, vol * App.Aj.Volumen / 100.0)); mp.Play();
                IReproductores.Add(mp);
                if (IReproductores.Count > 40) { try { IReproductores[0].Close(); } catch { } IReproductores.RemoveAt(0); }
                return mp;
            }
            catch { return null; }
        }

        static void InTxt(Graphics g, string t, string fam, double pt, FontStyle st, Color c, float x, float y)
        { using (var f = G.FntP(fam, pt, st)) using (var b = new SolidBrush(c)) g.DrawString(t, f, b, x, y); }
        static void InRect(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }

        // el logo nuevo (panda rojo en un anillo + JOSEPABLINI / CORPORATION), hecho una vez en una imagen
        Image InLogoJC()
        {
            if (inImgs.TryGetValue("#jc", out var ya)) return ya;
            var bm = new Bitmap(1500, 182);
            using (var gl = Graphics.FromImage(bm))
            using (var rojo = new SolidBrush(G.C(235, 0, 0)))
            {
                gl.SmoothingMode = SmoothingMode.AntiAlias; gl.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var pen = new Pen(G.C(235, 0, 0), 12)) gl.DrawEllipse(pen, 8, 8, 166, 166);
                var pd = InImg(@"skins\inactividad\panda_rojo.png");
                if (pd != null) { float ph = 118, pw = pd.Width * ph / pd.Height; gl.DrawImage(pd, 91 - pw / 2, 91 - ph / 2 + 4, pw, ph); }
                foreach (var (t, y, a) in new[] { ("JOSEPABLINI", 0f, 118f), ("C O R P O R A T I O N", 128f, 50f) })
                    using (var pa = new GraphicsPath())
                    {
                        pa.AddString(t, G.Familia("Arial Black"), 0, 100f, new PointF(0, 0), StringFormat.GenericDefault);
                        var bo = pa.GetBounds();
                        using (var mx = new Matrix())
                        {
                            mx.Translate(205, y); mx.Scale(1290 / bo.Width, a / bo.Height); mx.Translate(-bo.X, -bo.Y);
                            pa.Transform(mx); gl.FillPath(rojo, pa);
                        }
                    }
            }
            inImgs["#jc"] = bm; return bm;
        }

        // un trozo horizontal de una imagen (para el glitch)
        static void InTira(Graphics g, Image img, double x, double y, double w0, double h0, int i, int n, double dx)
        {
            float sy = (float)img.Height * i / n, sh = (float)img.Height / n;
            g.DrawImage(img, new RectangleF((float)(x + dx), (float)(y + h0 * i / n), (float)w0, (float)(h0 / n + 0.5)), new RectangleF(0, sy, img.Width, sh), GraphicsUnit.Pixel);
        }

        void InTorre(Graphics g, int W, int H, int ms)
        {
            var im = InImg(@"skins\inactividad\torre.jpg"); if (im == null) return;
            double sc = (double)W / im.Width * 1.04, alto = im.Height * sc, ancho = im.Width * sc;
            double q = Math.Min(1.0, ms / 3500.0); q = 1 - Math.Pow(1 - q, 3);
            double x0 = (W - ancho) / 2, y0 = -(alto - H) * q + Math.Sin(ms / 900.0) * 2;
            g.DrawImage(im, (float)x0, (float)y0, (float)ancho, (float)alto);
            double lx = x0 + 265 * sc, ly = y0 + 824 * sc, lw = 750 * sc, lh = 91 * sc;
            var ara = InImg(@"skins\inactividad\arasaka.png"); var jc = InLogoJC();
            if (ms < InGlitch) { if (ara != null) g.DrawImage(ara, (float)lx, (float)ly, (float)lw, (float)lh); }
            else if (ms < InGlitch + 900)
            {
                // el logo se rompe en tiras que tiemblan y, poco a poco, las tiras ya son del logo nuevo
                q = (ms - InGlitch) / 900.0; var rn = new Random(Ri(ms / 50.0)); int n = 9;
                for (int i = 0; i < n; i++)
                {
                    bool nuevo = rn.NextDouble() < q; double dx = (rn.NextDouble() - 0.5) * 60 * (1 - Math.Abs(q - 0.5));
                    var img = nuevo ? jc : ara;
                    if (img != null) InTira(g, img, lx, ly, lw, lh, i, n, dx);
                }
                // separación de colores y barras de ruido
                InRect(g, Color.FromArgb(60, 0, 255, 255), (float)(lx + 6), (float)ly, (float)lw, (float)lh);
                for (int i = 0; i < 5; i++) InRect(g, Color.FromArgb(120, 255, 255, 255), 0, rn.Next(0, H), W, rn.Next(1, 4));
            }
            else
            {
                // el logo nuevo, con un brillo que late
                double br = 0.5 + 0.5 * Math.Sin((ms - InGlitch) / 260.0);
                using (var b = new SolidBrush(Color.FromArgb(Ri(40 + 40 * br), 255, 0, 0))) g.FillEllipse(b, (float)(lx - 30), (float)(ly - 20), (float)(lw + 60), (float)(lh + 40));
                g.DrawImage(jc, (float)lx, (float)ly, (float)lw, (float)lh);
            }
            // comunicado de la empresa arriba
            if (ms >= InCartel)
            {
                q = Math.Min(1.0, (ms - InCartel) / 300.0); double px = W * 0.12, pw = W * 0.76, py = 14 - (1 - q) * 130, ph = 104;
                InRect(g, Color.FromArgb(225, 12, 12, 16), (float)px, (float)py, (float)pw, (float)ph);
                InRect(g, G.C(200, 0, 0), (float)px, (float)py, (float)pw, 20);
                using (var pen = new Pen(G.C(200, 0, 0), 2)) g.DrawRectangle(pen, (float)px, (float)py, (float)pw, (float)ph);
                InTxt(g, "COMUNICADO INTERNO  ·  JOSEPABLINI CORPORATION", "Bahnschrift", 9, FontStyle.Bold, Color.White, (float)(px + 8), (float)(py + 2));
                InTxt(g, "DÍAS SIN ACTUALIZACIÓN:", "Bahnschrift", 20, FontStyle.Bold, G.C(230, 230, 230), (float)(px + 14), (float)(py + 36));
                int dias = ms < InCuenta ? 0 : Ri(Math.Min(30.0, 30.0 * (ms - InCuenta) / (InCuentaFin - InCuenta)));
                InTxt(g, dias.ToString("00"), "Bahnschrift", 40, FontStyle.Bold, G.C(255, 40, 40), (float)(px + pw - 110), (float)(py + 22));
                InTxt(g, "(1 MES)", "Bahnschrift", 9, FontStyle.Bold, G.C(170, 170, 170), (float)(px + pw - 64), (float)(py + 82));
                if (ms >= InSello)
                {
                    q = Math.Min(1.0, (ms - InSello) / 160.0); double esc = 2.6 - 1.6 * q;
                    var gs = g.Save(); g.TranslateTransform((float)(px + pw * 0.42), (float)(py + ph + 26)); g.RotateTransform(-7); g.ScaleTransform((float)esc, (float)esc);
                    int al = Ri(255 * q);
                    using (var pen = new Pen(Color.FromArgb(al, 220, 0, 0), 4)) g.DrawRectangle(pen, -170, -20, 340, 40);
                    using (var fm = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                    using (var f = G.FntP("Arial Black", 15)) using (var b = new SolidBrush(Color.FromArgb(al, 220, 0, 0)))
                        g.DrawString("INACTIVIDAD DETECTADA", f, b, new RectangleF(-170, -20, 340, 40), fm);
                    g.Restore(gs);
                }
            }
        }

        // cámaras de seguridad: los sitios de los asistentes, vacíos
        void InCamara(Graphics g, int W, int H, int ms)
        {
            int tc = ms - InCamarasT, i = 0;
            while (i < InCamaras.Length - 1 && tc >= InCamaras[i].Ms) { tc -= InCamaras[i].Ms; i++; }
            var cam = InCamaras[i]; var im = InImg(cam.F);
            if (im != null)
            {
                // blanco y negro con un toque verde (cámara de seguridad)
                var cm = new ColorMatrix();
                cm.Matrix00 = 0.30f; cm.Matrix10 = 0.59f; cm.Matrix20 = 0.11f;
                cm.Matrix01 = 0.36f; cm.Matrix11 = 0.66f; cm.Matrix21 = 0.14f;
                cm.Matrix02 = 0.30f; cm.Matrix12 = 0.59f; cm.Matrix22 = 0.11f;
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm);
                    double z = 1.04 + 0.06 * tc / cam.Ms, s0 = Math.Max((double)W / im.Width, (double)H / im.Height) * z;
                    double dw = im.Width * s0, dh = im.Height * s0;
                    g.DrawImage(im, new Rectangle((int)((W - dw) / 2), (int)((H - dh) / 2), (int)dw, (int)dh), 0, 0, im.Width, im.Height, GraphicsUnit.Pixel, ia);
                    // el esqueleto corriendo de un lado a otro (cruza y vuelve en espejo)
                    int te = tc - 150;
                    if (cam.Esqueleto && te >= 0 && te < 2 * 22 * 48)
                    {
                        bool vuelta = te >= 22 * 48; int nf = 1 + (int)Math.Floor((te % (22 * 48)) / 48.0);
                        var es = InImg(string.Format(@"skins\inactividad\esqueleto\{0:00}.png", Math.Min(22, nf)));
                        if (es != null)
                        {
                            double ew = W * 1.05, eh = es.Height * ew / es.Width, ex = -W * 0.02, ey = H - eh - 18;
                            var dest = vuelta ? new[] { new Point((int)(ex + ew), (int)ey), new Point((int)ex, (int)ey), new Point((int)(ex + ew), (int)(ey + eh)) }
                                              : new[] { new Point((int)ex, (int)ey), new Point((int)(ex + ew), (int)ey), new Point((int)ex, (int)(ey + eh)) };
                            g.DrawImage(es, dest, new Rectangle(0, 0, es.Width, es.Height), GraphicsUnit.Pixel, ia);
                        }
                    }
                }
            }
            using (var ln = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) for (int y = 0; y < H; y += 3) g.FillRectangle(ln, 0, y, W, 1);
            // estática al cambiar de cámara
            if (tc < 140)
            {
                var rn = new Random(Ri(ms / 30.0));
                for (int k = 0; k < 160; k++) { int c0 = rn.Next(0, 256); InRect(g, Color.FromArgb(220, c0, c0, c0), rn.Next(0, W), rn.Next(0, H), rn.Next(8, 60), rn.Next(2, 9)); }
            }
            var blanco = G.C(235, 235, 235);
            if (Ri(ms / 500.0) % 2 == 0) using (var b = new SolidBrush(G.C(230, 20, 20))) g.FillEllipse(b, 16, 15, 10, 10);
            InTxt(g, "REC   CAM 0" + (i + 1) + "  ·  " + cam.N, "Consolas", 10, FontStyle.Bold, blanco, 30, 12);
            InTxt(g, string.Format("01/12/2026  03:{0:00}:{1:00}", 14 + i, Ri(tc / 1000.0 * 7 + 11)), "Consolas", 10, FontStyle.Bold, blanco, W - 180, 12);
            InTxt(g, "ASISTENTES PRESENTES: 0", "Consolas", 10, FontStyle.Bold, G.C(255, 90, 90), 16, H - 26);
            InTxt(g, "ÚLTIMA ACTIVIDAD: HACE 30 DÍAS", "Consolas", 10, FontStyle.Bold, blanco, W - 236, H - 26);
            using (var pe = new Pen(blanco, 2))
                foreach (var e in new[] { new[] { 10, 10, 1, 1 }, new[] { W - 10, 10, -1, 1 }, new[] { 10, H - 10, 1, -1 }, new[] { W - 10, H - 10, -1, -1 } })
                { g.DrawLine(pe, e[0], e[1], e[0] + 22 * e[2], e[1]); g.DrawLine(pe, e[0], e[1], e[0], e[1] + 22 * e[3]); }
        }

        // dibuja una imagen en coordenadas de la foto de la oficina
        static void InEnOficina(Graphics g, (float S, float X, float Y) rc, Image img, double x, double y, double w0, double h0)
        { if (img != null) g.DrawImage(img, (float)(rc.X + x * rc.S), (float)(rc.Y + y * rc.S), (float)(w0 * rc.S), (float)(h0 * rc.S)); }

        void InOficina(Graphics g, int W, int H, int ms, bool conAngela)
        {
            var of = InImg(@"skins\inactividad\oficina.jpg"); if (of == null) return;
            double z, fx, fy, q;
            if (!conAngela) { q = Math.Min(1.0, (ms - InOficinaT) / 4000.0); z = 1.0 + 0.55 * q; fx = 0.27; fy = 0.6; }
            else if (ms < InGrito) { z = 1.12; fx = 0.55; fy = 0.6; }
            else { q = Math.Min(1.0, (ms - InGrito) / 350.0); z = 1.12 + 1.5 * q; fx = 0.55 - 0.3 * q; fy = 0.6 - 0.12 * q; }
            var gs = g.Save();
            if (conAngela && ms >= InGrito) { var rt = new Random(Ri(ms / 40.0)); g.TranslateTransform(rt.Next(-9, 10), rt.Next(-9, 10)); }
            var rc = G.DibujarCubriendo(g, of, W, H, (float)z, (float)fx, (float)fy);
            // Mathew en su silla, detrás de la mesa, dándole al teclado
            var mt = InImg(@"skins\inactividad\mathew_oficina.png");
            if (mt != null)
            {
                double ma = 262, mw = mt.Width * ma / mt.Height, bote = !conAngela ? Math.Abs(Math.Sin(ms / 110.0)) * 2 : 0;
                if (conAngela && ms >= InGrito) bote = -6;
                InEnOficina(g, rc, mt, 197 - mw * 0.39, 158 - bote, mw, ma);
            }
            InEnOficina(g, rc, InImg(@"skins\inactividad\oficina_mesa.png"), 90, 220, 240, 225);
            if (conAngela)
            {
                // los que quieren participar, uno detrás de otro
                for (int i = 0; i < InFilaPj.Length; i++)
                {
                    int tf = ms - InFila - i * 380; if (tf < 0) continue;
                    var c = InFilaPj[i]; var img = InImg(c.F); if (img == null) continue;
                    double po = tf < 180 ? 1.25 * tf / 180 : tf < 300 ? 1.25 - 0.25 * (tf - 180) / 120 : 1.0;
                    double ca = c.A * po, cw = img.Width * ca / img.Height;
                    InEnOficina(g, rc, img, c.X - cw / 2, c.Y - ca, cw, ca);
                }
                // Angela entra andando, tan tranquila
                var ang = InImg(@"skins\angela\a_angela.png");
                if (ang != null)
                {
                    int ta = ms - InAngela; q = Math.Min(1.0, ta / 1700.0); double ax = 880 - 465 * q;
                    double ab = q < 1 ? Math.Abs(Math.Sin(ta / 140.0)) * 4 : 0, aa = 250, aw = ang.Width * aa / ang.Height;
                    InEnOficina(g, rc, ang, ax - aw / 2, 430 - aa - ab, aw, aa);
                }
            }
            g.Restore(gs);
            if (!conAngela && ms < InOficinaT + 2600)
            {
                // cartel de dibujos animados
                InRect(g, G.C(255, 220, 60), 14, 12, 372, 30);
                using (var pen = new Pen(G.C(20, 20, 20), 3)) g.DrawRectangle(pen, 14, 12, 372, 30);
                InTxt(g, "MIENTRAS TANTO, EN LA OFICINA DEL JEFE...", "Arial Black", 10, FontStyle.Regular, G.C(20, 20, 20), 22, 18);
            }
            if (conAngela && ms >= InHabla && ms < InGrito)
            {
                const string txt = "Mathew, tenemos a mucha gente que quiere participar.";
                int n = Math.Min(txt.Length, Ri((ms - InHabla) / 45.0));
                InRect(g, Color.FromArgb(230, 10, 14, 22), 40, 10, W - 80, 56);
                using (var pen = new Pen(G.C(255, 176, 50), 2)) g.DrawRectangle(pen, 40, 10, W - 80, 56);
                InTxt(g, "ANGELA", "Bahnschrift", 10, FontStyle.Bold, G.C(255, 176, 50), 52, 14);
                InTxt(g, txt.Substring(0, n), "Bahnschrift", 13, FontStyle.Regular, G.C(235, 235, 235), 52, 34);
            }
            if (conAngela && ms >= InGrito)
            {
                q = (ms - InGrito) / 2600.0; int n = Math.Min(26, 3 + Ri(23 * q));
                InRect(g, Color.FromArgb(Ri(70 + 50 * Math.Abs(Math.Sin(ms / 90.0))), 200, 0, 0), 0, 0, W, H);
                string txt = new string('A', n) + "H";
                double tam = Math.Min(60.0, (W - 30) / Math.Max(1.0, G.AnchoTexto(txt, "Arial Black", 60) / 60.0));
                var rn = new Random(Ri(ms / 50.0));
                G.TextoContorno(g, txt, "Arial Black", (float)tam, 15 + rn.Next(-6, 7), (float)(H / 2 - tam * 0.7 + rn.Next(-6, 7)), G.C(255, 230, 40), 9);
            }
        }

        // la pantalla del Fortnite: el token pirata, Mathew en la esquina y luego las notificaciones
        void InPantalla(Graphics g, int W, int H, int ms)
        {
            var tk = InImg(@"skins\inactividad\token.jpg");
            if (tk != null) G.DibujarCubriendo(g, tk, W, H, (float)(1.0 + 0.12 * Math.Min(1.0, (ms - InToken) / 4500.0)), 0.5f, 0.4f);
            if (ms < InToken + 350) InRect(g, Color.FromArgb(Ri(255 * (1 - (ms - InToken) / 350.0)), 255, 240, 180), 0, 0, W, H);
            // Mathew en la esquina (solo el busto), temblando de emoción
            var mt = InImg(@"skins\inactividad\mathew_oficina.png");
            if (mt != null && ms >= InGrito1)
            {
                double q = Math.Min(1.0, (ms - InGrito1) / 260.0), bh = 170, bw = mt.Width * bh / (mt.Height * 0.42);
                var rn = new Random(Ri(ms / 45.0)); int tiembla = ms < InNotis ? 4 : 1;
                int dx = rn.Next(-tiembla, tiembla + 1), dy = rn.Next(-tiembla, tiembla + 1);
                InRect(g, G.C(20, 20, 20), (float)(6 + dx), (float)(H - bh * q - 6 + dy), (float)(bw * 0.78 + 8), (float)(bh + 10));
                g.DrawImage(mt, new RectangleF((float)(10 + dx), (float)(H - bh * q - 2 + dy), (float)(bw * 0.78), (float)bh), new RectangleF(mt.Width * 0.02f, 0, mt.Width * 0.78f, mt.Height * 0.42f), GraphicsUnit.Pixel);
                if (ms < InNotis)
                {
                    int n = Math.Min(9, 1 + Ri((ms - InGrito1) / 250.0));
                    string txt = "¡ME HA SALID" + new string('O', n) + " EL TOK" + new string('E', n) + "N!";
                    double tam = Math.Min(34.0, (W - bw * 0.78 - 40) / Math.Max(1.0, G.AnchoTexto(txt, "Arial Black", 34) / 34.0));
                    G.TextoContorno(g, txt, "Arial Black", (float)tam, (float)(bw * 0.78 + 26 + dx), (float)(H - 60 + dy), G.C(255, 220, 40), 7);
                }
                else if (ms > InNotis + 1600) G.TextoContorno(g, "...¿eh?", "Arial Black", 18, (float)(bw * 0.78 + 26), H - 40, G.C(255, 255, 255), 5);
            }
            // notificaciones de los asistentes: QUEREMOS ACTUALIZACIÓN
            if (ms >= InNotis)
            {
                int n = Math.Min(InNotisNombres.Length, 1 + Ri((ms - InNotis) / (double)InNotiCada));
                for (int i = 0; i < n; i++)
                {
                    string nom = InNotisNombres[i]; int tn = ms - InNotis - i * InNotiCada;
                    var rn = new Random(1000 + i); double nx, ny;
                    if (i < 4) { nx = W - 262; ny = H - 64 - i * 60; } else { nx = rn.Next(-20, (int)(W - 220)); ny = rn.Next(-10, (int)(H - 50)); }
                    nx += Math.Max(0.0, 1 - tn / 140.0) * 80;
                    InRect(g, Color.FromArgb(245, 32, 32, 36), (float)nx, (float)ny, 250, 54);
                    InRect(g, G.C(220, 30, 30), (float)nx, (float)ny, 4, 54);
                    using (var pen = new Pen(G.C(80, 80, 90), 1)) g.DrawRectangle(pen, (float)nx, (float)ny, 250, 54);
                    Skin k; Image ic = null;
                    if (App.Skins != null && App.Skins.TryGetValue(nom, out k) && k != null && k.Tiene("Gif")) ic = InImg(k.S("Gif"));
                    if (ic != null)
                    {
                        var gi = g.Save(); g.SetClip(new RectangleF((float)(nx + 10), (float)(ny + 7), 40, 40));
                        double s1 = Math.Max(40.0 / ic.Width, 40.0 / ic.Height); g.DrawImage(ic, (float)(nx + 30 - ic.Width * s1 / 2), (float)(ny + 7), (float)(ic.Width * s1), (float)(ic.Height * s1)); g.Restore(gi);
                    }
                    InTxt(g, nom, "Segoe UI", 8, FontStyle.Bold, G.C(200, 200, 205), (float)(nx + 56), (float)(ny + 6));
                    using (var f = G.FntP("Segoe UI", 8.5, FontStyle.Bold)) g.DrawString(InNotiTextos[i % InNotiTextos.Length], f, Brushes.White, new RectangleF((float)(nx + 56), (float)(ny + 22), 190, 30));
                }
            }
        }

        // ---------------- Transicion-Inactividad ----------------
        void TransicionInactividad()
        {
            inT0 = 0; inHechos.Clear();
            IDespues = () => { InLiberar(); Es.Llegar(null); };
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                int ms = inT0 > 0 ? Environment.TickCount - inT0 : 0;
                g.Clear(Color.Black);
                if (ms < InCamarasT) InTorre(g, W, H, ms);
                else if (ms < InOficinaT) InCamara(g, W, H, ms);
                else if (ms < InToken) InOficina(g, W, H, ms, false);
                else if (ms < InAngela) InPantalla(g, W, H, ms);
                else InOficina(g, W, H, ms, true);
                double ne = ms < 700 ? 1 - ms / 700.0 : ms > InFin - 500 ? Math.Min(1.0, (ms - InFin + 500) / 500.0) : 0;
                if (ne > 0) InRect(g, Color.FromArgb(Ri(255 * ne), 0, 0, 0), 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { inT0 = Environment.TickCount; InSonar(@"skins\inactividad\dron.wav", 0.8); }
                int ms = Environment.TickCount - inT0;
                void Una(string clave, int cuando, string ruta, double vol) { if (ms >= cuando && inHechos.Add(clave)) InSonar(ruta, vol); }
                Una("glitch", InGlitch, @"skins\inactividad\glitch.wav", 0.8);
                Una("sello", InSello, @"skins\inactividad\sello.wav", 1.0);
                if (ms >= InCuenta && ms < InCuentaFin) Una("tic" + Ri((ms - InCuenta) / 150.0), 0, @"skins\inactividad\tic.wav", 0.6);
                int ini = InCamarasT; for (int i = 0; i < InCamaras.Length; i++) { Una("cam" + i, ini, @"skins\inactividad\cam.wav", 0.7); ini += InCamaras[i].Ms; }
                Una("teclas", InOficinaT + 300, @"skins\inactividad\teclas.wav", 0.8);
                Una("token", InToken, @"skins\mathew\tada.wav", 1.0);
                Una("grito1", InGrito1, @"skins\mathew\subida.wav", 0.8);
                if (ms >= InNotis) { int d = Ri((ms - InNotis) / (double)(InNotiCada * 2)); if (d < 12) Una("ding" + d, 0, @"skins\inactividad\ding.wav", 0.7); }
                if (ms >= InAngela && inHechos.Add("musica")) inMusica = InSonar(@"skins\angela\neutral1.mp3", 0.5);
                if (ms >= InAngela && ms < InAngela + 1700) Una("paso" + Ri((ms - InAngela) / 280.0), 0, @"skins\inactividad\paso.wav", 0.6);
                if (ms >= InFila) { int d = Ri((ms - InFila) / 380.0); if (d < InFilaPj.Length) Una("pop" + d, 0, @"skins\inactividad\pop.wav", 0.7); }
                if (ms >= InGrito && inHechos.Add("grito")) { InSonar(@"skins\inactividad\grito.wav", 0.9); if (inMusica != null) { try { inMusica.Stop(); } catch { } } }
                if (ms > InFin && IPaso < ITotal - 2) IPaso = ITotal - 2;
            };
            IntroOverlay(2000, pintar, alTick, ""); IDelPanel = true;
        }

        // ---------------- Logo-Inicio: JOSEPABLINI CORPORATION ----------------
        void LogoInicio()
        {
            lgImg = System.IO.File.Exists(App.Ruta(@"skins\logo\logo.png")) ? G.Img(@"skins\logo\logo.png") : null;
            lgImg2 = System.IO.File.Exists(App.Ruta(@"skins\logo\tung.png")) ? G.Img(@"skins\logo\tung.png") : null;
            lgImg3 = System.IO.File.Exists(App.Ruta(@"skins\logo\randy.png")) ? G.Img(@"skins\logo\randy.png") : null;
            IRecursos.Clear(); foreach (var im in new[] { lgImg, lgImg2, lgImg3 }) if (im != null) IRecursos.Add(im);
            // después del logo, la animación de la inactividad (y ella ya da paso a la intro de la skin)
            IDespues = TransicionInactividad;
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.Clear(Color.Black);
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                // aparece poco a poco y se apaga al final
                double a = p < 20 ? p / 20.0 : p > 112 ? Math.Max(0.0, (128 - p) / 16.0) : 1.0;
                if (lgImg != null)
                {
                    // el panda y, a su lado, su compañero; los dos de busto y apoyados a la misma altura
                    double alto = H * 0.56, z = 1 + p * 0.0008;
                    var cm = new ColorMatrix { Matrix33 = (float)a };
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        double dh = alto * z, dw = lgImg.Width * dh / lgImg.Height;
                        double suelo = H * 0.66 - 8, th2 = Math.Min(dh * AltoTung, suelo - 6);
                        dh = Math.Min(dh, th2 / AltoTung); dw = lgImg.Width * dh / lgImg.Height;
                        double tw2 = lgImg2 != null ? lgImg2.Width * th2 / lgImg2.Height : 0;
                        // a la izquierda Randy (solo la parte de arriba), con los ojos a la altura de los del panda
                        double rh = dh * 0.92, rw = lgImg3 != null ? lgImg3.Width * rh / lgImg3.Height : 0;
                        double total = (lgImg3 != null ? rw * 0.82 : 0) + dw + (lgImg2 != null ? tw2 - dw * 0.06 : 0);
                        // si no cabe (ventana estrecha), se encoge todo un poco
                        double esc = Math.Min(1.0, (W - 16) / Math.Max(1.0, total));
                        dh *= esc; dw *= esc; th2 *= esc; tw2 *= esc; rh *= esc; rw *= esc; total *= esc;
                        double x0 = W / 2.0 - total / 2, xp = x0 + (lgImg3 != null ? rw * 0.82 : 0);
                        if (lgImg3 != null) g.DrawImage(lgImg3, new Rectangle((int)x0, (int)(suelo - dh + dh * 0.104), (int)rw, (int)rh), 0, 0, lgImg3.Width, lgImg3.Height, GraphicsUnit.Pixel, ia);
                        g.DrawImage(lgImg, new Rectangle((int)xp, (int)(suelo - dh), (int)dw, (int)dh), 0, 0, lgImg.Width, lgImg.Height, GraphicsUnit.Pixel, ia);
                        if (lgImg2 != null) g.DrawImage(lgImg2, new Rectangle((int)(xp + dw * 0.94), (int)(suelo - th2), (int)tw2, (int)th2), 0, 0, lgImg2.Width, lgImg2.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                // nombre de la empresa con líneas a los lados
                double ty = lgImg != null ? H * 0.66 : H * 0.38;
                const string tit = "J O S E P A B L I N I    C O R P O R A T I O N";
                var f1 = G.FntP("Georgia", 22, FontStyle.Bold);
                float tw = g.MeasureString(tit, f1).Width;
                // en ventanas estrechas la letra se encoge para que quepa
                if (tw > W - 150) { f1.Dispose(); f1 = G.FntP("Georgia", 22 * (W - 150) / tw, FontStyle.Bold); tw = g.MeasureString(tit, f1).Width; }
                using (f1)
                using (var blanco = new SolidBrush(Color.FromArgb(Ri(255 * a), 236, 236, 236)))
                using (var ln = new Pen(Color.FromArgb(Ri(150 * a), 200, 200, 200), 1))
                {
                    g.DrawString(tit, f1, blanco, (float)(W / 2.0 - tw / 2), (float)ty);
                    g.DrawLine(ln, (float)(W / 2.0 - tw / 2 - 70), (float)(ty + 17), (float)(W / 2.0 - tw / 2 - 12), (float)(ty + 17));
                    g.DrawLine(ln, (float)(W / 2.0 + tw / 2 + 12), (float)(ty + 17), (float)(W / 2.0 + tw / 2 + 70), (float)(ty + 17));
                }
                // lema: aparece un poco después
                if (p >= 30)
                {
                    double b = Math.Min(1.0, (p - 30) / 14.0) * a;
                    const string lema = "Fear the Spaggety Code, Build the Larp";
                    var f2 = G.FntP("Georgia", 13, FontStyle.Italic);
                    float lw = g.MeasureString(lema, f2).Width;
                    if (lw > W - 40) { f2.Dispose(); f2 = G.FntP("Georgia", 13 * (W - 40) / lw, FontStyle.Italic); lw = g.MeasureString(lema, f2).Width; }
                    using (f2) using (var br = new SolidBrush(Color.FromArgb(Ri(255 * b), 160, 160, 160)))
                        g.DrawString(lema, f2, br, (float)(W / 2.0 - lw / 2), (float)(ty + 44));
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { try { if (App.Aj.Sonido) new System.Media.SoundPlayer(App.Ruta(@"skins\logo\logo.wav")).Play(); } catch { } }
            };
            IntroOverlay(130, pintar, alTick, ""); IDelPanel = true;
        }
    }
}
