// EL CHAT DE TWITCH, SOLO LEER (28/12/2026; lo usa Herramientas\ChatDirecto.cs). Twitch deja leer cualquier chat sin cuenta entrando como «justinfan» + un número: no se puede escribir ni ver nada privado.
//   Va por IRC dentro de un WebSocket (wss://irc-ws.chat.twitch.tv). Lee() entiende una línea: quién, su color, el texto con sus emotes, y las fiestas (suscripciones, regalos, bits y raids), ya en español.
//   Se vuelve a conectar solo. Los emotes cuentan letras enteras (un emoji es una), no como C#: por eso Trozos.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public class MensajeTw
    {
        public string Id = "", Quien = "", Texto = "", Fiesta = "", Es = "", Idioma = ""; public Color Color; public int T; public List<(string t, string emote)> Trozos = new List<(string, string)>();
        /// sin los emotes, para decirlo o traducirlo
        public string Letras => Regex.Replace(string.Concat(Trozos.Where(x => x.emote == null).Select(x => x.t)), @"\s+", " ").Trim();
    }

    public class TwitchChat
    {
        public event Action<MensajeTw> Llega; public event Action<string> Estado; CancellationTokenSource fin; public string Canal { get; private set; } = ""; public static Func<string> Direccion = () => "wss://irc-ws.chat.twitch.tv:443";
        /// «https://www.twitch.tv/Nombre» o «@nombre» → nombre. "" = eso no es un canal
        public static string Nombre(string t) { t = (t ?? "").Trim().TrimStart('@', '#'); var m = Regex.Match(t, @"twitch\.tv/(?:popout/)?(\w+)", RegexOptions.IgnoreCase); if (m.Success) t = m.Groups[1].Value; t = t.ToLowerInvariant(); return Regex.IsMatch(t, @"^[a-z0-9_]{2,25}$") ? t : ""; }
        public void Abrir(string canal) { Cerrar(); Canal = canal; var c = fin = new CancellationTokenSource(); Task.Run(() => Siempre(c.Token)); }
        public void Cerrar() { fin?.Cancel(); fin = null; }
        async Task Siempre(CancellationToken ct)
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            for (int falla = 0; !ct.IsCancellationRequested; falla++)
            {
                try { await Una(ct, () => falla = 0); } catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; } catch (WebSocketException) { /* se ha ido internet: ya se dice abajo */ } catch (Exception ex) { if (falla == 0) App.Log("chat de twitch", ex); }
                if (ct.IsCancellationRequested) return; Estado?.Invoke("Sin conexión. Vuelvo a probar…"); try { await Task.Delay(Math.Min(30000, 1500 << Math.Min(falla, 5)), ct); } catch (OperationCanceledException) { return; }
            }
        }
        async Task Una(CancellationToken ct, Action bien)
        {
            using (var w = new ClientWebSocket())
            {
                w.Options.KeepAliveInterval = TimeSpan.FromSeconds(30); Estado?.Invoke("Conectando…"); using (var corta = CancellationTokenSource.CreateLinkedTokenSource(ct)) { corta.CancelAfter(25000); await w.ConnectAsync(new Uri(Direccion()), corta.Token); }
                async Task Manda(string t) => await w.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(t + "\r\n")), WebSocketMessageType.Text, true, ct);
                await Manda("CAP REQ :twitch.tv/tags twitch.tv/commands"); await Manda("NICK justinfan" + new Random().Next(10000, 99999)); await Manda("JOIN #" + Canal); var b = new byte[16384]; bool dentro = false; int oido = App.Ahora;
                using (var vigila = new Timer(_ => { if (!dentro && unchecked(App.Ahora - oido) > 9000) Estado?.Invoke("No encuentro ese canal. ¿Está bien escrito?"); else if (unchecked(App.Ahora - oido) > 420000) try { w.Abort(); } catch { } }, null, 9500, 9500))   // Twitch saluda cada 5 minutos: si en 7 no ha dicho nada, se ha caído
                    while (!ct.IsCancellationRequested && w.State == WebSocketState.Open)
                    {
                        var ms = new MemoryStream(); WebSocketReceiveResult r; do { r = await w.ReceiveAsync(new ArraySegment<byte>(b), ct); if (r.MessageType == WebSocketMessageType.Close) return; ms.Write(b, 0, r.Count); if (ms.Length > 1 << 20) return; } while (!r.EndOfMessage); if (dentro) oido = App.Ahora;
                        foreach (var l in Encoding.UTF8.GetString(ms.ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            if (l.StartsWith("PING")) { await Manda("PONG" + l.Substring(4)); continue; } if (l.Contains(" RECONNECT") && !l.Contains("PRIVMSG")) return; if (!dentro && l.Contains(" ROOMSTATE #")) { dentro = true; oido = App.Ahora; bien(); Estado?.Invoke("Conectado"); continue; }
                            MensajeTw m = null; try { m = Lee(l); } catch (Exception ex) { App.Log("chat de twitch: línea rara", ex); } if (m != null) Llega?.Invoke(m);
                        }
                    }
            }
        }
        // ---------- entender una línea ----------
        static readonly Color[] serie = new[] { 0xFF4A4A, 0x4A8CFF, 0x3CD070, 0xE05A5A, 0xFF7F50, 0x9ACD32, 0xFF6A2A, 0x2EB87A, 0xDAA520, 0xF07ABE, 0x5FB0C0, 0x4AA8FF, 0xFF69B4, 0xA068F0, 0x30E090 }.Select(x => Color.FromArgb(255, Color.FromArgb(x))).ToArray();
        static string Suelta(string v) => Regex.Replace(v, @"\\([:snr\\])", m => m.Groups[1].Value == ":" ? ";" : m.Groups[1].Value == "s" ? " " : m.Groups[1].Value == "\\" ? "\\" : "");
        public static MensajeTw Lee(string l)
        {
            var g = new Dictionary<string, string>(); if (l.StartsWith("@")) { int e = l.IndexOf(' '); if (e < 0) return null; foreach (var p in l.Substring(1, e - 1).Split(';')) { int i = p.IndexOf('='); if (i > 0) g[p.Substring(0, i)] = Suelta(p.Substring(i + 1)); } l = l.Substring(e + 1); }
            var m = Regex.Match(l, @"^:(?:(\w+)!\S+|\S+) (PRIVMSG|USERNOTICE) #\w+(?: :(.*))?$", RegexOptions.Singleline); if (!m.Success) return null; string G(string k) => g.TryGetValue(k, out var v) ? v : ""; int N(string k) => int.TryParse(G(k), out int v) ? v : 0;
            var o = new MensajeTw { Id = G("id"), Quien = G("display-name") != "" ? G("display-name") : m.Groups[1].Success && m.Groups[1].Value != "" ? m.Groups[1].Value : G("login"), Texto = m.Groups[3].Value, T = App.Ahora }; if (o.Texto.StartsWith("\u0001ACTION ")) { o.Texto = o.Texto.Substring(8).TrimEnd('\u0001'); }
            var co = G("color"); o.Color = Claro(Regex.IsMatch(co, "^#[0-9A-Fa-f]{6}$") ? ColorTranslator.FromHtml(co) : serie[o.Quien.Sum(c => c) % serie.Length]); o.Trozos = Partir(o.Texto, G("emotes"));
            if (m.Groups[2].Value == "USERNOTICE")
            {
                int me = N("msg-param-cumulative-months"), gr = N("msg-param-viewerCount"), re = N("msg-param-mass-gift-count"); var a = G("msg-param-recipient-display-name"); switch (G("msg-id"))
                {
                    case "sub": case "resub": o.Fiesta = me > 1 ? $"se ha suscrito: {me} meses ya" : "se ha suscrito"; break; case "subgift": case "anonsubgift": o.Fiesta = "ha regalado una suscripción a " + a; break; case "submysterygift": case "anonsubmysterygift": o.Fiesta = re == 1 ? "ha regalado una suscripción" : $"ha regalado {re} suscripciones"; break;
                    case "raid": o.Fiesta = $"viene con {gr} personas"; break; case "announcement": break; default: return null;
                }
            }
            else if (N("bits") > 0) o.Fiesta = $"ha mandado {N("bits")} bits"; return o.Quien == "" || o.Texto.Trim() == "" && o.Fiesta == "" ? null : o;
        }
        /// que se lea encima de algo oscuro
        static Color Claro(Color c) { double l = (0.3 * c.R + 0.59 * c.G + 0.11 * c.B) / 255; if (l >= 0.45) return c; double k = (0.45 - l) / (1 - l); return Color.FromArgb((int)(c.R + (255 - c.R) * k), (int)(c.G + (255 - c.G) * k), (int)(c.B + (255 - c.B) * k)); }
        /// «25:0-4,12-16/1902:6-10»: de qué letra a qué letra va cada emote
        static List<(string, string)> Partir(string t, string em)
        {
            var o = new List<(string, string)>(); var le = new List<int>(); for (int i = 0; i < t.Length; i++) { le.Add(i); if (char.IsHighSurrogate(t[i]) && i + 1 < t.Length) i++; } le.Add(t.Length); var hu = new List<(int a, int b, string id)>();
            foreach (var x in em.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)) { var p = x.Split(':'); if (p.Length != 2 || !Regex.IsMatch(p[0], @"^\w{1,80}$")) continue; foreach (var r in p[1].Split(',')) { var q = r.Split('-'); if (q.Length == 2 && int.TryParse(q[0], out int a) && int.TryParse(q[1], out int b) && a >= 0 && b >= a && b + 1 < le.Count) hu.Add((a, b, p[0])); } }
            int va = 0; foreach (var (a, b, id) in hu.OrderBy(x => x.a)) { if (a < va) continue; if (a > va) o.Add((t.Substring(le[va], le[a] - le[va]), null)); o.Add((t.Substring(le[a], le[b + 1] - le[a]), id)); va = b + 1; } if (le[va] < t.Length) o.Add((t.Substring(le[va]), null)); return o;
        }
    }
}
