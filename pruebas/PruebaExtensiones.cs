// Ajustes y Descargas nuevos. Partes (EXE_EXT_PARTE): a = Descargas con archivos de mentira, b = Ajustes: todos los mandos y fotos con varias skins,
// c = instalar DE VERDAD el motor, torrents y 7-Zip (cancelar, sin internet, roto y reparar), d = instalar DE VERDAD las dos IA (mover la carpeta, romper, reparar).
// Todo fuera de la pantalla y en su carpeta: bash pruebas/extensiones.sh <carpeta nueva>. c y d necesitan internet.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaExtensiones
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "ext");
        static readonly List<string> log = new List<string>(); static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static IEnumerable<Control> Todos(Control c) { foreach (Control x in c.Controls) { yield return x; foreach (var y in Todos(x)) yield return y; } }
        static void Foto(Control f, string n) { if (f == null) return; f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static async Task<bool> Hasta(Func<bool> c, int seg) { int t = Environment.TickCount; while (!c()) { if (Environment.TickCount - t > seg * 1000) return false; await Task.Delay(60); } return true; }
        static Button B(Control f, string texto) => Todos(f).OfType<Button>().FirstOrDefault(b => b.Text == texto && b.Visible);
        static Control Caja(string nombre) => Todos(VentanaAjustes.VDes).OfType<Label>().First(l => l.Text == nombre).Parent;
        static string Textos(string nombre) => string.Join(" | ", Caja(nombre).Controls.Cast<Control>().Where(c => c.Visible).Select(c => c.Text));
        static void Falso(string rel, int kb) { var p = Path.Combine(Motor.Dir, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllBytes(p, new byte[kb * 1024]); }
        static string Aj(string clave) => File.ReadAllLines(App.Ruta("ajustes.txt")).First(l => l.TrimStart('\uFEFF').StartsWith(clave + " = "));
        static async Task Skin(string s) { App.Panel.AplicarSkin(s); await Hasta(() => App.Panel.SkinNombre == s && !App.Panel.Ocupado && !App.Panel.IntroActiva, 20); await Task.Delay(400); }
        static async Task Instalada(string clave, int seg, string que)
        {
            var e = Extensiones.De(clave); bool ok = await Hasta(() => !Extensiones.Trabajando, seg);
            Ok(ok && Extensiones.Lista(e) && e.Error == "", $"{que}: {Textos(e.Nombre)}");
        }

        static async Task ParteA()
        {
            Extensiones.Probar = false;
            Falso("yt-dlp.exe", 300); Falso(@"ffmpeg\ffmpeg.exe", 900); Falso(@"ffmpeg\ffprobe.exe", 400);
            Falso(@"ia\venv\Scripts\python.exe", 2048); Falso(@"ia\python\cpython\python.exe", 1024); Falso(@"ia\fondo.ok", 1); Falso(@"ia\modelos\birefnet-lite.onnx", 3072);
            File.WriteAllText(Path.Combine(Motor.Dir, @"ia\venv\pyvenv.cfg"), "home = Z:\\otra\\carpeta\\ia\\python\\cpython\r\nversion_info = 3.12\r\n");
            VentanaAjustes.Mostrar("descargas"); Foto(VentanaAjustes.VAj, "a0_ajustes");
            B(VentanaAjustes.VAj, "Abrir Descargas").PerformClick(); var d = VentanaAjustes.VDes; await Task.Delay(1500);
            Foto(d, "a1");
            Ok(Textos("Motor de vídeos").Contains("Falta deno") && Textos("Motor de vídeos").Contains("Terminar"), "falta solo deno: " + Textos("Motor de vídeos"));
            Ok(Textos("IA: quitar fondos").Contains("✔ Listo"), "IA con la carpeta movida: se arregla sola: " + Textos("IA: quitar fondos"));
            Ok(File.ReadAllText(Path.Combine(Motor.Dir, @"ia\venv\pyvenv.cfg")).Contains(Path.Combine(Motor.Dir, @"ia\python\cpython")), "la ruta de Python apunta a la carpeta de ahora");
            Ok(Textos("Motor de torrents").Contains("No instalado"), Textos("Motor de torrents"));
            // borrar pide otro clic
            var q = B(Caja("IA: quitar fondos"), "Borrar"); q.PerformClick();
            Ok(q.Text == "Pulsa otra vez" && File.Exists(Path.Combine(Motor.Dir, @"ia\fondo.ok")), "el primer clic no borra");
            q.PerformClick(); Ok(!Directory.Exists(Path.Combine(Motor.Dir, "ia")), "el segundo borra la IA y Python"); Ok(!q.Visible, "y Borrar desaparece");
            // el motor del PC (lo que le pasaba al usuario): con las cosas en el PC, sale listo
            Environment.SetEnvironmentVariable("EXE_MOTOR_SOLO", null); Falso("deno.exe", 10); File.Delete(Motor.YtPropio); Directory.Delete(Path.Combine(Motor.Dir, "ffmpeg"), true); await Task.Delay(700);
            if (Motor.Yt != "" && Motor.Fp != "") Ok(Textos("Motor de vídeos").Contains("✔ Listo: usa yt-dlp y ffmpeg de tu PC"), "yt-dlp y ffmpeg del PC: " + Textos("Motor de vídeos"));
            Foto(d, "a2_del_pc"); Environment.SetEnvironmentVariable("EXE_MOTOR_SOLO", "1"); File.Delete(Motor.DePropio);
            // restos de una IA cancelada
            Falso(@"ia\uv.exe", 5000); Extensiones.Medir(); await Task.Delay(900); Ok(B(d, "Borrar restos") != null, "una IA a medias se puede limpiar"); Foto(d, "a3_restos");
            B(d, "Borrar restos").PerformClick(); Ok(!Directory.Exists(Path.Combine(Motor.Dir, "ia")), "restos borrados");
            // si el Taller está ocupado... la cola espera (el motor, no)
            d.Close(); Ok(VentanaAjustes.VDes == null, "se cierra");
        }

        static async Task ParteB()
        {
            var p = App.Panel; VentanaAjustes.Mostrar(); var a = VentanaAjustes.VAj;
            Ok(a.Left < -1000, "se abre fuera de la pantalla");
            var claves = Todos(a).Where(c => c.Tag is string t && typeof(Ajustes).GetField(t) != null).ToList();
            L("ajustes en la ventana: " + string.Join(", ", claves.Select(c => c.Tag)));
            foreach (var c in claves.Where(c => (string)c.Tag != "Tamano" && (string)c.Tag != "VozMagica" && (string)c.Tag != "Sonido"))
            {
                var cl = (string)c.Tag; string antes = Aj(cl);
                if (c is Interruptor i) { i.Checked = !i.Checked; var m = Aj(cl); i.Checked = !i.Checked; Ok(m != antes && Aj(cl) == antes, cl + ": " + m + " y vuelve"); }
                else if (c is Deslizador d) { int v = d.Valor; d.Valor = 60; var m = Aj(cl); d.Valor = v; Ok(m == cl + " = 60" && Aj(cl) == cl + " = " + v, cl + " = 60 y vuelve"); }
                else if (c is Opciones o) { int v = o.Elegido; bool bien = true; for (int k = 0; k < o.Textos.Length; k++) { o.Elegido = k; bien &= o.Elegido == k; } o.Elegido = v; Ok(bien && Aj(cl) == antes, cl + ": " + string.Join("/", o.Textos)); }
            }
            Ok(claves.Count >= 24, claves.Count + " ajustes");
            // cambiar en otro sitio se ve aquí
            Sentado.Poner("nunca"); VentanaAjustes.IrA("barra"); Ok(((Opciones)claves.First(c => (string)c.Tag == "Sentado")).Elegido == 2, "cambiado desde el icono: se ve en Ajustes"); Sentado.Poner("escondido");
            // Inicio: con la carpeta de mentira
            var ini = (Interruptor)claves.First(c => (string)c.Tag == "Inicio"); var ci = Environment.GetEnvironmentVariable("EXE_INICIO");
            ini.Checked = true; Ok(File.Exists(Path.Combine(ci, "ASSISTENTE-O-NS.lnk")), "abrir al encender: crea el acceso directo"); ini.Checked = false; Ok(!File.Exists(Path.Combine(ci, "ASSISTENTE-O-NS.lnk")), "y lo quita");
            var tapon = Path.Combine(ci, "tapon.txt"); File.WriteAllText(tapon, ""); Environment.SetEnvironmentVariable("EXE_INICIO", tapon); ini.Checked = true;
            Ok(!ini.Checked && !App.Aj.Inicio, "si Windows no deja, el interruptor vuelve a su sitio"); Environment.SetEnvironmentVariable("EXE_INICIO", ci);
            // no molestar
            VentanaAjustes.IrA("sonido"); var nm = Todos(a).OfType<Opciones>().First(o => o.Text.StartsWith("No molestar")); nm.Elegido = 2; Ok(NoMolestar.Activo, "no molestar 2 horas"); await Task.Delay(1200); Ok(nm.Elegido == 2, "sigue en 2 horas"); NoMolestar.Quitar(); await Task.Delay(1300); Ok(nm.Elegido == 0, "quitado desde fuera: se ve");
            // volver a como venía
            App.Aj.Charla = "nunca"; App.Aj.Opacidad = 50; VentanaAjustes.IrA("ayuda"); var bs = B(a, "Volver a como venía"); bs.PerformClick(); Ok(App.Aj.Opacidad == 50, "primer clic no hace nada"); bs.PerformClick(); await Task.Delay(300);
            Ok(App.Aj.Opacidad == 100 && App.Aj.Charla == "normal", "segundo clic: todo como venía"); App.Aj.Sonido = false; App.Aj.Intros = false; App.Aj.Charla = "nunca"; App.Aj.Invitados = false;
            // tamaños
            var tam = (Opciones)claves.First(c => (string)c.Tag == "Tamano"); int w0 = p.Width; await Hasta(() => !p.Ocupado, 10); VentanaAjustes.IrA("panel"); tam.Elegido = 3; await Hasta(() => VentanaAjustes.VAj != null && VentanaAjustes.VAj != a, 5); await Task.Delay(600);
            a = VentanaAjustes.VAj; Ok(p.Width > w0 && App.Aj.Tamano == 1.8, "Enorme: " + p.Width + " y Ajustes " + a.Width + "x" + a.Height); Foto(a, "b_enorme");
            var alto = Screen.PrimaryScreen.WorkingArea.Height; Ok(a.Height <= alto, $"Ajustes Enorme cabe en la pantalla ({a.Height} de {alto})");
            VentanaAjustes.MostrarDescargas(); await Task.Delay(1000); Foto(VentanaAjustes.VDes, "b_enorme_descargas"); Ok(VentanaAjustes.VDes.Height <= alto, $"Descargas Enorme cabe ({VentanaAjustes.VDes.Height})");
            await Hasta(() => !p.Ocupado, 10); Todos(a).OfType<Opciones>().First(o => (string)o.Tag == "Tamano").Elegido = 1; await Hasta(() => VentanaAjustes.VAj != null && VentanaAjustes.VAj != a, 5); await Task.Delay(500);
            // fotos
            foreach (var s in new[] { "c00lgui", "SeaDrive", "Static Miku", "Mikaela", "Angela" })
            {
                VentanaAjustes.CerrarAjustes(); VentanaAjustes.VDes?.Close(); await Skin(s); VentanaAjustes.Mostrar("panel"); a = VentanaAjustes.VAj; await Task.Delay(200);
                foreach (var pg in s == "c00lgui" || s == "SeaDrive" ? new[] { "panel", "personaje", "sonido", "barra", "voz", "inicio", "descargas", "gasta", "ayuda" } : new[] { "panel", "voz" }) { VentanaAjustes.IrA(pg); Foto(a, "b_" + s + "_" + pg); }
                VentanaAjustes.MostrarDescargas(); await Task.Delay(700); Foto(VentanaAjustes.VDes, "b_" + s + "_zdescargas");
            }
        }

        static async Task ParteC()
        {
            VentanaAjustes.MostrarDescargas(); var d = VentanaAjustes.VDes; const string M = "Motor de vídeos";
            var proxy = WebRequest.DefaultWebProxy; WebRequest.DefaultWebProxy = new WebProxy("http://127.0.0.1:9");
            B(Caja(M), "Descargar").PerformClick(); await Hasta(() => !Extensiones.Trabajando, 60);
            Ok(Extensiones.De("motor").Error != "" && Textos(M).Contains("Reintentar"), "sin internet: " + Textos(M)); Foto(d, "c1_sin_internet"); WebRequest.DefaultWebProxy = proxy;
            // de verdad, y cancelar a mitad de ffmpeg
            B(Caja(M), "Reintentar").PerformClick(); await Hasta(() => Extensiones.Detalle(Extensiones.De("motor")).Contains("ffmpeg") && Descargador.Avance > 0.1, 60);
            Foto(d, "c2_bajando"); L("a mitad: " + Textos(M)); B(Caja(M), "Cancelar").PerformClick(); await Task.Delay(700);
            Ok(!Extensiones.Trabajando && Textos(M).Contains("Falta ffmpeg y deno") && Extensiones.De("motor").Error == "", "cancelado: " + Textos(M));
            B(d, "Bajar todo lo que falta").PerformClick(); Extensiones.Cancelar(Extensiones.De("fondo")); Extensiones.Cancelar(Extensiones.De("voz"));
            int t = Environment.TickCount; await Hasta(() => !Extensiones.Trabajando, 170); Ok(Extensiones.Lista(Extensiones.De("motor")) && Aria2.Hay, $"motor y torrents instalados en {(Environment.TickCount - t) / 1000} s");
            await Hasta(() => !Extensiones.Revisando, 60); await Task.Delay(600); foreach (var e in Extensiones.Todas) L("  " + Textos(e.Nombre)); Foto(d, "c3_listo");
            Ok(Extensiones.Versiones(Extensiones.De("motor")).Split('·').Length == 3, "los tres arrancan: " + Extensiones.Versiones(Extensiones.De("motor")));
            Ok(!Directory.GetFileSystemEntries(Motor.Dir, "_*").Any(), "sin restos en la carpeta");
            // 7-Zip propio (el PC ya tiene: se baja a mano)
            bool? s7 = null; Siete.Instalar(null, ok => s7 = ok); await Hasta(() => s7 != null, 60); Ok(s7 == true && Siete.Exe == Siete.Propio, "7-Zip bajado: " + Siete.Exe);
            // roto: ffmpeg sin una de sus dll y yt-dlp estropeado
            foreach (var x in Directory.GetFiles(Path.Combine(Motor.Dir, "ffmpeg"), "avcodec*.dll")) File.Delete(x);
            B(d, "Comprobar").PerformClick(); await Hasta(() => !Extensiones.Revisando, 90); await Task.Delay(600); Ok(Textos(M).Contains("Reparar"), "ffmpeg roto se nota: " + Textos(M)); Foto(d, "c4_roto");
            B(Caja(M), "Reparar").PerformClick(); await Instalada("motor", 120, "reparado"); await Hasta(() => !Extensiones.Revisando, 60);
            B(Caja(M), "Actualizar").PerformClick(); await Task.Delay(300); L("actualizando: " + Textos(M)); await Instalada("motor", 90, "actualizar");
            foreach (var c in new[] { "motor", "torrent", "7zip" }) { await Hasta(() => !Extensiones.Revisando, 60); var mal = Extensiones.Borrar(Extensiones.De(c)); Ok(mal == null && !Extensiones.Propia(Extensiones.De(c)), "borrar " + c + ": " + (mal ?? "bien")); }
        }

        static async Task ParteD()
        {
            VentanaAjustes.MostrarDescargas(); var d = VentanaAjustes.VDes; int t = Environment.TickCount;
            Extensiones.Instalar(Extensiones.De("voz")); Extensiones.Instalar(Extensiones.De("fondo")); await Task.Delay(9000); Foto(d, "d1_bajando"); L("a mitad: " + Textos("IA: separar voces") + " // " + Textos("IA: quitar fondos"));
            Ok(!Extensiones.EnCurso(Extensiones.De("fondo")) || Extensiones.Lista(Extensiones.De("voz")), "de una en una");
            await Instalada("voz", 280, "voz"); await Instalada("fondo", 5, "fondo"); L($"las dos en {(Environment.TickCount - t) / 1000} s");
            await Hasta(() => !Extensiones.Revisando, 60); Ok(!Taller.IaRota && EdiIa.Lista(), "la IA arranca y el Editor la ve"); await Task.Delay(800); Foto(d, "d2_listo");
            // mover la carpeta
            var otra = Motor.Dir + "_movida"; Directory.Move(Motor.Dir, otra); Environment.SetEnvironmentVariable("EXE_MOTOR", otra);
            Extensiones.Revisar(true); await Hasta(() => !Extensiones.Revisando, 90); Ok(Extensiones.Lista(Extensiones.De("voz")) && !Taller.IaRota, "movida de carpeta: sigue arrancando");
            // romper un paquete
            Directory.Delete(Path.Combine(otra, @"ia\venv\Lib\site-packages\numpy"), true); Extensiones.Revisar(true); await Hasta(() => !Extensiones.Revisando, 90); await Task.Delay(600);
            Ok(Textos("IA: separar voces").Contains("Reparar"), "paquete roto se nota: " + Textos("IA: separar voces")); Foto(d, "d3_rota");
            Extensiones.Instalar(Extensiones.De("voz")); await Instalada("voz", 200, "reparada"); await Hasta(() => !Extensiones.Revisando, 60); Ok(Extensiones.Lista(Extensiones.De("fondo")), "y la otra también vale");
            Ok(Extensiones.Borrar(Extensiones.De("voz")) == null && Extensiones.Lista(Extensiones.De("fondo")), "borrar voz deja fondo"); Ok(Extensiones.Borrar(Extensiones.De("fondo")) == null && !Directory.Exists(Path.Combine(otra, "ia")), "borrar la última se lleva Python");
        }

        // e = solo mirar: EXE_MOTOR apunta a unas herramientas de verdad y no se toca nada
        static async Task ParteE()
        {
            VentanaAjustes.MostrarDescargas(); await Task.Delay(1500); await Hasta(() => !Extensiones.Revisando, 90); await Task.Delay(1500);
            foreach (var e in Extensiones.Todas) { L("  " + Textos(e.Nombre)); Ok(Extensiones.Lista(e), e.Nombre + " listo"); }
            Foto(VentanaAjustes.VDes, "e_real");
        }

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); var parte = Environment.GetEnvironmentVariable("EXE_EXT_PARTE") ?? "a";
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1"); Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1"); Environment.SetEnvironmentVariable("EXE_TOR_DATOS", Path.Combine(Sal, "tor"));
            var ini = Path.Combine(Sal, "inicio"); Directory.CreateDirectory(ini); Environment.SetEnvironmentVariable("EXE_INICIO", ini);
            if (parte != "b" && parte != "e") Environment.SetEnvironmentVariable("EXE_MOTOR_SOLO", "1");
            if (Environment.GetEnvironmentVariable("EXE_MOTOR") == null) Environment.SetEnvironmentVariable("EXE_MOTOR", Path.Combine(App.Raiz, "herramientas"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
            Programa.Iniciar();
            App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; App.Aj.Guardar();
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false);
            var reloj = new Timer { Interval = 300 };
            reloj.Tick += async (s, e) =>
            {
                p.Location = new Point(-5000, 100);
                if (p.AvisoAbierto) { Todos(p).OfType<Button>().First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                if (p.Ocupado || p.IntroActiva) return;
                reloj.Stop();
                try { await (parte == "a" ? ParteA() : parte == "b" ? ParteB() : parte == "c" ? ParteC() : parte == "d" ? ParteD() : ParteE()); }
                catch (Exception ex) { fallos++; L("EXCEPCIÓN " + ex); }
                L(File.Exists(errores) ? "ERRORES INTERNOS:\n" + File.ReadAllText(errores) : "0 errores internos"); L("FALLOS " + fallos);
                VentanaAjustes.VDes?.Close(); VentanaAjustes.CerrarAjustes(); Herramientas.CerrarTodo(); Bandeja.Quitar(); p.Close(); Application.ExitThread();
            };
            p.Shown += (s, e) => reloj.Start(); Application.Run(p);
        }
    }
}
