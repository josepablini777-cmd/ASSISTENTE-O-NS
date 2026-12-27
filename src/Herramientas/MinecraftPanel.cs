// =====================================================================
//  El panel de UN servidor de Minecraft (rediseño del 27/12/2026, lo pidió el usuario).
//  A la izquierda, siempre a la vista: icono, estado, ENCENDER / APAGAR / REINICIAR y las páginas. A la derecha, la página:
//   inicio | gente (JUGADORES) | consola (TERMINAL) | aspecto | mods | opciones | copias.
//  Todo va en tarjetas: Carta(...) abre una y lo que se ponga después cae dentro (coordenadas de la tarjeta), hasta Fuera_().
//  Lo que cambia cada segundo (memoria, vida…) son Lienzos: Pulso() los repinta sin rehacer la página.
//  La terminal y el aspecto están en MinecraftTerminal.cs y MinecraftAspecto.cs.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Minecraft
    {
        const int LW = 184, CW = PW - 12 - LW - 24 - 18;   // la barra de la izquierda y el ancho útil de la página
        static System.Windows.Forms.Panel lado, carta; static readonly List<Lienzo> vivos = new List<Lienzo>(); static System.Windows.Forms.Timer pulso; static int latido;
        static Color Papel => Tema.TC(26);

        // ================= piezas =================
        static System.Windows.Forms.Panel Carta(int x, int y, int w, int h, string titulo = "")
        {
            carta = null; var p = new System.Windows.Forms.Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Papel }; G.DobleBuffer(p); p.Paint += (s, e) => { using (var b = new Pen(Tema.TC(90))) e.Graphics.DrawRectangle(b, 0, 0, p.Width - 1, p.Height - 1); }; zona.Controls.Add(p); carta = p; if (titulo != "") T(titulo, 12, 9, w - 24, 18, 9, Color.White, true); return p;
        }
        static void Fuera_() => carta = null;
        static Lienzo Pinta(int x, int y, int w, int h, Action<Graphics> d, Action clic = null, bool vivo = false)
        {
            var c = new Lienzo { Location = new Point(x, y), Size = new Size(w, h), Dibuja = d, BackColor = carta != null ? carta.BackColor : Tema.F }; if (clic != null) { c.Cursor = Cursors.Hand; c.Click += (s, e) => { try { clic(); } catch (Exception ex) { App.Log("minecraft clic", ex); } }; } if (vivo) vivos.Add(c); Mete(c); return c;
        }
        static Interruptor Si(string t, bool v, int x, int y, int w, Action<bool> pon) { var i = new Interruptor { Text = t, Checked = v, Location = new Point(x, y), Size = new Size(w, 32), BackColor = carta != null ? carta.BackColor : Tema.F, Font = G.Fnt("Arial", 9.5) }; i.CheckedChanged += (s, e) => { try { pon(i.Checked); } catch (Exception ex) { App.Log("minecraft interruptor", ex); Di("No he podido: " + Red.Explicar(ex), true); } }; Mete(i); return i; }
        static void Escribe(Graphics g, string t, double tam, Color c, float x, float y, float w, FontStyle e = FontStyle.Regular, StringAlignment al = StringAlignment.Near) { using (var f = G.FntP("Arial", tam, e)) using (var b = new SolidBrush(c)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = al, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(t, f, b, new RectangleF(x, y, w, f.GetHeight(g) + 3), sf); }
        /// la cara de un jugador; mientras no llega, su inicial
        static void Cara(Graphics g, string n, string uuid, float x, float y, float t)
        {
            var b = McCaras.Ya(n, uuid); if (b != null) { var s = g.Save(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.SmoothingMode = SmoothingMode.None; g.DrawImage(b, x, y, t, t); g.Restore(s); return; }
            int h = 0; foreach (var q in n.ToLowerInvariant()) h = (h * 31 + q) & 0xffff; var c = new[] { Color.FromArgb(92, 158, 74), Color.FromArgb(74, 128, 190), Color.FromArgb(190, 96, 74), Color.FromArgb(150, 92, 190), Color.FromArgb(196, 152, 60), Color.FromArgb(70, 165, 160) }[h % 6]; using (var p = new SolidBrush(c)) g.FillRectangle(p, x, y, t, t);
            using (var f = new Font("Arial", t * .55f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(n.Length > 0 ? n.Substring(0, 1).ToUpper() : "?", f, Brushes.White, new RectangleF(x, y + t * .04f, t, t), sf);
        }
        static readonly Dictionary<string, (DateTime de, Bitmap b)> iconosServ = new Dictionary<string, (DateTime, Bitmap)>();
        static Bitmap IconoDe(McServidor s)
        {
            try { if (!File.Exists(s.Icono)) return null; var d = File.GetLastWriteTimeUtc(s.Icono); if (iconosServ.TryGetValue(s.Icono, out var v) && v.de == d) return v.b; using (var m = new MemoryStream(File.ReadAllBytes(s.Icono))) using (var i = Image.FromStream(m)) { v.b?.Dispose(); var b = new Bitmap(i); iconosServ[s.Icono] = (d, b); return b; } } catch { return null; }
        }
        /// el icono del servidor o, si no tiene, un bloque de hierba
        static void PintaIcono(Graphics g, McServidor s, float x, float y, float t)
        {
            var b = IconoDe(s); if (b == null) { Bloque(g, x, y, t, "hierba"); return; } var q = g.Save(); g.InterpolationMode = t < 60 ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(b, x, y, t, t); g.Restore(q);
        }
        static (Color c, string t) Luz(McServidor s) => s.Estado == "encendido" ? (Verde, "ENCENDIDO") : s.Estado == "encendiendo" ? (Ambar, "ENCENDIENDO…") : s.Estado == "parando" ? (Ambar, "GUARDANDO…") : s.Error != "" ? (Rojo, "SE HA PARADO") : (Gris, "APAGADO");

        // ================= el esqueleto =================
        static void Enciende() { var s = Este; if (s.F.Comparte == "playit" && Playit.Hay) Playit.Abrir(true); if (s.F.Ram > McServidor.RamLibre + 500) Di("Ojo: el PC tiene poca memoria libre ahora. Si va mal, cierra otros programas."); else Di(""); Hacer(s.Encender); }
        static List<(string id, string n)> Paginas(McFicha f) { var l = new List<(string, string)> { ("inicio", "INICIO"), ("gente", "JUGADORES"), ("consola", "TERMINAL"), ("aspecto", "ASPECTO") }; if (f.Paper || f.ConMods) l.Add(("mods", f.Paper ? "PLUGINS" : "MODS")); l.Add(("diver", "DIVERSIÓN")); l.Add(("records", "RÉCORDS")); l.Add(("opciones", "OPCIONES")); l.Add(("copias", "COPIAS")); return l; }
        static void Lado()
        {
            lado.SuspendLayout(); VentanaHerr.Vaciar(lado); lado.Visible = vista == "servidor" && Este != null; if (lado.Visible)
            {
                var s = Este; carta = lado; Pinta(0, 0, LW, 112, g =>
                {
                    PintaIcono(g, s, 2, 4, 52); using (var f = G.FntP("Arial", 11.5, FontStyle.Bold)) using (var b = new SolidBrush(Color.White)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord }) g.DrawString(s.F.Nombre, f, b, new RectangleF(60, 3, LW - 62, 38), sf); Escribe(g, NombreTipo(s.F.Tipo) + " " + s.F.Mc, 8.5, Gris, 62, 42, LW - 62);
                    var (c, t) = Luz(s); using (var b = new SolidBrush(Color.FromArgb(38, c))) g.FillRectangle(b, 2, 66, LW - 4, 38); using (var b = new SolidBrush(c)) { g.FillRectangle(b, 2, 66, 3, 38); g.FillEllipse(b, 14, 80, 10, 10); } Escribe(g, t, 9.5, c, 32, 70, LW - 38, FontStyle.Bold);
                    Escribe(g, s.Estado == "encendido" ? s.Dentro.Count + " de " + s.F.Gente + " · " + s.Lleva : s.Estado == "encendiendo" ? "la primera vez tarda más" : s.Estado == "parando" ? "guardando el mundo" : "nadie puede entrar", 8, Blanco, 32, 86, LW - 38);
                }, null, true);
                int y = 112; if (s.Estado == "apagado") { B("ENCENDER", 2, y, LW - 4, 44, Enciende, 13, true, s.Haciendo != ""); y += 50; }
                else if (s.Estado == "parando") { B(seguro == "forzar" ? "¿SEGURO? OTRA VEZ" : "APAGAR YA", 2, y, LW - 4, 44, () => { if (Seguro("forzar")) s.Forzar(); }, seguro == "forzar" ? 9 : 11); y += 50; }
                else if (s.Estado == "encendiendo") { B("CANCELAR", 2, y, LW - 4, 44, s.Apagar, 11); y += 50; }
                else { int m = (LW - 10) / 2; B("APAGAR", 2, y, m, 44, s.Apagar, 9.5); B("REINICIAR", 8 + m, y, m, 44, () => { s.Reiniciar(); Di("Reiniciando: se apaga, guarda y vuelve solo."); }, 9.5); y += 50; }
                y += 8; foreach (var (id, n) in Paginas(s.F)) { var i = id; B(n, 2, y, LW - 4, 36, () => Ir("servidor", s, i), 9.5, pest == id); y += 41; }
                B("◀ MIS SERVIDORES", 2, PH - 92 - 34, LW - 4, 32, () => Ir("lista"), 8.5); carta = null; VentanaHerr.EscalarNuevos(lado);
            }
            lado.ResumeLayout();
        }
        static void VServidor() { var s = Este; if (pest == "mods") VMods(s, 4); else if (pest == "opciones") VOpciones(s); else if (pest == "gente") VGente(s); else if (pest == "copias") VCopias(s, 4); else if (pest == "consola") VConsola(s); else if (pest == "diver") VDiversion(s); else if (pest == "records") VRecords(s); else if (pest == "aspecto") VAspecto(s); else VInicio(s); }
        static void Pulso()
        {
            if (pulso != null) return; pulso = new System.Windows.Forms.Timer { Interval = 1000 }; pulso.Tick += (o, e) =>
            {
                if (Ventana == null || Ventana.IsDisposed) { pulso.Dispose(); pulso = null; return; } if (!SeVe) return; latido++;
                if (vista == "servidor" && Este != null) { foreach (var c in vivos) if (!c.IsDisposed) c.Invalidate(); if (pest == "gente" && latido % 3 == 1 && elegido != "") Este.Preguntar(elegido); }
            }; pulso.Start();
        }

        // ================= inicio =================
        static void VInicio(McServidor s)
        {
            var f = s.F; int y = 2; if (s.Error != "") { var p = Carta(0, y, CW, 52); T(s.Error, 12, 8, CW - 150, 38, 9.5, Rojo); B("VER LA TERMINAL", CW - 132, 11, 120, 30, () => Ir("servidor", s, "consola"), 8); y += 60; }
            // cuatro cifras
            int w = (CW - 24) / 4; int n = 0; foreach (var (t, v, q) in new (string, Func<string>, Func<string>)[] { ("JUGADORES", () => s.Estado == "encendido" ? s.Dentro.Count.ToString() : "—", () => "caben " + f.Gente), ("MEMORIA", () => s.Memoria == "" ? "—" : s.Memoria, () => "le dejas " + f.Ram / 1024 + " GB para el juego"), ("PROCESADOR", () => s.Procesador == "" ? "—" : s.Procesador, () => "de todo tu PC"), ("ENCENDIDO", () => s.Lleva == "" ? "—" : s.Lleva, () => s.Estado == "encendido" ? "sin parar" : f.Usado != "" ? "última vez: " + (DateTime.TryParse(f.Usado, out var d) ? d.ToString("d/M HH:mm") : f.Usado) : "") })
            { Carta(n++ * (w + 8), y, w, 76); Pinta(2, 2, w - 4, 72, g => { Escribe(g, t, 8, Gris, 10, 8, w - 24, FontStyle.Bold); Escribe(g, v(), 16, Color.White, 10, 24, w - 24, FontStyle.Bold); Escribe(g, q(), 8, Gris, 10, 53, w - 20); }, null, true); }
            y += 84;
            // cómo entran
            var ca = Carta(0, y, CW, 100, "¿CÓMO ENTRAN TUS AMIGOS?"); int z = 32, x = 12; foreach (var (id, nom) in new[] { ("yo", "SOLO YO"), ("casa", "EN MI CASA"), ("radmin", "RADMIN VPN"), ("playit", "POR INTERNET") }) { var v = id; B(nom, x, z, 140, 28, () => { if (f.Comparte == v) return; bool antes = s.Fuera; f.Comparte = v; s.Guardar(); Construir(); Di(s.Vivo && antes != s.Fuera ? "Reinícialo para que valga el cambio." : ""); }, 8.5, f.Comparte == v); x += 146; } z += 38; var am = s.DeAmigos;
            if (f.Comparte == "yo") { T("De momento solo puedes entrar tú. Elige arriba cómo quieres que entren los demás.", 12, z, CW - 24, 20, 9.5, Blanco); z += 26; }
            else if (f.Comparte == "casa") { T("Para los que están en tu misma casa, con el mismo wifi. Si Windows pregunta al encender, pulsa PERMITIR.", 12, z, CW - 24, 20, 9.5, Blanco); z += 26; }
            else if (f.Comparte == "radmin") { T(am == "" ? "No veo Radmin VPN encendido en este PC. Ábrelo (o bájalo de su web, es gratis) y vuelve aquí." : "Todos necesitáis Radmin VPN (gratis) y estar en la misma red. Si Windows pregunta al encender, pulsa PERMITIR.", 12, z, CW - 150, 36, 9.5, am == "" ? Ambar : Blanco); if (am == "") B("SU WEB", CW - 122, z, 110, 28, () => Abrir("https://www.radmin-vpn.com/es/"), 8.5); z += 42; }
            else
            {
                T("Tus amigos no instalan nada. Se prepara una vez:\n1) Abre playit y sigue su enlace para crear la cuenta gratis.\n2) En su web, crea un túnel de «Minecraft Java».\n3) Pega aquí la dirección que te da.", 12, z, 500, 68, 9.5, Blanco); B(Playit.Hay ? "ABRIR PLAYIT" : "BAJAR PLAYIT (" + Playit.Mb + " MB)", CW - 182, z, 170, 32, () => Hacer(async () => { if (!Playit.Hay) { Di("Bajando playit…"); await Playit.Bajar(); } Playit.Abrir(false); Construir(); Di("playit está abierto en su propia ventana. No la cierres mientras jueguen."); }), 8.5); z += 74;
                Caja(f.Playit, "La dirección de playit (algo.joinmc.link)", 12, z, 400, 120, t => { t = Regex.Replace(t.Trim(), "^[a-z]+://", ""); if (t == "" || Regex.IsMatch(t, @"^[A-Za-z0-9.-]+\.[A-Za-z]{2,}(:\d{1,5})?$")) { f.Playit = t; s.Guardar(); } }); if (!f.SoloInvitados) B("DEJAR PASAR SOLO A INVITADOS", 420, z, 240, 30, () => { Ir("servidor", s, "gente"); Di("Consejo: quien tenga la dirección puede entrar. Aquí eliges quién."); }, 8.5); z += 38;
            }
            T("TÚ", 12, z + 7, 90, 18, 9, Gris, true); T(s.Tuya, 104, z + 3, 300, 24, 12.5, Verde, true); B("COPIAR", 410, z, 90, 30, () => Copiar(s.Tuya), 8.5); z += 36;
            if (f.Comparte != "yo") { T("TUS AMIGOS", 12, z + 7, 90, 18, 9, Gris, true); T(am == "" ? "—" : am, 104, z + 3, 300, 24, 12.5, am == "" ? Gris : Verde, true); if (am != "") { B("COPIAR", 410, z, 90, 30, () => Copiar(s.DeAmigos), 8.5); B("COPIAR MENSAJE PARA ELLOS", 508, z, 220, 30, () => Copiar(Mensaje(s)), 8.5); } z += 36; }
            if (f.ConMods) { T(f.PackEnlace != "" ? "Necesitan el mismo pack:" : "Necesitan los mismos mods:", 12, z + 7, 200, 20, 9.5, Blanco); int bx = 214; if (f.PackEnlace != "") { B("COPIAR ENLACE DEL PACK", bx, z, 200, 30, () => Copiar(f.PackEnlace), 8.5); bx += 208; } B("HACER ARCHIVO PARA AMIGOS", bx, z, 230, 30, () => Hacer(async () => { Di("Haciendo el archivo…"); var r = await Task.Run(() => s.PackAmigos(McServidor.Prueba ? s.Dir : Util.Carpeta())); Di("Hecho: " + Path.GetFileName(r) + ". Se abre con la app de Modrinth o con Prism Launcher."); if (!McServidor.Prueba) Process.Start("explorer.exe", "/select," + Util.Arg(r)); }), 8.5); z += 36; }
            ca.Height = z + 6; Fuera_(); y += z + 14;
            // ahora mismo y lo que ha pasado
            int iz = 300, al = 242; Carta(0, y, iz, al, "AHORA MISMO"); bool on = s.Estado == "encendido"; int k = 0; foreach (var (t, o) in new[] { ("DE DÍA", "time set day"), ("DE NOCHE", "time set night"), ("BUEN TIEMPO", "weather clear"), ("LLUVIA", "weather rain"), ("TORMENTA", "weather thunder"), ("GUARDAR", "save-all") }) { var or = o; B(t, 12 + k % 2 * 140, 34 + k / 2 * 36, 134, 30, () => { if (!on) { Di("Enciende antes el servidor.", true); return; } s.Manda(or); Di("Hecho."); }, 8.5, false, !on); k++; }
            T("DECIR ALGO A TODOS", 12, 148, 270, 16, 8, Gris, true); TextBox c = null; Action di = () => { if (c.Text.Trim() == "") return; if (!on) { Di("Enciende antes el servidor.", true); return; } s.Manda("say " + c.Text); c.Text = ""; Di("Dicho."); }; c = Caja("", "Escribe y elige dónde sale", 12, 166, 274, 200, null, di); c.Name = "~decir"; B("EN EL CHAT", 12, 202, 134, 30, di, 8.5, false, !on); B("EN GRANDE", 152, 202, 134, 30, () => { if (c.Text.Trim() == "") return; if (!on) { Di("Enciende antes el servidor.", true); return; } s.EnGrande(c.Text.Trim()); c.Text = ""; Di("Sale en mitad de su pantalla."); }, 8.5, false, !on);
            Carta(iz + 8, y, CW - iz - 8, al, "LO QUE HA PASADO"); Pinta(2, 30, CW - iz - 12, al - 34, g => Pasado(g, s, CW - iz - 12, al - 34), null, true); Fuera_();
        }
        static void Pasado(Graphics g, McServidor s, int w, int h)
        {
            if (s.Pasa.Count == 0) { Escribe(g, "Aquí sale quién entra, el chat, las muertes y los logros.", 9.5, Gris, 12, 8, w - 24); return; } int y = 4; foreach (var (hora, que, t) in Enumerable.Reverse(s.Pasa).Take(h / 22))
            { var c = que == "entra" ? Verde : que == "sale" ? Gris : que == "muerte" ? Rojo : que == "logro" ? Ambar : que == "aviso" ? Tema.TC(255) : Color.White; using (var b = new SolidBrush(c)) g.FillEllipse(b, 12, y + 6, 7, 7); Escribe(g, hora.ToString("HH:mm"), 8.5, Gris, 26, y + 2, 40); Escribe(g, t, 9.5, c, 68, y + 1, w - 78); y += 22; }
        }
        public static string Mensaje(McServidor s)
        {
            var f = s.F; var t = $"¡Entra en mi servidor de Minecraft!\n· Minecraft Java {f.Mc}" + (f.Tipo == "vanilla" || f.Paper ? "" : " con " + NombreTipo(f.Tipo)) + "\n"; if (f.PackEnlace != "") t += "· Instala este pack" + (f.PackVersion != "" ? " (versión " + f.PackVersion + ")" : "") + ": " + f.PackEnlace + "\n"; else if (f.ConMods) t += "· Necesitas los mismos mods: te paso un archivo para la app de Modrinth o Prism Launcher\n";
            if (f.Comparte == "radmin") t += "· Abre Radmin VPN y entra en mi red\n"; return t + "· Multijugador > Añadir servidor > " + s.DeAmigos;
        }

        // ================= jugadores =================
        static string elegido = "";
        static void VGente(McServidor s)
        {
            var f = s.F; int iz = 330, y = 2; Carta(0, y, CW, 82, "¿QUIÉN PUEDE ENTRAR?"); int x = 12; foreach (var (v, n) in new[] { (false, "CUALQUIERA"), (true, "SOLO INVITADOS") }) { var q = v; B(n, x, 38, 138, 30, () => { s.SoloInvitados(q); Construir(); }, 8.5, f.SoloInvitados == v); x += 144; }
            TextBox c = null; Action mete = () => { var n = c.Text.Trim(); if (!McServidor.NombreBien(n)) { Di("Ese nombre no vale: es el de Minecraft, sin espacios.", true); return; } c.Text = ""; elegido = n; s.Invitar(n, true); Construir(); Di(n + " está invitado."); }; c = Caja("", "Nombre de tu amigo en Minecraft", 316, 38, 270, 16, null, mete); c.Name = "~invitar"; B("INVITAR", 594, 38, 100, 30, mete, 9, true); Fuera_(); y += 90;
            var vet = s.Vetados(); var todos = s.Dentro.Concat(f.Admins).Concat(f.Invitados).Concat(vet).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); if (!todos.Contains(elegido, StringComparer.OrdinalIgnoreCase)) elegido = todos.FirstOrDefault() ?? "";
            if (todos.Count == 0) { Carta(0, y, CW, 120, "TODAVÍA NO HAY NADIE"); T("Aquí salen con su cara los que estén dentro, tus invitados y los admins.\nUn admin puede usar comandos (volar, dar cosas, echar a gente). Invítate a ti y pulsa HACER ADMIN.", 12, 36, CW - 24, 60, 10, Blanco); Fuera_(); return; }
            int yl = y; void Grupo(string t, IEnumerable<string> l) { var q = l.ToList(); if (q.Count == 0) return; T(t + " (" + q.Count + ")", 2, yl + 2, iz - 4, 18, 8.5, Gris, true); yl += 22; foreach (var n in q) { FilaJugador(s, n, yl, iz, vet); yl += 50; } yl += 6; }
            Grupo("DENTRO AHORA", s.Dentro); Grupo("FUERA", todos.Where(n => !Esta(s.Dentro, n) && !Esta(vet, n))); Grupo("EXPULSADOS", vet.Where(n => !Esta(s.Dentro, n))); if (elegido != "") Detalle(s, elegido, iz + 10, y, CW - iz - 10, Esta(vet, elegido));
        }
        static bool Esta(IEnumerable<string> l, string n) => l.Contains(n, StringComparer.OrdinalIgnoreCase);
        static void FilaJugador(McServidor s, string n, int y, int w, List<string> vet)
        {
            var p = Carta(0, y, w, 46); bool el = n.Equals(elegido, StringComparison.OrdinalIgnoreCase); if (el) p.BackColor = Tema.TC(70); Pinta(1, 1, w - 2, 44, g =>
            {
                bool den = Esta(s.Dentro, n); if (el) using (var b = new SolidBrush(Tema.TC(255))) g.FillRectangle(b, 0, 0, 4, 44); Cara(g, n, s.Jugador(n).Uuid, 12, 6, 32); if (!den) using (var b = new SolidBrush(Color.FromArgb(120, p.BackColor))) g.FillRectangle(b, 12, 6, 32, 32);
                Escribe(g, n, 10.5, den ? Color.White : Blanco, 54, 6, w - 120, FontStyle.Bold); Escribe(g, Esta(vet, n) ? "expulsado: no puede entrar" : den ? "lleva " + McServidor.Rato(unchecked(App.Ahora - s.Jugador(n).Desde)) : Esta(s.F.Invitados, n) ? "invitado" : "fuera", 8.5, Esta(vet, n) ? Rojo : den ? Verde : Gris, 54, 25, w - 120); if (s.EsAdmin(n)) Escribe(g, "★ ADMIN", 8, Ambar, w - 72, 15, 62, FontStyle.Bold, StringAlignment.Far);
            }, () => { elegido = n; seguro = ""; Construir(); s.Preguntar(n); }, true); Fuera_();
        }
        static readonly (string id, string n, int c, string desde)[] Cosas = { ("diamond", "10 DIAMANTES", 10, ""), ("iron_ingot", "32 HIERRO", 32, ""), ("cooked_beef", "32 FILETES", 32, ""), ("torch", "64 ANTORCHAS", 64, ""), ("golden_apple", "4 MANZANAS DE ORO", 4, ""), ("ender_pearl", "16 PERLAS", 16, ""), ("shield", "UN ESCUDO", 1, "1.9"), ("elytra", "UNOS ÉLITROS", 1, "1.9") };
        static void Detalle(McServidor s, string n, int x, int y, int w, bool vetado)
        {
            var f = s.F; bool den = Esta(s.Dentro, n), ad = s.EsAdmin(n), inv = Esta(f.Invitados, n), on = s.Estado == "encendido"; var p = Carta(x, y, w, 200); Pinta(2, 2, w - 4, 124, g =>
            {
                var j = s.Jugador(n); Cara(g, n, j.Uuid, 12, 12, 72); Escribe(g, n, 15, Color.White, 98, 10, w - 110, FontStyle.Bold); if (!den) { Escribe(g, vetado ? "Expulsado: no puede volver a entrar." : "Ahora no está dentro.", 9.5, vetado ? Rojo : Gris, 98, 38, w - 110); return; }
                Escribe(g, (j.Modo >= 0 && j.Modo < 4 ? new[] { "supervivencia", "creativo", "aventura", "espectador" }[j.Modo] + " · " : "") + "lleva " + McServidor.Rato(unchecked(App.Ahora - j.Desde)), 9, Verde, 98, 36, w - 110); if (!s.SabeDatos) { Escribe(g, "En versiones de antes de la 1.13 no se puede ver su vida.", 8.5, Gris, 98, 58, w - 110); return; }
                Barra(g, "VIDA", j.Vida, 20, Color.FromArgb(235, 70, 70), 98, 56, w - 116); Barra(g, "COMIDA", j.Comida, 20, Color.FromArgb(214, 150, 70), 98, 76, w - 116); Escribe(g, (j.Nivel >= 0 ? "Nivel " + j.Nivel : "") + (j.Donde != "" ? "   ·   está en " + j.Donde + (j.Mundo.EndsWith("nether") ? " (Nether)" : j.Mundo.EndsWith("end") ? " (End)" : "") : ""), 9, Blanco, 98, 98, w - 110);
            }, null, true);
            int z = 130, m = (w - 24 - 12) / 3; int k = 0; void Bo(string t, Action a, bool si = false) { B(t, 12 + k % 3 * (m + 6), z + k / 3 * 34, m, 28, a, 8, si); k++; } void Tit(string t) { if (k > 0) z += (k + 2) / 3 * 34 + 6; k = 0; T(t, 12, z, w - 24, 16, 8, Gris, true); z += 20; }
            Action<string, string> O = (o, d) => { s.Manda(o); Di(d); }; Tit("PERMISOS"); Bo(ad ? "QUITAR ADMIN" : "HACER ADMIN", () => { s.Admin(n, !ad); Construir(); }, false); Bo(inv ? "NO INVITAR" : "INVITAR", () => { s.Invitar(n, !inv); Construir(); });
            if (vetado) { Bo("PERDONAR", () => { if (!on) { Di("Enciende antes el servidor.", true); return; } s.Vetar(n, false); Luego(); }, true); }
            if (den)
            {
                Bo(seguro == "vetar" + n ? "¿SEGURO?" : "EXPULSAR SIEMPRE", () => { if (Seguro("vetar" + n)) { s.Vetar(n, true); Luego(); } }); Bo("ECHAR AHORA", () => O("kick " + n, n + " está fuera. Puede volver a entrar."));
                Tit("SU MODO"); foreach (var (id, t) in new[] { ("survival", "SUPERVIVENCIA"), ("creative", "CREATIVO"), ("spectator", "ESPECTADOR") }) { var i = id; Bo(t, () => { O("gamemode " + i + " " + n, "Hecho."); Este?.Preguntar(n); }, s.Jugador(n).Modo == (id == "survival" ? 0 : id == "creative" ? 1 : 3)); }
                bool nueva = s.SabeDatos; Tit("AYUDARLE"); Bo("CURARLE", () => { s.Manda(nueva ? "effect give " + n + " minecraft:instant_health 1 10" : "effect " + n + " 6 1 10"); O(nueva ? "effect give " + n + " minecraft:saturation 2 10" : "effect " + n + " 23 2 10", "Curado y sin hambre."); }); Bo("30 NIVELES", () => O(nueva ? "experience add " + n + " 30 levels" : "xp 30L " + n, "Hecho.")); foreach (var o in s.Dentro.Where(q => !q.Equals(n, StringComparison.OrdinalIgnoreCase)).Take(4)) { var q = o; Bo("LLEVAR CON " + (q.Length > 9 ? q.Substring(0, 8) + "…" : q.ToUpper()), () => O("tp " + n + " " + q, "Hecho.")); }
                Tit("DARLE COSAS"); foreach (var (id, t, c, desde) in Cosas) { if (desde != "" && McWeb.Comparar(f.Mc, desde) < 0) continue; var i = id; var c_ = c; Bo(t, () => O("give " + n + " minecraft:" + i + " " + c_, "Dado.")); }
                Tit("DARLE UN KIT"); foreach (var q in McServidor.Kits) { var i = q.id; Bo(q.n, () => { s.DarKit(n, i); Di("Dado."); }); }
                Tit("DECIRLE ALGO SOLO A ÉL O ELLA"); TextBox cj = null; Action di = () => { if (cj.Text.Trim() == "") return; s.Manda("tell " + n + " " + cj.Text); cj.Text = ""; Di("Dicho."); }; cj = Caja("", "Mensaje privado", 12, z, w - 24 - 86, 200, null, di); cj.Name = "~privado"; B("DECIR", w - 92, z, 80, 30, di, 8.5); z += 38; k = 0;
            }
            if (k > 0) z += (k + 2) / 3 * 34; if (!den && !vetado) { z += 4; T("Cuando entre, aquí podrás darle cosas, curarle, cambiarle el modo o hablarle.", 12, z, w - 24, 34, 9, Gris); z += 36; } p.Height = z + 8; Fuera_();
        }
        /// el servidor tarda un poco en apuntarlo
        static async void Luego() { await Task.Delay(700); if (vista == "servidor" && pest == "gente") Construir(); }
        static void Barra(Graphics g, string t, double v, double max, Color c, float x, float y, float w) { Escribe(g, t, 8, Gris, x, y + 1, 54, FontStyle.Bold); using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(b, x + 56, y + 2, w - 100, 10); if (v < 0) { Escribe(g, "…", 8.5, Gris, x + w - 38, y, 38); return; } using (var b = new SolidBrush(c)) g.FillRectangle(b, x + 56, y + 2, (float)((w - 100) * Math.Min(1, v / max)), 10); Escribe(g, Math.Ceiling(v).ToString("0") + "/" + max, 8.5, Blanco, x + w - 38, y, 40); }

        // ---------- mods ----------
        static void VMods(McServidor s, int y)
        {
            var que = s.F.Paper ? "plugin" : "mod"; var c = Caja(buscado, "Busca un " + que + " (o mira los más bajados)", 6, y, 330, 80, null); c.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) _ = Buscar(c.Text); }; B("BUSCAR", 344, y, 90, 30, () => _ = Buscar(c.Text), 8.5); B("ABRIR CARPETA", 440, y, 130, 30, () => { Directory.CreateDirectory(s.CarpetaMods); Abrir(s.CarpetaMods); }, 8.5);
            var l = s.Puestos(); B("ACTUALIZAR TODOS", 576, y, 170, 30, () => Hacer(async () => { if (Parado(s)) { int n = await s.PonerAlDia(); s.Haciendo = ""; Di(n == 0 ? "Ya estaban al día." : n + " actualizados."); Construir(); } }), 8.5, false, !l.Any(m => m.Proyecto != "" && !m.DePack)); y += 40; if (buscado == "") y = DeUnClic(s, y);
            T(l.Count == 0 ? "Aún no hay ninguno. Dale a PONER, o arrastra aquí tus archivos .jar." : "PUESTOS (" + l.Count + ")", 6, y, 700, 20, 10, l.Count == 0 ? Blanco : Color.White, l.Count > 0); y += 26;
            foreach (var m in verTodos || l.Count <= 8 ? l : l.Take(8).ToList())
            {
                var q = m; T(m.Nombre, 10, y + 4, 370, 20, 10, m.Apagado ? Color.FromArgb(120, 120, 120) : Color.White); T((m.VersionNombre != "" ? m.VersionNombre + " · " : "") + Util.Tam(m.Tam), 386, y + 5, 170, 18, 8.5, Gris); B(m.Apagado ? "ENCENDER" : "APAGAR", 564, y, 88, 26, () => { if (Parado(s)) { s.ApagarMod(q); Construir(); } }, 8);
                B(seguro == "mod" + m.Archivo ? "¿SEGURO?" : "QUITAR", 658, y, 88, 26, () => { if (Parado(s) && Seguro("mod" + q.Archivo)) { s.QuitarMod(q); Construir(); } }, 8); y += 30;
            }
            if (l.Count > 8) { B(verTodos ? "VER MENOS" : "VER LOS " + l.Count, 10, y, 140, 26, () => { verTodos = !verTodos; Construir(); }, 8.5); y += 32; }
            y += 8; T(buscado == "" ? "LOS MÁS BAJADOS PARA " + NombreTipo(s.F.Tipo).ToUpper() + " " + s.F.Mc : "RESULTADOS DE «" + buscado + "»",  6, y, 740, 20, 10, Color.White, true); y += 28;
            Lista_(y, h => s.Tiene(h.Id) ? ("✔ PUESTO", null, true) : ("PONER", () => Hacer(async () => { if (s.Haciendo != "") { Di("Espera a que acabe el de antes.", true); return; } try { var p = await s.Poner(h); s.Haciendo = ""; Di("Puesto: " + string.Join(", ", p) + (s.Vivo ? ". Apaga y enciende el servidor para que entre." : ".")); } finally { s.Haciendo = ""; Construir(); } }), false));
        }
        static bool verTodos;
        static bool Parado(McServidor s) { if (s.Haciendo != "") { Di("Espera a que acabe lo de antes.", true); return false; } if (!s.Vivo) return true; Di("Apaga antes el servidor.", true); return false; }

        // ================= opciones =================
        static void VOpciones(McServidor s)
        {
            var f = s.F; int y = 2; void G_() { s.Guardar(); if (s.Vivo) Di("Guardado. Vale la próxima vez que lo enciendas."); } int z = 0; void N(string t) => T(t, 12, z + 6, 150, 18, 8.5, Gris, true); const int X = 164;
            void Fil(IEnumerable<(string id, string n)> ops, string cual, int w, Action<string> pon) { int x = X; foreach (var (id, n) in ops) { var i = id; B(n, x, z, w, 28, () => { pon(i); Construir(); }, 8.5, id == cual); x += w + 6; } z += 34; }
            Carta(0, y, CW, 262, "EL SERVIDOR"); z = 34; N("NOMBRE"); Caja(f.Nombre, "Nombre", X, z, 330, 40, t => { if (t.Trim() != "") { f.Nombre = t.Trim(); s.Guardar(); } }); z += 38;
            N("MEMORIA"); double pc = McServidor.RamPc / 1024; Fil(new[] { 2, 3, 4, 5, 6, 8, 10, 12, 16 }.Where(g => g <= Math.Max(2, pc * 0.6)).Select(g => ((g * 1024).ToString(), g + " GB")), f.Ram.ToString(), 54, v => { f.Ram = int.Parse(v); G_(); });
            N("CUÁNTOS CABEN"); Fil(new[] { 2, 5, 10, 20, 50 }.Select(g => (g.ToString(), g.ToString())), f.Gente.ToString(), 54, v => { f.Gente = int.Parse(v); G_(); }); N("HASTA DÓNDE SE VE"); Fil(new[] { ("6", "POCO"), ("10", "NORMAL"), ("16", "LEJOS") }, f.Ver.ToString(), 90, v => { f.Ver = int.Parse(v); G_(); });
            N("MODO"); Fil(Modos, f.Modo, 134, v => { f.Modo = v; G_(); if (s.Estado == "encendido") s.Manda("defaultgamemode " + v); }); N("DIFICULTAD"); Fil(Difs, f.Dificultad, 100, v => { f.Dificultad = v; s.Guardar(); if (s.Estado == "encendido") { s.Manda("difficulty " + v); Di("Cambiado."); } }); Fuera_(); y += 270;
            int w2 = (CW - 8) / 2, wi = w2 - 24; var rs = McServidor.Reglas.Where(r => McWeb.Comparar(f.Mc, r.desde) >= 0).ToList(); int al = Math.Max(rs.Count, 6) * 36 + 44;
            Carta(0, y, w2, al, "REGLAS DEL JUEGO (cambian al momento)"); z = 34; foreach (var r in rs) { var i = r.id; Si(r.nombre, s.Regla(i), 12, z, wi, v => { s.PonRegla(i, v); if (s.Estado == "encendido") Di("Cambiado."); }); z += 36; }
            Carta(w2 + 8, y, w2, al, "MÁS COSAS"); z = 34; Si("Los jugadores se pueden pegar", f.Pvp, 12, z, wi, v => { f.Pvp = v; G_(); }); z += 36; Si("Dejar volar (algunos mods lo piden)", f.Volar, 12, z, wi, v => { f.Volar = v; G_(); }); z += 36; Si("Bloques de comandos", f.Comandos, 12, z, wi, v => { f.Comandos = v; G_(); }); z += 36; Si("Extremo: si mueres, no reapareces", f.Hardcore, 12, z, wi, v => { f.Hardcore = v; G_(); }); z += 36; Si("Copia del mundo al apagar", f.CopiaSola, 12, z, wi, v => { f.CopiaSola = v; s.Guardar(); }); z += 36; Si("Avísame cuando entre alguien", f.AvisaEntra, 12, z, wi, v => { f.AvisaEntra = v; s.Guardar(); Di(v ? "Te aviso junto al reloj, si no estás jugando." : ""); }); Fuera_(); y += al + 8;
            Carta(0, y, CW, 76, "SI NO HAY NADIE, QUE SE APAGUE SOLO"); z = 36; int xx = 12; foreach (var (v, n) in new[] { (0, "NUNCA"), (10, "A LOS 10 MIN"), (30, "A LOS 30 MIN"), (60, "A LA HORA") }) { var q = v; B(n, xx, z, 116, 28, () => { f.ApagaSolo = q; s.Guardar(); Construir(); }, 8.5, f.ApagaSolo == v); xx += 122; } T("Antes guarda el mundo.", xx + 6, z + 6, CW - xx - 16, 18, 8.5, Gris); Fuera_(); y += 84;
            B("ABRIR SU CARPETA", 0, y, 170, 30, () => Abrir(s.Juego), 8.5); B(seguro == "borrar" ? "¿SEGURO? BORRA TAMBIÉN EL MUNDO Y SUS COPIAS" : "BORRAR ESTE SERVIDOR", 178, y, seguro == "borrar" ? 390 : 200, 30, () => { if (!Parado(s) || !Seguro("borrar")) return; Hacer(async () => { await s.Eliminar(); Ir("lista"); Di("Borrado."); }); }, 8.5);
        }

        // ---------- copias ----------
        static void VCopias(McServidor s, int y)
        {
            B("HACER UNA COPIA AHORA", 6, y, 220, 34, () => Hacer(async () => { await s.Copiar(false); Di("Copia hecha."); Construir(); }), 9, true); B("ABRIR CARPETA", 234, y, 140, 34, () => { Directory.CreateDirectory(s.Copias); Abrir(s.Copias); }, 8.5); y += 44;
            T("Hago una yo solo cada vez que apagas el servidor después de jugar, y guardo las 5 últimas. Las que haces tú no se borran.", 6, y, 750, 20, 9.5, Gris); y += 28; T("TAMBIÉN MIENTRAS JUGÁIS", 6, y + 7, 190, 18, 8.5, Gris, true); int cx = 200; foreach (var (v, n) in new[] { (0, "NO"), (30, "CADA MEDIA HORA"), (60, "CADA HORA"), (120, "CADA 2 HORAS") }) { var q = v; B(n, cx, y, 130, 28, () => { s.F.CopiaCada = q; s.Guardar(); Construir(); Di(q == 0 ? "" : "Guardado. De estas también se quedan las 5 últimas."); }, 8, s.F.CopiaCada == v); cx += 136; } y += 42;
            Carta(0, y, CW, 84, "EMPEZAR UN MUNDO NUEVO"); TextBox se = Caja("", "Semilla (vacío = al azar)", 12, 38, 280, 40, null); se.Name = "~semilla"; B(seguro == "mundo" ? "¿SEGURO? EL DE AHORA SE GUARDA EN COPIAS" : "EMPEZAR OTRO", 300, 38, seguro == "mundo" ? 330 : 150, 30, () => { if (!Parado(s) || !Seguro("mundo")) return; var t = Cajas(zona).FirstOrDefault(q => q.Name == "~semilla")?.Text ?? ""; Hacer(async () => { await s.MundoNuevo(t); Ir("servidor", s, "copias"); Di("Listo. El mundo nuevo se crea al encender. El de antes está aquí, en las copias."); }); }, 8.5); Fuera_(); y += 96;
            var l = s.LasCopias(); if (l.Count == 0) { T("Todavía no hay ninguna.", 6, y, 400, 22, 10.5, Blanco); return; }
            foreach (var r in l)
            {
                var q = r; var i = new FileInfo(r); T(i.LastWriteTime.ToString("d 'de' MMMM, HH:mm", new System.Globalization.CultureInfo("es-ES")), 10, y + 4, 240, 22, 10.5, Color.White, true); T((i.Name.StartsWith("sola ") || i.Name.StartsWith("rato ") ? "automática" : "hecha por ti") + " · " + Util.Tam(i.Length), 260, y + 6, 190, 18, 9, Gris);
                B(seguro == "vol" + r ? "¿SEGURO? OTRA VEZ" : "VOLVER A ESTA", 460, y, 170, 28, () => { if (Parado(s) && Seguro("vol" + q)) Hacer(async () => { await s.Volver(q); Di("Hecho. El mundo que tenías está guardado como otra copia."); Construir(); }); }, 8.5); B(seguro == "bor" + r ? "¿SEGURO?" : "BORRAR", 638, y, 110, 28, () => { if (Seguro("bor" + q)) { File.Delete(q); Construir(); } }, 8.5); y += 34;
            }
        }

    }
}
