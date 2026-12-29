// Ver juntos: preparar el vídeo de uno para el reproductor (el motor de Edge). Lo que Edge abre se usa tal cual; si solo es la caja (MKV con H.264) se cambia de caja sin tocar la imagen, y si no, se convierte.
// Lo preparado va a juntos\ver y se borra al cerrar. El archivo de la persona nunca se toca. Subtítulos: los de dentro y los .srt/.ass/.vtt que haya al lado con el mismo nombre.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public class JuntosPeli
    {
        public class Pista { public int N; public string Nombre = "", Cod = "", Archivo = "", Vtt = ""; public bool Suya; }
        public string Ruta = "", Nombre = "", Huella = "", Listo = "", Video = "", Pix = ""; public double Dur; public int Alto, Ancho; public bool Audio0 = true; public int Sonido; public List<Pista> Sonidos = new List<Pista>(), Subs = new List<Pista>();
        static string Ver => Path.Combine(Sala.Dir, "ver"); static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static void Limpia() { try { if (Directory.Exists(Ver)) foreach (var f in Directory.GetFiles(Ver)) try { File.Delete(f); } catch { } } catch { } }

        static string Idioma(string l) => (l ?? "").ToLowerInvariant() switch { "spa" or "es" or "esp" => "Español", "eng" or "en" => "Inglés", "jpn" or "ja" => "Japonés", "fre" or "fra" or "fr" => "Francés", "ger" or "deu" or "de" => "Alemán", "ita" or "it" => "Italiano", "por" or "pt" => "Portugués", "kor" or "ko" => "Coreano", "chi" or "zho" or "zh" => "Chino", "rus" or "ru" => "Ruso", "cat" or "ca" => "Catalán", "glg" or "gl" => "Gallego", "baq" or "eus" or "eu" => "Euskera", _ => "" };
        public static JuntosPeli Mira(string ruta)
        {
            if (Motor.Fp == "") throw new Web.Error(0, "falta el motor de vídeos: instálalo en Ajustes > Descargas."); var p = new JuntosPeli { Ruta = ruta, Nombre = Path.GetFileNameWithoutExtension(ruta) }; string o;
            using (var x = Process.Start(new ProcessStartInfo(Motor.Fp, Util.Args(new[] { "-v", "error", "-show_entries", "format=duration:stream=index,codec_type,codec_name,pix_fmt,width,height,duration:stream_tags=language,title,DURATION:stream_disposition=default,attached_pic", "-of", "json", ruta })) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 }))
            { var t = x.StandardOutput.ReadToEndAsync(); if (!x.WaitForExit(15000)) { try { x.Kill(); } catch { } throw new Web.Error(0, "ese vídeo no se deja leer."); } o = t.Result; }
            var j = D.Dic(Web.Js.DeserializeObject(o)); p.Dur = Util.Num(D.Str(D.Get(D.Dic(D.Get(j, "format")), "duration")) ?? "0"); int na = 0, ns = 0;
            foreach (var s in D.Arr(D.Get(j, "streams")).Select(D.Dic))
            {
                string ti = D.Str(D.Get(s, "codec_type")), co = D.Str(D.Get(s, "codec_name")) ?? ""; var tg = D.Dic(D.Get(s, "tags")); var di = D.Dic(D.Get(s, "disposition")); string id = Idioma(D.Str(D.Get(tg, "language"))), tt = Sala.Limpio(D.Str(D.Get(tg, "title")), 40);
                if (ti == "video" && p.Video == "" && D.Int(D.Get(di, "attached_pic")) != 1) { p.Video = co; p.Pix = D.Str(D.Get(s, "pix_fmt")) ?? ""; p.Ancho = D.Int(D.Get(s, "width")); p.Alto = D.Int(D.Get(s, "height")); double du = Util.Num(D.Str(D.Get(s, "duration")) ?? "0"); if (du < 1 && TimeSpan.TryParse(Regex.Replace(D.Str(D.Get(tg, "DURATION")) ?? "", @"(\.\d{7})\d+$", "$1"), Inv, out var ts)) du = ts.TotalSeconds; if (du >= 1) p.Dur = du; }   // la del vídeo: un subtítulo largo alarga la del archivo
                else if (ti == "audio") { if (D.Int(D.Get(di, "default")) == 1 && !p.Sonidos.Any(q => q.Suya)) p.Sonido = na; p.Sonidos.Add(new Pista { N = na, Cod = co, Suya = D.Int(D.Get(di, "default")) == 1, Nombre = string.Join(" · ", new[] { id == "" ? "Sonido " + (na + 1) : id, tt }.Where(q => q != "").Distinct()) }); na++; }
                else if (ti == "subtitle") { if (co is "subrip" or "ass" or "ssa" or "mov_text" or "webvtt" or "text") p.Subs.Add(new Pista { N = ns, Cod = co, Nombre = string.Join(" · ", new[] { id == "" ? "Subtítulos " + (ns + 1) : id, tt }.Where(q => q != "").Distinct()) }); ns++; }   // los de imagen (PGS, DVD) no se pueden pasar a letra
            }
            if (p.Video == "" || p.Dur < 1) throw new Web.Error(0, "eso no es un vídeo que sepa abrir.");
            try { var d = Path.GetDirectoryName(ruta); foreach (var f in Directory.GetFiles(d).Where(f => Path.GetFileName(f).StartsWith(p.Nombre, StringComparison.OrdinalIgnoreCase) && new[] { ".srt", ".ass", ".ssa", ".vtt" }.Contains(Path.GetExtension(f).ToLowerInvariant())).Take(8)) { var r = Path.GetFileNameWithoutExtension(f).Substring(p.Nombre.Length).Trim('.', ' ', '_', '-'); p.Subs.Insert(0, new Pista { N = -1, Archivo = f, Nombre = Idioma(r) != "" ? Idioma(r) : r == "" ? "Los de al lado" : Sala.Limpio(r, 30) }); } } catch { }
            using (var f = File.OpenRead(ruta)) using (var s = SHA256.Create()) { var b = new byte[1 << 20]; int n = f.Read(b, 0, b.Length); s.TransformBlock(b, 0, n, null, 0); if (f.Length > b.Length * 2) f.Position = f.Length - b.Length; n = f.Read(b, 0, b.Length); s.TransformBlock(b, 0, n, null, 0); var l = BitConverter.GetBytes(f.Length); s.TransformFinalBlock(l, 0, 8); p.Huella = BitConverter.ToString(s.Hash).Replace("-", "").ToLowerInvariant().Substring(0, 32); }
            return p;
        }
        bool ImagenVale(bool hevc) => Video == "h264" && Pix is "yuv420p" or "yuvj420p" && Video == "h264" || Video is "vp8" or "vp9" or "av1" || Video == "hevc" && hevc && Pix is "yuv420p" or "yuv420p10le" && Video == "hevc" && hevc;
        string ArchivoDe(int sonido) => Path.Combine(Ver, Huella + "_" + sonido + ".mp4");
        /// ¿lo abre Edge tal cual?
        bool TalCual(bool hevc) { var e = Path.GetExtension(Ruta).ToLowerInvariant(); var a = Sonidos.Count == 0 ? "" : Sonidos[0].Cod; return Sonido == 0 && ImagenVale(hevc) && (e is ".mp4" or ".m4v" or ".mov" && Video is "h264" or "av1" or "vp9" or "hevc" && a is "" or "aac" or "mp3" or "opus" or "flac" || e == ".webm" && Video is "vp8" or "vp9" or "av1" && a is "" or "opus" or "vorbis"); }

        /// hevc = si el Edge de este PC sabe abrirlo. va(0..1)
        public async Task Prepara(bool hevc, Action<double, string> va, CancellationToken ct)
        {
            Directory.CreateDirectory(Ver); if (TalCual(hevc)) { Listo = Ruta; return; } var sal = ArchivoDe(Sonido); if (File.Exists(sal)) { Listo = sal; return; }
            bool copia = ImagenVale(hevc) && Video != "vp8"; long pesa = new FileInfo(Ruta).Length, hace = copia ? pesa + (300L << 20) : (long)(Dur * 1100000) + (300L << 20), libre = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Ver))).AvailableFreeSpace;
            if (libre < hace + (1L << 30)) throw new Web.Error(0, $"para prepararlo hacen falta {Util.Tam(hace + (1L << 30))} libres un rato, y quedan {Util.Tam(libre)}.");
            var formas = copia ? new[] { new[] { "copy" } } : new[] { new[] { "h264_nvenc", "-preset", "p4", "-cq", "23", "-b:v", "0" }, new[] { "h264_amf", "-quality", "balanced", "-rc", "cqp", "-qp_i", "22", "-qp_p", "24" }, new[] { "h264_qsv", "-global_quality", "23" }, new[] { "libx264", "-preset", "veryfast", "-crf", "21" } }; string dijo = "";
            foreach (var f in formas)
            {
                var a = new List<string> { "-y", "-v", "error", "-nostdin", "-progress", "pipe:1", "-i", Ruta, "-map", "0:v:0" }; if (Sonidos.Count > 0) a.AddRange(new[] { "-map", "0:a:" + Sonido }); a.AddRange(new[] { "-sn", "-dn", "-map_metadata", "-1", "-map_chapters", "-1", "-c:v" }); a.AddRange(f); if (copia) { if (Video == "hevc") a.AddRange(new[] { "-tag:v", "hvc1" }); } else a.AddRange(new[] { "-vf", "scale=-2:'min(1080,trunc(ih/2)*2)',format=yuv420p", "-g", "60" });
                a.AddRange(new[] { "-c:a", "aac", "-ac", "2", "-b:a", "192k", "-max_muxing_queue_size", "4096", "-movflags", "+faststart", "-f", "mp4", sal + ".parte" });
                try { var r = await Piezas.Correr(Motor.Ff, a, Ver, l => { if (l.StartsWith("out_time_us=") && long.TryParse(l.Substring(12), out var us)) va(Math.Max(0, Math.Min(1, us / 1e6 / Dur)), copia ? "Preparando" : "Convirtiendo"); }, ct).ConfigureAwait(false); if (r.cod == 0) { File.Move(sal + ".parte", sal); Listo = sal; return; } dijo = r.dijo; }
                finally { try { if (File.Exists(sal + ".parte")) File.Delete(sal + ".parte"); } catch { } }
            }
            App.Log("juntos preparar", new Exception(dijo)); throw new Web.Error(0, "no he podido preparar ese vídeo. Puede estar dañado.");
        }
        /// un subtítulo, a .vtt. Los .srt viejos no vienen en UTF-8: se arregla
        public async Task<string> Subtitulo(int i, CancellationToken ct)
        {
            if (i < 0 || i >= Subs.Count) return null; var p = Subs[i]; if (p.Vtt != "" && File.Exists(p.Vtt)) return p.Vtt; Directory.CreateDirectory(Ver); var sal = Path.Combine(Ver, Huella + "_s" + i + ".vtt"); string ent = Ruta, tmp = null;
            if (p.N < 0) { if (new FileInfo(p.Archivo).Length > 20 << 20) return null; var b = File.ReadAllBytes(p.Archivo); string t; if (b.Length > 1 && (b[0] == 0xFF && b[1] == 0xFE || b[0] == 0xFE && b[1] == 0xFF)) using (var r = new StreamReader(new MemoryStream(b), true)) t = r.ReadToEnd(); else try { t = new UTF8Encoding(false, true).GetString(b).TrimStart('\uFEFF'); } catch { t = Encoding.GetEncoding(1252).GetString(b); } ent = tmp = Path.Combine(Ver, Huella + "_e" + i + Path.GetExtension(p.Archivo).ToLowerInvariant()); File.WriteAllText(tmp, t, new UTF8Encoding(false)); }
            try { var r = await Piezas.Correr(Motor.Ff, new[] { "-y", "-v", "error", "-nostdin", "-i", ent, "-map", p.N < 0 ? "0:s:0" : "0:s:" + p.N, "-f", "webvtt", sal + ".parte" }, Ver, null, ct).ConfigureAwait(false); if (r.cod != 0 || !File.Exists(sal + ".parte")) { App.Log("juntos subtítulos", new Exception(r.dijo)); return null; } if (File.Exists(sal)) File.Delete(sal); File.Move(sal + ".parte", sal); return p.Vtt = sal; }
            finally { try { if (tmp != null) File.Delete(tmp); } catch { } }
        }
    }
}
