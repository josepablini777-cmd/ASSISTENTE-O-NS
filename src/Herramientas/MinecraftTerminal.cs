// =====================================================================
//  La TERMINAL del servidor de Minecraft (27/12/2026, la pidió el usuario): lo que dice el servidor, en colores y con filtros, y una caja
//  para mandarle órdenes que las va sugiriendo en español (TAB completa, ↑ ↓ repiten las de antes). CHAT = lo dice en el juego.
//  Lo que pregunta la ventana de JUGADORES no sale aquí (McServidor.Mira lo calla).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Minecraft
    {
        static RichTextBox consola; static TextBox orden; static Lienzo pistas; static int puestas; static bool soloAviso; static string filtro = "todo"; static bool hablar; static readonly List<string> antes = new List<string>(); static int cual; static List<(string o, string q)> sug = new List<(string, string)>();
        /// {j} = un jugador. Lo que va entre <> lo escribe la persona
        static readonly (string o, string q, string desde)[] Ordenes =
        {
            ("time set day", "se hace de día", ""), ("time set night", "se hace de noche", ""), ("weather clear", "buen tiempo", ""), ("weather rain", "que llueva", ""), ("weather thunder", "tormenta", ""), ("say <mensaje>", "decir algo a todos", ""), ("title @a title \"<mensaje>\"", "en grande en su pantalla", "1.8"), ("list", "quién está dentro", ""),
            ("give {j} minecraft:<cosa> <cuántas>", "darle algo", ""), ("tp {j} <x> <y> <z>", "llevarlo a un sitio", ""), ("gamemode creative {j}", "ponerlo en creativo", ""), ("gamemode survival {j}", "ponerlo en supervivencia", ""), ("gamemode spectator {j}", "ponerlo de espectador", "1.8"), ("kill {j}", "matarlo", ""), ("tell {j} <mensaje>", "mensaje privado", ""),
            ("kick {j} <por qué>", "echarlo (puede volver)", ""), ("ban {j} <por qué>", "expulsarlo para siempre", ""), ("pardon {j}", "perdonarlo", ""), ("op {j}", "hacerlo admin", ""), ("deop {j}", "quitarle admin", ""), ("whitelist add {j}", "invitarlo", ""), ("whitelist list", "ver los invitados", ""), ("banlist", "ver los expulsados", ""),
            ("difficulty hard", "poner difícil", ""), ("difficulty peaceful", "sin monstruos", ""), ("seed", "la semilla del mundo", ""), ("save-all", "guardar el mundo ya", ""), ("setworldspawn", "dónde aparece la gente", ""), ("summon minecraft:lightning_bolt", "un rayo", "1.13"), ("effect give {j} minecraft:<efecto> <segundos>", "darle un efecto", "1.13"), ("locate structure minecraft:<cuál>", "buscar una aldea, un templo…", "1.19"), ("help", "todas las órdenes", ""), ("stop", "guardar y apagar", ""),
        };
        /// de qué va una línea: chat, gente, aviso, error, mia o nada
        static string TipoLinea(string t) => t.StartsWith("> ") ? "mia" : Regex.IsMatch(t, @"\]: (?:\[Not Secure\] )?<\w{1,16}> |\]: (?:\[Not Secure\] )?\[(?:Server|Rcon)\] ") ? "chat" : Regex.IsMatch(t, @"\]: \w{1,16}(?: \(formerly known as \w+\))? (?:joined|left) the game$|has (?:made the advancement|completed the challenge)") ? "gente" : Regex.IsMatch(t, @"/(?:ERROR|FATAL)\]| (?:ERROR|FATAL)\]|^\s+at |^Caused by|Exception(?::|$)|^\*{4}") ? "error" : Regex.IsMatch(t, @"/WARN\]| WARN\]") ? "aviso" : "";
        static Color ColorLinea(string q) => q == "mia" ? Color.FromArgb(110, 200, 255) : q == "chat" ? Color.White : q == "gente" ? Verde : q == "error" ? Rojo : q == "aviso" ? Ambar : Color.FromArgb(172, 178, 186);
        static bool Pasa_(string q) => filtro == "todo" || (filtro == "chat" ? q == "chat" || q == "gente" : q == "error" || q == "aviso");

        static void VConsola(McServidor s)
        {
            int alto = PH - 92, y = 2, x = 0; foreach (var (id, n) in new[] { ("todo", "TODO"), ("chat", "CHAT Y GENTE"), ("mal", "FALLOS") }) { var i = id; B(n, x, y, 118, 28, () => { filtro = i; Construir(); }, 8.5, filtro == id); x += 124; }
            B("COPIAR", CW - 200, y, 96, 28, () => { string t; lock (s.Lineas) t = string.Join("\r\n", s.Lineas.Where(l => Pasa_(TipoLinea(l)))); if (t != "") Copiar(t); }, 8.5); B("LIMPIAR", CW - 98, y, 98, 28, () => { lock (s.Lineas) s.Lineas.Clear(); Consola_(true); }, 8.5); y += 36;
            int h = alto - y - 104; var m = new System.Windows.Forms.Panel { Location = new Point(0, y), Size = new Size(CW, h), BackColor = Tema.TC(90) }; var d = new System.Windows.Forms.Panel { Location = new Point(1, 1), Size = new Size(CW - 2, h - 2), BackColor = Color.FromArgb(10, 11, 14) };
            consola = new RichTextBox { ReadOnly = true, BorderStyle = BorderStyle.None, ScrollBars = RichTextBoxScrollBars.Vertical, BackColor = d.BackColor, ForeColor = Color.FromArgb(172, 178, 186), Font = G.Fnt("Consolas", 9), Location = new Point(8, 6), Size = new Size(CW - 12, h - 14), DetectUrls = false, WordWrap = true, HideSelection = true, TabStop = false }; consola.HandleCreated += (o, e) => { try { SetWindowTheme(((Control)o).Handle, "DarkMode_Explorer", null); } catch { } };
            d.Controls.Add(consola); m.Controls.Add(d); Mete(m); puestas = 0; y += h + 6;
            pistas = Pinta(0, y, CW, 58, PintaPistas); pistas.Cursor = Cursors.Hand; pistas.MouseClick += (o, e) => { int i = (int)(e.Y / App.K) / 19; if (i < sug.Count) Completa(sug[i].o); }; y += 62;
            x = 0; foreach (var (v, n) in new[] { (false, "ORDEN"), (true, "CHAT") }) { var q = v; B(n, x, y, 70, 30, () => { hablar = q; Construir(); orden?.Focus(); }, 8.5, hablar == v); x += 74; }
            orden = Caja("", hablar ? "Lo que escribas sale en el chat del juego" : "Una orden. Escribe y te sugiero (por ejemplo: dia)", x + 4, y, CW - x - 4 - 100, 250, null, Envia); orden.Name = "~orden"; orden.TextChanged += (o, e) => { Sugiere(); pistas.Invalidate(); }; orden.PreviewKeyDown += (o, e) => { if (e.KeyCode == Keys.Tab) e.IsInputKey = true; };
            orden.KeyDown += (o, e) => { if (e.KeyCode == Keys.Tab) { e.SuppressKeyPress = true; if (sug.Count > 0) Completa(sug[0].o); } else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) { e.SuppressKeyPress = true; if (antes.Count == 0) return; cual = Math.Max(0, Math.Min(antes.Count, cual + (e.KeyCode == Keys.Up ? -1 : 1))); orden.Text = cual < antes.Count ? antes[cual] : ""; orden.SelectionStart = orden.TextLength; } };
            B("ENVIAR", CW - 94, y, 94, 30, Envia, 9, true); cual = antes.Count; Sugiere();
        }
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
        static void Envia()
        {
            var t = orden.Text.Trim().TrimStart('/'); if (t == "" || Este == null) return; var falta = hablar ? Match.Empty : Regex.Match(t, "<[^<>]+>"); if (falta.Success) { orden.Focus(); orden.Select(orden.Text.IndexOf(falta.Value, StringComparison.Ordinal), falta.Length); Di("Cambia " + falta.Value + " por lo que quieras.", true); return; }
            var o = hablar ? "say " + t : t; if (!Este.Manda(o)) { Di("El servidor está apagado.", true); return; } lock (Este.Lineas) Este.Lineas.Add("> " + o); antes.Remove(t); antes.Add(t); if (antes.Count > 50) antes.RemoveAt(0); cual = antes.Count; orden.Text = ""; Di(""); Consola_();
        }
        /// escribe la sugerencia y deja marcado lo primero que hay que cambiar
        static void Completa(string o) { orden.Text = o; orden.Focus(); var m = Regex.Match(o, "<[^<>]+>"); if (m.Success) orden.Select(m.Index, m.Length); else orden.SelectionStart = orden.TextLength; }
        static string Llano(string t) { var b = new System.Text.StringBuilder(); foreach (var c in (t ?? "").ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(c); return b.ToString(); }
        public static List<(string o, string q)> Sugerencias(string t, string mc, IList<string> dentro)
        {
            t = t.TrimStart('/'); var l = Llano(t); var gente = dentro.Count > 0 ? dentro.ToArray() : new[] { "<jugador>" }; var todas = Ordenes.Where(x => x.desde == "" || McWeb.Comparar(mc, x.desde) >= 0).SelectMany(x => x.o.Contains("{j}") ? gente.Select(g => (o: x.o.Replace("{j}", g), x.q)) : new[] { (o: x.o, x.q) }).ToList();
            if (l.Trim() == "") return todas.Take(3).ToList();   // primero las que empiezan igual; luego, las que lo dicen en español
            return todas.Where(x => Llano(x.o).StartsWith(l) && x.o != t).Concat(l.Trim().Length < 2 ? new (string o, string q)[0] : todas.Where(x => !Llano(x.o).StartsWith(l) && l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).All(p => Llano(x.q + " " + x.o).Contains(p)))).Take(3).ToList();
        }
        static void Sugiere() => sug = hablar || orden == null ? new List<(string, string)>() : Sugerencias(orden.Text, Este.F.Mc, Este.Dentro);
        static void PintaPistas(Graphics g)
        {
            if (hablar) { Escribe(g, "Lo que escribas lo leen todos los que estén dentro, como si hablara el servidor.", 9, Gris, 2, 4, CW - 8); return; } if (sug.Count == 0) { Escribe(g, "↑ ↓  repiten lo que has mandado antes.", 9, Gris, 2, 4, CW - 8); return; }
            using (var f = G.FntP("Consolas", 9.5)) using (var b = new SolidBrush(Tema.TC(255))) for (int i = 0; i < sug.Count; i++) { if (i == 0) using (var q = new SolidBrush(Tema.TC(45))) g.FillRectangle(q, 0, 0, CW, 19); g.DrawString(sug[i].o, f, b, 4, i * 19 + 1); Escribe(g, sug[i].q, 9, Blanco, 370, i * 19 + 2, 290); if (i == 0) Escribe(g, "TAB lo escribe", 8, Gris, CW - 100, 3, 92, FontStyle.Regular, StringAlignment.Far); }
        }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        static void Consola_(bool entera = false)
        {
            if (consola == null || consola.IsDisposed || Este == null) return; string[] l; int n; lock (Este.Lineas) { n = Este.Lineas.Count; if (puestas > n || soloAviso && puestas != n) entera = true; if (!entera && puestas == n) return; l = (entera ? Este.Lineas.Skip(Math.Max(0, n - 600)) : Este.Lineas.Skip(puestas)).ToArray(); }
            bool abajo = entera || consola.TextLength == 0 || consola.GetPositionFromCharIndex(consola.TextLength).Y <= consola.ClientSize.Height + 4; int sel = consola.SelectionStart, lar = consola.SelectionLength; SendMessage(consola.Handle, 0xB, IntPtr.Zero, IntPtr.Zero);   // sin pintar mientras se escribe
            try
            {
                if (entera) consola.Clear(); foreach (var t in l) { var q = TipoLinea(t); if (!Pasa_(q)) continue; var m = Regex.Match(t, @"^\[[^\]]*\](?: \[[^\]]*\])*:? ?"); if (m.Success && m.Length < t.Length) { Suma(Regex.Match(t, @"\d\d:\d\d(?=:\d\d)").Value.PadRight(6), Color.FromArgb(96, 102, 112)); Suma(t.Substring(m.Length) + "\n", ColorLinea(q)); } else Suma(t + "\n", ColorLinea(q)); }
                soloAviso = n == 0 || consola.TextLength == 0; if (soloAviso) Suma(n > 0 ? "Aquí no hay nada de momento.\n" : "Aquí sale todo lo que dice el servidor cuando está encendido.\n", Color.FromArgb(130, 136, 146)); puestas = n;
                if (abajo) { consola.SelectionStart = consola.TextLength; } else consola.Select(sel, lar);
            }
            finally { SendMessage(consola.Handle, 0xB, (IntPtr)1, IntPtr.Zero); if (abajo) SendMessage(consola.Handle, 0x115, (IntPtr)7, IntPtr.Zero); consola.Invalidate(); }
        }
        static void Suma(string t, Color c) { consola.SelectionStart = consola.TextLength; consola.SelectionLength = 0; consola.SelectionColor = c; consola.SelectedText = t; }
    }
}
