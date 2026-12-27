// =====================================================================
//  TEST DE VELOCIDAD (27/12/2026; botón c00lgui:velocidad, voz «test de velocidad»). Bajada, subida y ping contra speed.cloudflare.com (sin cuenta; está en casi todas las ciudades) y PARA QUÉ TE DA (Para()).
//  8 s de bajada con 6 conexiones y 7 s de subida con 4; el primer segundo y medio no cuenta (la red va cogiendo ritmo). El ping se mira en calma y otra vez mientras se baja: si se dispara, es por lo que hay lag cuando alguien ve un vídeo.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Velocidad
    {
        const string Casa = "https://speed.cloudflare.com"; public class Res { public string Dia = ""; public double Baja = -1, Sube = -1, Ping = -1, Baile = -1, PingLleno = -1; } public class Datos { public List<Res> L = new List<Res>(); }
        static Datos datos; static Datos D_ => datos ??= Almacen.Leer<Datos>("velocidad.json"); public static Res Ultimo; static CancellationTokenSource corta; static string fase = ""; static double aguja; static Lienzo cara; static long gastado; public static bool Midiendo => fase != "";
        public static double Punto(List<double> l) { var o = l.OrderBy(x => x).ToList(); return o.Count == 0 ? -1 : o[o.Count / 2]; }
        /// lo que tarda en ir y volver. Con ping de verdad; si la red no lo deja pasar, midiendo una petición vacía
        static async Task<List<double>> Pings(int n, CancellationToken ct, HttpClient h)
        {
            var l = new List<double>(); using (var p = new Ping()) for (int i = 0; i < n && !ct.IsCancellationRequested; i++) { try { var r = await p.SendPingAsync("1.1.1.1", 1000); if (r.Status == IPStatus.Success) l.Add(Math.Max(1, r.RoundtripTime)); } catch { break; } if (i == 3 && l.Count == 0) break; await Task.Delay(60, ct).ContinueWith(_ => { }); }
            if (l.Count == 0 && h != null) for (int i = 0; i < 8 && !ct.IsCancellationRequested; i++) { var t = System.Diagnostics.Stopwatch.StartNew(); using (var r = await h.GetAsync(Casa + "/__down?bytes=1000", ct)) { } if (i > 0) l.Add(t.Elapsed.TotalMilliseconds); } return l;
        }
        /// cuenta bytes durante unos segundos y saca los Mb/s de la parte ya estable
        static async Task<double> Medir(int seg, int cuantas, CancellationToken ct, Func<Action<int>, CancellationToken, Task> una)
        {
            long tot = 0; using (var fin = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                int malas = 0; Exception porque = null; var ts = Enumerable.Range(0, cuantas).Select(_ => Task.Run(async () => { while (!fin.IsCancellationRequested) try { await una(n => Interlocked.Add(ref tot, n), fin.Token); } catch (Exception ex) { if (fin.IsCancellationRequested) return; porque = ex; if (Interlocked.Increment(ref malas) > cuantas * 2) return; await Task.Delay(200); } })).ToArray();
                var t = System.Diagnostics.Stopwatch.StartNew(); var ps = new List<(double t, long n)> { (0, 0) }; while (t.Elapsed.TotalSeconds < seg && !ct.IsCancellationRequested) { await Task.Delay(100); long n = Interlocked.Read(ref tot); ps.Add((t.Elapsed.TotalSeconds, n)); var a = ps.Last(p => p.t <= Math.Max(0, t.Elapsed.TotalSeconds - 1)); aguja = (n - a.n) * 8 / 1e6 / Math.Max(0.1, t.Elapsed.TotalSeconds - a.t); cara?.Invalidate(); if (n == 0 && ts.All(x => x.IsCompleted)) break; }
                fin.Cancel(); await Task.WhenAny(Task.WhenAll(ts), Task.Delay(1500)); ct.ThrowIfCancellationRequested(); Interlocked.Add(ref gastado, tot); if (tot == 0) { if (porque != null) App.Log("velocidad", porque); throw porque is Web.Error ? porque : new Web.Error(0, "no llega nada. ¿Hay internet?"); } var i0 = ps.First(p => p.t >= Math.Min(1.5, seg / 3.0)); var i1 = ps.Last(); return (i1.n - i0.n) * 8 / 1e6 / Math.Max(0.1, i1.t - i0.t);
            }
        }
        class Relleno : HttpContent { readonly int n; readonly Action<int> van; readonly CancellationToken ct; static readonly byte[] ruido = Hacer(); static byte[] Hacer() { var b = new byte[65536]; new Random(7).NextBytes(b); return b; } public Relleno(int n, Action<int> van, CancellationToken ct) { this.n = n; this.van = van; this.ct = ct; } protected override async Task SerializeToStreamAsync(Stream s, TransportContext c) { for (int q = n; q > 0; q -= ruido.Length) { ct.ThrowIfCancellationRequested(); await s.WriteAsync(ruido, 0, Math.Min(q, ruido.Length), ct); van(Math.Min(q, ruido.Length)); } } protected override bool TryComputeLength(out long l) { l = n; return true; } }
        public static async Task<Res> Probar(int segB = 8, int segS = 7)
        {
            if (Midiendo) return null; corta = new CancellationTokenSource(); var ct = corta.Token; gastado = 0; var r = new Res { Dia = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }; Ultimo = r;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (var h = new HttpClient(new HttpClientHandler { MaxConnectionsPerServer = 12 }) { Timeout = TimeSpan.FromSeconds(60) })
                {
                    h.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "c00lgui/" + EstaVersion.Num); h.DefaultRequestHeaders.ExpectContinue = false; fase = "PING"; aguja = 0; V.Construir(); var abre = h.GetAsync(Casa + "/__down?bytes=1000", ct); var p = await Pings(15, ct, h); try { using (var x = await abre) { } } catch (Exception) when (!ct.IsCancellationRequested) { throw new Web.Error(0, "no llega nada. ¿Hay internet?"); }   // la primera vez Windows tarda unos segundos en mirar si hay proxy: que no cuente
                    ct.ThrowIfCancellationRequested(); r.Ping = Punto(p); r.Baile = p.Count > 1 ? p.Zip(p.Skip(1), (a, b) => Math.Abs(a - b)).Average() : -1;
                    fase = "BAJADA"; V.Construir(); using (var pc = CancellationTokenSource.CreateLinkedTokenSource(ct)) { var pl = Task.Run(async () => { await Task.Delay(2000); return await Pings(40, pc.Token, null); }); r.Baja = await Medir(segB, 6, ct, async (van, c) => { using (var x = await h.GetAsync(Casa + "/__down?bytes=25000000", HttpCompletionOption.ResponseHeadersRead, c)) { if (!x.IsSuccessStatusCode) throw new Web.Error((int)x.StatusCode, "error " + (int)x.StatusCode); using (var s = await x.Content.ReadAsStreamAsync()) { var b = new byte[131072]; int n; while ((n = await s.ReadAsync(b, 0, b.Length, c)) > 0) van(n); } } }); pc.Cancel(); r.PingLleno = Punto(await pl); }
                    fase = "SUBIDA"; aguja = 0; V.Construir(); r.Sube = await Medir(segS, 4, ct, async (van, c) => { using (var x = await h.PostAsync(Casa + "/__up", new Relleno(8000000, van, c), c)) if (!x.IsSuccessStatusCode) throw new Web.Error((int)x.StatusCode, "error " + (int)x.StatusCode); });
                }
                D_.L.Insert(0, r); if (D_.L.Count > 30) D_.L.RemoveRange(30, D_.L.Count - 30); Almacen.Guardar("velocidad.json", D_); return r;
            }
            finally { fase = ""; V.Construir(); }
        }
        public static string Num(double n) => n < 0 ? "—" : n < 10 ? n.ToString("0.0", new System.Globalization.CultureInfo("es-ES")) : Math.Round(n).ToString();
        /// (qué, cómo: 2 = sobra, 1 = justo, 0 = no, por qué)
        public static List<(string que, int va, string nota)> Para(Res r)
        {
            double p = r.Ping < 0 ? 999 : r.Ping, extra = r.PingLleno > 0 && r.Ping > 0 ? r.PingLleno - r.Ping : 0; int N(double v, double bien, double justo) => v >= bien ? 2 : v >= justo ? 1 : 0; string T(double gb) { double s = gb * 8000 / Math.Max(0.1, r.Baja); return s < 90 ? "un minuto" : s < 5400 ? Math.Round(s / 60) + " min" : (s / 3600).ToString("0.#", new System.Globalization.CultureInfo("es-ES")) + " horas"; }
            return new List<(string, int, string)>
            {
                ("Jugar online", p <= 40 && r.Baile < 12 ? 2 : p <= 90 ? 1 : 0, p <= 40 && r.Baile < 12 ? "Ping bajo y estable." : p > 90 ? "El ping es alto: notarás retraso." : r.Baile >= 12 ? "El ping baila: puede dar algún tirón." : "Bien, pero no para competir."),
                ("Jugar mientras otros usan la red", r.PingLleno < 0 ? 1 : extra < 30 ? 2 : extra < 90 ? 1 : 0, r.PingLleno < 0 ? "No lo he podido medir." : extra < 30 ? "El ping casi no sube con la red llena." : "Con la red llena, el ping sube a " + Num(r.PingLleno) + " ms."),
                ("Ver series en 4K", N(r.Baja, 40, 22), r.Baja >= 40 ? "Hasta " + Math.Max(1, (int)(r.Baja / 25)) + (r.Baja / 25 >= 2 ? " a la vez." : " a la vez.") : r.Baja >= 22 ? "Una, si nadie más usa la red." : "Mejor en 1080p."), ("Hacer directos en Twitch", N(r.Sube, 10, 6), r.Sube >= 10 ? "1080p a 60 sin problema." : r.Sube >= 6 ? "Mejor a 720p." : "La subida se queda corta."), ("Videollamadas y Discord", Math.Min(N(r.Sube, 4, 1.5), N(r.Baja, 4, 1.5)), r.Sube >= 4 ? "Con cámara y compartiendo pantalla." : "Mejor sin cámara."),
                ("Bajar un juego de 50 GB", N(r.Baja, 100, 30), "Tarda " + T(50) + "."),
            };
        }
        public static readonly Vista V = new Vista("Test de velocidad", 640, 600, Construir) { Pie = () => Midiendo ? "Para que salga bien, no descargues nada mientras tanto." : gastado > 0 ? "Este test ha gastado " + Util.Tam(gastado) + ". Medido con los servidores de Cloudflare." : "Con fibra gasta más o menos 1 GB. Con datos del móvil, mejor no." };
        public static void Mostrar() { Ultimo ??= D_.L.FirstOrDefault(); V.Mostrar(); } public static void CerrarTodo() { corta?.Cancel(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; V.Sitio = fase; cara = V.Pinta(4, y, 220, 150, Reloj); if (Midiendo) V.B("PARAR", 60, y + 154, 110, 32, () => corta?.Cancel(), 9); else V.B(Ultimo == null ? "EMPEZAR" : "OTRA VEZ", 44, y + 154, 140, 34, () => V.Hacer(async () => { await Probar(); V.Construir(); }), 10.5, true); var r = Ultimo;
            void Dato(string n, double v, string u, int x, int yy, string f) { V.T(n, x, yy, 170, 16, 8.5, fase == f ? Vista.Acento : Vista.Gris, true); V.T((v < 0 ? fase == f ? "…" : "—" : Num(v)) + (v < 0 ? "" : " " + u), x, yy + 15, 170, 32, 17, Color.White, true); } Dato("BAJADA", r?.Baja ?? -1, "Mb/s", 246, y + 8, "BAJADA"); Dato("SUBIDA", r?.Sube ?? -1, "Mb/s", 424, y + 8, "SUBIDA"); Dato("PING", r?.Ping ?? -1, "ms", 246, y + 74, "PING"); Dato("PING CON LA RED LLENA", r?.PingLleno ?? -1, "ms", 424, y + 74, "BAJADA");
            if (r != null && !Midiendo && r.Sube >= 0) V.T("Bajas a " + Num(r.Baja / 8) + " MB por segundo, que es lo que pone Steam.", 246, y + 140, 330, 34, 9.5, Vista.Gris); y += 206; if (Midiendo) { V.T(fase == "PING" ? "Mirando el ping…" : fase == "BAJADA" ? "Midiendo la bajada…" : "Midiendo la subida…", 6, y, 400, 22, 11, Vista.Blanco); return; }
            if (r != null && r.Sube >= 0) { V.T("PARA QUÉ TE DA", 6, y, 300, 20, 10, Color.White, true); y += 26; foreach (var (q, va, nota) in Para(r)) { V.T(va == 2 ? "✔" : va == 1 ? "≈" : "✖", 8, y, 22, 22, 11, va == 2 ? Vista.Verde : va == 1 ? Vista.Ambar : Vista.Rojo, true); V.T(q, 34, y + 1, 226, 20, 10, Color.White); V.T(nota, 266, y + 2, 320, 20, 9.5, Vista.Gris); y += 26; } y += 12; }
            if (D_.L.Count > 1) { V.T("LAS DE ANTES", 6, y, 300, 20, 10, Color.White, true); y += 24; foreach (var a in D_.L.Skip(1).Take(10)) { DateTime.TryParse(a.Dia, out var d); V.T(SteamCosas.Hace(d), 8, y, 140, 18, 9.5, Vista.Gris); V.T("↓ " + Num(a.Baja), 160, y, 100, 18, 9.5, Vista.Blanco); V.T("↑ " + Num(a.Sube), 270, y, 100, 18, 9.5, Vista.Blanco); V.T(Num(a.Ping) + " ms", 380, y, 100, 18, 9.5, Vista.Blanco); y += 21; } }
            if (r == null) V.T("Mide lo rápido que va tu internet y te dice para qué te da: jugar, ver 4K, hacer directos… Tarda unos 20 segundos.", 6, y, w, 40, 10.5, Vista.Blanco);
        }
        /// la aguja: va a saltos de 10 (0, 1, 10, 100, 1000) para que se vea igual de bien una red lenta que una rápida
        static void Reloj(Graphics g)
        {
            double v = Midiendo ? aguja : Ultimo?.Baja ?? 0, k = Math.Max(0, Math.Min(1, Math.Log10(1 + Math.Max(0, v)) / 3.0)); using (var p1 = new Pen(Tema.TC(60), 12)) using (var p2 = new Pen(Vista.Acento, 12)) using (var f1 = G.FntP("Arial", 24, FontStyle.Bold)) using (var f2 = G.FntP("Arial", 9)) using (var gr = new SolidBrush(Vista.Gris)) using (var ce = new StringFormat { Alignment = StringAlignment.Center })
            { g.DrawArc(p1, 24, 14, 172, 172, 180, 180); if (k > 0.005) g.DrawArc(p2, 24, 14, 172, 172, 180, (float)(180 * k)); g.DrawString(v <= 0 && !Midiendo ? "—" : Num(v), f1, Brushes.White, 110, 58, ce); g.DrawString("Mb/s", f2, gr, 110, 96, ce); g.DrawString("0", f2, gr, 30, 104, ce); g.DrawString("1000", f2, gr, 188, 104, ce); }
        }
    }
}
