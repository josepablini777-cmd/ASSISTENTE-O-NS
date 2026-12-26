// todas las plantillas, el principio y los diseños
//// - pres
OF.arch.abre(true); await espera(900); await foto('archivo'); OF.arch.cierra();
for (const k of ['c00l', 'clase', 'idea', 'fotos', 'torneo', 'quiz', 'informe']) { OF.ponPlantilla(k); await espera(250); OF.orden('orden'); await espera(700); await foto('pl_' + k); OF.orden('orden'); await ruta('$D\\pl_' + k + '.pptx'); ok('guarda ' + k, await OF.g.guarda(true)); }
OF.ponPlantilla('clase'); for (const d of ['noche', 'arcade', 'cuaderno', 'periodico']) { OF.ponDiseno(d); await espera(200); await foto('dis_' + d); }
[...document.querySelectorAll('#pestanas button')].find(b => b.dataset.p === 'DISEÑO').click(); await espera(500); await foto('dis');
