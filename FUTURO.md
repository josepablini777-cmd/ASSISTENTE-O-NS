# FUTURO.md – hoja de ruta de c00lgui

Instrucciones para Claude (o cualquiera) que vaya a decidir **qué se añade** a c00lgui.
Complementa a `CLAUDE.md`, que explica **cómo está hecho** el código actual. Léelos los dos.

> Estado: borrador del 14/12/2026, después de la v7.6. Se va completando según se decide.
>
> **Actualizado el 14/12/2026 (noche): el paso a C# está terminado.** Lo que ya está hecho va marcado con ✅. Lo que falta, con ⬜.
>
> **Hay dos versiones de este plan:** este archivo (para Claude, con los detalles por dentro) y `c00lgui - el futuro.docx` (para el usuario, en Word y en lenguaje sencillo). Si cambias el plan en uno, cámbialo también en el otro. Las decisiones que el usuario marque en el Word mandan.

## El rumbo

Hasta la v7.4 c00lgui era sobre todo un panel bonito que abría programas. Desde la v7.5
(descargador) y la v7.6 (taller, música, editor, IA) tiene un propósito claro:

**c00lgui = herramientas gratis que te ahorran pagar webs (o usar webs raras), con un personaje que te acompaña.**

- **Las herramientas** son la razón para abrirlo: útiles de verdad, sin marca de agua, sin cuentas y sin subir tus archivos a ningún sitio si se puede evitar.
- **Las skins** son lo que lo hace único: el personaje reacciona a lo que haces. Son el sabor, no el plato principal.

Antes de añadir algo: *¿esto le ahorra al usuario una web, un programa de pago o un programa lleno de anuncios, o hace al personaje más vivo?* Si no, probablemente no va.

## El paso a C#

- ✅ **Terminado (14/12/2026).** Claude Code pasó c00lgui de PowerShell a **C#** en el proyecto **EXE** (`C:\Users\josea\repos\EXE`; el nombre es provisional; en GitHub, `ASSISTENTE-O-NS`, público; la versión de PowerShell quedó en `ASSISTENTE-O-NS-legacy`). Están las 40 skins con sus intros, las 4 herramientas y todas las ventanas. El estado al día está en el `CLAUDE.md` de EXE.
- **Las dos versiones conviven** hasta que la de C# iguale a la de PowerShell. No se borra la de PowerShell antes.
- ✅ Las fases ya se pueden empezar (el paso a C# está terminado), siempre cuando el usuario lo pida.
- **Nada de esta hoja de ruta se programa hasta que el paso a C# esté terminado**, y se hace solo en la versión de C#. En la de PowerShell, solo arreglos pequeños.
- Quien haga el paso a C# **sí debe tener en cuenta la fase 0** (más abajo) desde ya.
- **Ojo, ya no comparten carpeta:** EXE tiene su propia copia de `skins\`, `dialogos\`, `lore\` y `archivadas.txt` (un cambio en una no lo ve la otra). Los formatos de `ajustes.txt` y `botones.txt` siguen siendo los mismos; los ajustes nuevos de EXE (`AlCerrar`, `SonidosAzar`) la de PowerShell los ignora sin romperse.
- Objetivo de la versión de C#: que **una skin nueva sea rellenar su carpeta y su JSON**. Es también la base del SDK para modders (punto 16).
- **Decisión: la versión de PowerShell se jubila cuando la de C# funcione** (todas las skins y herramientas, y que el usuario la use a diario sin problemas).
- Conviene llevar una lista de lo que ya está pasado a C# (hecho / a medias / pendiente), al estilo de `lore\estado.md`.

## Versión lite (para presentar fuera)

- **Muy a futuro, no es prioridad.**
- **Idea del usuario:** una versión **c00lgui lite** con solo la skin de c00lgui y las herramientas, para poder presentarla en sitios que revisan lo que publicas. La versión completa, con las skins de fans, sigue aparte.
- Encaja con la fase 0: si las skins son carpetas, la lite es el mismo programa con una sola carpeta de skin. **No hacer dos programas distintos**: una sola base de código y dos "paquetes".
- Qué revisar en la lite:
  - **La skin de c00lgui también viene de fuera:** es la estética de c00lkidd (Roblox) y su grupo en `$GruposSkins` es 'c00lkidd'. Para la lite: estética y textos propios, sin referencias a c00lkidd ni a Roblox (o con permiso).
  - **Textos de "hackeo":** "injecting...", "SYSTEM COMPROMISED", "pwned", errores falsos, la ventana que tiembla. En un programa que también cambia el DNS y analiza virus, eso asusta a los revisores y a los antivirus. En la lite, mantener el humor pero sin fingir que es un virus.
  - ✅ **La animación de inactividad** (Arasaka, Lobotomy Corporation, Fortnite…) ya no está en la versión de C#: el arranque es el logo de JOSEPABLINI CORPORATION y el vídeo del samurái con el logo c00lgui "AHORA EN C#". Para la lite, revisar ese vídeo (es de Cyberpunk 2077) y el logo.
  - **El descargador de YouTube/Spotify:** muchos sitios no lo aceptan. Según dónde se presente, la lite podría no traerlo, o traerlo como descarga opcional.
  - Sin `.vbs`: un `.exe` de la versión de C#, firmado si se puede.
- Dónde se presentará: sin decidir (no corre prisa).

## Extensiones (Ajustes → Descargas)

**Idea del usuario.** Ahora, cada herramienta que necesita un programa de fuera (el descargador con yt-dlp y ffmpeg, la IA del taller…) se abre y, si falta, tiene un botón para bajarlo. En la versión de C# eso se junta en un solo sitio:

- **Ajustes → Descargas**: la lista de todas las extensiones, cada una con nombre, para qué sirve, cuánto ocupa, si está instalada y su versión.
- Botones por extensión: **Instalar**, **Quitar** (libera el espacio) y **Actualizar**. Arriba: **Actualizar todo** y el espacio total que ocupan.
- Si abres una herramienta que no está instalada, sigue saliendo el botón de bajarla en el momento (como ahora), que lleva a lo mismo.
- Los botones del panel de extensiones no instaladas: se ven, pero al pulsarlos ofrecen instalarla.
- Todas siguen las reglas de siempre: se bajan de la web oficial o de GitHub, se comprueba la huella y van a `herramientas\`.
- **La lite sale casi sola:** es el mismo programa, con menos extensiones instaladas de serie (y las delicadas, como el descargador de YouTube, sin venir puestas).
- **Decisión: las skins NO son extensiones de momento.** Vienen siempre con el programa. (Se podría volver a pensar más adelante, por ejemplo con el SDK para modders.)

## Cómo se hace una herramienta nueva (patrón que ya funciona)

1. **Programas de terceros, no reinventar.** El trabajo duro lo hace un programa gratis y de código abierto (como yt-dlp o ffmpeg); c00lgui le pone una ventana bonita y fácil.
2. **Se instalan solos la primera vez:** se bajan de su web oficial o de GitHub (`releases/latest`), se **comprueba la huella SHA-256** y van a `herramientas\` (en `.gitignore`).
3. **Nunca se toca el original:** el resultado sale al lado, como `nombre (c00l).ext`.
4. **Se arrastra el archivo** a cualquier parte de la ventana.
5. **Errores en español sencillo**, nunca el texto en inglés del programa tal cual.
6. **La ventana toma el color y el nombre de la skin** (como `Tema-*` en la versión de PowerShell).
7. **El personaje reacciona:** frases nuevas en el JSON de cada skin (acaba bien, falla, momentos propios).
8. **Nada se queda colgado** al cerrar: los procesos hijos se cierran.
9. **Todo lo que cambie algo del PC (DNS, inicio con Windows…) tiene botón para dejarlo como estaba**, y se explica antes de hacerlo.

## Orden de trabajo

**Nada de esta lista se programa hasta que el paso a C# esté terminado.** Pero algunas ideas no son "funciones que se añaden", sino **cómo se construye el programa**: si la versión de C# se monta pensando en ellas, luego salen casi solas; si no, habrá que rehacer cosas. Por eso hay una **fase 0** que la instancia del paso a C# debe tener en cuenta desde ya.

Dificultad: 🟢 fácil · 🟡 medio · 🔴 difícil. Los números (#) son los de las fichas de abajo.

**Qué significa la dificultad:** todo esto lo programa Claude Code, así que escribir el código no es lo difícil. La dificultad mide:
1. **Cuánto hay que probar en el PC real del usuario** (permisos de Windows, Defender, menú del Explorador, NPU…), porque eso no se puede probar del todo sin él.
2. **Lo que solo puede hacer el usuario:** crear cuentas y claves (VirusTotal, API de IA), aceptar la ventana de permisos de Windows, decidir, conseguir imágenes y sonidos, revisar frases.
3. **Cuánto puede romper si sale mal** (el DNS puede dejar sin internet; las demás cosas no tocan el PC).
4. **Límites de fuera** que no se arreglan programando: normas de VirusTotal y de las tiendas, el menú corto de Windows 11, el hardware (NPU, gráfica para IA local).

**Para Claude Code:** una herramienta (o un grupo pequeño de extras) por sesión; al terminar, pasar el diagnóstico de pruebas y dejar al usuario probarlo antes de seguir con la siguiente.

### Fase 0 · Cimientos durante el paso a C# (no son funciones nuevas: es cómo se construye)

| Cimiento | Para qué sirve después |
|---|---|
| ⬜ **Skins como datos**: carpeta + JSON (+ mecánica aparte), sin tocar el código para añadir una | #16 SDK para modders |
| ⬜ **Lista central de acciones**: cada cosa que hace el panel (abrir un botón, descargar, comprimir, cambiar de skin, saltar intro…) es una "acción" con nombre, que se puede llamar desde cualquier sitio | #3 contar usos, #4 menú del icono, #11 voz, #14 IA/MCP |
| ✅ **El programa puede vivir sin ventana** (la ventana se abre y se cierra, el programa sigue) | #4 segundo plano, #9 personaje en la barra |
| ✅ **Las intros no bloquean la ventana** (capa encima que deja arrastrar) | #5 mover durante las intros |
| ✅ **Extensiones** (hecho el 22/12/2026: Ajustes → Descargas con bajar, cancelar, reparar, borrar, actualizar yt-dlp, versión, espacio total y "Bajar todo lo que falta"): cada herramienta (descargador, taller, IA, editor, 7-Zip, escáner, asset ripper…) es una pieza que se instala y se quita. Ajustes → **Descargas** las lista todas | lite, #6, #7, #15, menos espacio |
| ✅ **Ajustes nuevos sin romper los viejos** (`ajustes.txt` compatible con la versión de PowerShell) | todos |
| ✅ Pasar **Iniciar con Windows** (ya existe) | #1 |

### Fase 1 · Fáciles (lo primero después del paso a C#)

| # | Idea | Dificultad |
|---|---|---|
| 1 | ✅ Iniciar con Windows (arrancando escondido junto al reloj) | 🟢 |
| 4 | ✅ Segundo plano con icono junto al reloj, con "Cambiar de skin" y globo al acabar (falta: que el icono sea el de la skin) | 🟢 |
| 5 | ✅ Mover la ventana durante las intros | 🟢 |
| 2 | ✅ Elegir los kbps del MP3 (MEJOR / 320 / 192 / 128, ajuste `DscKbps`) | 🟢 |
| 3 | ✅ Botones ordenados por uso (`usos.txt`, últimos 30 días) | 🟢 |
| 6 | ✅ Compresor / extractor (7-Zip) en el Taller: ZIP / 7Z, trozos, contraseña, EXTRAER | 🟢 |

### Fase 2 · Medias

| # | Idea | Dificultad | Depende de |
|---|---|---|---|
| 7 | ✅ Escáner de virus (Defender + VirusTotal por huella) | 🟡 | 6 (combo) |
| 8 | ✅ DNS que bloquea anuncios (método A, con COMO ESTABA) | 🟡 | – |
| 9 | ✅ Personaje sentado encima de la barra de tareas (SeaDrive y Static Miku; c00lgui espera el dibujo del artista) | 🟡 | 4 |
| 10 | ✅ Hablar con los personajes con IA (hecho con IA local, 23/12/2026; falta la clave de API, si algún día se quiere) | 🟡 | – |
| 11 | ✅ Comandos de voz | 🟡 | lista de acciones |

### Fase 3 · Difíciles

| # | Idea | Dificultad | Depende de |
|---|---|---|---|
| 14 | La IA hace acciones en el panel (MCP) | 🔴 | 10 + lista de acciones |
| 12 | ✅ IA local (sin internet), hecha con el #10 | 🔴 | 10 |
| 13 | Aprovechar la NPU | 🔴 | 11 o 12 |
| 15 | Asset ripper | 🔴 | – |
| 16 | SDK para modders (público, con documentación) | 🔴 | skins como datos |

### Fase 4 · Las cinco grandes (apuntadas el 23/12/2026)

El usuario pidió «cosas difíciles», las apuntó todas y eligió empezar por la 1. De una en una y solo cuando lo pida.

| # | Idea | Dificultad | Depende de |
|---|---|---|---|
| G1 | ✅ **Hablar con los personajes (IA)**: escribirles o hablarles y que contesten como ellos; IA en el PC, gratis, sin internet; se apaga sola al jugar | 🔴 | – |
| G2 | ✅ (SeaDrive y c00lgui, 23/12/2026: `Obedecer.cs`) **Que el personaje haga cosas por ti**: «baja esta canción, ponla de fondo y quítame los anuncios» y lo hace. Lo de borrar o instalar pregunta siempre antes. Es el #14 sin MCP: que la IA de G1 elija de la lista central de acciones | 🔴 | G1 + lista de acciones |
| G3 | ✅ (23/12/2026: `ClipsResumen.cs`) **Resumen de tu partida**: al acabar de jugar busca los mejores momentos (gritos, tiros, subidas de sonido) y monta un vídeo con música y cortes, también en vertical para TikTok. Clips y el editor ya están | 🔴 | Clips + editor |
| G4 | ⬜ **Crear tus propias skins**: dibujo o GIF, colores, frases y sonidos → skin nueva, para compartir con colegas. Hay que cambiar cómo se guardan las 40 sin romper ninguna (fase 0) | 🔴 | skins como datos |
| G5 | ⬜ **Personajes vivos por el escritorio**: andan por encima de las ventanas, trepan, se caen, se pelean entre ellos. Hacen falta dibujos de cada personaje; empezar con uno o dos | 🔴 | #9 + dibujos |

### 1. Iniciar con Windows 🟢 (ya existe)
- **Ya está hecho en la versión de PowerShell** (se pasa en la fase 0): ajuste `Inicio` en Ajustes, función `Iniciar-Con-Windows` (acceso directo `c00lgui.lnk` en la carpeta Inicio del usuario). Solo hay que pasarlo a C#.
- Mejora: combinarlo con el punto 4 para que arranque **directamente en segundo plano** (solo el icono junto al reloj), sin intro ni aviso en mitad de la pantalla al encender. OJO con la regla 14 de `CLAUDE.md` (aviso de epilepsia al abrir): si arranca escondido, el aviso sale cuando el usuario abra la ventana por primera vez.

### 2. Elegir los kbps del MP3 🟢
- Ahora el descargador usa `--audio-quality 0` (la mejor calidad variable de LAME, ~220-260 kbps).
- Opción nueva en el modo SOLO AUDIO: **128 / 192 / 256 / 320 kbps** (`--audio-quality 128K`, etc.), guardada en `ajustes.txt` (`DscKbps`). Aplicar también a las descargas de Spotify.
- **Explicarlo en la ventana:** YouTube da el audio a unos 128-160 kbps de origen. Pedir 320 no hace que suene mejor, solo pesa más. Elegir menos sirve para que las canciones ocupen menos.

### 3. Botones ordenados por uso 🟢
- Contar los clics de cada botón (`Usos` por botón en `botones.txt` o en un archivo aparte `usos.txt` para no romper el formato que lee la versión de PowerShell).
- Ajuste **"Ordenar botones: a mano / por uso"**. Por uso = el más usado primero.
- Que los usos "envejezcan" (por ejemplo, contar solo los últimos 30 días), para que un botón que usaste mucho hace meses no se quede arriba para siempre.
- No reordenar mientras el ratón está encima del panel (si no, el botón se mueve justo cuando vas a pulsarlo).

### 4. Segundo plano con icono junto al reloj 🟢
- "La pestaña de abajo" = el **área de notificación** de Windows (los iconitos al lado del reloj). En WinForms: `NotifyIcon`.
- Ajuste **"Al cerrar: salir / esconder junto al reloj"**. Escondido: la ventana desaparece de la barra de tareas (`ShowInTaskbar = false`), la música y las descargas siguen.
- Menú del icono (clic derecho): Abrir, Descargar vídeos, Música, Taller, Editor, Cambiar de skin, **Salir**. Doble clic = abrir.
- El icono puede ser el de la skin activa y avisar con globos de Windows (descarga terminada…).

### 5. Mover la ventana durante las intros 🟢
- Las intros **ya tienen botón SALTAR** (abajo a la derecha, en todas). Lo nuevo es poder **arrastrar la ventana** mientras dura una intro o animación (ahora el panel de encima se queda con el ratón).
- Arrastrar con el botón izquierdo en cualquier parte que no sea SALTAR (y que la intro de Guillotina, que se salta con un clic, distinga clic de arrastre).

### 6. Compresor / extractor (7-Zip) 🟢
- Motor: versión de línea de comandos de **7-Zip** (gratis y de código abierto) en `herramientas\`.
- **Sitio:** dentro del **Taller**.
- EXTRAER (a una carpeta con su nombre al lado), COMPRIMIR (zip o 7z), **partir en trozos** para Discord (10 / 25 / 50 / 100 MB), comprimidos con contraseña (preguntarla y avisar claro si está mal). Barra de progreso.

### 7. Escáner de virus 🟡
- **Decisión: ventana propia** (como el descargador: "c00lgui virus sc4nner"), con acceso también desde el Taller y desde el extractor (#6).
- **Dos comprobaciones, y se enseñan las dos:**
  1. **Antivirus de Windows (Defender)** por línea de comandos (`MpCmdRun.exe` con el archivo concreto). Sin internet y **sin límite de tamaño ni de cantidad**.
  2. **VirusTotal por huella:** SHA-256 del archivo → `GET /api/v3/files/{sha256}`. **El archivo no se sube.** Funciona con archivos de cualquier tamaño (solo viaja la huella). Clave gratis de VirusTotal en Ajustes.
- **Subir a VirusTotal** solo si nadie lo conoce y **el usuario lo confirma**, avisando de que lo subido lo pueden ver empresas de seguridad (nunca cosas personales). Límite de subida: 32 MB normal, hasta ~650 MB pidiendo antes una URL de subida (comprobar en la documentación actual).
- **Cola automática:** se pueden arrastrar muchos archivos; c00lgui los pone en cola y respeta el límite gratis (4 consultas/min, 500/día) él solo, enseñando cuánto falta. Las huellas ya consultadas se guardan (caché) para no gastar consultas.
- **NO a varias claves para saltarse el límite** (idea del usuario, descartada): las condiciones de VirusTotal no permiten usar varias cuentas o claves para superar la cuota; pueden bloquear las cuentas. Una sola clave por usuario. Quien necesite más, tiene la versión de pago de VirusTotal.
- **NO a partir un archivo grande en trozos para subirlo** (idea del usuario, descartada): los antivirus analizan el archivo entero; un trozo no es un archivo válido, su huella no la conoce nadie y un virus podría quedar partido entre dos trozos. Lo correcto con archivos grandes:
  - preguntar por la **huella** (vale para cualquier tamaño);
  - si es un **comprimido** (.zip, .rar, .7z), **extraerlo con #6 y analizar cada archivo de dentro** por separado;
  - si es un solo archivo enorme que nadie conoce (una .iso, un instalador gigante): **solo Defender**, y decirlo claro.
- Resultado **LIMPIO / SOSPECHOSO / PELIGROSO**, con "X de 70", qué antivirus lo marcan (los grandes pesan más), fecha del análisis (si es viejo, botón "volver a analizar") y enlace a la página de VirusTotal. Nunca decir "100 % seguro": decir "nadie lo ha marcado". Avisar de que 1-3 detecciones suelen ser falsos positivos en mods y herramientas caseras.
- Reacción propia de cada personaje al encontrar un virus.
- **Extras propuestos (lo que hace mejor que la web), pendientes de que el usuario elija.** Con la base del escáner hecha:
  | Extra | Dificultad | Notas |
  |---|---|---|
  | Antivirus de Windows + VirusTotal en un resultado | 🟢 | es la base |
  | Solo la huella por defecto (privacidad) | 🟢 | es la base |
  | Carpetas enteras y muchos archivos, con cola | 🟢 | |
  | Comprimidos con contraseña | 🟢 | necesita #6; extraer a %TEMP%, analizar, borrar |
  | Comprobar que es el original (pegar la huella que publica el autor y comparar) | 🟢 | buscar la huella sola en la web del autor: descartado, cada web es distinta |
  | Cuarentena (mover a una carpeta aparte con la extensión cambiada, o borrar) | 🟢 | si Defender lo pilla, ya lo pone en su propia cuarentena |
  | Clic derecho → "Analizar con c00lgui" | 🟢 / 🔴 | 🟢 en el menú clásico (registro en `HKCU\Software\Classes\*\shell`, sin administrador; en Windows 11 sale en "Mostrar más opciones"). 🔴 en el menú corto de Windows 11 (necesita empaquetar la app) |
  | Personaje que reacciona | 🟢 | fácil de programar; el trabajo es escribir frases para cada skin |
  | Explicar el resultado en español | 🟡 | con reglas: cuántos lo marcan, si están los grandes, qué tipo de archivo es, si es un mod/herramienta. Con IA (#10) podría explicarlo aún mejor |
  | Vigilar la carpeta de Descargas | 🟡 | `FileSystemWatcher`; necesita que c00lgui viva en segundo plano (#4); esperar a que la descarga termine (`.crdownload`, `.part`) y analizar solo programas y comprimidos para no gastar consultas |
  | Historial y volver a mirar más tarde | 🟡 | guardar lo analizado; repasar solo programas y comprimidos, pocos al día, para no gastar la cuota |

### 8. DNS que bloquea anuncios (tipo AdGuard) 🟡
- **Qué es (explicado al usuario en el Word):** el DNS es la "guía de teléfonos" de internet: traduce `youtube.com` a la dirección real del servidor. Un DNS con filtro (AdGuard, etc.) contesta "no existe" (normalmente `0.0.0.0`) a los servidores de anuncios, rastreadores o malware, así que no cargan.
- **Decisión: varias opciones, no solo AdGuard.** Presets (comprobar las direcciones actuales en la web oficial de cada uno antes de programarlo):
  - **Normal**: el de tu compañía (DHCP, sin filtro).
  - **Sin anuncios**: AdGuard DNS (por defecto).
  - **Sin anuncios + familiar**: AdGuard DNS familiar (también bloquea webs para adultos y activa búsqueda segura).
  - **Solo protección**: Quad9 o Cloudflare 1.1.1.2 (bloquean malware, no anuncios).
  - **Rápido**: Cloudflare 1.1.1.1 (sin filtro).
  - **Personalizado**: el usuario escribe las direcciones (para NextDNS, su propio AdGuard Home, etc.).
- **Método A (el primero que se hace): cambiar el DNS de Windows.**
  - Necesita administrador: c00lgui lanza un ayudante con permisos (sale la ventana de Windows "¿permitir cambios?") que hace `Set-DnsClientServerAddress` en **todos los adaptadores activos** (wifi y cable) y luego `Clear-DnsClientCache`.
  - En Windows 11, activar también **DNS cifrado** (DNS over HTTPS) si el proveedor lo admite.
  - **Antes de cambiar nada, guarda cómo estaba** cada adaptador (DHCP o direcciones fijas). "Dejar como estaba" lo restaura (`-ResetServerAddresses` si era DHCP).
  - **Comprobación**: preguntar por un dominio de anuncios conocido y ver que vuelve bloqueado; y por uno normal y ver que funciona. Si internet deja de ir, volver solo a como estaba.
  - Avisos para el usuario: afecta a **todo el PC**. **No quita los anuncios de YouTube** (van por el mismo servidor que los vídeos). Si el navegador tiene su propio "DNS seguro" activado, o hay una VPN, el navegador se salta este ajuste. Alguna web puede fallar.
- **Método B (solo explicarlo): en el router.** Protege toda la casa (móviles, consola), pero cada router es distinto: c00lgui solo puede dar instrucciones.
- **Método C (más adelante, fase 3): filtro propio dentro de c00lgui.** Un mini servidor DNS local (tipo AdGuard Home / dnsproxy) con listas de bloqueo. Permite **contar lo bloqueado** y que el personaje lo comente ("hoy te he quitado 1.234 anuncios"), listas propias y excepciones. Más difícil: tiene que estar siempre encendido y necesita administrador.

### 9. Personaje sentado encima de la barra de tareas 🟡 ✅ (21/12/2026: SeaDrive y Static Miku) · rehecho el 22/12/2026
- ✅ Hecho en `Panel\Sentado.cs`, versión 2: de pie en la barra, se coge y se lanza, se queda en el borde de las ventanas, asoma la cabeza cuando una ventana ocupa su sitio, parpadea, mira, duerme, baila y celebra. Detalles en `CLAUDE.md`.
- ⬜ c00lgui (c00lkidd): falta que un artista dibuje los fotogramas (hoja de encargo hecha). Más skins: igual, con sus fotogramas.
- Necesita el 4 (que el programa viva en segundo plano).
- Una ventanita sin bordes, transparente y siempre encima, colocada **justo sobre el borde de la barra de tareas** (calcular dónde está y en qué lado con `Screen.WorkingArea` contra `Screen.Bounds`; puede estar abajo, arriba o a un lado). Meterse *dentro* de la barra no se puede hacer bien; sentarse encima, sí (como las "mascotas de escritorio").
- El personaje: sentado, se mueve un poco, dice frases sueltas, reacciona al terminar descargas. Clic = abrir el panel. Se puede arrastrar a lo largo de la barra.
- Cada skin necesita un sprite "sentado" (o usar el normal recortado). Empezar con 2-3 skins.
- Esconderse si hay un juego o vídeo a pantalla completa.

### 10. Hablar con los personajes con IA 🟡 ✅ (23/12/2026, con IA local: `Nucleo\Cerebro.cs` + `Herramientas\Hablar.cs`)
- ⬜ Mejorar a los personajes sin ficha en `lore\personajes\` (22 de 40 hablan solo a partir de sus frases): escribir su ficha es lo que más se nota.
- **Decisión: tres formas, que elige el usuario en Ajustes:** (a) **clave de API**, (b) **IA local** (#12) y (c) **suscripción de Claude a través de MCP** (#14).
- OJO con (c): una suscripción de Claude (Pro/Max) **no se puede usar como si fuera una clave de API** dentro de otro programa (no está permitido por las condiciones de Anthropic; revisarlas antes). La forma correcta es al revés: c00lgui ofrece un **servidor MCP** y el usuario lo conecta en **la app de Claude o Claude Code**, que sí usan su suscripción. Se habla en la app de Claude, y el personaje dice sus respuestas en el bocadillo del panel con la herramienta MCP `decir` (ver #14).
- Con (a) y (b): cuadro de texto para hablar con el personaje activo. La IA responde **como ese personaje**: su ficha de `lore\personajes\` y sus frases del JSON van en las instrucciones.
- El usuario pone su propia clave de API (de Anthropic u otro proveedor) en Ajustes. **Avisar de que cuesta dinero** según lo que se use. La clave se guarda solo en su PC, nunca en el repo.
- Conecta con los puntos 12 (local) y 14 (acciones).

### 11. Comandos de voz 🟡 ✅ (hecho el 18/12/2026 con System.Speech: Ctrl+Alt+V + palabra mágica opcional)
- Frases cortas: "abre YouTube", "pon música", "cambia a Angela", "salta la intro".
- Opción sencilla: el reconocimiento de voz de Windows (`System.Speech`), con una lista cerrada de órdenes. Depende de los idiomas de voz instalados en Windows.
- Opción mejor: Whisper (ya se usó faster-whisper para las voces de Painter) en el Python de `herramientas\ia`. Se activa con una tecla (pulsar para hablar), no escuchando siempre.
- El personaje contesta a la orden con su frase.

- ✅ **Decidido por el usuario (23/12/2026); SeaDrive hecha y aprobada, coolkid hecho (falta su visto bueno):** de momento Hablar solo para DOS personajes: 1.º **SeaDrive**, 2.º **coolkid** (la skin c00lgui / c00lkidd). Las demás skins, sin IA por ahora.
  - Primero SeaDrive: la ventana de Hablar copia la estética del vídeo «Top 10 things to do before you die» (está en sus Descargas): replicar la página que sale, recortando dibujos del vídeo si hace falta.
  - Lo que se sabe de SeaDrive (wiki de fans kennyon.fandom.com, leída el 23/12/2026): de YonKaGor; pronombres they/them; gato; «quite cynical and sarcastic», «irreverent and jaded»; iba a llamarse SeaCleaner (por CCleaner) y quedó en SeaDrive (por C: Drive); lleva uniforme de HowTo; en píxeles habla como un asistente de texto a voz; el pez es un lábrido limpiador (Bluestreak Cleaner Wrasse). Lo de «asistente de HowTo.com» es cosa de fans.
  - El vídeo es una sátira sobre el suicidio con final esperanzador («I guess I'll live another while»). Memes: recortar los dibujos SIN el texto de la lista, y nunca mandar uno si la persona está mal.
  - El usuario la quiere en **femenino** (es la asistente virtual). El dibujo de la nota de despedida se quedó fuera.
  - Pedido (hecho): que recuerde el nombre, que mande como memes los dibujos del vídeo y que haga cosas (música, descargas, abrir…). Resultado final: 70 de 71 órdenes de prueba bien, 1,4 s cada una.
  - coolkid = el PANEL c00lgui (no c00lkidd): terminal roja, con la personalidad de sus diálogos. Al instalar la IA se elige con quién (cambian fondo, barra y canción). Las charlas se pueden guardar para que el usuario se las pase a Claude: lo siguiente es mejorar a los dos con esos documentos.
  - ✅ **Fallos vistos en la primera prueba a mano del usuario (23/12/2026), arreglados el mismo día (`Nucleo\Pedido.cs`, prueba `k` de seadrive.sh):** (1) «cambia a coolkid» → «no conozco la skin» y «coolgui» a secas → busca un botón: hace falta que `Voz.SkinDe` conozca coolkid / c00lkidd / coolkidd = c00lgui, y que un nombre de skin a secas (o «cambia coolkid al menos, él mola más») cambie de skin; hoy cogió «mola» como nombre. (2) «el de coolkid, no el de 1x» → buscó «1x»: al corregir hay que coger lo que SÍ quiere y juntarlo con lo pedido antes («tema de persecución de coolkid de forsaken»). (3) «tema de persecución de coolkid de forsaken» → puso otro tema de Forsaken: al buscar, c00lkidd se escribe así, y si el título no lleva lo principal no hay que darlo por bueno. (4) «haz algo guay» → solo presume: podría hacer algo de verdad (glitch del panel). Lo demás salió bien. Meter estas frases en `PruebaSeaDrive` (órdenes).

### 12. IA local (sin internet) 🔴 ✅ (23/12/2026: llama.cpp + Gemma 4; no se enlaza a Ollama ni a LM Studio)
- Como el 10, pero el "cerebro" corre en el PC: gratis y privado, pero pesa varios GB y necesita buena gráfica o mucha RAM.
- **Decisión: la IA por defecto será una IA local básica, como extensión** (Ajustes → Descargas) o enlazando a un programa de IA local que el usuario ya tenga (Ollama o LM Studio).
- "Básica" = un modelo pequeño (de los que caben en unos pocos GB), que funciona en casi cualquier PC aunque vaya más lento sin buena gráfica. Hablará peor que una IA grande, sobre todo haciendo de personaje en español: probar varios modelos pequeños y quedarse con el que mejor respete la ficha.
- La clave de API y la suscripción de Claude por MCP quedan como opciones para quien quiera más calidad.

### 13. Aprovechar la NPU 🔴
- Sugerencia de un amigo del usuario. **El usuario no sabe si su PC tiene NPU**: no es prioridad; mirarlo cuando toque.
- **Qué es (explicado al usuario en el Word):** la NPU (unidad de procesamiento neuronal) es un trozo del procesador hecho solo para IA, en los PC modernos: Intel Core Ultra ("AI Boost"), AMD Ryzen AI, Snapdragon X. Los "Copilot+ PC" la llevan seguro. Gasta muy poca energía.
- Se usa con ONNX Runtime (lo que ya usa el taller con DirectML para la gráfica) y su proveedor para NPU.
- Para lo pesado (quitar fondos, separar voces) la **gráfica sigue siendo más rápida**. La NPU vale para cosas pequeñas que están siempre funcionando: comandos de voz (11), un modelo de IA pequeño (12).
- Que el programa detecte si hay NPU y la use solo si existe; si no, gráfica o procesador.

### 14. La IA hace acciones en el panel (MCP) 🔴
- **Es también la forma de usar la suscripción de Claude** (#10 c). Herramientas mínimas del servidor MCP de c00lgui: `personaje_actual` (nombre + ficha de `lore\personajes\` + frases de ejemplo, para que Claude hable como él), `decir` (pone un texto en el bocadillo), `cambiar_skin`, y las acciones de la lista central.
- Sale casi solo si existe la **lista central de acciones** de la fase 0: cada acción se ofrece como herramienta MCP. Hay SDK oficial de MCP para C#.
- Que al hablar con el personaje (10) este pueda **hacer cosas**: abrir apps, descargar un vídeo, comprimir un archivo, cambiar de skin.
- MCP = forma estándar de que una IA use las herramientas de un programa. c00lgui ofrecería sus acciones como "herramientas" (abrir botón, descargar, comprimir, cambiar skin…).
- **Seguridad:** las acciones que borran, compran o cambian el PC (DNS, inicio con Windows) piden confirmación siempre.
- Así también Claude (o la app de escritorio) podría manejar c00lgui.

### 15. Asset ripper 🔴
- **Decisión: descarga opcional, como el descargador de vídeos.** c00lgui no lo trae; la primera vez que se abre, baja el programa (AssetRipper, etc.), comprueba su huella y lo deja en `herramientas\`. c00lgui le pone una ventana sencilla encima, porque el programa original es lioso de usar.
- Empezar solo con **Unity** (AssetRipper, código abierto). Después **Unreal** (librería CUE4Parse para C#, la que usa FModel) y **Godot** (Godot RE Tools).
- Detectar el motor al arrastrar la carpeta del juego. Vista previa de imágenes y sonidos. Botón para mandar lo elegido a la carpeta de una skin.
- Aviso: uso personal y mods; volver a publicarlo es otra cosa.
- **A investigar antes:** cómo se maneja hoy AssetRipper sin su interfaz, y las licencias.

### 16. SDK para modders 🔴
- Que otras personas puedan hacer **sus propias skins** (y quizá herramientas) sin tocar el código de c00lgui.
- Su base es la fase 0 (skins como datos): carpeta + JSON + (si hace falta) un pequeño archivo de mecánica.
- Incluye: plantilla de skin vacía, documentación en español, el editor de diálogos y una carpeta `mods\` que se carga al arrancar.
- Pensar qué puede hacer un mod (nunca ejecutar cosas peligrosas sin avisar).

## Lo que NO es prioridad ahora

- Meter cosas nuevas en la versión de PowerShell.
- Más skins nuevas antes de revisar las que están "⏳ Sin revisar" en `lore\estado.md`.

## Decisiones tomadas (14/12/2026)

- **Extensiones:** cada herramienta se instala y se quita desde Ajustes → Descargas (fase 0). Las skins no: vienen siempre con el programa.

- **Asset ripper:** descarga opcional, como el descargador (se baja la primera vez y c00lgui lo simplifica).
- **Jubilar PowerShell:** cuando la versión de C# funcione.
- **Hablar con los personajes:** las tres formas: clave de API, IA local y suscripción de Claude por MCP. **Por defecto: IA local básica** (extensión o enlace a Ollama/LM Studio).
- **Escáner de virus:** ventana propia, con acceso desde el Taller. Una sola clave de VirusTotal y cola automática (no varias claves, no partir archivos).
- **DNS:** varias opciones (AdGuard, AdGuard familiar, Quad9/Cloudflare, personalizado), empezando por cambiar el DNS de Windows con botón de volver atrás.

## Preguntas abiertas

- ¿Dónde se va a presentar la versión lite? (muy a futuro)
- ¿Tiene NPU el PC del usuario? (Administrador de tareas → Rendimiento)

## Ideas pequeñas (propuestas el 14/12/2026, sin decidir)

Cosas rápidas que Claude propuso al usuario. No se programan hasta que el usuario las elija.

| Idea | Dificultad | Notas |
|---|---|---|
| Skin al azar al abrir | 🟢 | casilla en Ajustes |
| ✅ "No molestar" desde el icono del reloj | 🟢 | hecho: 30 min, 1 h, 2 h o hasta que lo quites |
| ✅ Fondo animado (como Wallpaper Engine) | 🟡 | hecho: GIF e imágenes detrás de los iconos, se pausa si no se ve; hecho también con vídeos MP4 |
| Tecla para enseñar/esconder el panel | 🟢 | `RegisterHotKey`, por ejemplo Ctrl+Alt+C |
| ✅ README para GitHub | 🟢 | hecho (v8.0) |
| ✅ Arrastrar un archivo al panel | 🟢 | hecho: menú Taller / Editor / Poner de fondo / Buscar virus |
| ✅ YouTube sin anuncios (navegador mini) | 🟡 | hecho (18/12/2026): WebView2 + uBlock Origin Lite + capa propia de c00lgui. Gasta lo mismo que Brave por pestaña; ahorra porque es una sola ventana y minimizado baja mucho |
| ✅ ¡Clipéalo! (guardar los últimos segundos jugando) | 🔴 | hecho (22/12/2026): botón Clips, Ctrl+Alt+G |
| ✅ Avisar de juegos gratis (Epic, Steam, GOG) | 🟢 | hecho (22/12/2026): botón Juegos gratis |
| ✅ Actualizarse solo desde GitHub (avisa y con un botón) | 🟡 | hecho (23/12/2026). Se podría mejorar: bajar solo lo que cambia, no los 260 MB |
| ✅ Qué llena mi disco | 🟢 | hecho (23/12/2026): botón Mi disco |
| ✅ Pantalla completa para verlo desde el móvil | 🟡 | hecho (22/12/2026): botón ⛶, F11 |
| ✅ Luces LED del ratón y el teclado | 🟡 | hecho (23/12/2026): Ajustes > Luces. Teclados, ratones y cascos de más marcas con la extensión «Luces de más marcas» (OpenRGB escondido y con candado). Corsair (RAM) con iCUE; arcoíris. Falta: placa y gráfica sin OpenRGB (delicado) |
| Copia de seguridad de los ajustes | 🟡 | ajustes, botones y archivadas en un archivo, para otro PC |
| ✅ Luces que reaccionan (clip, resumen, descarga, juego gratis) | 🟢 | hecho (23/12/2026): `Luces.Reaccion` |
| Modo partida: al abrir un juego se pone solo «no molestar», pausa torrents y cambia luces; al cerrarlo, todo vuelve | 🟡 | propuesta 23/12/2026 (`Clips.Jugando`) |
| Tu mes en juegos (tipo Wrapped): horas por juego, clips, canción más oída; imagen para compartir | 🟡 | propuesta 23/12/2026 |
| Una skin para cada juego (abres Minecraft y cambia sola) | 🟢 | propuesta 23/12/2026 |
| El personaje comenta tu partida al acabar (IA, con los momentos del resumen) | 🟡 | propuesta 23/12/2026 |
| El personaje de la barra se asusta si gritas y celebra los clips | 🟢 | propuesta 23/12/2026 (`Oido`, `Avisar`) |
| Editar como meme: zooms, sonidos y subtítulos solos en los subidones | 🔴 | propuesta 23/12/2026 (editor + `Oido`) |
| ✅ Copia de tus partidas guardadas (saves) al cerrar el juego, y volver atrás | 🟡 | hecho 29/12/2026; Ludusavi (código abierto, 19.000 juegos) como extensión; ojo con el disco |
| ✅ Encoger juegos (Mi disco > JUEGOS), con lo que ganarías y DESHACER | 🟢 | hecho 29/12/2026; la compresión de Windows; fuera los de DirectStorage y los que llevan antitrampas |
| ✅ Ver juntos: el mismo vídeo a la vez con amigos, con un código | 🟡 | hecho 29/12/2026; cada uno pone su copia; dumbpipe (n0) une los PC |
| ¿Por qué me va lag?: tu wifi, tu internet o el servidor, en cristiano | 🟡 | propuesta 23/12/2026; ping al router y fuera, también con la línea cargada |
| Detector de timos «prueba mi juego» (Discord): avisar al bajar un .exe raro | 🟡 | propuesta 23/12/2026; Escáner + vigilar Descargas. Nunca prometer que algo es seguro |
| Revisión del PC para jugar: Hz, RAM lenta (EXPO/XMP), cosas que arrancan solas | 🟢 | propuesta 23/12/2026; solo mira y explica |
| Que nadie toque mi micro ni mis cascos: fijar volumen y aparato | 🟢 | propuesta 23/12/2026 |
| Ventanas en su sitio al despertar el monitor | 🟢 | propuesta 23/12/2026; sirve con 2 pantallas |
| ¿Por qué se me ha cerrado el juego?: leer el registro de errores de Windows y decirlo en cristiano | 🟢 | propuesta 23/12/2026; registro Aplicación (programa, módulo, código). Decir «lo más probable», no asegurar; a veces Windows no apunta nada |
| Minecraft con mods se cierra: soltar el crash report en el panel y la IA dice qué mod parece | 🟡 | propuesta 23/12/2026; primero reglas fijas (mods sospechosos del propio informe), la IA solo lo explica |
| Pasar fotos y vídeos del móvil al PC con un QR, sin cuenta ni nube, directos al Editor o al Taller | 🟡 | **ELEGIDA por el usuario (24/12/2026), la siguiente en hacerse cuando lo diga**; propuesta 23/12/2026; misma wifi, página en el navegador del móvil. Clave al azar, solo abierto mientras la ventana está abierta; el cortafuegos de Windows puede preguntar |
| ✅ ¿A qué juego?: ruleta con tus juegos instalados, con los que llevas tiempo sin tocar | 🟢 | hecho (23/12/2026): botón ¿A qué juego? |
| Volumen por programa: juego, música y amigos, y que se acuerde | 🟢 | propuesta 23/12/2026; mezclador de Windows. Avisar de la «atenuación» de Discord, que baja lo demás. Va con lo de fijar micro/cascos |
| Probar el mando: palancas, botones y si se mueve solo (drift) | 🟢 | propuesta 23/12/2026; XInput es fácil, el de PlayStation necesita leer HID. Solo prueba, no arregla la pieza |
| Avisar si la gráfica se calienta demasiado jugando | 🟡 | propuesta 23/12/2026; NVIDIA con NVML (por comprobar sin administrador); procesador: por comprobar, puede pedirlo |
| ✅ Traducir lo que pone en la pantalla (juegos en japonés o inglés) y copiar texto de una imagen | 🟡 | hecho (23/12/2026): botón Traductor, Ctrl+Alt+T. Con el traductor de Firefox, no con la IA de hablar (se apaga al jugar) |
| Botonera de sonidos para Discord y los juegos | 🔴 | propuesta 23/12/2026; lo difícil es meter el sonido por el micro (suele hacer falta un micro virtual = driver) |
| Buscador rápido: una tecla, escribes y abre apps, juegos, skins o archivos | 🟡 | propuesta 23/12/2026; tipo PowerToys Run |
| El personaje te avisa de descansar o de la hora («llevas 3 horas») | 🟢 | propuesta 23/12/2026; apagado de serie, nunca en mitad de una partida |
| ✅ Quitar anuncios y pesadeces de Windows, con botón para dejarlo como estaba | 🟡 | hecho (23/12/2026): botón Windows sin anuncios |
| Hacer que vaya un juego viejo (dgVoodoo, modo compatibilidad) | 🔴 | propuesta 23/12/2026; cada juego es un mundo; prioridad baja |
| Tu personaje sube de nivel: monedas por jugar, accesorios (gorros, gafas) para el de la barra | 🟡 | propuesta 23/12/2026 (2ª tanda); mascotas de escritorio + juego tranquilo, de moda en Steam. Los accesorios necesitan dibujos. Nada de dinero real |
| ✅ Letra flotante de la canción que suena, al ritmo | 🟡 | hecho (24/12/2026): botón Letra flotante, con LRCLIB. Con 20 estilos, dónde sale (profundidad, a los lados, en varios sitios), colores de la portada, fuentes, colores, efectos y karaoke palabra a palabra. Solo Música y YouTube Music; Spotify, por hacer |
| ✅ ¿Está caído?: Steam, Discord, Roblox, Epic, Minecraft | 🟢 | hecho (24/12/2026): botón ¿Está caído? |
| ✅ Avisar cuando baje de precio un juego que quieres | 🟡 | hecho (24/12/2026): botón Avísame si baja, con los precios de Steam. Otras tiendas: solo en dólares (CheapShark), no se ha hecho |
| Historial de lo que copias, con buscador, y capturas que se quedan pegadas en la pantalla | 🟡 | propuesta 23/12/2026 (2ª tanda); tipo Ditto. Ojo con las contraseñas: solo en memoria y no apuntar lo que venga de un gestor de contraseñas |
| Minecraft: copia de tus mundos y aviso de mods que no cuadran o a los que les falta otro | 🟡 | propuesta 23/12/2026 (2ª tanda); va con lo del crash report y con la copia de saves |
| Mira en el centro de la pantalla y tiempo que llevas jugando | 🟢 | propuesta 23/12/2026 (2ª tanda); ventana encima, sin tocar el juego. Avisar: algunos juegos pueden prohibir la mira |
| Quitar el ruido del micro (teclado, ventilador) para Discord | 🔴 | propuesta 23/12/2026 (2ª tanda); hace falta un micro virtual = driver. Con gráfica RTX ya lo hace NVIDIA Broadcast: mejor mandar ahí |
| ✅ Botones ordenados por uso, puesto de serie | 🟢 | hecho (24/12/2026) |
| Letra flotante con Spotify, el navegador o cualquier programa | 🟡 | propuesta 24/12/2026. Windows dice qué suena (`GlobalSystemMediaTransportControlsSessionManager`, WinRT como `LectorOcr`): título, artista, foto y segundo. Comprobado en este PC: Brave da título, foto y segundo (a veces sin artista). Elegir programas uno a uno: si no, se mandarían a lrclib títulos de vídeos |
| Vídeo con la letra (karaoke) para TikTok: canción + estilo de la letra, tumbado o de pie | 🟡 | propuesta 24/12/2026. `LetraPintor` ya dibuja cualquier segundo; falta ffmpeg y el fondo. Avisar de los derechos de la música |
| La letra traducida debajo | 🟢 | propuesta 24/12/2026. `TraductorMotor` ya está; va mejor desde el inglés; el japonés pasa por el inglés |
| Modo cantar: IA de separar voces quita la voz + letra karaoke | 🟡 | propuesta 24/12/2026. Solo con canciones del PC; puntuar con el micro sería otra fase (difícil) |
| La letra o la canción sobre tu cabeza en VRChat | 🟢 | propuesta 24/12/2026. OSC local `/chatbox/input`, 144 letras y 9 líneas; por comprobar cada cuánto deja mandar. La persona activa OSC en VRChat |
| «Escuchando…» en tu perfil de Discord con lo de Música | ✅ | hecho 24/12/2026 (`Nucleo\PerfilDiscord.cs`): también «join the revolution c00lgui» con el panel abierto. El Discord de verdad lo acepta |
| Barras que bailan con la música en el escritorio o en la barra de tareas | 🟡 | propuesta 24/12/2026. Loopback de Clips + capa transparente de Letra + colores de la portada |
| Relojes de ARK: crías, domar, huevos, con aviso | 🟢 | propuesta 24/12/2026. Solo relojes que pone la persona; nada que toque el juego (BattlEye) |
| Actualizar todos tus programas de una vez (lista, marcar, un botón) | 🟡 | propuesta 24/12/2026 (prácticas); winget ya se usa en Drivers. Algunos piden administrador uno a uno. No tocar un programa abierto ni versiones fijadas |
| «No me deja borrar esto»: sueltas el archivo y dice qué programa lo tiene abierto | 🟢 | propuesta 24/12/2026; Restart Manager de Windows (`RmGetList`), sin administrador. Cerrar el programa, solo si la persona pulsa |
| Ordenar Descargas: fotos, vídeos, instaladores y ZIP en carpetas; repetidos aparte; con DESHACER | 🟢 | propuesta 24/12/2026; enseña antes lo que va a mover; no toca carpetas ni descargas a medias; las puertas de `Disco.PorQueNo` |
| ✅ Qué arranca con Windows: lista en cristiano con interruptor | 🟢 | hecho (24/12/2026); propuesta 24/12/2026; `StartupApproved` del registro (como el Administrador de tareas). Lo de todos los usuarios pide administrador |
| Desinstalar bien: quita el programa y enseña los restos que ha dejado | 🟡 | propuesta 24/12/2026; con su desinstalador; restos solo carpetas, a la Papelera y marcados a mano. Nada de limpiar el registro |
| Cambiar el nombre de muchos archivos a la vez, viendo antes cómo quedan | 🟢 | propuesta 24/12/2026; en el Taller, con DESHACER |
| Cambiar de cascos a altavoces (y de micro) con una tecla | 🟢 | propuesta 24/12/2026 (prácticas, 2ª tanda); tipo SoundSwitch. Elegir el aparato de serie usa una pieza de Windows sin documentar (`IPolicyConfig`): por comprobar. Va con lo de fijar micro/cascos |
| Apagar o dormir el PC cuando acabe la descarga, el torrent o el vídeo, o dentro de un rato | 🟢 | propuesta 24/12/2026; cuenta atrás de 60 s con CANCELAR; nunca con un juego abierto |
| ✅ Pasar a texto un audio o un vídeo (clase, nota de voz) | 🟢 | hecho (24/12/2026): botón Audio a texto; propuesta 24/12/2026; `Subs` (Whisper) ya está: soltar el archivo, copiar o guardar .txt. Todo en el PC |
| Grabar la pantalla cuando quieras: empezar y parar | 🟢 | propuesta 24/12/2026; motor de Clips (`GrabaVideo`, `GrabaSonido`) escribiendo en el disco; parar si queda poco sitio |
| PDF en el Taller: juntar, separar, comprimir y fotos a PDF, sin subirlo a ninguna web | 🟡 | **ELEGIDA por el usuario (24/12/2026), se hace cuando lo diga**; propuesta 24/12/2026; falta elegir la herramienta (licencia) |
| Buscar archivos al instante en todo el PC | 🟡 | **ELEGIDA por el usuario (24/12/2026), se hace cuando lo diga**; propuesta 24/12/2026; tipo Everything. `Disco.Mirar` ya recorre todo en 3-11 s; falta ponerlo al día. Puede ser parte del buscador rápido |
| Mi disco: lo que guardan la gráfica y Steam para los juegos (shaders), con lo que ocupa | 🟢 | propuesta 24/12/2026; `%LOCALAPPDATA%\NVIDIA\DXCache` y `steamapps\shadercache`. Se rehace solo, pero al principio los juegos dan tirones: decirlo |
| Abrir proyectos de Filmora (.wfp) en el editor de c00lgui | 🟡 | **ELEGIDA por el usuario (24/12/2026), se hace cuando lo diga**. Mirado el 24/12/2026 con un proyecto hecho en Filmora 16.2.1 (y uno de la 15 de Mac): **SÍ se puede**. Detalles en «Formato de Filmora», más abajo |
| Fotos que no se abren (HEIC del iPhone, WebP, AVIF) a JPG o PNG, muchas a la vez | 🟢 | propuesta 24/12/2026 (prácticas, 3ª tanda); en el Taller con ffmpeg (HEIC por comprobar). Va con lo de pasar fotos del móvil |
| ✅ Quitar la ubicación y los datos escondidos de una foto antes de mandarla | 🟢 | hecho (24/12/2026); propuesta 24/12/2026; hace una copia limpia, no toca la original |
| ✅ ¿Se ha filtrado mi contraseña? | 🟢 | hecho (24/12/2026); propuesta 24/12/2026; Have I Been Pwned (Pwned Passwords): solo salen los 5 primeros caracteres de la huella, nunca la contraseña; no guardarla. No dice «es segura», solo si sale en la lista |
| ¿Qué extensiones raras tengo en el navegador?: lista con lo que puede ver cada una | 🟡 | propuesta 24/12/2026; leer los `manifest.json` de cada perfil (`Navegadores`); solo mira y explica, va con el detector de timos |
| Recordatorios: «avísame en 20 minutos» o a una hora, lo dice el personaje | 🟢 | propuesta 24/12/2026; también por voz; `Tarjeta`; con juego a pantalla completa, solo sonido |
| QR en un momento: leer uno que sale en la pantalla, y la wifi de casa en QR para las visitas | 🟢 | propuesta 24/12/2026; comparte el dibujante de QR con «pasar fotos del móvil». Enseñar el enlace antes de abrirlo |
| Avisar cuando quede poco disco y decir qué es lo que más ha crecido | 🟢 | propuesta 24/12/2026 (prácticas, 4ª tanda); `Disco.Mirar`, comparar con la vez anterior |
| Copia de tus carpetas importantes a un USB u otro disco, solo lo que cambia | 🟡 | propuesta 24/12/2026; nunca borra en el destino sin preguntar; `robocopy` sin /MIR |
| PC nuevo: apunta todos tus programas y los vuelve a poner de una vez | 🟢 | propuesta 24/12/2026; `winget export` / `import`; va con «actualizar todos» y con la copia de ajustes |
| Medir tu internet: bajada, subida y ping, y guardar cómo ha ido cada día | 🟢 | propuesta 24/12/2026; va con «¿por qué me va lag?». Gasta datos: solo al pulsar |
| Textos guardados: escribes un atajo y se pega entero (correo, dirección, frases) | 🟡 | propuesta 24/12/2026; que se elija de una lista con una tecla, sin leer el teclado (los antitrampas lo ven mal) |
| Brillo del monitor desde el panel y más oscuro de noche | 🟢 | propuesta 24/12/2026; DDC/CI, por comprobar en su monitor |

## Formato de Filmora (.wfp), mirado el 24/12/2026
- Es un **ZIP normal** sin cifrar. `ProjectFolder/project_info.json` (nombre, tamaño, fps, `timeline_mediaId`) y `ProjectFolder/Medias/<timeline_mediaId>/timeline.wesproj` (JSON: todo lo importante). En Windows las carpetas llevan llaves.
- Tiempos en unidades de 100 ns (10.000.000 = 1 s). `timelineInfos` = varias líneas de tiempo; manda `currentTimelineId` (o la del medio principal) y las demás son trozos anidados.
- `trackInfos[].trackType`: 1 = vídeo, 2 = sonido; `clipList[]`: `filename` (`file:/C:/...`; en Mac `file://Users/...`), `tlBegin`/`tlEnd` = dónde va, `inPoint`/`outPoint` = qué trozo (las fotos empiezan en 3600 s: no cuenta), `speed` (`speedParam`, `reverse`), `pipBuf` (`Opacity`, `BlendMode`).
- `type`: 1 vídeo o foto, 2 sonido, 4 texto, 5 transición, 7 línea anidada (`timelineId`): **un texto es un clip 7 que apunta a otra línea con un clip 4**.
- El sonido de un vídeo va aparte, en otra pista con los mismos tiempos: hay que juntarlo con su vídeo para no oírlo dos veces.
- `effectChainList[].effectList[]`: `video/effect/transform` (`Scale_x`/`Scale_y` en %, `Position_x`/`Position_y` de 0 a 1, 0,5 = centro), `video/effect/crop-pan-zoom`, `audio/effect/volume` (`VolumeGain` en dB), `audio/effect/fade`. Si un valor no está, es el de serie.
- Texto: `scriptBuf` (JSON dentro de una cadena): `Text`, `PosX`/`PosY`, `TextData[].Basic` (`FontName`, `FontSize`, `FontBold`, `TextColor`, `TextAlpha`), `Border`, `Shadow`. Colores como número: falta comprobar si es RGB o BGR.
- Transición: `postTransition` del clip (`id`, `tlBegin`, `tlEnd`). «Disolver» → fundido; las demás, a la más parecida o ninguna. Efectos, filtros y plantillas de pago: no se pasan, y se dice cuáles.
- Falta mirar: fotogramas clave, velocidad distinta de 1, recorte, y si un archivo ya no está en su sitio (preguntar por la carpeta).
- El proyecto de prueba lleva rutas con el usuario: no subirlo al repo; para la prueba, hacer uno con rutas inventadas.
- **Transiciones y filtros de voz (lo pidió el usuario el 24/12/2026): también se pasan, por parecido.** No se copia nada de Filmora: se usa lo nuestro.
  - Transición: `postTransition.display` = nombre en inglés («Dissolve», «Fade», «CrossZoom», «Pixelate», «Pinwheel», «Kaleidoscope», «Doorway», «wipe», «push»…) → tabla a `gl:<id>` de `editor\lib\gl-transitions.json` (477). Sin pareja (sobre todo las de pago) → fundido, y se apunta en la lista de cambios. Misma duración (`tlBegin`/`tlEnd`). La de sonido va aparte (`audio/blender/transition-fade`) y se ignora si el vídeo ya lleva la suya.
  - Voz: en `effectChainList` del sonido. Nombres de la instalación: `audio/effect/voice_change_` child, chipmunk, husky, man, woman, phone, radio, robot, robot2, transformers, water → `VOCES` de `editor\voces.js` (niño, ardilla, chico, chica, teléfono, radio, robot…). También `audio_cave`, `church`, `echo`, `megaphone`, `helium`, `evil`, `deep`, `phonograph`, `vinyl`, `trembling`, `reverb_*`; `equalizer`, `denoise`, `speech_enhance` → Mejorar la voz. No sonará idéntico: decirlo.
  - **Por comprobar:** un proyecto guardado con un filtro de voz y otro con varias transiciones (solo se ha visto «Dissolve»).
