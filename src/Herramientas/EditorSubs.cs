// SUBTÍTULOS AUTOMÁTICOS y NIVELES DE SONIDO del editor.
//   Subs = la IA que escucha: Whisper (OpenAI, MIT) en el formato de whisper.cpp. Quien lo ejecuta es ffmpeg, que lo lleva dentro desde la
//          versión 8 (filtro «whisper»): si el ffmpeg del PC lo trae, solo se baja el modelo; si no, también un ffmpeg de gyan.dev que lo trae
//          (a herramientas\subtitulos, sin tocar el motor). Todo pasa en el PC: el sonido no se manda a ningún sitio.
//   Se escucha a trozos de 30 s justos (lo que mira Whisper de una vez) cortados en los silencios, y se piden los tiempos palabra a palabra:
//   la página las junta en frases (auto.js). Los silencios se saltan: ahí Whisper se inventa cosas.
//   OJO: whisper.cpp no abre rutas con ñ ni acentos. Por eso ffmpeg arranca EN la carpeta del modelo y se le da solo el nombre.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static class Subs
    {
        public class Modelo { public string Clave, Archivo, Sha; public long Tam; }
        public static readonly Modelo[] Modelos =
        {
            new Modelo { Clave = "buena", Archivo = "ggml-large-v3-turbo-q5_0.bin", Tam = 574041195, Sha = "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2" },
            new Modelo { Clave = "rapida", Archivo = "ggml-small-q5_1.bin", Tam = 190085487, Sha = "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb" },
        };
        const string UrlModelos = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/";
        const string UrlFf = "https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-full_build-shared.zip";
        const string ShaFf = "d010a19b78d5eae62dca8d4c7f195acd56dae8ed6fb85f72821edd9437da2898"; const long TamFf = 104990867;

        public static string Dir => Path.Combine(Motor.Dir, "subtitulos");
        static string FfPropio => Path.Combine(Dir, "ffmpeg", "ffmpeg.exe");
        public static Modelo De(string clave) => Modelos.FirstOrDefault(m => m.Clave == clave) ?? Modelos[0];
        public static bool HayModelo(Modelo m) { try { return new FileInfo(Path.Combine(Dir, m.Archivo)) is var f && f.Exists && f.Length == m.Tam; } catch { return false; } }

        // ---------- qué ffmpeg sabe escuchar ----------
        static readonly Dictionary<string, bool> saben = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        static bool Sabe(string ff)
        {
            string k; try { k = ff + "|" + File.GetLastWriteTimeUtc(ff).Ticks; } catch { return false; }
            lock (saben) if (saben.TryGetValue(k, out var v)) return v;
            bool si = false;
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(ff, "-hide_banner -h filter=whisper") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }))
                { p.ErrorDataReceived += (s, e) => { }; p.BeginErrorReadLine(); var o = p.StandardOutput.ReadToEndAsync(); if (p.WaitForExit(20000)) si = o.Result.Contains("vad_model"); else try { p.Kill(); } catch { } }
            }
            catch (Exception ex) { App.Log("subtítulos: probar ffmpeg", ex); }
            lock (saben) saben[k] = si; return si;
        }
        /// el ffmpeg que trae Whisper ("" = ninguno). Arranca programas: siempre en segundo plano
        public static string Ff() => (File.Exists(FfPropio) ? new[] { FfPropio } : new string[0]).Concat(Motor.LosFf()).FirstOrDefault(Sabe) ?? "";
        static int faltaFf = -1;   // -1 = aún no se sabe
        public static bool FaltaFf => faltaFf == 1 && !File.Exists(FfPropio);
        public static void Mirar() { faltaFf = Ff() == "" ? 1 : 0; }

        // ---------- cómo está (sin arrancar nada: lo pregunta la ventana de Descargas dos veces por segundo) ----------
        public static bool Lista => Modelos.Any(HayModelo) && !FaltaFf;
        public static bool HayAlgo => Directory.Exists(Dir);
        public static string Texto => string.Join("  ·  ", Modelos.Where(HayModelo).Select(m => m.Clave == "buena" ? "modelo bueno" : "modelo rápido"));
        public static int Mb(Modelo m) => (int)(((HayModelo(m) ? 0 : m.Tam) + (FaltaFf ? TamFf : 0)) >> 20);
        public static bool Instalando { get; private set; }
        public static double Pct { get; private set; }
        public static string Detalle { get; private set; } = "";
        public static string UltimoError { get; private set; } = "";
        static CancellationTokenSource corta;
        public static void Cancelar() { try { corta?.Cancel(); } catch (ObjectDisposedException) { } }

        // ---------- instalar ----------
        public static async Task<bool> Instalar(string clave, Action<double, string> avisa = null)
        {
            if (Instalando) { UltimoError = "ya se está instalando"; return false; }
            Instalando = true; UltimoError = ""; Pct = 0; Detalle = "Empezando..."; var m = De(clave); var c = corta = new CancellationTokenSource();
            try
            {
                await Task.Run((Action)Mirar); Directory.CreateDirectory(Dir);
                bool ff = FaltaFf, mo = !HayModelo(m); long todo = (ff ? TamFf : 0) + (mo ? m.Tam : 0), antes = 0;
                var libre = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Dir))).AvailableFreeSpace;
                if (libre < todo + (ff ? 400L << 20 : 0) + (200L << 20)) throw new IOException("espacio en disco");
                void Va(string que, long lleva) { Pct = todo > 0 ? Math.Min(1, (double)(antes + lleva) / todo) : 1; Detalle = $"Bajando {que}: {Util.Tam(antes + lleva)} de {Util.Tam(todo)}"; avisa?.Invoke(Pct, Detalle); }
                if (ff)
                {
                    var zip = Path.Combine(Dir, "ffmpeg.zip"); await Bajar(UrlFf, zip, TamFf, ShaFf, l => Va("el motor", l), c.Token);
                    Detalle = "Descomprimiendo..."; avisa?.Invoke(Pct, Detalle);
                    await Task.Run(() =>
                    {
                        var d = Path.GetDirectoryName(FfPropio); Directory.CreateDirectory(d);
                        using (var z = ZipFile.OpenRead(zip)) foreach (var e in z.Entries)
                            if (e.FullName.Contains("/bin/") && (e.Name == "ffmpeg.exe" || e.Name.EndsWith(".dll")) || e.Name == "LICENSE") e.ExtractToFile(Path.Combine(d, e.Name), true);
                        File.Delete(zip);
                    });
                    antes += TamFf;
                }
                if (mo) await Bajar(UrlModelos + m.Archivo, Path.Combine(Dir, m.Archivo), m.Tam, m.Sha, l => Va("la IA", l), c.Token);
                await Task.Run((Action)Mirar); if (FaltaFf) throw new Exception("el motor que se ha bajado no arranca en este PC.");
                return true;
            }
            catch (Exception) when (c.IsCancellationRequested) { UltimoError = "cancelado"; return false; }
            catch (Exception ex) { App.Log("subtítulos: instalar", ex); UltimoError = Red.Explicar(ex); return false; }
            finally { Instalando = false; corta = null; c.Dispose(); }
        }
        // archivos grandes: a disco (.part), sigue por donde iba si se corta, y al final se comprueba la huella
        internal static async Task Bajar(string url, string destino, long tam, string sha, Action<long> va, CancellationToken ct)
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var part = destino + ".part";
            for (int vez = 1; ; vez++)
            {
                try
                {
                    long hay = File.Exists(part) ? new FileInfo(part).Length : 0; if (hay > tam) { File.Delete(part); hay = 0; }
                    if (hay < tam)
                        using (var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }) using (var q = new HttpRequestMessage(HttpMethod.Get, url))
                        {
                            q.Headers.UserAgent.ParseAdd("c00lgui"); if (hay > 0) q.Headers.Range = new RangeHeaderValue(hay, null);
                            using (var quieto = CancellationTokenSource.CreateLinkedTokenSource(ct))
                            {
                                quieto.CancelAfter(40000);
                                using (var r = await http.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, quieto.Token).ConfigureAwait(false))
                                {
                                    r.EnsureSuccessStatusCode(); if ((int)r.StatusCode != 206) hay = 0;
                                    using (var s = await r.Content.ReadAsStreamAsync().ConfigureAwait(false)) using (quieto.Token.Register(() => s.Dispose())) using (var f = new FileStream(part, hay > 0 ? FileMode.Append : FileMode.Create))
                                    {
                                        var b = new byte[1 << 18]; int n, visto = 0;
                                        while ((n = await s.ReadAsync(b, 0, b.Length, quieto.Token).ConfigureAwait(false)) > 0)
                                        { f.Write(b, 0, n); hay += n; quieto.CancelAfter(40000); if (unchecked(App.Ahora - visto) > 200) { visto = App.Ahora; va(hay); } }
                                    }
                                }
                            }
                        }
                    if (hay != tam) throw new Exception("la descarga se ha quedado parada");
                    va(tam); string h; using (var a = SHA256.Create()) using (var f = File.OpenRead(part)) h = string.Concat((await Task.Run(() => a.ComputeHash(f)).ConfigureAwait(false)).Select(x => x.ToString("x2")));
                    if (h != sha) { File.Delete(part); throw new Exception("lo que ha llegado no es el archivo oficial (su huella no coincide). No se instala, por seguridad."); }
                    if (File.Exists(destino)) File.Delete(destino); File.Move(part, destino); return;
                }
                catch (Exception) when (vez < 4 && !ct.IsCancellationRequested) { }
                await Task.Delay(1200 * vez, ct).ConfigureAwait(false);
            }
        }

        // ---------- niveles: el volumen cada 20 ms, en dB + 100 (un byte) ----------
        public static byte[] Niveles(string raw, int hz)
        {
            int n = hz / 50; var b = new byte[n * 2]; var l = new List<byte>((int)Math.Min(1 << 24, new FileInfo(raw).Length / b.Length + 1));
            using (var f = new BufferedStream(File.OpenRead(raw), 1 << 20))
                while (true)
                {
                    int hay = 0, k; while (hay < b.Length && (k = f.Read(b, hay, b.Length - hay)) > 0) hay += k; if (hay < 2) break;
                    double s = 0; int m = hay / 2; for (int i = 0; i < m; i++) { double v = (short)(b[i * 2] | b[i * 2 + 1] << 8) / 32768.0; s += v * v; }
                    l.Add((byte)Math.Max(0, Math.Min(100, Math.Round(100 + 10 * Math.Log10(s / m + 1e-10)))));
                }
            return l.ToArray();
        }
        static double Pc(byte[] orden, double p) => orden.Length == 0 ? 0 : orden[(int)Math.Min(orden.Length - 1, orden.Length * p)];
        /// a partir de qué nivel se considera que ahí suena algo
        public static double Umbral(byte[] niv)
        {
            var o = (byte[])niv.Clone(); Array.Sort(o); double bajo = Pc(o, 0.1), alto = Pc(o, 0.95);
            return Math.Max(40, Math.Min(bajo + 6, Math.Min(65, alto - 15)));
        }
        /// un rato en que suena algo: cuadros [A, Z) del sonido, que en lo que oye Whisper van en el trozo Q, a partir del cuadro En
        /// una línea de lo que ha oído la IA (milésimas). ffmpeg no protege las comillas («"text":""Hola"»): su JSON sale roto y con un lector normal esa frase se perdía. Por eso se lee a mano
        public static bool Linea(string l, out double ini, out double fin, out string texto, out string idioma) { ini = fin = 0; texto = idioma = ""; var m = Regex.Match(l ?? "", @"^\s*\{""start"":(\d+),""end"":(\d+),""text"":""(.*?)""(?:,""language"":""([a-zA-Z-]*)"")?\}\s*$"); if (!m.Success) return false; ini = double.Parse(m.Groups[1].Value); fin = double.Parse(m.Groups[2].Value); texto = m.Groups[3].Value.Replace("\\\"", "\"").Trim(); idioma = m.Groups[4].Value; return true; }
        public class Rato { public int A, Z, Q, En; }
        /// lo que hay que escuchar, repartido en trozos de 29 s como mucho. Las pausas largas se quitan (se dejan 0,4 s): con ellas, Whisper adelanta las palabras
        public static List<Rato> Ratos(byte[] niv, double u)
        {
            const int Max = 1450, Aire = 10; int n = niv.Length; var l = new List<Rato>();
            for (int i = 0; i < n; i++)
            {
                if (niv[i] <= u) continue;
                if (l.Count > 0 && i - l[l.Count - 1].Z < 25) l[l.Count - 1].Z = i + 1; else l.Add(new Rato { A = i, Z = i + 1 });
            }
            l.RemoveAll(x => { int s = 0; for (int k = x.A; k < x.Z; k++) if (niv[k] > u) s++; return s < 5; });   // un clic suelto
            foreach (var x in l) { x.A = Math.Max(0, x.A - Aire); x.Z = Math.Min(n, x.Z + Aire); }
            var r = new List<Rato>(); int q = 0, lleva = 0;
            foreach (var x in l)
                for (int a = x.A; a < x.Z;)
                {
                    int z = x.Z;
                    if (z - a > Max)
                    {   // habla sin parar: se corta donde menos suena
                        double mejor = 1e9; int donde = a + Max;
                        for (int k = a + 900; k + 15 <= a + Max; k++) { double s = 0; for (int m = k; m < k + 15; m++) s += niv[m]; if (s < mejor) { mejor = s; donde = k + 7; } }
                        z = donde;
                    }
                    if (lleva > 0 && lleva + z - a > Max) { q++; lleva = 0; }
                    r.Add(new Rato { A = a, Z = z, Q = q, En = lleva }); lleva += z - a; a = z;
                }
            return r;
        }
    }

    public static partial class EditorNuevo
    {
        // el volumen de un archivo entero cada 20 ms (para QUITAR SILENCIOS): se hace una vez y se guarda
        static string RutaNiveles(string r) => Base(r) + "_niv.bin";
        static async Task HacerNiveles(string r)
        {
            var sal = RutaNiveles(r); if (File.Exists(sal)) return;
            var raw = await Ff(sal + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".raw", "-i", r, "-map", "0:a:0", "-af", "highpass=f=90", "-ac", "1", "-ar", "8000", "-f", "s16le");
            try { var n = await Task.Run(() => Subs.Niveles(raw, 8000)); File.WriteAllBytes(sal, n); } finally { File.Delete(raw); }
        }

        // los graves y todo el sonido, cada 20 ms, uno detrás de otro (para AL RITMO: editor\ritmo.js)
        static string RutaGolpes(string r) => Base(r) + "_gol.bin";
        static async Task HacerGolpes(string r)
        {
            var sal = RutaGolpes(r); if (File.Exists(sal)) return; var l = new List<byte[]>();
            foreach (var fi in new[] { "lowpass=f=150,lowpass=f=150", "highpass=f=40" }) { var raw = await Ff(sal + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".raw", "-i", r, "-map", "0:a:0", "-af", fi, "-ac", "1", "-ar", "8000", "-f", "s16le"); try { l.Add(await Task.Run(() => Subs.Niveles(raw, 8000))); } finally { File.Delete(raw); } }
            int n = Math.Min(l[0].Length, l[1].Length); File.WriteAllBytes(sal, l[0].Take(n).Concat(l[1].Take(n)).ToArray());
        }

        static async Task InstalarSubs(string modelo)
        {
            int visto = 0;
            if (!await Subs.Instalar(modelo, (p, t) => { if (unchecked(App.Ahora - visto) < 150) return; visto = App.Ahora; Enviar("avance", new Dictionary<string, object> { ["pct"] = p, ["txt"] = t }); }))
                throw new Aviso(Subs.UltimoError == "cancelado" ? "cancelado" : "No se ha podido instalar: " + Subs.UltimoError);
        }

        // escucha [a, b] segundos de un archivo y devuelve [[empieza, acaba, "palabra"], ...] en segundos del archivo
        static async Task<object> Transcribir(string r, string voz, double a, double b, string idioma, string modelo)
        {
            if (!Regex.IsMatch(idioma, "^(auto|[a-z]{2})$")) throw new Aviso("idioma raro");
            var mo = Subs.De(modelo); if (!Subs.HayModelo(mo)) throw new Aviso("falta bajar la IA de los subtítulos");
            if (voz == "solovoz" && Separado(r)) voz = "_voz.wav"; else voz = "";
            var src = voz == "" ? r : Base(r) + voz; a = Math.Max(0, a);
            var guardado = Base(r) + "_subs_" + Huella($"6|{mo.Archivo}|{idioma}|{a.ToString("0.00", Inv)}|{b.ToString("0.00", Inv)}|{voz}") + ".json";
            if (File.Exists(guardado)) return Js.DeserializeObject(File.ReadAllText(guardado));
            var ff = await Task.Run(() => Subs.Ff()); if (ff == "") throw new Aviso("este ffmpeg no sabe hacer subtítulos: instálalos en Ajustes > Descargas");
            string id = Guid.NewGuid().ToString("N").Substring(0, 8), raw = Path.Combine(Cache, "sub_" + id + ".raw"), wav = Path.Combine(Cache, "sub_" + id + ".wav"), nom = "sal_" + id + ".json", sal = Path.Combine(Subs.Dir, nom);
            try
            {
                Enviar("avance", new Dictionary<string, object> { ["pct"] = 0.0, ["txt"] = "sacando el sonido…" });
                await Ff(raw, "-ss", a.ToString("0.###", Inv), "-t", Math.Max(0.1, b - a).ToString("0.###", Inv), "-i", src, "-map", "0:a:0", "-ac", "1", "-ar", "16000", "-f", "s16le");
                var niv = await Task.Run(() => Subs.Niveles(raw, 16000)); double u = Subs.Umbral(niv); var tr = Subs.Ratos(niv, u);
                var pal = new List<object[]>();
                if (tr.Count > 0)
                {
                    await Task.Run(() => EscribirTrozos(raw, wav, tr));
                    await Largo(ff, new List<string> { "-y", "-nostdin", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1", "-i", wav, "-af", $"asetnsamples=n=1600,whisper=model={mo.Archivo}:language={idioma}:queue=30:max_len=1:format=json:destination={nom}", "-f", "null", "-" },
                        (tr[tr.Count - 1].Q + 1) * 30.0, "escuchando… (la primera vez tarda un poco más)", Subs.Dir);
                    if (File.Exists(sal)) pal = await Task.Run(() => Palabras(File.ReadAllLines(sal, Encoding.UTF8), tr, niv, u, a));
                }
                var res = pal.ToArray(); File.WriteAllText(guardado, Js.Serialize(res), new UTF8Encoding(false)); return res;
            }
            finally { foreach (var f in new[] { raw, wav, sal }) try { File.Delete(f); } catch { } }
        }
        // un WAV con cada trozo relleno de silencio hasta 30 s justos: así ffmpeg le da a Whisper un trozo cada vez
        internal static void EscribirTrozos(string raw, string wav, List<Subs.Rato> tr)
        {
            const int T = 30 * 16000 * 2; long datos = (long)(tr[tr.Count - 1].Q + 1) * T; var buf = new byte[T];
            using (var o = File.Create(wav)) using (var w = new BinaryWriter(o)) using (var f = File.OpenRead(raw))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)Math.Min(uint.MaxValue, 36 + datos)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write((uint)Math.Min(uint.MaxValue, datos));
                foreach (var g in tr.GroupBy(x => x.Q))
                {
                    Array.Clear(buf, 0, T); foreach (var x in g) { f.Position = x.A * 640L; int en = x.En * 640, fin = en + (x.Z - x.A) * 640, k; while (en < fin && (k = f.Read(buf, en, fin - en)) > 0) en += k; }
                    w.Write(buf, 0, T);
                }
            }
        }
        // *gruñidos*, *música*: puede venir en una palabra o en varias, con el * suelto. Un * sin pareja se quita él solo
        static List<(double s, double e, string t)> SinEstrellas(List<(double s, double e, string t)> l)
        {
            if (!l.Any(p => p.t.Contains("*"))) return l; var b = new StringBuilder(); var de = new List<int>(); for (int i = 0; i < l.Count; i++) { b.Append(l[i].t).Append(' '); while (de.Count < b.Length) de.Add(i); } var s = b.ToString(); var q = l.Select(_ => new StringBuilder()).ToArray(); int va = 0; void Pon(int a, int z) { for (int k = a; k < z; k++) q[de[k]].Append(s[k]); }
            foreach (Match m in Regex.Matches(s, @"\*[^*]{1,40}\*|\*")) { Pon(va, m.Index); va = m.Index + m.Length; } Pon(va, s.Length); return l.Select((p, i) => (p.s, p.e, q[i].ToString().Trim())).Where(p => p.Item3 != "").ToList();
        }
        // lo que dice Whisper, colocado en su sitio y sin lo que se inventa
        internal static List<object[]> Palabras(string[] lineas, List<Subs.Rato> tr, byte[] niv, double u, double desde)
        {
            var l = new List<(double s, double e, string t)>(); string cor = "";
            foreach (var x in lineas)
            {
                if (!Subs.Linea(x, out var ms0, out var ms1, out var t, out _)) continue;
                t = t.Replace("\uFFFD", "").Trim(); if (t.Trim('"', ' ') == "") continue;
                // [Música], (risas), ♪: no es algo que se diga
                if (cor != "") { if (t.Contains(cor)) cor = ""; continue; }
                if (t[0] == '[' || t[0] == '(') { var c = t[0] == '[' ? "]" : ")"; if (!t.Contains(c)) cor = c; continue; }
                if (t.Trim('♪', '♫', '-', ' ') == "") continue;
                double s = ms0 / 1000, e = ms1 / 1000; int q = (int)(s / 30), fs = (int)((s - q * 30) * 50);
                int c0 = tr.FindLastIndex(o => o.Q == q && o.En <= fs); if (c0 < 0) continue; var x0 = tr[c0]; double va = Math.Min(x0.Z, x0.A + (s - q * 30) * 50 - x0.En), dura = Math.Max(0, e - s);
                // empieza justo al final de un rato y la frase anterior ya había acabado: es la primera palabra del rato siguiente (Whisper tira a adelantarse)
                if (c0 + 1 < tr.Count && tr[c0 + 1].Q == q && l.Count > 0 && ".?!…".IndexOf(l[l.Count - 1].t[l[l.Count - 1].t.Length - 1]) >= 0 && x0.Z - va < 28) { double mas = (x0.Z - va) / 50; x0 = tr[c0 + 1]; va = x0.A; dura = Math.Max(0, dura - mas); }
                s = va / 50; e = Math.Min(x0.Z / 50.0, s + dura); l.Add((s, Math.Max(s, e), t));
            }
            l = SinEstrellas(l);
            // cuatro palabras en ruso o en japonés dentro de un texto largo en letras de las nuestras: se las inventa con la música
            bool Otro(string t) => t.Any(c => c >= '\u0370' && char.IsLetter(c) && !(c >= '\u1E00' && c < '\u2000')); int ot = l.Count(p => Otro(p.t)); if (ot > 0 && l.Count >= 40 && ot * 20 < l.Count) l.RemoveAll(p => Otro(p.t));
            // la firma que Whisper se inventa al final de muchos vídeos
            for (int i = 0; i < l.Count; i++)
            {
                var tx = string.Join(" ", l.GetRange(i, Math.Min(8, l.Count - i)).Select(p => p.t)); var m = Regex.Match(tx, @"^subt[ií]tulos? (realizados? )?(por|creados) .*?amara\.org\S*", RegexOptions.IgnoreCase);
                if (m.Success) l.RemoveRange(i, m.Value.Split(' ').Length);
            }
            // la misma palabra muchas veces seguidas: se ha atascado
            for (int i = l.Count - 1; i >= 4; i--) if (Enumerable.Range(1, 4).All(k => l[i - k].t == l[i].t)) l.RemoveAt(i);
            bool Suena(int f) => f >= 0 && f < niv.Length && niv[f] > u;
            var r = new List<(double s, double e, string t)>();
            // varias palabras con el mismo instante: se reparten hasta que acaba la siguiente, según lo largas que son
            for (int i = 0; i < l.Count;)
            {
                int j = i; while (j < l.Count - 1 && l[j].e - l[j].s < 0.02 && l[j + 1].s - l[i].s < 0.02) j++;
                double s = l[i].s, e = Math.Max(l[j].e, s);
                int f0 = (int)(s * 50), f = f0; while (f < f0 + 90 && f < niv.Length && !Suena(f)) f++;   // empieza cuando de verdad suena algo
                if (Suena(f)) { if (f > f0) { s = f / 50.0; while (j < l.Count - 1 && l[j + 1].s < s - 0.001) { j++; e = Math.Max(e, l[j].e); } if (e < s + 0.08 * (j - i + 1)) e = s + 0.08 * (j - i + 1); } }
                else if (!Enumerable.Range(f0 - 15, 15).Any(Suena)) { i = j + 1; continue; }              // ahí no suena nada: se lo ha inventado
                if (j < l.Count - 1 && l[j + 1].s > s) e = Math.Min(e, Math.Max(s + 0.05, l[j + 1].s));
                int z = (int)(e * 50); while (z > (int)(s * 50) + 5 && !Suena(z)) z--; e = Math.Max(s + 0.05, Math.Min(e, z / 50.0 + 0.08));
                if (r.Count > 0 && s < r[r.Count - 1].e) { s = r[r.Count - 1].e; e = Math.Max(e, s + 0.05 * (j - i + 1)); }   // nunca antes que la palabra anterior: si no, salen desordenadas
                double letras = l.GetRange(i, j - i + 1).Sum(p => p.t.Length + 1.0), t0 = s;
                for (int k = i; k <= j; k++) { double d = (e - s) * (l[k].t.Length + 1) / letras; r.Add((t0, t0 + d, l[k].t)); t0 += d; }
                i = j + 1;
            }
            return r.Select(p => new object[] { Math.Round(desde + p.s, 3), Math.Round(desde + p.e, 3), p.t }).ToList();
        }
    }
}
