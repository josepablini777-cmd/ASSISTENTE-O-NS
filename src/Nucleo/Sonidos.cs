// Sonidos de las skins: WAV con SoundPlayer y MP3 (o con mezcla/volumen) con el MediaPlayer de WPF, como Sonido-De.
// OGG no funciona: hay que convertirlo a WAV.
using System;
using System.Collections.Generic;
using System.Media;

namespace Exe
{
    public static class Sonidos
    {
        static readonly List<System.Windows.Media.MediaPlayer> reproductores = new List<System.Windows.Media.MediaPlayer>();
        public static int Ultimo;   // cuándo sonó el último (algunas skins no hablan encima de otro sonido)
        // true mientras pasa algo que ha salido solo (frase suelta, charla que ha empezado sola): con el ajuste SonidosAzar apagado, no suena
        public static bool Azar;
        public static bool Mudo => !App.Sonido || (Azar && !App.Aj.SonidosAzar);
        public static void Sistema(SystemSound s) { if (Mudo) return; try { s.Play(); } catch { } }

        public static void De(string skin, string clave)
        {
            if (Mudo || !App.Skins.TryGetValue(skin ?? "", out var k)) return;
            var tabla = k.Dic("Sonidos");
            if (!tabla.TryGetValue(clave, out var lista)) return;
            Archivo(App.Azar(D.Lista(lista)), k.B("Mezclar"));
        }
        public static void Archivo(string rel, bool mezclar = false)
        {
            if (Mudo || string.IsNullOrEmpty(rel)) return;
            Ultimo = App.Ahora;
            if (App.Aj.Volumen <= 0) return;   // no se va a oír: abrir un reproductor por sonido cuesta y era parte del lag
            try
            {
                var ruta = App.Ruta(rel);
                if (ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || mezclar || App.Aj.Volumen < 100)
                {
                    // los mp3 (y las skins que mezclan) suenan con el reproductor de Windows: pueden sonar a la vez
                    var mp = new System.Windows.Media.MediaPlayer();
                    mp.Open(new Uri(ruta)); mp.Volume = Math.Max(0.0, Math.Min(1.0, App.Aj.Volumen / 100.0)); mp.Play();
                    reproductores.Add(mp);
                    if (reproductores.Count > 12) { reproductores[0].Close(); reproductores.RemoveAt(0); }
                }
                else new SoundPlayer(ruta).Play();
            }
            catch (Exception ex) { App.Log("sonido " + rel, ex); }
        }
        // corta todo lo que esté sonando (SALTAR de las intros, cambio de skin)
        public static void Callar()
        {
            foreach (var mp in reproductores) try { mp.Stop(); mp.Close(); } catch { }
            reproductores.Clear();
        }
    }
}
