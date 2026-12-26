// =====================================================================
//  LETRA FLOTANTE (botón «Letra flotante», c00lgui:letra; voz «pon la letra»): la letra de lo que suena en Música (tu música o YouTube Music), al ritmo,
//  encima de todo y sin caja. Apagada de serie (LetActivo): para buscarla se manda a lrclib.net el título, el artista y cuánto dura. Nada más.
//  De dónde sale: un .lrc al lado de la canción → lo ya buscado (%LOCALAPPDATA%\ASSISTENTE-O-NS\letras) → LRCLIB (gratis, sin clave).
//  Solo vale si dura lo mismo (4 s de margen): la de otra versión iría a destiempo, y es mejor decirlo que ponerla mal.
//  Los clics la atraviesan siempre, salvo con MOVERLA. En pausa se va. El aspecto está en LetraEstilo.cs y la ventana en LetraVentana.cs.
//  Palabra a palabra: LRCLIB trae en muchas canciones cuándo se canta cada palabra (lyricsfile); se guarda como .lrc ampliado (<mm:ss.xx>). Si no lo trae, se reparte a ojo.
//  Pruebas: EXE_LET_DIR, EXE_LET_URL, PruebaFuente (una canción de mentira), PruebaFuera (fuera de la pantalla).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Letra
    {
        /// Pals = cuándo empieza cada palabra (segundo, en qué letra del texto); Fin = cuándo acaba la frase (0 = no se sabe)
        public class Linea
        {
            public double T, Fin; public string Texto = ""; public List<(double t, int i)> Pals = new List<(double, int)>(); public bool DeVerdad;
            /// cuándo se canta la letra i del texto, y de qué palabra es
            public (double, double, int) Cuando(int i, int largo)
            {
                if (Pals.Count == 0) return (T, T + 0.01, 0); int k = 0; while (k + 1 < Pals.Count && Pals[k + 1].i <= i) k++;
                double a = Pals[k].t, b = k + 1 < Pals.Count ? Pals[k + 1].t : Math.Max(Fin, a + 0.15); int i0 = Pals[k].i, n = Math.Max(1, (k + 1 < Pals.Count ? Pals[k + 1].i : Texto.Length) - i0); if (k + 1 < Pals.Count && Texto[Pals[k + 1].i - 1] == ' ') n = Math.Max(1, n - 1);
                return (a + (b - a) * Math.Min(1, Math.Max(0, i - i0) / (double)n), a + (b - a) * Math.Min(1, (Math.Max(0, i - i0) + largo) / (double)n), k);
            }
        }
        public class Cancion { public string Foto = "", Titulo = "", Artista = "", Ruta = ""; public double Dura, Va; public bool Suena; public string Clave => Titulo + "|" + Artista + "|" + Ruta; }
        public class Guardada { public string Lrc = "", Estado = ""; public double Ajuste; public int V; public Dictionary<string, string> Trad; public LetraEstilo Estilo; public bool Elegida; }

        static readonly string DirPrueba = Environment.GetEnvironmentVariable("EXE_LET_DIR") ?? "", Web = Environment.GetEnvironmentVariable("EXE_LET_URL") ?? "https://lrclib.net";
        public static string Carpeta => Dir;
        static string Dir => DirPrueba != "" ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Lab.Datos, "letras");
        public static Func<Cancion> PruebaFuente; public static bool PruebaFuera;
        static readonly HttpClient http = Cliente();
        static HttpClient Cliente() { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 8000000 }; h.DefaultRequestHeaders.UserAgent.ParseAdd("letras-escritorio/1.0"); return h; }

        // ---------- qué suena ----------
        public static Cancion Ahora()
        {
            if (PruebaFuente != null) return PruebaFuente();
            var c = Musica.Actual; var y = Musica.YtAhora;
            if (c != null && (Musica.SonandoLocal || !y.Suena)) return new Cancion { Titulo = c.Titulo ?? "", Artista = c.Artista ?? "", Ruta = c.Ruta ?? "", Dura = Musica.Dur, Va = Musica.Posicion, Suena = Musica.SonandoLocal };
            if (y.Id != "" && y.Titulo != "") return new Cancion { Titulo = y.Titulo, Artista = y.Artista, Dura = Musica.YtDura, Va = Musica.YtVaPor, Suena = y.Suena, Foto = y.Foto };
            return null;
        }

        // ---------- leer un .lrc ----------
        public static List<Linea> Leer(string lrc)
        {
            var l = new List<Linea>(); double mueve = 0; if (string.IsNullOrEmpty(lrc)) return l;
            foreach (var r in lrc.Replace("\r", "").Split('\n'))
            {
                var of = Regex.Match(r, @"^\s*\[offset:\s*([+-]?\d+)\s*\]", RegexOptions.IgnoreCase); if (of.Success) { mueve = double.Parse(of.Groups[1].Value, CultureInfo.InvariantCulture) / 1000; continue; }
                var m = Regex.Match(r, @"^\s*((?:\[\d{1,3}:\d{1,2}(?:[.:]\d{1,3})?\]\s*)+)(.*)$"); if (!m.Success) continue;
                var li = new Linea(); Palabras(m.Groups[2].Value, li);
                int veces = 0;
                foreach (Match x in Regex.Matches(m.Groups[1].Value, @"\[(\d+):(\d+)(?:[.:](\d+))?\]"))
                    { double en = int.Parse(x.Groups[1].Value) * 60 + int.Parse(x.Groups[2].Value) + (x.Groups[3].Success ? double.Parse("0." + x.Groups[3].Value, CultureInfo.InvariantCulture) : 0); if (veces++ == 0) { li.T = en; l.Add(li); } else l.Add(new Linea { T = en, Texto = li.Texto }); }
            }
            foreach (var x in l) { x.T = Math.Max(0, x.T - mueve); if (x.Fin > 0) x.Fin = Math.Max(0, x.Fin - mueve); x.Pals = x.Pals.Select(p => (Math.Max(0, p.t - mueve), p.i)).ToList(); }   // en un .lrc, offset positivo = la letra sale antes
            return l.OrderBy(x => x.T).ToList();
        }
        static void Palabras(string s, Linea li)
        {
            var sb = new StringBuilder(); int va = 0; double ult = -1; void Mete(string x) { foreach (var c in x) { if (char.IsWhiteSpace(c)) { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); } else sb.Append(c); } }
            foreach (Match m in Regex.Matches(s, @"<(\d{1,3}):(\d{1,2})(?:[.:](\d{1,3}))?>"))
            {
                Mete(s.Substring(va, m.Index - va)); va = m.Index + m.Length; ult = int.Parse(m.Groups[1].Value) * 60 + int.Parse(m.Groups[2].Value) + (m.Groups[3].Success ? double.Parse("0." + m.Groups[3].Value, CultureInfo.InvariantCulture) : 0);
                if (li.Pals.Count > 0 && li.Pals[li.Pals.Count - 1].i == sb.Length) li.Pals[li.Pals.Count - 1] = (ult, sb.Length); else li.Pals.Add((ult, sb.Length));
            }
            Mete(s.Substring(va)); li.Texto = sb.ToString().TrimEnd(); while (li.Pals.Count > 0 && li.Pals[li.Pals.Count - 1].i >= li.Texto.Length) { li.Fin = li.Pals[li.Pals.Count - 1].t; li.Pals.RemoveAt(li.Pals.Count - 1); }
            li.DeVerdad = li.Pals.Count > 0; if (li.DeVerdad && li.Pals[0].i > 0) li.Pals.Insert(0, (li.Pals[0].t, 0));
        }
        /// el lyricsfile de LRCLIB (YAML sencillo) → .lrc ampliado. null si no trae palabras o no se entiende: entonces vale el de siempre
        public static string DePalabras(string y)
        {
            if (string.IsNullOrEmpty(y) || !y.Contains("words:")) return null; var sb = new StringBuilder(); bool pal = false, hay = false; string te = null; int frases = 0;
            string S(double ms) => ((int)(ms / 60000)).ToString("00") + ":" + (ms % 60000 / 1000).ToString("00.000", CultureInfo.InvariantCulture);
            foreach (var r in y.Replace("\r", "").Split('\n'))
            {
                var m = Regex.Match(r, @"^(\s*)(- )?(text|start_ms|end_ms|words):\s?(.*)$"); if (!m.Success) { if (r.Trim() != "" && frases > 0 && !char.IsWhiteSpace(r[0]) && r[0] != '-') break; continue; }
                int sa = m.Groups[1].Length; string k = m.Groups[3].Value, v = m.Groups[4].Value.TrimEnd();
                if (m.Groups[2].Success && sa == 0) { pal = false; te = null; }
                if (k == "words") { pal = true; continue; }
                if (k == "text") { if (v == "|" || v == ">" || v.StartsWith("|-") || v.StartsWith(">-")) return null; te = Yaml(v); continue; }
                if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var ms)) continue;
                if (k == "start_ms") { if (!pal) { if (sb.Length > 0) sb.Append('\n'); sb.Append('[').Append(S(ms)).Append(']'); frases++; } else { sb.Append('<').Append(S(ms)).Append('>').Append(te); hay = true; } }
                if (k == "end_ms" && pal) sb.Append('<').Append(S(ms)).Append('>');
            }
            return hay && frases > 2 ? sb.ToString() : null;
        }
        static string Yaml(string v)
        {
            if (v.Length >= 2 && v[0] == '\'' && v[v.Length - 1] == '\'') return v.Substring(1, v.Length - 2).Replace("''", "'"); if (v.Length < 2 || v[0] != '"' || v[v.Length - 1] != '"') return v;
            try { return new JavaScriptSerializer().Deserialize<string>(v); } catch { return v.Trim('"'); }
        }
        /// lo que se enseña: el título al empezar, ♪ en los huecos cortos, una cuenta atrás ● ● ● en los largos, y las palabras repartidas a ojo si no se saben
        public static List<Linea> Rellenar(List<Linea> l, string titulo)
        {
            var r = new List<Linea>(); if (l.Count == 0) return r; Linea Puntos(double a, double b) => new Linea { T = a, Fin = b, Texto = "● ● ●", Pals = { (a, 0), (a + (b - a) / 3, 2), (a + (b - a) * 2 / 3, 4) } };
            double p = l[0].T; if (p > 0.8) { r.Add(new Linea { T = 0, Fin = 0.01, Texto = "♪ " + titulo + " ♪" }); if (p > 9) r.Add(Puntos(p - 3.6, p)); }
            for (int i = 0; i < l.Count; i++)
            {
                var x = l[i]; double sig = i + 1 < l.Count ? l[i + 1].T : x.T + 6;
                if (x.Texto == "") { double h = sig - x.T; if (i + 1 < l.Count && h > 6) { r.Add(new Linea { T = x.T, Fin = x.T + 0.01, Texto = "♪" }); r.Add(Puntos(sig - 3.6, sig)); } else if (i + 1 < l.Count && h >= 3) r.Add(Puntos(x.T, sig)); else r.Add(new Linea { T = x.T, Fin = x.T + 0.01, Texto = "♪" }); continue; }
                if (x.Pals.Count == 0)
                {   // a ojo: más tiempo a las palabras largas, sin pasar de lo que se tarda en cantar algo así
                    double fin = Math.Min(sig, x.T + 0.6 + x.Texto.Length * 0.13); var w = Regex.Matches(x.Texto, @"\S+").Cast<Match>().ToList(); double suma = w.Sum(m => m.Length + 1.5), va = 0; x.Fin = x.T + (fin - x.T) * 0.95; foreach (var m in w) { x.Pals.Add((x.T + (x.Fin - x.T) * va / suma, m.Index)); va += m.Length + 1.5; }
                }
                if (x.Fin <= 0 || x.Fin > sig + 0.5) x.Fin = Math.Max(x.Pals[x.Pals.Count - 1].t + 0.2, sig); r.Add(x);
                if (x.DeVerdad && i + 1 < l.Count && l[i + 1].Texto != "" && sig - x.Fin > 8) { r.Add(new Linea { T = x.Fin + 1.5, Fin = x.Fin + 1.51, Texto = "♪" }); r.Add(Puntos(sig - 3.6, sig)); }
            }
            return r;
        }
        /// la línea que toca en ese segundo (-1 = todavía no ha empezado)
        public static int Toca(List<Linea> l, double seg) { int a = 0, b = l.Count; while (a < b) { int m = (a + b) / 2; if (l[m].T <= seg) a = m + 1; else b = m; } return a - 1; }

        // ---------- buscarla ----------
        /// «Canción (Official Video) [4K] ft. Fulano» → «Canción»
        public static string Limpio(string t)
        {
            var r = Regex.Replace(t ?? "", @"[\(\[【][^\)\]】]*(official|oficial|video|v[ií]deo|audio|lyric|letra|visuali[sz]er|remaster|\bMV\b|\bHD\b|\bHQ\b|\b4K\b|explicit|prod\.|\bft\b|feat)[^\)\]】]*[\)\]】]", " ", RegexOptions.IgnoreCase);
            r = Regex.Replace(r, @"\s+(ft\.?|feat\.?|featuring)\s+.*$", "", RegexOptions.IgnoreCase); r = Regex.Replace(r, @"\s+", " ").Trim(' ', '-', '|'); return r == "" ? (t ?? "").Trim() : r;
        }
        static string ArtistaLimpio(string a) => Regex.Replace(Regex.Replace(a ?? "", @"\s+-\s+Topic$|VEVO$", "", RegexOptions.IgnoreCase), @"\s*(,| y | & | x | feat\.? | ft\.? ).*$", "", RegexOptions.IgnoreCase).Trim();
        static string Archivo(Cancion c)
        {
            using (var s = System.Security.Cryptography.SHA256.Create()) return Path.Combine(Dir, BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(Pedido.Plano(c.Titulo) + "|" + Pedido.Plano(c.Artista) + "|" + Math.Round(c.Dura / 5)))).Replace("-", "").Substring(0, 24).ToLowerInvariant() + ".json");
        }
        static double vieja;
        static Guardada Abrir(Cancion c)
        {
            try
            {
                vieja = 0; var f = Archivo(c); if (!File.Exists(f)) return null; var g = new JavaScriptSerializer { MaxJsonLength = 4000000 }.Deserialize<Guardada>(File.ReadAllText(f, Encoding.UTF8));
                if (g != null && g.V < 2 && g.Lrc != "") vieja = g.Ajuste;   // guardada antes de lo de las palabras: se pide otra vez, sin perder el ajuste
                return g == null || g.V < 2 || string.IsNullOrEmpty(g.Lrc) && (DateTime.Now - File.GetLastWriteTime(f)).TotalDays > 7 ? null : g;   // las que no estaban se vuelven a mirar a la semana
            }
            catch { return null; }
        }
        static void Guardar(Cancion c, Guardada g) { try { g.V = 2; Directory.CreateDirectory(Dir); File.WriteAllText(Archivo(c), new JavaScriptSerializer { MaxJsonLength = 4000000 }.Serialize(g), Encoding.UTF8); } catch (Exception ex) { App.Log("letra guardar", ex); } }

        static double Num(object o) { try { return o == null ? 0 : Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return 0; } }
        static async Task<object> Pedir(string que)
        {
            using (var r = await http.GetAsync(Web + que))
            {
                if (r.StatusCode == System.Net.HttpStatusCode.NotFound) return null; r.EnsureSuccessStatusCode();
                return new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(await r.Content.ReadAsStringAsync());
            }
        }
        static bool Parecido(string a, string b) { a = Pedido.Plano(a); b = Pedido.Plano(b); return a != "" && b != "" && (a == b || Math.Min(a.Length, b.Length) >= 4 && ((" " + a + " ").Contains(" " + b + " ") || (" " + b + " ").Contains(" " + a + " "))); }
        /// de lo que ofrece LRCLIB, la que dura lo mismo. otra = hay letra de esa canción, pero de una versión que dura distinto
        public static string Elegir(object[] l, string ti, string ar, double dura, out bool otra)
        {
            otra = false; string mejor = null; double dif = 4.61;
            foreach (var o in l ?? new object[0])
            {
                var d = D.Dic(o); if (d == null) continue; var s = D.Str(D.Get(d, "syncedLyrics")) ?? ""; if (s == "") continue;
                if (!Parecido(Limpio(D.Str(D.Get(d, "trackName"))), ti) || ar != "" && !Parecido(D.Str(D.Get(d, "artistName")), ar)) continue;
                var x = Math.Abs(Num(D.Get(d, "duration")) - dura); bool pa = D.Get(d, "hasWordSync") is bool w && w; x += pa ? 0 : 0.6; if (x < dif) { dif = x; mejor = DePalabras(D.Str(D.Get(d, "lyricsfile"))) ?? s; } else if (mejor == null) otra = true;
            }
            if (mejor != null) otra = false; return mejor;
        }
        public static async Task<Guardada> Buscar(Cancion c)
        {
            string ti = Limpio(c.Titulo), ar = ArtistaLimpio(c.Artista); int i = ti.IndexOf(" - ", StringComparison.Ordinal);
            // en los vídeos de YouTube el título suele ser «Artista - Canción», y el «artista», el canal
            if (i > 0) { ar = ArtistaLimpio(ti.Substring(0, i)); ti = Limpio(ti.Substring(i + 3)); }
            string q = "track_name=" + Uri.EscapeDataString(ti) + (ar != "" ? "&artist_name=" + Uri.EscapeDataString(ar) : ""); bool instrumental = false, otra = false;
            if (ar != "")
            {
                var d = D.Dic(await Pedir("/api/get?" + q + "&duration=" + Math.Round(c.Dura).ToString(CultureInfo.InvariantCulture)));
                if (d != null) { var s = D.Str(D.Get(d, "syncedLyrics")) ?? ""; if (s != "") return new Guardada { Lrc = DePalabras(D.Str(D.Get(d, "lyricsfile"))) ?? s }; instrumental = D.Get(d, "instrumental") is bool b && b; }
            }
            var l = Elegir(await Pedir("/api/search?" + q) as object[], ti, ar, c.Dura, out otra); if (l != null) return new Guardada { Lrc = l };
            return new Guardada { Estado = instrumental ? "Esta canción no tiene letra: es instrumental." : otra ? "Hay letra, pero de otra versión que dura distinto: iría a destiempo." : "No he encontrado la letra de esta canción." };
        }

        // ---------- elegir otra letra ----------
        public class Opcion { public string Titulo = "", Artista = "", Disco = "", Lrc = "", Muestra = ""; public double Dura; public bool Palabras; }
        /// todas las letras con tiempos que hay para esa canción, la que mejor cuadra la primera (8 como mucho, sin repetidas)
        public static async Task<List<Opcion>> Opciones(string titulo, string artista, double dura)
        {
            string ti = Limpio(titulo), ar = ArtistaLimpio(artista); var r = new List<Opcion>(); var ya = new HashSet<string>();
            async Task Mete(string q)
            {
                foreach (var o in await Pedir("/api/search?" + q) as object[] ?? new object[0])
                {
                    var d = D.Dic(o); var s = D.Str(D.Get(d, "syncedLyrics")) ?? ""; if (d == null || s == "") continue; var pa = DePalabras(D.Str(D.Get(d, "lyricsfile"))); var l = Leer(s).Where(x => x.Texto != "").ToList(); if (l.Count == 0) continue;
                    var op = new Opcion { Titulo = D.Str(D.Get(d, "trackName")) ?? "", Artista = D.Str(D.Get(d, "artistName")) ?? "", Disco = D.Str(D.Get(d, "albumName")) ?? "", Dura = Num(D.Get(d, "duration")), Lrc = pa ?? s, Palabras = pa != null, Muestra = l[0].Texto.Length > 44 ? l[0].Texto.Substring(0, 43).TrimEnd() + "…" : l[0].Texto };
                    if (ya.Add(Pedido.Plano(op.Titulo) + "|" + Pedido.Plano(op.Artista) + "|" + Math.Round(op.Dura) + "|" + Math.Round(l[0].T, 1))) r.Add(op);
                }
            }
            await Mete("track_name=" + Uri.EscapeDataString(ti) + (ar != "" ? "&artist_name=" + Uri.EscapeDataString(ar) : "")); if (r.Count == 0) await Mete("q=" + Uri.EscapeDataString((ti + " " + ar).Trim()));
            return r.OrderBy(o => (Parecido(Limpio(o.Titulo), ti) ? 0 : 60) + (ar != "" && !Parecido(o.Artista, ar) ? 40 : 0) + (dura > 0 ? Math.Min(30, Math.Abs(o.Dura - dura)) : 0) - (o.Palabras ? 0.6 : 0)).Take(8).ToList();
        }
        /// cuándo empieza cada palabra (separadas por espacios)
        public static double[] PorPalabras(Linea x)
        {
            var w = Regex.Matches(x.Texto, @"\S+"); var r = new double[w.Count]; double ant = x.T;
            for (int k = 0; k < w.Count; k++) { double t = ant; for (int j = 0; j < x.Pals.Count; j++) if (x.Pals[j].i <= w[k].Index + w[k].Length - 1) t = x.Pals[j].t; else break; if (x.Pals.Count > 0) for (int j = 0; j < x.Pals.Count; j++) if (x.Pals[j].i >= w[k].Index && x.Pals[j].i < w[k].Index + w[k].Length) { t = x.Pals[j].t; break; } r[k] = ant = Math.Max(ant, t); }
            return r;
        }

        // ---------- lo que se ve ----------
        static readonly Timer reloj = new Timer { Interval = 60 }; static List<Linea> vistas = new List<Linea>(); static LetraEstilo estilo; static double va; static int vaT; static Capa capa, capa2;   // capa2 = la otra ventanita, en los modos de los lados y de varios sitios
        static string clave = "", estado = ""; static int desde, vista = int.MinValue, parada, mirado; static bool pedida, tapada; static Cancion actual; static Guardada guardada; static List<Linea> lineas = new List<Linea>();
        public static string Estado => estado; public static List<Linea> Lineas => lineas; public static double Ajuste => guardada?.Ajuste ?? 0; public static Form Flotante => capa; static bool Ve(Capa c) => c != null && !c.IsDisposed && c.Visible; public static bool SeVe => Ve(capa) || Ve(capa2); public static bool Moviendo => capa != null && capa.Moviendo; public static string EnPantalla { get; private set; } = "";
        static Letra() { reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("letra", ex); reloj.Interval = 2000; } }; }

        public static void AlArrancar() { if (App.Aj.LetActivo) { Usada(); reloj.Start(); } }
        static void Usada() { if (App.Aj.LetUsada) return; App.Aj.LetUsada = true; App.Aj.Guardar(); Teclas.Poner(); }
        public static void Poner(bool si)
        {
            App.Aj.LetActivo = si; App.Aj.Guardar(); if (si) Usada(); clave = ""; estado = ""; reloj.Interval = 60;
            if (si) reloj.Start(); else { if (!EnKaraoke) { reloj.Stop(); Olvidar(); } Mover(false); capa?.Hide(); capa2?.Hide(); } Refrescar();
        }
        static void Olvidar() { if (guarda != null && guarda.Enabled) GuardarEstilo(); if (deCancion != null) { deCancion = null; quieta = false; if (Ventana != null && Ventana.Visible) Ventana.BeginInvoke((Action)Pestana); } estribillo = new HashSet<int>(); trad = new Dictionary<string, string>(); manoE = 0; lineas = new List<Linea>(); vistas = new List<Linea>(); guardada = null; pedida = false; vista = int.MinValue; actual = null; donde.Clear(); }
        static void Di(string t) { if (estado == t) return; estado = t; Ventana?.Invalidate(); Entera?.Invalidate(); }
        static void Paso()
        {
            var c = Ahora(); int ya = App.Ahora;
            if (c == null) { if (clave != "") { clave = ""; Olvidar(); } Di("Ahora no suena nada. Pon algo en Música."); Esconder(); return; }
            if (c.Clave != clave) { clave = c.Clave; Olvidar(); desde = ya; actual = c; Di("Suena: " + Nombre(c)); }
            actual = c;
            // un segundo y medio quieta: al pasar de canción, el título y la duración no cambian a la vez
            if (!pedida && c.Dura > 0 && c.Suena && unchecked(ya - desde) > 1500) { pedida = true; _ = Traer(c); }
            if (c.Suena) parada = ya;
            if (unchecked(ya - mirado) > 1000) { mirado = ya; var p = Sentado.Completa(); jugando = p != "" || Clips.Jugando; tapada = p == "video" || !App.Aj.LetJuegos && jugando; if (Ve(capa)) capa.Encima(); if (Ve(capa2)) capa2.Encima(); MirarPortada(c); }
            double por = Reloj(c);   // aunque no haya letra: LETRA ENTERA lo necesita para marcar a mano
            if (EnKaraoke) { Esconder(); reloj.Interval = 60; return; }
            if (Moviendo) return;
            if (lineas.Count == 0 || tapada || unchecked(ya - parada) > 2500) { Esconder(); return; }
            double seg = por + Ajuste + 0.05; int n = Toca(vistas, seg); bool an = n >= 0 && LetraPintor.Anima(Vivo, seg - vistas[n].T, vistas[n].Pals.Count > 0 && seg < vistas[n].Fin + 0.5); reloj.Interval = an ? jugando ? 45 : 25 : 60;   // con un juego, menos cuadros: que no le quite nada
            if (n == vista && SeVe && !an && quieta) return; vista = n; quieta = !an;
            EnPantalla = n >= 0 && n < vistas.Count ? vistas[n].Texto : ""; var e = Vivo; Capa_(); if (!e.Suelta || n < 0) { capa.Pintar(vistas, n, seg); capa.Ver(); if (Ve(capa2)) capa2.Hide(); return; }
            // frases sueltas: una o dos ventanitas en los bordes de la pantalla
            var a = Screen.PrimaryScreen.WorkingArea; if (jugando) a = Screen.PrimaryScreen.Bounds; var (w, h, em, fi) = Medidas(e, a.Width, 34 * App.K); if (capa2 == null || capa2.IsDisposed) capa2 = new Capa(); var tr = Repartir(e, vistas, n, seg, a, w, h, i => Sitio(i, a, w, h));
            for (int i = 0; i < 2; i++) { var cp = i == 0 ? capa : capa2; int j = tr.FindIndex(x => x.Capa == i); if (j < 0) { if (cp.Visible) cp.Hide(); continue; } cp.PintarSola(vistas, tr[j], seg, w, h, em, fi, e); cp.Ver(); }
        }

        // ---------- repartir las frases por la pantalla (lo usan la pantalla y la vista previa) ----------
        public struct Trozo { public int Capa, Linea, Lado; public double Sale, Apaga; public Point Donde; }
        /// tamaño de cada ventanita, de la letra y cuántos renglones. Ancho 52 % = una cuarta parte de la pantalla
        static (int w, int h, float em, int filas) Medidas(LetraEstilo e, int ancho, float baseEm) { float em = baseEm * 0.9f * e.Tam / 100f; int w = (int)(ancho * Math.Max(0.14, Math.Min(0.4, e.Ancho * 0.0048))); return (w, LetraPintor.AltoSola(em, 4), em, 4); }
        static List<Trozo> Repartir(LetraEstilo e, IList<Linea> ls, int n, double seg, Rectangle a, int w, int h, Func<int, int> sitio)
        {
            var r = new List<Trozo>(); double lleva = Math.Max(0, seg - ls[n].T); int mx = a.Width / 80, y = a.Top + Math.Max(0, Math.Min(a.Height - h, a.Height * e.AltoLado / 100 - h / 2)); Point Lat(int k) => new Point(k == 0 ? a.Left + mx : a.Right - w - mx, y);
            if (e.Reparto == "lados") { for (int k = 0; k < 2; k++) r.Add(new Trozo { Capa = k, Linea = n, Lado = k * 2 - 1, Sale = -1, Apaga = 1, Donde = Lat(k) }); return r; }
            if (e.Reparto == "turnos")
            {   // la de antes se queda flojita en su lado hasta que le vuelve a tocar (o se va, si se ha elegido cómo)
                int k = n & 1; r.Add(new Trozo { Capa = k, Linea = n, Lado = k * 2 - 1, Sale = -1, Apaga = 1, Donde = Lat(k) }); bool va = e.Salida != "nada" || e.Lineas == 1; if (n > 0 && !(va && lleva > 0.6)) r.Add(new Trozo { Capa = 1 - k, Linea = n - 1, Lado = 1 - k * 2, Sale = va ? lleva / 0.6 : -1, Apaga = va ? 1 : 1 - (1 - e.Opaco2 / 200.0) * Math.Min(1, lleva / 0.4), Donde = Lat(1 - k) }); return r;
            }
            Trozo En(int i) { var (px, py) = Huecos[sitio(i)]; return new Trozo { Capa = i & 1, Linea = i, Lado = px == 0 ? -1 : px == 2 ? 1 : 0, Sale = -1, Apaga = 1, Donde = new Point(a.Left + mx + (a.Width - w - mx * 2) * px / 2, a.Top + (a.Height - h) * py / 2) }; }
            r.Add(En(n)); if (n > 0 && lleva < 0.6) { var v = En(n - 1); v.Sale = lleva / 0.6; r.Add(v); } return r;
        }
        /// los bordes de la pantalla, nunca el medio: (0 izquierda, 1 centro, 2 derecha; 0 arriba, 1 en medio, 2 abajo)
        static readonly (int x, int y)[] Huecos = { (0, 0), (0, 1), (0, 2), (2, 2), (2, 0), (2, 1), (1, 0), (1, 2) };
        static readonly Dictionary<int, int> donde = new Dictionary<int, int>(); public static Point? PruebaRaton;
        /// uno distinto al de la frase de antes, y que no caiga donde está el ratón ni sobre el personaje de la barra
        static int Sitio(int i, Rectangle a, int w, int h)
        {
            if (donde.TryGetValue(i, out var s)) return s; if (donde.Count > 500) donde.Clear(); var ra = PruebaRaton ?? Cursor.Position; int antes = donde.TryGetValue(i - 1, out var q) ? q : -1; int mejor = -1, ini = Math.Abs(i * 3) % 8;
            for (int k = 0; k < 8 && mejor < 0; k++)
            {
                int j = (ini + k) % 8; if (j == antes) continue; var (px, py) = Huecos[j]; var z = new Rectangle(a.Left + (a.Width - w) * px / 2, a.Top + (a.Height - h) * py / 2, w, h); z.Inflate(40, 20); if (z.Contains(ra) || Sentado.Visible && Sentado.Ventana.Bounds.IntersectsWith(z)) continue; mejor = j;
            }
            return donde[i] = mejor < 0 ? (antes + 1) % 8 : mejor;
        }
        static bool quieta, jugando; public static LetraEstilo Estilo => deCancion ?? (estilo ??= LeerEstilo());
        /// por dónde va, sin saltitos: YouTube Music lo dice cada segundo y el reproductor a trozos; el reloj del PC rellena y se va corrigiendo poco a poco
        static double Reloj(Cancion c) { int ya = App.Ahora; double dt = Math.Min(1, unchecked(ya - vaT) / 1000.0); vaT = ya; va += c.Suena ? dt : 0; double d = c.Va - va; va = Math.Abs(d) > 0.4 || !c.Suena ? c.Va : va + d * Math.Min(1, dt * 3); return va; }
        public static double Golpes() => PruebaFuente != null ? va * 2 : Musica.Golpes();
        static string Nombre(Cancion c) { var a = Regex.Replace(c.Artista, @"\s+-\s+Topic$", ""); return Limpio(c.Titulo) + (a != "" ? " — " + a : ""); }
        static void Esconder() { if (Ve(capa2)) capa2.Hide(); if (Ve(capa) && !Moviendo) capa.Hide(); vista = int.MinValue; }
        static Capa Capa_() { if (capa == null || capa.IsDisposed) capa = new Capa(); return capa; }

        static async Task Traer(Cancion c)
        {
            var k = c.Clave; Guardada g = null; Di("Buscando la letra de " + Nombre(c) + "…");
            try
            {
                var lrc = c.Ruta != "" ? Path.ChangeExtension(c.Ruta, ".lrc") : ""; g = Abrir(c);
                if (lrc != "" && File.Exists(lrc) && !(g != null && g.Elegida)) { var t = File.ReadAllText(lrc); if (Leer(t).Count > 0) g = new Guardada { Lrc = t, Ajuste = g?.Ajuste ?? 0, Estilo = g?.Estilo }; }
                if (g == null) { double aj = vieja; g = await Buscar(c); g.Ajuste = aj; Guardar(c, g); }
            }
            catch (Exception ex) { if (k == clave) { Di("No he podido buscar la letra: " + (ex is HttpRequestException && Regex.IsMatch(ex.Message, @"\b(4|5)\d\d\b") ? "la web de letras no contesta bien ahora." : Red.Explicar(ex))); await Task.Delay(60000); if (k == clave) pedida = false; } return; }
            if (k != clave) return;   // ya suena otra
            guardada = g; lineas = Leer(g.Lrc); PonerVistas(); deCancion = lineas.Count > 0 ? g.Estilo : null; if (deCancion != null) quieta = false; if (pestana == "cancion" || EstiloPropio) Pestana(); vista = int.MinValue; Di(lineas.Count > 0 ? "Letra puesta: " + Nombre(c) : g.Estado != "" ? g.Estado : "No he encontrado la letra de esta canción."); Refrescar(); RefrescarEntera(); if (App.Aj.LetTraducir) _ = TraducirTodo();
        }
        /// la letra va tarde (+) o se adelanta (-): se recuerda para esa canción
        public static void Ajustar(double seg) { if (guardada == null || lineas.Count == 0 || actual == null) return; guardada.Ajuste = Math.Round(Math.Max(-10, Math.Min(10, guardada.Ajuste + seg)), 2); Guardar(actual, guardada); vista = int.MinValue; Refrescar(); }

        public static void Mover(bool si)
        {
            if (si == Moviendo || si && Estilo.Suelta) return;   // a los lados o por varios sitios va sola
            if (si) { if (Ve(capa2)) capa2.Hide(); var c = Capa_(); c.Coger(true); c.Repintar(); c.Ver(); }
            else { capa.Coger(false); capa.Hide(); vista = int.MinValue; } Refrescar();
        }
        public static void ASuSitio() { App.Aj.LetX = App.Aj.LetY = -1; App.Aj.Guardar(); vista = int.MinValue; if (Moviendo) capa.Repintar(); Refrescar(); }

        /// la ventana transparente. Se dibuja en un mapa con transparencia de verdad (UpdateLayeredWindow): los bordes de las letras salen suaves
        class Capa : Form
        {
            public bool Moviendo; Point? coge; readonly LetraPintor pintor = new LetraPintor(); IntPtr dc, hb, vieja; Bitmap bm; static readonly List<Linea> muestra = new List<Linea> { new Linea { Texto = "Arrástrame a donde quieras" }, new Linea { T = 0.01, Texto = "Aquí saldrá la letra" }, new Linea { T = 9999, Texto = "Doble clic para dejarla aquí" } };
            public Capa()
            {
                FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Letra flotante"; Location = new Point(-5000, 0); Size = new Size(10, 10);
                MouseDown += (s, e) => { if (Moviendo && e.Button == MouseButtons.Left) coge = e.Location; };
                MouseMove += (s, e) => { if (coge is Point p) Location = new Point(Left + e.X - p.X, Top + e.Y - p.Y); };
                MouseUp += (s, e) => { if (coge == null) return; coge = null; Apuntar(); };
                DoubleClick += (s, e) => Mover(false);
            }
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8 | (Moviendo ? 0 : 0x20); return cp; } }   // LAYERED, TOOLWINDOW, NOACTIVATE, TOPMOST y TRANSPARENT (los clics la atraviesan)
            public void Coger(bool si) { Moviendo = si; coge = null; int e = GetWindowLong(Handle, -20); SetWindowLong(Handle, -20, si ? e & ~0x20 : e | 0x20); Cursor = si ? Cursors.SizeAll : Cursors.Default; }
            void Apuntar() { var s = Screen.FromRectangle(Bounds).Bounds; var pr = Screen.PrimaryScreen.Bounds; App.Aj.LetX = (Left + Width / 2.0 - pr.Left) / pr.Width; App.Aj.LetY = (Top + Height / 2.0 - pr.Top) / pr.Height; App.Aj.Guardar(); }
            public void Encima() => SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
            public void Ver() { if (!Visible) { Show(); Repintar(); } }
            public void Repintar() { if (Moviendo) Pintar(muestra, 1, 60); else quieta = false; }
            protected override void Dispose(bool d) { if (d) pintor.Dispose(); Soltar(); base.Dispose(d); }
            void Soltar() { bm?.Dispose(); bm = null; if (dc != IntPtr.Zero) { SelectObject(dc, vieja); DeleteObject(hb); DeleteDC(dc); dc = IntPtr.Zero; } }
            /// el lienzo se guarda de un cuadro a otro (hacerlo nuevo cada vez es lo que más tarda)
            void Lienzo(int w, int h)
            {
                if (bm != null && bm.Width == w && bm.Height == h) return; Soltar(); var bi = new BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 }; dc = CreateCompatibleDC(IntPtr.Zero); hb = CreateDIBSection(dc, ref bi, 0, out var bits, IntPtr.Zero, 0); vieja = SelectObject(dc, hb); bm = new Bitmap(w, h, w * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, bits);
            }
            public void Pintar(IList<Linea> ls, int n, double seg)
            {
                pintor.Sola = false; var e = Moviendo ? Vivo : DeFrase(n); if (coge != null) return; var sc = Screen.PrimaryScreen; float em = (float)(34 * App.K * e.Tam / 100.0); int w = Math.Max(200, sc.Bounds.Width * Math.Max(20, Math.Min(100, e.Ancho)) / 100), h = Math.Min(sc.Bounds.Height, LetraPintor.Alto(e, em)), mas = Moviendo ? 0 : Math.Min(AltoTrad(em), sc.Bounds.Height - h);
                double x = App.Aj.LetX, y = App.Aj.LetY; var pt = x < 0 && y < 0 ? new Point(sc.WorkingArea.Left + (sc.WorkingArea.Width - w) / 2, sc.WorkingArea.Bottom - h - G.Z(4)) : new Point(sc.Bounds.Left + (int)(x * sc.Bounds.Width) - w / 2, sc.Bounds.Top + (int)(y * sc.Bounds.Height) - h / 2);
                // en la pantalla donde la dejó, y siempre dentro
                var wa = Screen.FromPoint(new Point(pt.X + w / 2, pt.Y + h / 2)).Bounds; pt = new Point(Math.Max(wa.Left, Math.Min(pt.X, wa.Right - w)), Math.Max(wa.Top, Math.Min(pt.Y - (x < 0 && y < 0 ? mas : 0), wa.Bottom - h - mas))); Donde = pt; if (PruebaFuera) pt = new Point(-5000, 300);
                Lienzo(w, h + mas); using (var g = Graphics.FromImage(bm))
                {
                    g.Clear(Moviendo ? Color.FromArgb(150, 0, 0, 0) : Color.Transparent); if (Moviendo) using (var pe = new Pen(Tema.TC(255), 2)) g.DrawRectangle(pe, 1, 1, w - 2, h - 2);
                    pintor.Pintar(g, w, h, em, e, ls, n, seg, (App.Ahora & 0xFFFFFFF) / 1000.0, Claro()); if (mas > 0 && n >= 0 && n < ls.Count) PintarTrad(g, ls[n].Texto, w, h, mas, em, e, 0);
                }
                Poner(pt);
            }
            /// una frase suelta, en su ventanita
            public void PintarSola(IList<Linea> ls, Trozo z, double seg, int w, int h, float em, int filas, LetraEstilo e)
            {
                pintor.Sola = true; pintor.Filas = filas; pintor.Lado = z.Lado; pintor.SinSalida = e.Reparto != "lados"; int mas = AltoTrad(em); Lienzo(w, h + mas); using (var g = Graphics.FromImage(bm)) { g.Clear(Color.Transparent); pintor.Pintar(g, w, h, em, e, ls, z.Linea, seg, (App.Ahora & 0xFFFFFFF) / 1000.0, Claro(), z.Sale, z.Apaga); if (mas > 0 && z.Sale < 0 && z.Apaga > 0.99) PintarTrad(g, ls[z.Linea].Texto, w, h, mas, em, e, z.Lado); }
                var pt = z.Donde; pt.Y = Math.Min(pt.Y, Screen.PrimaryScreen.Bounds.Bottom - h - mas); Donde = pt; Poner(PruebaFuera ? new Point(pt.X - 9000, pt.Y) : pt);
            }
            public Point Donde;
            public Bitmap Ultima => bm == null ? null : new Bitmap(bm);
            void Poner(Point pt)
            {
                var t = new SIZE { cx = bm.Width, cy = bm.Height }; var o = new POINT(); var p = new POINT { x = pt.X, y = pt.Y }; var m = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 }; UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref t, dc, ref o, 0, ref m, 2);
            }
        }
        /// el color de la skin, aclarado hasta que se lea sobre cualquier cosa
        static Color Claro() { var c = Tema.TC(255); while (c.GetBrightness() < 0.72f) c = Color.FromArgb(Math.Min(255, c.R + 12), Math.Min(255, c.G + 12), Math.Min(255, c.B + 12)); return c; }
        public static Bitmap PruebaImagen => capa?.Ultima;
        /// para las pruebas: lo que habría ahora mismo en la pantalla, a su tamaño
        public static Bitmap PruebaPantalla() { var a = Screen.PrimaryScreen.Bounds; var b = new Bitmap(a.Width, a.Height); using (var g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(50, 70, 100)); foreach (var c in new[] { capa, capa2 }) if (Ve(c)) using (var u = c.Ultima) g.DrawImage(u, c.Donde); } return b; }
        public static List<Point> PruebaDonde => new[] { capa, capa2 }.Where(Ve).Select(c => c.Donde).ToList();

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER b, uint u, out IntPtr bits, IntPtr s, uint o);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT p, ref SIZE s, IntPtr src, ref POINT ps, int key, ref BLENDFUNCTION b, int fl);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr tras, int x, int y, int w, int a, uint fl);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr h, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);

    }
}
