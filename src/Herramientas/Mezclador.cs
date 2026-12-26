// =====================================================================
//  VOLUMEN POR APP (26/12/2026; botón c00lgui:volumen). El mezclador de Windows, a mano y con los colores de la skin: una barra por programa que suena.
//  EL JUEGO, QUE SE OIGA = baja todo lo demás a la mitad; COMO ESTABA lo deshace. Windows recuerda el volumen de cada programa, no hace falta guardarlo aquí.
//  Pruebas: Mezclador.Prueba = sesiones de mentira (no toca el sonido de nadie).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static class Mezclador
    {
        public class App_ { public string Nombre = "", Clave = ""; public int Vol; public bool Mudo, Suena; public Image Icono; internal List<int> Pids = new List<int>(); }
        public static List<App_> Prueba; static readonly Dictionary<string, (string n, Image i)> conocidos = new Dictionary<string, (string, Image)>();

        /// los programas con sonido, juntando los que tienen varios procesos (los navegadores)
        public static List<App_> Leer()
        {
            if (Prueba != null) return Prueba; var l = new List<App_>(); Cada((pid, estado, v) =>
            {
                string clave, nom; Image ic = null; if (pid == 0) { clave = nom = "Sonidos de Windows"; }
                else { string r = Ruta(pid); if (r == "") return; clave = r.ToLowerInvariant(); if (!conocidos.TryGetValue(clave, out var c)) { try { nom = FileVersionInfo.GetVersionInfo(r).FileDescription?.Trim(); } catch { nom = ""; } if (string.IsNullOrEmpty(nom) || nom.Length > 40) nom = Path.GetFileNameWithoutExtension(r); try { using (var i = Icon.ExtractAssociatedIcon(r)) ic = i?.ToBitmap(); } catch { } conocidos[clave] = c = (nom, ic); } nom = c.n; ic = c.i; }
                v.GetMasterVolume(out float x); v.GetMute(out bool m); var a = l.FirstOrDefault(q => q.Clave == clave); if (a == null) l.Add(a = new App_ { Nombre = nom, Clave = clave, Icono = ic, Vol = (int)Math.Round(x * 100), Mudo = m }); a.Pids.Add(pid); a.Suena |= estado == 1;
            });
            return l.OrderBy(a => a.Clave == "Sonidos de Windows").ThenBy(a => a.Nombre).ToList();
        }
        public static void Poner(string clave, int? vol, bool? mudo)
        {
            if (Prueba != null) { var a = Prueba.First(x => x.Clave == clave); if (vol != null) a.Vol = vol.Value; if (mudo != null) a.Mudo = mudo.Value; return; }
            var g = Guid.Empty; Cada((pid, e, v) => { if ((pid == 0 ? "Sonidos de Windows" : Ruta(pid).ToLowerInvariant()) != clave) return; if (vol != null) v.SetMasterVolume(Math.Max(0, Math.Min(100, vol.Value)) / 100f, ref g); if (mudo != null) v.SetMute(mudo.Value, ref g); });
        }
        static void Cada(Action<int, int, ISimpleAudioVolume> h)
        {
            object e = null, o = null; GrabaSonido.IMMDevice d = null; IAudioSessionEnumerator l = null;
            try
            {
                e = new GrabaSonido.MMDeviceEnumerator(); if (((GrabaSonido.IMMDeviceEnumerator)e).GetDefaultAudioEndpoint(0, 1, out d) < 0) return; var iid = typeof(IAudioSessionManager2).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out o) < 0) return; if (((IAudioSessionManager2)o).GetSessionEnumerator(out l) < 0) return; l.GetCount(out int n);
                for (int i = 0; i < n; i++) { if (l.GetSession(i, out var s) < 0 || s == null) continue; try { int est = 0, pid = 0; s.GetState(out est); if (est == 2) continue; s.GetProcessId(out pid); if (s.IsSystemSoundsSession() == 0) pid = 0; else if (pid == 0) continue; h(pid, est, (ISimpleAudioVolume)s); } catch (Exception ex) { App.Log("mezclador", ex); } finally { Marshal.ReleaseComObject(s); } }
            }
            catch (Exception ex) { App.Log("mezclador", ex); }
            finally { foreach (var x in new object[] { l, o, d, e }) if (x != null) Marshal.ReleaseComObject(x); }
        }
        static string Ruta(int pid) { var h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return ""; try { var sb = new System.Text.StringBuilder(600); int n = 600; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : ""; } finally { CloseHandle(h); } }

        // ---------- el juego, que se oiga ----------
        static Dictionary<string, int> antes; public static bool Bajados => antes != null; public static Func<string> PruebaJuego;
        static string Juego(List<App_> l) { if (PruebaJuego != null) return PruebaJuego(); var pid = Clips.PidJuego; if (pid == 0) return null; var r = Ruta(pid).ToLowerInvariant(); return l.Any(a => a.Clave == r) ? r : null; }
        static string dicho = "";
        public static void Destacar()
        {
            if (antes != null) { foreach (var p in antes) Poner(p.Key, p.Value, null); antes = null; dicho = "Hecho: cada uno como estaba."; Refrescar(true); return; }
            var l = Leer(); var j = Juego(l); if (j == null) { dicho = "No veo ningún juego abierto con sonido."; Refrescar(true); return; } antes = new Dictionary<string, int>(); foreach (var a in l.Where(a => a.Clave != j)) { antes[a.Clave] = a.Vol; Poner(a.Clave, a.Vol / 2, null); } dicho = "Lo demás, a la mitad. Púlsalo otra vez para dejarlo como estaba."; Refrescar(true);
        }

        const int MW = 500, FILA = 52; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel hoja; static Timer reloj; static string firma = ""; static Button bJuego; static Deslizador todo;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; dicho = ""; firma = ""; var f = VentanaHerr.Nueva("Volumen por app", MW, 470, Pinta, () => saliendo); todo = new Deslizador { Text = "Todo el PC", Bx = 150, Paso = 1, Location = new Point(16, 56), Size = new Size(MW - 32, 38), BackColor = Tema.F }; todo.Cambia += (s, e) => { if (Prueba == null) VolumenPc.Valor = todo.Valor; }; f.Controls.Add(todo);
                hoja = VentanaHerr.Zona(16, 104, MW - 32, 280); f.Controls.Add(hoja); bJuego = HBoton.Nuevo("", 16, 396, 240, 32, Destacar, 9); f.Controls.Add(bJuego);
                reloj = new Timer { Interval = 1500 }; reloj.Tick += (s, e) => { if (f.Visible && (Control.MouseButtons & MouseButtons.Left) == 0) Refrescar(false); }; f.VisibleChanged += (s, e) => { if (reloj == null) return; if (f.Visible) reloj.Start(); else reloj.Stop(); }; f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; hoja = null; reloj?.Dispose(); reloj = null; } }; Ventana = f; VentanaHerr.Colocar(f);
            }
            firma = ""; Refrescar(true); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        static void Refrescar(bool pinta)
        {
            if (Ventana == null || Ventana.IsDisposed || hoja == null) return; bJuego.Text = Bajados ? "DEJARLO COMO ESTABA" : "EL JUEGO, QUE SE OIGA"; HBoton.Marcar(bJuego, Bajados); if (pinta) Ventana.Invalidate(); if (Prueba == null) { int v = VolumenPc.Valor; if (v >= 0) todo.Poner(v); } var l = Leer(); var fi = string.Join("|", l.Select(a => a.Clave));
            if (fi == firma) { foreach (Control c in hoja.Controls) if (c.Tag is string k && l.FirstOrDefault(a => a.Clave == k) is App_ a) { if (c is Deslizador d) { if (d.Valor != a.Vol) d.Poner(a.Vol); var ex = a.Mudo ? "silenciado" : a.Suena ? "sonando" : ""; if (d.Explica != ex) { d.Explica = ex; d.Invalidate(); } } else if (c is Button b) { b.Text = a.Mudo ? "SIN VOZ" : "CALLAR"; HBoton.Marcar(b, a.Mudo); } } return; }
            firma = fi; VentanaHerr.Vaciar(hoja); int y = 0; if (l.Count == 0) hoja.Controls.Add(VentanaHerr.Texto("Ahora no hay ningún programa con sonido.", 4, 8, 420, 20, 9.5, VentanaHerr.Gris));
            foreach (var a in l)
            {
                var k = a.Clave; hoja.Controls.Add(new PictureBox { Image = a.Icono == null ? null : new Bitmap(a.Icono), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(2, y + 6), Size = new Size(26, 26), BackColor = Tema.F }); var d = new Deslizador { Text = a.Nombre, Explica = a.Mudo ? "silenciado" : a.Suena ? "sonando" : "", Bx = 150, Tag = k, Location = new Point(36, y + 2), Size = new Size(MW - 32 - 36 - 90, 38), BackColor = Tema.F }; d.Poner(a.Vol); d.Cambia += (s, e) => Poner(k, d.Valor, d.Valor > 0 ? false : (bool?)null); hoja.Controls.Add(d);
                Button b = null; b = HBoton.Nuevo(a.Mudo ? "SIN VOZ" : "CALLAR", MW - 32 - 88, y + 8, 70, 25, () => { bool m = Leer().FirstOrDefault(x => x.Clave == k)?.Mudo ?? false; Poner(k, null, !m); Refrescar(false); }, 8); b.Tag = k; HBoton.Marcar(b, a.Mudo); hoja.Controls.Add(b); y += FILA;
            }
            VentanaHerr.EscalarNuevos(hoja);
        }
        static void Pinta(Graphics g) { using (var fp = G.FntP("Arial", 8.5)) using (var gr = new SolidBrush(VentanaHerr.Gris)) g.DrawString(dicho != "" ? dicho : "Windows se acuerda del volumen de cada uno. Un programa sale aquí cuando ha sonado.", fp, gr, 14, 440); }
        public static void CerrarTodo() { reloj?.Stop(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, int pid); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, System.Text.StringBuilder s, ref int n);
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionManager2 { [PreserveSig] int A(IntPtr g, int f, out IntPtr c); [PreserveSig] int B(IntPtr g, int f, out IntPtr v); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator l); }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, out IAudioSessionControl2 s); }
        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionControl2 { [PreserveSig] int GetState(out int e); [PreserveSig] int A(out IntPtr s); [PreserveSig] int B(IntPtr s, ref Guid g); [PreserveSig] int C(out IntPtr s); [PreserveSig] int D(IntPtr s, ref Guid g); [PreserveSig] int E(out Guid g); [PreserveSig] int F(ref Guid g, ref Guid c); [PreserveSig] int H(IntPtr n); [PreserveSig] int I(IntPtr n); [PreserveSig] int J(out IntPtr s); [PreserveSig] int K(out IntPtr s); [PreserveSig] int GetProcessId(out int pid); [PreserveSig] int IsSystemSoundsSession(); }
        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISimpleAudioVolume { [PreserveSig] int SetMasterVolume(float v, ref Guid g); [PreserveSig] int GetMasterVolume(out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    }
}
