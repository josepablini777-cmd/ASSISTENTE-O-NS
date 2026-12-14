// c00lgui (Estilo 'gunsaw'): Dune, de la pantalla de personajes de Gunsaw. Monitor CRT morado, agua con olas bajo Dune,
// caja de estadísticas con HAMBRE que sube sola y se baja dándole de comer.
// (La intro "Transicion-Gunsaw" es una intro a pantalla completa: fuera de este port. La rama de telarañas de Velvet
// es de otra skin, de estilo 'arana'.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("gunsaw")]
    public class Dune : Estilo
    {
        public override bool TextoHover => true;

        // estado que sobrevive al cambio de skin ($script:hambre, salto, fase de c00lgui)
        static float hambre, fase; static int salto; int acc;
        Timer hambreTimer;

        public override void Entrar()
        {
            acc = 0;
            hambreTimer = new Timer { Interval = 4000 };
            hambreTimer.Tick += (s, e) => P.Seguro(HambreTick);
            hambreTimer.Start();
        }
        public override void Salir()
        {
            if (hambreTimer != null) { hambreTimer.Stop(); hambreTimer.Dispose(); hambreTimer = null; }
        }

        void HambreTick()
        {
            if (P.Ocupado) return;
            if (!K.B("Hambre")) return;
            float antes = hambre;
            hambre = Math.Min(100, hambre + 4);
            if (antes < 100 && hambre >= 100 && !P.Discutiendo) Decir("GRRRGH... DUNE TENER HAMBRE... (haz clic en Dune para darle de comer)");
            P.Invalidate();
        }
        void Comer()
        {
            hambre = 0; salto = 10;
            Decir(Azar(K.Clic));
            P.Invalidate();
        }

        // Dune flota en el agua; da un saltito cuando come
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50; fase += 0.14f;
                if (K.B("Agua") && P.Pb != null)
                {
                    double extra = 0; if (salto > 0) { salto--; extra = -Math.Sin(salto / 10.0 * Math.PI) * 12; }
                    float Z = App.K;
                    P.Pb.Top = (int)((K.R("Pb").Y + Math.Sin(fase) * 3 + extra) * Z);
                    P.Invalidate(new Rectangle(0, (int)(296 * Z), P.ClientSize.Width, (int)(20 * Z)));
                }
            }
        }

        public override void ClicActor(string id) { if (K.B("Hambre")) Comer(); }
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (K.B("Hambre"))
            {
                hambre = Math.Min(100, hambre + 6); P.Invalidate();
                if (hambre >= 100) Decir($"DUNE COMER {b.Nombre.ToUpper()}. ÑAM. (tranquilo, se ha abierto igual)"); else Decir(linea);
            }
            else Decir(linea);
        }
        public override void Idle(int r)
        {
            if (K.B("Hambre") && r < 50) Decir("BLUB. BLUB. *Dune hace burbujas.*");
            else Decir(Azar(K.Idle));
        }

        // ---- texto con colores: {r} rojo, {g} verde, {b} blanco ----
        static void TextoMarcado(Graphics g, string txt, Font f, float x, float y)
        {
            var col = C(226, 222, 230); float px = x;
            using (var sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                foreach (var trozo in Regex.Split(txt, @"(\{[rgb]\})"))
                {
                    var m = Regex.Match(trozo, @"^\{([rgb])\}$");
                    if (m.Success) { col = m.Groups[1].Value == "r" ? C(230, 40, 50) : m.Groups[1].Value == "g" ? C(40, 220, 60) : C(226, 222, 230); continue; }
                    if (trozo.Length == 0) continue;
                    using (var br = new SolidBrush(col)) g.DrawString(trozo, f, br, px, y, sf);
                    px += g.MeasureString(trozo, f, new PointF(0, 0), sf).Width;
                }
            }
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            var k = K;
            // pantalla CRT morada del menú de personajes de Gunsaw
            using (var br = new SolidBrush(k.Fondo)) g.FillRectangle(br, 0, 0, W, H);
            using (var lin = new Pen(Color.FromArgb(16, 255, 255, 255), 1)) for (int y = 0; y < H; y += 3) g.DrawLine(lin, 0, y, W, y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var gris = new Pen(C(125, 112, 130), 1))
            {
                using (var f = FntP("Consolas", 8, FontStyle.Bold)) using (var br = new SolidBrush(C(200, 195, 205))) g.DrawString("A-D to switch skins", f, br, 180, 6);
                g.DrawLine(gris, 12, 56, W - 12, 56);
                g.DrawRectangle(gris, 409, 61, 191, 151);
                using (var f = FntP("Consolas", 9, FontStyle.Bold)) using (var br = new SolidBrush(C(205, 200, 210))) g.DrawString("Character", f, br, 408, 215);
                // caja de estadísticas
                g.DrawRectangle(gris, 16, 276, 376, 24);
                using (var f = FntP("Consolas", 8.5, FontStyle.Bold))
                {
                    if (k.B("Hambre"))
                    {
                        TextoMarcado(g, "Aim {g}135%{b}  Health {r}90{b}  HAMBRE", f, 22, 281);
                        using (var br = new SolidBrush(C(50, 36, 28))) g.FillRectangle(br, 248, 282, 136, 12);
                        var colH = hambre >= 100 ? C(230, 40, 40) : k.Col("Acento");
                        using (var br = new SolidBrush(colH)) g.FillRectangle(br, 248, 282, (int)(136 * hambre / 100), 12);
                        g.DrawRectangle(gris, 248, 282, 136, 12);
                    }
                    else TextoMarcado(g, "Aim {r}90%{b}  Move {r}93%{b}  Health {g}120{b}  Telarañas: {r}0", f, 22, 281);
                }
            }
            if (k.B("Agua"))
            {
                // agua con olas animadas bajo Dune
                var pts = new List<PointF>();
                for (int x = 0; x <= W; x += 8) pts.Add(new PointF(x, (float)(304 + Math.Sin(x / 26.0 + fase) * 3)));
                pts.Add(new PointF(W, H)); pts.Add(new PointF(0, H));
                using (var br = new SolidBrush(Color.FromArgb(170, 60, 150, 170))) g.FillPolygon(br, pts.ToArray());
            }
            // marco redondeado del monitor
            using (var marco = RutaRedonda(2, 2, W - 4, H - 4, 26))
            using (var pen = new Pen(C(10, 4, 12), 6)) g.DrawPath(pen, marco);
        }
    }
}
