# tres.sh <carpeta nueva> : ruleta, Windows sin anuncios y traductor, a la vez en carpetas aisladas (1 min). PARTES="r l w t i f". MODELOS = carpeta con los modelos ya bajados (para t); i baja 42 MB
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaTres.exe -Extra pruebas/PruebaTres.cs -Main Exe.Pruebas.PruebaTres | grep -E " error |FALLO" && exit 1
M="$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")"
for x in ${PARTES:-r l w t i f}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaTres.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor traductor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  T="$(cygpath -w "$d/tmp")\\modelos"; [ $x = t ] && [ -n "$MODELOS" ] && T="$(cygpath -w "$MODELOS")"
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_TRA_DIR="$T" EXE_WIN_REG="Software\\c00lgui_prueba_$x" EXE_WIN_DIR="$w\\win" EXE_TRES_PARTE=$x EXE_UNICO=tres$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaTres.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/tres/resultado.txt
  for c in skins datos dialogos lore editor traductor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
