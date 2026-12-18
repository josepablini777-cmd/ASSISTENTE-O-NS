<h1 align="center">c00lgui v8.1</h1>
<p align="center"><b>panel lanzador con skins de asistentes · ahora en C#</b></p>

<p align="center">
  <img src="skins/logo/logo.png" width="420" alt="logo de c00lgui">
</p>

<p align="center">
Panel para Windows que abre YouTube, las apps de Office y otros programas con un clic.<br>
Cada skin es un personaje con su escena, su música, su intro y sus manías.<br>
Trae un descargador, un reproductor de música, un taller de archivos, un editor de vídeo, fondos animados,<br>un navegador para YouTube sin anuncios, un escáner de virus y comandos de voz.
</p>

<h3 align="center">✦ lo nuevo de la v8.1 ✦</h3>

<p align="center">
<i>Ahora te escucha.</i><br>
Pulsa <b>Ctrl+Alt+V</b> y habla. Y además: YouTube sin anuncios, fondos animados detrás de los iconos y un escudo contra virus y anuncios.
</p>

## Cómo se usa

1. Baja **`c00lgui-v8.1.zip`** de [la última versión](https://github.com/josepablini777-cmd/ASSISTENTE-O-NS/releases/latest) y descomprímelo. También vale el botón verde **Code > Download ZIP** de esta página: el `EXE.exe` está en la carpeta principal.
2. Abre `EXE.exe`. No hay que instalar nada: usa el .NET Framework que ya trae Windows 10 y 11. Si Windows dice "Windows protegió tu PC", pulsa **Más información > Ejecutar de todas formas** (sale con cualquier programa nuevo sin firma).
3. Las herramientas que necesitan algo más (el motor de vídeos, las IA, 7-Zip) se bajan solas la primera vez, o desde **Ajustes > Descargas**.

---

## Notas del parche – v8.1

> **Ahora te escucha.** Y de paso: YouTube sin anuncios, fondos animados y un escudo para tu PC.

**Comandos de voz** (botón *Comandos de voz*)
- Pulsa **Ctrl+Alt+V** en cualquier sitio (también jugando), espera el «te escucho» y habla: «cambia a Kalo», «abre los fondos», «qué hora es», «busca en YouTube gatos graciosos»…
- **Palabra mágica** (opcional): escucha siempre, pero solo hace caso si empiezas con «oye cool…».
- Funciona **sin internet**: usa el reconocimiento de voz de Windows. Tu voz no sale de tu PC.
- Eliges **qué micro** usar y lo pruebas con una barrita que se mueve al hablar. Hay atajos al permiso del micro y al sonido de Windows.
- Órdenes para el PC: «sube / baja el volumen», «quita el sonido», «haz una captura», «abre el administrador de tareas», «qué día es».
- Para la skin c00lgui di **«culgui»** todo junto (o «la normal», «la roja»).

**Browser integrado** (YouTube sin anuncios)
- Un navegador mini dentro de c00lgui para YouTube, **sin anuncios**: uBlock Origin Lite (se baja solo) y una segunda capa propia.
- Buscador, atrás/adelante, y un botón **¿CÓMO VA?** que te lo explica todo.
- Minimizado gasta menos memoria. Los enlaces que no son de YouTube se abren en tu navegador normal.

**Fondos animados** (botón *Fondos*)
- Pon un **GIF, una imagen o un vídeo** detrás de los iconos del escritorio, como Wallpaper Engine.
- Se pausa solo cuando no se ve (juego a pantalla completa) y vuelve al encender.

**Escudo**
- **Escáner de virus:** arrastra un archivo al panel y lo mira Windows Defender + VirusTotal (solo por huella: nunca sube tus archivos).
- **Anti-anuncios PC:** cambia el DNS para quitar anuncios en todo el PC, con botón para dejarlo como estaba.
- **Arrastrar archivos al panel:** menú para mandarlos al Taller, al Editor, ponerlos de fondo o buscar virus.

**Más**
- **No molestar** desde el icono del reloj (30 min, 1 h, 2 h o hasta que lo quites).

**Arreglado**
- Ctrl+Alt+V ya no se corta al instante con algunos micrófonos.

---

## Notas del parche – v8.0

> **Wake the f*ck up, samurai.** Tenemos un panel que reescribir.
>
> 21.000 líneas de PowerShell, reescritas en C# de arriba abajo. Las 40 skins, sus intros, sus charlas y las 4 herramientas: todo está aquí, y todo va más rápido.

**Reescrito en C#**
- Ya no es un script: es un **`.exe`**. Doble clic y listo.
- **Abre unas 9 veces más rápido** y **gasta unas 3 veces menos memoria**:

| | v7.6 (PowerShell) | v8.0 (C#) |
|---|---|---|
| Tarda en salir la ventana | ~1,9 s (5,9 s la primera vez) | **~0,2 s** |
| Memoria en reposo | ~200 MB | **~58 MB** |
| Tras pasar por las 40 skins | ~338 MB | **~101 MB** |
| Con las 4 herramientas abiertas | ~418 MB | **~158 MB** |

**Arranque nuevo**
- Tras el logo, entra el **samurái** con el logo de c00lgui **"AHORA EN C#"**.
- La animación de la inactividad (la torre, las cámaras, la oficina) se ha quitado.

**Segundo plano**
- La **X esconde el panel junto al reloj** en vez de cerrarlo (en Ajustes puedes elegir que salga del todo). Las descargas y el taller siguen trabajando.
- Desde el icono del reloj puedes **cambiar de skin** sin abrir el panel.
- Con el panel escondido, cuando acaba una descarga o un archivo del taller, te avisa con un **globo**.
- **Abrir al encender:** arranca escondido con Windows.
- Solo se abre **uno a la vez**: si ya está abierto, lo saca a la pantalla.

**Ajustes > Descargas**
- Un solo sitio para ver lo que ocupan el motor de vídeos, las dos IA y 7-Zip, bajarlos o borrarlos.

**Descargador**
- Elige la **calidad del MP3**: MEJOR, 320, 192 o 128 kbps (también para las listas de Spotify).

**Taller**
- **ZIP y 7Z:** comprime archivos y carpetas, con **contraseña** y partido en **trozos** de 10, 25, 50 o 100 MB.
- **EXTRAER:** abre .zip, .rar, .7z y más, también con contraseña.
- Usa el 7-Zip de tu PC; si no lo tienes, lo baja de su página oficial (versión fija y comprobada).

**Panel**
- **Botones por uso:** si lo activas en Ajustes, los botones que más usas suben solos (cuentan los últimos 30 días).
- Casilla para **apagar los sonidos que salen solos** (como el error de Windows de la skin c00lgui).
- **"Algo se ha roto":** si falla algo por dentro, el personaje lo comenta en vez de que el programa se cierre.
- Los invitados de las charlas ya **no tapan** las ventanas de las herramientas.
- Cambiar el **tamaño** en Ajustes ya no deja ventanas descolocadas.

**Skins**
- **Kennyoung** pasa a archivadas, con sus charlas con los demás.

---

Proyecto de fans sin ánimo de lucro. Los personajes pertenecen a sus autores. La lista completa de créditos de cada skin está en el [c00lgui original](https://github.com/josepablini777-cmd/ASSISTENTE-O-NS-legacy#readme).
