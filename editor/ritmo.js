// EL RITMO DE UNA CANCIÓN (26/12/2026): encuentra los golpes, pone marcas en ellos y corta los clips de la principal para que cambien en el golpe.
// Trabaja con el volumen de los graves cada 20 ms (lo saca C#: HacerGolpes). Las cuentas están separadas de la pantalla para poder probarlas (window.ED.R).
import { S, cambiar, medio, fin, dePista, principal, pista, reloj, lim } from './nucleo.js';
import { pide, dir } from './motor.js';

export async function gravesDe(m) { await pide('golpes', { medio: m.id }); const r = await fetch(dir('gol', m.id)); if (!r.ok) throw new Error('no se ha podido leer el sonido'); return new Uint8Array(await r.arrayBuffer()); }

// g = [volumen de los graves, volumen de todo], uno detrás de otro. Devuelve { bpm, t: [segundos], uno: qué golpe empieza el compás, claro: si el ritmo se nota }
export function golpes(todo) {
  const n = todo.length >> 1, s = new Float32Array(n); if (n < 200) return { claro: false, t: [] };
  for (const [d, peso] of [[0, 1], [n, 0.5]]) for (let i = 2; i < n; i++) { const a = todo[d + i], b = (todo[d + i - 1] + todo[d + i - 2]) / 2; if (a > 45 && a > b) s[i] += Math.min(25, a - b) * peso; }   // solo lo que sube de golpe
  const o = new Float32Array(n); let media = 0; for (let i = 1; i < n - 1; i++) { o[i] = s[i] + 0.5 * (s[i - 1] + s[i + 1]); media += o[i]; } media /= n; if (media < 0.02) return { claro: false, t: [] };
  // un peine de golpes iguales: el tempo y el sitio donde más subidones pilla
  const nota = (paso, fase, a, b) => { let t = 0, k = 0; for (let x = a + fase; x < b - 1; x += paso) { const i = x | 0, f = x - i; t += o[i] * (1 - f) + o[i + 1] * f; k++; } return k ? t / k : 0; };
  const mejorDe = (desde, hasta, salto, a, b, fs) => { let m = { v: -1 }; for (let bpm = desde; bpm <= hasta; bpm += salto) { const p = 3000 / bpm, gusto = Math.exp(-((Math.log2(bpm / 122)) ** 2) * 0.55); for (let f = 0; f < p; f += fs) { const v = nota(p, f, a, b) * gusto; if (v > m.v) m = { v, bpm, fase: f, p }; } } return m; };
  const L = Math.min(n, 1500), a0 = Math.max(0, Math.min(n - L, Math.floor(n * 0.3))), g = mejorDe(70, 185, 0.4, a0, a0 + L, 1);   // 30 s de por en medio (el principio suele ser flojo)
  const f = mejorDe(g.bpm - 0.5, g.bpm + 0.5, 0.05, a0, Math.min(n, a0 + 3000), 0.5), claro = f.v / Math.exp(-((Math.log2(f.bpm / 122)) ** 2) * 0.55) > media * 2.2;
  // de ahí hacia los dos lados, corrigiendo un poco en cada golpe: así aguanta canciones que no van clavadas
  const t = []; const sigue = (x, d) => { const l = []; let p = f.p; for (; x > -1 && x < n - 1;) { let mj = x, v = 0; const r = p * 0.12; for (let q = -r; q <= r; q += 0.5) { const i = Math.round(x + q); if (i < 1 || i >= n - 1) continue; const w = o[i] * (1 - Math.abs(q) / (r * 1.6)); if (w > v) { v = w; mj = x + q; } } if (v > media * 2) x += (mj - x) * 0.35; l.push(x); x += d * p; } return l; };
  const c = a0 + f.fase; t.push(...sigue(c - f.p, -1).reverse(), ...sigue(c, 1)); const seg = t.filter(x => x >= 0).map(x => (x - 0.5) / 50).map(x => Math.max(0, x));
  // el «uno»: el golpe de cada cuatro que más pega
  const su = [0, 0, 0, 0]; seg.forEach((x, i) => { const k = Math.round(x * 50 + 0.5); su[i % 4] += o[Math.min(n - 1, k)] || 0; }); return { bpm: seg.length > 2 ? Math.round(600 * (seg.length - 1) / (seg.at(-1) - seg[0])) / 10 : f.bpm, t: seg, uno: su.indexOf(Math.max(...su)), claro };
}
// los golpes del archivo, puestos en la línea de tiempo del clip, de N en N
export function enLinea(it, r, cada = 1) { return r.t.filter((x, i) => (i - r.uno + 4000) % cada === 0).map(x => it.pos + (x - it.ini) / it.vel).filter(x => x >= it.pos - 1e-3 && x <= fin(it) + 1e-3); }
// corta (o estira, si es una foto) cada clip de la principal para que acabe en un golpe. Nunca alarga un vídeo más de lo que tiene. Devuelve cuántos ha tocado
export function alRitmo(l, gs, fps = S.p.fps) {
  let t = l.length ? l[0].pos : 0, j = 0, n = 0; const cu = x => Math.round(x * fps) / fps;
  for (const it of l) {
    while (j < gs.length && gs[j] <= t + 0.15) j++; if (j >= gs.length) { it.pos = t; t += it.dur; continue; }
    let d = cu(gs[j]) - t; const tope = it.tipo === 'imagen' ? Infinity : it.dur; if (d > tope + 1e-3) { it.pos = t; t += it.dur; continue; }   // el clip es más corto que un golpe: se queda como está
    it.pos = t; if (Math.abs(it.dur - d) > 1e-3) n++; it.dur = d; if (it.fEntra + it.fSale > d) it.fEntra = it.fSale = 0; for (const k of Object.keys(it.claves || {})) it.claves[k] = it.claves[k].filter(c => (c.t ?? 0) <= d); t += d;
  }
  return n;
}

export function montarRitmo({ h, boton, aviso, cajon, cerrarCajon, propiedades }) {
  let cada = 4;
  async function ver(it) {
    if (!it || !medio(it.medio)?.audio) return aviso('Elige primero la canción en la línea.', true); cajon('Al ritmo de la música', [h('p.nota', {}, 'Escuchando la canción…')]); let r; try { r = golpes(await gravesDe(medio(it.medio))); } catch (e) { cerrarCajon(); return aviso(e.message, true); }
    if (!r.t.length || !r.claro) { cerrarCajon(); return aviso('No encuentro un ritmo claro en ese sonido. Va mejor con música con batería.', true); }
    const txt = h('p', {}), gr = h('div.grupo', {}), pr = principal(), clips = () => dePista(pr.id).filter(x => x.id !== it.id), ya = () => S.p.marcas.filter(m => m.ritmo).length;
    const re = () => { gr.replaceChildren(...[[1, 'CADA GOLPE', 'Muy rápido'], [2, 'CADA 2', ''], [4, 'CADA 4', 'Un compás: lo normal'], [8, 'CADA 8', 'Tranquilo']].map(([v, t, x]) => h('button' + (cada === v ? '.si' : ''), { title: x, onclick: () => { cada = v; re(); } }, t))); const g = enLinea(it, r, cada); txt.textContent = `Va a ${Math.round(r.bpm)} golpes por minuto. Salen ${g.length} cortes, uno cada ${(60 / r.bpm * cada / it.vel).toFixed(1).replace('.', ',')} s.`; };
    const marcas = () => { const g = enLinea(it, r, cada); cambiar(() => { S.p.marcas = S.p.marcas.filter(m => !m.ritmo); for (const t of g) if (!S.p.marcas.some(m => Math.abs(m.t - t) < 0.01)) S.p.marcas.push({ t, nota: '', ritmo: true }); S.p.marcas.sort((a, b) => a.t - b.t); }); cerrarCajon(); aviso(`${g.length} marcas puestas en el ritmo. Al mover o recortar un clip, se pega a ellas.`); };
    const cortar = () => { if (pr.bloqueada) return aviso('La pista principal tiene el candado puesto.', true); const l = clips(); if (!l.length) return aviso('No hay clips en la pista principal.', true); let n = 0; cambiar(() => { n = alRitmo(l, enLinea(it, r, cada)); }); cerrarCajon(); propiedades(); aviso(n ? `${n} clips cambian ahora con la música. Con Ctrl+Z vuelve.` : 'Los clips son más cortos que el ritmo: prueba con «cada golpe».'); };
    const quita = boton('QUITAR LAS MARCAS', () => { cambiar(() => { S.p.marcas = S.p.marcas.filter(m => !m.ritmo); }); cerrarCajon(); aviso('Quitadas.'); });
    re(); cajon('Al ritmo de la música', [txt, gr, h('p.nota', {}, 'CORTAR LOS CLIPS: cada vídeo o foto de la pista principal se acorta para que el siguiente entre en el golpe. Las fotos también se alargan.'), h('p.nota', {}, 'PONER MARCAS: no toca tus clips, solo te enseña dónde van los golpes.')], [ya() ? quita : boton('CANCELAR', cerrarCajon), boton('PONER MARCAS', marcas), boton('✂ CORTAR LOS CLIPS', cortar, 'fuerte')]);
  }
  return { ver };
}
