// LA LÍNEA DE TIEMPO: un lienzo con las pistas. Arrastrar para mover (a otra pista o a una nueva), bordes para recortar,
// puntos de arriba para los fundidos, cuadro de selección, imán, zoom con Ctrl+rueda y menús con el botón derecho.
import { S, on, emite, lim, reloj, item, pista, principal, medio, fin, total, dePista, elegir, cambiar, apuntar, desapuntarSiIgual, empaquetar, libre, acepta, buscarPista, nuevaPista, sitioPrincipal, durMedio, vecinoIzq, ventana, esMedio, elegidos, ponerMedio, cortarEn, deMedio, claseDe, ponerFormatoDe, rangoDe, ponerRango } from './nucleo.js';
import { ir, dir, CLAVE, imagen } from './motor.js';
import { efectoDe } from './grafica.js';
import { hayVoz, nombreVoz } from './voces.js';

export const CAB = 150; const REG = 26; let cv, cx, W = 0, H = 0, dpr = 1, tira = null; export const V = { pps: 60, sx: 0, sy: 0, arr: null, encima: null }; let col = {}, sucio = true;
export const repintar = () => { sucio = true; };
const X = t => CAB + (t - V.sx) * V.pps, T = x => Math.max(0, V.sx + (x - CAB) / V.pps);
const alto = pi => pi.principal ? 66 : pi.tipo === 'audio' ? 44 : S.p.items.some(i => i.pista === pi.id && (i.tipo === 'video' || i.tipo === 'imagen')) || !S.p.items.some(i => i.pista === pi.id) && /V[ÍI]DEO/.test(pi.nombre) ? 50 : 30;
// hueco de arriba (para soltar una capa nueva, como en CapCut): con pocas pistas, la principal queda hacia el centro
const hueco = () => { const t = S.p.pistas.reduce((a, x) => a + alto(x) + 3, 0); return Math.round(lim((H - REG - t) * 0.42, 22, 110)); };
export function filas() { let y = REG + hueco() - V.sy; return S.p.pistas.map(pi => { const r = { pi, y, h: alto(pi) }; y += r.h + 3; return r; }); }
const filaEn = y => filas().find(f => y >= f.y - 1 && y < f.y + f.h + 2);
const altoTotal = () => S.p.pistas.reduce((a, x) => a + alto(x) + 3, REG + hueco() + 40);
// lo que se dibuja y se puede pulsar (botón de transición entre clips, «+» de la principal): se rehace al dibujar
let zonas = []; export const zonasDe = () => zonas;
const ICONO = { 'VÍDEO': '🎞', TEXTO: 'T', EFECTO: '✨', FORMA: '◆', AUDIO: '🎵' };
const iconoDe = pi => pi.principal ? '🎬' : pi.tipo === 'audio' ? '🎵' : ICONO[claseDe(S.p.items.find(i => i.pista === pi.id) || { tipo: /TEXTO|SUBT/.test(pi.nombre) ? 'texto' : /EFECTO/.test(pi.nombre) ? 'efecto' : 'video' })];

export function montarLinea(canvas, menu) {
  cv = canvas; cx = cv.getContext('2d'); V.menu = menu;
  const med = () => { const r = cv.getBoundingClientRect(); dpr = devicePixelRatio || 1; W = r.width; H = r.height; cv.width = Math.round(W * dpr); cv.height = Math.round(H * dpr); repintar(); };
  new ResizeObserver(med).observe(cv); med();
  cv.addEventListener('pointerdown', abajo); cv.addEventListener('pointermove', mueve); cv.addEventListener('pointerup', arriba); cv.addEventListener('pointercancel', arriba);
  cv.addEventListener('pointerleave', () => { if (V.raton != null) { V.raton = null; repintar(); } });
  cv.addEventListener('dblclick', e => { const b = bajo(e.offsetX, e.offsetY); if (b?.it) emite('doble', b.it); });
  cv.addEventListener('contextmenu', e => { e.preventDefault(); derecho(e); });
  cv.addEventListener('wheel', e => {
    e.preventDefault(); if (e.ctrlKey) zoom(e.deltaY < 0 ? 1.2 : 1 / 1.2, T(e.offsetX));
    else if (e.shiftKey || (altoTotal() <= H && !e.altKey)) V.sx = Math.max(0, V.sx + (e.deltaY || e.deltaX) / V.pps); else if (e.altKey || Math.abs(e.deltaX) > Math.abs(e.deltaY)) V.sx = Math.max(0, V.sx + (e.deltaX || e.deltaY) / V.pps);
    else V.sy = lim(V.sy + e.deltaY * 0.5, 0, Math.max(0, altoTotal() - H)); repintar();
  }, { passive: false });
  for (const e of ['cambio', 'sel', 'medios', 'toca']) on(e, repintar);
  on('t', () => { if (S.toca || !V.arr) seguir(); repintar(); });
  const vuelta = () => { requestAnimationFrame(vuelta); if (sucio && S.p) { sucio = false; V.sy = lim(V.sy, 0, Math.max(0, altoTotal() - H)); try { dibujar(); } catch (e) { console.error(e); } } }; vuelta();
}
export function ponerColores(c) { col = c; repintar(); }
export function zoom(f, t = S.t) { const x = X(t); V.pps = lim(V.pps * f, 0.5, 900); V.sx = Math.max(0, t - (x - CAB) / V.pps); repintar(); emite('zoom'); }
export function verTodo() { V.pps = lim((W - CAB - 40) / Math.max(4, total()), 0.5, 400); V.sx = 0; V.sy = 0; const f = filas().find(x => x.pi.principal); if (f) V.sy = lim(f.y + f.h + 4 - H, 0, Math.max(0, altoTotal() - H)); repintar(); emite('zoom'); }
function seguir() { const v = (W - CAB) / V.pps; if (S.t < V.sx || S.t > V.sx + v * 0.96) V.sx = Math.max(0, S.t - v * 0.12); }

// ---------- miniaturas y ondas (las hace c00lgui con ffmpeg) ----------
const tiras = new Map(), ondas = new Map();
function laTira(m) { if (!tiras.has(m.id)) { const i = new Image(); tiras.set(m.id, null); i.onload = () => { tiras.set(m.id, i); repintar(); }; i.onerror = () => setTimeout(() => tiras.get(m.id) || tiras.delete(m.id), 4000); i.src = dir('tira', m.id); } return tiras.get(m.id); }
function laOnda(m) { if (!ondas.has(m.id)) { ondas.set(m.id, null); fetch(dir('onda', m.id)).then(r => r.ok ? r.arrayBuffer() : Promise.reject()).then(b => { ondas.set(m.id, new Uint8Array(b)); repintar(); }).catch(() => { }); } return ondas.get(m.id); }
export const olvidar = id => { tiras.delete(id); ondas.delete(id); };

// ---------- dibujo ----------
function dibujar() {
  const c = cx; c.setTransform(dpr, 0, 0, dpr, 0, 0); c.clearRect(0, 0, W, H); c.fillStyle = col.campo; c.fillRect(0, 0, W, H); c.textBaseline = 'middle';
  const fs = filas(), vis = (W - CAB) / V.pps; zonas = [];
  c.save(); c.beginPath(); c.rect(0, REG, W, H - REG); c.clip();
  // las zonas donde soltar para una pista nueva (mientras se arrastra algo)
  const so = V.sobre, ar = V.arr?.modo === 'mover' && V.arr.movido ? V.arr : null, nueva = ar?.pistaNueva ?? so?.nueva;
  if ((ar || so) && fs.length) { const f0 = fs[0], fz = fs[fs.length - 1]; c.setLineDash([6, 4]); c.lineWidth = 1; c.font = '11px Arial'; c.textAlign = 'center';
    const zona = (y, h, t, on) => { if (h < 10) return; c.strokeStyle = on ? col.acento : col.linea; c.fillStyle = on ? col.acento + '22' : 'transparent'; c.fillRect(CAB + 4, y, W - CAB - 8, h); c.strokeRect(CAB + 4.5, y + 0.5, W - CAB - 9, h - 1); c.fillStyle = on ? col.acento : col.gris; c.fillText(t, CAB + (W - CAB) / 2, y + h / 2); };
    const tipo = ar ? (ar.it.tipo === 'audio' ? 'audio' : 'visual') : so.tipo;
    if (tipo !== 'audio' && dePista(principal().id).length) zona(Math.max(REG + 3, f0.y - 40), Math.min(36, f0.y - REG - 6), '＋  suelta aquí para una capa nueva', nueva === 0);
    if (tipo === 'audio') zona(fz.y + fz.h + 4, Math.min(34, H - (fz.y + fz.h + 6)), '＋  suelta aquí para una pista de sonido nueva', nueva === fs.length);
    c.setLineDash([]); c.textAlign = 'left'; }
  for (const f of fs) {
    if (f.y > H || f.y + f.h < REG) continue; const d = V.arr?.pistaNueva == null && V.arr?.destino === f.pi.id;
    c.fillStyle = d ? col.carrilD : f.pi.principal ? col.carrilP : col.carril; c.fillRect(CAB, f.y, W - CAB, f.h);
    c.save(); c.beginPath(); c.rect(CAB, Math.max(REG, f.y - 2), W - CAB, f.h + 4); c.clip(); if (f.pi.oculta || f.pi.muda) c.globalAlpha = 0.4;
    const its = dePista(f.pi.id);
    for (const it of its) { const x = X(it.pos), w = it.dur * V.pps; if (x + w < CAB || x > W) continue; c.save(); if (V.arr?.modo === 'mover' && V.arr.movido && V.arr.l.some(q => q.it === it)) c.globalAlpha *= 0.25; elemento(c, it, x, f.y, w, f.h); c.restore(); }
    // entre dos clips pegados: el botón de la transición (como en CapCut)
    if (f.h >= 30 && !V.arr) for (const it of its) { const v = vecinoIzq(it); if (!v || it.dur * V.pps < 26 || v.dur * V.pps < 26) continue; const x = X(it.pos); if (x < CAB || x > W) continue; const con = it.entra && it.entra.tipo !== 'no', s = 18, y = f.y + f.h / 2 - s / 2;
      c.fillStyle = con ? col.acento : 'rgba(20,20,20,.85)'; c.strokeStyle = '#fff'; c.lineWidth = 1; c.beginPath(); c.roundRect(x - s / 2, y, s, s, 4); c.fill(); c.stroke(); c.fillStyle = con ? '#000' : '#fff'; c.font = 'bold 11px Arial'; c.textAlign = 'center'; c.fillText(con ? '⧓' : '⇄', x, y + s / 2 + 1); c.textAlign = 'left';
      zonas.push({ x: x - s / 2, y, w: s, h: s, que: 'trans', it, f }); }
    // la principal: «+» para añadir más (o la caja grande si está vacía)
    if (f.pi.principal) { const fx = its.length ? X(fin(its[its.length - 1])) + 8 : CAB + 10, w = its.length ? 34 : Math.min(360, W - CAB - 20);
      if (fx < W) { c.setLineDash([5, 3]); c.strokeStyle = col.acento; c.fillStyle = col.acento + '1a'; c.beginPath(); c.roundRect(fx, f.y + 4, w, f.h - 8, 6); c.fill(); c.stroke(); c.setLineDash([]); c.fillStyle = col.acento; c.textAlign = 'center'; c.font = its.length ? 'bold 20px Arial' : 'bold 13px Arial'; c.fillText(its.length ? '+' : '＋  Añade vídeos o fotos (o arrástralos aquí)', fx + w / 2, f.y + f.h / 2 + 1); c.textAlign = 'left'; zonas.push({ x: fx, y: f.y + 4, w, h: f.h - 8, que: 'anadir', f }); } }
    c.restore();
  }
  const a = V.arr;
  if (a?.modo === 'mover' && a.movido) for (const q of a.l) {
    let y, h; if (a.pistaNueva != null) { const f = fs[Math.min(a.pistaNueva, fs.length - 1)]; h = 30; y = a.pistaNueva >= fs.length ? f.y + f.h + 4 : a.pistaNueva === 0 ? Math.max(REG + 3, f.y - 38) : f.y - 4; c.fillStyle = col.acento; if (a.pistaNueva > 0 && a.pistaNueva < fs.length) { c.fillRect(CAB, y - 1, W - CAB, 3); y -= 14; } } else { const f = fs.find(x => x.pi.id === (a.l.length > 1 ? q.it.pista : a.destino)); if (!f) continue; y = f.y; h = f.h; }
    const x = X(q.pos); c.save(); c.globalAlpha = 0.85; c.beginPath(); c.rect(CAB, REG, W, H); c.clip(); elemento(c, q.it, x, y, q.it.dur * V.pps, h); c.globalAlpha = 1; c.strokeStyle = '#fff'; c.setLineDash([5, 3]); c.strokeRect(x, y, q.it.dur * V.pps, h); c.setLineDash([]);
    if (pista(a.destino)?.principal && S.p.seguido && a.l.length === 1 && a.pistaNueva == null) { c.fillStyle = '#fff'; const xi = X(a.hueco ?? q.pos); c.fillRect(xi - 1.5, y - 2, 3, h + 4); } c.restore();
  }
  if (a?.modo === 'cuadro') { c.fillStyle = col.acento + '33'; c.strokeStyle = col.acento; const x = Math.min(a.x0, a.x1), y = Math.min(a.y0, a.y1); c.fillRect(x, y, Math.abs(a.x1 - a.x0), Math.abs(a.y1 - a.y0)); c.strokeRect(x, y, Math.abs(a.x1 - a.x0), Math.abs(a.y1 - a.y0)); }
  // cabeceras
  c.fillStyle = col.fondo; c.fillRect(0, REG, CAB - 1, H);
  for (const f of fs) {
    if (f.y > H || f.y + f.h < REG) continue; c.fillStyle = col.carril; c.fillRect(2, f.y, CAB - 5, f.h); c.fillStyle = f.pi.principal ? col.acento : col.linea; c.fillRect(2, f.y, 3, f.h);
    c.font = '12px "Segoe UI Emoji", Arial'; c.fillStyle = col.acento; c.textAlign = 'center'; c.fillText(iconoDe(f.pi) || '', 18, f.y + f.h / 2 + 1);
    c.font = 'bold 10px Consolas'; c.fillStyle = col.acento; c.textAlign = 'left'; c.fillText(f.pi.nombre, 29, f.y + f.h / 2, CAB - 80);
    const b = (i, q, on) => { c.font = '12px "Segoe UI Emoji"'; c.textAlign = 'center'; c.globalAlpha = on ? 1 : 0.35; c.fillStyle = '#fff'; c.fillText(q, CAB - 16 - i * 19, f.y + f.h / 2 + 1); c.globalAlpha = 1; };
    b(0, f.pi.bloqueada ? '🔒' : '🔓', f.pi.bloqueada); if (f.pi.tipo === 'visual') b(1, '👁', !f.pi.oculta); if (f.pi.tipo === 'audio' || S.p.items.some(i => i.pista === f.pi.id && i.tipo === 'video')) b(f.pi.tipo === 'audio' ? 1 : 2, f.pi.muda ? '🔇' : '🔊', !f.pi.muda);
  }
  c.restore(); c.textAlign = 'left';
  // regla y marcas
  c.fillStyle = col.fondo; c.fillRect(0, 0, W, REG); let p = 600; for (const q of [1 / S.p.fps, 0.1, 0.25, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600]) if (q * V.pps >= 62) { p = q; break; }
  c.font = '10px Consolas'; for (let i = Math.floor(V.sx / p); i * p <= V.sx + vis; i++) { const x = X(i * p); if (x < CAB - 1) continue; c.fillStyle = col.gris; c.fillRect(x, REG - 8, 1, 8); c.fillText(reloj(i * p, p < 0.1 ? 2 : p < 1 ? 1 : 0), x + 3, 9); for (let j = 1; j < 5; j++) c.fillRect(x + j * p * V.pps / 5, REG - 4, 1, 4); }
  // el trozo que se exporta: una banda en la regla (se tira de sus bordes) y lo de fuera, apagado
  const ra = rangoDe(); if (ra) { const xa = Math.max(CAB, X(ra.a)), xb = Math.max(CAB, X(ra.b)); c.fillStyle = 'rgba(0,0,0,.45)'; if (xa > CAB) c.fillRect(CAB, REG, xa - CAB, H); if (xb < W) c.fillRect(xb, REG, W - xb, H); c.fillStyle = '#40d060'; c.fillRect(xa, REG - 5, xb - xa, 4); for (const [q, d] of [[ra.a, 1], [ra.b, -1]]) { const x = X(q); if (x < CAB - 1) continue; c.fillRect(x - (d < 0 ? 3 : 0), 11, 3, H); c.fillRect(x - (d < 0 ? 8 : 0), 11, 8, 3); } }
  for (const m of S.p.marcas) { const x = X(m.t); if (x < CAB) continue; c.fillStyle = '#ffd21e'; c.beginPath(); c.moveTo(x - 5, 12); c.lineTo(x + 5, 12); c.lineTo(x + 5, 20); c.lineTo(x, 25); c.lineTo(x - 5, 20); c.fill(); c.fillRect(x - 0.5, 25, 1, H); if (m.nota) { c.font = 'bold 10px Arial'; c.fillText(m.nota, x + 8, 18); } }
  if (a?.iman != null) { c.fillStyle = '#ffe600'; c.fillRect(X(a.iman) - 0.5, REG, 1, H); }
  // la línea que sigue al ratón, con su hora en la regla
  if (V.raton != null && !a && V.raton >= CAB) { const t = T(V.raton), xr = X(t); c.fillStyle = 'rgba(255,255,255,.35)'; c.fillRect(xr - 0.5, REG, 1, H); c.font = '10px Consolas'; const tx = reloj(t, 2), tw = c.measureText(tx).width + 8; c.fillStyle = 'rgba(0,0,0,.8)'; c.fillRect(xr + 4, 2, tw, 14); c.fillStyle = '#fff'; c.fillText(tx, xr + 8, 9); }
  const x = X(S.t); if (x >= CAB - 1) { c.fillStyle = '#fff'; c.fillRect(x - 1, 8, 2, H); c.fillStyle = col.acento; c.beginPath(); c.moveTo(x - 7, 3); c.lineTo(x + 7, 3); c.lineTo(x + 7, 12); c.lineTo(x, 19); c.lineTo(x - 7, 12); c.fill(); c.strokeStyle = '#fff'; c.lineWidth = 1; c.stroke(); }
  c.fillStyle = col.gris; c.font = '10px Consolas'; c.fillText(reloj(total(), 1), 10, 13);
}
function elemento(c, it, x, y, w, h) {
  const m = it.medio && medio(it.medio), sel = S.sel.has(it.id); c.beginPath(); c.roundRect(x + 0.5, y + 1, Math.max(2, w - 1), h - 2, 4); c.save(); c.clip();
  c.fillStyle = it.tipo === 'texto' ? col.texto : it.tipo === 'forma' ? col.forma : it.tipo === 'efecto' ? col.efecto : it.tipo === 'audio' ? col.audio : col.video; c.fillRect(x, y, w, h);
  const x0 = Math.max(CAB, x), x1 = Math.min(W, x + w), hOnda = it.tipo === 'audio' ? h - 2 : it.tipo === 'video' && m?.audio && h > 54 ? 18 : 0, hf = h - hOnda;
  if (it.tipo === 'video' && m && !m.roto) {
    const t = laTira(m); if (t) { const n = Math.max(1, Math.round(t.width / 96)), fw = hf * 96 / 54; for (let q = Math.floor((x0 - x) / fw); x + q * fw < x1; q++) { const s = it.ini + ((q + 0.5) * fw / V.pps) * it.vel, k = lim(Math.floor(s / m.dur * n), 0, n - 1); c.drawImage(t, k * 96, 0, 96, 54, x + q * fw, y, fw + 0.5, hf); } }
  } else if (it.tipo === 'imagen' && m) { const i = imagen(m); if (i) { const fw = hf * i.width / i.height; for (let q = Math.floor((x0 - x) / fw); x + q * fw < x1; q++) c.drawImage(i, x + q * fw, y, fw, hf); } }
  if (hOnda && m?.audio) {
    const o = laOnda(m); if (it.tipo === 'video') { c.fillStyle = 'rgba(0,0,0,.55)'; c.fillRect(x, y + hf, w, hOnda); }
    if (o) { c.fillStyle = it.voz !== 'normal' ? '#ffe070' : col.onda; const md = y + hf + hOnda / 2, v = Math.min(1.6, it.claves.vol?.length ? 1 : it.vol); c.beginPath(); for (let q = Math.floor(x0); q < x1; q += 2) { const a = Math.floor((it.ini + (q - x) / V.pps * it.vel) * 20), b = Math.max(a + 1, Math.floor((it.ini + (q + 2 - x) / V.pps * it.vel) * 20)); let z = 0; for (let k = a; k < b && k < o.length; k++) if (o[k] > z) z = o[k]; const g = Math.max(0.5, Math.min(1, z / 255 * v) * (hOnda / 2 - 1)); c.rect(q, md - g, 1.4, g * 2); } c.fill(); }
  }
  // fundidos del sonido
  if (esMedio(it) && m?.audio) { c.fillStyle = 'rgba(0,0,0,.5)'; const fa = it.fEntra * V.pps, fb = it.fSale * V.pps, yy = y + hf * (it.tipo === 'audio' ? 0 : 1), ya = it.tipo === 'audio' ? y : y + hf; if (fa > 1) { c.beginPath(); c.moveTo(x, ya); c.lineTo(x + fa, ya); c.lineTo(x, y + h); c.fill(); } if (fb > 1) { c.beginPath(); c.moveTo(x + w, ya); c.lineTo(x + w - fb, ya); c.lineTo(x + w, y + h); c.fill(); } }
  // nombre y etiquetas
  const et = [it.tipo === 'texto' ? 'T  ' + it.texto.replace(/\n/g, ' ') : it.tipo === 'forma' ? it.tapa && it.tapa !== 'no' ? '▦ tapar' : '◆ ' + it.forma : it.tipo === 'efecto' ? '✨ ' + Object.keys(it.efectos || {}).map(k => efectoDe.get(k)?.n || k).join(' + ') : m?.nombre ?? '¿?']; if (m?.falta) et.unshift('⚠ FALTA'); if (m?.preparando) et.unshift('⏳'); if (it.vel !== 1) et.push(+it.vel.toFixed(2) + 'x'); if (esMedio(it) && m?.audio) { if (it.vol === 0 && !it.claves.vol) et.push('🔇'); else if (it.vol !== 1) et.push(Math.round(it.vol * 100) + '%'); } if (it.voz === 'sinvoz') et.push('SIN VOZ'); if (it.voz === 'solovoz') et.push('SOLO VOZ'); if (it.medio && (Object.keys(it.filtros || {}).length || Object.keys(it.efectos || {}).length)) et.push('fx');
  if (it.limpia && it.limpia !== 'no') et.push('✨ voz ' + ({ suave: 'suave', normal: 'mejorada', afondo: 'a fondo' }[it.limpia] ?? ''));
  if (hayVoz(it)) et.push('🎙 ' + nombreVoz(it));
  if (w > 24) { c.font = '10px Arial'; let tx = Math.max(x, CAB) + 5; for (const e of et) { const q = Math.min(c.measureText(e).width, x + w - tx - 8); if (q < 8) break; if (it.medio) { c.fillStyle = 'rgba(0,0,0,.65)'; c.fillRect(tx - 2, y + 3, q + 4, 13); } c.fillStyle = '#fff'; c.fillText(e, tx, !it.medio ? y + h / 2 : y + 10, q); tx += q + 7; } }
  // lo que dura, abajo a la derecha (si cabe)
  if (w > 110 && h >= 30) { c.font = '9px Consolas'; const d = reloj(it.dur, 1), dw = c.measureText(d).width, dx = Math.min(x + w, W) - dw - 6, dy = y + h - (it.tipo === 'video' && hOnda ? hOnda + 8 : 8); if (dx > Math.max(x, CAB) + 40) { c.fillStyle = 'rgba(0,0,0,.6)'; c.fillRect(dx - 3, dy - 6, dw + 6, 12); c.fillStyle = '#ddd'; c.fillText(d, dx, dy); } }
  c.restore(); c.lineWidth = sel ? 2 : 1; c.strokeStyle = sel ? '#fff' : col.bordeItem; c.beginPath(); c.roundRect(x + 0.5, y + 1, Math.max(2, w - 1), h - 2, 4); c.stroke();
  if (sel) { c.fillStyle = '#fff'; if (w > 16) { c.fillRect(x + 1, y + h * 0.25, 3, h * 0.5); c.fillRect(x + w - 4, y + h * 0.25, 3, h * 0.5); } if (esMedio(it) && m?.audio && w > 50) for (const q of [x + it.fEntra * V.pps, x + w - it.fSale * V.pps]) { c.beginPath(); c.arc(lim(q, x + 6, x + w - 6), y + 5, 4, 0, 7); c.fill(); c.strokeStyle = '#000'; c.lineWidth = 1; c.stroke(); } }
  const ks = new Set(); for (const l of Object.values(it.claves || {})) for (const k of l) ks.add(Math.round(k.t * 100) / 100); for (const k of ks) { const q = x + k * V.pps, yy = y + h - 7; c.fillStyle = Math.abs(S.t - it.pos - k) < 0.02 ? '#fff' : '#ffd21e'; c.beginPath(); c.moveTo(q, yy - 4); c.lineTo(q + 4, yy); c.lineTo(q, yy + 4); c.lineTo(q - 4, yy); c.fill(); }
  const ve = ventana(it); if (ve) { const a = X(ve.a), b = X(ve.b); c.fillStyle = 'rgba(255,255,255,.28)'; c.fillRect(a, y + 1, b - a, h - 2); c.fillStyle = '#fff'; const mx = X(it.pos) + (ve.vecino ? 0 : (b - a) / 2); c.beginPath(); c.moveTo(mx - 7, y + h / 2 - 6); c.lineTo(mx, y + h / 2); c.lineTo(mx - 7, y + h / 2 + 6); c.moveTo(mx + 7, y + h / 2 - 6); c.lineTo(mx, y + h / 2); c.lineTo(mx + 7, y + h / 2 + 6); c.fill(); }
}

// ---------- ratón ----------
function bajo(mx, my) {
  if (my < REG) { const r = my > 9 && rangoDe(); for (const k of r ? ['a', 'b'] : []) if (mx >= CAB && Math.abs(X(r[k]) - mx) < 7 && Math.abs(X(S.t) - mx) > 5) return { regla: true, rango: k }; return { regla: true }; } for (const z of zonas) if (mx >= z.x && mx <= z.x + z.w && my >= z.y && my <= z.y + z.h) return z.que === 'trans' ? { f: z.f, it: z.it, trans: true } : { f: z.f, anadir: true };
  const f = filaEn(my); if (!f) return null; if (mx < CAB) return { f, cab: Math.floor((CAB - 6 - mx) / 19) };
  for (const it of dePista(f.pi.id).reverse()) {
    const a = X(it.pos), b = X(fin(it)); if (mx < a - 4 || mx > b + 4) continue; const g = Math.min(7, (b - a) / 4), sel = S.sel.has(it.id);
    if (sel && esMedio(it) && medio(it.medio)?.audio && my < f.y + 11 && b - a > 50) { const p = lim(a + it.fEntra * V.pps, a + 6, b - 6), q = lim(b - it.fSale * V.pps, a + 6, b - 6); if (Math.abs(mx - p) < 7) return { f, it, fund: 'fEntra' }; if (Math.abs(mx - q) < 7) return { f, it, fund: 'fSale' }; }
    if (mx < a + g) return { f, it, lado: 'ini' }; if (mx > b - g) return { f, it, lado: 'fin' }; if (mx >= a && mx <= b) return { f, it };
  }
  return { f };
}
const pegas = salvo => [0, S.t, ...S.p.marcas.map(m => m.t), ...S.p.items.filter(i => !salvo.has(i.id)).flatMap(i => [i.pos, fin(i)])];
function iman(ts, salvo) { if (!S.iman) return null; let r = null, d = 9 / V.pps; for (const c of pegas(salvo)) for (const t of ts) if (Math.abs(c - t) < d) { d = Math.abs(c - t); r = { d: c - t, en: c }; } return r; }
export function botonPista(pi, n) {
  const tieneVideo = S.p.items.some(i => i.pista === pi.id && i.tipo === 'video');
  cambiar(() => { if (n === 0) pi.bloqueada = !pi.bloqueada; else if (n === 1 && pi.tipo === 'visual') pi.oculta = !pi.oculta; else if (n === 1 || (n === 2 && tieneVideo)) pi.muda = !pi.muda; });
}
function abajo(e) {
  cv.focus(); cv.setPointerCapture(e.pointerId); const mx = e.offsetX, my = e.offsetY; if (e.button === 1) { V.arr = { modo: 'mano', x: mx, y: my, sx: V.sx, sy: V.sy }; return; } if (e.button) return; const b = bajo(mx, my);
  if (b?.anadir) { emite('anadirArchivos'); return; }
  if (!b || b.regla || (!b.it && b.cab == null)) {
    if (b?.rango) { apuntar(); V.arr = { modo: 'rango', k: b.rango }; return; }
    if (b?.regla) { if (mx >= CAB) { V.arr = { modo: 'cabezal', toca: S.toca }; ir(T(mx), false); } return; }
    if (mx < CAB) return; V.arr = { modo: 'cuadro', x0: mx, y0: my, x1: mx, y1: my, antes: e.ctrlKey || e.shiftKey ? [...S.sel] : [] }; return;
  }
  if (b.trans) { elegir(b.it.id); emite('verTrans', b.it); return; }
  if (b.cab != null) { if (b.cab >= 0 && b.cab < 3) botonPista(b.f.pi, b.cab); return; }
  const it = b.it; if (e.ctrlKey || e.shiftKey) { elegir(it.id, true); return; } if (!S.sel.has(it.id)) elegir(it.id); if (b.f.pi.bloqueada) return;
  if (b.fund) { apuntar(); V.arr = { modo: 'fundido', it, p: b.fund }; return; }
  if (b.lado) { apuntar(); V.arr = { modo: 'borde', it, lado: b.lado, o: structuredClone(it), mx }; return; }
  const l = elegidos().filter(x => !pista(x.pista).bloqueada).map(x => ({ it: x, pos0: x.pos, pos: x.pos })); V.arr = { modo: 'mover', l, it, x: mx, y: my, t0: T(mx), destino: it.pista, alt: e.altKey };
}
function mueve(e) {
  const mx = e.offsetX, my = e.offsetY, a = V.arr;
  if (!a) { const b = bajo(mx, my); cv.style.cursor = b?.rango ? 'ew-resize' : b?.fund || b?.trans || b?.anadir || b?.cab >= 0 && b.cab < 3 ? 'pointer' : b?.lado ? 'ew-resize' : b?.it ? 'grab' : 'default'; const r = mx >= CAB ? mx : null; if (r !== V.raton) { V.raton = r; repintar(); } return; }
  repintar(); if (mx > W - 24) V.sx += 12 / V.pps; else if (mx < CAB + 14 && a.modo !== 'cuadro' && V.sx > 0) V.sx = Math.max(0, V.sx - 12 / V.pps);
  if (a.modo === 'mano') { V.sx = Math.max(0, a.sx - (mx - a.x) / V.pps); V.sy = lim(a.sy - (my - a.y), 0, Math.max(0, altoTotal() - H)); }
  else if (a.modo === 'cabezal') { let t = T(mx); if (S.iman && !e.altKey) for (const c of pegas(new Set())) if (c !== S.t && Math.abs(c - t) * V.pps < 5) { t = c; break; } ir(t, false); }
  else if (a.modo === 'rango') { const r = rangoDe() || { a: 0, b: total() }; let t = Math.min(T(mx), total()); if (S.iman && !e.altKey) t = iman([t], new Set())?.en ?? t; S.p.rango = a.k === 'a' ? { a: Math.min(t, r.b - 0.2), b: r.b } : { a: r.a, b: Math.max(t, r.a + 0.2) }; emite('cambio'); emite('estado', `trozo: ${reloj(S.p.rango.a, 1)} → ${reloj(S.p.rango.b, 1)}`); }
  else if (a.modo === 'cuadro') { a.x1 = mx; a.y1 = my; const x = Math.min(a.x0, mx), x2 = Math.max(a.x0, mx), y = Math.min(a.y0, my), y2 = Math.max(a.y0, my), r = new Set(a.antes); for (const f of filas()) if (f.y < y2 && f.y + f.h > y) for (const it of dePista(f.pi.id)) if (X(it.pos) < x2 && X(fin(it)) > x) r.add(it.id); elegir([...r]); }
  else if (a.modo === 'fundido') { const it = a.it, v = a.p === 'fEntra' ? T(mx) - it.pos : fin(it) - T(mx); it[a.p] = lim(v, 0, it.dur - (a.p === 'fEntra' ? it.fSale : it.fEntra)); if (it[a.p] < 4 / V.pps) it[a.p] = 0; emite('cambio'); emite('estado', `fundido: ${it[a.p].toFixed(1)} s`); }
  else if (a.modo === 'borde') estirar(a, mx);
  else if (a.modo === 'mover') {
    if (!a.movido && Math.hypot(mx - a.x, my - a.y) < 5) return; a.movido = true; let dt = T(mx) - a.t0; const m0 = Math.min(...a.l.map(q => q.pos0)); dt = Math.max(dt, -m0);
    const salvo = new Set(a.l.map(q => q.it.id)), pegadoP = S.p.seguido && a.l.length === 1 && pista(a.destino)?.principal, im = pegadoP ? null : iman(a.l.flatMap(q => [q.pos0 + dt, q.pos0 + dt + q.it.dur]), salvo); a.iman = im ? im.en : null; if (im) dt += im.d; for (const q of a.l) q.pos = Math.max(0, q.pos0 + dt);
    if (a.l.length === 1) {
      const fs = filas(), it = a.it, f = filaEn(my); a.pistaNueva = null; a.hueco = null; const entre = fs.findIndex(x => Math.abs(my - (x.y - 2)) < 5), tipo = it.tipo === 'audio' ? 'audio' : 'visual', vale = i => tipo === 'audio' ? i > fs.findIndex(x => x.pi.principal) : i <= fs.findIndex(x => x.pi.principal);
      if (my > fs[fs.length - 1].y + fs[fs.length - 1].h + 2 && tipo === 'audio') a.pistaNueva = fs.length; else if (my < fs[0].y - 2 && tipo === 'visual') a.pistaNueva = 0; else if (entre >= 0 && entre > 0 && vale(entre)) a.pistaNueva = entre; else if (f && acepta(f.pi, it)) a.destino = f.pi.id;
      if (pista(a.destino).principal && S.p.seguido) { const l = dePista(a.destino).filter(x => x !== it); let t = 0; a.hueco = 0; for (const x of l) { if (T(mx) > t + x.dur / 2) a.hueco = t + x.dur; t += x.dur; } a.centro = T(mx); }
    }
    emite('estado', a.pistaNueva != null ? 'soltar aquí: pista nueva' : `→ ${pista(a.destino).nombre} en ${reloj(a.l[0].pos, 2)}`);
  }
}
function estirar(a, mx) {
  const { it, lado, o } = a; let t = T(mx); const im = iman([t], new Set([it.id])); a.iman = im ? im.en : null; if (im) t = im.en; const min = 2 / S.p.fps, D = durMedio(it), pr = pista(it.pista).principal && S.p.seguido; Object.assign(it, { pos: o.pos, dur: o.dur, ini: o.ini, claves: structuredClone(o.claves) }); if (o.pals) it.pals = [...o.pals];
  const vec = dePista(it.pista).filter(x => x !== it);
  if (lado === 'fin') { let f = Math.max(o.pos + min, t); if (D < Infinity) f = Math.min(f, o.pos + (D - o.ini) / o.vel); if (!pr) for (const v of vec) if (v.pos >= o.pos + o.dur - 1e-3) f = Math.min(f, v.pos); it.dur = f - o.pos; }
  else { let p = Math.min(fin(o) - min, Math.max(0, t)); if (D < Infinity) p = Math.max(p, o.pos - o.ini / o.vel); if (!pr) for (const v of vec) if (fin(v) <= o.pos + 1e-3) p = Math.max(p, fin(v)); const d = p - o.pos; it.pos = p; it.dur = o.dur - d; if (D < Infinity) it.ini = Math.max(0, o.ini + d * o.vel); for (const l of Object.values(it.claves)) for (const k of l) k.t -= d; if (it.pals) it.pals = it.pals.map(x => x - d); }
  for (const [k, l] of Object.entries(it.claves)) { it.claves[k] = l.filter(q => q.t >= -0.01 && q.t <= it.dur + 0.01); if (!it.claves[k].length) it.claves[k] = [{ ...l[lado === 'ini' ? l.length - 1 : 0], t: 0 }]; }
  it.fEntra = Math.min(o.fEntra, it.dur / 2); it.fSale = Math.min(o.fSale, it.dur / 2); if (pr) empaquetar(); emite('cambio'); emite('estado', `dura ${reloj(it.dur, 2)}`);
}
function arriba(e) {
  const a = V.arr; if (!a) return; V.arr = null; repintar(); emite('estado', ''); const mx = e.offsetX;
  if (a.modo === 'borde' || a.modo === 'fundido' || a.modo === 'rango') { desapuntarSiIgual(); emite('cambio'); emite('sel'); }
  else if (a.modo === 'cuadro') { if (Math.hypot(a.x1 - a.x0, a.y1 - a.y0) < 4) { if (!a.antes.length) elegir([]); ir(T(mx), false); } }
  else if (a.modo === 'mover') {
    if (!a.movido) { if (S.sel.size > 1) elegir(a.it.id); return; }
    cambiar(() => {
      let l = a.l; if (a.alt) { l = l.map(q => { const c = structuredClone(q.it); c.id = Math.random().toString(36).slice(2, 9); S.p.items.push(c); return { it: c, pos: q.pos }; }); S.sel = new Set(l.map(q => q.it.id)); }
      if (l.length === 1) { const it = l[0].it; if (a.pistaNueva != null) { it.pos = l[0].pos; it.pista = nuevaPista(it.tipo === 'audio' ? 'audio' : 'visual', a.pistaNueva, claseDe(it)).id; } else if (pista(a.destino).principal && S.p.seguido) { it.pista = a.destino; it.pos = (a.hueco ?? 0) - 1e-4; } else { it.pos = l[0].pos; it.pista = libre(a.destino, it.pos, fin(it), new Set([it.id])) ? a.destino : buscarPista(it, it.pos, a.destino); } if (it.entra && !vecinoIzq(it) && !a.alt) delete it.entra; }
      else { const s = new Set(l.map(q => q.it.id)); for (const q of l) q.it.pos = q.pos; for (const q of l) if (!(pista(q.it.pista).principal && S.p.seguido) && !libre(q.it.pista, q.it.pos, fin(q.it), s)) q.it.pista = buscarPista(q.it, q.it.pos, q.it.pista); }
    }); emite('sel');
  }
}
// soltar un medio (del panel) o archivos en un punto de la línea
export const sitioDe = (x, y) => { const f = filaEn(y); return { t: x >= CAB ? (iman([T(x)], new Set())?.en ?? T(x)) : null, pista: f?.pi.id ?? null }; };
// encima de todas las pistas = una capa nueva; debajo de todas (sonido) = una pista de sonido nueva
function zonaNueva(y, tipo) { const fs = filas(); if (!fs.length) return null; const f0 = fs[0], fz = fs[fs.length - 1]; if (tipo !== 'audio' && y < f0.y - 2 && dePista(principal().id).length) return 0; if (tipo === 'audio' && y > fz.y + fz.h + 2) return fs.length; return null; }
export function soltarMedio(m, x, y) {
  const s = sitioDe(x, y), n = zonaNueva(y, m.tipo);
  return cambiar(() => {
    let it;
    if (n != null) { it = deMedio(m); if (m.tipo === 'video' && !S.p.formatoPuesto && m.w && m.h) ponerFormatoDe(m); it.pos = Math.max(0, s.t ?? S.t); it.pista = nuevaPista(m.tipo === 'audio' ? 'audio' : 'visual', n === 0 ? 0 : null, claseDe(it)).id; S.p.items.push(it); empaquetar(); }
    else it = ponerMedio(m, s.t, s.pista && acepta(pista(s.pista), { tipo: m.tipo }) ? s.pista : null);
    S.sel = new Set([it.id]); return it;
  });
}
// mientras se arrastra un medio desde el panel o un archivo desde Windows: enseña dónde caerá
export function pasando(x, y, tipo) { const v = tipo == null ? null : { x, y, tipo, nueva: zonaNueva(y, tipo) }; if (JSON.stringify(v) !== JSON.stringify(V.sobre ?? null)) { V.sobre = v; repintar(); } }

// ---------- menú del botón derecho ----------
function derecho(e) {
  const b = bajo(e.offsetX, e.offsetY); if (b?.it) { if (!S.sel.has(b.it.id)) elegir(b.it.id); emite('menuItem', e, b.it); return; }
  if (b?.f) {
    const pi = b.f.pi, i = S.p.pistas.indexOf(pi), l = S.p.pistas, ve = (k) => l[i + k] && (l[i + k].tipo === pi.tipo), mv = k => cambiar(() => { l.splice(i, 1); l.splice(i + k, 0, pi); });
    V.menu(e.clientX, e.clientY, [['Subir pista', () => mv(-1), !ve(-1)], ['Bajar pista', () => mv(1), !ve(1)], null, ['Añadir capa de vídeo o texto', () => cambiar(() => { delete nuevaPista('visual').sola; })], ['Añadir pista de audio', () => cambiar(() => { delete nuevaPista('audio').sola; })], null, ['Elegir todo lo de esta pista', () => elegir(dePista(pi.id).map(x => x.id))], ['Pegar aquí', () => emite('pegarEn', T(e.offsetX)), !S.copia], null, ['Borrar pista', () => cambiar(() => { l.splice(i, 1); S.p.items = S.p.items.filter(x => x.pista !== pi.id); }), pi.principal]]);
  } else if (b?.regla) { const t = T(e.offsetX), m = S.p.marcas.find(x => Math.abs(X(x.t) - e.offsetX) < 8); V.menu(e.clientX, e.clientY, m ? [['Cambiar la nota…', () => emite('notaMarca', m)], ['Quitar la marca', () => cambiar(() => { S.p.marcas = S.p.marcas.filter(x => x !== m); })]] : [['Poner marca aquí', () => cambiar(() => S.p.marcas.push({ t, nota: '' }))], null, ['El trozo a exportar empieza aquí', () => ponerRango('a', t), t > total() - 0.1, 'I'], ['El trozo a exportar acaba aquí', () => ponerRango('b', Math.min(t, total())), t < 0.1, 'O'], ['Quitar el trozo (exportar todo)', () => cambiar(() => { delete S.p.rango; }), !S.p.rango]]); }
}
