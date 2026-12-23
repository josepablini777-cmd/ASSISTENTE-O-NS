// c00lgui (Estilo 'pizza'): Kevin (Don't Touch My Pizza). Cada app es un trozo que se come; si tocas su pizza se enfada
// (cuchillo, mordisco, motosierra y fuego). A veces sale queso azul, que si quitas (clic en la pizza) te lo agradece.
// (La intro "Transicion-Pizza" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("pizza")]
    public class Kevin : Estilo
    {
        class Gota { public double X, Y, V; public int A; public bool Fuego; }

        const int PizzaX = 452, PizzaY = 224, PizzaR = 30;
        static readonly Rectangle PzRect = new Rectangle(498, 90, 248, 172), PzLienzo = new Rectangle(414, 90, 334, 172);

        // el estado sobrevive a los cambios de skin (en c00lgui vivia en $script:pz*)
        static int trozos = 8, comidas, fxPz, reparto, grT; static double enfado; static bool queso; static string grTxt;
        static readonly List<Gota> lluvia = new List<Gota>();
        static float fase;
        int acc;

        static readonly string[] Oficina = { "Word", "Excel", "PowerPoint", "Access", "Outlook", "OneNote", "Publisher", "Teams" };

        public override void Salir() { Sacudidor.Parar(); }

        // ================= dibujo =================
        static void Trozo(Graphics g, float x, float y, float s, float ang)
        {
            var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(ang); g.ScaleTransform(s / 20f, s / 20f);
            var pts = new[] { new PointF(0, 12), new PointF(-10, -9), new PointF(10, -9) };
            using (var b = new SolidBrush(C(255, 206, 84))) g.FillPolygon(b, pts);
            using (var pen = new Pen(C(120, 60, 20), 1.2f)) { g.DrawPolygon(pen, pts); g.DrawRectangle(pen, -11, -12, 22, 5); }
            using (var b = new SolidBrush(C(210, 140, 60))) g.FillRectangle(b, -11, -12, 22, 5);
            using (var pen = new Pen(C(120, 60, 20), 1.2f)) g.DrawRectangle(pen, -11, -12, 22, 5);
            using (var b = new SolidBrush(C(210, 40, 40)))
                foreach (var q in new[] { new[] { -4f, -3f }, new[] { 3f, -2f }, new[] { 0f, 4f } }) g.FillEllipse(b, q[0] - 2.2f, q[1] - 2.2f, 4.4f, 4.4f);
            g.Restore(st);
        }

        static void Pizza(Graphics g, float cx, float cy, float r, int tr, bool qu)
        {
            using (var b = new SolidBrush(C(60, 0, 0, 0))) g.FillEllipse(b, cx - r - 6, cy - r * 0.25f + r, 2 * r + 12, r * 0.5f);
            g.FillEllipse(Brushes.White, cx - r - 7, cy - r - 7, 2 * r + 14, 2 * r + 14);
            using (var pen = new Pen(C(30, 30, 30), 2)) g.DrawEllipse(pen, cx - r - 7, cy - r - 7, 2 * r + 14, 2 * r + 14);
            using (var pen = new Pen(C(180, 190, 200), 1)) g.DrawEllipse(pen, cx - r - 3, cy - r - 3, 2 * r + 6, 2 * r + 6);
            if (tr <= 0) return;
            using (var masa = new SolidBrush(C(214, 146, 64))) using (var q1 = new SolidBrush(C(255, 206, 84))) using (var tinta = new Pen(C(30, 30, 30), 1.6f))
            using (var pep = new SolidBrush(C(206, 40, 40))) using (var br = new SolidBrush(C(120, 255, 140, 120)))
                for (int i = 0; i < tr; i++)
                {
                    float a0 = -90 + i * 45;
                    g.FillPie(masa, cx - r, cy - r, 2 * r, 2 * r, a0, 45);
                    g.FillPie(q1, cx - r + 5, cy - r + 5, 2 * r - 10, 2 * r - 10, a0, 45);
                    g.DrawPie(tinta, cx - r, cy - r, 2 * r, 2 * r, a0, 45);
                    foreach (var q in new[] { new[] { 0.55, 14.0 }, new[] { 0.75, 32.0 } })
                    {
                        double an = (a0 + q[1]) * Math.PI / 180; float px = (float)(cx + Math.Cos(an) * r * q[0]), py = (float)(cy + Math.Sin(an) * r * q[0]);
                        g.FillEllipse(pep, px - 3.5f, py - 3.5f, 7, 7);
                        g.FillEllipse(br, px - 2, py - 2.5f, 3, 2);
                    }
                }
            if (qu)
            {
                using (var azul = new SolidBrush(C(120, 160, 210))) using (var vena = new SolidBrush(C(50, 80, 150)))
                    foreach (var q in new[] { new[] { -12, -6 }, new[] { 8, -12 }, new[] { 4, 8 }, new[] { -6, 12 }, new[] { 14, 4 } })
                    {
                        g.FillEllipse(azul, cx + q[0] - 6, cy + q[1] - 5, 12, 10);
                        g.FillEllipse(vena, cx + q[0] - 2, cy + q[1] - 2, 3, 3);
                    }
                using (var olor = new Pen(C(200, 110, 190, 60), 2.5f))
                    for (int i = 0; i < 3; i++)
                    {
                        float ox = cx - 14 + i * 14, f = fase * 2 + i;
                        g.DrawBezier(olor, ox, cy - r - 6, ox + 8 * (float)Math.Sin(f), cy - r - 16, ox - 8 * (float)Math.Sin(f), cy - r - 26, ox, cy - r - 36);
                    }
            }
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(255, 255, 255));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // mantel de pizzería a cuadros
            using (var roja = new SolidBrush(C(110, 220, 40, 40)))
            {
                for (int x = 0; x < W; x += 40) g.FillRectangle(roja, x, 52, 20, H - 52);
                for (int y = 52; y < H; y += 40) g.FillRectangle(roja, 0, y, W, 20);
            }
            var rn = new Random(21);
            for (int i = 0; i < 5; i++) { int a = rn.Next(20, 390), b = rn.Next(70, 300), c = rn.Next(0, 360); Trozo(g, a, b, 16, c); }
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 16))
            {
                using (var b = new SolidBrush(C(215, 255, 255, 255))) g.FillPath(b, pan);
                using (var pen = new Pen(C(20, 20, 20), 2.5f)) g.DrawPath(pen, pan);
            }
            // la ventana de Paint
            int px = 410, py = 58, pw = W - 418, ph = 214;
            using (var b = new SolidBrush(C(90, 0, 0, 0))) g.FillRectangle(b, px + 5, py + 5, pw, ph);
            using (var b = new SolidBrush(C(212, 208, 200))) g.FillRectangle(b, px, py, pw, ph);
            Degradado(g, px, py, pw, 18, C(10, 36, 106), C(166, 202, 240), 0);
            using (var f = FntP("Tahoma", 8, FontStyle.Bold)) g.DrawString("kevin.png - Paint", f, Brushes.White, px + 20, py + 2);
            Trozo(g, px + 10, py + 9, 12, 180);
            var simb = new[] { "_", "□", "x" };
            for (int bi = 0; bi < 3; bi++)
            {
                int bx = px + pw - 50 + bi * 16;
                using (var b = new SolidBrush(C(212, 208, 200))) g.FillRectangle(b, bx, py + 3, 14, 12);
                using (var pen = new Pen(C(64, 64, 64), 1)) g.DrawRectangle(pen, bx, py + 3, 14, 12);
                using (var f = FntP("Tahoma", 7, FontStyle.Bold)) g.DrawString(simb[bi], f, Brushes.Black, bx + 2, py + 1);
            }
            using (var f = FntP("Tahoma", 7)) g.DrawString("Archivo   Edición   Ver   Imagen   Colores   Ayuda", f, Brushes.Black, px + 4, py + 19);
            g.FillRectangle(Brushes.White, 414, 90, 334, 172);
            using (var pen = new Pen(C(128, 128, 128), 1)) g.DrawRectangle(pen, 413, 89, 335, 173);
            var pal = new[] { C(0, 0, 0), C(70, 200, 40), C(30, 100, 240), C(255, 110, 200), C(255, 206, 84), C(206, 40, 40), C(128, 128, 128), C(255, 255, 255), C(128, 0, 0), C(128, 128, 0), C(0, 128, 0), C(0, 128, 128), C(0, 0, 128), C(128, 0, 128) };
            for (int i = 0; i < pal.Length; i++)
            {
                using (var b = new SolidBrush(pal[i])) g.FillRectangle(b, 416 + i * 14, 264, 12, 6);
                using (var pen = new Pen(C(90, 90, 90), 1)) g.DrawRectangle(pen, 416 + i * 14, 264, 12, 6);
            }
            using (var pen = new Pen(C(20, 20, 20), 2)) g.DrawRectangle(pen, px, py, pw, ph);
            // barra de arriba verde Kevin con franjas rosa y azul
            using (var b = new SolidBrush(C(70, 200, 40))) g.FillRectangle(b, 0, 0, W, 52);
            using (var b = new SolidBrush(C(255, 110, 200))) g.FillRectangle(b, 0, 46, W, 3);
            using (var b = new SolidBrush(C(30, 100, 240))) g.FillRectangle(b, 0, 49, W, 3);
            using (var b = new SolidBrush(C(20, 20, 20))) g.FillRectangle(b, 0, 52, W, 2);
            Trozo(g, 505, 27, 26, 200);

            P.PintarActores(g);
            Encima(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Encima(Graphics g)
        {
            Pizza(g, PizzaX, PizzaY, PizzaR, trozos, queso);
            if (trozos <= 0 && (Environment.TickCount / 400) % 2 == 0)
            {
                TextoContorno(g, "PIZZA EN", "Comic Sans MS", 11, PizzaX - 30, PizzaY - 18, C(255, 110, 200), 3);
                TextoContorno(g, "CAMINO...", "Comic Sans MS", 11, PizzaX - 32, PizzaY - 2, C(255, 110, 200), 3);
            }
            // rabia: el lienzo se pone rojo y el borde arde
            if (fxPz > 0)
            {
                int al = (int)(Math.Min(1.0, fxPz / 20.0) * (60 + Math.Sin(fase * 3) * 30));
                al = Math.Max(0, al);
                using (var b = new SolidBrush(C(al, 230, 30, 0))) g.FillRectangle(b, 414, 90, 334, 172);
                using (var pen = new Pen(C(Math.Min(255, al * 3), 255, 140, 0), 4)) g.DrawRectangle(pen, 412, 88, 338, 176);
            }
            // trozos de pizza (o brasas) cayendo
            foreach (var t in lluvia.ToArray())
            {
                if (t.Fuego) using (var b = new SolidBrush(C(200, 255, 120 + (t.A % 100), 0))) g.FillEllipse(b, (float)t.X, (float)t.Y, 6, 9);
                else Trozo(g, (float)t.X, (float)t.Y, 18, t.A);
            }
            // el grito: DON'T TOUCH MY PIZZA!
            if (grTxt != null)
            {
                int q = 30 - grT; float esc = q < 4 ? 0.4f + q * 0.2f : 1f;
                int al = Math.Min(255, grT * 20);
                var st = g.Save(); g.TranslateTransform(580 + Rnd.Next(-3, 4), 120 + Rnd.Next(-2, 3)); g.RotateTransform(-6); g.ScaleTransform(esc, esc);
                float tw = AnchoTexto(grTxt, "Impact", 30);
                TextoColor(g, grTxt, "Impact", 30, -tw / 2, -20, C(al, 230, 30, 30), C(al, 255, 255, 255), 8);
                g.Restore(st);
            }
            // pizzas comidas, trozos que quedan y barra de enfado
            TextoContorno(g, "PIZZAS: " + comidas, "Comic Sans MS", 13, 16, 278, C(70, 200, 40), 4);
            for (int i = 0; i < 8; i++)
            {
                if (i < trozos) Trozo(g, 134 + i * 14, 293, 12, 180);
                else using (var pen = new Pen(C(120, 60, 60, 60), 1)) g.DrawPolygon(pen, new[] { new PointF(134 + i * 14, 286), new PointF(128 + i * 14, 299), new PointF(140 + i * 14, 299) });
            }
            TextoContorno(g, "ENFADO", "Comic Sans MS", 11, 250, 281, C(230, 40, 40), 3);
            g.FillRectangle(Brushes.White, 310, 285, 86, 12);
            if (enfado > 0)
            {
                var colE = fxPz > 0 ? (((int)(fase * 2)) % 2 == 0 ? C(255, 140, 0) : C(230, 30, 30)) : C(230, 40, 40);
                using (var b = new SolidBrush(colE)) g.FillRectangle(b, 310, 285, (int)(86 * enfado / 100), 12);
            }
            using (var pen = new Pen(C(20, 20, 20), 2)) g.DrawRectangle(pen, 310, 285, 86, 12);
        }

        // bocadillo de cómic dibujado con rotulador, con piquito hacia Kevin
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X, y = bb.Y, w = bb.Width, h = bb.Height;
            using (var r = RutaRedonda(x, y, w, h, 14))
            {
                using (var s = RutaRedonda(x + 4, y + 4, w, h, 14)) using (var b = new SolidBrush(C(120, 255, 110, 200))) g.FillPath(b, s);
                g.FillPath(Brushes.White, r);
                var pk = new[] { new PointF(x + w * 0.70f, y + 2), new PointF(x + w * 0.80f, y - 13), new PointF(x + w * 0.80f, y + 2) };
                g.FillPolygon(Brushes.White, pk);
                using (var tinta = new Pen(C(20, 20, 20), 2.5f) { LineJoin = LineJoin.Round }) { g.DrawPath(tinta, r); g.DrawLines(tinta, pk); }
                g.FillRectangle(Brushes.White, x + w * 0.705f, y - 1, w * 0.09f, 4);
            }
            Trozo(g, x + w - 12, y + h - 10, 12, 200);
        }

        public override float MargenBoton => 3;
        public override float SombraBoton => 3;
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(70, 200, 40) : C(255, 255, 255));
            using (var sh = RutaRedonda(3 * Z, 3 * Z, W - 5 * Z, H - 5 * Z, 8 * Z)) using (var br = new SolidBrush(enBarra ? C(30, 100, 240) : C(255, 110, 200))) g.FillPath(br, sh);
            using (var r = RutaRedonda(1 * Z, 1 * Z, W - 5 * Z, H - 5 * Z, 8 * Z))
            {
                using (var br = new SolidBrush(hover ? C(70, 200, 40) : C(255, 255, 255))) g.FillPath(br, r);
                using (var pen = new Pen(C(20, 20, 20), 2 * Z)) g.DrawPath(pen, r);
            }
            var rt = HuecoBoton(b);
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var neg = new SolidBrush(C(20, 20, 20)))
            {
                if (hover)
                {
                    g.DrawString(b.Text, b.Font, neg, Corrido(rt, 1.5f * Z, 1.5f * Z), fmt);
                    g.DrawString(b.Text, b.Font, Brushes.White, rt, fmt);
                }
                else g.DrawString(b.Text, b.Font, neg, rt, fmt);
            }
            return true;
        }

        // ================= comportamiento =================
        void Grande(string pose, int ms)
        {
            if (!P.Actores.TryGetValue("V", out var a)) return;
            a.Rect = PzLienzo; a.Llenar = true;
            P.ActorPose("V", pose, ms);
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            // con las apps de oficina, a veces se sienta a trabajar... y se cae de la silla
            if (Array.IndexOf(Oficina, b.Nombre) >= 0 && Rnd.Next(3) == 0) { P.ActorPose("V", "trabajo", 3100); Decir(Azar(K.L("Trabajo"))); }
            else Comer(linea);
        }
        public override void AbreWeb(BotonDef b) => Decir($"¡No tienes {b.Nombre}! Te abro la web. Mientras carga, me como un trozo. *ÑAM.*");
        public override void NoEncontrada(BotonDef b) { P.ActorPose("V", "sudor", 2000); Decir($"¡No encuentro {b.Nombre}! ...¿Alguien lo ha tocado? ¿Como a mi pizza? *Suda.*"); }

        void Comer(string linea)
        {
            if (trozos <= 0) { Decir(linea + " (Kevin mira el plato vacío. La pizza nueva está en camino.)"); return; }
            trozos--; Sonido("nam");
            P.NuevoFlotante("ÑAM", PizzaX - 22, PizzaY - 50, C(70, 200, 40), 22, "Comic Sans MS");
            if (trozos <= 0)
            {
                comidas++; reparto = 50;
                P.ActorPose("V", "feliz", 1500);
                Decir(linea + " ...¡Y se acabó la pizza! *Llama al repartidor.*");
            }
            else
            {
                if (Rnd.Next(3) == 0) P.ActorPose("V", "chulo", 1400);
                Decir(linea);
            }
            Invalidar();
        }

        // tocar la pizza
        static bool EnPizza(PointF p) => Math.Pow(p.X - PizzaX, 2) + Math.Pow(p.Y - PizzaY, 2) <= Math.Pow(PizzaR + 8, 2);
        public override bool Pulsable(PointF p) => !P.Ocupado && EnPizza(p);
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (b == MouseButtons.Left && !P.Ocupado && EnPizza(p)) { Tocar(); return true; }
            return false;
        }
        void Tocar()
        {
            if (P.Ocupado) return;
            if (queso)
            {
                // quitar el queso azul es lo único que se le puede hacer a su pizza
                queso = false; if (P.Actores.TryGetValue("V", out var a)) a.Base = "main";
                Sonido("pop"); P.ActorPose("V", "feliz", 1800);
                P.NuevoFlotante("¡GRACIAS!", PizzaX - 40, PizzaY - 52, C(255, 110, 200), 18, "Comic Sans MS");
                Decir(Azar(new[] { "¡Gracias! ¡Fuera queso azul! Huele fatal, de verdad. Puedes... no, no puedes tocar la pizza. Pero gracias.", "*Respira hondo.* ¡Aire limpio! Eres de los buenos. Pero la pizza sigue sin tocarse.", "¡Me has salvado! El queso azul es mi enemigo mortal. Bueno, el segundo. El primero es el que toca mi pizza." }));
                Invalidar(); return;
            }
            enfado = Math.Min(100, enfado + 38);
            // el grito grande (en el segundo aviso no: ese GIF ya lleva su propio texto)
            if (enfado >= 60 && enfado < 100) grTxt = null; else { grTxt = "DON'T TOUCH MY PIZZA!"; grT = 30; }
            if (enfado >= 100)
            {
                fxPz = 80; Sonido("grito"); Sacudidor.Sacudir(16);
                P.ActorPose("V", "motosierra", 1700);
                DecirFijo(Azar(K.L("Rabia")));
            }
            else if (enfado >= 60)
            {
                Sonido("grr"); Sacudidor.Sacudir(6); P.ActorPose("V", "muerde", 2600); P.ActorGolpe("V");
                Decir(Azar(K.L("Toque2")));
            }
            else
            {
                Sonido("grr"); P.ActorPose("V", "arma", 2400);
                Decir(Azar(K.L("Toque1")));
            }
            Invalidar();
        }

        public override void ClicActor(string id)
        {
            int r = Rnd.Next(100);
            if (r < 4)
            {
                Sonido("baile"); Grande("unicornio", 6000);
                Decir("*Se sube a un unicornio y cabalga por el arcoíris.* ¡ADIÓS, MUNDO! ...vuelvo en seis segundos.");
            }
            else if (r < 34)
            {
                Sonido("baile"); P.ActorPose("V", "baile", 4300);
                var cols = new[] { C(70, 200, 40), C(30, 100, 240), C(255, 110, 200), C(70, 200, 40) };
                for (int i = 0; i < 4; i++) P.NuevoFlotante(Azar(new[] { "♪", "♫" }), 520 + i * 50, 96 + Rnd.Next(40), cols[i], 22, "Segoe UI Symbol");
                Decir(Azar(new[] { "*Baila como en 2010.* ¡Mira qué pasos!", "*Baila.* ¡Esto es lo que hago cuando nadie toca mi pizza!", "*Baila sin ritmo pero con muchas ganas.*" }));
            }
            else if (r < 52)
            {
                P.ActorPose("V", "micro", 5000);
                for (int i = 0; i < 3; i++) P.NuevoFlotante("♪", 540 + i * 60, 100 + Rnd.Next(30), C(255, 110, 200), 22, "Segoe UI Symbol");
                Decir(Azar(new[] { "*Coge un micro.* ¡Esta va por todos los que NO tocan mi pizza!", "*Canta con chaqueta y todo.* Don't touch my pizza~ ♪", "¡Un, dos, un, dos! *Golpea el micro.* ¿Se oye? ¡NO TOQUÉIS MI PIZZA!" }));
            }
            else if (r < 66) { P.ActorPose("V", "feliz", 1500); Decir(Azar(new[] { "¡YAAAY!", "¡Hola! ¡Hola! ¡HOLA!", "*Levanta los brazos.* ¡SOY FELIZ! Tengo pizza." })); }
            else if (r < 76) { P.ActorPose("V", "piensa", 2600); Decir(Azar(new[] { "*Piensa.* ¿Y si la pizza fuera de mermelada? ...no. Eso es un crimen.", "*Piensa muy fuerte.* ...se me ha olvidado lo que pensaba. Algo de pizza.", "Hmm. ¿Tú tienes cara de tocar pizzas ajenas? *Te mira entrecerrando los ojos.*" })); }
            else { P.ActorPose("V", "chulo", 1600); Decir(Azar(K.Clic)); }
            Invalidar();
        }

        bool Queso()
        {
            if (queso || trozos <= 0) return false;
            queso = true; Sonido("grr");
            if (P.Actores.TryGetValue("V", out var a)) { a.Base = "sudor"; P.ActorPose("V", "grita", 1600); }
            Decir(Azar(new[] { "¡¿QUIÉN HA PUESTO QUESO AZUL EN MI PIZZA?! ¡Huele fatal! (haz clic en la pizza para quitarlo)", "*Huele.* ...¡PUAJ! ¡QUESO AZUL! Quítalo, quítalo, quítalo. (clic en la pizza)", "No me gusta el queso azul porque huele muy mal. ¡Y ahora está EN MI PIZZA! (clic en la pizza para quitarlo)" }), "serio");
            Invalidar(); return true;
        }

        public override void Idle(int r)
        {
            if (r < 52 && !queso && fxPz <= 0) { if (!Queso()) Decir(Azar(K.Idle)); }
            else if (r < 62) { P.ActorPose("V", "mermelada", 2700); Decir(Azar(new[] { "*Saca un bote de mermelada.* Esta tampoco se toca. Ni la pizza ni la mermelada.", "*Abraza su mermelada.* Don't touch my jelly. Es la regla número tres.", "Mermelada de fresa. Mía. Como todo lo que está en este Paint." })); }
            else if (r < 70) { P.ActorPose("V", "piensa", 2600); Decir(Azar(K.Idle)); }
            else if (r < 76) { Sonido("baile"); P.ActorPose("V", "baile", 4300); Decir("*Se pone a bailar solo.* ¡Nadie me mira! ...tú me miras. Da igual."); }
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            fase += 0.14f;
            bool hay = false;
            P.Actores.TryGetValue("V", out var a);
            // vuelve a su sitio después del fuego o del unicornio
            if (a != null && a.Llenar && a.Pose != "fuego" && a.Pose != "unicornio") { a.Rect = PzRect; a.Llenar = false; hay = true; }
            if (enfado > 0 && fxPz <= 0) { enfado = Math.Max(0.0, enfado - 0.3); hay = true; }
            if (fxPz > 0)
            {
                fxPz--; hay = true;
                if (fxPz == 52) { Grande("fuego", 2600); Sonido("grr"); }
                if (fxPz % 10 == 0) Sacudidor.Sacudir(5);
                if (fxPz % 3 == 0) lluvia.Add(new Gota { X = Rnd.Next(420, 740), Y = 70.0, V = 2.5 + Rnd.NextDouble() * 3, A = Rnd.Next(0, 360), Fuego = true });
                if (fxPz == 0) enfado = 45;
            }
            if (reparto > 0)
            {
                reparto--;
                if (reparto == 0)
                {
                    trozos = 8; Sonido("ding"); P.ActorPose("V", "feliz", 1600);
                    for (int i = 0; i < 8; i++) lluvia.Add(new Gota { X = Rnd.Next(420, 740), Y = 60.0 - Rnd.Next(0, 40), V = 2 + Rnd.NextDouble() * 2, A = Rnd.Next(0, 360), Fuego = false });
                    if (!P.Discutiendo) Decir(Azar(new[] { "*Ding dong.* ¡¡PIZZA NUEVA!! *La abraza.* Hola, preciosa.", "*Ding dong.* ¡Ha llegado el repartidor! Ocho trozos. Todos míos.", "*Ding dong.* ¡PIZZA! ...que nadie se acerque. Ni tú." }), "abiertos");
                }
                hay = true;
            }
            for (int i = lluvia.Count - 1; i >= 0; i--) { var t = lluvia[i]; t.Y += t.V; t.A += 7; hay = true; if (t.Y > 270) lluvia.RemoveAt(i); }
            if (grTxt != null) { grT--; hay = true; if (grT <= 0) grTxt = null; }
            if (queso) hay = true;
            if (hay) P.InvalidarEscena();
        }

        // ===== Transicion-Pizza: Paint, la pizza dibujada, DON'T TOUCH MY PIZZA, fuego y el cartel final =====
        class Recurso : IDisposable { public Action F; public void Dispose() { F?.Invoke(); } }
        System.Windows.Media.MediaPlayer pzMusica;
        public override bool Intro(string msg)
        {
            var canta = Img(@"skins\kevin\canta.gif"); var fuego = Img(@"skins\kevin\fuego.gif"); var feliz = Img(@"skins\kevin\feliz_t.gif");
            var iC = GifInfo(canta); var iF = GifInfo(fuego); var iH = GifInfo(feliz);
            foreach (var im in new[] { canta, fuego, feliz }) if (im != null) P.IRecursos.Add(im);
            var r = new Random(8);
            var ll = new List<Gota>();
            for (int i = 0; i < 18; i++) { var t = new Gota(); t.X = r.Next(0, 760); t.Y = r.Next(0, 30); t.V = 6 + r.Next(0, 6); t.A = r.Next(0, 360); ll.Add(t); }
            pzMusica = null;
            P.IRecursos.Add(new Recurso { F = () => { pzMusica = null; } });
            var pal = new[] { ("DON'T", 18, C(70, 200, 40), 56f), ("TOUCH", 24, C(30, 100, 240), 56f), ("MY", 30, C(255, 110, 200), 56f), ("PIZZA", 36, C(230, 40, 40), 56f) };
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = p * 45;
                if (p < 16)
                {
                    g.Clear(C(0, 128, 128));
                    double e = Math.Min(1.0, (p + 1) / 6.0); e = 1 - Math.Pow(1 - e, 3);
                    float pw = (float)(520 * e), ph = (float)(250 * e), px = W / 2f - pw / 2, py = H / 2f - ph / 2;
                    using (var b = new SolidBrush(C(212, 208, 200))) g.FillRectangle(b, px, py, pw, ph);
                    if (e > 0.9)
                    {
                        Degradado(g, px, py, pw, 20, C(10, 36, 106), C(166, 202, 240), 0);
                        using (var f = FntP("Tahoma", 9, FontStyle.Bold)) g.DrawString("kevin.png - Paint", f, Brushes.White, px + 6, py + 3);
                        g.FillRectangle(Brushes.White, px + 6, py + 26, pw - 12, ph - 32);
                        float cx = W / 2f, cy = py + 26 + (ph - 32) / 2, rr = 70;
                        float ang = Math.Min(360, Math.Max(0, (p - 5) * 40));
                        if (ang >= 360) Pizza(g, cx, cy, rr, 8, false);
                        else if (ang > 0)
                        {
                            using (var pen = new Pen(C(20, 20, 20), 4)) g.DrawArc(pen, cx - rr, cy - rr, 2 * rr, 2 * rr, -90, ang);
                            double an = (-90 + ang) * Math.PI / 180; float lx = (float)(cx + Math.Cos(an) * rr), ly = (float)(cy + Math.Sin(an) * rr);
                            var st = g.Save(); g.TranslateTransform(lx, ly); g.RotateTransform(-40);
                            using (var b = new SolidBrush(C(255, 200, 40))) g.FillRectangle(b, 0, -5, 46, 10);
                            using (var b = new SolidBrush(C(255, 140, 160))) g.FillRectangle(b, 46, -5, 10, 10);
                            using (var b = new SolidBrush(C(240, 210, 160))) g.FillPolygon(b, new[] { new PointF(0, -5), new PointF(0, 5), new PointF(-12, 0) });
                            g.Restore(st);
                        }
                        using (var f = FntP("Comic Sans MS", 11, FontStyle.Bold)) using (var b = new SolidBrush(C(30, 100, 240))) g.DrawString("nyanwolf presenta...", f, b, px + 14, py + 30);
                    }
                }
                else if (p < 48)
                {
                    g.Clear(Color.White);
                    foreach (var t in ll) { double y = (p - 16 - t.Y) * t.V - 30; if (y > -30 && y < H + 30) Trozo(g, (float)t.X, (float)y, 26, t.A + p * 9); }
                    if (canta != null)
                    {
                        GifFrame(canta, iC, ms);
                        float kh = H * 0.98f, kw = canta.Width * kh / canta.Height;
                        g.DrawImage(canta, W - kw + 30, H - kh, kw, kh);
                    }
                    int sx = 0, sy = 0;
                    if (p < 42 && ((p - 18) % 6) < 2 && p >= 18) { sx = Rnd.Next(-8, 9); sy = Rnd.Next(-6, 7); }
                    for (int i = 0; i < 4; i++)
                    {
                        int q = p - pal[i].Item2; if (q < 0) continue;
                        float esc = q < 3 ? 2.2f - q * 0.4f : 1f;
                        var st = g.Save(); g.TranslateTransform(40 + sx + i * 6, 30 + i * 66 + sy); g.RotateTransform(-4); g.ScaleTransform(esc, esc);
                        TextoColor(g, pal[i].Item1, "Impact", 56, 0, 0, pal[i].Item3, C(20, 20, 20), 10);
                        g.Restore(st);
                    }
                }
                else if (p < 76)
                {
                    g.Clear(C(40, 0, 0));
                    if (fuego != null)
                    {
                        GifFrame(fuego, iF, (p - 48) * 45);
                        float s = Math.Max((float)W / fuego.Width, (float)H / fuego.Height) * 1.04f, fw = fuego.Width * s, fh = fuego.Height * s;
                        g.DrawImage(fuego, W / 2f - fw / 2 + Rnd.Next(-4, 5), H / 2f - fh / 2 + Rnd.Next(-4, 5), fw, fh);
                    }
                    if (p % 4 < 3)
                    {
                        const string txt = "¡¡NO TOQUES MI PIZZA!!"; float tw = AnchoTexto(txt, "Impact", 44);
                        TextoColor(g, txt, "Impact", 44, W / 2f - tw / 2 + Rnd.Next(-3, 4), H - 74, C(255, 230, 60), C(20, 0, 0), 9);
                    }
                }
                else
                {
                    g.Clear(Color.White);
                    var arco = new[] { C(255, 40, 40), C(255, 150, 30), C(255, 225, 50), C(90, 210, 80), C(40, 140, 255), C(140, 70, 220) };
                    for (int i = 0; i < arco.Length; i++)
                    {
                        var pts = new List<PointF>();
                        for (int x = 0; x <= W; x += 20) pts.Add(new PointF(x, (float)(150 + i * 16 + Math.Sin(x / 60.0 + p * 0.5) * 8)));
                        using (var pen = new Pen(arco[i], 16)) g.DrawLines(pen, pts.ToArray());
                    }
                    foreach (var t in ll)
                    {
                        double a = t.A + p * 6;
                        float rx = (float)(W * 0.68 + Math.Cos((t.A + p * 5) * Math.PI / 180) * (150 + t.Y * 3)), ry = (float)(H * 0.5 + Math.Sin((t.A + p * 5) * Math.PI / 180) * (90 + t.Y));
                        Trozo(g, rx, ry, 22, (float)a);
                    }
                    if (feliz != null)
                    {
                        GifFrame(feliz, iH, (p - 76) * 45);
                        float kh = H * 0.95f, kw = feliz.Width * kh / feliz.Height, kx = W * 0.68f - kw / 2;
                        g.DrawImage(feliz, kx, H - kh, kw, kh);
                    }
                    var cols = new[] { C(70, 200, 40), C(30, 100, 240), C(255, 110, 200), C(255, 206, 84), C(230, 40, 40) };
                    for (int i = 0; i < 5; i++)
                    {
                        int q = p - 78 - i * 2; if (q < 0) continue;
                        double by = 40 - Math.Max(0, 30 - q * 8) - Math.Abs(Math.Sin((p + i) * 0.6)) * 6;
                        TextoColor(g, "KEVIN"[i].ToString(), "Comic Sans MS", 72, 30 + i * 62, (float)by, cols[i], C(20, 20, 20), 10);
                    }
                    if (p >= 90) TextoColor(g, "don't touch my pizza  ·  nyanwolf", "Comic Sans MS", 16, 34, H - 56, C(20, 20, 20), C(255, 255, 255), 6);
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1 && App.Sonido && !Musica.Sonando) PzPolka();
                if (p == 18 || p == 24 || p == 30 || p == 36) Sonido("nam");
                if (p == 48) Sonido("grito");
                if (p == 76) Sonido("ding");
                if (p >= 100 && pzMusica != null)
                {
                    try { pzMusica.Volume *= 0.72; if (p >= 111) { pzMusica.Stop(); pzMusica = null; } } catch { }
                }
                if (p > 106) ov.Top -= (int)(ov.Height / 5);
            };
            P.IntroOverlay(112, pintar, alTick, msg);
            return true;
        }
        // Sonido 'polka' guardando el reproductor para apagarlo poco a poco
        void PzPolka()
        {
            try
            {
                if (!K.Dic("Sonidos").TryGetValue("polka", out var lista)) return;
                var mp = new System.Windows.Media.MediaPlayer();
                mp.Open(new Uri(App.Ruta(Azar(D.Lista(lista))))); mp.Volume = Math.Max(0.0, Math.Min(1.0, App.Aj.Volumen / 100.0)); mp.Play();
                pzMusica = mp; P.IReproductores.Add(mp);
                P.IRecursos.Add(new Recurso { F = () => { try { mp.Stop(); mp.Close(); } catch { } } });
            }
            catch (Exception ex) { App.Log("polka", ex); }
        }
        public override void AlSaltarIntro() { Sonidos.Callar(); pzMusica = null; }
    }
}
