// iCUE de mentira para PruebaLuces: las mismas funciones que el kit oficial, compilado con SU cabecera (no va en el repo). Apunta en %TEMP%\icue.txt lo que recibe.
// Sin kit de Windows ni librería de C (en este PC no está): solo cl, link y una kernel32.lib hecha con lib /def. Ver icue_falso.sh.
#include "iCUESDK/iCUESDK.h"
extern "C" int _fltused = 1; typedef void *H; typedef unsigned long D;
extern "C" { __declspec(dllimport) H __stdcall CreateThread(void *, unsigned long long, D(__stdcall *)(void *), void *, D, D *); __declspec(dllimport) void __stdcall Sleep(D); __declspec(dllimport) D __stdcall GetTempPathA(D, char *);
__declspec(dllimport) H __stdcall CreateFileA(const char *, D, D, void *, D, D, H); __declspec(dllimport) int __stdcall WriteFile(H, const void *, D, D *, void *); __declspec(dllimport) int __stdcall CloseHandle(H); }
static void Pon(char *&p, const char *t) { while (*t) *p++ = *t++; *p = 0; }
static void Hex(char *&p, unsigned char b) { const char *h = "0123456789ABCDEF"; *p++ = h[b >> 4]; *p++ = h[b & 15]; *p = 0; }
static D __stdcall Conectar(void *p) { static CorsairSessionStateChanged e; Sleep(200); e.state = CSS_Connecting; ((CorsairSessionStateChangedHandler)p)(0, &e); Sleep(200); e.state = CSS_Connected; ((CorsairSessionStateChangedHandler)p)(0, &e); return 0; }
extern "C" {
CorsairError CorsairConnect(CorsairSessionStateChangedHandler h, void *) { CreateThread(0, 0, Conectar, (void *)h, 0, 0); return CE_Success; }
CorsairError CorsairGetDevices(const CorsairDeviceFilter *f, int max, CorsairDeviceInfo *d, int *n)
{
    if (f->deviceTypeMask != -1 || max < 3) return CE_InvalidArguments;
    for (int i = 0; i < 3; i++) { for (volatile char *q = (char *)&d[i]; q < (char *)(&d[i] + 1); q++) *q = 0; d[i].type = i < 2 ? CDT_MemoryModule : CDT_Headset; char *p = d[i].id; Pon(p, "{ram-"); *p++ = '0' + i; *p++ = '}'; p = d[i].model; Pon(p, "VENGEANCE RGB DDR5 \xC3\xB1"); d[i].ledCount = i < 2 ? 10 : 0; } *n = 3; return CE_Success;
}
CorsairError CorsairGetLedPositions(const CorsairDeviceId id, int max, CorsairLedPosition *p, int *n) { if (max < 10 || id[1] != 'r' || id[4] != '-') return CE_DeviceNotFound; for (int i = 0; i < 10; i++) { p[i].id = 0x90000u + i; p[i].cx = 5; p[i].cy = i * 12; } *n = 10; return CE_Success; }
CorsairError CorsairSetLedColors(const CorsairDeviceId id, int n, const CorsairLedColor *l)
{
    static char t[4000]; char f[300], *p = f + GetTempPathA(260, f); Pon(p, "icue.txt"); bool igual = true; for (int i = 0; i < n; i++) { if (l[i].id != 0x90000u + i) return CE_InvalidArguments; if (*(const int *)&l[i].r != *(const int *)&l[0].r) igual = false; }
    p = t; Pon(p, id); Pon(p, " 10 luces:"); for (int i = 0; i < (igual ? 1 : n); i++) { Pon(p, " "); Hex(p, l[i].r); Hex(p, l[i].g); Hex(p, l[i].b); Hex(p, l[i].a); } if (igual) Pon(p, "*10"); Pon(p, "\r\n");
    D w; H h = CreateFileA(f, 4, 3, 0, 4, 128, 0); WriteFile(h, t, (D)(p - t), &w, 0); CloseHandle(h); return CE_Success;
}
}
