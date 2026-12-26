# oficina.sh <carpeta nueva> : Documentos, Hojas y Calculadora, a la vez en carpetas aisladas (1 min). PARTES="d1 d2 ...". Archivos de muestra hechos con Office de verdad: MUESTRAS=<carpeta con word.docx, excel.xlsx, foto.png>
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }; M=${MUESTRAS:-$R/pruebas/oficina}
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaOficina.exe -Extra pruebas/PruebaOficina.cs -Main Exe.Pruebas.PruebaOficina | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-$(ls pruebas/oficina/*.js | xargs -n1 basename | sed 's/.js//')}; do (
  d="$D/$x"; mkdir -p "$d/tmp" "$d/f"; cp pruebas/bin/PruebaOficina.exe *.dll icono.ico archivadas.txt "$d/"; cp "$M"/*.docx "$M"/*.xlsx "$M"/*.pptx "$M"/*.png "$d/f/" 2>/dev/null
  for c in skins datos dialogos lore oficina; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_LAB_DIR="$w\\datos" EXE_OFI_DIR="$(cygpath -w "$d/f")" EXE_OFI_GUION="$(cygpath -w "$R/pruebas/oficina")" EXE_OFI_PARTE=$x EXE_UNICO=ofi$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaOficina.exe > salida.txt 2>&1; echo "== $x: salida $? $(cat salida.txt)"; grep -v '^OK' tmp/resultado.txt; [ -n "$VER" ] && grep '^OK' tmp/resultado.txt
  for c in skins datos dialogos lore oficina; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
