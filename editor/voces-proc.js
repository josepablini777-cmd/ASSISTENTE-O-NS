// AudioWorklet de las voces (lo carga motor.js): 'tono' = sube o baja el tono sin cambiar la duración (dos granos que se cruzan
// leyendo de un búfer con un retraso que corre), 'bits' = menos bits y muestras repetidas (sonido de consola vieja).
class VozC00l extends AudioWorkletProcessor {
  constructor(o) {
    super(); this.p = o.processorOptions || {}; this.L = 1 << 16; this.b = [new Float32Array(this.L), new Float32Array(this.L)];
    this.w = 0; this.f = 0; this.N = Math.round(sampleRate * 0.06); this.c = 0; this.h = [0, 0];
  }
  process(ins, outs) {
    const i = ins[0] || [], o = outs[0], n = o[0].length, p = this.p, ch = o.length;
    const x = c => i.length ? i[Math.min(c, i.length - 1)] : null;
    if (p.modo === 'bits') {
      const q = 2 ** (p.b - 1), h = Math.max(1, p.h | 0);
      for (let s = 0; s < n; s++) { if (this.c++ % h === 0) for (let c = 0; c < ch; c++) { const v = x(c)?.[s] ?? 0; this.h[c] = Math.round(v * q) / q; } for (let c = 0; c < ch; c++) o[c][s] = this.h[c]; }
      return true;
    }
    const L = this.L, m = L - 1, N = this.N, r = (1 - p.k) / N, G = 1.25;   // G: los granos cruzados pierden ~2 dB (medido contra ffmpeg)
    for (let s = 0; s < n; s++) {
      for (let c = 0; c < 2; c++) this.b[c][this.w] = x(c)?.[s] ?? 0;
      const f1 = this.f, f2 = (f1 + 0.5) % 1, g1 = Math.sin(Math.PI * f1) ** 2, g2 = Math.sin(Math.PI * f2) ** 2;
      for (let c = 0; c < ch; c++) {
        const B = this.b[Math.min(c, 1)], lee = d => { const q = this.w - d - 2, a = Math.floor(q), t = q - a; return B[a & m] * (1 - t) + B[(a + 1) & m] * t; };
        o[c][s] = (lee(f1 * N) * g1 + lee(f2 * N) * g2) * G;
      }
      this.f += r; this.f -= Math.floor(this.f); this.w = (this.w + 1) & m;
    }
    return true;
  }
}
registerProcessor('voz-c00l', VozC00l);

// GRABAR TU VOZ (auto.js): manda lo que oye el micro en trozos de 2048 muestras
class GrabaC00l extends AudioWorkletProcessor {
  constructor() { super(); this.b = new Float32Array(2048); this.n = 0; }
  process(ins) { const x = ins[0]?.[0]; if (x) for (const v of x) { this.b[this.n++] = v; if (this.n === 2048) { this.port.postMessage(this.b.slice()); this.n = 0; } } return true; }
}
registerProcessor('graba-c00l', GrabaC00l);
