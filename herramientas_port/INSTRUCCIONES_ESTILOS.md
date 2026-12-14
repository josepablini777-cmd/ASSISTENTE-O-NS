# Porting skin styles to EXE: instructions for each agent

Goal: each skin in EXE looks and behaves EXACTLY like in c00lgui. That covers colours, header bar, frames, HUD, minigames, clicks, idle events, sounds and safe mode. Port the original code faithfully. Don't reinterpret it.

## Token budget: stay lean
- Read ONLY these files:
  - `herramientas_port\CHULETA.md`: the PS → EXE mapping.
  - `src\Estilos\Hacker.cs`: a minimal example.
  - `herramientas_port\estilos_ps\<style>.txt` for each of your styles: all of that style's PS code, already extracted.
- Do NOT read `c00lgui.ps1` whole, and do not grep it broadly. If the extract is missing a function, read only that function, by line range.
- Do NOT read `VentanaPanel.cs` or other EXE sources, unless CHULETA lacks something you need. Then grep for that one symbol.
- Write each style file in one go, then fix compile errors. Avoid rewriting whole files repeatedly.
- Screenshots:
  - One per skin, at rest, plus one per minigame or overlay. Nothing more.
  - Save them at half size: `new Bitmap(bmp, bmp.Width/2, bmp.Height/2)`.
  - Compare each with the c00lgui reference `%TEMP%\c00lgui_diagnostico\skin_NN.png` (N = line N+1 of `vivo.txt` in that folder).

## What you produce
- **One file per style:** `src\Estilos\<Name>.cs` containing `[EstiloDe("<style>")] public class <Name> : Estilo`. Put all of that skin's state, timers, images and painting in it. Dispose everything in `Salir()`.
- **Shared helpers:** these go in `src\Estilos\Compartido\`; see CHULETA.
- **Missing hooks:** if a hook you need doesn't exist, add it to `src\Panel\Estilo.cs` and call it from `src\Panel\VentanaPanel.cs`. Rules:
  - Make tiny `Edit`s only, and re-read just before editing.
  - Never change existing behaviour.
  - List every such change in your report.
- **Do not touch** other styles, `src\Herramientas\*`, `Programa.cs`, `Datos.cs`, or `compilar.ps1`.
- **Out of scope:** guests/discussions and the full-screen intros.

## Build and test (off-screen only)
- **Build:**
  ```
  powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas\bin\PruebaEstilos<L>.exe -Extra pruebas\PruebaEstilos<L>.cs -Main Exe.Pruebas.PruebaEstilos<L>
  ```
  Run it from `C:\Users\josea\repos\EXE`. If the build fails in a file that isn't yours, another agent is mid-edit: wait and retry.
- **Test file:** `pruebas\PruebaEstilos<L>.cs`, modelled on `pruebas\PruebaPanel.cs` (read only its first 60 lines).
  - Put the panel at X=-5000 and never on screen.
  - Close the epilepsy notice with `p.CerrarAviso()`.
  - Set `App.Aj.Sonido = false`.
  - To switch skin, call `p.AplicarSkin(name)`.
  - Click every actor, trigger the idle event and the minigame, and open one app button.
  - Log every exception.
- **Shared files:** `skin.txt` / `ajustes.txt` in the repo root are shared. Back them up and restore them, or delete them if they didn't exist before.
- **Rules:** only kill processes you started. No git, no installs.

## Report (English, short)
For each skin, say:
- what is ported;
- what differs or is missing, and why;
- the screenshot paths.

Then list every change you made outside your own files.
