# hablar.sh <carpeta nueva> : compila PruebaHablar y pasa a la vez "a" (sin IA) y "m" (IA de verdad). PARTES="n" = el motor. PARTES="p" = leer cómo habla cada uno (EXE_HAB_SKINS=a,b).
# EXE_IA_DIR = carpeta con motor\ y el modelo (si no, la de la copia de Descargas). Solo UNA parte con IA a la vez: el modelo grande llena la gráfica.
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaHablar.exe -Extra pruebas/PruebaHablar.cs -Main Exe.Pruebas.PruebaHablar | grep -E " error |FALLO" && exit 1
H=~/Downloads/ASSISTENTE-O-NS/herramientas; I="${EXE_IA_DIR:-$(cygpath -w "$H/charla")}"; M="${EXE_MOTOR:-$(cygpath -w "$H")}"
# seguro: sin el modelo ya puesto, una prueba podría ponerse a instalarlo en la carpeta del usuario
case " ${PARTES:-a} " in *" m "*|*" n "*|*" p "*|*" o "*|*" k "*|*" c "*) ls "$(cygpath -u "$I")"/*.gguf >/dev/null 2>&1 || { echo "FALLO: no está el modelo en $I"; exit 1; };; esac
for x in ${PARTES:-a m}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaHablar.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_IA_DIR="$I" EXE_MOTOR="$M" EXE_HAB_PARTE=$x EXE_UNICO=hab$x EXE_VOZ_PRUEBA=1 timeout 150 ./PruebaHablar.exe; echo "== $x: salida $?"; cat tmp/exe_pruebas/hablar/*.txt
  [ $x = n ] && { sleep 1; tasklist | grep -i llama-server && echo "FALLO: queda el motor vivo" || echo "OK    si c00lgui muere de golpe, el motor también"; }
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
