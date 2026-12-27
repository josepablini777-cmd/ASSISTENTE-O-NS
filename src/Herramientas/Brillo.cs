// =====================================================================
//  BRILLO DE LAS PANTALLAS (27/12/2026, lo eligió el usuario; botón c00lgui:brillo). Una barra por monitor y DÍA / NOCHE.
//  Monitores de fuera: DDC/CI (dxva2.dll), lo mismo que sus botones. Portátiles: el mando de brillo de Windows (\\.\LCD). Lo que no se deja, se dice y no se toca.
//  Hablar con un monitor tarda (40-100 ms) y algunos se atascan si se les manda mucho: todo va por UN hilo, y de cada pantalla solo se manda lo último.
//  Nunca cambia nada solo: solo al mover la barra o pulsar DÍA / NOCHE (o su tecla). Pruebas: Brillo.Falsas = pantallas de mentira.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Brillo
    {
        public class Pantalla { public string Id = "", Nombre = ""; public Rectangle Sitio; public bool Principal, Portatil; public int Min, Max = 100, Ahora = -1; public string Fallo = ""; internal int Monitor; public bool Va => Ahora >= 0; }
        public class Par { public int Dia = -1, Noche = -1; } public class Datos { public bool Noche; public Dictionary<string, Par> P = new Dictionary<string, Par>(); }
        static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("brillo.json"); public static List<Pantalla> L = new List<Pantalla>(); public static List<Pantalla> Falsas; public static readonly List<string> Mandado = new List<string>();
        static readonly object cola = new object(); static readonly Dictionary<string, int> pedido = new Dictionary<string, int>(); static bool trabajando, mirando;

        // ---------- mirar ----------
        public static async Task Mirar() { if (mirando) return; mirando = true; V.Construir(); try { L = Falsas ?? await Task.Run(() => { lock (cerrojo) return Leer(); }); foreach (var p in L.Where(x => x.Va)) if (!D_.P.ContainsKey(p.Id)) D_.P[p.Id] = new Par { Dia = p.Ahora, Noche = Math.Max(5, (int)Math.Round(p.Ahora * 0.4 / 5) * 5) }; } finally { mirando = false; V.Construir(); } }
        static readonly object cerrojo = new object();
        static List<Pantalla> Leer()
        {
            var r = new List<Pantalla>(); var nombres = Nombres(); int n = 0;
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr dc, ref RECT q, IntPtr d) =>
            {
                var i = new INFO { tam = Marshal.SizeOf(typeof(INFO)) }; if (!GetMonitorInfo(h, ref i)) return true; nombres.TryGetValue(i.disp, out var nom);
                var p = new Pantalla { Id = nom.id ?? i.disp, Nombre = string.IsNullOrWhiteSpace(nom.nombre) ? "Pantalla " + (n + 1) : nom.nombre, Portatil = nom.dentro, Principal = (i.flags & 1) != 0, Sitio = Rectangle.FromLTRB(i.mon.L, i.mon.T, i.mon.R, i.mon.B), Monitor = n }; n++; r.Add(p);
                try { if (p.Portatil) { int v = LcdLee(); if (v >= 0) p.Ahora = v; else p.Fallo = "Windows no me deja cambiar el brillo de esta pantalla."; } else ConMonitor(h, f => { for (int vez = 0; vez < 3; vez++) { if (GetMonitorBrightness(f, out uint mi, out uint ah, out uint ma) && ma > mi) { p.Min = (int)mi; p.Max = (int)ma; p.Ahora = (int)Math.Round((ah - mi) * 100.0 / (ma - mi)); return; } Thread.Sleep(80); } p.Fallo = "Esta pantalla no se deja. Mira en sus botones si tiene «DDC/CI» y enciéndelo."; }); } catch (Exception ex) { App.Log("brillo", ex); p.Fallo = "No contesta."; }
                return true;
            }, IntPtr.Zero); return r.OrderBy(p => p.Sitio.X).ToList();
        }
        static void ConMonitor(IntPtr h, Action<IntPtr> hacer) { if (!GetNumberOfPhysicalMonitorsFromHMONITOR(h, out uint c) || c == 0) { hacer(IntPtr.Zero); return; } var f = new FISICO[c]; if (!GetPhysicalMonitorsFromHMONITOR(h, c, f)) { hacer(IntPtr.Zero); return; } try { hacer(f[0].h); } finally { DestroyPhysicalMonitors(c, f); } }

        // ---------- poner ----------
        /// v = 0..100. Vuelve al momento: lo manda el hilo de atrás
        public static void Poner(Pantalla p, int v) { v = Math.Max(0, Math.Min(100, v)); p.Ahora = v; lock (cola) { pedido[p.Id] = v; if (trabajando) return; trabajando = true; } Task.Run(Trabaja); }
        static void Trabaja()
        {
            while (true)
            {
                string id; int v; lock (cola) { if (pedido.Count == 0) { trabajando = false; return; } id = pedido.Keys.First(); v = pedido[id]; pedido.Remove(id); }
                var p = L.FirstOrDefault(x => x.Id == id); if (p == null) continue; if (Falsas != null) { Thread.Sleep(60); lock (Mandado) Mandado.Add(id + "=" + v); continue; }
                bool bien = false; try { lock (cerrojo) { if (p.Portatil) bien = LcdPon(v); else { int n = 0; EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr dc, ref RECT q, IntPtr d) => { var i = new INFO { tam = Marshal.SizeOf(typeof(INFO)) }; if (GetMonitorInfo(h, ref i) && i.mon.L == p.Sitio.X && i.mon.T == p.Sitio.Y) { ConMonitor(h, f => { for (int k = 0; k < 3 && !bien; k++) { bien = SetMonitorBrightness(f, (uint)(p.Min + Math.Round(v / 100.0 * (p.Max - p.Min)))); if (!bien) Thread.Sleep(80); } }); return false; } n++; return true; }, IntPtr.Zero); } } } catch (Exception ex) { App.Log("brillo: poner", ex); }
                if (!bien) V.Di(p.Nombre + " no ha hecho caso. Pulsa VOLVER A MIRAR.", true); Thread.Sleep(50);
            }
        }
        /// DÍA o NOCHE en todas a la vez
        public static void Modo(bool noche) { D_.Noche = noche; foreach (var p in L.Where(x => x.Va)) if (D_.P.TryGetValue(p.Id, out var a)) Poner(p, noche ? a.Noche : a.Dia); Guardar(); V.Di(noche ? "Modo NOCHE. Lo que muevas ahora se queda para la noche." : "Modo DÍA. Lo que muevas ahora se queda para el día."); V.Construir(); }
        public static async void Alternar() { try { if (L.Count == 0) await Mirar(); Modo(!D_.Noche); } catch (Exception ex) { App.Log("brillo: tecla", ex); } }
        static void Movida(Pantalla p, int v) { Poner(p, v); if (!D_.P.TryGetValue(p.Id, out var a)) D_.P[p.Id] = a = new Par { Dia = v, Noche = v }; if (D_.Noche) a.Noche = v; else a.Dia = v; Guardar(); }
        static System.Windows.Forms.Timer luego; static void Guardar() { if (luego == null) { luego = new System.Windows.Forms.Timer { Interval = 600 }; luego.Tick += (s, e) => { luego.Stop(); Almacen.Guardar("brillo.json", D_); }; } luego.Stop(); luego.Start(); }

        // ---------- ventana ----------
        public static readonly Vista V = new Vista("Brillo de las pantallas", 640, 460, Construir) { Pie = () => mirando ? "Mirando tus pantallas…" : "Es el brillo de verdad del monitor, como con sus botones." };
        public static void Mostrar() { V.Mostrar(); V.Hacer(Mirar); } public static void CerrarTodo() { if (luego != null && luego.Enabled) { luego.Stop(); Almacen.Guardar("brillo.json", D_); } V.Cerrar(); }
        static void Construir()
        {
            int y = 8, w = V.Ancho - 24; bool noche = D_.Noche; if (L.Count == 0) { V.T(mirando ? "Mirando tus pantallas…" : "No encuentro ninguna pantalla.", 6, y, w, 24, 11, Vista.Blanco); return; }
            V.B("☀  DÍA", 4, y, 190, 44, () => Modo(false), 12, !noche); V.B("☾  NOCHE", 202, y, 190, 44, () => Modo(true), 12, noche); V.B("VOLVER A MIRAR", 446, y + 8, 146, 28, () => V.Hacer(Mirar), 8.5); y += 58;
            foreach (var p in L)
            {
                var q = p; V.T(p.Nombre + (L.Count > 1 && p.Principal ? "  ·  la principal" : ""), 6, y, w, 20, 11, Color.White, true); y += 24;
                if (!p.Va) { y = V.Parrafo(p.Fallo, 6, y, w, 9.5, Vista.Ambar) + 10; continue; }
                var d = new Deslizador { Text = "", Minimo = 0, Maximo = 100, Paso = 1, Bx = 14, Location = new Point(0, y), Size = new Size(w, 36), BackColor = Tema.F }; d.Poner(p.Ahora); d.Cambia += (s, e) => Movida(q, d.Valor); V.Mete(d); y += 46;
            }
            y = V.Parrafo("Pon una vez cómo te gusta de DÍA y cómo de NOCHE. Luego cambias todas las pantallas con un clic.", 6, y + 4, w, 9.5, Vista.Gris);
            var t = Teclas.Todas.FirstOrDefault(x => x.Clave == "brillo"); if (t != null) V.T(Teclas.Leer(t) == "" ? "Si quieres, ponle una tecla en Ajustes > Teclas." : "Con " + Teclas.Bonita(Teclas.Leer(t)) + " cambias de uno a otro.", 6, y, w, 18, 9.5, Vista.Gris);
        }

        // ---------- Windows ----------
        /// el nombre de cada monitor («AOC C27G42ZE»), por su \\.\DISPLAYn
        static Dictionary<string, (string nombre, string id, bool dentro)> Nombres()
        {
            var r = new Dictionary<string, (string, string, bool)>(); try
            {
                if (GetDisplayConfigBufferSizes(2, out uint np, out uint nm) != 0) return r; var ps = new byte[np * 72]; var ms = new byte[nm * 64]; if (QueryDisplayConfig(2, ref np, ps, ref nm, ms, IntPtr.Zero) != 0) return r;
                for (int i = 0; i < np; i++)
                {
                    int o = i * 72; var f = new byte[84]; Cab(f, 1, 84, ps, o, BitConverter.ToUInt32(ps, o + 8)); if (DisplayConfigGetDeviceInfo(f) != 0) continue; string gdi = Uni(f, 20, 64);
                    var t = new byte[420]; Cab(t, 2, 420, ps, o + 20, BitConverter.ToUInt32(ps, o + 28)); if (DisplayConfigGetDeviceInfo(t) != 0) continue; uint tec = BitConverter.ToUInt32(t, 24); bool dentro = tec == 0x80000000 || tec == 11 || tec == 13; r[gdi] = (dentro ? "Pantalla del portátil" : Uni(t, 36, 128), Uni(t, 164, 256), dentro);
                }
            }
            catch (Exception ex) { App.Log("brillo: nombres", ex); } return r;
        }
        static void Cab(byte[] b, int tipo, int tam, byte[] ps, int adaptador, uint id) { BitConverter.GetBytes(tipo).CopyTo(b, 0); BitConverter.GetBytes(tam).CopyTo(b, 4); Array.Copy(ps, adaptador, b, 8, 8); BitConverter.GetBytes(id).CopyTo(b, 16); }
        static string Uni(byte[] b, int o, int n) { var s = System.Text.Encoding.Unicode.GetString(b, o, n); int f = s.IndexOf('\0'); return f < 0 ? s : s.Substring(0, f); }
        static T Lcd<T>(Func<IntPtr, T> f, T no) { var h = CreateFile(@"\\.\LCD", 0x80000000 | 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h == new IntPtr(-1)) return no; try { return f(h); } finally { CloseHandle(h); } }
        static int LcdLee() => Lcd(h => { var b = new byte[3]; return DeviceIoControl(h, 0x230498, null, 0, b, 3, out _, IntPtr.Zero) ? (SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline ? b[2] : b[1]) : -1; }, -1);
        static bool LcdPon(int v) => Lcd(h => DeviceIoControl(h, 0x23049C, new byte[] { 3, (byte)v, (byte)v }, 3, null, 0, out _, IntPtr.Zero), false);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFO { public int tam; public RECT mon, tra; public int flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string disp; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)] struct FISICO { public IntPtr h; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string n; }
        delegate bool Cada(IntPtr h, IntPtr dc, ref RECT r, IntPtr d);
        [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr r, Cada f, IntPtr d);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr h, ref INFO i);
        [DllImport("dxva2.dll")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr h, out uint n);
        [DllImport("dxva2.dll", CharSet = CharSet.Unicode)] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr h, uint n, [Out] FISICO[] f);
        [DllImport("dxva2.dll", CharSet = CharSet.Unicode)] static extern bool DestroyPhysicalMonitors(uint n, FISICO[] f);
        [DllImport("dxva2.dll")] static extern bool GetMonitorBrightness(IntPtr h, out uint mi, out uint ah, out uint ma);
        [DllImport("dxva2.dll")] static extern bool SetMonitorBrightness(IntPtr h, uint v);
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out uint p, out uint m);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref uint np, [Out] byte[] p, ref uint nm, [Out] byte[] m, IntPtr t);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo([In, Out] byte[] b);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string n, uint a, uint s, IntPtr sa, uint c, uint f, IntPtr t);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(IntPtr h, uint c, byte[] e, int ne, [Out] byte[] s, int ns, out int n, IntPtr o);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    }
}
