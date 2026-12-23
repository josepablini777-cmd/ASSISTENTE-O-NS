// c00lgui (Estilo 'tigre'): LEI HENG (Limbus Company), sus skills, sus fases y el Shin. Barra de vida de jefe, skills con monedas
// que cortan los botones, balas Tigermark, Overheat, fases al 80/60/40 % y caída con recarga.
// Intro "Transicion-LeiHeng" (con el vídeo PROELIUM FATALE de Compartido\Intros.cs) al final de la clase.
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
    [EstiloDe("tigre")]
    public class LeiHeng : Estilo
    {
        const int Max = 4239, BalasN = 6, BalasTiantui = 18, Contra = 30, CalorMs = 9000, CaidoMs = 7000, RecargaMs = 1400, MonedaMs = 260, CaraP = 55;
        class Sk { public string Nombre, Kanji, Icono, Lista; public int Monedas, Base, Moneda, Cortes, Balas; public bool Fuerte, Todo; }
        static readonly Dictionary<string, Sk> Skills = new Dictionary<string, Sk>
        {
            ["doble"] = new Sk { Nombre = "Double Slash - Blast", Kanji = "爆", Icono = "sk_doble", Monedas = 2, Base = 6, Moneda = 4, Lista = "Doble", Cortes = 1, Balas = 1 },
            ["triple"] = new Sk { Nombre = "Triple Slash - Blast", Kanji = "爆", Icono = "sk_triple", Monedas = 3, Base = 5, Moneda = 4, Lista = "Triple", Cortes = 1, Balas = 1 },
            ["blasting"] = new Sk { Nombre = "Blasting Shatterslash", Kanji = "爆碎斬", Icono = "sk_blasting", Monedas = 3, Base = 7, Moneda = 5, Lista = "Blasting", Cortes = 2, Balas = 1 },
            ["tangle"] = new Sk { Nombre = "Tanglecleaver", Kanji = "快刀亂麻", Icono = "sk_tangle", Monedas = 4, Base = 10, Moneda = 6, Lista = "Tangle", Cortes = 3, Balas = 2, Fuerte = true },
            ["flurry"] = new Sk { Nombre = "Savage Tigerslayer's Perfected Flurry of Blades", Kanji = "超絕猛虎殺擊亂斬", Icono = "sk_flurry", Monedas = 6, Base = 12, Moneda = 6, Lista = "Flurry", Cortes = 4, Balas = 3, Fuerte = true, Todo = true },
            ["recarga"] = new Sk { Nombre = "Reloading Tiantui Star's Blade", Kanji = "天退星刀", Icono = "sk_recarga", Monedas = 0, Lista = "Recarga" },
        };
        const float HojaX = 590, HojaY = 110, CentroX = 652, CentroY = 176;

        class Uso { public string Clave; public int T0, Hechas; public bool[] Caras = new bool[0]; public float[] Boton; }
        class Corte { public float X1, Y1, X2, Y2; public int T0; }
        class Explo { public float X, Y, R; public int T0; }
        class Estado
        {
            public int HP = Max, Fase, Balas = BalasN, MaxBalas = BalasN, Patron, SkillFin, Calor, Caido, Recarga, Fx, Limpiar;
            public Uso Skill, UltSkill; public List<Corte> Cortes = new List<Corte>(); public List<Explo> Explos = new List<Explo>(); public string HudClave = "";
        }
        static Estado e;
        Bitmap bmpFondo; Image fondo; readonly Dictionary<string, Image> iconos = new Dictionary<string, Image>();

        Image Icono(string n) { if (!iconos.ContainsKey(n)) iconos[n] = Img("skins\\leiheng\\" + n + ".png"); return iconos[n]; }
        public override void Entrar() { fondo = Img(K.S("FondoImg")); if (e == null) e = new Estado(); Actores(); }
        public override void Salir()
        {
            fondo?.Dispose(); fondo = null; bmpFondo?.Dispose(); bmpFondo = null;
            foreach (var im in iconos.Values) im?.Dispose(); iconos.Clear();
            e = null;
            foreach (var b in Botones()) b.Invalidate();
        }
        void Actores()
        {
            if (!P.Actores.TryGetValue("L", out var a) || e == null) return;
            string nueva = e.Fase >= 2 ? "herido" : "main"; a.Base = nueva;
            if (a.Hasta == 0 && a.Pose != nueva) { a.Pose = nueva; a.Frame = 0; a.Acc = 0; a.SeleccionarFrame(); }
        }
        void Flot(string t, float x, float y, Color c, float tam, string f = "Palatino Linotype") => P.NuevoFlotante(t, x, y, c, tam, f);

        string Siguiente()
        {
            if (e.Balas <= 0) return "recarga";
            e.Patron++;
            if (e.Fase >= 1 && e.Patron % 3 == 0) return e.Fase >= 3 ? "flurry" : "tangle";
            return new[] { "doble", "triple", "blasting" }[e.Patron % 3];
        }
        // lanza una skill: la carta, las monedas y los tajos (contra un botón o, si no hay, contra uno al azar)
        void Usar(string clave, Button boton)
        {
            var s = Skills[clave]; int ahora = Environment.TickCount;
            if (clave == "recarga")
            {
                e.Skill = new Uso { Clave = clave, T0 = ahora }; e.Recarga = ahora + RecargaMs;
                Sonido("recarga"); DecirFijo(Azar(K.L("Recarga")), "x"); return;
            }
            if (boton == null) { var bs = Botones(); if (bs.Count > 0) boton = bs[Rnd.Next(bs.Count)]; }
            int prob = CaraP + (e.Fase >= 3 ? 20 : e.Fase >= 2 ? 10 : 0);
            var caras = new bool[s.Monedas]; for (int i = 0; i < caras.Length; i++) caras[i] = Rnd.Next(100) < prob;
            e.Skill = new Uso { Clave = clave, T0 = ahora, Caras = caras, Boton = boton != null ? RectBoton(boton) : null };
            e.Balas = Math.Max(0, e.Balas - s.Balas);
            DecirFijo(Azar(K.L(s.Lista)), "x");
            if (P.Actores.TryGetValue("L", out var a)) a.Salto = 10;
        }
        // un tajo con explosión sobre un rectángulo (botón) o por todo el panel
        void Tajo(float[] r, bool todo)
        {
            int ahora = Environment.TickCount;
            if (todo || r == null) r = new float[] { 14 + Rnd.Next(0, 300), 64 + Rnd.Next(0, 170), 90, 40 };
            float cx = r[0] + r[2] / 2, cy = r[1] + r[3] / 2; double an = (Rnd.NextDouble() - 0.5) * 1.6; int lg = 60 + Rnd.Next(0, 50);
            e.Cortes.Add(new Corte { X1 = (float)(cx - Math.Cos(an) * lg), Y1 = (float)(cy - Math.Sin(an) * lg), X2 = (float)(cx + Math.Cos(an) * lg), Y2 = (float)(cy + Math.Sin(an) * lg), T0 = ahora });
            e.Explos.Add(new Explo { X = cx + Rnd.Next(-20, 21), Y = cy + Rnd.Next(-8, 9), T0 = ahora + 90, R = 16 + Rnd.Next(0, 12) });
        }
        void Fases()
        {
            double p = e.HP / (double)Max;
            if (e.Fase < 1 && p <= 0.8) { e.Fase = 1; Flot("FUERZA INTERIOR", 520, 92, C(255, 200, 90), 15); DecirFijo(Azar(K.L("Fase1")), "x"); }
            if (e.Fase < 2 && p <= 0.6)
            {
                e.Fase = 2; e.MaxBalas = BalasTiantui; e.Balas = e.MaxBalas; Actores();
                Sonido("recarga"); Flot("天退星 TIANTUI STAR", 500, 92, C(255, 210, 110), 17, "Yu Gothic"); DecirFijo(Azar(K.L("Tiantui")), "x");
            }
            if (e.Fase < 3 && p <= 0.4) { e.Fase = 3; e.Fx = 24; Sonido("shin"); Flot("心  SHIN", 560, 70, C(255, 80, 60), 26, "Yu Gothic"); DecirFijo(Azar(K.L("Shin")), "x"); }
        }
        public override void ClicActor(string id)
        {
            if (e == null || id != "L" || e.Caido > 0) return;
            int ahora = Environment.TickCount;
            int dmg = 60 + Rnd.Next(0, 101); if (e.Calor > 0) dmg = (int)(dmg * 1.5);
            e.HP = Math.Max(0, e.HP - dmg);
            P.ActorGolpe("L"); Sonido("golpe");
            Flot(dmg.ToString(), 600 + Rnd.Next(-34, 35), 80 + Rnd.Next(0, 50), e.Calor > 0 ? C(255, 140, 60) : C(255, 236, 210), 20);
            if (e.HP <= 0)
            {
                e.Caido = ahora + CaidoMs; e.Skill = null; e.Calor = 0;
                Sonido("caido"); Flot("DERROTADO", 560, 70, C(255, 220, 120), 22);
                if (P.Actores.TryGetValue("L", out var a)) { a.OY = 16; a.Alfa = 0.7f; }
                DecirFijo(Azar(K.L("Caido")), "x"); InvalidarEscena(); return;
            }
            Fases();
            // a veces te devuelve el golpe con una skill
            if (e.Skill == null && e.Calor == 0 && Rnd.Next(100) < Contra) { Usar(Siguiente(), null); Flot("CONTRAATAQUE", 430, 150, C(255, 120, 60), 13); }
            else if (Rnd.Next(100) < 45) Decir(Azar(K.L("Golpe")));
            InvalidarEscena();
        }
        // cada app: lanza su siguiente skill contra ese botón
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (e == null) return;
            if (e.Caido > 0 || e.Skill != null) { Decir(linea); return; }
            if (e.Calor > 0) { Decir(Azar(K.L("CalorApp"))); return; }
            Button boton = null;
            if (b != null) boton = Botones().FirstOrDefault(x => ((BotonDef)x.Tag).Nombre == b.Nombre);
            Usar(Siguiente(), boton);
            InvalidarEscena();
        }
        public override void AbreWeb(BotonDef b) => Decir($"¿No tienes {b.Nombre}? Ea, pues la web. Pa' algo está.");
        public override void NoEncontrada(BotonDef b) => Decir($"¿{b.Nombre}? Aquí no hay na' de eso, chaval.");
        public override void Idle(int r)
        {
            if (e != null && (e.Caido > 0 || e.Skill != null)) return;
            if (e != null && e.Calor > 0) Decir(Azar(K.L("Calor"))); else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            if (e == null) return;
            int ahora = Environment.TickCount; bool escena = false, botones = false;
            P.Actores.TryGetValue("L", out var a);
            if (e.Skill != null)
            {
                var sk = e.Skill; var s = Skills[sk.Clave]; int q = ahora - sk.T0;
                if (sk.Clave == "recarga")
                {
                    if (ahora >= e.Recarga) { e.Balas = e.MaxBalas; e.Skill = null; e.SkillFin = ahora; Flot("+" + e.MaxBalas + " BALAS", 470, 120, C(255, 210, 110), 14); }
                }
                else
                {
                    while (sk.Hechas < s.Monedas && q >= 450 + sk.Hechas * MonedaMs)
                    {
                        bool cara = sk.Caras[sk.Hechas]; sk.Hechas++;
                        Sonido("moneda");
                        if (cara)
                        {
                            Sonido(sk.Hechas % 2 != 0 ? "tajo" : "explosion");
                            for (int i = 0; i < s.Cortes; i++) Tajo(sk.Boton, s.Todo);
                        }
                    }
                    if (sk.Hechas >= s.Monedas && q >= 450 + s.Monedas * MonedaMs + 500)
                    {
                        e.Skill = null; e.SkillFin = ahora;
                        if (!sk.Caras.Any(x => x)) Decir(Azar(K.L("Fallo")));
                        if (s.Fuerte) { e.Calor = ahora + CalorMs; Sonido("calor"); Flot("SOBRECALENTADO", 520, 96, C(255, 120, 60), 15); DecirFijo(Azar(K.L("Calor")), "x"); }
                    }
                }
                escena = true;
            }
            if (e.SkillFin > 0) { if (ahora - e.SkillFin > 1300) e.SkillFin = 0; escena = true; }
            e.Cortes.RemoveAll(c => ahora - c.T0 > 500); e.Explos.RemoveAll(x => ahora - x.T0 > 800);
            if (e.Cortes.Count > 0 || e.Explos.Count > 0) { escena = true; botones = true; e.Limpiar = 3; }
            else if (e.Limpiar > 0) { e.Limpiar--; botones = true; }
            if (e.Calor > 0) { if (ahora >= e.Calor) e.Calor = 0; escena = true; }
            // derrotado: recarga y vuelve con la vida llena
            if (e.Caido > 0 && ahora >= e.Caido)
            {
                e.Caido = 0; e.HP = Max; e.Fase = 0; e.MaxBalas = BalasN; e.Balas = e.MaxBalas; e.Patron = 0;
                if (a != null) { a.OY = 0; a.Alfa = 1f; a.Salto = 12; }
                Actores(); Sonido("recarga"); DecirFijo(Azar(K.L("Vuelve")), "x"); escena = true;
            }
            if (e.Fx > 0) { e.Fx--; escena = true; }
            if (e.Fase >= 2 && !App.Aj.Epilepsia) escena = true;
            if (escena) InvalidarEscena();
            if (botones) foreach (var b in Botones()) b.Invalidate();
            string clave = $"{e.HP}|{e.Fase}|{e.Balas}|{e.Calor > 0}|{e.Caido > 0}";
            if (clave != e.HudClave) { e.HudClave = clave; InvalidarHud(); }
        }

        // ---- dibujo ----
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // la explanada del Templo de Tiekan (CG del Canto VIII), oscurecida a la izquierda para los botones
            FondoCache(g, ref bmpFondo, W, H, gb => { Fondo(gb, W, H, fondo, 230, 185); PanelVino(gb, H); BarraVino(gb, W); }, fondo != null);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            if (e != null) Pintar(g);
            Limbus.Burbuja(g);
            P.PintarFlotantes(g);
        }
        // tajos y explosiones sobre los botones
        public override float MargenBoton => 13;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            Boton(g, b, hover, EnBarra(b));
            if (e == null || EnBarra(b) || !(b.Tag is BotonDef) || b.Parent != P.Grid || e.Cortes.Count + e.Explos.Count == 0) return true;
            float Z = App.K; var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(Z, Z); g.TranslateTransform(-(P.Grid.Left + b.Left) / Z, -(P.Grid.Top + b.Top) / Z);
            Efectos(g); g.Restore(st);
            return true;
        }
        void Efectos(Graphics g)
        {
            int ahora = Environment.TickCount;
            foreach (var c in e.Cortes)
            {
                double q = (ahora - c.T0) / 500.0; if (q < 0 || q > 1) continue;
                double la = Math.Min(1.0, q * 5); int al = (int)(255 * (1 - q));
                float x2 = (float)(c.X1 + (c.X2 - c.X1) * la), y2 = (float)(c.Y1 + (c.Y2 - c.Y1) * la);
                using (var p1 = new Pen(C(al, 230, 40, 30), (float)(9 * (1 - q) + 2)) { StartCap = LineCap.Triangle, EndCap = LineCap.Triangle })
                using (var p2 = new Pen(C(al, 255, 246, 220), (float)(2.5 * (1 - q) + 0.8)))
                { g.DrawLine(p1, c.X1, c.Y1, x2, y2); g.DrawLine(p2, c.X1, c.Y1, x2, y2); }
            }
            foreach (var x in e.Explos)
            {
                double q = (ahora - x.T0) / 800.0; if (q < 0 || q > 1) continue;
                float r = (float)(x.R * (0.5 + 1.2 * Math.Sqrt(q))); int al = (int)(230 * (1 - q));
                if (q < 0.35) E(g, C(al, 255, 200, 80), x.X - r, x.Y - r, 2 * r, 2 * r);
                E(g, C((int)(al * 0.7), 255, 90, 30), x.X - r * 0.8f, x.Y - r * 0.8f, 1.6f * r, 1.6f * r);
                E(g, C((int)(al * 0.5), 60, 50, 50), (float)(x.X - r * 0.6 + 6 * q), (float)(x.Y - r * 0.9 - 14 * q), 1.2f * r, 1.2f * r);
                if (q < 0.3) TextoContorno(g, "爆", "Yu Gothic", 18, x.X - 9, x.Y - 13, C(255, 240, 200), 3, (int)(255 * (1 - q / 0.3)));
            }
        }
        void Pintar(Graphics g)
        {
            int ahora = Environment.TickCount; bool seguro = App.Aj.Epilepsia; P.Actores.TryGetValue("L", out var a);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float ox = a != null ? a.OX : 0, oy = a != null ? a.OY : 0, cx = CentroX + ox, cy = CentroY + oy;
            // Estrella Tiantui: chispas doradas que suben
            if (e.Fase >= 2 && e.Caido == 0)
                for (int i = 0; i < 14; i++)
                {
                    double u = ((ahora / 1600.0) + i * 0.137) % 1.0;
                    E(g, C(200, 255, 210, 110), (float)(cx - 70 + ((i * 47) % 140) + 5 * Math.Sin(ahora / 300.0 + i)), (float)(cy + 120 - 220 * u), 2.5f, 2.5f);
                }
            // SHIN: aura roja y anillo de Mang girando
            if (e.Fase >= 3 && e.Caido == 0)
            {
                double lat = seguro ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 300.0);
                E(g, C((int)(30 + 25 * lat), 220, 30, 20), cx - 110, cy - 140, 220, 290);
                double ang = seguro ? 0.0 : (ahora / 18.0) % 360;
                using (var pa = new Pen(C(210, 255, 200, 90), 3) { DashStyle = DashStyle.Dash })
                {
                    var st = g.Save(); g.TranslateTransform(cx, cy - 40); g.RotateTransform((float)ang);
                    g.DrawEllipse(pa, -95, -26, 190, 52); g.Restore(st);
                }
                TextoContorno(g, "望", "Yu Gothic", 16, cx + 84, cy - 70, C(255, 214, 120), 3);
                if (e.Fx > 0)
                {
                    double q = 1 - e.Fx / 24.0; float tam = (float)(60 + 140 * q); int al = (int)(220 * (1 - q));
                    TextoContorno(g, "心", "Yu Gothic", tam, cx - tam / 2, (float)(cy - tam * 0.75), C(255, 80, 50), 6, al);
                }
            }
            // espada sobrecalentada: humo
            if (e.Calor > 0)
                for (int i = 0; i < 6; i++)
                {
                    double u = ((ahora / 1400.0) + i / 6.0) % 1.0; float r = (float)(6 + 14 * u);
                    E(g, C((int)(120 * (1 - u)), 90, 86, 86), (float)(HojaX + ox - r + 8 * Math.Sin(u * 6 + i)), (float)(HojaY + oy - 40 * u - r), 2 * r, 2 * r);
                }
            Efectos(g);
            // la carta de la skill
            var sk = e.Skill;
            if (sk != null || e.SkillFin > 0)
            {
                if (sk == null) sk = e.UltSkill; else e.UltSkill = sk;
                if (sk != null)
                {
                    var s = Skills[sk.Clave]; double q = Math.Min(1.0, (ahora - sk.T0) / 250.0);
                    int al = e.Skill != null ? 255 : (int)(255 * Math.Max(0.0, 1 - (ahora - e.SkillFin) / 1300.0));
                    float bx = (float)(410 + (1 - q) * 40), by = 58;
                    R(g, C((int)(al * 0.86), 18, 6, 8), bx, by, 340, 60);
                    using (var p = new Pen(C(al, 214, 176, 100), 1.2f)) g.DrawRectangle(p, bx, by, 340, 60);
                    R(g, C(al, 170, 30, 36), bx, by, 4, 60);
                    var ico = Icono(s.Icono);
                    if (ico != null) DibujarAlfa(g, ico, new Rectangle((int)(bx + 9), (int)(by + 5), 44, 44), al / 255f);
                    T(g, s.Nombre, "Palatino Linotype", s.Nombre.Length > 30 ? 7 : 9, FontStyle.Bold, C(al, 246, 230, 200), bx + 60, by + 6);
                    T(g, s.Kanji, "Yu Gothic", 10, FontStyle.Bold, C(al, 230, 80, 60), bx + 60, by + 26);
                    for (int i = 0; i < s.Monedas; i++)
                    {
                        float mx = bx + 330 - (s.Monedas - i) * 19, my = by + 26;
                        var col = i >= sk.Hechas ? C((int)(al * 0.5), 120, 110, 100) : sk.Caras[i] ? C(al, 240, 196, 80) : C(al, 90, 86, 86);
                        E(g, col, mx, my, 15, 15);
                        using (var p = new Pen(C(al, 40, 20, 10), 1.2f)) g.DrawEllipse(p, mx, my, 15, 15);
                    }
                    if (sk.Clave != "recarga" && sk.Hechas > 0)
                    {
                        int pot = s.Base + s.Moneda * sk.Caras.Take(sk.Hechas).Count(x => x);
                        T(g, "POTENCIA " + pot, "Palatino Linotype", 7, FontStyle.Bold, C(al, 255, 200, 110), bx + 220, by + 46);
                    }
                }
            }
            // abajo: barra de vida de jefe con las marcas de fase y las balas Tigermark
            if (g.IsVisible(new RectangleF(8, 264, 402, 54)))
            {
                var oro = C(236, 196, 116);
                T(g, "LEI HENG  ·  CAPO IIII DEL PULGAR", "Palatino Linotype", 7.5, FontStyle.Bold, oro, 14, 268);
                string estado = e.Caido > 0 ? "DERROTADO" : e.Calor > 0 ? "SOBRECALENTADO" : e.Fase >= 3 ? "心 SHIN" : e.Fase >= 2 ? "天退星 TIANTUI" : e.Fase >= 1 ? "FUERZA INTERIOR" : "";
                if (estado != "") using (var fe = FntP("Yu Gothic", 7.5, FontStyle.Bold)) using (var b = new SolidBrush(C(255, 110, 80))) g.DrawString(estado, fe, b, 396 - g.MeasureString(estado, fe).Width, 267);
                int bx = 14, by = 284, bw = 382;
                R(g, C(24, 8, 10), bx, by, bw, 11);
                double q = e.HP / (double)Max;
                using (var br = new LinearGradientBrush(new Rectangle(bx, by, bw, 11), C(120, 10, 16), C(230, 50, 40), 0f))
                    if (q > 0) g.FillRectangle(br, bx + 1, by + 1, (float)((bw - 2) * q), 9);
                foreach (var m in new[] { 0.8, 0.6, 0.4 }) R(g, C(255, 220, 140), (float)(bx + bw * m), by - 2, 1.5f, 15);
                using (var p = new Pen(oro, 1.2f)) g.DrawRectangle(p, bx, by, bw, 11);
                T(g, e.HP + " / " + Max, "Palatino Linotype", 6.5, FontStyle.Bold, Color.White, bx + 4, by - 1);
                T(g, "BALAS TIGERMARK", "Palatino Linotype", 7, FontStyle.Bold, C(255, 170, 70), 14, 300);
                int paso = e.MaxBalas > 6 ? 13 : 18;
                for (int i = 0; i < e.MaxBalas; i++) R(g, i < e.Balas ? C(240, 180, 70) : C(90, 160, 120, 70), 126 + i * paso, 303, paso - 5, 8);
            }
        }

        // ---- Transicion-LeiHeng: el Templo de Tiekan, PROELIUM FATALE y su ficha de jefe ----
        const int LiCerca = 2900, LiVideo = 5700, LiFicha = 9700, LiFrase = 11400, LiFin = 13800;
        static readonly string[] LiRasgos = { "El Pulgar · Capo IIII", "Los Diez Filos del Este", "Estrella Tiantui (天退星)", "Shin (心) · un anillo de Mang (望)" };
        class LiLibera : IDisposable { public void Dispose() => Intros.ProeliumSoltar(); }
        int liT0; readonly HashSet<int> liHechos = new HashSet<int>(); Image liLejos, liCerca, liSprite;
        public override bool Intro(string msg)
        {
            liLejos = Img(K.S("IntroLejos")); liCerca = Img(K.S("IntroCerca")); liSprite = Img(K.S("IntroImg"));
            P.IRecursos.Clear();
            foreach (var im in new[] { liLejos, liCerca, liSprite }) if (im != null) P.IRecursos.Add(im);
            P.IRecursos.Add(new LiLibera());
            liT0 = 0; liHechos.Clear();
            P.IntroOverlay(460, PintarIntro, (ov, p) =>
            {
                if (p == 1) liT0 = Environment.TickCount;
                int ms = Environment.TickCount - liT0;
                foreach (var ev in new[] { (LiCerca, "tajo"), (LiVideo, "pf"), (LiFicha, "recarga"), (LiFin - 600, "explosion") })
                    if (ms >= ev.Item1 && liHechos.Add(ev.Item1)) Sonido(ev.Item2);
                if (ms > LiFin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) { Intros.ProeliumSoltar(); ov.Top -= ov.Height / 5; }
            }, msg);
            return true;
        }
        void PintarIntro(Graphics g, int W, int H, int paso)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            int ms = liT0 > 0 ? Environment.TickCount - liT0 : 0;
            g.Clear(C(6, 4, 4));
            if (ms < LiCerca)
            {
                double q = ms / (double)LiCerca;
                if (liLejos != null) DibujarCubriendo(g, liLejos, W, H, (float)(1.0 + 0.9 * q * q), 0.5f, 0.62f);
                Degradado(g, 0, 0, W, 60, C(160, 0, 0, 0), C(0, 0, 0, 0), 90);
                int al = (int)(255 * Math.Min(1.0, Math.Max(0.0, (ms - 500) / 600.0)));
                if (al > 0) using (var f = FntP("Palatino Linotype", 9, FontStyle.Bold)) using (var b = new SolidBrush(C(al, 236, 220, 190))) g.DrawString("HONGYUAN  ·  ANTE EL TEMPLO DE TIEKAN", f, b, 18, 14);
            }
            else if (ms < LiVideo)
            {
                double q = (ms - LiCerca) / (double)(LiVideo - LiCerca);
                if (liCerca != null) DibujarCubriendo(g, liCerca, W, H, (float)(1.08 + 0.08 * q), 0.5f, 0.42f);
                if (ms - LiCerca < 220) R(g, C((int)(255 * (1 - (ms - LiCerca) / 220.0)), 255, 255, 255), 0, 0, W, H);
                const string txt = "«Venga, chavales... ¿bailamos?»"; int n = Math.Min(txt.Length, (ms - LiCerca - 600) / 55);
                if (n > 0)
                {
                    R(g, C(160, 0, 0, 0), 0, H - 60, W, 60);
                    TextoColor(g, txt.Substring(0, n), "Palatino Linotype", 22, 30, H - 48, C(246, 232, 210), C(70, 8, 12), 4);
                }
                if (ms > LiVideo - 300) R(g, C((int)Math.Min(255, 255 * (ms - LiVideo + 300) / 300.0), 0, 0, 0), 0, 0, W, H);
            }
            else if (ms < LiFicha) Intros.ProeliumPintar(g, W, H, ms - LiVideo);
            else
            {
                int q = ms - LiFicha;
                if (liCerca != null) DibujarCubriendo(g, liCerca, W, H, 1.25f + q / 30000f, 0.5f, 0.3f);
                R(g, C(190, 14, 4, 6), 0, 0, W, H);
                using (var franja = new SolidBrush(C(120, 150, 16, 24)))
                    foreach (int fx in new[] { -60, 110, 300 })
                    {
                        float x0 = fx + q / 25f;
                        g.FillPolygon(franja, new[] { new PointF(x0 + 120, 0), new PointF(x0 + 150, 0), new PointF(x0 + 30, H), new PointF(x0, H) });
                    }
                Degradado(g, 0, 0, W * 0.6f, H, C(200, 10, 2, 4), C(0, 10, 2, 4), 0);
                if (liSprite != null)
                {
                    double qs = Math.Min(1.0, q / 600.0), es = 1 - Math.Pow(1 - qs, 3);
                    float nh = H * 1.12f, nw = liSprite.Width * nh / liSprite.Height;
                    g.DrawImage(liSprite, (float)(W * 0.74 - nw / 2 + (1 - es) * W * 0.5), (float)(H - nh * 0.96 + Math.Sin(q / 500.0) * 2), nw, nh);
                }
                if (q >= 250)
                {
                    double qn = Math.Min(1.0, (q - 250) / 450.0), en = 1 - Math.Pow(1 - qn, 3); float dx = (float)((1 - en) * 340);
                    using (var f = FntP("Palatino Linotype", 10, FontStyle.Bold)) using (var b = new SolidBrush(C(214, 176, 100))) g.DrawString("THE THUMB  ·  CAPO IIII", f, b, 34 - dx, 44);
                    TextoColor(g, "LEI HENG", "Palatino Linotype", 60, 30 - dx, 60, C(242, 218, 160), C(90, 8, 12), 9);
                    using (var f = FntP("Yu Gothic", 9.5, FontStyle.Bold)) using (var b = new SolidBrush(C(236, 90, 70))) g.DrawString("雷橫  ·  揷翅虎, el Tigre Alado", f, b, 36 - dx, 134);
                }
                for (int i = 0; i < LiRasgos.Length; i++)
                {
                    int ti = q - 800 - i * 170; if (ti < 0) continue;
                    int al = (int)(255 * Math.Min(1.0, ti / 250.0)); float rx = 36 - (float)(1 - Math.Min(1.0, ti / 250.0)) * 30;
                    using (var f = FntP("Yu Gothic", 8.5, FontStyle.Bold)) using (var b = new SolidBrush(C(al, 240, 226, 200))) g.DrawString("◆  " + LiRasgos[i], f, b, rx, 162 + i * 20);
                }
                if (ms >= LiFrase)
                {
                    const string txt = "«Antes de abrir la boquita, pensad bien si estáis a mi altura, ¿me explico?»";
                    int n = Math.Min(txt.Length, (ms - LiFrase) / 34);
                    R(g, C(190, 0, 0, 0), 0, H - 44, W, 44); R(g, C(170, 30, 36), 0, H - 44, 5, 44);
                    using (var f = FntP("Segoe UI", 11, FontStyle.Bold)) using (var b = new SolidBrush(C(246, 232, 210))) g.DrawString(txt.Substring(0, n), f, b, 16, H - 34);
                }
                double qf = (ms - (LiFin - 600)) / 600.0;
                if (qf > 0 && qf < 1)
                {
                    int alt = (int)(255 * (1 - qf)); double la = Math.Min(1.0, qf * 3);
                    using (var p1 = new Pen(C(alt, 230, 40, 30), 14)) using (var p2 = new Pen(C(alt, 255, 250, 230), 3))
                        foreach (var pp in new[] { p1, p2 }) g.DrawLine(pp, 0, H * 0.85f, (float)(W * la), (float)(H * 0.85 - H * 0.7 * la));
                }
            }
            // pétalos de cerezo (menos durante el vídeo)
            if (ms < LiVideo || ms >= LiFicha)
            {
                double tt = ms / 1000.0;
                using (var b = new SolidBrush(C(190, 246, 200, 210)))
                    for (int i = 0; i < 20; i++)
                    {
                        double px = (i * 149 + 20) % W + Math.Sin(tt * 1.1 + i) * 18, py = ((tt * (30 + (i % 5) * 8) + i * 47) % (H + 20)) - 10;
                        g.FillEllipse(b, (float)px, (float)py, 4, 2.5f);
                    }
            }
        }
    }
}
