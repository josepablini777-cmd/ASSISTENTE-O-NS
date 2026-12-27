// =====================================================================
//  ¿QUÉ CANCIÓN ES ESTA? (27/12/2026; botón c00lgui:cancion, voz «qué canción es esta»). Escucha lo que suena en el PC (o el micro, si suena en la habitación), le saca la HUELLA aquí y pregunta por ella.
//  Del PC solo sale la huella: una lista de los tonos más fuertes de unos segundos. Con ella no se puede volver a oír nada. Escuchar solo pasa al pulsar.
//  Pregunta a Shazam por el mismo camino que usan los programas libres (SongRec, shazamio): no es una puerta oficial y un día puede dejar de ir; entonces lo dice. La huella se ha escrito aquí siguiendo cómo está descrita, sin copiar código.
//  Huella: 16 kHz, FFT de 2048 cada 128 muestras, picos que ganan a sus vecinos (en tono y en tiempo), en 4 bandas.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class HuellaSonido
    {
        static readonly float[] ventana = Enumerable.Range(0, 2048).Select(i => (float)(0.5 * (1 - Math.Cos(2 * Math.PI * (i + 1) / 2049)))).ToArray();
        static readonly int[] gira = Enumerable.Range(0, 2048).Select(i => { int r = 0; for (int b = 0; b < 11; b++) if ((i >> b & 1) != 0) r |= 1024 >> b; return r; }).ToArray(); static readonly double[] co = Enumerable.Range(0, 1024).Select(i => Math.Cos(-2 * Math.PI * i / 2048)).ToArray(), se = Enumerable.Range(0, 1024).Select(i => Math.Sin(-2 * Math.PI * i / 2048)).ToArray();
        static void Fft(double[] re, double[] im) { for (int n = 2; n <= 2048; n <<= 1) { int m = n / 2, p = 2048 / n; for (int i = 0; i < 2048; i += n) for (int j = 0, k = 0; j < m; j++, k += p) { int a = i + j, b = a + m; double x = re[b] * co[k] - im[b] * se[k], y = re[b] * se[k] + im[b] * co[k]; re[b] = re[a] - x; im[b] = im[a] - y; re[a] += x; im[a] += y; } } }
        /// s = 16 kHz, un canal. Devuelve la huella lista para mandar y cuántos picos lleva
        public static (byte[] datos, int picos) De(short[] s)
        {
            var bandas = Enumerable.Range(0, 4).Select(_ => new List<(int t, int m, int f)>()).ToArray(); var fft = new float[256][]; var ext = new float[256][]; for (int i = 0; i < 256; i++) { fft[i] = new float[1025]; ext[i] = new float[1025]; } var re = new double[2048]; var im = new double[2048]; int pos = 0, hechas = 0; int M(int i) => i & 255;
            for (int fin = 128; fin <= s.Length; fin += 128)
            {
                for (int i = 0; i < 2048; i++) { int j = fin - 2048 + i; re[gira[i]] = j < 0 ? 0 : s[j] * ventana[i]; } Array.Clear(im, 0, 2048); Fft(re, im); var u = fft[M(pos)]; for (int i = 0; i <= 1024; i++) u[i] = (float)Math.Max((re[i] * re[i] + im[i] * im[i]) / 131072, 1e-10);
                var e = ext[M(pos)]; for (int i = 0; i <= 1024; i++) { float v = u[i]; if (i < 1023) v = Math.Max(v, Math.Max(u[i + 1], u[i + 2])); e[i] = v; foreach (int k in new[] { 1, 3, 6 }) { var a = ext[M(pos - k)]; a[i] = v = Math.Max(a[i], v); } } pos++; hechas++; if (hechas < 46) continue;
                var f46 = fft[M(pos - 46)]; var f49 = ext[M(pos - 49)];
                for (int b = 10; b < 1015; b++)
                {
                    float x = f46[b]; if (x < 1 / 64f || x < f49[b - 1]) continue; float mx = 0; foreach (int k in cerca) mx = Math.Max(mx, f49[b + k]); if (x <= mx) continue; foreach (int k in lejos) mx = Math.Max(mx, ext[M(pos + k)][b - 1]); if (x <= mx) continue;
                    double L(float q) => Math.Log(Math.Max(1 / 64f, q)) * 1477.3 + 6144; double p = L(x), an = L(f46[b - 1]), de = L(f46[b + 1]), v1 = p * 2 - an - de; if (v1 <= 0) continue; double fino = b * 64 + (de - an) * 32 / v1, hz = fino * (16000.0 / 2 / 1024 / 64); int ban = hz < 250 ? -1 : hz < 520 ? 0 : hz < 1450 ? 1 : hz < 3500 ? 2 : hz <= 5500 ? 3 : -1; if (ban >= 0) bandas[ban].Add((hechas - 46, (int)p & 0xffff, (int)fino & 0xffff));
                }
            }
            var c = new MemoryStream(); var w = new BinaryWriter(c); for (int b = 0; b < 4; b++) { if (bandas[b].Count == 0) continue; var pm = new MemoryStream(); var pw = new BinaryWriter(pm); int va = 0; foreach (var (t, m, f) in bandas[b]) { if (t - va >= 255) { pw.Write((byte)255); pw.Write(t); va = t; } pw.Write((byte)(t - va)); pw.Write((ushort)m); pw.Write((ushort)f); va = t; } w.Write(0x60030040 + b); w.Write((int)pm.Length); w.Write(pm.ToArray()); while (c.Length % 4 != 0) w.Write((byte)0); }
            var o = new MemoryStream(); var q2 = new BinaryWriter(o); q2.Write(0xcafe2580u); q2.Write(0); q2.Write((int)c.Length + 8); q2.Write(0x94119c00u); q2.Write(new byte[12]); q2.Write(3u << 27); q2.Write(new byte[8]); q2.Write((uint)(s.Length + 16000 * 0.24)); q2.Write(0x7c0000u); q2.Write(0x40000000u); q2.Write((int)c.Length + 8); q2.Write(c.ToArray()); var r = o.ToArray(); BitConverter.GetBytes(Crc(r, 8)).CopyTo(r, 4); return (r, bandas.Sum(b => b.Count));
        }
        static readonly int[] cerca = { -10, -7, -4, -3, 1, 2, 5, 8 }, lejos = new[] { -53, -45 }.Concat(Enumerable.Range(0, 6).Select(i => 165 + i * 7)).Concat(Enumerable.Range(0, 6).Select(i => 214 + i * 7)).ToArray();
        static uint Crc(byte[] b, int de) { uint c = 0xffffffff; for (int i = de; i < b.Length; i++) { c ^= b[i]; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; } return ~c; }
        /// de 48 kHz estéreo a 16 kHz un canal, quitando antes lo agudo que no cabe
        static readonly double[] filtro = Filtro(); static double[] Filtro() { const int N = 47; var h = Enumerable.Range(0, N).Select(i => { double x = i - (N - 1) / 2.0, fc = 7200.0 / 48000; return (x == 0 ? 2 * fc : Math.Sin(2 * Math.PI * fc * x) / (Math.PI * x)) * (0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (N - 1))); }).ToArray(); var s = h.Sum(); return h.Select(x => x / s).ToArray(); }
        public static short[] Bajar(int[] a) { int n = a.Length / 2; var r = new short[n / 3]; for (int i = 0; i < r.Length; i++) { double s = 0; for (int k = 0; k < filtro.Length; k++) { int j = i * 3 + k - filtro.Length / 2; if (j >= 0 && j < n) s += filtro[k] * (a[j * 2] + a[j * 2 + 1]) / 2; } r[i] = (short)Math.Max(-32768, Math.Min(32767, s)); } return r; }
    }

    public static class Cancion
    {
        public class Hallada { public string Titulo = "", Artista = "", Disco = "", Foto = "", Dia = ""; public string Entera => (Artista != "" ? Artista + " - " : "") + Titulo; } public class Datos { public List<Hallada> L = new List<Hallada>(); }
        static Datos datos; static Datos D_ => datos ??= Almacen.Leer<Datos>("canciones.json"); static CancellationTokenSource corta; public static Hallada Ultima; static string estado = "", letra; static bool ocupada; static double nivel = -90; static Lienzo cara; static bool micro; public static bool Escuchando => corta != null;
        /// pregunta por una huella. null = no la conoce
        public static async Task<Hallada> Preguntar(short[] s, CancellationToken ct)
        {
            var (h, picos) = await Task.Run(() => HuellaSonido.De(s)); if (picos < 20) return null; long ms = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
            var cuerpo = Web.Js.Serialize(new Dictionary<string, object> { ["signature"] = new Dictionary<string, object> { ["uri"] = "data:audio/vnd.shazam.sig;base64," + Convert.ToBase64String(h), ["samplems"] = s.Length / 16 }, ["timestamp"] = ms, ["timezone"] = "Europe/Madrid", ["context"] = new Dictionary<string, object>(), ["geolocation"] = new Dictionary<string, object>() });
            var d = D.Dic(await Web.Json("https://amp.shazam.com/discovery/v5/es/ES/android/-/tag/" + Guid.NewGuid().ToString().ToUpper() + "/" + Guid.NewGuid().ToString().ToUpper() + "?sync=true&webv3=true&sampling=true&connected=&shazamapiversion=v3&sharehub=true&video=v3", cuerpo, ct, ("Accept-Language", "es-ES"))); return Leer(d);
        }
        public static Hallada Leer(Dictionary<string, object> d)
        {
            var t = d == null ? null : D.Get(d, "track") as Dictionary<string, object>; if (t == null) return null; var r = new Hallada { Titulo = D.Str(D.Get(t, "title")) ?? "", Artista = D.Str(D.Get(t, "subtitle")) ?? "", Dia = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }; if (D.Get(t, "images") is Dictionary<string, object> i) r.Foto = D.Str(D.Get(i, "coverart")) ?? "";
            foreach (var o in D.Get(t, "sections") as object[] ?? new object[0]) if (o is Dictionary<string, object> s) foreach (var m in D.Get(s, "metadata") as object[] ?? new object[0]) if (m is Dictionary<string, object> x && r.Disco == "" && D.Str(D.Get(x, "text")) is string v && (D.Str(D.Get(x, "title")) is "Album" or "Álbum")) r.Disco = v; return r.Titulo == "" ? null : r;
        }
        public static Func<double, int[]> PruebaSonido;   // en pruebas: da los segundos pedidos (48 kHz, estéreo)
        public static async Task Escuchar(bool conMicro)
        {
            if (Escuchando) { corta.Cancel(); return; } micro = conMicro; corta = new CancellationTokenSource(); var ct = corta.Token; Ultima = null; letra = null; long q0 = GrabaSonido.Ahora100(); var g = PruebaSonido == null ? new GrabaSonido(!conMicro, q0, 24) : null; estado = "Escuchando…"; V.Construir();
            try
            {
                int t0 = App.Ahora; double Van() => (App.Ahora - t0) / 1000.0; Exception red = null; bool hubo = false;
                foreach (double hasta in new[] { 4.5, 8, 12, 18 })
                {
                    while (Van() < hasta) { await Task.Delay(80, ct); nivel = g == null ? -12 : g.Nivel(Math.Max(0, Van() - 0.3), Van()); if (nivel > -55) hubo = true; cara?.Invalidate(); if (Van() > 6 && !hubo) { V.Di(g != null && g.Error != "" ? "Windows no me deja escuchar: " + (conMicro ? "mira el micro en Ajustes > Voz." : "no veo altavoces.") : conMicro ? "No oigo nada por el micro." : "No suena nada en el PC. Pon la canción y prueba otra vez.", true); return; } }
                    double seg = Math.Min(hasta, 12); var a = g == null ? PruebaSonido(seg) : new int[(int)(seg * GrabaSonido.Hz) * 2]; g?.Sumar(a, Van() - seg - 0.05); try { Ultima = await Preguntar(await Task.Run(() => HuellaSonido.Bajar(a)), ct); red = null; } catch (OperationCanceledException) { throw; } catch (Exception ex) { red = ex; } if (Ultima != null) break; estado = "Un poco más…"; cara?.Invalidate();
                }
                if (Ultima == null) { if (red != null) throw red; V.Di("No la conozco. Prueba en un trozo donde se oiga bien la canción, sin gente hablando.", true); return; }
                D_.L.RemoveAll(x => x.Entera == Ultima.Entera); D_.L.Insert(0, Ultima); if (D_.L.Count > 60) D_.L.RemoveRange(60, D_.L.Count - 60); Almacen.Guardar("canciones.json", D_); if (!V.SeVe && !Lab.Prueba) { var u = Ultima; Tarjeta.Poner(new Tarjeta.Datos { Titulo = u.Titulo, Texto = u.Artista, Ms = 9000, Botones = new (string, Action)[] { ("VERLA", Mostrar) } }); }
            }
            finally { g?.Parar(); corta = null; estado = ""; nivel = -90; V.Construir(); }
        }
        /// la busca y la pone en Música. Devuelve qué decir
        public static async Task<string> EnMusica(string que) { var r = await Musica.PonerDeYt(Pedido.De(que)); return r == "cookies" ? "Google pregunta por las cookies en Música: contéstale y prueba otra vez." : r == "" ? "No la he podido poner. Búscala en Música." : "Suena: " + r; }
        static async Task Bajar(Hallada h)
        {
            if (Motor.Yt == "") { V.Di("Hace falta el motor de vídeos. Está en Ajustes > Descargas.", true); return; } ocupada = true; V.Construir(); try { V.Di("Buscando «" + h.Entera + "»…"); var (id, ti) = await Obedecer.Buscar(Pedido.De(h.Entera), true); if (id == "") { V.Di("No la encuentro en YouTube.", true); return; } V.Di("Bajando «" + ti + "»…"); var r = await Musica.DescargarYt(id); V.Di(string.IsNullOrEmpty(r) ? "No la he podido bajar. Prueba desde Descargar vídeos." : "Bajada a tu carpeta de música: " + Path.GetFileName(r), string.IsNullOrEmpty(r)); } finally { ocupada = false; V.Construir(); }
        }
        static async Task Letra_(Hallada h) { if (letra != null) { letra = null; V.Construir(); return; } V.Di("Buscando la letra…"); var l = await Letra.Opciones(h.Titulo, h.Artista, 0); var x = l.FirstOrDefault(); if (Ultima != h) return; letra = x == null ? null : LetraDe(x); V.Di(letra == null ? "No encuentro la letra de esta." : ""); V.Construir(); }
        static string LetraDe(Letra.Opcion o) => string.Join("\n", Letra.Leer(o.Lrc).Select(x => x.Texto));

        public static readonly Vista V = new Vista("¿Qué canción es esta?", 640, 600, Construir) { Pie = () => "De tu PC solo sale una huella del sonido, no la grabación." };
        public static void Mostrar() => V.Mostrar(); public static void Voz_() { Mostrar(); if (!Escuchando) V.Hacer(() => Escuchar(false)); } public static void CerrarTodo() { corta?.Cancel(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; V.Sitio = Ultima?.Entera ?? "";
            if (Escuchando) { cara = V.Pinta(4, y, w, 170, Ondas); V.B("PARAR", (w - 120) / 2, y + 176, 120, 32, () => corta?.Cancel()); y += 226; }
            else { V.B("ESCUCHAR EL PC", 4, y, 220, 44, () => V.Hacer(() => Escuchar(false)), 11.5, Ultima == null); V.B("CON EL MICRO", 232, y, 150, 44, () => V.Hacer(() => Escuchar(true)), 9.5); V.T(Ultima == null ? "Un vídeo, un juego, un directo…" : "", 396, y + 13, 200, 20, 9.5, Vista.Gris); y += 58; }
            if (Ultima != null)
            {
                var h = Ultima; V.Foto(h.Foto, h.Titulo, 6, y, 130, 130); V.T(h.Titulo, 150, y + 2, w - 150, 50, 15, Color.White, true); V.T(h.Artista, 150, y + 54, w - 150, 24, 12, Vista.Acento, true); V.T(h.Disco, 150, y + 80, w - 150, 20, 9.5, Vista.Gris); V.B("PONER EN MÚSICA", 150, y + 102, 146, 30, () => { V.Di("Buscándola en Música…"); V.Hacer(async () => V.Di(await EnMusica(h.Entera))); }, 8.5, true); V.B("BAJAR MP3", 302, y + 102, 104, 30, () => V.Hacer(() => Bajar(h)), 8.5, false, ocupada); V.B(letra == null ? "VER LA LETRA" : "QUITAR LETRA", 412, y + 102, 112, 30, () => V.Hacer(() => Letra_(h)), 8.5); V.B("⧉", 530, y + 102, 34, 30, () => V.Copiar(h.Entera), 11); y += 146;
                if (letra != null) { y = V.Parrafo(letra, 6, y, w, 10.5, Vista.Blanco) + 10; }
            }
            var l = D_.L.Where(x => Ultima == null || x.Entera != Ultima.Entera).Take(40).ToList(); if (l.Count == 0) { if (Ultima == null && !Escuchando) V.T("Pulsa mientras suena y en unos segundos te digo cuál es. Luego la puedes poner, bajar o ver su letra.", 6, y, w, 40, 10.5, Vista.Blanco); return; }
            V.T("LAS QUE HAS ENCONTRADO", 6, y, 400, 20, 10, Color.White, true); y += 26; foreach (var h in l) { var q = h; V.Foto(h.Foto, h.Titulo, 4, y, 40, 40); V.T(h.Titulo, 54, y + 2, 360, 20, 10.5, Color.White, true); V.T(h.Artista, 54, y + 21, 360, 18, 9, Vista.Gris); V.B("VER", 430, y + 5, 70, 30, () => { Ultima = q; letra = null; V.Construir(); }, 8.5); V.B("✖", 506, y + 5, 34, 30, () => { D_.L.Remove(q); Almacen.Guardar("canciones.json", D_); V.Construir(); }, 9); y += 47; }
        }
        static void Ondas(Graphics g)
        {
            float cx = (V.Ancho - 24) / 2f, cy = 74, k = (float)Math.Max(0, Math.Min(1, (nivel + 55) / 45)); double t = App.Ahora / 1000.0; for (int i = 0; i < 3; i++) { float f = App.Aj.Epilepsia ? (i + 1) / 3f : (float)((t * 0.5 + i / 3.0) % 1), r = 34 + 38 * f * (0.5f + 0.5f * k); using (var p = new Pen(Color.FromArgb((int)(150 * (1 - f * 0.9f)), Vista.Acento), 3)) g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2); }
            using (var b = new SolidBrush(Vista.Acento)) g.FillEllipse(b, cx - 32, cy - 32, 64, 64); using (var f = G.FntP("Segoe UI Symbol", 24, FontStyle.Bold)) using (var fo = new SolidBrush(Tema.F)) using (var f2 = G.FntP("Arial", 11)) using (var ce = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { g.DrawString("♪", f, fo, new RectangleF(cx - 32, cy - 34, 64, 64), ce); g.DrawString(estado, f2, Brushes.White, new RectangleF(0, 148, V.Ancho - 24, 20), ce); }
        }
    }
}
