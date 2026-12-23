// =====================================================================
//  EDITOR DE VÍDEO NUEVO: lo único que toca WebView2 (igual que YouTubeVista.cs: los campos son Control a propósito,
//  así el programa abre aunque falten las DLL). La lógica está en EditorNuevo.cs y la pantalla en la carpeta editor\.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Exe
{
    public class EditorVista
    {
        Control wvc; string origen = "";
        public bool Listo { get; private set; }
        CoreWebView2 C => ((WebView2)wvc)?.CoreWebView2;
        // sin frenar la página aunque la ventana esté tapada o minimizada (si no, la exportación se pararía)
        const string Args = "--disable-background-networking --disable-sync --disable-default-apps --disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-renderer-backgrounding --autoplay-policy=no-user-gesture-required --disable-features=msSmartScreenProtection,msEdgeShoppingAssistant,CalculateNativeWinOcclusion";

        public async Task Iniciar(Control padre, string datos, string url, bool mudo)
        {
            var wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = padre.BackColor }; wvc = wv; padre.Controls.Add(wv); origen = new Uri(url).GetLeftPart(UriPartial.Authority) + "/";
            var env = await CoreWebView2Environment.CreateAsync(null, datos, new CoreWebView2EnvironmentOptions(Args + (mudo ? " --use-fake-device-for-media-stream" : "")));
            env0 = env; await wv.EnsureCoreWebView2Async(env); var c = wv.CoreWebView2; var s = c.Settings;
            s.AreDevToolsEnabled = false; s.IsStatusBarEnabled = false; s.AreDefaultContextMenusEnabled = false; s.AreBrowserAcceleratorKeysEnabled = false; s.IsZoomControlEnabled = false; s.IsSwipeNavigationEnabled = false; s.IsPinchZoomEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsPasswordAutosaveEnabled = false;
            s.IsNonClientRegionSupportEnabled = true;   // arrastrar la ventana por la cabecera de la página
            c.IsMuted = mudo;
            c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(origen)) e.Cancel = true; };   // solo nuestra página
            c.NewWindowRequested += (o, e) => e.Handled = true;
            // el micro, solo mientras está abierta la ventana de GRABAR VOZ; lo demás, nunca
            c.PermissionRequested += (o, e) => { e.State = micro && e.PermissionKind == CoreWebView2PermissionKind.Microphone && e.Uri.StartsWith(origen) ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny; e.SavesInProfile = false; };
            c.WebMessageReceived += (o, e) =>
            {
                if (!(e.Source ?? "").StartsWith(origen)) return;
                var j = e.WebMessageAsJson; List<string> f = null;
                if (e.AdditionalObjects != null && e.AdditionalObjects.Count > 0) f = e.AdditionalObjects.OfType<CoreWebView2File>().Select(x => x.Path).ToList();
                padre.BeginInvoke(new Action(() => EditorNuevo.Mensaje(j, f)));   // fuera del evento: hay encargos que abren ventanas de elegir archivo
            };
            c.ProcessFailed += (o, e) => { App.Log("editor WebView2", new Exception(e.ProcessFailedKind + " " + e.Reason)); if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) try { c.Reload(); } catch { } };
            c.Navigate(url); Listo = true; wv.Focus();
        }
        bool micro; public void PedirMicro(bool si) => micro = si;
        public void Enviar(string json) => C?.PostWebMessageAsJson(json);
        public Task<string> Js(string codigo) => C.ExecuteScriptAsync(codigo);
        public async Task Foto(string ruta) { using (var s = File.Create(ruta)) await C.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s); }
        public Task<string> Cdp(string metodo, string json) => C.CallDevToolsProtocolMethodAsync(metodo, json);
        CoreWebView2Environment env0; public int[] Procesos() { try { return env0.GetProcessInfos().Select(p => p.ProcessId).ToArray(); } catch { return new int[0]; } }
        public void Cerrar() { Listo = false; wvc?.Dispose(); wvc = null; }
    }
}
