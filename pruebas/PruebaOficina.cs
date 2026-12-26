// Documentos y Hojas (26/12/2026). El guion está en pruebas/oficina/<parte>.js, por trozos: «//// ruta» = se abre esa (o «- doc» / «- hoja» = una nueva) y lo de debajo corre DENTRO de la página.
// En el guion: ok(que, si) · await foto('x') · await tecla('Enter', {ctrl}) · await escribe('hola') · await clic(x, y) · await arrastra(x1, y1, x2, y2) · ruta(guardar) = lo que se «elige» al guardar · $D = carpeta de la prueba
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    static class PruebaOficina
    {
        static readonly StringBuilder sal = new StringBuilder(); static int mal; static string D_ => Environment.GetEnvironmentVariable("EXE_OFI_DIR");
        static void Ok(string q, bool b, string mas = "") { if (!b) mal++; sal.AppendLine((b ? "OK    " : "FALLO ") + q + (b ? "" : "  " + mas)); }
        const string Ayuda = @"window.RES=[];window.PIDO=null;window.FIN=false;window.ok=(q,b,m)=>RES.push([q,!!b,String(m===undefined?'':typeof m==='string'?m:JSON.stringify(m)).slice(0,600)]);window.igual=(q,a,b)=>ok(q,JSON.stringify(a)===JSON.stringify(b),'es '+JSON.stringify(a)+' y no '+JSON.stringify(b));
window.pidoC=(o)=>new Promise(s=>{window.PIDO=o;window.HECHO=r=>{window.PIDO=null;s(r)}});window.espera=ms=>new Promise(s=>setTimeout(s,ms));window.foto=n=>pidoC({q:'foto',n});window.ruta=r=>pidoC({q:'ruta',r});window.cdp=(m,j)=>pidoC({q:'cdp',m,j:JSON.stringify(j)});
window.hasta=async(f,ms=8000)=>{const t=performance.now();while(!f()){if(performance.now()-t>ms)return false;await espera(20)}return true};
window.tecla=async(k,o={})=>{const cs={Enter:13,Tab:9,Escape:27,Backspace:8,Delete:46,ArrowLeft:37,ArrowUp:38,ArrowRight:39,ArrowDown:40,Home:36,End:35,F2:113,F4:115},vk=cs[k]||k.toUpperCase().charCodeAt(0),mod=(o.alt?1:0)|(o.ctrl?2:0)|(o.shift?8:0),t=k==='Enter'?'\r':k.length===1&&!o.ctrl?k:undefined;const b={key:k,code:k.length===1?'Key'+k.toUpperCase():k,windowsVirtualKeyCode:vk,modifiers:mod};if(o.cmd)b.commands=[o.cmd];await cdp('Input.dispatchKeyEvent',{type:'keyDown',...b,...(t?{text:t}:{})});await cdp('Input.dispatchKeyEvent',{type:'keyUp',...b});await espera(o.ms||30)};
window.escribe=async t=>{await cdp('Input.insertText',{text:t});await espera(30)};
window.raton=(type,x,y,o={})=>cdp('Input.dispatchMouseEvent',{type,x,y,button:o.der?'right':type==='mouseMoved'&&!o.pulsado?'none':'left',buttons:o.pulsado||type==='mousePressed'?1:0,clickCount:o.n||1,modifiers:(o.ctrl?2:0)|(o.shift?8:0)});
window.clic=async(x,y,o={})=>{await raton('mouseMoved',x,y);await raton('mousePressed',x,y,o);await raton('mouseReleased',x,y,o);if(o.n===2){}await espera(40)};window.clicEn=async(e,o)=>{if(typeof e==='string')e=document.querySelector(e);const r=e.getBoundingClientRect();await clic(r.left+r.width/2,r.top+r.height/2,o)};
window.arrastra=async(a,b,c,d,o={})=>{await raton('mouseMoved',a,b);await raton('mousePressed',a,b,o);for(let i=1;i<=6;i++)await raton('mouseMoved',a+(c-a)*i/6,b+(d-b)*i/6,{pulsado:1});await raton('mouseReleased',c,d);await espera(40)};";
        [STAThread]
        static int Main()
        {
            var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); File.Delete(err); Environment.SetEnvironmentVariable("EXE_OFI_PRUEBA", "1");
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; if (!Lab.Prueba) { Console.WriteLine("falta EXE_LAB_DIR"); return 2; }
            var ctx = new ApplicationContext(); var t = new Timer { Interval = 1 }; t.Tick += async (s, e) => { t.Stop(); try { await Todo(); } catch (Exception ex) { Ok("sin caerse", false, ex.ToString()); } Oficina.CerrarTodo(); ctx.ExitThread(); }; t.Start(); Application.Run(ctx);
            if (File.Exists(err)) Ok("0 errores internos", false, File.ReadAllText(err)); else Ok("0 errores internos", true);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "resultado.txt"), sal.ToString()); Console.WriteLine(mal + " fallos"); return mal;
        }
        static async Task Todo()
        {
            var parte = Environment.GetEnvironmentVariable("EXE_OFI_PARTE"); var g = File.ReadAllText(Path.Combine(Environment.GetEnvironmentVariable("EXE_OFI_GUION"), parte + ".js")); string elegida = null; Oficina.PruebaRuta = b => elegida; int n = 0;
            foreach (var trozo in g.Split(new[] { "//// " }, StringSplitOptions.RemoveEmptyEntries).Where(x => !x.StartsWith("//")))
            {
                n++; int k = trozo.IndexOf('\n'); var r = trozo.Substring(0, k).Trim().Replace("$D", D_); var antes = Oficina.Ventanas.Count; var reloj = System.Diagnostics.Stopwatch.StartNew(); if (r.StartsWith("- ")) Oficina.Nueva(r.Substring(2), null); else Oficina.Abrir(r);
                VentanaOficina v = null; for (int i = 0; i < 400 && (v = Oficina.Ventanas.LastOrDefault())?.V?.Listo != true; i++) await Task.Delay(25); if (v?.V?.Listo != true) { Ok("abre " + r, false); return; }
                bool lista = false; for (int i = 0; i < 280 && !lista; i++) { await Task.Delay(25); lista = await v.V.Js("!!window.OF") == "true"; } Ok("abre " + r + " (" + reloj.ElapsedMilliseconds + " ms)", lista); if (!lista) { await v.V.Js("window.EE='';addEventListener('error',e=>EE+=e.message+' '+e.filename.split('/').pop()+':'+e.lineno+':'+e.colno+'\\n'+(e.error&&e.error.stack||''));addEventListener('unhandledrejection',e=>EE+=e.reason&&e.reason.stack||e.reason);for(const s of [...document.scripts])if(s.type==='module'){const n=document.createElement('script');n.type='module';n.src=s.src+'?1';document.head.append(n)}"); await Task.Delay(700); Ok("por qué", false, await v.V.Js("EE")); await v.V.Foto(Path.Combine(D_, "fallo_" + parte + n + ".png")); return; }
                await v.V.Js(Ayuda + "window.$D=" + Oficina.Js.Serialize(D_) + ";(async()=>{try{" + trozo.Substring(k) + "\n}catch(e){ok('guion',false,e.stack||e)}window.FIN=true})()"); reloj.Restart();
                while (true)
                {
                    var q = await v.V.Js("window.FIN||null"); if (q == "true") break; if (reloj.ElapsedMilliseconds > 60000) { Ok("a tiempo", false, parte + n); await v.V.Foto(Path.Combine(D_, "fallo_" + parte + n + ".png")); break; }
                    var p = D.Dic(Oficina.Js.DeserializeObject(await v.V.Js("window.PIDO&&!PIDO.ya?(PIDO.ya=1,PIDO):null"))); if (p == null) { await Task.Delay(5); continue; }
                    string S(string x) => D.Str(D.Get(p, x)) ?? ""; string res = "null";
                    try { switch (S("q")) { case "foto": await Task.Delay(150); await v.V.Foto(Path.Combine(D_, parte + "_" + S("n") + ".png")); break; case "ruta": elegida = S("r").Replace("$D", D_); break; case "cdp": res = await v.V.Cdp(S("m"), S("j")); break; case "menu": res = Oficina.Js.Serialize(v.V.Menu); break; case "skin": if (App.Panel == null) App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-5000, 100) }; App.Panel.SkinNombre = S("n"); Tema.Recolorear(); break; case "borradores": res = Oficina.Borradores(v.Tipo).Count.ToString(); break; case "texto": res = Oficina.Js.Serialize(File.ReadAllText(S("r").Replace("$D", D_))); break; case "existe": res = File.Exists(S("r").Replace("$D", D_)) ? "true" : "false"; break; case "toca": File.SetLastWriteTimeUtc(S("r").Replace("$D", D_), DateTime.UtcNow.AddSeconds(5)); break; case "memoria": res = v.V.Procesos().Sum(i => { try { using (var x = System.Diagnostics.Process.GetProcessById(i)) return x.PrivateMemorySize64 >> 20; } catch { return 0; } }).ToString(); break; } }
                    catch (Exception ex) { Ok("pide " + S("q") + S("m"), false, ex.Message); }
                    await v.V.Js("HECHO(" + res + ")");
                }
                foreach (var o in D.Arr(Oficina.Js.DeserializeObject(await v.V.Js("window.RES")))) { var l = D.Arr(o); Ok(D.Str(l[0]), l[1] is bool b && b, D.Str(l[2])); }
                v.Sucio = false; Oficina.QuitarBorrador(v.Id); v.CerrarYa(); await Task.Delay(100);
            }
        }
    }
}
