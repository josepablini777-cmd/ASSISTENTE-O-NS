// =====================================================================
//  MIS NAVEGADORES / CUENTAS DE NAVEGADOR (c00lgui:navegadores)
//  Detecta los navegadores instalados (Edge, Chrome, Brave, Vivaldi, Opera...) y sus PERFILES con nombre,
//  y al pulsar uno abre ESE navegador de verdad ya con tu cuenta iniciada (brave.exe --profile-directory="...").
//   - NO descifra ni copia contraseñas ni cookies de nadie: solo lee el archivo "Local State" (JSON SIN cifrar)
//     para saber los nombres de los perfiles, y lanza el navegador real. La sesión es la tuya de siempre.
//   - El Browser integrado (YouTube.cs) ya guarda tu sesión aparte; esto es para abrir tu navegador normal
//     con el perfil que quieras sin tener que elegirlo a mano.
//  Pruebas: EXE_NAV_DIR = carpeta con navegadores de mentira (cada subcarpeta = un navegador con "User Data\Local State").
//           EXE_NAV_PRUEBA = no lanza ningún navegador de verdad; apunta el último en Navegadores.UltimoLanzado.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class Navegadores
    {
        public const int NW = 600, NH = 600;

        public class Perfil { public string Dir, Nombre, Cuenta; }
        public class Nav
        {
            public string Id, Nombre, Exe, UserData;
            public string TipoArg = "chromium";    // "chromium" (--profile-directory), "firefox" (-P), "ninguno" (Opera)
            public List<Perfil> Perfiles = new List<Perfil>();
        }

        // qué buscar (base: true = %LOCALAPPDATA%, false = %APPDATA%)
        class Def { public string Id, Nombre, RutaDatos, ExeNombre; public bool EnLocal = true, UnPerfil; public string[] ExeAlt = new string[0]; }
        static readonly Def[] Defs =
        {
            new Def { Id = "edge", Nombre = "Microsoft Edge", RutaDatos = @"Microsoft\Edge\User Data", ExeNombre = "msedge.exe",
                ExeAlt = new[] { @"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe", @"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe" } },
            new Def { Id = "chrome", Nombre = "Google Chrome", RutaDatos = @"Google\Chrome\User Data", ExeNombre = "chrome.exe",
                ExeAlt = new[] { @"%ProgramFiles%\Google\Chrome\Application\chrome.exe", @"%ProgramFiles(x86)%\Google\Chrome\Application\chrome.exe", @"%LOCALAPPDATA%\Google\Chrome\Application\chrome.exe" } },
            new Def { Id = "brave", Nombre = "Brave", RutaDatos = @"BraveSoftware\Brave-Browser\User Data", ExeNombre = "brave.exe",
                ExeAlt = new[] { @"%ProgramFiles%\BraveSoftware\Brave-Browser\Application\brave.exe", @"%ProgramFiles(x86)%\BraveSoftware\Brave-Browser\Application\brave.exe", @"%LOCALAPPDATA%\BraveSoftware\Brave-Browser\Application\brave.exe" } },
            new Def { Id = "vivaldi", Nombre = "Vivaldi", RutaDatos = @"Vivaldi\User Data", ExeNombre = "vivaldi.exe",
                ExeAlt = new[] { @"%LOCALAPPDATA%\Vivaldi\Application\vivaldi.exe", @"%ProgramFiles%\Vivaldi\Application\vivaldi.exe" } },
            new Def { Id = "opera", Nombre = "Opera", RutaDatos = @"Opera Software\Opera Stable", ExeNombre = "opera.exe", EnLocal = false, UnPerfil = true,
                ExeAlt = new[] { @"%LOCALAPPDATA%\Programs\Opera\opera.exe", @"%ProgramFiles%\Opera\opera.exe" } },
            new Def { Id = "operagx", Nombre = "Opera GX", RutaDatos = @"Opera Software\Opera GX Stable", ExeNombre = "opera.exe", EnLocal = false, UnPerfil = true,
                ExeAlt = new[] { @"%LOCALAPPDATA%\Programs\Opera GX\opera.exe", @"%ProgramFiles%\Opera GX\opera.exe" } },
        };

        public static string UltimoLanzado;       // para las pruebas (EXE_NAV_PRUEBA)
        static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_NAV_PRUEBA"));
        static string DirPrueba => Environment.GetEnvironmentVariable("EXE_NAV_DIR");

        // ----------------- detección -----------------
        public static List<Nav> Detectar()
        {
            var lista = new List<Nav>();
            try
            {
                var falso = DirPrueba;
                if (!string.IsNullOrEmpty(falso))
                {
                    // navegadores de mentira: cada subcarpeta es uno (tipo Chrome)
                    if (Directory.Exists(falso))
                        foreach (var d in Directory.GetDirectories(falso).OrderBy(x => x))
                        {
                            var ud = Path.Combine(d, "User Data");
                            if (!Directory.Exists(ud)) continue;
                            var n = new Nav { Id = Path.GetFileName(d), Nombre = Path.GetFileName(d), Exe = Path.Combine(d, "fake.exe"), UserData = ud };
                            n.Perfiles = LeerPerfiles(ud);
                            if (n.Perfiles.Count > 0) lista.Add(n);
                        }
                    lista.AddRange(Firefox());        // Firefox de mentira si EXE_NAV_FF_INI está puesto
                    return lista;
                }

                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                foreach (var def in Defs)
                {
                    var ud = Path.Combine(def.EnLocal ? local : roaming, def.RutaDatos);
                    if (!Directory.Exists(ud)) continue;
                    var exe = BuscarExe(def);
                    if (exe == null) continue;
                    var n = new Nav { Id = def.Id, Nombre = def.Nombre, Exe = exe, UserData = ud, TipoArg = def.UnPerfil ? "ninguno" : "chromium" };
                    n.Perfiles = def.UnPerfil ? new List<Perfil> { new Perfil { Dir = "", Nombre = "Perfil principal", Cuenta = CuentaOpera(ud) } }
                                              : LeerPerfiles(ud);
                    if (n.Perfiles.Count > 0) lista.Add(n);
                }
                lista.AddRange(Firefox());
            }
            catch (Exception ex) { App.Log("navegadores detectar", ex); }
            return lista;
        }

        // lee los perfiles de "User Data\Local State" (profile.info_cache). Todo SIN cifrar.
        static List<Perfil> LeerPerfiles(string userData)
        {
            var r = new List<Perfil>();
            try
            {
                var ls = Path.Combine(userData, "Local State");
                Dictionary<string, object> info = null; List<string> orden = null;
                if (File.Exists(ls))
                {
                    var raiz = D.Dic(Json.Leer(ls));
                    var prof = D.Dic(D.Get(raiz, "profile"));
                    info = D.Dic(D.Get(prof, "info_cache"));
                    var o = D.Get(prof, "profiles_order");
                    if (o != null) orden = D.Lista(o);
                }
                if (info != null && info.Count > 0)
                {
                    IEnumerable<string> dirs = info.Keys;
                    if (orden != null && orden.Count > 0) dirs = orden.Where(info.ContainsKey).Concat(info.Keys.Where(k => !orden.Contains(k)));
                    foreach (var dir in dirs)
                    {
                        var d = D.Dic(info[dir]);
                        string nombre = D.Str(D.Get(d, "name"));
                        if (string.IsNullOrWhiteSpace(nombre)) nombre = D.Str(D.Get(d, "shortcut_name"));
                        if (string.IsNullOrWhiteSpace(nombre)) nombre = dir == "Default" ? "Perfil principal" : dir;
                        string cuenta = D.Str(D.Get(d, "user_name"));
                        if (string.IsNullOrWhiteSpace(cuenta)) cuenta = D.Str(D.Get(d, "gaia_name"));
                        r.Add(new Perfil { Dir = dir, Nombre = nombre.Trim(), Cuenta = (cuenta ?? "").Trim() });
                    }
                }
                else
                {
                    // sin Local State legible: al menos mira si hay carpeta Default / Profile N
                    foreach (var sub in new[] { "Default" }.Concat(Directory.Exists(userData)
                        ? Directory.GetDirectories(userData).Select(Path.GetFileName).Where(x => x.StartsWith("Profile ")) : new string[0]))
                        if (Directory.Exists(Path.Combine(userData, sub)))
                            r.Add(new Perfil { Dir = sub, Nombre = sub == "Default" ? "Perfil principal" : sub, Cuenta = "" });
                }
            }
            catch (Exception ex) { App.Log("navegadores perfiles", ex); }
            return r;
        }

        // Firefox no es tipo Chrome: los perfiles van en %APPDATA%\Mozilla\Firefox\profiles.ini y se abren con -P "nombre".
        static List<Nav> Firefox()
        {
            var r = new List<Nav>();
            try
            {
                string ini, exe, ffDir; bool fake = false;
                var ffIni = Environment.GetEnvironmentVariable("EXE_NAV_FF_INI");
                if (!string.IsNullOrEmpty(DirPrueba))
                {
                    if (string.IsNullOrEmpty(ffIni) || !File.Exists(ffIni)) return r;
                    ini = ffIni; ffDir = Path.GetDirectoryName(ffIni); exe = Path.Combine(ffDir, "firefox-fake.exe"); fake = true;
                }
                else
                {
                    ffDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mozilla", "Firefox");
                    ini = Path.Combine(ffDir, "profiles.ini");
                    if (!File.Exists(ini)) return r;
                    exe = BuscarExeSimple("firefox.exe", new[] { @"%ProgramFiles%\Mozilla Firefox\firefox.exe", @"%ProgramFiles(x86)%\Mozilla Firefox\firefox.exe" });
                    if (exe == null) return r;
                }
                var nav = new Nav { Id = "firefox", Nombre = "Mozilla Firefox", Exe = exe, TipoArg = "firefox" };
                var secciones = LeerIni(ini);
                foreach (var sec in secciones)
                {
                    if (!sec.Key.StartsWith("Profile")) continue;
                    sec.Value.TryGetValue("Name", out var nombre);
                    sec.Value.TryGetValue("Path", out var ruta);
                    if (string.IsNullOrWhiteSpace(nombre)) continue;
                    string cuenta = "";
                    if (!fake && !string.IsNullOrWhiteSpace(ruta))
                    {
                        sec.Value.TryGetValue("IsRelative", out var rel);
                        var carpeta = rel != "0" ? Path.Combine(ffDir, ruta.Replace('/', Path.DirectorySeparatorChar)) : ruta;
                        cuenta = CuentaFirefox(carpeta);
                    }
                    nav.Perfiles.Add(new Perfil { Dir = nombre.Trim(), Nombre = nombre.Trim(), Cuenta = cuenta });
                }
                if (nav.Perfiles.Count > 0) r.Add(nav);
            }
            catch (Exception ex) { App.Log("navegadores firefox", ex); }
            return r;
        }

        // archivo .ini (profiles.ini): secciones [X] con claves clave=valor
        static Dictionary<string, Dictionary<string, string>> LeerIni(string ruta)
        {
            var secciones = new Dictionary<string, Dictionary<string, string>>();
            Dictionary<string, string> act = null;
            foreach (var bruto in File.ReadAllLines(ruta))
            {
                var linea = bruto.Trim();
                if (linea.Length == 0 || linea[0] == ';' || linea[0] == '#') continue;
                if (linea[0] == '[' && linea.EndsWith("]")) { var n = linea.Substring(1, linea.Length - 2); act = new Dictionary<string, string>(); secciones[n] = act; continue; }
                int i = linea.IndexOf('=');
                if (i > 0 && act != null) act[linea.Substring(0, i).Trim()] = linea.Substring(i + 1).Trim();
            }
            return secciones;
        }

        // el correo de la cuenta de Firefox, si ha iniciado sesión (signedInUser.json). Sin cifrar; mejor esfuerzo.
        static string CuentaFirefox(string carpeta)
        {
            try
            {
                var f = Path.Combine(carpeta, "signedInUser.json");
                if (!File.Exists(f)) return "";
                var raiz = D.Dic(Json.Leer(f));
                var cuenta = D.Dic(D.Get(raiz, "accountData"));
                return D.Str(D.Get(cuenta, "email")) ?? "";
            }
            catch { return ""; }
        }

        static string CuentaOpera(string userData)
        {
            try
            {
                var prefs = Path.Combine(userData, "Preferences");
                if (!File.Exists(prefs)) return "";
                var raiz = D.Dic(Json.Leer(prefs));
                var cuentas = D.Dic(D.Get(raiz, "account_info"));
                return D.Str(D.Get(cuentas, "email")) ?? "";
            }
            catch { return ""; }
        }

        static string BuscarExe(Def def) => BuscarExeSimple(def.ExeNombre, def.ExeAlt);

        static string BuscarExeSimple(string exeNombre, string[] alternativas)
        {
            // 1) App Paths del registro (lo apunta cada navegador al instalarse)
            foreach (var raiz in new[] { "HKEY_CURRENT_USER", "HKEY_LOCAL_MACHINE" })
                foreach (var w in new[] { @"\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\", @"\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\" })
                    try
                    {
                        if (Microsoft.Win32.Registry.GetValue(raiz + w + exeNombre, null, null) is string v)
                        {
                            v = v.Trim().Trim('"');
                            if (File.Exists(v)) return v;
                        }
                    }
                    catch { }
            // 2) sitios típicos de instalación
            foreach (var alt in alternativas)
            {
                var p = Environment.ExpandEnvironmentVariables(alt);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        // ----------------- abrir -----------------
        public static void Abrir(Nav n, Perfil p)
        {
            try
            {
                string args;
                switch (n.TipoArg)
                {
                    case "firefox": args = string.IsNullOrEmpty(p.Dir) ? "" : "-P \"" + p.Dir + "\""; break;
                    case "ninguno": args = ""; break;
                    default: args = string.IsNullOrEmpty(p.Dir) ? "" : "--profile-directory=\"" + p.Dir + "\""; break;
                }
                UltimoLanzado = n.Id + "|" + p.Dir + "|" + args;
                if (Prueba) { Marcar("Prueba: abriría " + n.Nombre + " (" + p.Nombre + ")."); return; }
                if (!File.Exists(n.Exe)) { Marcar("No encuentro " + n.Nombre + " para abrirlo."); return; }
                Process.Start(new ProcessStartInfo(n.Exe, args) { UseShellExecute = true });
                Marcar("Abriendo " + n.Nombre + " con tu perfil «" + p.Nombre + "».");
            }
            catch (Exception ex) { App.Log("navegadores abrir", ex); Marcar("No he podido abrir " + n.Nombre + ": " + ex.Message); }
        }

        // ----------------- ventana -----------------
        public static Form Ventana;
        static System.Windows.Forms.Panel contenedor;
        static Point? arrastre;
        static bool saliendo;
        static string aviso = "";

        static void Marcar(string t) { aviso = t ?? ""; try { Ventana?.Invalidate(); } catch { } }

        public static void Mostrar()
        {
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Construir(); return; }
            saliendo = false; aviso = "";
            Tema.Recolorear();
            var f = new Form
            {
                Text = "Mis navegadores", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(NW, NH)
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", NW - 40, 10, 28, 28, () => Ventana.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            var refrescar = HBoton.Nuevo("↻", NW - 74, 10, 28, 28, Construir, 11); refrescar.ForeColor = Tema.TC(255);
            var tip = new ToolTip(); tip.SetToolTip(refrescar, "Volver a mirar (por si has instalado un navegador nuevo).");
            contenedor = new System.Windows.Forms.Panel { Location = new Point(12, 100), Size = new Size(NW - 24, NH - 100 - 70), BackColor = Tema.F, AutoScroll = true };
            G.DobleBuffer(contenedor);
            f.Controls.Add(cerrar);
            f.Controls.Add(refrescar);
            f.Controls.Add(contenedor);
            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("navegadores ventana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left && e.Y < 46) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { Ventana.Left += e.X - arrastre.Value.X; Ventana.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Ventana.Hide(); };
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Ventana.Hide(); } };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
            G.Escalar(f);
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else { var wa = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2); }
            Ventana = f;
            Herramientas.Registrar(f);
            Construir();
            f.Show();
        }

        public static void CerrarTodo()
        {
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }

        // rehace la lista de navegadores y perfiles
        static void Construir()
        {
            if (contenedor == null || contenedor.IsDisposed) return;
            contenedor.SuspendLayout();
            foreach (Control c in contenedor.Controls.Cast<Control>().ToArray()) { contenedor.Controls.Remove(c); c.Dispose(); }
            var navs = Detectar();
            int anchoBase = (int)Math.Round(contenedor.ClientSize.Width / App.K) - 24;
            int y = 4;
            if (navs.Count == 0)
            {
                var l = new Label { AutoSize = false, Size = new Size(anchoBase, 80), Location = new Point(4, y), BackColor = Tema.F, ForeColor = Color.FromArgb(220, 220, 220),
                    Font = G.Fnt("Arial", 9), Text = "No encuentro ningún navegador instalado (Edge, Chrome, Brave, Vivaldi, Opera...).\n\nSi acabas de instalar uno, cierra y vuelve a abrir esta ventana." };
                contenedor.Controls.Add(l);
            }
            else foreach (var n in navs)
            {
                var tit = new Label { AutoSize = true, Location = new Point(2, y), BackColor = Tema.F, ForeColor = Tema.TC(255), Font = G.Fnt("Arial", 11, FontStyle.Bold), Text = n.Nombre };
                contenedor.Controls.Add(tit); y += 30;
                foreach (var perfil in n.Perfiles)
                {
                    var nn = n; var pp = perfil;
                    var b = HBoton.Nuevo("▶  " + perfil.Nombre, 6, y, 270, 36, () => Abrir(nn, pp));
                    b.AutoEllipsis = true;
                    var tc = new ToolTip(); tc.SetToolTip(b, perfil.Nombre + (string.IsNullOrEmpty(perfil.Cuenta) ? "" : "\n" + perfil.Cuenta));
                    contenedor.Controls.Add(b);
                    if (!string.IsNullOrEmpty(perfil.Cuenta))
                    {
                        var lc = new Label { AutoSize = false, AutoEllipsis = true, Size = new Size(anchoBase - 286, 36), Location = new Point(286, y), BackColor = Tema.F, ForeColor = Color.FromArgb(150, 150, 150),
                            Font = G.Fnt("Arial", 8), TextAlign = ContentAlignment.MiddleLeft, Text = perfil.Cuenta };
                        contenedor.Controls.Add(lc);
                    }
                    y += 42;
                }
                y += 12;
            }
            // escalar los controles recién creados (la ventana ya está a escala)
            foreach (Control c in contenedor.Controls) c.Scale(new SizeF(App.K, App.K));
            contenedor.ResumeLayout();
            contenedor.Invalidate();
        }

        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, NW, NH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, NW - 2, NH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, NW - 12, 46); g.DrawLine(pen, 12, NH - 64, NW - 12, NH - 64); }
            var nombre = "Mis navegadores";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, NW - 210);
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fp = G.FntP("Arial", 8)) using (var fpp = G.FntP("Arial", 7.5))
            using (var gris = new SolidBrush(Color.FromArgb(150, 150, 150))) using (var claro = new SolidBrush(Color.FromArgb(220, 220, 220)))
            using (var verde = new SolidBrush(Color.FromArgb(70, 220, 110)))
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                g.DrawString("Elige un perfil y lo abro en tu navegador, ya con tu cuenta iniciada.", fp, claro, 16, 60);
                g.DrawString("No toco tus contraseñas: solo abro tu navegador de siempre.", fpp, gris, 16, 78);
                if (!string.IsNullOrEmpty(aviso))
                    using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                        g.DrawString(aviso, fs, verde, new RectangleF(16, NH - 58, NW - 32, 18), sf);
                g.DrawString("· Se abre en una ventana de tu navegador normal, no dentro de c00lgui.", fpp, gris, 16, NH - 38);
                g.DrawString("· Para ver YouTube sin anuncios dentro de c00lgui, usa el botón «Browser integrado».", fpp, gris, 16, NH - 22);
            }
        }
    }
}
