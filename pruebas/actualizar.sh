# actualizar.sh <carpeta nueva> [casos] : compila un c00lgui viejo (9.3), uno nuevo (9.9) y dos rotos, y pasa todos los casos a la vez con un GitHub de mentira (1 min).
cd "$(dirname "$0")/.."; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }; mkdir -p "$D/base/skins" "$D/casos"
c() { powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/$1/EXE.exe -Extra pruebas/PruebaActualizar.cs -Main Exe.Pruebas.$2 $3 $4 | grep -E " error |FALLO"; cp pruebas/bin/$1/EXE.exe "$D/$1.exe"; }
c vieja ActPrograma -Version 9.3 & c nueva ActPrograma -Version 9.9 & c rota ActRota -Version 9.9 & c colgada ActColgada -Version 9.9 & wait
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/PruebaActualizar.exe -Extra pruebas/PruebaActualizar.cs -Main Exe.Pruebas.PruebaActualizar | grep -E " error |FALLO"
mkdir -p "$D/base/skins"; cp *.dll icono.ico "$D/base/"; cp -r datos dialogos lore "$D/base/"; echo VIEJO > "$D/base/lore/cambia.md"
pruebas/bin/PruebaActualizar.exe "$(cygpath -w "$D")" $2
