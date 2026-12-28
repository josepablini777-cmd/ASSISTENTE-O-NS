// =====================================================================
//  FONDO QUE BAILA CON LA MÚSICA (28/12/2026; Fondo animado > ♪ QUE BAILE): cuatro dibujos hechos al momento por la gráfica (un shader dentro de WebView2, uno por monitor) que siguen lo que suena en el PC, sea de donde sea.
//  Cada uno es un archivito «<nombre>.baila» en los datos: así va por el mismo camino que un vídeo (recientes, volver a ponerse al abrir…). Los colores son los de la skin.
//  Bandas (32, de graves a agudos) salen de GrabaSonido con una FFT, 30 veces por segundo; en silencio casi no se mueve y gasta menos. En pausa (juego a pantalla completa) no se pinta nada.
//  FondoVentana = lo común con FondoGpu (vídeos): ventanas de verdad metidas en el lienzo del escritorio.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Exe
{
    public abstract class FondoVentana : FuenteFondo { public abstract void Meter(Control lienzo, IEnumerable<Rectangle> monitores); public abstract void Sacar(); public abstract bool Puesto { get; } public abstract bool SeVe { get; } public abstract string Mirar(); }

    /// lo que suena, en 32 barras de 0 a 1
    public class Bandas : IDisposable
    {
        public const int N = 32; const int F = 2048; readonly GrabaSonido g; readonly long q0; readonly int[] a = new int[F * 2]; readonly double[] re = new double[F], im = new double[F]; double techo = 0.02; public readonly float[] V = new float[N]; public Bandas() { q0 = GrabaSonido.Ahora100(); g = new GrabaSonido(true, q0, 2); }
        public void Mira() { Array.Clear(a, 0, a.Length); g.Sumar(a, (GrabaSonido.Ahora100() - q0) / 1e7 - F / 48000.0 - 0.02); var x = new float[F]; for (int i = 0; i < F; i++) x[i] = (a[i * 2] + a[i * 2 + 1]) / 65536f; De(x); }
        public void De(float[] x)
        {
            for (int i = 0; i < F; i++) { re[i] = x[i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / F)); im[i] = 0; } Fft(); double mx = 0; var v = new double[N]; for (int k = 0; k < N; k++) { double a0 = 40 * Math.Pow(350, k / (double)N), b0 = 40 * Math.Pow(350, (k + 1) / (double)N); int i0 = Math.Max(1, (int)(a0 * F / 48000)), i1 = Math.Max(i0 + 1, (int)(b0 * F / 48000)); double s = 0; for (int i = i0; i < i1; i++) s = Math.Max(s, Math.Sqrt(re[i] * re[i] + im[i] * im[i])); s = s / (F / 4) * (0.7 + k * 0.07); v[k] = s; mx = Math.Max(mx, s); }
            techo = Math.Max(0.004, mx > techo ? techo + (mx - techo) * 0.5 : techo * 0.997); for (int k = 0; k < N; k++) V[k] = (float)Math.Pow(Math.Min(1, v[k] / techo), 0.7) * (mx < 0.0006 ? 0 : 1);
        }
        void Fft() { for (int i = 1, j = 0; i < F; i++) { int b = F >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; } } for (int n = 2; n <= F; n <<= 1) { int m = n / 2; double w = -2 * Math.PI / n, cr = Math.Cos(w), ci = Math.Sin(w); for (int i = 0; i < F; i += n) { double c = 1, s = 0; for (int j = 0; j < m; j++) { int p = i + j, q = p + m; double tr = re[q] * c - im[q] * s, ti = re[q] * s + im[q] * c; re[q] = re[p] - tr; im[q] = im[p] - ti; re[p] += tr; im[p] += ti; double c2 = c * cr - s * ci; s = c * ci + s * cr; c = c2; } } } }
        public void Dispose() => g.Parar();
    }

    public class FondoBaila : FondoVentana
    {
        public const string Ext = ".baila"; public static readonly (string id, string n)[] Estilos = { ("barras", "Barras"), ("circulo", "Círculo"), ("aurora", "Aurora"), ("estrellas", "Estrellas") }; public static Func<float[]> PruebaBandas;
        public static bool Es(string ruta) => (ruta ?? "").EndsWith(Ext, StringComparison.OrdinalIgnoreCase); static string Id(string ruta) { var n = Path.GetFileNameWithoutExtension(ruta); return Estilos.FirstOrDefault(e => e.n == n).id ?? "barras"; }
        /// el archivito de un estilo (se hace si no está)
        public static string Archivo(string id) { var d = Lab.Ruta("fondos"); Directory.CreateDirectory(d); var f = Path.Combine(d, Estilos.First(e => e.id == id).n + Ext); if (!File.Exists(f)) File.WriteAllText(f, "Fondo de c00lgui que baila con la música."); return f; }
        class Hueco { public System.Windows.Forms.Panel Marco; public Control Vista; public bool Lista; } readonly List<Hueco> hs = new List<Hueco>(); readonly string id; Bandas ban; Timer t; bool pausa, mirando; int callado; string mal = "", color = ""; int empezo; static readonly Dictionary<string, Bitmap> dibujos = new Dictionary<string, Bitmap>();
        public FondoBaila(string ruta) { Ruta = ruta; id = Id(ruta); W = 1920; H = 1080; } public override string Info => "baila con lo que suene · " + Estilos.First(e => e.id == id).n.ToLower(); public override bool SeMueve => false; public override bool Avanzar(double ms, double v) => false; public override bool Puesto => hs.Count > 0; public override bool SeVe => hs.Count > 0 && hs.All(h => h.Lista);
        protected override Image Actual() => Dibujo(id); public override void Pintar(Graphics g, RectangleF hueco, string modo) { using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, hueco); var (dst, src) = Encajar(640, 360, hueco, "cubrir"); g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(Dibujo(id), dst, src, GraphicsUnit.Pixel); }
        public override void Dispose() { if (Liberada) return; Liberada = true; Sacar(); }
        public override void Sacar() { t?.Stop(); t?.Dispose(); t = null; ban?.Dispose(); ban = null; foreach (var h in hs) { try { h.Vista?.Dispose(); } catch { } try { h.Marco.Dispose(); } catch { } } hs.Clear(); }
        public override void Meter(Control lienzo, IEnumerable<Rectangle> monitores)
        {
            Sacar(); mal = ""; empezo = App.Ahora; color = ""; foreach (var r in monitores) { var h = new Hueco { Marco = new System.Windows.Forms.Panel { Bounds = r, BackColor = Color.Black } }; lienzo.Controls.Add(h.Marco); var w = h.Marco.Handle; hs.Add(h); _ = Abrir(h); }
            if (PruebaBandas == null) ban = new Bandas(); t = new Timer { Interval = 33 }; t.Tick += async (s, e) => { if (mirando || pausa) return; mirando = true; try { await Manda(); } catch (Exception ex) { App.Log("fondo que baila", ex); } finally { mirando = false; } }; t.Start();
        }
        async Task Abrir(Hueco h)
        {
            try
            {
                var wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black }; h.Vista = wv; h.Marco.Controls.Add(wv); var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Path.GetTempPath(), "c00lgui_fondo"), new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-sync --disable-default-apps --disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-renderer-backgrounding --disable-features=msSmartScreenProtection,CalculateNativeWinOcclusion")); if (wv.IsDisposed) return;
                await wv.EnsureCoreWebView2Async(env); if (wv.IsDisposed) return; var c = wv.CoreWebView2; c.IsMuted = true; c.Settings.AreDevToolsEnabled = false; c.Settings.AreDefaultContextMenusEnabled = false; c.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low; c.NewWindowRequested += (o, e) => e.Handled = true; c.WebMessageReceived += (o, e) => { var q = e.TryGetWebMessageAsString(); if (q == "lista") { h.Lista = true; color = ""; } else mal = q; }; c.ProcessFailed += (o, e) => mal = "se ha cerrado " + e.ProcessFailedKind; c.NavigateToString(Html.Replace("%S%", Array.FindIndex(Estilos, q => q.id == id) + ""));
            }
            catch (Exception ex) { if (!Liberada && hs.Contains(h)) mal = ex.Message; }
        }
        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture); static void Di(Hueco h, string t) { try { ((WebView2)h.Vista).CoreWebView2.PostWebMessageAsString(t); } catch { } }
        async Task Manda()
        {
            if (!hs.Any(h => h.Lista)) return; var c = Tema.TC(255); var k = c.ToArgb() + ""; if (k != color) { color = k; double to = c.GetHue(); var b = LetraPintor.Tono(to + 70, 0.55); foreach (var h in hs) if (h.Lista) Di(h, "c" + string.Join(",", new[] { c.R, c.G, c.B, b.R, b.G, b.B }.Select(q => N(q / 255.0)))); }
            float[] v; if (PruebaBandas != null) v = PruebaBandas(); else { var q = ban; if (q == null) return; await Task.Run((Action)q.Mira); v = q.V; } bool hay = v.Any(q => q > 0.01f); callado = hay ? 0 : callado + 1; if (callado > 40 && callado % 30 != 0) return; var m = "v" + string.Join(",", v.Select(q => N(q))); foreach (var h in hs) if (h.Lista) Di(h, m);
        }
        public override void Pausar(bool si) { pausa = si; foreach (var h in hs) if (h.Lista) Di(h, si ? "p" : "s"); }
        public override string Mirar() { if (mal != "") return mal; if (hs.Any(h => !h.Lista) && unchecked(App.Ahora - empezo) > 20000) return "el dibujo no arranca"; return ""; }
        public IEnumerable<Control> PruebaVistas => hs.Select(h => h.Vista); public static Task PruebaFoto(Control v, Stream s) => ((WebView2)v).CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s); public static Task<string> PruebaJs(Control v, string j) => ((WebView2)v).CoreWebView2.ExecuteScriptAsync(j);

        /// un dibujo quieto de cada estilo, para la vista previa y los recientes
        public static Bitmap Dibujo(string id)
        {
            var c = Tema.TC(255); var k = id + c.ToArgb(); if (dibujos.TryGetValue(k, out var ya)) return ya; var d = LetraPintor.Tono(c.GetHue() + 70, 0.55); var b = new Bitmap(640, 360); using (var g = Graphics.FromImage(b)) using (var fo = new LinearGradientBrush(new Rectangle(0, 0, 640, 361), Color.FromArgb(8, 8, 14), Color.FromArgb(c.R / 5, c.G / 5, c.B / 5), 90f))
            {
                g.FillRectangle(fo, 0, 0, 640, 360); g.SmoothingMode = SmoothingMode.AntiAlias; var az = new Random(5); Color M(double t, int a) => Color.FromArgb(a, (int)(c.R + (d.R - c.R) * t), (int)(c.G + (d.G - c.G) * t), (int)(c.B + (d.B - c.B) * t)); double Al(int i) => 0.15 + 0.85 * Math.Abs(Math.Sin(i * 0.55) * Math.Cos(i * 0.21 + 0.6)) * (1 - i / 60.0);
                if (id == "barras") for (int i = 0; i < 32; i++) foreach (var l in new[] { -1, 1 }) { float h = (float)(Al(i) * 190), x = 320 + l * (i * 9.6f + 4.8f) - 3.4f; using (var p = new SolidBrush(M(i / 32.0, 255))) g.FillRectangle(p, x, 270 - h, 6.8f, h); using (var p = new SolidBrush(M(i / 32.0, 45))) g.FillRectangle(p, x, 273, 6.8f, h * 0.35f); }
                else if (id == "circulo") { for (int i = 0; i < 32; i++) foreach (var l in new[] { -1, 1 }) { double a = -Math.PI / 2 + l * (i + 0.5) / 32 * Math.PI, r = 84, h = Al(i) * 62; using (var p = new Pen(M(i / 32.0, 255), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, (float)(320 + Math.Cos(a) * r), (float)(180 + Math.Sin(a) * r), (float)(320 + Math.Cos(a) * (r + h)), (float)(180 + Math.Sin(a) * (r + h))); } using (var p = new Pen(M(0, 200), 2)) g.DrawEllipse(p, 246, 106, 148, 148); }
                else if (id == "aurora") for (int x = 0; x < 640; x += 2) { double y = 150 + 45 * Math.Sin(x * 0.012) + 22 * Math.Sin(x * 0.031 + 1), h = 110 + 60 * Math.Sin(x * 0.05); using (var p = new LinearGradientBrush(new RectangleF(x, (float)(y - h) - 1, 3, (float)h + 2), Color.Transparent, M((Math.Sin(x * 0.01) + 1) / 2, 170), 90f)) g.FillRectangle(p, x, (float)(y - h), 2, (float)h); }
                else for (int i = 0; i < 240; i++) { double a = az.NextDouble() * 6.283, r = 20 + az.NextDouble() * 340, l = r * 0.09; using (var p = new Pen(M(az.NextDouble(), (int)(60 + r / 2)), (float)(0.8 + r / 200))) g.DrawLine(p, (float)(320 + Math.Cos(a) * r), (float)(180 + Math.Sin(a) * r), (float)(320 + Math.Cos(a) * (r + l)), (float)(180 + Math.Sin(a) * (r + l))); }
            }
            return dibujos[k] = b;
        }

        const string Html = @"<!DOCTYPE html><meta charset=utf-8><style>html,body{margin:0;height:100%;overflow:hidden;background:#000}canvas{width:100%;height:100%;display:block}</style><canvas id=k></canvas><script>
const W=chrome.webview,k=document.getElementById('k'),g=k.getContext('webgl',{antialias:false,alpha:false,powerPreference:'low-power'});
const F=`precision highp float;uniform vec2 R;uniform float t,z,bajo,nivel;uniform float b[32];uniform vec3 A,B;
float H(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float N(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(H(i),H(i+vec2(1,0)),f.x),mix(H(i+vec2(0,1)),H(i+vec2(1,1)),f.x),f.y);}
float M(vec2 p){return N(p)*.55+N(p*2.03+7.)*.28+N(p*4.1+3.)*.17;}
float L(float x){x=clamp(x,0.,1.)*31.;float r=0.;for(int i=0;i<32;i++)r+=b[i]*max(0.,1.-abs(x-float(i)));return r;}
float Q(float x){x=floor(clamp(x,0.,.999)*32.);for(int i=0;i<32;i++)if(abs(x-float(i))<.5)return b[i];return 0.;}
vec3 fondo(vec2 u){float a=M(u*1.6+vec2(t*.03,-t*.02)),c=M(u*1.3-vec2(t*.02,t*.03)+9.);vec3 o=A*.10*smoothstep(.35,.9,a)+B*.09*smoothstep(.4,.95,c);return o*(1.+bajo*.9)+A*.012;}
vec3 barras(vec2 u,vec2 q){float x=abs(q.x-.5)*2.,n=32.,h=Q(x)*.52+.012+.008*sin(t*1.3+floor(x*n)*.45),cx=(fract(x*n)-.5)/n*.5*R.x/R.y,y=q.y-.24;vec3 c=mix(A,B,x);float an=.32/n*.5*R.x/R.y;float d=length(vec2(max(abs(cx)-an*.55,0.),max(max(y-h,-y),0.)))-an*.45;
float s=smoothstep(1.5/R.y,-1.5/R.y,d);vec3 o=c*s*(.55+.6*clamp(y/max(h,.01),0.,1.));o+=c*exp(-max(d,0.)*42.)*.22*(.3+h*1.6);float ry=-y*2.6,d2=length(vec2(max(abs(cx)-an*.55,0.),max(max(ry-h,-ry),0.)))-an*.45;if(y<0.)o+=c*smoothstep(3./R.y,-3./R.y,d2)*.20*exp(y*9.);return o;}
vec3 circulo(vec2 u){float r=length(u),a=abs(atan(u.x,u.y))/3.14159,r0=.235+.035*bajo,n=32.,h=Q(a)*.20+.010,w=(fract(a*n)-.5)/n*3.14159*max(r,.01),y=r-r0;vec3 c=mix(A,B,a);float an=r0*3.14159/n*.30;float d=length(vec2(max(abs(w)-an*.5,0.),max(max(y-h,-y),0.)))-an*.5;vec3 o=c*smoothstep(2./R.y,-2./R.y,d)*(.6+.6*clamp(y/h,0.,1.));o+=c*exp(-max(d,0.)*38.)*.25*(.3+nivel);float e=abs(r-r0+.018);o+=A*(smoothstep(3./R.y,0.,e-.001)*.9+exp(-e*70.)*.4*(.4+bajo));if(r<r0-.018){float m=M(u*5.+vec2(t*.1,-t*.07)+bajo);o+=mix(A,B,m)*.34*smoothstep(.25,.9,m)*(.45+bajo*.9);}return o;}
vec3 aurora(vec2 u){vec3 o=vec3(0.);for(int i=0;i<5;i++){float f=float(i),x=u.x*(.7+f*.14)+f*3.7,y0=-.10+f*.06+.20*(M(vec2(x+t*.05,t*.06+f))-.5)*2.,s=L(abs(fract(x*.21+f*.17)*2.-1.)),al=(.16+.55*s)*(.6+.5*N(vec2(x*9.+t*.3,f))),y=u.y-y0;float c=smoothstep(-.02,.012,y)*exp(-max(y,0.)/max(al*.55,.02));float ra=.55+.45*N(vec2(x*46.+t*.5,f*9.));o+=mix(A,B,clamp(f*.22+y*1.4,0.,1.))*c*ra*(.24+.55*s);}float e=step(.9975,H(floor((u+3.)*R.y/3.)));return o+e*vec3(.5)*(.5+.5*sin(t*2.+u.x*90.))*smoothstep(-.1,.3,u.y);}
vec3 estrellas(vec2 u){vec3 o=vec3(0.);float r=length(u),a=atan(u.y,u.x);for(int i=0;i<4;i++){float f=float(i),n=70.+f*46.,k=floor((a/6.28318+.5)*n),h=H(vec2(k,f*7.+1.)),h2=H(vec2(k+31.,f*3.+5.)),p=fract(z*(.25+h*.35)+h2),q=p*p*1.25,l=.012+q*(.05+.22*bajo),w=abs(fract((a/6.28318+.5)*n)-.5)*6.28318/n*r;float s=smoothstep(.0016+q*.0028,0.,w)*smoothstep(q-l,q,r)*smoothstep(q+.004,q,r);o+=mix(vec3(1.),mix(A,B,h),.65)*s*(p*1.7);}o+=mix(A,B,.5+.5*sin(t*.2))*exp(-r*(9.-bajo*4.))*(.25+bajo*.85);return o;}
void main(){vec2 q=gl_FragCoord.xy/R,u=(gl_FragCoord.xy-.5*R)/R.y;vec3 c=fondo(u);
#if S==0
c+=barras(u,q);
#elif S==1
c+=circulo(u*max(1.,.98*R.y/R.x));
#elif S==2
c+=aurora(u);
#else
c=c*.6+estrellas(u);
#endif
c*=1.-.35*dot(u,u);c+=(H(gl_FragCoord.xy+fract(t))-.5)/255.;gl_FragColor=vec4(c,1.);}`.replace(/\bS==/g,'%S%==');
function S(q,s){const x=g.createShader(q);g.shaderSource(x,s);g.compileShader(x);if(!g.getShaderParameter(x,g.COMPILE_STATUS))throw g.getShaderInfoLog(x);return x}
let U,vivo=true,ve=new Float32Array(32),va=new Float32Array(32),z=0,an=0,ult=0,ba=0,ni=0;
try{const p=g.createProgram();g.attachShader(p,S(g.VERTEX_SHADER,'attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}'));g.attachShader(p,S(g.FRAGMENT_SHADER,F));g.linkProgram(p);if(!g.getProgramParameter(p,g.LINK_STATUS))throw g.getProgramInfoLog(p);g.useProgram(p);g.bindBuffer(g.ARRAY_BUFFER,g.createBuffer());g.bufferData(g.ARRAY_BUFFER,new Float32Array([-1,-1,3,-1,-1,3]),g.STATIC_DRAW);g.enableVertexAttribArray(0);g.bindAttribLocation(p,0,'p');g.vertexAttribPointer(g.getAttribLocation(p,'p'),2,g.FLOAT,false,0,0);U=n=>g.getUniformLocation(p,n);U={R:U('R'),t:U('t'),z:U('z'),bajo:U('bajo'),nivel:U('nivel'),b:U('b'),A:U('A'),B:U('B')};g.uniform3f(U.A,.3,.7,1);g.uniform3f(U.B,.7,.3,1)}catch(e){W.postMessage('dibujo: '+e);throw e}
W.addEventListener('message',e=>{const m=e.data,x=m.slice(1).split(',').map(Number);if(m[0]=='v')ve.set(x);else if(m[0]=='c'){g.uniform3f(U.A,x[0],x[1],x[2]);g.uniform3f(U.B,x[3],x[4],x[5])}else if(m[0]=='p')vivo=false;else if(m[0]=='s'&&!vivo){vivo=true;an=performance.now();requestAnimationFrame(P)}});
let cuadros=0;function P(n){if(!vivo)return;requestAnimationFrame(P);if(n-ult<(ni>.01?23:45))return;const d=Math.min(.1,(n-an)/1000);an=ult=n;let s=0;for(let i=0;i<32;i++){const q=ve[i]-va[i];va[i]+=q*(1-Math.exp(-d*(q>0?26:6)));s+=va[i]}const b=(va[1]+va[2]+va[3]+va[4])/4;ba+=(b-ba)*(1-Math.exp(-d*(b>ba?22:5)));ni=s/32;z+=d*(.22+ba*1.5);
const e=Math.min(1,1600/innerWidth)*devicePixelRatio,w=Math.max(2,innerWidth*Math.min(e,1.0)|0),h=Math.max(2,innerHeight*Math.min(e,1.0)|0);if(k.width!=w||k.height!=h){k.width=w;k.height=h}g.viewport(0,0,w,h);g.uniform2f(U.R,w,h);g.uniform1f(U.t,(n/1000)%3600);g.uniform1f(U.z,z);g.uniform1f(U.bajo,ba);g.uniform1f(U.nivel,ni);g.uniform1fv(U.b,va);g.drawArrays(g.TRIANGLES,0,3);cuadros++}requestAnimationFrame(P);W.postMessage('lista');</script>";
    }
}
