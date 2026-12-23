# seadrive.sh <carpeta nueva> : la página HowTo, obedecer, el nombre y los dibujos.
# Con IA (una cada vez): PARTES=o (órdenes), PARTES=m (página con fotos), PARTES=u (ánimo), PARTES=k (fallos de la charla del usuario), PARTES=c (50 frases para LEER en charlas.txt). Sin IA: a y (y = YouTube Music de verdad, muda).
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
[ -n "$YA" ] || { powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaSeaDrive.exe -Extra pruebas/PruebaSeaDrive.cs -Main Exe.Pruebas.PruebaSeaDrive | grep -E " error |FALLO" && exit 1; }
H=~/Downloads/ASSISTENTE-O-NS/herramientas; I="${EXE_IA_DIR:-$(cygpath -w "$H/charla")}"; M="${EXE_MOTOR:-$(cygpath -w "$H")}"
# seguro: sin el modelo ya puesto, una prueba podría ponerse a instalarlo en la carpeta del usuario
case " ${PARTES:-a} " in *" m "*|*" n "*|*" p "*|*" o "*|*" k "*|*" u "*|*" c "*) ls "$(cygpath -u "$I")"/*.gguf >/dev/null 2>&1 || { echo "FALLO: no está el modelo en $I"; exit 1; };; esac
for x in ${PARTES:-a y}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaSeaDrive.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_IA_DIR="$I" EXE_MOTOR="$M" EXE_HAB_PARTE=$x EXE_UNICO=sea$x EXE_VOZ_PRUEBA=1 timeout 280 ./PruebaSeaDrive.exe; echo "== $x: salida $?"; cat tmp/exe_pruebas/seadrive/*.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
