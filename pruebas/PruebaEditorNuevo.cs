// Editor nuevo (WebView2): monta un proyecto de verdad con clips hechos con ffmpeg, usa las funciones como un usuario
// (ratón y teclado de verdad, por el protocolo de Edge), exporta y compara lo exportado con la vista previa.
// Todo fuera de la pantalla, mudo y con sus propias carpetas (EXE_EDI_DIR). Capturas en %TEMP%\exe_pruebas\editor2.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaEditorNuevo
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "editor2");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { lock (log) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static string C(string n) => Path.Combine(Sal, "clips", n);
        static string N(double x) => x.ToString("0.####", CultureInfo.InvariantCulture);
        static void Ff(params string[] a)
        {
            using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, Util.Args(new[] { "-y", "-nostdin", "-v", "error" }.Concat(a))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true }))
            { var e = p.StandardError.ReadToEnd(); p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("ffmpeg: " + e); }
        }
        static string FfTxt(params string[] a)
        {
            using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, Util.Args(new[] { "-nostdin", "-hide_banner" }.Concat(a))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true }))
            { var e = p.StandardError.ReadToEnd(); p.WaitForExit(); return e; }
        }
        // nivel medio (dB) de un trozo del sonido, solo en la frecuencia f
        static double Db(string r, double a, double b, int f = 0)
        {
            var t = FfTxt("-i", r, "-vn", "-af", (f > 0 ? string.Concat(Enumerable.Repeat($"bandpass=f={f}:width_type=h:w=80,", 3)) : "") + $"atrim={N(a)}:{N(b)},volumedetect", "-f", "null", "-");
            var m = System.Text.RegularExpressions.Regex.Match(t, @"mean_volume: (-?[\d.]+|-inf)"); return m.Success && m.Groups[1].Value != "-inf" ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : -99;
        }

        static EditorVista V => EditorNuevo.Vista;
        // ejecuta JS (con await) en la página y devuelve lo que devuelva
        static int num;
        static async Task<object> J(string cod, int ms = 60000)
        {
            var k = "__r" + ++num; await V.Js($"window.{k}=undefined;(async()=>{{{cod}}})().then(v=>{{window.{k}=JSON.stringify({{v}})}},e=>{{window.{k}=JSON.stringify({{e:String(e&&e.stack||e)}})}});0");
            int t = App.Ahora + ms; var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            while (App.Ahora < t)
            {
                var r = await V.Js("window." + k);
                if (r != null && r != "null" && r != "undefined") { var d = D.Dic(js.DeserializeObject(js.Deserialize<string>(r))); if (d.ContainsKey("e")) throw new Exception("JS: " + d["e"] + "\n   en: " + cod); return D.Get(d, "v"); }
                await Task.Delay(60);
            }
            throw new Exception("JS tarda demasiado: " + cod);
        }
        static async Task<double> Jn(string c) => D.Num(await J("return " + c), double.NaN);
        static async Task<string> Js(string c) => D.Str(await J("return " + c));
        static async Task<bool> Jb(string c) => await J("return !!(" + c + ")") is bool b && b;
        static async Task Foto(string n) { await Task.Delay(250); await V.Foto(Path.Combine(Sal, n + ".png")); }
        static async Task Raton(string tipo, double x, double y, int mod = 0, int botones = 1) => await V.Cdp("Input.dispatchMouseEvent", $"{{\"type\":\"{tipo}\",\"x\":{N(x)},\"y\":{N(y)},\"button\":\"{(tipo == "mouseMoved" && botones == 0 ? "none" : "left")}\",\"buttons\":{(tipo == "mouseReleased" ? 0 : botones)},\"clickCount\":1,\"modifiers\":{mod}}}");
        static async Task Arrastrar(double x, double y, double x2, double y2, int mod = 0) { await Raton("mouseMoved", x, y, mod, 0); await Raton("mousePressed", x, y, mod); for (int i = 1; i <= 8; i++) await Raton("mouseMoved", x + (x2 - x) * i / 8, y + (y2 - y) * i / 8, mod); await Raton("mouseReleased", x2, y2, mod); await Task.Delay(80); }
        static async Task Tecla(string key, string code, int vk, int mod = 0) { foreach (var t in new[] { "rawKeyDown", "keyUp" }) await V.Cdp("Input.dispatchKeyEvent", $"{{\"type\":\"{t}\",\"key\":\"{key}\",\"code\":\"{code}\",\"windowsVirtualKeyCode\":{vk},\"modifiers\":{mod}}}"); await Task.Delay(80); }
        static double Dif(string a, string b)
        {
            using (var x = new Bitmap(a)) using (var y0 = new Bitmap(b)) using (var p = new Bitmap(x, 160, 90)) using (var q = new Bitmap(y0, 160, 90))
            { double s = 0; for (int i = 0; i < 160; i++) for (int j = 0; j < 90; j++) { var c = p.GetPixel(i, j); var d = q.GetPixel(i, j); s += Math.Abs(c.R - d.R) + Math.Abs(c.G - d.G) + Math.Abs(c.B - d.B); } return s / (160 * 90 * 3); }
        }

        static void Clips()
        {
            Directory.CreateDirectory(Path.Combine(Sal, "clips"));
            Ff("-f", "lavfi", "-i", "testsrc2=s=1280x720:r=30:d=6", "-f", "lavfi", "-i", "sine=f=440:d=6", "-c:v", "libx264", "-preset", "ultrafast", "-pix_fmt", "yuv420p", "-c:a", "aac", C("uno.mp4"));
            Ff("-f", "lavfi", "-i", "mandelbrot=s=1280x720:r=25", "-f", "lavfi", "-i", "sine=f=1000:d=5", "-t", "5", "-c:v", "mpeg4", "-q:v", "4", "-c:a", "mp3", C("dos viejo.avi"));
            Ff("-f", "lavfi", "-i", "color=red@0:s=200x200:r=12:d=2,format=rgba,geq=r=255:g=180:b=0:a='if(lt(hypot(X-100,Y-100),40+40*T),255,0)',split[a][b];[a]palettegen=reserve_transparent=1[p];[b][p]paletteuse", C("pelota.gif"));
            Ff("-f", "lavfi", "-i", "gradients=s=1600x900:c0=0x204080:c1=0xff9040:x0=0:y0=0:x1=1600:y1=900:d=1", "-frames:v", "1", C("foto #1.png"));
            Ff("-f", "lavfi", "-i", "sine=f=200:d=12", "-c:a", "libmp3lame", C("musica.mp3"));
            Ff("-f", "lavfi", "-i", "color=0x00ff00:s=640x360:r=30:d=4,drawbox=x=220:y=80:w=200:h=200:c=blue:t=fill", "-c:v", "libx264", "-pix_fmt", "yuv420p", C("verde.mp4"));
            Ff("-display_rotation", "90", "-i", C("uno.mp4"), "-t", "2", "-c", "copy", C("movil.mp4"));
            Ff("-f", "lavfi", "-i", "testsrc2=s=1920x1080:r=30:d=30,noise=alls=12:allf=t", "-f", "lavfi", "-i", "sine=f=300:d=30", "-c:v", "libx264", "-preset", "ultrafast", "-b:v", "30M", "-pix_fmt", "yuv420p", "-c:a", "aac", C("grande.mp4"));
            File.WriteAllText(C("letra.srt"), "1\r\n00:00:01,000 --> 00:00:02,500\r\nHola, ¿qué tal?\r\n\r\n2\r\n00:00:03,000 --> 00:00:04,000\r\nSegunda línea\r\n");
        }

        // transiciones de la colección, efectos, capas, letras animadas y sonidos
        static async Task Extras()
        {
            int t0 = App.Ahora;
            // todas las transiciones: compilan, empiezan en el clip A, acaban en el B y cuánto destellan
            var r = D.Dic(await J(@"const {X,GLT}=ED,c=new OffscreenCanvas(160,90),s=new OffscreenCanvas(8,8),k=s.getContext('2d',{willReadFrequently:true});k.imageSmoothingQuality='high';
                const lee=()=>{k.globalCompositeOperation='copy';k.drawImage(c,0,0,8,8);const d=k.getImageData(0,0,8,8).data,l=[];for(let i=0;i<256;i+=4)l.push((d[i]*.299+d[i+1]*.587+d[i+2]*.114)/255);return l;},dif=(a,b)=>a.reduce((m,v,i)=>m+Math.abs(v-b[i]),0)/64;
                const pon=i=>{const q=c.getContext('2d');q.globalCompositeOperation='copy';q.drawImage(i,0,0,160,90);return lee();},A=pon(X.dia()),B=pon(X.noche()),o={malas:[],ini:[],fin:[],quietas:[],rayos:[],n:0};
                for(const t of GLT){const id='gl:'+t.id;if(!X.pintaTrans(c,id,0)){o.malas.push(t.id);continue;}o.n++;const a=dif(lee(),A);if(a>.04)o.ini.push(t.id+' '+a.toFixed(2));X.pintaTrans(c,id,1);const b=dif(lee(),B);if(b>.04)o.fin.push(t.id+' '+b.toFixed(2));
                  const u=Array.from({length:64},()=>({e:null,d:0,n:0}));let mov=0;for(let j=0;j<=30;j++){X.pintaTrans(c,id,j/30);const l=lee();if(j==15)mov=Math.min(dif(l,A),dif(l,B));l.forEach((v,i)=>{const q=u[i];if(q.e==null){q.e=v;return;}if(q.d>=0&&v>q.e||q.d<=0&&v<q.e){if(Math.abs(v-q.e)>.1&&!q.d)q.d=Math.sign(v-q.e);if(q.d)q.e=v;}else if(Math.abs(v-q.e)>.1){q.d=-q.d;q.e=v;q.n++;}});}
                  if(u.filter(q=>q.n>=4).length>=16)o.rayos.push(t.id);if(o.n%15==0)await new Promise(r=>setTimeout(r));}
                o.rotos=globalThis.__rotos||[];return o;", 590000));
            string Li(string q) => string.Join(", ", D.Lista(r[q]).Select(x => D.Str(x)));
            Ok(D.Num(r["n"]) == 477 && Li("malas") == "", $"las 477 transiciones funcionan ({(App.Ahora - t0) / 1000} s). Rotas: {Li("malas")}"); L("   no empiezan en A: " + Li("ini")); L("   no acaban en B: " + Li("fin")); L("   destellan: " + Li("rayos")); L("   errores: " + Li("rotos"));
            Ok(await Jb("!" + new JavaScriptSerializer().Serialize(D.Lista(r["rayos"])) + ".some(i=>!ED.GLT.find(g=>g.id===i).c.includes('rayos'))"), "las que destellan están avisadas con ⚡");
            var ef = await Js(@"(()=>{const c=new OffscreenCanvas(160,90),m=[];for(const e of ED.EFECTOS)if(!ED.X.pintaEfecto(c,e[0],1))m.push(e[0]);return ED.EFECTOS.length+' efectos. Rotos: '+m.join(', ')+(globalThis.__rotos||[]).join(' | ')})()"); Ok(ef.EndsWith("Rotos: "), ef);
            foreach (var q in new[] { "transiciones", "efectos" }) File.WriteAllBytes(Path.Combine(Sal, q + ".jpg"), Convert.FromBase64String(D.Str(await J($"return await ED.X.hoja('{q}')", 590000))));

            // en un proyecto de verdad: dos clips, transición de la colección, efecto en un clip, capa encima, letras animadas
            await J(@"const {S,N,crear}=ED;await ED.guardar();window.ANT=S.p.id;N.cambiar(()=>{S.p.items=[];});const u=S.p.medios.find(m=>m.nombre.startsWith('uno'));const a=ED.anadirMedio(u),b=ED.anadirMedio(u);window.XA=a.id;window.XB=b.id;N.cambiar(()=>{a.dur=3;b.ini=3;b.dur=3;b.filtros={tono:120};});N.elegir(b.id);ED.M.ir(3,false);ED.verPest('transiciones');");
            await Task.Delay(1200); Ok(await Jn("document.querySelectorAll('#panel .tj').length") == 493, "el panel enseña las 493 transiciones"); await Foto("20_transiciones");
            await J("const b=document.querySelector('.busca');b.value='cubo';b.dispatchEvent(new Event('input'))"); await Task.Delay(300); int nb = (int)await Jn("document.querySelectorAll('#panel .tj').length"); Ok(nb > 0 && nb < 60, $"buscar «cubo» deja {nb}");
            double bx = await Jn("document.querySelector('#panel .tj').getBoundingClientRect().left+40"), by = await Jn("document.querySelector('#panel .tj').getBoundingClientRect().top+30"); await Raton("mouseMoved", bx, by, 0, 0); await Task.Delay(700); Ok(await Jb("document.querySelector('.tj canvas.vivo')"), "con el ratón encima se mueve"); await Foto("21_buscar");
            await Raton("mousePressed", bx, by); await Raton("mouseReleased", bx, by); await Task.Delay(300); Ok(await Jb("ED.N.item(XB).entra.tipo.startsWith('gl:')"), "pulsarla la pone en el corte: " + await Js("ED.X.nombreTrans(ED.N.item(XB).entra.tipo)"));
            await J("ED.ponerTrans('gl:'+ED.GLT.find(g=>/cube/i.test(g.id)).id);ED.M.ir(3,false)"); await Task.Delay(900); await Foto("22_cubo");
            await J("const s=ED.S.prefs;s.fav=['gl:'+ED.GLT[3].id];await ED.M.pide('prefs',{json:JSON.stringify(s)})"); Ok(File.Exists(Path.Combine(EditorNuevo.Datos, "prefs.json")) && await Jn("JSON.parse((await ED.M.pide('hola')).prefs).fav.length") == 1, "las favoritas se guardan");
            await J("ED.N.elegir(XA);ED.M.ir(1,false);ED.verPest('efectos')"); await Task.Delay(900); await Foto("23_efectos"); await J("[...document.querySelectorAll('.tj')].find(b=>b.title==='Lluvia').click()"); Ok(await Jn("ED.N.item(XA).efectos.lluvia") == 70, "un efecto se pone en el clip elegido"); await Task.Delay(700); await Foto("24_lluvia");
            await J("ED.extras.ver.modo='todo';ED.verPest('efectos');[...document.querySelectorAll('.tj')].find(b=>b.title==='Cinta VHS').click()"); Ok(await Js("ED.N.uno().tipo") == "efecto" && await Jb("ED.S.p.pistas[0].id===ED.N.uno().pista"), "una capa de efecto queda arriba del todo");
            await J("const {N,crear}=ED;N.cambiar(()=>{const e=N.uno();e.pos=0;e.dur=2;});window.FXI=N.uno().id;ED.M.ir(.2,false);ED.anadirEnCabezal(crear('texto',{texto:'Letras que caen',aEntra:'lluvia',aDur:1,aBucle:'arcoiris',dur:5}));ED.M.ir(.8,false)"); await Task.Delay(900); await Foto("25_capa_y_letras");
            foreach (var an in new[] { "caer", "grande", "puerta", "borroso", "latigazo", "letras", "salto", "giroletras" }) await J($"ED.N.cambiar(()=>{{ED.N.uno().aEntra='{an}'}});ED.M.ir(.6,false)"); foreach (var an in new[] { "flotar", "latido", "balanceo", "temblar", "girar", "parpadeo", "acercar", "alejar", "pasear", "nervios", "ola" }) await J($"ED.N.cambiar(()=>{{ED.N.uno().aBucle='{an}'}});ED.M.ir(2.2,false)"); await Task.Delay(500); await Foto("26_ola");
            Ok(await Jb("(()=>{ED.N.elegir(FXI);return document.querySelector('#props').textContent.includes('Cinta VHS')&&!document.querySelector('#props').textContent.includes('Horizontal')})()"), "las propiedades de la capa enseñan su efecto"); await Foto("27_props_capa");
            await J("ED.verPest('texto')"); await Task.Delay(500); await Foto("28_estilos"); await J("ED.verPest('filtros')"); await Task.Delay(400); await Foto("29_filtros"); await J("ED.verPest('sonidos')"); await Task.Delay(300); await Foto("30_sonidos");
            int n0 = (int)await Jn("ED.S.p.items.length"); await J("await ED.extras.ponSonido('Golpe',[3]);await ED.extras.ponSonido('Golpe',[4.5])"); Ok(await Jn("ED.S.p.items.length") == n0 + 2 && await Jn("ED.S.p.medios.filter(m=>m.nombre==='Golpe.wav').length") == 1, "un efecto de sonido se crea una vez y se pone dos");
            var sm = D.Lista(await J("const X2=await import('./sonidos.js'),m=[];for(const n of X2.SONIDOS){const b=await X2.crearSonido(n);let p=0,e=0;const d=b.getChannelData(0);for(const v of d){p=Math.max(p,Math.abs(v));e+=v*v;}if(!(p>.3&&p<=1&&Math.sqrt(e/d.length)>.005&&!d.some(isNaN)))m.push(n+' '+p.toFixed(2));}return m;", 120000)); Ok(sm.Count() == 0, "los sonidos suenan (nivel). Mal: " + string.Join(", ", sm));
            // exportar con todo eso y comparar
            await J("ED.N.cambiar(()=>{ED.N.item(XB).entra={tipo:'gl:'+ED.GLT.find(g=>/cube/i.test(g.id)).id,dur:1};ED.N.item(XB).efectos={comic:80};ED.N.item(XB).aBucle='latido'});ED.N.elegir([])"); var car = Path.Combine(Sal, "salida2"); Directory.CreateDirectory(car); File.WriteAllText(Path.Combine(EditorNuevo.Datos, "carpeta.txt"), car);
            t0 = App.Ahora; var ruta = await Js("(await ED.hacer({formato:'mp4',w:1280,h:720,fps:30,calidad:'alta',carpeta:''}))?.ruta"); Ok(ruta != null, $"se exporta con efectos en {(App.Ahora - t0) / 1000.0:0.0} s"); await J("document.querySelector('#tapa').hidden=true"); if (ruta == null) return;
            foreach (var q in new[] { 0.5, 1.4, 2.8, 3.2, 5.0 })
            {
                double q2 = Math.Floor(q * 30) / 30 + 0.001; var png = Path.Combine(Sal, $"fx_{N(q)}.png"); Ff("-ss", N(Math.Max(0, q2 - 0.0165)), "-i", ruta, "-frames:v", "1", png);
                await J($"ED.M.ir({N(q2)},false)"); await Task.Delay(900); await J($"const {{S}}=ED,c=new OffscreenCanvas(1280,720);ED.pintar(c.getContext('2d'),S.p,S.t,ED.M.fuente,1280/S.p.w);const b=await c.convertToBlob({{type:'image/png'}});await fetch('/'+ED.M.CLAVE+'/captura?n=fx_{N(q)}',{{method:'POST',body:b}})");
                double dif = Dif(Path.Combine(car, $"fx_{N(q)}.png"), png); Ok(dif < 6, $"con efectos, lo exportado es igual que la vista previa en {q} s ({dif:0.0} de 255)");
            }
            Ok(Db(ruta, 3, 3.3, 60) > Db(ruta, 2, 2.9, 60) + 10, "el golpe suena en su sitio");
            // fluidez al reproducir
            await J("let n=0;ED.M.ir(0,true);const t=performance.now();await new Promise(ok=>{const f=()=>{n++;performance.now()-t<5500?requestAnimationFrame(f):ok()};f()});window.FL2=n/5.5;ED.M.ir(0,false)"); Ok(await Jn("FL2") > 25, $"con efectos se reproduce a {await Jn("FL2"):0} cuadros/s");
            await J("const {S,N}=ED;ED.verPest('transiciones');N.elegir([]);[...document.querySelectorAll('#panel button')].find(b=>b.textContent.includes('DISTINTA')).click()"); Ok(await Jb("ED.N.item(XB).entra&&!document.querySelector('#aviso').classList.contains('mal')"), "una al azar en cada corte");
        }

        // pistas como en CapCut (empieza con una, salen solas) y el cambiador de voz: vista previa igual que lo exportado
        // fotos para el README: un proyecto de ejemplo (todo hecho aquí con ffmpeg y la voz de Windows) con varias skins
        static async Task FotosReadme(VentanaPanel p)
        {
            var fd = Path.Combine(Sal, "fotos_readme"); Directory.CreateDirectory(fd); string F(string n) => Path.Combine(Sal, "clips", n);
            if (!File.Exists(F("Atardecer.mp4")))
            {
                const string Mus = "aevalsrc='0.16*sin(2*PI*220*t)*(0.6+0.4*sin(2*PI*1*t))+0.12*sin(2*PI*277.2*t)*(0.6+0.4*sin(2*PI*0.5*t))+0.1*sin(2*PI*329.6*t)+0.06*sin(2*PI*440*t)*(0.5+0.5*sin(2*PI*4*t))':s=48000:d=";
                Ff("-f", "lavfi", "-i", "gradients=s=1920x1080:c0=0xff7e5f:c1=0xfeb47b:c2=0x6a3093:c3=0x1e3c72:n=4:speed=0.03:r=30:d=6", "-f", "lavfi", "-i", Mus + "6", "-c:v", "libx264", "-preset", "veryfast", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", F("Atardecer.mp4"));
                Ff("-f", "lavfi", "-i", "mandelbrot=s=1920x1080:r=30:start_scale=2:end_scale=0.02", "-f", "lavfi", "-i", Mus + "6", "-t", "6", "-c:v", "libx264", "-preset", "veryfast", "-pix_fmt", "yuv420p", "-c:a", "aac", F("Fractal.mp4"));
                Ff("-f", "lavfi", "-i", "gradients=s=1920x1080:c0=0x00c9ff:c1=0x92fe9d:c2=0x0b1d3a:c3=0x7f00ff:n=4:type=radial:speed=0.04:r=30:d=6", "-f", "lavfi", "-i", Mus + "6", "-c:v", "libx264", "-preset", "veryfast", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", F("Aurora.mp4"));
                Ff("-f", "lavfi", "-i", Mus + "18", "-c:a", "libmp3lame", "-b:a", "192k", F("Música chill.mp3"));
                var vz = F("_voz.wav"); using (var sy = new System.Speech.Synthesis.SpeechSynthesizer()) { sy.SetOutputToWaveFile(vz); sy.Speak("Bienvenidos a mi canal. Hoy os enseño el editor de vídeo de cool gui: transiciones, efectos, voces y mucho más."); }
                Ff("-i", vz, "-f", "lavfi", "-i", "anoisesrc=c=pink:a=0.04:d=12", "-filter_complex", "[0]aresample=48000[v];[1]aresample=48000[n];[v][n]amix=inputs=2:normalize=0:duration=first[a]", "-map", "[a]", F("Mi voz.wav"));
            }
            foreach (var f in new[] { "Atardecer.mp4", "Fractal.mp4", "Aurora.mp4", "Música chill.mp3", "Mi voz.wav" })
            { int n0 = (int)await Jn("ED.S.p.medios.length"); EditorNuevo.Mostrar(F(f)); for (int q = 0; q < 80 && await Jn("ED.S.p.medios.length") == n0 && !await Jb($"ED.S.p.medios.some(m=>m.nombre==='{f}')"); q++) await Task.Delay(200); }
            await J(@"const {S,N,crear}=ED; await ED.guardar();
                const med=S.p.medios.filter(m=>['Atardecer.mp4','Fractal.mp4','Aurora.mp4','Música chill.mp3','Mi voz.wav'].includes(m.nombre));
                const p=N.nuevoProyecto('Mi primer vídeo'); p.medios=structuredClone(med); ED.ponerProyecto(p); const M=n=>S.p.medios.find(m=>m.nombre===n);
                ED.M.ir(0,false); const a=ED.anadirMedio(M('Atardecer.mp4')), b=ED.anadirMedio(M('Fractal.mp4')), c=ED.anadirMedio(M('Aurora.mp4'));
                const g=ED.GLT.find(x=>/cube/i.test(x.id))||ED.GLT[3], g2=ED.GLT.find(x=>/swirl|ripple/i.test(x.id))||ED.GLT[8];
                N.elegir(b.id); ED.ponerTrans('gl:'+g.id); N.elegir(c.id); ED.ponerTrans('gl:'+g2.id);
                N.cambiar(()=>{ c.efectos={purpurina:70}; b.efectos={resplandor:60}; });
                ED.M.ir(0,false); const mu=ED.anadirMedio(M('Música chill.mp3')); N.cambiar(()=>{mu.pos=0;mu.vol=.6;mu.fSale=2;});
                const v=ED.anadirMedio(M('Mi voz.wav')); N.cambiar(()=>{v.pos=1;v.limpia='normal';v.vozMod='narrador';}); window.FV=v.id; window.FA=a.id;
                const E=n=>ED.ESTILOS.find(e=>e[0]===n)[1];
                ED.M.ir(.3,false); ED.anadirEnCabezal(crear('texto',{texto:'MI PRIMER VÍDEO',...E('YouTube'),dur:5.5,aEntra:'pop',aDur:.6}));
                ED.M.ir(6.5,false); ED.anadirEnCabezal(crear('texto',{texto:'¡suscríbete!',...E('Neón'),dur:4,y:300}));
                ED.M.ir(12.5,false); ED.anadirEnCabezal(crear('efecto',{efectos:{lluvia:60},dur:4}));
                N.elegir(FA); ED.L.verTodo();");
            await Task.Delay(1500);
            // carpeta de mentira para la ventana de exportar (que no salga el nombre de usuario de Windows)
            const string Falsa = @"C:\c00lgui_fotos\Vídeos"; Directory.CreateDirectory(Falsa); File.WriteAllText(Path.Combine(EditorNuevo.Datos, "carpeta.txt"), Falsa); await J(@"ED.S.info.carpeta='C:\\c00lgui_fotos\\Vídeos'");
            async Task Toma(string n, string js, int ms = 1400) { await J(js); await Task.Delay(ms); await Foto("fotos_readme/" + n); L("foto " + n); }
            const string Ver = "ED.M.ir(2.6,false);";
            foreach (var sk in new[] { "SeaDrive", "Kasane Teto", "c00lgui" })   // c00lgui la última: sus fotos cambian el proyecto
            {
                if (!App.Skins.ContainsKey(sk)) continue;
                for (int i = 0; i < 60 && p.Ocupado; i++) await Task.Delay(200); if (p.SkinNombre != sk) { p.AplicarSkin(sk); await Task.Delay(1500); }
                var s = sk.ToLowerInvariant().Replace(' ', '_');
                await Toma("editor_" + s, "ED.verPest('medios');ED.N.elegir(FA);ED.verProp('pos');" + Ver, 2500);
                if (sk != "c00lgui") continue;
                await Toma("editor_plantillas", "const {S,N,PZ}=ED;ED.verPest('plantillas');N.S.t=2;PZ.ponerJuntas(PZ.titulo(0));ED.M.ir(4.2,false)");
                await Toma("editor_suscribete", "const {S,N,PZ}=ED;ED.ORDENES.deshacer();N.S.t=6.6;PZ.ponerJuntas(PZ.titulo(3));PZ.ponerJuntas([PZ.barra()]);ED.M.ir(8.4,false)");
                await Toma("editor_cuenta", "const {S,N,PZ}=ED;ED.ORDENES.deshacer();ED.ORDENES.deshacer();N.S.t=1;PZ.ponerJuntas([Object.assign(PZ.NUMEROS[0][2](1),{y:-320})]);ED.verProp('texto');ED.M.ir(4.2,false)");
                await Toma("editor_pantallas", "const {S,N,PZ}=ED;ED.ORDENES.deshacer();window.FC=JSON.stringify(S.p);PZ.repartir(N.dePista(N.principal().id).slice(0,3),PZ.REPARTOS[4][2]);ED.M.ir(3,false)", 2200); await J("ED.ponerProyecto(JSON.parse(window.FC))");
                await Toma("editor_transiciones", "ED.verPest('transiciones');ED.N.elegir(ED.S.p.items.find(i=>i.entra).id);ED.verProp('anim');ED.M.ir(6.3,false)");
                await Toma("editor_efectos", "ED.verPest('efectos');ED.N.elegir(ED.S.p.items.find(i=>i.efectos?.purpurina).id);ED.verProp('ajustes');ED.M.ir(14,false)");
                await Toma("editor_voces", "ED.verPest('voces');ED.N.elegir(FV);ED.verProp('audio');ED.M.ir(3,false)");
                await Toma("editor_texto", "ED.verPest('texto');ED.N.elegir(ED.S.p.items.find(i=>i.tipo==='texto').id);ED.verProp('texto');" + Ver);
                await Toma("editor_bajar", "ED.verPest('bajar');ED.BJ.E.texto='big buck bunny';ED.verPest('bajar');document.querySelector('#panel .buscar button').click();" + Ver, 200);
                for (int i = 0; i < 200 && !await Jb("ED.BJ.E.resultados"); i++) await Task.Delay(200); await Task.Delay(3000); await Foto("fotos_readme/editor_bajar"); L("foto editor_bajar");
                await Toma("editor_exportar", "document.body.classList.remove('grande');ED.ajustarVista();ED.verPest('medios');ED.ventanaExportar();", 1000); await J("document.querySelector('#tapa').hidden=true");
                // lo automático (los subtítulos solo si está la IA en EXE_MOTOR\\subtitulos)
                await J("ED.N.cambiar(()=>{ED.S.p.rango={a:1,b:9}});ED.ventanaExportar()"); await Pulsa("#caja", "QUE QUEPA EN"); await Toma("editor_que_quepa", "0", 600); await J("document.querySelector('#tapa').hidden=true;ED.N.cambiar(()=>{delete ED.S.p.rango})");
                Habla(); EditorNuevo.Mostrar(C("habla.wav")); await Hasta("ED.S.p.medios.some(m=>m.nombre==='habla.wav')");
                await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=S.p.items.filter(i=>i.id!==FV&&N.medio(i.medio)?.nombre!=='habla.wav')});ED.M.ir(0,false);const h=ED.anadirMedio(S.p.medios.find(m=>m.nombre==='habla.wav'));N.cambiar(()=>{h.pos=0});window.FH=h.id;N.elegir(FH);ED.M.ir(1,false)");
                await Toma("editor_silencios", "ED.verPest('medios');ED.verProp('audio');ED.AU.verSilencios(ED.N.item(FH))", 1800); await Pulsa("#caja", "CANCELAR");
                if (Subs.HayModelo(Subs.Modelos[0]))
                {
                    await J("ED.S.prefs.auto={modelo:'buena',forma:'cortos'};ED.verPest('subtitulos')"); await J("return await ED.AU.crearSubs(true)", 200000); await J("document.querySelector('#aviso').hidden=true;ED.N.cambiar(()=>{ED.S.p.items=ED.S.p.items.filter(i=>i.auto||i.tipo!=='texto')});ED.N.elegir(ED.S.p.items.find(i=>i.auto).id);ED.L.verTodo()");
                    await Toma("editor_subtitulos", "ED.M.ir(ED.S.p.items.filter(i=>i.auto)[1].pos+.3,false)", 5000);
                }
                await J("ED.N.elegir([]);ED.M.ir(2,false);ED.AU.verGrabar()"); await Hasta("ED.AU.micro&&!document.querySelector('#caja .pie .fuerte').disabled"); await Pulsa("#caja .pie", "GRABAR"); await Hasta("document.querySelector('#rec b')?.textContent.startsWith('Grabando')"); await Task.Delay(1900); await Foto("fotos_readme/editor_grabar"); await J("ED.AU.parar(true)");
            }
            await J("ED.verPest('medios')");
            try { Directory.Delete(@"C:\c00lgui_fotos", true); } catch { }
        }
        // pestaña DESCARGAR: buscar y bajar de YouTube de verdad (necesita internet). «Me at the zoo», 19 s
        static async Task Bajar()
        {
            const string Zoo = "jNQXAC9IVRw";
            await J("ED.verPest('bajar')"); for (int i = 0; i < 40 && !await Jb("document.querySelector('#panel .buscar input')"); i++) await Task.Delay(150);
            Ok(await Jb("document.querySelector('#pest .si')?.textContent.includes('BAJAR')&&document.querySelector('#panel .buscar input')&&document.querySelectorAll('#panel .modos button').length===4"), "la pestaña BAJAR tiene el buscador y los 4 modos");
            await Foto("50_bajar"); var dir = Path.Combine(EditorNuevo.Datos, "bajadas");
            await J("ED.BJ.E.texto='me at the zoo';document.querySelector('#panel .buscar button').click()");
            for (int i = 0; i < 300 && !await Jb("ED.BJ.E.resultados"); i++) await Task.Delay(200);
            int n = (int)await Jn("ED.BJ.E.resultados?.length||0"); Ok(n >= 3, $"buscar en YouTube da resultados ({n})");
            Ok(await Jb($"ED.BJ.E.resultados.some(r=>r.id==='{Zoo}')"), "y sale el vídeo que se buscaba");
            await Task.Delay(2500); await Foto("51_resultados");
            // solo el sonido, con el botón ⬇ de su fila
            int m0 = (int)await Jn("ED.S.p.medios.length");
            await J($"ED.BJ.E.modo='audio';ED.verPest('bajar');const i=ED.BJ.E.resultados.findIndex(r=>r.id==='{Zoo}');document.querySelectorAll('#panel .res button')[i].click()");
            for (int i = 0; i < 600 && await Js("ED.BJ.bajadas[0]?.estado") == "bajando"; i++) await Task.Delay(200);
            Ok(await Js("ED.BJ.bajadas[0].estado") == "ok", "baja el sonido: " + await Js("ED.BJ.bajadas[0].txtE"));
            Ok(await Jn("ED.S.p.medios.length") == m0 + 1 && await Jb("ED.S.p.medios.at(-1).tipo==='audio'&&ED.S.p.medios.at(-1).nombre.endsWith('.mp3')"), "y entra en MEDIOS como MP3: " + await Js("ED.S.p.medios.at(-1).nombre"));
            Ok(Directory.GetFiles(dir, "*" + Zoo + "*.mp3").Length == 1, "el MP3 está en la carpeta de descargas");
            await Foto("52_bajado_sonido");
            // vídeo, pegando el enlace
            await J($"ED.BJ.E.modo='video';ED.BJ.E.texto='https://www.youtube.com/watch?v={Zoo}';ED.verPest('bajar');document.querySelector('#panel .buscar button').click()");
            await Task.Delay(300); Ok(await Js("ED.BJ.E.texto") == "" && await Jn("ED.BJ.bajadas.length") == 2, "con un enlace pegado, el botón baja directamente");
            for (int i = 0; i < 600 && await Js("ED.BJ.bajadas[0]?.estado") == "bajando"; i++) await Task.Delay(200);
            Ok(await Js("ED.BJ.bajadas[0].estado") == "ok" && await Jb("ED.S.p.medios.at(-1).tipo==='video'&&ED.S.p.medios.at(-1).nombre.endsWith('.mp4')&&ED.S.p.medios.at(-1).audio"), "baja el vídeo con sonido y entra en MEDIOS: " + await Js("ED.BJ.bajadas[0].txtE"));
            await J("ED.verPest('medios')"); await Task.Delay(1500); await Foto("53_en_medios");
            await J("ED.anadirMedio(ED.S.p.medios.at(-1))"); Ok(await Jb("ED.S.p.items.some(x=>x.medio===ED.S.p.medios.at(-1).id)"), "lo bajado se puede poner en la línea");
            // cancelar uno largo a medias: no deja trozos
            await J("ED.BJ.nueva('https://www.youtube.com/watch?v=aqz-KE-bpKQ','largo','video');ED.verPest('bajar')");
            for (int i = 0; i < 300 && await Jn("ED.BJ.bajadas[0].pct") <= 0.01 && await Js("ED.BJ.bajadas[0].estado") == "bajando"; i++) await Task.Delay(200);
            await Foto("54_bajando"); L("   a medias: " + await Js("ED.BJ.bajadas[0].txtE"));
            await J("document.querySelector('#panel .baja .x').click()");
            for (int i = 0; i < 100 && await Js("ED.BJ.bajadas[0].estado") == "bajando"; i++) await Task.Delay(200);
            Ok(await Js("ED.BJ.bajadas[0].txtE") == "cancelada", "✖ cancela la descarga: " + await Js("ED.BJ.bajadas[0].txtE"));
            await Task.Delay(1000); var restos = Directory.GetFiles(dir, "*aqz-KE-bpKQ*"); Ok(restos.Length == 0, "y no deja trozos (" + restos.Length + ")");
            await Foto("55_cancelada");
            // con IA: solo la voz (el sonido ya está bajado)
            if (EdiIa.Lista())
            {
                await J($"ED.BJ.nueva('{Zoo}','zoo','voz')");
                for (int i = 0; i < 900 && (await Js("ED.BJ.bajadas[0].estado") is string e) && (e == "bajando" || e == "ia"); i++) await Task.Delay(200);
                Ok(await Js("ED.BJ.bajadas[0].estado") == "ok" && await Jb("ED.S.p.medios.at(-1).nombre.includes('(solo voz)')"), "SOLO VOZ baja y deja la voz sola en MEDIOS: " + await Js("ED.BJ.bajadas[0].txtE"));
                await J("ED.verPest('bajar')"); await Foto("56_solo_voz");
            }
            else L("   (la IA de voces no está instalada: SOLO VOZ no se prueba)");
            // sin motor: lo dice y ofrece instalarlo
            await J("ED.BJ.E.hay=false;ED.verPest('bajar')"); await Task.Delay(500);
            Ok(await Jb("[...document.querySelectorAll('#panel button')].some(b=>b.textContent.includes('INSTALAR EL MOTOR'))"), "sin yt-dlp, ofrece instalar el motor");
            await Foto("57_sin_motor");
            await J("ED.BJ.E.hay=null;ED.verPest('bajar')");
        }
        static async Task Voces()
        {
            foreach (var (f, nom) in new[] { ("verde.mp4", "verde"), ("musica.mp3", "musica") }) if (!await Jb($"ED.S.p.medios.some(m=>m.nombre.startsWith('{nom}'))")) { EditorNuevo.Mostrar(C(f)); for (int q = 0; q < 60 && !await Jb($"ED.S.p.medios.some(m=>m.nombre.startsWith('{nom}'))"); q++) await Task.Delay(150); }
            // un proyecto nuevo con los mismos medios (ya los conoce c00lgui)
            await J("const {S,N}=ED;await ED.guardar();const p=N.nuevoProyecto('Pistas y voces');p.medios=structuredClone(S.p.medios);ED.ponerProyecto(p);ED.verPest('medios')");
            Ok(await Jn("ED.S.p.pistas.length") == 1 && await Jb("ED.S.p.pistas[0].principal"), "un proyecto nuevo empieza con una sola pista");
            await Task.Delay(400); await Foto("40_una_pista");
            await J("const {S}=ED,u=S.p.medios.find(m=>m.nombre.startsWith('uno'));window.VA=ED.anadirMedio(u).id;window.VB=ED.anadirMedio(u).id;");
            Ok(await Jn("ED.S.p.pistas.length") == 1, "dos vídeos con + van seguidos a la principal (sigue habiendo 1 pista)");
            await J("const {S,L,N}=ED,f=L.filas()[0],u=S.p.medios.find(m=>m.nombre.startsWith('verde'));window.VC=L.soltarMedio(u,300,f.y-20).id;");
            Ok(await Jn("ED.S.p.pistas.length") == 2 && await Jb("ED.N.pista(ED.N.item(VC).pista).nombre.startsWith('VÍDEO')"), "soltar un vídeo encima de la principal crea una capa nueva: " + await Js("ED.S.p.pistas.map(p=>p.nombre).join(', ')"));
            await J("ED.M.ir(1,false);ED.ORDENES.texto();window.VT=ED.N.uno().id;");
            Ok(await Jn("ED.S.p.pistas.length") == 3 && await Jb("ED.S.p.pistas[0].id===ED.N.item(VT).pista"), "un texto crea su pista arriba del todo");
            await J("const {S}=ED,m=S.p.medios.find(m=>m.nombre==='musica.mp3');window.VM=ED.anadirMedio(m).id;");
            Ok(await Jn("ED.S.p.pistas.length") == 4 && await Jb("ED.S.p.pistas[3].tipo==='audio'"), "la música crea una pista de sonido abajo");
            await J("ED.L.verTodo();ED.N.elegir([])"); await Task.Delay(500); await Foto("41_pistas_solas");
            await J("ED.L.pasando(400,30,'visual')"); await Task.Delay(300); await Foto("42_soltar_capa"); await J("ED.L.pasando(0,0,null)");
            // el botón de transición entre los dos clips, con el ratón de verdad
            await Task.Delay(200); var z = D.Arr(await J("return ED.L.zonasDe().filter(z=>z.que==='trans').map(z=>[z.x+z.w/2,z.y+z.h/2])"));
            double ly = await Jn("document.querySelector('#linea').getBoundingClientRect().top"), lx = await Jn("document.querySelector('#linea').getBoundingClientRect().left");
            Ok(z.Length == 1, "entre los dos clips sale el botón de transición");
            if (z.Length == 1) { var zz = D.Arr(z[0]).Select(q => D.Num(q, 0)).ToArray(); await Raton("mouseMoved", lx + zz[0], ly + zz[1], 0, 0); await Raton("mousePressed", lx + zz[0], ly + zz[1]); await Raton("mouseReleased", lx + zz[0], ly + zz[1]); await Task.Delay(500); Ok(await Js("ED.N.uno()?.id") == await Js("VB") && await Jb("document.querySelector('#pest .si').textContent.includes('TRANSICIÓN')&&document.querySelector('#panel .tj')"), "pulsarlo abre las transiciones para ese corte"); L("   (elegido " + await Js("ED.N.uno()?.tipo") + ", " + await Jn("document.querySelectorAll('#panel .tj').length") + " miniaturas, tapa " + await Js("String(document.querySelector('#tapa').hidden)") + ", en " + N(zz[0]) + "," + N(zz[1]) + ")"); }
            await J("ED.N.elegir(VT);ED.N.borrar()"); Ok(await Jn("ED.S.p.pistas.length") == 3, "al borrar el texto, su pista se va");
            await J("const p=ED.N.nuevoProyecto('viejo');p.pistas=[{id:'t',tipo:'visual',nombre:'TEXTO'},{id:'v2',tipo:'visual',nombre:'VÍDEO 2'},{id:'v1',tipo:'visual',nombre:'VÍDEO 1',principal:true},{id:'a1',tipo:'audio',nombre:'AUDIO 1'}];p.items=[ED.crear('texto',{pista:'t',dur:2})];delete p.items[0].vozMod;window.PV=p;ED.N.arreglarViejo(p)");
            Ok(await Js("PV.pistas.map(p=>p.nombre).join(',')") == "TEXTO,VÍDEO 1" && await Js("PV.items[0].vozMod") == "no", "un proyecto de antes pierde las pistas vacías de serie");

            // las voces: la vista previa (Web Audio, sin conexión) y ffmpeg, con la misma señal, tienen que sonar parecido
            var lista = D.Lista(await J("return ED.VZ.VOCES.map(v=>v.id)")).Select(x => D.Str(x)).ToList(); int malas = 0; var car = Path.Combine(Sal, "voces"); Directory.CreateDirectory(car);
            const string Sen = "0.3*sin(2*PI*220*t)+0.2*sin(2*PI*660*t)+0.1*sin(2*PI*1760*t)+0.05*sin(2*PI*3520*t)";
            foreach (var id in lista)
            {
                string b64 = await Js($@"(async()=>{{const oc=new OfflineAudioContext(2,96000,48000);await oc.audioWorklet.addModule(ED.M.VOZ_PROC);const bf=oc.createBuffer(2,96000,48000);for(let c=0;c<2;c++){{const d=bf.getChannelData(c);for(let i=0;i<96000;i++){{const t=i/48000;d[i]=0.3*Math.sin(2*Math.PI*220*t)+0.2*Math.sin(2*Math.PI*660*t)+0.1*Math.sin(2*Math.PI*1760*t)+0.05*Math.sin(2*Math.PI*3520*t);}}}}
                    const s=oc.createBufferSource();s.buffer=bf;const k=ED.VZ.cadena(oc,{{vozMod:'{id}',semis:0}},true);s.connect(k.i);k.o.connect(oc.destination);s.start();const b=await oc.startRendering();const n=b.length,dv=new DataView(new ArrayBuffer(44+n*4)),w=(o,x)=>{{for(let i=0;i<x.length;i++)dv.setUint8(o+i,x.charCodeAt(i))}};
                    w(0,'RIFF');dv.setUint32(4,36+n*4,true);w(8,'WAVE');w(12,'fmt ');dv.setUint32(16,16,true);dv.setUint16(20,1,true);dv.setUint16(22,2,true);dv.setUint32(24,48000,true);dv.setUint32(28,192000,true);dv.setUint16(32,4,true);dv.setUint16(34,16,true);w(36,'data');dv.setUint32(40,n*4,true);
                    for(let c=0;c<2;c++){{const d=b.getChannelData(c);for(let i=0;i<n;i++){{const v=d[i];dv.setInt16(44+i*4+c*2,Math.round(Math.max(-1,Math.min(1,isNaN(v)?0:v))*32767),true);}}}}
                    const u=new Uint8Array(dv.buffer);let q='';for(let i=0;i<u.length;i+=32768)q+=String.fromCharCode.apply(null,u.subarray(i,i+32768));return btoa(q);}})()");
                string vp = Path.Combine(car, id + "_vista.wav"), ex = Path.Combine(car, id + "_ffmpeg.wav"); File.WriteAllBytes(vp, Convert.FromBase64String(b64));
                string fil = await Js($"ED.VZ.filtroVoz({{vozMod:'{id}',semis:0}})");
                try { Ff("-f", "lavfi", "-i", $"aevalsrc={Sen}:s=48000:d=2:c=stereo", "-af", "aformat=sample_fmts=fltp:channel_layouts=stereo" + fil, "-c:a", "pcm_s16le", ex); }
                catch (Exception e) { malas++; L($"FALLA voz {id}: ffmpeg no la entiende: {e.Message}"); continue; }
                double a = Db(vp, 0.3, 1.9), b = Db(ex, 0.3, 1.9), a1 = Db(vp, 0.3, 1.9, 220), b1 = Db(ex, 0.3, 1.9, 220), a2 = Db(vp, 0.3, 1.9, 1760), b2 = Db(ex, 0.3, 1.9, 1760);
                bool bien = a > -45 && Math.Abs(a - b) < 3.5 && (Math.Abs(a1 - b1) < 6 || Math.Max(a1, b1) < a - 20) && (Math.Abs(a2 - b2) < 6 || Math.Max(a2, b2) < a - 20);
                // la de calidad (rubberband, la que se procesa una vez): que ffmpeg la entienda y suene a un volumen parecido
                string fh = await Js($"ED.VZ.filtroVoz({{vozMod:'{id}',semis:0}},48000,true,'p')"), hq = Path.Combine(car, id + "_hq.wav"); double c = -99;
                try { Ff("-f", "lavfi", "-i", $"aevalsrc={Sen}:s=48000:d=2:c=stereo", "-filter_complex", "[0:a]aformat=sample_fmts=fltp:channel_layouts=stereo" + fh + "[o]", "-map", "[o]", "-c:a", "pcm_s16le", hq); c = Db(hq, 0.3, 1.9); }
                catch (Exception e) { L($"   la de calidad falla: {e.Message}"); }
                if (Math.Abs(c - a) > 6) { bien = false; L($"   {id}: la de calidad suena a {c:0.0} dB"); }
                if (!bien) malas++; L($"   {(bien ? "bien " : "MAL  ")} {id,-12} vista {a,6:0.0} dB / ffmpeg {b,6:0.0} dB / calidad {c,6:0.0} dB · 220 Hz {a1,6:0.0}/{b1,6:0.0} · 1760 Hz {a2,6:0.0}/{b2,6:0.0}");
            }
            Ok(malas == 0, $"las {lista.Count} voces suenan igual en la vista previa que al exportar ({malas} mal)");

            // en el proyecto: la ardilla sube el tono de verdad al exportar, y en la vista previa suena
            await J("const {N,S}=ED;N.cambiar(()=>{S.p.items=S.p.items.filter(i=>i.id===VA);});N.elegir(VA);ED.M.ir(0,false);ED.verPest('voces')"); await Task.Delay(300);
            Ok(await Jn("document.querySelectorAll('#panel .voces button').length") == lista.Count, "la pestaña VOCES enseña todas las voces");
            await J("[...document.querySelectorAll('#panel .voces button')].find(b=>b.title==='Robot').click()"); Ok(await Js("ED.N.item(VA).vozMod") == "robot" && await Jb("ED.S.toca"), "pulsar «Robot» se la pone al clip y empieza a sonar");
            await J("ED.M.ir(0,false);[...document.querySelectorAll('#panel .voces button')].find(b=>b.title==='Ardilla').click();ED.M.ir(0,false)");
            await Task.Delay(500); await Foto("43_voces"); var props = await Js("document.querySelector('#props').textContent"); Ok(props.Contains("ARDILLA"), "las propiedades dicen qué voz lleva");
            await J("[...document.querySelectorAll('#props h2')].find(h=>h.textContent==='Cambiar la voz').scrollIntoView()"); await Task.Delay(200); await Foto("44_voces_props");
            // las propiedades van por pestañas: un vídeo tiene VÍDEO, AUDIO, VELOCIDAD, ANIMACIÓN y AJUSTES
            await J("ED.N.elegir(VA);ED.verProp('pos')"); await Task.Delay(200);
            Ok(await Js("[...document.querySelectorAll('#props .ppest button')].map(b=>b.textContent).join(',')") == "🖼️VÍDEO,🔊AUDIO,⏩VELOCIDAD,🎞️ANIMACIÓN,🎨AJUSTES", "un vídeo tiene sus opciones en 5 pestañas: " + await Js("[...document.querySelectorAll('#props .ppest button')].map(b=>b.textContent).join(',')"));
            Ok(await Jb("document.querySelector('#props').textContent.includes('Horizontal')&&!document.querySelector('#props').textContent.includes('Volumen')"), "VÍDEO enseña la posición y no el sonido"); await Foto("47_props_video");
            await J("[...document.querySelectorAll('#props .ppest button')].find(b=>b.textContent.includes('AUDIO')).click()"); await Task.Delay(200);
            Ok(await Jb("document.querySelector('#props').textContent.includes('Volumen')&&!document.querySelector('#props').textContent.includes('Horizontal')"), "pulsar AUDIO enseña el sonido"); await Foto("48_props_audio");
            foreach (var (pe, ft) in new[] { ("VELOCIDAD", "49_props_velocidad"), ("ANIMACIÓN", "50_props_animacion"), ("AJUSTES", "51_props_ajustes") }) { await J($"[...document.querySelectorAll('#props .ppest button')].find(b=>b.textContent.includes('{pe}')).click()"); await Task.Delay(200); await Foto(ft); }
            await J("ED.M.ir(0.5,true);await new Promise(r=>setTimeout(r,1500));window.NV=ED.M.nivel();ED.M.ir(ED.S.t,false)"); Ok(await Jn("NV") > 0.01, $"con voz cambiada se oye en la vista previa (nivel {await Jn("NV"):0.00})");
            var sal = Path.Combine(Sal, "salida_voz"); Directory.CreateDirectory(sal); File.WriteAllText(Path.Combine(EditorNuevo.Datos, "carpeta.txt"), sal);
            var rv = await Js("(await ED.hacer({formato:'wav',w:1280,h:720,fps:30,calidad:'alta',carpeta:''}))?.ruta"); await J("document.querySelector('#tapa').hidden=true");
            Ok(rv != null && Db(rv, 0.5, 2.5, 836) > Db(rv, 0.5, 2.5, 440) + 15, $"exportado con «Ardilla»: el tono sube (836 Hz {(rv == null ? 0 : Db(rv, 0.5, 2.5, 836)):0.0} dB, 440 Hz {(rv == null ? 0 : Db(rv, 0.5, 2.5, 440)):0.0} dB)");
            await J("ED.N.cambiar(()=>{const x=ED.N.item(VA);x.vozMod='no';x.semis=12;})"); var r2 = await Js("(await ED.hacer({formato:'wav',w:1280,h:720,fps:30,calidad:'alta',carpeta:''}))?.ruta"); await J("document.querySelector('#tapa').hidden=true");
            Ok(r2 != null && Db(r2, 0.5, 2.5, 880) > Db(r2, 0.5, 2.5, 440) + 15, "el tono extra (+12) sube una octava");
            Ok(await Jb("ED.M.procListo(ED.N.item(VA))"), "la voz se ha preparado con calidad y es lo que se exporta");

            // MEJORAR LA VOZ (IA): una voz (la de Windows) con ruido de fondo y zumbido; el primer segundo es solo ruido
            var limpio = C("voz_limpia.wav"); var sucia = C("voz con ruido.wav");
            if (!File.Exists(sucia))
            {
                using (var sy = new System.Speech.Synthesis.SpeechSynthesizer()) { sy.SetOutputToWaveFile(limpio); sy.Speak("Hola, esto es una prueba del editor de vídeo. Vamos a quitar el ruido de fondo y las imperfecciones de la voz."); }
                Ff("-i", limpio, "-f", "lavfi", "-i", "anoisesrc=c=pink:a=0.06:d=12", "-f", "lavfi", "-i", "sine=f=60:d=12", "-filter_complex", "[0]aresample=48000,apad=pad_dur=1,adelay=1000:all=1[v];[1]aresample=48000[n];[2]volume=0.05,aresample=48000[h];[v][n][h]amix=inputs=3:normalize=0:duration=shortest[a]", "-map", "[a]", "-ac", "1", sucia);
            }
            EditorNuevo.Mostrar(sucia); for (int q = 0; q < 60 && !await Jb("ED.S.p.medios.some(m=>m.nombre.startsWith('voz con ruido'))"); q++) await Task.Delay(200);
            await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[];});const m=S.p.medios.find(m=>m.nombre.startsWith('voz con ruido'));window.VL=ED.anadirMedio(m).id;N.elegir(VL);ED.M.ir(0,false);ED.verPest('voces')"); await Task.Delay(300);
            Ok(await Jb("[...document.querySelectorAll('#panel .grupo button')].some(b=>b.textContent==='NORMAL')"), "la pestaña VOCES tiene «Mejorar la voz con IA»");
            int t0 = App.Ahora; await J("[...document.querySelectorAll('#panel .grupo button')].find(b=>b.textContent==='NORMAL').click()");
            for (int q = 0; q < 300 && !await Jb("ED.M.procListo(ED.N.item(VL))"); q++) await Task.Delay(200);
            Ok(await Jb("ED.M.procListo(ED.N.item(VL))") && await Js("ED.N.item(VL).limpia") == "normal", $"NORMAL prepara la voz limpia ({(App.Ahora - t0) / 1000.0:0.0} s)");
            await J("ED.M.ir(0,false)"); await Task.Delay(400); await Foto("45_mejorar_voz");
            Ok((await Js("document.querySelector('#panel .estProc')?.textContent") ?? "").Contains("lista"), "dice que la voz está lista: " + await Js("document.querySelector('#panel .estProc')?.textContent"));
            var rl = await Js("(await ED.hacer({formato:'wav',w:1280,h:720,fps:30,calidad:'alta',carpeta:''}))?.ruta"); await J("document.querySelector('#tapa').hidden=true");
            double r0 = Db(sucia, 0.1, 0.9), v0 = Db(sucia, 2, 6), r1 = rl == null ? 0 : Db(rl, 0.1, 0.9), v1 = rl == null ? -99 : Db(rl, 2, 6);
            Ok(rl != null && v1 - r1 > (v0 - r0) + 12 && v1 > -30, $"exportada, la voz se oye y el ruido baja mucho (antes voz/ruido {v0:0.0}/{r0:0.0} dB, después {v1:0.0}/{r1:0.0} dB)");
            Ok(rl != null && Db(rl, 0.1, 0.9, 60) < Db(sucia, 0.1, 0.9, 60) - 15, "y el zumbido de 60 Hz también");
            // A FONDO (si está la IA de separar) y una voz de persona encima
            if (EdiIa.Lista())
            {
                await J("[...document.querySelectorAll('#panel .grupo button')].find(b=>b.textContent==='A FONDO').click()");
                for (int q = 0; q < 900 && !await Jb("ED.N.item(VL).limpia==='afondo'&&ED.M.procListo(ED.N.item(VL))"); q++) await Task.Delay(200);
                Ok(await Jb("ED.M.procListo(ED.N.item(VL))&&ED.N.item(VL).limpia==='afondo'"), "A FONDO también (con la IA de separar)");
            }
            await J("[...document.querySelectorAll('#panel .voces button')].find(b=>b.title==='Chico → chica').click()");
            for (int q = 0; q < 300 && !await Jb("ED.N.item(VL).vozMod==='chica'&&ED.M.procListo(ED.N.item(VL))"); q++) await Task.Delay(200);
            Ok(await Jb("ED.M.procListo(ED.N.item(VL))&&ED.N.item(VL).vozMod==='chica'"), "limpia + «Chico → chica» se prepara junta");
            await J("ED.M.ir(0,false)"); await Task.Delay(400); await Foto("46_mejorar_y_voz");
            var rc = await Js("(await ED.hacer({formato:'wav',w:1280,h:720,fps:30,calidad:'alta',carpeta:''}))?.ruta"); await J("document.querySelector('#tapa').hidden=true");
            Ok(rc != null && Db(rc, 2, 6) > -30, "y se exporta (" + (rc == null ? 0 : Db(rc, 2, 6)).ToString("0.0") + " dB)");
        }

        // LO AUTOMÁTICO: quitar silencios, subtítulos con IA, grabar la voz, exportar un trozo y «que quepa en…». Por partes (EXE_EDI_PARTE = s, t, g, e)
        static void Habla()
        {
            var w = C("habla.wav"); using (var sy = new System.Speech.Synthesis.SpeechSynthesizer())
            {
                var b = new System.Speech.Synthesis.PromptBuilder(new CultureInfo("es-ES")); b.AppendText("Hola a todos, bienvenidos a mi canal."); b.AppendBreak(TimeSpan.FromSeconds(2)); b.AppendText("Hoy vamos a jugar a un juego muy difícil."); b.AppendBreak(TimeSpan.FromSeconds(2.5)); b.AppendText("Si os gusta el vídeo, dadle a me gusta y suscribiros.");
                sy.SetOutputToWaveFile(w); sy.Speak(b);
            }
            Ff("-f", "lavfi", "-i", "testsrc2=s=1280x720:r=30", "-i", w, "-f", "lavfi", "-i", "anoisesrc=c=pink:a=0.003:r=48000", "-filter_complex", "[1:a]aresample=48000,apad=pad_dur=1[v];[v][2:a]amix=inputs=2:duration=first:normalize=0[a]", "-map", "0:v", "-map", "[a]", "-shortest", "-c:v", "libx264", "-preset", "veryfast", "-pix_fmt", "yuv420p", "-c:a", "aac", C("habla.mp4"));
        }
        static async Task Pulsa(string sel, string txt) => await J($"const b=[...document.querySelectorAll('{sel} button')].find(b=>b.textContent.includes('{txt}'));if(!b)throw new Error('no hay botón {txt}');b.click()");
        static async Task<bool> Hasta(string c, int ms = 8000) { int t = App.Ahora; while (App.Ahora - t < ms) { if (await Jb(c)) return true; await Task.Delay(100); } return false; }
        // el sonido de un archivo: cuántos silencios de más de d segundos
        static int Silencios(string r, double d) => System.Text.RegularExpressions.Regex.Matches(FfTxt("-i", r, "-vn", "-af", $"silencedetect=n=-38dB:d={N(d)}", "-f", "null", "-"), "silence_start").Count;
        static double Dura(string r) { var m = System.Text.RegularExpressions.Regex.Match(FfTxt("-i", r, "-f", "null", "-"), @"Duration: (\d+):(\d+):([\d.]+)"); return m.Success ? int.Parse(m.Groups[1].Value) * 3600 + int.Parse(m.Groups[2].Value) * 60 + double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) : -1; }
        static string CarpetaJs { get { var d = Path.Combine(Sal, "exportados"); Directory.CreateDirectory(d); return new JavaScriptSerializer().Serialize(d); } }   // nunca en las Descargas del usuario
        static async Task<string> Exporta(string o) { var r = await Js("(await ED.hacer({formato:'mp4',w:1280,h:720,fps:30,calidad:'alta',carpeta:" + CarpetaJs + "," + o + "}))?.ruta"); await J("document.querySelector('#tapa').hidden=true"); return r; }

        // UN PC SIN NADA (lo del colega del usuario: no le entraban imágenes ni audios): el editor se abre igual, ofrece el motor y luego entran solos. Baja de internet unos 450 MB
        static async Task SinMotor()
        {
            Habla(); EditorNuevo.Ventana.Close(); await Task.Delay(1500); var d = Path.Combine(Sal, "motor vacío ñ"); Directory.CreateDirectory(d); Environment.SetEnvironmentVariable("EXE_MOTOR", d); Environment.SetEnvironmentVariable("EXE_MOTOR_SOLO", "1");
            Ok(!EditorNuevo.HayMotor, "este PC no tiene motor"); EditorNuevo.Mostrar(C("foto #1.png")); int t0 = App.Ahora; while (App.Ahora - t0 < 20000 && !(V != null && V.Listo && await Lista())) await Task.Delay(200);
            Ok(await Hasta("document.querySelector('#caja h3')?.textContent.includes('Falta el motor')", 15000), "se abre el editor nuevo y ofrece el motor"); await Foto("85_sin_motor");
            await Pulsa("#caja", "AHORA NO"); await Task.Delay(300); await J("[...document.querySelectorAll('button')].find(b=>b.textContent.includes('AÑADIR ARCHIVOS')).click()"); Ok(await Hasta("!document.querySelector('#tapa').hidden&&document.querySelector('#caja h3')?.textContent.includes('Falta el motor')"), "si dices que no, al añadir archivos vuelve a ofrecerlo");
            await Pulsa("#caja", "INSTALAR"); await Task.Delay(4000); await Foto("86_instalando"); t0 = App.Ahora; Ok(await Hasta("ED.S.p.items.some(i=>i.tipo==='imagen')", 240000), $"instalado ({(App.Ahora - t0) / 1000} s), la imagen entra sola en la línea"); L("tipos: " + await Js("ED.S.p.items.map(i=>i.tipo+' '+i.dur).join(', ')") + " · aviso: " + await Js("document.querySelector('#aviso').textContent"));
            EditorNuevo.Mostrar(C("musica.mp3")); Ok(await Hasta("ED.S.p.medios.some(m=>m.nombre==='musica.mp3')", 15000), "y el audio entra"); L("aviso: " + await Js("document.querySelector('#aviso').textContent")); await J("if(!ED.S.p.items.some(i=>i.tipo==='audio'))ED.anadirMedio(ED.S.p.medios.find(m=>m.nombre==='musica.mp3'))"); await Task.Delay(1500); await Foto("87_imagen_y_audio");
            Ok(await Jb("ED.S.p.items.some(i=>i.tipo==='audio')&&ED.S.p.items.some(i=>i.tipo==='imagen')"), "los dos son clips de la línea"); var r = await Exporta("a:0,b:3"); Ok(r != null && Math.Abs(Dura(r) - 3) < .1 && Db(r, .2, 2.5) > -60, "y se exportan con su sonido");
            EditorNuevo.Mostrar(C("habla.mp4")); await Hasta("ED.S.p.medios.some(m=>m.nombre==='habla.mp4')", 15000); await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[]});ED.anadirMedio(S.p.medios.find(m=>m.nombre==='habla.mp4'));S.prefs.auto={modelo:'rapida'}"); t0 = App.Ahora;
            double n = D.Num(await J("return await ED.AU.crearSubs(true)", 400000)); Ok(n >= 3, $"subtítulos bajando la IA rápida y su motor ({(App.Ahora - t0) / 1000} s): " + await Js("ED.S.p.items.filter(i=>i.auto).map(i=>i.pos.toFixed(2)+' '+i.texto).join(' | ')") + " · aviso: " + await Js("document.querySelector('#aviso').textContent"));
        }
        static async Task<bool> Lista() { try { return await Jb("window.ED||document.querySelector('#caja h3')?.textContent"); } catch { return false; } }

        // EXE_EDI_SOLO=fallos: lo que va encima sigue a su clip (borrar, Q, W, Ctrl+X/V), copias de seguridad de los proyectos y pestañas enteras (20 s)
        static async Task Fallos()
        {
            foreach (var r in new[] { "movil.mp4", "musica.mp3" }) { EditorNuevo.Mostrar(C(r)); await Hasta($"ED.S.p.medios.some(m=>m.nombre==='{r}')"); }
            // tres clips de 6, con un texto en cada uno, subtítulo al final del 1, música debajo de todo, un pitido corto en el 2 y una marca en el 3
            await J(@"const {S,N,crear}=ED; window.M=n=>S.p.medios.find(m=>m.nombre.startsWith(n)); window.monta=()=>{ N.cambiar(()=>{S.p.items=[];S.p.marcas=[];delete S.p.rango;S.p.seguido=true;}); window.K=[0,1,2].map(()=>ED.anadirMedio(M('uno')).id);
                N.cambiar(()=>{ window.TX=[1,8,13].map((t,i)=>{const x=crear('texto',{texto:'t'+i,pos:t,dur:2}); x.pista=N.buscarPista(x,t); S.p.items.push(x); return x.id;}); const m=crear('audio',{medio:M('musica').id,pos:0,dur:M('musica').dur}); m.pista=N.buscarPista(m,0); S.p.items.push(m); window.MU=m.id;
                const p=crear('audio',{medio:M('musica').id,pos:9,dur:.5}); p.pista=N.buscarPista(p,9); S.p.items.push(p); window.PI=p.id; S.p.marcas=[{t:14,nota:''}]; }); N.elegir([]); }; window.P=id=>{const x=N.item(id);return x?+x.pos.toFixed(2):-1}; window.E=()=>JSON.stringify({k:K.map(P),t:TX.map(P),m:[P(MU),N.item(MU)?.ini],p:P(PI),ma:S.p.marcas.map(m=>+m.t.toFixed(2))}); monta();");
            var d = await Jn("+ED.N.item(K[0]).dur.toFixed(3)"); L("   montaje (clip " + d + " s): " + await Js("E()")); await Foto("f1_montaje"); string ini = await Js("JSON.stringify(ED.S.p.items)");
            bool Cerca(double a, double b) => Math.Abs(a - b) < 0.06; async Task<double> Po(string id) => await Jn($"P({id})");
            await V.Js("document.querySelector('#linea').focus()");
            await J("ED.N.elegir(K[0])"); await Tecla("Delete", "Delete", 46); L("   borrado el 1: " + await Js("E()"));
            Ok(await Po("TX[0]") == -1, "borrar el clip 1: su texto se va con él"); Ok(Cerca(await Po("TX[1]"), 8 - d) && Cerca(await Po("TX[2]"), 13 - d) && Cerca(await Po("PI"), 9 - d) && Cerca(await Jn("ED.S.p.marcas[0].t"), 14 - d), "los demás textos, el sonido y la marca siguen a su clip"); Ok(await Po("MU") == 0, "la música se queda"); Ok(await Js("document.querySelector('#aviso').textContent") is string av && av.Contains("Ctrl+Z"), "y lo avisa"); await Foto("f2_borrado");
            await Tecla("z", "KeyZ", 90, 2); Ok(await Js("JSON.stringify(ED.S.p.items)") == ini, "un solo Ctrl+Z lo deja todo como estaba");
            await J("ED.N.elegir(K[1])"); await Tecla("Delete", "Delete", 46); Ok(await Po("TX[1]") == -1 && await Po("PI") == -1 && await Po("TX[0]") == 1 && Cerca(await Po("TX[2]"), 13 - d), "borrar el del medio: se van su texto y su sonido corto, el resto en su sitio " + await Js("E()"));
            await J("monta();ED.N.pista(ED.N.item(TX[0]).pista).bloqueada=true;ED.N.elegir(K[0])"); await Tecla("Delete", "Delete", 46); Ok(await Po("TX[0]") == 1 && await Po("TX[1]") == 8, "con candado en la pista, los textos no se tocan");
            await J("monta();ED.ORDENES.seguido();ED.N.elegir(K[0])"); await Tecla("Delete", "Delete", 46); Ok(await Po("TX[0]") == -1 && await Po("TX[1]") == 8, "sin SIN HUECOS: se va su texto y no se mueve nada");
            await J("monta();ED.N.elegir([K[0],TX[0]])"); await Tecla("Delete", "Delete", 46); Ok(Cerca(await Po("TX[1]"), 8 - d), "clip y texto elegidos a la vez: no se corre dos veces");
            await J("monta();ED.N.elegir(TX[0])"); await Tecla("Delete", "Delete", 46); Ok(await Po("K[1]") > 5 && await Po("TX[1]") == 8, "borrar solo un texto no mueve nada");
            // Q y W
            await J("monta();ED.M.ir(8.5,false)"); double md = await Jn("ED.N.item(MU).dur"), pk = await Po("K[1]"), q = 8.5 - pk; await Tecla("q", "KeyQ", 81); L("   Q en 8,5: " + await Js("E()"));
            Ok(await Po("MU") == 0 && await Jn("ED.N.item(MU).ini") == 0 && await Jn("ED.N.item(MU).dur") == md, "Q sin nada elegido: la música ni se corta ni se mueve"); Ok(Cerca(await Po("K[2]"), 2 * d - q) && Cerca(await Po("TX[2]"), 13 - q) && Cerca(await Po("PI"), 9 - q), "y todo lo de después se corre lo mismo que el vídeo"); Ok(Cerca(await Jn("ED.S.t"), pk), "el cabezal va al corte"); Ok(Cerca(await Jn("ED.N.item(K[1]).ini"), q), "el clip empieza donde estaba el cabezal");
            await Tecla("z", "KeyZ", 90, 2); Ok(Cerca(await Po("TX[2]"), 13) && Cerca(await Po("K[2]"), 2 * d), "un Ctrl+Z lo deshace");
            await J("monta();ED.M.ir(2,false)"); await Tecla("w", "KeyW", 87); Ok(Cerca(await Po("K[1]"), 2) && Cerca(await Po("TX[1]"), 8 - (d - 2)) && await Jn("ED.N.item(MU).dur") == md, "W: igual con lo de después " + await Js("E()"));
            await J("monta();const a=ED.N.separarSonido(ED.N.item(K[1]));window.SO=a.id;ED.N.elegir([]);ED.M.ir(8,false)"); await Tecla("q", "KeyQ", 81); Ok(await Jb("Math.abs(P(SO)-P(K[1]))<.03&&Math.abs(ED.N.item(SO).ini-ED.N.item(K[1]).ini)<.03&&Math.abs(ED.N.item(SO).dur-ED.N.item(K[1]).dur)<.03"), "Q con el sonido separado: siguen a la par"); await J("ED.N.elegir(K[1])"); await Tecla("Delete", "Delete", 46); Ok(await Po("SO") == -1, "y al borrar el clip se va su sonido");
            await J("monta();ED.N.elegir(MU);ED.M.ir(2,false)"); await Tecla("q", "KeyQ", 81); Ok(await Po("MU") == 2 && await Po("K[1]") > 5, "Q con la música elegida: solo la música");
            // cortar y pegar
            await J("monta();ED.N.elegir(K[1]);ED.M.ir(0,false)"); await Tecla("x", "KeyX", 88, 2); Ok(await Po("TX[1]") == -1, "Ctrl+X se lleva el clip y su texto"); await Tecla("v", "KeyV", 86, 2);
            var pg = await Js("JSON.stringify([...ED.S.p.items].filter(x=>x.tipo==='texto').sort((a,b)=>a.pos-b.pos).map(x=>[x.texto,+x.pos.toFixed(2)]))"); L("   Ctrl+V al principio: " + pg + " " + await Js("E()")); Ok(Cerca(await Jn("ED.S.p.items.find(x=>x.texto==='t1').pos"), 8 - d) && Cerca(await Po("TX[0]"), 1 + d) && Cerca(await Po("TX[2]"), 13), "Ctrl+V lo pone con su texto y corre los demás");
            // copias de seguridad
            await J("monta();ED.S.p.nombre='Mi peli';await ED.guardar()"); var pid = await Js("ED.S.p.id"); var dir = Path.Combine(Environment.GetEnvironmentVariable("EXE_EDI_DIR"), "proyectos"); var arch = Path.Combine(dir, pid + ".json"); var cop = Path.Combine(dir, "copias", pid);
            if (Directory.Exists(cop)) foreach (var f in Directory.GetFiles(cop)) File.Delete(f); await J("await ED.guardar()"); await J("await ED.guardar()"); Ok(Directory.GetFiles(cop, "*.json").Length == 1, "al guardar se hace una copia (y no una cada vez)"); int cuantos = (int)await Jn("ED.S.p.items.length");
            foreach (var f in Directory.GetFiles(cop)) File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(-6)); await J("ED.N.cambiar(()=>{ED.S.p.items.pop()});await ED.guardar()"); await J("await ED.guardar()"); Ok(Directory.GetFiles(cop, "*.json").Length == 2, "a los 5 minutos, otra"); for (int i = 0; i < 14; i++) { var f = Directory.GetFiles(cop, "*.json")[0]; File.Copy(f, Path.Combine(cop, "vieja" + i + ".json")); File.SetLastWriteTimeUtc(Path.Combine(cop, "vieja" + i + ".json"), DateTime.UtcNow.AddHours(-2 - i)); }
            foreach (var f in Directory.GetFiles(cop)) if (File.GetLastWriteTimeUtc(f) > DateTime.UtcNow.AddMinutes(-7)) File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(-6)); await J("await ED.guardar()"); Ok(Directory.GetFiles(cop, "*.json").Length == 10, "se quedan las 10 últimas");
            await J("await ED.proyectoNuevo();await ED.guardar()"); var bueno = File.ReadAllText(arch);
            foreach (var (malo, como) in new[] { (new string('\0', 5000), "lleno de ceros"), (bueno.Substring(0, bueno.Length / 2), "a medias"), ("", "vacío") })
            {
                File.WriteAllText(arch, malo); await J("document.querySelector('#bProyectos').click()"); await Hasta("document.querySelector('#caja .proy')"); await Task.Delay(300); var li = await Js("document.querySelector('#caja').textContent"); Ok(li.Contains("Mi peli") && li.Contains("Se ha dañado"), $"proyecto {como}: sigue en la lista y lo dice"); if (malo == "") await Foto("f3_danado");
                await J($"await ED.abrirProyecto('{pid}')"); Ok(await Js("ED.S.p.nombre") == "Mi peli" && await Jn("ED.S.p.items.length") >= cuantos - 1 && File.ReadAllText(arch).Contains("Mi peli"), "al abrirlo vuelve la última copia buena"); Ok((await Js("document.querySelector('#aviso').textContent")).Contains("copia buena"), "y lo avisa"); await J("await ED.proyectoNuevo()");
            }
            await J($"await ED.abrirProyecto('{pid}');document.querySelector('#bProyectos').click()"); await Hasta("document.querySelector('#caja .proy')"); await Task.Delay(300); await Foto("f4_proyectos"); await J("[...document.querySelectorAll('#caja .proy')].find(x=>x.textContent.includes('Mi peli')).querySelectorAll('button')[1].click()"); await Hasta("document.querySelector('#caja h3')?.textContent.includes('Versiones')"); await Task.Delay(200); await Foto("f5_versiones"); Ok(await Jn("document.querySelectorAll('#caja .proy').length") >= 9, "VERSIONES las enseña");
            await J("ED.N.cambiar(()=>{ED.S.p.items=[]});const l=[...document.querySelectorAll('#caja .proy button')];l[l.length-1].click()"); Ok(await Hasta($"document.querySelector('#tapa').hidden&&ED.S.p.id==='{pid}'&&ED.S.p.items.length>5"), "VOLVER A ESTA la trae, aunque sea el proyecto abierto");
            var solo = Path.Combine(dir, "roto1.json"); File.WriteAllText(solo, "{"); await J("document.querySelector('#bProyectos').click()"); await Hasta("document.querySelector('#caja .proy')"); await Task.Delay(300); Ok((await Js("document.querySelector('#caja').textContent")).Contains("no hay ninguna copia"), "uno dañado sin copias también se ve"); File.Delete(solo);
            await J("await ED.proyectoNuevo()"); await J("const {S}=ED;document.querySelector('#bProyectos').click()"); await Hasta("document.querySelector('#caja .proy')"); await J("const x=[...document.querySelectorAll('#caja .proy')].find(x=>x.textContent.includes('Mi peli'));const b=[...x.querySelectorAll('button')].find(b=>b.textContent==='BORRAR');b.click();b.click()"); await Task.Delay(500); Ok(!File.Exists(arch) && !Directory.Exists(cop), "BORRAR se lleva también las copias"); await J("document.querySelector('#tapa').hidden=true");
            // pestañas: ningún nombre cortado, en varias skins
            foreach (var sk in new[] { "c00lgui", "SeaDrive", "Weathergirl", "Mikaela" })
            {
                App.Panel.AplicarSkin(sk); int t = App.Ahora; while (App.Ahora - t < 6000 && (App.Panel.SkinNombre != sk || App.Panel.Ocupado || App.Panel.IntroActiva)) await Task.Delay(100); await Task.Delay(500); await J("ED.verPest('subtitulos')"); await Task.Delay(150);
                var mal = await Js("[...document.querySelectorAll('#pest button')].filter(b=>{const r=document.createRange();r.selectNodeContents(b);const c=r.getBoundingClientRect(),q=b.getBoundingClientRect(),n=document.querySelector('#pest').getBoundingClientRect();return c.width>q.width+.5||q.right>n.right||q.bottom>n.bottom+1||c.height>q.height+1}).map(b=>b.textContent).concat([...document.querySelectorAll('#panel button')].filter(b=>b.scrollWidth>b.clientWidth+1).map(b=>b.textContent)).join(', ')"); Ok(mal == "", sk + ": las 11 pestañas y los botones de SUBTÍTULOS caben enteros " + mal); await Foto("f6_" + sk);
            }
        }
        /// «Que lo diga una voz» (28/12): desde el texto y desde GRABAR. EXE_LAB_TODO=1 y EXE_DEC_MODELOS para las naturales
        static async Task DecirVoz()
        {
            Habla(); EditorNuevo.Mostrar(C("habla.mp4")); Ok(await Hasta("ED.S.p.medios.some(m=>m.nombre==='habla.mp4')"), "entra el vídeo"); await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[];});ED.anadirMedio(S.p.medios[0]);const x=N.crear('texto',{texto:'Buenas, esto es una prueba con 3 cosas.',pos:1,dur:1});N.cambiar(()=>{x.pista=N.buscarPista(x,1);S.p.items.push(x);});window.X=x.id;N.elegir(x.id)"); await Task.Delay(400);
            await J("[...document.querySelectorAll('button')].filter(b=>b.textContent.trim().endsWith('TEXTO')&&b.getBoundingClientRect().left>innerWidth*.7)[0]?.click()"); await Task.Delay(300); await Foto("80_texto"); Ok(await Js("[...document.querySelectorAll('button')].some(b=>b.textContent.includes('QUE LO DIGA'))+''") == "true", "el botón en el texto"); await J("ED.AU.verLeer(ED.N.item(X).texto,ED.N.item(X))"); await Task.Delay(400); await Foto("81_leer"); L("      voces: " + await Js("[...document.querySelectorAll('#caja select')][0].textContent")); await Pulsa("#caja", "PONERLO"); Ok(await Hasta("ED.S.p.items.some(i=>i.tipo==='audio')"), "la voz entra en la línea"); await Task.Delay(300); double pos = await Jn("ED.S.p.items.find(i=>i.tipo==='audio').pos"), dur = await Jn("ED.S.p.items.find(i=>i.tipo==='audio').dur"), dt = await Jn("ED.N.item(X).dur"); Ok(Math.Abs(pos - 1) < 0.02 && dur > 1.5 && dur < 6 && Math.Abs(dt - dur) < 0.02, $"a la vez que el texto: {N(pos)}, voz {N(dur)}, texto {N(dt)}"); await Foto("82_puesta"); var gr = Directory.GetFiles(Environment.GetEnvironmentVariable("EXE_EDI_DIR"), "*.wav", SearchOption.AllDirectories).Where(f => f.Contains("grabaciones")).ToList(); Ok(gr.Count == 1 && Path.GetFileName(gr[0]).StartsWith("Buenas"), "guardada: " + string.Join(", ", gr.Select(Path.GetFileName)));
            await J("ED.N.elegir(null)"); Ok(await Js("!!ED.S.info.decir+''") == "true", "solo en el laboratorio");
        }
        static async Task Auto()
        {
            var parte = Environment.GetEnvironmentVariable("EXE_EDI_PARTE") ?? "sge"; Habla();
            EditorNuevo.Mostrar(C("habla.mp4")); Ok(await Hasta("ED.S.p.medios.some(m=>m.nombre==='habla.mp4')"), "entra el vídeo que habla");
            await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[];});window.H=ED.anadirMedio(S.p.medios.find(m=>m.nombre==='habla.mp4')).id;N.elegir(H);ED.M.ir(0,false)"); double dur = await Jn("ED.N.item(H).dur");
            if (parte.Contains("s"))
            {
                // un texto encima de la segunda frase, otro clip detrás con su texto y una marca
                await J("const {S,N}=ED,it=N.item(H);const m=S.p.medios[0];const b=ED.anadirMedio(m);window.B=b.id;N.elegir(H);N.ponerSubtitulos([{a:5,b:6,t:'segunda'},{a:it.dur+1,b:it.dur+2,t:'detrás'}]);N.cambiar(()=>S.p.marcas.push({t:it.dur+.5,nota:''}));N.elegir(H)");
                await Task.Delay(300); await J("ED.AU.verSilencios(ED.N.item(H))"); Ok(await Hasta("document.querySelector('p.sil')?.textContent.startsWith('Se quitan')"), "la ventana de silencios los encuentra: " + await Js("document.querySelector('p.sil')?.textContent")); await Foto("70_silencios");
                var antes = await Js("JSON.stringify(ED.S.p.items)"); await Pulsa("#caja", "QUITAR"); await Task.Delay(300);
                double nd = await Jn("ED.S.p.items.filter(i=>i.medio&&i.id!==B).reduce((s,i)=>s+i.dur,0)"), quita = dur - nd;
                Ok(quita > 3 && nd > 5, $"QUITAR SILENCIOS acorta el clip ({dur:0.0} s → {nd:0.0} s, {await Jn("ED.S.p.items.filter(i=>i.medio).length - 1")} trozos)");
                Ok(Math.Abs(await Jn("ED.N.item(B).pos") - nd) < 0.05, "lo de detrás se acerca sin hueco");
                Ok(Math.Abs(await Jn("ED.S.p.items.find(i=>i.texto==='detrás').pos") - (nd + 1)) < 0.05 && Math.Abs(await Jn("ED.S.p.marcas[0].t") - (nd + .5)) < 0.05, "los textos y las marcas de detrás se mueven igual");
                Ok(await Jb("(()=>{const {S,N}=ED,l=S.p.items.filter(i=>i.medio).sort((a,b)=>a.pos-b.pos);return l.every((x,i)=>!i||Math.abs(x.pos-N.fin(l[i-1]))<.01)})()"), "los trozos quedan pegados");
                await Foto("71_sin_silencios"); var r = await Exporta("a:0,b:" + N(nd)); Ok(r != null && Silencios(r, 1.2) == 0 && Silencios(C("habla.mp4"), 1.2) >= 2, $"exportado, ya no hay silencios largos (antes {Silencios(C("habla.mp4"), 1.2)}, ahora {(r == null ? -1 : Silencios(r, 1.2))})");
                await J("ED.N.deshacer()"); Ok(await Js("JSON.stringify(ED.S.p.items)") == antes, "Ctrl+Z lo deja como estaba de una vez");
                // muchos trozos: que siga yendo rápido
                await J("const {S,N}=ED,it=N.item(H),q=[];for(let t=.1;t<it.dur-.1;t+=.04*2)q.push([Math.round(t*30)/30,Math.round(t*30)/30+1/30]);const t0=performance.now();N.quitarTrozos(it,q);window.MS=performance.now()-t0"); int t1 = App.Ahora; r = await Exporta("a:0,b:" + N(await Jn("ED.N.item(B).pos")));
                Ok(r != null && App.Ahora - t1 < 25000, $"{await Jn("ED.S.p.items.filter(i=>i.medio).length")} trozos: cortar {await Jn("Math.round(MS)")} ms, exportar {(App.Ahora - t1) / 1000.0:0.0} s"); await J("ED.N.deshacer()");
            }
            if (parte.Contains("t"))
            {
                await J("const {S,N}=ED;N.elegir(H);ED.verPest('subtitulos')"); await Task.Delay(300); await Foto("72_subs_panel"); bool hay = Subs.HayModelo(Subs.Modelos[0]) || Subs.HayModelo(Subs.Modelos[1]); if (!hay) L("(no está la IA de subtítulos: se baja la rápida)");
                await J("ED.S.prefs.auto={...(ED.S.prefs.auto||{}),modelo:'" + (Subs.HayModelo(Subs.Modelos[0]) ? "buena" : "rapida") + "'}"); int t0 = App.Ahora;
                double n = D.Num(await J("return await ED.AU.crearSubs(true)", 400000)); var tx = await Js("ED.S.p.items.filter(i=>i.auto).sort((a,b)=>a.pos-b.pos).map(i=>i.pos.toFixed(2)+'-'+(i.pos+i.dur).toFixed(2)+' '+i.texto).join(' | ')") ?? "";
                var sin = System.Text.RegularExpressions.Regex.Replace(await Js("ED.S.p.items.filter(i=>i.auto).sort((a,b)=>a.pos-b.pos).map(i=>i.texto).join(' ')") ?? "", "[^\\w ]", "").ToLower();
                Ok(n >= 3 && sin.Contains("hola a todos bienvenidos a mi canal hoy vamos a jugar a un juego muy difícil si os gusta el vídeo") && await Jb("[[.1,'Hola'],[5.2,'Hoy'],[10.6,'Si']].every(([a,t])=>ED.S.p.items.some(i=>i.auto&&i.texto.startsWith(t)&&Math.abs(i.pos-a)<.3))&&ED.S.p.items.filter(i=>i.auto).every(i=>i.dur>.6)"), $"subtítulos ({(App.Ahora - t0) / 1000.0:0.0} s): {tx}"); L("aviso: " + await Js("document.querySelector('#aviso').textContent"));
                await J("ED.M.ir(1,false)"); await Task.Delay(600); await Foto("73_subs");
                await J("ED.S.prefs.auto.forma='cortos'"); double n2 = D.Num(await J("return await ED.AU.crearSubs(true)", 400000)); Ok(n2 > n && await Jb("ED.S.p.items.filter(i=>i.auto).every(i=>i.auto==='cortos'&&i.texto.split(' ').length<=3)"), $"CORTOS: {n2} trocitos, en lugar de los otros"); await J("ED.M.ir(1.3,false)"); await Task.Delay(500); await Foto("74_subs_cortos");
                Ok(await Jn("ED.S.p.pistas.filter(p=>p.nombre==='SUBTÍTULOS').length") == 1, "solo hay una pista de subtítulos"); await J("ED.N.deshacer()"); Ok(await Jb("ED.S.p.items.filter(i=>i.auto).every(i=>i.auto==='frases')") && await Jn("ED.S.p.items.filter(i=>i.auto).length") == n, "Ctrl+Z vuelve a los de antes de una vez");
                await J("ED.S.prefs.auto.forma='frases'");
            }
            if (parte.Contains("g"))
            {
                await J("ED.M.ir(2,false);ED.AU.verGrabar()"); Ok(await Hasta("ED.AU.micro&&!document.querySelector('#caja .pie .fuerte').disabled"), "GRABAR abre el micro: " + await Js("document.querySelector('#caja .nota')?.textContent")); await Task.Delay(500); await Foto("75_grabar");
                double n0 = await Jn("ED.S.p.items.length"); await Pulsa("#caja .pie", "GRABAR"); Ok(await Hasta("document.querySelector('#rec b')?.textContent.startsWith('Grabando')"), "empieza a grabar"); await Task.Delay(2500); double t = await Jn("ED.S.t"); await Foto("76_grabando"); await Tecla(" ", "Space", 32);
                Ok(await Hasta($"ED.S.p.items.length>{n0}"), "al parar (Espacio), la voz entra en la línea"); Ok(t > 3.5, $"el vídeo corre mientras se graba (va por {t:0.0} s)");
                Ok(await Jb("(()=>{const {S,N}=ED,i=[...S.sel].map(N.item)[0];return i&&i.tipo==='audio'&&Math.abs(i.pos-2)<.01&&i.dur>2&&N.medio(i.medio).nombre.startsWith('Mi voz')})()"), "en su sitio, elegida y con su nombre: " + await Js("(()=>{const {S,N}=ED,i=[...S.sel].map(N.item)[0];return N.medio(i.medio).nombre+' '+i.pos+' '+i.dur})()"));
                Ok(await Jb("!document.body.classList.contains('grabando')&&!ED.AU.grabando&&!ED.S.toca"), "todo vuelve a su sitio"); var g = Directory.GetFiles(Path.Combine(Sal, "datos"), "Mi voz*.wav", SearchOption.AllDirectories); Ok(g.Length == 1 && Db(g[0], 0.1, 2) > -60, $"el archivo suena ({(g.Length > 0 ? Db(g[0], 0.1, 2) : 0):0} dB)"); await Foto("77_grabado");
                await J("ED.AU.verGrabar()"); await Hasta("ED.AU.micro"); await Pulsa("#caja .pie", "GRABAR"); await Hasta("document.querySelector('#rec b')?.textContent.startsWith('Grabando')"); await Task.Delay(500); n0 = await Jn("ED.S.p.items.length"); await Tecla("Escape", "Escape", 27); await Task.Delay(300); Ok(await Jn("ED.S.p.items.length") == n0 && !await Jb("ED.AU.grabando"), "Esc la tira");
                await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=S.p.items.filter(i=>i.tipo!=='audio');})");
            }
            if (parte.Contains("g"))
            {
                // el editor clásico (el de respaldo) también admite imágenes y sonido
                Editor.Mudo = true; Editor.SitioVentana = new Point(-5000, 100); Editor.Mostrar(); await Task.Delay(500); await Editor.AnadirAsync(new[] { C("foto #1.png"), C("musica.mp3") }); await Task.Delay(1500);
                Ok(Editor.E.Items.Count == 2 && Editor.E.Items.Any(i => i.Clip.Foto != "" && Math.Abs(i.Fin - i.Ini - 4) < .1), "el editor clásico admite la foto (4 s) y la música"); using (var b = new Bitmap(Editor.V.Width, Editor.V.Height)) { Editor.V.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "78_clasico.png")); } Editor.V.Hide();
            }
            if (parte.Contains("e"))
            {
                await J("const {S,N}=ED;N.elegir(H);ED.M.ir(2,false)"); await Tecla("i", "KeyI", 73); await J("ED.M.ir(6,false)"); await Tecla("o", "KeyO", 79); Ok(await Js("JSON.stringify(ED.S.p.rango)") == "{\"a\":2,\"b\":6}", "I y O marcan el trozo: " + await Js("JSON.stringify(ED.S.p.rango)")); await Foto("78_trozo");
                await J("ED.ventanaExportar()"); await Task.Delay(300);
                await J("const i=document.querySelector('#caja input');i.value='mi prueba';i.dispatchEvent(new Event('input'))"); await Pulsa("#caja", "QUE QUEPA EN"); await Task.Delay(200); Ok(await Js("document.querySelector('#caja input').value") == "mi prueba", "el nombre no se pierde al cambiar opciones"); L(await Js("[...document.querySelectorAll('#caja .nota')].map(x=>x.textContent).join(' / ')")); await Foto("79_exportar");
                await Pulsa("#caja", "CANCELAR");
                var r = await Exporta("a:2,b:6"); double d = r == null ? 0 : Dura(r); Ok(Math.Abs(d - 4) < 0.1, $"SOLO UN TROZO dura lo suyo ({d:0.00} s)");
                if (r != null)
                {
                    string a = Path.Combine(Sal, "t_a.png"), b = Path.Combine(Sal, "t_b.png"); Ff("-ss", "1", "-i", r, "-frames:v", "1", a); Ff("-ss", "3", "-i", C("habla.mp4"), "-frames:v", "1", b); var b2 = Path.Combine(Sal, "t_c.png"); Ff("-ss", "3.1", "-i", C("habla.mp4"), "-frames:v", "1", b2); Ok(Dif(a, b) < 11 && Dif(a, b) < Dif(a, b2) - 1, $"y es ese trozo (diferencia {Dif(a, b):0.0}; con 3 fotogramas de más, {Dif(a, b2):0.0})");
                    string w1 = Path.Combine(Sal, "t1.wav"), w2 = Path.Combine(Sal, "t2.wav"); Ff("-i", r, "-vn", "-ac", "1", "-ar", "8000", w1); Ff("-ss", "2", "-t", "4", "-i", C("habla.mp4"), "-vn", "-ac", "1", "-ar", "8000", w2); double p = 0; for (int k = 0; k < 8; k++) p = Math.Max(p, Math.Abs(Math.Max(-60, Db(w1, k / 2.0, k / 2.0 + .5)) - Math.Max(-60, Db(w2, k / 2.0, k / 2.0 + .5)))); Ok(p < 5, $"con su sonido en su sitio (se va {p:0.0} dB como mucho)");
                }
                // ruido encima, para que cueste meterlo
                Ff("-f", "lavfi", "-i", "testsrc2=s=1920x1080:r=60:d=40,noise=alls=40:allf=t", "-f", "lavfi", "-i", "sine=f=440:r=48000:d=40", "-c:v", "libx264", "-preset", "ultrafast", "-b:v", "30M", "-maxrate", "30M", "-bufsize", "30M", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", C("pesado.mp4")); EditorNuevo.Mostrar(C("pesado.mp4")); await Hasta("ED.S.p.medios.some(m=>m.nombre==='pesado.mp4')");
                await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[];delete S.p.rango});ED.anadirMedio(S.p.medios.find(m=>m.nombre==='pesado.mp4'))");
                foreach (var mb in new[] { 10, 3 })
                {
                    int t0 = App.Ahora; var pl = $"ED.planCabe(ED.S.p,ED.N.total(),{mb},1080,60)"; L(await Js($"JSON.stringify({pl})")); r = await Js($"(await (async()=>{{const p={pl};return await ED.hacer({{formato:'mp4',w:p.w,h:p.h,fps:p.fps,plan:p,calidad:'cabe',carpeta:{CarpetaJs}}})}})())?.ruta"); if (mb == 10) await Foto("80_cabe"); await J("document.querySelector('#tapa').hidden=true");
                    double tam = r == null ? 0 : new FileInfo(r).Length / 1e6; Ok(r != null && tam <= mb && tam > mb * 0.6 && Math.Abs(Dura(r) - 40) < 0.2, $"QUE QUEPA EN {mb} MB: {tam:0.00} MB, 40 s ({(App.Ahora - t0) / 1000.0:0} s en hacerlo)");
                }
                Ok(await Js("ED.planCabe(ED.S.p,36000,10).nota") == "no", "10 horas en 10 MB: dice que no");
            }
        }
        // tapar una zona y al ritmo (26/12/2026)
        static double Ruido(string foto, Rectangle r, string otra) { using (var a = new Bitmap(foto)) using (var b = new Bitmap(otra)) { double s = 0; int n = 0; for (int y = r.Top; y < r.Bottom; y += 3) for (int x = r.Left; x < r.Right; x += 3) { var c = a.GetPixel(x, y); var d = b.GetPixel(x, y); s += Math.Abs(c.R - d.R) + Math.Abs(c.G - d.G) + Math.Abs(c.B - d.B); n += 3; } return s / n; } }
        /// EXE_EDI_SOLO=piezas: plantillas, números, barra de progreso, varias pantallas y capítulos
        static async Task Piezas()
        {
            await J("const {S,N,PZ}=ED;ED.verPest('plantillas');ED.M.ir(1,false)"); await Task.Delay(900); await Foto("pz_1_panel"); await J("document.querySelector('#panel').scrollTop=9999"); await Foto("pz_2_panel");
            int n = (int)await Jn("ED.PZ.TITULOS.length"); for (int i = 0; i < n; i++) { await J("const {S,N,PZ}=ED;if(window.PZl)N.cambiar(()=>{S.p.items=S.p.items.filter(x=>!window.PZl.includes(x.id))});N.S.t=1;window.PZl=PZ.ponerJuntas(PZ.titulo(" + i + ")).map(x=>x.id);const its=window.PZl.map(q=>N.item(q));window.PZo=its.every((x,k)=>!k||S.p.pistas.findIndex(p=>p.id===x.pista)<S.p.pistas.findIndex(p=>p.id===its[k-1].pista));ED.M.ir(1+Math.min(its[0].dur,N.total()-1)*.45,false)"); bool ok = await Jb("window.PZo"); if (!ok) Ok(false, "capas en orden: " + i); if (i % 2 == 0 || i == 9) { await Task.Delay(250); await Foto("pz_t" + i); } }
            Ok(true, n + " títulos puestos, cada cosa encima de la anterior"); await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=S.p.items.filter(x=>!window.PZl.includes(x.id))})");
            Ok(await Jb("(()=>{const {PZ,crear}=ED,f=ED.textoDe,u=1,a=PZ.NUMEROS[0][2](1),c=PZ.NUMEROS[1][2](1),k=PZ.NUMEROS[2][2](1);return f(a,0)==='10'&&f(a,.5)==='10'&&f(a,9.5)==='1'&&f(a,10)==='0'&&f({...a,dur:75},0)==='1:15'&&f(c,7.35)==='0:07.3'&&f(c,0)==='0:00.0'&&f(k,0)==='0'&&f(k,4)==='10.000'&&f({...k,num:{modo:'sube',de:0,a:2.5,suf:' M'}},4)==='2,5 M'})()"), "números: cuenta atrás, cronómetro y contador");
            await J("const {S,N,PZ}=ED;N.S.t=1;window.PZl=PZ.ponerJuntas([PZ.NUMEROS[0][2](PZ.u_())]).map(x=>x.id);ED.verProp('texto');ED.M.ir(4,false)"); await Foto("pz_3_numero"); await J("const {S,N,PZ}=ED;N.cambiar(()=>{S.p.items=S.p.items.filter(x=>!window.PZl.includes(x.id))});PZ.ponerJuntas([PZ.barra()]);");
            Ok(await Jb("(()=>{const {S,N}=ED,b=S.p.items.find(x=>x.prog),m=Math.max(...S.p.items.filter(x=>!x.todo).map(N.fin));return b.pos===0&&Math.abs(b.dur-m)<.001})()"), "la barra dura lo que el vídeo"); await J("const {S,N}=ED;window.PZd=S.p.items.find(x=>x.prog).dur;N.cambiar(()=>{const l=N.dePista(N.principal().id);const c=structuredClone(l[0]);c.id='zz1';c.pos=999;S.p.items.push(c)})"); Ok(await Jb("ED.S.p.items.find(x=>x.prog).dur>window.PZd+1"), "y se alarga sola al alargar el vídeo");
            await J("const {S,N,PZ}=ED;const l=N.dePista(N.principal().id).slice(0,2);PZ.repartir(l,PZ.REPARTOS[0][2]);ED.M.ir(2,false)"); await Task.Delay(1200); await Foto("pz_4_dos"); Ok(await Jb("(()=>{const {S,N,caja}=ED,l=N.elegidos(),q=l.map(i=>{const m=N.medio(i.medio);return caja(i,S.p,2,{w:m.w,h:m.h})});return l.length===2&&l[0].pos===l[1].pos&&q.every(b=>Math.abs(b.w-S.p.w/2)<12&&Math.abs(b.h-S.p.h)<12)&&Math.abs(q[0].x-q[1].x)>S.p.w*.45})()"), "dos pantallas: cada una llena su mitad");
            await J("const {PZ,N}=ED;PZ.repartir(N.elegidos(),PZ.REPARTOS[2][2]);ED.M.ir(2,false)"); await Task.Delay(600); await Foto("pz_5_esquina"); Ok(await Jb("ED.N.elegidos().length===2"), "y en la esquina");
            Ok(await Jb("(()=>{const {PZ}=ED,p={items:[{pos:0,dur:100}],marcas:[{t:12.6,nota:'Jefe'},{t:75,nota:''},{t:5,nota:'x',ritmo:true}]};const r=PZ.capitulos(p);return r.txt==='0:00 Inicio\\n0:12 Jefe\\n1:15 Parte 3'&&!r.mal&&!!PZ.capitulos({items:[{pos:0,dur:9}],marcas:[]}).mal})()"), "capítulos de YouTube"); await J("ED.PI.verCapitulos()"); await Foto("pz_6_capitulos"); await J("document.querySelector('#tapa').hidden=true");
            var r = await Js("(await ED.hacer({formato:'mp4',w:1280,h:720,fps:30,calidad:'alta',carpeta:" + CarpetaJs + "}))?.ruta"); Ff("-ss", "2", "-i", r, "-frames:v", "1", Path.Combine(Sal, "pz_7_exportado.png")); double dur = await Jn("ED.N.total()"); using (var b = new Bitmap(Path.Combine(Sal, "pz_7_exportado.png"))) { int x = 0; while (x < b.Width && b.GetPixel(x, b.Height - 3).R > 180 && b.GetPixel(x, b.Height - 3).G < 90) x++; Ok(Math.Abs(x / (double)b.Width - 2 / dur) < 0.02, "exportado: barra al " + (100.0 * x / b.Width).ToString("0.0") + " % (toca " + (200 / dur).ToString("0.0") + ")"); }
        }
        static async Task Lab()
        {
            var hacer = "(await ED.hacer({formato:'mp4',w:1920,h:1080,fps:30,calidad:'alta',carpeta:" + CarpetaJs + "}))?.ruta";
            var limpio = await Js(hacer); Ff("-ss", "2", "-i", limpio, "-frames:v", "1", C("t_limpio.png"));
            await J("ED.VZ&&0;ED.S.t=0;ED.anadirEnCabezal(ED.crear('forma',{tapa:'pixel',forma:'rect',fw:500,fh:400,x:480,y:270,dur:6}))");
            await J("const i=ED.S.p.items.find(x=>x.tipo==='forma');i.pos=0;i.dur=6"); await J("document.querySelector('#tapa').hidden=true;ED.S.t=2;await new Promise(r=>setTimeout(r,400));ED.verPest&&0"); await Foto("lab_1_pixel");
            foreach (var m in new[] { "pixel", "borroso" })
            {
                await J($"const {{S,N}}=ED;N.cambiar(()=>{{S.p.items.find(x=>x.tipo==='forma').tapa='{m}'}})"); if (m == "borroso") await J("document.querySelector('#tapa').hidden=true"); if (m == "borroso") await Foto("lab_2_borroso");
                var r = await Js(hacer); var f = C("t_" + m + ".png"); Ff("-ss", "2", "-i", r, "-frames:v", "1", f);
                double den = Ruido(f, new Rectangle(1220, 680, 440, 250), C("t_limpio.png")), fue = Ruido(f, new Rectangle(100, 100, 1000, 800), C("t_limpio.png"));
                Ok(den > 4 && fue < 2, $"{m}: cambia dentro ({den:0.0}) y no fuera ({fue:0.0})");
            }
            // moverla con fotogramas clave
            await J("const {S,N}=ED;const i=S.p.items.find(x=>x.tipo==='forma');N.cambiar(()=>{i.tapa='pixel';i.claves={x:[{t:0,v:-600},{t:4,v:480}]}})");
            { var r = await Js(hacer); var f = C("t_mueve.png"); Ff("-ss", "4.5", "-i", r, "-frames:v", "1", f); Ff("-ss", "4.5", "-i", limpio, "-frames:v", "1", C("t_limpio2.png")); double den = Ruido(f, new Rectangle(1220, 680, 440, 250), C("t_limpio2.png")), fue = Ruido(f, new Rectangle(110, 640, 500, 300), C("t_limpio2.png")); Ok(den > 4 && fue < 2, $"con fotogramas clave sigue lo que tapa (llega {den:0.0}, sale {fue:0.0})"); }

            // canciones hechas aquí, con su tempo sabido: bombo en cada golpe (más fuerte el 1), caja y un acorde
            foreach (var (bpm, ini) in new[] { (128.0, 0.0), (97.0, 0.31), (150.0, 0.2), (84.0, 0.5) })
            {
                double g = 60 / bpm; var t0 = $"(t-{N(ini)})"; var w = C($"ritmo{bpm}.wav");
                Ff("-f", "lavfi", "-i", $"aevalsrc=exprs='if(gte(t,{N(ini)}),0.5*(1+0.7*lt(mod({t0},{N(4 * g)}),{N(g)}))*exp(-18*mod({t0},{N(g)}))*sin(2*PI*55*t)+0.08*(random(0)-0.5)*exp(-30*mod({t0}+{N(g)},{N(2 * g)})),0)+0.06*sin(2*PI*330*t)+0.05*sin(2*PI*440*t)':s=44100:d=40", "-ac", "2", w);
                int n = (int)await Jn("ED.S.p.medios.length"); EditorNuevo.Mostrar(w); for (int i = 0; i < 80 && await Jn("ED.S.p.medios.length") == n; i++) await Task.Delay(100);
                var d = await Js($"JSON.stringify(await (async()=>{{const r=ED.R.golpes(await ED.R.gravesDe(ED.S.p.medios.at(-1)));let mx=0,s=0;for(const t of r.t){{const x=(t-{N(ini)})/{N(g)},e=(x-Math.round(x))*{N(g)};if(x>0.5){{mx=Math.max(mx,Math.abs(e));s+=e}}}}return {{bpm:r.bpm,claro:r.claro,n:r.t.length,mx,media:s/r.t.length,uno:(Math.round((r.t[r.uno]-{N(ini)})/{N(g)})%4+4)%4}}}})())");
                var q = D.Dic(new JavaScriptSerializer().DeserializeObject(d)); Ok(D.Num(q["mx"], 9) < 0.045 && Math.Abs(D.Num(q["bpm"], 0) - bpm) < 0.6 && q["claro"] is true && D.Num(q["uno"], 9) == 0, $"canción a {bpm}: {d}");
            }
            Ff("-f", "lavfi", "-i", "anoisesrc=d=20:a=0.1:c=pink", C("viento.wav")); { int n = (int)await Jn("ED.S.p.medios.length"); EditorNuevo.Mostrar(C("viento.wav")); for (int i = 0; i < 80 && await Jn("ED.S.p.medios.length") == n; i++) await Task.Delay(100); Ok(!await Jb("ED.R.golpes(await ED.R.gravesDe(ED.S.p.medios.at(-1))).claro"), "un ruido sin ritmo: dice que no hay"); }

            // cortar los clips de verdad, con los botones
            await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[]});const v=S.p.medios.find(m=>m.nombre==='uno.mp4');for(let i=0;i<3;i++){S.t=N.total();ED.anadirMedio(v)}S.t=0;ED.anadirMedio(S.p.medios.find(m=>m.nombre==='ritmo128.wav'))");
            await J("const {S}=ED;const a=S.p.items.find(i=>i.tipo==='audio');a.pos=0;ED.RI.ver(a)"); for (int i = 0; i < 50 && !await Jb("[...document.querySelectorAll('button')].some(b=>b.textContent.includes('CORTAR LOS CLIPS'))"); i++) await Task.Delay(100); await Foto("lab_3_ritmo");
            await J("[...document.querySelectorAll('button')].find(b=>b.textContent==='PONER MARCAS').click()"); var gol = 60 / 128.0 * 4; Ok(await Jb($"ED.S.p.marcas.length>=20&&ED.S.p.marcas.every(m=>Math.abs(m.t/{N(gol)}-Math.round(m.t/{N(gol)}))*{N(gol)}<0.05)"), "PONER MARCAS: una por compás, en su sitio (" + await Js("ED.S.p.marcas.slice(0,4).map(m=>m.t.toFixed(2)).join(' ')") + ")"); await Foto("lab_4_marcas");
            await J("ED.RI.ver(ED.S.p.items.find(i=>i.tipo==='audio'))"); await Task.Delay(700); await J("[...document.querySelectorAll('button')].find(b=>b.textContent.includes('CORTAR LOS CLIPS')).click()");
            var cl = await Js($"JSON.stringify(ED.S.p.items.filter(i=>i.tipo==='video').sort((a,b)=>a.pos-b.pos).map(i=>[i.pos,i.dur]))"); Ok(await Jb($"(()=>{{const l=ED.S.p.items.filter(i=>i.tipo==='video').sort((a,b)=>a.pos-b.pos);return l.length===3&&l.every((i,n)=>i.dur>1&&i.dur<=6.01&&(!n||Math.abs(l[n-1].pos+l[n-1].dur-i.pos)<0.001)&&Math.abs((i.pos+i.dur)/{N(gol)}-Math.round((i.pos+i.dur)/{N(gol)}))*{N(gol)}<0.06)}})()"), "CORTAR: los cambios caen en el golpe y sin huecos " + cl); await Foto("lab_5_cortado");
            await J("ED.ORDENES.deshacer()"); Ok(await Jb("ED.S.p.items.filter(i=>i.tipo==='video').every(i=>Math.abs(i.dur-6)<0.1)"), "Ctrl+Z lo deja como estaba");
        }
        /// SEGUIR, cámara, velocidad, al revés, bajar la música y la letra (26/12/2026)
        static async Task Trucos(string parte)
        {
            string er = ""; string hacer(string x = "") => "(await ED.hacer({formato:'mp4',w:1920,h:1080,fps:30,calidad:'alta',carpeta:" + CarpetaJs + x + "}))?.ruta";
            async Task Mete(string f) { int n = (int)await Jn("ED.S.p.medios.length"); EditorNuevo.Mostrar(C(f)); for (int i = 0; i < 150 && await Jn("ED.S.p.medios.length") == n; i++) await Task.Delay(100); await Task.Delay(300); }
            async Task Limpia() => await J("document.querySelector('#tapa').hidden=true;const {S,N}=ED;N.cambiar(()=>{S.p.items=[]});ED.M.ir(0,false)");
            Ff("-f", "lavfi", "-i", "aevalsrc=exprs='0.5*(1+0.7*lt(mod(t,2),0.5))*exp(-18*mod(t,0.5))*sin(2*PI*55*t)+0.04*sin(2*PI*440*t)':s=44100:d=20", "-ac", "2", C("bombo.wav"));
            if (parte == "trucosa") {
            // un cuadro con dibujo que da vueltas sobre un fondo con dibujo: se sabe dónde está en cada momento
            Ff("-f", "lavfi", "-i", "mandelbrot=s=1280x720:r=30:start_scale=3:end_scale=2.9,eq=saturation=0.5:brightness=-0.1", "-f", "lavfi", "-i", "testsrc=s=150x150:r=30", "-filter_complex", "[0][1]overlay=x='565+400*sin(1.3*t)':y='285+190*sin(2.1*t)'", "-t", "8", "-pix_fmt", "yuv420p", "-c:v", "libx264", "-crf", "16", C("gira.mp4"));
            await Limpia(); await Mete("gira.mp4"); await J("ED.N.cambiar(()=>{ED.S.p.items=[]});ED.S.t=0;ED.anadirMedio(ED.S.p.medios.find(m=>m.nombre==='gira.mp4'));ED.S.p.w=1920;ED.S.p.h=1080;ED.M.ir(2,false)"); await Task.Delay(700);
            string sx = "(960+600*Math.sin(1.3*t))", sy = "(540+285*Math.sin(2.1*t))";
            await J($"const t=2,i=ED.crear('forma',{{tapa:'pixel',forma:'rect',fw:240,fh:240,dur:8}});ED.anadirEnCabezal(i);i.pos=0;i.x={sx}-960;i.y={sy}-540;window.Z=i.id;ED.N.elegir(i.id);ED.propiedades()"); await Foto("t1_props");
            await J("ED.TR.verSeguir(ED.N.item(Z))"); for (int i = 0; i < 60 && !await Jb("!!document.querySelector('canvas.sigue')"); i++) await Task.Delay(100); await Foto("t2_seguir");
            int q0 = App.Ahora; await J("[...document.querySelectorAll('#caja button')].find(b=>b.textContent.includes('SEGUIR')&&!b.textContent.includes('DEJE')).click()"); for (int i = 0; i < 400 && !await Jb("document.querySelector('#tapa').hidden"); i++) await Task.Delay(100);
            er = await Js($"JSON.stringify((()=>{{const i=ED.N.item(Z);let mx=0,s=0,n=0;for(let t=0.05;t<7.9;t+=.05){{const d=Math.hypot(960+ED.N.valor(i,'x',t)-{sx},540+ED.N.valor(i,'y',t)-{sy});mx=Math.max(mx,d);s+=d;n++}}return {{mx:+mx.toFixed(1),media:+(s/n).toFixed(1),claves:i.claves.x?.length}}}})())");
            var qe = D.Dic(new JavaScriptSerializer().DeserializeObject(er)); Ok(D.Num(qe["mx"], 999) < 45 && D.Num(qe["media"], 99) < 14, $"SEGUIR: 8 s en {(App.Ahora - q0) / 1000.0:0.0} s, se separa {er} (el cuadro mide 225)"); await J("ED.M.ir(5,false)"); await Foto("t3_sigue");
            await Js("(ED.T.seguirEn([new Uint8Array(40000).fill(90),new Uint8Array(40000).fill(90)],200,200,0,100,100,30).liso)"); Ok(await Jb("ED.T.seguirEn([new Uint8Array(40000).fill(90),new Uint8Array(40000).fill(90)],200,200,0,100,100,30).liso===true"), "una zona lisa: lo dice, no se inventa nada");
            // la cámara sigue al cuadro en vertical
            await J($"const {{S,N}}=ED;N.cambiar(()=>{{S.p.items=S.p.items.filter(i=>i.tipo==='video');S.p.w=1080;S.p.h=1920;S.p.items[0].ajuste='llenar'}});ED.M.ir(2,false);const t=2;await ED.T.seguir(S.p.items[0],{{x:{sx},y:{sy},lado:215}},2,{{camara:true}})");
            er = await Js("JSON.stringify((()=>{const i=ED.S.p.items[0];let mx=0;for(let t=.5;t<7.5;t+=.05){const x=540+600*Math.sin(1.3*t)*1080/1080*(1920/1080)+ED.N.valor(i,'x',t);mx=Math.max(mx,Math.abs(x-540))}return {mx:+mx.toFixed(0)}})())"); Ok(D.Num(D.Dic(new JavaScriptSerializer().DeserializeObject(er))["mx"], 9999) < 330, "LA CÁMARA SIGUE en vertical: lo que sigue no sale de la pantalla " + er); await J("ED.ajustarVista();ED.M.ir(3.5,false)"); await Foto("t4_camara");
            await J("ED.S.p.w=1920;ED.S.p.h=1080;ED.ajustarVista()"); await Limpia();

            }
            if (parte == "trucosb") {
            // movimientos de cámara y zoom con la música
            await Mete("bombo.wav");
            await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[]});S.t=0;ED.anadirMedio(S.p.medios.find(m=>m.nombre==='uno.mp4'));const v=S.p.items[0];window.V=v.id;for(const m of ['acercar','alejar','der','izq','sube','baja','golpe']){N.cambiar(()=>ED.T.mover(v,m,2))}N.cambiar(()=>ED.T.mover(v,'der',2))");
            Ok(await Jb("(()=>{const v=ED.N.item(V);return ED.N.valor(v,'x',0)>0&&ED.N.valor(v,'x',v.dur)<0&&Math.abs(ED.N.valor(v,'esc',1)-1.2)<.01})()"), "PASEO: se mueve de lado a lado, con zoom para no enseñar los bordes"); await J("ED.N.cambiar(()=>ED.T.mover(ED.N.item(V),'no'))"); Ok(await Jb("(()=>{const v=ED.N.item(V);return !v.claves.x&&!v.claves.esc&&v.esc===1&&v.x===0})()"), "QUITAR lo deja como estaba después de probar los siete");
            await J("const {S,N}=ED;S.t=0;ED.anadirMedio(S.p.medios.find(m=>m.nombre==='bombo.wav'));const a=S.p.items.find(i=>i.tipo==='audio');a.pos=0;window.MU=a.id;ED.N.elegir(V);ED.TR.verZoom([N.item(V)])"); for (int i = 0; i < 60 && !await Jb("[...document.querySelectorAll('#caja button')].some(b=>b.textContent==='PONER')"); i++) await Task.Delay(100); await Foto("t5_zoom"); await J("[...document.querySelectorAll('#caja button')].find(b=>b.textContent==='PONER').click()");
            Ok(await Jb("(()=>{const v=ED.N.item(V);let b=0;for(let t=.5;t<5.6;t+=.5){const h=Math.max(...[-.05,0,.03,.05].map(d=>ED.N.valor(v,'esc',t+d)));if(h>1.07&&ED.N.valor(v,'esc',t+.4)<1.03)b++}return b>=10})()"), "ZOOM CON LA MÚSICA: un empujón en cada golpe y vuelve"); await J("ED.N.elegir(V);ED.verProp?.('pos');ED.propiedades()"); await Foto("t6_camara");

            // que baje la música cuando hablan: voz de mentira de 2 a 4 y de 6 a 7
            Ff("-f", "lavfi", "-i", "aevalsrc=exprs='(between(t,2,4)+between(t,6,7))*0.3*sin(2*PI*200*t)*(0.6+0.4*sin(2*PI*4*t))+0.0005*(random(0)-0.5)':s=44100:d=10", C("habla.wav")); await Mete("habla.wav");
            await J("const {S,N}=ED;const h=N.crear('audio',{medio:S.p.medios.find(m=>m.nombre==='habla.wav').id,dur:10,pos:0});N.cambiar(()=>{S.p.items=S.p.items.filter(i=>i.id===MU||i.id===V);N.item(V).vol=0;h.pista=N.buscarPista(h,0);S.p.items.push(h)});ED.TR.verBajar(N.item(MU))"); for (int i = 0; i < 60 && !await Jb("[...document.querySelectorAll('#caja button')].some(b=>b.textContent==='BAJARLA')"); i++) await Task.Delay(100); await Foto("t7_bajar"); await J("[...document.querySelectorAll('#caja button')].find(b=>b.textContent==='BAJARLA').click()");
            er = await Js("JSON.stringify([1,3,5,6.5,8.5].map(t=>+ED.N.valor(ED.N.item(MU),'vol',t).toFixed(2)))"); Ok(er == "[1,0.28,1,0.28,1]", "BAJAR LA MÚSICA: normal, bajita, normal, bajita, normal " + er);

            }
            if (parte == "trucosc") {
            // velocidad y al revés, con un vídeo que lleva la cuenta en la imagen (cuanto más tarde, más claro) y un pitido al final
            Ff("-f", "lavfi", "-i", "color=c=black:s=640x360:r=30,geq=lum='40+40*T':cb=128:cr=128", "-f", "lavfi", "-i", "aevalsrc=exprs='between(t,3.2,3.8)*0.5*sin(2*PI*600*t)':s=44100", "-t", "4", "-c:v", "libx264", "-crf", "12", "-c:a", "aac", C("luz.mp4")); await Limpia(); await Mete("luz.mp4");
            await J("const {S,N}=ED;N.cambiar(()=>{S.p.items=[]});S.t=0;ED.anadirMedio(S.p.medios.find(m=>m.nombre==='luz.mp4'));window.V=S.p.items[0].id;await ED.TR.alReves(N.item(V))"); string med = "ED.S.p.medios.find(m=>m.id===ED.N.item(V).medio)"; L("   al revés: " + await Js($"{med}.nombre+' '+{med}.dur"));
            Ok(await Jb($"{med}.nombre.includes('al revés')&&Math.abs({med}.dur-4)<.07"), "AL REVÉS: dura lo mismo"); var rv = Directory.GetFiles(Path.Combine(Environment.GetEnvironmentVariable("EXE_EDI_DIR"), "trucos"), "*al revés*.mp4")[0];
            var lu = new[] { 0.3, 1.4, 1.6, 2.9, 3.1, 3.8 }.Select(t => Luz(rv, t)).ToArray(); Ok(Enumerable.Range(1, 5).All(i => lu[i] < lu[i - 1] - 3), "la imagen va hacia atrás, también en las juntas: " + string.Join(" ", lu.Select(x => x.ToString("0")))); Ok(Vol(rv, 0.3, 0.4) > -20 && Vol(rv, 2, 1.5) < -50, $"el sonido también ({Vol(rv, 0.3, 0.4):0} / {Vol(rv, 2, 1.5):0} dB)");
            await J("ED.ORDENES.deshacer()"); Ok(await Jb($"{med}.nombre==='luz.mp4'"), "Ctrl+Z vuelve al de antes");
            await J("await ED.TR.curva(ED.N.item(V),'arranca')"); var ve = Directory.GetFiles(Path.Combine(Environment.GetEnvironmentVariable("EXE_EDI_DIR"), "trucos"), "*velocidad*.mp4")[0]; double esp = await Jn("ED.T.tramos({ini:0,dur:4,vel:1},'arranca').reduce((s,[a,b,v])=>s+(b-a)/v,0)"), dur = Dura(ve); var l2 = new[] { 0.1, dur * 0.5, dur - 0.1 }.Select(t => Luz(ve, t)).ToArray();
            Ok(Math.Abs(dur - esp) < 0.1 && l2[1] - l2[0] < (l2[2] - l2[1]) * 0.6, $"ARRANCA: empieza lento y acaba rápido (dura {dur:0.00}, tocaba {esp:0.00}; luz {string.Join(" ", l2.Select(x => x.ToString("0")))})"); double pi = Enumerable.Range(0, 40).Select(k => k * dur / 40).FirstOrDefault(t => Vol(ve, t, dur / 40) > -25), tp = await Jn("(()=>{let s=0;for(const [a,b,v] of ED.T.tramos({ini:0,dur:4,vel:1},'arranca')){if(b>3.2)return s+(3.2-a)/v;s+=(b-a)/v}})()"); Ok(Math.Abs(pi - tp) < 0.2, $"el sonido va con la imagen (el pitido en {pi:0.0}, tocaba {tp:0.0})");
            await J("ED.N.elegir(V);ED.verProp?.('vel');ED.propiedades()"); await Foto("t8_velocidad");

            }
            if (parte == "trucose") {
            // desde la letra flotante: HACER UN VÍDEO CON LA LETRA
            Letra.PruebaFuera = true; Letra.PruebaFuente = () => new Letra.Cancion { Titulo = "bombo", Artista = "Nadie", Dura = 20, Va = 2.2, Suena = true, Ruta = C("bombo.wav") }; var po = new Bitmap(300, 300); using (var g = Graphics.FromImage(po)) { g.Clear(Color.FromArgb(30, 20, 90)); g.FillEllipse(Brushes.OrangeRed, 60, 50, 180, 180); g.FillRectangle(Brushes.Gold, 0, 220, 300, 80); } Letra.PruebaPortada = po;
            Letra.Poner(true); for (int i = 0; i < 80 && Letra.Lineas.Count < 3; i++) await Task.Delay(100); Letra.HacerVideo(); for (int i = 0; i < 100 && !await Jb("ED.S.p.items.some(i=>i.auto==='letra')"); i++) await Task.Delay(100); await Task.Delay(900); await Foto("t11_video");
            Ok(await Jb("ED.S.p.items.filter(i=>i.auto==='letra').length===3&&ED.S.p.items.filter(i=>i.tipo==='imagen').length===2&&ED.S.p.items.some(i=>i.tipo==='audio')"), "VÍDEO CON LA LETRA: canción, portada de fondo, portada y tres frases"); await J("ED.S.p.w=1080;ED.S.p.h=1920;ED.ajustarVista();ED.M.ir(2.3,false)"); await Foto("t12_vertical"); Letra.Poner(false);
            }
            if (parte == "trucosd") {
            // la letra: con un lrclib de mentira
            await Mete("bombo.wav"); await Limpia(); await J("const {S,N}=ED;S.t=0;ED.anadirMedio(S.p.medios.find(m=>m.nombre==='uno.mp4'));const a=N.crear('audio',{medio:S.p.medios.find(m=>m.nombre==='bombo.wav').id,dur:20,pos:0});N.cambiar(()=>{a.pista=N.buscarPista(a,0);S.p.items.push(a)});window.MU=a.id;ED.TR.verLetra(a)"); for (int i = 0; i < 80 && !await Jb("[...document.querySelectorAll('#caja button')].some(b=>b.textContent==='PONER LA LETRA')"); i++) await Task.Delay(100); await Foto("t9_letra");
            Ok(await Jn("document.querySelectorAll('.letra').length") == 2, "la letra: salen las dos que hay para elegir"); await J("[...document.querySelectorAll('#caja button')].find(b=>b.textContent==='PONER LA LETRA').click()");
            Ok(await Jb("(()=>{const l=ED.S.p.items.filter(i=>i.auto==='letra').sort((a,b)=>a.pos-b.pos);return l.length===3&&Math.abs(l[0].pos-1)<.01&&l[0].texto==='uno dos tres cuatro'&&l[0].pals.length===4&&Math.abs(l[0].pals[2]-1)<.02})()"), "PONER LA LETRA: cada frase y cada palabra en su segundo " + await Js("JSON.stringify(ED.S.p.items.filter(i=>i.auto==='letra').map(i=>[i.pos,i.dur,i.texto,i.pals]))"));
            foreach (var k in new[] { "color", "palabra", "caja", "aparece" }) { await J($"const {{S,N}}=ED;N.cambiar(()=>{{for(const i of S.p.items)if(i.auto==='letra'){{i.kar='{k}';i.karColor='{(k == "caja" ? "#e5203a" : "#ffd21e")}'}}}});ED.M.ir(2.25,false)"); await Task.Delay(250); await Foto("t10_" + k); }
            await J("const {S,N}=ED;const i=S.p.items.find(i=>i.auto==='letra');S.t=i.pos+1.2;N.elegir(i.id);N.cambiar(()=>{N.cortarEn(i,i.pos+1.2)})"); Ok(await Jb("(()=>{const l=ED.S.p.items.filter(i=>i.auto==='letra'&&i.texto.startsWith('uno')).sort((a,b)=>a.pos-b.pos);return l.length===2&&Math.abs(l[1].pals[2]+.2)<.02})()"), "al cortar una frase, las palabras siguen en su sitio");
            var fin = await Js(hacer()); Ok(File.Exists(fin) && Dura(fin) > 5, "y se exporta"); Ff("-ss", "2.25", "-i", fin, "-frames:v", "1", C("t_letra.png"));
            }
        }
        static double Luz(string f, double t) { var p = C("luz_.png"); Ff("-ss", N(t), "-i", f, "-frames:v", "1", "-vf", "scale=8:8", p); using (var b = new Bitmap(p)) { double s = 0; for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) s += b.GetPixel(x, y).G; return s / 64; } }
        /// volumen máximo de un rato, en dB
        static double Vol(string f, double a, double d)
        {
            using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, $"-nostdin -hide_banner -ss {N(a)} -t {N(d)} -i \"{f}\" -vn -af volumedetect -f null -") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })) { var t = p.StandardError.ReadToEnd(); p.WaitForExit(); var m = System.Text.RegularExpressions.Regex.Match(t, @"max_volume: (-?[\d.]+)"); return m.Success ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : -99; }
        }
        static void LrclibDeMentira()
        {
            var h = new System.Net.HttpListener(); int pu = 0; for (int i = 0; i < 20; i++) { pu = 42100 + new Random().Next(2000); h.Prefixes.Clear(); h.Prefixes.Add($"http://127.0.0.1:{pu}/"); try { h.Start(); break; } catch { h = new System.Net.HttpListener(); } }
            Environment.SetEnvironmentVariable("EXE_LET_URL", $"http://127.0.0.1:{pu}"); Environment.SetEnvironmentVariable("EXE_LET_DIR", Path.Combine(Sal, "letras"));
            Task.Run(async () => { while (true) { var c = await h.GetContextAsync(); var j = "[{\"trackName\":\"bombo\",\"artistName\":\"Nadie\",\"duration\":20,\"syncedLyrics\":\"[00:01.00]uno dos tres cuatro\\n[00:03.00]cinco seis siete\\n[00:05.00]\\n[00:09.00]ocho nueve diez\",\"lyricsfile\":\"lines:\\n- text: uno dos tres cuatro\\n  start_ms: 1000\\n  end_ms: 3000\\n  words:\\n  - text: 'uno '\\n    start_ms: 1000\\n    end_ms: 1500\\n  - text: 'dos '\\n    start_ms: 1500\\n    end_ms: 2000\\n  - text: 'tres '\\n    start_ms: 2000\\n    end_ms: 2500\\n  - text: cuatro\\n    start_ms: 2500\\n    end_ms: 3000\\n- text: cinco seis siete\\n  start_ms: 3000\\n  end_ms: 5000\\n  words:\\n  - text: 'cinco '\\n    start_ms: 3000\\n    end_ms: 3500\\n  - text: 'seis '\\n    start_ms: 3500\\n    end_ms: 4000\\n  - text: siete\\n    start_ms: 4000\\n    end_ms: 5000\\n- text: ocho nueve diez\\n  start_ms: 9000\\n  end_ms: 11000\\n  words:\\n  - text: 'ocho '\\n    start_ms: 9000\\n    end_ms: 9500\\n  - text: 'nueve '\\n    start_ms: 9500\\n    end_ms: 10000\\n  - text: diez\\n    start_ms: 10000\\n    end_ms: 11000\\n\"},{\"trackName\":\"bombo (en directo)\",\"artistName\":\"Nadie\",\"duration\":31,\"syncedLyrics\":\"[00:02.00]uno dos\\n[00:04.00]tres\"}]"; var b = System.Text.Encoding.UTF8.GetBytes(j); c.Response.ContentLength64 = b.Length; c.Response.OutputStream.Write(b, 0, b.Length); c.Response.Close(); } });
        }
        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                Clips(); L("clips hechos");
                Ok(EditorNuevo.Disponible, "está todo lo que hace falta (WebView2, ffmpeg, editor\\)");
                int t0 = App.Ahora; Herramientas.Abrir("editor", C("uno.mp4"));
                int lim = App.Ahora + 30000; while (App.Ahora < lim && (EditorNuevo.Vista == null || !EditorNuevo.Vista.Listo)) await Task.Delay(100);
                await Task.Delay(500); bool abre = false; while (App.Ahora < lim && !abre) { try { abre = await V.Js("document.body.dataset.listo||''") == "\"1\""; } catch { } if (!abre) await Task.Delay(100); }
                Ok(abre, $"el editor se abre ({App.Ahora - t0} ms)"); if (!abre) { await Foto("0_fallo"); return; }
                Ok(EditorNuevo.Ventana.Left <= -5000, "la ventana está fuera de la pantalla");
                Ok(await Jn("ED.S.p.items.length") == 1 && await Js("ED.S.p.items[0].tipo") == "video", "abrir con un vídeo lo pone en la línea");
                Ok(await Jn("ED.S.p.w") == 1920 && Math.Abs(await Jn("ED.S.p.items[0].dur") - 6) < 0.1, "el proyecto toma la forma del vídeo (16:9, 6 s)");
                await Task.Delay(1500); await Foto("1_abierto");

                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") is string tru && tru.StartsWith("trucos")) { await Trucos(tru); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "piezas") { await Piezas(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "lab") { await Lab(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "extras") { await Extras(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "voces") { await Voces(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "fallos") { await Fallos(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "decir") { await DecirVoz(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "auto") { await Auto(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "motor") { await SinMotor(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "bajar") { await Bajar(); return; }
                if (Environment.GetEnvironmentVariable("EXE_EDI_SOLO") == "fotos") { await FotosReadme(p); return; }
                // los demás medios, por el mismo camino que al soltarlos
                EditorNuevo.Mostrar(C("dos viejo.avi")); for (int i = 0; i < 60 && await Jn("ED.S.p.items.length") < 2; i++) await Task.Delay(200);
                for (int i = 0; i < 100 && !await Jb("ED.S.p.medios[1].copia"); i++) await Task.Delay(300);
                Ok(await Jb("ED.S.p.medios[1].copia"), "un AVI que Edge no abre se convierte solo");
                foreach (var r in new[] { "pelota.gif", "foto #1.png", "musica.mp3", "verde.mp4", "movil.mp4" }) { int n = (int)await Jn("ED.S.p.medios.length"); EditorNuevo.Mostrar(C(r)); for (int i = 0; i < 60 && await Jn("ED.S.p.medios.length") == n; i++) await Task.Delay(150); }
                await Task.Delay(500);
                Ok(await Jn("ED.S.p.medios.length") == 7, "entran vídeo, AVI, GIF, foto con # en el nombre, música y vídeo de móvil");
                Ok(await Jb("ED.S.p.medios[6].w===720&&ED.S.p.medios[6].h===1280"), "el vídeo de móvil girado sabe que es vertical");
                for (int i = 0; i < 60 && !await Jb("ED.S.p.medios[2].copia"); i++) await Task.Delay(300);
                await Task.Delay(1500); await Foto("2_medios");

                // montaje limpio: uno(0-6) + transición + dos, música, texto, foto pequeña, GIF
                await J(@"const {S,N,crear,ORDENES:O}=ED; window.M=n=>S.p.medios.find(m=>m.nombre.startsWith(n));
                    N.cambiar(()=>{S.p.items=[];}); const a=ED.anadirMedio(M('uno')), b=ED.anadirMedio(M('dos')); window.A=a.id; window.B=b.id;
                    N.cambiar(()=>{const m=N.ponerMedio(M('musica')); m.pos=0; m.vol=.5; m.fEntra=1; window.MU=m.id;});");
                Ok(await Jb("ED.S.p.items.length===3&&Math.abs(ED.N.item(B).pos-6)<.05"), "dos vídeos seguidos en VÍDEO 1 y la música debajo");
                await J("ED.M.ir(2,false);ED.L.verTodo()"); await Task.Delay(700);
                // cortar con la tecla S, quitar con Supr
                await V.Js("document.querySelector('#linea').focus()"); await Tecla("s", "KeyS", 83);
                Ok(await Jn("ED.S.p.items.length") >= 4, "la tecla S corta por el cabezal"); L("   trozos: " + await Js("JSON.stringify(ED.S.p.items.map(i=>[i.tipo,+i.pos.toFixed(2),+i.dur.toFixed(2)]))"));
                await Tecla("z", "KeyZ", 90, 2); Ok(await Jn("ED.S.p.items.length") == 3, "Ctrl+Z lo deshace");
                await Tecla("y", "KeyY", 89, 2); Ok(await Jn("ED.S.p.items.length") >= 4, "Ctrl+Y lo rehace"); await Tecla("z", "KeyZ", 90, 2);
                await J("ED.N.elegir(A);ED.M.ir(1,false)"); await Tecla("q", "KeyQ", 81); Ok(Math.Abs(await Jn("ED.N.item(A).dur") - 5) < 0.05 && Math.Abs(await Jn("ED.N.item(B).pos") - 5) < 0.05, "Q quita lo de antes del cabezal y lo demás se arrima"); await Tecla("z", "KeyZ", 90, 2);

                // transición, velocidad, fotogramas clave, filtros, texto
                await J("ED.N.elegir(B);ED.ponerTrans('fundido');ED.M.ir(6,false)"); await Task.Delay(1200);
                Ok(await Jb("ED.N.ventana(ED.N.item(B))"), "la transición tiene sitio entre los dos clips"); await Foto("3_transicion");
                await J(@"const {S,N}=ED; N.cambiar(()=>{const f=N.ponerMedio(M('foto')); f.pista=N.nuevaPista?f.pista:f.pista;}); const f=S.p.items.at(-1); window.F=f.id;
                    N.cambiar(()=>{f.pista=N.nuevaPista('visual').id; f.pos=1; f.dur=4; N.ponerClave(f,'x',0,-400); N.ponerClave(f,'x',3,400); N.ponerClave(f,'esc',0,.2); N.ponerClave(f,'esc',3,.45); f.rot=12; f.opac=.9;}); N.elegir(F); ED.M.ir(2.5,false);");
                Ok(Math.Abs(await Jn("ED.N.valor(ED.N.item(F),'x',1.5)")) < 60, "los fotogramas clave animan la posición");
                await J("const {N,S}=ED; N.elegir([]);ED.M.ir(1.5,false);ED.ORDENES.texto();N.cambiar(()=>{const t=N.uno();window.T=t.id;t.texto='¡Hola c00lgui!\\nsegunda línea 🎮';t.y=200;t.dur=3;t.aEntra='pop';t.caja=true;});ED.propiedades();ED.M.ir(2.6,false)");
                await Task.Delay(900); await Foto("4_texto_y_foto");
                await J("const {N}=ED;N.cambiar(()=>{const g=N.ponerMedio(M('pelota'));g.pista=N.nuevaPista('visual').id;g.pos=.5;g.esc=.5;g.x=-420;g.y=-180;window.G=g.id;const v=N.ponerMedio(M('verde'));v.pista=N.nuevaPista('visual').id;v.pos=7;v.dur=3;v.filtros={croma:40};v.cromaColor='#00ff00';window.VE=v.id;N.item(B).filtros={sat:150,vin:60};});N.elegir(VE);ED.M.ir(8,false);ED.L.verTodo()");
                await Task.Delay(1500); await Foto("5_croma"); await J("ED.N.elegir(G);ED.M.ir(1.5,false)"); await Task.Delay(1200); await Foto("6_gif");

                // ratón en la vista previa: mover y agrandar
                await J("ED.N.elegir(F);ED.M.ir(4.4,false);ED.N.cambiar(()=>{const f=ED.N.item(F);f.claves={};f.x=0;f.y=0;f.esc=.4;f.rot=0;})"); await Task.Delay(300);
                double mx = await Jn("document.querySelector('#marco').getBoundingClientRect().left"), my = await Jn("document.querySelector('#marco').getBoundingClientRect().top"), kv = await Jn("ED.kv()");
                await Arrastrar(mx + 960 * kv, my + 540 * kv, mx + 1260 * kv, my + 440 * kv); double nx = await Jn("ED.N.item(F).x"), ny = await Jn("ED.N.item(F).y");
                Ok(Math.Abs(nx - 300) < 25 && Math.Abs(ny + 100) < 25, $"arrastrar en la vista previa lo mueve ({nx}, {ny})");
                await J("window.Q=ED.caja(ED.N.item(F),ED.S.p,ED.S.t,ED.M.dimDe(ED.N.item(F)))"); double qx = await Jn("Q.x"), qy = await Jn("Q.y"), qw = await Jn("Q.w"), qh = await Jn("Q.h");
                await Arrastrar(mx + (qx + qw / 2) * kv, my + (qy + qh / 2) * kv, mx + (qx + qw / 2 * 1.3) * kv, my + (qy + qh / 2 * 1.3) * kv); double es = await Jn("ED.N.item(F).esc");
                Ok(Math.Abs(es - .52) < .03, $"tirar de una esquina lo agranda (de 0,40 a {es:0.00})"); await Foto("7_mover");
                // ratón en la línea: mover el clip de texto
                double ly = await Jn("document.querySelector('#linea').getBoundingClientRect().top"); await J("ED.S.iman=false;window.SI=(()=>{const it=ED.N.item(T),f=ED.L.filas().find(f=>f.pi.id===it.pista),V=ED.L.V;return{x:ED.L.CAB+(it.pos-V.sx)*V.pps,y:f.y,w:it.dur*V.pps,h:f.h}})()"); L("   sitio: " + await Js("JSON.stringify(SI)"));
                double sx = await Jn("SI.x"), sy = await Jn("SI.y"), sw = await Jn("SI.w"), sh = await Jn("SI.h"), pps = await Jn("ED.L.V.pps"), p0 = await Jn("ED.N.item(T).pos");
                await Arrastrar(sx + sw / 2, ly + sy + sh / 2, sx + sw / 2 + pps, ly + sy + sh / 2); double p1 = await Jn("ED.N.item(T).pos"); Ok(Math.Abs(p1 - p0 - 1) < 0.1, $"arrastrar un clip en la línea lo mueve ({p0:0.00} → {p1:0.00})");
                await J("window.SI=(()=>{const it=ED.N.item(T),f=ED.L.filas().find(f=>f.pi.id===it.pista),V=ED.L.V;return{x:ED.L.CAB+(it.pos-V.sx)*V.pps,y:f.y,w:it.dur*V.pps,h:f.h}})()"); sx = await Jn("SI.x"); double d0 = await Jn("ED.N.item(T).dur"); await Arrastrar(sx + sw - 3, ly + sy + sh / 2, sx + sw - 3 - pps, ly + sy + sh / 2); Ok(Math.Abs(await Jn("ED.N.item(T).dur") - (d0 - 1)) < 0.12, "tirar del borde de un clip lo acorta"); await J("ED.S.iman=true");

                // reproducir
                await J("ED.M.ir(4.5,false)"); await Task.Delay(600); await Tecla(" ", "Space", 32); await Task.Delay(1500); double tt = await Jn("ED.S.t"); Ok(tt > 5.7 && tt < 6.6, $"reproduce a su ritmo (en 1,5 s ha ido de 4,5 a {tt:0.00})");
                L("   jugadores: " + await Js("JSON.stringify([...document.querySelectorAll('video')].length)")); await Task.Delay(400); await Foto("8_reproduciendo"); await Tecla(" ", "Space", 32); Ok(!await Jb("ED.S.toca"), "espacio para");
                foreach (var pe in new[] { "texto", "elementos", "transiciones", "filtros", "formato" }) { await J($"ED.verPest('{pe}')"); await Foto("9_" + pe); }
                await J($"ED.N.ponerSubtitulos(ED.N.leerSrt({new JavaScriptSerializer().Serialize(File.ReadAllText(C("letra.srt")))}));ED.verPest('subtitulos');ED.M.ir(3.5,false)"); Ok(await Jn("ED.S.p.items.filter(i=>i.subtitulo).length") == 2, "los subtítulos .srt entran"); await Foto("9_subtitulos");
                await J("ED.N.deshacer();ED.ventanaExportar()"); await Foto("10_exportar"); await J("document.querySelector('#tapa').hidden=true;ED.verPest('medios')");

                // guardar, proyecto nuevo, volver a abrir
                await J("await ED.guardar();window.PID=ED.S.p.id;window.JS1=JSON.stringify(ED.S.p.items);await ED.proyectoNuevo();"); Ok(await Jn("ED.S.p.items.length") == 0, "proyecto nuevo vacío");
                await J("await ED.abrirProyecto(PID)"); Ok(await Jb("JSON.stringify(ED.S.p.items)===JSON.stringify(JSON.parse(JS1))"), "el proyecto se guarda y vuelve igual"); await J("document.querySelector('#bProyectos').click()"); await Task.Delay(500); await Foto("11_proyectos"); await J("document.querySelector('#tapa').hidden=true");

                // exportar y comparar con la vista previa
                var carpeta = Path.Combine(Sal, "salida"); Directory.CreateDirectory(carpeta); File.WriteAllText(Path.Combine(EditorNuevo.Datos, "carpeta.txt"), carpeta);
                double T = await Jn("ED.N.total()"); t0 = App.Ahora; string ruta = await Js("(await ED.hacer({formato:'mp4',w:1280,h:720,fps:30,calidad:'alta',carpeta:''}))?.ruta"); if (ruta == null) { await Foto("12_fallo_exportar"); throw new Exception("no ha exportado: " + await Js("document.querySelector('#aviso').textContent")); }
                var i1 = Medio.Info(ruta); Ok(i1.W == 1280 && i1.H == 720 && Math.Abs(i1.Dur - T) < 0.15 && i1.VCod == "h264" && i1.ACod == "aac", $"exporta MP4 {i1.W}x{i1.H} {i1.VCod}+{i1.ACod} de {i1.Dur:0.00} s (proyecto: {T:0.00}) en {(App.Ahora - t0) / 1000.0:0.0} s"); await Foto("12_hecho"); await J("document.querySelector('#tapa').hidden=true");
                foreach (var q in new[] { 0.5, 2.5, 5.9, 8.0, 10.0 })
                {
                    double q2 = Math.Floor(q * 30) / 30 + 0.001; var png = Path.Combine(Sal, $"exp_{N(q)}.png"); Ff("-ss", N(Math.Max(0, q2 - 0.0165)), "-i", ruta, "-frames:v", "1", png);
                    await J($"ED.M.ir({N(q2)},false)"); await Task.Delay(900); await J($"const {{S}}=ED,c=new OffscreenCanvas(1280,720);ED.pintar(c.getContext('2d'),S.p,S.t,ED.M.fuente,1280/S.p.w);const b=await c.convertToBlob({{type:'image/png'}});await fetch('/'+ED.M.CLAVE+'/captura?n=previa_{N(q)}',{{method:'POST',body:b}})");
                    var pre = Path.Combine(carpeta, $"previa_{N(q)}.png"); double dif = Dif(pre, png); Ok(dif < 4, $"lo exportado es igual que la vista previa en {q} s (diferencia {dif:0.0} de 255)");
                }
                Ok(Db(ruta, 1.5, 4, 440) > -35 && Db(ruta, 7, 10, 440) < -50, "el sonido del primer vídeo suena en su sitio"); Ok(Db(ruta, 7, 10, 1000) > -35 && Db(ruta, 1.5, 4, 1000) < -50, "el del segundo también"); Ok(Db(ruta, 0, .25, 200) < Db(ruta, 3, 4, 200) - 8, "la música entra poco a poco");
                string mp3 = await Js("(await ED.hacer({formato:'mp3',carpeta:''}))?.ruta"), gif = await Js("(await ED.hacer({formato:'gif',w:480,h:270,fps:15,calidad:'maxima',carpeta:''}))?.ruta"); await J("document.querySelector('#tapa').hidden=true");
                Ok(mp3 != null && Math.Abs(Medio.Info(mp3).Dur - T) < 0.2, "exporta solo el sonido en MP3"); Ok(gif != null && Medio.Info(gif).W == 480, "exporta GIF");
                // separar voz con la IA (solo si ya está instalada: aquí no se baja nada)
                if (EdiIa.Lista()) { t0 = App.Ahora; await J("await ED.ponerVoz([ED.N.item(A)],'sinvoz')", 120000); Ok(await Js("ED.N.item(A).voz") == "sinvoz" && await Jb("ED.N.medio(ED.N.item(A).medio).separado"), $"SIN VOZ separa con la IA y se pone solo ({(App.Ahora - t0) / 1000.0:0.0} s)"); await J("ED.ponerVoz([ED.N.item(A)],'normal')"); } else L("   (la IA de voces no está instalada: no se prueba)");
                // volumen con fotogramas clave, velocidad x2 y clip repetido
                await J("const {N}=ED;N.cambiar(()=>{N.ponerVel(N.item(A),2);const m=N.item(MU);m.claves.vol=[];N.ponerClave(m,'vol',0,0);N.ponerClave(m,'vol',4,1);});N.elegir(A);N.duplicar()"); T = await Jn("ED.N.total()");
                string dos = await Js("(await ED.hacer({formato:'mp4',w:854,h:480,fps:60,calidad:'media',carpeta:''}))?.ruta"); await J("document.querySelector('#tapa').hidden=true"); Ok(dos != null && Math.Abs(Medio.Info(dos).Dur - T) < 0.15 && Math.Abs(Medio.Info(dos).Fps - 60) < 1, "exporta a 60 fps con velocidad x2, clip repetido y volumen animado"); if (dos != null) Ok(Db(dos, 0, .4, 200) < Db(dos, 3.2, 4, 200) - 10 && Db(dos, 3.5, 5.5, 440) > -35, "el volumen animado y el clip repetido suenan bien");

                // arrastrar: un medio del panel a la línea, y un archivo desde Windows
                int it0 = (int)await Jn("ED.S.p.items.length"); await J("ED.verPest('medios');const m=document.querySelectorAll('.med')[3],d=new DataTransfer();m.dispatchEvent(new DragEvent('dragstart',{dataTransfer:d,bubbles:true}));const r=document.querySelector('#linea').getBoundingClientRect(),o={dataTransfer:d,bubbles:true,cancelable:true,clientX:r.left+600,clientY:r.top+60};document.querySelector('#linea').dispatchEvent(new DragEvent('dragover',o));document.querySelector('#linea').dispatchEvent(new DragEvent('drop',o))");
                Ok(await Jn("ED.S.p.items.length") == it0 + 1, "arrastrar un medio del panel a la línea lo pone"); int me0 = (int)await Jn("ED.S.p.medios.length"); File.Copy(C("foto #1.png"), C("soltada ñ.png"));
                var dd = new JavaScriptSerializer().Serialize(new { items = new object[0], files = new[] { C("soltada ñ.png") }, dragOperationsMask = 1 }); foreach (var ty in new[] { "dragEnter", "dragOver", "drop" }) { await V.Cdp("Input.dispatchDragEvent", "{\"type\":\"" + ty + "\",\"x\":700,\"y\":" + N(ly + 60) + ",\"data\":" + dd + "}"); await Task.Delay(150); }
                for (int i = 0; i < 30 && await Jn("ED.S.p.medios.length") == me0; i++) await Task.Delay(150); Ok(await Jn("ED.S.p.medios.length") == me0 + 1 && await Jn("ED.S.p.items.length") == it0 + 2, "soltar un archivo de Windows en la línea lo añade y lo pone");
                await J("ED.N.cambiar(()=>{ED.N.item(VE).pista=ED.N.nuevaPista('visual').id})"); int pi0 = (int)await Jn("ED.S.p.pistas.length"); await J("ED.N.cambiar(()=>{ED.S.p.items=ED.S.p.items.filter(i=>i.id!==VE)})"); Ok(await Jn("ED.S.p.pistas.length") == pi0 - 1, "una capa que se queda vacía desaparece"); await J("ED.N.deshacer()"); Ok(await Jn("ED.S.p.pistas.length") == pi0, "y vuelve al deshacer");
                // 8 vídeos grandes a la vez
                await J("ED.N.cambiar(()=>{ED.S.p.items=[];});ED.M.ir(0,false)"); for (int i = 0; i < 8; i++) { File.Copy(C("grande.mp4"), C($"g{i}.mp4")); int n = (int)await Jn("ED.S.p.medios.length"); EditorNuevo.Mostrar(C($"g{i}.mp4")); for (int q = 0; q < 60 && await Jn("ED.S.p.medios.length") == n; q++) await Task.Delay(150); }
                await Task.Delay(300); await J("const {N,S}=ED;N.cambiar(()=>{S.p.items.forEach((x,i)=>{x.pista=N.nuevaPista('visual').id;x.pos=0;x.esc=.33;x.x=(i%3-1)*640;x.y=(Math.floor(i/3)-1)*360;});});N.elegir([]);ED.M.ir(10,false)"); t0 = App.Ahora;
                for (int i = 0; i < 80 && await Jn("ED.S.p.items.filter(i=>ED.M.fuente(i)).length") < 8; i++) await Task.Delay(100); Ok(await Jn("ED.S.p.items.filter(i=>ED.M.fuente(i)).length") == 8, $"8 vídeos 1080p a la vez se ven ({App.Ahora - t0} ms en aparecer)"); await Task.Delay(700); await Foto("13_ocho");
                await J("let n=0,m=0,u=performance.now();ED.M.ir(10,true);const t=performance.now();await new Promise(ok=>{const f=()=>{const q=performance.now();n++;m=Math.max(m,q-u);u=q;q-t<3000?requestAnimationFrame(f):ok()};f()});window.FL=[n/3,m];ED.M.ir(ED.S.t,false)"); L($"   reproduciendo 8 a la vez: {await Jn("FL[0]"):0} cuadros/s, el peor hueco {await Jn("FL[1]"):0} ms"); Ok(await Jn("FL[0]") > 25, "y se reproducen con fluidez");
                t0 = App.Ahora; await J("ED.N.cambiar(()=>ED.S.p.items.forEach(i=>i.dur=6))"); string ocho = await Js("(await ED.hacer({formato:'mp4',w:1920,h:1080,fps:30,calidad:'alta',carpeta:''}))?.ruta"); Ok(ocho != null, $"y se exportan (6 s en {(App.Ahora - t0) / 1000.0:0.0} s)"); await J("document.querySelector('#tapa').hidden=true");

                await Extras();
                await Voces();
                // otras skins
                foreach (var sk in new[] { "SeaDrive", "Kalo" }) if (App.Skins.ContainsKey(sk)) { for (int i = 0; i < 60 && p.Ocupado; i++) await Task.Delay(200); p.AplicarSkin(sk); await Task.Delay(1200); await Foto("13_" + sk); }
                EditorNuevo.Ventana.Size = new Size(960, 600); await Task.Delay(600); await Foto("14_pequena");
                EditorNuevo.Ventana.Close(); for (int i = 0; i < 50 && EditorNuevo.Ventana != null; i++) await Task.Delay(100); Ok(EditorNuevo.Ventana == null, "al cerrar guarda y se cierra");
                Ok(Directory.GetFiles(EditorNuevo.Datos, "exp_*").Length == 0, "no quedan temporales de exportar");
            }
            catch (Exception ex) { Ok(false, "excepción: " + ex); try { await Foto("99_excepcion"); } catch { } }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos"); L($"FIN: {fallos} fallos");
                EditorNuevo.CerrarTodo(); p.Close(); Application.ExitThread();
            }
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) { try { Directory.Delete(Sal, true); } catch { } }
            Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-editor2"); Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1"); Environment.SetEnvironmentVariable("EXE_EDI_PRUEBA", "1");
            LrclibDeMentira();
            Environment.SetEnvironmentVariable("EXE_EDI_DIR", Path.Combine(Sal, "datos")); Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Sal, "tor"));
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_MOTOR"))) Environment.SetEnvironmentVariable("EXE_MOTOR", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"repos\ASSISTENTE-O-NS\herramientas"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false); bool empezado = false; var reloj = new Timer { Interval = 300 };
                reloj.Tick += (s, e) =>
                {
                    var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR"));
                    if (cont != null) { cont.PerformClick(); return; }
                    if (!empezado && !p.Ocupado && !p.IntroActiva) { empezado = true; reloj.Stop(); _ = Pasos(p); }
                };
                p.Shown += (s, e) => reloj.Start(); Application.Run(p);
            }
            finally { foreach (var kv in guard) Devolver(kv.Key, kv.Value); Bandeja.Quitar(); }
        }
    }
}
