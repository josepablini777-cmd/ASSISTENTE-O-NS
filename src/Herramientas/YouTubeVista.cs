// =====================================================================
//  YOUTUBE SIN ANUNCIOS: la parte que usa WebView2 (el motor de Edge que ya trae Windows 11).
//  TODO lo que toca WebView2 está en esta clase: sus DLL (Microsoft.Web.WebView2.*.dll + WebView2Loader.dll,
//  junto a EXE.exe) solo se cargan al abrir el navegador. Si faltan, el resto del programa ni se entera.
//  Los campos son Control/object a propósito (así cargar la clase no pide las DLL); los tipos de WebView2
//  solo salen dentro de los métodos.
//   - Capa 1: uBlock Origin Lite como extensión (AreBrowserExtensionsEnabled + AddBrowserExtensionAsync).
//   - Capa 2: el script de c00lgui (YouTube.Script) en cada página + WebResourceRequested corta las webs de anuncios.
//   - Solo YouTube (y el inicio de sesión de Google): el resto de enlaces se abren en el navegador normal.
// =====================================================================
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Exe
{
    public class YtVista
    {
        Control wvc;          // WebView2
        object envo, exto;    // CoreWebView2Environment, CoreWebView2BrowserExtension (uBlock)
        string scriptId;
        public bool Listo { get; private set; }
        public string Motor = "";               // versión de WebView2
        public string UBlockTag = "";           // la versión de uBlock que hay puesta ("" = ninguna)
        public int Quitados, Bloqueados;        // lo que ha hecho la capa de c00lgui (esta vez)
        public event Action Cambio;             // título, dirección o estado: repintar la barra
        public event Action<bool> PantallaCompleta;
        public event Action<string> Mensaje;    // los mensajes de la página que no son "ad:" (p. ej. el reproductor de música)
        public Control Control => wvc;

        WebView2 Wv => (WebView2)wvc;
        CoreWebView2 C => Wv?.CoreWebView2;
        public bool UBlockActivo => exto is CoreWebView2BrowserExtension x && x.IsEnabled;

        // menos cosas de navegador por detrás (sin sincronizar, sin peticiones de fondo, sin SmartScreen de Edge)
        const string Args = "--disable-background-networking --disable-sync --disable-default-apps --disable-features=msSmartScreenProtection,msEdgeShoppingAssistant";

        public async Task Iniciar(Control padre, string datos, string url, string ubolCarpeta, string ubolTag, string extra = null)
        {
            var wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black };
            wvc = wv;
            padre.Controls.Add(wv);
            var op = new CoreWebView2EnvironmentOptions(Args) { AreBrowserExtensionsEnabled = true };
            var env = await CoreWebView2Environment.CreateAsync(null, datos, op);
            envo = env; Motor = env.BrowserVersionString;
            await wv.EnsureCoreWebView2Async(env);
            var c = wv.CoreWebView2;
            var s = c.Settings;
            s.AreDevToolsEnabled = false; s.IsStatusBarEnabled = false; s.IsPasswordAutosaveEnabled = false;
            s.IsGeneralAutofillEnabled = false; s.IsSwipeNavigationEnabled = false; s.AreBrowserAcceleratorKeysEnabled = true;
            c.IsMuted = YouTube.Mudo || EmpezarMudo;
            scriptId = await c.AddScriptToExecuteOnDocumentCreatedAsync(YouTube.Script(App.Aj.YtH264));
            if (extra != null) await c.AddScriptToExecuteOnDocumentCreatedAsync(extra);
            foreach (var f in YouTube.Cortar) c.AddWebResourceRequestedFilter(f, CoreWebView2WebResourceContext.All);
            c.WebResourceRequested += (o, e) =>
            {
                e.Response = env.CreateWebResourceResponse(null, 403, "Blocked", "");
                Bloqueados++;
            };
            c.NavigationStarting += (o, e) =>
            {
                if (YouTube.Permitido(e.Uri)) return;
                e.Cancel = true;
                YouTube.AbrirFuera(e.Uri);
            };
            c.NewWindowRequested += (o, e) =>
            {
                e.Handled = true;
                if (YouTube.Permitido(e.Uri)) c.Navigate(e.Uri); else YouTube.AbrirFuera(e.Uri);
            };
            c.WebMessageReceived += (o, e) =>
            {
                string m; try { m = e.TryGetWebMessageAsString(); } catch { return; }
                if (m != null && m.StartsWith("ad:")) { Quitados++; App.Aj.YtQuitados++; Cambio?.Invoke(); }
                else if (m != null) Mensaje?.Invoke(m);
            };
            c.PermissionRequested += (o, e) => { if (e.PermissionKind != CoreWebView2PermissionKind.Autoplay) e.State = CoreWebView2PermissionState.Deny; };
            c.ContainsFullScreenElementChanged += (o, e) => PantallaCompleta?.Invoke(c.ContainsFullScreenElement);
            c.DocumentTitleChanged += (o, e) => Cambio?.Invoke();
            c.HistoryChanged += (o, e) => Cambio?.Invoke();
            c.SourceChanged += (o, e) => Cambio?.Invoke();
            bool nuevo = false;
            if (ubolCarpeta != null) nuevo = await PonerUBlock(ubolCarpeta, ubolTag);
            Listo = true;
            if (nuevo) await Task.Delay(2500);   // la primera vez uBlock tarda un poco en tener sus reglas listas
            c.Navigate(url);
            Cambio?.Invoke();
        }

        /// pone (o cambia a otra versión) uBlock Origin Lite. true = se acaba de instalar
        public async Task<bool> PonerUBlock(string carpeta, string tag)
        {
            var c = C; if (c == null) return false;
            var lista = await c.Profile.GetBrowserExtensionsAsync();
            var ya = lista.FirstOrDefault(x => (x.Name ?? "").Contains("uBlock"));
            bool nuevo = false;
            if (ya != null && YouTube.UBlockCargado() == tag) exto = ya;
            else
            {
                if (ya != null) { try { await ya.RemoveAsync(); } catch (Exception ex) { App.Log("youtube quitar ublock", ex); } }
                exto = await c.Profile.AddBrowserExtensionAsync(carpeta);
                YouTube.UBlockCargado(tag);
                nuevo = true;
            }
            UBlockTag = tag;
            var e = (CoreWebView2BrowserExtension)exto;
            if (e.IsEnabled != App.Aj.YtUblock) await e.EnableAsync(App.Aj.YtUblock);
            Cambio?.Invoke();
            return nuevo;
        }

        public async Task UBlockSiNo(bool si)
        {
            if (exto is CoreWebView2BrowserExtension e && e.IsEnabled != si) await e.EnableAsync(si);
            C?.Reload(); Cambio?.Invoke();
        }

        public async Task CambiarScript()
        {
            var c = C; if (c == null) return;
            if (scriptId != null) c.RemoveScriptToExecuteOnDocumentCreated(scriptId);
            scriptId = await c.AddScriptToExecuteOnDocumentCreatedAsync(YouTube.Script(App.Aj.YtH264));
            c.Reload();
        }

        // ---------- lo que piden los botones ----------
        public void Ir(string url) { Despertar(); if (C != null) C.Navigate(url); }
        public void Atras() { if (C != null && C.CanGoBack) C.GoBack(); }
        public void Adelante() { if (C != null && C.CanGoForward) C.GoForward(); }
        public void Recargar() { Despertar(); C?.Reload(); }
        public bool PuedeAtras => C != null && C.CanGoBack;
        public bool PuedeAdelante => C != null && C.CanGoForward;
        public string Titulo => C?.DocumentTitle ?? "";
        public string Direccion => C?.Source ?? "";
        public bool Mudo { set { if (C != null) C.IsMuted = value; } }
        public void Salir_PantallaCompleta() { _ = Js("if(document.fullscreenElement)document.exitFullscreen()"); }

        public bool EmpezarMudo;
        public bool SinSonido { set { if (C != null) C.IsMuted = value || YouTube.Mudo; } }
        /// ¿suena algo ahora mismo?
        public async Task<bool> Suena() => Nivel < 2 && await Js("[].some.call(document.querySelectorAll('video,audio'),function(v){return !v.paused&&!v.ended})") == "true";

        // ---------- ahorrar (lo decide Nucleo\Ahorro.cs): 0 normal, 1 poca memoria, 2 dormida ----------
        public int Nivel { get; private set; }
        // el control no deja decir «no se ve» cuando lo que se esconde es su ventana: hay que ir a su CoreWebView2Controller
        CoreWebView2Controller Mando { get { try { return typeof(WebView2).GetField("_coreWebView2Controller", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(Wv) as CoreWebView2Controller; } catch { return null; } } }
        bool oculta;
        public async Task Ahorrar(int n, bool ocultar)
        {
            var c = C; if (c == null || n == Nivel && ocultar == oculta) return;
            if (n == 0) { Despertar(); return; }
            Nivel = n; oculta = ocultar; var m = Mando; if (m != null) m.IsVisible = !ocultar;
            c.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
            if (n == 2 && ocultar && m != null) await c.TrySuspendAsync();   // si no puede, se queda con poca memoria
        }
        public bool Dormida => C != null && C.IsSuspended;
        public void Despertar()
        {
            var c = C; if (c == null || Nivel == 0 && !oculta) return; Nivel = 0; oculta = false;
            var m = Mando; if (m != null) m.IsVisible = true; if (c.IsSuspended) c.Resume(); c.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Normal;
        }

        /// minimizado: menos memoria (y pausa el vídeo si el ajuste lo pide)
        public void Minimizado(bool si)
        {
            var c = C; if (c == null) return; if (!si) Despertar(); Ahorro.Ya();
            try { c.MemoryUsageTargetLevel = si ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal; } catch { }
            if (si && App.Aj.YtPausar) _ = Js("(function(){var v=document.querySelector('video');if(v)v.pause();})()");
        }

        /// foto de lo que se ve (para las pruebas: DrawToBitmap no ve WebView2)
        public async Task Foto(string png)
        {
            var c = C; if (c == null) return;
            using (var fs = System.IO.File.Create(png)) await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
        }
        public string NivelMemoria => C == null ? "" : C.MemoryUsageTargetLevel.ToString();

        public async Task<string> Js(string s)
        {
            var c = C; if (c == null) return null;
            try { return await c.ExecuteScriptAsync(s); } catch { return null; }
        }

        /// los procesos del navegador (para medir la memoria)
        public int[] Procesos()
        {
            try { return ((CoreWebView2Environment)envo).GetProcessInfos().Select(p => p.ProcessId).ToArray(); }
            catch { return new int[0]; }
        }

        public void Cerrar()
        {
            Listo = false;
            try { wvc?.Dispose(); } catch { }
            wvc = null; envo = null; exto = null;
        }
    }
}
