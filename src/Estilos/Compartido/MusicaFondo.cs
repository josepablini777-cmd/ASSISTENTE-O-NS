// Canción de fondo de una skin (Teto-Musica-On / Tetra-Musica-On de c00lgui): MediaPlayer que se repite al acabar, sigue el volumen
// de los ajustes y se calla si quitas el sonido o suena la música del usuario.
using System;
using System.Windows.Media;

namespace Exe
{
    public class MusicaFondo
    {
        readonly string rel; readonly double basev; MediaPlayer mp;
        public MusicaFondo(string rutaRelativa, double volumenBase) { rel = rutaRelativa; basev = volumenBase; }
        public bool Activa => mp != null;
        double Vol => Math.Max(0.0, Math.Min(1.0, basev * App.Aj.Volumen / 100.0));

        public void On()
        {
            if (!App.Aj.Sonido || Musica.Sonando || mp != null) return;
            try { var m = new MediaPlayer(); m.Open(new Uri(App.Ruta(rel))); m.Volume = Vol; m.Play(); mp = m; }
            catch { mp = null; }
        }
        public void Off()
        {
            if (mp != null) { try { mp.Stop(); mp.Close(); } catch { } mp = null; }
        }
        /// llamar cada tick: arranca, ajusta el volumen, repite al acabar, o se calla
        public void Tick()
        {
            if (!App.Aj.Sonido) { Off(); return; }
            if (mp == null) { On(); return; }
            try
            {
                if (Math.Abs(mp.Volume - Vol) > 0.01) mp.Volume = Vol;
                if (mp.NaturalDuration.HasTimeSpan && mp.Position >= mp.NaturalDuration.TimeSpan - TimeSpan.FromMilliseconds(120)) { mp.Position = TimeSpan.Zero; mp.Play(); }
            }
            catch { }
        }
    }
}
