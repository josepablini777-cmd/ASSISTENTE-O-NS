// =====================================================================
//  Clips: el vídeo. Un ffmpeg escondido captura la ventana del juego (o la pantalla) con la gráfica, lo comprime con la gráfica y lo
//  manda por su salida (MPEG-TS). Aquí se queda EN MEMORIA solo lo último: no se escribe nada en el disco hasta que se pide un clip.
//  Cada fotograma lleva su hora de verdad (setpts con RTCTIME), contada desde Base: así cuadra con el sonido (GrabaSonido).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Exe
{
    /// qué se graba: una ventana (Hwnd) o una pantalla entera (Monitor)
    public class Objetivo
    {
        public IntPtr Hwnd, Monitor; public Size Tam; public string Nombre = ""; public int Pid;
        public bool Es(Objetivo o) => o != null && o.Hwnd == Hwnd && o.Monitor == Monitor;
    }

    public class GrabaVideo
    {
        // ---------- cómo se comprime: el primero que funcione en este PC ----------
        public class Forma { public string Nombre, Filtro; public string[] Cod; public bool Dda, Lenta; }
        static string[] C(string s) => s.Split(' ');
        static readonly string[] Nv = C("-c:v h264_nvenc -preset p4 -rc vbr -cq 24 -b:v 0"), Amf = C("-c:v h264_amf -quality speed -rc vbr_peak -b:v {b}"), Qsv = C("-c:v h264_qsv -preset veryfast -global_quality 24");
        const string Baja = "hwdownload,format=bgra,format=nv12";
        static IEnumerable<Forma> Formas()
        {
            foreach (var dda in Environment.OSVersion.Version.Build >= 22000 ? new[] { false, true } : new[] { true, false })
            {
                yield return new Forma { Nombre = "NVIDIA", Filtro = "null", Cod = Nv, Dda = dda };
                yield return new Forma { Nombre = "AMD", Filtro = "null", Cod = Amf, Dda = dda };
                yield return new Forma { Nombre = "Intel", Filtro = "hwmap=derive_device=qsv,format=qsv", Cod = Qsv, Dda = dda };
                yield return new Forma { Nombre = "NVIDIA (2)", Filtro = Baja, Cod = Nv, Dda = dda };
                yield return new Forma { Nombre = "AMD (2)", Filtro = Baja, Cod = Amf, Dda = dda };
                yield return new Forma { Nombre = "Intel (2)", Filtro = Baja, Cod = Qsv, Dda = dda };
                yield return new Forma { Nombre = "procesador", Filtro = Baja, Cod = C("-c:v libx264 -preset ultrafast -crf 24 -threads 4"), Dda = dda, Lenta = true };
            }
        }
        static Forma buena; static string buenaDe; static readonly object cerrojo = new object();
        /// prueba (de verdad, medio segundo cada una) hasta dar con una que vaya. null = ninguna
        public static Forma Buscar(string ff)
        {
            lock (cerrojo)
            {
                if (buena != null && buenaDe == ff) return buena;
                var pan = System.Windows.Forms.Screen.PrimaryScreen; var o = new Objetivo { Monitor = MonitorDe(pan), Tam = pan.Bounds.Size };
                foreach (var f in Formas())
                    try
                    {
                        var a = Argumentos(f, o, 720, 30, 0).ToList(); a.RemoveRange(a.IndexOf("-f", a.IndexOf("-g")), a.Count - a.IndexOf("-f", a.IndexOf("-g"))); a.AddRange(new[] { "-frames:v", "12", "-f", "null", "-" });
                        using (var p = Lanzar(ff, a, false))
                        {
                            p.StandardOutput.ReadToEndAsync(); p.StandardError.ReadToEndAsync();
                            if (!p.WaitForExit(6000)) { try { p.Kill(); } catch { } continue; }
                            if (p.ExitCode == 0) { buenaDe = ff; return buena = f; }
                        }
                    }
                    catch (Exception ex) { App.Log("clips probar " + f.Nombre, ex); }
                return null;
            }
        }
        public static void Olvidar() { lock (cerrojo) buena = null; }
        public static Size Medida(Size s, int alto)
        {
            if (s.Width < 16 || s.Height < 16) return new Size(1280, 720);
            double k = alto > 0 && s.Height > alto ? (double)alto / s.Height : 1; if (s.Width * k > 3840) k = 3840.0 / s.Width;
            return new Size((int)(s.Width * k) & ~1, (int)(s.Height * k) & ~1);
        }
        static IEnumerable<string> Argumentos(Forma f, Objetivo o, int alto, int fps, long baseUs)
        {
            if (f.Lenta) { fps = 30; alto = 720; }
            var t = Medida(o.Tam, alto); int kb = Math.Min(40000, Math.Max(3000, (int)(t.Width * (long)t.Height * fps * 0.16 / 1000)));
            var fuente = f.Dda ? $"ddagrab=output_idx={Salida(o)}:framerate={fps}"
                : $"gfxcapture={(o.Hwnd != IntPtr.Zero ? "hwnd=" + o.Hwnd.ToInt64() : "hmonitor=" + o.Monitor.ToInt64())}:max_framerate={fps}:width={t.Width}:height={t.Height}:resize_mode=scale_aspect";
            fuente += $",setpts='if(eq(N,0),st(0,RTCTIME),0)*0+PTS-STARTPTS+(ld(0)-{baseUs})/(TB*1000000)'";
            var l = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin", "-copyts", "-f", "lavfi", "-i", fuente, "-vf", $"fps={fps}," + (f.Dda && f.Filtro == Baja ? Baja + $",scale=-2:'min(ih,{(alto > 0 ? alto : 2160)})'" : f.Filtro) };
            l.AddRange(f.Cod.Select(x => x.Replace("{b}", kb + "k")));
            l.AddRange(new[] { "-maxrate", kb + "k", "-bufsize", kb + "k", "-g", fps.ToString(), "-bf", "0", "-f", "mpegts", "-muxdelay", "0", "-muxpreload", "0", "-flush_packets", "1", "pipe:1" });
            return l;
        }
        static Process Lanzar(string ff, IEnumerable<string> a, bool prioridad)
        {
            var p = Process.Start(new ProcessStartInfo(ff, Util.Args(a)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
            return p;
        }

        // ---------- lo que se recuerda ----------
        class Trozo { public double T; public readonly List<byte[]> P = new List<byte[]>(); public int Ult; }   // desde un fotograma completo hasta el siguiente
        const int Bloque = 188 * 1000;
        readonly LinkedList<Trozo> trozos = new LinkedList<Trozo>();
        readonly int segundos; readonly long baseUs;
        public readonly long Q0;                    // la misma hora base en QPC (la del sonido)
        public readonly Objetivo Que; public readonly Forma Con;
        Process proc; Thread hilo; volatile bool parado; string error = "";
        double ultimo = -1; long sumaPts, ptsAntes = -1; byte[] pat, pmt;
        public readonly int Empezo = Environment.TickCount;
        public bool Vivo => !parado && hilo.IsAlive;
        public int Pid { get { try { return Vivo && !proc.HasExited ? proc.Id : 0; } catch { return 0; } } }
        public string Error => error;
        public double Ultimo { get { lock (trozos) return ultimo; } }
        public double Ahora => (GrabaSonido.Ahora100() - Q0) / 1e7;
        public long Bytes { get { lock (trozos) return trozos.Sum(t => (long)t.P.Count * Bloque); } }
        public double Tengo { get { lock (trozos) return trozos.Count == 0 ? 0 : ultimo - trozos.First.Value.T; } }

        public GrabaVideo(string ff, Forma f, Objetivo o, int alto, int fps, int segundos)
        {
            Que = o; Con = f; this.segundos = segundos;
            GetSystemTimePreciseAsFileTime(out long ft); Q0 = GrabaSonido.Ahora100(); baseUs = (ft - 116444736000000000L) / 10;
            proc = Lanzar(ff, Argumentos(f, o, alto, fps, baseUs), true);
            proc.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data) && error.Length < 600) error += e.Data + "\n"; }; proc.BeginErrorReadLine();
            hilo = new Thread(Leer) { IsBackground = true, Name = "clips video", Priority = ThreadPriority.AboveNormal }; hilo.Start();
        }
        public void Parar()
        {
            if (parado) return; parado = true;
            try { if (!proc.HasExited) proc.Kill(); } catch { }
            hilo.Join(1500); try { proc.Dispose(); } catch { }
            lock (trozos) trozos.Clear();
        }

        void Leer()
        {
            try
            {
                var s = proc.StandardOutput.BaseStream; var b = new byte[188 * 350]; int n = 0;
                while (!parado)
                {
                    int k = s.Read(b, n, b.Length - n); if (k <= 0) break; n += k;
                    int i = 0;
                    lock (trozos) for (; i + 188 <= n; i += 188) Paquete(b, i);
                    if (i > 0) { Buffer.BlockCopy(b, i, b, 0, n - i); n -= i; }
                }
            }
            catch (Exception ex) { if (!parado) { error += ex.Message; App.Log("clips leer", ex); } }
        }
        // un paquete de 188 bytes: PAT (0), PMT (0x1000) o vídeo (0x100, el único que hay)
        void Paquete(byte[] b, int i)
        {
            if (b[i] != 0x47) return;
            int pid = (b[i + 1] & 0x1F) << 8 | b[i + 2];
            if (pid == 0) { pat = Copia(b, i); return; }
            if (pid == 0x1000) { pmt = Copia(b, i); return; }
            if (pid != 0x100) return;
            bool adap = (b[i + 3] & 0x20) != 0;
            if ((b[i + 1] & 0x40) != 0)
            {
                int p = i + 4 + (adap ? b[i + 4] + 1 : 0);   // la cabecera PES: 00 00 01 E0 ... y la hora (33 bits a 90 kHz)
                if (p + 14 <= i + 188 && (b[p + 7] & 0x80) != 0)
                {
                    long t = (long)(b[p + 9] >> 1 & 7) << 30 | (long)b[p + 10] << 22 | (long)(b[p + 11] >> 1) << 15 | (long)b[p + 12] << 7 | (long)(b[p + 13] >> 1);
                    if (ptsAntes >= 0 && t < ptsAntes - (1L << 32)) sumaPts += 1L << 33;   // cada 26 horas da la vuelta
                    ptsAntes = t; ultimo = (t + sumaPts) / 90000.0;
                }
                if (adap && b[i + 4] > 0 && (b[i + 5] & 0x40) != 0)
                {
                    trozos.AddLast(new Trozo { T = ultimo });
                    while (trozos.Count > 2 && trozos.First.Next.Value.T < ultimo - segundos - 2) trozos.RemoveFirst();
                }
            }
            var g = trozos.Last?.Value; if (g == null) return;
            if (g.P.Count == 0 || g.Ult == Bloque) { g.P.Add(new byte[Bloque]); g.Ult = 0; }
            Buffer.BlockCopy(b, i, g.P[g.P.Count - 1], g.Ult, 188); g.Ult += 188;
        }
        static byte[] Copia(byte[] b, int i) { var r = new byte[188]; Buffer.BlockCopy(b, i, r, 0, 188); return r; }

        /// escribe en un .ts los segundos de antes de «hasta». Devuelve de cuándo a cuándo (o null si no hay nada)
        public (double a, double b)? Escribir(string ruta, double hasta, double cuanto)
        {
            List<(byte[] d, int n)> l = new List<(byte[], int)>(); double a, b;
            lock (trozos)
            {
                if (trozos.Count == 0 || pat == null || pmt == null) return null;
                var de = trozos.Last; while (de.Previous != null && de.Value.T > hasta - cuanto) de = de.Previous;
                a = de.Value.T; b = ultimo;
                for (var t = de; t != null; t = t.Next) for (int i = 0; i < t.Value.P.Count; i++) l.Add((t.Value.P[i], i == t.Value.P.Count - 1 ? t.Value.Ult : Bloque));
            }
            using (var f = File.Create(ruta)) { f.Write(pat, 0, 188); f.Write(pmt, 0, 188); foreach (var (d, n) in l) f.Write(d, 0, n); }
            return b > a ? (a, b) : ((double, double)?)null;
        }

        // ---------- pantallas ----------
        [DllImport("kernel32.dll")] static extern void GetSystemTimePreciseAsFileTime(out long t);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, uint f);
        public static IntPtr MonitorDe(System.Windows.Forms.Screen s) => MonitorFromPoint(new Point(s.Bounds.X + s.Bounds.Width / 2, s.Bounds.Y + s.Bounds.Height / 2), 2);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
        static int Salida(Objetivo o)
        {
            var m = o.Hwnd != IntPtr.Zero ? MonitorFromWindow(o.Hwnd, 2) : o.Monitor; int i = 0;
            foreach (var s in System.Windows.Forms.Screen.AllScreens) { if (MonitorDe(s) == m) return i; i++; }
            return 0;
        }
    }
}
