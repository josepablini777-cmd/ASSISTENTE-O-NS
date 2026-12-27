// las plantillas: que salgan enteras, sin errores, y se guarden
//// - hoja
const m = await import('./plantillas-hoja.js'); OF.arch.abre(); await hasta(() => document.querySelectorAll('.plan button').length === m.PLANTILLAS.length); await espera(200); await foto('empezar'); document.querySelector('.volver')?.click();
for (const p of m.PLANTILLAS) { OF.ponPlantilla(p.id); await espera(120); const mal = []; OF.H.celdas.forEach((o, k) => { if (o.v?.c) mal.push([k >> 14, k & 16383, o.v.c]); }); igual('sin errores: ' + p.id, mal, []); await foto('pl_' + p.id); await ruta('$D\\pl_' + p.id + '.xlsx'); ok('guarda ' + p.id, await OF.g.guarda(true)); }
//// $D\pl_gastos.xlsx
await hasta(() => document.querySelector('.dib svg')); ok('gráfico al volver', OF.H.dib.length === 1 && !!document.querySelector('.dib svg')); igual('lista', OF.L.listaDe(OF.H, 4, 2)?.l.length, 6); const a = OF.valor('G11'); OF.escribeEn('D5', '500'); igual('cuentas vivas', Math.round((OF.valor('G11') - a) * 100), 5000); await foto('pl_gastos_vuelta');
//// $D\pl_compra.xlsx
const q = OF.rect(5, 0), b = document.querySelector('#mesa').getBoundingClientRect(); await clic(b.left + q.x + q.w / 2, b.top + q.y + q.h / 2); igual('casilla', OF.valor('A6'), '☑'); ok('en el carro', OF.valor('E23') > 5, OF.valor('E23')); OF.elige('A7'); await tecla(' '); igual('con espacio', OF.valor('A7'), '☑');
