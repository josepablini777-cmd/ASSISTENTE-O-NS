# Porting the arrival intros to EXE: instructions for each agent

Goal: when you arrive at a skin, its full-screen intro plays EXACTLY as in c00lgui (`Transicion-*`). That covers timing, drawing, sounds and music, the SALTAR button and the final greeting. Port it faithfully.

## Token budget: stay lean
- Read ONLY these:
  - `herramientas_port\CHULETA.md`: the PS → EXE mapping.
  - `herramientas_port\intros_ps\<style>.txt`: the intro's PS code, already extracted.
  - `herramientas_port\intros_ps\_compartidas.txt`: only if your extract lists shared intro functions.
  - Your style's EXE file `src\Estilos\<Name>.cs`: the intro goes INTO this class.
  - `src\Panel\Intro.cs`: the intro base, about 130 lines.
- Do NOT read `c00lgui.ps1` whole. If something is missing, read only that function, by line range.
- Screenshots: 3 per intro (start, middle, near the end), half size. Grab them from `p.IOv` with `DrawToBitmap` on the overlay itself.

## How intros work in EXE (already built)
- **Starting an intro:** `Estilo.Llegar(prev)` (the default) calls your override `public override bool Intro(string msg)`. It does this only when `App.Aj.Intros` is on and safe mode (`App.Aj.Epilepsia`) is off. Build the intro there and return true; return false to just greet.
- **Styles that already override `Llegar`:** keep their non-intro behaviour (SeaDrive, StaticMiku, Pintor, Teto, Niebla, Hacker). Make sure that, with intros on and safe mode off, the intro plays as in PS.
- **PS → EXE mapping:**
  - `Intro-Overlay $total $pintar $alTick $final` → `P.IntroOverlay(total, (g, W, H, paso) => ..., (ov, paso) => ..., msg)`. `g` is already scaled, so draw at base pixels. One step is 45 ms.
  - `$script:iPaso` → `P.IPaso`; `$script:iOv` → `P.IOv`.
  - `$script:iDespues` → `P.IDespues`; `$script:iRecursos` → `P.IRecursos` (disposed at the end).
  - `$script:reproductores` (intro sounds stopped by SALTAR) → `P.IReproductores`.
- **SALTAR:** pressing it calls `P.SaltarIntro()`, which first calls your `AlSaltarIntro()` override. Put the PS `Saltar-Intro` special cases there (`*Saltar` flags, stopping intro music).
- **Intros skipped with a click** (for example Guillotina's): set `P.IClic = () => P.SaltarIntro();`. The window can be dragged during intros; a plain click goes to `IClic`.
- **Audio:**
  - Open intro sounds with `System.Windows.Media.MediaPlayer`.
  - Add each player to `P.IReproductores` and `P.IRecursos` (wrap it if needed).
  - Respect `App.Aj.Sonido` (no sound when it is off) and the volume from settings, as the PS does.
  - Never play while `Musica.Sonando`, if the PS checks `$script:musSonando`.
- **Image and audio sync:** when the PS syncs to audio time (Stopwatch / player position), do the same.
- **Shared intro functions** go in `src\Estilos\Compartido\Intros.cs`. Check whether it exists right before creating it, because other agents add to it in parallel. Add your functions with small `Edit`s and never rewrite the file.
- **Overlays that aren't arrival intros** (for example Kalo's VICTORY screen, which in PS uses `Intro-Overlay`): move them to `P.IntroOverlay` too, so they are full screen as in c00lgui.

## Rules
- Only edit your own style files, `src\Estilos\Compartido\Intros.cs`, and your test file.
- If you truly need a change in `src\Panel\Intro.cs`, `Estilo.cs` or `VentanaPanel.cs`, keep it tiny, re-read the file first, and report it.
- **Build:** `powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas\bin\PruebaIntros<L>.exe -Extra pruebas\PruebaIntros<L>.cs -Main Exe.Pruebas.PruebaIntros<L>`, run from `C:\Users\josea\repos\EXE`. If a file you don't own fails to compile, another agent is mid-edit: wait and retry.
- **Test file:** `pruebas\PruebaIntros<L>.cs`, modelled on `pruebas\PruebaIntro.cs`.
  - The panel goes at X=-5000. Close the epilepsy notice. Set `App.Aj.Sonido = false`, and `App.Aj.Intros = true`, `App.Aj.Epilepsia = false`.
  - For each skin: `p.AplicarSkin(name)`, wait for the whole intro (check `p.IntroActiva`), and take screenshots along the way.
  - Then test SALTAR on a second run.
  - Log exceptions. 0 internal errors are required.
- **Shared files:** back up and restore `skin.txt` and `ajustes.txt`.
- **Rules:** only kill your own processes. No git, no installs.

## Report (English, short)
For each intro, say:
- what is ported;
- what differs, and why;
- the screenshot paths.

Then list every change outside your own files.
