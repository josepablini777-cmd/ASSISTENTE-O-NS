# ASSISTENTE-O-NS (EXE): c00lgui en C#

Panel de escritorio con skins de personajes, que hablan, reaccionan y tienen intros. TambiÃ©n abre apps y trae 8 herramientas (descargador, mÃºsica, taller, editor, fondo animado, escÃ¡ner de virus, DNS sin anuncios y YouTube sin anuncios), y se maneja por voz (Ctrl+Alt+V).

- Es el port a C# de **c00lgui**, que estaba en PowerShell: `C:\Users\josea\repos\ASSISTENTE-O-NS\c00lgui.ps1`, unas 21.000 lÃ­neas en un solo archivo. En GitHub, la versiÃ³n antigua estÃ¡ en `ASSISTENTE-O-NS-legacy`.
- La carpeta local se llama `EXE` (es un nombre provisional). En GitHub es `josepablini777-cmd/ASSISTENTE-O-NS`, un repo **pÃºblico** (desde el 14/12/2026). Todo lo que se sube lo puede ver cualquiera: nada personal en commits ni archivos.
- El port estÃ¡ terminado: las 40 skins, sus intros, las herramientas y las ventanas.
- Ahora se hacen cambios nuevos que pide el usuario. Por ejemplo, el arranque del samurÃ¡i, que **ya no copia** c00lgui.

## Reglas
- **El usuario.** EscrÃ­bele en **espaÃ±ol sencillo**. Es gamer, no programador.
  - ExplÃ­cale quÃ© ha cambiado y quÃ© lo verÃ¡ en pantalla, no el cÃ³digo.
  - Dale un porcentaje o un estado claro cuando pregunte cÃ³mo va.
- **GitHub.** **Haz push solo cuando el usuario lo pida.** Los commits locales sÃ­, cuando termines algo que funcione.
  - `EXE.exe` estÃ¡ en el repo (para que quien baje el cÃ³digo lo pueda abrir). Si cambias el programa, compila antes de hacer commit para que el `.exe` subido sea el Ãºltimo. Para una versiÃ³n nueva, sube tambiÃ©n un `.zip` en Releases (solo archivos de `git ls-files`, nunca los del usuario).
  - Termina el commit con `Co-Authored-By` si el sistema lo pide.
- **c00lgui.ps1 es la referencia** de cÃ³mo se comporta todo. LÃ©elo por rangos de lÃ­neas (`sed -n 'A,Bp'`, `grep -n`), **nunca entero**. **No lo modifiques.**
- **Pruebas fuera de la pantalla.** Todas las ventanas van en X = -5000. Nunca abras ventanas en medio de la pantalla del usuario.
  - El usuario puede tener `EXE.exe` abierto. Para solo los procesos que hayas arrancado tÃº.
- **Sus archivos.** `skin.txt`, `ajustes.txt`, `botones.txt`, `archivadas.txt`, `usos.txt`, `vt_cache.txt` y `dns_copia.txt` son del usuario. Toda prueba hace copia de ellos y los deja como estaban.
- **Privacidad.** No pongas su correo ni datos personales en commits ni en peticiones a internet.
- **CodificaciÃ³n.** Los `.cs` van en UTF-8. Los `.ps1` van en UTF-8 **con BOM** y CRLF: sin BOM, Windows PowerShell 5.1 no lee los acentos.
- **Herramientas que no hay.** No instales el .NET SDK sin permiso del usuario; se compila con el Roslyn de Unity.
  - No hay Python en este PC.
  - ffmpeg estÃ¡ en `C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas\ffmpeg\`.
- **Comprobar con los ojos.** DespuÃ©s de cambiar algo visual, haz capturas en una prueba y **mÃ­ralas** antes de decir que estÃ¡ bien.
  - Las pruebas van con el sonido apagado. Avisa al usuario de que el audio lo tiene que comprobar Ã©l.

## Compilar
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1                      # -> EXE.exe (en la raÃ­z)
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas\bin\X.exe -Extra pruebas\X.cs -Main Exe.Pruebas.X
```
- `-ExecutionPolicy Bypass` es obligatorio, porque los scripts estÃ¡n desactivados en este PC.
- Desde Bash, usa `/` en las rutas: `pruebas/bin/X.exe`. Bash se come las `\`.
- **Compilador:** `csc.dll` de Unity 2021.3.38f1, que es Roslyn 3.9. Eso significa **C# 9 como mÃ¡ximo**. Lo ejecuta su propio `dotnet.exe`.
- **Plataforma:** referencias de **.NET Framework 4.7.1**. Corre en el 4.8.1 de Windows, asÃ­ que no hay que instalar nada.
- **LibrerÃ­as disponibles:** WinForms, System.Drawing (GDI+), WPF (`MediaPlayer`, `MediaElement`, `ElementHost`), System.Net.Http y `JavaScriptSerializer` (System.Web.Extensions).
- **No hay** NuGet ni `System.Text.Json`.
- Los warnings que ya existen (unos 4) son normales. Solo cuentan los ` error `.

## Mapa del cÃ³digo (`src\`, unos 68 archivos)
| Archivo | QuÃ© hay |
|---|---|
| `Programa.cs` | `Main` e `Iniciar()`: DPI, ajustes, fuentes, skins y botones. Pone el texto GDI+ con `SetCompatibleTextRenderingDefault(true)`, igual que PowerShell, y conecta los errores sin atrapar a `App.Log` + `AlgoRoto()` |
| `Nucleo\App.cs` | Estado global: `App.Raiz` (carpeta con `skins\` y `dialogos\`), `App.Skins`, `App.OrdenSkins`, `App.Aj` (ajustes), `App.K` (escala), `App.Panel`, `App.Log`, `App.Azar`, `App.Rnd` |
| `Nucleo\Datos.cs` | `Json`, ayudantes `D.*`, la clase `Skin` (envuelve el diccionario de la skin: `K.Estilo`, `K.Clic`, `K.Idle`, `K.L("lista")`, `K.S("clave")`...) y `Cargador` |
| `Nucleo\Ajustes.cs` | `ajustes.txt` y `botones.txt`, con el **mismo formato que c00lgui** |
| `Nucleo\Graficos.cs` | Clase `G`: fuentes (`Fnt` ya escalada para controles, `FntP` para pintar), `C()`, `Img`, `GifFrame`, `ImagenCubrir`, `DibujarCubriendo`, `Degradado`, `TextoContorno`, `AnchoTexto`, `DobleBuffer`, `Escalar` |
| `Nucleo\Sonidos.cs` | `Sonidos.De(skin, clave)` reproduce un sonido de la skin; `Sonidos.Callar()`. Ya mira si el sonido estÃ¡ activado |
| `Panel\VentanaPanel.cs` | Ventana principal: botones, pÃ¡ginas, menÃº de skins, `AplicarSkin`, `Construir`, personajes (`Actor`), texto a mÃ¡quina (`Decir`, `DecirFijo`), `Glitch`, idle, `Seguro(...)`. Es `partial` y sigue en los archivos de abajo |
| `Panel\Estilo.cs` | Clase base de los estilos de skin y sus ganchos (ver mÃ¡s abajo) |
| `Panel\Aviso.cs` | Aviso de epilepsia al abrir y `Arranque()` |
| `Panel\Logo.cs` | Logo JOSEPABLINI CORPORATION (`LogoInicio`) y vÃ­deo del samurÃ¡i con el logo c00lgui "AHORA EN C#" (`TransicionSamurai`) |
| `Panel\Intro.cs` | La base de todas las intros: `IntroOverlay`, `SaltarIntro`, `IntroQuitar` |
| `Panel\Discusion.cs` | Discusiones con invitados (clic derecho / idle): ventanita del invitado, charlas de `dialogos\`, efectos |
| `Panel\Guia.cs` | GuÃ­a del panda (la primera vez que se abre) y `AplicarAjustesPanel()` |
| `Panel\Sentado.cs` | **Personaje de la barra de tareas** (FUTURO #9, versión 2 del 22/12/2026; la cabecera del archivo lo explica entero). Solo skins con `"Sentado"` en `skins.json` (`Carpeta`, `Alto`, `Fps`, `Vaiven`, `Asoma`, `Raro`: `"tele"`, `RaroSeg`, `Caricias`): **SeaDrive** y **Static Miku**. Está DE PIE (al usuario no le importa que no se siente). Dibujos: `skins\<skin>\barra\<cara>_NN.png` (`normal` obligatoria; `izq`, `der`, `cerrados`, `feliz` y sus `-habla` si las hay), hechos con `herramientas_port\RecortarSentado2.cs` (SeaDrive = su GIF devuelto a los 105 px originales + caras dibujadas; Miku = videoclip a 1080p cortado por el contorno). `RecortarSentado.cs` es el viejo: no usarlo, deja halos. **Regla del usuario: no tapa sus ventanas.** Va siempre encima, pero si una ventana ocupa su sitio (`Tapado`, `LeerVentanas` cada 250 ms) se agacha y solo asoma la cabeza (`SentadoAsoma`). Asomado se tiene que poder COGER: no huye del ratón salvo con `SentadoHuye` (apagado de serie; el usuario se quejó), y al tocarlo sale entero 10 s. Se coge, se lanza y rebota (`Coger`/`Mover`/`Soltar`); se queda de pie en el borde de una ventana y la sigue (`apoyo`). Clic = `Toque`, doble clic = abrir el panel, frotar = `Acariciar`. Parpadea, mira al ratón, duerme (4 min sin tocar el PC), baila (`Musica.Golpes()`), celebra avisos (`Avisar`, desde `Bandeja.Globo`). Pantalla completa: en vídeos se va (`deVideo`), en juegos sale si `SentadoJuegos`. Ajustes: `Sentado`, `SentadoX`, `SentadoTam`, `SentadoAsoma`, `SentadoJuegos`. Prueba: `bash pruebas/sentado.sh <carpeta nueva>` (4 partes a la vez en carpetas aisladas, 1 min; `PruebaPanel` también se parte con `EXE_PANEL_PARTE=0/5`) |
| `Panel\VentanaAjustes.cs`, `Archivadas.cs`, `EditorBotones.cs`, `Tutorial.cs` | Las ventanas de Ajustes |
| `Panel\Bandeja.cs` | Segundo plano: icono junto al reloj (`Bandeja`, con menÃº), `Esconder`/`Reaparecer`/`CerrarConX`, arrancar escondido con `--segundo-plano` (lo usa el acceso directo de Inicio) y "solo uno abierto" (`Bandeja.SoyElPrimero`, Mutex + evento) |
| `Panel\Roto.cs` | "Algo se ha roto": `AlgoRoto()` (como mucho cada 15 s) â†’ `Estilo.AlRomperse()`, con una frase por estilo |
| `Panel\Descargas.cs` | Ajustes > Descargas: motor de vÃ­deos (yt-dlp, ffmpeg, deno) e IA "fondo" (Taller) y "voz" (Editor). Ver si estÃ¡n y cuÃ¡nto ocupan, bajarlos (abre la herramienta que lo instala: `Descargador.InstalarMotor()`, `Taller.InstalarKit(kit)`) o borrarlos (segundo clic para confirmar; la base de Python de `herramientas\ia` se va con la Ãºltima IA). En pruebas, `EXE_MOTOR` apunta a una carpeta falsa |
| `Panel\PorUso.cs` + `Nucleo\Usos.cs` | Botones ordenados por uso (ajuste `OrdenBotones` = mano/uso). Los clics van a `usos.txt` (por dÃ­as, solo cuentan 30). `BotonesEnOrden()` da el orden; el nuevo solo se aplica con el ratÃ³n fuera del panel (`RevisarOrden`, cada segundo) |
| `Herramientas\Fondo.cs` + `FondoEscritorio.cs` | Fondo animado ("wallpap3r", como Wallpaper Engine): un GIF o imagen detrÃ¡s de los iconos del escritorio. `Fondo` = la ventana; `Escritorio` = la ventana hija pegada al escritorio (ver el comentario de arriba del archivo: Progman, 0x052C, 24H2); `Animacion` = los cuadros del GIF ya preparados. Se recuerda en `FonActivo`/`FonArchivo` y vuelve al arrancar (`Escritorio.AlArrancar`). Se pausa si no se ve (`MotivoParaPausar`) |
| `Herramientas\FondoFuentes.cs` | Lo que se pone de fondo: `FuenteFondo` (base), `Animacion` (GIF/imagen, cuadros ya preparados) y `VideoFondo` (MP4 con ffmpeg: `-stream_loop -1`, cuadros BGRA por la salida, un hilo los lee a su ritmo; en pausa deja de leer y ffmpeg se para). La vista previa abre el vÃ­deo pequeÃ±o (640x360); al ponerlo de fondo se abre al tamaÃ±o de la pantalla (`Grande`) |
| `Herramientas\Escaner.cs` | EscÃ¡ner de virus: Defender (`MpCmdRun -Scan -ScanType 3 -File x -DisableRemediation`, sin admin) + VirusTotal por huella (SHA-256, `GET /api/v3/files/{sha}`, clave en `VtClave`, 4 por minuto, cachÃ© 7 dÃ­as en `vt_cache.txt`). Nunca sube archivos. En pruebas, `EXE_VT_URL` = servidor falso |
| `Herramientas\SinAnuncios.cs` | DNS sin anuncios (en el panel se llama **"Anti-anuncios PC"**; el de serie antes era "Sin anuncios" y `Botones.Cargar` lo renombra en los `botones.txt` viejos, y aÃ±ade "Browser integrado" una vez: `BotonesV`): un PowerShell como administrador (runas) que guarda cÃ³mo estaba (`dns_copia.txt`, solo la primera vez), cambia el DNS de los adaptadores con puerta de enlace, comprueba que internet va (si no, lo deja como estaba) y mira si bloquea doubleclick.net. "COMO ESTABA" restaura la copia. En pruebas, `EXE_DNS_SIMULAR` (sin admin, -WhatIf). La clase NO se llama `Dns` (chocarÃ­a con System.Net.Dns) |
| `Herramientas\YouTube.cs` + `YouTubeVista.cs` | **Browser integrado** (botÃ³n del panel `c00lgui:youtube`; en el menÃº del icono, "Browser integrado (YouTube sin anuncios)"). Barra: atrÃ¡s/adelante/inicio/recargar, buscador con pista, BUSCAR, estado ("âœ” Sin anuncios (2 protecciones)", al pasar el ratÃ³n lo explica), Â¿CÃ“MO VA? (tarjeta de ayuda, sale sola la primera vez: `YtAyuda`) y OPCIONES (menÃº por secciones con explicaciÃ³n en cada opciÃ³n). YouTube sin anuncios: navegador mini con **WebView2** (el motor de Edge que trae Windows). Solo YouTube y el inicio de sesiÃ³n de Google; lo demÃ¡s se abre en el navegador normal (`Permitido`, `AbrirFuera`). **Capa 1:** uBlock Origin Lite, que se baja solo de GitHub (`releases/latest`, el `.chromium.zip`) a `%LOCALAPPDATA%\ASSISTENTE-O-NS\youtube\ubol\<versiÃ³n>` y se mira si hay nueva cada 7 dÃ­as (`YtMirado`). **Capa 2:** `YouTube.Script` (JSON.parse / Response.json / ytInitialPlayerResponse sin `adPlacements`..., CSS de los huecos, vigÃ­a que salta el anuncio, quita el aviso de bloqueador, H.264 opcional) + `WebResourceRequested` corta las webs de anuncios (`Cortar`). Minimizado â†’ `MemoryUsageTargetLevel.Low`. Ajustes `Yt*`; `YtPanel` = el botÃ³n YouTube del panel abre aquÃ­ (en `Lanzar`). En pruebas: `EXE_YT_DIR`, `EXE_YT_MUDO`, `EXE_YT_PRUEBA` (fuera de la pantalla y los enlaces de fuera no se abren) |
| `Nucleo\Voz.cs` + `Herramientas\VozVentana.cs` | **Comandos de voz** (#11): reconocimiento de voz de Windows (`System.Speech`, es-ES, sin internet) con gramÃ¡tica cerrada. `Ctrl+Alt+V` (RegisterHotKey, ajuste `VozTecla`) escucha UNA orden; "palabra mÃ¡gica" (`VozMagica`, apagada de serie) escucha siempre y solo hace caso a "oye cool gui â€¦". `Voz.Ordenes()` = fijas + una por botÃ³n del panel ("abre X") + una por skin sin archivadas ("cambia a X", con `Apodos` para nombres raros) + dictado ("busca en YouTube â€¦" â†’ Browser integrado). `VozAviso` = el avisito junto al reloj ("Te escuchoâ€¦" / "âœ” orden"). `VozVentana` = botones, secciÃ³n MICRÃ“FONO (elegir micro, PROBAR MICRO con barrita de nivel, atajos a `ms-settings:privacy-microphone` y `ms-settings:sound`) y lista de lo que se puede decir. **`Nucleo\Micro.cs`**: c00lgui lee el micro Ã©l mismo (waveIn, 16 kHz mono) para poder elegirlo (`VozMicro`; "" = el de Windows) y medir el nivel; lo pasa al reconocedor con `SetInputToAudioStream(Micro.Flujo)`. Solo estÃ¡ abierto mientras alguien lo usa (`Micro.Usar("escucha"/"siempre"/"ventana")`). Ceros exactos 2 s = Windows no deja (privacidad). Palabra mÃ¡gica corta: Â«oye coolÂ» (y muchas variantes). Para la skin c00lgui: **"culgui" todo junto**, Â«la normalÂ», Â«la rojaÂ»: "cul gui" separado y "cul" a secas se confunden con "Kalo" (probado con la voz de Windows). En pruebas: `EXE_VOZ_PRUEBA` (sin micro ni tecla; `Voz.Emular(texto)`, `Voz.Entrada(wav)` y `Voz.EntradaFlujo(pcm)`, que va por el mismo camino que el micro) |
| `Herramientas\Torrent.cs` + `Aria2.cs` | **Torrents** (botÃ³n `c00lgui:torrent`, `BotonesV` 3 lo aÃ±ade a los `botones.txt` viejos; menÃº del icono; voz Â«abre los torrentsÂ»; soltar un `.torrent` en el panel). Motor: **aria2 1.37.0** (GPL), se baja la primera vez de su GitHub oficial con SHA-256 fijo (el mismo que Scoop) a `herramientas\aria2`. c00lgui lo arranca escondido y le habla por **JSON-RPC** en 127.0.0.1 (puerto libre + clave al azar, `--stop-with-process`). SesiÃ³n (lo que va a medias) y DHT en `%LOCALAPPDATA%\ASSISTENTE-O-NS\torrent` (`EXE_TOR_DATOS` en pruebas); al arrancar c00lgui, si hay sesiÃ³n, sigue (`Torrent.AlArrancar`); al salir, `Aria2.Parar` la guarda. Trackers pÃºblicos aÃ±adidos para ir mÃ¡s rÃ¡pido. Ajustes `TorCarpeta`, `TorCompartir` (minutos al acabar; 0 = nada, -1 = siempre), `TorLimite`/`TorSubida` (KB/s). OJO con `Rpc("tellActive", (object)Claves)`: sin el cast, `params` reparte el array. `PruebaTorrent` baja de verdad un torrent legal de 2,8 MB (archive.org, dominio pÃºblico) sin compartir |
| `Herramientas\EditorNuevo.cs` + `EditorVista.cs` + carpeta **`editor\`** | **Editor de vÃ­deo nuevo** (20/12/2026), el que se abre siempre. La pantalla es una pÃ¡gina web (`editor\`) en WebView2; C# solo pone archivos, ffmpeg, diÃ¡logos, IA de voz y proyectos. `nucleo.js` = proyecto, pistas, elementos, deshacer, fotogramas clave; `pintor.js` = **el Ãºnico que pinta** (vista previa y exportaciÃ³n usan el mismo: por eso salen iguales); `motor.js` = puente con C# y reproductor; `linea.js` = lÃ­nea de tiempo; `exportar.js` = codifica con WebCodecs (GPU) + mezcla de sonido para ffmpeg; `app.js` = paneles, propiedades (por pestaÃ±as como CapCut: `PESTS_PROP`, `PEST_DE` dice en quÃ© pestaÃ±a va cada secciÃ³n; `verProp(k)` salta a una; cada secciÃ³n es una `.tarjeta`), ratÃ³n, atajos, proyectos; `grafica.js` = WebGL: `mezclar` (477 transiciones de `lib/gl-transitions.json`, MIT, tipo `gl:<id>`) y `efecto` (57 efectos propios: `it.efectos = {id: 0..100}` en vÃ­deos e imÃ¡genes, o un elemento `tipo: 'efecto'`, que cambia todo lo de abajo); `extras.js` = paneles de transiciones, efectos y sonidos; `sonidos.js` = 25 efectos de sonido hechos con matemÃ¡ticas (se guardan en `sonidos\`); **Mejorar la voz (IA) y voces de calidad** (`EditorVoz.cs`, `procDe`/`procesar` en motor.js): un clip con `it.limpia` (no/suave/normal/afondo) o con voz se pasa una vez por ffmpeg a `Base(r)_p_<clave>.wav` (clave = huella de medio + fuente + limpieza + filtro); la vista previa lo oye (`/pr/<id>~<clave>`) y la exportaciÃ³n lo usa (`pr` en las entradas): suenan igual. Mientras se hace, suena la cadena de Web Audio. Limpieza = RNNoise (`arnndn`, modelo `editor\ia\sh.rnnn`, sin derechos de autor) + afftdn, adeclick, deesser, EQ, compresor y volumen a -16 LUFS (ebur128 + volume); A FONDO = antes la IA de separar. En la versiÃ³n de calidad el tono va con rubberband, y `['tono', k, f]` mueve los formantes Ã— f (categorÃ­a PERSONAS). **OJO, este ffmpeg (9.1, dic. 2026) se cae (segfault):** con `aeval` si el audio no es estÃ©reo (siempre `aformat=...stereo` antes) y con `arnndn` en el Ãºltimo trozo (siempre `asetnsamples=n=480:p=1` antes). `bajar.js` + `EditorBajar.cs` = **pestaÃ±a BAJAR** (buscar en YouTube con `ytsearch12:`, o pegar un enlace; modos VÃDEO / SONIDO / SOLO VOZ / SOLO MÃšSICA): cada descarga es su propio yt-dlp (no usa `Largo`, se puede bajar varias y seguir editando), eventos `cs:bajar`, âœ– cancela y borra los `.part`; al acabar entra en MEDIOS. SOLO VOZ/MÃšSICA = baja el sonido, `separar` (la IA de voz, en cola de una en una) y `guardarSeparado` copia el wav como Â«â€¦ (solo voz).wavÂ». En pruebas baja a `<EXE_EDI_DIR>\bajadas`; `voces.js` + `voces-proc.js` (AudioWorklet) = **cambiador de voz** (65 voces, pestaÃ±a VOCES; `it.vozMod`, `it.semis`): cada voz es una lista de pasos que se hacen dos veces con las mismas cuentas, en Web Audio (`cadena`) y en filtros de ffmpeg (`filtroVoz`, dentro de `mezcla`); la prueba compara las dos por voz (nivel y bandas, Â±3,5 dB). Si aÃ±ades un tipo de paso, hazlo en los dos sitios y mÃ­delo (el `chorus` de ffmpeg no coincidÃ­a: el coro es retraso + vibrato). **Pistas como en CapCut:** un proyecto nuevo solo tiene la PRINCIPAL; las demÃ¡s salen solas (`buscarPista`/`nuevaPista` con su clase: VÃDEO, TEXTO, AUDIO, EFECTO; cada cosa en pistas de lo suyo) y se van al quedarse vacÃ­as; `arreglarViejo` quita las vacÃ­as de serie de los proyectos de antes. La lÃ­nea (`linea.js`, cabecera `CAB` = 150) tiene hueco arriba para soltar una capa nueva, botÃ³n de transiciÃ³n entre clips pegados y Â«+Â» al final de la principal (`zonasDe`), y `pasando` enseÃ±a dÃ³nde caerÃ¡ lo que se arrastra. Las miniaturas quietas son dos hojas (`lib/transiciones.jpg`, `lib/efectos.jpg`): **si cambias la lista o el orden**, pasa la prueba y copia las dos de `%TEMP%\exe_pruebas\editor2\` a `editor\lib\`. La colecciÃ³n se regenera con `herramientas_port\transiciones.pl`. Lo que destella va en la categorÃ­a `rayos` / con âš¡ (la prueba lo mide) y no sale con el modo epilepsia. Favoritas en `prefs.json` (localStorage no vale: el puerto cambia cada vez). `window.ED` = acceso para las pruebas. Servidor en 127.0.0.1 con clave al azar (`Responder`); mensajes en `Atender`. Lo que Edge no abre (AVI, GIF, HEVCâ€¦) se convierte solo (`HacerCopia`). Datos en `%LOCALAPPDATA%\ASSISTENTE-O-NS\editor` (proyectos, cachÃ© de 60 dÃ­as). Colores: `TemaJs` â†’ `tema()` en app.js. El **clÃ¡sico** (`Editor.cs`) sigue: se abre si falta WebView2 o ffmpeg y desde MENÃš. En pruebas: `EXE_EDI_DIR` y `EXE_EDI_PRUEBA` (obligatorio si algo abre el editor: si no, sale en la pantalla) |
| `Herramientas\MusicaYt.cs` | **MÃºsica: pestaÃ±a â–¶ YOUTUBE MUSIC** (y las barras que se mueven, `PintarVis`, al BPM si lo sabe). La ventana de MÃºsica (900Ã—600) tiene dos pestaÃ±as en la cabecera: â™ª MI MÃšSICA (la biblioteca de siempre; sus controles en `soloMi`) y â–¶ YOUTUBE MUSIC (`soloYt`, `Modo(yt)`). music.youtube.com en un `YtVista` propio con el **mismo perfil** que el Browser integrado (`YouTube.Dir\datos`, uBlock + capa de c00lgui); se abre la primera vez que se pulsa la pestaÃ±a. `YtVista.Iniciar(..., extra)` mete un script mÃ¡s y `YtVista.Mensaje` da los mensajes que no son "ad:": el script `Extra` avisa con `mus:play`/`mus:pausa` y lo tuyo se pausa (y al revÃ©s, `PausarYt`); mientras suena, `Musica.Sonando` = true (las skins callan). `Preguntar` (cada segundo) lee quÃ© suena (`movie_player.getVideoData()` + la barra de YTM) en `YtAhora`. **â¬‡ DESCARGAR LA QUE SUENA** = un yt-dlp por canciÃ³n (`DescargarYt`), MP3 con portada y datos a la carpeta elegida, como `%(artist,uploader)s - %(track,title)s.mp3` (quita " - Topic"). El aviso de cookies de Google sale con fondo blanco (si no, negro sobre negro). `PruebaMusicaYt` (internet y motor): cookies, buscar, poner Never Gonna Give You Up, pausas cruzadas y bajar Â«Me at the zooÂ» de verdad (ese no se puede poner en YTM: Â«no disponibleÂ»; `EXE_MUSYT_ID` cambia la canciÃ³n) |
| `Herramientas\Drivers.cs` | **Drivers y actualizaciones** (botÃ³n `c00lgui:drivers`, `BotonesV` 4 lo aÃ±ade a los `botones.txt` viejos; menÃº del icono; voz Â«abre los driversÂ»). Solo mira, sin administrador: dos PowerShell escondidos que devuelven JSON (`ScriptComp`: Win32_VideoController, Win32_PnPSignedDriver MEDIA/NET de PCI/HDAUDIO/USB sin Microsoft, BaseBoard, BIOS, Processor y Win32_PnPEntity con error; `ScriptWu`: COM `Microsoft.Update.Session`, `IsInstalled=0 and IsHidden=0`, Type 2 = driver, 20-60 s en segundo plano). GrÃ¡ficas virtuales (no PCI o "Meta Virtual"...) aparte. Driver de mÃ¡s de 1 aÃ±o = amarillo + enlace a la web OFICIAL (`Web()`: NVIDIA, AMD, Intel, Realtek, MSI, ASUS...; solo abre la web). INSTALAR TODO (sale si hay algo en Windows Update; segundo clic para confirmar): PowerShell con runas que busca, baja e instala (`ScriptInstalar`, resultado en `%TEMP%\exe_drivers\resultado.txt`); con `EXE_DRV_FALSO` se simula y no instala nada. CÃ³digos de error explicados en `Codigo()` (el 45 no cuenta; el 22 se enseÃ±a pero no suma). `Pendientes` = WU + drivers viejos (sin la BIOS) + problemas. **PROGRAMAS DEL FABRICANTE** (`Fabricantes()`, segÃºn tus componentes): lo que Windows Update no da (grÃ¡fica, Wi-Fi, red de la placa) lo actualizan solos NVIDIA App, AMD Software: Adrenalin, MSI Center, Intel DSA, Armoury Crate o Gigabyte Control Center; se mira si los tienes (programas instalados + apps de la Tienda, en `ScriptComp`), cÃ³mo activarles la actualizaciÃ³n automÃ¡tica, ABRIR (exe o `shell:AppsFolder\<familia>!App`) e INSTALAR con winget (`MSI.MSICenter`, `Intel.IntelDriverAndSupportAssistant`; con `EXE_DRV_FALSO` se simula) o su web. c00lgui no baja drivers de fuera de Windows Update ni de esos programas. **INSTALAR SOLOS** (enlace ACTIVAR/QUITAR arriba de la lista): una tarea de Windows `c00lgui - drivers solos` (SYSTEM, cada dÃ­a a las 12:00 + StartWhenAvailable, solo con red) que instala los DRIVERS de Windows Update menos los de la grÃ¡fica (`DriverClass` Display) y nunca reinicia. Ponerla o quitarla = un PowerShell con runas (`ScriptSolos`); el trabajo (`Trabajo`) va DENTRO de la tarea con `-EncodedCommand` (nada de archivos que se puedan cambiar para correr cosas como admin). Resultado en `%ProgramData%\ASSISTENTE-O-NS\drivers\resultado.txt` (`fecha|OK|bien|total|reinicio=si` + nombres; carpeta solo escribible por SYSTEM/admin, icacls); `Drivers.AlArrancar` lo mira al minuto y cada 30 min y lo dice una vez (`RevisarSolos`, globo o el personaje; lo visto en `%LOCALAPPDATA%\ASSISTENTE-O-NS\drivers_visto.txt`). Si `schtasks /query` la encuentra (sin admin), estÃ¡ activado. En pruebas: `EXE_DRV_FALSO` (ruta de un JSON de mentira, no lanza PowerShell ni abre webs, y ACTIVAR se simula), `EXE_DRV_ESPERA` y `EXE_DRV_RES` (otro resultado.txt) |
| `Herramientas\Navegadores.cs` | **Mis navegadores** (botÃ³n Â«Mis navegadoresÂ» del panel, `c00lgui:navegadores`, `BotonesV` 5 lo aÃ±ade a los `botones.txt` viejos; menÃº del icono Â«Mis navegadoresÂ»; voz Â«abre mis navegadoresÂ»; en OPCIONES del Browser integrado Â«Abrir con mi cuentaÂ»). Detecta los tipo Chrome â€”Edge, Chrome, Brave, Vivaldi, Opera y Opera GX (`Defs`)â€” y **Firefox** (`Firefox()`): mira si existe su carpeta de datos y busca su `.exe` (App Paths del registro + rutas tÃ­picas, `BuscarExeSimple`). Lee los PERFILES: los Chrome del `User Data\Local State` (`profile.info_cache`, JSON **sin cifrar**: nombre + cuenta; orden de `profiles_order`); Firefox de `%APPDATA%\Mozilla\Firefox\profiles.ini` (`LeerIni`; cuenta de `signedInUser.json` mejor esfuerzo). **NO descifra ni copia contraseÃ±as ni cookies**: al pulsar un perfil abre el navegador REAL ya con la sesiÃ³n del usuario (`Abrir`, por `Nav.TipoArg`): Chrome `--profile-directory="<dir>"`, Firefox `-P "<nombre>"`, Opera sin argumento. La ventana (`Mostrar`, scroll, botÃ³n â†» para volver a mirar, nombres largos con Â«â€¦Â») sigue el patrÃ³n de las demÃ¡s (`Tema`, `HBoton`). En pruebas: `EXE_NAV_DIR` (carpeta con navegadores Chrome de mentira, cada subcarpeta con su `User Data\Local State`), `EXE_NAV_FF_INI` (un `profiles.ini` de mentira para Firefox) y `EXE_NAV_PRUEBA` (no abre nada de verdad; apunta `Navegadores.UltimoLanzado`). `PruebaNavegadores` lo mira tambiÃ©n a tamaÃ±o grande (0 fallos) |
| `Panel\Soltar.cs` | Arrastrar archivos al panel: menÃº con Taller / Editor / Poner de fondo / Buscar virus. `ActivarSoltar` engancha los controles segÃºn aparecen (ControlAdded) |
| `Nucleo\NoMolestar.cs` | "No molestar" del icono del reloj: `App.Sonido` (= ajuste Sonido y no "no molestar"), sin idle ni globos |
| `Estilos\*.cs` | Un archivo por skin: `[EstiloDe("estilo")] class X : Estilo`. El nombre del estilo es el `Estilo` de la skin en `skins.json`, por ejemplo `lobo` = Angela o `capo` = Kalo. Para encontrar el archivo: `grep -l 'EstiloDe("lobo")' src/Estilos/*.cs` |
| `Estilos\Compartido\` | `Sacudidor` (temblor del panel), `MusicaFondo` (mÃºsica de skin), `Limbus`, `Intros` (dibujos compartidos entre intros: PROELIUM, hexÃ¡gonos, sirenas y flechas...) |
| `Herramientas\` | `Comun.cs` (`Herramientas`, `Tema`, `HBoton`, `Motor`, `Util`...), `Descargador.cs`, `Musica.cs`, `Taller.cs`, `Editor.cs` + `EditorLienzo.cs`. Cada herramienta es una clase estÃ¡tica con `Mostrar(...)` y `CerrarTodo()` . `Siete.cs`: 7-Zip para el Taller (ZIP / 7Z y EXTRAER): usa el del PC si lo hay; si no, lo baja de GitHub (versiÃ³n fija 26.06 con su SHA-256) a `herramientas\7zip` |

## CÃ³mo funciona
**Arranque**
0. `Main`: si ya hay uno abierto, lo enseÃ±a y se cierra (`Bandeja.SoyElPrimero`). Crea el icono junto al reloj. Con `--segundo-plano` (el acceso directo de Inicio) el panel se queda escondido; lo siguiente pasa cuando se abre desde el icono.
1. Al abrir sale `MostrarAviso()`.
2. CONTINUAR llama a `Arranque()`.
3. Si `Aj.Intros && !Aj.Epilepsia` â†’ `LogoInicio()` (130 pasos) â†’ `TransicionSamurai()` â†’ `Es.Llegar(null)` (la intro de la skin).
4. Si no, va directo a `Es.Llegar(null)`.
5. Si `!Aj.Guia`, arranca la guÃ­a del panda.

**Cambiar de skin**
- `AplicarSkin(nombre)` llama a `Es.Salir()`, despuÃ©s `Construir()` (que cierra cualquier discusiÃ³n), luego `Es.Entrar()` y por Ãºltimo `Es.Llegar(prev)`.
- `AplicarSkin` **no hace nada mientras el panel estÃ¡ `Ocupado`**, por ejemplo durante una intro.

**Intros (`Intro.cs`)**
- Se arrancan con `P.IntroOverlay(total, pintar(g,W,H,paso), alTick(ov,paso), final)`. Es un panel negro encima de todo con un botÃ³n SALTAR.
- Cada paso dura 45 ms. `g` ya estÃ¡ escalado, asÃ­ que se pinta a tamaÃ±o base.
- La ventana se puede arrastrar durante la intro. Un clic sin moverla llama a `IClic`.
- Al acabar se ejecuta `IDespues`; si no hay, se dice `final`. `IRecursos` se liberan al acabar.
- `IReproductores` (MediaPlayer) se paran al pulsar SALTAR. SALTAR salta al Ãºltimo paso y llama a `Es.AlSaltarIntro()`, salvo si `IDelPanel` estÃ¡ en true, que es el caso del logo y del samurÃ¡i.
- La mayorÃ­a de las intros van **por reloj** (`Environment.TickCount` o la posiciÃ³n del audio), no por nÃºmero de paso. Al terminar fuerzan `IPaso = ITotal - 2`.
- `IntroActiva` dice si hay una intro en pantalla.

**Estilo (los ganchos de cada skin)**
- Al montar y quitar la skin: `Entrar()`, `Salir()`.
- Al llegar: `Llegar(prev)` (por defecto: `Intro(msg)` si hay intros, si no saluda), `Intro(msg)`, `AlSaltarIntro()`.
- Dibujo: `PintarEscena(g,W,H)`, `PintarBoton(g,b,hover)`, `TextoHover`, `BordePanel`.
- Botones y apps: `AntesDeAbrir(b)`, `AlAbrirApp(b,linea)`, `AbreWeb(b)`, `NoEncontrada(b)`, `DecirHerramienta(linea)`, `MostrarPaginaPropia()`.
- RatÃ³n y personajes: `ClicActor(id)`, `RatonAbajo(p,boton)`, `Pulsable(p)`.
- Tiempo y reacciones: `Tick(dt)` (cada 40 ms), `Idle(r)`, `AlDecir(texto,cara)`, `AlMover()`, `AlRomperse()`.
- Ayudantes que tiene a mano: `P` (el panel), `K` (la skin), `Decir`, `DecirFijo`, `Sonido(clave)`, `Azar`, `Invalidar`, `Cara(clave,ms)`, `PcUsuario`, `EnBarra(boton)`.

## Lecciones aprendidas (lÃ©elas antes de tocar nada)
- **`App.Panel = this`** es la **primera lÃ­nea** del constructor de `VentanaPanel`. Si no, el `Tema` de las herramientas se queda en rojo.
- **Botones del panel**
  - Para saber si un botÃ³n es de la barra de arriba, usa `EnBarra(b)`.
  - Los botones de apps llevan su `BotonDef` en `b.Tag`.
- **MÃºsica de skin:** siempre por `Compartido\MusicaFondo`.
  - No suena si el sonido estÃ¡ apagado ni si `Musica.Sonando` (la del usuario).
  - Durante una intro, protege el `musica.Tick()` para que la canciÃ³n no empiece antes de tiempo: `if (!P.Transicion || musica.Activa) musica.Tick();` (ver `Tetra.cs`, `Clima.cs`).
- **Estado que sobrevive al cambiar de skin:** en c00lgui eran variables `$script:`. AquÃ­ van en campos `static` (ver Guillotina, Zodiac, Mikaela, Dune).
- **Sonidos que salen solos:** el ajuste `SonidosAzar` los apaga. "Salir solo" = mientras `Sonidos.Azar` es true: lo pone `IdleTick` (frases sueltas, `Es.Idle`, glitch) y las charlas que empezaron por idle. Todo sonido pasa por `Sonidos.De`, `Sonidos.Archivo` o `Sonidos.Sistema` (los de Windows), que lo miran con `Sonidos.Mudo`. No llames a `SystemSounds...Play()` directamente.
- **Skins archivadas:** no salen en el menÃº, ni en charlas, ni en las opiniones al azar de las demÃ¡s (`OpinionAzar`). Conservan sus frases.
- **Sonido de las skins:** mira `App.Sonido`, no `App.Aj.Sonido` (este Ãºltimo es solo el ajuste; `App.Sonido` tambiÃ©n respeta "No molestar").
- **Fondo animado:** necesita `app.manifest` (Windows 8+); sin Ã©l, Windows no pinta la ventana detrÃ¡s de los iconos en 24H2. Nunca mandes 0x052C con (0xD, 0): rompe otros fondos animados. En pruebas, `EXE_FONDO_PRUEBA` la deja enganchada pero fuera de la pantalla. El usuario ya tiene un fondo de vÃ­deo con mpv: la ventana avisa de "otro fondo animado".
- **WebView2 (YouTube sin anuncios):** sus 3 DLL (`Microsoft.Web.WebView2.Core.dll`, `.WinForms.dll`, `WebView2Loader.dll`, del paquete NuGet `Microsoft.Web.WebView2` 1.0.4402.50; licencia en `WebView2-LICENSE.txt`) van **junto a EXE.exe** y en el repo; `compilar.ps1` las referencia y las copia junto a las pruebas. Solo `YouTubeVista.cs` usa sus tipos (los campos son `Control`/`object`), asÃ­ el programa abre aunque falten. Es de 64 bits (`WebView2Loader` x64). uBlock (GPL) **no** va en el repo: se baja al abrir. Medido el 18/12/2026 (mismo vÃ­deo, memoria del Administrador de tareas): mini sin uBlock ~484 MB, con uBlock ~559 MB, Edge ~505 MB, Brave ~482 MB; minimizado baja a ~360 MB. Para medir WebView2 usa `GetProcessInfos()` o `Get-Process msedgewebview2` (Win32_Process no ve todos sus procesos).
- **Editor nuevo y conexiones:** Edge abre 6 conexiones por direcciÃ³n como mucho y cada `<video>` se queda con una: con 8 vÃ­deos se atascaba (a veces). Por eso el servidor tiene 13 puertas y `puerta()` (motor.js) reparte; los `<video>` llevan `crossOrigin` y el servidor manda CORS solo para nuestra pÃ¡gina. No pongas vÃ­deos en la primera puerta (la de la pÃ¡gina).
- **Copia para el usuario:** con el editor nuevo hay que copiar tambiÃ©n la carpeta `editor\`, no solo `EXE.exe` (y va en el `.zip` de Releases).
- **Voz / micro:** `Micro.Flujo.Read` **nunca** devuelve menos bytes de los pedidos (salvo al acabar): el reconocedor de Windows lo toma como fin del audio y termina al instante (fallo de Ctrl+Alt+V, v8.1). Y nunca se llama a `RecognizeAsync`/`SetInputToâ€¦`/cambiar gramÃ¡tica con el reconocedor en marcha: `Voz.Pedir` lo apunta en `siguiente` y `Terminado` lo arranca. `PruebaVoz` lo prueba con el micro de verdad (`EXE_VOZ_MICRO=1`) y con audio a ritmo real (`EntradaFlujo(pcm, true)`).
- **Marcos por skin (`Herramientas\Marcos.cs`):** el Aero se generalizÃ³ en `Deco` (acento, campo, tÃ­tulo, colores de gel y `Pintar`). `Tema.ConMarco` = tiene marco (gel, etiquetas transparentes, tonos desde el campo); `Tema.Aero` = solo el de SeaDrive (lo usa el editor nuevo). Se elige por estilo (`web` = aero, `tele` = miku / Static Miku, `clima` = Weathergirl, `mlg` = mvp / Mikaela) o con la clave `"Marco"` de la skin (`"no"` = sin marco). Ajustes tambiÃ©n pinta el marco si lo hay. Un marco nuevo = un `Deco` mÃ¡s en `Decos`. `Deco.Plano` = botones planos de dibujos animados (borde negro, un color por botÃ³n segÃºn su sitio) en vez de gel. **Static Miku** = la canciÃ³n Â«staticÂ» de FLAVOR FOLEY (videoclip: platÃ³ de programa infantil, VHS, una Miku que a veces da mal rollo): platÃ³ rojo con lunares, cabecera azul con raya amarilla, arcoÃ­ris, estrellas, rayas de VHS y la tele CH 03 con estÃ¡tica y ojos en la cabecera. **Mikaela** = MLG: MLG, gafas de pÃ­xeles, hitmarker y +100 en la cabecera (lo que siempre se ve); en el fondo doritos, latas verdes, illuminati, lens flare, mira y frases (Â«360 NO SCOPEÂ», Â«GET REKTÂ»...).
- **Ventanas a juego con la skin:** el fondo de las herramientas es `Tema.F` (nunca `Color.Black`: el fondo de la skin si es oscuro, o su color principal muy oscuro si es clara, p. ej. azul marino en SeaDrive), la barra de arriba es `Tema.Cabecera(g, ancho)` (degradado `Barra1`â†’`Barra2` de la skin; nada si es negra, como c00lgui) y el nombre va con `Tema.PincelNombre/PincelSombra/PincelSub`. Ajustes usa `Tema.Subir(Tema.F, n)`. **Ajustes y sus ventanitas** (`Nueva`: Descargas, Archivadas, Editar botones, Tutorial) no llevan el marco de Windows: `VentanaAjustes.Vestir(f, tÃ­tulo)` pone la cabecera de la skin (o su marco), el nombre, X, arrastrar y Esc, y al abrirse baja los controles `CabA` (46). **Color de una skin a mano:** si el acento que sale solo no pega (lo elige `Tema.Acento()` por saturaciÃ³n), pon `"Tema": "#AARRGGBB"` en su skin de `skins.json`, y `"TemaFondo"` para el fondo de sus ventanas (hecho en Sebastian Solace, Pursuer, Kasane Teto y Nanachi). RevÃ­salo con `PruebaTemas` (todas las skins, 9 hojas). `Recolorear` tambiÃ©n pasa el fondo viejo al nuevo. Los acentos muy oscuros (azul puro de Painter) se aclaran un poco. **Frutiger Aero** (SeaDrive, estilo `web`, o una skin con `"Aero": "si"`): `Tema.Aero`; `Tema.Marco(g, w, h, cab)` pinta cielo/agua, aurora, burbujas y cabecera de cristal (sin Aero, solo `Cabecera`); `HBoton` se pinta como botÃ³n de gel (`Tema.Gel`); acento turquesa y campos azul marino; los tonos `TC(n)` van del azul del campo al turquesa; las etiquetas sobre el fondo se vuelven transparentes (`Tema.Transparentar`, al abrir y al recolorear). Los tÃ­tulos de las ventanas dicen lo que son ("Descargar vÃ­deos", "MÃºsica"...) y debajo el nombre de la skin. `PruebaTemas` saca hojas con el panel y todas las ventanas por skin (`EXE_TEMAS_SKINS=a,b` para solo unas).
- **Errores:** usa `Seguro(() => ...)` en los eventos. Si algo falla, lo apunta en `%TEMP%\exe_errores.txt` y el personaje lo comenta.
- **DiseÃ±o a tamaÃ±o base:** todo usa los mismos pÃ­xeles que c00lgui y se escala una sola vez.
  - Controles: `G.Escalar`. Fuentes de controles: `G.Fnt`.
  - Al pintar con `ScaleTransform(App.K)`: fuentes con `G.FntP`.
- **Cambiar de tamaÃ±o (Ajustes > TamaÃ±o):** los controles se escalan al crearlos, pero lo dibujado usa `App.K` al pintar. Por eso, al cambiar `App.K`, toda ventana ya creada se tiene que rehacer: `Herramientas.Reescalar()` (herramientas) y la propia ventana de Ajustes. Si aÃ±ades otra ventana que se esconde en vez de cerrarse, mÃ©tela en `Reescalar`.
- **`[int]` de PowerShell redondea**, no trunca. Para copiar cÃ¡lculos usa `Math.Round` (en `Logo.cs` es `Ri()`).
- **Nombres prohibidos:** la ventana es `VentanaPanel` (no `Panel`, choca con WinForms) y el gancho es `AlAbrirApp` (no `App`). El espacio de nombres es `Exe`; las pruebas van en `Exe.Pruebas`.

## Pruebas
- Cada cosa tiene su `pruebas\Prueba<Cosa>.cs`, con su propio `Main`. Ejemplos Ãºtiles:
  - `PruebaPanel`: las 40 skins.
  - `PruebaIntrosA`â€¦`H`: intros por grupos.
  - `PruebaSamurai`: el arranque.
  - `PruebaDiscusion`, `PruebaAjustes`, `PruebaRoto`.
  - `PruebaDescargador`, `PruebaMusica`, `PruebaTaller`, `PruebaEditor`.
  - `PruebaDescargas` (Ajustes > Descargas, sonidos que salen solos, archivadas).
  - `PruebaNovedades` (kbps del MP3, botones por uso, ZIP / 7Z y EXTRAER con el 7-Zip del PC, 7-Zip en Descargas, menÃº de skins y globo del icono).
  - `PruebaFondo` (No molestar y el fondo animado enganchado de verdad al escritorio, pero fuera de la pantalla).
  - `PruebaEscudo` (arrastrar al panel, vÃ­deo de fondo, escÃ¡ner con un VirusTotal falso en 127.0.0.1, DNS simulado). Nunca pruebes el DNS de verdad ni con un virus de prueba (EICAR): lo hace el usuario.
  - `PruebaYouTube` (navegador mini: entra en YouTube de verdad, sin sonido y fuera de la pantalla; baja uBlock a una carpeta de prueba; mira las dos capas por separado, enlaces de fuera, H.264, buscar, minimizar y que al cerrar no quede nada). Necesita internet.
  - `PruebaDrivers` (Drivers con un JSON de mentira y 3 skins, y luego este PC de verdad; capturas en `%TEMP%\exe_pruebas\drivers\`, que no van al repo).
  - `PruebaVoz` (comandos de voz: la gramÃ¡tica con `Emular` y voz de verdad: Helena, la voz es-ES de Windows, dice las Ã³rdenes a un .wav que se le pasa al reconocedor). **Cierra con `p.Close()` + `Application.ExitThread()`**: con `Application.Exit()` y la ventana de voz y el avisito abiertos se queda colgada (el programa no usa Application.Exit).
  - `PruebaMedir` + `pruebas\medir\medir.ps1`: tiempo de arranque y memoria contra c00lgui.
  - `PruebaEditorNuevo` (editor nuevo entero: ratÃ³n y teclado de verdad por el protocolo de Edge, arrastrar archivos, 8 vÃ­deos a la vez, IA de voz si estÃ¡, exportar y comparar fotograma a fotograma con la vista previa, el sonido por frecuencias y varias skins). Con `EXE_EDI_SOLO=extras` solo mira transiciones, efectos, letras y sonidos (2 min); con `EXE_EDI_SOLO=voces`, las pistas que salen solas, las 65 voces (tambiÃ©n la de calidad) y Mejorar la voz con una voz con ruido (1 min); con `EXE_EDI_SOLO=bajar`, la pestaÃ±a BAJAR de verdad en YouTube (necesita internet, 2 min; no va en la pasada entera); con `EXE_EDI_SOLO=fotos`, las fotos del README (`capturas\editor\`, un proyecto de ejemplo hecho con ffmpeg y la voz de Windows, carpeta de exportar de mentira: pÃ¡salas a JPG con ffmpeg y mÃ­ralas).
  - `PruebaFotos`: las fotos de `capturas\` para el README (cada skin, mosaico, menÃº, ventanas con 4 skins, momentos de intros). Usa carpetas de mentira (`C:\c00lgui_fotos`, se borra al acabar) y `EXE_USUARIO=jugador` para que no salga el nombre de usuario de Windows (lo dicen Todd Howard, Tetraâ€¦). El Browser no sale bien fuera de la pantalla (solo la web): no se usa. Mira siempre las fotos antes de subirlas: nada personal.
- **El patrÃ³n**
  1. Hacer copia de `skin.txt`/`ajustes.txt` (y `botones.txt`/`archivadas.txt` si se tocan).
  2. `Programa.Iniciar()`.
  3. Poner `App.Aj.Sonido = false; App.Aj.Guia = true;` (si no, la guÃ­a del panda se abre y bloquea).
  4. Crear `new VentanaPanel { StartPosition = Manual, Location = (-5000, 100) }`.
  5. Usar un `Timer` que pulse CONTINUAR del aviso y espere a `!p.Ocupado && !p.IntroActiva` antes de cada paso.
  6. Al final: `Application.Run(p)` y restaurar los archivos en el `finally`.
- **Capturas:** `p.IOv.DrawToBitmap(...)` (o del panel) a la mitad de tamaÃ±o, en `%TEMP%\exe_pruebas\<cosa>\`. Las de referencia de c00lgui estÃ¡n en `%TEMP%\c00lgui_diagnostico\`.
- **Resultado:** "0 errores internos" significa que `%TEMP%\exe_errores.txt` no existe al acabar. BÃ³rralo al empezar.
- **Subagentes:** pueden trabajar en paralelo **si cada uno tiene sus propios archivos**. Cada uno usa su propia prueba y su propio `-Salida`.
  - PÃ¡sales `herramientas_port\INSTRUCCIONES_ESTILOS.md` o `INSTRUCCIONES_INTROS.md` y `CHULETA.md` (la equivalencia de nombres PS â†’ EXE).
  - El cÃ³digo de c00lgui ya estÃ¡ recortado por skin en `herramientas_port\estilos_ps\` e `intros_ps\`.

## Datos
- `datos\skins.json`: las 40 skins y 7 grupos. Los colores van como `"#AARRGGBB"`. Se generÃ³ con `herramientas_port\exportar_skins.ps1` a partir de c00lgui.ps1.
- `skins\<skin>\`: imÃ¡genes, GIF, sonidos y fotogramas de intros. `skins\logo\` es el arranque, y `skins\logo\samurai\` tiene 150 fotogramas JPG a 15 fps + `samurai.mp3`.
- `dialogos\` (charlas y opiniones), `lore\`, `archivadas.txt`.
- **Copia para el usuario:** `C:\Users\josea\Downloads\ASSISTENTE-O-NS\` (EXE.exe + datos + skins..., sin cÃ³digo). Si cambias el programa y el usuario lo va a probar desde ahÃ­, actualiza esa copia.

## CÃ³mo hacer cosas tÃ­picas
- **Cambiar algo de una skin:**
  1. Busca su estilo en `datos\skins.json`.
  2. Abre su archivo con `grep -l 'EstiloDe("x")'`.
  3. Cambia el gancho que toque.
  4. Prueba con capturas.
- **Una intro nueva para una skin:**
  1. `public override bool Intro(string msg) { P.IntroOverlay(...); return true; }`.
  2. Los recursos van en `P.IRecursos` y los sonidos en `P.IReproductores`.
  3. Respeta `App.Aj.Sonido`.
- **Una skin nueva:**
  1. AÃ±Ã¡dela a `skins.json` con sus recursos en `skins\<nombre>\`.
  2. Si hace algo propio, crea `src\Estilos\<Nombre>.cs` con `[EstiloDe("estilo")]`. Se registra solo.
- **Cambiar el arranque:** estÃ¡ en `Panel\Logo.cs` (y `Aviso.cs` â†’ `Arranque`).

## Estado
- **Hecho** (todo con su prueba, 0 errores internos):
  - Las 40 skins con sus estilos e intros.
  - Arranque: aviso â†’ logo â†’ samurÃ¡i â†’ intro de la skin.
  - Discusiones, guÃ­a del panda, Ajustes, archivadas, editor de botones, tutorial y "Algo se ha roto".
  - Las 4 herramientas.
- **Cambiado a propÃ³sito respecto a c00lgui:**
  - La animaciÃ³n de la inactividad (la torre de Arasaka, las cÃ¡maras, la oficina) **se ha quitado**. En su lugar va el vÃ­deo del samurÃ¡i con el logo c00lgui "AHORA EN C#".
  - "Algo se ha roto" solo se dice una vez cada 15 s.
- **Sin probar:**
  - El sonido en general (lo comprueba el usuario).
  - Instalar el motor desde GitHub, la IA y 7-Zip (este PC ya tiene 7-Zip: el Taller usa ese).
  - Arrastrar el panel con un invitado.
  - El botÃ³n "Probar" del editor de botones.
- **Segundo plano** (FUTURO #1 y #4, hecho):
  - La X esconde el panel junto al reloj; el ajuste `AlCerrar` elige entre esconder y salir.
  - Escondido, se para todo lo de la skin (`Es.Salir`, timers) y las herramientas siguen.
  - "Abrir al encender" crea `ASSISTENTE-O-NS.lnk` en la carpeta Inicio con `--segundo-plano`.
  - En las pruebas: `Bandeja.Crear(false)` (icono invisible, sin globos) y `EXE_INICIO` (carpeta de Inicio falsa). Nunca toques la carpeta Inicio de verdad.
  - **`EXE_UNICO`** da otro nombre al candado de "solo uno abierto". Ponlo en toda prueba que llame a `Bandeja.SoyElPrimero()`: si no, choca con el programa que el usuario tenga abierto (y le saca el panel en la pantalla).
  - El menÃº del icono tiene "Cambiar de skin" (un submenÃº por grupo, sin las archivadas; `SkinDesdeBandeja`). Con el panel escondido, lo que acaba (descargas, taller) sale en un globo (`Bandeja.Globo`, desde `Gratis.Avisar`).
- **Ajustes > Descargas** (fase 0 "Extensiones", hecho a medias): ver, bajar y borrar el motor y las dos IA. Falta: Actualizar, la versiÃ³n de cada una, el espacio total y "Actualizar todo".
- **No molestar** (icono del reloj: 30 min / 1 h / 2 h / hasta que lo quite) y **fondo animado** (botÃ³n Fondos), 17/12/2026. Sin comprobar con los ojos en el escritorio de verdad (lo mira el usuario).
- **VÃ­deos de fondo, arrastrar al panel, escÃ¡ner de virus y DNS sin anuncios** (18/12/2026). Sin probar de verdad: cambiar el DNS (necesita administrador: lo prueba el usuario) y VirusTotal real (falta su clave).
- **YouTube sin anuncios** (navegador mini, 18/12/2026): `PruebaYouTube` 0 fallos (con uBlock y solo con la capa de c00lgui, el vÃ­deo suena sin anuncio). Sin probar: iniciar sesiÃ³n con Google, la pantalla completa y el sonido (lo mira el usuario).
- **Comandos de voz** (18/12/2026): `PruebaVoz` 0 fallos (entiende la voz de Windows: "cambia a Kalo", "abre los fondos", "busca en YouTube â€¦"). Sin probar: el micrÃ³fono de verdad (lo prueba el usuario). Los nombres en inglÃ©s dictados pueden salir "a la espaÃ±ola" ("Minecraft" â†’ "main kraft").
- **Editor de vÃ­deo nuevo** (20/12/2026): `PruebaEditorNuevo` 0 fallos. Ideas aprendidas leyendo OpenCut Classic (MIT; no se ha copiado cÃ³digo). Falta: subtÃ­tulos automÃ¡ticos con IA (hay que elegir motor; si es un .exe, pedir permiso). Sin probar: oÃ­rlo, arrastrar la ventana por la cabecera y los diÃ¡logos de elegir archivo (lo mira el usuario).
- **Kennyoung archivado** (lo pidiÃ³ el usuario) y casilla "Sonidos que salen solos".
- **Medido el 14/12/2026** (`pruebas\medir\medir.ps1`: las dos versiones fuera de la pantalla, sin sonido ni intros, skin c00lgui; memoria = la que se ve en el Administrador de tareas):
  | | c00lgui (PowerShell) | EXE (C#) |
  |---|---|---|
  | Sale la ventana | ~1,9 s (5,9 s la primera vez) | ~0,2 s |
  | Memoria en reposo | ~200 MB | ~58 MB |
  | Tras pasar por las 40 skins | ~338 MB | ~101 MB |
  | Con las 4 herramientas abiertas | ~418 MB | ~158 MB |

## Futuro (lo que queda por hacer)
El plan entero estÃ¡ en **`FUTURO.md`** (para Claude) y en `C:\Users\josea\Downloads\c00lgui - el futuro.docx` (para el usuario, en sencillo). Si cambias el plan en uno, cÃ¡mbialo en el otro; lo que el usuario marque en el Word manda. Lo hecho estÃ¡ marcado con âœ…. **No programes nada de esto sin que el usuario lo pida**, y de uno en uno.
- **Fase 0 (cimientos que faltan):**
  - Separar `skins.json` en una carpeta por skin (base del SDK para modders, #16).
  - Una lista central de acciones (base de #3, del menÃº del icono, de la voz #11 y de la IA con MCP #14).
  - Terminar Descargas: Actualizar, versiones, espacio total.
- **Fase 1: hecha** (#1, #2 kbps del MP3, #3 botones por uso, #4, #5, #6 ZIP / 7Z y EXTRAER). Solo le falta al #4 que el icono sea el de la skin.
- **Fase 2 (medias):** #7 escÃ¡ner de virus, #8 DNS sin anuncios, #9 personaje sentado en la barra de tareas, #10 hablar con los personajes con IA, #11 comandos de voz.
- **Fase 3 (difÃ­ciles):** #14 la IA hace cosas en el panel (MCP), #12 IA local, #13 NPU, #15 asset ripper, #16 SDK para modders.
- **Ideas pequeÃ±as sin decidir** (al final de `FUTURO.md`): skin al azar, tecla rÃ¡pida, arrastrar archivos al panel, copia de seguridad. Hechas: "no molestar", README.
- **Hechos de la fase 2:** #7 escÃ¡ner de virus (sin: subir archivos a VirusTotal, vigilar Descargas, clic derecho del Explorador) y #8 DNS (mÃ©todo A; sin DNS cifrado ni el filtro propio del mÃ©todo C).
- **Limpieza:** los `catch {}` vacÃ­os (errores que se callan).
