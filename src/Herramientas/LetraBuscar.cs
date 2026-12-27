// =====================================================================
//  BUSCAR LA LETRA (27/12/2026, el usuario: «que reconozca más canciones»). Sale de Letra.cs.
//  Los títulos de YouTube vienen de mil maneras («Artista - Canción», «Canción / Artista», «【JUEGO】Canción【Canal】», artista y título cambiados, versiones de otro):
//  Lecturas() da todas las formas razonables de leerlo, la más segura primero, y Nota() dice cuánto se parece cada letra que ofrece LRCLIB.
//  Reglas: solo vale si dura lo mismo (4 s); sin que cuadre el artista hace falta un título poco común y que dure casi igual (Rara). Mejor sin letra que con la de otra.
//  Si solo hay texto sin tiempos, o la de otra versión, se guarda en Guardada.Texto: con eso LetraOido.cs la coloca escuchando la canción.
//  A lrclib.net va lo mismo de siempre (título, artista y duración), solo que hasta 6 veces, y para en cuanto la encuentra.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Exe
{
    public static partial class Letra
    {
        /// una forma de leer lo que suena. Fijo = el artista es de fiar; si no, puede ser el nombre del canal
        public class Lectura { public string Ti = "", Ar = ""; public bool Fijo; public override string ToString() => Ti + "|" + Ar; }
        const string Paja = @"official|oficial|lyrics?|letra|videoclip|video|v[ií]deo|audio|visuali[sz]er|music|\bmv\b|\bm/v\b|\bhd\b|\bhq\b|\b4k\b";
        static string SinCanal(string a) => Regex.Replace(Regex.Replace((a ?? "").Trim(), @"\s+-\s+Topic$|VEVO$|\s+Official$|\s+Oficial$", "", RegexOptions.IgnoreCase), @"\s+", " ").Trim();
        /// el título pelado: sin (Cover), (Extended…), [From…], ni nada entre 【 】
        static string MasLimpio(string t)
        {
            var r = Regex.Replace(Limpio(t), @"【[^】]*】", " "); r = Regex.Replace(r, @"[\(\[][^\)\]]*(\bcover\b|versi[oó]n|\bversion\b|extended|\bmix\b|\bedit\b|\bfrom\b|soundtrack|\bost\b|\bscore\b|demo|karaoke|slowed|sped up|nightcore|m[uú]sica|music)[^\)\]]*[\)\]]", " ", RegexOptions.IgnoreCase);
            r = Regex.Replace(r, @"\s+", " ").Trim(' ', '-', '|', '/', '–', '—'); return r == "" ? Limpio(t) : r;
        }
        static IEnumerable<string> Artistas(string a) => Regex.Split(a ?? "", @"\s*[,;/、]\s*|\s+(?:y|e|&|x|×|and|con|feat\.?|ft\.?|vs\.?)\s+", RegexOptions.IgnoreCase).Select(x => x.Trim()).Where(x => x != "");
        public static List<Lectura> Lecturas(string titulo, string artista)
        {
            var r = new List<Lectura>(); void Mas(string ti, string ar, bool fijo) { ti = (ti ?? "").Trim(); ar = (ar ?? "").Trim(); if (Pedido.Plano(ti) == "" || r.Any(x => Pedido.Plano(x.Ti) == Pedido.Plano(ti) && Pedido.Plano(x.Ar) == Pedido.Plano(ar))) return; r.Add(new Lectura { Ti = ti, Ar = ar, Fijo = fijo }); }
            string t = Limpio(titulo), a = SinCanal(artista), m = MasLimpio(titulo);
            // el «título» es solo «official lyric video»: la canción está en el sitio del artista
            if (Regex.IsMatch(titulo ?? "", @"(official|oficial|lyrics?)\W+(\w+\W+)?(video|v[ií]deo|audio)\W*$", RegexOptions.IgnoreCase) && !Regex.IsMatch(titulo, @"[\(\[【|]| - ") && a != "") { Mas(a, Regex.Replace(titulo, Paja, " ", RegexOptions.IgnoreCase).Trim(), false); Mas(a, "", false); }
            var pa = Regex.Split(m, @"\s+[-–—|]\s+|\s+/\s+|\s*／\s*|\s*｜\s*").Select(x => x.Trim()).Where(x => x != "").ToList();
            if (pa.Count >= 2)
            {   // «Artista - Canción» casi siempre, pero a veces es «Canción - Artista» o el guion es del título
                string i = pa[0], d = pa[1]; bool propio = Parecido(i, a) || Artistas(a).Any(x => Parecido(x, i)); if (!propio) Mas(m, a, true); Mas(MasLimpio(d), i, true); if (Parecido(d, a)) Mas(i, a, true); Mas(i, a, true); Mas(MasLimpio(d), a, true); Mas(i, d, false);
            }
            else { Mas(t, a, true); Mas(m, a, true); }
            var co = Regex.Match(titulo ?? "", "[「『“\"]([^」』”\"]{2,})[」』”\"]"); if (co.Success) Mas(co.Groups[1].Value, a, true);
            return r;
        }
        static bool Otras(string t) => Regex.IsMatch(t ?? "", @"\b(instrumental|live|en vivo|en directo|acoustic|ac[uú]stic[ao]|remix|slowed|sped up|nightcore|cover|demo|karaoke|paused)\b", RegexOptions.IgnoreCase);
        static bool Latino(string t) => Pedido.Plano(t).Any(ch => ch < 0x250 && char.IsLetter(ch));
        /// cuánto se aleja una letra de lo que suena, contado en segundos: 0 = clavada; 99 = no es. solo = el título cuadra pero el artista no
        static double Nota(Lectura q, string ti, string ar, double dif, string original, out bool solo)
        {
            solo = false; string a = Pedido.Plano(MasLimpio(ti)), b = Pedido.Plano(q.Ti); bool igual = a == b || a.Replace(" ", "") == b.Replace(" ", ""), arOk = q.Ar != "" && (Parecido(ar, q.Ar) || Artistas(q.Ar).Any(x => Artistas(ar).Any(y => Parecido(x, y) || Pedido.Plano(x) == Pedido.Plano(y))));
            if (!igual && ti.Contains(" - ")) igual = ti.Split(new[] { " - " }, StringSplitOptions.None).Any(x => Pedido.Plano(MasLimpio(x)) == b);
            double n = dif + (Otras(ti) != Otras(original) ? 1.5 : 0);
            if (!igual && !Parecido(a, b)) return arOk && q.Fijo && dif <= 2.6 && a != "" && Latino(a) != Latino(b) ? n + 1.5 : 99;   // «きゅうくらりん» y «Kyu-kurarin» son la misma: mismo artista y dura igual
            if (!igual) n += 1.5; if (arOk) return n; solo = true; return igual && dif <= 2.6 ? n + 2 : 99;
        }
        /// un título que no tienen cuatro canciones distintas: solo así vale sin que cuadre el artista
        static bool Rara(string ti, List<string> artistas) => Pedido.Plano(ti).Length >= 5 && artistas.Select(x => Pedido.Plano(Artistas(x).FirstOrDefault() ?? "")).Distinct().Count() <= 3;

        class Busca
        {
            public Cancion C; public double Mejor = 99; public string Lrc; public bool Otra, Instrumental; public string Texto = ""; double textoN = 1e9;
            public void Mira(object[] l, Lectura q)
            {
                var ds = (l ?? new object[0]).Select(D.Dic).Where(d => d != null).ToList(); string S(Dictionary<string, object> d, string k) => D.Str(D.Get(d, k)) ?? ""; var mismo = ds.Where(d => Parecido(MasLimpio(S(d, "trackName")), q.Ti)).Select(d => S(d, "artistName")).ToList(); bool rara = Rara(q.Ti, mismo) && !ds.Any(d => Nota(q, S(d, "trackName"), S(d, "artistName"), 0, C.Titulo, out bool so) < 99 && !so);   // si está la del artista bueno, la de otro no vale aunque dure más parecido
                foreach (var d in ds)
                {
                    double dif = Math.Abs(Num(D.Get(d, "duration")) - C.Dura), n = Nota(q, S(d, "trackName"), S(d, "artistName"), dif, C.Titulo, out bool solo); string s = S(d, "syncedLyrics"), pl = S(d, "plainLyrics");
                    if (n < 99 && (!solo || rara) && dif <= 4.01 && s != "") { var pa = DePalabras(S(d, "lyricsfile")); if (pa == null) n += 0.6; if (n < Mejor) { Mejor = n; Lrc = pa ?? s; } continue; }
                    // no vale por tiempos, pero el texto sirve para colocarla escuchando
                    double te = Nota(q, S(d, "trackName"), S(d, "artistName"), 0, C.Titulo, out solo) + dif / 20; if (te > 50 || solo && !rara) continue; if (s != "") Otra = true; if (pl == "" && s != "") pl = string.Join("\n", Leer(s).Select(x => x.Texto)); if (pl != "" && te < textoN) { textoN = te; Texto = pl; }
                }
            }
        }
        public static async Task<Guardada> Buscar(Cancion c)
        {
            if (Regex.IsMatch(c.Titulo ?? "", @"[\(\[\-–|]\s*(official\s+)?instrumental\b", RegexOptions.IgnoreCase)) return new Guardada { Estado = "Es la versión instrumental: no tiene letra." };
            var le = Lecturas(c.Titulo, c.Artista); var b = new Busca { C = c }; if (le.Count == 0) return new Guardada { Estado = "No he encontrado la letra de esta canción." }; string U(string x) => Uri.EscapeDataString(x); int van = 0;
            foreach (var q in le.Where(x => x.Fijo && x.Ar != "").Take(2))
            {
                var d = D.Dic(await Pedir("/api/get?track_name=" + U(q.Ti) + "&artist_name=" + U(q.Ar) + "&duration=" + Math.Round(c.Dura).ToString(CultureInfo.InvariantCulture))); van++; if (d == null) continue;
                var s = D.Str(D.Get(d, "syncedLyrics")) ?? ""; if (s != "") return new Guardada { Lrc = DePalabras(D.Str(D.Get(d, "lyricsfile"))) ?? s }; b.Instrumental |= D.Get(d, "instrumental") is bool i && i; if (b.Texto == "") b.Texto = D.Str(D.Get(d, "plainLyrics")) ?? "";
            }
            foreach (var q in le)
            {
                if (van >= 6) break; var ar = Artistas(q.Ar).FirstOrDefault() ?? ""; van++; b.Mira(await Pedir("/api/search?track_name=" + U(q.Ti) + (ar != "" ? "&artist_name=" + U(ar) : "")) as object[], q); if (b.Lrc != null) break;
                if (van >= 6) break; van++; b.Mira(await Pedir("/api/search?q=" + U((q.Ti + " " + ar).Trim())) as object[], q); if (b.Lrc != null) break;
            }
            // a la desesperada: solo el título, por si el artista está escrito de otra forma
            if (b.Lrc == null && van <= 6 && Pedido.Plano(le[0].Ti).Length >= 5 && le[0].Ar != "") b.Mira(await Pedir("/api/search?q=" + U(le[0].Ti)) as object[], le[0]);
            if (b.Lrc != null) return new Guardada { Lrc = b.Lrc };
            bool ins = b.Instrumental && b.Texto == ""; return new Guardada { Texto = ins ? "" : b.Texto, Estado = ins ? "Esta canción no tiene letra: es instrumental." : b.Otra ? "Hay letra, pero de otra versión que dura distinto: iría a destiempo." : b.Texto != "" ? "Hay letra, pero sin tiempos." : "No he encontrado la letra de esta canción." };
        }
    }
}
