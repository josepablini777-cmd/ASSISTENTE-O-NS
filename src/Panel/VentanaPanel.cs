// La ventana principal del panel (en c00lgui: $form, Construir-UI, Mostrar-Pagina, Lanzar, Decir, Glitch, actores...).
// Lo común a todas las skins está aquí; lo propio de cada una va en su clase de src\Estilos (ver Estilo.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    // un personaje dibujado en la escena (Nuevo-Actor): sus imágenes (GIF, PNG o tiras), pose, fotograma y efectos
    public class Actor
    {
        public string Id;
        public Dictionary<string, Image> Imgs = new Dictionary<string, Image>();
        public Dictionary<string, (int n, int[] del)> Info = new Dictionary<string, (int, int[])>();
        public Dictionary<string, Bitmap[]> Tiras = new Dictionary<string, Bitmap[]>();
        public string Pose = "main", Base = "main";
        public int Frame, Acc, Hasta, Flash, Temblor, Dash, Salto;
        public Rectangle Rect;
        public bool Visible = true, Llenar, Respira, Baila, Pixel;
        public float Alfa = 1f, OX, OY;

        public Image Actual => Imgs.TryGetValue(Pose, out var i) ? i : null;
        public void SeleccionarFrame()
        {
            if (Tiras.TryGetValue(Pose, out var t)) { Imgs[Pose] = t[Frame % t.Length]; return; }
            var img = Actual;
            if (img != null && Info.TryGetValue(Pose, out var inf) && inf.n > 1)
                try { img.SelectActiveFrame(new FrameDimension(img.FrameDimensionsList[0]), Frame); } catch { }
        }
        public void Liberar()
        {
            foreach (var kv in Imgs) if (kv.Value != null && !Tiras.ContainsKey(kv.Key)) kv.Value.Dispose();
            foreach (var fr in Tiras.Values) foreach (var b in fr) b.Dispose();
            Imgs.Clear(); Tiras.Clear();
        }
    }

    // texto que sube y se desvanece (daño, balidos, corazones...)
    public class Flotante { public string Txt, F; public float X, Y, Tam; public int T = 30; public Color Col; }

    // caja del bocadillo: puede tener el foco para recibir la rueda del ratón
    public class CajaTexto : System.Windows.Forms.Panel
    {
        public CajaTexto()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            TabStop = false;
        }
    }

    public partial class VentanaPanel : Form
    {
        public const int PorPagina = 12;
        public Skin Sk;                     // la skin puesta ($script:skin)
        public string SkinNombre;
        public Estilo Es;                   // su comportamiento
        public Dictionary<string, Actor> Actores = new Dictionary<string, Actor>();
        public List<string> ActorIds = new List<string>();
        public List<Flotante> Flotantes = new List<Flotante>();
        public System.Windows.Forms.Panel Grid;
        public Label LblPag, Status;
        public CajaTexto Caja;
        public PictureBox Pb;               // la imagen del personaje en las skins con Gif (sin actores)
        public Dictionary<string, Image> Imgs = new Dictionary<string, Image>();   // imágenes de las skins con Gif (main, clic, raro...)
        public int Pagina, PagSkins;
        public bool ModoSkins, Glitching, Transicion, Discutiendo;
        public bool Ocupado => Glitching || Transicion;

        readonly Timer twTimer = new Timer { Interval = 30 }, actTimer = new Timer { Interval = 40 }, idleTimer = new Timer { Interval = 18000 }, gTimer = new Timer { Interval = 45 };
        int ultimoTick = App.Ahora, miraTapado = App.Ahora;

        public VentanaPanel()
        {
            App.Panel = this;   // antes de Construir: Tema.Recolorear lee la skin del panel (si no, todo sale en rojo)
            Text = "EXE";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            try { var ico = App.Ruta("icono.ico"); if (System.IO.File.Exists(ico)) Icon = new Icon(ico); } catch { }
            DobleBuffer(this);
            twTimer.Tick += (s, e) => Seguro(TwTick);
            actTimer.Tick += (s, e) => Seguro(ActTick);
            idleTimer.Tick += (s, e) => Seguro(IdleTick);
            gTimer.Tick += (s, e) => Seguro(GlitchTick);
            MouseDown += RatonAbajo; MouseMove += RatonMueve; MouseUp += (s, e) => drag = false;
            FormClosing += (s, e) =>
            {
                if (App.Aj.Posicion) { var si = WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location; App.Aj.X = si.X.ToString(); App.Aj.Y = si.Y.ToString(); App.Aj.Guardar(); }   // minimizado, donde estaba antes
                try { Es?.Salir(); } catch { }
                Herramientas.CerrarTodo();
            };
            SkinNombre = LeerSkin();
            Construir();
            ActivarSoltar(this);   // arrastrar archivos al panel (Soltar.cs)
            if (App.Aj.Posicion && int.TryParse(App.Aj.X, out var x) && int.TryParse(App.Aj.Y, out var y))
            {
                var r = new Rectangle(x, y, Width, Height);
                if (Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(r))) { StartPosition = FormStartPosition.Manual; Location = new Point(x, y); }
            }
            TopMost = App.Aj.Encima; VentanaHerr.VigilarPantalla();
            twTimer.Start(); actTimer.Start(); idleTimer.Start();
            Shown += (s, e) => MostrarAviso();   // siempre sale antes el aviso de epilepsia; al cerrarlo sigue Arranque
        }

        // cualquier error de un timer o un clic se apunta y el panel sigue (en c00lgui: el glitch de "error interceptado")
        public void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("panel", ex); AlgoRoto(); } }

        /// ajuste «Al abrir, ponerse»: una al azar o una distinta cada día (sin las del vault). null = la última
        public static string SkinDeHoy(DateTime hoy)
        {
            var modo = App.Aj.SkinAlAbrir; if (modo != "azar" && modo != "dia") return null; var ya = App.Aj.SkinDia.Split('|'); var d = hoy.ToString("yyyy-MM-dd"); if (modo == "dia" && ya[0] == d) return null;
            var l = App.OrdenSkins.Where(n => !App.Archivadas.Contains(n) && (ya.Length < 2 || n != ya[1])).ToList(); if (l.Count == 0) return null; var s = App.Azar(l); App.Aj.SkinDia = d + "|" + s; App.Aj.Guardar(); App.Escribir(App.Ruta("skin.txt"), new[] { s }, new System.Text.UTF8Encoding(true)); return s;
        }
        static string LeerSkin()
        {
            try { var otra = SkinDeHoy(DateTime.Today); if (otra != null) return otra; } catch (Exception ex) { App.Log("skin al abrir", ex); }
            // la primera vez (sin skin.txt) sale SeaDrive: la skin más tranquila
            try { var s = App.Leer(App.Ruta("skin.txt")).Trim(); if (App.Skins.ContainsKey(s)) return s; } catch { }
            return App.Skins.ContainsKey("SeaDrive") ? "SeaDrive" : App.OrdenSkins[0];
        }

        // ================= montar la skin (Construir-UI) =================
        public void Construir()
        {
            FinDiscusion(true);   // cambio de skin: la ventanita del invitado se cierra ya (Fin-Discusion $true)
            try { Es?.Salir(); } catch (Exception ex) { App.Log("Salir " + SkinNombre, ex); }
            Sk = App.Skins[SkinNombre];
            Es = Estilo.Crear(Disposicion.Og && Sk.Estilo == "hacker" ? "hacker-og" : Sk.Estilo);
            if (Pb != null) { Pb.Image = null; Controls.Remove(Pb); Pb.Dispose(); Pb = null; }
            foreach (var im in Imgs.Values) im?.Dispose();
            Imgs.Clear();
            foreach (var a in Actores.Values) a.Liberar();
            Actores.Clear(); ActorIds.Clear(); Flotantes.Clear();
            // OJO: Controls.Clear() solo los quita de la lista; sus ventanitas seguían vivas y a veces se quedaban
            // pintadas detrás de la skin nueva (botones de c00lgui y tarjetas del menú de skins encima de SeaDrive).
            // Se destruyen de verdad.
            var viejos = Controls.Cast<Control>().ToList();
            Controls.Clear();
            foreach (var c in viejos) { try { c.Dispose(); } catch (Exception ex) { App.Log("Construir quitar", ex); } }
            var k = Sk; int T = k.Top, W = k.Ancho;
            var dis = Es.Disp; Size = new Size(W, k.Alto + dis.Barra);
            BackColor = k.Fondo;
            Opacity = OpacidadBase;
            Text = SkinNombre;

            bool privada = EsPrivada(k.FuenteTitulo) || EsPrivada(k.Fuente) || EsPrivada(k.BurFuente);
            int xTit = k.Tiene("TituloX") ? k.I("TituloX") : k.Estilo == "web" ? 48 : 12;
            var titulo = new Label
            {
                Text = k.Titulo, Font = Fnt(k.FuenteTitulo, 20, k.FuenteTitulo == "Impact" ? FontStyle.Regular : FontStyle.Bold),
                ForeColor = k.TituloColor, BackColor = Color.Transparent, UseMnemonic = false, AutoSize = true, Location = new Point(xTit, 6),
                UseCompatibleTextRendering = privada
            };
            var sub = new Label
            {
                Text = k.Sub, Font = Fnt(k.Fuente == "Impact" ? "Segoe UI" : k.Fuente, 8, FontStyle.Bold), ForeColor = k.SubColor,
                BackColor = Color.Transparent, AutoSize = true, UseCompatibleTextRendering = privada
            };
            Controls.AddRange(new Control[] { titulo, sub });
            sub.Location = new Point(k.Tiene("TituloImg") ? 166 : xTit + (int)(titulo.PreferredWidth / App.K) + 2, 26);
            foreach (var c in new Control[] { titulo, sub }) { c.MouseDown += RatonAbajo; c.MouseMove += RatonMueve; c.MouseUp += (s, e) => drag = false; }

            var bCerrar = NuevoBoton("X", W - 40, 12, 28, 28); bCerrar.ForeColor = k.BarraBtnTexto; bCerrar.Click += (s, e) => CerrarConX();
            var bMin = NuevoBoton(k.Fuente == "Impact" ? "–" : "_", W - 74, 12, 28, 28); bMin.ForeColor = k.BarraBtnTexto; bMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
            var bSkins = NuevoBoton("Skins", W - 142, 12, 62, 28); bSkins.ForeColor = k.BarraBtnTexto;
            bSkins.Click += (s, e) => { if (Ocupado) return; ModoSkins = !ModoSkins; Busca = ""; if (ModoSkins) PagSkins = PaginaDeSkin(SkinNombre); MostrarPagina(); };
            var bAjustes = NuevoBoton("Ajustes", W - 218, 12, 72, 28); bAjustes.ForeColor = k.BarraBtnTexto; bAjustes.Click += (s, e) => VentanaAjustes.Mostrar();

            var bGrande = NuevoBoton("⛶", W - 246, 12, 26, 28); bGrande.ForeColor = k.BarraBtnTexto; bGrande.Click += (s, e) => Grande.Abrir();
            while (sub.Left + sub.PreferredWidth > bGrande.Left && sub.Text.Contains(" · ")) sub.Text = sub.Text.Substring(0, sub.Text.LastIndexOf(" · "));   // que no lo pise

            // arriba de los botones, las pestañas; en el menú Skins y en la tienda de Sebastian, en su sitio salen < grupo > (ver Disposicion.cs)
            var rp = dis.Pestanas; Grid = new System.Windows.Forms.Panel { Location = dis.Grid, Size = dis.TamGrid, BackColor = Color.Transparent };
            LblPag = new Label
            {
                ForeColor = k.StatusColor, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter,
                Font = Fnt(k.Fuente, 10, k.Fuente == "Impact" ? FontStyle.Regular : FontStyle.Bold), Location = new Point(rp.X + dis.Flecha + 4, rp.Y), Size = new Size(rp.Width - 2 * dis.Flecha - 8, rp.Height),
                UseCompatibleTextRendering = privada
            };
            bAnt = NuevoBoton("<", rp.X, rp.Y, dis.Flecha, rp.Height);
            bAnt.Click += (s, e) => { if (ModoSkins) { int n = PaginasSkins().Count; PagSkins = (PagSkins - 1 + n) % n; MostrarPagina(); } else if (Pagina > 0) { Pagina--; MostrarPagina(); } };
            bSig = NuevoBoton(">", rp.Right - dis.Flecha, rp.Y, dis.Flecha, rp.Height);
            bSig.Click += (s, e) => { if (ModoSkins) { int n = PaginasSkins().Count; PagSkins = (PagSkins + 1) % n; MostrarPagina(); } else if (Pagina < TotalPaginas - 1) { Pagina++; MostrarPagina(); } };
            Status = new Label { ForeColor = k.StatusColor, UseMnemonic = false };
            Controls.AddRange(new Control[] { bGrande, bAjustes, bSkins, bMin, bCerrar, Grid, bAnt, LblPag, bSig, Status }); MontarDisposicion();
            if (Es.TextoHover) foreach (var b in new[] { bGrande, bAjustes, bSkins, bMin, bCerrar, bAnt, bSig }) HoverColor(b);

            if (k.ConActores)
            {
                foreach (var def in D.Arr(k["Actores"])) NuevoActor(D.Dic(def));
                var bur = k.Burbuja;
                Status.BackColor = Color.Transparent; Status.ForeColor = k.BurTexto; Status.UseCompatibleTextRendering = privada;
                double tamBur = k.BurFuente == "Segoe Print" ? 8 : k.BurFuente == "TikaFont Adjusted" ? 9.5 : 9;
                Status.Font = Fnt(k.BurFuente, tamBur, FontStyle.Bold);
                Status.Location = bur.Location; Status.Size = bur.Size;
            }
            else if (k.ConGif)
            {
                Imgs["main"] = Img(k.S("Gif")); Imgs["clic"] = Img(k.S("GifClic")); Imgs["raro"] = Img(k.S("GifRaro"));
                Imgs["fase2"] = Img(k.S("GifFase2")); Imgs["titulo"] = Img(k.S("TituloImg"));
                foreach (var e in k.Dic("Extra")) Imgs[e.Key] = Img(D.Str(e.Value));
                var pr = k.R("Pb");
                Pb = new PictureBox
                {
                    SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Hand, Image = Imgs["main"], Location = pr.Location, Size = pr.Size,
                    BackColor = k.Tiene("PbFondo") ? k.Col("PbFondo") : Color.Transparent, BorderStyle = k.B("PbBorde") ? BorderStyle.FixedSingle : BorderStyle.None
                };
                Pb.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) IniciarDiscusion(); };
                Pb.Click += (s, e) => { if (((MouseEventArgs)e).Button != MouseButtons.Right && !Ocupado) Seguro(() => Es.ClicActor("main")); };
                var bur = k.Burbuja;
                Status.BackColor = k.Col("BurFondo", Color.White); Status.ForeColor = k.BurTexto; Status.BorderStyle = BorderStyle.FixedSingle;
                Status.Padding = new Padding(4); Status.Font = Fnt(k.BurFuente, k.BurFuente == "Segoe Print" ? 8 : 9, FontStyle.Bold);
                Status.Location = bur.Location; Status.Size = bur.Size;
                Controls.Add(Pb);
            }
            else
            {
                Status.BackColor = Color.Black; Status.Font = Fnt("Consolas", 8.5);
                Status.Location = Disposicion.Og ? new Point(14, 278) : new Point(11, k.Alto - 37); Status.Size = Disposicion.Og ? new Size(380, 22) : new Size(W - 22, 34);
            }
            Status.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) IniciarDiscusion(); };
            MontarCajaTexto();
            var loc = Location;
            Escalar(this);
            Location = loc;
            foreach (var b in Controls.OfType<Button>()) Encajar(b);
            if (sub.Right > bGrande.Left) sub.Left = Math.Max(titulo.Right - Z(12), bGrande.Left - sub.Width);   // la versión no pisa el botón
            ContarPaginas();
            MostrarPagina();
            twTexto = ""; twPos = 0; Status.Text = ""; twBloqueo = 0;
            try { Es.Entrar(); } catch (Exception ex) { App.Log("Entrar " + SkinNombre, ex); }
            Invalidate();
            Tema.Recolorear(); Luces.Aplicar();   // las luces LED cambian con la skin (si están activadas)
            Sentado.Actualizar();   // el personaje de la barra cambia con la skin (o se va si la nueva no tiene)
        }

        public double OpacidadBase => Math.Max(0.3, (Sk?.Opacidad ?? 1.0) * App.Aj.Opacidad / 100.0);

        public Button NuevoBoton(string texto, int x, int y, int w, int h)
        {
            var k = Sk;
            var b = new Button { Text = texto, Location = new Point(x, y), Size = new Size(w, h), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, TabStop = false, UseMnemonic = false };
            b.FlatAppearance.BorderColor = k.BtnBorde; b.FlatAppearance.BorderSize = k.BtnBordeAncho;
            b.FlatAppearance.MouseOverBackColor = k.BtnHover; b.FlatAppearance.MouseDownBackColor = k.BtnPress;
            var paleta = D.Arr(k["Paleta"]);
            b.BackColor = paleta.Length > 0 ? D.Col(paleta[bi++ % paleta.Length]) : k.BtnFondo;
            b.ForeColor = k.BtnTexto;
            double tam = new[] { "Impact", "Bahnschrift", "Georgia" }.Contains(k.Fuente) ? 9.5 : k.Fuente == "Arial Black" ? 8.5 : 10;
            b.Font = Fnt(k.Fuente, tam, k.Fuente == "Impact" ? FontStyle.Regular : FontStyle.Bold);
            if (EsPrivada(k.Fuente)) b.UseCompatibleTextRendering = true;
            // algunas skins dibujan sus propios botones (madera, papel, telarañas...): Estilo.PintarBoton
            b.Paint += (s, e) =>
            {
                try
                {
                    var bb = (Button)s;
                    bool hover = bb == teclado || bb.ClientRectangle.Contains(bb.PointToClient(Cursor.Position));
                    if (!Es.PintarBoton(e.Graphics, bb, hover)) BotonNormal(e.Graphics, bb, hover); PintarNumero(e.Graphics, bb);
                }
                catch (Exception ex) { App.Log("PintarBoton", ex); }
            };
            b.MouseEnter += (s, e) => ((Control)s).Invalidate(); b.MouseLeave += (s, e) => ((Control)s).Invalidate();
            return b;
        }
        int bi;
        /// el texto del botón, entero: si con la letra de la skin no cabe, se achica solo la de ese botón (llamar ya escalado)
        public void Encajar(Button b)
        {
            if (b.Text.Length <= 2) return;
            var r = Es.HuecoBoton(b); b.Font = G.Encajar(b.Text, b.Font, r.Width, r.Height);
        }
        /// el botón plano de las skins que no tienen el suyo. Se pinta aquí y no Windows, que deja menos sitio al texto y lo cortaba
        void BotonNormal(Graphics g, Button b, bool hover)
        {
            var a = b.FlatAppearance; bool pulsado = hover && (Control.MouseButtons & MouseButtons.Left) != 0;
            g.Clear(pulsado ? a.MouseDownBackColor : hover ? a.MouseOverBackColor : b.BackColor);
            using (var br = new SolidBrush(a.BorderColor))
            {
                int n = a.BorderSize, w = b.Width, h = b.Height;
                g.FillRectangle(br, 0, 0, w, n); g.FillRectangle(br, 0, h - n, w, n); g.FillRectangle(br, 0, 0, n, h); g.FillRectangle(br, w - n, 0, n, h);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(b.ForeColor)) g.DrawString(b.Text, b.Font, br, Es.HuecoBoton(b), fmt);
        }
        /// el texto de entre las flechas (página, grupo de skins...)
        public void PonerPagina(string t, double tam = 10)
        {
            LblPag.Text = t;
            LblPag.Font = G.Encajar(t, Fnt(LblPag.Font.FontFamily.Name, tam, LblPag.Font.Style), LblPag.Width - 2, LblPag.Height);
        }
        void HoverColor(Button b)
        {
            var col = b.ForeColor; var hov = Sk.BtnTextoHover;
            b.MouseEnter += (s, e) => b.ForeColor = hov; b.MouseLeave += (s, e) => b.ForeColor = col;
        }

        // ================= páginas de botones y menú Skins =================
        public int TotalPaginas;
        public void ContarPaginas() => TotalPaginas = Math.Max(1, (int)Math.Ceiling(BotonesDeAhora().Count / (double)PorPagina));

        public class PaginaSkins { public string Grupo; public int Parte, Partes; public List<(string Nombre, string Origen)> Items = new List<(string, string)>(); }
        public List<PaginaSkins> PaginasSkins()
        {
            int porPag = (int)D.Num(App.DatosExtra.TryGetValue("SkinsPorPagina", out var v) ? v : 9, 9);
            var puestas = new HashSet<string>(App.Archivadas);
            var grupos = new List<(string, List<(string, string)>)>(); bool hueca = false;
            foreach (var gr in App.OrdenGrupos)
            {
                var l = new List<(string, string)>();
                foreach (var n in App.OrdenEnGrupo[gr]) if (App.Skins.ContainsKey(n) && puestas.Add(n)) l.Add((n, App.Grupos[gr][n]));
                if (l.Count > 0) grupos.Add((gr, l)); else if (gr == MisSkins.Grupo) hueca = true;
            }
            var resto = App.OrdenSkins.Where(n => !puestas.Contains(n)).Select(n => (n, "")).ToList();
            if (resto.Count > 0) grupos.Add(("Otras", resto));
            var pags = new List<PaginaSkins>();
            foreach (var (gr, l) in grupos)
            {
                int partes = (int)Math.Ceiling(l.Count / (double)porPag);
                for (int p = 0; p < partes; p++)
                    pags.Add(new PaginaSkins { Grupo = gr, Parte = p + 1, Partes = partes, Items = l.Skip(p * porPag).Take(porPag).ToList() });
            }
            if (hueca) pags.Add(new PaginaSkins { Grupo = MisSkins.Grupo, Parte = 1, Partes = 1 });   // sin ninguna suya, la página solo lleva «Haz la tuya»
            return pags;
        }
        public int PaginaDeSkin(string n) { var ps = PaginasSkins(); for (int i = 0; i < ps.Count; i++) if (ps[i].Items.Any(x => x.Nombre == n)) return i; return 0; }

        public void MostrarPagina()
        {
            // (antes: foreach + Dispose sobre la misma lista se saltaba la mitad, y esos se quedaban vivos)
            var viejos = Grid.Controls.Cast<Control>().ToList();
            Grid.Controls.Clear(); bi = 0; teclado = null; var dis = Es.Disp;
            foreach (var c in viejos) { try { c.Dispose(); } catch (Exception ex) { App.Log("MostrarPagina quitar", ex); } }
            if (ModoSkins)
            {
                if (Tabs != null) Tabs.Visible = false; LblPag.Visible = bAnt.Visible = bSig.Visible = true; PonerPista(null);
                var ps = PaginasSkins(); if (PagSkins < 0 || PagSkins >= ps.Count) PagSkins = 0;
                var pg = ps[PagSkins]; int i = 0;
                foreach (var it in pg.Items)
                {
                    var txt = it.Nombre == SkinNombre ? $"[ {it.Nombre} ]" : it.Nombre;
                    if (!string.IsNullOrEmpty(it.Origen)) txt += "\n" + it.Origen;
                    var b = NuevoBoton(txt, (i % 3) * dis.PasoX, (i / 3) * dis.PasoY, dis.Boton.Width, dis.Boton.Height);
                    // la letra de Mewgenics no se lee tan pequeña: aquí va otra parecida a mano
                    b.Font = Fnt(EsPrivada(Sk.Fuente) ? "Comic Sans MS" : b.Font.FontFamily.Name, it.Nombre.Length > 12 ? 7 : 7.5, b.Font.Style);
                    var n = it.Nombre;
                    b.Click += (s, e) => AplicarSkin(n);
                    b.MouseEnter += (s, e) => { if (!Ocupado && Opinion(n) is string op && op != "") Decir(op, "abiertos"); };   // al pasar el ratón, opina de esa skin
                    if (Es.TextoHover) HoverColor(b);
                    Escalar(b); Grid.Controls.Add(b);
                    // de dónde es, si es muy largo, se acorta con «…» antes que hacer la letra diminuta
                    var orig = it.Origen ?? ""; var grande = b.Font;
                    if (orig != "") { b.Text = txt.Substring(0, txt.Length - orig.Length) + "x"; Encajar(b); }
                    double minimo = Math.Min(6.9 * 96 / 72 * App.K, b.Font.Size - 0.01);   // lo más grande que puede salir con dos líneas
                    b.Font = grande; b.Text = txt;
                    for (Encajar(b); b.Font.Size < minimo && orig.Length > 8; Encajar(b))
                    {
                        orig = orig.Substring(0, orig.Length - 1);
                        b.Font = grande; b.Text = txt.Substring(0, txt.Length - it.Origen.Length) + orig.TrimEnd(' ', '·', ':') + "…";
                    }
                    i++;
                }
                if (pg.Grupo == MisSkins.Grupo && pg.Parte == pg.Partes) { var b = NuevoBoton("+ Haz la tuya", (i % 3) * dis.PasoX, (i / 3) * dis.PasoY, dis.Boton.Width, dis.Boton.Height); b.Click += (s, e) => Seguro(MiSkin.Mostrar); if (Es.TextoHover) HoverColor(b); Escalar(b); Grid.Controls.Add(b); Encajar(b); }
                PonerPagina($"{pg.Grupo}{(pg.Partes > 1 ? " " + pg.Parte : "")} ({PagSkins + 1}/{ps.Count})", EsPrivada(Sk.Fuente) ? 10 : 8.5);
                return;
            }
            bool propia = Busca == "" && Es.MostrarPaginaPropia(); bool og = Disposicion.Og; if (Tabs != null) Tabs.Visible = !propia; LblPag.Visible = og || propia; bAnt.Visible = bSig.Visible = og; if (propia) return;
            ContarPaginas(); if (Pagina >= TotalPaginas) Pagina = TotalPaginas - 1;
            int j = 0;
            foreach (var item in BotonesDeAhora().Skip(Pagina * PorPagina).Take(PorPagina))
            {
                var b = NuevoBoton(item.Nombre, (j % 3) * dis.PasoX, (j / 3) * dis.PasoY, dis.Boton.Width, dis.Boton.Height); b.MouseEnter += (s, e) => PonerPista(b); b.MouseLeave += (s, e) => PonerPista(teclado);
                var it = item; b.Tag = it; b.Click += (s, e) => Seguro(() => { if (it.Hacer != null) { it.Hacer(); return; } Usos.Contar(it); Lanzar(it); });
                if (Es.TextoHover) HoverColor(b);
                Escalar(b); Grid.Controls.Add(b); Encajar(b); j++;
            }
            if (og) PonerPagina($"Page {Pagina + 1}/{TotalPaginas}"); else { Tabs.Invalidate(); PonerPista(null); }
        }

        public void AplicarSkin(string nombre)
        {
            if (Ocupado) return;
            var prev = SkinNombre;
            try { App.Escribir(App.Ruta("skin.txt"), new[] { nombre }, new System.Text.UTF8Encoding(true)); } catch (Exception ex) { App.Log("skin.txt", ex); }
            ModoSkins = false;
            if (nombre == prev) { MostrarPagina(); return; }
            Sonidos.Callar();
            if (App.Skins[nombre].Estilo == "hacker") { Glitch(14, null, () => { SkinNombre = nombre; Construir(); Seguro(() => Es.Llegar(prev)); }); return; }
            SkinNombre = nombre; Construir();
            Seguro(() => Es.Llegar(prev));
        }

        // ================= abrir una app (Lanzar) =================
        /// el que abre de verdad. Las pruebas ponen aquí uno que no abre nada
        public static Action<ProcessStartInfo> Arrancar = pi => { using (Process.Start(pi)) { } };
        public void Lanzar(BotonDef item)
        {
            if (Es.AntesDeAbrir(item)) return;
            var k = Sk;
            if (item.Abrir.StartsWith("c00lgui:"))
            {
                // herramientas del panel: si la skin tiene frase propia para ese botón (PorApp) la dice; si no, una que explica qué hacer
                var propia = App.Azar(k.PorApp(item.Nombre));
                string normal = Herramientas.Abrir(item.Abrir.Substring(8), null);
                if (string.IsNullOrEmpty(propia)) Decir(normal);
                else if (!Es.DecirHerramienta(propia)) Decir(propia);
                return;
            }
            var linea = App.Azar(k.PorApp(item.Nombre));
            if (string.IsNullOrEmpty(linea)) linea = App.Azar(k.Frases);
            // "El botón YouTube del panel abre aquí" (≡ del navegador mini): sin anuncios, dentro de c00lgui
            if (App.Aj.YtPanel && YouTube.EsYouTube(Environment.ExpandEnvironmentVariables(item.Abrir)))
            {
                YouTube.Mostrar(Environment.ExpandEnvironmentVariables(item.Abrir));
                Es.AlAbrirApp(item, linea);
                return;
            }
            try
            {
                var que = Environment.ExpandEnvironmentVariables(item.Abrir); var pi = new ProcessStartInfo(que) { UseShellExecute = true };
                // un programa se abre desde su carpeta (si no, algunos juegos y .bat no encuentran sus archivos)
                try { if (System.IO.Path.IsPathRooted(que) && System.IO.File.Exists(que)) pi.WorkingDirectory = System.IO.Path.GetDirectoryName(que); } catch (ArgumentException) { }
                Arrancar(pi);
                Es.AlAbrirApp(item, linea);
            }
            catch
            {
                if (!string.IsNullOrEmpty(item.Web))
                {
                    try { Arrancar(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(item.Web)) { UseShellExecute = true }); Es.AbreWeb(item); } catch (Exception ex) { App.Log("abrir web", ex); Es.NoEncontrada(item); }
                }
                else Es.NoEncontrada(item);
            }
        }

        // ================= frases =================
        public string Saludo() => App.Azar(Sk.Hola);
        public string MensajeEntrada(string prev) { var m = prev != null ? Sk.AlVenirDe(prev) : null; return string.IsNullOrEmpty(m) ? Saludo() : m; }
        public string Opinion(string otra) => otra == SkinNombre ? App.Azar(Sk.Yo) : App.Azar(Sk.Opina(otra));
        public string OpinionAzar()
        {
            // solo skins de las que la actual tiene opinión escrita (y no archivadas: de esas no se habla)
            var otras = App.OrdenSkins.Where(n => n != SkinNombre && !App.Archivadas.Contains(n) && Sk.Opina(n).Count > 0).ToList();
            return otras.Count == 0 ? App.Azar(Sk.Idle) : Opinion(App.Azar(otras));
        }

        // ================= bocadillo: máquina de escribir =================
        public bool TextoBloqueado => App.Ahora < twBloqueo;
        string twTexto = ""; int twPos, twTick, twInicio, twBloqueo; bool twForzar, textoManual;
        public bool Escribiendo => twPos < twTexto.Length;
        public void Decir(string texto, string cara = null)
        {
            // si hay un mensaje importante a medias, las frases normales esperan su turno
            if (App.Ahora < twBloqueo && !twForzar) return;
            texto ??= "";
            if (texto.Contains("{usuario}")) texto = texto.Replace("{usuario}", Estilo.PcUsuario);
            twTexto = texto; twPos = 0; twInicio = App.Ahora; textoManual = false;
            try { Es?.AlDecir(texto, cara); } catch (Exception ex) { App.Log("AlDecir", ex); }
        }
        // frase importante: no la corta ninguna otra hasta que se ha escrito y ha dado tiempo a leerla
        public void DecirFijo(string texto, string cara = null, int extra = 3000)
        {
            twForzar = true; try { Decir(texto, cara); } finally { twForzar = false; }
            twBloqueo = App.Ahora + (int)((texto ?? "").Length * 30.0 / Math.Max(1, Sk.Velocidad)) + extra;
        }
        void TwTick()
        {
            if (Status == null || Ocupado) return;
            twTick++;
            bool escribiendo = twPos < twTexto.Length;
            if (escribiendo)
            {
                int objetivo = (int)((App.Ahora - twInicio) / 30.0 * Sk.Velocidad);
                twPos = Math.Min(twTexto.Length, Math.Max(twPos + Sk.Velocidad, objetivo));
            }
            var txt = twTexto.Substring(0, twPos);
            if (Sk.Estilo == "hacker" && (escribiendo || (twTick / 15) % 2 == 0)) txt += "_";
            if (Status.Text != txt) { Status.Text = txt; AjustarTexto(escribiendo); }
        }

        // el texto va dentro de una caja: si no cabe, sigue la última línea mientras se escribe; con la rueda se mueve
        void MontarCajaTexto()
        {
            var l = Status;
            var c = new CajaTexto { Location = l.Location, Size = l.Size, BackColor = l.BackColor, BorderStyle = l.BorderStyle };
            l.BorderStyle = BorderStyle.None;
            Controls.Remove(l);
            l.Location = Point.Empty; l.Size = c.ClientSize; l.BackColor = Color.Transparent;
            c.Controls.Add(l);
            MouseEventHandler rueda = (s, e) => { textoManual = true; DesplazarTexto(e.Delta); };
            c.MouseWheel += rueda; l.MouseWheel += rueda;
            c.MouseEnter += (s, e) => c.Focus(); l.MouseEnter += (s, e) => c.Focus();
            c.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) IniciarDiscusion(); };
            Controls.Add(c); c.BringToFront();
            Caja = c;
        }
        void AjustarTexto(bool escribiendo)
        {
            var c = Caja; var l = Status; if (c == null) return;
            int ancho = Math.Max(10, c.ClientSize.Width - l.Padding.Horizontal);
            int alto = Math.Max(TextRenderer.MeasureText(l.Text + " ", l.Font, new Size(ancho, 100000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height + l.Padding.Vertical, l.GetPreferredSize(new Size(c.ClientSize.Width, 0)).Height) + 6;
            alto = Math.Max(alto, c.ClientSize.Height);
            if (l.Height != alto) l.Height = alto;
            l.Width = c.ClientSize.Width;
            if (!textoManual) l.Top = escribiendo ? c.ClientSize.Height - alto : (l.Top < c.ClientSize.Height - alto ? c.ClientSize.Height - alto : l.Top);
            if (!escribiendo && !textoManual && App.Ahora - twInicio > 0 && alto <= c.ClientSize.Height) l.Top = 0;
        }
        void DesplazarTexto(int delta)
        {
            var c = Caja; var l = Status; if (c == null) return;
            int min = Math.Min(0, c.ClientSize.Height - l.Height);
            l.Top = Math.Max(min, Math.Min(0, l.Top + Math.Sign(delta) * (int)(16 * App.K)));
        }

        // ================= personajes dibujados =================
        public Actor NuevoActor(Dictionary<string, object> def)
        {
            var a = new Actor
            {
                Id = D.Str(def["Id"]), Rect = D.Rect(def.TryGetValue("Rect", out var r) ? r : null),
                Llenar = D.Bool(def.TryGetValue("Llenar", out var ll) ? ll : null), Respira = D.Bool(def.TryGetValue("Respira", out var rs) ? rs : null),
                Baila = D.Bool(def.TryGetValue("Baila", out var bl) ? bl : null), Pixel = D.Bool(def.TryGetValue("Pixel", out var px) ? px : null)
            };
            a.Imgs["main"] = Img(D.Str(def.TryGetValue("Gif", out var gif) ? gif : null));
            if (def.TryGetValue("Extra", out var ex) && ex is Dictionary<string, object> exd) foreach (var e in exd) a.Imgs[e.Key] = Img(D.Str(e.Value));
            foreach (var kv in a.Imgs.ToList()) if (kv.Value != null) a.Info[kv.Key] = GifInfo(kv.Value);
            // animaciones hechas con una tira de fotogramas (PNG con transparencia)
            if (def.TryGetValue("Tiras", out var ti) && ti is Dictionary<string, object> tid)
                foreach (var e in tid)
                {
                    var tt = D.Dic(e.Value);
                    var orden = tt.TryGetValue("Orden", out var o) && o != null ? D.Ints(o) : null;
                    var fr = CortarTira(D.Str(tt["Archivo"]), D.Int(tt["Frames"]), orden);
                    if (fr == null) continue;
                    a.Tiras[e.Key] = fr; a.Imgs[e.Key] = fr[0];
                    a.Info[e.Key] = (fr.Length, Enumerable.Repeat(D.Int(tt.TryGetValue("Delay", out var dl) ? dl : 100, 100), fr.Length).ToArray());
                }
            Actores[a.Id] = a; ActorIds.Add(a.Id);
            return a;
        }
        public void ActorPose(string id, string pose, int ms)
        {
            if (!Actores.TryGetValue(id, out var a) || !a.Imgs.ContainsKey(pose) || a.Imgs[pose] == null) return;
            a.Pose = pose; a.Frame = 0; a.Acc = 0; a.SeleccionarFrame();
            a.Hasta = ms > 0 ? App.Ahora + ms : 0;
            InvalidarEscena();
        }
        public void ActorGolpe(string id) { if (Actores.TryGetValue(id, out var a)) { a.Flash = 6; a.Temblor = 9; } }
        public void NuevoFlotante(string txt, float x, float y, Color col, float tam, string fuente = "Impact") =>
            Flotantes.Add(new Flotante { Txt = txt, X = x, Y = y, Col = col, Tam = tam, F = fuente });
        public void InvalidarEscena()
        {
            float Z = App.K; int alto = Sk != null ? Math.Max(200, Sk.Alto - 100) : 200;
            Invalidate(new Rectangle((int)(400 * Z), (int)(34 * Z), (int)((ClientSize.Width / Z - 400) * Z), (int)((alto + 22) * Z)));
        }
        public string ActorEnRaton()
        {
            var pt = PointToClient(Cursor.Position); float x = pt.X / App.K, y = pt.Y / App.K;
            foreach (var a in Actores.Values) if (a.Visible && a.Rect.Contains((int)x, (int)y)) return a.Id;
            return null;
        }
        void ActTick()
        {
            int ahora = App.Ahora, dt = Math.Min(200, ahora - ultimoTick); ultimoTick = ahora;
            if (Ocupado) { if (actTimer.Interval != 40) actTimer.Interval = 40; return; }
            // con el panel tapado o minimizado, 5 veces por segundo en vez de 25: Windows lo pinta aunque no se vea
            if (unchecked(ahora - miraTapado) > 600) { miraTapado = ahora; int cada = Ahorro.NoSeVe(this) ? 200 : 40; if (actTimer.Interval != cada) actTimer.Interval = cada; }
            bool cambio = false;
            foreach (var a in Actores.Values)
            {
                if (a.Hasta > 0 && ahora >= a.Hasta) { a.Hasta = 0; a.Pose = a.Base; a.Frame = 0; a.Acc = 0; a.SeleccionarFrame(); cambio = true; }
                if (a.Info.TryGetValue(a.Pose, out var inf) && inf.n > 1 && a.Visible)
                {
                    a.Acc += dt; bool avanza = false;
                    while (a.Acc >= inf.del[a.Frame % inf.n]) { a.Acc -= inf.del[a.Frame % inf.n]; a.Frame = (a.Frame + 1) % inf.n; avanza = true; }
                    if (avanza) { a.SeleccionarFrame(); cambio = true; }
                }
                if (a.Flash > 0) { a.Flash--; cambio = true; }
                if (a.Temblor > 0) { a.Temblor--; a.OX = App.Rnd.Next(-5, 6) * Math.Min(1, a.Temblor); a.OY = App.Rnd.Next(-3, 4) * Math.Min(1, a.Temblor); cambio = true; }
                else if (a.Dash > 0) { a.Dash--; a.OX = -(float)Math.Sin(a.Dash / 14.0 * Math.PI) * 80; cambio = true; }
                else if (a.Salto > 0) { a.Salto--; a.OX = 0; a.OY = -(float)Math.Sin(a.Salto / 12.0 * Math.PI) * 24; cambio = true; }
                else if (a.Baila) { double tb = ahora / 1000.0; a.OY = -(float)Math.Abs(Math.Sin(tb * 3.4)) * 8; a.OX = (float)Math.Sin(tb * 1.7) * 6; cambio = true; }
                else if (a.Respira) { a.OY = (float)Math.Sin(ahora / 650.0) * 3; a.OX = (float)Math.Sin(ahora / 1700.0) * 2; cambio = true; }
            }
            if (Flotantes.Count > 0)
            {
                for (int i = Flotantes.Count - 1; i >= 0; i--) { var f = Flotantes[i]; f.T--; f.Y -= 1.3f; if (f.T <= 0) Flotantes.RemoveAt(i); }
                cambio = true;
            }
            if (cambio) InvalidarEscena();
            Es.Tick(dt);
        }
        public void PintarActores(Graphics g)
        {
            var modo = g.InterpolationMode;
            foreach (var a in Actores.Values)
            {
                if (a.Pixel) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; }
                else { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Default; }
                PintarActor(g, a);
            }
            g.InterpolationMode = modo; g.PixelOffsetMode = PixelOffsetMode.Default;
        }
        public void PintarActor(Graphics g, Actor a)
        {
            if (!a.Visible) return;
            var img = a.Actual; if (img == null) return;
            var r = a.Rect;
            if (a.Llenar)
            {
                // rellena el recuadro recortando lo que sobra (fotos)
                float s0 = Math.Max(r.Width / (float)img.Width, r.Height / (float)img.Height), sw = r.Width / s0, sh = r.Height / s0;
                g.DrawImage(img, new RectangleF(r.X, r.Y, r.Width, r.Height), new RectangleF((img.Width - sw) / 2, (img.Height - sh) / 2, sw, sh), GraphicsUnit.Pixel);
                return;
            }
            float s = Math.Min(r.Width / (float)img.Width, r.Height / (float)img.Height), w = img.Width * s, h = img.Height * s;
            float x = r.X + (r.Width - w) / 2 + a.OX, y = r.Y + r.Height - h + a.OY;
            if (a.Flash > 0 || a.Alfa < 1)
            {
                var cm = new ColorMatrix();
                if (a.Flash > 0) { float b = 0.7f * a.Flash / 6; cm.Matrix40 = b; cm.Matrix41 = b; cm.Matrix42 = b; }
                cm.Matrix33 = a.Alfa;
                using (var ia = new ImageAttributes()) { ia.SetColorMatrix(cm); g.DrawImage(img, new Rectangle((int)x, (int)y, (int)w, (int)h), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia); }
            }
            else g.DrawImage(img, new RectangleF(x, y, w, h));
        }
        public void PintarFlotantes(Graphics g)
        {
            foreach (var f in Flotantes)
                TextoContorno(g, f.Txt, f.F, f.Tam, f.X, f.Y, f.Col, Math.Max(3, f.Tam / 5), Math.Min(255, f.T * 22));
        }

        // ================= dibujo =================
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; if (ClientSize.Width < 50 || ClientSize.Height < 50) return;   // al minimizar o cerrar, Windows lo pide con tamaño 0
            try
            {
                g.ScaleTransform(App.K, App.K);
                int W = (int)(ClientSize.Width / App.K), H = (int)(ClientSize.Height / App.K);
                Es.PintarEscena(g, W, H - Es.Disp.Barra);
                if (Glitching)
                    for (int i = 0; i < 6; i++)
                    {
                        var col = new[] { C(255, 0, 0), C(255, 255, 255), C(0, 255, 255), C(80, 0, 0) }[App.Rnd.Next(4)];
                        using (var br = new SolidBrush(col)) g.FillRectangle(br, App.Rnd.Next(-50, W), App.Rnd.Next(0, H), App.Rnd.Next(40, 300), App.Rnd.Next(1, 7));
                    }
                using (var pen = new Pen(Sk.Borde, Es.BordePanel)) g.DrawRectangle(pen, 1, 1, W - 3, H - 3);
            }
            catch (Exception ex) { App.Log("OnPaint " + SkinNombre, ex); }
        }

        // lo de 'default' en c00lgui + escena genérica para las skins que aún no tienen su clase portada:
        // la foto de fondo en la escena, los personajes, el bocadillo y los textos flotantes
        public void PintarGenerico(Graphics g, int W, int H)
        {
            var k = Sk;
            if (k.ConActores)
            {
                var fondo = FondoGenerico();
                if (fondo != null) g.DrawImage(fondo, new Rectangle(400, 34, W - 404, H - 38));
                PintarActores(g);
                PintarBurbujaGenerica(g);
                PintarFlotantes(g);
            }
            using (var pen = new Pen(k.Borde, 2)) g.DrawLine(pen, 0, 52, W, 52);
        }
        Image fondoGen; string fondoGenDe;
        Image FondoGenerico()
        {
            if (fondoGenDe != SkinNombre) { fondoGen?.Dispose(); fondoGen = Img(Sk.S("FondoImg")); fondoGenDe = SkinNombre; }
            return fondoGen;
        }
        public void PintarBurbujaGenerica(Graphics g)
        {
            if (string.IsNullOrEmpty(Status?.Text)) return;
            var r = Sk.Burbuja; if (r.IsEmpty) return;
            var col = Sk.Col("InvFondo", Sk.Col("BurFondo", Color.FromArgb(20, 20, 20)));
            using (var p = RutaRedonda(r.X - 6, r.Y - 4, r.Width + 12, r.Height + 8, 14))
            using (var br = new SolidBrush(Color.FromArgb(225, col)))
            using (var pen = new Pen(Sk.Borde, 2)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(br, p); g.DrawPath(pen, p); }
        }

        // ================= glitch =================
        int gTicks; string gTexto; Action gDespues; Point gBase; bool gMueve; List<(Control c, string t)> gOrig = new List<(Control, string)>();
        static readonly string[] ErroresGlitch = { "FATAL ERROR 0x0000C00L", "MEMORY CORRUPTED AT 0xDEADBEEF", "gui.exe has stopped responding", "SEGMENTATION FAULT (core dumped)", "ACCESS VIOLATION 0xC0000005", "STACK OVERFLOW IN c00l.dll" };
        public void Glitch(int ticks, string texto, Action despues = null)
        {
            if (Glitching) return;
            Glitching = true;
            gTicks = App.Aj.Epilepsia ? 0 : ticks; gTexto = texto; gDespues = despues; gBase = Location; gMueve = WindowState == FormWindowState.Normal;   // minimizado, Windows dice que está en -32000: ahí no se vuelve
            gOrig.Clear();
            foreach (Control c in Controls.Cast<Control>().Concat(Grid.Controls.Cast<Control>()))
                if (c != Status && c != Caja && !string.IsNullOrEmpty(c.Text)) gOrig.Add((c, c.Text));
            Sonidos.Sistema(System.Media.SystemSounds.Hand);
            gTimer.Start();
        }
        void GlitchTick()
        {
            if (gTicks <= 0)
            {
                gTimer.Stop();
                foreach (var (c, t) in gOrig) if (!c.IsDisposed) c.Text = t;
                BackColor = Sk.Fondo; Opacity = OpacidadBase; if (gMueve && WindowState == FormWindowState.Normal) Location = gBase; Glitching = false; Invalidate();
                var d = gDespues; gDespues = null;
                if (d != null) d(); else if (!string.IsNullOrEmpty(gTexto)) Decir(gTexto);
                return;
            }
            gTicks--;
            var cols = new[] { C(0, 0, 0), C(120, 0, 0), C(255, 0, 0), C(20, 0, 0), Sk.Fondo };
            BackColor = cols[App.Rnd.Next(cols.Length)];
            Opacity = 0.55 + App.Rnd.NextDouble() * 0.45;
            if (gMueve && WindowState == FormWindowState.Normal) Location = new Point(gBase.X + App.Rnd.Next(-9, 10), gBase.Y + App.Rnd.Next(-6, 7));
            foreach (var (c, t) in gOrig) c.Text = App.Rnd.Next(2) == 0 ? Revolver(t) : t;
            if (Status != null) Status.Text = ErroresGlitch[App.Rnd.Next(ErroresGlitch.Length)];
            Invalidate();
        }
        static string Revolver(string t)
        {
            var raras = "#@$%&01!?<>/\\|";
            return new string(t.Select(ch => App.Rnd.Next(3) == 0 && ch != '\n' ? raras[App.Rnd.Next(raras.Length)] : ch).ToArray());
        }

        // ================= frases sueltas, discusiones =================
        void IdleTick()
        {
            if (Ocupado || ModoSkins || Discutiendo || NoMolestar.Activo) return;
            Sonidos.Azar = true;
            try { IdleReaccion(); } finally { Sonidos.Azar = false; }
        }
        void IdleReaccion()
        {
            int r = App.Rnd.Next(100);
            if (r < 20) { Decir(OpinionAzar(), "abiertos"); return; }   // opina de otra skin
            if (r < 38) { IniciarDiscusion(); return; }                  // discute con otro asistente
            Es.Idle(r);
        }
        // IniciarDiscusion (clic derecho, idle): src\Panel\Discusion.cs

        // ================= ratón: arrastrar el panel y clics en la escena =================
        bool drag; Point p0, f0;
        void RatonAbajo(object s, MouseEventArgs e)
        {
            var pt = PointToClient(Cursor.Position); var pb = new PointF(pt.X / App.K, pt.Y / App.K);
            try { if (!Ocupado && Es.RatonAbajo(pb, e.Button)) return; } catch (Exception ex) { App.Log("RatonAbajo", ex); }
            var id = ActorEnRaton();
            if (id != null) { if (e.Button == MouseButtons.Right) IniciarDiscusion(); else if (!Ocupado) Seguro(() => Es.ClicActor(id)); return; }
            drag = true; p0 = Cursor.Position; f0 = Location;
        }
        void RatonMueve(object s, MouseEventArgs e)
        {
            if (!drag && (Actores.Count > 0))
            {
                var pt = PointToClient(Cursor.Position);
                Cursor = ActorEnRaton() != null || Es.Pulsable(new PointF(pt.X / App.K, pt.Y / App.K)) ? Cursors.Hand : Cursors.Default;
            }
            if (drag && !Glitching) { var p = Cursor.Position; Location = new Point(f0.X + p.X - p0.X, f0.Y + p.Y - p0.Y); Es.AlMover(); }
        }
    }
}
