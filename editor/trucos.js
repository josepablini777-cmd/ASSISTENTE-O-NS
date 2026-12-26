// TRUCOS (26/12/2026): SEGUIR algo que se mueve, la CÁMARA (zooms, paseos y golpes de zoom con la música), curvas de velocidad, al revés,
// BAJAR la música cuando alguien habla y PONER LA LETRA de una canción. Las cuentas van separadas de la pantalla para poder probarlas (window.ED.T).
import { S, cambiar, medio, pista, principal, fin, activos, total, reloj, lim, valor, esMedio, tiempoFuente, ponerSubtitulos } from './nucleo.js';
import { pide, imagenLista, ir } from './motor.js';
import { pintar, caja } from './pintor.js';
import { Lector } from './exportar.js';
import { silencios, nivelesDe } from './auto.js';
import { golpes, gravesDe, enLinea } from './ritmo.js';

// ---------- seguir un trozo de imagen de un fotograma a otro ----------
const NP = 26;   // la muestra se compara a 26 x 26 puntos
function muestra(g, w, h, cx, cy, lado, out) {
  const d = lado / NP; let m = 0, k = 0;
  for (let j = 0; j < NP; j++) {
    const y = lim(cy + (j + .5 - NP / 2) * d - .5, 0, h - 1.001), y0 = y | 0, fy = y - y0, f0 = y0 * w, f1 = f0 + w;
    for (let i = 0; i < NP; i++) { const x = lim(cx + (i + .5 - NP / 2) * d - .5, 0, w - 1.001), x0 = x | 0, fx = x - x0; m += out[k++] = (g[f0 + x0] * (1 - fx) + g[f0 + x0 + 1] * fx) * (1 - fy) + (g[f1 + x0] * (1 - fx) + g[f1 + x0 + 1] * fx) * fy; }
  }
  m /= k; let s = 0; for (let i = 0; i < k; i++) { out[i] -= m; s += out[i] * out[i]; } s = Math.sqrt(s) || 1; for (let i = 0; i < k; i++) out[i] /= s; return s / NP;   // lo que devuelve = cuánto dibujo hay (liso = casi 0)
}
const parecido = (a, b) => { let s = 0; for (let i = 0; i < a.length; i++) s += a[i] * b[i]; return s; };
// fr = [Uint8Array en gris], x0/y0/lado = lo que se sigue en el fotograma i0. Devuelve [{ i, x, y, e }] (e = cuánto ha crecido) y si se ha perdido
export function seguirEn(fr, w, h, i0, x0, y0, lado, escala = true) {
  const T0 = new Float32Array(NP * NP), dib = muestra(fr[i0], w, h, x0, y0, lado, T0); if (dib < 4) return { liso: true, l: [] };
  const l = [{ i: i0, x: x0, y: y0, e: 1 }], b = new Float32Array(NP * NP), pierde = [];
  for (const dir of [1, -1]) {
    let T1 = T0.slice(), x = x0, y = y0, e = 1, vx = 0, vy = 0, mal = 0, uX = x0, uY = y0, uI = i0;
    for (let i = i0 + dir; i >= 0 && i < fr.length; i += dir) {
      const g = fr[i], L = lado * e, R = Math.max(10, L * .75) * (1 + mal * .35), px = x + vx, py = y + vy, nota = (T, a, c, s) => { muestra(g, w, h, a, c, L * s, b); return parecido(T, b); };
      let m = { v: -9 }; const prueba = (T, a, c, s) => { if (a < 0 || c < 0 || a > w || c > h) return; const v = nota(T, a, c, s) - .06 * (((a - px) ** 2 + (c - py) ** 2) / (R * R)); if (v > m.v) m = { v, x: a, y: c, s }; };
      const p1 = Math.max(1, L / 13); for (let q = -R; q <= R; q += p1) for (let r = -R; r <= R; r += p1) prueba(T1, px + r, py + q, 1);
      for (let p = p1 / 2; p > .12; p /= 2) { const c = m; for (const [q, r] of [[-1, 0], [1, 0], [0, -1], [0, 1], [-1, -1], [1, 1], [-1, 1], [1, -1]]) prueba(T1, c.x + r * p, c.y + q * p, c.s); }
      // la muestra del principio manda: así no se va escurriendo poco a poco
      if (m.v > .4) { let f = { v: -9 }; const c = m; for (const s of escala ? [.95, .975, 1, 1.025, 1.05] : [1]) for (let q = -2; q <= 2; q++) for (let r = -2; r <= 2; r++) { const k = L * .02, v = nota(T0, c.x + r * k, c.y + q * k, s); if (v > f.v) f = { v, x: c.x + r * k, y: c.y + q * k, s }; } if (f.v > .72) m = { ...f }; }
      if (m.v < .5) { if (++mal > 14) { pierde.push(uI); break; } vx *= .8; vy *= .8; x += vx; y += vy; continue; }
      const n = Math.abs(i - uI); vx = lim((m.x - uX) / n, -L, L) * .7 * dir * dir + vx * .3; vy = (m.y - uY) / n * .7 + vy * .3; x = uX = m.x; y = uY = m.y; e = lim(e * (1 + (m.s - 1) * .5), .3, 4); uI = i; mal = 0; l.push({ i, x, y, e });
      if (m.v > .7) { muestra(g, w, h, x, y, lado * e, b); let s = 0; for (let k = 0; k < b.length; k++) { T1[k] = T1[k] * .85 + b[k] * .15; s += T1[k] * T1[k]; } s = Math.sqrt(s); for (let k = 0; k < b.length; k++) T1[k] /= s; }
    }
    if (mal && uI !== (dir > 0 ? fr.length - 1 : 0) && !pierde.includes(uI)) pierde.push(uI);
  }
  return { l: l.sort((a, c) => a.i - c.i), pierde };
}
// media con los de alrededor (quita el temblor). r = cuántos por cada lado
export const alisar = (v, r) => v.map((_, i) => { let s = 0, k = 0; for (let j = -r; j <= r; j++) { const x = v[i + j]; if (x == null) continue; const p = 1 - Math.abs(j) / (r + 1); s += x * p; k += p; } return s / k; });
// los puntos justos para dibujar la misma línea: que no queden 300 fotogramas clave
export function pocos(t, v, tol) {
  if (t.length < 3) return t.map((x, i) => i); const vale = new Set([0, t.length - 1]), pila = [[0, t.length - 1]];
  while (pila.length) { const [a, b] = pila.pop(); let m = 0, k = -1; for (let i = a + 1; i < b; i++) { const d = Math.abs(v[i] - (v[a] + (v[b] - v[a]) * (t[i] - t[a]) / (t[b] - t[a]))); if (d > m) { m = d; k = i; } } if (m > tol) { vale.add(k); pila.push([a, k], [k, b]); } }
  return [...vale].sort((a, b) => a - b);
}
const clavesDe = (t, v, tol) => pocos(t, v, tol).map(i => ({ t: t[i], v: v[i], e: 'lineal' }));

// los fotogramas del proyecto SOLO con sus vídeos y fotos (sin textos ni lo que tapa), en gris y en pequeño
async function verGris(p, ts, w, avisa) {
  const k = w / p.w, W = Math.round(p.w * k), H = Math.round(p.h * k), cv = new OffscreenCanvas(W, H), c = cv.getContext('2d', { alpha: false, willReadFrequently: true }), usos = new Map(), fr = [], fotos = new Map();
  for (const t of ts) for (const a of activos(t, p)) if (a.it.tipo === 'video' && !a.pi.oculta) { if (!usos.has(a.it.id)) usos.set(a.it.id, { it: a.it, t: [] }); usos.get(a.it.id).t.push(tiempoFuente(a.it, t)); }
  const lect = new Map([...usos].map(([id, u]) => [id, new Lector(u.it, u.t, Math.max(W, H))])); for (const it of p.items) if (it.tipo === 'imagen' && !fotos.has(it.medio)) fotos.set(it.medio, await imagenLista(medio(it.medio)));
  try {
    for (const [i, t] of ts.entries()) {
      const cua = new Map(); await Promise.all(activos(t, p).filter(a => a.it.tipo === 'video' && !a.pi.oculta).map(async a => { const im = await lect.get(a.it.id).sig(); if (im) cua.set(a.it.id, { img: im, w: im.width, h: im.height }); }));
      pintar(c, p, t, it => it.tipo === 'video' ? cua.get(it.id) || null : (b => b && { img: b, w: b.width, h: b.height })(fotos.get(it.medio)), k);
      const d = c.getImageData(0, 0, W, H).data, g = new Uint8Array(W * H); for (let j = 0, q = 0; j < g.length; j++, q += 4) g[j] = (d[q] * 77 + d[q + 1] * 150 + d[q + 2] * 29) >> 8; fr.push(g); if (i % 8 === 0) avisa?.(i / ts.length);
    }
  } finally { for (const l of lect.values()) await l.cerrar(); }
  return { fr, W, H, k };
}
const soloFotos = (it, camara) => { const p = structuredClone(S.p); p.items = p.items.filter(x => (x.tipo === 'video' || x.tipo === 'imagen') && (camara ? x.id === it.id : x.id !== it.id)); if (camara) { const m = medio(it.medio), x = p.items[0]; p.w = 1920; p.h = Math.round(1920 * m.h / m.w); p.fondo = { tipo: 'color', color: '#000' }; Object.assign(x, { x: 0, y: 0, esc: 1, rot: 0, opac: 1, ajuste: 'dentro', claves: {}, aEntra: 'no', aSale: 'no', aBucle: 'no', recorte: { i: 0, a: 0, d: 0, b: 0 }, mascara: { tipo: 'no' }, voltH: false, voltV: false }); delete x.entra; } return p; };   // para la cámara: el vídeo entero, también lo que ahora queda fuera

// it = lo que se mueve; o = { x, y, lado } en puntos del proyecto y a la hora t; camara = it es el vídeo y lo que se quiere es dejar eso en el centro
export async function seguir(it, o, t, { escala = false, camara = false } = {}, avisa) {
  const fps = Math.min(30, S.p.fps), tope = 60, a = Math.max(it.pos, t - tope / 2), b = Math.min(fin(it), a + tope), ts = []; for (let x = a; x < b - 1e-3; x += 1 / fps) ts.push(x + 1e-4);
  const p = soloFotos(it, camara), w = Math.round(lim(NP * 1.5 / o.lado * p.w, 200, Math.min(720, p.w)) / 2) * 2, { fr, W, H, k } = await verGris(p, ts, w, x => avisa?.(x * .85));
  const i0 = lim(Math.round((t - a) * fps), 0, ts.length - 1), r = seguirEn(fr, W, H, i0, o.x * k, o.y * k, o.lado * k, escala); if (r.liso) throw new Error('Ahí no hay nada que seguir: es una zona lisa. Pon el cuadro sobre algo con dibujo (una cara, un logo, una esquina).');
  if (r.l.length < 4) throw new Error('Lo pierdo enseguida: se mueve demasiado rápido o cambia mucho. Prueba con otro momento o un cuadro más grande.');
  const tl = r.l.map(q => ts[q.i] - 1e-4 - it.pos), X = alisar(r.l.map(q => q.x / k), 1), Y = alisar(r.l.map(q => q.y / k), 1), E = alisar(r.l.map(q => q.e), 6), en = Math.max(0, r.l.findIndex(q => q.i === i0)), tol = Math.min(S.p.w, S.p.h) / 700;
  avisa?.(1); const perd = r.pierde.map(i => ts[i]).filter(x => x > a + .3 && x < b - .3);
  cambiar(() => {
    if (camara) {
      if (it.ajuste === 'dentro') it.ajuste = 'llenar'; const c = caja({ ...it, claves: {} }, S.p, it.pos, medio(it.medio)), mx = Math.max(0, (c.w - S.p.w) / 2), my = Math.max(0, (c.h - S.p.h) / 2), su = Math.round(fps * .6);
      // la cámara va suave, y nunca enseña los bordes
      const vx = alisar(X.map(x => lim((it.voltH ? 1 : -1) * (x / p.w - .5) * c.w, -mx, mx)), su), vy = alisar(Y.map(y => lim((it.voltV ? 1 : -1) * (y / p.h - .5) * c.h, -my, my)), su); it.claves.x = clavesDe(tl, vx, tol * 2); it.claves.y = clavesDe(tl, vy, tol * 2);
    } else {
      const tc = t - it.pos, dx = valor(it, 'x', tc) + S.p.w / 2 - X[en], dy = valor(it, 'y', tc) + S.p.h / 2 - Y[en], e0 = valor(it, 'esc', tc);
      it.claves.x = clavesDe(tl, X.map((x, i) => x - S.p.w / 2 + dx * (escala ? E[i] : 1)), tol); it.claves.y = clavesDe(tl, Y.map((y, i) => y - S.p.h / 2 + dy * (escala ? E[i] : 1)), tol); if (escala) it.claves.esc = clavesDe(tl, E.map(e => e0 * e), .015);
    }
  });
  return { n: r.l.length, de: ts.length, perd };
}

// ---------- la cámara ----------
export const MOVES = [['acercar', '＋ ACERCAR', 'Zoom lento hacia dentro'], ['alejar', '－ ALEJAR', 'Empieza cerca y se abre'], ['der', '→ PASEO', 'Va de izquierda a derecha'], ['izq', '← PASEO', 'Va de derecha a izquierda'], ['sube', '↑ SUBE', ''], ['baja', '↓ BAJA', ''], ['golpe', '⚡ DE GOLPE', 'Un acercón rápido en el cabezal, como en los memes']];
const quitaCam = it => { for (const k of ['esc', 'x', 'y']) { const l = it.claves[k]; if (l?.length) { it[k] = it.camara?.[k] ?? l[0].v; delete it.claves[k]; } } };
export function mover(it, que, t = S.t) {
  quitaCam(it); const b = it.camara = { esc: it.esc, x: it.x, y: it.y }, e = b.esc, D = it.dur, W = S.p.w, H = S.p.h, c = (k, ...l) => { it.claves[k] = l.map(([t, v, e]) => ({ t, v, e: e || 'suave' })); };
  if (que === 'no') { delete it.camara; return; }
  if (que === 'acercar') c('esc', [0, e, 'lineal'], [D, e * 1.25]); if (que === 'alejar') c('esc', [0, e * 1.25, 'lineal'], [D, e]);
  if ('der izq sube baja'.split(' ').includes(que)) { const m = .085, s = que === 'der' || que === 'baja' ? 1 : -1, v = que === 'der' || que === 'izq'; c('esc', [0, e * 1.2]); c(v ? 'x' : 'y', [0, (v ? b.x : b.y) + s * m * (v ? W : H), 'lineal'], [D, (v ? b.x : b.y) - s * m * (v ? W : H)]); }
  if (que === 'golpe') { const q = lim(t - it.pos, 0, Math.max(0, D - .3)); c('esc', [0, e], ...(q > .02 ? [[q, e, 'sale']] : []), [q + .14, e * 1.55], [Math.min(D, q + 1.3), e * 1.55, 'sale'], [Math.min(D, q + 1.55), e]); it.claves.esc = it.claves.esc.filter((x, i, l) => !i || x.t > l[i - 1].t + 1e-3); }
}
// un empujón de zoom en cada golpe de la canción
export function zoomGolpes(it, gs, fuerza = .1) {
  quitaCam(it); const e = it.esc, l = [{ t: 0, v: e, e: 'fija' }], g = gs.map(x => x - it.pos).filter(x => x >= 0 && x < it.dur - .05); it.camara = { esc: e, x: it.x, y: it.y };
  g.forEach((t, i) => { const d = Math.min(.38, ((g[i + 1] ?? it.dur) - t) * .85); if (t > .03) l.push({ t: Math.max(l.at(-1).t + .005, t - .04), v: e, e: 'lineal' }); l.push({ t: Math.max(.001, t), v: e * (1 + fuerza), e: 'sale' }, { t: t + d, v: e, e: 'fija' }); });
  if (g.length) it.claves.esc = l; return g.length;
}

// ---------- la velocidad ----------
const cos = x => (1 - Math.cos(Math.PI * lim(x, 0, 1))) / 2;
export const CURVAS_VEL = [['bala', '🎯 BALA', 'Rápido, cámara lenta en el medio y otra vez rápido', u => u < .5 ? 3 - 2.65 * cos((u - .2) / .2) : .35 + 2.65 * cos((u - .6) / .2)], ['heroe', '🦸 HÉROE', 'Normal, y se frena en el momento bueno', u => u < .5 ? 1 - .6 * cos((u - .25) / .15) : .4 + .6 * cos((u - .65) / .2)],
  ['montana', '⛰ MONTAÑA', 'Se acelera en el medio', u => 1 + 3 * Math.sin(Math.PI * u) ** 2], ['arranca', '🚀 ARRANCA', 'Empieza lento y acaba rápido', u => .4 + 2.6 * cos(u)], ['frena', '🛑 FRENA', 'Empieza rápido y acaba lento', u => 3 - 2.6 * cos(u)]];
export function tramos(it, id, N = 24) { const f = CURVAS_VEL.find(c => c[0] === id)[3], L = it.dur * it.vel; return Array.from({ length: N }, (_, i) => [it.ini + L * i / N, it.ini + L * (i + 1) / N, +(f((i + .5) / N) * it.vel).toFixed(4)]); }

// ---------- la música baja cuando hablan ----------
export function ratosHablando(l, juntar = .7) { const r = []; for (const [a, b] of [...l].sort((x, y) => x[0] - y[0])) { const u = r.at(-1); if (u && a - u[1] < juntar) u[1] = Math.max(u[1], b); else r.push([a, b]); } return r; }
export function agachar(it, ratos, cuanto) {
  const v = it.volAntes ?? it.vol, k = [], D = it.dur, p = (t, x) => { t = lim(t, 0, D); if (k.length && t <= k.at(-1).t + 1e-3) { if (k.at(-1).v !== x) k.push({ t: Math.min(D, k.at(-1).t + .01), v: x, e: 'suave' }); return; } k.push({ t, v: x, e: 'suave' }); }; let n = 0; it.volAntes = v; it.vol = v;
  for (const [a, b] of ratos) { const x = a - it.pos, y = b - it.pos; if (y <= 0 || x >= D) continue; n++; if (x > .05) { p(x - .25, v); p(x, v * cuanto); } else p(0, v * cuanto); p(y, v * cuanto); if (y + .6 < D) p(y + .6, v); }
  if (n) it.claves.vol = k; else delete it.claves.vol; return n;
}

// ---------- la pantalla ----------
export function montarTrucos({ h, boton, aviso, cajon, cerrarCajon, propiedades, trabajo, entranMedios, casilla }) {
  const conSonido = x => esMedio(x) && medio(x.medio)?.audio && !medio(x.medio).falta, bien = f => async (...a) => { try { await f(...a); } catch (e) { cerrarCajon(); aviso(e.message === 'cancelado' ? 'Cancelado.' : e.message, e.message !== 'cancelado'); } };
  const nCancion = () => S.p.items.filter(x => x.tipo === 'audio' && conSonido(x)).sort((a, b) => b.dur - a.dur)[0];

  // ===== seguir =====
  const verSeguir = bien(async (it, camara = false) => {
    if (!it) return aviso('Elige primero lo que quieres que se mueva.', true); if (pista(it.pista).bloqueada) return aviso('Esa pista tiene el candado puesto.', true); if (S.toca) ir(S.t, false);
    if (S.t < it.pos || S.t > fin(it) - .05) { ir(it.pos + Math.min(.05, it.dur / 2), false); await new Promise(r => setTimeout(r, 250)); }
    const t = S.t, p = soloFotos(it, camara); if (!activos(t, p).some(a => a.it.tipo === 'video' && !a.pi.oculta)) return aviso(camara ? 'Eso no es un vídeo.' : 'Debajo no hay ningún vídeo que seguir.', true);
    cajon(camara ? 'Que la cámara siga a alguien' : 'Que siga algo solo', [h('p.nota', {}, 'Mirando el vídeo…')]);
    const W = 640, k = Math.min(W / p.w, 380 / p.h), cv = h('canvas.sigue', { width: Math.round(p.w * k), height: Math.round(p.h * k), style: { cursor: 'crosshair', display: 'block', margin: '0 auto', maxWidth: '100%' } }), c = cv.getContext('2d');
    // el fotograma de ahora, a tamaño de la ventanita
    const lect = new Map(), cua = new Map(); for (const a of activos(t, p)) if (a.it.tipo === 'video') { const l = new Lector(a.it, [tiempoFuente(a.it, t)], 700); lect.set(a.it.id, l); const im = await l.sig(); if (im) cua.set(a.it.id, { img: im, w: im.width, h: im.height }); }
    const fotos = new Map(); for (const x of p.items) if (x.tipo === 'imagen') fotos.set(x.medio, await imagenLista(medio(x.medio)));
    const base = new OffscreenCanvas(cv.width, cv.height); pintar(base.getContext('2d'), p, t, x => x.tipo === 'video' ? cua.get(x.id) || null : (b => b && { img: b, w: b.width, h: b.height })(fotos.get(x.medio)), k); for (const l of lect.values()) await l.cerrar();
    const ca = camara ? { x: p.w / 2, y: p.h / 2, w: 0, h: 0 } : caja(it, S.p, t, medio(it.medio)), tapa = it.tipo === 'forma', o = { x: lim(ca.x, 0, p.w), y: lim(ca.y, 0, p.h), lado: lim(tapa ? Math.min(ca.w, ca.h) * .85 : Math.min(p.w, p.h) * .16, 40, p.h * .6) }, op = { escala: tapa };
    const re = () => { const ac = getComputedStyle(document.body).getPropertyValue('--acento'), l = o.lado * k, x = o.x * k, y = o.y * k; c.drawImage(base, 0, 0); c.fillStyle = 'rgba(0,0,0,.45)'; c.beginPath(); c.rect(0, 0, cv.width, cv.height); c.rect(x + l / 2, y - l / 2, -l, l); c.fill('evenodd'); c.strokeStyle = ac; c.lineWidth = 3; c.strokeRect(x - l / 2, y - l / 2, l, l); c.beginPath(); c.moveTo(x - 7, y); c.lineTo(x + 7, y); c.moveTo(x, y - 7); c.lineTo(x, y + 7); c.lineWidth = 1.5; c.stroke(); };
    const pon = e => { const r = cv.getBoundingClientRect(); o.x = lim((e.clientX - r.left) / r.width, 0, 1) * p.w; o.y = lim((e.clientY - r.top) / r.height, 0, 1) * p.h; re(); }; cv.onpointerdown = e => { cv.setPointerCapture(e.pointerId); pon(e); cv.onpointermove = pon; }; cv.onpointerup = () => { cv.onpointermove = null; };
    const ta = h('input', { type: 'range', min: 30, max: Math.round(Math.min(p.w, p.h) * .7), step: 2, value: o.lado, oninput: () => { o.lado = +ta.value; re(); } }); cv.onwheel = e => { e.preventDefault(); o.lado = lim(o.lado * (e.deltaY < 0 ? 1.08 : .93), 30, p.h * .7); ta.value = o.lado; re(); };
    const ya = !camara && (it.claves.x || it.claves.y), quita = boton('QUE DEJE DE SEGUIR', () => { const tl = S.t - it.pos; cambiar(() => { for (const q of ['x', 'y', ...(tapa ? ['esc'] : [])]) if (it.claves[q]) { it[q] = valor(it, q, tl); delete it.claves[q]; } }); cerrarCajon(); propiedades(); aviso('Ya está quieto.'); });
    const ok = boton(camara ? '🎥 SEGUIR' : '🎯 SEGUIR', bien(async () => {
      const b = h('div'); cajon('Siguiendo…', [h('div.barra', {}, b), h('p.nota', {}, 'Mira el vídeo fotograma a fotograma. Tarda unos segundos.')]); const r = await seguir(it, o, t, { escala: op.escala && !camara, camara }, x => { b.style.width = (x * 100).toFixed(0) + '%'; }); cerrarCajon(); propiedades(); ir(t, false);
      aviso(r.perd.length ? `Lo sigue, pero lo pierde en ${r.perd.map(x => reloj(x, 1)).join(' y en ')} (se tapa, sale o cambia la escena). Ponte ahí, corta con S y sigue desde ese trozo.` : 'Hecho: lo sigue de principio a fin. Dale a reproducir para verlo.');
    }), 'fuerte');
    re(); cajon(camara ? 'Que la cámara siga a alguien' : 'Que siga algo solo', [h('p.nota', {}, camara ? 'Haz clic en la persona o cosa que tiene que quedar siempre en el centro. Muy útil para pasar un vídeo tumbado a TikTok.' : 'Haz clic en lo que tiene que seguir y ajusta el cuadro a su tamaño (también con la rueda). Mejor justo que grande.'), cv, h('div.fila', {}, h('label', {}, 'Cuadro'), ta), camara ? null : casilla('Que crezca o encoja si se acerca o se aleja', () => op.escala, v => { op.escala = v; })].filter(Boolean), [ya ? quita : boton('CANCELAR', cerrarCajon), ok]);
  });

  // ===== cámara =====
  const seccionCamara = (l, it) => [h('div.cuad3', {}, ...MOVES.map(([k, n, x]) => h('button', { title: x, onclick: () => { cambiar(() => l.forEach(q => mover(q, k))); propiedades(); ir(k === 'golpe' ? Math.max(it.pos, S.t - .4) : it.pos + .01, true); } }, n))), h('div.fila', {}, boton('♪ ZOOM CON LA MÚSICA', () => verZoom(l)), l.some(x => x.camara) ? boton('QUITAR', () => { cambiar(() => l.forEach(x => mover(x, 'no'))); propiedades(); }) : null), l.length === 1 && it.tipo === 'video' ? boton('🎥 QUE LA CÁMARA SIGA A ALGUIEN', () => verSeguir(it, true), 'ancho') : null];
  let zCada = 1, zF = .1;
  const verZoom = bien(async l => {
    const s = nCancion(); if (!s) return aviso('Primero pon una canción en la línea.', true); cajon('Zoom con la música', [h('p.nota', {}, 'Escuchando la canción…')]); const r = golpes(await gravesDe(medio(s.medio))); if (!r.t.length || !r.claro) { cerrarCajon(); return aviso('No encuentro un ritmo claro en esa canción.', true); }
    const cu = () => { const g = (t, vs, v, f) => h('div.fila', {}, h('label', {}, t), h('div.grupo', { style: { flex: 1 } }, ...vs.map(([a, n]) => h('button' + (a === v ? '.si' : ''), { onclick: () => { f(a); cu(); } }, n)))); cajon('Zoom con la música', [h('p', {}, `«${medio(s.medio).nombre}» va a ${Math.round(r.bpm)} golpes por minuto.`), g('Cuándo', [[1, 'CADA GOLPE'], [2, 'CADA 2'], [4, 'CADA 4']], zCada, v => { zCada = v; }), g('Fuerza', [[.05, 'POCA'], [.1, 'NORMAL'], [.2, 'MUCHA']], zF, v => { zF = v; })], [boton('CANCELAR', cerrarCajon), boton('PONER', () => { let n = 0; cambiar(() => { for (const x of l) n += zoomGolpes(x, enLinea(s, r, zCada), zF); }); cerrarCajon(); propiedades(); aviso(n ? `${n} golpes de zoom puestos.` : 'La canción no suena mientras se ve ese clip.', !n); }, 'fuerte')]); }; cu();
  });

  // ===== velocidad =====
  const cambiaMedio = async (it, que, titulo, datos, clave) => {
    if (pista(it.pista).bloqueada) throw new Error('Esa pista tiene el candado puesto.'); const L = it.dur * it.vel; if (L > 180) throw new Error('Es un trozo muy largo (más de 3 minutos). Córtalo antes con la S.');
    const r = await trabajo(titulo, pide(que, { medio: it.medio, a: it.ini, b: it.ini + L, ...datos })), [m] = entranMedios([r]); if (!m) return; const D0 = it.dur;
    cambiar(() => { it.medio = m.id; it.ini = 0; it.vel = 1; it.dur = m.dur; for (const l of Object.values(it.claves)) { for (const c of l) c.t = lim(clave(c.t / D0), 0, 1) * it.dur; l.sort((a, b) => a.t - b.t); } it.fEntra = Math.min(it.fEntra, it.dur / 2); it.fSale = Math.min(it.fSale, it.dur / 2); }); propiedades(); return m;
  };
  const curva = bien(async (it, id) => {
    const tr = tramos(it, id), L = it.dur * it.vel, ts = tr.map(([a, b, v]) => (b - a) / v), T = ts.reduce((a, b) => a + b); let q = 0; const ac = ts.map(x => (q += x) / T);
    if (await cambiaMedio(it, 'velocidad', 'CAMBIANDO LA VELOCIDAD', { tramos: tr }, u => { const i = Math.min(tr.length - 1, Math.floor(u * tr.length)), a = i ? ac[i - 1] : 0; return a + (ac[i] - a) * (u * tr.length - i); })) aviso(`Hecho: de ${reloj(L, 1)} a ${reloj(it.dur, 1)}. Con Ctrl+Z vuelve.`);
  });
  const alReves = bien(async it => { if (await cambiaMedio(it, 'alreves', 'DÁNDOLE LA VUELTA', {}, u => 1 - u)) aviso('Hecho: ahora va marcha atrás. Con Ctrl+Z vuelve.'); });
  const seccionVel = it => [h('p.nota', {}, 'Curvas: el clip va cambiando de velocidad solo.'), h('div.cuad3', {}, ...(it.tipo === 'video' ? CURVAS_VEL : []).map(([k, n, x]) => h('button', { title: x, onclick: () => curva(it, k) }, n)), h('button', { title: 'Marcha atrás, imagen y sonido', onclick: () => alReves(it) }, '⏪ AL REVÉS'))];

  // ===== bajar la música =====
  let cuanto = .28;
  const verBajar = bien(async it => {
    it ??= nCancion(); if (!it || !conSonido(it)) return aviso('Elige primero la música en la línea.', true); const otros = S.p.items.filter(x => x !== it && x.id !== it.id && conSonido(x) && !pista(x.pista).muda && (x.vol > 0 || x.claves.vol) && x.pos < fin(it) && fin(x) > it.pos && x.dur > .4);
    if (!otros.length) return aviso('No hay ningún vídeo ni voz sonando a la vez que esa música.', true); cajon('Bajar la música cuando hablan', [h('p.nota', {}, 'Escuchando las voces…')]); let l = [];
    for (const x of otros) { const niv = await nivelesDe(medio(x.medio)), i0 = Math.floor(x.ini * 50), tr = niv.subarray(i0, Math.ceil((x.ini + x.dur * x.vel) * 50)), alto = tr.length ? Uint8Array.from(tr).sort()[Math.floor(tr.length * .9)] : 0; if (alto < 45) continue; let t = x.pos; for (const [a, b] of silencios(x, niv, { fuerza: 45, min: .4, margen: .04 })) { if (a > t + .05) l.push([t, a]); t = b; } if (fin(x) > t + .05) l.push([t, fin(x)]); }
    const r = ratosHablando(l); if (!r.length) { cerrarCajon(); return aviso('No oigo a nadie hablar mientras suena esa música.', true); }
    const cu = () => cajon('Bajar la música cuando hablan', [h('p', {}, `He encontrado ${r.length} rato${r.length === 1 ? '' : 's'} con voz. La música bajará sola en ellos y volverá a subir después.`), h('div.grupo', {}, ...[[.5, 'UN POCO'], [.28, 'NORMAL'], [.12, 'MUCHO'], [0, 'CALLARLA']].map(([v, n]) => h('button' + (v === cuanto ? '.si' : ''), { onclick: () => { cuanto = v; cu(); } }, n)))], [it.volAntes != null ? boton('QUITAR', () => { cambiar(() => { delete it.claves.vol; it.vol = it.volAntes; delete it.volAntes; }); cerrarCajon(); propiedades(); aviso('La música vuelve a sonar igual todo el rato.'); }) : boton('CANCELAR', cerrarCajon), boton('BAJARLA', () => { let n = 0; cambiar(() => { n = agachar(it, r, cuanto); }); cerrarCajon(); propiedades(); aviso(`La música baja ${n} ${n === 1 ? 'vez' : 'veces'}. Dale a reproducir para oírlo.`); }, 'fuerte')]); cu();
  });

  // ===== la letra de una canción =====
  const LETRAS = () => { const m = Math.min(S.p.w, S.p.h), y = Math.round(S.p.h * (S.p.h > S.p.w ? .1 : .26)), b = { tam: Math.round(m * .075), y, ancho: .86, aDur: .25 }; return [['karaoke', 'KARAOKE', 'Se va pintando según se canta', { ...b, fuente: 'Arial Black', negrita: false, bordeAncho: Math.round(m * .008), kar: 'color', karColor: '#ffd21e', aEntra: 'subir' }], ['palabra', 'PALABRA', 'La palabra que se canta crece', { ...b, fuente: 'Arial Black', negrita: false, bordeAncho: Math.round(m * .008), kar: 'palabra', karColor: '#50ff7a', aEntra: 'aparecer' }],
    ['caja', 'CAJITA', 'Una caja de color va de palabra en palabra', { ...b, fuente: 'Arial Black', negrita: false, bordeAncho: 0, sombra: 18, kar: 'caja', karColor: '#e5203a', aEntra: 'aparecer' }], ['una', 'UNA A UNA', 'Las palabras van saliendo al cantarlas', { ...b, fuente: 'Impact', negrita: false, tam: Math.round(m * .11), bordeAncho: 0, sombra: 30, kar: 'aparece', karColor: '#ffffff' }], ['fina', 'FINA', 'Letra pequeña y elegante', { ...b, fuente: 'Georgia', cursiva: true, negrita: false, tam: Math.round(m * .055), bordeAncho: 0, sombra: 25, kar: 'color', karColor: '#ffffff', color: '#b9b9b9', aEntra: 'borroso', aDur: .4 }]]; };
  let est = 'karaoke';
  // o = lo que da C#: { lineas: [[empieza, acaba, texto, [cuándo empieza cada palabra]]] }, en segundos de la canción
  function ponerLetra(it, lineas, cual = est) {
    const e = LETRAS().find(x => x[0] === cual)[3], z = x => it.pos + (x - it.ini) / it.vel, l = lineas.map(([a, b, t, p]) => ({ a: Math.max(it.pos, z(a)), b: Math.min(fin(it), z(b)), t, p: p.map(z) })).filter(x => x.b - x.a > .15 && z(0) < 1e9 && x.t);
    cambiar(() => { S.p.items = S.p.items.filter(x => x.auto !== 'letra'); }, 'letra'); if (l.length) ponerSubtitulos(l, { ...e, auto: 'letra', cancion: it.id }, 'letra'); return l.length;
  }
  const verLetra = bien(async it => {
    it ??= nCancion(); if (!it || !conSonido(it)) return aviso('Elige primero la canción en la línea.', true); const m = medio(it.medio); let q = await pide('cancionDe', { medio: it.medio }), op = null, n = 0; const hay = S.p.items.some(x => x.auto === 'letra');
    const ti = h('input', { value: q.titulo, style: { flex: 1 } }), ar = h('input', { value: q.artista, style: { flex: 1 } }); for (const x of [ti, ar]) x.onkeydown = e => { if (e.key === 'Enter') busca(); };
    const busca = bien(async () => { if (!ti.value.trim()) return aviso('Escribe el nombre de la canción.', true); pinta('Buscando la letra…'); op = await pide('letras', { titulo: ti.value, artista: ar.value, dura: m.dur }); n = 0; pinta(op.length ? '' : 'No he encontrado la letra con sus tiempos. Prueba a escribir solo el nombre de la canción, sin nada más.'); });
    const mueve = d => { cambiar(() => { for (const x of S.p.items) if (x.auto === 'letra') x.pos = Math.max(0, x.pos + d); }, 'mueveletra'); };
    const pinta = txt => cajon('Poner la letra', [h('p.nota', {}, 'Busca la letra en lrclib.net (solo se manda el título, el artista y lo que dura) y la pone con sus tiempos, lista para cambiarla.'), h('div.fila', {}, h('label', {}, 'Canción'), ti), h('div.fila', {}, h('label', {}, 'Artista'), ar, boton('BUSCAR', busca)), txt ? h('p.nota', {}, txt) : null,
      op?.length ? h('div.letras', {}, ...op.map((o, i) => h('button.letra' + (i === n ? '.si' : ''), { onclick: () => { n = i; pinta(''); } }, h('b', {}, `${o.titulo} — ${o.artista}`), h('small', {}, `${reloj(o.dura, 0)}${Math.abs(o.dura - m.dur) > 4 ? ' ⚠ dura distinto' : ''} · ${o.palabras ? 'palabra a palabra' : 'frase a frase'} · «${o.muestra}»`)))) : null,
      h('h2', {}, 'Cómo sale'), h('div.grupo', {}, ...LETRAS().map(([k, t, x]) => h('button' + (k === est ? '.si' : ''), { title: x, onclick: () => { est = k; pinta(txt); } }, t))), hay ? h('div.fila', {}, h('label', {}, 'Mover la que hay'), boton('−0,2 s', () => mueve(-.2)), boton('+0,2 s', () => mueve(.2)), boton('QUITARLA', () => { cambiar(() => { S.p.items = S.p.items.filter(x => x.auto !== 'letra'); }); cerrarCajon(); })) : null].filter(Boolean),
      [boton('CERRAR', cerrarCajon), ...(op?.length ? [boton('PONER LA LETRA', () => { const c = ponerLetra(it, op[n].lineas); cerrarCajon(); propiedades(); aviso(c ? `${c} frases puestas. Si va tarde o antes, vuelve aquí y muévela.` : 'Esa letra no cae dentro de este trozo de la canción.', !c); }, 'fuerte')] : [])]);
    pinta(''); if (ti.value) await busca();
  });
  return { verSeguir, seccionCamara, seccionVel, curva, alReves, verBajar, verLetra, ponerLetra, verZoom, nCancion };
}
