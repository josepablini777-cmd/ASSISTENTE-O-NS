# noche.sh <carpeta nueva> : las herramientas del 27/12/2026, a la vez y en carpetas aisladas. PARTES="fps ..." (cada parte, la clave de la herramienta)
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
if [ -z "$SINC" ]; then powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaNoche.exe -Extra pruebas/PruebaNoche.cs,pruebas/PruebaNoche2.cs -Main Exe.Pruebas.PruebaNoche | grep -E " error |FALLO" && exit 1; fi
for x in ${PARTES:-fps}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; [ -n "$MOTORES" ] && mkdir -p "$d/tmp/lab" && cp -r "$MOTORES/." "$d/tmp/lab/"; cp pruebas/bin/PruebaNoche.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor traductor oficina; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" > /dev/null; done
  cd "$d" || exit; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_LAB_DIR="$w\\lab" EXE_MC_DIR="$w\\mc" EXE_CLIP_DIR="$w\\clips" EXE_DIS_RAIZ="$w\\disco" EXE_YT_DIR="$w\\yt" EXE_MAN_LOCAL=1 EXE_MOV_LOCAL=1 EXE_YT_MUDO=1 EXE_YT_PRUEBA=1 EXE_VOZ_PRUEBA=1 EXE_LET_DIR="$w\\let" EXE_PDF_JS="$(cygpath -w "$R/pruebas/pdf_prueba.js")" EXE_NOC=$x EXE_UNICO=noc$x timeout ${SEG:-60} ./PruebaNoche.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/noche/resultado.txt
  for c in skins datos dialogos lore editor traductor oficina; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
