// c00lgui (Estilo 'capri'): Capri (Cyberpunk: Edgerunners 2), PROJECT CAPRICORN. Ciberdeck de neón, sincronía que sube con cada app
// y acaba en TOMA DE CONTROL, mentes que hablan, holograma al clic, se sienta y se duerme si la dejas sola.
// (La intro "Transicion-Capri" es a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("capri")]
    public class Capri : Estilo
    {
        const int SubeApp = 17, BajaDesde = 20000, Sentarse = 45000, Dormir = 120000, THolo = 2400, TBanner = 1700, TToma = 2700, TMente = 2300;
        const double Baja = 0.05;

        double sync; int tomas, ult = Environment.TickCount, holo, bannerT, toma, clics;
        string banner = "", estado = "despierta", hudClave = "";
        bool hayMente; int menteT0, menteNum, menteImg;
        readonly Dictionary<string, Image[]> tiras = new Dictionary<string, Image[]>();

        static Image[] Cortar(string ruta, int n)
        {
            var t = Img(ruta); if (t == null) return null;
            int w = t.Width / n, h = t.Height; var res = new Image[n];
            for (int i = 0; i < n; i++)
            {
                var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(b)) g.DrawImage(t, new Rectangle(0, 0, w, h), i * w, 0, w, h, GraphicsUnit.Pixel);
                res[i] = b;
            }
            t.Dispose(); return res;
        }

        // Transicion-Capri: biochip, psiques, despierta, toma la pantalla, holograma y titulo (~10,6 s por el reloj)
        const int CiCarga = 2300, CiDespierta = 3800, CiToma = 5200, CiTitulo = 7000, CiFin = 10600;
        public override bool Intro(string msg)
        {
            int t0 = 0; var hecho = new HashSet<string>();
            var chip = Img("skins\\capri\\chip.png");
            var wake = CortarTira("skins\\capri\\wake.png", 13);
            var toma = CortarTira("skins\\capri\\screen_takeover.png", 16);
            var hola = CortarTira("skins\\capri\\hi_box.png", 24);
            P.IRecursos.Add(new Intros.Lib(() =>
            {
                chip?.Dispose();
                foreach (var arr in new[] { wake, toma, hola }) if (arr != null) foreach (var b in arr) b.Dispose();
            }));
            var mag = C(255, 30, 110); var ver = C(40, 240, 140);
            P.IntroOverlay(2000, (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                g.Clear(C(6, 4, 10));
                using (var pg = new Pen(C(30, 255, 30, 110), 1))
                {
                    float d = (float)((ms / 30.0) % 32);
                    for (int x = -32; x < W; x += 32) g.DrawLine(pg, x + d, 0, x + d, H);
                    for (int y = 0; y < H; y += 32) g.DrawLine(pg, 0, y, W, y);
                }
                using (var fm = FntP("Consolas", 11, FontStyle.Bold))
                using (var bVer = new SolidBrush(ver))
                {
                    if (ms < CiDespierta)
                    {
                        double q = Math.Min(1.0, ms / 900.0), pul = 0.5 + 0.5 * Math.Sin(ms / 180.0);
                        double cw = 118 * (1.4 + 0.6 * q), ch = 82 * (1.4 + 0.6 * q);
                        foreach (int rr in new[] { 60, 40, 20 })
                            using (var b = new SolidBrush(C((int)(30 + 40 * pul * q), 255, 30, 110)))
                                g.FillEllipse(b, (float)(W / 2.0 - cw / 2 - rr), (float)(130 - ch / 2 - rr * 0.6), (float)(cw + 2 * rr), (float)(ch + 1.2 * rr));
                        if (chip != null) g.DrawImage(chip, (float)(W / 2.0 - cw / 2), (float)(130 - ch / 2), (float)cw, (float)ch);
                        string l1 = "ARASAKA  //  BIOCHIP EXPERIMENTAL"; int n1 = (int)Math.Min(l1.Length, Math.Max(0, (ms - 300) / 30));
                        using (var b = new SolidBrush(C(200, 200, 210))) g.DrawString(l1.Substring(0, n1), fm, b, 40, 230);
                        if (ms > 1300) TextoColor(g, "PROJECT CAPRICORN", "Arial Black", 22, 38, 252, mag, C(0, 0, 0), 5);
                        if (ms > CiCarga)
                        {
                            double qc = Math.Min(1.0, (ms - CiCarga) / 1300.0); int n = (int)(37 * qc);
                            g.DrawString("FUSIONANDO PSIQUES: " + n + "/37", fm, bVer, 430, 230);
                            using (var b = new SolidBrush(C(30, 16, 30))) g.FillRectangle(b, 430, 254, 290, 10);
                            g.FillRectangle(bVer, 430, 254, (float)(290 * qc), 10);
                            if (!App.Aj.Epilepsia && (ms / 120) % 5 == 0) using (var b = new SolidBrush(C(90, 255, 30, 110))) g.FillRectangle(b, 0, (ms * 7) % H, W, 6);
                        }
                    }
                    else if (ms < CiToma)
                    {
                        if (wake != null)
                        {
                            var img = wake[Math.Min(wake.Length - 1, (int)Math.Floor((ms - CiDespierta) / 100.0))];
                            float ih = 300, iw = ih * img.Width / img.Height;
                            g.DrawImage(img, W / 2f - iw / 2, 10, iw, ih);
                        }
                        g.DrawString("CONSTRUCTO EN LÍNEA", fm, bVer, 30, 286);
                    }
                    else if (ms < CiTitulo)
                    {
                        if (toma != null) DibujarCubriendo(g, toma[Math.Min(toma.Length - 1, (int)Math.Floor((ms - CiToma) / 95.0))], W, H, 1f, 0.5f, 0.5f);
                        if (!App.Aj.Epilepsia)
                        {
                            var rn = new Random(ms / 80);
                            for (int i = 0; i < 5; i++)
                                using (var b = new SolidBrush(C(120, i % 2 == 0 ? 255 : 40, i % 2 == 0 ? 30 : 240, i % 2 == 0 ? 110 : 140))) g.FillRectangle(b, 0, rn.Next(0, H), W, rn.Next(2, 9));
                        }
                    }
                    else
                    {
                        int q = ms - CiTitulo;
                        if (hola != null) g.DrawImage(hola[(q / 100) % hola.Length], 24, 32, 307, 259);
                        int sx = q < 400 && !App.Aj.Epilepsia ? Rnd.Next(-5, 6) : 0;
                        TextoColor(g, "CAPRI", "Arial Black", 64, 366 + sx + 4, 40, ver, C(0, 0, 0), 1);
                        TextoColor(g, "CAPRI", "Arial Black", 64, 366 - sx, 36, mag, C(0, 0, 0), 8);
                        using (var f = FntP("Consolas", 9, FontStyle.Bold)) g.DrawString("PROJECT CAPRICORN  ·  CYBERPUNK: EDGERUNNERS", f, bVer, 372, 128);
                        if (q > 600)
                        {
                            string fr2 = "«¿De qué sirve un sistema operativo sin un ordenador que operar?»";
                            int n2 = (int)Math.Min(fr2.Length, (q - 600) / 28);
                            using (var f = FntP("Bahnschrift", 12, FontStyle.Bold)) using (var b = new SolidBrush(C(230, 240, 235))) g.DrawString(fr2.Substring(0, n2), f, b, new RectangleF(372, 158, 360, 60));
                        }
                        if (q > 1600) using (var f = FntP("Consolas", 7)) using (var b = new SolidBrush(C(140, 150, 145))) g.DrawString("sprites: Capri Desktop (fan app) · github.com/hawktuahs/capri-cyberpunk", f, b, 372, 292);
                    }
                }
                int resta = CiFin - ms;
                if (resta < 400) using (var b = new SolidBrush(C((int)(255 * Math.Max(0.0, Math.Min(1.0, 1 - resta / 400.0))), 6, 4, 10))) g.FillRectangle(b, 0, 0, W, H);
            }, (ov, p) =>
            {
                if (p == 1) t0 = Environment.TickCount;
                int ms = Environment.TickCount - t0;
                var evs = new[] { (100, "boot", "boot"), (1300, "pulso1", "pulso"), (CiCarga, "teclas", "teclas"), (CiDespierta, "glitch1", "glitch"), (CiToma, "toma", "toma"), (CiTitulo, "holo", "holo"), (CiTitulo, "pulso2", "pulso") };
                foreach (var ev in evs) if (ms >= ev.Item1 && hecho.Add(ev.Item2)) Sonido(ev.Item3);
                if (ms >= CiFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            }, msg);
            return true;
        }

        public override void AlRomperse() { Sonido("glitch"); Decir("Algo se ha roto, choom. No he sido yo. Bueno... una de mis mentes, quizá. Somos muchas."); }
        public override void Entrar()
        {
            foreach (var (nom, n) in new[] { ("hi_box", 24), ("screen_takeover", 16), ("box_cutins", 5) })
                if (!tiras.ContainsKey(nom)) { var fr = Cortar("skins\\capri\\" + nom + ".png", n); if (fr != null) tiras[nom] = fr; }
        }
        public override void Salir()
        {
            foreach (var fr in tiras.Values) foreach (var im in fr) if (im != null) im.Dispose();
            tiras.Clear(); Sacudidor.Parar();
        }

        // vuelve a estar despierta (si dormía o estaba sentada)
        bool Despertar()
        {
            P.Actores.TryGetValue("C", out var a); ult = Environment.TickCount;
            if (estado == "despierta") return false;
            bool dormia = estado == "dormida"; estado = "despierta";
            if (a != null) { a.Base = "main"; if (dormia) { P.ActorPose("C", "wake", 870); Sonido("glitch"); } else P.ActorPose("C", "main", 0); }
            if (dormia) { DecirFijo(Azar(K.L("Despierta")), "x", 800); return true; }
            return false;
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            bool desperto = Despertar();
            sync = Math.Min(100.0, sync + SubeApp);
            banner = (b.Nombre ?? "").ToUpper(); bannerT = Environment.TickCount;
            Sonido("teclas");
            if (sync >= 100) { Toma(); return; }
            if (!desperto) { P.ActorPose("C", "grin", 1200); Decir(linea); }
            P.InvalidarEscena();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre} instalado, choom. Te lo abro desde la red. La red es mi casa.");
        public override void NoEncontrada(BotonDef b) { Sonido("glitch"); Decir($"{b.Nombre} no está. Lo he buscado en todo tu disco. Ni rastro. ¿Te lo ha klepeado alguien?"); }

        void Toma()
        {
            sync = 0; tomas++; toma = Environment.TickCount;
            Sonido("toma"); P.ActorPose("C", "glitch", 1300);
            if (!App.Aj.Epilepsia) Sacudidor.Sacudir(10);
            DecirFijo(Azar(K.L("Toma")), "x", 1500);
            Invalidar();
        }
        // habla otra de las psiques que lleva dentro
        void Mente()
        {
            if (estado == "dormida") return;
            hayMente = true; menteT0 = Environment.TickCount; menteNum = Rnd.Next(2, 64); menteImg = Rnd.Next(5);
            P.ActorPose("C", "glitch", 700); Sonido("glitch");
            Decir($"[MENTE #{menteNum:00}] {Azar(K.L("Mentes"))}");
            P.InvalidarEscena();
        }
        public override void ClicActor(string id)
        {
            if (Despertar()) return;
            clics++;
            if (clics % 4 == 0) { Mente(); return; }
            holo = Environment.TickCount;
            Sonido("holo"); P.ActorPose("C", "grin", 1800);
            Decir(Azar(K.Clic));
            P.InvalidarEscena();
        }
        public override void Idle(int r) { if (r < 30) Mente(); else Decir(Azar(K.Idle)); }

        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount; P.Actores.TryGetValue("C", out var a);
            int quieto = ahora - ult;
            if (quieto > BajaDesde && sync > 0) sync = Math.Max(0.0, sync - Baja);
            if (a != null && !P.Ocupado)
            {
                if (estado == "despierta" && quieto > Sentarse) { estado = "sentada"; a.Base = "perch"; P.ActorPose("C", "perch", 0); Decir(Azar(K.L("Sentada"))); }
                else if (estado == "sentada" && quieto > Dormir) { estado = "dormida"; a.Base = "sleep"; P.ActorPose("C", "sleep", 0); Decir(Azar(K.L("Duerme"))); }
                else if (estado == "despierta" && a.Pose == "main" && Rnd.Next(160) == 0) P.ActorPose("C", "parpadeo", 440);
            }
            bool activo = ahora - holo < THolo || ahora - bannerT < TBanner || ahora - toma < TToma || (hayMente && ahora - menteT0 < TMente);
            if (activo) P.InvalidarEscena();
            if (activo || ahora - toma < TToma + 200) Invalidar();
            string c = (int)sync + "|" + tomas + "|" + ahora / 700;
            if (c != hudClave) { hudClave = c; Invalidar(); }
        }

        // ---- fondo: el ciberdeck ----
        List<(float x, float y, string c)> datos; int datosW = -1;
        void CalcularDatos(int W)
        {
            datos = new List<(float, float, string)>(); datosW = W;
            var rn = new Random(23);
            for (int x = 410; x < W; x += 14)
            {
                int y0 = rn.Next(40, 140);
                for (int y = y0; y < y0 + rn.Next(40, 150); y += 10) datos.Add((x, y, ((char)rn.Next(0x30A0, 0x30FF)).ToString()));
            }
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(10, 8, 14));
            if (datos == null || datosW != W) CalcularDatos(W);
            using (var dato = new SolidBrush(C(38, 40, 240, 140))) using (var fd = FntP("Consolas", 7))
                foreach (var d in datos) g.DrawString(d.c, fd, dato, d.x, d.y);
            // rejilla del suelo (en perspectiva, magenta)
            int hz = 214, cx = 590;
            using (var pl = new Pen(C(90, 255, 30, 110), 1))
            {
                for (int i = -10; i <= 10; i++) g.DrawLine(pl, cx, hz, cx + i * 60, H);
                for (int kk = 0; kk <= 6; kk++) { float y = (float)(hz + Math.Pow(kk / 6.0, 2) * (H - hz)); g.DrawLine(pl, 400, y, W, y); }
            }
            using (var b = new SolidBrush(C(120, 10, 8, 14))) g.FillRectangle(b, 400, hz, W - 400, 10);
            // plataforma del holograma bajo Capri
            foreach (var r2 in new[] { (120, 40), (86, 70), (54, 110) }) using (var b = new SolidBrush(C(r2.Item2, 40, 240, 140))) g.FillEllipse(b, cx - r2.Item1 / 2f, 270 - r2.Item1 / 10f, r2.Item1, r2.Item1 / 5f);
            // panel de los botones: oscuro con borde magenta y esquina cortada
            using (var pan = new GraphicsPath())
            {
                pan.AddPolygon(new[] { new PointF(8, 60), new PointF(380, 60), new PointF(402, 82), new PointF(402, H - 6), new PointF(30, H - 6), new PointF(8, H - 28) });
                using (var b = new SolidBrush(C(225, 14, 10, 20))) g.FillPath(b, pan);
                using (var pen = new Pen(C(255, 30, 110), 2)) g.DrawPath(pen, pan);
            }
            // cabecera: negra con franja magenta, línea verde y el host
            using (var b = new SolidBrush(C(6, 4, 10))) g.FillRectangle(b, 0, 0, W, 52);
            Degradado(g, 0, 0, W * 0.55f, 52, C(150, 255, 30, 110), C(0, 255, 30, 110), 0);
            using (var b = new SolidBrush(C(40, 240, 140))) g.FillRectangle(b, 0, 50, W, 2);
            using (var f = FntP("Consolas", 7.5, FontStyle.Bold)) using (var b = new SolidBrush(C(60, 245, 160)))
                g.DrawString("HOST: " + PcUsuario.ToUpper() + "  //  ENLACE NEURAL ACTIVO", f, b, 412, 55);
            // líneas de barrido (muy suaves)
            using (var sl = new Pen(C(18, 255, 255, 255), 1)) for (int y = 54; y < H; y += 3) g.DrawLine(sl, 400, y, W, y);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            Hud(g, W, H);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // caja de ciberdeck: esquinas cortadas, borde magenta y una línea verde
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X, y = bb.Y, w = bb.Width, h = bb.Height, cut = 9;
            var pp = new[] { new PointF(x + cut, y), new PointF(x + w, y), new PointF(x + w, y + h - cut), new PointF(x + w - cut, y + h), new PointF(x, y + h), new PointF(x, y + cut) };
            using (var b = new SolidBrush(C(240, 12, 8, 18))) g.FillPolygon(b, pp);
            using (var pen = new Pen(C(255, 30, 110), 2)) g.DrawPolygon(pen, pp);
            using (var b = new SolidBrush(C(40, 240, 140))) g.FillRectangle(b, x + cut + 4, y - 1, 40, 3);
        }

        void Hud(Graphics g, int W, int H)
        {
            int ahora = Environment.TickCount; g.SmoothingMode = SmoothingMode.AntiAlias;
            Color mag = C(255, 30, 110), ver = C(40, 240, 140);
            // cartel EJECUTANDO » APP
            int qb = ahora - bannerT;
            if (banner.Length > 0 && qb < TBanner)
            {
                int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, (TBanner - qb) / 400.0)));
                int dx = qb < 200 && !App.Aj.Epilepsia ? Rnd.Next(-6, 7) : 0;
                using (var b = new SolidBrush(C((int)(al * 0.85), 6, 4, 10))) g.FillRectangle(b, 414 + dx, 66, 220, 22);
                using (var b = new SolidBrush(C(al, 40, 240, 140))) g.FillRectangle(b, 414 + dx, 66, 4, 22);
                using (var f = FntP("Consolas", 9, FontStyle.Bold)) using (var b = new SolidBrush(C(al, 60, 245, 160))) g.DrawString("EJECUTANDO » " + banner, f, b, 422 + dx, 69);
            }
            // el holograma con su cara (hi_box) al hacerle clic
            int qh = ahora - holo;
            if (tiras.TryGetValue("hi_box", out var hb) && qh < THolo)
            {
                float al = (float)Math.Max(0.0, Math.Min(1.0, Math.Min(qh / 150.0, (THolo - qh) / 300.0)));
                var img = hb[(qh / 100) % hb.Length];
                using (var ia = new ImageAttributes())
                {
                    var cm = new ColorMatrix(); cm.Matrix33 = al; ia.SetColorMatrix(cm);
                    g.DrawImage(img, new Rectangle(410, 92, 128, 108), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                }
            }
            // otra mente: un recorte de sus ojos con el número de la psique
            if (hayMente)
            {
                int qm = ahora - menteT0;
                if (tiras.TryGetValue("box_cutins", out var cu) && qm < TMente)
                {
                    var img = cu[menteImg]; int dx = qm < 300 && !App.Aj.Epilepsia ? Rnd.Next(-8, 9) : 0;
                    g.DrawImage(img, 648 + dx, 70, 102, 68);
                    using (var pen = new Pen(ver, 2)) g.DrawRectangle(pen, 648 + dx, 70, 102, 68);
                    using (var b = new SolidBrush(C(6, 4, 10))) g.FillRectangle(b, 648, 138, 102, 14);
                    using (var f = FntP("Consolas", 8, FontStyle.Bold)) using (var b = new SolidBrush(ver)) g.DrawString($"MENTE #{menteNum:00}", f, b, 652, 139);
                }
            }
            // TOMA DE CONTROL
            int qt = ahora - toma;
            if (tiras.TryGetValue("screen_takeover", out var st) && qt < TToma)
            {
                var img = st[Math.Min(st.Length - 1, (qt / 85) % st.Length)];
                using (var b = new SolidBrush(C(200, 6, 4, 10))) g.FillRectangle(b, 404, 56, 352, 220);
                float vh = 352f * img.Height / img.Width;
                g.DrawImage(img, 404, 166 - vh / 2, 352, vh);
                if (!App.Aj.Epilepsia)
                {
                    var rn = new Random(qt / 90);
                    int[] r = { 255, 40 }, gg = { 30, 240 }, bl = { 110, 140 };
                    for (int i = 0; i < 6; i++) using (var b = new SolidBrush(C(110, r[i % 2], gg[i % 2], bl[i % 2]))) g.FillRectangle(b, 0, rn.Next(34, H), W, rn.Next(2, 8));
                }
                TextoColor(g, "TOMA DE CONTROL", "Arial Black", 18, 470, 240, mag, C(0, 0, 0), 5);
            }
            // abajo a la izquierda: sincronía, tomas y mentes
            using (var f9 = FntP("Consolas", 9, FontStyle.Bold)) using (var f8 = FntP("Consolas", 8, FontStyle.Bold)) using (var f75 = FntP("Consolas", 7.5)) using (var f75b = FntP("Consolas", 7.5, FontStyle.Bold))
            {
                using (var b = new SolidBrush(ver)) g.DrawString("SINCRONÍA", f9, b, 18, 284);
                using (var b = new SolidBrush(C(30, 16, 30))) g.FillRectangle(b, 92, 287, 120, 9);
                using (var b = new SolidBrush(sync >= 80 ? mag : ver)) g.FillRectangle(b, 92, 287, (float)(120 * sync / 100.0), 9);
                using (var pen = new Pen(C(160, 255, 30, 110), 1)) g.DrawRectangle(pen, 92, 287, 120, 9);
                using (var b = new SolidBrush(C(230, 240, 235))) g.DrawString((int)sync + "%", f8, b, 216, 285);
                using (var b = new SolidBrush(mag)) g.DrawString("TOMAS x" + tomas, f9, b, 258, 284);
                using (var b = new SolidBrush(C(150, 160, 155))) g.DrawString("PSIQUES: " + (37 + (ahora / 700) % 3 - 1), f75, b, 18, 300);
                string est = estado == "sentada" ? "EN REPOSO" : estado == "dormida" ? "DURMIENDO zZ" : "EN LÍNEA";
                using (var b = new SolidBrush(estado == "despierta" ? ver : C(150, 160, 155))) g.DrawString(est, f75b, b, 120, 300);
            }
        }

        // botón de ciberdeck: oscuro, esquina cortada, borde magenta; al pasar el ratón, verde neón
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(6, 4, 10) : C(14, 10, 20));
            float cut = 7 * Z;
            var pp = new[] { new PointF(1.5f * Z, 1.5f * Z), new PointF(W - 2.5f * Z - cut, 1.5f * Z), new PointF(W - 2.5f * Z, 1.5f * Z + cut), new PointF(W - 2.5f * Z, H - 2.5f * Z), new PointF(1.5f * Z + cut, H - 2.5f * Z), new PointF(1.5f * Z, H - 2.5f * Z - cut) };
            using (var br = new SolidBrush(hover ? C(40, 240, 140) : C(18, 12, 26))) g.FillPolygon(br, pp);
            using (var pen = new Pen(hover ? C(40, 240, 140) : C(255, 30, 110), 1.8f * Z)) g.DrawPolygon(pen, pp);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(10, 8, 14) : C(230, 240, 235))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
