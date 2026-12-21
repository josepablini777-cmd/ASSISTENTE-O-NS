// CAMBIAR LA VOZ: cada voz es una lista de pasos. Cada paso se hace dos veces, con las mismas cuentas:
// en la vista previa (Web Audio, cadena()) y al exportar (filtros de ffmpeg, filtroVoz()). Así suena igual.
// it.vozMod = id de la voz ('no' = ninguna), it.semis = tono extra en semitonos (-12..12).
// Los clips con voz o con «Mejorar voz» se pasan además por ffmpeg una vez (motor.js, procesar): ahí el tono va con
// rubberband (mucho más limpio) y ['tono', k, f] mueve también los formantes (el «tamaño» de la garganta) × f:
// f = 1 → la misma persona con otro tono; sin f → como una cinta acelerada (ardilla, monstruo…).
// Pasos: ['tono', k(, f)] · ['hp'|'lp', hz] · ['bp', hz, q] · ['pico', hz, q, dB] · ['graves'|'agudos', hz, dB] · ['eco', entra, sale, [[ms, cuánto]...]]
//        ['anillo', hz, mezcla] · ['tremolo', hz, hondo] · ['vibrato', hz, hondo 0..1] · ['dist', k] · ['bits', bits, repite] · ['ruido', cuánto]
//        ['coro', entra, sale, [[ms, cuánto, hz, vaivén 0..1]...]] (cada voz = retraso + vibrato) · ['gan', x]
const V = (id, n, e, c, f) => ({ id, n, e, c, f });
export const CATS_VOZ = [['personas', 'PERSONAS'], ['tono', 'TONO'], ['monstruos', 'MONSTRUOS'], ['robots', 'ROBOTS'], ['aparatos', 'APARATOS'], ['lugares', 'LUGARES'], ['raros', 'RAROS']];
export const VOCES = [
  V('chica', 'Chico → chica', '👩', 'personas', [['tono', 1.55, 1.17], ['hp', 120], ['pico', 3200, 1, 2]]),
  V('chico', 'Chica → chico', '👨', 'personas', [['tono', 0.66, 0.86], ['graves', 160, 2]]),
  V('nina', 'Niño pequeño', '👧', 'personas', [['tono', 1.7, 1.25], ['hp', 200]]),
  V('adolescente', 'Adolescente', '🧑', 'personas', [['tono', 1.2, 1.06]]),
  V('anciano', 'Anciano', '🧓', 'personas', [['tono', 0.9, 0.97], ['vibrato', 5.5, 0.35], ['tremolo', 5.5, 0.15], ['hp', 150], ['lp', 6000]]),
  V('anime', 'Anime', '🌸', 'personas', [['tono', 1.4, 1.12], ['pico', 3500, 1, 3]]),
  V('narrador', 'Narrador épico', '📖', 'personas', [['tono', 0.84, 0.95], ['graves', 120, 4], ['pico', 3000, 1, 2], ['eco', 1, 0.9, [[40, 0.15], [90, 0.1]]]]),
  V('grandullon', 'Grandullón', '🦍', 'personas', [['tono', 0.75, 0.82], ['graves', 150, 3]]),
  V('enano', 'Enanito', '🧝', 'personas', [['tono', 1.3, 1.3]]),
  V('tono1', 'Mismo, más agudo', '🔼', 'personas', [['tono', 1.19, 1]]),
  V('tono2', 'Mismo, más grave', '🔽', 'personas', [['tono', 0.84, 1]]),
  V('ardilla', 'Ardilla', '🐿️', 'tono', [['tono', 1.9]]),
  V('nino', 'Niño', '🧒', 'tono', [['tono', 1.4], ['hp', 180]]),
  V('helio', 'Globo de helio', '🎈', 'tono', [['tono', 1.65], ['pico', 2500, 1, 4], ['gan', 0.85]]),
  V('mosquito', 'Mosquito', '🦟', 'tono', [['tono', 2.3], ['hp', 900], ['vibrato', 9, 0.6], ['gan', 1.4]]),
  V('pato', 'Pato', '🦆', 'tono', [['tono', 1.3], ['bp', 1400, 2], ['dist', 2], ['gan', 1.6]]),
  V('agudo', 'Más aguda', '⬆️', 'tono', [['tono', 1.2]]),
  V('grave', 'Más grave', '⬇️', 'tono', [['tono', 0.82]]),
  V('gigante', 'Gigante', '🗿', 'tono', [['tono', 0.62], ['graves', 180, 6], ['gan', 0.7]]),
  V('ogro', 'Ogro', '🧌', 'tono', [['tono', 0.7], ['graves', 220, 4], ['dist', 1.6], ['gan', 0.75]]),

  V('monstruo', 'Monstruo', '👾', 'monstruos', [['tono', 0.6], ['dist', 2.5], ['graves', 150, 5], ['gan', 0.6]]),
  V('demonio', 'Demonio', '😈', 'monstruos', [['tono', 0.55], ['dist', 2], ['eco', 1, 0.75, [[35, 0.5], [70, 0.3]]], ['gan', 0.75]]),
  V('zombi', 'Zombi', '🧟', 'monstruos', [['tono', 0.75], ['dist', 3], ['lp', 2200], ['tremolo', 5, 0.4], ['gan', 0.8]]),
  V('fantasma', 'Fantasma', '👻', 'monstruos', [['tono', 0.92], ['hp', 300], ['eco', 0.7, 0.8, [[180, 0.5], [360, 0.35], [540, 0.2]]], ['tremolo', 1.5, 0.4]]),
  V('villano', 'Villano espacial', '🦹', 'monstruos', [['tono', 0.8], ['dist', 1.8], ['graves', 120, 6], ['eco', 1, 0.85, [[12, 0.35]]], ['gan', 0.6]]),
  V('bruja', 'Bruja', '🧙', 'monstruos', [['tono', 1.25], ['vibrato', 7, 0.8], ['pico', 3000, 1.2, 5], ['gan', 0.8]]),
  V('alien', 'Alien', '👽', 'monstruos', [['tono', 1.15], ['anillo', 350, 0.6], ['vibrato', 6, 0.5]]),
  V('marciano', 'Marciano', '🛸', 'monstruos', [['tono', 1.45], ['tremolo', 28, 0.7], ['gan', 1.2]]),
  V('bestia', 'Bestia', '🐺', 'monstruos', [['tono', 0.68], ['dist', 4], ['lp', 3000], ['tremolo', 30, 0.25], ['gan', 0.55]]),

  V('robot', 'Robot', '🤖', 'robots', [['anillo', 55, 0.75], ['eco', 1, 0.8, [[9, 0.5]]]]),
  V('malvado', 'Robot malvado', '🦾', 'robots', [['anillo', 32, 1], ['dist', 2], ['gan', 1.1]]),
  V('androide', 'Androide', '📟', 'robots', [['tono', 0.92], ['anillo', 110, 0.45], ['bits', 7, 2]]),
  V('metalico', 'Metálico', '🔩', 'robots', [['eco', 0.7, 0.8, [[4, 0.6], [8, 0.5], [12, 0.4], [16, 0.3]]], ['gan', 0.75]]),
  V('retro', 'Videojuego 8 bits', '🕹️', 'robots', [['bits', 5, 6]]),
  V('ordenador', 'Ordenador viejo', '💾', 'robots', [['bits', 4, 3], ['bp', 1500, 0.7], ['gan', 1.5]]),
  V('cyborg', 'Cyborg', '⚙️', 'robots', [['tono', 0.85], ['coro', 1, 0.7, [[6, 0.6, 0.5, 0.6]]], ['anillo', 80, 0.4]]),
  V('sintetico', 'Voz sintética', '🎛️', 'robots', [['anillo', 150, 0.5], ['bits', 8, 1], ['eco', 1, 0.8, [[5, 0.45], [10, 0.3]]]]),

  V('telefono', 'Teléfono', '☎️', 'aparatos', [['hp', 420], ['lp', 3200], ['dist', 1.6], ['gan', 1.3]]),
  V('llamada', 'Llamada mala', '📱', 'aparatos', [['hp', 500], ['lp', 2800], ['bits', 6, 4], ['tremolo', 9, 0.3], ['gan', 1.4]]),
  V('radio', 'Radio antigua', '📻', 'aparatos', [['hp', 550], ['lp', 3800], ['dist', 2], ['ruido', 0.015], ['gan', 1.2]]),
  V('walkie', 'Walkie-talkie', '📡', 'aparatos', [['hp', 700], ['lp', 2600], ['dist', 4], ['ruido', 0.03], ['gan', 1.1]]),
  V('megafono', 'Megáfono', '📢', 'aparatos', [['hp', 800], ['lp', 4500], ['pico', 2000, 1, 8], ['dist', 3], ['gan', 0.9]]),
  V('altavoz', 'Altavoz roto', '🔈', 'aparatos', [['dist', 9], ['hp', 300], ['bits', 6, 1], ['gan', 0.7]]),
  V('gramofono', 'Gramófono', '🎶', 'aparatos', [['hp', 350], ['lp', 3000], ['pico', 1200, 1.2, 6], ['ruido', 0.02], ['gan', 0.9]]),
  V('astronauta', 'Astronauta', '🧑‍🚀', 'aparatos', [['hp', 300], ['lp', 3500], ['eco', 1, 0.85, [[7, 0.4]]], ['ruido', 0.008], ['gan', 1.1]]),
  V('locutor', 'Locutor de radio', '🎤', 'aparatos', [['graves', 140, 6], ['pico', 3200, 1, 3], ['dist', 1.2], ['gan', 0.75]]),
  V('juguete', 'Juguete', '🧸', 'aparatos', [['tono', 1.35], ['hp', 900], ['lp', 3500], ['bits', 6, 2], ['gan', 1.6]]),

  V('cueva', 'Cueva', '🕳️', 'lugares', [['eco', 1, 0.7, [[110, 0.55], [230, 0.38], [390, 0.25], [560, 0.15]]]]),
  V('catedral', 'Catedral', '⛪', 'lugares', [['lp', 5000], ['eco', 0.8, 0.6, [[47, 0.5], [89, 0.45], [131, 0.4], [197, 0.33], [263, 0.27], [349, 0.21], [461, 0.15], [613, 0.1]]]]),
  V('estadio', 'Estadio', '🏟️', 'lugares', [['hp', 200], ['eco', 1, 0.7, [[280, 0.5], [560, 0.3], [840, 0.15]]]]),
  V('bano', 'Cuarto de baño', '🚿', 'lugares', [['eco', 1, 0.75, [[19, 0.5], [31, 0.45], [47, 0.35], [71, 0.25]]]]),
  V('montana', 'Eco de montaña', '🏔️', 'lugares', [['eco', 1, 0.75, [[420, 0.5], [840, 0.28], [1260, 0.14]]]]),
  V('tunel', 'Túnel', '🚇', 'lugares', [['lp', 2500], ['eco', 1, 0.7, [[60, 0.55], [120, 0.4], [180, 0.28], [240, 0.18]]]]),
  V('agua', 'Bajo el agua', '🌊', 'lugares', [['tono', 0.95], ['lp', 550], ['vibrato', 1.2, 1], ['gan', 1.5]]),
  V('armario', 'Dentro del armario', '🚪', 'lugares', [['lp', 1100], ['eco', 1, 0.85, [[6, 0.4], [11, 0.3]]], ['gan', 1.2]]),
  V('vecino', 'En la otra habitación', '🧱', 'lugares', [['lp', 650], ['gan', 0.7], ['eco', 1, 0.9, [[25, 0.3]]]]),

  V('coro', 'Coro', '👥', 'raros', [['coro', 0.6, 0.8, [[45, 0.45, 0.25, 0.8], [60, 0.35, 0.4, 0.9], [38, 0.3, 0.3, 0.6]]]]),
  V('avion', 'Avión (flanger)', '✈️', 'raros', [['coro', 0.7, 0.75, [[1, 0.7, 0.25, 1]]]]),
  V('temblorosa', 'Temblorosa', '〰️', 'raros', [['vibrato', 6, 1]]),
  V('abuelo', 'Abuelo', '👴', 'raros', [['tono', 0.95], ['vibrato', 5, 0.7], ['bp', 1200, 0.5], ['gan', 1.4]]),
  V('mareado', 'Mareado', '🥴', 'raros', [['tono', 0.93], ['vibrato', 0.7, 1]]),
  V('helicoptero', 'Helicóptero', '🚁', 'raros', [['tremolo', 13, 0.9], ['gan', 1.3]]),
  V('distorsion', 'Distorsión', '⚡', 'raros', [['dist', 8], ['gan', 0.6]]),
  V('rockero', 'Rockero', '🎸', 'raros', [['dist', 4], ['pico', 900, 0.8, 4], ['gan', 0.6]]),
  V('ronco', 'Ronco', '🗣️', 'raros', [['dist', 2.5], ['lp', 1800], ['graves', 200, 4], ['gan', 0.8]]),
];
export const vozDe = new Map(VOCES.map(v => [v.id, v]));
export const hayVoz = it => (it.vozMod && it.vozMod !== 'no' && vozDe.has(it.vozMod)) || Math.abs(it.semis || 0) > 0.01;
// los pasos que tocan: los de la voz + el tono extra (que se junta con el tono de la voz)
export function pasos(it) {
  const l = structuredClone(vozDe.get(it.vozMod)?.f || []), k = 2 ** ((it.semis || 0) / 12);
  if (Math.abs(k - 1) > 1e-4) { const t = l.find(p => p[0] === 'tono'); if (t) t[1] *= k; else l.unshift(['tono', k, 1]); }
  for (const p of l) if (p[0] === 'tono') p[1] = Math.min(3, Math.max(0.35, p[1]));
  return l;
}
export const claveVoz = it => hayVoz(it) ? it.vozMod + ':' + (+it.semis || 0) : '';
export const nombreVoz = it => [vozDe.get(it.vozMod)?.n, it.semis ? (it.semis > 0 ? '+' : '') + it.semis : ''].filter(Boolean).join(' ');

// los filtros de dos polos (las fórmulas de siempre, de R. Bristow-Johnson): [b0, b1, b2, a1, a2] ya divididos por a0
export function coef(tipo, f, sr, q = Math.SQRT1_2, db = 0) {
  const w = 2 * Math.PI * Math.min(f, sr * 0.45) / sr, c = Math.cos(w), s = Math.sin(w), A = 10 ** (db / 40); let b, a, al = s / (2 * q);
  if (tipo === 'lp') { b = [(1 - c) / 2, 1 - c, (1 - c) / 2]; a = [1 + al, -2 * c, 1 - al]; }
  else if (tipo === 'hp') { b = [(1 + c) / 2, -(1 + c), (1 + c) / 2]; a = [1 + al, -2 * c, 1 - al]; }
  else if (tipo === 'bp') { b = [al, 0, -al]; a = [1 + al, -2 * c, 1 - al]; }
  else if (tipo === 'pico') { b = [1 + al * A, -2 * c, 1 - al * A]; a = [1 + al / A, -2 * c, 1 - al / A]; }
  else {
    al = s / 2 * Math.SQRT2; const r = 2 * Math.sqrt(A) * al, g = tipo === 'graves' ? 1 : -1;   // estante de graves o de agudos
    b = [A * ((A + 1) - g * (A - 1) * c + r), 2 * g * A * ((A - 1) - g * (A + 1) * c), A * ((A + 1) - g * (A - 1) * c - r)];
    a = [(A + 1) + g * (A - 1) * c + r, -2 * g * ((A - 1) + g * (A + 1) * c), (A + 1) + g * (A - 1) * c - r];
  }
  return [b[0] / a[0], b[1] / a[0], b[2] / a[0], a[1] / a[0], a[2] / a[0]];
}
const BIQ = { hp: p => ['hp', p[1]], lp: p => ['lp', p[1]], bp: p => ['bp', p[1], p[2]], pico: p => ['pico', p[1], p[2], p[3]], graves: p => ['graves', p[1], Math.SQRT1_2, p[2]], agudos: p => ['agudos', p[1], Math.SQRT1_2, p[2]] };

// ---------- vista previa: la cadena de Web Audio. trabajo = el AudioWorklet ya está cargado (tono y bits) ----------
const curvas = new Map();
function curva(k) { if (!curvas.has(k)) { const n = 4096, c = new Float32Array(n), t = Math.tanh(k); for (let i = 0; i < n; i++) { const x = i / (n - 1) * 2 - 1; c[i] = Math.tanh(k * x) / t; } curvas.set(k, c); } return curvas.get(k); }
export function cadena(ac, it, trabajo = true) {
  const l = pasos(it); if (!l.length) return null;
  const vivos = [], ent = ac.createGain(); let ult = ent;
  const sigue = (i, o = i) => { ult.connect(i); ult = o; };
  const osc = (hz, amp, a) => { const o = ac.createOscillator(); o.frequency.value = hz; const g = ac.createGain(); g.gain.value = amp; o.connect(g); g.connect(a); o.start(); vivos.push(o); return o; };
  for (const p of l) {
    const [t] = p;
    if (BIQ[t]) { const [tp, f, q, db] = BIQ[t](p), [b0, b1, b2, a1, a2] = coef(tp, f, ac.sampleRate, q, db); sigue(ac.createIIRFilter([b0, b1, b2], [1, a1, a2])); }
    else if (t === 'tono' || t === 'bits') { if (!trabajo) continue; sigue(new AudioWorkletNode(ac, 'voz-c00l', { outputChannelCount: [2], processorOptions: t === 'tono' ? { modo: 'tono', k: p[1] } : { modo: 'bits', b: p[1], h: p[2] } })); }
    else if (t === 'gan') { const g = ac.createGain(); g.gain.value = p[1]; sigue(g); }
    else if (t === 'dist') { const w = ac.createWaveShaper(); w.curve = curva(p[1]); sigue(w); }
    else if (t === 'eco' || t === 'coro') {
      // salida = (entrada × entra + Σ retrasada × cuánto) × sale   (como aecho / chorus de ffmpeg)
      const s = ac.createGain(), o = ac.createGain(), d0 = ac.createGain(); d0.gain.value = p[1]; o.gain.value = p[2]; ult.connect(d0); d0.connect(s);
      for (const q of p[3]) {
        const d = ac.createDelay(2), g = ac.createGain(); g.gain.value = q[1]; ult.connect(d); d.connect(g); g.connect(s);
        if (t === 'eco') d.delayTime.value = q[0] / 1000; else { d.delayTime.value = q[0] / 1000 + 0.0025 * q[3]; osc(q[2], 0.0025 * q[3], d.delayTime); }
      }
      s.connect(o); ult = o;
    }
    else if (t === 'anillo') {     // entrada × ((1 − m) + m · sen(2π f t))
      const s = ac.createGain(), seco = ac.createGain(), mod = ac.createGain(); seco.gain.value = 1 - p[2]; mod.gain.value = 0; osc(p[1], p[2], mod.gain);
      ult.connect(seco); ult.connect(mod); seco.connect(s); mod.connect(s); ult = s;
    }
    else if (t === 'tremolo') { const g = ac.createGain(); g.gain.value = 1 - p[2] / 2; osc(p[1], -p[2] / 2, g.gain); sigue(g); }
    else if (t === 'vibrato') { const d = ac.createDelay(1); d.delayTime.value = 0.0025 * p[2]; osc(p[1], 0.0025 * p[2], d.delayTime); sigue(d); }
    else if (t === 'ruido') {
      const b = ac.createBuffer(1, ac.sampleRate * 2, ac.sampleRate), x = b.getChannelData(0); for (let i = 0; i < x.length; i++) x[i] = Math.random() * 2 - 1;
      const n = ac.createBufferSource(); n.buffer = b; n.loop = true; const g = ac.createGain(); g.gain.value = p[1]; const s = ac.createGain(); n.connect(g); g.connect(s); ult.connect(s); n.start(); vivos.push(n); ult = s;
    }
  }
  return { i: ent, o: ult, parar() { for (const v of vivos) { try { v.stop(); v.disconnect(); } catch { } } } };
}

// ---------- al exportar: los mismos pasos como filtros de ffmpeg (a 48000 Hz) ----------
const n6 = x => (+x).toFixed(6);
// hq = con rubberband (para procesar una vez); pre = algo único por clip para los nombres de las conexiones
export function filtroVoz(it, sr = 48000, hq = false, pre = '') {
  if (!hayVoz(it)) return '';
  const r = []; let nC = 0;
  for (const p of pasos(it)) {
    const [t] = p;
    if (BIQ[t]) { const [tp, f, q, db] = BIQ[t](p), [b0, b1, b2, a1, a2] = coef(tp, f, sr, q, db); r.push(`biquad=b0=${n6(b0)}:b1=${n6(b1)}:b2=${n6(b2)}:a0=1:a1=${n6(a1)}:a2=${n6(a2)}`); }
    else if (t === 'tono' && hq) {
      const k = p[1], f = p[2], q = ':channels=together';
      if (f == null || Math.abs(f - k) < 1e-4) r.push(`rubberband=pitch=${n6(k)}:formant=shifted${q}`);
      // conservar los formantes le quita unos 3 dB a la voz (medido con voz de verdad): se devuelven
      else if (Math.abs(f - 1) < 1e-4) r.push(`rubberband=pitch=${n6(k)}:formant=preserved${q},volume=1.4`);
      else r.push(`rubberband=pitch=${n6(f)}:formant=shifted${q},rubberband=pitch=${n6(k / f)}:formant=preserved${q},volume=1.4`);
    }
    else if (t === 'tono') { let v = 1 / p[1], s = `asetrate=${Math.round(sr * p[1])},aresample=${sr}`; while (v < 0.5) { s += ',atempo=0.5'; v /= 0.5; } r.push(`${s},atempo=${v.toFixed(6)}`); }
    else if (t === 'bits') r.push(`acrusher=level_in=1:level_out=1:bits=${p[1]}:mix=1:mode=lin:aa=0:samples=${p[2]}:lfo=0`);
    else if (t === 'gan') r.push(`volume=${n6(p[1])}`);
    else if (t === 'dist') r.push(`aeval=exprs=tanh(${n6(p[1])}*val(ch))/${n6(Math.tanh(p[1]))}:c=same`);
    else if (t === 'eco') r.push(`aecho=${p[1]}:${p[2]}:${p[3].map(q => q[0]).join('|')}:${p[3].map(q => q[1]).join('|')}`);
    else if (t === 'coro') {     // la seca + cada voz (retraso + vibrato), sumadas con su peso: lo mismo que la vista previa
      const k = 'vz' + pre + '_' + (nC++) + '_', v = p[3];
      r.push(`asplit=${v.length + 1}${v.map((_, i) => `[${k}${i + 1}]`).join('')}[${k}0];` + v.map((q, i) => `[${k}${i + 1}]adelay=${q[0]}:all=1,vibrato=f=${q[2]}:d=${q[3]}[${k}w${i + 1}];`).join('') +
        `[${k}0]${v.map((_, i) => `[${k}w${i + 1}]`).join('')}amix=inputs=${v.length + 1}:duration=first:normalize=0:weights=${[p[1], ...v.map(q => q[1])].join(' ')},volume=${p[2]}`);
    }
    else if (t === 'anillo') r.push(`aeval=exprs=val(ch)*(${n6(1 - p[2])}+${n6(p[2])}*sin(2*PI*${p[1]}*t)):c=same`);
    else if (t === 'tremolo') r.push(`aeval=exprs=val(ch)*(${n6(1 - p[2] / 2)}-${n6(p[2] / 2)}*sin(2*PI*${p[1]}*t)):c=same`);
    else if (t === 'vibrato') r.push(`vibrato=f=${p[1]}:d=${p[2]}`);
    else if (t === 'ruido') r.push(`aeval=exprs=val(ch)+${n6(p[1])}*(2*random(0)-1):c=same`);
  }
  return r.length ? ',' + r.join(',') : '';
}
