// =====================================================================
//  VENTANA DE AJUSTES (rehecha el 22/12/2026): secciones a la izquierda y, a la derecha, los mandos de la elegida (Mandos.cs).
//  Cada ajuste se guarda y se nota al momento. Añadir uno = una línea en su sección (Casilla / Barra / Elegir): el campo de Ajustes.cs,
//  el texto, la explicación y qué hacer al cambiar. Eso ya lo mete en "volver a como venía" y lo pone al día si cambia en otro sitio.
//  También están aquí los ayudantes de las ventanitas de esta zona (Boton, Texto, Nueva, Vestir, Centrar) y "abrir al encender".
//  Las otras ventanas: Descargas.cs, Vault.cs, EditorBotones.cs, Tutorial.cs.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VAj;           // la ventana abierta ($script:vAj)
        static readonly Color Amarillo = G.C(255, 200, 90), Verde = G.C(120, 220, 130), Rojo = G.C(255, 120, 110);

        // ---------- secciones ----------
        const int AjW = 620, NavW = 142, PagX = 166, PagW = 440, PagH = 402, NavP = 31;
        static readonly (string clave, string nombre, Action hacer)[] Secciones =
        {
            ("panel", "Panel", PagPanel), ("personaje", "Personaje", PagPersonaje), ("sonido", "Sonido", PagSonido), ("barra", "Barra de tareas", PagBarra),
            ("voz", "Voz y YouTube", PagVoz), ("luces", "Luces", PagLuces), ("discord", "Discord", PagDiscord), ("teclas", "Teclas", PagTeclas), ("inicio", "Abrir y cerrar", PagInicio), ("descargas", "Descargas", PagDescargas), ("gasta", "Qué gasta", PagGasta), ("copia", "Copia de lo tuyo", PagCopia), ("ayuda", "Ayuda", PagAyuda),
        };
        static readonly Dictionary<string, System.Windows.Forms.Panel> paginas = new Dictionary<string, System.Windows.Forms.Panel>();
        static readonly Dictionary<string, Button> nav = new Dictionary<string, Button>();
        static readonly List<Action> releer = new List<Action>(), deSerie = new List<Action>();
        static string seccion = "panel";
        static System.Windows.Forms.Panel pag; static int ajY;
        static Label ajAviso; static int ajAvisoHasta; static Timer ajReloj;
        /// la sección que se ve (y para las pruebas)
        public static string Seccion => seccion;

        public static void Mostrar() => Mostrar(null);
        public static void Mostrar(string cual)
        {
            if (VAj != null && !VAj.IsDisposed) { if (cual != null) IrA(cual); VentanaHerr.AlaVista(VAj); VAj.Activate(); return; }
            var p = App.Panel;
            var f = new Form { Text = "Ajustes", FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false };
            f.BackColor = Tema.Subir(Tema.F, 26); f.ForeColor = G.C(236, 236, 242); f.Font = G.Fnt("Segoe UI", 9);
            f.Owner = p; f.TopMost = App.Aj.Encima;
            f.ClientSize = new Size(AjW, PagH + 62);
            paginas.Clear(); nav.Clear(); releer.Clear(); deSerie.Clear(); indice.Clear(); PonerBuscador(f);
            int ny = 48;
            foreach (var (clave, nombre, hacer) in Secciones)
            {
                var cl = clave; haciendo = clave;
                var b = HBoton.Nuevo(nombre, 12, ny, NavW, 27, () => { CajaBusca.Text = ""; IrA(cl); }, 9); b.TabStop = true; ny += NavP;
                nav[clave] = b; f.Controls.Add(b);
                pag = new System.Windows.Forms.Panel { Location = new Point(PagX, 12), Size = new Size(PagW, PagH), BackColor = Tema.ConMarco ? Tema.F : Tema.Subir(Tema.F, 10), Visible = false };
                paginas[clave] = pag; f.Controls.Add(pag); ajY = 12;
                Titulo(nombre); Apuntar(nombre, "", null); hacer();
            }
            ajAviso = new Label { Location = new Point(PagX, PagH + 22), Size = new Size(PagW - 110, 30), ForeColor = Amarillo, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            var cerrar = HBoton.Nuevo("Cerrar", AjW - 14 - 100, PagH + 20, 100, 32, () => VAj.Close()); cerrar.TabStop = true;
            f.Controls.AddRange(new Control[] { ajAviso, cerrar });
            Vestir(f, "Ajustes");
            G.Escalar(f);
            // al lado del panel, donde quepa
            var wa = Screen.FromControl(p).WorkingArea;
            int alto = f.Height + (int)(CabA * App.K);   // Vestir la alarga al abrirse
            int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : p.Left - f.Width - 8 >= wa.Left || p.Right < wa.Left ? p.Left - f.Width - 8 : Math.Max(wa.Left, wa.Right - f.Width);
            f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - alto)));
            VAj = f;
            // lo que se cambie en otro sitio (el icono del reloj, el Browser, la voz...) se ve aquí solo
            ajReloj?.Dispose(); ajReloj = new Timer { Interval = 1000 }; string conSkin = p.SkinNombre;
            ajReloj.Tick += (s, e) => Seguro(() =>
            {
                // otra skin con Ajustes abierto: se rehace con sus colores, en el mismo sitio (como el Vault)
                if (App.Panel != null && App.Panel.SkinNombre != conSkin && !App.Panel.Ocupado && !App.Panel.IntroActiva && (VTec == null || VTec.IsDisposed)) { ajReloj.Stop(); Rehacer(); return; }
                foreach (var r in releer) r(); if (ajAviso.Text != "" && unchecked(App.Ahora - ajAvisoHasta) > 0) ajAviso.Text = "";
            });
            f.FormClosed += (s, e) => { if (VAj == f) { VAj = null; ajReloj?.Stop(); } };
            IrA(cual ?? seccion);
            f.Show(); ajReloj.Start();
        }
        public static void IrA(string cual)
        {
            if (!paginas.ContainsKey(cual)) cual = "panel";
            seccion = cual; foreach (var r in releer) r(); if (pagBusca != null) pagBusca.Visible = false;
            foreach (var kv in paginas) kv.Value.Visible = kv.Key == cual;
            foreach (var kv in nav) HBoton.Marcar(kv.Value, kv.Key == cual);
        }
        public static void CerrarAjustes() { if (VAj != null && !VAj.IsDisposed) VAj.Close(); }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("ajustes", ex); } }
        static void AvisoAj(string t) { if (ajAviso == null || ajAviso.IsDisposed) return; ajAviso.Text = t; ajAvisoHasta = App.Ahora + 6000; }

        // ---------- lo que hay en cada sección ----------
        static readonly double[] Tamanos = { 1.0, 1.2, 1.5, 1.8 };
        static void PagPanel()
        {
            Elegir("Tamaño", "Tamano", new[] { "Pequeño", "Normal", "Grande", "Enorme" }, Tamanos.Cast<object>().ToArray(), CambiarTamano);
            Elegir("Aspecto del panel", "PanelAspecto", new[] { "Nuevo", "OG (el de antes)" }, new object[] { "nuevo", "og" }, CambiarAspecto);
            Barra("Opacidad", "Opacidad", 40, 100, "Menos = más transparente");
            Elegir("Orden de los botones", "OrdenBotones", new[] { "A mano", "Los más usados primero" }, new object[] { "mano", "uso" }, () =>
            {
                if (!App.Panel.ModoSkins && !App.Panel.Ocupado) { App.Panel.Pagina = 0; App.Panel.MostrarPagina(); }
            });
            Elegir("Botones que se ven", "PanelBotones", new[] { "Lo básico y lo que uso", "Todos" }, new object[] { "basico", "todos" }, () =>
            {
                if (!App.Panel.ModoSkins && !App.Panel.Ocupado) { App.Panel.Pagina = 0; App.Panel.MostrarPagina(); }
            });
            Botones2(("Editar botones...", () => MostrarEditorBotones()));
        }
        static void PagPersonaje()
        {
            Elegir("Frases que dice solo", "Charla", new[] { "Muchas", "Normal", "Pocas", "Nunca" }, new object[] { "mucha", "normal", "poca", "nunca" });
            Casilla("Discusiones con invitados", "Invitados", "A veces viene otro personaje a charlar");
            Casilla("Intros al cambiar de skin", "Intros", "La animación de entrada de cada personaje");
            Casilla("Avisarme cuando regalen un juego", "JuegosAviso", "Epic, Steam y GOG. Lo dice el personaje, con un botón para cogerlo");
            Casilla("Guardar las charlas", "CharlaGuardar", "Lo que hablas con SeaDrive y c00lgui, en un documento. No sale de tu PC", () => Apuntes.Poner(App.Aj.CharlaGuardar));
            Casilla("Modo seguro (epilepsia)", "Epilepsia", "Sin destellos ni temblores. También quita las intros");
            BVault = Botones2((TextoVault, () => MostrarVault()), ("Elegir skin con fotos", () => { VAj.Close(); PrimeraSkin.Mostrar(() => { }); }))[0]; Botones2(("Haz tu propia skin", MiSkin.Mostrar));
        }
        static void PagSonido()
        {
            Casilla("Sonido activado", "Sonido", "Los sonidos y la música de los personajes");
            Barra("Volumen", "Volumen", 0, 100, "Solo de los personajes");
            Casilla("Sonidos que salen solos", "SonidosAzar", "Sin esto, solo suena lo que haces tú");
            // no es un ajuste guardado: dura un rato (lo mismo que en el icono del reloj)
            var o = Poner(new Opciones("No molestar: ni habla solo ni hace ruido", new[] { "Apagado", "1 hora", "2 horas", "Sin límite" }, PagW - 32), 58); Apuntar("No molestar", "silencio callar", o);
            Action leer = () => o.Poner(!NoMolestar.Activo ? 0 : NoMolestar.SinFin ? 3 : o.Elegido == 2 ? 2 : 1);
            o.Cambia += (s, e) => Seguro(() =>
            {
                if (o.Elegido == 0) NoMolestar.Quitar(); else NoMolestar.Poner(new[] { 0, 60, 120, 0 }[o.Elegido]);
                AvisoAj(NoMolestar.Activo ? "No molestar " + NoMolestar.Hasta + "." : "Ya puede hablar.");
            });
            leer(); releer.Add(leer); deSerie.Add(() => o.Elegido = 0);
            Elegir("Silencio por la noche (hasta las 8)", "SilencioNoche", new[] { "No", "Desde las 22", "Desde las 23", "Desde las 24" }, new object[] { 0, 22, 23, 24 }, () => NoMolestar.Revisar());
            Titulo("Tu micro"); var bm = MiMicro.Boton(16, ajY, 288, 32); bm.TabStop = true; pag.Controls.Add(bm); Apuntar("Elegir el micro", "micrófono cascos auriculares hablar", bm);
            var pr = new MiMicro.Prueba { Size = new Size(PagW - 32, 46), Location = new Point(16, ajY + 40) }; pag.Controls.Add(pr); Button bp = null; bp = HBoton.Nuevo("PROBAR", 312, ajY, 112, 32, () => pr.Poner(!pr.Va)); pag.Controls.Add(bp); pr.Cambia += () => { if (!bp.IsDisposed) { bp.Text = pr.Va ? "PARAR" : "PROBAR"; HBoton.Marcar(bp, pr.Va); } }; ajY += 90; deSerie.Add(() => MiMicro.Poner(""));
        }
        static void PagBarra()
        {
            var quien = App.OrdenSkins.Where(Sentado.TieneSkin).ToList(); var sk = App.Panel.SkinNombre;
            Nota(Sentado.TieneSkin(sk) ? "El personaje se pone de pie encima de la barra de Windows. Puedes cogerlo y lanzarlo."
                : $"{sk} todavía no tiene personaje para la barra. De momento: {string.Join(" y ", quien)}.", 34);
            Elegir("¿Cuándo sale?", "Sentado", new[] { "Al esconder el panel", "Siempre", "Nunca" }, new object[] { "escondido", "siempre", "nunca" }, Sentado.Actualizar);
            Elegir("Su tamaño", "SentadoTam", new[] { "Pequeño", "Normal", "Grande" }, new object[] { 0.7, 1.0, 1.4 }, () => Sentado.PonerTam(App.Aj.SentadoTam));
            if (Screen.AllScreens.Length > 1) Elegir("Con varias pantallas, avisos y personaje", "PantallaAvisos", new[] { "Donde no juego", "La principal", "La otra" }, new object[] { "auto", "principal", "otra" }, Sentado.Actualizar);
            Casilla("Asomar la cabeza si una ventana ocupa su sitio", "SentadoAsoma", "Sin esto, se esconde del todo", () => Sentado.PonerAsoma(App.Aj.SentadoAsoma));
            Casilla("Esconderse si acerco el ratón", "SentadoHuye", "Solo cuando está asomado. Así cuesta más cogerlo");
            Casilla("Salir también encima de los juegos", "SentadoJuegos", "En los vídeos a pantalla completa no sale nunca", Sentado.Actualizar);
        }
        static void PagVoz()
        {
            Casilla($"Dar órdenes de voz con {Voz.Tecla}", "VozTecla", "Pulsa, espera el «te escucho» y habla", () => { if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_PRUEBA"))) Voz.PonerTecla(App.Aj.VozTecla); });
            Casilla("Escuchar siempre («oye cool...»)", "VozMagica", "El micro se queda encendido. Solo hace caso si dices «oye cool»", () => Voz.Siempre(App.Aj.VozMagica));
            Botones2(("Micrófono y lista de órdenes...", VozVentana.Mostrar));
            Casilla("El botón YouTube abre el Browser integrado", "YtPanel", "Sin anuncios. Sin esto, abre tu navegador de siempre");
            Casilla("Usar también uBlock en el Browser", "YtUblock", "La protección principal contra los anuncios", () => YouTube.PonerUblock(App.Aj.YtUblock));
            Casilla("Vídeo ligero, para PCs viejos o portátiles", "YtH264", "El PC trabaja menos. Máximo 1080p", () => YouTube.PonerLigero(App.Aj.YtH264));
            Casilla("Pausar el vídeo al minimizar el Browser", "YtPausar", "Sin esto, sigue sonando");
        }
        // luces LED (Nucleo\Luces.cs): el color, los aparatos encontrados y el teclado que solo se enciende y se apaga
        static void PagDiscord()
        {
            Casilla("Salir en mi perfil de Discord", "PerfilActivo", "«" + PerfilDiscord.Frase + "» mientras esté abierto", () => PerfilDiscord.Aplicar());
            Casilla("Enseñar la canción que suena", "PerfilMusica", "«Escuchando...» con lo de Música. Lo ve cualquiera que vea tu perfil", () => PerfilDiscord.Aplicar());
            Casilla("Botón para bajarse c00lgui", "PerfilBoton", "Sale en tu perfil y lleva a la página de descarga (GitHub)", () => PerfilDiscord.Aplicar());
            var est = Poner(new Label { Size = new Size(PagW - 32, 20), ForeColor = Amarillo, UseMnemonic = false, AutoEllipsis = true, Tag = "perfil" }, 24);
            Action leer = () => est.Text = PerfilDiscord.EnCristiano();
            Botones2(("Abrir la web de Discord", () => { if (PerfilDiscord.DeVerdad) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(PerfilDiscord.Web) { UseShellExecute = true }); }),
                ("Pegar el número", () => { AvisoAj(PerfilDiscord.PegarNumero(Clipboard.ContainsText() ? Clipboard.GetText() : "")); leer(); }));
            Nota("Cómo se hace (gratis y solo una vez):\n1. Abre la web y entra con tu cuenta de Discord.\n2. Pulsa New Application y ponle de nombre c00lgui: es lo que leerán.\n3. Copia el Application ID (en General Information) y pégalo aquí.\nNo copies nunca el Token ni el Secret: no hacen falta y son secretos.\nSi dice Conectado y no sale: en Discord, Ajustes > Privacidad de actividad, deja que se comparta.", 142);
            leer(); releer.Add(leer);
        }
        static void PagLuces()
        {
            Casilla("Cambiar las luces LED", "LucesActivo", "Ratón, teclado y componentes. Al quitarlo, van solas otra vez", () => Luces.Aplicar());
            Elegir("Color", "LucesModo", new[] { "El de la skin", "Uno fijo", "Arcoíris" }, new object[] { "skin", "fijo", "arco" }, () => Luces.Aplicar());
            var cs = Luces.Colores; int w = 34; var bolas = new List<(Button b, string h)>();
            for (int i = 0; i < cs.Length; i++)
            {
                var c = cs[i]; var h = Luces.Hexa(c.color);
                var b = new Button { Location = new Point(16 + i * (w + 7), ajY), Size = new Size(w, 24), FlatStyle = FlatStyle.Flat, BackColor = c.color, Cursor = Cursors.Hand, AccessibleName = c.nombre, Tag = "luz " + c.nombre };
                b.FlatAppearance.MouseOverBackColor = b.FlatAppearance.MouseDownBackColor = c.color; b.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 100);
                b.Click += (s, e) => Seguro(() => { App.Aj.LucesModo = "fijo"; App.Aj.LucesColor = h; App.Aj.Guardar(); Luces.Aplicar(); AvisoAj((c.nombre == "negro" ? "Luces apagadas" : "Color: " + c.nombre) + (App.Aj.LucesActivo ? "." : ". Activa las luces, arriba, para verlo.")); foreach (var r in releer) r(); });
                pag.Controls.Add(b); bolas.Add((b, h));
            }
            ajY += 32; var estado = Poner(new Label { Size = new Size(PagW - 32, 20), ForeColor = Mando.Gris, UseMnemonic = false, AutoEllipsis = true }, 22);
            var caja = Poner(new System.Windows.Forms.Panel { Size = new Size(PagW - 32, 84), AutoScroll = true, BackColor = pag.BackColor, Tag = "aparatos" }, 88);
            Casilla("Que reaccionen a lo que pasa", "LucesReacciona", "Un color, un momento: clip guardado, descarga lista, juego gratis");
            Botones2(("Buscar otra vez", () => { Luces.BuscarOtraVez(); AvisoAj("Buscando..."); }), ("¿Falta algo?", MostrarTeclado));
            List<Luces.Luz> vista = null;
            Action leer = () =>
            {
                foreach (var (b, h) in bolas) b.FlatAppearance.BorderSize = App.Aj.LucesModo == "fijo" && App.Aj.LucesColor == h ? 3 : 1;
                foreach (var (b, h) in bolas) b.FlatAppearance.BorderColor = b.FlatAppearance.BorderSize == 3 ? h == "FFFFFF" ? Color.FromArgb(120, 120, 130) : Color.White : Color.FromArgb(90, 90, 100);
                if (seccion != "luces") return; if (!Luces.Buscado && !Luces.Buscando) Luces.BuscarOtraVez();
                var l = Luces.Lista; estado.Text = Luces.Buscando ? "Buscando aparatos con luces..." : l.Count == 0 ? App.Aj.LucesTecla ? "Tu teclado: la luz se enciende y se apaga (sin colores)." : "No he encontrado ninguno que sepa manejar." : "Lo que he encontrado:";
                if (Luces.Buscando || l == vista) { foreach (Control c in caja.Controls) if (c is Interruptor it && c.Tag is Luces.Luz x && it.Checked != Luces.Usa(x)) it.Checked = Luces.Usa(x); return; }
                vista = l; foreach (var c in caja.Controls.Cast<Control>().ToList()) c.Dispose(); int y = 0; float K = caja.Width / (float)(PagW - 32);
                foreach (var x in l)
                {
                    var it = new Interruptor { Text = x.Nombre, Tag = x, Checked = Luces.Usa(x), Explica = (x.Tipo != "" ? char.ToUpper(x.Tipo[0]) + x.Tipo.Substring(1) : "Aparato") + (x.Via == "directo" || x.Via == "prueba" ? "" : ", por " + x.Via) + (x.Delicada ? ". Delicado: solo si quieres" : ""), Location = new Point(0, (int)(y * K)), Size = new Size((int)((PagW - 54) * K), (int)(38 * K)) };
                    it.CheckedChanged += (s, e) => Seguro(() => { if (it.Checked != Luces.Usa(x)) Luces.Usar(x, it.Checked); }); caja.Controls.Add(it); y += 40;
                }
            };
            leer(); releer.Add(leer); deSerie.Add(() => { App.Aj.LucesNo = App.Aj.LucesSi = ""; App.Aj.LucesTecla = false; App.Aj.LucesColor = "FF0000"; App.Aj.Guardar(); Luces.Aplicar(); });
        }
        /// lo que no sale solo: el teclado de Bloq Despl (con prueba), lo de Corsair y lo demás
        public static Form VTec;
        static void MostrarTeclado()
        {
            if (VTec != null && !VTec.IsDisposed) { VentanaHerr.AlaVista(VTec); VTec.Activate(); return; }
            var f = Nueva("¿Falta algo?", 440, 400); f.Owner = VAj; VTec = f;
            var gris = Mando.Gris; var hoja = new System.Windows.Forms.Panel { Location = new Point(12, 6), Size = new Size(416, 336), BackColor = Tema.ConMarco ? Tema.F : Tema.Subir(Tema.F, 10) };
            void T(string t, int y, int h, bool titulo = false) => hoja.Controls.Add(new Label { Text = t, Location = new Point(10, y - 6), Size = new Size(398, h), ForeColor = titulo ? Color.White : gris, Font = G.Fnt("Segoe UI", titulo ? 10 : 9, titulo ? FontStyle.Bold : FontStyle.Regular), UseMnemonic = false });
            T("1. Mi teclado no sale", 12, 22, true);
            T("En muchos teclados baratos los colores son fijos, y la luz se maneja con la tecla Bloq Despl (Scroll Lock). Pulsa PROBAR y míralo: la cambio cuatro veces, despacio.", 36, 50);
            var res = new Label { Location = new Point(10, 128), Size = new Size(398, 22), ForeColor = Amarillo, UseMnemonic = false };
            Button bp = null, bs = null, bn = null; Timer r = null; bool antes = false; int paso = 0;
            bp = HBoton.Nuevo("PROBAR", 10, 86, 120, 32, () =>
            {
                if (r != null) return; antes = Luces.BloqPuesto; paso = 0; bs.Visible = bn.Visible = false; r = new Timer { Interval = 1500 }; Action uno = () => { Luces.BloqPuesto = paso % 2 == 0 ? !antes : antes; res.Text = "Mira el teclado... " + (paso + 1) + " de 4"; paso++; };
                r.Tick += (s, e) => Seguro(() => { if (paso < 4) { uno(); return; } r.Dispose(); r = null; res.Text = "¿Ha cambiado la luz del teclado?"; bs.Visible = bn.Visible = true; }); uno(); r.Start();
            }, 10);
            bs = HBoton.Nuevo("SÍ, CAMBIA", 142, 86, 120, 32, () => { App.Aj.LucesTecla = true; App.Aj.LucesActivo = true; App.Aj.Guardar(); Luces.Aplicar(true); res.Text = "Hecho: se enciende con las luces, y se apaga con el negro."; bs.Visible = bn.Visible = false; }, 10);
            bn = HBoton.Nuevo("NO", 274, 86, 80, 32, () => { App.Aj.LucesTecla = false; App.Aj.Guardar(); Luces.Aplicar(); res.Text = "Entonces ese teclado no se maneja así. Mira el punto 3."; bs.Visible = bn.Visible = false; }, 10); bs.Visible = bn.Visible = false;
            hoja.Controls.AddRange(new Control[] { bp, bs, bn, res }); f.Controls.Add(hoja);
            T("2. RAM, ventiladores y todo lo de Corsair", 162, 22, true);
            T("Instala iCUE (el programa de Corsair) y déjalo abierto: lo suyo sale aquí solo a los pocos segundos.", 186, 34);
            T("3. Otras marcas (Razer, Logitech, HyperX, Redragon...)", 228, 22, true);
            T(LucesMotor.Hay ? "Ya tienes puesta la extensión «Luces de más marcas». Si tu teclado, ratón o cascos no salen en la lista, es que tampoco los conoce." : "Baja la extensión «Luces de más marcas»: reconoce unos 600 teclados, ratones y cascos. Va sola, sin abrir ninguna ventana.", 252, 34);
            T("La placa base y la gráfica no las toca, por seguridad. El programa OpenRGB entero sí, pero cambia luces de la placa nada más abrirse, y con alguna placa MSI ha dado problemas.", 290, 50);
            f.Controls.Add(HBoton.Nuevo("Web de iCUE", 12, 352, 120, 32, () => { if (Luces.DeVerdad) System.Diagnostics.Process.Start("https://www.corsair.com/icue"); }, 9));
            f.Controls.Add(HBoton.Nuevo(LucesMotor.Hay ? "Descargas" : "Bajar extensión", 140, 352, 140, 32, () => { MostrarDescargas(); if (!LucesMotor.Hay) Extensiones.Instalar(Extensiones.De("luces")); f.Close(); }, 9));
            f.Controls.Add(HBoton.Nuevo("Cerrar", 328, 352, 100, 32, () => f.Close()));
            f.FormClosed += (s, e) => { if (r != null) { r.Dispose(); r = null; Luces.BloqPuesto = antes; } VTec = null; };
            G.Escalar(f); Centrar(f, VAj); f.Show();
        }
        static void PagInicio()
        {
            Casilla("Siempre encima de las demás ventanas", "Encima", "El panel no se queda detrás de nada");
            Casilla("Recordar dónde dejé la ventana", "Posicion", "La próxima vez se abre en el mismo sitio");
            Elegir("Al abrir, ponerse esta skin", "SkinAlAbrir", new[] { "La última", "Una al azar", "Una distinta cada día" }, new object[] { "ultima", "azar", "dia" });
            Interruptor ini = null;
            ini = Casilla("Abrir al encender el PC", "Inicio", "Empieza escondido junto al reloj", () =>
            {
                var mal = IniciarConWindows(App.Aj.Inicio); if (mal == null) return;
                // Windows no ha dejado: el interruptor vuelve a su sitio en vez de decir que sí
                App.Aj.Inicio = !App.Aj.Inicio; App.Aj.Guardar(); AvisoAj("No se ha podido: " + mal); foreach (var r in releer) r();
            });
            Elegir("Al pulsar la X del panel", "AlCerrar", new[] { "Esconder junto al reloj", "Salir del todo" }, new object[] { "esconder", "salir" });
            Nota("Escondido casi no gasta, y las descargas y la música siguen. Para volver a verlo, pulsa su icono junto al reloj.", 34);
        }
        static void PagDescargas()
        {
            Nota("Lo que el panel baja de internet para sus herramientas.", 22);
            var filas = Extensiones.Todas.Select(e =>
            {
                pag.Controls.Add(new Label { Text = e.Nombre, Location = new Point(16, ajY), Size = new Size(170, 22), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5) });
                var l = new Label { Location = new Point(190, ajY), Size = new Size(PagW - 206, 22), AutoEllipsis = true, UseMnemonic = false }; pag.Controls.Add(l); ajY += 30; return (e, l);
            }).ToList();
            Action leer = () => { if (seccion == "descargas") foreach (var (e, l) in filas) { var (t, c) = TextoEstado(e); if (l.Text != t) l.Text = t; l.ForeColor = c; } };
            leer(); releer.Add(leer); ajY += 6;
            Botones2(("Abrir Descargas", MostrarDescargas));
        }
        // qué gasta cada parte (Nucleo\Ahorro.cs), con un botón para cerrarla. Solo se mira con la sección a la vista
        static void PagGasta()
        {
            Casilla("Ahorrar memoria", "AhorroMemoria", "Las webs gastan menos si no las ves. Lo que suena no se corta", Ahorro.Ya);
            ajY += 4; var filas = new List<(Label n, Label t, Button b)>(); var partes = new List<Ahorro.Parte>(); Label total = null;
            for (int i = 0; i < 10; i++)
            {
                int k = i; var n = new Label { Location = new Point(16, ajY + 2), Size = new Size(130, 20), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5), UseMnemonic = false }; var t = new Label { Location = new Point(148, ajY + 3), Size = new Size(186, 20), AutoEllipsis = true, UseMnemonic = false };
                var b = HBoton.Nuevo("", PagW - 16 - 84, ajY, 84, 24, () => { if (k < partes.Count && partes[k].Hacer != null) { AvisoAj(partes[k].Nombre + ": hecho."); partes[k].Hacer(); } }, 8); b.Visible = false; b.TabStop = true;
                pag.Controls.AddRange(new Control[] { n, t, b }); filas.Add((n, t, b)); ajY += 27;
            }
            total = Poner(new Label { Size = new Size(PagW - 32, 22), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold), Text = "Mirando…" }, 24);
            bool ocupado = false; int hecho = 0;
            releer.Add(async () =>
            {
                if (seccion != "gasta" || ocupado || hecho != 0 && unchecked(App.Ahora - hecho) < 1800) return; ocupado = true;
                try
                {
                    var l = await Ahorro.Partes(); hecho = App.Ahora | 1; if (total.IsDisposed) return; partes = l;
                    for (int i = 0; i < filas.Count && i < l.Count; i++)
                    {
                        var (n, t, b) = filas[i]; var p = l[i]; n.Text = p.Nombre; t.Text = !p.Abierta ? "cerrado" : p.MB > 0 ? $"{p.MB:N0} MB · {p.Cpu:0.0} %" + (p.Estado != "" ? " · " + p.Estado : "") : p.Estado; t.ForeColor = !p.Abierta ? Mando.Gris : p.MB > 400 ? Amarillo : p.Estado == "dormido" || p.Estado == "ahorrando" ? Verde : Color.White;
                        bool ver = p.Abierta && p.Boton != null; if (b.Visible != ver) b.Visible = ver; if (ver && b.Text != p.Boton) b.Text = p.Boton;
                    }
                    total.Text = $"En total: {l.Sum(x => x.MB):N0} MB de memoria y {l.Sum(x => x.Cpu):0.0} % del procesador";
                }
                catch (Exception ex) { App.Log("ajustes qué gasta", ex); } finally { ocupado = false; }
            });
        }
        static void PagAyuda()
        {
            Casilla("Avisarme cuando haya versión nueva", "ActAviso", "Tienes la " + EstaVersion.Num + ". Nunca se actualiza sin que tú lo digas");
            Botones2(("Buscar actualizaciones", Actualizar.Mostrar));
            Nota("La guía la cuenta el panda rojo: qué hace cada parte del panel, en un minuto.", 34);
            Botones2(("Guía del panda", () => { VAj.Close(); App.Panel.AbrirGuia(); }), ("Tutorial", () => MostrarTutorial()));
            Nota("Si algo se ha quedado raro, esto pone todos los ajustes de esta ventana como venían. No toca tus botones, tus skins ni tus archivos.", 34);
            int hasta = 0; Button b = null;
            b = Botones2(("Volver a como venía", () =>
            {
                if (hasta == 0 || unchecked(App.Ahora - hasta) > 0) { hasta = App.Ahora + 4000; b.Text = "Pulsa otra vez"; return; }
                hasta = 0; b.Text = "Volver a como venía"; foreach (var a in deSerie.ToList()) a(); AvisoAj("Hecho: todo como venía.");
            }))[0];
            releer.Add(() => { if (hasta != 0 && unchecked(App.Ahora - hasta) > 0) { hasta = 0; b.Text = "Volver a como venía"; } });
        }
        // Tamaño: se rehace todo a la escala nueva (los controles se escalan al crearlos, pero lo dibujado usa App.K al pintar)
        static void CambiarTamano()
        {
            float nueva = (float)(App.DpiBase * App.Aj.Tamano); if (App.K == nueva) return;
            if (App.Panel.Ocupado)
            {
                App.Aj.Tamano = Tamanos.OrderBy(t => Math.Abs(t - App.K / App.DpiBase)).First(); App.Aj.Guardar();
                AvisoAj("Espera a que el personaje acabe y prueba otra vez."); foreach (var r in releer) r(); return;
            }
            App.K = nueva;
            App.Panel.Construir(); Aplicar(); App.Panel.Decir("Tamaño cambiado.", "abiertos");
            Herramientas.Reescalar();
            Rehacer();
        }
        // Ajustes y Descargas otra vez, en su sitio (al cambiar el tamaño o la skin)
        static void Rehacer()
        {
            if (VDes != null && !VDes.IsDisposed) { var pd = VDes.Location; VDes.Close(); MostrarDescargas(); if (VDes != null) VDes.Location = pd; }
            var vieja = VAj; if (vieja == null) return; var pos = vieja.Location;
            App.Panel.BeginInvoke(new Action(() => Seguro(() =>
            {
                if (!vieja.IsDisposed) { vieja.Close(); vieja.Dispose(); }
                VAj = null; Mostrar(); if (VAj != null) VAj.Location = pos;
            })));
        }

        // Nuevo (pestañas y buscador) u OG (páginas con < y >): se monta otra vez el panel, en el mismo sitio
        static void CambiarAspecto()
        {
            var p = App.Panel; if (p.Ocupado || p.IntroActiva)
            {
                App.Aj.PanelAspecto = App.Aj.PanelAspecto == "og" ? "nuevo" : "og"; App.Aj.Guardar();
                AvisoAj("Espera a que el personaje acabe y prueba otra vez."); foreach (var r in releer) r(); return;
            }
            p.ModoSkins = false; p.Pagina = 0; p.Construir(); Aplicar(); p.Decir(Disposicion.Og ? "El panel de siempre." : "Panel nuevo puesto.", "abiertos");
        }

        // ---------- las piezas de una sección ----------
        static object Leer(string clave) => typeof(Ajustes).GetField(clave).GetValue(App.Aj);
        static void Guardar(string clave, object v, Action alCambiar) { typeof(Ajustes).GetField(clave).SetValue(App.Aj, v); App.Aj.Guardar(); if (clave != "Tamano") Aplicar(); alCambiar?.Invoke(); }
        static readonly Ajustes serie = new Ajustes();
        static object Serie(string clave) => typeof(Ajustes).GetField(clave).GetValue(serie);
        static T Poner<T>(T c, int alto) where T : Control { c.Location = new Point(16, ajY); pag.Controls.Add(c); ajY += alto; return c; }

        static void Titulo(string t)
        {
            Poner(new Label { Text = t.ToUpperInvariant(), Size = new Size(PagW - 32, 24), ForeColor = Tema.TCL(60), Font = G.Fnt("Segoe UI", 11, FontStyle.Bold) }, 32);
        }
        static void Nota(string t, int alto) => Poner(new Label { Text = t, Size = new Size(PagW - 32, alto), ForeColor = Mando.Gris, UseMnemonic = false }, alto + 8);
        static Interruptor Casilla(string texto, string clave, string explica, Action alCambiar = null)
        {
            var c = Poner(new Interruptor { Text = texto, Explica = explica, Checked = (bool)Leer(clave), Tag = clave, Size = new Size(PagW - 32, 38) }, 44); Apuntar(texto, explica, c);
            c.CheckedChanged += (s, e) => Seguro(() => { if (c.Checked != (bool)Leer(clave)) Guardar(clave, c.Checked, alCambiar); });
            releer.Add(() => c.Checked = (bool)Leer(clave)); deSerie.Add(() => c.Checked = (bool)Serie(clave)); return c;
        }
        static Deslizador Barra(string texto, string clave, int min, int max, string explica)
        {
            var d = Poner(new Deslizador { Text = texto, Explica = explica, Minimo = min, Maximo = max, Tag = clave, Size = new Size(PagW - 32, 38) }, 46); Apuntar(texto, explica, d);
            d.Poner((int)Leer(clave)); d.Cambia += (s, e) => Seguro(() => Guardar(clave, d.Valor, null));
            releer.Add(() => { if (d.Valor != (int)Leer(clave)) d.Poner((int)Leer(clave)); }); deSerie.Add(() => d.Valor = (int)Serie(clave)); return d;
        }
        static Opciones Elegir(string texto, string clave, string[] opciones, object[] valores, Action alCambiar = null)
        {
            var o = Poner(new Opciones(texto, opciones, PagW - 32) { Tag = clave }, 58); Apuntar(texto, string.Join(" ", opciones), o);
            Func<object, int> cual = v => { int i = Array.FindIndex(valores, x => Equals(x, v)); return i < 0 ? Array.FindIndex(valores, x => Equals(x, Serie(clave))) : i; };
            o.Poner(cual(Leer(clave))); o.Cambia += (s, e) => Seguro(() => Guardar(clave, valores[o.Elegido], alCambiar));
            releer.Add(() => o.Poner(cual(Leer(clave))));
            // el tamaño, el último: rehace la ventana
            if (clave == "Tamano") deSerie.Add(() => App.Panel.BeginInvoke(new Action(() => o.Elegido = cual(Serie(clave))))); else deSerie.Add(() => o.Elegido = cual(Serie(clave)));
            return o;
        }
        static Button[] Botones2(params (string texto, Action accion)[] l)
        {
            int w = (PagW - 32 - 8) / 2;
            var r = l.Select((x, i) => { var b = HBoton.Nuevo(x.texto, 16 + i * (w + 8), ajY, w, 32, x.accion); b.TabStop = true; pag.Controls.Add(b); Apuntar(x.texto.TrimEnd('.'), "", b); return b; }).ToArray();
            ajY += 42; return r;
        }

        // ---- ventanitas (Ventana-Boton, Ventana-Texto, Nueva-Ventana) ----
        public static Button Boton(string texto, int x, int y, int w, Action accion, Color? fondo = null)
        {
            var b = new Button { Text = texto, FlatStyle = FlatStyle.Flat, BackColor = fondo ?? Tema.Subir(Tema.F, 52), Location = new Point(x, y), Size = new Size(w, 30) };
            b.FlatAppearance.BorderColor = Tema.Subir(Tema.F, 80);
            b.Click += (s, e) => Seguro(accion);
            return b;
        }
        public static Label Texto(string texto, int x, int y, int w, bool gris = false, int alto = 20)
        {
            var l = new Label { Text = texto, AutoSize = false, Location = new Point(x, y), Size = new Size(w, alto) };
            if (gris) l.ForeColor = G.C(160, 160, 176);
            return l;
        }
        public static Form Nueva(string titulo, int w, int h)
        {
            var f = new Form { Text = titulo, FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual };
            f.BackColor = Tema.Subir(Tema.F, 26); f.ForeColor = G.C(236, 236, 242); f.Font = G.Fnt("Segoe UI", 9); f.TopMost = App.Aj.Encima;
            f.ClientSize = new Size(w, h);
            Vestir(f, titulo);
            return f;
        }
        // ---- Vestir: las ventanas de Ajustes sin el marco gris de Windows, a juego con la skin (como las herramientas) ----
        public const int CabA = 46;
        /// cabecera de la skin (o su marco: Aero, Miku...), nombre de la ventana + el de la skin, X, se arrastra y Esc cierra.
        /// Se llama con la ventana ya hecha a tamaño base y antes de G.Escalar; al abrirse, baja los controles CabA y la alarga.
        public static void Vestir(Form f, string titulo)
        {
            f.FormBorderStyle = FormBorderStyle.None; f.KeyPreview = true;
            G.DobleBuffer(f);
            var x = HBoton.Nuevo("X", f.ClientSize.Width - 38, 9, 28, 28, () => f.Close(), 10); x.ForeColor = Tema.TC(255); x.Tag = "cabecera";
            f.Controls.Add(x);
            bool bajado = false;
            f.Load += (s, e) => Seguro(() =>
            {
                if (bajado) return; bajado = true;
                int d = (int)Math.Round(CabA * App.K);
                foreach (Control c in f.Controls) if (!Equals(c.Tag, "cabecera")) c.Top += d;
                f.ClientSize = new Size(f.ClientSize.Width, f.ClientSize.Height + d);
            });
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) f.Close(); };
            Point? arr = null;
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left && e.Y < CabA * App.K) arr = e.Location; };
            f.MouseMove += (s, e) => { if (arr != null && e.Button == MouseButtons.Left) { f.Left += e.X - arr.Value.X; f.Top += e.Y - arr.Value.Y; } };
            f.MouseUp += (s, e) => arr = null;
            f.Paint += (s, e) => Seguro(() =>
            {
                var g = e.Graphics; g.ScaleTransform(App.K, App.K);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float w = f.ClientSize.Width / App.K, h = f.ClientSize.Height / App.K;
                if (Tema.ConMarco) Tema.Marco(g, w, h, CabA); else Tema.Cabecera(g, w, CabA);
                var ac = Tema.TC(255);
                using (var pen = new Pen(Tema.TC(90), 1)) g.DrawLine(pen, 10, CabA, w - 10, CabA);
                using (var pen = new Pen(ac, 2)) g.DrawRectangle(pen, 1, 1, w - 2, h - 2);
                var (ft, ty) = Tema.FuenteNombre(g, titulo, w - 150);
                using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(ac)) using (var os = new SolidBrush(Tema.TC(140))) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
                {
                    g.DrawString(titulo, ft, Tema.PincelSombra(sombra), 14, ty + 2);
                    g.DrawString(titulo, ft, Tema.PincelNombre(br), 12, ty);
                    float wt = g.MeasureString(titulo, ft).Width;
                    if (12 + wt + 60 < w - 44) g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 12 + wt, 23);
                }
            });
        }

        // CenterScreen de c00lgui; si el panel está fuera de la pantalla (pruebas), se centra en el panel
        public static void Centrar(Form f, Form dueno = null)
        {
            var p = dueno ?? App.Panel;
            Rectangle area;
            if (p != null && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(p.Bounds))) area = dueno != null ? p.Bounds : Screen.FromControl(p).WorkingArea;
            else if (p != null) area = p.Bounds;
            else area = Screen.PrimaryScreen.WorkingArea;
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(area.Left + (area.Width - f.Width) / 2, area.Top + (area.Height - f.Height) / 2);
        }

        // ---- Aplicar-Ajustes ----
        public static double OpacidadBase => App.Panel != null ? App.Panel.OpacidadBase : 1.0;
        public static void Aplicar()
        {
            var p = App.Panel; if (p == null) return;
            if (VAj != null && !VAj.IsDisposed) VAj.TopMost = App.Aj.Encima;
            if (VDes != null && !VDes.IsDisposed) VDes.TopMost = App.Aj.Encima;
            p.AplicarAjustesPanel();
        }

        // acceso directo en la carpeta Inicio de Windows. EXE_INICIO cambia la carpeta (las pruebas no tocan la real).
        public static string CarpetaInicio => Environment.GetEnvironmentVariable("EXE_INICIO") is string s && s.Length > 0 ? s : Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        /// null = bien; si no, por qué no se ha podido
        public static string IniciarConWindows(bool si) => Lab.Activo ? si ? "es la versión de pruebas (pisaría a la normal)" : null : IniciarConWindows_(si);
        static string IniciarConWindows_(bool si)
        {
            try
            {
                var lnk = Path.Combine(CarpetaInicio, "ASSISTENTE-O-NS.lnk");   // otro nombre que el de c00lgui, para no pisarse
                if (si)
                {
                    Directory.CreateDirectory(CarpetaInicio);
                    var t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t);
                    object a = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                    var ta = a.GetType();
                    var exe = Application.ExecutablePath;
                    ta.InvokeMember("TargetPath", BindingFlags.SetProperty, null, a, new object[] { exe });
                    ta.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, a, new object[] { App.Raiz });
                    ta.InvokeMember("Arguments", BindingFlags.SetProperty, null, a, new object[] { "--segundo-plano" });   // arranca escondido junto al reloj
                    ta.InvokeMember("Save", BindingFlags.InvokeMethod, null, a, null);
                }
                else if (File.Exists(lnk)) File.Delete(lnk);
                return null;
            }
            catch (Exception ex) { App.Log("abrir al encender", ex); return Red.Explicar((ex as TargetInvocationException)?.InnerException ?? ex); }
        }
    }
}
