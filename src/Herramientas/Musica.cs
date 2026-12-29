// ================= REPRODUCTOR DE MÚSICA (c00lgui music play3r) =================
// Port de la sección "REPRODUCTOR DE MÚSICA" de c00lgui.ps1 (funciones Mus-*).
// Ventana propia con la estética de c00lgui (como el descargador; usa HBoton.Nuevo y HBoton.Marcar). Se abre con el botón
// "Música" (Abrir = 'c00lgui:musica', lo intercepta Lanzar -> Herramientas.Abrir).
// BIBLIOTECA = una carpeta (por defecto Música\c00lgui; se cambia con CAMBIAR). Cada subcarpeta (y sus subcarpetas) sale
// a la izquierda como una lista; "TODA LA MÚSICA" = todo. Formatos: mp3, m4a, aac, wav, wma, flac (OGG no: MediaPlayer no lo abre).
// Título y artista salen del nombre del archivo ("Artista - Título.mp3", como los guarda el descargador); la portada, de la
// imagen que lleva el MP3 dentro (LeerPortada lee el ID3) o de cover.jpg / folder.jpg de su carpeta.
// Reproducción con un MediaPlayer de WPF (mp); timer (250 ms) mira cuándo acaba cada canción (sin eventos).
// Cola: al tocar una canción, la lista que se ve pasa a ser la cola (Cola) y Orden es el orden (barajado si ALEATORIO).
// REPETIR: todas / una / no. FUNDIDO 0/3/6/9/12 s o AUTOMIX (-1). VOL. IGUAL = todo a -14 LUFS.
// Análisis (LUFS, silencios, BPM y golpes): en EXE va en un hilo aparte (Task) con el ffmpeg del motor, en vez de otro
// proceso de PowerShell; el resultado se guarda en musica.cache con el mismo formato que c00lgui (ruta|ticks|datos).
// Música de las skins: mientras suena, se llama al método "MusicaOff()" del Estilo de la skin (si lo tiene) y al pausar o
// parar, a "MusicaOn()" (Mus-Callar-Skins / Mus-Devolver-Skin). Las skins con música deben mirar Musica.Sonando antes de ponerla.
// Para el descargador: Musica.RefrescarSiAbierto() (Mus-Refrescar-Si-Abierto) al acabar una descarga.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WMedia = System.Windows.Media;

namespace Exe
{
    public static partial class Musica
    {
        // ---------- datos ----------
        internal class Cancion { public string Ruta, Titulo, Artista, Dir, Rel; public long Ticks; }
        internal class Carpeta { public string Ruta, Nombre; public int Nivel, N; }
        internal class InfoMus { public long Ticks; public bool Ok; public double Lufs, Ini, Fin, Dur, Bpm, Conf, BpmIni, GIni, BpmFin, GFin; }
        internal class PlanMus { public string Sig = "", Modo = "fundido"; public double S, X, Rate, Pout, Pin, GOut, GIn, Bpm; public int Ms, Golpes; public bool Hecho, Situada; }
        internal class MixMus { public PlanMus Plan; public int T, Corr; public List<int> Errores = new List<int>(); public bool Fin; }
        class AnaTrabajo { public Cancion C; public Task<string> T; public int Desde; public volatile Process P; }

        static readonly string[] MusExt = { ".mp3", ".m4a", ".aac", ".wav", ".wma", ".flac" };
        const int MusW = 900, MusH = 600;

        // estado ($script:mus)
        internal static List<Cancion> Todas, Vista, Cola;
        internal static List<Carpeta> Carpetas;
        internal static List<int> Orden;
        internal static string Sel = "", Raiz = "", Aviso = "";
        internal static int Pos, AvisoHasta, Fallos, T0, UltPosT, FundeT0, FundeMs;
        internal static Cancion Actual;
        internal static Bitmap Portada;
        internal static double Dur, UltPos = -1, VolSale;
        internal static PlanMus Plan;
        internal static MixMus Mix;
        internal static string Error = "";   // último error del tick ($script:musError)

        // reproductores
        internal static WMedia.MediaPlayer mp, mpSale, mpPre;
        static bool sonando, saliendo;
        static double lat1 = 0.020, latRate = 0.122;
        static bool ordenViejo;

        // ventana
        internal static Form v;
        internal static ListBox lista, carps;
        internal static TextBox buscar;
        static Label rutaLbl;
        static PictureBox barra, volBox;
        static Button btnPlay, btnAle, btnRep, btnFun, btnIgu;
        static Font fnt, fntB;
        static Point? arrastre;

        static readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 250 };
        static readonly System.Windows.Forms.Timer anaTimer = new System.Windows.Forms.Timer { Interval = 300 };
        static readonly System.Windows.Forms.Timer lanzaTimer = new System.Windows.Forms.Timer { Interval = 10 };

        static Musica()
        {
            // (un error no para el timer: si no, la música dejaría de pasar de canción; queda apuntado en Error)
            timer.Tick += (s, e) => { try { Tick(); } catch (Exception ex) { Error = ex.Message; App.Log("Musica.Tick", ex); } };
            anaTimer.Tick += (s, e) => { try { AnaTick(); } catch (Exception ex) { App.Log("Musica.AnaTick", ex); } };
            lanzaTimer.Tick += (s, e) => { try { LanzarMezcla(); } catch (Exception ex) { lanzaTimer.Stop(); App.Log("Musica.Lanzar", ex); } };
            EngancharYt();
        }

        // ---------- API pública ----------
        public static bool Sonando => sonando || ytSuena || Radio.Suena || VerJuntos.Suena; public static bool SonandoLoTuyo => sonando || ytSuena;   // ¿está sonando música tuya o YouTube Music? (las skins callan la suya)
        internal static Form Ventana => v;
        internal static Ajustes Aj => App.Aj;
        static int Ahora => App.Ahora;
        static void GuardarAj() { try { Aj.Guardar(); } catch { } }

        static string CarpetaMusica()
        {
            var c = Aj.MusCarpeta ?? "";
            if (c != "" && Directory.Exists(c)) return c;
            c = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "c00lgui");
            try { Directory.CreateDirectory(c); } catch { }
            return c;
        }
        // "Artista - Título [id de YouTube].mp3" -> título y artista
        internal static (string tit, string art) Datos(string archivo)
        {
            var n = Path.GetFileNameWithoutExtension(archivo);
            n = Regex.Replace(n, @"\s*\[[A-Za-z0-9_-]{11}\]$", "");
            n = Regex.Replace(n, @"^\d{1,3}\s*[-.]\s+", "");
            int i = n.IndexOf(" - ", StringComparison.Ordinal);
            if (i > 0) return (n.Substring(i + 3).Trim(), n.Substring(0, i).Trim());
            return (n.Trim(), "");
        }
        static bool Contiene(string texto, string q) => (texto ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        static bool Vivo => v != null && !v.IsDisposed;

        // ---------- biblioteca ----------
        static void ListarArchivos(string dir, List<FileInfo> res)
        {
            try { foreach (var f in new DirectoryInfo(dir).GetFiles()) if (MusExt.Contains(f.Extension.ToLowerInvariant())) res.Add(f); } catch { }
            try { foreach (var d in new DirectoryInfo(dir).GetDirectories()) ListarArchivos(d.FullName, res); } catch { }
        }
        internal static void Escanear()
        {
            var raiz = CarpetaMusica().TrimEnd('\\'); Raiz = raiz;
            var archivos = new List<FileInfo>(); ListarArchivos(raiz, archivos);
            var cmp = StringComparer.CurrentCultureIgnoreCase;
            var todas = new List<Cancion>();
            foreach (var a in archivos.OrderBy(a => a.DirectoryName, cmp).ThenBy(a => a.Name, cmp))
            {
                var dt = Datos(a.Name);
                long ticks = 0; try { ticks = a.LastWriteTimeUtc.Ticks; } catch { }
                todas.Add(new Cancion { Ruta = a.FullName, Titulo = dt.tit, Artista = dt.art, Dir = a.DirectoryName, Rel = a.DirectoryName.Length >= raiz.Length ? a.DirectoryName.Substring(raiz.Length).TrimStart('\\') : "", Ticks = ticks });
            }
            Todas = todas;
            foreach (var c in todas) AnaPedir(c);   // se analizan poco a poco, en otro hilo
            // carpetas en forma de árbol (cada una con cuántas canciones tiene, contando las de dentro)
            var cs = new List<Carpeta> { new Carpeta { Ruta = raiz, Nombre = "TODA LA MÚSICA", Nivel = 0, N = todas.Count } };
            Rama(raiz, 1, cs);
            cs.InsertRange(1, LasListas());
            Carpetas = cs;
            if (!DeMentira(Sel) && (string.IsNullOrEmpty(Sel) || !Directory.Exists(Sel) || !Sel.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)))
            {
                var ult = Aj.MusUltCarpeta ?? "";
                Sel = ult != "" && Directory.Exists(Path.Combine(raiz, ult)) ? Path.Combine(raiz, ult) : raiz;
            }
            RefrescarCarpetas(); Filtrar();
            if (Vivo) { rutaLbl.Text = "  " + raiz; v.Invalidate(); }
        }
        static void Rama(string dir, int nivel, List<Carpeta> cs)
        {
            DirectoryInfo[] ds; try { ds = new DirectoryInfo(dir).GetDirectories(); } catch { return; }
            foreach (var d in ds.OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var pre = d.FullName + "\\";
                int n = Todas.Count(c => c.Ruta.StartsWith(pre, StringComparison.OrdinalIgnoreCase));
                cs.Add(new Carpeta { Ruta = d.FullName, Nombre = d.Name, Nivel = nivel, N = n });
                Rama(d.FullName, nivel + 1, cs);
            }
        }
        // canciones de la carpeta elegida (y sus subcarpetas) que coinciden con BUSCAR
        internal static void Filtrar()
        {
            if (Todas == null) return;
            var pre = Sel.TrimEnd('\\') + "\\"; var q = buscar != null && !buscar.IsDisposed ? buscar.Text.Trim() : "";
            var vv = new List<Cancion>();
            foreach (var c in Ordenadas(DeMentira(Sel) ? DeLista(Sel) : Todas))
            {
                if (!DeMentira(Sel) && !c.Ruta.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) continue;
                if (q != "" && !Contiene(c.Titulo, q) && !Contiene(c.Artista, q) && !Contiene(c.Rel, q)) continue;
                vv.Add(c);
            }
            Vista = vv;
            if (lista == null || lista.IsDisposed) return;
            lista.BeginUpdate(); lista.Items.Clear();
            if (vv.Count > 0) for (int i = 0; i < vv.Count; i++) lista.Items.Add(i); else lista.Items.Add(-1);
            lista.EndUpdate();
        }
        static void RefrescarCarpetas()
        {
            if (carps == null || carps.IsDisposed) return;
            carps.BeginUpdate(); carps.Items.Clear(); for (int i = 0; i < Carpetas.Count; i++) carps.Items.Add(i); carps.EndUpdate();
        }
        // las descargas (Spotify, audio) que terminan en la biblioteca salen solas
        public static void RefrescarSiAbierto() { try { if (Vivo) Escanear(); } catch (Exception ex) { App.Log("Musica.Refrescar", ex); } }

        // ---------- portada (imagen dentro del MP3: marco APIC de la etiqueta ID3v2) ----------
        internal static Bitmap LeerPortada(string ruta)
        {
            try
            {
                var h = new byte[10]; byte[] buf; int leido = 0;
                using (var fs = File.OpenRead(ruta))
                {
                    if (fs.Read(h, 0, 10) < 10 || h[0] != 0x49 || h[1] != 0x44 || h[2] != 0x33) return null;   // "ID3"
                    int tam = (h[6] << 21) | (h[7] << 14) | (h[8] << 7) | h[9];
                    if (tam <= 0 || tam > 30 << 20) return null;
                    buf = new byte[tam];
                    while (leido < tam) { int n = fs.Read(buf, leido, tam - leido); if (n <= 0) break; leido += n; }
                }
                int ver = h[3], p = 0;
                if ((h[5] & 0x40) != 0)   // cabecera extendida
                {
                    if (ver >= 4) p = (buf[0] << 21) | (buf[1] << 14) | (buf[2] << 7) | buf[3];
                    else p = 4 + ((buf[0] << 24) | (buf[1] << 16) | (buf[2] << 8) | buf[3]);
                }
                while (p + 10 <= leido)
                {
                    if (buf[p] == 0) break;
                    var id = Encoding.ASCII.GetString(buf, p, 4);
                    int fsz = ver >= 4 ? (buf[p + 4] << 21) | (buf[p + 5] << 14) | (buf[p + 6] << 7) | buf[p + 7]
                                       : (buf[p + 4] << 24) | (buf[p + 5] << 16) | (buf[p + 6] << 8) | buf[p + 7];
                    if (fsz <= 0 || p + 10 + fsz > leido) break;
                    if (id == "APIC")
                    {
                        int q = p + 10; int enc = buf[q]; q++;
                        while (q < leido && buf[q] != 0) q++; q++;   // tipo (image/jpeg)
                        q++;                                         // qué imagen es (portada...)
                        if (enc == 1 || enc == 2) { while (q + 1 < leido && !(buf[q] == 0 && buf[q + 1] == 0)) q += 2; q += 2; }
                        else { while (q < leido && buf[q] != 0) q++; q++; }
                        int len = p + 10 + fsz - q;
                        if (len <= 0) return null;
                        using (var ms = new MemoryStream(buf, q, len))
                        using (var img = Image.FromStream(ms)) return new Bitmap(img, 192, 192);
                    }
                    p += 10 + fsz;
                }
            }
            catch { }
            return null;
        }
        static void CargarPortada(Cancion c)
        {
            if (Portada != null) { Portada.Dispose(); Portada = null; }
            var img = LeerPortada(c.Ruta);
            if (img == null)
            {
                foreach (var n in new[] { "cover.jpg", "folder.jpg", "portada.jpg", "cover.png", "portada.png" })
                {
                    var r = Path.Combine(c.Dir, n);
                    if (File.Exists(r)) { try { using (var t = Image.FromFile(r)) img = new Bitmap(t, 192, 192); } catch { } break; }
                }
            }
            Portada = img;
        }

        // ---------- reproducción ----------
        static WMedia.MediaPlayer Mp() => mp ??= new WMedia.MediaPlayer();
        // ruta -> file:/// (con UriBuilder, para que un "#" en el nombre no se tome como un trozo de la dirección)
        static Uri MusUri(string ruta) => new UriBuilder { Scheme = "file", Host = "", Path = ruta }.Uri;
        static void HacerOrden(int primero)
        {
            int n = Cola.Count;
            var idx = Enumerable.Range(0, n).ToList();
            if (Aj.MusAleatorio)
            {
                idx = idx.OrderBy(_ => App.Rnd.Next()).ToList();
                if (primero >= 0) { idx.Remove(primero); idx.Insert(0, primero); }
                if (Aj.MusFundido < 0) { idx = OrdenAutomix(idx); ordenViejo = false; }   // AUTOMIX + ALEATORIO = aleatorio que encadena ritmos
                Pos = 0;
            }
            else Pos = Math.Max(0, primero);
            Orden = idx;
        }
        // Aleatorio con AUTOMIX: después de cada canción, una al azar entre las 3 que mejor encajan de ritmo (±6 %, contando
        // doble/mitad) con el tempo que lleva la mezcla. Si no encaja ninguna, la siguiente del barajado y el tempo empieza de nuevo.
        // Solo mira las 80 siguientes del barajado.
        static List<int> OrdenAutomix(List<int> idx)
        {
            if (idx.Count < 3) return idx;
            var bpm = new Dictionary<int, double>();
            foreach (var j in idx) { var i = Info(Cola[j]); bpm[j] = i != null && i.Ok && i.Conf >= 2.5 && i.Bpm > 0 ? i.Bpm : double.NaN; }
            var res = new List<int> { idx[0] };
            var resto = idx.Skip(1).ToList();
            double t = bpm[idx[0]];
            if (!double.IsNaN(t) && Actual != null && mp != null && Cola[idx[0]].Ruta == Actual.Ruta) { try { t *= mp.SpeedRatio; } catch { } }
            while (resto.Count > 0)
            {
                int elegido = -1;
                if (!double.IsNaN(t))
                {
                    var cands = new List<(int Q, double D)>();
                    int lim = Math.Min(resto.Count, 80);
                    for (int q = 0; q < lim; q++)
                    {
                        double b = bpm[resto[q]]; if (double.IsNaN(b)) continue;
                        double d = 9.0; foreach (var k in new[] { 0.5, 1.0, 2.0 }) { double dd = Math.Abs(t / (b * k) - 1); if (dd < d) d = dd; }
                        if (d <= 0.06) cands.Add((q, d));
                    }
                    if (cands.Count > 0) { var mej = cands.OrderBy(x => x.D).ToList(); elegido = mej[App.Rnd.Next(Math.Min(3, mej.Count))].Q; }
                }
                if (elegido < 0) { elegido = 0; t = bpm[resto[0]]; }
                res.Add(resto[elegido]); resto.RemoveAt(elegido);
            }
            return res;
        }
        // si han llegado datos nuevos del análisis, se vuelve a ordenar lo que queda por sonar
        static void ReordenarResto()
        {
            if (!ordenViejo || Orden == null || Actual == null || !Aj.MusAleatorio || Aj.MusFundido >= 0) return;
            if (Plan != null || Pos + 2 >= Orden.Count) return;
            ordenViejo = false;
            var hecho = Orden.Take(Pos + 1).ToList();
            var nuevo = OrdenAutomix(new[] { Orden[Pos] }.Concat(Orden.Skip(Pos + 1)).ToList());
            Orden = hecho.Concat(nuevo.Skip(1)).ToList();
        }
        internal static void TocarLista(List<Cancion> l, int empezar)
        {
            if (l == null || l.Count == 0) { MostrarAviso("No hay canciones en esta carpeta."); return; }
            Cola = new List<Cancion>(l); puestas.Clear(); Fallos = 0;
            HacerOrden(empezar);
            TocarPos();
        }
        // fundeMs > 0 = fundido: la que suena pasa a mpSale y va bajando mientras la nueva entra desde volumen 0.
        // pre = reproductor que Automix ya dejó abierto, en su golpe y a su velocidad: el play va lo primero (el momento importa)
        static void TocarPos(int fundeMs = 0, WMedia.MediaPlayer pre = null)
        {
            if (pre != null) pre.Play();
            var c = Cola[Orden[Pos]];
            CortarFundido();
            if (pre == null) SoltarPre();
            Mix = null; Plan = null;
            if (fundeMs > 0 && mp != null)
            {
                VolSale = Vol(Actual);
                mpSale = mp; mp = null;
                FundeT0 = Ahora; FundeMs = Math.Max(500, fundeMs); timer.Interval = 50;
            }
            cambioN++; if (pre != null) { mp = pre; mpPre = null; sonidoDe = Sonido(c.Ruta); }
            else
            {
                var j = Mp();
                try
                {
                    if (mpSale == null) j.Stop();
                    j.Open(MusUri(sonidoDe = Sonido(c.Ruta)));
                    if (j.SpeedRatio != 1.0) j.SpeedRatio = 1.0;   // (Automix pudo dejarla más rápida o más lenta)
                    j.Volume = mpSale != null ? 0.0 : Vol(c); j.Play();
                }
                catch { CortarFundido(); MostrarAviso("No se puede abrir: " + c.Titulo); return; }
                if (mpSale != null) { double ini = Sil("ini", c.Ruta); if (ini > 0.15) { try { j.Position = TimeSpan.FromSeconds(ini - 0.1); } catch { } } }
            }
            try { ReordenarResto(); } catch { }
            PausarYt();
            // datos de esta y de la siguiente, los primeros de la cola
            var px = Proxima(); if (px != null) AnaPedir(px, true); AnaPedir(c, true);
            Actual = c; T0 = Ahora; Dur = 0; UltPos = -1; UltPosT = Ahora;
            sonando = true; CallarSkins();
            CargarPortada(c);
            Estado();
            if (lista != null && !lista.IsDisposed) lista.Invalidate();
            AvisarPanel(string.Format("♪ Ahora suena: {0}{1}", c.Titulo, c.Artista != "" ? " — " + c.Artista : ""));
            timer.Start();
        }
        static void AvisarPanel(string t) { try { var p = App.Panel; if (p != null && !p.IsDisposed && !p.Ocupado) p.Decir(t); } catch { } }

        // ---------- análisis de las canciones: volumen (LUFS), silencios y ritmo (BPM y golpes) ----------
        // ffmpeg decodifica a 11025 Hz mono; se miden silencios (-45 dBFS), la envolvente de ataques (flujo espectral, FFT 512),
        // el tempo por autocorrelación (70-200 BPM) y la rejilla de golpes cerca del principio y del final.
        // Resultado "lufs;ini;fin;dur;bpm;conf;bpmIni;gIni;bpmFin;gFin". Sin ffmpeg no hay datos y todo funciona igual.
        static string CacheRuta => App.Ruta("musica.cache");
        static readonly Dictionary<string, InfoMus> musInfo = new Dictionary<string, InfoMus>(StringComparer.OrdinalIgnoreCase);
        static bool infoCargada;
        static readonly List<Cancion> anaCola = new List<Cancion>();
        static AnaTrabajo anaEnCurso;

        static double Num(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : double.NaN;
        static InfoMus InfoLeer(string ticks, string datos)
        {
            long.TryParse(ticks, out var tk);
            var d = (datos ?? "").Split(';');
            if (d.Length < 10) return new InfoMus { Ticks = tk, Ok = false };
            return new InfoMus { Ticks = tk, Ok = true, Lufs = Num(d[0]), Ini = Num(d[1]), Fin = Num(d[2]), Dur = Num(d[3]), Bpm = Num(d[4]), Conf = Num(d[5]), BpmIni = Num(d[6]), GIni = Num(d[7]), BpmFin = Num(d[8]), GFin = Num(d[9]) };
        }
        static void CargarCache()
        {
            if (infoCargada) return; infoCargada = true;
            if (!File.Exists(CacheRuta)) return;
            string[] lineas; try { lineas = File.ReadAllLines(CacheRuta, Encoding.UTF8); } catch { return; }
            var ult = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in lineas) { var p = l.Split('|'); if (p.Length < 3) continue; musInfo[p[0]] = InfoLeer(p[1], p[2]); ult[p[0]] = l; }
            // si se ha llenado de líneas repetidas (archivos que cambiaron), se reescribe con la última de cada uno
            if (lineas.Length > ult.Count * 2 + 50) { try { File.WriteAllLines(CacheRuta, ult.Values, new UTF8Encoding(false)); } catch { } }
        }
        // datos de una canción (solo si son de esta versión del archivo)
        internal static InfoMus Info(Cancion c)
        {
            if (c == null) return null;
            if (!musInfo.TryGetValue(c.Ruta, out var i)) return null;
            if (c.Ticks != 0 && i.Ticks != c.Ticks) return null;
            return i;
        }
        // segundos de silencio al principio ('ini', con tope de 5 s) o al final ('fin')
        static double Sil(string tipo, string ruta)
        {
            if (!musInfo.TryGetValue(ruta, out var i) || !i.Ok) return 0.0;
            double x = tipo == "ini" ? Math.Min(5.0, i.Ini) : i.Fin;
            return double.IsNaN(x) ? 0.0 : x;
        }
        // igualar volumen (como Spotify): todas a -14 LUFS. Solo se baja: MediaPlayer no pasa de 1.0
        static double Gan(Cancion c)
        {
            if (!Aj.MusIgualar) return 1.0;
            var i = Info(c); if (i == null || !i.Ok || double.IsNaN(i.Lufs)) return 1.0;
            return Math.Pow(10, Math.Min(0.0, -14.0 - i.Lufs) / 20);
        }
        static double Vol(Cancion c) => Math.Max(0, Math.Min(100, Aj.MusVolumen)) / 100.0 * Gan(c);
        static void AnaPedir(Cancion c, bool urgente = false)
        {
            if (c == null) return;
            CargarCache();
            if (Info(c) != null) return;
            if (anaEnCurso != null && anaEnCurso.C.Ruta == c.Ruta) return;
            for (int i = anaCola.Count - 1; i >= 0; i--) if (anaCola[i].Ruta == c.Ruta) { if (!urgente) return; anaCola.RemoveAt(i); }
            if (urgente) anaCola.Insert(0, c); else anaCola.Add(c);
            anaTimer.Start();
        }
        static void AnaGuardar(Cancion c, string datos)
        {
            musInfo[c.Ruta] = InfoLeer(c.Ticks.ToString(CultureInfo.InvariantCulture), datos); ordenViejo = true;
            try { File.AppendAllText(CacheRuta, $"{c.Ruta}|{c.Ticks}|{datos}\r\n", new UTF8Encoding(false)); } catch { }
        }
        internal static int AnaPendientes => anaCola.Count + (anaEnCurso != null ? 1 : 0);
        static void AnaTick()
        {
            var e = anaEnCurso;
            if (e != null)
            {
                if (e.T.IsCompleted)
                {
                    string datos = ""; try { datos = e.T.Result ?? ""; } catch { }
                    AnaGuardar(e.C, datos); anaEnCurso = null;
                }
                else if (Ahora - e.Desde > 60000)
                {
                    try { e.P?.Kill(); } catch { }
                    AnaGuardar(e.C, ""); anaEnCurso = null;
                }
                else return;
            }
            while (anaCola.Count > 0 && Info(anaCola[0]) != null) anaCola.RemoveAt(0);
            if (anaCola.Count == 0) { anaTimer.Stop(); AnaRepintar(); try { ReordenarResto(); } catch { } return; }
            var ff = Motor.Ff;
            if (ff == "") { anaCola.Clear(); anaTimer.Stop(); AnaRepintar(); return; }
            var c = anaCola[0]; anaCola.RemoveAt(0);
            var tr = new AnaTrabajo { C = c, Desde = Ahora };
            tr.T = Task.Run(() =>
            {
                try { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; } catch { }
                try { return Analizador.Analizar(ff, c.Ruta, p => tr.P = p); } catch { return ""; }
            });
            anaEnCurso = tr;
            AnaRepintar();
        }
        static void AnaRepintar() { if (Vivo && v.Visible) v.Invalidate(); }
        static void AnaParar()
        {
            anaTimer.Stop(); anaCola.Clear();
            var e = anaEnCurso; anaEnCurso = null;
            if (e != null) { try { if (e.P != null && !e.P.HasExited) e.P.Kill(); } catch { } }
        }

        // ---------- Automix: mezcla al ritmo, como un DJ ----------
        // Si las dos canciones tienen pulso claro (conf >= 2.5) y tempos parecidos (±6 %, contando el doble/la mitad), la que
        // entra se prepara en pausa en su primer golpe y a la velocidad que iguala su tempo con la que sale, y se le da al play
        // justo para que su golpe caiga en un golpe de la que sale. Mezcla de 16 golpes (8 si es lenta). A los 0.7 s se mide
        // el desfase y se corrige con UN salto. NO se cambia la velocidad en marcha. Si no se puede, fundido de 8 s.
        static void SoltarPre()
        {
            lanzaTimer.Stop();
            if (mpPre != null) { try { mpPre.Stop(); mpPre.Close(); } catch { } mpPre = null; }
        }
        static PlanMus HacerPlan(Cancion px, double finReal)
        {
            var pl = new PlanMus { Sig = px != null ? px.Ruta : "", Modo = "fundido" };
            if (px == null) return pl;
            var a = Info(Actual); var b = Info(px);
            if (a == null || b == null || !a.Ok || !b.Ok) return pl;
            if (a.Conf < 2.5 || b.Conf < 2.5 || double.IsNaN(a.GFin) || double.IsNaN(b.GIni) || !(a.BpmFin > 0) || !(b.BpmIni > 0)) return pl;
            double r1 = 1.0; try { r1 = mp.SpeedRatio; } catch { }
            double tOut = a.BpmFin * r1;
            double k = 1.0, ratio = 9.0;
            foreach (var kk in new[] { 0.5, 1.0, 2.0 }) { double rq = tOut / (b.BpmIni * kk); if (Math.Abs(rq - 1) < Math.Abs(ratio - 1)) { ratio = rq; k = kk; } }
            if (Math.Abs(ratio - 1) > 0.06) return pl;
            double pOut = 60.0 / a.BpmFin, pIn = 60.0 / (b.BpmIni * k);
            double fin = Math.Min(finReal, a.Dur - a.Fin);
            int golpes = 16; if (golpes * pOut / r1 > 14) golpes = 8;
            double s = a.GFin + Math.Floor((fin - golpes * pOut - a.GFin) / pOut) * pOut;
            if (s < 10) return pl;
            pl.Modo = "ritmo"; pl.S = s; pl.X = b.GIni; pl.Rate = ratio; pl.Pout = pOut; pl.Pin = pIn; pl.GOut = a.GFin; pl.GIn = b.GIni;
            pl.Ms = (int)(golpes * pOut / r1 * 1000); pl.Golpes = golpes; pl.Bpm = tOut; pl.Hecho = false; pl.Situada = false;
            return pl;
        }
        // devuelve true si ya se encarga él (y Tick no tiene que hacer nada más en este tick)
        static bool Automix(WMedia.MediaPlayer j, double pos, double finReal)
        {
            if (pos < finReal - 40) return false;
            var px = Proxima();
            var sig = px != null ? px.Ruta : "";
            if (Plan == null || Plan.Sig != sig) { SoltarPre(); Plan = HacerPlan(px, finReal); }
            var pl = Plan;
            if (pl.Modo == "ritmo" && !pl.Hecho && pos > pl.S + 0.3) { SoltarPre(); pl.Modo = "fundido"; }   // ya pasó el momento (saltaron al final)
            if (pl.Modo != "ritmo")
            {
                int fs = 8;
                if (finReal > fs * 2 + 5 && pos >= finReal - fs) { Siguiente(true, (int)(Math.Max(0.5, finReal - pos) * 1000)); return true; }
                return false;
            }
            if (pl.Hecho) return false;
            if (lanzaTimer.Enabled) return true;
            double r1 = 1.0; try { r1 = j.SpeedRatio; } catch { }
            if (pos >= pl.S - 6) timer.Interval = 50;
            if (mpPre == null && pos >= pl.S - 6)
            {
                try
                {
                    var pre = new WMedia.MediaPlayer(); pre.Open(MusUri(Sonido(px.Ruta))); pre.Volume = 0.0;
                    if (Math.Abs(pl.Rate - 1) > 0.0005) pre.SpeedRatio = pl.Rate;
                    pre.Pause(); mpPre = pre;
                }
                catch { pl.Modo = "fundido"; return false; }
            }
            if (mpPre != null && !pl.Situada && pos >= pl.S - 2) { try { mpPre.Position = TimeSpan.FromSeconds(pl.X); } catch { } pl.Situada = true; }
            if (mpPre != null && pl.Situada)
            {
                double lat = Math.Abs(pl.Rate - 1) > 0.0005 ? latRate : lat1;
                double falta = (pl.S - pos) / r1 - lat;   // segundos de reloj hasta darle al play
                if (falta <= 0.075)
                {
                    if (falta > 0.012) { lanzaTimer.Interval = Math.Max(1, (int)(falta * 1000)); lanzaTimer.Start(); } else LanzarMezcla();
                    return true;
                }
            }
            return false;
        }
        static void LanzarMezcla()
        {
            lanzaTimer.Stop();
            var pl = Plan; var pre = mpPre;
            if (pl == null || pre == null || !sonando || pl.Hecho) return;
            var px = Proxima();
            if (px == null || px.Ruta != pl.Sig) { SoltarPre(); pl.Modo = "fundido"; return; }
            pl.Hecho = true;
            Siguiente(true, pl.Ms, pre);
            Mix = new MixMus { Plan = pl, T = Ahora };
        }
        // a los 0.7 s de empezar la mezcla: cuánto se han desviado los golpes, y un salto para corregirlo
        static void MixFase(WMedia.MediaPlayer j, int ahora)
        {
            var x = Mix; if (x.Fin || ahora - x.T < 700) return;
            var pl = x.Plan; var sa = mpSale; if (sa == null) { x.Fin = true; return; }
            double pOut, pIn, rr;
            try { pOut = sa.Position.TotalSeconds; pIn = j.Position.TotalSeconds; rr = j.SpeedRatio; } catch { x.Fin = true; return; }
            double d = (pIn - pl.GIn) / pl.Pin - (pOut - pl.GOut) / pl.Pout;
            double err = (d - Math.Round(d)) * pl.Pin;   // segundos de la canción nueva (+ = va adelantada)
            x.Errores.Add((int)Math.Round(err * 1000));
            if (x.Corr == 0)
            {
                // aprende cuánto tarda de verdad en arrancar (adelantada = se le dio al play demasiado pronto)
                if (Math.Abs(rr - 1) > 0.0005) latRate = Math.Max(0.0, Math.Min(0.3, latRate - err / rr * 0.5));
                else lat1 = Math.Max(0.0, Math.Min(0.3, lat1 - err * 0.5));
            }
            if (Math.Abs(err) > 0.012 && x.Corr < 2) { try { j.Position = TimeSpan.FromSeconds(pIn - err + 0.03 * rr); } catch { } x.Corr++; x.T = ahora; }
            else x.Fin = true;
        }
        // la que va después de la actual; null si no se sabe
        static Cancion Proxima()
        {
            if (Cola == null || Orden == null) return null;
            if (Pos + 1 < Orden.Count) return Cola[Orden[Pos + 1]];
            if (Aj.MusRepetir == "todas" && !Aj.MusAleatorio) return Cola[Orden[0]];
            return null;
        }
        // acaba el fundido de golpe: fuera la que salía y la nueva a su volumen
        static void CortarFundido()
        {
            if (mpSale != null) { try { mpSale.Stop(); mpSale.Close(); } catch { } mpSale = null; }
            if (mp != null) { try { mp.Volume = Vol(Actual); } catch { } }
            if (Mix != null) Mix.Fin = true;
            timer.Interval = 250;
        }
        internal static void Fundido()
        {
            switch (Aj.MusFundido) { case 0: Aj.MusFundido = 3; break; case 3: Aj.MusFundido = 6; break; case 6: Aj.MusFundido = 9; break; case 9: Aj.MusFundido = 12; break; case 12: Aj.MusFundido = -1; break; default: Aj.MusFundido = 0; break; }   // -1 = AUTOMIX
            GuardarAj();
            // al entrar en AUTOMIX (o salir) con ALEATORIO, se vuelve a barajar: la que suena sigue sonando
            if (Aj.MusAleatorio && Cola != null && Actual != null && (Aj.MusFundido == -1 || Aj.MusFundido == 0)) HacerOrden(Orden[Pos]);
            Estado();
        }
        internal static void Igualar() { Aj.MusIgualar = !Aj.MusIgualar; GuardarAj(); Estado(); }
        internal static void PlayPausa()
        {
            if (Actual == null || mp == null)
            {
                // nada cargado: la canción elegida en la lista, o la carpeta entera desde el principio
                int i = lista != null && !lista.IsDisposed && lista.SelectedIndex >= 0 ? (int)lista.SelectedItem : -1;
                TocarLista(Vista, i); return;
            }
            if (sonando) { CortarFundido(); mp.Pause(); sonando = false; DevolverSkin(); }
            else { mp.Play(); sonando = true; T0 = Ahora; UltPosT = Ahora; CallarSkins(); timer.Start(); PausarYt(); }
            Estado();
        }
        internal static void Parar()
        {
            CortarFundido();
            if (mp != null) { try { mp.Stop(); } catch { } }
            sonando = false; DevolverSkin(); Estado();
        }
        internal static void Siguiente(bool auto, int fundeMs = 0, WMedia.MediaPlayer pre = null)
        {
            if (Cola == null) return;
            Pos++;
            if (Pos >= Orden.Count)
            {
                if (auto && Aj.MusRepetir == "no") { Pos = Orden.Count - 1; Parar(); if (mp != null) mp.Position = TimeSpan.Zero; return; }
                // vuelta a empezar (barajando otra vez si va en aleatorio)
                if (Aj.MusAleatorio) HacerOrden(-1); else Pos = 0;
            }
            TocarPos(fundeMs, pre);
        }
        internal static void Anterior()
        {
            if (Cola == null) return;
            if (mp != null && mp.Position.TotalSeconds > 3) { CortarFundido(); SoltarPre(); Plan = null; mp.Position = TimeSpan.Zero; return; }
            Pos--;
            if (Pos < 0) Pos = Aj.MusRepetir == "todas" ? Orden.Count - 1 : 0;
            TocarPos();
        }
        static void FinCancion()
        {
            if (Aj.MusRepetir == "una") { mp.Position = TimeSpan.Zero; mp.Play(); UltPos = -1.0; return; }
            Siguiente(true);
        }
        internal static void Aleatorio()
        {
            Aj.MusAleatorio = !Aj.MusAleatorio; GuardarAj();
            // la que suena sigue sonando; el resto se baraja (o vuelve a su orden)
            if (Cola != null && Actual != null) HacerOrden(Orden[Pos]);
            Estado();
        }
        internal static void Repetir()
        {
            Aj.MusRepetir = Aj.MusRepetir == "todas" ? "una" : Aj.MusRepetir == "una" ? "no" : "todas";
            GuardarAj(); Estado();
        }
        static void MostrarAviso(string texto)
        {
            Aviso = texto; AvisoHasta = Ahora + 4000;
            if (Vivo) v.Invalidate();
            timer.Start();
        }
        // salto a un segundo de la canción (lo que hace un clic en la barra)
        internal static void Saltar(double seg)
        {
            if (Actual != null && Dur > 0 && mp != null) { mp.Position = TimeSpan.FromSeconds(Math.Max(0, Math.Min(Dur, seg))); barra?.Invalidate(); }
        }
        internal static double Posicion { get { try { return mp != null ? mp.Position.TotalSeconds : 0; } catch { return 0; } } }
        internal static bool Fundiendo => mpSale != null;

        static void Tick()
        {
            var j = mp;
            if (j == null || Actual == null) { if (Ahora > AvisoHasta) { timer.Stop(); if (Aviso != "") { Aviso = ""; if (Vivo) v.Invalidate(); } } return; }   // sin nada sonando, el aviso también se va
            int ahora = Ahora;
            if (mpSale != null)
            {
                // MediaPlayer.Volume es amplitud lineal: la que sale baja en línea recta en dB (-28 dB al final);
                // la que entra sube algo más deprisa que un seno para que el total no baje más de ~3 dB a mitad del cruce.
                double p = (ahora - FundeT0) / (double)FundeMs;
                if (p >= 1) CortarFundido();
                else
                {
                    try { mpSale.Volume = VolSale * Math.Pow(10, -28 * p / 20); j.Volume = Vol(Actual) * Math.Pow(Math.Sin(p * Math.PI / 2), 0.7); } catch { }
                    if (Mix != null && !Mix.Fin) MixFase(j, ahora);
                }
            }
            else if (sonando)
            {
                // volumen igualado: si cambia (llegan los datos, o se toca IGUALAR) va hacia él poco a poco
                double obj = Vol(Actual), cur = j.Volume;
                if (Math.Abs(obj - cur) > 0.003) j.Volume = Math.Abs(obj - cur) < 0.01 ? obj : cur + (obj - cur) * 0.3;
            }
            if (sonando)
            {
                var dur = j.NaturalDuration;
                if (dur.HasTimeSpan)
                {
                    Dur = dur.TimeSpan.TotalSeconds; Fallos = 0;
                    double pos = j.Position.TotalSeconds;
                    if (pos != UltPos) { UltPos = pos; UltPosT = ahora; }
                    // fundido: a falta de MusFundido segundos de MÚSICA (sin el silencio del final) empieza la siguiente
                    int fs = Aj.MusFundido;
                    double finReal = Dur - Sil("fin", Actual.Ruta);
                    if (fs != 0 && mpSale == null && Aj.MusRepetir != "una" && pos < Dur - 0.5)
                    {
                        bool ultima = Pos + 1 >= Orden.Count && Aj.MusRepetir == "no";
                        if (!ultima)
                        {
                            if (fs < 0) { if (Automix(j, pos, finReal)) return; }
                            else if (finReal > fs * 2 + 5 && pos >= finReal - fs) { Siguiente(true, (int)(Math.Max(0.5, finReal - pos) * 1000)); return; }
                        }
                    }
                    // se acaba: llega al final, o se queda quieta casi al final
                    if (Dur > 0 && (pos >= Dur - 0.3 || (pos >= Dur - 2 && ahora - UltPosT > 1200))) { FinCancion(); return; }
                }
                else if (ahora - T0 > 8000)
                {
                    // 8 s sin poder abrirla: a la siguiente (si fallan todas, se para)
                    Fallos++;
                    MostrarAviso("No se puede reproducir: " + Actual.Titulo);
                    if (Fallos >= Cola.Count) { Parar(); return; }
                    Siguiente(true); return;
                }
            }
            bool vivo = Vivo && v.Visible;
            if (vivo && barra != null) barra.Invalidate();
            if (Aviso != "" && ahora > AvisoHasta) { Aviso = ""; if (vivo) v.Invalidate(); }
        }

        // ---------- la música de las skins se calla mientras suena el reproductor ----------
        // (en c00lgui eran los *-Musica-Off / *-Musica-On de cada skin; aquí, MusicaOff()/MusicaOn() del Estilo si los tiene)
        static void LlamarEstilo(string metodo)
        {
            try
            {
                var es = App.Panel?.Es; if (es == null) return;
                var mi = es.GetType().GetMethod(metodo, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
                mi?.Invoke(es, null);
            }
            catch (Exception ex) { App.Log("Musica." + metodo, ex); }
        }
        static void CallarSkins() => LlamarEstilo("MusicaOff");
        static void DevolverSkin()
        {
            if (!App.Sonido || sonando || ytSuena || App.Panel == null || App.Panel.Transicion) return;
            LlamarEstilo("MusicaOn");
        }

        // ---------- la ventana ----------
        static void Estado()
        {
            if (!Vivo) return;
            btnPlay.Text = sonando ? "❚❚" : "▶";
            HBoton.Marcar(btnAle, Aj.MusAleatorio);
            btnRep.Text = Aj.MusRepetir == "una" ? "REPETIR: UNA" : Aj.MusRepetir == "no" ? "REPETIR: NO" : "REPETIR: TODAS";
            HBoton.Marcar(btnRep, Aj.MusRepetir != "no");
            int fs = Aj.MusFundido;
            btnFun.Text = fs < 0 ? "AUTOMIX" : fs > 0 ? $"FUNDIDO: {fs} s" : "FUNDIDO: NO";
            HBoton.Marcar(btnFun, fs != 0);
            btnIgu.Text = Aj.MusIgualar ? "VOL. IGUAL: SÍ" : "VOL. IGUAL: NO";
            HBoton.Marcar(btnIgu, Aj.MusIgualar);
            HBoton.Marcar(bMi, !modoYt); HBoton.Marcar(bYt, modoYt);
            v.Invalidate(); barra?.Invalidate(); volBox?.Invalidate(); vis?.Invalidate();
            if (sonando && !modoYt) visTimer.Start();
        }
        static void CambiarCarpeta()
        {
            using (var fb = new FolderBrowserDialog { Description = "Carpeta de tu música (sus subcarpetas serán tus listas)", SelectedPath = CarpetaMusica() })
            {
                if (fb.ShowDialog(v) == DialogResult.OK) { Aj.MusCarpeta = fb.SelectedPath; Aj.MusUltCarpeta = ""; GuardarAj(); Sel = ""; Escanear(); }
            }
        }
        // el descargador guarda directamente en la carpeta elegida, en MP3
        static void BajarAqui()
        {
            Aj.DscCarpeta = DirSel; Aj.DscModo = "audio"; GuardarAj();
            Descargador.Mostrar();
            try
            {
                Descargador.Refrescar();
                Descargador.Log($"las descargas irán a tu música: {DirSel} (en MP3). Las de Spotify, en una subcarpeta con el nombre de la lista.");
            }
            catch (Exception ex) { App.Log("Musica.BajarAqui", ex); }
        }
        static void VolumenRaton(int x)
        {
            int val = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, x / (double)volBox.ClientSize.Width)) * 100);
            Aj.MusVolumen = val;
            if (mp != null && mpSale == null) mp.Volume = Vol(Actual);
            volBox.Invalidate();
        }
        static void TocarElegida()
        {
            int i = lista.SelectedIndex;
            if (i >= 0 && (int)lista.Items[i] >= 0) TocarLista(Vista, (int)lista.Items[i]);
        }

        public static void Mostrar()
        {
            if (Vivo) { v.Show(); VentanaHerr.AlaVista(v); v.Activate(); if (modoYt && YtV == null) Modo(true); Ahorro.Ya(); Escanear(); Estado(); return; }
            var f = new Form
            {
                Text = "c00lgui music play3r", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), KeyPreview = true, ClientSize = new Size(MusW, MusH)
            };
            if (App.Panel != null && !App.Panel.IsDisposed) f.Owner = App.Panel;
            f.TopMost = Aj.Encima;
            G.DobleBuffer(f);

            var cerrar = HBoton.Nuevo("X", MusW - 40, 10, 28, 28, () => v.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            // pestañas: tu música / YouTube Music
            bMi = HBoton.Nuevo("♪ MI MÚSICA", 330, 10, 140, 28, () => Modo(false), 8);
            bYt = HBoton.Nuevo("▶ YOUTUBE MUSIC", 476, 10, 136, 28, () => Modo(true), 8);
            var bSue = HBoton.Nuevo("AHORA SUENA", 640, 10, 110, 28, Suena.Mostrar, 8);   // el disco que sale al cambiar de canción
            // biblioteca
            rutaLbl = new Label
            {
                AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.F, ForeColor = G.C(200, 200, 200),
                BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Consolas", 9), Location = new Point(110, 56), Size = new Size(360, 28), UseMnemonic = false
            };
            var bCam = HBoton.Nuevo("CAMBIAR", 478, 56, 86, 28, CambiarCarpeta);
            var bAbr = HBoton.Nuevo("ABRIR", 570, 56, 76, 28, () =>
            {
                var c = !string.IsNullOrEmpty(Sel) && !DeMentira(Sel) ? Sel : CarpetaMusica();
                Process.Start(new ProcessStartInfo("explorer.exe", Util.Arg(c)) { UseShellExecute = true });
            });
            var bAct = HBoton.Nuevo("ACTUALIZAR", 652, 56, 100, 28, Escanear, 8);

            // carpetas (izquierda)
            var mc = new System.Windows.Forms.Panel { BackColor = Tema.TC(120), Location = new Point(16, 124), Size = new Size(212, 300) };
            carps = new ListBox
            {
                DrawMode = DrawMode.OwnerDrawFixed, BorderStyle = BorderStyle.None, IntegralHeight = false, BackColor = Tema.TC(8), TabStop = false,
                Location = new Point(1, 1), Size = new Size(210, 298)
            };
            carps.DrawItem += (s, e) => { try { PintarCarpeta(e); } catch (Exception ex) { App.Log("Musica.PintarCarpeta", ex); } };
            carps.SelectedIndexChanged += (s, e) =>
            {
                int i = carps.SelectedIndex; if (i < 0) return;
                var c = Carpetas[(int)carps.Items[i]];
                Sel = c.Ruta;
                if (!DeMentira(Sel)) Aj.MusUltCarpeta = c.Ruta.Length >= Raiz.Length ? c.Ruta.Substring(Raiz.Length).TrimStart('\\') : ""; GuardarAj();
                carps.Invalidate(); Filtrar();
            };
            mc.Controls.Add(carps);
            var bBaj = HBoton.Nuevo("BAJAR MÚSICA AQUÍ", 16, 430, 212, 28, BajarAqui, 8);

            // buscar + canciones (derecha)
            var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(300, 92), Size = new Size(584, 26) };
            var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(582, 24) };
            buscar = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 9), Location = new Point(6, 5), Size = new Size(570, 16) };
            buscar.TextChanged += (s, e) => Filtrar();
            Pista(buscar, "Busca por título, artista o carpeta…");
            db.Controls.Add(buscar); mb.Controls.Add(db);
            var ml = new System.Windows.Forms.Panel { BackColor = Tema.TC(120), Location = new Point(240, 124), Size = new Size(644, 334) };
            lista = new ListBox
            {
                DrawMode = DrawMode.OwnerDrawFixed, BorderStyle = BorderStyle.None, IntegralHeight = false, BackColor = Tema.TC(8), TabStop = false,
                Location = new Point(1, 1), Size = new Size(642, 332)
            };
            lista.DrawItem += (s, e) => { try { PintarCancion(e); } catch (Exception ex) { App.Log("Musica.PintarCancion", ex); } };
            lista.DoubleClick += (s, e) => TocarElegida();
            lista.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TocarElegida(); } };
            ml.Controls.Add(lista);

            // reproductor (abajo): portada, qué suena, barras que se mueven, la barra de tiempo y los botones
            vis = new PictureBox { BackColor = Color.Transparent, Location = new Point(MusW - 196, 478), Size = new Size(180, 44) };
            vis.Paint += (s, e) => { try { PintarVis(e.Graphics); } catch (Exception ex) { App.Log("Musica.PintarVis", ex); } };
            barra = new PictureBox { BackColor = Tema.F, Cursor = Cursors.Hand, Location = new Point(136, 528), Size = new Size(MusW - 152, 26) };
            barra.Paint += (s, e) => { try { PintarBarra(e.Graphics); } catch (Exception ex) { App.Log("Musica.PintarBarra", ex); } };
            barra.MouseDown += (s, e) => { if (Actual != null && Dur > 0) Saltar(Dur * Math.Max(0.0, Math.Min(1.0, e.X / (double)barra.ClientSize.Width))); };
            btnAle = HBoton.Nuevo("ALEATORIO", 136, 560, 96, 28, Aleatorio, 8);
            var bAnt = HBoton.Nuevo("⏮", 238, 560, 44, 28, Anterior, 11); bAnt.Font = G.Fnt("Segoe UI Symbol", 11);
            btnPlay = HBoton.Nuevo("▶", 288, 560, 64, 28, PlayPausa, 12); btnPlay.Font = G.Fnt("Segoe UI Symbol", 12, FontStyle.Bold);
            var bSig = HBoton.Nuevo("⏭", 358, 560, 44, 28, () => Siguiente(false), 11); bSig.Font = G.Fnt("Segoe UI Symbol", 11);
            btnRep = HBoton.Nuevo("REPETIR: TODAS", 408, 560, 120, 28, Repetir, 8);
            btnFun = HBoton.Nuevo("FUNDIDO: 6 s", 534, 560, 112, 28, Fundido, 8);
            btnIgu = HBoton.Nuevo("VOL. IGUAL: SÍ", 652, 560, 120, 28, Igualar, 8);
            volBox = new PictureBox { BackColor = Tema.F, Cursor = Cursors.Hand, Location = new Point(812, 566), Size = new Size(72, 16) };
            volBox.Paint += (s, e) => { try { PintarVolumen(e.Graphics); } catch (Exception ex) { App.Log("Musica.PintarVolumen", ex); } };
            volBox.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) VolumenRaton(e.X); };
            volBox.MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) VolumenRaton(e.X); };
            volBox.MouseUp += (s, e) => GuardarAj();

            soloMi = new List<Control> { rutaLbl, bCam, bAbr, bAct, mc, bBaj, mb, ml, vis, barra, btnAle, bAnt, btnPlay, bSig, btnRep, btnFun, btnIgu, volBox };
            var ex = Extras(); soloMi.AddRange(ex);
            f.Controls.AddRange(new Control[] { cerrar, bMi, bYt, bSue });
            f.Controls.AddRange(soloMi.ToArray());
            f.Controls.AddRange(CrearYt());
            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("Musica.PintarVentana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { v.Left += e.X - arrastre.Value.X; v.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            // Espacio = play/pausa (salvo escribiendo en BUSCAR o en YouTube Music); Escape = esconder
            f.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) v.Hide();
                else if (e.KeyCode == Keys.Space && !modoYt && !buscar.Focused) { e.SuppressKeyPress = true; PlayPausa(); }
            };
            // cerrar = esconder: la música sigue sonando (salvo al cerrar el panel: CerrarTodo)
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; v.Hide(); } };

            G.Escalar(f);
            carps.ItemHeight = (int)(22 * App.K); lista.ItemHeight = (int)(22 * App.K);
            fnt = G.Fnt("Consolas", 8.5); fntB = G.Fnt("Arial", 9, FontStyle.Bold);
            // al lado del panel (a la derecha si cabe; si no, a la izquierda)
            var pan = App.Panel != null && !App.Panel.IsDisposed ? App.Panel : null;
            var wa = pan != null ? Screen.FromControl(pan).WorkingArea : Screen.PrimaryScreen.WorkingArea;
            if (pan != null)
            {
                int x = pan.Right + f.Width + 8 <= wa.Right ? pan.Right + 8 : Math.Max(wa.Left, pan.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(pan.Top, wa.Bottom - f.Height)));
            }
            else f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2);
            v = f;
            Herramientas.Registrar(f);
            f.Disposed += (s, e) => { if (v == f) { v = null; CerrarYt(); } };
            Escanear();
            // que se vea elegida la carpeta de la última vez
            for (int i = 0; i < Carpetas.Count; i++) if (Carpetas[i].Ruta == Sel) { carps.SelectedIndex = i; break; }
            Modo(modoYt);
            f.Show();
        }

        public static void CerrarTodo()
        {
            timer.Stop(); visTimer.Stop();
            if (mpSale != null) { try { mpSale.Stop(); mpSale.Close(); } catch { } mpSale = null; }
            if (mp != null) { try { mp.Stop(); mp.Close(); } catch { } mp = null; }
            SoltarPre(); AnaParar();
            sonando = false;
            CerrarYt(); PararBajadas();
            if (Vivo) { saliendo = true; try { v.Close(); v.Dispose(); } catch { } }
            v = null; saliendo = false;
        }

        // ---------- dibujo ----------
        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var rojo = Tema.TC(255);
            Tema.Marco(g, MusW, MusH);
            using (var pen = new Pen(rojo, 2)) g.DrawRectangle(pen, 1, 1, MusW - 2, MusH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, MusW - 12, 46); if (!modoYt) g.DrawLine(pen, 12, 468, MusW - 12, 468); }
            var nombre = "Música"; var (ft, ty) = Tema.FuenteNombre(g, nombre, 190);
            using (var sombra = new SolidBrush(Tema.TC(90)))
            using (var br = new SolidBrush(rojo))
            using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140)))
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold))
            using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var fT = G.FntP("Arial Black", 13))
            using (var fA = G.FntP("Consolas", 9))
            using (var gris = new SolidBrush(G.C(150, 150, 150)))
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2); g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), new RectangleF(14 + wt, 23, Math.Max(10, 322 - 14 - wt), 16), fmt);
                if (modoYt) { PintarYt(g, br, gris, fA, fe, fmt); return; }
                g.DrawString("BIBLIOTECA", fe, br, 14, 63); g.DrawString("CARPETAS", fe, br, 14, 100); g.DrawString("BUSCAR", fe, br, 240, 98);
                int pend = AnaPendientes;
                if (pend > 0) g.DrawString("analizando: " + pend, fs, os, 96, 102);
                // portada
                var rc = new Rectangle(16, 478, 108, 108);
                if (Portada != null) g.DrawImage(Portada, rc);
                else
                {
                    using (var osc = new SolidBrush(Tema.TC(40))) g.FillRectangle(osc, rc);
                    using (var fn = G.FntP("Segoe UI Symbol", 34))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString("♪", fn, os, new RectangleF(rc.X, rc.Y, rc.Width, rc.Height), sf);
                }
                using (var pen = new Pen(rojo, 2)) g.DrawRectangle(pen, rc);
                // qué suena
                const int tx = 136, tw = MusW - 136 - 206;
                if (Aviso != "" && Ahora < AvisoHasta)
                    g.DrawString(Aviso, fA, br, new RectangleF(tx, 484, tw, 18), fmt);
                else if (Actual != null)
                {
                    g.DrawString(Bonito(Actual.Titulo), fT, Brushes.White, new RectangleF(tx, 476, tw, 26), fmt);
                    var sub = new List<string>();
                    if (Actual.Artista != "") sub.Add(Actual.Artista);
                    if (Actual.Rel != "") sub.Add("carpeta: " + Actual.Rel);
                    var inf = Info(Actual);
                    if (inf != null && inf.Ok && inf.Conf >= 2.5)
                    {
                        double rr = 1.0; try { if (mp != null) rr = mp.SpeedRatio; } catch { }
                        var tb = string.Format("{0:0} BPM", inf.Bpm * rr);
                        if (Math.Abs(rr - 1) > 0.0005) tb += string.Format(" ({0:+0.0;-0.0}%)", (rr - 1) * 100);
                        sub.Add(tb);
                    }
                    var pos = Cola != null ? $"  ·  {Pos + 1}/{Orden.Count}" : "";
                    g.DrawString(string.Join("   ·   ", sub) + pos, fA, gris, new RectangleF(tx, 504, tw - 36, 16), fmt);
                }
                else
                {
                    g.DrawString("nada sonando", fT, gris, tx, 476);
                    g.DrawString("doble clic en una canción, o ▶ para tocar la carpeta entera", fA, gris, new RectangleF(tx, 504, tw, 16), fmt);
                }
                g.DrawString("VOL", fe, br, 780, 565);
            }
        }
        static void PintarBarra(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            int w = (int)Math.Round(barra.ClientSize.Width / App.K);
            double pos = 0.0, dur = 0.0;
            if (Actual != null && mp != null) { try { pos = mp.Position.TotalSeconds; } catch { } dur = Dur; }
            double pct = dur > 0 ? Math.Max(0.0, Math.Min(1.0, pos / dur)) : 0.0;
            g.FillRectangle(Brushes.Black, 0, 2, w, 8);
            if (pct > 0)
            {
                using (var deg = new LinearGradientBrush(new RectangleF(0, 2, (float)Math.Max(1.0, w * pct), 8), Tema.TC(110), Tema.TCL(20), LinearGradientMode.Horizontal))
                    g.FillRectangle(deg, 0f, 2f, (float)(w * pct), 8f);
                g.FillRectangle(Brushes.White, (float)Math.Min(w - 3, w * pct - 1), 0f, 3f, 12f);
            }
            using (var pen = new Pen(Tema.TC(255), 1)) g.DrawRectangle(pen, 0, 2, w - 1, 8);
            using (var fp = G.FntP("Consolas", 8))
            using (var gris = new SolidBrush(G.C(170, 170, 170)))
            {
                g.DrawString(Util.Reloj(pos), fp, gris, 0, 12);
                var tt = dur > 0 ? Util.Reloj(dur) : "--:--";
                g.DrawString(tt, fp, gris, w - g.MeasureString(tt, fp).Width, 12);
            }
        }
        static void PintarVolumen(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            int w = (int)Math.Round(volBox.ClientSize.Width / App.K); double val = Math.Max(0, Math.Min(100, Aj.MusVolumen)) / 100.0;
            g.FillRectangle(Brushes.Black, 0, 4, w, 8);
            using (var br = new SolidBrush(Tema.TC(220))) g.FillRectangle(br, 0f, 4f, (float)(w * val), 8f);
            using (var pen = new Pen(Tema.TC(255), 1)) g.DrawRectangle(pen, 0, 4, w - 1, 8);
            g.FillRectangle(Brushes.White, (float)Math.Min(w - 3, Math.Max(0, w * val - 1)), 1f, 3f, 14f);
        }
        const TextFormatFlags FL = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        static void PintarCarpeta(DrawItemEventArgs e)
        {
            if (e.Index < 0 || Carpetas == null) return;
            int i = (int)carps.Items[e.Index]; if (i >= Carpetas.Count) return;
            var c = Carpetas[i]; var g = e.Graphics; var r = e.Bounds; float K = App.K;
            bool sel = c.Ruta == Sel;
            using (var fondo = new SolidBrush(sel ? Tema.TC(255) : Tema.TC(8))) g.FillRectangle(fondo, r);
            var fr = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var col = sel ? Tema.Txt : Color.White;
            int wN = (int)(34 * K);
            var rN = new Rectangle(r.Right - wN - (int)(4 * K), r.Y, wN, r.Height);
            TextRenderer.DrawText(g, c.N.ToString(), fnt, rN, sel ? Tema.Txt : G.C(130, 130, 130), fr);
            int x0 = r.X + (int)((6 + 12 * c.Nivel) * K);
            var txt = c.Nivel == 0 ? c.Nombre : "▸ " + c.Nombre;
            TextRenderer.DrawText(g, txt, c.Nivel == 0 ? fntB : fnt, new Rectangle(x0, r.Y, rN.X - x0 - 2, r.Height), col, FL);
        }
        static void PintarCancion(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var g = e.Graphics; var r = e.Bounds; float K = App.K;
            int i = (int)lista.Items[e.Index];
            using (var fondo = new SolidBrush(Tema.TC(8))) g.FillRectangle(fondo, r);
            if (i < 0 || Vista == null || i >= Vista.Count)
            {
                var t = Todas != null && Todas.Count > 0 ? "Nada por aquí (mira BUSCAR o elige otra carpeta)." : "Aún no hay música: ABRIR la carpeta y mete canciones, o usa BAJAR MÚSICA AQUÍ.";
                TextRenderer.DrawText(g, t, fnt, new Rectangle(r.X + (int)(8 * K), r.Y, r.Width - (int)(12 * K), r.Height), G.C(150, 150, 150), FL);
                return;
            }
            var c = Vista[i];
            bool suena = Actual != null && Actual.Ruta == c.Ruta;
            bool elegida = (e.State & DrawItemState.Selected) != 0;
            if (suena || elegida) using (var f2 = new SolidBrush(suena ? Tema.TC(70) : Tema.TC(35))) g.FillRectangle(f2, r);
            var rN = new Rectangle(r.X + (int)(4 * K), r.Y, (int)(30 * K), r.Height);
            TextRenderer.DrawText(g, suena ? " ▶" : string.Format("{0,3}", i + 1), fnt, rN, suena ? Tema.TCL(40) : G.C(120, 120, 120), FL);
            int wC = (int)(130 * K);
            var rC = new Rectangle(r.Right - wC - (int)(4 * K), r.Y, wC, r.Height);
            if (c.Rel != "" && (Sel == Raiz || DeMentira(Sel))) TextRenderer.DrawText(g, c.Rel, fnt, rC, G.C(110, 110, 110), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int x0 = r.X + (int)(38 * K);
            var txt = (EsFav(c) && Sel != FAV ? "♥ " : "") + Bonito(c.Titulo) + (c.Artista != "" ? "  —  " + c.Artista : "");
            TextRenderer.DrawText(g, txt, fnt, new Rectangle(x0, r.Y, rC.X - x0 - (int)(6 * K), r.Height), suena ? Color.White : G.C(225, 225, 225), FL);
        }

        // ================= el analizador (el C# de $MusAnaCs, igual) =================
        static class Analizador
        {
            const int SR = 11025, N = 512, H = 128;
            static readonly CultureInfo IC = CultureInfo.InvariantCulture;
            static void Fft(double[] re, double[] im)
            {
                int n = re.Length;
                for (int i = 1, j = 0; i < n; i++)
                {
                    int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit;
                    if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
                }
                for (int len = 2; len <= n; len <<= 1)
                {
                    double a = -2 * Math.PI / len, wr = Math.Cos(a), wi = Math.Sin(a);
                    for (int i = 0; i < n; i += len)
                    {
                        double cr = 1, ci = 0;
                        for (int k = 0; k < len / 2; k++)
                        {
                            int u = i + k, v = i + k + len / 2;
                            double xr = re[v] * cr - im[v] * ci, xi = re[v] * ci + im[v] * cr;
                            re[v] = re[u] - xr; im[v] = im[u] - xi; re[u] += xr; im[u] += xi;
                            double nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                        }
                    }
                }
            }
            static double Interp(float[] r, double t) { int i = (int)t; if (i < 0 || i + 1 >= r.Length) return 0; double f = t - i; return r[i] * (1 - f) + r[i + 1] * f; }
            // busca periodo (cerca de L) y fase que mejor encajan con los golpes entre los fotogramas fa y fb
            static void Rejilla(float[] r, double L, int fa, int fb, out double Lb, out double fase)
            {
                Lb = L; fase = 0; double best = -1;
                for (double Lr = L * 0.97; Lr <= L * 1.03; Lr += 0.02)
                    for (double ph = 0; ph < Lr; ph += 0.25)
                    {
                        double s = 0; int c = 0;
                        for (double t = fa + ph; t < fb; t += Lr) { s += Interp(r, t); c++; }
                        if (c > 3) { s /= c; if (s > best) { best = s; Lb = Lr; fase = fa + ph; } }
                    }
            }
            public static string Analizar(string ff, string ruta, Action<Process> alEmpezar)
            {
                var psi = new ProcessStartInfo(ff, "-hide_banner -nostats -i " + Util.Arg(ruta) + " -filter_complex \"[0:a]asplit=2[a][b];[a]ebur128=framelog=quiet[e];[e]anullsink;[b]aresample=11025,aformat=sample_fmts=s16:channel_layouts=mono[o]\" -map \"[o]\" -f s16le -")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                double lufs = double.NaN; byte[] b;
                using (var p = Process.Start(psi))
                {
                    alEmpezar?.Invoke(p);
                    try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                    var err = p.StandardError.ReadToEndAsync();
                    var ms = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(ms); p.WaitForExit();
                    foreach (Match m in Regex.Matches(err.Result, @"I:\s+(-?[\d.]+) LUFS")) lufs = double.Parse(m.Groups[1].Value, IC);
                    b = ms.ToArray();
                }
                int n = b.Length / 2;
                if (n < SR * 3) return "";
                float[] x = new float[n]; for (int i = 0; i < n; i++) x[i] = BitConverter.ToInt16(b, 2 * i) / 32768f;
                double dur = (double)n / SR;
                // silencios: ventanas de 10 ms por debajo de -45 dBFS
                int w = SR / 100, nw = n / w, first = -1, last = -1; double thr = Math.Pow(10, -45 / 20.0);
                for (int k = 0; k < nw; k++)
                {
                    double s = 0; for (int i = k * w; i < (k + 1) * w; i++) s += x[i] * x[i];
                    if (Math.Sqrt(s / w) > thr) { if (first < 0) first = k; last = k; }
                }
                if (first < 0) return "";
                double ini = first * 0.01, fin = Math.Max(0, dur - (last + 1) * 0.01);
                // envolvente de ataques: flujo espectral (FFT 512, salto 128 = 86 fotogramas por segundo)
                int nf = (n - N) / H; double fps = (double)SR / H;
                float[] env = new float[nf]; double[] prev = new double[N / 2], re = new double[N], im = new double[N], win = new double[N];
                for (int i = 0; i < N; i++) win[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1));
                int maxBin = (int)(5000.0 * N / SR);
                for (int f = 0; f < nf; f++)
                {
                    int o = f * H; for (int i = 0; i < N; i++) { re[i] = x[o + i] * win[i]; im[i] = 0; }
                    Fft(re, im); double flux = 0;
                    for (int k = 1; k < maxBin; k++) { double mg = Math.Log(1 + 100 * Math.Sqrt(re[k] * re[k] + im[k] * im[k])); double d = mg - prev[k]; if (d > 0) flux += d; prev[k] = mg; }
                    env[f] = (float)flux;
                }
                // se quita la media local (medio segundo) y se queda lo positivo
                int mw = (int)(fps / 2); float[] r = new float[nf]; double acc = 0;
                for (int i = 0; i < nf; i++) { acc += env[i]; if (i >= mw) acc -= env[i - mw]; double mean = acc / Math.Min(i + 1, mw); r[i] = (float)Math.Max(0, env[i] - mean); }
                // tempo: autocorrelación entre 70 y 200 BPM, con preferencia suave por ~120
                int Lmin = (int)Math.Floor(60 * fps / 200), Lmax = (int)Math.Ceiling(60 * fps / 70);
                double[] ac = new double[Lmax + 2]; double sumAc = 0;
                for (int L = Lmin - 1; L <= Lmax + 1; L++) { double s = 0; for (int i = 0; i + L < nf; i++) s += r[i] * r[i + L]; ac[L] = s / (nf - L); if (L >= Lmin && L <= Lmax) sumAc += ac[L]; }
                int bestL = Lmin; double bestW = -1;
                for (int L = Lmin; L <= Lmax; L++) { double bpm = 60 * fps / L; double o2 = Math.Log(bpm / 120.0, 2); double wv = ac[L] * Math.Exp(-0.5 * o2 * o2); if (wv > bestW) { bestW = wv; bestL = L; } }
                double a1 = ac[bestL - 1], a2 = ac[bestL], a3 = ac[bestL + 1], den = a1 - 2 * a2 + a3;
                double Lf = bestL + (Math.Abs(den) > 1e-12 ? 0.5 * (a1 - a3) / den : 0);
                double conf = a2 / (sumAc / (Lmax - Lmin + 1));
                double bpmG = 60 * fps / Lf;
                // rejilla de golpes cerca del principio (20 s tras el silencio) y del final (30 s antes del silencio)
                double t0 = N / 2.0 / SR;   // un fotograma f "suena" en f*H/SR + t0
                int fa = (int)(ini * fps), fb = Math.Min(nf - 1, (int)((ini + 20) * fps));
                Rejilla(r, Lf, fa, fb, out double L1, out double ph1);
                int fc = Math.Max(0, (int)((dur - fin - 30) * fps)), fd = Math.Min(nf - 1, (int)((dur - fin) * fps));
                Rejilla(r, Lf, fc, fd, out double L2, out double ph2);
                double gIni = ph1 / fps + t0; while (gIni - L1 / fps >= ini - 0.05) gIni -= L1 / fps;   // el primer golpe tras el silencio
                double gFin = ph2 / fps + t0;
                return string.Join(";", new string[] { double.IsNaN(lufs) ? "" : lufs.ToString("0.0", IC), ini.ToString("0.00", IC), fin.ToString("0.00", IC), dur.ToString("0.00", IC),
                    bpmG.ToString("0.00", IC), conf.ToString("0.00", IC), (60 * fps / L1).ToString("0.00", IC), gIni.ToString("0.000", IC), (60 * fps / L2).ToString("0.00", IC), gFin.ToString("0.000", IC) });
            }
        }
    }
}
