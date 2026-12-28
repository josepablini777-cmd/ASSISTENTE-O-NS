// TECLAS QUE VALEN EN CUALQUIER SITIO (26/12/2026): el buscador, recortar y el portapapeles. Se cambian todas juntas en Ajustes > Teclas (también las de Clips y el Traductor).
// Una nueva = un campo en Ajustes y una línea en Todas. "" = sin tecla. Solo las coge de verdad con DeVerdad (lo pone Main): las pruebas no.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static class Teclas
    {
        public class Tecla { public string Corto; public string Clave, Nombre, Campo; public Action Hacer; public Func<bool> Cuando; public Action AlCambiar; public Func<bool> Puesta; }
        public static Tecla[] Todas => todas ??= Hechas.Where(t => Lab.Todo || t.Clave != "recorte" && t.Clave != "portapapeles" && t.Clave != "dictar" && t.Clave != "traduce" && t.Clave != "decir" && t.Clave != "leer").ToArray(); static Tecla[] todas;
        static readonly Tecla[] Hechas =
        {
            new Tecla { Clave = "buscador", Nombre = "Buscador", Campo = "TecBuscador", Hacer = Buscador.Alternar },
            new Tecla { Clave = "recorte", Nombre = "Recortar la pantalla", Campo = "TecRecorte", Hacer = Recorte.Mostrar },
            new Tecla { Clave = "portapapeles", Nombre = "Portapapeles", Campo = "TecPortapapeles", Hacer = Portapapeles.ConTecla, Cuando = () => App.Aj.PorActivo },
            new Tecla { Clave = "letra", Nombre = "Letra flotante sí o no", Campo = "TecLetra", Hacer = Letra.Alternar, Cuando = () => App.Aj.LetUsada },
            new Tecla { Clave = "karaoke", Nombre = "Karaoke en grande", Campo = "TecKaraoke", Hacer = Letra.AbrirKaraoke, Cuando = () => App.Aj.LetUsada },
            new Tecla { Clave = "fps", Nombre = "FPS en pantalla sí o no", Campo = "TecFps", Hacer = Fps.Alternar },
            new Tecla { Clave = "brillo", Nombre = "Brillo: día o noche", Campo = "TecBrillo", Hacer = Brillo.Alternar },
            new Tecla { Clave = "croPulsa", Corto = "Empezar y pasar de trozo", Nombre = "Cronómetro: empezar", Campo = "TecCroPulsa", Hacer = Crono.Pulsa, Cuando = () => Crono.Viendo },
            new Tecla { Clave = "croDeshaz", Corto = "Deshacer el último trozo", Nombre = "Cronómetro: deshacer", Campo = "TecCroDeshaz", Hacer = Crono.Deshaz, Cuando = () => Crono.Viendo },
            new Tecla { Clave = "croSalta", Corto = "Saltarse un trozo (si se te ha olvidado)", Nombre = "Cronómetro: saltar trozo", Campo = "TecCroSalta", Hacer = Crono.Salta, Cuando = () => Crono.Viendo },
            new Tecla { Clave = "croPausa", Corto = "Pausa", Nombre = "Cronómetro: pausa", Campo = "TecCroPausa", Hacer = Crono.Pausa, Cuando = () => Crono.Viendo },
            new Tecla { Clave = "croReinicia", Corto = "Reiniciar", Nombre = "Cronómetro: reiniciar", Campo = "TecCroReinicia", Hacer = Crono.Reiniciar, Cuando = () => Crono.Viendo },
            new Tecla { Clave = "vozviva", Nombre = "Tu voz en directo: normal o cambiada", Campo = "TecVozViva", Hacer = VozViva.Alternar, Cuando = () => VozViva.Viva },
            new Tecla { Clave = "decir", Nombre = "Que lo diga: escribir jugando", Campo = "TecDecir", Hacer = Decir.Escribir, Cuando = () => Lab.Todo && App.Aj.DecUsada },
            new Tecla { Clave = "leer", Nombre = "Que lo diga: leer lo seleccionado", Campo = "TecLeer", Hacer = Decir.Leer, Cuando = () => Lab.Todo && App.Aj.DecUsada },
            new Tecla { Clave = "dictar", Nombre = "Dictar: hablar y que se escriba", Campo = "TecDictar", Hacer = Dictar.Alternar, Cuando = () => Lab.Todo && App.Aj.DicUsada },
            new Tecla { Clave = "traduce", Nombre = "Traducir lo que escribo", Campo = "TecTraduce", Hacer = Dictar.Traduce, Cuando = () => Lab.Todo && App.Aj.DicUsada },
            new Tecla { Clave = "clip", Nombre = "Guardar un clip", Campo = "ClipTecla", AlCambiar = () => Clips.PonerTecla(App.Aj.ClipActivo), Puesta = () => !App.Aj.ClipActivo || Clips.TeclaPuesta },
            new Tecla { Clave = "traductor", Nombre = "Traducir la pantalla", Campo = "TraTecla", AlCambiar = () => Traductor.PonerTecla(true), Puesta = () => !TraductorMotor.Lista("en") || Traductor.TeclaPuesta },
        };
        public static bool DeVerdad; static readonly Dictionary<string, Global> puestas = new Dictionary<string, Global>();
        public static string Leer(Tecla t) => (string)typeof(Ajustes).GetField(t.Campo).GetValue(App.Aj) ?? "";
        public static string Bonita(string t) => (t ?? "") == "" ? "ninguna" : t.Replace("Space", "Espacio").Replace("NumPad", "Núm ").Replace("Oemcomma", ",").Replace("OemPeriod", ".").Replace("OemMinus", "-").Replace("Oemplus", "+").Replace("Prior", "RePág").Replace("Next", "AvPág");
        public static void AlArrancar() => Poner();
        public static void Poner()
        {
            Quitar(); if (!DeVerdad) return; int id = 0xC010;
            foreach (var t in Todas.Where(t => t.Hacer != null && (t.Cuando == null || t.Cuando()))) { id++; var (m, k) = Clips.LeerTecla(Leer(t)); if (k == Keys.None) continue; puestas[t.Clave] = new Global(id, m, k, t.Hacer); }
        }
        public static void Quitar() { foreach (var g in puestas.Values) g.Quitar(); puestas.Clear(); }
        /// false = otro programa ya la usa
        public static bool Va(Tecla t) => Leer(t) == "" || !DeVerdad || (t.Puesta != null ? t.Puesta() : t.Cuando != null && !t.Cuando() || puestas.TryGetValue(t.Clave, out var g) && g.Puesta);
        /// null = puesta; si no, por qué no
        public static string Cambiar(Tecla t, string nueva)
        {
            if (nueva != "") { var otra = Todas.FirstOrDefault(x => x != t && Leer(x) == nueva); if (otra != null) return "Esa ya es la de «" + otra.Nombre + "»."; if (nueva == "Ctrl+Alt+V") return "Esa es la de hablarme."; }
            typeof(Ajustes).GetField(t.Campo).SetValue(App.Aj, nueva); App.Aj.Guardar(); if (t.AlCambiar != null) t.AlCambiar(); else Poner(); return Va(t) ? null : "Otro programa ya usa esa tecla. Elige otra.";
        }
        internal class Global : NativeWindow
        {
            readonly int id; readonly Action hacer; public bool Puesta;
            public Global(int id, uint mod, Keys k, Action hacer) { this.id = id; this.hacer = hacer; CreateHandle(new CreateParams()); Puesta = RegisterHotKey(Handle, id, mod | 0x4000, (uint)k); }
            public void Quitar() { try { if (Puesta) UnregisterHotKey(Handle, id); DestroyHandle(); } catch { } Puesta = false; }
            protected override void WndProc(ref Message m) { if (m.Msg == 0x0312 && (int)m.WParam == id) { try { hacer(); } catch (Exception ex) { App.Log("tecla", ex); } return; } base.WndProc(ref m); }
        }
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    }
}
