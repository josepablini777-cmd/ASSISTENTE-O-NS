# letras.sh <carpeta nueva> : compila PruebaLetras y pasa sus partes a la vez en carpetas aisladas (1 min). PARTES="v 0/4 1/4 2/4 3/4"
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaLetras.exe -Extra pruebas/PruebaLetras.cs -Main Exe.Pruebas.PruebaLetras | grep -E " error |FALLO" && exit 1
M="${EXE_MOTOR:-$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")}"
for x in ${PARTES:-v 0/4 1/4 2/4 3/4}; do (
  d="$D/${x/\//_}"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaLetras.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_DIS_RAIZ="$w" EXE_LETRAS_PARTE=$x timeout 100 ./PruebaLetras.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/letras/resultado.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
