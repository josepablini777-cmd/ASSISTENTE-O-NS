// Prueba: comandos de voz. Sin micrófono ni tecla global (EXE_VOZ_PRUEBA), fuera de la pantalla y sin sonido.
// - Emular: el texto pasa por la gramática de verdad (lo que se puede decir) y se hace la orden.
// - Voz de verdad: la voz de Windows (Helena, es-ES) dice las órdenes a un .wav y el reconocedor lo "oye".
// compilar.ps1 -Salida pruebas\bin\PruebaVoz.exe -Extra pruebas\PruebaVoz.cs -Main Exe.Pruebas.PruebaVoz
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaVoz
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "voz");
        static readonly List<string> log = new List<string>();
        static int fallos;
        static void L(string t) { lock (log) { log.Add(DateTime.Now.ToString("HH:mm:ss ") + t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); } }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLA ") + t); }
        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        static void Devolver(string p, byte[] b) { if (b != null) File.WriteAllBytes(p, b); else if (File.Exists(p)) File.Delete(p); }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(100); } return true; }

        // "di" con la voz de Windows y lo deja en un .wav (no suena: va a un archivo)
        static string Wav(string frase, int n)
        {
            var w = Path.Combine(Sal, $"voz_{n}.wav");
            using (var s = new SpeechSynthesizer())
            {
                var es = s.GetInstalledVoices().Select(v => v.VoiceInfo).FirstOrDefault(v => v.Culture.Name.StartsWith("es"));
                if (es != null) s.SelectVoice(es.Name);
                s.Rate = -1;
                s.SetOutputToWaveFile(w, new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
                s.Speak(frase);
            }
            return w;
        }
        // lo mismo pero en crudo (16 kHz, 16 bits, mono), como lo da el micro
        static byte[] Pcm(string frase)
        {
            using (var s = new SpeechSynthesizer())
            using (var ms = new MemoryStream())
            {
                var es = s.GetInstalledVoices().Select(v => v.VoiceInfo).FirstOrDefault(v => v.Culture.Name.StartsWith("es"));
                if (es != null) s.SelectVoice(es.Name);
                s.Rate = -1;
                s.SetOutputToAudioStream(ms, new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
                s.Speak(frase);
                s.SetOutputToNull();
                return ms.ToArray();
            }
        }
        static async Task<string> Oir(VentanaPanel p, string frase, int n)
        {
            await Esperar(() => !p.Ocupado && !p.IntroActiva, 15000);
            Voz.Ultimo = "";
            Voz.Entrada(Wav(frase, n));
            await Esperar(() => !Voz.Escuchando, 15000);
            await Task.Delay(300);
            L($"  dicho «{frase}» → entendido «{Voz.Ultimo}» / aviso «{VozAviso.Texto}»");
            return Voz.Ultimo;
        }

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                Ok(Voz.Reconocedor() != null, "Windows tiene reconocimiento de voz en español: " + Voz.Reconocedor()?.Culture.Name);
                var nombres = p.Grid.Controls.OfType<Button>().Where(x => x.Tag is BotonDef).Select(x => ((BotonDef)x.Tag).Nombre).ToList();
                Ok(nombres.Contains("Comandos de voz") || App.Botones.Any(b => b.Abrir == "c00lgui:voz"), "el panel tiene el botón «Comandos de voz»");
                var ord = Voz.Ordenes();
                var frases = ord.SelectMany(o => o.Frases).ToList();
                L($"info: {ord.Count} órdenes, {frases.Count} frases");
                Ok(frases.Contains("abre github") && frases.Contains("cambia a angela") && frases.Contains("cambia a cool gui") && !frases.Contains("cambia a zodiac"),
                    "hay una orden por botón y por skin (sin las archivadas)");

                // ===== lo que se puede decir (gramática) =====
                Ok(Voz.Emular("me gustan las patatas fritas") == null, "una frase que no es orden no se entiende");
                var t = Voz.Emular("abre el escáner");
                Ok(t != null && Voz.Hacer(t) && Escaner.Ventana != null, $"«abre el escáner» → abre el escáner ({t})");
                Escaner.CerrarTodo();
                t = Voz.Emular("qué hora es");
                Ok(t != null && Voz.Hacer(t) && VozAviso.Texto.Contains("Son las"), "«qué hora es» → " + VozAviso.Texto);
                t = Voz.Emular("no molestar");
                Ok(t != null && Voz.Hacer(t) && NoMolestar.Activo, "«no molestar» → activado");
                t = Voz.Emular("ya puedes molestar");
                Ok(t != null && Voz.Hacer(t) && !NoMolestar.Activo, "«ya puedes molestar» → quitado");
                t = Voz.Emular("oye cool gui escóndete");
                Ok(t != null && Voz.Hacer(t) && p.Escondido, "«oye cool gui, escóndete» (con palabra mágica) → escondido");
                t = Voz.Emular("oye cul aparece");
                Ok(t != null && Voz.Hacer(t) && !p.Escondido, "«oye cul, aparece» (la forma corta) → vuelve");
                foreach (var forma in new[] { "oye cool", "oye kul gui", "oye panel", "hey cool", "oye cool guy" })
                    Ok(Voz.Emular(forma + " qué hora es") != null, $"la palabra mágica «{forma}» vale");
                Ok(Voz.Emular("cambia a culgui") != null && Voz.Emular("vuelve a la de siempre") != null && Voz.Emular("cambia a la normal") != null, "«cambia a culgui» / «vuelve a la de siempre» / «cambia a la normal» se entienden");
                Ok(Voz.Emular("cambia a cul") == null, "«cambia a cul» a secas ya no vale (se confundía con Kalo)");
                // v8.1: órdenes nuevas (solo se entienden: no se tocan el volumen ni las ventanas de verdad)
                foreach (var nueva in new[] { "sube el volumen", "baja el volumen", "quita el sonido", "haz una captura", "abre el administrador de tareas", "cierra el navegador" })
                    Ok(Voz.Emular(nueva) != null, $"orden nueva «{nueva}» se entiende");
                t = Voz.Emular("qué día es");
                Ok(t != null && Voz.Hacer(t) && VozAviso.Texto.StartsWith("Hoy es"), "«qué día es» → " + VozAviso.Texto);
                t = Voz.Emular("escóndete");
                Voz.Hacer(t);
                t = Voz.Emular("aparece");
                Ok(t != null && Voz.Hacer(t) && !p.Escondido, "«aparece» → vuelve");
                p.Location = new Point(-5000, 100);
                await Esperar(() => !p.Ocupado && !p.IntroActiva, 15000);
                t = Voz.Emular("cambia a Angela");
                Ok(t != null && Voz.Hacer(t), "«cambia a Angela» se entiende");
                await Esperar(() => p.SkinNombre == "Angela" && !p.Ocupado, 15000);
                Ok(p.SkinNombre == "Angela", "→ la skin es Angela");
                await Esperar(() => !p.Ocupado && !p.IntroActiva, 15000);
                t = Voz.Emular("cambia a cool gui");
                Ok(t != null && Voz.Hacer(t), "«cambia a cool gui» se entiende");
                await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado, 15000);
                Ok(p.SkinNombre == "c00lgui", "→ vuelve a c00lgui");
                t = Voz.Emular("pausa la música");
                Ok(t != null && Voz.Hacer(t), "«pausa la música» sin música no rompe nada");
                t = Voz.Emular("qué puedo decir");
                Ok(t != null && Voz.Hacer(t) && VozVentana.Ventana != null && VozVentana.Ventana.Visible, "«qué puedo decir» → abre la lista");
                VozVentana.Ventana.Location = new Point(-5000, 100);
                await Task.Delay(500);
                Foto(VozVentana.Ventana, "1_ventana");

                // ===== voz de verdad (la voz de Windows en un .wav) =====
                int n = 0;
                Ok(await Oir(p, "abre los fondos", ++n) == "abre los fondos" && Fondo.Ventana != null, "VOZ: «abre los fondos» → abre Fondos");
                Fondo.CerrarTodo();
                Ok((await Oir(p, "cambia a Kalo", ++n)).ToLowerInvariant() == "cambia a kalo", "VOZ: «cambia a Kalo»");
                await Esperar(() => p.SkinNombre == "Kalo" && !p.Ocupado, 15000);
                Ok(p.SkinNombre == "Kalo", "→ la skin es Kalo");
                Ok((await Oir(p, "siguiente canción", ++n)) == "siguiente canción", "VOZ: «siguiente canción»");
                Ok((await Oir(p, "qué hora es", ++n)) == "qué hora es", "VOZ: «qué hora es»");
                var ventanaAviso = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.GetType().Name == "Ventanita");
                if (ventanaAviso != null) Foto(ventanaAviso, "2_aviso_hecho");
                var yt = await Oir(p, "busca en YouTube música de Minecraft", ++n);
                Ok(yt.ToLowerInvariant().StartsWith("busca en youtube") && YouTube.Ventana != null, "VOZ: «busca en YouTube …» → abre el Browser integrado (" + yt + ")");
                if (YouTube.Ventana != null)
                {
                    await Esperar(() => YouTube.Vista != null && YouTube.Vista.Listo && YouTube.Vista.Direccion.Contains("search_query"), 30000);
                    L("  el browser fue a: " + YouTube.Vista?.Direccion);
                    Ok((YouTube.Vista?.Direccion ?? "").Contains("search_query=m%C3%BAsica"), "→ busca lo dicho en YouTube (los nombres en inglés pueden salir «a la española»)");
                    YouTube.CerrarTodo();
                }
                // por el mismo camino que el micro (Micro.Flujo → reconocimiento)
                await Esperar(() => !p.Ocupado && !p.IntroActiva, 15000);
                Voz.Ultimo = "";
                Voz.EntradaFlujo(Pcm("oye cul, vuelve a la de siempre"));
                await Esperar(() => !Voz.Escuchando, 15000);
                await Task.Delay(300);
                L($"  por el camino del micro: «oye cul, vuelve a la de siempre» → «{Voz.Ultimo}»");
                await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado, 15000);
                Ok(p.SkinNombre == "c00lgui", "VOZ por el camino del micro: «oye cul, vuelve a la de siempre» → c00lgui");
                // y «cambia a cul gui» con voz de verdad (antes «cul» se confundía con Kalo)
                Voz.Hacer("cambia a Kalo");
                await Esperar(() => p.SkinNombre == "Kalo" && !p.Ocupado && !p.IntroActiva, 15000);
                Voz.Ultimo = "";
                Voz.EntradaFlujo(Pcm("cambia a culgui"), true);   // a ritmo de micro de verdad (trozos de 50 ms)
                await Esperar(() => !Voz.Escuchando, 15000);
                await Task.Delay(300);
                L($"  por el camino del micro: «cambia a culgui» → «{Voz.Ultimo}»");
                await Esperar(() => p.SkinNombre == "c00lgui" && !p.Ocupado, 15000);
                Ok(p.SkinNombre == "c00lgui", "VOZ a ritmo de micro de verdad: «cambia a culgui» → c00lgui (no Kalo)");
                var nada = await Oir(p, "hoy hace muy buen tiempo en la playa", ++n);
                Ok(nada == "" && VozAviso.Texto.StartsWith("✖"), "VOZ: una frase cualquiera no hace nada (" + VozAviso.Texto + ")");
                // el aviso mientras escucha
                VozAviso.Escucho();
                await Task.Delay(400);
                ventanaAviso = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.GetType().Name == "Ventanita");
                Ok(ventanaAviso != null && ventanaAviso.Left <= -4000, "el aviso «te escucho» sale (fuera de la pantalla en la prueba)");
                if (ventanaAviso != null) Foto(ventanaAviso, "3_aviso_escucho");
                VozAviso.Poner("✔ listo", false);

                // ===== el micrófono de verdad: un segundo, sin guardar nada =====
                var micros = Micro.Lista();
                L("info: micros que ve Windows: " + string.Join(" | ", micros));
                VozVentana.Mostrar();
                VozVentana.Ventana.Location = new Point(-5000, 100);
                VozVentana.Probar(true);
                await Task.Delay(1500);
                Ok(!VozVentana.Probando || Micro.Bytes > 16000, $"PROBAR MICRO: llega audio del micro ({Micro.Bytes} bytes en 1,5 s, nivel {Micro.Nivel:0.00}, ceros={Micro.Mudo}) problema='{Micro.Problema}'");
                Foto(VozVentana.Ventana, "4_probar_micro");
                VozVentana.Probar(false);
                Ok(!Micro.Abierto, "al parar la prueba, el micro se cierra");
                if (micros.Count > 0)
                {
                    App.Aj.VozMicro = micros[0];
                    VozVentana.Ventana.Hide(); VozVentana.Mostrar(); VozVentana.Ventana.Location = new Point(-5000, 100);
                    VozVentana.Probar(true);
                    await Task.Delay(1000);
                    Ok(Micro.Abierto && Micro.Bytes > 8000, $"eligiendo «{micros[0]}» también llega audio ({Micro.Bytes} bytes)");
                    VozVentana.Probar(false);
                    App.Aj.VozMicro = "";
                }
                VozVentana.Ventana.Hide();
                Ok(!Micro.Abierto, "con la ventana escondida, el micro está cerrado");

                // el fallo del 18/12: Ctrl+Alt+V se cancelaba al instante (sobre todo con la palabra mágica puesta)
                Environment.SetEnvironmentVariable("EXE_VOZ_MICRO", "1");
                var errs = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                Func<bool> sinErrVoz = () => !File.Exists(errs) || !File.ReadAllText(errs).Contains("reconocedor");
                Voz.Siempre(true);
                await Task.Delay(700);
                Ok(Micro.Abierto, "palabra mágica: el micro de verdad está abierto");
                Voz.Escuchar();
                await Task.Delay(900);
                Ok(Voz.Escuchando && sinErrVoz(), "TECLA con la palabra mágica puesta: sigue escuchando (no se cancela al instante) aviso=" + VozAviso.Texto);
                for (int k = 0; k < 60 && Voz.Escuchando; k++) await Task.Delay(250);
                Voz.Escuchar(); Voz.Escuchar();
                await Task.Delay(300);
                Voz.Siempre(false); Voz.Siempre(true);
                await Task.Delay(900);
                Ok(Voz.Escuchando && sinErrVoz(), "pulsar la tecla dos veces y tocar la palabra mágica a la vez: sigue escuchando y sin errores");
                for (int k = 0; k < 60 && Voz.Escuchando; k++) await Task.Delay(250);
                Voz.Siempre(false);
                await Task.Delay(700);
                Voz.Escuchar();
                await Task.Delay(900);
                Ok(Voz.Escuchando && sinErrVoz(), "TECLA sin palabra mágica: escucha aviso=" + VozAviso.Texto + " micro=" + Micro.Problema);
                for (int k = 0; k < 60 && Voz.Escuchando; k++) await Task.Delay(250);
                await Task.Delay(500);
                Ok(!Voz.Escuchando && !Micro.Abierto && sinErrVoz(), "al acabar, el micro se cierra y no hay errores del reconocedor");
                Environment.SetEnvironmentVariable("EXE_VOZ_MICRO", null);
            }
            catch (Exception ex) { Ok(false, "excepción: " + ex); }
            finally
            {
                var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos");
                L($"FIN: {fallos} fallos");
                await Task.Delay(1000);
                // se cierra como el programa de verdad (p.Close + salir del bucle): Application.Exit con la ventana de voz
                // y el avisito abiertos se queda colgado en las pruebas (el programa no lo usa)
                p.Close();
                Application.ExitThread();
            }
        }

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) { try { Directory.Delete(Sal, true); } catch { } }
            Directory.CreateDirectory(Sal);
            Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-prueba-voz");
            Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1");
            Environment.SetEnvironmentVariable("EXE_YT_MUDO", "1");
            Environment.SetEnvironmentVariable("EXE_YT_DIR", Path.Combine(Path.GetTempPath(), "exe_pruebas", "voz_perfil_yt"));
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            var guard = new Dictionary<string, byte[]>();
            foreach (var a in new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt" }) guard[Path.Combine(App.Raiz, a)] = Copia(Path.Combine(App.Raiz, a));
            try
            {
                Programa.Iniciar(); App.Archivadas.Remove("Kalo");   // está en el vault, y esta prueba la usa
               
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                App.Aj.YtAyuda = true; App.Aj.VozMagica = false; App.Aj.VozMicro = "";
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                Bandeja.Crear(false);
                bool empezado = false;
                var reloj = new System.Windows.Forms.Timer { Interval = 300 };
                reloj.Tick += (s, e) =>
                {
                    if (!p.Escondido) p.Location = new Point(-5000, 100);
                    foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f != p && f.Left > -3000 && f.WindowState == FormWindowState.Normal) f.Left = -5000;
                    if (p.AvisoAbierto) { p.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(x => x.Controls.OfType<Button>()).First(x => x.Text.Contains("CONTINUAR")).PerformClick(); return; }
                    if (empezado || p.Ocupado || p.IntroActiva) return;
                    empezado = true;
                    _ = Pasos(p);
                };
                reloj.Start();
                Application.Run(p);
            }
            finally
            {
                try { Voz.Parar(); Herramientas.CerrarTodo(); } catch { }
                foreach (var kv in guard) Devolver(kv.Key, kv.Value);
            }
        }
    }
}
