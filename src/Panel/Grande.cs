// =====================================================================
//  PANTALLA COMPLETA (botón ⛶ del panel, F11, el icono del reloj o la voz «pantalla completa»). Pensada para quien ve el PC desde el móvil
//  (Moonlight, Steam Link...): todo grande, para el dedo. A un lado, la escena de la skin (la misma que pinta su Estilo, en grande), la hora,
//  el volumen y la música; al otro, tres pestañas: BOTONES (los del panel), SKINS y CAMBIAR COSAS (Cosas()).
//  - Todo está pintado a mano a tamaño base (alto 540) y se estira a la pantalla: lo quieto va en un dibujo guardado (fondo) y solo se
//    repinta la escena. Toque = soltar sin moverse; deslizar a los lados = cambiar de página.
//  - El panel sigue vivo detrás (es su dueño): sus animaciones y frases son las que se ven aquí.
//  - Al conectar el móvil cambia la resolución: Vigilar() lo ve y se recoloca.
//  - BotonVolver = bolita que sale mientras miras otra cosa, para volver con un toque. Nunca encima de un juego o vídeo a pantalla completa.
//  Pruebas: EXE_GRANDE_PRUEBA=1920x1080 (fuera de la pantalla, con ese tamaño; no toca el volumen ni las teclas: Grande.Ultima).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.F11) { Grande.Alternar(); return true; } if (TeclaPanel(k)) return true; return base.ProcessCmdKey(ref m, k); }

        /// un clic en la escena desde otro sitio (la pantalla completa). p = en la escena, a tamaño base
        public void TocarEscena(PointF p)
        {
            if (Ocupado) return;
            Seguro(() =>
            {
                if (Es.RatonAbajo(p, MouseButtons.Left)) return;
                foreach (var a in Actores.Values) if (a.Visible && a.Rect.Contains((int)p.X, (int)p.Y)) { Es.ClicActor(a.Id); return; }
                if (Pb != null) Es.ClicActor("main");
            });
        }
    }

    public static class Grande
    {
        public static VentanaGrande Ventana; static bool encimaAntes;
        internal static readonly string Prueba = Environment.GetEnvironmentVariable("EXE_GRANDE_PRUEBA") ?? "";
        public static string Ultima = ""; public static int PruebaVolumen = 50;
        public static bool Abierta => Ventana != null && !Ventana.IsDisposed;

        public static void Alternar() { if (Abierta) Cerrar(); else Abrir(); }
        public static void Abrir()
        {
            var p = App.Panel; if (p == null || p.IsDisposed) return;
            if (Abierta) { Ventana.Volver(); return; }
            if (p.Escondido) p.Reaparecer();
            if (Aviso(p)) { p.Seguro(() => p.Activate()); return; }   // primero, el aviso de epilepsia
            encimaAntes = p.TopMost; p.TopMost = false;   // si no, taparía también lo que se abra desde aquí
            Ventana = new VentanaGrande(p); Ventana.Show(); Ventana.Activate();
        }
        static bool Aviso(VentanaPanel p) => p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().Any(b => b.Text.Contains("CONTINUAR"));
        public static void Cerrar()
        {
            var v = Ventana; Ventana = null; if (v == null) return; v.Dispose();
            var p = App.Panel; if (p == null || p.IsDisposed) return; p.TopMost = App.Aj.Encima; p.Activate();
        }
        /// una tecla de Windows (multimedia, Win+Tab...)
        public static void Teclas(params byte[] k)
        {
            Ultima = "teclas " + string.Join(",", k); if (Prueba != "") return;
            foreach (var x in k) keybd_event(x, 0, 0, UIntPtr.Zero); foreach (var x in k.Reverse()) keybd_event(x, 0, 2, UIntPtr.Zero);
        }
        public static void Abre(string que) { Ultima = "abre " + que; if (Prueba == "") try { Process.Start(new ProcessStartInfo(que) { UseShellExecute = true }); } catch (Exception ex) { App.Log("grande abrir", ex); } }
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr e);
    }

    /// el volumen del PC (el de la barra de Windows). -1 = no hay altavoces
    public static class VolumenPc
    {
        static T Con<T>(Func<IAudioEndpointVolume, T> f, T mal)
        {
            object o = null; GrabaSonido.IMMDevice d = null; object e = null;
            try
            {
                e = new GrabaSonido.MMDeviceEnumerator(); if (((GrabaSonido.IMMDeviceEnumerator)e).GetDefaultAudioEndpoint(0, 1, out d) < 0) return mal;
                var iid = typeof(IAudioEndpointVolume).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out o) < 0) return mal; return f((IAudioEndpointVolume)o);
            }
            catch { return mal; }
            finally { foreach (var x in new[] { o, d, e }) if (x != null) Marshal.ReleaseComObject(x); }
        }
        public static int Valor
        {
            get => Grande.Prueba != "" ? Grande.PruebaVolumen : Con(v => v.GetMasterVolumeLevelScalar(out float n) < 0 ? -1 : (int)Math.Round(n * 100), -1);
            set { value = Math.Max(0, Math.Min(100, value)); if (Grande.Prueba != "") Grande.PruebaVolumen = value; else Con(v => { var g = Guid.Empty; v.SetMasterVolumeLevelScalar(value / 100f, ref g); if (value > 0) v.SetMute(false, ref g); return 0; }, 0); }
        }
        public static bool Mudo => Grande.Prueba == "" && Con(v => v.GetMute(out bool m) >= 0 && m, false);
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioEndpointVolume
        {
            [PreserveSig] int A(IntPtr n); [PreserveSig] int B(IntPtr n); [PreserveSig] int GetChannelCount(out int n);
            [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid g); [PreserveSig] int SetMasterVolumeLevelScalar(float n, ref Guid g);
            [PreserveSig] int GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float n);
            [PreserveSig] int C(int c, float n, ref Guid g); [PreserveSig] int D(int c, float n, ref Guid g); [PreserveSig] int E(int c, out float n); [PreserveSig] int F(int c, out float n);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
        }
    }

    public class VentanaGrande : Form
    {
        class Zona { public RectangleF R; public string Txt = "", Sub = "", Icono = "", Clase = ""; public bool Si; public Action Toca; public Skin De; public Image Foto; }
        readonly VentanaPanel P; readonly Timer t = new Timer { Interval = 50 }; readonly List<Zona> zonas = new List<Zona>();
        Bitmap fondo; float Z = 1; int W, H;                       // tamaño base
        RectangleF rEsc, rVol, rGrid; string pestana = "botones"; int pag, pags = 1; bool sucio = true;
        string firma = ""; int cada; Zona apretada; PointF? abajo; bool enVol; int vol = -1; bool mudo;
        BotonVolver bola; static readonly Dictionary<string, Image> fotos = new Dictionary<string, Image>();

        public VentanaGrande(VentanaPanel p)
        {
            P = p; Owner = p; Text = "c00lgui · pantalla completa"; Icon = p.Icon; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; KeyPreview = true; BackColor = Tema.F;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
            Poner(Sitio()); Medir(); vol = VolumenPc.Valor; mudo = VolumenPc.Mudo;
            t.Tick += (s, e) => { try { Vigilar(); } catch (Exception ex) { App.Log("grande", ex); } }; t.Start();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.F11) Grande.Cerrar(); else if (e.KeyCode == Keys.Right) Pasar(1); else if (e.KeyCode == Keys.Left) Pasar(-1); };
            FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; BeginInvoke((Action)Grande.Cerrar); } };
        }
        protected override bool ShowWithoutActivation => Grande.Prueba != "";
        protected override void Dispose(bool d) { if (d) { t.Dispose(); fondo?.Dispose(); fondo = null; tmp?.Dispose(); tmp = null; bola?.Dispose(); bola = null; } base.Dispose(d); }

        // Windows no deja ventanas más grandes que el escritorio: justo al cambiar el móvil la resolución, se quedaría corta
        protected override void WndProc(ref Message m) { base.WndProc(ref m); if (m.Msg == 0x24) { Marshal.WriteInt32(m.LParam, 32, 16000); Marshal.WriteInt32(m.LParam, 36, 16000); } }

        void Poner(Rectangle r) { Bounds = r; if (Size != r.Size) SetWindowPos(Handle, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 0x14); }   // WinForms también la recorta
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int hh, uint f);
        Rectangle Sitio()
        {
            if (Grande.Prueba != "") { var q = Grande.Prueba.Split('x'); return new Rectangle(-5000, 0, int.Parse(q[0]), int.Parse(q[1])); }
            return Screen.FromControl(P).Bounds;
        }
        // de pie (móvil en vertical) = la escena arriba; tumbado = a la izquierda
        bool DePie => H > W;
        void Medir()
        {
            Z = Math.Min(ClientSize.Width / (ClientSize.Width >= ClientSize.Height ? 960f : 540f), ClientSize.Height / (ClientSize.Width >= ClientSize.Height ? 540f : 960f)); W = (int)(ClientSize.Width / Z); H = (int)(ClientSize.Height / Z); sucio = true;
        }
        public void Volver() { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Show(); BringToFront(); Activate(); }

        // ---------- cada 50 ms: la escena; de vez en cuando, lo demás ----------
        void Vigilar()
        {
            if (++cada % 10 == 0)
            {
                var s = Sitio(); if (WindowState == FormWindowState.Normal && Bounds != s) { Poner(s); Medir(); }   // el móvil ha cambiado la resolución
                if (cada % 20 == 0 && !enVol) { vol = VolumenPc.Valor; mudo = VolumenPc.Mudo; }
                Bola();
                var f = string.Join("|", P.SkinNombre, DateTime.Now.ToString("HH:mm"), vol, mudo, Sonando, NoMolestar.Activo, App.Aj.Sonido, App.Aj.ClipActivo, Clips.Grabando, App.Aj.Epilepsia, App.Aj.GrandeBola, App.Botones.Count, App.Aj.OrdenBotones);
                if (f != firma) { firma = f; sucio = true; }
            }
            if (WindowState == FormWindowState.Minimized) return;
            if (sucio) Invalidate(); else if (cada % Math.Max(App.Aj.Epilepsia ? 2 : 1, Math.Min(4, (int)Math.Ceiling(tarda / 18))) == 0) Invalidate(Px(rEsc));
        }
        static string Sonando => Musica.SonandoLocal && Musica.Actual != null ? (string.IsNullOrEmpty(Musica.Actual.Artista) ? "" : Musica.Actual.Artista + " - ") + Musica.Actual.Titulo : "";
        Rectangle Px(RectangleF r) => Rectangle.FromLTRB((int)(r.X * Z) - 1, (int)(r.Y * Z) - 1, (int)Math.Ceiling(r.Right * Z) + 1, (int)Math.Ceiling(r.Bottom * Z) + 1);

        void Bola()
        {
            var fg = GetForegroundWindow(); GetWindowThreadProcessId(fg, out int pid);
            bool fuera = App.Aj.GrandeBola && Grande.Prueba == "" && (WindowState == FormWindowState.Minimized || fg != IntPtr.Zero && pid != Process.GetCurrentProcess().Id) && Sentado.Completa() == "";
            if (fuera && bola == null) { bola = new BotonVolver(this); bola.Show(); }
            else if (!fuera && bola != null && !bola.Cogida) { bola.Dispose(); bola = null; }
        }

        // ---------- qué hay en cada sitio ----------
        void Montar()
        {
            zonas.Clear(); float m = 12, y0 = 64;
            var tabs = new[] { ("botones", "BOTONES"), ("skins", "SKINS"), ("cosas", "CAMBIAR COSAS") };
            float ancho = DePie ? W - 2 * m : (float)Math.Round(Math.Min(400, W * .4)), escH = DePie ? 270 : H - y0 - m - 152;
            rEsc = new RectangleF(m, y0, ancho, escH); float y = rEsc.Bottom + 8;
            // hora, volumen y música
            rVol = new RectangleF(m + 60, y + 44, ancho - 120, 44);
            zonas.Add(new Zona { R = new RectangleF(m, y + 44, 52, 44), Txt = "−", Clase = "mando", Toca = () => Volumen(vol - 5) });
            zonas.Add(new Zona { R = new RectangleF(m + ancho - 52, y + 44, 52, 44), Txt = "+", Clase = "mando", Toca = () => Volumen(vol + 5) });
            float bw = (ancho - 24) / 4; int i = 0;
            foreach (var (ic, hacer) in new (string, Action)[] { (mudo ? "🔇" : "🔊", () => { Grande.Teclas(0xAD); mudo = !mudo; }), ("⏮", () => Media(-1)), (Musica.Sonando ? "⏸" : "⏯", () => Media(0)), ("⏭", () => Media(1)) })
            { var h = hacer; zonas.Add(new Zona { R = new RectangleF(m + i++ * (bw + 8), y + 96, bw, 48), Icono = ic, Clase = "mando", Si = ic == "🔇", Toca = h }); }
            // cabecera: pestañas y salir
            float gx = DePie ? m : rEsc.Right + 16, gw = W - m - gx, ty = DePie ? y + 154 : 10, th = DePie ? 48 : 42, sx = W - m - 52;
            zonas.Add(new Zona { R = new RectangleF(sx, 8, 52, 42), Txt = "✕", Clase = "mando", Toca = Grande.Cerrar });
            float tx = gx, tw = ((DePie ? W - m : sx - 10) - gx - 16) / 3;
            foreach (var (k, n) in tabs) { var kk = k; zonas.Add(new Zona { R = new RectangleF(tx, ty, tw, th), Txt = n, Clase = "pestana", Si = pestana == k, Toca = () => IrA(kk) }); tx += tw + 8; }
            // la cuadrícula
            float g0 = DePie ? ty + th + 10 : y0, pie = 54; rGrid = new RectangleF(gx, g0, gw, H - m - pie - g0);
            int cols = Math.Max(2, (int)Math.Round(gw / 178)), filas = Math.Max(2, (int)Math.Round(rGrid.Height / 100)), n0 = cols * filas; var todo = new List<Zona>(); string titulo = "";
            if (pestana == "skins")
            {
                var ps = P.PaginasSkins().GroupBy(x => x.Grupo).SelectMany(g => { var l = g.SelectMany(x => x.Items).ToList(); return Enumerable.Range(0, (l.Count + n0 - 1) / n0).Select(q => (g.Key, l.Skip(q * n0).Take(n0).ToList())); }).ToList();
                pags = Math.Max(1, ps.Count); pag = Math.Max(0, Math.Min(pag, pags - 1));
                if (ps.Count > 0) { titulo = ps[pag].Key; foreach (var (n, o) in ps[pag].Item2) { var nn = n; todo.Add(new Zona { Txt = n, Sub = o, De = App.Skins[n], Foto = FotoDe(n), Clase = "skin", Si = n == P.SkinNombre, Toca = () => PonerSkin(nn) }); } }
            }
            else
            {
                var l = pestana == "cosas" ? Cosas() : P.BotonesEnOrden().Select(b => new Zona { Txt = b.Nombre, Clase = "boton", Toca = () => P.Seguro(() => { Grande.Ultima = "boton " + b.Nombre; if (Grande.Prueba != "" && !b.Abrir.StartsWith("c00lgui:")) return; Usos.Contar(b); P.Lanzar(b); }) }).ToList();
                pags = Math.Max(1, (l.Count + n0 - 1) / n0); pag = Math.Max(0, Math.Min(pag, pags - 1)); todo = l.Skip(pag * n0).Take(n0).ToList();
            }
            float cw = (gw - (cols - 1) * 10) / cols, ch = (rGrid.Height - (filas - 1) * 10) / filas;
            for (int k = 0; k < todo.Count; k++) { todo[k].R = new RectangleF(gx + k % cols * (cw + 10), g0 + k / cols * (ch + 10), cw, ch); zonas.Add(todo[k]); }
            float py = H - m - 44, pw = Math.Min(170, gw * .3f);
            if (pags > 1) { zonas.Add(new Zona { R = new RectangleF(gx, py, pw, 44), Txt = "◀", Clase = "mando", Toca = () => Pasar(-1) }); zonas.Add(new Zona { R = new RectangleF(W - m - pw, py, pw, 44), Txt = "▶", Clase = "mando", Toca = () => Pasar(1) }); }
            pie_ = new RectangleF(gx + pw, py, gw - 2 * pw, 44); pieTxt = (titulo == "" ? "" : titulo + "  ") + (pags > 1 ? $"{pag + 1} / {pags}" : ""); yHora = y;
        }
        RectangleF pie_; string pieTxt = ""; float yHora;

        /// CAMBIAR COSAS: una línea por botón. Encendido/apagado se ve en el color
        List<Zona> Cosas()
        {
            var a = App.Aj; Zona Q(string ic, string n, bool? si, Action h) => new Zona { Icono = ic, Txt = n, Sub = si == null ? "" : si.Value ? "ENCENDIDO" : "APAGADO", Si = si == true, Clase = "boton", Toca = () => { h(); a.Guardar(); } };
            return new List<Zona>
            {
                Q("🌙", "No molestar", NoMolestar.Activo, () => { if (NoMolestar.Activo) NoMolestar.Quitar(); else NoMolestar.Poner(0); }),
                Q("🔔", "Sonido de los personajes", a.Sonido, () => { a.Sonido = !a.Sonido; if (!a.Sonido) Sonidos.Callar(); }),
                Q("🎲", "Skin al azar", null, () => { var l = App.OrdenSkins.Where(n => n != P.SkinNombre && !App.Archivadas.Contains(n)).ToList(); if (l.Count > 0) PonerSkin(l[App.Rnd.Next(l.Count)]); }),
                Q("🎬", "Clips", a.ClipActivo, () => Clips.Activar(!a.ClipActivo)),
                Q("✂", "¡Clipéalo!", null, () => _ = Clips.Guardar()),
                Q("🔀", "Cambiar de ventana", null, () => Grande.Teclas(0x5B, 0x09)),
                Q("🖥", "Ver el escritorio", null, () => Grande.Teclas(0x5B, 0x44)),
                Q("⌨", "Teclado en pantalla", null, () => Grande.Abre("osk.exe")),
                Q("📷", "Captura", null, () => Grande.Abre("ms-screenclip:")),
                Q("🛡", "Modo seguro (epilepsia)", a.Epilepsia, () => a.Epilepsia = !a.Epilepsia),
                Q("⚪", "Bolita para volver", a.GrandeBola, () => a.GrandeBola = !a.GrandeBola),
                Q("⚙", "Todos los ajustes", null, () => VentanaAjustes.Mostrar()),
            };
        }
        public void IrA(string p) { pestana = p; pag = 0; if (p == "skins") { int n = 0; Montar(); for (; n < pags; n++) { pag = n; Montar(); if (zonas.Any(z => z.Clase == "skin" && z.Si)) break; } if (n == pags) pag = 0; } sucio = true; Invalidate(); }
        void Pasar(int d) { pag = (pag + d + pags) % pags; sucio = true; Invalidate(); }
        void Volumen(int v) { if (vol < 0) return; vol = Math.Max(0, Math.Min(100, v)); VolumenPc.Valor = vol; mudo = false; sucio = true; Invalidate(); }
        // tu música de c00lgui si la hay; si no, las teclas de siempre (Spotify, YouTube...)
        static void Media(int d) { if (Musica.Actual != null && Musica.SonandoLocal || Musica.Actual != null && !Musica.Sonando && d == 0) { if (d == 0) Musica.PlayPausa(); else if (d > 0) Musica.Siguiente(false); else Musica.Anterior(); } else Grande.Teclas((byte)(d == 0 ? 0xB3 : d > 0 ? 0xB0 : 0xB1)); }
        void PonerSkin(string n)
        {
            if (P.Ocupado) { P.Decir("Espera un segundo y vuelve a tocar."); return; }
            bool i = App.Aj.Intros; App.Aj.Intros = false;   // la intro saldría detrás, donde no se ve
            try { P.AplicarSkin(n); } finally { App.Aj.Intros = i; }
            sucio = true; Invalidate();
        }
        // el dibujo de estas skins no es su actor (es un hueco transparente donde se toca)
        static readonly Dictionary<string, string> foto = new Dictionary<string, string> { ["Tetra"] = @"skins\tetra\tetra.png", ["Kasane Teto"] = @"skins\teto\teto.png", ["Todd Howard"] = @"skins\todd\cabeza.png", ["Triple Baka"] = @"skins\triplebaka\trio.png", ["Pursuer"] = @"skins\pursuer\retrato.png" };
        internal static void OlvidaFoto(string n) { if (n != null) fotos.Remove(n); }
        internal static Image FotoDe(string n)
        {
            if (fotos.TryGetValue(n, out var f)) return f; var k = App.Skins[n]; Image r = null;
            try
            {
                var a = D.Arr(k["Actores"]); var ruta = foto.TryGetValue(n, out var otra) ? otra : a.Length > 0 ? D.Str(D.Get(D.Dic(a[0]), "Gif")) : k.S("Gif");
                using (var im = G.Img(ruta)) if (im != null) { float s = Math.Min(200f / im.Width, 200f / im.Height); var b = new Bitmap(Math.Max(1, (int)(im.Width * s)), Math.Max(1, (int)(im.Height * s))); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(im, 0, 0, b.Width, b.Height); } r = b; }
            }
            catch (Exception ex) { App.Log("grande foto " + n, ex); }
            return fotos[n] = r;
        }

        // ---------- pintar ----------
        protected override void OnPaint(PaintEventArgs e)
        {
            try
            {
                if (sucio || fondo == null || fondo.Size != ClientSize) Fondo();
                e.Graphics.DrawImage(fondo, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
                if (e.ClipRectangle.IntersectsWith(Px(rEsc))) { var r = Stopwatch.StartNew(); Escena(e.Graphics); tarda = tarda * .8 + r.Elapsed.TotalMilliseconds * .2; }
            }
            catch (Exception ex) { App.Log("grande pintar", ex); }
        }
        double tarda;   // lo que cuesta pintar la escena: las skins muy dibujadas van a menos cuadros, para no comerse el procesador
        void Fondo()
        {
            sucio = false; Montar(); if (fondo == null || fondo.Size != ClientSize) { fondo?.Dispose(); fondo = new Bitmap(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb); }
            using (var g = Graphics.FromImage(fondo))
            {
                g.Clear(Tema.F); g.ScaleTransform(Z, Z); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                Tema.Marco(g, W, H, 58); string nom = P.Sk.Titulo != "" ? P.Sk.Titulo : P.SkinNombre.ToUpper(); var (ft, ty) = Tema.FuenteNombre(g, nom, (DePie ? W - 90 : rEsc.Width) - 20);
                if (Tema.ConMarco) { float x0 = DePie ? W / 2 : rEsc.Right; int px = (int)(x0 * Z), ph = (int)(56 * Z); using (var tira = fondo.Clone(new Rectangle(px, 0, 1, ph), fondo.PixelFormat)) { var gs = g.Save(); g.ResetTransform(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(tira, new Rectangle(px, 0, fondo.Width - px, ph), 0, 0, 1, ph, GraphicsUnit.Pixel); g.Restore(gs); } }   // sin los dibujos de la cabecera: asomarían tras las pestañas
                 var ac = Tema.TC(255);
                using (var so = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(ac)) { g.DrawString(nom, ft, Tema.PincelSombra(so), 16, ty + 8); g.DrawString(nom, ft, Tema.PincelNombre(br), 14, ty + 6); }
                using (var pen = new Pen(Tema.TC(90), 1)) g.DrawLine(pen, 0, 58, W, 58);
                // hora, y lo que suena
                using (var fh = G.FntP("Segoe UI", 20, FontStyle.Bold)) using (var fd = G.FntP("Segoe UI", 10)) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(DateTime.Now.ToString("HH:mm"), fh, Brushes.White, rEsc.X - 4, yHora);
                    var s = Sonando != "" ? "♪ " + Sonando : DateTime.Now.ToString("dddd d 'de' MMMM", new System.Globalization.CultureInfo("es-ES"));
                    g.DrawString(s, fd, Brushes.White, new RectangleF(rEsc.X + 96, yHora, rEsc.Width - 96, 40), sf);
                }
                if (Tema.ConMarco) using (var b = new SolidBrush(Color.FromArgb(120, Tema.F))) using (var p = G.RutaRedonda(rVol.X, rVol.Y, rVol.Width, rVol.Height, 16)) g.FillPath(b, p);
                float q = vol < 0 ? 0 : vol / 100f; using (var b = new SolidBrush(Tema.Subir(Tema.F, 60))) Mando.Redondo(g, b, rVol.X + 10, rVol.Y + 10, rVol.Width - 20, 24);
                if (q > 0) using (var b = new SolidBrush(mudo ? Color.Gray : ac)) Mando.Redondo(g, b, rVol.X + 10, rVol.Y + 10, Math.Max(24, (rVol.Width - 20) * q), 24);
                using (var f = G.FntP("Segoe UI", 10, FontStyle.Bold)) using (var sf = Centro()) { var r = rVol; r.Offset(1, 1); var tx = vol < 0 ? "sin altavoces" : mudo ? "sin sonido" : vol + " %"; g.DrawString(tx, f, Brushes.Black, r, sf); g.DrawString(tx, f, Brushes.White, rVol, sf); }
                foreach (var z in zonas) Pinta(g, z, false);
                using (var f = G.FntP("Segoe UI", 12, FontStyle.Bold)) using (var sf = Centro()) g.DrawString(pieTxt, f, Brushes.White, pie_, sf);
            }
        }
        static StringFormat Centro() => new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        static Color Lee(Color f) => f.R * .299 + f.G * .587 + f.B * .114 > 140 ? Color.Black : Color.White;
        void Pinta(Graphics g, Zona z, bool apretada)
        {
            var ac = Tema.TC(255); var r = z.R; Color f, b = ac, t;
            if (z.Clase == "skin") { f = D.EsCol(z.De["Barra1"]) ? z.De.Col("Barra1") : z.De.Fondo; f = Color.FromArgb(255, f); b = z.Si ? Color.White : Color.FromArgb(255, z.De.Borde); }
            else f = z.Si ? ac : Tema.Subir(Tema.F, z.Clase == "boton" ? 22 : 12);
            if (apretada) f = z.Clase == "skin" ? Tema.Subir(f, 50) : z.Si ? Tema.TC(200) : Tema.TC(110);
            t = z.Si && z.Clase != "skin" ? Tema.Txt : Lee(f); float gr = z.Clase == "skin" && z.Si ? 4 : 2;
            using (var p = G.RutaRedonda(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2, 18))
            {
                using (var br = new SolidBrush(f)) g.FillPath(br, p);
                if (z.Foto != null)
                {
                    float s = Math.Min((r.Width * .42f) / z.Foto.Width, (r.Height - 10) / z.Foto.Height), w = z.Foto.Width * s, h = z.Foto.Height * s; var gs = g.Save(); g.SetClip(p, CombineMode.Intersect);
                    g.DrawImage(z.Foto, r.X + 5 + (r.Width * .42f - w) / 2, r.Bottom - 5 - h, w, h); g.Restore(gs);
                }
                using (var pen = new Pen(b, gr)) g.DrawPath(pen, p);
            }
            using (var bt = new SolidBrush(t)) using (var sf = Centro())
            {
                var c = z.Foto != null ? new RectangleF(r.X + r.Width * .44f, r.Y, r.Width * .54f, r.Height) : RectangleF.Inflate(r, -6, 0);
                if (z.Icono != "") using (var fi = G.FntP("Segoe UI Emoji", z.Txt == "" ? 17 : 19))
                    { g.DrawString(z.Icono, fi, bt, z.Txt == "" ? r : new RectangleF(r.X, r.Y + 6, r.Width, r.Height * .42f), sf); if (z.Txt == "") return; c = new RectangleF(c.X, r.Y + r.Height * .44f, c.Width, r.Height * (z.Sub == "" ? .5f : .34f)); }
                double tam = z.Clase == "pestana" ? 11 : z.Clase == "mando" ? 16 : z.Clase == "boton" && z.Icono == "" ? 14 : 11.5;
                for (; ; tam -= .5) using (var ft = G.FntP("Segoe UI", tam, FontStyle.Bold))
                    {
                        // que quepa sin partir palabras
                        if (tam > 7.5 && (z.Txt.Split(' ').Max(x => g.MeasureString(x, ft).Width) > c.Width || g.MeasureString(z.Txt, ft, (int)c.Width).Height > c.Height + 2)) continue;
                        g.DrawString(z.Txt, ft, bt, z.Clase == "skin" && z.Sub != "" ? new RectangleF(c.X, c.Y, c.Width, c.Height * .72f) : c, sf); break;
                    }
                if (z.Sub != "") using (var fs = G.FntP("Segoe UI", 8)) g.DrawString(z.Sub, fs, bt, z.Clase == "skin" ? new RectangleF(c.X, r.Bottom - 32, c.Width, 26) : new RectangleF(c.X, r.Bottom - 22, c.Width, 16), sf);
            }
        }

        // la escena del panel, en grande. Estos tres estilos pintan sin escala (ResetTransform): se pintan a su tamaño y se estira
        static readonly HashSet<string> SinEscala = new HashSet<string> { "punk", "oeste", "knight" };
        Bitmap tmp; RectangleF fuente; float ze = 1; PointF origen;
        void Escena(Graphics g)
        {
            var k = P.Sk; int pw = k.Ancho, ph = k.Alto; var gs = g.Save(); g.ScaleTransform(Z, Z);
            try
            {
                using (var p = G.RutaRedonda(rEsc.X, rEsc.Y, rEsc.Width, rEsc.Height, 18))
                {
                    g.SetClip(p); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    using (var b = new SolidBrush(k.Fondo)) g.FillRectangle(b, rEsc);
                    var txt = P.Status?.Text ?? "";
                    if (pw < 500 || k.Estilo == "hacker" || P.Ocupado) { SinEscena(g, k, txt); fuente = RectangleF.Empty; }
                    else
                    {
                        fuente = new RectangleF(405, 54, pw - 408, ph - 57); ze = Math.Min(rEsc.Width / fuente.Width, rEsc.Height / fuente.Height); origen = new PointF(rEsc.X + (rEsc.Width - fuente.Width * ze) / 2, rEsc.Y + (rEsc.Height - fuente.Height * ze) / 2);
                        var g2 = g.Save();
                        if (SinEscala.Contains(k.Estilo))
                        {
                            var tam = P.ClientSize; if (tmp == null || tmp.Size != tam) { tmp?.Dispose(); tmp = new Bitmap(tam.Width, tam.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); }
                            using (var gt = Graphics.FromImage(tmp)) { gt.Clear(k.Fondo); gt.ScaleTransform(App.K, App.K); P.Es.PintarEscena(gt, pw, ph); }
                            g.DrawImage(tmp, new RectangleF(origen.X, origen.Y, fuente.Width * ze, fuente.Height * ze), new RectangleF(fuente.X * App.K, fuente.Y * App.K, fuente.Width * App.K, fuente.Height * App.K), GraphicsUnit.Pixel);
                        }
                        g.TranslateTransform(origen.X, origen.Y); g.ScaleTransform(ze, ze); g.TranslateTransform(-fuente.X, -fuente.Y); g.SetClip(fuente, CombineMode.Intersect);
                        if (!SinEscala.Contains(k.Estilo)) P.Es.PintarEscena(g, pw, ph);
                        if (P.Pb != null && P.Pb.Visible && P.Pb.Image != null)
                        {
                            var r = new RectangleF(P.Pb.Left / App.K, P.Pb.Top / App.K, P.Pb.Width / App.K, P.Pb.Height / App.K); var im = P.Pb.Image; float s = Math.Min(r.Width / im.Width, r.Height / im.Height);
                            if (P.Pb.BackColor.A > 0) using (var b = new SolidBrush(P.Pb.BackColor)) g.FillRectangle(b, r);
                            g.DrawImage(im, r.X + (r.Width - im.Width * s) / 2, r.Y + (r.Height - im.Height * s) / 2, im.Width * s, im.Height * s);
                        }
                        var bu = k.Burbuja;
                        if (txt != "" && !bu.IsEmpty && P.Caja != null && P.Caja.Visible)
                        {
                            if (P.Caja.BackColor.A > 0) using (var b = new SolidBrush(P.Caja.BackColor)) { g.FillRectangle(b, bu); g.DrawRectangle(Pens.Black, bu); }
                            Frase(g, txt, k.BurFuente, bu, P.Status.ForeColor);
                        }
                        g.Restore(g2);
                    }
                    g.ResetClip(); using (var pen = new Pen(Tema.TC(255), 2)) g.DrawPath(pen, p);
                }
            }
            finally { g.Restore(gs); }
        }
        // sin dibujo (la skin c00lgui) o a medio cambiar: el nombre y lo que dice
        void SinEscena(Graphics g, Skin k, string txt)
        {
            using (var f = new Font(G.Familia(k.FuenteTitulo), 52, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Tema.TC(255))) using (var s = new SolidBrush(Tema.TC(80))) using (var sf = Centro())
            { var r = new RectangleF(rEsc.X, rEsc.Y + 10, rEsc.Width, rEsc.Height * .5f); var r2 = r; r2.Offset(3, 4); sf.FormatFlags = StringFormatFlags.NoWrap; g.DrawString(k.Titulo, f, s, r2, sf); g.DrawString(k.Titulo, f, b, r, sf); }
            Frase(g, txt, pwFuente(k), new RectangleF(rEsc.X + 16, rEsc.Y + rEsc.Height * .52f, rEsc.Width - 32, rEsc.Height * .44f), Tema.TC(255), 13);
        }
        static string pwFuente(Skin k) => k.Tiene("BurFuente") ? k.BurFuente : "Consolas";
        static void Frase(Graphics g, string t, string fuente, RectangleF r, Color c, double tam = 9)
        {
            for (; ; tam -= .5) using (var f = G.FntP(fuente, tam, FontStyle.Bold)) { if (tam > 5.5 && g.MeasureString(t, f, (int)r.Width).Height > r.Height) continue; using (var b = new SolidBrush(c)) g.DrawString(t, f, b, r); return; }
        }

        // ---------- el dedo (o el ratón) ----------
        PointF B(MouseEventArgs e) => new PointF(e.X / Z, e.Y / Z);
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); if (e.Button != MouseButtons.Left) return; var p = B(e); abajo = p; enVol = vol >= 0 && rVol.Contains(p); if (enVol) { DeBarra(p); return; }
            apretada = zonas.FirstOrDefault(z => z.R.Contains(p)); if (apretada != null) using (var g = Graphics.FromImage(fondo)) { g.ScaleTransform(Z, Z); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.SmoothingMode = SmoothingMode.AntiAlias; Pinta(g, apretada, true); Invalidate(Px(apretada.R)); }
        }
        void DeBarra(PointF p) { int v = (int)Math.Round((p.X - rVol.X - 10) / (rVol.Width - 20) * 50) * 2; v = Math.Max(0, Math.Min(100, v)); if (v != vol) Volumen(v); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); var p = B(e); if (enVol) DeBarra(p); Cursor = rVol.Contains(p) || zonas.Any(z => z.R.Contains(p)) ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); if (abajo == null || e.Button != MouseButtons.Left) return; var a = abajo.Value; var p = B(e); var z = apretada; bool v = enVol; abajo = null; apretada = null; enVol = false; sucio = true; Invalidate(); if (v) return;
            float dx = p.X - a.X, dy = p.Y - a.Y;
            if (Math.Abs(dx) > 60 && Math.Abs(dx) > Math.Abs(dy) * 1.5 && rGrid.Contains(a)) { Pasar(dx < 0 ? 1 : -1); return; }
            if (Math.Abs(dx) > 18 || Math.Abs(dy) > 18) return;   // se ha arrepentido
            if (z != null) { try { z.Toca?.Invoke(); } catch (Exception ex) { App.Log("grande " + z.Txt, ex); } return; }
            if (rEsc.Contains(p) && !fuente.IsEmpty) P.TocarEscena(new PointF((p.X - origen.X) / ze + fuente.X, (p.Y - origen.Y) / ze + fuente.Y));
        }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); if (rVol.Contains(B(e))) Volumen(vol + Math.Sign(e.Delta) * 2); else Pasar(e.Delta < 0 ? 1 : -1); }
        /// para las pruebas: dónde está cada cosa (en píxeles)
        public List<(string que, Rectangle r)> Mapa() { if (fondo == null || sucio) Fondo(); return zonas.Select(z => (z.Txt != "" ? z.Txt : z.Icono, Px(z.R))).Concat(new[] { ("volumen", Px(rVol)), ("escena", Px(rEsc)) }).ToList(); }
        public int Paginas => pags; public int Pagina => pag;

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    }

    /// la bolita para volver a la pantalla completa mientras miras otra ventana. Se puede mover con el dedo
    public class BotonVolver : Form
    {
        static Point? sitio; Point p0, f0; bool mueve; readonly VentanaGrande v; public bool Cogida { get; private set; }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x8; return cp; } }
        public BotonVolver(VentanaGrande v)
        {
            this.v = v; var s = Screen.FromControl(v).WorkingArea; int d = Math.Max(56, Math.Min(s.Width, s.Height) / 14);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; ClientSize = new Size(d, d); BackColor = Tema.F; Opacity = .75; G.DobleBuffer(this); Cursor = Cursors.Hand;
            using (var g = new GraphicsPath()) { g.AddEllipse(0, 0, d, d); Region = new Region(g); }
            var p = sitio ?? new Point(s.Right - d - 8, s.Top + s.Height / 3); Location = new Point(Math.Max(s.Left, Math.Min(p.X, s.Right - d)), Math.Max(s.Top, Math.Min(p.Y, s.Bottom - d)));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; float d = Width; using (var p = new Pen(Tema.TC(255), d / 12)) g.DrawEllipse(p, d / 20, d / 20, d * .9f, d * .9f);
            using (var b = new SolidBrush(Tema.TC(255))) for (int i = 0; i < 4; i++) g.FillRectangle(b, d * (.29f + i % 2 * .23f), d * (.29f + i / 2 * .23f), d * .19f, d * .19f);
        }
        protected override void OnMouseDown(MouseEventArgs e) { Cogida = true; mueve = false; p0 = Cursor.Position; f0 = Location; }
        protected override void OnMouseMove(MouseEventArgs e) { if (!Cogida) return; var c = Cursor.Position; if (Math.Abs(c.X - p0.X) + Math.Abs(c.Y - p0.Y) > 12) mueve = true; if (mueve) { Location = new Point(f0.X + c.X - p0.X, f0.Y + c.Y - p0.Y); sitio = Location; } }
        protected override void OnMouseUp(MouseEventArgs e) { Cogida = false; if (!mueve) v.Volver(); }
    }
}
