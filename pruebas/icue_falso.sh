# icue_falso.sh <carpeta con iCUESDK\iCUESDK.h (include del kit de Corsair)> <carpeta de salida> : hace el iCUE de mentira para luces.sh (ICUE_FALSO=<salida>)
cd "$(dirname "$0")"; R=$PWD; I=$(cygpath -w "$1"); mkdir -p "$2"; cd "$2"
B=$(ls -d "/c/Program Files (x86)/Microsoft Visual Studio/2019/Community/VC/Tools/MSVC/"*/bin/Hostx64/x64 | tail -1)
printf 'LIBRARY kernel32\nEXPORTS\nCreateThread\nSleep\nGetTempPathA\nCreateFileA\nWriteFile\nCloseHandle\n' > k.def
export MSYS2_ARG_CONV_EXCL='*'
"$B/lib.exe" /nologo /def:k.def /machine:x64 /out:k.lib && "$B/cl.exe" /nologo /c /GS- /Zl /utf-8 /DICUESDK_EXPORTS "/I$I" "$(cygpath -w "$R/icue_falso.cpp")" && "$B/link.exe" /nologo /DLL /NOENTRY /NODEFAULTLIB icue_falso.obj k.lib /OUT:iCUESDK.x64_2019.dll
