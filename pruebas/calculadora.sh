# calculadora.sh <carpeta nueva> : la calculadora y los botones de Documentos y Hojas en el panel (medio minuto). Fotos en <carpeta>/tmp
cd "$(dirname "$0")/.."; R=$PWD; d=$1; [ -z "$d" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaCalculadora.exe -Extra pruebas/PruebaCalculadora.cs -Main Exe.Pruebas.PruebaCalculadora | grep -E " error |FALLO" && exit 1
mkdir -p "$d/tmp"; cp pruebas/bin/PruebaCalculadora.exe *.dll icono.ico archivadas.txt "$d/"; for c in skins datos dialogos lore oficina; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_LAB_DIR="$w\\datos" EXE_UNICO=calc EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaCalculadora.exe > salida.txt 2>&1; echo "salida $? $(cat salida.txt)"; grep -v '^OK' tmp/resultado.txt; [ -n "$VER" ] && grep '^OK' tmp/resultado.txt
for c in skins datos dialogos lore oficina; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
