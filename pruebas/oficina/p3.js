// una de PowerPoint de verdad: verla, guardarla sin tocar, cambiarla y que lo demás siga igual
//// $D\powerpoint.pptx
await espera(500); const P = OF.P; igual('cinco', P.dias.length, 5); for (let i = 0; i < 5; i++) { OF.ve(i); await espera(120); await foto('ppt' + (i + 1)); }
const antes = Object.fromEntries(P.z.t); P.sale(); const cam = [...P.z.t].filter(([k, v]) => antes[k] !== v).map(q => q[0]); igual('sin tocar no cambia nada', cam, []); await ruta('$D\\igual.pptx'); ok('guarda', await OF.g.guarda(true));
OF.ve(1); const o = [...document.querySelectorAll('#escena .ob')].find(e => e.tx?.textContent.includes('Primero')); OF.elige([o.dataset.id]); OF.escribe(o.dataset.id); OF.ponSel(OF.escr.t, [0, 7, 0, 7]); await escribe(' cambiado'); OF.ponSel(OF.escr.t, [1, 0, 1, 6]); OF.orden('b'); OF.orden('puntos'); OF.cierraTexto(); ok('sigue el color', document.querySelector('#escena').innerHTML.includes('255, 0, 0') || document.querySelector('#escena').innerHTML.toLowerCase().includes('#ff0000')); ok('notas', OF.P.notas(P.dias[1].p).includes('Notas de la dos'));
OF.ve(3); const t = document.querySelector('#escena table').closest('.ob'); OF.elige([t.dataset.id]); await foto('tabla_elegida'); OF.ve(2); OF.elige([...document.querySelectorAll('#escena>.dia>.ob')].map(e => e.dataset.id).slice(0, 3)); await foto('varias'); await ruta('$D\\cambiado.pptx'); ok('guarda con cambios', await OF.g.guarda(true));
//// $D\cambiado.pptx
await espera(300); OF.ve(1); ok('el cambio sigue', document.querySelector('#escena').textContent.includes('Primero cambiado')); await foto('vuelta');
