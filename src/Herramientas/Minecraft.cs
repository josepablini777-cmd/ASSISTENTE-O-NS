// =====================================================================
//  SERVIDOR DE MINECRAFT (botón c00lgui:minecraft; voz «mi servidor de minecraft»): crear uno en este PC con botones y que entren los amigos.
//  Esto es solo la ventana. El servidor lo lleva Nucleo\McServidor.cs y lo que se baja, Nucleo\McWeb.cs.
//  Vistas: lista | nuevo | packs | servidor (pestañas inicio, mods, opciones, gente, copias, consola). Construir() rehace la que toque;
//  Al_() solo la rehace si ha cambiado algo de lo que se ve (Clave), para no quitarle el cursor a quien está escribiendo.
//  playit.gg: el programa lo hacen ellos (BSD); se baja con huella fija y se abre en su ventana. La cuenta y su clave van entre la persona y playit: c00lgui no las ve.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Minecraft
    {
        const int PW = 880, PH = 640, ZW = PW - 24; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel zona;
        static string vista = "lista", pest = "inicio", clave = "", aviso = "", pie = ""; static bool mal; public static McServidor Este; static CancellationTokenSource corta; static bool creando;
        // lo del servidor nuevo
        static McFicha nuevo = new McFicha(); static string mundo = "", packRuta = ""; static McWeb.Hallado pack; static List<string> versiones; static bool todas, aMano;
        static List<McWeb.Hallado> hallados; static string buscado = ""; static bool buscando; static string seguro = "";   // seguro = lo que espera el segundo clic
        public static string UltimoAbierto = "";
        public static readonly (string id, string nombre, string que)[] Tipos =
        {
            ("vanilla", "Normal", "El Minecraft de siempre, sin nada más. Tus amigos entran sin instalar nada."), ("paper", "Con plugins", "Paper: va más fluido y admite plugins (teletransporte, minijuegos, tiendas…). Tus amigos no instalan nada."),
            ("fabric", "Mods · Fabric", "Para mods de Fabric. Es ligero. Tus amigos necesitan los mismos mods."), ("forge", "Mods · Forge", "Para mods de Forge, los de siempre. Tus amigos necesitan los mismos mods."), ("neoforge", "Mods · NeoForge", "El Forge moderno: muchos mods nuevos van aquí. Tus amigos necesitan los mismos mods."),
        };
        public static string NombreTipo(string t) => t == "vanilla" ? "Minecraft" : t == "paper" ? "Paper" : t == "fabric" ? "Fabric" : t == "forge" ? "Forge" : "NeoForge";
        static readonly (string, string)[] Modos = { ("survival", "SUPERVIVENCIA"), ("creative", "CREATIVO"), ("adventure", "AVENTURA") }, Difs = { ("peaceful", "PACÍFICO"), ("easy", "FÁCIL"), ("normal", "NORMAL"), ("hard", "DIFÍCIL") };
        static readonly Color Verde = Color.FromArgb(110, 225, 125), Rojo = Color.FromArgb(255, 130, 120), Ambar = Color.FromArgb(255, 200, 90), Blanco = Color.FromArgb(232, 232, 232);
        static Color Gris => VentanaHerr.Gris;

        // ================= abrir y cerrar =================
        public static void Mostrar()
        {
            McServidor.Cargar(); if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Servidor de Minecraft", PW, PH, Pintar, () => saliendo); zona = VentanaHerr.Zona(12, 54, ZW, PH - 54 - 38); f.Controls.Add(zona);
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; zona = null; consola = null; } }; VentanaHerr.Soltable(f, Soltado); Ventana = f; VentanaHerr.Colocar(f); McServidor.Cambia -= Al_; McServidor.Cambia += Al_;
            }
            if (Este != null && !McServidor.Todos.Contains(Este)) Ir("lista"); else Construir();
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        public static void CerrarTodo()
        {
            corta?.Cancel(); McServidor.Cambia -= Al_;
            if (McServidor.Todos.Any(s => s.Vivo))
            {   // que se vea por qué tarda en cerrarse
                using (var a = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, TopMost = true, BackColor = Tema.F, ClientSize = new Size(G.Z(380), G.Z(70)) })
                {
                    a.Controls.Add(new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, Font = G.Fnt("Arial", 10, FontStyle.Bold), Text = "Guardando tu mundo de Minecraft…" }); var w = Screen.PrimaryScreen.WorkingArea; a.Location = McServidor.Prueba ? new Point(-5000, 100) : new Point(w.Right - a.Width - 14, w.Bottom - a.Height - 14);
                    a.Show(); a.Refresh(); McServidor.CerrarTodo();
                }
            }
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null;
        }
        static bool SeVe => Ventana != null && !Ventana.IsDisposed && Ventana.Visible;
        public static void Ir(string v, McServidor s = null, string p = "inicio") { vista = v; Este = v == "servidor" ? s ?? Este : null; pest = p; aviso = ""; mal = false; hallados = null; buscado = ""; seguro = ""; Construir(); if (v == "servidor" && p == "mods" || v == "packs") _ = Buscar(""); if (v == "nuevo" && versiones == null) _ = Versiones(); }
        static void Di(string t, bool malo = false) { aviso = t; mal = malo; Ventana?.Invalidate(); }
        /// lo de los botones que tarda: si falla, se dice abajo
        static async void Hacer(Func<Task> a) { try { await a(); } catch (OperationCanceledException) { Di("Cancelado."); } catch (Exception ex) { Di("No he podido: " + Red.Explicar(ex), true); if (!(ex is McWeb.SinSitio)) App.Log("minecraft", ex); } }
        static void Abrir(string u) { UltimoAbierto = u; if (!McServidor.Prueba) Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); }
        static void Copiar(string t) { try { Clipboard.SetText(t); Di("Copiado."); } catch (Exception ex) { App.Log("portapapeles", ex); Di("Windows no me deja copiar ahora. Prueba otra vez.", true); } }
        /// el primer clic pregunta y el segundo lo hace
        static bool Seguro(string que) { if (seguro == que) { seguro = ""; return true; } seguro = que; Construir(); return false; }

        /// el servidor acaba de encenderse / se ha parado solo: si no lo está mirando, un avisito
        public static void YaEsta(McServidor s) { if (SeVe && Este == s || McServidor.Prueba) return; Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Servidor encendido", Texto = s.F.Nombre + "\nYa se puede entrar.", Botones = new (string, Action)[] { ("VERLO", () => { Mostrar(); Ir("servidor", s); }) } }); }
        public static void SeHaParado(McServidor s) { if (SeVe && Este == s || McServidor.Prueba) return; Tarjeta.Poner(new Tarjeta.Datos { Titulo = "El servidor se ha parado", Texto = s.F.Nombre + "\n" + s.Error, Mal = true, Ms = 15000, Botones = new (string, Action)[] { ("VERLO", () => { Mostrar(); Ir("servidor", s); }) } }); }

        // ================= pintar y rehacer =================
        static void Pintar(Graphics g)
        {
            using (var fp = G.FntP("Arial", 9.5)) using (var pen = new Pen(Tema.TC(90), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawLine(pen, 12, PH - 34, PW - 12, PH - 34); var h = creando ? pie : Este?.Haciendo ?? ""; var t = h != "" ? h : aviso != "" ? aviso : buscando ? "Buscando…" : "El servidor va en tu PC: funciona mientras esté encendido y c00lgui abierto (o junto al reloj).";
                using (var b = new SolidBrush(h != "" ? Ambar : aviso != "" && mal ? Rojo : aviso != "" ? Verde : Gris)) g.DrawString(t, fp, b, new RectangleF(16, PH - 26, PW - 32, 18), sf);
            }
        }
        static string Clave() => vista != "servidor" || Este == null ? vista + string.Join(",", McServidor.Todos.Select(s => s.F.Id + s.Estado + s.Dentro.Count)) : pest == "consola" ? "consola" + Este.Estado : pest == "inicio" ? Este.Estado + Este.Error + string.Join(",", Este.Dentro) + Este.Puerto + (Este.Haciendo != "") : pest == "gente" ? Este.Estado + string.Join(",", Este.Dentro) + "|" + string.Join(",", Este.F.Invitados) + "|" + string.Join(",", Este.F.Admins) + Este.F.SoloInvitados : pest + Este.Estado;
        static void Al_(McServidor s) { if (Ventana == null || Ventana.IsDisposed) return; if (vista == "nuevo" || vista == "packs") return; if (Clave() != clave) Construir(); else Ventana.Invalidate(new Rectangle(0, G.Z(PH - 32), Ventana.Width, G.Z(32))); if (vista == "servidor" && s == Este && pest == "consola") Consola_(); }

        static void Mete(Control c) => zona.Controls.Add(c);
        static Label T(string t, int x, int y, int w, int h, double tam, Color c, bool negrita = false) { var l = VentanaHerr.Texto(t, x, y, w, h, tam, c, negrita ? FontStyle.Bold : FontStyle.Regular); Mete(l); return l; }
        static Button B(string t, int x, int y, int w, int h, Action a, double tam = 9, bool si = false, bool gris = false) { var b = HBoton.Nuevo(t, x, y, w, h, a, tam); if (si || gris) HBoton.Marcar(b, si, gris); Mete(b); return b; }
        static TextBox Caja(string texto, string pista, int x, int y, int w, int max, Action<string> cambia, Action intro = null)
        {
            var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(x, y), Size = new Size(w, 30) }; var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(w - 2, 28) };
            var t = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(8, 6), Size = new Size(w - 18, 18), MaxLength = max, Text = texto }; if (cambia != null) t.TextChanged += (s, e) => cambia(t.Text);
            t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; try { intro?.Invoke(); } catch (Exception ex) { App.Log("minecraft intro", ex); } } }; t.HandleCreated += (s, e) => SendMessage(t.Handle, 0x1501, (IntPtr)1, pista); db.Controls.Add(t); mb.Controls.Add(db); Mete(mb); return t;
        }
        /// una fila de opciones: la elegida, rellena. Devuelve la x donde acaba
        static int Fila(IEnumerable<(string id, string n)> ops, string cual, int x, int y, int w, Action<string> pon) { foreach (var (id, n) in ops) { var i = id; B(n, x, y, w, 28, () => { pon(i); Construir(); }, 8.5, id == cual); x += w + 6; } return x; }

        static void Construir()
        {
            if (Ventana == null || zona == null || zona.IsDisposed) return; clave = Clave(); int baja = -zona.AutoScrollPosition.Y; zona.SuspendLayout(); VentanaHerr.Vaciar(zona); consola = null;
            try { if (vista == "nuevo") VNuevo(); else if (vista == "packs") VPacks(); else if (vista == "servidor" && Este != null) VServidor(); else VLista(); }
            catch (Exception ex) { App.Log("minecraft construir", ex); }
            VentanaHerr.EscalarNuevos(zona); zona.ResumeLayout(); if (baja > 0 && vista + pest == donde) zona.AutoScrollPosition = new Point(0, baja); donde = vista + pest; try { Tema.Transparentar(); } catch { } if (pest == "consola" && vista == "servidor") Consola_(true); Ventana.Invalidate();
        }
        static string donde = "";

        // ================= mis servidores =================
        static void VLista()
        {
            B("+ NUEVO SERVIDOR", 4, 4, 190, 34, Empieza, 9.5, true); B("+ DESDE UN PACK DE MODS", 202, 4, 220, 34, () => Ir("packs"), 9.5); int y = 54;
            if (McServidor.Todos.Count == 0) { T("Monta un servidor en tu propio PC, sin colas ni anuncios.", 6, y + 6, 800, 24, 12, Color.White, true); T("1.  Pulsa NUEVO SERVIDOR y elige la versión y si quieres mods.\n2.  Yo bajo todo lo que hace falta, Java incluido.\n3.  Pulsa ENCENDER, copia la dirección y pásasela a tus amigos.\n\nHace falta Minecraft Java, el de PC. Con el de móvil o consola no se puede entrar.", 6, y + 42, 800, 130, 10.5, Blanco); return; }
            foreach (var s in McServidor.Todos)
            {
                var q = s; T("●", 4, y + 8, 26, 28, 16, s.Estado == "encendido" ? Verde : s.Vivo ? Ambar : s.Error != "" ? Rojo : Color.FromArgb(110, 110, 110)); T(s.F.Nombre, 34, y, 470, 24, 12.5, Color.White, true);
                T(Resumen(s) + "  ·  " + (s.Estado == "encendido" ? "encendido, " + Gente(s) : s.Estado == "apagado" ? s.Error != "" ? "se paró solo" : "apagado" : s.Estado + "…"), 34, y + 26, 470, 20, 9.5, Gris);
                B(s.Vivo ? "APAGAR" : "ENCENDER", 520, y + 6, 130, 34, () => { if (q.Vivo) q.Apagar(); else { Ir("servidor", q); Enciende(); } }, 9, !s.Vivo, s.Estado == "parando"); B("ABRIR", 658, y + 6, 120, 34, () => Ir("servidor", q)); y += 62;
            }
        }
        static string Gente(McServidor s) => s.Dentro.Count == 0 ? "no hay nadie" : s.Dentro.Count == 1 ? "1 dentro" : s.Dentro.Count + " dentro";
        static string Resumen(McServidor s) { int n = s.F.Paper || s.F.ConMods ? s.Jars().Count() : 0; return (s.F.Tipo == "vanilla" ? "Minecraft " : NombreTipo(s.F.Tipo) + " ") + s.F.Mc + (n > 0 ? "  ·  " + n + (s.F.Paper ? n == 1 ? " plugin" : " plugins" : n == 1 ? " mod" : " mods") : ""); }

        // ================= nuevo =================
        static void Empieza() { nuevo = new McFicha { Nombre = "Mi servidor" }; mundo = packRuta = ""; pack = null; versiones = null; todas = aMano = false; Ir("nuevo"); }
        static async Task Versiones()
        {
            var t = nuevo.Tipo; try { var l = await McWeb.Versiones(t); if (nuevo.Tipo != t) return; versiones = l; if (!aMano || !l.Contains(nuevo.Mc)) nuevo.Mc = Mejor(t, l); if (vista == "nuevo") Construir(); }
            catch (Exception ex) { Di("No puedo mirar las versiones: " + Red.Explicar(ex), true); App.Log("minecraft versiones", ex); }
        }
        /// la que se propone: con mods, 1.20.1 o 1.21.1 (donde está casi todo); si no, la última
        /// las que se ven sin pulsar MÁS: con mods, las que más mods tienen y no solo las nuevas
        static List<string> Cortas(string t, List<string> l) => (t == "vanilla" || t == "paper" ? l : l.Take(2).Concat(new[] { "1.21.1", "1.20.1", "1.19.2", "1.18.2", "1.16.5", "1.12.2" }.Where(l.Contains)).Concat(l).Distinct()).Take(7).ToList();
        static string Mejor(string t, List<string> l) { var p = t == "fabric" || t == "forge" ? "1.20.1" : t == "neoforge" ? "1.21.1" : ""; return l.Contains(p) ? p : l[0]; }
        static void VNuevo()
        {
            var f = nuevo; int y = 2; if (creando) { T("Montando «" + f.Nombre + "»…", 6, 20, 800, 28, 14, Color.White, true); T("Bajo lo que hace falta y lo dejo listo. Puedes cerrar esta ventana: sigo yo.\nAbajo pone por dónde voy.", 6, 60, 800, 60, 10.5, Blanco); B("CANCELAR", 6, 130, 140, 34, () => corta?.Cancel()); return; }
            B("◀ VOLVER", 4, y, 110, 28, () => Ir("lista"), 8.5); y += 40; T("NOMBRE", 6, y + 7, 100, 18, 9, Gris, true); Caja(f.Nombre, "¿Cómo se llama?", 116, y, 340, 40, t => f.Nombre = t); y += 42;
            bool dp = pack != null || packRuta != "";
            if (dp) { T("PACK", 6, y + 4, 100, 18, 9, Gris, true); T((pack?.Nombre ?? Path.GetFileName(packRuta)) + (f.Mc != "" ? "   (" + NombreTipo(f.Tipo) + " " + f.Mc + ")" : ""), 116, y + 2, 620, 22, 11, Color.White, true); y += 34; }
            else
            {
                T("TIPO", 6, y + 6, 100, 18, 9, Gris, true); int x = 116; foreach (var t in Tipos) { var i = t.id; B(t.nombre.ToUpper(), x, y, 134, 28, () => { if (f.Tipo == i) return; f.Tipo = i; versiones = null; todas = false; Construir(); _ = Versiones(); }, 8, f.Tipo == i); x += 140; } y += 34; T(Tipos.First(t => t.id == f.Tipo).que, 116, y, 700, 20, 9.5, Blanco); y += 30;
                T("VERSIÓN", 6, y + 6, 100, 18, 9, Gris, true); if (versiones == null) T("Mirando qué versiones hay…", 116, y + 5, 400, 20, 9.5, Gris);
                else { var l = todas ? versiones : Cortas(f.Tipo, versiones); if (!todas && !l.Contains(f.Mc)) l = l.Take(6).Concat(new[] { f.Mc }).ToList(); int c = 0; foreach (var v in l) { var i = v; B(v, 116 + c % 8 * 86, y + c / 8 * 32, 80, 28, () => { f.Mc = i; aMano = true; Construir(); }, 8.5, f.Mc == v); c++; } if (!todas && versiones.Count > l.Count) { B("MÁS…", 116 + c % 8 * 86, y, 80, 28, () => { todas = true; Construir(); }, 8.5); c++; } y += (c - 1) / 8 * 32; }
                y += 42;
            }
            T("MODO", 6, y + 6, 100, 18, 9, Gris, true); Fila(Modos, f.Modo, 116, y, 134, v => f.Modo = v); y += 36; T("DIFICULTAD", 6, y + 6, 105, 18, 9, Gris, true); Fila(Difs, f.Dificultad, 116, y, 100, v => f.Dificultad = v); y += 40;
            T("MUNDO", 6, y + 7, 100, 18, 9, Gris, true); if (mundo == "") { Caja(f.Semilla, "Semilla (vacío = al azar)", 116, y, 250, 60, t => f.Semilla = t); B("USAR UN MUNDO QUE YA TENGO", 374, y, 240, 30, ElegirMundo, 8.5); B(".ZIP", 620, y, 60, 30, ElegirZip, 8.5); } else { T("El tuyo: " + Path.GetFileName(mundo.TrimEnd('\\')) + "  (se copia; el original no se toca)", 116, y + 6, 480, 20, 9.5, Verde); B("QUITAR", 610, y, 90, 28, () => { mundo = ""; Construir(); }, 8.5); } y += 48;
            B(f.Eula ? "✔" : "", 116, y, 26, 26, () => { f.Eula = !f.Eula; Construir(); }, 9, f.Eula); T("He leído y acepto las normas de Minecraft (EULA). Las pide Mojang para montar un servidor.", 150, y + 5, 560, 20, 9.5, Blanco); B("LEERLAS", 716, y, 100, 26, () => Abrir("https://aka.ms/MinecraftEULA"), 8.5); y += 40;
            bool listo = f.Eula && f.Nombre.Trim() != "" && (dp || f.Mc != "" && versiones != null); B("CREAR", 116, y, 200, 40, () => { if (!nuevo.Eula) Di("Antes tienes que aceptar las normas de Minecraft.", true); else if (nuevo.Nombre.Trim() == "") Di("Ponle un nombre.", true); else if (listo) Hacer(Crea); }, 11, listo, !listo);
        }
        static string PartidasMias { get { var r = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft", "saves"); return Directory.Exists(r) ? r : ""; } }
        static void ElegirMundo() { using (var d = new FolderBrowserDialog { Description = "Elige la carpeta del mundo (la que tiene dentro level.dat). Cierra antes Minecraft.", SelectedPath = PartidasMias, ShowNewFolderButton = false }) if (d.ShowDialog(Ventana) == DialogResult.OK) PonMundo(d.SelectedPath); }
        static void ElegirZip() { using (var d = new OpenFileDialog { Filter = "Mundo en .zip|*.zip" }) if (d.ShowDialog(Ventana) == DialogResult.OK) PonMundo(d.FileName); }
        static void PonMundo(string r) { if (!McServidor.EsMundo(r)) { Di("Ahí no hay ningún mundo de Minecraft Java (falta level.dat).", true); return; } mundo = r; Di("Mundo elegido."); Construir(); }
        static async Task Crea()
        {
            if (creando) return; creando = true; corta = new CancellationTokenSource(); var f = nuevo; f.Nombre = f.Nombre.Trim(); Action<string> di = t => { if (Ventana != null && !Ventana.IsDisposed) Ventana.BeginInvoke((Action)(() => { pie = t; Ventana?.Invalidate(); })); }; pie = "Empezando…"; Di(""); Construir(); McServidor s = null;
            try
            {
                var r = packRuta; string baj = null; if (pack != null) { var v = await McWeb.Ultima(pack.Id, "", "", corta.Token) ?? throw new Exception("ese pack no tiene nada que bajar."); if (v.Sha512 == "" || !McWeb.SitioDePack(v.Url)) throw new Exception("el pack no trae huella para comprobarlo."); r = baj = Path.Combine(McServidor.Base, "pack.mrpack"); await McWeb.Archivo(v.Url, r, "sha512", v.Sha512, (a, t) => di("Bajando el pack…"), corta.Token); f.PackEnlace = "https://modrinth.com/modpack/" + pack.Slug; }
                try { f.Ram = RamBuena(f, r != ""); s = await McServidor.Crear(f, mundo, r, di, corta.Token); } finally { if (baj != null) try { File.Delete(baj); } catch { } }
            }
            finally { creando = false; if (s == null) Construir(); }
            Ir("servidor", s); Di("¡Listo! Pulsa ENCENDER."); Gratis.Avisar("Ya tienes montado tu servidor de Minecraft.");
        }
        /// memoria de entrada: poca si es normal, más con mods y nunca más de medio PC
        static int RamBuena(McFicha f, bool conPack) { double pc = McServidor.RamPc / 1024; int g = conPack ? 8 : f.Tipo == "vanilla" || f.Tipo == "paper" ? 3 : 5; return Math.Max(1, Math.Min(g, (int)(pc / 2))) * 1024; }
        static void Soltado(string[] a)
        {
            var p = a.FirstOrDefault(x => x.EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase)); if (creando) return;
            if (p != null) { ElegirPack(p); return; }
            if (vista == "servidor" && Este != null && a.Any(x => x.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))) { if (!Este.F.Paper && !Este.F.ConMods) { Di("Este servidor es el normal: no admite mods. Crea uno de Fabric, Forge o NeoForge.", true); return; } int n = Este.PonerArchivos(a); pest = "mods"; Construir(); Di(n + (n == 1 ? " puesto." : " puestos.") + (Este.Vivo ? " Apaga y enciende el servidor para que entre." : "") + " Pon solo archivos de sitios de fiar."); return; }
            if (vista == "nuevo" && McServidor.EsMundo(a[0])) { PonMundo(a[0]); return; } Di("Aquí puedes soltar mods (.jar), packs (.mrpack) o un mundo.", true);
        }

        // ================= packs =================
        static void ElegirPack(string r) { try { var f = new McFicha { Nombre = Path.GetFileNameWithoutExtension(r) }; McServidor.PonDelPack(f, McServidor.LeerPack(r)); f.Nombre = f.Pack.Length > 40 ? f.Pack.Substring(0, 40) : f.Pack; nuevo = f; pack = null; packRuta = r; mundo = ""; versiones = new List<string>(); Ir("nuevo"); } catch (Exception ex) { Di("No puedo usar ese pack: " + Red.Explicar(ex), true); } }
        static void VPacks()
        {
            B("◀ VOLVER", 4, 2, 110, 30, () => Ir("lista"), 8.5); var c = Caja(buscado, "Busca un pack (o mira los más bajados)", 122, 2, 400, 80, null, null); c.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) _ = Buscar(c.Text); }; B("BUSCAR", 530, 2, 100, 30, () => _ = Buscar(c.Text)); B("TENGO EL ARCHIVO…", 638, 2, 180, 30, () => { using (var d = new OpenFileDialog { Filter = "Pack de Modrinth|*.mrpack" }) if (d.ShowDialog(Ventana) == DialogResult.OK) ElegirPack(d.FileName); }, 8.5);
            Lista_(44, h => ("USAR", () => { nuevo = new McFicha { Nombre = h.Nombre.Length > 40 ? h.Nombre.Substring(0, 40) : h.Nombre }; pack = h; packRuta = mundo = ""; versiones = new List<string>(); Ir("nuevo"); }, false));
        }
        static int turno;   // cada búsqueda tiene su número: la nueva manda y la de antes se tira
        static async Task Buscar(string t)
        {
            int n = ++turno; buscando = true; var v = vista; var s = Este; buscado = t.Trim(); Di("");
            try { var l = v == "packs" ? await McWeb.Buscar(t, "modpack", "", "") : await McWeb.Buscar(t, "mod", s.F.Tipo, s.F.Mc); if (n != turno) return; buscando = false; if (vista != v || Este != s || v != "packs" && pest != "mods") return; hallados = l; Construir(); await Fotos(l); }
            catch (Exception ex) { App.Log("minecraft buscar", ex); if (n == turno) { buscando = false; hallados = null; if (vista == v && Este == s && (v == "packs" || pest == "mods")) { Construir(); Di("No he podido buscar: " + Red.Explicar(ex), true); } } }
            finally { if (n == turno) { buscando = false; Ventana?.Invalidate(); } }
        }
        static readonly Dictionary<string, Image> iconos = new Dictionary<string, Image>();
        static async Task Fotos(List<McWeb.Hallado> l)
        {
            await Task.WhenAll(l.Where(h => h.Foto != "" && !iconos.ContainsKey(h.Foto)).Select(async h => { var b = await McWeb.Foto(h.Foto); var i = b == null ? null : await Task.Run(() => Icono(b)); if (i != null) iconos[h.Foto] = i; }));
            if (zona != null && !zona.IsDisposed) foreach (var p in zona.Controls.OfType<Cuadro>()) p.Invalidate();
        }
        /// casi todos son WebP: los lee Windows (WIC). Si este Windows no sabe, sale la inicial
        static Image Icono(byte[] b)
        {
            try { using (var m = new MemoryStream(b)) { var f = System.Windows.Media.Imaging.BitmapDecoder.Create(m, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[0]; var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(f)); using (var o = new MemoryStream()) { e.Save(o); using (var i = Image.FromStream(o)) return new Bitmap(i, 96, 96); } } } catch { return null; }
        }
        class Cuadro : Control
        {
            readonly McWeb.Hallado h; public Cuadro(McWeb.Hallado h) { this.h = h; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); BackColor = Tema.TC(30); }
            protected override void OnPaint(PaintEventArgs e) { try { if (iconos.TryGetValue(h.Foto, out var i)) { e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; e.Graphics.DrawImage(i, ClientRectangle); } else using (var f = new Font("Arial", Height * 0.45f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Tema.TC(255))) using (var s = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) e.Graphics.DrawString(h.Nombre.Length > 0 ? h.Nombre.Substring(0, 1).ToUpper() : "?", f, b, ClientRectangle, s); } catch { } }
        }
        static int Lista_(int y, Func<McWeb.Hallado, (string, Action, bool)> bot)
        {
            if (hallados == null) { T(buscando ? "Buscando…" : "No he podido buscar. Pulsa BUSCAR para probar otra vez.", 6, y + 6, 700, 22, 10, Gris); return y + 30; } if (hallados.Count == 0) { T("No hay nada con «" + buscado + "» para esta versión.", 6, y + 6, 700, 22, 10, Blanco); return y + 30; }
            foreach (var h in hallados)
            {
                Mete(new Cuadro(h) { Location = new Point(4, y), Size = new Size(48, 48) }); T(h.Nombre, 62, y, 420, 20, 10.5, Color.White, true); T((h.Bajadas >= 1000000 ? (h.Bajadas / 1e6).ToString("0.#") + " M" : h.Bajadas >= 1000 ? h.Bajadas / 1000 + " mil" : h.Bajadas.ToString()) + " descargas", 490, y + 2, 150, 18, 8.5, Gris); T(h.Que, 62, y + 21, 580, 30, 8.5, Blanco);
                var (t, a, ya) = bot(h); B(t, 652, y + 8, 110, 32, ya ? null : a, 8.5, !ya, ya); var slug = h.Slug; B("?", 770, y + 8, 34, 32, () => Abrir("https://modrinth.com/project/" + slug), 9); y += 60;
            }
            T("Los datos salen de Modrinth.", 6, y, 500, 20, 8.5, Gris); return y + 24;
        }

        // ================= el servidor =================
        static void Enciende() { var s = Este; if (s.F.Comparte == "playit" && Playit.Hay) Playit.Abrir(true); if (s.F.Ram > McServidor.RamLibre + 500) Di("Ojo: el PC tiene poca memoria libre ahora. Si va mal, cierra otros programas."); else Di(""); Hacer(s.Encender); }
        static void VServidor()
        {
            var s = Este; var f = s.F; B("◀", 4, 2, 40, 30, () => Ir("lista"), 10); int x = 52; foreach (var (id, n) in new[] { ("inicio", "INICIO"), ("mods", f.Paper ? "PLUGINS" : "MODS"), ("opciones", "OPCIONES"), ("gente", "GENTE"), ("copias", "COPIAS"), ("consola", "CONSOLA") }) { if (id == "mods" && !f.Paper && !f.ConMods) continue; var i = id; B(n, x, 2, 116, 30, () => Ir("servidor", s, i), 8.5, pest == id); x += 122; }
            if (pest == "mods") VMods(s, 44); else if (pest == "opciones") VOpciones(s, 44); else if (pest == "gente") VGente(s, 44); else if (pest == "copias") VCopias(s, 44); else if (pest == "consola") VConsola(s, 40); else VInicio(s, 46);
        }
        static void VInicio(McServidor s, int y)
        {
            var f = s.F; T(f.Nombre, 6, y, 560, 28, 15, Color.White, true); T(Resumen(s) + (f.Pack != "" ? "  ·  pack " + f.Pack + " " + f.PackVersion : ""), 6, y + 30, 560, 20, 9.5, Gris);
            var (te, ce) = s.Estado == "encendido" ? ("● ENCENDIDO · " + Gente(s), Verde) : s.Estado == "encendiendo" ? ("● ENCENDIENDO… (la primera vez tarda más: hace el mundo)", Ambar) : s.Estado == "parando" ? ("● GUARDANDO Y APAGANDO…", Ambar) : ("● APAGADO", Gris); T(te, 6, y + 54, 560, 22, 10.5, ce, true);
            if (s.Estado == "apagado") B("ENCENDER", 590, y + 6, 210, 56, Enciende, 14, true, s.Haciendo != ""); else if (s.Estado == "parando") B("APAGAR YA", 590, y + 6, 210, 56, () => { if (Seguro("forzar")) s.Forzar(); }, seguro == "forzar" ? 9 : 12).Text = seguro == "forzar" ? "¿SEGURO? OTRA VEZ" : "APAGAR YA"; else B("APAGAR", 590, y + 6, 210, 56, s.Apagar, 14); y += 84;
            if (s.Error != "") { T(s.Error, 6, y, 660, 36, 10, Rojo); B("CONSOLA", 690, y, 110, 28, () => Ir("servidor", s, "consola"), 8.5); y += 42; }
            T("¿CÓMO ENTRAN TUS AMIGOS?", 6, y, 400, 20, 10, Color.White, true); y += 24; Fila(new[] { ("yo", "SOLO YO"), ("casa", "EN MI CASA"), ("radmin", "RADMIN VPN"), ("playit", "POR INTERNET") }, f.Comparte, 6, y, 150, v => { if (f.Comparte == v) return; bool antes = s.Fuera; f.Comparte = v; s.Guardar(); Di(s.Vivo && antes != s.Fuera ? "Apágalo y enciéndelo para que valga el cambio." : ""); }); y += 38; var d = s.DeAmigos;
            if (f.Comparte == "yo") { T("De momento solo puedes entrar tú. Elige arriba cómo quieres que entren los demás.", 6, y, 790, 20, 9.5, Blanco); y += 28; }
            else if (f.Comparte == "casa") { T("Para los que están en tu misma casa, con el mismo wifi. Si Windows pregunta al encender, pulsa PERMITIR.", 6, y, 790, 20, 9.5, Blanco); y += 28; }
            else if (f.Comparte == "radmin") { T(d == "" ? "No veo Radmin VPN encendido en este PC. Ábrelo (o bájalo de su web, es gratis) y vuelve aquí." : "Todos necesitáis Radmin VPN (gratis) y estar en la misma red. Si Windows pregunta al encender, pulsa PERMITIR.", 6, y, 650, d == "" ? 20 : 38, 9.5, d == "" ? Ambar : Blanco); if (d == "") B("SU WEB", 690, y - 4, 110, 28, () => Abrir("https://www.radmin-vpn.com/es/"), 8.5); y += d == "" ? 28 : 44; }
            else
            {
                T("Tus amigos no instalan nada. Se prepara una vez:\n1) Abre playit y sigue su enlace para crear la cuenta gratis.\n2) En su web, crea un túnel de «Minecraft Java».\n3) Pega aquí la dirección que te da.", 6, y, 640, 72, 9.5, Blanco); B(Playit.Hay ? "ABRIR PLAYIT" : "BAJAR PLAYIT (" + Playit.Mb + " MB)", 652, y, 170, 32, () => Hacer(async () => { if (!Playit.Hay) { Di("Bajando playit…"); await Playit.Bajar(); } Playit.Abrir(false); Di("playit está abierto en su propia ventana. No la cierres mientras jueguen."); Construir(); }), 8.5); y += 78;
                var c = Caja(f.Playit, "La dirección de playit (algo.joinmc.link)", 6, y, 400, 120, t => { t = Regex.Replace(t.Trim(), "^[a-z]+://", ""); if (t == "" || Regex.IsMatch(t, @"^[A-Za-z0-9.-]+\.[A-Za-z]{2,}(:\d{1,5})?$")) { f.Playit = t; s.Guardar(); } }); y += 38;
                if (!f.SoloInvitados) { T("Consejo: quien tenga la dirección puede entrar. En GENTE puedes dejar pasar solo a tus invitados.", 6, y, 640, 20, 9, Ambar); B("GENTE", 652, y - 4, 110, 26, () => Ir("servidor", s, "gente"), 8.5); y += 28; }
            }
            T("TÚ ENTRAS CON", 6, y + 7, 130, 18, 9, Gris, true); T(s.Tuya, 140, y + 3, 270, 24, 12.5, Verde, true); B("COPIAR", 420, y, 100, 30, () => Copiar(s.Tuya), 8.5); y += 36;
            if (f.Comparte != "yo") { T("TUS AMIGOS CON", 6, y + 7, 130, 18, 9, Gris, true); T(d == "" ? "—" : d, 140, y + 3, 270, 24, 12.5, d == "" ? Gris : Verde, true); if (d != "") { B("COPIAR", 420, y, 100, 30, () => Copiar(s.DeAmigos), 8.5); B("COPIAR MENSAJE PARA ELLOS", 528, y, 230, 30, () => Copiar(Mensaje(s)), 8.5); } y += 36; }
            if (f.ConMods) { y += 4; T(f.PackEnlace != "" ? "Tus amigos necesitan el mismo pack:" : "Tus amigos necesitan los mismos mods:", 6, y + 7, 270, 20, 9.5, Blanco); int bx = 280; if (f.PackEnlace != "") { B("COPIAR ENLACE DEL PACK", bx, y, 210, 30, () => Copiar(f.PackEnlace), 8.5); bx += 218; } B("HACER ARCHIVO PARA AMIGOS", bx, y, 240, 30, () => Hacer(async () => { Di("Haciendo el archivo…"); var r = await Task.Run(() => s.PackAmigos(McServidor.Prueba ? s.Dir : Util.Carpeta())); Di("Hecho: " + Path.GetFileName(r) + ". Se abre con la app de Modrinth o con Prism Launcher."); if (!McServidor.Prueba) Process.Start("explorer.exe", "/select," + Util.Arg(r)); }), 8.5); y += 38; }
            if (s.Estado == "encendido")
            {
                y += 6; T("AHORA MISMO", 6, y, 300, 20, 10, Color.White, true); y += 24; x_ = 6; foreach (var (n, o) in new[] { ("DE DÍA", "time set day"), ("DE NOCHE", "time set night"), ("BUEN TIEMPO", "weather clear"), ("LLUVIA", "weather rain"), ("NO PERDER COSAS AL MORIR", McWeb.Comparar(f.Mc, "1.21.11") >= 0 ? "gamerule keep_inventory true" : "gamerule keepInventory true") }) { var ord = o; int w = n.Length > 14 ? 220 : 124; B(n, x_, y, w, 28, () => { s.Manda(ord); Di("Hecho."); }, 8); x_ += w + 6; }
            }
        }
        static int x_;
        public static string Mensaje(McServidor s)
        {
            var f = s.F; var t = $"¡Entra en mi servidor de Minecraft!\n· Minecraft Java {f.Mc}" + (f.Tipo == "vanilla" || f.Paper ? "" : " con " + NombreTipo(f.Tipo)) + "\n"; if (f.PackEnlace != "") t += "· Instala este pack" + (f.PackVersion != "" ? " (versión " + f.PackVersion + ")" : "") + ": " + f.PackEnlace + "\n"; else if (f.ConMods) t += "· Necesitas los mismos mods: te paso un archivo para la app de Modrinth o Prism Launcher\n";
            if (f.Comparte == "radmin") t += "· Abre Radmin VPN y entra en mi red\n"; return t + "· Multijugador > Añadir servidor > " + s.DeAmigos;
        }

        // ---------- mods ----------
        static void VMods(McServidor s, int y)
        {
            var que = s.F.Paper ? "plugin" : "mod"; var c = Caja(buscado, "Busca un " + que + " (o mira los más bajados)", 6, y, 380, 80, null); c.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) _ = Buscar(c.Text); }; B("BUSCAR", 394, y, 90, 30, () => _ = Buscar(c.Text), 8.5); B("ABRIR CARPETA", 492, y, 130, 30, () => { Directory.CreateDirectory(s.CarpetaMods); Abrir(s.CarpetaMods); }, 8.5);
            var l = s.Puestos(); B("ACTUALIZAR TODOS", 630, y, 170, 30, () => Hacer(async () => { if (Parado(s)) { int n = await s.PonerAlDia(); s.Haciendo = ""; Di(n == 0 ? "Ya estaban al día." : n + " actualizados."); Construir(); } }), 8.5, false, !l.Any(m => m.Proyecto != "" && !m.DePack)); y += 40;
            T(l.Count == 0 ? "Aún no hay ninguno. Dale a PONER, o arrastra aquí tus archivos .jar." : "PUESTOS (" + l.Count + ")", 6, y, 700, 20, 10, l.Count == 0 ? Blanco : Color.White, l.Count > 0); y += 26;
            foreach (var m in verTodos || l.Count <= 8 ? l : l.Take(8).ToList())
            {
                var q = m; T(m.Nombre, 10, y + 4, 420, 20, 10, m.Apagado ? Color.FromArgb(120, 120, 120) : Color.White); T((m.VersionNombre != "" ? m.VersionNombre + " · " : "") + Util.Tam(m.Tam), 436, y + 5, 180, 18, 8.5, Gris); B(m.Apagado ? "ENCENDER" : "APAGAR", 622, y, 88, 26, () => { if (Parado(s)) { s.ApagarMod(q); Construir(); } }, 8);
                B(seguro == "mod" + m.Archivo ? "¿SEGURO?" : "QUITAR", 716, y, 88, 26, () => { if (Parado(s) && Seguro("mod" + q.Archivo)) { s.QuitarMod(q); Construir(); } }, 8); y += 30;
            }
            if (l.Count > 8) { B(verTodos ? "VER MENOS" : "VER LOS " + l.Count, 10, y, 140, 26, () => { verTodos = !verTodos; Construir(); }, 8.5); y += 32; }
            y += 8; T(buscado == "" ? "LOS MÁS BAJADOS PARA " + NombreTipo(s.F.Tipo).ToUpper() + " " + s.F.Mc : "RESULTADOS DE «" + buscado + "»", 6, y, 760, 20, 10, Color.White, true); y += 28;
            Lista_(y, h => s.Tiene(h.Id) ? ("✔ PUESTO", null, true) : ("PONER", () => Hacer(async () => { if (s.Haciendo != "") { Di("Espera a que acabe el de antes.", true); return; } try { var p = await s.Poner(h); s.Haciendo = ""; Di("Puesto: " + string.Join(", ", p) + (s.Vivo ? ". Apaga y enciende el servidor para que entre." : ".")); } finally { s.Haciendo = ""; Construir(); } }), false));
        }
        static bool verTodos;
        static bool Parado(McServidor s) { if (s.Haciendo != "") { Di("Espera a que acabe lo de antes.", true); return false; } if (!s.Vivo) return true; Di("Apaga antes el servidor.", true); return false; }

        // ---------- opciones ----------
        static void VOpciones(McServidor s, int y)
        {
            var f = s.F; void G_() { s.Guardar(); if (s.Vivo) Di("Guardado. Vale la próxima vez que lo enciendas."); } void N(string t, int yy) => T(t, 6, yy + 6, 150, 18, 9, Gris, true);
            void SiNo(string t, bool v, Action<bool> pon) { N(t, y); Fila(new[] { ("s", "SÍ"), ("n", "NO") }, v ? "s" : "n", 170, y, 70, x => { pon(x == "s"); G_(); }); y += 34; }
            N("NOMBRE", y); Caja(f.Nombre, "Nombre", 170, y, 330, 40, t => { if (t.Trim() != "") { f.Nombre = t.Trim(); s.Guardar(); } }); y += 36; N("MENSAJE EN LA LISTA", y); Caja(f.Mensaje, "Lo que ven al buscar el servidor", 170, y, 500, 59, t => { f.Mensaje = t; s.Guardar(); }); y += 40;
            N("MEMORIA", y); double pc = McServidor.RamPc / 1024; int xx = Fila(new[] { 2, 3, 4, 5, 6, 8, 10, 12, 16 }.Where(g => g <= Math.Max(2, pc * 0.6)).Select(g => ((g * 1024).ToString(), g + " GB")), f.Ram.ToString(), 170, y, 56, v => { f.Ram = int.Parse(v); G_(); }); y += 34;
            N("CUÁNTOS CABEN", y); Fila(new[] { 2, 5, 10, 20, 50 }.Select(g => (g.ToString(), g.ToString())), f.Gente.ToString(), 170, y, 56, v => { f.Gente = int.Parse(v); G_(); }); y += 34; N("HASTA DÓNDE SE VE", y); Fila(new[] { ("6", "POCO"), ("10", "NORMAL"), ("16", "LEJOS") }, f.Ver.ToString(), 170, y, 90, v => { f.Ver = int.Parse(v); G_(); }); y += 34;
            N("MODO", y); Fila(Modos, f.Modo, 170, y, 134, v => { f.Modo = v; G_(); if (s.Estado == "encendido") s.Manda("defaultgamemode " + v); }); y += 34; N("DIFICULTAD", y); Fila(Difs, f.Dificultad, 170, y, 100, v => { f.Dificultad = v; s.Guardar(); if (s.Estado == "encendido") { s.Manda("difficulty " + v); Di("Cambiado."); } }); y += 34;
            SiNo("SE PUEDEN PEGAR", f.Pvp, v => f.Pvp = v); SiNo("BLOQUES COMANDO", f.Comandos, v => f.Comandos = v); SiNo("COPIA AL APAGAR", f.CopiaSola, v => f.CopiaSola = v); y += 6;
            B("ABRIR SU CARPETA", 6, y, 170, 30, () => Abrir(s.Juego), 8.5); B(seguro == "borrar" ? "¿SEGURO? BORRA TAMBIÉN EL MUNDO Y SUS COPIAS" : "BORRAR ESTE SERVIDOR", 184, y, seguro == "borrar" ? 390 : 200, 30, () => { if (!Parado(s) || !Seguro("borrar")) return; Hacer(async () => { await s.Eliminar(); Ir("lista"); Di("Borrado."); }); }, 8.5);
        }

        // ---------- gente ----------
        static void VGente(McServidor s, int y)
        {
            var f = s.F; T("¿QUIÉN PUEDE ENTRAR?", 6, y + 5, 190, 20, 10, Color.White, true); Fila(new[] { ("n", "CUALQUIERA"), ("s", "SOLO INVITADOS") }, f.SoloInvitados ? "s" : "n", 200, y, 150, v => s.SoloInvitados(v == "s")); y += 40;
            TextBox c = null; Action mete = () => { var n = c.Text.Trim(); if (!McServidor.NombreBien(n)) { Di("Ese nombre no vale: es el de Minecraft, sin espacios.", true); return; } Di(""); s.Invitar(n, true); }; c = Caja("", "Nombre en Minecraft de tu amigo", 6, y, 300, 16, null, mete); B("INVITAR", 314, y, 100, 30, mete); y += 44;
            var todos = s.Dentro.Concat(f.Admins).Concat(f.Invitados).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); if (todos.Count == 0) { T("Aquí sale quien esté dentro, tus invitados y los admins.\nUn admin puede usar comandos (volar, dar cosas, echar a gente). Hazte admin a ti mismo invitándote.", 6, y, 780, 44, 10, Blanco); return; }
            foreach (var n in todos)
            {
                var q = n; bool den = s.Dentro.Contains(n, StringComparer.OrdinalIgnoreCase), inv = f.Invitados.Contains(n, StringComparer.OrdinalIgnoreCase), ad = s.EsAdmin(n); T(n, 10, y + 4, 200, 22, 11, Color.White, true); T((den ? "dentro ahora" : "fuera") + (inv ? " · en tu lista de invitados" : "") + (ad ? " · admin" : ""), 216, y + 6, 270, 18, 9, den ? Verde : Gris);
                B(ad ? "QUITAR ADMIN" : "HACER ADMIN", 492, y, 126, 28, () => s.Admin(q, !ad), 8); B(inv ? "NO INVITAR" : "INVITAR", 624, y, 104, 28, () => s.Invitar(q, !inv), 8); if (den) B("ECHAR", 734, y, 74, 28, () => s.Manda("kick " + q), 8); y += 34;
            }
        }

        // ---------- copias ----------
        static void VCopias(McServidor s, int y)
        {
            B("HACER UNA COPIA AHORA", 6, y, 220, 34, () => Hacer(async () => { await s.Copiar(false); Di("Copia hecha."); Construir(); }), 9, true); B("ABRIR CARPETA", 234, y, 140, 34, () => { Directory.CreateDirectory(s.Copias); Abrir(s.Copias); }, 8.5); y += 44;
            T("Hago una yo solo cada vez que apagas el servidor después de jugar, y guardo las 5 últimas. Las que haces tú no se borran.", 6, y, 800, 20, 9.5, Gris); y += 30; var l = s.LasCopias(); if (l.Count == 0) { T("Todavía no hay ninguna.", 6, y, 400, 22, 10.5, Blanco); return; }
            foreach (var r in l)
            {
                var q = r; var i = new FileInfo(r); T(i.LastWriteTime.ToString("d 'de' MMMM, HH:mm", new System.Globalization.CultureInfo("es-ES")), 10, y + 4, 240, 22, 10.5, Color.White, true); T((i.Name.StartsWith("sola ") ? "automática" : "hecha por ti") + " · " + Util.Tam(i.Length), 260, y + 6, 240, 18, 9, Gris);
                B(seguro == "vol" + r ? "¿SEGURO? OTRA VEZ" : "VOLVER A ESTA", 510, y, 170, 28, () => { if (Parado(s) && Seguro("vol" + q)) Hacer(async () => { await s.Volver(q); Di("Hecho. El mundo que tenías está guardado como otra copia."); Construir(); }); }, 8.5); B(seguro == "bor" + r ? "¿SEGURO?" : "BORRAR", 688, y, 110, 28, () => { if (Seguro("bor" + q)) { File.Delete(q); Construir(); } }, 8.5); y += 34;
            }
        }

        // ---------- consola ----------
        static TextBox consola; static int puestas;
        static void VConsola(McServidor s, int y)
        {
            consola = new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, BackColor = Color.Black, ForeColor = Color.FromArgb(210, 210, 210), Font = G.Fnt("Consolas", 8.5), Location = new Point(6, y), Size = new Size(ZW - 20, 450), WordWrap = true }; Mete(consola); puestas = 0; y += 458;
            TextBox c = null; Action va = () => { if (c.Text.Trim() == "") return; if (!s.Manda(c.Text)) Di("El servidor está apagado.", true); c.Text = ""; }; c = Caja("", "Una orden para el servidor (por ejemplo: time set day)", 6, y, 560, 250, null, va); B("ENVIAR", 574, y, 100, 30, va); B("COPIAR TODO", 682, y, 130, 30, () => { string t; lock (s.Lineas) t = string.Join("\r\n", s.Lineas); if (t != "") Copiar(t); }, 8.5);
        }
        static void Consola_(bool entera = false)
        {
            if (consola == null || consola.IsDisposed || Este == null) return; lock (Este.Lineas) { if (entera || puestas > Este.Lineas.Count) { consola.Text = string.Join("\r\n", Este.Lineas) + (Este.Lineas.Count > 0 ? "\r\n" : "Aquí sale todo lo que dice el servidor cuando está encendido."); consola.SelectionStart = consola.TextLength; consola.ScrollToCaret(); } else if (puestas < Este.Lineas.Count) consola.AppendText(string.Join("\r\n", Este.Lineas.Skip(puestas)) + "\r\n"); puestas = Este.Lineas.Count; }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        // ================= playit.gg =================
        public static class Playit
        {
            const string Url = "https://github.com/playit-cloud/playit-agent/releases/download/v2.1.1/playit-windows-x86_64-signed.exe", Sha = "73839708c9d901dadc34689926cdefb5a32b7d4520110d37b037680eee5c94fc"; public const int Mb = 7;
            static string Exe => Path.Combine(McServidor.Base, "playit", "playit.exe"); public static bool Hay => File.Exists(Exe); static Process p;
            public static Task Bajar() => McWeb.Archivo(Url, Exe, "sha256", Sha, null, CancellationToken.None);
            /// en su propia ventana (ahí enseña el enlace para la cuenta). escondida = minimizada, al encender el servidor. Se cierra al salir de c00lgui
            public static void Abrir(bool escondida) { if (McServidor.Prueba) return; try { if (p != null && !p.HasExited) return; } catch { } p = Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = true, WindowStyle = escondida ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal, WorkingDirectory = Path.GetDirectoryName(Exe) }); if (p != null) Cerebro.Job(p); }
        }
    }
}
