// Piezas del editor de vídeo que no son la ventana:
//   EdiLienzo = el panel de la línea de tiempo (puede tener el foco: rueda y flechas; sin parpadeo)
//   EdiOnda   = picos de la onda a partir de muestras s16le mono
//   EdiIa     = el instalador y el trabajador de la IA (copias literales de $IaInstalador / $IaTrabajador de c00lgui.ps1),
//               para SIN VOZ / SOLO VOZ. Comparte carpeta (herramientas\ia) con la IA del taller.
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Exe
{
    // panel que puede tener el foco (para la rueda del ratón y las flechas) y se pinta sin parpadeo
    public class EdiLienzo : Panel
    {
        public EdiLienzo()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            TabStop = true;
        }
        protected override bool IsInputKey(Keys k) => true;
    }

    public static class EdiOnda
    {
        // muestras s16le mono -> pico (0..1) de cada bloque de 'por' muestras
        public static float[] Picos(byte[] b, int por)
        {
            int n = b.Length / 2; int m = (n + por - 1) / por; var r = new float[m];
            for (int i = 0; i < n; i++)
            {
                int v = (short)(b[2 * i] | (b[2 * i + 1] << 8)); if (v < 0) v = -v;
                float f = v / 32768f; int k = i / por; if (f > r[k]) r[k] = f;
            }
            return r;
        }
    }

    // IA de separar voces (kit 'voz' de c00lgui): Kim_Vocal_2 de UVR, MDX-Net en ONNX
    public static class EdiIa
    {
        public static string Dir => Path.Combine(Motor.Dir, "ia");
        public const string Paquetes = "onnxruntime-directml numpy";
        public const int Mb = 140;
        public const string Modelo = "Kim_Vocal_2.onnx";
        public const string Modelos = "https://github.com/TRvlvr/model_repo/releases/download/all_public_uvr_models/Kim_Vocal_2.onnx|fa29b9d118ba4ad14a000254a60114b8|Kim_Vocal_2.onnx|64";
        public static string Python => Taller.IaPython();
        public static string Instalador => Path.Combine(Path.GetTempPath(), "c00lgui_ia_instalar.ps1");
        public static string Trabajador => Path.Combine(Dir, "c00lgui_ia.py");
        public static bool Lista() => Taller.KitListo("voz");   // una sola respuesta para todos: Taller, Editor y Ajustes > Descargas
        /// la está instalando un editor (el nuevo o el clásico): que no se instale a la vez desde Ajustes > Descargas
        public static bool Instalando { get => enNuevo || Editor.E?.Trabajo?.StartsWith("INSTALANDO IA") == true; set => enNuevo = value; }
        static bool enNuevo;
        // escribe los dos scripts (solo si han cambiado)
        public static void Escribir()
        {
            Directory.CreateDirectory(Dir);
            Poner(Instalador, Taller.IaInstalador.Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(true));
            Poner(Trabajador, TrabajadorTxt.Replace("\n", "\r\n"), new UTF8Encoding(false));
        }
        static void Poner(string ruta, string txt, Encoding enc)
        {
            try { if (File.Exists(ruta) && File.ReadAllText(ruta).Replace("\r\n", "\n") == txt.Replace("\r\n", "\n")) return; } catch { }
            File.WriteAllText(ruta, txt, enc);
        }
        public static string Guion => TrabajadorTxt;
        const string TrabajadorTxt = @"# c00lgui: trabajador de IA del taller de archivos (lo escribe c00lgui.ps1 cada vez; no lo edites aquí)
import sys

def dime(p):
    print('C00LPCT|%.3f' % p, flush=True)

def sesion(modelo):
    # por la gráfica (DirectML) si se puede; si no, por el procesador
    import onnxruntime as ort
    so = ort.SessionOptions(); so.log_severity_level = 3
    prov = [p for p in ('DmlExecutionProvider', 'CPUExecutionProvider') if p in ort.get_available_providers()]
    try:
        s = ort.InferenceSession(modelo, so, providers=prov)
    except Exception:
        s = ort.InferenceSession(modelo, so, providers=['CPUExecutionProvider'])
    print('C00LINFO|' + ('va por la gráfica' if s.get_providers()[0] == 'DmlExecutionProvider' else 'va por el procesador (más lento)'), flush=True)
    return s

def fondo(modelo, ent, sal):
    import numpy as np
    from PIL import Image, ImageOps
    dime(0.05)
    s = sesion(modelo)
    dime(0.4)
    im = Image.open(ent)
    im = ImageOps.exif_transpose(im)
    if im.mode in ('P', 'LA', 'PA', 'RGBa'):
        im = im.convert('RGBA')
    antes = im.getchannel('A') if 'A' in im.getbands() else None   # si ya tenía transparencia, se respeta
    im = im.convert('RGB'); W, H = im.size
    x = np.asarray(im.resize((1024, 1024), Image.BICUBIC), dtype=np.float32) / 255.0
    x = (x - np.array([0.485, 0.456, 0.406], np.float32)) / np.array([0.229, 0.224, 0.225], np.float32)
    x = x.transpose(2, 0, 1)[None].astype(np.float32)
    y = s.run(None, {s.get_inputs()[0].name: x})[0][0, 0]
    dime(0.9)
    y = 1 / (1 + np.exp(-y))
    y = (y - y.min()) / (y.max() - y.min() + 1e-8)
    m = Image.fromarray((y * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)
    if antes is not None:
        from PIL import ImageChops
        m = ImageChops.darker(m, antes)
    im.putalpha(m)
    im.save(sal)
    dime(1.0)

def voz(modelo, ffmpeg, ent, sal_voz, sal_mus):
    # MDX-Net (Kim_Vocal_2) como UVR: trozos de 255 saltos con STFT como torch.stft(center=True); música = mezcla - voz
    import subprocess, wave
    import numpy as np
    dime(0.01)
    r = subprocess.run([ffmpeg, '-v', 'error', '-i', ent, '-vn', '-ac', '2', '-ar', '44100', '-f', 'f32le', '-'], capture_output=True, creationflags=0x08000000)
    if r.returncode != 0:
        raise RuntimeError('ffmpeg: ' + r.stderr.decode('utf-8', 'replace')[-300:])
    mix = np.frombuffer(r.stdout, np.float32).reshape(-1, 2).T.copy()
    if mix.shape[1] < 4410:
        raise RuntimeError('el audio es demasiado corto')
    s = sesion(modelo)
    dime(0.04)
    n_fft, hop, dim_f, dim_t = 7680, 1024, 3072, 256
    n_bins = n_fft // 2 + 1; chunk = hop * (dim_t - 1); trim = n_fft // 2; gen = chunk - 2 * trim
    win = (0.5 - 0.5 * np.cos(2 * np.pi * np.arange(n_fft) / n_fft)).astype(np.float32)
    n = mix.shape[1]; pad = gen - n % gen
    z = lambda k: np.zeros((2, k), np.float32)
    mp = np.concatenate([z(trim), mix, z(pad), z(trim)], 1)
    idx = np.arange(n_fft)[None, :] + hop * np.arange(dim_t)[:, None]
    wsum = np.zeros(n_fft + hop * (dim_t - 1), np.float32)
    for i in range(dim_t):
        wsum[i * hop:i * hop + n_fft] += win ** 2
    out = []; pasos = list(range(0, n + pad, gen))
    for k, i in enumerate(pasos):
        w = np.pad(mp[:, i:i + chunk], ((0, 0), (n_fft // 2, n_fft // 2)), mode='reflect')
        X = np.fft.rfft(w[:, idx] * win, axis=-1).transpose(0, 2, 1)
        spec = np.stack([X.real, X.imag], 1).reshape(4, n_bins, dim_t)[:, :dim_f][None].astype(np.float32)
        y = s.run(None, {s.get_inputs()[0].name: spec})[0][0]
        y = np.concatenate([y, np.zeros((4, n_bins - dim_f, dim_t), np.float32)], 1).reshape(2, 2, n_bins, dim_t)
        fr = np.fft.irfft((y[:, 0] + 1j * y[:, 1]).transpose(0, 2, 1), n=n_fft, axis=-1) * win
        o = np.zeros((2, wsum.shape[0]), np.float32)
        for t in range(dim_t):
            o[:, t * hop:t * hop + n_fft] += fr[:, t]
        o = (o / np.maximum(wsum, 1e-8))[:, n_fft // 2:n_fft // 2 + chunk]
        out.append(o[:, trim:-trim])
        dime(0.04 + 0.9 * (k + 1) / len(pasos))
    v = np.concatenate(out, 1)[:, :n]
    m = mix - v
    for ruta, x in ((sal_voz, v), (sal_mus, m)):
        f = wave.open(ruta, 'wb'); f.setnchannels(2); f.setsampwidth(2); f.setframerate(44100)
        f.writeframes((np.clip(x, -1, 1).T * 32767).astype(np.int16).tobytes()); f.close()
    dime(1.0)

if __name__ == '__main__':
    try:
        if sys.argv[1] == 'fondo':
            fondo(*sys.argv[2:5])
        elif sys.argv[1] == 'voz':
            voz(*sys.argv[2:7])
        else:
            raise SystemExit('orden desconocida: ' + sys.argv[1])
    except Exception as e:
        import traceback
        traceback.print_exc()
        sys.exit(1)";
    }
}
