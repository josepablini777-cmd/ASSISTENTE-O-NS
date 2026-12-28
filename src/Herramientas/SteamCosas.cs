// =====================================================================
//  ¿QUÉ HA CAMBIADO? (c00lgui:novedades) y ¿ESTÁ MUERTO ESTE JUEGO? (c00lgui:gente). 27/12/2026. Las dos miran a Steam sin cuenta ni clave: solo se manda el número del juego.
//  Novedades: las noticias de la tienda (events/ajaxgetpartnereventspageable) pedidas en español; muchos juegos las traen traducidas. Si no (language != 5 ni 26), las traduce el traductor de c00lgui en el PC (TraductorMotor; si no está, se ofrece bajarlo).
//  Gente: cuánta juega AHORA lo dice Steam (GetNumberOfCurrentPlayers); la historia, steamcharts.com (chart-data.json). Sin historia también vale. Veredicto() es la regla.
//  Solo juegos de Steam: es el único que lo dice. Fila de los tuyos: Disco.BuscarJuegos (los que tienen steam://rungameid/).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class SteamCosas
    {
        public class J { public int Id; public string Nombre = "", Foto = ""; public DateTime? Jugado; }
        static List<J> mios; static int miosDe; public static List<J> PruebaMios;
        public static async Task<List<J>> Mios()
        {
            if (PruebaMios != null) return PruebaMios; if (mios != null && unchecked(App.Ahora - miosDe) < 600000) return mios; miosDe = App.Ahora; return mios = await Task.Run(() => Disco.BuscarJuegos().Where(j => !j.Programa).Select(j => (j, m: Regex.Match(j.Jugar ?? "", @"^steam://rungameid/(\d+)$"))).Where(x => x.m.Success && !Regex.IsMatch(x.j.Nombre, "Redistributable|Steamworks|Proton|Runtime|Wallpaper Engine|SteamVR", RegexOptions.IgnoreCase))
                .Select(x => new J { Id = int.Parse(x.m.Groups[1].Value), Nombre = x.j.Nombre, Foto = Cabecera(int.Parse(x.m.Groups[1].Value)), Jugado = x.j.Jugado }).GroupBy(x => x.Id).Select(g => g.First()).OrderByDescending(x => x.Jugado ?? DateTime.MinValue).ToList());
        }
        public static string Cabecera(int id) => "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/" + id + "/header.jpg";
        public static async Task<List<J>> Buscar(string q)
        {
            var m = Regex.Match(q, @"store\.steampowered\.com/app/(\d+)(?:/([^/?\s]+))?"); if (m.Success && m.Groups[2].Success) q = Uri.UnescapeDataString(m.Groups[2].Value).Replace('_', ' '); var d = D.Dic(await Web.Json("https://store.steampowered.com/api/storesearch/?l=spanish&cc=es&term=" + Uri.EscapeDataString(q.Trim())));
            var l = (D.Get(d, "items") as object[] ?? new object[0]).Select(D.Dic).Where(x => x != null && D.Int(D.Get(x, "id")) > 0).Select(x => new J { Id = D.Int(D.Get(x, "id")), Nombre = WebUtility.HtmlDecode(D.Str(D.Get(x, "name")) ?? ""), Foto = D.Str(D.Get(x, "tiny_image")) ?? "" }).ToList(); return m.Success && l.Any(x => x.Id.ToString() == m.Groups[1].Value) ? l.Where(x => x.Id.ToString() == m.Groups[1].Value).ToList() : l;
        }
        static async Task DeVarios<T>(IEnumerable<T> l, int aLaVez, Func<T, Task> que) { using (var s = new SemaphoreSlim(aLaVez)) await Task.WhenAll(l.Select(async x => { await s.WaitAsync(); try { await que(x); } finally { s.Release(); } })); }
        static readonly DateTime Epoca = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc); static readonly CultureInfo Es = new CultureInfo("es-ES");
        public static string Miles(int n) => n.ToString("#,0", Es);
        public static string Hace(DateTime d) { var t = DateTime.Now - d; return t.TotalHours < 1 ? "hace un rato" : t.TotalHours < 24 ? "hace " + (int)t.TotalHours + " h" : t.TotalDays < 2 ? "ayer" : t.TotalDays < 31 ? "hace " + (int)t.TotalDays + " días" : d.ToString(d.Year == DateTime.Now.Year ? "d 'de' MMMM" : "d 'de' MMMM 'de' yyyy", Es); }

        // ================= ¿qué ha cambiado? =================
        public class Nota { public string Gid = "", Titulo = "", Cuerpo = "", Url = ""; public int Tipo; public J Juego; public DateTime Dia; public bool Espanol; public bool Parche => Tipo >= 12 && Tipo <= 15; public string TituloEs, CuerpoEs; }
        public class Visto { public string Ultima = ""; }
        static List<Nota> notas; static Nota leyendo; static J delJuego; static bool soloParches = true, cargandoN, traduciendo, original; static DateTime antes = DateTime.MinValue; static string buscaN = ""; static List<J> halladosN;
        public static List<Nota> Leer(object json, J j)
        {
            var l = new List<Nota>(); foreach (var o in D.Get(D.Dic(json), "events") as object[] ?? new object[0])
            {
                var e = D.Dic(o); var a = D.Dic(D.Get(e, "announcement_body")); if (a == null) continue; long t = Convert.ToInt64(D.Get(a, "posttime") ?? 0L); int len = D.Int(D.Get(a, "language")); var c = Limpio(D.Str(D.Get(a, "body")) ?? "");
                l.Add(new Nota { Gid = D.Str(D.Get(a, "gid")) ?? "", Titulo = WebUtility.HtmlDecode(D.Str(D.Get(a, "headline")) ?? "").Trim(), Cuerpo = c, Tipo = D.Int(D.Get(e, "event_type")), Juego = j, Dia = Epoca.AddSeconds(t).ToLocalTime(), Espanol = len == 5 || len == 26 || Parece(c), Url = "https://store.steampowered.com/news/app/" + j.Id + "/view/" + D.Str(D.Get(e, "gid")) });
            } return l;
        }
        /// hay juegos que marcan «inglés» y escriben en español
        static bool Parece(string c) => c.Length > 80 && Regex.Matches(c, @"\b(el|la|los|las|que|una|para|con|del|se)\b", RegexOptions.IgnoreCase).Count > Regex.Matches(c, @"\b(the|and|of|to|is|for|with|we|you)\b", RegexOptions.IgnoreCase).Count * 2;
        /// el texto de Steam (BBCode) en párrafos: «# » delante = título, «• » = punto de una lista
        public static string Limpio(string t)
        {
            t = (t ?? "").Replace("\r", "").Replace(@"\[", "\u0001").Replace(@"\]", "\u0002"); t = Regex.Replace(t, @"\[(previewyoutube|img|video|carousel|dynamiclink|sticker)[^\]]*\].*?\[/\1\]|\[(img|dynamiclink|video)[^\]]*/?\]", "\n", RegexOptions.IgnoreCase | RegexOptions.Singleline); t = Regex.Replace(t, @"\{STEAM_CLAN_[A-Z_]+\}\S*", "");
            t = Regex.Replace(t, @"\[h[1-6][^\]]*\](.*?)\[/h[1-6]\]", m => "\n# " + Regex.Replace(m.Groups[1].Value, @"\s*\n\s*", " ") + "\n", RegexOptions.IgnoreCase | RegexOptions.Singleline); t = Regex.Replace(t, @"\[\*\]\s*(\[p[^\]]*\])?", "\n• ", RegexOptions.IgnoreCase); t = Regex.Replace(t, @"\[(p|/p|list|/list|olist|/olist|/\*|hr|/hr|table|/table|tr|/tr|quote[^\]]*|/quote|br)[^\]]*\]", "\n", RegexOptions.IgnoreCase); t = Regex.Replace(t, @"\[/?(td|th)[^\]]*\]", "  ", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"\[/?[a-z]+[0-9]?(=[^\]]*| [a-z]+=[^\]]*)?\]", "", RegexOptions.IgnoreCase); t = t.Replace("\u0001", "[").Replace("\u0002", "]"); t = WebUtility.HtmlDecode(Regex.Replace(t, "<[^>]{1,200}>", "")); return string.Join("\n", t.Split('\n').Select(x => Regex.Replace(x, @"[ \t\u00a0]+", " ").Trim()).Where(x => x != "" && x != "•" && x != "#" && !Regex.IsMatch(x, @"^[-_=•*\s]{3,}$")));
        }
        static async Task<List<Nota>> De(J j, int n) => Leer(await Web.Json("https://store.steampowered.com/events/ajaxgetpartnereventspageable/?clan_accountid=0&appid=" + j.Id + "&offset=0&count=" + n + "&l=spanish"), j);
        static int turnoN;
        static async Task Cargar()
        {
            int t = ++turnoN; cargandoN = true; notas = null; N.Construir(); var r = new List<Nota>(); int mal = 0; string porque = "";
            try { var js = delJuego != null ? new List<J> { delJuego } : (await Mios()).Take(30).ToList(); await DeVarios(js, 4, async j => { try { var l = await De(j, delJuego != null ? 20 : 5); lock (r) r.AddRange(l); } catch (Exception ex) { mal++; porque = Web.Explicar(ex); } }); if (t != turnoN) return; notas = r.OrderByDescending(x => x.Dia).ToList(); if (mal > 0) N.Di(mal == js.Count ? "No he podido mirar las novedades: " + porque : mal + (mal == 1 ? " juego no ha contestado." : " juegos no han contestado."), true); }
            finally { if (t == turnoN) { cargandoN = false; N.Construir(); } }
        }
        static readonly Dictionary<string, (string t, string c)> hechas = new Dictionary<string, (string, string)>();
        static async Task Traducir(Nota n)
        {
            if (n.Espanol || n.CuerpoEs != null || traduciendo) return; if (hechas.TryGetValue(n.Gid, out var y)) { n.TituloEs = y.t; n.CuerpoEs = y.c; N.Construir(); return; } if (!TraductorMotor.Lista("en")) return; traduciendo = true; N.Construir();
            try
            {
                var ls = n.Cuerpo.Split('\n'); var solo = ls.Select(x => Regex.Replace(x, "^(# |• )", "")).ToArray(); var r = new List<string>(); foreach (var tr in new[] { n.Titulo }.Concat(solo).Select((x, i) => (x, i)).GroupBy(x => x.i / 40)) r.AddRange(await TraductorMotor.Traducir("en", tr.Select(x => x.x).ToArray()));
                n.TituloEs = r[0]; n.CuerpoEs = string.Join("\n", ls.Select((x, i) => (x.StartsWith("# ") ? "# " : x.StartsWith("• ") ? "• " : "") + r[i + 1])); hechas[n.Gid] = (n.TituloEs, n.CuerpoEs);
            }
            catch (Exception ex) { App.Log("novedades traducir", ex); N.Di("No he podido traducirlo: " + Web.Explicar(ex), true); }
            finally { traduciendo = false; N.Construir(); }
        }
        public static readonly Vista N = new Vista("¿Qué ha cambiado?", 760, 620, ConstruirN) { Pie = () => cargandoN ? "Mirando las novedades de tus juegos…" : traduciendo ? "Traduciendo…" : TraductorMotor.Instalando != "" ? "Bajando el traductor… " + (int)(TraductorMotor.Pct) + " %" : "Las noticias que publica cada juego en Steam." };
        public static void Novedades() { if (antes == DateTime.MinValue) { var v = Almacen.Leer<Visto>("novedades.json"); if (!DateTime.TryParseExact(v.Ultima, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out antes)) antes = DateTime.Now.AddDays(-7); Almacen.Guardar("novedades.json", new Visto { Ultima = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }); } N.Mostrar(); if (notas == null && !cargandoN) N.Hacer(Cargar); }
        static void Abre(Nota n) { leyendo = n; original = false; N.Construir(); _ = Traducir(n); }
        static void ConstruirN()
        {
            int w = N.Ancho - 24; N.Sitio = leyendo != null ? leyendo.Gid : delJuego?.Id.ToString() ?? "todos";
            if (leyendo != null)
            {
                var n = leyendo; N.B("◀ VOLVER", 4, 4, 110, 30, () => { leyendo = null; N.Construir(); }, 8.5); N.B("VER EN STEAM", 122, 4, 130, 30, () => Vista.Abrir(n.Url), 8.5); bool tr = n.CuerpoEs != null && !original; if (n.CuerpoEs != null) N.B(original ? "EN ESPAÑOL" : "VER EL ORIGINAL", 260, 4, 160, 30, () => { original = !original; N.Construir(); }, 8.5);
                int y = 46; if (!n.Espanol && !TraductorMotor.Lista("en")) { N.T("Está en inglés. Puedo traducirlo aquí, en tu PC.", 6, y + 6, 330, 20, 9.5, Vista.Ambar); N.B("BAJAR EL TRADUCTOR (" + TraductorMotor.Mb("en") + " MB)", 344, y, 270, 30, () => N.Hacer(async () => { if (await TraductorMotor.Instalar("en")) await Traducir(n); else N.Di("No he podido bajarlo. " + TraductorMotor.UltimoError, true); }), 8.5, true, TraductorMotor.Instalando != ""); y += 42; }
                N.T(n.Juego.Nombre + "  ·  " + Hace(n.Dia) + (tr ? "  ·  traducido por c00lgui" : traduciendo ? "  ·  traduciendo…" : ""), 6, y, w, 18, 9, Vista.Gris); y += 20; y = N.Parrafo(tr ? n.TituloEs : n.Titulo, 6, y, w, 14, Color.White, true, 10); int c = 0;
                foreach (var l in (tr ? n.CuerpoEs : n.Cuerpo).Split('\n')) { if (++c > 260) { N.B("SIGUE EN STEAM", 6, y + 6, 160, 30, () => Vista.Abrir(n.Url)); break; } if (l.StartsWith("# ")) { y += 6; y = N.Parrafo(l.Substring(2), 6, y, w, 11, Vista.Acento, true, 3); } else if (l.StartsWith("• ")) { N.T("•", 12, y, 14, 18, 10, Vista.Acento, true); y = N.Parrafo(l.Substring(2), 26, y, w - 20, 10, Vista.Blanco, false, 2); } else y = N.Parrafo(l, 6, y, w, 10, Vista.Blanco); }
                if (n.Cuerpo == "") N.T("Esta noticia solo tiene fotos o vídeo: mírala en Steam.", 6, y, w, 20, 10, Vista.Gris); return;
            }
            N.Fila(new[] { ("p", "SOLO PARCHES"), ("t", "TODO") }, soloParches ? "p" : "t", 4, 4, 128, v => soloParches = v == "p"); N.Caja("busca", buscaN, "Otro juego de Steam", 290, 4, 270, 60, t => buscaN = t, _ => BuscaN()); N.B("BUSCAR", 568, 4, 90, 30, BuscaN, 8.5); int yy = 48;
            if (halladosN != null) { N.B("◀ MIS JUEGOS", 4, yy, 130, 28, () => { halladosN = null; delJuego = null; buscaN = ""; N.Hacer(Cargar); }, 8.5); yy += 38; if (delJuego == null) { if (halladosN.Count == 0) N.T("No hay ninguno que se llame así.", 6, yy, 500, 20, 10, Vista.Blanco); foreach (var j in halladosN) { var q = j; void Va() { delJuego = q; N.Hacer(Cargar); } N.Foto(j.Foto, j.Nombre, 4, yy, 104, 39, Va); N.T(j.Nombre, 118, yy + 9, 420, 22, 11, Color.White, true); N.B("VER", 568, yy + 4, 90, 30, Va); yy += 48; } return; } N.T(delJuego.Nombre, 146, yy - 33, 500, 22, 11.5, Color.White, true); }
            if (notas == null) { N.T(cargandoN ? "Mirando tus juegos…" : "", 6, yy, 500, 22, 10.5, Vista.Gris); return; } var l2 = notas.Where(x => !soloParches || x.Parche).Take(60).ToList();
            if (l2.Count == 0) { N.T(notas.Count > 0 ? "No hay parches nuevos. En TODO están las demás noticias." : delJuego != null ? "Este juego no ha publicado nada en Steam." : "No veo juegos de Steam en este PC. Busca uno arriba.", 6, yy, 600, 40, 10.5, Vista.Blanco); return; }
            foreach (var n in l2)
            {
                var q = n; N.Foto(n.Juego.Foto, n.Juego.Nombre, 4, yy + 2, 118, 44, () => Abre(q)); bool nu = n.Dia > antes && delJuego == null; N.T((nu ? "NUEVO  ·  " : "") + n.Juego.Nombre + "  ·  " + Hace(n.Dia), 132, yy, 420, 18, 9, nu ? Vista.Verde : Vista.Gris, nu); N.T(n.TituloEs ?? n.Titulo, 132, yy + 18, 440, 34, 10.5, Color.White, true); N.B("LEER", 590, yy + 8, 90, 30, () => Abre(q), 8.5, nu); yy += 58;
            }
        }
        static void BuscaN() { if (buscaN.Trim() == "") return; delJuego = null; N.Hacer(async () => { halladosN = await Buscar(buscaN); N.Construir(); }); }

        // ================= ¿está muerto? =================
        public class Vida { public int Ahora = -1, Pico24 = -1, Mes = -1, MesAntes = -1, AnoAntes = -1, Record = -1; public DateTime RecordDia; public List<(DateTime t, int n)> Puntos = new List<(DateTime, int)>(); }
        static readonly Dictionary<int, Vida> vidas = new Dictionary<int, Vida>(); static J este; static List<J> hallados, lista; static string busca = ""; static bool cargando;
        public static async Task<int> Ahora(int id) { try { var r = D.Dic(D.Get(D.Dic(await Web.Json("https://api.steampowered.com/ISteamUserStats/GetNumberOfCurrentPlayers/v1/?appid=" + id)), "response")); return D.Int(D.Get(r, "result")) == 1 ? D.Int(D.Get(r, "player_count")) : -1; } catch (Web.Error e) when (e.Codigo == 404) { return -1; } }
        public static Vida Historia(object json, int ahora)
        {
            var v = new Vida { Ahora = ahora }; foreach (var o in json as object[] ?? new object[0]) if (o is object[] p && p.Length >= 2 && p[0] != null && p[1] != null) v.Puntos.Add((Epoca.AddMilliseconds(Convert.ToDouble(p[0])).ToLocalTime(), Convert.ToInt32(p[1]))); v.Puntos = v.Puntos.OrderBy(x => x.t).ToList(); if (v.Puntos.Count == 0) return v;
            var fin = v.Puntos.Last().t; int Max(DateTime a, DateTime b) { var l = v.Puntos.Where(x => x.t > a && x.t <= b).ToList(); return l.Count == 0 ? -1 : l.Max(x => x.n); }   // la historia vieja trae un punto por día o por mes (el máximo): se comparan máximos
            v.Pico24 = Math.Max(ahora, Max(fin.AddDays(-1), fin)); v.Mes = Max(fin.AddDays(-30), fin); v.MesAntes = Max(fin.AddDays(-60), fin.AddDays(-30)); v.AnoAntes = v.Puntos[0].t < fin.AddDays(-395) ? Max(fin.AddDays(-395), fin.AddDays(-365)) : -1; var r = v.Puntos.OrderByDescending(x => x.n).First(); v.Record = Math.Max(r.n, ahora); v.RecordDia = r.t; return v;
        }
        public static (string t, string que, Color c) Veredicto(Vida v)
        {
            int n = Math.Max(v.Ahora, v.Pico24); if (v.Ahora < 0) return ("NO SE SABE", "Steam no dice cuánta gente juega a este.", Vista.Gris);
            var (t, q, c) = n >= 20000 ? ("LLENÍSIMO", "Encuentras partida a cualquier hora.", Vista.Verde) : n >= 2000 ? ("VIVO", "Hay gente de sobra para jugar.", Vista.Verde) : n >= 300 ? ("TRANQUILO", "Hay gente, pero quizá esperes en las horas raras.", Vista.Ambar) : n >= 40 ? ("CASI VACÍO", "Mejor ir con amigos: solos cuesta encontrar partida.", Vista.Ambar) : ("MUERTO", "No juega casi nadie. Solo si vas con amigos o juegas solo.", Vista.Rojo);
            if (v.Mes > 0 && v.MesAntes > 0) { double k = (double)v.Mes / v.MesAntes; if (k >= 1.25) q += " Y está subiendo."; else if (k <= 0.7) q += " Y está bajando."; } return (t, q, c);
        }
        static string Compara(int a, int b) { if (a < 0 || b <= 0) return "—"; int p = (int)Math.Round(100.0 * a / b - 100); return p == 0 ? "igual" : (p > 0 ? "+" : "−") + Math.Abs(p) + " %"; }
        public static readonly Vista M = new Vista("¿Está muerto este juego?", 720, 580, ConstruirM) { Pie = () => cargando ? "Contando gente…" : "Datos de Steam y de steamcharts.com. Solo cuenta a la gente de Steam." };
        public static void Gente() { M.Mostrar(); if (lista == null && !cargando) M.Hacer(CargarM); }
        static async Task CargarM() { cargando = true; M.Construir(); try { lista = (await Mios()).Take(24).ToList(); M.Construir(); string porque = ""; await DeVarios(lista, 6, async j => { try { int n = await Ahora(j.Id); lock (vidas) if (!vidas.ContainsKey(j.Id)) vidas[j.Id] = new Vida { Ahora = n }; } catch (Exception ex) { porque = Web.Explicar(ex); } }); if (porque != "") M.Di("No he podido mirarlos todos: " + porque, true); } finally { cargando = false; M.Construir(); } }
        static void Mira(J j) => M.Hacer(async () =>
        {
            este = j; cargando = true; M.Construir(); try { int n = await Ahora(j.Id); var v = new Vida { Ahora = n }; try { var js = await Web.Json("https://steamcharts.com/app/" + j.Id + "/chart-data.json"); v = await Task.Run(() => Historia(js, n)); } catch (Exception ex) { _ = ex; } lock (vidas) vidas[j.Id] = v; } finally { cargando = false; M.Construir(); }
        });
        static void BuscaM() { if (busca.Trim() == "") return; este = null; M.Hacer(async () => { hallados = await Buscar(busca); M.Construir(); await DeVarios(hallados, 5, async j => { try { int n = await Ahora(j.Id); lock (vidas) if (!vidas.ContainsKey(j.Id)) vidas[j.Id] = new Vida { Ahora = n }; } catch { } }); if (este == null) M.Construir(); }); }
        static void ConstruirM()
        {
            int w = M.Ancho - 24; M.Sitio = este?.Id.ToString() ?? "lista" + (hallados != null);
            if (este != null)
            {
                var j = este; M.B("◀ VOLVER", 4, 4, 110, 30, () => { este = null; M.Construir(); }, 8.5); M.B("VER EN STEAM", 122, 4, 130, 30, () => Vista.Abrir("https://store.steampowered.com/app/" + j.Id), 8.5); M.Foto(j.Foto, j.Nombre, 6, 46, 184, 69); M.T(j.Nombre, 204, 48, 460, 26, 14, Color.White, true); if (cargando || !vidas.TryGetValue(j.Id, out var v)) { M.T("Contando gente…", 204, 80, 400, 22, 10.5, Vista.Gris); return; }
                var (t, q, c) = Veredicto(v); M.T(t, 204, 74, 460, 40, 22, c, true); M.T(q, 6, 126, w, 22, 11, Vista.Blanco); int x = 6; void Dato(string n, string val, Color co) { M.T(n, x, 160, 160, 16, 8.5, Vista.Gris, true); M.T(val, x, 176, 160, 28, 15, co, true); x += 166; }
                Dato("JUGANDO AHORA", v.Ahora < 0 ? "—" : Miles(v.Ahora), Color.White); Dato("LO MÁS EN 24 H", v.Pico24 < 0 ? "—" : Miles(v.Pico24), Color.White); Dato("QUE EL MES PASADO", Compara(v.Mes, v.MesAntes), v.Mes >= v.MesAntes ? Vista.Verde : Vista.Rojo); Dato("QUE HACE UN AÑO", Compara(v.Mes, v.AnoAntes), v.Mes >= v.AnoAntes ? Vista.Verde : Vista.Rojo);
                if (v.Puntos.Count > 3) { M.Pinta(4, 218, w, 210, g => Grafica(g, v, w, 210)); M.T("Récord: " + Miles(v.Record) + " a la vez, " + v.RecordDia.ToString("MMMM 'de' yyyy", Es), 6, 434, w, 20, 9.5, Vista.Gris); } else M.T("De este no hay historia, solo lo de ahora.", 6, 224, w, 20, 9.5, Vista.Gris); return;
            }
            M.Caja("busca", busca, "¿Qué juego? (o pega su enlace de Steam)", 4, 4, 440, 120, t => busca = t, _ => BuscaM()); M.B("MIRAR", 452, 4, 110, 30, BuscaM, 9, true); int y = 48; if (hallados != null) { M.B("◀ MIS JUEGOS", 4, y, 130, 28, () => { hallados = null; busca = ""; M.Construir(); if (lista == null) M.Hacer(CargarM); }, 8.5); y += 38; } else { M.T("TUS JUEGOS DE STEAM, AHORA MISMO", 6, y, 500, 20, 10, Color.White, true); y += 28; }
            var l = hallados ?? lista; if (l == null) { M.T("Mirando tus juegos…", 6, y, 400, 20, 10, Vista.Gris); return; } if (l.Count == 0) { M.T(hallados != null ? "No hay ninguno que se llame así en Steam." : "No veo juegos de Steam en este PC. Busca uno arriba.", 6, y, 600, 20, 10.5, Vista.Blanco); return; }
            foreach (var j in hallados != null ? l : l.OrderByDescending(x => vidas.TryGetValue(x.Id, out var v) ? v.Ahora : -1).ToList()) { var q = j; M.Foto(j.Foto, j.Nombre, 4, y, 104, 39, () => Mira(q)); M.T(j.Nombre, 118, y + 1, 300, 20, 10.5, Color.White, true); if (vidas.TryGetValue(j.Id, out var v)) { var (t, _, c) = Veredicto(v); M.T(t, 118, y + 20, 200, 18, 9, c, true); M.T(v.Ahora < 0 ? "—" : Miles(v.Ahora), 424, y + 9, 120, 22, 12, Color.White, true); } M.B("VER MÁS", 558, y + 4, 100, 30, () => Mira(q), 8.5); y += 48; }
        }
        static void Grafica(Graphics g, Vida v, int w, int h)
        {
            float x0 = 52, y0 = 8, aw = w - x0 - 10, ah = h - 34; var a = v.Puntos[0].t; double tot = Math.Max(1, (v.Puntos.Last().t - a).TotalDays); int max = Math.Max(10, v.Puntos.Max(p => p.n)); double paso = Math.Pow(10, Math.Floor(Math.Log10(max))); if (max / paso < 2) paso /= 5; else if (max / paso < 5) paso /= 2;
            using (var fu = G.FntP("Arial", 8)) using (var gr = new SolidBrush(Vista.Gris)) using (var li = new Pen(Color.FromArgb(40, 255, 255, 255), 1)) using (var pen = new Pen(Vista.Acento, 2) { LineJoin = LineJoin.Round }) using (var rel = new SolidBrush(Color.FromArgb(45, Vista.Acento))) using (var der = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center }) using (var ce = new StringFormat { Alignment = StringAlignment.Center })
            {
                for (double n = 0; n <= max; n += paso) { float y = y0 + ah - (float)(ah * n / max); g.DrawLine(li, x0, y, x0 + aw, y); g.DrawString(n >= 1000000 ? (n / 1000000).ToString("0.#", Es) + " M" : n >= 1000 ? (n / 1000).ToString("0.#", Es) + " mil" : n.ToString("0"), fu, gr, new RectangleF(0, y - 8, x0 - 5, 16), der); }
                // un punto por píxel, con el máximo: si no, la parte nueva (cada hora) sería un borrón
                var ps = v.Puntos.GroupBy(p => (int)(aw * (p.t - a).TotalDays / tot / 1.5)).OrderBy(q => q.Key).Select(q => new PointF(x0 + q.Key * 1.5f, y0 + ah - ah * q.Max(p => p.n) / max)).ToArray(); if (ps.Length < 2) return; g.FillPolygon(rel, new[] { new PointF(ps[0].X, y0 + ah) }.Concat(ps).Concat(new[] { new PointF(ps.Last().X, y0 + ah) }).ToArray()); g.DrawLines(pen, ps);
                int anos = v.Puntos.Last().t.Year - a.Year, cada = Math.Max(1, (int)Math.Ceiling(anos / 8.0)); if (anos >= 2) for (int q = a.Year + 1; q <= v.Puntos.Last().t.Year; q += cada) g.DrawString(q.ToString(), fu, gr, x0 + (float)(aw * (new DateTime(q, 1, 1) - a).TotalDays / tot), y0 + ah + 6, ce); else for (int q = 0; q <= 4; q++) g.DrawString(a.AddDays(tot * q / 4).ToString("MMM yy", Es), fu, gr, Math.Min(x0 + aw * q / 4, x0 + aw - 14), y0 + ah + 6, ce);
            }
        }
        public static void CerrarTodo() { N.Cerrar(); M.Cerrar(); }
    }
}
