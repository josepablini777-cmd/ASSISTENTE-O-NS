// =====================================================================
//  BOTONERA DE SONIDOS (28/12/2026; botón c00lgui:botonera): un clic y suena. En tus cascos y, si quieres, también para tus amigos en Discord o en el juego.
//  Para los amigos usa «Tu voz en directo» (VozViva: micro -> cable virtual): los sonidos se suman a tu voz justo antes del cable. No se enciende sola.
//  Trae 9 sonidos hechos con cuentas (Hechos: sin derechos de nadie). Los tuyos se copian a la carpeta «botonera» de los datos: si borras el original, sigue sonando.
//  También salen en el móvil (Movil.cs). Teclas Ctrl+Mayús+1…9 para los nueve primeros, apagadas de serie.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Botonera
    {
        public class Son { public string Id = "", Nombre = "", Archivo = ""; public int Vol = 100; }
        public class Datos { public List<Son> Sons = new List<Son>(); public bool Hecha, Teclas_; public int Vol = 70; }
        static Datos d; public static Datos D_ { get { if (d == null) { d = Almacen.Leer<Datos>("botonera.json"); if (!d.Hecha) { d.Hecha = true; d.Sons.AddRange(Hechos.Select(h => new Son { Id = h.id, Nombre = h.n, Archivo = "hecho:" + h.id })); } } return d; } } static void Guarda() => Almacen.Guardar("botonera.json", D_);
        static string Dir => Lab.Ruta("botonera"); const int CABEN = 48, LARGO = 90; public static readonly string[] Ext = { ".mp3", ".wav", ".ogg", ".m4a", ".opus", ".flac", ".aac", ".wma", ".mp4", ".webm", ".mkv", ".mov" };
        public static readonly Vista V = new Vista("Botonera de sonidos", 680, 600, Construir) { Soltar = a => V_Meter(a), Pie = () => Amigos ? "¿Les llega cortado? En Discord, quita la supresión de ruido (Krisp)." : "Ahora solo los oyes tú." }; static void V_Meter(string[] a) => V.Hacer(() => Meter(a));

        // ---------- el sonido: 48 kHz estéreo, ya en la memoria ----------
        class Suena_ { public short[] S; public string Id; public float V; public int Mio, Suyo; public bool Sigue; } static readonly List<Suena_> suenan = new List<Suena_>(); static readonly Dictionary<string, short[]> listos = new Dictionary<string, short[]>(); static readonly object ll = new object(); static Altavoz mios; static int callado;
        static Altavoz sinMicro; static bool alCable; public static bool Amigos => (VozViva.Viva || alCable) && VozViva.MicroDiscord() != ""; public static bool Suena(string id) { lock (ll) return suenan.Any(s => s.Id == id); } public static int Cuantos { get { lock (ll) return suenan.Count; } }
        static async Task<short[]> Cargar(Son s)
        {
            lock (ll) if (listos.TryGetValue(s.Archivo, out var ya)) return ya; short[] r; if (s.Archivo.StartsWith("hecho:")) r = await Task.Run(() => Nivelar(Hacer(s.Archivo.Substring(6))));
            else
            {
                var f = Path.Combine(Dir, s.Archivo); if (!File.Exists(f)) throw new Web.Error(0, "ese sonido ya no está."); if (Motor.Ff == "") { Descargador.Mostrar(); throw new Web.Error(0, "falta el motor de vídeo. Te abro el descargador: dale a INSTALAR."); }
                var t = Path.Combine(Path.GetTempPath(), "son_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".raw"); try { var (c, dijo) = await Piezas.Correr(Motor.Ff, new[] { "-v", "error", "-y", "-i", f, "-vn", "-t", LARGO + "", "-ac", "2", "-ar", "48000", "-f", "s16le", t }, null, null, CancellationToken.None); if (c != 0 || !File.Exists(t) || new FileInfo(t).Length < 400) throw new Web.Error(0, "ese archivo no tiene sonido."); r = await Task.Run(() => { var b = File.ReadAllBytes(t); var x = new short[b.Length / 4 * 2]; Buffer.BlockCopy(b, 0, x, 0, x.Length * 2); return Nivelar(x); }); } finally { try { File.Delete(t); } catch { } }
            }
            lock (ll) { long hay = listos.Values.Sum(x => (long)x.Length * 2); if (hay > 120L << 20) listos.Clear(); listos[s.Archivo] = r; } return r;
        }
        /// todos igual de fuertes: que uno no reviente los oídos y otro no se oiga
        static short[] Nivelar(short[] a)
        {
            var tr = new List<double>(); int pico = 1; for (int i = 0; i < a.Length; i += 9600) { double e = 0; int n = Math.Min(9600, a.Length - i); for (int j = i; j < i + n; j++) { e += a[j] * (double)a[j]; pico = Math.Max(pico, Math.Abs((int)a[j])); } tr.Add(Math.Sqrt(e / n)); } tr.Sort(); double fu = tr.Skip(tr.Count * 3 / 4).DefaultIfEmpty(1).Average(), k = Math.Min(4200 / Math.Max(1, fu), 30000.0 / pico); var r = new short[a.Length]; for (int i = 0; i < a.Length; i++) r[i] = (short)(a[i] * k); return r;
        }
        static readonly HashSet<string> cargando = new HashSet<string>();   // otro clic mientras se prepara = ya no
        /// un clic: suena; si ya sonaba, se para
        public static async Task Tocar(string id)
        {
            var s = D_.Sons.FirstOrDefault(x => x.Id == id); if (s == null) return; bool ya; lock (ll) { ya = suenan.RemoveAll(x => x.Id == id) > 0; if (!ya && !cargando.Add(id)) { cargando.Remove(id); return; } } if (ya) { Ve(); return; }
            short[] a; try { a = await Cargar(s); } catch { lock (ll) cargando.Remove(id); throw; } lock (ll) { if (!cargando.Remove(id)) return; if (suenan.Count > 11) suenan.RemoveAt(0); suenan.Add(new Suena_ { S = a, Id = id, V = s.Vol / 100f, Suyo = Amigos ? 0 : a.Length }); callado = App.Ahora; } if (mios == null && !Lab.Prueba) mios = new Altavoz((b, n) => Mios(b, n), "", 60); reloj.Start(); Ve();
        }
        /// lo que dicen las voces (Decir.cs), que llega a trozos. null = ya no viene más. amigos = que también lo oigan
        public static void Voz(short[] a, bool amigos)
        {
            lock (ll) { var s = suenan.FirstOrDefault(x => x.Id == "voz"); if (a == null) { if (s != null) s.Sigue = false; return; } if (s == null) suenan.Add(s = new Suena_ { S = new short[0], Id = "voz", V = 1, Sigue = true }); bool si = amigos && Amigos; if (!si) s.Suyo = s.S.Length + a.Length; int ya = Math.Max(0, Math.Min(Math.Min(s.Mio, s.Suyo), s.S.Length) - 9600) & ~1, q = s.S.Length - ya; var j = new short[q + a.Length]; Array.Copy(s.S, ya, j, 0, q); a.CopyTo(j, q); s.S = j; s.Mio -= ya; s.Suyo -= ya; /* lo ya dicho se tira */ callado = App.Ahora; }
            if (mios == null && !Lab.Prueba) mios = new Altavoz((b, n) => Mios(b, n), "", 60); reloj.Start();
        }
        /// segundos de voz hechos que todavía no han sonado
        public static double FaltaVoz { get { lock (ll) { var s = suenan.FirstOrDefault(x => x.Id == "voz"); return s == null ? 0 : (s.S.Length - s.Mio) / 96000.0; } } }
        public static short[] Igualar(short[] a) => a.Length == 0 ? a : Nivelar(a); public static void CallarVoz() { lock (ll) suenan.RemoveAll(x => x.Id == "voz"); }
        /// cuánto suena ahora mismo la voz de «Que lo diga» (0-1): con eso mueve la boca Personaje.cs
        public static double NivelVoz() { lock (ll) { var s = suenan.FirstOrDefault(x => x.Id == "voz"); if (s == null) return 0; double e = 0; int a = Math.Max(0, s.Mio - 5760), n = 0; for (int i = a; i < Math.Min(s.S.Length, a + 3840); i += 4) { e += (double)s.S[i] * s.S[i]; n++; } return n == 0 ? 0 : Math.Sqrt(e / n) / 32768; } }
        public static void Callar() { lock (ll) { suenan.Clear(); cargando.Clear(); } Ve(); }
        public static void Mios(short[] b, int n) { Array.Clear(b, 0, n * 2); lock (ll) foreach (var s in suenan) s.Mio = Suma(b, n, s, s.Mio, D_.Vol / 100f); }
        /// lo que se le suma a tu voz antes del cable (VozViva, en el hilo del micro)
        public static void Suyos(short[] b, int n) { lock (ll) foreach (var s in suenan) s.Suyo = Suma(b, n, s, s.Suyo, 1); }
        static int Suma(short[] b, int n, Suena_ s, int p, float v) { int m = Math.Min(n * 2, s.S.Length - p); if (m <= 0) return p; v *= s.V; for (int i = 0; i < m; i++) b[i] = (short)Math.Max(-32000, Math.Min(32000, b[i] + s.S[p + i] * v)); return p + m; }
        static readonly System.Windows.Forms.Timer reloj = Reloj_(); static string pint = "";
        static System.Windows.Forms.Timer Reloj_() { var t = new System.Windows.Forms.Timer { Interval = 120 }; t.Tick += (s, e) => { bool nada; lock (ll) { suenan.RemoveAll(x => !x.Sigue && x.Mio >= x.S.Length && (x.Suyo >= x.S.Length || !Amigos)); nada = suenan.Count == 0; if (!nada) callado = App.Ahora; } if (nada && unchecked(App.Ahora - callado) > 4000) { mios?.Parar(); mios = null; t.Stop(); } var q = Quienes(); if (q != pint) Ve(); }; return t; }
        static string Quienes() { lock (ll) return string.Join(",", suenan.Select(x => x.Id)); }
        static void Ve() { pint = Quienes(); foreach (var (b, id) in pads) if (!b.IsDisposed) HBoton.Marcar(b, elegido == id || elegido == "" && Suena(id)); }

        // ---------- los nueve de serie, hechos con cuentas ----------
        public static readonly (string id, string n)[] Hechos = { ("bocina", "BOCINA"), ("tachan", "TACHÁN"), ("redoble", "REDOBLE"), ("trombon", "QUÉ PENA"), ("grillos", "GRILLOS"), ("moneda", "MONEDA"), ("mal", "¡MAL!"), ("laser", "LÁSER"), ("aplausos", "APLAUSOS") };
        public static short[] Hacer(string id)
        {
            const double SR = 48000; var az = new Random(7); double R() => az.NextDouble() * 2 - 1; var o = new double[(int)(SR * (id == "redoble" ? 3.4 : id == "grillos" ? 4 : id == "aplausos" ? 4.5 : id == "trombon" ? 3.4 : id == "tachan" ? 2.2 : id == "bocina" ? 2 : 1))];
            void Nota(double t0, double du, Func<double, double> hz, Func<double, double> onda, double vol, double sube = 0.01, double baja = 0.08) { double f = 0; int i0 = (int)(t0 * SR), n = (int)(du * SR); for (int i = 0; i < n && i0 + i < o.Length; i++) { double t = i / SR; f += hz(t) / SR; o[i0 + i] += onda(f - Math.Floor(f)) * vol * Math.Min(1, Math.Min(t / sube, (du - t) / baja)); } }
            double Sierra(double x) => 2 * x - 1; double Cuad(double x) => x < 0.5 ? 1 : -1; double Seno(double x) => Math.Sin(2 * Math.PI * x); double Metal(double x) { double s = 0; for (int k = 1; k < 9; k++) s += Math.Sin(2 * Math.PI * k * x) / Math.Pow(k, 0.8); return s * 0.5; }
            switch (id)
            {
                case "bocina": foreach (var (a, l) in new[] { (0.0, 0.16), (0.2, 0.16), (0.4, 1.4) }) foreach (var h in new[] { 466.0, 470, 587, 698 }) Nota(a, l, t => h * (1 - 0.05 * Math.Exp(-t * 40) - (l > 1 ? Math.Max(0, t - 1.1) * 0.35 : 0)), x => Math.Tanh(2.2 * Sierra(x)), 0.2, 0.008, l > 1 ? 0.3 : 0.03); break;
                case "tachan": foreach (var (a, l, v) in new[] { (0.0, 0.16, 0.8), (0.2, 1.8, 1.0) }) foreach (var h in new[] { 261.6, 329.6, 392, 523.3, 130.8 }) Nota(a, l, t => h * (1 + 0.004 * Math.Sin(t * 34)), Metal, 0.16 * v, 0.015, l > 1 ? 1.1 : 0.05); break;
                case "redoble": { double f = 0; for (int i = 0; i < o.Length; i++) { double t = i / SR; if (t < 2.5) { double g = (t * 26) % 1; f += (R() - f) * 0.55; o[i] = f * Math.Exp(-g * 5) * (0.25 + 0.5 * t / 2.5); } else { double u = t - 2.5; o[i] = R() * Math.Exp(-u * 5) * 0.8 + Seno(90 * u - 20 * u * u) * Math.Exp(-u * 9); } } break; }
                case "trombon": { double[] h = { 311, 293.7, 277.2, 261.6 }; for (int k = 0; k < 4; k++) { double hh = h[k]; bool ul = k == 3; Nota(k * 0.62, ul ? 1.5 : 0.52, t => hh * (1 - 0.03 * Math.Exp(-t * 18) + (ul ? 0.022 * Math.Sin(t * 32) - 0.03 * t : 0)), x => Metal(x) * 0.9, 0.5, 0.04, ul ? 0.6 : 0.1); } break; }
                case "grillos": for (int k = 0; k < 4; k++) for (int j = 0; j < 3; j++) Nota(0.15 + k * 0.95 + j * 0.09, 0.06, t => 4300, Seno, 0.35, 0.02, 0.03); for (int k = 0; k < 3; k++) for (int j = 0; j < 4; j++) Nota(0.6 + k * 1.15 + j * 0.07, 0.05, t => 3700, Seno, 0.13, 0.02, 0.03); break;
                case "moneda": Nota(0, 0.09, t => 988, Cuad, 0.3, 0.002, 0.01); Nota(0.09, 0.7, t => 1319, Cuad, 0.3, 0.002, 0.6); break;
                case "mal": foreach (var h in new[] { 110.0, 113, 156 }) Nota(0, 0.85, t => h, x => Math.Tanh(3 * Sierra(x)), 0.3, 0.005, 0.05); break;
                case "laser": for (int k = 0; k < 3; k++) Nota(k * 0.22, 0.2, t => 180 + 2600 * Math.Exp(-t * 16), Cuad, 0.3, 0.002, 0.08); break;
                case "aplausos": { for (int k = 0; k < 900; k++) { double t = Math.Pow(az.NextDouble(), 0.8) * 4.2, v = (0.15 + az.NextDouble() * 0.5) * Math.Min(1, t * 2.5) * Math.Min(1, (4.4 - t) / 1.6), co = 0.25 + az.NextDouble() * 0.5; int i0 = (int)(t * SR); double lp = 0, bj = 0; for (int i = 0; i < 900 && i0 + i < o.Length; i++) { lp += (R() - lp) * co; bj += (lp - bj) * 0.06; o[i0 + i] += (lp - bj) * v * Math.Exp(-i / 170.0); } } break; }
            }
            var s = new short[o.Length * 2]; double max = o.Max(Math.Abs); for (int i = 0; i < o.Length; i++) s[i * 2] = s[i * 2 + 1] = (short)(o[i] / max * 28000); return s;
        }

        // ---------- meter, cambiar y quitar ----------
        public static async Task Meter(string[] a)
        {
            int van = 0; string mal = ""; Directory.CreateDirectory(Dir); foreach (var f in a.Where(File.Exists))
            {
                if (D_.Sons.Count >= CABEN) { mal = "Ya no caben más: " + CABEN + " como mucho."; break; } if (!Ext.Contains(Path.GetExtension(f).ToLowerInvariant())) { mal = "«" + Path.GetFileName(f) + "» no es un sonido."; continue; } if (new FileInfo(f).Length > 60 << 20) { mal = "«" + Path.GetFileName(f) + "» es demasiado grande. Recorta antes el trozo que quieres."; continue; }
                var id = Guid.NewGuid().ToString("N").Substring(0, 10); var s = new Son { Id = id, Archivo = id + Path.GetExtension(f).ToLowerInvariant(), Nombre = Corto(System.Text.RegularExpressions.Regex.Replace(Path.GetFileNameWithoutExtension(f), @"\s*\[[\w-]{11}\]$", "")) }; File.Copy(f, Path.Combine(Dir, s.Archivo)); try { await Cargar(s); D_.Sons.Add(s); van++; } catch (Exception ex) { mal = Path.GetFileName(f) + ": " + Web.Explicar(ex); File.Delete(Path.Combine(Dir, s.Archivo)); }
            }
            Guarda(); V.Construir(); if (mal != "") V.Di(mal, true); else if (van > 0) V.Di(van == 1 ? "Añadido." : "Añadidos " + van + ".");
        }
        static string Corto(string t) { t = t.Trim(); return t.Length > 22 ? t.Substring(0, 21).TrimEnd() + "…" : t; }
        static void Quitar(Son s) { lock (ll) { suenan.RemoveAll(x => x.Id == s.Id); listos.Remove(s.Archivo); } D_.Sons.Remove(s); if (!s.Archivo.StartsWith("hecho:")) try { File.Delete(Path.Combine(Dir, s.Archivo)); } catch { } Guarda(); PonTeclas(); }
        static void PonAmigos(bool si) { var mal = PonerAmigos(si); if (mal != "") V.Di(mal, true); V.Construir(); }
        /// "" = hecho. Sin micro también vale: los sonidos van solos al cable
        public static string PonerAmigos(bool si)
        {
            if (!si) { VozViva.Apagar(); sinMicro?.Parar(); sinMicro = null; alCable = false; return ""; } if (Amigos) return ""; if (VozViva.MicroBueno() != null) return VozViva.EncenderNormal();
            var (cable, baja) = VozViva.CableSolo(); if (cable == "") return VozViva.FaltaCable; alCable = true; if (!Lab.Prueba) sinMicro = new Altavoz((b, n) => { Array.Clear(b, 0, n * 2); Suyos(b, n); if (baja < 1) for (int i = 0; i < n * 2; i++) b[i] = (short)Math.Round(b[i] * baja); }, cable, 60); return "";
        }

        // ---------- teclas ----------
        static readonly List<Teclas.Global> glob = new List<Teclas.Global>(); public static void AlArrancar() { if (File.Exists(Lab.Ruta("botonera.json")) && D_.Teclas_) PonTeclas(); }
        static void PonTeclas() { foreach (var g in glob) g.Quitar(); glob.Clear(); if (!D_.Teclas_ || !Teclas.DeVerdad) return; for (int i = 0; i < 9 && i < D_.Sons.Count; i++) { var s = D_.Sons[i]; glob.Add(new Teclas.Global(0xC100 + i, 0x0002 | 0x0004, Keys.D1 + i, () => V.Hacer(() => Tocar(s.Id)))); } if (glob.Any(g => !g.Puesta)) V.Di("Alguna de esas teclas ya la usa otro programa.", true); }

        // ---------- la ventana ----------
        static readonly List<(Button b, string id)> pads = new List<(Button, string)>(); static string elegido = ""; static bool cambia;
        public static void Mostrar() { VozViva.MicroBueno(); V.Mostrar(); } public static void CerrarTodo() { Callar(); Ultimo.Poner(false); Ultimo.Soltar(); sinMicro?.Parar(); sinMicro = null; alCable = false; mios?.Parar(); mios = null; reloj.Stop(); foreach (var g in glob) g.Quitar(); glob.Clear(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; pads.Clear(); bool am = Amigos; V.B(am ? "✔ LO OYEN MIS AMIGOS" : "QUE LO OIGAN MIS AMIGOS", 4, y, 236, 36, () => PonAmigos(!Amigos), 9.5, am); V.B("PARAR TODO", 248, y, 118, 36, Callar, 9.5); V.B("AÑADIR", 374, y, 100, 36, () => { using (var o = new OpenFileDialog { Multiselect = true, Filter = "Sonidos y vídeos|" + string.Join(";", Ext.Select(e => "*" + e)) }) if (!Lab.Prueba && o.ShowDialog(V.F) == DialogResult.OK) V_Meter(o.FileNames); }, 9.5); V.B(cambia ? "YA ESTÁ" : "CAMBIAR", 482, y, 110, 36, () => { cambia = !cambia; elegido = ""; V.Construir(); }, 9.5, cambia); y += 46;
            if (am)
            {   // dos micros distintos y se confundían (28/12): el tuyo, que se elige aquí, y el de mentira que se pone en Discord
                V.T("TU MICRO DE VERDAD", 6, y + 6, 170, 20, 9, Vista.Gris, true); V.Mete(MiMicro.Boton(180, y, w - 180, 30, 9)); y += 38;
                y = V.Parrafo("Y en Discord o en el juego elige: " + VozViva.MicroDiscord() + ". No es tu micro: es el cable por donde les llegan juntos tu voz y los sonidos.", 6, y, w, 9.5, Vista.Verde) + 2;
            }
            else y = V.Parrafo(cambia ? "Haz clic en uno para cambiarle el nombre o el volumen, o para quitarlo." : "Un clic y suena, otro clic y se para. Suelta aquí tus propios sonidos: también valen los vídeos.", 6, y, w, 9.5, Vista.Gris) + 2;
            y = Ultimo_(y, w); var el = cambia ? D_.Sons.FirstOrDefault(s => s.Id == elegido) : null; if (el != null)
            {
                V.Caja("nombre", el.Nombre, "Nombre", 4, y, 220, 24, t => { el.Nombre = t; Guarda(); var b = pads.FirstOrDefault(p => p.id == el.Id).b; if (b != null) b.Text = Con(el); }); V.Fila(new[] { ("40", "FLOJO"), ("100", "NORMAL"), ("180", "FUERTE") }, el.Vol + "", 234, y + 1, 80, v => { el.Vol = int.Parse(v); Guarda(); }); V.B(V.Pregunta("quitar") ? "¿SEGURO?" : "QUITAR", 496, y + 1, 96, 28, () => { if (V.Seguro("quitar")) { Quitar(el); elegido = ""; V.Construir(); } }, 8.5); y += 42;
                int k = D_.Sons.IndexOf(el); V.B("◀ ANTES", 4, y, 108, 28, () => Mueve(el, -1), 8.5, false, k == 0); V.B("DESPUÉS ▶", 118, y, 108, 28, () => Mueve(el, 1), 8.5, false, k == D_.Sons.Count - 1); y += 40;
            }
            int an = (w - 24) / 4; for (int i = 0; i < D_.Sons.Count; i++) { var s = D_.Sons[i]; var b = V.B(Con(s), 4 + i % 4 * (an + 6), y + i / 4 * 58, an, 52, () => { if (cambia) { elegido = elegido == s.Id ? "" : s.Id; V.Construir(); } else V.Hacer(() => Tocar(s.Id)); }, 9, cambia ? elegido == s.Id : Suena(s.Id)); pads.Add((b, s.Id)); } y += (D_.Sons.Count + 3) / 4 * 58 + 8;
            V.T("CÓMO DE FUERTE LOS OIGO YO", 6, y + 5, 230, 20, 9, Vista.Gris, true); V.Fila(new[] { ("0", "NADA"), ("35", "BAJO"), ("70", "NORMAL"), ("100", "ALTO") }, D_.Vol + "", 244, y, 80, v => { D_.Vol = int.Parse(v); Guarda(); }); y += 38;
            V.Si("Con teclas: Ctrl + Mayús + 1 … 9 (los nueve primeros, también jugando)", D_.Teclas_, 4, y, w, on => { D_.Teclas_ = on; Guarda(); PonTeclas(); V.Construir(); }); y += 34; if (Movil.Encendido) V.Parrafo("También los tienes en el móvil.", 6, y, w, 9.5, Vista.Gris); else { V.T("También salen en tu móvil, con «El móvil como mando».", 6, y + 5, 400, 20, 9.5, Vista.Gris); V.B("ABRIRLO", 420, y, 100, 28, Movil.Mostrar, 8.5); }
        }
        // ---------- lo que acaban de decir (BotoneraUltimo.cs) ----------
        static string nomU = ""; static int Ultimo_(int y, int w)
        {
            if (Ultimo.Cogido == null)
            {
                V.Si("Acordarme de los últimos " + Ultimo.SEG + " segundos" + (Ultimo.Recuerda && Ultimo.DeAmigos ? " de mis amigos" : ""), Ultimo.Recuerda, 4, y, 400, on => { Ultimo.Poner(on); V.Construir(); V.Di(on ? "Cuando digan algo bueno, pulsa GUARDAR LO ÚLTIMO." : "Olvidado."); }); V.B("GUARDAR LO ÚLTIMO", w - 190, y, 190, 30, () => { var m = Ultimo.Coger(); if (m != "") { V.Di(m, true); return; } nomU = ""; V.Construir(); }, 9, false, !Ultimo.Recuerda); return y + 40;
            }
            V.T("Marca el trozo que quieres:", 6, y, 300, 18, 9.5, Color.White, true); var cu = V.T((Ultimo.B - Ultimo.A).ToString("0.0") + " s", w - 80, y, 80, 18, 9.5, Vista.Gris); y += 20; Ultimo.Dibuja(V, 4, y, w, () => cu.Text = (Ultimo.B - Ultimo.A).ToString("0.0") + " s"); y += 84;
            V.Caja("ultimo", nomU, "Ponle nombre", 4, y, 220, 24, t => nomU = t, _ => V.Hacer(GuardarUltimo)); V.B("OÍRLO", 232, y, 100, 30, OirUltimo, 9); V.B("GUARDARLO", 338, y, 130, 30, () => V.Hacer(GuardarUltimo), 9.5, true); V.B("NO LO QUIERO", 474, y, 130, 30, () => { Callar(); Ultimo.Soltar(); V.Construir(); }, 8.5); return y + 42;
        }
        static void OirUltimo() { lock (ll) { bool ya = suenan.RemoveAll(x => x.Id == "ultimo") > 0; if (ya) return; var a = Nivelar(Ultimo.Trozo()); suenan.Add(new Suena_ { S = a, Id = "ultimo", V = 1, Suyo = a.Length }); callado = App.Ahora; } if (mios == null && !Lab.Prueba) mios = new Altavoz((b, n) => Mios(b, n), "", 60); reloj.Start(); }
        public static async Task GuardarUltimo()
        {
            if (Ultimo.Cogido == null) return; if (D_.Sons.Count >= CABEN) { V.Di("Ya no caben más: " + CABEN + " como mucho.", true); return; } Directory.CreateDirectory(Dir); var id = Guid.NewGuid().ToString("N").Substring(0, 10); var s = new Son { Id = id, Archivo = id + ".wav", Nombre = Corto(nomU.Trim() != "" ? nomU : "Lo de las " + DateTime.Now.ToString("HH:mm")) }; var tr = Ultimo.Trozo(); await Task.Run(() => Ultimo.Wav(Path.Combine(Dir, s.Archivo), tr)); D_.Sons.Insert(0, s); Callar(); Ultimo.Soltar(); Guarda(); PonTeclas(); V.Construir(); V.Di("Guardado: «" + s.Nombre + "».");
        }
        static string Con(Son s) { int i = D_.Sons.IndexOf(s); return D_.Teclas_ && i < 9 ? (i + 1) + " · " + s.Nombre : s.Nombre; }
        static void Mueve(Son s, int k) { int i = D_.Sons.IndexOf(s), j = i + k; if (j < 0 || j >= D_.Sons.Count) return; D_.Sons.RemoveAt(i); D_.Sons.Insert(j, s); Guarda(); PonTeclas(); V.Construir(); }
    }
}
