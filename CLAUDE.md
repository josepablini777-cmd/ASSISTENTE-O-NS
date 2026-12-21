# ASSISTENTE-O-NS (EXE): c00lgui en C#

Panel de escritorio con skins de personajes, que hablan, reaccionan y tienen intros. También abre apps y trae 8 herramientas (descargador, música, taller, editor, fondo animado, escáner de virus, DNS sin anuncios y YouTube sin anuncios), y se maneja por voz (Ctrl+Alt+V).

- Es el port a C# de **c00lgui**, que estaba en PowerShell: `C:\Users\josea\repos\ASSISTENTE-O-NS\c00lgui.ps1`, unas 21.000 líneas en un solo archivo. En GitHub, la versión antigua está en `ASSISTENTE-O-NS-legacy`.
- La carpeta local se llama `EXE` (es un nombre provisional). En GitHub es `josepablini777-cmd/ASSISTENTE-O-NS`, un repo **público** (desde el 14/12/2026). Todo lo que se sube lo puede ver cualquiera: nada personal en commits ni archivos.
- El port está terminado: las 40 skins, sus intros, las herramientas y las ventanas.
- Ahora se hacen cambios nuevos que pide el usuario. Por ejemplo, el arranque del samurái, que **ya no copia** c00lgui.

## Reglas
- **El usuario.** Escríbele en **español sencillo**. Es gamer, no programador.
  - Explícale qué ha cambiado y qué lo verá en pantalla, no el código.
  - Dale un porcentaje o un estado claro cuando pregunte cómo va.
- **GitHub.** **Haz push solo cuando el usuario lo pida.** Los commits locales sí, cuando termines algo que funcione.
  - `EXE.exe` está en el repo (para que quien baje el código lo pueda abrir). Si cambias el programa, compila antes de hacer commit para que el `.exe` subido sea el último. Para una versión nueva, sube también un `.zip` en Releases (solo archivos de `git ls-files`, nunca los del usuario).
  - Termina el commit con `Co-Authored-By` si el sistema lo pide.
- **c00lgui.ps1 es la referencia** de cómo se comporta todo. Léelo por rangos de líneas (`sed -n 'A,Bp'`, `grep -n`), **nunca entero**. **No lo modifiques.**
- **Pruebas fuera de la pantalla.** Todas las ventanas van en X = -5000. Nunca abras ventanas en medio de la pantalla del usuario.
  - El usuario puede tener `EXE.exe` abierto. Para solo los procesos que hayas arrancado tú.
- **Sus archivos.** `skin.txt`, `ajustes.txt`, `botones.txt`, `archivadas.txt`, `usos.txt`, `vt_cache.txt` y `dns_copia.txt` son del usuario. Toda prueba hace copia de ellos y los deja como estaban.
- **Privacidad.** No pongas su correo ni datos personales en commits ni en peticiones a internet.
- **Codificación.** Los `.cs` van en UTF-8. Los `.ps1` van en UTF-8 **con BOM** y CRLF: sin BOM, Windows PowerShell 5.1 no lee los acentos.
- **Herramientas que no hay.** No instales el .NET SDK sin permiso del usuario; se compila con el Roslyn de Unity.
  - No hay Python en este PC.
  - ffmpeg está en `C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas\ffmpeg\`.
- **Comprobar con los ojos.** Después de cambiar algo visual, haz capturas en una prueba y **míralas** antes de decir que está bien.
  - Las pruebas van con el sonido apagado. Avisa al usuario de que el audio lo tiene que comprobar él.

## Compilar
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1                      # -> EXE.exe (en la raíz)
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas\bin\X.exe -Extra pruebas\X.cs -Main Exe.Pruebas.X
```
- `-ExecutionPolicy Bypass` es obligatorio, porque los scripts están desactivados en este PC.
- Desde Bash, usa `/` en las rutas: `pruebas/bin/X.exe`. Bash se come las `\`.
- **Compilador:** `csc.dll` de Unity 2021.3.38f1, que es Roslyn 3.9. Eso significa **C# 9 como máximo**. Lo ejecuta su propio `dotnet.exe`.
- **Plataforma:** referencias de **.NET Framework 4.7.1**. Corre en el 4.8.1 de Windows, así que no hay que instalar nada.
- **Librerías disponibles:** WinForms, System.Drawing (GDI+), WPF (`MediaPlayer`, `MediaElement`, `ElementHost`), System.Net.Http y `JavaScriptSerializer` (System.Web.Extensions).
- **No hay** NuGet ni `System.Text.Json`.
- Los warnings que ya existen (unos 4) son normales. Solo cuentan los ` error `.

## Mapa del código (`src\`, unos 68 archivos)
| Archivo | Qué hay |
|---|---|
| `Programa.cs` | `Main` e `Iniciar()`: DPI, ajustes, fuentes, skins y botones. Pone el texto GDI+ con `SetCompatibleTextRenderingDefault(true)`, igual que PowerShell, y conecta los errores sin atrapar a `App.Log` + `AlgoRoto()` |
| `Nucleo\App.cs` | Estado global: `App.Raiz` (carpeta con `skins\` y `dialogos\`), `App.Skins`, `App.OrdenSkins`, `App.Aj` (ajustes), `App.K` (escala), `App.Panel`, `App.Log`, `App.Azar`, `App.Rnd` |
| `Nucleo\Datos.cs` | `Json`, ayudantes `D.*`, la clase `Skin` (envuelve el diccionario de la skin: `K.Estilo`, `K.Clic`, `K.Idle`, `K.L("lista")`, `K.S("clave")`...) y `Cargador` |
| `Nucleo\Ajustes.cs` | `ajustes.txt` y `botones.txt`, con el **mismo formato que c00lgui** |
| `Nucleo\Graficos.cs` | Clase `G`: fuentes (`Fnt` ya escalada para controles, `FntP` para pintar), `C()`, `Img`, `GifFrame`, `ImagenCubrir`, `DibujarCubriendo`, `Degradado`, `TextoContorno`, `AnchoTexto`, `DobleBuffer`, `Escalar` |
| `Nucleo\Sonidos.cs` | `Sonidos.De(skin, clave)` reproduce un sonido de la skin; `Sonidos.Callar()`. Ya mira si el sonido está activado |
| `Panel\VentanaPanel.cs` | Ventana principal: botones, páginas, menú de skins, `AplicarSkin`, `Construir`, personajes (`Actor`), texto a máquina (`Decir`, `DecirFijo`), `Glitch`, idle, `Seguro(...)`. Es `partial` y sigue en los archivos de abajo |
| `Panel\Estilo.cs` | Clase base de los estilos de skin y sus ganchos (ver más abajo) |
| `Panel\Aviso.cs` | Aviso de epilepsia al abrir y `Arranque()` |
| `Panel\Logo.cs` | Logo JOSEPABLINI CORPORATION (`LogoInicio`) y vídeo del samurái con el logo c00lgui "AHORA EN C#" (`TransicionSamurai`) |
| `Panel\Intro.cs` | La base de todas las intros: `IntroOverlay`, `SaltarIntro`, `IntroQuitar` |
| `Panel\Discusion.cs` | Discusiones con invitados (clic derecho / idle): ventanita del invitado, charlas de `dialogos\`, efectos |
| `Panel\Guia.cs` | Guía del panda (la primera vez que se abre) y `AplicarAjustesPanel()` |
| `Panel\Sentado.cs` | **Personaje sentado en la barra de tareas** (FUTURO #9). Solo skins con `"Sentado"` en `skins.json` (`Carpeta`, `Alto` a 100 %, `Fps`, `Vaiven`, `Raro`, `RaroFps`, `RaroSeg`): de momento **SeaDrive** (su GIF, fondo blanco quitado) y **Static Miku** (recortada del videoclip: de frente 0:31.8–0:35.8 y «de espaldas con el cuchillo» 0:39.5–0:41.5). Fotogramas = PNG transparentes `skins\<skin>\sentado\<anim>_NN.png`, hechos con `herramientas_port\RecortarSentado.cs` (rellena el fondo desde el borde: modos `blanco`, `negro`, `color`; los comandos exactos van en su cabecera). `VentanaSentado` = ventana *layered* (`UpdateLayeredWindow`, alfa por píxel; NOACTIVATE + TOOLWINDOW; lo transparente deja pasar el clic). Pies en `WorkingArea.Bottom` + 3 px, abajo a la derecha (o `SentadoX`, 0..1, al arrastrar). Ajuste `Sentado`: `escondido` (solo con el panel escondido, de serie) / `siempre` / `nunca` (menú del icono «Personaje en la barra» y su clic derecho). `Actualizar()` se llama en `Construir`, `Esconder`, `EsconderAlArrancar` y `Reaparecer`; el reloj de 1 s (`Vigilar`) lo vuelve a poner encima, lo esconde en pantalla completa (`SHQueryUserNotificationState` + ventana delante que tapa el monitor), dice frases `Idle` (3-7 min, no con No molestar) y el momento raro (5-15 min). `Bandeja.Globo` → si está a la vista, lo dice él (`Sentado.Decir`). **Clic derecho** = menú con «♥ Acariciar» (`Acariciar`: corazones, se encoge de gusto y dice una de sus `"Caricias"` de skins.json) y «¡Haz algo!» (`HazAlgo`: salto con frase o su momento raro); frotar el ratón por encima (4 idas y vueltas en 1,5 s, `Frotar`) también acaricia. **Encima de juegos** (ajuste `SentadoJuegos`, de serie sí; en el clic derecho y en el menú del icono): en pantalla completa no se esconde y se pone en el borde de abajo de la pantalla (`enJuego`); la pantalla completa exclusiva de DirectX no deja que se vea nada encima. En pruebas: `EXE_SENTADO_PRUEBA` (en X = -5000, sin mirar la pantalla completa); `Sentado.Cuadro` = lo último pintado, `PintadoOk`. `PruebaSentado` |
| `Panel\VentanaAjustes.cs`, `Archivadas.cs`, `EditorBotones.cs`, `Tutorial.cs` | Las ventanas de Ajustes |
| `Panel\Bandeja.cs` | Segundo plano: icono junto al reloj (`Bandeja`, con menú), `Esconder`/`Reaparecer`/`CerrarConX`, arrancar escondido con `--segundo-plano` (lo usa el acceso directo de Inicio) y "solo uno abierto" (`Bandeja.SoyElPrimero`, Mutex + evento) |
| `Panel\Roto.cs` | "Algo se ha roto": `AlgoRoto()` (como mucho cada 15 s) → `Estilo.AlRomperse()`, con una frase por estilo |
| `Panel\Descargas.cs` | Ajustes > Descargas: motor de vídeos (yt-dlp, ffmpeg, deno) e IA "fondo" (Taller) y "voz" (Editor). Ver si están y cuánto ocupan, bajarlos (abre la herramienta que lo instala: `Descargador.InstalarMotor()`, `Taller.InstalarKit(kit)`) o borrarlos (segundo clic para confirmar; la base de Python de `herramientas\ia` se va con la última IA). En pruebas, `EXE_MOTOR` apunta a una carpeta falsa |
| `Panel\PorUso.cs` + `Nucleo\Usos.cs` | Botones ordenados por uso (ajuste `OrdenBotones` = mano/uso). Los clics van a `usos.txt` (por días, solo cuentan 30). `BotonesEnOrden()` da el orden; el nuevo solo se aplica con el ratón fuera del panel (`RevisarOrden`, cada segundo) |
| `Herramientas\Fondo.cs` + `FondoEscritorio.cs` | Fondo animado ("wallpap3r", como Wallpaper Engine): un GIF o imagen detrás de los iconos del escritorio. `Fondo` = la ventana; `Escritorio` = la ventana hija pegada al escritorio (ver el comentario de arriba del archivo: Progman, 0x052C, 24H2); `Animacion` = los cuadros del GIF ya preparados. Se recuerda en `FonActivo`/`FonArchivo` y vuelve al arrancar (`Escritorio.AlArrancar`). Se pausa si no se ve (`MotivoParaPausar`) |
| `Herramientas\FondoFuentes.cs` | Lo que se pone de fondo: `FuenteFondo` (base), `Animacion` (GIF/imagen, cuadros ya preparados) y `VideoFondo` (MP4 con ffmpeg: `-stream_loop -1`, cuadros BGRA por la salida, un hilo los lee a su ritmo; en pausa deja de leer y ffmpeg se para). La vista previa abre el vídeo pequeño (640x360); al ponerlo de fondo se abre al tamaño de la pantalla (`Grande`) |
| `Herramientas\Escaner.cs` | Escáner de virus: Defender (`MpCmdRun -Scan -ScanType 3 -File x -DisableRemediation`, sin admin) + VirusTotal por huella (SHA-256, `GET /api/v3/files/{sha}`, clave en `VtClave`, 4 por minuto, caché 7 días en `vt_cache.txt`). Nunca sube archivos. En pruebas, `EXE_VT_URL` = servidor falso |
| `Herramientas\SinAnuncios.cs` | DNS sin anuncios (en el panel se llama **"Anti-anuncios PC"**; el de serie antes era "Sin anuncios" y `Botones.Cargar` lo renombra en los `botones.txt` viejos, y añade "Browser integrado" una vez: `BotonesV`): un PowerShell como administrador (runas) que guarda cómo estaba (`dns_copia.txt`, solo la primera vez), cambia el DNS de los adaptadores con puerta de enlace, comprueba que internet va (si no, lo deja como estaba) y mira si bloquea doubleclick.net. "COMO ESTABA" restaura la copia. En pruebas, `EXE_DNS_SIMULAR` (sin admin, -WhatIf). La clase NO se llama `Dns` (chocaría con System.Net.Dns) |
| `Herramientas\YouTube.cs` + `YouTubeVista.cs` | **Browser integrado** (botón del panel `c00lgui:youtube`; en el menú del icono, "Browser integrado (YouTube sin anuncios)"). Barra: atrás/adelante/inicio/recargar, buscador con pista, BUSCAR, estado ("✔ Sin anuncios (2 protecciones)", al pasar el ratón lo explica), ¿CÓMO VA? (tarjeta de ayuda, sale sola la primera vez: `YtAyuda`) y OPCIONES (menú por secciones con explicación en cada opción). YouTube sin anuncios: navegador mini con **WebView2** (el motor de Edge que trae Windows). Solo YouTube y el inicio de sesión de Google; lo demás se abre en el navegador normal (`Permitido`, `AbrirFuera`). **Capa 1:** uBlock Origin Lite, que se baja solo de GitHub (`releases/latest`, el `.chromium.zip`) a `%LOCALAPPDATA%\ASSISTENTE-O-NS\youtube\ubol\<versión>` y se mira si hay nueva cada 7 días (`YtMirado`). **Capa 2:** `YouTube.Script` (JSON.parse / Response.json / ytInitialPlayerResponse sin `adPlacements`..., CSS de los huecos, vigía que salta el anuncio, quita el aviso de bloqueador, H.264 opcional) + `WebResourceRequested` corta las webs de anuncios (`Cortar`). Minimizado → `MemoryUsageTargetLevel.Low`. Ajustes `Yt*`; `YtPanel` = el botón YouTube del panel abre aquí (en `Lanzar`). En pruebas: `EXE_YT_DIR`, `EXE_YT_MUDO`, `EXE_YT_PRUEBA` (fuera de la pantalla y los enlaces de fuera no se abren) |
| `Nucleo\Voz.cs` + `Herramientas\VozVentana.cs` | **Comandos de voz** (#11): reconocimiento de voz de Windows (`System.Speech`, es-ES, sin internet) con gramática cerrada. `Ctrl+Alt+V` (RegisterHotKey, ajuste `VozTecla`) escucha UNA orden; "palabra mágica" (`VozMagica`, apagada de serie) escucha siempre y solo hace caso a "oye cool gui …". `Voz.Ordenes()` = fijas + una por botón del panel ("abre X") + una por skin sin archivadas ("cambia a X", con `Apodos` para nombres raros) + dictado ("busca en YouTube …" → Browser integrado). `VozAviso` = el avisito junto al reloj ("Te escucho…" / "✔ orden"). `VozVentana` = botones, sección MICRÓFONO (elegir micro, PROBAR MICRO con barrita de nivel, atajos a `ms-settings:privacy-microphone` y `ms-settings:sound`) y lista de lo que se puede decir. **`Nucleo\Micro.cs`**: c00lgui lee el micro él mismo (waveIn, 16 kHz mono) para poder elegirlo (`VozMicro`; "" = el de Windows) y medir el nivel; lo pasa al reconocedor con `SetInputToAudioStream(Micro.Flujo)`. Solo está abierto mientras alguien lo usa (`Micro.Usar("escucha"/"siempre"/"ventana")`). Ceros exactos 2 s = Windows no deja (privacidad). Palabra mágica corta: «oye cool» (y muchas variantes). Para la skin c00lgui: **"culgui" todo junto**, «la normal», «la roja»: "cul gui" separado y "cul" a secas se confunden con "Kalo" (probado con la voz de Windows). En pruebas: `EXE_VOZ_PRUEBA` (sin micro ni tecla; `Voz.Emular(texto)`, `Voz.Entrada(wav)` y `Voz.EntradaFlujo(pcm)`, que va por el mismo camino que el micro) |
| `Herramientas\Torrent.cs` + `Aria2.cs` | **Torrents** (botón `c00lgui:torrent`, `BotonesV` 3 lo añade a los `botones.txt` viejos; menú del icono; voz «abre los torrents»; soltar un `.torrent` en el panel). Motor: **aria2 1.37.0** (GPL), se baja la primera vez de su GitHub oficial con SHA-256 fijo (el mismo que Scoop) a `herramientas\aria2`. c00lgui lo arranca escondido y le habla por **JSON-RPC** en 127.0.0.1 (puerto libre + clave al azar, `--stop-with-process`). Sesión (lo que va a medias) y DHT en `%LOCALAPPDATA%\ASSISTENTE-O-NS\torrent` (`EXE_TOR_DATOS` en pruebas); al arrancar c00lgui, si hay sesión, sigue (`Torrent.AlArrancar`); al salir, `Aria2.Parar` la guarda. Trackers públicos añadidos para ir más rápido. Ajustes `TorCarpeta`, `TorCompartir` (minutos al acabar; 0 = nada, -1 = siempre), `TorLimite`/`TorSubida` (KB/s). OJO con `Rpc("tellActive", (object)Claves)`: sin el cast, `params` reparte el array. `PruebaTorrent` baja de verdad un torrent legal de 2,8 MB (archive.org, dominio público) sin compartir |
| `Herramientas\EditorNuevo.cs` + `EditorVista.cs` + carpeta **`editor\`** | **Editor de vídeo nuevo** (20/12/2026), el que se abre siempre. La pantalla es una página web (`editor\`) en WebView2; C# solo pone archivos, ffmpeg, diálogos, IA de voz y proyectos. `nucleo.js` = proyecto, pistas, elementos, deshacer, fotogramas clave; `pintor.js` = **el único que pinta** (vista previa y exportación usan el mismo: por eso salen iguales); `motor.js` = puente con C# y reproductor; `linea.js` = línea de tiempo; `exportar.js` = codifica con WebCodecs (GPU) + mezcla de sonido para ffmpeg; `app.js` = paneles, propiedades (por pestañas como CapCut: `PESTS_PROP`, `PEST_DE` dice en qué pestaña va cada sección; `verProp(k)` salta a una; cada sección es una `.tarjeta`), ratón, atajos, proyectos; `grafica.js` = WebGL: `mezclar` (477 transiciones de `lib/gl-transitions.json`, MIT, tipo `gl:<id>`) y `efecto` (57 efectos propios: `it.efectos = {id: 0..100}` en vídeos e imágenes, o un elemento `tipo: 'efecto'`, que cambia todo lo de abajo); `extras.js` = paneles de transiciones, efectos y sonidos; `sonidos.js` = 25 efectos de sonido hechos con matemáticas (se guardan en `sonidos\`); **Mejorar la voz (IA) y voces de calidad** (`EditorVoz.cs`, `procDe`/`procesar` en motor.js): un clip con `it.limpia` (no/suave/normal/afondo) o con voz se pasa una vez por ffmpeg a `Base(r)_p_<clave>.wav` (clave = huella de medio + fuente + limpieza + filtro); la vista previa lo oye (`/pr/<id>~<clave>`) y la exportación lo usa (`pr` en las entradas): suenan igual. Mientras se hace, suena la cadena de Web Audio. Limpieza = RNNoise (`arnndn`, modelo `editor\ia\sh.rnnn`, sin derechos de autor) + afftdn, adeclick, deesser, EQ, compresor y volumen a -16 LUFS (ebur128 + volume); A FONDO = antes la IA de separar. En la versión de calidad el tono va con rubberband, y `['tono', k, f]` mueve los formantes × f (categoría PERSONAS). **OJO, este ffmpeg (9.1, dic. 2026) se cae (segfault):** con `aeval` si el audio no es estéreo (siempre `aformat=...stereo` antes) y con `arnndn` en el último trozo (siempre `asetnsamples=n=480:p=1` antes). `bajar.js` + `EditorBajar.cs` = **pestaña BAJAR** (buscar en YouTube con `ytsearch12:`, o pegar un enlace; modos VÍDEO / SONIDO / SOLO VOZ / SOLO MÚSICA): cada descarga es su propio yt-dlp (no usa `Largo`, se puede bajar varias y seguir editando), eventos `cs:bajar`, ✖ cancela y borra los `.part`; al acabar entra en MEDIOS. SOLO VOZ/MÚSICA = baja el sonido, `separar` (la IA de voz, en cola de una en una) y `guardarSeparado` copia el wav como «… (solo voz).wav». En pruebas baja a `<EXE_EDI_DIR>\bajadas`; `voces.js` + `voces-proc.js` (AudioWorklet) = **cambiador de voz** (65 voces, pestaña VOCES; `it.vozMod`, `it.semis`): cada voz es una lista de pasos que se hacen dos veces con las mismas cuentas, en Web Audio (`cadena`) y en filtros de ffmpeg (`filtroVoz`, dentro de `mezcla`); la prueba compara las dos por voz (nivel y bandas, ±3,5 dB). Si añades un tipo de paso, hazlo en los dos sitios y mídelo (el `chorus` de ffmpeg no coincidía: el coro es retraso + vibrato). **Pistas como en CapCut:** un proyecto nuevo solo tiene la PRINCIPAL; las demás salen solas (`buscarPista`/`nuevaPista` con su clase: VÍDEO, TEXTO, AUDIO, EFECTO; cada cosa en pistas de lo suyo) y se van al quedarse vacías; `arreglarViejo` quita las vacías de serie de los proyectos de antes. La línea (`linea.js`, cabecera `CAB` = 150) tiene hueco arriba para soltar una capa nueva, botón de transición entre clips pegados y «+» al final de la principal (`zonasDe`), y `pasando` enseña dónde caerá lo que se arrastra. Las miniaturas quietas son dos hojas (`lib/transiciones.jpg`, `lib/efectos.jpg`): **si cambias la lista o el orden**, pasa la prueba y copia las dos de `%TEMP%\exe_pruebas\editor2\` a `editor\lib\`. La colección se regenera con `herramientas_port\transiciones.pl`. Lo que destella va en la categoría `rayos` / con ⚡ (la prueba lo mide) y no sale con el modo epilepsia. Favoritas en `prefs.json` (localStorage no vale: el puerto cambia cada vez). `window.ED` = acceso para las pruebas. Servidor en 127.0.0.1 con clave al azar (`Responder`); mensajes en `Atender`. Lo que Edge no abre (AVI, GIF, HEVC…) se convierte solo (`HacerCopia`). Datos en `%LOCALAPPDATA%\ASSISTENTE-O-NS\editor` (proyectos, caché de 60 días). Colores: `TemaJs` → `tema()` en app.js. El **clásico** (`Editor.cs`) sigue: se abre si falta WebView2 o ffmpeg y desde MENÚ. En pruebas: `EXE_EDI_DIR` y `EXE_EDI_PRUEBA` (obligatorio si algo abre el editor: si no, sale en la pantalla) |
| `Herramientas\MusicaYt.cs` | **Música: pestaña ▶ YOUTUBE MUSIC** (y las barras que se mueven, `PintarVis`, al BPM si lo sabe). La ventana de Música (900×600) tiene dos pestañas en la cabecera: ♪ MI MÚSICA (la biblioteca de siempre; sus controles en `soloMi`) y ▶ YOUTUBE MUSIC (`soloYt`, `Modo(yt)`). music.youtube.com en un `YtVista` propio con el **mismo perfil** que el Browser integrado (`YouTube.Dir\datos`, uBlock + capa de c00lgui); se abre la primera vez que se pulsa la pestaña. `YtVista.Iniciar(..., extra)` mete un script más y `YtVista.Mensaje` da los mensajes que no son "ad:": el script `Extra` avisa con `mus:play`/`mus:pausa` y lo tuyo se pausa (y al revés, `PausarYt`); mientras suena, `Musica.Sonando` = true (las skins callan). `Preguntar` (cada segundo) lee qué suena (`movie_player.getVideoData()` + la barra de YTM) en `YtAhora`. **⬇ DESCARGAR LA QUE SUENA** = un yt-dlp por canción (`DescargarYt`), MP3 con portada y datos a la carpeta elegida, como `%(artist,uploader)s - %(track,title)s.mp3` (quita " - Topic"). El aviso de cookies de Google sale con fondo blanco (si no, negro sobre negro). `PruebaMusicaYt` (internet y motor): cookies, buscar, poner Never Gonna Give You Up, pausas cruzadas y bajar «Me at the zoo» de verdad (ese no se puede poner en YTM: «no disponible»; `EXE_MUSYT_ID` cambia la canción) |
| `Herramientas\Drivers.cs` | **Drivers y actualizaciones** (botón `c00lgui:drivers`, `BotonesV` 4 lo añade a los `botones.txt` viejos; menú del icono; voz «abre los drivers»). Solo mira, sin administrador: dos PowerShell escondidos que devuelven JSON (`ScriptComp`: Win32_VideoController, Win32_PnPSignedDriver MEDIA/NET de PCI/HDAUDIO/USB sin Microsoft, BaseBoard, BIOS, Processor y Win32_PnPEntity con error; `ScriptWu`: COM `Microsoft.Update.Session`, `IsInstalled=0 and IsHidden=0`, Type 2 = driver, 20-60 s en segundo plano). Gráficas virtuales (no PCI o "Meta Virtual"...) aparte. Driver de más de 1 año = amarillo + enlace a la web OFICIAL (`Web()`: NVIDIA, AMD, Intel, Realtek, MSI, ASUS...; solo abre la web). INSTALAR TODO (sale si hay algo en Windows Update; segundo clic para confirmar): PowerShell con runas que busca, baja e instala (`ScriptInstalar`, resultado en `%TEMP%\exe_drivers\resultado.txt`); con `EXE_DRV_FALSO` se simula y no instala nada. Códigos de error explicados en `Codigo()` (el 45 no cuenta; el 22 se enseña pero no suma). `Pendientes` = WU + drivers viejos (sin la BIOS) + problemas. **PROGRAMAS DEL FABRICANTE** (`Fabricantes()`, según tus componentes): lo que Windows Update no da (gráfica, Wi-Fi, red de la placa) lo actualizan solos NVIDIA App, AMD Software: Adrenalin, MSI Center, Intel DSA, Armoury Crate o Gigabyte Control Center; se mira si los tienes (programas instalados + apps de la Tienda, en `ScriptComp`), cómo activarles la actualización automática, ABRIR (exe o `shell:AppsFolder\<familia>!App`) e INSTALAR con winget (`MSI.MSICenter`, `Intel.IntelDriverAndSupportAssistant`; con `EXE_DRV_FALSO` se simula) o su web. c00lgui no baja drivers de fuera de Windows Update ni de esos programas. **INSTALAR SOLOS** (enlace ACTIVAR/QUITAR arriba de la lista): una tarea de Windows `c00lgui - drivers solos` (SYSTEM, cada día a las 12:00 + StartWhenAvailable, solo con red) que instala los DRIVERS de Windows Update menos los de la gráfica (`DriverClass` Display) y nunca reinicia. Ponerla o quitarla = un PowerShell con runas (`ScriptSolos`); el trabajo (`Trabajo`) va DENTRO de la tarea con `-EncodedCommand` (nada de archivos que se puedan cambiar para correr cosas como admin). Resultado en `%ProgramData%\ASSISTENTE-O-NS\drivers\resultado.txt` (`fecha|OK|bien|total|reinicio=si` + nombres; carpeta solo escribible por SYSTEM/admin, icacls); `Drivers.AlArrancar` lo mira al minuto y cada 30 min y lo dice una vez (`RevisarSolos`, globo o el personaje; lo visto en `%LOCALAPPDATA%\ASSISTENTE-O-NS\drivers_visto.txt`). Si `schtasks /query` la encuentra (sin admin), está activado. En pruebas: `EXE_DRV_FALSO` (ruta de un JSON de mentira, no lanza PowerShell ni abre webs, y ACTIVAR se simula), `EXE_DRV_ESPERA` y `EXE_DRV_RES` (otro resultado.txt) |
| `Herramientas\Navegadores.cs` | **Mis navegadores** (botón «Mis navegadores» del panel, `c00lgui:navegadores`, `BotonesV` 5 lo añade a los `botones.txt` viejos; menú del icono «Mis navegadores»; voz «abre mis navegadores»; en OPCIONES del Browser integrado «Abrir con mi cuenta»). Detecta los tipo Chrome —Edge, Chrome, Brave, Vivaldi, Opera y Opera GX (`Defs`)— y **Firefox** (`Firefox()`): mira si existe su carpeta de datos y busca su `.exe` (App Paths del registro + rutas típicas, `BuscarExeSimple`). Lee los PERFILES: los Chrome del `User Data\Local State` (`profile.info_cache`, JSON **sin cifrar**: nombre + cuenta; orden de `profiles_order`); Firefox de `%APPDATA%\Mozilla\Firefox\profiles.ini` (`LeerIni`; cuenta de `signedInUser.json` mejor esfuerzo). **NO descifra ni copia contraseñas ni cookies**: al pulsar un perfil abre el navegador REAL ya con la sesión del usuario (`Abrir`, por `Nav.TipoArg`): Chrome `--profile-directory="<dir>"`, Firefox `-P "<nombre>"`, Opera sin argumento. La ventana (`Mostrar`, scroll, botón ↻ para volver a mirar, nombres largos con «…») sigue el patrón de las demás (`Tema`, `HBoton`). En pruebas: `EXE_NAV_DIR` (carpeta con navegadores Chrome de mentira, cada subcarpeta con su `User Data\Local State`), `EXE_NAV_FF_INI` (un `profiles.ini` de mentira para Firefox) y `EXE_NAV_PRUEBA` (no abre nada de verdad; apunta `Navegadores.UltimoLanzado`). `PruebaNavegadores` lo mira también a tamaño grande (0 fallos) |
| `Panel\Soltar.cs` | Arrastrar archivos al panel: menú con Taller / Editor / Poner de fondo / Buscar virus. `ActivarSoltar` engancha los controles según aparecen (ControlAdded) |
| `Nucleo\NoMolestar.cs` | "No molestar" del icono del reloj: `App.Sonido` (= ajuste Sonido y no "no molestar"), sin idle ni globos |
| `Estilos\*.cs` | Un archivo por skin: `[EstiloDe("estilo")] class X : Estilo`. El nombre del estilo es el `Estilo` de la skin en `skins.json`, por ejemplo `lobo` = Angela o `capo` = Kalo. Para encontrar el archivo: `grep -l 'EstiloDe("lobo")' src/Estilos/*.cs` |
| `Estilos\Compartido\` | `Sacudidor` (temblor del panel), `MusicaFondo` (música de skin), `Limbus`, `Intros` (dibujos compartidos entre intros: PROELIUM, hexágonos, sirenas y flechas...) |
| `Herramientas\` | `Comun.cs` (`Herramientas`, `Tema`, `HBoton`, `Motor`, `Util`...), `Descargador.cs`, `Musica.cs`, `Taller.cs`, `Editor.cs` + `EditorLienzo.cs`. Cada herramienta es una clase estática con `Mostrar(...)` y `CerrarTodo()` . `Siete.cs`: 7-Zip para el Taller (ZIP / 7Z y EXTRAER): usa el del PC si lo hay; si no, lo baja de GitHub (versión fija 26.06 con su SHA-256) a `herramientas\7zip` |

## Cómo funciona
**Arranque**
0. `Main`: si ya hay uno abierto, lo enseña y se cierra (`Bandeja.SoyElPrimero`). Crea el icono junto al reloj. Con `--segundo-plano` (el acceso directo de Inicio) el panel se queda escondido; lo siguiente pasa cuando se abre desde el icono.
1. Al abrir sale `MostrarAviso()`.
2. CONTINUAR llama a `Arranque()`.
3. Si `Aj.Intros && !Aj.Epilepsia` → `LogoInicio()` (130 pasos) → `TransicionSamurai()` → `Es.Llegar(null)` (la intro de la skin).
4. Si no, va directo a `Es.Llegar(null)`.
5. Si `!Aj.Guia`, arranca la guía del panda.

**Cambiar de skin**
- `AplicarSkin(nombre)` llama a `Es.Salir()`, después `Construir()` (que cierra cualquier discusión), luego `Es.Entrar()` y por último `Es.Llegar(prev)`.
- `AplicarSkin` **no hace nada mientras el panel está `Ocupado`**, por ejemplo durante una intro.

**Intros (`Intro.cs`)**
- Se arrancan con `P.IntroOverlay(total, pintar(g,W,H,paso), alTick(ov,paso), final)`. Es un panel negro encima de todo con un botón SALTAR.
- Cada paso dura 45 ms. `g` ya está escalado, así que se pinta a tamaño base.
- La ventana se puede arrastrar durante la intro. Un clic sin moverla llama a `IClic`.
- Al acabar se ejecuta `IDespues`; si no hay, se dice `final`. `IRecursos` se liberan al acabar.
- `IReproductores` (MediaPlayer) se paran al pulsar SALTAR. SALTAR salta al último paso y llama a `Es.AlSaltarIntro()`, salvo si `IDelPanel` está en true, que es el caso del logo y del samurái.
- La mayoría de las intros van **por reloj** (`Environment.TickCount` o la posición del audio), no por número de paso. Al terminar fuerzan `IPaso = ITotal - 2`.
- `IntroActiva` dice si hay una intro en pantalla.

**Estilo (los ganchos de cada skin)**
- Al montar y quitar la skin: `Entrar()`, `Salir()`.
- Al llegar: `Llegar(prev)` (por defecto: `Intro(msg)` si hay intros, si no saluda), `Intro(msg)`, `AlSaltarIntro()`.
- Dibujo: `PintarEscena(g,W,H)`, `PintarBoton(g,b,hover)`, `TextoHover`, `BordePanel`.
- Botones y apps: `AntesDeAbrir(b)`, `AlAbrirApp(b,linea)`, `AbreWeb(b)`, `NoEncontrada(b)`, `DecirHerramienta(linea)`, `MostrarPaginaPropia()`.
- Ratón y personajes: `ClicActor(id)`, `RatonAbajo(p,boton)`, `Pulsable(p)`.
- Tiempo y reacciones: `Tick(dt)` (cada 40 ms), `Idle(r)`, `AlDecir(texto,cara)`, `AlMover()`, `AlRomperse()`.
- Ayudantes que tiene a mano: `P` (el panel), `K` (la skin), `Decir`, `DecirFijo`, `Sonido(clave)`, `Azar`, `Invalidar`, `Cara(clave,ms)`, `PcUsuario`, `EnBarra(boton)`.

## Lecciones aprendidas (léelas antes de tocar nada)
- **`App.Panel = this`** es la **primera línea** del constructor de `VentanaPanel`. Si no, el `Tema` de las herramientas se queda en rojo.
- **Botones del panel**
  - Para saber si un botón es de la barra de arriba, usa `EnBarra(b)`.
  - Los botones de apps llevan su `BotonDef` en `b.Tag`.
- **Música de skin:** siempre por `Compartido\MusicaFondo`.
  - No suena si el sonido está apagado ni si `Musica.Sonando` (la del usuario).
  - Durante una intro, protege el `musica.Tick()` para que la canción no empiece antes de tiempo: `if (!P.Transicion || musica.Activa) musica.Tick();` (ver `Tetra.cs`, `Clima.cs`).
- **Estado que sobrevive al cambiar de skin:** en c00lgui eran variables `$script:`. Aquí van en campos `static` (ver Guillotina, Zodiac, Mikaela, Dune).
- **Sonidos que salen solos:** el ajuste `SonidosAzar` los apaga. "Salir solo" = mientras `Sonidos.Azar` es true: lo pone `IdleTick` (frases sueltas, `Es.Idle`, glitch) y las charlas que empezaron por idle. Todo sonido pasa por `Sonidos.De`, `Sonidos.Archivo` o `Sonidos.Sistema` (los de Windows), que lo miran con `Sonidos.Mudo`. No llames a `SystemSounds...Play()` directamente.
- **Skins archivadas:** no salen en el menú, ni en charlas, ni en las opiniones al azar de las demás (`OpinionAzar`). Conservan sus frases.
- **Sonido de las skins:** mira `App.Sonido`, no `App.Aj.Sonido` (este último es solo el ajuste; `App.Sonido` también respeta "No molestar").
- **Fondo animado:** necesita `app.manifest` (Windows 8+); sin él, Windows no pinta la ventana detrás de los iconos en 24H2. Nunca mandes 0x052C con (0xD, 0): rompe otros fondos animados. En pruebas, `EXE_FONDO_PRUEBA` la deja enganchada pero fuera de la pantalla. El usuario ya tiene un fondo de vídeo con mpv: la ventana avisa de "otro fondo animado".
- **WebView2 (YouTube sin anuncios):** sus 3 DLL (`Microsoft.Web.WebView2.Core.dll`, `.WinForms.dll`, `WebView2Loader.dll`, del paquete NuGet `Microsoft.Web.WebView2` 1.0.4402.50; licencia en `WebView2-LICENSE.txt`) van **junto a EXE.exe** y en el repo; `compilar.ps1` las referencia y las copia junto a las pruebas. Solo `YouTubeVista.cs` usa sus tipos (los campos son `Control`/`object`), así el programa abre aunque falten. Es de 64 bits (`WebView2Loader` x64). uBlock (GPL) **no** va en el repo: se baja al abrir. Medido el 18/12/2026 (mismo vídeo, memoria del Administrador de tareas): mini sin uBlock ~484 MB, con uBlock ~559 MB, Edge ~505 MB, Brave ~482 MB; minimizado baja a ~360 MB. Para medir WebView2 usa `GetProcessInfos()` o `Get-Process msedgewebview2` (Win32_Process no ve todos sus procesos).
- **Editor nuevo y conexiones:** Edge abre 6 conexiones por dirección como mucho y cada `<video>` se queda con una: con 8 vídeos se atascaba (a veces). Por eso el servidor tiene 13 puertas y `puerta()` (motor.js) reparte; los `<video>` llevan `crossOrigin` y el servidor manda CORS solo para nuestra página. No pongas vídeos en la primera puerta (la de la página).
- **Copia para el usuario:** con el editor nuevo hay que copiar también la carpeta `editor\`, no solo `EXE.exe` (y va en el `.zip` de Releases).
- **Voz / micro:** `Micro.Flujo.Read` **nunca** devuelve menos bytes de los pedidos (salvo al acabar): el reconocedor de Windows lo toma como fin del audio y termina al instante (fallo de Ctrl+Alt+V, v8.1). Y nunca se llama a `RecognizeAsync`/`SetInputTo…`/cambiar gramática con el reconocedor en marcha: `Voz.Pedir` lo apunta en `siguiente` y `Terminado` lo arranca. `PruebaVoz` lo prueba con el micro de verdad (`EXE_VOZ_MICRO=1`) y con audio a ritmo real (`EntradaFlujo(pcm, true)`).
- **Marcos por skin (`Herramientas\Marcos.cs`):** el Aero se generalizó en `Deco` (acento, campo, título, colores de gel y `Pintar`). `Tema.ConMarco` = tiene marco (gel, etiquetas transparentes, tonos desde el campo); `Tema.Aero` = solo el de SeaDrive (lo usa el editor nuevo). Se elige por estilo (`web` = aero, `tele` = miku / Static Miku, `clima` = Weathergirl, `mlg` = mvp / Mikaela) o con la clave `"Marco"` de la skin (`"no"` = sin marco). Ajustes también pinta el marco si lo hay. Un marco nuevo = un `Deco` más en `Decos`. `Deco.Plano` = botones planos de dibujos animados (borde negro, un color por botón según su sitio) en vez de gel. **Static Miku** = la canción «static» de FLAVOR FOLEY (videoclip: plató de programa infantil, VHS, una Miku que a veces da mal rollo): plató rojo con lunares, cabecera azul con raya amarilla, arcoíris, estrellas, rayas de VHS y la tele CH 03 con estática y ojos en la cabecera. **Mikaela** = MLG: MLG, gafas de píxeles, hitmarker y +100 en la cabecera (lo que siempre se ve); en el fondo doritos, latas verdes, illuminati, lens flare, mira y frases («360 NO SCOPE», «GET REKT»...).
- **Ventanas a juego con la skin:** el fondo de las herramientas es `Tema.F` (nunca `Color.Black`: el fondo de la skin si es oscuro, o su color principal muy oscuro si es clara, p. ej. azul marino en SeaDrive), la barra de arriba es `Tema.Cabecera(g, ancho)` (degradado `Barra1`→`Barra2` de la skin; nada si es negra, como c00lgui) y el nombre va con `Tema.PincelNombre/PincelSombra/PincelSub`. Ajustes usa `Tema.Subir(Tema.F, n)`. **Ajustes y sus ventanitas** (`Nueva`: Descargas, Archivadas, Editar botones, Tutorial) no llevan el marco de Windows: `VentanaAjustes.Vestir(f, título)` pone la cabecera de la skin (o su marco), el nombre, X, arrastrar y Esc, y al abrirse baja los controles `CabA` (46). **Color de una skin a mano:** si el acento que sale solo no pega (lo elige `Tema.Acento()` por saturación), pon `"Tema": "#AARRGGBB"` en su skin de `skins.json`, y `"TemaFondo"` para el fondo de sus ventanas (hecho en Sebastian Solace, Pursuer, Kasane Teto y Nanachi). Revísalo con `PruebaTemas` (todas las skins, 9 hojas). `Recolorear` también pasa el fondo viejo al nuevo. Los acentos muy oscuros (azul puro de Painter) se aclaran un poco. **Frutiger Aero** (SeaDrive, estilo `web`, o una skin con `"Aero": "si"`): `Tema.Aero`; `Tema.Marco(g, w, h, cab)` pinta cielo/agua, aurora, burbujas y cabecera de cristal (sin Aero, solo `Cabecera`); `HBoton` se pinta como botón de gel (`Tema.Gel`); acento turquesa y campos azul marino; los tonos `TC(n)` van del azul del campo al turquesa; las etiquetas sobre el fondo se vuelven transparentes (`Tema.Transparentar`, al abrir y al recolorear). Los títulos de las ventanas dicen lo que son ("Descargar vídeos", "Música"...) y debajo el nombre de la skin. `PruebaTemas` saca hojas con el panel y todas las ventanas por skin (`EXE_TEMAS_SKINS=a,b` para solo unas).
- **Errores:** usa `Seguro(() => ...)` en los eventos. Si algo falla, lo apunta en `%TEMP%\exe_errores.txt` y el personaje lo comenta.
- **Diseño a tamaño base:** todo usa los mismos píxeles que c00lgui y se escala una sola vez.
  - Controles: `G.Escalar`. Fuentes de controles: `G.Fnt`.
  - Al pintar con `ScaleTransform(App.K)`: fuentes con `G.FntP`.
- **Cambiar de tamaño (Ajustes > Tamaño):** los controles se escalan al crearlos, pero lo dibujado usa `App.K` al pintar. Por eso, al cambiar `App.K`, toda ventana ya creada se tiene que rehacer: `Herramientas.Reescalar()` (herramientas) y la propia ventana de Ajustes. Si añades otra ventana que se esconde en vez de cerrarse, métela en `Reescalar`.
- **`[int]` de PowerShell redondea**, no trunca. Para copiar cálculos usa `Math.Round` (en `Logo.cs` es `Ri()`).
- **Nombres prohibidos:** la ventana es `VentanaPanel` (no `Panel`, choca con WinForms) y el gancho es `AlAbrirApp` (no `App`). El espacio de nombres es `Exe`; las pruebas van en `Exe.Pruebas`.

## Pruebas
- Cada cosa tiene su `pruebas\Prueba<Cosa>.cs`, con su propio `Main`. Ejemplos útiles:
  - `PruebaPanel`: las 40 skins.
  - `PruebaIntrosA`…`H`: intros por grupos.
  - `PruebaSamurai`: el arranque.
  - `PruebaDiscusion`, `PruebaAjustes`, `PruebaRoto`.
  - `PruebaDescargador`, `PruebaMusica`, `PruebaTaller`, `PruebaEditor`.
  - `PruebaDescargas` (Ajustes > Descargas, sonidos que salen solos, archivadas).
  - `PruebaNovedades` (kbps del MP3, botones por uso, ZIP / 7Z y EXTRAER con el 7-Zip del PC, 7-Zip en Descargas, menú de skins y globo del icono).
  - `PruebaFondo` (No molestar y el fondo animado enganchado de verdad al escritorio, pero fuera de la pantalla).
  - `PruebaEscudo` (arrastrar al panel, vídeo de fondo, escáner con un VirusTotal falso en 127.0.0.1, DNS simulado). Nunca pruebes el DNS de verdad ni con un virus de prueba (EICAR): lo hace el usuario.
  - `PruebaYouTube` (navegador mini: entra en YouTube de verdad, sin sonido y fuera de la pantalla; baja uBlock a una carpeta de prueba; mira las dos capas por separado, enlaces de fuera, H.264, buscar, minimizar y que al cerrar no quede nada). Necesita internet.
  - `PruebaDrivers` (Drivers con un JSON de mentira y 3 skins, y luego este PC de verdad; capturas en `%TEMP%\exe_pruebas\drivers\`, que no van al repo).
  - `PruebaVoz` (comandos de voz: la gramática con `Emular` y voz de verdad: Helena, la voz es-ES de Windows, dice las órdenes a un .wav que se le pasa al reconocedor). **Cierra con `p.Close()` + `Application.ExitThread()`**: con `Application.Exit()` y la ventana de voz y el avisito abiertos se queda colgada (el programa no usa Application.Exit).
  - `PruebaMedir` + `pruebas\medir\medir.ps1`: tiempo de arranque y memoria contra c00lgui.
  - `PruebaEditorNuevo` (editor nuevo entero: ratón y teclado de verdad por el protocolo de Edge, arrastrar archivos, 8 vídeos a la vez, IA de voz si está, exportar y comparar fotograma a fotograma con la vista previa, el sonido por frecuencias y varias skins). Con `EXE_EDI_SOLO=extras` solo mira transiciones, efectos, letras y sonidos (2 min); con `EXE_EDI_SOLO=voces`, las pistas que salen solas, las 65 voces (también la de calidad) y Mejorar la voz con una voz con ruido (1 min); con `EXE_EDI_SOLO=bajar`, la pestaña BAJAR de verdad en YouTube (necesita internet, 2 min; no va en la pasada entera); con `EXE_EDI_SOLO=fotos`, las fotos del README (`capturas\editor\`, un proyecto de ejemplo hecho con ffmpeg y la voz de Windows, carpeta de exportar de mentira: pásalas a JPG con ffmpeg y míralas).
  - `PruebaFotos`: las fotos de `capturas\` para el README (cada skin, mosaico, menú, ventanas con 4 skins, momentos de intros). Usa carpetas de mentira (`C:\c00lgui_fotos`, se borra al acabar) y `EXE_USUARIO=jugador` para que no salga el nombre de usuario de Windows (lo dicen Todd Howard, Tetra…). El Browser no sale bien fuera de la pantalla (solo la web): no se usa. Mira siempre las fotos antes de subirlas: nada personal.
- **El patrón**
  1. Hacer copia de `skin.txt`/`ajustes.txt` (y `botones.txt`/`archivadas.txt` si se tocan).
  2. `Programa.Iniciar()`.
  3. Poner `App.Aj.Sonido = false; App.Aj.Guia = true;` (si no, la guía del panda se abre y bloquea).
  4. Crear `new VentanaPanel { StartPosition = Manual, Location = (-5000, 100) }`.
  5. Usar un `Timer` que pulse CONTINUAR del aviso y espere a `!p.Ocupado && !p.IntroActiva` antes de cada paso.
  6. Al final: `Application.Run(p)` y restaurar los archivos en el `finally`.
- **Capturas:** `p.IOv.DrawToBitmap(...)` (o del panel) a la mitad de tamaño, en `%TEMP%\exe_pruebas\<cosa>\`. Las de referencia de c00lgui están en `%TEMP%\c00lgui_diagnostico\`.
- **Resultado:** "0 errores internos" significa que `%TEMP%\exe_errores.txt` no existe al acabar. Bórralo al empezar.
- **Subagentes:** pueden trabajar en paralelo **si cada uno tiene sus propios archivos**. Cada uno usa su propia prueba y su propio `-Salida`.
  - Pásales `herramientas_port\INSTRUCCIONES_ESTILOS.md` o `INSTRUCCIONES_INTROS.md` y `CHULETA.md` (la equivalencia de nombres PS → EXE).
  - El código de c00lgui ya está recortado por skin en `herramientas_port\estilos_ps\` e `intros_ps\`.

## Datos
- `datos\skins.json`: las 40 skins y 7 grupos. Los colores van como `"#AARRGGBB"`. Se generó con `herramientas_port\exportar_skins.ps1` a partir de c00lgui.ps1.
- `skins\<skin>\`: imágenes, GIF, sonidos y fotogramas de intros. `skins\logo\` es el arranque, y `skins\logo\samurai\` tiene 150 fotogramas JPG a 15 fps + `samurai.mp3`.
- `dialogos\` (charlas y opiniones), `lore\`, `archivadas.txt`.
- **Copia para el usuario:** `C:\Users\josea\Downloads\ASSISTENTE-O-NS\` (EXE.exe + datos + skins..., sin código). Si cambias el programa y el usuario lo va a probar desde ahí, actualiza esa copia.

## Cómo hacer cosas típicas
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
  1. Añádela a `skins.json` con sus recursos en `skins\<nombre>\`.
  2. Si hace algo propio, crea `src\Estilos\<Nombre>.cs` con `[EstiloDe("estilo")]`. Se registra solo.
- **Cambiar el arranque:** está en `Panel\Logo.cs` (y `Aviso.cs` → `Arranque`).

## Estado
- **Hecho** (todo con su prueba, 0 errores internos):
  - Las 40 skins con sus estilos e intros.
  - Arranque: aviso → logo → samurái → intro de la skin.
  - Discusiones, guía del panda, Ajustes, archivadas, editor de botones, tutorial y "Algo se ha roto".
  - Las 4 herramientas.
- **Cambiado a propósito respecto a c00lgui:**
  - La animación de la inactividad (la torre de Arasaka, las cámaras, la oficina) **se ha quitado**. En su lugar va el vídeo del samurái con el logo c00lgui "AHORA EN C#".
  - "Algo se ha roto" solo se dice una vez cada 15 s.
- **Sin probar:**
  - El sonido en general (lo comprueba el usuario).
  - Instalar el motor desde GitHub, la IA y 7-Zip (este PC ya tiene 7-Zip: el Taller usa ese).
  - Arrastrar el panel con un invitado.
  - El botón "Probar" del editor de botones.
- **Segundo plano** (FUTURO #1 y #4, hecho):
  - La X esconde el panel junto al reloj; el ajuste `AlCerrar` elige entre esconder y salir.
  - Escondido, se para todo lo de la skin (`Es.Salir`, timers) y las herramientas siguen.
  - "Abrir al encender" crea `ASSISTENTE-O-NS.lnk` en la carpeta Inicio con `--segundo-plano`.
  - En las pruebas: `Bandeja.Crear(false)` (icono invisible, sin globos) y `EXE_INICIO` (carpeta de Inicio falsa). Nunca toques la carpeta Inicio de verdad.
  - **`EXE_UNICO`** da otro nombre al candado de "solo uno abierto". Ponlo en toda prueba que llame a `Bandeja.SoyElPrimero()`: si no, choca con el programa que el usuario tenga abierto (y le saca el panel en la pantalla).
  - El menú del icono tiene "Cambiar de skin" (un submenú por grupo, sin las archivadas; `SkinDesdeBandeja`). Con el panel escondido, lo que acaba (descargas, taller) sale en un globo (`Bandeja.Globo`, desde `Gratis.Avisar`).
- **Ajustes > Descargas** (fase 0 "Extensiones", hecho a medias): ver, bajar y borrar el motor y las dos IA. Falta: Actualizar, la versión de cada una, el espacio total y "Actualizar todo".
- **No molestar** (icono del reloj: 30 min / 1 h / 2 h / hasta que lo quite) y **fondo animado** (botón Fondos), 17/12/2026. Sin comprobar con los ojos en el escritorio de verdad (lo mira el usuario).
- **Vídeos de fondo, arrastrar al panel, escáner de virus y DNS sin anuncios** (18/12/2026). Sin probar de verdad: cambiar el DNS (necesita administrador: lo prueba el usuario) y VirusTotal real (falta su clave).
- **YouTube sin anuncios** (navegador mini, 18/12/2026): `PruebaYouTube` 0 fallos (con uBlock y solo con la capa de c00lgui, el vídeo suena sin anuncio). Sin probar: iniciar sesión con Google, la pantalla completa y el sonido (lo mira el usuario).
- **Comandos de voz** (18/12/2026): `PruebaVoz` 0 fallos (entiende la voz de Windows: "cambia a Kalo", "abre los fondos", "busca en YouTube …"). Sin probar: el micrófono de verdad (lo prueba el usuario). Los nombres en inglés dictados pueden salir "a la española" ("Minecraft" → "main kraft").
- **Editor de vídeo nuevo** (20/12/2026): `PruebaEditorNuevo` 0 fallos. Ideas aprendidas leyendo OpenCut Classic (MIT; no se ha copiado código). Falta: subtítulos automáticos con IA (hay que elegir motor; si es un .exe, pedir permiso). Sin probar: oírlo, arrastrar la ventana por la cabecera y los diálogos de elegir archivo (lo mira el usuario).
- **Kennyoung archivado** (lo pidió el usuario) y casilla "Sonidos que salen solos".
- **Medido el 14/12/2026** (`pruebas\medir\medir.ps1`: las dos versiones fuera de la pantalla, sin sonido ni intros, skin c00lgui; memoria = la que se ve en el Administrador de tareas):
  | | c00lgui (PowerShell) | EXE (C#) |
  |---|---|---|
  | Sale la ventana | ~1,9 s (5,9 s la primera vez) | ~0,2 s |
  | Memoria en reposo | ~200 MB | ~58 MB |
  | Tras pasar por las 40 skins | ~338 MB | ~101 MB |
  | Con las 4 herramientas abiertas | ~418 MB | ~158 MB |

## Futuro (lo que queda por hacer)
El plan entero está en **`FUTURO.md`** (para Claude) y en `C:\Users\josea\Downloads\c00lgui - el futuro.docx` (para el usuario, en sencillo). Si cambias el plan en uno, cámbialo en el otro; lo que el usuario marque en el Word manda. Lo hecho está marcado con ✅. **No programes nada de esto sin que el usuario lo pida**, y de uno en uno.
- **Fase 0 (cimientos que faltan):**
  - Separar `skins.json` en una carpeta por skin (base del SDK para modders, #16).
  - Una lista central de acciones (base de #3, del menú del icono, de la voz #11 y de la IA con MCP #14).
  - Terminar Descargas: Actualizar, versiones, espacio total.
- **Fase 1: hecha** (#1, #2 kbps del MP3, #3 botones por uso, #4, #5, #6 ZIP / 7Z y EXTRAER). Solo le falta al #4 que el icono sea el de la skin.
- **Fase 2 (medias):** #7 escáner de virus, #8 DNS sin anuncios, #9 personaje sentado en la barra de tareas, #10 hablar con los personajes con IA, #11 comandos de voz.
- **Fase 3 (difíciles):** #14 la IA hace cosas en el panel (MCP), #12 IA local, #13 NPU, #15 asset ripper, #16 SDK para modders.
- **Ideas pequeñas sin decidir** (al final de `FUTURO.md`): skin al azar, tecla rápida, arrastrar archivos al panel, copia de seguridad. Hechas: "no molestar", README.
- **Hechos de la fase 2:** #7 escáner de virus (sin: subir archivos a VirusTotal, vigilar Descargas, clic derecho del Explorador) y #8 DNS (método A; sin DNS cifrado ni el filtro propio del método C).
- **Limpieza:** los `catch {}` vacíos (errores que se callan).
