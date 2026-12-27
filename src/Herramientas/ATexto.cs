// =====================================================================
//  PASAR UN AUDIO A TEXTO (botón «Audio a texto», c00lgui:atexto; voz «pasa un audio a texto»; soltar un audio o vídeo en el panel)
//  La misma IA que los subtítulos del editor (Subs: Whisper dentro de ffmpeg), con sus mismas cuentas: Subs.Ratos quita las pausas y
//  EditorNuevo.Palabras devuelve cada palabra a su segundo y quita lo que se inventa. Nada sale del PC.
//  Camino: ffmpeg saca el sonido (16 kHz) → volumen → trozos de 30 s → Whisper → palabras → párrafos (Parrafos).
//  Varios archivos: de uno en uno, y el texto sale todo seguido con el nombre de cada uno.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class ATexto
    {
        public class Aviso : Exception { public Aviso(string t) : base(t) { } }
        public class Parrafo { public double Desde; public string Texto; }

        // ---------- el trabajo ----------
        static Process proceso; static readonly object llave = new object();
        static async Task<string> Correr(string exe, List<string> args, string carpeta, double dur, Action<double> va, CancellationToken ct)
        {
            using (var p = new Process { StartInfo = new ProcessStartInfo(exe, Util.Args(args)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = carpeta } })
            {
                p.OutputDataReceived += (s, e) => { var m = Regex.Match(e.Data ?? "", @"^out_time_us=(\d+)"); if (m.Success && dur > 0) va?.Invoke(Math.Min(1, double.Parse(m.Groups[1].Value) / 1e6 / dur)); };
                lock (llave) { ct.ThrowIfCancellationRequested(); p.Start(); proceso = p; } p.BeginOutputReadLine(); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                using (ct.Register(() => { try { p.Kill(); } catch { } })) { var err = p.StandardError.ReadToEndAsync(); await Task.Run(() => p.WaitForExit()); lock (llave) proceso = null; var t = await err; ct.ThrowIfCancellationRequested(); return p.ExitCode == 0 ? null : t.Trim() == "" ? "error " + p.ExitCode : t; }
            }
        }
        /// escucha un archivo entero. va(fase, 0..1)
        public static async Task<List<Parrafo>> Escuchar(string ruta, string idioma, Action<string, double> va, CancellationToken ct) => Parrafos(await Oir(ruta, idioma, va, ct));
        /// lo mismo, palabra a palabra: [empieza, acaba, "texto"]. Lo usa también la letra flotante (LetraOido.cs)
        public static async Task<List<object[]>> Oir(string ruta, string idioma, Action<string, double> va, CancellationToken ct)
        {
            var ff = await Task.Run(() => Subs.Ff()); var mo = Subs.Modelos.FirstOrDefault(Subs.HayModelo); if (ff == "" || mo == null) throw new Aviso("Falta la IA que escucha.");
            string id = "texto_" + Guid.NewGuid().ToString("N").Substring(0, 8), raw = Path.Combine(Path.GetTempPath(), id + ".raw"), wav = Path.Combine(Path.GetTempPath(), id + ".wav"), sal = Path.Combine(Subs.Dir, id + ".json");
            try
            {
                va("Sacando el sonido…", 0); var e = await Correr(ff, new List<string> { "-y", "-nostdin", "-hide_banner", "-loglevel", "error", "-i", ruta, "-map", "0:a:0", "-ac", "1", "-ar", "16000", "-f", "s16le", raw }, Path.GetTempPath(), 0, null, ct);
                if (e != null && (!File.Exists(raw) || new FileInfo(raw).Length < 3200))
                {
                    if (e.Contains("No space left")) throw new Aviso("No queda sitio en el disco."); App.Log("a texto: sonido", new Exception(e.Split('\n').Last()));
                    throw new Aviso(e.Contains("matches no streams") ? "Ese archivo no tiene sonido." : "No he podido abrir ese archivo. Puede que esté a medias o protegido.");
                }
                var (niv, u, tr) = await Task.Run(() => { var n = Subs.Niveles(raw, 16000); double x = Subs.Umbral(n); return (n, x, Subs.Ratos(n, x)); }); if (tr.Count == 0) return new List<object[]>(); ct.ThrowIfCancellationRequested();
                await Task.Run(() => EditorNuevo.EscribirTrozos(raw, wav, tr)); va("Escuchando… (al principio tarda un poco más)", 0);
                e = await Correr(ff, new List<string> { "-y", "-nostdin", "-hide_banner", "-loglevel", "error", "-nostats", "-progress", "pipe:1", "-i", wav, "-af", $"asetnsamples=n=1600,whisper=model={mo.Archivo}:language={idioma}:queue=30:max_len=1:format=json:destination={id}.json", "-f", "null", "-" }, Subs.Dir, (tr[tr.Count - 1].Q + 1) * 30.0, x => va("Escuchando…", x), ct);
                if (e != null) { App.Log("a texto: whisper", new Exception(e.Split('\n').Last())); throw new Aviso("La IA que escucha se ha parado. Prueba otra vez."); }
                return File.Exists(sal) ? await Task.Run(() => EditorNuevo.Palabras(File.ReadAllLines(sal, Encoding.UTF8), tr, niv, u, 0)) : new List<object[]>();
            }
            finally { foreach (var f in new[] { raw, wav, sal }) try { File.Delete(f); } catch { } }
        }
        /// palabras [empieza, acaba, "texto"] → párrafos: corta al acabar una frase si hay una pausa o ya es largo, y siempre en las pausas grandes
        public static List<Parrafo> Parrafos(List<object[]> pal)
        {
            var r = new List<Parrafo>(); var b = new StringBuilder(); double desde = 0, antes = 0;
            foreach (var p in pal)
            {
                double s = Convert.ToDouble(p[0]), e = Convert.ToDouble(p[1]); var t = (string)p[2];
                if (b.Length > 0) { double hueco = s - antes; bool frase = ".?!…".IndexOf(b[b.Length - 1]) >= 0; if (hueco > 4 || frase && (hueco > 1.3 && b.Length > 80 || b.Length > 450)) { r.Add(new Parrafo { Desde = desde, Texto = b.ToString() }); b.Clear(); } }
                if (b.Length == 0) desde = s; else if (!Regex.IsMatch(t, @"^[,.;:!?…%)»]")) b.Append(' '); b.Append(t); antes = e;
            }
            if (b.Length > 0) r.Add(new Parrafo { Desde = desde, Texto = b.ToString() }); return r;
        }
        static string Hora(double s) => s >= 3600 ? $"{(int)s / 3600}:{(int)s / 60 % 60:00}:{(int)s % 60:00}" : $"{(int)s / 60}:{(int)s % 60:00}";

        // ---------- la ventana ----------
        class Hecho { public string Nombre; public List<Parrafo> P; public string Error; }
        const int W = 680, H = 580; public static Form Ventana; static bool saliendo; public static TextBox Hoja; static Button bElegir, bTiempos, bCopiar, bGuardar, bParar, bBuena, bRapida; static readonly Dictionary<string, Button> bIdioma = new Dictionary<string, Button>(); static Label lNada;
        static readonly List<Hecho> hechos = new List<Hecho>(); static readonly List<string> cola = new List<string>(); static CancellationTokenSource corta; static string idioma = "auto", fase = "", ahora = "", dicho = "", carpeta = ""; static double pct; static bool tiempos, mal, retocado, poniendo; static System.Windows.Forms.Timer reloj;
        public static bool Trabajando => corta != null; public static string Dicho => dicho;
        public static void Mostrar() => Mostrar(null);
        public static void Mostrar(string[] rutas)
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; bIdioma.Clear(); var f = VentanaHerr.Nueva("Audio a texto", W, H, Pintar, () => saliendo); f.AllowDrop = true;
                bElegir = HBoton.Nuevo("ELEGIR ARCHIVO…", 16, 58, 160, 32, Elegir, 9); f.Controls.Add(bElegir); int x = W - 16 - 3 * 92 + 6;
                foreach (var (k, n) in new[] { ("auto", "AUTO"), ("es", "ESPAÑOL"), ("en", "INGLÉS") }) { var kk = k; var b = HBoton.Nuevo(n, x, 58, 86, 32, () => { if (Trabajando) return; idioma = kk; Refrescar(); }, 8.5); bIdioma[k] = b; f.Controls.Add(b); x += 92; }
                Hoja = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Segoe UI", 11), Location = new Point(18, 146), Size = new Size(W - 36, H - 146 - 100), MaxLength = 0, HideSelection = false };
                Hoja.TextChanged += (s, e) => { if (!poniendo) retocado = true; }; f.Controls.Add(Hoja);
                lNada = VentanaHerr.Texto("", 18, 150, W - 36, 120, 10.5, Color.White); f.Controls.Add(lNada);
                bBuena = HBoton.Nuevo("", 18, 280, 300, 40, () => _ = Instalar("buena"), 9); bRapida = HBoton.Nuevo("", 328, 280, 300, 40, () => _ = Instalar("rapida"), 9); f.Controls.Add(bBuena); f.Controls.Add(bRapida);
                bCopiar = HBoton.Nuevo("COPIAR", 16, H - 86, 150, 36, Copiar, 9.5); bGuardar = HBoton.Nuevo("GUARDAR EN .TXT", 176, H - 86, 170, 36, () => Guardar(null), 9); bTiempos = HBoton.Nuevo("CON LOS MINUTOS", 356, H - 86, 160, 36, Tiempos, 8.5); bParar = HBoton.Nuevo("CANCELAR", W - 136, H - 86, 120, 36, Parar, 9); f.Controls.AddRange(new Control[] { bCopiar, bGuardar, bTiempos, bParar });
                lNada.BringToFront(); bBuena.BringToFront(); bRapida.BringToFront();
                VentanaHerr.Soltable(f, a => Añadir(a)); f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f); Escribir();
                if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 250 }; reloj.Tick += (s, e) => { if (Ventana == null || Ventana.IsDisposed || !Ventana.Visible) return; if (Trabajando || Subs.Instalando) Refrescar(); }; } reloj.Start();
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); if (rutas != null) Añadir(rutas);
            if (Subs.HayAlgo) _ = Task.Run((Action)Subs.Mirar).ContinueWith(t => { try { var v = Ventana; if (v != null && v.IsHandleCreated) v.BeginInvoke((Action)Refrescar); } catch (InvalidOperationException) { } });
        }
        static void Parar() { if (Subs.Instalando) Subs.Cancelar(); else { cola.Clear(); try { corta?.Cancel(); } catch (ObjectDisposedException) { } } }
        public static void CerrarTodo() { reloj?.Stop(); reloj = null; cola.Clear(); try { corta?.Cancel(); } catch (ObjectDisposedException) { } lock (llave) try { proceso?.Kill(); } catch { } if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static async Task Instalar(string m) { if (Subs.Instalando) return; dicho = ""; mal = false; var t = Subs.Instalar(m); Refrescar(); if (!await t && Subs.UltimoError != "cancelado") { dicho = "No se ha podido instalar: " + Subs.UltimoError; mal = true; } Refrescar(); if (Subs.Lista && cola.Count > 0) _ = Empezar(); }
        static void Elegir() { using (var o = new OpenFileDialog { Title = "Elige un audio o un vídeo", Multiselect = true, Filter = "Audios y vídeos|" + string.Join(";", VentanaPanel.ExtAudio.Concat(VentanaPanel.ExtVideo).Concat(Medio.MasAudio).Select(x => "*" + x)) + "|Todos los archivos|*.*" }) if (o.ShowDialog(Ventana) == DialogResult.OK) Añadir(o.FileNames); }
        public static void Añadir(string[] rutas)
        {
            var l = rutas.Where(File.Exists).ToList(); if (l.Count == 0) { dicho = "Suelta el archivo, no la carpeta."; mal = true; Refrescar(); return; }
            if (!Trabajando && retocado && Hoja.Text.Trim() != "") { retocado = false; dicho = "Has cambiado el texto a mano y lo perderías. Cópialo o guárdalo, y suelta el archivo otra vez."; mal = true; Refrescar(); return; }
            if (!Trabajando) { cola.Clear(); hechos.Clear(); carpeta = Path.GetDirectoryName(l[0]); Escribir(); } cola.AddRange(l); dicho = ""; mal = false; if (!Trabajando && Subs.Lista) _ = Empezar(); Refrescar();
        }
        static async Task Empezar()
        {
            if (Trabajando) return; var c = corta = new CancellationTokenSource(); int desde = App.Ahora; string lengua = idioma; bool cancelado = false;
            try
            {
                while (cola.Count > 0)
                {
                    var r = cola[0]; cola.RemoveAt(0); ahora = Path.GetFileName(r); fase = "Empezando…"; pct = 0; Refrescar(); var h = new Hecho { Nombre = ahora };
                    try { h.P = await Escuchar(r, lengua, (f, p) => { fase = f; pct = p; }, c.Token); if (h.P.Count == 0) h.Error = "No he oído a nadie hablar."; }
                    catch (OperationCanceledException) { cancelado = true; break; } catch (Aviso ex) { h.Error = ex.Message; } catch (Exception ex) { App.Log("a texto", ex); h.Error = "Algo ha fallado: " + ex.Message; }
                    hechos.Add(h); Escribir();
                }
            }
            finally { corta = null; c.Dispose(); }
            int bien = hechos.Count(x => x.Error == null); mal = bien < hechos.Count; dicho = cancelado ? "Cancelado." : hechos.Count == 1 && mal ? hechos[0].Error : mal ? "Hechos " + bien + " de " + hechos.Count + "." : "Hecho en " + Hora((App.Ahora - desde) / 1000.0) + ". Repásalo: la IA se equivoca a veces, sobre todo con nombres.";
            Refrescar(); if (!cancelado && bien > 0 && (Ventana == null || !Ventana.Visible || Form.ActiveForm != Ventana)) Gratis.Avisar("Ya he pasado el audio a texto.");
        }
        static string Todo(bool conTiempos) => string.Join("\r\n\r\n\r\n", hechos.Select(h => (hechos.Count + cola.Count > 1 ? "=== " + h.Nombre + " ===\r\n\r\n" : "") + (h.Error != null ? (hechos.Count + cola.Count > 1 ? "(" + h.Error + ")" : "") : string.Join("\r\n\r\n", h.P.Select(p => (conTiempos ? "[" + Hora(p.Desde) + "] " : "") + p.Texto)))));
        static void Escribir() { if (Hoja == null || Hoja.IsDisposed) return; poniendo = true; Hoja.Text = Todo(tiempos); Hoja.Select(0, 0); poniendo = false; retocado = false; }
        static void Tiempos()
        {
            if (Hoja.Text.Trim() == "") return; if (retocado) { dicho = "Has cambiado el texto a mano: si pongo o quito los minutos lo perderías. Cópialo o guárdalo antes, y pulsa otra vez."; mal = true; retocado = false; Refrescar(); return; }
            tiempos = !tiempos; dicho = ""; Escribir(); Refrescar();
        }
        static void Copiar() { if (Hoja.Text.Trim() == "") return; try { Clipboard.SetText(Hoja.Text); dicho = "Copiado. Pégalo donde quieras con Ctrl+V."; mal = false; } catch (Exception ex) { App.Log("a texto copiar", ex); dicho = "Windows no me ha dejado copiar. Prueba otra vez."; mal = true; } Refrescar(); }
        public static void Guardar(string donde)
        {
            if (Hoja.Text.Trim() == "") return;
            if (donde == null) using (var o = new SaveFileDialog { Title = "Guardar el texto", Filter = "Texto|*.txt", FileName = (hechos.Count > 0 ? Path.GetFileNameWithoutExtension(hechos[0].Nombre) : "Texto") + ".txt", InitialDirectory = Directory.Exists(carpeta) ? carpeta : "" }) { if (o.ShowDialog(Ventana) != DialogResult.OK) return; donde = o.FileName; }
            try { File.WriteAllText(donde, Hoja.Text, new UTF8Encoding(true)); dicho = "Guardado: " + Path.GetFileName(donde); mal = false; } catch (Exception ex) { App.Log("a texto guardar", ex); dicho = "No se ha podido guardar: " + ex.Message; mal = true; } Refrescar();
        }
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; bool hay = Hoja.Text.Trim() != "", ia = Subs.Lista, baja = Subs.Instalando;
            foreach (var b in bIdioma) HBoton.Marcar(b.Value, b.Key == idioma, Trabajando); HBoton.Marcar(bCopiar, hay && !Trabajando, !hay); HBoton.Marcar(bGuardar, false, !hay); HBoton.Marcar(bTiempos, tiempos, !hay); bParar.Visible = Trabajando || baja; Hoja.ReadOnly = Trabajando; Hoja.BackColor = Tema.F;
            bBuena.Visible = bRapida.Visible = !ia && !baja; bBuena.Text = "INSTALAR LA BUENA (" + Subs.Mb(Subs.De("buena")) + " MB)"; bRapida.Text = "INSTALAR LA RÁPIDA (" + Subs.Mb(Subs.De("rapida")) + " MB)";
            lNada.Visible = !hay && !Trabajando; Hoja.Visible = !lNada.Visible;
            lNada.Text = baja ? "Bajando la IA que escucha. Puedes cerrar esta ventana, sigue sola." : !ia ? "Falta la IA que escucha. Es la misma que hace los subtítulos del editor y solo se baja una vez." + (cola.Count > 0 ? "\n\nEn cuanto esté, empiezo con «" + Path.GetFileName(cola[0]) + "»." : "\n\nLa buena se equivoca menos. La rápida va mejor en PCs flojos.") : "Suelta aquí la grabación de una clase, una nota de voz o un vídeo, y te lo escribo.\n\nTodo se hace en tu PC: el audio no se manda a ningún sitio.";
            Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ro = new SolidBrush(Color.FromArgb(255, 130, 120))) using (var ve = new SolidBrush(Color.FromArgb(120, 230, 130))) using (var pen = new Pen(Tema.TC(90), 1)) using (var ba = new SolidBrush(Tema.TC(255))) using (var fo = new SolidBrush(Tema.Subir(Tema.F, 40))) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString("¿En qué idioma hablan?", fp, gr, new RectangleF(W - 442, 66, 150, 18), sf); g.DrawLine(pen, 12, H - 92, W - 12, H - 92); g.DrawLine(pen, 12, 140, W - 12, 140);
                bool baja = Subs.Instalando;
                if (Trabajando || baja) { double p = baja ? Subs.Pct : pct; g.DrawString(baja ? Subs.Detalle : ahora + (cola.Count > 0 ? "  (y " + cola.Count + " más)" : "") + "  ·  " + fase + (p > 0 ? " " + (int)(p * 100) + " %" : ""), fb, Brushes.White, new RectangleF(16, 98, W - 32, 18), sf); g.FillRectangle(fo, 18, 122, W - 36, 8); g.FillRectangle(ba, 18, 122, (float)((W - 36) * Math.Max(0, Math.Min(1, p))), 8); }
                else g.DrawString(hechos.Count == 0 ? "" : hechos.Count == 1 ? hechos[0].Nombre : hechos.Count + " archivos", fb, Brushes.White, new RectangleF(16, 106, W - 32, 18), sf);
                g.DrawString(dicho != "" ? dicho : "AUTO = lo adivina la IA. Una hora de audio puede tardar unos minutos.", fp, dicho == "" ? gr : mal ? ro : ve, new RectangleF(14, H - 42, W - 28, 34));
            }
        }
    }
}
