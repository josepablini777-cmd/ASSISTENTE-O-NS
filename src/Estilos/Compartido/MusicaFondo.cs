// Canción de fondo de una skin (Teto-Musica-On / Tetra-Musica-On de c00lgui): MediaPlayer que se repite al acabar, sigue el volumen
// de los ajustes y se calla si quitas el sonido o suena la música del usuario.
using System;
using System.Windows.Media;

namespace Exe
{
    public class MusicaFondo
    {
        string rel; double basev; MediaPlayer mp;
        public MusicaFondo(string rutaRelativa, double volumenBase) { rel = rutaRelativa; basev = volumenBase; }
        public bool Activa => mp != null;
        public double Factor = 1.0;   // multiplicador del volumen (p. ej. más baja en un momento del juego, fundidos)
        double Vol => Math.Max(0.0, Math.Min(1.0, basev * Factor * App.Aj.Volumen / 100.0));

        /// mientras suene esta, las demás se callan solas (la de instalar la IA: PaginaElegir)
        public static MusicaFondo Unica; bool Tapada => Unica != null && Unica != this;
        public string Ruta => rel;
        public double Base { get { return basev; } set { basev = value; } }
        public bool Repetir = true;                 // false: no vuelve a empezar al acabar
        public TimeSpan Inicio = TimeSpan.Zero;     // posición con la que arranca On()
        public MediaPlayer Reproductor => mp;       // para casos raros (puede ser null)
        /// el volumen que debería tener ahora
        public double VolumenActual => Vol;
        public TimeSpan Posicion
        {
            get { try { return mp != null ? mp.Position : TimeSpan.Zero; } catch { return TimeSpan.Zero; } }
            set { try { if (mp != null) mp.Position = value; } catch { } }
        }
        public TimeSpan? Duracion
        {
            get { try { return mp != null && mp.NaturalDuration.HasTimeSpan ? (TimeSpan?)mp.NaturalDuration.TimeSpan : null; } catch { return null; } }
        }
        public void Reiniciar() { if (mp != null) { try { mp.Position = TimeSpan.Zero; mp.Play(); } catch { } } }
        /// cambia de canción: misma ruta = no hace nada; si no, para la actual y arranca la nueva (si procede)
        public void Cambiar(string rutaRelativa)
        {
            if (rutaRelativa == rel && mp != null) return;
            Off(); rel = rutaRelativa; On();
        }

        public void On()
        {
            if (!App.Sonido || Musica.Sonando || Tapada || mp != null) return;
            try
            {
                var m = new MediaPlayer(); m.Open(new Uri(App.Ruta(rel))); m.Volume = Vol;
                if (Inicio > TimeSpan.Zero) m.Position = Inicio;
                m.Play(); mp = m;
            }
            catch { mp = null; }
        }
        public void Off()
        {
            if (mp != null) { try { mp.Stop(); mp.Close(); } catch { } mp = null; }
        }
        /// llamar cada tick: arranca, ajusta el volumen, repite al acabar, o se calla
        public void Tick()
        {
            if (!App.Sonido || Tapada) { Off(); return; }
            if (mp == null) { On(); return; }
            try
            {
                if (Math.Abs(mp.Volume - Vol) > 0.01) mp.Volume = Vol;
                if (Repetir && mp.NaturalDuration.HasTimeSpan && mp.Position >= mp.NaturalDuration.TimeSpan - TimeSpan.FromMilliseconds(120)) { mp.Position = TimeSpan.Zero; mp.Play(); }
            }
            catch { }
        }
    }
}
