// Documentos y Hojas: lo único que toca WebView2 (los campos son Control a propósito, así el programa abre aunque falten las DLL).
// La página sale de https://oficina.c00l/, que no existe en internet: cada archivo lo damos aquí (Dar). Solo puede leer la carpeta oficina\ y las piezas del archivo abierto (/parte/...).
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
    public class OficinaVista
    {
        const string Origen = "https://oficina.c00l/"; Control wvc; VentanaOficina f; CoreWebView2Environment env; public bool Listo { get; private set; } public string Menu;
        CoreWebView2 C => ((WebView2)wvc)?.CoreWebView2;
        const string Csp = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' blob: data:; media-src 'self' blob:; base-uri 'none'; form-action 'none'";
        public async Task Iniciar(VentanaOficina padre)
        {
            f = padre; var wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = padre.BackColor }; wvc = wv; padre.Controls.Add(wv);
            env = await CoreWebView2Environment.CreateAsync(null, Oficina.Dir("edge"), new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-sync --disable-default-apps --disable-features=msSmartScreenProtection,msEdgeShoppingAssistant"));
            await wv.EnsureCoreWebView2Async(env); var c = wv.CoreWebView2; var s = c.Settings;
            s.AreDevToolsEnabled = false; s.IsStatusBarEnabled = false; s.AreDefaultContextMenusEnabled = f.Tipo != "hoja"; s.AreBrowserAcceleratorKeysEnabled = false; s.IsZoomControlEnabled = false; s.IsPinchZoomEnabled = false; s.IsSwipeNavigationEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsNonClientRegionSupportEnabled = true;
            c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All); c.WebResourceRequested += (o, e) => { if (e.Request.Uri.StartsWith(Origen)) Dar(e); else if (!e.Request.Uri.StartsWith("blob:") && !e.Request.Uri.StartsWith("data:")) e.Response = env.CreateWebResourceResponse(null, 403, "No", ""); };   // nada de internet
            c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(Origen)) e.Cancel = true; }; c.NewWindowRequested += (o, e) => e.Handled = true; c.PermissionRequested += (o, e) => { e.State = e.PermissionKind == CoreWebView2PermissionKind.ClipboardRead && e.Uri.StartsWith(Origen) ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny; e.SavesInProfile = false; };
            c.WebMessageReceived += (o, e) => { if (!(e.Source ?? "").StartsWith(Origen)) return; var j = e.WebMessageAsJson; var l = e.AdditionalObjects?.OfType<CoreWebView2File>().Select(x => x.Path).ToList(); if (padre.IsHandleCreated) padre.BeginInvoke((Action)(() => padre.Mensaje(j, l))); };
            c.ContextMenuRequested += (o, e) => { for (int i = e.MenuItems.Count - 1; i >= 0; i--) { var n = e.MenuItems[i].Name ?? ""; if (!(n == "cut" || n == "copy" || n == "paste" || n == "selectAll" || n.IndexOf("spell", StringComparison.OrdinalIgnoreCase) >= 0)) e.MenuItems.RemoveAt(i); } if (Lab.Prueba || e.MenuItems.Count == 0) { Menu = string.Join(",", e.MenuItems.Select(x => x.Name)); e.Handled = true; } };   // clic derecho: solo cortar, copiar, pegar y las palabras mal escritas
            c.ProcessFailed += (o, e) => { App.Log("oficina WebView2", new Exception(e.ProcessFailedKind + " " + e.Reason)); };
            Recargar(); Listo = true; wv.Focus();
        }
        void Dar(CoreWebView2WebResourceRequestedEventArgs e)
        {
            byte[] b = null; string n = ""; try
            {
                n = Uri.UnescapeDataString(new Uri(e.Request.Uri).AbsolutePath.TrimStart('/'));
                if (n.StartsWith("parte/")) f.P.P.TryGetValue(n.Substring(6), out b);
                else if (n.Length > 0 && n.All(x => char.IsLetterOrDigit(x) || x == '.' || x == '-') && File.Exists(App.Ruta(@"oficina\" + n))) b = File.ReadAllBytes(App.Ruta(@"oficina\" + n));
            }
            catch (Exception ex) { App.Log("oficina dar", ex); }
            var t = Path.GetExtension(n).ToLowerInvariant() switch { ".html" => "text/html; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", ".png" => "image/png", ".jpg" => "image/jpeg", ".jpeg" => "image/jpeg", ".gif" => "image/gif", ".bmp" => "image/bmp", ".webp" => "image/webp", ".svg" => "image/svg+xml", ".mp4" => "video/mp4", ".m4v" => "video/mp4", ".webm" => "video/webm", ".mp3" => "audio/mpeg", ".wav" => "audio/wav", ".m4a" => "audio/mp4", _ => "application/octet-stream" };
            if (n.StartsWith("parte/") && !(t.StartsWith("image/") || t.StartsWith("video/") || t.StartsWith("audio/"))) b = null;   // del archivo solo salen imágenes, vídeos y sonidos: nunca una página
            e.Response = b == null ? env.CreateWebResourceResponse(null, 404, "No", "") : env.CreateWebResourceResponse(new MemoryStream(b), 200, "OK", $"Content-Type: {t}\r\nContent-Security-Policy: {Csp}\r\nX-Content-Type-Options: nosniff\r\nCache-Control: no-store");
        }
        public void Recargar() => C.Navigate(Origen + f.T.Pagina);
        public void Enviar(string j) => C?.PostWebMessageAsJson(j);
        public Task<string> Js(string c) => C.ExecuteScriptAsync(c);
        public Task<string> Cdp(string m, string j) => C.CallDevToolsProtocolMethodAsync(m, j);
        public async Task Foto(string r) { using (var s = File.Create(r)) await C.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s); }
        public void Fondo(bool blanco) { if (wvc is WebView2 w) w.DefaultBackgroundColor = blanco ? Color.White : f.BackColor; }   // si no, los márgenes de la hoja salen negros
        public void Imprimir() { Fondo(true); C.ShowPrintUI(CoreWebView2PrintDialogKind.System); }
        public async Task<bool> Pdf(string r, double[] h)   // h = ancho, alto y márgenes (arriba, derecha, abajo, izquierda), en pulgadas
        {
            var p = env.CreatePrintSettings(); p.ShouldPrintBackgrounds = true; p.ShouldPrintHeaderAndFooter = false; if (h.Length == 6 && h[0] > 1 && h[1] > 1) { if (h[0] > h[1]) { p.Orientation = CoreWebView2PrintOrientation.Landscape; p.PageWidth = h[1]; p.PageHeight = h[0]; } else { p.PageWidth = h[0]; p.PageHeight = h[1]; } p.MarginTop = h[2]; p.MarginRight = h[3]; p.MarginBottom = h[4]; p.MarginLeft = h[5]; } Fondo(true); try { return await C.PrintToPdfAsync(r, p); } finally { Fondo(false); }
        }
        public int[] Procesos() { try { return env.GetProcessInfos().Select(p => p.ProcessId).ToArray(); } catch { return new int[0]; } }
        public void Cerrar() { Listo = false; wvc?.Dispose(); wvc = null; }
    }
}
