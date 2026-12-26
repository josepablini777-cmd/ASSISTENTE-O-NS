// "No molestar" (desde el icono del reloj): durante un rato el panel no hace ruido ni habla solo.
//   - ningún sonido de las skins (Sonidos.Mudo) ni su música de fondo (MusicaFondo)
//   - ni frases sueltas ni charlas que empiezan solas (IdleTick)
//   - ni globos junto al reloj (Bandeja.Globo)
// Lo que pide el usuario (clics, herramientas, su música) sigue funcionando. No se guarda: al cerrar el programa se quita.
using System;
using System.Windows.Forms;

namespace Exe
{
    public static class NoMolestar
    {
        static DateTime? hasta;          // null = apagado; DateTime.MaxValue = hasta que se quite
        static Timer reloj;
        public static event Action Cambio;

        public static bool Activo => hasta != null && DateTime.Now < hasta.Value;
        public static bool SinFin => hasta == DateTime.MaxValue;

        /// minutos = 0: hasta que lo quite el usuario
        public static void Poner(int minutos)
        {
            hasta = minutos <= 0 ? DateTime.MaxValue : DateTime.Now.AddMinutes(minutos);
            if (reloj == null) { reloj = new Timer { Interval = 5000 }; reloj.Tick += (s, e) => { if (hasta != null && !Activo) Quitar(); }; }
            reloj.Start();
            Sonidos.Callar();
            try { App.Panel?.CallarYa(); } catch (Exception ex) { App.Log("no molestar", ex); }
            Avisar();
        }

        // silencio de noche (ajuste SilencioNoche: 0 = no; 22, 23 o 24 = desde esa hora hasta las 8). Se pone una vez cada noche: si lo quitas, esa noche ya no vuelve
        public static Func<DateTime> PruebaAhora; static DateTime nochePuesta; static Timer noche;
        public static void AlArrancar() { if (noche == null) { noche = new Timer { Interval = 30000 }; noche.Tick += (s, e) => { try { Revisar(); } catch (Exception ex) { App.Log("silencio de noche", ex); } }; } noche.Start(); Revisar(); }
        public static void Revisar()
        {
            int h = App.Aj.SilencioNoche; if (h == 0) { nochePuesta = DateTime.MinValue; return; } var ya = PruebaAhora?.Invoke() ?? DateTime.Now; var acaba = ya.Hour < 8 ? ya.Date.AddHours(8) : ya.Date.AddDays(1).AddHours(8);
            if (!(ya.Hour < 8 || h < 24 && ya.Hour >= h) || nochePuesta == acaba) return; nochePuesta = acaba; if (Activo) return; Poner((int)Math.Ceiling((acaba - ya).TotalMinutes));
        }

        public static void Quitar()
        {
            if (hasta == null) return;
            hasta = null; reloj?.Stop();
            Avisar();
        }

        static void Avisar() { try { Cambio?.Invoke(); } catch (Exception ex) { App.Log("no molestar", ex); } }

        /// "hasta las 18:30" / "hasta que lo quites"
        public static string Hasta => !Activo ? "" : SinFin ? "hasta que lo quites" : "hasta las " + hasta.Value.ToString("HH:mm");
    }
}
