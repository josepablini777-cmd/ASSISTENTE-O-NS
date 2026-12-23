# fotos.sh <carpeta nueva> : compila PruebaFotosNuevas y pasa sus partes a la vez en carpetas aisladas (1 min). PARTES="n 0/3 1/3 2/3 h" (h = hablar, usa la IA)
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaFotosNuevas.exe -Extra pruebas/PruebaFotosNuevas.cs -Main Exe.Pruebas.PruebaFotosNuevas | grep -E " error |FALLO" && exit 1
M="${EXE_MOTOR:-$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")}"
for x in ${PARTES:-n 0/3 1/3 2/3}; do (
  d="$D/${x/\//_}"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaFotosNuevas.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_IA_DIR="${EXE_IA_DIR:-$(cygpath -w ~/Downloads/ASSISTENTE-O-NS/herramientas/charla)}" EXE_MOTOR="$M" EXE_FOTOS_PARTE=$x timeout 100 ./PruebaFotosNuevas.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/fotosn/resultado.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
