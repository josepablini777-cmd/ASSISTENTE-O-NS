// EL PUENTE con c00lgui (C#) y EL REPRODUCTOR de la vista previa.
// Archivos: los sirve c00lgui en 127.0.0.1 con una clave secreta en la dirección (/<clave>/m/<id>, /p/ = copia que Edge entiende,
// /v/ = solo voz, /s/ = solo música, /tira/ = miniaturas, /onda/ = picos).
import { S, on, emite, lim, activos, tiempoFuente, volumen, medio, total, durMedio, ventana, fin, pista } from './nucleo.js';
import { pintar } from './pintor.js';
import { cadena, claveVoz, filtroVoz, hayVoz } from './voces.js';

export const CLAVE = location.pathname.split('/')[1];
const W = window.chrome?.webview, espera = new Map(); let num = 0;
export const pide = (que, d = {}) => new Promise((ok, mal) => { const id = ++num; espera.set(id, { ok, mal }); W?.postMessage({ id, que, ...d }); });
export const pideConArchivos = (que, d, archivos) => new Promise((ok, mal) => { const id = ++num; espera.set(id, { ok, mal }); W?.postMessageWithAdditionalObjects({ id, que, ...d }, archivos); });
W?.addEventListener('message', e => {
  const m = e.data; if (m.ev) { emite('cs:' + m.ev, m.d); return; }
  const x = espera.get(m.id); if (!x) return; espera.delete(m.id); m.error ? x.mal(new Error(m.error)) : x.ok(m.r);
});
export const dir = (clase, id) => `/${CLAVE}/${clase}/${id}`;
export const urlDe = m => dir(m.copia ? 'p' : 'm', m.id);
// Edge abre 6 conexiones por dirección como mucho: cada vídeo que se lee va por una puerta distinta del servidor
let vez = 0; export const puerta = ruta => { const l = S.info?.puertas; return (l?.length ? l[vez++ % l.length] : '') + ruta; };

// ---------- imágenes ----------
const imgs = new Map();
export function imagen(m) {
  if (imgs.has(m.id)) return imgs.get(m.id).img;
  const x = { img: null }; imgs.set(m.id, x);
  x.lista = fetch(urlDe(m)).then(r => r.blob()).then(b => createImageBitmap(b)).then(b => { x.img = b; ensuciar(); }).catch(() => pedirCopia(m));
  return null;
}
export async function imagenLista(m) { imagen(m); await imgs.get(m.id).lista; return imgs.get(m.id).img; }
export const soltarImagen = id => imgs.delete(id);

// lo que Edge no abre (GIF, AVI, HEVC...) se convierte una vez y se usa la copia
const pidiendo = new Set();
export async function pedirCopia(m) {
  if (m.copia || pidiendo.has(m.id)) return; pidiendo.add(m.id); m.preparando = true; emite('medios');
  emite('aviso', `Preparando «${m.nombre}» para poder editarlo…`);
  try { await pide('copia', { medio: m.id }); m.copia = true; soltarImagen(m.id); emite('aviso', `«${m.nombre}» listo.`); } catch (e) { m.roto = true; emite('aviso', `No se puede abrir «${m.nombre}»: ${e.message}`, true); }
  m.preparando = false; pidiendo.delete(m.id); for (const [k, j] of jug) if (j.m === m.id) tirar(k);
  emite('medios'); sincronizar(true); emite('cambio');
}

// ---------- jugadores: un <video>/<audio> por elemento que se ve u oye (o que está a punto) ----------
let ac = null, maestro = null, medidor = null, trabajo = false; const jug = new Map();
export const VOZ_PROC = new URL('voces-proc.js', import.meta.url).href;
export function nivel() { if (!medidor) return 0; const b = new Uint8Array(medidor.fftSize); medidor.getByteTimeDomainData(b); let m = 0; for (const v of b) m = Math.max(m, Math.abs(v - 128)); return m / 128; }
let callado = false; const suVol = () => callado ? 0 : S.volVista ?? 1;
export function volumenGeneral(v) { S.volVista = v; if (maestro) maestro.gain.value = suVol(); }
export function callar(si) { callado = si; if (maestro) maestro.gain.value = suVol(); }   // al grabar la voz: que no se cuele el vídeo
function audio() {
  if (!ac) {
    ac = new AudioContext(); maestro = ac.createGain(); maestro.gain.value = suVol(); medidor = ac.createAnalyser(); medidor.fftSize = 1024; maestro.connect(medidor); maestro.connect(ac.destination);
    // el cambiador de voz (tono y bits) va en un AudioWorklet: hasta que carga, esas voces suenan sin esa parte
    ac.audioWorklet.addModule(VOZ_PROC).then(() => { trabajo = true; for (const j of jug.values()) j.vk = null; sincronizar(!S.toca); }).catch(e => console.error(e));
  }
  return ac;
}
// ---------- sonido procesado una vez por ffmpeg (Mejorar voz con IA y voces de calidad): ver EditorVoz.cs ----------
// Mientras se prepara, suena con la cadena de Web Audio; cuando está, se oye el archivo, que es justo lo que se exporta.
const PROC = new Map();
const huella = s => { let a = 0x811c9dc5, b = 0x9e3779b9; for (let i = 0; i < s.length; i++) { const c = s.charCodeAt(i); a = Math.imul(a ^ c, 16777619) >>> 0; b = Math.imul(b ^ c, 2246822519) >>> 0; } return a.toString(36).padStart(7, '0') + b.toString(36).padStart(7, '0'); };
export function procDe(it) {
  const m = medio(it.medio); if (!m?.audio || (it.tipo !== 'video' && it.tipo !== 'audio')) return null;
  const lv = it.limpia && it.limpia !== 'no' ? it.limpia : ''; if (!lv && !hayVoz(it)) return null;
  const voz = lv === 'afondo' ? 'solovoz' : it.voz !== 'normal' && m.separado ? it.voz : ''; if (voz && !m.separado) return null;
  const filtro = filtroVoz(it, 48000, true, 'p');
  return { m, voz, limpia: lv || 'no', filtro, clave: huella(m.id + '|' + voz + '|' + lv + '|' + filtro) };
}
export const procListo = it => { const p = procDe(it); return p && PROC.get(p.clave)?.estado === 'listo' ? p : null; };
export const procEstado = it => { const p = procDe(it); return p ? PROC.get(p.clave) || { estado: 'nada', pct: 0 } : null; };
export function procesar(it) {
  const p = procDe(it); if (!p) return Promise.resolve(null);
  let x = PROC.get(p.clave); if (x) return x.prom;
  x = { estado: 'haciendo', pct: 0 }; PROC.set(p.clave, x); emite('proc');
  x.prom = pide('procesar', { medio: p.m.id, clave: p.clave, voz: p.voz, limpia: p.limpia, filtro: p.filtro }).then(
    () => { x.estado = 'listo'; x.pct = 1; emite('proc'); sincronizar(!S.toca); return p.clave; },
    e => { x.estado = 'mal'; x.error = e.message; emite('proc'); emite('aviso', 'No se ha podido preparar la voz: ' + e.message, true); return null; });
  return x.prom;
}
on('cs:procesado', d => { const x = PROC.get(d.clave); if (x && d.pct != null && x.estado === 'haciendo') { x.pct = d.pct; emite('proc'); } });
function quiere(it) {
  const m = medio(it.medio); if (!m || m.roto || m.preparando || m.falta) return [];
  const p = procDe(it), pl = p && PROC.get(p.clave)?.estado === 'listo'; if (p && !PROC.has(p.clave)) procesar(it);
  const sep = pl ? dir('pr', m.id + '~' + p.clave) : it.voz !== 'normal' && m.separado ? dir(it.voz === 'solovoz' ? 'v' : 's', m.id) : null;
  if (it.tipo === 'video') return [{ k: it.id + ':v', tipo: 'video', url: urlDe(m), suena: !sep, m }, ...(sep ? [{ k: it.id + ':a', tipo: 'audio', url: sep, suena: true, m, pr: pl }] : [])];
  return [{ k: it.id + ':a', tipo: 'audio', url: sep || urlDe(m), suena: true, m, pr: pl }];
}
function tirar(k) { const j = jug.get(k); if (!j) return; jug.delete(k); try { j.el.pause(); j.nodo?.disconnect(); j.cad?.parar(); j.g?.disconnect(); j.el.onerror = null; j.el.removeAttribute('src'); j.el.load(); } catch { } }
// mete (o cambia) la cadena del cambiador de voz entre el elemento y su volumen
function vozJug(j, it) {
  const cv = j.pr ? '' : claveVoz(it), k = cv + (trabajo ? '+' : ''); if (!j.nodo || j.vk === k) return; j.vk = k;   // ya procesado: suena tal cual
  try { j.nodo.disconnect(); } catch { } j.cad?.parar(); j.cad = null;
  let c = null; try { c = cv ? cadena(ac, it, trabajo) : null; } catch (e) { console.error(e); }
  if (c) { j.nodo.connect(c.i); c.o.connect(j.g); j.cad = c; } else j.nodo.connect(j.g);
}
export function tirarTodos() { for (const k of [...jug.keys()]) tirar(k); }
function crearJug(q) {
  const el = document.createElement(q.tipo); el.preload = 'auto'; el.playsInline = true; el.crossOrigin = 'anonymous'; el.src = puerta(q.url);
  const j = { el, url: q.url, m: q.m.id, tipo: q.tipo, meta: null, pr: !!q.pr };
  el.onerror = () => { if (jug.get(q.k) === j) pedirCopia(q.m); };
  el.onloadedmetadata = () => { if (q.tipo === 'video' && !el.videoWidth) pedirCopia(q.m); else sincronizar(!S.toca); };
  el.onloadeddata = el.onseeked = () => { if (j.meta != null && !S.toca && Math.abs(el.currentTime - j.meta) > 0.01) { const x = j.meta; j.meta = null; el.currentTime = x; } else { j.meta = null; ensuciar(); } };
  try { j.nodo = audio().createMediaElementSource(el); j.g = ac.createGain(); j.g.gain.value = 0; j.nodo.connect(j.g); j.g.connect(maestro); } catch (e) { console.error(e); }
  jug.set(q.k, j); return j;
}
function buscar(j, t) { if (j.el.seeking && !S.toca) { j.meta = t; return; } if (Math.abs(j.el.currentTime - t) > 0.004) { j.meta = t; j.el.currentTime = t; } }

// pone a cada jugador en su sitio. exacto = al saltar o en pausa (posición justa)
export function sincronizar(exacto = false) {
  if (!S.p) return;
  const T = S.t, vivos = new Set(), act = new Map(activos(Math.min(T, Math.max(0, total() - 1e-3))).map(a => [a.it.id, a]));
  for (const it of S.p.items) {
    if (it.tipo !== 'video' && it.tipo !== 'audio') continue;
    const w = ventana(it), a0 = w ? w.a : it.pos, a = act.get(it.id);
    if (!a && !(T >= a0 - 2 && T < a0)) continue;       // ni suena ni está a punto
    for (const q of quiere(it)) {
      vivos.add(q.k); let j = jug.get(q.k);
      if (j && j.url !== q.url) { tirar(q.k); j = null; }
      j ??= crearJug(q); const el = j.el; if (el.readyState < 1) continue;
      const tt = a ? T : a0, bruto = it.ini + (tt - it.pos) * it.vel, t = tiempoFuente(it, tt), quieto = bruto < 0 || bruto > durMedio(it) - 0.02;
      if (el.preservesPitch !== it.tono) el.preservesPitch = it.tono;
      if (q.suena) vozJug(j, it);
      const v = lim(it.vel, 0.0625, 16); if (el.playbackRate !== v) el.playbackRate = v;
      const pi = pista(it.pista), vol = a && q.suena && !pi.muda && S.toca ? volumen(it, T, a.tr) : 0;
      if (j.g) { if (exacto) j.g.gain.value = vol; else j.g.gain.setTargetAtTime(vol, ac.currentTime, 0.012); }
      if (S.toca && a && !quieto) { if (Math.abs(el.currentTime - t) > (exacto ? 0.03 : 0.22)) { j.meta = null; el.currentTime = t; } if (el.paused) el.play().catch(() => { }); }
      else { if (!el.paused) el.pause(); buscar(j, t); }
    }
  }
  for (const k of [...jug.keys()]) if (!vivos.has(k)) tirar(k);
}
// lo que el pintor necesita de cada medio
export function fuente(it) {
  const m = medio(it.medio); if (!m) return null;
  if (it.tipo === 'imagen') { const i = imagen(m); return i && { img: i, w: i.width, h: i.height }; }
  const el = jug.get(it.id + ':v')?.el; return el && el.readyState >= 2 && el.videoWidth ? { img: el, w: el.videoWidth, h: el.videoHeight } : null;
}
export const dimDe = it => { const m = medio(it.medio); return m ? { w: m.w, h: m.h } : null; };

// ---------- pintar la vista ----------
let lienzo = null, cx = null, sucio = true, t0 = 0, r0 = 0;
export function montar(canvas) { lienzo = canvas; cx = canvas.getContext('2d', { alpha: false }); requestAnimationFrame(vuelta); }
export const ensuciar = () => { sucio = true; };
export function tamVista(w, h) { const k = Math.min(1, w / S.p.w, h / S.p.h), a = Math.max(2, Math.round(S.p.w * k)), b = Math.max(2, Math.round(S.p.h * k)); if (lienzo.width !== a || lienzo.height !== b) { lienzo.width = a; lienzo.height = b; } ensuciar(); }
export function pintarYa() { if (S.p && lienzo) { try { pintar(cx, S.p, S.t, fuente, lienzo.width / S.p.w); } catch (e) { console.error(e); emite('error', e); } } sucio = false; emite('pintado'); }
function vuelta() {
  requestAnimationFrame(vuelta); if (!S.p) return;
  if (S.toca) {
    S.t = t0 + (performance.now() - r0) / 1000; const T = total();
    if (S.t >= T) { S.t = T; S.toca = false; sincronizar(true); emite('toca'); } else sincronizar();
    sucio = true; emite('t');
  }
  if (sucio) pintarYa();
}
export function ir(t, tocar = S.toca) {
  const antes = S.toca, T = total(); S.t = lim(t, 0, tocar ? T : Math.max(T, t)); S.toca = !!tocar && T > 0 && S.t < T;
  if (S.toca) { audio().resume(); t0 = S.t; r0 = performance.now(); }
  sincronizar(true); ensuciar(); emite('t'); if (antes !== S.toca) emite('toca');
}
export function tocar() { if (S.toca) ir(Math.round(S.t * S.p.fps) / S.p.fps, false); else ir(S.t >= total() - 0.03 ? 0 : S.t, true); }
on('cambio', () => { if (S.toca) { t0 = S.t; r0 = performance.now(); } sincronizar(true); ensuciar(); });
