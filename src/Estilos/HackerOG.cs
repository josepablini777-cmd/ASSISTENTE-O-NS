// c00lgui como era antes del 24/12/2026: consola roja, líneas de escáner y glitch. Sale con Ajustes > Panel > «Aspecto del panel: OG»
// (Disposicion.Og). El resto de skins, con OG, son las mismas con las páginas < y > de antes en vez de pestañas, buscador y CPU/RAM.
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("hacker-og")]
    public class HackerOG : Estilo
    {
        public override bool TextoHover => true;
        public override void Entrar() { foreach (var l in P.Controls.OfType<Label>().Where(l => l.Text == K.Sub)) l.Text = "v" + EstaVersion.Num; }
        public override void Llegar(string prev) => P.Glitch(prev == null ? 10 : 16, P.MensajeEntrada(prev));
        public override void PintarEscena(Graphics g, int W, int H)
        {
            using (var scan = new Pen(C(28, 0, 0), 1)) for (int y = 54; y < H; y += 4) g.DrawLine(scan, 2, y, W - 2, y);
            using (var f = FntP(K.FuenteTitulo, 20, FontStyle.Bold)) using (var br = new SolidBrush(K.Sombra)) g.DrawString(K.Titulo, f, br, 15, 10);
            using (var pen2 = new Pen(K.Borde, 2)) g.DrawLine(pen2, 0, 52, W, 52);
        }
        public override void AlAbrirApp(BotonDef b, string linea) => P.Glitch(3, linea);
        public override void AbreWeb(BotonDef b) => Decir($"> {b.Nombre} not found. redirecting to web...");
        public override void NoEncontrada(BotonDef b) => P.Glitch(6, $"> ERROR: {b.Nombre} resisted the hack");
        public override bool DecirHerramienta(string linea) { P.Glitch(3, linea); return true; }
        public override void AlRomperse() => P.Glitch(8, "> error interceptado. todo bajo control.");
        public override void Idle(int r) { if (r < 50) P.Glitch(6, Azar(K.Idle)); else Decir(Azar(K.Idle)); }
    }
}
