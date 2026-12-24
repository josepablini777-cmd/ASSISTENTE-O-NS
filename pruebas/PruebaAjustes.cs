// Prueba de la guía del panda, Ajustes, Skins archivadas, editor de botones y tutorial FUERA de la pantalla (X = -5000).
// compilar.ps1 -Salida pruebas\bin\PruebaAjustes.exe -Extra pruebas\PruebaAjustes.cs -Main Exe.Pruebas.PruebaAjustes
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaAjustes
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "ajustes");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) => L((c ? "OK    " : "FALLA ") + t);
        static void Foto(Control c, string n)
        {
            if (c == null || c.IsDisposed) return;
            using (var b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = n.StartsWith("3_") ? new Bitmap(b) : new Bitmap(b, Math.Max(1, b.Width / 2), Math.Max(1, b.Height / 2))) h.Save(Path.Combine(Sal, n + ".png")); }
        }
        static string Leer(string f) => File.Exists(Path.Combine(App.Raiz, f)) ? File.ReadAllText(Path.Combine(App.Raiz, f)) : "";
        static IEnumerable<Control> Todos(Control c) { foreach (Control x in c.Controls) { yield return x; foreach (var y in Todos(x)) yield return y; } }
        static T Hallar<T>(Control c, Func<T, bool> f) where T : Control => Todos(c).OfType<T>().FirstOrDefault(f);

        static byte[] Copia(string f) { var r = Path.Combine(App.Raiz, f); return File.Exists(r) ? File.ReadAllBytes(r) : null; }
        static void Resto(string f, byte[] b) { var r = Path.Combine(App.Raiz, f); if (b != null) File.WriteAllBytes(r, b); else if (File.Exists(r)) File.Delete(r); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var nombres = new[] { "skin.txt", "ajustes.txt", "botones.txt", "archivadas.txt" };
            var guardado = nombres.ToDictionary(n => n, n => Copia(n));
            var inicioTmp = Path.Combine(Path.GetTempPath(), "exe_pruebas", "ajustes_inicio");
            Directory.CreateDirectory(inicioTmp); Environment.SetEnvironmentVariable("EXE_INICIO", inicioTmp);
            foreach (var f in Directory.GetFiles(inicioTmp)) File.Delete(f);
            try
            {
                // arrancamos sin ajustes ni botones propios: la guía sale porque Guia = no
                File.Delete(Path.Combine(App.Raiz, "ajustes.txt")); File.Delete(Path.Combine(App.Raiz, "botones.txt"));
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Epilepsia = false; App.Aj.Guia = false; App.Aj.Invitados = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var cajas = new List<string>();
                VentanaAjustes.Caja = (d, t, c, b, i) => { cajas.Add(t + ": " + c); return b == MessageBoxButtons.YesNo ? DialogResult.Yes : DialogResult.OK; };
                bool Libre() => !p.Ocupado && !p.IntroActiva && !p.AvisoAbierto;
                int t0 = Environment.TickCount, esp = 0;
                int fase = 0, sub = 0, paso = -1, opac0 = 0, nBot = 0; string skinOrig = null, nArch = null; bool dlgListo = false; int dlgFase = 0; string dlgPlan = null;
                var plan = new Dictionary<string, string[]>();
                var reloj = new Timer { Interval = 100 };
                Action<string> Fin = (m) => { L(m); };

                // ayudante de los diálogos "Botón nuevo" / "Editar botón" (son modales)
                var dlg = new Timer { Interval = 150 };
                dlg.Tick += (s, e) =>
                {
                    try
                    {
                        var d = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Visible && (f.Text == "Botón nuevo" || f.Text == "Editar botón"));
                        if (d == null) return;
                        d.Location = new Point(-5000, 150);
                        var tbs = Todos(d).OfType<TextBox>().ToArray();   // nombre, abre, web
                        var ok = Hallar<Button>(d, b => b.Text == "Aceptar");
                        if (dlgFase == 0 && d.Text == "Botón nuevo")
                        {
                            Foto(d, "5_dialogo_boton_nuevo");
                            ok.PerformClick();      // vacío: debe avisar y no cerrar
                            Ok(cajas.Any(c => c.Contains("Falta el nombre")) && d.Visible, "Aceptar con el nombre vacío avisa y no cierra");
                            tbs[0].Text = "Roblox Test"; ok.PerformClick();
                            Ok(cajas.Any(c => c.Contains("Falta qué abre")) && d.Visible, "Aceptar sin destino avisa y no cierra");
                            tbs[1].Text = "roblox.com"; tbs[2].Text = ""; ok.PerformClick(); dlgFase = 1;
                        }
                        else if (dlgFase == 1 && d.Text == "Editar botón")
                        {
                            Ok(tbs[0].Text == "Roblox Test" && tbs[1].Text == "https://roblox.com", "Editar muestra el botón y 'roblox.com' se normalizó a https://roblox.com");
                            tbs[0].Text = "Roblox 2|x"; tbs[1].Text = "notepad.exe"; tbs[2].Text = "weather.com"; ok.PerformClick(); dlgFase = 2;
                        }
                    }
                    catch (Exception ex) { L("FALLO dlg: " + ex); }
                };
                dlg.Start();

                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        foreach (var f in new Form[] { VentanaAjustes.VAj, VentanaAjustes.VAr, VentanaAjustes.VEd, VentanaAjustes.VTut }) if (f != null && !f.IsDisposed && f.Location.X > -4000 && f.Visible && f.Location.X > -100) f.Location = new Point(-5000, 150);
                        if (Environment.TickCount - t0 > 240000) { L("TIMEOUT fase=" + fase + " sub=" + sub); reloj.Stop(); p.Close(); return; }
                        switch (fase)
                        {
                            case 0: // aviso -> continuar
                                if (!p.AvisoAbierto) { if (Libre()) { p.MostrarAviso(); } return; }
                                Hallar<Button>(p, b => b.Text.Contains("CONTINUAR")).PerformClick(); fase = 1; t0 = Environment.TickCount; L("aviso cerrado; esperando la guía (Guia=" + App.Aj.Guia + ")"); return;
                            case 1: // la guía sale sola tras ~1.5 s de calma
                                if (!p.GuiaAbierta) return;
                                if (paso < 0) { L("la guía se abrió sola tras " + (Environment.TickCount - t0) + " ms"); paso = 0; sub = 0; }
                                if (!p.GuiaAbierta) return;
                                if (sub == 0) { p.GuiaAvanzar(); sub = 1; return; }   // termina de escribir
                                { var gf = typeof(VentanaPanel).GetField("guia", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(p); var ovc = (Control)gf.GetType().GetField("Ov").GetValue(gf); ovc.Update(); Foto(ovc, "1_guia_paso" + p.GuiaPasoActual); }
                                int k = p.GuiaPasoActual; p.GuiaAvanzar(); sub = 0;
                                if (!p.GuiaAbierta) { fase = 2; L("guía terminada tras " + (k + 1) + " pasos de " + p.GuiaPasos); }
                                return;
                            case 2:
                                if (!Libre()) return;
                                Ok(App.Aj.Guia && Leer("ajustes.txt").Contains("Guia = si"), "al terminar la guía, Guia = si en ajustes.txt");
                                Ok(!p.Ocupado, "el panel no queda ocupado");
                                fase = 3; sub = 0; return;
                            case 3: // AJUSTES
                                if (sub == 0)
                                {
                                    VentanaAjustes.Mostrar(); sub = 1; return;
                                }
                                if (sub == 1)
                                {
                                    var a = VentanaAjustes.VAj; Foto(a, "2_ajustes");
                                    Ok(a != null && a.Location.X < -1000, "Ajustes se abre al lado del panel (fuera de la pantalla en la prueba)");
                                    var enc = Hallar<Interruptor>(a, c => c.Text.StartsWith("Siempre encima"));
                                    enc.Checked = true;
                                    Ok(Leer("ajustes.txt").Contains("Encima = si") && p.TopMost && a.TopMost, "casilla 'Siempre encima' -> Encima = si, ventanas TopMost");
                                    enc.Checked = false;
                                    Ok(Leer("ajustes.txt").Contains("Encima = no") && !p.TopMost, "desmarcada -> Encima = no");
                                    var tb = Hallar<Deslizador>(a, x => (string)x.Tag == "Opacidad");
                                    tb.Valor = 70;
                                    Ok(App.Aj.Opacidad == 70 && Leer("ajustes.txt").Contains("Opacidad = 70") && Math.Abs(p.Opacity - p.OpacidadBase) < 0.01, "slider Opacidad = 70 guardado y aplicado (Opacity=" + p.Opacity.ToString("0.00") + ")");
                                    tb.Valor = 100;
                                    var cb = Hallar<Opciones>(a, x => (string)x.Tag == "Charla");
                                    cb.Elegido = 2;
                                    Ok(App.Aj.Charla == "poca" && Leer("ajustes.txt").Contains("Charla = poca"), "lista Frases solas = Pocas -> Charla = poca");
                                    cb.Elegido = 1;
                                    Ok(App.Aj.Charla == "normal", "vuelve a Normal");
                                    var ini = Hallar<Interruptor>(a, c => c.Text.StartsWith("Abrir al encender"));
                                    ini.Checked = true;
                                    var lnk = Path.Combine(inicioTmp, "ASSISTENTE-O-NS.lnk");
                                    Ok(File.Exists(lnk) && Leer("ajustes.txt").Contains("Inicio = si"), "Abrir al encender -> acceso directo creado (en una carpeta de prueba, no en Inicio real)");
                                    ini.Checked = false;
                                    Ok(!File.Exists(lnk) && Leer("ajustes.txt").Contains("Inicio = no"), "desmarcada -> acceso directo borrado");
                                    Ok(Leer("ajustes.txt").StartsWith("﻿Sonido = no") || Leer("ajustes.txt").StartsWith("Sonido = no"), "formato de ajustes.txt: 'Clave = valor'");
                                    sub = 2; return;
                                }
                                if (sub == 2)
                                {
                                    var a = VentanaAjustes.VAj; var cb = Hallar<Opciones>(a, x => (string)x.Tag == "Tamano");
                                    var w0 = p.Width; cb.Elegido = 2;   // Grande
                                    Ok(App.Aj.Tamano == 1.5 && p.Width > w0, "Tamaño Grande: ajustes.txt y el panel se reconstruye más grande");
                                    sub = 3; return;
                                }
                                if (sub == 3)
                                {
                                    if (!Libre()) return;
                                    var cb = Hallar<Opciones>(VentanaAjustes.VAj, x => (string)x.Tag == "Tamano"); cb.Elegido = 1;
                                    Ok(App.Aj.Tamano == 1.2, "Tamaño Normal otra vez");
                                    sub = 4; return;
                                }
                                if (sub == 4)
                                {
                                    if (!Libre()) return;
                                    Hallar<Button>(VentanaAjustes.VAj, b => b.Text == "Cerrar").PerformClick();
                                    Ok(VentanaAjustes.VAj == null, "Cerrar cierra Ajustes");
                                    fase = 4; sub = 0; return;
                                }
                                return;
                            case 4: // ARCHIVADAS
                                if (!Libre()) return;
                                if (sub == 0)
                                {
                                    skinOrig = p.SkinNombre; VentanaAjustes.Mostrar("personaje"); nBot = App.Archivadas.Count;
                                    Hallar<Button>(VentanaAjustes.VAj, b => b.Text.StartsWith("Vault de skins")).PerformClick();
                                    sub = 1; return;
                                }
                                if (sub == 1)
                                {
                                    var v = VentanaAjustes.VAr; if (v == null) return;
                                    sub = 2;   // antes de los DoEvents: si no, el reloj vuelve a entrar aquí
                                    Foto(v, "3_vault"); var fi = VentanaAjustes.VaultFichas;
                                    Ok(fi.Count == nBot && fi.All(x => x.Guardada), "el vault enseña las " + nBot + " de archivadas.txt");
                                    VentanaAjustes.VaultPestana(true); fi = VentanaAjustes.VaultFichas; Foto(v, "3_vault_menu");
                                    Ok(fi.Count == App.Skins.Count - nBot && !fi.Any(x => App.Archivadas.Contains(x.Skin)), "la otra pestaña enseña las del menú: " + fi.Count);
                                    Ok(App.OrdenSkins.All(n => new FichaVault(n, true).TieneFoto), "todas las skins tienen foto");
                                    nArch = fi.First(x => x.Skin != skinOrig && App.Skins[x.Skin].Estilo != "hacker").Skin;
                                    VentanaAjustes.VaultElegir(nArch); Ok(VentanaAjustes.VaultElegida == nArch && fi.Count(x => x.Elegida) == 1 && !VentanaAjustes.VaultAviso.Peligro, "elegir una la enseña en grande; en el menú no hay aviso de rotas");
                                    Hallar<Button>(v, b => b.Text == "GUARDAR EN EL VAULT").PerformClick(); Foto(v, "3_vault_guardada");
                                    Ok(App.Archivadas.Contains(nArch) && !VentanaAjustes.VaultFichas.Any(x => x.Skin == nArch) && Leer("archivadas.txt").Split('\n').Any(l => l.Trim() == nArch) && !p.PaginasSkins().Any(g => g.Items.Any(x => x.Nombre == nArch)), "guardar '" + nArch + "': sale de la lista y del menú, y va a archivadas.txt. «" + VentanaAjustes.VaultDice + "»");
                                    Ok(Hallar<Button>(VentanaAjustes.VAj, b => b.Text.StartsWith("Vault")).Text.Contains("(" + (nBot + 1) + ")"), "el botón de Ajustes cuenta una más");
                                    // la última del menú no se puede guardar
                                    var antes = App.Archivadas.ToList(); foreach (var n in App.OrdenSkins.Where(n => n != skinOrig)) App.Archivadas.Add(n); VentanaAjustes.VaultMover(skinOrig);
                                    Ok(!App.Archivadas.Contains(skinOrig) && VentanaAjustes.VaultDice.Contains("última"), "la última del menú se queda"); App.Archivadas.Clear(); foreach (var n in antes) App.Archivadas.Add(n);
                                    VentanaAjustes.VaultPestana(false); Ok(VentanaAjustes.VaultAviso.Peligro && VentanaAjustes.VaultAviso.Titulo.Contains("ROTAS"), "aviso de que pueden estar rotas"); VentanaAjustes.VaultElegir(nArch); Hallar<Button>(v, b => b.Text == "PONÉRMELA").PerformClick();
                                    sub = 2; return;
                                }
                                if (sub == 2)
                                {
                                    if (p.SkinNombre != nArch) { if (Environment.TickCount - t0 > 200000) { L("no cambió la skin"); } return; }
                                    Ok(Leer("skin.txt").Trim() == nArch, "Ponerme esta skin: skin.txt = " + nArch);
                                    sub = 3; return;
                                }
                                if (sub == 3)
                                {
                                    if (esp++ < 12) return; sub = 98; Foto(VentanaAjustes.VAr, "3_vault_otra_skin");   // se rehace sola con la skin nueva
                                    Ok(VentanaAjustes.VaultFichas.Any(x => x.Skin == nArch), "el vault sigue abierto tras cambiar de skin");
                                    Ok(VentanaAjustes.VaultElegida == nArch, "y sigue elegida la misma"); Hallar<Button>(VentanaAjustes.VAr, b => b.Text == "SACAR DEL VAULT").PerformClick();
                                    Ok(!App.Archivadas.Contains(nArch) && !Leer("archivadas.txt").Split('\n').Any(l => l.Trim() == nArch) && !VentanaAjustes.VaultFichas.Any(x => x.Skin == nArch), "sacar: vuelve al menú");
                                    p.AplicarSkin(skinOrig); sub = 4; return;
                                }
                                if (sub == 4)
                                {
                                    if (p.SkinNombre != skinOrig) return;
                                    VentanaAjustes.VAr.Close(); VentanaAjustes.CerrarAjustes();
                                    Ok(App.Archivadas.Count == nBot, "archivadas como al principio (" + nBot + ")");
                                    fase = 5; sub = 0; return;
                                }
                                return;
                            case 5: // EDITOR DE BOTONES
                                if (!Libre()) return;
                                if (sub == 0)
                                {
                                    VentanaAjustes.Mostrar("panel");
                                    Hallar<Button>(VentanaAjustes.VAj, b => b.Text.StartsWith("Editar botones")).PerformClick();
                                    sub = 1; return;
                                }
                                if (sub == 1)
                                {
                                    var v = VentanaAjustes.VEd; if (v == null) return;
                                    nBot = App.Botones.Count; var primero = App.Botones[0].Nombre; var segundo = App.Botones[1].Nombre;
                                    Foto(v, "4_editor");
                                    Ok(VentanaAjustes.EdListBox.Items.Count == nBot, "el editor lista los " + nBot + " botones");
                                    VentanaAjustes.EdListBox.SelectedIndex = 0;
                                    VentanaAjustes.EdMover(1);
                                    Ok(VentanaAjustes.EdListaActual[1].Nombre == primero && VentanaAjustes.EdListaActual[0].Nombre == segundo && VentanaAjustes.EdListBox.SelectedIndex == 1, "Bajar: '" + primero + "' pasa al puesto 2");
                                    VentanaAjustes.EdMover(-1); VentanaAjustes.EdMover(1);   // arriba y abajo otra vez
                                    p.BeginInvoke(new Action(VentanaAjustes.EdAnadir)); sub = 2; return;
                                }
                                if (sub == 2)
                                {
                                    if (VentanaAjustes.EdListaActual.Count != nBot + 1) return;
                                    var n = VentanaAjustes.EdListaActual[2];
                                    Ok(n.Nombre == "Roblox Test" && n.Abrir == "https://roblox.com" && VentanaAjustes.EdListBox.SelectedIndex == 2, "Añadir: botón nuevo debajo del elegido, destino normalizado");
                                    p.BeginInvoke(new Action(VentanaAjustes.EdEditar)); sub = 3; return;
                                }
                                if (sub == 3)
                                {
                                    if (VentanaAjustes.EdListaActual[2].Nombre == "Roblox Test") return;
                                    var n = VentanaAjustes.EdListaActual[2];
                                    Ok(n.Nombre == "Roblox 2/x" && n.Abrir == "notepad.exe" && n.Web == "https://weather.com", "Editar: nombre (| -> /), programa y web normalizada: " + n.Nombre + " | " + n.Abrir + " | " + n.Web);
                                    VentanaAjustes.EdListBox.SelectedIndex = VentanaAjustes.EdListaActual.Count - 1;
                                    var ult = VentanaAjustes.EdListaActual.Last().Nombre;
                                    VentanaAjustes.EdQuitar();
                                    Ok(VentanaAjustes.EdListaActual.Count == nBot && VentanaAjustes.EdListaActual.All(b => b.Nombre != ult) && cajas.Any(c => c.Contains("Quitar botón")), "Quitar: se pregunta y se quita '" + ult + "'");
                                    Foto(VentanaAjustes.VEd, "4_editor_editado");
                                    VentanaAjustes.EdGuardar(); sub = 4; return;
                                }
                                if (sub == 4)
                                {
                                    var txt = Leer("botones.txt");
                                    Ok(txt.Contains("Roblox 2/x | notepad.exe | https://weather.com") && txt.Contains("# Botones del panel"), "botones.txt guardado en formato c00lgui");
                                    Ok(VentanaAjustes.VEd == null, "el editor se cierra al guardar");
                                    Ok(App.Botones.Count == nBot && App.Botones[2].Nombre == "Roblox 2/x", "App.Botones actualizado");
                                    Ok(p.Pagina == 0 && p.Grid.Controls.OfType<Button>().Any(b => b.Text == "Roblox 2/x"), "la cuadrícula del panel se refrescó con el botón nuevo (" + p.Grid.Controls.Count + " botones en la página)");
                                    Foto(p, "4_panel_con_boton");
                                    // De serie
                                    VentanaAjustes.MostrarEditorBotones(); VentanaAjustes.EdDeSerie();
                                    Ok(VentanaAjustes.EdListaActual.Count == Botones.DeSerie.Length, "De serie: vuelven los " + Botones.DeSerie.Length + " botones en la copia");
                                    VentanaAjustes.VEd.Close();
                                    Ok(App.Botones.Count == nBot && Leer("botones.txt").Contains("Roblox 2/x"), "Cancelar no cambia nada");
                                    fase = 6; sub = 0; return;
                                }
                                return;
                            case 6: // TUTORIAL
                                if (sub == 0)
                                {
                                    VentanaAjustes.MostrarTutorial(); sub = 1; return;
                                }
                                if (sub == 1)
                                {
                                    var v = VentanaAjustes.VTut; if (v == null) return;
                                    Application.DoEvents();
                                    Foto(v, "6_tutorial_arriba");
                                    var m = VentanaAjustes.TutMarco;
                                    m.AutoScrollPosition = new Point(0, 100000); Application.DoEvents();
                                    Foto(v, "6_tutorial_abajo");
                                    Ok(m.Controls[0].Height > m.ClientSize.Height, "la hoja es más alta que el marco (se desplaza): " + m.Controls[0].Height + " > " + m.ClientSize.Height);
                                    v.Close(); Ok(VentanaAjustes.VTut == null, "Cerrar cierra el tutorial");
                                    fase = 7; return;
                                }
                                return;
                            case 7:
                                reloj.Stop(); dlg.Stop(); p.Close(); return;
                        }
                    }
                    catch (Exception ex) { L("FALLO: " + ex); reloj.Stop(); dlg.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("FALLO: " + ex); }
            finally
            {
                foreach (var n in nombres) Resto(n, guardado[n]);
                Environment.SetEnvironmentVariable("EXE_INICIO", null);
            }
            L(File.Exists(errores) ? "ERRORES: " + File.ReadAllText(errores) : "0 errores internos");
        }
    }
}
