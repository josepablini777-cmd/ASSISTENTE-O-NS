// una presentación nueva: escribir, mover, poner de todo, guardar y volver a abrir
//// - pres
await espera(500); await foto('nueva'); const P = OF.P; igual('una diapositiva', P.dias.length, 1); igual('huecos', document.querySelectorAll('#escena .ob.vacio').length, 2);
await clicEn('#escena .ob.vacio .cj'); ok('se escribe con un clic', OF.escr); await escribe('Mi título & <raro>'); await tecla('Escape'); ok('título escrito', document.querySelector('#escena').textContent.includes('Mi título & <raro>'));
OF.orden('nuevaD'); igual('dos', P.dias.length, 2); igual('en la segunda', OF.iD, 1); await foto('segunda');
const c = [...document.querySelectorAll('#escena .ob.vacio')]; await clicEn(c[1].querySelector('.cj')); await escribe('Uno'); await tecla('Enter'); await escribe('Dos'); await tecla('Enter'); await tecla('Tab'); await escribe('Dentro'); igual('tres párrafos', OF.escr.t.children.length, 3); await foto('lista'); await tecla('Escape');
OF.deshacer(); OF.deshacer(); OF.rehacer(); OF.rehacer(); ok('deshacer y rehacer', document.querySelector('#escena').textContent.includes('Dentro'), document.querySelector('#escena').textContent);
OF.orden('nuevaD'); OF.orden('formas'); document.querySelector('.fgal [data-f=star5]').click(); igual('estrella elegida', OF.sel.length, 1); let b = OF.obDe(OF.sel[0]).b; const x0 = b.x, w0 = b.w; let r = document.querySelector('#sobre .mar').getBoundingClientRect(); await arrastra(r.left + r.width / 2, r.top + r.height / 2, r.left + r.width / 2 - 150, r.top + r.height / 2 + 40); ok('se mueve', OF.obDe(OF.sel[0]).b.x < x0 - 50, OF.obDe(OF.sel[0]).b.x + ' ' + x0);
r = document.querySelector('#sobre [data-k=se]').getBoundingClientRect(); await arrastra(r.left + 4, r.top + 4, r.left + 84, r.top + 84); ok('se estira', OF.obDe(OF.sel[0]).b.w > w0 + 40, OF.obDe(OF.sel[0]).b.w); await foto('estrella');
OF.haz(() => 0); OF.orden('tabla'); document.querySelectorAll('#menu button, #menu i')[0]; await foto('rejilla'); document.querySelector('#menu').hidden = true;
for (const e of ['pasos', 'ciclo', 'piramide', 'lista', 'tiempo', 'tarjetas', 'arbol', 'cruce'].keys()) { OF.orden('nuevaD', { x: 0, y: 0, capa: P.capas()[8] }); OF.orden('esquema'); document.querySelectorAll('#menu button')[e].click(); await espera(60); await foto('esq' + e); }
igual('diapositivas', P.dias.length, 11); await ruta('$D\\p1.pptx'); ok('guarda', await OF.g.guarda(true)); await foto('final');
//// $D\p1.pptx
await espera(400); igual('se vuelve a abrir', OF.P.dias.length, 11); ok('el título sigue', document.querySelector('#escena').textContent.includes('Mi título & <raro>')); await foto('otra');
