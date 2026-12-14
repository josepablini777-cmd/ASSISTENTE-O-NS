// c00lgui (Estilo 'gran'): Gran, farmacéutico de ANTIHUMAN Inc. Laboratorio verde, monitor con cámara, registro de sujetos de prueba
// (cada app abierta es un sujeto con una dosis de Fury Mix), se tapa la cara al hacer clic y suena su canción de fondo.
// (La intro "Transicion-Gran" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("gran")]
    public class Gran : Estilo
    {
        static readonly MusicaFondo musica = new MusicaFondo(@"skins\gran\cancion.mp3", 0.7);
        int sujetos, exitos, tapa, fx; Color fxCol = C(32, 208, 44);
        Image fondo;

        public override void Entrar()
        {
            sujetos = 0; exitos = 0; tapa = 0; fx = 0; fxCol = C(32, 208, 44);
            fondo = Img(K.S("FondoImg"));
        }
        public override void Salir()
        {
            musica.Off(); musica.Inicio = TimeSpan.Zero;
            if (fondo != null) { fondo.Dispose(); fondo = null; }
        }

        void Tapar(int ms)
        {
            if (!P.Actores.TryGetValue("G", out var a)) return;
            if (a.Base != "tapada") { a.Base = "tapada"; P.ActorPose("G", "tapar", 360); }
            tapa = Environment.TickCount + ms; if (tapa == 0) tapa = 1;
        }
        public override void ClicActor(string id) { Tapar(5000); Decir(Azar(K.Clic)); }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            sujetos++;
            if (Rnd.Next(100) < 62)
            {
                exitos++; fx = 10; fxCol = C(32, 208, 44);
                P.NuevoFlotante("+1 FURRY", 160, 262, C(32, 208, 44), 20, "Bahnschrift");
            }
            else
            {
                fx = 10; fxCol = C(200, 30, 60);
                P.NuevoFlotante("FALLIDO", 160, 262, C(230, 50, 70), 20, "Bahnschrift");
            }
            if (sujetos % 10 == 0)
            {
                int pc = (int)(100 * exitos / sujetos);
                Tapar(6000);
                DecirFijo($"Informe para el consejo: {sujetos} sujetos, {pc} % de éxito. {(pc >= 60 ? "Aceptable. La especie superior avanza." : "Insuficiente. Subiré la dosis.")}", "abiertos");
            }
            else Decir(linea);
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tiene {b.Nombre}. Le abro la web. Anote el fallo en su expediente.");
        public override void NoEncontrada(BotonDef b) { Tapar(3000); Decir($"{b.Nombre} no está. Un sujeto que se escapa del estudio. No pasará dos veces."); }
        public override void Idle(int r) { if (r < 55) Tapar(6000); Decir(Azar(K.Idle)); }

        public override void Tick(int dt)
        {
            musica.Tick();
            if (tapa > 0 && Environment.TickCount - tapa >= 0)
            {
                tapa = 0;
                if (P.Actores.TryGetValue("G", out var a)) { a.Base = "main"; P.ActorPose("G", "main", 0); }
                fx = 6; fxCol = C(32, 208, 44);
            }
            if (fx > 0) { fx--; P.InvalidarEscena(); }
            if (Environment.TickCount / 600 != lastParp) { lastParp = Environment.TickCount / 600; P.InvalidarEscena(); }
        }
        int lastParp;

        public override void PintarEscena(Graphics g, int W, int H)
        {
            var verde = C(32, 208, 44);
            g.Clear(C(8, 10, 9));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.5f);
            using (var b = new SolidBrush(C(150, 4, 8, 6))) g.FillRectangle(b, 0, 0, W, H);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(225, 8, 12, 10))) g.FillPath(b, pan);
                using (var pen = new Pen(verde, 2)) g.DrawPath(pen, pan);
            }
            using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillRectangle(b, 414, 66, 340, 208);
            g.FillRectangle(Brushes.Black, 408, 56, 346, 216);
            g.FillRectangle(Brushes.Black, 0, 0, W, 52);
            using (var rosa = new SolidBrush(C(70, 255, 70, 170)))
                for (int x = -60; x < W; x += 36)
                    g.FillPolygon(rosa, new[] { new PointF(x, 52), new PointF(x + 14, 52), new PointF(x + 66, 0), new PointF(x + 52, 0) });
            using (var b = new SolidBrush(verde)) g.FillRectangle(b, 0, 49, W, 3);
            // logo: G verde en hexágono
            float hx = 330, hy = 26, hr = 19;
            var pts = new PointF[6];
            for (int i = 0; i < 6; i++) { double an = Math.PI / 3 * i + Math.PI / 6; pts[i] = new PointF((float)(hx + hr * Math.Cos(an)), (float)(hy + hr * Math.Sin(an))); }
            using (var b = new SolidBrush(C(10, 14, 11))) g.FillPolygon(b, pts);
            using (var pen = new Pen(verde, 2.5f)) g.DrawPolygon(pen, pts);
            float tw = AnchoTexto("G", "Arial Black", 18);
            TextoContorno(g, "G", "Arial Black", 18, hx - tw / 2 - 1, hy - 13, verde, 3);

            P.PintarActores(g);

            // marco verde del monitor, líneas de pantalla y etiquetas de cámara
            using (var sl = new Pen(C(26, 0, 0, 0), 1)) for (int y = 62; y < 266; y += 3) g.DrawLine(sl, 414, y, 748, y);
            if (fx > 0) using (var b = new SolidBrush(C(Math.Min(255, fx * 9), fxCol.R, fxCol.G, fxCol.B))) g.FillRectangle(b, 414, 62, 334, 204);
            using (var pen = new Pen(verde, 2)) g.DrawRectangle(pen, 413, 61, 336, 206);
            using (var osd = FntP("Consolas", 8, FontStyle.Bold))
            {
                if ((Environment.TickCount / 600) % 2 == 0) using (var b = new SolidBrush(C(230, 40, 60))) g.FillEllipse(b, 420, 68, 8, 8);
                using (var b = new SolidBrush(C(200, 255, 205))) g.DrawString("CAM 07 · CENTRAL TOWER", osd, b, 431, 65);
                using (var b = new SolidBrush(verde)) g.DrawString("ANTIHUMAN INC.", osd, b, 654, 252);
            }
            int pc = sujetos > 0 ? (int)(100 * exitos / sujetos) : 0;
            TextoColor(g, $"SUJETOS: {sujetos}", "Bahnschrift", 14, 18, 284, C(200, 255, 205), C(0, 0, 0), 3);
            TextoColor(g, $"FURRIES: {exitos}", "Bahnschrift", 14, 150, 284, verde, C(0, 0, 0), 3);
            TextoColor(g, $"ÉXITO: {pc} %", "Bahnschrift", 14, 284, 284, (pc >= 60 || sujetos == 0) ? C(200, 255, 205) : C(255, 110, 130), C(0, 0, 0), 3);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            using (var r = RutaRedonda(bb.X, bb.Y, bb.Width, bb.Height, 6))
            {
                using (var b = new SolidBrush(C(230, 8, 12, 10))) g.FillPath(b, r);
                using (var pen = new Pen(C(80, 32, 208, 44), 5)) g.DrawPath(pen, r);
                using (var pen = new Pen(C(32, 208, 44), 1.6f)) g.DrawPath(pen, r);
            }
        }

        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(0, 0, 0) : C(9, 12, 10));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 5 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(32, 208, 44) : C(14, 22, 16))) g.FillPath(br, rr);
                using (var pen = new Pen(C(32, 208, 44), 1.6f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(8, 10, 9) : C(200, 255, 205))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }

        // ===== Transicion-Gran: la torre, el cartel de ANTIHUMAN, los planos rápidos, la sonrisa y la mano =====
        const int GPaso = 80, GCartel = 4000, GDuda = 6000, GGolpe = 6880, GMedio = 418, GSonrisa = 11060, GMano = 12732, GManoFotos = 72, GManoPaso = 83, GNombre = 14600, GFin = 18900, GMusica = 8000;
        static readonly Dictionary<int, string> GRotulos = new Dictionary<int, string> { { 0, "¿ME RECETAS ALGO?" }, { 2, "FURY MIX" }, { 4, "UNA DOSIS MÁS" }, { 6, "METAMORFOSIS" }, { 8, "YA NO ERES HUMANO" } };
        Image grFoto; string grFotoClave = "";
        Image GrFoto(string carpeta, int idx)
        {
            string clave = carpeta + "/" + idx;
            if (clave != grFotoClave)
            {
                var nueva = Img(@"skins\gran\" + carpeta + @"\" + idx.ToString("000") + ".jpg");
                if (nueva != null) { grFoto?.Dispose(); grFoto = nueva; grFotoClave = clave; }
            }
            return grFoto;
        }
        public override bool Intro(string msg)
        {
            grFoto = null; grFotoClave = "";
            var fondoI = Img(K.S("FondoImg")); if (fondoI != null) P.IRecursos.Add(fondoI);
            int t0 = 0; var verde = C(32, 208, 44);
            musica.Off(); musica.Inicio = TimeSpan.FromMilliseconds(GMusica);
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.Clear(Color.Black); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                if (musica.Activa) { try { double pm = musica.Posicion.TotalMilliseconds - GMusica; if (pm > 200) ms = pm; } catch { } }
                if (ms < GCartel)
                {
                    var img = GrFoto("intro", (int)Math.Floor(ms / GPaso));
                    if (img != null) DibujarCubriendo(g, img, W, H, (float)(1.0 + 0.1 * ms / GCartel), 0.5f, 0.4f);
                    if (ms < 700) using (var b = new SolidBrush(C((int)(255 * (1 - ms / 700.0)), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                }
                else if (ms < GGolpe)
                {
                    g.Clear(C(236, 190, 40));
                    var rn = new Random(7);
                    using (var mota = new SolidBrush(C(18, 90, 60, 0))) for (int i = 0; i < 260; i++) g.FillRectangle(mota, rn.Next(0, W), rn.Next(0, H), 2, 2);
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                    using (var f1 = FntP("Georgia", 21, FontStyle.Italic)) using (var f2 = FntP("Georgia", 21)) using (var col = new SolidBrush(C(40, 30, 10)))
                    {
                        g.DrawString("ANTIHUMAN Inc.", f1, col, new RectangleF(0, H / 2f - 38, W, 40), sf);
                        string linea = ms >= GDuda ? "¿busca una cura?" : "busca una cura.";
                        int n = ms >= GDuda ? linea.Length : (int)Math.Min(linea.Length, Math.Max(0, (ms - GCartel - 500) / 55));
                        g.DrawString(linea.Substring(0, n), f2, col, new RectangleF(0, H / 2f + 4, W, 40), sf);
                    }
                }
                else if (ms < GMano)
                {
                    var img = GrFoto("intro", Math.Min(158, (int)Math.Floor(ms / GPaso)));
                    int corte = (int)Math.Floor((ms - GGolpe) / GMedio); double enCorte = (ms - GGolpe) % GMedio;
                    int dx = (ms < GSonrisa && enCorte < 70 && !App.Aj.Epilepsia) ? Rnd.Next(-10, 11) : 0;
                    if (img != null) g.DrawImage(img, dx, 0, W, H);
                    if (ms < GSonrisa)
                    {
                        if (enCorte < 50 && !App.Aj.Epilepsia) using (var b = new SolidBrush(C(120, 255, 255, 255))) g.FillRectangle(b, 0, 0, W, H);
                        if (GRotulos.TryGetValue(corte, out var tx))
                        {
                            float tw = AnchoTexto(tx, "Arial Black", 30);
                            TextoColor(g, tx, "Arial Black", 30, W / 2f - tw / 2, H - 74, verde, C(0, 0, 0), 7);
                        }
                    }
                    else
                    {
                        const string tx = "Tranquilo. Solo tienes que firmar aquí.";
                        int n = (int)Math.Min(tx.Length, Math.Max(0, (ms - GSonrisa - 150) / 32));
                        using (var b = new SolidBrush(C(200, 0, 0, 0))) g.FillRectangle(b, 0, H - 52, W, 40);
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                        using (var f = FntP("Bahnschrift", 15, FontStyle.Bold)) using (var b = new SolidBrush(C(200, 255, 205)))
                            g.DrawString(tx.Substring(0, n), f, b, new RectangleF(0, H - 46, W, 30), sf);
                    }
                }
                else
                {
                    if (fondoI != null) DibujarCubriendo(g, fondoI, W, H, 1f, 0.5f, 0.5f);
                    using (var b = new SolidBrush(C(170, 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                    double q = ms - GMano;
                    var img = GrFoto("mano", Math.Min(GManoFotos, 1 + (int)Math.Floor(q / GManoPaso)));
                    float vh = H, vw = vh * 400 / 225, vx = W - vw;
                    if (img != null) g.DrawImage(img, vx, 0, vw, vh);
                    using (var b = new SolidBrush(verde)) g.FillRectangle(b, vx - 3, 0, 3, H);
                    if (q < 300) using (var b = new SolidBrush(C((int)(255 * (1 - q / 300.0)), 32, 208, 44))) g.FillRectangle(b, 0, 0, W, H);
                    if (ms >= GNombre)
                    {
                        double e2 = 1 - Math.Pow(1 - Math.Min(1.0, (ms - GNombre) / 450.0), 3); float nx = (float)(-180 + 196 * e2);
                        TextoColor(g, "GRAN", "Arial Black", 40, nx, H / 2f - 62, verde, C(0, 0, 0), 6);
                        using (var f = FntP("Bahnschrift", 13, FontStyle.Bold)) using (var b = new SolidBrush(C(200, 255, 205))) g.DrawString("farmacéutico", f, b, nx + 4, H / 2f - 4);
                        using (var f = FntP("Bahnschrift", 11)) using (var b = new SolidBrush(C(150, 200, 155))) g.DrawString("ANTIHUMAN Inc.", f, b, nx + 4, H / 2f + 18);
                        using (var b = new SolidBrush(verde)) g.FillRectangle(b, nx + 4, H / 2f + 44, (float)(120 * e2), 3);
                    }
                }
                double resta = GFin - ms;
                if (resta < 500) using (var b = new SolidBrush(C((int)(255 * Math.Max(0.0, Math.Min(1.0, 1 - resta / 500.0))), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { t0 = Environment.TickCount; if (t0 == 0) t0 = 1; musica.Off(); musica.Inicio = TimeSpan.FromMilliseconds(GMusica); musica.On(); }
                if (t0 > 0 && Environment.TickCount - t0 >= GFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            };
            P.IntroOverlay(2000, pintar, alTick, msg);
            P.IClic = () => P.SaltarIntro();
            if (P.IOv != null) P.IOv.Cursor = Cursors.Hand;
            P.IDespues = () => { grFoto?.Dispose(); grFoto = null; grFotoClave = ""; musica.Inicio = TimeSpan.Zero; Decir(msg, "abiertos"); };
            return true;
        }
    }
}
