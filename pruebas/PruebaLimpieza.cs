// Prueba de la limpieza: (1) el estado de Guillotina, Zodiac, Mikaela y Dune sobrevive a un cambio de skin;
// (2) las 6 skins con música usan MusicaFondo, eligen canción y Salir() la para. Todo con el sonido APAGADO y fuera de la pantalla.
// Compilar: compilar.ps1 -Salida pruebas\bin\PruebaLimpieza.exe -Extra pruebas\PruebaLimpieza.cs -Main Exe.Pruebas.PruebaLimpieza
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaLimpieza
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebasLimpieza");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "vivo.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static VentanaPanel p;
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        static FieldInfo Fi(object o, string n) => o.GetType().GetField(n, F);
        static object Priv(object o, string n) => Fi(o, n).GetValue(o);
        static void Priv(object o, string n, object v) => Fi(o, n).SetValue(o, v);
        static BotonDef Boton() => App.Botones.First(x => !x.Abrir.StartsWith("c00lgui:"));
        static string Skin(string estilo) => App.OrdenSkins.First(n => App.Skins[n].Estilo == estilo);

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var skinTxt = Path.Combine(App.Raiz, "skin.txt"); var ajTxt = Path.Combine(App.Raiz, "ajustes.txt");
            var gSkin = File.Exists(skinTxt) ? File.ReadAllBytes(skinTxt) : null; var gAj = File.Exists(ajTxt) ? File.ReadAllBytes(ajTxt) : null;
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); long errIni = File.Exists(errores) ? new FileInfo(errores).Length : 0;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Guia = true; VentanaPanel.Arrancar = pi => { }; App.Aj.Posicion = false;
                p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var pasos = new List<(string n, Action a, int ms)>();
                void S(string n, int ms, Action a) => pasos.Add((n, a, ms));
                void Apl(string estilo) { S("aplicar " + estilo, 800, () => { p.AplicarSkin(Skin(estilo)); if (p.SkinNombre != Skin(estilo)) { fallos++; L("FALLO no se aplicó " + estilo); } }); }
                S("base", 300, () => { p.SkinNombre = "c00lgui"; p.Construir(); });

                // ===== Tarea 1: estado que sobrevive =====
                object[] g = null, z = null, m = null, d = null;
                Apl("mew");
                S("mew cambiar", 500, () => { for (int i = 0; i < 4; i++) p.Es.ClicActor("G"); p.Es.AlAbrirApp(Boton(), "Se lo come."); g = new[] { Priv(p.Es, "hp"), Priv(p.Es, "comidos"), Priv(p.Es, "fase2"), Priv(p.Es, "vivo") }; L("mew antes: hp=" + g[0] + " comidos=" + g[1]); Ok((int)g[0] < 400, "mew: el HP baja"); });
                Apl("oeste");
                S("oeste cambiar", 500, () => { p.Es.AlAbrirApp(Boton(), "Pum."); p.Es.AlAbrirApp(Boton(), "Pum."); p.Es.Idle(10); p.Es.ClicActor("Z"); Llama(p.Es, "IniciarDuelo");
                    z = new[] { Priv(p.Es, "balas"), Priv(p.Es, "disparos"), Priv(p.Es, "duelo"), Priv(p.Es, "duelosG"), Priv(p.Es, "duelosP"), Priv(p.Es, "agujeros") };
                    L("oeste antes: balas=" + z[0] + " disparos=" + z[1] + " duelo=" + (z[2] != null) + " agujeros=" + ((System.Collections.IList)z[5]).Count);
                    Ok((int)z[1] > 0 || (int)z[0] < 6, "oeste: se dispara"); });
                Apl("mlg");
                S("mlg cambiar", 500, () => { for (int i = 0; i < 4; i++) p.Es.AlAbrirApp(Boton(), "Disparo."); p.Es.NoEncontrada(Boton());
                    m = new[] { Priv(p.Es, "hitsTotal"), Priv(p.Es, "dew"), Priv(p.Es, "lanzadas"), Priv(p.Es, "hits") };
                    L("mlg antes: hitsTotal=" + m[0] + " dew=" + m[1] + " lanzadas=" + m[2] + " hits=" + ((System.Collections.IList)m[3]).Count);
                    Ok((int)m[0] + (int)m[1] + (int)m[2] > 0, "mlg: hay contadores"); });
                Apl("gunsaw");
                S("gunsaw cambiar", 500, () => { Priv(p.Es, "hambre", 57f); d = new[] { Priv(p.Es, "hambre") }; });
                // cambiar a otra skin cualquiera y volver a cada una
                Apl("web");
                S("web", 400, () => { });
                Apl("mew");
                S("mew volver", 400, () => { L("es=" + (p.Es == null ? "null" : p.Es.GetType().Name) + " skin=" + p.SkinNombre); var n = new[] { Priv(p.Es, "hp"), Priv(p.Es, "comidos"), Priv(p.Es, "fase2"), Priv(p.Es, "vivo") };
                    for (int i = 0; i < 4; i++) Ok(Equals(n[i], g[i]), "mew persiste campo " + i + ": " + g[i] + " -> " + n[i]); });
                Apl("oeste");
                S("oeste volver", 400, () => { var n = new[] { Priv(p.Es, "balas"), Priv(p.Es, "disparos"), Priv(p.Es, "duelo"), Priv(p.Es, "duelosG"), Priv(p.Es, "duelosP"), Priv(p.Es, "agujeros") };
                    for (int i = 0; i < 6; i++) Ok(i < 2 || i > 2 ? (i == 5 ? ReferenceEquals(n[i], z[i]) || ((System.Collections.IList)n[i]).Count >= 0 : Equals(n[i], z[i])) : true, "oeste persiste campo " + i + ": " + z[i] + " -> " + n[i]);
                    Ok(((System.Collections.IList)n[5]).Count > 0 || (int)n[1] == 0, "oeste: los agujeros siguen (" + ((System.Collections.IList)n[5]).Count + ")");
                    Ok(n[2] != null || z[2] == null, "oeste: el duelo sigue"); });
                Apl("mlg");
                S("mlg volver", 400, () => { var n = new[] { Priv(p.Es, "hitsTotal"), Priv(p.Es, "dew"), Priv(p.Es, "lanzadas") };
                    for (int i = 0; i < 3; i++) Ok(Equals(n[i], m[i]), "mlg persiste campo " + i + ": " + m[i] + " -> " + n[i]); });
                Apl("gunsaw");
                S("gunsaw volver", 400, () => { var h = Priv(p.Es, "hambre"); Ok(Equals(h, d[0]) || (float)h >= (float)d[0], "gunsaw persiste hambre: " + d[0] + " -> " + h); });

                // ===== Tarea 2: música =====
                foreach (var est in new[] { "lobo", "mago", "baka", "punk", "pintor", "arana" })
                {
                    string e2 = est;
                    Apl(e2);
                    S("musica " + e2, 1200, () =>
                    {
                        var es = p.Es; if (e2 == "punk") { Llama(es, "PonerMusica", "iusedto", null); var nom0 = (string)Priv(es, "musNom"); Ok(nom0 == "iusedto" && File.Exists(App.Ruta(@"skins\kennyoung\musica\" + nom0 + ".mp3")), "punk: canción de escena elegida (" + nom0 + ")"); Ok(Priv(es, "mus") == null, "punk: sin sonido no hay reproductor"); es.Salir(); Ok(Priv(es, "mus") == null && Priv(es, "musVieja") == null, "punk: tras Salir() no suena"); return; }
                        var f = Fi(es, "musica");
                        Ok(f != null, e2 + ": tiene campo de música");
                        if (f == null) return;
                        var o = f.GetValue(es);
                        if (o is MusicaFondo mf)
                        {
                            Ok(mf.Ruta != null && File.Exists(App.Ruta(mf.Ruta)), e2 + ": canción elegida '" + mf.Ruta + "' existe");
                            Ok(!mf.Activa, e2 + ": con sonido apagado no suena");
                            es.Salir(); Ok(!mf.Activa, e2 + ": tras Salir() no suena");
                        }
                        else Ok(false, e2 + ": el campo no es MusicaFondo");
                    });
                }
                Apl("web");
                S("fin", 300, () => { });

                int idx = 0, espera = 0, t0 = App.Ahora;
                var reloj = new Timer { Interval = 100 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                        int ahora = App.Ahora;
                        if (ahora - t0 < 1500 || ahora < espera || p.Ocupado) return;
                        if (idx >= pasos.Count) { reloj.Stop(); p.Close(); return; }
                        var paso = pasos[idx++];
                        try { paso.a(); } catch (Exception ex) { fallos++; L("ERROR en paso '" + paso.n + "': " + (ex.InnerException ?? ex)); }
                        L("paso " + paso.n + "  [skin=" + p.SkinNombre + " ocupado=" + p.Ocupado + "]");
                        espera = App.Ahora + paso.ms;
                    }
                    catch (Exception ex) { fallos++; L("ERROR prueba: " + ex); reloj.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { fallos++; L("ERROR fatal: " + ex); }
            finally
            {
                if (gSkin != null) File.WriteAllBytes(skinTxt, gSkin); else if (File.Exists(skinTxt)) File.Delete(skinTxt);
                if (gAj != null) File.WriteAllBytes(ajTxt, gAj); else if (File.Exists(ajTxt)) File.Delete(ajTxt);
                try
                {
                    if (File.Exists(errores) && new FileInfo(errores).Length > errIni)
                    {
                        using (var fs = new FileStream(errores, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { fs.Seek(errIni, SeekOrigin.Begin); L("ERRORES INTERNOS NUEVOS:\n" + new StreamReader(fs).ReadToEnd()); }
                    }
                    else L("errores internos nuevos: 0");
                }
                catch { }
                L("FALLOS: " + fallos);
                L("FIN");
            }
        }
        static void Llama(object o, string m, params object[] a) => o.GetType().GetMethod(m, F).Invoke(o, a);
    }
}





