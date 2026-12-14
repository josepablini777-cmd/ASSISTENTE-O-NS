// c00lgui (Estilo 'abismo'): Nanachi (Made in Abyss). Estofado del Abismo (cada app echa un ingrediente, 5 = un estofado) y medidor
// de MULLIDO (acariciarla). Su dibujo de la pared cambia de cara, hilos del campo de fuerza, olla con vapor y muñeco de pájaro.
// (La intro "Transicion-Nanachi" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("abismo")]
    public class Nanachi : Estilo
    {
        // lo que lleva se conserva al cambiar de skin (en c00lgui vivía en $script:nn)
        static int ing, estofados, fx, vapor, caraHasta; static double mullido, toques; static string cara;

        class CaraGif { public Image Img; public (int n, int[] del) Info; }
        readonly Dictionary<string, CaraGif> caras = new Dictionary<string, CaraGif>();
        Image olla, fondo; int acc;

        public override void Entrar() { fondo = Img(K.S("FondoImg")); }
        public override void Salir()
        {
            foreach (var c in caras.Values) if (c != null && c.Img != null) c.Img.Dispose();
            caras.Clear();
            if (olla != null) { olla.Dispose(); olla = null; }
            if (fondo != null) { fondo.Dispose(); fondo = null; }
        }

        CaraGif Gif(string n)
        {
            if (!caras.TryGetValue(n, out var c))
            {
                K.Dic("Caritas").TryGetValue(n, out var r);
                var img = r != null ? Img(D.Str(r)) : null;
                c = img != null ? new CaraGif { Img = img, Info = GifInfo(img) } : null;
                caras[n] = c;
            }
            return c;
        }
        void CaraN(string n, int ms) { cara = n; caraHasta = Environment.TickCount + ms; }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            var ings = K.L("Ingredientes");
            string ingr = ings[ing % ings.Count]; ing++;
            Sonido("plof"); vapor = 30;
            P.NuevoFlotante("+1", 470, 190, C(236, 170, 190), 18, "Georgia");
            if (ing >= ings.Count)
            {
                // olla llena: se sirve el estofado
                ing = 0; estofados++; Sonido("sorbo"); CaraN("mastica", 3500);
                int n = estofados; string txt;
                if (n <= 2) txt = Azar(new[] { "Estofado del Abismo. Sabe fatal. Me da igual. Cómetelo.", "*Te pone un cuenco de algo marrón delante sin mirarte.* Nutritivo. Asqueroso. Ambas cosas.", "Listo. Textura de barro. Si no te gusta, no lo comas. A mí me da lo mismo." });
                else if (n <= 5) txt = Azar(new[] { "Estofado número " + n + ". Esta vez he quitado las espinas. Algunas.", "*Lo prueba primero.* ...mejor que el anterior. Que no es decir mucho. Nnaa.", "Riko me enseñó a no hervirlo de golpe. Ahora solo sabe un poco a pescado." });
                else txt = Azar(new[] { "Estofado número " + n + ". Está... bueno. ¿Está bueno? *Lo vuelve a probar.* Nnaa~ ¡Está bueno!", "He aprendido a cocinar de verdad. Para cuando vuelva a ver a alguien especial. Toma, pruébalo tú primero.", "Mira cómo brilla el caldo. Esto ya no es estofado del Abismo. Es estofado de Nanachi." });
                DecirFijo(txt, "abiertos");
            }
            else
            {
                CaraN(Rnd.Next(2) == 0 ? "chulo" : "sentado", 3000);
                Decir($"{linea} (A la olla, {ingr}. Por echar algo.)");
            }
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Es como mandar un globo de correo: llega igual, pero más tarde.");
        public override void NoEncontrada(BotonDef b) { CaraN("nnaa", 2000); Decir($"No encuentro {b.Nombre}. Se habrá caído al Abismo. Lo que cae ahí no vuelve."); }

        public override void ClicActor(string id)
        {
            if (id == "M") { Mitty(); return; }
            toques += 1.0; mullido = Math.Min(100.0, mullido + 9.0);
            Sonido("brillo");
            var cols = new[] { C(236, 170, 190), C(252, 240, 214), C(190, 230, 170) };
            for (int i = 0; i < 2; i++) P.NuevoFlotante(Azar(new[] { "✿", "♥", "✦" }), 610 + Rnd.Next(0, 110), 90 + Rnd.Next(0, 90), cols[Rnd.Next(3)], 20, "Segoe UI Symbol");
            if (mullido >= 100.0)
            {
                mullido = 40.0; toques = 0.0; fx = 40; CaraN("feliz", 6000);
                DecirFijo(Azar(K.L("MullidoMax")), "abiertos");
            }
            else if (toques >= 4.0)
            {
                toques = 2.0; CaraN("tapa", 3000);
                if (P.Actores.TryGetValue("N", out var a)) a.Dash = 14;
                Decir(Azar(K.L("Mimos3")));
            }
            else if (toques >= 2.0) { CaraN("verguenza", 2500); Decir(Azar(K.L("Mimos2"))); }
            else { CaraN(Rnd.Next(2) == 0 ? "mimos" : "ronroneo", 3000); Decir(Azar(K.L("Mimos1"))); }
            Invalidar();
        }
        void Mitty()
        {
            Sonido("brillo"); CaraN("feliz", 3500);
            if (P.Actores.TryGetValue("M", out var a)) a.Salto = 10;
            for (int i = 0; i < 3; i++) P.NuevoFlotante("♥", 530 + Rnd.Next(0, 80), 178 + Rnd.Next(0, 20), C(236, 170, 190), 18, "Segoe UI Symbol");
            DecirFijo(Azar(K.L("Mitty")), "abiertos");
            Invalidar();
        }

        public override void Idle(int r)
        {
            if (r < 30) { CaraN("sentado", 6000); Decir(Azar(K.Idle)); }
            else if (r < 42)
            {
                Sonido("burbujas"); vapor = 40; CaraN("mastica", 3000);
                Decir(Azar(new[] { "*Remueve la olla.* Glup. Glup. Eso es buena señal. Creo.", "*Prueba el estofado con una cuchara larga.* ...le falta algo. Le faltan muchas cosas.", "Si oyes burbujas, es el estofado. Si oyes otra cosa, no es el estofado. Corre." }));
            }
            else if (r < 52) { CaraN("triste", 5000); Decir(Azar(new[] { "*Mira el muñeco de pájaro un buen rato.* ...lo cosí yo. Para alguien que quería mucho.", "Mitty decía que todo vuelve al Abismo. Yo no me lo creo del todo. Pero me gusta pensarlo.", "Algún día cocinaré algo rico de verdad. Por si nos volvemos a ver. Nnaa." })); }
            else if (r < 62) { CaraN("risa", 4000); Decir(Azar(new[] { "*Se ríe sola de algo.* Me he acordado de Reg cuando probó mi estofado. Puso una cara...", "Riko se quedó dormida encima de un libro de setas. Igual que yo. Somos unos sabios." })); }
            else if (r < 70) { CaraN("nnaa", 2000); Sonido("silbato"); Decir(Azar(new[] { "¿Has oído eso? Un silbato. Hay exploradores cerca. Me escondo. *No se esconde.*", "¡Nnaa! *Da un respingo.* ...era una seta cayéndose. Nada." })); }
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50;
                if (toques > 0.0) toques = Math.Max(0.0, toques - 0.02);
                if (mullido > 0.0) mullido = Math.Max(0.0, mullido - 0.03);
                if (fx > 0) fx--;
                if (vapor > 0) vapor--;
            }
            P.InvalidarEscena();
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(20, 36, 24));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.6f, 0.5f);
            using (var b = new SolidBrush(C(40, 10, 30, 14))) g.FillRectangle(b, 0, 0, W, H);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pan = RutaRedonda(8, 62, 394, H - 68, 10))
            {
                using (var b = new SolidBrush(C(150, 20, 34, 22))) g.FillPath(b, pan);
                using (var pen = new Pen(C(150, 120, 90), 2)) g.DrawPath(pen, pan);
            }
            Degradado(g, 0, 0, W, 52, C(92, 66, 46), C(64, 44, 30), 90);
            using (var b = new SolidBrush(C(236, 170, 190))) g.FillRectangle(b, 0, 50, W, 3);
            using (var b = new SolidBrush(C(40, 28, 20))) g.FillRectangle(b, 0, 53, W, 2);
            using (var cu = new Pen(C(200, 170, 120), 1.5f)) g.DrawBezier(cu, 330, 10, 380, 22, 470, 22, 520, 10);
            var cols = new[] { C(210, 50, 50), C(70, 120, 210), C(200, 200, 220), C(30, 30, 34), C(250, 250, 250) };
            for (int i = 0; i < 5; i++) Silbato(g, 346 + i * 34, (float)(18 + Math.Sin((i + 0.5) / 5.0 * Math.PI) * 4), cols[i]);

            P.PintarActores(g);

            // hilos del campo de fuerza
            Campo(g, 410, 58, 346, 212, fx > 0 ? 110 : 45);
            // su dibujo en la pared: papel con celo y su cara del anime
            float dx = 416, dy = 66, dw = 156, dh = 98;
            var st = g.Save(); g.TranslateTransform(dx + dw / 2, dy + dh / 2); g.RotateTransform(-3);
            using (var b = new SolidBrush(C(120, 0, 0, 0))) g.FillRectangle(b, -dw / 2 + 4, -dh / 2 + 4, dw + 8, dh + 22);
            using (var b = new SolidBrush(C(246, 236, 212))) g.FillRectangle(b, -dw / 2 - 4, -dh / 2 - 4, dw + 8, dh + 22);
            string nom = (cara != null && Environment.TickCount < caraHasta) ? cara : "chulo";
            var c = Gif(nom);
            if (c != null) { GifFrame(c.Img, c.Info, Environment.TickCount); g.DrawImage(c.Img, -dw / 2, -dh / 2, dw, dh); }
            using (var f = FntP("Segoe Print", 7.5f, FontStyle.Bold)) using (var b = new SolidBrush(C(120, 80, 60))) g.DrawString("Nanachi ♪", f, b, -dw / 2, dh / 2);
            using (var celo = new SolidBrush(C(150, 255, 240, 170)))
            {
                g.FillRectangle(celo, -dw / 2 - 12, -dh / 2 - 8, 30, 10); g.FillRectangle(celo, dw / 2 - 18, -dh / 2 - 8, 30, 10);
            }
            g.Restore(st);
            Muneco(g, 520, 240);
            // la olla del estofado, con vapor y burbujas
            if (olla == null) olla = Img(K.S("Estofado"));
            if (olla != null) g.DrawImage(olla, 430, 204, 92, 69);
            double t = Environment.TickCount / 1000.0; int va = vapor > 0 ? 150 : 70;
            for (int i = 0; i < 3; i++)
            {
                float vx = 458 + i * 16;
                using (var vp = new Pen(C(va, 240, 240, 240), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawBezier(vp, vx, 206, vx + (float)(8 * Math.Sin(t * 2 + i)), 194, vx - (float)(8 * Math.Sin(t * 2 + i)), 182, vx, 170);
            }
            for (int i = 0; i < 5; i++) using (var b = new SolidBrush(i < ing ? C(236, 170, 190) : C(120, 60, 44, 34))) g.FillEllipse(b, 446 + i * 13, 196, 9, 9);
            // abajo: estofados servidos, medidor de MULLIDO y profundidad
            var osc = C(230, 64, 46, 32); var cl = C(252, 240, 214);
            YtPastilla(g, 16, 280, 110, 24, osc, $"🍲  {estofados} {(estofados == 1 ? "estofado" : "estofados")}", cl, 8.5f);
            YtPastilla(g, 132, 280, 152, 24, osc, null, cl, 8);
            using (var f = FntP("Trebuchet MS", 7.5f, FontStyle.Bold)) using (var b = new SolidBrush(cl)) g.DrawString("MULLIDO", f, b, 140, 285);
            using (var p1 = RutaRedonda(196, 287, 80, 10, 5)) using (var b = new SolidBrush(C(40, 28, 20))) g.FillPath(b, p1);
            if (mullido > 1) using (var p2 = RutaRedonda(196, 287, (float)Math.Max(10.0, 80.0 * mullido / 100.0), 10, 5)) using (var b = new SolidBrush(C(236, 170, 190))) g.FillPath(b, p2);
            YtPastilla(g, 290, 280, 108, 24, osc, "⬇ 4ª capa · 7.100 m", cl, 7.5f);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // nota de papel de explorador, con una esquina doblada
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X, y = bb.Y, w = bb.Width, h = bb.Height;
            using (var s = RutaRedonda(x + 3, y + 3, w, h, 6)) using (var b = new SolidBrush(C(110, 0, 0, 0))) g.FillPath(b, s);
            using (var r = RutaRedonda(x, y, w, h, 6))
            {
                using (var b = new SolidBrush(C(246, 236, 212))) g.FillPath(b, r);
                using (var pen = new Pen(C(120, 92, 66), 1.6f)) g.DrawPath(pen, r);
            }
            using (var b = new SolidBrush(C(220, 200, 168))) g.FillPolygon(b, new[] { new PointF(x + w - 12, y), new PointF(x + w, y + 12), new PointF(x + w - 12, y + 12) });
        }

        static void Silbato(Graphics g, float x, float y, Color col)
        {
            using (var r = RutaRedonda(x, y, 8, 18, 4))
            {
                using (var b = new SolidBrush(col)) g.FillPath(b, r);
                using (var pen = new Pen(C(40, 30, 24), 1.2f)) g.DrawPath(pen, r);
            }
            using (var b = new SolidBrush(C(40, 30, 24))) g.FillEllipse(b, x + 2, y + 3, 4, 4);
            using (var pen = new Pen(C(120, 96, 70), 1)) g.DrawLine(pen, x + 4, y, x + 4, y - 8);
        }

        // el muñeco de pájaro que Nanachi cosió para Mitty
        static void Muneco(Graphics g, float x, float y)
        {
            using (var b = new SolidBrush(C(90, 0, 0, 0))) g.FillEllipse(b, x - 2, y + 26, 40, 8);
            using (var b = new SolidBrush(C(96, 150, 96))) g.FillEllipse(b, x, y, 36, 30);
            using (var b = new SolidBrush(C(236, 170, 190))) g.FillEllipse(b, x + 8, y + 12, 20, 16);
            using (var b = new SolidBrush(C(230, 200, 120))) g.FillPolygon(b, new[] { new PointF(x + 32, y + 10), new PointF(x + 44, y + 13), new PointF(x + 32, y + 16) });
            g.FillEllipse(Brushes.White, x + 24, y + 6, 6, 6); g.FillEllipse(Brushes.Black, x + 26, y + 8, 3, 3);
            using (var pc = new Pen(C(60, 44, 34), 1) { DashStyle = DashStyle.Dash }) g.DrawEllipse(pc, x, y, 36, 30);
        }

        // los hilos del campo de fuerza que solo ve Nanachi
        static void Campo(Graphics g, float x0, float y0, float w, float h, int alfa)
        {
            double t = Environment.TickCount / 1000.0;
            for (int i = 0; i < 7; i++)
            {
                double bx = x0 + 20 + i * (w - 40) / 6.0;
                var pts = new List<PointF>();
                for (int yy = 0; yy <= h; yy += 12) pts.Add(new PointF((float)(bx + Math.Sin((yy + t * 40 + i * 37) / 34.0) * 9), y0 + h - yy));
                using (var pen = new Pen(C(alfa, 210, 255, 220), 1.4f)) g.DrawCurve(pen, pts.ToArray());
                double py = y0 + h - ((t * 22 + i * 41) % h);
                using (var b = new SolidBrush(C(Math.Min(255, alfa * 3), 230, 255, 235)))
                    g.FillEllipse(b, (float)(bx + Math.Sin((h - py + y0 + t * 40 + i * 37) / 34.0) * 9 - 2), (float)(py - 2), 4, 4);
            }
        }

        // botón de pergamino con borde de cuero; al pasar el ratón, rosa como su ropa
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(78, 56, 40) : C(32, 44, 32));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 7 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(236, 170, 190) : enBarra ? C(64, 46, 32) : C(246, 236, 212))) g.FillPath(br, rr);
                using (var pen = new Pen(enBarra ? C(236, 170, 190) : C(92, 70, 52), 2 * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush((enBarra && !hover) ? C(252, 240, 214) : C(60, 44, 34))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }

        // ===== Transicion-Nanachi: descenso al Abismo, la entrada del escondite y Nanachi entre los hilos =====
        static readonly string[][] NnCapas = {
            new[] { "1ª capa", "Borde del Abismo", "0 – 1.350 m" }, new[] { "2ª capa", "Bosque de la Tentación", "1.350 – 2.600 m" },
            new[] { "3ª capa", "Gran Falla", "2.600 – 7.000 m" }, new[] { "4ª capa", "Cáliz de los Gigantes", "7.000 – 12.000 m" } };
        public override bool Intro(string msg)
        {
            const int Capa4 = 2600, Entrada = 4700, NanachiMs = 5600, Nombre = 6400, Fin = 8800;
            var caliz = Img(@"skins\nanachi\intro_caliz.jpg"); var capa = Img(@"skins\nanachi\intro_capa4b.jpg");
            var entrada = Img(@"skins\nanachi\intro_entrada.jpg"); var nana = Img(@"skins\nanachi\nanachi.png");
            foreach (var im in new[] { caliz, capa, entrada, nana }) if (im != null) P.IRecursos.Add(im);
            int t0 = 0; var hechos = new HashSet<string>(); const int total = 400;
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = t0 > 0 ? Environment.TickCount - t0 : 0;
                g.Clear(C(8, 14, 10));
                if (ms < Capa4 && caliz != null)
                {
                    double q = ms / (double)Capa4;
                    DibujarCubriendo(g, caliz, W, H, 1f, 0.5f, (float)q);
                    int i = Math.Min(3, (int)(q * 4)); var c = NnCapas[i]; int al = (int)(255 * Math.Min(1.0, ((q * 4) % 1.0) * 4));
                    using (var b = new SolidBrush(C((int)(al * 0.55), 0, 0, 0))) g.FillRectangle(b, 0, H - 70, W, 70);
                    TextoColor(g, c[0], "Georgia", 22, 30, H - 66, C(al, 252, 240, 214), C(al, 0, 0, 0), 4);
                    using (var f = FntP("Georgia", 11, FontStyle.Italic)) using (var b = new SolidBrush(C(al, 236, 170, 190))) g.DrawString(c[1] + "  ·  " + c[2], f, b, 32, H - 32);
                    int m = (int)(q * 7100);
                    TextoColor(g, m.ToString("N0") + " m", "Consolas", 18, W - 150, 20, C(252, 240, 214), C(0, 0, 0), 4);
                }
                else if (ms < Entrada && capa != null)
                {
                    float z = 1f + (ms - Capa4) / 9000f;
                    DibujarCubriendo(g, capa, W, H, z, 0.5f, 0.5f);
                    TextoColor(g, "7.100 m", "Consolas", 18, W - 150, 20, C(252, 240, 214), C(0, 0, 0), 4);
                    TextoColor(g, "4ª capa · Cáliz de los Gigantes", "Georgia", 18, 30, H - 50, C(252, 240, 214), C(0, 0, 0), 4);
                }
                else if (entrada != null)
                {
                    float z = 1f + (ms - Entrada) / 7000f;
                    DibujarCubriendo(g, entrada, W, H, z, 0.5f, 0.5f);
                    using (var b = new SolidBrush(C(70, 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
                    Campo(g, 0, 0, W, H, (int)Math.Min(120.0, (ms - Entrada) / 8.0));
                    if (ms >= NanachiMs && nana != null)
                    {
                        double q = Math.Min(1.0, (ms - NanachiMs) / 500.0), e = 1 - Math.Pow(1 - q, 3);
                        float nh = H * 0.95f, nw = nana.Width * nh / nana.Height;
                        g.DrawImage(nana, W * 0.74f - nw / 2, (float)(H - nh + (1 - e) * nh * 0.8 + Math.Sin(ms / 400.0) * 2), nw, nh);
                    }
                    if (ms >= Nombre)
                    {
                        double q = Math.Min(1.0, (ms - Nombre) / 400.0), e = 1 - Math.Pow(1 - q, 3);
                        TextoColor(g, "NANACHI", "Georgia", 60, (float)(40 - (1 - e) * 300), 70, C(252, 240, 214), C(60, 40, 30), 10);
                        if (ms >= Nombre + 500) TextoColor(g, "Made in Abyss", "Georgia", 18, 46, 150, C(236, 170, 190), C(30, 20, 14), 5);
                        if (ms >= Nombre + 1000)
                        {
                            const string txt = "Nnaa. ...¿qué?"; int n = Math.Max(0, Math.Min(txt.Length, (ms - Nombre - 1000) / 90));
                            TextoColor(g, txt.Substring(0, n), "Segoe Print", 26, 50, 186, C(255, 255, 255), C(120, 70, 80), 6);
                        }
                    }
                }
                if (ms < 600) using (var b = new SolidBrush(C((int)(255 * (1 - ms / 600.0)), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) t0 = Environment.TickCount; if (t0 == 0) t0 = 1;
                int ms = Environment.TickCount - t0;
                foreach (var ev in new[] { (0, "viento"), (300, "silbato"), (NanachiMs, "brillo") })
                    if (ms >= ev.Item1 && hechos.Add(ev.Item2)) Sonido(ev.Item2);
                if (ms > Fin && P.IPaso < P.ITotal - 7) P.IPaso = P.ITotal - 7;
                if (p > P.ITotal - 7) ov.Top -= (int)(ov.Height / 5);
            };
            P.IntroOverlay(total, pintar, alTick, msg);
            return true;
        }
        public override void AlSaltarIntro() { Sonidos.Callar(); }
    }
}
