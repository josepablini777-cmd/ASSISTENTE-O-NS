cd "$(dirname "$0")"; T0=${T0}; export EXE_TR="$(cygpath -w $PWD)" EXE_CAPS="${EXE_CAPS:?carpeta capturas/ventanas en formato Windows}"
(cd ..; powershell -NoProfile -ExecutionPolicy Bypass -File compilar.ps1 -Consola -Salida tr/bin/Monta.exe -Extra tr/Monta.cs -Main Exe.Pruebas.Monta | grep -E " error |FALLO") && exit 1
rm -f ver/f_*.png
[ -z "$NOH" ] && ./bin/Monta.exe foto 1920 1080 ${S:-3 6 7.2 9 11.5 14.5 15.9 17.2 22 29 31.5 32.8 35 36.7 38 40 43 45 47 49 51 52.6 54.5 56 58.4 60 62} &
[ -z "$NOV" ] && ./bin/Monta.exe foto 1080 1920 ${S:-3 7.2 11.5 14.5 17.2 22 29 31.5 35 38 40 45 47 51 54.5 57 58.4 62} &
wait
