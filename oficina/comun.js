// Lo común de Documentos y Hojas: hablar con c00lgui (C#), colores, ventanitas, y ayudas para el XML de Office.
let cuenta = 0; const espera = new Map(), oyentes = {};
const wv = window.chrome.webview;
export const pide = (que, d = {}) => new Promise((si, no) => { const id = ++cuenta; espera.set(id, { si, no }); wv.postMessage({ ...d, que, id }); });
export const al = (ev, f) => { oyentes[ev] = f; };
wv.addEventListener('message', e => { const m = e.data; if (m.ev) { oyentes[m.ev]?.(m.d); return; } const w = espera.get(m.id); if (!w) return; espera.delete(m.id); m.error ? w.no(new Error(m.error)) : w.si(m.r); });
const falla = t => wv.postMessage({ que: 'error', texto: String(t).slice(0, 2000) });
addEventListener('error', e => /ResizeObserver/.test(e.message) || falla(e.message + ' ' + e.filename + ':' + e.lineno + ' ' + (e.error?.stack || ''))); addEventListener('unhandledrejection', e => { falla(e.reason?.stack || e.reason); });
export const $ = s => document.querySelector(s);
export function el(t, at = {}, ...h) { const n = document.createElement(t); for (const k in at) { if (k.startsWith('on')) n.addEventListener(k.slice(2), at[k]); else if (k === 'cls') n.className = at[k]; else if (at[k] != null && at[k] !== false) n.setAttribute(k, at[k] === true ? '' : at[k]); } n.append(...h.filter(x => x != null)); return n; }
export function tema(t) { const s = document.documentElement.style; s.setProperty('--a', t.acento); s.setProperty('--f', t.fondo); s.setProperty('--t', t.txt); const n = $('#skin'); if (n) n.textContent = '· ' + t.nombre; }
al('tema', tema);
let tAviso; export function aviso(t, mal) { const a = $('#aviso'); a.textContent = t; a.className = 'si' + (mal ? ' mal' : ''); clearTimeout(tAviso); tAviso = setTimeout(() => a.className = '', mal ? 7000 : 3200); }
export const intenta = async f => { try { return await f(); } catch (e) { aviso(e.message, true); if (!(e.message || '').length) falla(e.stack); return null; } };
/// ventanita: botones = [[texto, valor, fuerte]]; cuerpo = nodo o texto. Devuelve el valor (null = Esc)
export function pregunta(titulo, cuerpo, botones) {
  return new Promise(si => {
    const antes = document.activeElement, tapa = $('#tapa'), fin = v => { tapa.hidden = true; tapa.onkeydown = null; antes?.focus?.(); si(v); };
    tapa.replaceChildren(el('div', { id: 'caja', role: 'dialog' }, el('h2', {}, titulo), typeof cuerpo === 'string' ? el('p', {}, cuerpo) : cuerpo, el('div', { cls: 'pie' }, ...botones.map(([t, v, fu]) => el('button', { cls: fu ? 'fuerte' : '', onclick: () => fin(v) }, t)))));
    tapa.hidden = false; tapa.onkeydown = e => { e.stopPropagation(); if (e.key === 'Escape') fin(null); if (e.key === 'Enter' && e.target.tagName === 'INPUT') tapa.querySelector('.pie .fuerte')?.click(); };
    (tapa.querySelector('input') || tapa.querySelector('.fuerte') || tapa.querySelector('button'))?.focus();
  });
}
// un menú que sale debajo de un botón: [[texto, función] | null = raya]
export function menu(x, y, cosas) {
  const m = $('#menu'); m.replaceChildren(...cosas.map(c => c ? el('button', { onclick: () => { m.hidden = true; c[1](); } }, c[0]) : el('hr'))); m.hidden = false;
  m.style.left = Math.min(x, innerWidth - m.offsetWidth - 6) + 'px'; m.style.top = Math.min(y, Math.max(4, innerHeight - m.offsetHeight - 6)) + 'px';
}
addEventListener('pointerdown', e => { const m = $('#menu'); if (m && !m.hidden && !m.contains(e.target)) m.hidden = true; }, true);
addEventListener("afterprint", () => pide("impreso"));
export function cabecera() {
  for (const [b, v] of [['#bMin', 'min'], ['#bMax', 'max'], ['#bCerrar', 'cerrar']]) $(b).onclick = () => pide('ventana', { v });
  addEventListener('dragover', e => { if ([...e.dataTransfer.types].includes('Files')) e.preventDefault(); });
}
// ---------- XML ----------
export function xml(t) { const d = new DOMParser().parseFromString(t, 'application/xml'); if (d.getElementsByTagName('parsererror').length) throw new Error('Este archivo está dañado por dentro.'); return d; }
export const aTexto = d => { const t = new XMLSerializer().serializeToString(d); return t.startsWith('<?xml') ? t : '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n' + t; };
export const hijos = (n, l) => n ? [...n.children].filter(x => !l || x.localName === l) : [];
export const hijo = (n, l) => { if (n) for (const x of n.children) if (x.localName === l) return x; return null; };
export const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]).replace(/[\x00-\x08\x0b\x0c\x0e-\x1f]/g, '');
/// «xl/worksheets/sheet1.xml» + «../drawings/d.xml»
export function camino(base, r) { if (r.startsWith('/')) return r.slice(1); const p = base.split('/'); p.pop(); for (const x of r.split('/')) x === '..' ? p.pop() : x !== '.' && p.push(x); return p.join('/'); }
export const relsDe = p => p.replace(/([^/]*)$/, '_rels/$1.rels');
export const NREL = 'http://schemas.openxmlformats.org/package/2006/relationships', NCT = 'http://schemas.openxmlformats.org/package/2006/content-types', NR = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships';
/// las piezas del archivo; lo que se cambia se apunta para guardarlo
export class Piezas {
  constructor(partes, lista) { this.t = new Map(Object.entries(partes)); this.lista = new Set(lista); this.camb = new Set(); this.bin = {}; this.fuera = new Set(); this.d = new Map(); }
  hay(p) { return this.lista.has(p); }
  doc(p) { if (!this.t.has(p)) return null; if (!this.d.has(p)) this.d.set(p, xml(this.t.get(p))); return this.d.get(p); }
  toca(p) { this.camb.add(p); }
  pon(p, texto, tipo) { this.t.set(p, texto); this.d.delete(p); this.lista.add(p); this.fuera.delete(p); this.camb.add(p); if (tipo) this.tipo(p, tipo); }
  quita(p) { if (!this.lista.has(p)) return; this.lista.delete(p); this.t.delete(p); this.d.delete(p); this.camb.delete(p); this.fuera.add(p); const c = this.doc('[Content_Types].xml'); for (const o of [...c.documentElement.children]) if (o.getAttribute('PartName') === '/' + p) { o.remove(); this.toca('[Content_Types].xml'); } }
  tipo(p, tipo) { const c = this.doc('[Content_Types].xml'), r = c.documentElement; if (hijos(r).some(o => o.getAttribute('PartName') === '/' + p)) return; const o = c.createElementNS(NCT, 'Override'); o.setAttribute('PartName', '/' + p); o.setAttribute('ContentType', tipo); r.append(o); this.toca('[Content_Types].xml'); }
  porExt(ext, tipo) { const c = this.doc('[Content_Types].xml'), r = c.documentElement; if (hijos(r, 'Default').some(o => o.getAttribute('Extension').toLowerCase() === ext)) return; const o = c.createElementNS(NCT, 'Default'); o.setAttribute('Extension', ext); o.setAttribute('ContentType', tipo); r.prepend(o); this.toca('[Content_Types].xml'); }
  rels(p) { const o = {}; for (const r of hijos(this.doc(relsDe(p))?.documentElement)) o[r.getAttribute('Id')] = { tipo: r.getAttribute('Type').split('/').pop(), a: r.getAttribute('TargetMode') === 'External' ? r.getAttribute('Target') : camino(p, r.getAttribute('Target')), fuera: r.getAttribute('TargetMode') === 'External' }; return o; }
  rel(p, tipo, a, fuera) {
    const q = relsDe(p); if (!this.t.has(q)) this.pon(q, `<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n<Relationships xmlns="${NREL}"></Relationships>`);
    const d = this.doc(q), ids = new Set(hijos(d.documentElement).map(r => r.getAttribute('Id'))); let n = 1; while (ids.has('rId' + n)) n++; const r = d.createElementNS(NREL, 'Relationship'); r.setAttribute('Id', 'rId' + n); r.setAttribute('Type', NR + '/' + tipo); r.setAttribute('Target', a); if (fuera) r.setAttribute('TargetMode', 'External'); d.documentElement.append(r); this.toca(q); return 'rId' + n;
  }
  quitaRel(p, f) { const d = this.doc(relsDe(p)); for (const r of hijos(d?.documentElement)) if (f(r)) { r.remove(); this.toca(relsDe(p)); } }
  /// lo que hay que mandar a C#
  sale() { const partes = {}; for (const p of this.camb) partes[p] = this.d.has(p) ? aTexto(this.d.get(p)) : this.t.get(p); return { partes, bin: this.bin, quitar: [...this.fuera] }; }
}
// ---------- guardar, cerrar y borradores: igual en los dos ----------
/// o = { arma(): lo que se guarda, vacio(): si no hay nada escrito }
export function guardador(o) {
  const g = { sucio: false, ruta: null, nombre: '', v: 0 }; let tB, ultB = 0, haciendo = false;
  const pinta = () => { $('#nombre').textContent = g.nombre || 'sin nombre'; $('#guardado').textContent = g.sucio ? '● sin guardar' : g.ruta ? '✔ guardado' : ''; }; g.pinta = pinta;
  g.toca = () => { g.v++; if (!g.sucio) { g.sucio = true; pide('sucio', { si: true }); pinta(); } clearTimeout(tB); tB = setTimeout(borrador, Math.max(4000, ultB)); };
  async function borrador() { if (!g.sucio || haciendo) return; const t = performance.now(); try { await pide('borrador', (o.armaBorrador || o.arma)()); } catch (e) { falla('borrador ' + e.message); } ultB = Math.min(60000, (performance.now() - t) * 20); }
  g.borrador = borrador;
  g.guarda = async (como, forzar) => {
    if (haciendo) return false; haciendo = true;
    try {
      const v = g.v, r = await pide('guardar', { ...o.arma(), como: !!como, forzar: !!forzar, nombre: g.nombre }); if (!r) return false;
      if (r.cambiado) { haciendo = false; const q = await pregunta('El archivo ha cambiado', 'Otro programa lo ha cambiado desde que lo abriste. Si guardas encima, se pierde lo que hizo el otro.', [['CANCELAR', null], ['GUARDAR COMO…', 'como', true], ['GUARDAR ENCIMA', 'si']]); return q === 'como' ? g.guarda(true) : q ? g.guarda(false, true) : false; }
      g.ruta = r.ruta; g.nombre = r.nombre; if (v === g.v) { g.sucio = false; clearTimeout(tB); pide('sucio', { si: false }); } pinta(); aviso('Guardado: ' + r.nombre); return true;
    } catch (e) { aviso(e.message, true); return false; } finally { haciendo = false; }
  };
  al('cerrar', async () => { if (!$('#tapa').hidden) return; const q = await pregunta('¿Guardo los cambios?', `En «${g.nombre || 'sin nombre'}» hay cosas sin guardar.`, [['CANCELAR', null], ['NO GUARDAR', 'no'], ['GUARDAR', 'si', true]]); if (q === 'no' || q === 'si' && await g.guarda()) pide('cerrado'); });
  g.ofrece = async l => { for (const b of l) { const q = await pregunta('Se quedó algo sin guardar', `«${b.nombre}», del ${b.cuando}. ¿Lo recupero?`, [['AHORA NO', null], ['BORRARLO', 'no'], ['RECUPERAR', 'si', true]]); if (q === 'si') { await pide('recuperar', { borrador: b.id }); return true; } if (q === 'no') await pide('olvidar', { borrador: b.id }); else return false; } return false; };
  addEventListener('drop', e => { const f = [...(e.dataTransfer?.files || [])]; if (!f.length || o.suelta?.(f, e)) return; e.preventDefault(); wv.postMessageWithAdditionalObjects({ que: 'soltados' }, f); });
  return g;
}
