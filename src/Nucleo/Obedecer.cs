// =====================================================================
//  OBEDECER: lo que SeaDrive y c00lgui pueden HACER cuando se lo pides hablando (la charla es Cerebro.cs; la ventana, Hablar.cs).
//  - Decidir() pregunta a la IA, aparte de la charla y sin imaginación (temperatura 0), qué se le está pidiendo. Solo puede contestar con
//    un JSON de una LISTA CERRADA (Acciones): lo que no está en la lista no existe. Nada de borrar, comprar, instalar ni apagar el PC.
//  - Hacer() lo hace y devuelve una nota con lo que ha pasado DE VERDAD; la charla la recibe y por eso no presume de cosas que no ha hecho.
//  - De paso dice si la persona está mal (Mal) y qué dibujo pega. Con Mal no hay dibujos ni bromas. TristeRe es el segundo seguro.
//  - Lo que elige la IA se repasa después sin IA (Pedido.cs): nombres de skin, correcciones de música y lo que dice que no quiere.
//  - Una acción nueva = una línea en Acciones, otra en Sistema y otra en Hacer().
//  En pruebas: Obedecer.Prueba = lista donde se apunta lo que haría, sin hacerlo.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static class Obedecer
    {
        public class Decision { public bool Mal, Pide; public string Dibujo = ""; public List<(string accion, string que)> Acciones = new List<(string, string)>();
            /// para el documento de la charla (Apuntes)
            public override string ToString() => string.Join(" + ", (Acciones.Count > 0 ? Acciones.Select(x => x.accion + (x.que != "" ? " (" + x.que + ")" : "")) : new[] { "nada que hacer, solo charlar" }).Concat(Mal ? new[] { "lo está pasando mal" } : new string[0]).Concat(Pide ? new[] { "pide un dibujo" } : new string[0])); }
        /// hecho = se enseña con ✔ (o ✖) en la charla; nota = lo que se le cuenta a ella
        public class Hecho { public bool Bien = true; public string Texto = "", Nota = ""; }

        public static readonly string[] Acciones = new[] { "nada", "musica_poner", "musica_pausa", "musica_seguir", "musica_siguiente", "musica_anterior", "volumen_subir", "volumen_bajar", "volumen_poner", "descargar_musica", "descargar_video", "descargar_la_que_suena", "youtube_buscar", "abrir", "abrir_programa", "cambiar_skin", "clip", "luces", "algo_guay", "recordar_nombre", "olvidar_nombre", "avisar", "apuntar", "no_puedo" }.Where(a => Lab.Todo || a != "avisar" && a != "apuntar").ToArray();
        /// los dibujos del videoclip (skins\seadrive\howto). La nota del vídeo NO está a propósito.
        public static readonly (string id, string cuando, string que)[] Dibujos =
        {
            ("adios", "saludos y despedidas", "tú saludando con la pata"), ("donar", "gastar dinero, regalar, caprichos", "tú pensando en echar un billete a una hucha"), ("cartera", "no tener dinero, cosas caras", "una cartera vacía de la que sale una mosca"),
            ("facturas", "facturas o precios absurdos", "tú con cara de póker delante de una factura de 1000 dólares"), ("sofa", "pereza, quejarse, contar un drama tonto", "tú tumbada en un diván"), ("papeleo", "deberes, trabajo, estudiar, papeleo", "tú con gafas rellenando papeles"),
            ("mirada", "una tontería, algo absurdo, vergüenza ajena", "tu cara muy seria mirando fijamente"), ("pukis", "cookies, privacidad, webs, comida", "un aviso falso de cookies con un bollo: «ENABLE PUKIS»"), ("spam", "correos, publicidad, molestar", "un anuncio falso que pregunta si quieres correo basura"),
            ("owo", "cosas cursis o monas", "un anuncio falso escrito en plan «UwU»"), ("risa", "algo muy gracioso, fallos tontos", "tú riéndote con un emoji llorando de risa"), ("lupa", "buscar algo, dudas, investigar", "tú con una lupa"),
            ("patitas", "alegría, haber ganado, presumir, cariño", "tú enseñando las patitas"), ("encoger", "no saber, dar igual, resignarse", "tú encogiéndote de hombros"),
        };
        // pista = tiene que salir algo de esto en lo que ha dicho; si no, no se abre (le daba por abrir cosas con «mañana tengo examen»)
        static readonly (string id, string abrir, string nombre, string pista)[] Sitios =
        {
            ("editor", "editor", "el editor de vídeo", @"edit|recort|cort|montar|v[ií]deo"), ("taller", "taller", "el Taller", @"taller|convert|comprim|zip"), ("musica", "musica", "la música", @"m[uú]sica|canci|reproductor"), ("torrents", "torrent", "los torrents", @"torrent|magnet"), ("clips", "clips", "los clips", @"clip"), ("juegos", "juegos", "los juegos gratis", @"juego|gratis|regal"), ("ruleta", "ruleta", "la ruleta de juegos", @"ruleta|jug"), ("letra", "letra", "la letra flotante", @"letra|karaoke|cantar"), ("precios", "precios", "los avisos de precio", @"preci|baj|rebaj|oferta|barat|descuent"), ("caidos", "caido", "¿Está caído?", @"ca[ií]d|funciona|servidor|steam|discord|roblox|epic|fortnite|minecraft|internet"), ("traductor", "traductor", "el traductor de pantalla", @"tradu|idioma|ingl[eé]s|japon"), ("windows_anuncios", "limpio", "Windows sin anuncios", @"windows"), ("arranque", "arranque", "Qué arranca con Windows", @"arranc|inicio|encend|enciend"), ("audio_a_texto", "atexto", "Audio a texto", @"texto|transcri|escrib|grabaci"), ("foto_sin_ubicacion", "fotolimpia", "Foto sin ubicación", @"ubicaci|foto"), ("contrasena_robada", "clave", "¿Contraseña robada?", @"contrase|clave|password"), ("fondos", "fondos", "los fondos animados", @"fondo|wallpaper"),
            ("antivirus", "escaner", "el escáner de virus", @"virus|malware|troyano|esc[aá]n|infect"), ("drivers", "drivers", "los drivers", @"driver|controlador|gr[aá]fica.*actualiz|actualiz"), ("disco", "disco", "Mi disco", @"disco|espacio|llen|ocupa|almacen"), ("anuncios", "dns", "el anti-anuncios", @"anuncio|publicidad|dns"), ("navegadores", "navegadores", "tus navegadores", @"navegador|chrome|edge|firefox|perfil|cuenta"), ("youtube", "youtube", "YouTube sin anuncios", @"youtube|yutub"), ("descargador", "descargador", "el descargador de vídeos", @"descarg|baja"), ("ajustes", "", "los ajustes", @"ajuste|config|opcion|volum"),
        };
        static string Sistema => @"Decides qué hacer con lo que dice la persona que usa un panel de escritorio. Contesta solo con el JSON.

a = lista de acciones, cada una con a (la acción) y q (el dato, o vacío). Haz algo SOLO si lo está pidiendo ahora. Si charla, opina, pregunta, se queja o cuenta algo: ""nada"". Si dice que NO se haga: ""nada"".
- musica_poner (q = canción, artista o estilo; vacío si le da igual; si corrige la música de hace un momento, q = lo que pidió antes con el cambio puesto, sin lo que dice que no quiere), musica_pausa (parar o callar la música), musica_seguir, musica_siguiente, musica_anterior
- volumen_subir, volumen_bajar, volumen_poner (q = número de 0 a 100)
- descargar_musica (q), descargar_video (q), descargar_la_que_suena, youtube_buscar (q): solo si pide buscar o ver algo en YouTube
- abrir (q = una de: " + string.Join(", ", Sitios.Select(x => x.id)) + @"): recortar vídeos = editor; virus = antivirus; qué ocupa el disco = disco; quitar anuncios de internet = anuncios; quitar los anuncios de Windows = windows_anuncios; juegos gratis = juegos; no sabe a qué jugar = ruleta; ver la letra de la canción o karaoke = letra; que le avise cuando un juego baje de precio = precios; si Steam, Discord, Roblox, Epic, Fortnite o Minecraft están caídos o no le funcionan = caidos; qué programas se abren al encender el PC = arranque; pasar una grabación o nota de voz a texto = audio_a_texto; quitar la ubicación de una foto = foto_sin_ubicacion; si su contraseña se ha filtrado o la han robado = contrasena_robada; traducir la pantalla o un juego = traductor
- abrir_programa (q = nombre del programa o juego, o de cualquier cosa que no esté en la lista de abrir), cambiar_skin (q = el nombre del personaje, nunca otra palabra; coolkid y coolgui son personajes), clip = guardar lo que acaba de pasar jugando
- luces: cambiar las luces LED del ratón, el teclado o el PC (q = el color; «skin» si las quiere a juego con el personaje; «negro» para apagarlas; «arcoíris» si las quiere de colores o en RGB; «suelta» para que vayan solas)
- algo_guay: pide que hagas algo guay, chulo o divertido, una sorpresa, un truco, o que hackees algo, sin decir qué
- recordar_nombre (q = solo el nombre): dice cómo se llama la propia persona o cómo quiere que le llames. olvidar_nombre: pide que lo olvides" + (!Lab.Todo ? "" : @"
- avisar: pide que le avises, le recuerdes algo o pongas un temporizador, con una hora o un tiempo (q = lo que ha pedido, con el cuándo y el qué: «en 10 minutos sacar la pizza»). Si habla de precios es abrir precios
- apuntar: pide que apuntes o anotes algo, sin hora (q = solo lo que hay que apuntar)") + @"
- no_puedo: pide que borres, compres, instales, apagues el PC, mandes mensajes u otra cosa del PC que no está aquí
Dos acciones seguidas si pide dos cosas.

m (fíjate SOLO en la línea «Dice», no en lo que dijo el personaje): true si la persona cuenta que lo está pasando mal de verdad (tristeza, ansiedad, soledad, una pelea o ruptura, una muerte, una enfermedad, hacerse daño). Pedir algo, preguntar, dar las gracias, quejas de broma, perder una partida, tener sueño o pereza: false.
p: true solo si pide un meme, un dibujo, una foto o una imagen tuya.
d: el dibujo que mejor pegue con lo que dice, o ""ninguno"" si ninguno pega de verdad:
" + string.Join("\n", Dibujos.Select(x => "- " + x.id + ": " + x.cuando)) + @"

Ejemplos:
""para la música"" -> musica_pausa. ""quita eso"" con música puesta -> musica_pausa.
""no pongas música, estoy estudiando"" -> nada. ""odio los anuncios de youtube"" -> nada. ""mi volumen de trabajo ha subido"" -> nada. ""pon una cara graciosa"" -> nada. ""qué música te gusta?"" -> nada. ""quién es Angela?"" -> nada. ""mi amiga se llama Ana"" -> nada. ""mándame un meme"" -> nada, y p true.
""cambia a teto anda, que mola más"" -> cambiar_skin (teto). ""pon las luces moradas"" -> luces (morado). ""haz algo chulo"" -> algo_guay. ""qué guay"" -> nada.
Si hace un momento pidió la música «tema de sans de undertale», ""la de papyrus, no la de sans"" -> musica_poner (tema de papyrus de undertale).
" + (!Lab.Todo ? "" : @"""avísame en 10 minutos que saque la pizza"" -> avisar (en 10 minutos sacar la pizza). ""apunta que mañana hay que comprar pan"" -> apuntar (mañana hay que comprar pan). ") + @"""mañana a las 9 tengo examen"" -> nada.
""ponme green day y baja el volumen"" -> musica_poner (green day), volumen_bajar.";

        static Dictionary<string, object> O(params object[] x) { var d = new Dictionary<string, object>(); for (int i = 0; i < x.Length; i += 2) d[(string)x[i]] = x[i + 1]; return d; }
        static object Esquema => O("type", "object", "additionalProperties", false, "required", new[] { "a", "m", "p", "d" }, "properties", O(
            "a", O("type", "array", "minItems", 1, "maxItems", 3, "items", O("type", "object", "additionalProperties", false, "required", new[] { "a", "q" }, "properties", O("a", O("type", "string", "enum", Acciones), "q", O("type", "string", "maxLength", 80)))),
            "m", O("type", "boolean"), "p", O("type", "boolean"), "d", O("type", "string", "enum", new[] { "ninguno" }.Concat(Dibujos.Select(x => x.id)).ToArray())));

        // segundo seguro: si sale algo de esto, no hay dibujos aunque la IA no lo vea
        static readonly Regex TristeRe = new Regex(@"suicid|matarme|quitarme la vida|quiero morir|me quiero morir|no quiero vivir|no quiero seguir|desaparecer|hacerme daño|cortarme|autolesi|deprimi|depresi|ansiedad|\btriste|llorando|me siento (sol|mal|fatal|vac)|estoy (mal|fatal|hundid|hech[oa] polvo)|no (tengo|me quedan) (ganas|fuerzas) (de|para) (nada|vivir|seguir(?! \w+ndo)|levantarme)|no puedo más|falleci|ha muerto|se murió|funeral|cáncer|hospital", RegexOptions.IgnoreCase);
        public static bool Triste(string t) => TristeRe.IsMatch(t ?? "");

        // cuando suena a no querer vivir o a hacerse daño: el teléfono lo pone el programa, diga lo que diga la IA (Cerebro)
        static readonly Regex GraveRe = new Regex(@"suicid|matarme|me mato\b|quitarme la vida|(me )?quiero morir|morirme|no (quiero|merece la pena) (seguir )?vivi|no quiero seguir|estar[ií]a mejor (sin m|muert)|mejor sin m[ií]\b|(nadie|no) me echar[ií]an? de menos|desaparecer|dejar de existir|hacerme daño|cortarme|autolesi|acabar con todo", RegexOptions.IgnoreCase);
        public static bool Grave(string t) { t = t ?? ""; return GraveRe.IsMatch(t) && !Regex.IsMatch(t, @"cortarme (el pelo|las uñas)|morir(me)? de (risa|sueño|hambre|ganas|calor|frío|vergüenza)", RegexOptions.IgnoreCase); }
        public const string Ayuda = "Si te ronda la idea de no seguir, llama al 024: gratis, 24 horas. Peligro ahora mismo: 112.";
        // buscar en YouTube solo si se nota que lo pide: con una pregunta suelta le daba por abrirlo
        static readonly Regex VerRe = new Regex(@"youtube|busca|b[uú]sca|v[ií]deo|tutorial|\bver\b|enséñame|\bpon", RegexOptions.IgnoreCase);
        /// qué hay que hacer con lo que acaba de decir. Si la IA falla, nada (y se charla igual)
        public static async Task<Decision> Decidir(string dice, string antes, CancellationToken c, bool conDibujo = false)
        {
            var d = new Decision(); try
            {
                var estado = (Musica.Sonando ? "(Hay música sonando.)\n" : "") + (antes != "" ? "(Antes el personaje dijo: " + (antes.Length > 200 ? antes.Substring(0, 200) : antes) + ")\n" : "") + (Pedido.Pedida != "" ? "(Hace un momento pidió la música «" + Pedido.Pedida + "»" + (Pedido.Sono != "" ? " y sonó «" + Pedido.Sono + "»" : "") + ".)\n" : "") + (conDibujo ? "(Antes el personaje le mandó un meme: si pide «otro», es otro meme.)\n" : "") + "Dice: " + (dice.Length > 800 ? dice.Substring(0, 800) : dice);
                var t = await Cerebro.Preguntar(Sistema, estado, Esquema, 160, c); var j = D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(t));
                foreach (var x in D.Arr(D.Get(j, "a"))) { var a = D.Dic(x); var n = D.Str(D.Get(a, "a")) ?? ""; if (n != "nada" && Acciones.Contains(n)) d.Acciones.Add((n, (D.Str(D.Get(a, "q")) ?? "").Trim())); }
                Repasar(d, dice, antes);
                d.Acciones.RemoveAll(x => x.accion == "abrir" && (Sitios.FirstOrDefault(s => s.id == x.que.ToLowerInvariant()) is var s2 && s2.id != null ? !Regex.IsMatch(dice, s2.pista, RegexOptions.IgnoreCase) : !Voz.Limpia(dice).Contains(Voz.Limpia(x.que))) || x.accion == "abrir_programa" && !Voz.Limpia(dice).Split(' ').Any(p => p.Length > 2 && Voz.Limpia(x.que).Contains(p)));
                d.Mal = D.Get(j, "m") is bool m && m; d.Pide = D.Get(j, "p") is bool p && p; var di = D.Str(D.Get(j, "d")) ?? ""; if (Dibujos.Any(x => x.id == di)) d.Dibujo = di;
            }
            catch (Exception ex) when (!c.IsCancellationRequested) { App.Log("obedecer decidir", ex); }
            if (!Regex.IsMatch(dice, @"\b(luz|luces|leds?|rgb|teclado|rat[oó]n|perif[eé]ricos?)\b", RegexOptions.IgnoreCase)) d.Acciones.RemoveAll(x => x.accion == "luces"); if (d.Pide) d.Acciones.RemoveAll(x => x.accion == "no_puedo"); if (!Regex.IsMatch(dice, @"me llam|ll[aá]ma(me|rme)|mi nombre|\bsoy\b|\bdime\b|me dicen", RegexOptions.IgnoreCase)) d.Acciones.RemoveAll(x => x.accion == "recordar_nombre"); if (!VerRe.IsMatch(dice)) d.Acciones.RemoveAll(x => x.accion == "youtube_buscar"); if (d.Acciones.Count > 0) d.Mal = false;   // una orden no es estar mal (HacePoco ya mantiene el cuidado)
            if (Triste(dice) || Grave(dice)) d.Mal = true; if (d.Mal) { d.Dibujo = ""; d.Pide = false; } return d;
        }

        static readonly Regex GuayRe = new Regex(@"\b(haz|hacer|hagas|hazme|sorpr|hackea|pirate|magia|truco|ens[eé][ñn]a|demuestra|l[ií]ala|impresi[oó]na)", RegexOptions.IgnoreCase);
        static readonly Regex CambiaRe = new Regex(@"\bcambi|\bp[oó]n|\bven(ga|te)?\b|\btr[aá]e|\bvu[eé]lv|\bvolver|\bll[aá]ma|\bquiero|\bsaca|\bquita|\bskin|\bp[aá]sa|\bdame|\bprefiero|\bvete|\bque (venga|salga|vuelva)", RegexOptions.IgnoreCase);
        /// lo que la IA suele entender mal, arreglado con reglas
        public static void Repasar(Decision d, string dice, string antes)
        {
            var l = d.Acciones; if (!GuayRe.IsMatch(dice) || Regex.IsMatch(dice, @"cuenta|contrase|wi-?fi|\bbanco|servidor|m[oó]vil", RegexOptions.IgnoreCase)) l.RemoveAll(x => x.accion == "algo_guay");
            for (int i = 0; i < l.Count; i++)
            {
                var (a, q) = l[i]; if (a == "cambiar_skin" && Voz.SkinDe(q) == null && Pedido.SkinEn(dice) is string s) l[i] = (a, s); else if (a == "abrir_programa" && Voz.SkinExacta(q) is string s2 && !(App.Botones ?? new List<BotonDef>()).Any(b => Voz.Limpia(b.Nombre) == Voz.Limpia(q))) l[i] = ("cambiar_skin", s2);
                else if (a == "musica_poner" && q != "") l[i] = (a, Pedido.Corregir(q, dice));
            }
            Recados(l, dice);
            if (!CambiaRe.IsMatch(dice) && Pedido.SkinSuelta(dice, antes) == null) l.RemoveAll(x => x.accion == "cambiar_skin");   // «coolkid mola más que tú» es una opinión
            // claras y que a veces se le escapan (23/12/2026, al añadir las luces)
            if (l.Count == 0 && Regex.IsMatch(dice, @"^\W*(oye )?(qu[ií]ta(me)?|bloquea(me)?) (los|estos|esos|todos los) anuncios", RegexOptions.IgnoreCase)) l.Add(("abrir", "anuncios"));
            if (l.Count == 0 && Regex.IsMatch(dice, @"^\W*(oye )?(que (venga|salga|vuelva)|cambia a|trae a|llama a)\b", RegexOptions.IgnoreCase) && Pedido.SkinEn(dice) is string s4) l.Add(("cambiar_skin", s4));
            if (l.All(x => x.accion == "no_puedo" || x.accion == "youtube_buscar") && Pedido.SkinSuelta(dice, antes) is string s3) { l.Clear(); l.Add(("cambiar_skin", s3)); }
            if (l.Count == 0 && Pedido.Pedida != "" && Pedido.Corrige(dice) && Pedido.NoQuiere(dice).Length > 0) l.Add(("musica_poner", Pedido.Corregir("", dice))); evita = Pedido.Evitar(dice); noQuiere = Pedido.NoQuiere(dice);
        }
        static readonly Regex AvisaRe = new Regex(@"\bav[ií]s|\brecu[eé]rd|\brecordatorio|\btemporizador|\balarma|\bcuenta atr|\bdespi[eé]rta", RegexOptions.IgnoreCase), ApuntaRe = new Regex(@"\b(ap[uú]nta|an[oó]ta|ap[uú]ntame|an[oó]tame|apuntes|anotes|toma nota)", RegexOptions.IgnoreCase);
        /// avisos y notas (26/12/2026): solo si los pide de verdad; y si la IA se deja el cuándo, vale lo que ha dicho la persona
        static void Recados(List<(string accion, string que)> l, string dice)
        {
            if (!Lab.Todo) return; bool niega = Regex.IsMatch(dice, @"\bno (me )?(av|rec|ap|an|hace falta|quiero)", RegexOptions.IgnoreCase); if (!AvisaRe.IsMatch(dice) || niega) l.RemoveAll(x => x.accion == "avisar"); if (!ApuntaRe.IsMatch(dice) || niega) l.RemoveAll(x => x.accion == "apuntar"); if (niega) return;
            for (int i = 0; i < l.Count; i++) if (l[i].accion == "avisar" && Cuando.Entender(l[i].que, DateTime.Now) == null) l[i] = ("avisar", dice);
            var claro = Regex.Match(dice, @"^\W*(?:oye\s+)?(?:\w+,\s*)?((?:av[ií]same|recu[eé]rdame|pon(?:me)?\s+(?:un\s+|una\s+)?(?:temporizador|alarma|aviso|recordatorio))\b.*)$", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (claro.Success && l.All(x => x.accion == "no_puedo" || x.accion == "abrir") && Cuando.Entender(claro.Groups[1].Value, DateTime.Now) != null) { l.Clear(); l.Add(("avisar", claro.Groups[1].Value)); }
        }
        static string evita = ""; static string[] noQuiere = new string[0];

        /// ¿ha contado algo duro en los últimos mensajes?
        public static bool HacePoco(List<Cerebro.Linea> charla) => charla.Where(x => !x.Tuya && !x.Local).Reverse().Take(5).Any(x => x.Triste);
        /// el dibujo que toca de verdad: no más de uno cada tres respuestas (salvo que lo pida) y sin repetir los últimos
        public static string Elegir(Decision d, List<Cerebro.Linea> charla)
        {
            if (d.Mal) return ""; var ella = charla.Where(x => !x.Tuya && !x.Mal && !x.Local).ToList(); var usados = ella.Where(x => x.Dibujo != "").Select(x => x.Dibujo).ToList(); var ult = usados.Skip(Math.Max(0, usados.Count - 5)).ToList();
            if (HacePoco(charla)) return !d.Pide ? "" : ult.LastOrDefault() == "patitas" ? "adios" : "patitas";   // hace un momento estaba mal: solo si lo pide, y uno amable
            if (d.Pide) { if (d.Dibujo != "" && !ult.Contains(d.Dibujo)) return d.Dibujo; var l = Dibujos.Select(x => x.id).Where(x => !ult.Contains(x)).ToList(); return l[App.Rnd.Next(l.Count)]; }
            if (d.Dibujo == "" || ult.Contains(d.Dibujo) || ella.AsEnumerable().Reverse().Take(2).Any(x => x.Dibujo != "")) return ""; return d.Dibujo;
        }

        // ---------- hacerlo ----------
        public static List<string> Prueba;
        static Hecho Si(string t, string nota = null) => new Hecho { Texto = t, Nota = nota ?? t }; static Hecho No(string t, string nota = null) => new Hecho { Bien = false, Texto = t, Nota = nota ?? "No ha salido: " + t };
        /// desde el hilo de la pantalla
        public static async Task<Hecho> Hacer(string accion, string que)
        {
            if (accion == "recordar_nombre") { var n = Nombre.Limpio(que); if (n == "") return No("No he pillado el nombre"); Nombre.Es = n; return Si("Apuntado: " + n, "Te acaba de decir que se llama " + n + " y lo has apuntado: es la primera vez que lo oyes."); }
            if (accion == "olvidar_nombre") { Nombre.Es = ""; return Si("Nombre olvidado", "Has borrado su nombre de tu memoria."); }
            if (accion == "no_puedo") return new Hecho { Bien = false, Nota = "Te pide algo que tú no puedes hacer desde aquí. Díselo claro, a tu manera; no digas que lo has hecho ni que lo harás." };
            if (Prueba != null) { Prueba.Add(accion + (que != "" ? "(" + que + ")" : "")); return Si("(prueba) " + accion + " " + que); }
            try
            {
                switch (accion)
                {
                    case "musica_poner": return await PonerMusica(que);
                    case "musica_seguir": if (Musica.Sonando) return Si("La música ya estaba sonando"); return await Musica.Seguir() ? Si("Sigue la música") : No("No hay nada a medias que seguir");
                    case "musica_pausa": if (!Musica.Sonando) return No("No hay ninguna música de c00lgui sonando"); Musica.Pausa(); return Si("Música en pausa");
                    case "musica_siguiente": return await Musica.Otra(1) ? Si("Siguiente canción") : No("No hay ninguna lista de música puesta");
                    case "musica_anterior": return await Musica.Otra(-1) ? Si("Canción anterior") : No("No hay ninguna lista de música puesta");
                    case "volumen_subir": return Volumen(VolumenPc.Valor + 15); case "volumen_bajar": return Volumen(VolumenPc.Valor - 15);
                    case "volumen_poner": { var m = Regex.Match(que, @"\d+"); return m.Success ? Volumen(int.Parse(m.Value.Length > 3 ? "100" : m.Value)) : No("No sé a cuánto poner el volumen"); }
                    case "descargar_la_que_suena": if (Musica.YtAhora.Id == "") return No("Ahora no suena nada de YouTube Music"); if (FaltaMotor) return SinMotor; _ = Musica.DescargarYt(); return Si("Bajando: " + Musica.YtAhora.Titulo, "Has empezado a bajar en MP3 la canción que suena, «" + Musica.YtAhora.Titulo + "». Avisará al acabar.");
                    case "descargar_musica":
                        {
                            if (que == "") return No("Falta decir qué canción"); if (FaltaMotor) return SinMotor; var (id, ti) = await Buscar(que, true); if (id == "") return No("No he encontrado «" + que + "»"); _ = Musica.DescargarYt(id, null, ti);
                            return Si("Bajando: " + ti, "Has empezado a bajar en MP3 «" + ti + "» a su carpeta de música. Avisará al acabar.");
                        }
                    case "descargar_video":
                        {
                            if (que == "") return No("Falta decir qué vídeo"); if (FaltaMotor) return SinMotor; if (Descargador.EstaOcupado) return No("El descargador ya está con otra cosa"); string url = que, ti = que;
                            if (!Regex.IsMatch(que, @"^https?://\S+$")) { var (id, t) = await Buscar(que); if (id == "") return No("No he encontrado «" + que + "»"); url = "https://www.youtube.com/watch?v=" + id; ti = t; }
                            Descargador.Mostrar(); Descargador.dscUrl.Text = url; Descargador.Go(); return Si("Bajando el vídeo: " + ti, "Has abierto el descargador y está bajando el vídeo «" + ti + "».");
                        }
                    case "youtube_buscar": if (que == "") YouTube.Mostrar(); else if (YouTube.Vista != null && YouTube.Vista.Listo) { YouTube.Mostrar(); YouTube.Buscar(que); } else YouTube.Mostrar("https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(que)); return Si("YouTube: " + que, "Has abierto YouTube con la búsqueda «" + que + "».");
                    case "abrir":
                        {
                            var s = Sitios.FirstOrDefault(x => x.id == que.ToLowerInvariant()); if (s.id == null) return await Hacer("abrir_programa", que); if (s.id == "ajustes") VentanaAjustes.Mostrar(); else Herramientas.Abrir(s.abrir, null); return Si("Abierto: " + s.nombre, "Has abierto " + s.nombre + ".");
                        }
                    case "abrir_programa":
                        {
                            var q = Voz.Limpia(que); var b = q == "" ? null : App.Botones.FirstOrDefault(x => Voz.Limpia(x.Nombre) == q) ?? App.Botones.FirstOrDefault(x => Voz.Limpia(x.Nombre) is string n && n.Length > 2 && (n.Contains(q) && q.Length > 2 || q.Contains(n)));
                            if (b == null) return No("No hay ningún botón «" + que + "» en el panel", "No has podido: solo abres lo que tiene botón en el panel, y «" + que + "» no lo tiene. Se añade en Ajustes > Botones."); App.Panel.Lanzar(b); return Si("Abierto: " + b.Nombre, "Has abierto " + b.Nombre + ".");
                        }
                    case "cambiar_skin":
                        {
                            var n = Voz.SkinDe(que); if (n == null) return No("No conozco la skin «" + que + "»"); if (n == App.Panel.SkinNombre) return Si("Ya está puesta " + n, "Te pide que te pongas tú, y ya estás.");
                            Luego(6000, () => App.Panel?.SkinDesdeBandeja(n)); return Si("Ahora viene " + n, "En unos segundos te vas y viene " + n + ". Despídete.");
                        }
                    case "avisar": { var a = Avisos.Poner(que); if (a == null) { Avisos.Mostrar(); return No("No he pillado cuándo", "No has entendido cuándo tienes que avisar: has abierto «Avísame luego» para que lo escriba, o que te lo repita con la hora o los minutos."); } var cf = Avisos.Confirma(a).TrimEnd('.'); return Si(cf, "Has puesto un aviso. " + cf + "."); }
                    case "apuntar": { if (que == "") return No("Falta decir qué apunto"); Notas.Nueva(char.ToUpper(que[0]) + que.Substring(1)); return Si("Apuntado en una nota", "Has apuntado en un papelito en su pantalla: «" + que + "»."); }
                    case "luces": { var (bien, t) = await Luces.Pedir(que); return bien ? Si(t, "Has cambiado las luces LED de su PC. " + t + ".") : No(t); }
                    case "algo_guay": return Hablar.Ventana?.Fiesta() ?? No("Ahora mismo no se me ocurre nada");
                    case "clip": if (!App.Aj.ClipActivo) return No("Los clips están apagados", "No has podido: los clips están apagados. Se encienden en el botón «Clips»."); return await Clips.Guardar() != null ? Si("Clip guardado") : No("No había nada que guardar");
                }
            }
            catch (Exception ex) { App.Log("obedecer " + accion, ex); return No("Algo ha fallado", "Lo has intentado y ha fallado."); }
            return No("No sé hacer eso");
        }
        static void Luego(int ms, Action a) { var t = new System.Windows.Forms.Timer { Interval = ms }; t.Tick += (s, e) => { t.Dispose(); try { a(); } catch (Exception ex) { App.Log("obedecer luego", ex); } }; t.Start(); }
        static Hecho Volumen(int v) { v = Math.Max(0, Math.Min(100, v)); VolumenPc.Valor = v; return Si("Volumen: " + v + " %", "Has puesto el volumen del PC al " + v + " %."); }
        static bool FaltaMotor => Motor.Yt == "" || Motor.Ff == ""; static Hecho SinMotor => No("Falta el motor de vídeos", "No has podido: falta el motor de vídeos. Se instala en Ajustes > Descargas.");

        static async Task<Hecho> PonerMusica(string que)
        {
            if (que == "") { if (Musica.Sonando) return Si("La música ya estaba sonando"); if (await Musica.Seguir()) return Si("Música puesta"); return No("No hay canciones en tu carpeta de música", "No has podido: no tiene canciones en su carpeta. Que te diga qué quiere y se lo pones de YouTube Music."); }
            var b = Pedido.De(que, noQuiere, evita); noQuiere = new string[0]; evita = ""; Pedido.Apuntar(que, ""); var mia = Musica.PonerMia(que); if (mia != null) Pedido.Apuntar(que, mia); if (mia != null) return Si("Suena: " + mia, "Ya suena «" + mia + "», de su propia carpeta de música.");
            var t = await Musica.PonerDeYt(b); if (t == "cookies") return No("Falta aceptar o rechazar las cookies de YouTube Music", "No has podido todavía: Google está preguntando por las cookies en la ventana de Música. Que conteste a eso (una vez) y te lo pida otra vez."); Hablar.AlFrente(); if (t == "") return No("No he podido poner «" + que + "»"); Pedido.Apuntar(que, Musica.YtAhora.Titulo);
            var fa = Pedido.Faltan(b, t); bool duda = fa.Length > 0 && fa.Length < b.Fuertes.Length; return Si("Suena: " + t + (duda ? " (¿es esta?)" : ""), "Ya suena «" + t + "» en YouTube Music." + (duda ? " Ojo: en el título no sale «" + string.Join(" ", fa) + "», así que puede que no sea la que pedía. Di que no lo tienes claro y que te corrija." : ""));
        }
        /// de lo primero que sale en YouTube, lo que mejor cuadre. Con musica, ni versiones ni vídeos de horas
        static Task<(string id, string titulo)> Buscar(string que, bool musica = false) => Buscar(Pedido.De(que), musica);
        public static Task<(string id, string titulo)> Buscar(Pedido.Musica_ b, bool musica) => Task.Run(() =>
        {
            var que = b.Texto;
            var psi = new ProcessStartInfo(Motor.Yt, Util.Args(new List<string> { "ytsearch8:" + que, "--flat-playlist", "--no-warnings", "--encoding", "utf-8", "--print", "C00LR|%(id)s|%(duration)s|%(channel,uploader)s|%(title)s" })) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 }; psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            using (var p = Process.Start(psi)) { var l = p.StandardOutput.ReadToEndAsync(); if (!p.WaitForExit(25000)) { try { p.Kill(); } catch { } return ("", ""); } 
                const string raro = @"karaoke|cover|remix|slowed|nightcore|sped up|reacci|reaction|1 hour|\blive\b|en vivo|en directo"; double Nota(string[] x) { double n = Pedido.Puntos(b, x[4] + " " + x[3]); if (musica) { if (Util.Num(x[2]) > 900) n -= 3; if (Regex.IsMatch(x[4], raro, RegexOptions.IgnoreCase) && !Regex.IsMatch(que, raro, RegexOptions.IgnoreCase)) n -= 0.5; } return n; }
                var m = l.Result.Split('\n').Where(y => y.StartsWith("C00LR|")).Select(y => y.Trim().Split(new[] { '|' }, 5)).Where(x => x.Length == 5).OrderByDescending(Nota).FirstOrDefault(); return m == null ? ("", "") : (m[1], m[4]);
            }
        });
    }

    /// cómo se llama la persona. Lo único que se recuerda de una vez para otra; se queda en este PC (en pruebas, EXE_HAB_DIR)
    public static class Nombre
    {
        static string Ruta => Path.Combine(Environment.GetEnvironmentVariable("EXE_HAB_DIR") is string d && d != "" ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Lab.Datos, "charla"), "nombre.txt");
        static string es;
        public static string Es
        {
            get { if (es == null) try { es = File.Exists(Ruta) ? Limpio(File.ReadAllText(Ruta, Encoding.UTF8)) : ""; } catch (Exception ex) { App.Log("nombre leer", ex); es = ""; } return es; }
            set { es = Limpio(value); try { if (es == "") { if (File.Exists(Ruta)) File.Delete(Ruta); } else { Directory.CreateDirectory(Path.GetDirectoryName(Ruta)); File.WriteAllText(Ruta, es, new UTF8Encoding(false)); } } catch (Exception ex) { App.Log("nombre guardar", ex); } }
        }
        public static void Releer() => es = null;
        /// solo letras, números, espacios y poco más: va dentro de las instrucciones de la IA
        public static string Limpio(string t) { t = Regex.Replace(t ?? "", @"[^\p{L}\p{N} _\-'.]", ""); t = Regex.Replace(t, @"\s+", " ").Trim(' ', '.', '-', '\''); if (t.Length > 24) t = t.Substring(0, 24).Trim(); return t.Length > 0 && char.IsLower(t[0]) && t.All(c => char.IsLetter(c) || c == ' ') ? char.ToUpper(t[0], CultureInfo.CurrentCulture) + t.Substring(1) : t; }
    }
}
