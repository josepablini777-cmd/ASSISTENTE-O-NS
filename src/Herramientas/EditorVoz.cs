using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    // MEJORAR LA VOZ (IA) y las voces de calidad: el sonido de un medio pasado por ffmpeg una vez y guardado en la caché
    // (Base(r) + "_p_<clave>.wav"). La vista previa lo reproduce y la exportación lo usa tal cual: suenan igual.
    // La IA que quita el ruido es RNNoise (filtro arnndn de ffmpeg) con el modelo editor\ia\sh.rnnn (voz grabada).
    // OJO: este ffmpeg se cae (segfault) si aeval va con audio que no es estéreo: siempre aformat=...stereo al principio.
    // Y arnndn se cae a veces con el último trozo si no mide 480 muestras: siempre va detrás de asetnsamples=n=480:p=1.
    public static partial class EditorNuevo
    {
        static readonly SemaphoreSlim TurnoVoz = new SemaphoreSlim(1);
        static readonly Dictionary<string, Task> procesando = new Dictionary<string, Task>();
        static string Procesado(string r, string clave) => Base(r) + "_p_" + clave + ".wav";
        static string ModeloRuido => Path.Combine(Pagina, "ia", "sh.rnnn");
        const string Trozo = "asetnsamples=n=480:p=1";
        const string Pulir = "deesser=i=0.3,equalizer=f=250:t=q:w=1:g=-2,equalizer=f=3500:t=q:w=1.2:g=2.5,acompressor=threshold=0.125:ratio=3:attack=5:release=120:makeup=1";
        static string Limpieza(string nivel)
        {
            switch (nivel)
            {
                case "suave": return $"highpass=f=70,{Trozo},arnndn=m=sh.rnnn:mix=0.85";
                case "normal": return $"highpass=f=80,adeclick,afftdn=nr=12:nf=-45:tn=1,{Trozo},arnndn=m=sh.rnnn,{Pulir}";
                case "afondo": return $"highpass=f=80,adeclick,{Trozo},arnndn=m=sh.rnnn,{Trozo},arnndn=m=sh.rnnn,{Pulir}";
                default: return "";
            }
        }

        static async Task<object> Procesar(string r, string clave, string voz, string nivel, string filtro)
        {
            if (!Regex.IsMatch(clave, "^[0-9a-z]{8,40}$")) throw new Aviso("clave mala");
            var sal = Procesado(r, clave); if (File.Exists(sal)) { Tocar(r); return true; }
            Task t;
            lock (procesando)
                if (!procesando.TryGetValue(sal, out t)) procesando[sal] = t = Task.Run(() => Hacer(r, sal, clave, voz, nivel, filtro));
            try { await t; } finally { lock (procesando) if (procesando.TryGetValue(sal, out var x) && x == t && t.IsCompleted) procesando.Remove(sal); }
            return true;
        }

        static async Task Hacer(string r, string sal, string clave, string voz, string nivel, string filtro)
        {
            await TurnoVoz.WaitAsync();
            var tmp = sal + ".tmp.wav";
            try
            {
                string src = voz == "solovoz" ? Base(r) + "_voz.wav" : voz == "sinvoz" ? Base(r) + "_musica.wav" : r;
                if (!File.Exists(src)) throw new Aviso("falta separar la voz primero");
                var limpia = Limpieza(nivel);
                if (limpia != "" && !File.Exists(ModeloRuido)) throw new Aviso("falta el modelo de la IA (editor\\ia\\sh.rnnn)");
                filtro = filtro ?? ""; if (filtro != "" && !filtro.StartsWith(",")) filtro = "," + filtro;
                var cadena = "[0:a:0]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo" + (limpia != "" ? "," + limpia : "") + filtro;
                cadena += limpia != "" ? ",asplit=2[o][m];[m]ebur128=framelog=quiet,anullsink" : "[o]";
                double dur = Math.Max(0.1, Medio.Info(src).Dur), lufs = double.NaN;
                var a = new List<string> { "-y", "-nostdin", "-hide_banner", "-v", "info", "-nostats", "-progress", "pipe:1", "-i", src, "-filter_complex", cadena, "-map", "[o]", "-ac", "2", "-c:a", "pcm_s16le", tmp };
                int visto = 0;
                for (int intento = 0; ; intento++)
                {
                    var err = new List<string>();
                    using (var p = Nuevo(Motor.Ff, a))
                    {
                        p.StartInfo.WorkingDirectory = Path.GetDirectoryName(ModeloRuido);
                        p.OutputDataReceived += (s, e) =>
                        {
                            var m = Regex.Match(e.Data ?? "", @"^out_time_(?:us|ms)=(\d+)"); if (!m.Success) return;
                            if (unchecked(Environment.TickCount - visto) < 200) return; visto = Environment.TickCount;
                            Enviar("procesado", new Dictionary<string, object> { ["clave"] = clave, ["pct"] = Math.Min(0.99, double.Parse(m.Groups[1].Value, Inv) / 1e6 / dur) });
                        };
                        p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (err) err.Add(e.Data); };
                        p.Start(); try { p.PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch { }
                        p.BeginOutputReadLine(); p.BeginErrorReadLine(); p.WaitForExit();
                        if (p.ExitCode == 0 && File.Exists(tmp))
                        {
                            lock (err) { var m = err.Select(x => Regex.Match(x, @"^\s*I:\s+(-?[\d.]+) LUFS")).LastOrDefault(x => x.Success); if (m != null) lufs = double.Parse(m.Groups[1].Value, Inv); }
                            break;
                        }
                        if (intento >= 2) lock (err) throw new Exception("ffmpeg: " + string.Join(" | ", err.Where(x => !string.IsNullOrWhiteSpace(x)).Skip(Math.Max(0, err.Count - 3))));
                    }
                }
                // con limpieza: todo al mismo volumen (-16 LUFS, como YouTube o los pódcast), sin pasarse de -1,5 dB
                if (limpia != "" && !double.IsNaN(lufs) && lufs > -70)
                {
                    var g = Math.Max(-20, Math.Min(24, -16 - lufs));
                    await Ff(sal, "-i", tmp, "-af", $"volume={g.ToString("0.##", Inv)}dB,alimiter=limit=0.84:level=0:attack=2:release=60,aresample=48000", "-c:a", "pcm_s16le");
                }
                else { if (File.Exists(sal)) File.Delete(sal); File.Move(tmp, sal); }
                Enviar("procesado", new Dictionary<string, object> { ["clave"] = clave, ["pct"] = 1.0, ["listo"] = true });
            }
            catch (Exception ex)
            {
                if (!(ex is Aviso)) App.Log("editor procesar", ex);
                Enviar("procesado", new Dictionary<string, object> { ["clave"] = clave, ["error"] = ex.Message });
                throw;
            }
            finally { TurnoVoz.Release(); try { File.Delete(tmp); } catch { } }
        }
    }
}
