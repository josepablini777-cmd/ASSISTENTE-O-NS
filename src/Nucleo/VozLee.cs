// LAS VOCES QUE LEEN (28/12/2026; las usan Herramientas\Decir.cs y el editor). Texto → sonido a 48 kHz estéreo, frase a frase para que la primera salga enseguida.
//   De Windows: las que ya trae el PC (SAPI y las «OneCore»: Helena, Laura, Pablo…). Sin bajar nada.
//   Naturales: Kokoro 82M (hexgrad, Apache 2.0; ONNX de onnx-community), 114 MB con huella fija. Usa el Python de la IA del Taller (extensión «voz»), SIEMPRE CON EL PROCESADOR: unas 7-8 veces más rápido que la voz.
//     El programa de la IA se queda abierto 3 minutos por si hay más; luego se cierra y suelta la memoria. No usar model_q8f16: onnxruntime 1.24 se cae al abrirlo.
//   Lo que se dice pasa antes por Fonemas.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static class VozLee
    {
        public class Lector { public string Id, Nombre; public bool Natural, Hombre, Ingles; }
        // ---------- las de Windows ----------
        static readonly string[] sitios = { @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices", @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices" }; static List<Lector> deWin;
        public static List<Lector> DeWindows
        {
            get
            {
                if (deWin != null) return deWin; var l = new List<Lector>(); foreach (var s in sitios) try
                    {
                        dynamic c = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory")); c.SetId(s, false); foreach (dynamic t in c.EnumerateTokens()) try { string id = t.Id, n = t.GetDescription(0), len = t.GetAttribute("Language"), ge = ""; try { ge = t.GetAttribute("Gender"); } catch { } int lc = Convert.ToInt32(len.Split(';')[0], 16) & 0x3FF; if (lc != 0x0A && lc != 0x09) continue; n = Regex.Replace(Regex.Replace(n, "^Microsoft ", ""), @"( Desktop| Mobile)?( - .*)?$", ""); if (l.Any(x => x.Nombre == n)) continue; l.Add(new Lector { Id = id, Nombre = n, Hombre = ge == "Male", Ingles = lc == 0x09 }); } catch (Exception) { }
                    }
                    catch (Exception ex) { App.Log("voces de Windows", ex); }
                return deWin = l.OrderBy(x => x.Ingles).ToList();
            }
        }
        static short[] ConWindows(string id, string texto, double vel)
        {
            dynamic v = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice")), m = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpMemoryStream")), t = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpObjectToken")); t.SetId(id, "", false); m.Format.Type = 38; v.AllowAudioOutputFormatChangesOnNextSet = false; v.AudioOutputStream = m; v.Voice = t; v.Rate = (int)Math.Round(Math.Log(vel) / Math.Log(3) * 10); v.Speak(texto, 16); var b = (byte[])m.GetData(); var s = new short[b.Length / 2 * 2]; for (int i = 0; i < b.Length / 2; i++) s[i * 2] = s[i * 2 + 1] = BitConverter.ToInt16(b, i * 2); return Recorta(s);
        }

        // ---------- las naturales ----------
        const string BASE = "https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX/resolve/1939ad2a8e416c0acfeecc08a694d14ef25f2231/"; public const int MB = 114;
        static readonly (string archivo, string url, string sha)[] piezas = { ("kokoro.onnx", "onnx/model_uint8f16.onnx", "883333e03c597584b532eebea0f8310f25f0c9ade58fe864792c12d969944a9a"), ("ef_dora.bin", "voices/ef_dora.bin", "f66ec66bd295acb18372e37008533a9a3228483ccd294e7538d5d9294ac9a532"), ("em_alex.bin", "voices/em_alex.bin", "27809e9eafdcbcfff90a3016c697568676531de2a2c39cee29c96c7bd6b83e95"), ("em_santa.bin", "voices/em_santa.bin", "ad43b774e1ca24d05c6161297d8aeb770ac3d29bb95daf516727af5f7d543683") };
        public static readonly Lector[] Naturales = { new Lector { Id = "ef_dora", Nombre = "Dora", Natural = true }, new Lector { Id = "em_alex", Nombre = "Álex", Natural = true, Hombre = true }, new Lector { Id = "em_santa", Nombre = "Nicolás", Natural = true, Hombre = true } };
        static string Dir => Environment.GetEnvironmentVariable("EXE_DEC_MODELOS") is string d && d != "" ? d : Lab.Ruta("voces"); public static bool HayNaturales => Taller.KitListo("voz") && piezas.All(p => File.Exists(Path.Combine(Dir, p.archivo)));
        public static string Fase = ""; public static double Va; static CancellationTokenSource corta; public static bool Bajando => corta != null; public static void Parar() => corta?.Cancel();
        /// baja lo que falte. vez = se llama cada vez que cambia lo que se enseña
        public static async Task Preparar(Action cambia)
        {
            if (Bajando) return; corta = new CancellationTokenSource(); var ct = corta.Token; try
            {
                if (!Taller.KitListo("voz")) { Fase = "Preparando la IA (solo la primera vez)"; Va = 0; cambia(); if (Taller.InstalandoKit == null) Taller.InstalarKit("voz", false); await Task.Delay(500, ct); while (Taller.InstalandoKit != null) { Va = Taller.AvanceKit; await Task.Delay(300, ct); } if (!Taller.KitListo("voz")) throw new Web.Error(0, "no se ha podido preparar la IA: " + (Taller.UltimoErrorKit == "" ? "prueba otra vez." : Taller.UltimoErrorKit)); }
                Fase = "Bajando las voces (" + MB + " MB)"; Va = 0; cambia(); foreach (var p in piezas) { var f = Path.Combine(Dir, p.archivo); if (!File.Exists(f)) await Piezas.Bajar(BASE + p.url, p.sha, f, q => { if (p.archivo.EndsWith(".onnx")) Va = q; }, ct); }
            }
            finally { corta = null; Fase = ""; cambia(); }
        }
        static Process ia; static readonly SemaphoreSlim turno = new SemaphoreSlim(1); static int usada; static Timer cierra; static string diceMal = "";
        static void Abrir()
        {
            if (ia != null && !ia.HasExited) return; ia?.Dispose(); var py = Path.Combine(Dir, "decir.py"); Directory.CreateDirectory(Dir); if (!File.Exists(py) || File.ReadAllText(py) != Guion) File.WriteAllText(py, Guion, new UTF8Encoding(false)); diceMal = "";
            var i = new ProcessStartInfo(Taller.IaPython(), Util.Args(new[] { "-I", "-B", py, Dir })) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetTempPath() }; ia = Process.Start(i); ia.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) diceMal = e.Data; }; ia.BeginErrorReadLine(); cierra ??= new Timer(_ => { if (ia != null && unchecked(App.Ahora - usada) > 180000 && turno.Wait(0)) try { Cerrar(); } finally { turno.Release(); } }, null, 20000, 20000);
        }
        /// abre la IA para que la primera frase no espere
        public static void Calienta() { if (HayNaturales) Task.Run(() => { turno.Wait(); try { usada = App.Ahora; Abrir(); } catch (Exception ex) { App.Log("voces: abrir", ex); } finally { turno.Release(); } }); }
        public static int Pid { get { try { return ia != null && !ia.HasExited ? ia.Id : 0; } catch { return 0; } } }
        /// quita lo bajado (la IA «voz» se queda: la usan otras cosas y se borra en Descargas)
        public static void Borrar() { turno.Wait(); try { Cerrar(); foreach (var p in piezas) { var f = Path.Combine(Dir, p.archivo); for (int i = 0; File.Exists(f); i++) try { File.Delete(f); } catch (IOException) when (i < 10) { Thread.Sleep(100); } } } finally { turno.Release(); } }
        public static void Cerrar() { var p = ia; ia = null; if (p == null) return; try { if (!p.HasExited) p.Kill(); } catch { } p.Dispose(); }
        static short[] ConIA(string voz, string fon, double vel)
        {
            turno.Wait(); try
            {
                usada = App.Ahora; for (int vez = 0; ; vez++) try
                    {
                        Abrir(); var l = Encoding.UTF8.GetBytes(voz + "\t" + vel.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "\t" + string.Join(" ", fon.Select(c => (int)c)) + "\n"); var e = ia.StandardInput.BaseStream; e.Write(l, 0, l.Length); e.Flush(); var s = ia.StandardOutput.BaseStream; var ca = Lee(s, 8); if (BitConverter.ToInt32(ca, 0) != 0x4C303043) throw new IOException("respuesta rara"); int n = BitConverter.ToInt32(ca, 4); if (n < 0 || n > 24000 * 120) throw new IOException("respuesta rara"); var b = Lee(s, n * 2); usada = App.Ahora; return Doble(b);
                    }
                    catch (Exception ex) { var mal = diceMal; Cerrar(); if (vez > 0) { App.Log("voces: " + mal, ex); throw new Web.Error(0, "la IA de las voces se ha parado."); } }
            }
            finally { turno.Release(); }
        }
        static byte[] Lee(Stream s, int n) { var b = new byte[n]; int k = 0; while (k < n) { int q = s.Read(b, k, n - k); if (q <= 0) throw new IOException("se ha cerrado"); k += q; } return b; }
        /// de 24 kHz mono a 48 kHz estéreo, con un filtro para que no silbe
        static readonly float[] filtro = Enumerable.Range(0, 16).Select(i => { double x = i + 0.5; return (float)(Math.Sin(Math.PI * x) / (Math.PI * x) * (0.5 + 0.5 * Math.Cos(Math.PI * x / 16.5))); }).ToArray();
        static short[] Doble(byte[] b) { int n = b.Length / 2; var x = new float[n + 32]; for (int i = 0; i < n; i++) x[i + 16] = BitConverter.ToInt16(b, i * 2); var s = new short[n * 4]; for (int i = 0; i < n; i++) { float v = 0; for (int k = 0; k < 16 && i + 17 + k < x.Length; k++) v += filtro[k] * (x[i + 16 - k] + x[i + 17 + k]); s[i * 4] = s[i * 4 + 1] = (short)x[i + 16]; s[i * 4 + 2] = s[i * 4 + 3] = (short)Math.Max(-32768, Math.Min(32767, v)); } return Recorta(s); }
        /// fuera el silencio de los lados (se deja un pelín)
        static short[] Recorta(short[] s) { int a = 0, z = s.Length / 2 - 1; while (a < z && Math.Abs((int)s[a * 2]) < 160) a++; while (z > a && Math.Abs((int)s[z * 2]) < 160) z--; a = Math.Max(0, a - 1400); z = Math.Min(s.Length / 2 - 1, z + 3400); if (z - a < 5200) return new short[0]; var r = new short[(z - a) * 2]; Array.Copy(s, a * 2, r, 0, r.Length); return r; }

        // ---------- juntarlo ----------
        /// en trozos que se puedan decir de una vez: por frases, y las muy largas por las comas
        public static List<(string t, double calla)> Trozos(string texto)
        {
            var l = new List<(string, double)>(); foreach (Match m in Regex.Matches(texto ?? "", @"[^.!?…\n]+(?:(?:[.!?…]+(?=[\s""»)]|$)|(?<=\d)\.(?=\d)|\.(?=\w))[^.!?…\n]*?)*?(?:[.!?…]+[""»)]*(?=\s|$)|\n|$)"))
            {
                var t = m.Value.Trim(); if (!t.Any(char.IsLetterOrDigit)) continue; while (t.Length > 190) { int c = t.LastIndexOfAny(new[] { ',', ';', ':' }, 185); if (c < 40) c = t.LastIndexOf(' ', 185); if (c < 40) c = 185; l.Add((t.Substring(0, c + 1).Trim(), 0.12)); t = t.Substring(c + 1).Trim(); } if (t.Any(char.IsLetterOrDigit)) l.Add((t, m.Value.EndsWith("\n") ? 0.45 : 0.28));
            }
            return l;
        }
        public static Lector Cual(string id) => Naturales.FirstOrDefault(v => v.Id == id && HayNaturales) ?? DeWindows.FirstOrDefault(v => v.Id == id) ?? (HayNaturales ? Naturales[0] : DeWindows.FirstOrDefault());
        /// un trozo ya dicho. Vacío = no había nada que decir
        public static Task<short[]> Di(Lector v, string trozo, double vel) => Task.Run(() => { if (v == null) throw new Web.Error(0, "este Windows no tiene ninguna voz. Baja las naturales."); if (v.Natural) { var f = Fonemas.De(trozo); return f.Any(char.IsLetter) ? ConIA(v.Id, f.Length > 480 ? f.Substring(0, 480) : f, vel) : new short[0]; } return ConWindows(v.Id, v.Ingles ? trozo : Fonemas.Normal(trozo), vel); });
        /// todo seguido, para guardarlo
        public static async Task<short[]> Todo(Lector v, string texto, double vel, Action<double> va = null, CancellationToken ct = default) { var tr = Trozos(texto); var o = new List<short[]>(); for (int i = 0; i < tr.Count; i++) { ct.ThrowIfCancellationRequested(); o.Add(await Di(v, tr[i].t, vel)); if (i < tr.Count - 1) o.Add(new short[(int)(48000 * tr[i].calla) * 2]); va?.Invoke((i + 1.0) / tr.Count); } var r = new short[o.Sum(x => x.Length)]; int p = 0; foreach (var x in o) { Array.Copy(x, 0, r, p, x.Length); p += x.Length; } return r; }

        const string Guion = @"import sys, os, struct
import numpy as np
S = '$;:,.!?\u2014\u2026""()\u201c\u201d \u0303\u02a3\u02a5\u02a6\u02a8\u1d5d\uab67AIOQSTWY\u1d4aabcdefhijklmnopqrstuvwxyz\u0251\u0250\u0252\u00e6\u03b2\u0254\u0255\u00e7\u0256\u00f0\u02a4\u0259\u025a\u025b\u025c\u025f\u0261\u0265\u0268\u026a\u029d\u026f\u0270\u014b\u0273\u0272\u0274\u00f8\u0278\u03b8\u0153\u0279\u027e\u027b\u0281\u027d\u0282\u0283\u0288\u02a7\u028a\u028b\u028c\u0263\u0264\u03c7\u028e\u0292\u0294\u02c8\u02cc\u02d0\u02b0\u02b2\u2193\u2192\u2197\u2198\u1d7b'
N = [0,1,2,3,4,5,6,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,31,33,35,36,39,41,42,43,44,45,46,47,48,50,51,52,53,54,55,56,57,58,59,60,61,62,63,64,65,66,67,68,69,70,71,72,75,76,77,78,80,81,82,83,85,86,87,90,92,99,101,102,103,110,111,112,113,114,115,116,118,119,120,123,125,126,128,129,130,131,132,133,135,136,138,139,140,142,143,147,148,156,157,158,162,164,169,171,172,173,177]
V = dict(zip(S, N))
def main(d):
    import onnxruntime as ort
    so = ort.SessionOptions(); so.log_severity_level = 3; so.intra_op_num_threads = max(2, min(8, (os.cpu_count() or 4) // 2))
    s = ort.InferenceSession(os.path.join(d, 'kokoro.onnx'), so, providers=['CPUExecutionProvider']); voces = {}; sal = sys.stdout.buffer
    for l in sys.stdin.buffer:
        voz, vel, f = l.decode('utf-8').rstrip('\r\n').split('\t')
        if voz not in voces: voces[voz] = np.fromfile(os.path.join(d, voz + '.bin'), np.float32).reshape(-1, 1, 256)
        ids = [V[c] for c in (chr(int(x)) for x in f.split()) if c in V][:500]
        a = s.run(None, {'input_ids': np.array([[0] + ids + [0]], np.int64), 'style': voces[voz][len(ids)], 'speed': np.array([float(vel)], np.float32)})[0].reshape(-1)
        b = (np.clip(a, -1, 1) * 32767).astype('<i2').tobytes(); sal.write(b'C00L' + struct.pack('<i', len(b) // 2) + b); sal.flush()
main(sys.argv[1])
";
    }
}
