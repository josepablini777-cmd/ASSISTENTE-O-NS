// que ningún archivo .js tenga una errata: se carga cada uno por su cuenta y se dice dónde está el fallo
//// - doc
const E = new Set(); addEventListener('error', e => { if (e.filename) { E.add(e.message + ' ' + e.filename.split('/').pop().replace(/\?.*/, '') + ':' + e.lineno + ':' + e.colno); e.preventDefault(); } });
await Promise.all('comun iconos cinta dibujo graficos pptx disenos anima pase formatos formulas libro docx'.split(' ').map(n => new Promise(s => { const t = document.createElement('script'); t.type = 'module'; t.src = n + '.js?s'; t.onload = t.onerror = s; document.head.append(t); setTimeout(s, 4000); }))); ok('sin erratas', !E.size, [...E].join(' | '));
