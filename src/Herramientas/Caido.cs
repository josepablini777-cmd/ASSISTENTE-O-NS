// =====================================================================
//  ¿ESTÁ CAÍDO? (botón «¿Está caído?», c00lgui:caido; voz «está caído»): si no va Steam, Discord, Roblox, Epic o Minecraft, ¿son ellos o eres tú?
//  Dos preguntas a cada uno: lo que dice su página de estado (Discord, Epic y Roblox la tienen; Steam y Minecraft no) y si contesta desde este PC.
//  Antes se mira tu internet (Internet_): sin red, sin salida del router, las DNS o una wifi que pide entrar en su página. Si falla lo tuyo, lo de los demás no se juzga.
//  Las páginas de estado tardan a veces en reconocerlo: si dicen que va y desde aquí no contesta, se dicen las dos cosas. Nada se da por caído sin repetirlo.
//  AVÍSAME CUANDO VUELVA: lo mira cada 2 minutos (12 horas como mucho). Si no, solo se conecta con la ventana abierta. No manda nada tuyo.
//  Pruebas: EXE_CAI_URL = servidor de mentira; «https://web/x» se pide como «<EXE_CAI_URL>/web/x».
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Caido
    {
        public enum Va { Mirando, Bien, Regular, Mal, NoSe }
        public class Servicio
        {
            public string Id, Nombre, Pagina; public (string que, string url)[] Toques; public Func<Task<Parte>> Oficial;
            public Va Va = Va.Mirando; public string Texto = "Mirando…"; public DateTime? Vigilar;
        }
        /// lo que dice su página de estado: qué falla, y si es gordo
        public class Parte { public List<string> Falla = new List<string>(); public bool Gordo, Obras; }

        static readonly string Falsa = Environment.GetEnvironmentVariable("EXE_CAI_URL") ?? ""; static bool Prueba => Falsa != "";
        static string U(string u) => Prueba ? Falsa + "/" + u.Substring(u.IndexOf("://", StringComparison.Ordinal) + 3) : u;
        static readonly HttpClient http = Cliente(); static HttpClient Cliente() { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var h = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 4000000 }; h.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0"); return h; }

        public static readonly Servicio[] Todos =
        {
            new Servicio { Id = "steam", Nombre = "Steam", Pagina = "https://help.steampowered.com/", Toques = new[] { ("conectarse", "tcp"), ("la tienda", "https://store.steampowered.com/api/storesearch/?term=portal&cc=es"), ("la comunidad", "https://steamcommunity.com/") } },
            new Servicio { Id = "discord", Nombre = "Discord", Pagina = "https://discordstatus.com/", Toques = new[] { ("Discord", "https://discord.com/api/v10/gateway") }, Oficial = () => Statuspage("discordstatus.com", "") },
            new Servicio { Id = "roblox", Nombre = "Roblox", Pagina = "https://status.roblox.com/", Toques = new[] { ("el programa", "https://clientsettings.roblox.com/v2/client-version/WindowsPlayer"), ("la web", "https://www.roblox.com/") }, Oficial = Roblox },
            new Servicio { Id = "epic", Nombre = "Epic Games y Fortnite", Pagina = "https://status.epicgames.com/", Toques = new[] { ("entrar en la cuenta", "https://account-public-service-prod.ol.epicgames.com/account/api/oauth/verify") }, Oficial = () => Statuspage("status.epicgames.com", "|Fortnite|LEGO Fortnite|Fortnite Festival|Rocket League|Fall Guys|Epic Games Store|") },
            new Servicio { Id = "minecraft", Nombre = "Minecraft", Pagina = "https://help.minecraft.net/", Toques = new[] { ("entrar en servidores", "https://sessionserver.mojang.com/"), ("la cuenta", "https://api.minecraftservices.com/publickeys"), ("el inicio de sesión de Xbox", "https://user.auth.xboxlive.com/user/authenticate"), ("descargar versiones", "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json") } },
        };

        // ---------- lo suyo: las páginas de estado ----------
        static async Task<Dictionary<string, object>> Json(string u) { using (var r = await http.GetAsync(U(u))) { r.EnsureSuccessStatusCode(); return D.Dic(new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(await r.Content.ReadAsStringAsync())); } }
        static readonly Dictionary<string, string> Trad = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["API"] = "enviar mensajes", ["Gateway"] = "conectarse", ["CloudFlare"] = "conectarse", ["Media Proxy"] = "ver fotos y vídeos", ["Desktop"] = "el programa de PC", ["Push Notifications"] = "los avisos", ["Search"] = "buscar", ["Web"] = "la web", ["Voice"] = "las llamadas de voz",
            ["Login"] = "entrar", ["Matchmaking"] = "buscar partida", ["Parties, Friends, and Messaging"] = "amigos y grupos", ["Voice Chat"] = "el chat de voz", ["Item Shop"] = "la tienda", ["Game Services"] = "los servidores", ["Website"] = "la web", ["Stats and Leaderboards"] = "las estadísticas", ["Stats & Leaderboards"] = "las estadísticas",
            ["Download/Installation"] = "descargar juegos", ["Purchasing/Refunding"] = "comprar", ["Payment Process"] = "pagar", ["Store Browsing"] = "ver la tienda", ["Games"] = "jugar", ["Mobile App"] = "el móvil", ["Avatar"] = "el avatar", ["Playing"] = "jugar", ["Anti-cheat"] = "el antitrampas", ["Achievements"] = "los logros",
        };
        static string Es(string n) => Trad.TryGetValue(n ?? "", out var t) ? t : n;
        // de Discord solo lo que te afecta: ni los pagos a creadores, ni los impuestos, ni las apps del móvil
        static readonly string[] DeDiscord = { "API", "Gateway", "CloudFlare", "Media Proxy", "Desktop", "Push Notifications", "Search", "Web" };
        /// grupos = "" es Discord; si no, |solo|estos|grupos|
        static async Task<Parte> Statuspage(string web, string grupos)
        {
            var cs = (D.Get(await Json("https://" + web + "/api/v2/summary.json"), "components") as object[] ?? throw new Exception("respuesta rara")).Select(D.Dic).Where(x => x != null).ToList(); string S(Dictionary<string, object> d, string k) => D.Str(D.Get(d, k)) ?? "";
            var nom = cs.Where(c => D.Get(c, "group") is bool b && b).ToDictionary(c => S(c, "id"), c => S(c, "name")); var r = new Parte(); var malas = new HashSet<string>();
            foreach (var c in cs)
            {
                var st = S(c, "status"); if (st == "operational" || st == "" || D.Get(c, "group") is bool b && b) continue; nom.TryGetValue(S(c, "group_id"), out var gr); gr = gr ?? ""; string n = S(c, "name"), t;
                if (grupos == "") { if (gr == "Voice") t = Es("Voice"); else if (DeDiscord.Contains(n)) t = Es(n); else continue; } else { if (gr == "" || !grupos.Contains("|" + gr + "|")) continue; t = gr + " (" + Es(n) + ")"; }
                if (malas.Add(t)) r.Falla.Add(t); if (st == "major_outage") r.Gordo = true; if (st == "under_maintenance") r.Obras = true;
            }
            return r;
        }
        static async Task<Parte> Roblox()
        {
            var d = D.Dic(D.Get(await Json("http://hostedstatus.com/1.0/status/59db90dbcdeb2f04dadcf16d"), "result")); var r = new Parte(); var gs = D.Get(d, "status") as object[] ?? throw new Exception("respuesta rara");
            foreach (var g in gs.Select(D.Dic).Where(x => (D.Str(D.Get(x, "name")) ?? "") != "Creator")) foreach (var c in (D.Get(g, "containers") as object[] ?? new object[0]).Select(D.Dic))
            {
                int n = D.Int(D.Get(c, "status_code")); if (n <= 100) continue; var t = Es(D.Str(D.Get(c, "name"))); if (!r.Falla.Contains(t)) r.Falla.Add(t); if (n >= 500) r.Gordo = true; if (n == 200) r.Obras = true;   // 200 obras, 300 lento, 400 falla en parte, 500 caído
            }
            return r;
        }

        // ---------- desde aquí ----------
        static async Task<bool> Conecta(string h, int puerto, int ms)
        {
            if (Prueba) return await Contesta("https://tcp/" + h);
            using (var c = new TcpClient()) try { var t = c.ConnectAsync(h, puerto); if (await Task.WhenAny(t, Task.Delay(ms)) != t) { _ = t.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted); return false; } await t; return c.Connected; } catch { return false; }
        }
        /// ¿contesta? Un «no puedes pasar» (403, 404…) también es contestar: está vivo
        static async Task<bool> Contesta(string u) { try { using (var r = await http.GetAsync(U(u), HttpCompletionOption.ResponseHeadersRead)) return (int)r.StatusCode < 500; } catch { return false; } }
        /// Steam: pide la lista de servidores donde se conecta el programa y llama a la puerta de varios
        static async Task<bool> SteamConecta()
        {
            try
            {
                var l = D.Get(D.Dic(D.Get(await Json("https://api.steampowered.com/ISteamDirectory/GetCMListForConnect/v1/?cellid=0"), "response")), "serverlist") as object[] ?? new object[0];
                foreach (var e in l.Select(x => D.Str(D.Get(D.Dic(x), "endpoint")) ?? "").Where(x => x.Contains(":")).Take(3)) { var p = e.Split(':'); if (await Conecta(p[0], int.Parse(p[1]), 6000)) return true; }
            }
            catch { }
            return false;
        }
        static async Task<bool> Toca(string u) { for (int i = 0; i < 2; i++) { if (i > 0) await Task.Delay(Prueba ? 50 : 1500); if (u == "tcp" ? await SteamConecta() : await Contesta(u)) return true; } return false; }

        // ---------- lo tuyo ----------
        public static Va Red_ = Va.Mirando; public static string RedTexto = "Mirando…";
        /// ¿hay DNS de IPv6 puestas en un PC que no sale por IPv6? Windows las prueba primero y a ratos se queda esperando (lo hacía Anti-anuncios PC hasta el 24/12/2026)
        static bool SinIpv6()
        {
            try { return SinAnuncios.Actuales().Any(d => d.StartsWith("2")) && !NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up).SelectMany(n => n.GetIPProperties().UnicastAddresses).Any(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6 && Regex.IsMatch(a.Address.ToString(), "^[23]")); } catch { return false; }
        }
        public static int PruebaDns = -1;
        /// internet va, pero ¿cuánto tarda en encontrar una web nueva? Se pregunta por un nombre que no existe, para que no salga de la memoria de Windows.
        /// Unas DNS que no contestan (las de IPv6 en un PC sin IPv6) son 11 segundos de espera en cada web, y parece que «va lento internet»
        static async Task<(Va, string)> Lentas()
        {
            int t = Environment.TickCount; if (!Prueba) await Task.Run(() => { try { System.Net.Dns.GetHostAddresses("x" + Guid.NewGuid().ToString("N").Substring(0, 10) + ".example.com"); } catch { } });
            int ms = PruebaDns >= 0 ? PruebaDns : unchecked(Environment.TickCount - t); bool cojas = !Prueba && SinIpv6(); if (ms < 3000 && !cojas) return (Va.Bien, "Tu internet va bien.");
            return (Va.Regular, (cojas && ms < 3000 ? "Va, pero a ratos tarda unos 11 segundos en encontrar una web nueva (tienes unas DNS que no contestan). " : $"Va, pero tarda {Math.Round(ms / 1000.0)} segundos en encontrar cada web nueva (las DNS). ") + (SinAnuncios.OpcionActual() != null ? "Abre Anti-anuncios PC y vuelve a poner el que tienes: ya está arreglado." : "Prueba otro DNS en Anti-anuncios PC."));
        }
        static async Task<(Va, string)> Internet_()
        {
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    using (var r = await http.GetAsync(U("http://www.msftconnecttest.com/connecttest.txt")))
                    { var t = await r.Content.ReadAsStringAsync(); if (t.Trim() == "Microsoft Connect Test") return await Lentas(); if ((int)r.StatusCode < 400) return (Va.Mal, "La wifi te pide entrar en su página antes de dejarte pasar. Abre el navegador."); }
                }
                catch { }
            }
            if (await Conecta("1.1.1.1", 443, 5000) || await Conecta("8.8.8.8", 443, 5000))
            {
                bool nombres = Prueba ? false : await Task.Run(() => { try { return System.Net.Dns.GetHostAddresses("www.microsoft.com").Length > 0; } catch { return false; } });
                return nombres ? (Va.Bien, "Tu internet va.") : (Va.Mal, "Hay internet, pero tu PC no encuentra las webs (fallan las DNS). Si usas Anti-anuncios PC, prueba COMO ESTABA.");
            }
            var pu = Prueba ? null : NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).SelectMany(n => n.GetIPProperties().GatewayAddresses).Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && a.ToString() != "0.0.0.0");
            if (pu == null) return (Va.Mal, "No estás conectado: mira el cable o la wifi.");
            try { using (var p = new Ping()) if ((await p.SendPingAsync(pu, 1500)).Status == IPStatus.Success) return (Va.Mal, "Llegas al router, pero de ahí no sale a internet. Reinícialo; si sigue, es tu compañía."); } catch { }
            return (Va.Mal, "No sales a internet y el router no contesta. Mira el cable o la wifi, y reinícialo.");
        }

        // ---------- juntarlo ----------
        static string Y(IEnumerable<string> l) { var a = l.ToList(); return a.Count <= 1 ? string.Join("", a) : a.Count > 3 ? string.Join(", ", a.Take(3)) + " y " + (a.Count - 3) + " cosas más" : string.Join(", ", a.Take(a.Count - 1)) + " y " + a.Last(); }
        /// of = lo que dice su página (null = no la tiene o no se ha podido leer); no = lo que no contesta desde aquí, de tantos
        public static (Va, string) Decidir(bool tieneOficial, Parte of, List<string> no, int tantos)
        {
            bool nada = no.Count == tantos;
            if (of != null && of.Falla.Count > 0) return (of.Gordo || nada ? Va.Mal : Va.Regular, (of.Obras && !of.Gordo ? "Están de obras: " : "Lo reconocen ellos. Falla: ") + Y(of.Falla) + ".");
            if (nada) return (Va.Mal, tieneOficial && of != null ? "No contesta desde tu PC, aunque su página dice que va. O aún no lo han apuntado, o algo lo corta aquí." : "No contesta. Parece caído.");
            if (no.Count > 0) return (Va.Regular, "Va a medias. No contesta: " + Y(no) + ".");
            return (Va.Bien, tieneOficial && of == null ? "Contesta bien. Su página de estado no la he podido leer." : "Funciona.");
        }
        static async Task Uno(Servicio s)
        {
            Parte of = null; var o = s.Oficial == null ? null : Task.Run(async () => { for (int i = 0; ; i++) try { return await s.Oficial(); } catch when (i < 1) { await Task.Delay(500); } catch { return null; } });
            var ts = s.Toques.Select(t => (t.que, r: Toca(t.url))).ToList(); await Task.WhenAll(ts.Select(t => t.r)); if (o != null) of = await o;
            var no = ts.Where(t => !t.r.Result).Select(t => t.que).ToList(); var (v, x) = Decidir(s.Oficial != null, of, no, ts.Count);
            if (Red_ == Va.Mal && v != Va.Bien) { v = Va.NoSe; x = "No lo sé: primero hay que arreglar tu internet."; }
            s.Va = v; s.Texto = x;
        }
        static bool mirando; static DateTime mirado = DateTime.MinValue; public static bool Mirando => mirando;
        public static async Task Mirar(bool solo = false)
        {
            if (mirando) return; mirando = true; Refrescar();
            try { var (v, t) = await Internet_(); Red_ = v; RedTexto = t; Refrescar(); await Task.WhenAll(Todos.Where(s => !solo || s.Vigilar != null).Select(async s => { await Uno(s); Refrescar(); })); if (!solo) mirado = DateTime.Now; }
            catch (Exception ex) { App.Log("caido", ex); }
            finally { mirando = false; Refrescar(); }
        }
        public static string Veredicto
        {
            get
            {
                if (Red_ == Va.Mirando || Todos.Any(s => s.Va == Va.Mirando)) return "Mirando…"; if (Red_ == Va.Mal) return "Es cosa tuya: falla tu internet.";
                var m = Todos.Where(s => s.Va == Va.Mal).Select(s => s.Nombre).ToList(); var r = Todos.Where(s => s.Va == Va.Regular).Select(s => s.Nombre).ToList();
                return m.Count > 0 ? "No eres tú: " + Y(m) + (m.Count == 1 ? " está caído." : " están caídos.") : r.Count > 0 ? "Puede que no seas tú: " + Y(r) + (r.Count == 1 ? " va a medias." : " van a medias.") : Red_ == Va.Regular ? "Ellos van bien, pero a tu internet le cuesta arrancar." : "Todo funciona. Si algo no te va, es de tu PC.";
            }
        }

        // ---------- avisar cuando vuelva ----------
        static Timer reloj; static int vuelta; public static string UltimoAviso = "", UltimoAbierto = "";
        public static void Vigilar(Servicio s) { s.Vigilar = s.Vigilar == null ? DateTime.Now : (DateTime?)null; Encender(); Refrescar(); }
        static void Encender()
        {
            if (reloj == null) { reloj = new Timer { Interval = 60000 }; reloj.Tick += async (s, e) => { try { await Vuelta(); } catch (Exception ex) { App.Log("caido", ex); } }; }
            if (Todos.Any(s => s.Vigilar != null) || Ventana != null && Ventana.Visible) reloj.Start(); else reloj.Stop();
        }
        public static async Task Vuelta()
        {
            foreach (var s in Todos) if (s.Vigilar != null && (DateTime.Now - s.Vigilar.Value).TotalHours > 12) s.Vigilar = null;
            bool ve = Ventana != null && !Ventana.IsDisposed && Ventana.Visible, vi = Todos.Any(s => s.Vigilar != null); if (!ve && !vi) { reloj?.Stop(); return; }
            if (++vuelta % 2 == 0 || ve || Prueba) await Mirar(!ve); foreach (var s in Todos.Where(x => x.Vigilar != null && x.Va == Va.Bien).ToList()) Volvio(s);
        }
        static void Volvio(Servicio s)
        {
            s.Vigilar = null; var t = UltimoAviso = "¡" + s.Nombre + " ya funciona!"; var p = App.Panel;
            if (p != null) { if (p.Escondido) { Bandeja.UltimoGlobo = t; Sentado.Avisar(t); } else if (!p.Ocupado && !Clips.Jugando) p.Decir(t); }
            Tarjeta.Poner(new Tarjeta.Datos { Titulo = t, Texto = "Ya puedes volver a entrar.", Ms = 15000 }); Refrescar();
        }
        static void Ver(Servicio s) { UltimoAbierto = s.Pagina; if (!Prueba) Process.Start(new ProcessStartInfo(s.Pagina) { UseShellExecute = true }); }

        // ---------- la ventana ----------
        const int CW = 640, FILA = 62, Y0 = 118, CH = Y0 + 6 * FILA + 50; public static Form Ventana; static bool saliendo; static Button bMirar; static readonly Dictionary<Servicio, Button> avisar = new Dictionary<Servicio, Button>();
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; avisar.Clear(); var f = VentanaHerr.Nueva("¿Está caído?", CW, CH, Pintar, () => saliendo); bMirar = HBoton.Nuevo("", CW - 176, 60, 160, 32, () => _ = Mirar(), 8.5); f.Controls.Add(bMirar); int y = Y0 + FILA;
                foreach (var s in Todos) { var ss = s; f.Controls.Add(HBoton.Nuevo(s.Oficial != null ? "SU PÁGINA" : "SU AYUDA", CW - 116, y + 4, 100, 24, () => Ver(ss), 8)); var b = HBoton.Nuevo("", CW - 116, y + 31, 100, 24, () => Vigilar(ss), 8); avisar[s] = b; f.Controls.Add(b); y += FILA; }
                f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; f.VisibleChanged += (s, e) => Encender(); Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); if (Math.Abs((DateTime.Now - mirado).TotalSeconds) > 30) _ = Mirar();
        }
        public static void CerrarTodo() { reloj?.Stop(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; bMirar.Text = mirando ? "MIRANDO…" : "MIRAR OTRA VEZ"; HBoton.Marcar(bMirar, false, mirando);
            foreach (var p in avisar) { var s = p.Key; p.Value.Visible = s.Vigilar != null || s.Va == Va.Mal || s.Va == Va.Regular; p.Value.Text = s.Vigilar != null ? "✔ TE AVISO" : "AVÍSAME"; HBoton.Marcar(p.Value, s.Vigilar != null); } Ventana.Invalidate();
        }
        static Color Col(Va v) => v == Va.Bien ? Color.FromArgb(80, 215, 110) : v == Va.Regular ? Color.FromArgb(255, 200, 70) : v == Va.Mal ? Color.FromArgb(240, 80, 70) : Color.FromArgb(140, 140, 140);
        static void Pintar(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ft = G.FntP("Arial", 13, FontStyle.Bold)) using (var fb = G.FntP("Arial", 11, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var bl = new SolidBrush(Color.White)) using (var cl = new SolidBrush(Color.FromArgb(225, 225, 225))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var pen = new Pen(Tema.TC(70), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord })
            {
                g.DrawString(Veredicto, ft, bl, new RectangleF(14, 56, CW - 204, 44), sf); int y = Y0;
                void Fila(Va v, string n, string t, bool botones)
                {
                    g.DrawLine(pen, 12, y - 2, CW - 12, y - 2); using (var b = new SolidBrush(Col(v))) g.FillEllipse(b, 18, y + 20, 18, 18);
                    using (var os = new Pen(Color.FromArgb(230, 20, 20, 20), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { if (v == Va.Bien) g.DrawLines(os, new[] { new PointF(23, y + 29.5f), new PointF(26, y + 33), new PointF(31.5f, y + 25.5f) }); else if (v == Va.Mal) { g.DrawLine(os, 23.5f, y + 25.5f, 30.5f, y + 32.5f); g.DrawLine(os, 30.5f, y + 25.5f, 23.5f, y + 32.5f); } else if (v == Va.Regular) { g.DrawLine(os, 27, y + 24, 27, y + 30); g.DrawLine(os, 27, y + 33.6f, 27, y + 34); } }   // también se distingue sin ver los colores
                    g.DrawString(n, fb, bl, 48, y + 4); g.DrawString(t, fp, v == Va.Mirando ? gr : cl, new RectangleF(48, y + 24, CW - 48 - (botones ? 126 : 16), 32), sf); y += FILA;
                }
                Fila(Red_, "Tu internet", RedTexto, false); foreach (var s in Todos) Fila(s.Va, s.Nombre, s.Texto, true);
                g.DrawLine(pen, 12, y - 2, CW - 12, y - 2); g.DrawString("Pregunto a sus páginas de estado y pruebo a conectar desde tu PC. A veces ellos tardan en reconocer que algo falla. Steam y Minecraft no tienen página de estado: solo pruebo si contestan.", fp, gr, new RectangleF(14, y + 6, CW - 28, 34));
            }
        }
    }
}
