// cómo se ven las tres con otras skins (mirar las fotos)
//// - doc
OF.ponPlantilla('trabajo'); for (const n of ['SeaDrive', 'Static Miku', 'Capri']) { await pidoC({ q: 'skin', n }); await espera(150); await foto('doc_' + n.replace(/ /g, '')); }
//// - hoja
OF.ponPlantilla('gastos'); for (const n of ['Mikaela', 'Weathergirl', 'Nanachi']) { await pidoC({ q: 'skin', n }); await espera(150); await foto('hoja_' + n); }
//// - pres
OF.ponPlantilla([...document.querySelectorAll('.plan [data-pl]')].map(b => b.dataset.pl)[2] || 'clase'); for (const n of ['Asha', 'Shedletsky', 'Token']) { await pidoC({ q: 'skin', n }); await espera(150); await foto('pres_' + n); } ok('fin', true);
