// =====================================================================
//  SEGUNDO PLANO: el icono junto al reloj (FUTURO.md #1 y #4)
//  - La X del panel, con el ajuste "Al cerrar" = esconder, lo esconde junto al reloj en vez de cerrarlo.
//    Escondido: sin música ni frases de la skin; las herramientas (descargas, música, taller) siguen.
//  - Al encender el ordenador arranca escondido (--segundo-plano): sin aviso ni intro en mitad de la pantalla.
//    El aviso de epilepsia y la intro salen la primera vez que se abre la ventana.
//  - Solo puede haber uno abierto: si se abre otro, el primero se enseña y el nuevo se cierra.
// =====================================================================
using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        public bool Escondido { get; private set; }
        bool yaVisto;   // la ventana ya se ha visto alguna vez (si no, al abrirla sale el aviso de epilepsia)

        /// la X del panel: esconder junto al reloj o salir, según el ajuste "Al cerrar"
        public void CerrarConX()
        {
            if (App.Aj.AlCerrar == "esconder" && Bandeja.Activa) Esconder(); else Salir();
        }

        /// cerrar de verdad (menú del icono "Salir")
        public void Salir() => Close();

        /// arrancar escondido (al encender el ordenador): el panel se monta pero no se enseña
        public void EsconderAlArrancar() { var h = Handle; Pausar(); Escondido = true; BeginInvoke((Action)Sentado.Actualizar); }   // Handle: para que el otro programa pueda pedirle que se enseñe

        public void Esconder()
        {
            if (Escondido) return;
            if (App.Aj.Posicion) { App.Aj.X = Left.ToString(); App.Aj.Y = Top.ToString(); App.Aj.Guardar(); }
            Pausar();
            Escondido = true;
            Hide();
            Sentado.Actualizar();   // sale el personaje de la barra (si la skin tiene)
            if (!Sentado.DecirUnaVez("Me quedo aquí abajo. Doble clic en mí abre el panel. También puedes cogerme y lanzarme."))
                Bandeja.AvisarUnaVez("Sigo aquí, junto al reloj. Doble clic en el icono para abrirme; clic derecho para el menú o para salir.");
        }

        // lo que hace ruido o se mueve se para: intro, discusión, música y frases de la skin
        void Pausar()
        {
            try
            {
                FinDiscusion(true);
                if (IntroActiva)
                {
                    foreach (var r in IReproductores) try { r.Stop(); } catch { }
                    IDespues = null; IntroQuitar(false);
                }
                try { Es?.Salir(); } catch (Exception ex) { App.Log("Salir al esconder", ex); }
                Sonidos.Callar();
                twTimer.Stop(); actTimer.Stop(); idleTimer.Stop();
            }
            catch (Exception ex) { App.Log("esconder", ex); }
        }

        /// enseñar el panel otra vez (doble clic en el icono, "Abrir el panel", o abrir el programa otra vez)
        public void Reaparecer()
        {
            if (!Escondido)
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                if (!Visible) Show(); VentanaHerr.AlaVista(this);
                Activate(); return;
            }
            Escondido = false;
            Seguro(Construir);   // vuelve a montar la skin (Es.Entrar: su música, sus imágenes)
            twTimer.Start(); actTimer.Start(); idleTimer.Start();
            bool primera = !yaVisto;
            Show(); VentanaHerr.AlaVista(this);
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            // la primera vez sale el aviso de epilepsia (por el evento Shown) y luego el arranque; si no, solo saluda
            if (!primera) Decir(NoMolestar.Activo ? FraseNoMolestar() : MensajeEntrada(null), "abiertos");
            Sentado.Actualizar();
        }

        public string TextoBocadillo => twTexto ?? "";   // la última frase (para las pruebas)
        public static string FraseNoMolestar() => $"No molestar {NoMolestar.Hasta}: ni hablo solo ni hago ruido. Lo quitas desde el icono del reloj.";

        /// al poner "No molestar": corta la charla y lo que esté sonando (la música de la skin se calla sola en su Tick)
        public void CallarYa()
        {
            if (Discutiendo) FinDiscusion(true);
            Sonidos.Callar();
            if (!Escondido && !Ocupado) Decir(FraseNoMolestar());
        }

        /// cambiar de skin desde el menú del icono. Escondido: se pone y se enseña el panel; a la vista: como en el menú Skins
        public void SkinDesdeBandeja(string nombre)
        {
            if (!App.Skins.ContainsKey(nombre)) return;
            if (Escondido)
            {
                try { App.Escribir(App.Ruta("skin.txt"), new[] { nombre }, new System.Text.UTF8Encoding(true)); } catch (Exception ex) { App.Log("skin.txt", ex); }
                SkinNombre = nombre; ModoSkins = false;
                Reaparecer(); return;
            }
            Reaparecer();
            if (Ocupado) { Decir("Espera a que termine esto y vuelve a elegir la skin."); return; }
            AplicarSkin(nombre);
        }

        protected override void OnShown(EventArgs e) { yaVisto = true; base.OnShown(e); }
    }

    /// el icono junto al reloj, con su menú
    public static class Bandeja
    {
        static NotifyIcon ni;
        static bool avisado;
        public static bool Activa => ni != null;

        public static void Crear(bool visible = true)   // visible = false: las pruebas (sin icono ni globos en la pantalla del usuario)
        {
            if (ni != null) return;
            ni = new NotifyIcon { Icon = App.Panel?.Icon ?? SystemIcons.Application, Text = Lab.Nombre, Visible = visible };
            var m = new ContextMenuStrip();
            m.Items.Add("Abrir el panel", null, (s, e) => App.Panel?.Reaparecer()).Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add("Pantalla completa (para el móvil)", null, (s, e) => Seguro(Grande.Abrir));
            // cambiar de skin: un submenú por grupo (como el menú Skins; las archivadas no salen)
            var skins = new ToolStripMenuItem("Cambiar de skin");
            skins.DropDownItems.Add("...");
            skins.DropDownOpening += (s, e) => Seguro(() => LlenarSkins(skins));
            m.Items.Add(skins);
            // no molestar: un rato sin frases sueltas, charlas que empiezan solas, sonidos ni globos
            var nm = new ToolStripMenuItem("No molestar");
            foreach (var (txt, min) in new[] { ("30 minutos", 30), ("1 hora", 60), ("2 horas", 120), ("Hasta que lo quite", 0) })
            { var mm = min; nm.DropDownItems.Add(txt, null, (s, e) => Seguro(() => NoMolestar.Poner(mm))); }
            nm.DropDownItems.Add(new ToolStripSeparator());
            var quitarNm = new ToolStripMenuItem("Quitar", null, (s, e) => Seguro(NoMolestar.Quitar));
            nm.DropDownItems.Add(quitarNm);
            nm.DropDownOpening += (s, e) => quitarNm.Enabled = NoMolestar.Activo;
            m.Opening += (s, e) => { nm.Checked = NoMolestar.Activo; nm.Text = NoMolestar.Activo ? "No molestar (" + NoMolestar.Hasta + ")" : "No molestar"; };
            m.Items.Add(nm);
            NoMolestarMenu = nm;
            // personaje sentado en la barra de tareas (solo skins que lo tienen)
            var pj = new ToolStripMenuItem("Personaje en la barra");
            foreach (var (txt, modo) in new[] { ("Cuando escondo el panel", "escondido"), ("Siempre", "siempre"), ("Nunca", "nunca") })
            { var mm = modo; var it = new ToolStripMenuItem(txt, null, (s, e) => Seguro(() => Sentado.Poner(mm))) { Tag = modo }; pj.DropDownItems.Add(it); }
            pj.DropDownItems.Add(new ToolStripSeparator());
            var pjJuegos = new ToolStripMenuItem("Salir también encima de juegos", null, (s, e) => Seguro(() => Sentado.PonerJuegos(!App.Aj.SentadoJuegos)));
            pj.DropDownItems.Add(pjJuegos);
            pj.DropDownItems.Add(new ToolStripSeparator());
            var pjNota = new ToolStripMenuItem("(de momento solo SeaDrive y Static Miku)") { Enabled = false };
            pj.DropDownItems.Add(pjNota);
            pj.DropDownOpening += (s, e) => { pjJuegos.Checked = App.Aj.SentadoJuegos; foreach (var it in pj.DropDownItems.OfType<ToolStripMenuItem>()) if (it.Tag is string t) it.Checked = App.Aj.Sentado == t; };
            m.Items.Add(pj);
            PersonajeMenu = pj;
            NoMolestar.Cambio += () => { if (ni != null) ni.Text = NoMolestar.Activo ? Lab.Nombre + " · no molestar" : Lab.Nombre; };
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Descargar vídeos", null, (s, e) => Seguro(Descargador.Mostrar));
            m.Items.Add("Música", null, (s, e) => Seguro(Musica.Mostrar));
            m.Items.Add("Letra flotante", null, (s, e) => Seguro(Letra.Mostrar));
            m.Items.Add("Taller", null, (s, e) => Seguro(() => Taller.Mostrar()));
            m.Items.Add("Editor", null, (s, e) => Seguro(() => EditorNuevo.Mostrar()));
            var clip = new ToolStripMenuItem("Guardar clip", null, (s, e) => Seguro(() => _ = Clips.Guardar())); m.Items.Add(clip);
            m.Opening += (s, e) => { clip.Visible = App.Aj.ClipActivo; clip.Text = "Guardar clip (los últimos " + App.Aj.ClipSeg + " s)"; };
            m.Items.Add("Clips", null, (s, e) => Seguro(Clips.Mostrar));
            m.Items.Add("Juegos gratis", null, (s, e) => Seguro(JuegosGratis.Mostrar));
            m.Items.Add("¿A qué juego?", null, (s, e) => Seguro(Ruleta.Mostrar));
            m.Items.Add("Avísame si baja (precios de Steam)", null, (s, e) => Seguro(Precios.Mostrar));
            m.Items.Add("¿Está caído?", null, (s, e) => Seguro(Caido.Mostrar));
            m.Items.Add("Traductor de pantalla", null, (s, e) => Seguro(Traductor.Mostrar));
            m.Items.Add("Audio a texto", null, (s, e) => Seguro(ATexto.Mostrar));
            m.Items.Add("Foto sin ubicación", null, (s, e) => Seguro(FotoLimpia.Mostrar));
            m.Items.Add("¿Se ha filtrado mi contraseña?", null, (s, e) => Seguro(Filtrada.Mostrar));
            m.Items.Add("Qué arranca con Windows", null, (s, e) => Seguro(Arranques.Mostrar));
            m.Items.Add("Fondo animado", null, (s, e) => Seguro(Fondo.Mostrar));
            m.Items.Add("Escáner de virus", null, (s, e) => Seguro(Escaner.Mostrar));
            m.Items.Add("Browser integrado (YouTube sin anuncios)", null, (s, e) => Seguro(YouTube.Mostrar));
            m.Items.Add("Anti-anuncios PC (DNS)", null, (s, e) => Seguro(SinAnuncios.Mostrar));
            m.Items.Add("Windows sin anuncios", null, (s, e) => Seguro(WindowsLimpio.Mostrar));
            m.Items.Add("Torrents", null, (s, e) => Seguro(Torrent.Mostrar));
            m.Items.Add("Drivers y actualizaciones", null, (s, e) => Seguro(Drivers.Mostrar));
            m.Items.Add("Hablar con el personaje", null, (s, e) => Seguro(Hablar.Mostrar));
            m.Items.Add("Mi disco (qué lo llena)", null, (s, e) => Seguro(MiDisco.Mostrar));
            var masH = new ToolStripMenuItem("Cosas del PC"); foreach (var h in Nuevas.Todas) { var hh = h; masH.DropDownItems.Add(h.Nombre, null, (s, e) => Seguro(hh.Mostrar)); } m.Items.Add(masH);
            m.Items.Add("Mis navegadores (abrir con mi cuenta)", null, (s, e) => Seguro(Navegadores.Mostrar));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Escuchar una orden de voz (" + Voz.Tecla + ")", null, (s, e) => Seguro(Voz.Escuchar));
            m.Items.Add("Comandos de voz…", null, (s, e) => Seguro(VozVentana.Mostrar));
            m.Items.Add(new ToolStripSeparator());
            var act = new ToolStripMenuItem("Buscar actualizaciones", null, (s, e) => Seguro(Actualizar.Mostrar)); m.Items.Add(act); m.Opening += (s, e) => act.Text = Actualizar.HayNueva ? "¡Hay versión nueva: " + Actualizar.Ultima.Num + "!" : "Buscar actualizaciones";
            m.Items.Add("Salir", null, (s, e) => App.Panel?.Salir());
            ni.ContextMenuStrip = m;
            ni.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) App.Panel?.Reaparecer(); };
        }

        public static ToolStripMenuItem NoMolestarMenu, PersonajeMenu;   // para las pruebas

        static void LlenarSkins(ToolStripMenuItem menu)
        {
            var p = App.Panel; if (p == null) return;
            menu.DropDownItems.Clear();
            foreach (var g in p.PaginasSkins().GroupBy(x => x.Grupo))
            {
                var sub = new ToolStripMenuItem(g.Key);
                foreach (var (nombre, _) in g.SelectMany(x => x.Items))
                {
                    var n = nombre;
                    var it = new ToolStripMenuItem(n, null, (s, e) => Seguro(() => App.Panel?.SkinDesdeBandeja(n))) { Checked = n == p.SkinNombre };
                    sub.DropDownItems.Add(it);
                }
                if (g.SelectMany(x => x.Items).Any(x => x.Nombre == p.SkinNombre)) sub.Font = new Font(sub.Font, FontStyle.Bold);
                menu.DropDownItems.Add(sub);
            }
        }

        /// globo junto al reloj, solo si el panel está escondido (a la vista ya lo dice el personaje)
        public static void Globo(string texto)
        {
            var p = App.Panel;
            if (string.IsNullOrEmpty(texto) || p == null || !p.Escondido || NoMolestar.Activo) return;
            UltimoGlobo = texto;
            if (Sentado.Avisar(texto)) return;   // el personaje de la barra lo dice en su bocadillo (y lo celebra)
            if (ni == null || !ni.Visible) return;
            try { ni.ShowBalloonTip(5000, Lab.Nombre, texto, ToolTipIcon.Info); } catch { }
        }
        public static string UltimoGlobo;   // para las pruebas (el icono está invisible y no sale ningún globo)

        public static void AvisarUnaVez(string texto)
        {
            if (ni == null || avisado || !ni.Visible || NoMolestar.Activo) return;
            avisado = true;
            try { ni.ShowBalloonTip(4000, Lab.Nombre, texto, ToolTipIcon.Info); } catch { }
        }

        public static void Quitar()
        {
            Sentado.Quitar();
            if (ni == null) return;
            try { ni.Visible = false; ni.Dispose(); } catch { }
            ni = null;
        }

        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("bandeja", ex); } }

        // ---- solo uno abierto ----
        // en las pruebas, EXE_UNICO da otro nombre: así nunca chocan con el programa que el usuario tenga abierto
        static string Base => Environment.GetEnvironmentVariable("EXE_UNICO") is string u && u.Length > 0 ? u : Lab.Datos;
        static string NombreUnico => Base + ".uno";
        static string NombreAbrir => Base + ".abrir";
        static Mutex unico; static EventWaitHandle abrir;

        /// true si somos el primero. Si ya hay otro abierto, le pide que se enseñe y devuelve false.
        public static bool SoyElPrimero()
        {
            unico = new Mutex(true, NombreUnico, out bool nuevo);
            if (!nuevo)
            {
                try { EventWaitHandle.OpenExisting(NombreAbrir).Set(); } catch { }
                // si el otro se estaba cerrando justo ahora (Salir y abrir otra vez enseguida), se queda este. Si sigue vivo, este se va
                bool libre; try { libre = unico.WaitOne(1500); } catch (AbandonedMutexException) { libre = true; }
                if (!libre) return false;
            }
            abrir = new EventWaitHandle(false, EventResetMode.AutoReset, NombreAbrir);
            var hilo = new Thread(() =>
            {
                while (true)
                {
                    try { abrir.WaitOne(); } catch { return; }
                    var p = App.Panel;
                    if (p != null && !p.IsDisposed && p.IsHandleCreated) try { p.BeginInvoke(new Action(p.Reaparecer)); } catch { }
                }
            }) { IsBackground = true };
            hilo.Start();
            return true;
        }
    }
}
