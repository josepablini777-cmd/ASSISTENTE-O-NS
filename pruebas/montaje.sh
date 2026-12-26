#!/bin/bash
# Letra flotante, modo MONTAJE (10 s, sin ventanas).   bash pruebas/montaje.sh <carpeta nueva>
cd "$(dirname "$0")/.." || exit 1; [ -n "$1" ] || { echo "falta la carpeta"; exit 1; }
D="$1"; mkdir -p "$D/p" || exit 1
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida "$(cygpath -w "$D/p/PruebaMontaje.exe")" -Extra pruebas/PruebaMontaje.cs -Main Exe.Pruebas.PruebaMontaje -Consola | grep -v warning
mkdir -p "$D/p/skins/c00lgui"; cp -r skins/vault skins/fuentes "$D/p/skins/"; cp skins/c00lgui/cielo.jpg "$D/p/skins/c00lgui/"; cp -r datos "$D/p/"
for e in ${ESTILOS:-CARTEL POSTAL RECORTES MEMORY_MERGE TOP_10 GEOMETRY_DASH DIÁLOGO CHAT GALAXIA VHS IDGAS_BROCHA}; do EXE_LET_DIR="$(cygpath -w "$D/letras")" timeout 60 "$D/p/PruebaMontaje.exe" "$(cygpath -w "$D/fotos")" $e > "$D/$e.txt" & done; wait; cat "$D"/*.txt; ! grep -q FALLO "$D"/*.txt