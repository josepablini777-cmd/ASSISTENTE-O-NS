// los 12 diseños, cada uno guardado: para abrirlos luego con PowerPoint
//// - pres
const { DISENOS } = await import('./disenos.js'); for (const d of DISENOS) { OF.ponPlantilla('blanco'); OF.ponDiseno(d.id); OF.orden('nuevaD'); await ruta('$D\\dis_' + d.id + '.pptx'); ok('guarda ' + d.id, await OF.g.guarda(true)); }
