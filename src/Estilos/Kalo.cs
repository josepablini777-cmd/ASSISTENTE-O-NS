// c00lgui (Estilo 'capo'): KALO (Library of Ruina), LA RECEPCIÓN DEL PULGAR II. Combate en dos actos: Boris y Katriel, luego Kalo.
// Choques de dados al hacer clic, una página de combate por cada app, libros que sueltan al caer, pantalla de VICTORY.
// (La intro "Transicion-Kalo" es a pantalla completa: fuera de este port. La pantalla VICTORY se pinta en la zona de escena.)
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
    [EstiloDe("capo")]
    public class Kalo : Estilo
    {
        const int TVictoria = 100, TrasCaer = 1500, TBanner = 2800, Lunge = 380;
        class Enemigo { public string Nombre, Rango, Sonido, Lista; public int HP, D0, D1; }
        static readonly Dictionary<string, Enemigo> En = new Dictionary<string, Enemigo>
        {
            ["B"] = new Enemigo { Nombre = "Boris", Rango = "Capo", HP = 90, D0 = 3, D1 = 7, Sonido = "golpe", Lista = "Boris" },
            ["K"] = new Enemigo { Nombre = "Katriel", Rango = "Capo", HP = 89, D0 = 2, D1 = 7, Sonido = "tajo", Lista = "Katriel" },
            ["C"] = new Enemigo { Nombre = "Kalo", Rango = "Sottocapo", HP = 94, D0 = 4, D1 = 9, Sonido = "disparo", Lista = "Kalo" },
        };
        class Estado
        {
            public int Acto = 1, Libros, Choques, Escena = 1;
            public Dictionary<string, int> HP = new Dictionary<string, int> { ["B"] = 90, ["K"] = 89, ["C"] = 94 };
            public Dictionary<string, int> Muere = new Dictionary<string, int>();
            public List<(float X, float Y, int T0)> Suelo = new List<(float, float, int)>();
            public string BannerTxt; public int BannerT0; public bool HayBanner;
            public string AtaqueId; public int AtaqueT0;
            public string PendQue; public int PendT;
            public string HudClave = "";
        }
        static Estado e;   // sobrevive mientras la skin esté activa (PS $script:kc)
        Bitmap bmpFondo; Image fondo;
        // pantalla VICTORY (1 = fin del Acto 1, 2 = fin de la recepción)
        int vTipo, vT0; Image vFondo;
        int kiT0; readonly HashSet<int> kiHechos = new HashSet<int>(); Image kiR1, kiR2, kiFondo, kiB, kiC, kiK;
        const int KiVineta = 3300, KiTrio = 6600, KiFin = 11200;

        public override void Entrar()
        {
            fondo = Img(K.S("FondoImg"));
            if (e == null) e = new Estado();
            Actores();
        }
        public override void Salir() { fondo?.Dispose(); fondo = null; bmpFondo?.Dispose(); bmpFondo = null; e = null; vT0 = 0; }

        // quién se ve: Acto 1 Boris y Katriel (si siguen en pie); Acto 2, Kalo
        void Actores()
        {
            foreach (var id in new[] { "B", "K", "C" })
            {
                if (!P.Actores.TryGetValue(id, out var a)) continue;
                bool ver = id == "C" ? e.Acto >= 2 && e.HP["C"] > 0 : e.Acto == 1 && e.HP[id] > 0;
                if (e.Muere.ContainsKey(id)) ver = true;
                a.Visible = ver;
                if (!e.Muere.ContainsKey(id)) a.Alfa = 1f;
            }
        }
        List<string> Vivos()
        {
            if (e.Acto >= 2) return e.HP["C"] > 0 ? new List<string> { "C" } : new List<string>();
            return new[] { "B", "K" }.Where(i => e.HP[i] > 0 && !e.Muere.ContainsKey(i)).ToList();
        }
        string Lista(string id, string que) => Azar(K.L(En[id].Lista + que));

        void Danar(string id, int dmg)
        {
            P.Actores.TryGetValue(id, out var a);
            if (e.Acto == 1) dmg = Math.Max(1, dmg - 1);
            e.HP[id] = Math.Max(0, e.HP[id] - dmg);
            if (a != null) { P.ActorGolpe(id); var r = a.Rect; P.NuevoFlotante(dmg.ToString(), r.X + r.Width / 2f - 10 + Rnd.Next(-16, 17), r.Y + 40 + Rnd.Next(0, 30), C(255, 236, 210), 22, "Palatino Linotype"); }
            Sonido("golpe");
            if (e.HP[id] <= 0) Cae(id); else if (Rnd.Next(100) < 40) Decir(Lista(id, "Golpe"));
        }
        // cae: suelta su libro; con los dos Capos caídos (o Kalo) llega la victoria
        void Cae(string id)
        {
            int ahora = Environment.TickCount; P.Actores.TryGetValue(id, out var a);
            e.Muere[id] = ahora; e.Libros++;
            e.BannerTxt = "Libro de " + En[id].Nombre + " obtenido"; e.BannerT0 = ahora; e.HayBanner = true;
            if (a != null) { var r = a.Rect; e.Suelo.Add((r.X + r.Width / 2f - 12, Math.Min(r.Y + r.Height - 14, 248), ahora)); }
            Sonido("libro");
            DecirFijo(Lista(id, "Cae"), "x");
            if (id == "C") { e.PendQue = "final"; e.PendT = ahora + TrasCaer + 600; }
            else if (Vivos().Count == 0) { e.PendQue = "acto1"; e.PendT = ahora + TrasCaer; }
        }
        public override void ClicActor(string id)
        {
            if (e == null || P.IntroActiva) return;
            if (!Vivos().Contains(id) || e.AtaqueId != null || e.PendQue != null) return;
            var en = En[id]; e.Escena++;
            int tuyo = Rnd.Next(2, 9), suyo = Rnd.Next(en.D0, en.D1 + 1);
            if (id == "C") { e.Choques++; if (e.Choques % 3 == 0) suyo++; }
            Sonido("dado");
            var r = P.Actores[id].Rect;
            P.NuevoFlotante(tuyo.ToString(), r.X - 6, r.Y + 96, C(120, 200, 255), 20, "Palatino Linotype");
            P.NuevoFlotante(suyo.ToString(), r.X + r.Width - 20, r.Y + 96, C(255, 110, 90), 18, "Palatino Linotype");
            if (tuyo > suyo) Danar(id, tuyo);
            else if (tuyo == suyo) { Sonido("choque"); P.NuevoFlotante("EMPATE", r.X + 20, r.Y + 60, C(240, 230, 200), 14, "Palatino Linotype"); }
            else
            {
                e.AtaqueId = id; e.AtaqueT0 = Environment.TickCount;
                Sonido(id == "K" && Rnd.Next(100) < 30 ? "disparo" : id == "C" && Rnd.Next(2) == 0 ? "baston" : en.Sonido);
                Decir(Lista(id, "Ataca"));
            }
            InvalidarEscena();
        }
        // cada app = una página de combate sin oposición
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (e == null) return;
            var vivos = Vivos();
            if (vivos.Count == 0 || e.PendQue != null || P.IntroActiva) { Decir(linea); return; }
            var id = vivos[Rnd.Next(vivos.Count)]; e.Escena++;
            int dmg = 5 + Rnd.Next(0, 8);
            P.NuevoFlotante("PÁGINA DE COMBATE", 430, 150, C(255, 214, 120), 12, "Palatino Linotype");
            Danar(id, dmg);
            if (e.HP[id] > 0 && Rnd.Next(100) < 50) Decir(linea);
            InvalidarEscena();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No dispone de {b.Nombre}. Se le abrirá la versión web. Con su permiso.");
        public override void NoEncontrada(BotonDef b) => Decir($"{b.Nombre} no se encuentra. Alguien no ha cumplido una orden. Katriel, averígüelo.");
        public override void Idle(int r)
        {
            if (e != null && (e.PendQue != null || e.AtaqueId != null)) return;
            if (e != null && e.Acto == 1 && r < 30) Decir(Azar(K.L(r < 15 ? "BorisAtaca" : "KatrielAtaca")));
            else Decir(Azar(K.Idle));
        }

        void EntraKalo()
        {
            e.Acto = 2; e.Muere.Remove("B"); e.Muere.Remove("K"); e.Choques = 0;
            Actores();
            if (P.Actores.TryGetValue("C", out var a)) a.Salto = 10;
            Sonido("baston"); DecirFijo(Azar(K.L("KaloEntra")), "x"); InvalidarEscena();
        }
        void Reiniciar()
        {
            e.Acto = 1; e.HP = new Dictionary<string, int> { ["B"] = 90, ["K"] = 89, ["C"] = 94 }; e.Muere.Clear(); e.Suelo.Clear(); e.Choques = 0; e.HayBanner = false;
            Actores();
            foreach (var id in new[] { "B", "K" }) if (P.Actores.TryGetValue(id, out var a)) a.Salto = 10;
            Sonido("baston"); DecirFijo(Azar(K.L("Reinicio")), "x"); InvalidarEscena();
        }
        // Kc-Victoria: pantalla completa; al acabar ejecuta 'despues' (PS $script:iDespues)
        void Victoria(int tipo, Action despues)
        {
            vTipo = tipo; vT0 = 0; vFondo = Img(K.S("FondoImg"));
            P.IRecursos.Clear(); if (vFondo != null) P.IRecursos.Add(vFondo);
            P.IDespues = despues;
            P.IntroOverlay(TVictoria, PintarVictoria, (ov, p) =>
            {
                if (p == 1) { vT0 = Environment.TickCount; Sonido("victoria"); }
                if (Environment.TickCount - vT0 > 4500 && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            }, null);
        }


        public override void Tick(int dt)
        {
            if (e == null) return;
            int ahora = Environment.TickCount; bool escena = false;
            // su ataque: se lanza hacia ti y vuelve
            if (e.AtaqueId != null)
            {
                double q = (ahora - e.AtaqueT0) / (double)Lunge; P.Actores.TryGetValue(e.AtaqueId, out var a);
                if (q >= 1) { if (a != null) a.OX = 0; e.AtaqueId = null; } else if (a != null) a.OX = (int)(-34 * Math.Sin(q * Math.PI));
                escena = true;
            }
            // los que caen se desvanecen
            foreach (var id in e.Muere.Keys.ToList())
            {
                P.Actores.TryGetValue(id, out var a); double q = (ahora - e.Muere[id]) / 700.0;
                if (q >= 1) { e.Muere.Remove(id); if (a != null) { a.Visible = false; a.Alfa = 1f; } }
                else if (a != null) a.Alfa = (float)Math.Max(0.0, 1 - q);
                escena = true;
            }
            if (e.HayBanner) { if (ahora - e.BannerT0 > TBanner) e.HayBanner = false; escena = true; }
            // pantallas de victoria
            if (e.PendQue != null && ahora >= e.PendT && !P.Transicion && !P.IntroActiva)
            {
                var que = e.PendQue; e.PendQue = null;
                if (que == "acto1") Victoria(1, EntraKalo); else Victoria(2, Reiniciar);
                return;
            }
            if (escena) InvalidarEscena();
            string clave = $"{e.HP["B"]}|{e.HP["K"]}|{e.HP["C"]}|{e.Acto}|{e.Libros}|{e.Escena}";
            if (clave != e.HudClave) { e.HudClave = clave; InvalidarHud(); }
        }

        public override float MargenBoton => 13;
        public override bool PintarBoton(Graphics g, Button b, bool hover) { Boton(g, b, hover, EnBarra(b)); return true; }

        // ---- dibujo ----
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // la sala de la recepción del Pulgar, desenfocada y oscurecida a la izquierda para los botones
            FondoCache(g, ref bmpFondo, W, H, gb => { Fondo(gb, W, H, fondo, 230, 185); PanelVino(gb, H); BarraVino(gb, W); }, fondo != null);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            if (e != null) Pintar(g);
            Limbus.Burbuja(g);
            P.PintarFlotantes(g);
        }

        // el libro (icono de la pantalla de Library of Ruina): un hexágono dorado con un libro abierto
        static void IconoLibro(Graphics g, float x, float y, float tam, int al)
        {
            float c = tam / 2; var pts = new PointF[6];
            for (int i = 0; i < 6; i++) { double an = Math.PI / 3 * i - Math.PI / 6; pts[i] = new PointF((float)(x + c + c * Math.Cos(an)), (float)(y + c + c * Math.Sin(an))); }
            using (var b = new SolidBrush(C((int)(al * 0.8), 30, 18, 8))) g.FillPolygon(b, pts);
            using (var p = new Pen(C(al, 240, 170, 70), Math.Max(1.2f, tam / 26))) g.DrawPolygon(p, pts);
            using (var pl = new Pen(C(al, 250, 200, 110), Math.Max(1f, tam / 34)))
            {
                g.DrawBezier(pl, x + c, y + tam * 0.32f, x + c - tam * 0.12f, y + tam * 0.26f, x + tam * 0.28f, y + tam * 0.28f, x + tam * 0.22f, y + tam * 0.32f);
                g.DrawBezier(pl, x + c, y + tam * 0.32f, x + c + tam * 0.12f, y + tam * 0.26f, x + tam * 0.72f, y + tam * 0.28f, x + tam * 0.78f, y + tam * 0.32f);
                foreach (int s in new[] { -1, 1 })
                {
                    g.DrawLine(pl, x + c + s * tam * 0.28f, y + tam * 0.32f, x + c + s * tam * 0.28f, y + tam * 0.66f);
                    g.DrawLine(pl, x + c + s * tam * 0.28f, y + tam * 0.66f, x + c, y + tam * 0.72f);
                }
                g.DrawLine(pl, x + c, y + tam * 0.32f, x + c, y + tam * 0.72f);
            }
        }
        // letras doradas con resplandor naranja (carteles de Library of Ruina); devuelve el ancho
        static float Neon(Graphics g, string txt, float tam, float cx, float y, int al)
        {
            using (var gp = new GraphicsPath())
            {
                gp.AddString(txt, Familia("Palatino Linotype"), 1, tam, new PointF(0, 0), StringFormat.GenericTypographic);
                var bb = gp.GetBounds();
                using (var mt = new Matrix()) { mt.Translate(cx - bb.Width / 2 - bb.X, y - bb.Y); gp.Transform(mt); }
                foreach (var p in new[] { (16, 26), (10, 46), (5, 90) })
                    using (var pn = new Pen(C((int)(p.Item2 * al / 255.0), 255, 140, 40), p.Item1) { LineJoin = LineJoin.Round }) g.DrawPath(pn, gp);
                bb = gp.GetBounds();
                using (var br = new LinearGradientBrush(bb, C(al, 255, 236, 190), C(al, 214, 140, 60), 90f)) g.FillPath(br, gp);
                using (var pn = new Pen(C(al, 110, 50, 14), 1.5f)) g.DrawPath(pn, gp);
                return bb.Width;
            }
        }
        // rizos a los lados de la gema turquesa y una línea con volutas debajo
        static void Adornos(Graphics g, float cx, float y, float ancho, int al, bool gema = true)
        {
            using (var pa = new Pen(C(al, 230, 160, 80), 1.6f))
            {
                foreach (int s in new[] { -1, 1 })
                {
                    g.DrawBezier(pa, cx + s * 16, y + 10, cx + s * 60, y - 8, cx + s * 90, y + 26, cx + s * 130, y + 8);
                    g.DrawBezier(pa, cx + s * 130, y + 8, cx + s * 150, y, cx + s * 170, y + 16, cx + s * (ancho / 2), y + 16);
                    g.DrawEllipse(pa, cx + s * 96 - 5, y + 4, 10, 10);
                }
                if (!gema) return;
                var gm = new[] { new PointF(cx, y - 14), new PointF(cx + 9, y + 4), new PointF(cx, y + 22), new PointF(cx - 9, y + 4) };
                E(g, C((int)(al * 0.3), 60, 230, 210), cx - 20, y - 14, 40, 40);
                using (var b = new SolidBrush(C(al, 70, 220, 200))) g.FillPolygon(b, gm);
                using (var p = new Pen(C(al, 200, 255, 245), 1)) g.DrawPolygon(p, gm);
            }
        }
        void PintarVictoria(Graphics g, int W, int H, int paso)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            int ms = vT0 > 0 ? Environment.TickCount - vT0 : 0; int al = (int)(255 * Math.Min(1.0, ms / 450.0));
            g.Clear(C(6, 4, 3));
            if (vTipo == 1)
            {
                if (vFondo != null) DibujarCubriendo(g, vFondo, W, H, 1.05f, 0.5f, 0.5f);
                R(g, C(170, 8, 4, 2), 0, 0, W, H);
            }
            else
            {
                // columnas de letras doradas que caen
                using (var fl = FntP("Palatino Linotype", 8, FontStyle.Bold))
                {
                    const string abc = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
                    for (int c = 0; c < 26; c++)
                    {
                        int x = c < 13 ? 14 + c * 15 : W - 14 - (c - 13) * 15 - 10;
                        for (int f = 0; f < 22; f++)
                        {
                            double yy = ((f * 15 + ms / (40.0 + (c % 5) * 9)) % (H + 20)) - 10;
                            string ch = abc[(c * 7 + f * 3 + ms / 300) % 26].ToString();
                            using (var b = new SolidBrush(C((int)((60 + ((c * 13 + f * 7) % 120)) * al / 255.0), 230, 190, 120))) g.DrawString(ch, fl, b, x, (float)yy);
                        }
                    }
                }
                // hojas de papel y lucecitas en las esquinas
                for (int i = 0; i < 16; i++)
                {
                    int esq = i % 4; float bx = esq % 2 == 1 ? W - 60 : 60, by = esq < 2 ? 30 : H - 30;
                    float px = bx + (float)Math.Sin(ms / 700.0 + i) * 50, py = by + (float)Math.Cos(ms / 900.0 + i * 1.7) * 26;
                    var st = g.Save(); g.TranslateTransform(px, py); g.RotateTransform((float)((ms / 12.0 + i * 40) % 360));
                    using (var b = new SolidBrush(C((int)(220 * al / 255.0), 250, 248, 240))) g.FillRectangle(b, -7, -4, 14, 8);
                    g.Restore(st);
                    using (var b = new SolidBrush(C((int)(180 * al / 255.0), 255, 210, 120))) g.FillEllipse(b, px + 20, py - 10, 5, 5);
                }
            }
            using (var pm = new Pen(C((int)(al * 0.7), 200, 150, 80), 1)) foreach (int yy in new[] { 8, 12, H - 12, H - 8 }) g.DrawLine(pm, 10, yy, W - 10, yy);
            float cy = vTipo == 1 ? H * 0.30f : H * 0.18f; float cx = W / 2f;
            float esc = 1f + 0.12f * (float)Math.Max(0.0, 1 - ms / 500.0);
            Adornos(g, cx, cy - 22, 340, al);
            Neon(g, "VICTORY", 58 * esc, cx, cy + 2, al);
            Adornos(g, cx, cy + 78, 300, (int)(al * 0.8), false);
            if (vTipo == 1)
            {
                const string txt = "El telón del Acto 1 cae sobre la Planta de Obras Generales";
                using (var fs = FntP("Palatino Linotype", 13, FontStyle.Regular))
                {
                    float tw = g.MeasureString(txt, fs).Width;
                    if (ms > 500) using (var b = new SolidBrush(C((int)(255 * Math.Min(1.0, (ms - 500) / 400.0)), 246, 240, 230))) g.DrawString(txt, fs, b, (W - tw) / 2, cy + 112);
                }
            }
            else
            {
                float sx = cx, sy = cy + 104;
                var es2 = new[] { new PointF(sx - 24, sy), new PointF(sx + 24, sy), new PointF(sx + 22, sy + 30), new PointF(sx, sy + 52), new PointF(sx - 22, sy + 30) };
                using (var b = new SolidBrush(C((int)(al * 0.85), 40, 20, 6))) g.FillPolygon(b, es2);
                using (var p = new Pen(C(al, 240, 170, 70), 2.5f)) g.DrawPolygon(p, es2);
                using (var p = new Pen(C(al, 220, 40, 30), 5)) g.DrawLine(p, sx - 18, sy + 34, sx + 16, sy + 8);
                const string txt = "Telón para la recepción de El Pulgar II";
                using (var fs = FntP("Palatino Linotype", 14, FontStyle.Regular))
                {
                    float tw = g.MeasureString(txt, fs).Width;
                    if (ms > 600)
                    {
                        int a2 = (int)(255 * Math.Min(1.0, (ms - 600) / 400.0));
                        using (var b = new SolidBrush(C((int)(a2 * 0.4), 40, 255, 240))) g.DrawString(txt, fs, b, (W - tw) / 2 + 1, sy + 63);
                        using (var b = new SolidBrush(C(a2, 60, 230, 230))) g.DrawString(txt, fs, b, (W - tw) / 2, sy + 62);
                    }
                }
            }
            if (ms > 4000) R(g, C((int)Math.Min(255, (ms - 4000) / 2.0), 0, 0, 0), 0, 0, W, H);
        }

        // ---- Transicion-Kalo: la recepción del Pulgar ----
        public override bool Intro(string msg)
        {
            kiR1 = Img(K.S("Recepcion1")); kiR2 = Img(K.S("Recepcion2")); kiFondo = Img(K.S("FondoImg"));
            kiB = Img("skins\\kalo\\boris_intro.png"); kiC = Img("skins\\kalo\\kalo_intro.png"); kiK = Img("skins\\kalo\\katriel_intro.png");
            P.IRecursos.Clear();
            foreach (var im in new[] { kiR1, kiR2, kiFondo, kiB, kiC, kiK }) if (im != null) P.IRecursos.Add(im);
            kiT0 = 0; kiHechos.Clear();
            P.IntroOverlay(400, PintarIntro, (ov, p) =>
            {
                if (p == 1) kiT0 = Environment.TickCount;
                int ms = Environment.TickCount - kiT0;
                foreach (var ev in new[] { (300, "baston"), (KiVineta, "libro"), (KiTrio, "golpe"), (KiTrio + 500, "tajo"), (KiTrio + 1100, "baston") })
                    if (ms >= ev.Item1 && kiHechos.Add(ev.Item1)) Sonido(ev.Item2);
                if (ms > KiFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= ov.Height / 5;
            }, msg);
            return true;
        }
        void PintarIntro(Graphics g, int W, int H, int paso)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            int ms = kiT0 > 0 ? Environment.TickCount - kiT0 : 0;
            g.Clear(C(8, 5, 3));
            if (ms < KiVineta)
            {
                // 1) la sala de la recepción, con zoom lento hacia Kalo
                double q = ms / (double)KiVineta;
                if (kiR1 != null) DibujarCubriendo(g, kiR1, W, H, (float)(1.15 + 0.25 * q), 0.55f, 0.45f);
                R(g, C(110, 10, 5, 2), 0, 0, W, H);
                int al = (int)(255 * Math.Min(1.0, Math.Max(0.0, (ms - 400) / 600.0)));
                if (al > 0)
                {
                    Adornos(g, W / 2f, H - 112, 380, al);
                    Neon(g, "LA RECEPCIÓN DEL PULGAR", 34, W / 2f, H - 88, al);
                    const string sub = "Star of the City  ·  Library of Ruina";
                    using (var fs = FntP("Palatino Linotype", 9, FontStyle.Italic))
                    using (var b = new SolidBrush(C(al, 236, 220, 190))) g.DrawString(sub, fs, b, (W - g.MeasureString(sub, fs).Width) / 2, H - 40);
                }
            }
            else if (ms < KiTrio)
            {
                // 2) la viñeta de la recepción II, con la regla de Kalo
                double q = (ms - KiVineta) / (double)(KiTrio - KiVineta);
                if (kiR2 != null) DibujarCubriendo(g, kiR2, W, H, 1.25f, (float)(0.2 + 0.6 * q), 0.45f);
                if (ms - KiVineta < 200) R(g, C((int)(255 * (1 - (ms - KiVineta) / 200.0)), 255, 255, 255), 0, 0, W, H);
                const string txt = "«Recuerde su sitio y respete nuestras reglas.»"; int n = Math.Min(txt.Length, (ms - KiVineta - 500) / 50);
                if (n > 0)
                {
                    R(g, C(170, 0, 0, 0), 0, H - 60, W, 60);
                    TextoColor(g, txt.Substring(0, n), "Palatino Linotype", 21, 30, H - 48, C(250, 236, 210), C(60, 30, 10), 4);
                }
            }
            else
            {
                // 3) los tres, uno a uno, con su nombre y su rango
                int q = ms - KiTrio;
                if (kiFondo != null) DibujarCubriendo(g, kiFondo, W, H, 1.1f, 0.5f, 0.5f);
                R(g, C(150, 12, 6, 4), 0, 0, W, H);
                var trio = new[] { (kiB, 0.2f, "BORIS", "Capo", 0), (kiK, 0.8f, "KATRIEL", "Capo", 500), (kiC, 0.5f, "KALO", "Sottocapo", 1100) };
                foreach (var t3 in trio)
                {
                    var img = t3.Item1; int ti = q - t3.Item5; if (img == null || ti < 0) continue;
                    double qs = Math.Min(1.0, ti / 500.0), es = 1 - Math.Pow(1 - qs, 3);
                    float alto = t3.Item3 == "KALO" ? H * 1.05f : H * 0.92f; float ancho = img.Width * alto / img.Height;
                    var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)es };
                    float x0 = W * t3.Item2 - ancho / 2, y0 = H - alto + (float)(1 - es) * 30;
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        g.DrawImage(img, new Rectangle((int)x0, (int)y0, (int)ancho, (int)alto), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                    }
                    if (ti > 250)
                    {
                        int al = (int)(255 * Math.Min(1.0, (ti - 250) / 300.0)); float cx = W * t3.Item2, ny = H - 70;
                        R(g, C((int)(al * 0.7), 0, 0, 0), cx - 80, ny - 4, 160, 44);
                        Neon(g, t3.Item3, 24, cx, ny, al);
                        using (var fr = FntP("Palatino Linotype", 8.5, FontStyle.Italic))
                        using (var b = new SolidBrush(C(al, 236, 210, 160))) g.DrawString(t3.Item4, fr, b, cx - g.MeasureString(t3.Item4, fr).Width / 2, ny + 24);
                    }
                }
                double qf = (ms - (KiFin - 500)) / 500.0;
                if (qf > 0) R(g, C((int)(255 * Math.Min(1.0, qf)), 0, 0, 0), 0, 0, W, H);
            }
            // motas doradas
            double tt = ms / 1000.0;
            for (int i = 0; i < 22; i++)
            {
                double px = (i * 137 + 40) % W + Math.Sin(tt + i) * 8, py = H - ((tt * (16 + (i % 7) * 4) + i * 61) % (H + 20));
                using (var b = new SolidBrush(C(60 + (i % 5) * 25, 255, 200, 120))) g.FillEllipse(b, (float)px, (float)py, 2 + i % 3, 2 + i % 3);
            }
        }

        void Pintar(Graphics g)
        {
            int ahora = Environment.TickCount; g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (var l in e.Suelo) IconoLibro(g, l.X, l.Y, 24, 230);
            // barras de vida encima de cada uno (estilo Library of Ruina)
            foreach (var id in Vivos())
            {
                if (!P.Actores.TryGetValue(id, out var a) || !a.Visible) continue;
                var en = En[id]; var r = a.Rect; float bx = r.X + r.Width / 2f - 50 + a.OX, by = Math.Max(58, r.Y - 10);
                R(g, C(200, 14, 8, 6), bx, by, 100, 16);
                T(g, en.Nombre + "  ·  " + en.Rango, "Palatino Linotype", 6.5, FontStyle.Bold, C(240, 210, 150), bx + 2, by - 1);
                double q = e.HP[id] / (double)en.HP;
                R(g, C(60, 20, 16), bx + 2, by + 10, 96, 4); R(g, C(220, 60, 40), bx + 2, by + 10, (float)(96 * q), 4);
                T(g, e.HP[id].ToString(), "Palatino Linotype", 6.5, FontStyle.Bold, Color.White, bx + 102, by + 4);
                if (e.Acto == 1) T(g, "PROT 1", "Palatino Linotype", 6, FontStyle.Bold, C(160, 200, 255), bx - 34, by + 3);
            }
            // "Libro de X obtenido"
            if (e.HayBanner)
            {
                double q = (ahora - e.BannerT0) / (double)TBanner; int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, Math.Min(q * 6, (1 - q) * 4))));
                if (al > 0)
                {
                    float bx = 408, by = 60;
                    Degradado(g, bx + 20, by + 10, 330, 30, C((int)(al * 0.9), 120, 70, 20), C(0, 60, 30, 10), 0);
                    using (var pl = new Pen(C(al, 240, 170, 70), 1)) { g.DrawLine(pl, bx + 20, by + 9, bx + 340, by + 9); g.DrawLine(pl, bx + 20, by + 41, bx + 340, by + 41); }
                    IconoLibro(g, bx, by - 2, 52, al);
                    T(g, e.BannerTxt, "Palatino Linotype", 12, FontStyle.Regular, C(al, 250, 226, 170), bx + 58, by + 13);
                }
            }
            // abajo: la recepción, el acto y los libros del Pulgar conseguidos
            if (g.IsVisible(new RectangleF(8, 264, 402, 54)))
            {
                var oro = C(236, 196, 116);
                T(g, "RECEPCIÓN  ·  EL PULGAR II", "Palatino Linotype", 7.5, FontStyle.Bold, oro, 14, 268);
                T(g, e.Acto >= 2 ? "ACTO 2  ·  Kalo, Sottocapo" : "ACTO 1  ·  Boris y Katriel", "Palatino Linotype", 8.5, FontStyle.Bold, C(250, 236, 200), 14, 282);
                T(g, "ESCENA " + e.Escena, "Palatino Linotype", 7, FontStyle.Bold, C(200, 170, 120), 14, 300);
                T(g, "LIBROS DEL PULGAR: " + e.Libros, "Palatino Linotype", 7.5, FontStyle.Bold, oro, 214, 268);
                for (int i = 0; i < Math.Min(8, e.Libros); i++) IconoLibro(g, 214 + i * 22, 283, 20, 230);
            }
        }
    }
}
