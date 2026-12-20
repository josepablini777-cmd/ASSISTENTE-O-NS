using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Exe
{
    // Pestaña DESCARGAR del editor: buscar en YouTube y bajar vídeo o sonido con yt-dlp (el motor del Descargador).
    // Lo bajado va a la carpeta de descargas y entra en MEDIOS. Cada descarga es su propio proceso (no usa «Largo»,
    // así se puede seguir editando y bajar varias a la vez); la IA de voz/música sí va por Separar, uno a la vez.
    public static partial class EditorNuevo
    {
        static readonly Dictionary<string, Process> bajando = new Dictionary<string, Process>();
        static readonly HashSet<string> bajarCancelado = new HashSet<string>();
        static string CarpetaBajar { get { var c = EnPrueba ? Sub("bajadas") : Util.Carpeta(); Directory.CreateDirectory(c); return c; } }

        static async Task<object> Bajar(string que, Dictionary<string, object> d)
        {
            string S(string k) => D.Str(D.Get(d, k)) ?? "";
            switch (que)
            {
                case "bajarHay": return new Dictionary<string, object> { ["motor"] = Motor.Yt != "", ["carpeta"] = CarpetaBajar };
                case "bajarMotor": if (!EnPrueba) Descargador.InstalarMotor(); return null;
                case "buscarYt": return await BuscarYt(S("q"));
                case "bajar": return Empezar(S("id"), S("url"), S("modo") == "audio");
                case "bajarCancelar":
                    {
                        Process p; lock (bajando) { bajando.TryGetValue(S("id"), out p); if (p != null) bajarCancelado.Add(S("id")); }
                        Matar(p); return null;
                    }
                case "guardarSeparado":
                    {
                        var r = RutaDe(S("medio")) ?? throw new Aviso("no encuentro el archivo");
                        bool voz = S("cual") == "voz"; var de = Base(r) + (voz ? "_voz.wav" : "_musica.wav");
                        if (!File.Exists(de)) throw new Aviso("la IA no ha dejado el archivo");
                        var a = Path.Combine(Path.GetDirectoryName(r), Path.GetFileNameWithoutExtension(r) + (voz ? " (solo voz)" : " (solo música)") + ".wav");
                        await Task.Run(() => File.Copy(de, a, true));
                        return await Registrar(new[] { a });
                    }
            }
            return null;
        }

        static async Task<object> BuscarYt(string q)
        {
            q = (q ?? "").Trim(); if (q == "") return new object[0];
            if (Motor.Yt == "") throw new Aviso("falta el motor de descargas");
            var a = new List<string> { "ytsearch12:" + q, "--flat-playlist", "--no-warnings", "--encoding", "utf-8", "--print", "C00LR|%(id)s|%(duration)s|%(channel,uploader)s|%(title)s" };
            return await Task.Run(() =>
            {
                using (var p = Nuevo(Motor.Yt, a))
                {
                    p.Start(); var e = p.StandardError.ReadToEndAsync(); var o = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(45000)) { Matar(p); throw new Aviso("YouTube tarda demasiado en contestar"); }
                    var l = new List<object>();
                    foreach (var x in o.Split('\n'))
                    {
                        var m = Regex.Match(x.Trim(), @"^C00LR\|([\w-]{6,})\|([^|]*)\|([^|]*)\|(.*)$"); if (!m.Success) continue;
                        l.Add(new Dictionary<string, object> { ["id"] = m.Groups[1].Value, ["dur"] = Util.Num(m.Groups[2].Value), ["canal"] = m.Groups[3].Value == "NA" ? "" : m.Groups[3].Value, ["titulo"] = m.Groups[4].Value });
                    }
                    if (l.Count == 0 && p.ExitCode != 0) throw new Aviso(Descargador.Traducir(UltimoError(e.Result) ?? "no se ha podido buscar. ¿Hay internet?"));
                    return (object)l.ToArray();
                }
            });
        }
        static string UltimoError(string t) => (t ?? "").Split('\n').Select(x => Regex.Match(x.Trim(), @"^ERROR:\s*(.*)$")).Where(m => m.Success).Select(m => m.Groups[1].Value).LastOrDefault();

        static bool Empezar(string id, string url, bool audio)
        {
            if (!Regex.IsMatch(id, @"^\w{1,40}$")) throw new Aviso("descarga sin nombre");
            if (Regex.IsMatch(url, @"^[\w-]{11}$")) url = "https://www.youtube.com/watch?v=" + url;
            if (!Regex.IsMatch(url, @"^https?://\S+$")) throw new Aviso("eso no es un enlace (tiene que empezar por http)");
            string yt = Motor.Yt, ff = Motor.Ff, de = Motor.De;
            if (yt == "") throw new Aviso("falta el motor de descargas");
            var a = new List<string> { "--newline", "--progress", "--color", "never", "--no-simulate", "--no-mtime", "--encoding", "utf-8", "--no-playlist",
                "--progress-template", "download:C00L|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s",
                "--print", "before_dl:C00LTIT|%(title)s", "--print", "after_move:C00LFIN|%(filepath)s",
                "-o", Path.Combine(CarpetaBajar, "%(title).150B [%(id)s].%(ext)s"), "--ffmpeg-location", Path.GetDirectoryName(ff) };
            if (de != "") a.AddRange(new[] { "--js-runtimes", "deno:" + de });
            if (audio) a.AddRange(new[] { "-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", "0" });
            else a.AddRange(new[] { "-f", "bv*+ba/b", "-S", "res:1080,fps,vcodec:h264,acodec:m4a", "--merge-output-format", "mp4" });
            a.Add(url);
            var p = Nuevo(yt, a);
            string fin = null, tit = "", ultErr = null; int parte = 1, visto = 0; double antes = 0;
            void Avisa(Dictionary<string, object> x) { x["id"] = id; Enviar("bajar", x); }
            p.OutputDataReceived += (s, e) =>
            {
                var l = e.Data?.Trim(); if (string.IsNullOrEmpty(l)) return; Match m;
                if (l.StartsWith("C00LTIT|")) { tit = l.Substring(8); Avisa(new Dictionary<string, object> { ["titulo"] = tit }); }
                else if (l.StartsWith("C00LFIN|")) fin = l.Substring(8);
                else if ((m = Regex.Match(l, @"^C00L\|([^|]*)\|([^|]*)\|([^|]*)\|([^|]*)")).Success)
                {
                    double got = Util.Num(m.Groups[1].Value), tot = Util.Num(m.Groups[2].Value); if (!(tot > 0)) tot = Util.Num(m.Groups[3].Value);
                    double vel = Util.Num(m.Groups[4].Value), f = tot > 0 ? Math.Min(1, got / tot) : 0;
                    if (f + 0.3 < antes) parte++; antes = f;
                    if (unchecked(Environment.TickCount - visto) < 150 && f < 1) return; visto = Environment.TickCount;
                    var t = (audio ? "sonido" : parte == 1 ? "imagen" : "sonido") + $" {f * 100:0} %" + (vel > 0 ? $" · {vel / 1048576:0.0} MB/s" : "");
                    Avisa(new Dictionary<string, object> { ["pct"] = audio ? f : Math.Min(1, (Math.Min(parte, 2) - 1 + f) / 2), ["txt"] = t });
                }
            };
            p.ErrorDataReceived += (s, e) => { var m = Regex.Match(e.Data ?? "", @"^ERROR:\s*(.*)$"); if (m.Success) ultErr = m.Groups[1].Value; };
            p.EnableRaisingEvents = true;
            p.Exited += async (s, e) =>
            {
                bool cancel; int code = -1;
                try { p.WaitForExit(); code = p.ExitCode; } catch { }
                lock (bajando) { bajando.Remove(id); cancel = bajarCancelado.Remove(id); }
                try { p.Dispose(); } catch { }
                try
                {
                    if (cancel) { BorrarPartes(); Avisa(new Dictionary<string, object> { ["error"] = "cancelado" }); return; }
                    if (code != 0 || fin == null || !File.Exists(fin)) { Avisa(new Dictionary<string, object> { ["error"] = Descargador.Traducir(ultErr ?? "no se ha podido bajar") }); return; }
                    Avisa(new Dictionary<string, object> { ["txt"] = "preparando…", ["pct"] = 1.0 });
                    Avisa(new Dictionary<string, object> { ["fin"] = true, ["medios"] = await Registrar(new[] { fin }) });
                }
                catch (Exception ex) { App.Log("editor bajar", ex); Avisa(new Dictionary<string, object> { ["error"] = ex.Message }); }
            };
            // al cancelar, yt-dlp deja trozos .part: fuera (solo los de este vídeo, que llevan su [id] en el nombre)
            void BorrarPartes()
            {
                try
                {
                    var vid = Regex.Match(url, @"(?:v=|youtu\.be/|shorts/)([\w-]{11})").Groups[1].Value; if (vid == "") return;
                    foreach (var f in Directory.GetFiles(CarpetaBajar, "*[" + vid + "]*")) if (Regex.IsMatch(f, @"\.(part|ytdl|part-Frag\d+)$|\.f\d+\.\w+$")) try { File.Delete(f); } catch { }
                }
                catch { }
            }
            lock (bajando) bajando[id] = p;
            try { p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine(); }
            catch (Exception ex) { lock (bajando) bajando.Remove(id); throw new Aviso("no se pudo arrancar yt-dlp: " + ex.Message); }
            return true;
        }
        // al cerrar el editor, las descargas a medias se paran
        static void PararBajadas() { Process[] l; lock (bajando) { l = bajando.Values.ToArray(); foreach (var k in bajando.Keys) bajarCancelado.Add(k); } foreach (var p in l) Matar(p); }
    }
}
