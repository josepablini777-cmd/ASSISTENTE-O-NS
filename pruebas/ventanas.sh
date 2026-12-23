# ventanas.sh <carpeta nueva> : las ventanas que se quedan fuera de la pantalla vuelven (15 s, sin internet, carpeta aislada)
cd "$(dirname "$0")/.."; R=$PWD; d=$1; [ -z "$d" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaVentanas.exe -Extra pruebas/PruebaVentanas.cs -Main Exe.Pruebas.PruebaVentanas | grep -E " error |FALLO" && exit 1
mkdir -p "$d/tmp"; cp pruebas/bin/PruebaVentanas.exe *.dll icono.ico archivadas.txt "$d/"
for c in skins datos dialogos lore editor; do cmd //c mklink //J "$(cygpath -w "$d/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_UNICO=vent EXE_VOZ_PRUEBA=1 timeout 60 ./PruebaVentanas.exe; echo "salida $?"; cat tmp/ventanas.txt
for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
