// =====================================================================
//  YOUTUBE SIN ANUNCIOS ("c00lgui youtube"): un navegador mini SOLO para YouTube, sin anuncios.
//   - Va con WebView2 (el motor de Edge que ya trae Windows 11): el código que lo toca está en YouTubeVista.cs.
//   - Dos capas: 1) uBlock Origin Lite (se baja solo de GitHub la primera vez y se mira si hay versión nueva cada
//     7 días) y 2) la de c00lgui (Script: quita los anuncios del JSON de YouTube, esconde los huecos, salta el anuncio
//     si aun así sale y quita el aviso de "bloqueador"). Si una falla, queda la otra.
//   - Ligero: una sola ventana, solo YouTube, minimizado gasta menos memoria; al cerrar se cierra del todo.
//   - Lo suyo (sesión de YouTube, uBlock) vive en %LOCALAPPDATA%\ASSISTENTE-O-NS\youtube (nunca en la carpeta del programa).
//  Pruebas: EXE_YT_DIR = otra carpeta para eso; EXE_YT_MUDO = sin sonido.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class YouTube
    {
        public const int HB = 46;                // alto de la barra de arriba (tamaño base)
        public const string Inicio = "https://www.youtube.com/";
        public static Form Ventana;
        public static YtVista Vista;
        // también se cambian desde Ajustes > Voz y YouTube
        public static void PonerUblock(bool si) { App.Aj.YtUblock = si; App.Aj.Guardar(); if (Vista != null) _ = Vista.UBlockSiNo(si); }
        public static void PonerLigero(bool si) { App.Aj.YtH264 = si; App.Aj.Guardar(); if (Vista != null) _ = Vista.CambiarScript(); }
        public static bool Ocupada => trabajandoUb;
        public static string Estado = "";        // línea de uBlock (bajando, actualizado, error...)
        public static string Problema = "";      // si no se puede abrir (faltan cosas): se dibuja en medio
        static Control cuerpo;
        static TextBox tBuscar;
        static Control marcoBuscar;
        static Button bAtras, bAdel, bInicio, bRecargar, bMenu, bMin, bMax, bCerrar, bArreglar, bBuscar, bAyuda;
        static Control ayuda;             // la tarjeta "cómo va" (la primera vez sale sola)
        static Label zonaEstado;           // invisible, encima del estado: para su explicación al pasar el ratón
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        static bool completa, maxim;
        static Rectangle antes;
        static bool trabajandoUb;

        public static string Dir
        {
            get
            {
                var d = Environment.GetEnvironmentVariable("EXE_YT_DIR");
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "youtube");
                return d;
            }
        }
        public static bool Mudo => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_YT_MUDO"));
        static string ExeDir => AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string[] Dlls = { "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll" };
        public static bool HayKit => Dlls.All(d => File.Exists(Path.Combine(ExeDir, d)));
        /// el "WebView2 Runtime" de Microsoft (viene con Windows 11; en Windows 10 casi siempre también)
        public static string Runtime()
        {
            const string id = @"\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
            foreach (var k in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node" + id, @"HKEY_LOCAL_MACHINE\SOFTWARE" + id, @"HKEY_CURRENT_USER\Software" + id })
            {
                try { if (Microsoft.Win32.Registry.GetValue(k, "pv", null) is string v && v != "" && v != "0.0.0.0") return v; } catch { }
            }
            return null;
        }

        // ---------- qué se queda dentro ----------
        public static bool EsYouTube(string url)
        {
            if (!Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out var u)) return false;
            var h = u.Host.ToLowerInvariant();
            return h == "youtu.be" || h == "youtube.com" || h.EndsWith(".youtube.com");
        }
        public static bool Permitido(string url)
        {
            if (string.IsNullOrEmpty(url) || url.StartsWith("about:") || url.StartsWith("data:") || url.StartsWith("blob:")) return true;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
            if (u.Scheme != "https" && u.Scheme != "http") return false;
            var h = u.Host.ToLowerInvariant();
            bool de(string d) => h == d || h.EndsWith("." + d);
            return de("youtube.com") || de("youtu.be") || de("youtube-nocookie.com") || de("google.com");   // google.com = iniciar sesión
        }
        public static string UltimoFuera = "";   // lo último que se mandó al navegador normal (en pruebas no se abre)
        static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_YT_PRUEBA"));
        public static void AbrirFuera(string url)
        {
            if (string.IsNullOrEmpty(url) || !(url.StartsWith("https://") || url.StartsWith("http://") || url.StartsWith("mailto:"))) return;
            UltimoFuera = url;
            if (Prueba) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { App.Log("youtube abrir fuera", ex); }
        }
        // webs de anuncios que la capa de c00lgui corta (aunque uBlock no esté)
        public static readonly string[] Cortar =
        {
            "*://*.doubleclick.net/*", "*://*.googlesyndication.com/*", "*://*.googleadservices.com/*",
            "*://*.youtube.com/pagead/*", "*://*.youtube.com/api/stats/ads*", "*://*.youtube.com/get_midroll_*", "*://*.youtube.com/pcs/activeview*",
        };

        // ---------- abrir ----------
        public static void Mostrar() => Mostrar(null);
        public static void Mostrar(string url)
        {
            if (Ventana != null && !Ventana.IsDisposed)
            {
                if (!string.IsNullOrEmpty(url) && Vista != null && Vista.Listo) Vista.Ir(url);
                if (Ventana.WindowState == FormWindowState.Minimized) Ventana.WindowState = FormWindowState.Normal;
                Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Ahorro.Ya(); return;
            }
            Tema.Recolorear();
            Problema = ""; Estado = "";
            var f = new YtForm
            {
                Text = "YouTube · c00lgui", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = true, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), TopMost = false, KeyPreview = true,
                MinimumSize = new Size(G.Z(640), G.Z(400))
            };
            try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            G.DobleBuffer(f);
            bAtras = HBoton.Nuevo("◀", 0, 0, 10, 10, () => Vista?.Atras(), 10);
            bAdel = HBoton.Nuevo("▶", 0, 0, 10, 10, () => Vista?.Adelante(), 10);
            bInicio = HBoton.Nuevo("⌂", 0, 0, 10, 10, () => Vista?.Ir(Inicio), 12);
            bRecargar = HBoton.Nuevo("⟳", 0, 0, 10, 10, () => Vista?.Recargar(), 12);
            bMenu = HBoton.Nuevo("OPCIONES ▾", 0, 0, 10, 10, () => Opciones(), 8.5);
            bAyuda = HBoton.Nuevo("¿CÓMO VA?", 0, 0, 10, 10, () => MostrarAyuda(!ayuda.Visible), 8.5);
            bBuscar = HBoton.Nuevo("BUSCAR", 0, 0, 10, 10, () => Buscar(tBuscar.Text), 8.5);
            bMin = HBoton.Nuevo("_", 0, 0, 10, 10, () => Ventana.WindowState = FormWindowState.Minimized, 10);
            bMax = HBoton.Nuevo("□", 0, 0, 10, 10, Maximizar, 10);
            bCerrar = HBoton.Nuevo("X", 0, 0, 10, 10, () => Ventana.Close(), 10);
            bArreglar = HBoton.Nuevo("BAJARLO DE MICROSOFT", 0, 0, 10, 10, () => AbrirFuera("https://developer.microsoft.com/microsoft-edge/webview2/"), 9);
            bArreglar.Visible = false;
            var tt = new ToolTip();
            tt.AutoPopDelay = 15000; tt.InitialDelay = 300;
            tt.SetToolTip(bAtras, "Atrás (vídeo anterior)"); tt.SetToolTip(bAdel, "Adelante"); tt.SetToolTip(bInicio, "Ir a la portada de YouTube"); tt.SetToolTip(bRecargar, "Recargar la página (F5)");
            tt.SetToolTip(bMenu, "Ajustes del navegador: protecciones, vídeo ligero, pausar al minimizar…");
            tt.SetToolTip(bAyuda, "Explica cómo funciona todo esto");
            tt.SetToolTip(bBuscar, "Buscar en YouTube (o pulsa Enter)");
            tt.SetToolTip(bMin, "Minimizar (gasta menos memoria)"); tt.SetToolTip(bMax, "Maximizar"); tt.SetToolTip(bCerrar, "Cerrar del todo");
            zonaEstado = new Label { BackColor = Color.Transparent, Text = "" };
            zonaEstado.MouseDown += (s, e) => MostrarAyuda(true);
            tt.SetToolTip(zonaEstado, "Las 2 protecciones contra anuncios:\n  1) uBlock Origin Lite (la principal)\n  2) la de c00lgui (por si la 1 falla)\nVerde = las dos van. Amarillo = solo la de c00lgui.\nDebajo: cuántos anuncios se han quitado.");
            marcoBuscar = new System.Windows.Forms.Panel { BackColor = Tema.TC(255) };
            var dentro = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1) };
            tBuscar = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 10) };
            tBuscar.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Buscar(tBuscar.Text); } };
            dentro.Controls.Add(tBuscar); marcoBuscar.Controls.Add(dentro);
            marcoBuscar.Resize += (s, e) =>
            {
                dentro.Size = new Size(marcoBuscar.Width - 2, marcoBuscar.Height - 2);
                tBuscar.Location = new Point(G.Z(8), Math.Max(0, (dentro.Height - tBuscar.Height) / 2)); tBuscar.Width = dentro.Width - G.Z(14);
            };
            cuerpo = new System.Windows.Forms.Panel { BackColor = Tema.F };
            cuerpo.Paint += (s, e) => Seguro(() => PintarCuerpo(e.Graphics));
            f.Controls.AddRange(new Control[] { bAtras, bAdel, bInicio, bRecargar, marcoBuscar, bBuscar, zonaEstado, bAyuda, bMenu, bMin, bMax, bCerrar, cuerpo });
            cuerpo.Controls.Add(bArreglar);
            ayuda = CrearAyuda();
            cuerpo.Controls.Add(ayuda);
            tBuscar.HandleCreated += (s, e) => SendMessage(tBuscar.Handle, 0x1501, (IntPtr)1, "Busca o pega un enlace…");   // texto de pista
            f.Paint += (s, e) => Seguro(() => PintarBarra(e.Graphics));
            f.Resize += (s, e) => Seguro(() => { Colocar(); if (Vista != null) Vista.Minimizado(f.WindowState == FormWindowState.Minimized); });
            f.ResizeEnd += (s, e) => Guardar();
            f.Move += (s, e) => { if (!completa && f.WindowState == FormWindowState.Normal) f.Invalidate(); };
            f.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.L) { tBuscar.Focus(); tBuscar.SelectAll(); e.Handled = true; }
                else if (e.KeyCode == Keys.F5) { Vista?.Recargar(); e.Handled = true; }
            };
            f.FormClosed += (s, e) => { Guardar(); Seguro(() => Vista?.Cerrar()); Vista = null; App.Aj.Guardar(); };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
            // tamaño: lo de la última vez o 1100x720 (sin pasarse de la pantalla)
            Rectangle wa = Screen.FromControl(App.Panel != null && !App.Panel.IsDisposed ? (Control)App.Panel : f).WorkingArea;
            var r = Recordada();
            if (r.HasValue && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(r.Value))) f.Bounds = r.Value;
            else
            {
                int w = Math.Min(G.Z(1100), wa.Width * 95 / 100), h = Math.Min(G.Z(720), wa.Height * 95 / 100);
                f.Bounds = new Rectangle(wa.Left + (wa.Width - w) / 2, wa.Top + (wa.Height - h) / 2, w, h);
            }
            if (Prueba) f.Location = new Point(-5000, 100);
            Ventana = f;
            Herramientas.Registrar(f);
            maxim = completa = false;
            Colocar();
            f.Show();
            if (!App.Aj.YtAyuda) MostrarAyuda(true);
            _ = Arrancar(string.IsNullOrEmpty(url) ? Inicio : url);
        }

        public static void CerrarTodo()
        {
            if (Ventana != null && !Ventana.IsDisposed) { try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("youtube", ex); } }

        static async Task Arrancar(string url)
        {
            if (!Environment.Is64BitProcess) { Problema = "El navegador mini necesita Windows de 64 bits."; Repintar(); return; }
            if (!HayKit) { Problema = "Faltan los archivos del navegador junto a EXE.exe (Microsoft.Web.WebView2…). Vuelve a bajar c00lgui de GitHub."; Repintar(); return; }
            if (Runtime() == null)
            {
                Problema = "Falta el «WebView2 Runtime» de Microsoft (viene con Windows 11). Bájalo gratis de Microsoft y vuelve a abrir esto.";
                bArreglar.Visible = true; Colocar(); Repintar(); return;
            }
            try
            {
                Directory.CreateDirectory(Dir);
                var ub = UBlockLocal();
                await IniciarVista(url, ub);
                if (ub == null) await BajarUBlock(false);
                else if (TocaMirar()) _ = BajarUBlock(true);
            }
            catch (Exception ex)
            {
                if (ex is FileNotFoundException || ex is DllNotFoundException || ex is BadImageFormatException || ex.GetType().Name.Contains("RuntimeNotFound"))
                    Problema = "No se pudo abrir el motor del navegador (WebView2). Prueba a instalar el «WebView2 Runtime» de Microsoft.";
                else Problema = "No se pudo abrir el navegador: " + ex.Message;
                bArreglar.Visible = true; Colocar();
                App.Log("youtube arrancar", ex);
                Repintar();
            }
        }

        // separada (y sin inline) para que las DLL de WebView2 solo se carguen aquí
        [MethodImpl(MethodImplOptions.NoInlining)]
        static async Task IniciarVista(string url, string ub)
        {
            var v = new YtVista();
            v.Cambio += () => { try { Ventana?.BeginInvoke((Action)Repintar); } catch { } };
            v.PantallaCompleta += si => Seguro(() => PantallaCompleta(si));
            Vista = v; Ahorro.Empezar();
            await v.Iniciar(cuerpo, Path.Combine(Dir, "datos"), url, ub, ub == null ? null : Path.GetFileName(ub));
            if (AyudaVisible) ayuda.BringToFront();   // la ayuda, siempre encima del vídeo
        }

        public static void Buscar(string t)
        {
            t = (t ?? "").Trim(); if (t == "" || Vista == null) return;
            if (EsYouTube(t)) Vista.Ir(t);
            else if (EsYouTube("https://" + t)) Vista.Ir("https://" + t);
            else Vista.Ir("https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(t));
            Vista.Control?.Focus();
        }

        // ---------- uBlock Origin Lite ----------
        /// 2026.923.1500 -> versión de verdad: como texto, la de septiembre (9) parecería más nueva que la de octubre (10)
        public static Version UbVer(string t) => Version.TryParse(System.Text.RegularExpressions.Regex.Match(t ?? "", @"\d+(\.\d+){1,3}").Value, out var v) ? v : new Version(0, 0);
        static string UbRaiz => Path.Combine(Dir, "ubol");
        /// la carpeta de la versión que hay bajada (la más nueva con manifest.json), o null
        public static string UBlockLocal()
        {
            try
            {
                if (!Directory.Exists(UbRaiz)) return null;
                return Directory.GetDirectories(UbRaiz).Where(d => File.Exists(Path.Combine(d, "manifest.json")) && !d.EndsWith("_tmp"))
                    .OrderByDescending(d => UbVer(Path.GetFileName(d))).FirstOrDefault();
            }
            catch { return null; }
        }
        /// qué versión está metida en el navegador (para no volver a instalarla cada vez)
        public static string UBlockCargado() { try { var a = Path.Combine(Dir, "ubol_cargado.txt"); return File.Exists(a) ? File.ReadAllText(a).Trim() : ""; } catch { return ""; } }
        public static void UBlockCargado(string tag) { try { File.WriteAllText(Path.Combine(Dir, "ubol_cargado.txt"), tag ?? ""); } catch { } }
        static bool TocaMirar() => !DateTime.TryParse(App.Aj.YtMirado, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) || (DateTime.Now - d).TotalDays >= 7;
        static string GitHubApi => Environment.GetEnvironmentVariable("EXE_YT_GITHUB") is string g && g != "" ? g : "https://api.github.com/repos/uBlockOrigin/uBOL-home/releases/latest";

        /// baja la última versión de GitHub. actualizar = solo si es más nueva que la que hay (en silencio si no hay nada)
        public static async Task BajarUBlock(bool actualizar)
        {
            if (trabajandoUb) return;
            trabajandoUb = true;
            try
            {
                if (!actualizar) { Estado = "bajando uBlock Origin Lite de GitHub…"; Repintar(); }
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) })
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("c00lgui");
                    var j = D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(await http.GetStringAsync(GitHubApi)));
                    var tag = D.Str(D.Get(j, "tag_name")) ?? "";
                    var asset = D.Arr(D.Get(j, "assets")).Select(D.Dic).FirstOrDefault(a => (D.Str(D.Get(a, "name")) ?? "").EndsWith(".chromium.zip"));
                    var bajar = D.Str(D.Get(asset, "browser_download_url"));
                    if (tag == "" || bajar == null || tag.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !bajar.StartsWith("https://github.com/uBlockOrigin/") && !bajar.StartsWith("http://127.0.0.1"))
                        throw new Exception("GitHub no da la versión de uBlock");
                    App.Aj.YtMirado = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); App.Aj.Guardar();
                    var local = UBlockLocal();
                    if (local != null && (Path.GetFileName(local) == tag || UbVer(Path.GetFileName(local)) > UbVer(tag))) { if (!actualizar) Estado = ""; else Estado = "uBlock ya está al día"; Repintar(); return; }
                    if (D.Num(D.Get(asset, "size")) > 80 * 1024 * 1024) throw new Exception("el archivo de uBlock es demasiado grande");
                    Estado = "bajando uBlock Origin Lite " + tag + "…"; Repintar();
                    Directory.CreateDirectory(UbRaiz);
                    var zip = Path.Combine(UbRaiz, "_bajando.zip");
                    using (var r = await http.GetAsync(bajar, HttpCompletionOption.ResponseHeadersRead))
                    {
                        r.EnsureSuccessStatusCode();
                        using (var o = File.Create(zip)) await r.Content.CopyToAsync(o);
                    }
                    var tmp = Path.Combine(UbRaiz, tag + "_tmp");
                    var fin = Path.Combine(UbRaiz, tag);
                    await Task.Run(() =>
                    {
                        if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                        ZipFile.ExtractToDirectory(zip, tmp);   // .NET 4.6.2+: no deja salir de la carpeta
                        File.Delete(zip);
                        if (!File.Exists(Path.Combine(tmp, "manifest.json"))) throw new Exception("el zip de uBlock no trae manifest.json");
                        if (Directory.Exists(fin)) Directory.Delete(fin, true);
                        Directory.Move(tmp, fin);
                    });
                    if (Vista != null && Vista.Listo)
                    {
                        await Vista.PonerUBlock(fin, tag);
                        if (!actualizar) { await Task.Delay(2500); Vista.Recargar(); }
                    }
                    // las versiones viejas fuera (si el navegador aún las tiene abiertas, la próxima vez)
                    foreach (var d in Directory.GetDirectories(UbRaiz)) if (d != fin) { try { Directory.Delete(d, true); } catch { } }
                    Estado = actualizar && local != null ? "uBlock actualizado a " + tag : "";
                }
            }
            catch (Exception ex)
            {
                App.Log("youtube ublock", ex);
                Estado = UBlockLocal() == null ? "no se pudo bajar uBlock (sigue la protección de c00lgui). Prueba OPCIONES > Actualizar uBlock." : "no se pudo mirar si hay uBlock nuevo";
            }
            finally { trabajandoUb = false; Repintar(); }
        }

        // ---------- menú ≡ ----------
        static void Opciones()
        {
            var m = new ContextMenuStrip { ShowCheckMargin = true, ShowImageMargin = false, ShowItemToolTips = true };
            ToolStripMenuItem Op(string t, bool marcado, string expl, Action a)
            {
                var i = new ToolStripMenuItem(t) { Checked = marcado, ToolTipText = expl }; i.Click += (s, e) => Seguro(a); m.Items.Add(i); return i;
            }
            void Titulo(string t) => m.Items.Add(new ToolStripLabel(t) { ForeColor = Color.Gray, Font = new Font(m.Font, FontStyle.Bold) });
            Titulo("PROTECCIÓN (la de c00lgui siempre va)");
            Op("Usar también uBlock Origin Lite (recomendado)", App.Aj.YtUblock,
                "La protección principal. Si alguna cosa de YouTube va rara, quítala un momento: la de c00lgui sigue quitando anuncios.",
                () => PonerUblock(!App.Aj.YtUblock));
            Op("Actualizar uBlock ahora", false, "c00lgui ya lo mira solo cada semana. Esto lo mira ya.", () => _ = BajarUBlock(UBlockLocal() != null));
            m.Items.Add(new ToolStripSeparator());
            Titulo("VÍDEO");
            Op("Vídeo ligero, para PCs viejos o portátiles", App.Aj.YtH264,
                "Pide los vídeos en H.264: el PC trabaja menos y gasta menos batería. Máximo 1080p.",
                () => PonerLigero(!App.Aj.YtH264));
            Op("Pausar el vídeo al minimizar", App.Aj.YtPausar,
                "Sin marcar, sigue sonando minimizado (va bien para escuchar música).",
                () => { App.Aj.YtPausar = !App.Aj.YtPausar; App.Aj.Guardar(); });
            m.Items.Add(new ToolStripSeparator());
            Titulo("PANEL");
            Op("Que el botón «YouTube» del panel abra aquí", App.Aj.YtPanel,
                "Sin marcar, el botón YouTube abre tu navegador de siempre (con anuncios). El botón «Browser integrado» abre siempre aquí.",
                () => { App.Aj.YtPanel = !App.Aj.YtPanel; App.Aj.Guardar(); });
            m.Items.Add(new ToolStripSeparator());
            Op("Abrir este vídeo en mi navegador de siempre", false, "Por si quieres compartirlo o guardarlo en marcadores.", () => AbrirFuera(Vista?.Direccion));
            Op("Abrir con mi cuenta (Chrome, Brave, Edge…)", false, "Elige un perfil de tu navegador normal y lo abro ya con tu cuenta iniciada.", Navegadores.Mostrar);
            Op("Cerrar sesión y borrar el historial de aquí", false, "Solo de este navegador: tu navegador de siempre no se toca.", BorrarDatos);
            Op("¿Cómo va todo esto?", false, null, () => MostrarAyuda(true));
            m.Closed += (s, e) => Ventana?.BeginInvoke((Action)(() => m.Dispose()));
            m.Show(bMenu, new Point(bMenu.Width - m.PreferredSize.Width, bMenu.Height));
        }

        static void BorrarDatos()
        {
            if (MessageBox.Show(Ventana, "Se cierra la sesión de YouTube y se borra su historial y caché de este navegador mini. ¿Seguro?", "c00lgui",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var datos = Path.Combine(Dir, "datos");
            CerrarTodo();
            Task.Run(async () =>
            {
                for (int i = 0; i < 20; i++)   // los procesos del navegador tardan un poco en irse
                {
                    try { if (Directory.Exists(datos)) Directory.Delete(datos, true); UBlockCargado(""); return; } catch { await Task.Delay(500); }
                }
            });
        }

        // ---------- ventana ----------
        static void Repintar() { if (Ventana == null || Ventana.IsDisposed) return; Ventana.Invalidate(); cuerpo?.Invalidate(); Botones(); }
        static void Botones()
        {
            if (bAtras == null) return;
            HBoton.Marcar(bAtras, false, Vista == null || !Vista.PuedeAtras);
            HBoton.Marcar(bAdel, false, Vista == null || !Vista.PuedeAdelante);
            if (Ventana != null) Ventana.Text = Vista != null && Vista.Titulo != "" ? Vista.Titulo + " · c00lgui" : "YouTube · c00lgui";
        }
        static void Colocar()
        {
            var f = Ventana; if (f == null || cuerpo == null) return;
            int W = f.ClientSize.Width, H = f.ClientSize.Height;
            if (completa) { foreach (Control c in f.Controls) c.Visible = c == cuerpo; cuerpo.Bounds = new Rectangle(0, 0, W, H); return; }
            foreach (Control c in f.Controls) c.Visible = true;
            int hb = G.Z(HB), m = G.Z(3), bh = G.Z(30), by = G.Z(8), bw = G.Z(32);
            int x = G.Z(212);
            foreach (var b in new[] { bAtras, bAdel, bInicio, bRecargar }) { b.Bounds = new Rectangle(x, by, bw, bh); x += bw + G.Z(4); }
            x += G.Z(6);
            int derecha = W - G.Z(10);
            bCerrar.Bounds = new Rectangle(derecha - G.Z(30), by, G.Z(30), bh); derecha -= G.Z(34);
            bMax.Bounds = new Rectangle(derecha - G.Z(30), by, G.Z(30), bh); derecha -= G.Z(34);
            bMin.Bounds = new Rectangle(derecha - G.Z(30), by, G.Z(30), bh); derecha -= G.Z(44);
            bMenu.Bounds = new Rectangle(derecha - G.Z(92), by, G.Z(92), bh); derecha -= G.Z(98);
            bAyuda.Bounds = new Rectangle(derecha - G.Z(86), by, G.Z(86), bh); derecha -= G.Z(94);
            int wb = Math.Max(G.Z(150), Math.Min(G.Z(420), derecha - x - G.Z(76) - G.Z(212)));
            marcoBuscar.Bounds = new Rectangle(x, by, wb, bh);
            bBuscar.Bounds = new Rectangle(marcoBuscar.Right + G.Z(4), by, G.Z(68), bh);
            zonaEstado.Bounds = new Rectangle(EstadoX, by, Math.Max(0, bAyuda.Left - G.Z(8) - EstadoX), bh);
            cuerpo.Bounds = new Rectangle(m, hb, W - 2 * m, H - hb - m);
            bArreglar.Bounds = new Rectangle((cuerpo.Width - G.Z(240)) / 2, cuerpo.Height / 2 + G.Z(30), G.Z(240), G.Z(34));
            int aw = Math.Min(G.Z(AW), cuerpo.Width - G.Z(20)), ah = Math.Min(G.Z(AH), cuerpo.Height - G.Z(20));
            ayuda.Bounds = new Rectangle((cuerpo.Width - aw) / 2, Math.Max(G.Z(10), (cuerpo.Height - ah) / 3), aw, ah);
            f.Invalidate();
        }
        static int EstadoX => bBuscar == null ? 0 : bBuscar.Right + G.Z(12);

        // ---------- la ayuda ("¿CÓMO VA?") ----------
        const int AW = 600, AH = 400;
        static readonly (string t, string d)[] Pasos =
        {
            ("Buscar", "Escribe arriba lo que quieras ver (o pega un enlace de YouTube) y pulsa Enter o BUSCAR."),
            ("Sin anuncios, solo", "No tienes que hacer nada: los anuncios se quitan solos con 2 protecciones, uBlock Origin Lite y la de c00lgui. Si un día YouTube rompe una, queda la otra."),
            ("Cómo saber que va", "Arriba en verde: «Sin anuncios (2 protecciones)». Debajo, cuántos anuncios se han quitado. En amarillo solo va la de c00lgui."),
            ("Solo YouTube", "Los enlaces de otras webs se abren en tu navegador de siempre. Puedes iniciar sesión con tu cuenta de YouTube como siempre."),
            ("OPCIONES", "Vídeo ligero para PCs viejos, pausar al minimizar y que el botón «YouTube» del panel también abra aquí."),
            ("Ligero", "Minimizado gasta mucha menos memoria. Al cerrarlo con la X se cierra del todo: no se queda nada abierto por detrás."),
        };
        static Control CrearAyuda()
        {
            var p = new System.Windows.Forms.Panel { BackColor = Color.FromArgb(12, 12, 12), Visible = false };
            G.DobleBuffer(p);
            var ok = HBoton.Nuevo("ENTENDIDO", 0, 0, 10, 10, () => MostrarAyuda(false), 9);
            p.Controls.Add(ok);
            p.Resize += (s, e) => ok.Bounds = new Rectangle(p.Width - G.Z(140), p.Height - G.Z(48), G.Z(124), G.Z(34));
            p.Paint += (s, e) => Seguro(() =>
            {
                var g = e.Graphics; float K = App.K; float W = p.Width / K, H = p.Height / K;
                g.ScaleTransform(K, K); g.TextRenderingHint = TextRenderingHint.AntiAlias;
                var acento = Tema.TC(255);
                using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, W - 2, H - 2);
                using (var ft = G.FntP("Arial", 12, FontStyle.Bold)) using (var fn = G.FntP("Arial", 9, FontStyle.Bold)) using (var fd = G.FntP("Arial", 8.5f))
                using (var br = new SolidBrush(acento)) using (var claro = new SolidBrush(Color.FromArgb(225, 225, 225))) using (var gris = new SolidBrush(Color.FromArgb(150, 150, 150)))
                using (var num = new SolidBrush(Tema.Txt))
                {
                    g.DrawString("CÓMO VA EL BROWSER INTEGRADO", ft, br, 18, 14);
                    g.DrawString("YouTube sin anuncios, dentro de c00lgui", fd, gris, 20, 36);
                    float y = 64;
                    for (int i = 0; i < Pasos.Length; i++)
                    {
                        g.FillEllipse(br, 20, y, 20, 20);
                        var n = (i + 1).ToString(); var sz = g.MeasureString(n, fn);
                        g.DrawString(n, fn, num, 30 - sz.Width / 2, y + 10 - sz.Height / 2);
                        g.DrawString(Pasos[i].t, fn, claro, 50, y);
                        var r = new RectangleF(50, y + 17, W - 70, 40);
                        g.DrawString(Pasos[i].d, fd, gris, r);
                        y += 17 + g.MeasureString(Pasos[i].d, fd, (int)(W - 70)).Height + 9;
                    }
                }
            });
            return p;
        }
        public static bool AyudaVisible => ayuda != null && ayuda.Visible;
        public static void MostrarAyuda(bool si)
        {
            if (ayuda == null) return;
            ayuda.Visible = si;
            if (si) { ayuda.BringToFront(); ayuda.Invalidate(); }
            else if (!App.Aj.YtAyuda) { App.Aj.YtAyuda = true; App.Aj.Guardar(); }
        }

        static void PintarBarra(Graphics g)
        {
            if (completa) return;
            var f = Ventana; float K = App.K;
            float W = f.ClientSize.Width / K, H = f.ClientSize.Height / K;
            g.ScaleTransform(K, K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, W, H, HB);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, W - 2, H - 2);
            var nombre = "Browser";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, 120);
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fp = G.FntP("Arial", 7.5f)) using (var fb = G.FntP("Arial", 7.5f, FontStyle.Bold))
            using (var gris = new SolidBrush(Color.FromArgb(140, 140, 140))) using (var verde = new SolidBrush(Color.FromArgb(70, 220, 110)))
            using (var amarillo = new SolidBrush(Color.FromArgb(240, 200, 80)))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 12, ty - 4);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 10, ty - 6);
                float wt = g.MeasureString(nombre, ft).Width;

                // el estado: las dos protecciones y lo quitado
                float ex = EstadoX / K, ew = bAyuda.Left / K - 8 - ex;
                if (ew < 40) return;
                string l1; Brush c1;
                if (Vista == null || !Vista.Listo) { l1 = Problema != "" ? "no disponible" : "abriendo…"; c1 = gris; }
                else if (Vista.UBlockActivo) { l1 = "✔ Sin anuncios (2 protecciones)"; c1 = verde; }
                else { l1 = "✔ Sin anuncios (1 protección)"; c1 = amarillo; }
                g.DrawString(l1, fb, c1, new RectangleF(ex, 9, ew, 14), sf);
                string l2 = Estado != "" ? Estado : Vista == null ? "" :
                    "anuncios quitados: " + (Vista.Quitados + Vista.Bloqueados) + " ahora · " + App.Aj.YtQuitados + " en total";
                g.DrawString(l2, fp, Estado != "" ? amarillo : gris, new RectangleF(ex, 25, ew, 14), sf);
            }
        }
        static void PintarCuerpo(Graphics g)
        {
            if (Vista != null && Vista.Listo) return;
            float K = App.K; float W = cuerpo.Width / K, H = cuerpo.Height / K;
            g.ScaleTransform(K, K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var f = G.FntP("Arial", 11, FontStyle.Bold)) using (var br = new SolidBrush(Problema != "" ? Color.FromArgb(255, 110, 110) : Tema.TC(255)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(Problema != "" ? Problema : "abriendo YouTube…", f, br, new RectangleF(40, 0, W - 80, H - 20), sf);
        }

        static void Maximizar()
        {
            var f = Ventana; if (f == null || completa) return;
            if (!maxim) { antes = f.Bounds; f.Bounds = Screen.FromControl(f).WorkingArea; maxim = true; }
            else { f.Bounds = antes; maxim = false; }
            bMax.Text = maxim ? "❐" : "□";
            Guardar();
        }
        internal static void DobleClicBarra() => Maximizar();
        internal static bool Completa => completa;

        static void PantallaCompleta(bool si)
        {
            var f = Ventana; if (f == null || si == completa) return;
            if (si) { if (!maxim) antes = f.Bounds; completa = true; f.TopMost = true; f.Bounds = Screen.FromControl(f).Bounds; }
            else { completa = false; f.TopMost = false; f.Bounds = maxim ? Screen.FromControl(f).WorkingArea : antes; }
            Colocar();
        }

        static Rectangle? Recordada()
        {
            var p = (App.Aj.YtVentana ?? "").Split(',').Select(s => int.TryParse(s, out var n) ? n : int.MinValue).ToArray();
            if (p.Length != 4 || p.Any(n => n == int.MinValue) || p[2] < 300 || p[3] < 200) return null;
            return new Rectangle(p[0], p[1], p[2], p[3]);
        }
        static void Guardar()
        {
            var f = Ventana; if (f == null || f.IsDisposed || completa || maxim || f.WindowState != FormWindowState.Normal || f.Left <= -4000) return;
            App.Aj.YtVentana = $"{f.Left},{f.Top},{f.Width},{f.Height}";
        }

        // la ventana sin borde de Windows que se puede estirar por los lados y arrastrar por la barra
        class YtForm : Form
        {
            protected override void WndProc(ref Message m)
            {
                const int WM_NCHITTEST = 0x84, WM_NCLBUTTONDBLCLK = 0xA3, HTCAPTION = 2;
                if (m.Msg == WM_NCLBUTTONDBLCLK && (int)m.WParam == HTCAPTION) { DobleClicBarra(); return; }
                base.WndProc(ref m);
                if (m.Msg != WM_NCHITTEST || Completa) return;
                var p = PointToClient(new Point(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16))));
                int b = G.Z(6);
                bool iz = p.X < b, de = p.X >= ClientSize.Width - b, ar = p.Y < b, ab = p.Y >= ClientSize.Height - b;
                if (!maxim && (iz || de || ar || ab))
                    m.Result = (IntPtr)(ar && iz ? 13 : ar && de ? 14 : ab && iz ? 16 : ab && de ? 17 : iz ? 10 : de ? 11 : ar ? 12 : 15);
                else if (p.Y < G.Z(HB)) m.Result = (IntPtr)HTCAPTION;
            }
        }

        // =====================================================================
        //  CAPA 2: el script de c00lgui. Va en cada página de YouTube antes que el suyo.
        //   - JSON.parse / Response.json / ytInitialPlayerResponse: fuera adPlacements, playerAds, adSlots…
        //   - CSS: fuera los huecos de anuncios (portada, lateral, banners) y el aviso de "bloqueador".
        //   - Vigía (cada 250 ms): si aun así sale un anuncio, lo silencia, lo pasa al final y pulsa "Saltar".
        //   - H.264 (opcional): dice que no sabe VP9/AV1, así YouTube manda H.264 (más fácil para PCs viejos).
        //  Avisa a c00lgui con chrome.webview.postMessage('ad:...') (una vez por página y tipo) para el contador.
        //  OJO: sin comillas dobles dentro (va en un @"...").
        // =====================================================================
        public static string Script(bool h264) => "(function(H264){" + JsCapa + "})(" + (h264 ? "true" : "false") + ");";
        const string JsCapa = @"
if (window.__c00l) return; window.__c00l = 1;
var h = location.hostname;
if (!/(^|\.)youtube\.com$/.test(h) && h !== 'youtube-nocookie.com' && !/\.youtube-nocookie\.com$/.test(h)) return;
var dichos = {};
function avisa(t) {
  var k = t + '|' + location.pathname + location.search;
  if (dichos[k]) return; dichos[k] = 1;
  try { if (window.chrome && chrome.webview) chrome.webview.postMessage('ad:' + t); else if (window.top !== window) window.top.postMessage({ c00l: 'ad:' + t }, '*'); } catch (e) {}
}
var CLAVES = ['adPlacements', 'playerAds', 'adSlots', 'adBreakHeartbeatParams', 'adBreakParams'];
function limpiar(o) {
  if (!o || typeof o !== 'object') return o;
  var q = false;
  for (var i = 0; i < CLAVES.length; i++) if (o[CLAVES[i]] !== undefined) { try { delete o[CLAVES[i]]; } catch (e) { o[CLAVES[i]] = undefined; } q = true; }
  if (o.playerResponse && typeof o.playerResponse === 'object') { if (limpiar1(o.playerResponse)) q = true; }
  if (q) avisa('json');
  return o;
}
function limpiar1(o) { var q = false; for (var i = 0; i < CLAVES.length; i++) if (o[CLAVES[i]] !== undefined) { try { delete o[CLAVES[i]]; } catch (e) {} q = true; } return q; }
function tieneAds(r) { return r && typeof r === 'object' && (r.adPlacements || r.playerAds || r.adSlots || (r.playerResponse && (r.playerResponse.adPlacements || r.playerResponse.playerAds))); }
var P = JSON.parse;
JSON.parse = function () { var r = P.apply(this, arguments); try { if (tieneAds(r)) limpiar(r); } catch (e) {} return r; };
try { JSON.parse.toString = function () { return P.toString(); }; } catch (e) {}
var RJ = Response.prototype.json;
Response.prototype.json = function () { return RJ.apply(this, arguments).then(function (r) { try { if (tieneAds(r)) limpiar(r); } catch (e) {} return r; }); };
function trampa(n) {
  var v = window[n];
  try { Object.defineProperty(window, n, { configurable: true, get: function () { return v; }, set: function (x) { try { if (tieneAds(x)) limpiar(x); } catch (e) {} v = x; } }); } catch (e) {}
}
trampa('ytInitialPlayerResponse');
// los huecos de anuncios y el aviso de bloqueador
var css = 'ytd-ad-slot-renderer,ytd-in-feed-ad-layout-renderer,ytd-promoted-sparkles-web-renderer,ytd-promoted-video-renderer,' +
  'ytd-display-ad-renderer,ytd-banner-promo-renderer,ytd-statement-banner-renderer,ytd-companion-slot-renderer,ytd-action-companion-ad-renderer,' +
  'ytd-player-legacy-desktop-watch-ads-renderer,ytd-engagement-panel-section-list-renderer[target-id=engagement-panel-ads],#player-ads,#masthead-ad,' +
  'ytd-merch-shelf-renderer,ytd-ad-inline-playback-meta-block,ytd-search-pyv-renderer,ytd-reel-video-renderer:has(ytd-ad-slot-renderer),' +
  'ytd-rich-item-renderer:has(ytd-ad-slot-renderer),ytd-rich-section-renderer:has(ytd-statement-banner-renderer),' +
  '.ytp-ad-overlay-container,.ytp-ad-image-overlay,.ytp-featured-product,' +
  'ytd-enforcement-message-view-model,tp-yt-paper-dialog:has(ytd-enforcement-message-view-model){display:none!important}';
function ponerCss() { try { var s = document.createElement('style'); s.textContent = css; (document.head || document.documentElement).appendChild(s); } catch (e) {} }
if (document.documentElement) ponerCss(); else document.addEventListener('DOMContentLoaded', ponerCss);
// H.264
if (H264) {
  var malo = /vp0?9|av01/i;
  try { var ms = window.MediaSource; if (ms && ms.isTypeSupported) { var it = ms.isTypeSupported.bind(ms); ms.isTypeSupported = function (t) { return malo.test(t) ? false : it(t); }; } } catch (e) {}
  try { var cp = HTMLMediaElement.prototype.canPlayType; HTMLMediaElement.prototype.canPlayType = function (t) { return malo.test(t) ? '' : cp.call(this, t); }; } catch (e) {}
}
// los iframes de YouTube (vídeos incrustados) avisan al de arriba
if (window.top === window) window.addEventListener('message', function (e) { try { if (e.data && typeof e.data.c00l === 'string' && window.chrome && chrome.webview) chrome.webview.postMessage(e.data.c00l); } catch (x) {} });
// el vigía: si aun así sale un anuncio, fuera
var saltando = false, antes = null;
setInterval(function () {
  try {
    var pl = document.querySelector('#movie_player'); if (!pl) return;
    var v = pl.querySelector('video');
    var hay = pl.classList.contains('ad-showing') || pl.classList.contains('ad-interrupting');
    if (hay) {
      if (!saltando) { saltando = true; antes = v ? { m: v.muted, r: v.playbackRate } : null; avisa('salto'); }
      if (v) { v.muted = true; try { v.playbackRate = 16; } catch (e) {} if (isFinite(v.duration) && v.duration > 0 && v.currentTime < v.duration - 0.2) v.currentTime = v.duration; }
      var b = document.querySelector('.ytp-skip-ad-button,.ytp-ad-skip-button,.ytp-ad-skip-button-modern,.ytp-ad-skip-button-container button');
      if (b) b.click();
    } else if (saltando) {
      saltando = false;
      if (v && antes) { v.muted = antes.m; v.playbackRate = antes.r; }
      antes = null;
    }
    var aviso = document.querySelector('ytd-enforcement-message-view-model');
    if (aviso) {
      var d = aviso.closest('tp-yt-paper-dialog'); if (d) d.remove(); else aviso.remove();
      var bd = document.querySelector('tp-yt-iron-overlay-backdrop'); if (bd) bd.remove();
      document.body.style.overflow = '';
      if (v && v.paused) v.play();
      avisa('aviso');
    }
  } catch (e) {}
}, 250);
";
    }
}
