// =====================================================================
//  Música: los mandos para quien no es su ventana (SeaDrive cuando le hablas: Nucleo\Obedecer.cs). Valen para tu música y para YouTube Music.
// =====================================================================
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Exe
{
    public static partial class Musica
    {
        static bool YtUsable => YtV != null && YtV.Listo;
        // con límite: si la web está cambiando de página puede no contestar nunca
        static async Task<string> YtJs(string s) { try { var ta = YtV.Js(s); if (await Task.WhenAny(ta, Task.Delay(4000)) != ta) return ""; var r = await ta; return r == null ? "" : new JavaScriptSerializer().Deserialize<object>(r) as string ?? ""; } catch (Exception ex) { App.Log("Musica.YtJs", ex); return ""; } }
        static async Task<bool> Hasta(Func<bool> c, int ms) { int t = Environment.TickCount; while (!c()) { if (unchecked(Environment.TickCount - t) > ms) return false; await Task.Delay(150); } return true; }

        public static void Pausa() { if (sonando) PlayPausa(); else if (ytSuena) { PausarYt(); DevolverSkin(); RepintarYt(); } }
        public static async Task<bool> Seguir()
        {
            if (Sonando) return true;
            if (YtUsable && YtAhora.Id != "") { YtV.Despertar(); await YtJs("(function(){var v=document.querySelector('video');if(v)v.play();return ''})()"); return await Hasta(() => ytSuena, 5000); }
            if (Actual == null) { Mostrar(); if (Vista == null || Vista.Count == 0) return false; }
            PlayPausa(); return sonando;
        }
        public static async Task<bool> Otra(int d)
        {
            if (!sonando && YtUsable && YtAhora.Id != "") { YtV.Despertar(); return await YtJs("(function(){var b=document.querySelector('ytmusic-player-bar ." + (d > 0 ? "next" : "previous") + "-button');if(!b)return '';(b.querySelector('button')||b).click();return 'si'})()") == "si"; }
            if (Cola == null) return false; if (d > 0) Siguiente(false); else Anterior(); return true;
        }
        /// si la tienes en tu carpeta, la pone (todas las que cuadren, seguidas). Devuelve cuál suena, o null
        public static string PonerMia(string que)
        {
            var ps = Voz.Limpia(que).Split(' ').Where(p => p.Length > 2 && p != "los" && p != "las" && p != "del" && p != "una").ToArray(); if (ps.Length == 0 || Todas == null) return null;
            var l = Todas.Where(c => { var t = Voz.Limpia(c.Titulo + " " + c.Artista); return ps.All(p => t.Contains(p)); }).ToList(); if (l.Count == 0) return null;
            TocarLista(l, 0); return Actual == null ? null : (string.IsNullOrEmpty(Actual.Artista) ? "" : Actual.Artista + " - ") + Actual.Titulo;
        }
        // de lo que sale en la búsqueda, lo que más palabras tenga de lo pedido, mejor si es «Canción» (sin esto salían versiones y un bucle de 12 horas); a igualdad, lo de más arriba
        static string Mejor(string que) => "(function(ps){if(location.pathname!='/search')return '';var n=function(t){return (t||'').toLowerCase().normalize('NFD').replace(/[\\u0300-\\u036f]/g,'')},m='',mp=-1;var l=[].slice.call(document.querySelectorAll('ytmusic-search-page a[href*=\"watch?v=\"]'),0,24);l.forEach(function(a){var f=a.closest('ytmusic-responsive-list-item-renderer,ytmusic-card-shelf-renderer');var t=n((f||a).textContent.replace(/\\s+/g,' ').slice(0,170)),p=0;ps.forEach(function(x){if(t.indexOf(n(x))>=0)p++});if(/karaoke|tribute|cover|metallized|8 bit|nightcore|slowed|sped up|remix|en vivo|en directo|\\blive\\b|reimagined|rocks new year/.test(t)&&!/karaoke|cover|8 bit|nightcore|slowed|sped|remix|vivo|directo|live/.test(n(ps.join(' '))))p-=0.5;if(/\\d:\\d\\d:\\d\\d/.test(t))p-=1;if(/(cancion|song) •/.test(t))p+=0.3;if(p>mp){mp=p;m=a.href}});return m})(" + new JavaScriptSerializer().Serialize(que.Split(' ').Where(p => p.Length > 1).ToArray()) + ")";
        /// busca en YouTube Music y pone lo primero que sale. Devuelve qué suena, "" si no ha podido, o "cookies"
        public static async Task<string> PonerDeYt(string que)
        {
            Mostrar(); if (!modoYt || YtV == null) Modo(true); if (!await Hasta(() => YtProblema != "" || YtUsable && !ytArrancando, 60000) || !YtUsable) return "";
            await Hasta(() => YtV == null || YtV.Direccion.Contains("music.youtube") || YtV.Direccion.Contains("consent."), 15000); if (!YtUsable) return ""; if (YtV.Direccion.Contains("consent.")) return "cookies";   // la primera vez Google pregunta: eso lo contesta la persona
            var antes = YtAhora.Id; string va = ""; var url = "https://music.youtube.com/search?q=" + Uri.EscapeDataString(que); YtV.Ir(url);
            for (int i = 0; i < 60 && va == ""; i++) { await Task.Delay(250); if (!YtUsable) return ""; if (YtV.Direccion.Contains("consent.")) return "cookies"; va = await YtJs(Mejor(que)); }
            await Task.Delay(700); if (YtUsable) { var otra = await YtJs(Mejor(que)); if (otra != "") va = otra; }   // la página va saliendo a trozos
            var id = IdDe(va); if (id == "") return ""; YtV.Ir("https://music.youtube.com/watch?v=" + id); bool Va() => ytSuena && YtAhora.Titulo != "" && (YtAhora.Id == id || YtAhora.Id != antes);   // a veces cambia el vídeo por su canción: otro id
            for (int i = 0; i < 4 && !await Hasta(Va, 4000); i++) await YtJs("(function(){var v=document.querySelector('video');if(v&&v.paused&&location.pathname=='/watch')v.play();return ''})()");   // si se queda en pausa, play
            return YtAhora.Titulo == "" || !ytSuena ? "" : YtAhora.Titulo + (YtAhora.Artista != "" ? " - " + YtAhora.Artista : "");
        }
    }
}
