// ================= TALLER DE ARCHIVOS (c00lgui file w0rkshop) =================
// Port de la sección "TALLER DE ARCHIVOS" de c00lgui.ps1 (Tal-*, IA del taller: Ia-*, $IaKits, $IaInstalador, $IaTrabajador).
// Ventana propia con la estética de c00lgui (como el descargador: HBoton, TC/TCL y Tema.Nombre).
// Lo que en muchas webs cobran, gratis y sin subir nada: todo lo hace ffmpeg (Motor.Ff).
//   COMPRIMIR  vídeo a 10/20/50/100 MB (Discord gratis = 20 MB desde agosto de 2026): x264 a dos pasadas con la tasa sacada de la duración;
//              si la tasa sale baja, baja la resolución y los fps. Audio: MP3 con la tasa que quepa.
//   CONVERTIR  vídeo (MP4, MKV, WEBM, MOV, MP3, WAV), audio (MP3, WAV, FLAC, M4A, OGG), imagen (PNG, JPG, WEBP, ICO, BMP).
//              A MP4/MOV/MKV se copia sin recodificar cuando se puede (al instante y sin perder calidad).
//   EDITOR ▶   abre el editor de vídeo con el archivo (RECORTAR se hace allí; el código de recortar sigue aquí por si acaso).
//   GIF        de un trozo de vídeo, con paleta propia (palettegen/paletteuse); sin HASTA = 10 s.
//   SIN FONDO  (fila IA) quita el fondo de una imagen con IA (BiRefNet) -> PNG transparente.
// El resultado va al lado del original: "nombre (c00l).ext" (o "(c00l 2)"...). Nunca se toca el original.
// Sin hilos: los procesos escriben su progreso (-progress pipe:1, out_time_us=) y se lee con ReadLineAsync en un Timer (100 ms).
// Al terminar, el personaje lo comenta con Gratis.Avisar. Ajustes TalModo, TalTam (MB) y TalGif en ajustes.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Taller
    {
        const int W = 560, H = 574;   // $TalW, $TalH
        static readonly Dictionary<string, string[]> Formatos = new Dictionary<string, string[]>
        {
            ["video"] = new[] { "MP4", "MKV", "WEBM", "MOV", "MP3", "WAV" },
            ["audio"] = new[] { "MP3", "WAV", "FLAC", "M4A", "OGG" },
            ["imagen"] = new[] { "PNG", "JPG", "WEBP", "ICO", "BMP" },
        };
        static readonly Dictionary<string, int[]> Gifs = new Dictionary<string, int[]> { ["ligero"] = new[] { 320, 12 }, ["normal"] = new[] { 480, 15 }, ["hd"] = new[] { 640, 20 } };

        // ---------- estado ($script:tal) ----------
        class Estado
        {
            public string Trabajo, Instalando;                    // null = parado
            public string Fase = "", Archivo = "", Fmt = "MP4", Ultimo = "", Error = "", Que = "", Salida = "", Exe = "", PaseLog = "", Detalle = "";
            public double Pct, PctPaso, DurSal;
            public MedioInfo Info;
            public List<string[]> Pasos = new List<string[]>();
            public int PasoI, Inicio, GlitchHasta;
            public bool GlitchAntes, Leyendo;
            public Process Proc;
            public Task<string> TOut, TErr;
            public bool Siete;                                   // el trabajo es de 7-Zip (lee el progreso por trozos, no por líneas)
            public char[] Buf; public Task<int> TBuf;
            public List<string> Errores = new List<string>();
        }
        static Estado tal;
        static Form vTal;
        static bool saliendo;
        static Point? arrastre;
        static Label lArchivo;
        static RichTextBox rtLog;
        static PictureBox barra;
        static Button btnGo;
        static readonly List<Button> btnModo = new List<Button>(), btnTam = new List<Button>(), btnFmt = new List<Button>(), btnGif = new List<Button>(), btnZip = new List<Button>(), btnTrozo = new List<Button>();
        static Control marcoClave; static TextBox tClave;
        static Control marcoDesde, marcoHasta;
        static TextBox tDesde, tHasta;
        static Timer timer;

        // para las pruebas (pruebas\PruebaTaller.cs)
        internal static Form Ventana => vTal;
        internal static bool Trabajando => tal != null && (tal.Trabajo != null || tal.Leyendo);
        internal static string UltimaSalida => tal?.Ultimo ?? "";
        internal static string FaseActual => tal?.Fase ?? "";
        internal static string TipoActual => tal?.Info?.Tipo ?? "";
        internal static string TextoLog => rtLog == null || rtLog.IsDisposed ? "" : rtLog.Text;
        internal static string TextoGo => btnGo?.Text ?? "";
        internal static void PonerFormato(string f) { if (tal != null) { tal.Fmt = f; PintarEstado(); } }
        internal static void PonerTrozo(string desde, string hasta) { tDesde.Text = desde; tHasta.Text = hasta; }
        internal static void ElegirModo(string m) => Modo(m);
        internal static void PonerClave(string c) => tClave.Text = c;
        internal static void Pulsar() => Go();
        internal static Bitmap Captura()
        {
            var b = new Bitmap(vTal.Width, vTal.Height);
            vTal.DrawToBitmap(b, new Rectangle(0, 0, vTal.Width, vTal.Height));
            // DrawToBitmap no pinta el RichTextBox: se pinta el texto de la consola encima para ver algo en las capturas
            using (var g = Graphics.FromImage(b))
            {
                var r = rtLog.RectangleToScreen(rtLog.ClientRectangle); var o = vTal.PointToScreen(Point.Empty);
                var rr = new Rectangle(r.X - o.X, r.Y - o.Y, r.Width, r.Height);
                using (var br = new SolidBrush(rtLog.BackColor)) g.FillRectangle(br, rr);
                var lineas = rtLog.Lines.Where(l => l.Length > 0).ToArray();
                int caben = Math.Max(1, rr.Height / rtLog.Font.Height);
                var vis = string.Join("\n", lineas.Skip(Math.Max(0, lineas.Length - caben)));
                using (var br = new SolidBrush(rtLog.ForeColor)) g.DrawString(vis, rtLog.Font, br, rr);
            }
            return b;
        }

        static Timer Reloj()
        {
            if (timer == null)
            {
                timer = new Timer { Interval = 100 };
                timer.Tick += (s, e) =>
                {
                    try { Tick(); }
                    catch (Exception ex) { timer.Stop(); App.Log("Taller tick", ex); try { Fallo("Error interno del taller: " + ex.Message); } catch { } }
                };
            }
            return timer;
        }

        static void Log(string texto, string color = null)
        {
            var rt = rtLog; if (rt == null || rt.IsDisposed) return;
            Color col = color switch { "rojo" => G.C(255, 45, 45), "gris" => G.C(125, 125, 125), "oscuro" => Tema.TC(150), _ => G.C(235, 235, 235) };
            if (rt.TextLength > 60000) rt.Clear();
            rt.SelectionStart = rt.TextLength; rt.SelectionLength = 0; rt.SelectionColor = col;
            rt.AppendText("> " + texto + "\n");
            rt.SelectionColor = rt.ForeColor;
            rt.SelectionStart = rt.TextLength; rt.ScrollToCaret();
        }
        static void Glitch(int ms = 500)
        {
            if (App.Aj.Epilepsia || tal == null) return;
            tal.GlitchHasta = App.Ahora + ms;
            Reloj().Start();
        }
        // '1:23', '83', '1:02:03', '1:23.5' o '1:23,5' -> segundos (-1 si está vacío, -2 si no se entiende)
        static double Tiempo(string s)
        {
            s = (s ?? "").Trim().Replace(',', '.');
            if (s == "") return -1.0;
            if (!Regex.IsMatch(s, @"^\d+(\.\d+)?$|^\d+:\d{1,2}(\.\d+)?$|^\d+:\d{1,2}:\d{1,2}(\.\d+)?$")) return -2.0;
            double t = 0; foreach (var p in s.Split(':')) t = t * 60 + double.Parse(p, CultureInfo.InvariantCulture);
            return t;
        }
        static string SalidaNombre(string ext)
        {
            var a = tal.Archivo;
            var dir = Path.GetDirectoryName(a); var b = Path.GetFileNameWithoutExtension(a);
            b = Regex.Replace(b, @" \(c00l( \d+)?\)$", "");
            for (int n = 1; ; n++)
            {
                var r = Path.Combine(dir, b + (n == 1 ? " (c00l)" : $" (c00l {n})") + "." + ext);
                if (!Existe(r)) return r;   // también mira nombre.zip.001 (en trozos)
            }
        }

        // carpeta libre al lado del archivo, con su nombre (EXTRAER)
        static string CarpetaLibre()
        {
            var a = tal.Archivo; var dir = Path.GetDirectoryName(a); var b = Path.GetFileNameWithoutExtension(a);
            if (b.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) b = b.Substring(0, b.Length - 4);
            for (int n = 1; ; n++) { var r = Path.Combine(dir, n == 1 ? b : $"{b} ({n})"); if (!File.Exists(r) && !Directory.Exists(r)) return r; }
        }
        static bool Existe(string s) => s != "" && (File.Exists(s) || Directory.Exists(s) || File.Exists(s + ".001"));
        static long TamCarpeta(string d) { try { return new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length); } catch { return 0; } }

        // ---------- elegir archivo y mirar qué es (ffprobe) ----------
        static async void AbrirArchivo(string ruta)
        {
            if (string.IsNullOrEmpty(ruta) || (!File.Exists(ruta) && !Directory.Exists(ruta)) || tal == null) return;
            var t = tal;
            if (t.Trabajo != null || t.Leyendo) { Log("Espera a que termine lo que está haciendo (o dale a CANCELAR).", "rojo"); return; }
            t.Archivo = ruta; t.Info = null; t.Fase = ""; t.Pct = 0; t.Error = "";
            lArchivo.Text = "  " + Path.GetFileName(ruta);
            // comprimidos y carpetas: no hace falta ffprobe (solo EXTRAER o ZIP / 7Z)
            bool carpeta = Directory.Exists(ruta);
            if (carpeta || Siete.EsComprimido(ruta) || Motor.Fp == "")
            {
                var tipo = carpeta ? "carpeta" : Siete.EsComprimido(ruta) ? "comprimido" : "archivo";
                t.Info = new MedioInfo { Tipo = tipo, Tam = carpeta ? TamCarpeta(ruta) : new FileInfo(ruta).Length };
                App.Aj.TalModo = tipo == "comprimido" ? "extraer" : "zip";
                tDesde.Text = ""; tHasta.Text = "";
                if (tipo == "archivo") Log("Falta ffmpeg (el motor del descargador): sin él solo puedo meterlo en un ZIP / 7Z.", "rojo");
                Log($"archivo: {Path.GetFileName(ruta)}  ({TextoInfo()})", "gris");
                PintarEstado(); Glitch(300); return;
            }
            // ffprobe en otro hilo: la ventana no se queda congelada mientras lee
            t.Leyendo = true;
            MedioInfo info;
            try { info = await Task.Run(() => Medio.Info(ruta)); } finally { t.Leyendo = false; }
            if (vTal == null || vTal.IsDisposed || t.Archivo != ruta) return;
            if (info.Error != "") Log("No se ha podido leer el archivo: " + info.Error, "rojo");
            if (info.Tipo == "")
            {
                // no es vídeo, ni audio, ni imagen: se puede meter en un ZIP / 7Z
                info.Error = ""; info.Tipo = "archivo"; t.Info = info; App.Aj.TalModo = "zip";
                Log($"archivo: {Path.GetFileName(ruta)}  ({TextoInfo()})  ·  no es vídeo, audio ni imagen: se puede meter en un ZIP / 7Z", "gris");
                PintarEstado(); Glitch(300); return;
            }
            t.Info = info;
            if (App.Aj.TalModo == "extraer") App.Aj.TalModo = "convertir";
            if (!Formatos[info.Tipo].Contains(t.Fmt)) t.Fmt = Formatos[info.Tipo][0];
            // lo que no sirve para este tipo se cambia por algo que sí
            var aj = App.Aj;
            if (info.Tipo == "imagen") { if (aj.TalModo != "convertir" && aj.TalModo != "fondo") aj.TalModo = "convertir"; }
            else if (aj.TalModo == "fondo") aj.TalModo = "convertir";
            else if (info.Tipo == "audio" && aj.TalModo == "gif") aj.TalModo = "convertir";
            tDesde.Text = ""; tHasta.Text = "";
            Log($"archivo: {Path.GetFileName(ruta)}  ({TextoInfo()})", "gris");
            PintarEstado(); Glitch(300);
        }
        static string TextoInfo()
        {
            var i = tal?.Info; if (i == null) return "";
            var p = new List<string> { i.Tipo == "video" ? "VÍDEO" : i.Tipo == "audio" ? "AUDIO" : i.Tipo == "imagen" ? "IMAGEN" : i.Tipo == "comprimido" ? "COMPRIMIDO" : i.Tipo == "carpeta" ? "CARPETA" : "ARCHIVO" };
            if (i.W > 0) p.Add($"{i.W}×{i.H}");
            if (i.Tipo != "imagen" && i.Dur > 0) p.Add(Util.Reloj(i.Dur));
            if (i.Tipo == "video" && i.Fps > 0) p.Add(i.Fps.ToString("0") + " fps");
            p.Add(Util.Tam(i.Tam));
            return string.Join("  ·  ", p);
        }
        static void Elegir()
        {
            using (var od = new OpenFileDialog())
            {
                od.Title = "Elige un archivo (vídeo, audio, imagen, un comprimido para EXTRAER o cualquier cosa para meter en un ZIP)";
                od.Filter = "Vídeo, audio o imagen|*.mp4;*.mkv;*.webm;*.mov;*.avi;*.wmv;*.flv;*.m4v;*.ts;*.gif;*.mp3;*.wav;*.flac;*.m4a;*.ogg;*.opus;*.aac;*.wma;*.png;*.jpg;*.jpeg;*.jfif;*.webp;*.bmp;*.ico;*.tif;*.tiff|Comprimidos (.zip, .rar, .7z...)|*.zip;*.rar;*.7z;*.tar;*.gz;*.tgz;*.bz2;*.xz;*.cab;*.iso;*.001|Todos|*.*";
                if (tal.Archivo != "") { try { od.InitialDirectory = Path.GetDirectoryName(tal.Archivo); } catch { } }
                else od.InitialDirectory = Util.Carpeta();
                if (od.ShowDialog(vTal) == DialogResult.OK) AbrirArchivo(od.FileName);
            }
        }

        // ---------- preparar el trabajo (lista de llamadas a ffmpeg) ----------
        // desde/hasta en segundos, o null si está mal (ya avisado)
        static double[] Trozo()
        {
            var i = tal.Info;
            double a = Tiempo(tDesde.Text), b = Tiempo(tHasta.Text);
            if (a == -2 || b == -2) { Log("No entiendo el tiempo. Ponlo así: 1:23 (minuto 1 y 23 segundos) o 83.", "rojo"); return null; }
            if (a < 0) a = 0.0;
            if (b < 0) b = i.Dur;
            if (i.Dur > 0 && a >= i.Dur) { Log($"DESDE se pasa del final (dura {Util.Reloj(i.Dur)}).", "rojo"); return null; }
            if (i.Dur > 0) b = Math.Min(b, i.Dur);
            if (b <= a + 0.05) { Log("HASTA tiene que ir después de DESDE.", "rojo"); return null; }
            return new[] { a, b };
        }
        static string Par(double n) => Math.Round(n, 3).ToString(CultureInfo.InvariantCulture);
        static string[] L(params string[] x) => x;
        static string[] J(params string[][] x) => x.SelectMany(y => y).ToArray();

        static bool Preparar()
        {
            var t = tal; var i = t.Info;
            var entrada = t.Archivo; var modo = App.Aj.TalModo;
            var bas = L("-y", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1");
            var pasos = new List<string[]>(); double dur = i.Dur; string sal = "", que = "";
            const string par = "scale=trunc(iw/2)*2:trunc(ih/2)*2";
            t.Exe = Motor.Ff; t.Instalando = null; t.Detalle = ""; t.Siete = false;
            switch (modo)
            {
                case "comprimir":
                    {
                        int mb = App.Aj.TalTam; double obj = mb * 1000000.0;
                        if (i.Tam <= obj) { Log($"Ya pesa {Util.Tam(i.Tam)}: cabe en {mb} MB sin comprimir.", "rojo"); return false; }
                        if (i.Dur <= 0) { Log("No sé cuánto dura este archivo, así que no puedo calcular cuánto comprimir.", "rojo"); return false; }
                        double total = obj * 0.94 * 8 / i.Dur / 1000;   // kbit/s para todo (un 6 % de margen)
                        if (i.Tipo == "audio")
                        {
                            int k = 0; foreach (var v in new[] { 32, 48, 64, 96, 128, 160, 192, 256, 320 }) if (v <= total) k = v;
                            if (k == 0) { Log($"Es demasiado largo para caber en {mb} MB. Recórtalo primero o elige más MB.", "rojo"); return false; }
                            sal = SalidaNombre("mp3"); que = $"COMPRIMIENDO A {mb} MB";
                            pasos.Add(J(bas, L("-i", entrada, "-map", "0:a:0", "-vn", "-c:a", "libmp3lame", "-b:a", k + "k", sal)));
                            Log($"audio a {k} kbit/s", "gris");
                        }
                        else
                        {
                            int ak = i.ACod == "" ? 0 : total >= 1000 ? 128 : total >= 400 ? 96 : total >= 160 ? 64 : 48;
                            int vk = (int)Math.Round(total - ak);
                            if (vk < 60) { Log($"Es demasiado largo para caber en {mb} MB. Recórtalo primero (RECORTAR) o elige más MB.", "rojo"); return false; }
                            // con poca tasa, menos píxeles y menos fps se ven mejor que muchos píxeles borrosos
                            int tope = vk < 350 ? 360 : vk < 700 ? 480 : vk < 1500 ? 720 : vk < 4000 ? 1080 : 2160;
                            var filtro = par;
                            if (i.H > tope) filtro = "scale=-2:" + tope;
                            if (vk < 1200 && i.Fps > 31) filtro = "fps=30," + filtro;
                            var log = Path.Combine(Path.GetTempPath(), "exe_pase"); t.PaseLog = log;
                            var v = L("-map", "0:v:0", "-vf", filtro, "-c:v", "libx264", "-preset", "medium", "-b:v", vk + "k", "-pix_fmt", "yuv420p", "-passlogfile:v", log);
                            sal = SalidaNombre("mp4"); que = $"COMPRIMIENDO A {mb} MB";
                            pasos.Add(J(bas, L("-i", entrada), v, L("-pass:v", "1", "-an", "-f", "null", "NUL")));
                            var a = ak > 0 ? L("-map", "0:a:0", "-c:a", "aac", "-b:a", ak + "k") : L("-an");
                            pasos.Add(J(bas, L("-i", entrada), v, L("-pass:v", "2"), a, L("-movflags", "+faststart", sal)));
                            var res = i.H > tope ? tope + "p" : i.H + "p";
                            Log($"vídeo a {vk} kbit/s ({res}) + audio a {ak} kbit/s, dos pasadas", "gris");
                        }
                        break;
                    }
                case "convertir":
                    {
                        var f = t.Fmt; var ext = f.ToLowerInvariant(); sal = SalidaNombre(ext); que = "CONVIRTIENDO A " + f;
                        var vx = L("-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p", "-vf", par);
                        bool esGif = Path.GetExtension(entrada).ToLowerInvariant() == ".gif";
                        bool cabe = !esGif && i.VCod == "h264" && (i.ACod == "" || i.ACod == "aac" || i.ACod == "mp3");
                        var a = i.ACod != "" ? L("-map", "0:a:0") : L();
                        var mv = L("-map", "0:v:0");
                        string[] c;
                        switch (f)
                        {
                            case "MP4": c = cabe ? J(mv, a, L("-c", "copy", "-movflags", "+faststart")) : J(mv, a, vx, L("-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart")); break;
                            case "MOV": c = cabe ? J(mv, a, L("-c", "copy")) : J(mv, a, vx, L("-c:a", "aac", "-b:a", "192k")); break;
                            case "MKV": c = esGif ? J(mv, vx) : J(mv, a, L("-c", "copy")); break;
                            case "WEBM": c = J(mv, a, L("-c:v", "libvpx-vp9", "-crf", "32", "-b:v", "0", "-row-mt", "1", "-deadline", "good", "-cpu-used", "4", "-pix_fmt", "yuv420p", "-c:a", "libopus", "-b:a", "128k")); break;
                            case "MP3": c = L("-map", "0:a:0", "-vn", "-c:a", "libmp3lame", "-q:a", "0"); break;
                            case "WAV": c = L("-map", "0:a:0", "-vn", "-c:a", "pcm_s16le"); break;
                            case "FLAC": c = L("-map", "0:a:0", "-vn", "-c:a", "flac"); break;
                            case "M4A": c = L("-map", "0:a:0", "-vn", "-c:a", "aac", "-b:a", "256k"); break;
                            case "OGG": c = L("-map", "0:a:0", "-vn", "-c:a", "libopus", "-b:a", "160k"); break;
                            case "PNG": c = L("-frames:v", "1"); break;
                            case "JPG": c = L("-frames:v", "1", "-q:v", "2"); break;
                            case "WEBP": c = L("-frames:v", "1", "-c:v", "libwebp", "-quality", "90"); break;
                            case "ICO": c = L("-frames:v", "1", "-vf", "scale=256:256:force_original_aspect_ratio=decrease"); break;
                            default: c = L("-frames:v", "1"); break;   // BMP
                        }
                        if (new[] { "MP3", "WAV", "FLAC", "M4A", "OGG" }.Contains(f) && i.ACod == "") { Log("Este vídeo no tiene sonido: no hay audio que sacar.", "rojo"); return false; }
                        if (new[] { "MP4", "MOV", "MKV" }.Contains(f) && c.Contains("copy")) Log("se copia tal cual (sin recodificar): será casi instantáneo", "gris");
                        pasos.Add(J(bas, L("-i", entrada), c, L(sal)));
                        break;
                    }
                case "recortar":
                    {
                        var tr = Trozo(); if (tr == null) return false;
                        dur = tr[1] - tr[0]; que = "RECORTANDO";
                        var ini = L("-ss", Par(tr[0]), "-i", entrada, "-t", Par(dur));
                        if (i.Tipo == "video")
                        {
                            sal = SalidaNombre("mp4");
                            var a = i.ACod != "" ? L("-map", "0:a:0", "-c:a", "aac", "-b:a", "192k") : L("-an");
                            pasos.Add(J(bas, ini, L("-map", "0:v:0", "-c:v", "libx264", "-preset", "veryfast", "-crf", "18", "-pix_fmt", "yuv420p", "-vf", par), a, L("-movflags", "+faststart", sal)));
                        }
                        else
                        {
                            var ext = Path.GetExtension(entrada).ToLowerInvariant().TrimStart('.');
                            string[] c;
                            switch (ext)
                            {
                                case "wav": c = L("-c:a", "pcm_s16le"); break;
                                case "flac": c = L("-c:a", "flac"); break;
                                case "m4a": c = L("-c:a", "aac", "-b:a", "256k"); break;
                                case "ogg": case "opus": c = L("-c:a", "libopus", "-b:a", "160k"); break;
                                default: ext = "mp3"; c = L("-c:a", "libmp3lame", "-q:a", "0"); break;
                            }
                            sal = SalidaNombre(ext);
                            pasos.Add(J(bas, ini, L("-map", "0:a:0", "-vn"), c, L(sal)));
                        }
                        Log($"trozo: {Util.Reloj(tr[0])} → {Util.Reloj(tr[1])} ({Util.Reloj(dur)})", "gris");
                        break;
                    }
                case "gif":
                    {
                        var tr = Trozo(); if (tr == null) return false;
                        if (tHasta.Text.Trim() == "" && tr[1] - tr[0] > 10) { tr[1] = tr[0] + 10; Log("sin HASTA: GIF de 10 segundos (pon HASTA para otro trozo)", "gris"); }
                        dur = tr[1] - tr[0];
                        if (dur > 30) Log("Un GIF de más de 30 s va a pesar muchísimo. Mejor un trozo más corto.", "gris");
                        if (!Gifs.TryGetValue(App.Aj.TalGif ?? "", out var g)) g = Gifs["normal"];
                        int ancho = Math.Min(g[0], Math.Max(16, i.W));
                        var vf = $"fps={g[1]},scale={ancho}:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle";
                        sal = SalidaNombre("gif"); que = "CREANDO GIF";
                        pasos.Add(J(bas, L("-ss", Par(tr[0]), "-t", Par(dur), "-i", entrada, "-vf", vf, "-loop", "0", sal)));
                        Log($"GIF {ancho}px a {g[1]} fps, {Util.Reloj(dur)}", "gris");
                        break;
                    }
                case "zip":
                    {
                        var fmt = App.Aj.TalZip == "7z" ? "7z" : "zip";
                        sal = SalidaNombre(fmt); dur = 0; t.Exe = Siete.Exe; t.Siete = true;
                        var a = new List<string> { "a", "-t" + fmt, sal, entrada, "-y", "-bsp1", "-bso0" };
                        var clave = tClave.Text;
                        if (clave != "") { a.Add("-p" + clave); a.Add(fmt == "7z" ? "-mhe=on" : "-mem=AES256"); }
                        int tr = App.Aj.TalTrozo; if (tr > 0) a.Add("-v" + tr + "m");
                        que = $"CREANDO {fmt.ToUpperInvariant()}" + (tr > 0 ? $" EN TROZOS DE {tr} MB" : "");
                        pasos.Add(a.ToArray());
                        if (clave != "") Log(fmt == "7z" ? "con contraseña (también se esconden los nombres de dentro)" : "con contraseña (AES-256; los nombres de dentro se ven)", "gris");
                        break;
                    }
                case "extraer":
                    {
                        sal = CarpetaLibre(); dur = 0; t.Exe = Siete.Exe; t.Siete = true; que = "EXTRAYENDO";
                        // -p siempre: sin contraseña escrita, 7-Zip no se queda esperando a que la escribas (falla y se avisa)
                        pasos.Add(L("x", entrada, "-o" + sal, "-y", "-bsp1", "-bso0", "-p" + tClave.Text));
                        break;
                    }
                case "fondo":
                    {
                        IaEscribir();
                        sal = SalidaNombre("png"); que = "QUITANDO EL FONDO (IA)"; dur = 0;
                        t.Exe = IaPython();
                        pasos.Add(L(Path.Combine(IaDir, "c00lgui_ia.py"), "fondo", Path.Combine(IaDir, "modelos", IaKits["fondo"].Modelos[0].Archivo), entrada, sal));
                        break;
                    }
            }
            if (pasos.Count == 0) return false;
            t.Pasos = pasos; t.PasoI = 0; t.DurSal = dur; t.Salida = sal; t.Que = que; aMedias = true;
            return true;
        }

        // ---------- ffmpeg en marcha ----------
        static void LanzarPaso()
        {
            var t = tal;
            var psi = new ProcessStartInfo(t.Exe, Util.Args(t.Pasos[t.PasoI]))
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            if (t.PaseLog != "") psi.WorkingDirectory = Path.GetTempPath();
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            var p = Process.Start(psi);
            t.Proc = p; t.TErr = p.StandardError.ReadLineAsync();
            // 7-Zip escribe el % con retrocesos, sin saltos de línea: se lee por trozos
            if (t.Siete) { t.TOut = null; t.Buf = new char[4096]; t.TBuf = p.StandardOutput.ReadAsync(t.Buf, 0, t.Buf.Length); }
            else { t.TBuf = null; t.TOut = p.StandardOutput.ReadLineAsync(); }
            t.PctPaso = 0;
        }
        static string Resultado(Task<string> x) { try { return x.Result; } catch { return null; } }
        // lee lo que haya escrito el proceso; true = ha terminado
        static bool Leer()
        {
            var t = tal;
            for (int n = 0; n < 300; n++)
            {
                bool hubo = false;
                if (t.TOut != null && t.TOut.IsCompleted)
                {
                    var l = Resultado(t.TOut);
                    if (l == null) t.TOut = null;
                    else
                    {
                        Match m;
                        if ((m = Regex.Match(l, @"^out_time_(us|ms)=(\d+)")).Success) { if (t.DurSal > 0) t.PctPaso = Math.Min(1.0, double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) / 1000000.0 / t.DurSal); }
                        else if (l.StartsWith("C00LPCT|")) t.PctPaso = Math.Max(0.0, Math.Min(1.0, Util.Num(l.Substring(8))));
                        else if ((m = Regex.Match(l, @"^C00LIA\|([^|]*)\|(.*)$")).Success) { t.PctPaso = Math.Max(0.0, Math.Min(1.0, Util.Num(m.Groups[1].Value))); t.Detalle = m.Groups[2].Value; }
                        else if (l.StartsWith("C00LLOG|")) Log(l.Substring(8), "gris");
                        else if (l.StartsWith("C00LINFO|")) Log(l.Substring(9), "gris");
                        t.TOut = t.Proc.StandardOutput.ReadLineAsync(); hubo = true;
                    }
                }
                if (t.TBuf != null && t.TBuf.IsCompleted)
                {
                    int k; try { k = t.TBuf.Result; } catch { k = 0; }
                    if (k <= 0) t.TBuf = null;
                    else
                    {
                        var ms = Regex.Matches(new string(t.Buf, 0, k), @"(\d+)%");
                        if (ms.Count > 0) t.PctPaso = Math.Min(1.0, int.Parse(ms[ms.Count - 1].Groups[1].Value) / 100.0);
                        t.TBuf = t.Proc.StandardOutput.ReadAsync(t.Buf, 0, t.Buf.Length); hubo = true;
                    }
                }
                if (t.TErr != null && t.TErr.IsCompleted)
                {
                    var l = Resultado(t.TErr);
                    if (l == null) t.TErr = null;
                    else { if (l.Trim() != "") t.Errores.Add(l.Trim()); t.TErr = t.Proc.StandardError.ReadLineAsync(); hubo = true; }
                }
                if (!hubo) break;
            }
            t.Pct = (t.PasoI + t.PctPaso) / Math.Max(1, t.Pasos.Count);
            return t.TOut == null && t.TBuf == null && t.TErr == null && t.Proc.HasExited;
        }
        static void Go()
        {
            var t = tal; if (t == null) return;
            if (t.Trabajo != null) { Parar(); return; }
            if (t.Leyendo) return;
            var modoGo = App.Aj.TalModo;
            bool siete = modoGo == "zip" || modoGo == "extraer";
            if (!siete && (Motor.Ff == "" || Motor.Fp == ""))
            {
                Log("El taller usa ffmpeg, el motor del descargador. Te abro el descargador: dale a INSTALAR/COMPLETAR MOTOR.", "rojo");
                Descargador.Mostrar(); return;
            }
            if (t.Info == null) { Elegir(); return; }
            if (!File.Exists(t.Archivo) && !Directory.Exists(t.Archivo)) { Log("El archivo ya no está ahí.", "rojo"); return; }
            if (siete && Siete.Exe == "") { InstalarSiete(); return; }
            if (App.Aj.TalModo == "fondo" && !IaLista("fondo")) { InstalarIa("fondo"); return; }
            t.PaseLog = ""; t.Errores = new List<string>(); t.Error = "";
            if (!Preparar()) { Glitch(300); return; }
            t.Trabajo = siete ? "7zip" : "ffmpeg"; t.Fase = ""; t.Pct = 0; t.Inicio = App.Ahora;
            Log($"{t.Que}... → {Path.GetFileName(t.Salida)}");
            try { LanzarPaso(); }
            catch (Exception ex) { Fallo("No se ha podido arrancar: " + ex.Message); return; }
            PintarEstado(); Reloj().Start();
        }
        static void LimpiarPase()
        {
            var l = tal.PaseLog; if (l == "") return;
            foreach (var e in new[] { "-0.log", "-0.log.mbtree", "-0.log.temp", "-0.log.mbtree.temp" }) { try { if (File.Exists(l + e)) File.Delete(l + e); } catch { } }
        }
        // solo mientras se está haciendo: si algo fallaba DESPUÉS de acabar (o al instalar la IA más tarde) se borraba el archivo ya terminado
        static bool aMedias;
        static void BorrarSalida()
        {
            var s = tal.Salida; if (s == "" || !aMedias) return; aMedias = false;
            try
            {
                if (File.Exists(s)) File.Delete(s);
                // trozos (nombre.zip.001...) y la carpeta de EXTRAER (era nueva: la ha creado el taller)
                for (int n = 1; n < 1000 && File.Exists($"{s}.{n:000}"); n++) File.Delete($"{s}.{n:000}");
                if (tal.Siete && Directory.Exists(s)) Directory.Delete(s, true);
            }
            catch { }
        }
        static void Parar()
        {
            var t = tal; if (t == null || t.Trabajo == null) return;
            try
            {
                if (t.Proc != null && !t.Proc.HasExited)
                {
                    if (t.Instalando != null)
                    {
                        using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", $"/T /F /PID {t.Proc.Id}") { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit(5000);
                    }
                    else t.Proc.Kill();
                    t.Proc.WaitForExit(3000);
                }
            }
            catch { }
            t.Proc = null; t.TOut = null; t.TErr = null; t.Trabajo = null; t.Fase = "cancelado"; t.Instalando = null;
            BorrarSalida(); LimpiarPase();
            Log("cancelado.", "rojo"); PintarEstado();
        }
        static void Fallo(string texto)
        {
            var t = tal; if (t == null) return;
            try { if (t.Proc != null && !t.Proc.HasExited) { t.Proc.Kill(); t.Proc.WaitForExit(2000); } } catch { }
            t.Proc = null; t.TOut = null; t.TErr = null; t.Trabajo = null; t.Fase = "error"; t.Error = texto; t.Instalando = null;
            BorrarSalida(); LimpiarPase();
            Log(texto, "rojo"); PintarEstado(); Glitch(500);
        }
        static void FinPaso()
        {
            var t = tal;
            int cod = t.Proc.ExitCode; t.Proc.Dispose(); t.Proc = null;
            if (t.Instalando != null)
            {
                var kit = t.Instalando; t.Instalando = null;
                if (cod == 0) IaRota = false;   // el instalador la prueba antes de darla por buena
                if (cod != 0 || !IaLista(kit))
                {
                    UltimoErrorKit = ExplicarIa(t.Errores);
                    foreach (var l in t.Errores.Skip(Math.Max(0, t.Errores.Count - 4))) Log("   " + l, "gris");
                    Fallo("No se ha podido instalar la IA: " + UltimoErrorKit + " Vuelve a pulsar para reintentar."); return;
                }
                t.Trabajo = null; t.Detalle = "";
                Log($"IA instalada en {Math.Round((App.Ahora - t.Inicio) / 1000.0)} s. Ya no hará falta más.", "oscuro");
                if (iaSolo) { iaSolo = false; PintarEstado(); return; }
                Go(); return;
            }
            bool bien = t.Siete ? (cod == 0 || cod == 1) && Existe(t.Salida) : cod == 0 && (t.PasoI + 1 < t.Pasos.Count || File.Exists(t.Salida));
            if (!bien)
            {
                foreach (var l in t.Errores.Skip(Math.Max(0, t.Errores.Count - 3))) Log("   " + l, "gris");
                if (t.Siete && t.Errores.Any(l => l.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0))
                    Fallo(tClave.Text == "" ? "Este comprimido tiene contraseña. Escríbela en CLAVE y vuelve a pulsar." : "La contraseña no es correcta.");
                else Fallo(t.Siete ? "7-Zip no ha podido con este archivo (mira las líneas grises)." : "ffmpeg no ha podido con este archivo (mira las líneas grises).");
                return;
            }
            t.PasoI++;
            if (t.PasoI < t.Pasos.Count) { Log("primera pasada hecha, ahora la buena...", "gris"); LanzarPaso(); return; }
            // terminado
            aMedias = false; t.Trabajo = null; t.Fase = "listo"; t.Pct = 1.0; t.Ultimo = t.Salida;
            LimpiarPase();
            long antes = t.Info.Tam;
            double seg = (App.Ahora - t.Inicio) / 1000.0;
            long tam;
            if (Directory.Exists(t.Salida)) tam = TamCarpeta(t.Salida);
            else if (File.Exists(t.Salida)) tam = new FileInfo(t.Salida).Length;
            else
            {
                // en trozos: nombre.zip.001, .002...
                int partes = 0; tam = 0;
                for (int n = 1; n < 1000 && File.Exists($"{t.Salida}.{n:000}"); n++) { partes++; tam += new FileInfo($"{t.Salida}.{n:000}").Length; }
                t.Ultimo = t.Salida + ".001";
                Log($"{partes} trozos: para abrirlo, hay que tenerlos todos juntos y abrir el .001", "oscuro");
            }
            Log(string.Format("hecho en {0:0.0} s: {1}  ({2})", seg, Path.GetFileName(t.Salida), Util.Tam(tam)));
            if (App.Aj.TalModo == "zip" && antes > 0 && tam > 0) Log(string.Format("antes {0}  →  ahora {1}", Util.Tam(antes), Util.Tam(tam)), "oscuro");
            if (App.Aj.TalModo == "comprimir" && antes > 0) Log(string.Format("antes {0}  →  ahora {1}  (−{2:0} %)", Util.Tam(antes), Util.Tam(tam), 100 - 100.0 * tam / antes), "oscuro");
            if (App.Aj.TalModo == "gif" && tam > 20000000) Log("Pesa más de 20 MB: para Discord gratis prueba LIGERO o un trozo más corto.", "gris");
            PintarEstado(); Glitch(700);
            Gratis.Avisar(App.Aj.TalModo == "extraer" ? "Extraído en la carpeta " + Path.GetFileName(t.Salida) : "Listo: " + Path.GetFileName(t.Salida));
        }
        static void Tick()
        {
            var t = tal; if (t == null) { timer.Stop(); return; }
            if (t.Trabajo != null && t.Proc != null) { if (Leer()) FinPaso(); }
            int ahora = App.Ahora;
            bool vivo = vTal != null && !vTal.IsDisposed && vTal.Visible;
            if (vivo)
            {
                if (ahora < t.GlitchHasta || t.GlitchAntes) vTal.Invalidate(new Rectangle(0, 0, vTal.Width, (int)(46 * App.K)));
                t.GlitchAntes = ahora < t.GlitchHasta;
                if (t.Trabajo != null) barra?.Invalidate();
            }
            if (t.Trabajo == null && ahora >= t.GlitchHasta && !t.GlitchAntes) timer.Stop();
        }

        // ---------- IA del taller (quitar fondos) ----------
        // Python propio del panel en herramientas\ia. La primera vez, InstalarIa lanza el instalador (PowerShell sin ventana) que baja
        // uv (comprobando su SHA-256), con él Python 3.12 y los paquetes del kit, y los modelos (MD5). Deja herramientas\ia\<kit>.ok.
        // El trabajo lo hace c00lgui_ia.py (el mismo que escribe c00lgui): C00LPCT|pct y C00LINFO|texto. El instalador: C00LIA|pct|texto y C00LLOG|texto.
        class IaModelo { public string Archivo, Md5, Url; public int Mb; }
        class IaKit { public string Nombre, Paquetes; public int Mb; public IaModelo[] Modelos; }
        static readonly Dictionary<string, IaKit> IaKits = new Dictionary<string, IaKit>
        {
            ["fondo"] = new IaKit
            {
                Nombre = "quitar fondos", Paquetes = "onnxruntime-directml numpy pillow", Mb = 320,
                Modelos = new[] { new IaModelo { Archivo = "birefnet-lite.onnx", Mb = 224, Md5 = "4fab47adc4ff364be1713e97b7e66334", Url = "https://github.com/danielgatis/rembg/releases/download/v0.0.0/BiRefNet-general-bb_swin_v1_tiny-epoch_232.onnx" } }
            },
            // separar voz y música (editor): Kim_Vocal_2 de UVR (MDX-Net)
            ["voz"] = new IaKit
            {
                Nombre = "separar voces", Paquetes = "onnxruntime-directml numpy", Mb = 140,
                Modelos = new[] { new IaModelo { Archivo = "Kim_Vocal_2.onnx", Mb = 64, Md5 = "fa29b9d118ba4ad14a000254a60114b8", Url = "https://github.com/TRvlvr/model_repo/releases/download/all_public_uvr_models/Kim_Vocal_2.onnx" } }
            },
        };
        static string IaDir => Path.Combine(Motor.Dir, "ia");
        /// el Python de la IA está pero no arranca (lo apunta Extensiones al probarlo): cuenta como sin instalar, y al instalar se repara
        internal static bool IaRota;
        internal static string IaPython()
        {
            var p = Path.Combine(IaDir, @"venv\Scripts\python.exe"); if (!File.Exists(p)) return "";
            // venv\pyvenv.cfg apunta a la carpeta del Python con la ruta entera: si se mueve o se copia la carpeta del panel, la IA
            // salía como instalada y no arrancaba. Se corrige la ruta y ya está, no hay que bajar nada.
            try
            {
                var cfg = Path.Combine(IaDir, @"venv\pyvenv.cfg"); if (!File.Exists(cfg)) return "";
                var l = File.ReadAllLines(cfg); int i = Array.FindIndex(l, x => Regex.IsMatch(x, @"^\s*home\s*=")); if (i < 0) return "";
                var casa = l[i].Substring(l[i].IndexOf('=') + 1).Trim();
                bool suya = casa.StartsWith(Path.Combine(IaDir, "python"), StringComparison.OrdinalIgnoreCase);
                if (suya && File.Exists(Path.Combine(casa, "python.exe"))) return p;
                var bases = Path.Combine(IaDir, "python");
                var nueva = Directory.Exists(bases) ? Directory.GetDirectories(bases).OrderByDescending(x => x.Length).FirstOrDefault(x => File.Exists(Path.Combine(x, "python.exe"))) : null;
                if (nueva == null) return File.Exists(Path.Combine(casa, "python.exe")) ? p : "";
                // el python.exe que pone uv lleva la ruta vieja grabada dentro: se cambia por el lanzador normal de Python, que lee pyvenv.cfg
                foreach (var n in new[] { "python.exe", "pythonw.exe" })
                { var lanz = Path.Combine(nueva, @"Lib\venv\scripts\nt", n); if (File.Exists(lanz)) File.Copy(lanz, Path.Combine(IaDir, @"venv\Scripts", n), true); }
                l[i] = "home = " + nueva; File.WriteAllLines(cfg, l, new UTF8Encoding(false));
                return p;
            }
            catch (Exception ex) { App.Log("IA: ruta de Python", ex); return p; }
        }
        static bool IaLista(string kit)
        {
            if (IaRota || IaPython() == "" || !File.Exists(Path.Combine(IaDir, kit + ".ok"))) return false;
            foreach (var m in IaKits[kit].Modelos) if (!File.Exists(Path.Combine(IaDir, "modelos", m.Archivo))) return false;
            return true;
        }
        static string IaInstaladorRuta => Path.Combine(Path.GetTempPath(), "exe_ia_instalar.ps1");
        static void IaEscribir()
        {
            Directory.CreateDirectory(IaDir);
            File.WriteAllText(IaInstaladorRuta, IaInstalador.Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(true));
            // el trabajador es el mismo que escribe c00lgui: solo se escribe si cambia (así no se toca el de c00lgui si ya está)
            var py = Path.Combine(IaDir, "c00lgui_ia.py"); var txt = IaTrabajador.Replace("\r\n", "\n").Replace("\n", "\r\n");
            string hay = null; try { if (File.Exists(py)) hay = File.ReadAllText(py, Encoding.UTF8); } catch { }
            if (hay == null || hay.Replace("\r\n", "\n") != txt.Replace("\r\n", "\n")) File.WriteAllText(py, txt, new UTF8Encoding(false));
        }
        // desde Ajustes > Descargas: abre el taller y solo instala (al acabar no se pone a trabajar)
        static bool iaSolo;
        // sin ventana: el progreso se ve en Ajustes > Descargas
        public static void InstalarKit(string kit, bool ventana = true)
        {
            if (ventana) Mostrar(); else tal ??= new Estado();
            if (Trabajando) { Log("Espera a que termine lo que está haciendo (o dale a CANCELAR).", "rojo"); return; }
            InstalarIa(kit, true);
        }
        internal static void CancelarKit() { if (InstalandoKit != null) Parar(); }
        internal static double AvanceKit => tal?.Pct ?? 0;
        internal static string DetalleKit => tal?.Detalle ?? "";
        /// por qué ha fallado la última instalación de la IA ("" = no ha fallado)
        internal static string UltimoErrorKit { get; private set; } = "";
        /// de lo que ha escrito el instalador, la línea que explica el fallo, en cristiano
        internal static string ExplicarIa(IEnumerable<string> errores)
        {
            var todo = errores.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            if (todo.Count == 0) return "el instalador se ha cerrado sin decir por qué (¿el antivirus?).";
            var junto = string.Join(" ", todo); var claro = Red.Explicar(junto);
            if (claro != junto.Trim()) return claro;
            var ult = todo.LastOrDefault(x => x.StartsWith("ERROR: ")) ?? todo.Last();
            return ult.StartsWith("ERROR: ") ? ult.Substring(7) : ult;
        }
        internal static bool KitListo(string kit) => IaLista(kit);
        /// quitar el fondo sin abrir el Taller («Haz tu skin»). Con KitListo("fondo")
        internal static async System.Threading.Tasks.Task<bool> SinFondo(string ent, string sal)
        {
            IaEscribir(); string ult = ""; using (var fin = new System.Threading.CancellationTokenSource(180000)) { var (cod, _) = await Piezas.Correr(IaPython(), new[] { "-B", Path.Combine(IaDir, "c00lgui_ia.py"), "fondo", Path.Combine(IaDir, "modelos", IaKits["fondo"].Modelos[0].Archivo), ent, sal }, IaDir, l => ult = l, fin.Token); if (cod != 0) App.Log("sin fondo", new Exception(cod + " " + ult)); return cod == 0 && File.Exists(sal); }
        }
        internal static string InstalandoKit => tal?.Trabajo != null ? tal.Instalando : null;
        internal static string[] KitModelos(string kit) => IaKits[kit].Modelos.Select(m => m.Archivo).ToArray();
        internal static int KitMb(string kit) => IaKits[kit].Mb + IaKits[kit].Modelos.Sum(m => m.Mb);
        static void InstalarIa(string kit, bool solo = false)
        {
            iaSolo = solo; UltimoErrorKit = "";
            var t = tal; var k = IaKits[kit];
            if (EdiIa.Instalando) { UltimoErrorKit = "el Editor ya está instalando la IA. Espera a que acabe."; Log(UltimoErrorKit, "rojo"); return; }
            try { IaEscribir(); }
            catch (Exception ex) { UltimoErrorKit = Red.Explicar(ex); Fallo("No se ha podido preparar la carpeta de la IA: " + UltimoErrorKit); return; }
            var mods = string.Join(";", k.Modelos.Select(m => $"{m.Url}|{m.Md5}|{m.Archivo}|{m.Mb}"));
            t.Exe = Path.Combine(Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows", @"System32\WindowsPowerShell\v1.0\powershell.exe");
            t.Pasos = new List<string[]> { L("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", IaInstaladorRuta, "-Dir", IaDir, "-Paquetes", k.Paquetes, "-Modelos", mods, "-Marca", kit + ".ok") };
            t.PasoI = 0; t.DurSal = 0; t.Salida = ""; t.PaseLog = ""; t.Errores = new List<string>(); t.Error = ""; t.Detalle = "";
            t.Que = $"INSTALANDO IA ({k.Nombre.ToUpperInvariant()})"; t.Instalando = kit;
            t.Trabajo = "ia"; t.Fase = ""; t.Pct = 0; t.Inicio = App.Ahora;
            Log($"Primera vez: se instala la IA para {k.Nombre} (~{k.Mb} MB, en herramientas\\ia). Solo hace falta una vez.", "oscuro");
            try { LanzarPaso(); }
            catch (Exception ex) { UltimoErrorKit = Red.Explicar(ex); Fallo("No se ha podido arrancar: " + ex.Message); return; }
            PintarEstado(); Reloj().Start();
        }

        // ---------- ventana ----------
        static void PintarEstado()
        {
            if (vTal == null || vTal.IsDisposed) return;
            var aj = App.Aj;
            if (aj.TalModo == "recortar") aj.TalModo = "convertir";   // (antes había RECORTAR; ahora está en el editor)
            var t = tal; var i = t.Info; var modo = aj.TalModo ?? "";
            var tipo = i?.Tipo ?? "";
            foreach (var b in btnModo)
            {
                bool no = (tipo == "imagen" && b.Name != "convertir" && b.Name != "fondo" && b.Name != "zip") || ((tipo == "video" || tipo == "audio") && b.Name == "fondo") || (tipo == "audio" && b.Name == "gif")
                    || (tipo == "comprimido" && b.Name != "extraer") || ((tipo == "carpeta" || tipo == "archivo") && b.Name != "zip") || (tipo != "" && tipo != "comprimido" && b.Name == "extraer");
                HBoton.Marcar(b, b.Name == modo, no);
            }
            // opciones de cada herramienta
            foreach (var b in btnTam) { b.Visible = modo == "comprimir"; HBoton.Marcar(b, int.Parse(b.Name) == aj.TalTam); }
            var fmts = Formatos.ContainsKey(tipo) ? Formatos[tipo] : Formatos["video"];
            for (int n = 0; n < btnFmt.Count; n++)
            {
                var b = btnFmt[n];
                b.Visible = modo == "convertir" && n < fmts.Length;
                if (n < fmts.Length) { b.Text = fmts[n]; HBoton.Marcar(b, fmts[n] == t.Fmt); }
            }
            bool trozo = modo == "recortar" || modo == "gif";
            marcoDesde.Visible = trozo; marcoHasta.Visible = trozo;
            foreach (var b in btnGif) { b.Visible = modo == "gif"; HBoton.Marcar(b, b.Name == aj.TalGif); }
            foreach (var b in btnZip) { b.Visible = modo == "zip"; HBoton.Marcar(b, b.Name == aj.TalZip); }
            foreach (var b in btnTrozo) { b.Visible = modo == "zip"; HBoton.Marcar(b, int.Parse(b.Name) == aj.TalTrozo); }
            marcoClave.Visible = modo == "zip" || modo == "extraer";
            bool siete = modo == "zip" || modo == "extraer";
            var g = btnGo;
            if (t.Trabajo != null) g.Text = "CANCELAR";
            else if (Motor.Ff == "" && !siete) g.Text = "INSTALAR FFMPEG (DESCARGADOR)";
            else if (i == null) g.Text = "ELEGIR ARCHIVO";
            else if (siete && Siete.Instalando) g.Text = "BAJANDO 7-ZIP...";
            else if (siete && Siete.Exe == "") g.Text = $"BAJAR 7-ZIP (~{Siete.Mb} MB) Y " + (modo == "zip" ? "COMPRIMIR" : "EXTRAER");
            else if (modo == "fondo" && !IaLista("fondo")) g.Text = $"INSTALAR IA Y QUITAR FONDO (~{IaKits["fondo"].Mb} MB)";
            else g.Text = modo switch { "comprimir" => $"COMPRIMIR A {aj.TalTam} MB", "convertir" => "CONVERTIR A " + t.Fmt, "recortar" => "RECORTAR", "fondo" => "QUITAR FONDO",
                "zip" => $"CREAR {(aj.TalZip == "7z" ? "7Z" : "ZIP")}" + (aj.TalTrozo > 0 ? $" EN TROZOS DE {aj.TalTrozo} MB" : ""), "extraer" => "EXTRAER", _ => "CREAR GIF" };
            vTal.Invalidate(); barra?.Invalidate();
        }
        static void Modo(string m)
        {
            var i = tal.Info;
            // recortar ya no está aquí: EDITOR abre el editor de vídeo con el archivo del taller
            if (m == "editor")
            {
                
                EditorNuevo.Mostrar(i != null ? tal.Archivo : null); return;
            }
            if (i != null && i.Tipo == "comprimido" && m != "extraer") { Log("Esto es un comprimido: se puede EXTRAER.", "rojo"); return; }
            if (i != null && (i.Tipo == "carpeta" || i.Tipo == "archivo") && m != "zip") { Log("Con esto se puede hacer un ZIP / 7Z.", "rojo"); return; }
            if (i != null && i.Tipo != "comprimido" && m == "extraer") { Log("EXTRAER es para comprimidos: .zip, .rar, .7z...", "rojo"); return; }
            if (i != null && i.Tipo == "imagen" && m != "convertir" && m != "fondo" && m != "zip") { Log("Con imágenes se puede CONVERTIR, QUITAR FONDO o meterlas en un ZIP.", "rojo"); return; }
            if (i != null && i.Tipo != "imagen" && m == "fondo") { Log("Quitar el fondo es para imágenes.", "rojo"); return; }
            if (i != null && i.Tipo == "audio" && m == "gif") { Log("Un GIF necesita vídeo; esto es solo audio.", "rojo"); return; }
            App.Aj.TalModo = m; App.Aj.Guardar(); PintarEstado();
        }
        static void InstalarSiete()
        {
            Log($"Primera vez: bajo 7-Zip (~{Siete.Mb} MB, de su GitHub oficial) a herramientas\\7zip.", "oscuro");
            Siete.Instalar(s => Log(s, "gris"), ok =>
            {
                if (vTal == null || vTal.IsDisposed) return;
                if (ok) { Log("7-Zip listo.", "oscuro"); PintarEstado(); Go(); }
                else { Log(Siete.UltimoError + " Vuelve a pulsar para reintentar.", "rojo"); PintarEstado(); }
            });
            PintarEstado();
        }
        static void AbrirCarpeta()
        {
            var u = tal.Ultimo;
            if (u == "") u = tal.Archivo;
            try
            {
                if (u != "" && Directory.Exists(u)) Process.Start("explorer.exe", $"\"{u}\"");
                else if (u != "" && File.Exists(u)) Process.Start("explorer.exe", $"/select,\"{u}\"");
                else Process.Start("explorer.exe", $"\"{Util.Carpeta()}\"");
            }
            catch (Exception ex) { App.Log("Taller carpeta", ex); }
        }
        static (Control marco, TextBox tb) Caja(int x, int y, int w)
        {
            var marco = new Panel { BackColor = Tema.TC(255), Location = new Point(x, y), Size = new Size(w, 28) };
            var dentro = new Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(w - 2, 26) };
            var tb = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(7, 5), Size = new Size(w - 16, 18) };
            tb.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Go(); } };
            dentro.Controls.Add(tb); marco.Controls.Add(dentro);
            return (marco, tb);
        }

        public static void Mostrar(string ruta = null)
        {
            try { MostrarVentana(); if (!string.IsNullOrEmpty(ruta)) AbrirArchivo(ruta); }
            catch (Exception ex) { App.Log("Taller.Mostrar", ex); }
        }
        static void MostrarVentana()
        {
            tal ??= new Estado();
            if (vTal != null && !vTal.IsDisposed) { vTal.Show(); VentanaHerr.AlaVista(vTal); vTal.Activate(); PintarEstado(); Glitch(400); return; }
            saliendo = false;
            btnModo.Clear(); btnTam.Clear(); btnFmt.Clear(); btnGif.Clear(); btnZip.Clear(); btnTrozo.Clear();
            var f = new Form
            {
                Text = "c00lgui file w0rkshop", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), KeyPreview = true, AllowDrop = true,
                ClientSize = new Size(W, H), TopMost = App.Aj.Encima
            };
            if (App.Panel != null && !App.Panel.IsDisposed) f.Owner = App.Panel;
            G.DobleBuffer(f);

            var cerrar = HBoton.Nuevo("X", W - 40, 10, 28, 28, () => vTal.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            // archivo
            var arc = new Label
            {
                AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.F, ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Consolas", 9.5), Location = new Point(84, 56), Size = new Size(370, 30),
                Text = "  (arrastra aquí un archivo)", Cursor = Cursors.Hand, UseMnemonic = false
            };
            arc.Click += (s, e) => Elegir();
            lArchivo = arc;
            var bEle = HBoton.Nuevo("ELEGIR", 460, 56, 84, 30, Elegir);
            // herramientas
            int xs = 84;
            foreach (var (id, txt) in new[] { ("comprimir", "COMPRIMIR"), ("convertir", "CONVERTIR"), ("editor", "EDITOR ▶"), ("gif", "GIF") })
            {
                var b = HBoton.Nuevo(txt, xs, 116, 110, 30, () => Modo(id), 9.5); b.Name = id;
                btnModo.Add(b); xs += 116;
            }
            xs = 84;
            foreach (var (id, txt) in new[] { ("fondo", "SIN FONDO"), ("zip", "ZIP / 7Z"), ("extraer", "EXTRAER") })
            {
                var b = HBoton.Nuevo(txt, xs, 150, 110, 30, () => Modo(id), 9.5); b.Name = id;
                btnModo.Add(b); xs += 116;
            }
            // opciones: tamaño (comprimir), formato (convertir), trozo (recortar y GIF), calidad (GIF)
            xs = 84;
            foreach (var mb in new[] { 10, 20, 50, 100 })
            {
                var b = HBoton.Nuevo(mb + " MB", xs, 192, 66, 28, () => { App.Aj.TalTam = mb; App.Aj.Guardar(); PintarEstado(); }); b.Name = mb.ToString();
                btnTam.Add(b); xs += 72;
            }
            xs = 84;
            for (int n = 0; n < 6; n++)
            {
                int k = n;
                var b = HBoton.Nuevo("MP4", xs, 192, 70, 28, () => { tal.Fmt = btnFmt[k].Text; PintarEstado(); });
                btnFmt.Add(b); xs += 76;
            }
            var c1 = Caja(84, 192, 90); marcoDesde = c1.marco; tDesde = c1.tb;
            var c2 = Caja(204, 192, 90); marcoHasta = c2.marco; tHasta = c2.tb;
            xs = 84;
            foreach (var (id, txt) in new[] { ("ligero", "LIGERO"), ("normal", "NORMAL"), ("hd", "HD") })
            {
                var b = HBoton.Nuevo(txt, xs, 230, 84, 28, () => { App.Aj.TalGif = id; App.Aj.Guardar(); PintarEstado(); }); b.Name = id;
                btnGif.Add(b); xs += 90;
            }
            // ZIP / 7Z: formato y trozos; ZIP / 7Z y EXTRAER: contraseña
            xs = 84;
            foreach (var (id, txt) in new[] { ("zip", "ZIP"), ("7z", "7Z") })
            {
                var b = HBoton.Nuevo(txt, xs, 192, 56, 28, () => { App.Aj.TalZip = id; App.Aj.Guardar(); PintarEstado(); }); b.Name = id;
                btnZip.Add(b); xs += 62;
            }
            xs = 264;
            foreach (var mb in new[] { 0, 10, 25, 50, 100 })
            {
                var b = HBoton.Nuevo(mb == 0 ? "ENTERO" : mb.ToString(), xs, 192, mb == 0 ? 62 : 44, 28, () => { App.Aj.TalTrozo = mb; App.Aj.Guardar(); PintarEstado(); }); b.Name = mb.ToString();
                btnTrozo.Add(b); xs += (mb == 0 ? 62 : 44) + 5;
            }
            var c3 = Caja(84, 230, 200); marcoClave = c3.marco; tClave = c3.tb; tClave.UseSystemPasswordChar = true;
            // el botón grande
            btnGo = HBoton.Nuevo("ELEGIR ARCHIVO", 16, 270, 528, 44, Go, 14);
            btnGo.Font = G.Fnt("Arial Black", 14);
            // barra de progreso (dibujada)
            barra = new PictureBox { BackColor = Tema.F, Location = new Point(16, 324), Size = new Size(528, 46) };
            barra.Paint += (s, e) => { try { PintarBarra(e.Graphics); } catch (Exception ex) { App.Log("Taller barra", ex); } };
            // consola
            var mlog = new Panel { BackColor = Tema.TC(120), Location = new Point(16, 378), Size = new Size(528, 146) };
            var rt = new RichTextBox
            {
                ReadOnly = true, BorderStyle = BorderStyle.None, DetectUrls = false, BackColor = Tema.TC(8), ForeColor = G.C(235, 235, 235),
                Font = G.Fnt("Consolas", 8.5), ScrollBars = RichTextBoxScrollBars.Vertical, TabStop = false, Location = new Point(1, 1), Size = new Size(526, 144)
            };
            mlog.Controls.Add(rt); rtLog = rt;
            var bCar = HBoton.Nuevo("ABRIR CARPETA", 394, 540, 150, 26, AbrirCarpeta, 8);

            f.Controls.AddRange(new Control[] { cerrar, arc, bEle });
            f.Controls.AddRange(btnModo.ToArray()); f.Controls.AddRange(btnTam.ToArray()); f.Controls.AddRange(btnFmt.ToArray());
            f.Controls.AddRange(new[] { c1.marco, c2.marco, c3.marco }); f.Controls.AddRange(btnGif.ToArray()); f.Controls.AddRange(btnZip.ToArray()); f.Controls.AddRange(btnTrozo.ToArray());
            f.Controls.AddRange(new Control[] { btnGo, barra, mlog, bCar });
            // soltar un archivo en cualquier parte de la ventana
            DragEventHandler entra = (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragEventHandler suelta = (s, e) =>
            {
                try { if (e.Data.GetData(DataFormats.FileDrop) is string[] l && l.Length > 0) { vTal.Activate(); AbrirArchivo(l[0]); } }
                catch (Exception ex) { App.Log("Taller soltar", ex); }
            };
            foreach (var c in new Control[] { f }.Concat(f.Controls.Cast<Control>()).Concat(new Control[] { rt }))
            { c.AllowDrop = true; c.DragEnter += entra; c.DragDrop += suelta; }

            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("Taller pintar", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre is Point a && e.Button == MouseButtons.Left) { vTal.Left += e.X - a.X; vTal.Top += e.Y - a.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) vTal.Hide(); };
            // cerrar = esconder: el trabajo sigue (salvo al cerrar el panel: CerrarTodo)
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; vTal.Hide(); } };

            G.Escalar(f);
            // al lado del panel, donde quepa
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else { var wa = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2); }
            vTal = f;
            Herramientas.Registrar(f);
            f.Show();
            Log("c00lgui file w0rkshop v1", "rojo");
            Log("lo que otras webs te cobran, aquí gratis y sin subir nada.", "oscuro");
            if (Motor.Ff == "") Log("Falta ffmpeg (el motor del descargador). Pulsa el botón grande para instalarlo.", "rojo");
            else Log("Arrastra un vídeo, audio o imagen a esta ventana (o pulsa ELEGIR) y elige qué hacer.");
            Log("También: un .zip, .rar o .7z para EXTRAER, o cualquier archivo o carpeta para meterlo en un ZIP / 7Z.", "gris");
            if (tal.Archivo != "") arc.Text = "  " + Path.GetFileName(tal.Archivo);
            PintarEstado(); Glitch(600);
        }
        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var rojo = Tema.TC(255);
            Tema.Marco(g, W, H);
            using (var pen = new Pen(rojo, 2)) g.DrawRectangle(pen, 1, 1, W - 2, H - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, W - 12, 46); g.DrawLine(pen, 12, 532, W - 12, 532); }
            var t = tal;
            var nombre = "Taller"; var txt = nombre; int dx = 0;
            if (t != null && App.Ahora < t.GlitchHasta)
            {
                var ch = txt.ToCharArray(); const string raras = "#@$%01!?/\\";
                for (int n = 0; n < ch.Length; n++) if (App.Rnd.Next(4) == 0) ch[n] = raras[App.Rnd.Next(raras.Length)];
                txt = new string(ch); dx = App.Rnd.Next(-3, 4);
            }
            var (ft, ty) = Tema.FuenteNombre(g, nombre, W - 190);
            using (var sombra = new SolidBrush(Tema.TC(90)))
            using (var br = new SolidBrush(rojo))
            using (var os = new SolidBrush(Tema.TC(140)))
            using (var gris = new SolidBrush(G.C(110, 110, 110)))
            using (var claro = new SolidBrush(G.C(200, 200, 200)))
            using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold))
            using (var fp = G.FntP("Arial", 7.5))
            using (var fi = G.FntP("Consolas", 8.5))
            {
                g.DrawString(txt, ft, Tema.PincelSombra(sombra), 14 + 2 + dx, ty + 2);
                g.DrawString(txt, ft, Tema.PincelNombre(br), 14 + dx, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                var modo = App.Aj?.TalModo ?? "";
                g.DrawString("ARCHIVO", fe, br, 14, 63);
                g.DrawString("HACER", fe, br, 14, 124); g.DrawString("MÁS", fe, br, 14, 158);
                if (t?.Info != null) g.DrawString(TextoInfo(), fi, claro, 86, 93);
                else g.DrawString("vídeo, audio, imagen, comprimido o carpeta · nunca se toca el original", fp, gris, 86, 94);
                switch (modo)
                {
                    case "comprimir":
                        g.DrawString("TAMAÑO", fe, br, 14, 199);
                        g.DrawString("Discord gratis: 20 MB", fp, gris, 376, 194); g.DrawString("sale en MP4", fp, gris, 376, 207);
                        break;
                    case "convertir":
                        g.DrawString("A", fe, br, 14, 199);
                        g.DrawString("a MP4/MKV/MOV se copia sin recodificar si se puede (al instante)", fp, gris, 86, 230);
                        break;
                    case "recortar":
                    case "gif":
                        g.DrawString("TROZO", fe, br, 14, 199);
                        g.DrawString("→", fe, br, 183, 198);
                        g.DrawString(modo == "gif" ? "min:seg · sin HASTA = 10 s" : "min:seg · vacío = desde el principio / hasta el final", fp, gris, 304, 200);
                        if (modo == "gif")
                        {
                            g.DrawString("CALIDAD", fe, br, 14, 237);
                            if (!Gifs.TryGetValue(App.Aj.TalGif ?? "", out var q)) q = Gifs["normal"];
                            g.DrawString($"{q[0]} px · {q[1]} fps", fp, gris, 356, 238);
                        }
                        break;
                    case "zip":
                        g.DrawString("FORMATO", fe, br, 14, 199); g.DrawString("TROZOS", fe, br, 210, 199); g.DrawString("MB", fe, br, 523, 199);
                        g.DrawString("CLAVE", fe, br, 14, 237);
                        g.DrawString("opcional · ZIP: se abre en todas partes · 7Z: pesa menos", fp, gris, 292, 238);
                        if (Siete.Exe == "") g.DrawString($"la primera vez se baja 7-Zip: ~{Siete.Mb} MB en herramientas\\7zip", fp, gris, 86, 258);
                        break;
                    case "extraer":
                        g.DrawString("SALE", fe, br, 14, 199);
                        g.DrawString("en una carpeta con su nombre, al lado del comprimido (.zip, .rar, .7z, .tar...)", fp, gris, 86, 200);
                        g.DrawString("CLAVE", fe, br, 14, 237);
                        g.DrawString("solo si el comprimido tiene contraseña", fp, gris, 292, 238);
                        if (Siete.Exe == "") g.DrawString($"la primera vez se baja 7-Zip: ~{Siete.Mb} MB en herramientas\\7zip", fp, gris, 86, 258);
                        break;
                    case "fondo":
                        g.DrawString("SALE", fe, br, 14, 199);
                        g.DrawString("un PNG con el fondo transparente (IA BiRefNet; va por la gráfica si puede)", fp, gris, 86, 200);
                        if (!IaLista("fondo")) g.DrawString($"la primera vez se instala la IA: ~{IaKits["fondo"].Mb} MB en herramientas\\ia (una sola vez)", fp, gris, 86, 216);
                        break;
                }
                g.DrawString(IaPython() != "" ? "motor: ffmpeg del descargador · IA en herramientas\\ia" : "motor: ffmpeg del descargador", fp, gris, 14, 546);
            }
        }
        static void PintarBarra(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var t = tal; if (t == null) return;
            const int w = 528;
            string estado;
            if (t.Trabajo != null) { estado = t.Que; if (t.Pasos.Count > 1) estado += $"  ·  PASADA {t.PasoI + 1}/{t.Pasos.Count}"; }
            else estado = t.Fase switch { "listo" => "COMPLETADO", "error" => "ERROR", "cancelado" => "CANCELADO", _ => "LISTO" };
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold))
            using (var rojo = new SolidBrush(Tema.TC(255)))
            using (var fb = G.FntP("Arial Black", 10))
            {
                g.DrawString(estado, fe, rojo, 0, 0);
                const int y = 18, h = 22;
                g.FillRectangle(Brushes.Black, 0, y, w, h);
                double pct = Math.Max(0.0, Math.Min(1.0, t.Pct));
                if (t.Fase == "listo" && t.Trabajo == null) pct = 1.0;
                if (pct > 0 && (t.Trabajo != null || t.Fase == "listo"))
                {
                    float ancho = (float)(w * pct);
                    using (var deg = new LinearGradientBrush(new RectangleF(0, y, Math.Max(1f, ancho), h), Tema.TC(110), Tema.TCL(20), LinearGradientMode.Horizontal))
                        g.FillRectangle(deg, 0f, y, ancho, h);
                }
                using (var pen = new Pen(Tema.TC(255), 1)) g.DrawRectangle(pen, 0, y, w - 1, h);
                var tp = t.Trabajo != null || t.Fase == "listo" ? (pct * 100).ToString("0") + "%" : "";
                if (tp != "")
                {
                    var sz = g.MeasureString(tp, fb);
                    g.DrawString(tp, fb, Brushes.Black, (w - sz.Width) / 2 + 1, y + (h - sz.Height) / 2 + 1);
                    g.DrawString(tp, fb, Brushes.White, (w - sz.Width) / 2, y + (h - sz.Height) / 2);
                }
                // a la derecha del estado: cuánto falta (si va lo bastante avanzado para calcularlo)
                string der = null;
                if (t.Trabajo != null && t.Detalle != "") der = t.Detalle;
                else if (t.Trabajo != null && pct > 0.03)
                {
                    double pasado = (App.Ahora - t.Inicio) / 1000.0;
                    der = "faltan " + Util.Reloj(Math.Max(0, pasado / pct - pasado));
                }
                if (der != null)
                    using (var fp = G.FntP("Consolas", 8.5)) using (var gris = new SolidBrush(G.C(200, 200, 200)))
                    { float wd = g.MeasureString(der, fp).Width; g.DrawString(der, fp, gris, w - wd, 1); }
            }
        }
        public static void CerrarTodo()
        {
            try { Parar(); } catch { }
            timer?.Stop();
            if (vTal != null && !vTal.IsDisposed) { saliendo = true; try { vTal.Close(); vTal.Dispose(); } catch { } }
        }

        // ---------- textos de la IA. El trabajador es el de c00lgui.ps1 tal cual; el instalador, no: reintenta si se corta, prueba lo que instala y repara ----------
        internal static readonly string IaInstalador = @"param($Dir, $Paquetes, $Modelos, $Marca)
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
function Dime($pct, $txt) { [Console]::Out.WriteLine('C00LIA|' + ([string][Math]::Round($pct, 3)).Replace(',', '.') + '|' + $txt); [Console]::Out.Flush() }
function Apunta($txt) { [Console]::Out.WriteLine('C00LLOG|' + $txt); [Console]::Out.Flush() }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
function Bajar($url, $dest, $p0, $p1, $txt) {
    for ($vez = 1; ; $vez++) {
        try { BajarUna $url $dest $p0 $p1 $txt; return }
        catch { if ($vez -ge 3) { throw }; Apunta ('se ha cortado (' + $_.Exception.Message + '): lo intento otra vez...'); Start-Sleep -Seconds (2 * $vez) }
    }
}
function Arranca($exe, $argumentos) {
    if (-not (Test-Path $exe)) { return $false }
    try { Correr $exe $argumentos $true; return $true } catch { return $false }
}
function BajarUna($url, $dest, $p0, $p1, $txt) {
    $req = [Net.HttpWebRequest]::Create($url); $req.UserAgent = 'c00lgui'; $req.AllowAutoRedirect = $true; $req.Timeout = 30000; $req.ReadWriteTimeout = 30000
    $res = $req.GetResponse(); $tot = $res.ContentLength
    $in = $res.GetResponseStream(); $out = [IO.File]::Create($dest)
    $buf = New-Object byte[] 262144; $got = 0; $ult = -1
    try {
        while (($n = $in.Read($buf, 0, $buf.Length)) -gt 0) {
            $out.Write($buf, 0, $n); $got += $n
            if ($tot -gt 0) { $q = [int](100 * $got / $tot); if ($q -ne $ult) { $ult = $q; Dime ($p0 + ($p1 - $p0) * $got / $tot) ('{0}  {1} / {2} MB' -f $txt, [int]($got / 1MB), [int]($tot / 1MB)) } }
        }
        if ($tot -gt 0 -and $got -ne $tot) { throw 'timed out: la descarga ha llegado incompleta' }
    } finally { $out.Close(); $in.Close(); $res.Close() }
}
function Correr($exe, $argumentos, $callado) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $exe; $psi.UseShellExecute = $false; $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
    $psi.Arguments = (@($argumentos | ForEach-Object { if ($_ -match '\s') { '""' + $_ + '""' } else { $_ } }) -join ' ')
    $p = [System.Diagnostics.Process]::Start($psi)
    $o = $p.StandardOutput.ReadToEndAsync(); $e = $p.StandardError.ReadToEnd(); $p.WaitForExit()
    if ($p.ExitCode -ne 0) { if (-not $callado) { foreach ($l in @(($o.Result + ""`n"" + $e) -split ""`r?`n"" | Where-Object { $_.Trim() } | Select-Object -Last 4)) { [Console]::Error.WriteLine($l) } }; throw ([IO.Path]::GetFileName($exe) + ' ha fallado') }
}
try {
    [void](New-Item -ItemType Directory -Force (Join-Path $Dir 'modelos'))
    $env:UV_PYTHON_INSTALL_DIR = Join-Path $Dir 'python'; $env:UV_CACHE_DIR = Join-Path $Dir 'cache'
    $env:UV_PYTHON_PREFERENCE = 'only-managed'; $env:UV_LINK_MODE = 'copy'; $env:UV_NO_CONFIG = '1'
    $uv = Join-Path $Dir 'uv.exe'
    if (Test-Path (Join-Path $Dir $Marca)) { Remove-Item (Join-Path $Dir $Marca) -Force }
    if (-not (Arranca $uv @('--version'))) {
        Apunta 'bajando uv (el instalador de Python) de GitHub...'
        $zip = Join-Path $Dir 'uv.zip'; $base = 'https://github.com/astral-sh/uv/releases/latest/download/uv-x86_64-pc-windows-msvc.zip'
        Bajar $base $zip 0 0.04 'bajando uv'
        $suma = ((New-Object Net.WebClient).DownloadString($base + '.sha256').Trim() -split '\s+')[0].ToLower()
        $hay = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
        if ($suma -ne $hay) { Remove-Item $zip; throw 'la huella de uv no coincide (descarga rota o manipulada)' }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $z = [IO.Compression.ZipFile]::OpenRead($zip)
        try { $en = $z.Entries | Where-Object { $_.Name -eq 'uv.exe' } | Select-Object -First 1; [IO.Compression.ZipFileExtensions]::ExtractToFile($en, $uv, $true) } finally { $z.Dispose() }
        Remove-Item $zip
        Apunta 'uv: huella SHA-256 correcta.'
    }
    $py = Join-Path $Dir 'venv\Scripts\python.exe'
    if (-not (Arranca $py @('-c', 'import sys'))) {
        if (Test-Path (Join-Path $Dir 'venv')) { Apunta 'el Python que había no arranca: lo hago de nuevo...'; Remove-Item (Join-Path $Dir 'venv') -Recurse -Force; Remove-Item (Join-Path $Dir '*.ok') -Force }
        Dime 0.05 'instalando Python 3.12 (solo para el panel)...'; Apunta 'instalando Python 3.12 (solo para el panel, en herramientas\ia)...'
        Correr $uv @('venv', (Join-Path $Dir 'venv'), '--python', '3.12', '--quiet')
    }
    Dime 0.12 'instalando paquetes...'; Apunta ""instalando paquetes: $Paquetes""
    Correr $uv (@('pip', 'install', '--python', $py, '--quiet') + @($Paquetes -split ' '))
    Dime 0.28 'probando que arranca...'
    $prueba = @('-c', 'import onnxruntime, numpy')
    if (-not (Arranca $py $prueba)) {
        Dime 0.12 'reparando paquetes...'; Apunta 'los paquetes no arrancan: los bajo de nuevo...'
        Correr $uv (@('pip', 'install', '--reinstall', '--python', $py, '--quiet') + @($Paquetes -split ' '))
        Correr $py $prueba
    }
    try { Remove-Item (Join-Path $Dir 'cache') -Recurse -Force -ErrorAction SilentlyContinue } catch {}
    $lista = @($Modelos -split ';' | Where-Object { $_ })
    $total = 0; foreach ($m in $lista) { $total += [double]($m.Split('|')[3]) }
    $hecho = 0.0
    foreach ($m in $lista) {
        $p = $m.Split('|'); $url = $p[0]; $md5 = $p[1].ToLower(); $dest = Join-Path $Dir ('modelos\' + $p[2]); $mb = [double]$p[3]
        $p0 = 0.3 + 0.7 * $hecho / $total; $p1 = 0.3 + 0.7 * ($hecho + $mb) / $total; $hecho += $mb
        if ((Test-Path $dest) -and (Get-FileHash $dest -Algorithm MD5).Hash.ToLower() -eq $md5) { continue }
        Apunta ""bajando el modelo $($p[2]) (~$mb MB)...""
        $part = $dest + '.part'
        Bajar $url $part $p0 $p1 ""bajando modelo $($p[2])""
        Dime $p1 'comprobando la huella...'
        if ((Get-FileHash $part -Algorithm MD5).Hash.ToLower() -ne $md5) { Remove-Item $part; throw ""la huella del modelo $($p[2]) no coincide"" }
        Move-Item $part $dest -Force
        Apunta ""modelo $($p[2]): huella correcta.""
    }
    Set-Content (Join-Path $Dir $Marca) 'ok'
    Dime 1 'listo'
    exit 0
} catch {
    [Console]::Error.WriteLine('ERROR: ' + $_.Exception.Message)
    exit 1
}";
        static readonly string IaTrabajador = @"# c00lgui: trabajador de IA del taller de archivos (lo escribe c00lgui.ps1 cada vez; no lo edites aquí)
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
