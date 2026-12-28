// DE ESPAÑOL ESCRITO A SONIDOS (28/12/2026; lo usan las voces naturales de Nucleo\VozLee.cs). Kokoro no lee letras: lee símbolos del alfabeto fonético, como los que da espeak-ng con «es».
//   Normal(texto) = lo que se diría: números, horas, dinero, abreviaturas de chat («tqm», «xq»), siglas, enlaces y emojis fuera. También les viene bien a las voces de Windows.
//   De(texto) = los sonidos: ˈ delante de la vocal con acento, β ð ɣ suaves entre vocales, r fuerte y ɾ floja, ʝ para ll e y. Castellano de España (θ).
//   Palabras inglesas que se dicen mucho jugando: a mano en Raras. Lo demás se lee como está escrito.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Exe
{
    public static class Fonemas
    {
        // ---------- los números ----------
        static readonly string[] uno = "cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce trece catorce quince dieciséis diecisiete dieciocho diecinueve veinte veintiuno veintidós veintitrés veinticuatro veinticinco veintiséis veintisiete veintiocho veintinueve".Split(' '), dec = "x x x treinta cuarenta cincuenta sesenta setenta ochenta noventa".Split(' '), cen = "x ciento doscientos trescientos cuatrocientos quinientos seiscientos setecientos ochocientos novecientos".Split(' ');
        public static string Numero(long n)
        {
            if (n < 0) return "menos " + Numero(-n); if (n < 30) return uno[n]; if (n < 100) return dec[n / 10] + (n % 10 == 0 ? "" : " y " + uno[n % 10]); if (n == 100) return "cien"; if (n < 1000) return cen[n / 100] + (n % 100 == 0 ? "" : " " + Numero(n % 100));
            if (n < 1000000) return (n / 1000 == 1 ? "mil" : Corto(n / 1000) + " mil") + (n % 1000 == 0 ? "" : " " + Numero(n % 1000)); if (n < 1000000000000L) return (n / 1000000 == 1 ? "un millón" : Corto(n / 1000000) + " millones") + (n % 1000000 == 0 ? "" : " " + Numero(n % 1000000)); return string.Join(" ", n.ToString().Select(c => uno[c - '0']));
        }
        /// delante de un nombre: «veintiún mil», «treinta y un euros»
        static string Corto(long n) { var t = Numero(n); return t.EndsWith("veintiuno") ? t.Substring(0, t.Length - 9) + "veintiún" : t.EndsWith("uno") ? t.Substring(0, t.Length - 1) : t; }
        static string Cifras(string s, bool corto = false) { s = s.Replace(".", ""); if (s.Length > 12 || s.Length > 1 && s[0] == '0') return string.Join(" ", s.Select(c => uno[c - '0'])); var n = long.Parse(s); return corto ? Corto(n) : Numero(n); }

        // ---------- lo que se escribe de una forma y se dice de otra ----------
        static readonly Dictionary<string, string> chat = new Dictionary<string, string>
        {
            ["q"] = "que", ["k"] = "que", ["ke"] = "que", ["xq"] = "porque", ["pq"] = "porque", ["porq"] = "porque", ["xk"] = "porque", ["x"] = "por", ["d"] = "de", ["tb"] = "también", ["tmb"] = "también", ["tbn"] = "también", ["bn"] = "bien", ["msj"] = "mensaje", ["tqm"] = "te quiero mucho", ["tkm"] = "te quiero mucho", ["finde"] = "finde", ["ntp"] = "no te preocupes", ["npi"] = "ni idea", ["vdd"] = "verdad", ["dnd"] = "dónde", ["cmo"] = "cómo", ["pls"] = "por favor", ["plis"] = "por favor", ["xfa"] = "porfa", ["grax"] = "gracias", ["salu2"] = "saludos", ["ns"] = "no sé", ["nc"] = "no sé", ["mñn"] = "mañana", ["hrs"] = "horas", ["min"] = "minutos", ["seg"] = "segundos", ["sr"] = "señor", ["sra"] = "señora", ["dr"] = "doctor", ["dra"] = "doctora", ["etc"] = "etcétera", ["ej"] = "ejemplo", ["pág"] = "página", ["vs"] = "contra", ["km"] = "kilómetros", ["kg"] = "kilos", ["gb"] = "gigas", ["mb"] = "megas", ["tb."] = "teras",
            ["gg"] = "gigi", ["wp"] = "bien jugado", ["ggwp"] = "gigi, bien jugado", ["ez"] = "isi", ["afk"] = "a efe ca", ["brb"] = "ahora vuelvo", ["ok"] = "okey", ["okay"] = "okey", ["lol"] = "lol", ["xd"] = "equis de", ["pc"] = "pecé", ["tv"] = "tele", ["fps"] = "efe pe eses", ["npc"] = "ene pe ce", ["pvp"] = "pe uve pe", ["dj"] = "diyei", ["usb"] = "u ese be", ["wifi"] = "guifi", ["wi-fi"] = "guifi", ["omg"] = "o eme ge", ["wtf"] = "pero qué", ["idk"] = "ni idea", ["hp"] = "vida", ["xp"] = "experiencia", ["lvl"] = "nivel"
        };
        static readonly HashSet<string> soloChat = new HashSet<string>("q k ke xq pq porq xk x d tb tmb tbn bn msj tqm tkm ntp npi vdd".Split(' '));
        /// «q tb xq» enteras y nada más (para traducir: «gg» se queda como está)
        public static string Abrevia(string t) => Regex.Replace(t ?? "", @"[\p{L}]+", m => soloChat.Contains(m.Value.ToLowerInvariant()) && !(m.Value.Length == 1 && char.IsUpper(m.Value[0])) && chat.TryGetValue(m.Value.ToLowerInvariant(), out var d) ? d : m.Value);
        static readonly Dictionary<char, string> letra = new Dictionary<char, string> { ['a'] = "a", ['b'] = "be", ['c'] = "ce", ['d'] = "de", ['e'] = "e", ['f'] = "efe", ['g'] = "ge", ['h'] = "hache", ['i'] = "i", ['j'] = "jota", ['k'] = "ca", ['l'] = "ele", ['m'] = "eme", ['n'] = "ene", ['ñ'] = "eñe", ['o'] = "o", ['p'] = "pe", ['q'] = "cu", ['r'] = "erre", ['s'] = "ese", ['t'] = "te", ['u'] = "u", ['v'] = "uve", ['w'] = "uve doble", ['x'] = "equis", ['y'] = "i griega", ['z'] = "zeta" };
        static readonly Regex vocal = new Regex("[aeiouáéíóúüy]", RegexOptions.IgnoreCase); static readonly CultureInfo es = new CultureInfo("es-ES");
        /// lo que se diría de verdad, en letras
        public static string Normal(string t)
        {
            t = (t ?? "").Replace('\u00A0', ' ').Replace("\r", "").Replace("’", "'"); t = Regex.Replace(t, @"https?://\S+|www\.\S+", " un enlace "); t = Regex.Replace(t, @"[\w.+-]+@[\w-]+\.[\w.]+", " un correo "); t = Regex.Replace(t, @"c00l(gui|kidd)", m => "cul " + (m.Groups[1].Value.ToLower() == "gui" ? "gui" : "quid"), RegexOptions.IgnoreCase); t = Regex.Replace(t, @"\b([13])er(?=\s)", m => m.Groups[1].Value == "1" ? "primer" : "tercer"); t = Regex.Replace(t, @"<3", " corazón "); t = Regex.Replace(t, @"[:;=xX][-']?[)(DPpOo3]+(?=\s|$)", " ");
            t = Regex.Replace(t, @"\b([01]?\d|2[0-3])[:.]([0-5]\d)\s*h?\b(?!\s*(€|euros?|%|\$|\d|[.,]\d))(?=[^\d]|$)", m => m.Value.Contains(":") || m.Value.Contains("h") ? Hora(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)) : m.Value); t = Regex.Replace(t, @"\b(\d{1,2})/(\d{1,2})(?:/(\d{2,4}))?\b", m => { int d = int.Parse(m.Groups[1].Value), me = int.Parse(m.Groups[2].Value); return d < 1 || d > 31 || me < 1 || me > 12 ? Numero(d) + " de " + Numero(me) : Numero(d) + " de " + es.DateTimeFormat.GetMonthName(me) + (m.Groups[3].Success ? " de " + Numero(long.Parse(m.Groups[3].Value.Length == 2 ? "20" + m.Groups[3].Value : m.Groups[3].Value)) : ""); });
            t = RegexReplace(t, @"(-)?(\d{1,3}(?:\.\d{3})+|\d+)(?:[,.](\d+))?(?:\s*(€|\$|%|euros?|ª|º|°C?|GB|MB|TB|km|kg|FPS|h\b))?(?=(\s+\p{L}+)?)", m =>
            {
                var e = m.Groups[2].Value; var c = m.Groups[3].Value; var u = m.Groups[4].Value; string s = m.Groups[1].Success && (m.Index == 0 || !char.IsLetterOrDigit(t_[m.Index - 1])) ? "menos " : m.Groups[1].Success ? " " : ""; bool sig = m.Groups[5].Success; if (u == "ª" || u == "º") { int n = e.Length < 3 ? int.Parse(e) : 0; string[] o = "cero primer segund tercer cuart quint sext séptim octav noven décim".Split(' '); if (n > 0 && n < 11) return s + (u == "º" && sig && m.Groups[5].Length > 4 && (n == 1 || n == 3) ? o[n] : o[n] + (u == "ª" ? "a" : "o")) + " "; return s + Cifras(e) + " "; }
                if ((u == "€" || u.StartsWith("euro") || u == "$") && c.Length == 2) return s + Cifras(e, true) + (u == "$" ? " dólares" : e == "1" ? " euro" : " euros") + (int.Parse(c) == 0 ? "" : " con " + Cifras(c.TrimStart('0') == "" ? "0" : c.TrimStart('0'))) + " "; var n0 = Cifras(e, u != "" && u != "%" || sig && c == ""); if (c != "") n0 += " coma " + Cifras(c); bool un = e == "1" && c == "";
                string nom = u == "€" || u.StartsWith("euro") ? un ? " euro" : " euros" : u == "$" ? un ? " dólar" : " dólares" : u == "%" ? " por ciento" : u.StartsWith("°") ? un ? " grado" : " grados" : u == "GB" ? un ? " giga" : " gigas" : u == "MB" ? un ? " mega" : " megas" : u == "TB" ? un ? " tera" : " teras" : u == "km" ? un ? " kilómetro" : " kilómetros" : u == "kg" ? un ? " kilo" : " kilos" : u == "FPS" ? " efe pe eses" : u == "h" ? un ? " hora" : " horas" : ""; var de = m.Groups[5].Value.ToLowerInvariant(); if (nom.StartsWith(" hora") || nom == "" && c == "" && (de.EndsWith("as") && !de.EndsWith("ías") && de != " más" || e == "1" && de.EndsWith("a") && !Regex.IsMatch(de, "^ (día|problema|mapa|tema|sistema|programa|planeta|idioma)$"))) { n0 = n0.Replace("cientos", "cientas").Replace("quinientos", "quinientas"); if (n0.EndsWith("ún")) n0 = n0.Substring(0, n0.Length - 2) + "una"; else if (n0.EndsWith("un")) n0 += "a"; } if (n0.EndsWith("millón") || n0.EndsWith("millones")) { if (nom != "" && nom != " por ciento") nom = " de" + nom; else if (de != "" && c == "") nom = " de"; } return s + n0 + nom + " ";
            }); t = t.Replace("&", " y ").Replace("+", " más ").Replace("=", " igual a ").Replace("@", " arroba ").Replace("#", " ").Replace("*", " ").Replace("_", " ").Replace("~", " ").Replace("|", ", ").Replace("/", " ");
            t = Regex.Replace(t, @"[\p{L}][\p{L}\-']*", m => Palabra(m.Value)); var sb = new StringBuilder(); foreach (var c in t) sb.Append(char.IsLetter(c) || char.IsWhiteSpace(c) || ".,;:!?¿¡()«»\"-…'".IndexOf(c) >= 0 ? c : ' '); t = Regex.Replace(sb.ToString(), @"[ \t]+", " "); t = Regex.Replace(t, @" +([.,;:!?)])", "$1"); return t.Trim();
        }
        static string t_ = ""; static string RegexReplace(string t, string p, MatchEvaluator f) { t_ = t; return Regex.Replace(t, p, f, RegexOptions.IgnoreCase); }
        static string Hora(int h, int m) { string Hs(int x) => x == 1 ? "una" : x == 21 ? "veintiuna" : Numero(x); return " " + Hs(h) + (m == 0 ? " en punto" : m == 15 ? " y cuarto" : m == 30 ? " y media" : " y " + Numero(m)) + " "; }
        static string Palabra(string p)
        {
            var m = p.ToLowerInvariant(); if (chat.TryGetValue(m, out var d)) return d; if (Regex.IsMatch(m, @"^(?:j[aeiou]){3,}j?$|^(?:h[ae]){3,}h?$")) return "jajaja"; if (Regex.IsMatch(m, @"^x+d+$")) return "equis de"; m = Regex.Replace(m, @"(\p{L})\1{2,}", "$1");
            if (p.Length > 1 && p.Length < 6 && p == p.ToUpperInvariant() && (!vocal.IsMatch(p) || p.Length < 4 && Regex.IsMatch(p, "^[^AEIOUÁÉÍÓÚ]{2}|[^AEIOUÁÉÍÓÚNSLRDZ]$"))) return string.Join(" ", m.Select(c => letra.TryGetValue(c, out var l) ? l : c + "")); if (m.Length > 1 && m.Length < 6 && !vocal.IsMatch(m)) return string.Join(" ", m.Select(c => letra.TryGetValue(c, out var l) ? l : c + "")); return m;
        }

        // ---------- los sonidos ----------
        /// inglesas que se dicen a la inglesa (ya en sonidos)
        static readonly Dictionary<string, string> Raras = new Dictionary<string, string>
        {
            ["minecraft"] = "mˈaɪŋkɾaft", ["discord"] = "dˈiskoɾd", ["youtube"] = "ʝutˈuβ", ["twitch"] = "twˈiʧ", ["steam"] = "estˈim", ["spotify"] = "espˈotifaɪ", ["roblox"] = "rˈoβloks", ["game"] = "ɡˈeɪm", ["gameplay"] = "ɡˈeɪmpleɪ", ["gaming"] = "ɡˈeɪmin", ["online"] = "onlˈaɪn", ["offline"] = "oflˈaɪn", ["stream"] = "estɾˈim", ["streaming"] = "estɾˈimin", ["streamer"] = "estɾˈimeɾ", ["boss"] = "bˈos", ["bug"] = "bˈaɡ", ["like"] = "lˈaɪk", ["skin"] = "eskˈin", ["skins"] = "eskˈins", ["loot"] = "lˈut", ["noob"] = "nˈuβ", ["level"] = "lˈeβel", ["play"] = "plˈeɪ", ["next"] = "nˈekst", ["server"] = "sˈeɾβeɾ", ["shooter"] = "ʃˈuteɾ", ["show"] = "ʧˈow", ["heal"] = "xˈil", ["team"] = "tˈim", ["mouse"] = "mˈaws", ["windows"] = "wˈindows", ["google"] = "ɡˈuɡel", ["whatsapp"] = "wˈatsap", ["okey"] = "okˈeɪ", ["hey"] = "ˈeɪ", ["bye"] = "bˈaɪ", ["sorry"] = "sˈori", ["nice"] = "nˈaɪs", ["cool"] = "kˈul", ["cul"] = "kˈul", ["let's"] = "lˈets", ["go"] = "ɡˈow", ["rush"] = "rˈaʃ", ["spawn"] = "espˈawn", ["respawn"] = "respˈawn", ["lag"] = "lˈaɡ", ["ping"] = "pˈiŋ", ["mods"] = "mˈods", ["mod"] = "mˈod", ["chat"] = "ʧˈat", ["fortnite"] = "fˈoɾtnaɪt", ["valorant"] = "bˈaloɾant", ["isi"] = "ˈisi", ["muy"] = "mwˈi", ["gigi"] = "ʝˈi ʝˈi"
        };
        /// sin acento propio: se pegan a la siguiente
        static readonly HashSet<string> flojas = new HashSet<string>("el la los las un una unos unas de del al a en con por para sin sobre y e o u ni que si pero mas mi tu su mis tus sus me te se le lo les nos os como cuando donde porque pues muy".Split(' ').Except(new[] { "muy", "un", "una" }));
        public static string De(string texto)
        {
            var o = new StringBuilder(); bool pausa = true; char antes = ' '; foreach (Match m in Regex.Matches(Normal(texto).ToLowerInvariant(), @"[\p{L}']+|[.,;:!?…\n]+|[()«»""\-¿¡]"))
            {
                var t = m.Value; if (!char.IsLetter(t[0])) { char c = t.IndexOf('?') >= 0 ? '?' : t.IndexOf('!') >= 0 ? '!' : t.IndexOf('…') >= 0 || t.StartsWith("...") ? '…' : t.IndexOfAny(new[] { '.', '\n' }) >= 0 ? '.' : t[0] == ';' || t[0] == ':' || t[0] == ',' ? t[0] : t[0] == '(' || t[0] == ')' || t[0] == '-' && m.Index > 0 ? ',' : ' '; if (c != ' ' && o.Length > 0 && ",.;:!?…".IndexOf(o[o.Length - 1]) < 0) { o.Append(c); pausa = true; antes = ' '; } continue; }
                if (o.Length > 0) o.Append(' '); var s = Raras.TryGetValue(t, out var r) ? r : Una(t.Replace("'", ""), pausa, antes); o.Append(s); pausa = false; antes = s.Length > 0 ? s[s.Length - 1] : ' ';
            }
            return o.ToString();
        }
        static bool V(char c) => "aeiouáéíóúü".IndexOf(c) >= 0; static bool Fuerte(char c) => "aeoáéóíú".IndexOf(c) >= 0; static char Sin(char c) { int i = "áéíóúü".IndexOf(c); return i < 0 ? c : "aeiouu"[i]; }
        /// una palabra. pausa = viene de un silencio; antes = el último sonido de la de antes
        static string Una(string p, bool pausa, char antes)
        {
            if (p == "y") return "i"; p = p.Replace("ph", "f").Replace("w", "gu"); p = Regex.Replace(p, "gu(?=u)", "g"); int n = p.Length; var nuc = new List<int>(); // las sílabas: dónde está la vocal de cada una
            bool Glide(int i) => "iuü".IndexOf(p[i]) >= 0 && (i + 1 < n && V(p[i + 1]) && (Fuerte(p[i + 1]) || i + 2 >= n || !V(p[i + 2])) && Sin(p[i]) != Sin(p[i + 1]) || i > 0 && V(p[i - 1]) && Fuerte(p[i - 1]) && "íú".IndexOf(p[i - 1]) < 0);
            bool Muda(int i) => p[i] == 'u' && i > 0 && (p[i - 1] == 'q' || p[i - 1] == 'g') && i + 1 < n && "eiéí".IndexOf(p[i + 1]) >= 0; bool Fin(int i) => p[i] == 'y' && i == n - 1;
            for (int i = 0; i < n; i++) if (V(p[i]) && !Muda(i) && !Glide(i)) nuc.Add(i); if (nuc.Count == 0) for (int i = 0; i < n; i++) if (V(p[i]) && !Muda(i)) { nuc.Add(i); break; }
            int ac = -1; for (int i = 0; i < n; i++) if ("áéíóú".IndexOf(p[i]) >= 0) ac = i; if (ac < 0 && nuc.Count > 0 && !flojas.Contains(p)) ac = nuc.Count == 1 ? nuc[0] : V(p[n - 1]) || (p[n - 1] == 'n' || p[n - 1] == 's') && V(p[n - 2]) ? nuc[nuc.Count - 2] : nuc[nuc.Count - 1]; if (ac >= 0 && nuc.Count > 3 && p.EndsWith("mente") && p.Length > 7 && !p.Any(c => "áéíóú".IndexOf(c) >= 0)) ac = nuc[nuc.Count - 2];
            var o = new StringBuilder(); char U() => o.Length > 0 ? o[o.Length - 1] : pausa ? ' ' : antes == ' ' ? 'a' : antes; for (int i = 0; i < n; i++)
            {
                char c = p[i], s = i + 1 < n ? p[i + 1] : ' ', u = U(); bool blando = "eiéí".IndexOf(s) >= 0; if (V(c))
                {
                    if (Muda(i)) continue; if (i == ac) o.Append('ˈ'); if (nuc.Contains(i) || i == ac) { o.Append(Sin(c)); continue; } bool tras = i > 0 && V(p[i - 1]) && !Muda(i - 1) && nuc.Contains(i - 1); o.Append(Sin(c) == 'i' ? tras ? 'ɪ' : 'j' : tras ? 'ʊ' : 'w'); continue;
                }
                switch (c)
                {
                    case 'b': case 'v': o.Append(u == ' ' || "mnŋ".IndexOf(u) >= 0 ? 'b' : 'β'); break;
                    case 'd': o.Append(u == ' ' || "nŋl".IndexOf(u) >= 0 ? 'd' : 'ð'); break;
                    case 'g': o.Append(blando ? 'x' : u == ' ' || "nŋm".IndexOf(u) >= 0 ? 'ɡ' : 'ɣ'); break;
                    case 'c': if (s == 'h') { o.Append('ʧ'); i++; } else o.Append(blando ? 'θ' : 'k'); if (s == 'c' && i + 2 < n && "eiéí".IndexOf(p[i + 2]) < 0) i++; break;
                    case 'q': o.Append('k'); if (s == 'u' && i + 2 < n && "eiéí".IndexOf(p[i + 2]) < 0) { } break; case 'k': o.Append('k'); break; case 'z': o.Append('θ'); break; case 'j': o.Append('x'); break; case 'ñ': o.Append('ɲ'); break; case 'ç': o.Append('s'); break;
                    case 'h': if (s == 'u' && i + 2 < n && V(p[i + 2])) o.Append('ɣ'); break;
                    case 'l': if (s == 'l') { if (i + 2 < n) { o.Append('ʝ'); } else o.Append('l'); i++; } else o.Append('l'); break;
                    case 'y': if (Fin(i)) o.Append(i > 0 && V(p[i - 1]) ? 'ɪ' : 'i'); else if (i + 1 < n && !V(s)) o.Append('i'); else o.Append('ʝ'); break;
                    case 'r': if (s == 'r') { o.Append('r'); i++; } else o.Append(i == 0 || "nls".IndexOf(p[i - 1]) >= 0 ? 'r' : 'ɾ'); break;
                    case 'n': o.Append("cgkqj".IndexOf(s) >= 0 && !(s == 'c' && i + 2 < n && ("eiéíh".IndexOf(p[i + 2]) >= 0)) ? 'ŋ' : "bvp".IndexOf(s) >= 0 ? 'm' : 'n'); break;
                    case 'x': o.Append(i == 0 ? "s" : "ks"); break; case 't': o.Append('t'); if (s == 'z') { o.Append('s'); i++; } break; case 's': if (s == 'h') { o.Append('ʃ'); i++; } else if (i == 0 && s != ' ' && !V(s) && "hyc".IndexOf(s) < 0) o.Append("es"); else o.Append('s'); break;
                    default: if (c >= 'a' && c <= 'z') o.Append(c); break;
                }
            }
            return o.ToString();
        }
    }
}
