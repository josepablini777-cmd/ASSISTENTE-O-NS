// =====================================================================
//  PEDIDO: entender bien lo que se pide hablando, sin IA (la IA elige la acción en Obedecer.cs; aquí se repasa lo que ha elegido).
//  - Música: qué palabras importan de verdad (Fuertes), qué dice que NO quiere («el de coolkid, no el de 1x») y cuál se pidió hace un momento,
//    para que una corrección se junte con lo de antes en vez de buscar solo «coolkid».
//  - Skins: el nombre que sale en la frase aunque la IA coja otra palabra, y un nombre a secas («coolgui»).
//  Todo se compara en «plano»: sin acentos, sin signos y con 0=o, 1=i, 3=e, 4=a (así c00lkidd, C00lKid y coolkid son lo mismo).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Exe
{
    public static class Pedido
    {
        public static string Plano(string t)
        {
            var sb = new StringBuilder(); foreach (var c in Voz.Limpia(t).Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            return Regex.Replace(Regex.Replace(sb.ToString(), @" {2,}", " ").Trim(), @"cool ?kidd?", "coolkid");
        }
        static readonly HashSet<string> Flojas = new HashSet<string>("tema temas cancion canciones musica ost soundtrack de del la el lo los las un una unos en con por para que se me te mi tu su al the of and theme song music persecucion chase algo alguna alguno version original oficial official banda sonora juego letra ese esa este esta otra otro".Split(' '));

        // ---------- la música que se busca ----------
        public class Musica_ { public string Texto = "", Evita = ""; public string[] Fuertes = new string[0], Resto = new string[0], No = new string[0]; }
        public static Musica_ De(string que, string[] no = null, string evita = "")
        {
            var t = Regex.Replace(que ?? "", @"\bc[o0]{2}l\s?kidd?\b", "c00lkidd", RegexOptions.IgnoreCase); if (Regex.IsMatch(t, @"forsaken|c00lkidd|roblox|die of death", RegexOptions.IgnoreCase)) t = Regex.Replace(t, @"\b(?:el )?(?:tema|canci[oó]n|m[uú]sica) de persecuci[oó]n(?: de(?:l| la)?)?\b", "chase theme", RegexOptions.IgnoreCase);
            var ps = Plano(t).Split(' ').Where(x => x.Length > 1).Distinct().ToArray(); return new Musica_ { Texto = t.Trim(), Evita = Plano(evita), No = no ?? new string[0], Fuertes = ps.Where(x => !Flojas.Contains(x)).ToArray(), Resto = ps.Where(Flojas.Contains).ToArray() };
        }
        /// las cortas («1x», «u2»), solo si una palabra empieza así
        static bool Tiene(string plano, string p) => (" " + plano).Contains(p.Length > 3 ? p : " " + p);
        /// las palabras importantes que no salen en ese título
        public static string[] Faltan(Musica_ m, string titulo) { var t = Plano(titulo); return m.Fuertes.Where(p => !Tiene(t, p)).ToArray(); }
        public static double Puntos(Musica_ m, string titulo) { var t = Plano(titulo); return m.Fuertes.Count(p => Tiene(t, p)) + 0.2 * m.Resto.Count(p => Tiene(t, p)) - 2 * m.No.Count(p => Tiene(t, p)) - (m.Evita.Length > 3 && t.Contains(m.Evita) ? 3 : 0); }

        // ---------- lo que se pidió hace un momento ----------
        static string pedida = ""; static int cuando; public static string Sono { get; private set; } = "";
        public static string Pedida => pedida != "" && Environment.TickCount - cuando < 600000 ? pedida : "";
        public static void Apuntar(string que, string sono) { pedida = que; Sono = sono; cuando = Environment.TickCount; }
        public static void Olvidar() { pedida = ""; Sono = ""; }

        static readonly Regex NoRe = new Regex(@"\bno (?:es |era |quiero |pongas |me pongas )?(?:el|la|los|las|a)\b (?:tema |cancion |musica |version )?(?:de |del )?(?:la |el |los |las )?(\w+)"), CorrigeRe = new Regex(@"^(?:(?:es[ae]|est[ae]) no |no me gusta )?(?:(?:que |pero )?no )?(?:(?:pon|ponme|quiero|digo|era) )?(?:el|la|los|las) de\b"), OtraRe = new Regex(@"\b(?:es[ae]|est[ae]) no\b|\bno (?:es|era) (?:es[ae]|est[ae])\b|equivoca|no me gusta|\botra version");
        /// lo que dice que NO quiere, en plano. «no, la de X» y «no la de X» a secas es que SÍ quiere X
        public static string[] NoQuiere(string dice)
        {
            var t = Plano(Regex.Replace(dice ?? "", @"\bno\s*[,.;:!]", " ", RegexOptions.IgnoreCase)); return NoRe.Matches(t).Cast<Match>().Where(m => m.Index > 0 || Regex.IsMatch(t.Substring(m.Length), @"\b(?:el|la|los|las) de\b|\bsino\b|\bpon(?:me)?\b|\bquiero\b")).Select(m => m.Groups[1].Value).Distinct().ToArray();
        }
        public static bool Corrige(string dice) => CorrigeRe.IsMatch(Plano(dice));
        /// el título que acaba de sonar, si la frase dice que no era ese
        public static string Evitar(string dice) => Pedida != "" && (NoQuiere(dice).Length > 0 || Corrige(dice) || OtraRe.IsMatch(Plano(dice))) ? Sono : "";
        static string[] Trozos(string t) => (t ?? "").Split(new[] { ' ', ',', '.', ';', ':', '¿', '?', '¡', '!', '"', '«', '»' }, StringSplitOptions.RemoveEmptyEntries);
        static bool Es(string trozo, string[] l) { var p = Plano(trozo); return p != "" && l.Any(x => p == x || x.Length > 3 && p.StartsWith(x)); }
        /// lo que la IA cree que hay que buscar, repasado: fuera lo que no quiere y, si está corrigiendo, junto con lo de antes
        public static string Corregir(string que, string dice)
        {
            var no = NoQuiere(dice); var q = string.Join(" ", Trozos(que).Where(x => !Es(x, no))); if (Pedida == "" || !Corrige(dice)) return De(q).Fuertes.Length > 0 || no.Length == 0 ? q : que;
            var antes = Trozos(Pedida).Where(x => !Es(x, no)).ToList(); var fq = De(q).Fuertes; 
            var quiere = Regex.Matches(Plano(dice), @"\b(?:el|la|los|las) de (?:la |el |los |las )?(\w+)").Cast<Match>().Select(m => m.Groups[1].Value).Where(x => !no.Contains(x) && !Flojas.Contains(x)).ToArray(); if (quiere.All(fq.Contains) && De(string.Join(" ", antes)).Fuertes.All(fq.Contains)) return q;   // la IA ya lo ha juntado bien
            foreach (var x in quiere.Concat(fq).Distinct()) if (!antes.Any(a => Plano(a) == x)) antes.Add(Trozos(dice).Concat(Trozos(que)).FirstOrDefault(a => Plano(a) == x) ?? x); return string.Join(" ", antes);
        }

        // ---------- las skins ----------
        /// el primer nombre de skin que sale en la frase y no va detrás de un «no» o un «quita»; null si no hay
        public static string SkinEn(string dice)
        {
            var w = Voz.Limpia(Regex.Replace(dice ?? "", @"[""«»:;()]", " ")).Split(' '); var no = NoQuiere(dice);
            for (int i = 0; i < w.Length; i++) for (int n = Math.Min(3, w.Length - i); n > 0; n--) { var s = Voz.SkinExacta(string.Join(" ", w.Skip(i).Take(n))); if (s != null && !no.Contains(Plano(w[i])) && !(i > 0 && w[i - 1] == "quita") && !(i > 1 && w[i - 1] == "a" && w[i - 2] == "quita")) return s; } return null;
        }
        /// «coolgui», «cambia a coolkid», «que venga miku»: la frase entera es cambiar de skin. A secas no vale si le acaban de preguntar algo
        public static string SkinSuelta(string dice, string antes)
        {
            var t = Voz.Limpia(dice); var m = Regex.Match(t, @"^(?:(cambia|cambiame|cambiate|cambio|vuelve|que venga|trae|traeme|llama|ponte|pon a|ponme a|saca)(?: la| de| el)?(?: skin)?(?: de)?(?: a| al)? )?(.+?)(?: porfa| por favor| ya| anda)?$"); if (!m.Success) return null;
            var s = Voz.SkinExacta(m.Groups[2].Value); return s == null || !m.Groups[1].Success && ((antes ?? "").Contains("?") || s == App.Panel?.SkinNombre) ? null : s;
        }
    }
}
