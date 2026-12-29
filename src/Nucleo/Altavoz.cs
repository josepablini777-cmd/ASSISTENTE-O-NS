// =====================================================================
//  Sacar sonido en directo (WASAPI, 27/12/2026): lo usan la radio y la voz en directo. 48 kHz, estéreo, 16 bits; Windows lo adapta a cada aparato.
//  Dar(buffer, n) rellena n muestras (n*2 números). Se llama desde el hilo del sonido: nada de ventanas ni esperas ahí.
//  aparato: "" = el de siempre (y lo sigue si se cambia de cascos), o el Id que da Lista(). papel de Lista: true = altavoces, false = micros.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Exe
{
    public class Altavoz
    {
        public const int Hz = 48000; readonly Action<short[], int> dar; readonly string aparato; readonly int ms; readonly double vol; volatile bool fin; readonly Thread hilo; public volatile string Error = ""; public bool Abierto { get; private set; }
        /// vol = cuánto se baja. Se hace aquí, con decimales: bajando antes los números enteros, al cable de Steam (×0,03) la voz flojita llegaba rasposa (29/12)
        public Altavoz(Action<short[], int> dar, string aparato = "", int ms = 80, double vol = 1) { this.dar = dar; this.vol = vol; this.aparato = aparato ?? ""; this.ms = ms; hilo = new Thread(Bucle) { IsBackground = true, Name = "altavoz", Priority = ThreadPriority.AboveNormal }; hilo.Start(); }
        public void Parar() { fin = true; if (Thread.CurrentThread != hilo) hilo.Join(600); }
        void Bucle() { while (!fin) { try { Sacar(); Error = ""; } catch (Exception ex) { if (Error == "") App.Log("altavoz", ex); Error = ex.Message; } Abierto = false; for (int i = 0; i < 8 && !fin; i++) Thread.Sleep(100); } }
        void Sacar()
        {
            var enu = (GrabaSonido.IMMDeviceEnumerator)new GrabaSonido.MMDeviceEnumerator(); GrabaSonido.IMMDevice dev = null; object oCli = null, oSal = null;
            try
            {
                if (aparato == "") Ok(enu.GetDefaultAudioEndpoint(0, 0, out dev)); else Ok(((IEnu2)enu).GetDevice(aparato, out dev)); Ok(dev.GetId(out var id)); var iid = typeof(GrabaSonido.IAudioClient).GUID; Ok(dev.Activate(ref iid, 23, IntPtr.Zero, out oCli)); var cli = (GrabaSonido.IAudioClient)oCli;
                var f = new GrabaSonido.Formato { Tag = 3, Canales = 2, Hz = Hz, BytesSeg = Hz * 8, Bloque = 8, Bits = 32 }; Ok(cli.Initialize(0, 0x80000000 | 0x08000000, ms * 10000L, 0, ref f, IntPtr.Zero)); Ok(cli.GetBufferSize(out uint cabe)); iid = typeof(IAudioRenderClient).GUID; Ok(cli.GetService(ref iid, out oSal)); var sal = (IAudioRenderClient)oSal; var b = new short[cabe * 2]; var fl = new float[cabe * 2]; float por = (float)(vol / 32768); int mira = App.Ahora; bool en = false;
                while (!fin)
                {
                    Ok(cli.GetCurrentPadding(out uint hay)); uint n = cabe - hay; if (n > 0) { dar(b, (int)n); Ok(sal.GetBuffer(n, out var p)); for (int i = 0; i < n * 2; i++) fl[i] = b[i] * por; Marshal.Copy(fl, 0, p, (int)n * 2); Ok(sal.ReleaseBuffer(n, 0)); } if (!en) { Ok(cli.Start()); en = Abierto = true; }
                    if (aparato == "" && App.Ahora - mira > 2000) { mira = App.Ahora; Ok(enu.GetDefaultAudioEndpoint(0, 0, out var d2)); try { Ok(d2.GetId(out var i2)); if (i2 != id) return; } finally { Marshal.ReleaseComObject(d2); } } Thread.Sleep(Math.Max(3, ms / 5));
                }
                cli.Stop();
            }
            finally { foreach (var o in new[] { oSal, oCli, dev, enu }) if (o != null) Marshal.ReleaseComObject(o); }
        }
        internal static void Ok(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
        /// los aparatos encendidos: (Id, nombre de Windows)
        public static List<(string id, string nombre)> Lista(bool altavoces)
        {
            var l = new List<(string, string)>(); try
            {
                var enu = (IEnu2)new GrabaSonido.MMDeviceEnumerator(); Ok(enu.EnumAudioEndpoints(altavoces ? 0 : 1, 1, out var c)); Ok(c.GetCount(out uint n)); for (uint i = 0; i < n; i++) { Ok(c.Item(i, out var d)); Ok(d.GetId(out var id)); var nom = "Aparato " + (i + 1); if (((IDev2)d).OpenPropertyStore(0, out var ps) >= 0) { var k = new Clave { G = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), P = 14 }; if (ps.GetValue(ref k, out var v) >= 0) { if (v.Tipo == 31) nom = Marshal.PtrToStringUni(v.Dato); PropVariantClear(ref v); } } l.Add((id, nom)); }
            }
            catch (Exception ex) { App.Log("aparatos de sonido", ex); } return l;
        }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Valor v); [StructLayout(LayoutKind.Sequential)] struct Clave { public Guid G; public uint P; } [StructLayout(LayoutKind.Sequential)] struct Valor { public ushort Tipo, A, B, C; public IntPtr Dato, Mas; }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] internal interface IEnu2 { [PreserveSig] int EnumAudioEndpoints(int flujo, int estado, out ICol l); [PreserveSig] int GetDefaultAudioEndpoint(int flujo, int papel, out GrabaSonido.IMMDevice d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out GrabaSonido.IMMDevice d); }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] internal interface ICol { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out GrabaSonido.IMMDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev2 { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, out IntPtr o); [PreserveSig] int OpenPropertyStore(int modo, out IProps p); }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IProps { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out Clave k); [PreserveSig] int GetValue(ref Clave k, out Valor v); }
        [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAudioRenderClient { [PreserveSig] int GetBuffer(uint n, out IntPtr d); [PreserveSig] int ReleaseBuffer(uint n, uint marcas); }
    }
    /// oír un micro en directo (o el de siempre, con ""): llega(muestras estéreo a 48 kHz, cuántas), en su propio hilo
    public class Oreja
    {
        /// la hora (QPC, en 100 ns) de la primera muestra del trozo que se está dando
        public long Hora { get; private set; }
        readonly Action<short[], int> llega; readonly string aparato; volatile bool fin; readonly Thread hilo; public volatile string Error = ""; public bool Abierto { get; private set; }
        public Oreja(Action<short[], int> llega, string aparato = "") { this.llega = llega; this.aparato = aparato ?? ""; hilo = new Thread(Bucle) { IsBackground = true, Name = "oreja", Priority = ThreadPriority.AboveNormal }; hilo.Start(); }
        public void Parar() { fin = true; if (Thread.CurrentThread != hilo) hilo.Join(600); }
        void Bucle() { while (!fin) { try { Oir(); Error = ""; } catch (Exception ex) { if (Error == "") App.Log("oreja", ex); Error = ex.Message; } Abierto = false; for (int i = 0; i < 8 && !fin; i++) Thread.Sleep(100); } }
        void Oir()
        {
            var enu = (GrabaSonido.IMMDeviceEnumerator)new GrabaSonido.MMDeviceEnumerator(); GrabaSonido.IMMDevice dev = null; object oCli = null, oCap = null;
            try
            {
                if (aparato == "") Altavoz.Ok(enu.GetDefaultAudioEndpoint(1, 0, out dev)); else Altavoz.Ok(((Altavoz.IEnu2)enu).GetDevice(aparato, out dev)); Altavoz.Ok(dev.GetId(out var id)); var iid = typeof(GrabaSonido.IAudioClient).GUID; Altavoz.Ok(dev.Activate(ref iid, 23, IntPtr.Zero, out oCli)); var cli = (GrabaSonido.IAudioClient)oCli;
                var f = new GrabaSonido.Formato { Tag = 1, Canales = 2, Hz = Altavoz.Hz, BytesSeg = Altavoz.Hz * 4, Bloque = 4, Bits = 16 }; Altavoz.Ok(cli.Initialize(0, 0x80000000 | 0x08000000, 1000000, 0, ref f, IntPtr.Zero)); iid = typeof(GrabaSonido.IAudioCaptureClient).GUID; Altavoz.Ok(cli.GetService(ref iid, out oCap)); var cap = (GrabaSonido.IAudioCaptureClient)oCap; Altavoz.Ok(cli.Start()); Abierto = true; int mira = App.Ahora; var b = new short[Altavoz.Hz];
                while (!fin)
                {
                    Altavoz.Ok(cap.GetNextPacketSize(out uint n)); while (n > 0) { Altavoz.Ok(cap.GetBuffer(out var d, out uint m, out uint marcas, out _, out ulong qpc)); Hora = (marcas & 4) != 0 ? 0 : (long)qpc; if (b.Length < m * 2) b = new short[m * 2]; if ((marcas & 2) != 0) Array.Clear(b, 0, (int)m * 2); else Marshal.Copy(d, b, 0, (int)m * 2); Altavoz.Ok(cap.ReleaseBuffer(m)); llega(b, (int)m); Altavoz.Ok(cap.GetNextPacketSize(out n)); }
                    if (aparato == "" && App.Ahora - mira > 2000) { mira = App.Ahora; Altavoz.Ok(enu.GetDefaultAudioEndpoint(1, 0, out var d2)); try { Altavoz.Ok(d2.GetId(out var i2)); if (i2 != id) return; } finally { Marshal.ReleaseComObject(d2); } } Thread.Sleep(5);
                }
                cli.Stop();
            }
            finally { foreach (var o in new[] { oCap, oCli, dev, enu }) if (o != null) Marshal.ReleaseComObject(o); }
        }
    }
    /// un tubo de sonido entre dos hilos: uno mete y otro saca. Si se llena, se tira lo más viejo
    public class Tubo
    {
        readonly short[] a; int ini, hay; readonly object ll = new object(); public Tubo(int muestras) { a = new short[muestras * 2]; } public int Hay { get { lock (ll) return hay / 2; } } public int Cabe => a.Length / 2;
        public void Meter(short[] b, int n) { lock (ll) { n *= 2; if (n > a.Length) return; int sobra = hay + n - a.Length; if (sobra > 0) { ini = (ini + sobra) % a.Length; hay -= sobra; } int p = (ini + hay) % a.Length, k = Math.Min(n, a.Length - p); Array.Copy(b, 0, a, p, k); Array.Copy(b, k, a, 0, n - k); hay += n; } }
        /// saca n; lo que falte, silencio. Devuelve cuántas había
        public int Sacar(short[] b, int n) { lock (ll) { int q = Math.Min(n * 2, hay), k = Math.Min(q, a.Length - ini); Array.Copy(a, ini, b, 0, k); Array.Copy(a, 0, b, k, q - k); Array.Clear(b, q, n * 2 - q); ini = (ini + q) % a.Length; hay -= q; return q / 2; } }
        public void Vaciar() { lock (ll) hay = ini = 0; }
    }
}
