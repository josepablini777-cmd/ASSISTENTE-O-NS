// =====================================================================
//  RADIO de todo el mundo (27/12/2026; botón c00lgui:radio, voz «pon la radio»). Emisoras de radio-browser.info (libre, hecha entre todos, sin cuenta).
//  Suena con el motor de vídeos (ffmpeg → Tubo → Altavoz): abre cualquier formato. El título de lo que suena lo manda la emisora («StreamTitle» en el diario de ffmpeg).
//  Mientras suena, las skins callan (Musica.Sonando) y la música tuya se pausa; si pones música, la radio se para. En pruebas (Lab.Prueba) no sale sonido, pero todo lo demás va igual.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Radio
    {
        public class Emisora { public string Id = "", Nombre = "", Url = "", Foto = "", Pais = "", Gustos = ""; public int Kbps; } public class Datos { public List<Emisora> Fav = new List<Emisora>(); public Emisora Ultima; }
        static Datos datos; static Datos D_ => datos ??= Almacen.Leer<Datos>("radio.json"); static void Guardar() => Almacen.Guardar("radio.json", D_);
        public static Emisora Puesta { get; private set; } public static bool Suena => Puesta != null; public static string Titulo { get; private set; } = ""; public static string Error = ""; static Process proc; static Altavoz alt; static Tubo tubo; static int turno, apagaA, empezo; static System.Windows.Forms.Timer reloj; static bool llenando; public static long Recibido; static volatile float nivel;

        // ================= buscar =================
        static readonly string[] Casas = { "fi1", "de1", "de2", "at1", "nl1" }; static int casa;
        public static async Task<List<Emisora>> Pedir(string filtro)
        {
            Exception ult = null; for (int i = 0; i < Casas.Length; i++) try { using (var c = new CancellationTokenSource(9000)) return Leer(await Web.Json("https://" + Casas[(casa + i) % Casas.Length] + ".api.radio-browser.info/json/stations/search?limit=60&hidebroken=true&order=clickcount&reverse=true" + filtro, null, c.Token)).Also(() => casa = (casa + i) % Casas.Length); } catch (Exception ex) { ult = ex is OperationCanceledException ? new Web.Error(0, "la lista de emisoras no contesta. Prueba en un rato.") : ex; } throw ult;
        }
        static T Also<T>(this T x, Action a) { a(); return x; }
        public static List<Emisora> Leer(object json) => (json as object[] ?? new object[0]).Select(D.Dic).Where(x => x != null).Select(x => new Emisora { Id = D.Str(D.Get(x, "stationuuid")) ?? "", Nombre = Regex.Replace(D.Str(D.Get(x, "name")) ?? "", @"\s+", " ").Trim(), Url = D.Str(D.Get(x, "url_resolved")) is string u && u != "" ? u : D.Str(D.Get(x, "url")) ?? "", Foto = D.Str(D.Get(x, "favicon")) ?? "", Pais = D.Str(D.Get(x, "countrycode")) ?? "", Gustos = string.Join(", ", (D.Str(D.Get(x, "tags")) ?? "").Split(',').Select(t => t.Trim()).Where(t => t != "" && t.Length < 20).Take(3)), Kbps = D.Int(D.Get(x, "bitrate")) })
            .Where(e => e.Nombre != "" && Vale(e.Url)).GroupBy(e => e.Url).Select(g => g.First()).ToList();
        public static bool Vale(string u) => Uri.TryCreate(u, UriKind.Absolute, out var x) && (x.Scheme == "http" || x.Scheme == "https") && !x.IsLoopback && x.HostNameType != UriHostNameType.Unknown && !Regex.IsMatch(x.Host, @"^(10|127|192\.168|172\.(1[6-9]|2\d|3[01])|169\.254)\.");
        static string MiPais { get { try { var p = RegionInfo.CurrentRegion.TwoLetterISORegionName; return Regex.IsMatch(p, "^[A-Z]{2}$") ? p : "ES"; } catch { return "ES"; } } }
        static string NombrePais(string p) { try { return p == "" ? "" : new RegionInfo(p).DisplayName; } catch { return p; } }

        // ================= sonar =================
        public static void Poner(Emisora e)
        {
            Parar(false); var ff = Motor.Ff; if (ff == "") { V.Di("Hace falta el motor de vídeos. Está en Ajustes > Descargas.", true); return; } if (!Vale(e.Url)) { V.Di("La dirección de esa emisora no vale.", true); return; } if (Musica.SonandoLoTuyo) Musica.Pausa();
            int n = ++turno; Puesta = e; Titulo = ""; Error = ""; llenando = true; Recibido = 0; empezo = App.Ahora; D_.Ultima = e; Guardar(); tubo = new Tubo(Altavoz.Hz * 6); var tb = tubo;
            var psi = new ProcessStartInfo(ff, "-hide_banner -nostdin -loglevel verbose -protocol_whitelist http,https,tcp,tls,crypto,hls,httpproxy -reconnect 1 -reconnect_streamed 1 -reconnect_on_network_error 1 -reconnect_delay_max 6 -rw_timeout 15000000 -user_agent " + Util.Arg("c00lgui/" + EstaVersion.Num) + " -i " + Util.Arg(e.Url) + " -vn -ac 2 -ar 48000 -f s16le pipe:1") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardErrorEncoding = Encoding.UTF8 };
            try { var p = new Process { StartInfo = psi, EnableRaisingEvents = true }; string ult = ""; p.ErrorDataReceived += (s, a) => { if (a.Data == null) return; var m = Regex.Match(a.Data, @"StreamTitle\s*: (.*)$"); if (m.Success) { var t = Limpio(m.Groups[1].Value); Ui(() => { if (n == turno && t != Titulo) { Titulo = t; cara?.Invalidate(); botones?.Invoke(); } }); } else if (Regex.IsMatch(a.Data, "error|fail|refused|not found|invalid|40\\d|50\\d", RegexOptions.IgnoreCase)) ult = a.Data; }; proc = p; p.Start(); Cerebro.Job(p); p.BeginErrorReadLine();
                new Thread(() => { try { var o = p.StandardOutput.BaseStream; var b = new byte[19200]; var c = new short[9600]; int q = 0, r; while (n == turno && (r = o.Read(b, q, b.Length - q)) > 0) { q += r; int k = q / 4 * 4; if (k == 0) continue; Buffer.BlockCopy(b, 0, c, 0, k); while (n == turno && tb.Hay + k / 4 > tb.Cabe) Thread.Sleep(40); tb.Meter(c, k / 4); Recibido += k / 4; q -= k; if (q > 0) Buffer.BlockCopy(b, k, b, 0, q); } } catch (Exception ex) { App.Log("radio", ex); } Ui(() => { if (n != turno) return; var nom = Puesta?.Nombre; bool sono = Recibido > 48000; Parar(); App.Log("radio: " + nom + ": " + ult); V.Di(sono ? nom + " ha dejado de emitir." : nom + " no emite ahora. Prueba con otra.", true); }); }) { IsBackground = true, Name = "radio" }.Start(); }
            catch (Exception ex) { App.Log("radio", ex); Parar(); V.Di("No he podido poner la radio.", true); return; }
            void Dar(short[] b, int m) { if (llenando) { if (tb.Hay < Altavoz.Hz) { Array.Clear(b, 0, m * 2); return; } llenando = false; } if (tb.Sacar(b, m) < m && proc != null) llenando = true; float v = App.Aj.RadVol / 100f; v *= v; float mx = 0; for (int i = 0; i < m * 2; i++) { float x = b[i] * v; if (Math.Abs((int)b[i]) > mx) mx = Math.Abs((int)b[i]); b[i] = (short)x; } nivel = Math.Max(mx / 32768f, nivel * 0.9f); }
            if (!Lab.Prueba) alt = new Altavoz(Dar, "", 120); else { var b = new short[9600]; new Thread(() => { while (n == turno) { Dar(b, 4800); Thread.Sleep(100); } }) { IsBackground = true }.Start(); }
            reloj = new System.Windows.Forms.Timer { Interval = 100 }; reloj.Tick += (s, a) => { if (Musica.SonandoLoTuyo && !Lab.Prueba) { Parar(); return; } if (apagaA != 0 && App.Ahora - apagaA > 0) { apagaA = 0; Parar(); return; } if (V.SeVe) cara?.Invalidate(); }; reloj.Start(); if (!Lab.Prueba && e.Id != "") _ = Contar(e.Id); V.Construir();
        }
        static async Task Contar(string id) { try { await Web.Texto("https://" + Casas[casa] + ".api.radio-browser.info/json/url/" + Uri.EscapeDataString(id)); } catch { } }   // su web pide que se le diga qué emisora se pone: así ordena las más oídas
        static string Limpio(string t) { t = Regex.Replace(System.Net.WebUtility.HtmlDecode(t), @"\s+", " ").Trim(' ', '-', '~', '|'); var x = Regex.Match(t, "text=\"([^\"]+)\""); if (x.Success) t = x.Groups[1].Value; return Regex.IsMatch(t, @"^(unknown|https?://\S+|\W*)$", RegexOptions.IgnoreCase) ? "" : t.Length > 160 ? t.Substring(0, 160) : t; }
        public static void Parar(bool rehacer = true)
        {
            turno++; reloj?.Dispose(); reloj = null; var a = alt; alt = null; a?.Parar(); var p = proc; proc = null; if (p != null) try { if (!p.HasExited) p.Kill(); p.Dispose(); } catch { } Puesta = null; Titulo = ""; nivel = 0; if (rehacer) V.Construir();
        }
        static void Ui(Action a) { var p = App.Panel; if (p == null || p.IsDisposed || !p.IsHandleCreated) return; try { p.BeginInvoke(a); } catch { } }
        /// voz y charla: la última, o la primera de las favoritas, o la más oída del país
        public static void PonerAlgo() { var e = D_.Ultima ?? D_.Fav.FirstOrDefault(); if (e != null) Poner(e); else V.Hacer(async () => { var l = await Pedir("&countrycode=" + MiPais); if (l.Count > 0) Poner(l[0]); }); }

        // ================= la ventana =================
        static readonly (string, string)[] Estilos = { ("", "LAS MÁS OÍDAS"), ("pop", "POP"), ("rock", "ROCK"), ("electronic", "ELECTRÓNICA"), ("lofi", "LO-FI"), ("reggaeton", "REGUETÓN"), ("hip hop", "HIP HOP"), ("metal", "METAL"), ("jazz", "JAZZ"), ("classical", "CLÁSICA"), ("80s", "LOS 80"), ("anime", "ANIME"), ("game", "VIDEOJUEGOS"), ("news", "NOTICIAS") };
        static List<Emisora> lista; static string ver = "sitio", estilo = "", busca = ""; static bool mundo, cargando; static int turnoL; static Lienzo cara; static Action botones;
        public static readonly Vista V = new Vista("Radio", 720, 620, Construir) { Pie = () => "Emisoras de radio-browser.info, gratis y sin cuenta." };
        public static void Mostrar() { if (lista == null && D_.Fav.Count > 0) ver = "fav"; V.Mostrar(); if (lista == null && !cargando && ver != "fav") V.Hacer(Cargar); } public static void CerrarTodo() { Parar(false); V.Cerrar(); }
        static async Task Cargar() { int n = ++turnoL; cargando = true; lista = null; V.Construir(); try { var l = await Pedir((ver == "busca" ? "&name=" + Uri.EscapeDataString(busca.Trim()) : (estilo != "" ? "&tag=" + Uri.EscapeDataString(estilo) : "") + (mundo ? "" : "&countrycode=" + MiPais))); if (n == turnoL) lista = l; } finally { if (n == turnoL) { cargando = false; lista ??= new List<Emisora>(); V.Construir(); } } }
        static void Construir()
        {
            V.Sitio = ver + estilo + mundo; int w = V.Ancho - 24, y = 4; botones = null; cara = null;
            if (Puesta != null)
            {
                var e = Puesta; V.Foto(e.Foto, e.Nombre, 4, y, 60, 60); cara = V.Pinta(74, y, 380, 60, g =>
                {
                    using (var f1 = G.FntP("Arial", 12, FontStyle.Bold)) using (var f2 = G.FntP("Arial", 9.5)) using (var b = new SolidBrush(Vista.Verde)) using (var c = new SolidBrush(Vista.Acento)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    { g.DrawString(e.Nombre, f1, Brushes.White, new RectangleF(0, 2, 376, 22), sf); g.DrawString(llenando ? (App.Ahora - empezo > 12000 ? "Tarda en contestar…" : "Conectando…") : Titulo != "" ? "♪ " + Titulo : "En directo", f2, b, new RectangleF(0, 25, 376, 18), sf); if (!App.Aj.Epilepsia) for (int i = 0; i < 40; i++) { float h = 1 + 11 * nivel * (0.35f + 0.65f * (float)Math.Abs(Math.Sin(App.Ahora / 170.0 + i * 1.7))); g.FillRectangle(c, 2 + i * 6, 58 - h, 4, h); } }
                }); V.B("■ PARAR", 462, y, 96, 32, () => Parar(), 9, true); V.B(D_.Fav.Any(x => x.Url == e.Url) ? "♥" : "♡", 564, y, 40, 32, () => Marcar(e), 12);
                var bC = V.B("PONER EN MÚSICA", 462, y + 36, 142, 26, () => { var t = Titulo; if (t != "") { Parar(); V.Di("Buscando «" + t + "»…"); V.Hacer(async () => { var r = await Cancion.EnMusica(t); V.Di(r); }); } }, 7.5); void Pon() { if (!bC.IsDisposed) bC.Visible = Titulo.Contains(" - "); } botones = Pon; Pon(); var d = new Deslizador { Location = new Point(612, y + 4), Size = new Size(64, 26), Minimo = 0, Maximo = 100, Paso = 5, Valor = App.Aj.RadVol, BackColor = Tema.F }; d.Cambia += (s, a) => { App.Aj.RadVol = d.Valor; App.Aj.Guardar(); }; V.Mete(d);
                V.B(apagaA == 0 ? "APAGAR EN 30 MIN" : "SE APAGA EN " + Math.Max(1, (apagaA - App.Ahora) / 60000 + 1) + " MIN", 4, y + 68, 180, 26, () => { apagaA = apagaA == 0 ? App.Ahora + 1800000 : 0; V.Construir(); }, 8, apagaA != 0); y += 104;
            }
            int x = 4; void P(string id, string n, int an) { V.B(n, x, y, an, 28, () => { ver = id; if (id == "fav") V.Construir(); else V.Hacer(Cargar); }, 8.5, ver == id); x += an + 6; } P("fav", "♥ FAVORITAS", 120); P("sitio", "EXPLORAR", 104); V.Caja("busca", busca, "Busca una emisora", x + 4, y - 1, 250, 60, t => busca = t, _ => Busca()); V.B("BUSCAR", x + 262, y, 90, 28, Busca, 8.5, ver == "busca"); y += 38;
            if (ver == "sitio") { V.Fila(new[] { ("p", NombrePais(MiPais).ToUpper()), ("m", "TODO EL MUNDO") }, mundo ? "m" : "p", 4, y, 130, v => { mundo = v == "m"; V.Hacer(Cargar); }); y += 34; int cx = 4; foreach (var (id, n) in Estilos) { int an = n.Length * 8 + 26; if (cx + an > w) { cx = 4; y += 32; } var i = id; V.B(n, cx, y, an, 27, () => { estilo = i; V.Hacer(Cargar); }, 8, estilo == id); cx += an + 6; } y += 40; }
            var l = ver == "fav" ? D_.Fav : lista; if (l == null) { V.T(cargando ? "Buscando emisoras…" : "", 6, y, 400, 20, 10, Vista.Gris); return; }
            if (l.Count == 0) { V.T(ver == "fav" ? "Aún no tienes ninguna. Pulsa ♡ en la que te guste y saldrá aquí." : ver == "busca" ? "No hay ninguna que se llame así." : mundo ? "No hay ninguna de ese estilo." : "No hay ninguna de ese estilo en tu país. Prueba en TODO EL MUNDO.", 6, y, w, 20, 10.5, Vista.Blanco); return; }
            foreach (var e in l.Take(60).ToList()) { var q = e; bool es = Puesta?.Url == e.Url; V.Foto(e.Foto, e.Nombre, 4, y, 40, 40); V.T(e.Nombre, 54, y + 2, 410, 20, 10.5, es ? Vista.Verde : Color.White, true); V.T(string.Join("  ·  ", new[] { NombrePais(e.Pais), e.Gustos, e.Kbps > 0 ? e.Kbps + " kbps" : "" }.Where(t => t != "")), 54, y + 22, 410, 17, 8.5, Vista.Gris); V.B(es ? "■ PARAR" : "PONER", 480, y + 5, 110, 30, () => { if (Puesta?.Url == q.Url) Parar(); else Poner(q); }, 8.5, !es); V.B(D_.Fav.Any(f => f.Url == q.Url) ? "♥" : "♡", 598, y + 5, 40, 30, () => Marcar(q), 12); y += 48; }
        }
        static void Busca() { if (busca.Trim() == "") return; ver = "busca"; V.Hacer(Cargar); }
        static void Marcar(Emisora e) { if (D_.Fav.RemoveAll(x => x.Url == e.Url) == 0) D_.Fav.Add(e); Guardar(); V.Construir(); }
    }
}
