// Ver juntos: la ventana del vídeo. El vídeo lo pinta Edge (WebView2) en una página nuestra (JuntosPagina.cs) y sale de un servidor en 127.0.0.1 con clave al azar que solo da ese vídeo y sus subtítulos. Nada de internet.
// La página no decide nada: pide (sigue, pausa, salta) y sigue lo que dice la Sala. Si va un poco corrida acelera o frena sin que se note; si va mucho, salta.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Exe
{
    public class Repro
    {
        public Form F; Control wvc; HttpListener srv; string clave = Guid.NewGuid().ToString("N"), raiz = ""; readonly Sala S; JuntosPeli p; CancellationTokenSource corta; readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer { Interval = 2000 }; bool lista, hevc, cerrando; Rectangle antes; string dir;
        public string Haciendo = "", Fallo = ""; public double Va; public Action Cambia; public bool Listo { get; private set; } public JuntosPeli Peli => p; CoreWebView2 C => ((WebView2)wvc)?.CoreWebView2; public bool Pantalla { get; private set; }
        public Repro(Sala s, string carpeta = "edge") { S = s; dir = carpeta; }

        public async Task Abrir(string titulo)
        {
            var wa = Pantallas.Avisos().WorkingArea; int w = Math.Min(wa.Width * 3 / 4, 1280), al = w * 9 / 16 + 30; bool prueba = App.Panel == null || App.Panel.Left < -4000;
            F = new Form { Text = "Ver juntos", BackColor = Color.Black, StartPosition = FormStartPosition.Manual, MinimumSize = new Size(480, 320), Bounds = prueba ? new Rectangle(-5000, 100, 960, 580) : new Rectangle(wa.Left + (wa.Width - w) / 2, wa.Top + (wa.Height - al) / 2, w, al), ShowInTaskbar = !prueba }; try { F.Icon = App.Panel?.Icon; } catch { }
            int si = 1; try { DwmSetWindowAttribute(F.Handle, 20, ref si, 4); } catch { }
            F.FormClosing += (s, e) => { cerrando = true; }; F.FormClosed += (s, e) => Suelta(); F.Show(); if (!prueba) F.Activate();
            Servir(); var wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black }; wvc = wv; F.Controls.Add(wv);
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Sala.Dir, dir), new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --disable-background-networking --disable-sync --disable-default-apps --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=msSmartScreenProtection,CalculateNativeWinOcclusion,HardwareMediaKeyHandling" + (Lab.Prueba ? " --mute-audio" : "")));
            if (cerrando) return; await wv.EnsureCoreWebView2Async(env); var c = wv.CoreWebView2; var a = c.Settings; a.AreDevToolsEnabled = false; a.IsStatusBarEnabled = false; a.AreDefaultContextMenusEnabled = false; a.AreBrowserAcceleratorKeysEnabled = false; a.IsZoomControlEnabled = false; a.IsPinchZoomEnabled = false; a.IsSwipeNavigationEnabled = false; a.IsGeneralAutofillEnabled = false; a.IsPasswordAutosaveEnabled = false;
            c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All); c.WebResourceRequested += (o, e) => { if (!e.Request.Uri.StartsWith(raiz)) e.Response = env.CreateWebResourceResponse(null, 403, "No", ""); };
            c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(raiz)) e.Cancel = true; }; c.NewWindowRequested += (o, e) => e.Handled = true; c.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; e.SavesInProfile = false; }; c.ProcessFailed += (o, e) => App.Log("juntos WebView2", new Exception(e.ProcessFailedKind + " " + e.Reason));
            c.WebMessageReceived += (o, e) => { if (!(e.Source ?? "").StartsWith(raiz)) return; try { Llega(D.Dic(Web.Js.DeserializeObject(e.WebMessageAsJson))); } catch (Exception ex) { App.Log("juntos página", ex); } };
            S.Mueve += Mueve; S.Cambia += Gente; S.Dice += Dice; S.Cara += Cara; reloj.Tick += (s, e) => Mueve(); reloj.Start(); c.Navigate(raiz + "ver"); wv.Focus();
        }
        void Ui(Action a) { var f = F; if (f == null || f.IsDisposed || !f.IsHandleCreated) return; try { if (f.InvokeRequired) f.BeginInvoke(a); else a(); } catch { } }
        void Manda(object o) { if (lista) try { C?.PostWebMessageAsJson(Web.Js.Serialize(o)); } catch { } }
        void Mueve() => Ui(() => { var (t, pos, falta) = S.Ahora(); Manda(new { t = "est", toca = t, pos, falta }); });
        void Gente() => Ui(() => { Manda(new { t = "sala", puedo = S.PuedoMandar, red = S.Estado, gente = S.Gente.Select(x => new { n = x.Nombre, yo = x.Id == S.Yo, e = x.Estado, q = S.Cuadra(x) }).ToArray() }); });
        void Dice(string x) => Ui(() => Manda(new { t = "dice", x })); void Cara(string n, int k) => Ui(() => Manda(new { t = "cara", n, c = k }));
        async void Llega(Dictionary<string, object> m)
        {
            switch (D.Get(m, "t") as string)
            {
                case "lista": hevc = D.Get(m, "hevc") is bool b && b; lista = true; var co = Tema.TC(255); Manda(new { t = "color", c = $"rgb({co.R},{co.G},{co.B})" }); Gente(); if (p != null) await Pon(p); break;
                case "pon": var q = D.Get(m, "que") as string; if (q == "sigue" || q == "pausa" || q == "salta") S.Pide(q, D.Num(D.Get(m, "en"))); break;
                case "cara": S.PonCara(D.Int(D.Get(m, "c"), -1)); break;
                case "pantalla": Grande(!Pantalla); break; case "salpantalla": if (Pantalla) Grande(false); break;
                case "va": Listo = true; Haciendo = ""; S.Soy("lista", p.Huella, p.Dur); Mueve(); Cambia?.Invoke(); break;
                case "mal": App.Log("juntos vídeo", new Exception(D.Str(D.Get(m, "x")))); if (p != null) { Falla("Edge no ha podido abrir ese vídeo."); } break;
                case "sonido": if (p != null && Haciendo == "") { p.Sonido = Math.Max(0, Math.Min(p.Sonidos.Count - 1, D.Int(D.Get(m, "n")))); await Pon(p); } break;
                case "sub": { int n = D.Int(D.Get(m, "n"), -1); var de = p; if (de == null || n < 0) break; try { var f = await Task.Run(() => de.Subtitulo(n, CancellationToken.None)); if (de == p) Ui(() => Manda(new { t = "sub", n, u = f == null ? "" : raiz + "sub/" + n + "?" + Guid.NewGuid().ToString("N").Substring(0, 6) })); } catch (Exception ex) { App.Log("juntos subtítulos", ex); } break; }
            }
        }
        void Falla(string t) { Fallo = t; Haciendo = ""; Manda(new { t = "falla", x = t }); S.Soy("eligiendo", "", 0); Cambia?.Invoke(); }
        /// pone este vídeo (y si hace falta lo prepara antes)
        public async Task Pon(JuntosPeli n)
        {
            p = n; Listo = false; Fallo = ""; if (!lista) return; corta?.Cancel(); var c = corta = new CancellationTokenSource(); Haciendo = "Preparando"; Va = 0; F.Text = "Ver juntos: " + n.Nombre; Manda(new { t = "prepara", x = "Preparando el vídeo…", v = 0.0 }); S.Soy("preparando", n.Huella, n.Dur); Cambia?.Invoke(); int u = 0;
            try
            {
                await Task.Run(() => n.Prepara(hevc, (v, q) => { if (App.Ahora - u < 250) return; u = App.Ahora; Va = v; Haciendo = q; Ui(() => { if (c != corta || c.IsCancellationRequested) return; Manda(new { t = "prepara", x = q + " el vídeo…  " + (v * 100).ToString("0") + " %", v }); Cambia?.Invoke(); }); }, c.Token)); if (c.IsCancellationRequested || F == null || F.IsDisposed) return;
                Manda(new { t = "pon", u = raiz + "v?" + Guid.NewGuid().ToString("N").Substring(0, 8), n = n.Nombre, sonidos = n.Sonidos.Select(x => x.Nombre).ToArray(), sonido = n.Sonido, subs = n.Subs.Select(x => x.Nombre).ToArray() });
            }
            catch (OperationCanceledException) { } catch (Exception ex) { if (!(ex is Web.Error)) App.Log("juntos preparar", ex); if (c == corta && !cerrando) Falla("No he podido: " + Web.Explicar(ex)); }
        }
        void Grande(bool si) { if (Pantalla == si) return; Pantalla = si; if (si) { antes = F.WindowState == FormWindowState.Maximized ? F.RestoreBounds : F.Bounds; F.WindowState = FormWindowState.Normal; F.FormBorderStyle = FormBorderStyle.None; F.Bounds = F.Left < -4000 ? new Rectangle(-5000, 0, 1280, 720) : Screen.FromControl(F).Bounds; } else { F.FormBorderStyle = FormBorderStyle.Sizable; F.Bounds = antes; } Manda(new { t = "grande", si }); }
        public Task<string> Js(string c) => C.ExecuteScriptAsync(c); public async Task Foto(string r) { using (var s = File.Create(r)) await C.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s); }
        public int[] Procesos() { try { return C.Environment.GetProcessInfos().Select(x => x.ProcessId).ToArray(); } catch { return new int[0]; } }
        public Action Cerrado; void Suelta() { lista = false; Listo = false; S.Mueve -= Mueve; S.Cambia -= Gente; S.Dice -= Dice; S.Cara -= Cara; reloj.Dispose(); corta?.Cancel(); try { wvc?.Dispose(); } catch { } wvc = null; try { srv?.Close(); } catch { } if (S.Estado == "dentro") S.Soy("cerrado", p?.Huella ?? "", p?.Dur ?? 0); Cerrado?.Invoke(); }
        public void Cerrar() { if (F != null && !F.IsDisposed) F.Close(); }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);

        // ---------- el servidor: la página, el vídeo y los subtítulos ----------
        void Servir()
        {
            for (int i = 0; ; i++) { var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); int pu = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); srv = new HttpListener { IgnoreWriteExceptions = true }; raiz = $"http://127.0.0.1:{pu}/{clave}/"; srv.Prefixes.Add($"http://127.0.0.1:{pu}/"); try { srv.Start(); break; } catch (HttpListenerException) when (i < 5) { } }
            var s = srv; _ = Task.Run(async () => { while (s.IsListening) { HttpListenerContext c; try { c = await s.GetContextAsync().ConfigureAwait(false); } catch { break; } _ = Task.Run(async () => { try { await Responde(c).ConfigureAwait(false); } catch { } finally { try { c.Response.Close(); } catch { } } }); } });
        }
        async Task Responde(HttpListenerContext c)
        {
            var r = c.Response; r.Headers["Cache-Control"] = "no-store"; r.Headers["X-Content-Type-Options"] = "nosniff"; var q = c.Request.Url.AbsolutePath.Split('/'); if (q.Length < 3 || q[1] != clave || c.Request.HttpMethod != "GET") { r.StatusCode = 404; return; }
            if (q[2] == "ver") { r.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; media-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'"; r.ContentType = "text/html; charset=utf-8"; var b = Encoding.UTF8.GetBytes(JuntosPagina.Html); r.ContentLength64 = b.Length; await r.OutputStream.WriteAsync(b, 0, b.Length).ConfigureAwait(false); return; }
            string f = null, tipo = "video/mp4"; if (q[2] == "v") { f = p?.Listo; if (f != null && f.EndsWith(".webm", StringComparison.OrdinalIgnoreCase)) tipo = "video/webm"; } else if (q[2] == "sub" && q.Length > 3 && int.TryParse(q[3], out var i) && p != null && i >= 0 && i < p.Subs.Count) { f = p.Subs[i].Vtt; tipo = "text/vtt; charset=utf-8"; }
            if (string.IsNullOrEmpty(f) || !File.Exists(f)) { r.StatusCode = 404; return; }
            using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, true))
            {
                long n = s.Length, a = 0, z = n - 1; r.ContentType = tipo; r.Headers["Accept-Ranges"] = "bytes"; var ra = c.Request.Headers["Range"]; if (ra != null && ra.StartsWith("bytes=")) { var x = ra.Substring(6).Split(',')[0].Split('-'); if (long.TryParse(x[0], out var x0)) a = x0; else if (x.Length > 1 && long.TryParse(x[1], out var fi)) { a = Math.Max(0, n - fi); x[1] = ""; } if (x.Length > 1 && long.TryParse(x[1], out var x1)) z = Math.Min(z, x1); if (a > z) { r.StatusCode = 416; r.Headers["Content-Range"] = "bytes */" + n; return; } r.StatusCode = 206; r.Headers["Content-Range"] = $"bytes {a}-{z}/{n}"; }
                r.ContentLength64 = z - a + 1; s.Position = a; var b = new byte[1 << 18]; long q2 = z - a + 1; while (q2 > 0) { int k = await s.ReadAsync(b, 0, (int)Math.Min(b.Length, q2)).ConfigureAwait(false); if (k == 0) break; await r.OutputStream.WriteAsync(b, 0, k).ConfigureAwait(false); q2 -= k; }
            }
        }
    }
}
