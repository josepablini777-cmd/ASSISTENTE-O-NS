// =====================================================================
//  FONDO ANIMADO DETRÁS DE LOS ICONOS (como Wallpaper Engine). La ventana de la herramienta está en Fondo.cs.
//
//  Cómo se pone una ventana detrás de los iconos del escritorio (no está documentado por Microsoft; lo hacen
//  Wallpaper Engine, Lively, mpv-wallpaper...):
//   1. Se le manda a Progman (la ventana del escritorio) el mensaje 0x052C con (0xD, 1): Explorer separa
//      los iconos (SHELLDLL_DefView) del dibujo del fondo (un WorkerW).
//   2a. Windows 11 24H2 y después ("escritorio elevado"): DefView y WorkerW son HIJOS de Progman. Nuestra ventana
//       va como hija de Progman, con WS_EX_LAYERED (si no, Windows no la pinta) y justo DEBAJO de DefView
//       (orden: iconos, nosotros, WorkerW). Para que Windows deje hacer hijas "layered" hace falta app.manifest.
//   2b. Antes (Windows 10, 11 23H2): DefView está dentro de un WorkerW de arriba; el SIGUIENTE WorkerW es el
//       fondo. Nuestra ventana va como hija de ese WorkerW.
//   3. Si Explorer se reinicia, todo eso desaparece: cada 2 s se mira y se vuelve a enganchar.
//  Al quitarlo se destruye nuestra ventana y se le pide al escritorio que se repinte: vuelve el fondo de Windows.
//  NUNCA se manda (0xD, 0): en 24H2 eso deshace la separación y rompe otros fondos animados que haya puestos.
//
//  Pruebas: con EXE_FONDO_PRUEBA la ventana se engancha igual, pero pequeña y FUERA de la pantalla (no se ve).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Exe
{
    // ---------------- un GIF (o una imagen) listo para pintar ----------------
    public class Animacion : IDisposable
    {
        public string Ruta;
        public int W, H, Cuadros;
        public int[] Ms;                 // cuánto dura cada cuadro
        public long Bytes;               // memoria de los cuadros guardados
        public bool EnVivo;              // demasiado grande para guardar todos los cuadros: se sacan del GIF al vuelo
        public bool Liberada { get; private set; }
        readonly List<Bitmap> cache = new List<Bitmap>();
        Image gif; MemoryStream datos; int actualVivo = -1;
        const long Tope = 350L << 20;    // como mucho ~350 MB de cuadros en memoria

        public static readonly string[] Validas = { ".gif", ".png", ".jpg", ".jpeg", ".jfif", ".bmp", ".tif", ".tiff" };

        public static Animacion Cargar(string ruta)
        {
            var a = new Animacion { Ruta = ruta };
            a.datos = new MemoryStream(File.ReadAllBytes(ruta));   // en memoria: el archivo no se queda bloqueado
            a.gif = Image.FromStream(a.datos);
            a.W = a.gif.Width; a.H = a.gif.Height;
            int n = 1;
            try { if (a.gif.FrameDimensionsList.Contains(FrameDimension.Time.Guid)) n = Math.Max(1, a.gif.GetFrameCount(FrameDimension.Time)); } catch { }
            a.Cuadros = n;
            a.Ms = new int[n];
            int[] cent = null;
            try
            {
                var pi = a.gif.GetPropertyItem(0x5100);   // tiempos del GIF, en centésimas, 4 bytes por cuadro
                cent = new int[n];
                for (int i = 0; i < n && i * 4 + 3 < pi.Value.Length; i++) cent[i] = BitConverter.ToInt32(pi.Value, i * 4);
            }
            catch { }
            // como los navegadores: 0 o 1 centésima = 10 centésimas (si no, hay GIF que irían a toda pastilla)
            for (int i = 0; i < n; i++) { int c = cent != null ? cent[i] : 10; a.Ms[i] = (c <= 1 ? 10 : c) * 10; }
            long porCuadro = (long)a.W * a.H * 4;
            a.EnVivo = n > 1 && porCuadro * n > Tope;
            if (!a.EnVivo)
            {
                for (int i = 0; i < n; i++) { a.Seleccionar(i); a.cache.Add(a.Copia()); }
                a.Bytes = porCuadro * n;
                a.gif.Dispose(); a.gif = null; a.datos.Dispose(); a.datos = null;   // ya no hacen falta
            }
            else a.Bytes = porCuadro;
            return a;
        }
        void Seleccionar(int i) { if (Cuadros > 1) gif.SelectActiveFrame(FrameDimension.Time, i); }
        // copia en 32bppPArgb: el formato que GDI+ pinta más rápido
        Bitmap Copia()
        {
            var b = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(gif, 0, 0, W, H); }
            return b;
        }
        Bitmap vivo;
        public Image Cuadro(int i)
        {
            i = Math.Max(0, Math.Min(Cuadros - 1, i));
            if (!EnVivo) return cache[i];
            if (i != actualVivo) { Seleccionar(i); vivo?.Dispose(); vivo = Copia(); actualVivo = i; }
            return vivo;
        }
        public double Segundos => Ms.Sum() / 1000.0;
        public void Dispose()
        {
            Liberada = true;
            foreach (var b in cache) b.Dispose();
            cache.Clear(); vivo?.Dispose(); vivo = null;
            gif?.Dispose(); gif = null; datos?.Dispose(); datos = null;
        }

        /// dónde va la imagen dentro de un hueco, según el ajuste: cubrir / ajustar / estirar / centrar
        public static (RectangleF dst, RectangleF src) Encajar(int w, int h, RectangleF hueco, string modo)
        {
            var src = new RectangleF(0, 0, w, h);
            switch (modo)
            {
                case "estirar": return (hueco, src);
                case "centrar": return (new RectangleF(hueco.X + (hueco.Width - w) / 2f, hueco.Y + (hueco.Height - h) / 2f, w, h), src);
                case "ajustar":
                {
                    float k = Math.Min(hueco.Width / w, hueco.Height / h);
                    float ww = w * k, hh = h * k;
                    return (new RectangleF(hueco.X + (hueco.Width - ww) / 2f, hueco.Y + (hueco.Height - hh) / 2f, ww, hh), src);
                }
                default:   // cubrir: llena el hueco y recorta lo que sobra (por el centro)
                {
                    float k = Math.Max(hueco.Width / w, hueco.Height / h);
                    float sw = hueco.Width / k, sh = hueco.Height / k;
                    return (hueco, new RectangleF((w - sw) / 2f, (h - sh) / 2f, sw, sh));
                }
            }
        }

        /// pinta el cuadro i en el hueco (fondo negro alrededor)
        public void Pintar(Graphics g, int i, RectangleF hueco, string modo)
        {
            if (Liberada || Cuadros == 0) return;
            var (dst, src) = Encajar(W, H, hueco, modo);
            // primero negro (las partes transparentes del GIF se ven negras, no basura) y encima el cuadro
            g.CompositingMode = CompositingMode.SourceCopy;
            using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, hueco);
            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            // GIF pequeño ampliado mucho (pixel art): sin suavizar; si no, suavizado rápido
            bool pixel = Math.Min(dst.Width / Math.Max(1f, src.Width), dst.Height / Math.Max(1f, src.Height)) >= 3f;
            g.InterpolationMode = pixel ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
            g.DrawImage(Cuadro(i), dst, src, GraphicsUnit.Pixel);
        }
    }

    // ---------------- la ventana pegada al escritorio ----------------
    public static class Escritorio
    {
        // ===== Win32 =====
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string nombre);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr padre, IntPtr despues, string cls, string nombre);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr res);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr despues, int x, int y, int w, int hh, uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint color, byte alfa, uint flags);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern int MapWindowPoints(IntPtr de, IntPtr a, ref POINT p, int n);
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr rgn, uint flags);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int tam);
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;
        const uint GW_HWNDNEXT = 2, GW_CHILD = 5;

        static string Clase(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
        static string Titulo(IntPtr h) { var s = new StringBuilder(128); GetWindowText(h, s, 128); return s.ToString(); }

        // ===== la ventana hija (un Control sin padre de WinForms: su padre de verdad es Progman o el WorkerW) =====
        class Lienzo : Control
        {
            public IntPtr PadreReal; public bool Capa;
            public Lienzo()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = Color.Black;
            }
            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.Parent = PadreReal;
                    cp.Style = 0x40000000 | 0x10000000 | 0x04000000 | 0x02000000;   // WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS | WS_CLIPCHILDREN
                    cp.ExStyle = 0x08000000 | 0x00000080 | (Capa ? 0x00080000 : 0);  // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED
                    return cp;
                }
            }
            protected override void OnHandleCreated(EventArgs e)
            {
                // una ventana "layered" no se ve hasta que se le dice cómo: opaca del todo (alfa 255)
                if (Capa) SetLayeredWindowAttributes(Handle, 0, 255, 0x2 /*LWA_ALPHA*/);
                base.OnHandleCreated(e);
            }
            protected override void OnPaint(PaintEventArgs e) { try { Escritorio.PintarEn(e.Graphics, this); } catch (Exception ex) { App.Log("fondo pintar", ex); } }
            protected override void WndProc(ref Message m)
            {
                const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3, WM_NCHITTEST = 0x84, HTTRANSPARENT = -1;
                if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
                if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }   // los clics van al escritorio
                base.WndProc(ref m);
            }
        }

        // ===== estado =====
        static Lienzo lz;
        static IntPtr progman, defview, padre;
        public static bool Elevado { get; private set; }       // escritorio de Windows 11 24H2+
        public static Animacion Anim { get; private set; }
        static int cuadro; static double acumulado; static readonly Stopwatch reloj = new Stopwatch();
        static Timer tAnim, tVigilar;
        static bool pausado;
        public static string MotivoPausa = "";
        public static string Error = "";                       // por qué no se ha podido poner (para la ventana)
        public static bool Activo => lz != null && !lz.IsDisposed;
        public static bool Pausado => pausado;
        public static IntPtr Ventana => Activo ? lz.Handle : IntPtr.Zero;
        public static IntPtr Padre => padre;
        public static IntPtr Iconos => defview;
        public static event Action Cambio;
        static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_FONDO_PRUEBA"));
        public static double MsPintar;                         // cuánto tardó el último cuadro en pintarse (para medir)

        /// pone el GIF o la imagen de fondo. Devuelve false si no se puede (Error dice por qué).
        public static bool Poner(string ruta, Animacion yaCargada = null)
        {
            Error = "";
            try
            {
                if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta)) { Error = "No encuentro el archivo."; return false; }
                if (!Animacion.Validas.Contains(Path.GetExtension(ruta).ToLowerInvariant())) { Error = "Ese formato no vale: usa GIF, PNG o JPG."; return false; }
                Animacion nueva;
                if (Anim != null && string.Equals(Anim.Ruta, ruta, StringComparison.OrdinalIgnoreCase)) nueva = Anim;
                else if (yaCargada != null && !yaCargada.Liberada && string.Equals(yaCargada.Ruta, ruta, StringComparison.OrdinalIgnoreCase)) nueva = yaCargada;   // la de la vista previa: no se carga dos veces
                else
                {
                    try { nueva = Animacion.Cargar(ruta); }
                    catch (Exception ex) { App.Log("fondo cargar", ex); Error = "No he podido abrir ese archivo (¿está roto?)."; return false; }
                }
                if (!Activo && !Enganchar()) { if (nueva != Anim && nueva != yaCargada) nueva.Dispose(); return false; }
                if (nueva != Anim) { var vieja = Anim; Anim = nueva; vieja?.Dispose(); }
                cuadro = 0; acumulado = 0; reloj.Restart();
                if (tAnim == null) { tAnim = new Timer { Interval = 15 }; tAnim.Tick += (s, e) => Avanzar(); }
                if (tVigilar == null) { tVigilar = new Timer { Interval = 1000 }; tVigilar.Tick += (s, e) => { try { Vigilar(); } catch (Exception ex) { App.Log("fondo vigilar", ex); } }; }
                tVigilar.Start();
                pausado = false; MotivoPausa = "";
                if (Anim.Cuadros > 1) tAnim.Start(); else tAnim.Stop();
                lz.Invalidate();
                App.Aj.FonArchivo = ruta; App.Aj.FonActivo = true; App.Aj.Guardar();
                Avisar();
                return true;
            }
            catch (Exception ex) { App.Log("fondo poner", ex); Error = "Algo ha fallado al ponerlo."; return false; }
        }

        /// quita el fondo animado y vuelve el de Windows. olvidar = false al cerrar el programa (vuelve al abrirlo)
        public static void Quitar(bool olvidar = true)
        {
            tAnim?.Stop(); tVigilar?.Stop();
            Soltar();
            if (olvidar) { var a = Anim; Anim = null; if (a != null && !Fondo.EnPrevia(a)) a.Dispose(); App.Aj.FonActivo = false; App.Aj.Guardar(); }
            Avisar();
        }
        /// al cerrar el programa: se quita pero se recuerda para la próxima vez
        public static void CerrarTodo() { if (Activo) Quitar(false); if (Anim != null && !Fondo.EnPrevia(Anim)) Anim.Dispose(); Anim = null; }

        static void Soltar()
        {
            if (lz != null)
            {
                try { lz.Dispose(); } catch { }
                lz = null;
                // el escritorio se repinta: vuelve el fondo de Windows (o el de otro programa)
                if (IsWindow(padre)) RedrawWindow(padre, IntPtr.Zero, IntPtr.Zero, 0x1 | 0x4 | 0x80 | 0x100);   // INVALIDATE | ERASE | ALLCHILDREN | UPDATENOW
            }
        }

        static void Avisar() { try { Cambio?.Invoke(); } catch (Exception ex) { App.Log("fondo cambio", ex); } }

        // ===== enganchar al escritorio =====
        static bool Enganchar()
        {
            progman = FindWindow("Progman", null);
            if (progman == IntPtr.Zero) { Error = "No encuentro el escritorio de Windows (¿Explorer está cerrado?)."; return false; }
            // separa los iconos del fondo (si ya estaba hecho, no pasa nada)
            SendMessageTimeout(progman, 0x052C, (IntPtr)0xD, (IntPtr)1, 0 /*SMTO_NORMAL*/, 1000, out _);
            IntPtr worker = IntPtr.Zero;
            // Explorer tarda un poco: se mira hasta 1,5 s
            for (int i = 0; i < 15 && worker == IntPtr.Zero; i++)
            {
                if (i > 0) System.Threading.Thread.Sleep(100);
                defview = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defview != IntPtr.Zero) { Elevado = true; worker = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null); if (worker == IntPtr.Zero) worker = progman; }
                else { Elevado = false; worker = WorkerClasico(); }
            }
            if (worker == IntPtr.Zero) { Error = "Windows no me deja ponerme detrás de los iconos."; return false; }
            padre = Elevado ? progman : worker;
            lz = new Lienzo { PadreReal = padre, Capa = Elevado };
            lz.CreateControl();
            var h = lz.Handle;
            if (GetParent(h) != padre) { Error = "Windows no me deja ponerme detrás de los iconos."; Soltar(); return false; }
            Colocar();
            return true;
        }

        // Windows 10 / 11 23H2: el WorkerW de arriba que va justo después del que tiene los iconos
        static IntPtr WorkerClasico()
        {
            IntPtr res = IntPtr.Zero;
            EnumWindows((h, l) =>
            {
                var dv = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv == IntPtr.Zero) return true;
                defview = dv;
                var w = FindWindowEx(IntPtr.Zero, h, "WorkerW", null);
                // los WorkerW pequeños son de otras cosas de Explorer: el bueno ocupa la pantalla
                while (w != IntPtr.Zero && GetWindowRect(w, out var r) && (r.R - r.L) < Screen.PrimaryScreen.Bounds.Width / 2)
                    w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null);
                res = w;
                return false;
            }, IntPtr.Zero);
            return res;
        }

        // tamaño y sitio: toda la pantalla (todos los monitores); en 24H2, justo debajo de los iconos
        static void Colocar()
        {
            if (!Activo) return;
            var vs = SystemInformation.VirtualScreen;
            var o = new POINT(); MapWindowPoints(padre, IntPtr.Zero, ref o, 1);   // dónde empieza el padre en la pantalla
            var r = Prueba ? new Rectangle(-5000 - o.X, 100 - o.Y, 320, 180) : new Rectangle(vs.X - o.X, vs.Y - o.Y, vs.Width, vs.Height);
            SetWindowPos(lz.Handle, Elevado ? defview : IntPtr.Zero, r.X, r.Y, r.Width, r.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            lz.Invalidate();
        }

        /// los huecos de cada monitor, en coordenadas del lienzo
        static IEnumerable<Rectangle> Huecos(Control c)
        {
            if (Prueba) { yield return new Rectangle(0, 0, c.Width, c.Height); yield break; }
            var vs = SystemInformation.VirtualScreen;
            foreach (var s in Screen.AllScreens) yield return new Rectangle(s.Bounds.X - vs.X, s.Bounds.Y - vs.Y, s.Bounds.Width, s.Bounds.Height);
        }

        static void PintarEn(Graphics g, Control c)
        {
            var a = Anim;
            if (a == null) { g.Clear(Color.Black); return; }
            var t = Stopwatch.StartNew();
            foreach (var h in Huecos(c)) a.Pintar(g, cuadro, h, App.Aj.FonModo);
            MsPintar = t.Elapsed.TotalMilliseconds;
        }

        /// para las pruebas y la vista previa: el cuadro actual pintado en un hueco cualquiera
        public static void PintarPrevia(Graphics g, Rectangle hueco) { var a = Anim; if (a != null) a.Pintar(g, cuadro, hueco, App.Aj.FonModo); }
        public static int CuadroActual => cuadro;

        // ===== animación =====
        static void Avanzar()
        {
            var a = Anim; if (a == null || !Activo || pausado) return;
            double vel = Math.Max(0.25, App.Aj.FonVelocidad / 100.0);
            acumulado += reloj.Elapsed.TotalMilliseconds * vel; reloj.Restart();
            int antes = cuadro;
            // si el PC va lento se saltan cuadros (no se queda atrás)
            int vueltas = 0;
            while (acumulado >= a.Ms[cuadro] && vueltas++ < a.Cuadros) { acumulado -= a.Ms[cuadro]; cuadro = (cuadro + 1) % a.Cuadros; }
            if (acumulado > 2000) acumulado = 0;
            if (cuadro != antes) lz.Invalidate();
        }
        /// cambio de ajuste (modo, velocidad): repintar ya
        public static void Refrescar() { if (Activo) lz.Invalidate(); }

        // ===== cada segundo: ¿sigue enganchado? ¿hay que pausar? =====
        static int vueltaZ;
        static void Vigilar()
        {
            if (!Activo) return;
            // Explorer se ha reiniciado (o ha cambiado el escritorio): se vuelve a enganchar
            if (!IsWindow(padre) || GetParent(lz.Handle) != padre || (Elevado && !IsWindow(defview)))
            {
                Soltar();
                if (!Enganchar()) { tAnim.Stop(); tVigilar.Stop(); Avisar(); return; }
            }
            // 24H2: si Explorer ha recolocado las capas y hemos quedado encima de los iconos o debajo de su fondo, se arregla (cada 5 s)
            if (Elevado && ++vueltaZ % 5 == 0 && GetWindow(defview, GW_HWNDNEXT) != lz.Handle && !OtrosFondos().Any())
                SetWindowPos(lz.Handle, defview, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            // pausa: con un juego a pantalla completa, o si las ventanas tapan todos los monitores (no gasta nada)
            string motivo = App.Aj.FonPausar ? MotivoParaPausar() : "";
            bool p = motivo != "";
            if (p != pausado)
            {
                pausado = p; MotivoPausa = motivo;
                if (pausado) tAnim.Stop(); else if (Anim != null && Anim.Cuadros > 1) { reloj.Restart(); tAnim.Start(); }
                Avisar();
            }
        }

        /// "" si se ve; si no, por qué se ha pausado
        public static string MotivoParaPausar()
        {
            var pantallas = Screen.AllScreens;
            var tapadas = new bool[pantallas.Length];
            bool completa = false;
            var mias = new HashSet<IntPtr>(Herramientas.Ventanas.Where(v => !v.IsDisposed && v.IsHandleCreated).Select(v => v.Handle));
            EnumWindows((h, l) =>
            {
                if (!IsWindowVisible(h) || IsIconic(h) || mias.Contains(h)) return true;
                if (DwmGetWindowAttribute(h, 14 /*DWMWA_CLOAKED*/, out int oculta, 4) == 0 && oculta != 0) return true;   // ventanas de otros escritorios virtuales, apps suspendidas
                var cls = Clase(h);
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return true;
                if ((GetWindowLong(h, -20) & 0x80) != 0 && (GetWindowLong(h, -20) & 0x40000) == 0) return true;   // ventanitas de herramientas (WS_EX_TOOLWINDOW sin APPWINDOW)
                if (!GetWindowRect(h, out var r)) return true;
                var rr = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
                for (int i = 0; i < pantallas.Length; i++)
                {
                    var b = pantallas[i].Bounds; var wa = pantallas[i].WorkingArea;
                    if (rr.Contains(b)) { tapadas[i] = true; completa = true; }
                    else if (rr.Contains(wa)) tapadas[i] = true;
                }
                return true;
            }, IntPtr.Zero);
            if (!tapadas.All(x => x)) return "";
            return completa ? "hay algo a pantalla completa" : "las ventanas tapan el escritorio";
        }

        /// otros fondos animados puestos con otro programa (mpv, Wallpaper Engine, Lively...): hijos de Progman que no son de Windows ni nuestros
        public static List<string> OtrosFondos()
        {
            var l = new List<string>();
            var pm = FindWindow("Progman", null); if (pm == IntPtr.Zero) return l;
            for (var c = GetWindow(pm, GW_CHILD); c != IntPtr.Zero; c = GetWindow(c, GW_HWNDNEXT))
            {
                if (Activo && c == lz.Handle) continue;
                var cls = Clase(c);
                if (cls == "SHELLDLL_DefView" || cls == "WorkerW" || !IsWindowVisible(c)) continue;
                var t = Titulo(c);
                l.Add(t.Length > 0 ? t : cls);
            }
            return l;
        }

        /// al cambiar la resolución o los monitores
        public static void PantallaCambiada() { try { Colocar(); } catch (Exception ex) { App.Log("fondo pantalla", ex); } }

        /// al abrir el programa: si había un fondo puesto, vuelve
        public static void AlArrancar()
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) =>
            {
                var p = App.Panel;
                if (p != null && p.IsHandleCreated) p.BeginInvoke(new Action(PantallaCambiada));
            };
            if (App.Aj.FonActivo && File.Exists(App.Aj.FonArchivo)) Poner(App.Aj.FonArchivo);
        }
    }
}
