// =====================================================================
//  «¿Con quién lo quieres instalar?»: lo que sale en «Hablar» la primera vez (o si la skin puesta no habla). Se elige c00lgui o SeaDrive.
//  - Se baja lo mismo elijas a quien elijas (Extensiones, clave "charla"); lo que cambia es la fiesta: fondo, barra de descarga y canción
//    (skins\c00lgui\hablar\instalar.mp3 = «th1RD M4sS4cr3», de Doom by Fate; skins\seadrive\howto\instalar.mp3 = la instrumental de «Top 10 Things
//    To Do Before You Die», de YonKaGor). instalar.niv = su volumen cada 40 ms (un byte), para que los dibujos sigan la música.
//  - Cerrar la ventana calla la canción, pero la descarga sigue. Al acabar, HABLAR YA pone esa skin y se abre su página.
//  - Con la IA ya puesta pregunta «¿con quién quieres hablar?» y solo cambia de skin.
//  - Verla sin borrar la IA: escribir «demo instalar» en la charla (Demo): hace como que baja, en 45 s. También la usan las pruebas (DemoMs).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public class PaginaElegir : PaginaHablar
    {
        const string Cool = PaginaTerminal.Quien, Sea = "SeaDrive"; const int Alto0 = 92;
        /// con quién se está instalando ("" = todavía hay que elegir)
        public static string Elegido { get; private set; } = ""; public static bool Demo { get; private set; } public static int DemoMs = 45000; static int demoDesde; static bool saliendo, sinMusica;
        static Extension Ex => Extensiones.De("charla"); static double DemoPct => Math.Min(1, unchecked(Environment.TickCount - demoDesde) / (double)DemoMs);
        static bool Bajando => Demo ? DemoPct < 1 : Extensiones.EnCurso(Ex) || Extensiones.EnCola(Ex); public static bool Hecho => Demo ? Elegido != "" && DemoPct >= 1 : Cerebro.Lista && !Bajando; static double Pct => Demo ? DemoPct : Hecho ? 1 : Cerebro.Pct;
        static string Detalle => Hecho ? "Instalada. Ya podéis hablar." : Demo ? "Demostración: no se baja nada" : Cerebro.Instalando ? Cerebro.Detalle : Bajando ? "En cola, detrás de otra descarga…" : Ex.Error != "" ? Ex.Error : "Parado.";
        static string Gb => (Cerebro.Mb / 1000.0).ToString("0.0") + " GB";
        /// ¿tiene que seguir esta página aunque la IA ya esté? (hasta pulsar HABLAR YA o cerrarla)
        public static bool Sigue { get { if (saliendo && App.Panel?.SkinNombre == Elegido) Fin(); return Demo || Elegido != ""; } }
        static void Fin() { Elegido = ""; Demo = saliendo = false; }
        public static void VerDemo() { Fin(); Demo = true; }

        MusicaFondo mus; byte[] niv; string nivDe = ""; float nivel; readonly int nace = Environment.TickCount; Bitmap tejido; int patW, patH;
        public bool Suena => mus != null && mus.Activa;
        public PaginaElegir(int alto) : base(alto, Color.Black, 55, 60)
        {
            Func<bool> elige = () => Elegido == "", va = () => Elegido != "", baja = () => Elegido != "" && Bajando;
            Z(W - 42, 10, 30, 30, "X", "x", Hide); Z(0, Alto0, W / 2, H - Alto0, "", Cool, () => Elegir(Cool), elige); Z(W / 2, Alto0, W / 2, H - Alto0, "", Sea, () => Elegir(Sea), elige);
            Z(W - 380, H - 46, 170, 32, "ELEGIR OTRA VEZ", "b", () => { Callar(); if (Demo) VerDemo(); else Fin(); }, baja); Z(W - 200, H - 46, 184, 32, "CANCELAR", "b", () => { Callar(); if (!Demo) Extensiones.Cancelar(Ex); Fin(); }, baja);
            Z(W - 380, H - 46, 170, 32, "DEJARLO", "b", () => { Callar(); Fin(); }, () => va() && !Bajando && !Hecho); Z(W - 200, H - 46, 184, 32, "REINTENTAR", "b", () => Extensiones.Instalar(Ex), () => va() && !Bajando && !Hecho);
            Z(W - 230, H - 50, 214, 38, "HABLAR YA", "ya", Empezar, () => va() && Hecho); Z(16, H - 46, 150, 32, "", "musica", () => sinMusica = !sinMusica, va);
            VisibleChanged += (s, e) => { if (!Visible) { Callar(); if (Hecho || Demo) Fin(); } }; Disposed += (s, e) => { Callar(); tejido?.Dispose(); };
        }
        void Elegir(string n)
        {
            if (Cerebro.Lista && !Demo) { App.Panel?.SkinDesdeBandeja(n); return; }
            Elegido = n; saliendo = false; if (Demo) demoDesde = Environment.TickCount; else if (!Bajando) Extensiones.Instalar(Ex); Hablar.Seguro(Musica1);
        }
        void Empezar() { saliendo = true; Callar(); if (App.Panel != null && App.Panel.SkinNombre != Elegido) App.Panel.SkinDesdeBandeja(Elegido); }

        // ---------- la canción ----------
        static string Carpeta => Elegido == Cool ? @"skins\c00lgui\hablar\" : @"skins\seadrive\howto\";
        void Callar() { if (mus == null) return; mus.Off(); if (MusicaFondo.Unica == mus) MusicaFondo.Unica = null; mus = null; }
        void Musica1()
        {
            bool quiere = Visible && Elegido != "" && !sinMusica && !saliendo && !Musica.Sonando && !Cerebro.Jugando && App.Sonido; var r = Carpeta + "instalar.mp3"; if (!quiere || mus != null && mus.Ruta != r) Callar(); if (!quiere) return;
            if (mus == null) MusicaFondo.Unica = mus = new MusicaFondo(r, 0.5); mus.Tick();
        }
        float Volumen()
        {
            if (nivDe != Elegido) { nivDe = Elegido; try { niv = File.ReadAllBytes(App.Ruta(Carpeta + "instalar.niv")); } catch (IOException) { niv = null; } } if (niv == null || niv.Length == 0) return 0.4f;
            int ms = mus != null && mus.Activa ? (int)mus.Posicion.TotalMilliseconds : unchecked(Environment.TickCount - nace) & int.MaxValue; return niv[ms / 40 % niv.Length] / 255f;
        }
        protected override void Anima() { Musica1(); if (Elegido == "") { if (unchecked(Environment.TickCount - nace) / 55 % 3 == 0) Invalidate(new Rectangle(0, G.Z(Alto0), ClientSize.Width, ClientSize.Height - G.Z(Alto0))); return; } nivel = App.Aj.Epilepsia ? 0.25f : Math.Max(Volumen(), nivel * 0.78f); Invalidate(); }

        // ---------- dibujo ----------
        static readonly StringFormat Ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }, Izq = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        static int T => Environment.TickCount & int.MaxValue;
        protected override void Pinta(Graphics g, Rectangle clip)
        {
            g.Clear(Color.Black); g.ScaleTransform(K, K); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Elegido == "") Pregunta(g); else if (Elegido == Cool) ConCool(g); else ConSea(g);
            var x = zonas[0]; bool claro = Elegido == Sea; using (var f = G.FntP("Arial", 12, FontStyle.Bold)) using (var b = new SolidBrush(x == encima ? Color.White : Color.FromArgb(claro ? 230 : 170, Color.White))) g.DrawString("X", f, b, x.R, Ce);
        }
        void Botones(Graphics g, Color fondo, Color letra, Color sobre, float redondo, Func<float, Font> fuente)
        {
            foreach (var z in zonas.Where(z => (z.Clase == "b" || z.Clase == "ya" || z.Clase == "musica") && Va(z)))
            {
                bool en = z == encima || z.Clase == "ya" && !App.Aj.Epilepsia && T / 500 % 2 == 0; var t = z.Clase == "musica" ? "♪ música: " + (sinMusica ? "no" : "sí") : z.Txt; if (redondo > 0) Relleno(g, en ? sobre : fondo, z.R, redondo); else { using (var b = new SolidBrush(en ? sobre : fondo)) g.FillRectangle(b, z.R); using (var p = new Pen(sobre, 1)) g.DrawRectangle(p, z.R.X, z.R.Y, z.R.Width, z.R.Height); }
                using (var f = fuente(z.Clase == "ya" ? 13 : 10)) using (var b = new SolidBrush(redondo > 0 ? Color.White : en ? Color.Black : letra)) g.DrawString(t, f, b, z.R, Ce);
            }
        }
        void Pregunta(Graphics g)
        {
            bool li = Cerebro.Lista && !Demo; string enc = encima?.Clase ?? ""; float m = W / 2f, y = Alto0, h = H - Alto0;
            using (var f1 = G.FntP("Segoe UI", 19, FontStyle.Bold)) using (var f2 = G.FntP("Segoe UI", 10.5f)) using (var gr = new SolidBrush(Color.FromArgb(200, 200, 200)))
            { g.DrawString(li ? "¿Con quién quieres hablar?" : "¿Con quién lo quieres instalar?", f1, Brushes.White, 20, 12); g.DrawString(li ? "De momento solo hablan estos dos. Al elegir, se pone su skin." : $"Es una IA que se queda en tu PC: {Gb}, una vez y gratis. Elijas a quien elijas se baja lo mismo, y luego puedes hablar con los dos.", f2, gr, new RectangleF(22, 54, W - 44, 22), Izq); }
            // la mitad de c00lgui
            var es = g.Save(); g.SetClip(new RectangleF(0, y, m, h)); PaginaTerminal.Lineas(g, m, H, y); PaginaTerminal.Titulo(g, Cool, 34, y + 26, 40, enc == Cool && !App.Aj.Epilepsia ? 3 : 0);
            using (var f = PaginaTerminal.Mono(12)) using (var ro = new SolidBrush(PaginaTerminal.Rojo)) { var t = "> terminal roja. antivirus: llorando.\n> te pongo música y te bajo vídeos. 0 €.\n> la empresa multimillonaria: WAAAAA\n> team c00lkidd join today!"; int n = App.Aj.Epilepsia ? t.Length : Math.Min(t.Length, unchecked(Environment.TickCount - nace) / 28); g.DrawString(t.Substring(0, Math.Max(0, n)) + (T / 400 % 2 == 0 ? "_" : ""), f, ro, new RectangleF(38, y + 118, m - 60, 200)); }
            BotonE(g, li ? "HABLAR CON C00LGUI" : "INSTALAR CON C00LGUI", new RectangleF(38, H - 78, m - 76, 46), enc == Cool, Color.Black, PaginaTerminal.Rojo, 0); g.Restore(es);
            // la mitad de SeaDrive
            es = g.Save(); g.SetClip(new RectangleF(m, y, m, h)); Patron(g, m, y, m, h); Tapiz(g, Dibujo(@"seadrive\howto\verde.png"), new RectangleF(m, y, m, 56), 0.5f); var lo = Dibujo(@"seadrive\howto\logo.png"); if (lo != null) g.DrawImage(lo, m + 24, y + 11, 121, 33);
            using (var f = G.FntP("Segoe UI", 12.5f)) using (var ti = new SolidBrush(Color.FromArgb(38, 48, 38))) { Relleno(g, Color.FromArgb(235, 252, 254, 247), new RectangleF(m + 20, y + 74, 250, 196), 6); using (var f1 = G.FntP("Segoe UI", 17, FontStyle.Bold)) g.DrawString(Sea, f1, ti, m + 30, y + 82); g.DrawString("La asistente virtual de HowTo.\n\nTe pone música, te baja vídeos y te manda dibujos. Lo hace, pero que conste que no le apetecía.", f, ti, new RectangleF(m + 31, y + 118, 232, 150)); }
            Gata(g, m + 372, H - 92, enc == Sea ? "feliz" : "normal", 3.1f, enc == Sea ? (float)Math.Abs(Math.Sin(T / 130.0)) * 8 : 0); BotonE(g, li ? "HABLAR CON SEADRIVE" : "INSTALAR CON SEADRIVE", new RectangleF(m + 38, H - 78, m - 76, 46), enc == Sea, PaginaHowTo.VerdeOsc, PaginaHowTo.Verde, 6); g.Restore(es);
            if (enc == Cool || enc == Sea) using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(b, enc == Cool ? m : 0, y, m, h); using (var p = new Pen(enc == Sea ? PaginaHowTo.Verde : PaginaTerminal.Vivo, 2)) { g.DrawRectangle(p, 1, 1, W - 2, H - 2); g.DrawLine(p, 0, y, W, y); g.DrawLine(p, m, y, m, H); }
        }
        static void BotonE(Graphics g, string t, RectangleF r, bool en, Color fondo, Color vivo, float q)
        {
            if (q > 0) Relleno(g, en ? vivo : fondo, r, q); else { using (var b = new SolidBrush(en ? vivo : fondo)) g.FillRectangle(b, r); using (var p = new Pen(vivo, 2)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
            using (var f = q > 0 ? G.FntP("Segoe UI", 13, FontStyle.Bold) : PaginaTerminal.Mono(14, FontStyle.Bold)) using (var b = new SolidBrush(q > 0 ? Color.White : en ? Color.Black : vivo)) g.DrawString(t, f, b, r, Ce);
        }
        void Patron(Graphics g, float x, float y, float w, float h)
        {
            if (tejido == null) { var im = Dibujo(@"seadrive\howto\patron.png"); if (im == null) return; patW = G.Z(im.Width / 2f); patH = G.Z(im.Height / 2f); tejido = new Bitmap(patW, patH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var q = Graphics.FromImage(tejido)) { q.Clear(Color.FromArgb(252, 254, 247)); q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.DrawImage(im, new Rectangle(0, 0, patW, patH)); } }
            var s = g.Save(); g.SetClip(new RectangleF(x, y, w, h), CombineMode.Intersect); g.ResetTransform(); int dy = T / 60 % patH; for (int yy = G.Z(y) - dy; yy < G.Z(y + h); yy += patH) for (int xx = G.Z(x); xx < G.Z(x + w); xx += patW) g.DrawImageUnscaled(tejido, xx, yy); g.Restore(s);
        }
        void Gata(Graphics g, float cx, float suelo, string cara, float tam, float salto)
        {
            var i = Dibujo($@"seadrive\barra\{(cara == "normal" && T % 4300 < 160 ? "cerrados" : cara)}_{T / 260 % 4:00}.png"); if (i == null) return; float q = Math.Max(1, (float)Math.Floor(tam * K)) / K; var s = g.Save(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(i, cx - i.Width * q / 2, suelo - i.Height * q - salto, i.Width * q, i.Height * q); g.Restore(s);
        }

        // ---------- instalando con c00lgui: la terminal, con la onda de la canción ----------
        static readonly (int pct, string t)[] Consola = { (0, "> inyectando un cerebro en c00lgui..."), (8, "> firewall bypassed. too easy."), (17, "> antivirus status: crying"), (27, "> pidiendo permiso al admin... jk. el admin eres tú."), (37, "> team c00lkidd join today!"), (48, "> mitad del payload. nadie lo ha visto."), (58, "> NOOOO LA SUSCRIPCION DE 20 €/MES WAAAAA"), (68, "> subiendo decals a cada ladrillo..."), (78, "> aprendiendo a hablar. 1337% completado."), (89, "> admin privileges: CASI"), (100, "> access granted. c00lgui online.") };
        void ConCool(Graphics g)
        {
            bool quieto = App.Aj.Epilepsia; double p = Pct; float cy = 214; int t = T; g.SmoothingMode = SmoothingMode.None; var r = new Random(quieto ? 7 : t / 110);
            // manchas rojas a rayas, como el vídeo: más cuanto más fuerte suena
            for (int i = 0; i < 90; i++) { float y = Alto0 - 60 + (float)r.NextDouble() * (H - 60), lejos = Math.Min(1, Math.Abs(y - cy) / 240f), w = 60 + (float)r.NextDouble() * 330; using (var b = new SolidBrush(Color.FromArgb((int)((16 + 70 * nivel) * (0.25f + lejos * 0.75f)), 200, 0, 0))) g.FillRectangle(b, (float)r.NextDouble() * (W + 200) - 200, y, w, 2 + r.Next(4)); }
            PaginaTerminal.Lineas(g, W, H); g.SmoothingMode = SmoothingMode.AntiAlias;
            // la onda
            var pts = new PointF[161]; for (int i = 0; i <= 160; i++) { double x = i / 160.0, borde = Math.Sin(x * Math.PI) * 0.75 + 0.25, a = Math.Sin(i * 0.9 + t / 47.0) + Math.Sin(i * 2.3 - t / 31.0) * 0.8 + Math.Sin(i * 0.23 + t / 160.0) * 0.7; pts[i] = new PointF((float)(x * W), cy + (float)(a * borde * (3 + 34 * nivel))); }
            using (var pe = new Pen(Color.FromArgb(70, 255, 0, 0), 9)) g.DrawLines(pe, pts); using (var pe = new Pen(Color.FromArgb(235, 255, 235, 235), 1.6f)) g.DrawLines(pe, pts);
            using (var f = G.FntP("Arial Black", 62, FontStyle.Bold)) { float w = g.MeasureString(Cool, f).Width; PaginaTerminal.Titulo(g, Cool, (W - w) / 2, 96, 62, quieto || nivel < 0.62f ? 0 : 2 + (int)(nivel * 4)); }
            using (var f = PaginaTerminal.Mono(12.5f)) using (var fd = PaginaTerminal.Mono(11)) using (var ff = PaginaTerminal.Mono(26, FontStyle.Bold)) using (var ro = new SolidBrush(PaginaTerminal.Rojo)) using (var ap = new SolidBrush(PaginaTerminal.Apagado)) using (var va = new SolidBrush(Color.FromArgb(60, 0, 0))) using (var ne = new SolidBrush(Color.FromArgb(190, 0, 0, 0)))
            {
                g.DrawString("c00lgui · instalando la ia de hablar", fd, ap, 16, 16); float yb = H - 112; int caben = Math.Max(2, (int)((yb - 16 - 296) / 22)); var l = Consola.Where(x => p * 100 >= x.pct && (x.pct < 100 || Hecho)).ToList(); if (!Bajando && !Hecho) l.Add((0, "> ERROR: esto se ha resistido al hackeo")); l = l.Skip(Math.Max(0, l.Count - caben)).ToList();
                g.FillRectangle(ne, 40, 290, W - 80, yb - 300); for (int i = 0; i < l.Count; i++) g.DrawString(l[i].t + (i == l.Count - 1 && t / 400 % 2 == 0 ? "_" : ""), f, i == l.Count - 1 ? ro : ap, 50, 296 + i * 22);
                // la barra: 40 casillas
                const int N = 40; float x0 = 50, an = (W - 100 - 110) / (float)N; int lleno = (int)(p * N); g.DrawString("[", ff, ro, x0 - 22, yb - 6); for (int i = 0; i < N; i++) g.FillRectangle(i < lleno || i == lleno && Bajando && t / 250 % 2 == 0 ? ro : va, x0 + i * an, yb, an - 3, 26); g.DrawString("]", ff, ro, x0 + N * an - 8, yb - 6); g.DrawString((int)(p * 100) + " %", ff, Brushes.White, x0 + N * an + 18, yb - 6);
                g.DrawString(Detalle, fd, Bajando || Hecho ? ap : Brushes.Orange, new RectangleF(48, yb + 36, W - 96, 20), Izq);
            }
            Botones(g, Color.Black, PaginaTerminal.Rojo, PaginaTerminal.Rojo, 0, x => PaginaTerminal.Mono(x, FontStyle.Bold)); using (var pe = new Pen(PaginaTerminal.Vivo, 2)) g.DrawRectangle(pe, 1, 1, W - 2, H - 2);
        }

        // ---------- instalando con SeaDrive: un artículo de HowTo en diez pasos, y un pez en la barra ----------
        static readonly string[] Pasos = { "Pulsar un botón. Hecho. Qué nivel.", "Esperar.", "Mirar la barra fijamente.", "Dejar de mirarla. No va más rápido.", "Beber agua. Sí, tú.", "Cerrar alguna de esas 47 pestañas.", "Fingir que estás trabajando.", "Estirar la espalda. Eso que ha crujido es normal. Creo.", "Casi. No toques nada.", "Saludarme como una persona normal." };
        void ConSea(Graphics g)
        {
            double p = Pct; int t = T; float pie = H - 104; Patron(g, 0, 60, W, pie - 60); Tapiz(g, Dibujo(@"seadrive\howto\verde.png"), new RectangleF(0, 0, W, 60), 0.5f); var lo = Dibujo(@"seadrive\howto\logo.png"); if (lo != null) g.DrawImage(lo, 20, 13, 121, 33);
            using (var f0 = G.FntP("Segoe UI", 15, FontStyle.Bold)) using (var fx = G.FntP("Segoe UI", 12)) using (var fn = G.FntP("Segoe UI", 12, FontStyle.Bold)) using (var ti = new SolidBrush(Color.FromArgb(38, 48, 38))) using (var os = new SolidBrush(PaginaHowTo.VerdeOsc)) using (var cr = new SolidBrush(PaginaHowTo.Crema)) using (var fl = new SolidBrush(Color.FromArgb(120, 68, 84, 62)))
            {
                g.DrawString("Cómo instalar a SeaDrive en 10 pasos", f0, Brushes.White, 160, 14); g.FillRectangle(cr, 40, 60, 560, pie - 60); g.FillRectangle(Brushes.White, 28, 60, 12, pie - 60); g.FillRectangle(Brushes.White, 600, 60, 12, pie - 60);
                int va = Hecho ? 10 : Math.Min(9, (int)(p * 10)), caben = Math.Max(3, Math.Min(10, (int)((pie - 60 - 26) / 40))), de = Math.Max(0, Math.Min(10 - caben, va - caben / 2)); float alto = Math.Min(43, (pie - 60 - 26) / caben);
                for (int i = 0; i < caben; i++)
                {
                    int n = de + i; float y = 75 + i * alto; bool ya = n < va, ahora = n == va; var c = new RectangleF(58, y, 32, 32); if (ahora) Relleno(g, Color.FromArgb(150, 255, 255, 255), new RectangleF(50, y - 4, 538, 40), 5); Relleno(g, ya || ahora ? PaginaHowTo.Verde : Color.FromArgb(110, PaginaHowTo.Verde), c, 5);
                    if (ya) using (var pe = new Pen(Color.White, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLines(pe, new[] { new PointF(c.X + 8, c.Y + 16), new PointF(c.X + 14, c.Y + 22), new PointF(c.X + 24, c.Y + 10) }); else g.DrawString((n + 1).ToString(), fn, Brushes.White, new RectangleF(c.X - 5, c.Y, c.Width + 11, c.Height), Ce);
                    g.DrawString(Pasos[n], ahora ? fn : fx, ya || ahora ? ti : fl, new RectangleF(102, y + 5, 484, 26), Izq);
                }
                Gata(g, 782, pie - 14, Hecho ? "feliz" : "normal", 3.4f, App.Aj.Epilepsia ? 0 : nivel * 14); var p2 = Dibujo(@"seadrive\howto\pez1.png"); if (p2 != null) g.DrawImage(p2, 636 + (float)Math.Sin(t / 2300.0) * 7, 120 + (float)Math.Sin(t / 850.0) * 7, 81, 42);
                // el pie, con la barra
                g.FillRectangle(Brushes.White, 0, pie, W, 6); Tapiz(g, Dibujo(@"seadrive\howto\verde.png"), new RectangleF(0, pie + 6, W, H - pie), 0.5f); var ca = new RectangleF(20, pie + 22, W - 130, 20); Relleno(g, Color.White, ca, 10); float w = (float)(ca.Width * p); if (w > 20) Relleno(g, PaginaHowTo.VerdeOsc, new RectangleF(ca.X, ca.Y, w, ca.Height), 10);
                var p1 = Dibujo(@"seadrive\howto\pez2.png"); if (p1 != null) { float px = Math.Max(ca.X, Math.Min(ca.Right - 62, ca.X + w - 34)); g.DrawImage(p1, px, ca.Y - 6 + (float)Math.Sin(t / 260.0) * 2 - (App.Aj.Epilepsia ? 0 : nivel * 7), 66, 32); }
                using (var fp = G.FntP("Segoe UI", 18, FontStyle.Bold)) g.DrawString((int)(p * 100) + " %", fp, Brushes.White, W - 98, pie + 13); g.DrawString(Detalle, fx, Bajando || Hecho ? os : Brushes.DarkRed, new RectangleF(180, H - 42, W - 180 - 390, 24), Izq);
            }
            Botones(g, PaginaHowTo.VerdeOsc, Color.White, Color.FromArgb(96, 122, 80), 5, x => G.FntP("Segoe UI", x, FontStyle.Bold)); using (var pe = new Pen(PaginaHowTo.VerdeOsc, 2)) g.DrawRectangle(pe, 1, 1, W - 2, H - 2);
        }
    }
}
