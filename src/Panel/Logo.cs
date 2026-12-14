// =====================================================================
//  ARRANQUE: logo de JOSEPABLINI CORPORATION + "Wake the fuck up, samurai"
//  El vídeo de Johnny Silverhand (skins\logo\samurai: 150 fotogramas a 15 fps + samurai.mp3) y, donde
//  el original pone CYBERPUNK 2077, el logo "c00lgui" con "AHORA EN C#". Después, la intro de la skin (Es.Llegar(null)).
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
        const double AltoTung = 1.08;   // $AltoTung
        Image lgImg, lgImg2, lgImg3;

        static int Ri(double v) => (int)Math.Round(v);   // [int] de PowerShell redondea (al par), no trunca

        // ---- tiempos del vídeo del samurái (ms) ----
        const int SmFotos = 150, SmFps = 15;
        const int SmLogo = 10000;    // aquí el original pone CYBERPUNK 2077: desde aquí se pinta el logo de c00lgui
        const int SmSub = 10700;     // aparece "AHORA EN C#"
        const int SmApaga = 12700;   // empieza a fundirse a negro
        const int SmFin = 13400;     // se acaba y entra la intro de la skin

        int smT0;
        System.Windows.Media.MediaPlayer smAudio;
        Image smFoto; int smFotoN = -1;

        // el reloj: la posición del audio si suena (así va sincronizado), si no el reloj del sistema
        int SmMs()
        {
            if (smT0 == 0) return 0;
            try { if (smAudio != null && smAudio.Position.TotalMilliseconds > 0) return (int)smAudio.Position.TotalMilliseconds; } catch { }
            return Environment.TickCount - smT0;
        }

        void SmLiberar()
        {
            try { smFoto?.Dispose(); } catch { }
            smFoto = null; smFotoN = -1; smT0 = 0;
            if (smAudio != null) { try { smAudio.Stop(); smAudio.Close(); } catch { } smAudio = null; }
        }

        // un fotograma del vídeo, cargado solo cuando toca (y se suelta el anterior)
        Image SmFoto(int n)
        {
            n = Math.Max(1, Math.Min(SmFotos, n));
            if (n == smFotoN) return smFoto;
            var ruta = $@"skins\logo\samurai\f_{n:000}.jpg";
            if (!System.IO.File.Exists(App.Ruta(ruta))) return smFoto;
            try { var nueva = G.Img(ruta); smFoto?.Dispose(); smFoto = nueva; smFotoN = n; } catch (Exception ex) { App.Log("samurai foto", ex); }
            return smFoto;
        }

        // el logo "c00lgui" al estilo del de Cyberpunk: cursiva inclinada, amarillo con sombra cian, y tiras que tiemblan
        static void SmLogoC00l(Graphics g, int W, int H, int t)
        {
            const string txt = "c00lgui";
            using (var fam = new FontFamily("Segoe UI Black"))
            using (var path = new GraphicsPath())
            {
                path.AddString(txt, fam, (int)FontStyle.Italic, 92f, new PointF(0, 0), StringFormat.GenericTypographic);
                var r = path.GetBounds();
                // inclinado hacia delante, como el original, y centrado
                using (var m = new Matrix(1, 0, -0.18f, 1, 0, 0)) path.Transform(m);
                r = path.GetBounds();
                using (var m = new Matrix()) { m.Translate(W / 2f - r.X - r.Width / 2f, H * 0.44f - r.Y - r.Height / 2f); path.Transform(m); }
                r = path.GetBounds();

                // cuánto glitch: mucho al aparecer y luego tirones sueltos
                var rnd = new Random(t / 70);
                double gl = t < 900 ? 1 - t / 900.0 : (rnd.Next(100) < 7 ? 0.35 : 0);
                var amarillo = Color.FromArgb(252, 238, 10);
                var cian = Color.FromArgb(0, 240, 255);

                var estado = g.Save();
                using (var sombra = new SolidBrush(Color.FromArgb(200, cian)))
                using (var oro = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(255, 246, 120), Color.FromArgb(214, 160, 0), 90f))
                using (var borde = new Pen(Color.FromArgb(150, 255, 255, 200), 1.2f))
                {
                    // por tiras horizontales: cada una puede salirse de su sitio
                    for (float y = r.Y - 4; y < r.Bottom + 4; y += 7)
                    {
                        float dx = 0; bool tinte = false;
                        if (gl > 0 && rnd.NextDouble() < 0.25 + gl * 0.5) { dx = (float)((rnd.NextDouble() * 2 - 1) * 46 * gl); tinte = rnd.NextDouble() < 0.5; }
                        g.SetClip(new RectangleF(r.X - 80, y, r.Width + 160, 7));
                        g.TranslateTransform(dx, 0);
                        g.TranslateTransform(4, 3); g.FillPath(sombra, path); g.TranslateTransform(-4, -3);   // sombra cian
                        if (tinte) using (var bc = new SolidBrush(cian)) g.FillPath(bc, path);
                        else { g.FillPath(oro, path); g.DrawPath(borde, path); }
                        g.TranslateTransform(-dx, 0);
                    }
                }
                g.Restore(estado);

                // "AHORA EN C#" pequeño debajo, a la derecha (donde va el 2077)
                if (t >= SmSub - SmLogo)
                {
                    int ts = t - (SmSub - SmLogo);
                    bool visible = ts > 500 || (ts / 60) % 2 == 0;   // parpadea al encenderse
                    if (visible)
                        using (var f = G.FntP("Segoe UI", 13, FontStyle.Bold))
                        {
                            const string sub = "AHORA EN C#";
                            float x = r.Right - 18, y = r.Bottom + 6;
                            // de derecha a izquierda, letra a letra con separación
                            var letras = sub.Select(c => c.ToString()).Reverse().ToList();
                            foreach (var l in letras)
                            {
                                float w = l == " " ? 8 : g.MeasureString(l, f, PointF.Empty, StringFormat.GenericTypographic).Width;
                                x -= w + 5;
                                using (var bc = new SolidBrush(Color.FromArgb(200, cian))) g.DrawString(l, f, bc, x + 2, y + 1, StringFormat.GenericTypographic);
                                using (var ba = new SolidBrush(amarillo)) g.DrawString(l, f, ba, x, y, StringFormat.GenericTypographic);
                            }
                            // rayita como la del original
                            using (var p = new Pen(Color.FromArgb(160, amarillo), 1.5f)) g.DrawLine(p, x - 4, y + 24, r.Right - 12, y + 24);
                        }
                }
            }
        }

        // ---------------- Wake the fuck up, samurai ----------------
        void TransicionSamurai()
        {
            SmLiberar();
            IDespues = () => { SmLiberar(); Es.Llegar(null); };
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.Clear(Color.Black);
                int ms = SmMs();
                if (ms < SmLogo)
                {
                    // el vídeo, llenando la ventana (un poco más arriba que el centro, para no cortar la cara)
                    var im = SmFoto(ms * SmFps / 1000 + 1);
                    if (im != null)
                    {
                        float s = Math.Max(W / (float)im.Width, H / (float)im.Height);
                        float dw = im.Width * s, dh = im.Height * s;
                        g.DrawImage(im, (W - dw) / 2, (H - dh) * 0.4f, dw, dh);
                    }
                    // el corte de antes del logo: destello cian y magenta
                    if (ms > SmLogo - 250)
                    {
                        double q = (ms - (SmLogo - 250)) / 250.0;
                        using (var b = new SolidBrush(Color.FromArgb(Ri(160 * q), 40, 120, 255))) g.FillRectangle(b, 0, 0, W, H);
                    }
                    if (ms < 500) using (var b = new SolidBrush(Color.FromArgb(Ri(255 * (1 - ms / 500.0)), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                }
                else
                {
                    int t = ms - SmLogo;
                    // el golpe de luz cian del principio, con barras de color
                    if (t < 260)
                    {
                        double q = 1 - t / 260.0;
                        using (var b = new SolidBrush(Color.FromArgb(Ri(220 * q), 60, 210, 255))) g.FillRectangle(b, 0, 0, W, H);
                        using (var b = new SolidBrush(Color.FromArgb(Ri(255 * q), 255, 40, 200))) g.FillRectangle(b, W * 0.08f, 0, 5, H);
                        using (var b = new SolidBrush(Color.FromArgb(Ri(255 * q), 220, 255, 255))) g.FillRectangle(b, W * 0.62f, 0, 3, H);
                    }
                    SmLogoC00l(g, W, H, t);
                    // líneas de barrido muy suaves
                    using (var b = new SolidBrush(Color.FromArgb(28, 0, 0, 0))) for (int y = 0; y < H; y += 3) g.FillRectangle(b, 0, y, W, 1);
                    if (ms > SmApaga) using (var b = new SolidBrush(Color.FromArgb(Ri(255 * Math.Min(1.0, (ms - SmApaga) / (double)(SmFin - SmApaga))), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1)
                {
                    smT0 = Environment.TickCount;
                    if (App.Aj.Sonido)
                        try
                        {
                            smAudio = new System.Windows.Media.MediaPlayer();
                            smAudio.Open(new Uri(App.Ruta(@"skins\logo\samurai\samurai.mp3")));
                            smAudio.Volume = Math.Max(0.0, Math.Min(1.0, App.Aj.Volumen / 100.0));
                            smAudio.Play();
                            IReproductores.Add(smAudio);
                        }
                        catch (Exception ex) { App.Log("samurai audio", ex); smAudio = null; }
                }
                if (SmMs() > SmFin && IPaso < ITotal - 2) IPaso = ITotal - 2;
            };
            IntroOverlay(400, pintar, alTick, ""); IDelPanel = true;
        }

        // ---------------- Logo-Inicio: JOSEPABLINI CORPORATION ----------------
        void LogoInicio()
        {
            lgImg = System.IO.File.Exists(App.Ruta(@"skins\logo\logo.png")) ? G.Img(@"skins\logo\logo.png") : null;
            lgImg2 = System.IO.File.Exists(App.Ruta(@"skins\logo\tung.png")) ? G.Img(@"skins\logo\tung.png") : null;
            lgImg3 = System.IO.File.Exists(App.Ruta(@"skins\logo\randy.png")) ? G.Img(@"skins\logo\randy.png") : null;
            IRecursos.Clear(); foreach (var im in new[] { lgImg, lgImg2, lgImg3 }) if (im != null) IRecursos.Add(im);
            // después del logo, el vídeo del samurái (y él ya da paso a la intro de la skin)
            IDespues = TransicionSamurai;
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
