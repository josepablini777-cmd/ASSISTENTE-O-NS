// leer un Word de verdad, guardarlo sin tocar y con cambios
//// $D\word.docx
await espera(400); await foto('abierto');
const p = OF.dx.salir(); igual('sin tocar: todos los bloques salen iguales', OF.dx.iguales, OF.H.children.length);
ok('tabla con celdas juntas', OF.H.querySelector('td[colspan],td[rowspan]')); ok('imagen', OF.H.querySelector('img')?.naturalWidth > 0, OF.H.querySelector('img')?.outerHTML); ok('lista con marcas', OF.H.querySelector('p[data-m]')); ok('nota', OF.H.querySelector('.atomo.nota'));
await ruta('$D\\igual.docx'); ok('guarda', await OF.g.guarda(true));
OF.H.style.zoom = 1; const ps = [...OF.H.querySelectorAll('p')]; getSelection().collapse(ps[1], ps[1].childNodes.length); await escribe(' AÑADIDO & <raro>'); 
const ult = OF.H.lastElementChild; getSelection().selectAllChildren(ps[2]); OF.orden('bold'); OF.orden('center');
await ruta('$D\\cambiado.docx'); ok('guarda con cambios', await OF.g.guarda(true)); await foto('cambiado'); ok('cambian pocos', OF.H.children.length - OF.dx.iguales <= 3, OF.H.children.length + ' ' + OF.dx.iguales);
//// $D\cambiado.docx
ok('el texto sigue', OF.H.textContent.includes('AÑADIDO & <raro>')); ok('centrado', getComputedStyle(OF.H.querySelectorAll('p')[2]).textAlign === 'center'); OF.dx.salir(); igual('otra vez igual', OF.dx.iguales, OF.H.children.length);
