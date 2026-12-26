// TRUCOS DEL EDITOR (26/12/2026), la parte que hace ffmpeg y la que busca letras. La pantalla está en editor\trucos.js.
//   velocidad = un trozo con curva de velocidad (muchos tramos seguidos, cada uno con la suya): sale un vídeo nuevo ya hecho.
//   alreves   = marcha atrás. ffmpeg guarda en memoria todo lo que da la vuelta, así que va a cachos de segundo y medio y luego se pegan.
//   letras    = lo que ofrece LRCLIB para una canción, con los tiempos de cada frase y palabra (las mismas cuentas que la Letra flotante).
// Lo que sale va a editor\trucos (los proyectos lo usan: no es caché).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Exe
{
    public static partial class EditorNuevo
    {
        static string Nn(double v) => v.ToString("0.######", Inv);
        static string SalidaTruco(string r, string que, string ext)
        {
            var b = Path.Combine(Sub("trucos"), Path.GetFileNameWithoutExtension(r) + " (" + que + ")"); var s = b + ext; for (int n = 2; File.Exists(s); n++) s = b + " " + n + ext; return s;
        }
        static readonly string[] CodV = { "-c:v", "libx264", "-preset", "veryfast", "-crf", "17", "-g", "30", "-pix_fmt", "yuv420p" }, CodA = { "-c:a", "aac", "-b:a", "256k" };
        const string Par = "scale=trunc(iw/2)*2:trunc(ih/2)*2";
        static List<string> Ini(params string[] a) => new List<string> { "-y", "-nostdin", "-v", "error", "-progress", "pipe:1", "-nostats" }.Concat(a).ToList();
        static double CuadrosDe(MedioInfo i) => i.Fps > 1 && i.Fps < 121 ? i.Fps : 30;

        static async Task<object> Velocidad(string r, double a, double b, List<double[]> tr)
        {
            var i = await Task.Run(() => Info(r)); bool vid = i.Tipo == "video", son = i.ACod != ""; if (tr.Count == 0 || b - a < 0.1) throw new Aviso("ese trozo es demasiado corto"); foreach (var t in tr) t[2] = Math.Max(0.1, Math.Min(16, t[2]));
            double T = tr.Sum(t => (t[1] - t[0]) / t[2]), fps = CuadrosDe(i); var f = new StringBuilder(); var sal = SalidaTruco(r, "velocidad", vid ? ".mp4" : ".m4a"); var tmp = sal + ".parte" + Path.GetExtension(sal);
            if (vid)
            {   // la hora de cada fotograma: una cuenta por tramo, de atrás hacia delante
                double fin = T; string e = Nn(T); for (int k = tr.Count - 1; k >= 0; k--) { var t = tr[k]; double d = (t[1] - t[0]) / t[2]; fin -= d; var c = $"{Nn(Math.Max(0, fin))}+(T-{Nn(t[0] - a)})/{Nn(t[2])}"; e = k == tr.Count - 1 ? c : $"if(lt(T,{Nn(t[1] - a)}),{c},{e})"; }
                f.Append($"[0:v:0]setpts=PTS-STARTPTS,setpts='({e})/TB',fps={Nn(fps)},{Par}[v]");
            }
            if (son)
            {
                // cada tramo coge un poco más de sonido del suyo y se corta a su medida justa: si no, atempo se come un poco en cada junta y el sonido se adelanta
                if (f.Length > 0) f.Append(';'); f.Append($"[0:a:0]asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,asplit={tr.Count}{string.Concat(tr.Select((t, k) => $"[s{k}]"))}");
                for (int k = 0; k < tr.Count; k++)
                {
                    double v = tr[k][2], d = (tr[k][1] - tr[k][0]) / v; string at = ""; while (v < 0.5) { at += ",atempo=0.5"; v /= 0.5; } while (v > 2) { at += ",atempo=2"; v /= 2; }
                    f.Append($";[s{k}]atrim={Nn(tr[k][0] - a)}:{Nn(tr[k][1] - a + 0.25 * tr[k][2])},asetpts=PTS-STARTPTS{at},atempo={Nn(v)},apad,atrim=0:{Nn(d)},afade=t=in:d=0.004,afade=t=out:st={Nn(Math.Max(0, d - 0.004))}:d=0.004[t{k}]");
                }
                f.Append($";{string.Concat(tr.Select((t, k) => $"[t{k}]"))}concat=n={tr.Count}:v=0:a=1[a]");
            }
            var g = Ini("-ss", Nn(a), "-t", Nn(b - a), "-i", r, "-filter_complex", f.ToString()); if (vid) g.AddRange(new[] { "-map", "[v]" }.Concat(CodV)); if (son) g.AddRange(new[] { "-map", "[a]" }.Concat(CodA)); g.AddRange(new[] { "-t", Nn(T), "-movflags", "+faststart", tmp });
            try { await Largo(Motor.Ff, g, T, "Cambiando la velocidad…"); File.Move(tmp, sal); } finally { try { File.Delete(tmp); } catch { } }
            return await Task.Run(() => Uno(sal));
        }

        static async Task<object> AlReves(string r, double a, double b)
        {
            var i = await Task.Run(() => Info(r)); bool vid = i.Tipo == "video", son = i.ACod != ""; double L = b - a, fps = CuadrosDe(i); if (L < 0.1) throw new Aviso("ese trozo es demasiado corto");
            var sal = SalidaTruco(r, "al revés", vid ? ".mp4" : ".m4a"); var dir = Path.Combine(Cache, "reves_" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(dir);
            try
            {
                var au = Path.Combine(dir, "s.wav"); if (son) { await Largo(Motor.Ff, Ini("-ss", Nn(a), "-t", Nn(L), "-i", r, "-map", "0:a:0", "-af", "areverse", au), L, "Dando la vuelta al sonido…", null, 0, 0.1); if (!File.Exists(au) || new FileInfo(au).Length < 100) son = false; }
                var list = new StringBuilder();
                if (vid)
                {
                    int todos = Math.Max(1, (int)Math.Round(L * fps)), por = Math.Max(8, (int)Math.Round(1.5 * fps * Math.Min(1, 1920.0 * 1080 / Math.Max(1, i.W * (double)i.H)))), n = (todos + por - 1) / por;   // en 4K, cachos más cortos: menos memoria
                    for (int k = 0; k < n; k++)
                    {   // del último al primero; medio fotograma antes para no comerse ni repetir ninguno
                        int c0 = Math.Max(0, todos - (k + 1) * por), c1 = todos - k * por; double t0 = a + c0 / fps; var p = Path.Combine(dir, k + ".mp4");
                        await Largo(Motor.Ff, Ini(new[] { "-ss", Nn(Math.Max(0, t0 - 0.5 / fps)), "-i", r, "-an", "-map", "0:v:0", "-vf", $"fps={Nn(fps)},trim=end_frame={c1 - c0},reverse,setpts=N/({Nn(fps)}*TB),{Par}", "-r", Nn(fps) }.Concat(CodV).Concat(new[] { p }).ToArray()), (c1 - c0) / fps, $"Dando la vuelta: {k + 1} de {n}", null, 0.1 + 0.85 * k / n, 0.1 + 0.85 * (k + 1) / n);
                        list.Append("file '").Append(k).Append(".mp4'\n");
                    }
                    File.WriteAllText(Path.Combine(dir, "l.txt"), list.ToString());
                }
                var g = vid ? Ini("-f", "concat", "-i", Path.Combine(dir, "l.txt")) : Ini(); if (son) g.AddRange(new[] { "-i", au }); else if (!vid) throw new Aviso("ese archivo no tiene sonido");
                if (vid) g.AddRange(new[] { "-map", "0:v", "-c:v", "copy" }); if (son) g.AddRange(new[] { "-map", vid ? "1:a" : "0:a" }.Concat(CodA)); var fin = Path.Combine(dir, "fin" + Path.GetExtension(sal)); g.AddRange(new[] { "-movflags", "+faststart", fin });
                await Largo(Motor.Ff, g, L, "Juntando…", null, 0.95, 1); File.Move(fin, sal);
            }
            finally { try { foreach (var x in Directory.GetFiles(dir)) File.Delete(x); Directory.Delete(dir); } catch { } }
            return await Task.Run(() => Uno(sal));
        }

        // ---------- un vídeo con la letra (lo pide la Letra flotante) ----------
        static object letraPend; public static string CarpetaTrucos => Sub("trucos");
        static object[] Js_(List<Letra.Linea> l, double ajuste) => l.Where(x => x.Texto != "" && !x.Texto.StartsWith("♪") && !x.Texto.StartsWith("●")).Select(x => (object)new object[] { x.T - ajuste, (x.Fin > x.T ? x.Fin : x.T + 3) - ajuste, x.Texto, Letra.PorPalabras(x).Select(t => t - ajuste).ToArray() }).ToArray();
        public static object[] LineasJs(List<Letra.Linea> l, double ajuste) => Js_(Letra.Rellenar(l, ""), ajuste);
        public static async void ConLetra(string cancion, string foto, string titulo, string artista, object[] lineas)
        {
            try
            {
                var m = await Registrar(foto != null ? new[] { cancion, foto } : new[] { cancion }); var d = new Dictionary<string, object> { ["medios"] = m, ["titulo"] = titulo, ["artista"] = artista, ["lineas"] = lineas };
                if (listo && Ventana != null && !Ventana.IsDisposed) { Mostrar(); Enviar("letravideo", d); } else { letraPend = d; Mostrar(); }
            }
            catch (Exception ex) { App.Log("editor letra", ex); }
        }

        /// título y artista de un archivo: lo que lleva escrito dentro o, si no, su nombre («Artista - Canción»)
        static Dictionary<string, object> CancionDe(string r)
        {
            string ti = "", ar = "";
            try
            {
                using (var p = Nuevo(Motor.Fp, new[] { "-v", "error", "-show_entries", "format_tags=title,artist:stream_tags=title,artist", "-of", "json", r }))
                {
                    p.Start(); p.ErrorDataReceived += (s, e) => { }; p.BeginErrorReadLine(); var t = p.StandardOutput.ReadToEnd(); p.WaitForExit(8000);
                    foreach (Match m in Regex.Matches(t, "\"(title|artist)\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\")", RegexOptions.IgnoreCase)) { var v = Js.Deserialize<string>(m.Groups[2].Value); if (m.Groups[1].Value.ToLowerInvariant() == "title") { if (ti == "") ti = v; } else if (ar == "") ar = v; }
                }
            }
            catch (Exception ex) { App.Log("editor canción", ex); }
            if (ti == "" || Regex.IsMatch(ti, @"^(track|pista)\s*\d+$", RegexOptions.IgnoreCase))
            {
                var n = Regex.Replace(Path.GetFileNameWithoutExtension(r), @"\s*\((velocidad|al revés|solo voz|solo música)\)\s*\d*$|\s*\[[\w-]{11}\]$|^\d{1,3}[\s._-]+(?=\D)", ""); int k = n.IndexOf(" - ", StringComparison.Ordinal);
                if (k > 0) { ar = n.Substring(0, k).Trim(); ti = n.Substring(k + 3).Trim(); } else ti = n.Trim();
            }
            return new Dictionary<string, object> { ["titulo"] = Letra.Limpio(ti), ["artista"] = Regex.Replace(ar, @"\s+-\s+Topic$", "") };
        }

        static async Task<object> LetrasDe(string ti, string ar, double dura)
        {
            List<Letra.Opcion> l; try { l = await Letra.Opciones(ti, ar, dura); } catch (Exception ex) { throw new Aviso("No he podido buscar la letra: " + Red.Explicar(ex)); }
            return l.Select(o => (object)new Dictionary<string, object>
            {
                ["titulo"] = o.Titulo, ["artista"] = o.Artista, ["dura"] = o.Dura, ["palabras"] = o.Palabras, ["muestra"] = o.Muestra,
                ["lineas"] = Js_(Letra.Rellenar(Letra.Leer(o.Lrc), ""), 0)
            }).ToArray();
        }
    }
}
