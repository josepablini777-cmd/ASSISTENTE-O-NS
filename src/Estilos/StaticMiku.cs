// c00lgui (Estilo 'tele'): Static Miku. La tele de colores con lunares, cortes de señal en la pantalla de Miku
// y la transición de estática al llegar.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("tele")]
    public class StaticMiku : Estilo
    {
        public override int BordePanel => 4;

        Bitmap tvRuido;
        Timer tvTimer;
        int tvPaso;
        System.Windows.Forms.Panel sOv; Bitmap sRuido; Timer sTimer; int sPaso; string sFinal;

        // ---- ruido de tele (Nuevo-Ruido / Llenar-Ruido) ----
        public static Bitmap NuevoRuido(int w, int h)
        {
            var b = new Bitmap(w, h, PixelFormat.Format8bppIndexed);
            var pal = b.Palette;
            for (int i = 0; i < 256; i++) pal.Entries[i] = Color.FromArgb(i, i, i);
            b.Palette = pal;
            LlenarRuido(b);
            return b;
        }
        public static void LlenarRuido(Bitmap b)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat);
            int n = d.Stride * b.Height;
            var bytes = new byte[n];
            App.Rnd.NextBytes(bytes);
            Marshal.Copy(bytes, 0, d.Scan0, n);
            b.UnlockBits(d);
        }

        public override void Entrar()
        {
            tvRuido = NuevoRuido(64, 48);
            tvTimer = new Timer { Interval = 50 };
            tvTimer.Tick += (s, e) => P.Seguro(TvTick);
        }

        public override void Salir()
        {
            if (tvTimer != null) { tvTimer.Stop(); tvTimer.Dispose(); tvTimer = null; }
            if (sTimer != null) { sTimer.Stop(); sTimer.Dispose(); sTimer = null; }
            if (sOv != null) { sOv.Dispose(); sOv = null; }
            if (sRuido != null) { sRuido.Dispose(); sRuido = null; }
            if (P != null) P.Transicion = false;
            if (tvRuido != null)
            {
                if (P != null && P.Pb != null && P.Pb.Image == tvRuido) P.Pb.Image = null;
                tvRuido.Dispose(); tvRuido = null;
            }
        }

        // pequeño corte de señal en la tele
        void TvTick()
        {
            tvPaso--;
            var pb = P.Pb;
            if (tvPaso <= 0 || pb == null)
            {
                tvTimer.Stop();
                if (pb != null && P.Imgs.TryGetValue("main", out var m)) pb.Image = m;
                return;
            }
            LlenarRuido(tvRuido);
            pb.Invalidate();
        }
        public override void AlRomperse() { CorteSenal(10); Decir("¡Bzzzt! Interferencias... ¡ya está!"); }
        void CorteSenal(int ticks)
        {
            if (App.Aj.Epilepsia) return;   // modo seguro: sin estática
            if (P.Pb == null || tvRuido == null) return;
            P.Pb.Image = tvRuido;
            tvPaso = ticks;
            tvTimer.Start();
        }
        // Cara de c00lgui para a la estática antes de poner la cara
        void CaraT(string clave, int ms) { tvTimer?.Stop(); Cara(clave, ms); }

        public override void ClicActor(string id) { CaraT("clic", 3000); Decir(Azar(K.Clic)); }
        public override void AlAbrirApp(BotonDef b, string linea) { CorteSenal(4); Decir(linea); }
        public override void AbreWeb(BotonDef b) => Decir($"¡No tengo {b.Nombre} en la tele! ¡Te pongo la versión web!");
        public override void NoEncontrada(BotonDef b) { CorteSenal(10); Decir($"¡Bzzzt! No encuentro el canal {b.Nombre}..."); }
        public override void Idle(int r)
        {
            if (r < 32 && P.Imgs.TryGetValue("raro", out var raro) && raro != null) { CaraT("raro", 3500); Decir(Azar(K.L("Raro"))); }
            else if (r < 55) { CorteSenal(8); Decir(Azar(K.Idle)); }
            else Decir(Azar(K.Idle));
        }

        // ================= TRANSICIÓN: ESTÁTICA DE TELE =================
        public override void Llegar(string prev)
        {
            var msg = P.MensajeEntrada(prev);
            if (!App.Aj.Intros || App.Aj.Epilepsia) { Decir(msg, "abiertos"); return; }
            P.Transicion = true;
            sOv = new System.Windows.Forms.Panel { Location = new Point(0, 0), Size = P.ClientSize, BackColor = Color.Black };
            DobleBuffer(sOv);
            sRuido = NuevoRuido(120, 64);
            sOv.Paint += (s, e) => P.Seguro(() => PintarEstatica(e.Graphics));
            P.Controls.Add(sOv); sOv.BringToFront();
            sPaso = 0; sFinal = msg;
            try { if (App.Aj.Sonido) System.Media.SystemSounds.Asterisk.Play(); } catch { }
            sTimer = new Timer { Interval = 45 };
            sTimer.Tick += (s, e) => P.Seguro(STick);
            sTimer.Start();
        }

        void PintarEstatica(Graphics g)
        {
            if (sOv == null || sRuido == null) return;
            g.ScaleTransform(App.K, App.K);
            int W = (int)(sOv.Width / App.K), H = (int)(sOv.Height / App.K);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(sRuido, new Rectangle(0, 0, W, H));
            if (sPaso % 10 < 7) using (var f = FntP("Consolas", 20, FontStyle.Bold)) g.DrawString("CH 03", f, Brushes.Lime, W - 120, 12);
            using (var f = FntP("Consolas", 13, FontStyle.Bold)) g.DrawString("▶ STATIC", f, Brushes.White, 14, H - 36);
            if (sPaso > 24)
            {
                int banda = (int)(H * (sPaso - 24) / 8.0);
                g.FillRectangle(Brushes.White, 0, (int)((H - banda) / 2.0) - 3, W, 3);
                g.FillRectangle(Brushes.White, 0, (int)((H + banda) / 2.0), W, 3);
            }
        }

        void STick()
        {
            if (sOv == null || sRuido == null) { sTimer.Stop(); return; }
            sPaso++;
            LlenarRuido(sRuido);
            if (sPaso > 24)
            {
                // la tele "se enciende" desde una línea en el centro
                int W = sOv.Width, H = sOv.Height;
                int banda = (int)(H * (sPaso - 24) / 8.0);
                var reg = new Region(new Rectangle(0, 0, W, H));
                reg.Exclude(new Rectangle(0, (int)((H - banda) / 2.0), W, banda));
                var viejo = sOv.Region; sOv.Region = reg; viejo?.Dispose();
            }
            if (sPaso >= 33)
            {
                sTimer.Stop();
                P.Controls.Remove(sOv); sOv.Dispose(); sOv = null;
                sRuido.Dispose(); sRuido = null;
                P.Transicion = false;
                Decir(sFinal);
                return;
            }
            sOv.Invalidate();
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            var k = K;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var lun = new SolidBrush(C(255, 95, 70)))
                for (int y = 64; y < H; y += 22)
                    for (double x = ((y / 22.0) % 2) * 11; x < W; x += 22) g.FillEllipse(lun, (float)x, y, 7, 7);
            using (var br = new SolidBrush(C(58, 44, 190))) g.FillRectangle(br, 0, 0, W, 52);
            using (var br = new SolidBrush(C(255, 225, 50))) g.FillRectangle(br, 0, 52, W, 5);
            using (var f = FntP(k.FuenteTitulo, 20, FontStyle.Bold)) g.DrawString(k.Titulo, f, Brushes.Black, 15, 9);
            using (var pen = new Pen(Color.Black, 4))
            {
                g.DrawLine(pen, 472, 66, 454, 48); g.DrawLine(pen, 538, 66, 556, 48);
                g.FillEllipse(Brushes.Black, 446, 41, 12, 12); g.FillEllipse(Brushes.Black, 552, 41, 12, 12);
                using (var path = new GraphicsPath())
                {
                    int rx = 402, ry = 64, rw = 206, rh = 170, rr = 26;
                    path.AddArc(rx, ry, rr, rr, 180, 90); path.AddArc(rx + rw - rr, ry, rr, rr, 270, 90);
                    path.AddArc(rx + rw - rr, ry + rh - rr, rr, rr, 0, 90); path.AddArc(rx, ry + rh - rr, rr, rr, 90, 90); path.CloseFigure();
                    using (var br = new SolidBrush(C(58, 44, 190))) g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }
            }
            using (var br = new SolidBrush(C(255, 225, 50))) g.FillEllipse(br, 420, 214, 12, 12);
            using (var pen = new Pen(Color.Black, 2)) g.DrawEllipse(pen, 420, 214, 12, 12);
            using (var br = new SolidBrush(C(90, 220, 245))) g.FillEllipse(br, 438, 214, 12, 12);
            using (var pen = new Pen(Color.Black, 2)) g.DrawEllipse(pen, 438, 214, 12, 12);
            using (var f = FntP("Comic Sans MS", 8, FontStyle.Bold)) g.DrawString("CH 03", f, Brushes.White, 548, 213);
            var arco = new[] { C(255, 40, 40), C(255, 150, 30), C(255, 225, 50), C(90, 210, 80), C(90, 220, 245), C(58, 44, 190), C(230, 80, 200) };
            int bw = (int)Math.Ceiling(W / (double)arco.Length);
            for (int i = 0; i < arco.Length; i++) using (var br = new SolidBrush(arco[i])) g.FillRectangle(br, i * bw, H - 10, bw, 10);
        }
    }
}
