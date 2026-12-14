// c00lgui (Estilo 'mlg'): Mikaela, THE MVP de PURSUITCORE. Degradado azul-rojo, Snipe (mantén pulsado sobre el retrato para
// cargar, suelta para disparar), hitmarkers, smokebomb y DO THE DEW.
// (La intro "Transicion-Scope" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("mlg")]
    public class Mikaela : Estilo
    {
        public override bool TextoHover => true;

        class Hit { public int X, Y, T = 14; }
        // estado que sobrevive al cambio de skin (script-level en c00lgui)
        static bool snApuntando; static int snCarga; static Point snPos = new Point(95, 75);
        static readonly List<Hit> hits = new List<Hit>();
        static int flash, hitsTotal, dew, lanzadas;
        Timer fxTimer, snTimer, humoTimer;

        public override void Entrar()
        {
            fxTimer = new Timer { Interval = 40 }; fxTimer.Tick += (s, e) => P.Seguro(FxTick);
            snTimer = new Timer { Interval = 100 }; snTimer.Tick += (s, e) => P.Seguro(SnTick);
            humoTimer = new Timer { Interval = 3000 }; humoTimer.Tick += (s, e) => { humoTimer.Stop(); P.Opacity = P.OpacidadBase; };
            var pb = P.Pb; if (pb == null) return;
            // Snipe: mantener pulsado para cargar, soltar para disparar
            pb.Cursor = Cursors.Cross;
            pb.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { snPos = e.Location; P.Seguro(SnipeInicio); } };
            pb.MouseMove += (s, e) => { snPos = e.Location; if (snApuntando) pb.Invalidate(); };
            pb.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) { snPos = e.Location; P.Seguro(SnipeDisparo); } };
            pb.Paint += (s, e) => P.Seguro(() => PintarPb(e.Graphics, pb));
        }
        public override void Salir()
        {
            foreach (var t in new[] { fxTimer, snTimer, humoTimer }) if (t != null) { t.Stop(); t.Dispose(); }
            fxTimer = snTimer = humoTimer = null;
            if (P != null && !P.IsDisposed && P.Opacity < P.OpacidadBase) P.Opacity = P.OpacidadBase;
        }

        // ---- efectos ----
        void FxTick()
        {
            for (int i = hits.Count - 1; i >= 0; i--) { hits[i].T--; if (hits[i].T <= 0) hits.RemoveAt(i); }
            if (flash > 0) flash--;
            P.Pb?.Invalidate();
            if (hits.Count == 0 && flash == 0 && !snApuntando) fxTimer.Stop();
        }
        void NuevoHit(int x, int y) { hits.Add(new Hit { X = x, Y = y }); fxTimer.Start(); }
        void SnTick()
        {
            snCarga++;
            if (snCarga == 20) { Sonido("carga"); Decir("CHARGED."); }
            if (snCarga == 60) { Sonido("sobrecarga"); Decir("OVERCHARGED. Esto va a doler."); }
            Invalidar();
        }
        void SnipeInicio()
        {
            if (P.Ocupado || snApuntando) return;
            snApuntando = true; snCarga = 0;
            Sonido("apuntar"); Decir("Apuntando... (suelta para disparar)");
            snTimer.Start(); fxTimer.Start();
        }
        void SnipeDisparo()
        {
            if (!snApuntando) return;
            snTimer.Stop(); snApuntando = false;
            // igual que en el juego: 0.5s sin cargar, 1.5s cargado (2s) y 2.5s sobrecargado (6s)
            string stun;
            if (snCarga >= 60) { stun = "2.5"; Sonido("disparoMax"); }
            else if (snCarga >= 20) { stun = "1.5"; Sonido("disparo"); }
            else { stun = "0.5"; Sonido("disparo"); }
            NuevoHit(snPos.X, snPos.Y);
            flash = 4; hitsTotal++;
            Decir($"¡Stun de {stun}s! {Azar(K.Clic)}");
            Invalidar();
        }

        // ---- ganchos ----
        public override void ClicActor(string id) { }   // Mikaela dispara al soltar el ratón (Snipe)
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            lanzadas++; hitsTotal++;
            NuevoHit((int)(Rnd.Next(30, 160) * App.K), (int)(Rnd.Next(25, 125) * App.K));
            if (lanzadas % 4 == 0) { dew++; Sonido("dew"); Decir("¡DO THE DEW! *Velocidad aumentada.*"); }
            else { Sonido("disparo"); Decir(linea); }
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"No tienes {b.Nombre}. Te abro la web. Rápido como un hitscan.");
        public override void NoEncontrada(BotonDef b) { Cara("clic", 2500); Decir($"Fallé el tiro: {b.Nombre} no existe. Eso nunca pasa. Nunca."); }
        public override void Idle(int r)
        {
            if (r < 40) { Sonido("humo"); P.Opacity = 0.35; humoTimer.Stop(); humoTimer.Start(); Decir("*Smokebomb.* Ahora no me ves."); }
            else if (r < 52) { Cara("clic", 2500); Decir("¡¿Un Terminator?! ...falsa alarma."); }
            else Decir(Azar(K.Idle));
        }

        // ================= la intro (Transicion-Scope): la mira del francotirador =================
        public override bool Intro(string msg)
        {
            var ret = Img(K.S("Gif")); var placa = Img(K.S("TituloImg"));
            P.IRecursos.Add(ret); P.IRecursos.Add(placa);
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Black);
                double amp = Math.Max(0.0, 1 - p / 24.0);
                double cx = W / 2.0 + Math.Sin(p / 2.5) * 80 * amp, cy = H / 2.0 + Math.Cos(p / 3.3) * 38 * amp; float r = 118;
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse((float)(cx - r), (float)(cy - r), 2 * r, 2 * r);
                    g.SetClip(path);
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), C(57, 72, 191), C(229, 45, 45), 35f)) g.FillRectangle(br, 0, 0, W, H);
                    int s = (int)(250 * (1.0 + Math.Min(p, 30) * 0.012));
                    if (ret != null) g.DrawImage(ret, (int)(W / 2.0 - s / 2.0), (int)(H / 2.0 - s / 2.0), s, s);
                    using (var pen = new Pen(Color.Black, 2))
                    {
                        g.DrawLine(pen, (float)(cx - r), (float)cy, (float)(cx + r), (float)cy); g.DrawLine(pen, (float)cx, (float)(cy - r), (float)cx, (float)(cy + r));
                        for (int q = -3; q <= 3; q++) if (q != 0) g.DrawLine(pen, (float)(cx + q * 25), (float)(cy - 5), (float)(cx + q * 25), (float)(cy + 5));
                    }
                    g.FillEllipse(Brushes.Red, (float)(cx - 4), (float)(cy - 4), 8, 8);
                    g.ResetClip();
                    using (var pen = new Pen(C(30, 30, 30), 10)) g.DrawEllipse(pen, (float)(cx - r), (float)(cy - r), 2 * r, 2 * r);
                }
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    if (p < 30)
                    {
                        string txt; Brush col;
                        if (p < 12) { txt = "APUNTANDO..."; col = Brushes.White; } else if (p < 22) { txt = "CHARGED"; col = Brushes.Yellow; } else { txt = "OVERCHARGED"; col = Brushes.Red; }
                        using (var f = FntP("Arial Black", 12)) g.DrawString(txt, f, col, new RectangleF(0, H - 34, W, 30), fmt);
                    }
                }
                if (p >= 31)
                {
                    DibujarHit(g, W / 2f, H / 2f, 30);
                    if (placa != null) g.DrawImage(placa, (int)(W / 2.0 - 150), 8, 300, 94);
                    // Texto-Borde: borde negro de 8
                    using (var path = new GraphicsPath())
                    {
                        path.AddString("THE MVP", Familia("Arial Black"), 0, 30, new PointF(W / 2f - 92, H - 66), StringFormat.GenericDefault);
                        using (var pen = new Pen(Color.Black, 8) { LineJoin = LineJoin.Round }) using (var br = new SolidBrush(C(0, 255, 0))) { g.DrawPath(pen, path); g.FillPath(br, path); }
                    }
                }
                if (p >= 30 && p <= 33) using (var br = new SolidBrush(Color.FromArgb(Math.Min(255, (34 - p) * 60), 255, 255, 255))) g.FillRectangle(br, 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                switch (p) { case 1: Sonido("apuntar"); break; case 12: Sonido("carga"); break; case 22: Sonido("sobrecarga"); break; case 30: Sonido("disparoMax"); break; }
                if (p > 44) ov.Left -= ov.Width / 6;
            };
            P.IntroOverlay(51, pintar, alTick, msg);
            return true;
        }

        // ---- dibujo ----
        static void DibujarHit(Graphics g, float x, float y, float s)
        {
            using (var negro = new Pen(Color.Black, 5)) using (var blanco = new Pen(Color.White, 2.5f))
                foreach (var pen in new[] { negro, blanco })
                {
                    g.DrawLine(pen, x - s, y - s, x - s * 0.35f, y - s * 0.35f); g.DrawLine(pen, x + s, y - s, x + s * 0.35f, y - s * 0.35f);
                    g.DrawLine(pen, x - s, y + s, x - s * 0.35f, y + s * 0.35f); g.DrawLine(pen, x + s, y + s, x + s * 0.35f, y + s * 0.35f);
                }
        }

        // lo que se dibuja encima del retrato (mira, hitmarkers, fogonazo): Paint del PictureBox
        void PintarPb(Graphics g, PictureBox pb)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (snApuntando)
            {
                int x = snPos.X, y = snPos.Y;
                using (var rojo = new Pen(Color.Red, 2))
                {
                    g.DrawEllipse(rojo, x - 22, y - 22, 44, 44);
                    g.DrawLine(rojo, x - 30, y, x - 8, y); g.DrawLine(rojo, x + 8, y, x + 30, y);
                    g.DrawLine(rojo, x, y - 30, x, y - 8); g.DrawLine(rojo, x, y + 8, x, y + 30);
                }
                g.FillEllipse(Brushes.Red, x - 3, y - 3, 6, 6);
            }
            foreach (var h in hits.ToArray())
            {
                DibujarHit(g, h.X, h.Y, 12 * App.K);
                using (var f = Fnt("Arial Black", 9)) g.DrawString("+100", f, Brushes.Lime, h.X + 12, h.Y - 24 + h.T);
            }
            if (flash > 0) using (var br = new SolidBrush(Color.FromArgb(Math.Min(255, flash * 50), 255, 255, 255))) g.FillRectangle(br, 0, 0, pb.Width, pb.Height);
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // degradado azul -> rojo de PURSUITCORE con rayas diagonales
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), C(57, 72, 191), C(229, 45, 45), 35f)) g.FillRectangle(br, 0, 0, W, H);
            using (var ray = new Pen(Color.FromArgb(22, 255, 255, 255), 10))
                for (int x = -H; x < W; x += 34) g.DrawLine(ray, x, H, x + H, 0);
            using (var br = new SolidBrush(C(14, 14, 28))) g.FillRectangle(br, 0, 0, W, 52);
            using (var br = new SolidBrush(C(0, 255, 0))) g.FillRectangle(br, 0, 52, W, 3);
            if (P.Imgs.TryGetValue("titulo", out var tit) && tit != null) g.DrawImage(tit, 8, 4, 150, 47);
            // marco lima del retrato
            using (var pen = new Pen(C(0, 255, 0), 3)) g.DrawRectangle(pen, 408, 60, 193, 153);
            // barra de carga del Snipe
            g.FillRectangle(Brushes.Black, 410, 216, 190, 10);
            if (snApuntando)
            {
                var c = snCarga >= 60 ? Color.Red : snCarga >= 20 ? Color.Yellow : Color.White;
                using (var br = new SolidBrush(c)) g.FillRectangle(br, 410, 216, (int)(190 * Math.Min(1.0, snCarga / 60.0)), 10);
            }
            using (var pen = new Pen(C(0, 255, 0), 1)) g.DrawRectangle(pen, 410, 216, 190, 10);
            using (var f = FntP("Arial Black", 8)) using (var br = new SolidBrush(C(191, 239, 255)))
                g.DrawString($"HITMARKERS: {hitsTotal}    DO THE DEW: {dew}", f, br, 16, 280);
        }
    }
}
