// =====================================================================
//  PIEZAS COMUNES de las herramientas que usan un programa de fuera (27/12/2026).
//  Piezas = bajar un archivo grande al disco comprobando su huella, nombres que no pisan nada, correr un programa leyendo sus líneas.
//  Consola = un programa de consola de verdad pero sin ventana (ConPTY de Windows 10+): hay programas que solo dicen por dónde van si creen que hay una pantalla. Lineas() = lo que se vería ahora mismo.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace Exe
{
    public static class Piezas
    {
        /// baja al disco y solo lo deja con su nombre si la huella (SHA-256) es la que toca
        public static async Task Bajar(string url, string sha, string destino, Action<double> va = null, CancellationToken ct = default)
        {
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) throw new Exception("esa dirección no es segura."); Directory.CreateDirectory(Path.GetDirectoryName(destino)); var parte = destino + ".parte";
            for (int vez = 1; ; vez++)
                try
                {
                    System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; using (var h = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }) using (var s256 = SHA256.Create())
                    {
                        h.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "c00lgui/" + EstaVersion.Num); using (var r = await h.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                        {
                            r.EnsureSuccessStatusCode(); long tot = r.Content.Headers.ContentLength ?? 0, n = 0; var d = Path.GetPathRoot(Path.GetFullPath(destino)); if (tot > 0 && new DriveInfo(d).AvailableFreeSpace < tot + (200L << 20)) throw new IOException("not enough space");
                            using (var e = await r.Content.ReadAsStreamAsync().ConfigureAwait(false)) using (var f = File.Create(parte))
                            { var b = new byte[131072]; while (true) { var t = e.ReadAsync(b, 0, b.Length, ct); if (await Task.WhenAny(t, Task.Delay(30000, ct)).ConfigureAwait(false) != t) { ct.ThrowIfCancellationRequested(); throw new TimeoutException("timed out"); } int k = await t.ConfigureAwait(false); if (k == 0) break; f.Write(b, 0, k); s256.TransformBlock(b, 0, k, null, 0); n += k; if (tot > 0) va?.Invoke((double)n / tot); } }
                            s256.TransformFinalBlock(new byte[0], 0, 0); var hu = BitConverter.ToString(s256.Hash).Replace("-", ""); if (!string.Equals(hu, sha, StringComparison.OrdinalIgnoreCase)) throw new Exception("lo que ha llegado no es lo que tenía que ser. Lo he tirado.");
                        }
                    }
                    if (File.Exists(destino)) File.Delete(destino); File.Move(parte, destino); return;
                }
                catch (Exception ex) { try { File.Delete(parte); } catch { } if (ct.IsCancellationRequested || vez >= 3 || ex is IOException && (ex.Message == "not enough space" || ex.HResult == unchecked((int)0x80070070))) throw; await Task.Delay(1500 * vez, ct).ConfigureAwait(false); }
        }
        /// una ruta que no existe todavía: «foto.png», «foto (2).png»…
        public static string Libre(string ruta) { if (!File.Exists(ruta) && !Directory.Exists(ruta)) return ruta; string d = Path.GetDirectoryName(ruta), n = Path.GetFileNameWithoutExtension(ruta), e = Path.GetExtension(ruta); for (int i = 2; ; i++) { var r = Path.Combine(d, n + " (" + i + ")" + e); if (!File.Exists(r) && !Directory.Exists(r)) return r; } }
        /// corre un programa sin ventana. linea = cada línea que escribe (de las dos salidas). Devuelve el código y lo último que ha dicho
        public static async Task<(int cod, string dijo)> Correr(string exe, IEnumerable<string> args, string carpeta, Action<string> linea, CancellationToken ct, ProcessPriorityClass prio = ProcessPriorityClass.BelowNormal)
        {
            var i = new ProcessStartInfo(exe, Util.Args(args)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = carpeta ?? Path.GetTempPath() }; i.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; i.EnvironmentVariables["PYTHONUTF8"] = "1";
            var fin = new Queue<string>(); using (var p = Process.Start(i))
            {
                try { p.PriorityClass = prio; } catch { }
                async Task Lee(StreamReader r) { string l; while ((l = await r.ReadLineAsync().ConfigureAwait(false)) != null) { lock (fin) { if (l.Trim() != "") fin.Enqueue(l.Trim()); while (fin.Count > 12) fin.Dequeue(); } try { linea?.Invoke(l); } catch { } } }
                using (ct.Register(() => { try { p.Kill(); } catch { } })) { await Task.WhenAll(Lee(p.StandardOutput), Lee(p.StandardError)).ConfigureAwait(false); await Task.Run(() => p.WaitForExit()).ConfigureAwait(false); } ct.ThrowIfCancellationRequested(); return (p.ExitCode, string.Join("\n", fin));
            }
        }
    }

    public class Consola : IDisposable
    {
        readonly StringBuilder[] pan; readonly int an, al; int x, y; readonly object cerr = new object(); IntPtr hpc; readonly Process p; readonly FileStream entra, sale; string resto = ""; readonly Decoder dec = Encoding.UTF8.GetDecoder(); bool cerrada;
        public bool Viva { get { try { return !p.HasExited; } catch { return false; } } } public int Codigo { get { try { return p.HasExited ? p.ExitCode : -1; } catch { return -1; } } } public int Pid => p.Id;
        public Action AlPintar;   /* en el hilo que lee: cada vez que cambia lo escrito */ public string[] Lineas() { lock (cerr) return pan.Select(l => l.ToString().TrimEnd()).ToArray(); }

        public Consola(string exe, IEnumerable<string> args, string carpeta, int ancho = 500, int alto = 40)
        {
            an = ancho; al = alto; pan = Enumerable.Range(0, al).Select(_ => new StringBuilder(new string(' ', an))).ToArray();
            if (!CreatePipe(out var ent, out var entMia, IntPtr.Zero, 0) || !CreatePipe(out var salMia, out var sal, IntPtr.Zero, 0)) throw new System.ComponentModel.Win32Exception(); int r = CreatePseudoConsole(new COORD { X = (short)an, Y = (short)al }, ent, sal, 0, out hpc); ent.Dispose(); sal.Dispose(); if (r != 0) throw new System.ComponentModel.Win32Exception(r);
            var si = new STARTUPINFOEX(); si.s.cb = Marshal.SizeOf(si); IntPtr tam = IntPtr.Zero; InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref tam); si.lista = Marshal.AllocHGlobal(tam);
            try
            {
                if (!InitializeProcThreadAttributeList(si.lista, 1, 0, ref tam) || !UpdateProcThreadAttribute(si.lista, 0, (IntPtr)0x20016, hpc, (IntPtr)IntPtr.Size, IntPtr.Zero, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception(); si.s.dwFlags = 0x100;   // que no herede las salidas de c00lgui
                if (!CreateProcess(null, new StringBuilder(Util.Arg(exe) + " " + Util.Args(args)), IntPtr.Zero, IntPtr.Zero, false, 0x80000 | 0x4000, IntPtr.Zero, carpeta, ref si, out var pi)) { var e = new System.ComponentModel.Win32Exception(); ClosePseudoConsole(hpc); throw e; }
                p = Process.GetProcessById(pi.pid); var h = p.Handle; CloseHandle(pi.th); CloseHandle(pi.ph);
            }
            finally { DeleteProcThreadAttributeList(si.lista); Marshal.FreeHGlobal(si.lista); }
            entra = new FileStream(entMia, FileAccess.Write); sale = new FileStream(salMia, FileAccess.Read); var t = new Thread(Leer) { IsBackground = true, Name = "consola" }; t.Start(); Task.Run(() => { try { p.WaitForExit(); Thread.Sleep(150); Cerrar(); } catch { } });
        }
        void Leer() { var b = new byte[16384]; var c = new char[16384]; try { int n; while ((n = sale.Read(b, 0, b.Length)) > 0) { int k = dec.GetChars(b, 0, n, c, 0); lock (cerr) Pinta(resto + new string(c, 0, k)); AlPintar?.Invoke(); } } catch { } }
        static readonly Regex csi = new Regex(@"\G\x1b\[([?>=!]?)([0-9;]*)[ -/]*([@-~])"), osc = new Regex(@"\G\x1b\][^\x07\x1b]*(\x07|\x1b\\)");
        /// lo justo de una terminal: escribir, saltar y borrar. Los colores dan igual
        void Pinta(string t)
        {
            resto = ""; for (int i = 0; i < t.Length; i++)
            {
                char c = t[i]; if (c == '\x1b')
                {
                    var m = csi.Match(t, i); if (m.Success) { if (m.Groups[1].Value == "") Orden(m.Groups[3].Value[0], m.Groups[2].Value); i += m.Length - 1; continue; } m = osc.Match(t, i); if (m.Success) { i += m.Length - 1; continue; }
                    if (t.Length - i < 300 && (i + 1 >= t.Length || t[i + 1] == '[' || t[i + 1] == ']')) { resto = t.Substring(i); return; } i++; continue;
                }
                if (c == '\r') x = 0; else if (c == '\n') Baja(); else if (c == '\b') x = Math.Max(0, x - 1); else if (c >= ' ') { if (x >= an) { x = 0; Baja(); } pan[y][x++] = c; }
            }
        }
        void Baja() { if (y < al - 1) { y++; return; } var z = pan[0]; for (int i = 1; i < al; i++) pan[i - 1] = pan[i]; z.Clear(); z.Append(' ', an); pan[al - 1] = z; }
        void Borra(int f, int de, int a) { for (int i = Math.Max(0, de); i < Math.Min(an, a); i++) pan[f][i] = ' '; }
        void Orden(char q, string a)
        {
            var n = a.Split(';').Select(s => int.TryParse(s, out var v) ? v : 0).ToArray(); int u = Math.Max(1, n[0]); int F(int v) => Math.Max(0, Math.Min(al - 1, v)); int C(int v) => Math.Max(0, Math.Min(an - 1, v));
            switch (q)
            {
                case 'H': case 'f': y = F(u - 1); x = C((n.Length > 1 ? Math.Max(1, n[1]) : 1) - 1); break; case 'A': y = F(y - u); break; case 'B': y = F(y + u); break; case 'C': x = C(x + u); break; case 'D': x = C(x - u); break; case 'E': y = F(y + u); x = 0; break; case 'F': y = F(y - u); x = 0; break; case 'G': x = C(u - 1); break; case 'd': y = F(u - 1); break;
                case 'K': if (n[0] == 0) Borra(y, x, an); else if (n[0] == 1) Borra(y, 0, x + 1); else Borra(y, 0, an); break; case 'X': Borra(y, x, x + u); break;
                case 'J': if (n[0] == 0) { Borra(y, x, an); for (int i = y + 1; i < al; i++) Borra(i, 0, an); } else if (n[0] == 2 || n[0] == 3) for (int i = 0; i < al; i++) Borra(i, 0, an); break;
            }
        }
        /// Ctrl+C, para que recoja sus cosas. Si en 4 s no ha acabado, se cierra
        public async Task Parar() { try { entra.WriteByte(3); entra.Flush(); } catch { } int t = App.Ahora; while (Viva && App.Ahora - t < 4000) await Task.Delay(80).ConfigureAwait(false); if (Viva) try { p.Kill(); } catch { } Cerrar(); }
        void Cerrar() { lock (this) { if (cerrada) return; cerrada = true; } ClosePseudoConsole(hpc); try { entra.Dispose(); } catch { } }
        public void Dispose() { if (Viva) try { p.Kill(); } catch { } Cerrar(); }

        [StructLayout(LayoutKind.Sequential)] struct COORD { public short X, Y; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct STARTUPINFO { public int cb; public string a, b, c; public int dwX, dwY, dwXSize, dwYSize, dwXC, dwYC, dwFill, dwFlags; public short wShow, cb2; public IntPtr r2, hIn, hOut, hErr; }
        [StructLayout(LayoutKind.Sequential)] struct STARTUPINFOEX { public STARTUPINFO s; public IntPtr lista; }
        [StructLayout(LayoutKind.Sequential)] struct PROCINFO { public IntPtr ph, th; public int pid, tid; }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CreatePipe(out SafeFileHandle r, out SafeFileHandle w, IntPtr a, int n);
        [DllImport("kernel32.dll")] static extern int CreatePseudoConsole(COORD c, SafeFileHandle i, SafeFileHandle o, uint f, out IntPtr h);
        [DllImport("kernel32.dll")] static extern void ClosePseudoConsole(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool InitializeProcThreadAttributeList(IntPtr l, int n, int f, ref IntPtr tam);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool UpdateProcThreadAttribute(IntPtr l, uint f, IntPtr a, IntPtr v, IntPtr n, IntPtr p, IntPtr r);
        [DllImport("kernel32.dll")] static extern void DeleteProcThreadAttributeList(IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateProcess(string a, StringBuilder l, IntPtr s, IntPtr t, bool h, uint f, IntPtr e, string d, ref STARTUPINFOEX si, out PROCINFO pi);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    }
}
