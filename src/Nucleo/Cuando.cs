// ENTENDER CUÁNDO, escrito como hablamos: «pizza en 12 min», «10m», «a las 18:30 llamar a mamá», «mañana a las 9 médico», «todos los días a las 17 diarias», «1 h y media», «cada viernes a las 20:00 …».
// Lo usan el buscador, Avísame luego y Apagar solo. No adivina: si no está claro, devuelve null.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Exe
{
    public class Momento { public DateTime Hora; public string Texto = "", Repite = ""; public bool Cuenta; }   // Repite: "", "dia" o "sem" (ese día cada semana). Cuenta = es una cuenta atrás («en 10 min»), no una hora

    public static class Cuando
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly Dictionary<string, double> palabras = new Dictionary<string, double> { ["un"] = 1, ["una"] = 1, ["dos"] = 2, ["tres"] = 3, ["cuatro"] = 4, ["cinco"] = 5, ["seis"] = 6, ["siete"] = 7, ["ocho"] = 8, ["nueve"] = 9, ["diez"] = 10, ["once"] = 11, ["doce"] = 12, ["quince"] = 15, ["veinte"] = 20, ["treinta"] = 30, ["cuarenta"] = 40, ["cincuenta"] = 50, ["media"] = 0.5 };
        static readonly string[] dias = { "domingo", "lunes", "martes", "miercoles", "jueves", "viernes", "sabado" };
        const string NUM = @"(\d+(?:[.,]\d+)?|un|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce|quince|veinte|treinta|cuarenta|cincuenta|media)", UNI = @"(segundos?|segs?|s|minutos?|mins?|m|horas?|hrs?|h|dias?)";
        static readonly Regex dura = new Regex(@"(?<![\w:.,])" + NUM + @"\s*" + UNI + @"\b(?:\s+(?:y\s+)?(media|cuarto)\b)?(?:\s*(?:y\s+|,\s*)?" + NUM + @"\s*" + UNI + @"\b)?", RegexOptions.IgnoreCase);
        static double Num(string s) => palabras.TryGetValue(s.ToLowerInvariant(), out var n) ? n : double.Parse(s.Replace(',', '.'), Inv);
        static double Seg(string u) { u = u.ToLowerInvariant(); return u[0] == 's' ? 1 : u[0] == 'm' ? 60 : u[0] == 'h' ? 3600 : 86400; }
        /// quita las tildes sin cambiar la longitud (así los sitios valen para el texto de verdad)
        static string Llano(string s) => new string(s.Select(c => { if (char.IsSurrogate(c)) return c; var d = c.ToString().Normalize(System.Text.NormalizationForm.FormD)[0]; return char.ToLowerInvariant(d); }).ToArray());

        /// una duración suelta: «10 min», «1 h y media», «1h 30m». null si no lo es
        public static TimeSpan? Duracion(string t) { var m = dura.Match(Llano(t)); return m.Success ? De(m) : (TimeSpan?)null; }
        static TimeSpan? De(Match m)
        {
            double u = Seg(m.Groups[2].Value), s = Num(m.Groups[1].Value) * u; if (m.Groups[3].Success) s += m.Groups[3].Value.ToLowerInvariant() == "media" ? u / 2 : u / 4;
            if (m.Groups[4].Success) s += Num(m.Groups[4].Value) * Seg(m.Groups[5].Value); return s >= 1 && s <= 400 * 86400.0 ? TimeSpan.FromSeconds(s) : (TimeSpan?)null;
        }

        /// lo entiende entero, o null
        public static Momento Entender(string texto, DateTime ahora)
        {
            var t = (texto ?? "").Trim(); if (t == "") return null; t = Regex.Replace(t, @"\b(a las? )(una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce)\b", m => m.Groups[1].Value + (m.Groups[2].Value.ToLowerInvariant() == "once" ? 11 : (int)palabras[m.Groups[2].Value.ToLowerInvariant()]), RegexOptions.IgnoreCase); string q = Llano(t);
            // lo que se dice delante
            var ini = Regex.Match(q, @"^(?:(?:oye|por favor|porfa)\s+)?(?:avisame|recuerdame|recordar|recordatorio|temporizador|cuenta atras|alarma|pon(?:me)?\s+(?:un\s+)?(?:temporizador|aviso|alarma|recordatorio)|timer)\b\s*(?:de\s+|para\s+|que\s+)?"); int corta = ini.Length;
            t = t.Substring(corta); q = q.Substring(corta); var r = new Momento(); var fuera = new List<(int, int)>();
            // cada día / cada viernes / los lunes
            var rep = Regex.Match(q, @"\b(?:todos los dias|cada dia|a diario|diariamente)\b"); if (rep.Success) { r.Repite = "dia"; fuera.Add((rep.Index, rep.Length)); }
            var sem = Regex.Match(q, @"\b(cada|todos los|los|el|este|proximo)\s+(domingo|lunes|martes|miercoles|jueves|viernes|sabado)s?\b"); int dia = -1;
            if (sem.Success) { dia = Array.IndexOf(dias, sem.Groups[2].Value); if (Regex.IsMatch(sem.Groups[1].Value, "cada|los")) r.Repite = "sem"; fuera.Add((sem.Index, sem.Length)); }
            var man = Regex.Match(q, @"(?<!por la )(?<!de la )\b(pasado manana|manana|hoy|esta noche|esta tarde)\b"); if (man.Success) fuera.Add((man.Index, man.Length));
            // la hora
            var ho = Regex.Match(q, @"\ba\s+las?\s+(\d{1,2})(?:[:.h](\d{2}))?(?:\s+y\s+(media|cuarto))?(?:\s*(?:h\b|horas?\b))?(?:\s*(am|pm|de la manana|de la tarde|de la noche|de la madrugada|por la manana|por la tarde|por la noche))?");
            if (!ho.Success) ho = Regex.Match(q, @"(?<![\d:])([01]?\d|2[0-3]):([0-5]\d)(?![\d:])()()");
            if (ho.Success)
            {
                int h = int.Parse(ho.Groups[1].Value), mi = ho.Groups[2].Success && ho.Groups[2].Value != "" ? int.Parse(ho.Groups[2].Value) : ho.Groups[3].Value == "media" ? 30 : ho.Groups[3].Value == "cuarto" ? 15 : 0; var de = ho.Groups[4].Value; if (h > 24 || mi > 59) return null; if (h == 24) h = 0;
                bool tarde = de == "pm" || de.EndsWith("tarde") || de.EndsWith("noche") || man.Value == "esta tarde" || man.Value == "esta noche", pronto = de == "am" || de.EndsWith("manana") || de.EndsWith("madrugada");
                if (tarde && h < 12 && !(h == 0)) h += 12; if (pronto && h == 12) h = 0;
                fuera.Add((ho.Index, ho.Length)); var d = ahora.Date.AddDays(man.Value == "manana" ? 1 : man.Value == "pasado manana" ? 2 : 0);
                if (dia >= 0) { while ((int)d.DayOfWeek != dia) d = d.AddDays(1); }
                var cu = d.AddHours(h).AddMinutes(mi);
                if (cu <= ahora)
                {   // «a las 6» dicho a las 5 de la tarde es a las 18; si no, el día siguiente
                    if (h > 0 && h < 12 && !pronto && man.Length == 0 && r.Repite == "" && dia < 0 && cu.AddHours(12) > ahora) cu = cu.AddHours(12);
                    else if (man.Value == "hoy" || man.Value.StartsWith("esta")) { if (h < 5) cu = cu.AddDays(1); else return null; }
                    else cu = cu.AddDays(dia >= 0 ? 7 : 1);
                }
                r.Hora = cu;
            }
            else
            {
                var m = Regex.Match(q, @"\b(?:en|dentro de|de)\s+$"); var du = dura.Match(q); if (!du.Success || r.Repite != "" || dia >= 0 || man.Success) return null; var s = De(du); if (s == null) return null;
                int a = du.Index, l = du.Length; var pre = Regex.Match(q.Substring(0, a), @"\b(?:en|dentro de|de|a los)\s+$"); if (pre.Success) { l += pre.Length; a = pre.Index; }
                var pos = Regex.Match(q.Substring(a + l), @"^\s+mas\b"); l += pos.Length; fuera.Add((a, l)); r.Hora = ahora + s.Value; r.Cuenta = true;
            }
            var c = t.ToCharArray(); foreach (var (a, l) in fuera) for (int i = a; i < a + l; i++) c[i] = ' ';
            var x = Regex.Replace(new string(c), @"\s+", " ").Trim(' ', ',', '.', ':', '-'); x = Regex.Replace(x, @"^(?:de|que|para|y|a|es|hay que)\s+(?=\S)", "", RegexOptions.IgnoreCase); x = Regex.Replace(x, @"\s+(?:en|a|para|y)$", "", RegexOptions.IgnoreCase); if (Regex.IsMatch(x, "^(?:en|a|de|para|y|que)$", RegexOptions.IgnoreCase)) x = "";
            r.Texto = x == "" ? "" : char.ToUpper(x[0]) + x.Substring(1); return r;
        }
        /// «dentro de 12 min», «a las 18:30», «mañana a las 09:00»
        public static string EnCristiano(DateTime h, DateTime ahora) { int d = (h.Date - ahora.Date).Days; var es = new CultureInfo("es-ES"); return (d == 0 ? "" : d == 1 ? "mañana " : d < 7 ? "el " + h.ToString("dddd", es) + " " : "el " + h.ToString("d 'de' MMMM", es) + " ") + "a las " + h.ToString("HH:mm"); }
        public static string Falta(TimeSpan s) { if (s.TotalSeconds < 0) s = TimeSpan.Zero; int t = (int)Math.Ceiling(s.TotalSeconds); return t >= 86400 ? t / 86400 + " d " + t % 86400 / 3600 + " h" : t >= 3600 ? $"{t / 3600}:{t % 3600 / 60:00}:{t % 60:00}" : $"{t / 60}:{t % 60:00}"; }
        /// «12 min», «1 h 30 min»
        public static string Largo(TimeSpan s) { int m = (int)Math.Round(s.TotalMinutes); return s.TotalSeconds < 60 ? (int)Math.Round(s.TotalSeconds) + " s" : m < 60 ? m + " min" : m % 60 == 0 ? m / 60 + " h" : m / 60 + " h " + m % 60 + " min"; }
    }
}
