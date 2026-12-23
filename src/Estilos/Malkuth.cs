// c00lgui (Estilo 'historia'): MALKUTH (Library of Ruina), LIBROS DE HISTORIA, NIVEL DE EMOCIÓN Y RESPIRACIÓN. Cada app es un libro
// que se apila en la mesa; cada 3 libros sube la emoción (y la música); ánimo que baja si la agobias; ejercicio de respiración.
// Intro "Transicion-Malkuth" al final de la clase.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;
using static Exe.Limbus;

namespace Exe
{
    [EstiloDe("historia")]
    public class Malkuth : Estilo
    {
        const int LibrosNivel = 3, Estante = 6, Bajar = 75000, Prisa = 5, PrisaMs = 10000, Respira = 6800;
        const double Hundirse = 30;
        static readonly string[] Canciones = { "skins\\malkuth\\historia.mp3", "skins\\malkuth\\historia.mp3", "skins\\malkuth\\batalla1.mp3", "skins\\malkuth\\batalla2.mp3", "skins\\malkuth\\batalla2.mp3", "skins\\malkuth\\batalla3.mp3" };
        static readonly Color[] Lomos = { C(196, 150, 60), C(150, 60, 40), C(70, 96, 60), C(60, 70, 120), C(120, 80, 40), C(220, 196, 140) };

        // lo que lleva hecho se guarda al cambiar de skin (PS $script:mk)
        class Estado
        {
            public int Libros, Mesa, Estantes, Nivel, Puntos, Ultima = Environment.TickCount, Fx, EgoT, Respira, RespiraT0;
            public double Animo = 80.0, Toques; public bool Hundida, RespiraDos; public List<int> Apps = new List<int>();
        }
        static Estado e = new Estado();
        Bitmap bmpFondo; Image fondo, emblema, ego; MusicaFondo musica; string pista = "";

        public override void Entrar()
        {
            fondo = Img(K.S("FondoImg")); emblema = Img(K.S("Emblema"));
            // Malkuth: guarda sus libros, su emoción y su ánimo; al volver se suelta la carta de la Realización
            e.Respira = 0; e.EgoT = 0; e.Ultima = Environment.TickCount; Base();
            MusicaOn();
        }
        public override void Salir()
        {
            fondo?.Dispose(); fondo = null; bmpFondo?.Dispose(); bmpFondo = null; emblema?.Dispose(); emblema = null; ego?.Dispose(); ego = null;
            MusicaOff();
        }
        // música: la canción del nivel de emoción actual (si ya suena, no la corta)
        void MusicaOn()
        {
            if (!App.Sonido || Musica.Sonando) return;
            string p = Canciones[Math.Min(5, Math.Max(0, e.Nivel))];
            if (musica != null && pista == p) return;
            MusicaOff(); musica = new MusicaFondo(p, 0.6); musica.On(); pista = p;
        }
        void MusicaOff() { musica?.Off(); musica = null; pista = ""; }
        // cara de reposo: la sombría si está hundida, la normal si no
        void Base()
        {
            if (!P.Actores.TryGetValue("M", out var a)) return;
            string nueva = e.Hundida ? "sombria" : "main";
            if (a.Base != nueva) { a.Base = nueva; if (a.Hasta == 0) P.ActorPose("M", nueva, 0); }
        }
        void CaraM(string pose, int ms) { if (e.Respira > 0) return; P.ActorPose("M", pose, ms); }
        // sube o baja el ánimo; si baja de 30 se hunde (true si se acaba de hundir)
        bool Animo(double d)
        {
            e.Animo = Math.Max(0.0, Math.Min(100.0, e.Animo + d));
            if (!e.Hundida && e.Animo < Hundirse)
            {
                e.Hundida = true; Base(); P.ActorPose("M", "sombria", 0);
                DecirFijo(Azar(K.L("Hundida")), "x"); return true;
            }
            return false;
        }
        // una app abierta = un libro de historia para la planta
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            int ahora = Environment.TickCount; e.Ultima = ahora;
            // ¿demasiado deprisa?
            e.Apps.Add(ahora);
            while (e.Apps.Count > 0 && ahora - e.Apps[0] > PrisaMs) e.Apps.RemoveAt(0);
            e.Libros++; e.Mesa++; e.Puntos++;
            Sonido("pagina");
            P.NuevoFlotante("+1 libro", 466, 196, C(250, 232, 180), 15, "Palatino Linotype");
            bool dicho = false;
            if (e.Apps.Count >= Prisa)
            {
                e.Apps.Clear();
                if (!Animo(-12)) { CaraM("enfado", 2600); DecirFijo(Azar(K.L("Prisa")), "x"); }
                dicho = true;
            }
            else Animo(3);
            // la mesa se llena: los coloca en la estantería
            if (e.Mesa >= Estante)
            {
                e.Mesa = 0; e.Estantes++; Sonido("libro");
                if (!dicho && !e.Hundida) { CaraM("feliz", 3000); Decir(Azar(K.L("Estante"))); dicho = true; }
            }
            // nivel de emoción: cada 3 libros sube uno y cambia la música
            if (e.Puntos >= LibrosNivel && e.Nivel < 5)
            {
                e.Puntos = 0; e.Nivel++; e.Fx = 12;
                Sonido("emocion"); MusicaOn();
                P.NuevoFlotante("EMOCIÓN " + e.Nivel, 584, 110, C(255, 214, 110), 18, "Palatino Linotype");
                if (e.Nivel >= 5) { Realizacion(); dicho = true; }
                else if (!dicho && !e.Hundida) { CaraM("decidida", 3000); DecirFijo(Azar(K.L("Emocion")), "x", 1500); dicho = true; }
            }
            if (e.Nivel >= 5) e.Puntos = 0;
            if (!dicho)
            {
                if (e.Hundida) Decir(Azar(K.L("HundidaApp")));
                else { CaraM(Azar(new[] { "feliz", "decidida" }), 2400); Decir(linea); }
            }
            Invalidar();
        }
        // nivel de emoción 5: Realización de la Planta de Historia
        void Realizacion()
        {
            e.EgoT = 90; e.Animo = 100.0;
            if (e.Hundida) { e.Hundida = false; Base(); }
            Sonido("ego"); P.ActorPose("M", "combate", 4200);
            DecirFijo(Azar(K.L("Realizacion")), "x");
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. ¡Te abro la web! Un libro prestado de otra biblioteca también cuenta, ¿eh?");
        // una app que no aparece: le sienta fatal
        public override void NoEncontrada(BotonDef b)
        {
            if (Animo(-22)) return;
            CaraM("herida", 1600); Decir($"No encuentro {b.Nombre}... *Busca en todas las estanterías.* Lo siento. Debería haberlo tenido preparado.");
        }
        public override void ClicActor(string id)
        {
            if (e.Respira > 0) { DecirFijo(Azar(new[] { "Shhh... respira conmigo. Despacio.", "*Te hace un gesto con la mano: despacio.* Aún no hemos terminado." }), "x", 0); return; }
            if (e.Hundida)
            {
                // el ejercicio de respiración (el que le enseñó Roland)
                int ahora = Environment.TickCount;
                e.Respira = ahora + Respira; e.RespiraT0 = ahora; e.RespiraDos = false;
                P.ActorPose("M", "respira", Respira + 200);
                Sonido("respira");
                DecirFijo("Vale... vamos a respirar hondo. Uno, coge aiiire...", "x", 0);
                Invalidar(); return;
            }
            e.Toques += 1.0;
            if (e.Toques >= 5.0)
            {
                e.Toques = 2.0;
                if (!Animo(-15)) { CaraM("enfado", 2200); Decir(Azar(K.L("Pesado"))); }
            }
            else if (Rnd.Next(100) < 22)
            {
                P.ActorPose("M", "tropiezo", 1500); Sonido("tropiezo");
                if (P.Actores.TryGetValue("M", out var a)) a.Salto = 12;
                Decir(Azar(K.L("Tropiezo")));
            }
            else { CaraM(Azar(new[] { "feliz", "decidida", "main" }), 2200); Decir(Azar(K.Clic)); }
            Invalidar();
        }
        public override void Idle(int r)
        {
            if (e.Respira > 0) return;
            if (e.Hundida) Decir(Azar(K.L("HundidaIdle")));
            else if (r < 30) { CaraM("decidida", 4000); Decir(Azar(K.Idle)); }
            else if (r < 40) { P.ActorPose("M", "tropiezo", 1500); Sonido("tropiezo"); Decir(Azar(K.L("Tropiezo"))); }
            else if (r < 54) { CaraM("feliz", 4000); Decir(Azar(K.L("Aficiones"))); }
            else if (r < 62) { CaraM("sombria", 4500); Decir(Azar(K.L("Recuerdos"))); }
            else Decir(Azar(K.Idle));
        }
        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount;
            // la música: se repite al acabar, sigue el volumen y se calla si quitas el sonido
            if (!App.Sonido) MusicaOff(); else if (musica == null) MusicaOn(); else musica.Tick();
            // si no abres nada en un rato, la emoción baja un nivel (y la música se calma)
            if (e.Nivel > 0 && ahora - e.Ultima > Bajar) { e.Nivel--; e.Puntos = 0; e.Ultima = ahora; MusicaOn(); }
            // los toques se olvidan solos; el ánimo se recupera despacio (si está hundida no)
            if (e.Toques > 0.0) e.Toques = Math.Max(0.0, e.Toques - 0.015);
            if (!e.Hundida && e.Animo < 70.0) e.Animo = Math.Min(70.0, e.Animo + 0.01);
            // el ejercicio de respiración: a la mitad suelta el aire; al acabar, vuelve a estar bien
            if (e.Respira > 0)
            {
                if (!e.RespiraDos && ahora - e.RespiraT0 >= Respira / 2) { e.RespiraDos = true; Sonido("respira"); DecirFijo("Y dos... suéltalo. Fuuuu...", "x", 0); }
                if (ahora >= e.Respira)
                {
                    e.Respira = 0; e.Hundida = false; e.Animo = 80.0; e.Toques = 0.0;
                    Base(); P.ActorPose("M", "feliz", 3500);
                    DecirFijo(Azar(K.L("Recupera")), "x");
                }
            }
            if (e.Fx > 0) e.Fx--;
            if (e.EgoT > 0) { e.EgoT--; if (e.EgoT == 0 && ego != null) { ego.Dispose(); ego = null; } }
            // la vela, el círculo de respirar y la carta se mueven: se repinta la escena y la barra de abajo
            P.InvalidarEscena();
            float Z = App.K; P.Invalidate(new Rectangle(0, (int)(270 * Z), (int)(410 * Z), (int)(50 * Z)));
        }

        // ---- dibujo ----
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // la Planta de Historia (fondo de sus diálogos): estanterías con luz dorada, oscurecida a la izquierda
            FondoCache(g, ref bmpFondo, W, H, gb =>
            {
                gb.Clear(C(36, 26, 16));
                ImagenCubrir(gb, fondo, 0, 0, W, H, 0.5f, 0.5f);
                Degradado(gb, 0, 0, 420, H, C(220, 30, 22, 12), C(160, 30, 22, 12), 0);
                Degradado(gb, 420, 0, 80, H, C(160, 30, 22, 12), C(0, 30, 22, 12), 0);
                Degradado(gb, 400, 230, W - 400, H - 230, C(0, 20, 14, 8), C(170, 20, 14, 8), 90);
                gb.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pan = RutaRedonda(8, 60, 394, H - 66, 8))
                using (var b = new SolidBrush(C(175, 38, 28, 18))) using (var p = new Pen(C(214, 170, 90), 2)) { gb.FillPath(b, pan); gb.DrawPath(p, pan); }
                // la mesa de lectura (a la izquierda de Malkuth) y su sombra
                E(gb, C(100, 0, 0, 0), 628, 304, 116, 14);
                R(gb, C(90, 0, 0, 0), 432, 268, 172, 8);
                Degradado(gb, 428, 252, 172, 16, C(128, 84, 44), C(86, 54, 26), 90);
                using (var p = new Pen(C(58, 36, 16), 1.5f)) gb.DrawRectangle(p, 428, 252, 172, 16);
                foreach (int px in new[] { 440, 584 }) R(gb, C(78, 48, 22), px, 268, 8, H - 268);
                // barra de arriba: ocre de la planta, con el emblema de Malkuth
                Degradado(gb, 0, 0, W, 52, C(120, 86, 40), C(72, 50, 22), 90);
                R(gb, C(240, 206, 120), 0, 50, W, 3); R(gb, C(40, 28, 14), 0, 53, W, 2);
                if (emblema != null) gb.DrawImage(emblema, 474, 3, 48, 47);
            }, fondo != null);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            Pintar(g, W, H);
            Burbuja(g);
            P.PintarFlotantes(g);
        }
        // ficha de catálogo de la biblioteca: cartulina crema, una línea roja arriba y un marcapáginas
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var s = RutaRedonda(x + 3, y + 3, w, h, 4)) using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillPath(b, s);
            using (var r = RutaRedonda(x, y, w, h, 4))
            {
                using (var b = new SolidBrush(C(250, 242, 222))) g.FillPath(b, r);
                using (var p = new Pen(C(150, 110, 50), 1.6f)) g.DrawPath(p, r);
            }
            using (var p = new Pen(C(150, 200, 60, 50), 1)) g.DrawLine(p, x + 4, y + 4, x + w - 30, y + 4);
            using (var b = new SolidBrush(C(200, 50, 45)))
                g.FillPolygon(b, new[] { new PointF(x + w - 24, y - 6), new PointF(x + w - 14, y - 6), new PointF(x + w - 14, y + 12), new PointF(x + w - 19, y + 8), new PointF(x + w - 24, y + 12) });
        }
        // botón como el lomo de un libro: cuero marrón con filetes dorados; al pasar el ratón, dorado
        public override float MargenBoton => 12;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(96, 68, 32) : C(38, 28, 18));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 4 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(236, 196, 106) : enBarra ? C(74, 52, 24) : C(92, 60, 30))) g.FillPath(br, rr);
                using (var p = new Pen(C(214, 170, 90), 1.6f * Z)) g.DrawPath(p, rr);
            }
            if (!enBarra)
                using (var fil = new Pen(C(140, 236, 196, 106), Z))
                    foreach (float fx in new[] { 8 * Z, W - 11 * Z }) g.DrawLine(fil, fx, 6 * Z, fx, H - 8 * Z);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(50, 32, 14) : C(250, 236, 200))) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), fmt);
            return true;
        }

        // la mesa: libros apilados y una vela con forma de patata
        void PintarMesa(Graphics g)
        {
            for (int i = 0; i < e.Mesa; i++)
            {
                int bw = 50 + (i * 7) % 12, bx = 452 + (i * 5) % 9 - 4, by = 242 - i * 9;
                R(g, Lomos[i % Lomos.Length], bx, by, bw, 9);
                using (var p = new Pen(C(40, 24, 10), 1)) g.DrawRectangle(p, bx, by, bw, 9);
                R(g, C(160, 250, 230, 170), bx + 6, by + 3, bw - 12, 2);
            }
            // vela-patata: cuerpo marrón con "ojos" de patata, mecha y una llama que se mueve suave
            float vx = 556, vy = 226;
            E(g, C(196, 150, 90), vx, vy, 30, 26);
            using (var p = new Pen(C(110, 76, 40), 1.5f)) g.DrawEllipse(p, vx, vy, 30, 26);
            foreach (var q in new[] { (8, 9), (19, 14), (12, 18) }) E(g, C(140, 100, 56), vx + q.Item1, vy + q.Item2, 3, 2);
            using (var p = new Pen(C(40, 30, 20), 1.5f)) g.DrawLine(p, vx + 15, vy, vx + 15, vy - 5);
            double tl = Environment.TickCount / 1000.0, os = Math.Sin(tl * 5.3) * 1.5, al = 14 + Math.Sin(tl * 3.1) * 2;
            E(g, C(60, 255, 200, 90), vx + 3, vy - 22, 24, 24);
            E(g, C(255, 196, 80), (float)(vx + 11 + os), (float)(vy - 5 - al), 8, (float)al);
            E(g, C(255, 246, 200), (float)(vx + 13 + os), (float)(vy - 1 - al * 0.6), 4, (float)(al * 0.5));
        }
        void Pintar(Graphics g, int W, int H)
        {
            // la mesa con los libros que van llegando y la vela-patata
            PintarMesa(g);
            // al subir el nivel de emoción, un brillo dorado suave sobre la escena
            if (e.Fx > 0) R(g, C((int)Math.Min(100, e.Fx * 8), 255, 210, 110), 404, 56, W - 404, 218);
            // el ejercicio de respiración: un círculo dorado que crece y se encoge
            if (e.Respira > 0)
            {
                double q = Math.Min(1.0, (Environment.TickCount - e.RespiraT0) / (double)Respira);
                float rad = (float)(18 + 46 * Math.Sin(q * Math.PI)), cx = 508, cy = 136;
                E(g, C(50, 255, 220, 140), cx - rad, cy - rad, 2 * rad, 2 * rad);
                using (var p = new Pen(C(200, 255, 220, 140), 2.5f)) g.DrawEllipse(p, cx - rad, cy - rad, 2 * rad, 2 * rad);
                using (var p = new Pen(C(90, 255, 220, 140), 1)) g.DrawEllipse(p, cx - 64, cy - 64, 128, 128);
                string txr = q < 0.5 ? "COGE AIRE" : "SUÉLTALO";
                float tw; using (var fr = FntP("Palatino Linotype", 10, FontStyle.Bold)) tw = g.MeasureString(txr, fr).Width;
                TextoColor(g, txr, "Palatino Linotype", 13, cx - tw / 2 - 2, cy - 9, C(250, 242, 222), C(60, 40, 20), 3);
            }
            // Realización de la Planta: la carta "The Will to Stand up Straight"
            if (e.EgoT > 0)
            {
                if (ego == null) ego = Img(K.S("Ego"));
                int q = 90 - e.EgoT; double esc = Math.Min(1.0, q / 6.0), alf = Math.Min(1.0, e.EgoT / 10.0);
                R(g, C((int)(150 * alf), 10, 6, 2), 404, 56, W - 404, 218);
                if (ego != null)
                {
                    float cw = (float)(196 * (0.6 + 0.4 * esc)), ch = cw * ego.Height / ego.Width, cx = 512 - cw / 2, cy = 132 - ch / 2;
                    DibujarAlfa(g, ego, new Rectangle((int)cx, (int)cy, (int)cw, (int)ch), (float)alf);
                    using (var p = new Pen(C((int)(255 * alf), 236, 196, 106), 2)) g.DrawRectangle(p, cx, cy, cw, ch);
                    TextoColor(g, "THE WILL TO STAND UP STRAIGHT", "Palatino Linotype", 11, 418, cy + ch + 6, C((int)(255 * alf), 250, 232, 180), C((int)(255 * alf), 30, 20, 10), 3);
                    T(g, "Realización de la Planta de Historia", "Palatino Linotype", 8, FontStyle.Italic, C((int)(255 * alf), 236, 196, 106), 420, cy + ch + 24);
                }
            }
            // abajo: libros catalogados, NIVEL DE EMOCIÓN (5 puntos) y ÁNIMO
            var osc = C(230, 60, 40, 18); var cl = C(250, 236, 200);
            int nl = e.Libros;
            YtPastilla(g, 16, 280, 98, 24, osc, "📖 " + nl + " " + (nl == 1 ? "libro" : "libros"), cl, 8.5f);
            YtPastilla(g, 120, 280, 150, 24, osc, null, cl, 8);
            T(g, "EMOCIÓN", "Segoe UI", 7.5, FontStyle.Bold, cl, 128, 285);
            for (int i = 0; i < 5; i++)
            {
                E(g, i < e.Nivel ? C(255, 210, 100) : C(40, 28, 14), 188 + i * 15, 286, 11, 11);
                using (var p = new Pen(C(214, 170, 90), 1)) g.DrawEllipse(p, 188 + i * 15, 286, 11, 11);
            }
            YtPastilla(g, 276, 280, 122, 24, osc, null, cl, 8);
            T(g, "ÁNIMO", "Segoe UI", 7.5, FontStyle.Bold, cl, 284, 285);
            double av = e.Animo;
            using (var p = RutaRedonda(322, 287, 68, 10, 5)) using (var b = new SolidBrush(C(40, 28, 14))) g.FillPath(b, p);
            var ca = e.Hundida ? C(120, 130, 150) : av < 50 ? C(230, 150, 60) : C(150, 210, 110);
            if (av > 1) using (var p = RutaRedonda(322, 287, (float)Math.Max(10.0, 68.0 * av / 100.0), 10, 5)) using (var b = new SolidBrush(ca)) g.FillPath(b, p);
        }

        // ---- Transicion-Malkuth: la Planta de Historia, Malkuth plantándole cara a Angela y ella con su libro ----
        const int MiAngela = 3200, MiMalkuth = 5800, MiNombre = 6400, MiFin = 9300;
        int miT0; readonly HashSet<string> miHechos = new HashSet<string>(); Image miPlanta, miAngela, miFondo, miMalk, miEmb;
        public override bool Intro(string msg)
        {
            miPlanta = Img(K.S("IntroPlanta")); miAngela = Img(K.S("IntroAngela")); miFondo = Img(K.S("FondoImg"));
            miMalk = Img("skins\\malkuth\\malkuth.png"); miEmb = Img(K.S("Emblema"));
            P.IRecursos.Clear();
            foreach (var im in new[] { miPlanta, miAngela, miFondo, miMalk, miEmb }) if (im != null) P.IRecursos.Add(im);
            miT0 = 0; miHechos.Clear();
            P.IntroOverlay(400, PintarIntro, (ov, p) =>
            {
                if (p == 1) { miT0 = Environment.TickCount; MusicaOn(); }
                int ms = Environment.TickCount - miT0;
                foreach (var ev in new[] { (250, "pagina"), (MiMalkuth, "libro") })
                    if (ms >= ev.Item1 && miHechos.Add(ev.Item2)) Sonido(ev.Item2);
                if (ms > MiFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= ov.Height / 5;
            }, msg);
            return true;
        }
        void PintarIntro(Graphics g, int W, int H, int paso)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            int ms = miT0 > 0 ? Environment.TickCount - miT0 : 0;
            g.Clear(C(24, 16, 8));
            if (ms < MiAngela && miPlanta != null)
            {
                DibujarCubriendo(g, miPlanta, W, H, 1f + ms / 12000f, 0.5f, 0.45f);
                R(g, C(90, 20, 12, 4), 0, 0, W, H);
                if (miEmb != null)
                {
                    var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)Math.Min(1.0, ms / 900.0) }; const int es = 110;
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        g.DrawImage(miEmb, new Rectangle(W / 2 - es / 2, H / 2 - es / 2 - 30, es, es), 0, 0, miEmb.Width, miEmb.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                if (ms >= 700)
                {
                    int al = (int)(255 * Math.Min(1.0, (ms - 700) / 500.0));
                    R(g, C((int)(al * 0.55), 0, 0, 0), 0, H - 74, W, 74);
                    TextoColor(g, "PLANTA DE HISTORIA", "Palatino Linotype", 24, 30, H - 70, C(al, 250, 232, 180), C(al, 40, 24, 8), 5);
                    using (var f = FntP("Palatino Linotype", 11, FontStyle.Italic)) using (var b = new SolidBrush(C(al, 236, 196, 106))) g.DrawString("1.ª planta de la Biblioteca  ·  Library of Ruina", f, b, 32, H - 32);
                }
            }
            else if (ms < MiMalkuth && miAngela != null)
            {
                DibujarCubriendo(g, miAngela, W, H, 1f + (ms - MiAngela) / 10000f, 0.62f, 0.4f);
                const string txt = "«Enfrenta el pasado, construye el futuro.»"; int n = Math.Min(txt.Length, (ms - MiAngela - 300) / 45);
                if (n > 0)
                {
                    R(g, C(150, 0, 0, 0), 0, H - 56, W, 56);
                    TextoColor(g, txt.Substring(0, n), "Palatino Linotype", 18, 30, H - 46, C(250, 242, 222), C(30, 20, 10), 4);
                }
            }
            else if (miFondo != null)
            {
                DibujarCubriendo(g, miFondo, W, H, 1f + (ms - MiMalkuth) / 9000f, 0.5f, 0.5f);
                Degradado(g, 0, 0, W * 0.62f, H, C(210, 30, 22, 12), C(0, 30, 22, 12), 0);
                if (miMalk != null)
                {
                    double q = Math.Min(1.0, (ms - MiMalkuth) / 550.0), ee = 1 - Math.Pow(1 - q, 3);
                    float nh = H * 0.98f, nw = miMalk.Width * nh / miMalk.Height;
                    g.DrawImage(miMalk, W * 0.78f - nw / 2, (float)(H - nh + (1 - ee) * nh * 0.8 + Math.Sin(ms / 450.0) * 2), nw, nh);
                }
                if (ms >= MiNombre)
                {
                    double q = Math.Min(1.0, (ms - MiNombre) / 400.0), ee = 1 - Math.Pow(1 - q, 3);
                    TextoColor(g, "MALKUTH", "Palatino Linotype", 58, (float)(40 - (1 - ee) * 320), 60, C(250, 232, 180), C(60, 36, 12), 10);
                    if (ms >= MiNombre + 450) TextoColor(g, "Bibliotecaria Patrona de la Planta de Historia", "Palatino Linotype", 15, 46, 138, C(236, 196, 106), C(30, 20, 10), 5);
                    if (ms >= MiNombre + 1000)
                    {
                        const string txt = "¡Encantada! ¡Que sea un combate justo!"; int n = Math.Max(0, Math.Min(txt.Length, (ms - MiNombre - 1000) / 55));
                        TextoColor(g, txt.Substring(0, n), "Segoe UI", 20, 48, 176, C(255, 255, 255), C(120, 70, 20), 5);
                    }
                }
            }
            // motas doradas de polvo de biblioteca
            double tt = ms / 1000.0;
            for (int i = 0; i < 26; i++)
            {
                double px = (i * 137 + 40) % W + Math.Sin(tt + i) * 8, py = H - ((tt * (18 + (i % 7) * 4) + i * 61) % (H + 20));
                using (var b = new SolidBrush(C(60 + (i % 5) * 25, 255, 220, 140))) g.FillEllipse(b, (float)px, (float)py, 2 + i % 3, 2 + i % 3);
            }
            if (ms < 600) R(g, C((int)(255 * (1 - ms / 600.0)), 0, 0, 0), 0, 0, W, H);
        }
    }
}
