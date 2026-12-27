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
        static async Task<bool> Hasta(Func<bool> c, int ms) { int t = App.Ahora; while (!c()) { if (unchecked(App.Ahora - t) > ms) return false; await Task.Delay(150); } return true; }

        public static void Pausa() { if (Radio.Suena) Radio.Parar(); if (sonando) PlayPausa(); else if (ytSuena) { PausarYt(); DevolverSkin(); RepintarYt(); } }
        public static async Task<bool> Seguir()
        {
            if (Sonando) return true;
            if (YtUsable && YtAhora.Id != "") { YtV.Despertar(); await YtJs("(function(){var v=document.querySelector('video');if(v)v.play();return ''})()"); return await Hasta(() => ytSuena, 5000); }
            if (Actual == null) { Mostrar(); if (Vista == null || Vista.Count == 0) return false; }
            PlayPausa(); return sonando;
        }
        // YouTube Music tiene dos diseños y los reparte al azar (dic. 2026): en el nuevo (ytmusic-wiz-player-controls) no existe el botón de siempre; la cola de al lado es igual en los dos
        static string Saltar(int d) => "(function(d){var b=document.querySelector('ytmusic-player-bar .'+(d>0?'next':'previous')+'-button');if(b){(b.querySelector('button')||b).click();return 'si'}var l=[].slice.call(document.querySelectorAll('ytmusic-player-queue-item')).filter(function(x){return !x.closest('#counterpart-renderer')}),i=l.findIndex(function(x){return x.hasAttribute('selected')}),o=i<0?null:l[i+d];if(i==0&&d<0){var v=document.querySelector('video');if(v){v.currentTime=0;return 'si'}}var p=o&&o.querySelector('ytmusic-play-button-renderer');if(!p)return 'no';p.click();return 'si'})(" + d + ")";
        /// salta a ese segundo de lo que suene, sea tuyo o de YouTube Music (un clic en LETRA ENTERA)
        public static void SaltarA(double seg) { if (!sonando && YtUsable && YtAhora.Id != "") _ = YtJs("(function(){var p=document.getElementById('movie_player');if(p&&p.seekTo)p.seekTo(" + Math.Max(0, seg).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ",true);return ''})()"); else Saltar(seg); }
        public static async Task<bool> Otra(int d)
        {
            if (!sonando && YtUsable && YtAhora.Id == "" && Cola == null) await Hasta(() => !YtUsable || YtAhora.Id != "", 5000);   // la web aún no ha dicho qué suena
            if (!sonando && YtUsable && YtAhora.Id != "")
            {
                // con la página lenta el botón tarda en salir o la web no contesta: se insiste un rato. "si" = pulsado; "no" = aún no está; "" = sin respuesta (quizá sí lo ha pulsado: antes de repetir se mira si cambia)
                YtV.Despertar(); var antes = YtAhora.Id; int t = App.Ahora;
                while (YtUsable && unchecked(App.Ahora - t) < 15000)
                {
                    var r = await YtJs(Saltar(d)); if (r == "si") return true;
                    if (r == "" && await Hasta(() => YtAhora.Id != "" && YtAhora.Id != antes, 4000)) return true; await Task.Delay(400);
                }
                return false;
            }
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
        static string Mejor(Pedido.Musica_ q) => "(function(ps,re,no,ev){if(location.pathname!='/search')return '';var n=function(t){return (t||'').toLowerCase().normalize('NFD').replace(/[\\u0300-\\u036f]/g,'')},pl=function(t){return ' '+t.replace(/0/g,'o').replace(/1/g,'i').replace(/3/g,'e').replace(/4/g,'a').replace(/[^\\p{L}\\p{N}]+/gu,' ').replace(/cool ?kidd?/g,'coolkid')},hay=function(t,x){return t.indexOf(x.length>3?x:' '+x)>=0},m='',mp=-99;var l=[].slice.call(document.querySelectorAll('ytmusic-search-page a[href*=\"watch?v=\"]'),0,24);l.forEach(function(a){var f=a.closest('ytmusic-responsive-list-item-renderer,ytmusic-card-shelf-renderer');var t=n((f||a).textContent.replace(/\\s+/g,' ').slice(0,170)),p=0,u=pl(t);ps.forEach(function(x){if(hay(u,x))p++});re.forEach(function(x){if(hay(u,x))p+=0.2});no.forEach(function(x){if(hay(u,x))p-=2});if(ev.length>3&&u.indexOf(ev)>=0)p-=3;if(/karaoke|tribute|cover|metallized|8 bit|nightcore|slowed|sped up|remix|en vivo|en directo|\\blive\\b|reimagined|rocks new year/.test(t)&&!/karaoke|cover|8 bit|nightcore|slowed|sped|remix|vivo|directo|live/.test(ps.join(' ')))p-=0.5;if(/\\d:\\d\\d:\\d\\d/.test(t))p-=1;if(/(cancion|song) •/.test(t))p+=0.3;if(p>mp){mp=p;m=a.href+'\\n'+t}});return m})(" + string.Join(",", new object[] { q.Fuertes, q.Resto, q.No, q.Evita }.Select(new JavaScriptSerializer().Serialize)) + ")";
        /// busca en YouTube Music y pone lo que mejor cuadre; si a lo que sale le falta algo importante de lo pedido, mira también en YouTube (allí están los temas de juegos que YouTube Music esconde). Devuelve qué suena, "" si no ha podido, o "cookies"
        public static async Task<string> PonerDeYt(Pedido.Musica_ q)
        {
            Mostrar(); if (!modoYt || YtV == null) Modo(true); if (!await Hasta(() => YtProblema != "" || YtUsable && !ytArrancando, 60000) || !YtUsable) return "";
            await Hasta(() => YtV == null || YtV.Direccion.Contains("music.youtube") || YtV.Direccion.Contains("consent."), 15000); if (!YtUsable) return ""; if (YtV.Direccion.Contains("consent.")) return "cookies";   // la primera vez Google pregunta: eso lo contesta la persona
            var antes = YtAhora.Id; string va = ""; var url = "https://music.youtube.com/search?q=" + Uri.EscapeDataString(q.Texto); YtV.Ir(url);
            for (int i = 0; i < 60 && va == ""; i++) { await Task.Delay(250); if (!YtUsable) return ""; if (YtV.Direccion.Contains("consent.")) return "cookies"; va = await YtJs(Mejor(q)); }
            await Task.Delay(700); if (YtUsable) { var otra = await YtJs(Mejor(q)); if (otra != "") va = otra; }   // la página va saliendo a trozos
            var id = IdDe(va.Split('\n')[0]); var ti = va.Contains("\n") ? va.Split('\n')[1] : ""; int fa = Pedido.Faltan(q, ti).Length;
            if ((id == "" || fa > 0 || q.Evita.Length > 3 && Pedido.Plano(ti).Contains(q.Evita)) && Motor.Yt != "") { var (id2, ti2) = await Obedecer.Buscar(q, true); if (id2 != "" && Pedido.Puntos(q, ti2) > Pedido.Puntos(q, ti) + 0.5 && (fa < q.Fuertes.Length || Pedido.Faltan(q, ti2).Length == 0)) id = id2; if (!YtUsable) return ""; } if (id == "") return ""; YtV.Ir("https://music.youtube.com/watch?v=" + id); bool Va() => ytSuena && YtAhora.Titulo != "" && (YtAhora.Id == id || YtAhora.Id != antes);   // a veces cambia el vídeo por su canción: otro id
            for (int i = 0; i < 4 && !await Hasta(Va, 4000); i++) await YtJs("(function(){var v=document.querySelector('video');if(v&&v.paused&&location.pathname=='/watch')v.play();return ''})()");   // si se queda en pausa, play
            return YtAhora.Titulo == "" || !ytSuena ? "" : YtAhora.Titulo + (YtAhora.Artista != "" ? " - " + YtAhora.Artista : "");
        }
    }
}
