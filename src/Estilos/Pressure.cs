// c00lgui (Estilo 'pressure'): Sebastian Solace, el vendedor de Pressure. Pasillo inundado del Hadal Blacksite, mostrador, tienda
// (los objetos ocupan la cuadrícula de botones), investigación al abrir apps, enfado y destello del Flash Beacon.
// Intro "Transicion-Vent": gateamos por la ventilación y se abre la rejilla de su tienda.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("pressure")]
    public class Pressure : Estilo
    {
        const string Fu = "Bahnschrift";

        class Objeto { public string Id, Nombre, Img; public int Precio; public bool Escaso; }

        // estado que sobrevive al cambio de skin (en c00lgui eran $script:)
        static bool modoTienda; static int investigacion = 10;
        static readonly List<string> inventario = new List<string>();
        static int visitas, comprasVisita, toques, enfadoFx, destello;
        static int ultimaVisita;

        readonly Dictionary<string, Image> iconos = new Dictionary<string, Image>();
        List<Objeto> tienda = new List<Objeto>();
        int acc;

        public override void Entrar()
        {
            tienda.Clear();
            foreach (var o in D.Arr(K["Tienda"]))
            {
                var d = D.Dic(o); if (d == null) continue;
                tienda.Add(new Objeto { Id = D.Str(d["Id"]), Nombre = D.Str(d["Nombre"]), Img = d.TryGetValue("Img", out var im) ? D.Str(im) : null, Precio = D.Int(d["Precio"]), Escaso = d.TryGetValue("Escaso", out var es) && D.Bool(es) });
            }
        }
        public override void Salir()
        {
            foreach (var i in iconos.Values) i?.Dispose();
            iconos.Clear();
            Sacudidor.Parar();
            // como Quitar-Skin en c00lgui
            modoTienda = false; toques = 0; enfadoFx = 0; destello = 0;
        }

        Image Icono(Objeto it)
        {
            if (string.IsNullOrEmpty(it.Img)) return null;
            if (!iconos.TryGetValue(it.Id, out var im)) { im = Img(it.Img); iconos[it.Id] = im; }
            return im;
        }
        void DibujarObjeto(Graphics g, string id, float x, float y, float s)
        {
            var it = tienda.Find(o => o.Id == id);
            var ic = it != null ? Icono(it) : null;
            if (ic != null) { g.DrawImage(ic, x, y, s, s); return; }
            // Flash Beacon: no hay dibujo en la wiki, así que es un faro amarillo
            using (var b = new SolidBrush(C(255, 220, 80))) g.FillEllipse(b, x + s * 0.2f, y + s * 0.15f, s * 0.6f, s * 0.6f);
            using (var b = new SolidBrush(C(60, 64, 70))) g.FillRectangle(b, x + s * 0.3f, y + s * 0.62f, s * 0.4f, s * 0.3f);
        }

        // ================= la intro (Transicion-Vent) =================
        public override bool Intro(string msg)
        {
            var vFondo = Img(K.S("IntroImg")); var vTienda = Img(K.S("FondoImg")); var vSeb = Img(K.S("Gif"));
            string linea = "SEBASTIAN: " + Azar(K.L("Respiradero"));
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                float cx = W / 2f, cy = H / 2f;
                if (p < 34)
                {
                    double z = 1.0 + p * 0.04, bob = Math.Sin(p * 0.9) * 7;
                    if (vFondo != null) ImagenCubrir(g, vFondo, (float)((W - W * z) / 2), (float)((H - H * z) / 2 + bob), (float)(W * z), (float)(H * z), 0.5f, 0.55f); else g.Clear(C(20, 6, 6));
                    float ix = 150 + (p % 6) * 2, iy = 70;
                    using (var m = new SolidBrush(C(235, 20, 22, 26))) using (var lin = new Pen(C(60, 64, 70), 3))
                    {
                        g.FillPolygon(m, new[] { new PointF(0, 0), new PointF(W, 0), new PointF(W - ix, iy), new PointF(ix, iy) });
                        g.FillPolygon(m, new[] { new PointF(0, H), new PointF(W, H), new PointF(W - ix, H - iy), new PointF(ix, H - iy) });
                        g.DrawLine(lin, 0, 0, ix, iy); g.DrawLine(lin, W, 0, W - ix, iy); g.DrawLine(lin, 0, H, ix, H - iy); g.DrawLine(lin, W, H, W - ix, H - iy);
                        for (int i = 0; i < 6; i++) { double d = (i * 0.17 + p * 0.03) % 1.0; float rx = (float)(ix * (1 - d)), ry = (float)(iy * (1 - d)); g.DrawLine(lin, rx, H - ry, W - rx, H - ry); }
                    }
                    using (var mask = new GraphicsPath(FillMode.Alternate))
                    {
                        mask.AddRectangle(new RectangleF(-10, -10, W + 20, H + 20)); mask.AddEllipse((float)(cx - 170), (float)(cy - 110 + bob), 340, 220);
                        using (var b = new SolidBrush(C(225, 0, 0, 0))) g.FillPath(b, mask);
                    }
                    TextoContorno(g, "*Gateando por la ventilación...*", "Bahnschrift", 16, 20, H - 34, C(220, 240, 245), 3);
                }
                else
                {
                    if (vTienda != null) ImagenCubrir(g, vTienda, 0, 0, W, H, 0.0f, 0.45f); else g.Clear(C(8, 10, 14));
                    using (var b = new SolidBrush(C(90, 0, 10, 16))) g.FillRectangle(b, 0, 0, W, H);
                    if (vSeb != null && p >= 40)
                    {
                        double t = Math.Min(1.0, (p - 40) / 10.0), e = 1 - Math.Pow(1 - t, 3);
                        double sh = H * 0.92, sw = vSeb.Width * sh / vSeb.Height;
                        g.DrawImage(vSeb, (float)(W + 20 - e * (sw + 80)), (float)(H - sh + 8 + Math.Sin(p / 3.0) * 3), (float)sw, (float)sh);
                    }
                    if (p < 46)
                    {
                        float sube = Math.Max(0, (p - 36) * 34);
                        using (var rej = new SolidBrush(C(50, 54, 60))) using (var bor = new Pen(C(22, 24, 28), 3))
                        {
                            using (var b = new SolidBrush(C(200, 0, 0, 0))) g.FillRectangle(b, 0, 0 - sube, W, H);
                            for (int y = 10; y < H; y += 22) { g.FillRectangle(rej, 30, y - sube, W - 60, 12); g.DrawRectangle(bor, 30, y - sube, W - 60, 12); }
                        }
                        using (var pn = new Pen(C(70, 74, 80), 10)) g.DrawRectangle(pn, 20, 5 - sube, W - 40, H - 10);
                    }
                    if (p >= 48)
                    {
                        using (var b = new SolidBrush(C(215, 4, 6, 8))) g.FillRectangle(b, 30, H - 52, W - 60, 40);
                        using (var b = new SolidBrush(C(70, 190, 200))) g.FillRectangle(b, 30, H - 52, 4, 40);
                        int n = Math.Min(linea.Length, (p - 48) * 3);
                        using (var f = FntP("Bahnschrift", 12, FontStyle.Bold)) using (var b = new SolidBrush(C(235, 245, 248))) g.DrawString(linea.Substring(0, n), f, b, 44, H - 46);
                    }
                }
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) Sonido("conducto");
                if (p == 35) Sonido("rejilla");
                if (p > 70) ov.Top -= ov.Height / 5;
            };
            P.IntroOverlay(76, pintar, alTick, msg);
            P.IRecursos.Add(vFondo); P.IRecursos.Add(vTienda); P.IRecursos.Add(vSeb);
            return true;
        }

        // ================= tienda =================
        public override bool MostrarPaginaPropia()
        {
            if (!modoTienda || tienda.Count == 0) return false;
            int i = 0;
            foreach (var it in tienda)
            {
                var b = P.NuevoBoton(it.Nombre, (i % 3) * 128, (i / 3) * 44, 120, 36);
                b.Font = Fnt(b.Font.FontFamily.Name, 7.5, FontStyle.Bold);
                b.Tag = it;
                var o = it; b.Click += (s, e) => P.Seguro(() => Comprar(o));
                Escalar(b); P.Grid.Controls.Add(b); i++;
                float ico = b.Height - 8 * App.K;   // el dibujo a la izquierda y el precio a la derecha
                b.Font = G.Encajar(b.Text, b.Font, b.Width - ico - 34 * App.K, b.Height - 4 * App.K);
            }
            var bs = P.NuevoBoton("Salir", (i % 3) * 128, (i / 3) * 44, 120, 36);
            bs.Click += (s, e) => P.Seguro(TiendaSalir);
            Escalar(bs); P.Grid.Controls.Add(bs); P.Encajar(bs);
            P.PonerPagina("Tienda");
            return true;
        }
        void TiendaEntrar()
        {
            int ahora = Environment.TickCount;
            if (ahora - ultimaVisita > 90000) visitas = 0;   // el temporizador de 90 s de c00lgui
            ultimaVisita = ahora;
            visitas++; comprasVisita = 0; toques = 0;
            modoTienda = true; P.ModoSkins = false;
            if (visitas >= 4) { Enfado(Azar(K.L("Entrar3"))); visitas = 2; }
            else if (visitas >= 2) Decir(Azar(K.L("Entrar2")));
            else Decir(Azar(K.L("Entrar")));
            P.MostrarPagina(); Invalidar();
        }
        void TiendaSalir()
        {
            modoTienda = false;
            Decir(comprasVisita == 0 ? Azar(K.L("SalirSinComprar")) : Azar(K.L("Salir")));
            P.MostrarPagina(); Invalidar();
        }
        void Comprar(Objeto it)
        {
            if (investigacion < it.Precio) { Decir(Azar(K.L("Pobre"))); P.ActorGolpe("S"); return; }
            investigacion -= it.Precio; comprasVisita++;
            inventario.Add(it.Id); while (inventario.Count > 5) inventario.RemoveAt(0);
            Sonido("compra");
            P.NuevoFlotante("-" + it.Precio, 150, 262, C(255, 190, 70), 22, Fu);
            if (it.Id == "flash")
            {
                // le enciende el Flash Beacon en la cara
                Sonido("flash"); destello = 12; P.ActorGolpe("S"); Sacudidor.Sacudir(8);
                Decir(Azar(new[] { "¡¡GAAAAAAAH!!", "*GEURH* ...No. Lo. Vuelvas. A. Hacer." }));
            }
            else if (it.Id == "pilas") Decir(Azar(K.L("ComprarPilas")));
            else if (it.Escaso) Decir(Azar(K.L("ComprarEscaso")));
            else Decir(Azar(K.L("Comprar")));
            Invalidar();
        }
        void Enfado(string texto)
        {
            enfadoFx = 26; P.ActorGolpe("S"); Sacudidor.Sacudir(14);
            P.NuevoFlotante("GET. OUT!", 480, 90, C(255, 40, 40), 42, Fu);
            Decir(texto);
        }

        public override void ClicActor(string id)
        {
            if (modoTienda)
            {
                // tocarle dentro de la tienda: se enfada cada vez más
                toques++; P.ActorGolpe("S");
                if (toques >= 7) { Enfado("Te lo advertí..."); toques = 0; }
                else { var t = K.L("Tocar"); Decir(t[Math.Min(toques - 1, t.Count - 1)]); }
                return;
            }
            TiendaEntrar();
        }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            investigacion += 2; P.NuevoFlotante("+2", 150, 262, C(120, 230, 240), 22, Fu); Decir(linea); Invalidar();
        }
        public override void Idle(int r)
        {
            if (r < 52 && !modoTienda) Decir(Azar(K.L("Respiradero")));
            else if (r < 60) Decir("Ese parecía un poco distinto de lo normal. Hmm. Me pregunto qué le pasa.");
            else Decir(Azar(K.Idle));
        }

        // Efectos-Caza (la parte de Sebastian): enfado y destello
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50)
            {
                acc -= 50;
                bool hay = false;
                if (enfadoFx > 0) { enfadoFx--; hay = true; }
                if (destello > 0) { destello--; hay = true; }
                if (hay) { P.InvalidarEscena(); P.Invalidate(new Rectangle(0, (int)(268 * App.K), (int)(400 * App.K), (int)(40 * App.K))); }
            }
        }

        // ================= escena =================
        public override void PintarEscena(Graphics g, int W, int H)
        {
            // un pasillo inundado del Hadal Blacksite (captura del juego), donde Sebastian monta su tienda
            g.Clear(C(6, 8, 12));
            ImagenCubrir(g, K.S("FondoImg"), 0, 0, W, H, 0.5f, 0.42f);
            using (var b = new SolidBrush(C(38, 90, 170, 200))) g.FillRectangle(b, 0, 0, W, H);
            Degradado(g, 0, 0, 420, H, C(228, 8, 10, 14), C(165, 8, 10, 14), 0);
            Degradado(g, 420, 0, 70, H, C(165, 8, 10, 14), C(0, 8, 10, 14), 0);
            Brillo(g, 450, 20, 300, 260, C(70, 255, 200, 110), C(0, 255, 200, 110));
            Degradado(g, 400, 150, W - 400, H - 150, C(0, 40, 140, 150), C(70, 40, 140, 150), 90);
            // cables y una lámpara colgando del techo
            using (var cab = new Pen(C(200, 20, 24, 30), 2)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.DrawBezier(cab, 430, 58, 520, 80, 640, 70, 760, 62); g.DrawLine(cab, 712, 58, 712, 92); }
            using (var b = new SolidBrush(C(40, 46, 54))) g.FillPie(b, 698, 86, 28, 22, 180, 180);
            using (var b = new SolidBrush(C(255, 214, 140))) g.FillEllipse(b, 706, 94, 12, 8);
            Brillo(g, 672, 70, 80, 70, C(120, 255, 210, 140), C(0, 255, 210, 140));
            // barra metálica con franja de peligro
            using (var b = new SolidBrush(C(245, 8, 10, 14))) g.FillRectangle(b, 0, 0, W, 52);
            using (var b = new SolidBrush(C(70, 190, 200))) g.FillRectangle(b, 0, 52, W, 2);
            using (var am = new SolidBrush(C(255, 190, 70))) g.FillRectangle(am, 0, 54, W, 4);
            using (var ng = new SolidBrush(C(8, 10, 14)))
                for (int x = -10; x < W; x += 14) g.FillPolygon(ng, new[] { new PointF(x, 54), new PointF(x + 6, 54), new PointF(x + 2, 58), new PointF(x - 4, 58) });

            P.PintarActores(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // mostrador de la tienda, delante de Sebastian
            int mx = 426, my = 222, mw = W - mx;
            using (var b = new SolidBrush(C(92, 102, 112))) g.FillRectangle(b, mx, my, mw, 6);
            using (var b = new SolidBrush(C(150, 162, 172))) g.FillRectangle(b, mx, my, mw, 2);
            using (var fr = new LinearGradientBrush(new Rectangle(mx, my + 6, mw, 40), C(40, 46, 54), C(16, 20, 26), 90f)) g.FillRectangle(fr, mx, my + 6, mw, 40);
            using (var b = new SolidBrush(C(110, 120, 130)))
                foreach (float rx in new float[] { mx + 8, mx + mw / 2f, W - 12 }) foreach (float ry in new float[] { my + 12, my + 30 }) g.FillEllipse(b, rx, ry, 4, 4);
            // objetos a la venta encima del mostrador
            DibujarObjeto(g, "linterna", 436, my - 22, 24);
            DibujarObjeto(g, "pilas", 462, my - 18, 20);
            DibujarObjeto(g, "botiquin", 704, my - 24, 26);
            DibujarObjeto(g, "splorg", 732, my - 20, 22);
            // cartel: se enciende cuando la tienda está abierta
            bool on = modoTienda || (Environment.TickCount / 900) % 2 == 0;
            Color cl = modoTienda ? C(255, 190, 70) : on ? C(120, 200, 210) : C(60, 90, 96);
            using (var b = new SolidBrush(C(8, 10, 14))) g.FillRectangle(b, 520, my + 10, 160, 22);
            using (var p = new Pen(cl, 1)) g.DrawRectangle(p, 520, my + 10, 160, 22);
            string cartel = modoTienda ? "SEBASTIAN'S SHOP · OPEN" : "SEBASTIAN'S SHOP";
            float tw = AnchoTexto(cartel, Fu, 12);
            TextoContorno(g, cartel, Fu, 12, 600 - tw / 2, my + 13, cl, 2);
            // destello del Flash Beacon y enfado (GET. OUT!)
            if (destello > 0) using (var b = new SolidBrush(Color.FromArgb(Math.Min(255, destello * 22), 255, 255, 240))) g.FillRectangle(b, 400, 56, W - 400, H - 56);
            if (enfadoFx > 0) using (var b = new SolidBrush(Color.FromArgb((int)(Math.Min(1.0, enfadoFx / 10.0) * 120), 200, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
            // investigación y los últimos objetos comprados
            using (var b = new SolidBrush(C(120, 230, 240))) g.FillRectangle(b, 18, 279, 7, 14);
            using (var b = new SolidBrush(C(220, 240, 245))) g.FillRectangle(b, 16, 277, 11, 3);
            TextoContorno(g, "INVESTIGACIÓN  " + investigacion, Fu, 14, 32, 276, C(220, 240, 245), 3);
            for (int i = 0; i < 5; i++)
            {
                int sx = 222 + i * 34;
                using (var b = new SolidBrush(C(160, 10, 14, 18))) g.FillRectangle(b, sx, 272, 30, 30);
                using (var p = new Pen(C(70, 190, 200), 1)) g.DrawRectangle(p, sx, 272, 30, 30);
                if (i < inventario.Count) DibujarObjeto(g, inventario[i], sx + 2, 274, 26);
            }

            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }
        static void Brillo(Graphics g, float x, float y, float w, float h, Color centro, Color borde)
        {
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(x, y, w, h);
                using (var pg = new PathGradientBrush(p) { CenterColor = centro, SurroundColors = new[] { borde } }) g.FillPath(pg, p);
            }
        }

        // subtítulos del juego: caja oscura con el nombre de quien habla
        void Burbuja(Graphics g)
        {
            var bu = K.Burbuja; if (bu.IsEmpty) return;
            float x = bu.X - 6, y = bu.Y - 4, w = bu.Width + 12, h = bu.Height + 8;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var r = RutaRedonda(x, y, w, h, 6))
            {
                using (var b = new SolidBrush(C(215, 4, 6, 8))) g.FillPath(b, r);
                using (var p = new Pen(C(70, 190, 200), 1.5f)) g.DrawPath(p, r);
            }
            using (var b = new SolidBrush(C(70, 190, 200))) g.FillRectangle(b, x, y + 6, 3, h - 12);
            using (var t2 = RutaRedonda(x + 10, y - 12, 86, 16, 6)) using (var b = new SolidBrush(C(70, 190, 200))) g.FillPath(b, t2);
            using (var f = FntP(Fu, 7.5, FontStyle.Bold)) using (var b = new SolidBrush(C(6, 10, 14))) g.DrawString("SEBASTIAN", f, b, x + 16, y - 12);
        }

        // placa metálica con esquinas ámbar; en la tienda muestra el objeto y su precio
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K, W = b.Width, H = b.Height;
            bool enBarra = b.Parent == P && b.Top < (int)(52 * Z);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(8, 10, 14) : C(12, 16, 20));
            using (var br = new SolidBrush(hover ? C(36, 96, 104) : C(20, 26, 32))) g.FillRectangle(br, 0, 0, W, H);
            using (var p = new Pen(C(70, 190, 200), Z)) g.DrawRectangle(p, Z / 2, Z / 2, W - Z, H - Z);
            using (var esq = new Pen(C(255, 190, 70), 2 * Z))
            {
                float L = 6 * Z;
                g.DrawLines(esq, new[] { new PointF(Z, Z + L), new PointF(Z, Z), new PointF(Z + L, Z) });
                g.DrawLines(esq, new[] { new PointF(W - Z, H - Z - L), new PointF(W - Z, H - Z), new PointF(W - Z - L, H - Z) });
            }
            if (b.Tag is Objeto it)
            {
                float s = H - 8 * Z;
                DibujarObjeto(g, it.Id, 4 * Z, 4 * Z, s);
                using (var fi = new StringFormat { LineAlignment = StringAlignment.Center })
                using (var br = new SolidBrush(C(220, 240, 245))) g.DrawString(it.Nombre, b.Font, br, new RectangleF(s + 7 * Z, 0, W - s - 34 * Z, H), fi);
                using (var fd = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                using (var br = new SolidBrush(C(255, 190, 70))) g.DrawString(it.Precio.ToString(), b.Font, br, new RectangleF(0, 0, W - 6 * Z, H), fd);
            }
            else
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (var br = new SolidBrush(hover ? C(255, 255, 255) : C(220, 240, 245))) g.DrawString(b.Text, b.Font, br, HuecoBoton(b), fmt);
            return true;
        }
    }
}
