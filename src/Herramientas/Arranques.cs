// =====================================================================
//  QUÉ ARRANCA CON WINDOWS (botón «¿Qué arranca?», c00lgui:arranque; voz «qué arranca con windows»)
//  Lo mismo que «Aplicaciones de arranque» del Administrador de tareas, pero diciendo qué es cada cosa y si se puede quitar.
//  Tres sitios: Run del registro (tuyo, de todos y de 32 bits), las dos carpetas Inicio y las apps de la Tienda.
//  No se borra nada: se apunta «no» donde lo apunta Windows (StartupApproved: primer byte impar = apagado; en la Tienda, State = 1).
//  Lo de todos los usuarios (HKLM) pide permiso de administrador: lo hace reg.exe, solo ese número.
//  Un programa nuevo que explicar = una línea en Conocidos.
//  El Windows de verdad solo se cambia con DeVerdad = true (lo pone Programa.Main). Pruebas: EXE_ARR_REG (una clave de HKCU que hace de registro
//  entero: dentro van HKCU, HKLM y HKLM32) y EXE_ARR_DIR (dentro van las carpetas mio y todos).
// =====================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Exe
{
    public static class Arranques
    {
        public enum Consejo { Quita, Duda, Deja }
        public class Cosa
        {
            public string Id, Nombre, Que = "", Ruta = "", Clave = "", Valor = "", Tienda = "";   // Clave\Valor = donde Windows apunta si está apagado
            public bool Si, Admin, Falta, Nuestro; public Consejo Va = Consejo.Duda; public Image Icono;
        }
        public static bool DeVerdad;
        static string Falso => Environment.GetEnvironmentVariable("EXE_ARR_REG") ?? "";
        static string FalsoDir => Environment.GetEnvironmentVariable("EXE_ARR_DIR") ?? "";
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Apr = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        const string TiendaDatos = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData", TiendaApps = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

        // ---------- qué es cada cosa ----------
        // se busca en «nombre|ruta»; gana la primera
        static readonly (string busca, string nombre, string que, Consejo va)[] Conocidos =
        {
            ("SecurityHealth", "Seguridad de Windows", "El icono del antivirus de Windows.", Consejo.Deja),
            ("RtkAud|RAVCpl|RtkNGUI|WavesSvc", "Sonido Realtek", "Lo usa el sonido de tu placa: detecta los cascos al enchufarlos.", Consejo.Deja),
            ("vgtray|Riot Vanguard", "Riot Vanguard", "El antitrampas de Valorant. Sin él, Valorant te pide reiniciar.", Consejo.Deja),
            ("Synaptics|SynTP|ETDCtrl", "Panel táctil", "Los gestos del ratón táctil del portátil.", Consejo.Deja),
            ("FilmoraTray", "Filmora (icono)", "Solo el icono de Filmora junto al reloj. El programa va igual sin esto.", Consejo.Quita),
            ("BraveUpdate|GoogleUpdate|GoogleChromeUpdate|MicrosoftEdgeUpdate|Opera.*autoupdate", "Actualizador del navegador", "Pone al día tu navegador. Casi no gasta y te protege.", Consejo.Deja),
            ("MicrosoftEdgeAutoLaunch", "Microsoft Edge", "Deja Edge medio abierto para que salga antes. Si usas otro navegador, sobra.", Consejo.Quita),
            ("GoogleChromeAutoLaunch|BraveSoftware.*AutoLaunch|BraveAutoLaunch", "Navegador en segundo plano", "Deja el navegador medio abierto para que salga antes.", Consejo.Quita),
            ("Opera.*assistant|opera_assistant|browser_assistant", "Ayudante de Opera GX", "Avisos y novedades de Opera. El navegador va igual sin esto.", Consejo.Quita),
            (@"\bOpera\b|\\opera\.exe", "Opera", "Abre Opera al encender el PC.", Consejo.Quita),
            ("OneDrive", "OneDrive", "Sube tus archivos a la nube. Si lo apagas, no se guardan allí hasta que lo abras.", Consejo.Duda),
            ("Discord", "Discord", "Abre Discord escondido. Sin esto, no te llegan mensajes hasta que lo abras.", Consejo.Duda),
            (@"Steam\\steam|\bSteam\b", "Steam", "Abre Steam escondido y pone al día tus juegos. Puedes abrirlo tú al jugar.", Consejo.Quita),
            ("EpicGamesLauncher", "Epic Games", "Abre la tienda de Epic. Puedes abrirla tú al jugar.", Consejo.Quita),
            ("Roblox", "Roblox", "Deja Roblox medio abierto junto al reloj. Los juegos van igual sin esto.", Consejo.Quita),
            ("curseforge|overwolf", "CurseForge / Overwolf", "Mods de juegos. Ábrelo solo cuando vayas a poner mods.", Consejo.Quita),
            ("EADM|EA Desktop|EALauncher|\\bOrigin\\b", "EA App", "La tienda de EA. Puedes abrirla tú al jugar.", Consejo.Quita),
            ("Ubisoft|Uplay", "Ubisoft Connect", "La tienda de Ubisoft. Puedes abrirla tú al jugar.", Consejo.Quita),
            ("GalaxyClient|\\bGOG\\b", "GOG Galaxy", "La tienda de GOG. Puedes abrirla tú al jugar.", Consejo.Quita),
            ("Battle\\.net", "Battle.net", "La tienda de Blizzard. Puedes abrirla tú al jugar.", Consejo.Quita),
            ("RiotClient", "Riot Client", "El menú de los juegos de Riot. Puedes abrirlo tú al jugar.", Consejo.Quita),
            ("GamingApp|Xbox", "Xbox", "La app de Xbox y Game Pass. Los juegos van igual sin esto.", Consejo.Quita),
            ("Lively", "Lively Wallpaper", "Tu fondo de escritorio animado. Si lo apagas, no sale al encender.", Consejo.Duda),
            ("wallpaper32|wallpaper64|Wallpaper Engine", "Wallpaper Engine", "Tu fondo de escritorio animado. Si lo apagas, no sale al encender.", Consejo.Duda),
            ("Radmin", "Radmin VPN", "Para jugar en red con amigos. Ábrelo solo cuando juegues así.", Consejo.Quita),
            ("Hamachi", "Hamachi", "Para jugar en red con amigos. Ábrelo solo cuando juegues así.", Consejo.Quita),
            ("WhatsApp", "WhatsApp", "Te avisa de los mensajes. Sin esto, no llegan al PC hasta que lo abras.", Consejo.Duda),
            ("Telegram", "Telegram", "Te avisa de los mensajes. Sin esto, no llegan al PC hasta que lo abras.", Consejo.Duda),
            ("Spotify", "Spotify", "Abre Spotify al encender. Puedes abrirlo tú cuando quieras música.", Consejo.Quita),
            ("Teams", "Microsoft Teams", "Clases y trabajo. Si no lo usas cada día, sobra.", Consejo.Quita),
            ("Skype", "Skype", "Llamadas. Si no lo usas, sobra.", Consejo.Quita),
            (@"\bZoom\b", "Zoom", "Videollamadas. Se abre solo al pulsar un enlace, no hace falta aquí.", Consejo.Quita),
            ("MSICenter|MSI_Center|MSI Center", "MSI Center", "El programa de tu placa MSI: actualiza sus drivers y puede llevar los ventiladores.", Consejo.Duda),
            ("ArmouryCrate|Armoury|asus_framework", "ASUS Armoury Crate", "El programa de tu ASUS: luces, ventiladores y drivers.", Consejo.Duda),
            ("AMDRadeon|RadeonSoftware|AMD.*Adrenalin|cncmd", "AMD Radeon", "Los ajustes de la gráfica AMD. Si tu tarjeta es NVIDIA, casi no hace nada.", Consejo.Duda),
            ("NVIDIA|NvBackend", "NVIDIA", "Los ajustes y drivers de tu gráfica.", Consejo.Duda),
            ("iCUE|Corsair", "Corsair iCUE", "Las luces y los botones de tus cosas Corsair.", Consejo.Duda),
            ("LGHUB|Logitech|LogiOptions|LCore", "Logitech", "Los botones, luces y ajustes de tu ratón, teclado o cascos Logitech.", Consejo.Duda),
            ("Razer", "Razer", "Los botones, luces y ajustes de tus cosas Razer.", Consejo.Duda),
            ("SteelSeries", "SteelSeries", "Los ajustes de tu ratón, teclado o cascos SteelSeries.", Consejo.Duda),
            ("Oculus|Meta Quest|MetaQuest", "Meta Quest Link", "Para usar las gafas con el PC. Puedes abrirlo tú al jugar en VR.", Consejo.Duda),
            ("NativePush|Wondershare", "Wondershare", "Avisos y publicidad de Wondershare (los de Filmora).", Consejo.Quita),
            ("jusched|Java Update", "Actualizador de Java", "Mira si hay un Java nuevo.", Consejo.Duda),
            ("AdobeAAM|Adobe|CCXProcess", "Adobe", "Avisos y puesta al día de los programas de Adobe. Van igual sin esto.", Consejo.Quita),
            ("CCleaner", "CCleaner", "Vigila tu PC y saca avisos. No hace falta que esté siempre.", Consejo.Quita),
            ("uTorrent|BitTorrent|qbittorrent", "Programa de torrents", "Sigue bajando y compartiendo al encender. Ábrelo tú cuando lo uses.", Consejo.Quita),
            ("AnyDesk|TeamViewer|Parsec", "Control a distancia", "Deja entrar en tu PC desde otro sitio. Si no lo usas, mejor apagado.", Consejo.Duda),
            ("Terminal", "Terminal de Windows", "Abre la ventana negra de comandos al encender.", Consejo.Quita),
            ("UnityHub", "Unity Hub", "Para hacer juegos con Unity. Ábrelo solo cuando lo uses.", Consejo.Quita),
            (@"^Claude\b|Claude_|\\Claude\.exe", "Claude", "Abre Claude al encender.", Consejo.Duda),
            ("PhoneLink|YourPhone", "Enlace Móvil", "Une tu móvil con el PC: avisos, mensajes y fotos.", Consejo.Duda),
        };

        // ---------- leer ----------
        static RegistryKey Abre(string donde, string sub, bool escribir = false)
        {
            if (Falso != "") return escribir ? Registry.CurrentUser.CreateSubKey(Falso + "\\" + donde + "\\" + sub) : Registry.CurrentUser.OpenSubKey(Falso + "\\" + donde + "\\" + sub);
            using (var b = RegistryKey.OpenBaseKey(donde == "HKCU" ? RegistryHive.CurrentUser : RegistryHive.LocalMachine, donde == "HKLM32" ? RegistryView.Registry32 : RegistryView.Registry64)) return escribir ? b.CreateSubKey(sub) : b.OpenSubKey(sub);
        }
        static bool Encendida(string donde, string clave, string valor) { using (var k = Abre(donde, Apr + clave)) return !(k?.GetValue(valor) is byte[] b) || b.Length == 0 || (b[0] & 1) == 0; }
        /// el .exe de una orden: entre comillas, o el trozo más corto que exista de verdad (rutas con espacios y sin comillas)
        public static string Programa(string orden)
        {
            var o = Environment.ExpandEnvironmentVariables(orden ?? "").Trim(); if (o == "") return "";
            var m = Regex.Match(o, "^\"([^\"]+)\""); if (m.Success) return m.Groups[1].Value;
            for (int i = o.IndexOf(' '); i > 0; i = o.IndexOf(' ', i + 1)) { var t = o.Substring(0, i); if (File.Exists(t)) return t; if (File.Exists(t + ".exe")) return t + ".exe"; }
            m = Regex.Match(o, @"^(.+?\.(exe|bat|cmd|vbs|lnk|com))(\s|$)", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value : o;
        }
        static void Explicar(Cosa c, string pista)
        {
            var t = c.Nombre + "|" + string.Join("\\", c.Ruta.Split('\\').Reverse().Take(4).Reverse()) + "|" + pista;   // solo el final de la ruta: una carpeta tuya que se llame como un programa no cuenta
            foreach (var x in Conocidos) if (Regex.IsMatch(t, x.busca, RegexOptions.IgnoreCase)) { c.Nombre = x.nombre; c.Que = x.que; c.Va = x.va; break; }
            if (c.Que == "")
            {
                string de = "";
                if (c.Tienda == "") try { if (File.Exists(c.Ruta)) { var v = FileVersionInfo.GetVersionInfo(c.Ruta); if (!string.IsNullOrWhiteSpace(v.FileDescription)) c.Nombre = v.FileDescription.Trim(); de = (v.CompanyName ?? "").Trim(); } } catch (Exception) { }
                c.Que = (de != "" ? "De " + de + ". " : "") + "No lo conozco: si no sabes qué es, búscalo antes de apagarlo."; c.Va = Consejo.Duda;
            }
            if (c.Falta) { c.Que = "Ese programa ya no está en el PC. Esto se ha quedado suelto."; c.Va = Consejo.Quita; }
        }
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string de, StringBuilder a, int n, IntPtr nada);
        static string NombreTienda(string t) { if (string.IsNullOrEmpty(t) || t[0] != '@') return t ?? ""; var b = new StringBuilder(260); return SHLoadIndirectString(t, b, b.Capacity, IntPtr.Zero) == 0 ? b.ToString() : ""; }

        public static List<Cosa> Leer()
        {
            var l = new List<Cosa>();
            void Seguro(string que, Action a) { try { a(); } catch (Exception ex) { App.Log("arranque leer " + que, ex); } }
            foreach (var (d, clave) in new[] { ("HKCU", "Run"), ("HKLM", "Run"), ("HKLM32", "Run32") }) Seguro(d, () =>
            {
                using (var k = Abre(d, Run)) if (k != null) foreach (var v in k.GetValueNames())
                {
                    var orden = k.GetValue(v) as string; if (v == "" || string.IsNullOrWhiteSpace(orden)) continue; var ruta = Programa(orden);
                    var c = new Cosa { Id = d + "|" + v, Nombre = v, Ruta = ruta, Clave = (d == "HKCU" ? "HKCU" : "HKLM") + "|" + clave, Valor = v, Admin = d != "HKCU", Falta = Path.IsPathRooted(ruta) && !File.Exists(ruta) };
                    c.Si = Encendida(d == "HKCU" ? "HKCU" : "HKLM", clave, v); Explicar(c, ""); l.Add(c);
                }
            });
            foreach (var (d, dir) in new[] { ("HKCU", FalsoDir != "" ? Path.Combine(FalsoDir, "mio") : Environment.GetFolderPath(Environment.SpecialFolder.Startup)), ("HKLM", FalsoDir != "" ? Path.Combine(FalsoDir, "todos") : Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup)) }) Seguro(dir, () =>
            {
                if (dir != "" && Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir))
                {
                    var n = Path.GetFileName(f); if (n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    var c = new Cosa { Id = d + "|carpeta|" + n, Nombre = Path.GetFileNameWithoutExtension(n), Ruta = f, Clave = d + "|StartupFolder", Valor = n, Admin = d == "HKLM", Si = Encendida(d, "StartupFolder", n) };
                    if (n == "ASSISTENTE-O-NS.lnk") { c.Nombre = "c00lgui"; c.Que = "Este panel, escondido junto al reloj. También está en Ajustes."; c.Nuestro = true; } else Explicar(c, "");
                    l.Add(c);
                }
            });
            Seguro("tienda", () =>
            {
                var apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (var k = Abre("HKCU", TiendaApps)) if (k != null) foreach (var n in k.GetSubKeyNames()) { int a = n.IndexOf('_'), z = n.LastIndexOf('_'); if (a < 0 || z <= a) continue; using (var s = k.OpenSubKey(n)) apps[n.Substring(0, a) + n.Substring(z)] = s?.GetValue("DisplayName") as string ?? ""; }
                using (var k = Abre("HKCU", TiendaDatos)) if (k != null) foreach (var n in k.GetSubKeyNames())
                {
                    if (!apps.TryGetValue(n, out var nom)) continue;   // la app ya no está
                    using (var p = k.OpenSubKey(n)) if (p != null) foreach (var t in p.GetSubKeyNames()) using (var s = p.OpenSubKey(t))
                    {
                        if (!(s?.GetValue("State") is int e) || e < 0 || e > 2) continue;   // 3 y 4 = lo manda una empresa
                        nom = NombreTienda(nom); var c = new Cosa { Id = "tienda|" + n + "|" + t, Nombre = nom != "" ? nom : n.Substring(0, n.IndexOf('_')).Split('.').Last(), Tienda = n + "\\" + t, Si = e == 2 }; Explicar(c, n + "|" + t); l.Add(c);
                    }
                }
            });
            foreach (var c in l) if (c.Tienda == "") try { if (File.Exists(c.Ruta)) using (var i = Icon.ExtractAssociatedIcon(c.Ruta)) c.Icono = i.ToBitmap(); } catch (Exception) { }
            return l.OrderBy(c => c.Si ? 0 : 1).ThenBy(c => (int)c.Va).ThenBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        // ---------- cambiar ----------
        static byte[] Numero(bool si) { var b = new byte[12]; b[0] = (byte)(si ? 2 : 3); if (!si) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4); return b; }
        /// null = bien; si no, por qué no
        public static string Poner(Cosa c, bool si)
        {
            if (!DeVerdad && (Falso == "" || FalsoDir == "")) return "En pruebas no se toca el Windows de verdad.";
            try
            {
                if (c.Tienda != "")
                {
                    using (var k = Abre("HKCU", TiendaDatos + "\\" + c.Tienda, true)) { k.SetValue("State", si ? 2 : 1, RegistryValueKind.DWord); k.SetValue("UserEnabledStartupOnce", 1, RegistryValueKind.DWord); }
                    using (var k = Abre("HKCU", TiendaDatos + "\\" + c.Tienda)) if (!(k?.GetValue("State") is int e) || (e == 2) != si) return "Windows no ha guardado el cambio.";
                    c.Si = si; return null;
                }
                var p = c.Clave.Split('|');
                if (p[0] == "HKLM" && Falso == "")
                {
                    var reg = Path.Combine(Environment.SystemDirectory, "reg.exe");
                    using (var pr = Process.Start(new ProcessStartInfo(reg, Util.Args(new[] { "add", @"HKLM\" + Apr + p[1], "/v", c.Valor, "/t", "REG_BINARY", "/d", string.Concat(Numero(si).Select(x => x.ToString("x2"))), "/f", "/reg:64" })) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden })) pr.WaitForExit(30000);
                }
                else using (var k = Abre(p[0], Apr + p[1], true)) k.SetValue(c.Valor, Numero(si), RegistryValueKind.Binary);
                if (Encendida(p[0], p[1], c.Valor) != si) return "Windows no ha guardado el cambio.";
                c.Si = si; return null;
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { return "No has dado permiso, así que se queda como estaba."; }
            catch (Exception ex) { App.Log("arranque poner", ex); return "No se ha podido: " + ex.Message; }
        }

        // ---------- la ventana ----------
        const int W = 640, H = 620, FILA = 50; public static Form Ventana; static bool saliendo, mirando, cambiando; static System.Windows.Forms.Panel lista; static string dicho = ""; static bool mal;
        public static List<Cosa> Lista = new List<Cosa>(); public static bool Mirando => mirando; public static bool Cambiando => cambiando; public static string Dicho => dicho;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Qué arranca con Windows", W, H, Pintar, () => saliendo);
                f.Controls.Add(HBoton.Nuevo("↻", W - 48, 58, 32, 30, () => _ = Mirar(), 11)); lista = VentanaHerr.Zona(12, 104, W - 24, H - 104 - 52); f.Controls.Add(lista);
                f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f); if (Lista.Count > 0) Construir();
            }
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); _ = Mirar();
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        public static async Task Mirar()
        {
            if (mirando || cambiando) return; mirando = true; dicho = ""; mal = false; Ventana?.Invalidate();
            try { Lista = await Task.Run(Leer); } catch (Exception ex) { App.Log("arranque", ex); } finally { mirando = false; }
            Construir();
        }
        public static string Veredicto
        {
            get
            {
                if (mirando && Lista.Count == 0) return "Mirando…"; int n = Lista.Count(c => c.Si), q = Lista.Count(c => c.Si && c.Va == Consejo.Quita);
                return n == 0 ? "No arranca nada con Windows." : (n == 1 ? "Arranca 1 cosa" : "Arrancan " + n + " cosas") + " al encender el PC. " + (q == 0 ? "Ninguna sobra claramente." : q == 1 ? "1 la puedes apagar tranquilamente." : q + " las puedes apagar tranquilamente.");
            }
        }
        static async Task Cambiar(Cosa c, Interruptor i)
        {
            if (cambiando) { i.Checked = c.Si; return; } cambiando = true; bool si = i.Checked; dicho = c.Admin && Falso == "" ? "Windows te va a pedir permiso…" : ""; mal = false; Ventana?.Invalidate(); string r = null;
            try
            {
                if (c.Nuestro && !si) { r = VentanaAjustes.IniciarConWindows(false); if (r == null) c.Si = false; }
                else if (c.Nuestro) { r = VentanaAjustes.IniciarConWindows(true); if (r == null) r = await Task.Run(() => Poner(c, true)); }
                else r = await Task.Run(() => Poner(c, si));
            }
            finally { cambiando = false; }
            mal = r != null; dicho = r ?? c.Nombre + (si ? " volverá a arrancar con Windows." : " ya no arrancará con Windows. Sigue instalado y lo puedes abrir cuando quieras."); if (!i.IsDisposed && i.Checked != c.Si) i.Checked = c.Si; Ventana?.Invalidate();
        }
        static Color Col(Consejo v) => v == Consejo.Quita ? Color.FromArgb(110, 225, 130) : v == Consejo.Duda ? Color.FromArgb(255, 205, 90) : Color.FromArgb(255, 135, 120);
        static void Construir()
        {
            if (lista == null || lista.IsDisposed || Ventana == null) return; lista.SuspendLayout(); VentanaHerr.Vaciar(lista); int y = 2; bool? grupo = null;
            foreach (var c in Lista)
            {
                var cc = c;
                if (grupo != c.Si) { grupo = c.Si; if (y > 2) y += 6; lista.Controls.Add(VentanaHerr.Texto(c.Si ? "ARRANCAN SOLAS" : "APAGADAS", 4, y, 300, 18, 8.5, VentanaHerr.Gris, FontStyle.Bold)); y += 22; }
                if (c.Icono != null) lista.Controls.Add(new PictureBox { Location = new Point(6, y + 5), Size = new Size(30, 30), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent, Image = new Bitmap(c.Icono) });
                else { var t = VentanaHerr.Texto(c.Nombre.Substring(0, 1).ToUpper(), 6, y + 5, 30, 30, 12, Color.White, FontStyle.Bold); t.TextAlign = ContentAlignment.MiddleCenter; t.BackColor = Tema.Subir(Tema.F, 40); lista.Controls.Add(t); }
                var i = new Interruptor { Text = c.Nombre, Explica = c.Que, Checked = c.Si, Location = new Point(48, y + 2), Size = new Size(544, 38), BackColor = Tema.F, TabStop = false };
                i.CheckedChanged += (s, e) => { if (i.Checked != cc.Si) _ = Cambiar(cc, i); }; lista.Controls.Add(i);
                var q = VentanaHerr.Texto(c.Va == Consejo.Quita ? "PUEDES APAGARLO" : c.Va == Consejo.Duda ? "TÚ DECIDES" : "MEJOR DÉJALO", 350, 2, 142, 15, 8, Col(c.Va), FontStyle.Bold); q.TextAlign = ContentAlignment.TopRight; q.Click += (s, e) => i.Checked = !i.Checked; i.Controls.Add(q); y += FILA;   // dentro del interruptor: encima de él no se veía
            }
            if (Lista.Count == 0) lista.Controls.Add(VentanaHerr.Texto("No arranca nada con Windows.", 6, 10, 560, 30, 10, Color.White));
            VentanaHerr.EscalarNuevos(lista); lista.ResumeLayout(); Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var ft = G.FntP("Arial", 12, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var co = new SolidBrush(dicho == "" ? VentanaHerr.Gris : mal ? Color.FromArgb(255, 130, 120) : Color.FromArgb(120, 230, 130))) using (var pen = new Pen(Tema.TC(90), 1))
            {
                g.DrawString(Veredicto, ft, Brushes.White, new RectangleF(14, 55, W - 76, 42)); g.DrawLine(pen, 12, H - 48, W - 12, H - 48);
                g.DrawString(dicho != "" ? dicho : "Apagar algo no lo borra: solo deja de abrirse solo, y así el PC enciende antes. Para volver a ponerlo, el mismo botón.", fp, co, new RectangleF(14, H - 42, W - 28, 34));
            }
        }
    }
}
