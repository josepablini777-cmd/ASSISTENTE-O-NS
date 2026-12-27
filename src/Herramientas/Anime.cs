// =====================================================================
//  ANIME (27/12/2026). Dos herramientas:
//  Capitulos (c00lgui:capitulos, «¿Cuándo sale el capítulo?»): marcas los animes que sigues y avisa cuando sale uno. Datos de AniList (gratis, sin cuenta). La hora es la de la tele de Japón: las webs suelen ponerlo entonces o un rato después (se dice).
//     No se conecta solo si no sigues ninguno. El aviso, como el de Juegos gratis: nunca jugando ni con «No molestar», y una vez por capítulo.
//  DeQueAnime (c00lgui:deanime, «¿De qué anime es?»): una captura → anime, capítulo y minuto, con trace.moe (gratis, 100 al mes). La imagen SÍ se manda: lo dice abajo. Lo de adultos no sale en ninguna de las dos.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Capitulos
    {
        public class A { public int Id, Ep, Total, Avisado, Fama; public long Cuando; public string Nombre = "", Foto = "", Estado = "", Ver = "", Web = ""; public DateTime Hora => Local(Cuando); }
        public class Datos { public List<A> L = new List<A>(); public string Mirado = ""; }
        static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("anime.json"); static readonly CultureInfo Es = new CultureInfo("es-ES"); static readonly DateTime Epoca = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public static DateTime Local(long s) => Epoca.AddSeconds(s).ToLocalTime(); public static Func<DateTime> Reloj = () => DateTime.Now; static long Ahora => (long)(Reloj().ToUniversalTime() - Epoca).TotalSeconds;
        const string Campos = "id title{romaji english} episodes status popularity isAdult siteUrl coverImage{large} nextAiringEpisode{airingAt episode} externalLinks{site url type}";
        static async Task<object> Pide(string q, Dictionary<string, object> v) { var r = D.Dic(await Web.Json("https://graphql.anilist.co", Web.Js.Serialize(new Dictionary<string, object> { { "query", q }, { "variables", v } }))); return D.Get(D.Dic(D.Get(r, "data")), "Page"); }
        static A Leer(object o)
        {
            var d = D.Dic(o); if (d == null || D.Bool(D.Get(d, "isAdult"))) return null; var t = D.Dic(D.Get(d, "title")); var s = D.Dic(D.Get(d, "nextAiringEpisode")); var a = new A { Id = D.Int(D.Get(d, "id")), Nombre = D.Str(D.Get(t, "english")) ?? D.Str(D.Get(t, "romaji")) ?? "", Total = D.Int(D.Get(d, "episodes")), Estado = D.Str(D.Get(d, "status")) ?? "", Fama = D.Int(D.Get(d, "popularity")), Web = D.Str(D.Get(d, "siteUrl")) ?? "", Foto = D.Str(D.Get(D.Dic(D.Get(d, "coverImage")), "large")) ?? "" };
            if (s != null) { a.Ep = D.Int(D.Get(s, "episode")); a.Cuando = (long)D.Num(D.Get(s, "airingAt")); }
            var ls = D.Arr(D.Get(d, "externalLinks")).Select(D.Dic).Where(x => x != null && D.Str(D.Get(x, "type")) == "STREAMING").Select(x => (s: D.Str(D.Get(x, "site")) ?? "", u: D.Str(D.Get(x, "url")) ?? "")).Where(x => x.u.StartsWith("https://")).ToList(); foreach (var q in new[] { "Crunchyroll", "Netflix", "Amazon Prime Video", "Disney Plus", "Max" }) { var x = ls.FirstOrDefault(z => z.s == q); if (x.u != null) { a.Ver = x.s + "|" + x.u; break; } }
            return a.Id > 0 && a.Nombre != "" ? a : null;
        }
        public static async Task<List<A>> Buscar(string q) => D.Arr(D.Get(D.Dic(await Pide("query($q:String){Page(perPage:20){media(search:$q,type:ANIME,isAdult:false){" + Campos + "}}}", new Dictionary<string, object> { { "q", q } })), "media")).Select(Leer).Where(x => x != null).ToList();
        public static async Task<List<A>> De(IEnumerable<int> ids) => D.Arr(D.Get(D.Dic(await Pide("query($i:[Int]){Page(perPage:50){media(id_in:$i,type:ANIME){" + Campos + "}}}", new Dictionary<string, object> { { "i", ids.ToArray() } })), "media")).Select(Leer).Where(x => x != null).ToList();
        /// lo que sale en los próximos 7 días
        static async Task<List<A>> Semana()
        {
            var l = new List<A>(); long a = (long)(Reloj().Date.ToUniversalTime() - Epoca).TotalSeconds; for (int p = 1; p <= 5; p++)
            {
                var d = D.Dic(await Pide("query($p:Int,$a:Int,$b:Int){Page(page:$p,perPage:50){pageInfo{hasNextPage} airingSchedules(airingAt_greater:$a,airingAt_lesser:$b,sort:TIME){airingAt episode media{" + Campos + "}}}}", new Dictionary<string, object> { { "p", p }, { "a", a }, { "b", a + 7 * 86400 } }));
                foreach (var o in D.Arr(D.Get(d, "airingSchedules")).Select(D.Dic)) { var x = Leer(D.Get(o, "media")); if (x != null) { x.Ep = D.Int(D.Get(o, "episode")); x.Cuando = (long)D.Num(D.Get(o, "airingAt")); l.Add(x); } } if (!D.Bool(D.Get(D.Dic(D.Get(d, "pageInfo")), "hasNextPage"))) break;
            }
            return l;
        }
        public static void Seguir(A a, bool si) { D_.L.RemoveAll(x => x.Id == a.Id); if (si) { a.Avisado = a.Cuando > 0 && a.Cuando <= Ahora ? a.Ep : a.Ep - 1; D_.L.Add(a); } Guarda(); }
        static void Guarda() => Almacen.Guardar("anime.json", D_); public static bool Sigo(int id) => D_.L.Any(x => x.Id == id);
        /// pone al día los que sigues sin perder uno que ya ha salido y del que aún no se ha avisado
        public static async Task PonerAlDia()
        {
            for (int k = 0; k < D_.L.Count; k += 50) foreach (var n in await De(D_.L.Skip(k).Take(50).Select(x => x.Id).ToList())) { var v = D_.L.FirstOrDefault(x => x.Id == n.Id); if (v == null) continue; v.Nombre = n.Nombre; v.Foto = n.Foto; v.Estado = n.Estado; v.Total = n.Total; v.Ver = n.Ver; if (v.Cuando > 0 && v.Cuando <= Ahora && v.Avisado < v.Ep) continue; v.Ep = n.Ep; v.Cuando = n.Cuando; if (v.Avisado < n.Ep - 1) v.Avisado = n.Ep - 1; }
            D_.Mirado = Reloj().ToString("yyyy-MM-dd HH:mm"); Guarda();
        }
        // ---- avisar ----
        static Timer reloj; static DateTime reintento; static bool mirando; public static string UltimoAviso = "";
        public static void AlArrancar() { reloj = new Timer { Interval = 60000 }; reloj.Tick += async (s, e) => { try { await Vuelta(); } catch (Exception ex) { if (!(ex is Web.Error || ex is HttpRequestException)) App.Log("anime", ex); } }; reloj.Start(); }
        public static async Task Vuelta()
        {
            if (D_.L.Count == 0 || mirando) return; Avisar(); bool toca = !DateTime.TryParse(D_.Mirado, out var m) || (Reloj() - m).TotalHours > 8 || D_.L.Any(x => x.Cuando > 0 && x.Cuando <= Ahora && x.Avisado >= x.Ep) && (Reloj() - m).TotalMinutes > 20;
            if (!toca || Reloj() < reintento) return; reintento = Reloj().AddMinutes(20); mirando = true; try { await PonerAlDia(); if (V.SeVe && pest == "mios") V.Construir(); } finally { mirando = false; } Avisar();
        }
        public static bool Avisar()
        {
            var n = D_.L.Where(x => x.Cuando > 0 && x.Cuando <= Ahora && x.Avisado < x.Ep).OrderByDescending(x => x.Cuando).ToList(); foreach (var x in n.Where(x => Ahora - x.Cuando > 4 * 86400)) x.Avisado = x.Ep; n.RemoveAll(x => x.Avisado >= x.Ep); if (n.Count == 0 || !Avisito.SePuede) return false; foreach (var x in n) x.Avisado = x.Ep; Guarda(); var u = n[0];
            UltimoAviso = n.Count == 1 ? "Ha salido el capítulo " + u.Ep + " de " + u.Nombre + "." : "Han salido " + n.Count + " capítulos nuevos: " + string.Join(", ", n.Take(3).Select(x => x.Nombre)) + (n.Count > 3 ? "…" : ".");
            Avisito.Poner(UltimoAviso, n.Count == 1 ? "Capítulo " + u.Ep + (u.Total > 0 && u.Ep == u.Total ? " · ¡el último!" : "") : n.Count + " capítulos nuevos", n.Count == 1 ? u.Nombre : string.Join(" · ", n.Select(x => x.Nombre)), u.Foto, n.Count == 1 && u.Ver != "" ? new (string, Action)[] { ("LUEGO", null), ("VERLO", () => Vista.Abrir(u.Ver.Split('|')[1])) } : new (string, Action)[] { ("LUEGO", null), ("VER LA LISTA", Mostrar) }); if (V.SeVe) V.Construir(); return true;
        }
        // ---- la ventana ----
        static string pest = "mios", busca = ""; static List<A> res, sem; static bool cargando, todos;
        public static readonly Vista V = new Vista("¿Cuándo sale el capítulo?", 700, 620, Construir) { Pie = () => "Datos de AniList. La hora es la de Japón: las webs lo ponen entonces o un poco después." };
        public static void Mostrar() { if (D_.L.Count == 0 && pest == "mios") pest = "semana"; V.Mostrar(); V.Hacer(Carga); } public static void CerrarTodo() => V.Cerrar();
        static async Task Carga() { if (cargando) return; cargando = true; try { if (pest == "semana" && sem == null) { V.Construir(); sem = await Semana(); } if (pest == "mios" && D_.L.Count > 0 && (!DateTime.TryParse(D_.Mirado, out var m) || (Reloj() - m).TotalHours > 1)) await PonerAlDia(); } finally { cargando = false; V.Construir(); } }
        static async Task Busca() { if (busca.Trim().Length < 2) return; pest = "busca"; res = null; cargando = true; V.Construir(); try { res = await Buscar(busca.Trim()); } finally { cargando = false; V.Construir(); } }
        public static string Falta(long c) { var t = Local(c) - Reloj(); return t.TotalMinutes < 1 ? "ya ha salido" : t.TotalMinutes < 60 ? "en " + (int)t.TotalMinutes + " min" : t.TotalHours < 24 ? "en " + (int)t.TotalHours + " h" + (t.TotalHours < 10 && t.Minutes > 0 ? " y " + t.Minutes + " min" : "") : t.TotalDays < 2 ? "en 1 día" : "en " + (int)t.TotalDays + " días"; }
        static string Dia(DateTime d) => d.Date == Reloj().Date ? "Hoy" : d.Date == Reloj().Date.AddDays(1) ? "Mañana" : Mayus(d.ToString((d - Reloj()).TotalDays < 7 ? "dddd" : "dddd d 'de' MMMM", Es)); static string Mayus(string s) => char.ToUpper(s[0]) + s.Substring(1);
        static string Estado(A a) => a.Cuando > 0 ? "Capítulo " + a.Ep + (a.Total > 0 ? " de " + a.Total : "") : a.Estado == "FINISHED" ? "Terminado" + (a.Total > 0 ? ", " + a.Total + (a.Total == 1 ? " capítulo" : " capítulos") : "") : a.Estado == "NOT_YET_RELEASED" ? "Aún sin fecha" : a.Estado == "HIATUS" ? "Parado por ahora" : "Sin fecha del próximo";
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; V.Sitio = pest; V.Fila(new[] { ("mios", "LOS MÍOS" + (D_.L.Count > 0 ? " (" + D_.L.Count + ")" : "")), ("semana", "ESTA SEMANA") }, pest, 4, y, 124, p => { pest = p; V.Hacer(Carga); }, 30); V.Caja("busca", busca, "Busca un anime", 280, y, 270, 80, t => busca = t, _ => V.Hacer(Busca)); V.B("BUSCAR", 558, y, 92, 30, () => V.Hacer(Busca), 9); y += 44;
            void Fila(A a, bool conHora)
            {
                var q = a; bool s = Sigo(a.Id); V.Foto(a.Foto, a.Nombre, 4, y, 44, 60); V.T(a.Nombre, 58, y + 4, 370, 20, 10.5, Color.White, true); V.T(conHora ? a.Hora.ToString("HH:mm") + "  ·  " + Estado(a) : Estado(a) + (a.Cuando > 0 ? "  ·  " + Dia(a.Hora) + " a las " + a.Hora.ToString("HH:mm") : ""), 58, y + 26, 370, 18, 9.5, Vista.Gris);
                if (a.Cuando > 0) V.T(Mayus(Falta(a.Cuando)), 432, y + 20, 108, 20, 10, a.Cuando <= Ahora ? Vista.Verde : Vista.Acento, true); if (a.Ver != "" && s) V.T("En " + a.Ver.Split('|')[0], 58, y + 44, 200, 16, 8.5, Vista.Gris); bool fin = a.Estado == "FINISHED" && !s; if (!fin) V.B(s ? "SIGUIENDO" : "SEGUIR", 546, y + 14, 104, 30, () => { Seguir(q, !s); V.Di(s ? "Ya no te aviso de " + q.Nombre + "." : "Te aviso cuando salga un capítulo."); V.Construir(); }, 8.5, !s); y += 68;
            }
            if (cargando && (pest != "mios")) { V.T("Mirando…", 6, y, 300, 22, 11, Vista.Blanco); return; }
            if (pest == "busca") { if (res == null) return; if (res.Count == 0) V.T("No encuentro ninguno. Prueba con su nombre en inglés o en japonés.", 6, y, w, 24, 10.5, Vista.Blanco); foreach (var a in res) Fila(a, false); return; }
            if (pest == "mios")
            {
                if (D_.L.Count == 0) { V.T("Aún no sigues ninguno. Búscalo arriba o míralos en ESTA SEMANA y pulsa SEGUIR: te aviso en cuanto salga un capítulo, si c00lgui está abierto.", 6, y, w, 44, 10.5, Vista.Blanco); return; }
                foreach (var a in D_.L.OrderBy(x => x.Cuando == 0 ? long.MaxValue : x.Cuando)) Fila(a, false); return;
            }
            if (sem == null) return; var ver = sem.Where(a => todos || a.Fama >= Corte(sem) || Sigo(a.Id)).ToList(); foreach (var g in ver.GroupBy(a => a.Hora.Date)) { V.T(Dia(g.Key).ToUpper(Es) + (g.Key <= Reloj().Date.AddDays(1) ? "" : "  " + g.Key.Day), 6, y, 300, 22, 11, Vista.Acento, true); y += 28; foreach (var a in g) Fila(a, true); y += 8; }
            V.B(todos ? "SOLO LOS MÁS VISTOS" : "VER TODOS (" + sem.Count + ")", 4, y, 200, 32, () => { todos = !todos; V.Construir(); }, 9);
        }
        static int Corte(List<A> l) { var o = l.Select(x => x.Fama).OrderByDescending(x => x).ToList(); return o.Count <= 36 ? 0 : o[35]; }
    }

    /// un aviso que no molesta: el personaje (o el globo) y la tarjeta junto al reloj. Nunca jugando, a pantalla completa ni con «No molestar»
    public static class Avisito
    {
        public static bool SePuede { get { var p = App.Panel; return p != null && !NoMolestar.Activo && Sentado.Completa() == "" && !Clips.Jugando && !Tarjeta.Visible && (p.Escondido || !p.Ocupado); } }
        public static async void Poner(string dice, string titulo, string texto, string foto, params (string, Action)[] botones)
        {
            try { var p = App.Panel; if (p.Escondido) { Bandeja.UltimoGlobo = dice; Sentado.Avisar(dice); } else p.Decir(dice); string f = null; if (!string.IsNullOrEmpty(foto)) try { var i = await Web.Foto(foto); if (i != null) { f = Lab.Ruta("aviso.png"); Directory.CreateDirectory(Path.GetDirectoryName(f)); lock (i) i.Save(f, ImageFormat.Png); } } catch { f = null; } Tarjeta.Poner(new Tarjeta.Datos { Titulo = titulo, Texto = texto, Foto = f, Ms = 20000, Botones = botones }); } catch (Exception ex) { App.Log("avisito", ex); }
        }
    }

    public static class DeQueAnime
    {
        public class R { public string Nombre = "", Ep = "", Foto = "", Trozo = "", Web = ""; public int Id; public double Seg, Igual; public string Minuto => TimeSpan.FromSeconds(Seg).ToString(Seg >= 3600 ? @"h\:mm\:ss" : @"m\:ss"); }
        static Image foto; static List<R> res; static bool mirando; static string cuantas = "";
        public static readonly Vista V = new Vista("¿De qué anime es esto?", 660, 600, Construir) { Pie = () => "La imagen se manda a trace.moe para buscarla." + cuantas, Soltar = a => De(a[0]), Tecla = e => { if (e.Control && e.KeyCode == Keys.V) { e.Handled = true; Pegar(); } } };
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() => V.Cerrar(); public static List<R> Resultado => res;
        static void Pegar()
        {
            try { if (Clipboard.ContainsImage()) { using (var i = Clipboard.GetImage()) Mirar(new Bitmap(i)); return; } if (Clipboard.ContainsFileDropList() && Clipboard.GetFileDropList().Count > 0) { De(Clipboard.GetFileDropList()[0]); return; } } catch (Exception ex) { App.Log("portapapeles", ex); }
            V.Di("No hay ninguna imagen copiada. Haz una captura con Windows + Mayús + S.", true);
        }
        static void Elegir() { using (var d = new OpenFileDialog { Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif;*.avif" }) if (d.ShowDialog(V.F) == DialogResult.OK) De(d.FileName); }
        public static void De(string r) { try { if (new FileInfo(r).Length > 60 << 20) { V.Di("Ese archivo es demasiado grande para ser una captura.", true); return; } var i = Web.Leer(File.ReadAllBytes(r), 1280); if (i == null) V.Di("Eso no es una imagen que sepa abrir.", true); else Mirar(i); } catch (Exception ex) { V.Di("No la puedo abrir: " + ex.Message, true); } }
        public static void Mirar(Image i) { if (mirando) return; foto = i; res = null; V.Di(""); V.Hacer(Buscar); }
        static byte[] Jpg(Image i) { double k = Math.Min(1, 640.0 / Math.Max(i.Width, i.Height)); using (var b = new Bitmap(Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k)), PixelFormat.Format24bppRgb)) using (var m = new MemoryStream()) { using (var g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(i, 0, 0, b.Width, b.Height); } b.Save(m, ImageFormat.Jpeg); return m.ToArray(); } }
        static async Task Buscar()
        {
            mirando = true; V.Construir(); try
            {
                var c = new ByteArrayContent(Jpg(foto)); c.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg"); string t; try { t = Web.Falso?.Invoke("trace", null) ?? System.Text.Encoding.UTF8.GetString(await Web.Bytes("https://api.trace.moe/search?anilistInfo&cutBorders", c, 4 << 20, 45)); } catch (Web.Error e) when (e.Codigo == 402) { throw new Web.Error(-1, "ya has gastado las 100 búsquedas de este mes."); }
                var d = D.Dic(Web.Js.DeserializeObject(t)); res = Leer(d); int q = D.Int(D.Get(d, "quota")), u = D.Int(D.Get(d, "quotaUsed")); cuantas = q > 0 ? " Te quedan " + Math.Max(0, q - u) + " este mes." : "";
                if (res.Count > 0) try { var a = (await Capitulos.De(res.Select(x => x.Id).Distinct())).ToDictionary(x => x.Id); foreach (var r in res) if (a.TryGetValue(r.Id, out var x)) { r.Foto = x.Foto; r.Web = x.Web; } } catch (Exception) { }
            }
            finally { mirando = false; V.Construir(); }
        }
        public static List<R> Leer(Dictionary<string, object> d) => D.Arr(D.Get(d, "result")).Select(D.Dic).Where(x => x != null).Select(x => (x, a: D.Dic(D.Get(x, "anilist")))).Where(x => x.a != null && !D.Bool(D.Get(x.a, "isAdult"))).Select(x => { var t = D.Dic(D.Get(x.a, "title")); return new R { Id = D.Int(D.Get(x.a, "id")), Nombre = D.Str(D.Get(t, "english")) ?? D.Str(D.Get(t, "romaji")) ?? D.Str(D.Get(t, "native")) ?? "?", Ep = D.Str(D.Get(x.x, "episode")) ?? "", Seg = D.Num(D.Get(x.x, "from")), Igual = D.Num(D.Get(x.x, "similarity")), Trozo = D.Str(D.Get(x.x, "image")) ?? "" }; }).GroupBy(x => x.Id).Select(g => g.OrderByDescending(x => x.Igual).First()).OrderByDescending(x => x.Igual).Take(5).ToList();
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; V.Sitio = res == null ? "" : "r"; V.B("PEGAR LA CAPTURA", 4, y, 200, 42, Pegar, 10.5, foto == null); V.B("ELEGIR UNA IMAGEN", 212, y, 190, 42, Elegir, 9.5); y += 56; if (foto == null) { y = V.Parrafo("Haz una captura del vídeo (Windows + Mayús + S), vuelve aquí y pégala. También puedes soltar una imagen encima.", 6, y, w, 10.5, Vista.Blanco); V.Parrafo("Va mejor con la imagen entera, sin recortar y sin letras encima. Los dibujos de fans y los manga no los encuentra.", 6, y + 4, w, 9.5, Vista.Gris); return; }
            var f = foto; V.Pinta(4, y, 256, 144, g => { using (var b = new SolidBrush(Tema.TC(45))) g.FillRectangle(b, 0, 0, 256, 144); double k = Math.Min(256.0 / f.Width, 144.0 / f.Height); int a = (int)(f.Width * k), h = (int)(f.Height * k); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(f, (256 - a) / 2, (144 - h) / 2, a, h); });
            if (mirando) { V.T("Buscando en miles de capítulos…", 276, y + 10, 340, 22, 11, Vista.Blanco); return; } if (res == null) return; if (res.Count == 0) { V.T("No lo encuentro.", 276, y + 10, 340, 24, 13, Vista.Ambar, true); return; }
            var r = res[0]; bool seguro = r.Igual >= 0.9; V.T(seguro ? "ES ESTE" : "NO ESTOY SEGURO, PERO SE PARECE A", 276, y, 340, 18, 9, seguro ? Vista.Verde : Vista.Ambar, true); V.T(r.Nombre, 276, y + 20, 340, 48, 14, Color.White, true); V.T((r.Ep != "" ? "Capítulo " + r.Ep + "  ·  " : "") + "minuto " + r.Minuto, 276, y + 72, 340, 22, 12, Vista.Acento, true); V.B("SU FICHA", 276, y + 106, 100, 30, () => Vista.Abrir(r.Web != "" ? r.Web : "https://anilist.co/anime/" + r.Id), 8.5); V.B("COPIAR", 384, y + 106, 90, 30, () => V.Copiar(r.Nombre + (r.Ep != "" ? ", capítulo " + r.Ep : "") + ", minuto " + r.Minuto), 8.5); y += 158;
            V.T("COMPARA", 6, y, 300, 20, 10, Color.White, true); y += 24; V.Foto(r.Trozo, r.Nombre, 4, y, 256, 144); if (r.Foto != "") V.Foto(r.Foto, r.Nombre, 276, y, 102, 144); V.T("Arriba, la tuya. Aquí, la escena que ha encontrado: si no es la misma, no le hagas caso.", 392, y + 4, 220, 70, 9.5, Vista.Gris); y += 158;
            if (!seguro && res.Count > 1) { V.T("TAMBIÉN PODRÍA SER", 6, y, 300, 20, 10, Color.White, true); y += 24; foreach (var o in res.Skip(1)) { V.Foto(o.Trozo, o.Nombre, 4, y, 96, 54); V.T(o.Nombre, 110, y + 6, 480, 20, 10.5, Color.White, true); V.T((o.Ep != "" ? "Capítulo " + o.Ep + "  ·  " : "") + "minuto " + o.Minuto, 110, y + 28, 480, 18, 9.5, Vista.Gris); y += 62; } }
        }
    }
}
