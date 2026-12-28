// =====================================================================
//  Clips: el sonido. Escucha lo que suena por los altavoces (WASAPI en "loopback") o el micro, a 48 kHz estéreo, y guarda en
//  memoria los últimos segundos. Cada trozo se coloca por su hora (QPC): si no suena nada, Windows no manda nada y queda en silencio.
//  ffmpeg no sabe grabar lo que suena en Windows sin instalar nada: por eso se hace aquí.
// =====================================================================
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Exe
{
    public class GrabaSonido
    {
        public const int Hz = 48000;
        readonly bool altavoces; readonly long q0; readonly short[] anillo; readonly int largo;   // largo = muestras (de dos canales)
        long sig;                      // la siguiente muestra por escribir (0 = la hora base)
        volatile bool fin; Thread hilo;
        public volatile string Error = "";
        public bool Abierto { get; private set; }
        public long Recibidas;         // muestras que han llegado de verdad (pruebas)

        public static long Ahora100() => (long)(Stopwatch.GetTimestamp() * (1e7 / Stopwatch.Frequency));

        /// altavoces = lo que suena; si no, el micro. q0 = la hora base (Ahora100). segundos = cuánto se recuerda
        public GrabaSonido(bool altavoces, long q0, int segundos)
        {
            this.altavoces = altavoces; this.q0 = q0; largo = segundos * Hz; anillo = new short[largo * 2];
            hilo = new Thread(Bucle) { IsBackground = true, Name = "clips sonido", Priority = ThreadPriority.AboveNormal }; hilo.Start();
        }
        /// solo lo que suena en un programa y sus hijos (o todo menos él): ClipsPistas.cs
        public GrabaSonido(int pid, bool menosEl, long q0, int segundos)
        {
            altavoces = true; this.pid = pid; this.menosEl = menosEl; this.q0 = q0; largo = segundos * Hz; anillo = new short[largo * 2];
            hilo = new Thread(Bucle) { IsBackground = true, Name = "clips programa", Priority = ThreadPriority.AboveNormal }; hilo.Start();
        }
        readonly int pid; readonly bool menosEl;
        /// cuándo llegó lo primero (segundos desde la hora base)
        public double Primera { get; private set; } = double.MaxValue;
        public void Parar() { fin = true; }

        void Bucle()
        {
            while (!fin)
            {
                try { Escuchar(); Error = ""; }
                catch (Exception ex) { if (Error == "") App.Log("clips sonido (" + (altavoces ? "altavoces" : "micro") + ")", ex); Error = ex.Message; }
                Abierto = false;
                for (int i = 0; i < 10 && !fin; i++) Thread.Sleep(100);   // han cambiado de cascos, o no hay: se vuelve a probar
            }
        }

        void Escuchar()
        {
            var enu = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDevice dev = null; object oCli = null, oCap = null; string id = null; Guid iid;
            try
            {
                int era = MiMicro.Cambios; var mio = altavoces ? "" : MiMicro.Vale(); if (pid != 0) oCli = SonidoDe.Abrir(pid, menosEl); else { Ok(mio != "" ? enu.GetDevice(mio, out dev) : enu.GetDefaultAudioEndpoint(altavoces ? 0 : 1, 0, out dev)); Ok(dev.GetId(out id)); iid = typeof(IAudioClient).GUID; Ok(dev.Activate(ref iid, 23, IntPtr.Zero, out oCli)); }
                var cli = (IAudioClient)oCli;
                var f = new Formato { Tag = 1, Canales = 2, Hz = Hz, BytesSeg = Hz * 4, Bloque = 4, Bits = 16 };
                const uint LOOPBACK = 0x00020000, CONVERTIR = 0x80000000, BUENO = 0x08000000;
                Ok(cli.Initialize(0, CONVERTIR | BUENO | (altavoces ? LOOPBACK : 0), 5000000, 0, ref f, IntPtr.Zero));
                iid = typeof(IAudioCaptureClient).GUID; Ok(cli.GetService(ref iid, out oCap)); var cap = (IAudioCaptureClient)oCap;
                Ok(cli.Start()); Abierto = true; int mira = App.Ahora; var tmp = new short[Hz]; long futuro = 0;
                while (!fin)
                {
                    Ok(cap.GetNextPacketSize(out uint n));
                    while (n > 0)
                    {
                        Ok(cap.GetBuffer(out var datos, out uint m, out uint marcas, out _, out ulong qpc)); long hora = (long)qpc;
                        // hay altavoces (el «Realtek 2nd output» del usuario, 28/12) que marcan el sonido 0,35 s en el futuro, y en el clip se oía tarde. Lo ya grabado no puede ser del futuro: se le quita lo que se adelanta
                        if ((marcas & 4) == 0) { futuro = Math.Max(futuro, hora - Ahora100()); if (futuro > 1000000) hora -= futuro - 100000; }
                        if (tmp.Length < m * 2) tmp = new short[m * 2];
                        if ((marcas & 2) != 0) Array.Clear(tmp, 0, (int)m * 2); else Marshal.Copy(datos, tmp, 0, (int)m * 2);
                        Ok(cap.ReleaseBuffer(m));
                        Escribir((marcas & 4) != 0 ? sig : (hora - q0) * Hz / 10000000, tmp, (int)m);
                        Ok(cap.GetNextPacketSize(out n));
                    }
                    if (pid == 0 && App.Ahora - mira > 2000)
                    {
                        mira = App.Ahora; if (!altavoces && era != MiMicro.Cambios) return; if (mio != "") continue; Ok(enu.GetDefaultAudioEndpoint(altavoces ? 0 : 1, 0, out var d2));
                        try { Ok(d2.GetId(out var id2)); if (id2 != id) return; } finally { Marshal.ReleaseComObject(d2); }   // otros cascos: se engancha a ellos
                    }
                    Thread.Sleep(15);
                }
                cli.Stop();
            }
            finally { foreach (var o in new[] { oCap, oCli, dev, enu }) if (o != null) Marshal.ReleaseComObject(o); }
        }

        void Escribir(long pos, short[] d, int n)
        {
            lock (anillo)
            {
                if (Recibidas > 0 && Math.Abs(pos - sig) < Hz / 25) pos = sig;   // seguido (menos de 40 ms de baile no es un hueco)
                if (Recibidas == 0) Primera = pos / (double)Hz; int de = 0;
                if (pos < sig) { de = (int)Math.Min(n, sig - pos); pos += de; }
                if (pos > sig) Hueco(sig, pos);
                for (int i = de; i < n; i++, pos++) { int k = (int)(pos % largo) * 2; anillo[k] = d[i * 2]; anillo[k + 1] = d[i * 2 + 1]; }
                sig = Math.Max(sig, pos); Recibidas += n;
            }
        }
        void Hueco(long a, long b)
        {
            if (b - a >= largo) { Array.Clear(anillo, 0, anillo.Length); return; }
            for (; a < b; a++) { int k = (int)(a % largo) * 2; anillo[k] = anillo[k + 1] = 0; }
        }

        /// suma a «a» (estéreo) lo que sonó desde t0 (segundos desde la hora base)
        public void Sumar(int[] a, double t0)
        {
            lock (anillo)
            {
                long p = (long)(t0 * Hz), min = Math.Max(0, sig - largo);
                for (int i = 0; i < a.Length / 2; i++, p++) if (p >= min && p < sig) { int k = (int)(p % largo) * 2; a[i * 2] += anillo[k]; a[i * 2 + 1] += anillo[k + 1]; }
            }
        }

        /// cuánto ha sonado entre a y b (segundos desde la hora base), en dB (-90 = nada)
        public double Nivel(double a, double b)
        {
            double s = 0; int n = 0;
            lock (anillo) for (long p = Math.Max((long)(a * Hz), Math.Max(0, sig - largo)), f = (long)(b * Hz); p < f; p += 2, n++) if (p < sig) { int k = (int)(p % largo) * 2; double x = (anillo[k] + anillo[k + 1]) / 65536.0; s += x * x; }
            return n == 0 || s <= 0 ? -90 : Math.Max(-90, 10 * Math.Log10(s / n));
        }
        static void Ok(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

        [StructLayout(LayoutKind.Sequential, Pack = 2)] internal struct Formato { public ushort Tag, Canales; public uint Hz, BytesSeg; public ushort Bloque, Bits, Extra; }
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] internal class MMDeviceEnumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flujo, int estado, out IntPtr l);
            [PreserveSig] int GetDefaultAudioEndpoint(int flujo, int papel, out IMMDevice d);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            [PreserveSig] int OpenPropertyStore(int modo, out IntPtr p);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioClient
        {
            [PreserveSig] int Initialize(int modo, uint marcas, long dur, long periodo, ref Formato f, IntPtr sesion);
            [PreserveSig] int GetBufferSize(out uint n);
            [PreserveSig] int GetStreamLatency(out long l);
            [PreserveSig] int GetCurrentPadding(out uint n);
            [PreserveSig] int IsFormatSupported(int modo, IntPtr f, out IntPtr c);
            [PreserveSig] int GetMixFormat(out IntPtr f);
            [PreserveSig] int GetDevicePeriod(out long a, out long b);
            [PreserveSig] int Start();
            [PreserveSig] int Stop();
            [PreserveSig] int Reset();
            [PreserveSig] int SetEventHandle(IntPtr h);
            [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }
        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioCaptureClient
        {
            [PreserveSig] int GetBuffer(out IntPtr d, out uint n, out uint marcas, out ulong pos, out ulong qpc);
            [PreserveSig] int ReleaseBuffer(uint n);
            [PreserveSig] int GetNextPacketSize(out uint n);
        }
    }
}
