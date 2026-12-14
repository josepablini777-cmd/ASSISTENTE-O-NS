// Prueba de "Algo se ha roto" (ThreadException de c00lgui) FUERA de la pantalla.
// compilar.ps1 -Salida pruebas\bin\PruebaRoto.exe -Extra pruebas\PruebaRoto.cs -Main Exe.Pruebas.PruebaRoto
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaRoto
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "roto");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static object Campo(VentanaPanel p, string n) => typeof(VentanaPanel).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p);

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var estilos = new[] { "hacker", "tele", "capri", "sfoth", "lobo", "zorro", "pizza" };
                var skins = estilos.Select(e => App.OrdenSkins.FirstOrDefault(n => App.Skins[n].Estilo == e)).Where(n => n != null).ToList();
                // una skin sin frase propia (o la primera que no esté en la tabla) para el "default"
                skins.Add(App.OrdenSkins.First(n => !estilos.Contains(App.Skins[n].Estilo)));
                int i = 0, fase = 0, t0 = 0, tIni = Environment.TickCount, ok = 0;
                var reloj = new Timer { Interval = 100 };
                reloj.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    int ahora = Environment.TickCount;
                    if (ahora - tIni > 180000) { L("TIMEOUT"); reloj.Stop(); p.Close(); return; }
                    if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                    if (p.Ocupado || p.IntroActiva) return;
                    if (fase == 0)
                    {
                        if (i >= skins.Count)
                        {
                            // límite: dos fallos seguidos solo comentan una vez
                            p.Seguro(() => throw new Exception("prueba roto A")); var t1 = (string)Campo(p, "twTexto");
                            p.Seguro(() => throw new Exception("prueba roto B")); var t2 = (string)Campo(p, "twTexto");
                            L("límite 15 s: segundo fallo seguido no cambia el texto = " + (t1 == t2));
                            L($"RESULTADO: {ok}/{skins.Count} skins comentaron el fallo");
                            reloj.Stop(); p.Close(); return;
                        }
                        p.AplicarSkin(skins[i]); fase = 1; t0 = ahora; return;
                    }
                    if (fase == 1 && ahora - t0 > 2500)
                    {
                        typeof(VentanaPanel).GetField("rotoUltimo", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, int.MinValue / 2);
                        p.Seguro(() => throw new Exception("prueba roto")); fase = 2; t0 = ahora; return;
                    }
                    if (fase == 2 && ahora - t0 > 1500)
                    {
                        var txt = (string)Campo(p, "twTexto");
                        bool bien = txt.Contains("roto") || txt.Contains("error") || txt.Contains("Bzzzt") || txt.Contains("John") || txt.Contains("ROTO");
                        if (bien) ok++;
                        L($"{skins[i]} ({App.Skins[skins[i]].Estilo}): {(bien ? "OK" : "??")} '{txt}'");
                        i++; fase = 0;
                    }
                };
                reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("EXCEPCIÓN: " + ex); }
            finally
            {
                if (skG != null) File.WriteAllBytes(skT, skG); else if (File.Exists(skT)) File.Delete(skT);
                if (ajG != null) File.WriteAllBytes(ajT, ajG); else if (File.Exists(ajT)) File.Delete(ajT);
            }
        }
    }
}
