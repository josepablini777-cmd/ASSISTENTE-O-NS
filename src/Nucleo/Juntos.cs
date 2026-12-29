// =====================================================================
//  VER JUNTOS (29/12/2026, lo eligió el usuario): el mismo vídeo a la vez en varios PC; si uno pausa, se pausa para todos. Aquí, la SALA; el vídeo, en JuntosPeli.cs y Herramientas\JuntosVista.cs; la ventana, en Herramientas\VerJuntos.cs.
//  EL VÍDEO NO VIAJA: cada uno pone el suyo. Por la conexión solo van frases cortas («pausa en 12:03»).
//  Camino: la sala es un servidor pequeño en 127.0.0.1 de quien la crea, y dumbpipe (de n0, los de sendme; MIT/Apache, huella fija) lo une con el PC de cada amigo, cifrado y sin abrir puertos del router.
//  EL CÓDIGO «c00lver-…» = el ticket de dumbpipe (el corto: NO lleva la IP) + una clave de la sala + el nombre del vídeo. Sin la clave no se entra.
//  Manda la casa: los demás piden (pausa, sigue, salta) y ella reparte el estado con SU reloj («a las H iba por EN»). Cada uno mide la diferencia de reloj con pings y calcula por dónde tiene que ir: da igual lo que tarden los mensajes.
//  LO QUE LLEGA ES DE OTRA PERSONA: lista cerrada de mensajes, renglones cortos, nombres limpios, números con tope y un límite de mensajes por segundo. Nunca llegan rutas ni órdenes. Pruebas: EXE_MAN_LOCAL=1 (sin aviso del cortafuegos).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public class Sala
    {
        // ---------- el motor ----------
        const string Num = "0.40.4", ShaZip = "aee3d236629c7d6858a41880b82e840a374ad69080adc004ef94834114f5a10a", ShaExe = "0ae3c849a88c0d32c9761f3e6dd0e58e5fbf83a9d56d16a7db44ea06ae9bf3f3", Url = "https://github.com/n0-computer/dumbpipe/releases/download/v" + Num + "/dumbpipe-v" + Num + "-windows-x86_64.zip";
        public static string Dir => Lab.Ruta("juntos"); static string Motor_ => Path.Combine(Dir, "dumbpipe.exe"); static bool Local => Environment.GetEnvironmentVariable("EXE_MAN_LOCAL") == "1"; static bool mirado; static readonly SemaphoreSlim uno = new SemaphoreSlim(1);
        static async Task Preparar()
        {
            await uno.WaitAsync().ConfigureAwait(false); try
            {
                if (File.Exists(Motor_) && !mirado && Almacen.Sha256(File.ReadAllBytes(Motor_)) != ShaExe) File.Delete(Motor_); if (File.Exists(Motor_)) { mirado = true; return; }
                var z = Path.Combine(Dir, "dumbpipe.zip"); await Piezas.Bajar(Url, ShaZip, z).ConfigureAwait(false); using (var a = System.IO.Compression.ZipFile.OpenRead(z)) using (var s = a.Entries.First(x => x.Name == "dumbpipe.exe").Open()) using (var f = File.Create(Motor_ + ".parte")) s.CopyTo(f); File.Delete(z);
                if (Almacen.Sha256(File.ReadAllBytes(Motor_ + ".parte")) != ShaExe) throw new Exception("el programa ha llegado mal. Prueba otra vez."); File.Move(Motor_ + ".parte", Motor_); mirado = true;
            }
            finally { uno.Release(); }
        }
        Process Arranca(Action<string> linea, params string[] args)
        {
            if (Local) args = args.Take(1).Concat(new[] { "--ipv4-addr", "127.0.0.1:0", "--ipv6-addr", "[::1]:0" }).Concat(args.Skip(1)).ToArray();
            var i = new ProcessStartInfo(Motor_, Util.Args(args)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true, RedirectStandardInput = true, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = Dir }; i.EnvironmentVariables["IROH_SECRET"] = secreto;   // la misma identidad si hay que volver a abrirlo: el código sigue valiendo
            var p = Process.Start(i); Cerebro.Job(p); p.OutputDataReceived += (s, e) => { }; p.ErrorDataReceived += (s, e) => { if (e.Data != null) try { linea(e.Data); } catch { } }; p.BeginErrorReadLine(); p.BeginOutputReadLine(); return p;
        }

        // ---------- el código ----------
        public static string HazCodigo(string ticket, byte[] clave, string nombre) { var t = Mandar.De32(ticket.Substring(8)); return "c00lver-" + Convert.ToBase64String(new[] { (byte)1, (byte)(t.Length >> 8), (byte)t.Length }.Concat(t).Concat(clave).Concat(Encoding.UTF8.GetBytes(Limpio(nombre, 80))).ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
        public static (string ticket, byte[] clave, string nombre)? LeeCodigo(string c)
        {
            try { var m = Regex.Match(c ?? "", @"c00lver-([A-Za-z0-9_-]{60,1500})"); if (!m.Success) return null; var s = m.Groups[1].Value.Replace('-', '+').Replace('_', '/'); var b = Convert.FromBase64String(s.PadRight((s.Length + 3) / 4 * 4, '=')); int n = b[1] << 8 | b[2]; if (b[0] != 1 || n < 32 || n + 19 > b.Length) return null; return ("endpoint" + Mandar.A32De(b.Skip(3).Take(n).ToArray()), b.Skip(3 + n).Take(16).ToArray(), Limpio(Encoding.UTF8.GetString(b, 19 + n, b.Length - 19 - n), 80)); }
            catch { return null; }
        }
        public static string Limpio(string t, int max) { t = new string((t ?? "").Where(x => !char.IsControl(x) && char.GetUnicodeCategory(x) != System.Globalization.UnicodeCategory.Format && x != '\u2028' && x != '\u2029').ToArray()).Trim(); return t.Length > max ? t.Substring(0, max).TrimEnd('\uD83D', '\uD83C', '\uD83E') : t; }

        // ---------- lo que se sabe ----------
        /// Estado: eligiendo, preparando, lista o cerrado
        public class Persona { public int Id; public string Nombre = "", Estado = "eligiendo", Huella = ""; public double Dur; public bool Casa; internal Cable C; }
        public class Peli { public string Nombre = "", Huella = ""; public double Dur; }
        public readonly bool Casa; public string Codigo { get; private set; } = ""; /* abriendo, dentro, buscando, fuera */ public string Estado { get; private set; } = "abriendo"; public string Fallo { get; private set; } = ""; public int Yo { get; private set; }
        public string Nombre { get; } public Peli La { get; private set; } = new Peli(); public bool Todos { get; private set; } = true; List<Persona> gente = new List<Persona>(); public List<Persona> Gente { get { lock (llave) return gente.ToList(); } }
        /// cambia la gente, el vídeo o la conexión · alguien ha pausado, seguido o saltado (quién y qué) · una carita (quién y cuál)
        public event Action Cambia, Mueve; public event Action<string> Dice; public event Action<string, int> Cara;
        public const int Caras = 6; readonly object llave = new object(); readonly string secreto; byte[] clave; string ticket = ""; Process motor; TcpListener oye; Cable mio; readonly CancellationTokenSource fin = new CancellationTokenSource(); int ids; int puerto;
        static readonly Stopwatch sw = Stopwatch.StartNew(); static double Reloj => sw.Elapsed.TotalMilliseconds;
        bool toca; double en, h, desfase, mejor = double.MaxValue, cuandoMejor; public bool Cuadrado { get; private set; } public double Tarda => mejor == double.MaxValue ? 0 : mejor;
        double HoraCasa => Reloj + desfase;
        /// por dónde tiene que ir AHORA. falta = milisegundos hasta que arranque
        public (bool toca, double pos, double falta) Ahora() { lock (llave) { if (!toca) return (false, en, 0); double d = HoraCasa - h; double p = d < 0 ? en : en + d / 1000; if (La.Dur > 0 && p >= La.Dur) return (false, La.Dur, 0); return (true, p, Math.Max(0, -d)); } }

        Sala(bool casa, string nombre) { Casa = casa; Nombre = Limpio(nombre, 24); if (Nombre == "") Nombre = casa ? "Quien invita" : "Alguien"; var b = new byte[32]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); secreto = BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
        void Avisa(Action a) { try { a?.Invoke(); } catch (Exception ex) { App.Log("juntos", ex); } }
        void Cae(string por) { if (Estado == "fuera") return; Fallo = por; Estado = "fuera"; Cierra(); Avisa(Cambia); }
        public void Salir() { if (Estado == "fuera") return; Estado = "fuera"; if (Casa) Reparte(new { t = "fin" }); else mio?.Di(new { t = "adios" }); Task.Delay(150).ContinueWith(_ => Cierra()); Avisa(Cambia); }
        public void SalirYa() { Estado = "fuera"; Cierra(); }
        void Cierra() { fin.Cancel(); try { oye?.Stop(); } catch { } foreach (var p in Gente) p.C?.Cerrar(); mio?.Cerrar(); try { if (motor != null && !motor.HasExited) motor.Kill(); } catch { } }

        // ---------- la casa ----------
        public static Sala Crea(string nombre, Peli p)
        {
            var s = new Sala(true, nombre) { La = p }; s.Yo = s.ids++; s.gente.Add(new Persona { Id = s.Yo, Nombre = s.Nombre, Casa = true }); s.Cuadrado = true; s.clave = new byte[16]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(s.clave); _ = s.Abre(); return s;
        }
        async Task Abre()
        {
            try
            {
                await Preparar().ConfigureAwait(false); oye = new TcpListener(IPAddress.Loopback, 0); oye.Start(); puerto = ((IPEndPoint)oye.LocalEndpoint).Port; _ = Acepta(); bool sinRed = false;
                for (int vez = 0; !fin.IsCancellationRequested; vez++)
                {
                    int t0 = App.Ahora; motor = Arranca(l => { if (l.Contains("Failed to connect to the home relay")) sinRed = true; var m = Regex.Match(l, @"connect-tcp (endpoint[a-z2-7]+)"); if (m.Success && (ticket == "" || m.Groups[1].Value.Length < ticket.Length) && Codigo == "") { if (ticket == "") { ticket = m.Groups[1].Value; return; } ticket = m.Groups[1].Value; if (sinRed) { Cae("No consigo conectar con internet. Prueba otra vez en un momento."); return; } Codigo = HazCodigo(ticket, clave, La.Nombre); Estado = "dentro"; Avisa(Cambia); } }, "listen-tcp", "-v", "--host", "127.0.0.1:" + puerto);
                    var p = motor; await Task.Run(() => p.WaitForExit()).ConfigureAwait(false); if (fin.IsCancellationRequested) return; if (Codigo == "" || App.Ahora - t0 < 3000 && vez > 3) { Cae("El programa que os une se ha cerrado. Prueba otra vez."); return; } await Task.Delay(1000).ConfigureAwait(false);
                }
            }
            catch (Exception ex) { if (!fin.IsCancellationRequested) { App.Log("juntos abrir", ex); Cae("No he podido abrir la sala: " + Web.Explicar(ex)); } }
        }
        async Task Acepta() { try { while (!fin.IsCancellationRequested) { var c = await oye.AcceptTcpClientAsync().ConfigureAwait(false); _ = Atiende(new Cable(c)); } } catch { } }
        async Task Atiende(Cable c)
        {
            Persona p = null; try
            {
                var m = await c.Lee(8000).ConfigureAwait(false); if (m == null || S(m, "t") != "hola" || !Igual(S(m, "k"), Convert.ToBase64String(clave))) return;
                lock (llave) { if (gente.Count >= 13) { c.Di(new { t = "lleno" }); p = null; } else { var n = Limpio(S(m, "n"), 24); if (n == "") n = "Alguien"; var b = n; for (int i = 2; gente.Any(x => x.Nombre == n); i++) n = b + " " + i; p = new Persona { Id = ids++, Nombre = n, C = c }; gente.Add(p); } }
                if (p == null) { await Task.Delay(500).ConfigureAwait(false); return; } c.Di(new { t = "eres", id = p.Id }); DiSala(); c.Di(ElEstado("", "")); Dicho(p.Nombre + " ha entrado"); int seg = 0, van = 0;
                while ((m = await c.Lee(20000).ConfigureAwait(false)) != null)
                {
                    int s = App.Ahora / 1000; if (s != seg) { seg = s; van = 0; } if (++van > 40) break;
                    switch (S(m, "t"))
                    {
                        case "ping": c.Di(new { t = "pong", c = D.Num(D.Get(m, "c")), h = Reloj }); break;
                        case "pon": if (Todos) Pon(p, S(m, "que"), D.Num(D.Get(m, "en"))); break;
                        case "soy": var e = S(m, "e"); if (e != "eligiendo" && e != "preparando" && e != "lista" && e != "cerrado") break; p.Estado = e; p.Huella = Limpio(S(m, "h"), 80); p.Dur = Tope(D.Num(D.Get(m, "d"))); DiSala(); break;
                        case "cara": Carita(p, D.Int(D.Get(m, "c"), -1)); break;
                        case "adios": return;
                    }
                }
            }
            catch (Exception ex) { if (!(ex is IOException || ex is ObjectDisposedException || ex is SocketException)) App.Log("juntos amigo", ex); }
            finally { c.Cerrar(); if (p != null) { bool estaba; lock (llave) estaba = gente.Remove(p); if (estaba && !fin.IsCancellationRequested) { DiSala(); Dicho(p.Nombre + " se ha ido"); } } }
        }
        static bool Igual(string a, string b) { int d = a.Length ^ b.Length; for (int i = 0; i < a.Length && i < b.Length; i++) d |= a[i] ^ b[i]; return d == 0; }
        static string S(Dictionary<string, object> d, string k) => D.Get(d, k) as string ?? ""; static double Tope(double x) => double.IsNaN(x) || double.IsInfinity(x) ? 0 : Math.Max(0, Math.Min(864000, x));
        void Reparte(object o) { foreach (var p in Gente) p.C?.Di(o); }
        void DiSala() { object o; lock (llave) o = new { t = "sala", todos = Todos, peli = new { n = La.Nombre, h = La.Huella, d = La.Dur }, gente = gente.Select(p => new { id = p.Id, n = p.Nombre, e = p.Estado, h = p.Huella, d = p.Dur, casa = p.Casa }).ToArray() }; Reparte(o); Avisa(Cambia); }
        object ElEstado(string quien, string que) { lock (llave) return new { t = "est", toca, en, h, quien, que }; }
        void Dicho(string t) { Reparte(new { t = "dice", x = t }); try { Dice?.Invoke(t); } catch (Exception ex) { App.Log("juntos", ex); } }
        void Pon(Persona p, string que, double pos)
        {
            pos = Tope(pos); lock (llave) { if (La.Dur > 0) pos = Math.Min(pos, La.Dur); if (que == "sigue") { if (La.Dur > 0 && pos > La.Dur - 0.5) pos = 0; toca = true; } else if (que == "pausa") toca = false; else if (que != "salta") return; en = pos; h = Reloj + (toca ? 250 : 0); }   // 250 ms de margen: que a todos les dé tiempo a enterarse y arranquen a la vez
            Reparte(ElEstado(p.Nombre, que)); Avisa(Mueve); Dicho(p.Nombre + (que == "sigue" ? " le ha dado a seguir" : que == "pausa" ? " ha pausado" : " ha saltado a " + Util.Reloj(pos)));
        }
        void Carita(Persona p, int c) { if (c < 0 || c >= Caras) return; Reparte(new { t = "cara", c, n = p.Nombre }); try { Cara?.Invoke(p.Nombre, c); } catch { } }
        public void PonTodos(bool si) { if (!Casa) return; Todos = si; DiSala(); }
        public void OtraPeli(Peli p) { if (!Casa) return; lock (llave) { La = p; toca = false; en = 0; h = Reloj; foreach (var g in gente) { g.Estado = "eligiendo"; g.Huella = ""; g.Dur = 0; } } if (ticket != "") Codigo = HazCodigo(ticket, clave, p.Nombre); DiSala(); Reparte(ElEstado("", "")); Avisa(Mueve); }

        // ---------- lo que hace cada uno ----------
        Persona Mia { get { lock (llave) return gente.FirstOrDefault(p => p.Id == Yo); } }
        public bool PuedoMandar => Casa || Todos;
        /// que = sigue, pausa o salta
        public void Pide(string que, double pos) { if (Casa) Pon(Mia, que, pos); else if (Todos) mio?.Di(new { t = "pon", que, en = pos }); }
        public void PonCara(int c) { if (Casa) Carita(Mia, c); else mio?.Di(new { t = "cara", c }); }
        string miEstado = "eligiendo", miHuella = ""; double miDur;
        public void Soy(string estado, string huella, double dur) { miEstado = estado; miHuella = huella; miDur = dur; if (Casa) { var p = Mia; p.Estado = estado; p.Huella = huella; p.Dur = dur; DiSala(); } else mio?.Di(new { t = "soy", e = estado, h = huella, d = dur }); }
        /// ¿el suyo es el mismo que el de la casa? "" = todavía no se sabe
        public string Cuadra(Persona p) => p.Huella == "" || La.Dur <= 0 ? "" : p.Huella == La.Huella ? "igual" : Math.Abs(p.Dur - La.Dur) <= 1.5 ? "parece" : "otro";

        // ---------- el amigo ----------
        public static Sala Entra(string codigo, string nombre) { var c = LeeCodigo(codigo); if (c == null) throw new Web.Error(0, "eso no es un código para ver juntos. Pídele que lo copie entero."); var s = new Sala(false, nombre) { clave = c.Value.clave, ticket = c.Value.ticket, Codigo = codigo, La = new Peli { Nombre = c.Value.nombre }, Estado = "buscando" }; _ = s.Va(); return s; }
        async Task Va()
        {
            try
            {
                await Preparar().ConfigureAwait(false); bool dentro = false; int desde = App.Ahora; while (!fin.IsCancellationRequested)
                {
                    if (motor == null || motor.HasExited) { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); puerto = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); motor = Arranca(x => { }, "connect-tcp", "--addr", "127.0.0.1:" + puerto, ticket); }
                    Cable c = null; try { var t = new TcpClient(AddressFamily.InterNetwork); await t.ConnectAsync(IPAddress.Loopback, puerto).ConfigureAwait(false); c = new Cable(t); c.Di(new { t = "hola", k = Convert.ToBase64String(clave), n = Nombre, v = 1 }); var m = await c.Lee(15000).ConfigureAwait(false); if (m != null && S(m, "t") == "lleno") { Cae("La sala está llena."); return; } if (m != null && S(m, "t") == "eres") { Yo = D.Int(D.Get(m, "id")); mio = c; dentro = true; Estado = "dentro"; mejor = double.MaxValue; Avisa(Cambia); Soy(miEstado, miHuella, miDur); _ = Pings(c); await Escucha(c).ConfigureAwait(false); desde = App.Ahora; } }
                    catch (Exception ex) { if (!(ex is IOException || ex is SocketException || ex is ObjectDisposedException)) App.Log("juntos entrar", ex); }
                    finally { c?.Cerrar(); mio = null; }
                    if (fin.IsCancellationRequested) return; if (dentro && Estado == "dentro") { Estado = "buscando"; lock (llave) { if (toca) { double d = HoraCasa - h; en += Math.Max(0, d) / 1000; toca = false; } } Avisa(Mueve); Avisa(Cambia); }
                    if (App.Ahora - desde > (dentro ? 120000 : 45000)) { Cae(dentro ? "Se ha perdido la conexión con la sala." : "No encuentro la sala. Tu amigo tiene que tener su c00lgui abierto y la sala puesta."); return; } await Task.Delay(1000).ConfigureAwait(false);
                }
            }
            catch (Exception ex) { if (!fin.IsCancellationRequested) { App.Log("juntos entrar", ex); Cae("No he podido entrar: " + Web.Explicar(ex)); } }
        }
        async Task Pings(Cable c) { for (int i = 0; c.Vivo && !fin.IsCancellationRequested; i++) { c.Di(new { t = "ping", c = Reloj }); await Task.Delay(i < 8 ? 150 : 2000).ConfigureAwait(false); } }
        async Task Escucha(Cable c)
        {
            Dictionary<string, object> m; while ((m = await c.Lee(12000).ConfigureAwait(false)) != null)
                switch (S(m, "t"))
                {
                    case "pong":   // la diferencia de reloj, con el ping más rápido (el que menos engaña). Cada minuto se empieza de nuevo: los relojes de dos PC no van del todo iguales
                        { double yo = Reloj, ida = yo - D.Num(D.Get(m, "c")), su = D.Num(D.Get(m, "h")); if (ida < 0 || ida > 20000 || double.IsNaN(su) || double.IsInfinity(su)) break; bool mueve = false; lock (llave) if (ida < mejor || yo - cuandoMejor > 60000) { double nuevo = su + ida / 2 - yo; mueve = !Cuadrado || Math.Abs(nuevo - desfase) > 15; desfase = nuevo; mejor = ida; cuandoMejor = yo; Cuadrado = true; } if (mueve) Avisa(Mueve); break; }
                    case "est": lock (llave) { toca = D.Get(m, "toca") is bool b && b; en = Tope(D.Num(D.Get(m, "en"))); h = D.Num(D.Get(m, "h")); if (double.IsNaN(h) || double.IsInfinity(h)) h = 0; } Avisa(Mueve); break;
                    case "sala":
                        var pe = D.Dic(D.Get(m, "peli")); var np = new Peli { Nombre = Limpio(S(pe, "n"), 80), Huella = Limpio(S(pe, "h"), 80), Dur = Tope(D.Num(D.Get(pe, "d"))) };
                        lock (llave) { La = np; Todos = !(D.Get(m, "todos") is bool q) || q; gente = D.Arr(D.Get(m, "gente")).Take(13).Select(D.Dic).Where(x => x != null).Select(x => new Persona { Id = D.Int(D.Get(x, "id")), Nombre = Limpio(S(x, "n"), 24), Estado = Limpio(S(x, "e"), 12), Huella = Limpio(S(x, "h"), 80), Dur = Tope(D.Num(D.Get(x, "d"))), Casa = D.Get(x, "casa") is bool w && w }).ToList(); } Avisa(Cambia); break;
                    case "dice": { var x = Limpio(S(m, "x"), 90); try { Dice?.Invoke(x); } catch (Exception ex) { App.Log("juntos", ex); } break; }
                    case "cara": { int k = D.Int(D.Get(m, "c"), -1); if (k >= 0 && k < Caras) try { Cara?.Invoke(Limpio(S(m, "n"), 24), k); } catch { } break; }
                    case "fin": Cae("Han cerrado la sala."); return;
                }
        }

        /// un renglón de JSON por mensaje, de 6000 letras como mucho
        internal class Cable
        {
            readonly TcpClient t; readonly NetworkStream s; readonly byte[] b = new byte[8192]; int n, i; readonly MemoryStream reng = new MemoryStream(); Task cola = Task.FromResult(0); int pend; public bool Vivo { get; private set; } = true;
            public Cable(TcpClient c) { t = c; t.NoDelay = true; s = c.GetStream(); }
            public async Task<Dictionary<string, object>> Lee(int ms)
            {
                while (true)
                {
                    while (i < n) { byte c = b[i++]; if (c == 10) { var x = Encoding.UTF8.GetString(reng.ToArray()); reng.SetLength(0); if (x == "") continue; try { return new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 6000, RecursionLimit = 6 }.DeserializeObject(x) as Dictionary<string, object>; } catch { return null; } } reng.WriteByte(c); if (reng.Length > 6000) return null; }
                    var r = s.ReadAsync(b, 0, b.Length); if (await Task.WhenAny(r, Task.Delay(ms)).ConfigureAwait(false) != r) { _ = r.ContinueWith(z => z.Exception, TaskContinuationOptions.OnlyOnFaulted); return null; } n = await r.ConfigureAwait(false); i = 0; if (n == 0) return null;
                }
            }
            /// a la cola: quien va lento no frena a los demás; si se le juntan 200, fuera
            public void Di(object o) { if (!Vivo) return; var d = Encoding.UTF8.GetBytes(Web.Js.Serialize(o) + "\n"); lock (reng_) { if (++pend > 200) { Cerrar(); return; } cola = cola.ContinueWith(async _ => { try { if (Vivo) await s.WriteAsync(d, 0, d.Length).ConfigureAwait(false); } catch { Cerrar(); } finally { Interlocked.Decrement(ref pend); } }, TaskScheduler.Default).Unwrap(); } }
            readonly object reng_ = new object(); public void Cerrar() { Vivo = false; try { t.Close(); } catch { } }
        }
    }
}
