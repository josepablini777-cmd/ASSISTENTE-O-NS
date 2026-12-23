# ahorro.sh <carpeta nueva> : compila PruebaAhorro y pasa sus partes a la vez en carpetas aisladas (YouTube de verdad: necesita internet; 2 min). PARTES="m b t"
# Hace falta un aria2c.exe ya instalado (ARIA=ruta).
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
A="${ARIA:-$HOME/Downloads/ASSISTENTE-O-NS/herramientas/aria2/aria2c.exe}"; [ -f "$A" ] || { echo "no hay aria2c.exe"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaAhorro.exe -Extra pruebas/PruebaAhorro.cs -Main Exe.Pruebas.PruebaAhorro | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-m b t}; do (
  d="$D/$x"; mkdir -p "$d/tmp" "$d/motor/aria2"; cp "$A" "$d/motor/aria2/"; cp pruebas/bin/PruebaAhorro.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_VOZ_PRUEBA=1 EXE_UNICO="aho$x" EXE_MOTOR="$(cygpath -w "$d/motor")" EXE_AHO_PARTE=$x timeout 200 ./PruebaAhorro.exe > salida.txt 2>&1; echo "== $x: salida $?"; cat tmp/exe_pruebas/ahorro/resultado.txt
  for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
) & done; wait
