// ESTILOS: cada skin de c00lgui tiene un 'Estilo' (una palabra: hacker, mew, lobo...). En c00lgui.ps1 su comportamiento
// estaba repartido en decenas de switch ($k.Estilo) por todo el archivo. Aquí cada estilo es UNA clase que hereda de Estilo
// y sobrescribe solo lo que necesita. Se engancha sola: basta con poner [EstiloDe("hacker")] encima de la clase.
// Lo que no sobrescriba hace lo genérico (el comportamiento 'default' de c00lgui).
//
//   [EstiloDe("mew")]
//   public class Guillotina : Estilo {
//       public override void Entrar(string prev) { ... }          // Construir-UI / Efecto-Entrada de esta skin
//       public override void AlAbrirApp(BotonDef b, string linea) { ... } // al abrir una app (rama de Lanzar)
//       public override void ClicActor(string id) { ... }         // Clic-Actor
//       public override void Tick(int dt) { ... }                 // $ambTimer / $actTimer (cada 40 ms)
//       public override void PintarEscena(Graphics g, int W, int H) { ... }   // rama del Paint del formulario
//   }
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class EstiloDeAttribute : Attribute { public string Nombre; public EstiloDeAttribute(string n) { Nombre = n; } }

    public partial class Estilo
    {
        // ---- registro: estilo -> clase ----
        static Dictionary<string, Type> tipos;
        public static Estilo Crear(string nombre)
        {
            if (tipos == null)
            {
                tipos = new Dictionary<string, Type>();
                foreach (var t in Assembly.GetExecutingAssembly().GetTypes())
                    foreach (EstiloDeAttribute a in t.GetCustomAttributes(typeof(EstiloDeAttribute), false)) tipos[a.Nombre] = t;
            }
            return tipos.TryGetValue(nombre ?? "", out var ty) ? (Estilo)Activator.CreateInstance(ty) : new Estilo();
        }
        public static bool Portado(string nombre) { Crear(""); return tipos.ContainsKey(nombre ?? ""); }

        // ---- lo que tiene a mano cada estilo ----
        public VentanaPanel P => App.Panel;
        public Skin K => App.Panel.Sk;
        public static Random Rnd => App.Rnd;
        public void Decir(string t, string cara = null) => App.Panel.Decir(t, cara);
        public void DecirFijo(string t, string cara = null, int extra = 3000) => App.Panel.DecirFijo(t, cara, extra);
        public void Sonido(string clave) => Sonidos.De(App.Panel.SkinNombre, clave);
        public static string Azar(IList<string> l) => App.Azar(l);
        public void Invalidar() => App.Panel.Invalidate();
        // Pintar-Boton: ¿es un botón de la barra de arriba (Ajustes, Skins, _, X)? Misma regla que c00lgui ($enBarra)
        public bool EnBarra(Button b) => b.Parent == App.Panel && b.Top < (int)(52 * App.K);
        // Cara: pose del primer personaje durante ms (en skins con Gif y sin actores, la imagen de esa clave)
        public void Cara(string clave, int ms)
        {
            var p = App.Panel;
            if (p.ActorIds.Count >= 1) { p.ActorPose(p.ActorIds[0], clave, ms); return; }
            if (p.Pb == null || !p.Imgs.TryGetValue(clave, out var img)) return;
            p.Pb.Image = img;
            var t = new Timer { Interval = Math.Max(1, ms) };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); if (p.Pb != null && p.Imgs.TryGetValue("main", out var m)) p.Pb.Image = m; };
            t.Start();
        }
        // Pc-Usuario: el nombre del usuario de Windows (algunas skins lo dicen)
        // EXE_USUARIO: nombre de mentira para las fotos de las pruebas
        /// true mientras se graba con «Enséñalo»: nadie dice el nombre de Windows
        public static bool SinNombre;
        public static string PcUsuario => SinNombre ? "jugador" : Environment.GetEnvironmentVariable("EXE_USUARIO") is string u && u.Length > 0 ? u : string.IsNullOrEmpty(Environment.UserName) ? "usuario" : Environment.UserName;

        // ---- ganchos (lo que no se sobrescribe hace lo de 'default' en c00lgui) ----

        /// Al montar la skin (Construir-UI ya ha puesto título, botones, actores y bocadillo). Cargar imágenes, reiniciar estado.
        public virtual void Entrar() { }
        /// Al quitar la skin: parar músicas, soltar imágenes (Dispose), parar timers propios.
        public virtual void Salir() { }
        /// Efecto-Entrada: lo primero que pasa al llegar (intro, saludo). $prev = skin de la que se viene.
        public virtual void Llegar(string prev)
        {
            var msg = App.Panel.MensajeEntrada(prev);
            // sin intros (o en modo seguro): solo saluda. Si la skin tiene intro, Intro(msg) la pone y devuelve true.
            if (P.IntroActiva) P.IntroQuitar(false);   // antes de que la nueva apunte sus dibujos: si no, se liberarían
            if (App.Aj.Intros && !App.Aj.Epilepsia && P.ClientSize.Width > 50 && Intro(msg)) return;
            Decir(msg, "abiertos");
        }
        /// Transicion-<Skin> de c00lgui: monta la intro con P.IntroOverlay(...) y devuelve true. msg = el saludo que va al final.
        public virtual bool Intro(string msg) => false;
        /// Saltar-Intro: lo propio de esta skin al pulsar SALTAR (cortar su música de intro, marcar "saltado"...).
        public virtual void AlSaltarIntro() { }

        /// Fondo y escena (la rama del Paint del formulario). Coordenadas a tamaño base (ya hay ScaleTransform).
        public virtual void PintarEscena(Graphics g, int W, int H) => App.Panel.PintarGenerico(g, W, H);
        /// Grosor del borde exterior del panel.
        public virtual int BordePanel => 3;
        /// Pintar-Boton de este estilo. Devuelve false para el botón plano normal (colores de la skin).
        public virtual bool PintarBoton(Graphics g, Button b, bool hover) => false;
        /// hueco a cada lado del texto de un botón de la rejilla (tamaño base), para que las letras no pisen los adornos (clavos, barras...)
        public virtual float MargenBoton => 3;
        /// lo que ocupa la sombra del botón por la derecha y por abajo (tamaño base)
        public virtual float SombraBoton => 0;
        /// el rectángulo donde va el texto de un botón del panel. Lo usan a la vez quien pinta y quien elige el tamaño de letra
        /// (VentanaPanel.Encajar): así nunca se corta. Un PintarBoton nuevo tiene que escribir aquí dentro.
        public virtual RectangleF HuecoBoton(Button b)
        {
            float Z = App.K, W = b.Width - SombraBoton * Z, H = b.Height - SombraBoton * Z, bo = K.BtnBordeAncho;
            if (b.Text.Length <= 2) return new RectangleF(0, 0, W, H);   // X, _, <, >
            float mx = Math.Max(b.Parent == App.Panel ? 2 : MargenBoton, bo + 1) * Z, my = (bo + 0.5f) * Z;
            return new RectangleF(mx, my, W - 2 * mx, H - 2 * my);
        }
        protected static RectangleF Corrido(RectangleF r, float x, float y) { r.Offset(x, y); return r; }
        /// ¿Los botones cambian el color del texto al pasar el ratón? (Hover-Color: hacker, mlg, gunsaw)
        public virtual bool TextoHover => false;

        /// Al abrir una app con éxito (rama de Lanzar). $linea = frase de PorApp o Frases.
        /// Antes de abrir una app: true = el estilo ya lo ha atendido y no se abre (el primer clic rompe la telaraña de Velvet).
        public virtual bool AntesDeAbrir(BotonDef b) => false;
        public virtual void AlAbrirApp(BotonDef b, string linea) => Decir(linea);
        /// La app no está instalada y se abre su web.
        public virtual void AbreWeb(BotonDef b) => Decir($"{b.Nombre} no está instalado. Te abro la web. De nada.");
        /// La app no está y no tiene web.
        public virtual void NoEncontrada(BotonDef b) => Decir($"No encuentro {b.Nombre}. Igual nunca existió.");
        /// Frase de PorApp al abrir una herramienta del panel (descargador, música...). Devuelve true si la ha dicho a su manera.
        public virtual bool DecirHerramienta(string linea) { return false; }

        /// Clic izquierdo en un personaje dibujado (Clic-Actor) o en la imagen (skins con Gif).
        public virtual void ClicActor(string id) => Decir(Azar(K.Clic), "abiertos");
        /// Clic en la escena antes que los actores (botones dibujados, monitores...). true = ya está atendido.
        public virtual bool RatonAbajo(PointF p, MouseButtons b) => false;
        /// ¿Hay algo pulsable bajo el ratón? (para poner la mano)
        public virtual bool Pulsable(PointF p) => false;

        /// Mostrar-Pagina: si la skin pone sus propios botones en la cuadrícula (la tienda de Sebastian), los crea y devuelve true.
        public virtual bool MostrarPaginaPropia() => false;

        /// Cada 40 ms mientras la skin está puesta. dt = ms desde la última vez.
        public virtual void Tick(int dt) { }
        /// Frase suelta de vez en cuando ($idleTimer). r = número al azar 0-99.
        public virtual void Idle(int r) => Decir(Azar(K.Idle));
        /// Se llama en cada Decir (para mover bocas, poner caras...).
        public virtual void AlDecir(string texto, string cara) { }
        /// El panel se arrastra.
        public virtual void AlMover() { }
    }
}
