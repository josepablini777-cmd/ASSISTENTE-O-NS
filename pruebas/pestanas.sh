# pestanas.sh <carpeta nueva> : la disposición del panel, 3 partes a la vez en carpetas aisladas (medio minuto). PARTES="a b c o n" (n = quien lo abre por primera vez)
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaPestanas.exe -Extra pruebas/PruebaPestanas.cs -Main Exe.Pruebas.PruebaPestanas | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-a b c o n}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaPestanas.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" LOCALAPPDATA="$w" EXE_DIS_RAIZ="$w" EXE_PES=$x timeout 90 ./PruebaPestanas.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/pestanas/resultado.txt; [ -f tmp/exe_errores.txt ] && head -20 tmp/exe_errores.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
