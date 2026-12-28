// =====================================================================
//  ESTUDIO DE DOBLAJE, tercera parte: sacar el guion de las páginas (28/12/2026).
//  Por cada viñeta: LectorOcr lee, Globos junta las líneas de cada bocadillo, y si está en otro idioma TraductorMotor lo pasa al español (Frase.Orig guarda lo que ponía).
//  Quién habla no se puede adivinar: sale la pantalla «quien», un clic (o un número) por bocadillo. Mientras no se sabe, el nombre es SIN.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Doblaje
    {
        public const string SIN = "¿Quién?"; static string idioma = "en"; static readonly List<string> nuevos = new List<string>();
        static IdiomaT Idi => idioma == "es" ? new IdiomaT { Id = "es", Nombre = "Español", Ocr = "latino" } : TraductorMotor.De(idioma); static bool Puede => idioma == "es" || TraductorMotor.Lista(idioma);

        // ---------- de las líneas a los bocadillos ----------
        /// las líneas que van una debajo de otra, centradas entre sí y del mismo tamaño, son el mismo bocadillo. En orden de leer
        public static List<Trozo> Globos(List<Trozo> l, bool pegado, bool alReves)
        {
            var r = new List<Trozo>(); foreach (var x in l.OrderBy(x => x.Caja.Y))
            {
                var a = r.Where(q => { float hueco = x.Caja.Y - q.Caja.Bottom, al = Math.Min(q.Alto, x.Alto), dentro = Math.Min(q.Caja.Right, x.Caja.Right) - Math.Max(q.Caja.X, x.Caja.X); return hueco < al * 1.05f && hueco > -al * .6f && dentro > Math.Min(q.Caja.Width, x.Caja.Width) * .5f && Math.Max(q.Alto, x.Alto) < al * 1.6f && Math.Abs(x.Caja.X + x.Caja.Width / 2 - q.Caja.X - q.Caja.Width / 2) < Math.Max(q.Caja.Width, x.Caja.Width) * .3f; }).OrderBy(q => Math.Abs(x.Caja.Y - q.Caja.Bottom)).FirstOrDefault();
                if (a == null) r.Add(new Trozo { Texto = x.Texto, Caja = x.Caja, Alto = x.Alto }); else { a.Texto = pegado ? a.Texto + x.Texto : a.Texto.EndsWith("-") && a.Texto.Length > 2 && char.IsLetter(a.Texto[a.Texto.Length - 2]) ? a.Texto.TrimEnd('-') + x.Texto : a.Texto + " " + x.Texto; a.Caja = RectangleF.Union(a.Caja, x.Caja); a.Lineas++; }
            }
            r = r.Where(x => { int le = x.Texto.Count(char.IsLetter), todo = x.Texto.Count(c => c != ' '); return le >= (pegado ? 1 : 2) && le * 2 >= todo; }).ToList();
            // por filas: los que están casi a la misma altura, de izquierda a derecha (el manga, al revés)
            var f = new List<List<Trozo>>(); foreach (var x in r.OrderBy(x => x.Caja.Y + x.Caja.Height / 2)) { var u = f.LastOrDefault(); if (u != null && u.Any(q => Math.Min(q.Caja.Bottom, x.Caja.Bottom) - Math.Max(q.Caja.Y, x.Caja.Y) > Math.Min(q.Caja.Height, x.Caja.Height) * .55f)) u.Add(x); else f.Add(new List<Trozo> { x }); } return f.SelectMany(u => alReves ? u.OrderByDescending(x => x.Caja.X) : u.OrderBy(x => x.Caja.X)).ToList();
        }
        /// los cómics van EN MAYÚSCULAS: así se traduce mal y la voz del PC lo lee peor
        public static string Normal(string t, bool ingles) { t = Regex.Replace(t, @"\s+", " ").Trim(); if (ingles) t = Apostrofos(t); t = Regex.Replace(t, @"\s+([,.!?…:;])", "$1"); int may = t.Count(char.IsUpper), min = t.Count(char.IsLower); if (may >= 2 && min <= may / 4) { t = Regex.Replace(t.ToLowerInvariant(), @"(^|[.!?…]\s+|^[¿¡""«'\-– ]+|[¿¡])(\p{Ll})", m => m.Groups[1].Value + m.Groups[2].Value.ToUpperInvariant()); if (ingles) t = Regex.Replace(t, @"\bi\b(?=$|[\s'’,.!?])", "I"); } if (ingles) t = Regex.Replace(t, @"(?<=^|\s)[l|1](?=\s|['’](m|ll|ve|d)\b)", "I"); return t; }
        /// el lector toma a veces el apóstrofo por una ele: «doesnlt», «Itls», «youlre»
        static string Apostrofos(string t) { t = Regex.Replace(t, @"\b(do|does|did|is|are|was|were|has|have|had|ca|wo|would|could|should|must|ai)n[l1|]t\b", "$1n't", RegexOptions.IgnoreCase); t = Regex.Replace(t, @"\b(it|that|what|there|he|she|who|where|here|how|let)[l1|]s\b", "$1's", RegexOptions.IgnoreCase); t = Regex.Replace(t, @"\b(you|we|they)[l1|](re|ve|ll)\b", "$1'$2", RegexOptions.IgnoreCase); return Regex.Replace(t, @"\b[Il][l1|](m|ve|ll)\b", "I'$1"); }
        static async Task Lee(string[] rutas)
        {
            if (haciendo != "" || o == null) return; if (!Puede) { V.Di("Antes hay que bajar el traductor de " + Idi.Nombre.ToLower() + ".", true); return; } if (!LectorOcr.Hay(Idi.Ocr)) { V.Di("A este Windows le falta el lector de texto.", true); return; } var ob = o; int a0 = ob.Fotos.Count, l0 = ob.L.Count; await Paginas(rutas, false); if (ob.Fotos.Count == a0) { pag = "leer"; V.Construir(); return; } pag = "leer"; parar = false; var id = Idi; try
            {
                var todas = ob.Fotos.Skip(a0).ToList(); var fr = new List<Frase>(); for (int i = 0; i < todas.Count && !parar; i++)
                {
                    var n = todas[i]; haciendo = "Leyendo la página " + (i + 1) + " de " + todas.Count + "…"; pct = i / (double)todas.Count; V.Construir(); fr.AddRange(await Task.Run(() =>
                    {
                        var r = new List<Frase>(); using (var b = Carga(Path.Combine(Dir(ob), n))) { var vs = Busca(b); if (vs.Count == 0) vs.Add(new RectangleF(0, 0, 1, 1)); if (id.Id == "ja") vs = vs.GroupBy(v => Math.Round((v.Y + v.Height / 2) * 8)).SelectMany(g => g.OrderByDescending(v => v.X)).ToList(); foreach (var v in vs) { if (parar) break; var c = EnPixeles(v, b.Size); using (var t = Trozo(b, c, c.Width, c.Height)) foreach (var g in Globos(LectorOcr.Sueltas(t, id), id.Pegado, id.Id == "ja")) r.Add(new Frase { Id = Nuevo(), Quien = SIN, Orig = Normal(g.Texto, id.Id == "en"), Foto = n, R = new double[] { v.X, v.Y, v.Width, v.Height }, B = new double[] { (c.X + g.Caja.X) / b.Width, (c.Y + g.Caja.Y) / b.Height, g.Caja.Width / b.Width, g.Caja.Height / b.Height } }); } } return r;
                    }));
                }
                if (fr.Count > 500) fr = fr.Take(500).ToList(); if (id.Id != "es" && fr.Count > 0 && !parar) { haciendo = "Pasándolo al español…"; V.Construir(); for (int i = 0; i < fr.Count && !parar; i += 20) { var x = fr.Skip(i).Take(20).ToList(); var t = await TraductorMotor.Traducir(id.Id, x.Select(f => f.Orig).ToArray()); for (int k = 0; k < x.Count; k++) x[k].Texto = Normal(t[k], false); pct = Math.Min(1, (i + 20.0) / fr.Count); barra?.Invalidate(); } } else foreach (var f in fr) { f.Texto = f.Orig; f.Orig = ""; }
                fr.RemoveAll(f => string.IsNullOrWhiteSpace(f.Texto)); if (parar) { V.Di("Parado."); return; } if (fr.Count == 0) { V.Di("No he encontrado letras en esas páginas. Puedes escribir tú el guion.", true); return; } ob.L.AddRange(fr); ob.Va = l0; Escribir(); pag = "quien"; V.Di(fr.Count == 1 ? "He encontrado un bocadillo." : "He encontrado " + fr.Count + " bocadillos.");
            }
            finally { haciendo = ""; Guarda(); V.Construir(); }
        }
        /// el guion escrito, a partir de las frases (al revés que Poner)
        static void Escribir() { o.Guion = string.Join("\r\n", o.L.Select(f => f.Quien + (f.Nota != "" ? " (" + f.Nota + ")" : "") + ": " + Regex.Replace(f.Texto, @"\s+", " "))); Guarda(); }

        // ---------- pantallas ----------
        static void Leer_()
        {
            int w = V.Ancho - 24, y = 4; V.B("‹ VOLVER", 4, y, 100, 28, () => A("guion"), 8.5, false, haciendo != ""); V.T("SACAR EL GUION DE UN CÓMIC", 118, y + 3, w - 120, 24, 13, Vista.Acento, true); y += 46;
            if (haciendo != "") { barra = V.Pinta(4, y, w - 140, 40, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 140, 40); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)((w - 140) * pct), 40); using (var f = G.FntP("Arial", 11, FontStyle.Bold)) g.DrawString(haciendo, f, Brushes.White, 10, 11); }); V.B("PARAR", w - 126, y, 130, 40, () => parar = true, 10); return; }
            y = V.Parrafo("Leo los bocadillos, los paso al español y le pongo a cada frase su viñeta. Luego me dices quién habla.", 6, y, w, 11, Vista.Blanco) + 12; V.T("¿EN QUÉ IDIOMA ESTÁ?", 6, y, 300, 20, 10, Color.White, true); y += 24; int c = 0, bw = (w - 18) / 4; foreach (var (id, n) in new[] { ("en", "INGLÉS"), ("es", "YA EN ESPAÑOL") }.Concat(TraductorMotor.Idiomas.Where(i => i.Id != "en" && LectorOcr.Hay(i.Ocr)).Select(i => (i.Id, i.Nombre.ToUpper())))) { var i = id; V.B(n, 4 + c % 4 * (bw + 6), y + c / 4 * 36, bw, 30, () => { idioma = i; V.Construir(); }, 9, idioma == id); c++; } y += (c + 3) / 4 * 36 + 14;
            if (!Puede) { if (TraductorMotor.Instalando != "") { V.T(TraductorMotor.Detalle, 6, y + 5, w - 130, 22, 10, Color.White); V.B("PARAR", w - 106, y, 110, 28, TraductorMotor.Cancelar); Dictar.Otra(V); } else { var id = idioma; V.B("BAJAR EL TRADUCTOR (" + TraductorMotor.Mb(id) + " MB)", 4, y, 280, 34, () => { V.Hacer(async () => { if (!await TraductorMotor.Instalar(id)) V.Di("No he podido: " + TraductorMotor.UltimoError, true); V.Construir(); }); V.Construir(); }, 9.5, true); V.T("Una sola vez. Luego va sin internet.", 296, y + 8, w - 298, 20, 9.5, Vista.Gris); } return; }
            V.B("ELEGIR LAS PÁGINAS", 4, y, 260, 46, () => { using (var d = Abrir()) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Lee(d.FileNames)); }, 12, true); V.T("o suéltalas aquí: imágenes o un .cbz", 278, y + 13, w - 280, 20, 10.5, Vista.Gris); y += 66; V.Parrafo("Las letras muy dibujadas o torcidas a veces las leo mal: podrás corregirlas. Si un cómic no es tuyo, pide permiso antes de publicar tu doblaje, y di de quién es.", 6, y, w, 9.5, Vista.Gris);
        }
        static void Quien_()
        {
            int w = V.Ancho - 24, y = 4, n = o.L.Count; if (n == 0) { pag = "leer"; Leer_(); return; } o.Va = Math.Max(0, Math.Min(n - 1, o.Va)); var f = o.L[o.Va]; int fa = o.L.Count(x => x.Quien == SIN); V.B("CAMBIAR EL GUION", 4, y, 150, 28, () => A("guion"), 8.5); V.T((o.Va + 1) + " de " + n + (fa == 0 ? "  ·  ¡ya están!" : "  ·  faltan " + fa), 168, y + 5, 240, 20, 10, fa == 0 ? Vista.Verde : Vista.Gris, true); V.B("A GRABAR", w - 146, y, 150, 28, () => { o.Va = 0; Escribir(); A("graba"); }, 9.5, fa == 0); y += 36;
            int al = V.H - 92 - y - 222; var im = Mini(o.Va, w * 2, al * 2); var vi = Vineta(o.Va); V.Pinta(4, y, w, al, g => { if (im == null || vi == null) return; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.AntiAlias; float k = Math.Min(w / (float)im.Width, al / (float)im.Height), iw = im.Width * k, ih = im.Height * k, x0 = (w - iw) / 2, y0 = (al - ih) / 2; g.DrawImage(im, x0, y0, iw, ih); if (f.B == null || f.B.Length != 4) return; var v = vi.Value.r; var q = new RectangleF(x0 + (float)((f.B[0] - v.X) / v.Width) * iw - 6, y0 + (float)((f.B[1] - v.Y) / v.Height) * ih - 6, (float)(f.B[2] / v.Width) * iw + 12, (float)(f.B[3] / v.Height) * ih + 12); using (var p = new Pen(Color.Black, 5)) g.DrawRectangle(p, q.X, q.Y, q.Width, q.Height); using (var p = new Pen(Tema.TC(255), 3)) g.DrawRectangle(p, q.X, q.Y, q.Width, q.Height); }); y += al + 8;
            V.B("‹", 4, y, 34, 32, () => Salta(-1), 12, false, o.Va == 0); V.Caja("frase", f.Texto, "", 44, y + 1, w - 84, 400, t => { f.Texto = t.Trim() == "" ? f.Texto : t.Trim(); }, t => { Escribir(); V.Di("Cambiada."); }); V.B("›", w - 30, y, 34, 32, () => Salta(1), 12, false, o.Va == n - 1); y += 38; if (f.Orig != "") V.T("Ponía: " + f.Orig, 46, y, w - 90, 18, 9.5, Vista.Gris); y += 24;
            V.T("¿QUIÉN LO DICE?", 6, y, 200, 20, 10, Color.White, true); V.B("NO SE DICE", w - 262, y - 4, 110, 26, () => { o.L.Remove(f); o.Va = Math.Min(o.Va, o.L.Count - 1); Escribir(); V.Construir(); }, 8.5); V.B("VA CON LA DE ANTES", w - 146, y - 4, 150, 26, () => { var a = o.L[o.Va - 1]; a.Texto = (a.Texto + " " + f.Texto).Trim(); a.Orig = (a.Orig + " " + f.Orig).Trim(); o.L.Remove(f); o.Va--; Escribir(); V.Construir(); }, 8.5, false, o.Va == 0); y += 28;
            var ns = Nombres(); int bw = (w - 18) / 4, k2 = 0; foreach (var q in ns.Take(11)) { var qq = q; V.B((k2 < 9 ? (k2 + 1) + "  " : "") + q, 4 + k2 % 4 * (bw + 6), y + k2 / 4 * 34, bw, 28, () => Dice(qq), 9, q == f.Quien); k2++; } if (k2 < 12) { var cj = V.Caja("nombre", "", "otro nombre + Intro", 4 + k2 % 4 * (bw + 6), y + k2 / 4 * 34, bw, 28, null, t => { t = Regex.Replace(Regex.Replace(t, @"[^\p{L}\d .'’_\-]", ""), @"\s+", " ").Trim(' ', '-'); if (t.Length > 26) t = t.Substring(0, 26).Trim(); if (t.Any(char.IsLetter)) Dice(t); }); if (ns.Count == 0) V.F?.BeginInvoke((Action)(() => { if (!cj.IsDisposed) cj.Focus(); })); }
        }
        static List<string> Nombres() => o.L.Select(f => f.Quien).Where(q => q != SIN).Concat(nuevos).Distinct().ToList();
        static void Dice(string q) { if (!nuevos.Contains(q)) nuevos.Add(q); o.L[o.Va].Quien = q; int s = Enumerable.Range(1, o.L.Count).Select(k => (o.Va + k) % o.L.Count).Where(k => o.L[k].Quien == SIN).DefaultIfEmpty(-1).First(); if (s >= 0) o.Va = s; else V.Di("Ya están todos. Dale a A GRABAR."); Escribir(); V.Construir(); }
        static bool Numero(KeyEventArgs e) { int k = e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9 ? e.KeyCode - Keys.D1 : e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad9 ? e.KeyCode - Keys.NumPad1 : -1; var ns = Nombres(); if (k < 0 || k >= ns.Count) return false; Control c = V.F.ActiveControl; while (c is ContainerControl cc && cc.ActiveControl != null) c = cc.ActiveControl; if (c is TextBox) return false; Dice(ns[k]); return true; }
    }
}
