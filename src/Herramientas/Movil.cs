// =====================================================================
//  EL MÓVIL COMO MANDO (27/12/2026, lo eligió el usuario; botón c00lgui:movil). c00lgui sirve UNA página en la red de casa; el móvil lee el QR y salen los botones. Sin instalar nada en el móvil ni pasar por internet.
//  SEGURIDAD (no quitar): apagado de serie y se apaga al cerrar c00lgui; solo contesta a direcciones de casa (Casa) y a quien trae la clave de la dirección (16 letras al azar; CAMBIAR LA CLAVE echa a todos); solo sabe hacer lo de Botones (lista cerrada: nada de borrar, abrir archivos ni escribir; pasar archivos va aparte, con su propio interruptor: MovilPasar.cs). Va sin cifrar (http): por eso no enseña nada delicado.
//  Al encenderlo la primera vez Windows pregunta si deja usar la red. Un botón nuevo = una línea en Botones. Pruebas: EXE_MOV_LOCAL=1 (solo 127.0.0.1).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Movil
    {
        public class Datos { public string Clave = ""; public List<string> Fuera = new List<string>(); public string Red = ""; public List<string> Callados = new List<string>(); public bool Visto, Pasar; } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("movil.json"); static void Guardar() => Almacen.Guardar("movil.json", D_);
        class Boton { public string Id, Icono, Nombre; public Func<bool> Si; public Action Hacer; public bool Medio; }
        static readonly Boton[] Botones =
        {
            new Boton { Id = "antes", Icono = "⏮", Nombre = "Anterior", Medio = true, Hacer = () => Musica_(-1) }, new Boton { Id = "pausa", Icono = "⏯", Nombre = "Pausa", Medio = true, Hacer = () => Musica_(0) }, new Boton { Id = "otra", Icono = "⏭", Nombre = "Siguiente", Medio = true, Hacer = () => Musica_(1) },
            new Boton { Id = "clip", Icono = "🎬", Nombre = "¡Clipéalo!", Hacer = () => { if (!App.Aj.ClipActivo) { Di("Los clips están apagados. Enciéndelos en el PC."); return; } _ = Clip(); } },
            new Boton { Id = "micro", Icono = "🎙️", Nombre = "Silenciar el micro", Si = () => MicroMudo, Hacer = () => { bool m = !MicroMudo; if (MicroPon(m)) Di(m ? "Micro silenciado: no te oye nadie" : "Micro encendido"); else Di("No encuentro el micro"); } },
            new Boton { Id = "voz", Icono = "🗣️", Nombre = "Cambiar mi voz", Si = () => VozViva.Viva && !VozViva.Normal, Hacer = () => { if (!VozViva.Viva) { Di("Enciende antes «Tu voz en directo» en el PC."); return; } VozViva.Alternar(); } },
            new Boton { Id = "mudo", Icono = "🔇", Nombre = "Silenciar el PC", Si = () => VolumenPc.Mudo, Hacer = () => Tecla(0xAD) },
            new Boton { Id = "letra", Icono = "🎤", Nombre = "Letra flotante", Si = () => App.Aj.LetActivo, Hacer = Letra.Alternar }, new Boton { Id = "fps", Icono = "📊", Nombre = "FPS", Si = () => App.Aj.FpsActivo, Hacer = Fps.Alternar },
            new Boton { Id = "brillo", Icono = "🌙", Nombre = "Día / noche", Si = () => Brillo.D_.Noche, Hacer = Brillo.Alternar },
        };
        static async Task Clip() { Di("Guardando el clip…"); try { Di(await Clips.Guardar() != null ? "Clip guardado" : "No se ha podido guardar el clip"); } catch (Exception ex) { App.Log("móvil: clip", ex); Di("No se ha podido guardar el clip"); } }
        static bool mia;   // lo último que ha sonado era de c00lgui
        static void Musica_(int d) { if (Musica.Sonando) mia = true; else if (sonando != null) mia = false; if (!mia) { Tecla(d == 0 ? 0xB3 : d > 0 ? 0xB0 : 0xB1); return; } if (d != 0) _ = Musica.Otra(d); else if (Musica.Sonando) Musica.Pausa(); else _ = Musica.Seguir(); }
        public static readonly List<string> Hecho = new List<string>(); static void Tecla(int k) { if (Lab.Prueba) { Hecho.Add("tecla " + k.ToString("X")); return; } keybd_event((byte)k, 0, 1, IntPtr.Zero); keybd_event((byte)k, 0, 3, IntPtr.Zero); }
        static async Task Suena_(string id) { if (id == "parar") { Botonera.Callar(); return; } try { await Botonera.Tocar(id); } catch (Exception ex) { Di("No he podido: " + Web.Explicar(ex)); } } static string aviso = ""; static int avisoT; static void Di(string t) { aviso = t; avisoT = App.Ahora; }

        // ---------- el servidor ----------
        static TcpListener oye; static CancellationTokenSource fin; public static int Puerto; static MediosWin.Cosa sonando; static readonly Dictionary<string, int> quien = new Dictionary<string, int>(); static readonly SemaphoreSlim hueco = new SemaphoreSlim(12); static bool Local => Environment.GetEnvironmentVariable("EXE_MOV_LOCAL") == "1"; public static bool Encendido => oye != null;
        static string Nueva() { const string a = "abcdefghjkmnpqrstuvwxyz23456789"; var b = new byte[16]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return new string(b.Select(x => a[x % a.Length]).ToArray()); }
        public static void Encender()
        {
            if (Encendido) return; if (D_.Clave.Length != 16) { D_.Clave = Nueva(); Guardar(); } Exception mal = null; for (int p = 47820; p < 47830; p++) try { var l = new TcpListener(Local ? IPAddress.Loopback : IPAddress.Any, p); l.Start(); oye = l; Puerto = p; break; } catch (SocketException ex) { mal = ex; } if (oye == null) { App.Log("móvil", mal); V.Di("Windows no me deja usar la red.", true); return; } fin = new CancellationTokenSource(); _ = Escucha(oye, fin.Token); _ = Oido(fin.Token); D_.Visto = true; Guardar(); reloj.Start(); V.Construir();
        }
        public static void Apagar() { try { fin?.Cancel(); oye?.Stop(); } catch { } oye = null; reloj.Stop(); if (!Lab.Prueba && D_.Callados.Count > 0) MicroPon(false); lock (quien) quien.Clear(); V.Construir(); }
        static async Task Oido(CancellationToken ct) { while (!ct.IsCancellationRequested) { try { bool hay; lock (quien) hay = quien.Values.Any(t => App.Ahora - t < 6000); if (hay) sonando = await Task.Run(() => MediosWin.Mirar()); await Task.Delay(1500, ct); } catch (OperationCanceledException) { return; } catch (Exception ex) { App.Log("móvil: qué suena", ex); return; } } }
        static async Task Escucha(TcpListener l, CancellationToken ct) { while (!ct.IsCancellationRequested) { TcpClient c; try { c = await l.AcceptTcpClientAsync().ConfigureAwait(false); } catch { return; } if (!hueco.Wait(0)) { c.Close(); continue; } _ = Task.Run(async () => { try { await Atiende(c); } catch { } finally { c.Close(); hueco.Release(); } }); } }
        public static bool Casa(IPAddress i) { if (i.IsIPv4MappedToIPv6) i = i.MapToIPv4(); if (IPAddress.IsLoopback(i)) return true; var b = i.GetAddressBytes(); return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 && b[1] == 254); }
        static async Task Atiende(TcpClient c)
        {
            var ip = ((IPEndPoint)c.Client.RemoteEndPoint).Address; if (!Casa(ip)) return; using (var s = c.GetStream())
            {
                var b = new byte[8192]; int n = 0; string cab = null; byte[] ya = null; string[] con = null; using (var corta = new System.Threading.Timer(_ => { try { c.Close(); } catch { } }, null, 5000, -1)) { while (n < b.Length) { int k = await s.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k == 0) return; n += k; var t = Encoding.ASCII.GetString(b, 0, n); int fc = t.IndexOf("\r\n\r\n"); if (fc >= 0) { cab = t.Substring(0, fc + 4); ya = new byte[n - fc - 4]; Array.Copy(b, fc + 4, ya, 0, ya.Length); break; } } if (cab == null) return; var li = cab.Substring(0, cab.IndexOf('\r')).Split(' '); if (li.Length < 3) return; var ps = li[1].Split('?')[0].Trim('/').Split('/');
                    if (ps.Length == 0 || !Igual(ps[0], D_.Clave)) { await Task.Delay(400).ConfigureAwait(false); await Da(s, 404, "text/plain", "No"); return; } lock (quien) quien[ip.ToString()] = App.Ahora;
                    if (Pasa && ps.Length == 3 && (li[0] == "POST" && (ps[1] == "sube" || ps[1] == "texto" && (ps[2] == "copiar" || ps[2] == "decir")) || li[0] == "GET" && ps[1] == "baja")) con = ps; else {
                    if (li[0] == "GET" && ps.Length == 1) { await Da(s, 200, "text/html", Pagina()); return; } if (li[0] == "GET" && ps.Length == 2 && ps[1] == "e") { await Da(s, 200, "application/json", await EnVentana(Estado)); return; }
                    if (li[0] == "POST" && ps.Length == 3 && ps[1] == "x") { var q = ps[2]; await EnVentana(() => { Pulsa(q); return ""; }); await Da(s, 200, "application/json", await EnVentana(Estado)); return; } await Da(s, 404, "text/plain", "No"); } }
                if (con != null) { if (con[1] == "baja") await Baja(c, s, con[2]); else await Recibe(c, s, cab, ya, con[1], Uri.UnescapeDataString(con[2])); }
            }
        }
        static bool Igual(string a, string b) { if (a.Length != b.Length) return false; int d = 0; for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i]; return d == 0; }
        static async Task Da(NetworkStream s, int cod, string tipo, string t) { var c = Encoding.UTF8.GetBytes(t); var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + cod + " x\r\nContent-Type: " + tipo + "; charset=utf-8\r\nContent-Length: " + c.Length + "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n"); await s.WriteAsync(h, 0, h.Length).ConfigureAwait(false); await s.WriteAsync(c, 0, c.Length).ConfigureAwait(false); await s.FlushAsync().ConfigureAwait(false); }
        static Task<string> EnVentana(Func<string> f) { var t = new TaskCompletionSource<string>(); var p = App.Panel; if (p == null || p.IsDisposed || !p.IsHandleCreated) return Task.FromResult("{}"); p.BeginInvoke((Action)(() => { try { t.SetResult(f()); } catch (Exception ex) { App.Log("móvil", ex); t.TrySetResult("{}"); } })); return t.Task; }
        static void Pulsa(string q) { if (q.StartsWith("son-")) { if (Lab.Todo && !D_.Fuera.Contains("sonidos")) { if (Lab.Prueba) Hecho.Add(q); _ = Suena_(q.Substring(4)); } return; } if (q.StartsWith("vol-") && int.TryParse(q.Substring(4), out var v)) { if (Lab.Prueba) Hecho.Add("vol " + v); else VolumenPc.Valor = v; return; } var b = Botones.FirstOrDefault(x => x.Id == q); if (b == null || D_.Fuera.Contains(q)) return; if (Lab.Prueba && b.Hacer != null && !b.Medio) { Hecho.Add(q); return; } b.Hacer(); }
        static string Estado() { var c = Letra.Ahora(); string ti = Musica.Sonando && c != null ? c.Titulo : sonando?.Titulo ?? "", ar = Musica.Sonando && c != null ? c.Artista : sonando?.Artista ?? ""; return Web.Js.Serialize(new Dictionary<string, object> { ["t"] = ti, ["a"] = ar, ["v"] = Lab.Prueba ? 40 : VolumenPc.Valor, ["f"] = ParaMovil(), ["d"] = App.Ahora - avisoT < 4000 ? aviso : "", ["s"] = Botones.Where(b => b.Si != null && Seguro(b.Si)).Select(b => b.Id).Concat(Lab.Todo ? Botonera.D_.Sons.Where(x => Botonera.Suena(x.Id)).Select(x => "son-" + x.Id) : new string[0]).ToArray() }); } static bool Seguro(Func<bool> f) { try { return f(); } catch { return false; } }
        static string Pagina()
        {
            string Hx(Color c) => "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); string B(Boton b) => "<button data-q='" + b.Id + "'><i>" + b.Icono + "</i>" + b.Nombre + "</button>"; var r = Botones.Where(b => !b.Medio && !D_.Fuera.Contains(b.Id)); return Html.Replace("%F%", Hx(Tema.F)).Replace("%A%", Hx(Tema.TC(255))).Replace("%B%", Hx(Tema.Subir(Tema.F, 28))).Replace("%MEDIO%", D_.Fuera.Contains("pausa") ? "" : "<div id=m>" + string.Concat(Botones.Where(b => b.Medio).Select(b => "<button data-q='" + b.Id + "' aria-label='" + b.Nombre + "'>" + b.Icono + "</button>")) + "</div>").Replace("%BOTONES%", string.Concat(r.Select(B))).Replace("%SONIDOS%", !Lab.Todo || D_.Fuera.Contains("sonidos") || Botonera.D_.Sons.Count == 0 ? "" : "<h2>Sonidos</h2><div id=s>" + string.Concat(Botonera.D_.Sons.Select(x => "<button data-q='son-" + x.Id + "'>" + WebUtility.HtmlEncode(x.Nombre) + "</button>")) + "<button data-q=son-parar>⏹ Parar</button></div>").Replace("%PASAR%", PaginaPasar()).Replace("%JSPASAR%", JsPasar);
        }
        const string Html = @"<!DOCTYPE html><html lang=es><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1,viewport-fit=cover'><meta name=theme-color content='%F%'><title>c00lgui</title><style>
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}body{margin:0;background:%F%;color:#fff;font:16px system-ui,sans-serif;padding:max(16px,env(safe-area-inset-top)) 16px 24px;min-height:100vh;user-select:none;-webkit-user-select:none;touch-action:manipulation}
h1{font-size:22px;margin:0 0 14px;color:%A%}#c{min-height:48px;margin-bottom:12px}#t{font-weight:700;font-size:18px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}#a{opacity:.7;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
button{border:2px solid transparent;border-radius:16px;background:%B%;color:#fff;font:600 15px system-ui,sans-serif;padding:14px 8px}button:active{transform:scale(.96);border-color:%A%}button.si{border-color:%A%}
#m{display:grid;grid-template-columns:repeat(3,1fr);gap:10px;margin-bottom:16px}#m button{font-size:28px;padding:14px 0}#g{display:grid;grid-template-columns:repeat(auto-fill,minmax(140px,1fr));gap:10px}#g button{min-height:96px}h2{font-size:17px;margin:22px 0 10px;color:%A%}#s{display:grid;grid-template-columns:repeat(auto-fill,minmax(100px,1fr));gap:8px}#s button{min-height:64px;overflow:hidden;overflow-wrap:anywhere}#g i{display:block;font-style:normal;font-size:30px;margin-bottom:6px}
.b{display:block;border-radius:16px;background:%B%;color:#fff;font:600 15px system-ui,sans-serif;padding:18px 12px;text-align:center;text-decoration:none;margin:0 0 10px;overflow-wrap:anywhere}.b:active{outline:2px solid %A%}#p{min-height:22px;margin-bottom:8px;overflow-wrap:anywhere}textarea{width:100%;border:2px solid %B%;border-radius:14px;background:#0006;color:#fff;font:16px system-ui,sans-serif;padding:12px;user-select:text;-webkit-user-select:text}textarea:focus{outline:0;border-color:%A%}.dos{display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:8px}
label:not(.b){display:flex;align-items:center;gap:12px;margin:0 0 18px;font-weight:600}input{flex:1;height:36px;accent-color:%A%}#d{position:fixed;left:16px;right:16px;bottom:20px;text-align:center;background:#000d;border-radius:14px;padding:14px;opacity:0;transition:opacity .2s;pointer-events:none}#d.v{opacity:1}#x{color:#ffc85a;min-height:20px;margin-bottom:6px}</style>
<h1>c00lgui</h1><div id=x role=status></div><div id=c><div id=t></div><div id=a></div></div>%MEDIO%<label>Volumen <input id=v type=range min=0 max=100 aria-label=Volumen></label><div id=g>%BOTONES%</div>%SONIDOS%%PASAR%<div id=d role=status></div><script>
const $=i=>document.getElementById(i),b=location.pathname.replace(/\/$/,'');let toca=0,manda=0;
function pinta(e){$('t').textContent=e.t||'No suena nada';$('a').textContent=e.a||'';if(Date.now()-toca>1500)$('v').value=e.v;$('d').textContent=e.d||$('d').textContent;$('d').classList.toggle('v',!!e.d);document.querySelectorAll('[data-q]').forEach(x=>x.classList.toggle('si',(e.s||[]).includes(x.dataset.q)));$('x').textContent='';archivos(e.f||[])}
async function pide(u,o){try{const r=await fetch(b+u,o);if(!r.ok)throw 0;pinta(await r.json())}catch(e){$('x').textContent='No encuentro el PC. ¿Está c00lgui abierto y el mando encendido?'}}
document.querySelectorAll('[data-q]').forEach(x=>x.onclick=()=>{navigator.vibrate&&navigator.vibrate(15);pide('/x/'+x.dataset.q,{method:'POST'})});
$('v').oninput=()=>{toca=Date.now();if(manda)return;manda=setTimeout(()=>{manda=0;pide('/x/vol-'+$('v').value,{method:'POST'})},120)};
setInterval(()=>{if(!document.hidden)pide('/e')},1500);%JSPASAR%
pide('/e')</script>";

        // ---------- el micro del PC: se silencian TODOS (Discord puede usar otro que no es el de Windows) y al volver solo se encienden los que silenciamos nosotros ----------
        static T ConMicro<T>(string id, Func<VolumenPc.IAudioEndpointVolume, T> f, T mal) { object o = null, e = null; GrabaSonido.IMMDevice d = null; try { e = new GrabaSonido.MMDeviceEnumerator(); var en = (GrabaSonido.IMMDeviceEnumerator)e; if ((id == "" ? en.GetDefaultAudioEndpoint(1, 2, out d) : en.GetDevice(id, out d)) < 0) return mal; var iid = typeof(VolumenPc.IAudioEndpointVolume).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out o) < 0) return mal; return f((VolumenPc.IAudioEndpointVolume)o); } catch { return mal; } finally { foreach (var x in new[] { o, d, e }) if (x != null) Marshal.ReleaseComObject(x); } }
        static bool Mudo_(string id) => ConMicro(id, v => v.GetMute(out bool m) >= 0 && m, false); static bool Pon_(string id, bool m) => ConMicro(id, v => { var g = Guid.Empty; return v.SetMute(m, ref g) >= 0; }, false); public static bool MicroMudo => D_.Callados.Count > 0 || Mudo_("");
        static bool MicroPon(bool mudo) { bool bien = false; if (mudo) { foreach (var (id, _) in Altavoz.Lista(false)) if (!Mudo_(id) && Pon_(id, true)) { D_.Callados.Add(id); bien = true; } } else { foreach (var id in D_.Callados) bien |= Pon_(id, false); D_.Callados.Clear(); bien |= Pon_("", false); } Guardar(); return bien; }
        [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, int f, IntPtr e);

        // ---------- ventana ----------
        /// las direcciones de este PC en redes de casa; primero la que sale a internet
        public static List<(string ip, string red)> Redes() { if (Local) return new List<(string, string)> { ("127.0.0.1", "prueba") }; var l = new List<(string, string, int)>(); foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback)) { var p = n.GetIPProperties(); bool sale = p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)); foreach (var u in p.UnicastAddresses.Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork && Casa(u.Address) && u.Address.GetAddressBytes()[0] != 169)) l.Add((u.Address.ToString(), n.Name, sale ? 0 : 1)); } return l.OrderBy(x => x.Item3).Select(x => (x.Item1, x.Item2)).ToList(); }
        static string Ip { get { var l = Redes(); return l.Any(x => x.ip == D_.Red) ? D_.Red : l.FirstOrDefault().ip ?? ""; } } public static string Direccion => "http://" + Ip + ":" + Puerto + "/" + D_.Clave + "/";
        static readonly System.Windows.Forms.Timer reloj = Reloj_(); static int vistos = -1; static System.Windows.Forms.Timer Reloj_() { var t = new System.Windows.Forms.Timer { Interval = 1000 }; t.Tick += (s, e) => { int n = Cuantos(); if (n != vistos) { vistos = n; V.Construir(); } }; return t; } static int Cuantos() { lock (quien) return quien.Values.Count(t => App.Ahora - t < 6000); }
        public static readonly Vista V = new Vista("El móvil como mando", 680, Lab.Todo ? 730 : 600, Construir) { Soltar = a => { if (Encendido && Pasa) Prestar(a); else V.Di("Enciende antes el mando y «Pasar archivos».", true); }, Pie = () => !Encendido ? "Apagado: nadie puede entrar." : vistos > 0 ? (vistos == 1 ? "Hay un móvil conectado." : "Hay " + vistos + " conectados.") : "Encendido. Se apaga solo al cerrar c00lgui." };
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() { Apagar(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; if (!Encendido)
            {
                y = V.Parrafo("Tu móvil se convierte en un mando: cambia de canción, guarda un clip, silencia el micro o cambia tu voz sin salir del juego.\n\nNo hay que instalar nada en el móvil. Solo tiene que estar en la misma wifi que el PC.", 6, y, w, 11, Vista.Blanco) + 8; V.B("ENCENDER", 4, y, 220, 46, Encender, 13, true); y += 60; if (!D_.Visto) y = V.Parrafo("La primera vez, Windows preguntará si deja a c00lgui usar la red. Dile que sí en «redes privadas»: si no, el móvil no puede entrar.", 6, y, w, 10, Vista.Ambar) + 6;
            }
            else
            {
                if (Ip == "") { V.B("APAGAR", 4, y, 150, 36, Apagar, 10); V.Parrafo("El PC no está en ninguna red de casa. Conéctalo al router o a la wifi.", 6, y + 50, w, 11, Vista.Ambar); return; } var m = Qr.Hacer(Direccion); int n = m.GetLength(0); V.Pinta(6, y, 232, 232, g => { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None; g.Clear(Color.White); float k = 232f / (n + 8); for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) if (m[a, b]) g.FillRectangle(Brushes.Black, (a + 4) * k, (b + 4) * k, k + 0.4f, k + 0.4f); });
                int x = 256, z = y; z = V.Parrafo("1.  Abre la cámara del móvil.\n2.  Apunta a este dibujo.\n3.  Toca el enlace que sale.", x, z, w - x, 11, Color.White, true) + 6; z = V.Parrafo("Guárdalo en la pantalla de inicio del móvil y otro día lo abres con un toque.", x, z, w - x, 9.5, Vista.Gris) + 4; V.B("APAGAR", x, z, 120, 34, Apagar, 10); V.B("COPIAR LA DIRECCIÓN", x + 128, z, 190, 34, () => V.Copiar(Direccion, "Copiada."), 9); z += 42; V.B(V.Pregunta("clave") ? "¿SEGURO?" : "CAMBIAR LA CLAVE", x, z, 170, 28, () => { if (V.Seguro("clave")) { D_.Clave = Nueva(); Guardar(); lock (quien) quien.Clear(); V.Di("Clave nueva: hay que leer el dibujo otra vez."); V.Construir(); } }, 8.5); V.T("echa a quien la tuviera", x + 178, z + 6, 180, 18, 9, Vista.Gris); y += 244;
                var rs = Redes(); if (rs.Count > 1) { V.T("Si el móvil no entra, prueba otra red:", 6, y, 260, 20, 9.5, Vista.Gris); y += 22; int xx = 4; foreach (var (ip, red) in rs.Take(4)) { var q = ip; V.B(red.Length > 18 ? red.Substring(0, 17) + "…" : red, xx, y, 146, 28, () => { D_.Red = q; Guardar(); V.Construir(); }, 8.5, ip == Ip); xx += 152; } y += 38; }
            }
            if (Lab.Todo && Encendido) y = VentanaPasar(y, w) + 4; V.T("QUÉ BOTONES SALEN EN EL MÓVIL", 6, y, 400, 20, 10, Color.White, true); y += 26; int i = 0; foreach (var b in new[] { Botones.First(q => q.Id == "pausa") }.Concat(Botones.Where(q => !q.Medio))) { var q = b; V.Si(b.Medio ? "Música" : b.Nombre, !D_.Fuera.Contains(b.Id), 6 + i % 2 * 316, y + i / 2 * 32, 300, si => { D_.Fuera.Remove(q.Id); if (!si) D_.Fuera.Add(q.Id); Guardar(); }); i++; } if (Lab.Todo) V.Si("Los sonidos de la botonera", !D_.Fuera.Contains("sonidos"), 6 + i % 2 * 316, y + i / 2 * 32, 300, si => { D_.Fuera.Remove("sonidos"); if (!si) D_.Fuera.Add("sonidos"); Guardar(); });
        }
    }
}
