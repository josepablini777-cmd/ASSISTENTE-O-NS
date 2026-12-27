# estilos.sh <carpeta nueva> : las skins de PruebaEstilosD, E y F, una por carpeta y a la vez. PARTES="D:Kevin F:Silix" (letra:principio del nombre; _ = espacio). Fotos en <carpeta>/<parte>/tmp
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
P=${PARTES:-D:Kevin D:Gran D:Kennyoung D:Enfosi D:Nanachi E:Soft E:Evil}
for f in $(echo $P | tr ' ' '\n' | cut -d: -f1 | sort -u); do powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaEstilos$f.exe -Extra pruebas/PruebaEstilos$f.cs -Main Exe.Pruebas.PruebaEstilos$f | grep -E " error |FALLO" && exit 1; done
for x in $P; do (
  f=${x%%:*}; n=${x#*:}; d="$D/$f$n"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaEstilos$f.exe *.dll icono.ico "$d/"; : > "$d/archivadas.txt"
  for c in skins datos dialogos lore editor traductor oficina; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_LAB_DIR="$w\\lab" EXE_VOZ_PRUEBA=1 EXE_EST="${n//_/ }" EXE_UNICO=est$f$n timeout ${SEG:-75} ./PruebaEstilos$f.exe; echo "== $x: salida $? $(cat tmp/exe_pruebas$f/*.txt | grep -aE 'FALLOS EN|errores internos|INTERNOS' | tr '\n' ' ')"; cat tmp/exe_pruebas$f/*.txt | grep -aA3 'ERROR'
  for c in skins datos dialogos lore editor traductor oficina; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
