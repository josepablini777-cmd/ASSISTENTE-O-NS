# CLAUDE.md – guía del código de c00lgui

Instrucciones para Claude (o cualquiera) que vaya a modificar este proyecto. Léelo entero antes de tocar nada.

## Qué es

c00lgui es un panel lanzador para Windows (abre YouTube, Office, programas…) con **skins**: cada skin es un personaje (de YouTube, Roblox, videojuegos…) con su propio aspecto, intro animada, frases, sonidos y minijuego. Los personajes opinan unos de otros y discuten entre ellos.

- Todo el programa está en **un solo archivo: `c00lgui.ps1`** (PowerShell 5.1 + WinForms + System.Drawing, unas 8000 líneas).
- `c00lgui.vbs` lo abre sin ventana de consola (es lo que se ejecuta con doble clic).
- `skins\<carpeta>\` tiene las imágenes (png/jpg/gif) y sonidos (wav/mp3) de cada skin.
- `README.md`: instrucciones para el usuario y **notas del parche** (añade una sección nueva arriba con cada versión).

## Sobre el usuario

- Habla **español**, no es programador y es gamer. Contesta en español sencillo, sin jerga.
- Trabaja también **desde otro PC**: haz siempre `git pull` antes de empezar.
- **No subas a GitHub hasta que lo pida.** Cuando lo pida: commit con mensaje en español (`vX.Y: resumen` + lista) y actualiza las notas del parche del README.
- Suele dejar imágenes y audios en `%USERPROFILE%\Downloads`. Cópialos (convertidos/reducidos) a la carpeta de la skin; no uses los originales tal cual si son enormes.
- Al terminar un cambio, ábrele el panel para que lo vea:
  `Start-Process wscript.exe -ArgumentList '"<ruta>\c00lgui.vbs"'` (antes cierra el que esté abierto).

## Reglas que no se pueden romper

1. **Codificación:** `c00lgui.ps1` debe guardarse en **UTF-8 con BOM** y finales de línea **CRLF**. Sin BOM, PowerShell 5.1 rompe las tildes y la ñ. Si lo editas con un script (Python), lee con `utf-8-sig` y escribe `b'\xef\xbb\xbf' + texto.replace('\n', '\r\n')`.
2. **Comprueba la sintaxis** después de cada cambio:
   `[System.Management.Automation.Language.Parser]::ParseFile('c00lgui.ps1',[ref]$null,[ref]$e); $e.Count` → tiene que dar 0.
3. **PowerShell no distingue mayúsculas en las variables:** `$T` y `$t` son la misma. Ya causó un fallo (una intro dejó de dibujarse). Usa nombres distintos de verdad.
4. **La coma pesa más que `-bor`:** escribe `Fnt('Arial', 12, ([FontStyle]::Bold -bor [FontStyle]::Italic))`, con paréntesis.
5. **Listas de listas:** en `@( @('a','b') @('c','d') )` PowerShell junta todo en una lista plana. Pon una coma delante de cada sublista: `@( , @('a','b') , @('c','d') )` (así están `$Discusiones` y `$TextoTutorial`).
6. **Variables de los eventos:** lo que usen los temporizadores y los clics tiene que ser `$script:algo`.
7. **Audio:** el panel reproduce **WAV** (SoundPlayer) y **MP3** (MediaPlayer). **OGG no funciona**: conviértelo a WAV (mono para que pese menos).
8. **Imágenes:** antes de liberar una imagen que esté en un PictureBox, pon `.Image = $null` (si no, sale la ventana de error al cambiar de skin).
9. No subas los archivos personales: `skin.txt`, `ajustes.txt` y `botones.txt` (ya están en `.gitignore`).
10. **`[Math]::Min`/`Max` con un número entero redondea:** `[Math]::Min(110, 30.3)` da **30**. Si el otro valor tiene decimales, escribe el número con decimales: `[Math]::Min(110.0, $x + 0.3)`. Este fallo dejó a Pursuer sin recuperar estamina y a varias barras sin bajar nunca.
11. **Bocadillo:** `Decir` escribe según el tiempo (no se ralentiza aunque haya muchos efectos). Para frases que no se deben cortar (explosiones, modos especiales, finales de minijuego) usa `Decir-Fijo`: bloquea las demás frases hasta que se haya podido leer.
12. **Ventanitas con fundido:** no dejes la `Opacity` de un formulario en 1.0 después de animarla; déjala en 0.99 (al pasar a 1.0 Windows deja de pintarla hasta que le haces clic).

13. **Modo seguro (epilepsia):** `$script:aj.Epilepsia` quita intros, temblores (`Sacudir`), glitch, estática y destellos. Si añades un efecto que parpadee, haga flash o cambie de color de golpe, pon su variable a 0 en `Sin-Destellos` (se llama en cada fotograma). Los temblores nuevos deben usar `Sacudir` y las intros deben arrancar desde `Efecto-Entrada`, que ya respetan el modo seguro.
14. **Arranque:** al abrir sale siempre el aviso de epilepsia (`Mostrar-Aviso`); al cerrarlo, `Arranque` pone el logo, la intro y la guía del panda. Sin `skin.txt` (la primera vez) la skin es **SeaDrive**, la más tranquila.

## Escalado (DPI)

Todo se diseña a **tamaño base** y se escala una vez:
- `$script:K` = escala de la pantalla × tamaño elegido en Ajustes.
- `Fnt(...)` crea fuentes ya escaladas (para controles). `FntP(...)` crea fuentes a tamaño base (para dibujar dentro de un `Paint` que ya hace `ScaleTransform($K)`).
- `Escalar $control` escala un control y sus hijos. El panel mide 760×320 de base en las skins nuevas.
- Dentro de los `Paint` del formulario, las coordenadas son de tamaño base (0..760, 0..320).

## Estructura de `c00lgui.ps1` (busca estos títulos `# =====`)

| Sección | Qué hay |
|---|---|
| AJUSTES | `$script:aj` (sonido, volumen, intros, tamaño…), `Cargar-Ajustes` / `Guardar-Ajustes` → `ajustes.txt` |
| BOTONES | `$BotonesDeSerie`, `Cargar-Botones` / `Guardar-Botones` → `botones.txt` (`Nombre \| abre \| web`) |
| SKINS | guía para añadir skins + el gran diccionario `$Skins` (una entrada por skin) |
| GRUPOS DEL MENÚ SKINS | `$GruposSkins`: grupos del menú y "de dónde viene" cada skin |
| DIÁLOGOS | `Decir` (bocadillo con máquina de escribir, `$twTimer`), `Opinion`, `Saludo`, bocas que se mueven al hablar (campo `Habla`) |
| Secciones por personaje | la mecánica de cada skin (Guillotina, Mikaela, Zodiac… Kevin, Kennyoung) |
| PERSONAJES DIBUJADOS | sistema de **actores**: `Nuevo-Actor`, `Actor-Pose`, `Pintar-Actores`, `$actTimer` (anima los GIF) |
| ANIMACIÓN DE FONDO | `$ambTimer` (cada 50 ms): llama al "tick" de cada skin (`Kevin-Tick`, `Ky-Tick`…) |
| DISCUSIONES | `$Discusiones` (se carga de `dialogos\_charlas.json` con `Cargar-Dialogos`), ventanita del invitado (`Abrir-Invitado`, `Pintar-Invitado`), `Efectos-Linea` (sonidos/temblores según palabras), `$idleTimer` (frases sueltas) |
| GLITCH / TRANSICIONES / INTROS | `Intro-Overlay` y una función `Transicion-*` por skin |
| LÓGICA | `Nuevo-Boton`, `Pintar-Boton`, `Lanzar` (abrir una app), `Mostrar-Pagina` (botones o menú Skins), `Efecto-Entrada` |
| AJUSTES / EDITOR DE BOTONES / TUTORIAL | ventanas de configuración |
| VENTANA | `$form`, su `Paint` (dibujo de cada estilo), ratón (`$mDown`, `Clic-Actor`), `Construir-UI` (monta la skin) |

## Cómo funciona una skin

Cada skin es una entrada de `$Skins` con, entre otros:
- `Estilo`: palabra corta y **única** (`'punk'`, `'pizza'`, `'mew'`…). Es la llave que usan todos los `switch` del código.
- Colores (`Fondo`, `Borde`, `Btn*`…), `Ancho`/`Alto`, `Fuente`, `Burbuja` (rectángulo del bocadillo).
- `Actores`: los personajes dibujados en el panel, con su `Gif` principal, `Rect` y `Extra` (más poses: `Actor-Pose 'Id' 'pose' ms`).
- `Sonidos`: `clave = @('ruta.wav', ...)`; se reproducen con `Sonido 'clave'` (o `Sonido-De 'Skin' 'clave'`).
- Campos propios de su mecánica que no son frases (por ejemplo `Canciones`, `Videos`, `Ingredientes`…).
- **Las frases NO están en el código**: van en `dialogos\<nombre de la skin>.json` (ver abajo).

Para añadir una skin hay una lista paso a paso al principio de la sección SKINS. En resumen, el `Estilo` nuevo tiene que añadirse en: `Fondo-Escena`, `Pintar-Burbuja`, `Pintar-Boton`, la lista de estilos del `Paint` de `$form` y su `switch`, `Lanzar` (abrir app, web y error), `Clic-Actor`, `Efecto-Entrada`, `$idleTimer`, `$ambTimer`, `Abrir-Invitado` y `Pintar-Invitado`, y el manejador de errores (`add_ThreadException`). Después: su línea en `$GruposSkins`, su archivo `dialogos\<nombre>.json`, su `Opina`/`AlVenirDe` en el JSON de **todas** las demás skins y charlas nuevas en `dialogos\_charlas.json`.

## Diálogos (carpeta `dialogos`)

- Cada skin tiene `dialogos\<nombre exacto de la skin>.json` con sus frases: `Hola`, `Yo`, `Frases`, `Idle`, `Clic`, `PorApp` (por nombre de botón), `AlVenirDe` y `Opina` (una entrada por **cada** otra skin) y las frases de su mecánica (`Stall`, `Gato`, `Roaring`, `Mimos1`, `Toque1`…).
- Las charlas entre skins están en `dialogos\_charlas.json` → `"charlas"`: cada charla es una lista de `["quién", "qué dice"]`. Una charla sale con las dos skins: cuando una es la activa, la otra viene de invitada.
- `Cargar-Dialogos` (justo después de `$Discusiones`) los lee al arrancar y los mete en `$Skins[nombre]` y `$Discusiones`; `Json-A-Datos` hace que las listas sigan siendo listas aunque tengan una sola frase.
- Los archivos son UTF-8. En los textos de una lista puede haber un solo texto o varios; en `Opina` cada valor es una lista.
- **Skins archivadas**: `archivadas.txt` (un nombre por línea). No salen en el menú Skins (`Paginas-Skins`) ni en charlas, ni como skin activa ni como invitadas (`Iniciar-Discusion`); conservan sus frases y opiniones. Se ponen, devuelven o archivan desde Ajustes > "Skins archivadas" (`Mostrar-Archivadas`). Funciones: `Cargar-Archivadas`, `Guardar-Archivadas`, `Es-Archivada`. Sus charlas se quedan en `_charlas.json` por si vuelven. El editor de diálogos las pone en el grupo "Archivadas".
- **Editor de diálogos**: `editor_dialogos.ps1` (se abre con `editor_dialogos.vbs`). Programa aparte: lee la lista de skins y grupos del código con el parser de PowerShell (sin ejecutarlo), el estado de `lore\estado.md` y la ficha de `lore\personajes\`. Pestañas: Ficha, Frases, Apps, Otras skins (AlVenirDe + Opina), Charlas, Mecánica (campos propios). Guarda en el mismo formato que los JSON (guardar sin cambios deja los archivos idénticos). El panel lee los cambios al volver a abrirse. Para probarlo: `-Prueba <script>` carga un script antes de abrir la ventana.
- **Antes de escribir frases de una skin, leer su ficha en `lore\personajes\`** (y en una charla, las fichas de los dos). Estado de cada skin en `lore\estado.md`.

## Intros

- `Intro-Overlay $total $pintar $alTick $final` pone un panel encima del formulario y llama a `$pintar` (dibujo) y `$alTick` (lógica) cada 45 ms.
- Las intros con audio largo van **sincronizadas con el reloj** (`[Environment]::TickCount` desde el inicio), no con el número de fotograma, porque los fotogramas reales van más lentos que lo previsto. Los momentos importantes están en una tabla al principio de cada intro (`$GuiTiempos`, `$KyIntro`) para ajustarlos fácilmente.
- Para acabar antes: poner `$script:iPaso` cerca de `$script:iTotal`. La de Guillotina se salta con un clic.
- Funciones útiles: `Dibujar-Cubriendo` (imagen a pantalla completa con zoom), `Gif-Frame` (fotograma de un GIF según el tiempo), `Texto-Contorno`, `Texto-Color`, `Ruta-Redonda`, `Degradado`, `Imagen-Cubrir`.

## Cómo probar sin molestar al usuario

No abras ventanas en medio de su pantalla (sus clics acaban dentro). Haz una copia de prueba:
1. Guarda una copia de `skin.txt`, `ajustes.txt` y `botones.txt`; pon en `skin.txt` la skin a probar.
2. Crea `_prueba.ps1` = `c00lgui.ps1` sin su última línea (`[void]$form.ShowDialog()`) + un trozo de prueba que:
   - redefina `function Mostrar-Aviso { Arranque }` (si no, el **aviso de epilepsia** del arranque espera un clic),
   - ponga `$script:aj.Guia = $true` (si no, en un PC donde nunca se ha abierto el panel sale la **guía del panda**, que espera un clic: la prueba parece colgada y no lo está),
   - quite el sonido (`$script:aj.Sonido = $false`) y mueva la ventana fuera de la pantalla (`$form.Location = (-5000, 100)`),
   - con un `Timer` vaya llamando a funciones (`Aplicar-Skin`, `Clic-Actor`, `Lanzar`, `Iniciar-Discusion`…),
   - saque capturas con `$form.DrawToBitmap(...)` (y `$script:iOv.DrawToBitmap` durante una intro),
   - al cerrar, escriba `$Error` en un archivo de texto.
3. Ejecútalo con `powershell -NoProfile -ExecutionPolicy Bypass -File _prueba.ps1`, revisa errores y capturas, y **borra `_prueba.ps1` y restaura los tres archivos** al terminar.
4. Haz siempre un repaso final pasando por **todas** las skins (aplicar, clic en el personaje, discusión) para ver que no se ha roto ninguna.

## Herramientas para imágenes

PowerShell no basta para recortar fondos o editar imágenes. Lo que ha funcionado:
- Un entorno de Python aparte (venv) con **Pillow** (recortar, redimensionar, montar fotogramas), **rembg** (quitar fondos) y **soundfile** (convertir OGG→WAV).
- Los GIF de Tenor se bajan de `media.tenor.com/<id>AAAAC/...gif` (la versión grande).
- Las imágenes de Fandom bloquean la descarga normal: hace falta una cabecera de navegador (User-Agent, `Referer` de la wiki y `Accept: image/webp`).
- Reduce los GIF (menos fotogramas, ~300 px, ~100 colores) para que el repositorio no pese demasiado.
- Las wikis de **Miraheze** (p. ej. `enfosi.miraheze.org`) no abren con curl ni PowerShell en Windows 10 (error de TLS). Usa Edge sin ventana: `msedge --headless=new --dump-dom "https://<wiki>/w/api.php?action=query&list=allimages&ailimit=500&format=json"`. Las imágenes (`static.wikitide.net`) sí se bajan con curl.
- Las portadas de Bandcamp se bajan en grande cambiando `_2.jpg` por `_10.jpg` (`f4.bcbits.com/img/a<id>_10.jpg`).
- Cuidado: en una lista `[ordered]@{ 1 = ...; 2 = ... }` el índice `[1]` es la **posición**, no la clave. Para listas numeradas usa un array normal.

## Actualización de Halloween

- Los avances de Halloween van en la rama local `halloween` y se suben al repo privado https://github.com/josepablini777-cmd/ASSISTENTE-NS-HALLOWEEN (remoto `halloween`, rama `main`): `git push halloween halloween:main`.
- **v6.7 (2 de noviembre de 2026): la actualización de Halloween ya es pública.** Se subió todo (Halloween + Silix y Pendeja) al repo público (remoto `origin`, rama `main`) con `git push origin halloween:main`. A partir de aquí, cada versión pública sube igual desde la rama `halloween`.
- Evil Scary usa Estilo `evil`: estado en `$script:es`, funciones `Es-Reset, Es-Rebote, Es-Susto, Es-App, Es-Clic, Es-Tick`, tiempos en `$EsTiempos`, intro `Transicion-Evil` con tiempos en `$EsIntro`.
- Soft Fuzzy Man usa Estilo `niebla`: estado en `$script:sf`, funciones `Sf-Reset, Sf-Existir, Sf-Niebla, Sf-Espesor, Sf-App, Sf-Clic, Sf-Gato, Sf-Tick, Pintar-Niebla`, tiempos en `$SfTiempos`. Actores 'F' (él) y 'G' (Orange Cat).
- Intro de vídeo (`Transicion-Fuzzy`, tiempos en `$SfIntro`): los fotogramas son JPG sueltos en `skins\softfuzzy\intro` (campos `IntroCarpeta`, `IntroFotos`, `IntroFps` de la ficha) y se carga solo el que toca según el reloj; el audio es `intro.mp3`. Para hacer otra intro igual: sacar fotogramas y audio del vídeo con ffmpeg y copiar ese patrón.
- Dybbuk (Mewgenics) usa Estilo `boneyard`: estado en `$script:dy` (`HP, Max, Estado` = vivo/posee/muerto, `Fin, Hasta, Mana, Apps, WispsHasta`), funciones `Dy-Reset, Dy-Base, Dy-Clic, Dy-Posee, Dy-Muere, Dy-Wisps, Dy-App, Dy-Tick, Dy-Img`, tiempos en `$DyTiempos`. Actor 'D'. Sus GIF (`skins\dybbuk\*.gif`) están normalizados: todos miden 356×224 (lo mismo que su `Rect`) y tienen los pies en el mismo sitio, así no cambia de tamaño al cambiar de pose.
- Intro `Transicion-Dybbuk` (tiempos en `$DyIntro`, `Dy-Asoma` para cuando se asoma detrás de las lápidas); música `skins\dybbuk\intro.mp3` = 18 s de "Them Kitty Bones" (desde el segundo 5).


## Tetra (YonKaGor) · Pandacord (rehecha otra vez)

- Sigue con Estilo `pop` y sus mecánicas (`Tetra-Mensaje`, `Tetra-Clic`, No molestar cada 4 clics, el baile `$script:popBaila`, la instrumental con `Tetra-Musica-On/Off`), pero ahora el panel es **el escritorio de un ordenador "nightcore"**: JOSEPABLINI OS, de JOSEPABLINI CORPORATION. Fondo de escritorio `skins\tetra\escritorio.jpg` (el dibujo que pasó el usuario, sin la marca de agua).
- Tetra está **en llamada contigo en Pandacord** (app inventada; logo `pandacord.png` = cabeza de panda rojo de Mathew en blanco sobre círculo rosa, dibujada con Python). Ventana en `$PcVentana` (406,56,348,260): su recuadro con su "cámara" (`camara.jpg`, recorte del fanart de Lovavavavania) en 414,104,218,96 (actor invisible 'E' = `clic.png` para los clics), el tuyo al lado, botones de llamada, y el chat abajo: el bocadillo es su mensaje (`Pintar-Burbuja` dibuja su foto `avatar.png`, su nombre, la hora y "escribiendo...").
- **Tú** sales con tu usuario de Windows: `Pc-Usuario` (`$env:USERNAME`) y `Pc-Foto-Usuario` (la foto de la cuenta: primero `%APPDATA%\Microsoft\Windows\AccountPictures\*.accountpicture-ms`, que lleva un JPG dentro; luego `C:\Users\Public\AccountPictures\<SID>`; si no, la genérica de Windows). En cualquier frase de cualquier skin, `{usuario}` se cambia por el nombre (en `Decir`).
- Funciones `Pc-Img, Pc-Usuario, Pc-Foto-Usuario, Pc-Circulo, Pc-Ventana` (lo fijo, va en el fondo guardado), `Pc-Pintar` (lo que se mueve: su cámara que bota al bailar, anillo verde al hablar, estado No molestar, tiempo de llamada, notificación de "neems", contador de mensajes en la barra), `Tetra-Tick` (música y repintado de la ventana).
- Intro `Transicion-Pop` (`$PcIntro`, ~14,4 s, por el reloj): BIOS de JOSEPABLINI CORPORATION (`$PcBios`) → logo "JOSEPABLINI OS nightcore edition" con bandera de 4 colores que ondea (`Pc-Bandera`, parodia de los Windows antiguos) y barra de carga → "bienvenido" con tu foto y nombre → escritorio con iconos (`Pc-Icono`) y cursor (`Pc-Cursor`) que abre Pandacord con doble clic → pantalla de carga → llamada entrante de Tetra → el cursor acepta y empieza la canción (`Tetra-Intro-Terminar`). Sonidos sintetizados: `bios, inicio, clic, tono, unirse`.
- OJO: la bandera de "intro en marcha" se llama `$script:pcArranca`; `$script:pcIntro` sería la misma variable que la tabla `$PcIntro` (PowerShell no distingue mayúsculas) y dejaba la intro en negro.
- Ya no se usan (se pueden borrar): `intro.gif`, `intro.mp3`, `fondo.jpg`, `failure.png` y `lamina.png` (de `lamina.png` sale `camara.jpg`).

## Velvet (Gunsaw) · rehecha

- Estilo propio `arana` (antes compartía `gunsaw` con Dune; Dune sigue igual con `gunsaw` y `Transicion-Gunsaw`). Ficha en `lore\personajes\Velvet.md` (descripción oficial de la especie en Gunsaw, de Orsoniks).
- Estado en `$script:vv` (`Seda, Hambre, Confianza, Capullos, Visitas, TrampaT, Mueve, MueveT, Fx`), funciones `Vv-Reset, Vv-Musica-On/Off, Vv-Escupir, Vv-App, Vv-Capullo, Vv-Clic, Vv-Trampa, Vv-Capullo-En-Raton, Vv-Tocar-Capullo, Vv-Tick, Vv-Red (telaraña en abanico), Vv-Dibujar-Capullo, Vv-Pintar`; números en `$VvTiempos`, sitio de los capullos en `$VvCapullos`, ojos en el campo `Ojos` de la skin.
- Escupir sigue usando `Velvet-Escupir` / `$script:telarana` (el botón atrapado y el clic que lo rompe están en `Lanzar` y `Pintar-Boton`). En la trampa, `Pintar-Boton` cubre todos los botones de la cuadrícula.
- Música: `skins\velvet\creeps.mp3` = "Night of the Creeps" de Karl Casey (suena en Gunsaw; White Bat Audio, libre de derechos).
- Solo hay un arte suyo (`velvet.png`, el de la selección de personaje, sin fondo): el balanceo, la embestida y el brillo de los ojos se hacen por código en `Vv-Tick` y `Vv-Pintar`.

## Angela (Lobotomy Corporation) · rehecha

- Sigue con Estilo `lobo`, pero ahora es una skin "nueva" (escena de 760 px con actores): ya no usa `Pb`, `Caras` ni `$script:energia`. Ficha en `lore\personajes\Angela.md`.
- Estado en `$script:ag` (`PE, Qli, Nivel, Brecha, Trompeta, Completa, FinT, Toques, Cara, CaraHasta, Ultimo, Golpe, Rojo, FiltroT, Reprimidas`), funciones `Ag-Reset, Ag-Musica-On/Off, Ag-Cara, Ag-Cara-Decir, Ag-App, Ag-Fusion, Ag-Brecha, Ag-Golpe, Ag-Reprimir, Ag-Cuota, Ag-Cuota-Completa, Ag-Nuevo-Dia, Ag-Clic, Ag-Filtro, Ag-Monitor-En-Raton, Ag-Tick, Ag-Pintar`; números en `$AgTiempos`; monitor en `$AgMonitor`.
- El día se guarda en `ajustes.txt` (`AngelaDia`); la cuota es `20 + 4 × (día − 1)`, máximo 60.
- Caras: actor 'A' con 11 sprites del juego (`a_*.png`). `Ag-Tick` mueve la boca mientras se escribe el bocadillo (`$AgBocas`: cada cara con su versión con la boca abierta). `Decir` llama a `Ag-Cara-Decir`: 'serio' = molesta, 'ojos' = ojos abiertos, 'enfado', 'sonrie', 'risa', 'sorpresa'.
- Música (`$AgCanciones`): Neutral01-04 según el nivel de Qliphoth y First/Second/Third Warning según la emergencia de la brecha (oficiales de Project Moon, mono 64 kbps).
- El clic en el monitor (brecha) va en `$mDown` antes que el de los actores.
- OJO: un campo de la skin no puede llamarse igual que una lista de su JSON (`Cargar-Dialogos` lo pisa). Por eso la imagen del filtro cognitivo es `FiltroImg` y las frases son `Filtro`.

## Weathergirl (FLAVOR FOLEY ft. Eleanor Forte)

- Estilo `clima`, grupo **YouTube** (junto a Static Miku, también de Flavor Foley). Ficha en `lore\personajes\Weathergirl.md`. Actor 'W' = arte oficial de la tienda de Flavor Foley recortado con rembg (`skins\weathergirl\eleanor.png`, 448×448, cuadrado como su `Rect`).
- Estado en `$script:wg` (`Cielo, Real, Temp, Desc, Lugar, Min, Max, MDesc, MCielo, Pedido, Palabras, Clics, Tormenta, Consuelo, Vivos, Paraguas, Rayo, Ticker, Gotas, Lagrimas, Letras, Pintado`), funciones `Wg-Reset, Wg-Cielo, Wg-Llora, Wg-Noche, Wg-Pedir, Wg-Revisar, Wg-Inventar, Wg-Parte, Wg-Manana, Wg-App, Wg-Tormenta, Wg-Rayo, Wg-Clic, Wg-Vivos, Wg-Letra, Wg-Paraguas-*, Wg-Dar-Paraguas, Wg-Tick, Wg-Pintar-Fondo, Wg-Icono, Wg-Dibujar-Paraguas, Wg-Pintar`; números en `$WgTiempos`, sitio de la tarjeta y del paraguas en `$WgTarjeta` / `$WgParaguasBtn`, ojos (lágrimas) en `$WgOjos`.
- **Tiempo de verdad**: `https://wttr.in/?format=j1&lang=es` con `WebClient.DownloadStringTaskAsync` (no bloquea; `Wg-Revisar` mira en cada tick si terminó; 15 s de espera; se repite cada 30 min). Sin conexión, `Wg-Inventar` y ella lo dice. `Wg-Codigo` pasa los códigos de wttr.in a sol/nubes/lluvia/tormenta/nieve/niebla.
- El fondo guardado (`$script:bmpEscena`) depende del cielo: `Wg-Tick` lo tira cuando cambia (`Pintado` = "cielo|noche") y `Fondo-Escena` lo vuelve a pintar con `Wg-Pintar-Fondo`.
- Mecánica: cada app suma una "palabra sin decir"; a 6 llora (tormenta, AVISO ROJO, la tarjeta enseña la portada); 3 clics la consuelan → cielos vivos (arcoíris) 90 s. 3 clics seguidos sin llorar = frase sincera (−2). Con lluvia sale "dale el paraguas" (clic en `$mDown`).
- Intro `Transicion-Clima` = dos trozos del videoclip (0-4,5 s y 153-169,5 s) en `intro.gif` + `intro.mp3`, como la de Tetra (el reloj es el audio). Música: instrumental oficial (Google Drive de flavorfoley.com), va 60 ms por detrás del vídeo (`$WgIntro`).
- OJO con las variables: `$w` y `$W` son la misma; en `Wg-Pintar` las palabras flotantes van en `$pal`.
- Herramienta nueva: `%USERPROFILE%\herramientas\rembg` (venv de Python 3.12 con rembg + Pillow, instalado con uv). Se usa desde Python (`from rembg import remove, new_session`; modelo `isnet-anime`), la línea de comandos de rembg no está instalada.

## Kennyoung (YouTube) · su vida en sus vídeos

- Estilo `punk`, grupo **YouTube**. Ficha en `lore\personajes\Kennyoung.md`. **No es su canal**: es él, viviendo en escenas de sus videoclips. Su ánimo decide en qué escena está y qué canción suena; tú le haces compañía, le animas o le dejas descansar.
- Escenas (`$KyEscenas`, imágenes 712×444 sin letras en `skins\kennyoung\escenas\*.jpg`, canciones en `\musica\*.mp3`): **animado** (atardecer con guitarra, Ready To Say), **tranquilo** (sillón, I Used To), **solo** (manta y portátil, Loner), **cansado** (Lethargy), **agobiado** (Get Away). Cada canción sigue donde se quedó (`$script:kyPosiciones`) y cambia con fundido (`kyMusicaVieja`).
- Ánimo en `$script:ky` (`Escena, Antes, CambioT, Energia, Compania, Agobio, Ult, Amp, Rotas, Fx, Flash, Desde, DesdeT, Fade`); números en `$KyTiempos`. Cada app: −energía, +compañía y +agobio; sin apps ni clics durante 40 s (`Descanso`) recupera energía (y la compañía baja más deprisa); el agobio baja solo poco a poco. `Ky-Escena-Deseada`: agobio ≥ 70 → agobiado; energía < 25 → cansado; compañía < 25 → solo; energía ≥ 60 y compañía ≥ 55 → animado; si no, tranquilo. Mínimo 6 s entre cambios (`CambioMin`).
- Clic izquierdo en la escena (`Ky-Clic`): animado = toca la guitarra (AMPLI; al 100 % explota, `Kaboom`); agobiado = −15 agobio; cansado = +3 energía; solo = +6 compañía y un corazón; tranquilo = habla. Clic derecho = charla con otro personaje.
- Funciones: `Ky-Reset, Ky-Volumen, Ky-Musica-Off, Ky-Poner-Musica, Ky-Escena-Deseada, Ky-Cambiar, Ky-App, Ky-Clic, Ky-Tick, Ky-Img, Ky-Dibujar-Escena, Ky-Ambiente, Ky-Pintar, Ky-En-Escena` (+ `Dibujar-Pegatina` y `Dibujar-Cuadros` para el fondo). `Ky-Pintar` dibuja la escena (zoom lento, fundido de 900 ms), partículas según la escena, la pegatina "Kenny está X / ♪ canción" y las barras de energía, compañía y agobio (+ AMP en animado).
- Frases del JSON por escena: `Entra<Escena>`, `Idle<Escena>`, `Clic<Escena>` (menos animado, que usa `Clic`), `AppAgobiado`, `AppCansado`.
- Intro `Transicion-Punk` (`$KyIntro`, ~10,4 s): **tablero de pegatinas**. A oscuras, clic del flexo (`flexo.wav`) y se enciende una lámpara verde que se balancea sobre la pared de cuadros de su camisa; al ritmo de **Ready To Say** (desde el segundo 0, golpes medidos: compás ≈ 2760 ms) las 5 escenas caen y se pegan como pegatinas con borde verde y etiqueta escrita a mano (`pegar.wav`, chispas, la pared tiembla); a los 7,3 s se pega él (`intro_kenny.png` con borde verde, destello, la luz sube y late con la música), luego KENNYOUNG y MUSIC · ART · VIDEO. El reloj es la posición del audio (`Ky-Intro-Ms`). Todo se prepara en bitmaps antes de empezar (`Ky-Con-Sombra, Ky-Pegatina-Escena, Ky-Pegatina-Recorte, Ky-Pegatina-Nombre, Ky-Etiqueta`; se dibuja con `Ky-Pegar, Ky-Chispas, Ky-Flexo`). La canción sigue sonando después sin corte si su escena es animado (`Ky-Poner-Musica` no reinicia la que ya suena). Ojo: una lista de un solo evento se escribe `@(, @(...))` o PowerShell la aplana.
- Sus frases hablan de sus canciones, **nunca citan sus letras**.
## Painter (Pressure)

- Estilo `pintor`, grupo **Roblox** (junto a Sebastian Solace). Skin llamada `Painter` (Z-779, "the_p.AI.nter"). Ficha en `lore\personajes\Painter.md` (datos de la wiki oficial de Pressure: urbanshade.org/wiki/The_p.AI.nter).
- **Aspecto de programa de dibujo clásico de Windows** (todo dibujado para la skin): panel gris con relieve, barra de arriba azul, botones grises en relieve (azules al pasar el ratón, `Pintar-Boton`), bocadillo amarillo de aviso, escritorio verde azulado. Letra Tahoma. `Pr-Bisel` dibuja el relieve.
- **Painter es su programa**: `skins\painter\programa.png` (680×372 = 340×186 en la escena; lo genera `programa2.ps1` con System.Drawing): barra de título "sin título - the_p.AI.nter", menús, caja de herramientas (2×6), lienzo blanco, su panel (pantallita para la cara + datos), paleta de 2×14 colores y barra de estado. `painter_cara.png` = la misma ventana con cara y dibujos (invitado). Actor 'P', Rect 412,60,340,186; bocadillo 424,250,322,64.
- `$PrCanvas` / `$PrPanel` = lienzo y panel dentro de la ventana; el resto de medidas van fijas en `Pr-Pintar` (pantallita de la cara 253,30,81,51; datos desde y=89; herramientas `Pr-Herramienta`; paleta x=28+i·8, y=160; barra de estado y=177).
- **Su cara viva** (`Pr-Cara-Viva`, `Pr-Pintar-Cara`; diseño propio, no copia la cara del juego: estilo garabato hecho con el ratón sobre la pantallita blanca. `Pr-GE` = círculo rayado a varias vueltas, `Pr-GL` = línea temblona, `Pr-GArco` = arco temblón, `Pr-GBlob` = borrón relleno. El trazo "tiembla": 3 versiones que se alternan cada 170 ms, semilla `$sb`): 21 expresiones en `$PrExpresiones` (ojos, cejas, boca y extra: rubor, gota, lágrimas, zzz, ?, !, notas, vapor, brillos). Mira al lápiz cuando dibuja, a tu ratón si está encima del panel y si no, a su aire; parpadea; mueve la boca mientras se escribe el bocadillo o suena su voz. Su humor cambia solo cada 5-11 s (`$PrHumores`); pone cara de "concentrado" mientras dibuja, reacciona al acabar un dibujo y a los clics, y se duerme (`dormido`) si pasan 75 s sin apps ni clics (`Ult`); dormido tampoco dibuja. `Pr-Cara $nombre $ms [$silencio]` pone una expresión un rato.
- Estado en `$script:pr` (`Calor, Paisaje, Terminados, Cara, CaraT, CaraHasta, ElemT, Mina, MinaIni, MinaDicho, Enfria, Listo, Ciclo, Hex, Saludado`), funciones `Pr-Reset, Pr-Mina-Activa, Pr-Musica-On/Off, Pr-Cara, Pr-App, Pr-Mina, Pr-Listo, Pr-Clic, Pr-Tick, Pr-Garabato, Pr-Curva, Pr-Recta, Pr-Trazos, Pr-Dibujar-Cara (devuelve la punta del lápiz mientras dibuja), Pr-Lapiz, Pr-Flecha, Pr-Dibujar-Paisaje, Pr-Geometria, Pr-Pintar-Fondo, Pr-Pintar`; números en `$PrTiempos`.
- **Él dibuja, no se dibuja a sí mismo**: su cara va en la pantallita del panel (arriba a la derecha de la ventana; `Pr-Pintar-Cara`, trazos claros, parpadea cada 4,2 s; caras en `Pr-Trazos`: feliz, triste, llora, enfado, susto, mareo, neutra, guiño, parpadeo). En el lienzo hace garabatos de colores (`Pr-Garabatos`: sol, flor, gato, estrella, corazón, pez, nube, árbol, casita; `$PrDibujosLista`, `$PrHuecos` = 6 huecos) trazo a trazo con el lápiz (`Pr-Nuevo-Dibujo`, `Pr-Dibujar-Dibujo`, puntos guardados en `Pr-Dibujo-Cache`); con 6 dibujos, lo borra con la goma (`Borra`, `Pr-Goma`). El color que usa se marca en la paleta (`$PrPaleta`) y la barra de estado dice lo que hace. Frases al empezar un dibujo: lista `Garabato` del JSON ({0} = "un gato"...).
- Mecánica: cada app = un elemento del paisaje (cielo, sol, colinas, árbol, río, casita) y +22° de OVERCLOCK. A la 6ª lo termina (`Pr-Listo`, va antes de sobrecalentarse). A 100°: `Pr-Mina` (7,5 s de hashes, pierde el paisaje). Clic en él: −25° (espera 1,8 s). Se enfría solo 0,4°/s.
- **Voces del juego** (voz de artdstuf): `skins\painter\voces\*.mp3` + `skins\painter\voces.txt` (`categoría|archivo|ms|traducción`). Categorías: intro, hola, idle, clic, enfriar, calor, mina, perdon, minafin, listo, app. `Pr-Voz $cat [$fijo]` suena la voz y pone la traducción en el bocadillo; devuelve `$false` si no hay sonido o ya está hablando (entonces sale la frase escrita del JSON). La música baja mientras habla (`Pr-Voz-Suena`). Se sacaron de un vídeo con sus frases, transcrito con faster-whisper (instalado en el venv `herramientas\rembg`; leer el audio con `wave` + numpy, el lector propio falla con esta versión de `av`).
- Música: `skins\painter\cancion.mp3` = "roblox pressure speaker (Z-779) music" (YouTube, +6 dB). Sonidos sintetizados con ffmpeg (`aevalsrc` NO admite `<`: usar `lt()`, `between()`, `gte()`).
- Intro `Transicion-Pintor` (tiempos en `$PrIntro`, ~13,6 s, por el reloj): arranque del ordenador con la lista de sistemas secuestrados → "ABRIENDO the_p.AI.nter.exe" → se abre su programa en el centro, el lápiz dibuja la sonrisa (con su voz "¡Uy, una visita!") → la ventana se aparta a la derecha, título y "¡Vámonos, pequeño ordenador!" → guiño.
- OJO: no meter opiniones sobre Ellie (a propósito nadie opina de ella).

## Malkuth (Library of Ruina)

- Estilo `historia`, grupo **Project Moon**. Ficha en `lore\personajes\Malkuth.md`. Estado en `$script:mk` (`Libros, Mesa, Estantes, Nivel, Puntos, Animo, Toques, Hundida, Respira, Fx, EgoT`), funciones `Mk-Reset, Mk-Musica-On/Off, Mk-Base, Mk-Cara, Mk-Animo, Mk-App, Mk-Realizacion, Mk-Fallo, Mk-Clic, Mk-Tick, Mk-Pintar-Mesa`; números en `$MkTiempos`. Actor 'M' con sus 6 caras del juego (`main, feliz, respira, decidida, enfado, sombria`) y 3 sprites de combate (`tropiezo, herida, combate`).
- **Música de fondo** como Gran, pero cambia con el NIVEL DE EMOCIÓN (`$MkMusica`): Malkuth Story → Battle 1 → Battle 2 → Battle 3 (bajados de YouTube con yt-dlp, mono 96 kbps). La intro (`Transicion-Malkuth`, tiempos en `$MkIntro`) arranca la música y sigue sonando después.
- Mecánica: cada app = un libro (6 en la mesa → estantería); cada 3 libros sube la emoción; a 5, Realización (carta `ego.jpg`). ÁNIMO: baja con fallos, clics seguidos y prisas; por debajo de 30 se hunde y con un clic hacéis el ejercicio de respiración.
- Herramientas que se instalaron para esto: `%USERPROFILE%\herramientas\yt-dlp\yt-dlp.exe` y `%USERPROFILE%\herramientas\ffmpeg\ffmpeg-9.0.2-essentials_build\bin\ffmpeg.exe`.

## Ellie Velázquez (self insert de Ale)

- Estilo `corrupta`, grupo **Amigos**. Estado en `$script:el` (`Rabia, Glitch, GlitchHasta, Veces, Natillas, NatHasta, TeleHasta, InvHasta, Fx, Bloques`), funciones `El-Reset, El-Bloques, El-Centro, El-Rabia, El-Glitch, El-Fin-Glitch, El-Pinchar, El-Natillas, El-Teleport, El-App, El-Tick`, números y tiempos en `$ElTiempos`. Actores 'E' (ella) y 'N' (natillas, clicables).
- Intro `Transicion-Ellie` (tiempos en `$ElIntro`): alarma, el usuario de Ale (`skins\ellie\user.png`) con círculo y flecha, glitch. Sus sonidos están sintetizados con ffmpeg.
- **A propósito no tiene charlas ni opiniones cruzadas** (ni ella de las demás ni las demás de ella). `Opinion-Azar` solo elige skins con opinión escrita, así no salen bocadillos vacíos. No añadirle charlas sin que el usuario lo pida.

## Valencina (Limbus Company)

- Estilo `ojo`, grupo **Project Moon** ('Limbus Company'). Ficha en `lore\personajes\Valencina.md` (datos de la Cogitopedia, https://projectmoon.miraheze.org, una wiki sin Cloudflare: su API se lee con curl).
- Actores: 'V' = sprite de combate (`valencina.png`) y 'G' = su vaso de Old Parr (`vaso_lleno.png`, pose `vacio`). Intro con el sprite normal (`intro.png`).
- Estado en `$script:vl` (`Ojo, Acel, Calor, Golpes, Aturdida, Apps, Presa, Vaso, RellenoT, Copas, Ev, Tajo, Disp, Mira`), números en `$VlTiempos`, sitio del ojo tapado en `$VlOjo` y de la espada en `$VlEspada`. Funciones: `Vl-Reset, Vl-Actores, Vl-Liberar, Vl-Ojo, Vl-Calor, Vl-Clic, Vl-Beber, Vl-App, Vl-Caza, Vl-Disposal, Vl-Tick, Vl-Pintar, Vl-Efectos-Boton, Vl-Invalidar`.
- Mecánica (copiada de su combate): 30 cargas del OJO DE LA PRECOGNICIÓN; clic = ataque sin oposición → esquiva y contraataca (−1); ráfaga de 3 clics → puede fallar (−3); cada app = choque → FUTURO ACELERADO (máx. ojo/3; si no puede ganar, −1). A 0: SOBRECALENTADO 25 s (los clics le dan; 5 golpes → ATURDIDA y se levanta con Shin). Cada 8 apps marca una presa (mira roja en el botón, `Vl-Efectos-Boton`); si la abres, Disposal. El vaso: +4 al ojo (o −8 s de calor); Lucio lo rellena a los 18 s.
- Intro `Transicion-Valencina` (`$VlIntro`, ~11,4 s, por el reloj): PROELIUM FATALE (recreado: no hay capturas en la wiki) → tajo que parte el título → primer plano con el puro (`intro_cara.jpg`, animación del 3.er aniversario) → su ficha de jefa con los rasgos del juego tachados.
- Música: `skins\valencina\tema.mp3` = "Limbus Company OST - Canto IX Boss 1 Battle Theme 2". **No se pudo bajar** (YouTube pide iniciar sesión); el código la pone sola si el archivo existe (`Vl-Musica-On`).
- OJO: `sed -i` de Git Bash deja el archivo con saltos LF; después de usarlo, volver a poner CRLF.

## Proelium Fatale (intros de Limbus Company)

- El vídeo de verdad (3,9 s) está en `skins\proelium`: `fotos\001..117.jpg` (30 fps, 960×540) + `proelium.mp3`. `Proelium-Pintar $g $W $H $ms` pinta el fotograma que toca; `Proelium-Soltar` libera la imagen al acabar. Cada skin que lo use pone en sus `Sonidos` la clave `pf` = `skins\proelium\proelium.mp3` y la lanza con `Sonido 'pf'` en el ms 0 del vídeo.

## Lei Heng (Limbus Company)

- Estilo `tigre`, grupo **Project Moon** ('Limbus Company'). Ficha en `lore\personajes\Lei Heng.md`. Actor 'L' = sprite de combate (`leiheng.png`, pose `herido` = el mismo con sangre, desde la fase 2). Comparte con Valencina el bocadillo y los botones (`{ $_ -in @('ojo', 'tigre') }`).
- Estado en `$script:lh` (`HP, Fase, Balas, MaxBalas, Patron, Skill, SkillFin, Cortes, Explos, Calor, Caido, Recarga, Fx`), números en `$LhTiempos`, skills en `$LhSkills` (nombre, kanji, icono, monedas, potencia, cortes, balas). Funciones `Lh-Reset, Lh-Actores, Lh-Siguiente, Lh-Usar, Lh-Tajo, Lh-Fases, Lh-Clic, Lh-App, Lh-Tick, Lh-Pintar-Efectos, Lh-Efectos-Boton, Lh-Pintar`.
- Mecánica: cada app lanza su siguiente skill contra ese botón (carta + monedas; cara = tajo con explosión 爆). Clic = le pegas (30 % contraataca). Fases por vida (pasivas del juego): 80 % Fuerza Interior (cada 3.ª skill Tanglecleaver), 60 % Estrella Tiantui (18 balas, herido), 40 % **SHIN** (anillo de Mang, 心, Savage Tigerslayer's Perfected Flurry of Blades). Tras un ataque fuerte, la espada se sobrecalienta 9 s. A 0 cae y vuelve a los 7 s con la vida llena. Sin balas: Reloading Tiantui Star's Blade.
- Intro `Transicion-LeiHeng` (`$LhIntro`, ~13,8 s): CG lejano (`cg_lejos.jpg`, zoom hacia él) → CG cercano (`cg_cerca.jpg`) → Proelium Fatale → ficha de jefe. Idea del usuario.
- Sin música propia (YouTube pide iniciar sesión).

## Artful (Die of Death, Roblox)

- Estilo `mago`, grupo **Roblox**. Ficha en `lore\personajes\Artful.md`. Actor 'A' con `Llenar` = sus GIF oficiales (reducidos a 336×210: `idle, tajo, muro, caja, titeres, reuso, show, aturdido`) dentro de un escenario con telones dibujados encima (`Ar-Pintar`).
- Estado en `$script:ar` (`Trucos, Turno, Aplauso, Show, Muros, Cajas, Carta, Platanos, Banner, Confeti`), trucos en `$ArTrucos`. Funciones `Ar-Reset, Ar-Musica-On/Off, Ar-Base, Ar-Aplaudir, Ar-App, Ar-Clic, Ar-Tick, Ar-Efectos-Boton, Ar-Pintar`; intro `Transicion-Artful` (`$ArIntro`, `Ar-Telon`).
- Mecánica: cada app = un truco (Swing, Implement → muro sobre un botón, Copywrite → caja de música en un botón, Marionetas, Repurpose); aplausómetro → SHOWTIME 30 s (música `showtime.mp3`, focos, confeti). Clic = truco de cartas; 22 % plátano.
- Música: `tema.mp3` (Est-ce ta Carte V2) y `showtime.mp3`. Recursos bajados de la wiki de Die of Death **con el navegador del usuario** (Claude in Chrome desde Edge): la wiki bloquea curl con Cloudflare. Desde la página de la wiki, `fetch(url + '?format=original')` + enlace de descarga funciona (hay que permitir "descargas automáticas" al sitio).

## Animación de la inactividad (después del logo de JOSEPABLINI CORPORATION)

- `Logo-Inicio` termina con `$script:iDespues = { Transicion-Inactividad }` y esta, al acabar, libera sus imágenes (`In-Liberar`) y llama a `Efecto-Entrada`. Solo sale con las intros activadas y sin modo seguro (como el logo). De momento sale **cada vez** que se abre el panel.
- Tiempos en `$InIntro` (~40 s, por el reloj): torre de Arasaka (`torre.jpg` sin logo + `arasaka.png` aparte) → glitch en tiras (`In-Tira`) → logo JOSEPABLINI CORPORATION (`In-Logo-JC`, se dibuja una vez en un bitmap) → comunicado "DÍAS SIN ACTUALIZACIÓN" y sello → cámaras de seguridad (`$InCamaras`, cada una con su `Ms`; en la del bosque pasa corriendo el esqueleto del meme, `skins\inactividad\esqueleto\01..22.png`, ida y vuelta en espejo) → oficina de Lobotomy (`oficina.jpg` + `oficina_mesa.png` delante de Mathew) → pantalla del Fortnite con el token pirata (`token.jpg`) y Mathew en la esquina → notificaciones "QUEREMOS ACTUALIZACIÓN" (`$InNotis`, con la imagen de cada skin) → Angela entra (`a_angela.png`, música `neutral1.mp3`) y aparecen los aspirantes (`$InFila`: Malt, Adam Smasher, Soldier, Suction Cup Man y uno de Roblox, recortados) → grito de Mathew.
- Funciones `In-Img` (carga y guarda en `$script:inImgs`), `In-Liberar`, `In-Sonar` (MediaPlayer, va a `$script:reproductores` para que SALTAR lo corte), `In-Torre`, `In-Camara`, `In-Oficina`, `In-En-Oficina` (dibuja en coordenadas de la foto de la oficina, 792×445), `In-Pantalla`. Sonidos sintetizados en `skins\inactividad\*.wav`.
- OJO: `FntP` recibe UNA lista: `FntP('Arial', 12, $estilo)`, no `FntP 'Arial' 12`.

## Triple Baka (LamazeP ft. Miku, Teto y Neru) · rehecha

- Estilo `baka`, grupo **YouTube** ('LamazeP'). Ficha en `lore\personajes\Triple Baka.md`. Las tres hablan con su nombre delante en el JSON (listas propias `BakaMiku`, `BakaTeto`, `BakaNeru`, `Triple`).
- **Orden siempre el del videoclip: Neru (amarillo), Miku (cian), Teto (rosa)**: `$TbChicas`, las caras de abajo, las franjas de la cabecera, los colores de los botones por fila y las letras de TRIPLE BAKA.
- La escena son **trozos del videoclip oficial** (`~\Downloads\LamazeP - Triple Baka ft. Hatsune Miku (HQ).publer.com.mp4`) en carpetas de JPG a 10 fps, 352×220 (`skins\triplebaka\<escena>\NNN.jpg`; número de fotos en `$TbEscenas`). Se sacan con `scratchpad\tb2\extraer.py` (tiempos de cada plano dentro). Cada plano tiene sentido:
  - reposo (rotan, `$TbReposo`): `trio` (el baile del principio, 1–17 s), `cuadros` y `verde` (las tres juntas);
  - el BAKA de cada una enseña SU plano: `neru` (Neru con el móvil, dos planos), `miku` (Miku de cerca, enfadada), `teto` (Teto con "君はバカだなぁ" = "eres tonto");
  - TRIPLE BAKA: primero `senala` (el final del vídeo: las tres te señalan, 2,8 s) y luego la canción vuelve a 0 y `trio` va sincronizado con ella 16 s (`BaileEn`);
  - clic en la escena, por turnos (`$TbReacciones`): `palmadita` (Teto acaricia a Miku), `sonrojo` (Miku se sonroja y se ríe), `susto`.
- Caras de abajo (`cara_neru/miku/teto.png`) recortadas de primeros planos del vídeo.
- Estado en `$script:tb` (`Escena, T0, Fin, Ronda, Bakas, Triples, Pop, Triple, Reposo, Reaccion, BaileEn`). Funciones `Tb-Reset, Tb-Volumen, Tb-Musica-On/Off, Tb-Liberar, Tb-Ms, Tb-Escena, Tb-Foto, Tb-Invalidar, Tb-App, Tb-Clic, Tb-Tick, Tb-Pintar`. El actor 'B' es una imagen transparente (`clic.png`) que solo recoge los clics.
- Música: `cancion.mp3` (la canción entera, en bucle). Intro `Transicion-Baka` (`$TbIntro`, `$TbFichas`, ~14,6 s, con la canción desde 0): tres franjas de color barren la pantalla → el baile del vídeo en un marco a la izquierda (sincronizado) → a la derecha las fichas de Neru, Miku y Teto (cara, nombre y apodo) → un sello BAKA! de su color en cada ficha → te señalan (plano `senala`) y el título TRIPLE / BAKA! letra a letra con los créditos.
- OJO: una transparencia calculada como `255 * (1 - q) * 3` se vuelve negativa al final y `FromArgb` falla: poner siempre `[Math]::Max(0.0, ...)`.

## Gran (ivycomb, ANTIHUMAN) · intro y música nuevas

- Estilo `gran`. Música de fondo: **el instrumental de THE ANTIHUMAN** (`skins\gran\cancion.mp3`, sacado de `~\Downloads\THE ANTIHUMAN (Instrumental).mp4`; antes era "Are You Sure He's a Pharmacist?"). Va tranquila hasta el segundo 14,9, donde entra fuerte (~72 BPM, medio pulso = 418 ms).
- Intro `Transicion-Gran` (`$GrIntro`, `$GrRotulos`, `Gran-Intro-Foto`; ~19 s, por el reloj o por la posición de la música): arranca el instrumental en su segundo 8 (`Gran-Musica-On $true 8000`) para que el golpe caiga en los planos rápidos. Fotos en `skins\gran\intro\NNN.jpg` (una cada 80 ms, 760×320) y `skins\gran\mano\NNN.jpg` (400×225, una cada 83 ms), montadas con `scratchpad\gr\montar.py` (de `THE RINGMASTER.mp4`, `THE ANTIHUMAN (Official Lyric Video).mp4` y `intro.gif`; recorta la franja de la letra de abajo):
  1. la torre del Ringmaster (0–4 s) y su glitch;
  2. el cartel amarillo "ANTIHUMAN Inc. busca una cura." → "¿busca una cura?" (dibujado, en español, como el del vídeo);
  3. con el golpe (6,88 s), 10 planos rápidos de lo que hizo Gran (el paciente le pide su dosis, se vuelve verde, metamorfosis…) con rótulos verdes en los pares;
  4. la sonrisa verde con "Tranquilo. Solo tienes que firmar aquí.";
  5. Gran dando la mano (su intro del vídeo) sobre el remolino, con "GRAN · farmacéutico · ANTIHUMAN Inc." a la izquierda.
- Al acabar, `iDespues` suelta la foto y dice el saludo (`$script:iFinal`). `intro.gif` ya no se usa en el panel (solo como origen de `mano`).
- El sprite (`gran.gif`) no se ha cambiado: recortarlo con rembg se comía el brazo verde y dejaba manchas.

## Mathew (self insert de joselitoo79)

- Estilo `mathew`, grupo **Amigos**. La fursona del creador del panel (panda rojo). **De momento sin mecánica y con frases genéricas; a propósito sin charlas ni opiniones cruzadas** (como Ellie): su JSON tiene `PorApp`, `AlVenirDe` y `Opina` vacíos.
- Todo el esfuerzo está en la intro `Transicion-Mathew` (`$MwIntro`, ~30 s): alarma ("⚠ ALERTA DE AUTOINSERT ⚠", sirenas `Sx-Sirena`, cinta de peligro `Mw-Cinta`), su Discord con decenas de flechas (`Sx-Flecha`) y círculos (`Sx-Circulo`), el vídeo "Homelander Meets The Tung" editado y el final con su nombre. Explosiones en `$script:mwBooms` (`Mw-Explosion`).
- El vídeo editado: el Tung sustituido por Mathew fotograma a fotograma con Python (recorte del fondo blanco por relleno desde los bordes, halo dorado, respeta los fundidos). Está en `skins\mathewideo\` (15 fps) + `video.mp3`; la versión completa se dejó en Descargas como "Homelander Meets Mathew.mp4".

## Shedletsky (Roblox)

- Estilo `sfoth`, grupo **Roblox**. Ficha en `lore\personajes\Shedletsky.md`. Actores 'S' (él: poses `main` = espada en alto, `tajo`, `come`) y 'P' (el muslo de pollo, clicable). Renders y mapa que pasó el usuario; los GIF de la wiki de FORSAKEN están tras una protección anti-bots y no se usan.
- Estado en `$script:sh` (`HP, KOs, WOs, Noob, Malo, Pollo, Cura, SlashT, Muerto, Escudo, Piezas, Blame, Logro, Kill`), números en `$ShTiempos`. Funciones `Sh-Reset, Sh-Actores, Sh-Musica-On/Off, Sh-Romper, Sh-Bloxian (dibuja un R6 clásico a bloques: noob o 1x1x1x1), Sh-App, Sh-Aparece-Malo, Sh-Clic, Sh-Blame, Sh-Muere, Sh-Tick, Sh-Pintar`.
- Mecánica: cada app = un retador que corre a por él (85 % KO, si no −30). Cada 5 KOs, 1x1x1x1: clic en él = SLASH (aturde 3 s; tres veces = logro y se va). Pollo: +5 y +25 en 10 s, 2 por vida. A 0: se rompe en piezas, WO y reaparece con campo de fuerza. Fallos (app que no está, errores) = sello BLAME JOHN.
- Música: `skins\shedletsky\musica.mp3` = "Dueling Winds (Remix)" (Phighting!), en bucle.
- OJO: en la intro, `$st` (estado del Graphics) y `$ST` (tiempos) serían la misma variable: se usa `$gs`.

## Kalo (Library of Ruina) con Boris y Katriel

- Estilo `capo`, grupo **Project Moon** ('Library of Ruina'). Ficha en `lore\personajes\Kalo.md`. Actores 'B' (Boris), 'K' (Katriel) y 'C' (Kalo); `Kc-Actores` decide quién se ve según el acto.
- Estado en `$script:kc` (`Acto, HP{B,K,C}, Muere, Libros, Suelo, Banner, Ataque, Choques, Escena, Pendiente`), datos de cada uno en `$KcEnemigos`. Funciones `Kc-Reset, Kc-Actores, Kc-Vivos, Kc-Danar, Kc-Cae, Kc-Clic, Kc-App, Kc-Entra-Kalo, Kc-Reiniciar, Kc-Tick, Kc-Victoria, Kc-Pintar` y para dibujar `Kc-Icono-Libro, Kc-Neon, Kc-Adornos`.
- Mecánica: clic = choque de dados (tu dado 2-8 contra el suyo; si pierdes, te ataca). App = página sin oposición. Acto 1 con Protección (−1). Al caer cada uno: "Libro de X obtenido" y su libro en el suelo. Acto 1 acabado → `Kc-Victoria 1` y, con `$script:iDespues`, `Kc-Entra-Kalo`. Kalo caído → `Kc-Victoria 2` y `Kc-Reiniciar`.
- Las pantallas de VICTORY usan `Intro-Overlay` (así tapan también los botones); se copiaron de las capturas del juego que pasó el usuario.
- Las frases de los Capos van en su JSON con el nombre delante ("Boris: ..."), listas `BorisAtaca/Golpe/Cae`, `KatrielAtaca/Golpe/Cae`, `KaloAtaca/Golpe/Cae`, `Entran`, `KaloEntra`, `Reinicio`.

## Silix y Pendeja (OC de Fox Fandubs)

- Estilo `silix`, grupo **Amigos**. Dos personajes en una skin, muy inspirados en Forsaken. Su creador: YouTube [FOX FANDUBS] @n.o.l.i-o2g, Discord SFOTH KING/F○X.
- **Base SIN diálogos a propósito** (todavía no se sabe su personalidad): `dialogos\Silix y Pendeja.json` solo tiene `PorApp`, `AlVenirDe` y `Opina` vacíos. Tienen que existir aunque estén vacíos: si faltan, `Lanzar` y `Opinion` fallan al buscar dentro (`$null['x']`). No tienen charlas y nadie opina de ellas (como Ellie). El bocadillo (burbuja de chat de Roblox) solo se pinta si hay texto.
- Estilo Forsaken: letra con serifa `$SxSerif` (Garamond si está, si no Palatino Linotype), paneles y botones "a pincel" (`Sx-Pincel`, guarda los puntos), barras de RABIA como la vida de Forsaken (`Sx-Hud`), guardadas en una imagen (`Sx-Hud-Imagen`) que solo se rehace al cambiar los números y solo se pinta si su zona entra en el repintado.
- Estado en `$script:sx` (`S`, `P` = rabia 0..100; `Tanque`, `Furia`, `Balas`, `Explos`, `Marcas`, `Humo`, `Aviso`…), números en `$SxTiempos`. Funciones: `Sx-Reset, Sx-Actores, Sx-Dibujo, Sx-Subir, Sx-Tanque, Sx-Disparar, Sx-Bala-Pos, Sx-Impacto, Sx-Furia, Sx-Clic, Sx-App, Sx-Tick, Sx-Pintar, Sx-Pintar-Efectos, Sx-Efectos-Boton, Sx-Invalidar`.
- Actores: 'S' Silix, 'T' su tanque (oculto salvo en modo tanque; la imagen va en espejo para que mire a los botones, con el "406" vuelto del derecho) y 'P' la Pendeja. La rabia sube con clics (+14) y apps (Silix +6, Pendeja +3) y baja sola tras 6 s sin provocarlas. Silix al 100 % → tanque que dispara a los botones (las explosiones y quemaduras se pintan también dentro de cada botón: `Sx-Efectos-Boton`, llamado al final de `Pintar-Boton`); cada explosión +6 a la Pendeja. Pendeja al 100 % → la cara de rabia (`rabia.png`, posición en `$SxCara`) encima de la suya y el FFFUUU; su grito +20 a Silix.
- **Rendimiento**: no invalidar el panel entero ni todos los botones en cada tick (se atascan los temporizadores y todo va a tirones). `Sx-Invalidar x y radio` repinta solo un trozo y los botones que toca.
- Intro `Transicion-Silix` (`$SxIntro`, ~18 s): alarma con sirenas y "ALERTA DE PROYECTARSE" → GIF del misil (Tenor) con rótulo de noticias → ardilla que grita y se deshace → canal de YouTube y Discord del creador con muchas flechas y círculos rojos (`Sx-Flecha`, `Sx-Circulo`) → frase en negro que pasa de gris a rojo como en Forsaken (`$SxFrase`, sacada de su dibujo) → "This round's assistant is..." con cada una sobre la cabaña (`Sx-Cartel`). Sonidos sintetizados (volumen moderado).
- Pruebas: con la ventana fuera de la pantalla Windows no la pinta; para medir lo que tarda en pintarse usa `DrawToBitmap` (pinta el panel unas 8 veces, una por cada control transparente). En los scripts de prueba no uses `$script:fase` (es la fase de las animaciones del panel).

## Roaring Knight (Deltarune) y su minijuego

- Estilo `knight`: estado en `$script:kn` (`Kn-Reset, Kn-App, Kn-Clic, Kn-Tick`), botón FIGHT dibujado (`Kn-Fight-Rect`, `Kn-Fight-En-Raton`, enganchado en `$mDown` y `$mMove`), intro `Transicion-Knight` (`$KnIntro`).
- OJO: el clic de FIGHT (y los del monitor de Angela, los capullos de Velvet y el paraguas de Weathergirl) va en `$mDown`, en el bloque "cosas de la escena que se pueden pulsar". En la v6.66 se borró sin querer y esos cuatro botones dejaron de ir aunque el cursor seguía saliendo de mano; si tocas `$mDown`, comprueba que siguen ahí.
- Actores de pixel art: poner `Pixel = $true` en el actor y se dibuja sin suavizar (`Pintar-Actores`).
- Minijuego: `Kn-Combate` crea un Panel encima del formulario (no usa Intro-Overlay) con su propio timer `$kgTimer` (20 ms). Estado en `$script:kg`; lógica en `Kg-Tick`, dibujo en `Kg-Pintar`, salida en `Kg-Salir`. Tiempos y dificultad en `$KgTiempos`, caja en `$KgCaja`.
- Fases (ms en `$KgTiempos`): espadas que persiguen → estrellas que explotan → lluvia de espadas (`Filas`: 7 columnas con un hueco de 2 que se mueve poco) → espadas rápidas → tajo final (`Tf`: media caja en rojo 1 s y luego la corta) → victoria a los 28,4 s. Barra amarilla encima de la caja = lo que falta.
- TP: sube rozando ataques (el alma sale con borde blanco). Con 50 % (`CosteCura`), Z / Espacio / Enter o el botón CURAR (`Kg-Curar`) cura 64 HP. Números de daño y cura en `Nums` (`Kg-Numero`).
- Nivel: `KnightVictorias` + 1 (máx. LV 6); cada nivel acorta un 6 % los tiempos de las espadas y acelera la lluvia. Pantalla final centrada con golpes, curas, HP y el nivel siguiente (o cuánto aguantaste).
- El texto de arriba sale letra a letra (`Txt`/`TxtT0`, se reinicia al pintarse un texto nuevo; en las pruebas fuera de pantalla sale vacío porque no se pinta entre fotos).
- Teclado: se lee con `GetAsyncKeyState` (tipo `C00l.Teclas`, se compila la primera vez con `Kg-Teclas`) y solo si el panel es la ventana activa; las flechas no llegan a KeyDown porque los botones se las quedan.
- Las victorias se guardan en `ajustes.txt` (`KnightVictorias`).
- OJO: en PowerShell `$T` y `$t` son la misma variable; en el minijuego los tiempos van en `$KT`.
- Prueba: el script de prueba se pausa mientras `$script:transicion` es true; para el minijuego, usar `if ($script:transicion -and -not $script:kg)` y fotografiar `$script:kgOv` directamente.
