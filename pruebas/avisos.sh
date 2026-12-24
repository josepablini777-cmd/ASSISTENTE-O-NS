# avisos.sh <carpeta nueva> : letra flotante, avísame si baja y ¿está caído?, a la vez en carpetas aisladas (1 min). PARTES="c p l e h v f cc pp ll dd"; yy = YouTube Music de verdad (mudo), aparte
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaAvisos.exe -Extra pruebas/PruebaAvisos.cs -Main Exe.Pruebas.PruebaAvisos | grep -E " error |FALLO" && exit 1
M="$(cygpath -w "$R/../ASSISTENTE-O-NS/herramientas")"
for x in ${PARTES:-c p l e h v f cc pp ll dd}; do (
  d="$D/$x"; mkdir -p "$d/tmp/mus"; cp pruebas/bin/PruebaAvisos.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor traductor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  [ $x = ll ] && "$R/../ASSISTENTE-O-NS/herramientas/ffmpeg/ffmpeg.exe" -v error -f lavfi -i anullsrc=r=44100:cl=stereo -t 213 -b:a 64k "$(cygpath -w "$d/tmp/mus")\\Rick Astley - Never Gonna Give You Up.mp3"
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$M" EXE_CLIP_DIR="$w\\clips" EXE_DIS_RAIZ="$w\\disco" EXE_YT_DIR="$w\\yt" EXE_YT_MUDO=1 EXE_YT_PRUEBA=1 EXE_DNS_SIMULAR=1 EXE_SENTADO_PRUEBA=1 EXE_AVI_PARTE=$x EXE_UNICO=avi$x EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaAvisos.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/avisos/resultado.txt
  for c in skins datos dialogos lore editor traductor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
