#!/bin/bash
# PruebaSentado en 4 partes a la vez. Cada una en su carpeta (enlaces a skins, datos y dialogos; sus propios ajustes y su propio TEMP):
# no tocan los archivos del usuario ni se pisan entre ellas. Uso, desde la raíz: bash pruebas/sentado.sh <carpeta de trabajo nueva>
R="$(pwd)"; B="$1"; [ -n "$B" ] && [ ! -e "$B" ] || { echo "dame una carpeta que no exista"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaSentado.exe -Extra pruebas/PruebaSentado.cs -Main Exe.Pruebas.PruebaSentado | grep -E " error |compilado|FALLO"
for p in a b c d; do
  d="$B/$p"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaSentado.exe *.dll icono.ico archivadas.txt "$d/"
  for c in skins datos dialogos lore; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  ( cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_SENTADO_PARTE=$p timeout 150 ./PruebaSentado.exe ) &
done; wait
for p in a b c d; do echo "== $p"; cat "$B/$p/tmp/exe_pruebas/sentado/resultado.txt"; done
