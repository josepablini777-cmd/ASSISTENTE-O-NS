// EFECTOS DE SONIDO hechos aquí mismo con matemáticas (nada bajado ni copiado). Se crean la primera vez que se usan.
const H = 48000, TAU = Math.PI * 2, sua = (a, b, x) => { x = Math.min(1, Math.max(0, (x - a) / (b - a))); return x * x * (3 - 2 * x); };
// cada receta: duración y qué suena. ruido(filtro que se mueve), tono(frecuencia que se mueve), golpe
function taller(dur) {
  const ac = new OfflineAudioContext(2, Math.ceil(dur * H), H), salida = ac.createDynamicsCompressor(); salida.threshold.value = -8; salida.ratio.value = 6; salida.connect(ac.destination);
  let sem = 1; const azar = () => { sem = (sem * 16807) % 2147483647; return sem / 2147483647; };
  const bf = ac.createBuffer(2, H * 2, H); for (let c = 0; c < 2; c++) { const d = bf.getChannelData(c); for (let i = 0; i < d.length; i++) d[i] = azar() * 2 - 1; }
  const curva = (p, l) => { p.setValueAtTime(Math.max(1e-4, l[0][1]), 0); for (const [t, v] of l) p.exponentialRampToValueAtTime(Math.max(1e-4, v), Math.max(1e-4, t)); };
  const sal = (n, vol, pan) => { const g = ac.createGain(); curva(g.gain, vol); n.connect(g); let u = g; if (pan) { const s = ac.createStereoPanner(); s.pan.setValueAtTime(pan[0], 0); s.pan.linearRampToValueAtTime(pan[1], dur); g.connect(s); u = s; } u.connect(salida); };
  return {
    ac, azar, ruido(tipo, fr, vol, q = 1, pan = null) { const n = ac.createBufferSource(), f = ac.createBiquadFilter(); n.buffer = bf; n.loop = true; f.type = tipo; f.Q.value = q; curva(f.frequency, fr); n.connect(f); n.start(0, azar()); sal(f, vol, pan); },
    tono(onda, fr, vol, pan = null) { const o = ac.createOscillator(); o.type = onda; curva(o.frequency, fr); o.start(0); sal(o, vol, pan); },
  };
}
const R = {
  'Fiuu (rápido)': [.5, s => s.ruido('bandpass', [[0, 300], [.22, 4200], [.5, 500]], [[0, .001], [.2, 1.6], [.5, .001]], 1.4, [-.8, .8])],
  'Fiuu (largo)': [1.1, s => { s.ruido('bandpass', [[0, 200], [.55, 3000], [1.1, 250]], [[0, .001], [.5, 1.6], [1.1, .001]], 1, [.8, -.8]); s.ruido('lowpass', [[0, 120], [.5, 500], [1.1, 90]], [[0, .001], [.5, .9], [1.1, .001]]); }],
  'Latigazo': [.35, s => { s.ruido('highpass', [[0, 900], [.1, 5000]], [[0, .001], [.1, 1.2], [.12, .05], [.35, .001]]); s.ruido('bandpass', [[0, 2500]], [[0, .0001], [.1, .0001], [.105, 2.5], [.2, .001]], .7); }],
  'Golpe': [.6, s => { s.tono('sine', [[0, 170], [.09, 55], [.6, 38]], [[0, 1.4], [.6, .001]]); s.ruido('lowpass', [[0, 3000], [.07, 200]], [[0, 1], [.09, .001]]); }],
  'Golpe de tráiler': [2.6, s => { s.tono('sine', [[0, 120], [.25, 42], [2.6, 28]], [[0, 1.6], [2.6, .001]]); s.tono('sawtooth', [[0, 62], [2.6, 40]], [[0, .22], [1.6, .001]]); s.ruido('lowpass', [[0, 6000], [.4, 500], [2.6, 80]], [[0, 1.5], [.3, .4], [2.6, .001]]); }],
  'Grave que baja': [1.8, s => s.tono('sine', [[0, 110], [1.8, 24]], [[0, .001], [.03, 1.5], [1.2, 1], [1.8, .001]])],
  'Subida de tensión': [2.5, s => { s.ruido('bandpass', [[0, 250], [2.45, 7500]], [[0, .01], [2.42, 1.3], [2.5, .001]], 2.5); s.tono('sawtooth', [[0, 90], [2.45, 900]], [[0, .005], [2.42, .22], [2.5, .001]]); }],
  'Marcha atrás': [1.3, s => { s.ruido('highpass', [[0, 1200], [1.3, 3500]], [[0, .005], [1.25, 1.1], [1.3, .001]]); s.tono('sine', [[0, 60], [1.25, 160]], [[0, .005], [1.25, .8], [1.3, .001]]); }],
  'Pop': [.16, s => s.tono('sine', [[0, 380], [.05, 900], [.16, 1100]], [[0, .001], [.012, 1.1], [.14, .001]])],
  'Clic': [.06, s => { s.ruido('bandpass', [[0, 3200]], [[0, 2], [.02, .001]], 1.5); s.tono('square', [[0, 1800], [.02, 900]], [[0, .25], [.03, .001]]); }],
  'Cámara de fotos': [.4, s => { for (const t of [0, .13]) s.ruido('bandpass', [[0, 2600]], [[0, .0001], [t + .001, .0001], [t + .004, 2.4], [t + .05, .001]], .8); s.ruido('highpass', [[0, 5000]], [[0, .0001], [.05, .25], [.12, .001]]); }],
  'Campanita': [1.6, s => { for (const [f, v] of [[1318, .6], [2637, .3], [3951, .15], [1976, .35]]) s.tono('sine', [[0, f]], [[0, .001], [.004, v], [1.6, .0005]]); }],
  'Moneda': [.7, s => { s.tono('square', [[0, 988], [.079, 988], [.08, 1319], [.7, 1319]], [[0, .22], [.08, .22], [.7, .001]]); }],
  'Subir de nivel': [1, s => { [523, 659, 784, 1047, 1319].forEach((f, i) => s.tono('square', [[0, f]], [[0, .0001], [i * .1 + .001, .0001], [i * .1 + .006, .18], [i * .1 + .35, .001]])); }],
  'Error': [.5, s => { for (const t of [0, .22]) s.tono('sawtooth', [[0, 150]], [[0, .0001], [t + .001, .0001], [t + .006, .5], [t + .15, .45], [t + .17, .001]]); }],
  'Glitch': [.7, s => { for (let i = 0; i < 12; i++) { const t = i * .055; s.tono('square', [[0, 120 + s.azar() * 2600]], [[0, .0001], [t + .001, .0001], [t + .003, .3 * (s.azar() > .3)], [t + .04, .0001]], [s.azar() * 2 - 1, s.azar() * 2 - 1]); } s.ruido('highpass', [[0, 4000], [.35, 900], [.7, 6000]], [[0, .3], [.3, .05], [.5, .3], [.7, .001]]); }],
  'Láser': [.4, s => s.tono('sawtooth', [[0, 2600], [.35, 130]], [[0, .5], [.38, .001]])],
  'Explosión': [2.2, s => { s.ruido('lowpass', [[0, 7000], [.5, 900], [2.2, 90]], [[0, 2.4], [.25, 1.3], [2.2, .001]]); s.tono('sine', [[0, 95], [.6, 30]], [[0, 1.5], [1.4, .001]]); }],
  'Trueno': [3, s => { s.ruido('lowpass', [[0, 2500], [.3, 350], [3, 70]], [[0, 1.8], [.15, .5], [.5, 1.5], [1.2, .6], [1.6, 1], [3, .001]], .6); }],
  'Lluvia (5 s)': [5, s => { s.ruido('highpass', [[0, 1800]], [[0, .01], [.6, .28], [4.3, .28], [5, .001]]); s.ruido('bandpass', [[0, 700]], [[0, .01], [.6, .25], [4.3, .25], [5, .001]], .5); }],
  'Viento (5 s)': [5, s => s.ruido('bandpass', [[0, 260], [1.3, 700], [2.4, 330], [3.7, 850], [5, 250]], [[0, .01], [1.3, 1.1], [2.4, .5], [3.7, 1.2], [5, .001]], 2.2, [-.6, .6])],
  'Corazón': [1, s => { for (const [t, v] of [[0, 1.3], [.28, .9]]) s.tono('sine', [[0, 68], [1, 46]], [[0, .0001], [t + .001, .0001], [t + .02, v], [t + .2, .001]]); }],
  'Teclas de máquina': [1.2, s => { for (let i = 0; i < 9; i++) { const t = i * .12 + s.azar() * .04; s.ruido('bandpass', [[0, 1800 + s.azar() * 1600]], [[0, .0001], [t + .001, .0001], [t + .003, 2], [t + .035, .0005]], 1.8); } }],
  'Redoble': [2, s => { for (let i = 0; i < 44; i++) { const t = i * .042; s.ruido('bandpass', [[0, 1500]], [[0, .0001], [t + .001, .0001], [t + .003, .25 + i * .035], [t + .04, .0005]], .6); } s.ruido('highpass', [[0, 5000]], [[0, .0001], [1.86, .0001], [1.87, 1.2], [2, .05]]); }],
  'Trompeta triste': [2.4, s => { [[0, 311], [.5, 294], [1, 277], [1.5, 247]].forEach(([t, f], i) => { const d = i === 3 ? .85 : .45; for (const m of [1, 1.006]) s.tono('sawtooth', i === 3 ? [[0, f * m], [1.5, f * m], [2.35, f * m * .9]] : [[0, f * m]], [[0, .0001], [t + .001, .0001], [t + .05, .22], [t + d - .06, .18], [t + d, .0005]]); }); }],
};
export const SONIDOS = Object.keys(R);
const hechos = new Map();
export async function crearSonido(n) {
  if (hechos.has(n)) return hechos.get(n); const [dur, f] = R[n], s = taller(dur); f(s); const b = await s.ac.startRendering(); let m = 0; for (let c = 0; c < 2; c++) for (const v of b.getChannelData(c)) m = Math.max(m, Math.abs(v));
  if (m > 0) for (let c = 0; c < 2; c++) { const d = b.getChannelData(c); for (let i = 0; i < d.length; i++) d[i] *= .85 / m * sua(dur, dur - .004, i / H); } hechos.set(n, b); return b;
}
export function wav(b) {
  const n = b.length, d = new DataView(new ArrayBuffer(44 + n * 4)), t = (p, s) => [...s].forEach((c, i) => d.setUint8(p + i, c.charCodeAt(0))), x = [b.getChannelData(0), b.getChannelData(1)];
  t(0, 'RIFF'); d.setUint32(4, 36 + n * 4, true); t(8, 'WAVEfmt '); d.setUint32(16, 16, true); d.setUint16(20, 1, true); d.setUint16(22, 2, true); d.setUint32(24, H, true); d.setUint32(28, H * 4, true); d.setUint16(32, 4, true); d.setUint16(34, 16, true); t(36, 'data'); d.setUint32(40, n * 4, true);
  for (let i = 0; i < n; i++) for (let c = 0; c < 2; c++) d.setInt16(44 + (i * 2 + c) * 2, Math.max(-1, Math.min(1, x[c][i])) * 32767, true); return new Blob([d.buffer], { type: 'audio/wav' });
}
