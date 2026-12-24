// Prueba de las intros de la letra C (pressure, dod, teto, femta, pop), FUERA de la pantalla. Capturas en %TEMP%\exe_pruebas\introsC.
// compilar.ps1 -Salida pruebas\bin\PruebaIntrosC.exe -Extra pruebas\PruebaIntrosC.cs -Main Exe.Pruebas.PruebaIntrosC
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaIntrosC
    {
        class Trabajo { public string Skin, Id; int dur; public int Dur; public bool Saltar; public int Paso; public int T0, TIni; public List<int> Fotos = new List<int>(); }
        [STAThread]
        public static void Main()
        {
            var res = new List<string>(); var sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "introsC"); Directory.CreateDirectory(sal);
            var aj = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(aj) ? File.ReadAllBytes(aj) : null;
            var sk = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(sk) ? File.ReadAllBytes(sk) : null;
            var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); long errIni = File.Exists(err) ? new FileInfo(err).Length : 0;
            try
            {
                Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false; App.Aj.Intros = true; App.Aj.Epilepsia = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var datos = new[] { ("Sebastian Solace", "pressure", 3400), ("Pursuer", "dod", 5400), ("Kasane Teto", "teto", 15600), ("Token", "femta", 3300), ("Tetra", "pop", 14400) };
                { var pt = (Environment.GetEnvironmentVariable("EXE_PARTE") ?? "0/1").Split('/'); int pq = int.Parse(pt[0]), pn = int.Parse(pt[1]); datos = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(datos, (_, n) => n % pn == pq)); }
                var cola = new Queue<Trabajo>();
                foreach (var d in datos) cola.Enqueue(new Trabajo { Skin = d.Item1, Id = d.Item2, Dur = d.Item3 });
                foreach (var d in datos) cola.Enqueue(new Trabajo { Skin = d.Item1, Id = d.Item2 + "_saltar", Dur = d.Item3, Saltar = true });
                Trabajo cur = null; int estado = 0, espera = 0, paso = 0;
                var t = new Timer { Interval = 150 };
                t.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    try
                    {
                        if (paso++ == 0) { if (p.AvisoAbierto) p.CerrarAviso(); return; }
                        if (paso < 4) return;
                        switch (estado)
                        {
                            case 0:
                                if (cola.Count == 0) { t.Stop(); p.Close(); return; }
                                cur = cola.Dequeue(); if (p.IntroActiva) p.IntroQuitar(false); p.AplicarSkin("c00lgui"); estado = 1; espera = 0; break;
                            case 1:
                                if (++espera < 3 || p.Ocupado) { if (espera > 40) { if (p.IntroActiva) p.IntroQuitar(false); p.Glitching = false; } break; }
                                p.AplicarSkin(cur.Skin); estado = 2; espera = 0; break;
                            case 2:
                                if (p.IntroActiva) { cur.T0 = App.Ahora; estado = 3; res.Add(cur.Id + ": intro activa, ocupado=" + p.Ocupado); }
                                else if (++espera > 20) { res.Add(cur.Id + ": FALLO la intro no arranca"); estado = 0; }
                                break;
                            case 3:
                                {
                                    int ms = App.Ahora - cur.T0;
                                    if (!cur.Saltar)
                                    {
                                        foreach (var q in new[] { 400, cur.Dur / 2, cur.Dur - 700 })
                                            if (ms >= q && !cur.Fotos.Contains(q) && p.IOv != null)
                                            {
                                                cur.Fotos.Add(q);
                                                using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, b.Width / 2, b.Height / 2)) h.Save(Path.Combine(sal, cur.Id + "_" + cur.Fotos.Count + ".png")); }
                                            }
                                    }
                                    else if (ms > 1200 && cur.Paso == 0) { cur.Paso = 1; p.SaltarIntro(); }
                                    if (!p.IntroActiva) { res.Add(cur.Id + ": terminada en " + ms + " ms, texto='" + (p.Status != null ? p.Status.Text : "") + "'"); estado = 0; }
                                    else if (ms > cur.Dur + 9000) { res.Add(cur.Id + ": FALLO no termina paso=" + p.IPaso + "/" + p.ITotal + " top=" + (p.IOv != null ? p.IOv.Top : -1)); estado = 0; }
                                    break;
                                }
                        }
                    }
                    catch (Exception ex) { res.Add("FALLO: " + ex); t.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => t.Start();
                Application.Run(p);
            }
            catch (Exception ex) { res.Add("FALLO: " + ex); }
            finally
            {
                if (ajG != null) File.WriteAllBytes(aj, ajG); else if (File.Exists(aj)) File.Delete(aj);
                if (skG != null) File.WriteAllBytes(sk, skG); else if (File.Exists(sk)) File.Delete(sk);
            }
            try { if (File.Exists(err)) using (var f = new FileStream(err, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { f.Seek(errIni, SeekOrigin.Begin); var txt = new StreamReader(f).ReadToEnd(); res.Add("errores internos nuevos: " + (txt.Trim().Length == 0 ? 0 : txt.Split('\n').Length)); if (txt.Trim().Length > 0) res.Add(txt); } } catch { }
            File.WriteAllLines(Path.Combine(sal, "resultado.txt"), res);
        }
    }
}


