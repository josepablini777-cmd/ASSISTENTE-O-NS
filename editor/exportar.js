// EXPORTAR: el mismo pintor de la vista previa, fotograma a fotograma, a la resolución elegida.
// Los fotogramas de los vídeos se leen exactos con mediabunny (WebCodecs, con la gráfica) y se codifican en H.264; el MP4 sin sonido
// se manda a trozos a c00lgui, que mezcla el sonido con ffmpeg (los mismos volúmenes y fundidos) y lo junta todo.
import { Input, ALL_FORMATS, UrlSource, CanvasSink, Output, Mp4OutputFormat, StreamTarget, CanvasSource, canEncodeVideo } from './lib/mediabunny.min.mjs';
import { S, lim, activos, tiempoFuente, medio, total, ventana, fin, volumen, valor, durMedio, pista } from './nucleo.js';
import { pintar } from './pintor.js';
import { filtroVoz } from './voces.js';
import { pide, urlDe, puerta, imagenLista, CLAVE, procesar, procListo, procDe } from './motor.js';

export const CALIDADES = [['baja', 'Baja (pesa poco)', 0.05], ['media', 'Media', 0.09], ['alta', 'Alta', 0.15], ['maxima', 'Máxima', 0.26]];
export const tamanos = p => { const c = Math.min(p.w, p.h); return [480, 720, 1080, 1440, 2160].map(n => { const k = n / c; return { n, w: Math.round(p.w * k / 2) * 2, h: Math.round(p.h * k / 2) * 2 }; }); };
export const bitsDe = (o, w, h) => Math.round(w * h * o.fps * (CALIDADES.find(c => c[0] === o.calidad) || CALIDADES[2])[2]);
// QUE QUEPA EN mb: reparte los bits entre imagen y sonido y, si no llegan, baja el tamaño y los fotogramas antes que dejarlo hecho un puzle
export function planCabe(p, T, mb, alto = 1080, fps = p.fps) {
  const bytes = mb * 1e6, tasa = bytes * 0.975 * 8 / T, ba = tasa > 1.5e6 ? 160000 : tasa > 5e5 ? 128000 : tasa > 2.5e5 ? 80000 : 48000, bv = tasa - ba, c = Math.min(p.w, p.h);
  const ts = [240, 360, ...tamanos(p).map(x => x.n)].filter(n => n <= alto).reverse().map(n => ({ n, w: Math.round(p.w * n / c / 2) * 2, h: Math.round(p.h * n / c / 2) * 2 })), fs = fps > 30 ? [fps, 30] : [fps];
  let r = null; for (const t of ts) for (const f of fs) if (!r && bv / (t.w * t.h * f) >= 0.045) r = { ...t, fps: f };
  r ??= { ...ts.at(-1), fps: Math.min(30, fps) }; const bpp = bv / (r.w * r.h * r.fps);
  return { ...r, bytes, bv: Math.round(Math.min(bv, r.w * r.h * r.fps * 0.3)), ba, nota: bv < 30000 ? 'no' : bpp < 0.045 ? 'mal' : r.n >= 720 || r.n >= alto ? 'bien' : 'regular' };
}
let corta = false;
export const cancelar = () => { corta = true; pide('expCancelar').catch(() => { }); };

// los fotogramas de un elemento, en orden: se le dicen de antemano todos los instantes que va a hacer falta
export class Lector {
  constructor(it, tiempos, w) { Object.assign(this, { it, tiempos, w }); }
  async abrir() {
    const m = medio(this.it.medio);
    this.inp = new Input({ formats: ALL_FORMATS, source: new UrlSource(new URL(puerta(urlDe(m)), location.href)) });
    const v = await this.inp.getPrimaryVideoTrack(); if (!v || !(await v.canDecode())) throw new Error(`no se puede leer «${m.nombre}»`);
    const ini = await v.getFirstTimestamp(); this.dw = await v.getDisplayWidth(); this.dh = await v.getDisplayHeight();
    // no hace falta decodificar a 4K lo que se va a ver pequeño
    const k = Math.min(1, this.w / Math.min(this.dw, this.dh)), op = { poolSize: 5, alpha: true }; if (k < 0.75) op.width = Math.round(this.dw * k / 2) * 2;
    this.gen = new CanvasSink(v, op).canvasesAtTimestamps(this.tiempos.map(t => Math.max(ini, t)));
  }
  async sig() { if (!this.gen) await this.abrir(); const r = await this.gen.next(); if (r.value) this.ult = r.value.canvas; return this.ult; }
  async cerrar() { try { await this.gen?.return(); } catch { } try { this.inp?.dispose(); } catch { } }
}

// o: { formato: 'mp4'|'mp3'|'gif'|'wav', w, h, fps, calidad, carpeta, nombre, a, b (solo ese trozo), plan (de planCabe) }, avisa(pct, txt)
export async function exportar(o, avisa) {
  corta = false; const p = structuredClone(S.p), A = lim(o.a ?? 0, 0, total(p)), T = lim(o.b ?? Infinity, A, total(p)) - A; if (T < 0.05) throw new Error('la línea de tiempo está vacía');
  p.items = p.items.filter(i => i.pos < A + T + 4 && fin(i) > A - 4);   // solo lo que hace falta (4 s de más por las transiciones)
  const soloAudio = o.formato === 'mp3' || o.formato === 'wav', falta = p.items.find(i => i.medio && (medio(i.medio)?.falta || medio(i.medio)?.roto || medio(i.medio)?.preparando));
  if (falta) throw new Error(`falta o se está preparando «${medio(falta.medio)?.nombre}»`);
  // las voces y la limpieza con IA: que estén todas hechas (si ya lo están, no tarda nada)
  if (p.items.some(i => procDe(i) && !procListo(i))) { avisa(0, 'preparando las voces…'); await Promise.all(p.items.map(i => procesar(i))); }
  const dest = await pide('expEmpezar', { nombre: o.nombre || p.nombre, carpeta: o.carpeta || '', ext: o.formato }), lect = new Map(); let out = null;
  try {
    if (!soloAudio) {
      const N = Math.max(1, Math.round(T * o.fps)), k = o.w / p.w, tiempo = i => A + i / o.fps + 1e-5;
      // 1) qué fotogramas hacen falta de cada vídeo
      const usos = new Map();
      for (let i = 0; i < N; i++) for (const a of activos(tiempo(i), p)) if (a.it.tipo === 'video' && !a.pi.oculta) { if (!usos.has(a.it.id)) usos.set(a.it.id, { it: a.it, t: [], ult: i }); const u = usos.get(a.it.id); u.t.push(tiempoFuente(a.it, tiempo(i))); u.ult = i; }
      for (const [id, u] of usos) { const e = Math.max(u.it.esc, ...(u.it.claves.esc || []).map(c => c.v), 1); lect.set(id, Object.assign(new Lector(u.it, u.t, Math.min(o.w, o.h) * e * 1.6), { ult: u.ult })); }
      const fotos = new Map(); for (const it of p.items) if (it.tipo === 'imagen' && !fotos.has(it.medio)) fotos.set(it.medio, await imagenLista(medio(it.medio)));
      // 2) codificar
      const lienzo = new OffscreenCanvas(o.w, o.h), c = lienzo.getContext('2d', { alpha: false }), bitrate = o.plan ? Math.round(o.w * o.h * o.fps * 0.3) : bitsDe(o, o.w, o.h);
      const gpu = await canEncodeVideo('avc', { width: o.w, height: o.h, bitrate, hardwareAcceleration: 'prefer-hardware' }).catch(() => false);
      out = new Output({
        format: new Mp4OutputFormat({ fastStart: false }),
        target: new StreamTarget(new WritableStream({ write: async x => { const r = await fetch(`/${CLAVE}/trozo?pos=${x.position}`, { method: 'POST', body: x.data }); if (!r.ok) throw new Error('no se pudo guardar el vídeo (¿disco lleno?)'); } }), { chunked: true, chunkSize: 4 << 20 }),
      });
      const fte = new CanvasSource(lienzo, { codec: 'avc', bitrate, keyFrameInterval: 2, latencyMode: 'quality', hardwareAcceleration: gpu ? 'prefer-hardware' : 'no-preference' });
      out.addVideoTrack(fte, { frameRate: o.fps }); await out.start();
      const ini = performance.now(); let visto = 0;
      for (let i = 0; i < N; i++) {
        if (corta) throw new Error('cancelado');
        const t = tiempo(i), act = activos(t, p).filter(a => a.it.tipo === 'video' && !a.pi.oculta), cua = new Map();
        await Promise.all(act.map(async a => { const l = lect.get(a.it.id), img = await l.sig(); if (img) cua.set(a.it.id, { img, w: img.width, h: img.height }); }));
        pintar(c, p, t, it => { if (it.tipo === 'video') return cua.get(it.id) || null; const b = fotos.get(it.medio); return b && { img: b, w: b.width, h: b.height }; }, k);
        await fte.add(i / o.fps, 1 / o.fps);
        for (const [id, l] of lect) if (l.ult === i) { await l.cerrar(); lect.delete(id); }
        const ya = performance.now(); if (ya - visto > 200) { visto = ya; const q = (i + 1) / N; avisa(q * 0.95, `fotograma ${i + 1} de ${N}`, (ya - ini) / q * (1 - q) / 1000); }
      }
      await out.finalize(); out = null;
    }
    if (corta) throw new Error('cancelado');
    // 3) el sonido y el archivo final, con ffmpeg
    avisa(0.96, 'mezclando el sonido…');
    const r = await pide('expFin', { ...mezcla(p, T, A), dur: T, ext: o.formato, fps: o.fps, w: o.w, ...(o.plan ? { cabe: o.plan.bytes, bv: o.plan.bv, ba: o.plan.ba } : {}) }); avisa(1, 'hecho'); return r;
  } catch (e) {
    try { await out?.cancel(); } catch { } await pide('expCancelar').catch(() => { });
    throw corta ? new Error('cancelado') : e;
  } finally { for (const l of lect.values()) await l.cerrar(); }
}

// el filtro de ffmpeg con la mezcla: las mismas cuentas de volumen que la vista previa. dest[i] = qué archivo es la entrada i
export function mezcla(p = S.p, T = total(p), A = 0) {
  const ent = [], f = [], n3 = x => x.toFixed(4); let n = 0, ordenes = [];
  for (const it of p.items) {
    if (it.tipo !== 'video' && it.tipo !== 'audio') continue;
    const m = medio(it.medio), pi = p.pistas.find(x => x.id === it.pista); if (!m?.audio || pi.muda || (it.vol <= 0 && !it.claves.vol)) continue;
    const w = ventana(it, p), sig = p.items.find(x => x !== it && x.pista === it.pista && x.entra && Math.abs(x.pos - fin(it)) < 0.02), ws = sig && ventana(sig, p);
    let a = w ? w.a : it.pos, b = ws ? ws.b : fin(it);
    a = Math.max(a, it.pos - it.ini / it.vel, 0); if (b <= A || a >= A + T) continue; b = Math.min(b, it.pos + (durMedio(it) - it.ini) / it.vel); if (b - a < 0.01) continue;
    const i0 = it.ini + (a - it.pos) * it.vel, i1 = it.ini + (b - it.pos) * it.vel, d = b - a;
    const pr = procListo(it);
    ent.push({ medio: m.id, voz: it.voz !== 'normal' && m.separado ? it.voz : '', pr: pr ? pr.clave : '' });
    let s = `[ENT${ent.length - 1}:a:0]atrim=start=${n3(i0)}:end=${n3(i1)},asetpts=PTS-STARTPTS,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo`;
    if (Math.abs(it.vel - 1) > 1e-4) { if (it.tono) { let v = it.vel; while (v < 0.5) { s += ',atempo=0.5'; v /= 0.5; } s += `,atempo=${v.toFixed(5)}`; } else s += `,asetrate=${Math.round(48000 * it.vel)},aresample=48000`; }
    if (!pr) s += filtroVoz(it, 48000, false, n);
    if (it.claves.vol?.length) {
      // volumen animado: una orden cada 10 ms
      const nom = `volume@v${n}`, l = []; let ant = -1;
      for (let t = 0; t <= d; t += 0.01) { const tt = a + t, tr = w && tt < w.b ? { x: (tt - w.a) / (w.b - w.a), sale: false } : ws && tt >= ws.a ? { x: (tt - ws.a) / (ws.b - ws.a), sale: true } : null, v = volumen(it, tt, tr); if (Math.abs(v - ant) > 0.002) { l.push(`${t.toFixed(3)} ${nom} volume ${v.toFixed(4)};`); ant = v; } }
      ordenes.push(l.join('\n')); s += `,asetnsamples=n=480:p=0,asendcmd=f=ORDENES${ordenes.length - 1},${nom}=volume=${n3(volumen(it, a))}`;
    } else {
      if (Math.abs(it.vol - 1) > 1e-4) s += `,volume=${n3(it.vol)}`;
      if (it.fEntra > 0) s += `,afade=t=in:st=${n3(Math.max(0, it.pos - a))}:d=${n3(it.fEntra)}:curve=tri`;
      if (it.fSale > 0) s += `,afade=t=out:st=${n3(Math.max(0, fin(it) - it.fSale - a))}:d=${n3(it.fSale)}:curve=tri`;
      if (w) s += `,afade=t=in:st=0:d=${n3(Math.max(0.01, w.b - a))}:curve=qsin`;
      if (ws) s += `,afade=t=out:st=${n3(Math.max(0, ws.a - a))}:d=${n3(Math.max(0.01, b - ws.a))}:curve=qsin`;
    }
    f.push(`${s},adelay=${Math.round(a * 1000)}:all=1[s${n}]`); n++;
  }
  f.push(n ? `${Array.from({ length: n }, (_, i) => `[s${i}]`).join('')}amix=inputs=${n}:duration=longest:normalize=0,alimiter=limit=0.98:level=0,apad,atrim=${A ? `start=${n3(A)}:` : ''}end=${n3(A + T)}${A ? ',asetpts=PTS-STARTPTS' : ''}[a]` : `anullsrc=r=48000:cl=stereo,atrim=end=${n3(T)}[a]`);
  return { entradas: ent, filtro: f.join(';\n'), ordenes };
}
