// c00lgui (Estilo 'ojo'): VALENCINA (Limbus Company), EL OJO DE LA PRECOGNICIÓN. 30 cargas de ojo, esquiva y contraataca al clic,
// Futuro Acelerado con cada app, Sobrecalentamiento y Aturdimiento, HORA DE CAZAR (presa marcada) y el vaso de Old Parr.
// Intro "Transicion-Valencina" (con PROELIUM FATALE de Compartido\Intros.cs) al final de la clase.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;
using static Exe.Limbus;

namespace Exe
{
    [EstiloDe("ojo")]
    public class Valencina : Estilo
    {
        const int OjoMax = 30, Rafaga = 3, RafagaMs = 1300, CalorMs = 25000, GolpesAturdir = 5, AturdidaMs = 4200, CazaCada = 8,
            Rellenar = 18000, Hielo = 4, CalorHielo = 8000, AcelBaja = 30000, Copas = 3, CopasMs = 120000, MiradaMs = 12000, Esquiva = 700;
        const float OjoX = 645, OjoY = 116;
        static readonly float[] Espada = { 747, 134, 556, 290 };

        class Estado
        {
            public int Ojo = OjoMax, Acel, Calor, Golpes, Aturdida, Apps, UltApp = Environment.TickCount, RellenoT, Tajo, Fx, MiradaT = Environment.TickCount;
            public string Presa = ""; public bool Vaso = true, Mira, EvHay, EvTajo; public int EvT0, EvDir;
            public List<int> Clics = new List<int>(), CopasL = new List<int>();
            public bool DispHay; public int DispT0; public string DispNombre; public string HudClave = "";
        }
        static Estado e;
        Bitmap bmpFondo; Image fondo; readonly Dictionary<string, Image> iconos = new Dictionary<string, Image>();
        MusicaFondo musica = new MusicaFondo("skins\\valencina\\tema.mp3", 0.55);

        Image Icono(string clave) { if (!iconos.ContainsKey(clave)) iconos[clave] = Img(K.S(clave)); return iconos[clave]; }
        public override void Entrar() { fondo = Img(K.S("FondoImg")); if (e == null) e = new Estado(); ActoresVaso(); musica.On(); }
        public override void Salir()
        {
            fondo?.Dispose(); fondo = null; bmpFondo?.Dispose(); bmpFondo = null; foreach (var im in iconos.Values) im?.Dispose(); iconos.Clear();
            musica.Off(); e = null;
            foreach (var b in Botones()) b.Invalidate();
        }
        // el vaso: lleno o vacío según toque
        void ActoresVaso()
        {
            if (!P.Actores.TryGetValue("G", out var a) || e == null) return;
            string nueva = e.Vaso ? "main" : "vacio"; a.Base = nueva;
            if (a.Hasta == 0 && a.Pose != nueva) { a.Pose = nueva; a.Frame = 0; a.Acc = 0; a.SeleccionarFrame(); }
        }
        void Flot(string t, float x, float y, Color c, float tam, string f = "Palatino Linotype") => P.NuevoFlotante(t, x, y, c, tam, f);

        // suma o quita cargas del ojo; a 0 se sobrecalienta (true si acaba de pasar)
        bool Ojo(int d)
        {
            if (e.Calor > 0) return false;
            e.Ojo = Math.Max(0, Math.Min(OjoMax, e.Ojo + d));
            int tope = e.Ojo / 3; if (e.Acel > tope) e.Acel = tope;
            if (e.Ojo <= 0) { Calor(); return true; }
            return false;
        }
        void Calor()
        {
            e.Calor = Environment.TickCount + CalorMs; e.Golpes = 0; e.Acel = 0; e.Fx = 14;
            Sonido("calor"); Flot("SOBRECALENTADO", 540, 96, C(255, 80, 60), 18);
            DecirFijo(Azar(K.L("Calor")), "x"); InvalidarEscena();
        }
        public override void ClicActor(string id)
        {
            if (e == null) return;
            int ahora = Environment.TickCount;
            if (id == "G") { Beber(); return; }
            if (id != "V") return;
            e.MiradaT = ahora;
            if (e.Aturdida > 0) return;
            if (e.Calor > 0)
            {
                // sobrecalentada ya no ve venir nada: el golpe entra
                e.Golpes++; P.ActorGolpe("V"); Sonido("golpe");
                Flot((12 + Rnd.Next(0, 19)).ToString(), 600 + Rnd.Next(-30, 31), 90 + Rnd.Next(0, 40), C(255, 230, 200), 20);
                if (e.Golpes >= GolpesAturdir)
                {
                    e.Aturdida = ahora + AturdidaMs; e.Calor = 0;
                    Sonido("aturdida"); Flot("ATURDIDA", 580, 80, C(255, 220, 120), 22);
                    if (P.Actores.TryGetValue("V", out var a)) { a.OY = 14; a.Alfa = 0.75f; }
                    DecirFijo(Azar(K.L("Aturdida")), "x");
                }
                else Decir(Azar(K.L("Golpe")));
                InvalidarEscena(); return;
            }
            if (e.EvHay) return;
            // ¿la estás acribillando? con 3 clics seguidos puede fallar la esquiva
            e.Clics.Add(ahora);
            while (e.Clics.Count > 0 && ahora - e.Clics[0] > RafagaMs) e.Clics.RemoveAt(0);
            if (e.Clics.Count >= Rafaga && Rnd.Next(100) < 50)
            {
                e.Clics.Clear(); P.ActorGolpe("V"); Sonido("golpe");
                Flot("FALLO DE ESQUIVA", 540, 96, C(255, 120, 90), 15);
                if (!Ojo(-3)) DecirFijo(Azar(K.L("Falla")), "x", 0);
                InvalidarEscena(); return;
            }
            // Precognición: lo esquiva y contraataca con Sezionatura di Coniglio
            int dir = Rnd.Next(100) < 70 ? -1 : 1;
            e.EvHay = true; e.EvT0 = ahora; e.EvDir = dir; e.EvTajo = false;
            Sonido("esquiva");
            Flot("ESQUIVA", 580 + dir * 40, 66, C(250, 220, 150), 16);
            if (!Ojo(-1)) { if (Rnd.Next(100) < 40) Decir(Azar(K.L("Contra"))); else Decir(Azar(K.L("Esquiva"))); }
            InvalidarEscena();
        }
        // el vaso de Old Parr con hielo
        void Beber()
        {
            int ahora = Environment.TickCount;
            if (!e.Vaso) { Decir(Azar(K.L("VasoVacio"))); return; }
            e.Vaso = false; e.RellenoT = ahora + Rellenar; ActoresVaso();
            Sonido("hielo");
            e.CopasL.Add(ahora);
            while (e.CopasL.Count > 0 && ahora - e.CopasL[0] > CopasMs) e.CopasL.RemoveAt(0);
            if (e.Calor > 0) { e.Calor = Math.Max(ahora + 1500, e.Calor - CalorHielo); Flot("-8 s DE CALOR", 430, 186, C(160, 220, 255), 14); }
            else if (e.Aturdida == 0 && e.Ojo < OjoMax) { Ojo(Hielo); Flot("+" + Hielo + " OJO", 430, 186, C(160, 220, 255), 14); }
            Decir(Azar(K.L("Beber")));
            InvalidarEscena();
        }
        // una app abierta = un choque (o la presa, si es la que tiene marcada)
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (e == null) return;
            int ahora = Environment.TickCount; e.UltApp = ahora; e.Apps++;
            string nom = b?.Nombre ?? "";
            if (e.Presa != "" && nom == e.Presa) { Disposal(nom); return; }
            bool dicho = false;
            if (e.Calor == 0 && e.Aturdida == 0)
            {
                int tope = e.Ojo / 3;
                if (e.Acel < tope)
                {
                    e.Acel++; Sonido("choque");
                    Flot("FUTURO ACELERADO " + e.Acel, 430, 120, C(255, 170, 60), 13);
                    if (e.Acel == tope && e.Acel >= 3) { Sonido("disparo"); DecirFijo(Azar(K.L("Acelera")), "x"); dicho = true; }
                }
                else
                {
                    Flot("-1 OJO", 430, 120, C(255, 110, 80), 14);
                    if (Ojo(-1)) dicho = true;
                    else if (Rnd.Next(100) < 40) { Decir(Azar(K.L("Sobrecarga"))); dicho = true; }
                }
            }
            if (!dicho && e.Presa == "" && e.Calor == 0 && e.Apps % CazaCada == 0) dicho = Caza();
            if (!dicho) Decir(linea);
            InvalidarEscena();
        }
        public override void AbreWeb(BotonDef b) => Decir($"¿No tienes {b.Nombre}? Patético. Te abro la web, y da gracias.");
        public override void NoEncontrada(BotonDef b) => Decir($"¿{b.Nombre}? No está. Alguien no ha hecho su trabajo. ¡LUCIO!");
        // HORA DE CAZAR: marca un botón al azar como presa
        bool Caza()
        {
            var bs = Botones(); if (bs.Count == 0) return false;
            e.Presa = ((BotonDef)bs[Rnd.Next(bs.Count)].Tag).Nombre;
            Sonido("caza");
            DecirFijo(string.Format(Azar(K.L("Caza")), e.Presa), "x");
            foreach (var c in bs) c.Invalidate();
            return true;
        }
        void Disposal(string nom)
        {
            e.Presa = ""; e.DispHay = true; e.DispT0 = Environment.TickCount; e.DispNombre = nom;
            Sonido("disposal");
            Flot("DISPOSAL", 440, 110, C(255, 60, 50), 22);
            DecirFijo(Azar(K.L("Disposal")), "x");
            foreach (var c in Botones()) c.Invalidate();
            InvalidarEscena();
        }
        public override void Idle(int r)
        {
            if (e != null && (e.Calor > 0 || e.Aturdida > 0 || e.EvHay)) return;
            if (e != null && e.CopasL.Count >= Copas) Decir(Azar(K.L("Borracha")));
            else if (e != null && !e.Vaso && r < 25) Decir(Azar(K.L("VasoVacio")));
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            if (e == null) return;
            int ahora = Environment.TickCount; float Z = App.K;
            // su música: se repite al acabar, sigue el volumen (más baja con el ojo sobrecalentado) y se calla sin sonido
            musica.Factor = e.Calor > 0 ? 0.6 : 1.0; musica.Tick();
            bool escena = false; P.Actores.TryGetValue("V", out var a);
            // la esquiva: se aparta de golpe, se queda un instante y vuelve; a los 140 ms, el contraataque
            if (e.EvHay)
            {
                int q = ahora - e.EvT0;
                if (!e.EvTajo && q >= 140) { e.EvTajo = true; e.Tajo = ahora; Sonido("tajo"); Flot("SEZIONATURA DI CONIGLIO", 416, 150, C(255, 170, 60), 12); }
                double dx = q < 110 ? q / 110.0 : q < 380 ? 1.0 : q < Esquiva ? 1.0 - (q - 380) / (Esquiva - 380.0) : 0.0;
                float lejos = e.EvDir < 0 ? 86 : 24;
                if (a != null) a.OX = (int)(e.EvDir * lejos * (1 - Math.Pow(1 - dx, 3)));
                if (q >= Esquiva) { e.EvHay = false; if (a != null) a.OX = 0; }
                escena = true;
            }
            if (e.Tajo > 0) { if (ahora - e.Tajo > 420) e.Tajo = 0; escena = true; }
            if (e.DispHay)
            {
                bool fin = ahora - e.DispT0 > 1000;
                foreach (var c in Botones()) if (fin || ((BotonDef)c.Tag).Nombre == e.DispNombre) c.Invalidate();
                if (fin) e.DispHay = false;
                escena = true;
            }
            // sobrecalentada: si nadie la aturde, el ojo se enfría solo y vuelve a 30
            if (e.Calor > 0 && ahora >= e.Calor) { e.Calor = 0; e.Ojo = OjoMax; e.Golpes = 0; DecirFijo(Azar(K.L("Enfria")), "x"); escena = true; }
            // aturdida: se levanta furiosa, con Shin y el ojo frío
            if (e.Aturdida > 0 && ahora >= e.Aturdida)
            {
                e.Aturdida = 0; e.Ojo = OjoMax; e.Golpes = 0;
                if (a != null) { a.OY = 0; a.Alfa = 1f; a.Salto = 10; }
                Sonido("choque"); Flot("心 SHIN", 590, 70, C(255, 90, 70), 22, "Yu Gothic");
                DecirFijo(Azar(K.L("Levanta")), "x"); escena = true;
            }
            // Lucio le rellena el vaso
            if (!e.Vaso && ahora >= e.RellenoT) { e.Vaso = true; ActoresVaso(); Sonido("hielo"); DecirFijo(Azar(K.L("Lucio")), "x"); escena = true; }
            // el Futuro Acelerado se enfría si pasas un rato sin abrir nada
            if (e.Acel > 0 && ahora - e.UltApp > AcelBaja) { e.Acel--; e.UltApp = ahora; }
            // con el ratón encima, su ojo tapado brilla
            bool mira = false;
            if (a != null && e.Calor == 0 && e.Aturdida == 0 && !P.Ocupado)
            {
                var pt = P.PointToClient(Cursor.Position); float mx = pt.X / Z, my = pt.Y / Z; var r = a.Rect;
                mira = mx >= r.X + 40 && mx <= r.X + r.Width - 20 && my >= r.Y && my <= r.Y + r.Height;
            }
            if (mira != e.Mira) { e.Mira = mira; escena = true; }
            if (mira && ahora - e.MiradaT > MiradaMs) { e.MiradaT = ahora; if (Rnd.Next(100) < 40) Decir(Azar(K.L("Mirada"))); }
            if (e.Fx > 0) { e.Fx--; escena = true; }
            if (e.Calor > 0 && !App.Aj.Epilepsia) escena = true;
            if (e.Acel > 0 && !App.Aj.Epilepsia && ahora % 200 < 50) escena = true;
            if (escena) InvalidarEscena();
            int seg = e.Calor > 0 ? (int)Math.Ceiling((e.Calor - ahora) / 1000.0) : 0;
            string clave = $"{e.Ojo}|{e.Acel}|{e.Presa}|{e.Golpes}|{seg}|{e.Aturdida > 0}";
            if (clave != e.HudClave) { e.HudClave = clave; InvalidarHud(); }
        }

        // ---- dibujo ----
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // el bar del Pasillo del Pulgar (a la derecha) y la pared de la Casa de las Arañas (detrás de los botones)
            FondoCache(g, ref bmpFondo, W, H, gb =>
            {
                Fondo(gb, W, H, fondo, 228, 180);
                gb.SmoothingMode = SmoothingMode.AntiAlias;
                using (var hilo = new Pen(C(110, 200, 30, 40), 1.4f)) { gb.DrawBezier(hilo, 0, 96, 140, 60, 260, 150, 410, 72); gb.DrawBezier(hilo, 0, 236, 180, 300, 300, 180, 410, 262); }
                PanelVino(gb, H);
                // la mesita del bar para su vaso
                E(gb, C(110, 0, 0, 0), 426, 270, 96, 12);
                R(gb, C(50, 24, 14), 470, 270, 8, H - 270);
                Degradado(gb, 428, 262, 92, 9, C(110, 60, 34), C(54, 26, 14), 90);
                using (var p = new Pen(C(200, 160, 90), 1)) gb.DrawRectangle(p, 428, 262, 92, 9);
                BarraVino(gb, W);
            }, fondo != null);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            if (e != null) Pintar(g, W, H);
            Limbus.Burbuja(g);
            P.PintarFlotantes(g);
        }
        // la presa marcada (mira roja) y los tajos de Disposal, dentro de cada botón
        public override float MargenBoton => 13;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            Boton(g, b, hover, EnBarra(b));
            if (e == null || EnBarra(b) || !(b.Tag is BotonDef d) || b.Parent != P.Grid) return true;
            string nom = d.Nombre; int bw = b.Width, bh = b.Height; float Z = App.K;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (e.Presa != "" && nom == e.Presa)
            {
                using (var roja = new Pen(C(230, 30, 30), 2 * Z))
                {
                    g.DrawRectangle(roja, 1.5f * Z, 1.5f * Z, bw - 4 * Z, bh - 4 * Z);
                    float cx = bw - 16 * Z, cy = bh / 2f, rr = 8 * Z;
                    g.DrawEllipse(roja, cx - rr, cy - rr, 2 * rr, 2 * rr);
                    foreach (var v in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                        g.DrawLine(roja, cx + v.Item1 * rr * 0.4f, cy + v.Item2 * rr * 0.4f, cx + v.Item1 * rr * 1.5f, cy + v.Item2 * rr * 1.5f);
                    E(g, C(230, 30, 30), cx - 1.5f * Z, cy - 1.5f * Z, 3 * Z, 3 * Z);
                }
            }
            if (e.DispHay && nom == e.DispNombre)
            {
                double q = (Environment.TickCount - e.DispT0) / 1000.0;
                for (int i = 0; i < 3; i++)
                {
                    double qi = (q - i * 0.16) / 0.22; if (qi <= 0) continue;
                    int alf = (int)(255 * Math.Max(0.0, 1.0 - (q - i * 0.16) / 0.8)); if (alf <= 0) continue;
                    double len = Math.Min(1.0, qi), y0 = bh * (0.15 + 0.32 * i), y1 = y0 + bh * 0.35 * (i % 2 != 0 ? -1 : 1);
                    using (var p1 = new Pen(C(alf, 255, 60, 40), 5 * Z)) using (var p2 = new Pen(C(alf, 255, 240, 200), 1.5f * Z))
                    { g.DrawLine(p1, 0, (float)y0, (float)(bw * len), (float)(y0 + (y1 - y0) * len)); g.DrawLine(p2, 0, (float)y0, (float)(bw * len), (float)(y0 + (y1 - y0) * len)); }
                }
            }
            return true;
        }

        void Pintar(Graphics g, int W, int H)
        {
            int ahora = Environment.TickCount; bool seguro = App.Aj.Epilepsia; P.Actores.TryGetValue("V", out var a);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float ox = a != null ? a.OX : 0, oy = a != null ? a.OY : 0;
            // estela dorada de la esquiva
            if (e.EvHay && a != null && a.Imgs.TryGetValue("main", out var img) && img != null)
            {
                var r = a.Rect; float s = Math.Min(r.Width / (float)img.Width, r.Height / (float)img.Height), iw = img.Width * s, ih = img.Height * s;
                foreach (float f in new[] { 0.35f, 0.7f })
                {
                    var cm = new ColorMatrix { Matrix33 = 0.3f * (1 - f) + 0.08f, Matrix40 = 0.35f, Matrix41 = 0.22f, Matrix42 = 0f };
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        float gx = r.X + (r.Width - iw) / 2 + ox * f, gy = r.Y + r.Height - ih;
                        g.DrawImage(img, new Rectangle((int)gx, (int)gy, (int)iw, (int)ih), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            // la espada se calienta con el Futuro Acelerado
            if (e.Acel > 0 && a != null && e.Aturdida == 0)
            {
                double q = Math.Min(1.0, e.Acel / 10.0), lat = seguro ? 1.0 : 0.8 + 0.2 * Math.Sin(ahora / 160.0);
                float x1 = Espada[0] + ox, y1 = Espada[1] + oy, x2 = Espada[2] + ox, y2 = Espada[3] + oy;
                using (var p1 = new Pen(C((int)(60 + 60 * q * lat), 255, 110, 20), (float)(6 + 10 * q)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var p2 = new Pen(C((int)(110 + 120 * q * lat), 255, 200, 110), (float)(1.5 + 1.5 * q)))
                { g.DrawLine(p1, x1, y1, x2, y2); g.DrawLine(p2, x1, y1, x2, y2); }
                using (var chis = new SolidBrush(C(220, 255, 190, 90)))
                    for (int i = 0; i < (int)(2 + 7 * q); i++)
                    {
                        double u = ((ahora / 1100.0) + i * 0.173) % 1.0, v = ((ahora / 700.0) + i * 0.41) % 1.0;
                        g.FillEllipse(chis, (float)(x1 + (x2 - x1) * u + 4 * Math.Sin(i * 3.1)), (float)(y1 + (y2 - y1) * u - 22 * v), 2.5f, 2.5f);
                    }
            }
            // el contraataque: un tajo naranja en arco hacia los botones
            if (e.Tajo > 0)
            {
                double q = (ahora - e.Tajo) / 420.0;
                if (q < 1)
                {
                    int alf = (int)(255 * (1 - q)); float barr = (float)(40 + 120 * Math.Min(1.0, q * 2.5));
                    using (var p1 = new Pen(C(alf, 255, 120, 30), (float)(16 * (1 - q) + 3)) { StartCap = LineCap.Round, EndCap = LineCap.Triangle })
                    using (var p2 = new Pen(C(alf, 255, 236, 190), (float)(4 * (1 - q) + 1)))
                    { g.DrawArc(p1, 420 + ox, 50, 300, 210, 150, barr); g.DrawArc(p2, 420 + ox, 50, 300, 210, 150, barr); }
                }
            }
            // ojo sobrecalentado: todo rojo
            if (e.Calor > 0)
            {
                double pul = seguro ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 260.0);
                R(g, C((int)(46 + 40 * pul), 200, 16, 16), 404, 56, W - 404, H - 56);
                Degradado(g, 404, 56, 70, H - 56, C(150, 110, 0, 0), C(0, 110, 0, 0), 0);
                Degradado(g, W - 70, 56, 70, H - 56, C(0, 110, 0, 0), C(150, 110, 0, 0), 0);
            }
            // su ojo tapado brilla cuando te ve venir
            if (a != null && (e.Mira || e.EvHay || e.Calor > 0) && e.Aturdida == 0)
            {
                float cx = OjoX + ox, cy = OjoY + oy; int[] col = e.Calor > 0 ? new[] { 255, 40, 30 } : new[] { 255, 180, 70 };
                E(g, C(70, col[0], col[1], col[2]), cx - 12, cy - 12, 24, 24);
                E(g, C(230, col[0], col[1], col[2]), cx - 3, cy - 2, 6, 4);
                using (var pb = new Pen(C(200, 255, 240, 200), 1.2f)) { g.DrawLine(pb, cx - 10, cy, cx + 10, cy); g.DrawLine(pb, cx, cy - 7, cx, cy + 7); }
            }
            // aturdida: estrellitas sobre el sombrero
            if (e.Aturdida > 0 && a != null)
                for (int i = 0; i < 3; i++)
                {
                    double an = ahora / 300.0 + i * 2.09;
                    TextoContorno(g, "✦", "Segoe UI Symbol", 14, (float)(650 + Math.Cos(an) * 30), (float)(66 + Math.Sin(an) * 8), C(255, 220, 120), 3);
                }
            // abajo: el OJO DE LA PRECOGNICIÓN (30 cargas), el FUTURO ACELERADO y la presa
            if (g.IsVisible(new RectangleF(8, 264, 402, 54)))
            {
                bool roja = e.Calor > 0; var oro = C(236, 196, 116); var rojo = C(240, 60, 46);
                var ico = Icono("PrecogImg");
                if (ico != null) { g.DrawImage(ico, 14, 271, 30, 30); using (var p = new Pen(roja ? rojo : oro, 1.5f)) g.DrawRectangle(p, 14, 271, 30, 30); }
                int seg = roja ? (int)Math.Ceiling((e.Calor - ahora) / 1000.0) : 0;
                string tit = roja ? $"OJO DE LA PRECOGNICIÓN  ·  SOBRECALENTADO  {seg} s" : e.Aturdida > 0 ? "OJO DE LA PRECOGNICIÓN  ·  ATURDIDA" : "OJO DE LA PRECOGNICIÓN";
                T(g, tit, "Palatino Linotype", 7.5, FontStyle.Bold, roja ? rojo : oro, 50, 268);
                using (var lleno = new SolidBrush(roja ? rojo : C(240, 190, 90))) using (var vacio = new SolidBrush(C(110, 90, 60, 40)))
                    for (int i = 0; i < OjoMax; i++)
                    {
                        float px = 54 + i * 10.2f, py = 291;
                        var pts = new[] { new PointF(px, py - 4.5f), new PointF(px + 3.6f, py), new PointF(px, py + 4.5f), new PointF(px - 3.6f, py) };
                        g.FillPolygon(i < e.Ojo || roja ? lleno : vacio, pts);
                    }
                TextoContorno(g, e.Ojo.ToString(), "Palatino Linotype", 17, 364, 277, roja ? rojo : oro, 3);
                int tope = e.Ojo / 3;
                T(g, $"FUTURO ACELERADO  {e.Acel}/{tope}", "Palatino Linotype", 7.5, FontStyle.Bold, C(255, 170, 70), 50, 299);
                if (roja || e.Aturdida > 0)
                {
                    T(g, "ATURDIMIENTO", "Palatino Linotype", 7.5, FontStyle.Bold, C(255, 220, 120), 196, 299);
                    for (int i = 0; i < GolpesAturdir; i++) { bool hecho = e.Aturdida > 0 || i < e.Golpes; R(g, hecho ? C(255, 220, 120) : C(90, 255, 220, 120), 290 + i * 14, 302, 11, 7); }
                }
                else if (e.Presa != "") T(g, "⌖ PRESA: " + e.Presa, "Palatino Linotype", 7.5, FontStyle.Bold, C(255, 90, 80), 196, 299);
            }
        }

        // ---- Transicion-Valencina: PROELIUM FATALE (vídeo), su primer plano con el puro y su ficha de jefa ----
        const int ViCara = 4100, ViFicha = 6700, ViFrase = 8500, ViFin = 11200;
        static readonly (string, bool)[] ViRasgos = { ("El Pulgar", false), ("La Casa de las Arañas", false), ("Le Sette Famiglie", true), ("Sottocapo", true), ("Guerra del Humo", false), ("Héroe de Guerra", false) };
        class ViLibera : IDisposable { public void Dispose() => Intros.ProeliumSoltar(); }
        int viT0; readonly HashSet<string> viHechos = new HashSet<string>(); Image viSprite, viCara, viFondo;
        public override bool Intro(string msg)
        {
            viSprite = Img(K.S("IntroImg")); viCara = Img(K.S("IntroCara")); viFondo = Img(K.S("FondoImg"));
            P.IRecursos.Clear();
            foreach (var im in new[] { viSprite, viCara, viFondo }) if (im != null) P.IRecursos.Add(im);
            P.IRecursos.Add(new ViLibera());
            viT0 = 0; viHechos.Clear();
            musica.Off();   // su tema empieza con la ficha (en PS Vl-Musica-On)
            P.IntroOverlay(400, PintarIntro, (ov, p) =>
            {
                if (p == 1) viT0 = Environment.TickCount;
                int ms = Environment.TickCount - viT0;
                foreach (var ev in new[] { (0, "pf"), (ViCara, "choque"), (ViFicha, "disparo"), (ViFin - 600, "tajo") })
                    if (ms >= ev.Item1 && viHechos.Add(ev.Item1.ToString())) Sonido(ev.Item2);
                if (ms >= ViFicha && viHechos.Add("musica")) musica.On();
                if (ms > ViFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) { Intros.ProeliumSoltar(); musica.On(); ov.Top -= ov.Height / 5; }
            }, msg);
            return true;
        }
        public override void AlSaltarIntro() { musica.On(); }
        void PintarIntro(Graphics g, int W, int H, int paso)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            int ms = viT0 > 0 ? Environment.TickCount - viT0 : 0;
            g.Clear(C(6, 2, 3));
            if (ms < ViCara)
            {
                if (ms < Intros.ProeliumMs) Intros.ProeliumPintar(g, W, H, ms);
            }
            else if (ms < ViFicha)
            {
                double q = (ms - ViCara) / (double)(ViFicha - ViCara);
                if (viCara != null) DibujarCubriendo(g, viCara, W, H, (float)(1.06 + 0.06 * q), 0.35f, 0.45f);
                R(g, C(60, 120, 0, 10), 0, 0, W, H); R(g, Color.Black, 0, 0, W, 30); R(g, Color.Black, 0, H - 30, W, 30);
                int al = (int)(255 * Math.Min(1.0, (ms - ViCara - 300) / 500.0));
                if (al > 0) using (var f = FntP("Palatino Linotype", 8.5, FontStyle.Bold)) using (var b = new SolidBrush(C(al, 214, 176, 100))) g.DrawString("OJO DE ODÍN  ·  RELIQUIA DE LA FAMIGLIA BOGNATELLI", f, b, 16, 9);
                const string txt = "«Te leo como un libro abierto.»"; int n = Math.Min(txt.Length, (ms - ViCara - 700) / 50);
                if (n > 0)
                {
                    R(g, C(150, 0, 0, 0), 0, H - 84, W, 54);
                    TextoColor(g, txt.Substring(0, n), "Palatino Linotype", 21, 30, H - 74, C(246, 232, 210), C(60, 8, 12), 4);
                }
            }
            else
            {
                int q = ms - ViFicha;
                if (viFondo != null) DibujarCubriendo(g, viFondo, W, H, 1.15f + q / 30000f, 0.85f, 0.5f);
                R(g, C(175, 14, 4, 6), 0, 0, W, H);
                using (var franja = new SolidBrush(C(120, 150, 16, 24)))
                    foreach (int fx in new[] { -60, 110, 300 })
                    {
                        float x0 = fx + q / 25f;
                        g.FillPolygon(franja, new[] { new PointF(x0 + 120, 0), new PointF(x0 + 150, 0), new PointF(x0 + 30, H), new PointF(x0, H) });
                    }
                Degradado(g, 0, 0, W * 0.6f, H, C(200, 10, 2, 4), C(0, 10, 2, 4), 0);
                if (viSprite != null)
                {
                    double qs = Math.Min(1.0, q / 600.0), es = 1 - Math.Pow(1 - qs, 3);
                    float nh = H * 1.12f, nw = viSprite.Width * nh / viSprite.Height;
                    g.DrawImage(viSprite, (float)(W * 0.74 - nw / 2 + (1 - es) * W * 0.5), (float)(H - nh * 0.96 + Math.Sin(q / 500.0) * 2), nw, nh);
                }
                if (q >= 250)
                {
                    double qn = Math.Min(1.0, (q - 250) / 450.0), en = 1 - Math.Pow(1 - qn, 3);
                    using (var f = FntP("Palatino Linotype", 10, FontStyle.Bold)) using (var b = new SolidBrush(C(214, 176, 100))) g.DrawString("THE THUMB NURSEFATHER", f, b, (float)(34 - (1 - en) * 300), 46);
                    TextoColor(g, "VALENCINA", "Palatino Linotype", 60, (float)(30 - (1 - en) * 360), 62, C(242, 218, 160), C(90, 8, 12), 9);
                    using (var f = FntP("Palatino Linotype", 9, FontStyle.Bold)) using (var b = new SolidBrush(C(236, 90, 70))) g.DrawString("LV. 77", f, b, (float)(36 - (1 - en) * 300), 136);
                }
                for (int i = 0; i < ViRasgos.Length; i++)
                {
                    int ti = q - 800 - i * 160; if (ti < 0) continue;
                    int al = (int)(255 * Math.Min(1.0, ti / 250.0)); float rx = 36 + (float)(1 - Math.Min(1.0, ti / 250.0)) * -30, ry = 160 + i * 19;
                    string tx = "◆  " + ViRasgos[i].Item1;
                    using (var fr = FntP("Palatino Linotype", 9, FontStyle.Bold))
                    {
                        using (var b = new SolidBrush(C(al, 240, 226, 200))) g.DrawString(tx, fr, b, rx, ry);
                        if (ViRasgos[i].Item2 && ti > 300)
                        {
                            float lw = g.MeasureString(tx, fr).Width * (float)Math.Min(1.0, (ti - 300) / 200.0);
                            using (var pn = new Pen(C(220, 40, 40), 2)) g.DrawLine(pn, rx + 2, ry + 8, rx + lw, ry + 8);
                        }
                    }
                }
                if (ms >= ViFrase)
                {
                    const string txt = "«¡Lucio! ¿Has acabado de limpiar la morralla...? Ja. Lo suponía. Idiota.»";
                    int n = Math.Min(txt.Length, (ms - ViFrase) / 38);
                    R(g, C(190, 0, 0, 0), 0, H - 44, W, 44); R(g, C(170, 30, 36), 0, H - 44, 5, 44);
                    using (var f = FntP("Segoe UI", 11, FontStyle.Bold)) using (var b = new SolidBrush(C(246, 232, 210))) g.DrawString(txt.Substring(0, n), f, b, 16, H - 34);
                }
                double qf = (ms - (ViFin - 600)) / 600.0;
                if (qf > 0 && qf < 1)
                {
                    int alt = (int)(255 * (1 - qf)); double la = Math.Min(1.0, qf * 3);
                    using (var p1 = new Pen(C(alt, 255, 120, 30), 14)) using (var p2 = new Pen(C(alt, 255, 250, 230), 3))
                        foreach (var pp in new[] { p1, p2 }) g.DrawLine(pp, 0, H * 0.85f, (float)(W * la), (float)(H * 0.85 - H * 0.7 * la));
                }
            }
            // brasas naranjas
            double tt = ms / 1000.0;
            for (int i = 0; i < 22; i++)
            {
                double px = (i * 151 + 30) % W + Math.Sin(tt * 1.3 + i) * 10, py = H - ((tt * (26 + (i % 6) * 9) + i * 53) % (H + 20));
                using (var b = new SolidBrush(C(70 + (i % 4) * 40, 255, 120 + (i % 3) * 40, 40))) g.FillEllipse(b, (float)px, (float)py, 1.5f + i % 3, 1.5f + i % 3);
            }
        }
    }
}
