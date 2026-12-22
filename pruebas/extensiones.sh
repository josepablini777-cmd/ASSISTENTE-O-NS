#!/bin/bash
# PruebaExtensiones (Ajustes y Descargas) en 4 partes a la vez. Cada una en su carpeta (enlaces a skins, datos y dialogos; sus propios ajustes y su propio TEMP):
# no tocan los archivos del usuario ni se pisan entre ellas. Uso, desde la raíz: bash pruebas/extensiones.sh <carpeta de trabajo nueva>
R="$(pwd)"; B="$1"; [ -n "$B" ] && [ ! -e "$B" ] || { echo "dame una carpeta que no exista"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaExtensiones.exe -Extra pruebas/PruebaExtensiones.cs -Main Exe.Pruebas.PruebaExtensiones | grep -E " error |compilado|FALLO"
for p in ${PARTES:-a b c d}; do
  d="$B/$p"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaExtensiones.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  ( cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_EXT_PARTE=$p timeout ${SEG:-400} ./PruebaExtensiones.exe ) &
done; wait
for p in ${PARTES:-a b c d}; do echo "== $p"; cat "$B/$p/tmp/ext/resultado.txt"; done
