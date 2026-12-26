# asha.sh <carpeta nueva> : la skin Asha en una carpeta aislada, con fotos (medio minuto)
N=${PRUEBA:-PruebaAsha}   # PRUEBA=PruebaAshaIntro = la intro
cd "$(dirname "$0")/.."; R=$PWD; d=$1; [ -z "$d" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida pruebas/bin/$N.exe -Extra pruebas/$N.cs -Main Exe.Pruebas.$N | grep -E " error |FALLO" && exit 1
mkdir -p "$d/tmp"; cp pruebas/bin/$N.exe *.dll icono.ico archivadas.txt "$d/"
for c in skins datos dialogos lore editor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" LOCALAPPDATA="$w" EXE_DIS_RAIZ="$w" timeout 90 ./$N.exe > salida.txt 2>&1; echo "salida $?"; cat tmp/exe_pruebas/asha/resultado.txt; [ -f tmp/exe_errores.txt ] && head -20 tmp/exe_errores.txt
for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
