# luces.sh <carpeta nueva> : las luces LED con aparatos y un OpenRGB de mentira: no toca ninguna luz (2 partes a la vez, medio minuto, sin internet). PARTES=r: qué encuentra en este PC, solo mirar. ICUE_FALSO=carpeta con la dll de icue_falso.sh: prueba también lo de iCUE
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
[ -n "$YA" ] || { powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaLuces.exe -Extra pruebas/PruebaLuces.cs -Main Exe.Pruebas.PruebaLuces | grep -E " error |FALLO" && exit 1; }
for x in ${PARTES:-a b}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaLuces.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_LUCES_PRUEBA=$([ $x = r ] || echo 1) ICUE_FALSO="${ICUE_FALSO:-}" EXE_LUCES_PARTE=$x EXE_UNICO=luz$x EXE_VOZ_PRUEBA=1 timeout 80 ./PruebaLuces.exe; echo "== $x: salida $?"; cat tmp/luces.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
