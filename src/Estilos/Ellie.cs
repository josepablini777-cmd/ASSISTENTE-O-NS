// c00lgui (Estilo 'corrupta'): Ellie Velázquez, self insert de Ale. La barra GLITCH es su rabia; al 100 % entra en MODO GLITCH.
// Natillas que la calman, teletransportes e invisibilidad. (La intro "Transicion-Ellie" queda fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("corrupta")]
    public class Ellie : Estilo
    {
        const int TClic = 17, TApp = -4, TGlitch = 7000, TNatillas = 15000, TTele = 6000, TInvisible = 3500, Casa = 614, OtroSitio = 540;
        const double TSilencio = 0.4;

        class Bloque { public double X, Y; public int W, H, T; public Color C; }
        double rabia; bool glitch; int glitchHasta, veces, natillas, natHasta, teleHasta, invHasta, fx, ultimoSilencio, acc;
        List<Bloque> bloques = new List<Bloque>();
        Image fondo, selfie, rojo, cian;
        static readonly Color[] ColsB = { C(255, 40, 80), C(90, 230, 255), C(255, 230, 60), C(150, 80, 255), C(90, 255, 140), C(255, 120, 200) };

        public override void Entrar()
        {
            rabia = 0; glitch = false; glitchHasta = 0; veces = 0; natillas = 0; natHasta = 0; teleHasta = 0; invHasta = 0; fx = 0; ultimoSilencio = 0; acc = 0;
            bloques.Clear();
            fondo = Img(K.S("FondoImg")); selfie = Img(K.S("Selfie"));
        }
        public override void Salir()
        {
            Sacudidor.Parar();
            foreach (var i in new[] { fondo, selfie, rojo, cian }) i?.Dispose();
            fondo = selfie = rojo = cian = null;
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.Clear(C(16, 6, 16));
            ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.5f);
            Degradado(g, 0, 0, 420, H, C(230, 18, 6, 18), C(170, 18, 6, 18), 0);
            Degradado(g, 420, 0, 70, H, C(170, 18, 6, 18), C(0, 18, 6, 18), 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (selfie != null) Polaroid(g, selfie, 446, 70, 86, -7);
            using (var br = new SolidBrush(C(245, 10, 4, 10))) g.FillRectangle(br, 0, 0, W, 52);
            using (var br = new SolidBrush(C(90, 230, 255))) g.FillRectangle(br, 0, 54, W, 2);
            using (var br = new SolidBrush(C(255, 92, 170))) g.FillRectangle(br, 0, 52, W, 2);
            var rn = new Random(3); var cols = new[] { C(255, 40, 80), C(90, 230, 255), C(255, 230, 60), C(150, 80, 255) };
            for (int i = 0; i < 14; i++) using (var br = new SolidBrush(cols[rn.Next(4)])) g.FillRectangle(br, (float)rn.Next(446, 528), (float)rn.Next(6, 46), (float)rn.Next(4, 16), (float)rn.Next(3, 7));

            P.PintarActores(g);
            int ahora = Environment.TickCount;
            double rab = rabia; bool glt = glitch;
            if (glt)
            {
                double pulso = App.Aj.Epilepsia ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 120.0);
                using (var br = new SolidBrush(Color.FromArgb((int)(60 + 50 * pulso), 200, 0, 40))) g.FillRectangle(br, 404, 56, W - 404, H - 56);
                using (var ray = new Pen(C(40, 0, 0, 0), 1)) for (int yy = 58; yy < H; yy += 4) g.DrawLine(ray, 404, yy, W, yy);
            }
            // con rabia (o en modo glitch) Ellie se parte en rosa y cian
            if (P.Actores.TryGetValue("E", out var a) && a.Visible && (rab >= 60 || glt) && a.Imgs.TryGetValue("main", out var img) && img != null)
            {
                var r = a.Rect;
                double s = Math.Min((double)r.Width / img.Width, (double)r.Height / img.Height), iw = img.Width * s, ih = img.Height * s;
                double ix = r.X + (r.Width - iw) / 2 + a.OX, iy = r.Y + r.Height - ih + a.OY;
                if (rojo == null) { rojo = Tinta(img, C(255, 30, 90), ih); cian = Tinta(img, C(60, 230, 255), ih); }
                double sep = glt ? (App.Aj.Epilepsia ? 5 : 4 + Rnd.Next(0, 7)) : 2 + (rab - 60) / 10.0;
                double al = glt ? 0.32 : 0.3;
                ImgAlfa(g, rojo, ix - sep, iy, iw, ih, al);
                ImgAlfa(g, cian, ix + sep, iy, iw, ih, al);
            }
            // píxeles corruptos
            foreach (var bq in bloques)
                using (var br = new SolidBrush(Color.FromArgb(Math.Min(230, bq.T * 18), bq.C.R, bq.C.G, bq.C.B))) g.FillRectangle(br, (float)bq.X, (float)bq.Y, bq.W, bq.H);
            if (glt)
            {
                float tx = AnchoTexto("MODO GLITCH 100%", "Arial Black", 20); int jit = App.Aj.Epilepsia ? 0 : Rnd.Next(-3, 4);
                TextoContorno(g, "MODO GLITCH 100%", "Arial Black", 20, 590 - tx / 2 + jit, 62, C(255, 60, 100), 4);
            }
            // abajo a la izquierda: la barra GLITCH
            TextoContorno(g, "GLITCH", "Arial Black", 13, 16, 278, C(255, 92, 170), 3);
            int bx = 92, by = 281, bw = 200;
            using (var br = new SolidBrush(C(40, 10, 30))) g.FillRectangle(br, bx, by, bw, 13);
            var colB = glt ? C(255, 40, 80) : rab >= 60 ? C(255, 92, 170) : C(90, 230, 255);
            using (var br = new SolidBrush(colB)) g.FillRectangle(br, bx, by, (int)(bw * rab / 100.0), 13);
            using (var pen = new Pen(C(255, 92, 170), 1.5f)) g.DrawRectangle(pen, bx, by, bw, 13);
            TextoContorno(g, glt ? "100% !!" : (int)rab + "%", "Arial Black", 11, bx + bw + 8, 279, C(255, 236, 244), 3);
            TextoContorno(g, "NATILLAS: " + natillas, "Arial Black", 10, 300, 300, C(255, 214, 90), 3);

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // caja oscura con borde rosa y una copia cian desplazada (efecto glitch)
        void Burbuja(Graphics g)
        {
            var b = K.Burbuja; if (b.IsEmpty) return;
            float x = b.X - 6, y = b.Y - 4, w = b.Width + 12, h = b.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var r = RutaRedonda(x + 2, y + 2, w, h, 6)) using (var pen = new Pen(C(200, 90, 230, 255), 2)) g.DrawPath(pen, r);
            using (var r = RutaRedonda(x, y, w, h, 6))
            {
                using (var br = new SolidBrush(C(230, 26, 8, 24))) g.FillPath(br, r);
                using (var pen = new Pen(C(255, 92, 170), 2)) g.DrawPath(pen, r);
            }
        }

        // botón oscuro con borde rosa; al pasar el ratón, el texto se parte en rosa y cian
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(10, 4, 10) : C(18, 7, 18));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 5 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(120, 24, 74) : C(34, 12, 32))) g.FillPath(br, rr);
                using (var pen = new Pen(C(255, 92, 170), 1.6f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                if (hover)
                {
                    using (var br = new SolidBrush(C(90, 230, 255))) g.DrawString(b.Text, b.Font, br, new RectangleF(-1.5f * Z, 0, W, H), fmt);
                    using (var br = new SolidBrush(C(255, 40, 90))) g.DrawString(b.Text, b.Font, br, new RectangleF(1.5f * Z, 0, W, H), fmt);
                }
                using (var br = new SolidBrush(C(255, 236, 244))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            }
            return true;
        }

        static void Polaroid(Graphics g, Image img, float x, float y, float w, float ang)
        {
            var st = g.Save(); g.TranslateTransform(x + w / 2, y + w * 0.55f); g.RotateTransform(ang);
            float h = w * 1.12f;
            using (var br = new SolidBrush(C(60, 120, 20, 40))) g.FillRectangle(br, -w / 2 + 4, -h / 2 + 5, w, h);
            g.FillRectangle(Brushes.White, -w / 2, -h / 2, w, h);
            float m = w * 0.07f, lado = w - 2 * m;
            g.DrawImage(img, -w / 2 + m, -h / 2 + m, lado, lado);
            using (var br = new SolidBrush(C(150, 250, 226, 120))) g.FillRectangle(br, -w * 0.18f, -h / 2 - 6, w * 0.36f, 12);
            g.Restore(st);
        }
        // Imagen-Color: la silueta de la imagen en un solo color
        static Bitmap Tinta(Image img, Color col, double alto)
        {
            int ancho = Math.Max(1, (int)(img.Width * alto / img.Height));
            var b = new Bitmap(ancho, (int)alto);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                var cm = new ColorMatrix { Matrix00 = 0, Matrix11 = 0, Matrix22 = 0, Matrix40 = col.R / 255f, Matrix41 = col.G / 255f, Matrix42 = col.B / 255f };
                using (var ia = new ImageAttributes()) { ia.SetColorMatrix(cm); g.DrawImage(img, new Rectangle(0, 0, ancho, (int)alto), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia); }
            }
            return b;
        }
        static void ImgAlfa(Graphics g, Image img, double x, double y, double iw, double ih, double alfa)
        {
            if (img == null || alfa <= 0) return;
            var cm = new ColorMatrix { Matrix33 = (float)Math.Min(1.0, alfa) };
            using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(cm);
                g.DrawImage(img, new Rectangle((int)x, (int)y, (int)iw, (int)ih), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
            }
        }

        // ================= lógica =================
        void Bloques(int n, double cx, double cy, int rad)
        {
            if (App.Aj.Epilepsia) n = n / 3;
            for (int i = 0; i < n; i++)
                bloques.Add(new Bloque { X = cx + Rnd.Next(-rad, rad), Y = cy + Rnd.Next(-rad, rad), W = Rnd.Next(5, 22), H = Rnd.Next(4, 10), C = ColsB[Rnd.Next(ColsB.Length)], T = Rnd.Next(8, 22) });
        }
        (double x, double y) Centro()
        {
            if (!P.Actores.TryGetValue("E", out var a)) return (680, 170);
            return (a.Rect.X + a.Rect.Width / 2.0, a.Rect.Y + a.Rect.Height * 0.45);
        }
        void SubeRabia(double d)
        {
            rabia = Math.Max(0.0, Math.Min(100.0, rabia + d));
            if (rabia >= 100 && !glitch) EntraGlitch();
        }
        void EntraGlitch()
        {
            glitch = true; glitchHasta = Environment.TickCount + TGlitch; veces++; fx = 20;
            Sonido("boom"); Sonido("glitch"); Sacudidor.Sacudir(16);
            var c = Centro(); Bloques(40, c.x, c.y, 120);
            DecirFijo(Azar(K.L("Glitch")), null, 2500);
            Invalidar();
        }
        void FinGlitch(bool conNatillas)
        {
            glitch = false; rabia = 0; fx = 0;
            if (!conNatillas) DecirFijo(Azar(K.L("Olvida")), null, 2000);
            Invalidar();
        }
        void Pinchar()
        {
            if (glitch) { Decir("*Ni te mira. Está demasiado ocupada corrompiéndolo todo.*"); return; }
            if (P.Actores.TryGetValue("E", out var a)) { a.Temblor = 8; a.Alfa = 1f; }
            invHasta = 0;
            var c = Centro(); Bloques(6, c.x, c.y, 50);
            SubeRabia(TClic);
            if (glitch) return;
            if (rabia >= 60) { Sonido("glitch"); Decir(Azar(K.L("Enfado"))); } else Decir(Azar(K.Clic));
            Invalidar();
        }
        void Natillas()
        {
            if (P.Actores.TryGetValue("N", out var n)) n.Visible = false;
            natHasta = Environment.TickCount + TNatillas; natillas++;
            Sonido("nam"); P.NuevoFlotante("¡ÑAM!", 440, 190, C(255, 214, 90), 24, "Arial Black");
            if (glitch) FinGlitch(true); else rabia = Math.Max(0.0, rabia - 45);
            DecirFijo(Azar(K.L("Natillas")), null, 1200);
            Invalidar();
        }
        void Teleport()
        {
            if (!P.Actores.TryGetValue("E", out var a)) return;
            var c = Centro(); Bloques(14, c.x, c.y, 70);
            int x = a.Rect.X == Casa ? OtroSitio : Casa;
            a.Rect = new Rectangle(x, a.Rect.Y, a.Rect.Width, a.Rect.Height);
            teleHasta = x == Casa ? 0 : Environment.TickCount + TTele;
            c = Centro(); Bloques(14, c.x, c.y, 70);
            Sonido("tele"); P.InvalidarEscena();
        }

        public override void ClicActor(string id) { if (id == "N") Natillas(); else Pinchar(); }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            SubeRabia(TApp);
            var c = Centro(); Bloques(4, c.x, c.y, 60);
            Decir(linea); Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Saltar entre dimensiones es lo mío.");
        public override void NoEncontrada(BotonDef b) { SubeRabia(8); Decir($"¿{b.Nombre}? No existe en este universo. Y eso me pone de MUY mal humor."); }
        public override void Idle(int r)
        {
            if (glitch) { }
            else if (r < 52) { Teleport(); Decir(Azar(K.L("Teleport"))); }
            else if (r < 60) { if (P.Actores.TryGetValue("E", out var a)) a.Alfa = 0.25f; invHasta = Environment.TickCount + TInvisible; Decir(Azar(K.L("Invisible"))); }
            else if (rabia >= 50) Decir(Azar(K.L("Silencio")));
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            int ahora = Environment.TickCount; bool cambio = false;
            // el silencio la pone nerviosa: la rabia sube sola (cada paso son 50 ms)
            if (!glitch)
            {
                int antes = (int)rabia; SubeRabia(TSilencio / 20.0);
                if ((int)rabia != antes) cambio = true;
                if (rabia >= 75 && ahora - ultimoSilencio > 45000 && !P.TextoBloqueado) { ultimoSilencio = ahora; Decir(Azar(K.L("Silencio"))); }
            }
            else
            {
                if (!App.Aj.Epilepsia && Rnd.Next(3) == 0) { var c = Centro(); Bloques(3, c.x, c.y, 140); }
                if (ahora >= glitchHasta) FinGlitch(false);
                cambio = true;
            }
            if (natHasta > 0 && ahora >= natHasta) { natHasta = 0; if (P.Actores.TryGetValue("N", out var n)) n.Visible = true; cambio = true; }
            if (teleHasta > 0 && ahora >= teleHasta) Teleport();
            if (invHasta > 0 && ahora >= invHasta) { invHasta = 0; if (P.Actores.TryGetValue("E", out var a)) a.Alfa = 1f; cambio = true; }
            if (fx > 0) { fx--; cambio = true; }
            if (bloques.Count > 0) { for (int i = bloques.Count - 1; i >= 0; i--) { bloques[i].T--; if (bloques[i].T <= 0) bloques.RemoveAt(i); } cambio = true; }
            if (cambio) P.InvalidarEscena();
        }
    }
}
