// VÍDEO CON LA GRÁFICA (28/12/2026): el reproductor de Windows (Media Foundation, IMFMediaEngine) dibuja solo en una ventana nuestra. Descodifica y pinta la gráfica: por aquí no pasa ningún cuadro.
// Lo usa el fondo animado (FondoEscritorio.cs). Siempre mudo y en bucle. Si Windows no sabe abrir ese vídeo (algún webm o mkv), Fallo lo dice y se usa el camino de siempre (ffmpeg).
using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Exe
{
    public class VideoGpu : IDisposable
    {
        [DllImport("mfplat.dll")] static extern int MFStartup(int v, int f); [DllImport("mfplat.dll")] static extern int MFCreateAttributes(out IAtr a, int n);
        [ComImport, Guid("B44392DA-499B-446B-A4CB-005FEAD0E6D5")] class Fabrica { }
        [ComImport, Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFabrica { [PreserveSig] int CreateInstance(int marcas, IAtr a, out IMotor m); }
        [ComImport, Guid("FEE7C112-E776-42B5-9BBF-0048524E2BD5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAviso { [PreserveSig] int EventNotify(int ev, IntPtr a, int b); }
        [ComImport, Guid("2CD2D921-C447-44A7-A13C-4ADABFC247E3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAtr
        {
            void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void A10(); void A11(); void A12(); void A13(); void A14(); void A15(); void A16(); void A17(); void A18();   // los de leer y borrar
            [PreserveSig] int SetUINT32(ref Guid k, int v); [PreserveSig] int SetUINT64(ref Guid k, long v); void B1(); void B2(); void B3(); void B4(); [PreserveSig] int SetUnknown(ref Guid k, [MarshalAs(UnmanagedType.IUnknown)] object o);
        }
        [StructLayout(LayoutKind.Sequential)] struct Rect { public int L, T, R, B; }
        // IMFMediaEngine y, detrás, IMFMediaEngineEx: el orden es el de mfmediaengine.h y no se puede cambiar
        [ComImport, Guid("83015EAD-B1E6-40D0-A98A-37145FFE1AD1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMotor
        {
            [PreserveSig] int GetError(out IntPtr e); void SetErrorCode(int e); void SetSourceElements(IntPtr e); [PreserveSig] int SetSource([MarshalAs(UnmanagedType.BStr)] string url); void GetCurrentSource(out IntPtr s); [PreserveSig] ushort GetNetworkState(); [PreserveSig] int GetPreload(); void SetPreload(int p); void GetBuffered(out IntPtr b); [PreserveSig] int Load(); void CanPlayType(IntPtr t, out int r);
            [PreserveSig] ushort GetReadyState(); [PreserveSig] int IsSeeking(); [PreserveSig] double GetCurrentTime(); [PreserveSig] int SetCurrentTime(double t); [PreserveSig] double GetStartTime(); [PreserveSig] double GetDuration(); [PreserveSig] int IsPaused(); [PreserveSig] double GetDefaultPlaybackRate(); [PreserveSig] int SetDefaultPlaybackRate(double v); [PreserveSig] double GetPlaybackRate(); [PreserveSig] int SetPlaybackRate(double v);
            void GetPlayed(out IntPtr p); void GetSeekable(out IntPtr p); [PreserveSig] int IsEnded(); [PreserveSig] int GetAutoPlay(); [PreserveSig] int SetAutoPlay(int si); [PreserveSig] int GetLoop(); [PreserveSig] int SetLoop(int si); [PreserveSig] int Play(); [PreserveSig] int Pause(); [PreserveSig] int GetMuted(); [PreserveSig] int SetMuted(int si); [PreserveSig] double GetVolume(); [PreserveSig] int SetVolume(double v);
            [PreserveSig] int HasVideo(); [PreserveSig] int HasAudio(); [PreserveSig] int GetNativeVideoSize(out int w, out int h); [PreserveSig] int GetVideoAspectRatio(out int w, out int h); [PreserveSig] int Shutdown(); void TransferVideoFrame(IntPtr s, IntPtr a, IntPtr b, IntPtr c); [PreserveSig] int OnVideoStreamTick(out long t);
            void SetSourceFromByteStream(IntPtr b, IntPtr u); void GetStatistics(int q, IntPtr r); [PreserveSig] int UpdateVideoStream(IntPtr src, ref Rect dst, IntPtr borde);
        }
        class Aviso : IAviso
        {
            readonly WeakReference<VideoGpu> v; public Aviso(VideoGpu v) => this.v = new WeakReference<VideoGpu>(v);
            public int EventNotify(int ev, IntPtr a, int b) { if (v.TryGetTarget(out var x)) { if (ev == 5) { x.Fallo = "Windows no sabe abrir este vídeo (" + a.ToInt64() + ", 0x" + b.ToString("x8") + ")"; } else if (ev == 1009 || ev == 13) x.Listo = true; } return 0; }   // desde otro hilo: solo se apunta
        }
        static bool empezado; IMotor m; Aviso aviso; public volatile string Fallo = ""; public volatile bool Listo; public readonly string Ruta;

        /// empieza a verse en esa ventana. Lanza si este Windows no lo tiene (las ediciones N)
        public VideoGpu(IntPtr ventana, string ruta, double velocidad)
        {
            Ruta = ruta; if (!empezado) { Altavoz.Ok(MFStartup(0x20070, 1)); empezado = true; }
            Altavoz.Ok(MFCreateAttributes(out var a, 3)); var f = (IFabrica)new Fabrica(); try
            {
                aviso = new Aviso(this); var k = new Guid("C60381B8-83A4-41F8-A3D0-DE05076849A9"); Altavoz.Ok(a.SetUnknown(ref k, aviso)); k = new Guid("D988879B-67C9-4D92-BAA7-6EADD446039D"); Altavoz.Ok(a.SetUINT64(ref k, ventana.ToInt64())); k = new Guid("5066893C-8CF9-42BC-8B8A-472212E52726"); Altavoz.Ok(a.SetUINT32(ref k, 87 /* BGRA */));
                Altavoz.Ok(f.CreateInstance(4 /* siempre mudo */, a, out m)); m.SetMuted(1); m.SetLoop(1); m.SetAutoPlay(1); m.SetDefaultPlaybackRate(velocidad); m.SetPlaybackRate(velocidad); Altavoz.Ok(m.SetSource(new Uri(ruta).AbsoluteUri)); m.Play();
            }
            catch { Dispose(); throw; }
            finally { Marshal.ReleaseComObject(a); Marshal.ReleaseComObject(f); }
        }
        public Size Tam { get { int w = 0, h = 0; if (m != null) m.GetNativeVideoSize(out w, out h); return new Size(w, h); } }
        public double Segundo => m?.GetCurrentTime() ?? 0; public bool Parado => m == null || m.IsPaused() != 0;
        public void Pausar(bool si) { if (m == null) return; if (si) m.Pause(); else m.Play(); }
        public void Velocidad(double v) { if (m != null) { m.SetDefaultPlaybackRate(v); m.SetPlaybackRate(v); } }
        /// la ventana ha cambiado de tamaño: hay que decírselo
        public void Medir(Size s) { var r = new Rect { R = s.Width, B = s.Height }; m?.UpdateVideoStream(IntPtr.Zero, ref r, IntPtr.Zero); }
        public void Dispose() { var x = m; m = null; if (x != null) { try { x.Shutdown(); } catch { } Marshal.ReleaseComObject(x); } }
    }

    /// un vídeo de fondo con la gráfica: una ventana por monitor (del tamaño del monitor, que recorta) y dentro otra con la forma del vídeo, donde pinta Windows.
    /// Windows no deforma el vídeo ni sabe recortarlo: por eso la forma la ponemos nosotros, y ESTIRAR sigue yendo con ffmpeg
    public class FondoGpu : FondoVentana
    {
        class Hueco { public System.Windows.Forms.Panel Marco, Dentro; public VideoGpu V; }
        readonly System.Collections.Generic.List<Hueco> hs = new System.Collections.Generic.List<Hueco>(); Image mini; bool pausa; double vel = 1; int empezo; public double Duracion;
        public static readonly System.Collections.Generic.HashSet<string> NoVan = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static bool Vale(string ruta) => Lab.Todo && EsVideo(ruta) && App.Aj.FonModo != "estirar" && !NoVan.Contains(ruta);
        public FondoGpu(string ruta) { Ruta = ruta; W = 16; H = 9; try { if (Motor.Fp != "") { var i = Medio.Info(ruta); if (i.W > 0) { W = i.W; H = i.H; Duracion = i.Dur; } } mini = VideoFondo.Miniatura(ruta, 640, 360); } catch { } if (mini == null) mini = new Bitmap(16, 9); }
        /// se pone dentro del lienzo del escritorio, con un hueco por monitor
        public override void Meter(System.Windows.Forms.Control lienzo, System.Collections.Generic.IEnumerable<Rectangle> monitores)
        {
            Sacar(); vel = Math.Max(0.25, App.Aj.FonVelocidad / 100.0); empezo = App.Ahora;
            foreach (var r in monitores) { var h = new Hueco { Marco = new System.Windows.Forms.Panel { Bounds = r, BackColor = Color.Black }, Dentro = new System.Windows.Forms.Panel { Bounds = new Rectangle(0, 0, r.Width, r.Height), BackColor = Color.Black } }; h.Marco.Controls.Add(h.Dentro); lienzo.Controls.Add(h.Marco); var w = h.Dentro.Handle; hs.Add(h); h.V = new VideoGpu(w, Ruta, vel); }
            if (pausa) foreach (var h in hs) h.V.Pausar(true);
        }
        public override void Sacar() { foreach (var h in hs) { h.V?.Dispose(); try { h.Marco.Dispose(); } catch { } } hs.Clear(); }
        public override bool Puesto => hs.Count > 0; public override bool SeVe => hs.Count > 0 && System.Linq.Enumerable.All(hs, h => h.V.Listo);
        /// cada poco: la forma, la velocidad y si ha fallado. Devuelve por qué no va ("" = bien)
        public override string Mirar()
        {
            double v = Math.Max(0.25, App.Aj.FonVelocidad / 100.0); foreach (var h in hs)
            {
                if (h.V.Fallo != "") return h.V.Fallo; if (v != vel) h.V.Velocidad(v); var t = h.V.Tam; if (t.Width <= 0) { if (!pausa && unchecked(App.Ahora - empezo) > 8000) return "Windows no contesta con este vídeo."; continue; } W = t.Width; H = t.Height;
                var m = h.Marco.Size; var mo = App.Aj.FonModo; double k = mo == "centrar" ? 1 : mo == "ajustar" ? Math.Min((double)m.Width / W, (double)m.Height / H) : Math.Max((double)m.Width / W, (double)m.Height / H); int mas = mo == "cubrir" ? 2 : 0; int w = (int)Math.Round(W * k) + mas, a = (int)Math.Round(H * k) + mas; var r = new Rectangle((m.Width - w) / 2, (m.Height - a) / 2, w, a); if (h.Dentro.Bounds != r) { h.Dentro.Bounds = r; h.V.Medir(r.Size); }
            }
            vel = v; return "";
        }
        public override string Info => $"{W}×{H} · vídeo · " + (Duracion > 0 ? Util.Reloj(Duracion) + " · " : "") + "con la gráfica"; public override bool SeMueve => false; public override bool Avanzar(double ms, double v) => false; protected override Image Actual() => mini;
        public override void Pintar(Graphics g, RectangleF hueco, string modo) { int w = W, h = H; try { W = mini.Width; H = mini.Height; base.Pintar(g, hueco, modo); } finally { W = w; H = h; } }
        public override void Pausar(bool si) { pausa = si; foreach (var h in hs) h.V.Pausar(si); } public System.Collections.Generic.IEnumerable<VideoGpu> Videos => System.Linq.Enumerable.Select(hs, h => h.V);
        public override void Dispose() { if (Liberada) return; Liberada = true; Sacar(); mini?.Dispose(); mini = null; }
    }
}
