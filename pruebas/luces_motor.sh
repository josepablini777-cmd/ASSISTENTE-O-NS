# luces_motor.sh <carpeta nueva> : la extensión «Luces de más marcas» con el OpenRGB de verdad (baja 21 MB). No cambia ningún color. Primero la parte 0 (no mira aparatos) y solo si va bien la 1. PARTES="0" para solo la primera; con la misma carpeta, PARTES="1" sigue
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
[ -n "$YA" ] || { powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaLucesMotor.exe -Extra pruebas/PruebaLucesMotor.cs -Main Exe.Pruebas.PruebaLucesMotor | grep -E " error |FALLO" && exit 1; }
mkdir -p "$D/tmp" "$D/motor"; cp pruebas/bin/PruebaLucesMotor.exe *.dll icono.ico archivadas.txt "$D/"
for c in skins datos dialogos lore editor; do cmd //c mklink //J "$(cygpath -w "$D/$c")" "$(cygpath -w "$R/$c")" >/dev/null; done
( cd "$D"; w="$(cygpath -w "$D/tmp")"; for x in ${PARTES:-0 1}; do echo "== $x"; TEMP="$w" TMP="$w" EXE_MOTOR="$(cygpath -w "$D/motor")" EXE_LUCES_PARTE=$x EXE_LUCES_DIARIO=1 EXE_UNICO=luzm EXE_VOZ_PRUEBA=1 timeout 110 ./PruebaLucesMotor.exe || { echo "salida $?"; break; }; done )
for c in skins datos dialogos lore editor; do cmd //c rmdir "$(cygpath -w "$D/$c")"; done
