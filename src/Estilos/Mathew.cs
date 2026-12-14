// c00lgui (Estilo 'mathew'): Mathew (panda rojo, vídeo de Homelander). Luz dorada, panel azul de cuadros, botones de camisa de cuadros
// y salto del personaje al clic y al abrir apps. (La intro "Transicion-Mathew" es a pantalla completa: fuera de este port.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("mathew")]
    public class Mathew : Estilo
    {
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            if (P.Actores.TryGetValue("M", out var a)) a.Salto = 10;
            Decir(linea);
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. ¡Te abro la web!");
        public override void NoEncontrada(BotonDef b) => Decir($"No encuentro {b.Nombre}. *Mira debajo de la cola.* Tampoco está aquí.");
        public override void ClicActor(string id)
        {
            if (P.Actores.TryGetValue("M", out var a)) a.Salto = 12;
            Decir(Azar(K.Clic));
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            // la luz dorada del vídeo de Homelander, con un panel azul de cuadros (su camisa) detrás de los botones
            g.Clear(C(60, 30, 20));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.5f);
            Degradado(g, 0, 0, 420, H, C(210, 30, 20, 30), C(160, 30, 20, 30), 0);
            Degradado(g, 420, 0, 90, H, C(160, 30, 20, 30), C(0, 30, 20, 30), 0);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 10))
            {
                using (var b = new SolidBrush(C(190, 40, 48, 78))) g.FillPath(b, pan);
                using (var cl = new Pen(C(60, 20, 24, 40), 6))
                {
                    for (int x = 20; x < 400; x += 26) g.DrawLine(cl, x, 62, x, H - 8);
                    for (int y = 70; y < H; y += 26) g.DrawLine(cl, 10, y, 400, y);
                }
                using (var pen = new Pen(C(230, 120, 50), 2)) g.DrawPath(pen, pan);
            }
            // barra de arriba: naranja de panda rojo con los anillos de su cola
            Degradado(g, 0, 0, W, 52, C(214, 100, 40), C(150, 56, 26), 90);
            using (var an = new SolidBrush(C(90, 90, 30, 14))) for (int x = 0; x < W; x += 60) g.FillRectangle(an, x, 0, 22, 52);
            using (var b = new SolidBrush(C(255, 230, 200))) g.FillRectangle(b, 0, 50, W, 2);
            using (var b = new SolidBrush(C(60, 20, 10))) g.FillRectangle(b, 0, 52, W, 3);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            P.PintarActores(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // bocadillo crema con borde naranja
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            using (var r = RutaRedonda(bb.X, bb.Y, bb.Width, bb.Height, 10))
            {
                using (var b = new SolidBrush(C(245, 255, 248, 240))) g.FillPath(b, r);
                using (var pen = new Pen(C(230, 120, 50), 2)) g.DrawPath(pen, r);
            }
        }

        // botón de cuadros azules (su camisa) con borde naranja; al pasar el ratón, naranja
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(150, 56, 26) : C(40, 48, 78));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 7 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(240, 140, 60) : enBarra ? C(120, 44, 20) : C(50, 60, 98))) g.FillPath(br, rr);
                if (!hover && !enBarra)
                    using (var cl = new Pen(C(50, 10, 14, 30), 4 * Z)) for (float x = 10 * Z; x < W; x += 18 * Z) g.DrawLine(cl, x, 0, x, H);
                using (var pen = new Pen(C(230, 120, 50), 1.8f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(40, 20, 10) : C(255, 255, 255))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
