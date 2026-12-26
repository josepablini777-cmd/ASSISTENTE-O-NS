// =====================================================================
//  GUÍA DEL PANDA (c00lgui: Abrir-Guia, Guia-Paso, Guia-Avanzar, Cerrar-Guia, Pintar-Guia, $guiaTimer y $guiaInicio).
//  La primera vez que se abre el panel, el panda rojo explica lo básico. Se vuelve a ver desde Ajustes > Guía del panda.
// =====================================================================
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        static readonly Color GuiaNaranja = G.C(232, 110, 40);
        // cada paso: qué se ilumina (nada, botones, paginas, skins, personaje, ajustes, barra) y el texto
        static string[][] PasosGuia => !Disposicion.Og ? pasosGuia : pasosGuia.Where(p => p[0] != "buscar").Select(p => p[0] == "paginas" ? new[] { "paginas", "Con < y > cambias de página. En las siguientes están los enlaces, las herramientas y algunas cosas más." } : p).ToArray();
        static readonly string[][] pasosGuia =
        {
            new[] { "nada", "¡Hola! Bienvenido a c00lgui. Soy el panda rojo de JOSEPABLINI CORPORATION y te voy a enseñar lo básico del panel. Es muy rápido, ¡prometido!" },
            new[] { "botones", "Estos botones abren tus cosas con un clic: YouTube, Word, Excel, el Bloc de notas... Si no tienes una app de Office instalada, te abro su versión web." },
            new[] { "paginas", "Estas pestañas ordenan los botones por temas. En MÁS USADOS salen los que más abres. También puedes cambiar de pestaña con la rueda del ratón." },
            new[] { "buscar", "¿No encuentras algo? Escribe su nombre, sin pulsar nada antes, y dale a Intro. A la derecha ves cuánto trabajan el procesador y la memoria del PC." },
            new[] { "skins", "En Skins cambias de personaje. Cada uno tiene su estilo, sus frases, su intro y su minijuego. Van por grupos (YouTube, Roblox...) y el panel recuerda el último que elegiste." },
            new[] { "personaje", "Este es tu asistente. Hazle clic y te contesta (o pasa algo, según la skin). Con clic derecho llama a otro personaje y se ponen a discutir." },
            new[] { "ajustes", "En Ajustes quitas el sonido o las intros, cambias el tamaño y la opacidad... y con \"Editar botones\" pones tus propios botones en el orden que quieras." },
            new[] { "barra", "Para mover el panel, arrástralo desde el título de arriba. Con _ lo minimizas y con X lo cierras." },
            new[] { "nada", "Las intros tienen un botón SALTAR abajo a la derecha. Si quieres volver a verme, estoy en Ajustes → Guía del panda. ¡Eso es todo! Fear the Spaggety Code, Build the Larp." },
        };

        class EstadoGuia
        {
            public int Paso, Pos; public double Fase; public Bitmap Foto; public Image Panda; public Rectangle Rect; public bool Izq;
            public System.Windows.Forms.Panel Ov; public Button Sig, Atras, Saltar;
        }
        EstadoGuia guia;
        public bool GuiaAbierta => guia != null;
        readonly Timer guiaTimer = new Timer { Interval = 30 }, guiaInicio = new Timer { Interval = 250 };
        int guiaCalma;
        bool guiaInit;

        // la primera vez: espera a que acaben el logo y la intro, y sale la guía (se llama desde Arranque)
        void IniciarGuiaPrimeraVez()
        {
            if (!guiaInit)
            {
                guiaInit = true;
                guiaTimer.Tick += (s, e) => Seguro(GuiaTick);
                guiaInicio.Tick += (s, e) => Seguro(GuiaInicioTick);
            }
            guiaCalma = 0; guiaInicio.Start();
        }
        void GuiaInicioTick()
        {
            if (App.Aj.Guia) { guiaInicio.Stop(); return; }
            if (Ocupado || IntroActiva || Discutiendo || WindowState == FormWindowState.Minimized) { guiaCalma = 0; return; }
            guiaCalma++;
            if (guiaCalma >= 6) { guiaInicio.Stop(); if (PrimeraSkin.Vista) AbrirGuia(); else PrimeraSkin.Mostrar(() => { guiaCalma = 0; guiaInicio.Start(); }); }
        }
        void GuiaTick()
        {
            var e = guia; if (e == null) { guiaTimer.Stop(); return; }
            e.Fase += 0.12;
            var txt = PasosGuia[e.Paso][1]; if (e.Pos < txt.Length) e.Pos = Math.Min(txt.Length, e.Pos + 2);
            e.Ov.Invalidate();
        }

        static Control BuscarControl(Control padre, string texto)
        {
            foreach (Control c in padre.Controls)
            {
                if (!c.Visible) continue;
                if (c.Text == texto) return c;
                var h = BuscarControl(c, texto); if (h != null) return h;
            }
            return null;
        }
        Rectangle RectControl(Control c) { var p = PointToClient(c.PointToScreen(Point.Empty)); return new Rectangle(p.X, p.Y, c.Width, c.Height); }
        // lo que hay que iluminar, en píxeles de la ventana
        Rectangle RectGuia(string que)
        {
            float Z = App.K; int cw = ClientSize.Width, ch = ClientSize.Height;
            switch (que)
            {
                case "botones": if (Grid != null) return RectControl(Grid); break;
                case "paginas": if (Disposicion.Og && bAnt != null) return Rectangle.Union(RectControl(bAnt), RectControl(bSig)); if (Tabs != null) return RectControl(Tabs); break;
                case "buscar": if (Barra != null) return RectControl(Barra); break;
                case "skins": { var c = BuscarControl(this, "Skins"); if (c != null) return RectControl(c); break; }
                case "ajustes": { var c = BuscarControl(this, "Ajustes"); if (c != null) return RectControl(c); break; }
                case "personaje": if (!Sk.ConActores && !Sk.ConGif) return RectControl(Status); return new Rectangle((int)(404 * Z), (int)(56 * Z), (int)(cw - 410 * Z), (int)((AltoEscena - 62) * Z));
                case "barra": return new Rectangle(0, 0, cw, (int)(52 * Z));
            }
            return Rectangle.Empty;
        }

        Button GuiaBoton(string texto, Action accion, Color fondo)
        {
            var b = new Button { Text = texto, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            b.Font = G.Fnt("Segoe UI", 8.5, FontStyle.Bold); b.ForeColor = Color.White; b.BackColor = fondo;
            b.FlatAppearance.BorderColor = Color.White; b.FlatAppearance.BorderSize = Math.Max(1, (int)(1.5 * App.K));
            b.FlatAppearance.MouseOverBackColor = G.C(255, 150, 70);
            b.Size = new Size((int)(112 * App.K), (int)(26 * App.K));
            b.Click += (s, e) => Seguro(accion);
            guia.Ov.Controls.Add(b); return b;
        }

        public void AbrirGuia()
        {
            if (guia != null || Ocupado || WindowState == FormWindowState.Minimized) return;
            if (!guiaInit) { guiaInit = true; guiaTimer.Tick += (s, e) => Seguro(GuiaTick); guiaInicio.Tick += (s, e) => Seguro(GuiaInicioTick); }
            FinDiscusion(true);
            if (ModoSkins) { ModoSkins = false; MostrarPagina(); }
            VentanaAjustes.CerrarAjustes();
            Refresh();
            // foto del panel: se ve detrás, oscurecida, con la parte que explica iluminada
            var foto = new Bitmap(Width, Height);
            DrawToBitmap(foto, new Rectangle(0, 0, Width, Height));
            Transicion = true;
            var ov = new System.Windows.Forms.Panel { Location = Point.Empty, Size = ClientSize, BackColor = Color.Black };
            G.DobleBuffer(ov);
            guia = new EstadoGuia { Foto = foto, Panda = G.Img(@"skins\guia\panda.png"), Ov = ov };
            ov.Paint += (s, e) => Seguro(() => PintarGuia(e.Graphics));
            ov.MouseDown += (s, e) => Seguro(GuiaAvanzar);
            guia.Sig = GuiaBoton("Siguiente  ▶", GuiaAvanzar, GuiaNaranja);
            guia.Atras = GuiaBoton("◀  Atrás", () => { if (guia.Paso > 0) GuiaPaso(guia.Paso - 1); }, G.C(60, 50, 48));
            guia.Saltar = GuiaBoton("Saltar guía", CerrarGuia, G.C(40, 36, 36));
            Controls.Add(ov); ov.BringToFront();
            GuiaPaso(0);
            guiaTimer.Start();
        }

        // coloca al panda, el bocadillo y los botones en el lado contrario a lo que se ilumina
        void GuiaPaso(int n)
        {
            var e = guia; e.Paso = n; e.Pos = 0;
            e.Rect = RectGuia(PasosGuia[n][0]);
            int cw = ClientSize.Width;
            e.Izq = !e.Rect.IsEmpty && (e.Rect.X + e.Rect.Width / 2.0) > cw / 2.0;
            float Z = App.K, W = cw / Z, H = ClientSize.Height / Z;
            float x0 = e.Izq ? 8 : W - 352;
            // los botones, uno debajo de otro, en el lado de dentro (al lado del panda)
            float bx = e.Izq ? x0 + 344 - 112 : x0;
            int i = 0;
            foreach (var b in new[] { e.Sig, e.Atras, e.Saltar }) { b.Location = new Point((int)(bx * Z), (int)((H - 104 + i * 32) * Z)); i++; }
            bool ultimo = n >= PasosGuia.Length - 1;
            e.Sig.Text = ultimo ? "¡Entendido!" : "Siguiente  ▶";
            e.Atras.Visible = n > 0; e.Saltar.Visible = !ultimo;
            e.Ov.Invalidate();
        }
        public void GuiaAvanzar()
        {
            var e = guia; if (e == null) return;
            var txt = PasosGuia[e.Paso][1];
            if (e.Pos < txt.Length) { e.Pos = txt.Length; e.Ov.Invalidate(); return; }   // primero termina de escribir
            if (e.Paso >= PasosGuia.Length - 1) CerrarGuia(); else GuiaPaso(e.Paso + 1);
        }
        public int GuiaPasoActual => guia?.Paso ?? -1;
        public int GuiaPasos => PasosGuia.Length;
        public void CerrarGuia()
        {
            var e = guia; if (e == null) return;
            guiaTimer.Stop();
            Controls.Remove(e.Ov); e.Ov.Dispose();
            e.Foto?.Dispose(); e.Panda?.Dispose();
            guia = null; Transicion = false;
            App.Aj.Guia = true; App.Aj.Guardar();
            Invalidate();
            Decir(App.Azar(Sk.Hola), "abiertos");
        }

        void PintarGuia(Graphics g)
        {
            var e = guia; if (e == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            float Z = App.K; int cw = e.Ov.Width, ch = e.Ov.Height;
            g.DrawImage(e.Foto, 0, 0, e.Foto.Width, e.Foto.Height);
            // todo oscuro menos lo que se explica, que se marca con un borde naranja que late
            using (var reg = new Region(new Rectangle(0, 0, cw, ch)))
            using (var osc = new SolidBrush(G.C(175, 0, 0, 0)))
            {
                if (!e.Rect.IsEmpty) reg.Exclude(Rectangle.Inflate(e.Rect, (int)(4 * Z), (int)(4 * Z)));
                g.FillRegion(osc, reg);
            }
            if (!e.Rect.IsEmpty)
            {
                int al = (int)(170 + 85 * Math.Sin(e.Fase * 1.6));
                using (var pen = new Pen(G.C(Math.Max(0, Math.Min(255, al)), 255, 150, 60), 3 * Z))
                    g.DrawRectangle(pen, e.Rect.X - (int)(4 * Z), e.Rect.Y - (int)(4 * Z), e.Rect.Width + (int)(8 * Z), e.Rect.Height + (int)(8 * Z));
            }
            // a partir de aquí, en las medidas del panel
            g.ScaleTransform(Z, Z);
            float W = cw / Z, H = ch / Z;
            float x0 = e.Izq ? 8 : W - 352;
            // el panda asomando por abajo, moviéndose un poco
            float ph = 170, pw = 220, px = 0, py = (float)(H - 160 + Math.Sin(e.Fase) * 3);
            if (e.Panda != null)
            {
                pw = e.Panda.Width * ph / e.Panda.Height;
                px = e.Izq ? x0 : x0 + 344 - pw;
                if (e.Izq) g.DrawImage(e.Panda, px + pw, py, -pw, ph); else g.DrawImage(e.Panda, px, py, pw, ph);
            }
            // bocadillo con el texto que se va escribiendo
            var txt = PasosGuia[e.Paso][1]; var vis = txt.Substring(0, Math.Min(txt.Length, e.Pos));
            using (var f = G.FntP("Segoe UI", 9.5, FontStyle.Bold))
            using (var fp = G.FntP("Segoe UI", 7.5, FontStyle.Bold))
            using (var nar = new SolidBrush(GuiaNaranja))
            using (var tinta = new SolidBrush(G.C(30, 26, 26)))
            {
                float alto = Math.Max(40, g.MeasureString(txt, f, 324).Height) + 30;
                float by = 60, bw = 344, tx = px + pw * 0.5f, bb = by + alto;
                using (var r = G.RutaRedonda(x0, by, bw, alto, 12))
                {
                    using (var sombra = new SolidBrush(G.C(90, 0, 0, 0))) using (var rs = G.RutaRedonda(x0 + 3, by + 4, bw, alto, 12)) g.FillPath(sombra, rs);
                    g.FillPath(Brushes.White, r);
                    var pico = new[] { new PointF(tx - 12, bb - 2), new PointF(tx + 12, bb - 2), new PointF(tx, bb + 14) };
                    g.FillPolygon(Brushes.White, pico);
                    using (var borde = new Pen(GuiaNaranja, 2.5f) { LineJoin = LineJoin.Round }) { g.DrawPath(borde, r); g.DrawLines(borde, pico); }
                }
                g.FillRectangle(Brushes.White, tx - 11, bb - 4, 22, 4);
                g.DrawString($"PANDA ROJO  ·  {e.Paso + 1}/{PasosGuia.Length}", fp, nar, x0 + 10, by + 6);
                g.DrawString(vis, f, tinta, new RectangleF(x0 + 10, by + 22, 324, alto - 24));
            }
        }

        // ---- ajustes que tocan la ventana (Aplicar-Ajustes) ----
        public void AplicarAjustesPanel()
        {
            TopMost = App.Aj.Encima;
            Opacity = OpacidadBase;
            switch (App.Aj.Charla)
            {
                case "mucha": idleTimer.Interval = 9000; idleTimer.Start(); break;
                case "poca": idleTimer.Interval = 45000; idleTimer.Start(); break;
                case "nunca": idleTimer.Stop(); break;
                default: idleTimer.Interval = 18000; idleTimer.Start(); break;
            }
        }
    }
}
