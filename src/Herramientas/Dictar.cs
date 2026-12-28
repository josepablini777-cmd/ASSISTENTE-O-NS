// =====================================================================
//  DICTAR Y TRADUCIR (28/12/2026; botón c00lgui:dictar): hablas y se escribe solo donde tengas el cursor. Si quieres, en otro idioma. Y escribir en español para que salga en inglés, en un chat o en un juego.
//  Oye con OidoVivo (EnVivo.cs) en trozos de 30 s y en español: se carga mientras hablas, así que al callarte solo falta escribirlo. Se suelta a los 2 minutos sin usarlo.
//  Traduce con TraductorMotor al revés («>en» = del español al inglés; los demás pasan por el inglés). Nada sale del PC y tu voz no se guarda.
//  Escribe letra a letra (SendInput), que también vale en los juegos donde no se puede pegar. Si has cambiado de ventana, NO escribe: lo deja copiado y avisa.
//  Dos teclas, que no se cogen hasta que se usa (Ajustes.DicUsada): hablar, y traducir lo seleccionado o abrir la caja de escribir (Decir.AbrirCaja).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Dictar
    {
        public class Datos { public string Sale = "es", Caja = "en"; public bool Intro, Seguido; } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("dictar.json"); static void Guarda() => Almacen.Guardar("dictar.json", D_);
        public static readonly Vista V = new Vista("Dictar y traducir", 640, 610, Construir) { Pie = () => Escuchando ? "Te escucho…" : pendientes > 0 ? "Escribiendo…" : "Todo se hace en tu PC. Tu voz no se guarda." };
        public static readonly (string id, string n, string al)[] A = { ("en", "INGLÉS", "inglés"), ("fr", "FRANCÉS", "francés"), ("de", "ALEMÁN", "alemán"), ("it", "ITALIANO", "italiano"), ("pt", "PORTUGUÉS", "portugués") }; static string Al(string id) => A.FirstOrDefault(x => x.id == id).al ?? "español";
        static void Usada() { if (App.Aj.DicUsada) return; App.Aj.DicUsada = true; App.Aj.Guardar(); Teclas.Poner(); }

        // ---------- hablar ----------
        const int DURA = 30; static OidoVivo oido; static Corta corta; static readonly object ll = new object(); static readonly float[] m = new float[8000]; static Task cola = Task.CompletedTask; static IntPtr donde; static bool aqui, corte; static int desde, hablo, usado, mandado, pendientes; static System.Windows.Forms.Timer reloj; static Capa capa; static string escrito = "";
        static readonly Dictionary<int, string> trozos = new Dictionary<int, string>(); static readonly System.Collections.Concurrent.ConcurrentDictionary<int, double> duran = new System.Collections.Concurrent.ConcurrentDictionary<int, double>(); static int llegado; static bool entero; static Lienzo barra;
        public static bool Escuchando { get; private set; } public static string Ultimo = ""; public static Action<string> PruebaEscribe; public static Func<IntPtr> PruebaVentana; public static Bitmap PruebaCapa => capa?.Ultima; static IntPtr Delante => PruebaVentana?.Invoke() ?? GetForegroundWindow();
        public static void Alternar() { if (Escuchando) Acabar(); else V.Hacer(() => Empezar(false)); }
        static bool empezando; static readonly SemaphoreSlim una = new SemaphoreSlim(1, 1);
        public static async Task Empezar(bool enLaVentana) { if (Escuchando || empezando) return; empezando = true; try { await Empezar_(enLaVentana); } finally { empezando = false; } }
        static async Task Empezar_(bool enLaVentana)
        {
            Usada(); var mo = Subs.Modelos.FirstOrDefault(Subs.HayModelo); var ff = mo == null ? "" : await Task.Run(() => Subs.Ff()); if (ff == "" || D_.Sale != "es" && !TraductorMotor.Lista(">" + D_.Sale)) { V.Mostrar(); V.Di("Falta bajar una cosa: pulsa el botón de abajo.", true); return; }
            donde = Delante; aqui = enLaVentana || EsMia(donde); lock (ll) { corta = new Corta(Frase, 55, DURA - 2); corte = false; } hablo = 0; desde = App.Ahora; Micro.Llega += Llega; if (!Lab.Prueba && !Micro.Usar("dictar", true)) { PararMicro(); V.Mostrar(); V.Di(Micro.Problema == "" ? "No encuentro ningún micro." : Micro.Problema, true); return; }
            Escuchando = true; usado = App.Ahora; if (oido == null || !oido.Vivo) { oido?.Cerrar(); var o = oido = new OidoVivo { Dura = DURA, Idioma = "es" }; trozos.Clear(); pendientes = 0; duran.Clear(); o.Dicho += (n, t, i) => { double h = o.Hasta; App.Panel?.BeginInvoke((Action)(() => { if (oido != o) return; trozos[n] = ((trozos.TryGetValue(n, out var v) ? v : "") + " " + t).Trim(); llegado = App.Ahora; entero = !duran.TryGetValue(n, out var du) || h > du - 0.6; })); }; cola = Task.Run(() => o.Abrir(ff, mo.Archivo)); }
            if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 60 }; reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("dictar", ex); } }; } reloj.Start(); V.Construir();
        }
        static void Llega(byte[] b) { int n = Math.Min(b.Length / 2, m.Length); lock (ll) { if (corta == null) return; for (int i = 0; i < n; i++) m[i] = BitConverter.ToInt16(b, i * 2) / 32768f; corta.Mete(m, n); if (corta.Dentro) hablo = App.Ahora | 1; } }
        // una frase entera (hasta que se calla). Corre en el hilo del micro
        static void Frase(float[] x) { var o = oido; if (o == null) return; Interlocked.Increment(ref pendientes); mandado = App.Ahora; corte = true; cola = cola.ContinueWith(_ => { double du = 0.5 + x.Length / 16000.0; duran[o.Oir(x)] = du; }, TaskScheduler.Default); }
        static void PararMicro() { Micro.Llega -= Llega; Micro.Usar("dictar", false); Escuchando = false; lock (ll) corta = null; }
        /// ya está: se escribe lo que llevara dicho
        public static void Acabar() { if (!Escuchando) return; lock (ll) corta?.Acaba(); PararMicro(); V.Construir(); }
        static void Paso()
        {
            int t = App.Ahora; if (Escuchando)
            {
                usado = t; if (corte && !D_.Seguido) Acabar(); else if (hablo == 0 && unchecked(t - desde) > 8000) { PararMicro(); Dicho(Micro.Mudo ? "El micro está en silencio" : "No te he oído nada"); V.Construir(); } else if (D_.Seguido && hablo != 0 && unchecked(t - hablo) > 25000) Acabar();
            }
            if (pendientes > 0)
            {
                // la IA suelta seguidas las frases de un trozo. Está entero si ha llegado al final de lo dicho; si no, se le da un segundo más
                if (trozos.Count > 0 && unchecked(t - llegado) > (entero ? 60 : 1000)) { foreach (var k in trozos.Keys.OrderBy(k => k).ToList()) { var q = trozos[k]; trozos.Remove(k); Interlocked.Decrement(ref pendientes); if (pendientes < 0) pendientes = 0; V.Hacer(async () => { await una.WaitAsync(); try { await Hecha(q); } finally { una.Release(); } }); /* de una en una: si no, se mezclan las letras de dos frases */ } }
                else if (oido == null || !oido.Vivo) { var mal = oido?.Mal ?? ""; App.Log("dictar", new Exception(mal)); pendientes = 0; oido?.Cerrar(); oido = null; PararMicro(); Dicho("Se ha parado. Prueba otra vez"); V.Construir(); }
                else if (unchecked(t - mandado) > 20000) { pendientes = 0; Dicho("No te he entendido"); V.Construir(); }
            }
            if (!Escuchando && pendientes == 0 && unchecked(t - usado) > 120000) { oido?.Cerrar(); oido = null; reloj.Stop(); } Pinta(); barra?.Invalidate();
        }
        static void Dicho(string t) { if (V.SeVe) V.Di(t + ".", true); else if (!Lab.Prueba) Avisito.Poner("DICTAR", t, "", null); }
        /// lo que la IA pone cuando no hay nadie, fuera. En un chat, sin el punto del final
        public static string Limpia(string t) { t = Regex.Replace(t ?? "", @"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*|[♪♫\uFFFD]", " "); t = Regex.Replace(t, @"\s+", " ").Trim(); if (!t.Any(char.IsLetterOrDigit) || Regex.IsMatch(t, @"amara\.org|^subt[ií]tulos (por|realizados)|^¡?suscr[ií]bete( al canal)?[.!]*$|^gracias por ver", RegexOptions.IgnoreCase)) return ""; return t; }
        static async Task Hecha(string t)
        {
            usado = App.Ahora; t = Limpia(t); if (t == "") { Dicho("No te he entendido"); return; } if (D_.Sale != "es") t = await Pasa(t, D_.Sale); Ultimo = t; if (V.Mal) V.Di(""); if (aqui) { escrito = (escrito.TrimEnd() + " " + t).Trim(); V.Construir(); } else await Escribe(t, donde, D_.Intro); if (V.SeVe && !aqui) V.Construir();
        }
        /// del español a otro idioma, con lo de los chats («q», «tb») puesto entero. Las frases cortas van una a una, por si alguna es de las hechas
        public static async Task<string> Pasa(string t, string a)
        {
            var o = new List<string>(); foreach (var l in t.Replace("\r", "").Split('\n')) { if (o.Count > 0) o.Add("\n"); var x = Fonemas.Abrevia(l); if (x.Length > 300) o.Add(x); else foreach (Match m in Regex.Matches(x, @"[^.!?…]+(?:[.!?…]+(?=\s|$)|[.!?…]+[^.!?…\s][^.!?…]*)*\s*")) o.Add(m.Value.Trim()); }
            var va = o.Where(x => x != "\n" && x != "" && Hecha_(x, a) == null).ToList(); var r = va.Count == 0 ? new string[0] : await TraductorMotor.Traducir(">" + a, va.Select(x => Jerga(a == "en" ? final.Replace(alante.Replace(x, ""), "$2") : x)).ToArray()); if (a == "en") for (int i = 0; i < r.Length; i++) { if (alante.IsMatch(va[i])) r[i] = (char.IsUpper(va[i].First(char.IsLetter)) ? "Dude, " : "dude, ") + (r[i].StartsWith("I'") || r[i].StartsWith("I ") || r[i] == "" ? r[i] : char.ToLowerInvariant(r[i][0]) + r[i].Substring(1)); if (final.IsMatch(va[i])) { var si = Regex.Match(r[i], @"[.!?…]*$").Value; r[i] = r[i].Substring(0, r[i].Length - si.Length) + ", man" + si; } } int k = 0; var s = new System.Text.StringBuilder(); foreach (var x in o) { if (x == "") continue; if (x == "\n") { s.Append('\n'); continue; } if (s.Length > 0 && s[s.Length - 1] != '\n') s.Append(' '); var h = Hecha_(x, a); if (h != null) { s.Append(h); if (x.EndsWith(".")) s.Append('.'); } else { var q = r[k++].Trim(); s.Append(Regex.IsMatch(x, @"[.…]\s*$") ? q : q.TrimEnd('.')); } }
            return s.ToString();
        }

        // lo que se dice jugando y el traductor entiende al pie de la letra («tío» = uncle): antes se cambia por algo que sí traduce bien
        const string TIO = @"(?:t[ií]o|t[ií]a|macho|chaval|bro|hermano|colega)"; static readonly Regex alante = new Regex(@"^\s*[¡¿]*\s*" + TIO + @"\s*,\s*(?=\S)", RegexOptions.IgnoreCase), final = new Regex(@"(?<=\S)\s*,\s*(" + TIO + @"|crack|m[aá]quina|fiera)\s*([.!?…]*)\s*$", RegexOptions.IgnoreCase);
        static readonly (Regex q, string por)[] jerga = new[]
        {
            (@"(?<=^|[,¡¿.!?] ?)(t[ií]o|t[ií]a|macho|chaval|bro|hermano|colega)(?=\s*([,.!?…]|$))", "amigo"), (@"\b(echamos|echo|hacemos) (una|otra)(?=\s*([,.!?…]|$))", "jugamos $2"), (@"\bbuena partida( a todos)?", "buen juego$1"), (@"\bqu[eé] pro\b", "qué bueno eres"), (@"\bestoy (a )?(uno|un toque)( de vida)?(?=\s*([,.!?…]|$))", "casi no me queda vida"), (@"\bme cago en (todo|la leche)\b", "maldita sea"), (@"\bqu[eé] (guapo|chulo)\b", "qué genial"),
            (@"\bqu[eé] haces\b", "qué estás haciendo"), (@"\bcu[aá]nto (os|te) queda\b", "cuánto tiempo $1 queda"), (@"\bqu[eé] putada\b", "qué mala suerte"), (@", (crack|m[aá]quina|fiera)(?=\s*([,.!?…]|$))", ", amigo"), (@"\bse me ha ido (el )?(internet|wifi)\b", "me he quedado sin internet"), (@"\bcura (a|al)\b", "dale vida $1"), (@"\bcaer(se)? del servidor\b", "desconectarse del servidor"),
        }.Select(x => (new Regex(x.Item1, RegexOptions.IgnoreCase), x.Item2)).ToArray();
        public static string Jerga(string t) { foreach (var (q, por) in jerga) t = q.Replace(t, por); return t; }
        // frases hechas de jugar, al inglés que se usa de verdad. Se comparan sin signos ni mayúsculas
        static readonly Dictionary<string, string> hechas = ("jugamos una=want to play a round?;jugamos=want to play?;echamos una=want to play a round?;echamos otra=one more?;otra=one more?;jugamos otra=one more?;una mas=one more?;que risa=lol;dale=go;vamos=let's go;venga=come on;corre=run!;cuidado=watch out!;detras de ti=behind you!;detras=behind!;cubreme=cover me;sigueme=follow me;te sigo=I'll follow you;voy contigo=I'm coming with you;esperame=wait for me;espera=wait;ayuda=help!;ayudame=help me;curame=heal me;revíveme=revive me;reviveme=revive me;me han matado=I got killed;me he muerto=I died;estoy muerto=I'm dead;voy=on my way;ya voy=on my way;ya vuelvo=brb;ahora vuelvo=brb;buena partida=good game;bien jugado=well played;buen intento=nice try;buena=nice!;"
            + "no me funciona el micro=my mic isn't working;no tengo micro=I don't have a mic;no hablo ingles=I don't speak English;no hablo muy bien ingles=my English isn't very good;no te entiendo=I don't understand you;llevas mucho jugando=have you been playing long?;soy nuevo=I'm new;soy nueva=I'm new;perdon=sorry;perdona=sorry;lo siento=sorry;ha sido sin querer=it was an accident;ha sido culpa mia=my bad;culpa mia=my bad;no pasa nada=no worries;de nada=you're welcome;gracias=thanks;muchas gracias=thank you so much;nos vemos=see you;hasta mañana=see you tomorrow;hasta luego=see you later;adios=bye;me voy=I'm leaving;me tengo que ir=I have to go;tengo que irme=I have to go;vale=ok;tienes discord=do you have Discord?;"
            + "que tal=how's it going?;hola que tal=hey, how's it going?;de donde eres=where are you from?;cuantos años tienes=how old are you?;ni idea=no idea;no lo se=I don't know;mola=cool;mola mucho=that's so cool;eso mola mucho=that's so cool;que guay=so cool;que chulo=so cool;que mala suerte=bad luck;que putada=that sucks;que asco=ugh;es mio=that's mine;es tuyo=that's yours;cogelo=take it;coge esto=take this;no lo toques=don't touch it;necesito ayuda=I need help;necesito municion=I need ammo;no tengo municion=I'm out of ammo;no me queda municion=I'm out of ammo;no tengo vida=I'm low;a la izquierda=on the left;a la derecha=on the right;hay uno detras=there's one behind;hay uno arriba=there's one above;atacamos=shall we attack?;atacad=attack!;retirada=fall back!;estoy listo=I'm ready;estoy lista=I'm ready;listos=ready?;empezamos=shall we start?;me aceptas=can you add me?;agregame=add me;quieres ser mi amigo=want to be friends?;eres muy bueno=you're really good;que bueno eres=you're really good;tengo lag=I'm lagging;voy con lag=I'm lagging").Split(';').Select(x => x.Split('=')).GroupBy(x => Pela(x[0])).ToDictionary(x => x.Key, x => x.First()[1]);
        static string Pela(string t) => Regex.Replace(new string(t.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD).Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == ',').ToArray()).Replace(",", " "), @"\s+", " ").Trim();
        /// «voy», «¿Voy?»: con el signo que lleve y sin gritar. null = no es una frase hecha
        static string Hecha_(string t, string a) { if (a != "en") return null; var pa = t.Split(','); if (pa.Length > 1 && pa.All(x => Una(x) != null)) return string.Join(", ", pa.Select((x, i) => i == 0 ? Una(x) : Una(x).TrimEnd('?', '!'))) + Regex.Match(t, @"[?!]*\s*$").Value.Trim(); return Una(t); }
        static string Una(string t) { if ( !hechas.TryGetValue(Pela(t), out var e)) return null; bool pre = t.TrimEnd().EndsWith("?"), exc = t.TrimEnd().EndsWith("!"); e = e.TrimEnd('?', '!') + (pre || !exc && e.EndsWith("?") ? "?" : exc || e.EndsWith("!") ? "!" : ""); return t.Any(char.IsLetter) && t.ToUpperInvariant() == t ? e.ToUpperInvariant() : char.IsUpper(t.FirstOrDefault(char.IsLetter)) ? char.ToUpperInvariant(e[0]) + e.Substring(1) : e; }

        // ---------- escribirlo en la ventana de delante ----------
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p); [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] i, int cb);
        [StructLayout(LayoutKind.Sequential)] struct KEYB { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; } [StructLayout(LayoutKind.Sequential)] struct MOUSE { public int X, Y; public uint Data, Flags, Time; public IntPtr Extra; } [StructLayout(LayoutKind.Explicit)] struct UNO { [FieldOffset(0)] public KEYB K; [FieldOffset(0)] public MOUSE M; } [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint Tipo; public UNO U; }
        static bool EsMia(IntPtr h) { if (PruebaVentana != null) return false; GetWindowThreadProcessId(h, out var p); return p == (uint)System.Diagnostics.Process.GetCurrentProcess().Id; }
        /// escribe t en esa ventana, si sigue delante. Si no, lo deja copiado. Devuelve si lo ha escrito
        public static async Task<bool> Escribe(string t, IntPtr h, bool intro)
        {
            for (int i = 0; i < 60 && new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(k => GetAsyncKeyState(k) < 0) && !Lab.Prueba; i++) await Task.Delay(25); for (int i = 0; i < 12 && Delante != h; i++) await Task.Delay(50);   // la caja acaba de cerrarse: que vuelva la ventana
            if (Delante != h || h == IntPtr.Zero) { if (Lab.Prueba) PruebaEscribe?.Invoke("copiado:" + t); else Copiado(t); return false; }
            t = Regex.Replace(t, @"\s*\n\s*", " ").Trim(); if (intro) t = Regex.Replace(t, @"(?<![.…])\.$", ""); if (Lab.Prueba) { PruebaEscribe?.Invoke(t + (intro ? "⏎" : " ")); return true; }
            INPUT K(ushort vk, ushort c, uint f) => new INPUT { Tipo = 1, U = new UNO { K = new KEYB { Vk = vk, Scan = c, Flags = f } } }; int cb = Marshal.SizeOf(typeof(INPUT)); foreach (var c in intro ? t : t + " ") { if (Delante != h) { Copiado(t); return false; } SendInput(2, new[] { K(0, c, 4), K(0, c, 6) }, cb); if (c == ' ') await Task.Delay(8); }
            if (intro) { await Task.Delay(60); SendInput(1, new[] { K(0x0D, 0x1C, 0) }, cb); await Task.Delay(40); SendInput(1, new[] { K(0x0D, 0x1C, 2) }, cb); } return true;
        }
        static void Copiado(string t) { try { Clipboard.SetText(t); Avisito.Poner("DICTAR Y TRADUCIR", "Has cambiado de ventana: lo tienes copiado", "", null); } catch (ExternalException ex) { App.Log("dictar", ex); } }
        public static int TamInput => Marshal.SizeOf(typeof(INPUT));

        // ---------- escribir en español y que salga en otro idioma ----------
        static bool ocupado; public static Func<string> PruebaSel;
        /// con algo seleccionado, lo cambia por su traducción. Si no (o jugando, donde Ctrl+C puede hacer cualquier cosa), abre la caja
        public static async void Traduce()
        {
            if (ocupado) return; ocupado = true; try
            {
                Usada(); if (!TraductorMotor.Lista(">" + D_.Caja)) { V.Mostrar(); V.Di("Falta bajar el traductor: pulsa el botón de abajo.", true); return; } var h = Delante; string s = Cerebro.Jugando || EsMia(h) ? "" : PruebaSel != null ? PruebaSel() : Lab.Prueba ? "" : await Decir.Seleccion();
                if (s != "") { if (s.Length > 5000) { Dicho("Es demasiado largo: selecciona menos"); return; } var r = await Pasa(s, D_.Caja); Ultimo = r; if (!r.Contains("\n")) await Escribe(r, h, false); else if (Delante == h) { if (Lab.Prueba) PruebaEscribe?.Invoke(r); else await Decir.Pegar(r); } V.Construir(); return; }
                Decir.AbrirCaja("Escribe en español y pulsa Intro: sale en " + Al(D_.Caja), t => V.Hacer(async () => { if (t.Trim() == "") return; var r = await Pasa(t, D_.Caja); Ultimo = r; await Escribe(r, h, D_.Intro); if (V.SeVe) V.Construir(); })); if (!Lab.Prueba) _ = Pasa("hola", D_.Caja);   // que se vaya cargando mientras escribe
            }
            catch (Exception ex) { App.Log("traducir lo escrito", ex); Dicho("No he podido traducirlo"); } finally { ocupado = false; }
        }

        // ---------- lo que se ve al hablar ----------
        static readonly float[] ola = new float[22]; static string pintada = "";
        static void Pinta()
        {
            bool ve = (Escuchando || pendientes > 0) && !aqui; if (!ve) { if (capa != null) { capa.Close(); capa.Dispose(); capa = null; } pintada = ""; return; } for (int i = 0; i < ola.Length - 1; i++) ola[i] = ola[i + 1]; ola[ola.Length - 1] = Escuchando ? Math.Min(1, (float)Math.Sqrt(Micro.Nivel) * 1.4f) : 0; if (!Escuchando && pintada == "e") return; pintada = Escuchando ? "" : "e";
            capa ??= new Capa("Dictar"); var a = Lab.Prueba ? new Rectangle(0, 0, 1920, 1080) : Capa.PantallaDelante(); float k = a.Height / 1080f; int w = (int)(380 * k), h = (int)(62 * k); string t = Escuchando ? "Te escucho" : "Escribiéndolo…", t2 = Escuchando ? D_.Seguido ? "La tecla otra vez, y paro" : "Al callarte, lo escribo" : "";
            capa.Pinta(a.X + (a.Width - w) / 2, a.Bottom - h - (int)(a.Height * 0.09), w, h, g =>
            {
                using (var p = Capa.Redondo(new RectangleF(1, 1, w - 3, h - 3), h / 2f - 2)) using (var f = new SolidBrush(Color.FromArgb(225, 10, 10, 14))) using (var b = new Pen(Tema.TC(255), 2 * k)) { g.FillPath(f, p); g.DrawPath(b, p); } using (var f1 = new Font("Segoe UI", 19 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f2 = new Font("Segoe UI", 13 * k, GraphicsUnit.Pixel)) using (var gr = new SolidBrush(Color.FromArgb(185, 185, 195))) { g.DrawString(t, f1, Brushes.White, 24 * k, t2 == "" ? 18 * k : 8 * k); if (t2 != "") g.DrawString(t2, f2, gr, 25 * k, 33 * k); }
                Barras(g, 206 * k, h / 2f, 150 * k, 36 * k);
            });
        }
        static void Barras(Graphics g, float x, float cy, float w, float alto) { float p = w / ola.Length; using (var b = new SolidBrush(Tema.TC(255))) for (int i = 0; i < ola.Length; i++) { float q = Math.Max(p * 0.5f, ola[i] * alto); g.FillRectangle(b, x + i * p, cy - q / 2, p * 0.55f, q); } }

        // ---------- la ventana ----------
        public static void Mostrar() { V.Mostrar(); Usada(); if (!Subs.Lista) Task.Run((Action)Subs.Mirar).ContinueWith(_ => V.Construir()); }
        public static void CerrarTodo() { PararMicro(); pendientes = 0; reloj?.Stop(); oido?.Cerrar(); oido = null; capa?.Close(); capa?.Dispose(); capa = null; V.Cerrar(); }
        static string Tec(string c) { var t = Teclas.Todas.FirstOrDefault(x => x.Clave == c); return t == null ? "" : Teclas.Bonita(Teclas.Leer(t)); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; barra = null; V.T("HABLA Y SE ESCRIBE", 6, y, w, 22, 11, Color.White, true); y += 26;
            if (!Subs.Lista)
            {
                y = V.Parrafo("Falta la IA que escucha. Es la misma de los subtítulos y se baja una sola vez.", 6, y, w, 10, Vista.Gris) + 2; if (Subs.Instalando) { V.T(Subs.Detalle, 6, y + 6, w - 130, 22, 10, Color.White); V.B("PARAR", w - 106, y, 110, 30, Subs.Cancelar); Otra(); }
                else V.B("PREPARARLO (" + Subs.Mb(Subs.Modelos[0]) + " MB)", 4, y, 240, 34, () => { V.Hacer(async () => { if (!await Subs.Instalar("buena")) V.Di("No he podido: " + Subs.UltimoError, true); V.Construir(); }); V.Construir(); }, 10, true); y += 46;
            }
            else
            {
                y = V.Parrafo("Pon el cursor donde quieras escribir (un chat, un documento, un juego), pulsa " + Tec("dictar") + " y habla. Cuando te calles, se escribe solo.", 6, y, w, 10, Vista.Gris) + 4;
                V.B(Escuchando ? "PARAR" : "PROBARLO AQUÍ", 4, y, 170, 34, () => { if (Escuchando) Acabar(); else V.Hacer(() => Empezar(true)); }, 10, true); if (Escuchando) barra = V.Pinta(184, y, 200, 34, g => Barras(g, 4, 17, 190, 30)); else if (escrito != "") { V.B("COPIAR", 184, y, 100, 34, () => V.Copiar(escrito), 9); V.B("BORRAR", 290, y, 100, 34, () => { escrito = ""; V.Construir(); }, 9); } y += 42;
                if (escrito != "") y = V.Parrafo(escrito.Length > 420 ? "…" + escrito.Substring(escrito.Length - 420) : escrito, 6, y, w, 11, Color.White) + 6;
            }
            V.Mete(MiMicro.Boton(4, y, 380, 28)); y += 38; V.T("Sale en", 6, y + 6, 70, 20, 9.5, Vista.Blanco); int x = 78, an = (w - 78 - 25) / 6; foreach (var (id, n) in new[] { ("es", "ESPAÑOL") }.Concat(A.Select(q => (q.id, q.n)))) { var i = id; V.B(n, x, y, an, 28, () => { D_.Sale = i; Guarda(); V.Construir(); }, 7.5, id == D_.Sale); x += an + 5; } y += 36; y = Falta(D_.Sale, y, w);
            V.Si("Seguir escuchando hasta que pulse la tecla otra vez", D_.Seguido, 4, y, w, on => { D_.Seguido = on; Guarda(); }); y += 34; V.Si("Pulsar Intro al acabar (para los chats)", D_.Intro, 4, y, w, on => { D_.Intro = on; Guarda(); }); y += 44;
            V.T("ESCRIBE EN ESPAÑOL Y SALE EN OTRO IDIOMA", 6, y, w, 22, 11, Color.White, true); y += 26; y = V.Parrafo("Selecciona lo que has escrito y pulsa " + Tec("traduce") + ": se cambia por la traducción. Sin nada seleccionado, o jugando, sale una caja pequeña para escribirlo.", 6, y, w, 10, Vista.Gris) + 4;
            x = 4; an = (w - 20) / 5; foreach (var (id, n, _) in A) { var i = id; V.B(n, x, y, an, 28, () => { D_.Caja = i; Guarda(); V.Construir(); }, 8.5, id == D_.Caja); x += an + 5; } y += 36; if (D_.Caja != D_.Sale) y = Falta(D_.Caja, y, w);
            if (Ultimo != "" && !aqui) { V.T("Lo último", 6, y + 6, 80, 20, 9.5, Vista.Gris); V.B("COPIAR", w - 86, y, 90, 28, () => V.Copiar(Ultimo), 8.5); V.Parrafo(Ultimo.Length > 160 ? Ultimo.Substring(0, 159) + "…" : Ultimo, 86, y + 4, w - 180, 10, Color.White); }
        }
        internal static void Otra(Vista V = null) { V ??= Dictar.V; var t = new System.Windows.Forms.Timer { Interval = 700 }; t.Tick += (s, e) => { t.Dispose(); V.Construir(); }; t.Start(); }
        /// si falta el idioma, el botón para bajarlo
        static int Falta(string id, int y, int w) => Falta(V, id, y, w); /* a = lo que se baja: del español a ese idioma (serie) o de ese al español */ public static int Falta(Vista V, string id, int y, int w, bool a = true)
        {
            var k = a ? ">" + id : id; if (id == "es" || TraductorMotor.Lista(k)) return y; if (TraductorMotor.Instalando != "") { V.T(TraductorMotor.Detalle, 6, y + 5, w - 130, 22, 10, Color.White); V.B("PARAR", w - 106, y, 110, 28, TraductorMotor.Cancelar); Otra(V); }
            else { V.B("BAJAR " + A.First(x => x.id == id).n + " (" + TraductorMotor.Mb(k) + " MB)", 4, y, 220, 30, () => { V.Hacer(async () => { if (!await TraductorMotor.Instalar(k)) V.Di("No he podido: " + TraductorMotor.UltimoError, true); V.Construir(); }); V.Construir(); }, 9, true); V.T("Una sola vez. Luego va sin internet.", 234, y + 7, w - 236, 20, 9.5, Vista.Gris); } return y + 38;
        }
    }
}
