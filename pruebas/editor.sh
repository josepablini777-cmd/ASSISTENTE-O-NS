#!/bin/bash
# PruebaEditorNuevo, una parte por carpeta aislada y a la vez. Uso, desde la raíz: PARTES="lab fallos" bash pruebas/editor.sh <carpeta de trabajo nueva>
R="$(pwd)"; B="$1"; [ -n "$B" ] && [ ! -e "$B" ] || { echo "dame una carpeta que no exista"; exit 1; }
FFD="${EXE_MOTOR:-$(cygpath -w /c/Users/josea/repos/ASSISTENTE-O-NS/herramientas)}"
powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Salida pruebas/bin/PruebaEditorNuevo.exe -Extra pruebas/PruebaEditorNuevo.cs -Main Exe.Pruebas.PruebaEditorNuevo | grep -E " error |compilado|FALLO" | tee "$TEMP/edi_comp.txt"
grep -q FALLO "$TEMP/edi_comp.txt" && exit 1
for p in ${PARTES:-lab fallos}; do
  d="$B/$p"; mkdir -p "$d/tmp"; cp pruebas/bin/PruebaEditorNuevo.exe *.dll icono.ico archivadas.txt "$d/" 2>/dev/null
  for c in skins datos dialogos lore editor traductor; do powershell -NoProfile -Command "[void](New-Item -ItemType Junction -Path '$(cygpath -w "$d/$c")' -Target '$(cygpath -w "$R/$c")')"; done
  ( cd "$d"; w="$(cygpath -w "$d/tmp")"; TEMP="$w" TMP="$w" EXE_MOTOR="$FFD" EXE_EDI_DIR="$w\\edi" EXE_EDI_PRUEBA=1 EXE_EDI_SOLO=$p timeout ${SEG:-300} ./PruebaEditorNuevo.exe ) &
done; wait
for p in ${PARTES:-lab fallos}; do echo "== $p"; grep -v "  *OK" "$B/$p/tmp/exe_pruebas/editor2/resultado.txt"; grep -c " OK " "$B/$p/tmp/exe_pruebas/editor2/resultado.txt"; cat "$B/$p/tmp/exe_errores.txt" 2>/dev/null; done
