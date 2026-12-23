// c00lgui (Estilo 'pop'): Tetra (YonKaGor). El escritorio de JOSEPABLINI OS con la ventana de Pandacord (la llamada), el Lanzador a la
// izquierda, mensajes de "neems", No molestar cada cuatro clics, su cámara que baila y la canción de fondo.
// Intro "Transicion-Pop": BIOS, logo de arranque, bienvenido, escritorio, Pandacord y la llamada de Tetra.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("pop")]
    public class Tetra : Estilo
    {
        class Noti { public int T; public string Txt; }

        // ventana de Pandacord (base 760x320)
        const int VX = 406, VY = 56, VW = 348, VH = 260;

        // estado que sobrevive al cambio de skin
        static int popMsgs, popClics; static bool popDND;
        static int pcIni = Environment.TickCount;

        readonly Dictionary<string, Image> imgs = new Dictionary<string, Image>();
        Image fondo, foto; bool fotoProbada;
        Noti popNoti; int popFx, popBaila, acc;
        MusicaFondo musica = new MusicaFondo(@"skins\tetra\cancion.mp3", 0.5);

        public override void Entrar() { fondo = Img(K.S("FondoImg")); pcIni = Environment.TickCount; }
        public override void Salir()
        {
            musica.Off(); popBaila = 0;
            foreach (var i in imgs.Values) i?.Dispose();
            imgs.Clear();
            if (fondo != null) { fondo.Dispose(); fondo = null; }
            if (foto != null) { foto.Dispose(); foto = null; }
            fotoProbada = false;
        }

        Image PcImg(string rel)
        {
            if (!imgs.TryGetValue(rel, out var im)) { im = Img(rel); imgs[rel] = im; }
            return im;
        }

        // su foto de usuario de Windows: la suya (AccountPictures, que guarda un JPG dentro) o, si no hay, la genérica de Windows
        Image FotoUsuario()
        {
            if (fotoProbada) return foto;
            fotoProbada = true; foto = null;
            byte[] bytes = null;
            try
            {
                var dc = Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? "", @"Microsoft\Windows\AccountPictures");
                if (Directory.Exists(dc))
                {
                    var am = new DirectoryInfo(dc).GetFiles("*.accountpicture-ms").OrderByDescending(f => f.LastWriteTime).FirstOrDefault();
                    if (am != null)
                    {
                        var b = File.ReadAllBytes(am.FullName); int ini = -1, fin = -1;
                        for (int i = 0; i < b.Length - 2; i++) if (b[i] == 0xFF && b[i + 1] == 0xD8 && b[i + 2] == 0xFF) ini = i;
                        if (ini >= 0) for (int i = b.Length - 2; i > ini; i--) if (b[i] == 0xFF && b[i + 1] == 0xD9) { fin = i + 2; break; }
                        if (fin > ini) { bytes = new byte[fin - ini]; Array.Copy(b, ini, bytes, 0, fin - ini); }
                    }
                }
            }
            catch { }
            if (bytes == null || bytes.Length == 0)
            {
                try
                {
                    string sid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
                    var dp = Path.Combine(Environment.GetEnvironmentVariable("PUBLIC") ?? "", "AccountPictures", sid);
                    if (Directory.Exists(dp)) { var f = new DirectoryInfo(dp).GetFiles().OrderByDescending(x => x.Length).FirstOrDefault(); if (f != null) bytes = File.ReadAllBytes(f.FullName); }
                }
                catch { }
            }
            if (bytes == null || bytes.Length == 0)
            {
                try { bytes = File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("ProgramData") ?? "", @"Microsoft\User Account Pictures\user-192.png")); } catch { }
            }
            if (bytes != null && bytes.Length > 0)
            {
                try { using (var ms = new MemoryStream(bytes)) using (var im = Image.FromStream(ms)) foto = new Bitmap(im); } catch { foto = null; }
            }
            return foto;
        }

        // una imagen recortada en círculo (si no hay imagen, un círculo con una silueta)
        static void Circulo(Graphics g, Image img, float x, float y, float d)
        {
            using (var ru = new GraphicsPath())
            {
                ru.AddEllipse(x, y, d, d);
                var gs = g.Save(); g.SetClip(ru, CombineMode.Intersect);
                if (img != null) { float sc = Math.Max(d / img.Width, d / img.Height); g.DrawImage(img, x + (d - img.Width * sc) / 2, y + (d - img.Height * sc) / 2, img.Width * sc, img.Height * sc); }
                else
                {
                    using (var b = new SolidBrush(C(120, 110, 160))) g.FillEllipse(b, x, y, d, d);
                    using (var b = new SolidBrush(C(230, 230, 240)))
                    {
                        g.FillEllipse(b, x + d * 0.32f, y + d * 0.18f, d * 0.36f, d * 0.36f);
                        g.FillEllipse(b, x + d * 0.15f, y + d * 0.6f, d * 0.7f, d * 0.6f);
                    }
                }
                g.Restore(gs);
            }
        }

        static void Texto(Graphics g, string t, string fam, double pt, FontStyle st, Color c, float x, float y)
        {
            using (var f = FntP(fam, pt, st)) using (var b = new SolidBrush(c)) g.DrawString(t, f, b, x, y);
        }

        // ================= la intro (Transicion-Pop): el ordenador arranca, BIOS, logo, bienvenido, escritorio, Pandacord y la llamada =================
        const int PiLogo = 2400, PiBienvenido = 6000, PiEscritorio = 7400, PiMueve = 7700, PiClic1 = 9100, PiClic2 = 9260, PiApp = 9500,
                  PiLlamada = 11300, PiMueve2 = 12000, PiAcepta = 13100, PiMusica = 13400, PiFin = 14400;
        static readonly string[] PcBios = { "JOSEPABLINI CORPORATION  BIOS v6.66", "Copyright (C) 2026, JOSEPABLINI Corp.", "", "CPU: Pentium(R) Nightcore @ 166 BPM", "Memoria: {0}K OK",
            "Detectando unidades... CD-ROM (lleno de CDs)", "Detectando cables de neón... 47 OK", "Detectando nightcore... OK", "", "Arrancando JOSEPABLINI OS..." };
        int piT0; readonly HashSet<string> piHechos = new HashSet<string>();

        class Cierra : IDisposable { public Action A; public void Dispose() { A?.Invoke(); } }

        // In-Sonar: suena un archivo suelto de la intro (SALTAR lo corta)
        void InSonar(string ruta, double vol)
        {
            if (!App.Sonido) return;
            try
            {
                var mp = new System.Windows.Media.MediaPlayer(); mp.Open(new Uri(App.Ruta(ruta)));
                mp.Volume = Math.Max(0.0, Math.Min(1.0, vol * App.Aj.Volumen / 100.0)); mp.Play();
                P.IReproductores.Add(mp); P.IRecursos.Add(new Cierra { A = () => { try { mp.Close(); } catch { } } });
            }
            catch (Exception ex) { App.Log("tetra intro sonido", ex); }
        }
        // Tetra-Intro-Terminar: al acabar el arranque (o al saltarlo) empieza la llamada: su canción desde el principio
        void IntroTerminar() { if (!musica.Activa) musica.On(); }

        static void Cursor(Graphics g, double x, double y)
        {
            var pt = new[] { new PointF((float)x, (float)y), new PointF((float)x, (float)(y + 17)), new PointF((float)(x + 4.5), (float)(y + 13)), new PointF((float)(x + 8), (float)(y + 20)),
                new PointF((float)(x + 10.5), (float)(y + 19)), new PointF((float)(x + 7), (float)(y + 12)), new PointF((float)(x + 12.5), (float)(y + 12)) };
            g.FillPolygon(Brushes.White, pt); using (var pn = new Pen(Color.Black, 1.2f)) g.DrawPolygon(pn, pt);
        }
        void Icono(Graphics g, float x, float y, string tipo, string txt, bool sel)
        {
            if (sel) using (var b = new SolidBrush(C(110, 90, 140, 255))) g.FillRectangle(b, x - 8, y - 4, 60, 64);
            switch (tipo)
            {
                case "pc":
                    using (var b = new SolidBrush(C(200, 200, 210))) g.FillRectangle(b, x + 6, y, 32, 24);
                    using (var b = new SolidBrush(C(40, 90, 200))) g.FillRectangle(b, x + 9, y + 3, 26, 17);
                    using (var b = new SolidBrush(C(170, 170, 180))) g.FillRectangle(b, x + 14, y + 25, 16, 6);
                    break;
                case "papelera":
                    using (var b = new SolidBrush(C(190, 200, 215))) g.FillRectangle(b, x + 11, y + 6, 22, 26);
                    using (var b = new SolidBrush(C(150, 160, 180))) g.FillRectangle(b, x + 8, y + 2, 28, 5);
                    using (var b = new SolidBrush(C(140, 150, 170))) for (int i = 0; i < 3; i++) g.FillRectangle(b, x + 15 + i * 6, y + 10, 2, 18);
                    break;
                case "app": { var lg = PcImg(@"skins\tetra\pandacord.png"); if (lg != null) g.DrawImage(lg, x + 4, y, 36, 36); break; }
            }
            using (var fm = new StringFormat { Alignment = StringAlignment.Center }) using (var f = FntP("Tahoma", 8))
            {
                g.DrawString(txt, f, Brushes.Black, new RectangleF(x - 13, y + 39, 72, 16), fm);
                g.DrawString(txt, f, Brushes.White, new RectangleF(x - 14, y + 38, 72, 16), fm);
            }
        }
        // la bandera de JOSEPABLINI OS: cuatro ventanitas de colores que ondean (parodia)
        static void Bandera(Graphics g, double cx, double cy, double tam, double ms)
        {
            var cols = new[] { C(255, 92, 190), C(90, 230, 250), C(150, 255, 190), C(255, 214, 120) };
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2, fil = i / 2;
                double x0 = cx - tam + col * (tam + 3), y0 = cy - tam + fil * (tam + 3);
                var pts = new List<PointF>();
                for (int k = 0; k <= 8; k++) { double xx = x0 + tam * k / 8.0; pts.Add(new PointF((float)xx, (float)(y0 + Math.Sin((xx - cx) / 14.0 + ms / 260.0) * 4))); }
                for (int k = 8; k >= 0; k--) { double xx = x0 + tam * k / 8.0; pts.Add(new PointF((float)xx, (float)(y0 + tam + Math.Sin((xx - cx) / 14.0 + ms / 260.0) * 4))); }
                using (var b = new SolidBrush(cols[i])) g.FillPolygon(b, pts.ToArray());
            }
        }
        static void Txt(Graphics g, string t, string fam, double pt, FontStyle st, Brush b, float x, float y) { using (var f = FntP(fam, pt, st)) g.DrawString(t, f, b, x, y); }
        static void TxtR(Graphics g, string t, string fam, double pt, FontStyle st, Color c, RectangleF r, StringFormat fm)
        { using (var f = FntP(fam, pt, st)) using (var b = new SolidBrush(c)) g.DrawString(t, f, b, r, fm); }

        public override bool Intro(string msg)
        {
            piT0 = 0; piHechos.Clear();
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double ms = piT0 > 0 ? Environment.TickCount - piT0 : 0;
                g.Clear(Color.Black);
                if (ms < PiLogo)
                {
                    // 1) la BIOS: líneas de texto que van saliendo
                    int n = Math.Min(PcBios.Length, 1 + (int)(ms / 210));
                    using (var fu = FntP("Consolas", 10)) using (var rosa = new SolidBrush(C(255, 92, 190)))
                    {
                        for (int i = 0; i < n; i++)
                        {
                            string lin = PcBios[i];
                            if (lin.Contains("{0}")) { int mem = (int)Math.Max(0.0, Math.Min(655360.0, 655360 * (ms - 800) / 700.0)); lin = string.Format(lin, mem - mem % 1024); }
                            g.DrawString(lin, fu, i == 0 ? (Brush)rosa : Brushes.LightGray, 18, 14 + i * 17);
                        }
                    }
                    if ((int)(ms / 300) % 2 == 0) g.FillRectangle(Brushes.LightGray, 18, 18 + n * 17, 9, 3);
                    var lg = PcImg(@"skins\tetra\pandacord.png"); if (lg != null) g.DrawImage(lg, W - 90, 14, 70, 70);
                }
                else if (ms < PiBienvenido)
                {
                    // 2) el logo de arranque con su barra de carga de tres bloques
                    double q = ms - PiLogo; int a = (int)(255 * Math.Min(1.0, q / 500.0));
                    Bandera(g, W / 2.0 - 120, H / 2.0 - 30, 30, ms);
                    Txt(g, "JOSEPABLINI", "Arial", 11, FontStyle.Bold, Brushes.White, W / 2f - 74, H / 2f - 64);
                    Txt(g, "OS", "Arial Black", 34, FontStyle.Regular, Brushes.White, W / 2f - 78, H / 2f - 50);
                    using (var b = new SolidBrush(C(255, 140, 60))) Txt(g, "nightcore", "Arial", 22, FontStyle.Bold | FontStyle.Italic, b, W / 2f + 4, H / 2f - 40);
                    using (var b = new SolidBrush(C(200, 200, 210))) Txt(g, "edition", "Arial", 9, FontStyle.Italic, b, W / 2f + 104, H / 2f - 8);
                    float bx = W / 2f - 80, by = H / 2f + 40;
                    using (var pn = new Pen(C(180, 180, 190), 1.5f)) using (var rr = RutaRedonda(bx, by, 160, 14, 4)) g.DrawPath(pn, rr);
                    g.SetClip(new RectangleF(bx + 2, by + 2, 156, 10));
                    double pos = ((q / 9.0) % 200) - 40;
                    for (int i = 0; i < 3; i++) Degradado(g, (float)(bx + pos + i * 11), by + 2, 9, 10, C(140, 200, 255), C(40, 90, 220), 90);
                    g.ResetClip();
                    Txt(g, "Copyright © JOSEPABLINI Corporation", "Arial", 7.5, FontStyle.Regular, Brushes.Gray, 14, H - 22);
                    Txt(g, "JOSEPABLINI", "Arial", 9, FontStyle.Bold | FontStyle.Italic, Brushes.White, W - 100, H - 24);
                    if (q < 500) using (var b = new SolidBrush(Color.FromArgb(255 - a, 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                }
                else if (ms < PiEscritorio)
                {
                    // 3) "bienvenido", con tu nombre de usuario
                    Degradado(g, 0, 0, W, H, C(40, 30, 120), C(90, 60, 200), 0);
                    using (var b = new SolidBrush(C(20, 14, 70))) { g.FillRectangle(b, 0, 0, W, 40); g.FillRectangle(b, 0, H - 40, W, 40); }
                    using (var b = new SolidBrush(C(255, 140, 60))) g.FillRectangle(b, 0, 40, W, 2);
                    using (var b = new SolidBrush(C(120, 170, 255))) g.FillRectangle(b, 0, H - 42, W, 2);
                    Txt(g, "bienvenido", "Arial", 34, FontStyle.Bold | FontStyle.Italic, Brushes.White, W / 2f - 150, H / 2f - 40);
                    Circulo(g, FotoUsuario(), W / 2f - 210, H / 2f - 36, 48);
                    using (var b = new SolidBrush(C(220, 225, 255))) Txt(g, PcUsuario, "Arial", 11, FontStyle.Bold, b, W / 2f - 146, H / 2f + 14);
                }
                else
                {
                    // 4) el escritorio (y luego Pandacord encima)
                    var fon = PcImg(@"skins\tetra\escritorio.jpg");
                    if (fon != null) DibujarCubriendo(g, fon, W, H, 1.0f, 0.5f, 0.45f);
                    Degradado(g, 0, 0, W, 30, C(235, 12, 10, 36), C(235, 44, 20, 86), 0);
                    using (var b = new SolidBrush(C(255, 92, 190))) g.FillRectangle(b, 0, 30, W, 2);
                    var lg = PcImg(@"skins\tetra\pandacord.png"); if (lg != null) g.DrawImage(lg, 5, 3, 24, 24);
                    Txt(g, "inicio", "Tahoma", 9, FontStyle.Bold, Brushes.White, 32, 7);
                    Txt(g, DateTime.Now.ToString("HH:mm"), "Tahoma", 9, FontStyle.Regular, Brushes.White, W - 50, 7);
                    bool sel = ms >= PiClic1;
                    Icono(g, 24, 50, "pc", "Mi PC", false);
                    Icono(g, 24, 124, "papelera", "Papelera", false);
                    Icono(g, 24, 198, "app", "Pandacord", sel);
                    if (ms >= PiApp)
                    {
                        float vw = 300, vh = 190, vx = (W - vw) / 2, vy = (H - vh) / 2 + 12;
                        double q = Math.Min(1.0, (ms - PiApp) / 220.0), esc = 0.8 + 0.2 * q;
                        var gs = g.Save(); g.TranslateTransform(W / 2f, vy + vh / 2); g.ScaleTransform((float)esc, (float)esc); g.TranslateTransform(-W / 2f, -vy - vh / 2);
                        using (var rr = RutaRedonda(vx + 5, vy + 6, vw, vh, 10)) using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillPath(b, rr);
                        using (var rr = RutaRedonda(vx, vy, vw, vh, 10)) using (var b = new SolidBrush(C(40, 34, 56))) g.FillPath(b, rr);
                        using (var fm = new StringFormat { Alignment = StringAlignment.Center })
                        {
                            if (ms < PiLlamada)
                            {
                                // 5) la pantalla de carga de Pandacord: el logo da saltitos y gira un poco
                                double tq = ms - PiApp;
                                var gl = g.Save(); g.TranslateTransform(W / 2f, (float)(vy + 70 - Math.Abs(Math.Sin(tq / 180.0)) * 10)); g.RotateTransform((float)(Math.Sin(tq / 230.0) * 14));
                                if (lg != null) g.DrawImage(lg, -36, -36, 72, 72);
                                g.Restore(gl);
                                string txt = new[] { "Buscando actualizaciones...", "Despertando al panda...", "Iniciando..." }[Math.Min(2, (int)(tq / 620))];
                                TxtR(g, txt, "Segoe UI", 10, FontStyle.Bold, C(230, 228, 240), new RectangleF(vx, vy + 124, vw, 20), fm);
                                TxtR(g, "Pandacord", "Segoe UI", 8, FontStyle.Regular, C(150, 145, 170), new RectangleF(vx, vy + 150, vw, 20), fm);
                            }
                            else
                            {
                                // 6) llamada entrante de Tetra
                                double tq = ms - PiLlamada;
                                for (int r = 0; r < 3; r++)
                                {
                                    double qq = ((tq / 1200.0) + r / 3.0) % 1.0, d = 70 + qq * 70;
                                    using (var pn = new Pen(C((int)(200 * (1 - qq)), 60, 220, 120), 2.5f)) g.DrawEllipse(pn, (float)(W / 2.0 - d / 2), (float)(vy + 56 - d / 2), (float)d, (float)d);
                                }
                                Circulo(g, PcImg(@"skins\tetra\avatar.png"), W / 2f - 34, vy + 22, 68);
                                TxtR(g, "Tetra", "Segoe UI", 12, FontStyle.Bold, Color.White, new RectangleF(vx, vy + 96, vw, 22), fm);
                                TxtR(g, ms < PiAcepta ? "te está llamando..." : "Conectando...", "Segoe UI", 9, FontStyle.Regular, C(170, 165, 190), new RectangleF(vx, vy + 118, vw, 18), fm);
                                if (ms < PiAcepta)
                                {
                                    using (var b = new SolidBrush(C(237, 66, 82))) g.FillEllipse(b, W / 2f - 60, vy + 144, 34, 34);
                                    using (var b = new SolidBrush(C(60, 200, 110))) g.FillEllipse(b, W / 2f + 26, vy + 144, 34, 34);
                                    Txt(g, "✕", "Segoe UI Symbol", 12, FontStyle.Bold, Brushes.White, W / 2f - 52, vy + 148);
                                    Txt(g, "✆", "Segoe UI Symbol", 13, FontStyle.Bold, Brushes.White, W / 2f + 33, vy + 147);
                                }
                            }
                        }
                        g.Restore(gs);
                    }
                    // el cursor: va al icono de Pandacord, hace doble clic y luego va a "aceptar"
                    double[] c0 = { 420, 210 }, c1 = { 46, 216 }, c2 = { W / 2.0 + 43, (H - 190) / 2.0 + 12 + 161 };
                    double cx, cy, qc;
                    if (ms < PiMueve) { cx = c0[0]; cy = c0[1]; }
                    else if (ms < PiClic1) { qc = Math.Min(1.0, (ms - PiMueve) / (PiClic1 - 300 - PiMueve)); qc = qc * qc * (3 - 2 * qc); cx = c0[0] + (c1[0] - c0[0]) * qc; cy = c0[1] + (c1[1] - c0[1]) * qc; }
                    else if (ms < PiMueve2) { cx = c1[0]; cy = c1[1]; }
                    else { qc = Math.Min(1.0, (ms - PiMueve2) / (PiAcepta - 300 - PiMueve2)); qc = qc * qc * (3 - 2 * qc); cx = c1[0] + (c2[0] - c1[0]) * qc; cy = c1[1] + (c2[1] - c1[1]) * qc; }
                    Cursor(g, cx, cy);
                    if (ms < PiEscritorio + 400) using (var b = new SolidBrush(Color.FromArgb((int)(255 * (1 - (ms - PiEscritorio) / 400.0)), 90, 60, 200))) g.FillRectangle(b, 0, 0, W, H);
                }
                if (ms > PiFin - 500) using (var b = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1.0, (ms - PiFin + 500) / 500.0)), 14, 10, 40))) g.FillRectangle(b, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) piT0 = Environment.TickCount;
                int ms = Environment.TickCount - piT0;
                Action<string, int, string, double> una = (clave, cuando, ruta, vol) => { if (ms >= cuando && piHechos.Add(clave)) InSonar(ruta, vol); };
                una("bios", 150, @"skins\tetra\bios.wav", 0.6);
                una("inicio", PiBienvenido, @"skins\tetra\inicio.wav", 0.9);
                una("c1", PiClic1, @"skins\tetra\clic.wav", 0.8);
                una("c2", PiClic2, @"skins\tetra\clic.wav", 0.8);
                una("tono1", PiLlamada, @"skins\tetra\tono.wav", 0.8);
                una("c3", PiAcepta, @"skins\tetra\clic.wav", 0.8);
                una("unirse", PiAcepta + 120, @"skins\tetra\unirse.wav", 0.9);
                if (ms >= PiMusica && piHechos.Add("musica")) IntroTerminar();
                if (ms > PiFin && P.IPaso < P.ITotal - 2) P.IPaso = P.ITotal - 2;
            };
            P.IntroOverlay(2000, pintar, alTick, msg);
            P.IDespues = () => { pcIni = Environment.TickCount; IntroTerminar(); Decir(Azar(K.Hola)); };
            return true;
        }

        // ================= mensajes y clics =================
        bool Mensaje()
        {
            popMsgs++;
            if (popDND) return false;
            popNoti = new Noti { T = 80, Txt = Azar(new[] { "hey", "¿sigues ahí?", "mira esto jaja", "¿una partida?", "¿te acuerdas de 2020?", "buenas noches :)", "¿has visto mi historia?", "jajaja", "te echo de menos", "¿llamada luego?" }) };
            Sonido("ping"); return true;
        }
        public override void ClicActor(string id)
        {
            if (P.Actores.TryGetValue("E", out var a)) a.Salto = 12;
            popClics++; popFx = 8;
            if (popClics % 4 == 0)
            {
                popDND = !popDND; Sonido("vhs");
                Decir(popDND ? "No molestar: ACTIVADO. *Se pone los cascos.* No es nada personal." : "No molestar: desactivado. Ya me pueden escribir. ...igual tardo en contestar.");
            }
            else if (Rnd.Next(3) == 0)
            {
                Sonido("disco"); popBaila = 90;
                Decir(Azar(new[] { "*Se pone a bailar disco en el sitio.* Esto sonaba mucho en 2020.", "*Baila un poco. Se le mueven los pendientes de pez.*", "*Tararea muy bajito.* ...you're just like pop music..." }));
            }
            else Decir(Azar(K.Clic));
            Invalidar();
        }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (Mensaje()) Decir(linea); else Decir(linea + " (Te ha llegado un mensaje, pero estás en No molestar.)");
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Tranqui.");
        public override void NoEncontrada(BotonDef b) => Decir($"No encuentro {b.Nombre}. Como esos amigos de 2020. Se fue y ya.");
        public override void Idle(int r)
        {
            if (r < 30 && !popDND) { Mensaje(); Decir(Azar(new[] { "*Le llega un mensaje. Lo mira. Lo deja en visto.* Luego contesto.", "*Mira el móvil.* Es neems. ...le contesto mañana.", "*Ping.* Uy. Un mensaje. Qué miedo dan los mensajes." })); }
            else if (r < 45) { Sonido("disco"); popBaila = 90; Decir("*Baila un poco de disco sin levantarse mucho del sitio.*"); }
            else Decir(Azar(K.Idle));
        }

        // ================= Tetra-Tick =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50;
                if (!P.Transicion || musica.Activa) musica.Tick();
                if (popBaila > 0) popBaila--;
                if (popNoti != null) { popNoti.T--; if (popNoti.T <= 0) popNoti = null; }
                if (popFx > 0) popFx--;
                float Z = App.K;
                P.Invalidate(new Rectangle((int)(406 * Z), (int)(56 * Z), (int)(350 * Z), (int)(200 * Z)));
                P.Invalidate(new Rectangle((int)(20 * Z), (int)(24 * Z), (int)(32 * Z), (int)(26 * Z)));
            }
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            // el escritorio de JOSEPABLINI OS: el fondo de pantalla, la barra de tareas arriba, el Lanzador a la izquierda
            g.Clear(C(14, 10, 40));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.45f);
            using (var b = new SolidBrush(C(50, 0, 0, 30))) g.FillRectangle(b, 0, 0, W, H);
            Degradado(g, 0, 0, W, 52, C(235, 12, 10, 36), C(235, 44, 20, 86), 0);
            using (var b = new SolidBrush(C(150, 255, 190))) g.FillRectangle(b, 0, 50, W, 1);
            using (var b = new SolidBrush(C(255, 92, 190))) g.FillRectangle(b, 0, 51, W, 2);
            using (var b = new SolidBrush(C(90, 255, 92, 190))) g.FillEllipse(b, 3, 5, 42, 42);
            var lg = PcImg(@"skins\tetra\pandacord.png"); if (lg != null) g.DrawImage(lg, 6, 8, 36, 36);
            using (var pan = RutaRedonda(8, 58, 394, H - 62, 10))
            {
                using (var b = new SolidBrush(C(175, 10, 8, 30))) g.FillPath(b, pan);
                using (var p = new Pen(C(200, 90, 230, 250), 1.5f)) g.DrawPath(p, pan);
            }
            Ventana(g);

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            Movil(g);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // la ventana de Pandacord sin lo que se mueve
        void Ventana(Graphics g)
        {
            using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillRectangle(b, VX + 4, VY + 5, VW, VH);
            using (var b = new SolidBrush(C(40, 34, 56))) g.FillRectangle(b, VX, VY, VW, VH);
            // barra de título con el logo y los botones de ventana
            using (var b = new SolidBrush(C(24, 20, 36))) g.FillRectangle(b, VX, VY, VW, 20);
            var lg = PcImg(@"skins\tetra\pandacord.png"); if (lg != null) g.DrawImage(lg, VX + 5, VY + 3, 14, 14);
            Texto(g, "Pandacord", "Segoe UI", 8, FontStyle.Bold, C(220, 215, 235), VX + 22, VY + 3);
            using (var gr = new SolidBrush(C(170, 165, 190))) g.FillRectangle(gr, VX + VW - 58, VY + 11, 9, 1.5f);
            using (var p = new Pen(C(170, 165, 190), 1.2f)) g.DrawRectangle(p, VX + VW - 38, VY + 6, 8, 8);
            using (var px = new Pen(C(170, 165, 190), 1.4f)) { g.DrawLine(px, VX + VW - 16, VY + 6, VX + VW - 8, VY + 14); g.DrawLine(px, VX + VW - 8, VY + 6, VX + VW - 16, VY + 14); }
            // cabecera del canal de voz
            Texto(g, "🔊", "Segoe UI Emoji", 8, FontStyle.Regular, C(170, 165, 190), VX + 6, VY + 22);
            Texto(g, "llamada con Tetra", "Segoe UI", 8.5, FontStyle.Bold, C(235, 232, 245), VX + 24, VY + 22);
            using (var b = new SolidBrush(C(24, 20, 36))) g.FillRectangle(b, VX, VY + 41, VW, 1);
            using (var b = new SolidBrush(C(28, 24, 42))) g.FillRectangle(b, VX + 4, VY + 44, VW - 8, 130);
            // tu recuadro: tu foto y tu nombre de usuario de Windows
            using (var ut = RutaRedonda(638, 104, 108, 96, 8)) using (var b = new SolidBrush(C(74, 62, 120))) g.FillPath(b, ut);
            Circulo(g, FotoUsuario(), 666, 114, 52);
            using (var fm = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var f = FntP("Segoe UI", 8, FontStyle.Bold)) g.DrawString(PcUsuario, f, Brushes.White, new RectangleF(640, 172, 104, 16), fm);
            // los botones de la llamada: micro, cámara, compartir pantalla y colgar
            int[] bx = { 518, 546, 574, 602 };
            for (int i = 0; i < 4; i++) using (var b = new SolidBrush(i == 3 ? C(237, 66, 82) : C(62, 56, 86))) g.FillEllipse(b, bx[i] - 11, 203, 22, 22);
            using (var bl = new SolidBrush(C(240, 240, 250))) using (var pb = new Pen(C(240, 240, 250), 1.5f))
            {
                g.FillEllipse(bl, 515, 207, 6, 9); g.DrawArc(pb, 513, 210, 10, 8, 0, 180); g.DrawLine(pb, 518, 218, 518, 220);
                g.FillRectangle(bl, 539, 210, 10, 8); g.FillPolygon(bl, new[] { new PointF(549, 214), new PointF(554, 210), new PointF(554, 218) });
                g.DrawRectangle(pb, 567, 208, 14, 10); g.DrawLine(pb, 574, 216, 574, 211); g.DrawLine(pb, 571, 213, 574, 210); g.DrawLine(pb, 577, 213, 574, 210);
                var gh = g.Save(); g.TranslateTransform(602, 214); g.RotateTransform(135); g.FillRectangle(bl, -7, -2, 14, 4); g.FillEllipse(bl, -8, -3, 5, 6); g.FillEllipse(bl, 3, -3, 5, 6); g.Restore(gh);
            }
            // zona del chat
            using (var b = new SolidBrush(C(24, 20, 36))) g.FillRectangle(b, VX, 232, VW, 1);
        }

        // lo que se mueve: su recuadro (su "cámara"), el anillo verde cuando habla, el tiempo de llamada, la notificación y el aviso de No molestar
        void Movil(Graphics g)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            int ahora = Environment.TickCount;
            int tx = 414, ty = 104, tw = 218, th = 96;
            var ru = RutaRedonda(tx, ty, tw, th, 8);
            var gs = g.Save(); g.SetClip(ru, CombineMode.Intersect);
            var cam = PcImg(@"skins\tetra\camara.jpg");
            double bote = popBaila > 0 ? Math.Abs(Math.Sin(ahora / 160.0)) * 6 : Math.Sin(ahora / 900.0) * 1.2;
            if (cam != null) { float sc = Math.Max((tw + 12f) / cam.Width, (th + 12f) / cam.Height); g.DrawImage(cam, tx - 6, (float)(ty - 6 - bote), cam.Width * sc, cam.Height * sc); }
            if (popDND) using (var b = new SolidBrush(C(150, 20, 14, 34))) g.FillRectangle(b, tx, ty, tw, th);
            if (popFx > 0) using (var b = new SolidBrush(C(Math.Min(255, popFx * 8), 255, 92, 190))) g.FillRectangle(b, tx, ty, tw, th);
            g.Restore(gs);
            // el anillo verde: habla (se está escribiendo su mensaje) o canta con la música
            bool habla = P.Escribiendo || popBaila > 0;
            if (habla && !popDND)
            {
                int al = (int)(170 + 85 * Math.Abs(Math.Sin(ahora / 140.0)));
                using (var p = new Pen(C(al, 60, 220, 120), 3)) g.DrawPath(p, ru);
            }
            ru.Dispose();
            // su nombre abajo a la izquierda, con el puntito de estado
            using (var rp = RutaRedonda(tx + 5, ty + th - 21, popDND ? 116 : 48, 16, 5)) using (var b = new SolidBrush(C(170, 0, 0, 0))) g.FillPath(b, rp);
            using (var b = new SolidBrush(popDND ? C(237, 66, 82) : C(60, 220, 120))) g.FillEllipse(b, tx + 9, ty + th - 17, 8, 8);
            using (var f = FntP("Segoe UI", 7.5, FontStyle.Bold)) g.DrawString(popDND ? "Tetra · No molestar" : "Tetra", f, Brushes.White, tx + 19, ty + th - 21);
            // notas musicales cuando baila
            if (popBaila > 0)
            {
                string[] nt = { "♪", "♫", "♪" }; Color[] cs = { C(255, 92, 190), C(90, 230, 250), C(150, 255, 190) };
                for (int i = 0; i < 3; i++) { double q = ((ahora / 1100.0) + i / 3.0) % 1.0; TextoContorno(g, nt[i], "Segoe UI Symbol", 14, tx + 150 + i * 20, (float)(ty + 70 - q * 60), cs[i], 3, (int)(255 * (1 - q))); }
            }
            // tiempo de llamada
            int seg = (ahora - pcIni) / 1000;
            using (var b = new SolidBrush(C(60, 220, 120))) g.FillEllipse(b, 662, 83, 7, 7);
            Texto(g, string.Format("En llamada  {0:00}:{1:00}", seg / 60, seg % 60), "Segoe UI", 7.5, FontStyle.Regular, C(150, 255, 190), 672, 79);
            // notificación de un mensaje de "neems" (como las de Pandacord)
            if (popNoti != null)
            {
                var n = popNoti; int nx = 556 + (n.T > 74 ? (n.T - 74) * 32 : n.T < 8 ? (8 - n.T) * 26 : 0);
                using (var nr = RutaRedonda(nx, 62, 190, 36, 6))
                {
                    using (var b = new SolidBrush(C(245, 24, 20, 36))) g.FillPath(b, nr);
                    using (var p = new Pen(C(255, 92, 190), 1.2f)) g.DrawPath(p, nr);
                }
                using (var b = new SolidBrush(C(236, 196, 140))) g.FillEllipse(b, nx + 6, 68, 24, 24);
                using (var b = new SolidBrush(C(120, 80, 50))) g.FillEllipse(b, nx + 8, 68, 10, 12);
                Texto(g, "neems", "Segoe UI", 7.5, FontStyle.Bold, C(255, 255, 255), nx + 34, 63);
                using (var f = FntP("Segoe UI", 7.5)) using (var b = new SolidBrush(C(210, 205, 225))) g.DrawString(n.Txt, f, b, new RectangleF(nx + 34, 77, 152, 16));
            }
            // contador de mensajes en el icono de la barra de tareas
            if (popMsgs > 0)
            {
                using (var b = new SolidBrush(C(237, 66, 82))) g.FillEllipse(b, 30, 30, 16, 16);
                using (var fc = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (var f = FntP("Segoe UI", 7, FontStyle.Bold)) g.DrawString(Math.Min(99, popMsgs).ToString(), f, Brushes.White, new RectangleF(30, 30, 16, 16), fc);
            }
        }

        // un mensaje de chat de Pandacord: su foto, su nombre y la hora encima del texto
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4;
            Circulo(g, PcImg(@"skins\tetra\avatar.png"), x - 40, y - 14, 32);
            Texto(g, "Tetra", "Segoe UI", 9, FontStyle.Bold, C(255, 120, 200), x - 2, y - 19);
            Texto(g, string.Format("hoy a las {0:HH:mm}", DateTime.Now), "Segoe UI", 7, FontStyle.Regular, C(150, 145, 170), x + 36, y - 16);
            if (P.Escribiendo) Texto(g, "escribiendo...", "Segoe UI", 7, FontStyle.Italic, C(150, 255, 190), x + 214, y - 16);
        }

        // icono de escritorio de cristal: cuadradito de color con la inicial de la app y su nombre
        // a la izquierda va el cuadrito con la inicial
        public override RectangleF HuecoBoton(Button b)
        {
            var r = base.HuecoBoton(b); if (b.Parent == P || b.Text.Length <= 2) return r;
            r.X = 24 * App.K; r.Width = b.Width - 27 * App.K; return r;
        }
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(enBarra ? C(26, 16, 58) : C(14, 12, 34));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 8 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(255, 92, 190) : C(30, 24, 62))) g.FillPath(br, rr);
                using (var p = new Pen(hover ? C(255, 255, 255) : C(90, 230, 250), 1.5f * Z)) g.DrawPath(p, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                if (!enBarra && b.Text.Length > 2)
                {
                    float ic = 16 * Z, ix = 7 * Z, iy = (H - ic) / 2;
                    var cols = new[] { C(255, 92, 190), C(90, 230, 250), C(150, 255, 190), C(255, 214, 120), C(180, 140, 255) };
                    int ci = (int)b.Text[0] % cols.Length;
                    using (var ri = RutaRedonda(ix, iy, ic, ic, 4 * Z)) using (var br = new SolidBrush(cols[ci])) g.FillPath(br, ri);
                    using (var f = new Font(Familia("Segoe UI"), 7.5f * Z, FontStyle.Bold, GraphicsUnit.Point)) using (var br = new SolidBrush(C(20, 14, 40)))
                        g.DrawString(b.Text.Substring(0, 1).ToUpper(), f, br, new RectangleF(ix, iy, ic, ic), fmt);
                    g.DrawString(b.Text, b.Font, Brushes.White, HuecoBoton(b), fmt);
                }
                else g.DrawString(b.Text, b.Font, Brushes.White, HuecoBoton(b), fmt);
            }
            return true;
        }
    }
}
