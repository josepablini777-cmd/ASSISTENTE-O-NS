// EL PINTOR: dibuja el proyecto en un instante. Lo usan IGUAL la vista previa y la exportación (lo que ves = lo que sale).
// pintar(ctx, p, t, fuente, k): k = píxeles del lienzo por cada píxel del proyecto; fuente(it, t) da { img, w, h } o null.
import { activos, valor, lim, CURVAS } from './nucleo.js';
import { mezclar, efecto } from './grafica.js';

export const MEZCLAS = [['source-over', 'Normal'], ['screen', 'Trama (aclara)'], ['multiply', 'Multiplicar'], ['overlay', 'Superponer'], ['lighter', 'Sumar luz'], ['darken', 'Oscurecer'], ['lighten', 'Aclarar'], ['color-dodge', 'Sobreexponer'], ['color-burn', 'Subexponer'], ['hard-light', 'Luz fuerte'], ['soft-light', 'Luz suave'], ['difference', 'Diferencia'], ['exclusion', 'Exclusión'], ['hue', 'Tono'], ['saturation', 'Saturación'], ['color', 'Color'], ['luminosity', 'Luminosidad']];
export const TRANSICIONES = [['no', 'Ninguna'], ['fundido', 'Fundido'], ['negro', 'A negro'], ['blanco', 'A blanco'], ['izquierda', 'Deslizar ←'], ['derecha', 'Deslizar →'], ['arriba', 'Deslizar ↑'], ['abajo', 'Deslizar ↓'], ['empujar', 'Empujar'], ['barrido', 'Barrido'], ['circulo', 'Círculo'], ['rombo', 'Rombo'], ['persiana', 'Persiana'], ['zoom', 'Zoom'], ['desenfoque', 'Desenfoque'], ['giro', 'Giro'], ['glitch', 'Glitch']];
// nombre, mínimo, máximo, valor normal
export const FILTROS = {
  brillo: ['Brillo', 0, 200, 100], contraste: ['Contraste', 0, 200, 100], saturacion: ['Saturación', 0, 300, 100], calor: ['Calor', -100, 100, 0], tono: ['Tono', -180, 180, 0],
  gris: ['Blanco y negro', 0, 100, 0], sepia: ['Sepia', 0, 100, 0], invertir: ['Invertir', 0, 100, 0], desenfoque: ['Desenfoque', 0, 100, 0], vineta: ['Viñeta', 0, 100, 0],
  pixel: ['Pixelar', 0, 100, 0], rgb: ['Glitch', 0, 100, 0], grano: ['Grano', 0, 100, 0], temblor: ['Temblor', 0, 100, 0], croma: ['Quitar color', 0, 100, 0],
};
export const AJUSTES_RAPIDOS = [
  ['Ninguno', {}], ['Vivo', { saturacion: 145, contraste: 110 }], ['Cine', { contraste: 118, saturacion: 85, calor: 18, vineta: 35 }], ['Frío', { calor: -45, saturacion: 95 }], ['Cálido', { calor: 45, brillo: 104 }],
  ['B y N', { gris: 100, contraste: 115 }], ['Retro', { sepia: 55, contraste: 92, vineta: 45, grano: 35 }], ['VHS', { saturacion: 135, rgb: 30, grano: 45, contraste: 92 }], ['Noche', { brillo: 62, calor: -50, contraste: 120, vineta: 40 }],
  ['Sueño', { brillo: 112, saturacion: 118, desenfoque: 4 }], ['Cyber', { tono: -22, saturacion: 185, contraste: 122, rgb: 14 }], ['Píxel', { pixel: 35, saturacion: 125 }],
  ['Pastel', { saturacion: 72, brillo: 116, contraste: 84 }], ['Atardecer', { calor: 72, saturacion: 128, contraste: 106, vineta: 22 }], ['Invierno', { calor: -70, saturacion: 72, brillo: 110 }], ['Bosque', { tono: 14, saturacion: 112, calor: -12, contraste: 108 }],
  ['Drama', { contraste: 142, saturacion: 68, vineta: 55 }], ['Cine negro', { gris: 100, contraste: 152, brillo: 92, vineta: 70, grano: 25 }], ['Foto vieja', { sepia: 85, contraste: 88, brillo: 106, grano: 40, vineta: 50 }], ['Apagado', { saturacion: 45, contraste: 94, brillo: 104 }],
  ['Explosivo', { saturacion: 200, contraste: 128 }], ['Marciano', { tono: 85, saturacion: 130 }], ['Terror', { brillo: 72, contraste: 138, saturacion: 42, calor: -30, vineta: 75, grano: 30 }], ['Verano', { brillo: 108, saturacion: 138, calor: 25 }],
  ['Negativo', { invertir: 100 }], ['Rosa', { tono: -38, saturacion: 115, brillo: 108 }], ['Desierto', { calor: 60, saturacion: 78, contraste: 114 }], ['Roto', { rgb: 75, contraste: 120, temblor: 25 }],
];
export const ANIMACIONES = [['no', 'Ninguna'], ['aparecer', 'Aparecer'], ['subir', 'Desde abajo'], ['bajar', 'Desde arriba'], ['izq', 'Desde la izquierda'], ['der', 'Desde la derecha'], ['zoom', 'Zoom'], ['pop', 'Pop'], ['rebote', 'Rebote'], ['girar', 'Girar'], ['caer', 'Caer y rebotar'], ['grande', 'De grande a normal'], ['puerta', 'Abrirse de lado'], ['borroso', 'Desenfocado'], ['latigazo', 'Latigazo'], ['maquina', 'Máquina de escribir'], ['letras', 'Letra a letra'], ['lluvia', 'Letras que caen'], ['salto', 'Letras que saltan'], ['giroletras', 'Letras girando']];
export const SOLO_TEXTO = ['maquina', 'letras', 'lluvia', 'salto', 'giroletras', 'ola', 'arcoiris', 'nervios'];
// lo que hace todo el rato
export const BUCLES = [['no', 'Nada'], ['flotar', 'Flotar'], ['latido', 'Latir'], ['balanceo', 'Balancearse'], ['temblar', 'Temblar'], ['girar', 'Dar vueltas'], ['parpadeo', 'Aparecer y desaparecer'], ['acercar', 'Acercarse poco a poco'], ['alejar', 'Alejarse poco a poco'], ['pasear', 'Pasear de lado a lado'], ['ola', 'Letras en ola'], ['arcoiris', 'Letras arcoíris'], ['nervios', 'Letras nerviosas']];
export const FORMAS = [['rect', 'Rectángulo'], ['circulo', 'Círculo'], ['triangulo', 'Triángulo'], ['estrella', 'Estrella'], ['corazon', 'Corazón'], ['flecha', 'Flecha'], ['hexagono', 'Hexágono'], ['rombo', 'Rombo'], ['bocadillo', 'Bocadillo'], ['linea', 'Línea']];
export const MASCARAS = [['no', 'Ninguna'], ['rect', 'Rectángulo'], ['redondo', 'Esquinas redondas'], ['circulo', 'Círculo'], ['corazon', 'Corazón'], ['estrella', 'Estrella'], ['rombo', 'Rombo'], ['mitad', 'Mitad'], ['cine', 'Banda de cine']];

// lienzos de trabajo que se reutilizan
const lienzos = {};
function capa(n, w, h) {
  w = Math.max(1, Math.ceil(w)); h = Math.max(1, Math.ceil(h));
  let c = lienzos[n];
  if (!c) { c = lienzos[n] = new OffscreenCanvas(w, h); c.ctx = c.getContext('2d'); }
  if (c.width !== w || c.height !== h) { c.width = w; c.height = h; }
  else { const x = c.ctx; x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; x.filter = 'none'; x.clearRect(0, 0, w, h); }
  return c;
}
// azar que depende del fotograma (para que el grano y el temblor salgan igual al exportar)
const azar = n => { const x = Math.sin(n * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };

export function trazo(c, tipo, w, h, r = 0) {
  const x = -w / 2, y = -h / 2; c.beginPath();
  switch (tipo) {
    case 'circulo': c.ellipse(0, 0, w / 2, h / 2, 0, 0, 7); break;
    case 'triangulo': c.moveTo(0, y); c.lineTo(-x, -y); c.lineTo(x, -y); c.closePath(); break;
    case 'rombo': c.moveTo(0, y); c.lineTo(-x, 0); c.lineTo(0, -y); c.lineTo(x, 0); c.closePath(); break;
    case 'hexagono': c.moveTo(x / 2, y); c.lineTo(-x / 2, y); c.lineTo(-x, 0); c.lineTo(-x / 2, -y); c.lineTo(x / 2, -y); c.lineTo(x, 0); c.closePath(); break;
    case 'estrella': for (let i = 0; i < 10; i++) { const a = i * Math.PI / 5 - Math.PI / 2, q = i % 2 ? 0.42 : 1; c.lineTo(Math.cos(a) * w / 2 * q, Math.sin(a) * h / 2 * q); } c.closePath(); break;
    case 'corazon': c.moveTo(0, -y); c.bezierCurveTo(x * 1.35, h * 0.02, x * 0.85, y * 1.25, 0, y * 0.42); c.bezierCurveTo(-x * 0.85, y * 1.25, -x * 1.35, h * 0.02, 0, -y); c.closePath(); break;
    case 'flecha': { const t = h * 0.22, cab = Math.min(w * 0.45, h * 0.9); c.moveTo(x, -t); c.lineTo(-x - cab, -t); c.lineTo(-x - cab, y); c.lineTo(-x, 0); c.lineTo(-x - cab, -y); c.lineTo(-x - cab, t); c.lineTo(x, t); c.closePath(); break; }
    case 'bocadillo': { const b = h * 0.8; c.roundRect(x, y, w, b, Math.min(r || h * 0.2, b / 2)); c.moveTo(x + w * 0.2, y + b - 1); c.lineTo(x + w * 0.16, -y); c.lineTo(x + w * 0.4, y + b - 1); c.closePath(); break; }
    case 'linea': c.roundRect(x, -Math.max(2, h * 0.08), w, Math.max(4, h * 0.16), h * 0.08); break;
    case 'mitad': c.rect(x, y, w / 2, h); break;
    case 'cine': c.rect(x, y + h * 0.125, w, h * 0.75); break;
    default: c.roundRect(x, y, w, h, Math.max(0, Math.min(r, w / 2, h / 2)));
  }
}

// ---------- quitar un color (croma) con la gráfica ----------
let gl = null;
function croma(img, w, h, color, cuanto) {
  try {
    if (!gl) {
      const c = new OffscreenCanvas(w, h), g = c.getContext('webgl', { premultipliedAlpha: true, preserveDrawingBuffer: true });
      if (!g) return null;
      const pr = g.createProgram(), sh = (t, s) => { const x = g.createShader(t); g.shaderSource(x, s); g.compileShader(x); if (!g.getShaderParameter(x, g.COMPILE_STATUS)) console.error(g.getShaderInfoLog(x)); g.attachShader(pr, x); };
      sh(g.VERTEX_SHADER, 'attribute vec2 p;varying vec2 u;void main(){u=vec2(p.x,1.-p.y);gl_Position=vec4(p*2.-1.,0.,1.);}');
      sh(g.FRAGMENT_SHADER, `precision mediump float;varying vec2 u;uniform sampler2D s;uniform vec3 k;uniform float q;
        vec2 cc(vec3 c){return vec2(-.1687*c.r-.3313*c.g+.5*c.b,.5*c.r-.4187*c.g-.0813*c.b);}
        void main(){vec4 c=texture2D(s,u);float d=distance(cc(c.rgb),cc(k));float a=smoothstep(q*.45,q*.45+.08,d);vec3 o=c.rgb;
        if(k.g>k.r&&k.g>k.b)o.g=min(o.g,max(o.r,o.b)*1.05);else if(k.b>k.r&&k.b>k.g)o.b=min(o.b,max(o.r,o.g)*1.05);
        gl_FragColor=vec4(o*a,a)*c.a;}`);
      g.linkProgram(pr); g.useProgram(pr);
      g.bindBuffer(g.ARRAY_BUFFER, g.createBuffer()); g.bufferData(g.ARRAY_BUFFER, new Float32Array([0, 0, 1, 0, 0, 1, 1, 1]), g.STATIC_DRAW);
      const a = g.getAttribLocation(pr, 'p'); g.enableVertexAttribArray(a); g.vertexAttribPointer(a, 2, g.FLOAT, false, 0, 0);
      g.bindTexture(g.TEXTURE_2D, g.createTexture());
      for (const [x, y] of [[g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE], [g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE], [g.TEXTURE_MIN_FILTER, g.LINEAR], [g.TEXTURE_MAG_FILTER, g.LINEAR]]) g.texParameteri(g.TEXTURE_2D, x, y);
      gl = { c, g, k: g.getUniformLocation(pr, 'k'), q: g.getUniformLocation(pr, 'q') };
    }
    const { c, g } = gl;
    if (c.width !== w || c.height !== h) { c.width = w; c.height = h; }
    g.viewport(0, 0, w, h); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, g.RGBA, g.UNSIGNED_BYTE, img);
    const n = parseInt(color.slice(1), 16); g.uniform3f(gl.k, (n >> 16) / 255, (n >> 8 & 255) / 255, (n & 255) / 255); g.uniform1f(gl.q, cuanto / 100);
    g.drawArrays(g.TRIANGLE_STRIP, 0, 4); return c;
  } catch (e) { console.error('croma', e); return null; }
}

// ---------- medidas ----------
export function tamMedio(it, p, w, h) {
  const r = it.recorte || { i: 0, a: 0, d: 0, b: 0 }, cw = w * (1 - r.i - r.d), ch = h * (1 - r.a - r.b);
  if (it.ajuste === 'estirar') return { w: p.w, h: p.h, r };
  const k = it.ajuste === 'llenar' ? Math.max(p.w / cw, p.h / ch) : Math.min(p.w / cw, p.h / ch);
  return { w: cw * k, h: ch * k, r };
}
const medidor = new OffscreenCanvas(4, 4).getContext('2d');
export const letra = it => `${it.cursiva ? 'italic ' : ''}${it.negrita ? 'bold ' : ''}${it.tam}px "${it.fuente}", "Segoe UI Emoji", Arial, sans-serif`;
export function maquetar(it, p) {
  medidor.font = letra(it); medidor.letterSpacing = (it.espaciado || 0) + 'px';
  const max = p.w * (it.ancho || 0.9), lineas = [];
  for (const par of (it.texto || '').split('\n')) {
    let l = '';
    for (const pal of par.split(/(?<= )/)) { if (l && medidor.measureText((l + pal).trimEnd()).width > max) { lineas.push(l.trimEnd()); l = pal; } else l += pal; }
    lineas.push(l.trimEnd());
  }
  const anchos = lineas.map(x => medidor.measureText(x).width), alto = it.tam * (it.interlinea || 1.15);
  return { lineas, anchos, alto, w: Math.max(20, ...anchos), h: alto * lineas.length };
}
// lo que pone un texto ahora mismo: el suyo, o su número si es una cuenta atrás, un cronómetro o un contador
const miles = n => String(n).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
export function textoDe(it, tl) {
  const n = it.num; if (!n) return it.texto; const t = lim(tl, 0, it.dur); let s;
  if (n.modo === 'atras') { const q = Math.max(0, Math.ceil(it.dur - t - 1e-6)); s = q >= 60 ? `${Math.floor(q / 60)}:${String(q % 60).padStart(2, '0')}` : '' + q; }
  else if (n.modo === 'crono') { const q = Math.floor(t * 10 + 1e-6); s = `${Math.floor(q / 600)}:${String(Math.floor(q / 10) % 60).padStart(2, '0')}.${q % 10}`; }
  else { const a = +n.de || 0, b = +n.a || 0, v = a + (b - a) * CURVAS.sale(lim(t / (it.dur * .8), 0, 1)), dec = Number.isInteger(a) && Number.isInteger(b) ? 0 : 1, [e, d] = Math.abs(v).toFixed(dec).split('.'); s = (v < 0 && +v.toFixed(dec) ? '-' : '') + miles(e) + (d ? ',' + d : ''); }
  return (n.pre || '') + s + (n.suf || '');
}
const conNumero = (it, tl) => it.num ? { ...it, texto: textoDe(it, tl) } : it;
// el rectángulo que ocupa en el proyecto (para elegirlo y moverlo con el ratón)
export function caja(it, p, t, dim) {
  const tl = t - it.pos, e = valor(it, 'esc', tl); let w, h;
  if (it.tipo === 'texto') { const m = maquetar(conNumero(it, tl), p), g = it.caja ? it.cajaMargen * 2 : 10; w = m.w + g; h = m.h + g; }
  else if (it.tipo === 'forma') { w = it.fw; h = it.fh; }
  else { if (!dim?.w) return null; ({ w, h } = tamMedio(it, p, dim.w, dim.h)); }
  return { x: p.w / 2 + valor(it, 'x', tl), y: p.h / 2 + valor(it, 'y', tl), w: w * e, h: h * e, rot: valor(it, 'rot', tl) };
}

// ---------- animaciones de entrada y salida ----------
function animar(it, tl) {
  const m = { a: 1, dx: 0, dy: 0, e: 1, ex: 1, r: 0, des: 0, letras: 1, porLetra: null, bucle: null }, d = Math.min(it.aDur || 0.4, it.dur / 2);
  const una = (tipo, x) => {
    if (!tipo || tipo === 'no' || x >= 1) return;
    x = lim(x, 0, 1); const s = CURVAS.sale(x);
    if (['letras', 'lluvia', 'salto', 'giroletras'].includes(tipo)) { m.porLetra = { tipo, x }; return; }
    if (tipo !== 'maquina' && tipo !== 'rebote') m.a *= Math.min(1, x * 2);
    switch (tipo) {
      case 'subir': m.dy += (1 - s) * 220; break; case 'bajar': m.dy -= (1 - s) * 220; break;
      case 'izq': m.dx -= (1 - s) * 420; break; case 'der': m.dx += (1 - s) * 420; break;
      case 'zoom': m.e *= 0.3 + 0.7 * s; break; case 'pop': m.e *= Math.max(0, 1 + 2.7 * (x - 1) ** 3 + 1.7 * (x - 1) ** 2); break;
      case 'rebote': m.dy -= (1 - CURVAS.rebote(x)) * 420; m.a *= Math.min(1, x * 6); break;
      case 'girar': m.r += (1 - s) * -180; m.e *= 0.2 + 0.8 * s; break; case 'maquina': m.letras = Math.min(m.letras, x); break;
      case 'caer': m.dy -= (1 - CURVAS.rebote(x)) * 900; break; case 'grande': m.e *= 1 + (1 - s) * 2.5; break; case 'puerta': m.ex *= Math.max(0.001, s); break;
      case 'borroso': m.des += (1 - s) * 50; break; case 'latigazo': m.dx += (1 - s) * 1600; m.des += (1 - s) * 35; break;
    }
  };
  una(it.aEntra, tl / d); una(it.aSale, (it.dur - tl) / d);
  switch (it.aBucle) {
    case 'flotar': m.dy += Math.sin(tl * 2.2) * 16; break; case 'latido': { const p = (tl * 1.2) % 1; m.e *= 1 + 0.12 * Math.exp(-p * 6) + 0.07 * (p > 0.2 ? Math.exp(-(p - 0.2) * 9) : 0); break; }
    case 'balanceo': m.r += Math.sin(tl * 2.6) * 7; break; case 'girar': m.r += tl * 90; break; case 'parpadeo': m.a *= 0.5 + 0.5 * Math.cos(tl * 4); break;
    case 'temblar': { const f = Math.floor(tl * 20); m.dx += (azar(f) - 0.5) * 14; m.dy += (azar(f + 31) - 0.5) * 14; m.r += (azar(f + 67) - 0.5) * 2; break; }
    case 'acercar': m.e *= 1 + 0.25 * lim(tl / it.dur, 0, 1); break; case 'alejar': m.e *= 1.25 - 0.25 * lim(tl / it.dur, 0, 1); break; case 'pasear': m.dx += Math.sin(tl * 1.4) * 120; break;
    case 'ola': case 'arcoiris': case 'nervios': m.bucle = { tipo: it.aBucle, t: tl }; break;
  }
  return m;
}
// lo que hace una transición con cada uno de los dos clips (el que sale y el que llega)
function modTransicion(tr, p) {
  const m = { a: 1, dx: 0, dy: 0, e: 1, r: 0, des: 0, rgb: 0, clip: null, velo: null }; if (!tr) return m;
  const x = tr.x, s = CURVAS.suave(x), q = tr.sale, W = p.w, H = p.h;
  switch (tr.tipo) {
    case 'fundido': if (!q) m.a = x; break;
    case 'negro': case 'blanco': {
      const mio = tr.solo || (q ? x < 0.5 : x >= 0.5); m.a = mio ? 1 : 0;
      if (mio) m.velo = { c: tr.tipo === 'negro' ? '#000' : '#fff', a: tr.solo ? 1 - x : 1 - Math.abs(x * 2 - 1) }; break;
    }
    case 'izquierda': if (!q) m.dx = (1 - s) * W; break;
    case 'derecha': if (!q) m.dx = -(1 - s) * W; break;
    case 'arriba': if (!q) m.dy = (1 - s) * H; break;
    case 'abajo': if (!q) m.dy = -(1 - s) * H; break;
    case 'empujar': m.dx = q ? -s * W : (1 - s) * W; break;
    case 'barrido': if (!q) m.clip = c => c.rect(0, 0, W * s, H); break;
    case 'circulo': if (!q) m.clip = c => c.arc(W / 2, H / 2, Math.hypot(W, H) / 2 * s, 0, 7); break;
    case 'rombo': if (!q) m.clip = c => { const r = (W + H) / 2 * s; c.moveTo(W / 2, H / 2 - r); c.lineTo(W / 2 + r, H / 2); c.lineTo(W / 2, H / 2 + r); c.lineTo(W / 2 - r, H / 2); c.closePath(); }; break;
    case 'persiana': if (!q) m.clip = c => { for (let i = 0; i < 10; i++) c.rect(i * W / 10, 0, W / 10 * s + 0.5, H); }; break;
    case 'zoom': if (q) m.e = 1 + s * 1.2; else { m.a = lim(x * 2 - 0.6, 0, 1); m.e = 1.6 - 0.6 * s; } break;
    case 'desenfoque': m.des = Math.sin(x * Math.PI) * 60; if (!q) m.a = lim((x - 0.3) / 0.4, 0, 1); break;
    case 'giro': if (q) { m.r = s * 90; m.e = 1 + s; m.des = s * 20; } else { m.a = lim((x - 0.45) * 6, 0, 1); m.r = (1 - s) * -90; m.e = 2 - s; m.des = (1 - s) * 20; } break;
    case 'glitch': { const b = Math.sin(x * Math.PI), z = azar(Math.floor(x * 14)) < x; m.rgb = b * 100; if (!q && !tr.solo) m.a = z ? 1 : 0; m.dx = (azar(Math.floor(x * 20) + 5) - 0.5) * 160 * b; break; }
  }
  return m;
}
function textoFiltro(f, desExtra, k) {
  let s = ''; const v = n => f?.[n] ?? FILTROS[n][3];
  if (v('brillo') !== 100) s += ` brightness(${v('brillo')}%)`; if (v('contraste') !== 100) s += ` contrast(${v('contraste')}%)`; if (v('saturacion') !== 100) s += ` saturate(${v('saturacion')}%)`;
  if (v('tono')) s += ` hue-rotate(${v('tono')}deg)`; if (v('gris')) s += ` grayscale(${v('gris')}%)`; if (v('sepia')) s += ` sepia(${v('sepia')}%)`; if (v('invertir')) s += ` invert(${v('invertir')}%)`;
  const d = (v('desenfoque') * 0.6 + desExtra) * k; if (d > 0.2) s += ` blur(${d.toFixed(2)}px)`;
  return s.trim() || 'none';
}
let grano = null;
function lienzoGrano() {
  if (grano) return grano;
  grano = new OffscreenCanvas(512, 512); const c = grano.getContext('2d'), d = c.createImageData(512, 512);
  for (let i = 0; i < 512 * 512; i++) { const v = azar(i * 0.37) * 255; d.data[i * 4] = d.data[i * 4 + 1] = d.data[i * 4 + 2] = v; d.data[i * 4 + 3] = 255; }
  c.putImageData(d, 0, 0); return grano;
}

const SEG = new Intl.Segmenter('es', { granularity: 'grapheme' });
// KARAOKE (26/12/2026): la palabra que toca se pinta aparte. it.pals = cuándo empieza cada palabra (s desde el principio del texto);
// it.kar = color (se va llenando) / palabra (crece) / caja (una caja detrás) / aparece (van saliendo). Si el texto se cambia y no cuadran, se reparten a ojo
export function palsDe(it, n) { const p = it.pals || []; if (p.length === n) return p; const a = p[0] ?? 0, b = Math.max(a + .1, p.length > 1 ? p.at(-1) : it.dur * .85); return Array.from({ length: n }, (_, i) => a + (b - a) * i / Math.max(1, n - 1)); }
function pintarKaraoke(c, it, q, tl, sombra) {
  const w = q.lineas.map(l => [...l.matchAll(/\S+/g)]), ps = palsDe(it, w.reduce((s, x) => s + x.length, 0)), col = it.karColor || '#ffd21e'; let n = 0; c.textAlign = 'left';
  const letras = (s, x, y, relleno) => { if (it.bordeAncho > 0) { c.save(); sombra(); c.strokeStyle = it.bordeColor; c.lineWidth = it.bordeAncho * 2; c.strokeText(s, x, y); c.restore(); } c.save(); if (!(it.bordeAncho > 0)) sombra(); c.fillStyle = relleno; c.fillText(s, x, y); c.restore(); };
  q.lineas.forEach((l, j) => {
    const x0 = it.alinear === 'left' ? -q.w / 2 : it.alinear === 'right' ? q.w / 2 - q.anchos[j] : -q.anchos[j] / 2, y = -q.h / 2 + q.alto * (j + .5);
    for (const m of w[j]) {
      const i = n++, s = m[0], x = x0 + c.measureText(l.slice(0, m.index)).width, an = c.measureText(s).width, a = ps[i], b = Math.min(ps[i + 1] ?? it.dur, a + 2.5), u = (tl - a) / Math.max(.05, b - a), ya = tl >= a, es = ya && tl < (ps[i + 1] ?? 1e9);
      if (it.kar === 'aparece') { if (!ya) continue; const z = lim((tl - a) / .16, 0, 1), e = 1 + (1 - CURVAS.sale(z)) * .5; c.save(); c.globalAlpha *= z; c.translate(x + an / 2, y); c.scale(e, e); letras(s, -an / 2, 0, es ? col : it.color); c.restore(); continue; }
      if (it.kar === 'palabra') { const z = es ? lim((tl - a) / .1, 0, 1) : ya ? 1 - lim((tl - (ps[i + 1] ?? 1e9)) / .15, 0, 1) : 0, e = 1 + .13 * z; c.save(); c.translate(x + an / 2, y); c.scale(e, e); letras(s, -an / 2, 0, es ? col : it.color); c.restore(); continue; }
      if (it.kar === 'caja') { if (es) { const z = CURVAS.sale(lim((tl - a) / .12, 0, 1)), g = it.tam * .16, e = .8 + .2 * z; c.save(); c.globalAlpha *= z; c.translate(x + an / 2, y); c.scale(e, e); c.fillStyle = col; c.beginPath(); c.roundRect(-an / 2 - g, -it.tam * .62, an + g * 2, it.tam * 1.18, it.tam * .2); c.fill(); c.restore(); } letras(s, x, y, it.color); continue; }
      letras(s, x, y, it.color); if (u > 0) { c.save(); c.beginPath(); c.rect(x - 4, y - it.tam, u >= 1 ? an + 8 : 4 + an * u, it.tam * 2); c.clip(); c.fillStyle = col; c.fillText(s, x, y); c.restore(); }
    }
  });
}
function pintarTexto(c, it, p, m, tl = 0) {
  it = conNumero(it, tl);
  const q = maquetar(it, p), quedan = m.letras < 1 ? Math.ceil(q.lineas.join('').length * m.letras) : Infinity;
  if (it.caja) { const g = it.cajaMargen; c.save(); c.globalAlpha *= it.cajaOpac; c.fillStyle = it.cajaColor; c.beginPath(); c.roundRect(-q.w / 2 - g, -q.h / 2 - g, q.w + g * 2, q.h + g * 2, it.cajaRadio); c.fill(); c.restore(); }
  c.font = letra(it); c.letterSpacing = (it.espaciado || 0) + 'px'; c.textBaseline = 'middle'; c.textAlign = 'left'; c.lineJoin = 'round';
  // letra a letra: cada una con su sitio, su giro y su transparencia
  const PL = m.porLetra, BU = m.bucle, nt = PL || BU ? [...SEG.segment(q.lineas.join(''))].length : 0;
  const letras = f => {
    let i = 0; c.textAlign = 'center';
    q.lineas.forEach((l, j) => {
      const x0 = it.alinear === 'left' ? -q.w / 2 : it.alinear === 'right' ? q.w / 2 - q.anchos[j] : -q.anchos[j] / 2, y = -q.h / 2 + q.alto * (j + 0.5);
      for (const { segment: s, index } of SEG.segment(l)) {
        const a = c.measureText(l.slice(0, index)).width, w = c.measureText(s).width, n = i++; if (!s.trim()) continue; let dx = 0, dy = 0, r = 0, al = 1, e = 1;
        if (PL) { const z = lim(PL.x * (1 + nt * 0.12) * 1.6 - n * 0.12 * 1.6, 0, 1), u = CURVAS.sale(z); al = Math.min(1, z * 2.5); if (PL.tipo === 'letras') dy = (1 - u) * it.tam * 0.6; else if (PL.tipo === 'lluvia') dy = -(1 - CURVAS.rebote(z)) * it.tam * 3; else if (PL.tipo === 'salto') { e = Math.max(0, 1 + 2.7 * (z - 1) ** 3 + 1.7 * (z - 1) ** 2); dy = -Math.sin(z * Math.PI) * it.tam * 0.5; } else { r = (1 - u) * -2.5; e = 0.2 + 0.8 * u; } if (al <= 0) continue; }
        if (BU?.tipo === 'ola') dy += Math.sin(BU.t * 5 - n * 0.55) * it.tam * 0.16; else if (BU?.tipo === 'nervios') { const k = Math.floor(BU.t * 14); dx += (azar(k + n * 7) - 0.5) * it.tam * 0.09; dy += (azar(k + n * 13) - 0.5) * it.tam * 0.12; r += (azar(k + n * 3) - 0.5) * 0.18; } else if (BU?.tipo === 'arcoiris') { c.fillStyle = `hsl(${((BU.t * 120 - n * 22) % 360 + 360) % 360} 100% 62%)`; }
        c.save(); c.globalAlpha *= al; c.translate(x0 + a + w / 2 + dx, y + dy); if (r) c.rotate(r); if (e !== 1) c.scale(Math.max(e, 0.001), Math.max(e, 0.001)); f(s, 0, 0); c.restore();
      }
    });
  };
  const linea = f => {
    if (nt) return letras(f); let n = quedan;
    q.lineas.forEach((l, i) => {
      if (n <= 0) return; const s = n === Infinity ? l : l.slice(0, n); n -= l.length;
      f(s, it.alinear === 'left' ? -q.w / 2 : it.alinear === 'right' ? q.w / 2 - q.anchos[i] : -q.anchos[i] / 2, -q.h / 2 + q.alto * (i + 0.5));
    });
  };
  const sombra = () => { if (it.sombra > 0) { const tr = c.getTransform(), e = Math.hypot(tr.a, tr.b); c.shadowColor = it.sombraColor; c.shadowBlur = it.sombra * e; c.shadowOffsetX = c.shadowOffsetY = it.sombra * 0.25 * e; } };
  if (it.kar && it.kar !== 'no') return pintarKaraoke(c, it, q, tl, sombra);
  if (it.bordeAncho > 0) { c.save(); sombra(); c.strokeStyle = it.bordeColor; c.lineWidth = it.bordeAncho * 2; linea((s, x, y) => c.strokeText(s, x, y)); c.restore(); }
  c.save(); if (!(it.bordeAncho > 0)) sombra(); c.fillStyle = it.color; linea((s, x, y) => c.fillText(s, x, y)); c.restore();
}
// una forma que tapa: pixela o deja borroso lo que ya hay pintado debajo. El tamaño de los cuadros va en píxeles del proyecto: la vista previa y lo exportado salen iguales
function pintarTapa(c, it, k) {
  const W = c.canvas.width, H = c.canvas.height, m = c.getTransform(), e = Math.hypot(m.a, m.b) / k, f = (it.tapaF ?? 50) / 100, lado = Math.max(8, Math.min(it.fw, it.fh) * e), bo = it.tapa === 'borroso';
  c.save(); trazo(c, it.forma, it.fw, it.fh, it.radio); c.clip(); c.setTransform(1, 0, 0, 1, 0, 0);
  if (bo) { const a = capa('tapaA', W, H), b = capa('tapaB', W, H); a.ctx.drawImage(c.canvas, 0, 0); b.ctx.drawImage(a, 0, 0); b.ctx.filter = `blur(${(Math.max(4, lado * (0.02 + f * 0.13)) * k).toFixed(1)}px)`; b.ctx.globalCompositeOperation = 'copy'; b.ctx.drawImage(a, 0, 0); b.ctx.filter = 'none'; b.ctx.globalCompositeOperation = 'destination-over'; b.ctx.drawImage(b, 0, 0); b.ctx.drawImage(b, 0, 0); c.drawImage(b, 0, 0); }
  else {
    const n = Math.max(4, lado * (0.03 + f * 0.17)) * k, a = capa('tapaA', W / n, H / n); let x = c.canvas, w = W, h = H;
    for (let i = 0; w > (W / n) * 2.2; i++) { const q = capa('tapaP' + i, w / 2, h / 2); q.ctx.drawImage(x, 0, 0, w, h, 0, 0, w / 2, h / 2); x = q; w /= 2; h /= 2; }   // a mitades: así cada cuadro es la media de verdad de lo que tapa
    a.ctx.drawImage(x, 0, 0, w, h, 0, 0, W / n, H / n); c.imageSmoothingEnabled = false; c.drawImage(a, 0, 0, a.width * n, a.height * n);
  }
  c.restore();
}
function pintarForma(c, it, tl = 0) {
  if (it.prog) { const x = it.fw * lim(tl / it.dur, 0, 1), g = it.bordeAncho; c.beginPath(); c.rect(-it.fw / 2 - g, -it.fh / 2 - g, x + (x >= it.fw - .01 ? g * 2 : g), it.fh + g * 2); c.clip(); }
  trazo(c, it.forma, it.fw, it.fh, it.radio);
  if (it.relleno) { c.fillStyle = it.color; c.fill(); }
  const b = it.relleno ? it.bordeAncho : Math.max(4, it.bordeAncho);
  if (b > 0) { c.lineJoin = 'round'; c.strokeStyle = it.relleno ? it.bordeColor : it.color; c.lineWidth = b; c.stroke(); }
}
function pintarMedio(c, it, p, f, des, rgbExtra, t) {
  const { w, h, r } = tamMedio(it, p, f.w, f.h), fl = it.filtros || {}, mt = c.getTransform(), k = Math.hypot(mt.a, mt.b);
  let img = f.img, iw = f.w, ih = f.h;
  const ma = it.mascara?.tipo && it.mascara.tipo !== 'no' ? it.mascara : null, rgb = (fl.rgb || 0) + rgbExtra;
  if (fl.croma > 0) {
    const z = Math.min(1, 1920 / Math.max(iw, ih)), g = croma(img, Math.round(iw * z), Math.round(ih * z), it.cromaColor || '#00ff00', fl.croma);
    if (g) { img = g; iw = g.width; ih = g.height; }
  }
  const sx = r.i * iw, sy = r.a * ih, sw = iw * (1 - r.i - r.d), sh = ih * (1 - r.a - r.b);
  const fx = Object.entries(it.efectos || {}).filter(x => x[1] > 0);
  if (!(ma || fx.length || fl.vineta || fl.grano || fl.pixel || fl.calor || rgb > 0)) { c.filter = textoFiltro(fl, des, k); c.drawImage(img, sx, sy, sw, sh, -w / 2, -h / 2, w, h); c.filter = 'none'; return; }
  // con máscara o efectos: se pinta aparte, a la resolución justa, y luego se pone en su sitio
  const z = Math.min(k, 4096 / Math.max(w, h)), lw = Math.max(2, Math.round(w * z)), lh = Math.max(2, Math.round(h * z)), a = capa('a', lw, lh), x = a.ctx, filtro = textoFiltro(fl, des, z);
  if (fl.pixel > 0) {
    const n = 1 + fl.pixel / 100 * Math.min(lw, lh) / 12, pw = Math.max(2, Math.round(lw / n)), ph = Math.max(2, Math.round(lh / n)), b = capa('px', pw, ph);
    b.ctx.drawImage(img, sx, sy, sw, sh, 0, 0, pw, ph); x.imageSmoothingEnabled = false; x.filter = filtro; x.drawImage(b, 0, 0, lw, lh); x.imageSmoothingEnabled = true;
  } else { x.filter = filtro; x.drawImage(img, sx, sy, sw, sh, 0, 0, lw, lh); }
  x.filter = 'none';
  if (fl.calor) {
    const b = capa('tinte', lw, lh), y = b.ctx; y.drawImage(a, 0, 0); y.globalCompositeOperation = 'source-in'; y.fillStyle = fl.calor > 0 ? '#ff8a00' : '#0078ff'; y.fillRect(0, 0, lw, lh);
    x.globalCompositeOperation = 'soft-light'; x.globalAlpha = Math.abs(fl.calor) / 100 * 0.7; x.drawImage(b, 0, 0); x.globalAlpha = 1;
  }
  if (rgb > 0) {
    const d = rgb / 100 * 0.025 * lw, b = capa('rgb', lw, lh), y = b.ctx, o = capa('rgb2', lw, lh), u = o.ctx;
    for (const [col, dx] of [['#ff0000', -d], ['#00ff00', 0], ['#0000ff', d]]) {
      y.globalCompositeOperation = 'source-over'; y.clearRect(0, 0, lw, lh); y.drawImage(a, dx, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, lw, lh);
      y.globalCompositeOperation = 'destination-in'; y.drawImage(a, dx, 0); u.globalCompositeOperation = 'lighter'; u.drawImage(b, 0, 0);
    }
    const fr = Math.floor(t * 12); u.globalCompositeOperation = 'source-over';
    for (let i = 0; i < 4; i++) if (azar(fr * 9 + i) < rgb / 160) { const yy = Math.floor(azar(fr * 3 + i * 7) * lh * 0.9), hh = Math.ceil(azar(fr + i * 11) * lh * 0.08 + 2); u.drawImage(a, 0, yy, lw, hh, (azar(fr * 5 + i) - 0.5) * lw * 0.12, yy, lw, hh); }
    x.globalCompositeOperation = 'copy'; x.drawImage(o, 0, 0);
  }
  if (fl.grano > 0) {
    const fr = Math.floor(t * 24), g = lienzoGrano(), e = 512 * Math.max(0.5, lh / 1080); x.globalCompositeOperation = 'overlay'; x.globalAlpha = fl.grano / 100 * 0.5;
    const b = capa('gr', lw, lh), y = b.ctx; for (let yy = -azar(fr + 9) * e; yy < lh; yy += e) for (let xx = -azar(fr) * e; xx < lw; xx += e) y.drawImage(g, xx, yy, e, e);
    y.globalCompositeOperation = 'destination-in'; y.drawImage(a, 0, 0); x.drawImage(b, 0, 0); x.globalAlpha = 1;
  }
  if (fl.vineta > 0) { x.globalCompositeOperation = 'source-atop'; const g = x.createRadialGradient(lw / 2, lh / 2, Math.min(lw, lh) * 0.3, lw / 2, lh / 2, Math.hypot(lw, lh) / 2); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, `rgba(0,0,0,${fl.vineta / 100})`); x.fillStyle = g; x.fillRect(0, 0, lw, lh); }
  for (const [id, f2] of fx) { const g = efecto(id, a, t - it.pos, f2 / 100, lw, lh); if (g) { x.globalAlpha = 1; x.globalCompositeOperation = 'copy'; x.drawImage(g, 0, 0); } }
  if (ma) {
    const b = capa('masc', lw, lh), y = b.ctx, q = ma.tam ?? 0.8, cuad = ['circulo', 'corazon', 'estrella', 'rombo'].includes(ma.tipo), rec = ma.tipo === 'rect' || ma.tipo === 'redondo';
    const mw = cuad ? Math.min(lw, lh) * q : rec ? lw * q : lw, mh = cuad ? mw : rec ? lh * q : lh;
    if (ma.borde > 0) y.filter = `blur(${ma.borde / 100 * Math.min(lw, lh) * 0.15}px)`;
    y.save(); y.translate(lw / 2, lh / 2); y.fillStyle = '#fff'; trazo(y, rec ? 'rect' : ma.tipo, mw, mh, ma.tipo === 'redondo' ? Math.min(mw, mh) * 0.15 : 0); y.fill(); y.restore();
    x.globalCompositeOperation = ma.inv ? 'destination-out' : 'destination-in'; x.drawImage(b, 0, 0);
  }
  c.drawImage(a, -w / 2, -h / 2, w, h);
}

export function pintar(c, p, t, fuente, k) {
  c.setTransform(k, 0, 0, k, 0, 0); c.globalAlpha = 1; c.globalCompositeOperation = 'source-over'; c.filter = 'none'; c.imageSmoothingQuality = 'high';
  c.fillStyle = p.fondo.tipo === 'color' ? p.fondo.color : '#000'; c.fillRect(0, 0, p.w, p.h);
  const l = activos(t, p).filter(x => x.pi.tipo === 'visual' && !x.pi.oculta);
  // fondo con el propio vídeo desenfocado (para lo vertical en horizontal y al revés)
  if (p.fondo.tipo === 'desenfoque') for (const a of l) if (a.pi.principal && (a.it.tipo === 'video' || a.it.tipo === 'imagen')) {
    const f = fuente(a.it, t); if (!f) continue;
    const b = capa('fondo', p.w / 12, p.h / 12), q = Math.max(b.width / f.w, b.height / f.h) * 1.1, g = p.fondo.desenfoque * 2;
    b.ctx.drawImage(f.img, (b.width - f.w * q) / 2, (b.height - f.h * q) / 2, f.w * q, f.h * q);
    c.save(); c.filter = `blur(${(p.fondo.desenfoque * k).toFixed(1)}px) brightness(75%)`; if (a.tr && !a.tr.sale) c.globalAlpha = a.tr.x; c.drawImage(b, -g, -g, p.w + g * 2, p.h + g * 2); c.restore();
  }
  const W = Math.max(2, Math.round(p.w * k)), H = Math.max(2, Math.round(p.h * k)); let sale = null;
  const encima = (img, mez, al = 1) => { c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = al; c.globalCompositeOperation = mez || 'source-over'; c.drawImage(img, 0, 0); c.restore(); };
  for (let i = 0; i < l.length; i++) {
    const a = l[i], { it, tr, pi } = a;
    if (it.tipo === 'efecto') { capaEfecto(c, it, t, W, H, encima); continue; }
    if (!tr?.tipo.startsWith('gl:')) { elemento(c, p, a, t, fuente, k); continue; }
    // transición de la colección: cada clip se pinta entero aparte y la gráfica los mezcla
    const z = capa(tr.sale ? 'glA' : 'glB', W, H); z.ctx.setTransform(k, 0, 0, k, 0, 0); z.ctx.imageSmoothingQuality = 'high';
    elemento(z.ctx, p, { it: it.mezcla === 'source-over' ? it : { ...it, mezcla: 'source-over' }, pi, tr: null }, t, fuente, k); const s = l[i + 1];
    if (tr.sale && s && s.pi === pi && s.tr && !s.tr.sale && s.tr.tipo === tr.tipo) { sale = { pi, z }; continue; }
    const A = tr.sale ? z : sale?.pi === pi ? sale.z : null, B = tr.sale ? null : z, r = mezclar(tr.tipo, A, B, lim(tr.x, 0, 1), W, H); sale = null;
    if (r) encima(r, it.mezcla); else if (tr.x < 0.5 ? A : B) encima(tr.x < 0.5 ? A : B, it.mezcla);
  }
}
// una capa de efecto: cambia todo lo que tiene debajo
function capaEfecto(c, it, t, W, H, encima) {
  const tl = t - it.pos, sua = it.aDur || 0, al = lim(valor(it, 'opac', tl), 0, 1) * (it.aEntra === 'aparecer' && sua ? lim(tl / sua, 0, 1) : 1) * (it.aSale === 'aparecer' && sua ? lim((it.dur - tl) / sua, 0, 1) : 1); if (al < 0.003) return;
  const z = capa('fx', W, H); let r = null; z.ctx.drawImage(c.canvas, 0, 0, W, H, 0, 0, W, H);
  for (const [id, f] of Object.entries(it.efectos || {})) if (f > 0) { const g = efecto(id, z, tl, f / 100, W, H); if (g) { r = z; z.ctx.globalCompositeOperation = 'copy'; z.ctx.drawImage(g, 0, 0); } }
  if (r) encima(r, 'source-over', al);
}
function elemento(c, p, { it, tr }, t, fuente, k) {
  {
    const tl = t - it.pos, m = modTransicion(tr, p), an = animar(it, tl), op = lim(valor(it, 'opac', tl), 0, 1) * m.a * an.a;
    if (op > 0.002) {
      c.save(); if (m.clip) { c.beginPath(); m.clip(c); c.clip(); }
      let dx = m.dx + an.dx, dy = m.dy + an.dy, r = m.r + an.r + valor(it, 'rot', tl); const tb = it.filtros?.temblor || 0;
      if (tb) { const fr = Math.floor(t * 18); dx += (azar(fr) - 0.5) * tb * 0.8; dy += (azar(fr + 40) - 0.5) * tb * 0.8; r += (azar(fr + 80) - 0.5) * tb * 0.04; }
      c.globalAlpha = op; c.globalCompositeOperation = it.mezcla || 'source-over';
      c.translate(p.w / 2 + valor(it, 'x', tl) + dx, p.h / 2 + valor(it, 'y', tl) + dy); if (r) c.rotate(r * Math.PI / 180);
      const e = Math.max(0.001, valor(it, 'esc', tl) * m.e * an.e); m.des += an.des; c.scale(e * an.ex * (it.voltH ? -1 : 1), e * (it.voltV ? -1 : 1));
      if (it.tipo === 'texto' || it.tipo === 'forma') { if (m.des) c.filter = `blur(${(m.des * k).toFixed(1)}px)`; it.tipo === 'texto' ? pintarTexto(c, it, p, an, tl) : it.tapa && it.tapa !== 'no' ? pintarTapa(c, it, k) : pintarForma(c, it, tl); }
      else { const f = fuente(it, t); if (f) pintarMedio(c, it, p, f, m.des, m.rgb, t); }
      c.restore();
    }
    if (m.velo) { c.save(); c.globalAlpha = lim(m.velo.a, 0, 1); c.fillStyle = m.velo.c; c.fillRect(0, 0, p.w, p.h); c.restore(); }
  }
}
