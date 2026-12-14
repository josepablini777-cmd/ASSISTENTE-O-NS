// Prueba: calidad del MP3, botones por uso, ZIP / 7Z y EXTRAER en el Taller, 7-Zip en Descargas y el icono del reloj
// (cambiar de skin, globo al acabar). FUERA de la pantalla, sin bajar nada de internet (usa el 7-Zip del PC si lo hay).
// compilar.ps1 -Salida pruebas\bin\PruebaNovedades.exe -Extra pruebas\PruebaNovedades.cs -Main Exe.Pruebas.PruebaNovedades
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaNovedades
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "novedades");
        static readonly string Mot = Path.Combine(Path.GetTempPath(), "exe_pruebas", "novedades_motor");
        static readonly string Dat = Path.Combine(Path.GetTempPath(), "exe_pruebas", "novedades_datos");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static IEnumerable<Control> Todos(Control c) { foreach (Control h in c.Controls) { yield return h; foreach (var x in Todos(h)) yield return x; } }
        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }

        [STAThread]
        public static void Main()
        {
            foreach (var d in new[] { Sal, Mot, Dat }) { if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); }
            Environment.SetEnvironmentVariable("EXE_MOTOR", Mot);
            // datos de prueba: una carpeta con textos, un archivo que no se comprime (para los trozos)
            var carpeta = Path.Combine(Dat, "Fotos de prueba"); Directory.CreateDirectory(carpeta);
            for (int i = 0; i < 5; i++) File.WriteAllText(Path.Combine(carpeta, $"nota {i}.txt"), string.Concat(Enumerable.Repeat($"línea {i} con ñ y tildes áéí\r\n", 2000)));
            var grande = Path.Combine(Dat, "grande.bin"); var rnd = new Random(7); var bytes = new byte[23 * 1024 * 1024]; rnd.NextBytes(bytes); File.WriteAllBytes(grande, bytes);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.OrdenBotones = "mano";
                if (File.Exists(Path.Combine(App.Raiz, "usos.txt"))) File.Delete(Path.Combine(App.Raiz, "usos.txt"));
                Usos.Recargar();
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                int paso = 0, espera = 0, esperas = 0;
                string zip7 = "", carpetaExtraida = "";
                Func<bool> tallerListo = () => !Taller.Trabajando;
                var reloj = new Timer { Interval = 500 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f != p && f.Left > -3000) f.Left = -5000;
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (Environment.TickCount - espera < 0 || p.Ocupado || p.IntroActiva) return;
                        if (Taller.Trabajando) { if (++esperas > 240) { Ok(false, "el taller no acaba"); paso = 99; } return; }
                        esperas = 0;
                        switch (paso++)
                        {
                            // ---- 1. calidad del MP3 ----
                            case 0:
                                Descargador.Mostrar();
                                Descargador.dscBtnAudio.PerformClick();
                                var txt = Descargador.dscBtnCal.Select(b => b.Text).ToList();
                                Ok(txt.SequenceEqual(new[] { "MEJOR", "320", "192", "128" }), "en SOLO AUDIO salen MEJOR / 320 / 192 / 128 (" + string.Join(",", txt) + ")");
                                Descargador.dscBtnCal[2].PerformClick();
                                Ok(App.Aj.DscKbps == "192", "elegir 192 lo guarda (DscKbps = " + App.Aj.DscKbps + ")");
                                var cal = (string)typeof(Descargador).GetProperty("CalidadMp3", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                                Ok(cal == "192K", "yt-dlp recibe --audio-quality " + cal);
                                Foto(Descargador.vDsc, "1_descargador_audio");
                                Descargador.dscBtnVideo.PerformClick();
                                Ok(Descargador.dscBtnCal[0].Text == "MÁX" && App.Aj.DscKbps == "192", "en VÍDEO vuelven las resoluciones y el MP3 sigue en 192");
                                Descargador.dscBtnAudio.PerformClick(); Descargador.dscBtnCal[0].PerformClick();
                                Ok(App.Aj.DscKbps == "0", "MEJOR = la mejor de siempre (--audio-quality 0)");
                                Descargador.vDsc.Hide();
                                break;
                            // ---- 2. botones por uso ----
                            case 1:
                                {
                                    var antes = p.Grid.Controls.OfType<Button>().Select(b => b.Text).ToList();
                                    L("orden a mano: " + string.Join(" | ", antes));
                                    var excel = App.Botones.First(b => b.Nombre == "Excel");
                                    for (int i = 0; i < 3; i++) Usos.Contar(excel);
                                    // un clic de verdad en un botón del panel también cuenta (Taller: abre el taller, no molesta)
                                    p.Grid.Controls.OfType<Button>().First(b => b.Text == "Taller").PerformClick();
                                    Ok(Usos.Puntos("Taller") == 1 && Usos.Puntos("Excel") == 3, "los clics se cuentan (Excel 3, Taller 1)");
                                    Ok(File.ReadAllText(Path.Combine(App.Raiz, "usos.txt")).Contains("Excel|"), "se guardan en usos.txt");
                                    App.Aj.OrdenBotones = "uso"; p.Pagina = 0; p.MostrarPagina();
                                    var ahora = p.Grid.Controls.OfType<Button>().Select(b => b.Text).ToList();
                                    L("orden por uso: " + string.Join(" | ", ahora));
                                    Ok(ahora.Count > 1 && ahora[0] == "Excel" && ahora[1] == "Taller", "por uso: Excel primero, luego Taller");
                                    for (int i = 0; i < 5; i++) Usos.Contar(App.Botones.First(b => b.Nombre == "Word"));
                                    espera = Environment.TickCount + 1600;
                                    break;
                                }
                            case 2:
                                {
                                    var ahora = p.Grid.Controls.OfType<Button>().Select(b => b.Text).ToList();
                                    Ok(ahora[0] == "Word", "con el ratón fuera del panel se reordena solo (Word sube)");
                                    Foto(p, "2_panel_por_uso");
                                    App.Aj.OrdenBotones = "mano"; p.MostrarPagina();
                                    Ok(p.Grid.Controls.OfType<Button>().First().Text != "Word", "a mano: vuelve el orden de siempre");
                                    break;
                                }
                            // ---- 3. ZIP / 7Z y EXTRAER ----
                            case 3:
                                Ok(Siete.Exe != "" && Siete.DelSistema, "usa el 7-Zip del PC: " + Siete.Exe);
                                Taller.Mostrar(carpeta); espera = Environment.TickCount + 1000; break;
                            case 4:
                                Ok(Taller.TipoActual == "carpeta" && App.Aj.TalModo == "zip", "una carpeta → modo ZIP / 7Z");
                                App.Aj.TalZip = "zip"; App.Aj.TalTrozo = 0; Taller.PonerClave("");
                                Taller.ElegirModo("zip");
                                Foto(Taller.Ventana, "3_taller_zip");
                                Taller.Pulsar(); break;
                            case 5:
                                {
                                    var z = Path.Combine(Dat, "Fotos de prueba (c00l).zip");
                                    Ok(Taller.FaseActual == "listo" && File.Exists(z), "ZIP creado: " + Path.GetFileName(z));
                                    Foto(Taller.Ventana, "4_taller_zip_hecho");
                                    Taller.Mostrar(z); espera = Environment.TickCount + 800; break;
                                }
                            case 6:
                                Ok(Taller.TipoActual == "comprimido" && App.Aj.TalModo == "extraer", "un .zip → modo EXTRAER");
                                Foto(Taller.Ventana, "5_taller_extraer");
                                Taller.Pulsar(); break;
                            case 7:
                                {
                                    carpetaExtraida = Path.Combine(Dat, "Fotos de prueba (c00l)");
                                    var dentro = Path.Combine(carpetaExtraida, "Fotos de prueba", "nota 3.txt");
                                    Ok(Taller.FaseActual == "listo" && File.Exists(dentro) && File.ReadAllText(dentro) == File.ReadAllText(Path.Combine(carpeta, "nota 3.txt")), "EXTRAER: sale igual que el original (con ñ y tildes)");
                                    // 7Z con contraseña
                                    Taller.Mostrar(carpeta); espera = Environment.TickCount + 800; break;
                                }
                            case 8:
                                App.Aj.TalZip = "7z"; Taller.ElegirModo("zip"); Taller.PonerClave("gato123"); Taller.Pulsar(); break;
                            case 9:
                                zip7 = Path.Combine(Dat, "Fotos de prueba (c00l).7z");
                                Ok(Taller.FaseActual == "listo" && File.Exists(zip7), "7Z con contraseña creado");
                                Taller.Mostrar(zip7); espera = Environment.TickCount + 800; break;
                            case 10:
                                Taller.PonerClave(""); Taller.Pulsar(); break;
                            case 11:
                                Ok(Taller.FaseActual == "error" && Taller.TextoLog.Contains("tiene contraseña"), "sin contraseña: avisa de que la necesita (y no se queda colgado)");
                                Ok(!Directory.Exists(Path.Combine(Dat, "Fotos de prueba (c00l) (2)")), "y no deja una carpeta a medias");
                                Taller.PonerClave("mal"); Taller.Pulsar(); break;
                            case 12:
                                Ok(Taller.FaseActual == "error" && Taller.TextoLog.Contains("no es correcta"), "contraseña mala: lo dice");
                                Taller.PonerClave("gato123"); Taller.Pulsar(); break;
                            case 13:
                                Ok(Taller.FaseActual == "listo" && File.Exists(Path.Combine(Dat, "Fotos de prueba (c00l) (2)", "Fotos de prueba", "nota 0.txt")), "contraseña buena: extrae (en otra carpeta, sin pisar la primera)");
                                // en trozos de 10 MB
                                Taller.Mostrar(grande); espera = Environment.TickCount + 2500; break;
                            case 14:
                                L("grande.bin es: " + Taller.TipoActual);
                                App.Aj.TalZip = "zip"; App.Aj.TalTrozo = 10; Taller.PonerClave(""); Taller.ElegirModo("zip");
                                Ok(Taller.TextoGo.Contains("TROZOS DE 10 MB"), "botón: " + Taller.TextoGo);
                                Taller.Pulsar(); break;
                            case 15:
                                {
                                    var b = Path.Combine(Dat, "grande (c00l).zip");
                                    var partes = Directory.GetFiles(Dat, "grande (c00l).zip.*").Length;
                                    Ok(Taller.FaseActual == "listo" && partes == 3, $"23 MB en trozos de 10 MB: {partes} trozos");
                                    Ok(Taller.UltimaSalida.EndsWith(".zip.001"), "ABRIR CARPETA señala el .001");
                                    Foto(Taller.Ventana, "6_taller_trozos");
                                    Taller.Ventana.Hide();
                                    // ---- 4. Descargas con 7-Zip ----
                                    VentanaAjustes.MostrarDescargas();
                                    espera = Environment.TickCount + 1500; break;
                                }
                            case 16:
                                {
                                    var d = VentanaAjustes.VDes;
                                    var est = Todos(d).OfType<Label>().Select(l => l.Text).ToList();
                                    Ok(est.Contains("Compresor (7-Zip)") && est.Any(t => t.Contains("Usa el 7-Zip de tu PC")), "Descargas: 7-Zip sale como el del PC");
                                    Foto(d, "7_descargas");
                                    d.Close();
                                    break;
                                }
                            // ---- 5. el icono del reloj ----
                            case 17:
                                {
                                    var ni = (NotifyIcon)typeof(Bandeja).GetField("ni", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                                    var menu = ni.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().First(x => x.Text == "Cambiar de skin");
                                    typeof(Bandeja).GetMethod("LlenarSkins", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { menu });
                                    var grupos = menu.DropDownItems.OfType<ToolStripMenuItem>().ToList();
                                    var todas = grupos.SelectMany(g => g.DropDownItems.OfType<ToolStripMenuItem>()).Select(x => x.Text).ToList();
                                    L($"menú: {grupos.Count} grupos, {todas.Count} skins");
                                    Ok(grupos.Count >= 5 && todas.Count >= 30, "el menú tiene los grupos y las skins");
                                    Ok(!todas.Contains("Kennyoung"), "las archivadas no salen");
                                    p.SkinDesdeBandeja("Angela"); espera = Environment.TickCount + 1500; break;
                                }
                            case 18:
                                Ok(p.SkinNombre == "Angela", "a la vista: cambia de skin (" + p.SkinNombre + ")");
                                p.Esconder();
                                p.SkinDesdeBandeja("SeaDrive"); espera = Environment.TickCount + 1500; break;
                            case 19:
                                Ok(p.SkinNombre == "SeaDrive" && !p.Escondido && p.Visible, "escondido: pone la skin y enseña el panel");
                                Bandeja.UltimoGlobo = null;
                                Gratis.Avisar("Descarga terminada: prueba.mp4");
                                Ok(Bandeja.UltimoGlobo == null, "a la vista: no sale globo (lo dice el personaje)");
                                p.Esconder();
                                Gratis.Avisar("Descarga terminada: prueba.mp4");
                                Ok(Bandeja.UltimoGlobo == "Descarga terminada: prueba.mp4", "escondido: sale el globo junto al reloj");
                                p.Reaparecer(); espera = Environment.TickCount + 800; break;
                            default:
                                L(File.Exists(errores) ? "ERRORES:\n" + File.ReadAllText(errores) : "0 errores internos");
                                L("FALLOS " + fallos);
                                reloj.Stop(); Herramientas.CerrarTodo(); Bandeja.Quitar(); p.Close();
                                break;
                        }
                    }
                    catch (Exception ex) { L("EXC " + ex); paso = 99; }
                };
                reloj.Start();
                Application.Run(p);
            }
            catch (Exception ex) { L("EXCEPCIÓN: " + ex); }
            finally { foreach (var kv in guard) Devolver(kv.Key, kv.Value); }
        }
    }
}
