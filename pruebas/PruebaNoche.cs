// Prueba de las herramientas del 27/12/2026 (Vista.cs). EXE_NOC = qué parte (la clave de la herramienta). Se usa con pruebas/noche.sh. Las partes con internet solo leen; nada se abre ni suena.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static partial class PruebaNoche
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_NOC") ?? "fps", Tmp = Path.GetTempPath(), Sal = Path.Combine(Tmp, "noche"); static int fallos;
        static void L(string t) { File.AppendAllText(Path.Combine(Sal, "resultado.txt"), t + "\r\n"); }
        static void Ok(bool si, string que) { if (!si) fallos++; L((si ? "OK    " : "FALLO ") + que); }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static bool Hay(Vista v, string t) => v.F != null && Todos(v.F).Any(c => c.Text.Contains(t)); static void Clic(Vista v, string t) { var b = Todos(v.F).OfType<Button>().FirstOrDefault(x => x.Text.StartsWith(t)); if (b == null) { Ok(false, "no hay botón " + t); return; } typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, new object[] { EventArgs.Empty }); }
        static void Escribe(Vista v, string caja, string t) { var c = Todos(v.F).OfType<TextBox>().First(x => x.Name == caja); c.Text = t; } static void Intro(Vista v, string caja) { var c = Todos(v.F).OfType<TextBox>().First(x => x.Name == caja); typeof(Control).GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { new KeyEventArgs(Keys.Enter) }); }
        static async Task<bool> Esperar(Func<bool> f, int ms) { int t = App.Ahora; while (App.Ahora - t < ms) { if (f()) return true; await Task.Delay(100); } return f(); }
        static async Task<string> Falla(Func<Task> f) { try { await f(); return ""; } catch (Exception ex) { return Web.Explicar(ex); } }
        static void Foto(Vista v, string n) { try { v.F.Update(); using (var b = new Bitmap(v.F.Width, v.F.Height)) { v.F.DrawToBitmap(b, new Rectangle(Point.Empty, v.F.Size)); b.Save(Path.Combine(Sal, n + ".png")); } } catch (Exception ex) { Ok(false, "foto " + n + ": " + ex.Message); } }
        static void Cortados(Vista v) { foreach (var l in Todos(v.F).OfType<Label>().Where(x => x.Visible && x.AutoEllipsis)) { var s = TextRenderer.MeasureText(l.Text, l.Font, new Size(l.Width, 9999), TextFormatFlags.WordBreak); if (l.Text != "" && s.Height > l.Height + l.Font.Height * 0.7) L("      cortado: " + l.Text); } }

        static async Task fps()
        {
            var m = new Fps.Medidor(); m.Linea("\uFEFFApplication,ProcessID,SwapChainAddress,PresentRuntime,SyncInterval,PresentFlags,AllowsTearing,PresentMode,TimeInMs,MsBetweenSimulationStart,MsBetweenPresents,MsBetweenDisplayChange"); string F(string cad, double ms) => "juego.exe,1," + cad + ",DXGI,0,0,0,Composed: Flip,1,NA," + ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",9";
            for (int i = 0; i < 1000; i++) { m.Linea(F("0x1", i % 100 == 99 ? 40 : 10)); if (i % 10 == 0) m.Linea(F("0x2", 100)); } m.Linea("basura"); m.Linea(F("0x1", 9000)); m.Linea("juego.exe,1,0x1,DXGI,0,0,0,x,1,NA,NA,9");
            Ok(Math.Abs(m.Ahora - 97) < 3, "FPS de ahora: " + m.Ahora.ToString("0.0")); Ok(Math.Abs(m.Peor - 25) < 1, "lo peor: " + m.Peor.ToString("0.0")); Ok(m.Total >= 980 && m.TironesMin == 10 && m.Tirones == 10, "tirones: " + m.TironesMin + ", fotogramas " + m.Total); Ok(Math.Abs(m.Media - 97) < 1.5 && Math.Abs(m.PeorTotal - 25) < 1, "toda la partida: " + m.Media.ToString("0.0") + " y " + m.PeorTotal.ToString("0.0"));
            var real = Environment.GetEnvironmentVariable("EXE_NOC_CSV"); if (real != null) foreach (var a in new[] { "v1.csv", "v2.csv" }) { var x = new Fps.Medidor(); foreach (var l in File.ReadLines(Path.Combine(real, a)).Where(q => !q.StartsWith("dwm"))) x.Linea(l); Ok(x.Total > 50 && x.Media > 2 && x.Media < 200, "datos de verdad (" + a + "): " + x.Total + " fotogramas, media " + x.Media.ToString("0.0")); }
            Ok(new Fps.Medidor().Ahora == -1, "sin datos"); Fps.Apuntar(m, "Corto", 30); Fps.Apuntar(m, "Juego de prueba con un nombre larguísimo que no cabe", 3700); Ok(Fps.D_.L.Count == 1 && Almacen.Leer<Fps.Datos>("fps/partidas.json").L[0].Media == 97, "se apunta la partida, y las cortas no"); L("      permiso de verdad: " + Fps.Permiso + ", apuntado: " + Fps.Pedido);
            Fps.PruebaPermiso = false; Fps.Mostrar(); Foto(Fps.V, "fps1"); Ok(Hay(Fps.V, "DAR PERMISO"), "pide permiso"); Clic(Fps.V, "DAR PERMISO"); Ok(Hay(Fps.V, "FALTA UN PASO"), "falta reiniciar"); Clic(Fps.V, "ENCENDER"); Ok(await Esperar(() => App.Aj.FpsActivo, 30000) && Fps.Hay, "se enciende y baja el contador"); Clic(Fps.V, "+ GRÁFICA"); Cortados(Fps.V); Foto(Fps.V, "fps2"); Fps.PruebaPermiso = true; Clic(Fps.V, "GRANDE"); Clic(Fps.V, "QUITAR"); Ok(Hay(Fps.V, "¿SEGURO?"), "pregunta antes de quitar"); Foto(Fps.V, "fps3"); Clic(Fps.V, "ENCENDIDO"); Ok(!App.Aj.FpsActivo, "se apaga");
        }

        static readonly List<SteamCosas.J> Tres = new[] { (1145350, "Hades II"), (440, "Team Fortress 2"), (1172470, "Apex Legends") }.Select(x => new SteamCosas.J { Id = x.Item1, Nombre = x.Item2, Foto = SteamCosas.Cabecera(x.Item1) }).ToList();
        static async Task novedades()
        {
            var c = SteamCosas.Limpio("[h2]Nuevo \n mapa[/h2][p]Hola &amp; adiós[/p][img]{STEAM_CLAN_IMAGE}/1/a.png[/img][list][*][p]Uno[/p][/*][*]Dos [url=https://x.com]aquí[/url][/list][previewyoutube=abc;full][/previewyoutube]\\[AUDIO] menos"); Ok(c == "# Nuevo mapa\nHola & adiós\n• Uno\n• Dos aquí\n[AUDIO] menos", "limpia el texto de Steam: " + c.Replace("\n", " | "));
            SteamCosas.PruebaMios = Tres; SteamCosas.Novedades(); Ok(await Esperar(() => Hay(SteamCosas.N, "LEER") || Hay(SteamCosas.N, "No hay parches"), 25000), "salen los parches"); await Task.Delay(2500); Cortados(SteamCosas.N); Foto(SteamCosas.N, "nov1"); Clic(SteamCosas.N, "TODO"); Foto(SteamCosas.N, "nov2"); Clic(SteamCosas.N, "LEER"); await Task.Delay(500); Ok(Hay(SteamCosas.N, "VER EN STEAM"), "se lee una"); Cortados(SteamCosas.N); Foto(SteamCosas.N, "nov3"); Clic(SteamCosas.N, "VER EN STEAM"); Ok(Vista.UltimoAbierto.StartsWith("https://store.steampowered.com/news/app/"), Vista.UltimoAbierto);
            Clic(SteamCosas.N, "◀ VOLVER"); Escribe(SteamCosas.N, "busca", "stardew valley"); Clic(SteamCosas.N, "BUSCAR"); Ok(await Esperar(() => Hay(SteamCosas.N, "VER") && Hay(SteamCosas.N, "Stardew Valley"), 15000), "busca otro juego"); Clic(SteamCosas.N, "VER"); Ok(await Esperar(() => Hay(SteamCosas.N, "LEER"), 15000), "y sus noticias"); Foto(SteamCosas.N, "nov4");
        }
        static async Task gente()
        {
            var M = SteamCosas.M; string V(int a, int m = -1, int ma = -1) { var r = SteamCosas.Veredicto(new SteamCosas.Vida { Ahora = a, Mes = m, MesAntes = ma }); return r.t + " " + r.que; } Ok(V(-1).StartsWith("NO SE SABE") && V(5).StartsWith("MUERTO") && V(100).StartsWith("CASI") && V(900, 900, 2000).Contains("bajando") && V(5000, 9000, 5000).Contains("subiendo") && V(99999).StartsWith("LLEN"), "los veredictos"); Ok(SteamCosas.Historia(new object[0], 7).Ahora == 7 && SteamCosas.Historia(null, 7).Puntos.Count == 0, "sin historia no se rompe");
            SteamCosas.PruebaMios = Tres; SteamCosas.Gente(); Ok(await Esperar(() => Todos(M.F).Count(x => x.Text == "VIVO" || x.Text == "LLENÍSIMO") >= 2, 20000), "cuenta la gente de tus juegos"); await Task.Delay(2000); Foto(M, "gen1"); Escribe(M, "busca", "battleborn"); Clic(M, "MIRAR"); await Task.Delay(3000); Escribe(M, "busca", "team fortress 2"); Clic(M, "MIRAR"); Ok(await Esperar(() => Hay(M, "Team Fortress 2"), 15000), "busca"); Clic(M, "VER MÁS"); Ok(await Esperar(() => Hay(M, "Récord"), 25000), "la historia"); await Task.Delay(800); Cortados(M); Foto(M, "gen2");
            Web.Falso = (u, j) => throw new Web.Error(503, "x"); Clic(M, "◀ VOLVER"); Escribe(M, "busca", "zzz"); Clic(M, "MIRAR"); await Task.Delay(300); Ok(M.Mal && M.Aviso.Contains("fallando"), "sin web lo dice: " + M.Aviso);
        }

        static async Task radio()
        {
            var V = Radio.V; Ok(!Radio.Vale("file:///c:/x") && !Radio.Vale("http://127.0.0.1/a") && !Radio.Vale("http://192.168.1.1/") && !Radio.Vale("concat:a") && Radio.Vale("http://a.com/x.mp3"), "solo direcciones de internet"); Radio.Mostrar(); Ok(await Esperar(() => Hay(V, "PONER"), 40000), "salen emisoras"); await Task.Delay(1500); Foto(V, "rad1"); Clic(V, "LO-FI"); await Task.Delay(300); Clic(V, "TODO EL MUNDO"); Ok(await Esperar(() => Hay(V, "PONER"), 40000), "lo-fi del mundo");
            Radio.Poner(new Radio.Emisora { Nombre = "Radio Paradise", Url = "http://stream.radioparadise.com/mp3-128", Pais = "US" }); Ok(Radio.Suena && Musica.Sonando, "puesta"); Ok(await Esperar(() => Radio.Recibido > 96000, 15000), "llega sonido: " + Radio.Recibido); Ok(await Esperar(() => Radio.Titulo != "", 5000), "título: " + Radio.Titulo); Clic(V, "♡"); await Task.Delay(1500); Cortados(V); Foto(V, "rad2"); Clic(V, "♥ FAV"); Ok(Hay(V, "Radio Paradise"), "favorita"); Clic(V, "APAGAR EN"); Ok(Hay(V, "SE APAGA EN"), "temporizador"); Clic(V, "■ PARAR"); Ok(!Radio.Suena, "se para");
            Radio.Poner(new Radio.Emisora { Nombre = "Rota", Url = "http://stream.radioparadise.com/no-existe" }); Ok(await Esperar(() => !Radio.Suena, 25000) && V.Mal, "una rota lo dice: " + V.Aviso); try { File.Delete(Path.Combine(Tmp, "exe_errores.txt")); } catch { } L("      altavoces: " + string.Join(" | ", Altavoz.Lista(true).Select(x => x.nombre))); L("      micros: " + string.Join(" | ", Altavoz.Lista(false).Select(x => x.nombre)));
        }
        static async Task cancion()
        {
            var V = Cancion.V; var tono = new short[16000 * 6]; for (int i = 0; i < tono.Length; i++) tono[i] = (short)(8000 * Math.Sin(2 * Math.PI * (400 + 200 * (i / 8000)) * i / 16000)); var h = HuellaSonido.De(tono); Ok(h.datos.Length > 60 && BitConverter.ToUInt32(h.datos, 0) == 0xcafe2580 && BitConverter.ToInt32(h.datos, 8) == h.datos.Length - 48, "huella: " + h.picos + " picos"); Ok(HuellaSonido.De(new short[16000]).picos == 0, "silencio: sin picos");
            var pcm = File.ReadAllBytes(Environment.GetEnvironmentVariable("EXE_NOC_PCM")); Cancion.PruebaSonido = seg => { var a = new int[(int)(seg * 48000) * 2]; for (int i = 0; i < a.Length && i * 2 + 1 < pcm.Length; i++) a[i] = BitConverter.ToInt16(pcm, i * 2); return a; }; Cancion.Mostrar(); Foto(V, "can1"); Clic(V, "ESCUCHAR"); await Task.Delay(1200); Foto(V, "can2"); Ok(await Esperar(() => !Cancion.Escuchando, 35000) && Cancion.Ultima != null, "la reconoce: " + Cancion.Ultima?.Entera + " (" + Cancion.Ultima?.Disco + ") " + V.Aviso); if (Cancion.Ultima != null) { await Task.Delay(1500); Clic(V, "VER LA LETRA"); await Esperar(() => Hay(V, "QUITAR LETRA") || V.Mal, 15000); L("      letra: " + V.Aviso); Foto(V, "can3"); }
        }
        static async Task velocidad()
        {
            var V = Velocidad.V; var r = new Velocidad.Res { Baja = 300, Sube = 300, Ping = 12, Baile = 1, PingLleno = 20 }; Ok(Velocidad.Para(r).All(x => x.va == 2), "fibra: sobra para todo"); r = new Velocidad.Res { Baja = 6, Sube = 0.8, Ping = 120, Baile = 30, PingLleno = 600 }; Ok(Velocidad.Para(r).All(x => x.va == 0), "mala: para nada"); Velocidad.Mostrar(); Foto(V, "vel1"); Clic(V, "EMPEZAR"); await Task.Delay(6000); Foto(V, "vel2"); Ok(await Esperar(() => !Velocidad.Midiendo, 30000), "acaba"); r = Velocidad.Ultimo; Ok(r.Baja > 1 && r.Sube > 0.5 && r.Ping > 0, $"baja {r.Baja:0.0}, sube {r.Sube:0.0}, ping {r.Ping:0}, baile {r.Baile:0.0}, lleno {r.PingLleno:0} {V.Aviso}"); await Task.Delay(300); Cortados(V); Foto(V, "vel3"); Clic(V, "OTRA VEZ"); await Task.Delay(700); Clic(V, "PARAR"); Ok(await Esperar(() => !Velocidad.Midiendo, 4000) && V.Aviso == "Cancelado.", "se puede parar");
        }

        static async Task capitulos()
        {
            var V = Capitulos.V; var tar = typeof(Capitulos); Capitulos.Mostrar(); Ok(await Esperar(() => Hay(V, "SEGUIR"), 25000), "lo de esta semana"); await Task.Delay(2500); Cortados(V); Foto(V, "cap1"); Clic(V, "SEGUIR"); Ok(Capitulos.D_.L.Count == 1, "sigues uno"); Escribe(V, "busca", "one piece"); Clic(V, "BUSCAR"); Ok(await Esperar(() => Todos(V.F).Any(c => c.Text.ToLower() == "one piece"), 15000), "busca"); await Task.Delay(1000); Foto(V, "cap2"); Clic(V, "SEGUIR"); Clic(V, "LOS M"); Ok(Capitulos.D_.L.Count == 2 && Hay(V, "SIGUIENDO"), "los míos"); await Task.Delay(1200); Cortados(V); Foto(V, "cap3");
            Ok(!Capitulos.Avisar(), "aún no avisa"); var a = Capitulos.D_.L.Where(x => x.Cuando > 0).OrderBy(x => x.Cuando).First(); var real = a.Cuando; int ep = a.Ep; Capitulos.Reloj = () => Capitulos.Local(real).AddMinutes(2); Ok(await Esperar(() => Avisito.SePuede, 15000), "se puede avisar"); Ok(Capitulos.Avisar() && Capitulos.UltimoAviso.Contains(a.Nombre), Capitulos.UltimoAviso); await Task.Delay(1500); Ok(Tarjeta.Ventana != null && Tarjeta.Ultima.Foto != null, "sale la tarjeta con foto"); using (var b = new Bitmap(Tarjeta.Ventana.Width, Tarjeta.Ventana.Height)) { Tarjeta.Ventana.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "cap4.png")); } Tarjeta.Quitar(); Ok(!Capitulos.Avisar(), "solo una vez"); await Capitulos.PonerAlDia(); Ok(Almacen.Leer<Capitulos.Datos>("anime.json").L.Count == 2, "se guarda"); a.Avisado = a.Ep - 1; Capitulos.Reloj = () => Capitulos.Local(a.Cuando).AddDays(6); Ok(!Capitulos.Avisar(), "de hace días, no avisa");
        }
        static async Task deanime()
        {
            var V = DeQueAnime.V; DeQueAnime.Mostrar(); Foto(V, "ani1"); var f = Path.Combine(Tmp, "x.jpg"); File.WriteAllText(f, "no soy una foto"); DeQueAnime.De(f); Ok(V.Mal, "lo que no es foto: " + V.Aviso); DeQueAnime.De(Environment.GetEnvironmentVariable("EXE_NOC_FOTO")); Ok(await Esperar(() => DeQueAnime.Resultado != null, 45000) && DeQueAnime.Resultado.Count > 0, "lo encuentra: " + DeQueAnime.Resultado?.FirstOrDefault()?.Nombre + " " + DeQueAnime.Resultado?.FirstOrDefault()?.Ep + " " + DeQueAnime.Resultado?.FirstOrDefault()?.Minuto + " " + V.Aviso); await Task.Delay(3000); Cortados(V); Foto(V, "ani2"); Clic(V, "COPIAR"); Ok(Vista.UltimoAbierto.Contains("minuto"), Vista.UltimoAbierto);
        }

        static async Task suena()
        {
            Suena.AlArrancar(); var V = Suena.V; var c = new Letra.Cancion { Titulo = "Primera", Artista = "Alguien", Dura = 200, Va = 30, Suena = true }; Letra.PruebaFuente = () => c; Suena.PruebaJugando = false; await Task.Delay(2500); Ok(!Suena.SeVe, "sin jugar no sale"); Suena.PruebaJugando = true; await Task.Delay(1500); Ok(!Suena.SeVe, "la que ya sonaba no molesta");
            await Web.Foto("https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg"); c = new Letra.Cancion { Titulo = "Never Gonna Give You Up", Artista = "Rick Astley", Dura = 213, Va = 40, Suena = true, Foto = "https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg" }; Ok(await Esperar(() => Suena.SeVe, 8000), "cambia la canción: sale"); void F(string n) { using (var b = Suena.Prueba) using (var o = new Bitmap(b.Width, b.Height)) { using (var g = Graphics.FromImage(o)) { g.Clear(Color.FromArgb(70, 110, 80)); g.DrawImage(b, 0, 0); } o.Save(Path.Combine(Sal, n + ".png")); } } await Task.Delay(1500); F("sue1"); await Task.Delay(500); F("sue2"); Ok(await Esperar(() => !Suena.SeVe, 9000), "y se va sola");
            c = new Letra.Cancion { Titulo = "Una canción con un nombre larguísimo que no cabe en el cartel de ninguna manera", Artista = "Artista sin foto", Suena = true }; await Esperar(() => Suena.SeVe, 5000); await Task.Delay(3500); F("sue3"); await Esperar(() => !Suena.SeVe, 9000); NoMolestar.Poner(30); c = new Letra.Cancion { Titulo = "Otra", Suena = true }; await Task.Delay(2500); Ok(!Suena.SeVe, "con No molestar, no"); NoMolestar.Quitar();
            Letra.PruebaFuente = () => null; Suena.PruebaOtro = new MediosWin.Cosa { Titulo = "De Spotify", Artista = "Otro programa", Suena = true }; Ok(await Esperar(() => Suena.SeVe, 5000), "lo de Spotify también"); Ok(!MediosWin.Vale(new MediosWin.Cosa { Titulo = "Un vídeo", Programa = "Chrome" }) && MediosWin.Vale(new MediosWin.Cosa { Titulo = "x", Programa = "Chrome", Disco = "y" }) && MediosWin.Vale(new MediosWin.Cosa { Titulo = "x", Programa = "Spotify.exe" }), "un vídeo del navegador no cuenta"); var w = await Task.Run(() => MediosWin.Mirar()); L("      en este PC ahora: " + (w == null ? "nada" : "algo de " + w.Programa + ", foto " + (w.Foto != null)));
            await Esperar(() => !Suena.SeVe, 9000); Suena.PruebaOtro = null; App.Aj.SueTam = "3"; Suena.Mostrar(); Cortados(V); Foto(V, "sue4"); Clic(V, "VER CÓMO"); await Task.Delay(1800); Ok(Suena.SeVe, "se puede ver cómo queda"); F("sue5"); Musica.Mostrar(); await Task.Delay(500); using (var b = new Bitmap(Musica.Ventana.Width, Musica.Ventana.Height)) { Musica.Ventana.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, "sue6.png")); }
        }

        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); var err = Path.Combine(Tmp, "exe_errores.txt"); Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; var p = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; bool ya = false; var t = new System.Windows.Forms.Timer { Interval = 200 };
            t.Tick += async (o, e) =>
            {
                if (ya) return; var c = Todos(p).OfType<Button>().FirstOrDefault(b => b.Text.StartsWith("CONTINUAR") && b.Visible); if (c != null) { typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { EventArgs.Empty }); return; } if (p.Ocupado || p.IntroActiva) return; ya = true; t.Stop();
                var sk = Environment.GetEnvironmentVariable("EXE_NOC_SKIN") ?? "SeaDrive"; App.Archivadas.Remove(sk); App.Panel.AplicarSkin(sk); await Task.Delay(1200);
                try { await (Task)typeof(PruebaNoche).GetMethod(Parte, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null); } catch (Exception ex) { Ok(false, "se ha roto: " + ex); }
                Ok(!File.Exists(err), "sin errores internos" + (File.Exists(err) ? "\n" + File.ReadAllText(err) : "")); L("FALLOS: " + fallos); try { Nuevas.CerrarTodo(); } catch { } p.Hide(); Application.ExitThread();
            };
            t.Start(); Application.Run(p); Environment.Exit(fallos);
        }
    }
}
