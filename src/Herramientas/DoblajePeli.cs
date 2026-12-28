// =====================================================================
//  ESTUDIO DE DOBLAJE, cuarta parte: doblar un vídeo (28/12/2026).
//  Escuchar: ATexto.Oir da las palabras con su segundo, Frases_ las parte en frases (Frase.T0 y T1), se traducen y de cada una se saca un fotograma, que hace de viñeta. Quién habla se dice en la pantalla «quien».
//  Montar: Pista escribe un .wav con cada frase en su sitio (si no cabe se acelera, como mucho MAXRAPIDO; si aún no cabe, empuja a la siguiente) y ffmpeg lo junta con el sonido del vídeo.
//  Las voces de antes: «quitar» = la IA de separar (kit «voz»), y lo que queda se guarda en el proyecto (fondo.mp3); «bajar» = se oyen flojas por debajo.
//  La imagen no se toca (se copia tal cual) salvo que se pidan subtítulos dentro.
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
    public static partial class Doblaje
    {
        const double MAXRAPIDO = 1.35; const int MAXMIN = 30, MAXFRASES = 1200; static bool deVideo; static CancellationTokenSource corta; static bool Peli => o != null && o.Video != ""; static string N3(double x) => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        /// para las pruebas: palabras [empieza, acaba, texto] en vez de escuchar
        public static Func<string, List<object[]>> PruebaOir;

        // ---------- escuchar ----------
        /// palabras → frases: corta al acabar una frase, en las pausas y cuando se hace larga (mejor en una coma)
        public static List<Frase> Frases_(List<object[]> pal)
        {
            pal = SinRuidos(pal); var r = new List<Frase>(); var b = new StringBuilder(); double ini = 0, fin = 0; void Echa() { var t = b.ToString().Trim(); b.Clear(); if (t.Any(char.IsLetterOrDigit)) r.Add(new Frase { Id = Nuevo(), Quien = SIN, Orig = t, T0 = ini, T1 = Math.Max(fin, ini + .3) }); }
            foreach (var p in pal) { double s = Convert.ToDouble(p[0]), e = Convert.ToDouble(p[1]); var t = (string)p[2]; if (b.Length > 0) { char u = b[b.Length - 1]; bool punto = ".?!…".IndexOf(u) >= 0 && !Regex.IsMatch(b.ToString(), @"\b(Mr|Mrs|Ms|Dr|Sr|Sra|St)\.$"); /* a media frase los actores hacen pausas: se espera más, que si no se traduce a trozos */ if (s - fin > (".?!…".IndexOf(u) >= 0 ? .7 : u == ',' ? 1.6 : 2.6) || punto && (s - fin > .12 || b.Length > 25) || s - ini > 5 && u == ',' || s - ini > 9) Echa(); } if (b.Length == 0) ini = s; else if (!Regex.IsMatch(t, @"^[,.;:!?…%)»'’]")) b.Append(' '); b.Append(t); fin = e; } if (b.Length > 0) Echa(); r.RemoveAll(Inventada); return r;
        }
        /// lo que la IA apunta y nadie dice: *golpe*, [música], (risas), ♪
        static List<object[]> SinRuidos(List<object[]> pal)
        {
            var todo = new StringBuilder(); var de = new List<int>(); for (int i = 0; i < pal.Count; i++) { var t = (string)pal[i][2] + " "; todo.Append(t); for (int k = 0; k < t.Length; k++) de.Add(i); } var s = todo.ToString(); var fuera = new bool[s.Length]; foreach (Match m in Regex.Matches(s, @"\*[^*]{1,60}\*|\[[^\]]{1,60}\]|\([^)]{1,60}\)|[♪♫*]")) for (int k = m.Index; k < m.Index + m.Length; k++) fuera[k] = true; if (!fuera.Contains(true)) return pal;
            var q = pal.Select(_ => new StringBuilder()).ToArray(); for (int k = 0; k < s.Length; k++) if (!fuera[k]) q[de[k]].Append(s[k]); return pal.Select((p, i) => new object[] { p[0], p[1], q[i].ToString().Trim() }).Where(p => (string)p[2] != "").ToList();
        }
        /// en los trozos sin nadie hablando a veces se inventa algo corto que dura mucho: «Thank you», «Music»
        static bool Inventada(Frase f) { double d = f.T1 - f.T0; return d > 3.5 && f.Orig.Length / d < 2 || Regex.IsMatch(f.Orig, @"^(music|música|applause|aplausos|laughter|risas)\W*$", RegexOptions.IgnoreCase); }
        /// «What?» → «¿Qué? ¿Qué?»: el traductor repite las frases de una palabra
        static string SinEco(string t, string orig) { t = Regex.Replace(t, @"^\s*[-–]\s+", ""); var m = Regex.Match(t, @"^(.{2,30}?[.!?…])\s+\1$", RegexOptions.IgnoreCase); return m.Success && !Regex.IsMatch(orig, @"\b(\w+)\b.*\b\1\b", RegexOptions.IgnoreCase) ? m.Groups[1].Value : t; }
        static async Task<double> DuraDe(string r) { var m = Regex.Match(await Ffmpeg(new[] { "-hide_banner", "-i", r }, true), @"Duration: (\d+):(\d+):(\d+\.\d+)"); return m.Success ? int.Parse(m.Groups[1].Value) * 3600 + int.Parse(m.Groups[2].Value) * 60 + double.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture) : 0; }
        /// corre ffmpeg y devuelve lo que dice. va = segundos hechos
        static async Task<string> Ffmpeg(IEnumerable<string> args, bool da_igual = false, Action<double> va = null, string carpeta = null)
        {
            var ct = corta?.Token ?? CancellationToken.None; using (var p = new Process { StartInfo = new ProcessStartInfo(Motor.Ff, Util.Args((va != null ? new[] { "-nostats", "-progress", "pipe:1" } : new string[0]).Concat(args).ToList())) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = carpeta ?? Path.GetTempPath() } })
            {
                p.OutputDataReceived += (s, e) => { var m = Regex.Match(e.Data ?? "", @"^out_time_us=(\d+)"); if (m.Success) va?.Invoke(double.Parse(m.Groups[1].Value) / 1e6); }; ct.ThrowIfCancellationRequested(); p.Start(); p.BeginOutputReadLine(); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } using (ct.Register(() => { try { p.Kill(); } catch { } })) { var er = p.StandardError.ReadToEndAsync(); await Task.Run(() => p.WaitForExit()); var t = await er; ct.ThrowIfCancellationRequested(); if (p.ExitCode != 0 && !da_igual) throw new Exception("ffmpeg " + p.ExitCode + ": " + t.Trim().Split('\n').Last()); return t; }
            }
        }
        static void Hace(string t, double v) { haciendo = t; pct = v; if (V.F != null && !V.F.IsDisposed) { barra?.Invalidate(); V.F.Invalidate(); } }
        static async Task Escucha(string ruta)
        {
            if (haciendo != "" || o == null) return; if (!Puede) { V.Di("Antes hay que bajar el traductor de " + Idi.Nombre.ToLower() + ".", true); return; } var ob = o; parar = false; var cts = corta = new CancellationTokenSource(); bool bien = false; int f0 = ob.Fotos.Count; string tmp = Path.Combine(Path.GetTempPath(), "exe-dob-" + Nuevo()); try
            {
                Hace("Abriendo el vídeo…", 0); V.Construir(); double du = await DuraDe(ruta); if (du <= 0) { V.Di("No puedo abrir ese vídeo.", true); return; } if (du > MAXMIN * 60) { V.Di("Es muy largo: como mucho, " + MAXMIN + " minutos. Puedes cortarlo antes en el editor.", true); return; }
                // si ya está la IA de separar, se escucha solo la voz: con música debajo no se sabe bien cuándo empieza y acaba cada frase
                string oye = ruta, voz = null; if (PruebaOir == null && Taller.KitListo("voz")) try { Directory.CreateDirectory(tmp); var vo = Path.Combine(tmp, "voces.wav"); await SinVoces(tmp, ruta, 0, 1, vo); oye = voz = vo; } catch (Exception ex) when (!(ex is OperationCanceledException)) { App.Log("doblaje: separar", ex); }
                var pal = PruebaOir != null ? PruebaOir(ruta) : await ATexto.Oir(oye, idioma, (t, v) => Hace(t, v), cts.Token); var fr = Frases_(pal); int sobran = Math.Max(0, fr.Count - MAXFRASES); if (sobran > 0) fr.RemoveRange(MAXFRASES, sobran); if (fr.Count == 0) { V.Di("No he oído a nadie hablar en ese vídeo.", true); return; } if (voz != null) try { await Mide(voz, tmp, fr); } catch (Exception ex) when (!(ex is OperationCanceledException)) { App.Log("doblaje: tono", ex); } foreach (var f in fr) f.Orig = Normal(f.Orig, idioma == "en");
                if (idioma != "es") for (int i = 0; i < fr.Count; i += 20) { cts.Token.ThrowIfCancellationRequested(); Hace("Pasándolo al español…", i / (double)fr.Count); var x = fr.Skip(i).Take(20).ToList(); var t = await TraductorMotor.Traducir(idioma, x.Select(f => f.Orig).ToArray()); for (int k = 0; k < x.Count; k++) x[k].Texto = SinEco(Normal(t[k], false), x[k].Orig); } else foreach (var f in fr) { f.Texto = f.Orig; f.Orig = ""; } fr.RemoveAll(f => string.IsNullOrWhiteSpace(f.Texto));
                Directory.CreateDirectory(Dir(ob)); for (int i = 0; i < fr.Count; i++) { Hace("Sacando una foto de cada frase…", i / (double)fr.Count); var n = "p-" + Nuevo() + ".jpg"; var d = Path.Combine(Dir(ob), n); await Ffmpeg(new[] { "-v", "error", "-y", "-ss", N3(Math.Min(du - .1, (fr[i].T0 + fr[i].T1) / 2)), "-i", ruta, "-frames:v", "1", "-vf", "scale='min(1280,iw)':-2", "-q:v", "4", d }, true); if (File.Exists(d)) { ob.Fotos.Add(n); fr[i].Foto = n; fr[i].R = new double[] { 0, 0, 1, 1 }; } }
                ob.Video = ruta; ob.L = fr; ob.Va = 0; if (Regex.IsMatch(ob.Nombre, @"^Doblaje \d+$")) ob.Nombre = Path.GetFileNameWithoutExtension(ruta); Escribir(); pag = "quien"; bien = true; V.Di("He encontrado " + fr.Count + (fr.Count == 1 ? " frase." : " frases.") + (sobran > 0 ? " Al final quedan " + sobran + " sin poner: son demasiadas." : ""));
            }
            catch (OperationCanceledException) { V.Di("Parado."); } catch (ATexto.Aviso a) { V.Di(a.Message, true); }
            finally { haciendo = ""; corta = null; try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { } if (!bien) { foreach (var n in ob.Fotos.Skip(f0).ToList()) try { File.Delete(Path.Combine(Dir(ob), n)); } catch { } ob.Fotos.RemoveRange(f0, ob.Fotos.Count - f0); } V.Construir(); }
        }
        /// lo que se dice en el vídeo de verdad en esa frase
        static async Task Original(Frase f) { PararTodo(); var tmp = Path.Combine(Path.GetTempPath(), "exe-dob-" + Nuevo() + ".raw"); try { await Ffmpeg(new[] { "-v", "error", "-y", "-ss", N3(Math.Max(0, f.T0 - .1)), "-t", N3(f.T1 - f.T0 + .35), "-i", o.Video, "-vn", "-ac", "2", "-ar", "48000", "-f", "s16le", tmp }); var b = File.ReadAllBytes(tmp); var s = new short[b.Length / 2]; Buffer.BlockCopy(b, 0, s, 0, s.Length * 2); Sonadas++; Botonera.Voz(s, false); Botonera.Voz(null, false); sonando = true; Late(); V.Construir(); } finally { try { File.Delete(tmp); } catch { } } }

        // ---------- montar ----------
        /// cada frase en su segundo. Devuelve dónde ha quedado cada una
        static async Task<List<(Frase f, double a, double b)>> Pista(string wav, double dur, string tmp)
        {
            var ts = new List<(Frase, double, double)>(); var l = o.L.Where(Hecha).OrderBy(f => f.T0).ToList(); long total = (long)(dur * HZ), va = 0; using (var fs = new BufferedStream(File.Create(wav), 1 << 16)) using (var w = new BinaryWriter(fs))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)(36 + total * 4)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(HZ); w.Write(HZ * 4); w.Write((short)4); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write((uint)(total * 4)); var nada = new byte[HZ * 4]; void Calla(long n) { while (n > 0) { int k = (int)Math.Min(n, HZ); w.Write(nada, 0, k * 4); n -= k; va += k; } }
                for (int i = 0; i < l.Count; i++)
                {
                    corta?.Token.ThrowIfCancellationRequested(); Hace("Poniendo cada frase en su sitio…  " + (i + 1) + " de " + l.Count, i / (double)l.Count * .3); var f = l[i]; var s = await Sonido(f); if (s == null || s.Length == 0) continue; long ini = Math.Max((long)(f.T0 * HZ), va + (va > 0 ? HZ / 20 : 0)); double hasta = i + 1 < l.Count ? l[i + 1].T0 : dur, sitio = Math.Max(.4, hasta - ini / (double)HZ - .05), mio = s.Length / 2.0 / HZ;
                    if (mio > sitio) { double x = Math.Min(MAXRAPIDO, mio / sitio); if (x > 1.02) s = await Rapido(s, x, tmp); } if (ini + s.Length / 2 > total) { long cabe = Math.Max(0, total - ini) * 2; if (cabe < s.Length) Array.Resize(ref s, (int)cabe); } if (s.Length == 0) break; Calla(ini - va); var b = new byte[s.Length * 2]; Buffer.BlockCopy(s, 0, b, 0, b.Length); w.Write(b); va += s.Length / 2; ts.Add((f, ini / (double)HZ, va / (double)HZ));
                }
                Calla(total - va);
            }
            return ts;
        }
        static async Task<short[]> Rapido(short[] s, double x, string tmp) { string a = Path.Combine(tmp, "r.wav"), b = Path.Combine(tmp, "r.raw"); Exe.Ultimo.Wav(a, s); await Ffmpeg(new[] { "-v", "error", "-y", "-i", a, "-af", "atempo=" + N3(x), "-ac", "2", "-ar", "48000", "-f", "s16le", b }); var q = File.ReadAllBytes(b); var r = new short[q.Length / 2]; Buffer.BlockCopy(q, 0, r, 0, r.Length * 2); return r; }
        /// el sonido del vídeo sin nadie hablando. Se guarda: la segunda vez es al momento
        static async Task<string> SinVoces(string tmp, string video, double d0, double d1, string voces = null)
        {
            var sale = Path.Combine(Dir(o), "fondo.mp3"); if (File.Exists(sale) && voces == null) return sale; Directory.CreateDirectory(Dir(o)); var ct = corta.Token; if (!Taller.KitListo("voz")) { if (Taller.InstalandoKit == null) Taller.InstalarKit("voz", false); await Task.Delay(500, ct); while (Taller.InstalandoKit != null) { Hace("Preparando la IA (solo la primera vez)…", Taller.AvanceKit); await Task.Delay(300, ct); } if (!Taller.KitListo("voz")) throw new Web.Error(0, "no he podido preparar la IA. " + Taller.UltimoErrorKit); }
            Hace("Separando las voces de la música…", d0); string py = Path.Combine(tmp, "quitar.py"), v = Path.Combine(tmp, "v.wav"), m = Path.Combine(tmp, "m.wav"); File.WriteAllText(py, EdiIa.Guion, new UTF8Encoding(false)); var (cod, dijo) = await Piezas.Correr(EdiIa.Python, new[] { "-I", "-B", py, "voz", Path.Combine(EdiIa.Dir, "modelos", EdiIa.Modelo), Motor.Ff, video, v, m }, tmp, l => { if (l.StartsWith("C00LPCT|")) Hace("Separando las voces de la música…", d0 + Util.Num(l.Substring(8)) * (d1 - d0)); }, ct); if (cod != 0) throw new Exception(cod + ": " + dijo); if (voces != null) File.Move(v, voces); else File.Delete(v);
            await Ffmpeg(new[] { "-v", "error", "-y", "-i", m, "-c:a", "libmp3lame", "-b:a", "256k", sale + ".parte.mp3" }); if (File.Exists(sale)) File.Delete(sale); File.Move(sale + ".parte.mp3", sale); return sale;
        }
        public static async Task HacerPeli()
        {
            if (haciendo != "" || o == null) return; PararTodo(); if (!File.Exists(o.Video)) { V.Di("Ya no encuentro el vídeo: " + Path.GetFileName(o.Video), true); return; } if (!o.L.Any(Hecha)) { V.Di("Graba antes alguna frase.", true); return; } var cts = corta = new CancellationTokenSource(); parar = false; var ob = o; string tmp = Path.Combine(Path.GetTempPath(), "exe-dob-" + Nuevo()); try
            {
                Hace("Empezando…", 0); V.Construir(); Directory.CreateDirectory(tmp); double dur = await DuraDe(o.Video); string wav = Path.Combine(tmp, "yo.wav"), sal = Path.Combine(tmp, "sale.mp4"); var ts = await Pista(wav, dur, tmp); var fondo = ob.Quita ? await SinVoces(tmp, ob.Video, .3, .7) : null;
                var a = new List<string> { "-v", "error", "-y", "-i", ob.Video, "-i", wav }; if (fondo != null) a.AddRange(new[] { "-i", fondo }); bool suena = Regex.IsMatch(await Ffmpeg(new[] { "-hide_banner", "-i", ob.Video }, true), @"Stream #0:\d+.*: Audio"); string ff_ = !suena ? "[1:a]anull[a]" : fondo != null ? "[2:a]aresample=48000,aformat=channel_layouts=stereo[m];[1:a]asplit[v][k];[m][k]sidechaincompress=threshold=0.05:ratio=2:attack=20:release=300[d];[d][v]amix=2:normalize=0:duration=longest,alimiter=limit=0.84:level=disabled[a]" : "[0:a:0]aresample=48000,aformat=channel_layouts=stereo[m];[1:a]asplit[v][k];[m][k]sidechaincompress=threshold=0.004:ratio=12:attack=60:release=350[d];[d][v]amix=2:normalize=0:duration=longest,alimiter=limit=0.84:level=disabled[a]";
                bool sub = ob.Subs; string co = await Ffmpeg(new[] { "-hide_banner", "-i", ob.Video }, true); bool copia = !sub && Regex.IsMatch(co, @": Video: (h264|hevc|av1)"); if (sub) { string Ho(double t) => TimeSpan.FromSeconds(t).ToString(@"hh\:mm\:ss\,fff"); File.WriteAllText(Path.Combine(tmp, "s.srt"), string.Concat(ts.Select((x, i) => (i + 1) + "\r\n" + Ho(x.a) + " --> " + Ho(Math.Max(x.b, x.a + .8)) + "\r\n" + x.f.Texto + "\r\n\r\n")), new UTF8Encoding(false)); ff_ += ";[0:v:0]subtitles=s.srt:force_style='FontName=Segoe UI Semibold,FontSize=17,Outline=2,Shadow=0,MarginV=22',format=yuv420p[vi]"; }
                a.AddRange(new[] { "-filter_complex", ff_, "-map", sub ? "[vi]" : "0:v:0", "-map", "[a]" }); a.AddRange(copia ? new[] { "-c:v", "copy" } : new[] { "-c:v", "libx264", "-preset", "veryfast", "-crf", "19", "-pix_fmt", "yuv420p" }); a.AddRange(new[] { "-c:a", "aac", "-b:a", "192k", "-t", N3(dur), "-movflags", "+faststart", sal }); await Ffmpeg(a, false, s => Hace("Montando el vídeo…", .7 + .3 * Math.Min(1, s / dur)), tmp);
                string raiz = Path.Combine(Lab.Prueba ? Path.GetTempPath() : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Doblajes"), nb = Movil.Limpio(ob.Nombre); Directory.CreateDirectory(raiz); var fin = Path.Combine(raiz, nb + ".mp4"); for (int i = 2; File.Exists(fin); i++) fin = Path.Combine(raiz, nb + " (" + i + ").mp4"); Hace("Guardando…", 1); await Task.Run(() => File.Move(sal, fin)); UltimoVideo = fin; V.Di("¡Hecho! Está en Vídeos, carpeta «Doblajes»."); Vista.Abrir(fin);
            }
            catch (OperationCanceledException) { V.Di("Parado."); }
            finally { haciendo = ""; corta = null; try { Directory.Delete(tmp, true); } catch { } V.Construir(); }
        }

        // ---------- pantallas ----------
        static void LeerVideo_()
        {
            int w = V.Ancho - 24, y = 4; V.B("‹ VOLVER", 4, y, 100, 28, () => A(o.L.Count == 0 && o.Guion.Trim() == "" ? "" : "guion"), 8.5, false, haciendo != ""); V.T("DOBLAR UN VÍDEO", 118, y + 3, w - 120, 24, 13, Vista.Acento, true); y += 46; if (haciendo != "") { Barra_(y, w); return; }
            y = V.Parrafo("Escucho el vídeo, lo parto en frases y las paso al español. Tú dices quién habla y grabas, o pones una voz que lea. Al final sale el mismo vídeo, doblado.", 6, y, w, 11, Vista.Blanco) + 12;
            if (!Subs.Lista) { y = V.Parrafo("Falta la IA que escucha. Es la misma de los subtítulos y se baja una sola vez.", 6, y, w, 10, Vista.Gris) + 4; if (Subs.Instalando) { V.T(Subs.Detalle, 6, y + 6, w - 130, 22, 10, Color.White); V.B("PARAR", w - 106, y, 110, 30, Subs.Cancelar); Dictar.Otra(V); } else V.B("PREPARARLO (" + Subs.Mb(Subs.Modelos[0]) + " MB)", 4, y, 240, 34, () => { V.Hacer(async () => { if (!await Subs.Instalar("buena")) V.Di("No he podido: " + Subs.UltimoError, true); V.Construir(); }); V.Construir(); }, 10, true); return; }
            V.T("¿EN QUÉ IDIOMA HABLAN?", 6, y, 300, 20, 10, Color.White, true); y += 24; int c = 0, bw = (w - 18) / 4; foreach (var (id, n) in new[] { ("en", "INGLÉS"), ("es", "YA EN ESPAÑOL") }.Concat(TraductorMotor.Idiomas.Where(i => i.Id != "en").Select(i => (i.Id, i.Nombre.ToUpper())))) { var i = id; V.B(n, 4 + c % 4 * (bw + 6), y + c / 4 * 36, bw, 30, () => { idioma = i; V.Construir(); }, 9, idioma == id); c++; } y += (c + 3) / 4 * 36 + 14; if (!Puede) { PedirTraductor(y, w); return; }
            V.B("ELEGIR EL VÍDEO", 4, y, 260, 46, () => { using (var d = new OpenFileDialog { Title = "El vídeo que quieres doblar", Filter = "Vídeos|" + string.Join(";", VentanaPanel.ExtVideo.Select(e => "*" + e)) }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Escucha(d.FileName)); }, 12, true); V.T("o suéltalo aquí. Hasta " + MAXMIN + " minutos", 278, y + 13, w - 280, 20, 10.5, Vista.Gris); y += 66; V.Parrafo("El vídeo original no se toca. Si no es tuyo, pide permiso antes de publicar tu doblaje, y di de quién es.", 6, y, w, 9.5, Vista.Gris);
        }
        static void Barra_(int y, int w) { barra = V.Pinta(4, y, w - 140, 40, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 140, 40); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)((w - 140) * Math.Max(0, Math.Min(1, pct))), 40); using (var f = G.FntP("Arial", 11, FontStyle.Bold)) g.DrawString(haciendo, f, Brushes.White, 10, 11); }); V.B("PARAR", w - 126, y, 130, 40, () => { parar = true; corta?.Cancel(); }, 10); }
        static void PedirTraductor(int y, int w) { if (TraductorMotor.Instalando != "") { V.T(TraductorMotor.Detalle, 6, y + 5, w - 130, 22, 10, Color.White); V.B("PARAR", w - 106, y, 110, 28, TraductorMotor.Cancelar); Dictar.Otra(V); } else { var id = idioma; V.B("BAJAR EL TRADUCTOR (" + TraductorMotor.Mb(id) + " MB)", 4, y, 280, 34, () => { V.Hacer(async () => { if (!await TraductorMotor.Instalar(id)) V.Di("No he podido: " + TraductorMotor.UltimoError, true); V.Construir(); }); V.Construir(); }, 9.5, true); V.T("Una sola vez. Luego va sin internet.", 296, y + 8, w - 298, 20, 9.5, Vista.Gris); } }
        static void Peli_()
        {
            int w = V.Ancho - 24, y = 4; V.B("‹ VOLVER", 4, y, 100, 28, () => A("graba"), 8.5, false, haciendo != ""); int fa = o.L.Count(x => !Hecha(x)); V.T(fa == 0 ? "¡Están todas!" : fa == 1 ? "Falta una frase por grabar: ahí no hablará nadie." : "Faltan " + fa + " frases por grabar: ahí no hablará nadie.", 118, y + 5, w - 120, 20, 9.5, fa == 0 ? Vista.Verde : Vista.Ambar); y += 42;
            V.T("LAS VOCES DE ANTES", 6, y + 5, 160, 20, 10, Color.White, true); V.Fila(new[] { ("si", "QUITARLAS"), ("no", "DEJARLAS FLOJAS") }, o.Quita ? "si" : "no", 172, y, 140, q => { o.Quita = q == "si"; Guarda(); }); V.Si("Subtítulos", o.Subs, w - 156, y - 1, 156, q => { o.Subs = q; Guarda(); V.Construir(); }); y += 34; bool hay = Taller.KitListo("voz"); y = V.Parrafo(o.Quita ? "Una IA quita a quien habla y deja la música y los ruidos." + (hay ? " Tarda un rato la primera vez." : " Hay que bajarla una vez: " + Taller.KitMb("voz") + " MB.") : "Se oyen un poco por debajo de la tuya, como en los documentales.", 6, y, w, 9.5, Vista.Gris) + 8;
            int al = V.H - 92 - y - 54; var im = Mini(o.Va, w * 2, al * 2); V.Pinta(4, y, w, al, g => { if (im == null) return; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; float k = Math.Min(w / (float)im.Width, al / (float)im.Height), iw = im.Width * k, ih = im.Height * k; var r = new RectangleF((w - iw) / 2, (al - ih) / 2, iw, ih); g.DrawImage(im, r); if (!o.Subs) return; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (var fa_ = new FontFamily("Segoe UI")) using (var p = new System.Drawing.Drawing2D.GraphicsPath()) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far }) { p.AddString(o.L[o.Va].Texto, fa_, (int)FontStyle.Bold, ih * .058f, new RectangleF(r.X + iw * .06f, r.Y, iw * .88f, ih * .93f), sf); using (var pe = new Pen(Color.Black, ih * .011f) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) g.DrawPath(pe, p); g.FillPath(Brushes.White, p); } }); y += al + 8;
            if (haciendo != "") Barra_(y, w); else { V.B("HACER EL VÍDEO", 4, y, 220, 38, () => V.Hacer(HacerPeli), 12, true, fa == o.L.Count); V.B("‹", 240, y, 38, 38, () => Salta(-1), 12, false, o.Va == 0); V.B("›", 284, y, 38, 38, () => Salta(1), 12, false, o.Va == o.L.Count - 1); if (UltimoVideo != "" && File.Exists(UltimoVideo)) V.B("VER EL ÚLTIMO", w - 156, y, 160, 38, () => Vista.Abrir(UltimoVideo), 9.5); }
        }
    }
}
