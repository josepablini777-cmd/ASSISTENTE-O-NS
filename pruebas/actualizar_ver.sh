# actualizar_ver.sh <carpeta nueva> : la ventana de Actualizar (fotos) y la versión publicada en GitHub. EXE_ACT_ZIP = su .zip, para no bajarlo.
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }; mkdir -p "$D/tmp"
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Version 9.1 -Salida pruebas/bin/PruebaActualizarVer.exe -Extra pruebas/PruebaActualizarVer.cs -Main Exe.Pruebas.PruebaActualizarVer | grep -E " error |FALLO" && exit 1
cp pruebas/bin/PruebaActualizarVer.exe "$D/EXE.exe"; cp *.dll icono.ico archivadas.txt "$D/"
for c in skins datos dialogos lore editor; do cmd //c mklink //J "$(cygpath -w "$D/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
cd "$D"; w="$(cygpath -w "$D/tmp")"; TEMP="$w" TMP="$w" EXE_UNICO=actver EXE_VOZ_PRUEBA=1 timeout 110 ./EXE.exe; cat tmp/exe_pruebas/actualizar/resultado.txt
for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$D/$c")"; done
