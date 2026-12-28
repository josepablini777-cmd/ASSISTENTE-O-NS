// =====================================================================
//  MICRÓFONO para los comandos de voz: lo lee c00lgui mismo (waveIn de Windows, sin descargar nada) para poder
//  ELEGIR el micro (MiMicro.cs) y enseñar el nivel (la barrita que se mueve).
//   - Audio: 16 kHz, 16 bits, mono (lo que pide el reconocimiento de voz), en trozos de 50 ms.
//   - Lo que llega va a Flujo (un Stream que lee System.Speech) y a Nivel (0..1).
//   - Solo está abierto mientras alguien lo usa (Usar("escucha"/"ventana"/"siempre", true/false)):
//     con todo cerrado, el micro no se toca.
//   - Si Windows no deja usar el micro (privacidad), llegan ceros exactos: Mudo = true.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Exe
{
    public static class Micro
    {
        public const int Hz = 16000;
        const int Trozo = Hz * 2 / 20;   // 50 ms en bytes
        const int NB = 6;                // trozos en vuelo

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX { public ushort wFormatTag, nChannels; public uint nSamplesPerSec, nAvgBytesPerSec; public ushort nBlockAlign, wBitsPerSample, cbSize; }
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR { public IntPtr lpData; public uint dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public uint dwFlags, dwLoops; public IntPtr lpNext, reserved; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct WAVEINCAPS { public ushort wMid, wPid; public uint vDriverVersion; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname; public uint dwFormats; public ushort wChannels, wReserved1; }
        [DllImport("winmm.dll")] static extern int waveInGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int waveInGetDevCaps(IntPtr id, out WAVEINCAPS c, int size);
        [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h, IntPtr dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
        const uint WHDR_DONE = 1;
        static readonly IntPtr WAVE_MAPPER = new IntPtr(-1);

        /// los micros que ve Windows (nombre corto: Windows los corta a 31 letras)
        public static List<string> Lista()
        {
            var l = new List<string>();
            try
            {
                int n = waveInGetNumDevs();
                for (int i = 0; i < n; i++)
                    if (waveInGetDevCaps(new IntPtr(i), out var c, Marshal.SizeOf(typeof(WAVEINCAPS))) == 0 && !string.IsNullOrEmpty(c.szPname)) l.Add(c.szPname);
            }
            catch (Exception ex) { App.Log("micro lista", ex); }
            return l;
        }
        [DllImport("winmm.dll")] static extern int waveInMessage(IntPtr id, uint msg, ref int tam, IntPtr nada);
        [DllImport("winmm.dll")] static extern int waveInMessage(IntPtr id, uint msg, IntPtr texto, IntPtr tam);
        /// qué número tiene aquí el aparato con ese código de Windows (los nombres vienen cortados y pueden repetirse). -1 = no está
        public static int Numero(string id)
        {
            int n = waveInGetNumDevs(); for (int i = 0; i < n; i++)
            {
                int tam = 0; if (waveInMessage(new IntPtr(i), 0x812, ref tam, IntPtr.Zero) != 0 || tam < 2 || tam > 4096) continue;
                var p = Marshal.AllocHGlobal(tam + 2); try { if (waveInMessage(new IntPtr(i), 0x811, p, new IntPtr(tam)) == 0 && string.Equals(Marshal.PtrToStringUni(p), id, StringComparison.OrdinalIgnoreCase)) return i; } finally { Marshal.FreeHGlobal(p); }
            }
            return -1;
        }
        static IntPtr Dispositivo() { var id = MiMicro.Vale(); int i = id == "" ? -1 : Numero(id); return i >= 0 ? new IntPtr(i) : WAVE_MAPPER; }   // si ya no está (cascos desenchufados): el de Windows

        // ---------- quién lo usa ----------
        static readonly HashSet<string> usuarios = new HashSet<string>();
        static readonly object cerrojo = new object();
        public static bool Abierto { get; private set; }
        public static string Problema = "";
        public static float Nivel;               // 0..1, el último trozo
        public static bool Mudo;                 // solo ceros: Windows no deja (privacidad) o el micro está silenciado
        public static long Bytes;                // leídos desde que se abrió
        public static event Action<byte[]> Llega;   // cada trozo de audio (lo usa Hablar.cs)
        public static Flujo Actual;              // lo que lee ahora el reconocimiento de voz (o null)

        /// true si el micro está abierto (o ya lo estaba)
        public static bool Usar(string quien, bool si)
        {
            lock (cerrojo)
            {
                if (si) usuarios.Add(quien); else usuarios.Remove(quien);
                if (usuarios.Count > 0 && !Abierto) return Abrir();
                if (usuarios.Count == 0 && Abierto) Cerrar();
                return Abierto;
            }
        }
        /// otro micro: se vuelve a abrir con el nuevo (si estaba abierto)
        public static void Cambiar()
        {
            lock (cerrojo)
            {
                if (!Abierto) return;
                var f = Actual; Actual = null;
                Cerrar();
                Abrir();
                Actual = f;
            }
        }
        /// un Stream nuevo para el reconocimiento de voz (el anterior se acaba)
        public static Flujo NuevoFlujo()
        {
            var viejo = Actual;
            Actual = new Flujo();
            viejo?.Acabar();
            return Actual;
        }

        static IntPtr h;
        static IntPtr[] hdrs;
        static Thread hilo;
        static volatile bool parar;
        static int ceros;

        static bool Abrir()
        {
            Problema = ""; Nivel = 0; Mudo = false; Bytes = 0; ceros = 0;
            var fmt = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = Hz, wBitsPerSample = 16, nBlockAlign = 2, nAvgBytesPerSec = Hz * 2, cbSize = 0 };
            int r = waveInOpen(out h, Dispositivo(), ref fmt, IntPtr.Zero, IntPtr.Zero, 0);
            if (r != 0)
            {
                Problema = r == 2 || r == 6 ? "No encuentro ningún micrófono." : r == 4 ? "Otro programa tiene el micrófono para él solo." : "Windows no deja abrir el micrófono (error " + r + ").";
                h = IntPtr.Zero; return false;
            }
            int tam = Marshal.SizeOf(typeof(WAVEHDR));
            hdrs = new IntPtr[NB];
            for (int i = 0; i < NB; i++)
            {
                var w = new WAVEHDR { lpData = Marshal.AllocHGlobal(Trozo), dwBufferLength = Trozo };
                hdrs[i] = Marshal.AllocHGlobal(tam);
                Marshal.StructureToPtr(w, hdrs[i], false);
                waveInPrepareHeader(h, hdrs[i], tam);
                waveInAddBuffer(h, hdrs[i], tam);
            }
            parar = false;
            waveInStart(h);
            Abierto = true;
            hilo = new Thread(Leer) { IsBackground = true, Name = "micro" };
            hilo.Start();
            return true;
        }
        static void Cerrar()
        {
            parar = true;
            try { hilo?.Join(1000); } catch { }
            hilo = null;
            int tam = Marshal.SizeOf(typeof(WAVEHDR));
            if (h != IntPtr.Zero)
            {
                waveInReset(h);
                foreach (var p in hdrs)
                {
                    waveInUnprepareHeader(h, p, tam);
                    Marshal.FreeHGlobal(Marshal.ReadIntPtr(p, 0));
                    Marshal.FreeHGlobal(p);
                }
                waveInClose(h);
            }
            h = IntPtr.Zero; hdrs = null;
            Abierto = false; Nivel = 0;
            Actual?.Acabar(); Actual = null;
        }
        // el hilo: mira qué trozos ha llenado Windows, los pasa y los devuelve a la cola
        static void Leer()
        {
            int tam = Marshal.SizeOf(typeof(WAVEHDR));
            int sig = 0;
            var buf = new byte[Trozo];
            while (!parar)
            {
                var p = hdrs[sig];
                var w = (WAVEHDR)Marshal.PtrToStructure(p, typeof(WAVEHDR));
                if ((w.dwFlags & WHDR_DONE) == 0) { Thread.Sleep(10); continue; }
                int n = (int)w.dwBytesRecorded;
                if (n > 0)
                {
                    Marshal.Copy(w.lpData, buf, 0, n);
                    int pico = 0; bool todoCero = true;
                    for (int i = 0; i + 1 < n; i += 2)
                    {
                        int v = Math.Abs((int)BitConverter.ToInt16(buf, i));
                        if (v > pico) pico = v;
                        if (v != 0) todoCero = false;
                    }
                    Nivel = Math.Min(1f, pico / 20000f);
                    ceros = todoCero ? ceros + 1 : 0;
                    Mudo = ceros > 40;    // 2 s de ceros exactos
                    Bytes += n;
                    var f = Actual;
                    var lle = Llega; if (f != null || lle != null) { var c = new byte[n]; Buffer.BlockCopy(buf, 0, c, 0, n); f?.Meter(c); lle?.Invoke(c); }
                }
                w.dwBytesRecorded = 0; w.dwFlags &= ~WHDR_DONE;
                Marshal.StructureToPtr(w, p, false);
                if (!parar) waveInAddBuffer(h, p, tam);
                sig = (sig + 1) % NB;
            }
        }

        /// el audio para System.Speech: Read espera hasta que llega algo; al acabarlo devuelve 0 (fin)
        public class Flujo : Stream
        {
            readonly Queue<byte[]> cola = new Queue<byte[]>();
            byte[] actual; int pos;
            bool fin;
            public void Meter(byte[] b) { lock (cola) { if (fin) return; cola.Enqueue(b); if (cola.Count > 400) cola.Dequeue(); Monitor.PulseAll(cola); } }
            public void Acabar() { lock (cola) { fin = true; Monitor.PulseAll(cola); } }
            public override int Read(byte[] buffer, int offset, int count)
            {
                int leidos = 0;
                while (leidos < count)
                {
                    if (actual == null || pos >= actual.Length)
                    {
                        lock (cola)
                        {
                            while (cola.Count == 0 && !fin) Monitor.Wait(cola, 200);
                            if (cola.Count == 0) return leidos;   // acabado
                            actual = cola.Dequeue(); pos = 0;
                        }
                    }
                    int n = Math.Min(count - leidos, actual.Length - pos);
                    Buffer.BlockCopy(actual, pos, buffer, offset + leidos, n);
                    pos += n; leidos += n;
                    // OJO: NO devolver menos de lo pedido mientras no se acabe: el reconocedor de Windows lo toma como
                    // "fin del audio" y termina al instante sin oír nada (era el fallo de Ctrl+Alt+V del 18/12/2026)
                }
                return leidos;
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => -1;
            public override long Position { get => 0; set { } }
            public override void Flush() { }
            public override long Seek(long o, SeekOrigin s) => 0;
            public override void SetLength(long v) { }
            public override void Write(byte[] b, int o, int c) { }
        }
    }
}
