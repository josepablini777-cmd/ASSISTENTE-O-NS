# disco.sh <carpeta nueva> : compila PruebaDisco y pasa sus partes a la vez en carpetas aisladas (1 min). PARTES="a f r"
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaDisco.exe -Extra pruebas/PruebaDisco.cs -Main Exe.Pruebas.PruebaDisco | grep -E " error |FALLO" && exit 1
M="${EXE_MOTOR:-$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")}"
for x in ${PARTES:-a f r}; do (
  d="$D/${x/\//_}"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaDisco.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_DISCO_FALSO="$(cygpath -w "$(dirname "$d")/falso_$x")" EXE_LAB_DIR="$w\\lab" EXE_DISCO_PARTE=$x EXE_UNICO=disco$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaDisco.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/disco/resultado.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
