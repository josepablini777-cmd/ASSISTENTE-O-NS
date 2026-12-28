# lab.sh <carpeta nueva> : lo del 26/12/2026 (buscador, avisos, portapapeles, recortes, notas, rutinas...), a la vez en carpetas aisladas (1 min). PARTES="c b p a n v r". z = la version normal, sin lo que no eligio
TRA=${TRA:-C:\\Users\\josea\\Downloads\\ASSISTENTE-O-NS\\herramientas\\traductor}
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaLab.exe -Extra pruebas/PruebaLab.cs -Main Exe.Pruebas.PruebaLab | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-c b p a n v r x l k q u o h e s w z}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaLab.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor traductor oficina; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_LAB_DIR="$w\\datos" EXE_LAB_NET=1 EXE_CLIP_DIR="$( [ $x = r ] || echo "$w\\clips")" EXE_DIS_RAIZ="$( [ $x = r ] || echo "$w\\disco")" EXE_LET_DIR="$w\\letras" EXE_YT_DIR="$w\\yt" EXE_TRA_PRUEBA=1 EXE_TRA_DIR="$TRA" EXE_SENTADO_PRUEBA=1 EXE_LAB_TODO="$( [ $x = z ] || echo 1)" EXE_LAB_PARTE=$x EXE_UNICO=lab$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaLab.exe > salida.txt 2>&1; echo "== $x: salida $?"; grep -v '^OK' tmp/resultado.txt; [ -n "$VER" ] && grep '^OK' tmp/resultado.txt; cat salida.txt
  for c in skins datos dialogos lore editor traductor oficina; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
