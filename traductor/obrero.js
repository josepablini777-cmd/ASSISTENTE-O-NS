// El traductor de Firefox (Bergamot, MPL-2.0) en un hilo aparte. bergamot-translator.js es de Mozilla y no se toca.
// Los modelos van de un idioma a otro y siempre pasan por el inglés: japonés -> español = jaen + enes.
importScripts('bergamot-translator.js');
const SITIO = 'https://modelos.c00l/', ALINEA = { model: 256, lex: 64, vocab: 64 };
let motor, servicio; const modelos = {};
const bajar = async n => { const r = await fetch(SITIO + n); if (!r.ok) throw new Error('falta ' + n); return r.arrayBuffer(); };

async function arrancar() {
  if (motor) return;
  const wasmBinary = await bajar('motor.wasm');
  motor = await new Promise((bien, mal) => {
    const m = loadBergamot({ INITIAL_MEMORY: 41943040, print() {}, wasmBinary, onAbort() { mal(new Error('el motor no arranca')); }, onRuntimeInitialized: async () => { await Promise.resolve(); bien(m); } });
  });
  servicio = new motor.BlockingService({ cacheSize: 0 });
}
async function modelo(par) {
  if (modelos[par]) return modelos[par];
  const m = {};
  for (const t of ['model', 'lex', 'vocab']) {
    const b = await bajar(par + '.' + t); m[t] = new motor.AlignedMemory(b.byteLength, ALINEA[t]); m[t].getByteArrayView().set(new Uint8Array(b));
  }
  const v = new motor.AlignedMemoryList(); v.push_back(m.vocab);
  const conf = { 'beam-size': 1, normalize: '1.0', 'word-penalty': 0, 'max-length-break': 128, 'mini-batch-words': 1024, workspace: 128, 'max-length-factor': '2.0', 'skip-cost': true, 'cpu-threads': 0, quiet: true, 'quiet-translation': true, 'gemm-precision': 'int8shiftAlphaAll', alignment: 'soft' };
  const n = ' '.repeat(12), txt = '\n' + Object.entries(conf).map(([k, x]) => `${n}${k}: ${x}\n`).join('') + n;
  return modelos[par] = new motor.TranslationModel(par.slice(0, 2), par.slice(2), txt, m.model, m.lex, v, null);
}
async function traducir(de, textos) {
  await arrancar();
  const l = de === '>en' ? [await modelo('esen')] : de[0] === '>' ? [await modelo('esen'), await modelo('en' + de.slice(1))] : de === 'en' ? [await modelo('enes')] : [await modelo(de + 'en'), await modelo('enes')];
  const ms = new motor.VectorString(), op = new motor.VectorResponseOptions(); let r;
  try {
    for (const t of textos) { ms.push_back(t); op.push_back({ qualityScores: false, alignment: false, html: false }); }
    r = l.length === 1 ? servicio.translate(l[0], ms, op) : servicio.translateViaPivoting(l[0], l[1], ms, op);
    return textos.map((_, i) => r.get(i).getTranslatedText());
  } finally { ms.delete(); op.delete(); r && r.delete(); }
}
let cola = Promise.resolve();
onmessage = e => {
  const { id, de, textos } = e.data;
  cola = cola.then(async () => { try { postMessage({ id, textos: textos.length ? await traducir(de, textos) : [] }); } catch (x) { postMessage({ id, error: String(x && x.message || x) }); } });
};
