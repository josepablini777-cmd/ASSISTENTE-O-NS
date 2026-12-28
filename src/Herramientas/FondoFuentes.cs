// Lo que se puede poner de fondo animado: un GIF o una imagen (Animacion) y un vídeo (VideoFondo).
// Las dos son una FuenteFondo: tienen tamaño, un cuadro actual que se pinta encajado en un hueco, y avanzan.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Exe
{
    public abstract class FuenteFondo : IDisposable
    {
        public string Ruta;
        public int W, H;
        public bool Liberada { get; protected set; }
        /// sube cada vez que cambia el cuadro (para saber si hay que repintar)
        public int Version { get; protected set; }
        /// "256×272 · 84 cuadros · 1,7 s" / "1920×1080 · vídeo · 0:20"
        public abstract string Info { get; }
        public abstract bool SeMueve { get; }
        /// pasa el tiempo (ms reales, velocidad 1 = normal). true si ha cambiado el cuadro
        public abstract bool Avanzar(double ms, double vel);
        public virtual void Pausar(bool si) { }
        protected abstract Image Actual();
        public abstract void Dispose();

        public static bool EsVideo(string ruta) => VentanaPanel.ExtVideo.Contains(Path.GetExtension(ruta ?? "").ToLowerInvariant());

        /// abre un GIF, una imagen o un vídeo. maxW/maxH: el vídeo se decodifica como mucho a ese tamaño
        public static FuenteFondo Abrir(string ruta, int maxW, int maxH) => FondoBaila.Es(ruta) ? FondoGpu.NoVan.Contains(ruta) ? throw new FormatException() : new FondoBaila(ruta) : EsVideo(ruta) ? (FuenteFondo)VideoFondo.Abrir(ruta, maxW, maxH) : Animacion.Cargar(ruta);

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

        /// pinta el cuadro actual en el hueco (negro alrededor y en lo transparente)
        public virtual void Pintar(Graphics g, RectangleF hueco, string modo)
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, hueco);
            var img = Liberada ? null : Actual();
            if (img == null || W <= 0 || H <= 0) { g.CompositingMode = CompositingMode.SourceOver; return; }
            var (dst, src) = Encajar(W, H, hueco, modo);
            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            // imagen pequeña ampliada mucho (pixel art): sin suavizar; si no, suavizado rápido
            bool pixel = Math.Min(dst.Width / Math.Max(1f, src.Width), dst.Height / Math.Max(1f, src.Height)) >= 3f;
            g.InterpolationMode = pixel ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
            g.DrawImage(img, dst, src, GraphicsUnit.Pixel);
        }
    }

    // ---------------- un GIF (o una imagen) con todos sus cuadros preparados ----------------
    public class Animacion : FuenteFondo
    {
        public int Cuadros;
        public int[] Ms;                 // cuánto dura cada cuadro
        public long Bytes;               // memoria de los cuadros guardados
        public bool EnVivo;              // demasiado grande para guardar todos los cuadros: se sacan del GIF al vuelo
        public int Indice;               // el cuadro que toca
        double acum;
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
        protected override Image Actual() => Cuadros == 0 ? null : Cuadro(Indice);
        public double Segundos => Ms.Sum() / 1000.0;
        public override bool SeMueve => Cuadros > 1;
        public override string Info => $"{W}×{H}" + (Cuadros > 1 ? $" · {Cuadros} cuadros · {Segundos:0.#} s" : " · imagen fija");

        public override bool Avanzar(double ms, double vel)
        {
            if (Cuadros <= 1 || Liberada) return false;
            acum += ms * vel;
            int antes = Indice, vueltas = 0;
            // si el PC va lento se saltan cuadros (no se queda atrás)
            while (acum >= Ms[Indice] && vueltas++ < Cuadros) { acum -= Ms[Indice]; Indice = (Indice + 1) % Cuadros; }
            if (acum > 2000) acum = 0;
            if (Indice == antes) return false;
            Version++;
            return true;
        }

        public override void Dispose()
        {
            Liberada = true;
            foreach (var b in cache) b.Dispose();
            cache.Clear(); vivo?.Dispose(); vivo = null;
            gif?.Dispose(); gif = null; datos?.Dispose(); datos = null;
        }
    }

    // ---------------- un vídeo (MP4, WEBM...) leído con ffmpeg, sin sonido ----------------
    // ffmpeg decodifica (con la gráfica si puede), lo pone al tamaño y saca los cuadros en crudo (BGRA) por su salida.
    // Un hilo los lee al ritmo del vídeo (o más rápido / lento con la velocidad) y deja el último listo para pintar.
    // En pausa el hilo deja de leer: ffmpeg se queda esperando y no gasta. Se repite solo (-stream_loop -1).
    public class VideoFondo : FuenteFondo
    {
        public const int FpsMax = 30;    // un fondo no necesita más (y gasta la mitad que a 60)
        public double Fps, Duracion;
        public string Fallo = "";        // si ffmpeg se ha cerrado solo
        public bool Grande;              // abierto al tamaño de la pantalla (el de la vista previa es pequeño)
        Process ff; public int Pid { get { try { return ff != null && !ff.HasExited ? ff.Id : 0; } catch { return 0; } } }
        Thread hilo;
        Bitmap frente, detras;
        readonly object cerrojo = new object();
        volatile bool parar, pausa;
        int versionVista;
        public int CuadrosLeidos;        // para las pruebas

        public static new VideoFondo Abrir(string ruta, int maxW, int maxH)
        {
            if (Motor.Ff == "" || Motor.Fp == "") throw new FaltaMotor();
            var info = Medio.Info(ruta);
            if (info.W <= 0 || info.H <= 0) throw new FormatException("no es un vídeo: " + info.Error);   // archivo roto o que no es vídeo: no es un error del programa
            var v = new VideoFondo { Ruta = ruta, Duracion = info.Dur };
            // como mucho del tamaño de la pantalla (nunca más grande que el original), en números pares
            double k = Math.Min(1.0, Math.Min((double)maxW / info.W, (double)maxH / info.H));
            v.W = Math.Max(2, (int)(info.W * k) / 2 * 2); v.H = Math.Max(2, (int)(info.H * k) / 2 * 2);
            v.Fps = Math.Min(FpsMax, info.Fps > 1 ? info.Fps : 30);
            v.frente = new Bitmap(v.W, v.H, PixelFormat.Format32bppPArgb);
            v.detras = new Bitmap(v.W, v.H, PixelFormat.Format32bppPArgb);
            v.Arrancar();
            return v;
        }
        public class FaltaMotor : Exception { public FaltaMotor() : base("falta ffmpeg") { } }

        void Arrancar()
        {
            var fps = Fps.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            var args = Util.Args(new[] { "-hide_banner", "-loglevel", "error", "-hwaccel", "auto", "-stream_loop", "-1", "-i", Ruta,
                "-an", "-sn", "-dn", "-vf", $"fps={fps},scale={W}:{H}:flags=bilinear", "-pix_fmt", "bgra", "-f", "rawvideo", "-" });
            var psi = new ProcessStartInfo(Motor.Ff, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            ff = Process.Start(psi);
            try { ff.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }   // nunca por delante de un juego
            ff.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Fallo = e.Data; };
            ff.BeginErrorReadLine();
            hilo = new Thread(Leer) { IsBackground = true, Name = "fondo vídeo", Priority = ThreadPriority.BelowNormal };
            hilo.Start();
        }

        int veces; DateTime ultima;
        /// si ffmpeg se ha cerrado solo (suspender el PC, la gráfica se reinicia...) se vuelve a abrir: como mucho 5 veces seguidas, una cada 10 s
        public bool Revivir()
        {
            if (Liberada || parar || pausa || hilo == null || hilo.IsAlive) return false;
            var hace = (DateTime.UtcNow - ultima).TotalSeconds; if (hace > 600) veces = 0;
            if (veces >= 5 || hace < 10) return false;
            veces++; ultima = DateTime.UtcNow; Fallo = "";
            try { if (!ff.HasExited) ff.Kill(); } catch { }
            try { ff.Dispose(); } catch { }
            Arrancar(); return true;
        }

        void Leer()
        {
            int tam = W * H * 4;
            var buf = new byte[tam];
            var s = ff.StandardOutput.BaseStream;
            var reloj = Stopwatch.StartNew();
            double siguiente = 0;
            try
            {
                while (!parar)
                {
                    // un cuadro entero
                    int n = 0;
                    while (n < tam && !parar) { int r = s.Read(buf, n, tam - n); if (r <= 0) { if (Fallo == "") Fallo = "el vídeo se ha cortado"; return; } n += r; }
                    if (parar) return;
                    // a su ritmo (con la velocidad del ajuste); en pausa se espera aquí y ffmpeg se queda quieto
                    while (pausa && !parar) { Thread.Sleep(60); reloj.Restart(); siguiente = 0; }
                    double vel = Math.Max(0.25, App.Aj.FonVelocidad / 100.0);
                    siguiente += 1000.0 / Fps / vel;
                    double falta = siguiente - reloj.Elapsed.TotalMilliseconds;
                    if (falta > 0) Thread.Sleep((int)falta);
                    else if (falta < -500) { reloj.Restart(); siguiente = 0; }   // muy atrasado (el PC iba cargado): se vuelve a empezar la cuenta
                    var bd = detras.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                    try
                    {
                        // ffmpeg da BGRA opaco: vale tal cual (alfa 255 = premultiplicado igual)
                        if (bd.Stride == W * 4) Marshal.Copy(buf, 0, bd.Scan0, tam);
                        else for (int y = 0; y < H; y++) Marshal.Copy(buf, y * W * 4, bd.Scan0 + y * bd.Stride, W * 4);
                    }
                    finally { detras.UnlockBits(bd); }
                    lock (cerrojo) { var t = frente; frente = detras; detras = t; Version++; }
                    CuadrosLeidos++;
                }
            }
            catch (Exception ex) { if (!parar) { Fallo = ex.Message; App.Log("fondo vídeo", ex); } }
        }

        protected override Image Actual() => frente;
        public override void Pintar(Graphics g, RectangleF hueco, string modo) { lock (cerrojo) base.Pintar(g, hueco, modo); }
        public override bool SeMueve => true;
        public override string Info => $"{W}×{H} · vídeo · {Util.Reloj(Duracion)} · sin sonido";
        public override bool Avanzar(double ms, double vel) { int v = Version; if (v == versionVista) return false; versionVista = v; return true; }
        public override void Pausar(bool si) => pausa = si;

        /// el primer cuadro (más o menos) como imagen pequeña, para las miniaturas
        public static Bitmap Miniatura(string ruta, int w, int h)
        {
            if (Motor.Ff == "") return null;
            var args = Util.Args(new[] { "-hide_banner", "-loglevel", "error", "-ss", "1", "-i", ruta, "-frames:v", "1",
                "-vf", $"scale={w}:{h}:force_original_aspect_ratio=increase,crop={w}:{h}", "-f", "image2pipe", "-vcodec", "bmp", "-" });
            var psi = new ProcessStartInfo(Motor.Ff, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using (var p = Process.Start(psi))
            {
                p.StandardError.ReadToEndAsync();
                var ms = new MemoryStream();
                p.StandardOutput.BaseStream.CopyTo(ms);
                if (!p.WaitForExit(8000)) { try { p.Kill(); } catch { } }
                if (ms.Length == 0) return null;
                ms.Position = 0;
                using (var b = new Bitmap(ms)) return new Bitmap(b);
            }
        }

        public override void Dispose()
        {
            if (Liberada) return;
            Liberada = true; parar = true; pausa = false;
            try { if (ff != null && !ff.HasExited) ff.Kill(); } catch { }
            try { hilo?.Join(1500); } catch { }
            try { ff?.Dispose(); } catch { }
            lock (cerrojo) { frente?.Dispose(); detras?.Dispose(); frente = detras = null; }
        }
    }
}
