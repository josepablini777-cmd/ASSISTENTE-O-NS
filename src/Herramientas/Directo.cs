// =====================================================================
//  PARA TUS DIRECTOS (28/12/2026; botón c00lgui:directo): páginas transparentes para OBS (Fuentes > + > Navegador > pegar el enlace): la letra, la canción que suena, el personaje que habla y una cuenta atrás.
//  Solo escucha en este mismo PC (127.0.0.1): ni Windows pregunta ni entra nadie de fuera. Se mira el Host para que una web cualquiera no pueda leerlo. Puerto fijo (47840): el enlace vale para siempre.
//  /s/<que> = se queda abierta y va mandando lo que cambia (EventSource). Sin nadie mirando no se calcula nada. Una página nueva: una línea en Paginas, su dato en Hacer y su html en Html().
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Directo
    {
        public class Datos { public bool Encendido; public string Texto = "Empiezo en"; public int Minutos = 5; } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("directo.json"); static void Guarda() => Almacen.Guardar("directo.json", D_);
        public static readonly Vista V = new Vista("Para tus directos", 620, 720, Construir);
        static readonly (string id, string nombre, string que, int w, int h)[] Paginas =
        {
            ("letra", "La letra de la canción", "Se va rellenando mientras se canta. Con los colores de tu letra flotante.", 1200, 300),
            ("cancion", "Qué canción suena", "La portada, el nombre y por dónde va. Se esconde sola en pausa.", 600, 150),
            ("personaje", "Tu personaje", "Mueve la boca cuando hablas, sin fondo de color.", 500, 500),
            ("subtitulos", "Subtítulos de lo que se oye", "Con «Subtítulos en directo» encendido: lo que dicen, en español.", 1200, 220),
            ("chat", "El chat", "El de Twitch, con «El chat de tu directo» conectado. Las suscripciones, con tu color.", 500, 700),
            ("cuenta", "Cuenta atrás", "Para el principio: «Empiezo en 5:00».", 700, 260),
        };
        // ---------- el servidor (solo este PC) ----------
        static TcpListener oye; static CancellationTokenSource fin; public static int Puerto; static readonly SemaphoreSlim hueco = new SemaphoreSlim(24); static readonly Dictionary<string, int> miran = new Dictionary<string, int>(); static System.Windows.Forms.Timer reloj; static readonly Dictionary<string, string> tick = new Dictionary<string, string>(), fijo = new Dictionary<string, string>(); static byte[] foto; static string fotoK = "";
        public static bool Encendido => oye != null; public static bool Mira(string q) { lock (miran) return miran.TryGetValue(q, out int n) && n > 0; } public static string Enlace(string q) => "http://127.0.0.1:" + Puerto + "/" + q;
        public static void AlArrancar() { if (D_.Encendido) Encender(); }
        public static bool Encender()
        {
            if (Encendido) return true; for (int p = Lab.Prueba ? 47860 : 47840; Puerto == 0 && p < 47880; p++) if (Abre(p)) break; if (oye == null && Puerto != 0) Abre(Puerto); if (oye == null) { Puerto = 0; V.Di("No he podido encenderlo.", true); return false; } fin = new CancellationTokenSource(); var l = oye; var ct = fin.Token; Task.Run(() => Escucha(l, ct)); if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 50 }; reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("directo", ex); } }; } reloj.Start(); if (!D_.Encendido) { D_.Encendido = true; Guarda(); } return true;
        }
        static bool Abre(int p) { try { var l = new TcpListener(IPAddress.Loopback, p); l.Start(); oye = l; Puerto = p; return true; } catch (SocketException) { return false; } }
        static void Para() { try { fin?.Cancel(); oye?.Stop(); } catch { } oye = null; reloj?.Stop(); lock (miran) miran.Clear(); Letra.Servir = false; Letra.MirarServir(); Personaje.MirarWeb(); }
        public static void Apagar() { D_.Encendido = false; Guarda(); Para(); V.Construir(); }
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() { Para(); V.Cerrar(); }
        static async Task Escucha(TcpListener l, CancellationToken ct) { while (!ct.IsCancellationRequested) { TcpClient c; try { c = await l.AcceptTcpClientAsync().ConfigureAwait(false); } catch { return; } if (!hueco.Wait(0)) { c.Close(); continue; } _ = Task.Run(async () => { try { await Atiende(c, ct); } catch { } finally { c.Close(); hueco.Release(); } }); } }
        static async Task Atiende(TcpClient c, CancellationToken ct)
        {
            using (var s = c.GetStream())
            {
                var b = new byte[8192]; int n = 0; string cab = null; using (var corta = new System.Threading.Timer(_ => { try { c.Close(); } catch { } }, null, 5000, -1)) { while (n < b.Length) { int k = await s.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k == 0) return; n += k; var t = Encoding.ASCII.GetString(b, 0, n); if (t.Contains("\r\n\r\n")) { cab = t; break; } } }
                if (cab == null) return; var li = cab.Substring(0, cab.IndexOf('\r')).Split(' '); var host = Regex.Match(cab, @"\r\nHost:[ ]*([^\r]*)", RegexOptions.IgnoreCase).Groups[1].Value.Trim(); if (li.Length < 2 || li[0] != "GET" || host != "127.0.0.1:" + Puerto && host != "localhost:" + Puerto) { await Da(s, 403, "text/plain", Encoding.UTF8.GetBytes("No")); return; }
                var ps = li[1].Split('?')[0].Trim('/').Split('/'); var que = ps[0];
                if (ps.Length == 1 && Paginas.Any(p => p.id == que)) { await Da(s, 200, "text/html", Encoding.UTF8.GetBytes(Html(que))); return; } if (que == "foto" && foto is byte[] f) { await Da(s, 200, "image/png", f); return; }
                if (que == "cara" && ps.Length == 3 && int.TryParse(ps[2], out int nu)) { var im = await EnVentana(() => Personaje.Png(ps[1], nu)); if (im != null) { await Da(s, 200, "image/png", im, true); return; } }
                if (que == "s" && ps.Length == 2 && Paginas.Any(p => p.id == ps[1])) { await Sigue(s, ps[1], ct); return; } await Da(s, 404, "text/plain", Encoding.UTF8.GetBytes("No"));
            }
        }
        static async Task Da(NetworkStream s, int cod, string tipo, byte[] c, bool guarda = false) { var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + cod + " x\r\nContent-Type: " + tipo + (tipo.StartsWith("text") ? "; charset=utf-8" : "") + "\r\nContent-Length: " + c.Length + "\r\nCache-Control: " + (guarda ? "max-age=600" : "no-store") + "\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n"); await s.WriteAsync(h, 0, h.Length).ConfigureAwait(false); await s.WriteAsync(c, 0, c.Length).ConfigureAwait(false); }
        static Task<T> EnVentana<T>(Func<T> f) { var t = new TaskCompletionSource<T>(); var p = App.Panel; if (p == null || p.IsDisposed || !p.IsHandleCreated) return Task.FromResult(default(T)); p.BeginInvoke((Action)(() => { try { t.SetResult(f()); } catch (Exception ex) { App.Log("directo", ex); t.TrySetResult(default); } })); return t.Task; }
        static async Task Sigue(NetworkStream s, string q, CancellationToken ct)
        {
            lock (miran) { miran.TryGetValue(q, out int n); miran[q] = n + 1; } await EnVentana(() => { Cambian(); return 0; }); try
            {
                var h = Encoding.ASCII.GetBytes("HTTP/1.1 200 x\r\nContent-Type: text/event-stream; charset=utf-8\r\nCache-Control: no-store\r\nConnection: close\r\n\r\nretry: 1500\n\n"); await s.WriteAsync(h, 0, h.Length, ct); string a = null, b = null; int vez = 0;
                while (!ct.IsCancellationRequested) { string f, t; lock (tick) { fijo.TryGetValue(q, out f); tick.TryGetValue(q, out t); } var m = ""; if (f != a && f != null) { a = f; m += "event: fijo\ndata: " + f + "\n\n"; } if (t != b && t != null) { b = t; m += "data: " + t + "\n\n"; vez = 0; } else if (++vez > 100) { vez = 0; m += ": sigo\n\n"; } if (m != "") { var d = Encoding.UTF8.GetBytes(m); await s.WriteAsync(d, 0, d.Length, ct); } await Task.Delay(50, ct); }
            }
            finally { lock (miran) if (miran.TryGetValue(q, out int n)) miran[q] = Math.Max(0, n - 1); if (!ct.IsCancellationRequested) await EnVentana(() => { Cambian(); return 0; }); }
        }
        static void Cambian() { Letra.Servir = Mira("letra") || Mira("cancion"); Letra.MirarServir(); Personaje.MirarWeb(); V.F?.Invalidate(); }

        // ---------- lo que se manda (hilo de la ventana) ----------
        static string Hx(Color c) => "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); static string claveL = "", claveC = ""; static int vezS, vezH;
        static void Pon(Dictionary<string, string> d, string q, object o) { var t = Web.Js.Serialize(o); lock (tick) d[q] = t; }
        static void Paso()
        {
            if (Mira("cuenta")) { double q = quedan; Pon(tick, "cuenta", new Dictionary<string, object> { ["t"] = D_.Texto, ["s"] = Math.Ceiling(q), ["c"] = Hx(Tema.TC(255)), ["en"] = cuentaHasta != 0 }); }
            if (Mira("personaje")) { Pon(fijo, "personaje", Personaje.Web_()); var (c, sa) = Personaje.Ahora_; Pon(tick, "personaje", new Dictionary<string, object> { ["c"] = c, ["s"] = Math.Round(sa, 2) }); }
            if (Mira("chat") && ++vezH % 5 == 0) Pon(tick, "chat", ChatDirecto.ParaObs());
            if (Mira("subtitulos")) { var f = EnVivo.Actual; Pon(tick, "subtitulos", new Dictionary<string, object> { ["t"] = f == null || f.Es == "…" ? "" : f.Sale }); }
            if (!Mira("letra") && !Mira("cancion") || ++vezS % 4 != 1) return; var (ca, ls, seg) = Letra.ParaDirecto(); var e = Letra.Vivo; var pal = Letra.Paleta;
            var ac = pal != null && pal.Vestir(LetraEstilo.Hechos[0]) is LetraEstilo q2 ? LetraPintor.Hex(q2.Color1) : e.Modo == "skin" ? Tema.TC(255) : LetraPintor.Hex(e.Color1);
            if (Mira("letra"))
            {
                var k = (ca?.Clave ?? "") + ls.Count + (ls.Count > 0 ? ls[0].Texto + ls[ls.Count - 1].T : "") + Hx(ac) + e.Fuente + e.Mayus + App.Aj.LetTraducir + Letra.TradDice; if (k != claveL) { claveL = k; Pon(fijo, "letra", new Dictionary<string, object> { ["c"] = Hx(ac), ["f"] = e.Fuente, ["m"] = e.Mayus, ["l"] = ls.Select(l => new Dictionary<string, object> { ["t"] = Math.Round(l.T, 2), ["b"] = Math.Round(l.Fin, 2), ["x"] = Regex.Split(l.Texto.Trim(), @"\s+"), ["p"] = Letra.PorPalabras(l).Select(v => Math.Round(v, 2)).ToArray(), ["tr"] = App.Aj.LetTraducir ? Letra.Traducida(l.Texto) ?? "" : "" }).ToArray() }); }
                Pon(tick, "letra", new Dictionary<string, object> { ["s"] = Math.Round(seg, 2), ["v"] = ca != null && ca.Suena });
            }
            if (Mira("cancion"))
            {
                var im = ca == null ? null : ca.Ruta != "" ? Musica.Portada : ca.Imagen; var u = ca != null && im == null && Letra.DeGoogle(ca.Foto ?? "") ? ca.Foto : ""; var fk = (ca?.Clave ?? "") + (im != null); if (fk != fotoK) { fotoK = fk; foto = null; if (im != null) try { lock (im) using (var b = new Bitmap(240, 240)) { using (var g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; G.DibujarCubriendo(g, im, 240, 240); } using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); foto = m.ToArray(); } } } catch (Exception ex) { App.Log("directo: portada", ex); } }
                var k = fk + Hx(ac); if (k != claveC) { claveC = k; Pon(fijo, "cancion", new Dictionary<string, object> { ["t"] = ca == null ? "" : Letra.Limpio(ca.Titulo), ["a"] = ca == null ? "" : Regex.Replace(ca.Artista ?? "", @"\s+-\s+Topic$", ""), ["d"] = Math.Round(ca?.Dura ?? 0, 1), ["f"] = foto != null ? "/foto?" + Math.Abs(k.GetHashCode()) : u, ["c"] = Hx(ac) }); }
                Pon(tick, "cancion", new Dictionary<string, object> { ["s"] = Math.Round(ca?.Va ?? 0, 1), ["d"] = Math.Round(ca?.Dura ?? 0, 1), ["v"] = ca != null && ca.Suena });
            }
        }
        static int cuentaHasta; static double quedan => cuentaHasta == 0 ? D_.Minutos * 60 : Math.Max(0, unchecked(cuentaHasta - App.Ahora) / 1000.0); public static void Empezar() { cuentaHasta = cuentaHasta != 0 ? 0 : App.Ahora + D_.Minutos * 60000; }

        // ---------- las páginas ----------
        static string Html(string q)
        {
            const string ini = "<!DOCTYPE html><html lang=es><meta charset=utf-8><title>c00lgui</title><style>*{box-sizing:border-box}html,body{margin:0;height:100%;overflow:hidden;background:transparent;color:#fff;font-family:'Segoe UI',sans-serif}", fin_ = "const e=new EventSource('/s/'+location.pathname.slice(1));e.addEventListener('fijo',m=>fijo(JSON.parse(m.data)));e.onmessage=m=>tick(JSON.parse(m.data));</script>";
            if (q == "letra") return ini + @"
body{display:flex;flex-direction:column;justify-content:flex-end;align-items:center;padding:0 3vw 3vh;text-align:center}
.l{transition:transform .35s cubic-bezier(.2,.8,.3,1),opacity .35s;font-weight:800;line-height:1.25;max-width:100%}
#a{font-size:min(6vw,24vh)}#b{font-size:min(3.2vw,13vh);opacity:.75;margin-top:1vh;min-height:1.3em}#tr{font-size:min(2.8vw,11vh);font-weight:600;margin-top:.5vh}
.w{position:relative;display:inline-block;margin:0 .14em;white-space:pre}.w i{font-style:normal;-webkit-text-stroke:.14em #000c;paint-order:stroke fill;text-shadow:0 .05em .18em #000a}.w b{position:absolute;left:0;top:0;color:var(--c);clip-path:inset(-20% 100% -20% 0);-webkit-text-stroke:0}
#b,#tr{-webkit-text-stroke:.13em #000b;paint-order:stroke fill}body.no{opacity:0}body{transition:opacity .4s}.sale{transform:translateY(.4em);opacity:0}</style>
<body class=no><div id=a class=l></div><div id=tr class=l></div><div id=b class=l></div><script>
let d={l:[]},s=0,t0=0,v=false,n=-2;const $=i=>document.getElementById(i);
function fijo(x){d=x;n=-2;document.body.style.setProperty('--c',x.c);document.body.style.fontFamily=""'""+x.f.replace(/'/g,'')+""','Segoe UI',sans-serif""}
function tick(x){const a=s+(v?(performance.now()-t0)/1000:0);v=x.v;s=v&&Math.abs(x.s-a)<.25?a+(x.s-a)*.3:x.s;t0=performance.now();document.body.classList.toggle('no',!v||!d.l.length)}
const M=x=>d.m?x.toUpperCase():x;
function pinta(){const q=s+(v?(performance.now()-t0)/1000:0);let k=-1;for(let i=0;i<d.l.length&&d.l[i].t<=q;i++)k=i;
if(k!==n){n=k;const a=$('a');a.textContent='';if(k>=0)d.l[k].x.forEach(p=>{const w=document.createElement('span');w.className='w';const i=document.createElement('i'),b=document.createElement('b');i.textContent=b.textContent=M(p);w.append(i,b);a.append(w)});$('tr').textContent=k>=0?d.l[k].tr:'';$('b').textContent=d.l[k+1]?M(d.l[k+1].x.join(' ')):'';for(const z of[a,$('b')]){z.style.transition='none';z.classList.add('sale');z.offsetWidth;z.style.transition='';z.classList.remove('sale')}}
if(k>=0){const l=d.l[k],h=$('a').children;for(let i=0;i<h.length;i++){const a=l.p[i],b=i+1<l.p.length?l.p[i+1]:Math.max(l.b,a+.25);h[i].lastChild.style.clipPath='inset(-20% '+(100-100*Math.max(0,Math.min(1,(q-a)/(b-a))))+'% -20% 0)'}}
requestAnimationFrame(pinta)}pinta();" + fin_;
            if (q == "cancion") return ini + @"
body{display:flex;align-items:center;padding:2vh 2vw}#c{display:flex;align-items:center;gap:min(9vh,2.2vw);background:#0b0c12d9;border-radius:3.5vh 3.5vh;padding:9vh;padding:min(9vh,2.4vw);max-width:100%;transform:translateX(-110%);opacity:0;transition:transform .7s cubic-bezier(.2,.9,.25,1),opacity .5s;border-left:min(4vh,1vw) solid var(--c)}#c.si{transform:none;opacity:1}
#f{width:min(66vh,17vw);height:min(66vh,17vw);border-radius:12%;object-fit:cover;background:#fff2;flex:none}#x{min-width:0;padding-right:2vw}#t{font-weight:800;font-size:min(22vh,5.4vw);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}#a{opacity:.75;font-size:min(16vh,3.9vw);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
#r{height:min(5vh,1.2vw);border-radius:9px;background:#fff3;margin-top:min(8vh,2vw);overflow:hidden;min-width:44vw}#p{height:100%;width:0;background:var(--c);border-radius:9px;transition:width .25s linear}</style>
<body><div id=c><img id=f alt=''><div id=x><div id=t></div><div id=a></div><div id=r><div id=p></div></div></div></div><script>
const $=i=>document.getElementById(i);let hay=false;function fijo(x){const pon=()=>{$('t').textContent=x.t;$('a').textContent=x.a;$('f').style.visibility=x.f?'':'hidden';if(x.f)$('f').src=x.f;document.body.style.setProperty('--c',x.c);hay=!!x.t};if($('c').classList.contains('si')&&x.t!==$('t').textContent){$('c').classList.remove('si');setTimeout(pon,600)}else pon()}
let cal=0;function tick(x){if(x.v)cal=Date.now();const si=hay&&Date.now()-cal<4000;if($('t').textContent)setTimeout(()=>$('c').classList.toggle('si',si),650);$('p').style.width=x.d?Math.min(100,100*x.s/x.d)+'%':0}" + fin_;
            if (q == "personaje") return ini + @"
canvas{width:100%;height:100%;display:block}</style><body><canvas id=k></canvas><script>
let im={},f=6,c='normal',s=0,sv=0,ult='';const k=document.getElementById('k'),g=k.getContext('2d');
function fijo(x){const z=JSON.stringify(x);if(z===ult)return;ult=z;f=x.f;im={};for(const [n,cu] of Object.entries(x.c))im[n]=[...Array(cu)].map((_,i)=>{const a=new Image();a.src='/cara/'+n+'/'+i+'?'+x.k;return a})}
function tick(x){c=x.c;s=x.s}
function pinta(){const w=k.width=innerWidth,h=k.height=innerHeight,l=im[c]||im.normal;sv+=(s-sv)*.4;if(l){const b=l[Math.floor(performance.now()*f/1000)%l.length];if(b.naturalWidth){const sube=h*.07,q=Math.min(w/b.naturalWidth,(h-sube)/b.naturalHeight),bw=b.naturalWidth*q,bh=b.naturalHeight*q,e=sv*.03;g.imageSmoothingQuality='high';g.drawImage(b,(w-bw*(1-e))/2,h-bh-sv*sube-bh*e,bw*(1-e),bh*(1+e))}}requestAnimationFrame(pinta)}pinta();" + fin_;
            if (q == "subtitulos") return ini + @"
body{display:flex;align-items:flex-end;justify-content:center;padding:2vh 2vw;text-align:center}#t{font-weight:700;font-size:min(4vw,22vh);line-height:1.3;background:#08080ccc;border-radius:.35em;padding:.15em .6em;transition:opacity .25s;opacity:0}#t.si{opacity:1}</style>
<body><div id=t></div><script>const c=document.getElementById('t');function fijo(){}function tick(x){if(x.t)c.textContent=x.t;c.classList.toggle('si',!!x.t)}" + fin_;
            if (q == "chat") return ini + @"
body{display:flex;flex-direction:column;justify-content:flex-end;padding:14px;font-weight:700;font-size:min(4.6vw,30px);line-height:1.35}
.m{overflow-wrap:anywhere;margin-top:.35em;paint-order:stroke fill;-webkit-text-stroke:.17em #000c;animation:e .35s cubic-bezier(.2,.9,.3,1) both}.m b{margin-right:.35em}.m img{height:1.4em;vertical-align:middle;margin:0 .1em}.f{background:color-mix(in srgb,var(--c) 70%,transparent);border-radius:.4em;padding:.15em .5em}
@keyframes e{from{opacity:0;transform:translateX(-30px)}}</style><body><script>const hay=new Map();function fijo(){}
function tick(x){document.body.style.setProperty('--c',x.c);const v=new Set();for(const m of x.l){v.add(m.i);const k=JSON.stringify(m.t),y=hay.get(m.i);if(y&&y.k===k)continue;const d=y?y.d:document.createElement('div');d.className='m'+(m.f?' f':'');d.textContent='';const b=document.createElement('b');b.style.color=m.f?'#fff':m.c;b.textContent=m.q+(m.f?' '+m.f+(m.t.length?'.':''):':');d.append(b);for(const[t,u]of m.t){if(u){const i=new Image();i.src=u;i.alt=t;d.append(i)}else d.append(t)}if(!y)document.body.append(d);hay.set(m.i,{d,k})}
for(const[i,y]of hay)if(!v.has(i)){y.d.remove();hay.delete(i)}}" + fin_;
            return ini + @"
body{display:flex;flex-direction:column;align-items:center;justify-content:center;text-align:center;font-weight:800}#t,#n{paint-order:stroke fill;-webkit-text-stroke:.1em #000c}#t{font-size:min(9vw,22vh)}#n{font-size:min(24vw,56vh);line-height:1;color:var(--c);font-variant-numeric:tabular-nums}</style>
<body><div id=t></div><div id=n></div><script>const $=i=>document.getElementById(i);function fijo(){}function tick(x){document.body.style.setProperty('--c',x.c);const ya=x.en&&x.s<=0;$('t').textContent=ya?'':x.t;$('n').textContent=ya?'¡Ya!':Math.floor(x.s/60)+':'+String(x.s%60).padStart(2,'0')}" + fin_;
        }

        // ---------- la ventana ----------
        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; y = V.Parrafo("1.  Copia uno de estos enlaces.\n2.  En OBS: el + de «Fuentes», elige «Navegador».\n3.  Pega el enlace y pon el ancho y el alto que te digo.", 6, y, w, 11, Color.White, true) + 6;
            foreach (var (id, nom, que, pw, ph) in Paginas)
            {
                var q = id; V.T(nom, 6, y, 330, 22, 11, Vista.Acento, true); V.T("ancho " + pw + "  ·  alto " + ph, 6, y + 20, 330, 18, 9.5, Vista.Blanco); V.Parrafo(que, 6, y + 38, 330, 9.5, Vista.Gris); V.B("COPIAR ENLACE", 350, y + 4, 130, 32, () => { if (Encender()) { V.Copiar(Enlace(q), "Copiado. Pégalo en OBS."); V.Construir(); } }, 9); V.B("VERLO", 486, y + 4, 76, 32, () => { if (Encender()) { Vista.UltimoAbierto = Enlace(q); if (!Lab.Prueba) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Enlace(q)) { UseShellExecute = true }); V.Construir(); } }, 9);
                if (id == "cuenta") { V.B(cuentaHasta != 0 ? "PARAR" : "¡EMPIEZA!", 350, y + 42, 130, 28, () => { Empezar(); V.Construir(); }, 9, cuentaHasta != 0); V.B("CAMBIAR", 486, y + 42, 76, 28, () => { int[] m = { 1, 3, 5, 10, 15, 30 }; int i = Array.IndexOf(m, D_.Minutos); D_.Minutos = m[(i + 1) % m.Length]; cuentaHasta = 0; Guarda(); V.Construir(); }, 8.5); V.T(D_.Minutos + (D_.Minutos == 1 ? " minuto" : " minutos"), 350, y + 73, 130, 18, 9.5, Vista.Gris); } else if (id == "chat") V.B("CONECTARLO", 350, y + 42, 130, 28, ChatDirecto.Mostrar, 8.5); else if (id == "personaje") V.B("ELEGIR CUÁL", 350, y + 42, 130, 28, Personaje.Mostrar, 8.5);
                y += 88;
            }
            y += 8; V.Caja("texto", D_.Texto, "Lo que pone en la cuenta atrás", 6, y, 330, 40, t => { D_.Texto = t; Guarda(); }); if (Encendido) V.B("APAGAR", 486, y, 76, 28, Apagar, 8.5); y += 38;
            V.Parrafo((Encendido ? "Encendido: se abre solo con c00lgui. " : "Se enciende solo al copiar un enlace. ") + "Los enlaces solo funcionan en este PC y no cambian nunca. Si en OBS sale en blanco, abre c00lgui y dale a «Actualizar» en esa fuente.", 6, y, w, 9.5, Vista.Gris);
        }
    }
}
