// las plantillas de Documentos: que salgan, se guarden y vuelvan igual
//// - doc
const m = await import('./plantillas-doc.js'); OF.arch.abre(); await hasta(() => document.querySelectorAll('.plan button').length === m.PLANTILLAS.length); await espera(200); await foto('empezar'); document.querySelector('.volver')?.click();
for (const p of m.PLANTILLAS) { OF.ponPlantilla(p.id); await espera(150); const t = p.l.find(x => x[0] === 't' || x[0] === '1'); if (t) ok('sale ' + p.id, OF.H.textContent.includes(t[1])); await foto('pl_' + p.id); await ruta('$D\\pl_' + p.id + '.docx'); ok('guarda ' + p.id, await OF.g.guarda(true)); }
//// $D\pl_normas.docx
ok('vuelve', OF.H.textContent.includes('Fuera para siempre') && OF.H.querySelectorAll('table').length === 1);
