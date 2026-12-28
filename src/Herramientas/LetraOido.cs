// =====================================================================
//  QUE LA ESCUCHE EL PC (27/12/2026, el usuario: «que tenga más timing»). Botón en Letra flotante > CANCIÓN. Solo con su clic: gasta gráfica medio minuto.
//  La IA de los subtítulos (Whisper, ATexto.Oir) oye la canción y dice cuándo suena cada palabra. Con eso, tres casos (Colocar):
//   1) hay letra por frases: se quedan su texto y sus frases; se corrige lo que vaya adelantada o atrasada, y las palabras van a su segundo.
//   2) hay texto sin tiempos, o de otra versión (Guardada.Texto): se casa letra a letra con lo oído (Casar) y se pone donde toca.
//   3) no hay nada: se escribe lo oído (Escribir), y se avisa de que puede llevar fallos.
//  De lo oído solo se usa CUÁNDO: el texto bueno es el escrito. Donde la IA no entiende, se reparte entre lo que sí. Si cuadra poco, no se toca nada.
//  El sonido sale del archivo. Con YouTube Music y Spotify la oye mientras suena, entera (Grabar), en un .wav temporal que se borra: descargarla no siempre se puede.
//  La letra de antes se guarda (Guardada.Antes) para el botón de volver.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static partial class Letra
    {
        // ---------- casar lo escrito con lo oído ----------
        class Ficha { public int L, I, N; public string P; public double T = -1; }   // una palabra (o un signo en japonés y chino): línea, sitio en el texto, letras, pelada, y cuándo suena
        static bool Junta(char c) => c >= 0x2E80 && c < 0xA000 || c >= 0xF900 && c < 0xFB00;   // escrituras sin espacios: cada signo cuenta como una palabra
        static List<Ficha> Fichas(IList<Linea> l)
        {
            var r = new List<Ficha>(); for (int k = 0; k < l.Count; k++) { var t = l[k].Texto; for (int i = 0; i < t.Length;) { if (char.IsWhiteSpace(t[i])) { i++; continue; } int j = i + 1; if (!Junta(t[i])) while (j < t.Length && !char.IsWhiteSpace(t[j]) && !Junta(t[j])) j++; var p = Pedido.Plano(t.Substring(i, j - i)).Replace(" ", ""); if (p != "") r.Add(new Ficha { L = k, I = i, N = j - i, P = p }); i = j; } } return r;
        }
        /// pone T a las palabras que se reconocen en lo oído. ventana(línea) = entre qué segundos puede estar (null = donde sea). Devuelve cuántas de cada cien
        static double Casar(List<Ficha> f, List<(double s, double e, string t)> oido, Func<int, (double, double)> ventana)
        {
            var A = new List<(char c, int f, int k)>(); for (int i = 0; i < f.Count; i++) for (int k = 0; k < f[i].P.Length; k++) A.Add((f[i].P[k], i, k));
            var B = new List<(char c, double t, bool ini)>(); foreach (var o in oido) { var p = Pedido.Plano(o.t).Replace(" ", ""); for (int k = 0; k < p.Length; k++) B.Add((p[k], o.s + (o.e - o.s) * k / p.Length, k == 0)); }
            int n = A.Count, m = B.Count; if (n == 0 || m == 0 || (long)n * m > 60000000) return 0; var de = new byte[n + 1, m + 1]; float[] an = new float[m + 1], ah = new float[m + 1]; const float Salto = -0.55f;
            var ve = f.Select(x => ventana?.Invoke(x.L) ?? (-1e9, 1e9)).ToArray(); for (int j = 1; j <= m; j++) { an[j] = an[j - 1] + Salto; de[0, j] = 2; }
            for (int i = 1; i <= n; i++)
            {
                ah[0] = an[0] + Salto; de[i, 0] = 1; var a = A[i - 1]; var (v0, v1) = ve[a.f]; bool sigue = a.k > 0;
                for (int j = 1; j <= m; j++)
                {
                    var b = B[j - 1]; float d = -9; if (b.t >= v0 && b.t <= v1) d = a.c == b.c ? (de[i - 1, j - 1] == 3 ? 2f : a.k == 0 && b.ini ? 1.8f : 1.1f) : -1.4f; d += an[j - 1]; float x = an[j] + Salto, y = ah[j - 1] + Salto;
                    if (d >= x && d >= y) { ah[j] = d; de[i, j] = a.c == b.c ? (byte)3 : (byte)4; } else if (x >= y) { ah[j] = x; de[i, j] = 1; } else { ah[j] = y; de[i, j] = 2; }
                }
                var q = an; an = ah; ah = q;
            }
            var va = new List<(int k, double t)>[f.Count]; for (int i = n, j = m; i > 0 && j > 0;) { int d = de[i, j]; if (d == 3) { var a = A[i - 1]; (va[a.f] ??= new List<(int, double)>()).Insert(0, (a.k, B[j - 1].t)); } if (d >= 3) { i--; j--; } else if (d == 1) i--; else j--; }
            int si = 0; for (int i = 0; i < f.Count; i++)
            {
                var v = va[i]; f[i].T = -1; if (v == null) continue; int l = f[i].P.Length; if (v.Count < l * 0.6 || v[v.Count - 1].t - v[0].t > 2.5) continue;
                if (l == 1 && !(i > 0 && va[i - 1] != null && f[i - 1].L == f[i].L || i + 1 < f.Count && va[i + 1] != null && f[i + 1].L == f[i].L)) continue;   // una letra suelta casa con cualquier cosa
                f[i].T = Math.Max(0, v[0].t - v[0].k * 0.06); si++;
            }
            return si * 100.0 / f.Count;
        }
        public static double Oido = 0.4;   // cuánto se hace caso a la IA y cuánto al reparto a ojo dentro de una frase
        const double Tarda = 0.18;   // Whisper adelanta el principio de las frases (medido con 9 canciones de tiempos conocidos: de 0,11 a 0,33 s); las palabras de dentro, no
        static double Medio(List<double> l) { if (l.Count == 0) return 0; l.Sort(); return l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2; }
        /// lo que pesa una palabra al cantarla: sus sílabas cuentan más que sus letras
        static double Peso_(string p) => Junta(p.Length > 0 ? p[0] : ' ') ? 1 : 0.35 + Math.Max(1, Regex.Matches(p, "[aeiouy]+").Count) * 0.75 + p.Length * 0.05;
        public class Colocada { public List<Linea> Lineas; public double Cuadra, Movida; public bool Vale; }
        /// letra + palabras oídas → la misma letra con cada palabra en su segundo. conTiempos = las frases ya traían el suyo (de esta misma versión)
        public static Colocada Colocar(List<Linea> letra, List<(double s, double e, string t)> oido, bool conTiempos, double dura)
        {
            var l = letra.Where(x => x.Texto != "" || conTiempos).Select(x => new Linea { T = x.T, Texto = x.Texto }).ToList(); var f = Fichas(l); var r = new Colocada { Lineas = l }; if (f.Count == 0 || oido.Count == 0) return r;
            r.Cuadra = Casar(f, oido, conTiempos ? k => (l[k].T - 3.5, (k + 1 < l.Count ? l[k + 1].T : l[k].T + 8) + 3.5) : (Func<int, (double, double)>)null); var por = f.GroupBy(x => x.L).ToDictionary(g => g.Key, g => g.ToList());
            // dentro de una frase, lo que cae lejos de las demás es un error
            foreach (var g in por.Values) { var c = g.Where(x => x.T >= 0).ToList(); double med = Medio(c.Select(x => x.T).ToList()), lim = 2.5 + g.Count * 0.45; foreach (var x in c) if (Math.Abs(x.T - med) > lim) x.T = -1; }
            // tras un rato de música, Whisper estira la primera palabra hacia atrás: se la acerca a la segunda
            foreach (var g in por.Values) for (int i = Math.Min(2, g.Count - 2); i >= 0; i--) if (g[i].T >= 0 && g[i + 1].T >= 0) { double cabe = 0.35 + Peso_(g[i].P) * 0.3; if (g[i + 1].T - g[i].T > cabe + 0.45) g[i].T = g[i + 1].T - cabe; }
            if (conTiempos)
            {   // ¿va toda adelantada o atrasada? la diferencia del medio, y solo si casi todas dicen lo mismo
                var difs = por.Where(g => g.Value[0].T >= 0).Select(g => g.Value[0].T + Tarda - l[g.Key].T).ToList(); double m = Medio(difs.ToList()); bool claro = difs.Count >= 5 && Medio(difs.Select(x => Math.Abs(x - m)).ToList()) < 0.45; if (!claro || Math.Abs(m) < 0.3) m = 0; r.Movida = m; r.Vale = r.Cuadra >= 25;
                foreach (var x in l) x.T = Math.Max(0, x.T + m);
                foreach (var g in por) { var x0 = g.Value[0]; double t = l[g.Key].T; if (x0.T >= 0 && Math.Abs(x0.T + Tarda - t) < 0.35) l[g.Key].T = (t * 2 + x0.T + Tarda) / 3; double fin = g.Key + 1 < l.Count ? l[g.Key + 1].T + 0.3 : dura; foreach (var x in g.Value) if (x.T >= 0 && (x.T < t - 0.4 || x.T > fin)) x.T = -1; x0.T = l[g.Key].T; }
            }
            else
            {
                r.Vale = r.Cuadra >= 35; var bien = new List<int>(); foreach (var k in por.Keys.OrderBy(x => x)) { var g = por[k]; var c = g.Where(x => x.T >= 0).ToList(); if (c.Count == 0 || c.Count < g.Count * 0.3) { foreach (var x in g) x.T = -1; continue; } int i = g.IndexOf(c[0]); double antes = g.Take(i).Sum(x => Peso_(x.P)) * 0.2; l[k].T = Math.Max(0, c[0].T - antes + (i == 0 ? Tarda : 0.05)); bien.Add(k); }
                if (bien.Count < 2) { r.Vale = false; return r; }
                // las frases que no se han entendido, entre las que sí: seguidas y sin pasarse de lo que se tarda en cantarlas
                double Largo(int k) => 0.4 + por[k].Sum(x => Peso_(x.P)) * 0.24; double Acaba(int k) { var g = por[k]; var c = g.Last(x => x.T >= 0); return c.T + 0.2 + g.Skip(g.IndexOf(c)).Sum(x => Peso_(x.P)) * 0.22; }
                var todas_ = por.Keys.OrderBy(x => x).ToList(); for (int i = 0; i < todas_.Count;)
                {
                    if (bien.Contains(todas_[i])) { i++; continue; } int j = i; while (j < todas_.Count && !bien.Contains(todas_[j])) j++; double suma = todas_.Skip(i).Take(j - i).Sum(Largo), a = i > 0 ? Acaba(todas_[i - 1]) : -1, b = j < todas_.Count ? l[todas_[j]].T : dura; if (a < 0) a = Math.Max(0, b - suma); double k_ = Math.Min(1.25, Math.Max(0.05, (b - a) / suma)); for (int q = i; q < j; q++) { l[todas_[q]].T = a; a += Largo(todas_[q]) * k_; } i = j;
                }
                foreach (var g in por.Values) g[0].T = l[g[0].L].T; for (int i = 1; i < l.Count; i++) if (l[i].T <= l[i - 1].T) l[i].T = l[i - 1].T + 0.05;
            }
            // cada palabra: las oídas en su sitio y las demás repartidas entre ellas
            foreach (var p in por)
            {
                var g = p.Value; var x = l[p.Key]; double sig = p.Key + 1 < l.Count ? l[p.Key + 1].T : Math.Max(x.T + 0.5, Math.Min(dura, x.T + 8)); double ult = x.T; g[0].T = x.T; var (ojo, _) = AOjo(g.Select(q => x.Texto.Substring(q.I, q.N)).ToList(), x.T, sig); for (int i = 1; i < g.Count; i++) if (g[i].T >= 0) g[i].T = Math.Abs(g[i].T - ojo[i]) < 1.5 ? g[i].T * Oido + ojo[i] * (1 - Oido) : g[i].T;   // cada uno se equivoca por su lado: la media acierta más que cualquiera de los dos
                foreach (var q in g.Skip(1)) { if (q.T >= 0 && (q.T <= ult + 0.03 || q.T >= sig - 0.03)) q.T = -1; if (q.T >= 0) ult = q.T; }
                int uo = g.FindLastIndex(q => q.T >= 0); double fin = Math.Min(sig, g[uo].T + 0.15 + g.Skip(uo).Sum(q => Peso_(q.P)) * 0.26); if (fin <= g[uo].T) fin = g[uo].T + 0.1;
                for (int i = 0; i < g.Count;) { int j = i + 1; while (j < g.Count && g[j].T < 0) j++; double a = g[i].T, b = j < g.Count ? g[j].T : fin, su = g.Skip(i).Take(j - i).Sum(q => Peso_(q.P)), va = 0; for (int q = i; q < j; q++) { g[q].T = a + (b - a) * va / su; va += Peso_(g[q].P); } i = j; }
                x.Pals = g.Select(q => (q.T, q.I)).ToList(); if (x.Pals[0].Item2 > 0) x.Pals[0] = (x.Pals[0].Item1, 0); x.Fin = fin; x.DeVerdad = true;
            }
            return r;
        }
        /// no hay letra en ningún sitio: lo oído, partido en frases
        public static List<Linea> Escribir(List<(double s, double e, string t)> oido)
        {
            var r = new List<Linea>(); var li = new Linea(); double ant = 0; void Cierra() { if (li.Texto != "") { li.Fin = ant; li.DeVerdad = true; r.Add(li); } li = new Linea(); }
            for (int n = 0; n < oido.Count; n++)
            {
                var (s, e, t) = oido[n]; if (n + 1 < oido.Count && oido[n + 1].s - s > 1.6 && oido[n + 1].s - e < 0.3 && (n == 0 || char.IsUpper(t[0]))) s = oido[n + 1].s - 0.6;   // lo mismo, sin saber la letra
                bool junto = li.Texto == "" || Junta(t[0]) || Regex.IsMatch(t, @"^[,.;:!?…%)»'’、。]"); if (li.Texto != "") { char u = li.Texto[li.Texto.Length - 1]; int lar = li.Texto.Length * (Junta(u) ? 2 : 1); if (!Regex.IsMatch(t, @"^[,.;:!?…'’、。]") && (s - ant > 0.9 || ".?!…。".IndexOf(u) >= 0 && lar > 8 || ",;:、".IndexOf(u) >= 0 && lar > 26 || lar > 24 && s - ant > 0.35 || lar > 30 && char.IsUpper(t[0]) && t.Length > 1 || lar > 52)) { Cierra(); junto = true; } }
                if (li.Texto == "") li.T = s + Tarda; if (!junto) li.Texto += " "; li.Pals.Add((li.Pals.Count == 0 ? s + Tarda : Math.Max(s, li.Pals[li.Pals.Count - 1].t + 0.02), li.Texto.Length)); li.Texto += t; ant = e;
            }
            Cierra(); foreach (var x in r) x.Texto = x.Texto.TrimEnd(',', ' ', '.'); return r.Where(x => Pedido.Plano(x.Texto) != "").ToList();
        }
        /// líneas con palabras → .lrc ampliado, que es como se guardan
        public static string ALrc(IEnumerable<Linea> l)
        {
            string S(double s) => ((int)(s / 60)).ToString("00") + ":" + (s % 60).ToString("00.000", CultureInfo.InvariantCulture); var sb = new StringBuilder();
            foreach (var x in l) { sb.Append('[').Append(S(x.T)).Append(']'); for (int i = 0; i < x.Pals.Count; i++) sb.Append('<').Append(S(x.Pals[i].t)).Append('>').Append(x.Texto.Substring(x.Pals[i].i, (i + 1 < x.Pals.Count ? x.Pals[i + 1].i : x.Texto.Length) - x.Pals[i].i)); if (x.Pals.Count == 0) sb.Append(x.Texto); else sb.Append('<').Append(S(x.Fin)).Append('>'); sb.Append('\n'); } return sb.ToString();
        }

        // ---------- escucharla de verdad ----------
        static CancellationTokenSource oyendo; static string oyeDice = "", oyeDe = ""; public static bool Oyendo => oyendo != null; public static string OyeDice => oyeDice;
        public static Func<string, CancellationToken, Task<List<object[]>>> PruebaOir; public static Func<Cancion, CancellationToken, Task<(string, double)>> PruebaGrabar; public static Action<int[], double> PruebaTrozo;
        static void Oye(string t) { oyeDice = t; if (oyeDe == clave || oyeDe == "") Di(t); PonOido(); }
        /// el botón: empieza a escuchar, o para si ya estaba
        /// texto = una letra pegada por la persona: se coloca esa
        public static async Task Escuchar(string texto = null, bool sola = false)
        {
            if (oyendo != null) { oyendo.Cancel(); return; } var c = actual; var k = clave; oyeDe = k; if (c == null || guardada == null) { Oye(c == null ? "Pon antes una canción." : "Espera a que acabe de buscar la letra."); return; }
            if (PruebaOir == null && !Subs.Modelos.Any(Subs.HayModelo)) { Oye("Hace falta la IA de los subtítulos: Ajustes > Descargas. Es gratis y se queda en tu PC."); return; } if (c.Dura > 900) { Oye("Es demasiado larga para escucharla (15 minutos como mucho)."); return; }
            var ct = (oyendo = new CancellationTokenSource()).Token; string wav = null; var g0 = guardada; var g = texto == null ? g0 : new Guardada { Texto = texto, Estilo = g0.Estilo };
            try
            {
                double desde = 0; string de = c.Ruta; if (de == "" || !File.Exists(de)) { (wav, desde) = await (PruebaGrabar != null ? PruebaGrabar(c, ct) : Grabar(c, ct, sola)); de = wav; }
                Oye("Entendiendo la letra… unos segundos."); var o = PruebaOir != null ? await PruebaOir(de, ct) : await ATexto.Oir(de, "auto", (f, p) => { }, ct); var oi = o.Select(x => (Convert.ToDouble(x[0]) + desde, Convert.ToDouble(x[1]) + desde, (string)x[2])).ToList(); ct.ThrowIfCancellationRequested();
                var (lrc, dice) = await Task.Run(() => Decide(g, oi, c.Dura, texto != null)); if (lrc == null) { if (texto == null && g.Lrc == "") { g.Sorda = true; Guardar(c, g); } Oye(dice); return; }   // Sorda = ya se ha intentado: no se escucha sola otra vez
                var n = new Guardada { Lrc = lrc, Antes = g0.Oida ? g0.Antes : g0.Lrc, AjusteAntes = g0.Oida ? g0.AjusteAntes : g0.Ajuste, Texto = g.Texto, Trad = g0.Trad, Estilo = g.Estilo, Oida = true, Elegida = true, Corregida = texto == null && g0.Corregida }; Guardar(c, n); if (k == clave) Ponla(n); Oye(dice);
            }
            catch (OperationCanceledException) { Oye("He dejado de escuchar. La letra sigue como estaba."); }
            catch (ATexto.Aviso ex) { Oye(ex.Message); }
            catch (Exception ex) { App.Log("letra oir", ex); Oye("No he podido escucharla. La letra sigue como estaba."); }
            finally { if (wav != null) try { File.Delete(wav); } catch { } oyendo = null; PonOido(); }
        }
        /// canción sin letra y ajuste puesto (LetOirSola, apagado de serie): se escucha sin pulsar nada. Nunca jugando. Las que solo suenan, si se han pillado desde el principio; si no, la próxima vez
        static void OirSola()
        {
            var c = actual; if (!App.Aj.LetOirSola || !App.Aj.LetActivo || c == null || guardada == null || guardada.Lrc != "" || guardada.Sorda || guardada.Estado.Contains("instrumental") || Oyendo || Clips.Jugando || c.Dura < 30 && PruebaFuente == null) return;
            if (PruebaOir == null && !Subs.Modelos.Any(Subs.HayModelo)) return; bool archivo = c.Ruta != "" && File.Exists(c.Ruta); if (!archivo && c.Va > 5) { Di("Sin letra. La próxima vez que la pongas desde el principio, la escucho."); return; } _ = Escuchar(null, true);
        }
        /// las que son de la persona: oídas, pegadas o elegidas
        public static List<string> LasMias() => De(Dir); static List<string> De(string dir) => !Directory.Exists(dir) ? new List<string>() : Directory.GetFiles(dir, "*.json").Where(f => { try { if (Path.GetFileNameWithoutExtension(f).Length != 24 || new FileInfo(f).Length > 2000000) return false; var t = File.ReadAllText(f, Encoding.UTF8); return t.Contains("\"Elegida\":true") || t.Contains("\"Oida\":true"); } catch { return false; } }).ToList();
        public static string PruebaDePruebas;
        /// la versión normal recoge, una vez, las de la de pruebas. No pisa ninguna que ya tenga letra
        static void TraerDePruebas()
        {
            if (PruebaDePruebas == null && (Lab.Activo || App.Aj.LetDePruebas || DirPrueba != "")) return; try
            {
                var de = PruebaDePruebas ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "c00lgui-PRUEBAS", "letras"); foreach (var f in De(de)) { var a = Path.Combine(Dir, Path.GetFileName(f)); if (File.Exists(a) && !File.ReadAllText(a, Encoding.UTF8).Contains("\"Lrc\":\"\"")) continue; Directory.CreateDirectory(Dir); File.Copy(f, a, true); } App.Aj.LetDePruebas = true; App.Aj.Guardar();
            }
            catch (Exception ex) { App.Log("letras de pruebas", ex); }
        }
        /// qué letra queda y qué se le dice a la persona; null = no se toca nada
        static (string, string) Decide(Guardada g, List<(double s, double e, string t)> oi, double dura, bool pegada = false)
        {
            var base_ = Leer(!g.Oida || g.Corregida && g.Antes != "" ? g.Lrc : g.Antes); bool con = base_.Any(x => x.Texto != "");
            if (con)
            {   // solo se toca si va toda corrida: dentro de una frase, la IA no acierta más que el reparto por sílabas (medido)
                bool deverdad = base_.Any(x => x.DeVerdad); var r = Colocar(base_, oi, true, dura); if (!r.Vale) return (null, "He entendido muy poco (mucha música o voces muy tapadas). La letra sigue como estaba."); string mov = Math.Abs(r.Movida) < 0.05 ? "" : $" Iba {Math.Abs(r.Movida).ToString("0.0", new CultureInfo("es-ES"))} s {(r.Movida > 0 ? "adelantada" : "atrasada")}: corregido.";
                if (mov == "") return (null, "La he escuchado y ya va en su sitio: no toco nada.");
                if (deverdad) { foreach (var x in base_) { x.T = Math.Max(0, x.T + r.Movida); if (x.Fin > 0) x.Fin += r.Movida; x.Pals = x.Pals.Select(p => (Math.Max(0, p.t + r.Movida), p.i)).ToList(); } return (ALrc(base_), "Hecho." + mov); }
                return (ALrc(r.Lineas), "Hecho." + mov);
            }
            var tx = (g.Texto ?? "").Replace("\r", "").Split('\n').Select(x => x.Trim()).Where(x => x != "" && !Regex.IsMatch(x, @"^\[[^\]]*\]$")).Select(x => new Linea { Texto = x }).ToList();
            if (tx.Count > 0) { var r = Colocar(tx, oi, false, dura); if (r.Vale) return (ALrc(r.Lineas), "Hecho: he puesto cada frase donde se canta."); if (pegada) return (null, "Lo que oigo no se parece a esa letra. La dejo como estaba: puedes marcarla tú con el espacio."); }
            var es = Escribir(oi); if (es.Count < 4) return (null, "No he entendido letra en esta canción."); return (ALrc(es), "Hecho: no había letra y la he escrito de oído. Si hay fallos, se arreglan en LETRA ENTERA > CORREGIR.");
        }
        static void Ponla(Guardada g) { guardada = g; lineas = Leer(g.Lrc); PonerVistas(); vista = int.MinValue; if (pestana == "cancion" && hoja != null && !hoja.IsDisposed) Pestana(); Refrescar(); RefrescarEntera(); }
        public static bool HayAntes => guardada != null && guardada.Oida;
        /// deja la letra como estaba antes de escucharla
        public static void VolverAntes()
        {
            if (!HayAntes || actual == null) return; var g = new Guardada { Lrc = guardada.Antes ?? "", Ajuste = guardada.AjusteAntes, Texto = guardada.Texto, Trad = guardada.Trad, Estilo = guardada.Estilo, Elegida = (guardada.Antes ?? "") != "", Estado = "Sin letra. Puedes pedirle a tu PC que la escuche." }; Guardar(actual, g); Ponla(g); oyeDe = clave; Oye("La letra está como antes de escucharla.");
        }
        /// lo que suena en el PC, desde el principio de la canción hasta el final. Devuelve el .wav y en qué segundo de la canción empieza
        static async Task<(string, double)> Grabar(Cancion c, CancellationToken ct, bool sola)
        {
            if (c.Dura <= 0) throw new ATexto.Aviso("Ese programa no dice por dónde va la canción: así no puedo."); var k = clave; string f = Path.Combine(Path.GetTempPath(), "letra_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".wav"); bool bien = false; GrabaSonido g = null;
            try
            {
                if (c.Va > 4 && !sola) { if (!c.Fuera) { Musica.SaltarA(0); Oye("Vuelve a empezar: la escucho mientras suena…"); await Task.Delay(1500, ct); } int t0 = App.Ahora; while (clave == k && actual.Va > 4) { Oye("Ponla desde el principio y empiezo a escuchar."); if (unchecked(App.Ahora - t0) > 60000) throw new ATexto.Aviso("No ha vuelto a empezar. Cuando la pongas desde el principio, pulsa otra vez."); await Task.Delay(200, ct); } }
                long q0 = GrabaSonido.Ahora100(); int e0 = App.Ahora; g = PruebaTrozo == null ? new GrabaSonido(true, q0, 20) : null; int alto = 0; double Van() => unchecked(App.Ahora - e0) / 1000.0; double hecho = 0; var dif = new List<double>(); bool hubo = false;
                using (var o = File.Create(f)) using (var w = new BinaryWriter(o))
                {
                    w.Write(new byte[44]); void Saca(double hasta) { int n = (int)((hasta - hecho) * 48000) / 3 * 3; if (n <= 0) return; var a = new int[n * 2]; (PruebaTrozo ?? g.Sumar)(a, hecho); var s = HuellaSonido.Bajar(a); foreach (var q in s) alto = Math.Max(alto, Math.Abs((int)q)); var b = new byte[s.Length * 2]; Buffer.BlockCopy(s, 0, b, 0, b.Length); w.Write(b); hecho += n / 48000.0; }
                    while (true)
                    {
                        await Task.Delay(250, ct); var a = actual; double v = Van(); bool fin = clave != k || a == null || a.Va > c.Dura - 0.8 || dif.Count > 8 && a.Va < 3 && v > c.Dura * 0.8;
                        if (!fin && a.Suena) { double d = a.Va - v; if (dif.Count > 3 && Math.Abs(d - Medio(dif.ToList())) > 1.5) { await Task.Delay(1200, ct); if (clave == k && actual != null && Math.Abs(actual.Va - Van() - Medio(dif.ToList())) > 1.5 && actual.Va > 3) throw new ATexto.Aviso("La canción ha saltado o se ha parado: tiene que sonar entera. Pulsa otra vez cuando quieras."); } else dif.Add(d); }
                        if (fin) { var me = Medio(dif.ToList()); if (dif.Skip(3).Count(x => Math.Abs(x - me) > 1.5) > 2) throw new ATexto.Aviso("La canción ha saltado: tiene que sonar entera. Pulsa otra vez cuando quieras."); if (v + Medio(dif.ToList()) < c.Dura * 0.85) throw new ATexto.Aviso("Ha cambiado de canción antes de acabar: tiene que sonar entera."); await Task.Delay(300); Saca(Math.Min(v + 0.2, c.Dura - Medio(dif.ToList()))); break; }
                        if (v > c.Dura + 20) throw new ATexto.Aviso("La canción se ha parado: tiene que sonar entera."); if (v - hecho > 5.5) { Saca(hecho + 5); hubo |= alto > 60; } if (v > 25 && !hubo) throw new ATexto.Aviso(g?.Error is string er && er != "" ? "Windows no me deja oír los altavoces." : "No me llega sonido. ¿Está en silencio?");
                        Oye($"Escuchándola mientras suena… {Math.Min(99, (int)(v / c.Dura * 100))} %. No la pares.");
                    }
                    w.Flush(); long l = o.Length - 44; if (alto < 60) throw new ATexto.Aviso("No me llega sonido. ¿Está en silencio?");
                    if (alto < 20000) { double k_ = 26000.0 / alto; var b = new byte[65536]; for (long p = 44; p < o.Length;) { o.Position = p; int n = o.Read(b, 0, b.Length) & ~1; if (n == 0) break; for (int i = 0; i < n; i += 2) { short x = (short)(BitConverter.ToInt16(b, i) * k_); b[i] = (byte)x; b[i + 1] = (byte)(x >> 8); } o.Position = p; o.Write(b, 0, n); p += n; } }   // con el volumen bajito también se tiene que entender
                    o.Position = 0; w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)(36 + l)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write((uint)l);
                }
                bien = true; return (f, Medio(dif));
            }
            finally { g?.Parar(); if (!bien) try { File.Delete(f); } catch { } }
        }

        // ---------- lo que suena en otros programas (Spotify…): Windows dice qué es y por dónde va ----------
        static MediosWin.Cosa fuera; static int fueraVez; static bool fueraMira; public static MediosWin.Cosa PruebaFueraCosa;
        /// lo de Música y, si ahí no suena nada, lo de Spotify y otros programas de música. Los navegadores no cuentan: mandaría títulos de vídeos
        static Cancion Fuente()
        {
            var c = Ahora(); if (PruebaFuente != null || c != null && c.Suena || !App.Aj.LetFuera) return c; if (PruebaFueraCosa != null) fuera = PruebaFueraCosa;
            else if (!fueraMira && unchecked(App.Ahora - fueraVez) > 1000) { fueraMira = true; fueraVez = App.Ahora; Task.Run(() => { try { var x = MediosWin.Mirar(); if (x != null && MediosWin.Navegador(x.Programa)) x = null; if (x != null) fuera = x; else if (fuera != null) fuera.Suena = false; } finally { fueraMira = false; } }); }
            var f = fuera; if (f == null || !f.Suena && c != null) return c; return new Cancion { Titulo = f.Titulo, Artista = f.Artista, Dura = f.Dura, Va = f.Va, Suena = f.Suena, Fuera = true, Imagen = f.Foto };
        }
    }
}
