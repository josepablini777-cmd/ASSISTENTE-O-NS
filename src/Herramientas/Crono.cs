// =====================================================================
//  CRONÓMETRO DE SPEEDRUN (27/12/2026; el usuario lo pidió «profesional ajustable»). Botón c00lgui:crono, voz «abre el cronómetro».
//  Una Run = juego + categoría + sus trozos (splits). De cada trozo se guarda el tiempo de tu mejor partida (PB, acumulado) y tu mejor vez en ese trozo (Oro, suelto). Datos: crono.json.
//  La cartela (Capa) va encima del juego y los clics la atraviesan. Las teclas (Ajustes > Teclas, cro*) solo se cogen con la cartela puesta: si no, el teclado numérico es de quien lo use.
//  Récord del mundo: speedrun.com (sin clave). Se puede traer y llevar un .lss de LiveSplit. Colores como LiveSplit: verde = por delante, rojo = por detrás, dorado = tu mejor trozo; el tono apagado = vas por delante pero perdiendo (o al revés).
//  Al acabar se guarda al momento; DESHACER lo devuelve como estaba (antes = copia).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace Exe
{
    public static class Crono
    {
        public class Trozo { public string Nombre = ""; public long PB, Oro; }
        public class Run { public string Id = "", Juego = "", Cat = "", Foto = "", MundoDe = "", Web = "", Mirado = ""; public List<Trozo> T = new List<Trozo>(); public int Intentos, Hechos; public long Retraso, Mundo; public List<string> Hist = new List<string>(); public long PB => T.Count == 0 ? 0 : T[T.Count - 1].PB; }
        public class Datos { public List<Run> L = new List<Run>(); public string Cual = "", Contra = "pb", Tam = "2"; public int Ver = 8, Dec = 2; public double X = -1, Y = -1; public string Pantalla = ""; public bool VerMundo = true, VerSuma = true, VerTrozo = true, Fondo = true; }
        static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("crono.json"); static void Guarda() => Almacen.Guardar("crono.json", D_);
        public static Run R => D_.L.FirstOrDefault(x => x.Id == D_.Cual) ?? D_.L.FirstOrDefault();

        // ================= el reloj =================
        static readonly Stopwatch sw = new Stopwatch(); public static Func<long> PruebaMs; static long base_; static long pasado => PruebaMs != null ? PruebaMs() : sw.ElapsedMilliseconds;
        public static int Va { get; private set; } = -1; public static bool Pausado { get; private set; } public static bool Corre => Va >= 0 && !Acabada; public static bool Acabada => R != null && Va >= R.T.Count && Va > 0; static long[] t = new long[0]; static long parado; static string antes; static Run vieja; public static bool Record; public static string Oros = "";
        public static long Ahora => Va < 0 ? -(R?.Retraso ?? 0) : Acabada ? t[t.Length - 1] : Pausado ? parado : pasado - base_ - R.Retraso;
        /// la tecla principal: empieza, y luego pasa al trozo siguiente
        public static void Pulsa()
        {
            var r = R; if (r == null) return; if (r.T.Count == 0) r.T.Add(new Trozo { Nombre = "Final" }); if (Acabada) { Reiniciar(); return; } if (Pausado) { Pausa(); return; }
            if (Va < 0) { t = new long[r.T.Count]; Va = 0; Record = false; Oros = ""; base_ = PruebaMs != null ? PruebaMs() : 0; sw.Restart(); antes = null; r.Intentos++; Guarda(); Refresca(); return; }
            long a = Ahora; if (a <= 0) return; if (Va == r.T.Count - 1) { t[Va] = a; Va++; Acabar(true); } else { t[Va] = a; if (EsOro(Va)) Oros += Va + ","; Va++; } Refresca();
        }
        /// el trozo i de esta partida ¿es tu mejor? (con el de antes apuntado)
        public static long Dura(int i) => i < 0 || i >= t.Length || t[i] <= 0 || i > 0 && t[i - 1] <= 0 ? 0 : t[i] - (i > 0 ? t[i - 1] : 0);
        static bool EsOro(int i) { long d = Dura(i), o = R.T[i].Oro; return d > 0 && o > 0 && d < o; }
        public static void Salta() { if (!Corre || Va >= R.T.Count - 1) return; t[Va] = -1; Va++; Refresca(); }
        public static void Deshaz()
        {
            if (Va <= 0) return; if (Acabada) { var d = antes == null ? null : Web.Js.Deserialize<Run>(antes); if (d != null) { d.Intentos = R.Intentos; int i = D_.L.IndexOf(R); D_.L[i] = d; Guarda(); } Record = false; } Va--; t[Va] = 0; Oros = string.Join("", Oros.Split(',').Where(x => x != "" && int.Parse(x) < Va).Select(x => x + ",")); Refresca();
        }
        public static void Pausa() { if (!Corre) return; if (Pausado) { Pausado = false; base_ = pasado - parado - R.Retraso; } else { parado = Ahora; Pausado = true; } Refresca(); }
        public static void Reiniciar() { if (Va < 0) return; if (!Acabada) Acabar(false); Va = -1; Pausado = false; sw.Reset(); Oros = ""; Record = false; t = new long[0]; Refresca(); if (V.SeVe) V.Construir(); }
        static void Acabar(bool entera)
        {
            var r = R; antes = Web.Js.Serialize(r); vieja = Web.Js.Deserialize<Run>(antes); for (int i = 0; i < r.T.Count; i++) { long d = Dura(i); if (d > 0 && (r.T[i].Oro == 0 || d < r.T[i].Oro)) { if (r.T[i].Oro > 0 && i == r.T.Count - 1) Oros += i + ","; r.T[i].Oro = d; } }
            if (entera) { long f = t[t.Length - 1]; r.Hechos++; r.Hist.Add(DateTime.Now.ToString("yyyy-MM-dd") + "|" + f); if (r.Hist.Count > 200) r.Hist.RemoveAt(0); if (r.PB == 0 || f < r.PB) { Record = r.PB > 0; for (int i = 0; i < r.T.Count; i++) r.T[i].PB = Math.Max(0, t[i]); } } Guarda(); if (entera && V.SeVe) V.Construir();
        }
        // ---- comparar ----
        /// a cuánto había que llegar al acabar el trozo i (0 = no se sabe)
        public static long Meta(int i) { var r = Acabada && vieja != null && vieja.PB > 0 && vieja.T.Count == R.T.Count ? vieja : R; if (r == null || i < 0 || i >= r.T.Count) return 0; if (D_.Contra == "oro") { long s = 0; for (int k = 0; k <= i; k++) { if (r.T[k].Oro == 0) return 0; s += r.T[k].Oro; } return s; } return r.T[i].PB; }
        public static long Suma() { var r = R; return r == null || r.T.Count == 0 || r.T.Any(x => x.Oro == 0) ? 0 : r.T.Sum(x => x.Oro); }
        /// lo mejor que aún puedes hacer: lo que llevas y, de ahí en adelante, tus mejores trozos
        public static long Posible() { var r = R; if (r == null || Va < 0) return Suma(); if (Acabada) return Ahora; long u = 0; for (int i = Va - 1; i >= 0; i--) if (t[i] > 0) { u = t[i]; break; } if (r.T.Skip(Va).Any(x => x.Oro == 0)) return 0; return Math.Max(u + r.T[Va].Oro, Ahora) + r.T.Skip(Va + 1).Sum(x => x.Oro); }
        static readonly Color Verde = Color.FromArgb(60, 220, 100), VerdeS = Color.FromArgb(130, 190, 140), Rojo = Color.FromArgb(255, 80, 75), RojoS = Color.FromArgb(215, 140, 135), Oro = Color.FromArgb(255, 205, 60);
        static Color Tono(int i, long dif) { long an = 0; for (int k = i - 1; k >= 0; k--) if (t[k] > 0 && Meta(k) > 0) { an = t[k] - Meta(k); break; } return dif <= 0 ? dif <= an ? Verde : VerdeS : dif >= an ? Rojo : RojoS; }
        public static string F(long ms, int dec = 2, bool signo = false) { bool n = ms < 0; long a = Math.Abs(ms); var s = a >= 3600000 ? (a / 3600000) + ":" + (a / 60000 % 60).ToString("00") + ":" + (a / 1000 % 60).ToString("00") : a >= 60000 || !signo ? (a / 60000) + ":" + (a / 1000 % 60).ToString("00") : (a / 1000).ToString(); if (dec > 0) s += "." + (a % 1000).ToString("000").Substring(0, dec); return (n ? "−" : signo ? "+" : "") + s; }
        /// «1:23:45.67», «5:03», «42.1» → milisegundos (-1 = no se entiende)
        public static long Lee(string s) { s = (s ?? "").Trim().Replace(',', '.'); if (s == "") return 0; double r = 0; var p = s.Split(':'); if (p.Length > 3) return -1; foreach (var x in p) { if (!double.TryParse(x, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) || d < 0) return -1; r = r * 60 + d; } return r > 360000 ? -1 : (long)Math.Round(r * 1000); }

        // ================= la cartela =================
        static Capa capa; static Timer reloj; static Point? coge; static Point inicio; public static bool Viendo => capa != null; public static bool Moviendo { get; private set; } public static Bitmap Prueba => capa?.Ultima; const int W = 280;
        public static void Ver(bool si)
        {
            if (si == Viendo) return; if (si) { capa = new Capa("Cronómetro"); capa.MouseDown += (s, e) => { coge = Cursor.Position; inicio = capa.Donde; }; capa.MouseMove += (s, e) => { if (coge is Point p) { sitio = new Point(inicio.X + Cursor.Position.X - p.X, inicio.Y + Cursor.Position.Y - p.Y); Pinta(); } }; capa.MouseUp += (s, e) => { if (coge == null) return; coge = null; var a = Screen.FromPoint(capa.Donde).Bounds; D_.Pantalla = Pantallas.Dejada(capa.Donde); D_.X = (sitio.X - a.X) / (double)a.Width; D_.Y = (sitio.Y - a.Y) / (double)a.Height; Guarda(); }; capa.DoubleClick += (s, e) => { Mover(false); if (V.SeVe) V.Construir(); }; reloj = new Timer { Interval = 33 }; reloj.Tick += (s, e) => { try { if (Corre && !Pausado) Pinta(); else if (unchecked(App.Ahora - encima) > 2000) { encima = App.Ahora; capa?.Encima(); } } catch (Exception ex) { App.Log("crono", ex); } }; reloj.Start(); Pinta(); } else { Reiniciar(); reloj?.Dispose(); reloj = null; capa.Dispose(); capa = null; Moviendo = false; } Teclas.Poner();
        }
        static int encima; static Point sitio; public static void Mover(bool si) { Moviendo = si; if (capa != null) { capa.Clics = si; Pinta(); } } static void Refresca() { if (capa != null) Pinta(); }
        static float Escala => (D_.Tam == "1" ? 0.85f : D_.Tam == "3" ? 1.35f : D_.Tam == "4" ? 1.8f : 1.05f) * App.K;
        static int Alto() { var r = R; if (r == null) return 60; int n = r.T.Count > 1 ? Math.Min(r.T.Count, D_.Ver) : 0; return 46 + n * 22 + 46 + (D_.VerTrozo && r.T.Count > 1 ? 18 : 0) + (D_.VerSuma && r.T.Count > 1 ? 18 : 0) + (D_.VerMundo && r.Mundo > 0 ? 18 : 0) + 6; }
        static void Pinta()
        {
            if (coge == null) { var a = Pantallas.DelJuego(D_.X < 0 ? "" : D_.Pantalla); int w0 = (int)(W * Escala); sitio = D_.X < 0 ? new Point(a.Right - w0 - 16, a.Top + 16) : new Point(a.X + (int)(D_.X * a.Width), a.Y + (int)(D_.Y * a.Height)); sitio.X = Math.Max(a.X, Math.Min(sitio.X, a.Right - w0)); sitio.Y = Math.Max(a.Y, Math.Min(sitio.Y, a.Bottom - 60)); }
            float k = Escala; capa.Pinta(sitio.X, sitio.Y, (int)(W * k), (int)(Alto() * k), g => { g.ScaleTransform(k, k); Dibujar(g); });
        }
        static readonly StringFormat Der = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap }, Izq = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public static void Dibujar(Graphics g)
        {
            var r = R; int h = Alto(), y = 6; if (r == null) return; bool negro = D_.Fondo || Moviendo; if (negro) using (var c = Capa.Redondo(new RectangleF(1, 1, W - 2, h - 2), 8)) using (var b = new SolidBrush(Color.FromArgb(225, 14, 15, 19))) using (var p = new Pen(Moviendo ? Color.White : Color.FromArgb(70, 255, 255, 255), Moviendo ? 2 : 1)) { g.FillPath(b, c); g.DrawPath(p, c); }
            using (var f1 = new Font("Arial", 15, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Arial", 12, GraphicsUnit.Pixel)) using (var f3 = new Font("Arial", 13, FontStyle.Bold, GraphicsUnit.Pixel)) using (var fN = new Font("Arial", 13, GraphicsUnit.Pixel)) using (var gris = new SolidBrush(Color.FromArgb(185, 188, 196)))
            {
                void E(string s, Font f, Color c, float x, float yy, float w, StringFormat sf) { var re = new RectangleF(x, yy, w, 40); if (!negro) using (var so = new SolidBrush(Color.FromArgb(190, 0, 0, 0))) foreach (var (dx, dy) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) }) g.DrawString(s, f, so, new RectangleF(x + dx, yy + dy, w, 40), sf); using (var b = new SolidBrush(c)) g.DrawString(s, f, b, re, sf); }
                E(r.Juego, f1, Color.White, 6, y, W - 12, Izq); E(r.Cat, f2, gris.Color, 6, y + 19, W - 90, Izq); E(r.Hechos + "/" + r.Intentos, f2, gris.Color, W - 90, y + 19, 84, Der); y += 40; int n = r.T.Count > 1 ? Math.Min(r.T.Count, D_.Ver) : 0;
                if (n > 0)
                {
                    // se ven los de alrededor del que toca, y siempre el último
                    int ini = Math.Max(0, Math.Min((Va < 0 ? 0 : Va) - n / 2, r.T.Count - n)); for (int q = 0; q < n; q++)
                    {
                        int i = q == n - 1 ? r.T.Count - 1 : ini + q; var tr = r.T[i]; bool toca = i == Va; if (toca) using (var b = new LinearGradientBrush(new Rectangle(0, y - 1, W, 22), Color.FromArgb(230, Tema.TC(200)), Color.FromArgb(40, Tema.TC(200)), 0f)) using (var gp = Capa.Redondo(new RectangleF(3, y, W - 6, 21), 4)) g.FillPath(b, gp);
                        long m = Meta(i); E(tr.Nombre, toca ? f3 : fN, Color.White, 6, y + 2, 118, Izq); if (i < t.Length && t[i] > 0) { bool oro = Oros.Contains(i + ",") && ("," + Oros).Contains("," + i + ","); if (m > 0) { long d = t[i] - m; E(F(d, 1, true), f3, oro ? Oro : Tono(i, d), 118, y + 2, 76, Der); } else if (oro) E("★", f3, Oro, 118, y + 2, 76, Der); E(F(t[i], 1), fN, Color.White, W - 86, y + 2, 82, Der); }
                        else { if (toca && m > 0) { long d = Ahora - m, l = LlevoTrozo(); if (d > 0 || tr.Oro > 0 && l > tr.Oro) E(F(d, 1, true), f3, Tono(i, d), 118, y + 2, 76, Der); } E(i < t.Length && t[i] < 0 ? "—" : m > 0 ? F(m, 1) : "", fN, gris.Color, W - 86, y + 2, 82, Der); } y += 22;
                    }
                }
                long a = Ahora; var col = Va < 0 ? Color.White : Pausado ? Color.FromArgb(170, 170, 175) : Record ? Oro : Color.White; if (Va >= 0 && !Pausado && !Record) { int i = Math.Min(Va, r.T.Count - 1); long m = Meta(i); if (m > 0) col = a > m ? Rojo : Ultima() is long u && u > 0 ? RojoS : Verde; else if (Acabada) col = Verde; }
                using (var fg = new Font("Consolas", 34, FontStyle.Bold, GraphicsUnit.Pixel)) E(F(a, D_.Dec), fg, col, 0, y + 1, W - 4, Der); if (Pausado) E("EN PAUSA", f3, Color.FromArgb(255, 205, 60), 6, y + 14, 90, Izq); else if (Record) E("¡RÉCORD!", f3, Oro, 6, y + 14, 90, Izq); y += 46;
                void Dato(string q, string v, Color c) { E(q, f2, gris.Color, 6, y, W - 100, Izq); E(v, f3, c, W - 110, y - 1, 104, Der); y += 18; } if (D_.VerTrozo && r.T.Count > 1) { int i = Math.Max(0, Math.Min(Va, r.T.Count - 1)); Dato("Este trozo" + (r.T[i].Oro > 0 ? " (tu mejor: " + F(r.T[i].Oro, 1) + ")" : ""), Va < 0 || Acabada ? "—" : F(LlevoTrozo(), 1), Color.White); }
                if (D_.VerSuma && r.T.Count > 1) { long p = Posible(); Dato("Lo mejor posible", p > 0 ? F(p, 1) : "—", Color.White); } if (D_.VerMundo && r.Mundo > 0) Dato("Récord del mundo" + (r.MundoDe != "" ? " · " + r.MundoDe : ""), F(r.Mundo, r.Mundo % 1000 == 0 ? 0 : 2), Color.White);
            }
        }
        static long LlevoTrozo() => Va <= 0 ? Ahora : t[Va - 1] > 0 ? Ahora - t[Va - 1] : 0; static long? Ultima() { for (int k = Va - 1; k >= 0; k--) if (k < t.Length && t[k] > 0 && Meta(k) > 0) return t[k] - Meta(k); return null; }

        // ================= speedrun.com y LiveSplit =================
        const string Api = "https://www.speedrun.com/api/v1/"; public class Juego { public string Id = "", Nombre = "", Foto = ""; public int Ano; } public class Cate { public string Id = "", Nombre = "", Web = ""; public Dictionary<string, string> Vars = new Dictionary<string, string>(); }
        public static async Task<List<Juego>> Buscar(string q) => D.Arr(D.Get(D.Dic(await Web.Json(Api + "games?max=12&name=" + Uri.EscapeDataString(q))), "data")).Select(D.Dic).Where(x => x != null).Select(x => new Juego { Id = D.Str(D.Get(x, "id")) ?? "", Nombre = D.Str(D.Get(D.Dic(D.Get(x, "names")), "international")) ?? "", Ano = D.Int(D.Get(x, "released")), Foto = D.Str(D.Get(D.Dic(D.Get(D.Dic(D.Get(x, "assets")), "cover-small")), "uri")) ?? "" }).ToList();
        /// las categorías; si una se divide en otras (versión, dificultad…), una por cada
        public static async Task<List<Cate>> Categorias(string juego)
        {
            var l = new List<Cate>(); foreach (var c in D.Arr(D.Get(D.Dic(await Web.Json(Api + "games/" + juego + "/categories?embed=variables")), "data")).Select(D.Dic).Where(x => x != null && D.Str(D.Get(x, "type")) == "per-game"))
            {
                var b = new Cate { Id = D.Str(D.Get(c, "id")), Nombre = D.Str(D.Get(c, "name")), Web = D.Str(D.Get(c, "weblink")) ?? "" }; var su = D.Arr(D.Get(D.Dic(D.Get(c, "variables")), "data")).Select(D.Dic).Where(x => x != null && D.Bool(D.Get(x, "is-subcategory"))).Take(2).ToList(); var hay = new List<Cate> { b };
                foreach (var v in su) { var vs = D.Dic(D.Get(D.Dic(D.Get(v, "values")), "values")); if (vs == null) continue; hay = hay.SelectMany(h => vs.Take(12).Select(z => { var n = new Cate { Id = h.Id, Web = h.Web, Nombre = h.Nombre + " · " + D.Str(D.Get(D.Dic(z.Value), "label")), Vars = new Dictionary<string, string>(h.Vars) }; n.Vars[D.Str(D.Get(v, "id"))] = z.Key; return n; })).ToList(); } l.AddRange(hay.Take(24));
            }
            return l;
        }
        public static async Task<(long ms, string quien, string web)> Mejor(string juego, Cate c)
        {
            var d = D.Dic(D.Get(D.Dic(await Web.Json(Api + "leaderboards/" + juego + "/category/" + c.Id + "?top=1&embed=players" + string.Join("", c.Vars.Select(v => "&var-" + v.Key + "=" + v.Value)))), "data")); var r = D.Dic(D.Get(D.Dic(D.Arr(D.Get(d, "runs")).FirstOrDefault()), "run")); if (r == null) return (0, "", c.Web); var p = D.Dic(D.Arr(D.Get(D.Dic(D.Get(d, "players")), "data")).FirstOrDefault()); return ((long)Math.Round(D.Num(D.Get(D.Dic(D.Get(r, "times")), "primary_t")) * 1000), D.Str(D.Get(D.Dic(D.Get(p, "names")), "international")) ?? D.Str(D.Get(p, "name")) ?? "", D.Str(D.Get(r, "weblink")) ?? c.Web);
        }
        static long Lss(XElement e) { var s = e?.Element("RealTime")?.Value; return s != null && TimeSpan.TryParse(s.Trim(), CultureInfo.InvariantCulture, out var x) ? (long)x.TotalMilliseconds : 0; }
        public static Run DeLss(string xml)
        {
            var d = XDocument.Parse(xml).Root; if (d == null || d.Name != "Run") throw new Exception("ese archivo no es de LiveSplit."); int.TryParse(d.Element("AttemptCount")?.Value, out var n); var r = new Run { Id = Guid.NewGuid().ToString("N"), Juego = d.Element("GameName")?.Value ?? "", Cat = d.Element("CategoryName")?.Value ?? "", Intentos = n, Hechos = d.Descendants("Attempt").Count(a => a.Element("RealTime") != null) }; r.Retraso = TimeSpan.TryParse(d.Element("Offset")?.Value, CultureInfo.InvariantCulture, out var o) && o < TimeSpan.Zero ? (long)-o.TotalMilliseconds : 0;
            foreach (var s in d.Descendants("Segment")) r.T.Add(new Trozo { Nombre = (s.Element("Name")?.Value ?? "").TrimStart('-'), PB = Lss(s.Descendants("SplitTime").FirstOrDefault(x => (string)x.Attribute("name") == "Personal Best")), Oro = Lss(s.Element("BestSegmentTime")) }); if (r.T.Count == 0) throw new Exception("ese archivo no trae trozos."); if (r.Juego == "") r.Juego = "Sin nombre"; return r;
        }
        public static string ALss(Run r) { string T(long ms) => TimeSpan.FromMilliseconds(ms).ToString(@"hh\:mm\:ss\.fffffff"); XElement Q(string n, long ms) => new XElement(n, ms > 0 ? new XElement("RealTime", T(ms)) : null); return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" + new XElement("Run", new XAttribute("version", "1.7.0"), new XElement("GameIcon"), new XElement("GameName", r.Juego), new XElement("CategoryName", r.Cat), new XElement("LayoutPath"), new XElement("Metadata", new XElement("Run", new XAttribute("id", "")), new XElement("Platform", new XAttribute("usesEmulator", "False")), new XElement("Region"), new XElement("Variables")), new XElement("Offset", (r.Retraso > 0 ? "-" : "") + T(r.Retraso)), new XElement("AttemptCount", r.Intentos), new XElement("AttemptHistory"), new XElement("Segments", r.T.Select(x => new XElement("Segment", new XElement("Name", x.Nombre), new XElement("Icon"), new XElement("SplitTimes", new XElement("SplitTime", new XAttribute("name", "Personal Best"), x.PB > 0 ? new XElement("RealTime", T(x.PB)) : null)), Q("BestSegmentTime", x.Oro), new XElement("SegmentHistory")))), new XElement("AutoSplitterSettings")); }

        // ================= la ventana =================
        static string pagina = "run", busca = ""; static List<Juego> juegos; static List<Cate> cates; static Juego elegido; static bool cargando;
        public static readonly Vista V = new Vista("Cronómetro de speedrun", 720, 640, Construir) { Pie = () => "Los récords del mundo salen de speedrun.com. En un juego se ve si va en «ventana sin bordes».", Soltar = a => Traer(a[0]) };
        public static void Mostrar() { if (R == null) pagina = "nueva"; V.Mostrar(); } public static void CerrarTodo() { Ver(false); V.Cerrar(); }
        public static void Traer(string ruta) { try { if (new FileInfo(ruta).Length > 40 << 20) throw new Exception("ese archivo es demasiado grande."); var r = DeLss(File.ReadAllText(ruta, Encoding.UTF8)); Mete(r); V.Di("Traída de LiveSplit, con tus tiempos."); } catch (System.Xml.XmlException) { V.Di("Ese archivo no es de LiveSplit (.lss).", true); } catch (Exception ex) { V.Di("No he podido: " + ex.Message, true); } }
        static void Mete(Run r) { Reiniciar(); D_.L.Insert(0, r); D_.Cual = r.Id; pagina = "run"; Guarda(); Refresca(); V.Construir(); }
        public static Run Nueva(string juego, string cat) => new Run { Id = Guid.NewGuid().ToString("N"), Juego = juego, Cat = cat, T = new List<Trozo> { new Trozo { Nombre = "Trozo 1" }, new Trozo { Nombre = "Trozo 2" }, new Trozo { Nombre = "Final" } } };
        static async Task Elige(Cate c) { var j = elegido; var (ms, q, w) = await Mejor(j.Id, c); var r = Nueva(j.Nombre, c.Nombre); r.Foto = j.Foto; r.Mundo = ms; r.MundoDe = q; r.Web = w; r.Mirado = j.Id + "|" + c.Id + "|" + string.Join("&", c.Vars.Select(v => v.Key + "=" + v.Value)); Mete(r); V.Di("Lista. Ponle nombre a los trozos y dale a VER EN EL JUEGO."); }
        static async Task Remira() { var r = R; var p = r.Mirado.Split('|'); var c = new Cate { Id = p[1], Vars = p[2] == "" ? new Dictionary<string, string>() : p[2].Split('&').ToDictionary(x => x.Split('=')[0], x => x.Split('=')[1]) }; var (ms, q, w) = await Mejor(p[0], c); if (ms > 0) { V.Di(ms == r.Mundo ? "Sigue siendo el mismo récord." : "¡Hay récord nuevo!"); r.Mundo = ms; r.MundoDe = q; r.Web = w; Guarda(); Refresca(); V.Construir(); } }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; V.Sitio = pagina + D_.Cual; var ps = new List<(string, string)>(); if (R != null) ps.AddRange(new[] { ("run", "MI RUN"), ("trozos", "TROZOS"), ("aspecto", "ASPECTO") }); ps.Add(("nueva", "+ OTRA")); V.Fila(ps, pagina, 4, y, 104, p => pagina = p, 30); if (R != null) V.B(Viendo ? "QUITAR DEL JUEGO" : "VER EN EL JUEGO", w - 176, y, 170, 32, () => { Ver(!Viendo); V.Construir(); }, 9.5, !Viendo); y += 46; var r = R; if (r == null || pagina == "nueva") { PagNueva(w, y); return; } if (pagina == "trozos") { PagTrozos(r, w, y); return; } if (pagina == "aspecto") { PagAspecto(w, y); return; }
            V.T(r.Juego, 6, y, w - 190, 28, 15, Color.White, true); V.T(r.Cat, 6, y + 28, w - 190, 20, 10.5, Vista.Gris); if (D_.L.Count > 1) V.B("CAMBIAR DE RUN", w - 176, y + 6, 170, 28, () => { pagina = "nueva"; V.Construir(); }, 8.5); y += 58;
            void Dato(string n, string v, int x, Color c) { V.T(n, x, y, 160, 16, 8.5, Vista.Gris, true); V.T(v, x, y + 16, 164, 30, 15, c, true); } Dato("TU MEJOR", r.PB > 0 ? F(r.PB) : "—", 6, Color.White); Dato("RÉCORD DEL MUNDO", r.Mundo > 0 ? F(r.Mundo) : "—", 176, Vista.Ambar); long s = Suma(); Dato("SUMA DE TUS OROS", s > 0 ? F(s) : "—", 346, Color.White); Dato("PARTIDAS", r.Hechos + " de " + r.Intentos, 516, Color.White); y += 50;
            if (r.Mundo > 0) { V.T((r.MundoDe != "" ? "Lo tiene " + r.MundoDe + ". " : "") + (r.PB > 0 && r.PB > r.Mundo ? "Te faltan " + F(r.PB - r.Mundo) + "." : ""), 6, y, 420, 20, 9.5, Vista.Gris); if (r.Web != "") V.B("VERLO", 440, y - 4, 80, 26, () => Vista.Abrir(r.Web), 8); if (r.Mirado != "") V.B("¿SIGUE SIENDO ESE?", 526, y - 4, 146, 26, () => V.Hacer(Remira), 8); y += 32; }
            V.T("LAS TECLAS", 6, y, 300, 20, 10, Color.White, true); V.B("CAMBIARLAS", 440, y - 4, 110, 26, () => { VentanaAjustes.Mostrar("teclas"); }, 8); y += 24; foreach (var c in new[] { "croPulsa", "croDeshaz", "croSalta", "croPausa", "croReinicia" }) { var te = Teclas.Todas.First(x => x.Clave == c); V.T(te.Corto, 14, y, 300, 20, 10, Vista.Blanco); V.T(Teclas.Bonita(Teclas.Leer(te)), 330, y, 200, 20, 10, Teclas.Va(te) ? Vista.Acento : Vista.Rojo, true); y += 22; } V.T("Solo funcionan con el cronómetro puesto en el juego. Las de números son las del teclado de la derecha, con Bloq Num encendido.", 14, y, w - 20, 34, 9, Vista.Gris); y += 44;
            if (r.Hist.Count > 0) { V.T("TUS PARTIDAS ACABADAS", 6, y, 300, 20, 10, Color.White, true); y += 24; if (r.Hist.Count > 2) { var h = r.Hist.Select(x => long.Parse(x.Split('|')[1])).ToList(); V.Pinta(6, y, w - 16, 90, g => Grafica(g, h, r.Mundo, w - 16, 90)); y += 100; } foreach (var x in r.Hist.Select(x => x.Split('|')).OrderBy(x => long.Parse(x[1])).Take(5)) { V.T(F(long.Parse(x[1])), 14, y, 120, 20, 10, Color.White, true); V.T(DateTime.Parse(x[0]).ToString("d 'de' MMMM 'de' yyyy", new CultureInfo("es-ES")), 140, y, 260, 20, 9.5, Vista.Gris); y += 22; } y += 10; }
            V.B("GUARDAR PARA LIVESPLIT", 4, y, 190, 28, Sacar, 8.5); V.B(V.Pregunta("borra") ? "¿SEGURO?" : "BORRAR ESTA RUN", 200, y, 160, 28, () => { if (!V.Seguro("borra")) return; Reiniciar(); D_.L.Remove(r); D_.Cual = R?.Id ?? ""; if (R == null) { Ver(false); pagina = "nueva"; } Guarda(); Refresca(); V.Construir(); }, 8.5);
        }
        static void Grafica(Graphics g, List<long> h, long mundo, int w, int al) { long a = h.Min(), b = h.Max(); if (b == a) b = a + 1000; var ps = h.Select((v, i) => new PointF(8 + (w - 16f) * i / (h.Count - 1), al - 12 - (al - 24f) * (v - a) / (b - a))).ToArray(); using (var f = new SolidBrush(Tema.TC(30))) g.FillRectangle(f, 0, 0, w, al); using (var p = new Pen(Vista.Acento, 2)) g.DrawLines(p, ps); int m = h.IndexOf(a); using (var o = new SolidBrush(Oro)) g.FillEllipse(o, ps[m].X - 5, ps[m].Y - 5, 10, 10); using (var fu = G.FntP("Arial", 8)) using (var gr = new SolidBrush(Vista.Gris)) { g.DrawString(F(b, 0), fu, gr, 4, 2); g.DrawString(F(a, 0), fu, gr, 4, al - 15); } }
        static void Sacar() { var r = R; var f = Lab.Prueba ? Lab.Ruta("x.lss") : null; if (f == null) using (var d = new SaveFileDialog { FileName = string.Join("", (r.Juego + " - " + r.Cat + ".lss").Split(Path.GetInvalidFileNameChars())), Filter = "LiveSplit|*.lss" }) { if (d.ShowDialog(V.F) != DialogResult.OK) return; f = d.FileName; } try { File.WriteAllText(f, ALss(r), new UTF8Encoding(false)); V.Di("Guardada."); } catch (Exception ex) { V.Di("No he podido: " + ex.Message, true); } }
        static void PagTrozos(Run r, int w, int y)
        {
            bool quieto = Va >= 0; V.T(quieto ? "Con el cronómetro en marcha no se pueden cambiar. Reinícialo primero." : "Cada trozo es una parte de la run: un nivel, un jefe… Los tiempos se rellenan solos al jugar, o los puedes escribir (1:23.45).", 6, y, w, 36, 10, quieto ? Vista.Ambar : Vista.Blanco); y += 42; V.T("NOMBRE", 40, y, 200, 16, 8.5, Vista.Gris, true); V.T("LLEGAS A LOS…", 286, y, 120, 16, 8.5, Vista.Gris, true); V.T("TU MEJOR TROZO", 406, y, 130, 16, 8.5, Vista.Gris, true); y += 20;
            for (int i = 0; i < r.T.Count; i++)
            {
                int q = i; var tr = r.T[i]; V.T((i + 1).ToString(), 8, y + 6, 28, 20, 10, Vista.Gris); if (quieto) { V.T(tr.Nombre, 40, y + 6, 236, 20, 10, Color.White); V.T(tr.PB > 0 ? F(tr.PB) : "—", 286, y + 6, 110, 20, 10, Vista.Blanco); V.T(tr.Oro > 0 ? F(tr.Oro) : "—", 406, y + 6, 110, 20, 10, Vista.Blanco); y += 30; continue; }
                V.Caja("t" + i, tr.Nombre, "Nombre", 40, y, 236, 60, z => { tr.Nombre = z; Guarda(); Refresca(); }); V.Caja("p" + i, tr.PB > 0 ? F(tr.PB, 3) : "", "—", 286, y, 110, 14, z => { long m = Lee(z); if (m >= 0) { tr.PB = m; Guarda(); Refresca(); } }); V.Caja("o" + i, tr.Oro > 0 ? F(tr.Oro, 3) : "", "—", 406, y, 110, 14, z => { long m = Lee(z); if (m >= 0) { tr.Oro = m; Guarda(); Refresca(); } });
                void Cambia(Action a) { a(); Guarda(); Refresca(); V.Construir(); } if (i > 0) V.B("▲", 526, y, 32, 30, () => Cambia(() => { r.T.RemoveAt(q); r.T.Insert(q - 1, tr); }), 8); V.B("+", 562, y, 32, 30, () => Cambia(() => r.T.Insert(q + 1, new Trozo { Nombre = "Trozo " + (r.T.Count + 1) })), 10); if (r.T.Count > 1) V.B("✖", 598, y, 32, 30, () => Cambia(() => r.T.RemoveAt(q)), 8); y += 35;
            }
            if (quieto) return; y += 6; V.T("Empieza con retraso de", 6, y + 6, 160, 20, 10, Vista.Blanco); V.Caja("ret", r.Retraso > 0 ? F(r.Retraso, 1) : "", "0", 172, y, 80, 8, z => { long m = Lee(z); if (m >= 0 && m < 600000) { r.Retraso = m; Guarda(); Refresca(); } }); V.T("(si pulsas antes de que el juego empiece a contar)", 262, y + 7, 380, 20, 9, Vista.Gris); y += 44; V.B(V.Pregunta("limpia") ? "¿SEGURO?" : "BORRAR MIS TIEMPOS", 4, y, 180, 28, () => { if (!V.Seguro("limpia")) return; foreach (var x in r.T) x.PB = x.Oro = 0; r.Hist.Clear(); r.Hechos = r.Intentos = 0; Guarda(); Refresca(); V.Construir(); }, 8.5);
        }
        static void PagAspecto(int w, int y)
        {
            var d = D_; void Op(string t, (string, string)[] l, string cual, int an, Action<string> pon) { V.T(t, 6, y + 6, 104, 18, 9, Vista.Gris, true); V.Fila(l, cual, 112, y, an, z => { pon(z); Guarda(); Refresca(); }); y += 38; } int y0 = y;
            Op("COMPARA CON", new[] { ("pb", "TU MEJOR RUN"), ("oro", "TUS OROS") }, d.Contra, 118, z => d.Contra = z); Op("TAMAÑO", new[] { ("1", "XS"), ("2", "M"), ("3", "XL"), ("4", "XXL") }, d.Tam, 64, z => d.Tam = z); Op("TROZOS", new[] { ("4", "4"), ("6", "6"), ("8", "8"), ("12", "12"), ("20", "20") }, d.Ver.ToString(), 50, z => d.Ver = int.Parse(z)); Op("DECIMALES", new[] { ("0", "0"), ("1", "1"), ("2", "2"), ("3", "3") }, d.Dec.ToString(), 50, z => d.Dec = int.Parse(z));
            foreach (var (n, v, p) in new (string, bool, Action<bool>)[] { ("Fondo oscuro", d.Fondo, z => d.Fondo = z), ("Cuánto llevas en este trozo", d.VerTrozo, z => d.VerTrozo = z), ("Lo mejor posible", d.VerSuma, z => d.VerSuma = z), ("El récord del mundo", d.VerMundo, z => d.VerMundo = z) }) { var pp = p; V.Si(n, v, 6, y, 330, z => { pp(z); Guarda(); Refresca(); V.Construir(); }); y += 34; }
            y += 8; V.B(Moviendo ? "YA ESTÁ EN SU SITIO" : "MOVERLO", 4, y, 180, 32, () => { if (!Viendo) Ver(true); Mover(!Moviendo); V.Di(Moviendo ? "Arrástralo a donde quieras y pulsa el botón otra vez." : "Se queda ahí."); V.Construir(); }, 9, Moviendo); V.B("ARRIBA A LA DERECHA", 192, y, 170, 32, () => { d.X = d.Y = -1; Guarda(); Refresca(); }, 8.5); V.Pinta(w - W - 6, y0, W, Alto(), Dibujar);
        }
        static void PagNueva(int w, int y)
        {
            if (elegido != null)
            {
                V.B("◀ VOLVER", 4, y, 100, 28, () => { elegido = null; cates = null; V.Construir(); }, 8.5); V.T(elegido.Nombre, 116, y + 2, w - 120, 26, 13, Color.White, true); y += 42; if (cates == null) { V.T("Mirando sus categorías…", 6, y, 300, 22, 11, Vista.Blanco); return; } if (cates.Count == 0) V.T("No tiene categorías.", 6, y, 300, 22, 11, Vista.Blanco); V.T("¿CUÁL VAS A CORRER?", 6, y, 300, 20, 10, Vista.Acento, true); y += 26; foreach (var c in cates) { var q = c; V.T(c.Nombre, 14, y + 5, 500, 20, 10.5, Color.White); V.B("ESTA", w - 96, y, 84, 28, () => V.Hacer(() => Elige(q)), 8.5, true); y += 34; } return;
            }
            V.T("¿QUÉ JUEGO?", 6, y, 300, 20, 10, Color.White, true); y += 24; V.Caja("busca", busca, "Nombre del juego", 4, y, 340, 60, z => busca = z, _ => V.Hacer(Busca)); V.B("BUSCAR", 352, y, 100, 30, () => V.Hacer(Busca), 9, true); V.B("SIN BUSCAR", 458, y, 100, 30, () => Mete(Nueva(busca.Trim() == "" ? "Mi juego" : busca.Trim(), "Any%")), 8.5); y += 42;
            if (cargando) V.T("Buscando…", 6, y, 300, 22, 11, Vista.Blanco); else if (juegos != null) { if (juegos.Count == 0) V.T("No está en speedrun.com. Con SIN BUSCAR lo creas igual.", 6, y, w, 22, 10.5, Vista.Blanco); foreach (var j in juegos) { var q = j; V.Foto(j.Foto, j.Nombre, 4, y, 40, 54); V.T(j.Nombre, 56, y + 8, 440, 20, 11, Color.White, true); V.T(j.Ano > 0 ? j.Ano.ToString() : "", 56, y + 30, 100, 18, 9.5, Vista.Gris); V.B("ESTE", w - 96, y + 12, 84, 30, () => { elegido = q; cates = null; V.Construir(); V.Hacer(async () => { var c = await Categorias(q.Id); if (elegido == q) { cates = c; V.Construir(); } }); }, 8.5, true); y += 60; } y += 8; }
            else { y = V.Parrafo("Pulsas una tecla al empezar y otra al acabar cada parte: el cronómetro te dice si vas mejor o peor que en tu mejor partida, y cuánto te falta para el récord del mundo.", 6, y, w, 10.5, Vista.Blanco) + 8; V.B("TRAER DE LIVESPLIT", 4, y, 170, 30, () => { using (var d = new OpenFileDialog { Filter = "LiveSplit|*.lss" }) if (d.ShowDialog(V.F) == DialogResult.OK) Traer(d.FileName); }, 8.5); y += 44; }
            if (D_.L.Count > 0) { V.T("TUS RUNS", 6, y, 300, 20, 10, Color.White, true); y += 26; foreach (var r in D_.L) { var q = r; V.T(r.Juego + "  ·  " + r.Cat, 14, y + 5, 440, 20, 10.5, Color.White); V.T(r.PB > 0 ? F(r.PB) : "—", 470, y + 5, 90, 20, 10.5, Vista.Acento, true); V.B(q == R ? "ESTA ES" : "ABRIR", w - 96, y, 84, 28, () => { Reiniciar(); D_.Cual = q.Id; pagina = "run"; Guarda(); Refresca(); V.Construir(); }, 8.5, q == R); y += 34; } }
        }
        static async Task Busca() { if (busca.Trim().Length < 2) return; cargando = true; juegos = null; V.Construir(); try { juegos = await Buscar(busca.Trim()); } finally { cargando = false; V.Construir(); } }
    }
}
