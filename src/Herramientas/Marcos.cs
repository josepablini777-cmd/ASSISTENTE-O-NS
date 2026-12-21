// =====================================================================
//  MARCOS DE LAS VENTANAS SEGÚN LA SKIN (como el Frutiger Aero de SeaDrive, pero para más skins).
//  Un "marco" (Deco) dice: color de acento, color de los campos (el fondo de los cuadros de texto y las listas),
//  color del nombre de arriba, colores de los botones de gel y cómo se pinta el fondo de la ventana (Tema.Marco).
//  Se elige por el estilo de la skin (web = Aero, tele = Static Miku, clima = Weathergirl, mlg = Mikaela) o con
//  la clave "Marco" de la skin en skins.json ("aero", "miku", "clima", "mvp"; "no" = sin marco). Sin marco = como siempre.
//  Para un marco nuevo: un Deco más en Decos y su Pintar. Los dibujos son fijos (Random con semilla): no parpadean.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Exe
{
    public class Deco
    {
        public string Id;
        public Color Acento, Campo, GelBorde = Color.White, GelTxtElegido = Color.Black;
        public Color? Titulo;
        public (Color, Color) GelNormal, GelEncima, GelElegido, GelApagado;
        public Action<Graphics, float, float, float> Pintar;
        /// botones planos de dibujos animados (Static Miku): colores de relleno (uno por botón, según dónde está), borde negro gordo y sombra dura
        public Color[] Plano;
    }

    public static partial class Tema
    {
        static Deco deco; static bool decoListo;
        /// la skin tiene marco propio (Aero, Miku, tiempo, MVP): botones de gel, etiquetas transparentes, tonos desde el campo
        public static bool ConMarco { get { if (a == null) Calcular(); return deco != null; } }
        /// solo el Frutiger Aero (el editor nuevo tiene su propio aspecto Aero)
        public static bool Aero { get { if (a == null) Calcular(); return deco?.Id == "aero"; } }
        public static string MarcoId { get { if (a == null) Calcular(); return deco?.Id ?? ""; } }

        static readonly Deco DecoAero = new Deco
        {
            Id = "aero", Acento = Color.FromArgb(60, 205, 255), Campo = Color.FromArgb(8, 52, 98), GelTxtElegido = Color.FromArgb(4, 40, 74),
            GelElegido = (Color.FromArgb(190, 248, 255), Color.FromArgb(20, 170, 235)), GelApagado = (Color.FromArgb(70, 110, 150), Color.FromArgb(30, 60, 95)),
            GelEncima = (Color.FromArgb(120, 210, 255), Color.FromArgb(25, 120, 210)), GelNormal = (Color.FromArgb(80, 170, 235), Color.FromArgb(12, 78, 150)),
        };
        static readonly Deco[] Decos =
        {
            DecoAero,
            // Static Miku (la canción "static" de FLAVOR FOLEY): el plató de un programa infantil de la tele (rojo con lunares,
            // cabecera azul con raya amarilla, arcoíris, estrellas), la tele CH 03 con estática (y unos ojos que miran) y la cinta VHS
            new Deco
            {
                Id = "miku", Acento = Color.FromArgb(90, 220, 245), Campo = Color.FromArgb(34, 26, 116), Titulo = Color.FromArgb(255, 225, 50), GelBorde = Color.Black, GelTxtElegido = Color.Black,
                GelNormal = (Color.FromArgb(90, 220, 245), Color.FromArgb(90, 220, 245)), GelEncima = (Color.FromArgb(255, 255, 255), Color.FromArgb(255, 255, 255)),
                GelElegido = (Color.FromArgb(255, 225, 50), Color.FromArgb(255, 225, 50)), GelApagado = (Color.FromArgb(150, 140, 170), Color.FromArgb(150, 140, 170)),
                Plano = new[] { Color.FromArgb(90, 220, 245), Color.FromArgb(255, 225, 50), Color.FromArgb(255, 110, 200), Color.FromArgb(120, 230, 90), Color.FromArgb(255, 160, 50) },
                Pintar = PintarMiku,
            },
            // Weathergirl: el parte del tiempo (cielo azul, nubes, sol, lluvia, isobaras del mapa)
            new Deco
            {
                Id = "clima", Acento = Color.FromArgb(150, 185, 255), Campo = Color.FromArgb(20, 28, 64), Titulo = Color.White, GelTxtElegido = Color.FromArgb(24, 34, 80),
                GelNormal = (Color.FromArgb(95, 125, 225), Color.FromArgb(38, 56, 140)), GelEncima = (Color.FromArgb(140, 170, 250), Color.FromArgb(60, 85, 190)),
                GelElegido = (Color.FromArgb(255, 255, 255), Color.FromArgb(196, 212, 250)), GelApagado = (Color.FromArgb(70, 82, 125), Color.FromArgb(34, 42, 78)),
                Pintar = PintarClima,
            },
            // Mikaela (MLG): verde neón, rojo y azul de su retrato, hitmarkers, mira y "MVP"
            new Deco
            {
                Id = "mvp", Acento = Color.FromArgb(40, 255, 90), Campo = Color.FromArgb(10, 12, 26), Titulo = Color.White, GelBorde = Color.FromArgb(40, 255, 90), GelTxtElegido = Color.FromArgb(5, 30, 10),
                GelNormal = (Color.FromArgb(46, 50, 92), Color.FromArgb(16, 16, 36)), GelEncima = (Color.FromArgb(40, 120, 70), Color.FromArgb(12, 50, 28)),
                GelElegido = (Color.FromArgb(170, 255, 150), Color.FromArgb(20, 210, 60)), GelApagado = (Color.FromArgb(40, 42, 60), Color.FromArgb(20, 20, 32)),
                Pintar = PintarMvp,
            },
        };
        static Deco ElegirDeco()
        {
            Skin k = null; if (App.Panel != null) App.Skins.TryGetValue(App.Panel.SkinNombre ?? "", out k);
            if (k == null) return null;
            var m = (k.S("Marco") ?? "").ToLowerInvariant();
            if (m == "no") return null;
            if (m == "" && k.S("Aero") == "si") m = "aero";
            if (m == "") m = (k.S("Estilo") ?? "") switch { "web" => "aero", "tele" => "miku", "clima" => "clima", "mlg" => "mvp", _ => "" };
            return Decos.FirstOrDefault(d => d.Id == m);
        }

        // ---------- ayudas de dibujo ----------
        static void Degr(Graphics g, RectangleF r, Color c1, Color c2, float ang = 90f)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var br = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width, r.Height + 1), c1, c2, ang)) g.FillRectangle(br, r);
        }
        static void Brillo(Graphics g, float x, float y, float w, float h, Color c)
        {
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(x, y, w, h);
                using (var pb = new PathGradientBrush(gp) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) g.FillPath(pb, gp);
            }
        }
        static void Reflejo(Graphics g, float w, float cab)
        {
            using (var br = new LinearGradientBrush(new RectangleF(0, 0, w, cab / 2 + 1), Color.FromArgb(120, 255, 255, 255), Color.FromArgb(20, 255, 255, 255), 90f))
                g.FillRectangle(br, 0, 0, w, cab / 2);
        }

        // ---------- Static Miku ----------
        static readonly Color[] Arcoiris = { Color.FromArgb(255, 40, 40), Color.FromArgb(255, 150, 30), Color.FromArgb(255, 225, 50), Color.FromArgb(90, 210, 80), Color.FromArgb(90, 220, 245), Color.FromArgb(58, 44, 190), Color.FromArgb(230, 80, 200) };
        static void Estrella(Graphics g, float cx, float cy, float r, Color c)
        {
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++) { double an = -Math.PI / 2 + i * Math.PI / 5; float rr = i % 2 == 0 ? r : r * 0.45f; pts[i] = new PointF(cx + (float)Math.Cos(an) * rr, cy + (float)Math.Sin(an) * rr); }
            using (var br = new SolidBrush(c)) g.FillPolygon(br, pts);
        }
        /// la tele CH 03 en pequeño (en la cabecera): estática... y dos ojos que te miran desde dentro
        static void Tele(Graphics g, float tx, float ty, float tw, float th, Random rnd)
        {
            using (var pen = new Pen(Color.Black, 2))
            {
                g.DrawLine(pen, tx + tw * 0.38f, ty, tx + tw * 0.26f, ty - 7); g.DrawLine(pen, tx + tw * 0.62f, ty, tx + tw * 0.74f, ty - 7);
                using (var gp = Redondo(new RectangleF(tx, ty, tw, th), 5)) { using (var br = new SolidBrush(Color.FromArgb(90, 220, 245))) g.FillPath(br, gp); g.DrawPath(pen, gp); }
            }
            var pant = new RectangleF(tx + 4, ty + 4, tw - 16, th - 8);
            using (var br = new SolidBrush(Color.Gray))
                for (float y = pant.Y; y < pant.Bottom - 0.5f; y += 2)
                    for (float x = pant.X; x < pant.Right - 0.5f; x += 2) { int v = rnd.Next(50, 235); br.Color = Color.FromArgb(v, v, v); g.FillRectangle(br, x, y, 2, 2); }
            float ox = pant.X + pant.Width / 2, oy = pant.Y + pant.Height / 2;
            using (var br = new SolidBrush(Color.FromArgb(235, 255, 255, 255))) { g.FillEllipse(br, ox - 12, oy - 4, 10, 7); g.FillEllipse(br, ox + 2, oy - 4, 10, 7); }
            g.FillEllipse(Brushes.Black, ox - 7, oy - 2.5f, 4, 4); g.FillEllipse(Brushes.Black, ox + 7, oy - 2.5f, 4, 4);
            using (var pen = new Pen(Color.Black, 1.5f)) g.DrawRectangle(pen, pant.X, pant.Y, pant.Width, pant.Height);
            using (var br = new SolidBrush(Color.FromArgb(255, 225, 50))) g.FillEllipse(br, tx + tw - 10, ty + 6, 6, 6);
            using (var br = new SolidBrush(Color.FromArgb(255, 110, 200))) g.FillEllipse(br, tx + tw - 10, ty + 15, 6, 6);
        }

        static void PintarMiku(Graphics g, float w, float h, float cab)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            // el plató del programa infantil: rojo con lunares, como el panel (algo más oscuro, para que se lea lo de encima)
            Degr(g, new RectangleF(0, cab, w, h - cab), Color.FromArgb(200, 30, 26), Color.FromArgb(150, 18, 20));
            using (var lun = new SolidBrush(Color.FromArgb(150, 255, 95, 70)))
                for (float y = cab + 10; y < h; y += 22)
                    for (float x = ((int)((y - cab) / 22) % 2) * 11; x < w; x += 22) g.FillEllipse(lun, x, y, 7, 7);
            // un arcoíris grande que sale por abajo a la derecha
            for (int i = 0; i < Arcoiris.Length; i++)
            {
                float r = 230 - i * 16;
                using (var pen = new Pen(Color.FromArgb(130, Arcoiris[i]), 16)) g.DrawArc(pen, w - 130 - r, h + 30 - r, r * 2, r * 2, 180, 180);
            }
            // estrellitas de cartulina
            var rnd = new Random(3);
            for (int i = 0; i < 9; i++)
            {
                float x = 20 + (float)rnd.NextDouble() * (w - 40), y = cab + 20 + (float)rnd.NextDouble() * (h - cab - 60), r = 6 + (float)rnd.NextDouble() * 9;
                Estrella(g, x, y, r, i % 3 == 0 ? Color.FromArgb(150, 255, 255, 255) : Color.FromArgb(150, 255, 225, 50));
            }
            // la cinta VHS: rayas de la tele, una banda de "tracking" y el letrero de PLAY
            using (var pen = new Pen(Color.FromArgb(22, 0, 0, 0), 1)) for (float y = cab + 1; y < h; y += 3) g.DrawLine(pen, 0, y, w, y);
            float by = h * 0.8f;
            using (var br = new SolidBrush(Color.FromArgb(28, 255, 255, 255))) g.FillRectangle(br, 0, by, w, 7);
            using (var br = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                for (int i = 0; i < 40; i++) g.FillRectangle(br, (float)rnd.NextDouble() * w, by + (float)rnd.NextDouble() * 6, 6 + (float)rnd.NextDouble() * 30, 1.5f);
            // la tira de colores de abajo (como el panel)
            float bw = w / Arcoiris.Length;
            for (int i = 0; i < Arcoiris.Length; i++) using (var br = new SolidBrush(Arcoiris[i])) g.FillRectangle(br, i * bw, h - 6, bw + 1, 6);
            // cabecera: el azul del panel con su raya amarilla y una línea negra (dibujos animados: sin brillos)
            using (var br = new SolidBrush(Color.FromArgb(58, 44, 190))) g.FillRectangle(br, 0, 0, w, cab);
            using (var br = new SolidBrush(Color.FromArgb(255, 225, 50))) g.FillRectangle(br, 0, cab - 5, w, 5);
            using (var pen = new Pen(Color.Black, 2)) g.DrawLine(pen, 0, cab, w, cab);
            Tele(g, w - 112, 9, 54, 28, rnd);
            g.SmoothingMode = sm;
        }

        // ---------- Weathergirl ----------
        static void Nube(Graphics g, float x, float y, float s, int alfa)
        {
            using (var br = new SolidBrush(Color.FromArgb(alfa, 235, 240, 252)))
            {
                g.FillEllipse(br, x, y + s * 0.35f, s * 1.1f, s * 0.6f);
                g.FillEllipse(br, x + s * 0.3f, y, s * 0.8f, s * 0.8f);
                g.FillEllipse(br, x + s * 0.8f, y + s * 0.2f, s * 0.75f, s * 0.7f);
            }
        }
        static void PintarClima(Graphics g, float w, float h, float cab)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            Degr(g, new RectangleF(0, cab, w, h - cab), Color.FromArgb(62, 84, 150), Color.FromArgb(22, 30, 66));
            // el sol arriba a la derecha
            Brillo(g, w - 220, cab - 110, 300, 260, Color.FromArgb(90, 255, 215, 120));
            using (var br = new SolidBrush(Color.FromArgb(70, 255, 225, 140))) g.FillEllipse(br, w - 110, cab + 6, 60, 60);
            using (var pen = new Pen(Color.FromArgb(55, 255, 225, 140), 3))
                for (int i = 0; i < 12; i++) { double an = i * Math.PI / 6; float cx = w - 80, cy = cab + 36; g.DrawLine(pen, cx + (float)Math.Cos(an) * 40, cy + (float)Math.Sin(an) * 40, cx + (float)Math.Cos(an) * 54, cy + (float)Math.Sin(an) * 54); }
            // isobaras del mapa del tiempo
            using (var pen = new Pen(Color.FromArgb(34, 214, 224, 250), 1.5f))
                for (int i = 0; i < 6; i++)
                {
                    float r = 70 + i * 55;
                    g.DrawEllipse(pen, w * 0.18f - r, h * 0.7f - r * 0.7f, r * 2, r * 1.4f);
                }
            using (var f = G.FntP("Georgia", 11, FontStyle.Bold)) using (var br = new SolidBrush(Color.FromArgb(55, 230, 236, 250))) { g.DrawString("A", f, br, w * 0.18f - 7, h * 0.7f - 9); g.DrawString("B", f, br, w * 0.78f, h * 0.38f); }
            // nubes y lluvia
            var rnd = new Random(11);
            for (int i = 0; i < 6; i++)
            {
                float s = 40 + (float)rnd.NextDouble() * 50, x = (float)rnd.NextDouble() * (w - s), y = cab + 20 + (float)rnd.NextDouble() * (h - cab - 90);
                Nube(g, x, y, s, 38);
                if (i % 2 == 0)
                    using (var pen = new Pen(Color.FromArgb(45, 170, 200, 255), 1.5f))
                        for (int j = 0; j < 5; j++) { float gx = x + s * 0.2f + j * s * 0.18f, gy = y + s * 0.95f; g.DrawLine(pen, gx, gy, gx - 4, gy + 12); }
            }
            // cabecera: banda del telediario (azul) con reflejo y una cinta blanca abajo
            Degr(g, new RectangleF(0, 0, w, cab), Color.FromArgb(63, 91, 217), Color.FromArgb(30, 38, 92), 0f);
            Reflejo(g, w, cab);
            Nube(g, w - 190, 4, 34, 60);
            using (var br = new SolidBrush(Color.FromArgb(230, 236, 250))) g.FillRectangle(br, 0, cab - 3, w, 3);
            g.SmoothingMode = sm;
        }

        // ---------- Mikaela (MLG) ----------
        static void Girado(Graphics g, float x, float y, float ang, Action dibujo)
        {
            var st = g.Save();
            g.TranslateTransform(x, y); g.RotateTransform(ang);
            dibujo();
            g.Restore(st);
        }
        static void Dorito(Graphics g, float x, float y, float s, float ang) => Girado(g, x, y, ang, () =>
        {
            var pts = new[] { new PointF(0, -s * 0.58f), new PointF(s * 0.5f, s * 0.29f), new PointF(-s * 0.5f, s * 0.29f) };
            using (var br = new SolidBrush(Color.FromArgb(120, 240, 130, 25))) g.FillPolygon(br, pts);
            using (var pen = new Pen(Color.FromArgb(130, 160, 60, 10), 2) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pts);
            using (var br = new SolidBrush(Color.FromArgb(120, 255, 205, 90)))
                for (int i = 0; i < 5; i++) g.FillEllipse(br, -s * 0.18f + (i % 3) * s * 0.14f, -s * 0.15f + (i / 3) * s * 0.2f, 3, 3);
        });
        static void Lata(Graphics g, float x, float y, float ang) => Girado(g, x, y, ang, () =>
        {
            using (var gp = Redondo(new RectangleF(-13, -26, 26, 52), 5))
            {
                using (var br = new LinearGradientBrush(new RectangleF(-13, -26, 26, 52), Color.FromArgb(130, 60, 220, 80), Color.FromArgb(130, 10, 110, 30), 0f)) g.FillPath(br, gp);
                using (var pen = new Pen(Color.FromArgb(120, 0, 0, 0), 1.5f)) g.DrawPath(pen, gp);
            }
            using (var br = new SolidBrush(Color.FromArgb(150, 210, 215, 220))) g.FillEllipse(br, -12, -29, 24, 7);
            using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 3)) g.DrawLine(pen, -9, 10, 9, -6);
            using (var br = new SolidBrush(Color.FromArgb(120, 230, 30, 30))) g.FillRectangle(br, -13, 14, 26, 4);
        });
        static readonly string[] GafasPx =
        {
            "XXXXXXXXXXXXXXXXXXXXXX",
            " XWWXXXXXX  XWWXXXXXX ",
            " XXWWXXXXX  XXWWXXXXX ",
            "  XXXXXXX    XXXXXXX  ",
        };
        static void PintarMvp(Graphics g, float w, float h, float cab)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            var cuerpo = new RectangleF(0, cab, w, h - cab);
            // como el panel: morado → rojo en diagonal, con rayas (oscurecido para que se lea lo de encima)
            Degr(g, cuerpo, Color.FromArgb(60, 36, 110), Color.FromArgb(140, 24, 46), 35f);
            using (var br = new SolidBrush(Color.FromArgb(120, 8, 8, 22))) g.FillRectangle(br, cuerpo);
            var st = g.Save(); g.SetClip(cuerpo);
            using (var pen = new Pen(Color.FromArgb(16, 255, 255, 255), 10)) for (float x = -h; x < w; x += 34) g.DrawLine(pen, x, h, x + h, 0);
            g.Restore(st);
            // el corte en diagonal del retrato: azul arriba a la izquierda, rojo abajo a la derecha
            using (var br = new SolidBrush(Color.FromArgb(40, 230, 45, 45))) g.FillPolygon(br, new[] { new PointF(w * 0.55f, h), new PointF(w, h * 0.45f), new PointF(w, h) });
            using (var br = new SolidBrush(Color.FromArgb(34, 50, 110, 230))) g.FillPolygon(br, new[] { new PointF(0, cab), new PointF(w * 0.45f, cab), new PointF(0, h * 0.5f) });
            // destello de lente (lens flare) arriba a la derecha, con sus círculos
            Brillo(g, w - 250, cab - 70, 300, 200, Color.FromArgb(80, 255, 240, 200));
            var anillos = new[] { Color.FromArgb(40, 90, 255, 120), Color.FromArgb(34, 120, 180, 255), Color.FromArgb(30, 255, 120, 200), Color.FromArgb(26, 255, 230, 90) };
            for (int i = 0; i < anillos.Length; i++)
            {
                float t = 0.18f + i * 0.14f, r = 12 + i * 7, cx = w - 100 - (w - 200) * t, cy = cab + 30 + (h - cab) * t;
                using (var br = new SolidBrush(anillos[i])) g.FillEllipse(br, cx - r, cy - r, r * 2, r * 2);
            }
            // MVP gigante de fondo
            using (var f = G.FntP("Arial Black", 90)) using (var br = new SolidBrush(Color.FromArgb(16, 40, 255, 90))) g.DrawString("MVP", f, br, w - 330, h - 160);
            // triángulo illuminati con su ojo
            {
                float cx = w * 0.5f, cy = cab + (h - cab) * 0.45f, s = 70;
                var tri = new[] { new PointF(cx, cy - s * 0.6f), new PointF(cx + s * 0.55f, cy + s * 0.35f), new PointF(cx - s * 0.55f, cy + s * 0.35f) };
                using (var pen = new Pen(Color.FromArgb(55, 255, 225, 60), 3) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, tri);
                using (var pen = new Pen(Color.FromArgb(55, 255, 225, 60), 2)) g.DrawEllipse(pen, cx - 15, cy - 5, 30, 14);
                using (var br = new SolidBrush(Color.FromArgb(60, 255, 225, 60))) g.FillEllipse(br, cx - 5, cy - 3, 10, 10);
            }
            // doritos y latas verdes de "do the dew"
            var rnd = new Random(420);
            for (int i = 0; i < 5; i++) Dorito(g, 30 + (float)rnd.NextDouble() * (w - 60), cab + 30 + (float)rnd.NextDouble() * (h - cab - 60), 30 + (float)rnd.NextDouble() * 18, (float)rnd.NextDouble() * 360);
            Lata(g, w - 46, h - 70, 18); Lata(g, w * 0.3f, cab + 52, -24);
            // gafas de píxeles (deal with it)
            {
                float px = 6, gx = w - 22 * px - 40, gy = cab + 70;
                using (var neg = new SolidBrush(Color.FromArgb(160, 0, 0, 0))) using (var bla = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
                    for (int r = 0; r < GafasPx.Length; r++)
                        for (int c = 0; c < GafasPx[r].Length; c++)
                        {
                            char ch = GafasPx[r][c]; if (ch == ' ') continue;
                            g.FillRectangle(ch == 'W' ? bla : neg, gx + c * px, gy + r * px, px, px);
                        }
            }
            // la mira (abajo a la izquierda)
            using (var pen = new Pen(Color.FromArgb(55, 40, 255, 90), 2))
            {
                float cx = 90, cy = h - 90;
                g.DrawEllipse(pen, cx - 60, cy - 60, 120, 120); g.DrawEllipse(pen, cx - 24, cy - 24, 48, 48);
                g.DrawLine(pen, cx - 74, cy, cx - 8, cy); g.DrawLine(pen, cx + 8, cy, cx + 74, cy); g.DrawLine(pen, cx, cy - 74, cx, cy - 8); g.DrawLine(pen, cx, cy + 8, cx, cy + 74);
            }
            // hitmarkers con su +100
            using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 2.5f)) using (var f = G.FntP("Impact", 10)) using (var am = new SolidBrush(Color.FromArgb(90, 255, 230, 40)))
                for (int i = 0; i < 10; i++)
                {
                    float x = 20 + (float)rnd.NextDouble() * (w - 40), y = cab + 20 + (float)rnd.NextDouble() * (h - cab - 40);
                    g.DrawLine(pen, x - 9, y - 9, x - 3, y - 3); g.DrawLine(pen, x + 3, y + 3, x + 9, y + 9);
                    g.DrawLine(pen, x + 9, y - 9, x + 3, y - 3); g.DrawLine(pen, x - 3, y + 3, x - 9, y + 9);
                    if (i % 3 == 0) g.DrawString("+100", f, am, x + 8, y - 20);
                }
            // las frases MLG, torcidas y con contorno
            var frases = new (string t, float x, float y, float ang, Color c, float tam)[]
            {
                ("360 NO SCOPE", 0.05f, 0.28f, -12, Color.FromArgb(40, 255, 90), 24),
                ("GET REKT", 0.64f, 0.60f, 9, Color.FromArgb(255, 70, 70), 28),
                ("WOMBO COMBO", 0.36f, 0.84f, -6, Color.FromArgb(255, 230, 40), 20),
                ("OH BABY A TRIPLE", 0.56f, 0.16f, 5, Color.White, 17),
                ("MOM GET THE CAMERA", 0.04f, 0.60f, 7, Color.FromArgb(80, 220, 255), 16),
            };
            foreach (var fr in frases)
                Girado(g, w * fr.x, cab + (h - cab) * fr.y, fr.ang, () => G.TextoContorno(g, fr.t, "Impact", fr.tam, 0, 0, fr.c, 4, 105));
            // cabecera: rojo → azul marino, reflejo y raya verde neón
            Degr(g, new RectangleF(0, 0, w, cab), Color.FromArgb(200, 36, 44), Color.FromArgb(28, 30, 70), 0f);
            Reflejo(g, w, cab);
            using (var pen = new Pen(Color.FromArgb(40, 255, 90), 2)) g.DrawLine(pen, 0, cab, w, cab);
            // en la cabecera (lo que siempre se ve): MLG torcido, gafas de píxeles y un hitmarker con su +100
            Girado(g, w - 214, 6, -8, () => G.TextoContorno(g, "MLG", "Impact", 22, 0, 0, Color.FromArgb(40, 255, 90), 4));
            {
                float px = 3, gx = w - 150, gy = 17;
                using (var neg = new SolidBrush(Color.Black)) using (var bla = new SolidBrush(Color.White))
                    for (int r = 0; r < GafasPx.Length; r++)
                        for (int c = 0; c < GafasPx[r].Length; c++)
                        {
                            char ch = GafasPx[r][c]; if (ch == ' ') continue;
                            g.FillRectangle(ch == 'W' ? bla : neg, gx + c * px, gy + r * px, px, px);
                        }
            }
            using (var pen = new Pen(Color.White, 2.5f))
            {
                float x = w - 64, y = 26;
                g.DrawLine(pen, x - 8, y - 8, x - 3, y - 3); g.DrawLine(pen, x + 3, y + 3, x + 8, y + 8);
                g.DrawLine(pen, x + 8, y - 8, x + 3, y - 3); g.DrawLine(pen, x - 3, y + 3, x - 8, y + 8);
            }
            using (var f = G.FntP("Impact", 9)) using (var am = new SolidBrush(Color.FromArgb(255, 230, 40))) g.DrawString("+100", f, am, w - 66, 2);
            g.SmoothingMode = sm;
        }
    }
}
