# Cheat sheet: c00lgui.ps1 → EXE (C#)

This is all you need from EXE. Don't read the EXE source files unless something here is missing.
Everything is in namespace `Exe`. Inside an `Estilo`, `P` is the panel and `K` is the current skin.

## Where each PS `switch ($k.Estilo)` branch goes in your Estilo class

| PS branch (the header in estilos_ps\<style>.txt says which) | EXE hook to override |
|---|---|
| `$form.Add_Paint` (top level) + `Fondo-Escena` + `Pintar-Burbuja` | `PintarEscena(Graphics g, int W, int H)`. `g` is already scaled by `App.K`, so draw at base pixels. The default is `P.PintarGenerico(g, W, H)`, which draws FondoImg at (400,34,W-404,H-38), then actors, the generic bubble and flotantes, then the line at y=52. To reproduce it in your own order, call the pieces: `P.PintarActores(g)`, `P.PintarBurbujaGenerica(g)`, `P.PintarFlotantes(g)`. The panel draws the border itself afterwards (`BordePanel` = width). |
| `Pintar-Boton` | `bool PintarBoton(Graphics g, Button b, bool hover)`. Return true if you painted it all. `b.Tag` is the `BotonDef` of grid app buttons (null for the top bar, the pager and the skins menu). For PS `$enBarra` (top-bar button) use **`EnBarra(b)`**, never `b.Tag == null`. |
| `Clic-Actor` | `ClicActor(string id)` |
| `Lanzar` (opening an app button) | `AlAbrirApp(BotonDef b, string linea)`. `linea` is the phrase about to be said. Also `AbreWeb(b)`, `NoEncontrada(b)`, and `DecirHerramienta(linea)`, which returns true if you said it yourself. |
| `Efecto-Entrada` / arriving at the skin | `Llegar(string prevSkin)`. Default: `Decir(P.MensajeEntrada(prev))`. |
| `Construir-UI` parts for this skin | `Entrar()` runs after the controls are built. `Salir()` runs when leaving the skin: stop and dispose everything you own. |
| `$ambTimer` (50 ms) / `$actTimer` (40 ms) per-skin work | `Tick(int dt)` is called every 40 ms with dt in ms. Call `Invalidar()` / `P.InvalidarEscena()` when something changes. |
| Idle event (`Idle-Tick` switch) | `Idle(int r)`, where r is 0..99. It is only called when the panel is not busy. |
| Mouse down on the scene (HUD buttons, minigames) | `bool RatonAbajo(PointF p, MouseButtons b)`. p is in base coordinates. Return true if handled. `Pulsable(p)` → shows the hand cursor. |
| `Ag-Cara-Decir`, the mouth while talking, etc. (called from `Decir`) | `AlDecir(string texto, string cara)` |
| Window moved | `AlMover()` |
| `$k.TextoHover` | `TextoHover` (bool property) |

`Abrir-Invitado` and `Pintar-Invitado` (guests / discussions) are out of scope; skip those branches. The full-screen intros (`Intro-Overlay`, `Saltar-Intro`, `*-Intro-*`) are out of scope too, unless the skin's normal panel needs a piece of them.

## PS function / variable → EXE
| PS | EXE |
|---|---|
| `$script:skin` / `$k` | `K`, of class `Skin`: `K.Fondo`, `K.Borde`, `K.Titulo`, `K.BtnFondo`… or any field with `K["Campo"]`, `K.S("x")`, `K.N("x")`, `K.I("x")`, `K.B("x")`, `K.Col("x", def)`, `K.R("x")` (Rectangle), `K.L("x")` (list), `K.Dic("x")`, `K.Tiene("x")` |
| `$script:skinNombre` | `P.SkinNombre` |
| `$form` | `P` (a Form: `P.Width`, `P.ClientSize`, `P.Location`, `P.Controls`…) |
| `$script:K` | `App.K` |
| `$script:aj.X` | `App.Aj.X` (for example `App.Aj.Epilepsia` = safe mode: no flashes or shaking) |
| `C r g b` / `ARGB a r g b` | `G.C(r,g,b)` / `G.C(a,r,g,b)` |
| `Fnt` / `FntP` / `Familia` | `G.Fnt(fam, pt, style)` for controls (already scaled) / `G.FntP(...)` for painting / `G.Familia(n)` |
| `Cargar-Img 'rel'` | `G.Img("rel")`. Load once and keep it in a field; dispose it in `Salir()`. |
| `Ruta` | `App.Ruta(rel)` |
| `Azar @(...)` / `Get-Random` | `Azar(list)` / `App.Rnd.Next(...)` |
| `Ocupado` | `P.Ocupado` |
| `Decir t` / `Decir-Fijo t` | `Decir(t)` / `DecirFijo(t)`. The skin's phrases are in `K.Frases`, `K.Idle`, `K.Clic`, `K.PorApp(b)`, `K.Hola`, `K.Yo`. |
| `Cara clave ms` | `Cara(clave, ms)` |
| `Sonido clave` / `Sonido-De skin clave` | `Sonido(clave)` / `Sonidos.De(skin, clave)`. `Sonidos.Archivo(rel, mezclar)` plays a file. |
| `Actor-Pose id pose ms` / `Actor-Golpe id` | `P.ActorPose(id, pose, ms)` / `P.ActorGolpe(id)` |
| `$script:actores['X']` | `P.Actores["X"]` (`Actor`: `Rect`, `Pose`, `Base`, `Frame`, `Visible`, `Alfa`, `OX`, `OY`, `Flash`, `Temblor`, `Dash`, `Salto`, `Baila`, `Respira`, `Llenar`, `Pixel`, `Imgs`, `Tiras`, `Info`). `P.ActorIds` gives the order. |
| `Flotante txt x y col tam fuente` | `P.NuevoFlotante(txt, x, y, col, tam, fuente)` |
| `Invalidar-Escena` | `P.InvalidarEscena()` |
| `Glitch` (hacker effect) | `P.Glitch(ticks, texto, despues)` |
| `Sacudir $form n` | No helper exists yet. Move `P.Location` for a few ticks yourself, and skip it if `App.Aj.Epilepsia` is on. |
| `Doble-Buffer` | `G.DobleBuffer(control)` |
| `Ruta-Redonda` | `G.RutaRedonda(x,y,w,h,r)` |
| `Texto-Contorno` | `G.TextoContorno(g, txt, fuente, tam, x, y, color, grosor, alfa)` |
| `Texto-Color` / `Ancho-Texto` | `G.TextoColor(g, txt, fuente, tam, x, y, relleno, borde, grosor)` / `G.AnchoTexto(txt, fuente, tam)` |
| `Degradado` | `G.Degradado(g, x, y, w, h, c1, c2, ang)` |
| `Imagen-Cubrir` | `G.ImagenCubrir(g, imgOrRel, x, y, w, h, ax, ay)` |
| `Dibujar-Cubriendo` | `G.DibujarCubriendo(g, img, W, H, z, fx, fy)`, which returns `(S, X, Y)` |
| `Gif-Info` / `Gif-Frame` | `G.GifInfo(img)` → `(n, del[])` / `G.GifFrame(img, info, ms)` |
| `Yt-Pastilla` | `G.YtPastilla(g, x, y, w, h, fondo, texto, colTexto, tam)` |
| `Pc-Usuario` | `Estilo.PcUsuario` |
| `App.Ahora` | `Environment.TickCount` |
| `Sk.Burbuja` rect, the status text | `K.Burbuja` / `P.Status.Text` (the text currently being typed) |
| `$script:transicion` | `P.Transicion` (set it to true while your own overlay or animation blocks the panel) |
| Data tables in skins.json (EnfosiTipos, SxSerif…) | `App.DatosExtra["Name"]`. These are JSON objects: `Dictionary<string,object>` and `object[]`. Use the `D.*` helpers. |

## Shared helpers created by style agents
Put them in `src\Estilos\Compartido\<Name>.cs`. Before writing one, check whether it already exists there.
- `Sacudidor.Sacudir(n)` / `Sacudidor.Parar()`: PS `Sacudir $form n`. It already respects safe mode. Use it instead of writing your own.

## Lessons from the first batch
- **State that survives a skin switch** (HP, counters, hunger, bullets…): c00lgui kept it in `$script:` variables when you changed skin and came back. Keep that state in **`static` fields** of your style class, and don't reset it in `Entrar()`/`Llegar()` unless the PS code does.
- **Text rendering:** EXE uses the same rendering as PowerShell (`SetCompatibleTextRenderingDefault(true)`), so text wraps and measures as in c00lgui. Don't work around it.
- **Arrival intros (`Intro-Overlay`):** out of scope. Just say the arrival greeting, as the default `Llegar` does.
