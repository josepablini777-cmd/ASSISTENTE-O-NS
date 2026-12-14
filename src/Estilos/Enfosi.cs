// c00lgui (Estilo 'enfosi'): ENFOSI, defiende la estatua. Llegan Glaggles a la estatua; algunos son Enphosians disfrazados con un fallo.
// Clic en el falso lo descubre; clic en un inocente es strike (3 = Ojo de Enphoso). Oleadas, jefes, rangos y GAME OVER.
// (La intro "Transicion-Enfosi" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("enfosi")]
    public class Enfosi : Estilo
    {
        class Glag { public string Tipo, Estado; public int Falso, Vida, Atq, Baile; public float X; public bool Jefe; }
        class Cart { public string Img; public int T, Max; }

        // estado de la partida
        int ola = 1, enOla, porOla = 4, strikes, puntos, bintar, hp = 5000, hpMax = 5000, errores;
        int ojo, cola, auto, rojo, negro; float nx, ny;
        bool sobber; Glag w; Cart cartel; string siguiente; string bannerImg; int bannerT;
        readonly Dictionary<string, Image> imgs = new Dictionary<string, Image>();
        Image logo; int acc;

        static Dictionary<string, object> Tab(string n) => D.Dic(App.DatosExtra[n]);
        static string TS(string tabla, string clave) => D.Str(Tab(tabla)[clave]);
        static string[] Tipos => Array.ConvertAll(D.Arr(App.DatosExtra["EnfosiTipos"]), x => D.Str(x));
        static int HPMax(int o) => o >= 7 ? 10000 : o >= 4 ? 7500 : 5000;

        Image EImg(string n)
        {
            if (!imgs.TryGetValue(n, out var im)) { im = Img(@"skins\enfosi\" + n); imgs[n] = im; }
            return im;
        }

        void Reset(int keepBintar = 0)
        {
            ola = 1; enOla = 0; porOla = 4; strikes = 0; puntos = 0; bintar = keepBintar; hp = 5000; hpMax = 5000; errores = 0;
            ojo = 0; sobber = false; w = null; cola = 0; auto = 0; bannerImg = null; bannerT = 0; cartel = null; siguiente = null; rojo = 0; negro = 0; nx = ny = 0;
            if (P.Actores.TryGetValue("W", out var a)) a.Visible = false;
        }

        public override void Entrar()
        {
            Reset();
            logo = Img(K.S("Logo"));
        }
        public override void Salir()
        {
            foreach (var im in imgs.Values) if (im != null) im.Dispose();
            imgs.Clear();
            if (logo != null) { logo.Dispose(); logo = null; }
            Sacudidor.Parar();
        }

        void PoseW(string pose)
        {
            if (!P.Actores.TryGetValue("W", out var a) || !a.Imgs.ContainsKey(pose) || a.Imgs[pose] == null) return;
            a.Pose = pose; a.Base = pose; a.Hasta = 0; a.Frame = 0; a.Acc = 0; a.SeleccionarFrame();
        }
        void Cartel(string img, int ticks, string sig) { cartel = new Cart { Img = img, T = ticks, Max = ticks }; siguiente = sig; }

        // un Glaggle nuevo empieza a caminar hacia la estatua
        void Llega()
        {
            if (w != null || bannerImg != null || cartel != null) return;
            if (!P.Actores.TryGetValue("W", out var a)) return;
            auto = 0;
            var tipos = Tipos;
            string tipo = enOla == 0 ? tipos[ola - 1] : tipos[Rnd.Next(0, ola)];
            int falso = Rnd.NextDouble() < 0.45 ? Rnd.Next(1, 5) : 0;
            w = new Glag { Tipo = tipo, Falso = falso, Estado = "anda", X = 700f, Vida = D.Int(Tab("EnfosiVida")[tipo]) };
            enOla++;
            PoseW(falso > 0 ? tipo + falso : tipo);
            a.Rect = new Rectangle(700, 148, 74, 120); a.Visible = true; a.Alfa = 1f; a.Baila = false; a.OY = 0;
            Decir(TS("EnfosiTexto", tipo));
            P.InvalidarEscena();
        }
        void Jefe()
        {
            if (!P.Actores.TryGetValue("W", out var a)) return;
            var j = D.Arr(Tab("EnfosiJefes")[ola.ToString()]);
            w = new Glag { Tipo = D.Str(j[0]), Estado = "revelado", X = 680f, Vida = D.Int(j[2]), Jefe = true };
            PoseW(w.Tipo);
            a.Rect = new Rectangle(680, 118, 100, 150); a.Visible = true; a.Alfa = 1f; a.Baila = false;
            Sonido("alarma"); Sacudidor.Sacudir(8);
            DecirFijo(D.Str(j[3]));
        }

        public override void ClicActor(string id)
        {
            if (id == "E")
            {
                if (w == null && bannerImg == null && cartel == null) Llega(); else Decir(Azar(K.Clic));
                return;
            }
            if (w == null) return;
            P.Actores.TryGetValue("W", out var a);
            switch (w.Estado)
            {
                case "anda":
                    Sonido("golpe"); if (a != null) a.Temblor = 6;
                    if (w.Falso == 0) Strike(); else Revela("golpe");
                    break;
                case "revelado":
                case "ataca":
                    w.Vida--; Sonido("golpe"); if (a != null) { a.Flash = 6; a.Temblor = 6; }
                    if (w.Vida <= 0) Muere();
                    break;
                case "baila": Decir("¡Déjalo! Está celebrando que ha llegado a la estatua."); break;
            }
            Invalidar();
        }

        void Strike()
        {
            strikes++; errores++; puntos -= 100; rojo = 10;
            Sonido("buzzer"); Sacudidor.Sacudir(8);
            P.NuevoFlotante("STRIKE", 470, 120, C(230, 30, 30), 30, "Arial Black");
            w.Estado = "muere";
            if (strikes >= 3 && ojo == 0 && !sobber)
            {
                ojo = 1; Sonido("ojo");
                DecirFijo("¡Tres strikes! El Ojo de Enphoso viene a por ti. No se le puede hacer daño...");
            }
            else DecirFijo($"¡STRIKE! Era un {TS("EnfosiNombre", w.Tipo)} inocente. *Suena un zumbido de error enorme.* (strike {strikes} de 3)");
        }
        void Revela(string como)
        {
            w.Estado = como == "estatua" ? "ataca" : "revelado";
            PoseW(w.Tipo + "_e");
            Sonido("revela"); Sacudidor.Sacudir(6);
            negro = 14; nx = w.X + 37; ny = 200;
            P.NuevoFlotante("¡ENPHOSIAN!", w.X - 40, 110, C(20, 20, 20), 22, "Arial Black");
            string nom = TS("EnfosiNombre", w.Tipo), fallo = TS("EnfosiFallo", w.Falso.ToString());
            if (como == "golpe") DecirFijo($"¡Era un Enphosian! El {nom} {fallo}. ¡Acaba con él!", null, 1500);
            else DecirFijo($"¡Un Enphosian ha llegado a la estatua! El {nom} {fallo}. ¡Clic en él, rápido!", null, 1500);
        }
        void Muere()
        {
            int p = w.Jefe ? 1000 : 200;
            puntos += p; Sonido("ding");
            P.NuevoFlotante("+" + p, w.X, 120, C(255, 214, 60), 24, "Arial Black");
            w.Estado = "muere";
            if (w.Jefe) DecirFijo($"¡Has derrotado a {TS("EnfosiNombre", w.Tipo)}! +1000 puntos.");
            else Decir(Azar(new[] { "¡Enphosian eliminado! +200.", "¡Uno menos! La estatua está a salvo... de momento.", "¡Bien visto! Ese no era un Glaggle de verdad." }));
        }
        void FinGlaggle()
        {
            var g = w; w = null;
            if (P.Actores.TryGetValue("W", out var a)) { a.Visible = false; a.Baila = false; }
            if (g != null && g.Jefe) { NuevaOla(); return; }
            if (enOla >= porOla) FinOla();
        }
        void FinOla()
        {
            int n = errores + (sobber ? 3 : 0);
            string r = new[] { "glaggle", "awesome", "basic", "coulddobetter", "doingbad", "enphosed" }[Math.Min(5, n)];
            string nom = new Dictionary<string, string> { { "glaggle", "GLAGGLE" }, { "awesome", "AWESOME" }, { "basic", "BASIC" }, { "coulddobetter", "COULD DO BETTER" }, { "doingbad", "DOING BAD" }, { "enphosed", "ENPHOSED" } }[r];
            bintar += 2; Sonido("moneda");
            string sig = (ola == 2 || ola == 4 || ola == 6) ? "jefe" : "ola";
            Cartel($"rango_{r}.png", 60, sig);
            DecirFijo($"¡Fin de la oleada {ola}! Rango: {nom}. +2 Bintar.");
        }
        void NuevaOla()
        {
            if (ola >= 7)
            {
                DecirFijo($"¡Has sobrevivido a las 7 oleadas! Puntos: {puntos}. La estatua sigue en pie. Volvemos a empezar.");
                Reset(bintar);
            }
            else ola++;
            enOla = 0; strikes = 0; errores = 0; ojo = 0; sobber = false;
            int max = HPMax(ola); if (max > hpMax) { hpMax = max; hp = max; }
            string t = Tipos[ola - 1];
            bannerImg = t + "_oleada.png"; bannerT = 55;
            Sonido("ola");
            if (ola > 1) DecirFijo($"Oleada {ola} de 7: ¡llegan los {TS("EnfosiNombre", t)}s!", null, 1000);
        }
        void Derrota()
        {
            Sonido("revela"); Sacudidor.Sacudir(14);
            Cartel("gameover.jpg", 70, "reset");
            DecirFijo($"La estatua ha caído. ENPHOSED. Has llegado a la oleada {ola} con {puntos} puntos.");
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            // cada app trae un Glaggle a la estatua
            if (w == null && bannerImg == null && cartel == null) Llega();
            else { cola++; Decir(linea); }
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Mientras, vigila la estatua.");
        public override void NoEncontrada(BotonDef b) { Sonido("buzzer"); Decir($"¡{b.Nombre} no aparece! Como la cara de un Enphosian disfrazado."); }
        public override void Idle(int r)
        {
            if (w == null && cartel == null && r < 40) Llega();
            else if (w == null) Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }

        void Paso()
        {
            P.Actores.TryGetValue("W", out var a); P.Actores.TryGetValue("E", out var est);
            if (rojo > 0) rojo--;
            if (negro > 0) negro--;
            if (bannerImg != null) { bannerT--; if (bannerT <= 0) bannerImg = null; }
            if (cartel != null)
            {
                cartel.T--;
                if (cartel.T <= 0)
                {
                    cartel = null; var s = siguiente; siguiente = null;
                    if (s == "jefe") Jefe();
                    else if (s == "ola") NuevaOla();
                    else if (s == "reset") { Reset(bintar); bannerImg = "giggler_oleada.png"; bannerT = 55; Sonido("ola"); }
                }
            }
            // el Ojo de Enphoso se acerca; si llega, te convierte en Sobber
            if (ojo > 0)
            {
                ojo++;
                if (ojo >= 170)
                {
                    ojo = 0; sobber = true; rojo = 14; Sonido("revela"); Sacudidor.Sacudir(12);
                    Cartel("gameover.jpg", 30, null);
                    DecirFijo("El Ojo de Enphoso te ha atrapado. Ahora eres un Sobber hasta que acabe la oleada.");
                }
            }
            // un Glaggle de vez en cuando aunque no abras nada (cada 25 s)
            if (w == null && bannerImg == null && cartel == null)
            {
                if (cola > 0) { cola--; Llega(); } else { auto++; if (auto >= 500) Llega(); }
            }
            if (w != null && a != null)
            {
                float vel = w.Jefe ? 0.9f : (float)D.Num(Tab("EnfosiVel")[w.Tipo]);
                switch (w.Estado)
                {
                    case "anda":
                        w.X -= vel;
                        if (w.X <= 528)
                        {
                            w.X = 528;
                            if (w.Falso > 0) Revela("estatua");
                            else
                            {
                                w.Estado = "baila"; w.Baile = 34; a.Baila = true;
                                Decir(Azar(new[] { "*El Glaggle llega a la estatua y baila. ¡Yeah!*", "¡Un inocente ha llegado sano y salvo! *Baila de alegría.*", "*Baila delante de la estatua... y explota en confeti.* ¡Era de los buenos!" }));
                            }
                        }
                        break;
                    case "revelado":
                        w.X -= vel * (w.Tipo == "cheerer" ? 2.2f : 1.5f);
                        if (w.X <= 528) { w.X = 528; w.Estado = "ataca"; }
                        break;
                    case "ataca":
                        w.Atq++;
                        if (w.Atq % 20 == 1)
                        {
                            int d = w.Jefe ? 300 : D.Int(Tab("EnfosiDanio")[w.Tipo]);
                            hp -= d; errores = Math.Max(errores, 1); Sonido("estatua");
                            if (est != null) { est.Temblor = 8; est.Flash = 4; }
                            P.NuevoFlotante("-" + d, 440, 110, C(230, 30, 30), 22, "Arial Black");
                            // el Cheerer falso explota contra la estatua (y desaparece)
                            if (w.Tipo == "cheerer" && !w.Jefe) { negro = 16; nx = 520; ny = 200; Sacudidor.Sacudir(12); w.Estado = "muere"; a.Alfa = 0.2f; }
                            if (hp <= 0) { hp = 0; w = null; a.Visible = false; Derrota(); return; }
                        }
                        break;
                    case "baila":
                        w.Baile--;
                        if (w.Baile <= 0)
                        {
                            Sonido("confeti"); puntos += 50;
                            var cols = new[] { C(255, 214, 60), C(255, 90, 160), C(90, 200, 255), C(120, 230, 90), C(255, 255, 255) };
                            for (int i = 0; i < 5; i++) P.NuevoFlotante(Azar(new[] { "✦", "★", "●" }), w.X + Rnd.Next(-10, 60), 140 + Rnd.Next(0, 60), cols[i], 18, "Segoe UI Symbol");
                            FinGlaggle(); P.InvalidarEscena(); return;
                        }
                        break;
                    case "muere":
                        a.Alfa = Math.Max(0f, a.Alfa - 0.1f);
                        if (a.Alfa <= 0) { FinGlaggle(); P.InvalidarEscena(); return; }
                        break;
                }
                if (w != null) a.Rect = new Rectangle((int)w.X, a.Rect.Y, a.Rect.Width, a.Rect.Height);
            }
            P.InvalidarEscena();
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(120, 170, 230));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.62f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 10))
            {
                using (var b = new SolidBrush(C(150, 15, 18, 30))) g.FillPath(b, pan);
                using (var pen = new Pen(C(200, 255, 255, 255), 2)) g.DrawPath(pen, pan);
            }
            Degradado(g, 0, 0, W, 52, C(255, 222, 80), C(250, 176, 30), 90);
            using (var b = new SolidBrush(C(40, 30, 10))) g.FillRectangle(b, 0, 49, W, 3);
            if (logo != null) g.DrawImage(logo, 262, 8, 118, logo.Height * 118f / logo.Width);
            using (var b = new SolidBrush(C(90, 0, 0, 0))) g.FillEllipse(b, 412, 258, 112, 14);

            P.PintarActores(g);
            Hud(g, W, H);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Hud(Graphics g, int W, int H)
        {
            // vida de la estatua
            double fr = Math.Max(0.0, hp / (double)hpMax);
            var cv = fr > 0.5 ? C(90, 200, 60) : fr > 0.25 ? C(240, 180, 30) : C(230, 40, 40);
            TextoColor(g, "ESTATUA", "Arial Black", 9, 410, 60, C(255, 255, 255), C(20, 20, 20), 3);
            using (var b = new SolidBrush(C(170, 0, 0, 0))) g.FillRectangle(b, 408, 76, 118, 12);
            using (var b = new SolidBrush(cv)) g.FillRectangle(b, 410, 78, (int)(114 * fr), 8);
            g.DrawRectangle(Pens.White, 408, 76, 118, 12);
            for (int i = 0; i < 3; i++) Carita(g, 704 + i * 22, 74, 9, i >= strikes);
            // vida de los Enphosians descubiertos y de los jefes
            if (w != null && (w.Estado == "revelado" || w.Estado == "ataca") && P.Actores.TryGetValue("W", out var aw))
                for (int i = 0; i < w.Vida; i++)
                {
                    float rx = w.X + 4 + i * 9, ry = aw.Rect.Y - 4;
                    using (var b = new SolidBrush(C(230, 40, 40))) g.FillRectangle(b, rx, ry, 7, 7);
                    using (var pen = new Pen(C(20, 20, 20), 1)) g.DrawRectangle(pen, rx, ry, 7, 7);
                }
            // explosión negra
            if (negro > 0)
            {
                int q = 16 - negro;
                for (int k2 = 0; k2 < 3; k2++)
                {
                    int rr = 10 + q * 6 + k2 * 10;
                    using (var pen = new Pen(C(Math.Max(0, 230 - q * 14), 0, 0, 0), 8)) g.DrawEllipse(pen, nx - rr, ny - rr, 2 * rr, 2 * rr);
                }
            }
            // el Ojo de Enphoso se acerca
            if (ojo > 0)
            {
                int q = ojo; float sz = 40 + q * 1.15f, al = (float)(Math.Min(1.0, q / 20.0) * 0.95);
                float ox = 720 - q * 0.75f, oy = 150;
                var oj = EImg("ojo.png");
                if (oj != null) Alfa(g, oj, new Rectangle((int)(ox - sz / 2), (int)(oy - sz / 2), (int)sz, (int)sz), al);
                var tt = EImg("enphoso_titulo.png");
                if (tt != null && (Environment.TickCount / 350) % 2 < 1) g.DrawImage(tt, 560, 92, 150, tt.Height * 150f / tt.Width);
            }
            if (rojo > 0) using (var b = new SolidBrush(C(Math.Min(200, rojo * 14), 220, 20, 20))) g.FillRectangle(b, 400, 56, W - 400, 218);
            // cartel de oleada
            if (bannerImg != null)
            {
                var bi = EImg(bannerImg);
                if (bi != null)
                {
                    double q = 55 - bannerT; double es = q < 4 ? q / 4.0 * 1.1 : q < 7 ? 1.1 - (q - 4) / 30.0 : 1.0;
                    float bw = (float)(300 * Math.Max(0.05, es)), bh = bi.Height * bw / bi.Width;
                    g.DrawImage(bi, 585 - bw / 2, 150 - bh / 2, bw, bh);
                }
            }
            // rango al acabar la oleada, o GAME OVER
            if (cartel != null)
            {
                var ci = EImg(cartel.Img);
                if (ci != null)
                {
                    if (cartel.Img == "gameover.jpg")
                    {
                        g.FillRectangle(Brushes.Black, 400, 56, W - 400, 218);
                        float ch = 210, cw = ci.Width * ch / ci.Height; g.DrawImage(ci, 585 - cw / 2, 60, cw, ch);
                    }
                    else
                    {
                        double q = cartel.Max - cartel.T; double es = Math.Max(0.05, Math.Min(1.0, q / 5.0));
                        using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillRectangle(b, 400, 56, W - 400, 218);
                        float cw = (float)(260 * es), ch = ci.Height * cw / ci.Width; g.DrawImage(ci, 585 - cw / 2, 160 - ch / 2, cw, ch);
                    }
                }
            }
            // marcador
            TextoColor(g, $"OLEADA {ola}/7", "Arial Black", 14, 16, 284, C(255, 255, 255), C(20, 20, 20), 4);
            TextoColor(g, $"PUNTOS {puntos}", "Arial Black", 12, 140, 286, C(255, 214, 60), C(20, 20, 20), 4);
            using (var b = new SolidBrush(C(250, 200, 40))) g.FillEllipse(b, 268, 286, 16, 16);
            using (var pen = new Pen(C(120, 80, 0), 1.5f)) g.DrawEllipse(pen, 268, 286, 16, 16);
            using (var f = FntP("Arial Black", 7)) using (var b = new SolidBrush(C(120, 80, 0))) g.DrawString("B", f, b, 271, 287);
            TextoColor(g, "x" + bintar, "Arial Black", 12, 288, 286, C(255, 255, 255), C(20, 20, 20), 4);
            if (sobber) TextoColor(g, "SOBBER", "Arial Black", 12, 336, 286, C(110, 150, 255), C(20, 20, 20), 4);
        }

        static void Alfa(Graphics g, Image im, Rectangle r, float al)
        {
            var cm = new ColorMatrix { Matrix33 = al };
            using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(cm);
                g.DrawImage(im, r, 0, 0, im.Width, im.Height, GraphicsUnit.Pixel, ia);
            }
        }

        static void Carita(Graphics g, float x, float y, float r, bool bien)
        {
            if (bien)
            {
                using (var b = new SolidBrush(C(255, 214, 60))) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
                using (var p = new Pen(C(30, 30, 30), 1.6f))
                {
                    g.DrawEllipse(p, x - r, y - r, 2 * r, 2 * r);
                    g.FillEllipse(Brushes.Black, x - r * 0.4f, y - r * 0.45f, r * 0.22f, r * 0.42f);
                    g.FillEllipse(Brushes.Black, x + r * 0.18f, y - r * 0.45f, r * 0.22f, r * 0.42f);
                    g.DrawArc(p, x - r * 0.6f, y - r * 0.55f, r * 1.2f, r * 1.1f, 20, 140);
                }
            }
            else using (var p = new Pen(C(230, 30, 30), 3.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(p, x - r * 0.8f, y - r * 0.8f, x + r * 0.8f, y + r * 0.8f);
                g.DrawLine(p, x + r * 0.8f, y - r * 0.8f, x - r * 0.8f, y + r * 0.8f);
            }
        }

        // bocadillo blanco del chat de Roblox, con piquito hacia la estatua
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X, y = bb.Y, w2 = bb.Width, h = bb.Height;
            using (var s = RutaRedonda(x + 2, y + 3, w2, h, 12)) using (var b = new SolidBrush(C(60, 0, 0, 0))) g.FillPath(b, s);
            using (var r = RutaRedonda(x, y, w2, h, 12))
            {
                g.FillPath(Brushes.White, r);
                using (var pen = new Pen(C(190, 190, 200), 1.5f)) g.DrawPath(pen, r);
            }
            g.FillPolygon(Brushes.White, new[] { new PointF(x + 20, y + 1), new PointF(x + 26, y - 10), new PointF(x + 40, y + 1) });
        }

        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(252, 200, 55) : C(34, 38, 54));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 9 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(255, 214, 60) : C(255, 255, 255))) g.FillPath(br, rr);
                using (var pen = new Pen(C(25, 25, 25), 2 * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(25, 25, 25))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }

        // ===== Transicion-Enfosi: portada, "conoce a tus Glaggles", el Ojo de Enphoso y la primera oleada =====
        public override bool Intro(string msg)
        {
            var en = new Dictionary<string, Image>();
            var tipos = Tipos;
            foreach (var n in new[] { "portada.jpg", "logo.png", "ojo.png", "enphoso_titulo.png", "giggler_oleada.png", "gembo_enfosi.png" }) en[n] = Img(@"skins\enfosi\" + n);
            foreach (var t in tipos) en[t] = Img(@"skins\enfosi\" + t + ".png");
            foreach (var im in en.Values) if (im != null) P.IRecursos.Add(im);
            Image E(string n) { en.TryGetValue(n, out var im); return im; }

            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int sx = 0, sy = 0; if (p >= 44 && p <= 50) { sx = Rnd.Next(-8, 9); sy = Rnd.Next(-6, 7); }
                if (p < 52)
                {
                    float z = 1 + p * 0.002f; var im = E("portada.jpg");
                    if (im != null) ImagenCubrir(g, im, -W * (z - 1) / 2 + sx, -H * (z - 1) / 2 + sy, W * z, H * z, 0.5f, 0.5f);
                    using (var b = new SolidBrush(C(p < 14 ? 90 : 170, 10, 10, 20))) g.FillRectangle(b, 0, 0, W, H);
                    var lg = E("logo.png");
                    if (lg != null)
                    {
                        double t = Math.Min(1.0, p / 8.0), e = 1 - Math.Pow(1 - t, 3); float lw = 300, lh = lg.Height * lw / lg.Width;
                        g.DrawImage(lg, W / 2f - lw / 2, (float)(-lh + e * (lh + 14)), lw, lh);
                    }
                    if (p >= 14)
                    {
                        TextoColor(g, "KNOW YOUR GLAGGLES!", "Arial Black", 20, W / 2f - 132, 112, C(255, 255, 255), C(20, 20, 20), 5);
                        for (int i = 0; i < 7; i++)
                        {
                            double t2 = Math.Min(1.0, Math.Max(0.0, (p - 16 - i * 2.5) / 6.0)); if (t2 <= 0) continue;
                            double e2 = 1 - Math.Pow(1 - t2, 3);
                            var tipo = tipos[i];
                            var im2 = (tipo == "gembo" && p >= 44) ? E("gembo_enfosi.png") : E(tipo);
                            if (im2 == null) continue;
                            float ih = 120, iw = im2.Width * ih / im2.Height;
                            float x = (float)(48 + i * 96 + (1 - e2) * (W + 100)), y = (float)(H - ih - 30 + Math.Abs(Math.Sin((p + i) * 0.5)) * -6);
                            g.DrawImage(im2, x + sx, y + sy, iw, ih);
                        }
                        if (p >= 44 && p < 52)
                        {
                            int q = p - 44; float cx = 48 + 3 * 96 + 30, cy = H - 90;
                            for (int k = 0; k < 3; k++)
                            {
                                float rr = 20 + q * 14 + k * 16;
                                using (var pen = new Pen(C(Math.Max(0, 220 - q * 25), 0, 0, 0), 10)) g.DrawEllipse(pen, cx - rr, cy - rr, 2 * rr, 2 * rr);
                            }
                            TextoColor(g, "¡ENPHOSIAN!", "Arial Black", 30, cx - 110, cy - 150, C(20, 20, 20), C(255, 255, 255), 6);
                        }
                    }
                }
                else if (p < 66)
                {
                    g.Clear(C(0, 0, 0));
                    int q = p - 52; float al = Math.Min(1f, q / 6f);
                    var oj = E("ojo.png");
                    if (oj != null)
                    {
                        float sz = 180 + q * 8;
                        var cm = new ColorMatrix { Matrix33 = al };
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetColorMatrix(cm);
                            g.DrawImage(oj, new Rectangle((int)(W / 2 - sz / 2), (int)(H / 2 - sz / 2 + 10), (int)sz, (int)sz), 0, 0, oj.Width, oj.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                    var ti = E("enphoso_titulo.png");
                    if (ti != null && q >= 4) g.DrawImage(ti, W / 2f - 150, 14, 300, ti.Height * 300f / ti.Width);
                }
                else
                {
                    var im = E("portada.jpg"); if (im != null) ImagenCubrir(g, im, 0, 0, W, H, 0.5f, 0.5f);
                    using (var b = new SolidBrush(C(120, 10, 10, 20))) g.FillRectangle(b, 0, 0, W, H);
                    var bn = E("giggler_oleada.png");
                    if (bn != null)
                    {
                        int q = p - 66; double e = q < 4 ? q / 4.0 * 1.15 : q < 7 ? 1.15 - (q - 4) / 3.0 * 0.15 : 1.0;
                        float bw = (float)(420 * e), bh = bn.Height * bw / bn.Width;
                        g.DrawImage(bn, W / 2f - bw / 2, H / 2f - bh / 2 - 10, bw, bh);
                    }
                    TextoColor(g, "OLEADA 1 / 7", "Arial Black", 20, W / 2f - 80, H - 60, C(255, 255, 255), C(20, 20, 20), 5);
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 2) Sonido("ding");
                if (p == 44) Sonido("revela");
                if (p == 52) Sonido("ojo");
                if (p == 66) Sonido("ola");
                if (p > 82) ov.Top -= (int)(ov.Height / 5);
            };
            P.IntroOverlay(88, pintar, alTick, msg);
            return true;
        }
        public override void AlSaltarIntro() { Sonidos.Callar(); }
    }
}
