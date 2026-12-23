// =====================================================================
//  LUCES: el color de la skin (o uno fijo) en las luces LED de los periféricos. Apagado de serie (LucesActivo). Ajustes > Luces.
//  Cómo se llega a cada aparato (Buscar):
//   - Ratones con chip INSTANT (30FA:xxxx): 8 bytes por HID, sin drivers ni administrador. Probado con el ratón del usuario (30FA:1440).
//   - Teclados y ratones con «Iluminación dinámica» de Windows (HID LampArray, página 0x59): un estándar, da igual la marca.
//   - OpenRGB, si la persona lo tiene abierto con su servidor (127.0.0.1:6742): miles de aparatos. Ese no se abre solo:
//     al buscar aparatos ESCRIBE en la placa base (le puede cambiar las luces) y en placas MSI eso fue peligroso.
//     Placa, RAM y gráfica salen en la lista pero apagadas (Delicada): hay que marcarlas.
//   - Lo mismo sin instalar nada aparte: la extensión «Luces de más marcas» (LucesMotor.cs), un OpenRGB escondido que solo puede mirar teclados, ratones y cascos.
//   - iCUE (Corsair: su RAM, ventiladores, teclados...), si está instalado y abierto: con su kit oficial, que se baja de su GitHub con huella fija (ICue).
//     El de MSI (Mystic Light) no se usa: pide ser administrador siempre.
//   - Teclados sin color que se puede cambiar: la luz se enciende con Bloq Despl (LucesTecla).
//  REGLAS: a un aparato que no se reconoce no se le manda NADA (ni para probar). Solo se manda cuando cambia el color: nada de animaciones
//  ni seguir la música (no se sabe si estos chips guardan el color en una memoria que se gasta, y así tampoco hay destellos).
//  Las luces de verdad solo se tocan si DeVerdad = true (lo pone Programa.Main): ninguna prueba puede cambiarlas sin querer.
//  Todo va en un hilo aparte. En pruebas: EXE_LUCES_PRUEBA=1 (aparatos de mentira, se apunta en Apuntado) y EXE_LUCES_PUERTO (OpenRGB de mentira).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace Exe
{
    public static class Luces
    {
        public class Luz { public string Id = "", Nombre = "", Tipo = "", Via = ""; public bool Delicada; internal Func<Color, bool> Poner; internal Action Soltar; internal Func<bool> Arco; }
        /// lo último que se encontró (se cambia entera: se puede leer desde cualquier hilo)
        public static volatile List<Luz> Lista = new List<Luz>();
        public static volatile bool Buscado, Buscando;
        public static event Action Cambio; public static bool DeVerdad;
        public static readonly List<string> Apuntado = new List<string>();
        static bool Prueba => Environment.GetEnvironmentVariable("EXE_LUCES_PRUEBA") == "1";

        // ---------- colores con nombre ----------
        public static readonly (string nombre, string re, Color color)[] Colores =
        {
            ("rojo", @"roj[oa]s?", Color.FromArgb(255, 0, 0)), ("naranja", @"naranjas?", Color.FromArgb(255, 80, 0)), ("amarillo", @"amarill[oa]s?|dorad[oa]s?", Color.FromArgb(255, 190, 0)), ("verde", @"verdes?", Color.FromArgb(0, 255, 0)),
            ("turquesa", @"turquesas?|cian|celestes?|cyan", Color.FromArgb(0, 255, 220)), ("azul", @"azul(es)?", Color.FromArgb(0, 0, 255)), ("morado", @"morad[oa]s?|violetas?|lilas?|p[uú]rpuras?", Color.FromArgb(150, 0, 255)), ("rosa", @"rosas?|fucsias?|magentas?", Color.FromArgb(255, 0, 120)),
            ("blanco", @"blanc[oa]s?", Color.FromArgb(255, 255, 255)), ("negro", @"negr[oa]s?|apaga(das?|dos?|r|las)?|quita(r|las)?", Color.FromArgb(0, 0, 0)),
        };
        public static string Hexa(Color c) => $"{c.R:X2}{c.G:X2}{c.B:X2}";
        public static Color DeHexa(string t) => Regex.IsMatch(t ?? "", "^[0-9A-Fa-f]{6}$") ? Color.FromArgb(Convert.ToInt32(t.Substring(0, 2), 16), Convert.ToInt32(t.Substring(2, 2), 16), Convert.ToInt32(t.Substring(4, 2), 16)) : Color.FromArgb(255, 0, 0);
        /// el acento de la skin, más vivo: en un LED los colores claros se ven blancos
        public static Color DeSkin()
        {
            var c = Tema.TC(255); int mn = (int)(Math.Min(c.R, Math.Min(c.G, c.B)) * 0.8), mx = Math.Max(c.R, Math.Max(c.G, c.B)) - mn; if (mx < 40) return Color.White;
            return Color.FromArgb((c.R - mn) * 255 / mx, (c.G - mn) * 255 / mx, (c.B - mn) * 255 / mx);
        }
        /// «arcoíris»: no es un color, es que cada aparato ponga el suyo
        public static readonly Color ElArco = Color.FromArgb(0, 1, 2, 3);
        /// n colores repartidos por el arcoíris (0..1)
        internal static Color DeArco(double p) { double h = (p % 1 + 1) % 1 * 6; int f = (int)(255 * (h - Math.Floor(h))); switch ((int)h) { case 0: return Color.FromArgb(255, f, 0); case 1: return Color.FromArgb(255 - f, 255, 0); case 2: return Color.FromArgb(0, 255, f); case 3: return Color.FromArgb(0, 255 - f, 255); case 4: return Color.FromArgb(f, 0, 255); default: return Color.FromArgb(255, 0, 255 - f); } }
        public static Color Toca => toque ?? Suyo; static Color? toque; static int toqueEra; static System.Threading.Timer toqueFin;
        /// las luces reaccionan a algo (un clip guardado, un juego gratis...): un color unos segundos y vuelta. Solo 2 envíos y como mucho una vez cada 10 s:
        /// nada de parpadeos. Si la persona las tiene apagadas (negro), no se encienden
        public static void Reaccion(Color c, int ms = 2500)
        {
            var a = App.Aj; var s = Suyo; if (!a.LucesActivo || !a.LucesReacciona || a.Epilepsia || s.A != 0 && s.R + s.G + s.B == 0 || toqueEra != 0 && unchecked(Environment.TickCount - toqueEra) < 10000) return;
            if (s.A != 0 && Math.Abs(s.R - c.R) + Math.Abs(s.G - c.G) + Math.Abs(s.B - c.B) < 160) c = s.R + s.G + s.B > 600 ? Color.FromArgb(0, 80, 255) : Color.White;   // se parece al que ya hay: no se notaría
            toqueEra = Environment.TickCount | 1; toque = c; Aplicar(); toqueFin?.Dispose(); toqueFin = new System.Threading.Timer(_ => { toque = null; try { var p = App.Panel; if (p != null && !p.IsDisposed && p.IsHandleCreated) p.BeginInvoke((Action)(() => Aplicar())); else Aplicar(); } catch (InvalidOperationException) { } }, null, ms, Timeout.Infinite);
        }
        static Color Suyo => App.Aj.LucesModo == "arco" ? ElArco : App.Aj.LucesModo == "fijo" ? DeHexa(App.Aj.LucesColor) : DeSkin();

        // ---------- qué aparatos sí ----------
        static HashSet<string> Conjunto(string t) => new HashSet<string>((t ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
        public static bool Usa(Luz l) => l.Delicada ? Conjunto(App.Aj.LucesSi).Contains(l.Id) : !Conjunto(App.Aj.LucesNo).Contains(l.Id);
        public static void Usar(Luz l, bool si)
        {
            if (l.Delicada) { var s = Conjunto(App.Aj.LucesSi); if (si) s.Add(l.Id); else s.Remove(l.Id); App.Aj.LucesSi = string.Join("|", s); }
            else { var s = Conjunto(App.Aj.LucesNo); if (si) s.Remove(l.Id); else s.Add(l.Id); App.Aj.LucesNo = string.Join("|", s); }
            App.Aj.Guardar(); Aplicar();
        }

        // ---------- el hilo ----------
        static Thread hilo; static readonly AutoResetEvent timbre = new AutoResetEvent(false); static readonly object llave = new object();
        static Color? pide; static bool pideBuscar, pideTodo, pideSoltar; static readonly Dictionary<string, Color> puesto = new Dictionary<string, Color>();
        static void Llamar()
        {
            lock (llave) if (hilo == null) { hilo = new Thread(Bucle) { IsBackground = true, Name = "Luces", Priority = ThreadPriority.BelowNormal }; hilo.Start(); }
            timbre.Set();
        }
        public static void AlArrancar() { if (App.Aj.LucesActivo) Aplicar(); }
        /// pone el color que toca. todo = aunque ya estuviera puesto
        public static void Aplicar(bool todo = false)
        {
            if (!App.Aj.LucesActivo) { lock (llave) { if (pide == null) return; pide = null; pideSoltar = true; } if (bloqMio) { bloqMio = false; BloqPuesto = false; } Llamar(); return; }
            var c = Toca; lock (llave) { pide = c; pideTodo |= todo; pideSoltar = false; }
            // el teclado sin colores: encendido, o apagado si toca negro. Solo cuando cambia (la tecla la puede pulsar la persona)
            bool? b = App.Aj.LucesTecla ? c.R + c.G + c.B > 0 : (bool?)null; if (b == null) { if (bloqMio) BloqPuesto = false; bloqMio = false; bloqAntes = null; } else if (b != bloqAntes || todo) { bloqAntes = b; bloqMio = true; BloqPuesto = b.Value; }
            Llamar();
        }
        public static void BuscarOtraVez() { LucesMotor.OtraVez(); lock (llave) pideBuscar = true; Buscando = true; Llamar(); }
        /// se acaba de instalar la extensión: mirar otra vez si ya se había mirado
        internal static void BuscarSiHaceFalta() { if (App.Aj.LucesActivo || Buscado) BuscarOtraVez(); }
        static string huella = ""; static bool bloqMio; static bool? bloqAntes;
        static void Bucle()
        {
            while (true)
            {
                // cada 15 s se mira si han enchufado o quitado algo (un ratón que se reenchufa vuelve con sus luces de fábrica)
                bool llaman = timbre.WaitOne(App.Aj.LucesActivo ? 15000 : Timeout.Infinite), miro = false;
                try
                {
                    Color? c; bool buscar, todo, soltar; lock (llave) { c = pide; buscar = pideBuscar; todo = pideTodo; soltar = pideSoltar; pideBuscar = pideTodo = pideSoltar = false; }
                    if (soltar) { foreach (var l in Lista.Where(l => puesto.ContainsKey(l.Id))) try { l.Soltar?.Invoke(); } catch (Exception ex) { App.Log("luces soltar", ex); } puesto.Clear(); }
                    if (!llaman && c == null) continue;
                    var h = Huella(); if (h != huella || !Buscado) buscar = true;
                    if (buscar) { miro = true; Buscando = true; var antes = huella; huella = h; Lista = Buscar(); Buscado = true; Buscando = LucesMotor.HaceFalta; if (h != antes) puesto.Clear(); else foreach (var k in puesto.Keys.Where(k => Lista.All(l => l.Id != k)).ToList()) puesto.Remove(k); Avisar(); }
                    if (c == null || !App.Aj.LucesActivo) continue;
                    foreach (var l in Lista.Where(l => !Usa(l) && puesto.ContainsKey(l.Id)).ToList()) { puesto.Remove(l.Id); l.Soltar?.Invoke(); }
                    foreach (var l in Lista.Where(Usa))
                    {
                        if (!todo && puesto.TryGetValue(l.Id, out var ya) && ya.ToArgb() == c.Value.ToArgb()) continue;
                        if (c.Value.A == 0 ? l.Arco != null && l.Arco() : l.Poner(c.Value)) puesto[l.Id] = c.Value; else puesto.Remove(l.Id);
                    }
                }
                catch (Exception ex) { Buscando = false; App.Log("luces", ex); }
                // la extensión (OpenRGB escondido): primero lo de arriba, que es rápido, y luego se abre y se vuelve a mirar. Sin las luces activas solo se abre para mirar
                finally
                {
                    try
                    {
                        if (LucesMotor.HaceFalta && (miro || App.Aj.LucesActivo)) { Buscando = true; if (LucesMotor.Abrir()) OpenRgb.Quieto(); lock (llave) pideBuscar = true; timbre.Set(); }
                        else if (!App.Aj.LucesActivo && LucesMotor.Vivo) LucesMotor.Parar();
                    }
                    catch (Exception ex) { Buscando = false; App.Log("luces motor", ex); }
                }
            }
        }
        static void Avisar() { try { var p = App.Panel; if (p != null && !p.IsDisposed && p.IsHandleCreated) p.BeginInvoke((Action)(() => Cambio?.Invoke())); } catch { } }
        /// espera a que acabe de buscar (para cuando se pide hablando)
        public static async Task<List<Luz>> YaBuscado() { if (!Buscado) BuscarOtraVez(); for (int i = 0; i < (LucesMotor.Hay ? 250 : 60) && (!Buscado || Buscando); i++) await Task.Delay(100); return Lista; }

        static string Huella() => Prueba ? "prueba " + Puerto + ICue.Estado() : !DeVerdad ? "" : string.Join(";", Hid.Rutas().Where(r => r.Contains("vid_")).OrderBy(x => x)) + (OpenRgb.Abierto ? " orgb" + OpenRgb.Cuantos() : "") + ICue.Estado();
        static List<Luz> Buscar()
        {
            var l = new List<Luz>();
            if (Prueba) { foreach (var (id, n, t) in new[] { ("p1", "Ratón de prueba", "ratón"), ("p2", "Teclado de prueba", "teclado") }) l.Add(new Luz { Id = id, Nombre = n, Tipo = t, Via = "prueba", Poner = c => { lock (Apuntado) Apuntado.Add(id + " " + Hexa(c)); return true; }, Soltar = () => { lock (Apuntado) Apuntado.Add(id + " suelta"); }, Arco = () => { lock (Apuntado) Apuntado.Add(id + " arco"); return true; } }); }
            else if (DeVerdad) foreach (var r in Hid.Rutas()) try { var x = Instant.Es(r) ?? LampArray.Es(r); if (x != null) l.Add(x); } catch (Exception ex) { App.Log("luces buscar", ex); }
            if (OpenRgb.Abierto) try { { var ya = new HashSet<string>(l.Select(y => Aparato(y.Id)).Where(y => y != "")); l.AddRange(OpenRgb.Aparatos().Where(x => !ya.Contains(Aparato(x.Id)))); } } catch (Exception ex) { App.Log("luces openrgb", ex); }
            try { var cs = ICue.Aparatos().ToList(); if (cs.Count > 0) l.RemoveAll(x => x.Via == "OpenRGB" && x.Nombre.StartsWith("Corsair")); l.AddRange(cs); } catch (Exception ex) { App.Log("luces icue", ex); }
            foreach (var g in l.GroupBy(x => x.Id).Where(g => g.Count() > 1)) { int n = 1; foreach (var x in g.Skip(1).ToList()) x.Id += "#" + ++n; }   // dos aparatos iguales
            return l;
        }
        static string Aparato(string id) => Regex.Match(id, @"vid_\w{4}&pid_\w{4}", RegexOptions.IgnoreCase).Value.ToLowerInvariant();   // el mismo aparato por dos caminos: gana el directo
        internal static int Puerto => int.TryParse(Environment.GetEnvironmentVariable("EXE_LUCES_PUERTO"), out var p) ? p : !DeVerdad ? 0 : LucesMotor.Puerto is int m && m > 0 ? m : 6742;

        // ---------- pedirlo hablando (la voz y la charla) ----------
        /// que = un color, "skin", "suelta" (que vayan solas) o vacío. bien = si se ha podido; el texto, para la persona
        public static async Task<(bool bien, string texto)> Pedir(string que)
        {
            var q = Voz.Limpia(que); var a = App.Aj; (string nombre, string re, Color color) col = default;
            if (Regex.IsMatch(q, @"\b(suelt|sol[ao]s|normal|de f[aá]brica|dej)")) { if (!a.LucesActivo) return (true, "Las luces ya iban solas"); a.LucesActivo = false; a.Guardar(); Aplicar(); return (true, "Las luces van solas otra vez"); }
            bool arco = Regex.IsMatch(q, @"arco ?[ií]ris|colores|rgb|gamer"); bool skin = !arco && Regex.IsMatch(q, @"skin|personaje|panel|a juego|\btuy[oa]s?\b|\btu color");
            if (!skin && !arco && q != "") { col = Colores.FirstOrDefault(x => Regex.IsMatch(q, @"\b(" + x.re + @")\b")); if (col.nombre == null) return (false, "Ese color de luces no lo tengo: " + que); }
            var l = await YaBuscado(); if (!l.Any(Usa) && !a.LucesTecla) return (false, "No encuentro luces que pueda cambiar. Mira en Ajustes, en Luces");
            a.LucesActivo = true; if (arco) a.LucesModo = "arco"; else if (skin) a.LucesModo = "skin"; else if (col.nombre != null) { a.LucesModo = "fijo"; a.LucesColor = Hexa(col.color); } a.Guardar(); Aplicar(true);
            return (true, a.LucesModo == "arco" ? "Luces de arcoíris" : a.LucesModo == "skin" ? "Luces del color de " + App.Panel?.SkinNombre : col.nombre == "negro" ? "Luces apagadas" : col.nombre != null ? "Luces: " + col.nombre : "Luces puestas");
        }

        // ---------- la luz de los teclados sin color: Bloq Despl ----------
        [DllImport("user32.dll")] static extern short GetKeyState(int k);
        [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
        const int ScrollLock = 0x91;
        public static bool BloqPuesto { get => (GetKeyState(ScrollLock) & 1) != 0; set { if (Prueba) { lock (Apuntado) Apuntado.Add("bloq " + value); return; } if (!DeVerdad || value == BloqPuesto) return; keybd_event(ScrollLock, 0x46, 0, UIntPtr.Zero); keybd_event(ScrollLock, 0x46, 2, UIntPtr.Zero); } }

        // ================= HID a pelo =================
        internal static class Hid
        {
            [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
            [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
            [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
            [DllImport("hid.dll", CharSet = CharSet.Unicode)] static extern bool HidD_GetProductString(SafeFileHandle h, StringBuilder b, int n);
            [DllImport("hid.dll")] public static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
            [DllImport("hid.dll")] public static extern bool HidD_FreePreparsedData(IntPtr p);
            [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, [Out] ushort[] c);
            [DllImport("hid.dll")] public static extern int HidP_GetValueCaps(int tipo, [Out] byte[] c, ref ushort n, IntPtr p);
            [DllImport("hid.dll")] public static extern int HidP_SetUsageValue(int tipo, ushort pag, ushort link, ushort uso, uint v, IntPtr p, byte[] r, uint n);
            [DllImport("hid.dll")] public static extern int HidP_GetUsageValue(int tipo, ushort pag, ushort link, ushort uso, out uint v, IntPtr p, byte[] r, uint n);
            [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, int f);
            [StructLayout(LayoutKind.Sequential)] struct Inter { public int cb; public Guid g; public int f; public IntPtr r; }
            [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref Inter x);
            [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref Inter x, IntPtr b, int n, out int need, IntPtr d);
            [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string p, uint a, uint s, IntPtr q, uint c, uint f, IntPtr t);

            public static List<string> Rutas()
            {
                var l = new List<string>(); HidD_GetHidGuid(out var g); var s = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12); if (s == new IntPtr(-1)) return l;
                try
                {
                    for (int i = 0; ; i++)
                    {
                        var x = new Inter(); x.cb = Marshal.SizeOf(typeof(Inter)); if (!SetupDiEnumDeviceInterfaces(s, IntPtr.Zero, ref g, i, ref x)) break;
                        SetupDiGetDeviceInterfaceDetail(s, ref x, IntPtr.Zero, 0, out int n, IntPtr.Zero); if (n <= 0) continue; var b = Marshal.AllocHGlobal(n);
                        try { Marshal.WriteInt32(b, IntPtr.Size == 8 ? 8 : 6); if (SetupDiGetDeviceInterfaceDetail(s, ref x, b, n, out n, IntPtr.Zero)) l.Add(Marshal.PtrToStringUni(b + 4).ToLowerInvariant()); } finally { Marshal.FreeHGlobal(b); }
                    }
                }
                finally { SetupDiDestroyDeviceInfoList(s); }
                return l;
            }
            /// escribir = false: solo se le pregunta qué es (no toca nada)
            public static SafeFileHandle Abrir(string ruta, bool escribir) => CreateFile(ruta, escribir ? 0xC0000000 : 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            /// (página, uso, bytes del informe de características)
            public static (int pag, int uso, int feat) Que(SafeFileHandle h) { if (!HidD_GetPreparsedData(h, out var p)) return (0, 0, 0); try { var c = new ushort[32]; HidP_GetCaps(p, c); return (c[1], c[0], c[4]); } finally { HidD_FreePreparsedData(p); } }
            public static string Nombre(SafeFileHandle h) { var b = new StringBuilder(128); return HidD_GetProductString(h, b, 256) ? b.ToString().Trim() : ""; }
        }

        // ---------- ratones con chip INSTANT (el mismo en varias marcas baratas). Informe 7, 8 bytes: 13 = modo, 14 = color (4 bits por canal, al revés: 0 = a tope) ----------
        static class Instant
        {
            static readonly Regex Conocidos = new Regex(@"vid_30fa&pid_(1030|1040|1440|1540)&mi_01");
            public static Luz Es(string ruta)
            {
                if (!Conocidos.IsMatch(ruta)) return null;
                using (var h = Hid.Abrir(ruta, false)) { if (h.IsInvalid || Hid.Que(h) != (0xFF01, 1, 8)) return null; }
                return new Luz { Id = "hid:" + Regex.Match(ruta, @"vid_\w+&pid_\w+").Value, Nombre = "Ratón gaming USB", Tipo = "ratón", Via = "directo", Poner = c => Poner(ruta, c), Soltar = () => Efecto(ruta, 6), Arco = () => Efecto(ruta, App.Aj.Epilepsia ? 6 : 7) };
            }
            /// efectos del propio ratón: 6 = va pasando despacio por todos los colores; 7 = onda de arcoíris
            static bool Efecto(string ruta, int modo) { using (var h = Hid.Abrir(ruta, true)) return !h.IsInvalid && Hid.Que(h) == (0xFF01, 1, 8) && Hid.HidD_SetFeature(h, new byte[] { 7, 0x13, 0xFF, (byte)(modo << 4 | 2), 0x0B, 0x08, 0, 0 }, 8); }
            static bool Poner(string ruta, Color c)
            {
                using (var h = Hid.Abrir(ruta, true))
                {
                    if (h.IsInvalid || Hid.Que(h) != (0xFF01, 1, 8)) return false;
                    bool M(params byte[] b) => Hid.HidD_SetFeature(h, b, 8);
                    if (!M(7, 0x13, 0xFF, 0xA0, 0x0B, 0x08, 0, 0)) return false; int r = 15 - c.R / 16, g = 15 - c.G / 16, a = 15 - c.B / 16;
                    for (int i = 0; i <= 10; i += 2) if (!M(7, 0x14, (byte)(i << 4 | g), (byte)(r << 4 | a), 0, 0, 0, 0)) return false;   // uno por cada velocidad (DPI) del ratón
                    return true;
                }
            }
        }

        // ---------- «Iluminación dinámica» de Windows: HID Lighting And Illumination, página 0x59 ----------
        static class LampArray
        {
            const ushort Pag = 0x59; const int Feature = 2;
            public static Luz Es(string ruta)
            {
                using (var h = Hid.Abrir(ruta, false))
                {
                    if (h.IsInvalid) return null; var (p, u, _) = Hid.Que(h); if (p != Pag || u != 1) return null; var n = Hid.Nombre(h); var tipo = "";
                    try { using (var e = Hid.Abrir(ruta, true)) if (!e.IsInvalid) tipo = Con(e, (pp, us, largo) => Leer(e, pp, us, largo, 7) is uint k ? k == 1 ? "teclado" : k == 2 ? "ratón" : k == 3 ? "mando" : k == 5 ? "escena" : "" : ""); } catch { }
                    return new Luz { Id = "lamp:" + Regex.Match(ruta, @"vid_\w+&pid_\w+").Value, Nombre = n != "" ? n : "Luces compatibles con Windows", Tipo = tipo, Via = "Windows", Poner = c => Poner(ruta, c), Soltar = () => { using (var e = Hid.Abrir(ruta, true)) if (!e.IsInvalid) Con(e, (pp, us, largo) => Solo(e, pp, us, largo, true)); }, Arco = () => { using (var e = Hid.Abrir(ruta, true)) return !e.IsInvalid && Con(e, (pp, us, largo) => Solo(e, pp, us, largo, true)); } };   // su propio efecto suele ser un arcoíris
                }
            }
            static T Con<T>(SafeFileHandle h, Func<IntPtr, Dictionary<int, (byte id, ushort link, int max)>, int, T> f)
            {
                if (!Hid.HidD_GetPreparsedData(h, out var pp)) return default(T);
                try
                {
                    ushort n = 200; var b = new byte[72 * n]; var d = new Dictionary<int, (byte, ushort, int)>(); if (Hid.HidP_GetValueCaps(Feature, b, ref n, pp) != 0x00110000) n = 0;
                    for (int i = 0; i < n; i++) { int o = i * 72; if (BitConverter.ToUInt16(b, o) != Pag) continue; int uso = BitConverter.ToUInt16(b, o + 56); if (!d.ContainsKey(uso)) d[uso] = (b[o + 2], BitConverter.ToUInt16(b, o + 6), BitConverter.ToInt32(b, o + 44)); }
                    return f(pp, d, Hid.Que(h).feat);
                }
                finally { Hid.HidD_FreePreparsedData(pp); }
            }
            static uint? Leer(SafeFileHandle h, IntPtr pp, Dictionary<int, (byte id, ushort link, int max)> us, int largo, ushort uso)
            {
                if (!us.TryGetValue(uso, out var x)) return null; var r = new byte[largo]; r[0] = x.id; if (!Hid.HidD_GetFeature(h, r, largo)) return null;
                return Hid.HidP_GetUsageValue(Feature, Pag, x.link, uso, out var v, pp, r, (uint)largo) == 0x00110000 ? v : (uint?)null;
            }
            /// si = que mande él (su efecto propio); no = que haga caso
            static bool Solo(SafeFileHandle h, IntPtr pp, Dictionary<int, (byte id, ushort link, int max)> us, int largo, bool si) { if (!us.TryGetValue(0x71, out var x)) return false; var r = new byte[largo]; r[0] = x.id; Hid.HidP_SetUsageValue(Feature, Pag, x.link, 0x71, si ? 1u : 0, pp, r, (uint)largo); return Hid.HidD_SetFeature(h, r, largo); }
            /// cuántos niveles tiene cada color en la primera luz (lo normal: 255, 255, 255 y 1 de intensidad)
            static uint[] Niveles(SafeFileHandle h, IntPtr pp, Dictionary<int, (byte id, ushort link, int max)> us, int largo)
            {
                var n = new uint[] { 255, 255, 255, 1 }; if (us.TryGetValue(0x21, out var x)) { var r = new byte[largo]; r[0] = x.id; Hid.HidP_SetUsageValue(Feature, Pag, x.link, 0x21, 0, pp, r, (uint)largo); if (!Hid.HidD_SetFeature(h, r, largo)) return n; }
                for (int i = 0; i < 4; i++) if (Leer(h, pp, us, largo, (ushort)(0x28 + i)) is uint v && v > 0 && v <= 255) n[i] = v; return n;
            }
            static bool Poner(string ruta, Color c)
            {
                using (var h = Hid.Abrir(ruta, true))
                {
                    if (h.IsInvalid) return false;
                    return Con(h, (pp, us, largo) =>
                    {
                        // 0x61/0x62 = de qué luz a qué luz; 0x51-0x54 = rojo, verde, azul e intensidad (los mismos usos salen también en el informe de «varias luces»: se elige el del rango)
                        if (!us.ContainsKey(0x61) || !(Leer(h, pp, us, largo, 3) is uint cuantas) || cuantas == 0) return false;
                        Solo(h, pp, us, largo, false); var niv = Niveles(h, pp, us, largo);
                        var x = us[0x61]; var r = new byte[largo]; r[0] = x.id;
                        bool V(ushort uso, uint v) => Hid.HidP_SetUsageValue(Feature, Pag, 0, uso, v, pp, r, (uint)largo) == 0x00110000 || Hid.HidP_SetUsageValue(Feature, Pag, x.link, uso, v, pp, r, (uint)largo) == 0x00110000;
                        bool bien = V(0x61, 0) & V(0x62, cuantas - 1) & V(0x51, c.R * niv[0] / 255) & V(0x52, c.G * niv[1] / 255) & V(0x53, c.B * niv[2] / 255); V(0x54, niv[3]); V(0x55, 1);
                        return bien && Hid.HidD_SetFeature(h, r, largo);
                    });
                }
            }
        }

        // ---------- OpenRGB (solo si ya está abierto con «Start Server»). Su protocolo, versión 4 ----------
        static class OpenRgb
        {
            const int Version = 4;
            static readonly string[] Tipos = { "placa base", "memoria RAM", "gráfica", "ventilador", "tira de luces", "teclado", "ratón", "alfombrilla", "cascos", "soporte de cascos", "mando", "luz", "altavoz", "virtual", "disco", "caja", "micro", "accesorio", "teclado numérico" };
            public static bool Abierto { get { if (Puerto <= 0) return false; try { return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e => e.Port == Puerto); } catch { return false; } } }
            sealed class Hilo : IDisposable
            {
                readonly TcpClient t = new TcpClient { ReceiveTimeout = 4000, SendTimeout = 4000, NoDelay = true }; readonly NetworkStream s; public readonly int V;
                public Hilo() { t.Connect("127.0.0.1", Puerto); s = t.GetStream(); Mandar(0, 50, Encoding.ASCII.GetBytes("c00lgui\0")); Mandar(0, 40, BitConverter.GetBytes(Version)); V = Math.Min(Version, BitConverter.ToInt32(Espera(40), 0)); }
                public void Mandar(int apa, int id, byte[] d = null) { d = d ?? new byte[0]; var b = Encoding.ASCII.GetBytes("ORGB").Concat(BitConverter.GetBytes(apa)).Concat(BitConverter.GetBytes(id)).Concat(BitConverter.GetBytes(d.Length)).Concat(d).ToArray(); s.Write(b, 0, b.Length); }
                byte[] Lee(int n) { var b = new byte[n]; for (int i = 0; i < n;) { int k = s.Read(b, i, n - i); if (k <= 0) throw new IOException("OpenRGB ha colgado"); i += k; } return b; }
                public byte[] Espera(int id) { for (int i = 0; i < 50; i++) { var c = Lee(16); if (Encoding.ASCII.GetString(c, 0, 4) != "ORGB") throw new IOException("eso no es OpenRGB"); int n = BitConverter.ToInt32(c, 12); if (n < 0 || n > 8 << 20) throw new IOException("OpenRGB: tamaño raro"); var d = Lee(n); if (BitConverter.ToInt32(c, 8) == id) return d; } throw new IOException("OpenRGB no contesta"); }
                public void Dispose() { try { t.Client.Shutdown(SocketShutdown.Send); } catch { } t.Close(); }
            }
            class Ficha { public int Tipo, Leds, ModoArco = -1; public byte[] Modo; public string Nombre = "", Serie = "", Sitio = ""; }
            static Ficha Leer(byte[] d, int v)
            {
                int o = 4; void Salta(int n) { o += n; }   // (con «o += U()» se perderían los 2 bytes que lee U)
                int I() { o += 4; return BitConverter.ToInt32(d, o - 4); } int U() { o += 2; return BitConverter.ToUInt16(d, o - 2); } string T() { int n = U(); o += n; return Encoding.UTF8.GetString(d, o - n, n).TrimEnd('\0').Trim(); }
                var f = new Ficha { Tipo = I(), Nombre = T() }; if (v >= 1) T(); T(); T(); f.Serie = T(); f.Sitio = T(); int modos = U(); I();
                for (int i = 0; i < modos; i++) { int de = o; var mn = T(); o += v >= 3 ? 48 : 36; Salta(4 * U()); if (f.ModoArco < 0 && Regex.IsMatch(mn, "rainbow|spectrum|color cycle", RegexOptions.IgnoreCase)) { f.ModoArco = i; f.Modo = d.Skip(de).Take(o - de).ToArray(); } }
                int zonas = U(); for (int i = 0; i < zonas; i++) { T(); o += 16; Salta(U()); if (v >= 4) { int se = U(); for (int k = 0; k < se; k++) { T(); o += 12; } } }
                int leds = U(); for (int i = 0; i < leds; i++) { T(); o += 4; } f.Leds = U(); if (o + 4 * f.Leds > d.Length) throw new IOException("OpenRGB: ficha cortada"); return f;
            }
            public static int Cuantos() { try { using (var h = new Hilo()) { h.Mandar(0, 0); return BitConverter.ToInt32(h.Espera(0), 0); } } catch { return -1; } }
            /// espera a que deje de encontrar cosas (recién abierto va mirando los aparatos uno a uno)
            public static void Quieto() { int a = -2, iguales = 0; for (int i = 0; i < 30 && iguales < 5; i++) { int c = Cuantos(); iguales = c == a ? iguales + 1 : 0; a = c; Thread.Sleep(400); } }
            static List<(int n, string id, Ficha f)> Fichas(Hilo h)
            {
                h.Mandar(0, 0); int cu = Math.Min(200, BitConverter.ToInt32(h.Espera(0), 0)); var l = new List<(int, string, Ficha)>();
                for (int i = 0; i < cu; i++) { h.Mandar(i, 1, h.V >= 1 ? BitConverter.GetBytes(h.V) : null); var d = h.Espera(1); try { var f = Leer(d, h.V); l.Add((i, ("orgb:" + f.Nombre + ":" + f.Serie + ":" + f.Sitio).Replace("|", "/"), f)); } catch (Exception ex) { App.Log("luces openrgb ficha", ex); } }
                return l;
            }
            public static List<Luz> Aparatos()
            {
                using (var h = new Hilo()) return Fichas(h).Where(x => x.f.Leds > 0).Select(x => new Luz { Id = x.id, Nombre = x.f.Nombre, Tipo = x.f.Tipo >= 0 && x.f.Tipo < Tipos.Length ? Tipos[x.f.Tipo] : "", Via = "OpenRGB", Delicada = x.f.Tipo >= 0 && x.f.Tipo <= 2, Poner = c => Poner(x.id, c), Arco = () => Poner(x.id, ElArco) }).ToList();
            }
            static bool Poner(string id, Color c)
            {
                if (!Abierto) return false;
                using (var h = new Hilo())
                {
                    var x = Fichas(h).FirstOrDefault(y => y.id == id); if (x.f == null) return false;   // el número de cada aparato puede cambiar: se busca por su nombre
                    if (c.A == 0 && x.f.Modo != null) { h.Mandar(x.n, 1101, BitConverter.GetBytes(8 + x.f.Modo.Length).Concat(BitConverter.GetBytes(x.f.ModoArco)).Concat(x.f.Modo).ToArray()); h.Mandar(0, 0); h.Espera(0); return true; }   // su propio efecto de arcoíris
                    h.Mandar(x.n, 1100); int n = x.f.Leds; var d = new byte[6 + 4 * n]; BitConverter.GetBytes(d.Length).CopyTo(d, 0); BitConverter.GetBytes((ushort)n).CopyTo(d, 4); for (int i = 0; i < n; i++) { var k = c.A == 0 ? DeArco(i / (double)n) : c; d[6 + 4 * i] = k.R; d[7 + 4 * i] = k.G; d[8 + 4 * i] = k.B; }
                    h.Mandar(x.n, 1050, d); h.Mandar(0, 0); h.Espera(0); return true;   // la pregunta del final: así no se cuelga antes de que lo haya leído
                }
            }
        }
        // ---------- iCUE de Corsair (RAM, ventiladores, teclados...): su kit oficial, iCUESDK 4. Solo si iCUE está abierto ----------
        internal static class ICue
        {
            const string Dll = "iCUESDK.x64_2019.dll", Url = "https://github.com/CorsairOfficial/cue-sdk/releases/download/v4.0.84/iCUESDK_4.0.84.zip", Sha = "eb4414cf505145f3e507dc839ad587bf7ca684d64be3d9a834f416a136736d5d", ShaDll = "d72fd819b91fd1d3b0c3db2ea17a47dcfe3b38e26269aa967ecfee10d2e93884";
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibrary(string p);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Aviso(IntPtr ctx, IntPtr dato);
            [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int CorsairConnect(Aviso a, IntPtr ctx);
            [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int CorsairGetDevices(ref int filtro, int max, [Out] Info[] l, out int n);
            [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int CorsairGetLedPositions(byte[] id, int max, [Out] Sitio[] l, out int n);
            [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int CorsairSetLedColors(byte[] id, int n, [In] Led[] l);
            [StructLayout(LayoutKind.Sequential)] struct Info { public int tipo; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)] public byte[] id; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)] public byte[] serie; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)] public byte[] modelo; public int leds, canales; }
            [StructLayout(LayoutKind.Sequential)] struct Sitio { public uint id; public double x, y; }
            [StructLayout(LayoutKind.Sequential)] struct Led { public uint id; public byte r, g, b, a; }
            static readonly Dictionary<int, string> Tipos = new Dictionary<int, string> { [1] = "teclado", [2] = "ratón", [4] = "alfombrilla", [8] = "cascos", [16] = "soporte de cascos", [32] = "ventiladores", [64] = "tiras de luces", [128] = "memoria RAM", [256] = "refrigeración", [512] = "placa base", [1024] = "gráfica", [4096] = "mando" };
            static bool listo, pedido; static int fallos; static volatile int estado; static readonly Aviso aviso = (c, d) => { try { estado = Marshal.ReadInt32(d); timbre.Set(); } catch { } };   // (guardado en un campo: si no, se lo lleva la basura)
            static string Carpeta => Environment.GetEnvironmentVariable("EXE_LUCES_ICUE") is string s && s != "" ? s : Path.Combine(Motor.Dir, "icue");
            static bool Abierto { get { if (Prueba) return Environment.GetEnvironmentVariable("EXE_LUCES_ICUE") is string s && s != ""; if (!DeVerdad) return false; var l = System.Diagnostics.Process.GetProcessesByName("iCUE"); foreach (var p in l) p.Dispose(); return l.Length > 0; } }
            /// conecta si hace falta. Cambia cuando iCUE se abre, se cierra o nos deja entrar: entonces se vuelve a buscar
            public static string Estado()
            {
                if (!listo && Abierto && fallos < 3) try { Preparar(); } catch (Exception ex) { fallos++; App.Log("luces icue", ex); }
                if (!listo || estado != 6) return "";   // (mientras espera va cambiando de estado: eso no cuenta, o se repetirían los envíos)
                int f = -1; CorsairGetDevices(ref f, 64, new Info[64], out int n); return " icue" + n;
            }
            static void Preparar()
            {
                var dll = Path.Combine(Carpeta, Dll);
                if (!Prueba && (!File.Exists(dll) || Huella(dll) != ShaDll))
                {
                    var z = Task.Run(() => Red.Bajar(Url, Sha)).Result; Directory.CreateDirectory(Carpeta);
                    using (var a = new System.IO.Compression.ZipArchive(new MemoryStream(z))) using (var de = a.Entries.First(e => e.Name == Dll).Open()) using (var f = File.Create(dll)) de.CopyTo(f);
                }
                if (LoadLibrary(dll) == IntPtr.Zero) throw new IOException("no se ha podido cargar " + Dll + " (" + Marshal.GetLastWin32Error() + ")");
                if (!pedido) { int r = CorsairConnect(aviso, IntPtr.Zero); if (r != 0) throw new IOException("iCUE dice " + r); pedido = true; }
                listo = true;
            }
            static string Huella(string f) { using (var s = System.Security.Cryptography.SHA256.Create()) using (var x = File.OpenRead(f)) return BitConverter.ToString(s.ComputeHash(x)).Replace("-", "").ToLowerInvariant(); }
            static string T(byte[] b) { int n = Array.IndexOf(b, (byte)0); return Encoding.UTF8.GetString(b, 0, n < 0 ? b.Length : n); }
            public static List<Luz> Aparatos()
            {
                var l = new List<Luz>(); if (!listo || estado != 6) return l; int todos = -1; var d = new Info[64]; if (CorsairGetDevices(ref todos, 64, d, out int n) != 0) return l;
                for (int i = 0; i < n; i++) if (d[i].leds > 0) { var id = d[i].id; int cu = d[i].leds; l.Add(new Luz { Id = "icue:" + T(id).Replace("|", "/"), Nombre = T(d[i].modelo), Tipo = Tipos.TryGetValue(d[i].tipo, out var t) ? t : "", Via = "iCUE", Poner = c => Pintar(id, cu, c), Soltar = () => Pintar(id, cu, null), Arco = () => Pintar(id, cu, ElArco) }); }
                return l;
            }
            /// null = transparente: se vuelve a ver lo que tenga puesto en iCUE
            static bool Pintar(byte[] id, int cuantas, Color? c)
            {
                if (estado != 6) return false; var s = new Sitio[Math.Max(512, cuantas)]; if (CorsairGetLedPositions(id, s.Length, s, out int n) != 0 || n <= 0) return false; s = s.Take(n).ToArray();
                double x0 = s.Min(p => p.x), ax = s.Max(p => p.x) - x0, y0 = s.Min(p => p.y), ay = s.Max(p => p.y) - y0; bool alto = ay > ax;
                var l = s.Select(p => { var k = c == null ? Color.Black : c.Value.A == 0 ? DeArco((alto ? p.y - y0 : p.x - x0) / Math.Max(1e-6, alto ? ay : ax) * 0.85) : c.Value; return new Led { id = p.id, r = k.R, g = k.G, b = k.B, a = (byte)(c == null ? 0 : 255) }; }).ToArray();
                return CorsairSetLedColors(id, n, l) == 0;
            }
        }
    }
}
