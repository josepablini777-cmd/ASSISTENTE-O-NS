// =====================================================================
//  EL CHAT DE TU DIRECTO (28/12/2026; botón c00lgui:chat): el chat de un canal de Twitch encima del juego, leído en voz alta y pasado al español. Sin cuenta: solo lee (Nucleo\Twitch.cs).
//  Para quien tiene un solo monitor. También como página de OBS (Directo.cs, «chat»). No se guarda nada de lo que dice la gente; del canal, solo el nombre.
//  En voz alta: con la voz de «Que lo diga». Se salta los bots, los mandatos (!algo), lo repetido y lo que es solo emotes; si se acumula, dice lo último.
//  Pintor = lo dibuja igual en el juego y en la ventana.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class ChatDirecto
    {
        public class Datos { public string Canal = "", Sitio = "bi", Tam = "2"; public bool Encima = true, Leer, Traducir = true; } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("chat.json"); static void Guarda() => Almacen.Guardar("chat.json", D_);
        public static readonly Vista V = new Vista("El chat de tu directo", 620, 640, Construir) { Pie = () => Encendido ? dice : "Solo lee el chat: no hace falta cuenta ni contraseña." };
        static TwitchChat tw; static string dice = "", canal = null; public static bool Encendido => tw != null; public static string Dice => dice; public static readonly List<MensajeTw> L = new List<MensajeTw>(); static System.Windows.Forms.Timer reloj; static Capa capa; static string pintada = ""; static Lienzo lista; const int DURA = 25000;

        public static void Encender(string c)
        {
            var n = TwitchChat.Nombre(c); if (n == "") { V.Di("Escribe el nombre del canal, o pega su enlace.", true); return; } Apagar(); D_.Canal = n; Guarda(); canal = null; L.Clear(); dice = "Conectando…"; var t = tw = new TwitchChat(); t.Estado += e => App.Panel?.BeginInvoke((Action)(() => { if (tw != t) return; dice = e == "Conectado" ? "Leyendo el chat de " + n : e; V.F?.Invalidate(); })); t.Llega += m => App.Panel?.BeginInvoke((Action)(() => { if (tw == t) Mete(m); })); t.Abrir(n);
            if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 100 }; reloj.Tick += (s, e) => { try { Pinta(); } catch (Exception ex) { App.Log("chat", ex); } }; } reloj.Start(); V.Construir();
        }
        public static void Apagar() { tw?.Cerrar(); tw = null; reloj?.Stop(); capa?.Close(); capa?.Dispose(); capa = null; pintada = ""; cola.Clear(); if (leyendo) Decir.Callar(); V.Construir(); }

        // ---------- lo que llega ----------
        static readonly HashSet<string> bots = new HashSet<string>("nightbot streamelements streamlabs moobot fossabot wizebot botrixoficial soundalerts sery_bot kofistreambot tangiabot own3d pokemoncommunitygame".Split(' '));
        static readonly Dictionary<string, HashSet<string>> palabras = new Dictionary<string, string>
        {
            ["es"] = "el la los las que de y en un una es no si por con para se lo le me te mi tu su pero como muy ya esta este eso qué cómo está más hola jaja jajaja gracias bien todo nada porque cuando va ser hay", ["en"] = "the you is are and to of it that this i im i'm he she was what have with for not do dont don't can how your my so just we they be but like its it's on at when who why love good one there gonna",
            ["pt"] = "você não uma muito isso obrigado então mas ele ela tá é são meu minha com pra vc kkk kkkk também agora estou", ["fr"] = "je tu est les des pas une c'est le et vous nous mais avec pour dans très ça merci bonjour quoi j'ai suis", ["de"] = "ich du ist das nicht und der die ein eine wie was mit auf für aber auch bin hast danke schon", ["it"] = "che non sono il di è ma come ho questo grazie ciao perché sei anche molto della bello più",
        }.ToDictionary(x => x.Key, x => new HashSet<string>(x.Value.Split(' ')));
        /// en qué idioma parece que está ("" = ni idea). Se cuentan las palabras más corrientes de cada uno
        public static string Idioma(string t)
        {
            t = (t ?? "").ToLowerInvariant(); int Hay(string de, string a) => t.Count(c => c >= de[0] && c <= a[0]); if (Hay("\u3040", "\u30FF") > 0) return "ja"; if (Hay("\uAC00", "\uD7A3") > 0) return "ko"; if (Hay("\u4E00", "\u9FFF") > 1) return "zh"; if (Hay("\u0400", "\u04FF") > 2) return "ru";
            var ps = Regex.Matches(t, @"[\p{L}']+").Cast<Match>().Select(m => m.Value).ToList(); if (ps.Count == 0) return ""; var n = palabras.Select(x => (id: x.Key, n: ps.Count(x.Value.Contains))).OrderByDescending(x => x.n).ThenBy(x => x.id == "es" ? 0 : 1).ToList(); if (n[0].n == 0 || n[0].id != "es" && n[0].n < 2 && ps.Count > 3) return ""; return n[0].id;
        }
        public static async void Mete(MensajeTw m)
        {
            try
            {
                m.T = App.Ahora; L.Add(m); while (L.Count > 60) L.RemoveAt(0); foreach (var e in m.Trozos.Where(x => x.emote != null).Select(x => x.emote).Distinct().Take(8)) if (Emote(e) == null && !Lab.Prueba) _ = Web.Foto(Url(e));
                var le = m.Letras; m.Idioma = Idioma(le); if (D_.Traducir && m.Idioma != "" && m.Idioma != "es" && le.Length < 400 && TraductorMotor.Lista(m.Idioma) && traduciendo < 4) { traduciendo++; try { m.Es = (await TraductorMotor.Traducir(m.Idioma, new[] { le }))[0].Trim(); if (m.Es.Equals(le, StringComparison.OrdinalIgnoreCase)) m.Es = ""; } catch (Exception ex) { App.Log("chat: traducir", ex); } finally { traduciendo--; } }
                if (D_.Leer && Encendido) Lee(m);
            }
            catch (Exception ex) { App.Log("chat", ex); }
        }
        static int traduciendo; static string Url(string e) => "https://static-cdn.jtvnw.net/emoticons/v2/" + e + "/static/dark/2.0"; static Image Emote(string e) => Web.FotoYa(Url(e));

        // ---------- en voz alta ----------
        static readonly List<string> cola = new List<string>(); static bool leyendo; static string ultQuien = "", ultTexto = ""; static int ultT; public static Action<string> PruebaLee;
        /// lo que se diría de un mensaje. "" = no se dice
        public static string Hablado(MensajeTw m)
        {
            if (bots.Contains(m.Quien.ToLowerInvariant())) return ""; var n = Regex.Replace(Regex.Replace(m.Quien, @"[_\d]+|^[xX]{2,}|[xX]{2,}$", " "), @"(?<=[a-záéíóúñ])(?=[A-Z])", " ").Trim(); if (n.Length < 2) n = m.Quien; if (m.Fiesta != "") return n + " " + m.Fiesta + ". " + (m.Texto.StartsWith("!") ? "" : Corto(m.Es != "" ? m.Es : m.Letras));
            var t = m.Es != "" ? m.Es : m.Letras; if (t.StartsWith("!") || !t.Any(char.IsLetterOrDigit) || t == ultTexto && unchecked(App.Ahora - ultT) < 60000) return ""; bool otro = m.Quien != ultQuien || unchecked(App.Ahora - ultT) > 30000; ultQuien = m.Quien; ultTexto = t; ultT = App.Ahora; return (otro ? n + ": " : "") + Corto(t);
        }
        static string Corto(string t) { t = Regex.Replace(Regex.Replace(t, @"(.)\1{4,}", "$1$1$1"), @"(\w{2,8}?)\1{3,}", "$1$1"); t = Regex.Replace(t, @"\b(\S+)(\s+\1\b){2,}", "$1 $1", RegexOptions.IgnoreCase); if (t.Length <= 160) return t; int i = t.LastIndexOf(' ', 160); return t.Substring(0, i < 60 ? 160 : i) + "…"; }
        static async void Lee(MensajeTw m)
        {
            var t = Hablado(m); if (t == "") return; if (m.Fiesta != "") cola.Insert(0, t); else cola.Add(t); while (cola.Count > 4) cola.RemoveAt(m.Fiesta != "" ? cola.Count - 1 : 0); if (leyendo) return; leyendo = true;
            try { while (cola.Count > 0 && Encendido && D_.Leer) { if (Decir.Hablando) { await Task.Delay(150); continue; } var q = cola[0]; cola.RemoveAt(0); PruebaLee?.Invoke(q); await Decir.Di(q, false); await Task.Delay(120); } } catch (Exception ex) { App.Log("chat: leer", ex); if (V.SeVe) V.Di("No puedo leerlo: " + Web.Explicar(ex), true); } finally { leyendo = false; }
        }

        // ---------- dibujarlo ----------
        /// los mensajes, el último abajo. Devuelve lo que ocupan de alto; con g = null solo mide
        static float Pintor(Graphics g, Graphics mide, List<MensajeTw> ms, float x, float y, float an, float em, bool borde)
        {
            using (var fb = new Font("Segoe UI", em, FontStyle.Bold, GraphicsUnit.Pixel)) using (var fn = new Font("Segoe UI", em, FontStyle.Bold, GraphicsUnit.Pixel)) using (var bo = new Pen(Color.FromArgb(225, 0, 0, 0), em * 0.17f) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) using (var bl = new SolidBrush(Color.FromArgb(240, 240, 240)))
            {
                float li = em * 1.42f, es = em * 0.28f, y0 = y; var fmt = StringFormat.GenericTypographic; float An(string t, Font f) => mide.MeasureString(t, f, 9999, fmt).Width;
                void Pon(string t, Font f, Brush b, float px, float py) { if (g == null) return; if (!borde) { g.DrawString(t, f, b, px, py, fmt); return; } using (var p = new System.Drawing.Drawing2D.GraphicsPath()) { p.AddString(t, f.FontFamily, (int)f.Style, em, new PointF(px, py), fmt); g.DrawPath(bo, p); g.FillPath(b, p); } }
                foreach (var m in ms)
                {
                    float px = x; int q = App.Ahora - m.T; if (m.Fiesta != "" && g != null) { float hf = Alto(m); using (var b = new SolidBrush(Tema.TC(borde ? 150 : 90))) using (var p = Capa.Redondo(new RectangleF(x - em * 0.4f, y - em * 0.05f, an + em * 0.8f, hf + em * 0.1f), em * 0.35f)) g.FillPath(b, p); }
                    void Palabra(string t, Font f, Brush b) { float w = An(t, f); if (px > x && px + w > x + an) { px = x; y += li; } while (w > an && t.Length > 1) { int k = Math.Max(1, (int)(t.Length * an / w) - 1); Pon(t.Substring(0, k), f, b, px, y); t = t.Substring(k); y += li; w = An(t, f); } Pon(t, f, b, px, y); px += w + es; }
                    using (var c = new SolidBrush(m.Color)) Palabra(m.Quien + (m.Fiesta == "" ? ":" : ""), fb, c); if (m.Fiesta != "") foreach (var p in (m.Fiesta + (m.Trozos.Count > 0 ? "." : "")).Split(' ')) Palabra(p, fb, Brushes.White);
                    var tr = m.Es != "" ? new List<(string, string)> { (m.Es, null) }.Concat(m.Trozos.Where(z => z.emote != null)).ToList() : m.Trozos; foreach (var (t, e) in tr)
                    {
                        if (e != null && Emote(e) is Image im) { float h = em * 1.35f, w; lock (im) w = h * im.Width / Math.Max(1, im.Height); if (px > x && px + w > x + an) { px = x; y += li; } if (g != null) lock (im) g.DrawImage(im, px, y, w, h); px += w + es; }
                        else foreach (var p in t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) Palabra(p, fn, bl);
                    }
                    y += li + em * 0.22f;
                }
                return y - y0; float Alto(MensajeTw m) => Pintor(null, mide, new List<MensajeTw> { m }, x, 0, an, em, borde) - em * 0.22f;
            }
        }
        static void Pinta()
        {
            if (V.SeVe && lista != null && !lista.IsDisposed) { var kl = Clave(L); if (kl != claveV) { claveV = kl; lista.Invalidate(); } } if (!D_.Encima) { if (capa != null) { capa.Close(); capa.Dispose(); capa = null; pintada = ""; } return; }
            var ms = L.Where(m => unchecked(App.Ahora - m.T) < DURA).ToList(); ms = ms.Skip(Math.Max(0, ms.Count - 9)).ToList(); if (ms.Count == 0) { if (capa != null && capa.Visible) { capa.Hide(); pintada = ""; } return; } var k = Clave(ms) + D_.Sitio + D_.Tam; if (k == pintada && capa != null && capa.Visible) return; pintada = k;
            capa ??= new Capa("Chat del directo"); var a = Lab.Prueba ? new Rectangle(0, 0, 1920, 1080) : Capa.PantallaDelante(); float em = a.Height / 1080f * (D_.Tam == "1" ? 18 : D_.Tam == "3" ? 29 : 23); int w = (int)(a.Height * 0.44f * (D_.Tam == "3" ? 1.25f : 1)), mg = (int)(em * 0.7f); float an = w - mg * 2, tope = a.Height * 0.42f, h;
            using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) { g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; while (true) { h = Pintor(null, g, ms, mg, 0, an, em, true); if (h <= tope || ms.Count == 1) break; ms.RemoveAt(0); } }
            int hh = (int)Math.Min(h, a.Height * 0.8f) + mg; bool iz = D_.Sitio.EndsWith("i"), ar = D_.Sitio[0] == 'a'; capa.Pinta(iz ? a.X + (int)(a.Width * 0.012) : a.Right - w - (int)(a.Width * 0.012), ar ? a.Y + (int)(a.Height * 0.10) : a.Bottom - hh - (int)(a.Height * 0.20), w, hh, g => Pintor(g, g, ms, mg, mg / 2f, an, em, true));
        }
        static string claveV = ""; static string Clave(IEnumerable<MensajeTw> l) => string.Concat(l.Select(m => m.Id + m.T + (m.Es != "" ? "e" : "") + m.Trozos.Count(x => x.emote != null && Emote(x.emote) != null))); public static Bitmap PruebaCapa => capa?.Ultima;
        /// para la página de OBS (Directo.cs)
        public static object ParaObs() => new Dictionary<string, object> { ["c"] = ColorTranslator.ToHtml(Color.FromArgb(Tema.TC(255).ToArgb())), ["l"] = L.Skip(Math.Max(0, L.Count - 12)).Select(m => new Dictionary<string, object> { ["i"] = m.Id == "" ? m.T + m.Quien : m.Id, ["q"] = m.Quien, ["c"] = "#" + m.Color.R.ToString("x2") + m.Color.G.ToString("x2") + m.Color.B.ToString("x2"), ["f"] = m.Fiesta, ["t"] = (m.Es != "" ? new List<(string, string)> { (m.Es + " ", null) }.Concat(m.Trozos.Where(z => z.emote != null)) : m.Trozos).Select(z => new[] { z.Item1, z.Item2 == null ? "" : Url(z.Item2) }).ToArray() }).ToArray() };

        // ---------- la ventana ----------
        public static void Mostrar() => V.Mostrar(); public static void CerrarTodo() { tw?.Cerrar(); tw = null; reloj?.Stop(); capa?.Close(); capa?.Dispose(); capa = null; V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; V.Caja("canal", canal ?? D_.Canal, "Tu canal de Twitch, o el de quien quieras", 4, y, w - 174, 80, t => canal = t, t => Encender(t)); V.B(Encendido ? "PARAR" : "CONECTAR", w - 160, y, 160, 30, () => { if (Encendido) Apagar(); else Encender(canal ?? D_.Canal); }, 10, true); y += 44;
            V.Si("Verlo encima del juego", D_.Encima, 4, y, w, on => { D_.Encima = on; Guarda(); V.Construir(); }); y += 34;
            if (D_.Encima) { V.Fila(new[] { ("ai", "ARRIBA IZQ."), ("ad", "ARRIBA DER."), ("bi", "ABAJO IZQ."), ("bd", "ABAJO DER.") }, D_.Sitio, 4, y, 96, v => { D_.Sitio = v; Guarda(); }); V.Fila(new[] { ("1", "A"), ("2", "A+"), ("3", "A++") }, D_.Tam, 434, y, 44, v => { D_.Tam = v; Guarda(); }); y += 38; }
            V.Si("Leerlo en voz alta", D_.Leer, 4, y, w - 140, on => { D_.Leer = on; Guarda(); if (!on) { cola.Clear(); if (leyendo) Decir.Callar(); } else if (Decir.Lector?.Natural == true) VozLee.Calienta(); }); V.B("ELEGIR LA VOZ", w - 120, y, 120, 28, Decir.Mostrar, 8.5); y += 34;
            V.Si("Pasar al español lo que esté en otro idioma", D_.Traducir, 4, y, w, on => { D_.Traducir = on; Guarda(); V.Construir(); }); y += 36; if (D_.Traducir && !TraductorMotor.Lista("en")) y = Dictar.Falta(V, "en", y, w, false);
            int al = V.H - 152 - y; lista = V.Pinta(4, y, w, al, g => { using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(b, 0, 0, w, al); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; var ms = L.Skip(Math.Max(0, L.Count - 14)).ToList(); if (ms.Count == 0) { using (var f = G.FntP("Arial", 10)) using (var b = new SolidBrush(Vista.Gris)) g.DrawString(Encendido ? dice.StartsWith("Leyendo") ? "Cuando alguien escriba, sale aquí." : dice : "Aquí saldrá lo que escriban.", f, b, 14, 12); return; } while (ms.Count > 1 && Pintor(null, g, ms, 12, 0, w - 24, 15, false) > al - 14) ms.RemoveAt(0); Pintor(g, g, ms, 12, 8, w - 24, 15, false); }); y += al + 8;
            V.B("PONERLO EN OBS", 4, y, 150, 30, Directo.Mostrar, 9); V.T("Ahí está el enlace, en «El chat».", 164, y + 7, w - 170, 20, 9.5, Vista.Gris);
        }
    }
}
