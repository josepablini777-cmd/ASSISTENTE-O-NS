// Prueba de «Letra flotante», «Avísame si baja» y «¿Está caído?». Partes (EXE_AVI_PARTE):
// c = caídas (servidor de mentira) · cc = las webs de verdad · p = precios (tienda de mentira) · pp = Steam de verdad (solo mirar)
// l = letra (LRCLIB y canción de mentira) · ll = una canción muda en Música con LRCLIB de verdad · yy = YouTube Music de verdad (mudo) · f = fotos, botones y voz
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaAvisos
    {
        static readonly string Tmp = Path.GetTempPath(), Sal = Path.Combine(Tmp, "exe_pruebas", "avisos"), Parte = Environment.GetEnvironmentVariable("EXE_AVI_PARTE") ?? "f";
        static readonly List<string> log = new List<string>(); static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(40); } return true; }
        static void Foto(Form f, string n) { f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static Button Bot(Form f, string t, int n = 0) => Todos(f).OfType<Button>().Where(b => b.Text.Contains(t)).ElementAt(n);
        static void Clic(Form f, string t, int n = 0) => typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Bot(f, t, n), new object[] { EventArgs.Empty });

        // ---------- el servidor de mentira ----------
        static readonly Dictionary<string, (int, string)> resp = new Dictionary<string, (int, string)>(); static readonly List<string> pedidos = new List<string>(); static HttpListener srv;
        static void Servidor(int puerto)
        {
            srv = new HttpListener(); srv.Prefixes.Add($"http://127.0.0.1:{puerto}/"); srv.Start();
            Task.Run(async () => { while (true) { HttpListenerContext c; try { c = await srv.GetContextAsync(); } catch { return; } var u = Uri.UnescapeDataString(c.Request.RawUrl); (int, string) r; lock (resp) { pedidos.Add(u); r = resp.Where(x => u.StartsWith(x.Key)).OrderByDescending(x => x.Key.Length).Select(x => x.Value).DefaultIfEmpty((404, "{}")).First(); } c.Response.StatusCode = r.Item1; var b = Encoding.UTF8.GetBytes(r.Item2); try { c.Response.OutputStream.Write(b, 0, b.Length); c.Response.Close(); } catch { } } });
        }
        static void R(string ruta, string cuerpo, int cod = 200) { lock (resp) resp[ruta] = (cod, cuerpo); }

        // ---------- ¿está caído? ----------
        static string Comp(string id, string n, string st, string gr = null, bool g = false) => $"{{\"id\":\"{id}\",\"name\":\"{n}\",\"status\":\"{st}\",\"group_id\":{(gr == null ? "null" : "\"" + gr + "\"")},\"group\":{(g ? "true" : "false")}}}";
        static void Bien()
        {
            R("/www.msftconnecttest.com/", "Microsoft Connect Test"); R("/tcp/", "ok"); R("/api.steampowered.com/", "{\"response\":{\"serverlist\":[{\"endpoint\":\"cm1.falso:27018\"}]}}"); R("/store.steampowered.com/", "{}"); R("/steamcommunity.com/", "ok");
            R("/discord.com/", "{}"); R("/discordstatus.com/", "{\"components\":[" + string.Join(",", Comp("1", "API", "operational"), Comp("v", "Voice", "operational", null, true), Comp("2", "Rotterdam", "operational", "v"), Comp("3", "Tax Calculation Service", "major_outage")) + "]}");
            R("/clientsettings.roblox.com/", "{}"); R("/www.roblox.com/", "ok"); R("/hostedstatus.com/", "{\"result\":{\"status\":[{\"name\":\"Player\",\"containers\":[{\"name\":\"Games\",\"status_code\":100}]},{\"name\":\"Creator\",\"containers\":[{\"name\":\"Studio\",\"status_code\":500}]}]}}");
            R("/account-public-service-prod.ol.epicgames.com/", "{}", 401); R("/status.epicgames.com/", "{\"components\":[" + string.Join(",", Comp("f", "Fortnite", "operational", null, true), Comp("1", "Matchmaking", "operational", "f"), Comp("u", "UEFN", "major_outage", null, true), Comp("2", "Publishing", "major_outage", "u")) + "]}");
            R("/sessionserver.mojang.com/", "", 403); R("/api.minecraftservices.com/", "{}"); R("/user.auth.xboxlive.com/", "", 405); R("/piston-meta.mojang.com/", "{}");
        }
        static Caido.Servicio S(string id) => Caido.Todos.First(s => s.Id == id);
        static async Task Mira() { await Esperar(() => !Caido.Mirando, 20000); await Caido.Mirar(); }
        static async Task Cai()
        {
            Bien(); Herramientas.Abrir("caido", null); var f = Caido.Ventana; Foto(f, "c_mirando"); Ok(await Esperar(() => !Caido.Mirando, 15000), "acaba"); Foto(f, "c_bien");
            Ok(Caido.Todos.All(s => s.Va == Caido.Va.Bien) && Caido.Veredicto.StartsWith("Todo funciona"), "todo bien (lo de creadores e impuestos no cuenta): " + Caido.Veredicto + " " + string.Join(" / ", Caido.Todos.Select(s => s.Texto)));
            R("/discordstatus.com/", "{\"components\":[" + string.Join(",", Comp("1", "API", "partial_outage"), Comp("v", "Voice", "major_outage", null, true), Comp("2", "Rotterdam", "major_outage", "v"), Comp("4", "Japan", "major_outage", "v")) + "]}"); R("/status.epicgames.com/", "{\"components\":[" + string.Join(",", Comp("f", "Fortnite", "under_maintenance", null, true), Comp("1", "Matchmaking", "under_maintenance", "f"), Comp("2", "Login", "under_maintenance", "f")) + "]}");
            R("/sessionserver.mojang.com/", "", 503); R("/hostedstatus.com/", "no soy json"); R("/tcp/", "", 500); await Mira(); Foto(f, "c_mal");
            Ok(S("discord").Va == Caido.Va.Mal && S("discord").Texto == "Lo reconocen ellos. Falla: enviar mensajes y las llamadas de voz.", S("discord").Texto); Ok(S("epic").Va == Caido.Va.Regular && S("epic").Texto.StartsWith("Están de obras: Fortnite (buscar partida)"), S("epic").Texto); Ok(S("minecraft").Va == Caido.Va.Regular && S("minecraft").Texto.Contains("entrar en servidores"), S("minecraft").Texto);
            Ok(S("roblox").Va == Caido.Va.Bien && S("roblox").Texto.Contains("no la he podido leer"), S("roblox").Texto); Ok(S("steam").Va == Caido.Va.Regular && S("steam").Texto.Contains("conectarse"), S("steam").Texto); Ok(Caido.Veredicto == "No eres tú: Discord está caído.", Caido.Veredicto);
            Clic(f, "AVÍSAME", 1); Ok(S("discord").Vigilar != null, "vigila Discord: " + string.Join(",", Caido.Todos.Where(s => s.Vigilar != null).Select(s => s.Id))); await Caido.Vuelta(); Ok(Caido.UltimoAviso == "", "sigue caído: no avisa"); Foto(f, "c_vigila"); f.Hide(); lock (resp) pedidos.Clear(); Bien(); await Caido.Vuelta(); Ok(Caido.UltimoAviso == "¡Discord ya funciona!" && Tarjeta.Visible && S("discord").Vigilar == null, Caido.UltimoAviso); if (Tarjeta.Visible) Foto(Tarjeta.Ventana, "c_tarjeta"); Ok(!pedidos.Any(x => x.Contains("roblox")), "escondida solo mira lo que vigila"); Tarjeta.Quitar(); lock (resp) pedidos.Clear(); await Caido.Vuelta(); Ok(pedidos.Count == 0, "sin nada que vigilar no se conecta"); Caido.Mostrar();
            Caido.PruebaDns = 11000; await Mira(); Ok(Caido.Red_ == Caido.Va.Regular && Caido.RedTexto.Contains("tarda 11 segundos") && S("discord").Va == Caido.Va.Bien, Caido.Veredicto + " " + Caido.RedTexto); Foto(f, "c_dns"); Caido.PruebaDns = -1;
            R("/discord.com/", "", 500); await Mira(); Ok(S("discord").Va == Caido.Va.Mal && S("discord").Texto.Contains("aunque su página dice que va"), S("discord").Texto); Foto(f, "c_no_coinciden");
            R("/www.msftconnecttest.com/", "", 500); await Mira(); Ok(Caido.Red_ == Caido.Va.Mal && Caido.RedTexto.Contains("DNS") && Caido.Veredicto.StartsWith("Es cosa tuya") && S("discord").Va == Caido.Va.NoSe, Caido.RedTexto); R("/tcp/", "", 500); await Mira(); Ok(Caido.RedTexto.Contains("No estás conectado"), Caido.RedTexto); Foto(f, "c_sin_red"); R("/www.msftconnecttest.com/", "<html>Hotel</html>"); await Mira(); Ok(Caido.RedTexto.Contains("su página"), Caido.RedTexto);
            Clic(f, "SU PÁGINA"); Ok(Caido.UltimoAbierto == "https://discordstatus.com/", Caido.UltimoAbierto);
        }
        /// anti-anuncios simulado (no cambia nada): los DNS de IPv6 solo si aquí contestan
        static async Task Dns_() { var o = SinAnuncios.Opciones.First(x => x.V4.Contains("1.1.1.1")); SinAnuncios.Poner(o.V4, o.V6, o.Nombre); Ok(await Esperar(() => !SinAnuncios.Trabajando, 60000) && SinAnuncios.UltimoLog.Contains("OK simulado"), SinAnuncios.UltimoLog + " → " + SinAnuncios.Resultado); bool seis; using (var c = new System.Net.Sockets.TcpClient(System.Net.Sockets.AddressFamily.InterNetworkV6)) try { seis = c.ConnectAsync(IPAddress.Parse("2606:4700:4700::1111"), 53).Wait(4000); } catch { seis = false; } Ok(SinAnuncios.UltimoLog.Contains("2606:") == seis && SinAnuncios.UltimoLog.Contains("1.1.1.1,1.0.0.1"), "IPv6 aquí: " + seis); }
        static async Task CaiDeVerdad() { int t = Environment.TickCount; Caido.Mostrar(); await Esperar(() => !Caido.Mirando, 70000); L("tarda " + (Environment.TickCount - t) + " ms · " + Caido.Veredicto + " · " + Caido.RedTexto); foreach (var s in Caido.Todos) { L("  " + s.Nombre + ": " + s.Va + " · " + s.Texto); Ok(s.Va != Caido.Va.Mirando && s.Va != Caido.Va.NoSe, "ha contestado " + s.Id); } Foto(Caido.Ventana, "C_verdad"); }

        // ---------- precios ----------
        static string Pr(int id, int ini, int fin) => $"\"{id}\":{{\"success\":true,\"data\":{(ini < 0 ? "[]" : $"{{\"price_overview\":{{\"currency\":\"EUR\",\"initial\":{ini},\"final\":{fin}}}}}")}}}"; static void Pone(params string[] x) => R("/api/appdetails", "{" + string.Join(",", x) + "}");
        static async Task Pre()
        {
            Herramientas.Abrir("precios", null); var f = Precios.Ventana; Foto(f, "p_vacia"); lock (resp) Ok(pedidos.Count == 0, "sin lista no se conecta"); await Precios.Vuelta(); lock (resp) Ok(pedidos.Count == 0, "tampoco al dar la vuelta");
            string Foto_(int i) { using (var b = new Bitmap(231, 87)) using (var g = Graphics.FromImage(b)) { g.Clear(new[] { Color.Firebrick, Color.SeaGreen, Color.RoyalBlue }[i % 3]); Directory.CreateDirectory(Path.Combine(Tmp, "pre")); b.Save(Path.Combine(Tmp, "pre", i + ".jpg"), System.Drawing.Imaging.ImageFormat.Jpeg); } return "https://otra.web/x.jpg"; }
            R("/api/storesearch", "{\"items\":[" + string.Join(",", $"{{\"type\":\"app\",\"name\":\"Caballero Hueco\",\"id\":1,\"price\":{{\"currency\":\"EUR\",\"initial\":1479,\"final\":1479}},\"tiny_image\":\"{Foto_(1)}\"}}", $"{{\"type\":\"app\",\"name\":\"Anillos &amp; Dragones: la edición con el nombre más largo de la historia\",\"id\":2,\"price\":{{\"currency\":\"EUR\",\"initial\":5999,\"final\":3899}},\"tiny_image\":\"{Foto_(2)}\"}}", $"{{\"type\":\"app\",\"name\":\"Aún no sale\",\"id\":3,\"tiny_image\":\"{Foto_(3)}\"}}", "{\"type\":\"bundle\",\"name\":\"Un paquete\",\"id\":9}") + "]}");
            Precios.Caja.Text = "caballero"; Clic(f, "BUSCAR"); Ok(await Esperar(() => !Precios.Mirando && Precios.Hallados != null, 8000) && Precios.Hallados.Count == 3 && Precios.Hallados[1].Nombre.StartsWith("Anillos & Dragones"), "busca (sin paquetes)"); lock (resp) Ok(!pedidos.Any(x => x.Contains("otra.web")), "fotos de otra web, no"); Foto(f, "p_resultados");
            for (int i = 0; i < 3; i++) Clic(f, "AVÍSAME"); Ok(Precios.Lista.Count == 3 && Precios.Hallados.All(j => Precios.Sigue(j.Id)), "los sigue"); Foto(f, "p_seguidos"); Clic(f, "MI LISTA"); Foto(f, "p_lista"); Precios.Juego J(int id) => Precios.Lista.First(x => x.Id == id);
            Pone(Pr(1, 1479, 1479), Pr(2, 5999, 3899), Pr(3, -1, 0)); await Precios.Mirar(); Ok(Precios.Error == "" && Precios.Avisar() == null, "igual que estaba: no avisa (el que ya estaba rebajado, tampoco)" + Precios.Error);
            Pone(Pr(1, 1479, 739), Pr(2, 5999, 3899), Pr(3, 1999, 1999)); await Precios.Mirar(); Clips.PruebaJugando = true; Ok(Precios.Avisar() == null, "jugando se espera"); Clips.PruebaJugando = false; var a = Precios.Avisar(); Ok(a == "¡Caballero Hueco ha bajado! Ahora cuesta 7,39 €.", a); if (Tarjeta.Visible) Foto(Tarjeta.Ventana, "p_tarjeta"); Ok(Tarjeta.Ultima.Texto.Contains("antes 14,79 €") && Tarjeta.Ultima.Texto.Contains("−50 %"), Tarjeta.Ultima.Texto.Replace("\n", " | ")); Tarjeta.Quitar(); Ok(Precios.Avisar() == null, "solo una vez"); await Precios.Mirar(); Ok(Precios.Avisar() == null, "ni al volver a mirar"); Foto(f, "p_rebaja");
            Pone(Pr(1, 1479, 1479), Pr(2, 5999, 3899), Pr(3, 1999, 1999)); await Precios.Mirar(); Ok(Precios.Avisar() == null && J(1).Minimo == 739, "se acaba la oferta: callado, y recuerda el mínimo"); Pone(Pr(1, 1479, 739)); await Precios.Mirar(); Ok(J(1).Pendiente, "otra oferta: pendiente"); Pone(Pr(1, 1479, 1479)); await Precios.Mirar(); Ok(Precios.Avisar() == null, "acabó antes de poder decirlo: callado");
            Precios.Cambiar(J(2)); Ok(J(2).Cuando == 50, "aviso con −50 %"); Pone(Pr(2, 5999, 3599)); await Precios.Mirar(); Ok(Precios.Avisar() == null, "−40 % no llega"); Pone(Pr(2, 5999, 2999), Pr(1, 1479, 0), Pr(3, 1999, 999)); await Precios.Mirar(); a = Precios.Avisar(); Ok(a != null && a.StartsWith("¡Han bajado 3 juegos"), a); if (Tarjeta.Visible) Foto(Tarjeta.Ventana, "p_tarjeta3"); Ok(Tarjeta.Ultima.Texto.Contains("GRATIS"), Tarjeta.Ultima.Texto); Tarjeta.Quitar();
            R("/api/appdetails", "", 429); await Precios.Mirar(); Ok(Precios.Error.Contains("espere un rato") && J(2).Ahora == 2999, "Steam dice basta: " + Precios.Error); Foto(f, "p_error"); Pone("\"1\":{\"success\":false}"); await Precios.Mirar(); Ok(J(1).Fuera && Precios.Lista.Count == 3, "retirado de la tienda: sigue en la lista"); Clic(f, "VER"); Ok(Precios.UltimoAbierto.StartsWith("https://store.steampowered.com/app/"), Precios.UltimoAbierto);
            lock (resp) pedidos.Clear(); Precios.Caja.Text = "https://store.steampowered.com/app/2/Anillos__Dragones/"; await Precios.Buscar(Precios.Caja.Text); Ok(Precios.Hallados.Count == 1 && Precios.Hallados[0].Id == 2, "pegar el enlace"); R("/api/storesearch", "{\"total\":0,\"items\":[]}"); await Precios.Buscar("asdf"); Foto(f, "p_nada"); Ok(Precios.Hallados.Count == 0, "nada"); lock (resp) Ok(pedidos.All(x => x.StartsWith("/api/storesearch/?term=") && x.Contains("&cc=")), "lo que se manda: " + pedidos[0]);
            Precios.Quitar(J(3)); var t = typeof(Precios); t.GetField("cargada", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, false); Precios.Lista = new List<Precios.Juego>(); Precios.Cargar(); Ok(Precios.Lista.Count == 2 && J(2).Cuando == 50 && J(2).Ahora == 2999, "se guarda y se vuelve a leer");
            var ar = Path.Combine(Tmp, "pre", "lista.json"); File.WriteAllText(ar, "{rota"); t.GetField("cargada", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, false); Precios.Lista = new List<Precios.Juego>(); Precios.Cargar(); Precios.Seguir(new Precios.Juego { Id = 5, Nombre = "Nuevo", Ahora = 100, Normal = 100 }); Ok(File.Exists(ar + ".mal"), "una lista estropeada se guarda aparte"); File.Delete(Path.Combine(Tmp, "exe_errores.txt"));   // el error apuntado es a propósito
        }
        static async Task PreDeVerdad()
        {
            Precios.Mostrar(); foreach (var q in new[] { "hollow knight", "elden ring", "counter-strike 2" }) { await Precios.Buscar(q); Ok(Precios.Error == "" && Precios.Hallados?.Count > 0, q + ": " + Precios.Error + string.Join(" · ", (Precios.Hallados ?? new List<Precios.Juego>()).Take(3).Select(j => j.Nombre + " " + Precios.Dinero(j.Ahora, j.Moneda) + " −" + j.Rebaja))); if (Precios.Hallados?.Count > 0) Precios.Seguir(Precios.Hallados[0]); if (q[0] == 'h') Foto(Precios.Ventana, "P_busca"); }
            var antes = Precios.Lista.Select(j => j.Ahora).ToList(); await Precios.Mirar(); Ok(Precios.Error == "" && antes.SequenceEqual(Precios.Lista.Select(j => j.Ahora)), "buscar y mirar dan el mismo precio " + Precios.Error); Ok(Precios.Avisar() == null, "sin avisos falsos"); Clic(Precios.Ventana, "MI LISTA"); Foto(Precios.Ventana, "P_lista");
        }

        // ---------- letra ----------
        const string Lrc = "[ti:x]\\n[00:02.00]Primera línea\\n[00:04.50]La segunda es bastante más larga que las demás para ver si cabe entera en la pantalla sin cortarse por los lados\\n[00:07.00]\\n[00:08.00]<00:08.00>カタカナ <00:08.50>と 漢字\\n[00:10.00][00:14.00]Estribillo ñ á ¡olé!\\n[00:12.00]한국어 가사";
        static Letra.Cancion can; static int t0; static double ini;
        static void Canta(string ti, string ar, double dura) { ini = 0; t0 = Environment.TickCount; can = new Letra.Cancion { Titulo = ti, Artista = ar, Dura = dura, Suena = true }; }
        static Letra.Cancion Fuente() { if (can == null) return null; return new Letra.Cancion { Titulo = can.Titulo, Artista = can.Artista, Ruta = can.Ruta, Dura = can.Dura, Suena = can.Suena, Va = can.Suena ? ini + (Environment.TickCount - t0) / 1000.0 : ini }; }
        static void Va(double s) { ini = s; t0 = Environment.TickCount; }
        static void Captura(string n) { var im = Letra.PruebaImagen; if (im == null) { Ok(false, "sin imagen " + n); return; } using (var b = new Bitmap(im.Width, im.Height)) using (var g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(90, 130, 170)); g.FillRectangle(Brushes.White, 0, 0, im.Width / 3, im.Height); g.FillRectangle(Brushes.Black, im.Width * 2 / 3, 0, im.Width, im.Height); g.DrawImageUnscaled(im, 0, 0); b.Save(Path.Combine(Sal, n + ".png")); } }
        static async Task Let()
        {
            var l = Letra.Leer(Lrc.Replace("\\n", "\n")); Ok(l.Count == 7 && l[1].T == 4.5 && l[3].Texto == "カタカナ と 漢字" && l[6].T == 14 && l[6].Texto == l[4].Texto, "lee el .lrc: " + l.Count); Ok(Letra.Toca(l, 1) == -1 && Letra.Toca(l, 2) == 0 && Letra.Toca(l, 99) == 6, "qué línea toca"); Ok(Letra.Leer("[offset:500]\n[00:02.00]a")[0].T == 1.5 && Letra.Leer("hola\nsin tiempos").Count == 0, "offset y letras sin tiempos");
            Ok(Letra.Limpio("Canción (Official Video) [4K] ft. Fulano") == "Canción" && Letra.Limpio("Static (feat. Hatsune Miku)") == "Static" && Letra.Limpio("Ya (No) Más") == "Ya (No) Más" && Letra.Limpio("Video") == "Video", "limpia títulos: " + Letra.Limpio("Canción (Official Video) [4K] ft. Fulano"));
            Letra.PruebaFuente = Fuente; Letra.PruebaFuera = true; Canta("Mi Canción (Official Audio)", "Los Tal - Topic", 200); await Task.Delay(2300); lock (resp) Ok(pedidos.Count == 0 && !App.Aj.LetActivo, "apagada no manda nada"); Herramientas.Abrir("letra", null); var f = Letra.Ventana; Foto(f, "l_apagada");
            string It(string t, string a, double d, string s, bool ins = false) => $"{{\"trackName\":\"{t}\",\"artistName\":\"{a}\",\"duration\":{d.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"instrumental\":{(ins ? "true" : "false")},\"syncedLyrics\":{(s == null ? "null" : "\"" + s + "\"")}}}";
            R("/api/search", "[" + It("Otra cosa", "Los Tal", 200, "[00:01.00]MAL") + "," + It("Mi canción", "Otro grupo", 200, "[00:01.00]MAL") + "," + It("Mi canción (en directo)", "Los Tal", 260, "[00:01.00]MAL") + "," + It("Mi Canción", "Los Tal", 202.4, Lrc) + "]"); Canta("Mi Canción (Official Audio)", "Los Tal - Topic", 200); Clic(f, "ENCENDER"); await Task.Delay(900); lock (resp) Ok(pedidos.Count == 0, "espera a que el título se quede quieto"); Ok(await Esperar(() => Letra.Lineas.Count == 7, 6000), "encuentra la que dura lo mismo: " + Letra.Estado);
            lock (resp) Ok(pedidos[0] == "/api/get?track_name=Mi Canción&artist_name=Los Tal&duration=200" && pedidos.Count == 2, "lo que se manda: " + string.Join("  ", pedidos));
            foreach (var (s, q, n) in new[] { (0.5, "♪ Mi Canción", "antes"), (2.5, "Primera línea", "1"), (5.0, "La segunda", "larga"), (7.3, "♪", "nada"), (8.6, "カタカナ と 漢字", "japo"), (10.5, "Estribillo ñ á ¡olé!", "es"), (12.5, "한국어 가사", "corea"), (15, "Estribillo", "fin") }) { Va(s); await Task.Delay(180); Ok(Letra.SeVe && Letra.EnPantalla.StartsWith(q), s + " s: " + Letra.EnPantalla); Captura("l_" + n); }
            Foto(f, "l_encendida"); var ex = (int)typeof(Letra).GetMethod("GetWindowLong", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Letra.Flotante.Handle, -20 }); Ok((ex & 0x20) != 0 && (ex & 0x08000000) != 0 && (ex & 8) != 0, "los clics la atraviesan, no quita el foco y va encima");
            Va(4.35); await Task.Delay(100); Ok(Letra.EnPantalla.StartsWith("Primera") || Letra.EnPantalla.StartsWith("La seg"), "borde"); Va(4.1); Clic(f, "VA TARDE"); Clic(f, "VA TARDE"); await Task.Delay(120); Ok(Letra.Ajuste == 0.5 && Letra.EnPantalla.StartsWith("La segunda"), "medio segundo antes: " + Letra.EnPantalla); Foto(f, "l_ajuste");
            can.Suena = false; ini = 5; await Task.Delay(700); Ok(Letra.SeVe, "una pausa corta no la quita"); await Task.Delay(2300); Ok(!Letra.SeVe, "en pausa se va"); can.Suena = true; Va(8.2); await Task.Delay(200); Ok(Letra.SeVe, "y vuelve");
            Clips.PruebaJugando = true; await Task.Delay(1200); Ok(Letra.SeVe, "jugando se ve"); Clic(f, "TAMBIÉN JUGANDO"); await Task.Delay(1200); Ok(!Letra.SeVe, "o no, si lo quita"); Clips.PruebaJugando = false; Clic(f, "TAMBIÉN JUGANDO"); await Task.Delay(1200);
            Clic(f, "MOVERLA"); Ok(Letra.Moviendo, "moviendo"); ex = (int)typeof(Letra).GetMethod("GetWindowLong", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Letra.Flotante.Handle, -20 }); Ok((ex & 0x20) == 0, "ahora sí se puede coger"); Captura("l_mover"); Foto(f, "l_moviendo"); Clic(f, "GRANDE"); Captura("l_mover_grande"); Clic(f, "LISTO"); Ok(!Letra.Moviendo, "listo"); Clic(f, "NORMAL"); Clic(f, "MOVERLA"); f.Hide(); Ok(!Letra.Moviendo, "cerrar la ventana la suelta"); Letra.Mostrar();
            lock (resp) pedidos.Clear(); Canta("Otra", "Nadie", 100); await Esperar(() => Letra.Estado.StartsWith("No he"), 5000); Ok(Letra.Estado == "No he encontrado la letra de esta canción." && Letra.Lineas.Count == 0 && !Letra.SeVe, Letra.Estado); Canta("Mi Canción (Official Audio)", "Los Tal - Topic", 200); int np; lock (resp) np = pedidos.Count; await Esperar(() => Letra.Lineas.Count == 7, 5000); lock (resp) Ok(pedidos.Count == np && Letra.Ajuste == 0.5, "la de antes sale de lo guardado, con su ajuste");
            Canta("Mi Canción", "Los Tal", 320); await Esperar(() => Letra.Estado.StartsWith("Hay letra"), 5000); Ok(Letra.Estado.Contains("otra versión"), Letra.Estado); R("/api/get", It("Muda", "Los Tal", 90, null, true)); Canta("Muda", "Los Tal", 90); await Esperar(() => Letra.Estado.StartsWith("Esta"), 5000); Ok(Letra.Estado.Contains("instrumental"), Letra.Estado); R("/api/get", "", 500); Canta("Falla", "Los Tal", 90); await Esperar(() => Letra.Estado.StartsWith("No he podido"), 5000); Ok(Letra.Estado.Contains("no contesta bien"), Letra.Estado); Foto(f, "l_error");
            var lr = Path.Combine(Tmp, "local.lrc"); File.WriteAllText(lr, "[00:00.10]Desde el archivo de al lado"); lock (resp) pedidos.Clear(); Canta("Local", "Yo", 50); can.Ruta = Path.ChangeExtension(lr, ".mp3"); await Esperar(() => Letra.Lineas.Count == 1, 5000); lock (resp) Ok(Letra.Lineas.Count == 1 && pedidos.Count == 0, "un .lrc al lado: sin internet"); can = null; await Task.Delay(200); Ok(!Letra.SeVe && Letra.Estado.StartsWith("Ahora no suena"), Letra.Estado); Clic(f, "APAGAR"); Ok(!App.Aj.LetActivo && !Letra.SeVe, "apagada");
        }
        static async Task LetDeVerdad()
        {   // una canción muda con el nombre y la duración de una de verdad: el reproductor de verdad y LRCLIB de verdad
            Letra.PruebaFuera = true; var d = Path.Combine(Tmp, "mus"); App.Aj.MusCarpeta = d; Musica.Mostrar(); Musica.Ventana.Location = new Point(-5000, 100); await Task.Delay(500); Letra.Poner(true); Musica.TocarLista(Musica.Todas, 0); await Esperar(() => Letra.Lineas.Count > 0 || Letra.Estado.StartsWith("No he"), 40000); L(Letra.Estado); Ok(Letra.Lineas.Count > 20, Letra.Lineas.Count + " líneas");
            Musica.Saltar(20 - Musica.Posicion); await Task.Delay(1500); var x = Letra.Ahora(); int n = Letra.Toca(Letra.Lineas, x.Va + 0.12); Ok(x.Va > 19 && x.Va < 25 && Letra.SeVe && Letra.EnPantalla == Letra.Lineas[n].Texto, x.Va.ToString("0.0") + " s: línea " + n + ", se ve y cuadra"); Captura("L_verdad"); Musica.PlayPausa(); await Task.Delay(3000); Ok(!Letra.SeVe, "en pausa se va"); Letra.Poner(false);
        }
        static async Task LetYt()
        {
            Letra.PruebaFuera = true; Musica.Mostrar(); Musica.Ventana.Location = new Point(-5000, 100); Letra.Poner(true); var r = await Musica.PonerDeYt(Pedido.De("never gonna give you up rick astley")); if (r.Contains("cookies")) { await Esperar(() => Musica.YtEstado == "", 20000); await Task.Delay(3500); L("cookies: " + await Musica.YtV.Js("(function(){var b=[...document.querySelectorAll('button')].find(x=>/Rechazar todo|Reject all/.test(x.textContent));if(b){b.click();return 'rechazadas'}return 'no hay'})()")); await Esperar(() => Musica.YtV.Direccion.StartsWith("https://music.youtube.com"), 20000); await Task.Delay(1500); }
            Musica.YtV.Ir("https://music.youtube.com/watch?v=dQw4w9WgXcQ"); await Esperar(() => Musica.YtAhora.Id == "dQw4w9WgXcQ" && Musica.YtAhora.Suena, 30000); r = Musica.YtAhora.Titulo + " - " + Musica.YtAhora.Artista;
            L("suena: " + r); await Esperar(() => Letra.Lineas.Count > 0 || Letra.Estado.StartsWith("No he") || Letra.Estado.StartsWith("Hay"), 25000); L(Letra.Estado); Ok(Letra.Lineas.Count > 20, Letra.Lineas.Count + " líneas, dura " + Musica.YtDura);
            var v = Musica.YtVaPor; await Task.Delay(4000); var w = Musica.YtVaPor - v; Ok(w > 3 && w < 5, "el reloj avanza con la canción: " + w.ToString("0.00") + " s en 4"); await Esperar(() => Letra.Toca(Letra.Lineas, Musica.YtVaPor + 0.12) >= 0, 25000); await Task.Delay(300); Ok(Letra.SeVe, "se ve"); Captura("Y_verdad"); Letra.Poner(false);
        }

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                Sentado.PruebaCompleta = ""; if (Parte == "dd") { await Dns_(); return; } if (Parte == "c") await Cai(); else if (Parte == "cc") await CaiDeVerdad(); else if (Parte == "p") await Pre(); else if (Parte == "pp") await PreDeVerdad(); else if (Parte == "l") await Let(); else if (Parte == "ll") await LetDeVerdad(); else if (Parte == "yy") await LetYt();
                else
                {
                    foreach (var a in new[] { "letra", "precios", "caido" }) Ok(Botones.DeSerie.Count(b => b.Abrir == "c00lgui:" + a) == 1, "botón " + a); foreach (var o in new[] { "pon la letra", "quita la letra", "está caído", "avísame si baja" }) Ok(Voz.Ordenes().Count(x => x.Frases.Contains(o)) == 1, "voz: " + o);
                    File.WriteAllText(App.Ruta("botones.txt"), "Música | c00lgui:musica\r\nJuegos gratis | c00lgui:juegos\r\nMío | notepad.exe\r\n"); App.Aj.BotonesV = 9; Ok(string.Join("|", Botones.Cargar().Select(b => b.Nombre)) == "Música|Letra flotante|Juegos gratis|Avísame si baja|Mío|¿Está caído?", "un botones.txt de ayer: solo los tres nuevos; la ruleta que quitaste no vuelve: " + string.Join("|", Botones.Cargar().Select(b => b.Nombre)));
                    Bien(); R("/discordstatus.com/", "{\"components\":[" + Comp("1", "API", "major_outage") + "]}"); Precios.Seguir(new Precios.Juego { Id = 1, Nombre = "Un juego cualquiera", Normal = 1479, Ahora = 739 }); Precios.Seguir(new Precios.Juego { Id = 2, Nombre = "Otro", Normal = 5999, Ahora = 5999, Cuando = 50 }); Letra.PruebaFuera = true; Letra.PruebaFuente = Fuente; Canta("Mi canción", "Los Tal", 200); R("/api/search", "[{\"trackName\":\"Mi canción\",\"artistName\":\"Los Tal\",\"duration\":200,\"syncedLyrics\":\"" + Lrc + "\"}]"); await Caido.Mirar();
                    foreach (var (sk, k) in new[] { ("c00lgui", 1.0), ("Static Miku", 1.2), ("SeaDrive", 1.2), ("Mikaela", 1.8), ("Kalo", 0.85) })
                    {
                        Letra.CerrarTodo(); Precios.CerrarTodo(); Caido.CerrarTodo(); App.K = (float)k; p.AplicarSkin(sk); await Esperar(() => !p.Ocupado && !p.IntroActiva, 8000);
                        Herramientas.Abrir("letra", null); Letra.Poner(true); await Esperar(() => Letra.Lineas.Count > 0, 5000); Va(2.5); await Task.Delay(200); Foto(Letra.Ventana, "f_" + sk + "_letra"); Captura("f_" + sk + "_flota"); Letra.Poner(false); Herramientas.Abrir("precios", null); await Esperar(() => !Precios.Mirando, 5000); Foto(Precios.Ventana, "f_" + sk + "_precios"); Herramientas.Abrir("caido", null); await Esperar(() => !Caido.Mirando, 9000); Foto(Caido.Ventana, "f_" + sk + "_caido");
                    }
                    App.K = 1.3f; Herramientas.Reescalar(); Ok(Letra.Ventana != null && Precios.Ventana != null && Caido.Ventana != null, "cambiar de tamaño con las tres abiertas");
                }
            }
            catch (Exception ex) { Ok(false, ex.ToString()); }
            finally { Letra.CerrarTodo(); Precios.CerrarTodo(); Caido.CerrarTodo(); try { Musica.CerrarTodo(); } catch { } var er = Path.Combine(Tmp, "exe_errores.txt"); L($"FIN {Parte}: {fallos} fallos, errores internos: {(File.Exists(er) ? File.ReadAllText(er) : "0")}"); Bandeja.Quitar(); srv?.Close(); Application.ExitThread(); }
        }
        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); File.Delete(Path.Combine(Tmp, "exe_errores.txt")); int pu = 41000 + "c p l f".IndexOf(Parte[0]) * 10; Environment.SetEnvironmentVariable("EXE_LET_DIR", Path.Combine(Tmp, "let")); Environment.SetEnvironmentVariable("EXE_PRE_DIR", Path.Combine(Tmp, "pre"));
            if (Parte.Length == 1) { Servidor(pu); foreach (var v in new[] { "LET", "PRE", "CAI" }) Environment.SetEnvironmentVariable("EXE_" + v + "_URL", "http://127.0.0.1:" + pu); }
            var guard = new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }.Select(a => Path.Combine(App.Raiz, a)).ToDictionary(a => a, a => File.Exists(a) ? File.ReadAllBytes(a) : null);
            try
            {
                Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; App.Aj.Posicion = false; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; App.Aj.JuegosAviso = false; App.Aj.MusVolumen = 0;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var t = new Timer { Interval = 200 };
                t.Tick += (s, e) => { var cont = Todos(p).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; t.Stop(); _ = Pasos(p); }; p.Shown += (s, e) => t.Start(); Application.Run(p);
            }
            finally { foreach (var kv in guard) if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); }
        }
    }
}
