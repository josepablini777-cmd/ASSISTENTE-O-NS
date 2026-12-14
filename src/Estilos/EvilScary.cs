// c00lgui (Estilo 'evil'): Evil Scary (Die of Death), LA RONDA ESPECIAL.
// Se acerca a saltitos ("rebotes"); cada 6 rebotes suena la alarma STALL y hace una carga de 8 saltos rápidos. Si llega hasta ti
// (distancia 0) te da un susto y vuelve al horizonte. Clic: PUNCH (lo aleja); clic durante la alarma o la carga: BLOCK.
// Cada app que abres hace ruido y le hace botar hacia ti. (La intro "Transicion-Evil" es a pantalla completa: fuera de este port.)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("evil")]
    public class EvilScary : Estilo
    {
        class Es { public double Dist = 100, Vis = 100; public int Rebotes, Prox, Cuenta, Paso = Rebote0, Sustos, Bloqueos, Fx, Hop; public string Fase = "lento"; public bool Gigante; }
        const int Rebote0 = 6000, AvisoMs = 2600, CargaIni = 430, CargaMin = 170, SustoMs = 1600;
        static Es es;            // sobrevive a los cambios de skin mientras sea la skin activa
        static Image susto;
        static int Ahora => Environment.TickCount;

        static Es Reset()
        {
            if (es == null) es = new Es { Gigante = Rnd_.Next(10) == 0, Prox = Ahora + Rebote0, Paso = CargaIni };
            return es;
        }
        static Random Rnd_ => App.Rnd;

        public override void Entrar() { Reset(); }
        public override void Salir() { es = null; if (susto != null) { susto.Dispose(); susto = null; } Sacudidor.Parar(); }

        void SonidoRebote() { double d = es.Dist; Sonido(d > 60 ? "lejos" : d > 30 ? "medio" : "cerca"); }
        void Rebote(double n)
        {
            var e = Reset();
            if (e.Gigante) n *= 1.6;
            e.Dist = Math.Max(0, e.Dist - n); e.Hop = 8;
            SonidoRebote();
            if (e.Dist <= 0) Susto();
        }
        void Susto()
        {
            var e = es;
            e.Sustos++; e.Fx = SustoMs / 50; e.Fase = "lento"; e.Rebotes = 0;
            e.Prox = Ahora + Rebote0 + SustoMs;
            Sonido("grito"); Sacudidor.Sacudir(14);
            DecirFijo(Azar(K.L("Atrapado")));
            e.Dist = 100;
        }

        public override void AlAbrirApp(BotonDef b, string linea) { Reset(); Rebote(4.0); Decir(linea); }
        public override void AbreWeb(BotonDef b) => Decir($"{b.Nombre.ToUpper()} NO ESTÁ INSTALADO. ABRIENDO LA WEB. *Evil Scary te mira cargarla. No parpadea. No tiene ojos.*");
        public override void NoEncontrada(BotonDef b) { Reset(); Rebote(3.0); Decir($"NO SE ENCUENTRA {b.Nombre.ToUpper()}. *Se lo ha comido. O lo ha atravesado. Da igual.*"); }

        public override void ClicActor(string id)
        {
            var e = Reset();
            if (e.Fase == "aviso" || e.Fase == "carga")
            {
                e.Bloqueos++; e.Dist = 100; e.Fase = "lento"; e.Rebotes = 0; e.Prox = Ahora + Rebote0;
                Sonido("violin");
                P.NuevoFlotante("LUCID NIGHTMARE", 450, 120, C(255, 220, 90), 20, "Arial Black");
                DecirFijo(Azar(K.L("Bloqueo")));
            }
            else
            {
                e.Dist = Math.Min(100, e.Dist + 12); e.Hop = 6;
                P.NuevoFlotante("PUNCH!", 560 + Rnd.Next(-40, 40), 130, C(255, 255, 255), 18, "Arial Black");
                Decir(Azar(K.Clic));
            }
            Invalidar();
        }

        public override void Idle(int r)
        {
            if (r < 40) Decir(Azar(K.Idle));
            else if (r < 55) { Reset(); Rebote(3.0); Decir("*Bota sin avisar.* ...el sonido ha sido más agudo esta vez."); }
            else Decir(Azar(K.Idle));
        }

        public override void Tick(int dt)
        {
            var e = Reset(); int ahora = Ahora;
            if (e.Fx > 0) e.Fx--;
            if (e.Hop > 0) e.Hop--;
            if (!P.Ocupado && ahora >= e.Prox)
            {
                switch (e.Fase)
                {
                    case "lento":
                        {
                            e.Rebotes++; int antes = e.Sustos; Rebote(5.0);
                            if (e.Sustos == antes)
                            {
                                if (e.Rebotes % (e.Gigante ? 4 : 6) == 0) { e.Fase = "aviso"; e.Prox = ahora + AvisoMs; Sonido("stall"); DecirFijo(Azar(K.L("Stall"))); }
                                else e.Prox = ahora + Rebote0;
                            }
                            break;
                        }
                    case "aviso": e.Fase = "carga"; e.Cuenta = e.Gigante ? 4 : 8; e.Paso = CargaIni; e.Prox = ahora; Sonido("violin"); break;
                    case "carga":
                        Rebote(7.0);
                        if (e.Fase == "carga")
                        {
                            e.Cuenta--; e.Paso = Math.Max(CargaMin, e.Paso - 35);
                            if (e.Cuenta <= 0) { e.Fase = "lento"; e.Prox = ahora + Rebote0; } else e.Prox = ahora + e.Paso;
                        }
                        break;
                }
            }
            e.Vis += (e.Dist - e.Vis) * 0.35;
            if (P.Actores.TryGetValue("E", out var a))
            {
                double c = 1.0 - e.Vis / 100.0;
                double w = (90 + 270 * c) * (e.Gigante ? 1.35 : 1.0), h = w * 114.0 / 300.0;
                double suelo = 176 + 104 * c - Math.Sin(e.Hop / 8.0 * Math.PI) * 14;
                double cx = 590 + Math.Sin(ahora / 1700.0) * 30 * (1 - c);
                a.Rect = new Rectangle((int)(cx - w / 2), (int)(suelo - h), (int)w, (int)h);
            }
            Invalidar();
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            var e = Reset(); int ahora = Ahora;
            // la baseplate de noche con niebla roja
            g.Clear(C(10, 4, 6));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.5f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(215, 8, 4, 6))) g.FillPath(b, pan);
                using (var p = new Pen(C(170, 20, 30), 2)) g.DrawPath(p, pan);
            }
            g.FillRectangle(Brushes.Black, 0, 0, W, 52);
            using (var b = new SolidBrush(C(170, 20, 30))) g.FillRectangle(b, 0, 52, W, 3);
            using (var ti = Img(K.S("TituloImg"))) if (ti != null) g.DrawImage(ti, 10, 4, 104, 46);

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);

            double cerca = 1.0 - e.Vis / 100.0;
            double pulso = App.Aj.Epilepsia ? 0.5 : 0.5 + 0.5 * Math.Sin(ahora / 260.0);
            using (var b = new SolidBrush(Color.FromArgb((int)(70 * cerca * cerca * (0.6 + 0.4 * pulso)), 160, 0, 10))) g.FillRectangle(b, 404, 56, W - 404, H - 56);
            if (e.Fase == "aviso")
            {
                bool on = App.Aj.Epilepsia || (ahora / 300) % 2 == 0;
                if (on) { float tw = AnchoTexto("⚠ STALL ⚠", "Arial Black", 26); TextoColor(g, "⚠ STALL ⚠", "Arial Black", 26, 580 - tw / 2, 64, C(255, 210, 40), C(0, 0, 0), 6); }
                TextoColor(g, "¡HAZ CLIC EN ÉL PARA BLOQUEARLO!", "Arial", 11, 470, 102, C(255, 255, 255), C(0, 0, 0), 4);
            }
            else if (e.Fase == "carga") TextoColor(g, "¡¡CARGA!!", "Arial Black", 24, 516, 64, C(230, 30, 40), C(0, 0, 0), 6);
            // el susto: la cara roja ocupa toda la pantalla
            if (e.Fx > 0)
            {
                if (susto == null) susto = Img(K.S("Susto"));
                double al = Math.Min(1.0, e.Fx / 10.0);
                if (susto != null)
                {
                    var cm = new ColorMatrix { Matrix33 = (float)al };
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        double z = 1.0 + (1 - al) * 0.3, sw = W * z, sh = sw * susto.Height / susto.Width;
                        if (sh < H * z) { sh = H * z; sw = sh * susto.Width / susto.Height; }
                        g.DrawImage(susto, new Rectangle((int)(W / 2 - sw / 2 + Rnd.Next(-6, 7)), (int)(H / 2 - sh / 2 + Rnd.Next(-4, 5)), (int)sw, (int)sh), 0, 0, susto.Width, susto.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            // abajo: distancia, rebotes, sustos y bloqueos
            var osc = C(235, 22, 10, 12); var cl = C(236, 220, 220);
            YtPastilla(g, 16, 280, 170, 24, osc, null, cl, 8);
            using (var f = FntP("Arial", 7.5, FontStyle.Bold)) using (var b = new SolidBrush(cl)) g.DrawString("DISTANCIA", f, b, 26, 285);
            double dv = e.Vis;
            using (var b = new SolidBrush(C(40, 16, 18))) g.FillRectangle(b, 92, 287, 86, 10);
            var colD = dv < 30 ? C(230, 30, 40) : dv < 60 ? C(230, 140, 40) : C(120, 200, 120);
            using (var b = new SolidBrush(colD)) g.FillRectangle(b, 92, 287, (float)(86 * dv / 100.0), 10);
            string fase;
            if (e.Fase == "aviso") fase = "⚠ STALL"; else if (e.Fase == "carga") fase = "¡CARGA!";
            else { int cada = e.Gigante ? 4 : 6; fase = $"rebote {e.Rebotes % cada}/{cada}"; }
            YtPastilla(g, 190, 280, 88, 24, osc, fase, cl, 8);
            YtPastilla(g, 282, 280, 116, 24, osc, $"😱 {e.Sustos}   🛡 {e.Bloqueos}", cl, 8.5f);
            if (e.Gigante) TextoColor(g, "GIGANTE", "Arial Black", 11, 690, 64, C(255, 210, 40), C(0, 0, 0), 4);
        }

        // el cartel de mensaje de Die of Death: caja oscura con borde rojo
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            using (var r = RutaRedonda(bu.X - 6, bu.Y - 4, bu.Width + 12, bu.Height + 8, 4))
            {
                using (var b = new SolidBrush(C(225, 22, 10, 12))) g.FillPath(b, r);
                using (var p = new Pen(C(170, 20, 30), 2)) g.DrawPath(p, r);
            }
        }

        // botón oscuro con borde rojo; al pasar el ratón, rojo sangre
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(0, 0, 0) : C(8, 4, 6));
            using (var r = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 4 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(150, 14, 24) : C(22, 10, 12))) g.FillPath(br, r);
                using (var p = new Pen(C(170, 20, 30), 1.6f * Z)) g.DrawPath(p, r);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(C(236, 220, 220))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
