// PANELES GRANDES: transiciones (las básicas + la colección), efectos animados y efectos de sonido.
// Las miniaturas quietas salen de dos hojas ya hechas (lib/transiciones.jpg y lib/efectos.jpg); solo se anima la que tiene el ratón encima.
import * as N from './nucleo.js';
import { S, crear, cambiar, elegir, elegidos, emite } from './nucleo.js';
import { TRANSICIONES, pintar } from './pintor.js';
import { GLT, porId, CATS, EFECTOS, GRUPOS, efectoDe, mezclar, efecto } from './grafica.js';
import { SONIDOS, crearSonido, wav } from './sonidos.js';
import { CLAVE, pide, ir } from './motor.js';

const COL = 20, AN = 128, AL = 72;
export const nombreTrans = t => TRANSICIONES.find(x => x[0] === t)?.[1] ?? porId.get(t)?.n ?? t ?? 'Ninguna';
const LISTA = [...TRANSICIONES.slice(1).map(([id, n]) => ({ id, n, c: ['basicas'] })), ...GLT.map((x, i) => ({ id: 'gl:' + x.id, n: x.n, c: x.c, i }))];
const limpio = s => s.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
const destella = x => x.c.includes('rayos');
const sinRayos = () => !!S.info?.epilepsia;   // modo epilepsia de c00lgui: lo que destella no se enseña
export const transVisibles = (cat, busca = '') => { const b = limpio(busca.trim()), f = S.prefs.fav; return LISTA.filter(x => !(sinRayos() && destella(x)) && (b ? limpio(x.n + ' ' + x.id).includes(b) : cat === 'todas' ? true : cat === 'favoritas' ? f.includes(x.id) : x.c.includes(cat))); };

// ---------- dos paisajes de ejemplo: día y noche ----------
const lienzoEj = f => { let c = null; return () => { if (!c) { c = new OffscreenCanvas(320, 180); f(c.getContext('2d')); } return c; }; };
export const dia = lienzoEj(x => {
  const g = x.createLinearGradient(0, 0, 0, 120); g.addColorStop(0, '#2f8ff0'); g.addColorStop(1, '#ffd9a8'); x.fillStyle = g; x.fillRect(0, 0, 320, 180); x.fillStyle = '#fff6b0'; x.beginPath(); x.arc(236, 56, 24, 0, 7); x.fill();
  x.fillStyle = '#fffc'; for (const [a, b, r] of [[60, 40, 14], [80, 34, 18], [102, 42, 13], [170, 30, 10], [184, 27, 13]]) { x.beginPath(); x.arc(a, b, r, 0, 7); x.fill(); }
  x.fillStyle = '#5a9a6a'; x.beginPath(); x.moveTo(0, 120); x.lineTo(70, 74); x.lineTo(130, 112); x.lineTo(200, 66); x.lineTo(320, 124); x.lineTo(320, 180); x.lineTo(0, 180); x.fill(); x.fillStyle = '#2c7a3c'; x.beginPath(); x.ellipse(160, 190, 240, 72, 0, 0, 7); x.fill();
  x.fillStyle = '#e03838'; x.fillRect(84, 98, 50, 42); x.fillStyle = '#7a2020'; x.beginPath(); x.moveTo(74, 100); x.lineTo(109, 68); x.lineTo(144, 100); x.fill(); x.fillStyle = '#ffe9a0'; x.fillRect(96, 108, 12, 12); x.fillStyle = '#5a1a10'; x.fillRect(114, 116, 12, 24);
});
export const noche = lienzoEj(x => {
  const g = x.createLinearGradient(0, 0, 0, 180); g.addColorStop(0, '#12063a'); g.addColorStop(.6, '#8a1f8f'); g.addColorStop(1, '#ff7a3c'); x.fillStyle = g; x.fillRect(0, 0, 320, 180); x.fillStyle = '#fff'; for (let i = 0; i < 40; i++) x.fillRect(i * 83 % 320, i * 37 % 80, 1.5, 1.5);
  x.fillStyle = '#ffe0f0'; x.beginPath(); x.arc(80, 48, 20, 0, 7); x.fill(); for (let i = 0; i < 12; i++) { const h = 50 + i * 47 % 70, a = i * 27; x.fillStyle = i % 2 ? '#1a1040' : '#26155a'; x.fillRect(a, 180 - h, 25, h); x.fillStyle = i % 3 ? '#ffd84a' : '#5cf0ff'; for (let y = 186 - h; y < 172; y += 10) for (let q = 4; q < 20; q += 8) if ((i * 7 + y + q) % 5 > 1) x.fillRect(a + q, y, 4, 5); }
});
const mini = (w, h, foto) => ({ w: 1920, h: 1080, fondo: { tipo: 'color', color: '#000' }, pistas: [{ id: 'm', tipo: 'visual' }], items: foto });
function pintaBasica(c, t, x) { const a = crear('imagen', { pista: 'm', medio: 'dia', ajuste: 'llenar', dur: 2 }), b = crear('imagen', { pista: 'm', medio: 'noche', ajuste: 'llenar', dur: 2, pos: 2, entra: { tipo: t, dur: 1 } }); pintar(c.getContext('2d'), mini(0, 0, [a, b]), 1.5 + x * .999, it => ({ img: it.medio === 'dia' ? dia() : noche(), w: 320, h: 180 }), c.width / 1920); }
export function pintaTrans(c, id, x) { if (!id.startsWith('gl:')) return pintaBasica(c, id, x); const r = mezclar(id, dia(), noche(), x, c.width, c.height); if (r) { const k = c.getContext('2d'); k.globalCompositeOperation = 'copy'; k.drawImage(r, 0, 0); } return !!r; }
export function pintaEfecto(c, id, t, f = .7) { const r = efecto(id, dia(), t, f, c.width, c.height); if (r) { const k = c.getContext('2d'); k.globalCompositeOperation = 'copy'; k.drawImage(r, 0, 0); } return !!r; }
// el momento que mejor la enseña: si justo ahí está todo negro o liso, otro
function momento(c, g) {
  const q = new OffscreenCanvas(16, 9), x = q.getContext('2d', { willReadFrequently: true });
  for (const p of [g.p ?? .5, .35, .65, .25, .78, g.p ?? .5]) { pintaTrans(c, 'gl:' + g.id, p); x.drawImage(c, 0, 0, 16, 9); const d = x.getImageData(0, 0, 16, 9).data; let a = 255, b = 0; for (let i = 0; i < d.length; i += 4) { const v = (d[i] + d[i + 1] + d[i + 2]) / 3; a = Math.min(a, v); b = Math.max(b, v); } if (b - a > 45) return; }
}
// las hojas de miniaturas (las genera la prueba y se guardan en lib/)
export async function hoja(que) {
  const n = que === 'efectos' ? EFECTOS.length : GLT.length, g = new OffscreenCanvas(COL * AN, Math.ceil(n / COL) * AL), x = g.getContext('2d'), c = new OffscreenCanvas(AN * 2, AL * 2); x.imageSmoothingQuality = 'high';
  for (let i = 0; i < n; i++) { c.getContext('2d').globalCompositeOperation = 'source-over'; que === 'efectos' ? pintaEfecto(c, EFECTOS[i][0], 1.3) : momento(c, GLT[i]); x.fillStyle = '#000'; x.fillRect(i % COL * AN, Math.floor(i / COL) * AL, AN, AL); x.drawImage(c, i % COL * AN, Math.floor(i / COL) * AL, AN, AL); if (i % 20 === 19) await new Promise(r => setTimeout(r)); }
  const b = new Uint8Array(await (await g.convertToBlob({ type: 'image/jpeg', quality: .8 })).arrayBuffer()); let s = ''; for (let i = 0; i < b.length; i += 8192) s += String.fromCharCode(...b.subarray(i, i + 8192)); return btoa(s);
}

// ---------- los paneles. H = { h, boton, aviso, repinta, menu, ponerTrans, objetivoTrans, entranMedios, propiedades, anadirEnCabezal } ----------
export function montarExtras(H) {
  const { h, boton, aviso, repinta, menu } = H, ver = { cat: 'todas', busca: '', modo: 'clip' }; let anim = 0;
  const guardaPrefs = () => pide('prefs', { json: JSON.stringify(S.prefs) }).catch(() => { });
  // una miniatura: quieta = su trozo de la hoja (o pintada, si no está en la hoja); con el ratón encima, se mueve
  const foto = (i, total, archivo, quieta, pinta) => {
    const e = h('div.mini'); if (i != null) { const fil = Math.ceil(total / COL); Object.assign(e.style, { backgroundImage: `url(lib/${archivo})`, backgroundSize: `${COL * 100}% ${fil * 100}%`, backgroundPosition: `${i % COL / (COL - 1) * 100}% ${fil > 1 ? Math.floor(i / COL) / (fil - 1) * 100 : 0}%` }); }
    else { const c = h('canvas', { width: 160, height: 90 }); quieta(c); e.append(c); }
    return [e, () => { cancelAnimationFrame(anim); const c = h('canvas', { width: 192, height: 108 }), t0 = performance.now(); const v = () => { if (!c.isConnected) return; pinta(c, (performance.now() - t0) / 1000); anim = requestAnimationFrame(v); }; e.querySelector('.vivo')?.remove(); c.className = 'vivo'; e.append(c); v(); }, () => { cancelAnimationFrame(anim); e.querySelector('.vivo')?.remove(); }];
  };
  const tarjeta = (f, nombre, si, p) => { const [e, entra, sale] = f; return h('button.tj' + (si ? '.si' : ''), { onmouseenter: entra, onmouseleave: sale, title: nombre, ...p }, e, h('span', {}, nombre)); };
  const alAzar = l => l[Math.floor(Math.random() * l.length)];
  const bombo = () => { const l = transVisibles(ver.cat, ver.busca).filter(x => ver.cat === 'rayos' || !destella(x)); return l.length ? l : transVisibles('todas').filter(x => !destella(x)); };
  const cortes = () => N.dePista(N.principal().id).filter(x => N.vecinoIzq(x));

  function transiciones() {
    const act = H.objetivoTrans()?.entra?.tipo ?? 'no', rej = h('div.rej'), cuenta = h('span.nota'), chips = h('div.chips');
    const llena = () => {
      const l = transVisibles(ver.cat, ver.busca); cuenta.textContent = l.length === 1 ? '1 transición' : l.length + ' transiciones';
      chips.replaceChildren(...CATS.filter(c => c[0] !== 'rayos' || !sinRayos()).map(([k, n]) => h('button' + (k === ver.cat && !ver.busca ? '.si' : ''), { onclick: () => { ver.cat = k; ver.busca = ''; q.value = ''; llena(); } }, n)));
      rej.replaceChildren(...l.map(x => tarjeta(foto(x.i, GLT.length, 'transiciones.jpg', c => pintaTrans(c, x.id, x.id === 'negro' || x.id === 'blanco' ? .3 : .5), (c, t) => pintaTrans(c, x.id, Math.min(1, t % 1.9 / 1.4))), (S.prefs.fav.includes(x.id) ? '★ ' : '') + x.n + (destella(x) ? ' ⚡' : ''), x.id === act, {
        onclick: () => H.ponerTrans(x.id), oncontextmenu: e => { e.preventDefault(); const f = S.prefs.fav, si = f.includes(x.id); menu(e.clientX, e.clientY, [[si ? 'Quitar de favoritas' : '★ Guardar en favoritas', () => { S.prefs.fav = si ? f.filter(y => y !== x.id) : [...f, x.id]; guardaPrefs(); llena(); }], ['Poner en todos los cortes', () => enTodos(() => x.id)]]); } })));
      if (!l.length) rej.append(h('p.nota', {}, ver.busca ? 'No hay ninguna con ese nombre.' : 'Botón derecho en una transición para guardarla aquí.'));
    };
    const q = h('input.busca', { type: 'search', placeholder: 'Buscar: agua, cubo, glitch…', value: ver.busca, oninput: () => { ver.busca = q.value; llena(); } });
    const enTodos = f => { const l = cortes(); if (!l.length) return aviso('Hacen falta al menos dos clips seguidos.', true); cambiar(() => l.forEach(x => { x.entra = { tipo: f(), dur: x.entra?.dur ?? .8 }; })); H.propiedades(); repinta('transiciones'); aviso(l.length === 1 ? 'Puesta en 1 corte.' : `Puestas en ${l.length} cortes.`); };
    llena(); return [h('p.nota', {}, 'Pon el cabezal cerca de un corte y pulsa una. Con el ratón encima la ves moverse. Botón derecho: ★ favorita.'), q, chips,
      h('div.grupo', {}, boton('🚫 NINGUNA', () => H.ponerTrans('no'), act === 'no' ? 'si' : ''), boton('🎲 AL AZAR', () => H.ponerTrans(alAzar(bombo()).id))), h('div.grupo', {}, boton('ESTA EN TODOS', () => { const k = H.objetivoTrans()?.entra?.tipo || 'fundido'; enTodos(() => k); }), boton('🎲 DISTINTA EN CADA', () => enTodos(() => alAzar(bombo()).id))), cuenta, rej];
  }

  const conEfectos = () => elegidos().filter(x => x.tipo === 'video' || x.tipo === 'imagen' || x.tipo === 'efecto');
  function efectos() {
    const l = conEfectos(), pon = id => {
      if (ver.modo === 'todo') { H.anadirEnCabezal(crear('efecto', { efectos: { [id]: 70 } })); return; }
      const e = conEfectos(); if (!e.length) return aviso('Elige primero un vídeo o una imagen, o pulsa «A TODO EL VÍDEO».', true);
      const quita = e.every(x => x.efectos?.[id]); cambiar(() => e.forEach(x => { x.efectos ??= {}; if (quita) delete x.efectos[id]; else x.efectos[id] = 70; })); H.verProp('ajustes'); repinta('efectos');
    };
    return [h('div.grupo', {}, ...[['clip', 'AL CLIP ELEGIDO'], ['todo', 'A TODO EL VÍDEO']].map(([k, n]) => h('button' + (ver.modo === k ? '.si' : ''), { onclick: () => { ver.modo = k; repinta('efectos'); } }, n))),
      h('p.nota', {}, ver.modo === 'clip' ? 'Pulsa uno para ponerlo y otra vez para quitarlo. Se pueden juntar varios. La fuerza se cambia a la derecha.' : 'Se añade una capa en el cabezal que cambia todo lo que tiene debajo. Alárgala o muévela como un clip más.'),
      ...GRUPOS.flatMap(([g, n]) => [h('h2', {}, n), h('div.rej', {}, ...EFECTOS.map((e, i) => [e, i]).filter(([e]) => e[2] === g && !(sinRayos() && e[1].includes('⚡'))).map(([e, i]) => tarjeta(foto(i, EFECTOS.length, 'efectos.jpg', null, (c, t) => pintaEfecto(c, e[0], t)), e[1], ver.modo === 'clip' && l.length && l.every(x => x.efectos?.[e[0]]), { onclick: () => pon(e[0]) })))])];
  }

  let ac = null, sonando = null;
  async function oye(n) { const b = await crearSonido(n); ac ??= new AudioContext(); if (ac.state === 'suspended') await ac.resume(); try { sonando?.stop(); } catch { } const s = sonando = ac.createBufferSource(); s.buffer = b; s.connect(ac.destination); s.start(); }
  async function medioDe(n) { const b = await crearSonido(n), r = await fetch(`/${CLAVE}/sonido?n=${encodeURIComponent(n)}`, { method: 'POST', body: wav(b) }); if (!r.ok) { aviso('No se ha podido crear el sonido.', true); return null; } return H.entranMedios([await r.json()])[0] || null; }
  async function ponSonido(n, en) { const m = await medioDe(n); if (!m) return; const l = cambiar(() => en.map(t => N.ponerMedio(m, Math.max(0, t)))); elegir(l.map(x => x.id)); return l; }
  const sonidos = () => [h('p.nota', {}, '▶ lo escuchas, + lo pone en el cabezal y ✂ lo pone en todos los cortes.'), ...SONIDOS.map(n => h('div.fila.son', {}, h('button', { title: 'Escuchar', onclick: () => oye(n) }, '▶'), h('span', {}, n), h('button', { title: 'Poner en todos los cortes', onclick: async () => { const l = cortes(); if (!l.length) return aviso('Todavía no hay cortes: hacen falta dos clips seguidos.', true); const d = (await crearSonido(n)).duration; await ponSonido(n, l.map(x => x.pos - Math.min(.5, d * .4))); } }, '✂'), h('button', { title: 'Añadir en el cabezal', onclick: () => ponSonido(n, [S.t]) }, '+')))];
  return { transiciones, efectos, sonidos, ponSonido, ver };
}
