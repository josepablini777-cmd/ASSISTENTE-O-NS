// =====================================================================
//  SUBTÍTULOS EN DIRECTO (28/12/2026; botón c00lgui:envivo): escribe en pantalla lo que se oye en el PC (o solo a tus amigos de Discord) y lo pasa a español. Un vídeo en inglés, un directo japonés, alguien que habla flojito…
//  Camino: GrabaSonido (lo que suena) → 16 kHz → Corta (frases entre pausas, 8 s como mucho) → OidoVivo → traductor de siempre (TraductorMotor) → la capa de abajo. Todo en el PC; no se guarda nada en el disco.
//  OidoVivo = un ffmpeg con Whisper que se queda abierto con la IA cargada: cada frase va rellena de silencio hasta 10 s justos y contesta en una décima. Medio segundo de silencio al principio hace que cada trozo empuje al de antes.
//  Apagado de serie. Encendido ocupa ~1 GB de memoria de la gráfica y solo la usa cuando alguien habla.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    /// corta el sonido (16 kHz mono) en frases: empieza al oír algo y acaba en la pausa
    public class Corta
    {
        const int C = 320; readonly Action<float[]> frase; readonly List<float> b = new List<float>(); readonly Queue<float> antes = new Queue<float>(); readonly float[] q = new float[C]; int n; double piso = 0.003; int voz, calla, total; bool dentro; readonly int pausa, tope; /* desde cuántos segundos puede cortar aunque no haya silencio (0 = nunca) */ public double Musica; public bool Dentro => dentro; readonly List<double> niv = new List<double>(); public double Nivel { get; private set; }
        public Corta(Action<float[]> f, int pausa = 25, int tope = 8) { frase = f; this.pausa = pausa; this.tope = tope; }   // pausa = cuántas veces 20 ms callado; tope = segundos
        /// lo que lleve a medias, ya
        public void Acaba() { if (dentro) Echa(b.Count); dentro = false; }
        public void Mete(float[] x, int k) { for (int i = 0; i < k; i++) { q[n++] = x[i]; if (n == C) { n = 0; Cuadro(); } } }
        void Cuadro()
        {
            double s = 0; foreach (var v in q) s += v * v; s = Math.Sqrt(s / C); Nivel = Math.Max(s, Nivel * 0.8); piso = s < piso ? Math.Max(0.0004, piso * 0.7 + s * 0.3) : piso * 1.004; bool suena = s > Math.Min(0.03, Math.Max(0.004, piso * 3));
            if (!dentro) { foreach (var v in q) antes.Enqueue(v); while (antes.Count > 16000 * 3 / 10) antes.Dequeue(); voz = suena ? voz + 1 : Math.Max(0, voz - 1); if (voz >= 3) { dentro = true; b.Clear(); b.AddRange(antes); antes.Clear(); niv.Clear(); total = voz; voz = calla = 0; } return; }
            b.AddRange(q); niv.Add(s); if (suena) { calla = 0; total++; } else calla++;
            if (calla >= pausa) { Echa(b.Count - (calla - 8) * C); dentro = false; return; }
            // con música debajo nunca hay silencio: vale con que baje bastante respecto a lo que se venía oyendo
            if (Musica > 0 && niv.Count >= 50 * Musica && niv.Count % 3 == 0) { double ul = 0; for (int i = niv.Count - 11; i < niv.Count; i++) ul += niv[i]; ul /= 11; var o = niv.OrderBy(v => v).ToList(); if (ul < o[o.Count * 85 / 100] * .33) { Echa(b.Count - 3 * C); var r3 = b.GetRange(b.Count - 3 * C, 3 * C); b.Clear(); b.AddRange(r3); niv.Clear(); total = 0; return; } }
            if (b.Count < 16000 * tope) return; int m = niv.Count - 1; for (int i = niv.Count - 1; i > niv.Count - 125 && i > 0; i--) if (niv[i] < niv[m]) m = i;   // muy larga: se corta en el momento más flojo de los últimos 2,5 s
            int de = b.Count - (niv.Count - m) * C; var resto = b.GetRange(de, b.Count - de); var rn = niv.GetRange(m, niv.Count - m); Echa(de); b.Clear(); b.AddRange(resto); niv.Clear(); niv.AddRange(rn); total = 10;
        }
        void Echa(int k) { if (total >= 12 && k > 4800) frase(b.GetRange(0, Math.Min(k, b.Count)).ToArray()); total = 0; }
    }

    /// la IA que escucha, siempre cargada. Oir(frase) contesta por Dicho(número, texto, idioma), en otro hilo
    public class OidoVivo
    {
        public int Dura = 10; public string Idioma = "auto"; public double Hasta { get; private set; }   /* en qué segundo de su trozo acaba lo último que ha dicho */ int T => Dura * 16000; Process p; int va; readonly object ll = new object(); public event Action<int, string, string> Dicho; public string Mal = ""; volatile bool fin; public bool Vivo => p != null && !fin && !p.HasExited;
        public void Abrir(string ff, string modelo)
        {
            var i = new ProcessStartInfo(ff, Util.Args(new List<string> { "-y", "-hide_banner", "-loglevel", "error", "-f", "s16le", "-ar", "16000", "-ac", "1", "-i", "pipe:0", "-af", $"asetnsamples=n=1600,whisper=model={modelo}:language={Idioma}:queue={Dura}:format=json:destination=pipe\\\\:1", "-f", "null", "-" })) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Subs.Dir, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
            p = Process.Start(i); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } p.ErrorDataReceived += (s, e) => { if (e.Data != null) Mal = e.Data; }; p.OutputDataReceived += (s, e) => { if (e.Data != null) try { Lee(e.Data); } catch (Exception ex) { App.Log("subtítulos en directo", ex); } }; p.BeginErrorReadLine(); p.BeginOutputReadLine(); Manda(new byte[16000]);
        }
        void Lee(string l) { if (Subs.Linea(l, out var s, out var fi, out var t, out var i)) { Hasta = fi / 1000 - (int)(s / (Dura * 1000)) * Dura; Dicho?.Invoke((int)(s / (Dura * 1000)), Regex.Replace(t.Replace("\"", ""), @"\s+", " ").Trim(), i); } }
        /// devuelve el número de la frase
        public int Oir(float[] x)
        {
            float pico = 0.02f; foreach (var v in x) pico = Math.Max(pico, Math.Abs(v)); float k = Math.Min(12, 0.6f / pico); var b = new byte[T * 2]; int n = Math.Min(x.Length, T - 16000); for (int i = 0; i < n; i++) { int s = (int)(x[i] * k * 32767); b[i * 2] = (byte)s; b[i * 2 + 1] = (byte)(s >> 8); } lock (ll) { Manda(b); return va++; }
        }
        void Manda(byte[] b) { try { p.StandardInput.BaseStream.Write(b, 0, b.Length); p.StandardInput.BaseStream.Flush(); } catch (Exception) { if (!fin) Mal = Mal == "" ? "la IA que escucha se ha parado" : Mal; } }
        public void Cerrar() { fin = true; var q = p; p = null; if (q == null) return; try { if (!q.HasExited) q.Kill(); } catch { } q.Dispose(); }
    }

    public static class EnVivo
    {
        public class Datos { public string Que = "todo", Tam = "2", Sitio = "abajo"; public bool Traducir = true, Original; public int Pantalla; } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("envivo.json"); static void Guarda() => Almacen.Guardar("envivo.json", D_);
        public static readonly Vista V = new Vista("Subtítulos en directo", 620, 600, Construir) { Pie = () => Encendido ? Dice : "Apagado. Todo se queda en tu PC y no se guarda." };
        public class Frase { public int N; public string Texto = "", Idioma = "", Es = ""; public int T; public string Sale => Es != "" ? Es : Texto; }
        public static readonly List<Frase> L = new List<Frase>(); public static string Dice { get; private set; } = ""; public static bool Encendido { get; private set; } static OidoVivo oido; static Corta corta; static GrabaSonido graba; static long q0; static double leido; static int pid, busca; static System.Windows.Forms.Timer reloj; static Capa capa; static string pintada = ""; static bool abriendo;
        public static Frase Actual { get { var f = L.Count > 0 ? L[L.Count - 1] : null; return f != null && f.Sale != "" && unchecked(App.Ahora - f.T) < Dura(f) ? f : null; } } static int Dura(Frase f) => 2800 + f.Sale.Length * 65;

        public static void Alternar() { if (Encendido) Apagar(); else V.Hacer(Encender); }
        public static async Task Encender()
        {
            if (Encendido || abriendo) return; var mo = Subs.Modelos.FirstOrDefault(Subs.HayModelo); if (mo == null) { V.Mostrar(); return; } abriendo = true; try
            {
                Dice = "Cargando la IA que escucha…"; var ff = await Task.Run(() => Subs.Ff()); if (ff == "") { await Task.Run((Action)Subs.Mirar); V.Construir(); V.Di("Falta el motor que escucha. Pulsa PREPARARLO.", true); return; }
                var o = new OidoVivo(); o.Dicho += (n, t, i) => App.Panel?.BeginInvoke((Action)(() => { if (oido == o) Llega(n, t, i); })); await Task.Run(() => o.Abrir(ff, mo.Archivo)); oido = o; corta = new Corta(x => { var q = oido; if (q != null) Task.Run(() => q.Oir(x)); }) { Musica = 3 }; L.Clear(); Encendido = true; Dice = "Escuchando…"; q0 = GrabaSonido.Ahora100(); leido = 0; pid = 0; busca = App.Ahora - 9999; Fuente();
                if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 100 }; reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("subtítulos en directo", ex); } }; } reloj.Start();
            }
            finally { abriendo = false; V.Construir(); }
        }
        public static void Apagar() { Encendido = false; reloj?.Stop(); graba?.Parar(); graba = null; oido?.Cerrar(); oido = null; corta = null; capa?.Close(); capa?.Dispose(); capa = null; pintada = ""; V.Construir(); }
        /// de dónde se oye: todo lo que suena, o solo el programa de hablar
        static void Fuente()
        {
            if (Lab.Prueba) return; if (D_.Que == "todo") { if (graba == null) { graba = new GrabaSonido(true, q0, 6); leido = Hora - 0.2; } return; }
            if (pid != 0 && SonidoDe.Vivo(pid) || unchecked(App.Ahora - busca) < 4000) return; busca = App.Ahora; int p = SonidoDe.PidAmigos(); if (p == 0) { graba?.Parar(); graba = null; pid = 0; Dice = "Abre Discord y te escribo lo que digan."; V.F?.Invalidate(); return; } pid = p; graba?.Parar(); graba = new GrabaSonido(pid, false, q0, 6); leido = Hora - 0.2; Dice = "Escuchando a tus amigos…"; V.F?.Invalidate();
        }
        static double Hora => (GrabaSonido.Ahora100() - q0) / 1e7; static readonly float[] m16 = new float[16000];
        public static void Mete(float[] x, int n) => corta?.Mete(x, n);
        static void Paso()
        {
            Fuente(); var g = graba; if (g != null)
            {
                double hasta = Hora - 0.15; if (hasta - leido > 5) leido = hasta - 0.1; int n = (int)((hasta - leido) * 16000); if (n > 0) { n = Math.Min(n, m16.Length); var a = new int[n * 6]; g.Sumar(a, leido); for (int i = 0; i < n; i++) { int s = 0; for (int k = 0; k < 6; k++) s += a[i * 6 + k]; m16[i] = s / (6 * 32768f); } leido += n / 16000.0; Mete(m16, n); }
            }
            if (oido != null && !oido.Vivo) { var mal = oido.Mal; App.Log("subtítulos en directo", new Exception(mal)); Apagar(); V.Di("La IA que escucha se ha parado. Enciéndelos otra vez.", true); return; } Pinta(); barra?.Invalidate();
        }
        // ---- lo que ha oído ----
        /// fuera lo que la IA se inventa cuando no habla nadie. «» = no era nada
        public static string Limpia(string t)
        {
            t = Regex.Replace(t ?? "", @"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*|[♪♫\uFFFD]", " "); t = Regex.Replace(t, @"\s+", " ").Trim(' ', '-', '>', '*'); if (!t.Any(char.IsLetterOrDigit)) return "";
            var s = t.ToLowerInvariant().Trim('.', '!', '¡', '?', '¿', ' ', '…', '。', '！'); if (Regex.IsMatch(s, @"amara\.org|^subt[ií]tulos (por|realizados)|^gracias( por ver.*)?$|^thank(s| you)( so much)? for watching|^(please )?subscribe|^suscr[ií]bete( al canal)?$|^(you|bye|thank you|so|okay)$|ご視聴ありがとうございました|^music$|^música$")) return "";
            t = Regex.Replace(t, @"(?<=^|[.!?…] )([^.!?…]{10,}[.!?…]+)( \1)+", "$1"); /* la misma frase dos veces seguidas */
            var w = s.Split(' '); if (w.Length >= 8 && w.Distinct().Count() <= 2) return ""; return t;
        }
        static async void Llega(int n, string t, string id)
        {
            t = Limpia(t); if (t == "" || !Encendido) return; var f = L.LastOrDefault(); if (f != null && f.N == n) f.Texto = (f.Texto + " " + t).Trim(); else { if (f != null && f.Texto == t && t.Length < 14 && unchecked(App.Ahora - f.T) < 4000) return; f = new Frase { N = n, Texto = t, Idioma = id }; L.Add(f); if (L.Count > 200) L.RemoveAt(0); }
            f.T = App.Ahora; var de = f.Texto; if (D_.Traducir && id != "es" && id != "" && TraductorMotor.Idiomas.Any(i => i.Id == id) && TraductorMotor.Lista(id)) { f.Es = "…"; try { var r = await TraductorMotor.Traducir(id, new[] { de }); if (f.Texto == de) { f.Es = r[0]; f.T = App.Ahora; } } catch (Exception ex) { App.Log("subtítulos en directo: traducir", ex); if (f.Texto == de) f.Es = ""; } if (f.Es == "…" && f.Texto == de) f.Es = ""; } if (V.SeVe) V.Construir(); Pinta();
        }
        /// lo que se ve abajo: la frase y, si es corta y reciente, la de antes encima
        static void Pinta()
        {
            var f = Actual; if (f == null || f.Es == "…") { if (f == null && capa != null && capa.Visible) { capa.Hide(); pintada = ""; } return; } string t = f.Sale, o = D_.Original && f.Es != "" ? f.Texto : ""; var ant = L.Count > 1 ? L[L.Count - 2] : null; if (ant != null && ant.Sale != "…" && unchecked(App.Ahora - ant.T) < 5000 && ant.Sale.Length + t.Length < 130 && o == "") t = ant.Sale + "\n" + t;
            var k = t + "|" + o + D_.Tam + D_.Sitio; if (k == pintada && capa != null && capa.Visible) return; pintada = k; capa ??= new Capa("Subtítulos en directo"); var a = Lab.Prueba ? new Rectangle(0, 0, 1920, 1080) : Capa.PantallaDelante(); float em = a.Height / 1080f * (D_.Tam == "1" ? 26 : D_.Tam == "3" ? 46 : 35); int tope = (int)(a.Width * 0.62f);
            using (var fo = new Font("Segoe UI", em, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Segoe UI", em * 0.62f, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                SizeF s, s2 = SizeF.Empty; using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) { g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; s = g.MeasureString(t, fo, tope, sf); if (o != "") s2 = g.MeasureString(o, f2, tope, sf); } int w = (int)(Math.Max(s.Width, s2.Width) + em * 1.4f), h = (int)(s.Height + s2.Height + em * 0.6f), x = a.X + (a.Width - w) / 2, y = D_.Sitio == "arriba" ? a.Y + (int)(a.Height * 0.05) : a.Bottom - h - (int)(a.Height * 0.11);
                capa.Pinta(x, y, w, h, g => { using (var p = Capa.Redondo(new RectangleF(0, 0, w - 1, h - 1), em * 0.35f)) using (var fon = new SolidBrush(Color.FromArgb(205, 8, 8, 12))) g.FillPath(fon, p); if (o != "") using (var gr = new SolidBrush(Color.FromArgb(185, 185, 195))) g.DrawString(o, f2, gr, new RectangleF(em * 0.7f, em * 0.3f, w - em * 1.4f + 2, s2.Height + 4), sf); g.DrawString(t, fo, Brushes.White, new RectangleF(em * 0.7f - 2, em * 0.3f + s2.Height, w - em * 1.4f + 4, s.Height + 4), sf); });
            }
        }
        public static Bitmap PruebaCapa => capa?.Ultima; static Lienzo barra;

        // ---------- la ventana ----------
        public static void Mostrar() { V.Mostrar(); if (!Subs.Lista) Task.Run((Action)Subs.Mirar).ContinueWith(_ => V.Construir()); } public static void CerrarTodo() { Apagar(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; barra = null; if (!Subs.Lista)
            {
                y = V.Parrafo("Te escribo en la pantalla lo que se oye en el PC, y si es otro idioma te lo pongo en español.", 6, y, w, 12, Color.White, true) + 4; y = V.Parrafo("Hace falta la IA que escucha. Es la misma de los subtítulos del editor: se baja una vez y no manda nada a internet.", 6, y, w, 10.5, Vista.Gris) + 6;
                if (Subs.Instalando) { V.T(Subs.Detalle, 6, y, w, 22, 10.5, Color.White); V.B("PARAR", 4, y + 28, 110, 30, Subs.Cancelar); var t = new System.Windows.Forms.Timer { Interval = 700 }; t.Tick += (s, e) => { t.Dispose(); V.Construir(); }; t.Start(); }
                else V.B("PREPARARLO (" + Subs.Mb(Subs.Modelos[0]) + " MB)", 4, y, 220, 38, () => { V.Hacer(async () => { if (!await Subs.Instalar("buena")) V.Di("No he podido: " + Subs.UltimoError, true); V.Construir(); }); V.Construir(); }, 10); return;
            }
            V.B(Encendido ? "✔ ENCENDIDOS" : "ENCENDER", 4, y, 220, 40, Alternar, 11, Encendido); barra = V.Pinta(236, y + 14, w - 236, 12, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 236, 12); double q = corta == null ? 0 : Math.Min(1, Math.Sqrt(corta.Nivel * 4)); using (var b = new SolidBrush(Tema.TC(255))) g.FillRectangle(b, 0, 0, (float)((w - 236) * q), 12); }); y += 52;
            V.T("QUÉ ESCUCHO", 6, y + 6, 120, 20, 10, Vista.Acento, true); V.Fila(new[] { ("todo", "TODO LO QUE SUENA"), ("amigos", "SOLO A MIS AMIGOS") }, D_.Que, 130, y, 180, q => { D_.Que = q; Guarda(); graba?.Parar(); graba = null; pid = 0; busca = App.Ahora - 9999; Dice = "Escuchando…"; }); y += 36;
            V.T("TAMAÑO", 6, y + 6, 120, 20, 10, Vista.Acento, true); V.Fila(new[] { ("1", "PEQUEÑO"), ("2", "NORMAL"), ("3", "GRANDE") }, D_.Tam, 130, y, 117, q => { D_.Tam = q; Guarda(); }); y += 36;
            V.T("SITIO", 6, y + 6, 120, 20, 10, Vista.Acento, true); V.Fila(new[] { ("abajo", "ABAJO"), ("arriba", "ARRIBA") }, D_.Sitio, 130, y, 180, q => { D_.Sitio = q; Guarda(); }); y += 36;
            V.Si("Pasarlo a español", D_.Traducir, 6, y, 260, q => { D_.Traducir = q; Guarda(); }); V.Si("También como lo dicen", D_.Original, 300, y, 260, q => { D_.Original = q; Guarda(); }); y += 36;
            var pide = L.Select(f => f.Idioma).Concat(new[] { "en" }).Distinct().Where(i => i != "es" && TraductorMotor.Idiomas.Any(q => q.Id == i) && !TraductorMotor.Lista(i)).LastOrDefault();
            if (D_.Traducir && TraductorMotor.Instalando != "") { V.T(TraductorMotor.Detalle, 6, y, w, 20, 10, Vista.Ambar); y += 28; var t = new System.Windows.Forms.Timer { Interval = 700 }; t.Tick += (s, e) => { t.Dispose(); V.Construir(); }; t.Start(); }
            else if (D_.Traducir && pide != null) { V.T("Para traducir el " + TraductorMotor.De(pide).Nombre.ToLower() + " falta su diccionario.", 6, y + 6, 340, 20, 10, Vista.Ambar); V.B("BAJARLO (" + TraductorMotor.Mb(pide) + " MB)", 380, y, 180, 28, () => { V.Hacer(async () => { await TraductorMotor.Instalar(pide); V.Construir(); }); V.Construir(); }, 9); y += 36; }
            V.T("LO ÚLTIMO", 6, y + 6, 120, 20, 10, Vista.Acento, true); if (L.Count > 0) V.B("COPIAR TODO", 440, y, 120, 26, () => V.Copiar(string.Join("\r\n", L.Select(f => f.Sale))), 8.5); y += 32; if (L.Count == 0) V.Parrafo(Encendido ? "En cuanto alguien hable, sale aquí." : "Enciéndelos y pon un vídeo o entra en una llamada. Tu voz no la escribo: solo lo que suena.", 6, y, w, 10.5, Vista.Gris);
            foreach (var f in Enumerable.Reverse(L).Take(12)) { if (f.Es != "" && f.Es != "…") y = V.Parrafo(f.Texto, 6, y, w, 9, Vista.Gris, false, 0); y = V.Parrafo(f.Sale, 6, y, w, 11, Color.White, false, 8); }
        }
    }
}
