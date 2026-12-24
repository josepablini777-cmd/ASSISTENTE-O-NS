# orden.sh <carpeta nueva> : que los botones por uso vengan puestos, sin tocar a quien hizo su lista (10 s)
cd "$(dirname "$0")/.."; R=$PWD; D=$1; [ -z "$D" ] && { echo "falta la carpeta"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaOrden.exe -Extra pruebas/PruebaOrden.cs -Main Exe.Pruebas.PruebaOrden | grep -E " error |FALLO" && exit 1
for x in a b c; do
  d="$D/$x"; mkdir -p "$d"; cp pruebas/bin/PruebaOrden.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  (cd "$d"; EXE_ORD=$x EXE_UNICO=ord$x timeout 40 ./PruebaOrden.exe; echo "salida $?")
  for c in skins datos dialogos; do cmd //c rmdir "$(cygpath -w "$d/$c")"; done
done
