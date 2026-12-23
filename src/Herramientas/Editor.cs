// ================= EDITOR DE VÍDEO (c00lgui vide0 edit0r) =================
// Port de la sección "EDITOR DE VÍDEO" de c00lgui.ps1 (prefijo Edi-). Ventana propia con la estética de c00lgui
// (HBoton, TC/TCL, Tema.Nombre). Se abre con el botón "Editor" (c00lgui:editor) o con un archivo (Mostrar(ruta)).
// LÍNEA DE TIEMPO CON PISTAS (como CapCut): TEXTO, VÍDEO 2 (encima), VÍDEO 1 (principal), AUDIO 1, AUDIO 2.
//   Cada cosa de la línea es un ELEMENTO (EdiItem): Pista 'T'/'V2'/'V1'/'A1'/'A2'; Clip (null si es texto); Ini/Fin
//   (segundos del archivo); Pos (dónde empieza en la línea); Vel; Vol; Voz normal/sinvoz/solovoz; Escala/Sitio (solo
//   VÍDEO 2); Texto/TPos/Dur (solo textos).
//   VÍDEO 1 es "imán": sus clips van seguidos desde 0 (Empaquetar); en las demás pistas van donde se suelten.
//   Se ARRASTRAN: el cuerpo mueve (a otro sitio o a otra pista que lo acepte; se pega a bordes y al cabezal), los bordes
//   recortan. Rueda = desplazar, Ctrl+rueda = zoom. Se sueltan archivos directamente en la pista y el momento que se quiera.
// VISTA PREVIA: un reloj propio (Stopwatch) manda; Sincronizar pone en cada "jugador" lo que toca en su pista y lo
//   corrige si se va más de 0,3 s. Jugadores: 2 MediaElement (VÍDEO 1 y 2, en un Viewbox de 640x360) y 4 MediaPlayer (voz o
//   música separadas de VÍDEO 1 y 2, AUDIO 1 y 2). Lo que Windows no abre (WEBM...) se convierte en una copia MP4 (proxy).
//   OJO MediaElement: si no ha sonado nunca ignora Position; al abrir se hace Play()+Pause().
// LIENZO: la línea es EdiLienzo (EditorLienzo.cs). Los elementos se dibujan en un Bitmap cacheado (DibujarCache);
//   encima, el cabezal y la "sombra" de lo que se arrastra.
// SEPARAR VOZ: kit 'voz' de la IA (EdiIa, Kim_Vocal_2). Una vez por clip, en %TEMP%\c00lgui_editor.
// EXPORTAR: fondo negro de toda la duración y encima cada vídeo con overlay (setpts=PTS+Pos/TB, eof_action=pass), primero
//   VÍDEO 1 y luego VÍDEO 2; textos con drawtext enable=between(t,a,b); audio = cada elemento con adelay y amix (normalize=0).
// Diferencia con c00lgui: ffprobe (Medio.Info) va en segundo plano al añadir archivos, para no congelar la ventana.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using WC = System.Windows.Controls;
using WM = System.Windows.Media;

namespace Exe
{
    // un archivo cargado (miniaturas, onda, proxy y voz separada van aquí, no en el elemento)
    public class EdiClip
    {
        public string Ruta, Id, Prev, Nombre, Voz = "", Mus = "", Foto = "", TiraRuta, OndaRuta, ProxyRuta;
        public MedioInfo Info; public Bitmap Tira; public float[] Picos; public bool Proxy;
    }
    // un elemento de la línea de tiempo
    public class EdiItem
    {
        public int Id; public string Pista = ""; public EdiClip Clip;
        public double Ini, Fin, Pos, Vel = 1.0, Vol = 1.0, Escala = 0.5, Dur;
        public string Voz = "normal", Sitio = "ad", Texto = "", TPos = "abajo";
        public EdiItem Clonar() => (EdiItem)MemberwiseClone();
    }

    public static class Editor
    {
        // ---------- medidas (tamaño base) ----------
        internal const int EdiW = 1000, EdiH = 722;
        internal const int LinW = 968, LinH = 214, X0 = 66, Ancho = 898;   // la línea: cabecera de 66 px y 898 px de tiempo
        internal static readonly string Tmp = Path.Combine(Path.GetTempPath(), "c00lgui_editor");
        internal class Pista { public string Id, Nombre; public int Alto; }
        internal static readonly Pista[] Pistas =
        {
            new Pista { Id = "T", Nombre = "TEXTO", Alto = 24 },
            new Pista { Id = "V2", Nombre = "VÍDEO 2", Alto = 40 },
            new Pista { Id = "V1", Nombre = "VÍDEO 1", Alto = 54 },
            new Pista { Id = "A1", Nombre = "AUDIO 1", Alto = 34 },
            new Pista { Id = "A2", Nombre = "AUDIO 2", Alto = 34 },
        };
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ---------- estado ($script:edi) ----------
        internal class Job { public string Exe; public List<string> Args; public Action<Job> Fin; public EdiClip Clip; }
        internal class Estado
        {
            public List<EdiClip> Clips = new List<EdiClip>();
            public List<EdiItem> Items = new List<EdiItem>();
            public List<(List<EdiItem> Items, int Sel)> Deshacer = new List<(List<EdiItem>, int)>();
            public List<Job> Cola = new List<Job>(); public Process ColaProc; public Job ColaJob;
            public int Sel, NextId; public double T, T0; public bool Tocando;
            public string Trabajo; public double Pct, Dur; public Action Fin; public List<string> Errores = new List<string>(); public string Detalle = ""; public int Inicio;
            public Process Proc; public Task<string> TOut, TErr;
            public double Pps = 20.0, Scroll;
            public string Msg = "Arrastra vídeos o audios a la línea de tiempo (a la pista que quieras) o pulsa + AÑADIR CLIPS."; public bool MsgRojo;
            public int GlitchHasta; public bool GlitchAntes; public string Ultimo = "", Salida = "";
            public EdiClip VozClip; public string[] VozSal;
        }
        internal class Arrastre
        {
            public string Modo, Lado, Pista; public EdiItem It; public double X, Y, Ini, Fin, Pos, Dur, Agarre;
            public bool Apuntado, Movido, Vale = true; public double? Iman;
        }
        // un "jugador" de la vista previa: MediaElement (vídeo) o MediaPlayer (solo sonido)
        internal class Jug
        {
            public string Pista; public bool Video; public WC.MediaElement Me; public WM.MediaPlayer Mp;
            public string Fuente = ""; public bool Abierto; public int Item;
            public double Pos => Video ? Me.Position.TotalSeconds : Mp.Position.TotalSeconds;
            public void Play() { if (Video) Me.Play(); else Mp.Play(); }
            public void Pause() { if (Video) Me.Pause(); else Mp.Pause(); }
            public void Stop() { if (Video) Me.Stop(); else Mp.Stop(); }
            public void Close() { if (Video) Me.Close(); else Mp.Close(); }
            public void Ir(double s) { var p = TimeSpan.FromSeconds(Math.Max(0, s)); if (Video) Me.Position = p; else Mp.Position = p; }
            public double Velocidad { get => Video ? Me.SpeedRatio : Mp.SpeedRatio; set { if (Video) Me.SpeedRatio = value; else Mp.SpeedRatio = value; } }
            public double Volumen { get => Video ? Me.Volume : Mp.Volume; set { if (Video) Me.Volume = value; else Mp.Volume = value; } }
        }

        internal static Estado E;
        internal static Form V;                       // $script:vEdi
        internal static Arrastre Drag;               // $script:ediDrag
        internal static List<Jug> Jugs;              // $script:ediJug
        internal static Bitmap Cache;                // $script:ediCache
        internal static EdiLienzo Linea; internal static PictureBox EstadoPb; internal static TextBox Txt;
        internal static Button BtnExp, BtnPlay; internal static List<Button> BtnVel, BtnVol, BtnVoz, BtnEsc, BtnSit, BtnPos;
        internal static WC.Grid Grid; internal static Panel Marco; internal static WC.TextBlock SoloAudio;
        internal static Dictionary<string, WC.TextBlock> Textos;
        internal static readonly Stopwatch Reloj = new Stopwatch();
        internal static bool Mudo;                   // pruebas: vista previa sin sonido
        internal static Point? SitioVentana;          // pruebas: dónde abrir la ventana
        static Timer timer;
        static bool saliendo, cargando, txtApuntado;
        static Point? arrastreVentana;

        static float K => App.K;

        // ---------- utilidades ----------
        internal static string RelojTxt(double s)
        {
            s = Math.Max(0.0, s); double m = Math.Floor(s / 60); double r = s - 60 * m;
            return m.ToString("0", Inv) + ":" + (Math.Floor(r * 10) / 10).ToString("00.0", Inv);
        }
        // ruta -> Uri de archivo (con # o % en el nombre, Uri a secas se equivoca)
        static Uri UriDe(string r) => new Uri("file:///" + r.Replace('\\', '/').Replace("%", "%25").Replace("#", "%23"));
        static string RutaFiltro(string r) => "'" + r.Replace('\\', '/').Replace(":", "\\:").Replace("'", "\\'") + "'";
        static string Par(double n) => Math.Round(n, 3).ToString(Inv);
        static double Num(string s) => double.Parse(s, Inv);
        internal static void Msg(string texto, bool rojo = false) { E.Msg = texto; E.MsgRojo = rojo; RepintarEstado(); }
        static void RepintarEstado() { if (EstadoPb != null && !EstadoPb.IsDisposed) EstadoPb.Invalidate(); }
        static void RepintarLinea() { if (Linea != null && !Linea.IsDisposed) Linea.Invalidate(); }
        static void Seguro(string que, Action a) { try { a(); } catch (Exception ex) { App.Log("editor " + que, ex); if (E != null) Msg("Error interno del editor: " + ex.Message, true); } }
        static string NombrePista(string id) => Pistas.First(p => p.Id == id).Nombre;

        // ---------- elementos ----------
        internal static double Dur(EdiItem it) => it.Pista == "T" ? it.Dur : (it.Fin - it.Ini) / it.Vel;
        internal static double FinDe(EdiItem it) => it.Pos + Dur(it);
        internal static double Total() { double t = 0.0; foreach (var it in E.Items) { var f = FinDe(it); if (f > t) t = f; } return t; }
        internal static List<EdiItem> De(string pista) => E.Items.Where(x => x.Pista == pista).OrderBy(x => x.Pos).ToList();
        internal static EdiItem Sel() => E.Items.FirstOrDefault(x => x.Id == E.Sel);
        internal static EdiItem En(string pista, double t) => E.Items.FirstOrDefault(it => it.Pista == pista && t >= it.Pos && t < FinDe(it) - 0.0005);
        static EdiItem Nuevo(EdiItem d) { E.NextId++; d.Id = E.NextId; E.Items.Add(d); return d; }
        // VÍDEO 1 = imán: sus clips seguidos desde 0, en el orden de su Pos
        static void Empaquetar() { double t = 0.0; foreach (var it in De("V1")) { it.Pos = t; t += Dur(it); } }
        // ¿cabe [a, b) en la pista sin pisar a nadie? (no se usa en VÍDEO 1)
        static bool Libre(string pista, double a, double b, int salvo)
        {
            foreach (var it in E.Items)
            {
                if (it.Pista != pista || it.Id == salvo) continue;
                if (a < FinDe(it) - 0.001 && b > it.Pos + 0.001) return false;
            }
            return true;
        }
        // qué pistas aceptan un elemento: textos solo TEXTO; audio solo AUDIO; vídeo en VÍDEO 1/2 o en AUDIO (solo su sonido)
        static bool Acepta(string pista, EdiItem it)
        {
            if (it.Pista == "T") return pista == "T";
            if (pista == "T") return false;
            if (pista == "V1" || pista == "V2") return it.Clip.Info.Tipo == "video";
            return !string.IsNullOrEmpty(it.Clip.Info.ACod);
        }

        // ---------- deshacer ----------
        static void Apuntar()
        {
            E.Deshacer.Add((E.Items.Select(x => x.Clonar()).ToList(), E.Sel));
            while (E.Deshacer.Count > 60) E.Deshacer.RemoveAt(0);
        }
        internal static void Deshacer()
        {
            if (E.Deshacer.Count == 0) { Msg("No hay nada que deshacer."); return; }
            var u = E.Deshacer[E.Deshacer.Count - 1]; E.Deshacer.RemoveAt(E.Deshacer.Count - 1);
            E.Items.Clear(); E.Items.AddRange(u.Items);
            E.Sel = u.Sel;
            Cambio(); Ir(E.T, false); Msg("deshecho.");
        }

        // ---------- clips ----------
        static EdiClip Clip(string r, MedioInfo info)
        {
            var x = E.Clips.FirstOrDefault(c => c.Ruta == r || c.Foto == r); if (x != null) return x;
            if (info == null) info = Medio.Info(r);
            if ((info.Tipo != "video" && info.Tipo != "audio") || info.Dur <= 0.05) { Msg($"No se puede editar «{Path.GetFileName(r)}» (tiene que ser un vídeo, una imagen o un sonido).", true); return null; }
            string id;
            using (var md5 = MD5.Create())
                id = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(r + File.GetLastWriteTimeUtc(r).Ticks))).Replace("-", "").Substring(0, 8).ToLowerInvariant();
            var cl = new EdiClip { Ruta = r, Id = id, Info = info, Prev = r, Nombre = Path.GetFileName(r) };
            E.Clips.Add(cl);
            if (info.Tipo == "video") EncolarTira(cl);
            if (!string.IsNullOrEmpty(info.ACod)) EncolarOnda(cl);
            return cl;
        }
        // una foto, hecha vídeo quieto de 10 s (en la línea entran 4: se estira por los bordes)
        static async Task<string> DeFoto(string r)
        {
            Directory.CreateDirectory(Tmp); var sal = Path.Combine(Tmp, "foto_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mp4"); Msg($"Preparando «{Path.GetFileName(r)}»...");
            var a = new[] { "-y", "-nostdin", "-v", "error", "-i", r, "-vf", "scale=w='min(1920,iw)':h='min(1920,ih)':force_original_aspect_ratio=decrease,scale=trunc(iw/2)*2:trunc(ih/2)*2,tpad=stop_mode=clone:stop_duration=10,fps=30", "-t", "10", "-an", "-c:v", "libx264", "-preset", "veryfast", "-crf", "16", "-pix_fmt", "yuv420p", sal };
            return await Task.Run(() =>
            {
                try { using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, Util.Args(a)) { UseShellExecute = false, CreateNoWindow = true })) if (!p.WaitForExit(60000)) { try { p.Kill(); } catch { } return null; } else return p.ExitCode == 0 && File.Exists(sal) ? sal : null; }
                catch (Exception ex) { App.Log("editor foto", ex); return null; }
            });
        }
        // añade archivos; con pista/t (soltados en la línea) van ahí; si no, el vídeo al final de VÍDEO 1 y el audio a AUDIO 1/2
        internal static async void Anadir(IEnumerable<string> rutas, string pista = "", double t = -1.0)
        {
            try { await AnadirAsync(rutas, pista, t); } catch (Exception ex) { App.Log("editor añadir", ex); Msg("Error interno del editor: " + ex.Message, true); }
        }
        internal static async Task AnadirAsync(IEnumerable<string> rutas, string pista = "", double t = -1.0)
        {
            if (Motor.Fp == "") { Msg("Falta ffmpeg: instálalo desde el descargador (te lo abro).", true); Descargador.Mostrar(); return; }
            var lista = (rutas ?? new string[0]).Where(r => !string.IsNullOrEmpty(r) && File.Exists(r)).ToList();
            // ffprobe en segundo plano (en c00lgui se hacía aquí mismo y la ventana se quedaba quieta un momento)
            var faltan = lista.Where(r => !E.Clips.Any(c => c.Ruta == r)).Distinct().ToList();
            var infos = new Dictionary<string, MedioInfo>();
            if (faltan.Count > 0) infos = await Task.Run(() => faltan.ToDictionary(r => r, r => Medio.Info(r)));
            if (E == null || V == null || V.IsDisposed) return;
            pista ??= "";
            int n = 0;
            foreach (var r in lista)
            {
                infos.TryGetValue(r, out var info);
                EdiClip c;
                if (info?.Tipo == "imagen")
                {
                    var v = await DeFoto(r); if (E == null || V == null || V.IsDisposed) return;
                    if (v == null) { Msg($"No se puede abrir la imagen «{Path.GetFileName(r)}».", true); continue; }
                    c = Clip(v, await Task.Run(() => Medio.Info(v))); if (c != null) { c.Foto = r; c.Nombre = Path.GetFileName(r); }
                }
                else c = Clip(r, info);
                if (c == null) continue;
                if (n == 0) Apuntar();
                var it = new EdiItem { Clip = c, Ini = 0.0, Fin = c.Foto != "" ? Math.Min(4, c.Info.Dur) : c.Info.Dur };
                double d = Dur(it);
                var p = pista;
                if (p != "" && !Acepta(p, it)) p = "";
                if (p == "V1" || (p == "" && c.Info.Tipo == "video"))
                {
                    it.Pista = "V1";
                    // en VÍDEO 1 se mete en el hueco más cercano a donde se soltó (o al final)
                    it.Pos = t >= 0 ? t - 0.001 : 1e9;
                }
                else
                {
                    var cands = (p != "" ? new[] { p } : new[] { "A1", "A2" }).Concat(new[] { "A1", "A2" });
                    double tt = t >= 0 ? t : E.T;
                    bool hecho = false;
                    foreach (var q in cands)
                    {
                        if (!Acepta(q, it)) continue;
                        if (Libre(q, tt, tt + d, 0)) { it.Pista = q; it.Pos = tt; hecho = true; break; }
                    }
                    if (!hecho)
                    {
                        // al final de la pista pedida (o de AUDIO 1)
                        var q = p != "" ? p : "A1"; double fin = 0.0; foreach (var x in De(q)) { var f = FinDe(x); if (f > fin) fin = f; }
                        it.Pista = q; it.Pos = fin;
                    }
                }
                it = Nuevo(it);
                if (it.Pista == "V1") Empaquetar();
                E.Sel = it.Id;
                if (t >= 0) t = FinDe(it);
                n++;
            }
            if (n > 0)
            {
                Cambio();
                if (E.Items.Count == n) Ajustar();
                Msg($"{n} clip(s) añadido(s). Proyecto: {RelojTxt(Total())}");
                Ir(E.T, false);
            }
        }
        internal static void Elegir()
        {
            using (var od = new OpenFileDialog
            {
                Multiselect = true, Title = "Añadir vídeos, imágenes o audios al proyecto",
                Filter = "Vídeos, imágenes y audio|*" + string.Join(";*", Medio.DelEditor) + "|Todos|*.*",
                InitialDirectory = E.Clips.Count > 0 ? Path.GetDirectoryName(E.Clips[0].Ruta) : Util.Carpeta()
            })
                if (od.ShowDialog(V) == DialogResult.OK) Anadir(od.FileNames);
        }
        internal static void TextoNuevo()
        {
            double d = 3.0, t = E.T;
            if (!Libre("T", t, t + d, 0)) { Msg("Ya hay un texto en ese momento: mueve el cabezal a un hueco de la pista TEXTO.", true); return; }
            Apuntar();
            var it = Nuevo(new EdiItem { Pista = "T", Clip = null, Pos = t, Escala = 1.0, Sitio = "centro", Texto = "TEXTO", TPos = "abajo", Dur = d });
            E.Sel = it.Id; Cambio(); Ir(t, false);
            Txt.Focus(); Txt.SelectAll();
            Msg("texto añadido: escríbelo a la derecha; arrastra sus bordes para que dure más o menos.");
        }

        // ---------- trabajos en segundo plano (miniaturas, onda, copias para la vista previa) ----------
        static void Encolar(string exe, List<string> args, Action<Job> fin, EdiClip clip) { E.Cola.Add(new Job { Exe = exe, Args = args, Fin = fin, Clip = clip }); timer.Start(); }
        static void EncolarTira(EdiClip c)
        {
            Directory.CreateDirectory(Tmp);
            var sal = Path.Combine(Tmp, c.Id + "_tira.jpg"); c.TiraRuta = sal;
            int n = 40; var fps = (n / Math.Max(0.5, c.Info.Dur)).ToString(Inv);
            // con vídeos largos solo se leen los fotogramas clave (rápido); en los cortos hay muy pocos y la tira salía negra
            var a = new List<string> { "-y", "-v", "error" };
            if (c.Info.Dur > 300) a.AddRange(new[] { "-skip_frame", "nokey" });
            a.AddRange(new[] { "-i", c.Ruta, "-an", "-vf", $"fps={fps},scale=80:45:force_original_aspect_ratio=increase,crop=80:45,tile={n}x1", "-frames:v", "1", sal });
            Encolar(Motor.Ff, a, j =>
            {
                if (File.Exists(j.Clip.TiraRuta)) try { using (var b = Image.FromFile(j.Clip.TiraRuta)) j.Clip.Tira = new Bitmap(b); } catch { }
                Cambio();
            }, c);
        }
        static void EncolarOnda(EdiClip c)
        {
            Directory.CreateDirectory(Tmp);
            var sal = Path.Combine(Tmp, c.Id + "_onda.raw"); c.OndaRuta = sal;
            Encolar(Motor.Ff, new List<string> { "-y", "-v", "error", "-i", c.Ruta, "-vn", "-ac", "1", "-ar", "4000", "-f", "s16le", sal }, j =>
            {
                if (File.Exists(j.Clip.OndaRuta)) try { j.Clip.Picos = EdiOnda.Picos(File.ReadAllBytes(j.Clip.OndaRuta), 200); } catch { }   // 20 picos por segundo
                Cambio();
            }, c);
        }
        static void EncolarProxy(EdiClip c)
        {
            if (c.Proxy) return;
            c.Proxy = true;
            Directory.CreateDirectory(Tmp);
            var sal = Path.Combine(Tmp, c.Id + "_vista.mp4"); c.ProxyRuta = sal;
            var a = new List<string> { "-y", "-v", "error", "-i", c.Ruta };
            if (c.Info.Tipo == "video") a.AddRange(new[] { "-c:v", "libx264", "-preset", "ultrafast", "-crf", "28", "-pix_fmt", "yuv420p", "-vf", "scale=-2:min(ih\\,720)" });
            else a.Add("-vn");
            a.AddRange(new[] { "-c:a", "aac", "-b:a", "160k", sal });
            Msg($"Windows no sabe enseñar «{c.Nombre}»: preparando una copia para la vista previa...");
            Encolar(Motor.Ff, a, j =>
            {
                if (File.Exists(j.Clip.ProxyRuta)) { j.Clip.Prev = j.Clip.ProxyRuta; Msg($"vista previa de «{j.Clip.Nombre}» lista."); Ir(E.T, E.Tocando); }
                else Msg($"No se ha podido preparar la vista previa de «{j.Clip.Nombre}» (al exportar sí saldrá).", true);
            }, c);
        }
        static void ColaTick()
        {
            if (E.ColaProc != null)
            {
                if (!E.ColaProc.HasExited) return;
                var j = E.ColaJob; E.ColaProc.Dispose(); E.ColaProc = null; E.ColaJob = null;
                try { j.Fin(j); } catch (Exception ex) { App.Log("editor cola", ex); }
            }
            if (E.Cola.Count == 0) return;
            var jb = E.Cola[0]; E.Cola.RemoveAt(0);
            var psi = new ProcessStartInfo(jb.Exe, Util.Args(jb.Args)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            try { var p = Process.Start(psi); p.StandardError.ReadToEndAsync(); E.ColaProc = p; E.ColaJob = jb; } catch (Exception ex) { App.Log("editor cola", ex); }
        }

        // ---------- trabajo principal (exportar, separar voz, instalar IA): uno a la vez, con barra ----------
        static void Lanzar(string exe, List<string> args, string que, double dur, Action fin)
        {
            var psi = new ProcessStartInfo(exe, Util.Args(args))
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            var p = Process.Start(psi);
            E.Proc = p; E.TOut = p.StandardOutput.ReadLineAsync(); E.TErr = p.StandardError.ReadLineAsync();
            E.Trabajo = que; E.Pct = 0.0; E.Dur = dur; E.Fin = fin; E.Errores = new List<string>(); E.Detalle = ""; E.Inicio = Environment.TickCount;
            BtnExp.Text = "CANCELAR";
            timer.Start(); RepintarEstado();
        }
        static bool Leer()
        {
            for (int n = 0; n < 300; n++)
            {
                bool hubo = false;
                if (E.TOut != null && E.TOut.IsCompleted)
                {
                    string l = null; try { l = E.TOut.Result; } catch { }
                    if (l == null) E.TOut = null;
                    else
                    {
                        Match m;
                        if ((m = Regex.Match(l, @"^out_time_(us|ms)=(\d+)")).Success) { if (E.Dur > 0) E.Pct = Math.Min(1.0, double.Parse(m.Groups[2].Value, Inv) / 1000000.0 / E.Dur); }
                        else if (l.StartsWith("C00LPCT|")) E.Pct = Math.Max(0.0, Math.Min(1.0, Util.Num(l.Substring(8))));
                        else if ((m = Regex.Match(l, @"^C00LIA\|([^|]*)\|(.*)$")).Success) { E.Pct = Math.Max(0.0, Math.Min(1.0, Util.Num(m.Groups[1].Value))); E.Detalle = m.Groups[2].Value; }
                        else if (l.StartsWith("C00LLOG|")) E.Detalle = l.Substring(8);
                        else if (l.StartsWith("C00LINFO|")) E.Detalle = l.Substring(9);
                        E.TOut = E.Proc.StandardOutput.ReadLineAsync(); hubo = true;
                    }
                }
                if (E.TErr != null && E.TErr.IsCompleted)
                {
                    string l = null; try { l = E.TErr.Result; } catch { }
                    if (l == null) E.TErr = null;
                    else { if (l.Trim() != "") E.Errores.Add(l.Trim()); E.TErr = E.Proc.StandardError.ReadLineAsync(); hubo = true; }
                }
                if (!hubo) break;
            }
            return E.TOut == null && E.TErr == null && E.Proc.HasExited;
        }
        internal static void Cancelar()
        {
            if (E == null || E.Trabajo == null) return;
            try
            {
                if (E.Proc != null && !E.Proc.HasExited)
                    using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", $"/T /F /PID {E.Proc.Id}") { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit(10000);
            }
            catch { }
            try { if (!string.IsNullOrEmpty(E.Salida) && E.Trabajo.StartsWith("EXPORTANDO") && File.Exists(E.Salida)) File.Delete(E.Salida); } catch { }
            E.Proc = null; E.TOut = null; E.TErr = null; E.Trabajo = null; E.Fin = null;
            if (BtnExp != null && !BtnExp.IsDisposed) BtnExp.Text = "EXPORTAR";
            Msg("cancelado.", true);
        }
        static void FinTrabajo()
        {
            int cod = E.Proc.ExitCode; E.Proc.Dispose(); E.Proc = null;
            bool eraIa = E.Trabajo != null && E.Trabajo.StartsWith("INSTALANDO IA");
            var fin = E.Fin; E.Fin = null; E.Trabajo = null; E.Detalle = "";
            BtnExp.Text = "EXPORTAR";
            if (cod != 0) { Msg(eraIa ? "No se ha podido instalar la IA: " + Taller.ExplicarIa(E.Errores) : "Ha fallado: " + string.Join(" | ", E.Errores.Skip(Math.Max(0, E.Errores.Count - 2))), true); return; }
            fin?.Invoke();
        }

        // ---------- separar voz (IA) ----------
        internal static void Voz(string modo)
        {
            var it = Sel(); if (it == null || it.Pista == "T") return;
            if (modo != "normal" && string.IsNullOrEmpty(it.Clip.Info.ACod)) { Msg("Este clip no tiene sonido.", true); return; }
            Apuntar(); it.Voz = modo; Cambio();
            if (modo == "normal") { Ir(E.T, E.Tocando); return; }
            PrepararVoz(it.Clip);
        }
        static void PrepararVoz(EdiClip c)
        {
            if (c.Voz != "" && File.Exists(c.Voz)) { Ir(E.T, E.Tocando); return; }
            if (E.Trabajo != null) { Msg("Cuando acabe lo que está haciendo, vuelve a elegir SIN VOZ / SOLO VOZ.", true); return; }
            E.VozClip = c;
            if (!EdiIa.Lista())
            {
                if (EdiIa.Instalando || Taller.InstalandoKit != null) { Msg("La IA ya se está instalando (Ajustes > Descargas). Cuando acabe, vuelve a elegirlo.", true); return; }
                EdiIa.Escribir();
                Msg($"Primera vez: se instala la IA que separa voces (~{EdiIa.Mb} MB en herramientas\\ia). Solo una vez.");
                Lanzar(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"),
                    new List<string> { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", EdiIa.Instalador, "-Dir", EdiIa.Dir, "-Paquetes", EdiIa.Paquetes, "-Modelos", EdiIa.Modelos, "-Marca", "voz.ok" },
                    "INSTALANDO IA (SEPARAR VOCES)", 0, () =>
                    {
                        Taller.IaRota = false;   // el instalador la ha probado
                        if (EdiIa.Lista()) { Msg("IA de voces instalada."); PrepararVoz(E.VozClip); } else Msg("No se ha podido instalar la IA: " + Taller.ExplicarIa(E.Errores), true);
                    });
                return;
            }
            EdiIa.Escribir();
            Directory.CreateDirectory(Tmp);
            string v = Path.Combine(Tmp, c.Id + "_voz.wav"), m = Path.Combine(Tmp, c.Id + "_musica.wav");
            E.VozSal = new[] { v, m };
            Lanzar(EdiIa.Python, new List<string> { EdiIa.Trabajador, "voz", Path.Combine(EdiIa.Dir, "modelos", EdiIa.Modelo), Motor.Ff, c.Ruta, v, m }, $"SEPARANDO VOZ Y MÚSICA (IA) · {c.Nombre}", 0, () =>
            {
                var cc = E.VozClip;
                if (File.Exists(E.VozSal[0]) && File.Exists(E.VozSal[1]))
                {
                    cc.Voz = E.VozSal[0]; cc.Mus = E.VozSal[1];
                    Msg($"voz y música separadas en {Math.Round((Environment.TickCount - E.Inicio) / 1000.0)} s ({cc.Nombre})."); Ir(E.T, E.Tocando);
                    Gratis.Avisar("Voz y música separadas.");
                }
                else Msg("La IA no ha dejado los archivos de voz y música.", true);
            });
        }

        // ---------- vista previa: reloj propio + un "jugador" por pista ----------
        static void JugAbrir(Jug j, string src)
        {
            j.Fuente = src; j.Abierto = false;
            if (j.Video) { j.Me.Source = UriDe(src); j.Me.Pause(); } else j.Mp.Open(UriDe(src));
        }
        static void JugAbierto(Jug j)
        {
            // OJO: si no ha sonado nunca, ignora Position y al darle a Play empieza desde 0: se arranca y se para
            j.Play(); j.Pause(); j.Abierto = true;
            Sincronizar(true);
        }
        static void JugFallo(Jug j)
        {
            foreach (var c in E.Clips) if (c.Prev == j.Fuente && !c.Proxy) { EncolarProxy(c); return; }
        }
        // qué tiene que sonar/verse en cada jugador en el instante T; exacto = buscar la posición justa (al saltar o en pausa)
        internal static void Sincronizar(bool exacto)
        {
            double T = E.T; bool toca = E.Tocando;
            foreach (var j in Jugs)
            {
                var it = En(j.Pista, T);
                string src = "";
                if (it != null)
                {
                    var stem = it.Voz == "sinvoz" ? it.Clip.Mus : it.Voz == "solovoz" ? it.Clip.Voz : "";
                    if (j.Video) src = it.Clip.Prev;
                    else if (j.Pista == "V1" || j.Pista == "V2") src = stem;          // el sonido del vídeo lo pone su MediaElement, salvo voz/música separadas
                    else src = stem != "" ? stem : it.Clip.Prev;
                }
                if (j.Video)
                {
                    j.Me.Visibility = src != "" ? System.Windows.Visibility.Visible : System.Windows.Visibility.Hidden;
                    if (it != null) j.Me.IsMuted = Mudo || (it.Voz != "normal" && (it.Voz == "sinvoz" ? it.Clip.Mus : it.Clip.Voz) != "");
                    if (it != null && j.Pista == "V2")
                    {
                        j.Me.Width = 640 * it.Escala; j.Me.Height = 360 * it.Escala;
                        bool centro = it.Escala >= 1 || it.Sitio == "centro";
                        j.Me.HorizontalAlignment = centro ? System.Windows.HorizontalAlignment.Center : (it.Sitio == "ai" || it.Sitio == "bi") ? System.Windows.HorizontalAlignment.Left : System.Windows.HorizontalAlignment.Right;
                        j.Me.VerticalAlignment = centro ? System.Windows.VerticalAlignment.Center : (it.Sitio == "ai" || it.Sitio == "ad") ? System.Windows.VerticalAlignment.Top : System.Windows.VerticalAlignment.Bottom;
                    }
                }
                if (src == "") { if (j.Fuente != "") try { j.Pause(); } catch { } j.Item = 0; continue; }
                double pos = it.Ini + (T - it.Pos) * it.Vel;
                if (j.Velocidad != it.Vel) j.Velocidad = it.Vel;
                double vol = Mudo ? 0.0 : Math.Min(1.0, it.Vol);
                if (j.Volumen != vol) j.Volumen = vol;
                if (j.Fuente != src) { JugAbrir(j, src); j.Item = it.Id; continue; }
                if (!j.Abierto) continue;
                double deriva = Math.Abs(j.Pos - pos);
                if (exacto || j.Item != it.Id || deriva > 0.3) j.Ir(pos);
                j.Item = it.Id;
                if (toca) j.Play(); else j.Pause();
            }
            // textos (uno por sitio) y el aviso de "solo audio"
            foreach (var sitio in new[] { "arriba", "centro", "abajo" })
                Textos[sitio].Text = string.Join("\n", E.Items.Where(x => x.Pista == "T" && x.TPos == sitio && T >= x.Pos && T < FinDe(x)).Select(x => x.Texto));
            var v1 = En("V1", T); var v2 = En("V2", T);
            SoloAudio.Text = v1 == null && v2 == null && E.Items.Count > 0 ? "♪" : "";
        }
        internal static void Ir(double t, bool tocar)
        {
            if (Jugs == null) return;
            E.T = Math.Max(0.0, Math.Min(t, Total()));
            E.Tocando = tocar && E.Items.Count > 0;
            if (E.Tocando) { E.T0 = E.T; Reloj.Restart(); timer.Start(); }
            BtnPlay.Text = E.Tocando ? "❚❚" : "▶";
            Sincronizar(true);
            SeguirCabezal(); RepintarLinea(); RepintarHora();
        }
        internal static void Play()
        {
            if (E.Items.Count == 0) { Elegir(); return; }
            if (E.Tocando) { Ir(E.T, false); return; }
            double t = E.T; if (t >= Total() - 0.05) t = 0.0;
            Ir(t, true);
        }
        static void RepintarHora() { if (V != null && !V.IsDisposed) V.Invalidate(new Rectangle((int)(160 * K), (int)(424 * K), (int)(150 * K), (int)(30 * K))); }
        // mientras suena, la línea se desplaza para que el cabezal no se salga
        static void SeguirCabezal()
        {
            double vis = Ancho / E.Pps;
            if (E.T < E.Scroll || E.T > E.Scroll + vis * 0.95) { E.Scroll = Math.Max(0.0, E.T - vis * 0.1); Cache = null; }
        }
        static void Tick()
        {
            if (E == null) { timer.Stop(); return; }
            ColaTick();
            if (E.Trabajo != null && E.Proc != null) { if (Leer()) FinTrabajo(); }
            if (E.Tocando)
            {
                E.T = E.T0 + Reloj.Elapsed.TotalSeconds;
                double tot = Total();
                if (E.T >= tot) Ir(tot, false);
                else { Sincronizar(false); SeguirCabezal(); RepintarLinea(); RepintarHora(); }
            }
            int ahora = Environment.TickCount;
            bool vivo = V != null && !V.IsDisposed && V.Visible;
            if (vivo && (ahora < E.GlitchHasta || E.GlitchAntes)) V.Invalidate(new Rectangle(0, 0, V.Width, (int)(46 * K)));
            E.GlitchAntes = ahora < E.GlitchHasta;
            if (E.Trabajo != null) RepintarEstado();
            if (!E.Tocando && E.Trabajo == null && E.ColaProc == null && E.Cola.Count == 0 && !E.GlitchAntes) timer.Stop();
        }

        // ---------- editar ----------
        // algo ha cambiado: se rehace el dibujo de la línea y el panel del elemento elegido
        static void Cambio()
        {
            Cache = null;
            if (Sel() == null) E.Sel = 0;
            E.T = Math.Min(E.T, Total());
            EstadoPanel(); RepintarLinea(); RepintarHora();
        }
        // el elemento que se corta/recorta: el elegido si el cabezal está encima; si no, el de VÍDEO 1 bajo el cabezal
        static EdiItem Objetivo()
        {
            var s = Sel();
            if (s != null && E.T > s.Pos && E.T < FinDe(s)) return s;
            return En("V1", E.T);
        }
        internal static void Cortar()
        {
            var it = Objetivo();
            if (it == null) { Msg("Pon el cabezal encima del clip que quieras cortar (y elígelo).", true); return; }
            double dt = E.T - it.Pos;
            if (dt < 0.1 || Dur(it) - dt < 0.1) { Msg("Pon el cabezal más dentro del clip para cortarlo (no en un borde).", true); return; }
            Apuntar();
            var b = it.Clonar(); b.Pos = E.T;
            if (it.Pista == "T") { b.Dur = it.Dur - dt; it.Dur = dt; }
            else { double p = it.Ini + dt * it.Vel; b.Ini = p; it.Fin = p; }
            b = Nuevo(b);
            if (it.Pista == "V1") Empaquetar();
            E.Sel = b.Id; Cambio(); Msg($"cortado en {RelojTxt(E.T)}.");
        }
        internal static void Recortar(string lado)
        {
            var it = Objetivo();
            if (it == null) { Msg("Pon el cabezal encima del clip que quieras recortar.", true); return; }
            double dt = E.T - it.Pos;
            if (dt < 0.05 || Dur(it) - dt < 0.05) { Msg("Pon el cabezal dentro del clip, donde quieras cortar.", true); return; }
            Apuntar();
            if (lado == "antes")
            {
                if (it.Pista == "T") it.Dur -= dt; else it.Ini += dt * it.Vel;
                it.Pos = E.T;
            }
            else
            {
                if (it.Pista == "T") it.Dur = dt; else it.Fin = it.Ini + dt * it.Vel;
            }
            if (it.Pista == "V1") Empaquetar();
            E.Sel = it.Id; Cambio(); Ir(lado == "antes" ? it.Pos : E.T, false);
            Msg("recortado.");
        }
        internal static void Borrar()
        {
            var it = Sel(); if (it == null) return;
            Apuntar(); E.Items.Remove(it);
            if (it.Pista == "V1") Empaquetar();
            E.Sel = 0; Cambio(); Ir(E.T, false);
            Msg("borrado (DESHACER lo recupera).");
        }
        internal static void Poner(string campo, object valor)
        {
            var it = Sel(); if (it == null) return;
            if (it.Pista == "T" && (campo == "Vel" || campo == "Vol")) return;
            if ((campo == "Escala" || campo == "Sitio") && it.Pista != "V2") { Msg("El tamaño y el sitio son para lo que va ENCIMA (pista VÍDEO 2).", true); return; }
            if (campo == "TPos" && it.Pista != "T") { Msg("Esto es para los textos: añade uno con + TEXTO.", true); return; }
            Apuntar();
            if (campo == "Vel")
            {
                // el cabezal sigue en el mismo momento del clip
                double v = Convert.ToDouble(valor, Inv);
                if (E.T >= it.Pos && E.T < FinDe(it)) { double src = it.Ini + (E.T - it.Pos) * it.Vel; it.Vel = v; E.T = it.Pos + (src - it.Ini) / it.Vel; }
                else it.Vel = v;
                if (it.Pista == "V1") Empaquetar();
                else if (!Libre(it.Pista, it.Pos, FinDe(it), it.Id)) Msg("Ojo: ahora pisa al siguiente de su pista.", true);
            }
            else switch (campo)
                {
                    case "Vol": it.Vol = Convert.ToDouble(valor, Inv); break;
                    case "Escala": it.Escala = Convert.ToDouble(valor, Inv); break;
                    case "Sitio": it.Sitio = (string)valor; break;
                    case "TPos": it.TPos = (string)valor; break;
                }
            Cambio(); Ir(E.T, E.Tocando);
        }

        // ---------- línea de tiempo: geometría, dibujo y ratón ----------
        internal static double X(double t) => X0 + (t - E.Scroll) * E.Pps;
        internal static double TDeX(double x) => Math.Max(0.0, E.Scroll + (x - X0) / E.Pps);
        internal static (int y, int alto) CarrilY(string id) { int y = 18; foreach (var p in Pistas) { if (p.Id == id) return (y, p.Alto); y += p.Alto + 2; } return (0, 0); }
        internal static string CarrilDeY(double y) { int a = 18; foreach (var p in Pistas) { if (y >= a - 1 && y < a + p.Alto + 1) return p.Id; a += p.Alto + 2; } return ""; }
        internal static void Ajustar() { E.Pps = Math.Max(0.5, Ancho / Math.Max(5.0, Total() * 1.05)); E.Scroll = 0.0; Cache = null; RepintarLinea(); }
        internal static void Zoom(double f, double tCentro = -1.0)
        {
            if (tCentro < 0) tCentro = E.T;
            double xc = X(tCentro);
            E.Pps = Math.Max(0.5, Math.Min(400.0, E.Pps * f));
            E.Scroll = Math.Max(0.0, tCentro - (xc - X0) / E.Pps);
            Cache = null; RepintarLinea();
        }
        static void DibujarElemento(Graphics g, EdiItem it, float x0, float y, float w, float h, Font fp, bool sel)
        {
            var c = it.Clip;
            using (var fondo = new SolidBrush(it.Pista == "T" ? Tema.TC(90) : (it.Pista == "A1" || it.Pista == "A2") ? Tema.TC(40) : Tema.TC(28)))
                g.FillRectangle(fondo, x0, y, w, h);
            var clipViejo = g.Clip;
            g.IntersectClip(new RectangleF(x0, y, w, h));
            var blanco = Brushes.White;
            if (it.Pista == "T")
                g.DrawString("T  " + it.Texto, fp, blanco, x0 + 3, y + 5);
            else
            {
                int altoFoto = it.Pista == "V1" ? 32 : it.Pista == "V2" ? 38 : 0;
                // miniaturas: la tira tiene 40 fotos (80x45) del clip entero; en cada hueco va la del momento que toca
                if (altoFoto > 0 && c.Tira != null)
                {
                    float tw = altoFoto * 80f / 45f;
                    int nF = Math.Max(1, c.Tira.Width / 80), nT = Math.Max(1, (int)Math.Ceiling(w / tw));
                    for (int q = 0; q < nT; q++)
                    {
                        float dx = x0 + q * tw, ancho = Math.Min(tw, x0 + w - dx);
                        if (dx + ancho < X0 || dx > LinW) continue;   // fuera de la vista
                        double tc = it.Ini + (it.Fin - it.Ini) * (q * tw + ancho / 2) / w;
                        int k = Math.Max(0, Math.Min(nF - 1, (int)Math.Floor(tc / c.Info.Dur * nF)));
                        g.DrawImage(c.Tira, new RectangleF(dx, y + 1, ancho, altoFoto), new RectangleF(k * 80, 0, ancho * 80 / tw, 45), GraphicsUnit.Pixel);
                    }
                }
                // onda (en VÍDEO 1 debajo de las fotos; en AUDIO ocupa todo)
                float alto = h - altoFoto - 2;
                if (c.Picos != null && alto > 6)
                {
                    var pk = c.Picos; float mid = y + altoFoto + 1 + alto / 2; double amp = (alto / 2 - 1) * Math.Min(1.5, it.Vol) / 1.0;
                    using (var pen = new Pen(it.Voz != "normal" ? Tema.TCL(140) : Tema.TCL(60), 1))
                    {
                        double xa = Math.Max(0.0, X0 - x0), xb = Math.Min(w, LinW - x0);
                        for (double x = xa; x < xb; x += 2)
                        {
                            int s0 = (int)(20 * (it.Ini + (it.Fin - it.Ini) * x / w)), s1 = (int)(20 * (it.Ini + (it.Fin - it.Ini) * (x + 2) / w));
                            double m = 0.0; for (int q = Math.Max(0, s0); q <= s1 && q < pk.Length; q++) if (pk[q] > m) m = pk[q];
                            float hh = (float)Math.Max(0.5, Math.Min(alto / 2 - 1, m * amp)); g.DrawLine(pen, (float)(x0 + x), mid - hh, (float)(x0 + x), mid + hh);
                        }
                    }
                }
                // etiquetas: nombre, velocidad, volumen, voz, tamaño
                var tags = new List<string>();
                if (w > 70 && (it.Pista == "A1" || it.Pista == "A2" || c.Tira == null)) tags.Add(c.Nombre);
                if (it.Vel != 1) tags.Add(it.Vel.ToString(Inv) + "x");
                if (it.Vol == 0) tags.Add("MUDO"); else if (it.Vol != 1) tags.Add((100 * it.Vol).ToString("0", Inv) + "%");
                if (it.Voz == "sinvoz") tags.Add("SIN VOZ"); else if (it.Voz == "solovoz") tags.Add("SOLO VOZ");
                if (it.Pista == "V2" && it.Escala < 1)
                    tags.Add((100 * it.Escala).ToString("0", Inv) + "% " + (it.Sitio == "ai" ? "↖" : it.Sitio == "ad" ? "↗" : it.Sitio == "bi" ? "↙" : it.Sitio == "bd" ? "↘" : "●"));
                float tx = x0 + 3;
                using (var negro = new SolidBrush(Color.FromArgb(190, 0, 0, 0)))
                    foreach (var tg in tags) { var sz = g.MeasureString(tg, fp); g.FillRectangle(negro, tx, y + 2, sz.Width + 2, 12); g.DrawString(tg, fp, blanco, tx + 1, y + 1); tx += sz.Width + 5; }
            }
            g.Clip = clipViejo; clipViejo.Dispose();
            using (var pen = sel ? new Pen(Color.White, 2) : new Pen(Tema.TC(150), 1))
                g.DrawRectangle(pen, x0, y, w, h);
        }
        static Bitmap DibujarCache()
        {
            var bmp = new Bitmap(Math.Max(1, (int)(LinW * K)), Math.Max(1, (int)(LinH * K)));
            using (var g = Graphics.FromImage(bmp))
            using (var fp = G.FntP("Consolas", 7.5)) using (var gris = new SolidBrush(G.C(120, 120, 120))) using (var pen = new Pen(Tema.TC(70), 1))
            using (var fondoCarril = new SolidBrush(G.C(14, 14, 14))) using (var fe = G.FntP("Consolas", 7.5, FontStyle.Bold)) using (var rojo = new SolidBrush(Tema.TC(220)))
            {
                g.ScaleTransform(K, K);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.Clear(Color.Black);
                // carriles con su nombre a la izquierda
                foreach (var p in Pistas)
                {
                    var cy = CarrilY(p.Id);
                    g.FillRectangle(fondoCarril, X0, cy.y, Ancho + 4, p.Alto);
                    g.DrawString(p.Nombre, fe, rojo, 2, cy.y + p.Alto / 2f - 6);
                }
                // regla
                double vis = Ancho / E.Pps;
                double paso = 600.0; foreach (var q in new[] { 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600 }) if (vis / q <= 12) { paso = q; break; }
                double s = Math.Floor(E.Scroll / paso) * paso;
                while (s <= E.Scroll + vis)
                {
                    float x = (float)X(s);
                    if (x >= X0) { g.DrawLine(pen, x, 0, x, 5); if (x < LinW - 40) g.DrawString(RelojTxt(s).Replace(".0", ""), fp, gris, x + 2, -1); }
                    s += paso;
                }
                // elementos (solo lo que se ve)
                g.SetClip(new RectangleF(X0, 0, Ancho + 4, LinH));
                foreach (var it in E.Items)
                {
                    float x0 = (float)X(it.Pos), w = (float)Math.Max(2.0, Dur(it) * E.Pps - 1);
                    if (x0 + w < X0 || x0 > LinW) continue;
                    var cy = CarrilY(it.Pista);
                    g.SetClip(new RectangleF(X0, 0, Ancho + 4, LinH));
                    DibujarElemento(g, it, x0, cy.y + 1, w, cy.alto - 2, fp, it.Id == E.Sel);
                }
                g.ResetClip();
                if (E.Items.Count == 0) using (var fa = G.FntP("Arial", 9)) g.DrawString("arrastra aquí vídeos o audios (a la pista que quieras) · o + AÑADIR CLIPS", fa, gris, 260, 96);
            }
            return bmp;
        }
        static void PintarLinea(Graphics g)
        {
            if (Cache == null) Cache = DibujarCache();
            g.DrawImageUnscaled(Cache, 0, 0);
            g.ScaleTransform(K, K);
            // la sombra de lo que se está arrastrando
            var d = Drag;
            if (d != null && d.Modo == "mover" && d.Movido)
            {
                var cy = CarrilY(d.Pista); float x0 = (float)X(d.Pos), w = (float)Math.Max(2.0, Dur(d.It) * E.Pps);
                var a = Tema.TC(255);
                using (var br = new SolidBrush(Color.FromArgb(110, a.R, a.G, a.B)))
                using (var pen = new Pen(d.Vale ? Color.White : G.C(255, 60, 60), 2) { DashStyle = DashStyle.Dash })
                {
                    g.FillRectangle(br, x0, cy.y + 1, w, cy.alto - 2); g.DrawRectangle(pen, x0, cy.y + 1, w, cy.alto - 2);
                    if (d.Pista == "V1" && d.Vale) { float xi = (float)X(d.Pos); g.DrawLine(pen, xi, 16, xi, LinH); }
                }
            }
            if (d != null && d.Iman != null) using (var pi = new Pen(G.C(255, 230, 0), 1)) { float xi = (float)X(d.Iman.Value); g.DrawLine(pi, xi, 14, xi, LinH); }
            // cabezal
            float xc = (float)X(E.T);
            if (xc >= X0 - 1 && xc <= LinW)
            {
                using (var pen = new Pen(Color.White, 2)) g.DrawLine(pen, xc, 6, xc, LinH);
                using (var br = new SolidBrush(Tema.TC(255))) g.FillPolygon(br, new[] { new PointF(xc - 6, 4), new PointF(xc + 6, 4), new PointF(xc, 13) });
            }
        }
        // el elemento bajo el ratón (y si es cerca de un borde: 'ini'/'fin')
        static (EdiItem It, string Lado)? Bajo(double mx, double my)
        {
            var pista = CarrilDeY(my);
            if (pista == "") return null;
            foreach (var it in E.Items)
            {
                if (it.Pista != pista) continue;
                double x0 = X(it.Pos), x1 = X(FinDe(it));
                if (mx >= x0 - 5 && mx <= x1 + 5)
                {
                    string lado = Math.Abs(mx - x0) <= 5 && (x1 - x0) > 14 ? "ini" : Math.Abs(mx - x1) <= 5 ? "fin" : (mx >= x0 && mx <= x1) ? "" : null;
                    if (lado != null) return (it, lado);
                }
            }
            return null;
        }
        // imán: pega t a un borde de otro elemento, al cabezal o al 0 si está a menos de 8 px
        static double? Iman(double t, int salvo)
        {
            double? mejor = null; double dist = 8.0 / E.Pps;
            var cands = new List<double> { 0.0, E.T }; foreach (var it in E.Items) if (it.Id != salvo) { cands.Add(it.Pos); cands.Add(FinDe(it)); }
            foreach (var c in cands) { double dd = Math.Abs(c - t); if (dd < dist) { dist = dd; mejor = c; } }
            return mejor;
        }
        internal static void LineaRaton(MouseEventArgs ev, string tipo)
        {
            double mx = ev.X / K, my = ev.Y / K;
            if (tipo == "down")
            {
                Linea.Focus();
                if (ev.Button != MouseButtons.Left) return;
                if (E.Items.Count == 0) { Elegir(); return; }
                var b = my >= 16 && mx >= X0 ? Bajo(mx, my) : null;
                if (b != null)
                {
                    var it = b.Value.It;
                    if (E.Sel != it.Id) { E.Sel = it.Id; Cambio(); }
                    if (b.Value.Lado != "") Drag = new Arrastre { Modo = "borde", Lado = b.Value.Lado, It = it, X = mx, Ini = it.Ini, Fin = it.Fin, Pos = it.Pos, Dur = it.Dur };
                    else Drag = new Arrastre { Modo = "mover", It = it, X = mx, Y = my, Agarre = TDeX(mx) - it.Pos, Pos = it.Pos, Pista = it.Pista };
                    return;
                }
                // en un hueco o en la regla: mueve el cabezal (y se puede arrastrar)
                Drag = new Arrastre { Modo = "cabezal" };
                Ir(TDeX(mx), false);
                return;
            }
            if (tipo == "move")
            {
                var d = Drag;
                if (d == null)
                {
                    var b = my >= 16 && mx >= X0 ? Bajo(mx, my) : null;
                    Linea.Cursor = b != null && b.Value.Lado != "" ? Cursors.SizeWE : b != null ? Cursors.SizeAll : Cursors.Hand;
                    return;
                }
                if (d.Modo == "cabezal") { Ir(TDeX(mx), false); return; }
                var it = d.It;
                if (d.Modo == "borde")
                {
                    if (!d.Apuntado) { Apuntar(); d.Apuntado = true; }
                    double t = TDeX(mx); var im = Iman(t, it.Id); if (im != null) t = im.Value; d.Iman = im;
                    if (it.Pista == "T")
                    {
                        if (d.Lado == "ini") { double fin = d.Pos + d.Dur; t = Math.Min(fin - 0.2, t); it.Pos = t; it.Dur = fin - t; }
                        else it.Dur = Math.Max(0.2, t - it.Pos);
                    }
                    else if (d.Lado == "ini")
                    {
                        // el principio: el clip empieza más tarde (o más pronto, si hay material) y en las pistas libres se queda en su sitio
                        double ds = (t - d.Pos) * it.Vel;
                        it.Ini = Math.Max(0.0, Math.Min(d.Fin - 0.1, d.Ini + ds));
                        if (it.Pista != "V1") it.Pos = d.Pos + (it.Ini - d.Ini) / it.Vel;
                    }
                    else
                        it.Fin = Math.Min(it.Clip.Info.Dur, Math.Max(it.Ini + 0.1, it.Ini + (t - it.Pos) * it.Vel));
                    if (it.Pista == "V1") Empaquetar();
                    Cache = null; RepintarLinea();
                    Msg($"{RelojTxt(it.Pos)} → {RelojTxt(FinDe(it))}  ({RelojTxt(Dur(it))})");
                    return;
                }
                // mover: a partir de 4 px; se pega a bordes y al cabezal; cambia de pista si la de debajo lo acepta
                if (!d.Movido && Math.Abs(mx - d.X) + Math.Abs(my - d.Y) < 4) return;
                d.Movido = true;
                double pos = Math.Max(0.0, TDeX(mx) - d.Agarre), dur = Dur(it);
                var im2 = Iman(pos, it.Id); d.Iman = null;
                if (im2 != null) { pos = im2.Value; d.Iman = im2; }
                else { im2 = Iman(pos + dur, it.Id); if (im2 != null) { pos = Math.Max(0.0, im2.Value - dur); d.Iman = im2; } }
                var p = CarrilDeY(my); if (p == "" || !Acepta(p, it)) p = d.Pista;
                d.Pista = p; d.Pos = pos;
                d.Vale = p == "V1" || Libre(p, pos, pos + dur, it.Id);
                RepintarLinea();
                Msg(d.Vale ? $"→ {NombrePista(p)} en {RelojTxt(pos)}" : "ahí no cabe: pisaría a otro clip de esa pista", !d.Vale);
                return;
            }
            if (tipo == "up")
            {
                var d = Drag; Drag = null;
                if (d == null) return;
                if (d.Modo == "borde") { Cambio(); Ir(E.T, false); return; }
                if (d.Modo == "mover" && d.Movido)
                {
                    if (!d.Vale) { Msg("No se ha movido: ahí pisaba a otro clip.", true); RepintarLinea(); return; }
                    Apuntar();
                    var it = d.It; var antes = it.Pista;
                    it.Pista = d.Pista;
                    // en VÍDEO 1 se inserta: va delante del clip cuyo centro quede a la derecha de donde se suelta
                    if (d.Pista == "V1") { it.Pos = d.Pos - 0.0005; foreach (var x in De("V1")) if (x.Id != it.Id && x.Pos < d.Pos && x.Pos + Dur(x) / 2 > d.Pos) it.Pos = x.Pos - 0.0005; }
                    else it.Pos = d.Pos;
                    if (antes == "V1" || d.Pista == "V1") Empaquetar();
                    Cambio(); Ir(E.T, false);
                    Msg($"movido a {NombrePista(it.Pista)} ({RelojTxt(it.Pos)}).");
                    return;
                }
                RepintarLinea();
            }
        }
        static void Rueda(MouseEventArgs ev)
        {
            if ((Control.ModifierKeys & Keys.Control) != 0) Zoom(ev.Delta > 0 ? 1.25 : 0.8, TDeX(ev.X / K));
            else { E.Scroll = Math.Max(0.0, E.Scroll - Math.Sign(ev.Delta) * 80 / E.Pps); Cache = null; RepintarLinea(); }
        }

        // ---------- exportar ----------
        internal static void Exportar()
        {
            if (E.Trabajo != null) { Cancelar(); return; }
            var clips = E.Items.Where(x => x.Pista != "T").ToList();
            if (clips.Count == 0) { Msg("Añade primero algún clip (AÑADIR CLIPS o arrastrándolo a la línea).", true); return; }
            foreach (var it in clips) if (it.Voz != "normal" && !(it.Clip.Voz != "" && File.Exists(it.Clip.Voz))) { Msg($"Falta separar la voz de «{it.Clip.Nombre}»: elige otra vez SIN VOZ / SOLO VOZ y espera.", true); return; }
            if (E.Tocando) Play();
            if (Motor.Ff == "") { Msg("Falta ffmpeg: instálalo desde el descargador (te lo abro).", true); Descargador.Mostrar(); return; }
            Directory.CreateDirectory(Tmp);
            double tot = Total(); string TT = Par(tot);
            // tamaño: el del primer vídeo de VÍDEO 1 (o de VÍDEO 2), sin pasar de 1920x1080 y en pares
            var vids = De("V1").Concat(De("V2")).ToList();
            bool hayVideo = vids.Count > 0;
            int W = 0, H = 0, fps = 30;
            if (hayVideo)
            {
                var v0 = vids[0].Clip.Info;
                double w = v0.W, h = v0.H, f = Math.Min(1.0, Math.Min(1920.0 / Math.Max(w, h), 1080.0 / Math.Min(w, h)));
                W = (int)(Math.Round(w * f / 2) * 2); H = (int)(Math.Round(h * f / 2) * 2);
                fps = v0.Fps > 40 ? 60 : 30;
            }
            var ent = new List<string>(); var idx = new Dictionary<string, int>();
            var fc = new List<string>();
            int Entrada(string r) { if (!idx.ContainsKey(r)) { idx[r] = ent.Count; ent.Add(r); } return idx[r]; }
            int Ri(double x) => (int)Math.Round(x);   // como [int] de PowerShell (redondea)
            if (hayVideo)
            {
                fc.Add($"color=c=black:s={W}x{H}:r={fps}:d={TT},format=yuv420p,setsar=1[c0]"); string ult = "c0"; int n = 0;
                foreach (var it in vids)
                {
                    int k = Entrada(it.Clip.Ruta); n++;
                    string ini = Par(it.Ini), fin = Par(it.Fin), vel = Par(it.Vel), pos = Par(it.Pos), esc, xy;
                    if (it.Pista == "V1" || it.Escala >= 1)
                    {
                        esc = $"scale={W}:{H}:force_original_aspect_ratio=decrease,pad={W}:{H}:(ow-iw)/2:(oh-ih)/2"; xy = "0:0";
                    }
                    else
                    {
                        int ew = Ri(W * it.Escala / 2) * 2, eh = Ri(H * it.Escala / 2) * 2, m = Ri(H / 30.0);
                        esc = $"scale={ew}:{eh}:force_original_aspect_ratio=decrease";
                        xy = it.Sitio == "ai" ? $"{m}:{m}" : it.Sitio == "ad" ? $"W-w-{m}:{m}" : it.Sitio == "bi" ? $"{m}:H-h-{m}" : it.Sitio == "bd" ? $"W-w-{m}:H-h-{m}" : "(W-w)/2:(H-h)/2";
                    }
                    fc.Add($"[{k}:v:0]trim=start={ini}:end={fin},setpts=PTS-STARTPTS,setpts=PTS/{vel},{esc},setsar=1,fps={fps},format=yuva420p,setpts=PTS+{pos}/TB[x{n}]");
                    fc.Add($"[{ult}][x{n}]overlay={xy}:eof_action=pass[c{n}]"); ult = "c" + n;
                }
                // textos
                var fuente = RutaFiltro(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Fonts\arialbd.ttf")); int q = 0; var cad = new StringBuilder();
                foreach (var it in De("T"))
                {
                    if (it.Texto.Trim() == "") continue;
                    var tf = Path.Combine(Tmp, $"texto{q}.txt"); File.WriteAllText(tf, it.Texto.Trim(), new UTF8Encoding(false)); q++;
                    int fs = Ri(H / 12.0), mg = Ri(H / 14.0);
                    string y = it.TPos == "arriba" ? mg.ToString() : it.TPos == "centro" ? "(h-th)/2" : $"h-th-{mg}";
                    cad.Append($",drawtext=fontfile={fuente}:textfile={RutaFiltro(tf)}:expansion=none:fontcolor=white:fontsize={fs}:borderw={Math.Max(2, Ri(H / 180.0))}:bordercolor=black:x=(w-tw)/2:y={y}:enable='between(t,{Par(it.Pos)},{Par(FinDe(it))})'");
                }
                fc.Add($"[{ult}]format=yuv420p{cad}[v]");
            }
            // sonido: cada clip (su audio, o su voz/música separadas) en su momento, todo mezclado
            var aS = new StringBuilder(); int na = 0;
            foreach (var it in clips)
            {
                var c = it.Clip;
                string src = it.Voz == "sinvoz" ? c.Mus : it.Voz == "solovoz" ? c.Voz : !string.IsNullOrEmpty(c.Info.ACod) ? c.Ruta : "";
                if (src == "" || it.Vol <= 0) continue;
                int k = Entrada(src); int ms = (int)Math.Round(it.Pos * 1000);
                var a = $"[{k}:a:0]atrim=start={Par(it.Ini)}:end={Par(it.Fin)},asetpts=PTS-STARTPTS";
                if (it.Vel != 1) a += $",atempo={Par(it.Vel)}";
                if (it.Vol != 1) a += $",volume={Par(it.Vol)}";
                a += $",aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo,adelay={ms}:all=1[s{na}]";
                fc.Add(a); aS.Append($"[s{na}]"); na++;
            }
            if (na > 0) fc.Add($"{aS}amix=inputs={na}:duration=longest:normalize=0,apad,atrim=end={TT}[a]");
            else fc.Add($"anullsrc=r=48000:cl=stereo,atrim=end={TT}[a]");
            var fcRuta = Path.Combine(Tmp, "filtro.txt");
            File.WriteAllText(fcRuta, string.Join(";\n", fc), new UTF8Encoding(false));
            var cl0 = hayVideo ? vids[0].Clip : clips[0].Clip; var c0 = cl0.Foto != "" ? cl0.Foto : cl0.Ruta;
            var bas = Regex.Replace(Path.GetFileNameWithoutExtension(c0), @" \(c00l( edit)?( \d+)?\)$", "");
            var ext = hayVideo ? "mp4" : "mp3";
            string sal; int kk = 1;
            do { sal = Path.Combine(Path.GetDirectoryName(c0), bas + (kk == 1 ? " (c00l edit)" : $" (c00l edit {kk})") + "." + ext); kk++; } while (File.Exists(sal));
            E.Salida = sal;
            var arg = new List<string> { "-y", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1" };
            foreach (var r in ent) { arg.Add("-i"); arg.Add(r); }
            arg.Add("-/filter_complex"); arg.Add(fcRuta);
            if (hayVideo) arg.AddRange(new[] { "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", sal });
            else arg.AddRange(new[] { "-map", "[a]", "-c:a", "libmp3lame", "-q:a", "2", sal });
            Msg($"exportando {RelojTxt(tot)}{(hayVideo ? $", {W}x{H} a {fps} fps" : "")}...");
            Lanzar(Motor.Ff, arg, $"EXPORTANDO → {Path.GetFileName(sal)}", tot, () =>
            {
                if (File.Exists(E.Salida))
                {
                    E.Ultimo = E.Salida;
                    Msg(string.Format("hecho en {0:0.0} s: {1}  ({2})", (Environment.TickCount - E.Inicio) / 1000.0, Path.GetFileName(E.Salida), Util.Tam(new FileInfo(E.Salida).Length)));
                    E.GlitchHasta = Environment.TickCount + 700; timer.Start();
                    Gratis.Avisar($"Vídeo exportado: {Path.GetFileName(E.Salida)}");
                }
                else Msg("ffmpeg ha terminado pero no ha dejado el archivo.", true);
            });
        }
        static void AbrirCarpeta()
        {
            var u = E.Ultimo; if (string.IsNullOrEmpty(u) && E.Clips.Count > 0) u = E.Clips[0].Ruta;
            try
            {
                if (!string.IsNullOrEmpty(u) && File.Exists(u)) Process.Start("explorer.exe", $"/select,\"{u}\"");
                else Process.Start("explorer.exe", $"\"{Util.Carpeta()}\"");
            }
            catch (Exception ex) { App.Log("editor carpeta", ex); }
        }

        // ---------- ventana ----------
        static void EstadoPanel()
        {
            if (V == null || V.IsDisposed) return;
            var it = Sel();
            bool clip = it != null && it.Pista != "T", txt = it != null && it.Pista == "T", enc = it != null && it.Pista == "V2";
            foreach (var b in BtnVel) HBoton.Marcar(b, clip && Math.Abs(it.Vel - Num(b.Name)) < 0.01, !clip);
            foreach (var b in BtnVol) HBoton.Marcar(b, clip && Math.Abs(it.Vol - Num(b.Name)) < 0.01, !clip);
            foreach (var b in BtnVoz) HBoton.Marcar(b, clip && it.Voz == b.Name, !clip || string.IsNullOrEmpty(it.Clip.Info.ACod));
            foreach (var b in BtnEsc) HBoton.Marcar(b, enc && Math.Abs(it.Escala - Num(b.Name)) < 0.01, !enc);
            foreach (var b in BtnSit) HBoton.Marcar(b, enc && it.Sitio == b.Name, !enc || it.Escala >= 1);
            foreach (var b in BtnPos) HBoton.Marcar(b, txt && it.TPos == b.Name, !txt);
            cargando = true;
            Txt.Text = txt ? it.Texto ?? "" : ""; Txt.Enabled = txt;
            cargando = false;
            V.Invalidate(new Rectangle((int)(604 * K), (int)(86 * K), (int)(390 * K), (int)(40 * K)));
        }
        static void PintarEstado(Graphics g)
        {
            g.ScaleTransform(K, K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            if (E == null) return;
            float w = LinW;
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold)) using (var fp = G.FntP("Consolas", 8.5))
            using (var rojo = new SolidBrush(Tema.TC(255))) using (var gris = new SolidBrush(G.C(200, 200, 200))) using (var err = new SolidBrush(G.C(255, 70, 70)))
            {
                if (E.Trabajo != null)
                {
                    g.DrawString(E.Trabajo, fe, rojo, 0, 0);
                    string der = "";
                    if (E.Detalle != "") der = E.Detalle;
                    else if (E.Pct > 0.03) { double p = (Environment.TickCount - E.Inicio) / 1000.0; der = "faltan " + Util.Reloj(Math.Max(0, p / E.Pct - p)); }
                    if (der != "") { float wd = g.MeasureString(der, fp).Width; g.DrawString(der, fp, gris, w - wd, 1); }
                    g.FillRectangle(Brushes.Black, 0, 16, w, 13);
                    double pct = Math.Max(0.0, Math.Min(1.0, E.Pct));
                    if (pct > 0)
                        using (var deg = new LinearGradientBrush(new RectangleF(0, 16, (float)Math.Max(1.0, w * pct), 13), Tema.TC(110), Tema.TCL(20), LinearGradientMode.Horizontal))
                            g.FillRectangle(deg, 0, 16, (float)(w * pct), 13);
                    using (var pen = new Pen(Tema.TC(255), 1)) g.DrawRectangle(pen, 0, 16, w - 1, 13);
                    var tp = (pct * 100).ToString("0") + "%";
                    using (var fb = G.FntP("Arial Black", 8)) { var sz = g.MeasureString(tp, fb); g.DrawString(tp, fb, Brushes.White, (w - sz.Width) / 2, 15); }
                }
                else
                {
                    g.DrawString(E.Msg ?? "", fp, E.MsgRojo ? err : gris, 0, 2);
                    var atajos = "arrastra los clips para moverlos (también a otra pista) y sus bordes para recortar · rueda: desplazar · Ctrl+rueda: zoom · espacio ▶ · S cortar · Supr borrar · Ctrl+Z deshacer";
                    using (var fq = G.FntP("Arial", 7)) using (var bq = new SolidBrush(G.C(90, 90, 90))) g.DrawString(atajos, fq, bq, 0, 17);
                }
            }
        }
        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(K, K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var rojo = Tema.TC(255);
            Tema.Marco(g, EdiW, EdiH);
            using (var pen = new Pen(rojo, 2)) g.DrawRectangle(pen, 1, 1, EdiW - 2, EdiH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, EdiW - 12, 46); g.DrawLine(pen, 12, 682, EdiW - 12, 682); }
            var nombre = "Editor de vídeo"; var txt = nombre; int dx = 0;
            if (E != null && Environment.TickCount < E.GlitchHasta)
            {
                var ch = txt.ToCharArray(); const string raras = "#@$%01!?/\\";
                for (int n = 0; n < ch.Length; n++) if (App.Rnd.Next(4) == 0) ch[n] = raras[App.Rnd.Next(raras.Length)];
                txt = new string(ch); dx = App.Rnd.Next(-3, 4);
            }
            var (ft, ty) = Tema.FuenteNombre(g, nombre, EdiW - 620);
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(rojo))
            using (var fs = G.FntP("Arial", 8, FontStyle.Bold)) using (var os = new SolidBrush(Tema.TC(140)))
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold)) using (var fp = G.FntP("Consolas", 8.5)) using (var claro = new SolidBrush(G.C(200, 200, 200)))
            {
                g.DrawString(txt, ft, Tema.PincelSombra(sombra), 14 + 2 + dx, ty + 2); g.DrawString(txt, ft, Tema.PincelNombre(br), 14 + dx, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                foreach (var (t, y) in new[] { ("VELOCIDAD", 128), ("VOLUMEN", 178), ("VOZ / MÚSICA (IA)", 228), ("ENCIMA (VÍDEO 2): TAMAÑO Y SITIO", 278), ("TEXTO", 328) }) g.DrawString(t, fe, br, 608, y);
                if (E != null)
                {
                    var it = Sel();
                    if (it != null)
                    {
                        g.DrawString($"{NombrePista(it.Pista)}  ·  en {RelojTxt(it.Pos)}  ·  dura {RelojTxt(Dur(it))}", fe, br, 608, 90);
                        using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        {
                            var d2 = it.Pista == "T" ? "texto: escríbelo abajo" : $"{it.Clip.Nombre}  ·  {RelojTxt(it.Ini)} → {RelojTxt(it.Fin)} del archivo";
                            g.DrawString(d2, fp, claro, new RectangleF(608, 106, 376, 16), fmt);
                        }
                    }
                    else g.DrawString("elige un clip en la línea de tiempo", fp, claro, 608, 98);
                    using (var ftt = G.FntP("Consolas", 10.5, FontStyle.Bold)) g.DrawString($"{RelojTxt(E.T)} / {RelojTxt(Total())}", ftt, Brushes.White, 162, 431);
                }
            }
        }

        public static void Mostrar(string ruta = null)
        {
            try { MostrarDentro(ruta); }
            catch (Exception ex) { App.Log("editor Mostrar", ex); }
        }
        static void MostrarDentro(string ruta)
        {
            E ??= new Estado();
            if (timer == null) { timer = new Timer { Interval = 40 }; timer.Tick += (s, e) => { try { Tick(); } catch (Exception ex) { App.Log("editor tick", ex); E.Msg = "Error interno del editor: " + ex.Message; E.MsgRojo = true; RepintarEstado(); } }; }
            if (V != null && !V.IsDisposed)
            {
                V.Show(); VentanaHerr.AlaVista(V); V.Activate();
                if (!string.IsNullOrEmpty(ruta)) Anadir(new[] { ruta });
                E.GlitchHasta = Environment.TickCount + 400; timer.Start(); return;
            }
            saliendo = false;
            var f = new Form
            {
                Text = "c00lgui vide0 edit0r", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), KeyPreview = true, AllowDrop = true,
                ClientSize = new Size(EdiW, EdiH), TopMost = App.Aj?.Encima ?? false
            };
            if (App.Panel != null && !App.Panel.IsDisposed) f.Owner = App.Panel;
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", EdiW - 40, 10, 28, 28, Esconder, 10); cerrar.ForeColor = Tema.TC(255);
            // barra de arriba
            var bAdd = HBoton.Nuevo("+ AÑADIR CLIPS", 16, 54, 150, 30, Elegir);
            var bUndo = HBoton.Nuevo("DESHACER", 172, 54, 100, 30, Deshacer);
            var bCar = HBoton.Nuevo("ABRIR CARPETA", 658, 54, 150, 30, AbrirCarpeta, 8.5);
            BtnExp = HBoton.Nuevo("EXPORTAR", 814, 54, 170, 30, Exportar, 11);
            BtnExp.Font = G.Fnt("Arial Black", 11);
            // vista previa (WPF): VÍDEO 1 a pantalla completa, VÍDEO 2 encima, textos arriba/centro/abajo
            var marco = new Panel { BackColor = Tema.TC(120), Location = new Point(16, 92), Size = new Size(578, 326) };
            var eh = new System.Windows.Forms.Integration.ElementHost { Location = new Point(1, 1), Size = new Size(576, 324), BackColor = Color.Black };
            var vb = new WC.Viewbox { Stretch = WM.Stretch.Uniform };
            var gr = new WC.Grid { Width = 640, Height = 360, Background = WM.Brushes.Black, ClipToBounds = true };
            Jugs = new List<Jug>();
            foreach (var n in new[] { 1, 2 })
            {
                var me = new WC.MediaElement { LoadedBehavior = WC.MediaState.Manual, UnloadedBehavior = WC.MediaState.Manual, ScrubbingEnabled = true, Stretch = WM.Stretch.Uniform, IsMuted = Mudo };
                var j = new Jug { Pista = n == 1 ? "V1" : "V2", Video = true, Me = me };
                me.MediaOpened += (s, e) => Seguro("abierto", () => JugAbierto(j)); me.MediaFailed += (s, e) => Seguro("fallo", () => JugFallo(j));
                if (n == 2) me.Margin = new System.Windows.Thickness(12);
                gr.Children.Add(me); Jugs.Add(j);
            }
            var sa = new WC.TextBlock { Foreground = WM.Brushes.Gray, FontSize = 40, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = System.Windows.VerticalAlignment.Center };
            gr.Children.Add(sa); SoloAudio = sa;
            Textos = new Dictionary<string, WC.TextBlock>();
            foreach (var sitio in new[] { "arriba", "centro", "abajo" })
            {
                var tb = new WC.TextBlock
                {
                    Foreground = WM.Brushes.White, FontSize = 30, FontWeight = System.Windows.FontWeights.Bold, FontFamily = new WM.FontFamily("Arial"),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = sitio == "arriba" ? System.Windows.VerticalAlignment.Top : sitio == "centro" ? System.Windows.VerticalAlignment.Center : System.Windows.VerticalAlignment.Bottom,
                    Margin = new System.Windows.Thickness(10, 26, 10, 26), TextAlignment = System.Windows.TextAlignment.Center, TextWrapping = System.Windows.TextWrapping.Wrap,
                    Effect = new WM.Effects.DropShadowEffect { Color = WM.Colors.Black, ShadowDepth = 0, BlurRadius = 7, Opacity = 1 }
                };
                gr.Children.Add(tb); Textos[sitio] = tb;
            }
            vb.Child = gr; eh.Child = vb; marco.Controls.Add(eh); Grid = gr; Marco = marco;
            foreach (var p in new[] { "V1", "V2", "A1", "A2" })
            {
                var mp = new WM.MediaPlayer { IsMuted = Mudo };
                var j = new Jug { Pista = p, Video = false, Mp = mp };
                mp.MediaOpened += (s, e) => Seguro("abierto", () => JugAbierto(j)); mp.MediaFailed += (s, e) => Seguro("fallo", () => JugFallo(j));
                Jugs.Add(j);
            }
            // reproducción y corte
            var bIni = HBoton.Nuevo("⏮", 16, 424, 42, 30, () => Ir(0.0, E.Tocando), 11);
            BtnPlay = HBoton.Nuevo("▶", 62, 424, 50, 30, Play, 12);
            var bFin = HBoton.Nuevo("⏭", 116, 424, 42, 30, () => Ir(Math.Max(0.0, Total() - 0.05), false), 11);
            var bCor = HBoton.Nuevo("CORTAR AQUÍ", 316, 424, 84, 30, Cortar, 8);
            var bAnt = HBoton.Nuevo("BORRAR ANTES", 404, 424, 84, 30, () => Recortar("antes"), 7.5);
            var bDes = HBoton.Nuevo("BORRAR DESPUÉS", 492, 424, 84, 30, () => Recortar("despues"), 7);
            var bBor = HBoton.Nuevo("BORRAR CLIP", 580, 424, 84, 30, Borrar, 7.5);
            var bTxt = HBoton.Nuevo("+ TEXTO", 672, 424, 84, 30, TextoNuevo, 8.5);
            // con el texto de GDI estos rótulos no caben en una línea y la segunda se cortaba ("BORRAR" a secas): GDI+ los deja en dos
            foreach (var b in new[] { bCor, bAnt, bDes, bBor }) b.UseCompatibleTextRendering = true;
            var bZm = HBoton.Nuevo("−", 780, 424, 34, 30, () => Zoom(0.67), 12);
            var bZp = HBoton.Nuevo("+", 818, 424, 34, 30, () => Zoom(1.5), 12);
            var bZa = HBoton.Nuevo("VER TODO", 856, 424, 128, 30, Ajustar, 8.5);
            // panel del clip elegido (derecha)
            List<Button> Fila(IEnumerable<(string v, string t)> l, int x, int y, int w, int h, int paso, double tam, Action<string> acc)
            {
                var r = new List<Button>();
                foreach (var (v, t) in l) { var b = HBoton.Nuevo(t, x, y, w, h, () => acc(v), tam); b.Name = v; r.Add(b); x += paso; }
                return r;
            }
            BtnVel = Fila(new[] { ("0.5", "0.5x"), ("1", "1x"), ("1.5", "1.5x"), ("2", "2x") }, 608, 144, 91, 28, 95, 9, v => Poner("Vel", Num(v)));
            BtnVol = Fila(new[] { ("0", "MUDO"), ("0.5", "50%"), ("1", "100%"), ("1.5", "150%") }, 608, 194, 91, 28, 95, 9, v => Poner("Vol", Num(v)));
            BtnVoz = Fila(new[] { ("normal", "NORMAL"), ("sinvoz", "SIN VOZ"), ("solovoz", "SOLO VOZ") }, 608, 244, 122, 28, 127, 8.5, Voz);
            BtnEsc = Fila(new[] { ("1", "100%"), ("0.5", "50%"), ("0.33", "33%") }, 608, 294, 56, 28, 60, 8.5, v => Poner("Escala", Num(v)));
            BtnSit = Fila(new[] { ("ai", "↖"), ("ad", "↗"), ("centro", "●"), ("bi", "↙"), ("bd", "↘") }, 794, 294, 34, 28, 38, 10, v => Poner("Sitio", v));
            var mt = new Panel { BackColor = Tema.TC(255), Location = new Point(608, 344), Size = new Size(376, 28) };
            var dt = new Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(374, 26) };
            var txt = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 10), Location = new Point(7, 5), Size = new Size(360, 18) };
            txt.TextChanged += (s, e) => Seguro("texto", () =>
            {
                if (cargando) return;
                var it = Sel();
                if (it != null && it.Pista == "T")
                {
                    if (!txtApuntado) { Apuntar(); txtApuntado = true; }
                    it.Texto = Txt.Text; Cache = null; Sincronizar(false); RepintarLinea();
                }
            });
            txt.Enter += (s, e) => txtApuntado = false;
            txt.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Linea.Focus(); } };
            dt.Controls.Add(txt); mt.Controls.Add(dt); Txt = txt;
            BtnPos = Fila(new[] { ("arriba", "ARRIBA"), ("centro", "CENTRO"), ("abajo", "ABAJO") }, 608, 378, 122, 26, 127, 8, v => Poner("TPos", v));
            // línea de tiempo (lienzo propio) y estado
            var lin = new EdiLienzo { BackColor = Color.Black, Location = new Point(16, 464), Size = new Size(LinW, LinH) };
            lin.Paint += (s, e) => Seguro("pintar línea", () => PintarLinea(e.Graphics));
            lin.MouseDown += (s, e) => Seguro("ratón", () => LineaRaton(e, "down"));
            lin.MouseMove += (s, e) => Seguro("ratón", () => LineaRaton(e, "move"));
            lin.MouseUp += (s, e) => Seguro("ratón", () => LineaRaton(e, "up"));
            lin.MouseWheel += (s, e) => Seguro("rueda", () => Rueda(e));
            lin.MouseEnter += (s, e) => { if (!(V.ActiveControl is TextBox)) Linea.Focus(); };
            Linea = lin;
            var est = new PictureBox { BackColor = Tema.F, Location = new Point(16, 688), Size = new Size(LinW, 30) };
            est.Paint += (s, e) => Seguro("pintar estado", () => PintarEstado(e.Graphics)); EstadoPb = est;

            f.Controls.AddRange(new Control[] { cerrar, bAdd, bUndo, bCar, BtnExp, marco, bIni, BtnPlay, bFin, bCor, bAnt, bDes, bBor, bTxt, bZm, bZp, bZa });
            f.Controls.AddRange(BtnVel.Concat(BtnVol).Concat(BtnVoz).Concat(BtnEsc).Concat(BtnSit).ToArray());
            f.Controls.Add(mt); f.Controls.AddRange(BtnPos.ToArray()); f.Controls.Add(lin); f.Controls.Add(est);
            // soltar archivos: en la línea de tiempo van a la pista y al momento donde se suelten; en el resto, como AÑADIR
            DragEventHandler entra = (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragEventHandler suelta = (s, e) =>
            {
                var l = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (l != null && l.Length > 0) { V.Activate(); Anadir(l.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)); }
            };
            foreach (Control c in new Control[] { f }.Concat(f.Controls.Cast<Control>()))
                if (c != lin) { c.AllowDrop = true; c.DragEnter += entra; c.DragDrop += suelta; }
            lin.AllowDrop = true; lin.DragEnter += entra;
            lin.DragDrop += (s, e) =>
            {
                var l = e.Data.GetData(DataFormats.FileDrop) as string[]; if (l == null || l.Length == 0) return;
                var pt = Linea.PointToClient(new Point(e.X, e.Y)); double mx = pt.X / K, my = pt.Y / K;
                V.Activate();
                Anadir(l.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase), CarrilDeY(my), mx >= X0 ? TDeX(mx) : -1.0);
            };
            f.Paint += (s, e) => Seguro("pintar", () => PintarVentana(e.Graphics));
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastreVentana = e.Location; };
            f.MouseMove += (s, e) => { if (arrastreVentana != null && e.Button == MouseButtons.Left) { V.Left += e.X - arrastreVentana.Value.X; V.Top += e.Y - arrastreVentana.Value.Y; } };
            f.MouseUp += (s, e) => arrastreVentana = null;
            f.KeyDown += (s, e) => Seguro("tecla", () =>
            {
                var k = e.KeyCode;
                if (k == Keys.Escape) { Esconder(); return; }
                if (V.ActiveControl is TextBox) return;
                bool hecho = true;
                if (k == Keys.Space) Play();
                else if (k == Keys.S) Cortar();
                else if (k == Keys.Delete) Borrar();
                else if (k == Keys.Z && e.Control) Deshacer();
                else if (k == Keys.Left) Ir(E.T - 1, E.Tocando);
                else if (k == Keys.Right) Ir(E.T + 1, E.Tocando);
                else hecho = false;
                if (hecho) { e.Handled = true; e.SuppressKeyPress = true; }
            });
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Esconder(); } };
            f.FormClosed += (s, e) => { foreach (var j in Jugs ?? new List<Jug>()) try { j.Stop(); j.Close(); } catch { } Jugs = null; };
            G.Escalar(f);
            // al lado del panel (a la derecha si cabe; si no, a la izquierda)
            var pan = App.Panel;
            if (SitioVentana != null) f.Location = SitioVentana.Value;
            else if (pan != null && !pan.IsDisposed)
            {
                var wa = Screen.FromControl(pan).WorkingArea;
                int x = pan.Right + f.Width + 8 <= wa.Right ? pan.Right + 8 : pan.Left - f.Width - 8 >= wa.Left ? pan.Left - f.Width - 8 : Math.Max(wa.Left, wa.Right - f.Width);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(pan.Top, wa.Bottom - f.Height)));
            }
            else { var wa = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2); }
            V = f; Cache = null;
            Herramientas.Registrar(f);
            f.Show();
            EstadoPanel();
            if (!string.IsNullOrEmpty(ruta)) Anadir(new[] { ruta });
            E.GlitchHasta = Environment.TickCount + 600; timer.Start();
        }
        internal static void Esconder()
        {
            if (E != null && E.Tocando) Play();
            if (V != null && !V.IsDisposed) V.Hide();
        }
        public static void CerrarTodo()
        {
            if (E != null)
            {
                try { Cancelar(); } catch { }
                try { if (E.ColaProc != null && !E.ColaProc.HasExited) E.ColaProc.Kill(); } catch { }
            }
            timer?.Stop();
            foreach (var j in Jugs ?? new List<Jug>()) try { j.Stop(); j.Close(); } catch { }
            if (V != null && !V.IsDisposed) { saliendo = true; try { V.Close(); V.Dispose(); } catch { } }
        }
    }
}
