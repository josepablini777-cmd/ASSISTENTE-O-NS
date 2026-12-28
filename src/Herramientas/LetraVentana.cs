// La ventana de la letra flotante: arriba una vista previa en vivo (la canción que suena, o una de muestra) y debajo siete pestañas.
// Todo se aplica al momento. Un estilo es un LetraEstilo; cada cambio hace una copia nueva (el pintor nota que es otro y rehace las letras).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Letra
    {
        // ---------- guardar el aspecto ----------
        public class Archivo_ { public LetraEstilo Ahora; public LetraEstilo[] Mios = new LetraEstilo[3]; public bool Portada; }
        static Archivo_ suyo; static string RutaEstilo => Path.Combine(Dir, "estilo.json"); static Timer guarda;
        static LetraEstilo LeerEstilo()
        {
            try { if (File.Exists(RutaEstilo)) suyo = new JavaScriptSerializer().Deserialize<Archivo_>(App.Leer(RutaEstilo)); } catch (Exception ex) { App.Log("letra estilo", ex); }
            suyo ??= new Archivo_(); if (suyo.Mios == null || suyo.Mios.Length != 3) suyo.Mios = new LetraEstilo[3]; if (suyo.Ahora == null) { suyo.Ahora = LetraEstilo.Hechos[0].Copia(); suyo.Ahora.Tam = (int)(App.Aj.LetTam * 100); }   // el tamaño que tenía antes
            return suyo.Ahora;
        }
        static void GuardarEstilo() { guarda?.Stop(); if (deCancion != null && guardada != null && actual != null) { guardada.Estilo = deCancion; Guardar(actual, guardada); return; } GuardarSuyo(); }
        static void GuardarSuyo() { try { Directory.CreateDirectory(Dir); App.Escribir(RutaEstilo, new[] { new JavaScriptSerializer().Serialize(suyo) }, Encoding.UTF8); } catch (Exception ex) { App.Log("letra estilo", ex); } }
        /// pone un aspecto entero. Se guarda al medio segundo (al arrastrar una barra cambia muchas veces)
        public static void PonerEstilo(LetraEstilo e)
        {
            if (e.Reparto != Estilo.Reparto) donde.Clear(); if (deCancion != null) deCancion = e; else { if (suyo == null) LeerEstilo(); estilo = suyo.Ahora = e; } quieta = false; if (Moviendo) { if (e.Suelta) Mover(false); else capa.Repintar(); }
            if (guarda == null) { guarda = new Timer { Interval = 500 }; guarda.Tick += (s, x) => GuardarEstilo(); } guarda.Stop(); guarda.Start(); vistaPrevia?.Invalidate();
        }
        public static void Cambia(Action<LetraEstilo> que) { var e = Estilo.Copia(); que(e); PonerEstilo(e); }
        /// un estilo hecho cambia el aspecto, no el tamaño del sitio (ancho)
        public static void PonerHecho(LetraEstilo h) { var e = h.Copia(); e.Ancho = Estilo.Ancho; PonerEstilo(e); Pestana(); }
        public static LetraEstilo Mio(int i) { if (suyo == null) LeerEstilo(); return suyo.Mios[i]; }
        public static void GuardarMio(int i) { if (suyo == null) LeerEstilo(); var e = Estilo.Copia(); e.Nombre = "MÍO " + (i + 1); suyo.Mios[i] = e; GuardarSuyo(); Pestana(); }

        // ---------- la vista previa ----------
        static readonly List<Linea> demo = Rellenar(Leer("[00:00.40]<00:00.40>Hoy <00:00.80>la <00:01.05>música <00:01.75>no <00:02.10>para <00:02.90>\n[00:03.40]<00:03.40>canta <00:03.95>conmigo <00:04.75>esta <00:05.20>canción <00:06.10>\n[00:06.60]<00:06.60>¡que <00:06.90>se <00:07.15>entere <00:07.80>todo <00:08.25>el <00:08.50>barrio! <00:09.60>"), "");
        class Vista : Control
        {
            readonly LetraPintor p = new LetraPintor(), p2 = new LetraPintor(); readonly Timer t = new Timer { Interval = 33 }; readonly int t0 = App.Ahora;
            public Vista() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); t.Tick += (s, e) => { if (unchecked(App.Ahora - mira) > 600) { mira = App.Ahora; nada = Ahorro.NoSeVe(FindForm()); int cada = nada ? 200 : Clips.Jugando ? 90 : 33; if (t.Interval != cada) t.Interval = cada; } if (Visible && !nada) Invalidate(); }; t.Start(); }
            int mira = App.Ahora; bool nada;   // tapada no se dibuja, y jugando se dibuja menos
            protected override void Dispose(bool d) { if (d) { t.Dispose(); p.Dispose(); p2.Dispose(); } base.Dispose(d); }
            protected override void OnPaint(PaintEventArgs e)
            {
                try
                {
                    var g = e.Graphics; int w = Width, h = Height; // medio claro y medio oscuro: que se vea si se lee en los dos
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(24, 26, 38), Color.FromArgb(150, 185, 210), 0f)) g.FillRectangle(b, 0, 0, w, h);
                    using (var b = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.FromArgb(14, 255, 255, 255), Color.Transparent)) g.FillRectangle(b, 0, 0, w, h);
                    var ls = demo; double ya = (App.Ahora & 0xFFFFFFF) / 1000.0, seg = unchecked(App.Ahora - t0) / 1000.0 % 10; bool deverdad = App.Aj.LetActivo && vistas.Count > 0 && actual != null && actual.Suena; if (deverdad) { ls = vistas; seg = va + Ajuste + 0.05; } if (PruebaSeg >= 0) { ls = demo; seg = PruebaSeg; ya = PruebaSeg; }
                    var es = Vivo; int n = Toca(ls, seg); float em = (float)((es.Reparto == "hondo" ? 23 : 27) * App.K * Math.Max(60, Math.Min(125, es.Tam)) / 100);
                    if (!es.Suelta || n < 0) { p.Sola = false; p.Pintar(g, w, h, em, es, ls, n, seg, ya, Claro()); }
                    else
                    {   // la ventana hace de pantalla: las frases donde caerían, en pequeño
                        em *= 0.6f; int fw = w * 3 / 10, fh = LetraPintor.AltoSola(em, 3); foreach (var z in Repartir(es, ls, n, seg, new Rectangle(0, 0, w, h), fw, Math.Min(fh, h), i => i * 3 % 8)) { var q = z.Capa == 0 ? p : p2; q.Sola = true; q.Filas = 3; q.Lado = z.Lado; q.SinSalida = es.Reparto != "lados"; using (var b = new Bitmap(fw, fh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) { using (var gb = Graphics.FromImage(b)) q.Pintar(gb, fw, fh, em, es, ls, z.Linea, seg, ya, Claro(), z.Sale, z.Apaga); g.DrawImageUnscaled(b, z.Donde.X, Math.Max((h - fh) / 2 * (fh > h ? 1 : 0), z.Donde.Y)); } }
                    }
                    g.ResetTransform(); using (var pe = new Pen(Tema.TC(120), 1)) g.DrawRectangle(pe, 0, 0, w - 1, h - 1);
                }
                catch (Exception ex) { t.Stop(); App.Log("letra vista", ex); }
            }
        }
        static Vista vistaPrevia; public static double PruebaSeg = -1;

        // ---------- la ventana ----------
        const int LW = 760, LH = 640, PY = 292, PH = LH - PY - 66; public static Form Ventana; static bool saliendo; static Button bOn, bPortada; static System.Windows.Forms.Panel hoja; static string pestana = "estilos"; static readonly List<(Button b, string id)> pests = new List<(Button, string)>(); static Button bMover, bTarde, bAntes; static Font[] fuentesLista;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; pests.Clear(); var f = VentanaHerr.Nueva("Letra flotante", LW, LH, Pinta, () => saliendo);
                bOn = HBoton.Nuevo("", 16, 58, 174, 32, () => Poner(!App.Aj.LetActivo), 9.5); f.Controls.Add(bOn); f.Controls.Add(HBoton.Nuevo("ABRIR LA MÚSICA", 196, 58, 134, 32, Musica.Mostrar, 8.5)); f.Controls.Add(HBoton.Nuevo("LETRA ENTERA", 336, 58, 118, 32, MostrarEntera, 8.5)); bPortada = HBoton.Nuevo("COLORES: PORTADA", 460, 58, 162, 32, () => { PonerPortada(!ConPortada); Refrescar(); if (pestana == "colores") Pestana(); }, 8.5); f.Controls.Add(bPortada); f.Controls.Add(HBoton.Nuevo("SORPRÉNDEME", 628, 58, 116, 32, () => { PonerEstilo(LetraEstilo.Sorpresa()); Pestana(); }, 8.5));
                vistaPrevia = new Vista { Location = new Point(16, 100), Size = new Size(LW - 32, 146) }; f.Controls.Add(vistaPrevia); int x = 16;
                foreach (var (id, t) in new[] { ("estilos", "ESTILOS"), ("letra", "FUENTE"), ("colores", "COLORES"), ("aparecer", "APARECER"), ("efectos", "EFECTOS"), ("sitio", "TAMAÑO"), ("cancion", "CANCIÓN") }) { var i = id; var b = HBoton.Nuevo(t, x, 256, 100, 28, () => { familia = ""; pestana = i; Pestana(); }, 8); pests.Add((b, id)); f.Controls.Add(b); x += 104; }
                hoja = new System.Windows.Forms.Panel { Location = new Point(12, PY), Size = new Size(LW - 24, PH), BackColor = Tema.F }; G.DobleBuffer(hoja); f.Controls.Add(hoja);
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; vistaPrevia = null; hoja = null; } }; f.VisibleChanged += (s, e) => { if (!f.Visible) Mover(false); }; Ventana = f; VentanaHerr.Colocar(f); Pestana();
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        public static void CerrarTodo() { if (EnKaraoke) kara.Close(); reloj.Stop(); if (Entera != null && !Entera.IsDisposed) { saliendoE = true; try { Entera.Close(); Entera.Dispose(); } catch { } } Entera = null; if (guarda != null && guarda.Enabled) GuardarEstilo(); if (capa != null) { capa.Dispose(); capa = null; } if (capa2 != null) { capa2.Dispose(); capa2 = null; } if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed || bOn == null) return; bool on = App.Aj.LetActivo, hay = lineas.Count > 0; bOn.Text = on ? "APAGAR LA LETRA" : "ENCENDER LA LETRA"; HBoton.Marcar(bOn, !on); HBoton.Marcar(bPortada, ConPortada);
            if (bMover != null && !bMover.IsDisposed) { bool sola = Estilo.Suelta; bMover.Text = sola ? "AQUÍ VA SOLA (APARECER)" : Moviendo ? "LISTO, DÉJALA AHÍ" : "MOVERLA CON EL RATÓN"; HBoton.Marcar(bMover, Moviendo, sola); HBoton.Marcar(bTarde, false, !hay); HBoton.Marcar(bAntes, false, !hay); hoja.Invalidate(); } Ventana.Invalidate();
        }
        static void Pinta(Graphics g)
        {
            using (var fp = G.FntP("Arial", 9)) using (var cl = new SolidBrush(Color.FromArgb(230, 230, 230))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var pen = new Pen(Tema.TC(90), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawLine(pen, 12, LH - 60, LW - 12, LH - 60); g.DrawString(!App.Aj.LetActivo ? "Está apagada: arriba ves una muestra." : (estado == "" ? "Encendida." : estado) + (lineas.Count > 0 ? lineas.Any(x => x.DeVerdad) ? "  ·  palabra a palabra" : "  ·  frase a frase (las palabras, a ojo)" : "") + (ConPortada && App.Aj.LetActivo && actual != null && Paleta == null ? "  ·  sin portada: van tus colores" : ""), fp, cl, new RectangleF(16, LH - 54, LW - 32, 17), sf);
                g.DrawString("Vale para el botón Música y para programas como Spotify. Para buscarla se manda a lrclib.net el título, el artista y cuánto dura; solo si está encendida.", fp, gr, new RectangleF(16, LH - 35, LW - 32, 30));
            }
        }

        // ---------- las pestañas ----------
        static void Rotulo(string t, int x, int y, int w = 300) => hoja.Controls.Add(VentanaHerr.Texto(t, x, y, w, 18, 9.5, Tema.TC(255), FontStyle.Bold));
        static void Botones_((string id, string t)[] l, Func<string> cual, Action<string> pon, int x, int y, int w, int col, double tam = 8.5, int paso = 32)
        {
            var bs = new List<(Button b, string id)>(); void Marca() { foreach (var (b, id) in bs) HBoton.Marcar(b, id == cual()); } int an = (w - (col - 1) * 6) / col;
            for (int i = 0; i < l.Length; i++) { var (id, t) = l[i]; var b = HBoton.Nuevo(t, x + i % col * (an + 6), y + i / col * paso, an, paso - 5, () => { pon(id); Marca(); }, tam > 8.5 && t.Length > 11 ? col > 6 ? t.Length > 15 ? 6.2 : 6.8 : 7.6 : tam); bs.Add((b, id)); hoja.Controls.Add(b); } Marca();
        }
        static void Barra(string t, int min, int max, Func<int> lee, Action<int> pon, int x, int y, int w, int desde = 210) { var d = new Deslizador { Text = t, Bx = desde, Minimo = min, Maximo = max, Location = new Point(x, y), Size = new Size(w, 36), BackColor = Tema.F, AccessibleName = t }; d.Poner(lee()); d.Cambia += (s, e) => pon(d.Valor); hoja.Controls.Add(d); }
        static string cual = "1";   // qué color se está cambiando
        static readonly (string id, string t, Func<LetraEstilo, string> lee, Action<LetraEstilo, string> pon)[] Colores =
        {
            ("1", "LETRA", e => e.Color1, (e, c) => { e.Color1 = c; if (e.Modo == "skin" || e.Modo == "arco") e.Modo = "fijo"; }), ("2", "2.º DEL DEGRADADO", e => e.Color2, (e, c) => { e.Color2 = c; if (e.Modo != "lado") e.Modo = "abajo"; }), ("s", "SIN CANTAR AÚN", e => e.Sin, (e, c) => e.Sin = c), ("o", "LAS OTRAS FRASES", e => e.Otras, (e, c) => e.Otras = c),
            ("b", "BORDE", e => e.ColBorde, (e, c) => { e.ColBorde = c; if (e.Borde == 0) e.Borde = 40; }), ("r", "BRILLO", e => e.ColBrillo == "" ? e.Color1 : e.ColBrillo, (e, c) => { e.ColBrillo = c; if (e.Brillo == 0) e.Brillo = 50; }), ("f", "FONDO", e => e.ColFondo, (e, c) => { e.ColFondo = c; if (e.Fondo == "nada") e.Fondo = "pastilla"; }),
        };
        static readonly string[] Muestras = { "FFFFFF", "C8C8D2", "787882", "000000", "FF3C3C", "FF7828", "FFB41E", "FFF03C", "B4FF3C", "3CDC50", "28DCB4", "78FFFF", "28B4FF", "3C64FF", "8C50FF", "C83CFF", "FF28C8", "FF8CC8", "8C1E1E", "8C5A28", "D2AA46", "1E6432", "14508C", "28145A" };
        public static void IrA(string p) { familia = ""; pestana = p; Pestana(); }
        static void Pestana()
        {
            if (hoja == null || hoja.IsDisposed) return; var e = Estilo; hoja.SuspendLayout(); foreach (Control c in hoja.Controls.Cast<Control>().ToArray()) { hoja.Controls.Remove(c); c.Dispose(); } if (fuentesLista != null) { foreach (var x in fuentesLista) x?.Dispose(); fuentesLista = null; } bMover = null; foreach (var (b, id) in pests) HBoton.Marcar(b, id == pestana); const int W = LW - 32;
            switch (pestana)
            {
                case "estilos":
                    PestanaEstilos(W);
                    Rotulo("Los tuyos", 4, 194); for (int i = 0; i < 3; i++)
                    {
                        int k = i, x = 4 + i * 243; var m = Mio(i); var u = HBoton.Nuevo("MÍO " + (i + 1) + (m == null ? " (vacío)" : ""), x, 214, 116, 30, () => { if (Mio(k) != null) PonerEstilo(Mio(k).Copia()); Pestana(); }, 8.5); hoja.Controls.Add(u); HBoton.Marcar(u, e.Nombre == "MÍO " + (i + 1), m == null); hoja.Controls.Add(HBoton.Nuevo("GUARDAR AQUÍ", x + 122, 214, 114, 30, () => { if (Mio(k) != null && seguro != k) { seguro = k; Aviso_("El MÍO " + (k + 1) + " ya tiene un estilo. Pulsa GUARDAR AQUÍ otra vez para cambiarlo por este."); return; } seguro = -1; GuardarMio(k); var g = Mio(k).Copia(); PonerEstilo(g); Pestana(); Aviso_("Guardado en MÍO " + (k + 1) + "."); }, 8));
                    }
                    seguro = -1; aviso_ = VentanaHerr.Texto("Guarda aquí tu combinación para no perderla al probar otras.", 4, 252, 470, 30, 9, VentanaHerr.Gris); hoja.Controls.Add(aviso_);
                    if (Lab.Todo) { hoja.Controls.Add(HBoton.Nuevo("COPIAR CÓDIGO", 490, 250, 114, 28, () => { Listo.Copiar("Mi estilo de letra de c00lgui (cópialo entero y dale a PEGAR CÓDIGO): " + Codigo(Estilo)); Aviso_("Copiado. Mándaselo a un amigo: él le da a PEGAR CÓDIGO."); }, 8)); hoja.Controls.Add(HBoton.Nuevo("PEGAR CÓDIGO", 610, 250, 114, 28, () => { var n = DeCodigo(Clipboard.ContainsText() ? Clipboard.GetText() : ""); if (n == null) { Aviso_("Lo que tienes copiado no es un código de estilo."); return; } PonerEstilo(n); Pestana(); Aviso_("Puesto. Si te gusta, GUARDAR AQUÍ."); }, 8)); } break;
                case "cancion": PestanaCancion(); break;
                case "letra": Fuentes_(false); break;
                case "colores":
                    Rotulo("Cómo se pinta la letra", 4, 2); Botones_(LetraEstilo.Modos, () => Estilo.Modo, v => Cambia(x => x.Modo = v), 4, 24, W - 4, 5, 8.5);
                    int y = 60; var ms = new List<(Button b, string id)>(); Panel_ muestra_ = null; void Marca() { foreach (var (b, id) in ms) HBoton.Marcar(b, id == cual); hoja.Controls.OfType<Panel_>().ToList().ForEach(p => p.Invalidate()); }
                    foreach (var c in Colores) { var cc = c; hoja.Controls.Add(muestra_ = new Panel_(() => LetraPintor.Hex(cc.lee(Vivo))) { Location = new Point(4, y + 1), Size = new Size(24, 21) }); var b = HBoton.Nuevo(c.t, 33, y, 176, 23, () => { cual = cc.id; Marca(); }, 8); ms.Add((b, c.id)); hoja.Controls.Add(b); y += 25; }
                    void Pon(string h) { if (ConPortada) PonerPortada(false); Cambia(x => Colores.First(c => c.id == cual).pon(x, h)); hoja.BeginInvoke((Action)Pestana); }
                    for (int i = 0; i < Muestras.Length; i++) { var h = Muestras[i]; var b = new Panel_(() => LetraPintor.Hex(h)) { Location = new Point(222 + i % 6 * 32, 62 + i / 6 * 30), Size = new Size(28, 26), Cursor = Cursors.Hand, AccessibleName = h }; b.Click += (s, x) => Pon(h); hoja.Controls.Add(b); }
                    hoja.Controls.Add(HBoton.Nuevo("OTRO COLOR…", 222, 186, 188, 26, () => { using (var d = new ColorDialog { FullOpen = true, Color = LetraPintor.Hex(Colores.First(c => c.id == cual).lee(Estilo)) }) if (d.ShowDialog(Ventana) == DialogResult.OK) Pon(Luces.Hexa(d.Color)); }, 8.5));
                    Botones_(LetraEstilo.Fondos, () => Estilo.Fondo, v => Cambia(x => x.Fondo = v), 424, 60, W - 424, 3, 8); Barra("Borde", 0, 100, () => e.Borde, v => Cambia(x => x.Borde = v), 424, 122, W - 424, 142); Barra("Sombra", 0, 100, () => e.Sombra, v => Cambia(x => x.Sombra = v), 424, 152, W - 424, 142); Barra("Brillo", 0, 100, () => e.Brillo, v => Cambia(x => x.Brillo = v), 424, 182, W - 424, 142); Barra("Lo que tapa el fondo", 10, 100, () => e.FondoOpaco, v => Cambia(x => x.FondoOpaco = v), 424, 212, W - 424, 142); Barra("Lo que se ve la letra", 20, 100, () => e.Opaco, v => Cambia(x => x.Opaco = v), 424, 242, W - 424, 142);
                    if (ConPortada) { hoja.Controls.Add(VentanaHerr.Texto(Paleta == null ? "Los colores saldrán de la portada de la canción que suene." : "Ahora mandan los colores de la portada. Si eliges tú uno, se quita.", 222, 222, 190, 46, 8.5, VentanaHerr.Gris)); if (Paleta != null) for (int i = 0; i < Paleta.Tonos.Length; i++) { int k = i; hoja.Controls.Add(new Panel_(() => Paleta != null && k < Paleta.Tonos.Length ? Paleta.Tonos[k] : Color.Black) { Location = new Point(4 + i * 28, 246), Size = new Size(24, 21) }); } }
                    Marca(); break;
                case "aparecer":
                    Rotulo("Dónde sale", 4, 2); Botones_(LetraEstilo.Repartos, () => Estilo.Reparto, v => { Cambia(x => x.Reparto = v); hoja.BeginInvoke((Action)Pestana); }, 4, 22, W - 4, 6, 7.5);
                    if (e.Reparto == "montaje")
                    {
                        Rotulo("Qué montaje", 4, 56); Botones_(LetraEstilo.Cortes, () => Estilo.Corte, v => { Cambia(x => x.Corte = v); hoja.BeginInvoke((Action)Pestana); }, 4, 76, W - 4, 5, 8.5);
                        hoja.Controls.Add(VentanaHerr.Texto(e.Corte == "postal" ? "La palabra clave, grande y elegante; por encima cruza una manuscrita. Se dibujan solas." : e.Corte == "recortes" ? "Cada palabra en su papelito, torcida, como pegada a mano." : e.Corte == "memoria" ? "Las letras caen desordenadas, un hilo cruza por detrás y la palabra clave a ratos se rompe." : e.Corte == "pixel" ? "Letra de píxeles que salta desde abajo, con chispas y el número de la frase. Vale con cualquier fuente." : e.Corte == "cubo" ? "Cada palabra es un bloque y un cubo salta encima justo cuando se canta." : e.Corte == "dialogo" ? "Una caja de juego de rol: la canción la dice la skin que lleves puesta, con su cara y su nombre." : e.Corte == "chat" ? "La canción como una conversación: una frase a cada lado, y las de antes suben." : e.Corte == "galaxia" ? "Las frases se alejan hacia las estrellas." : e.Corte == "vhs" ? "Cinta de vídeo vieja: colores corridos, nieve y tirones." : "Letra estrecha y apilada. Cada palabra entra de golpe.", 4, 146, W - 4, 18, 9, VentanaHerr.Gris));
                        hoja.Controls.Add(VentanaHerr.Texto(LetraPintor.Escena(e.Corte) ? "Para que quede con sus colores y fuentes, elígelo en ESTILOS. En COLORES cambias lo cantado (LETRA), lo que falta por cantar, el borde y el fondo." : "Cada palabra sale cuando se canta y la más importante va enorme. Para que quede con sus colores y fuentes, elígelo en ESTILOS. En FUENTE cambias la de la palabra grande; en COLORES, LETRA es la grande y LAS OTRAS FRASES, las pequeñas.", 4, 170, W - 4, 64, 9, VentanaHerr.Gris)); break;
                    }
                    Rotulo("Cómo entra cada frase", 4, 56); Botones_(LetraEstilo.Entradas, () => Estilo.Entrada, v => Cambia(x => x.Entrada = v), 4, 76, W - 4, 5, 8.5);
                    Rotulo("Cómo se va", 4, 174); Botones_(LetraEstilo.Salidas, () => Estilo.Salida, v => Cambia(x => x.Salida = v), 4, 194, W - 4, 7, 7.5);
                    Barra("Altura a los lados", 10, 90, () => e.AltoLado, v => Cambia(x => x.AltoLado = v), 4, 232, 440); hoja.Controls.Add(VentanaHerr.Texto(e.Reparto == "hondo" ? "Con PROFUNDIDAD las frases entran y se van a su manera: lo de arriba no cuenta." : "EN VARIOS SITIOS: por los bordes, nunca en medio ni donde tengas el ratón.", 456, 236, W - 456, 32, 8.5, VentanaHerr.Gris)); break;
                case "efectos":
                    Rotulo("Karaoke", 4, 2); Botones_(LetraEstilo.Karaokes, () => Estilo.Karaoke, v => Cambia(x => x.Karaoke = v), 4, 22, W - 4, 4, 8.5);
                    Rotulo("Mientras está", 4, 60, 160); Botones_(LetraEstilo.Movimientos, () => Estilo.Mueve, v => Cambia(x => x.Mueve = v), 4, 80, W - 4, 4, 8.5);
                    Rotulo("Volando alrededor", 4, 150, 200); Botones_(LetraEstilo.Particulas_, () => Estilo.Particulas, v => Cambia(x => x.Particulas = v), 4, 170, W - 4, 4, 8.5);
                    Barra("Fuerza de los efectos", 20, 200, () => e.Fuerza, v => Cambia(x => x.Fuerza = v), 4, 240, 440); hoja.Controls.Add(VentanaHerr.Texto(e.Reparto == "montaje" ? "Con MONTAJE las palabras van a su manera: de aquí solo cuenta la fuerza." : App.Aj.Epilepsia ? "Con el modo epilepsia casi todo esto está quieto." : "LATIDO va clavado con tu música si se sabe su ritmo; con YouTube Music, a ojo.", 456, 244, W - 456, 32, 8.5, VentanaHerr.Gris)); break;
                default:
                    Barra("Tamaño", 40, 250, () => e.Tam, v => Cambia(x => x.Tam = v), 4, 4, 440); Barra("Ancho en la pantalla", 25, 100, () => e.Ancho, v => Cambia(x => x.Ancho = v), 4, 40, 440); Barra("Fuerza de las otras frases", 0, 100, () => e.Opaco2, v => Cambia(x => x.Opaco2 = v), 4, 76, 440);
                    Rotulo("Cuántas frases", 460, 2); Botones_(new[] { ("1", "SOLO UNA"), ("2", "DOS"), ("3", "TRES") }, () => Estilo.Lineas.ToString(), v => Cambia(x => x.Lineas = int.Parse(v)), 460, 22, W - 460, 3); Rotulo("Hacia dónde", 460, 56); Botones_(new[] { ("0", "IZQUIERDA"), ("1", "CENTRO"), ("2", "DERECHA") }, () => Estilo.Alinear.ToString(), v => Cambia(x => x.Alinear = int.Parse(v)), 460, 76, W - 460, 3);
                    bMover = HBoton.Nuevo("", 4, 122, 240, 30, () => Mover(!Moviendo), 8.5); hoja.Controls.Add(bMover); hoja.Controls.Add(HBoton.Nuevo("DEVOLVER A SU SITIO", 252, 122, 192, 30, ASuSitio, 8.5)); var ju = HBoton.Nuevo("", 460, 122, W - 460, 30, null, 8.5); void Ju() { ju.Text = (App.Aj.LetJuegos ? "✔ " : "") + "TAMBIÉN JUGANDO"; HBoton.Marcar(ju, App.Aj.LetJuegos); } ju.Click += (s, x) => { App.Aj.LetJuegos = !App.Aj.LetJuegos; App.Aj.Guardar(); mirado = 0; Ju(); }; Ju(); hoja.Controls.Add(ju);
                    Rotulo("¿No cuadra con la música?", 4, 170); bTarde = HBoton.Nuevo("VA TARDE", 4, 194, 116, 30, () => { Mueve_(0.1); Movida(); }, 8.5); bAntes = HBoton.Nuevo("VA ANTES", 128, 194, 116, 30, () => { Mueve_(-0.1); Movida(); }, 8.5); hoja.Controls.Add(bTarde); hoja.Controls.Add(bAntes); Button td = null; td = HBoton.Nuevo("", 252, 194, 192, 30, () => { enTodas = !enTodas; td.Text = (enTodas ? "✔ " : "") + "EN TODAS LAS CANCIONES"; HBoton.Marcar(td, enTodas); Movida(); }, 8); td.Text = (enTodas ? "✔ " : "") + "EN TODAS LAS CANCIONES"; HBoton.Marcar(td, enTodas); hoja.Controls.Add(td); movida = VentanaHerr.Texto("", 456, 190, W - 456, 46, 8.5, VentanaHerr.Gris); hoja.Controls.Add(movida); Movida();
                    var sp = HBoton.Nuevo("", 504, 240, W - 504, 30, null, 8.5); void Sp() { sp.Text = (App.Aj.LetFuera ? "✔ " : "") + "TAMBIÉN CON SPOTIFY"; HBoton.Marcar(sp, App.Aj.LetFuera); } sp.Click += (s, x) => { App.Aj.LetFuera = !App.Aj.LetFuera; App.Aj.Guardar(); Sp(); }; Sp(); hoja.Controls.Add(sp);
                    if (!Lab.Todo) break; var tb = HBoton.Nuevo("TRADUCIRLA AL ESPAÑOL", 4, 240, 240, 30, null, 8.5); HBoton.Marcar(tb, App.Aj.LetTraducir); tb.Click += (s, x) => { PonerTraducir(!App.Aj.LetTraducir); HBoton.Marcar(tb, App.Aj.LetTraducir); }; hoja.Controls.Add(tb); var tl = VentanaHerr.Texto(tradDice != "" ? tradDice : "Debajo, en pequeño. La traduce tu PC, no sale de aquí.", 252, 240, 244, 32, 9, VentanaHerr.Gris); tl.Tag = "trad"; hoja.Controls.Add(tl); break;
            }
            VentanaHerr.EscalarNuevos(hoja); hoja.ResumeLayout(); try { Tema.Transparentar(); } catch { } if (bMover != null) Refrescar();
        }
        static int seguro = -1; static Label aviso_, movida; static void Aviso_(string t) { if (aviso_ != null && !aviso_.IsDisposed) aviso_.Text = t; }
        static bool enTodas;   // VA TARDE y VA ANTES mueven esta canción o todas (cascos Bluetooth, tele…)
        static void Mueve_(double seg) { if (!enTodas) { Ajustar(seg); return; } App.Aj.LetRetraso = Math.Round(Math.Max(-3, Math.Min(3, App.Aj.LetRetraso + seg)), 2); App.Aj.Guardar(); vista = int.MinValue; quieta = false; }
        static void Movida() { if (movida == null || movida.IsDisposed) return; double v = enTodas ? App.Aj.LetRetraso : Ajuste; movida.Text = (enTodas ? "Para cascos Bluetooth o una tele, que suenan con retraso: vale para todas." : "Una décima de segundo cada vez, hasta que cuadre. Se recuerda para esta canción.") + (v != 0 ? " Ahora: " + v.ToString("+0.##;-0.##", new System.Globalization.CultureInfo("es-ES")) + " s." : ""); }
        /// un cuadradito de color con borde
        class Panel_ : Control { readonly Func<Color> c; public Panel_(Func<Color> c) { this.c = c; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); } protected override void OnPaint(PaintEventArgs e) { using (var b = new SolidBrush(c())) e.Graphics.FillRectangle(b, 0, 0, Width, Height); using (var p = new Pen(Color.FromArgb(200, 200, 200), 1)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); } }

        static bool todas;
        static void Fuentes_(bool refresca)
        {
            const int W = LW - 32; var e = Estilo; var l = todas ? LetraFuentes.Todas() : LetraFuentes.Buenas(); fuentesLista = new Font[l.Count];
            var lb = new ListBox { Location = new Point(4, 4), Size = new Size(480, PH - 8), BorderStyle = BorderStyle.None, BackColor = Tema.Subir(Tema.F, 10), ForeColor = Color.White, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = G.Z(34), IntegralHeight = false, AccessibleName = "fuentes" }; lb.Items.AddRange(l.Cast<object>().ToArray());
            lb.DrawItem += (s, d) =>
            {
                if (d.Index < 0) return; try
                {
                    var n = l[d.Index]; bool si = (d.State & DrawItemState.Selected) != 0; using (var b = new SolidBrush(si ? Tema.TC(255) : lb.BackColor)) d.Graphics.FillRectangle(b, d.Bounds); d.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    var f = fuentesLista[d.Index]; if (f == null) { var fa = LetraFuentes.De(n); fuentesLista[d.Index] = f = new Font(fa, G.Z(19), LetraFuentes.Estilo(fa, false, false), GraphicsUnit.Pixel); }
                    using (var sf = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter }) using (var b = new SolidBrush(si ? Tema.Txt : Color.White)) using (var fp = new Font("Arial", G.Z(11), GraphicsUnit.Pixel)) using (var b2 = new SolidBrush(si ? Tema.Txt : Color.FromArgb(160, 160, 170))) { var r = new RectangleF(d.Bounds.X + G.Z(8), d.Bounds.Y, d.Bounds.Width - G.Z(170), d.Bounds.Height); d.Graphics.DrawString("Canta conmigo", f, b, r, sf); d.Graphics.DrawString(n, fp, b2, new RectangleF(d.Bounds.Right - G.Z(160), d.Bounds.Y, G.Z(156), d.Bounds.Height), sf); }
                }
                catch (Exception ex) { App.Log("letra lista", ex); }
            };
            var de = LetraFuentes.De(e.Fuente).Name; lb.SelectedIndex = l.FindIndex(x => x.Equals(de, StringComparison.OrdinalIgnoreCase)); if (lb.SelectedIndex > 1) lb.TopIndex = lb.SelectedIndex - 1; lb.SelectedIndexChanged += (s, x) => { if (lb.SelectedIndex >= 0) Cambia(q => q.Fuente = l[lb.SelectedIndex]); }; hoja.Controls.Add(lb);
            int bx = 498; void Si(string t, int y, Func<LetraEstilo, bool> lee, Action<LetraEstilo> da) { Button b = null; b = HBoton.Nuevo(t, bx, y, W - bx, 30, () => { Cambia(da); HBoton.Marcar(b, lee(Estilo)); }, 9); HBoton.Marcar(b, lee(e)); hoja.Controls.Add(b); }
            Si("NEGRITA", 4, x => x.Negrita, x => x.Negrita = !x.Negrita); Si("CURSIVA", 40, x => x.Cursiva, x => x.Cursiva = !x.Cursiva); Si("TODO EN MAYÚSCULAS", 76, x => x.Mayus, x => x.Mayus = !x.Mayus);
            var bt = HBoton.Nuevo(todas ? "VER LAS MEJORES" : "VER TODAS", bx, 126, W - bx, 30, () => { todas = !todas; hoja.BeginInvoke((Action)Pestana); }, 9); hoja.Controls.Add(bt); hoja.Controls.Add(HBoton.Nuevo("TRAER UNA (.TTF)…", bx, 162, W - bx, 30, () => { using (var d = new OpenFileDialog { Title = "Elige una fuente", Filter = "Fuentes|*.ttf;*.otf" }) if (d.ShowDialog(Ventana) == DialogResult.OK) TraerFuente(d.FileName); }, 9));
            aviso_ = VentanaHerr.Texto("Si a una fuente le falta una letra (ñ, japonés…), esa sale con otra.", bx, 200, W - bx, 48, 8.5, VentanaHerr.Gris); hoja.Controls.Add(aviso_);
        }
        public static void TraerFuente(string f) { try { var n = LetraFuentes.Traer(f); Cambia(q => q.Fuente = n); Pestana(); Aviso_("Puesta: " + n); } catch (Exception ex) { Aviso_("No puedo usar ese archivo como fuente."); App.Log("letra fuente", ex); } }
    }
}
