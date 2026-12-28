// ================= MÚSICA: pestaña YOUTUBE MUSIC (y las barras que se mueven) =================
// music.youtube.com dentro de la ventana de Música, con el mismo navegador sin anuncios que el Browser integrado (YtVista:
// uBlock + la capa de c00lgui; el mismo perfil, así la sesión de Google es la misma). Se abre la primera vez que se pulsa
// la pestaña ▶ YOUTUBE MUSIC (antes no gasta nada).
// ⬇ DESCARGAR = la canción que suena, en MP3 (con portada y datos) a la carpeta elegida en MI MÚSICA, como
// "Artista - Título.mp3" (así la biblioteca la lee bien). Es un yt-dlp propio por canción: se pueden bajar varias.
// Qué suena: cada segundo se le pregunta a la página (#movie_player.getVideoData() y la barra de YouTube Music).
// Lo tuyo y YouTube Music no suenan a la vez: el script Extra avisa con 'mus:play' / 'mus:pausa' (llegan por
// YtVista.Mensaje) y el ▶ de MI MÚSICA pausa el vídeo (PausarYt). Mientras suena YouTube Music, las skins se callan.
// En pruebas: EXE_YT_DIR, EXE_YT_MUDO, EXE_YT_PRUEBA (las del Browser integrado).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Musica
    {
        internal class YtCancion { public string Foto = "", Id = "", Titulo = "", Artista = ""; public bool Suena; }
        internal class Bajada { public string Id, Nombre; public volatile Process P; public double Pct = -1; public bool Cancelada; }

        const string YtInicio = "https://music.youtube.com/";
        static bool modoYt, ytSuena, ytArrancando, ytPreguntando;
        static Button bMi, bYt, bYtDesc;
        static PictureBox vis;
        static List<Control> soloMi = new List<Control>(), soloYt = new List<Control>();
        static System.Windows.Forms.Panel ytCaja;
        static TextBox ytBuscar;
        internal static YtVista YtV;
        internal static string YtProblema = "", YtEstado = "";
        internal static YtCancion YtAhora = new YtCancion();
        // por dónde va la canción (se pregunta cada segundo; entre medias, por reloj): para la letra flotante
        static double ytVa; static int ytVaT; internal static double YtDura; internal static double YtVaPor => ytVa + (YtAhora.Suena ? Math.Min(2500, Math.Max(0, unchecked(App.Ahora - ytVaT))) / 1000.0 : 0);
        internal static readonly List<Bajada> Bajando = new List<Bajada>();
        internal static readonly HashSet<string> YtBajadas = new HashSet<string>();
        internal static bool ModoYt => modoYt;
        internal static bool YtOcupada => ytArrancando || ytCallar;
        // al cerrarla para ahorrar: qué sonaba y por dónde iba. ytCallar = al volver se abre muda y en pausa
        internal static string YtVolver; internal static double YtSegundo; static bool ytCallar;
        internal static bool SonandoLocal => sonando;
        static readonly Timer ytTimer = new Timer { Interval = 1000 };
        static readonly Timer visTimer = new Timer { Interval = 60 };

        // avisa a c00lgui cuando el vídeo (la canción) empieza o se para
        const string Extra = @"(function () {
  // el aviso de cookies de Google es transparente: sin esto sale negro sobre negro
  if (/^consent\./.test(location.hostname)) document.addEventListener('DOMContentLoaded', function () { document.documentElement.style.background = '#fff'; });
  if (window.top !== window || window.__c00lMus) return; window.__c00lMus = 1;
  // «¿Quieres salir de este sitio?» al cambiar de canción dejaba la página parada esperando un clic
  window.addEventListener('beforeunload', function (e) { e.stopImmediatePropagation(); }, true);
  function di(m) { try { chrome.webview.postMessage(m); } catch (e) {} }
  function es(e) { return e.target && e.target.tagName === 'VIDEO'; }
  document.addEventListener('play', function (e) { if (es(e)) di('mus:play'); }, true);
  document.addEventListener('pause', function (e) { if (es(e)) di('mus:pausa'); }, true);
  document.addEventListener('ended', function (e) { if (es(e)) di('mus:pausa'); }, true);
})();";
        // qué suena (id, título, artista y si está sonando)
        const string QueSuena = @"(function () { try {
  var p = document.getElementById('movie_player'); var d = p && p.getVideoData ? p.getVideoData() : null;
  var v = document.querySelector('video'); var b = document.querySelector('ytmusic-player-bar');
  var t = b && b.querySelector('.title'); var a = b && b.querySelector('.byline');
  return JSON.stringify({ id: (d && d.video_id) || '', t: ((t && t.textContent) || (d && d.title) || '').trim(),
    a: ((a && a.textContent) || (d && d.author) || '').trim(), s: !!(v && !v.paused && !v.ended), c: v ? v.currentTime : 0, l: v && isFinite(v.duration) ? v.duration : 0,
    f: (function () { var m = navigator.mediaSession && navigator.mediaSession.metadata, w = m && m.artwork; return w && w.length ? w[w.length - 1].src : ''; })() });
} catch (e) { return ''; } })()";

        static int visMira = App.Ahora; static bool visTapado;   // tapada, las barras no se dibujan
        static void EngancharYt()
        {
                ytTimer.Tick += async (s, e) => { try { await Preguntar(); } catch (Exception ex) { App.Log("Musica.Preguntar", ex); } };
                visTimer.Tick += (s, e) =>
                {
                    if (!Vivo || vis == null || !v.Visible || modoYt) { visTimer.Stop(); return; }
                    if (unchecked(App.Ahora - visMira) > 600) { visMira = App.Ahora; visTapado = Ahorro.NoSeVe(v); } if (!visTapado) vis.Invalidate();
                    if (!sonando && visAlto.All(x => x < 0.05f)) visTimer.Stop();
                };
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        static void Pista(TextBox t, string s) => t.HandleCreated += (o, e) => SendMessage(t.Handle, 0x1501, (IntPtr)1, s);

        // ---------- la pestaña ----------
        static Control[] CrearYt()
        {
            var bAtr = HBoton.Nuevo("◀", 16, 56, 34, 30, () => YtV?.Atras(), 10); bAtr.Font = G.Fnt("Segoe UI Symbol", 10);
            var bAde = HBoton.Nuevo("▶", 54, 56, 34, 30, () => YtV?.Adelante(), 10); bAde.Font = G.Fnt("Segoe UI Symbol", 10);
            var bIni = HBoton.Nuevo("⌂", 92, 56, 34, 30, () => YtV?.Ir(YtInicio), 12); bIni.Font = G.Fnt("Segoe UI Symbol", 12);
            var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(132, 56), Size = new Size(380, 30) };
            var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(378, 28) };
            ytBuscar = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 9.5), Location = new Point(8, 6), Size = new Size(364, 18) };
            ytBuscar.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BuscarYt(ytBuscar.Text); } };
            Pista(ytBuscar, "Busca una canción, un artista o un álbum…");
            db.Controls.Add(ytBuscar); mb.Controls.Add(db);
            var bBus = HBoton.Nuevo("BUSCAR", 518, 56, 84, 30, () => BuscarYt(ytBuscar.Text), 8);
            bYtDesc = HBoton.Nuevo("⬇ DESCARGAR LA QUE SUENA", MusW - 246, 56, 230, 30, () => { _ = DescargarYt(); }, 8);
            ytCaja = new System.Windows.Forms.Panel { BackColor = Color.Black, Location = new Point(16, 108), Size = new Size(MusW - 32, MusH - 120) };
            ytCaja.Paint += (s, e) =>
            {
                try
                {
                    if (YtV != null && YtV.Listo) return;
                    var t = YtProblema != "" ? YtProblema : "Abriendo YouTube Music…";
                    TextRenderer.DrawText(e.Graphics, t, G.Fnt("Arial", 11, FontStyle.Bold), ytCaja.ClientRectangle, YtProblema != "" ? G.C(255, 150, 120) : G.C(170, 170, 170),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                }
                catch (Exception ex) { App.Log("Musica.ytCaja", ex); }
            };
            soloYt = new List<Control> { bAtr, bAde, bIni, mb, bBus, bYtDesc, ytCaja };
            foreach (var c in soloYt) c.Visible = false;
            return soloYt.ToArray();
        }

        internal static void Modo(bool yt)
        {
            modoYt = yt;
            if (!Vivo) return;
            v.SuspendLayout();
            foreach (var c in soloMi) c.Visible = !yt;
            foreach (var c in soloYt) c.Visible = yt;
            v.ResumeLayout();
            if (yt)
            {
                ytTimer.Start();
                if (YtV == null && !ytArrancando) _ = ArrancarYt();
                else YtV?.Control?.Focus();
            }
            else if (YtV == null) ytTimer.Stop();   // si sigue sonando, se sigue mirando qué suena: lo usan la letra flotante y el perfil de Discord
            Estado(); RepintarYt(); Ahorro.Ya();
        }

        internal static void BuscarYt(string t)
        {
            t = (t ?? "").Trim(); if (t == "" || YtV == null) return;
            if (YouTube.Permitido(t) && t.StartsWith("http")) YtV.Ir(t);
            else YtV.Ir("https://music.youtube.com/search?q=" + Uri.EscapeDataString(t));
            YtV.Control?.Focus();
        }

        static async Task ArrancarYt()
        {
            if (!Environment.Is64BitProcess) { YtProblema = "YouTube Music aquí dentro necesita Windows de 64 bits."; RepintarYt(); return; }
            if (!YouTube.HayKit) { YtProblema = "Faltan los archivos del navegador junto a EXE.exe (Microsoft.Web.WebView2…). Vuelve a bajar c00lgui de GitHub."; RepintarYt(); return; }
            if (YouTube.Runtime() == null) { YtProblema = "Falta el «WebView2 Runtime» de Microsoft (viene con Windows 11). Bájalo gratis de Microsoft y vuelve a abrir esto."; RepintarYt(); return; }
            ytArrancando = true; YtProblema = ""; RepintarYt();
            try
            {
                Directory.CreateDirectory(YouTube.Dir);
                await IniciarYt(YouTube.UBlockLocal());
                ytCaja?.Invalidate();
                if (YouTube.UBlockLocal() == null)
                {
                    // sin uBlock todavía: se baja (como en el Browser integrado) y se pone; mientras, va la capa de c00lgui
                    YtEstado = "bajando uBlock Origin Lite (la otra protección)…"; RepintarYt();
                    await YouTube.BajarUBlock(false);
                    var ub = YouTube.UBlockLocal();
                    if (ub != null && YtV != null && YtV.Listo) { await YtV.PonerUBlock(ub, Path.GetFileName(ub)); await Task.Delay(2500); YtV?.Recargar(); }
                    YtEstado = "";
                }
            }
            catch (Exception ex)
            {
                if (ex is FileNotFoundException || ex is DllNotFoundException || ex is BadImageFormatException || ex.GetType().Name.Contains("RuntimeNotFound"))
                    YtProblema = "No se pudo abrir el motor del navegador (WebView2). Prueba a instalar el «WebView2 Runtime» de Microsoft.";
                else YtProblema = "No se pudo abrir YouTube Music: " + ex.Message;
                App.Log("Musica.ArrancarYt", ex);
                CerrarYt();
            }
            finally { ytArrancando = false; RepintarYt(); ytCaja?.Invalidate(); }
        }
        // separada (y sin inline) para que las DLL de WebView2 solo se carguen aquí
        [MethodImpl(MethodImplOptions.NoInlining)]
        static async Task IniciarYt(string ub)
        {
            var w = new YtVista();
            w.Cambio += () => { try { if (Vivo) v.BeginInvoke((Action)RepintarYt); } catch { } };
            w.Mensaje += m => { try { if (Vivo) v.BeginInvoke((Action)(() => YtMensaje(m))); } catch { } };
            YtV = w; Ahorro.Empezar(); var url = YtVolver ?? YtInicio; YtVolver = null; ytCallar = w.EmpezarMudo = IdDe(url) != "";
            if (ytCallar) _ = Task.Delay(25000).ContinueWith(t => { if (YtV == w && ytCallar) { ytCallar = false; w.SinSonido = false; } }, TaskScheduler.FromCurrentSynchronizationContext());   // por si no llega a sonar nunca
            await w.Iniciar(ytCaja, Path.Combine(YouTube.Dir, "datos"), url, ub, ub == null ? null : Path.GetFileName(ub), Extra);
        }
        /// la cierra del todo recordando la canción (la próxima vez sale en pausa y por donde iba). bajar = si se está viendo, vuelve a MI MÚSICA
        internal static async void YtSoltar(bool yo = false)
        {
            var w = YtV; if (w == null) return;
            try
            {
                w.Despertar(); double s = 0; var r = await w.Js("(function(){var v=document.querySelector('video');return v?v.currentTime:0})()"); double.TryParse(r, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s);
                if (YtV != w || !yo && await w.Suena()) return; var d = w.Direccion; var id = YtAhora.Id;
                YtVolver = IdDe(d) != "" ? d : id != "" ? "https://music.youtube.com/watch?v=" + id : d.StartsWith(YtInicio) ? d : null; YtSegundo = s;
            }
            catch (Exception ex) { App.Log("Musica.YtSoltar", ex); }
            CerrarYt(); if (yo && modoYt && Vivo && v.Visible) Modo(false); RepintarYt();
        }
        static void CerrarYt()
        {
            ytTimer.Stop();
            var w = YtV; YtV = null;
            if (w != null) { try { w.Cerrar(); } catch { } }
            if (ytSuena) { ytSuena = false; DevolverSkin(); }
            YtAhora = new YtCancion();
        }

        static void YtMensaje(string m)
        {
            if (ytCallar && m == "mus:play")
            {
                ytCallar = false; var w = YtV; if (w == null) return;
                _ = w.Js("(function(){var v=document.querySelector('video');if(v){v.pause();v.currentTime=" + YtSegundo.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "}})()").ContinueWith(t => Task.Delay(400).ContinueWith(x => w.SinSonido = false, TaskScheduler.FromCurrentSynchronizationContext()), TaskScheduler.FromCurrentSynchronizationContext()); return;
            }
            if (m == "mus:play") SuenaYt(true);
            else if (m == "mus:pausa") SuenaYt(false);
        }
        static void SuenaYt(bool si)
        {
            if (si == ytSuena) return;
            ytSuena = si;
            if (si)
            {
                if (sonando) PlayPausa();   // lo tuyo se pausa (y se queda donde iba)
                CallarSkins();
            }
            else DevolverSkin();
            RepintarYt();
        }
        // el ▶ de tu música para YouTube Music
        static void PausarYt()
        {
            if (YtV == null || !YtV.Listo) return;
            _ = YtV.Js("(function(){var v=document.querySelector('video');if(v&&!v.paused)v.pause();})()");
            ytSuena = false;
        }

        static async Task Preguntar()
        {
            if (ytPreguntando || YtV == null || !YtV.Listo || YtV.Nivel == 2) return;
            ytPreguntando = true;
            try
            {
                var r = await YtV.Js(QueSuena);
                var c = new YtCancion();
                try
                {
                    var js = new JavaScriptSerializer();
                    var s = r != null ? js.Deserialize<string>(r) : null;
                    if (!string.IsNullOrEmpty(s))
                    {
                        var d = D.Dic(js.DeserializeObject(s));
                        c.Id = D.Str(D.Get(d, "id")) ?? ""; c.Titulo = D.Str(D.Get(d, "t")) ?? ""; c.Artista = D.Str(D.Get(d, "a")) ?? "";
                        c.Suena = D.Get(d, "s") is bool b && b; c.Foto = D.Str(D.Get(d, "f")) ?? "";
                        ytVa = Convert.ToDouble(D.Get(d, "c") ?? 0, System.Globalization.CultureInfo.InvariantCulture); ytVaT = App.Ahora; YtDura = Convert.ToDouble(D.Get(d, "l") ?? 0, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
                catch { }
                // la barra de YouTube Music pone "Artista • Álbum • año": solo el artista
                int i = c.Artista.IndexOf(" • ", StringComparison.Ordinal); if (i > 0) c.Artista = c.Artista.Substring(0, i).Trim();
                if (c.Id == "") c.Id = IdDe(YtV?.Direccion); if (c.Foto == "" && c.Id != "") c.Foto = "https://i.ytimg.com/vi/" + c.Id + "/mqdefault.jpg";
                if (c.Id != YtAhora.Id || c.Titulo != YtAhora.Titulo || c.Artista != YtAhora.Artista || c.Suena != YtAhora.Suena || c.Foto != YtAhora.Foto) { YtAhora = c; RepintarYt(); }
                if (c.Suena != ytSuena) SuenaYt(c.Suena);
            }
            finally { ytPreguntando = false; }
        }
        internal static string IdDe(string url)
        {
            var m = System.Text.RegularExpressions.Regex.Match(url ?? "", @"[?&]v=([A-Za-z0-9_-]{11})");
            return m.Success ? m.Groups[1].Value : "";
        }

        static void RepintarYt()
        {
            if (!Vivo) return;
            if (bYtDesc != null)
            {
                var id = YtAhora.Id;
                var b = Bajando.FirstOrDefault(x => x.Id == id);
                bYtDesc.Text = id == "" ? "⬇ DESCARGAR LA QUE SUENA"
                    : b != null ? (b.Pct >= 0 ? $"⬇ BAJANDO… {b.Pct:0}%" : "⬇ BAJANDO…")
                    : YtBajadas.Contains(id) ? "✔ YA ESTÁ EN TU MÚSICA" : "⬇ DESCARGAR LA QUE SUENA";
                HBoton.Marcar(bYtDesc, id != "" && b == null && !YtBajadas.Contains(id));
            }
            if (modoYt) v.Invalidate(new Rectangle(0, (int)(86 * App.K), v.ClientSize.Width, (int)(22 * App.K)));
        }

        // la línea de debajo de la barra: qué suena, qué se baja y adónde
        static void PintarYt(Graphics g, Brush acento, Brush gris, Font fA, Font fe, StringFormat fmt)
        {
            string izq; Brush bi = gris;
            if (YtProblema != "") { izq = "✖ " + YtProblema; }
            else if (YtEstado != "") { izq = YtEstado; bi = acento; }
            else if (Bajando.Count > 0)
            {
                izq = "⬇ bajando " + string.Join(", ", Bajando.Select(b => b.Nombre + (b.Pct >= 0 ? $" ({b.Pct:0}%)" : "")));
                bi = acento;
            }
            else if (YtAhora.Id != "" && YtAhora.Titulo != "") { izq = (YtAhora.Suena ? "♪ Suena: " : "❚❚ En pausa: ") + YtAhora.Titulo + (YtAhora.Artista != "" ? " — " + YtAhora.Artista : ""); bi = Brushes.White; }
            else izq = "Busca una canción y dale al ▶. Con ⬇ DESCARGAR se guarda en MP3 en tu música.";
            var carpeta = DirSel;
            var der = "→ " + Path.GetFileName(carpeta.TrimEnd('\\')) + "   ✔ sin anuncios";
            float wd = g.MeasureString(der, fA).Width;
            g.DrawString(izq, fA, bi, new RectangleF(16, 89, MusW - 32 - wd - 12, 16), fmt);
            g.DrawString(der, fA, gris, MusW - 16 - wd, 89);
        }

        // ---------- bajar la que suena ----------
        /// baja la canción en MP3 a la carpeta (la elegida en MI MÚSICA si no se dice). Devuelve el archivo, o null.
        internal static async Task<string> DescargarYt(string id = null, string carpeta = null, string nombre = null)
        {
            id = id ?? YtAhora.Id; nombre = nombre ?? (YtAhora.Titulo != "" ? YtAhora.Titulo : id);
            if (string.IsNullOrEmpty(id)) { YtEstado = "Pon una canción en YouTube Music y luego dale a DESCARGAR."; RepintarYt(); return null; }
            if (Bajando.Any(x => x.Id == id)) return null;
            var yt = Motor.Yt; var ff = Motor.Ff; var de = Motor.De;
            if (yt == "" || ff == "") { YtEstado = "Para descargar falta el motor (yt-dlp y ffmpeg): Ajustes > Descargas > BAJAR."; RepintarYt(); return null; }
            carpeta = carpeta ?? (Sel != "" && Directory.Exists(Sel) ? Sel : CarpetaMusica());
            var a = new List<string> { "--newline", "--progress", "--color", "never", "--no-simulate", "--no-mtime", "--encoding", "utf-8", "--no-playlist",
                "--progress-template", "download:C00L|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s",
                "--print", "after_move:C00LFIN|%(filepath)s",
                "--replace-in-metadata", "uploader", " - Topic$", "",
                "-o", Path.Combine(carpeta, "%(artist,uploader)s - %(track,title)s.%(ext)s"),
                "--ffmpeg-location", Path.GetDirectoryName(ff) };
            if (de != "") a.AddRange(new[] { "--js-runtimes", "deno:" + de });
            // MP3 con datos y portada (la miniatura recortada en cuadrado; el \\, es una coma escapada para ffmpeg)
            a.AddRange(new[] { "-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", Descargador.CalidadMp3, "--embed-metadata",
                "--embed-thumbnail", "--convert-thumbnails", "jpg", "--ppa", @"ThumbnailsConvertor+ffmpeg_o:-c:v mjpeg -vf crop=min(iw\\,ih):min(iw\\,ih)" });
            a.Add("https://music.youtube.com/watch?v=" + id);

            var baj = new Bajada { Id = id, Nombre = nombre };
            Bajando.Add(baj); YtEstado = ""; RepintarYt();
            string fin = null; int codigo = -1; var err = new List<string>();
            try
            {
                await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo(yt, Util.Args(a))
                    {
                        UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                    };
                    psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; psi.EnvironmentVariables["PYTHONUTF8"] = "1";
                    using (var p = new Process { StartInfo = psi })
                    {
                        p.OutputDataReceived += (s, e) =>
                        {
                            var l = e.Data; if (l == null) return;
                            if (l.StartsWith("C00LFIN|")) fin = l.Substring(8).Trim();
                            else if (l.StartsWith("C00L|"))
                            {
                                var t = l.Split('|');
                                double hecho = Util.Num(t.Length > 1 ? t[1] : ""), tot = Util.Num(t.Length > 2 ? t[2] : "");
                                if (tot <= 0) tot = Util.Num(t.Length > 3 ? t[3] : "");
                                if (hecho >= 0 && tot > 0) { baj.Pct = Math.Min(100, hecho * 100 / tot); try { if (Vivo) v.BeginInvoke((Action)RepintarYt); } catch { } }
                            }
                        };
                        p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (err) err.Add(e.Data); };
                        p.Start(); baj.P = p;
                        p.BeginOutputReadLine(); p.BeginErrorReadLine();
                        p.WaitForExit(); codigo = p.ExitCode;
                    }
                });
            }
            catch (Exception ex) { lock (err) err.Add(ex.Message); App.Log("Musica.DescargarYt", ex); }
            Bajando.Remove(baj); baj.P = null;
            if (baj.Cancelada) { RepintarYt(); return null; }
            if (codigo == 0 && fin != null && File.Exists(fin))
            {
                YtBajadas.Add(id);
                var n = Path.GetFileNameWithoutExtension(fin);
                YtEstado = "✔ Guardada en tu música: " + n;
                AvisarPanel("⬇ Canción guardada en tu música: " + n);
                RefrescarSiAbierto();
                RepintarYt();
                return fin;
            }
            string ult; lock (err) ult = err.LastOrDefault(x => x.Contains("ERROR")) ?? err.LastOrDefault() ?? ("yt-dlp acabó con el código " + codigo);
            YtEstado = "✖ No se pudo bajar «" + nombre + "»: " + Descargador.Traducir(ult);
            App.Log("Musica.DescargarYt", new Exception(ult));
            RepintarYt();
            return null;
        }
        static void PararBajadas()
        {
            foreach (var b in Bajando.ToArray())
            {
                b.Cancelada = true;
                var p = b.P;
                try { if (p != null && !p.HasExited) using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", $"/T /F /PID {p.Id}") { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit(8000); } catch { }
            }
        }

        /// por qué golpe va la música (con decimales): el de verdad si se sabe el BPM; si no, 110 por minuto. Lo usa el personaje de la barra
        internal static double Golpes()
        {
            if (sonando && Actual != null)
            {
                var inf = Info(Actual);
                if (inf != null && inf.Ok && inf.Bpm > 0 && inf.Conf >= 2.5) return Math.Max(0, (Posicion - inf.GIni) * inf.Bpm / 60.0);
            }
            return (App.Ahora & int.MaxValue) * 110 / 60000.0;
        }

        // ---------- las barras que se mueven (al ritmo si se sabe el BPM de la canción) ----------
        static readonly float[] visAlto = new float[28];
        static readonly Random visRnd = new Random();
        static void PintarVis(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            float w = vis.ClientSize.Width / App.K, h = vis.ClientSize.Height / App.K;
            int n = visAlto.Length; float bw = w / n;
            double golpe = 0.35 + 0.25 * Math.Sin(App.Ahora / 180.0);
            if (sonando && Actual != null)
            {
                var inf = Info(Actual);
                if (inf != null && inf.Ok && inf.Bpm > 0 && inf.Conf >= 2.5)
                {
                    double rr = 1.0; try { if (mp != null) rr = mp.SpeedRatio; } catch { }
                    double fase = ((Posicion - inf.GIni) * inf.Bpm * rr / 60.0) % 1.0; if (fase < 0) fase += 1;
                    golpe = Math.Exp(-fase * 5);
                }
            }
            for (int i = 0; i < n; i++)
            {
                float x = i / (float)(n - 1);
                float objetivo = sonando
                    ? (float)Math.Min(1.0, (0.85 - 0.45 * x) * (0.35 + 0.45 * visRnd.NextDouble()) + golpe * (0.55 - 0.4 * x))
                    : 0.03f;
                visAlto[i] += (objetivo - visAlto[i]) * (objetivo > visAlto[i] ? 0.55f : 0.16f);
                float bh = Math.Max(2f, visAlto[i] * (h - 2));
                var r = new RectangleF(i * bw + 1, h - bh, Math.Max(1f, bw - 2), bh);
                using (var deg = new LinearGradientBrush(new RectangleF(0, 0, w, h + 1), Tema.TCL(90), Tema.TC(255), LinearGradientMode.Vertical))
                    g.FillRectangle(deg, r);
            }
        }
    }
}
