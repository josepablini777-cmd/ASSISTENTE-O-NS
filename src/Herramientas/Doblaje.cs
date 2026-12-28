// =====================================================================
//  ESTUDIO DE DOBLAJE (28/12/2026; botón c00lgui:doblar): pegas un guion («Marta: ¡corre!») y se graba frase a frase. Cada personaje lleva su voz: la tuya con un efecto de Tu voz en directo, o una que lee (VozLee).
//  Cada proyecto, una carpeta en doblaje\<id>\: guion.json y la toma de cada frase TAL CUAL se grabó (<id de frase>.wav). El efecto, el ruido y el recorte se ponen al oírla o al guardarla: se puede cambiar de voz sin repetir nada.
//  Guardar = una carpeta nueva en Vídeos\Doblajes con un .wav por frase, todo junto y los subtítulos con sus tiempos (el editor los abre).
//  Teclas en la pantalla de grabar: Espacio graba y para; Intro para y graba la siguiente; las flechas cambian de frase. En pruebas el micro no se abre: PruebaMicro.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Doblaje
    {
        public class Frase { public string Id = "", Quien = "", Texto = "", Nota = "", Foto = "", Orig = ""; public bool Toma; public double[] R, B; public double T0, T1, Tono; } public class Papel { public string Voz = "", Lee = ""; public int Semis; }
        public class Obra { public string Id = "", Nombre = "", Guion = "", Musica = "", Video = ""; public bool Quita = true; public int Va, Fuerza = 1; public bool Limpia = true, DePie, Subs = true, Mueve = true; public List<string> Fotos = new List<string>(); public List<Frase> L = new List<Frase>(); public Dictionary<string, Papel> P = new Dictionary<string, Papel>(); }
        public static readonly Vista V = new Vista("Estudio de doblaje", 720, 640, Construir) { Pie = () => haciendo != "" ? haciendo : pag == "quien" ? "Con los números del teclado vas más rápido." : pag == "graba" ? "Espacio: grabar y parar.  Intro: parar y grabar la siguiente.  Flechas: cambiar de frase." : "Tus grabaciones se quedan en este PC.", Tecla = Teclea, Teclado = true, AlEsconder = () => { PararTodo(); if (haciendo == "") Suelta(); }, Soltar = a => { if (o != null && (pag == "leer" || pag == "guion" && o.L.Count == 0)) { bool vi = a.Length == 1 && VentanaPanel.ExtVideo.Contains(Path.GetExtension(a[0]).ToLowerInvariant()); if (haciendo != "") return; deVideo = vi; pag = "leer"; V.Construir(); if (vi) V.Hacer(() => Escucha(a[0])); else V.Hacer(() => Lee(a)); } else if (o != null && pag == "video" && haciendo == "" && a.Length == 1 && EsMusica(a[0])) PonMusica(a[0]); else if (o != null && o.L.Count > 0 && pag != "" && pag != "guion") V.Hacer(() => Paginas(a)); else V.Di("Pega antes el guion y pulsa LISTO. Luego sueltas las páginas.", true); } };
        static Obra o; public static Obra O => o; static string pag = "", quien = "", haciendo = "", cat = "personas"; const int HZ = 48000, MAX = 60;
        static string Raiz => Lab.Ruta("doblaje"); static string Dir(Obra x) => Path.Combine(Raiz, x.Id); static string Toma(Frase f) => Path.Combine(Dir(o), f.Id + ".wav"); static void Guarda() { if (o != null) Almacen.Guardar(Path.Combine("doblaje", o.Id, "guion.json"), o); }
        static List<Obra> Obras() { try { return !Directory.Exists(Raiz) ? new List<Obra>() : new DirectoryInfo(Raiz).GetDirectories().Where(d => Regex.IsMatch(d.Name, "^[0-9a-f]{8}$") && File.Exists(Path.Combine(d.FullName, "guion.json"))).OrderByDescending(d => File.GetLastWriteTime(Path.Combine(d.FullName, "guion.json"))).Select(d => { var x = Almacen.Leer<Obra>(Path.Combine("doblaje", d.Name, "guion.json")); x.Id = d.Name; x.Fotos = (x.Fotos ?? new List<string>()).Where(n => suya.IsMatch(n ?? "") && File.Exists(Path.Combine(d.FullName, n))).ToList(); x.L.RemoveAll(f => f == null || !Regex.IsMatch(f.Id ?? "", "^[0-9a-f]{8}$")); return x; }).ToList(); } catch (Exception ex) { App.Log("doblaje", ex); return new List<Obra>(); } }
        static string Nuevo() => Guid.NewGuid().ToString("N").Substring(0, 8); static Papel De(string q) { if (!o.P.TryGetValue(q, out var p) || p == null) o.P[q] = p = new Papel(); return p; } static bool Hecha(Frase f) => f.Toma || De(f.Quien).Lee != ""; static List<string> Reparto => o.L.Select(f => f.Quien).Distinct().ToList();

        // ---------- entender el guion ----------
        static readonly Regex conNombre = new Regex(@"^\s*[-–—•*]*\s*([\p{L}\d][\p{L}\d .'’_\-]{0,28}?)\s*\**\s*(?:[\(\[]([^\)\]]*)[\)\]])?\s*\**\s*(?:(?<!\d)[:：]|[:：](?!\d))\s*\**\s*(?!//)(\S.*)$");
        /// «Marta (enfadada): ¡corre!», el nombre solo en una línea en mayúsculas, y (lo que va entre paréntesis) como apunte
        public static List<Frase> Leer(string t)
        {
            var l = new List<Frase>(); string q = "", nota = ""; var nom = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase); string Nombre(string n) { n = Regex.Replace(n, @"\s+", " ").Trim(); if (!nom.TryGetValue(n, out var v)) nom[n] = v = n.Length > 3 && n == n.ToUpper() ? System.Globalization.CultureInfo.GetCultureInfo("es-ES").TextInfo.ToTitleCase(n.ToLower()) : n; return v; }
            foreach (var li in (t ?? "").Replace("\r", "").Split('\n'))
            {
                var x = li.Trim(); if (x == "" || Regex.IsMatch(x, @"^[-=_*#\s]+$")) continue; var ap = Regex.Match(x, @"^[\(\[*]+([^\)\]*]+)[\)\]*]+$"); if (ap.Success) { nota = ap.Groups[1].Value.Trim(); continue; } var m = conNombre.Match(x); if (x.StartsWith(SIN + ":")) { q = SIN; x = x.Substring(SIN.Length + 1).Trim(); } else
                if (m.Success && m.Groups[1].Value.Any(char.IsLetter) && m.Groups[1].Value.Split(' ').Length <= 4) { q = Nombre(m.Groups[1].Value); if (m.Groups[2].Value.Trim() != "") nota = m.Groups[2].Value.Trim(); x = m.Groups[3].Value; }
                else { var solo = x.TrimEnd(':', ' '); if (solo.Length <= 28 && solo.Any(char.IsLetter) && (x.EndsWith(":") || solo.Length > 2 && solo == solo.ToUpper()) && !Regex.IsMatch(solo, "[.!?…¡¿,]") && solo.Split(' ').Length <= 3) { q = Nombre(solo); continue; } }
                x = Regex.Replace(x, @"[\(\[]([^\)\]]*)[\)\]]|\*([^*]+)\*", k => { var a = (k.Groups[1].Value + k.Groups[2].Value).Trim(); nota = nota == "" ? a : nota + ", " + a; return " "; }); x = Regex.Replace(x.Replace("*", ""), @"\s+", " ").Trim(); if (!x.Any(char.IsLetterOrDigit)) { if (x == "") continue; }
                l.Add(new Frase { Id = Nuevo(), Quien = q == "" ? "Narrador" : q, Texto = x, Nota = nota }); nota = ""; if (l.Count >= 500) break;
            }
            return l;
        }
        /// cambiar el guion sin perder lo grabado: las frases que siguen igual se quedan con su toma
        static void Poner(string t) { o.Guion = t; var viejas = o.L.ToList(); var n = Leer(t); foreach (var f in n) { var v = viejas.FirstOrDefault(x => x.Quien == f.Quien && x.Texto == f.Texto); if (v == null) continue; viejas.Remove(v); f.Id = v.Id; f.Toma = v.Toma; f.Foto = v.Foto; f.R = v.R; f.B = v.B; f.Orig = v.Orig; f.T0 = v.T0; f.T1 = v.T1; } /* la que cambia de texto pero sigue en su sitio se queda con su viñeta */ if (n.Count == o.L.Count) for (int i = 0; i < n.Count; i++) if (n[i].Foto == "" && n[i].Quien == o.L[i].Quien) { n[i].Foto = o.L[i].Foto; n[i].R = o.L[i].R; n[i].B = o.L[i].B; n[i].Orig = o.L[i].Orig; n[i].T0 = o.L[i].T0; n[i].T1 = o.L[i].T1; } o.L = n; o.Va = Math.Max(0, Math.Min(o.Va, n.Count - 1)); Guarda(); }

        // ---------- grabar ----------
        static Oreja oreja; static float[] graba; static volatile int va; static int desde; static Timer reloj; static Lienzo tira; static bool sigue; static readonly float[] ola = new float[60]; static int olaVa; public static Func<int, float[]> PruebaMicro; public static bool Grabando => graba != null;
        public static void Grabar()
        {
            if (Grabando || o == null || o.L.Count == 0) return; var qu = o.L[o.Va].Quien; if (De(qu).Lee != "") { V.Di("A " + qu + " le pone voz " + (VozLee.Cual(De(qu).Lee)?.Nombre ?? "el PC") + ". Si quieres hacerlo tú, pulsa su nombre abajo.", true); return; } PararTodo(); graba = new float[MAX * HZ]; va = 0; desde = App.Ahora; Array.Clear(ola, 0, ola.Length); olaVa = 0; var g = graba; if (PruebaMicro != null) { var q = PruebaMicro(o.Va); Array.Copy(q, g, q.Length); va = q.Length; } else if (!Lab.Prueba) { var mi = VozViva.MicroBueno(); if (mi == null) { graba = null; V.Di("No encuentro ningún micro enchufado.", true); return; } oreja = new Oreja((b, n) => { for (int i = 0; i < n && va < g.Length; i++) g[va++] = (b[i * 2] + b[i * 2 + 1]) / 65536f; }, mi); }
            V.Di(""); Late(); V.Construir();
        }
        /// para y se queda con la toma. Devuelve si había algo
        public static bool Parar()
        {
            if (!Grabando) return false; oreja?.Parar(); oreja = null; var x = graba.Take(va).ToArray(); graba = null; if (x.Length < HZ / 5 || x.Max(v => Math.Abs(v)) < 0.004f) { V.Di(x.Length == 0 && unchecked(App.Ahora - desde) > 1500 ? "No puedo oír tu micro. Mira que esté enchufado y que Windows deje usarlo." : "No te he oído. Prueba otra vez.", true); V.Construir(); return false; }
            var f = o.L[o.Va]; try { Escribe(Toma(f), x); } catch (Exception ex) { App.Log("doblaje: guardar", ex); V.Di("No he podido guardarla: " + ex.Message, true); V.Construir(); return false; } f.Toma = true; Guarda(); V.Construir(); return true;
        }
        static void PararTodo() { sigue = false; if (Grabando) { oreja?.Parar(); oreja = null; graba = null; } if (sonando) { sonando = false; Botonera.CallarVoz(); } }
        static void Late() { if (reloj == null) { reloj = new Timer { Interval = 60 }; reloj.Tick += (s, e) => { try { Tic(); } catch (Exception ex) { App.Log("doblaje", ex); } }; } reloj.Start(); }
        static void Tic()
        {
            if (Grabando) { int n = va, a = Math.Max(0, n - 2880); float p = 0; for (int i = a; i < n; i += 4) p = Math.Max(p, Math.Abs(graba[i])); ola[olaVa++ % ola.Length] = p; if (n >= graba.Length) { Parar(); V.Di("Un minuto por frase como mucho."); } } else if (sonando && !Botonera.Suena("voz") && !Lab.Prueba) { sonando = false; V.Construir(); } else if (!sonando) reloj.Stop(); tira?.Invalidate();
        }
        static void Ir(int d) { if (o == null || o.L.Count == 0) return; if (Grabando) Parar(); PararTodo(); o.Va = Math.Max(0, Math.Min(o.L.Count - 1, o.Va + d)); Guarda(); V.Construir(); }
        static void Teclea(KeyEventArgs e)
        {
            if (pag == "quien" && !e.Control && !e.Alt && Numero(e)) { e.Handled = true; e.SuppressKeyPress = true; return; } if (pag != "graba" || e.Control || e.Alt) return; void Hecho() { e.Handled = true; e.SuppressKeyPress = true; } switch (e.KeyCode)
            {
                case Keys.Space: Hecho(); if (Grabando) Parar(); else Grabar(); break; case Keys.Enter: Hecho(); Siguiente(); break; case Keys.Left: Hecho(); Ir(-1); break; case Keys.Right: Hecho(); Ir(1); break;
            }
        }
        /// Intro: con esta frase dicha, a la siguiente que falte y a grabar
        public static void Siguiente() { if (!Grabando) { Grabar(); return; } if (!Parar()) return; int n = Enumerable.Range(1, o.L.Count).Select(k => (o.Va + k) % o.L.Count).Where(k => !Hecha(o.L[k])).DefaultIfEmpty(-1).First(); if (n < 0) { V.Di("¡Ya están todas!"); V.Construir(); return; } o.Va = n; Guarda(); Grabar(); }

        // ---------- de la toma a lo que se oye ----------
        static void Escribe(string r, float[] x) { Directory.CreateDirectory(Path.GetDirectoryName(r)); var b = new byte[44 + x.Length * 2]; using (var w = new BinaryWriter(new MemoryStream(b))) { w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + x.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(HZ); w.Write(HZ * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(x.Length * 2); foreach (var v in x) w.Write((short)(Math.Max(-1f, Math.Min(1f, v)) * 32767)); } File.WriteAllBytes(r + ".parte", b); if (File.Exists(r)) File.Replace(r + ".parte", r, null); else File.Move(r + ".parte", r); }
        static float[] Abre(string r) { var b = File.ReadAllBytes(r); var x = new float[Math.Max(0, b.Length - 44) / 2]; for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(b, 44 + i * 2) / 32768f; return x; }
        /// quita lo callado del principio y del final. El golpe de la tecla al empezar y al parar no cuenta
        public static float[] Recorta(float[] x, bool tecla)
        {
            const int T = 480; int n = x.Length / T; if (n < 20) return x; var e = new double[n]; for (int i = 0; i < n; i++) { double s = 0; for (int j = 0; j < T; j++) s += x[i * T + j] * x[i * T + j]; e[i] = Math.Sqrt(s / T); } int d0 = tecla ? 10 : 0, d1 = tecla ? 8 : 0; double pi = e.Skip(d0).Take(n - d0 - d1).DefaultIfEmpty(0).Max(), fo = e.OrderBy(v => v).ElementAt(n / 10), u = Math.Max(0.0025, Math.Max(pi * 0.05, Math.Min(fo * 2.5, pi * 0.3)));
            bool Hay(int i) => e[i] > u && (i + 1 < n && e[i + 1] > u || i > 0 && e[i - 1] > u); int a = d0, b = n - 1 - d1; while (a < b && !Hay(a)) a++; while (b > a && !Hay(b)) b--; if (b - a < 5) return x; a = Math.Max(0, a - 10); b = Math.Min(n - 1, b + 22); var r = new float[(b - a + 1) * T]; Array.Copy(x, a * T, r, 0, r.Length); int f = Math.Min(480, r.Length / 4); for (int i = 0; i < f; i++) { r[i] *= i / (float)f; r[r.Length - 1 - i] *= i / (float)f; } return r;
        }
        static string ondaDe = ""; static float[] onda; static double mide; static float[] Onda(Frase f) { try { var r = Toma(f); var k = f.Id + File.GetLastWriteTimeUtc(r).Ticks; if (k == ondaDe) return onda; var x = Recorta(Abre(r), true); mide = x.Length / (double)HZ; var y = new float[ola.Length]; for (int i = 0; i < x.Length; i++) { int j = (int)((long)i * y.Length / x.Length); y[j] = Math.Max(y[j], Math.Abs(x[i])); } float m = Math.Max(0.02f, y.Max()); for (int i = 0; i < y.Length; i++) y[i] /= m; ondaDe = k; return onda = y; } catch (Exception ex) { App.Log("doblaje: onda", ex); return null; } }
        static readonly Dictionary<string, short[]> hechas = new Dictionary<string, short[]>();
        /// una frase, lista: estéreo a 48 kHz. null = falta grabarla
        public static async Task<short[]> Sonido(Frase f)
        {
            var p = De(f.Quien); if (!f.Toma && p.Lee == "") return null; if (p.Lee != "") { var le = VozLee.Cual(p.Lee); if (le == null) throw new Web.Error(0, "este Windows no tiene ninguna voz que lea."); var s = await VozLee.Todo(le, f.Texto, 1); if (s.Length == 0) return new short[HZ]; return Botonera.Igualar(s); }
            var r = Toma(f); var k = f.Id + File.GetLastWriteTimeUtc(r).Ticks + "|" + p.Voz + "|" + p.Semis + "|" + o.Limpia + "|" + Web.Js.Serialize(VozLista.De(p.Voz)?.Pasos ?? new object[0]); lock (hechas) if (hechas.TryGetValue(k, out var ya)) return ya; bool li = o.Limpia;
            var y = await Task.Run(() =>
            {
                var x = Abre(r); if (li) try { var q = new QuitaRuido(Path.Combine(App.Ruta("editor"), "ia", "sh.rnnn")); Array.Resize(ref x, (x.Length + 479) / 480 * 480); q.Va(x, x.Length); } catch (Exception ex) { App.Log("doblaje: ruido", ex); } x = Recorta(x, true); var v = VozLista.De(p.Voz); if (v != null || p.Semis != 0) x = Recorta(VozMias.Pasar(x, v, p.Semis, null), false); var z = new short[x.Length * 2]; for (int i = 0; i < x.Length; i++) z[i * 2] = z[i * 2 + 1] = (short)(Math.Max(-1f, Math.Min(1f, x[i])) * 32767); return Botonera.Igualar(z);
            });
            lock (hechas) { if (hechas.Count > 60) hechas.Clear(); hechas[k] = y; } return y;
        }
        static bool sonando; public static int Sonadas;
        static async Task Oir(Frase f) { PararTodo(); var s = await Sonido(f); if (s == null) { V.Di("Esta aún no está grabada.", true); return; } Sonadas++; Botonera.Voz(s, false); Botonera.Voz(null, false); sonando = true; Late(); V.Construir(); }
        const double HUECO = 0.35;
        /// todo seguido, con un respiro entre frases. ts = dónde empieza y acaba cada una
        static async Task<(short[] s, List<(Frase f, double a, double b)> ts)> Junto(int de) { var l = new List<short[]>(); var ts = new List<(Frase, double, double)>(); long n = 0; foreach (var f in o.L.Skip(de).ToList()) { haciendo = "Preparando… " + (ts.Count + 1) + " de " + (o.L.Count - de); V.F?.Invalidate(); var s = await Sonido(f); if (s == null) continue; ts.Add((f, n / 2.0 / HZ, (n + s.Length) / 2.0 / HZ)); l.Add(s); int h = (int)(HUECO * HZ) * 2; l.Add(new short[h]); n += s.Length + h; } var r = new short[n]; long i = 0; foreach (var s in l) { Array.Copy(s, 0, r, i, s.Length); i += s.Length; } return (r, ts); }
        static async Task OirTodo() { if (haciendo != "") return; PararTodo(); try { var (s, _) = await Junto(o.Va); haciendo = ""; if (s.Length == 0) { V.Di("Aún no hay nada grabado desde aquí.", true); return; } Sonadas++; Botonera.Voz(s, false); Botonera.Voz(null, false); sonando = true; Late(); V.Construir(); } finally { haciendo = ""; } }
        public static string Ultima = "";
        public static async Task Guardar()
        {
            if (haciendo != "" || o == null) return; PararTodo(); try
            {
                var (s, ts) = await Junto(0); if (ts.Count == 0) { haciendo = ""; V.Di("Graba antes alguna frase.", true); return; } string raiz = Path.Combine(Lab.Prueba ? Path.GetTempPath() : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Doblajes"), nb = Movil.Limpio(o.Nombre), d = Path.Combine(raiz, nb); for (int i = 2; Directory.Exists(d); i++) d = Path.Combine(raiz, nb + " (" + i + ")"); Directory.CreateDirectory(d); haciendo = "Guardando…"; V.F?.Invalidate();
                var l = o.L.ToList(); foreach (var (f, _, _) in ts) { var x = await Sonido(f); var n = Movil.Limpio((l.IndexOf(f) + 1).ToString("000") + " " + f.Quien + " - " + new string(f.Texto.Where(c => char.IsLetterOrDigit(c) || c == ' ').Take(40).ToArray()).Trim()); await Task.Run(() => Exe.Ultimo.Wav(Path.Combine(d, n + ".wav"), x)); }
                await Task.Run(() => Exe.Ultimo.Wav(Path.Combine(d, "Todo junto.wav"), s)); string Ho(double t) => TimeSpan.FromSeconds(t).ToString(@"hh\:mm\:ss\,fff"); File.WriteAllText(Path.Combine(d, "Subtítulos.srt"), string.Concat(ts.Select((x, i) => (i + 1) + "\r\n" + Ho(x.a) + " --> " + Ho(x.b) + "\r\n" + x.f.Texto + "\r\n\r\n")), new UTF8Encoding(true)); Ultima = d; int fa = o.L.Count - ts.Count; haciendo = ""; V.Di("Guardado en Vídeos, carpeta «Doblajes»." + (fa > 0 ? " Faltaban " + fa + (fa == 1 ? " frase." : " frases.") : "")); Vista.Abrir(d);
            }
            finally { haciendo = ""; V.F?.Invalidate(); }
        }

        // ---------- la ventana ----------
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() { parar = true; corta?.Cancel(); try { ff?.Kill(); } catch { } if (haciendo == "") Suelta(); if (Grabando) Parar(); PararTodo(); reloj?.Stop(); V.Cerrar(); }
        static void A(string p) { PararTodo(); if (p == "") Suelta(); if (p == "fotos" && o.Fotos.Count > 0 && Vineta(o.Va) is (string, RectangleF) v) { pagina = Math.Max(0, o.Fotos.IndexOf(v.Item1)); baja = 0; } pag = p; V.Construir(); }
        static void Construir() { V.Sitio = pag + (pag == "voz" ? quien : ""); if (o == null) pag = ""; tira = null; barra = null; if (pag == "leer") { if (deVideo) LeerVideo_(); else Leer_(); } else if (pag == "video" && Peli) Peli_(); else if (pag == "quien") Quien_(); else if (pag == "fotos") Fotos_(); else if (pag == "video") Video_(); else if (pag == "guion") Guion_(); else if (pag == "graba") Graba_(); else if (pag == "voz") Voz_(); else Inicio(); }
        static void Inicio()
        {
            int w = V.Ancho - 24, y = 6; V.B("NUEVO DOBLAJE", 4, y, 200, 42, () => { int n = Obras().Count + 1; o = new Obra { Id = Nuevo(), Nombre = "Doblaje " + n }; nuevos.Clear(); A("guion"); }, 11, true); V.Parrafo("Para doblar un cómic, un vídeo o lo que quieras: pegas el guion y te lo voy poniendo frase a frase.", 216, y + 4, w - 220, 10, Vista.Gris); y += 60;
            var l = Obras(); if (l.Count > 0) { V.T("LOS TUYOS", 6, y, 300, 20, 10, Color.White, true); y += 26; } foreach (var x in l.Take(40)) { var q = x; int he = x.L.Count(f => f.Toma || x.P.TryGetValue(f.Quien, out var p) && p != null && p.Lee != ""); V.B(x.Nombre, 4, y, 330, 34, () => { o = q; nuevos.Clear(); A(q.L.Count == 0 ? "guion" : q.L.Any(f => f.Quien == SIN) ? "quien" : "graba"); }, 10); V.T(he == x.L.Count && he > 0 ? "acabado: " + he + " frases" : he + " de " + x.L.Count + " frases", 346, y + 8, 200, 20, 10, he == x.L.Count && he > 0 ? Vista.Verde : Vista.Gris); V.B(V.Pregunta("b" + x.Id) ? "¿SEGURO?" : "BORRAR", w - 106, y + 3, 110, 28, () => { if (V.Seguro("b" + q.Id)) { bool si = Disco.APapelera(Path.Combine(Raiz, q.Id), V.F.Handle); if (o != null && o.Id == q.Id) o = null; V.Di(si ? "Está en la Papelera." : "No he podido borrarlo.", !si); V.Construir(); } }, 8.5); y += 42; }
        }
        static void Guion_()
        {
            int w = V.Ancho - 24, y = 6; V.Caja("nombre", o.Nombre, "¿cómo se llama?", 4, y, o.L.Count == 0 ? 144 : 300, 60, t => { if (t.Trim() != "") o.Nombre = t.Trim(); }); string tx = o.Guion; Label cu = null; void Cuenta() { var l = Leer(tx); cu.Text = l.Count == 0 ? "Pega aquí el guion, o sácalo de un cómic o de un vídeo." : l.Count + (l.Count == 1 ? " frase, " : " frases, ") + l.Select(f => f.Quien).Distinct().Count() + " personajes: " + string.Join(", ", l.Select(f => f.Quien).Distinct().Take(6)); }
            V.B("LISTO", w - 146, y, 150, 30, () => { var l = Leer(tx); if (l.Count == 0) { V.Di("Pega antes el guion.", true); return; } int pierde = o.L.Count(f => f.Toma && !l.Any(n => n.Quien == f.Quien && n.Texto == f.Texto)); if (pierde > 0 && !V.Pregunta("guion")) { V.Di((pierde == 1 ? "Una frase grabada ha cambiado" : pierde + " frases grabadas han cambiado") + " y habrá que repetir" + (pierde == 1 ? "la" : "las") + ". Pulsa LISTO otra vez."); o.Guion = tx; V.Seguro("guion"); return; } if (V.Pregunta("guion")) V.Seguro("guion"); Poner(tx); A("graba"); }, 10, true); if (o.L.Count == 0) { void Saca(bool vi) { if (tx.Trim() != "" && o.Guion != tx) o.Guion = tx; deVideo = vi; if (vi && !Subs.Lista) Task.Run((Action)Subs.Mirar).ContinueWith(_ => V.Construir()); A("leer"); } V.B("DE UN CÓMIC", w - 514, y, 118, 30, () => Saca(false), 9); V.B("DE UN VÍDEO", w - 390, y, 118, 30, () => Saca(true), 9); } V.B("EJEMPLO", w - 262, y, 108, 30, () => { o.Guion = "Marta (en voz baja): ¿Has oído eso?\r\nLeo: Es el viento.\r\nMarta: El viento no llama a la puerta.\r\nLeo (asustado): ¡Corre!"; V.Construir(); }, 9); y += 40;
            int al = V.H - 92 - y - 92; var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(4, y), Size = new Size(w, al) }; var t = new TextBox { Name = "guion", Multiline = true, AcceptsReturn = true, WordWrap = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Segoe UI", 11), Location = new Point(1, 1), Size = new Size(w - 2, al - 2), MaxLength = 60000, Text = Regex.Replace(o.Guion, "\r?\n", "\r\n") }; mb.Controls.Add(t); V.Mete(mb); y += al + 8; cu = V.T("", 6, y, w, 20, 10, Color.White, true); t.TextChanged += (s, e) => { tx = t.Text; Cuenta(); }; Cuenta(); y += 24;
            V.Parrafo("Escribe el nombre, dos puntos y la frase. Lo que pongas entre (paréntesis) es un apunte para ti: no hay que leerlo.", 6, y, w, 9.5, Vista.Gris);
        }
        static void Graba_()
        {
            int w = V.Ancho - 24, y = 4, n = o.L.Count; if (n == 0) { pag = "guion"; Guion_(); return; } o.Va = Math.Max(0, Math.Min(n - 1, o.Va)); var f = o.L[o.Va]; int faltan = o.L.Count(x => !Hecha(x)); V.B("‹ MIS DOBLAJES", 4, y, 130, 26, () => A(""), 8.5); V.B("CAMBIAR EL GUION", 140, y, 140, 26, () => A("guion"), 8.5); if (Peli) V.B("QUIÉN HABLA", 286, y, 130, 26, () => A("quien"), 8.5); else V.B(o.Fotos.Count == 0 ? "PONER EL CÓMIC" : "LAS VIÑETAS", 286, y, 130, 26, () => A("fotos"), 8.5); V.T((o.Va + 1) + " de " + n + (faltan == 0 ? "  ·  ¡están todas!" : "  ·  faltan " + faltan), 428, y + 4, w - 430, 20, 10, faltan == 0 ? Vista.Verde : Vista.Gris, true); y += 34;
            // un cuadrito por frase
            int por = Math.Min(60, Math.Max(20, n)), an = w / por, fi = Math.Min(4, (n + por - 1) / por), pri = Math.Max(0, Math.Min(o.Va / por - fi + 1, (n - 1) / por)) * por; { int p0 = pri; var c = V.Pinta(4, y, w, fi * 14, g => { for (int i = p0; i < n && i < p0 + por * fi; i++) using (var b = new SolidBrush(i == o.Va ? Color.White : Hecha(o.L[i]) ? Tema.TC(255) : Tema.TC(70))) g.FillRectangle(b, (i - p0) % por * an, (i - p0) / por * 14, Math.Max(3, an - 3), 9); }); c.Cursor = Cursors.Hand; c.MouseClick += (s, e) => { int i = p0 + (int)(e.X / App.K) / an + (int)(e.Y / App.K) / 14 * por; if (i >= 0 && i < n) Ir(i - o.Va); }; } y += fi * 14 + 10;
            int wt = w; if (o.Fotos.Count > 0) { int q = o.Va, mh = 252 - y; wt = w - 282; var mv = V.Pinta(w - 268, y, 272, mh, g => { var im = Mini(q, 272 * 2, mh * 2); if (im == null) return; float k = Math.Min(272f / im.Width, mh / (float)im.Height); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(im, (272 - im.Width * k) / 2, (mh - im.Height * k) / 2, im.Width * k, im.Height * k); }, () => A(Peli ? "quien" : "fotos")); } var pr = o.Va > 0 ? o.L[o.Va - 1] : null; V.T(pr == null ? "" : pr.Quien + ": " + pr.Texto, 6, y, wt, 18, 9.5, Vista.Gris); y += 24; V.T(f.Quien.ToUpper(), 6, y, wt, 26, 15, Vista.Acento, true); y += 28; if (f.Nota != "") V.T("(" + f.Nota + ")", 6, y, wt, 20, 10.5, Vista.Ambar); y += 22; int le = f.Texto.Length * w / wt; double em = le > 420 ? 10.5 : le > 220 ? 13 : le > 110 ? 17 : 22; V.Parrafo(f.Texto, 6, y, wt, em, Color.White, true); y = 262;
            var pa = De(f.Quien); var on = !Grabando && f.Toma ? Onda(f) : null; if (pa.Lee != "") V.T("Esta la dice " + (VozLee.Cual(pa.Lee)?.Nombre ?? "una voz") + ". No hay que grabarla.", 6, y, w, 20, 10, Vista.Gris); else tira = V.Pinta(4, y, w, 34, g => { float p = w / (float)ola.Length; using (var b = new SolidBrush(Grabando ? Vista.Rojo : f.Toma ? Tema.TC(255) : Tema.TC(70))) for (int i = 0; i < ola.Length; i++) { float v = Grabando ? ola[(olaVa + i) % ola.Length] : on != null ? on[i] : 0; float h = Math.Max(2, (float)Math.Sqrt(Math.Min(1, v)) * 32); g.FillRectangle(b, i * p, 17 - h / 2, p * 0.55f, h); } }); y += 44;
            V.B(Grabando ? "PARAR" : f.Toma ? "REPETIRLA" : "GRABAR", 4, y, 190, 46, () => { if (Grabando) Parar(); else Grabar(); }, 13, pa.Lee == "", pa.Lee != ""); V.B(sonando ? "CALLAR" : "OÍRLA", 202, y, 130, 46, () => { if (sonando) { PararTodo(); V.Construir(); } else V.Hacer(() => Oir(o.L[o.Va])); }, 11, false, !Hecha(f)); V.B("‹ ANTERIOR", 340, y, 150, 46, () => Ir(-1), 10); V.B("SIGUIENTE ›", 498, y, w - 494, 46, () => Ir(1), 10); y += 60;
            V.T("QUIÉN PONE LA VOZ", 6, y, 200, 20, 10, Color.White, true); if (Peli && f.T1 > 0) { double du = f.T1 - f.T0; if (on != null) V.T("la tuya dura " + mide.ToString("0.0") + " s", w - 400, y, 180, 20, 9.5, mide > du * MAXRAPIDO + .3 ? Vista.Ambar : Vista.Gris); V.B("OÍR LA ORIGINAL (" + du.ToString("0.0") + " s)", w - 206, y - 5, 210, 26, () => V.Hacer(() => Original(f)), 8.5, false, !File.Exists(o.Video)); } y += 24; int bw = (w - 12) / 3, k = 0; foreach (var q in Reparto.Take(9)) { var qq = q; var p = De(q); V.B(q + ": " + (p.Lee != "" ? VozLee.Cual(p.Lee)?.Nombre ?? "una voz" : p.Voz == "" ? "tú" : "tú, " + (VozLista.De(p.Voz)?.Nombre ?? "")), 4 + k % 3 * (bw + 6), y + k / 3 * 34, bw, 28, () => { quien = qq; A("voz"); }, 8.5, q == f.Quien); k++; } y += (k + 2) / 3 * 34 + 6;
            V.Si("Limpiar el ruido de fondo", o.Limpia, 4, y, 236, si => { o.Limpia = si; Guarda(); }); bool ví = o.Fotos.Count > 0; V.B("OÍR DESDE AQUÍ", w - (ví ? 408 : 306), y, 130, 32, () => V.Hacer(OirTodo), 8.5); V.B(ví ? "GUARDAR VOCES" : "GUARDARLO TODO", w - (ví ? 272 : 156), y, ví ? 140 : 160, 32, () => V.Hacer(Guardar), ví ? 8.5 : 9.5, !ví && faltan == 0); if (ví) V.B("HACER EL VÍDEO", w - 126, y, 130, 32, () => A("video"), 9, faltan == 0);
        }
        static void Voz_()
        {
            int w = V.Ancho - 24, y = 4; var p = De(quien); void Pon(Action a) { a(); Guarda(); var f = o.L[o.Va].Quien == quien && Hecha(o.L[o.Va]) ? o.L[o.Va] : o.L.FirstOrDefault(x => x.Quien == quien && x.Toma) ?? o.L.First(x => x.Quien == quien); V.Construir(); if (Hecha(f)) V.Hacer(() => Oir(f)); } V.B("‹ VOLVER", 4, y, 110, 28, () => A("graba"), 9, true); V.T("LA VOZ DE " + quien.ToUpper(), 126, y + 3, w - 130, 24, 13, Vista.Acento, true); y += 42;
            V.T("LA HACES TÚ", 6, y, 300, 20, 10, Color.White, true); y += 24; V.B("TU VOZ NORMAL", 4, y, 160, 30, () => Pon(() => { p.Lee = ""; p.Voz = ""; }), 9, p.Lee == "" && p.Voz == ""); if (p.Lee == "") { V.T("MÁS GRAVE O MÁS AGUDA", 190, y + 6, 200, 20, 9, Vista.Gris, true); V.B("−", 390, y, 36, 30, () => Pon(() => p.Semis = Math.Max(-12, p.Semis - 1)), 12); V.T(p.Semis == 0 ? "como es" : (p.Semis > 0 ? "+" : "") + p.Semis, 436, y + 6, 70, 20, 10, Vista.Blanco, true); V.B("+", 510, y, 36, 30, () => Pon(() => p.Semis = Math.Min(12, p.Semis + 1)), 12); } y += 40;
            int x = 4; var cats = VozLista.Cats.ToList(); if (VozMias.D_.L.Count > 0) cats.Add(("mias", "LAS TUYAS")); foreach (var (id, n) in cats) { var i = id; int an = 26 + n.Length * 8; if (x + an > w) { x = 4; y += 31; } V.B(n, x, y, an, 26, () => { cat = i; V.Construir(); }, 8, cat == i); x += an + 5; } y += 36; int c = 0, bw = (w - 18) / 4; foreach (var v in cat == "mias" ? VozMias.D_.L.Select(m => VozMias.De(m.Id)).ToList() : VozLista.Todas.Where(v => v.Cat == cat).ToList()) { var q = v; V.B(v.Nombre, 4 + c % 4 * (bw + 6), y + c / 4 * 36, bw, 30, () => Pon(() => { p.Lee = ""; p.Voz = q.Id; }), 8.5, p.Lee == "" && p.Voz == v.Id); c++; } y += (c + 3) / 4 * 36 + 14;
            V.T("O LA HACE UNA VOZ, SIN GRABAR NADA", 6, y, 400, 20, 10, Color.White, true); y += 24; c = 0; foreach (var v in (VozLee.HayNaturales ? VozLee.Naturales.ToList() : new List<VozLee.Lector>()).Concat(VozLee.DeWindows)) { var q = v; V.B(v.Nombre, 4 + c % 4 * (bw + 6), y + c / 4 * 36, bw, 30, () => Pon(() => { p.Lee = q.Id; }), 8.5, p.Lee == v.Id); c++; } y += (c + 3) / 4 * 36; if (!VozLee.HayNaturales) V.B("HAY OTRAS QUE SUENAN MEJOR", 4, y + 4, 250, 28, Decir.Mostrar, 8.5);
        }
    }
}
