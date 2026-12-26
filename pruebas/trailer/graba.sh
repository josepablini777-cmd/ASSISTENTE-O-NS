# compila y graba las 4 partes a la vez, cada una en su carpeta
G=$(cd "$(dirname "$0")/.."; pwd); cd $G
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida tr/bin/Graba.exe -Extra tr/Graba.cs -Main Exe.Pruebas.Graba | grep -E " error |FALLO" && exit 1
for x in ${PARTES:-c 0/3 1/3 2/3}; do ( n=${x/\//_}; d=$G/tr/p$n; mkdir -p $d/tmp $G/tr/tomas; cp tr/bin/Graba.exe *.dll icono.ico archivadas.txt $d/
 for c in skins datos dialogos lore editor traductor; do [ -e $d/$c ] || powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w $d/$c)' -Target '$(cygpath -w $G/$c)')"; done
 cd $d; w=$(cygpath -w $d/tmp); TEMP="$w" TMP="$w" EXE_PARTE=$x EXE_SALE="$(cygpath -w $G/tr/tomas)" EXE_LET_DIR="$w" EXE_HAB_DIR="$w" EXE_MOTOR="$w" EXE_TOR_DATOS="$w" timeout 110 ./Graba.exe; echo "$x salida $?"; cat tmp/exe_errores.txt 2>/dev/null | head -5 ) & done; wait; cat tr/tomas/log.txt
