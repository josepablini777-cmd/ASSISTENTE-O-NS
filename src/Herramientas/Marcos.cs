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
            // Static Miku: turquesa y rosa, ecualizador, notas y la estática de la tele
            new Deco
            {
                Id = "miku", Acento = Color.FromArgb(70, 225, 235), Campo = Color.FromArgb(12, 34, 52), Titulo = Color.White, GelTxtElegido = Color.FromArgb(70, 10, 50),
                GelNormal = (Color.FromArgb(60, 200, 215), Color.FromArgb(14, 92, 120)), GelEncima = (Color.FromArgb(120, 235, 240), Color.FromArgb(25, 140, 165)),
                GelElegido = (Color.FromArgb(255, 190, 235), Color.FromArgb(235, 80, 175)), GelApagado = (Color.FromArgb(60, 95, 115), Color.FromArgb(25, 45, 62)),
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
        static void PintarMiku(Graphics g, float w, float h, float cab)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            Degr(g, new RectangleF(0, cab, w, h - cab), Color.FromArgb(22, 58, 84), Color.FromArgb(10, 22, 40));
            Brillo(g, -w * 0.25f, cab - h * 0.2f, w * 0.8f, h * 0.55f, Color.FromArgb(70, 60, 225, 235));
            Brillo(g, w * 0.5f, h * 0.55f, w * 0.8f, h * 0.7f, Color.FromArgb(60, 255, 90, 190));
            // ecualizador abajo (turquesa → rosa)
            var rnd = new Random(39);
            int n = (int)(w / 14);
            for (int i = 0; i < n; i++)
            {
                float bh = 20 + (float)(Math.Abs(Math.Sin(i * 0.55)) * 70 + rnd.NextDouble() * 40), x = i * 14 + 2;
                var c = i % 2 == 0 ? Color.FromArgb(50, 70, 225, 235) : Color.FromArgb(50, 255, 100, 200);
                using (var br = new SolidBrush(c))
                    for (float y = h - 8; y > h - 8 - bh; y -= 7) g.FillRectangle(br, x, y - 5, 10, 5);
            }
            // notas musicales
            using (var f = G.FntP("Segoe UI Symbol", 20))
                for (int i = 0; i < 9; i++)
                {
                    float x = (float)rnd.NextDouble() * (w - 30), y = cab + 14 + (float)rnd.NextDouble() * (h - cab - 80);
                    var c = i % 3 == 0 ? Color.FromArgb(55, 255, 120, 210) : Color.FromArgb(50, 120, 240, 245);
                    using (var br = new SolidBrush(c)) g.DrawString(i % 2 == 0 ? "♪" : "♫", f, br, x, y);
                }
            // estática de la tele: rayitas finas
            using (var pen = new Pen(Color.FromArgb(10, 255, 255, 255), 1)) for (float y = cab + 2; y < h; y += 3) g.DrawLine(pen, 0, y, w, y);
            // cabecera: turquesa → rosa, con reflejo y una línea amarilla (el título de la skin)
            Degr(g, new RectangleF(0, 0, w, cab), Color.FromArgb(40, 190, 210), Color.FromArgb(225, 70, 165), 0f);
            using (var br = new SolidBrush(Color.FromArgb(70, 0, 30, 50))) g.FillRectangle(br, 0, 0, w, cab);
            Reflejo(g, w, cab);
            using (var pen = new Pen(Color.FromArgb(255, 225, 50), 2)) g.DrawLine(pen, 0, cab, w, cab);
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
        static void PintarMvp(Graphics g, float w, float h, float cab)
        {
            var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            Degr(g, new RectangleF(0, cab, w, h - cab), Color.FromArgb(24, 26, 56), Color.FromArgb(10, 10, 24));
            // el corte en diagonal del retrato: azul arriba a la izquierda, rojo abajo a la derecha
            using (var br = new SolidBrush(Color.FromArgb(40, 230, 45, 45))) g.FillPolygon(br, new[] { new PointF(w * 0.55f, h), new PointF(w, h * 0.45f), new PointF(w, h) });
            using (var br = new SolidBrush(Color.FromArgb(34, 50, 110, 230))) g.FillPolygon(br, new[] { new PointF(0, cab), new PointF(w * 0.45f, cab), new PointF(0, h * 0.5f) });
            // MVP gigante de fondo
            using (var f = G.FntP("Arial Black", 90)) using (var br = new SolidBrush(Color.FromArgb(14, 40, 255, 90))) g.DrawString("MVP", f, br, w - 330, h - 160);
            // la mira (abajo a la izquierda)
            using (var pen = new Pen(Color.FromArgb(50, 40, 255, 90), 2))
            {
                float cx = 90, cy = h - 90;
                g.DrawEllipse(pen, cx - 60, cy - 60, 120, 120); g.DrawEllipse(pen, cx - 24, cy - 24, 48, 48);
                g.DrawLine(pen, cx - 74, cy, cx - 8, cy); g.DrawLine(pen, cx + 8, cy, cx + 74, cy); g.DrawLine(pen, cx, cy - 74, cx, cy - 8); g.DrawLine(pen, cx, cy + 8, cx, cy + 74);
            }
            // hitmarkers
            var rnd = new Random(420);
            using (var pen = new Pen(Color.FromArgb(55, 255, 255, 255), 2))
                for (int i = 0; i < 10; i++)
                {
                    float x = 20 + (float)rnd.NextDouble() * (w - 40), y = cab + 20 + (float)rnd.NextDouble() * (h - cab - 40);
                    g.DrawLine(pen, x - 8, y - 8, x - 3, y - 3); g.DrawLine(pen, x + 3, y + 3, x + 8, y + 8);
                    g.DrawLine(pen, x + 8, y - 8, x + 3, y - 3); g.DrawLine(pen, x - 3, y + 3, x - 8, y + 8);
                }
            // cabecera: rojo → azul marino, reflejo y raya verde neón
            Degr(g, new RectangleF(0, 0, w, cab), Color.FromArgb(200, 36, 44), Color.FromArgb(28, 30, 70), 0f);
            Reflejo(g, w, cab);
            using (var pen = new Pen(Color.FromArgb(40, 255, 90), 2)) g.DrawLine(pen, 0, cab, w, cab);
            g.SmoothingMode = sm;
        }
    }
}
