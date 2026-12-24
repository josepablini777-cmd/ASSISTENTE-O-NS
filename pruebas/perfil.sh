# perfil.sh <carpeta nueva> : el perfil de Discord con un Discord de mentira (2 partes a la vez, 1 min, sin internet, no toca el de verdad). a = lo que se manda, b = Ajustes y número malo
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaPerfil.exe -Extra pruebas/PruebaPerfil.cs -Main Exe.Pruebas.PruebaPerfil | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-a b}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaPerfil.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor traductor; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_PERFIL_PARTE=$x EXE_LET_DIR="$w\\letras" EXE_UNICO=perfil$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaPerfil.exe; echo "== $x: salida $?"; cat tmp/perfil.txt
  for c in skins datos dialogos lore editor traductor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
