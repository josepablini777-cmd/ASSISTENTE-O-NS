// Las hojas de Documentos: reparte los párrafos en páginas SIN tocar el documento (los huecos van en una hoja de estilos aparte, por número de hijo)
// y pone encima los bordes de cada hoja, el encabezado, el pie y los números. Al imprimir y en el PDF reparte Edge, con las mismas medidas.
// Un bloque que no cabe pasa entero a la hoja siguiente; si es muy largo se queda y se marca en el margen dónde corta («página 3»).
import { $, el } from './comun.js';
const css = el('style'), HUECO = 24; document.head.append(css);
export let inicios = [0], numero = 1;
export function reparte(H, dx, zoom, fuera, primera) {
  const h = dx.hoja(), px = v => v / 15, t = px(h.t), b = px(h.b), W = px(h.w), alto = Math.max(60, px(h.h) - t - b), M = $('#mesa'), sc = M.scrollTop; css.textContent = '';
  const o = H.getBoundingClientRect().top, L = [...H.children], R = L.map(e => { const r = e.getBoundingClientRect(); return [(r.top - o) / zoom, (r.bottom - o) / zoom]; }), P = L.map(e => { if (e.tagName !== 'P') return {}; const s = getComputedStyle(e); return { antes: s.breakBefore === 'page', tras: s.breakAfter === 'page', junto: s.breakAfter === 'avoid', salto: !!e.querySelector('.salto') }; });
  let ini = t, fin = t + alto, mov = 0, p = 1; const reglas = [], hojas = [{ y: 0, p: 1 }], blandos = []; inicios = [0]; let vJ = -1;
  for (let i = 0; i < L.length; i++) {
    let a = R[i][0] + mov, z = R[i][1] + mov; const duro = i && (P[i].antes || P[i - 1].tras || P[i - 1].salto), al = z - a; let j = i, corta = duro;
    if (!duro && z > fin + 1 && a > ini + 2 && (al <= alto && (fin - a < alto * .3 || L[i].tagName !== 'P' || al < 90))) { corta = true; while (j > vJ + 1 && j > 0 && P[j - 1].junto && R[j - 1][0] + mov > ini + 2) j--; }
    if (corta) { const sig = fin + b + HUECO + t, d = sig - (R[j][0] + mov); reglas.push([j + 1, d + R[j][0] - (j ? R[j - 1][1] : R[j][0])]); hojas.at(-1).fin = fin + b; hojas.push({ y: fin + b + HUECO, p: ++p }); inicios.push(sig - t); mov += d; ini = sig; fin = sig + alto; vJ = j - 1; a = R[i][0] + mov; z = R[i][1] + mov; }
    while (z > fin + 1 && fin > a) { blandos.push([fin, ++p]); inicios.push(fin); ini = fin; fin += alto; if (p > 5000) break; }
  }
  hojas.at(-1).fin = fin + b; numero = p; css.textContent = '@media screen{' + reglas.map(([i, m]) => `#hoja>:nth-child(${i}){margin-top:${m.toFixed(1)}px!important}`).join('') + `#hoja{min-height:${(fin + b).toFixed(1)}px!important}}`; M.scrollTop = sc;
  const C = $('#cortes'), F = (tipo, y, al_, n) => { const f = fuera[tipo], v = primera && n === 1; return el('div', { cls: 'franja ' + tipo, 'data-f': tipo, style: `top:${y}px;height:${al_}px;padding:0 ${px(h.r)}px 0 ${px(h.l)}px`, title: 'Doble clic para cambiar ' + (tipo === 'header' ? 'el encabezado' : 'el pie') }, ...(f && !v && f.t.some(x => x) ? f.t.map(x => el('span', {}, x.replaceAll('{n}', n).replaceAll('{N}', p))) : [el('i', {}, tipo === 'header' ? 'encabezado' : 'pie de página')])); }; const l = [];
  hojas.forEach((q, i) => { const ult = blandos.filter(x => x[0] < q.fin).at(-1)?.[1]; l.push(F('header', q.y, t, q.p), F('footer', q.fin - b, b, Math.max(q.p, ult || 0))); if (i < hojas.length - 1) l.push(el('div', { cls: 'hueco_', style: `top:${q.fin}px;height:${HUECO}px` })); });
  for (const [y, n] of blandos) l.push(el('div', { cls: 'blando', style: `top:${y}px` }, el('b', {}, 'página ' + n))); C.style.width = W + 'px'; C.replaceChildren(...l); return p;
}
/// en qué página cae una altura (sin zoom)
export const paginaDe = y => { let i = inicios.length - 1; while (i > 0 && inicios[i] > y + 2) i--; return i + 1; };
/// encabezado y pie para imprimir y para el PDF
export function paraPapel(dx, fuera, primera) {
  const h = dx.hoja(), I = v => (v / 1440).toFixed(3) + 'in', c = s => s.split(/(\{n\}|\{N\})/).filter(x => x).map(x => x === '{n}' ? 'counter(page)' : x === '{N}' ? 'counter(pages)' : '"' + x.replace(/["\\]/g, '\\$&').replace(/\n/g, '\\A ') + '"').join(' '), z = ['left', 'center', 'right'], ca = (que, f) => f ? f.t.map((x, i) => x ? `@${que}-${z[i]}{content:${c(x)};font:10pt Calibri,Arial;color:#444;white-space:pre}` : '').join('') : '';
  return `@page{size:${I(h.w)} ${I(h.h)};margin:${I(h.t)} ${I(h.r)} ${I(h.b)} ${I(h.l)};${ca('top', fuera.header)}${ca('bottom', fuera.footer)}}` + (primera ? `@page :first{${['top', 'bottom'].flatMap(q => z.map(k => `@${q}-${k}{content:none}`)).join('')}}` : '');
}
