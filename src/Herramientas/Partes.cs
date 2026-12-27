// =====================================================================
//  SEPARAR UNA CANCIÓN (27/12/2026, lo eligió el usuario; botón c00lgui:partes). Voz, batería, bajo y lo demás, cada cosa en su archivo, y «sin voz» para karaoke. Con guitarra y piano si se quiere.
//  IA: HT-Demucs de Meta (MIT), en ONNX de StemSplit (MIT), con huella fija: 4 partes 166 MB, 6 partes 136 MB. Usa el Python de la IA del Taller (extensión «voz»).
//  SIEMPRE CON EL PROCESADOR. No probar con la gráfica (DirectML): este modelo gasta unos 31 GB de memoria y sale mal (demucs-onnx, aviso n.º 2). No confundir con SIN VOZ del editor, que es otro modelo y va con la gráfica.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WM = System.Windows.Media;

namespace Exe
{
    public static class Partes
    {
        static readonly Dictionary<string, (string archivo, string url, string sha, int mb, string[] que)> modelos = new Dictionary<string, (string, string, string, int, string[])>
        {
            ["4"] = ("htdemucs_fp16weights.onnx", "https://huggingface.co/StemSplitio/htdemucs-onnx/resolve/d54ed9eb60e258ea82131c6ee14578628816456a/htdemucs_fp16weights.onnx", "d05c269d0178d2a72ad484b10b11dd370193fc923201c3b27a99f848745db70a", 166, new[] { "Batería", "Bajo", "Lo demás", "Voz" }),
            ["6"] = ("htdemucs_6s_fp16weights.onnx", "https://huggingface.co/StemSplitio/htdemucs-6s-onnx/resolve/49df9b6989cf2150840ea65b0bef77a2e471b678/htdemucs_6s_fp16weights.onnx", "7ce55792e2231c93fbf92de95f5fd5b3a5e6c89f7db690dfd693e8f1dce56869", 136, new[] { "Batería", "Bajo", "Lo demás", "Voz", "Guitarra", "Piano" }),
        };
        static string Dir => Lab.Ruta("partes"); static string Modelo(string m) => Environment.GetEnvironmentVariable("EXE_PAR_MODELOS") is string d && d != "" ? Path.Combine(d, modelos[m].archivo) : Path.Combine(Dir, modelos[m].archivo); static string py => Path.Combine(Dir, "partes.py"); public static readonly string[] Ext = { ".mp3", ".m4a", ".aac", ".wav", ".flac", ".ogg", ".opus", ".wma", ".mp4", ".mkv", ".webm", ".mov" };
        public static string Cancion = "", Carpeta = "", Cuantas = "4", Formato = "mp3"; static CancellationTokenSource corta; static double pct; static string fase = ""; static Lienzo barra; public static bool Trabajando => corta != null; public static readonly List<(string n, string r)> Sale = new List<(string, string)>(); static WM.MediaPlayer suena; static string oye = "";

        public static async Task Empezar()
        {
            if (Trabajando) return; if (!File.Exists(Cancion)) throw new Web.Error(0, "elige antes una canción."); if (Motor.Ff == "") { Descargador.Mostrar(); throw new Web.Error(0, "falta el motor de vídeo. Te abro el descargador: dale a INSTALAR."); } var (_, url, sha, mb, que) = modelos[Cuantas]; corta = new CancellationTokenSource(); var ct = corta.Token; string tmp = null; bool bien = false; Callar(); Sale.Clear(); Carpeta = "";
            try
            {
                if (!Taller.KitListo("voz"))
                {
                    fase = "Preparando la IA (solo la primera vez)"; V.Construir(); if (Taller.InstalandoKit == null) Taller.InstalarKit("voz", false); await Task.Delay(500, ct); while (Taller.InstalandoKit != null) { pct = Taller.AvanceKit; barra?.Invalidate(); await Task.Delay(300, ct); }
                    if (!Taller.KitListo("voz")) throw new Web.Error(0, "no se ha podido preparar la IA: " + (Taller.UltimoErrorKit == "" ? "prueba otra vez." : Taller.UltimoErrorKit));
                }
                var mo = Modelo(Cuantas); if (!File.Exists(mo)) { fase = "Bajando la IA de música (" + mb + " MB, solo la primera vez)"; pct = 0; V.Construir(); await Piezas.Bajar(url, sha, mo, p => { pct = p; barra?.Invalidate(); }, ct); }
                Directory.CreateDirectory(Dir); File.WriteAllText(py, Guion, new UTF8Encoding(false)); tmp = Path.Combine(Dir, "tmp" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(tmp); fase = "Abriendo la IA (puede tardar un minuto)"; pct = 0; V.Construir();
                var (cod, dijo) = await Piezas.Correr(Taller.IaPython(), new[] { "-I", "-B", py, mo, Motor.Ff, Cancion, tmp, que.Length.ToString() }, tmp, l => { if (l.StartsWith("PCT|")) { if (fase != "Separando") { fase = "Separando"; V.F?.BeginInvoke((Action)V.Construir); } pct = Util.Num(l.Substring(4)); barra?.Invalidate(); } }, ct);
                if (cod != 0) { App.Log("separar canción", new Exception(cod + ": " + dijo)); throw new Web.Error(0, Regex.IsMatch(dijo, "MemoryError|bad allocation|allocate", RegexOptions.IgnoreCase) ? "no hay bastante memoria. Cierra algún programa y prueba otra vez." : dijo.Contains("LARGA") ? "es demasiado larga. Como mucho, 30 minutos." : dijo.Contains("ffmpeg") ? "ese archivo no tiene sonido o está estropeado." : "la IA no ha podido con esta canción."); }
                fase = "Guardando"; pct = 0; V.Construir(); var nom = Path.GetFileNameWithoutExtension(Cancion); Carpeta = Piezas.Libre(Path.Combine(Path.GetDirectoryName(Cancion), nom + " (por partes)")); Directory.CreateDirectory(Carpeta); var orden = new[] { "Voz", "Sin voz" }.Concat(que.Where(q => q != "Voz")).ToList();
                foreach (var q in orden) { int i = Array.IndexOf(que, q); var ent = Path.Combine(tmp, (i < 0 ? "sinvoz" : i.ToString()) + ".wav"); var s = Path.Combine(Carpeta, nom + " - " + (q == "Sin voz" ? "Sin voz (karaoke)" : q) + "." + Formato); if (Formato == "wav") File.Copy(ent, s); else { var (c2, d2) = await Piezas.Correr(Motor.Ff, new[] { "-v", "error", "-y", "-i", ent, "-c:a", "libmp3lame", "-b:a", "320k", s }, tmp, null, ct); if (c2 != 0) throw new Exception(d2); } Sale.Add((q, s)); pct = Sale.Count / (double)orden.Count; barra?.Invalidate(); }
                bien = true; V.Di("Listo: " + Sale.Count + " archivos, al lado de la canción."); Gratis.Avisar("La canción ya está separada.");
            }
            finally { corta = null; fase = ""; if (!bien) { Sale.Clear(); if (Carpeta != "" && Directory.Exists(Carpeta)) try { Directory.Delete(Carpeta, true); } catch { } Carpeta = ""; } if (tmp != null) try { Directory.Delete(tmp, true); } catch { } V.Construir(); }
        }
        static void Oir(string r) { bool era = oye == r; Callar(); if (!era) { if (Musica.Sonando) Musica.Pausa(); suena = new WM.MediaPlayer { IsMuted = Lab.Prueba, Volume = 0.8 }; suena.MediaEnded += (s, e) => { Callar(); V.Construir(); }; suena.Open(new Uri(r)); suena.Play(); oye = r; } V.Construir(); }
        static void Callar() { try { suena?.Stop(); suena?.Close(); } catch { } suena = null; oye = ""; }

        public static readonly Vista V = new Vista("Separar una canción", 640, 560, Construir) { Pie = () => "Se hace en tu PC: la canción no sale de aquí.", Soltar = a => Pon(a.FirstOrDefault()), AlEsconder = Callar };
        static void Pon(string r) { if (Trabajando) { V.Di("Espera a que acabe esta.", true); return; } if (r == null || !Ext.Contains(Path.GetExtension(r).ToLowerInvariant())) { V.Di("Eso no es una canción ni un vídeo.", true); return; } Callar(); Cancion = r; Sale.Clear(); Carpeta = ""; V.Construir(); }
        public static void Mostrar() => V.Mostrar(); public static void MostrarCon(string r) { V.Mostrar(); Pon(r); } public static void CerrarTodo() { corta?.Cancel(); Callar(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; barra = null; V.B("ELEGIR CANCIÓN", 4, y, 170, 36, () => { using (var d = new OpenFileDialog { Filter = "Canciones y vídeos|" + string.Join(";", Ext.Select(e => "*" + e)) }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) Pon(d.FileName); }, 10, Cancion == "", Trabajando); V.T(Cancion == "" ? "o suéltala aquí encima" : Path.GetFileName(Cancion), 186, y + 9, w - 190, 20, 10.5, Cancion == "" ? Vista.Gris : Color.White, Cancion != ""); y += 50;
            if (Cancion == "") { V.Parrafo("Saca la voz, la batería, el bajo y lo demás, cada cosa en su archivo.\n\nSirve para karaoke, para montajes o para aprender una canción de oído.\n\nSi la usas en un vídeo tuyo, acuérdate de que la canción sigue siendo de su autor.", 6, y + 8, w, 10.5, Vista.Blanco); return; }
            if (Trabajando) { V.T(fase + "…", 6, y, w, 22, 11, Vista.Blanco); y += 28; barra = V.Pinta(4, y, w, 26, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w, 26); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)(w * Math.Max(0, Math.Min(1, pct))), 26); using (var f = G.FntP("Arial", 9.5, FontStyle.Bold)) g.DrawString((pct * 100).ToString("0") + " %", f, Brushes.White, 8, 5); }); y += 38; V.B("PARAR", 4, y, 130, 32, () => corta?.Cancel(), 9.5); V.T("Puedes seguir usando el PC. Va con el procesador, así que mejor no lo hagas jugando.", 146, y + 2, w - 150, 34, 9.5, Vista.Gris); return; }
            if (Sale.Count > 0) { foreach (var (n, r) in Sale) { var q = r; V.B(oye == r ? "■" : "▶", 4, y, 44, 32, () => Oir(q), 11, oye == r); V.T(n == "Sin voz" ? "Sin voz  (para karaoke)" : n, 58, y + 6, 300, 22, 11, Color.White, true); V.B("VERLO", w - 104, y + 2, 100, 28, () => { Vista.UltimoAbierto = q; if (!Lab.Prueba) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + q + "\""); }, 8.5); y += 38; } y += 8; V.B("ABRIR LA CARPETA", 4, y, 190, 34, () => Vista.Abrir(Carpeta), 9.5, true); V.B("OTRA CANCIÓN", 202, y, 160, 34, () => { Callar(); Cancion = ""; Sale.Clear(); V.Construir(); }, 9.5); return; }
            V.T("EN CUÁNTAS PARTES", 6, y, 300, 20, 10, Color.White, true); y += 24; V.Fila(new[] { ("4", "4 PARTES"), ("6", "TAMBIÉN GUITARRA Y PIANO") }, Cuantas, 4, y, 220, v => Cuantas = v, 32); y += 38; V.T(Cuantas == "4" ? "Voz, batería, bajo y lo demás. Es la que mejor sale." : "El piano no siempre sale limpio.", 6, y, w, 20, 9.5, Vista.Gris); y += 32; V.T("GUARDAR EN", 6, y, 300, 20, 10, Color.White, true); y += 24; V.Fila(new[] { ("mp3", "MP3"), ("wav", "WAV (sin comprimir)") }, Formato, 4, y, 180, v => Formato = v, 32); y += 50; V.B("SEPARARLA", 4, y, 230, 42, () => V.Hacer(Empezar), 12, true);
            bool falta = !File.Exists(Modelo(Cuantas)); if (falta) V.Parrafo("La primera vez baja la IA (" + modelos[Cuantas].mb + " MB" + (Taller.KitListo("voz") ? "" : " y unos 200 más") + ").", 246, y + 4, w - 250, 9.5, Vista.Gris);
        }

        const string Guion = @"import sys, subprocess, wave
import numpy as np
N = 343980
def main(modelo, ffmpeg, ent, sal, partes):
    r = subprocess.Popen([ffmpeg, '-v', 'error', '-i', ent, '-vn', '-ac', '2', '-ar', '44100', '-t', '1801', '-f', 'f32le', '-'], stdout=subprocess.PIPE, stderr=subprocess.PIPE, creationflags=0x08000000)
    d, e = r.communicate()
    if r.returncode != 0 or len(d) < 8 * 4410:
        raise RuntimeError('ffmpeg: ' + e.decode('utf-8', 'replace')[-300:])
    mix = np.frombuffer(d, np.float32).reshape(-1, 2).T
    total = mix.shape[1]
    if total > 44100 * 1800:
        raise RuntimeError('LARGA')
    import onnxruntime as ort, os
    so = ort.SessionOptions(); so.log_severity_level = 3
    so.intra_op_num_threads = max(1, (os.cpu_count() or 4) // 2)
    s = ort.InferenceSession(modelo, so, providers=['CPUExecutionProvider'])
    lap = N // 4; paso = N - lap
    v = np.ones(N, np.float32); f = np.linspace(0, 1, lap + 2, dtype=np.float32)[1:-1]
    v[:lap] = f; v[-lap:] = f[::-1]
    # las partes van a disco según se acaban: una canción larga entera en memoria son varios GB
    arch = []
    for i in range(partes + 1):
        w = wave.open(sal + '\\' + ('sinvoz' if i == partes else str(i)) + '.wav', 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(44100); arch.append(w)
    cola = np.zeros((partes, 2, lap), np.float32); pc = np.zeros(lap, np.float32)
    def pon(o):
        todo = np.concatenate([o, (o.sum(0) - o[3])[None]], 0)
        for i, w in enumerate(arch):
            w.writeframes((np.clip(todo[i], -1, 1).T * 32767).astype(np.int16).tobytes())
    ini = 0; vez = 0; veces = max(1, -(-max(0, total - lap) // paso))
    while True:
        fin = min(ini + N, total); x = np.zeros((1, 2, N), np.float32); x[0, :, :fin - ini] = mix[:, ini:fin]
        y = s.run(None, {s.get_inputs()[0].name: x})[0][0]
        w = v.copy()
        if ini == 0: w[:lap] = 1
        ult = fin >= total
        y = y * w; y[:, :, :lap] += cola; p = w.copy(); p[:lap] += pc
        k = fin - ini if ult else paso
        pon(y[:, :, :k] / np.maximum(p[:k], 1e-6))
        vez += 1; print('PCT|%.4f' % min(1, vez / veces), flush=True)
        if ult: break
        cola = y[:, :, paso:].copy(); pc = p[paso:].copy(); ini += paso
    for w in arch: w.close()
try:
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], int(sys.argv[5]))
except Exception as e:
    import traceback; traceback.print_exc(); print(repr(e), file=sys.stderr); sys.exit(1)
";
    }
}
