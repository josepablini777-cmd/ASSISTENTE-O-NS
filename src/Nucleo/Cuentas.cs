// CUENTAS, UNIDADES Y MONEDAS para el buscador: «3,5*4», «20% de 60», «60 - 20%», «(2+3)^2», «raiz 81», «10 km en millas», «100 f en c», «5 gb en mb», «20 dolares en euros».
// Nada de ejecutar código: es un lector pequeño hecho a mano. El cambio de moneda sale del Banco Central Europeo (gratis, una vez al día; solo se pide su lista, no lo que escribes).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Exe
{
    public static class Cuentas
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture, Es = new CultureInfo("es-ES");
        /// «1.234,5»: hasta 6 decimales, sin ceros de más
        public static string Bonito(double v) { if (double.IsNaN(v) || double.IsInfinity(v)) return "no se puede"; double a = Math.Abs(v); return a != 0 && (a >= 1e15 || a < 1e-6) ? v.ToString("0.#####E+0", Es) : Math.Round(v, a >= 1000 ? 4 : 6).ToString("#,##0.######", Es); }
        /// un número como lo escribe una persona: «1.234,5», «1234.5», «3,5»
        static bool Num(string s, out double v)
        {
            v = 0; bool co = s.Contains(","), pu = s.Contains("."); if (co && pu) s = s.LastIndexOf(',') > s.LastIndexOf('.') ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
            else if (co) { if (s.Count(c => c == ',') > 1) return false; s = s.Replace(',', '.'); } else if (s.Count(c => c == '.') > 1) s = s.Replace(".", ""); return double.TryParse(s, NumberStyles.AllowDecimalPoint, Inv, out v);
        }

        // ---------- cuentas ----------
        class Mal : Exception { }
        class Lector
        {
            readonly string t; int i, hondo; public int Operaciones; public Lector(string t) { this.t = t; }
            char C => i < t.Length ? t[i] : '\0'; void Hueco() { while (C == ' ') i++; } bool Es_(char c) { Hueco(); if (C != c) return false; i++; return true; }
            public double Todo() { var v = Suma(); Hueco(); if (i < t.Length) throw new Mal(); return v; }
            double Suma()
            {
                if (++hondo > 60) throw new Mal(); double v = Producto(out _);
                while (true) { bool mas; if (Es_('+')) mas = true; else if (Es_('-')) mas = false; else break; Operaciones++; double b = Producto(out bool cien); if (cien) b = v * b; v = mas ? v + b : v - b; }   // 60 - 20% = 48
                hondo--; return v;
            }
            double Producto(out bool cien)
            {
                double v = Potencia(out cien);
                while (true)
                {
                    Hueco(); if (Es_('*') || Es_('×')) { Operaciones++; v *= Potencia(out _); cien = false; } else if (Es_('/') || Es_('÷')) { Operaciones++; v /= Potencia(out _); cien = false; }
                    else if (cien && string.CompareOrdinal(t, i, "de ", 0, 3) == 0) { i += 3; Operaciones++; v *= Potencia(out _); cien = false; }   // 20% de 60
                    else if (C == '(') { Operaciones++; v *= Potencia(out _); cien = false; } else return v;
                }
            }
            double Potencia(out bool cien) { double v = Signo(out cien); if (Es_('^')) { Operaciones++; v = Math.Pow(v, Potencia(out _)); cien = false; } return v; }
            double Signo(out bool cien) { cien = false; if (Es_('-')) { double p = Potencia(out cien); return -p; } if (Es_('+')) return Signo(out cien); double v = Atomo(); if (Es_('%')) { Operaciones++; cien = true; v /= 100; } return v; }
            double Atomo()
            {
                Hueco(); if (Es_('(')) { double v = Suma(); if (!Es_(')')) throw new Mal(); return v; }
                if (C == '√') { i++; Operaciones++; return Math.Sqrt(Atomo()); } int a = i;
                if (char.IsLetter(C)) { while (char.IsLetter(C)) i++; var p = t.Substring(a, i - a); switch (p) { case "pi": return Math.PI; case "raiz": case "sqrt": Operaciones++; Hueco(); if (string.CompareOrdinal(t, i, "de ", 0, 3) == 0) i += 3; return Math.Sqrt(Atomo()); default: throw new Mal(); } }
                while (char.IsDigit(C) || C == '.' || C == ',') i++; if (i == a || !Num(t.Substring(a, i - a), out var n)) throw new Mal(); return n;
            }
        }
        /// el resultado, o null si no es una cuenta (un número suelto no lo es)
        public static double? Echar(string s)
        {
            s = Temas.Llano(s ?? "").Trim(); bool pide = s.StartsWith("="); s = Regex.Replace(s.TrimStart('=').TrimEnd('=', ' '), @"(?<=\d)\s*x\s*(?=[\d(])", "*"); s = Regex.Replace(s, @"\bpor ciento\b", "%"); s = Regex.Replace(s, @"(?<=[\d)%])\s+(por|entre|mas|menos)\s+(?=[\d(])", m => " " + (m.Groups[1].Value == "por" ? "*" : m.Groups[1].Value == "entre" ? "/" : m.Groups[1].Value == "mas" ? "+" : "-") + " ");
            if (s.Length == 0 || s.Length > 200 || !s.Any(char.IsDigit) && !s.Contains("pi")) return null; if (Regex.IsMatch(s, @"^\d{1,4}[-/]\d{1,2}[-/]\d{1,4}$|^[\d ]+-[\d ]+-[\d -]+$")) return null;   // una fecha o un teléfono
            try { var l = new Lector(s); var v = l.Todo(); return l.Operaciones == 0 && !pide ? (double?)null : v; } catch (Mal) { return null; }
        }

        // ---------- unidades ----------
        // cada familia, en su unidad base. nombre bonito, cuánto vale y cómo se escribe
        static readonly (string fam, string bonito, double vale, string[] como)[] unidades =
        {
            ("largo", "mm", 0.001, new[] { "mm", "milimetro" }), ("largo", "cm", 0.01, new[] { "cm", "centimetro" }), ("largo", "m", 1, new[] { "m", "metro" }), ("largo", "km", 1000, new[] { "km", "kilometro" }), ("largo", "pulgadas", 0.0254, new[] { "pulgada", "in", "\"" }), ("largo", "pies", 0.3048, new[] { "pie", "ft", "feet" }), ("largo", "yardas", 0.9144, new[] { "yarda", "yd" }), ("largo", "millas", 1609.344, new[] { "milla", "mi", "mile" }),
            ("peso", "mg", 1e-6, new[] { "mg", "miligramo" }), ("peso", "g", 0.001, new[] { "g", "gr", "gramo" }), ("peso", "kg", 1, new[] { "kg", "kilo", "kilogramo" }), ("peso", "toneladas", 1000, new[] { "tonelada", "t" }), ("peso", "libras", 0.45359237, new[] { "libra", "lb", "lbs" }), ("peso", "onzas", 0.028349523125, new[] { "onza", "oz" }),
            ("litro", "ml", 0.001, new[] { "ml", "mililitro" }), ("litro", "cl", 0.01, new[] { "cl", "centilitro" }), ("litro", "litros", 1, new[] { "l", "litro" }), ("litro", "galones", 3.785411784, new[] { "galon", "galone", "gal" }), ("litro", "tazas", 0.24, new[] { "taza", "cup" }),
            ("datos", "bytes", 1, new[] { "byte", "b" }), ("datos", "KB", 1024, new[] { "kb" }), ("datos", "MB", 1048576, new[] { "mb", "mega" }), ("datos", "GB", 1073741824, new[] { "gb", "giga" }), ("datos", "TB", 1099511627776, new[] { "tb", "tera" }),
            ("tiempo", "segundos", 1, new[] { "s", "seg", "segundo" }), ("tiempo", "minutos", 60, new[] { "min", "minuto" }), ("tiempo", "horas", 3600, new[] { "h", "hora" }), ("tiempo", "días", 86400, new[] { "dia" }), ("tiempo", "semanas", 604800, new[] { "semana" }), ("tiempo", "años", 31557600, new[] { "ano", "año" }),
            ("vel", "km/h", 1 / 3.6, new[] { "km/h", "kmh" }), ("vel", "mph", 0.44704, new[] { "mph" }), ("vel", "m/s", 1, new[] { "m/s" }), ("vel", "nudos", 0.514444, new[] { "nudo" }),
            ("temp", "°C", 0, new[] { "c", "ºc", "°c", "celsius", "centigrado", "grados c" }), ("temp", "°F", 1, new[] { "f", "ºf", "°f", "fahrenheit", "grados f" }), ("temp", "K", 2, new[] { "k", "kelvin" }),
        };
        static int Unidad(string s) { s = s.Trim(); for (int i = 0; i < unidades.Length; i++) if (unidades[i].como.Any(c => c == s || c.Length > 2 && c + "s" == s)) return i; return -1; }
        static readonly Regex forma = new Regex(@"^=?\s*(-?[\d.,]+(?:\s*[*/+-]\s*[\d.,]+)*)\s*([^\d\s][^\d]*?)\s+(?:en|a|son|=)\s+(?:cuantos\s+|cuantas\s+)?([^\d]+?)\s*\??$");
        /// («10 km en millas», «6,213712 millas»), o null
        public static string Unidades(string s)
        {
            var m = forma.Match(Temas.Llano(s ?? "").Trim()); if (!m.Success) return null; int a = Unidad(m.Groups[2].Value), b = Unidad(m.Groups[3].Value); if (a < 0 || b < 0 || a == b || unidades[a].fam != unidades[b].fam) return null; double v; if (Num(m.Groups[1].Value.TrimStart('-'), out var n)) v = m.Groups[1].Value[0] == '-' ? -n : n; else if (Echar(m.Groups[1].Value) is double e) v = e; else return null;
            if (unidades[a].fam == "temp") { double c = unidades[a].vale == 0 ? v : unidades[a].vale == 1 ? (v - 32) / 1.8 : v - 273.15; v = unidades[b].vale == 0 ? c : unidades[b].vale == 1 ? c * 1.8 + 32 : c + 273.15; return Bonito(Math.Round(v, 2)) + " " + unidades[b].bonito; }
            v = v * unidades[a].vale / unidades[b].vale; return Bonito(Math.Abs(v) >= 1 ? Math.Round(v, 3) : v) + " " + unidades[b].bonito;
        }

        // ---------- monedas ----------
        static readonly Dictionary<string, string> monedas = new Dictionary<string, string> { ["euro"] = "EUR", ["€"] = "EUR", ["eur"] = "EUR", ["dolar"] = "USD", ["dolare"] = "USD", ["$"] = "USD", ["usd"] = "USD", ["libra"] = "GBP", ["£"] = "GBP", ["gbp"] = "GBP", ["libras esterlina"] = "GBP", ["yen"] = "JPY", ["yene"] = "JPY", ["¥"] = "JPY", ["jpy"] = "JPY", ["yuan"] = "CNY", ["yuane"] = "CNY", ["cny"] = "CNY", ["won"] = "KRW", ["wone"] = "KRW", ["krw"] = "KRW", ["franco"] = "CHF", ["chf"] = "CHF", ["peso mexicano"] = "MXN", ["pesos mexicano"] = "MXN", ["mxn"] = "MXN", ["real"] = "BRL", ["reale"] = "BRL", ["brl"] = "BRL", ["cad"] = "CAD", ["aud"] = "AUD", ["pln"] = "PLN", ["zloty"] = "PLN", ["try"] = "TRY", ["lira"] = "TRY" };
        static readonly Dictionary<string, string> signo = new Dictionary<string, string> { ["EUR"] = "€", ["USD"] = "$", ["GBP"] = "£", ["JPY"] = "¥" };
        static string Moneda(string s) { s = s.Trim(); return monedas.TryGetValue(s, out var c) || s.EndsWith("s") && monedas.TryGetValue(s.TrimEnd('s'), out c) ? c : null; }
        static Dictionary<string, double> cambio; static DateTime pedido = DateTime.MinValue; public static string FechaCambio = ""; static string Copia => Lab.Ruta("cambio.xml"); static Task bajando;
        public static event Action LlegaCambio;
        public static void LeerCambio(string xml)
        {
            var d = new Dictionary<string, double> { ["EUR"] = 1 }; foreach (Match m in Regex.Matches(xml, @"currency=['""]([A-Z]{3})['""]\s+rate=['""]([\d.]+)['""]")) d[m.Groups[1].Value] = double.Parse(m.Groups[2].Value, Inv); if (d.Count < 5) throw new InvalidDataException("cambio"); cambio = d; FechaCambio = Regex.Match(xml, @"time=['""](\d{4}-\d\d-\d\d)").Groups[1].Value;
        }
        static async Task Bajar()
        {
            try
            {
                if (cambio == null && File.Exists(Copia)) { LeerCambio(File.ReadAllText(Copia)); if ((DateTime.Now - File.GetLastWriteTime(Copia)).TotalHours < 12) return; }
                if (Lab.Prueba && Environment.GetEnvironmentVariable("EXE_LAB_NET") != "1") return; System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
                using (var h = new HttpClient { Timeout = TimeSpan.FromSeconds(12) }) { var x = await h.GetStringAsync("https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml"); LeerCambio(x); Directory.CreateDirectory(Path.GetDirectoryName(Copia)); File.WriteAllText(Copia, x); }
            }
            catch (Exception ex) { App.Log("cambio de moneda", ex); }
            finally { bajando = null; }
        }
        /// null = no son monedas; "" = lo son, pero aún no tengo el cambio (avisa LlegaCambio)
        public static string Dinero(string s)
        {
            s = Temas.Llano(s ?? "").Trim(); s = Regex.Replace(s, @"^([$€£¥])\s*([\d.,]+)", "$2 $1"); var m = forma.Match(s); string a, b; double v;
            if (m.Success) { a = Moneda(m.Groups[2].Value); b = Moneda(m.Groups[3].Value); } else { m = Regex.Match(s, @"^([\d.,]+)\s*([^\d\s][^\d]*)$"); if (!m.Success) return null; a = Moneda(m.Groups[2].Value); b = "EUR"; }
            if (a == null || b == null || a == b || !Num(m.Groups[1].Value, out v)) return null;
            if (cambio == null || (DateTime.Now - pedido).TotalHours > 12) { if (bajando == null) { pedido = DateTime.Now; var ctx = System.Threading.SynchronizationContext.Current; bajando = Bajar(); bajando?.ContinueWith(t => { if (ctx != null) ctx.Post(_ => LlegaCambio?.Invoke(), null); }); } if (cambio == null) return ""; }
            if (!cambio.TryGetValue(a, out var x) || !cambio.TryGetValue(b, out var y)) return null; return Math.Round(v / x * y, 2).ToString("#,##0.00", Es) + " " + (signo.TryGetValue(b, out var g) ? g : b);
        }
    }
}
