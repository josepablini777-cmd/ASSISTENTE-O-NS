// =====================================================================
//  EL RESUMEN DE TU PARTIDA (parte de Clips; ajuste ClipResumen, apagado de serie). Al cerrar el juego sale un vídeo con lo mejor.
//  1. Mientras juegas (Oir, cada segundo): se mira cuánto suena el juego (y tu micro, si TAMBIÉN MI MICRO está puesto) comparado con lo normal
//     del último minuto (Oido). Un subidón = un momento: se guardan en el disco SOLO esos 12 segundos, sacados de la memoria de los clips.
//     Nunca la partida entera: quedan los Tope mejores (los flojos se borran). Lo que guardas tú con la tecla cuenta como lo mejor.
//  2. Al cerrar el juego (Acabar): se monta con ffmpeg (Montar): cortes al ritmo, el subidón cae en un golpe, el mejor al final, un empujoncito de
//     zoom (sin destellos; con el modo epilepsia, ni zoom), rótulo con el color de la skin y música por debajo del juego. Horizontal y, si se quiere, de pie.
//  La música de serie la hace c00lgui con matemáticas (Ritmo): es nuestra, así que no la quitan de TikTok ni de YouTube.
//  Solo va con SOLO JUGANDO: con SIEMPRE no se sabe cuándo acaba la partida.
//  Pruebas: PruebaNivel (niveles de mentira), EsperaFin.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Exe
{
    /// decide qué es un subidón. Se le da el volumen cada cuarto de segundo (en dB) y devuelve el momento cuando ya han pasado 4 s desde lo más alto
    public class Oido
    {
        const int Memoria = 240, Calentar = 80; const double Minimo = 7, Despues = 4.2, Separa = 10;
        readonly List<double> j = new List<double>(), m = new List<double>(), ult = new List<double>();
        double mejorT = -1, mejor, ultimoT = -99;
        // lo normal: lo del último minuto, o lo de los últimos 10 s si ha subido (al pasar del menú callado a la partida se acostumbra en 5 s)
        static double Media(List<double> l) { double M(IEnumerable<double> x) { var o = x.OrderBy(y => y).ToList(); return o[o.Count / 2]; } return Math.Max(M(l), M(l.Skip(l.Count - 40))); }
        public (double t, double puntos)? Mete(double t, double juego, double micro)
        {
            double p = 0;
            if (j.Count >= Calentar)
            {
                if (juego > -45) p += Math.Max(0, juego - Math.Max(Media(j), -50));
                if (micro > -38) p += 1.3 * Math.Max(0, micro - Math.Max(Media(m), -55));
            }
            j.Add(juego); m.Add(micro); if (j.Count > Memoria) { j.RemoveAt(0); m.RemoveAt(0); }
            ult.Add(p); if (ult.Count > 4) ult.RemoveAt(0); double s = ult.Average();   // un segundo: un clic suelto no cuenta
            if (s >= Minimo && s > mejor && t - ultimoT >= Separa) { mejor = s; mejorT = t - 0.5; }
            if (mejorT >= 0 && t - mejorT >= Despues) { var r = (mejorT, mejor); ultimoT = mejorT; mejorT = -1; mejor = 0; return r; }
            return null;
        }
    }

    public static partial class Clips
    {
        internal class Momento { public string Ruta; public double Pico, Dur, Puntos; public DateTime Hora; public bool Suyo; }
        const int Tope = 10, MaxTrozos = 8, MinTrozos = 3; const long TopeBytes = 500L << 20;
        static readonly List<Momento> momentos = new List<Momento>(); static string sesion, sesJuego = ""; static int sinJuego; static Oido oido; static GrabaVideo oidoDe; static double oidoHasta; static bool sacando;
        public static Func<double, (double juego, double micro)> PruebaNivel; public static int EsperaFin = 8000; public static string UltimoResumen;
        public static int Momentos => momentos.Count; public static bool Montando { get; private set; }
        static string DirMomentos => Path.Combine(DirMini, "momentos");

        /// restos de una partida que no se llegó a montar (se cerró c00lgui)
        static void LimpiarMomentos() { momentos.Clear(); sesion = null; try { if (Directory.Exists(DirMomentos)) Directory.Delete(DirMomentos, true); } catch (Exception ex) { App.Log("clips momentos limpiar", ex); } }

        /// cada segundo mientras se graba un juego
        static void Oir()
        {
            var v = video; var so = sonido; var mi = micro; if (App.Aj.ClipSiempre && sesion != null) SinJuego(true); if (!App.Aj.ClipResumen || App.Aj.ClipSiempre || v == null || !v.Vivo || v.Que.Hwnd == IntPtr.Zero || so == null || Montando) return;
            sinJuego = 0; if (sesion == null) { LimpiarMomentos(); sesion = Path.Combine(DirMomentos, Guid.NewGuid().ToString("N").Substring(0, 8)); } sesJuego = v.Que.Nombre;
            double ya = v.Ahora - 0.6; if (oidoDe != v) { oidoDe = v; oido = new Oido(); oidoHasta = Math.Max(0, ya); return; }
            if (ya - oidoHasta > 5) oidoHasta = ya - 5;
            for (; oidoHasta + 0.25 <= ya; oidoHasta += 0.25)
            {
                var (a, b) = PruebaNivel != null ? PruebaNivel(oidoHasta) : (so.Nivel(oidoHasta, oidoHasta + 0.25), mi?.Nivel(oidoHasta, oidoHasta + 0.25) ?? -90);
                if (oido.Mete(oidoHasta, a, b) is var (t, p)) _ = GuardarMomento(v, so, mi, t, p);
            }
        }
        static async Task GuardarMomento(GrabaVideo v, GrabaSonido so, GrabaSonido mi, double pico, double puntos)
        {
            var ses = sesion; if (sacando || ses == null) return; if (momentos.Count >= Tope && momentos.Min(x => x.Puntos) >= puntos) return;
            if (momentos.Any(x => x.Suyo && Math.Abs((DateTime.Now - x.Hora).TotalSeconds) < 12)) return;   // ya lo ha guardado con la tecla
            sacando = true; string ts = null, wav = null;
            try
            {
                var sal = Path.Combine(ses, momentos.Count + "_" + Environment.TickCount + ".mp4"); double de = 0, dur = 0;
                bool bien = await Task.Run(() =>
                {
                    if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(DirMini))).AvailableFreeSpace < 2L << 30) return false;   // disco casi lleno: no se toca
                    Directory.CreateDirectory(ses); ts = Path.ChangeExtension(sal, ".ts"); wav = Path.ChangeExtension(sal, ".wav"); var tr = v.Escribir(ts, pico, 7.5); if (tr == null || tr.Value.a > pico - 1) return false;
                    de = tr.Value.a; dur = tr.Value.b - de; var a = new int[(int)(dur * GrabaSonido.Hz) * 2]; so.Sumar(a, de); mi?.Sumar(a, de); Wav(wav, a); return Unir(ts, wav, sal).cod == 0;
                });
                if (!bien || sesion != ses) { try { File.Delete(sal); } catch { } return; }
                momentos.Add(new Momento { Ruta = sal, Pico = pico - de, Dur = dur, Puntos = puntos, Hora = DateTime.Now });
                while (momentos.Count > Tope || momentos.Count > 1 && momentos.Where(x => !x.Suyo).Sum(x => new FileInfo(x.Ruta).Length) > TopeBytes) { var f = momentos.Where(x => !x.Suyo).OrderBy(x => x.Puntos).FirstOrDefault(); if (f == null) break; momentos.Remove(f); try { File.Delete(f.Ruta); } catch { } }
            }
            catch (Exception ex) { App.Log("clips momento", ex); }
            finally { sacando = false; foreach (var f in new[] { ts, wav }) try { if (f != null) File.Delete(f); } catch { } }
        }
        /// lo ha guardado la persona: seguro que es bueno. El subidón suele ser unos segundos antes de pulsar
        static void MomentoSuyo(string ruta, double dur) { if (App.Aj.ClipResumen && sesion != null && dur > 3) momentos.Add(new Momento { Ruta = ruta, Dur = dur, Pico = Math.Max(1, dur - 5), Puntos = 1000, Hora = DateTime.Now, Suyo = true }); }

        /// no hay juego delante: si lleva así un rato, se acabó la partida
        static void SinJuego(bool ya = false)
        {
            if (sesion == null || Montando) return; if (sinJuego == 0) sinJuego = Environment.TickCount | 1; if (!ya && unchecked(Environment.TickCount - sinJuego) < EsperaFin || sacando) return;
            var l = momentos.Where(x => File.Exists(x.Ruta)).ToList(); var ses = sesion; sesion = null; momentos.Clear(); sinJuego = 0; oidoDe = null;
            if (l.Count < MinTrozos || !App.Aj.ClipResumen) { if (l.Count > 0 && App.Aj.ClipResumen) Estado($"Partida tranquila: {(l.Count == 1 ? "solo un momento bueno" : "solo " + l.Count + " momentos buenos")}. No hago resumen.", false, 20000); BorrarSesion(ses); return; }
            _ = Resumir(l, ses, sesJuego);
        }
        static void BorrarSesion(string ses) { try { if (ses != null && Directory.Exists(ses)) Directory.Delete(ses, true); } catch (Exception ex) { App.Log("clips momentos borrar", ex); } }

        static async Task Resumir(List<Momento> l, string ses, string juego)
        {
            Montando = true; Ventana?.Invalidate(); var ff = Motor.Ff;
            try
            {
                Directory.CreateDirectory(Carpeta); Directory.CreateDirectory(Tmp); var nombre = "Resumen " + juego + " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"); string h = Path.Combine(Carpeta, nombre + ".mp4"), v = App.Aj.ClipVertical ? Path.Combine(Carpeta, nombre + " (de pie).mp4") : null;
                Color ac = Tema.TC(255); var aj = App.Aj; var mus = aj.ClipMusica; bool calma = aj.Epilepsia; int alto = aj.ClipCalidad == "720" ? 720 : 1080, fps = aj.ClipFps == 30 ? 30 : 60;
                await Task.Run(() => { var f = GrabaVideo.Buscar(ff); Montar(l, juego, h, v, ac, mus, calma, alto, fps, f); Mini(h); if (v != null) Mini(v); });
                UltimoResumen = h; Lista(); Sonidos.Sistema(System.Media.SystemSounds.Asterisk); Luces.Reaccion(Color.FromArgb(150, 0, 255));
                UltimoAviso = "¡El resumen de tu partida!"; Tarjeta.Poner(new Tarjeta.Datos { Titulo = "¡El resumen de tu partida!", Texto = $"Lo mejor de {juego}, {Util.Reloj(Math.Round(Medio.Info(h).Dur))}." + (v != null ? " También de pie, para TikTok." : ""), Foto = MiniDe(h), Ms = 20000, Botones = new (string, Action)[] { ("VER", () => { if (!Prueba) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(h) { UseShellExecute = true }); }), ("EDITAR", () => Editar(h)) } });
            }
            catch (Exception ex) { App.Log("clips resumen", ex); Decir("No he podido hacer el resumen", ex.Message, null, true); }
            finally { Montando = false; BorrarSesion(ses); Ventana?.Invalidate(); }
        }

        // ---------- el montaje ----------
        static string N(double d) => d.ToString("0.####", CultureInfo.InvariantCulture);
        internal const double Pulso = 60.0 / 140;
        internal static void Montar(List<Momento> todos, string juego, string sal, string pie, Color ac, string musica, bool calma, int alto, int fps, GrabaVideo.Forma forma)
        {
            var l = todos.OrderByDescending(x => x.Puntos).ThenBy(x => x.Hora).Take(MaxTrozos).OrderBy(x => x.Hora).ToList(); var top = l.OrderByDescending(x => x.Puntos).First(); l.Remove(top); l.Add(top);   // en orden, y el mejor al final
            int W = alto * 16 / 9; var id = Path.Combine(Tmp, Guid.NewGuid().ToString("N")); var temporales = new List<string>(); string T(string x) { temporales.Add(id + x); return id + x; }
            try
            {
                var a = new List<string> { "-y", "-hide_banner", "-loglevel", "error", "-nostdin" }; var g = new List<string>(); double t = 0; int golpes = 0, n = 0; var golpe = new List<int>();
                foreach (var m in l)
                {
                    // compases enteros (4 golpes): así el corte y el subidón caen en el ritmo
                    int mas = m == top ? 12 : 8, antes = Math.Max(0, Math.Min(mas, (int)(m.Pico / Pulso) / 4 * 4)), luego = Math.Max(4, Math.Min(m == top ? 12 : 8, (int)Math.Ceiling((m.Dur - m.Pico) / Pulso / 4) * 4));
                    golpes += antes; golpe.Add(golpes); golpes += luego; double fin = Math.Round(golpes * Pulso * fps) / fps, d = fin - t, p = antes * Pulso; t = fin;
                    a.AddRange(new[] { "-ss", N(Math.Max(0, m.Pico - p)), "-t", N(d + 0.5), "-i", m.Ruta });
                    var z = calma ? "" : $",zoompan=z='1+0.08*between(in_time,{N(p)},{N(p + .6)})*(1-(in_time-{N(p)})/0.6)':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=1:s={W}x{alto}:fps={fps}";
                    g.Add($"[{n}:v]setpts=PTS-STARTPTS,fps={fps},scale={W}:{alto}:force_original_aspect_ratio=decrease,pad={W}:{alto}:(ow-iw)/2:(oh-ih)/2{z},setsar=1,format=yuv420p,tpad=stop_mode=clone:stop_duration=6,trim=duration={N(d)},setpts=PTS-STARTPTS[v{n}]");
                    g.Add($"[{n}:a]asetpts=PTS-STARTPTS,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo,apad,atrim=duration={N(d)},afade=t=in:d=0.03,afade=t=out:st={N(d - .06)}:d=0.06[a{n}]"); n++;
                }
                g.Add(string.Concat(Enumerable.Range(0, n).Select(i => $"[v{i}][a{i}]")) + $"concat=n={n}:v=1:a=1[v][j]"); int e = n;
                if (musica != "no")
                {
                    if (musica != "" && File.Exists(musica)) a.AddRange(new[] { "-stream_loop", "-1", "-t", N(t), "-i", musica }); else { var w = T(".wav"); Wav(w, Ritmo(t, golpe, Environment.TickCount)); a.AddRange(new[] { "-i", w }); }
                    // la música se aparta cuando suena el juego
                    g.Add($"[{e++}:a:0]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo,volume=0.45,apad,atrim=duration={N(t)}[m0];[j]asplit[j1][j2];[m0][j2]sidechaincompress=threshold=0.06:ratio=5:attack=15:release=300[m1];[j1][m1]amix=inputs=2:normalize=0:duration=first[mz]");
                }
                else g.Add("[j]anull[mz]");
                g.Add($"[mz]loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000,afade=t=out:st={N(t - .8)}:d=0.8" + (pie != null ? ",asplit[s1][s2]" : "[s1]")); g.Add($"[v]fade=t=out:st={N(t - .5)}:d=0.5" + (pie != null ? ",split=3[h0][b0][f0]" : "[h0]"));
                void Rotulo(string de, string a2, int w, int h) { var r = T("_" + a2 + ".png"); PintarRotulo(r, w, h, juego, ac); a.AddRange(new[] { "-loop", "1", "-framerate", fps.ToString(), "-t", "2.4", "-i", r }); g.Add($"[{e++}:v]format=rgba,fade=t=out:st=1.9:d=0.5:alpha=1[r{a2}];[{de}][r{a2}]overlay=0:0:eof_action=pass,format=nv12[{a2}]"); }
                Rotulo("h0", "oh", W, alto);
                if (pie != null) { g.Add("[b0]scale=270:480:force_original_aspect_ratio=increase,crop=270:480,boxblur=10:2,scale=1080:1920,eq=brightness=-0.12[bg];[f0]crop='min(iw,ih*1.25)':ih,scale=1080:-2[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2[p0]"); Rotulo("p0", "op", 1080, 1920); }
                string err = ""; string h1 = T("h.mp4"), p1 = T("p.mp4"); var cods = new List<string[]>(); if (forma != null && !forma.Lenta) cods.Add(forma.Cod.Select(x => x.Replace("{b}", "14000k")).ToArray()); cods.Add("-c:v libx264 -preset veryfast -crf 21".Split(' '));
                foreach (var c in cods)
                {
                    var s = new List<string>(a) { "-filter_complex", string.Join(";", g) }; void Sale(string v, string au, string f) { s.AddRange(new[] { "-map", $"[{v}]", "-map", $"[{au}]" }); s.AddRange(c); s.AddRange(new[] { "-maxrate", "14000k", "-bufsize", "14000k", "-c:a", "aac", "-b:a", "192k", "-t", N(t), "-movflags", "+faststart", f }); }
                    Sale("oh", "s1", h1); if (pie != null) Sale("op", "s2", p1); var r = Correr(s, 900000, true); err = r.err; if (r.cod == 0 && File.Exists(h1)) { File.Move(h1, sal); if (pie != null) File.Move(p1, pie); return; }
                    App.Log("clips resumen (" + c[1] + ")", new Exception(err));
                }
                throw new Exception("el motor de vídeos ha fallado. " + err);
            }
            finally { foreach (var f in temporales) try { File.Delete(f); } catch { } }
        }
        static void PintarRotulo(string ruta, int W, int H, string juego, Color ac)
        {
            using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(b)) using (var c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; float k = Math.Min(W, H) / 1080f; bool pie = H > W; float y = pie ? 230 * k : H * .36f, max = W * .86f;
                void Linea(string t, float tam, float yy, Color col)
                {
                    using (var ff = new FontFamily("Arial Black")) using (var p = new GraphicsPath())
                    {
                        p.AddString(t, ff, 0, tam, new PointF(0, 0), StringFormat.GenericTypographic); var r = p.GetBounds(); float z = Math.Min(1, max / r.Width);
                        using (var m = new Matrix()) { m.Translate(W / 2f, yy); m.Scale(z, z); m.Translate(-r.X - r.Width / 2, -r.Y - r.Height / 2); p.Transform(m); }
                        using (var pen = new Pen(Color.FromArgb(235, 0, 0, 0), 16 * k) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p); using (var br = new SolidBrush(col)) g.FillPath(br, p);
                    }
                }
                Linea("LO MEJOR DE", 62 * k, y, Color.White); Linea(juego.ToUpperInvariant(), 130 * k, y + 125 * k, ac); b.Save(ruta, ImageFormat.Png);
            }
        }
        /// una base a 140 golpes por minuto hecha con matemáticas. golpe = en qué pulsos cae un subidón (ahí se calla medio compás antes y entra con un platillo)
        static int[] Ritmo(double dur, List<int> golpe, int semilla)
        {
            const int Hz = GrabaSonido.Hz; int n = (int)(dur * Hz); var s = new double[n]; var az = new Random(semilla); double Nota(int k) => 55 * Math.Pow(2, k / 12.0); int[] acordes = { 0, 0, -4, -2 }, escala = { 0, 3, 5, 7, 10, 12, 15 }; var frase = Enumerable.Range(0, 16).Select(i => i % 4 == 0 || az.Next(100) < 45 ? escala[az.Next(escala.Length)] : -1).ToArray();
            void Pon(double t, double d, Func<double, double> f) { int a = (int)(t * Hz), b = Math.Min(n, a + (int)(d * Hz)); for (int i = Math.Max(0, a); i < b; i++) s[i] += f((i - a) / (double)Hz); }
            int pulsos = (int)Math.Ceiling(dur / Pulso);
            for (int p = 0; p < pulsos; p++)
            {
                double t = p * Pulso; bool calla = golpe.Any(x => p >= x - 2 && p < x), sube = golpe.Contains(p); int ac = acordes[p / 8 % 4];
                if (!calla) Pon(t, .32, x => .85 * Math.Sin(2 * Math.PI * (46 * x + 7 * (1 - Math.Exp(-x * 28)))) * Math.Exp(-x * 9));                                    // bombo
                if (p % 4 == 2 && !calla) Pon(t, .16, x => .32 * (az.NextDouble() * 2 - 1) * Math.Exp(-x * 24));                                                            // palmada
                for (int k = 0; k < 2; k++) { double pr = 0; Pon(t + k * Pulso / 2, .05, x => { double r = az.NextDouble() * 2 - 1, y = r - pr; pr = r; return (k == 1 ? .10 : .05) * y * Math.Exp(-x * 80); }); }   // platos
                if (!calla) foreach (var k in new[] { 0, 1 }) { double f = Nota(ac); double off = k * Pulso / 2; Pon(t + off, Pulso / 2 * .9, x => .30 * Math.Tanh(2.2 * Math.Sin(2 * Math.PI * f * x)) * Math.Min(1, x * 200) * Math.Exp(-x * 4)); }   // bajo
                for (int k = 0; k < 2; k++) { int no = frase[(p * 2 + k) % 16]; if (no < 0) continue; double f = Nota(ac + no + 36); Pon(t + k * Pulso / 2, .24, x => .055 * (Math.Sign(Math.Sin(2 * Math.PI * f * x)) + Math.Sign(Math.Sin(2 * Math.PI * f * 1.48 * x))) * Math.Exp(-x * 14)); }   // cencerro
                if (sube) { double pr = 0; Pon(t, 1.4, x => { double r = az.NextDouble() * 2 - 1, y = r - pr; pr = r; return .20 * y * Math.Exp(-x * 3); }); }                 // platillo
            }
            double max = Math.Max(1e-6, s.Max(x => Math.Abs(x))); var z = new int[n * 2]; for (int i = 0; i < n; i++) z[i * 2] = z[i * 2 + 1] = (int)(Math.Tanh(s[i] / max * 1.6) * 24000); return z;
        }
    }
}
