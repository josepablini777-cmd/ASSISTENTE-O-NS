# torrent.sh <carpeta nueva> : compila PruebaTorrentLocal y pasa sus partes a la vez en carpetas aisladas (sin internet, 1 min). PARTES="a b c g"
# Hace falta un aria2c.exe ya instalado (ARIA=ruta). La parte g usa unos 1,5 GB de disco y los borra al acabar.
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
A="${ARIA:-$HOME/Downloads/ASSISTENTE-O-NS/herramientas/aria2/aria2c.exe}"; [ -f "$A" ] || { echo "no hay aria2c.exe"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaTorrentLocal.exe -Extra pruebas/PruebaTorrentLocal.cs -Main Exe.Pruebas.PruebaTorrentLocal | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-a b c g}; do (
  d="$D/$x"; mkdir -p "$d/tmp" "$d/motor/aria2"; cp "$A" "$d/motor/aria2/"; cp pruebas/bin/PruebaTorrentLocal.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_VOZ_PRUEBA=1 EXE_UNICO="torl$x" EXE_MOTOR="$(cygpath -w "$d/motor")" EXE_TORL_PARTE=$x timeout 200 ./PruebaTorrentLocal.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/torrentl/resultado.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
