// PLANTILLAS (27/12/2026): títulos ya montados, números que se mueven solos (cuenta atrás, cronómetro, contador), barra de progreso, varias pantallas a la vez y los capítulos para YouTube.
// Todo son textos y formas normales: se cambian como cualquier otro. Los números van en it.num (los escribe textoDe en pintor.js); it.todo = dura siempre lo que el vídeo (nucleo.js, empaquetar); it.prog = se llena según avanza.
import { S, cambiar, crear, uid, total, fin, medio, principal, dePista, elegidos, emite, reloj, lim, claseDe, libre, nuevaPista, acepta } from './nucleo.js';
import { pintar } from './pintor.js';

// mete varias cosas a la vez, cada una por encima de la anterior
export function ponerJuntas(l, t = S.t) {
  cambiar(() => {
    let i = null;
    for (const it of l) {
      it.pos = it.todo ? 0 : t + (it.pos || 0); if (it.todo) it.dur = Math.max(.5, total()); const cl = claseDe(it), P = S.p.pistas, tope = i ?? P.findIndex(x => x.principal); let k = -1;
      for (let q = tope - 1; q >= 0; q--) if (acepta(P[q], it) && libre(P[q].id, it.pos, it.pos + it.dur) && S.p.items.every(x => x.pista !== P[q].id || claseDe(x) === cl)) { k = q; break; }
      if (i == null && k < 0) k = -1; const pi = k >= 0 ? P[k] : nuevaPista('visual', i == null ? 0 : i, cl); it.pista = pi.id; S.p.items.push(it); i = S.p.pistas.indexOf(pi);
    }
    S.sel = new Set(l.map(x => x.id));
  }); emite('sel'); return l;
}
// ---------- los títulos ----------
const T = (texto, e) => crear('texto', { texto, bordeAncho: 0, ...e }), F = e => crear('forma', { ...e });
const abajo = { aEntra: 'izq', aSale: 'izq', aDur: .5 };
// cada una recibe el ancho y el alto del vídeo y u (1 = 1080 de lado corto)
export const TITULOS = [
  ['Nombre abajo', (w, a, u) => { const x = -w / 2 + 330 * u + 60 * u, y = a / 2 - 170 * u; return [F({ fw: 660 * u, fh: 130 * u, radio: 0, color: '#101014', x, y, dur: 5, opac: .85, ...abajo }), F({ fw: 14 * u, fh: 130 * u, radio: 0, color: '#ff2020', x: x - 323 * u, y, dur: 5, ...abajo }), T('Tu nombre', { tam: 58 * u, x, y: y - 22 * u, dur: 5, ...abajo, aDur: .7 }), T('lo que haces', { tam: 32 * u, negrita: false, color: '#c8c8d0', x, y: y + 34 * u, dur: 5, ...abajo, aDur: .9 })]; }],
  ['Título con raya', (w, a, u) => [F({ fw: 620 * u, fh: 8 * u, radio: 4, color: '#ff2020', y: 74 * u, dur: 4, aEntra: 'puerta', aSale: 'puerta', aDur: .6 }), T('EL TÍTULO', { tam: 130 * u, fuente: 'Arial Black', negrita: false, sombra: 20 * u, dur: 4, aEntra: 'subir', aSale: 'aparecer', aDur: .6 })]],
  ['Capítulo', (w, a, u) => [F({ fw: w * 1.02, fh: a * 1.02, radio: 0, color: '#000000', dur: 3.5, aEntra: 'aparecer', aSale: 'aparecer', aDur: .5 }), T('CAPÍTULO 1', { tam: 40 * u, negrita: false, espaciado: 14 * u, color: '#ff4040', y: -70 * u, dur: 3.5, aEntra: 'aparecer', aSale: 'aparecer', aDur: .8 }), T('El principio', { tam: 110 * u, fuente: 'Georgia', negrita: false, y: 30 * u, dur: 3.5, aEntra: 'letras', aSale: 'aparecer', aDur: 1 })]],
  ['Suscríbete', (w, a, u) => { const y = a / 2 - 160 * u; return [F({ fw: 470 * u, fh: 110 * u, radio: 55 * u, color: '#e60000', y, dur: 4, aEntra: 'pop', aSale: 'zoom', aDur: .45 }), T('SUSCRÍBETE', { tam: 50 * u, x: -34 * u, y, dur: 4, aEntra: 'pop', aSale: 'zoom', aDur: .55 }), T('🔔', { tam: 52 * u, x: 172 * u, y, dur: 4, aEntra: 'pop', aSale: 'zoom', aDur: .8, aBucle: 'balanceo' })]; }],
  ['Espera al final', (w, a, u) => [T('espera al final 😳', { tam: 62 * u, color: '#000000', caja: true, cajaColor: '#ffffff', cajaOpac: 1, cajaRadio: 20 * u, y: -a * .3, dur: 3, aEntra: 'pop' })]],
  ['Puesto del top', (w, a, u) => [T('5', { tam: 420 * u, fuente: 'Impact', negrita: false, color: '#ffd21e', sombra: 40 * u, y: -60 * u, dur: 3, aEntra: 'grande', aSale: 'aparecer', aDur: .35 }), T('EL QUINTO PUESTO', { tam: 76 * u, fuente: 'Arial Black', negrita: false, bordeAncho: 8 * u, y: 200 * u, dur: 3, aEntra: 'subir', aSale: 'aparecer', aDur: .6 })]],
  ['Victoria', (w, a, u) => [F({ fw: w * 1.02, fh: 220 * u, radio: 0, color: '#000000', opac: .6, dur: 3, aEntra: 'puerta', aSale: 'aparecer', aDur: .3 }), T('VICTORIA', { tam: 170 * u, fuente: 'Georgia', color: '#ffd24a', espaciado: 18 * u, sombra: 45 * u, sombraColor: '#ff9000', dur: 3, aEntra: 'zoom', aSale: 'aparecer', aDur: .6 })]],
  ['Has muerto', (w, a, u) => [F({ fw: w * 1.02, fh: 200 * u, radio: 0, color: '#000000', opac: .7, dur: 4, aEntra: 'aparecer', aSale: 'aparecer', aDur: 1 }), T('HAS MUERTO', { tam: 150 * u, fuente: 'Georgia', negrita: false, color: '#a01010', espaciado: 10 * u, dur: 4, aEntra: 'aparecer', aSale: 'aparecer', aDur: 1.4 })]],
  ['Grabando', (w, a, u) => [T('● REC', { tam: 46 * u, color: '#ff3030', x: -w / 2 + 150 * u, y: -a / 2 + 80 * u, dur: 5, aBucle: 'parpadeo' }), T('00:00', { tam: 46 * u, fuente: 'Consolas', num: { modo: 'crono' }, x: w / 2 - 150 * u, y: -a / 2 + 80 * u, dur: 5 })]],
  ['Pregunta', (w, a, u) => [F({ forma: 'bocadillo', fw: 760 * u, fh: 260 * u, color: '#ffffff', y: -a * .22, dur: 4, aEntra: 'pop', aSale: 'zoom' }), T('¿Tú qué harías?', { tam: 72 * u, color: '#101018', y: -a * .22 - 20 * u, dur: 4, aEntra: 'pop', aSale: 'zoom', aDur: .6 })]],
  ['Créditos', (w, a, u) => [T('UN VÍDEO DE\nTu nombre\n\nMÚSICA\nLa canción\n\nGRACIAS A\nTodos los que lo habéis visto', { tam: 54 * u, negrita: false, interlinea: 1.5, dur: 10, claves: { y: [{ t: 0, v: a * .85, e: 'lineal' }, { t: 10, v: -a * .85, e: 'lineal' }] } })]],
  ['Barras de cine', (w, a) => { const h = Math.max(40, (a - w / 2.35) / 2) | 0; return [-1, 1].map(s => F({ fw: w * 1.02, fh: h, radio: 0, color: '#000000', y: s * (a - h) / 2, todo: true })); }],
];
export const NUMEROS = [
  ['Cuenta atrás', '10', u => T('Cuenta atrás', { num: { modo: 'atras' }, tam: 300 * u, fuente: 'Arial Black', negrita: false, bordeAncho: 14 * u, dur: 10, aEntra: 'pop' })],
  ['Cronómetro', '0:07.3', u => T('Cronómetro', { num: { modo: 'crono' }, tam: 110 * u, fuente: 'Consolas', bordeAncho: 8 * u, dur: 10 })],
  ['Contador', '10.000', u => T('Contador', { num: { modo: 'sube', de: 0, a: 10000, pre: '', suf: '' }, tam: 200 * u, fuente: 'Arial Black', negrita: false, bordeAncho: 10 * u, dur: 4, aEntra: 'pop' })],
  ['Porcentaje', '100 %', u => T('Porcentaje', { num: { modo: 'sube', de: 0, a: 100, pre: '', suf: ' %' }, tam: 200 * u, fuente: 'Arial Black', negrita: false, bordeAncho: 10 * u, dur: 4, aEntra: 'pop' })],
];
export const u_ = () => Math.min(S.p.w, S.p.h) / 1080;
export const titulo = i => TITULOS[i][1](S.p.w, S.p.h, u_());
export const barra = (abajo = true) => { const h = Math.max(6, S.p.h * .012); return crear('forma', { forma: 'rect', radio: 0, fw: S.p.w, fh: h, color: '#ff2020', y: (abajo ? 1 : -1) * (S.p.h - h) / 2, prog: true, todo: true }); };

// ---------- varias pantallas ----------
// cada hueco: x, y, ancho y alto, de 0 a 1
export const REPARTOS = [
  ['Lado a lado', 2, [[0, 0, .5, 1], [.5, 0, .5, 1]]], ['Arriba y abajo', 2, [[0, 0, 1, .5], [0, .5, 1, .5]]], ['En la esquina', 2, [[0, 0, 1, 1], [.68, .66, .29, .29]]],
  ['Tres', 3, [[0, 0, 1 / 3, 1], [1 / 3, 0, 1 / 3, 1], [2 / 3, 0, 1 / 3, 1]]], ['Uno y dos', 3, [[0, 0, .66, 1], [.66, 0, .34, .5], [.66, .5, .34, .5]]], ['Cuatro', 4, [[0, 0, .5, .5], [.5, 0, .5, .5], [0, .5, .5, .5], [.5, .5, .5, .5]]],
];
// recorta y coloca un clip para que llene justo su hueco, sin deformarse
export function alHueco(it, [x, y, w, h], hueco = 0) {
  const m = medio(it.medio), P = S.p, W = P.w * w - (w < 1 ? hueco : 0), H = P.h * h - (h < 1 ? hueco : 0), r = (m?.w || 16) / (m?.h || 9), q = W / H, rx = r > q ? (1 - q / r) / 2 : 0, ry = r > q ? 0 : (1 - r / q) / 2;
  const cw = (m?.w || 16) * (1 - 2 * rx), ch = (m?.h || 9) * (1 - 2 * ry), k = Math.min(P.w / cw, P.h / ch); for (const c of ['x', 'y', 'esc', 'rot']) delete it.claves[c]; delete it.camara;
  Object.assign(it, { ajuste: 'dentro', recorte: { i: rx, d: rx, a: ry, b: ry }, esc: W / (cw * k), rot: 0, x: (x + w / 2 - .5) * P.w, y: (y + h / 2 - .5) * P.h });
}
export function repartir(l, huecos) {
  l = [...l].sort((a, b) => a.pos - b.pos); const pr = principal(), base = l.find(x => x.pista === pr.id) || l[0], orden = [base, ...l.filter(x => x !== base)].slice(0, huecos.length); let i = S.p.pistas.indexOf(pr);
  cambiar(() => {
    const otros = orden.slice(1), t = base.pos - dePista(pr.id).filter(x => otros.includes(x) && x.pos < base.pos).reduce((s, x) => s + x.dur, 0); base.pos = t; for (const x of otros) { x.pos = t; delete x.entra; }
    orden.forEach((x, k) => { if (k) { x.pista = null; let q = null; for (let j = S.p.pistas.findIndex(p => p.id === orden[k - 1].pista) - 1; j >= 0; j--) if (acepta(S.p.pistas[j], x) && !S.p.pistas[j].principal && libre(S.p.pistas[j].id, t, t + x.dur, new Set([x.id])) && S.p.items.every(o => o.pista !== S.p.pistas[j].id || claseDe(o) === claseDe(x))) { q = S.p.pistas[j]; break; } x.pista = (q || nuevaPista('visual', S.p.pistas.findIndex(p => p.id === orden[k - 1].pista), claseDe(x))).id; } alHueco(x, huecos[k], S.p.w * .004); });
    S.sel = new Set(orden.map(x => x.id));
  }); emite('sel'); return orden.length;
}

// ---------- los capítulos de YouTube ----------
export function capitulos(p = S.p) {
  const l = [...p.marcas].filter(m => !m.ritmo).sort((a, b) => a.t - b.t).map(m => ({ t: Math.floor(m.t), n: (m.nota || '').trim() })), r = []; if (!l.length || l[0].t > 0) l.unshift({ t: 0, n: 'Inicio' });
  for (const m of l) if (!r.length || m.t > r.at(-1).t) r.push(m); const h = r.at(-1).t >= 3600, f = t => (h ? Math.floor(t / 3600) + ':' : '') + (h ? String(Math.floor(t % 3600 / 60)).padStart(2, '0') : Math.floor(t / 60)) + ':' + String(t % 60).padStart(2, '0');
  const D = total(p), mal = r.length < 3 ? 'YouTube pide 3 capítulos como mínimo.' : r.some((m, i) => (r[i + 1]?.t ?? D) - m.t < 10) ? 'YouTube pide que cada capítulo dure 10 segundos o más.' : '';
  return { txt: r.map((m, i) => `${f(m.t)} ${m.n || 'Parte ' + (i + 1)}`).join('\n'), mal, n: r.length };
}

export function montarPiezas({ h, boton, aviso, cajon, cerrarCajon }) {
  const mini = (l, t, alto = 0) => { const P = S.p, w = 150, a = alto || Math.round(lim(w * P.h / P.w, 60, 150)), c = h('canvas', { width: w * 2, height: a * 2 }), ps = l.map((x, i) => ({ id: 'q' + i, tipo: 'visual' })).reverse(), p = { w: P.w, h: P.h, pistas: ps, items: l.map((x, i) => ({ ...x, pos: 0, dur: x.dur, pista: 'q' + i, aBucle: 'no' })), fondo: { tipo: 'color', color: '#34343e' } }; const x = c.getContext('2d'), k = Math.min(w * 2 / P.w, a * 2 / P.h); c.width = Math.round(P.w * k); c.height = Math.round(P.h * k); try { pintar(x, p, t, () => null, k); } catch (e) { console.error(e); } return c; };
  const dibujaReparto = r => { const c = h('canvas', { width: 160, height: 90 }), x = c.getContext('2d'); r.forEach(([a, b, w, q], i) => { x.fillStyle = ['#ff4040', '#40a0ff', '#40d080', '#ffc030'][i]; x.fillRect(a * 160 + 2, b * 90 + 2, w * 160 - 4, q * 90 - 4); }); return c; };
  function verCapitulos() { const { txt, mal } = capitulos(), a = h('textarea', { value: txt, rows: 8, style: { width: '100%' }, readOnly: true }); cajon('Capítulos para YouTube', [h('p', {}, 'Pega esto en la descripción del vídeo y YouTube le pondrá los capítulos.'), a, h('p.nota', {}, mal || 'Listo para pegar.'), h('p.nota', {}, 'Salen de tus marcas (tecla M). El nombre es la nota de la marca: botón derecho sobre ella en la regla.')], [boton('CERRAR', cerrarCajon), boton('COPIAR', () => { a.focus(); a.select(); document.execCommand('copy'); cerrarCajon(); aviso('Copiado. Pégalo en la descripción.'); }, 'fuerte')]); }
  const panel = () => {
    const u = u_(), ele = elegidos().filter(x => x.tipo === 'video' || x.tipo === 'imagen'); return [
      h('h2', {}, 'Títulos hechos'), h('p.nota', {}, 'Un clic y se pone donde está el cabezal. Luego cambia el texto a la derecha.'), h('div.est.piezas', {}, ...TITULOS.map(([n], i) => { const l = titulo(i), D = l[0].todo ? 1 : l[0].dur; return h('button', { title: n, onclick: () => { ponerJuntas(titulo(i)); aviso(`«${n}» puesto.`); } }, mini(l.map(x => x.todo ? { ...x, dur: 2 } : x), n === 'Créditos' ? D * .5 : D * .45), h('small', {}, n)); })),
      h('h2', {}, 'Números que se mueven'), h('div.cuad', {}, ...NUMEROS.map(([n, m, f], i) => h('button', { onclick: () => ponerJuntas([f(u_())]) }, h('b', {}, m), n))),
      h('h2', {}, 'Barra de progreso'), h('p.nota', {}, 'Se llena según avanza el vídeo entero.'), h('div.fila', {}, boton('▁ ABAJO', () => ponerJuntas([barra()])), boton('▔ ARRIBA', () => ponerJuntas([barra(false)]))),
      h('h2', {}, 'Varias pantallas a la vez'), h('p.nota', {}, ele.length > 1 ? `Tienes ${ele.length} elegidos: pulsa cómo los quieres.` : 'Elige dos, tres o cuatro vídeos o fotos (Ctrl + clic) y pulsa cómo los quieres.'), h('div.cuad', {}, ...REPARTOS.map(([n, c, r]) => h('button', { onclick: () => { const l = elegidos().filter(x => x.tipo === 'video' || x.tipo === 'imagen'); if (l.length < c) return aviso(`Para esto elige ${c} vídeos o fotos (Ctrl + clic).`, true); repartir(l, r); aviso('Puestos a la vez. Si se pisan las voces, baja el volumen de uno.'); } }, dibujaReparto(r), n))),
      h('h2', {}, 'Para YouTube'), boton('SACAR LOS CAPÍTULOS', verCapitulos, 'ancho')];
  };
  // la sección «Número» de la derecha
  const seccion = (it, propiedades) => { const n = it.num, c = (k, v) => cambiar(() => { it.num = { ...it.num, [k]: v }; }, 'num' + k), caj = (t, k, num) => h('div.fila', {}, h('label', {}, t), h('input', { value: n[k] ?? '', style: { width: '110px' }, onchange: e => { const v = num ? parseFloat(e.target.value.replace(/\./g, '').replace(',', '.')) : e.target.value; if (num && isNaN(v)) return; c(k, v); } })); return [h('div.grupo', {}, ...[['atras', 'CUENTA ATRÁS'], ['crono', 'CRONÓMETRO'], ['sube', 'CONTADOR']].map(([v, t]) => h('button' + (n.modo === v ? '.si' : ''), { onclick: () => { cambiar(() => { it.num = { de: 0, a: 100, pre: '', suf: '', ...it.num, modo: v }; }); propiedades(); } }, t))), n.modo === 'sube' ? caj('Empieza en', 'de', true) : null, n.modo === 'sube' ? caj('Llega a', 'a', true) : null, caj('Antes pone', 'pre'), caj('Después pone', 'suf'), h('p.nota', {}, n.modo === 'sube' ? 'Llega al final un poco antes de irse.' : 'Dura lo que dure el texto en la línea: alárgalo o acórtalo.')]; };
  return { panel, seccion, verCapitulos };
}
