# practicas.sh <carpeta nueva> : ¿Qué arranca?, Audio a texto, Foto sin ubicación y ¿Contraseña robada?, a la vez en carpetas aisladas (1 min). PARTES="a r c f t v"
#   a = arranque con registro de mentira, r = lee este PC (solo mirar), c = contraseña (y la web de verdad con «password»), f = fotos, t = a texto (IA=<carpeta herramientas con subtitulos>), v = skins
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaPracticas.exe -Extra pruebas/PruebaPracticas.cs -Main Exe.Pruebas.PruebaPracticas | grep -E " error |FALLO" && exit 1
M="$(cygpath -w "${IA:-$R/../ASSISTENTE-O-NS/herramientas}")"
for x in ${PARTES:-a r c f t v}; do (
  d="$D/$x"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaPracticas.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor traductor; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_CLIP_DIR="$w\\clips" EXE_DIS_RAIZ="$w\\disco" EXE_LET_DIR="$w\\letras" EXE_YT_DIR="$w\\yt" EXE_SENTADO_PRUEBA=1 EXE_PRA_PARTE=$x EXE_UNICO=pra$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaPracticas.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/resultado.txt salida.txt
  for c in skins datos dialogos lore editor traductor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
