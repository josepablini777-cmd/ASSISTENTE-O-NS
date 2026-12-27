// =====================================================================
//  PDF (27/12/2026, lo eligió el usuario; botón c00lgui:pdf; soltar un .pdf en el panel). Juntar, separar, ordenar, girar, rellenar y firmar. Los archivos no salen del PC.
//  La pantalla y el trabajo son una página (oficina\pdf.html + pdf.js) en WebView2: pdf.js de Mozilla (Apache 2.0) enseña y pdf-lib (MIT) escribe. Aquí solo se abre la ventana y se guarda en el disco.
//  Solo PdfVista toca WebView2 (los campos son Control), así el programa abre aunque falten sus DLL. Pruebas: Pdf.PruebaCarpeta = guarda ahí sin preguntar.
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
    public static class Pdf
    {
        public static Form F; static bool saliendo; public static PdfVista Vista_; static readonly List<string> porAbrir = new List<string>(); public static readonly Dictionary<string, string> Docs = new Dictionary<string, string>(); public static string PruebaCarpeta, UltimoGuardado = ""; static string aviso = "";
        const int W = 1040, H = 720;
        public static async void Mostrar()
        {
            try
            {
                if (F == null || F.IsDisposed) { saliendo = false; var f = VentanaHerr.Nueva("PDF", W, H, g => { using (var fo = G.FntP("Arial", 9.5)) using (var b = new SolidBrush(VentanaHerr.Gris)) g.DrawString(aviso == "" ? "Tus archivos no salen del PC." : aviso, fo, b, 16, H - 24); }, () => saliendo); var z = new System.Windows.Forms.Panel { Location = new Point(10, 54), Size = new Size(W - 20, H - 54 - 32), BackColor = Tema.F }; f.Controls.Add(z); F = f; VentanaHerr.Colocar(f); f.Show(); VentanaHerr.AlaVista(f); f.Activate(); var v = new PdfVista(); Vista_ = v; await v.Iniciar(z); }
                else { F.Show(); VentanaHerr.AlaVista(F); F.Activate(); } Entregar();
            }
            catch (Exception ex) { App.Log("pdf", ex); aviso = "No se ha podido abrir. ¿Falta WebView2 (el motor de Edge)?"; F?.Invalidate(); }
        }
        public static void MostrarCon(string[] r) { porAbrir.AddRange(r); Mostrar(); }
        internal static void Entregar() { if (Vista_ == null || !Vista_.Listo || porAbrir.Count == 0) return; var l = porAbrir.Where(File.Exists).Select(r => { var id = Guid.NewGuid().ToString("N"); Docs[id] = r; return new { id, n = Path.GetFileName(r) }; }).ToArray(); porAbrir.Clear(); Vista_.Enviar(Web.Js.Serialize(new { q = "docs", l })); }
        internal static object Colores() { string X(Color c) => "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); return new { q = "tema", f = X(Tema.F), a = X(Tema.TC(255)), b = X(Tema.Subir(Tema.F, 26)), c = X(Tema.Subir(Tema.F, 60)) }; }
        /// lo que manda la página al guardar: uno o varios PDF. Nunca pisa nada sin que Windows pregunte
        internal static void Guardar(List<(string n, byte[] b)> l)
        {
            string Limpio(string n) { n = new string((n ?? "").Where(c => c >= 32 && Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0).ToArray()).Trim(' ', '.'); return n == "" ? "documento" : n.Length > 120 ? n.Substring(0, 120) : n; } string que = null; try
            {
                if (PruebaCarpeta != null) { foreach (var (n, b) in l) { que = Piezas.Libre(Path.Combine(PruebaCarpeta, Limpio(n) + ".pdf")); File.WriteAllBytes(que, b); } }
                else if (l.Count == 1) using (var d = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = Limpio(l[0].n) + ".pdf" }) { if (d.ShowDialog(F) != DialogResult.OK) { Vista_.Enviar("{\"q\":\"nada\"}"); return; } que = d.FileName; var t = que + ".parte"; File.WriteAllBytes(t, l[0].b); if (File.Exists(que)) File.Replace(t, que, null); else File.Move(t, que); }
                else using (var d = new FolderBrowserDialog { Description = "¿Dónde los guardo? Son " + l.Count + " archivos." }) { if (d.ShowDialog(F) != DialogResult.OK) { Vista_.Enviar("{\"q\":\"nada\"}"); return; } foreach (var (n, b) in l) { que = Piezas.Libre(Path.Combine(d.SelectedPath, Limpio(n) + ".pdf")); File.WriteAllBytes(que, b); } }
                UltimoGuardado = que; Vista_.Enviar(Web.Js.Serialize(new { q = "guardado", n = l.Count == 1 ? Path.GetFileName(que) : l.Count + " archivos" }));
            }
            catch (Exception ex) { App.Log("pdf: guardar", ex); Vista_.Enviar(Web.Js.Serialize(new { q = "mal", t = "No se ha podido guardar: " + (ex is IOException && ex.Message.Contains("proceso") ? "ese PDF está abierto en otro programa." : Red.Explicar(ex)) })); }
        }
        internal static void Mensaje(string j) { var d = Web.Js.DeserializeObject(j) as Dictionary<string, object>; if (d == null) return; switch (d.TryGetValue("q", out var q) ? q as string : "") { case "lista": Vista_.Listo = true; Vista_.Enviar(Web.Js.Serialize(Colores())); Entregar(); break; case "ver": if (File.Exists(UltimoGuardado)) { Vista.UltimoAbierto = UltimoGuardado; if (!Lab.Prueba) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + UltimoGuardado + "\""); } break; } }
        public static void CerrarTodo() { if (F != null && !F.IsDisposed) { saliendo = true; try { Vista_?.Cerrar(); F.Close(); F.Dispose(); } catch { } } F = null; Vista_ = null; Docs.Clear(); }
    }
    public class PdfVista
    {
        const string Origen = "https://pdf.c00l/"; Control wvc; CoreWebView2Environment env; public bool Listo; CoreWebView2 C => ((WebView2)wvc)?.CoreWebView2; readonly List<(string, byte[])> llega = new List<(string, byte[])>();
        const string Csp = "default-src 'none'; script-src 'self'; worker-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' blob: data:; font-src 'self' blob: data:; connect-src 'self'; base-uri 'none'; form-action 'none'"; static readonly HashSet<string> Deja = new HashSet<string> { "pdf.html", "pdf.js", "pdf-lib.min.js", "pdf.min.mjs", "pdf.worker.min.mjs" };
        public async Task Iniciar(Control z)
        {
            var wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = z.BackColor }; wvc = wv; z.Controls.Add(wv); env = await CoreWebView2Environment.CreateAsync(null, Lab.Ruta("pdf", "edge"), new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-sync --disable-default-apps --disable-features=msSmartScreenProtection")); await wv.EnsureCoreWebView2Async(env); var c = wv.CoreWebView2; var s = c.Settings;
            s.AreDevToolsEnabled = false; s.IsStatusBarEnabled = false; s.AreDefaultContextMenusEnabled = false; s.AreBrowserAcceleratorKeysEnabled = false; s.IsZoomControlEnabled = false; s.IsSwipeNavigationEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsPasswordAutosaveEnabled = false;
            c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All); c.WebResourceRequested += (o, e) => { if (e.Request.Uri.StartsWith(Origen)) Dar(e); else if (!e.Request.Uri.StartsWith("blob:") && !e.Request.Uri.StartsWith("data:")) e.Response = env.CreateWebResourceResponse(null, 403, "No", ""); }; c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(Origen)) e.Cancel = true; }; c.NewWindowRequested += (o, e) => e.Handled = true; c.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; e.SavesInProfile = false; }; c.DownloadStarting += (o, e) => e.Cancel = true;
            c.WebMessageReceived += (o, e) => { if ((e.Source ?? "").StartsWith(Origen)) try { Pdf.Mensaje(e.WebMessageAsJson); } catch (Exception ex) { App.Log("pdf: mensaje", ex); } }; c.ProcessFailed += (o, e) => App.Log("pdf WebView2", new Exception(e.ProcessFailedKind + " " + e.Reason)); c.Navigate(Origen + "pdf.html");
        }
        void Dar(CoreWebView2WebResourceRequestedEventArgs e)
        {
            byte[] b = null; string n = ""; try
            {
                var u = new Uri(e.Request.Uri); n = u.AbsolutePath.TrimStart('/'); if (e.Request.Method == "POST" && n == "guardar") { byte[] q = new byte[0]; if (e.Request.Content != null) using (var m = new MemoryStream()) { e.Request.Content.CopyTo(m); q = m.ToArray(); } var p = u.Query.TrimStart('?').Split('&').Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x.Length > 1 ? x[1] : "")); if (q.Length < 100) { e.Response = env.CreateWebResourceResponse(null, 400, "No", ""); return; } if (p["i"] == "0") llega.Clear(); llega.Add((p["n"], q)); if (p["fin"] == "1") { var l = llega.ToList(); llega.Clear(); wvc.BeginInvoke((Action)(() => Pdf.Guardar(l))); } b = new byte[] { 49 }; }
                else if (n.StartsWith("doc/")) { if (Pdf.Docs.TryGetValue(n.Substring(4), out var r) && File.Exists(r)) b = File.ReadAllBytes(r); } else if (Deja.Contains(n)) b = File.ReadAllBytes(App.Ruta(@"oficina\" + n));
            }
            catch (Exception ex) { App.Log("pdf dar", ex); b = null; }
            var t = Path.GetExtension(n) switch { ".html" => "text/html; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".mjs" => "text/javascript; charset=utf-8", _ => "application/octet-stream" }; e.Response = b == null ? env.CreateWebResourceResponse(null, 404, "No", "") : env.CreateWebResourceResponse(new MemoryStream(b), 200, "OK", $"Content-Type: {t}\r\nContent-Security-Policy: {Csp}\r\nX-Content-Type-Options: nosniff\r\nCache-Control: no-store");
        }
        public void Enviar(string j) => C?.PostWebMessageAsJson(j); public Task<string> Js(string c) => C.ExecuteScriptAsync(c); public async Task Foto(string r) { using (var s = File.Create(r)) await C.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s); } public void Cerrar() { Listo = false; wvc?.Dispose(); wvc = null; }
    }
}
