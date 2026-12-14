# EXE: c00lgui portado a C# (.exe)

Este proyecto pasa el panel c00lgui (PowerShell, en `C:\Users\josea\repos\ASSISTENTE-O-NS\c00lgui.ps1`) a un programa .exe en C#. El nombre "EXE" es provisional.

## Hoja de ruta
- `FUTURO.md` dice qué se añadirá después del port. Mientras se porta, cuenta su **fase 0**:
  - Skins como datos: carpeta + JSON + mecánica aparte.
  - Lista central de acciones.
  - Que el programa pueda vivir sin la ventana.
  - Intros que no bloquean la ventana.
  - Herramientas como extensiones que se instalan y se quitan.
  - `ajustes.txt` compatible con la versión de PowerShell.
- No se programa nada de las fases 1-3 hasta terminar el port.
- Para portar skins: `herramientas_port\INSTRUCCIONES_ESTILOS.md` y `herramientas_port\CHULETA.md`. El código de c00lgui de cada skin ya está recortado en `herramientas_port\estilos_ps\` (sale de `extraer_estilos.ps1`).

## Reglas
- Responde al usuario en **español sencillo**. El usuario es gamer, no programador.
- GitHub: este repo es `josepablini777-cmd/ASSISTENTE-O-NS` (**privado**). El c00lgui antiguo está en `ASSISTENTE-O-NS-legacy` (público). **Haz push solo cuando el usuario lo pida.**
- c00lgui.ps1 es la **referencia**: hay que leerla y copiar cómo se comporta. **No la toques.**
- Haz las pruebas **fuera de la pantalla**: las ventanas van en X = -5000. No abras nunca ventanas en medio de la pantalla del usuario.
- Para solo los procesos que hayas arrancado tú.
- Privacidad: no pongas el correo ni datos personales del usuario en commits ni en peticiones a internet.
- Los archivos `.cs` van en UTF-8. `compilar.ps1` y los demás `.ps1` van en UTF-8 con BOM y CRLF.
- No instales el .NET SDK sin el permiso del usuario. Se compila con el Roslyn que trae Unity.

## Compilar y probar
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1                      # -> EXE.exe
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas\bin\X.exe -Extra pruebas\X.cs -Main Exe.Pruebas.X
```
- Compilador: `csc.dll` de Unity 2021.3.38f1 (Roslyn 3.9, **C# 9 como máximo**). Se ejecuta con su propio `dotnet.exe`.
- Las referencias son de **.NET Framework 4.7.1** y el programa corre en el 4.8.1 de Windows, así que no hay que instalar nada.
- Se puede usar WinForms, System.Drawing, WPF (MediaPlayer, MediaElement), System.Net.Http y System.Web.Extensions (`JavaScriptSerializer`).
- No hay NuGet. No hay `System.Text.Json`.
- Para probar, crea un `pruebas\Prueba<Cosa>.cs` con su propio `Main` y compílalo con su propio `-Salida`. Usa uno distinto por agente para que no choquen.
- `pruebas\PruebaPanel.cs` es el ejemplo: monta las 40 skins fuera de la pantalla y guarda capturas en `%TEMP%\exe_pruebas`.
- Los errores no fatales se guardan en `%TEMP%\exe_errores.txt` con `App.Log`.

## Estructura (`src\`)
| Carpeta / archivo | Qué hay |
|---|---|
| `Programa.cs` | `Main` e `Iniciar()`: DPI, ajustes, fuentes, skins y botones |
| `Nucleo\App.cs` | Estado global: `App.Raiz`, `App.Skins`, `App.Aj` (ajustes), `App.K` (escala), `App.Panel`, `App.Log`, `App.Azar` |
| `Nucleo\Datos.cs` | `Json`, ayudantes `D.*`, la clase `Skin` (envuelve el diccionario de la skin) y `Cargador` |
| `Nucleo\Ajustes.cs` | `ajustes.txt` y `botones.txt`, con el mismo formato que c00lgui |
| `Nucleo\Graficos.cs` | Clase `G`: fuentes (`Fnt` ya escalada, `FntP` para pintar), colores, imágenes, GIF, texto con contorno |
| `Nucleo\Sonidos.cs` | Sonidos de la skin |
| `Panel\VentanaPanel.cs` | Ventana principal: botones, páginas, menú de skins, personajes (`Actor`), texto a máquina, glitch, idle |
| `Panel\Estilo.cs` | Clase base de los estilos de skin y sus ganchos (hooks) |
| `Panel\VentanaAjustes.cs` | Ventana de ajustes (todavía es un stub) |
| `Estilos\*.cs` | Un archivo por skin portada: `[EstiloDe("nombre")] class X : Estilo` |
| `Herramientas\Comun.cs` | Lo que comparten las herramientas: `Herramientas`, `Tema`, `HBoton`, `Motor`, `Util`, `Gratis`, `Medio` |
| `Herramientas\Descargador.cs`, `Musica.cs`, `Taller.cs`, `Editor.cs` | Cada herramienta es una clase estática con `Mostrar(...)` y `CerrarTodo()` |

## Datos
- `datos\skins.json` se genera con `herramientas_port\exportar_skins.ps1`, que lee el c00lgui.ps1 actual. Contiene 40 skins y 7 grupos. Los colores van como "#AARRGGBB".
- `skins\`, `dialogos\`, `lore\` y `archivadas.txt` están copiados de c00lgui.
- `skin.txt`, `ajustes.txt` y `botones.txt` se crean al usar el programa. Haz copia de ellos antes de una prueba y déjalos como estaban después.

## Convenciones al portar
- Todo se diseña al **tamaño base** de c00lgui (los mismos píxeles) y se escala una sola vez:
  - Controles: `G.Escalar(control)`.
  - Fuentes de controles: `G.Fnt(...)`.
  - Al pintar con `g.ScaleTransform(App.K, App.K)`: fuentes con `G.FntP(...)`.
- Cada skin con comportamiento propio es un `Estilo` en `src\Estilos\`. Sobrescribe solo los ganchos que necesite (`PintarEscena`, `Tick`, `ClicActor`, `Idle`, `AlAbrirApp`...). Se registra sola por su atributo. `Hacker.cs` es el ejemplo.
- Herramientas:
  - Usa `Tema.TC` y `Tema.TCL` para el color de acento, `HBoton.Nuevo` para los botones y `Motor.Yt`, `Motor.Ff` y `Motor.Fp` para yt-dlp, ffmpeg y ffprobe.
  - Las rutas de `Motor` salen de `herramientas\`. La variable de entorno `EXE_MOTOR` cambia esa carpeta en las pruebas. Las herramientas de c00lgui están en `C:\Users\josea\repos\ASSISTENTE-O-NS\herramientas`.
  - Registra cada ventana con `Herramientas.Registrar`.
  - Para que el personaje hable, usa `App.Panel.Decir(...)`.
- Nombres que no se pueden usar:
  - La ventana principal se llama `VentanaPanel`, no `Panel`, para no chocar con WinForms.
  - El gancho para abrir una app es `AlAbrirApp`, no `App`.
- Espacio de nombres: `Exe`. Las pruebas van en `Exe.Pruebas`.

## Estado
- Hecho (todo con su prueba en `pruebas\`, 0 errores internos):
  - Núcleo, panel, menú de skins y los estilos de las 40 skins (`src\Estilos\`).
  - Aviso de epilepsia → logo JOSEPABLINI CORPORATION → vídeo "Wake the fuck up, samurai" con el logo c00lgui "AHORA EN C#" (sustituye a la animación de la inactividad de c00lgui) → intro de la skin (`Panel\Aviso.cs`, `Logo.cs`, `Intro.cs`). En modo seguro o sin intros solo saluda.
  - Las intros de las 40 skins (`Intro(msg)` en cada estilo; compartidas en `Estilos\Compartido\Intros.cs`).
  - Discusiones con invitados (`Panel\Discusion.cs`).
  - Guía del panda, Ajustes, skins archivadas, editor de botones y tutorial (`Panel\Guia.cs`, `VentanaAjustes.cs`, `Archivadas.cs`, `EditorBotones.cs`, `Tutorial.cs`).
  - "Algo se ha roto": el personaje comenta los fallos internos (`Panel\Roto.cs`, gancho `Estilo.AlRomperse`).
  - Las 4 herramientas: descargador (con Spotify), música (AUTOMIX), taller (IA para quitar fondos) y editor multipista.
- Sin probar todavía:
  - Todo el sonido (las pruebas van con el sonido apagado).
  - Instalar el motor desde GitHub y las instalaciones de IA.
  - Arrastrar el panel con un invitado al lado; el botón "Probar" del editor de botones.
- Ojo: "Abrir al encender" crea `c00lgui.lnk` en Inicio apuntando al EXE; si ya existe el de c00lgui no lo toca (igual que c00lgui).
- Falta (fase 0 de FUTURO.md): separar `skins.json` en una carpeta por skin, lista central de acciones, limpiar los `catch {}` vacíos, medir la RAM.
