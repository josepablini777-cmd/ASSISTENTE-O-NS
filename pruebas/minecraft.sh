# minecraft.sh <carpeta nueva> : el servidor de Minecraft, en carpetas aisladas y a la vez. PARTES="a s v x z" (sin parar, 1 min); con internet: i g j m k (instalan de verdad, unos cientos de MB, 1-3 min)
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -Command "& ./compilar.ps1 -Salida pruebas/bin/PruebaMinecraft.exe -Extra pruebas/PruebaMinecraft.cs,pruebas/PruebaMinecraftMas.cs,pruebas/PruebaMinecraftJuegos.cs -Main Exe.Pruebas.PruebaMinecraft" | grep -E " error |FALLO" && exit 1
J="$(ls -d "/c/Program Files/Eclipse Adoptium/"jdk*/bin 2>/dev/null | head -1)"; mkdir -p "$D/falso"
"$J/javac" --release 8 -encoding UTF-8 -d "$(cygpath -m "$D/falso")" pruebas/minecraft/Falso.java 2>&1 | grep -i error; "$J/jar" cfe "$(cygpath -m "$D/falso.jar")" Falso -C "$(cygpath -m "$D/falso")" .
for x in ${PARTES:-a s v x z}; do (   # y = plugins y mods de un clic; t = TAB para cada tipo; u = Fabric con TAB y w = de normal a Paper, de verdad (internet)
  d="$D/$x"; mkdir -p "$d/tmp/mc"; cp pruebas/bin/PruebaMinecraft.exe *.dll icono.ico archivadas.txt "$d/"; cp "$D/falso.jar" "$d/tmp/mc/"
  for c in skins datos dialogos lore editor traductor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MC_DIR="$w\\mc" EXE_MC_LOCAL=1 EXE_MOTOR="$w\\motor" EXE_CLIP_DIR="$w\\clips" EXE_DIS_RAIZ="$w\\disco" EXE_YT_DIR="$w\\yt" EXE_YT_MUDO=1 EXE_YT_PRUEBA=1 EXE_DNS_SIMULAR=1 EXE_SENTADO_PRUEBA=1 EXE_MCP=$x EXE_UNICO=mc$x EXE_VOZ_PRUEBA=1 timeout ${SEG:-110} ./PruebaMinecraft.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/minecraft/resultado.txt
  for c in skins datos dialogos lore editor traductor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
# los ajustes de TAB, leídos con el lector que lleva TAB dentro
[ -d "$D/t/tmp/mc/tab" ] && { "$J/javac" --release 8 -encoding UTF-8 -d "$(cygpath -m "$D/falso")" pruebas/minecraft/LeeYml.java 2>&1 | grep -i error; for t in "$D"/t/tmp/mc/tab/*/; do [ -f "$t/tab.jar" ] && echo "LeeYml $(basename "$t"): $("$J/java" -cp "$(cygpath -w "$t/tab.jar");$(cygpath -w "$D/falso")" LeeYml "$(cygpath -w "$t/config.yml")" 2>&1 | head -3)"; done; }
