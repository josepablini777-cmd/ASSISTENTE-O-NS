// EL MOTOR DE LA CALCULADORA (26/12/2026): lee una cuenta escrita y la hace. Un lector hecho a mano: nada de ejecutar código.
//   «2π», «3(4+1)», «sen 30», «√2», «5!», «5 nCr 2», «60−20%» (= 48, como piensa la gente), «1,5E3», Ans, M, x (para la gráfica).
//   Las cuentas van con 15 cifras y se enseñan 12: así 0,1+0,2 es 0,3 y sen(180°) es 0. Los paréntesis del final se cierran solos.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Exe
{
    public class Calculo
    {
        /// lo que se le dice a la persona
        public class Mal : Exception { public Mal(string m) : base(m) { } }
        public bool Grados = true; public double Ans, M, X; public bool UsaX { get; private set; } public bool UsaTrig { get; private set; }
        static readonly CultureInfo Es = new CultureInfo("es-ES"), Inv = CultureInfo.InvariantCulture;
        string t; int i, hondo;
        const string NoSe = "No entiendo esa cuenta";
        static readonly string[] Fun = new[] { "asenh", "acosh", "atanh", "asinh", "arcsen", "arccos", "arctan", "senh", "cosh", "tanh", "sinh", "asen", "asin", "acos", "atan", "sen", "sin", "cos", "tan", "tg", "ln", "log2", "log", "raiz", "raíz", "cbrt", "abs", "exp", "redondea" }.OrderByDescending(x => x.Length).ToArray();

        public double Hacer(string s)
        {
            t = (s ?? "").Trim().TrimStart('='); i = hondo = 0; UsaX = UsaTrig = false; if (t.Length == 0) throw new Mal("Escribe una cuenta"); if (t.Length > 2000) throw new Mal("Es demasiado larga");
            double v = Suma(); Hueco(); if (i < t.Length) throw new Mal(t[i] == ')' ? "Sobra un paréntesis" : NoSe); return Mira(v);
        }
        static double Mira(double v) { if (double.IsNaN(v)) throw new Mal("Eso no tiene solución"); if (double.IsInfinity(v)) throw new Mal("Es demasiado grande"); return v; }
        char C => i < t.Length ? t[i] : '\0'; void Hueco() { while (char.IsWhiteSpace(C)) i++; }
        bool Es_(string op) { Hueco(); if (op.IndexOf(C) < 0 || C == '\0') return false; i++; return true; }
        bool Dice(string p) { Hueco(); if (string.Compare(t, i, p, 0, p.Length, StringComparison.OrdinalIgnoreCase) != 0) return false; i += p.Length; return true; }

        double Suma()
        {
            if (++hondo > 150) throw new Mal("Demasiados paréntesis"); double v = Producto(out _);
            while (true)
            {
                bool mas; if (Es_("+")) mas = true; else if (Es_("-−–")) mas = false; else break;
                double b = Producto(out bool cien); if (cien) b = v * b; double r = mas ? v + b : v - b;
                v = Math.Abs(r) < 1e-15 * Math.Max(Math.Abs(v), Math.Abs(b)) ? 0 : r;   // 0,3−0,1−0,2 = 0
            }
            hondo--; return v;
        }
        double Producto(out bool cien)
        {
            double v = Signo(out cien);
            while (true)
            {
                Hueco();
                if (Es_("×*·") || C == 'x' && EsVeces()) { v *= Signo(out _); cien = false; }
                else if (Es_("÷/:")) { double b = Signo(out _); if (b == 0) throw new Mal("No se puede dividir entre 0"); v /= b; cien = false; }
                else if (Dice("mod")) { double b = Signo(out _); if (b == 0) throw new Mal("No se puede dividir entre 0"); v -= b * Math.Floor(v / b); cien = false; }
                else if (EmpiezaAlgo()) { v *= Potencia(out _); cien = false; }   // 2π, 3(4), 2sen(30)
                else return v;
            }
        }
        // «3x4»: entre dos números, la x es «por»
        bool EsVeces() { int a = i - 1, b = i + 1; while (a >= 0 && t[a] == ' ') a--; while (b < t.Length && t[b] == ' ') b++; if (a >= 0 && b < t.Length && char.IsDigit(t[a]) && char.IsDigit(t[b])) { i++; return true; } return false; }
        bool EmpiezaAlgo() { Hueco(); char c = C; if (c == '\0') return false; if (char.IsDigit(c) || c == ',' || c == '.') return !(i > 0 && (char.IsDigit(t[i - 1]) || t[i - 1] == ' ' && char.IsDigit(t[Math.Max(0, i - 2)]))); return c == '(' || c == '√' || c == '∛' || c == 'π' || c == '|' && false || char.IsLetter(c) && !Asoma("ncr") && !Asoma("npr") && !Asoma("mod"); }
        bool Asoma(string p) => string.Compare(t, i, p, 0, p.Length, StringComparison.OrdinalIgnoreCase) == 0;
        double Signo(out bool cien)
        {
            int menos = 0, n = 0; while (true) { if (Es_("-−–")) menos++; else if (!Es_("+")) break; if (++n > 200) throw new Mal(NoSe); }
            double v = Potencia(out cien); return menos % 2 == 1 ? -v : v;
        }
        double Potencia(out bool cien)
        {
            double v = Detras(out cien);
            while (true)
            {
                if (Dice("ncr")) { v = Combina(v, Detras(out _), false); cien = false; } else if (Dice("npr")) { v = Combina(v, Detras(out _), true); cien = false; }
                else if (Es_("ʸ")) { if (!Es_("√")) throw new Mal(NoSe); v = Raiz(Detras(out _), v); cien = false; }
                else break;
            }
            Hueco(); if (C == '^' || C == '*' && i + 1 < t.Length && t[i + 1] == '*') { i += C == '^' ? 1 : 2; if (++hondo > 150) throw new Mal("Demasiados paréntesis"); double e = Signo(out _); hondo--; cien = false; v = Eleva(v, e); }   // 2^3^2 = 2^9
            return v;
        }
        static double Eleva(double v, double e)
        {
            if (v == 0 && e == 0) throw new Mal("0 elevado a 0 no tiene solución"); if (v == 0 && e < 0) throw new Mal("No se puede dividir entre 0");
            if (v < 0 && e != Math.Floor(e)) { double n = Math.Round(1 / e); if (Math.Abs(n % 2) == 1 && Math.Abs(1 / n - e) < 1e-15) return -Math.Pow(-v, e); throw new Mal("Un número negativo no tiene esa raíz"); }   // (−8)^(1/3) = −2
            return Mira(Math.Pow(v, e));
        }
        static double Raiz(double v, double n) { if (n == 0) throw new Mal("No hay raíz 0"); if (v < 0 && Math.Abs(n % 2) != 1) throw new Mal("Un número negativo no tiene esa raíz"); double r = v < 0 ? -Math.Pow(-v, 1 / n) : Math.Pow(v, 1 / n), q = Math.Round(r); return Math.Abs(r - q) < 1e-9 * Math.Max(1, Math.Abs(q)) && Math.Pow(q, n) == v ? q : Mira(r); }
        static double Combina(double n, double k, bool orden)
        {
            if (n != Math.Floor(n) || k != Math.Floor(k) || n < 0 || k < 0) throw new Mal("Ahí van números enteros, sin signo"); if (k > n) return 0; if (!orden) k = Math.Min(k, n - k); if (k > 100000) throw new Mal("Es demasiado grande");
            double r = 1; for (double j = 1; j <= k; j++) { r *= n - k + j; if (!orden) r /= j; if (double.IsInfinity(r)) throw new Mal("Es demasiado grande"); } return r < 1e15 ? Math.Round(r) : r;
        }
        double Detras(out bool cien)
        {
            double v = Pieza(); cien = false;
            while (true)
            {
                if (Es_("!")) { v = Factorial(v); cien = false; } else if (Es_("%")) { v /= 100; cien = true; } else if (Es_("²")) { v = Mira(v * v); cien = false; } else if (Es_("³")) { v = Mira(v * v * v); cien = false; }
                else if (Dice("⁻¹")) { if (v == 0) throw new Mal("No se puede dividir entre 0"); v = 1 / v; cien = false; } else if (Es_("°")) { if (!Grados) v *= Math.PI / 180; cien = false; } else return v;
            }
        }
        static double Factorial(double n) { if (n < 0 || n != Math.Floor(n)) throw new Mal("El factorial es de números enteros, sin signo"); if (n > 170) throw new Mal("Es demasiado grande"); double r = 1; for (int j = 2; j <= n; j++) r *= j; return r; }
        double Pieza()
        {
            Hueco(); if (i >= t.Length) throw new Mal("La cuenta está a medias"); char c = C;
            if (char.IsDigit(c) || c == ',' || c == '.') return Numero();
            if (c == '(') return Grupo();
            if (Es_("π")) return Math.PI; if (Es_("√")) return Raiz(Dentro(), 2); if (Es_("∛")) return Raiz(Dentro(), 3);
            if (char.IsLetter(c))
            {
                foreach (var f in Fun) if (Dice(f)) return Funcion(f, Dentro());
                if (Dice("ans")) return Ans; if (Dice("pi")) return Math.PI; if (C == 'M') { i++; return M; } if (Dice("x")) { UsaX = true; return X; } if (C == 'e') { i++; return Math.E; }
            }
            throw new Mal(c == ')' ? "Falta algo antes del paréntesis" : NoSe);
        }
        double Grupo() { i++; double v = Suma(); Hueco(); if (C == ')') i++; else if (i < t.Length) throw new Mal(NoSe); return v; }
        /// lo que coge una función: su paréntesis, o lo que va pegado («sen 30», «√2»)
        double Dentro() { Hueco(); if (C == '(') return Grupo(); if (++hondo > 150) throw new Mal("Demasiados paréntesis"); double v; if (Es_("-−–")) v = -Dentro(); else v = Potencia(out _); hondo--; return v; }
        double Numero()
        {
            int a = i; while (char.IsDigit(C) || C == ',' || C == '.') i++; var s = t.Substring(a, i - a); int co = s.Count(x => x == ','), pu = s.Count(x => x == '.');
            if (co > 0 && pu > 0) s = s.LastIndexOf(',') > s.LastIndexOf('.') ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", ""); else if (co > 1 || pu > 1) s = s.Replace(",", "").Replace(".", ""); else s = s.Replace(',', '.');   // 1.234,5 · 1.234.567 · 3.5
            if ((C == 'E' || C == 'e') && i + 1 < t.Length && (char.IsDigit(t[i + 1]) || C == 'E' && "+-−".IndexOf(t[i + 1]) >= 0 && i + 2 < t.Length && char.IsDigit(t[i + 2]))) { int b = ++i; if (!char.IsDigit(C)) i++; while (char.IsDigit(C)) i++; s += "E" + t.Substring(b, i - b).Replace('−', '-'); }
            if (!double.TryParse(s, NumberStyles.Float, Inv, out double v)) throw new Mal(NoSe); return Mira(v);
        }
        double Funcion(string f, double v)
        {
            switch (f)
            {
                case "ln": Positivo(v); return Math.Log(v); case "log": Positivo(v); return Math.Log10(v); case "log2": Positivo(v); { double r = Math.Log(v, 2), q = Math.Round(r); return Math.Pow(2, q) == v ? q : r; }
                case "raiz": case "raíz": return Raiz(v, 2); case "cbrt": return Raiz(v, 3); case "abs": return Math.Abs(v); case "exp": return Mira(Math.Exp(v)); case "redondea": return Math.Round(v, MidpointRounding.AwayFromZero);
                case "senh": case "sinh": return Mira(Math.Sinh(v)); case "cosh": return Mira(Math.Cosh(v)); case "tanh": return Math.Tanh(v);
                case "asenh": case "asinh": return v < 0 ? -Math.Log(-v + Math.Sqrt(v * v + 1)) : Math.Log(v + Math.Sqrt(v * v + 1)); case "acosh": if (v < 1) throw new Mal("Eso solo va con números desde 1"); return Math.Log(v + Math.Sqrt(v * v - 1)); case "atanh": if (Math.Abs(v) >= 1) throw new Mal("Eso solo va entre −1 y 1"); return .5 * Math.Log((1 + v) / (1 - v));
            }
            UsaTrig = true; if (f[0] == 'a') { bool tan = f.EndsWith("tan"); if (!tan && Math.Abs(v) > 1) throw new Mal("Eso solo va entre −1 y 1"); double r = tan ? Math.Atan(v) : f.EndsWith("cos") ? Math.Acos(v) : Math.Asin(v); return Grados ? Limpio(r * 180 / Math.PI) : r; }
            bool esTan = f[0] == 't'; if (esTan) { double co = Trig(v, true); if (co == 0) throw new Mal(Grados ? "La tangente de 90° no existe" : "Ahí la tangente no existe"); double q = Trig(v, false) / co; return Grados ? Limpio(q) : q; }
            return Trig(v, f == "cos");
        }
        static void Positivo(double v) { if (v <= 0) throw new Mal("El logaritmo solo va con números mayores que 0"); }
        static double Limpio(double r) { double q = Math.Round(r); return Math.Abs(r - q) < 1e-13 * Math.Max(1, Math.Abs(q)) ? q : r; }   // tan 45° = 1, asen 1 = 90
        double Trig(double v, bool cos)
        {
            if (Grados) { double g = v % 360; if (cos) g += 90; g = (g % 360 + 360) % 360; if (g % 90 == 0) return g == 90 ? 1 : g == 270 ? -1 : 0; if (g % 30 == 0 && g % 60 != 0) return g < 180 ? .5 : -.5; return Math.Sin(g * Math.PI / 180); }
            double r = cos ? Math.Cos(v) : Math.Sin(v); return Math.Abs(v) > 1 && Math.Abs(r) < 4e-16 * Math.Abs(v) ? 0 : r;   // sen π = 0
        }

        /// «1.234,5»; muy grandes o muy pequeños, «1,5 × 10^20». miles = false: para volver a escribirlo en la cuenta
        public static string Bonito(double v, bool miles = true)
        {
            if (v == 0) return "0"; double a = Math.Abs(v);
            if (a >= 1e15 || a < 1e-9) { var p = v.ToString("0.###########E+0", Es).Split('E'); return (miles ? p[0] + " × 10^" + p[1].TrimStart('+') : p[0] + "E" + p[1].TrimStart('+')).Replace('-', '−'); }
            var s = v == Math.Floor(v) ? v.ToString(miles ? "#,##0" : "0", Es) : decimal.Parse(v.ToString("E11", Inv), NumberStyles.Float, Inv).ToString(miles ? "#,##0.####################" : "0.####################", Es); return s.Replace('-', '−');
        }
        /// 0,75 -> «3/4»; null si no sale una fracción pequeña
        public static string Fraccion(double v)
        {
            double a = Math.Abs(v); if (a == Math.Floor(a) || a > 1e6 || a < 1e-4) return null; double x = a, h0 = 0, h1 = 1, k0 = 1, k1 = 0;
            for (int n = 0; n < 12; n++) { double q = Math.Floor(x), h = q * h1 + h0, k = q * k1 + k0; if (k > 9999) return null; h0 = h1; h1 = h; k0 = k1; k1 = k; if (Math.Abs(h / k - a) < 1e-13 * a) return (v < 0 ? "−" : "") + h + "/" + k; x = 1 / (x - q); } return null;
        }
    }
}
