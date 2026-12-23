// c00lgui (Estilo 'oeste'): Zodiac, el pistolero de Mewgenics. Desierto al atardecer, saloon de madera, revólver de 6 balas,
// agujeros de bala, buitres, planta rodadora y duelo ("DRAW!").
// (La intro "Transicion-Wanted" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("oeste")]
    public class Zodiac : Estilo
    {
        public override int BordePanel => 4;
        const string FuenteE = "EdmundMcMillen_INTLv4";

        class Agujero { public double X, Y; public int T = 220; }
        class Duelo { public string Fase = "espera"; public int T, Ini; }

        // estado que sobrevive al cambio de skin ($script:balas, disparos, rotTambor, fogonazo, agujeros2, duelo, duelosG/P de c00lgui)
        static int balas = 6, disparos, fogonazo, duelosG, duelosP; int acc;
        static float rotTambor, tumbX, fase;
        static readonly List<Agujero> agujeros = new List<Agujero>();
        static Duelo duelo;
        Bitmap fondoCache; Size fondoTam;

        public override void Entrar()
        {
            acc = 0;
        }
        public override void Salir()
        {
            Sacudidor.Parar();
            if (fondoCache != null) { fondoCache.Dispose(); fondoCache = null; }
        }

        // ================= lógica =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            // planta rodadora cruzando la escena, buitres, polvo, agujeros de bala que se borran, fogonazo y duelo
            fase += 0.14f;
            tumbX += 5;
            if (tumbX > 800) tumbX = 380 - Rnd.Next(0, 700);
            if (duelo != null) DueloTick();
            for (int i = agujeros.Count - 1; i >= 0; i--) { agujeros[i].T--; if (agujeros[i].T <= 0) agujeros.RemoveAt(i); }
            if (fogonazo > 0) fogonazo--;
            float Z = App.K;
            P.InvalidarEscena();
            P.Invalidate(new Rectangle((int)(400 * Z), (int)(200 * Z), (int)((P.ClientSize.Width / Z - 400) * Z), (int)(60 * Z)));
        }

        bool Disparo()
        {
            if (balas > 0)
            {
                balas--; disparos++; rotTambor += 60; fogonazo = 4;
                Sonido("bang"); if (Rnd.Next(2) == 0) Sonido("grito");
                Cara("clic", 1300); Sacudidor.Sacudir(5);
                // agujero de bala en algún sitio del paisaje
                agujeros.Add(new Agujero { X = Rnd.Next(410, 740), Y = Rnd.Next(70, 240) });
                P.NuevoFlotante("¡BANG!", Rnd.Next(440, 640), Rnd.Next(70, 120), C(255, 220, 90), 34, FuenteE);
                Invalidar(); return true;
            }
            Cara("vacio", 1800); Sonido("vacio");
            P.NuevoFlotante("*click*", 560, 100, C(250, 236, 205), 24, FuenteE);
            return false;
        }

        // ---- duelo al mediodía: cuando sale "DRAW!", haz clic en Zodiac antes de que dispare ----
        void IniciarDuelo()
        {
            if (duelo != null || P.Ocupado) return;
            duelo = new Duelo { Fase = "espera", T = Rnd.Next(30, 80), Ini = 0 };
            Sonido("viento"); Cara("pose", 0);
            Decir("¡DUELO! Cuando salga \"DRAW!\", haz clic en mí. Ni un segundo antes, forastero.");
            Invalidar();
        }
        void DueloTick()
        {
            var d = duelo;
            if (d.Fase == "espera")
            {
                d.T--;
                if (d.T <= 0) { d.Fase = "draw"; d.T = 0; d.Ini = Environment.TickCount; Sonido("grito"); Sacudidor.Sacudir(3); }
            }
            else if (d.Fase == "draw")
            {
                d.T++;
                // Zodiac desenfunda a los 0,9 segundos
                if (Environment.TickCount - d.Ini > 900) DueloFin("lento");
            }
        }
        void DueloFin(string como)
        {
            var d = duelo; duelo = null;
            switch (como)
            {
                case "gana":
                    {
                        int ms = Environment.TickCount - d.Ini; duelosG++;
                        Sonido("bang"); Sonido("dolor"); Cara("muere", 2600); Sacudidor.Sacudir(6); fogonazo = 4;
                        P.NuevoFlotante($"¡GANASTE!  {(ms / 1000.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} s", 470, 90, C(255, 214, 90), 30, FuenteE);
                        string l = ms < 300 ? "Eso ha sido... imposible. ¿Eres un fantasma?" : ms < 450 ? "Rápido. Muy rápido. Me caigo con estilo." : "Por los pelos, forastero. Por los pelos.";
                        DecirFijo("*Cae al suelo muy dramáticamente.* " + l);
                        break;
                    }
                case "lento":
                    duelosP++; disparos++; fogonazo = 4;
                    Sonido("bang"); Sonido("loco"); Cara("clic", 1600); Sacudidor.Sacudir(8);
                    agujeros.Add(new Agujero { X = Rnd.Next(420, 520), Y = Rnd.Next(80, 220) });
                    P.NuevoFlotante("¡BANG!", 520, 90, C(255, 220, 90), 34, FuenteE);
                    Decir(Azar(new[] { "Demasiado lento, forastero. *Sopla el humo del cañón.*", "*BANG* En el desierto, el lento se queda sin sombrero.", "Te has dormido. Yo no duermo. Nunca. Por eso estoy así." }));
                    break;
                case "trampa":
                    duelosP++; disparos++; fogonazo = 4;
                    Sonido("bang"); Sonido("grito"); Cara("clic", 1600); Sacudidor.Sacudir(10);
                    P.NuevoFlotante("¡TRAMPOSO!", 450, 90, C(235, 46, 34), 32, FuenteE);
                    Decir("¡TRAMPOSO! Aún no había salido DRAW. *BANG* Eso por listo.");
                    break;
            }
            Invalidar();
        }
        public override void ClicActor(string id)
        {
            if (duelo != null) { DueloFin(duelo.Fase == "draw" ? "gana" : "trampa"); return; }
            if (balas == 6 && Rnd.Next(3) == 0) { IniciarDuelo(); return; }
            if (balas < 6)
            {
                balas = 6; rotTambor += 180;
                Cara("recarga", 1500); Sonido("recarga"); Sonido("recargav");
                Decir("*Recarga el revólver.* Seis balas. Que empiece el baile.");
                Invalidar();
            }
            else { Cara("pose", 3000); Sonido("loco"); Decir(Azar(K.Clic)); }
        }
        // Zodiac dispara a todo lo que se mueve... incluida la ventana
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (P.Ocupado || P.ActorEnRaton() != null) return false;
            Sacudidor.Suprimir = true;   // en c00lgui el arrastre ya ha empezado y Sacudir no hace nada
            try
            {
                if (duelo != null) DueloFin(duelo.Fase == "draw" ? "lento" : "trampa");
                else if (Disparo()) Decir("¡NO TE MUEVAS! *BANG*");
                else Decir("¡NO TE MUEVAS! *click*... ¿sin balas? Qué vergüenza.");
            }
            finally { Sacudidor.Suprimir = false; }
            return false;
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (Disparo()) Decir(linea); else Decir("*click* ...*click* ¡Sin balas! Haz clic en Zodiac para recargar.");
        }
        public override void AbreWeb(BotonDef b) => Decir($"*No encuentra {b.Nombre} en el saloon. Abre la versión web.*");
        public override void NoEncontrada(BotonDef b) { Cara("vacio", 1800); Decir($"¡{b.Nombre} ha huido del pueblo! Cobarde."); }
        public override void Idle(int r)
        {
            if (r < 40 && balas > 0) { Disparo(); Decir("¡Algo se ha movido! *BANG* ...era una mosca."); }
            else if (r < 52) { Cara("pose", 3000); Decir("*Posa para nadie en concreto.*"); }
            else Decir(Azar(K.Idle));
        }

        // ================= dibujo =================
        static void Rc(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        static void El(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x, y, w, h); }
        static PointF Pt(double x, double y) => new PointF((float)x, (float)y);

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // fondo (estático): se pinta una vez a tamaño real y se reutiliza
            var cs = P.ClientSize;
            if (fondoCache == null || fondoTam != cs)
            {
                fondoCache?.Dispose();
                fondoCache = new Bitmap(Math.Max(1, cs.Width), Math.Max(1, cs.Height)); fondoTam = cs;
                using (var gc = Graphics.FromImage(fondoCache)) { gc.SmoothingMode = SmoothingMode.AntiAlias; gc.ScaleTransform(App.K, App.K); PintarFondo(gc, W, H); }
            }
            var st0 = g.Save(); g.ResetTransform(); g.DrawImageUnscaled(fondoCache, 0, 0); g.Restore(st0);

            P.PintarActores(g);
            Hud(g, W, H);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void PintarFondo(Graphics g, int W, int H)
        {
            // duelo al atardecer: cielo morado y naranja, sol enorme, mesetas y cactus a contraluz
            g.Clear(C(40, 20, 14));
            PintarAtardecer(g, 400, 0, W - 400, H, 198, 604, 50);
            CactusSilueta(g, 438, 206, 46, C(92, 30, 52));
            CactusSilueta(g, 742, 250, 170, C(34, 12, 24));
            // sombra de Zodiac en el suelo
            El(g, C(120, 50, 14, 16), 530, 240, 140, 16);
            // pared de tablones del saloon detrás de los botones
            for (int x = 0; x < 400; x += 40)
            {
                var col = (x / 40) % 2 == 0 ? C(86, 48, 26) : C(76, 42, 22);
                Rc(g, col, x, 52, 40, H - 52);
                using (var veta = new Pen(C(60, 30, 14, 6), 1))
                    foreach (var f in new[] { 0.25, 0.55, 0.8 })
                    {
                        double vx = x + 40 * f;
                        g.DrawBezier(veta, (float)vx, 52f, (float)(vx + 3), (float)(H * 0.4), (float)(vx - 3), (float)(H * 0.7), (float)vx, (float)H);
                    }
                using (var pen = new Pen(C(46, 24, 10), 2)) g.DrawLine(pen, x, 52, x, H);
                foreach (var ny in new[] { 62, H - 12 }) El(g, C(40, 36, 36), x + 17, ny, 5, 5);
            }
            Degradado(g, 0, 52, 400, H - 52, C(40, 0, 0, 0), C(150, 10, 4, 0), 90);
            // poste de madera entre el saloon y el desierto
            Rc(g, C(96, 56, 28), 396, 52, 14, H - 52);
            Rc(g, C(140, 90, 48), 398, 52, 3, H - 52);
            Rc(g, C(46, 24, 10), 409, 52, 2, H - 52);
            // barra de madera del saloon
            using (var mad = new LinearGradientBrush(new Rectangle(0, 0, W, 52), C(104, 62, 32), C(72, 40, 20), 90f)) g.FillRectangle(mad, 0, 0, W, 52);
            using (var tabla = new Pen(C(56, 30, 14), 1))
            {
                foreach (var y in new[] { 17, 35 }) g.DrawLine(tabla, 0, y, W, y);
                foreach (var x in new[] { 150, 330, 470, 640 }) { g.DrawLine(tabla, x, 0, x, 17); g.DrawLine(tabla, x - 60, 17, x - 60, 35); g.DrawLine(tabla, x + 40, 35, x + 40, 52); }
            }
            Rc(g, C(36, 18, 8), 0, 52, W, 4);
        }

        void Hud(Graphics g, int W, int H)
        {
            // agujeros de bala que se van borrando
            foreach (var ag in agujeros)
            {
                int al = (int)Math.Min(255, ag.T * 3);
                El(g, Color.FromArgb((int)(al * 0.6), 120, 90, 60), (float)ag.X - 10, (float)ag.Y - 10, 20, 20);
                El(g, Color.FromArgb(al, 10, 6, 4), (float)ag.X - 5, (float)ag.Y - 5, 10, 10);
                using (var gr = new Pen(Color.FromArgb(al, 40, 24, 12), 1.5f))
                    foreach (var an in new[] { 20, 110, 200, 290 })
                    {
                        double ra = an * Math.PI / 180;
                        g.DrawLine(gr, (float)ag.X, (float)ag.Y, (float)(ag.X + Math.Cos(ra) * 13), (float)(ag.Y + Math.Sin(ra) * 13));
                    }
            }
            // buitres en círculos y polvo que se lleva el viento
            double tz = Environment.TickCount / 1000.0;
            Buitre(g, 478 + Math.Cos(tz * 0.55) * 46, 84 + Math.Sin(tz * 0.55) * 10, 1.0, tz * 4);
            Buitre(g, 452 + Math.Cos(tz * 0.4 + 2) * 30, 130 + Math.Sin(tz * 0.4 + 2) * 7, 0.7, tz * 4 + 1);
            for (int i = 0; i < 9; i++)
            {
                double px = 410 + ((tz * (30 + i * 4) + i * 53) % 350), py = 196 + ((i * 17) % 56) + Math.Sin(tz * 2 + i) * 4;
                El(g, C(100, 255, 222, 170), (float)px, (float)py, 2.4f, 2.4f);
            }
            // planta rodadora
            if (tumbX > 360) Rodadora(g, tumbX, 234 - Math.Abs(Math.Sin(tumbX / 28.0)) * 14, 15, tumbX * 4);
            // duelo: franjas de cine, "¿PREPARADO?" y "DRAW!"
            if (duelo != null)
            {
                var d = duelo;
                Rc(g, C(230, 8, 4, 6), 400, 56, W - 400, 26);
                Rc(g, C(230, 8, 4, 6), 400, 232, W - 400, 26);
                if (d.Fase == "espera")
                {
                    if ((Environment.TickCount / 400.0) % 2 < 1) TextoColor(g, "¿PREPARADO?", FuenteE, 20, 520, 58, C(255, 214, 120), C(60, 20, 10), 4);
                    TextoColor(g, "NO HAGAS CLIC TODAVÍA", FuenteE, 13, 506, 236, C(250, 236, 205), C(0, 0, 0), 3);
                }
                else if (d.Fase == "draw")
                {
                    var st = g.Save(); g.TranslateTransform(560, 150); g.RotateTransform(-8);
                    float e = 1.4f - Math.Min(0.4f, d.T * 0.1f); g.ScaleTransform(e, e);
                    TextoColor(g, "DRAW!", FuenteE, 64, -110, -44, C(235, 46, 34), C(255, 220, 90), 10);
                    g.Restore(st);
                    TextoColor(g, "¡HAZ CLIC EN ZODIAC!", FuenteE, 13, 512, 236, C(255, 214, 120), C(0, 0, 0), 3);
                }
            }
            // fogonazo del disparo
            if (fogonazo > 0) Rc(g, Color.FromArgb(Math.Min(255, fogonazo * 30), 255, 240, 180), 400, 56, W - 400, H - 56);
            // tambor del revólver con las 6 balas
            {
                int cx = 722, cy = 94; float rr = 26;
                var st = g.Save(); g.TranslateTransform(cx, cy); g.RotateTransform(rotTambor);
                El(g, C(74, 72, 80), -rr, -rr, 2 * rr, 2 * rr);
                using (var pen = new Pen(C(28, 26, 30), 3)) g.DrawEllipse(pen, -rr, -rr, 2 * rr, 2 * rr);
                for (int i = 0; i < 6; i++)
                {
                    double an = i * Math.PI / 3, px = Math.Cos(an) * rr * 0.58, py = Math.Sin(an) * rr * 0.58, cr = rr * 0.3;
                    if (i < balas)
                    {
                        El(g, C(222, 178, 70), (float)(px - cr), (float)(py - cr), (float)(2 * cr), (float)(2 * cr));
                        El(g, C(196, 110, 62), (float)(px - cr * 0.5), (float)(py - cr * 0.5), (float)cr, (float)cr);
                    }
                    else El(g, C(18, 16, 20), (float)(px - cr), (float)(py - cr), (float)(2 * cr), (float)(2 * cr));
                }
                El(g, C(40, 38, 44), -4, -4, 8, 8);
                g.Restore(st);
            }
            // cartuchera de cuero con las 6 balas y el marcador de duelos
            using (var cin = RutaRedonda(10, 280, 150, 26, 6))
            {
                using (var b = new SolidBrush(C(110, 60, 30))) g.FillPath(b, cin);
                using (var pen = new Pen(C(44, 22, 8), 2)) g.DrawPath(pen, cin);
            }
            using (var cos = new Pen(Color.FromArgb(150, 230, 190, 130), 1) { DashStyle = DashStyle.Dash }) { g.DrawLine(cos, 14, 283, 156, 283); g.DrawLine(cos, 14, 302, 156, 302); }
            for (int i = 0; i < 6; i++)
            {
                int bx = 20 + i * 23;
                Rc(g, C(82, 42, 18), bx - 2, 285, 16, 17);
                if (i < balas)
                {
                    Rc(g, C(226, 182, 74), bx, 278, 12, 22);
                    El(g, C(196, 110, 62), bx, 272, 12, 12);
                    Rc(g, C(120, 255, 246, 200), bx + 2, 280, 3, 18);
                }
            }
            TextoColor(g, $"DUELOS  {duelosG} - {duelosP}", FuenteE, 15, 172, 283, C(255, 214, 120), C(30, 14, 6), 4);
            TextoColor(g, $"DISPAROS: {disparos}", FuenteE, 13, 300, 285, C(250, 236, 205), C(30, 14, 6), 3);
        }

        // cartel de "se busca" clavado con dos clavos
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            Rc(g, C(120, 30, 14, 4), x + 4, y + 4, w, h);
            using (var br = new LinearGradientBrush(new RectangleF(x, y, w, h), C(246, 232, 196), C(226, 200, 150), 90f)) g.FillRectangle(br, x, y, w, h);
            using (var pen = new Pen(C(150, 105, 55), 3)) g.DrawRectangle(pen, x, y, w, h);
            using (var pen = new Pen(C(120, 80, 40), 1)) g.DrawRectangle(pen, x + 4, y + 4, w - 8, h - 8);
            foreach (var nx in new[] { x + 10, x + w - 14 })
            {
                El(g, C(60, 58, 62), nx, y + 3, 6, 6);
                El(g, C(170, 170, 175), nx + 1.5f, y + 4, 2, 2);
            }
        }

        // cartel de madera con vetas y clavos
        public override float MargenBoton => 11;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var c1 = hover ? C(190, 126, 66) : C(150, 96, 50); var c2 = hover ? C(150, 96, 48) : C(110, 66, 32);
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), c1, c2, 90f)) g.FillRectangle(br, 0, 0, W, H);
            using (var veta = new Pen(C(92, 56, 28), 1 * Z))
                foreach (var f in new[] { 0.26, 0.5, 0.76 })
                {
                    float y = (float)(H * f);
                    g.DrawBezier(veta, 4 * Z, y, (float)(W * 0.3), y - 3 * Z, (float)(W * 0.62), y + 3 * Z, W - 4 * Z, y);
                }
            using (var pen = new Pen(C(48, 26, 10), 2 * Z)) g.DrawRectangle(pen, Z, Z, W - 2 * Z, H - 2 * Z);
            foreach (var nx in new[] { 7 * Z, W - 7 * Z })
            {
                El(g, C(60, 58, 62), nx - 2.5f * Z, H / 2f - 2.5f * Z, 5 * Z, 5 * Z);
                El(g, C(170, 170, 175), nx - 1.2f * Z, H / 2f - 1.6f * Z, 1.6f * Z, 1.6f * Z);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                using (var br = new SolidBrush(C(50, 28, 12))) g.DrawString(b.Text, b.Font, br, Corrido(HuecoBoton(b), 1.5f * Z, 1.5f * Z), fmt);
                using (var br = new SolidBrush(C(252, 238, 205))) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), fmt);
            }
            return true;
        }

        // ================= la intro (Transicion-Wanted): duelo al atardecer =================
        class Bala { public int X, Y, R, P; }
        public override bool Intro(string msg)
        {
            var img = Img(K.S("Cartel")); Bitmap sil = null; Bitmap cielo = null;
            if (img != null)
            {
                // silueta negra de Zodiac (el mismo dibujo, pintado de negro) para el contraluz
                int sh = 300, sw = (int)(img.Width * sh / (double)img.Height);
                sil = new Bitmap(sw, sh);
                using (var gs = Graphics.FromImage(sil))
                {
                    gs.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    var cm = new System.Drawing.Imaging.ColorMatrix();
                    cm.Matrix00 = 0; cm.Matrix11 = 0; cm.Matrix22 = 0; cm.Matrix40 = 0.13f; cm.Matrix41 = 0.04f; cm.Matrix42 = 0.08f;
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        gs.DrawImage(img, new Rectangle(0, 0, sw, sh), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            P.IRecursos.Add(img); P.IRecursos.Add(sil);
            var balasI = new List<Bala>();
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                if (cielo == null)
                {
                    float Z = App.K;
                    cielo = new Bitmap((int)(W * Z), (int)(H * Z));
                    using (var gc = Graphics.FromImage(cielo))
                    {
                        gc.SmoothingMode = SmoothingMode.AntiAlias; gc.ScaleTransform(Z, Z);
                        PintarAtardecer(gc, 0, 0, W, H, H * 0.66f, W * 0.5f, 78);
                        CactusSilueta(gc, 70, H - 20, 200, C(34, 12, 24));
                        CactusSilueta(gc, W - 90, H * 0.66f + 6, 60, C(92, 30, 52));
                    }
                    P.IRecursos.Add(cielo);
                }
                int sx = 0, sy = 0;
                if ((p >= 32 && p <= 35) || p == 40 || p == 41 || p == 43 || p == 44 || p == 46 || p == 47) { sx = Rnd.Next(-9, 10); sy = Rnd.Next(-6, 7); }
                float barra = 0;
                if (p < 16)
                {
                    // 1) plano general: el desierto al atardecer y una planta rodadora
                    g.DrawImage(cielo, 0, 0, W, H);
                    Rodadora(g, -40 + p * 34, H * 0.82 - Math.Abs(Math.Sin(p * 0.6)) * 22, 22, p * 26);
                    barra = Math.Min(46, p * 8);
                }
                else if (p < 30)
                {
                    // 2) primer plano de los ojos
                    g.Clear(C(20, 8, 10));
                    if (img != null)
                    {
                        double z = 1 + (p - 16) * 0.012, sw = 400 / z, sh = 112 / z;
                        var src = new RectangleF((float)(405 - sw / 2), (float)(346 - sh / 2), (float)sw, (float)sh);
                        g.DrawImage(img, new RectangleF(0, H * 0.5f - 100, W, 200), src, GraphicsUnit.Pixel);
                        using (var br = new SolidBrush(C(60, 255, 90, 30))) g.FillRectangle(br, 0, 0, W, H);
                    }
                    barra = H * 0.5f - 100;
                }
                else
                {
                    // 3) contraluz delante del sol, "DON'T MOVE!", balazos y cartel
                    g.DrawImage(cielo, -14 + sx, -10 + sy, W + 28, H + 20);
                    if (sil != null)
                    {
                        double ch = H * 0.86, cw = sil.Width * ch / sil.Height;
                        double cx = W * 0.5 - cw / 2 + sx, cy = H - ch - 4 + sy;
                        if (p >= 50) cx += Math.Min(1.0, (p - 50) / 6.0) * (W * 0.2);
                        g.DrawImage(sil, (float)cx, (float)cy, (float)cw, (float)ch);
                        if (p >= 50 && img != null)
                        {
                            var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)Math.Min(1.0, (p - 50) / 6.0) };
                            using (var ia = new System.Drawing.Imaging.ImageAttributes())
                            {
                                ia.SetColorMatrix(cm);
                                g.DrawImage(img, new Rectangle((int)cx, (int)cy, (int)cw, (int)ch), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                            }
                        }
                    }
                    if (p >= 32 && p < 50)
                    {
                        float e = (float)Math.Max(1.0, 2.2 - (p - 32) * 0.4);
                        var st = g.Save(); g.TranslateTransform(W / 2f + sx, H * 0.42f + sy); g.RotateTransform(-10); g.ScaleTransform(e, e);
                        TextoColor(g, "DON'T MOVE!", FuenteE, 62, -185, -42, C(235, 46, 34), C(255, 226, 120), 12);
                        g.Restore(st);
                    }
                    // agujeros de bala con el cristal roto
                    foreach (var a in balasI.ToArray())
                    {
                        using (var gr = new Pen(Color.FromArgb(200, 255, 255, 255), 1.4f))
                        {
                            for (int k = 0; k < 8; k++)
                            {
                                double an = (k * 45 + a.R) * Math.PI / 180; double l = 18 + ((k * 7 + a.R) % 22);
                                g.DrawLine(gr, a.X, a.Y, (float)(a.X + Math.Cos(an) * l), (float)(a.Y + Math.Sin(an) * l));
                            }
                            g.DrawEllipse(gr, a.X - 11, a.Y - 11, 22, 22);
                        }
                        using (var br = new SolidBrush(C(10, 6, 6))) g.FillEllipse(br, a.X - 5, a.Y - 5, 10, 10);
                        if (p >= a.P)
                        {
                            double hy = (p - a.P) * 2.5;
                            using (var br = new SolidBrush(Color.FromArgb((int)Math.Max(0, 120 - (p - a.P) * 5), 230, 220, 210)))
                                g.FillEllipse(br, (float)(a.X - 6 + Math.Sin(p * 0.5) * 3), (float)(a.Y - 14 - hy), 12, 12);
                        }
                    }
                    if (p == 40 || p == 43 || p == 46) using (var br = new SolidBrush(Color.FromArgb(170, 255, 244, 200))) g.FillRectangle(br, 0, 0, W, H);
                    if (p >= 52)
                    {
                        double t = Math.Min(1.0, (p - 52) / 5.0), e = 1 - Math.Pow(1 - t, 3);
                        float tx = (float)(-360 + e * 384);
                        TextoColor(g, "ZODIAC", FuenteE, 76, tx + 5, 44, Color.FromArgb(120, 40, 10, 20), Color.FromArgb(120, 40, 10, 20), 14);
                        TextoColor(g, "ZODIAC", FuenteE, 76, tx, 38, C(255, 214, 90), C(60, 20, 12), 14);
                    }
                    if (p >= 58)
                    {
                        double t = Math.Min(1.0, (p - 58) / 4.0); float wcin = (float)(330 * t);
                        using (var br = new SolidBrush(C(176, 36, 34))) g.FillRectangle(br, 22, 138, wcin, 34);
                        using (var br = new SolidBrush(C(120, 20, 22))) g.FillRectangle(br, 22, 168, wcin, 4);
                        if (t >= 1) TextoColor(g, "SE BUSCA  ·  VIVO O MUERTO", FuenteE, 20, 34, 142, C(255, 236, 205), C(60, 10, 10), 4);
                    }
                    if (p >= 62) TextoColor(g, "RECOMPENSA: 6 BALAS", FuenteE, 18, 30, 182, C(255, 214, 120), C(40, 14, 6), 5);
                }
                // franjas de cine
                if (barra > 0)
                {
                    g.FillRectangle(Brushes.Black, 0, 0, W, barra);
                    g.FillRectangle(Brushes.Black, 0, H - barra, W, barra);
                    if (p >= 4 && p < 16)
                    {
                        string txt = "EL DESIERTO.  LAS DOCE EN PUNTO."; txt = txt.Substring(0, Math.Min(txt.Length, (p - 4) * 3));
                        using (var f = FntP(FuenteE, 13)) using (var br = new SolidBrush(C(255, 214, 140))) g.DrawString(txt, f, br, 18, H - barra + 12);
                    }
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) Sonido("viento");
                if (p == 18) Sonido("loco");
                if (p == 32) Sonido("grito");
                if (p == 40 || p == 43 || p == 46) { Sonido("bang"); balasI.Add(new Bala { X = Rnd.Next(60, 700), Y = Rnd.Next(40, 260), R = Rnd.Next(0, 40), P = p }); }
                if (p == 52) Sonido("recarga");
                if (p > 74) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(80, pintar, alTick, msg);
            return true;
        }

        // ---- piezas del paisaje (Cactus-Silueta, Dibujar-Buitre, Dibujar-Rodadora, Pintar-Atardecer) ----
        static void CactusSilueta(Graphics g, float x, float bas, float alto, Color col)
        {
            using (var br = new SolidBrush(col))
            {
                float t = alto * 0.17f;
                var piezas = new[]
                {
                    new[] { x - t / 2, bas - alto, t, alto },
                    new[] { x - t * 2.1f, bas - alto * 0.62f, t * 0.8f, alto * 0.34f },
                    new[] { x - t * 2.1f, bas - alto * 0.36f, t * 1.8f, t * 0.7f },
                    new[] { x + t * 1.3f, bas - alto * 0.8f, t * 0.8f, alto * 0.4f },
                    new[] { x + t * 0.2f, bas - alto * 0.48f, t * 1.8f, t * 0.7f }
                };
                foreach (var pz in piezas) using (var p = RutaRedonda(pz[0], pz[1], pz[2], pz[3], t * 0.4f)) g.FillPath(br, p);
            }
        }

        static void Buitre(Graphics g, double x, double y, double esc, double fase)
        {
            double al = Math.Sin(fase) * 3 * esc;
            using (var pen = new Pen(Color.FromArgb(220, 34, 12, 26), (float)(2.2 * esc)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(pen, Pt(x - 11 * esc, y - 2 * esc + al), Pt(x - 6 * esc, y - 6 * esc + al), Pt(x - 3 * esc, y - 1 * esc), Pt(x, y + 1 * esc));
                g.DrawBezier(pen, Pt(x + 11 * esc, y - 2 * esc + al), Pt(x + 6 * esc, y - 6 * esc + al), Pt(x + 3 * esc, y - 1 * esc), Pt(x, y + 1 * esc));
            }
        }

        static void Rodadora(Graphics g, double x, double y, float rad, double ang)
        {
            var st = g.Save(); g.TranslateTransform((float)x, (float)y); g.RotateTransform((float)ang);
            El(g, C(70, 120, 70, 30), -rad, -rad, 2 * rad, 2 * rad);
            var r = new Random(3);
            foreach (var c in new[] { C(120, 74, 34), C(168, 116, 58), C(92, 54, 24) })
                using (var pen = new Pen(c, 1.6f))
                    for (int i = 0; i < 7; i++)
                    {
                        int a = r.Next(0, 360); double rr = rad * (0.45 + r.NextDouble() * 0.55);
                        float ox = r.Next(-3, 4), oy = r.Next(-3, 4);
                        g.DrawArc(pen, (float)(-rr + ox), (float)(-rr + oy), (float)(2 * rr), (float)(2 * rr * (0.7 + r.NextDouble() * 0.3)), a, 110 + r.Next(0, 120));
                    }
            g.Restore(st);
        }

        static void PintarAtardecer(Graphics g, float x, float y, float w, float h, float hor, float sx, float sr)
        {
            var st = g.Save();
            g.SetClip(new RectangleF(x, y, w, h));
            var cielo = new LinearGradientBrush(new RectangleF(x, y - 1, w, hor - y + 2), Color.Black, Color.Black, 90f);
            cielo.InterpolationColors = new ColorBlend(4) { Colors = new[] { C(44, 20, 68), C(138, 38, 80), C(234, 96, 58), C(255, 198, 100) }, Positions = new[] { 0f, 0.4f, 0.78f, 1f } };
            g.FillRectangle(cielo, x, y, w, hor - y);
            // estrellitas que se apagan con el atardecer
            var r = new Random(7);
            for (int i = 0; i < 22; i++)
            {
                int ex = (int)x + r.Next(0, (int)w), ey = (int)y + r.Next(0, (int)((hor - y) * 0.35));
                El(g, C(60 + r.Next(0, 120), 255, 236, 220), ex, ey, 1.8f, 1.8f);
            }
            // rayos de sol
            g.SetClip(new RectangleF(x, y, w, hor - y));
            using (var rb = new SolidBrush(C(30, 255, 230, 170)))
                for (int i = 0; i < 18; i++)
                {
                    double a1 = Math.PI / 180 * (i * 20 - 5), a2 = Math.PI / 180 * (i * 20 + 5);
                    g.FillPolygon(rb, new[] { Pt(sx, hor), Pt(sx + 900 * Math.Cos(a1), hor + 900 * Math.Sin(a1)), Pt(sx + 900 * Math.Cos(a2), hor + 900 * Math.Sin(a2)) });
                }
            // resplandor y sol con franjas
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(sx - sr * 3, hor - sr * 3, sr * 6, sr * 6);
                using (var pg = new PathGradientBrush(gp) { CenterColor = C(160, 255, 226, 140), SurroundColors = new[] { C(0, 255, 160, 80) } }) g.FillPath(pg, gp);
            }
            using (var sol = new LinearGradientBrush(new RectangleF(sx - sr, hor - sr * 1.25f, sr * 2, sr * 2), C(255, 246, 176), C(255, 128, 70), 90f))
                g.FillEllipse(sol, sx - sr, hor - sr * 1.25f, sr * 2, sr * 2);
            for (int k = 0; k < 4; k++) { float by = hor - sr * 0.12f - k * sr * 0.2f; g.FillRectangle(cielo, sx - sr - 2, by, sr * 2 + 4, 1.5f + (3 - k) * 1.6f); }
            cielo.Dispose();
            g.SetClip(new RectangleF(x, y, w, h));
            // mesetas lejanas y cercanas
            Func<double, double, PointF> f = (fx, fy) => Pt(x + w * fx, hor - fy);
            var lejos = new[] { f(0, 0), f(0, 18), f(0.06, 18), f(0.08, 34), f(0.22, 34), f(0.25, 16), f(0.4, 16), f(0.44, 8), f(0.62, 8), f(0.66, 28), f(0.7, 40), f(0.84, 40), f(0.87, 22), f(1, 22), f(1, 0) };
            using (var br = new SolidBrush(C(168, 62, 86))) g.FillPolygon(br, lejos);
            var cerca = new[] { f(0, 0), f(0, 30), f(0.03, 30), f(0.05, 52), f(0.13, 52), f(0.16, 30), f(0.2, 10), f(0.78, 6), f(0.86, 14), f(0.9, 46), f(0.97, 46), f(0.99, 24), f(1, 24), f(1, 0) };
            using (var br = new SolidBrush(C(104, 34, 62))) g.FillPolygon(br, cerca);
            // suelo del desierto
            using (var suelo = new LinearGradientBrush(new RectangleF(x, hor - 1, w, y + h - hor + 2), C(214, 110, 62), C(116, 46, 40), 90f)) g.FillRectangle(suelo, x, hor, w, y + h - hor);
            using (var pen = new Pen(C(150, 255, 214, 150), 1.5f)) g.DrawLine(pen, x, hor, x + w, hor);
            for (int i = 0; i < 9; i++) { float ey = hor + 6 + i * i * 1.6f; El(g, C(34, 80, 20, 20), x + r.Next(-40, (int)w), ey, 60 + i * 14, 2 + i * 0.5f); }
            // carretera que se pierde hacia el sol
            float abajo = y + h;
            using (var br = new SolidBrush(C(90, 70, 24, 30))) g.FillPolygon(br, new[] { new PointF(sx - 4, hor), new PointF(sx + 4, hor), new PointF(sx + w * 0.5f, abajo), new PointF(sx - w * 0.5f, abajo) });
            using (var raya = new SolidBrush(C(150, 255, 214, 120)))
                foreach (var t in new[] { 0.08, 0.2, 0.36, 0.58, 0.88 })
                {
                    double t2 = t + 0.06 + t * 0.08, ya = hor + (abajo - hor) * t, yb = hor + (abajo - hor) * Math.Min(1, t2), wa = 0.6 + t * 3, wb = 0.6 + t2 * 3;
                    g.FillPolygon(raya, new[] { Pt(sx - wa, ya), Pt(sx + wa, ya), Pt(sx + wb, yb), Pt(sx - wb, yb) });
                }
            g.Restore(st);
        }
    }
}
