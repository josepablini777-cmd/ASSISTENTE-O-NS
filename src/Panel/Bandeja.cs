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
        public void EsconderAlArrancar() { var h = Handle; Pausar(); Escondido = true; }   // Handle: para que el otro programa pueda pedirle que se enseñe

        public void Esconder()
        {
            if (Escondido) return;
            if (App.Aj.Posicion) { App.Aj.X = Left.ToString(); App.Aj.Y = Top.ToString(); App.Aj.Guardar(); }
            Pausar();
            Escondido = true;
            Hide();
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
                if (!Visible) Show();
                Activate(); return;
            }
            Escondido = false;
            Seguro(Construir);   // vuelve a montar la skin (Es.Entrar: su música, sus imágenes)
            twTimer.Start(); actTimer.Start(); idleTimer.Start();
            bool primera = !yaVisto;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            // la primera vez sale el aviso de epilepsia (por el evento Shown) y luego el arranque; si no, solo saluda
            if (!primera) Decir(MensajeEntrada(null), "abiertos");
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
            ni = new NotifyIcon { Icon = App.Panel?.Icon ?? SystemIcons.Application, Text = "ASSISTENTE-O-NS", Visible = visible };
            var m = new ContextMenuStrip();
            m.Items.Add("Abrir el panel", null, (s, e) => App.Panel?.Reaparecer()).Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Descargar vídeos", null, (s, e) => Seguro(Descargador.Mostrar));
            m.Items.Add("Música", null, (s, e) => Seguro(Musica.Mostrar));
            m.Items.Add("Taller", null, (s, e) => Seguro(() => Taller.Mostrar()));
            m.Items.Add("Editor", null, (s, e) => Seguro(() => Editor.Mostrar()));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Salir", null, (s, e) => App.Panel?.Salir());
            ni.ContextMenuStrip = m;
            ni.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) App.Panel?.Reaparecer(); };
        }

        public static void AvisarUnaVez(string texto)
        {
            if (ni == null || avisado || !ni.Visible) return;
            avisado = true;
            try { ni.ShowBalloonTip(4000, "ASSISTENTE-O-NS", texto, ToolTipIcon.Info); } catch { }
        }

        public static void Quitar()
        {
            if (ni == null) return;
            try { ni.Visible = false; ni.Dispose(); } catch { }
            ni = null;
        }

        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("bandeja", ex); } }

        // ---- solo uno abierto ----
        const string NombreUnico = "ASSISTENTE-O-NS.uno", NombreAbrir = "ASSISTENTE-O-NS.abrir";
        static Mutex unico; static EventWaitHandle abrir;

        /// true si somos el primero. Si ya hay otro abierto, le pide que se enseñe y devuelve false.
        public static bool SoyElPrimero()
        {
            unico = new Mutex(true, NombreUnico, out bool nuevo);
            if (!nuevo)
            {
                try { EventWaitHandle.OpenExisting(NombreAbrir).Set(); } catch { }
                return false;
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
