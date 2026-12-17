// Prueba: "No molestar" (icono del reloj) y el fondo animado (Fondos / wallpap3r).
// El fondo se engancha DE VERDAD al escritorio (detrás de los iconos), pero con EXE_FONDO_PRUEBA va pequeño y fuera
// de la pantalla: no se ve. Todas las ventanas en X = -5000.
// compilar.ps1 -Salida pruebas\bin\PruebaFondo.exe -Extra pruebas\PruebaFondo.cs -Main Exe.Pruebas.PruebaFondo
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaFondo
    {
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string n);
        struct RECT { public int L, T, R, B; }

        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "fondo");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static IEnumerable<Control> Todos(Control c) { foreach (Control h in c.Controls) { yield return h; foreach (var x in Todos(h)) yield return x; } }
        static Button Boton(string empieza) => Todos(Fondo.Ventana).OfType<Button>().First(b => b.Text.Contains(empieza));
        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) Directory.Delete(Sal, true); Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_FONDO_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-fondo");
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            // un vídeo falso y un GIF pequeño copiado (para "recientes")
            var video = Path.Combine(Sal, "clip.mp4"); File.WriteAllText(video, "no es un vídeo");
            var gif = Path.Combine(App.Raiz, @"skins\cordero\cordero_baile.gif");
            var grande = Path.Combine(App.Raiz, @"skins\tetra\intro.gif");
            var png = Directory.GetFiles(Path.Combine(App.Raiz, @"skins\logo"), "*.png").First();
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.FonActivo = false; App.Aj.FonRecientes = ""; App.Aj.FonModo = "cubrir"; App.Aj.FonVelocidad = 100;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                int paso = 0, espera = 0, cuadroAntes = 0;
                IntPtr hFondo = IntPtr.Zero;
                var reloj = new Timer { Interval = 400 };
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f != p && f.Left > -3000) f.Left = -5000;
                        if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                        if (Environment.TickCount - espera < 0 || p.Ocupado || p.IntroActiva) return;
                        switch (paso++)
                        {
                            // ================= NO MOLESTAR =================
                            case 0:
                            {
                                App.Aj.Sonido = true;   // solo para mirar App.Sonido (no suena nada: no se llama a ningún sonido)
                                Ok(App.Sonido && !Sonidos.Mudo, "sin no molestar: las skins pueden sonar");
                                var nm = Bandeja.NoMolestarMenu;
                                var items = nm.DropDownItems.OfType<ToolStripMenuItem>().Select(i => i.Text).ToList();
                                Ok(items.SequenceEqual(new[] { "30 minutos", "1 hora", "2 horas", "Hasta que lo quite", "Quitar" }), "menú del icono: No molestar > " + string.Join(" / ", items));
                                ((ToolStripMenuItem)nm.DropDownItems[1]).PerformClick();   // 1 hora
                                Ok(NoMolestar.Activo && !App.Sonido && Sonidos.Mudo, "1 hora: todo callado (App.Sonido = " + App.Sonido + ")");
                                Ok(NoMolestar.Hasta == "hasta las " + DateTime.Now.AddMinutes(60).ToString("HH:mm"), "dice hasta cuándo: " + NoMolestar.Hasta);
                                App.Aj.Sonido = false;
                                Ok(p.TextoBocadillo.Contains("No molestar"), "el personaje lo dice: «" + p.TextoBocadillo + "»");
                                // ni frases sueltas ni charlas que empiezan solas
                                var idle = typeof(VentanaPanel).GetMethod("IdleTick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                                var antes = p.TextoBocadillo;
                                for (int i = 0; i < 60; i++) idle.Invoke(p, null);
                                Ok(!p.Discutiendo && p.TextoBocadillo == antes, "60 vueltas de inactividad: no habla ni empieza charlas");
                                // ni globos
                                p.Esconder(); Bandeja.UltimoGlobo = null;
                                Gratis.Avisar("Descarga terminada: prueba.mp4");
                                Ok(Bandeja.UltimoGlobo == null, "escondido y en no molestar: no sale globo");
                                p.Reaparecer(); espera = Environment.TickCount + 1500;
                                break;
                            }
                            case 1:
                                Ok(p.TextoBocadillo.Contains("No molestar"), "al volver a abrir el panel lo recuerda: «" + p.TextoBocadillo + "»");
                                Bandeja.NoMolestarMenu.DropDownItems.OfType<ToolStripMenuItem>().Last().PerformClick();   // Quitar
                                App.Aj.Sonido = true;
                                Ok(!NoMolestar.Activo && App.Sonido, "Quitar: vuelve el sonido");
                                App.Aj.Sonido = false;
                                NoMolestar.Poner(0);
                                Ok(NoMolestar.Activo && NoMolestar.Hasta == "hasta que lo quites", "«Hasta que lo quite»: " + NoMolestar.Hasta);
                                NoMolestar.Quitar();
                                p.Esconder(); Bandeja.UltimoGlobo = null; Gratis.Avisar("Descarga terminada: prueba.mp4");
                                Ok(Bandeja.UltimoGlobo != null, "sin no molestar vuelven los globos");
                                p.Reaparecer(); espera = Environment.TickCount + 800;
                                break;

                            // ================= FONDO ANIMADO =================
                            case 2:
                            {
                                Ok(App.Botones.Any(b => b.Abrir == "c00lgui:fondos") || File.Exists(Path.Combine(App.Raiz, "botones.txt")), "botón Fondos en el panel (botones de serie)");
                                var t = Herramientas.Abrir("fondos", null);
                                Ok(Fondo.Ventana != null && Fondo.Ventana.Visible, "se abre la ventana: «" + t + "»");
                                Fondo.Ventana.Left = -5000;
                                Foto(Fondo.Ventana, "1_vacia");
                                Fondo.Elegir(video);
                                Ok(Fondo.Aviso.Contains("roto"), "un MP4 roto: «" + Fondo.Aviso + "»");
                                Fondo.Elegir(gif);
                                Ok(Fondo.RutaPrevia == gif && Fondo.Aviso == "", "un GIF va a la vista previa");
                                espera = Environment.TickCount + 1200;
                                break;
                            }
                            case 3:
                            {
                                Foto(Fondo.Ventana, "2_previa");
                                App.Aj.FonPausar = false;   // aquí la pantalla puede estar tapada de ventanas: sin pausa para ver que se mueve
                                Boton("PONER").PerformClick();
                                Ok(Escritorio.Activo, "PONER DE FONDO: puesto" + (Escritorio.Error != "" ? " (" + Escritorio.Error + ")" : ""));
                                if (!Escritorio.Activo) { paso = 99; break; }
                                hFondo = Escritorio.Ventana;
                                var progman = FindWindow("Progman", null);
                                L("escritorio " + (Escritorio.Elevado ? "nuevo (Windows 11 24H2+)" : "clásico"));
                                Ok(GetParent(hFondo) == Escritorio.Padre && (!Escritorio.Elevado || Escritorio.Padre == progman), "va dentro del escritorio (hijo de " + (Escritorio.Elevado ? "Progman" : "WorkerW") + ")");
                                if (Escritorio.Elevado)
                                {
                                    Ok(GetWindow(Escritorio.Iconos, 2) == hFondo, "justo DEBAJO de los iconos");
                                    Ok((GetWindowLong(hFondo, -20) & 0x80000) != 0, "es una capa (WS_EX_LAYERED), si no Windows no la pinta");
                                }
                                GetWindowRect(hFondo, out var r);
                                Ok(IsWindowVisible(hFondo) && r.R < -3000, $"visible pero fuera de la pantalla en la prueba ({r.L},{r.T} {r.R - r.L}x{r.B - r.T})");
                                Ok(Boton("QUITAR") != null && App.Aj.FonActivo && App.Aj.FonArchivo == gif, "el botón pasa a QUITAR FONDO y se guarda en ajustes");
                                Ok(Fondo.Recientes().FirstOrDefault() == gif, "sale en RECIENTES");
                                cuadroAntes = Escritorio.CuadroActual;
                                espera = Environment.TickCount + 1500;
                                break;
                            }
                            case 4:
                            {
                                Ok(Escritorio.CuadroActual != cuadroAntes, $"el GIF se mueve (cuadro {cuadroAntes} -> {Escritorio.CuadroActual} de {Escritorio.Anim.Cuadros})");
                                Foto(Fondo.Ventana, "3_puesto");
                                using (var b = new Bitmap(960, 540)) { using (var g = Graphics.FromImage(b)) Escritorio.PintarPrevia(g, new Rectangle(0, 0, 960, 540)); b.Save(Path.Combine(Sal, "4_escritorio_cubrir.png")); }
                                Boton("AJUSTAR").PerformClick();
                                Ok(App.Aj.FonModo == "ajustar", "AJUSTAR");
                                using (var b = new Bitmap(960, 540)) { using (var g = Graphics.FromImage(b)) Escritorio.PintarPrevia(g, new Rectangle(0, 0, 960, 540)); b.Save(Path.Combine(Sal, "5_escritorio_ajustar.png")); }
                                Boton("2x").PerformClick();
                                Ok(App.Aj.FonVelocidad == 200, "VELOCIDAD 2x");
                                Boton("1x").PerformClick(); Boton("CUBRIR").PerformClick();
                                // cuánto cuesta pintar un cuadro a pantalla completa (1920x1080)
                                using (var b = new Bitmap(1920, 1080, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
                                using (var g = Graphics.FromImage(b))
                                {
                                    var sw = Stopwatch.StartNew();
                                    for (int i = 0; i < 40; i++) { Escritorio.Anim.Indice = i % Escritorio.Anim.Cuadros; Escritorio.Anim.Pintar(g, new RectangleF(0, 0, 1920, 1080), "cubrir"); }
                                    L($"pintar un cuadro a 1920x1080: {sw.Elapsed.TotalMilliseconds / 40:0.0} ms (GIF de {Escritorio.Anim.W}x{Escritorio.Anim.H}, {Escritorio.Anim.Cuadros} cuadros, {Escritorio.Anim.Bytes >> 20} MB en memoria)");
                                }
                                L("¿pausaría ahora? " + (Escritorio.MotivoParaPausar() is string m && m != "" ? m : "no, se ve el escritorio"));
                                L("otros fondos animados puestos: " + string.Join(", ", Escritorio.OtrosFondos().DefaultIfEmpty("ninguno")));
                                break;
                            }
                            case 5:
                            {
                                // un GIF grande (9 MB) y una imagen fija
                                var sw = Stopwatch.StartNew();
                                using (var a = Animacion.Cargar(grande))
                                    L($"GIF grande: {a.W}x{a.H}, {a.Cuadros} cuadros, {a.Segundos:0.0} s, carga {sw.ElapsedMilliseconds} ms, {a.Bytes >> 20} MB, {(a.EnVivo ? "al vuelo" : "en memoria")}");
                                Fondo.Elegir(png);
                                Ok(Fondo.RutaPrevia == png && Boton("PONER") != null, "una imagen fija: vista previa y PONER DE FONDO");
                                Boton("PONER").PerformClick();
                                Ok(Escritorio.Activo && Escritorio.Ventana == hFondo && Escritorio.Anim.Cuadros == 1, "cambiar de fondo usa la misma ventana");
                                Ok(Fondo.Recientes().Count == 2, "RECIENTES: 2");
                                Foto(Fondo.Ventana, "6_imagen");
                                break;
                            }
                            case 6:
                            {
                                // cerrar el programa: se quita del escritorio pero se recuerda
                                Fondo.Elegir(gif); Boton("PONER").PerformClick();
                                Herramientas.CerrarTodo();
                                Ok(!Escritorio.Activo && !IsWindow(hFondo), "al cerrar el programa se quita del escritorio");
                                Ok(App.Aj.FonActivo && App.Aj.FonArchivo == gif, "... pero se recuerda para la próxima vez");
                                Escritorio.AlArrancar();
                                Ok(Escritorio.Activo, "al abrir el programa vuelve solo");
                                hFondo = Escritorio.Ventana;
                                Herramientas.Abrir("fondos", null); Fondo.Ventana.Left = -5000;
                                Ok(Boton("QUITAR") != null, "la ventana sabe que está puesto");
                                Boton("QUITAR").PerformClick();
                                Ok(!Escritorio.Activo && !IsWindow(hFondo) && !App.Aj.FonActivo, "QUITAR FONDO: fuera y olvidado");
                                Foto(Fondo.Ventana, "7_quitado");
                                // pausa en juegos
                                App.Aj.FonPausar = true; Boton("PAUSAR").PerformClick();
                                Ok(!App.Aj.FonPausar, "PAUSAR SI NO SE VE se puede apagar");
                                Boton("PAUSAR").PerformClick();
                                break;
                            }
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
            finally
            {
                try { Escritorio.CerrarTodo(); } catch { }
                foreach (var kv in guard) Devolver(kv.Key, kv.Value);
            }
        }
    }
}
