// Ver juntos: la página del vídeo (la usa JuntosVista.cs). Todo lo que viene de otra persona se pone con textContent, nunca como html.
namespace Exe
{
    static class JuntosPagina
    {
        public const string Html = @"
<!doctype html><html lang=""es""><meta charset=""utf-8""><title>Ver juntos</title><style>
:root{--c:#3cf}*{box-sizing:border-box}html,body{margin:0;height:100%;background:#000;color:#eee;font:15px 'Segoe UI',Arial,sans-serif;overflow:hidden;user-select:none}
video{position:fixed;inset:0;width:100%;height:100%;background:#000}video::cue{background:rgba(0,0,0,.55);color:#fff;font-family:'Segoe UI',Arial,sans-serif}
.ui{transition:opacity .25s}.quieto{cursor:none}.quieto .ui{opacity:0;pointer-events:none}
#arriba{position:fixed;left:0;right:0;top:0;padding:14px 18px 34px;background:linear-gradient(rgba(0,0,0,.75),transparent);display:flex;flex-wrap:wrap;gap:8px;align-items:center}
#nom{font-weight:600;margin-right:auto;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;max-width:55%}
.per{background:rgba(0,0,0,.55);border:1px solid rgba(255,255,255,.25);border-radius:14px;padding:3px 11px 4px;font-size:13px;max-width:240px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.per i{display:inline-block;width:8px;height:8px;border-radius:50%;background:#999;margin-right:7px}.per.lista i{background:#6e7}.per.otro i,.per.preparando i{background:#fc5}
#abajo{position:fixed;left:0;right:0;bottom:0;padding:44px 18px 14px;background:linear-gradient(transparent,rgba(0,0,0,.85))}
#barra{height:22px;display:flex;align-items:center;cursor:pointer;position:relative}#pista{height:5px;width:100%;background:rgba(255,255,255,.28);border-radius:3px;overflow:hidden}#va{height:100%;width:0;background:var(--c)}#ahi{position:absolute;bottom:24px;transform:translateX(-50%);background:#111;border:1px solid #555;border-radius:4px;padding:1px 7px;font-size:13px;display:none}
#mandos{display:flex;align-items:center;gap:8px;margin-top:4px}button{background:rgba(20,20,24,.6);color:#fff;border:1px solid rgba(255,255,255,.28);border-radius:7px;height:36px;min-width:38px;padding:0 11px;font:inherit;font-size:14px;cursor:pointer}button:hover,button:focus-visible{border-color:var(--c);outline:none}button:disabled{opacity:.35;cursor:default}#pp{font-size:17px;width:54px}
#t{font-variant-numeric:tabular-nums;margin:0 8px;white-space:nowrap}.hueco{flex:1}#vol{width:90px;accent-color:var(--c)}.car{background:none;border:0;font-size:21px;min-width:0;padding:0 4px}.car:hover{transform:scale(1.25)}
.menu{position:fixed;right:18px;bottom:104px;background:rgba(18,18,22,.96);border:1px solid var(--c);border-radius:9px;padding:8px;display:none;max-height:60vh;overflow:auto;min-width:220px}.menu.si{display:block}.menu b{display:block;padding:4px 10px;color:var(--c);font-size:13px}.menu button{display:block;width:100%;text-align:left;background:none;border:0;margin:1px 0;height:32px}.menu button:hover{background:rgba(255,255,255,.12)}.menu button.si{font-weight:700;color:var(--c)}
#centro{position:fixed;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;pointer-events:none;gap:14px;font-size:20px;text-align:center;padding:0 40px}#prog{width:min(420px,70vw);height:8px;background:#333;border-radius:4px;overflow:hidden}#prog div{height:100%;width:0;background:var(--c)}
#avisos{position:fixed;left:18px;bottom:112px;display:flex;flex-direction:column;gap:6px;pointer-events:none}.av{background:rgba(0,0,0,.72);border-left:3px solid var(--c);padding:6px 12px;border-radius:4px;transition:opacity .5s}
.sube{position:fixed;bottom:110px;font-size:52px;pointer-events:none;text-align:center;animation:sube 3.2s ease-out forwards}.sube small{display:block;font-size:14px;text-shadow:0 1px 3px #000}@keyframes sube{0%{transform:translateY(0) scale(.6);opacity:0}15%{opacity:1;transform:translateY(-20px) scale(1)}100%{transform:translateY(-38vh);opacity:0}}
@media (max-width:760px){.car{display:none}#vol{width:60px}}
</style><body>
<video id=""v"" playsinline disablepictureinpicture></video>
<div id=""centro""><div id=""ct"">Un momento…</div><div id=""prog"" hidden><div></div></div></div>
<div id=""avisos""></div>
<div id=""arriba"" class=""ui""><span id=""nom""></span><span id=""gente"" style=""display:contents""></span></div>
<div id=""abajo"" class=""ui""><div id=""barra""><div id=""pista""><div id=""va""></div></div><div id=""ahi""></div></div>
<div id=""mandos""><button id=""pp"" title=""Pausa para todos (Espacio)"">▶</button><button id=""m10"" title=""10 segundos atrás (flecha izquierda)"">−10</button><button id=""p10"" title=""10 segundos adelante (flecha derecha)"">+10</button><span id=""t"">0:00 / 0:00</span><button id=""mudo"" title=""Tu volumen (M)"">🔊</button><input id=""vol"" type=""range"" min=""0"" max=""100"" value=""100"" title=""Tu volumen (flechas arriba y abajo)""><span class=""hueco""></span><span id=""caras"" style=""display:contents""></span><span class=""hueco""></span><button id=""bs"" title=""Solo cambian para ti"">Subtítulos</button><button id=""ba"" title=""Solo cambia para ti"">Idioma</button><button id=""bj"" title=""Si el tuyo va corrido"">Ajustar</button><button id=""bg"" title=""Pantalla completa (F)"">⛶</button></div></div>
<div id=""ms"" class=""menu""></div><div id=""ma"" class=""menu""></div><div id=""mj"" class=""menu""></div>
<script>'use strict';
const $=i=>document.getElementById(i),v=$('v'),di=o=>chrome.webview.postMessage(o),CARAS=['😂','😮','❤️','😱','👏','💀'];
let est={toca:false,pos:0,falta:0,rx:0},hay=false,puedo=true,mio=0,sub=-1,sonido=0,red='dentro',saltado=0,quiere=null,nSubs=[],nSon=[];
const hora=s=>{s=Math.max(0,Math.floor(s||0));const h=Math.floor(s/3600),m=Math.floor(s/60)%60,x=String(s%60).padStart(2,'0');return h?h+':'+String(m).padStart(2,'0')+':'+x:m+':'+x};
const meta=()=>{if(!est.toca)return est.pos;const d=performance.now()-est.rx-est.falta;return est.pos+Math.max(0,d)/1000};
const corre=()=>est.toca&&performance.now()-est.rx>=est.falta&&meta()+mio>=0&&meta()+mio<(v.duration||1e9);
function cuadra(){if(!hay)return;const q=Math.max(0,Math.min((v.duration||1e9),meta()+mio)),a=performance.now();
 if(!corre()){if(!v.paused)v.pause();v.playbackRate=1;if(Math.abs(v.currentTime-q)>.04&&!v.seeking&&a-saltado>200){saltado=a;v.currentTime=q}return}
 if(v.paused)v.play().catch(()=>{});if(v.seeking)return;const d=q-v.currentTime;window.DESV=d;
 if(Math.abs(d)>.35){if(a-saltado>1200){saltado=a;v.playbackRate=1;v.currentTime=q+.06}}else v.playbackRate=Math.abs(d)<.025?1:1+Math.max(-.08,Math.min(.08,d*.6))}
function pinta(){const m=quiere!=null?quiere:meta(),D=v.duration||0;$('va').style.width=(D?Math.min(100,m/D*100):0)+'%';$('t').textContent=hora(Math.min(m,D||m))+' / '+hora(D);$('pp').textContent=est.toca?'❚❚':'▶'}
setInterval(()=>{cuadra();pinta()},100);
const pide=(que,en)=>{if(!hay)return;if(!puedo){aviso('Solo quien ha creado la sala puede pausar');return}di({t:'pon',que,en:Math.max(0,Math.min(v.duration||0,en))})};
const pp=()=>pide(est.toca?'pausa':'sigue',meta());const salta=s=>pide('salta',meta()+s);
function aviso(x){const d=document.createElement('div');d.className='av';d.textContent=x;$('avisos').append(d);while($('avisos').children.length>4)$('avisos').firstChild.remove();setTimeout(()=>d.style.opacity=0,3500);setTimeout(()=>d.remove(),4100)}
function cara(n,c){const d=document.createElement('div');d.className='sube';d.textContent=CARAS[c]||'';const s=document.createElement('small');s.textContent=n;d.append(s);d.style.left=(8+Math.random()*76)+'%';document.body.append(d);setTimeout(()=>d.remove(),3300)}
CARAS.forEach((e,i)=>{const b=document.createElement('button');b.className='car';b.textContent=e;b.title='La ven todos';let u=0;b.onclick=()=>{if(performance.now()-u<350)return;u=performance.now();di({t:'cara',c:i})};$('caras').append(b)});
function menu(id){for(const m of ['ms','ma','mj'])$(m).classList.toggle('si',m===id&&!$(m).classList.contains('si'))}
function lista(id,tit,l,cual,f){const m=$(id);m.textContent='';const b=document.createElement('b');b.textContent=tit;m.append(b);l.forEach(([k,n])=>{const x=document.createElement('button');x.textContent=n;if(k===cual)x.className='si';x.onclick=()=>f(k);m.append(x)})}
function menus(){lista('ms','SUBTÍTULOS (solo para ti)',[[-1,'Sin subtítulos'],...nSubs.map((n,i)=>[i,n])],sub,k=>{sub=k;menus();menu('');quitaSub();if(k>=0){aviso('Buscando los subtítulos…');di({t:'sub',n:k})}});
 lista('ma','IDIOMA (solo para ti)',nSon.map((n,i)=>[i,n]),sonido,k=>{menu('');if(k!==sonido)di({t:'sonido',n:k})});
 lista('mj','EL MÍO VA '+(mio?(mio>0?'+':'−')+Math.abs(mio).toFixed(2).replace('.',',')+' s':'IGUAL'),[[.25,'El mío va tarde  (+0,25 s)'],[-.25,'El mío va antes  (−0,25 s)'],[5,'Mucho más tarde  (+5 s)'],[-5,'Mucho antes  (−5 s)'],[0,'Dejarlo como estaba']],null,k=>{mio=k?Math.round((mio+k)*100)/100:0;menus()});
 $('bs').disabled=!nSubs.length;$('ba').hidden=nSon.length<2}
function quitaSub(){for(const t of [...v.querySelectorAll('track')])t.remove()}
$('pp').onclick=pp;$('m10').onclick=()=>salta(-10);$('p10').onclick=()=>salta(10);$('bg').onclick=()=>di({t:'pantalla'});$('bs').onclick=()=>menu('ms');$('ba').onclick=()=>menu('ma');$('bj').onclick=()=>menu('mj');
const pon=x=>{v.volume=x/100;v.muted=false;$('vol').value=x;$('mudo').textContent=x==0?'🔇':'🔊'};$('vol').oninput=e=>pon(+e.target.value);$('mudo').onclick=()=>{v.muted=!v.muted;$('mudo').textContent=v.muted?'🔇':'🔊'};
const en=e=>{const r=$('pista').getBoundingClientRect();return Math.max(0,Math.min(1,(e.clientX-r.left)/r.width))*(v.duration||0)};
$('barra').onpointerdown=e=>{if(!hay||!puedo){if(!puedo)pide('salta',0);return}$('barra').setPointerCapture(e.pointerId);quiere=en(e);pinta()};$('barra').onpointermove=e=>{const a=$('ahi');a.style.display='block';a.style.left=Math.max(30,Math.min(innerWidth-66,e.clientX-18))+'px';a.textContent=hora(en(e));if(quiere!=null){quiere=en(e);pinta()}};$('barra').onpointerleave=()=>$('ahi').style.display='none';$('barra').onpointerup=()=>{if(quiere!=null){pide('salta',quiere);est.pos=quiere;est.rx=performance.now();est.falta=0;quiere=null}};
let cl=0;v.onclick=()=>{if($('ms').classList.contains('si')||$('ma').classList.contains('si')||$('mj').classList.contains('si')){menu('');return}clearTimeout(cl);cl=setTimeout(pp,230)};v.ondblclick=()=>{clearTimeout(cl);di({t:'pantalla'})};
function sube(){const c=v.textTracks[0]&&v.textTracks[0].cues,q=document.body.classList.contains('quieto');if(c)for(const x of c){const l=q?'auto':-4;if(x.line!==l)x.line=l}}   // con los mandos a la vista, los subtítulos van más arriba
let q=0;const mueve=()=>{if(document.body.classList.contains('quieto')){document.body.classList.remove('quieto');sube()}clearTimeout(q);q=setTimeout(()=>{if(est.toca&&!document.querySelector('.menu.si')&&quiere==null){document.body.classList.add('quieto');sube()}},2600)};addEventListener('pointermove',mueve);
addEventListener('keydown',e=>{const k=e.key;if(e.ctrlKey||e.altKey)return;if(k===' '||k==='k'){pp()}else if(k==='ArrowLeft')salta(-10);else if(k==='ArrowRight')salta(10);else if(k==='ArrowUp')pon(Math.min(100,+$('vol').value+5));else if(k==='ArrowDown')pon(Math.max(0,+$('vol').value-5));else if(k==='m')$('mudo').click();else if(k==='f'||k==='F11')di({t:'pantalla'});else if(k==='Escape')di({t:'salpantalla'});else return;e.preventDefault();mueve()});
document.addEventListener('focusin',e=>{if(e.target.tagName==='BUTTON'||e.target.id==='vol')e.target.blur()});
function centro(x,p){$('centro').style.display=x?'flex':'none';$('ct').textContent=x||'';$('prog').hidden=p==null;if(p!=null)$('prog').firstChild.style.width=p*100+'%'}
v.onloadedmetadata=()=>{hay=true;centro('');menus();di({t:'va'});if(sub>=0)di({t:'sub',n:sub});mueve()};v.onerror=()=>{if(v.getAttribute('src')){hay=false;di({t:'mal',x:v.error?v.error.code+' '+v.error.message:'?'})}};
chrome.webview.addEventListener('message',e=>{const m=e.data;switch(m.t){
 case'est':{const ant=est.toca;est={toca:m.toca,pos:m.pos,falta:m.falta,rx:performance.now()};if(ant!==est.toca)mueve();cuadra();pinta();break}
 case'pon':hay=false;quitaSub();if($('nom').textContent!==m.n){sub=-1;mio=0}$('nom').textContent=m.n;nSubs=m.subs;nSon=m.sonidos;sonido=m.sonido;menus();v.src=m.u;break;
 case'prepara':hay=false;if(v.getAttribute('src')){v.removeAttribute('src');v.load()}centro(m.x,m.v);break;
 case'falla':hay=false;centro(m.x);break;
 case'sub':if(m.n!==sub)break;quitaSub();if(!m.u){aviso('Esos subtítulos no se pueden leer');sub=-1;menus();break}{const t=document.createElement('track');t.kind='subtitles';t.src=m.u;t.onload=sube;v.append(t);t.track.mode='showing'}break;
 case'dice':aviso(m.x);break;case'cara':cara(m.n,m.c);break;case'color':document.documentElement.style.setProperty('--c',m.c);break;case'grande':$('bg').textContent=m.si?'🗗':'⛶';break;
 case'sala':puedo=m.puedo;if(m.red!==red){red=m.red;if(red==='buscando')aviso('Se ha cortado. Intento volver a la sala…');if(red==='fuera')aviso('Ya no estás en la sala')}$('gente').textContent='';for(const g of m.gente){const d=document.createElement('span');d.className='per '+(g.q==='otro'?'otro':g.e);d.append(document.createElement('i'),g.n+(g.yo?' (tú)':'')+(g.q==='otro'?': otra versión':g.e==='preparando'?': preparando':g.e==='eligiendo'?': eligiendo':g.e==='cerrado'?': fuera':''));$('gente').append(d)}break;
}});
di({t:'lista',hevc:v.canPlayType('video/mp4; codecs=""hvc1.1.6.L120.90""')!==''&&v.canPlayType('video/mp4; codecs=""hvc1.2.4.L120.90""')!==''});
</script></body></html>
";
    }
}
