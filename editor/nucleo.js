// EL PROYECTO: medios, pistas, elementos, deshacer y las operaciones (cortar, mover, pegar...).
// Nada de pantalla aquí. Tiempos en segundos. Las posiciones (x, y) van en píxeles del proyecto, desde el centro.
// Pistas: p.pistas[0] es la de más arriba (la que tapa a las demás). Tipos: 'visual' y 'audio'. Una visual es la PRINCIPAL:
// con p.seguido sus clips van pegados uno detrás de otro desde 0. Como en CapCut, se empieza solo con la principal: las demás
// salen cuando hacen falta (sola = creada sola) y se van al quedarse vacías.
export const S = {
  p: null, sel: new Set(), t: 0, toca: false, copia: null, iman: true, guias: false, info: {},
  hechos: [], rehechos: [], ultima: '', ultimaT: 0,
};
const oyentes = {};
export const on = (e, f) => { (oyentes[e] ??= []).push(f); };
export const emite = (e, ...a) => { for (const f of oyentes[e] || []) f(...a); };
export const lim = (v, a, b) => Math.min(b, Math.max(a, v));
export const uid = () => Math.random().toString(36).slice(2, 9);
export const reloj = (s, dec = 1) => {
  s = Math.max(0, s); const f = 10 ** dec; s = Math.floor(s * f + 1e-6) / f;
  const h = Math.floor(s / 3600), m = Math.floor(s / 60) % 60, r = s % 60;
  return (h ? h + ':' + String(m).padStart(2, '0') : m) + ':' + r.toFixed(dec).padStart(dec ? 3 + dec : 2, '0');
};

// ---------- proyecto ----------
export function nuevoProyecto(nombre = 'Proyecto nuevo') {
  return {
    v: 1, id: uid() + uid(), nombre, w: 1920, h: 1080, fps: 30, formatoPuesto: false, seguido: true,
    fondo: { tipo: 'color', color: '#000000', desenfoque: 40 },
    medios: [], items: [], marcas: [],
    pistas: [{ id: uid(), tipo: 'visual', nombre: 'PRINCIPAL', principal: true }],
  };
}
// proyectos de antes: las pistas vacías que venían de serie se quitan, y lo que falta de cada elemento se rellena
export function arreglarViejo(p) {
  const de = new Set(p.items.map(i => i.pista));
  p.pistas = p.pistas.filter(pi => pi.principal || de.has(pi.id) || !['TEXTO', 'VÍDEO 2', 'AUDIO 1'].includes(pi.nombre));
  for (const pi of p.pistas) if (!pi.principal && ['TEXTO', 'VÍDEO 2', 'AUDIO 1'].includes(pi.nombre)) { pi.sola = true; pi.usada = true; }
  for (const x of p.items) {
    x.vozMod ??= 'no'; x.semis ??= 0; x.limpia ??= 'no';
    if (x.tipo !== 'audio') { x.aBucle ??= 'no'; if (x.tipo === 'video' || x.tipo === 'imagen') x.efectos ??= {}; }
  }
  return p;
}
// qué hay en la pista: para su icono y su nombre
export function claseDe(it) { return it.tipo === 'audio' ? 'AUDIO' : it.tipo === 'texto' ? 'TEXTO' : it.tipo === 'efecto' ? 'EFECTO' : it.tipo === 'forma' ? 'FORMA' : 'VÍDEO'; }
export const pista = id => S.p.pistas.find(x => x.id === id);
export const principal = (p = S.p) => p.pistas.find(x => x.principal);
export const item = id => S.p.items.find(x => x.id === id);
export const medio = id => S.p.medios.find(x => x.id === id);
export const fin = it => it.pos + it.dur;
export const total = (p = S.p) => p.items.reduce((m, it) => Math.max(m, it.pos + it.dur), 0);
export const dePista = (id, p = S.p) => p.items.filter(x => x.pista === id).sort((a, b) => a.pos - b.pos);
export const elegidos = () => S.p.items.filter(x => S.sel.has(x.id));
export const uno = () => S.sel.size === 1 ? item([...S.sel][0]) : null;
export const esMedio = it => it.tipo === 'video' || it.tipo === 'audio';
// cuánto dura el archivo (para estirar los bordes); lo que no es vídeo ni audio se estira sin límite
export const durMedio = it => esMedio(it) ? (medio(it.medio)?.dur ?? Infinity) : Infinity;

// ---------- deshacer: fotos del proyecto (sin los medios) ----------
const foto = () => { const { medios, ...r } = S.p; return JSON.stringify(r); };
export function apuntar(clave = '') {
  const ya = performance.now();
  if (clave && clave === S.ultima && ya - S.ultimaT < 900) { S.ultimaT = ya; return; }
  S.ultima = clave; S.ultimaT = ya;
  S.hechos.push(foto()); if (S.hechos.length > 150) S.hechos.shift();
  S.rehechos = [];
}
// quita el último apunte si al final no ha cambiado nada (un arrastre que vuelve a su sitio)
export function desapuntarSiIgual() { if (S.hechos.length && S.hechos[S.hechos.length - 1] === foto()) S.hechos.pop(); }
function poner(json) {
  const medios = S.p.medios; S.p = { ...JSON.parse(json), medios };
  for (const id of [...S.sel]) if (!item(id)) S.sel.delete(id);
  S.ultima = ''; emite('cambio'); emite('sel');
}
export function deshacer() { if (!S.hechos.length) return false; S.rehechos.push(foto()); poner(S.hechos.pop()); return true; }
export function rehacer() { if (!S.rehechos.length) return false; S.hechos.push(foto()); poner(S.rehechos.pop()); return true; }
// la forma normal de cambiar algo: apunta, cambia, ordena y avisa
export function cambiar(f, clave = '') { apuntar(clave); const r = f(); empaquetar(); emite('cambio'); return r; }
export function elegir(ids, sumar = false) {
  const l = Array.isArray(ids) ? ids : ids ? [ids] : [];
  if (!sumar) S.sel = new Set(l); else for (const i of l) S.sel.has(i) ? S.sel.delete(i) : S.sel.add(i);
  emite('sel');
}

// ---------- sitio en las pistas ----------
export function empaquetar() {
  // las capas que se crearon solas se van al quedarse vacías (las añadidas a mano, no)
  const con = new Set(S.p.items.map(i => i.pista)); S.p.pistas = S.p.pistas.filter(pi => { if (con.has(pi.id)) { if (pi.sola) pi.usada = true; return true; } return !pi.usada; });
  // «todo»: dura lo que el vídeo entero (barra de progreso, barras de cine)
  const D = () => { let m = 0; for (const x of S.p.items) if (!x.todo) m = Math.max(m, x.pos + x.dur); if (m > .1) for (const x of S.p.items) if (x.todo) { x.pos = 0; x.dur = m; } };
  if (!S.p.seguido) return D();
  const pr = principal(); if (!pr) return D();
  let t = 0; for (const it of dePista(pr.id)) { it.pos = t; t += it.dur; }
  D();
}
export function libre(pid, a, b, salvo = new Set()) {
  return !S.p.items.some(x => x.pista === pid && !salvo.has(x.id) && a < fin(x) - 1e-3 && b > x.pos + 1e-3);
}
export const acepta = (pi, it) => !!pi && !pi.bloqueada && (pi.tipo === 'audio') === (it.tipo === 'audio');
export function nuevaPista(tipo, indice = null, clase = null) {
  const base = (clase || (tipo === 'audio' ? 'AUDIO' : 'CAPA')) + ' ';
  let n = 1; while (S.p.pistas.some(x => x.nombre === base + n)) n++;
  const pi = { id: uid(), tipo, nombre: base + n, sola: true };
  if (indice == null) indice = tipo === 'audio' ? S.p.pistas.length : 0;
  S.p.pistas.splice(indice, 0, pi); return pi;
}
// la primera pista donde cabe (empezando por la pedida); si no cabe en ninguna, una nueva
export function buscarPista(it, a, preferida = null) {
  const salvo = new Set([it.id]), pref = preferida && pista(preferida);
  if (pref && acepta(pref, it) && ((pref.principal && S.p.seguido) || libre(pref.id, a, a + it.dur, salvo))) return pref.id;
  if (it.tipo === 'efecto') { const x = S.p.pistas.find(q => q.tipo === 'visual'); return x && !x.principal && !x.bloqueada && libre(x.id, a, a + it.dur, salvo) ? x.id : nuevaPista('visual', 0, 'EFECTO').id; }   // arriba del todo: cambia lo de abajo
  // cada cosa en pistas de lo suyo, como en CapCut: los textos no se meten en una capa de vídeo, ni al revés
  const cl = claseDe(it), l = S.p.pistas.filter(x => acepta(x, it) && !x.principal && S.p.items.every(q => q.pista !== x.id || q.id === it.id || claseDe(q) === cl));
  if (it.tipo === 'video' || it.tipo === 'imagen') l.reverse();     // los vídeos, cerca de la principal; los textos, arriba
  for (const x of l) if (libre(x.id, a, a + it.dur, salvo)) return x.id;
  // una pista nueva: los vídeos y fotos, justo encima de la principal (o de la última capa de vídeo); los textos, arriba del todo
  let i = null; if (it.tipo === 'video' || it.tipo === 'imagen') { const pr = S.p.pistas.findIndex(x => x.principal); i = pr; while (i > 0 && S.p.items.some(q => q.pista === S.p.pistas[i - 1].id && (q.tipo === 'video' || q.tipo === 'imagen'))) i--; }
  return nuevaPista(it.tipo === 'audio' ? 'audio' : 'visual', i, claseDe(it)).id;
}

// ---------- crear elementos ----------
export function crear(tipo, extra = {}) {
  const it = { id: uid(), tipo, pista: null, pos: 0, dur: 3, ini: 0, vel: 1, vol: 1, voz: 'normal', tono: true, vozMod: 'no', semis: 0, limpia: 'no', fEntra: 0, fSale: 0, claves: {} };
  if (tipo !== 'audio') Object.assign(it, { x: 0, y: 0, esc: 1, rot: 0, opac: 1, mezcla: 'source-over', filtros: {} });
  if (tipo === 'video' || tipo === 'imagen') Object.assign(it, { ajuste: 'dentro', recorte: { i: 0, a: 0, d: 0, b: 0 }, mascara: { tipo: 'no', tam: 0.8, borde: 0, inv: false }, voltH: false, voltV: false, efectos: {}, aEntra: 'no', aSale: 'no', aDur: 0.5 });
  if (tipo === 'efecto') Object.assign(it, { efectos: {}, aEntra: 'no', aSale: 'no', aDur: 0.5 });
  if (tipo !== 'audio') it.aBucle = 'no';
  if (tipo === 'texto') Object.assign(it, {
    texto: 'Tu texto', fuente: 'Arial', tam: 90, negrita: true, cursiva: false, color: '#ffffff', alinear: 'center', ancho: 0.9,
    espaciado: 0, interlinea: 1.15, bordeColor: '#000000', bordeAncho: 8, sombra: 0, sombraColor: '#000000',
    caja: false, cajaColor: '#000000', cajaOpac: 0.6, cajaRadio: 18, cajaMargen: 22, aEntra: 'no', aSale: 'no', aDur: 0.4,
  });
  if (tipo === 'forma') Object.assign(it, { forma: 'rect', fw: 500, fh: 300, color: '#ff3030', relleno: true, bordeColor: '#ffffff', bordeAncho: 0, radio: 24, aEntra: 'no', aSale: 'no', aDur: 0.4 });
  return Object.assign(it, extra);
}
export function deMedio(m) {
  if (m.tipo === 'imagen') return crear('imagen', { medio: m.id, dur: 4 });
  return crear(m.tipo, { medio: m.id, dur: Math.max(0.1, m.dur) });
}
// pone un medio en la línea. t = null: el vídeo al final de la principal y lo demás en el cabezal
export function ponerMedio(m, t = null, pid = null) {
  const it = deMedio(m), pr = principal();
  if (m.tipo === 'video' && !S.p.formatoPuesto && m.w && m.h) ponerFormatoDe(m);
  const aPrincipal = it.tipo !== 'audio' && (pid ? pid === pr.id : t == null && (it.tipo === 'video' || !dePista(pr.id).length));
  if (aPrincipal) {
    it.pista = pr.id; it.pos = t == null ? dePista(pr.id).reduce((x, y) => Math.max(x, fin(y)), 0) : sitioPrincipal(t, it);
    if (!S.p.seguido && !libre(pr.id, it.pos, fin(it))) it.pista = buscarPista(it, it.pos);
  } else { it.pos = Math.max(0, t ?? S.t); it.pista = buscarPista(it, it.pos, pid); }
  S.p.items.push(it); empaquetar(); return it;
}
// al soltar en la principal "seguida": entra delante del clip cuyo centro queda a la derecha
export function sitioPrincipal(t, it) {
  if (!S.p.seguido) return Math.max(0, t);
  for (const x of dePista(principal().id)) if (x.id !== it.id && t < x.pos + x.dur / 2) return x.pos - 1e-4;
  return 1e9;
}
// el proyecto coge la forma del primer vídeo (horizontal, vertical o cuadrado)
export const FORMATOS = [[1920, 1080, '16:9', 'YouTube'], [1080, 1920, '9:16', 'TikTok · Shorts'], [1080, 1080, '1:1', 'Cuadrado'], [1080, 1350, '4:5', 'Instagram'], [1440, 1080, '4:3', 'Clásico'], [2560, 1080, '21:9', 'Cine']];
export function ponerFormatoDe(m) {
  const r = m.w / m.h, d = f => Math.abs(Math.log(f[0] / f[1] / r));
  const f = [...FORMATOS].sort((a, b) => d(a) - d(b))[0];
  S.p.w = f[0]; S.p.h = f[1]; if (m.fps > 40) S.p.fps = 60; S.p.formatoPuesto = true;
}

// ---------- valores animados (fotogramas clave): it.claves[prop] = [{ t, v, e }], t desde el principio del elemento ----------
export const CURVAS = {
  suave: x => x * x * (3 - 2 * x), lineal: x => x, entra: x => x * x * x, sale: x => 1 - (1 - x) ** 3, fija: () => 0,
  rebote: x => { const n = 7.5625, d = 2.75; return x < 1 / d ? n * x * x : x < 2 / d ? n * (x -= 1.5 / d) * x + .75 : x < 2.5 / d ? n * (x -= 2.25 / d) * x + .9375 : n * (x -= 2.625 / d) * x + .984375; },
};
export function valor(it, prop, tl) {
  const k = it.claves?.[prop]; if (!k || !k.length) return it[prop];
  if (tl <= k[0].t) return k[0].v;
  for (let i = 1; i < k.length; i++) if (tl < k[i].t) {
    const a = k[i - 1], b = k[i];
    return a.v + (b.v - a.v) * (CURVAS[a.e] || CURVAS.suave)((tl - a.t) / Math.max(1e-6, b.t - a.t));
  }
  return k[k.length - 1].v;
}
export const claveEn = (it, prop, tl) => it.claves?.[prop]?.find(k => Math.abs(k.t - tl) < 0.02);
export function ponerClave(it, prop, tl, v, e) {
  const l = (it.claves[prop] ??= []), ya = claveEn(it, prop, tl);
  if (ya) { ya.v = v; if (e) ya.e = e; } else { l.push({ t: lim(tl, 0, it.dur), v, e: e || 'suave' }); l.sort((a, b) => a.t - b.t); }
}
export function quitarClave(it, prop, tl) {
  const l = it.claves[prop], k = claveEn(it, prop, tl); if (!k) return;
  const v = k.v; l.splice(l.indexOf(k), 1); if (!l.length) { delete it.claves[prop]; it[prop] = v; }
}
// cambia una propiedad: si está animada, pone (o mueve) la clave del cabezal
export function ponerValor(it, prop, v) { if (it.claves?.[prop]?.length) ponerClave(it, prop, lim(S.t - it.pos, 0, it.dur), v); else it[prop] = v; }

// ---------- cortar, recortar, borrar, copiar ----------
function partirClaves(it, dt) {
  const a = {}, b = {};
  for (const [p, l] of Object.entries(it.claves || {})) {
    if (!l.length) continue;
    const v = valor(it, p, dt);
    a[p] = [...l.filter(k => k.t < dt - 0.02), { t: dt, v, e: 'suave' }];
    b[p] = [{ t: 0, v, e: l.filter(k => k.t <= dt).pop()?.e || 'suave' }, ...l.filter(k => k.t > dt + 0.02).map(k => ({ ...k, t: k.t - dt }))];
  }
  return [a, b];
}
export function cortarEn(it, t) {
  const dt = t - it.pos; if (dt < 0.03 || it.dur - dt < 0.03) return null;
  const b = structuredClone(it); b.id = uid(); delete b.entra;
  const [ka, kb] = partirClaves(it, dt);
  b.pos = t; b.dur = it.dur - dt; b.ini = it.ini + (esMedio(it) ? dt * it.vel : 0); b.claves = kb; b.fEntra = 0; if (it.pals) b.pals = it.pals.map(x => x - dt);
  it.dur = dt; it.claves = ka; it.fSale = 0;
  if (it.aSale) { it.aSale = 'no'; b.aEntra = 'no'; }
  S.p.items.push(b); return b;
}
// qué se corta: lo elegido que esté bajo el cabezal; si no, todo lo que haya debajo
export function bajoCabezal() {
  const d = x => S.t > x.pos + 0.02 && S.t < fin(x) - 0.02 && !pista(x.pista).bloqueada;
  const e = elegidos().filter(d); return e.length ? e : S.p.items.filter(d);
}
export function cortar() {
  const l = bajoCabezal(); if (!l.length) return 0;
  cambiar(() => { S.sel = new Set(l.map(x => cortarEn(x, S.t)).filter(Boolean).map(x => x.id)); });
  emite('sel'); return l.length;
}
// lo que va con un clip de la principal cuando se quita el rato q = [[a, b], ...]: textos, subtítulos, efectos, fotos y vídeos de encima que empiezan
// ahí y se quedarían sin más de la mitad, y los sonidos cortos que caben dentro. La música larga y las pistas con candado no se tocan
const suyo = (c, x) => x !== c && esMedio(x) && x.medio === c.medio && ['pos', 'dur', 'ini', 'vel'].every(k => Math.abs(x[k] - c[k]) < 0.02);   // su propio sonido, sacado a otra pista
const juntar = q => { const r = []; for (const [a, b] of [...q].sort((x, y) => x[0] - y[0])) { const u = r[r.length - 1]; if (u && a <= u[1] + 0.02) u[1] = Math.max(u[1], b); else r.push([a, b]); } return r; };
const sinRatos = q => t => t - q.reduce((s, [a, b]) => s + Math.max(0, Math.min(t, b) - a), 0);
function seVa(x, q) {
  const r = q.find(([a, b]) => x.pos >= a - 1e-3 && x.pos < b - 1e-3); if (!r) return false;
  return x.tipo === 'audio' ? fin(x) <= r[1] + 0.05 && x.dur < (r[1] - r[0]) * 0.6 : fin(x) - r[1] < Math.max(0.3, x.dur / 2);
}
const deEncima = () => S.p.items.filter(x => !pista(x.pista).principal && !pista(x.pista).bloqueada);
// los clips de la principal que se van a borrar, y lo que se irá con ellos
export function atados(l = elegidos()) {
  const cl = l.filter(x => pista(x.pista).principal && !pista(x.pista).bloqueada), q = juntar(cl.map(x => [x.pos, fin(x)]));
  return { q, van: cl.length ? deEncima().filter(x => !l.includes(x) && (cl.some(c => suyo(c, x)) || seVa(x, q))) : [] };
}
// lo que sigue se mueve con el vídeo al quitar el rato q
function correr(q, salvo) {
  const G = sinRatos(q), i0 = q[0][0];
  for (const x of deEncima()) if (!salvo.has(x)) { const f = fin(x); if (x.pos >= i0 - 1e-3) { const p = G(x.pos); if (!esMedio(x)) x.dur = Math.max(Math.min(x.dur, 0.6), G(f) - p); x.pos = p; } else if (!esMedio(x) && f > i0) x.dur = Math.max(0.1, G(f) - x.pos); }
  for (const m of S.p.marcas) m.t = G(m.t); if (S.p.rango) S.p.rango = { a: G(S.p.rango.a), b: G(S.p.rango.b) };
}
function recolocar(salvo) { for (const x of S.p.items) if (!salvo.has(x) && !(pista(x.pista).principal && S.p.seguido) && !libre(x.pista, x.pos, fin(x), new Set([x.id]))) x.pista = buscarPista(x, x.pos); }
// quita lo que queda a un lado del cabezal ('izq' o 'der')
export function recortar(lado) {
  let l = bajoCabezal(); if (!l.length) return 0;
  const t = S.t, pr = principal(), c = S.p.seguido && l.find(x => x.pista === pr.id);
  // en la principal: se quita ese rato del vídeo y lo de encima se corre con él. Sin nada elegido, la música no se corta
  if (c) {
    const q = [lado === 'izq' ? [c.pos, t] : [t, fin(c)]]; if (q[0][1] - q[0][0] < 0.03 || c.dur - (q[0][1] - q[0][0]) < 0.03) return 0;
    if (!S.sel.has(c.id)) l = [c]; const a = q[0][0], sel = new Set(S.sel);
    cambiar(() => {
      const van = deEncima().filter(x => !l.includes(x) && !suyo(c, x) && seVa(x, q)), mas = l.filter(x => x !== c && !suyo(c, x)); S.p.items = S.p.items.filter(x => !van.includes(x)); S.p.marcas = S.p.marcas.filter(m => m.t <= a + 0.01 || m.t >= q[0][1] - 0.01);
      for (const x of mas) { const b = cortarEn(x, t); if (!b) continue; if (lado === 'izq') { S.p.items.splice(S.p.items.indexOf(x), 1); b.id = x.id; } else S.p.items.splice(S.p.items.indexOf(b), 1); }
      quitarRatos(c, q); S.sel = sel; S.t = lado === 'izq' ? a : t;
    });
    emite('sel'); return l.length;
  }
  cambiar(() => {
    for (const x of l) {
      const b = cortarEn(x, t); if (!b) continue;
      if (lado === 'izq') { if (x.entra) b.entra = x.entra; S.p.items.splice(S.p.items.indexOf(x), 1); b.id = x.id; } else S.p.items.splice(S.p.items.indexOf(b), 1);
    }
  });

  emite('sel'); return l.length;
}
export function borrar(cerrarHueco = false) {
  const l = elegidos().filter(x => !pista(x.pista).bloqueada); if (!l.length) return 0;
  const { q, van } = atados(l); S.idos = van.length;
  cambiar(() => {
    if (q.length) {
      S.p.items = S.p.items.filter(x => !van.includes(x)); S.p.marcas = S.p.marcas.filter(m => !q.some(([a, b]) => m.t > a + 0.01 && m.t < b - 0.01));
      if (S.p.seguido || cerrarHueco) correr(q, new Set(l));
    }
    for (const x of l.sort((a, b) => b.pos - a.pos)) {
      S.p.items.splice(S.p.items.indexOf(x), 1);
      if (cerrarHueco) for (const y of S.p.items) if (y.pista === x.pista && y.pos >= x.pos) y.pos = Math.max(0, y.pos - x.dur);
    }
    if (q.length) recolocar(new Set());
    S.sel.clear();
  });
  emite('sel'); return l.length;
}
// conAtados (Ctrl+X): también lo que se irá con los clips, para que vuelva al pegar
export function copiar(conAtados = false) { const l = elegidos(); if (conAtados) l.push(...atados(l).van); if (l.length) S.copia = structuredClone(l); return l.length; }
export function pegar(t = S.t, l = S.copia) {
  if (!l?.length) return 0;
  const t0 = Math.min(...l.map(x => x.pos)), ids = [], enP = o => S.p.seguido && !!pista(o.pista)?.principal, clips = [], nuevos = new Set();
  cambiar(() => {
    let sig = t;
    // primero los clips de la principal (lo que venga detrás se corre con ellos) y luego lo de encima, cada cosa sobre su clip
    for (const o of [...l].sort((a, b) => enP(b) - enP(a) || a.pos - b.pos)) {
      if (o.medio && !medio(o.medio)) continue;
      const it = structuredClone(o), pr = pista(o.pista); it.id = uid(); it.pos = t + o.pos - t0; it.pista = null;
      if (enP(o)) {
        it.pos = sitioPrincipal(clips.length ? sig : it.pos, it); it.pista = pr.id; S.p.items.push(it); empaquetar(); sig = fin(it); clips.push([o, it]);
        for (const x of deEncima()) if (!nuevos.has(x) && x.pos >= it.pos - 1e-3 && !(x.tipo === 'audio' && x.pos < 0.05)) x.pos += it.dur; for (const m of S.p.marcas) if (m.t >= it.pos) m.t += it.dur;
      } else {
        const c = clips.find(([q]) => o.pos >= q.pos - 0.02 && o.pos < fin(q)); if (c) it.pos = Math.max(0, c[1].pos + o.pos - c[0].pos);
        it.pista = buscarPista(it, it.pos, pr?.id); S.p.items.push(it);
      }
      nuevos.add(it); ids.push(it.id);
    }
    empaquetar(); if (clips.length) recolocar(nuevos);
    S.sel = new Set(ids);
  });
  emite('sel'); return ids.length;
}
// quita de un clip los trozos q = [[a, b], ...] (segundos de la línea, en orden) y cierra los huecos. Si es de la principal, lo que va
// encima (textos, subtítulos, efectos, marcas) se mueve con él; la música que ya venía sonando de antes se queda como está
export function quitarTrozos(it, q) { const r = cambiar(() => quitarRatos(it, q)); emite('sel'); return r; }
function quitarRatos(it, q) {
  const pi = pista(it.pista), enP = pi.principal, G = sinRatos(q);
  // su propio sonido, sacado a otra pista: se corta igual
  const juntos = [it, ...S.p.items.filter(x => x !== it && enP && suyo(it, x) && !pista(x.pista).bloqueada)], mios = new Set();
    for (const c of juntos) {
      let k = c; const entra = c.entra, id = c.id, l = [];
      for (const [a, b] of q) {
        if (a > k.pos + 1e-3) { const n = cortarEn(k, a); if (!n) continue; l.push(k); k = n; }
        const n = cortarEn(k, b); S.p.items.splice(S.p.items.indexOf(k), 1); k = n; if (!k) break;
      }
      if (k) l.push(k); if (!l.length) continue; l[0].id = id; if (entra) l[0].entra = entra;
      l.forEach((x, i) => { if (i) x.fEntra = 0.01; if (i < l.length - 1) x.fSale = 0.01; mios.add(x); });   // sin chasquidos en los cortes
    }
    for (const x of S.p.items) {
      if (mios.has(x)) x.pos = G(x.pos); else if (x.pista === it.pista && !pi.bloqueada && x.pos >= it.pos - 1e-3) x.pos = G(x.pos);
    }
    if (enP) correr(q, mios); recolocar(mios);
    S.sel = new Set([...mios].map(x => x.id)); S.t = G(S.t);
}
// el trozo que se exporta (I = empieza aquí, O = acaba aquí). null = todo
export function rangoDe(p = S.p) { const r = p.rango; if (!r) return null; const a = lim(r.a, 0, total(p)), b = lim(r.b, 0, total(p)); return b - a >= 0.1 ? { a, b } : null; }
export function ponerRango(lado, t) { const r = rangoDe(); cambiar(() => { S.p.rango = lado === 'a' ? { a: t, b: r && r.b > t + 0.1 ? r.b : total() } : { a: r && r.a < t - 0.1 ? r.a : 0, b: t }; }); }
export function duplicar() { const l = elegidos(); return l.length ? pegar(Math.max(...l.map(fin)), structuredClone(l)) : 0; }
// la velocidad cambia lo que dura; las claves se reparten igual
export function ponerVel(it, v) {
  const k = it.vel / v; it.vel = v; it.dur *= k; it.fEntra = Math.min(it.fEntra, it.dur / 2); it.fSale = Math.min(it.fSale, it.dur / 2);
  for (const l of Object.values(it.claves)) for (const c of l) c.t *= k;
}
// el sonido de un vídeo pasa a su propia pista de audio (y el vídeo se queda mudo)
export function separarSonido(it) {
  return cambiar(() => {
    const a = crear('audio', { medio: it.medio, pos: it.pos, dur: it.dur, ini: it.ini, vel: it.vel, vol: it.vol, voz: it.voz, tono: it.tono, vozMod: it.vozMod, semis: it.semis, limpia: it.limpia, fEntra: it.fEntra, fSale: it.fSale });
    if (it.claves.vol) { a.claves.vol = it.claves.vol; delete it.claves.vol; }
    a.pista = buscarPista(a, a.pos); it.vol = 0; S.p.items.push(a); return a;
  });
}

// ---------- transiciones: it.entra = { tipo, dur } = cómo llega desde el clip pegado a su izquierda (o desde la nada) ----------
export function vecinoIzq(it, p = S.p) { return p.items.find(x => x.pista === it.pista && x.id !== it.id && Math.abs(x.pos + x.dur - it.pos) < 0.02) || null; }
// con vecino va a caballo del corte; sin vecino, al empezar el clip
export function ventana(it, p = S.p) {
  if (!it.entra || it.entra.tipo === 'no') return null;
  const v = vecinoIzq(it, p), d = Math.max(0.05, Math.min(it.entra.dur, (v ? Math.min(it.dur, v.dur) : it.dur) * 0.9));
  return v ? { a: it.pos - d / 2, b: it.pos + d / 2, vecino: v } : { a: it.pos, b: it.pos + d, vecino: null };
}
// todo lo que se ve o se oye en t, de abajo a arriba: [{ it, pi, tr }]. tr = { tipo, x (0..1), sale, solo } si está en una transición
export function activos(t, p = S.p) {
  const r = [];
  for (let i = p.pistas.length - 1; i >= 0; i--) {
    const pi = p.pistas[i], l = dePista(pi.id, p);
    for (const it of l) {
      const w = ventana(it, p), sig = l.find(x => x !== it && x.entra && Math.abs(x.pos - fin(it)) < 0.02), ws = sig && ventana(sig, p);
      const a = w ? w.a : it.pos, b = ws ? ws.b : fin(it);
      if (t < a - 1e-6 || t >= b - 1e-6) continue;
      let tr = null;
      if (ws && t >= ws.a) tr = { tipo: sig.entra.tipo, x: (t - ws.a) / (ws.b - ws.a), sale: true };
      else if (w && t < w.b) tr = { tipo: it.entra.tipo, x: (t - w.a) / (w.b - w.a), sale: false, solo: !w.vecino };
      r.push({ it, pi, tr });
    }
  }
  return r;
}
export const tiempoFuente = (it, t) => lim(it.ini + (t - it.pos) * it.vel, 0, Math.max(0, durMedio(it) - 0.02));
// el volumen en t: clave o fijo, con los fundidos y el cruce de las transiciones (la misma cuenta al oír y al exportar)
export function volumen(it, t, tr = null) {
  const tl = t - it.pos; let v = valor(it, 'vol', tl);
  if (it.fEntra > 0 && tl < it.fEntra) v *= lim(tl / it.fEntra, 0, 1);
  if (it.fSale > 0 && it.dur - tl < it.fSale) v *= lim((it.dur - tl) / it.fSale, 0, 1);
  if (tr) v *= tr.sale ? Math.cos(tr.x * Math.PI / 2) : Math.sin(tr.x * Math.PI / 2);
  return Math.max(0, v);
}

// ---------- subtítulos .srt / .vtt ----------
export function leerSrt(txt) {
  const r = [], s = x => x.trim().replace(',', '.').split(':').map(Number).reduce((a, b) => a * 60 + b, 0);
  for (const b of txt.replace(/\r/g, '').replace(/^\uFEFF/, '').split(/\n\s*\n/)) {
    const l = b.split('\n'), i = l.findIndex(x => x.includes('-->')); if (i < 0) continue;
    const [a, c] = l[i].split('-->').map(x => s(x.trim().split(/\s+/)[0]));
    const t = l.slice(i + 1).join('\n').replace(/<[^>]+>/g, '').replace(/\{[^}]*\}/g, '').trim();
    if (t && c > a) r.push({ a, b: c, t });
  }
  return r;
}
export function hacerSrt(p = S.p) {
  const f = s => { const ms = Math.round(s * 1000), d = x => String(Math.floor(x)).padStart(2, '0'); return `${d(ms / 3600000)}:${d(ms / 60000 % 60)}:${d(ms / 1000 % 60)},${String(ms % 1000).padStart(3, '0')}`; };
  return p.items.filter(x => x.tipo === 'texto' && x.subtitulo).sort((a, b) => a.pos - b.pos).map((x, i) => `${i + 1}\n${f(x.pos)} --> ${f(fin(x))}\n${x.texto}\n`).join('\n');
}
export function ponerSubtitulos(l, estilo = {}, clave = '') {
  return cambiar(() => {
    let pi = S.p.pistas.find(x => x.nombre === 'SUBTÍTULOS' && !x.bloqueada && l.every(s => libre(x.id, s.a, s.b))); if (!pi) { pi = nuevaPista('visual', 0); pi.nombre = 'SUBTÍTULOS'; }
    for (const s of l) S.p.items.push(crear('texto', { texto: s.t, pos: s.a, dur: s.b - s.a, pista: pi.id, subtitulo: true, ...(s.p ? { pals: s.p.map(x => x - s.a) } : {}), tam: Math.round(Math.min(S.p.w, S.p.h) * 0.055), y: Math.round(S.p.h * 0.36), ...estilo }));
    return pi;
  }, clave);
}
