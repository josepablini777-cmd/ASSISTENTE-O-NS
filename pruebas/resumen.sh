# resumen.sh <carpeta nueva> : el resumen de la partida, 2 partes a la vez (1 min y medio): m = detector y montaje, p = una partida de mentira
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaResumen.exe -Extra pruebas/PruebaResumen.cs -Main Exe.Pruebas.PruebaResumen | grep -E " error |FALLO" && exit 1
M="${EXE_MOTOR:-$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")}"
for x in ${PARTES:-m p}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaResumen.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_CLIP_PARTE=$x EXE_CLIP_DIR="$w\\clips" EXE_LUCES_PRUEBA=1 EXE_VOZ_PRUEBA=1 EXE_UNICO=res$x timeout 200 ./PruebaResumen.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat salida.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
