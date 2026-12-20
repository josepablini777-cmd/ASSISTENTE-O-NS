// PESTAÑA DESCARGAR: pegar un enlace o buscar en YouTube y bajarlo (vídeo, sonido, o con IA solo la voz o solo la música).
// Lo hace C# con yt-dlp (EditorBajar.cs); lo bajado entra en MEDIOS, listo para arrastrarlo a la línea.
import { on } from './nucleo.js';
import { pide } from './motor.js';

export const MODOS = [['video', '🎬', 'VÍDEO', 'El vídeo con su sonido (MP4, hasta 1080p)'], ['audio', '🎵', 'SONIDO', 'Solo el sonido (MP3)'], ['voz', '🎤', 'SOLO VOZ', 'Con IA: la voz sin la música (WAV)'], ['musica', '🎸', 'SOLO MÚSICA', 'Con IA: la música sin la voz (WAV)']];
const esEnlace = t => /^https?:\/\/\S+$/i.test(t.trim());
const mmss = s => s > 0 ? `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}` : '';

export function montarBajar({ h, boton, aviso, repinta, entranMedios, trabajo }) {
  const E = { texto: '', modo: 'video', resultados: null, buscando: false, hay: null, carpeta: '' }, bajadas = [];
  let n = 0, cola = Promise.resolve();
  const lista = h('div.bajadas');
  const cuantas = () => bajadas.filter(b => b.estado === 'bajando' || b.estado === 'ia').length;

  function pinta(b) {
    const mal = b.estado === 'mal', ok = b.estado === 'ok';
    b.el.className = 'baja' + (mal ? ' mal' : ok ? ' ok' : '');
    b.barra.style.width = (b.pct * 100).toFixed(1) + '%';
    b.nom.textContent = b.titulo; b.txt.textContent = b.txtE;
    b.x.style.display = b.estado === 'bajando' ? '' : 'none';
  }
  function nueva(url, titulo, modo) {
    const id = 'b' + (++n) + Date.now().toString(36), [, ico] = MODOS.find(m => m[0] === modo);
    const b = { id, url, titulo: titulo || url, modo, pct: 0, txtE: 'empezando…', estado: 'bajando' };
    b.barra = h('div'); b.nom = h('b'); b.txt = h('span');
    b.x = h('button.x', { title: 'Cancelar la descarga', onclick: () => pide('bajarCancelar', { id }) }, '✖');
    b.el = h('div.baja', {}, h('i', {}, ico), h('div.cuerpo', {}, b.nom, h('div.barra', {}, b.barra), b.txt), b.x);
    bajadas.unshift(b); lista.prepend(b.el); pinta(b);
    pide('bajar', { id, url, modo: modo === 'video' ? 'video' : 'audio' }).catch(e => { b.estado = 'mal'; b.txtE = '✖ ' + e.message; pinta(b); });
    return b;
  }
  // la IA va de una en una (es la misma que «Separar voz y música»)
  function conIa(b, m) {
    b.estado = 'ia'; b.txtE = 'esperando a la IA…'; pinta(b);
    cola = cola.then(async () => {
      try {
        b.txtE = 'separando con IA…'; pinta(b);
        await trabajo(b.modo === 'voz' ? 'SACAR SOLO LA VOZ' : 'SACAR SOLO LA MÚSICA', pide('separar', { medio: m.id }));
        const l = entranMedios(await pide('guardarSeparado', { medio: m.id, cual: b.modo }));
        b.estado = 'ok'; b.txtE = '✔ ya está en MEDIOS'; aviso(`«${l[0]?.nombre ?? b.titulo}» ya está en MEDIOS.`);
      } catch (e) { b.estado = 'mal'; b.txtE = '✖ ' + e.message; }
      pinta(b);
    });
  }
  on('cs:bajar', d => {
    const b = bajadas.find(x => x.id === d.id); if (!b) return;
    if (d.titulo) b.titulo = d.titulo;
    if (d.pct != null) b.pct = d.pct; if (d.txt) b.txtE = d.txt;
    if (d.error) { b.estado = 'mal'; b.txtE = d.error === 'cancelado' ? 'cancelada' : '✖ ' + d.error; if (d.error !== 'cancelado') aviso('No se ha podido bajar: ' + d.error, true); }
    if (d.fin) {
      const m = (d.medios || []).find(x => !x.error); b.pct = 1;
      if (!m) { b.estado = 'mal'; b.txtE = '✖ ' + (d.medios?.[0]?.error ?? 'no ha llegado nada'); }
      else if (b.modo === 'voz' || b.modo === 'musica') conIa(b, m);
      else { entranMedios([m]); b.estado = 'ok'; b.txtE = '✔ ya está en MEDIOS'; aviso(`«${m.nombre}» ya está en MEDIOS.`); }
    }
    pinta(b);
  });

  async function buscar() {
    const t = E.texto.trim(); if (!t) return aviso('Pega un enlace o escribe lo que buscas.', true);
    if (esEnlace(t)) { nueva(t, '', E.modo); E.texto = ''; repinta('bajar'); return; }
    E.buscando = true; E.resultados = null; repinta('bajar');
    try { E.resultados = await pide('buscarYt', { q: t }); } catch (e) { aviso(e.message, true); E.resultados = []; }
    E.buscando = false; repinta('bajar');
  }
  function fila(r) {
    return h('div.res', { title: r.titulo },
      h('div.foto', { style: { backgroundImage: `url("https://i.ytimg.com/vi/${r.id}/mqdefault.jpg")` } }, r.dur ? h('span.dur', {}, mmss(r.dur)) : null),
      h('div.cuerpo', {}, h('b', {}, r.titulo), h('span', {}, r.canal)),
      h('button.fuerte', { title: 'Bajar como ' + MODOS.find(m => m[0] === E.modo)[2].toLowerCase(), onclick: () => { nueva(r.id, r.titulo, E.modo); aviso('Bajando «' + r.titulo + '»…'); } }, '⬇'));
  }

  function panel() {
    if (E.hay === null) { E.hay = 'mirando'; pide('bajarHay').then(r => { E.hay = r.motor; E.carpeta = r.carpeta; repinta('bajar'); }).catch(() => { E.hay = false; repinta('bajar'); }); }
    if (E.hay === false) return [h('h2', {}, 'Descargar de internet'), h('p.nota', {}, 'Para bajar vídeos hace falta el motor de descargas (yt-dlp). Se baja una vez y ya está.'),
      boton('INSTALAR EL MOTOR', () => { pide('bajarMotor'); E.hay = null; aviso('Se abre el descargador para instalarlo. Cuando acabe, vuelve a esta pestaña.'); }, 'ancho fuerte'), boton('YA LO TENGO: MIRAR OTRA VEZ', () => { E.hay = null; repinta('bajar'); }, 'ancho')];
    const campo = h('input.campo', { value: E.texto, placeholder: 'Enlace o búsqueda', title: 'Pega un enlace (YouTube, TikTok, Twitter…) o escribe lo que buscas en YouTube', oninput: e => { E.texto = e.target.value; }, onkeydown: e => { if (e.key === 'Enter') buscar(); } });
    const ir = boton(esEnlace(E.texto) ? '⬇ BAJAR' : '🔍 BUSCAR', buscar, 'fuerte');
    campo.addEventListener('input', () => { ir.textContent = esEnlace(campo.value) ? '⬇ BAJAR' : '🔍 BUSCAR'; });
    const modos = h('div.modos', {}, ...MODOS.map(([k, i, t, x]) => h('button' + (k === E.modo ? '.si' : ''), { title: x, onclick: () => { E.modo = k; repinta('bajar'); } }, h('span', {}, i), h('b', {}, t))));
    const out = [h('h2', {}, 'Descargar de internet'), h('div.buscar', {}, campo, ir), modos,
      h('p.nota', {}, MODOS.find(m => m[0] === E.modo)[3] + '. Va a MEDIOS y a tu carpeta «' + (E.carpeta.split(/[\\/]/).filter(Boolean).pop() || 'Descargas') + '».')];
    if (bajadas.length) out.push(h('h2', {}, 'Descargas' + (cuantas() ? ` (${cuantas()} en marcha)` : '')), lista);
    if (E.buscando) out.push(h('p.nota', {}, 'Buscando en YouTube…'));
    else if (E.resultados) out.push(h('h2', {}, E.resultados.length ? 'Resultados' : 'No sale nada'), h('div.resultados', {}, ...E.resultados.map(fila)));
    if (E.hay === 'mirando') setTimeout(() => campo.isConnected && campo.focus(), 0);
    return out;
  }
  return { panel, nueva, bajadas, E };
}
