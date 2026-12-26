//// - pres
const { PLANTILLAS } = await import('./disenos.js'); const q = PLANTILLAS.find(p => p.id === 'quiz').l, f = PLANTILLAS.find(p => p.id === 'fotos').l; const N = (id, d, l) => PLANTILLAS.push({ id, n: id, que: '', d, l });
N('a1', 'caramelo', q.slice(0, 1)); N('a2', 'atardecer', q.slice(0, 1)); N('a3', 'folio', q); N('a4', 'caramelo', q.slice(0, 2)); N('a5', 'caramelo', q.slice(0, 3)); N('a6', 'folio', f); N('a7', 'atardecer', f.slice(0, 2)); N('a8', 'c00l', q.slice(0, 1)); N('a9', 'folio', q.slice(1));
for (let i = 1; i < 10; i++) { OF.ponPlantilla('a' + i); await ruta('$D\\a' + i + '.pptx'); await OF.g.guarda(true); }
