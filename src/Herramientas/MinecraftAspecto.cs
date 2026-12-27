// =====================================================================
//  ASPECTO del servidor de Minecraft (27/12/2026, lo pidió el usuario: «poder personalizar el banner que se ve al darle a tab»).
//   1. Lo que se ve al pulsar el TABULADOR: texto de arriba y de abajo, con TAB (McServidor.PonerTab). El servidor normal no puede: se ofrece pasarlo a Paper.
//   2. Cómo sale en la lista de servidores: icono y mensaje de dos líneas.  3. La bienvenida.
//  Las muestras se pintan aquí a mano y cambian al escribir. Se guarda solo, un segundo después de la última letra.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Minecraft
    {
        // {s} = el nombre del servidor
        public static readonly (string n, string arriba, string abajo)[] Modelos =
        {
            ("SENCILLO", "\n&a&l{s}\n&7Jugando ahora: &f%online%\n", "\n&7Tu conexión: &f%ping% ms\n"),
            ("NEÓN", "\n<#FF2D95>&l{s}</#2DE2FF>\n<#2DE2FF>━━━━━━━━━━━━━━━━</#FF2D95>\n&d%online% &7dentro\n", "\n<#FF2D95>━━━━━━━━━━━━━━━━</#2DE2FF>\n&b%ping% ms &8| &d%time%\n"),
            ("FUEGO", "\n<#FFD000>&l✦ {s} ✦</#FF3C00>\n&e¡Hola, %player%!\n", "\n&6Somos &f%online%  &8•  &6Son las &f%time%\n"),
            ("HIELO", "\n<#FFFFFF>&l❄ {s} ❄</#4FB8FF>\n&bBienvenido, &f%player%\n", "\n&3Jugando: &f%online%  &8•  &3Ping: &f%ping%\n"),
            ("NAVIDAD", "\n&c&l★ &f&l{s} &a&l★\n&2¡Felices fiestas, %player%!\n", "\n&c%online% &fde fiesta  &a%time%\n"),
            ("TERMINAL", "\n<#FF2222>&l> {s}_</#880000>\n&7jugadores: &c%online%\n", "\n&8[&7%time%&8] &7%player%@%world%\n"),
        };
        static TextBox ultima; static Lienzo mTab, mLista; static System.Windows.Forms.Timer guardar; static Action alGuardar;
        /// lo guarda cuando se deja de escribir
        static void Pronto(Action a) { alGuardar = a; if (guardar == null) { guardar = new System.Windows.Forms.Timer { Interval = 900 }; guardar.Tick += (s, e) => YaGuarda(); } guardar.Stop(); guardar.Start(); }
        static void YaGuarda() { guardar?.Stop(); var a = alGuardar; alGuardar = null; if (a != null) try { a(); } catch (Exception ex) { App.Log("minecraft aspecto", ex); Di("No he podido guardarlo: " + Red.Explicar(ex), true); } }
        static TextBox CajaM(string texto, int x, int y, int w, int h, int max, Action<string> cambia)
        {
            var m = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(x, y), Size = new Size(w, h) }; var d = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(w - 2, h - 2) };
            var t = new TextBox { Multiline = true, AcceptsReturn = true, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 9.5), Location = new Point(8, 5), Size = new Size(w - 12, h - 10), MaxLength = max, WordWrap = false, Text = texto.Replace("\r", "").Replace("\n", "\r\n") };
            t.TextChanged += (s, e) => cambia(t.Text.Replace("\r", "")); t.Enter += (s, e) => ultima = t; d.Controls.Add(t); m.Controls.Add(d); Mete(m); return t;
        }
        static void Pon(string c) { if (ultima == null || ultima.IsDisposed) { Di("Pincha antes en el texto donde lo quieres.", true); return; } ultima.SelectedText = c; ultima.Focus(); }
        /// los 16 colores de Minecraft, la negrita y un degradado
        static void Paleta(int x, int y, bool degradado)
        {
            Pinta(x, y, 16 * 20, 24, g => { for (int i = 0; i < 16; i++) { using (var b = new SolidBrush(McTexto.Colores[i].color)) g.FillRectangle(b, i * 20, 2, 18, 18); using (var p = new Pen(Color.FromArgb(120, 255, 255, 255))) g.DrawRectangle(p, i * 20, 2, 17, 17); } }).MouseClick += (s, e) => { int i = (int)(e.X / App.K) / 20; if (i >= 0 && i < 16) Pon("&" + McTexto.Colores[i].c); };
            B("NEGRITA", x + 326, y, 70, 22, () => Pon("&l"), 7.5); if (degradado) B("DEGRADADO", x + 400, y, 84, 22, () => { var t = ultima != null && !ultima.IsDisposed && ultima.SelectedText.Trim() != "" && !ultima.SelectedText.Contains("\n") ? ultima.SelectedText : "texto"; Pon("<#FF2D95>" + t + "</#2DE2FF>"); }, 7.5);
        }
        static string Rellena(string t, McServidor s, string yo) => t.Replace("%online%", Math.Max(1, s.Dentro.Count).ToString()).Replace("%player%", yo).Replace("%ping%", "24").Replace("%time%", DateTime.Now.ToString("HH:mm")).Replace("%date%", DateTime.Now.ToString("dd.MM.yyyy")).Replace("%world%", "world");
        /// una línea con sus colores y la sombra del juego. Devuelve lo que ocupa
        static float Linea(Graphics g, string t, float x, float y, double tam, bool centro)
        {
            var l = McTexto.Partir(t); using (var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap })
            {
                var fs = l.Select(q => G.FntP("Consolas", tam, q.E)).ToList(); try
                {
                    var an = l.Select((q, i) => g.MeasureString(q.T, fs[i], 9999, sf).Width).ToList(); float w = an.Sum(); if (centro) x -= w / 2; for (int i = 0; i < l.Count; i++) { var c = l[i].C; using (var b = new SolidBrush(Color.FromArgb(c.R / 4, c.G / 4, c.B / 4))) g.DrawString(l[i].T, fs[i], b, x + 1.3f, y + 1.3f, sf); using (var b = new SolidBrush(c)) g.DrawString(l[i].T, fs[i], b, x, y, sf); x += an[i]; } return w;
                }
                finally { foreach (var f in fs) f.Dispose(); }
            }
        }
        static void Cielo(Graphics g, int w, int h) { using (var b = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(108, 160, 230), Color.FromArgb(74, 120, 70), 90f) { InterpolationColors = new ColorBlend { Colors = new[] { Color.FromArgb(104, 156, 228), Color.FromArgb(160, 200, 240), Color.FromArgb(92, 146, 74), Color.FromArgb(66, 108, 54) }, Positions = new[] { 0f, .62f, .63f, 1f } } }) g.FillRectangle(b, 0, 0, w, h); }
        static void Rayas(Graphics g, float x, float y) { for (int i = 0; i < 5; i++) using (var b = new SolidBrush(Color.FromArgb(85, 255, 85))) g.FillRectangle(b, x + i * 3, y + 8 - i * 2, 2, 2 + i * 2); }
        static void MuestraTab(Graphics g, McServidor s, int w, int h)
        {
            Cielo(g, w, h); var f = s.F; var gente = s.Dentro.Concat(f.Admins).Concat(f.Invitados).Distinct(StringComparer.OrdinalIgnoreCase).Take(4).ToList(); if (gente.Count == 0) gente = new List<string> { "Tu_nombre", "Un_amigo", "Otra_amiga" }; var ar = f.TabArriba.Split('\n').Take(12).ToList(); var ab = f.TabAbajo.Split('\n').Take(12).ToList();
            const int al = 15; int tot = (ar.Count + ab.Count) * al + gente.Count * 19 + 8; float an = Math.Min(w - 20, Math.Max(250, ar.Concat(ab).Select(t => McTexto.Liso(Rellena(t, s, gente[0])).Length * 7.1f + 24).DefaultIfEmpty(0).Max())), x = (w - an) / 2, y = Math.Max(6, (h - tot) / 2 - 6); var q = g.Save(); if (tot > h - 12) { float k = (h - 12f) / tot; g.TranslateTransform(w / 2f, 6); g.ScaleTransform(k, k); g.TranslateTransform(-w / 2f, 0); y = 0; }
            using (var b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(b, x, y, an, tot); foreach (var t in ar) { Linea(g, Rellena(t, s, gente[0]), w / 2f, y + 1, 9, true); y += al; } y += 4;
            foreach (var n in gente) { float a = Math.Min(an - 12, 250), ix = (w - a) / 2; using (var b = new SolidBrush(Color.FromArgb(46, 255, 255, 255))) g.FillRectangle(b, ix, y, a, 17); Cara(g, n, s.Jugador(n).Uuid, ix + 1, y + 1, 15); Linea(g, (f.TabAdmins && s.EsAdmin(n) ? "&6★ &e" : "") + n, ix + 20, y + 1, 9, false); if (f.TabPing) { var l = "&e24"; Linea(g, l, ix + a - 34, y + 1, 9, false); } Rayas(g, ix + a - 17, y + 3); y += 19; } y += 4;
            foreach (var t in ab) { Linea(g, Rellena(t, s, gente[0]), w / 2f, y + 1, 9, true); y += al; } g.Restore(q);
        }
        static void MuestraLista(Graphics g, McServidor s, int w, int h)
        {
            using (var b = new SolidBrush(Color.FromArgb(24, 22, 20))) g.FillRectangle(b, 0, 0, w, h); using (var p = new Pen(Color.FromArgb(130, 130, 130))) g.DrawRectangle(p, 4, 4, w - 9, h - 9); PintaIcono(g, s, 10, 10, 56); var f = s.F; Linea(g, "Servidor de Minecraft", 76, 9, 10, false); var c = s.Dentro.Count + "&8/&7" + f.Gente; float l = McTexto.Liso(c).Length * 7.3f; Linea(g, "&7" + c, w - 34 - l, 9, 9.5, false); Rayas(g, w - 28, 12);
            var m = (f.Mensaje == "" ? f.Nombre : f.Mensaje).Split('\n'); for (int i = 0; i < Math.Min(2, m.Length); i++) { var t = McTexto.Partir(m[i]).Count > 0 ? m[i] : ""; Linea(g, Regex.IsMatch(t, "^[&§][0-9a-fA-F]") ? t : "&7" + t, 76, 28 + i * 17, 9.5, false); }
        }

        static void VAspecto(McServidor s)
        {
            var f = s.F; int y = 2; ultima = null; int w = CW, mw = 340;
            if (!s.AdmiteTab)
            {
                Carta(0, y, w, 150, "LO QUE SE VE AL PULSAR EL TABULADOR"); T("El servidor normal de Minecraft no deja cambiarlo: hace falta uno con plugins.\nPuedo pasar este a Paper: es el mismo mundo, va más fluido y tus amigos siguen entrando igual, sin instalar nada.\nAntes guardo una copia del mundo, por si acaso.", 12, 34, w - 24, 62, 10, Blanco);
                B(seguro == "paper" ? "¿SEGURO? OTRA VEZ" : "PASARLO A PAPER", 12, 104, 190, 34, () => { if (!Parado(s) || !Seguro("paper")) return; Hacer(async () => { try { await s.PasarAPaper(); Di("Hecho: ya es Paper. Ahora puedes cambiar el tabulador."); } finally { Construir(); } }); }, 9, true); Fuera_(); y += 158;
            }
            else if (!s.TieneTab)
            {
                Carta(0, y, w, 128, "LO QUE SE VE AL PULSAR EL TABULADOR"); T("Pon arriba y abajo de la lista de jugadores el texto que quieras, con colores.\nPara eso le pongo al servidor " + (f.Paper ? "un plugin" : "un mod") + " que se llama TAB. Tus amigos no instalan nada.", 12, 34, w - 24, 40, 10, Blanco);
                B("PONERLO", 12, 82, 150, 34, () => { if (!Parado(s)) return; Hacer(async () => { try { if (f.TabArriba + f.TabAbajo == "") Modelo(s, 0); await s.PonerTab(); Di("Puesto. Elige un modelo o escribe el tuyo."); } finally { Construir(); } }); }, 9.5, true); Fuera_(); y += 136;
            }
            else
            {
                int al = 398; Carta(0, y, w, al, "LO QUE SE VE AL PULSAR EL TABULADOR"); int mx = 12; for (int i = 0; i < Modelos.Length; i++) { int q = i; bool es = f.TabArriba == Modelos[i].arriba.Replace("{s}", f.Nombre) && f.TabAbajo == Modelos[i].abajo.Replace("{s}", f.Nombre); B(Modelos[i].n, mx, 34, 118, 28, () => { Modelo(s, q); s.EscribirTab(); s.Guardar(); Construir(); Di(Guardado(s)); }, 8.5, es); mx += 124; }
                Action g_ = () => { s.Guardar(); s.EscribirTab(); Di(Guardado(s)); }; int iz = w - mw - 36; T("ARRIBA", 12, 72, 100, 16, 8, Gris, true); ultima = CajaM(f.TabArriba, 12, 90, iz, 92, 600, t => { f.TabArriba = t; mTab.Invalidate(); Pronto(g_); }); T("ABAJO", 12, 188, 100, 16, 8, Gris, true); CajaM(f.TabAbajo, 12, 206, iz, 80, 600, t => { f.TabAbajo = t; mTab.Invalidate(); Pronto(g_); });
                mTab = Pinta(iz + 24, 72, mw, 214, g => MuestraTab(g, s, mw, 214)); T("COLORES (pincha en el texto y luego en el color)", 12, 294, 400, 16, 8, Gris, true); Paleta(12, 312, true);
                T("DATOS", iz + 24, 294, 100, 16, 8, Gris, true); int dx = iz + 24; foreach (var (n, c) in new[] { ("CUÁNTOS", "%online%"), ("NOMBRE", "%player%"), ("PING", "%ping%"), ("HORA", "%time%") }) { var c_ = c; if (dx < 508) dx = 508; B(n, dx, 312, 58, 22, () => Pon(c_), 7); dx += 61; }
                Si("Número del ping al lado del nombre", f.TabPing, 12, 344, 300, v => { f.TabPing = v; mTab.Invalidate(); g_(); }); Si("Estrella delante de los admins", f.TabAdmins, 330, 344, 280, v => { f.TabAdmins = v; mTab.Invalidate(); g_(); }); if (s.TabEspera) T("Se verá cuando reinicies el servidor.", 12, 378, w - 24, 16, 8.5, Ambar); Fuera_(); y += al + 8;
            }
            // en la lista de servidores
            Carta(0, y, w, 232, "CÓMO SALE EN SU LISTA DE SERVIDORES"); mLista = Pinta(12, 32, w - 24, 76, g => MuestraLista(g, s, w - 24, 76)); T("MENSAJE (dos líneas)", 12, 116, 200, 16, 8, Gris, true); Action gm = () => { s.Guardar(); Di(s.Vivo ? "Guardado. Se verá cuando reinicies el servidor." : "Guardado."); }; var cm = CajaM(f.Mensaje, 12, 134, 420, 50, 200, t => { f.Mensaje = string.Join("\n", t.Split('\n').Take(2)); mLista.Invalidate(); Pronto(gm); }); if (ultima == null) ultima = cm; Paleta(12, 194, false);
            T("ICONO", 446, 116, 100, 16, 8, Gris, true); int ix = 446; foreach (var b in Bloques) { var b_ = b; Pinta(ix, 134, 36, 36, g => Bloque(g, 1, 1, 34, b_), () => { using (var i = new Bitmap(64, 64)) { using (var g = Graphics.FromImage(i)) Bloque(g, 0, 0, 64, b_); s.PonerIcono(i); } Puesto(s); }); ix += 42; }
            B("ELEGIR FOTO", 446, 178, 130, 30, () => { using (var d = new OpenFileDialog { Filter = "Fotos|*.png;*.jpg;*.jpeg;*.bmp;*.gif" }) if (d.ShowDialog(Ventana) == DialogResult.OK) { s.PonerIcono(d.FileName); Puesto(s); } }, 8.5); T("O arrástrala aquí.", 584, 185, 150, 18, 8.5, Gris); Fuera_(); y += 240;
            // bienvenida
            Carta(0, y, w, 78, "BIENVENIDA (se lo dice a cada uno al entrar)"); Caja(f.Bienvenida, "Vacío = no dice nada. Por ejemplo: &a¡Hola, {nombre}! Las normas están en el spawn.", 12, 34, w - 24, 200, t => { f.Bienvenida = t; Pronto(() => { s.Guardar(); Di("Guardado."); }); }); Fuera_();
        }
        static void Puesto(McServidor s) { mLista?.Invalidate(); foreach (Control c in lado.Controls) c.Invalidate(); Di("Icono puesto." + (s.Vivo ? " Se verá cuando reinicies el servidor." : "")); }
        static string Guardado(McServidor s) => s.TabEspera ? "Guardado. Se verá cuando reinicies el servidor." : s.Estado == "encendido" ? "Cambiado: ya se ve en el juego." : "Guardado.";
        static void Modelo(McServidor s, int i) { s.F.TabArriba = Modelos[i].arriba.Replace("{s}", s.F.Nombre); s.F.TabAbajo = Modelos[i].abajo.Replace("{s}", s.F.Nombre); }

        // ---------- iconos hechos aquí (dibujos propios de 8×8) ----------
        static readonly string[] Bloques = { "hierba", "creeper", "diamante", "corazon", "espada", "lava" };
        static readonly Dictionary<string, (string d, string c)> dibujos = new Dictionary<string, (string, string)>   // cada letra, un color
        {
            ["hierba"] = ("abababba babaabab acbacabc dcddcdcd ddeddded edddeddd ddedddde dddeddde", "a5FA83C b74C04A c4C8A30 d86603C e6E4C2E"), ["creeper"] = ("abaababa babbabab accabcca bccaaccb abaccaba baccccab abccccba bacabcab", "a5DBB4F b4DA441 c10240E"),
            ["diamante"] = ("aaaaaaaa aabbbbaa abccccba bcdccccb bcccccdb abccccba aabccbaa aaabbaaa", "a22303C b1E8F9A c5CE6E8 dE8FFFF"), ["corazon"] = ("aaaaaaaa abbaabba bcdbbccb bdcccccb bccccccb abccccba aabccbaa aaabbaaa", "a2A1A22 b7A1020 cE63246 dFFC0C8"),
            ["espada"] = ("aaaaaabb aaaaabcb aaaabcba eaabcbaa aebcbaaa aaebaaaa adaeeaaa daaaaaaa", "a26323E b3C6E8C cC8F2FF d9A6A38 e3C6E8C"), ["lava"] = ("aabbbaab abccbbba bbcddcbb abbcdcba aabbccbb bbaabbba ccbaabcb dcbbaabb", "aB02A08 bE05A10 cFF9820 dFFE070"),
        };
        static void Bloque(Graphics g, float x, float y, float t, string cual)
        {
            var (d, c) = dibujos[cual]; var col = c.Split(' ').ToDictionary(k => k[0], k => ColorTranslator.FromHtml("#" + k.Substring(1))); var f = d.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var q = g.Save(); g.SmoothingMode = SmoothingMode.None; g.PixelOffsetMode = PixelOffsetMode.Half; float p = t / 8;
            for (int j = 0; j < Math.Min(8, f.Length); j++) for (int i = 0; i < Math.Min(8, f[j].Length); i++) using (var b = new SolidBrush(col[f[j][i]])) g.FillRectangle(b, x + i * p, y + j * p, p + .6f, p + .6f); g.Restore(q);
        }
    }
}
