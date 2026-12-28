// EL KARAOKE EN GRANDE y lo de cada canción (26/12/2026): la pestaña CANCIÓN de la letra flotante.
//   - Karaoke = a pantalla completa, la portada borrosa detrás y la letra pasando, con la palabra que toca pintada. Clic en una frase = saltar ahí. ESC sale.
//   - ELEGIR OTRA LETRA = las demás que tiene LRCLIB (Letra.Opciones). Se recuerda para esa canción (Guardada.Elegida).
//   - ESTILO DE ESTA CANCIÓN = Guardada.Estilo: mientras suena manda sobre el normal (Letra.Estilo lo mira primero).
//   - ESTRIBILLO EN GRANDE (ajuste LetEstribillo) = las frases que se repiten seguidas salen más grandes.
//   - HACER UN VÍDEO = abre el editor con la canción, su portada y la letra (EditorNuevo.ConLetra). Solo con canciones del PC.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Letra
    {
        // ---------- el estribillo ----------
        static HashSet<int> estribillo = new HashSet<int>(); static LetraEstilo grande, grandeDe;
        /// las frases del estribillo: las que salen más de una vez y van con otra repetida al lado (una suelta que se repite no cuenta)
        public static HashSet<int> Estribillo(IList<Linea> l)
        {
            string P(int i) => i < 0 || i >= l.Count || l[i].Texto.StartsWith("♪") || l[i].Texto.StartsWith("●") ? "" : Pedido.Plano(l[i].Texto); var r = new HashSet<int>(); var pares = new Dictionary<string, List<int>>(); int ant = -1;
            for (int i = 0; i < l.Count; i++) { var b = P(i); if (b == "") continue; if (ant >= 0 && P(ant) != b) { var k = P(ant) + "|" + b; if (!pares.TryGetValue(k, out var q)) pares[k] = q = new List<int>(); q.Add(ant); q.Add(i); } ant = i; }
            foreach (var q in pares.Values) if (q.Count >= 4) foreach (var i in q) r.Add(i); return r.Count > l.Count * 0.7 ? new HashSet<int>() : r;   // si se repite casi todo, no hay nada que destacar
        }
        static LetraEstilo DeFrase(int n)
        {
            var e = Vivo; if (!App.Aj.LetEstribillo || e.Suelta || !estribillo.Contains(n)) return e; if (grandeDe == e) return grande;
            grandeDe = e; grande = e.Copia(); grande.Tam = Math.Min(250, (int)(e.Tam * 1.28)); grande.Brillo = Math.Min(100, e.Brillo + 30); return grande;
        }

        // ---------- el estilo de cada canción ----------
        static LetraEstilo deCancion; public static bool EstiloPropio => deCancion != null;
        public static void PonerEstiloPropio(bool si)
        {
            if (guardada == null || actual == null || lineas.Count == 0) return; if (si == EstiloPropio) return; var e = Estilo.Copia(); deCancion = guardada.Estilo = si ? e : null; Guardar(actual, guardada); quieta = false; vistaPrevia?.Invalidate(); Pestana();
        }

        // ---------- otra letra ----------
        public static void Elegir(Opcion o)
        {
            if (actual == null) return; var g = new Guardada { Lrc = o.Lrc, Elegida = true, Estilo = guardada?.Estilo }; Guardar(actual, g); guardada = g; trad = new Dictionary<string, string>(); lineas = Leer(g.Lrc); PonerVistas(); vista = int.MinValue; Di("Letra puesta: " + Nombre(actual)); Refrescar(); RefrescarEntera(); if (App.Aj.LetTraducir) _ = TraducirTodo();
        }
        static void PonerVistas() { vistas = Rellenar(lineas, Nombre(actual)); estribillo = Estribillo(vistas); Karaoke_.Olvida(); }

        // ---------- la pestaña CANCIÓN ----------
        static List<Opcion> otras; static string otrasDe = ""; public static List<Opcion> PruebaOtras => otras;
        static void PestanaCancion()
        {
            const int W = LW - 32; bool hay = lineas.Count > 0 && actual != null; Rotulo(hay ? "Suena: " + Nombre(actual) : "Pon una canción con letra para cambiar esto", 4, 2, W - 8);
            var k = HBoton.Nuevo("♪  KARAOKE EN GRANDE", 4, 28, 340, 40, () => AbrirKaraoke(), 11); hoja.Controls.Add(k); HBoton.Marcar(k, true);
            var v = HBoton.Nuevo("►  HACER UN VÍDEO CON LA LETRA", 4, 76, 340, 32, () => HacerVideo(), 9); hoja.Controls.Add(v); HBoton.Marcar(v, false, !hay);
            Button p = null; p = HBoton.Nuevo("", 4, 116, 340, 30, () => PonerEstiloPropio(!EstiloPropio), 8.5); p.Text = (EstiloPropio ? "✔ " : "") + "ESTE ESTILO, SOLO PARA ESTA CANCIÓN"; hoja.Controls.Add(p); HBoton.Marcar(p, EstiloPropio, !hay);
            Button c = null; void Mc() { c.Text = (App.Aj.LetEstribillo ? "✔ " : "") + "EL ESTRIBILLO, MÁS GRANDE"; HBoton.Marcar(c, App.Aj.LetEstribillo); } c = HBoton.Nuevo("", 4, 152, 340, 30, () => { App.Aj.LetEstribillo = !App.Aj.LetEstribillo; App.Aj.Guardar(); quieta = false; Mc(); }, 8.5); Mc(); hoja.Controls.Add(c);
            aviso_ = VentanaHerr.Texto(EstiloPropio ? "Lo que cambies ahora en las otras pestañas se queda solo en esta canción." : $"Teclas: {Teclas.Bonita(App.Aj.TecLetra)} esconde y saca la letra, {Teclas.Bonita(App.Aj.TecKaraoke)} abre el karaoke. Se cambian en Ajustes > Teclas.", 4, 190, 340, 50, 9, VentanaHerr.Gris); hoja.Controls.Add(aviso_);
            if (!Lab.Todo)
            {
                Rotulo("¿No sale la letra, o no es la buena?", 364, 28, W - 364); hoja.Controls.Add(VentanaHerr.Texto("Cópiala de donde quieras y pégala aquí. Luego pulsas espacio cuando empieza cada frase, y ya se queda guardada.", 364, 50, W - 364, 40, 9, VentanaHerr.Gris)); hoja.Controls.Add(HBoton.Nuevo("PEGAR LA LETRA", 364, 98, 200, 32, MostrarEntera, 9)); BotonOir(364, 146, W - 364, null); return;
            }
            Rotulo("¿No es esta letra, o va mal de tiempo?", 364, 28, W - 364); var dice = VentanaHerr.Texto("A veces hay varias de la misma canción.", 364, 48, W - 364, 20, 9, VentanaHerr.Gris); hoja.Controls.Add(dice);
            var lb = new ListBox { Location = new Point(364, 108), Size = new Size(W - 364, 100), BorderStyle = BorderStyle.None, BackColor = Tema.Subir(Tema.F, 10), ForeColor = Color.White, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = G.Z(38), IntegralHeight = false, AccessibleName = "letras" };
            void Llena() { lb.Items.Clear(); if (otras != null && otrasDe == clave) lb.Items.AddRange(otras.Cast<object>().ToArray()); }
            lb.DrawItem += (s, d) =>
            {
                if (d.Index < 0 || d.Index >= lb.Items.Count) return; var o = (Opcion)lb.Items[d.Index]; bool si = (d.State & DrawItemState.Selected) != 0, es = guardada != null && guardada.Lrc == o.Lrc; using (var b = new SolidBrush(si ? Tema.TC(255) : lb.BackColor)) d.Graphics.FillRectangle(b, d.Bounds); double du = actual?.Dura ?? 0;
                using (var f = new Font("Arial", G.Z(12), FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", G.Z(11), GraphicsUnit.Pixel)) using (var b = new SolidBrush(si ? Tema.Txt : Color.White)) using (var b2 = new SolidBrush(si ? Tema.Txt : Color.FromArgb(165, 165, 175))) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
                { int x = d.Bounds.X + G.Z(8), w = d.Bounds.Width - G.Z(12); d.Graphics.DrawString((es ? "✔ " : "") + o.Titulo + " — " + o.Artista, f, b, new RectangleF(x, d.Bounds.Y + G.Z(4), w, G.Z(16)), sf); d.Graphics.DrawString($"{(int)o.Dura / 60}:{(int)o.Dura % 60:00}{(du > 0 && Math.Abs(o.Dura - du) > 4 ? " ⚠ dura distinto" : "")} · {(o.Palabras ? "palabra a palabra" : "frase a frase")} · «{o.Muestra}»", f2, b2, new RectangleF(x, d.Bounds.Y + G.Z(20), w, G.Z(16)), sf); }
            };
            Button bu = null; bu = HBoton.Nuevo("BUSCAR OTRAS", 364, 72, 150, 30, async () =>
            {
                var a = actual; var q = clave; if (a == null) { dice.Text = "Ahora no suena nada."; return; } dice.Text = "Buscando…"; bu.Enabled = false;
                try { var le = Lecturas(a.Titulo, a.Artista); var l = await Opciones(le[0].Ti, le[0].Ar, a.Dura); for (int j = 1; j < Math.Min(3, le.Count) && l.Count == 0; j++) l = await Opciones(le[j].Ti, le[j].Ar, a.Dura); if (q != clave) return; otras = l; otrasDe = q; if (hoja == null || lb.IsDisposed) return; Llena(); dice.Text = l.Count == 0 ? "No hay ninguna con tiempos. Prueba LETRA ENTERA > PEGAR LETRA." : l.Count == 1 ? "Solo hay esta." : $"Hay {l.Count}. Haz clic en la buena."; }
                catch (Exception ex) { if (!lb.IsDisposed) dice.Text = "No he podido buscar: " + Red.Explicar(ex); } finally { if (!bu.IsDisposed) bu.Enabled = true; }
            }, 8.5); hoja.Controls.Add(bu); HBoton.Marcar(bu, false, actual == null);
            hoja.Controls.Add(HBoton.Nuevo("PEGARLA YO", 522, 72, W - 522, 30, MostrarEntera, 8.5)); lb.SelectedIndexChanged += (s, e) => { if (lb.SelectedItem is Opcion o) { Elegir(o); dice.Text = "Puesta. Se recuerda para esta canción."; lb.Invalidate(); } }; hoja.Controls.Add(lb); Llena(); BotonOir(364, 214, W - 364, dice);
        }

        // que la escuche el PC (LetraOido.cs): el botón, el de volver y, si no hay otro sitio donde decirlo, la explicación
        static Button bOir, bVolver; static Label oirDice;
        static void BotonOir(int x, int y, int w, Label dice)
        {
            oirDice = dice; if (dice == null) { oirDice = VentanaHerr.Texto("La IA de tu PC la escucha y pone cada palabra en su segundo. Si no hay letra, la escribe de oído.", x, y + 38, w, 48, 9, VentanaHerr.Gris); hoja.Controls.Add(oirDice); }
            bOir = HBoton.Nuevo("", x, y, w - 120, 32, () => _ = Escuchar(), 8.5); bVolver = HBoton.Nuevo("LA DE ANTES", x + w - 112, y, 112, 32, VolverAntes, 8.5); hoja.Controls.Add(bOir); hoja.Controls.Add(bVolver); var so = HBoton.Nuevo("", x, y + (dice == null ? 90 : 36), w, 28, null, 8); void So() { so.Text = (App.Aj.LetOirSola ? "✔ " : "") + "SI NO HAY LETRA, ESCUCHARLA SOLO"; HBoton.Marcar(so, App.Aj.LetOirSola); } so.Click += (s, e) => { App.Aj.LetOirSola = !App.Aj.LetOirSola; App.Aj.Guardar(); So(); if (App.Aj.LetOirSola) OirSola(); }; So(); hoja.Controls.Add(so); PonOido();
        }
        static void PonOido()
        {
            if (bOir != null && !bOir.IsDisposed) { bOir.Text = Oyendo ? "ESCUCHANDO… (CLIC PARA PARAR)" : "QUE LA ESCUCHE Y LA CUADRE MI PC"; HBoton.Marcar(bOir, Oyendo, !Oyendo && actual == null); HBoton.Marcar(bVolver, false, !HayAntes || Oyendo); if (oyeDice != "" && oirDice != null && !oirDice.IsDisposed) oirDice.Text = oyeDice; } if (Entera != null && !Entera.IsDisposed && oyeDice != "" && oyeDice != diceE) Dice_(oyeDice);
        }

        // ---------- un vídeo con la letra ----------
        public static void HacerVideo()
        {
            if (actual == null || lineas.Count == 0) { Aviso_("Pon antes una canción con letra."); return; } if (actual.Ruta == "" || !File.Exists(actual.Ruta)) { Aviso_("Esta suena de YouTube Music. Bájala antes (Música > DESCARGAR LA QUE SUENA), ponla desde MI MÚSICA y vuelve aquí."); return; }
            string foto = null; var po = PruebaFuente != null ? PruebaPortada : Musica.Portada; try { if (po != null) { foto = Path.Combine(EditorNuevo.CarpetaTrucos, "Portada " + Regex.Replace(Nombre(actual), "[\\\\/:*?\"<>|]", "") + ".png"); po.Save(foto, ImageFormat.Png); } } catch (Exception ex) { App.Log("letra vídeo", ex); foto = null; }
            double aj = Ajuste; EditorNuevo.ConLetra(actual.Ruta, foto, Limpio(actual.Titulo), Regex.Replace(actual.Artista, @"\s+-\s+Topic$", ""), EditorNuevo.LineasJs(actual.Dura > 0 ? lineas : lineas, aj)); if (Musica.SonandoLocal) Musica.Pausa();
        }

        // ---------- karaoke ----------
        static Karaoke_ kara; public static Form Karaoke => kara; public static bool EnKaraoke => kara != null && !kara.IsDisposed; public static Size PruebaKaraoke;
        public static void AbrirKaraoke() { if (EnKaraoke) { kara.Close(); return; } Usada(); kara = new Karaoke_(); reloj.Interval = 60; reloj.Start(); kara.Show(); if (!PruebaFuera) kara.Activate(); }
        static void KaraokeCerrado() { kara = null; Cantar.Poner(false); Musica.PonerSinVoz(false); vista = int.MinValue; if (!App.Aj.LetActivo && !Servir) { reloj.Stop(); clave = ""; Olvidar(); } Refrescar(); }
        /// el segundo de la canción, sin saltitos entre una mirada y otra
        static double Segundo() => va + (actual != null && actual.Suena ? Math.Min(0.5, unchecked(App.Ahora - vaT) / 1000.0) : 0) + Ajuste + App.Aj.LetRetraso;

        class Karaoke_ : Form
        {
            class Pal { public GraphicsPath P; public float X, Y, W; public double A, B; }
            class Bloque { public List<Pal> Ps = new List<Pal>(); public float Alto, Ancho; }
            static readonly Dictionary<Linea, Bloque> hechos = new Dictionary<Linea, Bloque>(); public static void Olvida() { foreach (var b in hechos.Values) foreach (var p in b.Ps) p.P.Dispose(); hechos.Clear(); }
            readonly Timer t = new Timer { Interval = 30 }; Bitmap foto, fondo; object fotoDeK; LetraPaleta pal; double baja = double.NaN; int visto, raton = App.Ahora; bool oculto; float K; readonly List<(RectangleF r, double t)> zonas = new List<(RectangleF, double)>(); readonly Dictionary<Linea, float> gr = new Dictionary<Linea, float>(); string hechoCon = ""; Point rat;
            public Karaoke_()
            {
                var sc = App.Panel != null && !App.Panel.IsDisposed ? Screen.FromControl(App.Panel) : Screen.PrimaryScreen; Text = "Karaoke"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; BackColor = Color.Black; KeyPreview = true; ShowInTaskbar = true; Bounds = PruebaFuera ? new Rectangle(new Point(-9000, 0), PruebaKaraoke.IsEmpty ? new Size(1920, 1080) : PruebaKaraoke) : sc.Bounds;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true); visto = App.Ahora;
                t.Tick += (s, e) => { Mira(); Musica.MirarVoz(); if (Cantar.Puesto) Cantar.Paso(actual?.Ruta ?? "", Segundo() - Ajuste - App.Aj.LetRetraso, actual != null && actual.Suena, vistas.Count > 0 ? Toca(vistas, Segundo()) : 0, vistas.Select(l => l.T - Ajuste - App.Aj.LetRetraso).ToArray()); if (!oculto && unchecked(App.Ahora - raton) > 3000 && !PruebaFuera && ContainsFocus) { oculto = true; Cursor.Hide(); } SetThreadExecutionState(2); Invalidate(); }; t.Start();
                MouseMove += (s, e) => { if (e.Location == rat) return; rat = e.Location; raton = App.Ahora; Cursor_(); Cursor = bVoz.Contains(e.Location) || bPun.Contains(e.Location) || bDos.Contains(e.Location) || zonas.Any(z => z.r.Contains(e.Location)) ? Cursors.Hand : Cursors.Default; }; MouseDown += (s, e) => Clic(e.Location); Deactivate += (s, e) => Cursor_();
            }
            protected override bool ShowWithoutActivation => PruebaFuera;
            void Cursor_() { if (oculto) { oculto = false; Cursor.Show(); } }
            RectangleF bVoz; public Rectangle PruebaVoz => Rectangle.Round(bVoz); void ClicVoz() { raton = App.Ahora; Musica.PonerSinVoz(!Musica.SinVoz); } RectangleF bPun; void ClicPuntos() { raton = App.Ahora; Cantar.Poner(!Cantar.Puesto); } RectangleF bDos; void ClicDos() { raton = App.Ahora; Cantar.Cambiar(); } public Rectangle PruebaDos => Rectangle.Round(bDos); public Rectangle PruebaPuntos => Rectangle.Round(bPun);
            public void Clic(Point p) { if (bVoz.Contains(p)) { ClicVoz(); return; } if (bPun.Contains(p)) { ClicPuntos(); return; } if (bDos.Contains(p)) { ClicDos(); return; } foreach (var (r, seg) in zonas) if (r.Contains(p)) { IrA(seg); return; } }
            protected override bool ProcessCmdKey(ref Message m, Keys k)
            {
                raton = App.Ahora; switch (k)
                {
                    case Keys.V: ClicVoz(); return true; case Keys.P: ClicPuntos(); return true; case Keys.D: ClicDos(); return true;
                    case Keys.Escape: case Keys.F11: Close(); return true; case Keys.Space: if (actual != null && actual.Suena) Musica.Pausa(); else _ = Musica.Seguir(); return true;
                    case Keys.Left: Ajustar(-0.1); return true; case Keys.Right: Ajustar(0.1); return true;
                    case Keys.Up: case Keys.Down: { int n = Toca(vistas, Segundo()) + (k == Keys.Up ? -1 : 1); if (n >= 0 && n < vistas.Count) IrA(vistas[n].T); return true; }
                }
                return base.ProcessCmdKey(ref m, k);
            }
            protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); t.Dispose(); Cursor_(); foto?.Dispose(); fondo?.Dispose(); Olvida(); SetThreadExecutionState(0x80000000); base.OnFormClosed(e); KaraokeCerrado(); }

            // ---------- la portada ----------
            void Mira()
            {
                var c = actual; object de = c == null ? null : PruebaFuente != null ? PruebaPortada : c.Ruta != "" ? (object)Musica.Portada : c.Foto; if (de as string == "") de = null; if (Equals(de, fotoDeK) && fondo != null) return; fotoDeK = de;
                if (de is Bitmap b) Foto(new Bitmap(b)); else { Foto(null); if (de is string u && DeGoogle(u)) _ = Baja(u); }
            }
            async Task Baja(string u) { try { var d = await httpFoto.GetByteArrayAsync(Regex.Replace(u, @"=w\d+-h\d+", "=w544-h544")); if (IsDisposed || !Equals(fotoDeK, u)) return; using (var m = new MemoryStream(d)) using (var i = Image.FromStream(m)) Foto(new Bitmap(i)); } catch (Exception ex) { App.Log("karaoke portada", ex); } }
            void Foto(Bitmap b)
            {
                foto?.Dispose(); foto = b; fondo?.Dispose(); pal = b != null ? LetraPaleta.Sacar(b) : null; int w = (int)(ClientSize.Width * 1.12), h = (int)(ClientSize.Height * 1.12); fondo = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(fondo))
                {
                    if (b == null) using (var lg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Mezcla(Tema.TC(255), Color.Black, 0.55), Mezcla(Tema.TC(255), Color.Black, 0.92), 55f)) g.FillRectangle(lg, 0, 0, w, h);
                    else
                    {   // borrosa: se encoge mucho y se estira en dos veces
                        int cw = 26, ch = Math.Max(4, cw * h / w); using (var a = new Bitmap(cw, ch, PixelFormat.Format32bppPArgb)) using (var a2 = new Bitmap(cw * 9, ch * 9, PixelFormat.Format32bppPArgb)) using (var ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(WrapMode.TileFlipXY); double r = Math.Max(cw / (double)b.Width, ch / (double)b.Height); int sw = (int)(cw / r), sh = (int)(ch / r);
                            using (var q = Graphics.FromImage(a)) { q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.DrawImage(b, new Rectangle(0, 0, cw, ch), (b.Width - sw) / 2, (b.Height - sh) / 2, sw, sh, GraphicsUnit.Pixel, ia); }
                            using (var q = Graphics.FromImage(a2)) { q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.PixelOffsetMode = PixelOffsetMode.Half; q.DrawImage(a, new Rectangle(0, 0, a2.Width, a2.Height), 0, 0, cw, ch, GraphicsUnit.Pixel, ia); }
                            g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(a2, new Rectangle(0, 0, w, h), 0, 0, a2.Width, a2.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                    using (var n = new SolidBrush(Color.FromArgb(b == null ? 0 : 128, 0, 0, 0))) g.FillRectangle(n, 0, 0, w, h);
                }
            }
            static Color Mezcla(Color a, Color b, double t) => Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

            // ---------- la letra ----------
            const float EM = 74;
            Bloque De(Linea l, float ancho, FontFamily fa, FontStyle es, bool mayus)
            {
                if (hechos.TryGetValue(l, out var b)) return b; b = new Bloque(); var cu = PorPalabras(l); var w = Regex.Matches(l.Texto, @"\S+"); float x = 0, y = 0, alto = EM * 1.2f, esp = EM * 0.3f;
                using (var sf = new StringFormat(StringFormat.GenericTypographic)) for (int i = 0; i < w.Count; i++)
                    {
                        var p = new GraphicsPath(); p.AddString(mayus ? w[i].Value.ToUpper() : w[i].Value, fa, (int)es, EM, PointF.Empty, sf); var r = p.GetBounds(); float an = r.Right; if (x > 0 && x + an > ancho) { x = 0; y += alto; }
                        b.Ps.Add(new Pal { P = p, X = x, Y = y, W = an, A = cu[i], B = i + 1 < cu.Length ? cu[i + 1] : Math.Max(l.Fin, cu[i] + 0.25) }); b.Ancho = Math.Max(b.Ancho, x + an); x += an + esp;
                    }
                b.Alto = y + alto; return hechos[l] = b;
            }
            protected override void OnPaint(PaintEventArgs e) { try { Pinta_(e.Graphics); } catch (Exception ex) { t.Stop(); App.Log("karaoke", ex); BeginInvoke((Action)Close); } }
            void Pinta_(Graphics g)
            {
                int ya = App.Ahora; double dt = Math.Min(0.2, unchecked(ya - visto) / 1000.0); visto = ya; float W = ClientSize.Width, H = ClientSize.Height; bool pie = H > W * 1.25f; K = (pie ? W * 1.25f : Math.Min(H, W * 0.62f)) / 1080f; float vw = W / K, vh = H / K; bool quieto = App.Aj.Epilepsia; double seg = Segundo();
                g.CompositingMode = CompositingMode.SourceCopy; float mx = W * 0.06f, my = H * 0.06f; double a = quieto ? 0 : ya / 9000.0; if (fondo != null) g.DrawImageUnscaled(fondo, (int)(-mx + Math.Sin(a) * mx), (int)(-my + Math.Cos(a * 0.83) * my)); else g.Clear(Color.Black); g.CompositingMode = CompositingMode.SourceOver;
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; var es = Vivo; var fa = LetraFuentes.De(es.Fuente); var fe = LetraFuentes.Estilo(fa, true, es.Cursiva);
                var acento = pal != null ? pal.Vestir(LetraEstilo.Hechos[0]) is LetraEstilo q ? LetraPintor.Hex(q.Color1) : Color.White : Claro();
                // la portada y el nombre
                float px = pie ? 70 : 90, lado = pie ? 230 : 400, py = pie ? 80 : (vh - lado) / 2 - 70; g.ScaleTransform(K, K);
                using (var so = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(so, px + 10, py + 14, lado, lado);
                if (foto != null) { int m = Math.Min(foto.Width, foto.Height); g.DrawImage(foto, new RectangleF(px, py, lado, lado), new RectangleF((foto.Width - m) / 2f, (foto.Height - m) / 2f, m, m), GraphicsUnit.Pixel); } else using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) using (var f = new Font("Segoe UI Symbol", lado * 0.5f, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { g.FillRectangle(b, px, py, lado, lado); g.DrawString("♪", f, Brushes.White, new RectangleF(px, py, lado, lado), sf); }
                var c = actual; using (var f = new Font("Arial", 34, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 25, GraphicsUnit.Pixel)) using (var gr2 = new SolidBrush(Color.FromArgb(190, 255, 255, 255))) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord })
                {
                    float tx = pie ? px + lado + 34 : px, ty = pie ? py + 50 : py + lado + 28, tw = pie ? vw - tx - 60 : lado + 20; if (c != null) { var ti = Limpio(c.Titulo); var tam = g.MeasureString(ti, f, new SizeF(tw, 84), sf); g.DrawString(ti, f, Brushes.White, new RectangleF(tx, ty, tw, 84), sf); g.DrawString(Regex.Replace(c.Artista, @"\s+-\s+Topic$", ""), f2, gr2, new RectangleF(tx, ty + tam.Height + 4, tw, 32), sf); }
                    else g.DrawString("Pon una canción", f, Brushes.White, new RectangleF(tx, ty, tw, 84), sf);
                    // por dónde va
                    float bx = pie ? 70 : 90, by = vh - 64, bw = vw - bx * 2; using (var b = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(b, bx, by, bw, 5); if (c != null && c.Dura > 0) using (var b = new SolidBrush(acento)) g.FillRectangle(b, bx, by, bw * (float)Math.Max(0, Math.Min(1, (seg - Ajuste) / c.Dura)), 5);
                    PintaVoz(g, bx, by, bw, vh, pie, acento, ya);
                    if (unchecked(ya - raton) < 3500) g.DrawString("ESPACIO: pausa     ← →: la letra va antes o después" + (Ajuste != 0 ? $" ({Ajuste:+0.0;-0.0} s)" : "") + "     Clic en una frase: saltar     ESC: salir", f2, gr2, new RectangleF(bx, by + 14, bw, 32), sf);
                }
                // las frases: la que toca, grande y en el centro
                float lx = pie ? 70 : px + lado + 110, lw = vw - lx - 80, top = pie ? py + lado + 60 : 30, hondo = vh - 96 - top - (Cantar.Puesto ? 330 : 0), centro = top + hondo * (pie ? 0.36f : 0.42f); zonas.Clear();
                if (Cantar.Puesto) using (var f = new Font("Arial Black", 42, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 24, GraphicsUnit.Pixel)) Cantar.Pintar(g, new RectangleF(lx, vh - 336, vw - lx - (pie ? 70 : 90), 170), seg - Ajuste - App.Aj.LetRetraso, acento, f, f2);
                if (vistas.Count == 0) { using (var f = new Font("Arial", 40, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.DrawString(estado == "" ? "Pon una canción en Música y canta." : estado, f, b, new RectangleF(lx, centro - 60, lw, 240)); g.ResetTransform(); return; }
                string con = fa.Name + fe + es.Mayus + (int)lw; if (con != hechoCon) { hechoCon = con; Olvida(); } int n = Math.Max(0, Toca(vistas, seg)); float Tam_(int i) => gr.TryGetValue(vistas[i], out var v) ? v : i == n ? 1f : 0.62f;
                float paso = quieto ? 1 : (float)Math.Min(1, dt * 9); for (int i = Math.Max(0, n - 6); i < Math.Min(vistas.Count, n + 9); i++) { float meta = i == n ? estribillo.Contains(i) ? 1.12f : 1f : 0.62f, v = Tam_(i); gr[vistas[i]] = v + (meta - v) * paso; }
                double meta_ = n; baja = double.IsNaN(baja) || Math.Abs(baja - meta_) > 4 ? meta_ : baja + (meta_ - baja) * paso;   // cuánto va bajando la lista, en frases
                float Alto_(int i) => De(vistas[i], lw, fa, fe, es.Mayus).Alto * Tam_(i) + 26; int bi = (int)Math.Floor(baja); float y0 = centro - Alto_(Math.Min(vistas.Count - 1, bi)) / 2; if (bi + 1 < vistas.Count) y0 -= (float)(baja - bi) * (Alto_(bi) / 2 + Alto_(bi + 1) / 2);
                var estado_ = g.Save(); g.SetClip(new RectangleF(0, top, vw, hondo)); float y = y0; for (int i = Math.Min(vistas.Count - 1, bi); i >= 0; i--) { if (i < bi) y -= Alto_(i); Frase(i, y); if (y < top - 200) break; } y = y0; for (int i = bi; i < vistas.Count && y < top + hondo; i++) { if (i > bi) Frase(i, y); y += Alto_(i); } g.Restore(estado_); if (Cantar.PintarFin(g, vw, vh, acento)) { } g.ResetTransform();
                void Frase(int i, float fy)
                {
                    var l = vistas[i]; var b = De(l, lw, fa, fe, es.Mayus); float s = Tam_(i), borde = Math.Min(1, Math.Min(Math.Max(0, (fy + b.Alto * s - top) / 90f), Math.Max(0, (top + hondo - fy) / 110f))); if (borde <= 0) return; int lej = Math.Abs(i - n); bool toca = i == n; int al = (int)(borde * (toca ? 125 : i < n ? Math.Max(45, 110 - lej * 22) : Math.Max(60, 165 - lej * 24)));
                    zonas.Add((new RectangleF(lx * K, fy * K, Math.Max(200, b.Ancho * s) * K, b.Alto * s * K), l.T)); var m = g.Transform; g.TranslateTransform(lx, fy); g.ScaleTransform(s, s);
                    var suyo = Cantar.ColorDe(l.T - Ajuste - App.Aj.LetRetraso, acento); using (var flo = new SolidBrush(Color.FromArgb(al, Cantar.PorTurnos ? Mezcla(suyo, Color.White, 0.45) : Color.White))) using (var si = new SolidBrush(Color.FromArgb((int)(255 * borde), suyo)))
                        foreach (var p in b.Ps)
                        {
                            float sube = 0; if (toca && !quieto && seg >= p.A && seg < p.B) sube = (float)Math.Sin(Math.PI * Math.Min(1, (seg - p.A) / Math.Max(0.12, p.B - p.A))) * 5; g.TranslateTransform(p.X, p.Y - sube);
                            if (!toca || seg < p.A) g.FillPath(flo, p.P); else if (seg >= p.B) g.FillPath(si, p.P); else { float cx = p.W * (float)((seg - p.A) / (p.B - p.A)); var g2 = g.Save(); g.SetClip(new RectangleF(cx, -EM, p.W + EM, EM * 4), CombineMode.Intersect); g.FillPath(flo, p.P); g.Restore(g2); g2 = g.Save(); g.SetClip(new RectangleF(-EM, -EM, EM + cx, EM * 4), CombineMode.Intersect); g.FillPath(si, p.P); g.Restore(g2); }
                            g.TranslateTransform(-p.X, -p.Y + sube);
                        }
                    g.Transform = m;
                }
            }
            /// el botón SIN VOZ: sale al mover el ratón, y se queda mientras está puesto o trabajando
            /// en las pruebas, más alta que la pantalla (si no, Windows la recorta y lo «vertical» no lo es)
            protected override void WndProc(ref Message m) { base.WndProc(ref m); if (m.Msg == 0x24 && !PruebaKaraoke.IsEmpty) { System.Runtime.InteropServices.Marshal.WriteInt32(m.LParam, 32, 4000); System.Runtime.InteropServices.Marshal.WriteInt32(m.LParam, 36, 4000); } }
            void PintaVoz(Graphics g, float bx, float by, float bw, float vh, bool pie, Color acento, int ya)
            {
                bool puesto = Musica.SinVoz, va = Musica.QuitandoVoz; var que = Cantar.Dice != "" ? Cantar.Dice : Musica.VozDice; bool dice = que != ""; if (!puesto && !va && !dice && unchecked(ya - raton) > 3500) { bVoz = bPun = bDos = RectangleF.Empty; return; } const float w = 250, h = 54; var r = new RectangleF(bx + bw - w, by - h - 22, w, h); bVoz = new RectangleF(r.X * K, r.Y * K, r.Width * K, r.Height * K); bool listo = puesto && !va;
                using (var p = new GraphicsPath()) using (var f = new Font("Arial", 25, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 23, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var de = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord })
                {
                    p.AddArc(r.X, r.Y, h, h, 90, 180); p.AddArc(r.Right - h, r.Y, h, h, 270, 180); p.CloseFigure(); using (var b = new SolidBrush(listo ? acento : Color.FromArgb(150, 0, 0, 0))) g.FillPath(b, p);
                    if (va) { var q = g.Save(); g.SetClip(p, CombineMode.Intersect); using (var b = new SolidBrush(Color.FromArgb(150, acento))) g.FillRectangle(b, r.X, r.Y, w * (float)Math.Max(0.02, Math.Min(1, Musica.VozVa)), h); g.Restore(q); } using (var pe = new Pen(Color.FromArgb(listo ? 0 : 150, 255, 255, 255), 2)) g.DrawPath(pe, p);
                    Pastilla(r.X - 220, Cantar.Puesto, Cantar.Puesto ? "✔ PUNTOS" : "PUNTOS  (P)", ref bPun); if (Cantar.Puesto) Pastilla(r.X - 440, Cantar.Modo != Cantar.Modos.Solo, Cantar.Modo == Cantar.Modos.Solo ? "DE DOS  (D)" : Cantar.Modo == Cantar.Modos.Turnos ? "✔ TURNOS" : "✔ 2 MICROS", ref bDos); else bDos = RectangleF.Empty; using (var b = new SolidBrush(listo && acento.GetBrightness() > 0.5f ? Color.FromArgb(20, 20, 26) : Color.White)) g.DrawString(va ? (Math.Max(0, Musica.VozVa) * 100).ToString("0") + " %" : puesto ? "✔ SIN VOZ" : "SIN VOZ  (V)", f, b, r, sf); if (dice) { float dw = pie ? bw : bw * 0.5f; var z = pie ? new RectangleF(bx, r.Y - 74, bw, 64) : new RectangleF(r.X - dw - 20 - (Cantar.Puesto ? 448 : 224), r.Y - 6, dw, h + 12); using (var so = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.DrawString(que, f2, so, new RectangleF(z.X + 2, z.Y + 2, z.Width, z.Height), de); g.DrawString(que, f2, Brushes.White, z, de); }
                    void Pastilla(float px, bool on, string dic, ref RectangleF bo)
                    {
                        var q = new RectangleF(px, r.Y, 206, h); bo = new RectangleF(q.X * K, q.Y * K, q.Width * K, q.Height * K); using (var p2 = new GraphicsPath()) { p2.AddArc(q.X, q.Y, h, h, 90, 180); p2.AddArc(q.Right - h, q.Y, h, h, 270, 180); p2.CloseFigure(); using (var b2 = new SolidBrush(on ? acento : Color.FromArgb(150, 0, 0, 0))) g.FillPath(b2, p2); using (var pe = new Pen(Color.FromArgb(on ? 0 : 150, 255, 255, 255), 2)) g.DrawPath(pe, p2); }
                        using (var b2 = new SolidBrush(on && acento.GetBrightness() > 0.5f ? Color.FromArgb(20, 20, 26) : Color.White)) g.DrawString(dic, f, b2, q, sf);
                    }
                }
            }
            [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        }
        /// esconder y sacar la letra (tecla TecLetra)
        public static void Alternar() { Poner(!App.Aj.LetActivo); if (!App.Aj.LetActivo) return; if (Ahora() == null) Bandeja.Globo("Letra flotante encendida. Pon algo en Música y sale sola."); }
    }
}
