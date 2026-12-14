// c00lgui (Estilo 'web'): SeaDrive. Cabecera azul con la "i" amarilla, barra de navegador con candado y URL,
// y la transición "cargar página web" al llegar.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("web")]
    public class SeaDrive : Estilo
    {
        Label candado, urlLbl, wMsg;
        System.Windows.Forms.Panel ov, wBar;
        Timer wTimer;
        int wPaso, wProg, wFin; string wFinal;

        public override void Entrar()
        {
            int W = K.Ancho;
            candado = new Label
            {
                Text = "🔒", Font = Fnt("Segoe UI Symbol", 9), ForeColor = C(30, 140, 60), BackColor = Color.White,
                Location = new Point(100, 63), Size = new Size(20, 19), UseMnemonic = false
            };
            urlLbl = new Label
            {
                Text = K.S("Url", ""), Font = Fnt("Segoe UI", 9), ForeColor = C(40, 40, 40), BackColor = Color.White,
                Location = new Point(121, 64), Size = new Size(W - 142, 18), UseMnemonic = false
            };
            Escalar(candado); Escalar(urlLbl);
            P.Controls.Add(candado); P.Controls.Add(urlLbl);
        }

        public override void Salir()
        {
            if (wTimer != null) { wTimer.Stop(); wTimer.Dispose(); wTimer = null; }
            if (ov != null) { ov.Dispose(); ov = null; }
            if (P != null) P.Transicion = false;
            if (candado != null) { candado.Dispose(); candado = null; }
            if (urlLbl != null) { urlLbl.Dispose(); urlLbl = null; }
        }

        // ---- saludo: SeaDrive a veces dice la hora (Saludo de c00lgui) ----
        string Mensaje(string prev)
        {
            var m = prev != null ? K.AlVenirDe(prev) : null;
            if (!string.IsNullOrEmpty(m)) return m;
            if (Rnd.Next(2) == 0)
            {
                int h = DateTime.Now.Hour;
                if (h < 6) return "Son las tantas. Deberías dormir. Pero bueno, ¿qué abro?";
                if (h < 13) return "Buenos días. O eso dicen.";
                if (h < 20) return "Buenas tardes. ¿Qué toca ahora?";
                return "Buenas noches. Bueno, no tan buenas, sigues aquí.";
            }
            return Azar(K.Hola);
        }

        public override void Llegar(string prev)
        {
            var msg = Mensaje(prev);
            if (!App.Aj.Intros || App.Aj.Epilepsia) { Decir(msg, "abiertos"); return; }
            Transicion(msg);
        }

        // ================= TRANSICIÓN: CARGAR PÁGINA WEB =================
        void Transicion(string final)
        {
            P.Transicion = true;
            int W = (int)(P.ClientSize.Width / App.K), H = (int)(P.ClientSize.Height / App.K);
            ov = new System.Windows.Forms.Panel { Location = new Point(3, 89), Size = new Size(W - 6, H - 89 - 11), BackColor = Color.White };
            int ow = ov.Width;
            var t1 = new Label
            {
                Text = "seadrive.howto", Font = Fnt("Segoe UI Light", 22), ForeColor = C(40, 130, 200), TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 30), Size = new Size(ow, 50), UseMnemonic = false
            };
            wMsg = new Label
            {
                Font = Fnt("Segoe UI Symbol", 9), ForeColor = C(110, 110, 110), TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 90), Size = new Size(ow, 24), UseMnemonic = false
            };
            var barO = new System.Windows.Forms.Panel { BackColor = C(222, 230, 238), Location = new Point((ow - 300) / 2, 122), Size = new Size(300, 12) };
            wBar = new System.Windows.Forms.Panel { BackColor = C(40, 130, 200), Location = new Point(0, 0), Size = new Size(0, 12) };
            barO.Controls.Add(wBar);
            var pie = new Label
            {
                Text = "© HowTo Corp.  ·  Tu asistente favorito (no tienes otro)", Font = Fnt("Segoe UI", 8), ForeColor = C(160, 160, 160),
                TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, ov.Height - 26), Size = new Size(ow, 20), UseMnemonic = false
            };
            ov.Controls.AddRange(new Control[] { t1, wMsg, barO, pie });
            Escalar(ov);
            P.Controls.Add(ov); ov.BringToFront();
            if (urlLbl != null) urlLbl.Text = "";
            wPaso = 0; wProg = 0; wFin = 0; wFinal = final;
            if (wTimer == null) { wTimer = new Timer { Interval = 40 }; wTimer.Tick += (s, e) => P.Seguro(WTick); }
            wTimer.Start();
        }

        void WTick()
        {
            if (ov == null || urlLbl == null) { wTimer.Stop(); return; }
            wPaso++; int p = wPaso;
            string url = K.S("Url", "");
            urlLbl.Text = url.Substring(0, Math.Min(url.Length, p * 2));
            if (p > 16)
            {
                int paso = Rnd.Next(0, 7);
                if (wProg > 60 && wProg < 72) paso = Rnd.Next(0, 2);   // se "atasca" un poco, como las webs de verdad
                wProg = Math.Min(100, wProg + paso);
            }
            wBar.Width = (int)(3 * wProg * App.K);
            char spin = "◐◓◑◒"[p % 4];
            string etapa;
            if (p <= 16) etapa = "Conectando con seadrive.howto...";
            else if (wProg < 30) etapa = "Descargando seadrive.gif (37 KB)...";
            else if (wProg < 60) etapa = "Cargando sarcasmo.js...";
            else if (wProg < 85) etapa = "Aplicando estilos.css...";
            else etapa = "Casi listo... (mentira)";
            wMsg.Text = spin + "  " + etapa;
            if (wProg >= 100)
            {
                wFin++;
                if (wFin > 6)
                {
                    wTimer.Stop();
                    P.Controls.Remove(ov); ov.Dispose(); ov = null;
                    urlLbl.Text = url;
                    P.Transicion = false;
                    Decir(wFinal);
                }
            }
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            var k = K;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, W, 52);
            using (var br = new LinearGradientBrush(rect, k.Col("Barra1"), k.Col("Barra2"), 90f)) g.FillRectangle(br, rect);
            // icono "i" amarillo, como el de la camiseta de SeaDrive
            using (var br = new SolidBrush(C(255, 198, 26))) g.FillEllipse(br, 12, 11, 30, 30);
            using (var pen = new Pen(C(20, 20, 20), 2)) g.DrawEllipse(pen, 12, 11, 30, 30);
            using (var f = FntP("Georgia", 15, FontStyle.Bold)) g.DrawString("i", f, Brushes.Black, 20, 12);
            using (var br = new SolidBrush(C(140, 220, 60))) g.FillRectangle(br, 0, 52, W, 4);
            // barra del navegador
            using (var br = new SolidBrush(C(244, 246, 249))) g.FillRectangle(br, 0, 56, W, 32);
            using (var pen = new Pen(C(200, 205, 212), 1)) g.DrawLine(pen, 0, 88, W, 88);
            using (var f = FntP("Segoe UI Symbol", 10)) using (var br = new SolidBrush(C(90, 100, 115))) g.DrawString("◀   ▶   ⟳", f, br, 10, 61);
            g.FillRectangle(Brushes.White, 96, 60, W - 112, 24);
            using (var pen = new Pen(C(185, 195, 205), 1)) g.DrawRectangle(pen, 96, 60, W - 112, 24);
            g.FillRectangle(Brushes.Black, 0, H - 10, W, 10);
            g.FillRectangle(Brushes.White, 0, H - 7, W, 2);
        }
    }
}
