// Prueba de "Drivers y actualizaciones": con datos de mentira (EXE_DRV_FALSO: drivers viejos, un aparato con el error 28,
// una gráfica virtual y un driver pendiente en Windows Update) con 3 skins, y luego una lectura de verdad de este PC
// (las capturas de este PC van a %TEMP%, nunca al repo). Todo fuera de la pantalla y sin sonido.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaDrivers
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "drivers");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }
        static void Foto(Control f, string n)
        {
            using (var b = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
                b.Save(Path.Combine(Sal, n + ".png"), ImageFormat.Png);
            }
        }
        static void Rueda(int veces)
        {
            var l = Drivers.Ventana.Controls.OfType<PictureBox>().First();
            var m = typeof(Control).GetMethod("OnMouseWheel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int i = 0; i < veces; i++) m.Invoke(l, new object[] { new MouseEventArgs(MouseButtons.None, 0, 10, 10, -120) });
            l.Refresh();
        }

        const string Falso = @"{""graficas"":[
 {""nombre"":""NVIDIA GeForce RTX 3060"",""version"":""31.0.15.3623"",""fecha"":""2023-06-20"",""fabricante"":""NVIDIA"",""pnp"":""PCI\\VEN_10DE&DEV_2504""},
 {""nombre"":""Meta Virtual Monitor"",""version"":""1.0.0.0"",""fecha"":""2022-01-01"",""fabricante"":""Meta"",""pnp"":""ROOT\\DISPLAY\\0000""}],
 ""otros"":[
 {""clase"":""MEDIA"",""nombre"":""Realtek High Definition Audio"",""version"":""6.0.9235.1"",""fecha"":""2021-09-10"",""fabricante"":""Realtek""},
 {""clase"":""NET"",""nombre"":""Intel(R) Wi-Fi 6 AX201 160MHz"",""version"":""23.60.0.10"",""fecha"":""2026-10-02"",""fabricante"":""Intel Corporation""}],
 ""placa"":{""fabricante"":""ASUSTeK COMPUTER INC."",""modelo"":""TUF GAMING B550-PLUS""},
 ""bios"":{""fabricante"":""American Megatrends Inc."",""version"":""2803"",""fecha"":""2022-04-21""},
 ""cpu"":{""nombre"":""AMD Ryzen 5 5600X 6-Core Processor"",""fabricante"":""AuthenticAMD""},
 ""problemas"":[{""nombre"":""Controlador de comunicaciones PCI simple"",""codigo"":28,""clase"":""""},{""nombre"":""Mando USB"",""codigo"":45,""clase"":""HIDClass""},{""nombre"":""Bluetooth"",""codigo"":43,""clase"":""Bluetooth""}],
 ""wu"":[{""titulo"":""NVIDIA - Display - 32.0.15.6094"",""tipo"":2,""kb"":"""",""tam"":812000000},{""titulo"":""Actualización acumulativa para Windows 11 (KB5099999)"",""tipo"":1,""kb"":""5099999"",""tam"":95000000}]}";

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                // ---- 1. datos de mentira ----
                Ok(Botones.DeSerie.Any(b => b.Abrir == "c00lgui:drivers"), "botón Drivers en los de serie");
                Ok(Voz.Ordenes().Any(o => o.Frases.Contains("abre los drivers")), "orden de voz «abre los drivers»");
                Herramientas.Abrir("drivers", null);
                var v = Drivers.Ventana; v.Location = new Point(-5000, 100);
                await Task.Delay(600);
                Foto(v, "1_buscando");
                Ok(await Esperar(() => Drivers.CompListo && Drivers.WuListo, 15000), "lee el JSON de mentira");
                await Task.Delay(300);
                Ok(Drivers.Comp.Any(c => c.Nombre.StartsWith("Meta") && c.Virtual), "Meta Virtual Monitor = virtual");
                Ok(Drivers.Comp.Any(c => c.Nombre.Contains("RTX") && c.Viejo && c.Url.Contains("nvidia.com")), "NVIDIA vieja con su web oficial");
                Ok(Drivers.Comp.Any(c => c.Clase == "AUDIO" && c.Viejo && c.Url.Contains("realtek")), "Realtek viejo");
                Ok(Drivers.Comp.Any(c => c.Clase == "RED" && !c.Viejo), "Intel Wi-Fi al día");
                Ok(Drivers.Comp.Any(c => c.Clase == "PLACA BASE" && c.Url.Contains("asus.com")), "placa ASUS → web de ASUS");
                Ok(Drivers.Problemas.Count == 2 && Drivers.Problemas.Any(x => x.Codigo == 28), "aparatos con problemas: 28 y 43 (el 45 no cuenta)");
                Ok(Drivers.Wu.Count(w => w.Driver) == 1 && Drivers.Wu.Count == 2, "Windows Update: 1 driver + 1 más");
                Ok(Drivers.Pendientes == 6, "resumen: 6 cosas (2 WU + 2 viejos + 2 problemas): " + Drivers.Pendientes);
                // INSTALAR TODO: simulado (EXE_DRV_FALSO puesto: no se instala nada de verdad)
                Ok(Drivers.Simulado, "instalar en modo simulado");
                await Task.Delay(300);
                var bi = Drivers.Ventana.Controls.OfType<Button>().FirstOrDefault(b => b.Text == "INSTALAR TODO");
                Ok(bi != null && bi.Visible, "botón INSTALAR TODO visible con actualizaciones pendientes");
                if (bi != null && Drivers.Simulado)
                {
                    bi.PerformClick(); await Task.Delay(300);
                    Ok(bi.Text.Contains("SEGURO"), "el primer clic pide confirmar: " + bi.Text);
                    Foto(Drivers.Ventana, "1b_confirmar");
                    bi.PerformClick();
                    Ok(await Esperar(() => Drivers.CompListo && Drivers.WuListo && bi.Text == "INSTALAR TODO", 15000), "instalación simulada y vuelve a mirar");
                }
                foreach (var n in new[] { "c00lgui", "SeaDrive", "Static Miku" })
                {
                    if (!App.Skins.ContainsKey(n)) { L("no está la skin " + n); continue; }
                    if (p.SkinNombre != n) p.AplicarSkin(n);
                    await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 20000);
                    await Task.Delay(700);
                    Drivers.Ventana.Refresh();
                    Foto(Drivers.Ventana, "2_falso_" + n.Replace(" ", "_"));
                    Rueda(6);
                    Foto(Drivers.Ventana, "3_falso_abajo_" + n.Replace(" ", "_"));
                    Rueda(-20);
                }
                // ---- 2. este PC de verdad ----
                Environment.SetEnvironmentVariable("EXE_DRV_FALSO", null);
                Drivers.Mirar();
                await Task.Delay(1500);
                Foto(Drivers.Ventana, "4_real_buscando");
                Ok(await Esperar(() => Drivers.CompListo, 90000), "componentes de este PC leídos");
                L("  error componentes: " + (Drivers.ErrComp == "" ? "(ninguno)" : Drivers.ErrComp));
                foreach (var c in Drivers.Comp) L($"  {c.Clase}{(c.Virtual ? " (virtual)" : "")}: {c.Nombre} · {c.Version} · {c.Fecha}{(c.Viejo ? " · VIEJO" : "")} · {c.Url}");
                foreach (var x in Drivers.Problemas) L($"  PROBLEMA {x.Codigo}: {x.Nombre}");
                Ok(Drivers.Comp.Any(c => c.Clase == "GRÁFICA"), "hay al menos una gráfica");
                Ok(Drivers.Comp.Any(c => c.Clase == "BIOS" && c.Version.Length > 0), "BIOS leída");
                Foto(Drivers.Ventana, "5_real_componentes");
                Ok(await Esperar(() => Drivers.WuListo, 200000), "Windows Update contestó (o se explicó el error)");
                L("  error WU: " + (Drivers.ErrWu == "" ? "(ninguno)" : Drivers.ErrWu));
                foreach (var w in Drivers.Wu) L($"  WU {(w.Driver ? "DRIVER" : "otra")}: {w.Titulo}");
                L("  resumen: " + Drivers.Pendientes + " cosas");
                await Task.Delay(300);
                Foto(Drivers.Ventana, "6_real");
                Rueda(6); Foto(Drivers.Ventana, "7_real_abajo");
            }
            catch (Exception ex) { fallos++; L("excepción: " + ex); }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
                p.Close();
                Application.ExitThread();
            }
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
            if (File.Exists(errores)) File.Move(errores, Path.Combine(Path.GetTempPath(), "exe_errores_viejo_" + DateTime.Now.ToString("HHmmss") + ".txt"));
            var falso = Path.Combine(Sal, "falso.json"); File.WriteAllText(falso, Falso);
            Environment.SetEnvironmentVariable("EXE_DRV_FALSO", falso);
            Environment.SetEnvironmentVariable("EXE_DRV_ESPERA", "2500");
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-drivers");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                bool empezado = false;
                var reloj = new Timer { Interval = 300 };
                reloj.Tick += (s, e) =>
                {
                    var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR"));
                    if (cont != null) { cont.PerformClick(); return; }
                    if (!empezado && !p.Ocupado && !p.IntroActiva) { empezado = true; reloj.Stop(); _ = Pasos(p); }
                };
                p.Shown += (s, e) => reloj.Start();
                Application.Run(p);
            }
            finally { foreach (var kv in guard) Devolver(kv.Key, kv.Value); Bandeja.Quitar(); }
        }
    }
}
