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
    public static partial class Minecraft
    {
        const int PW = 1000, PH = 680, ZW = PW - 24; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel zona;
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
                saliendo = false; var f = VentanaHerr.Nueva("Servidor de Minecraft", PW, PH, Pintar, () => saliendo); zona = VentanaHerr.Zona(12, 54, ZW, PH - 54 - 38); f.Controls.Add(zona); lado = new System.Windows.Forms.Panel { Location = new Point(12, 54), Size = new Size(LW, PH - 92), BackColor = Tema.F, Visible = false }; G.DobleBuffer(lado); f.Controls.Add(lado); McCaras.Llega -= Repinta; McCaras.Llega += Repinta;
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; zona = null; lado = null; consola = null; } }; VentanaHerr.Soltable(f, Soltado); Ventana = f; VentanaHerr.Colocar(f); McServidor.Cambia -= Al_; McServidor.Cambia += Al_;
            }
            if (Este != null && !McServidor.Todos.Contains(Este)) Ir("lista"); else Construir();
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Pulso();
        }
        static void Repinta() { foreach (var c in vivos.ToArray()) if (!c.IsDisposed) c.Invalidate(); if (mTab != null && !mTab.IsDisposed) mTab.Invalidate(); }
        public static void CerrarTodo()
        {
            YaGuarda(); pulso?.Dispose(); pulso = null;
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
        public static void Ir(string v, McServidor s = null, string p = "inicio") { YaGuarda(); vista = v; Este = v == "servidor" ? s ?? Este : null; pest = p; aviso = ""; mal = false; hallados = null; buscado = ""; seguro = ""; buscando = v == "servidor" && p == "mods" || v == "packs"; Construir(); if (v == "servidor" && p == "mods" || v == "packs") _ = Buscar(""); if (v == "nuevo" && versiones == null) _ = Versiones(); }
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
        static string Clave() => vista != "servidor" || Este == null ? vista + string.Join(",", McServidor.Todos.Select(s => s.F.Id + s.Estado + s.Dentro.Count)) : pest == "inicio" ? Este.Estado + Este.Error + Este.Puerto + (Este.Haciendo != "") : pest == "diver" ? Este.Estado + string.Join(",", Este.Dentro) : pest == "gente" ? Este.Estado + string.Join(",", Este.Dentro) + "|" + string.Join(",", Este.F.Invitados) + "|" + string.Join(",", Este.F.Admins) + Este.F.SoloInvitados : pest + Este.Estado + (Este.Haciendo != "");
        static void Al_(McServidor s) { if (Ventana == null || Ventana.IsDisposed) return; if (vista == "nuevo" || vista == "packs") return; if (Clave() != clave) Construir(); else Ventana.Invalidate(new Rectangle(0, G.Z(PH - 32), Ventana.Width, G.Z(32))); if (vista == "servidor" && s == Este) { if (pest == "consola") Consola_(); else if (pest == "inicio") Repinta(); } }

        static void Mete(Control c) => ((Control)carta ?? zona).Controls.Add(c);
        static Label T(string t, int x, int y, int w, int h, double tam, Color c, bool negrita = false) { var l = VentanaHerr.Texto(t, x, y, w, h, tam, c, negrita ? FontStyle.Bold : FontStyle.Regular); if (carta != null) l.BackColor = carta.BackColor; Mete(l); return l; }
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
            if (Ventana == null || zona == null || zona.IsDisposed) return; clave = Clave(); int baja = -zona.AutoScrollPosition.Y; bool panel = vista == "servidor" && Este != null; carta = null;
            // lo que se estaba escribiendo (cajas con nombre «~…») se queda si se rehace la misma página
            var escrito = vista + pest == donde ? Cajas(zona).Where(t => t.Name.StartsWith("~")).Select(t => (t.Name, t.Text, t.Focused, t.SelectionStart)).ToList() : new List<(string, string, bool, int)>();
            zona.SuspendLayout(); VentanaHerr.Vaciar(zona); vivos.Clear(); consola = null; orden = null; pistas = mTab = mLista = null; int zx = panel ? 12 + LW + 12 : 12; zona.Bounds = new Rectangle(G.Z(zx), G.Z(54), G.Z(PW - 12 - zx), G.Z(PH - 92)); Lado();
            try { if (vista == "nuevo") VNuevo(); else if (vista == "packs") VPacks(); else if (vista == "servidor" && Este != null) VServidor(); else VLista(); }
            catch (Exception ex) { App.Log("minecraft construir", ex); }
            carta = null; VentanaHerr.EscalarNuevos(zona); zona.ResumeLayout(); foreach (var (n, t, fo, se) in escrito) { var c = Cajas(zona).FirstOrDefault(q => q.Name == n); if (c == null) continue; if (t != "") c.Text = t; if (fo) { c.Focus(); c.SelectionStart = Math.Min(se, c.TextLength); } } if (baja > 0 && vista + pest == donde) zona.AutoScrollPosition = new Point(0, baja); donde = vista + pest; try { Tema.Transparentar(); } catch { } if (pest == "consola" && vista == "servidor") Consola_(true); Ventana.Invalidate();
        }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        static int AN => vista == "servidor" ? CW : ZW - 24;   // el ancho que hay para poner cosas
        static string donde = ""; static IEnumerable<TextBox> Cajas(Control c) => c.Controls.Cast<Control>().SelectMany(x => x is TextBox t ? new[] { t } : Cajas(x));

        // ================= mis servidores =================
        static void VLista()
        {
            B("+ NUEVO SERVIDOR", 4, 4, 190, 34, Empieza, 9.5, true); B("+ DESDE UN PACK DE MODS", 202, 4, 220, 34, () => Ir("packs"), 9.5); int y = 54;
            if (McServidor.Todos.Count == 0) { T("Monta un servidor en tu propio PC, sin colas ni anuncios.", 6, y + 6, 800, 24, 12, Color.White, true); T("1.  Pulsa NUEVO SERVIDOR y elige la versión y si quieres mods.\n2.  Yo bajo todo lo que hace falta, Java incluido.\n3.  Pulsa ENCENDER, copia la dirección y pásasela a tus amigos.\n\nHace falta Minecraft Java, el de PC. Con el de móvil o consola no se puede entrar.", 6, y + 42, 800, 130, 10.5, Blanco); return; }
            foreach (var s in McServidor.Todos)
            {
                var q = s; Carta(4, y, PW - 60, 78); Pinta(2, 2, 560, 74, g => { var (c, t) = Luz(q); PintaIcono(g, q, 10, 9, 56); Escribe(g, q.F.Nombre, 13, Color.White, 80, 9, 470, FontStyle.Bold); Escribe(g, Resumen(q), 9.5, Gris, 80, 32, 470); using (var b = new SolidBrush(c)) g.FillEllipse(b, 81, 55, 8, 8); Escribe(g, t + (q.Estado == "encendido" ? " · " + Gente(q) + " · " + q.Lleva : ""), 9, c, 95, 51, 450, FontStyle.Bold); }, () => Ir("servidor", q), true);
                B(s.Vivo ? "APAGAR" : "ENCENDER", PW - 60 - 268, 20, 128, 38, () => { if (q.Vivo) q.Apagar(); else { Ir("servidor", q); Enciende(); } }, 9.5, !s.Vivo, s.Estado == "parando"); B("ABRIR", PW - 60 - 134, 20, 120, 38, () => Ir("servidor", q), 9.5); Fuera_(); y += 86;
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
            if (vista == "servidor" && Este != null && Regex.IsMatch(a[0], @"\.(png|jpe?g|bmp|gif)$", RegexOptions.IgnoreCase)) { Este.PonerIcono(a[0]); if (pest != "aspecto") Ir("servidor", Este, "aspecto"); Puesto(Este); return; }
            if (vista == "nuevo" && McServidor.EsMundo(a[0])) { PonMundo(a[0]); return; } Di("Aquí puedes soltar mods (.jar), packs (.mrpack) o un mundo, y en tu servidor, una foto para el icono.", true);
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
                Mete(new Cuadro(h) { Location = new Point(4, y), Size = new Size(48, 48) }); T(h.Nombre, 62, y, AN - 340, 20, 10.5, Color.White, true); T((h.Bajadas >= 1000000 ? (h.Bajadas / 1e6).ToString("0.#") + " M" : h.Bajadas >= 1000 ? h.Bajadas / 1000 + " mil" : h.Bajadas.ToString()) + " descargas", AN - 270, y + 2, 110, 18, 8.5, Gris); T(h.Que, 62, y + 21, AN - 230, 30, 8.5, Blanco);
                var (t, a, ya) = bot(h); B(t, AN - 150, y + 8, 108, 32, ya ? null : a, 8.5, !ya, ya); var slug = h.Slug; B("?", AN - 36, y + 8, 34, 32, () => Abrir("https://modrinth.com/project/" + slug), 9); y += 60;
            }
            T("Los datos salen de Modrinth.", 6, y, 500, 20, 8.5, Gris); return y + 24;
        }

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
