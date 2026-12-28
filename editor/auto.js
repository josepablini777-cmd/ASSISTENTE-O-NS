// LO AUTOMÁTICO: subtítulos con IA (Whisper, lo hace C#: EditorSubs.cs), QUITAR SILENCIOS y GRABAR TU VOZ con el micro.
// Las cuentas (juntar palabras en frases, buscar silencios) están separadas de la pantalla para poder probarlas.
import { S, on, cambiar, elegidos, elegir, crear, medio, pista, fin, total, reloj, lim, esMedio, buscarPista, quitarTrozos, ponerSubtitulos } from './nucleo.js';
import * as M from './motor.js';
import { pide, dir, CLAVE, ir } from './motor.js';

// ---------- palabras -> frases ----------
// palabras: [[a, b, texto], ...] ya en segundos de la línea. max = letras por subtítulo; pocas = palabras como mucho (0 = da igual)
export function agrupar(palabras, max = 42, pocas = 0) {
  const frases = []; let f = [];
  const largo = l => l.reduce((n, p) => n + p[2].length + 1, -1);
  for (const [i, p] of palabras.entries()) {
    f.push(p); const s = palabras[i + 1];
    if (!s || s[0] - p[1] > 0.6 || /[.?!…]["»)]?$/.test(p[2])) { frases.push(f); f = []; }
  }
  const r = [];
  for (const q of frases) {
    // en partes parecidas (que no quede una palabra suelta en la última) y, si se puede, por una coma
    let quedan = q;
    while (quedan.length) {
      const n = Math.max(Math.ceil(largo(quedan) / max), pocas ? Math.ceil(quedan.length / pocas) : 1, Math.ceil((quedan.at(-1)[1] - quedan[0][0]) / 7)); if (n <= 1) { r.push(quedan); break; }
      const meta = largo(quedan) / n; let k = 1, mejor = 1, nota = 1e9;
      for (; k < quedan.length; k++) { const t = largo(quedan.slice(0, k)); if (k > 1 && (t > max || pocas && k > pocas)) break; const v = Math.abs(t - meta) - (/[,;:]$/.test(quedan[k - 1][2]) ? max * 0.3 : 0) + (/^(de|del|a|al|el|la|los|las|un|una|y|o|que|en|con|por|para|su|mi|tu|se|no)$/i.test(quedan[k - 1][2]) ? max * 0.12 : 0); if (v < nota) { nota = v; mejor = k; } }
      r.push(quedan.slice(0, mejor)); quedan = quedan.slice(mejor);
    }
  }
  // cada uno se queda un poco más para que dé tiempo a leerlo, sin pisar al siguiente
  return r.map((l, i) => { const a = l[0][0], sig = r[i + 1]?.[0][0] ?? 1e9, b = Math.min(sig, Math.max(l.at(-1)[1] + (pocas ? 0.12 : 0.35), a + (pocas ? 0.25 : 0.9))); return { a, b: Math.max(b, a + 0.05), t: l.map(p => p[2]).join(' '), p: l.map(p => p[0]) }; });
}

// ---------- silencios ----------
const pc = (o, p) => o[Math.min(o.length - 1, Math.floor(o.length * p))];
// niv = volumen cada 20 ms (dB + 100). El corte entre «suena» y «no suena»: entre el ruido de fondo y la voz, según la fuerza (0..100)
export function corteDe(niv, fuerza = 50) { const o = Uint8Array.from(niv).sort(), bajo = Math.max(20, pc(o, 0.1)), alto = pc(o, 0.95); return { corte: bajo + (alto - bajo) * (0.1 + 0.7 * fuerza / 100), claro: alto - bajo >= 8 }; }
// los trozos [a, b] de la línea de tiempo que se quitan de un clip
export function silencios(it, niv, { fuerza = 50, min = 0.5, margen = 0.12 } = {}, fps = S.p.fps) {
  const i0 = Math.floor(it.ini * 50), i1 = Math.min(niv.length, Math.ceil((it.ini + it.dur * it.vel) * 50)), l = niv.subarray(i0, i1); if (l.length < 10) return [];
  const { corte, claro } = corteDe(l, fuerza); if (!claro) return [];
  const suena = Array.from(l, v => v > corte);
  for (let i = 0; i < suena.length;) { let j = i; while (j < suena.length && suena[j] === suena[i]) j++; if (suena[i] && j - i < 3) suena.fill(false, i, j); i = j; }   // un clic suelto no cuenta
  const r = [], t = f => it.pos + (Math.max(0, (i0 + f) / 50 - it.ini)) / it.vel, A = x => Math.ceil(x * fps - 1e-6) / fps, B = x => Math.floor(x * fps + 1e-6) / fps;
  for (let i = 0; i < suena.length;) {
    let j = i; while (j < suena.length && suena[j] === suena[i]) j++;
    if (!suena[i]) { const pri = i === 0, ult = j === suena.length; let a = pri ? it.pos : A(t(i) + margen), b = ult ? fin(it) : B(t(j) - margen); if ((ult ? fin(it) : t(j)) - (pri ? it.pos : t(i)) >= min && b - a >= 0.1) r.push([a, b]); }
    i = j;
  }
  return r;
}
export async function nivelesDe(m) { await pide('niveles', { medio: m.id }); const r = await fetch(dir('niv', m.id)); if (!r.ok) throw new Error('no se ha podido leer el sonido'); return new Uint8Array(await r.arrayBuffer()); }

// ---------- la pantalla ----------
export function montarAuto({ h, boton, aviso, cajon, cerrarCajon, trabajo, repinta, propiedades, entranMedios, estiloDe, guardarPrefs }) {
  const pref = (k, v) => (S.prefs.auto ??= {})[k] ?? v, ponPref = (k, v) => { (S.prefs.auto ??= {})[k] = v; guardarPrefs(); };
  const conSonido = it => esMedio(it) && medio(it.medio)?.audio && !medio(it.medio).falta && !medio(it.medio).roto;
  const grupo = (l, k, def, f) => h('div.grupo', {}, ...l.map(([v, t, x]) => h('button' + (pref(k, def) === v ? '.si' : ''), { title: x || '', onclick: () => { ponPref(k, v); f(); } }, t)));

  // ===== subtítulos automáticos =====
  const IDIOMAS = [['es', 'Español'], ['auto', 'Detectar solo'], ['en', 'Inglés'], ['ca', 'Catalán'], ['gl', 'Gallego'], ['eu', 'Euskera'], ['pt', 'Portugués'], ['fr', 'Francés'], ['it', 'Italiano'], ['de', 'Alemán'], ['ja', 'Japonés'], ['ko', 'Coreano'], ['zh', 'Chino'], ['ru', 'Ruso']];
  // qué se escucha: los clips elegidos o, si no hay ninguno con sonido, todos (los efectos de sonido cortos, no)
  const queOir = () => { const l = elegidos().filter(conSonido); return l.length ? l : S.p.items.filter(x => conSonido(x) && (x.vol > 0 || x.claves.vol) && x.voz !== 'sinvoz' && !pista(x.pista).muda && x.dur > 1); };
  function panelSubs() {
    const re = () => repinta('subtitulos'), sel = elegidos().filter(conSonido).length;
    return [h('h2', {}, '✨ Subtítulos automáticos'),
      h('p.nota', {}, sel ? `Escucha ${sel === 1 ? 'el clip elegido' : `los ${sel} clips elegidos`} y escribe lo que se dice.` : 'Escucha todo el vídeo y escribe lo que se dice. Si eliges un clip, solo ese.'),
      h('div.fila', {}, h('label', {}, 'Idioma'), h('select', { onchange: e => ponPref('idioma', e.target.value) }, ...IDIOMAS.map(([v, t]) => h('option', { value: v, selected: v === pref('idioma', 'es') }, t)))),
      grupo([['frases', 'FRASES', 'Una frase cada vez, como en el cine'], ['cortos', 'CORTOS (TIKTOK)', 'Dos o tres palabras grandes cada vez'], ['karaoke', 'KARAOKE', 'Tres o cuatro palabras, y la que se dice se pinta de color']], 'forma', 'frases', re),
      grupo([['buena', 'CALIDAD BUENA', 'Se equivoca menos (baja 547 MB la primera vez)'], ['rapida', 'RÁPIDA', 'Para PC sin tarjeta gráfica buena (baja 181 MB la primera vez)']], 'modelo', 'buena', re),
      h('button.ancho.fuerte', { onclick: () => crearSubs() }, 'CREAR SUBTÍTULOS')];
  }
  const confirmar = (titulo, texto, si) => new Promise(r => cajon(titulo, [h('p', {}, texto)], [boton('CANCELAR', () => { cerrarCajon(); r(false); }), boton(si, () => { cerrarCajon(); r(true); }, 'fuerte')]));
  async function crearSubs(sinPreguntar = false) {
    const l = queOir(), modelo = pref('modelo', 'buena'), idioma = pref('idioma', 'es'), kara = pref('forma', 'frases') === 'karaoke', cortos = kara || pref('forma', 'frases') === 'cortos', tipoS = kara ? 'karaoke' : cortos ? 'cortos' : 'frases'; if (!l.length) { aviso('No hay ningún clip con sonido en la línea.', true); return 0; }
    try {
      const q = await pide('subsHay', { modelo });
      if (!q.listo) { if (!sinPreguntar && !await confirmar('Subtítulos automáticos', `La primera vez hay que bajar la IA que escucha (${q.mb} MB). Se queda en tu PC: después funciona sin internet y nada de lo que grabas sale de aquí.`, 'BAJAR')) return 0; await trabajo('BAJANDO LA IA DE SUBTÍTULOS', pide('subsInstalar', { modelo })); }
      if (S.toca) ir(S.t, false);
      // de cada archivo se escucha una vez el trozo que se usa, aunque esté cortado en muchos clips
      const usos = new Map(); for (const it of l) { const k = it.medio + '|' + it.voz, a = it.ini, b = it.ini + it.dur * it.vel, u = usos.get(k); if (u) { u.a = Math.min(u.a, a); u.b = Math.max(u.b, b); } else usos.set(k, { m: medio(it.medio), voz: it.voz, a, b }); }
      let n = 0; for (const u of usos.values()) u.pal = await trabajo(`CREANDO SUBTÍTULOS${usos.size > 1 ? ` (${++n} de ${usos.size})` : ''}`, pide('transcribir', { medio: u.m.id, voz: u.voz, a: Math.floor(u.a * 10) / 10, b: Math.min(u.m.dur, Math.ceil(u.b * 10) / 10), idioma, modelo }));
      const alto = S.p.h > S.p.w * 1.1, max = cortos ? 18 : alto ? 28 : 42; let subs = [];
      for (const it of [...l].sort((a, b) => a.pos - b.pos)) {
        const z = it.ini + it.dur * it.vel, pal = usos.get(it.medio + '|' + it.voz).pal.filter(([a, b]) => (a + b) / 2 >= it.ini && (a + b) / 2 < z).map(([a, b, t]) => [it.pos + Math.max(0, a - it.ini) / it.vel, Math.min(fin(it), it.pos + (b - it.ini) / it.vel), t]);
        subs.push(...pal);
      }
      subs = agrupar(subs, max, kara ? 4 : cortos ? 3 : 0); if (!subs.length) { aviso('No he oído a nadie hablar ahí.', true); return 0; }
      const m = Math.min(S.p.w, S.p.h), viejo = S.p.items.find(x => x.auto && x.auto === tipoS), estilo = viejo ? estiloDe(viejo) : cortos ? { fuente: 'Arial Black', negrita: false, tam: Math.round(m * .095), bordeAncho: Math.round(m * .012), y: Math.round(S.p.h * (alto ? .18 : .3)), aEntra: kara ? 'no' : 'pop', aDur: .12, ...(kara ? { kar: 'caja', karColor: '#e5203a', bordeAncho: 0, sombra: 20 } : {}) } : {};
      const dentro = x => l.some(it => x.pos + x.dur / 2 >= it.pos && x.pos + x.dur / 2 < fin(it)), antes = S.p.items.filter(x => x.auto && x.auto !== 'letra' && dentro(x)).length;
      cambiar(() => { S.p.items = S.p.items.filter(x => !(x.auto && x.auto !== 'letra' && dentro(x))); }, 'subsauto'); ponerSubtitulos(subs, { ...estilo, auto: tipoS }, 'subsauto');
      repinta('subtitulos'); aviso(`${subs.length} subtítulos puestos${antes ? ' (en lugar de los automáticos de antes)' : ''}. Repásalos a la izquierda: a veces se equivoca en alguna palabra.`); return subs.length;
    } catch (e) { cerrarCajon(); aviso(e.message === 'cancelado' ? 'Cancelado.' : e.message, e.message !== 'cancelado'); return 0; }
  }

  // ===== quitar silencios =====
  async function verSilencios(it) {
    if (!it || !conSonido(it)) return aviso('Elige primero un clip con sonido.', true); if (pista(it.pista).bloqueada) return aviso('Esa pista está bloqueada (el candado).', true); if (S.toca) ir(S.t, false);
    cajon('Quitar silencios', [h('p.nota', {}, 'Escuchando el clip…')]); let niv; try { niv = await nivelesDe(medio(it.medio)); } catch (e) { cerrarCajon(); return aviso(e.message, true); }
    const o = { fuerza: pref('silF', 50), min: pref('silM', .5), margen: pref('silG', .12) }, W = 1000, A = 110, cv = h('canvas.sil', { width: W, height: A }), txt = h('p.sil', {}), ok = boton('QUITAR', () => { ponPref('silF', o.fuerza); ponPref('silM', o.min); ponPref('silG', o.margen); cerrarCajon(); const t = tr.reduce((s, [a, b]) => s + b - a, 0); quitarTrozos(it, tr); propiedades(); aviso(`Quitados ${tr.length} silencios: el vídeo dura ${reloj(t, 1)} menos. Con Ctrl+Z vuelve.`); }, 'fuerte'); let tr = [];
    const re = () => {
      tr = silencios(it, niv, o); const c = cv.getContext('2d'), ac = getComputedStyle(document.body).getPropertyValue('--acento'), t = tr.reduce((s, [a, b]) => s + b - a, 0), todo = t > it.dur - .15;
      c.clearRect(0, 0, W, A); c.fillStyle = 'rgba(255,60,60,.28)'; for (const [a, b] of tr) c.fillRect((a - it.pos) / it.dur * W, 0, Math.max(1, (b - a) / it.dur * W), A);
      const i0 = it.ini * 50, n = it.dur * it.vel * 50; for (let x = 0; x < W; x += 2) { let v = 0; const f0 = Math.floor(i0 + x / W * n), f1 = Math.max(f0 + 1, Math.floor(i0 + (x + 2) / W * n)); for (let f = f0; f < f1; f++) v = Math.max(v, niv[f] || 0); const q = Math.max(1, (v - 30) / 70 * A * .9), T = it.pos + (x + 1) / W * it.dur; c.fillStyle = tr.some(([a, b]) => T >= a && T < b) ? '#a55' : ac; c.fillRect(x, (A - q) / 2, 1.4, q); }
      txt.textContent = !tr.length ? 'Con estos ajustes no hay silencios que quitar.' : todo ? 'Aquí no suena nada: no se puede quitar todo el clip.' : `Se quitan ${tr.length} silencios (lo rojo). El clip pasa de ${reloj(it.dur, 1)} a ${reloj(it.dur - t, 1)}.`; ok.disabled = !tr.length || todo;
    };
    const d = (n, k, a, b, paso, u, x) => { const s = h('span.val', {}), r = h('input', { type: 'range', min: a, max: b, step: paso, value: o[k], title: x, oninput: () => { o[k] = +r.value; s.textContent = o[k] + u; re(); } }); s.textContent = o[k] + u; return h('div.fila', {}, h('label', {}, n), r, s); };
    cajon('Quitar silencios', [cv, txt, d('Cuánto quita', 'fuerza', 0, 100, 5, ' %', 'Más alto: también quita los ratos con ruido flojo'), d('Silencio de', 'min', .2, 2, .1, ' s o más', 'Las pausas más cortas se dejan'), d('Deja aire', 'margen', .04, .5, .02, ' s', 'Lo que se deja antes y después de cada frase'), h('p.nota', {}, pista(it.pista).principal ? 'Los textos y lo demás que haya encima se mueven con el vídeo.' : 'Lo que viene detrás en su pista se acerca.')], [boton('CANCELAR', cerrarCajon), ok]); re();
  }

  // ===== grabar tu voz =====
  let G = null, miMicro = '';   // miMicro = el elegido en c00lgui: el que sale si aquí no se ha elegido ninguno
  const MAL = e => e.name === 'NotFoundError' ? 'No encuentro ningún micrófono.' : e.name === 'NotAllowedError' ? 'Windows no deja usar el micrófono.' : e.name === 'NotReadableError' ? 'Otro programa está usando el micrófono.' : e.message;
  async function abrirMicro(oir) {
    const pedir = id => navigator.mediaDevices.getUserMedia({ audio: { ...(id ? { deviceId: { exact: id } } : {}), channelCount: 1, echoCancellation: oir, noiseSuppression: true, autoGainControl: true } });
    let st = await pedir(); const l = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === 'audioinput' && d.deviceId !== 'communications'), suyo = pref('micro', ''), q = suyo ? l.find(d => d.label === suyo) : miMicro && l.find(d => d.label.startsWith(miMicro));   // por nombre: los códigos cambian cada vez
    if (q && q.label !== st.getAudioTracks()[0].label) { st.getTracks().forEach(t => t.stop()); st = await pedir(q.deviceId); }
    const ac = new AudioContext({ sampleRate: 48000 }); await ac.audioWorklet.addModule(M.VOZ_PROC); const n = new AudioWorkletNode(ac, 'graba-c00l', { numberOfOutputs: 1 }); ac.createMediaStreamSource(st).connect(n); n.connect(ac.destination); await ac.resume(); return { st, ac, n, lista: l };
  }
  const cerrarMicro = x => { try { x?.st.getTracks().forEach(t => t.stop()); x?.ac.close(); } catch { } };
  async function verGrabar() {
    if (G) return; if (S.toca) ir(S.t, false); G = { mic: null }; miMicro = await pide('microPermiso', { si: true }) || '';
    const nivel = h('div'), estado = h('p.nota', {}, 'Abriendo el micrófono…'), sel = h('select', { onchange: async () => { ponPref('micro', sel.value); await abre(); } }), oir = h('input', { type: 'checkbox', checked: pref('oir', false), onchange: async () => { ponPref('oir', oir.checked); await abre(); } }), ok = boton('● GRABAR', () => empezar(), 'fuerte'); ok.disabled = true;
    const abre = async () => {
      cerrarMicro(G?.mic); if (!G) return; G.mic = null; ok.disabled = true;
      try { const x = await abrirMicro(oir.checked); if (!G) return cerrarMicro(x); G.mic = x; const act = x.st.getAudioTracks()[0].label; sel.replaceChildren(...x.lista.map(d => h('option', { value: d.label, selected: d.label === act }, d.label || 'Micrófono'))); x.n.port.onmessage = e => { const v = pico(e.data); nivel.style.width = Math.min(100, v * 140) + '%'; }; estado.textContent = 'Habla: la barra se tiene que mover. Empieza a grabar donde está el cabezal (' + reloj(S.t, 1) + ').'; ok.disabled = false; }
      catch (e) { estado.replaceChildren(MAL(e) + ' ', e.name === 'NotAllowedError' ? boton('ABRIR LOS AJUSTES DE WINDOWS', () => pide('microAjustes')) : ''); }
    };
    const cierra = () => { cerrarMicro(G?.mic); G = null; pide('microPermiso', { si: false }); cerrarCajon(); }; G.cierra = cierra;
    cajon('Grabar tu voz', [h('div.fila', {}, h('label', {}, 'Micrófono'), sel), h('div.barra', {}, nivel), estado, h('label.fila', {}, oir, h('span', {}, 'Oír el vídeo mientras grabo (ponte auriculares, o se colará en la grabación)'))], [S.info.decir && boton('SIN MICRO: QUE LO DIGA UNA VOZ', () => { cierra(); verLeer(); }), boton('CANCELAR', cierra), ok].filter(Boolean)); await abre();
  }
  // ===== que lo diga una voz (la hace C#: Nucleo\VozLee.cs) =====
  // de = el elemento de texto del que sale: la voz empieza con él, y él dura lo que la voz
  async function verLeer(texto = '', de = null) {
    const q = await pide('leerVoces'), ta = h('textarea', { rows: 5, value: texto, placeholder: 'Escribe lo que tiene que decir' }); if (!q.voces.length) return aviso('Este Windows no tiene ninguna voz. En c00lgui, abre «Que lo diga» y baja las naturales.', true);
    const hay = q.voces.map(v => v[0]), va = pref('leerVoz', q.cual), voz = h('select', {}, ...q.voces.map(([v, n]) => h('option', { value: v, selected: v === (hay.includes(va) ? va : hay[0]) }, n))), vel = h('select', {}, ...[['0.85', 'Lenta'], ['1', 'Normal'], ['1.15', 'Rápida'], ['1.35', 'Muy rápida']].map(([v, n]) => h('option', { value: v, selected: v === pref('leerVel', '1') }, n)));
    const ok = boton('PONERLO', () => leer(ta.value, voz.value, +vel.value, de, ok), 'fuerte');
    cajon('Que lo diga una voz', [ta, h('div.fila', {}, h('label', {}, 'Voz'), voz), h('div.fila', {}, h('label', {}, 'Velocidad'), vel), h('p.nota', {}, q.faltan ? `Hay voces que suenan a persona (${q.mb} MB): se bajan en c00lgui, en «Que lo diga».` : 'Se hace en tu PC. ' + (de ? 'El texto durará lo que tarde en decirse.' : 'Se pone donde está el cabezal.'))], [boton('CANCELAR', cerrarCajon), ok]); ta.focus();
  }
  async function leer(texto, voz, vel, de, ok) {
    if (!texto.trim()) return aviso('Escribe algo primero.', true); if (ok) { ok.disabled = true; ok.textContent = 'HACIÉNDOLO…'; } ponPref('leerVoz', voz); ponPref('leerVel', vel + '');
    try { const [m] = entranMedios([await pide('leerVoz', { texto, voz, vel })]); if (!m) return; const t = de ? de.pos : S.t, it = crear('audio', { medio: m.id, dur: m.dur, pos: t }); cambiar(() => { it.pista = buscarPista(it, t); S.p.items.push(it); if (de) de.dur = Math.max(.5, m.dur); }); elegir(it.id); cerrarCajon(); aviso('Ya está en la línea. En la pestaña VOCES puedes cambiarla.'); return it; }
    catch (e) { aviso(e.message, true); if (ok) { ok.disabled = false; ok.textContent = 'PONERLO'; } }
  }
  const pico = f => { let m = 0; for (const v of f) { const a = v < 0 ? -v : v; if (a > m) m = a; } return m; };
  async function empezar() {
    const x = G?.mic; if (!x) return; const g = G; g.graba = true; g.trozos = []; g.n = 0; cerrarCajon(); document.body.classList.add('grabando'); const barra = document.querySelector('#rec'), hora = h('b', {}, '3'), nivel = h('div');
    barra.replaceChildren(h('i', {}, '●'), hora, h('div.barra', {}, nivel), boton('■ PARAR', () => parar(), 'fuerte')); barra.hidden = false; const t0 = S.t; g.pos = t0;
    for (const k of [3, 2, 1]) { hora.textContent = 'Empieza en ' + k + '…'; await new Promise(r => setTimeout(r, S.info.prueba ? 60 : 800)); if (G !== g || g.fuera) return; }
    M.callar(!pref('oir', false));
    // el vídeo echa a andar con el primer trozo que llega del micro: así van a la vez
    x.n.port.onmessage = e => { if (!g.graba) return; if (!g.va) { g.va = true; if (total() > t0 + .05) ir(t0, true); return; } g.trozos.push(e.data); g.n += e.data.length; const v = pico(e.data); g.max = Math.max(g.max || 0, v); nivel.style.width = Math.min(100, v * 140) + '%'; hora.textContent = 'Grabando ' + reloj(g.n / 48000, 1); };
  }
  async function parar(tirar = false) {
    const g = G; if (!g?.graba) return; g.graba = false; g.fuera = true; if (S.toca) ir(S.t, false); M.callar(false); cerrarMicro(g.mic); G = null; pide('microPermiso', { si: false }); document.body.classList.remove('grabando'); document.querySelector('#rec').hidden = true;
    if (tirar || g.n < 9600) return aviso(tirar ? 'Grabación tirada.' : 'Era demasiado corta: no se ha guardado.');
    const r = await fetch(`/${CLAVE}/voz`, { method: 'POST', body: wav(g.trozos, g.n) }), [m] = entranMedios([await r.json()]); if (!m) return;
    const it = crear('audio', { medio: m.id, dur: m.dur, pos: g.pos }); cambiar(() => { it.pista = buscarPista(it, it.pos); S.p.items.push(it); }); elegir(it.id); ir(g.pos, false);
    aviso(g.max < .01 ? 'Guardada, pero casi no se oye nada: mira si el micrófono está apagado o es otro.' : 'Tu voz está en la línea. En la pestaña VOCES puedes quitarle el ruido.', g.max < .01); return it;
  }
  function wav(trozos, n) { const b = new ArrayBuffer(44 + n * 2), v = new DataView(b), t = (p, s) => [...s].forEach((c, i) => v.setUint8(p + i, c.charCodeAt(0))); t(0, 'RIFF'); v.setUint32(4, 36 + n * 2, true); t(8, 'WAVEfmt '); v.setUint32(16, 16, true); v.setUint16(20, 1, true); v.setUint16(22, 1, true); v.setUint32(24, 48000, true); v.setUint32(28, 96000, true); v.setUint16(32, 2, true); v.setUint16(34, 16, true); t(36, 'data'); v.setUint32(40, n * 2, true); const s = new Int16Array(b, 44); let p = 0; for (const f of trozos) for (const x of f) s[p++] = Math.max(-1, Math.min(1, x)) * 32767; return b; }
  // mientras se graba, el teclado solo sirve para parar
  addEventListener('keydown', e => { if (!G) return; if (G.graba) { e.preventDefault(); e.stopImmediatePropagation(); if (e.key === ' ' || e.key === 'Enter') parar(); else if (e.key === 'Escape') parar(true); } }, true);
  return { panelSubs, crearSubs, verSilencios, verGrabar, verLeer, leer, empezar, parar, cerrar: () => { if (G && !G.graba) G.cierra(); }, get grabando() { return !!G?.graba; }, get micro() { return G?.mic; } };
}
