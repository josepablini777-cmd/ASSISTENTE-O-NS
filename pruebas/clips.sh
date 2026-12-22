# clips.sh <carpeta nueva> : compila PruebaClips y pasa sus partes a la vez en carpetas aisladas (1 min y pico). PARTES="v j"
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaClips.exe -Extra pruebas/PruebaClips.cs -Main Exe.Pruebas.PruebaClips | grep -E " error |FALLO" && exit 1
M="${EXE_MOTOR:-$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")}"
for x in ${PARTES:-v j}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaClips.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_CLIP_PARTE=$x timeout 200 ./PruebaClips.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat salida.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
