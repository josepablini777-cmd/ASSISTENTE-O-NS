// =====================================================================
//  COMANDOS DE VOZ (FUTURO.md #11): órdenes cortas por el micrófono ("abre YouTube", "cambia a Angela",
//  "pausa la música", "busca en YouTube gatos graciosos"...).
//   - Reconocimiento de voz de Windows (System.Speech) en español: sin internet, sin descargar nada y casi sin gastar.
//     Va con una lista CERRADA de frases (gramática): por eso acierta mucho más que un dictado libre.
//   - Se escucha UNA orden al pulsar Ctrl+Alt+V (VozTecla) o desde el menú del icono / la ventana.
//   - "Palabra mágica" (VozMagica, apagada de serie): escucha siempre y solo hace caso a "oye cool gui …".
//   - Las órdenes salen de Ordenes(): las fijas + una por botón del panel + una por skin (sin las archivadas).
//     Es también el principio de la "lista central de acciones" (fase 0).
//  Pruebas: EXE_VOZ_PRUEBA = sin tecla global y sin micrófono (Entrada(wav) o Emular(texto)).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Text;
using System.Windows.Forms;

namespace Exe
{
    public static class Voz
    {
        public class Orden
        {
            public string Grupo, Ejemplo;     // para la lista de la ventana ("Música", "pausa la música")
            public string[] Frases;           // lo que se puede decir (en minúsculas, sin la palabra mágica)
            public bool Dictado;              // después de la frase va texto libre (busca en YouTube …)
            public bool EnLista = true;       // sale en la lista de ejemplos
            public Action<string> Hacer;      // el texto libre (o "")
        }

        // la palabra mágica: «oye cool» (y muchas formas de decirlo, porque "c00lgui" no se lee igual en español)
        public static readonly string[] Magicas =
        {
            "oye cool", "oye cul", "oye kul", "oye cool gui", "oye cul gui", "oye kul gui", "oye culgui", "oye kulgui", "oye coolgui", "oye colgui",
            "oye cool guy", "oye cul gai", "oye gui", "oye panel", "eh cool", "hey cool", "jey cul",
        };
        public const string MagicaCorta = "oye cool";
        public static string Tecla => "Ctrl+Alt+V";
        public const float Minimo = 0.55f;     // seguridad mínima para hacer caso (en "siempre", 0.7)

        static SpeechRecognitionEngine motor;
        static string firma = "", modoGramatica = "";
        static List<Orden> ordenes = new List<Orden>();
        static readonly Dictionary<string, Orden> porFrase = new Dictionary<string, Orden>();
        static bool corriendo, siempre;
        public static bool Escuchando { get; private set; }     // escuchando UNA orden (con el aviso puesto)
        public static string Problema = "";                     // por qué no se puede (sin micro, sin español...)
        public static string Ultimo = "";                       // lo último que entendió (para la ventana y las pruebas)
        public static int Hechas;                               // órdenes hechas (pruebas)
        public static event Action Cambio;
        static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_PRUEBA"));

        // ---------- ¿se puede? ----------
        public static RecognizerInfo Reconocedor()
        {
            try
            {
                var l = SpeechRecognitionEngine.InstalledRecognizers();
                return l.FirstOrDefault(r => r.Culture.Name == "es-ES") ?? l.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es");
            }
            catch { return null; }
        }

        // ---------- al abrir c00lgui ----------
        static Tecla_ tecla;
        public static void Arrancar()
        {
            try
            {
                if (App.Aj.VozTecla && !Prueba) PonerTecla(true);
                if (App.Aj.VozMagica) Siempre(true);
            }
            catch (Exception ex) { App.Log("voz arrancar", ex); }
        }
        public static bool TeclaPuesta => tecla != null && tecla.Puesta;
        public static void PonerTecla(bool si)
        {
            if (si && tecla == null) tecla = new Tecla_();
            if (!si && tecla != null) { tecla.Quitar(); tecla = null; }
            Cambio?.Invoke();
        }
        public static void Parar()
        {
            try { PonerTecla(false); siempre = false; if (motor != null) { motor.RecognizeAsyncCancel(); motor.Dispose(); } } catch { }
            motor = null; corriendo = false; Escuchando = false;
            foreach (var q in new[] { "escucha", "siempre", "ventana" }) Micro.Usar(q, false);
        }

        // ---------- escuchar ----------
        /// escucha UNA orden (la tecla, el menú, el botón de la ventana)
        // OJO (bug del 18/12/2026): el reconocedor NO deja cambiar la entrada, las frases ni volver a empezar mientras
        // está reconociendo, y tras RecognizeAsyncCancel tarda un poco en parar. Por eso: si está en marcha, se apunta
        // lo siguiente (siguiente) y se cancela; Terminado (cuando de verdad ha parado) lo arranca.
        static RecognizeMode? siguiente;
        static int reintentos;
        public static void Escuchar()
        {
            if (Escuchando) return;
            Escuchando = true;
            VozAviso.Escucho();
            Sonidos.Sistema(System.Media.SystemSounds.Asterisk);
            Pedir(RecognizeMode.Single);
            Cambio?.Invoke();
        }
        /// palabra mágica: escuchar siempre (solo hace caso a "oye cool …")
        public static void Siempre(bool si)
        {
            siempre = si;
            if (si) { if (!Escuchando) Pedir(RecognizeMode.Multiple); }
            else
            {
                if (siguiente == RecognizeMode.Multiple) siguiente = null;
                if (corriendo && !Escuchando) motor.RecognizeAsyncCancel();
                if (!corriendo) Micro.Usar("siempre", false);
            }
            Cambio?.Invoke();
        }
        /// empezar a escuchar así: ya si está parado; si no, en cuanto pare
        static void Pedir(RecognizeMode m)
        {
            if (motor != null && corriendo) { siguiente = m; try { motor.RecognizeAsyncCancel(); } catch { } return; }
            reintentos = 0;
            Arrancar(m);
        }
        static void Arrancar(RecognizeMode m)
        {
            if (!Preparar(m == RecognizeMode.Multiple))
            {
                if (m == RecognizeMode.Single) Escuchando = false; else siempre = false;
                VozAviso.Poner("✖ " + Problema, true); Cambio?.Invoke(); return;
            }
            Empezar(m);
        }
        static readonly System.Speech.AudioFormat.SpeechAudioFormatInfo Formato =
            new System.Speech.AudioFormat.SpeechAudioFormatInfo(Micro.Hz, System.Speech.AudioFormat.AudioBitsPerSample.Sixteen, System.Speech.AudioFormat.AudioChannel.Mono);
        /// el micro elegido → el reconocimiento de voz (un Stream nuevo cada vez)
        static bool ConectarMicro(string quien)
        {
            if (Prueba && !conFlujo && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_MICRO"))) return true;   // en las pruebas la entrada la pone Entrada(wav)
            if (!Micro.Usar(quien, true)) { Problema = Micro.Problema; return false; }
            motor.SetInputToAudioStream(Micro.NuevoFlujo(), Formato);
            return true;
        }
        static bool conFlujo;
        static void Empezar(RecognizeMode m)
        {
            try
            {
                if (!ConectarMicro(m == RecognizeMode.Single ? "escucha" : "siempre"))
                {
                    corriendo = false; Escuchando = false; VozAviso.Poner("✖ " + Problema, true); Cambio?.Invoke(); return;
                }
                motor.RecognizeAsync(m); corriendo = true;
            }
            catch (InvalidOperationException) when (reintentos < 20)
            {
                // aún no ha terminado de parar: otra vez dentro de un momento
                reintentos++;
                var t = new Timer { Interval = 100 };
                t.Tick += (s, e) => { t.Stop(); t.Dispose(); if (!corriendo) Arrancar(m); };
                t.Start();
            }
            catch (Exception ex) { corriendo = false; Escuchando = false; Problema = "No puedo usar el micrófono: " + ex.Message; VozAviso.Poner("✖ " + Problema, true); App.Log("voz empezar", ex); }
        }

        /// el motor con las frases de ahora. obligatoria = solo con la palabra mágica delante
        static bool Preparar(bool obligatoria)
        {
            try
            {
                if (motor == null)
                {
                    var info = Reconocedor();
                    if (info == null) { Problema = "Windows no tiene el reconocimiento de voz en español (Configuración > Hora e idioma > Voz)."; return false; }
                    motor = new SpeechRecognitionEngine(info);
                    motor.SetInputToNull();   // el micro de verdad se conecta al empezar a escuchar (Micro.cs)
                    motor.InitialSilenceTimeout = TimeSpan.FromSeconds(6);
                    motor.BabbleTimeout = TimeSpan.FromSeconds(6);
                    motor.EndSilenceTimeout = TimeSpan.FromMilliseconds(500);
                    motor.EndSilenceTimeoutAmbiguous = TimeSpan.FromMilliseconds(700);
                    motor.SpeechRecognized += (s, e) => Ui(() => Oido(e.Result));
                    motor.SpeechRecognitionRejected += (s, e) => Ui(() => { if (Escuchando) Nada(e.Result?.Text); });
                    motor.RecognizeCompleted += (s, e) => Ui(() => Terminado(e));
                }
                var f = Firma();
                var modo = obligatoria ? "magica" : "una";
                if (f != firma || modo != modoGramatica)
                {
                    Construir();
                    motor.UnloadAllGrammars();
                    var magia = new GrammarBuilder(new Choices(Magicas));
                    var fijas = new GrammarBuilder { Culture = motor.RecognizerInfo.Culture };
                    fijas.Append(magia, obligatoria ? 1 : 0, 1);
                    fijas.Append(new Choices(ordenes.Where(o => !o.Dictado).SelectMany(o => o.Frases).Distinct().ToArray()));
                    motor.LoadGrammar(new Grammar(fijas) { Name = "fijas" });
                    foreach (var o in ordenes.Where(o => o.Dictado))
                    {
                        var g = new GrammarBuilder { Culture = motor.RecognizerInfo.Culture };
                        g.Append(magia, obligatoria ? 1 : 0, 1);
                        g.Append(new Choices(o.Frases));
                        g.AppendDictation();
                        motor.LoadGrammar(new Grammar(g) { Name = "dictado" });
                    }
                    firma = f; modoGramatica = modo;
                }
                Problema = "";
                return true;
            }
            catch (Exception ex)
            {
                Problema = "El reconocimiento de voz de Windows ha fallado: " + ex.Message;
                App.Log("voz preparar", ex);
                return false;
            }
        }
        static void Ui(Action a)
        {
            var p = App.Panel;
            try { if (p != null && !p.IsDisposed && p.IsHandleCreated) p.BeginInvoke((Action)(() => { try { a(); } catch (Exception ex) { App.Log("voz", ex); } })); }
            catch { }
        }

        static void Oido(RecognitionResult r)
        {
            if (r == null) return;
            float min = Escuchando ? Minimo : 0.7f;
            if (r.Confidence < min) { if (Escuchando) Nada(r.Text); return; }
            if (!Escuchando && !siempre) return;
            Hacer(r.Text);
        }
        static void Nada(string t)
        {
            Ultimo = "";
            VozAviso.Poner("✖ No te he entendido" + (string.IsNullOrEmpty(t) ? "" : " («" + t + "»)") + ". Prueba «qué puedo decir».", true);
            Cambio?.Invoke();
        }
        static void Terminado(RecognizeCompletedEventArgs e)
        {
            corriendo = false;
            conFlujo = false;
            // lo que estaba esperando a que parase (una orden con la tecla, o volver a la palabra mágica)
            if (siguiente != null) { var m = siguiente.Value; siguiente = null; reintentos = 0; if (m == RecognizeMode.Single) Micro.Usar("siempre", false); Arrancar(m); Cambio?.Invoke(); return; }
            Micro.Usar("escucha", false);
            if (Escuchando)
            {
                Escuchando = false;
                if (e.Result == null && !e.Cancelled && e.Error == null) VozAviso.Poner(e.InitialSilenceTimeout ? "✖ No he oído nada. Pulsa " + Tecla + " y habla." : "✖ No te he entendido.", true);
                if (e.Error != null) { VozAviso.Poner("✖ " + e.Error.Message, true); App.Log("voz", e.Error); }
            }
            if (siempre) { reintentos = 0; Arrancar(RecognizeMode.Multiple); }
            else Micro.Usar("siempre", false);
            Cambio?.Invoke();
        }

        /// lo que se ha dicho → la orden (también lo usan las pruebas)
        public static bool Hacer(string texto)
        {
            var t = Limpia(texto);
            foreach (var m in Magicas.OrderByDescending(x => x.Length)) if (t.StartsWith(m + " ")) { t = t.Substring(m.Length + 1); break; }
            Construir();
            Orden o = null; string resto = "";
            if (!porFrase.TryGetValue(t, out o))
            {
                // con dictado: la frase y lo que va detrás
                foreach (var od in ordenes.Where(x => x.Dictado))
                    foreach (var fr in od.Frases)
                        if (t.StartsWith(fr + " ")) { o = od; resto = texto.Trim().Substring(Math.Min(texto.Trim().Length, IndiceTras(texto, fr))).Trim(); break; }
            }
            if (o == null) { Nada(texto); return false; }
            Ultimo = texto;
            Hechas++;
            VozAviso.Poner("✔ " + texto, false);
            try { o.Hacer(resto); } catch (Exception ex) { App.Log("voz orden " + texto, ex); }
            Cambio?.Invoke();
            return true;
        }
        static int IndiceTras(string texto, string frase)
        {
            var bajo = texto.ToLowerInvariant();
            int i = bajo.IndexOf(frase.Split(' ').Last(), StringComparison.Ordinal);
            return i < 0 ? 0 : i + frase.Split(' ').Last().Length;
        }

        /// para las pruebas: como si lo hubiera oído (pasa por la gramática de verdad)
        public static string Emular(string texto)
        {
            if (!Preparar(false)) return null;
            if (corriendo) { motor.RecognizeAsyncCancel(); corriendo = false; }
            var r = motor.EmulateRecognize(texto);
            return r?.Text;
        }
        /// para las pruebas: el audio entra por el MISMO camino que el micro (Micro.Flujo → SetInputToAudioStream)
        public static void EntradaFlujo(byte[] pcm16k, bool tiempoReal = false)
        {
            if (!Preparar(false)) return;
            if (corriendo) { motor.RecognizeAsyncCancel(); corriendo = false; }
            var fl = new Micro.Flujo();
            Action meter = () =>
            {
                // como el micro: trozos de 50 ms (con tiempoReal, a su ritmo; el reconocedor no sabe que es de prueba)
                fl.Meter(new byte[Micro.Hz]);   // medio segundo de silencio delante
                for (int i = 0; i < pcm16k.Length; i += 1600) { var c = new byte[Math.Min(1600, pcm16k.Length - i)]; Buffer.BlockCopy(pcm16k, i, c, 0, c.Length); fl.Meter(c); if (tiempoReal) System.Threading.Thread.Sleep(50); }
                for (int i = 0; i < 40; i++) { fl.Meter(new byte[1600]); if (tiempoReal) System.Threading.Thread.Sleep(50); }   // 2 s de silencio al final
                if (!tiempoReal) fl.Acabar();
            };
            if (tiempoReal) new System.Threading.Thread(() => meter()) { IsBackground = true }.Start(); else meter();
            motor.SetInputToAudioStream(fl, Formato);
            Escuchando = true;
            VozAviso.Escucho();
            try { motor.RecognizeAsync(RecognizeMode.Single); corriendo = true; } catch (Exception ex) { Escuchando = false; App.Log("voz flujo", ex); }
        }
        /// para las pruebas: oír un .wav (una orden) como si viniera del micrófono
        public static void Entrada(string wav)
        {
            if (!Preparar(false)) return;
            if (corriendo) { motor.RecognizeAsyncCancel(); corriendo = false; }
            motor.SetInputToWaveFile(wav);
            Escuchando = true;
            VozAviso.Escucho();
            Empezar(RecognizeMode.Single);
        }

        // ---------- las órdenes ----------
        public static string Limpia(string s)
        {
            s = (s ?? "").ToLowerInvariant().Replace('-', ' ').Replace('_', ' ').Replace(".", "").Replace(",", "").Replace("¿", "").Replace("?", "").Replace("¡", "").Replace("!", "");
            var sb = new StringBuilder();
            foreach (var c in s) sb.Append(c == '0' ? 'o' : c == '1' ? 'i' : c == '3' ? 'e' : c == '4' ? 'a' : c);
            return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }
        // nombres que no se leen como se escriben (o con un trozo basta)
        static readonly Dictionary<string, string[]> Apodos = new Dictionary<string, string[]>
        {
            // probado con la voz de Windows (18/12/2026): "culgui" TODO JUNTO se entiende bien; "cul gui" separado y
            // "cul" a secas se confunden con "Kalo". «la roja» y «la normal» también van muy bien.
            ["c00lgui"] = new[] { "culgui", "kulgui", "coolgui", "colgui", "cool gui", "la roja", "la de siempre", "la normal", "la original" },
            ["Static Miku"] = new[] { "miku" }, ["Kasane Teto"] = new[] { "teto" }, ["Cordero y Cabra"] = new[] { "el cordero", "cordero" },
            ["Pyrophina y Zaratana"] = new[] { "pirofina", "zaratana" }, ["Sebastian Solace"] = new[] { "sebastian" }, ["Silix y Pendeja"] = new[] { "silix" },
            ["Roaring Knight"] = new[] { "el caballero", "knight" }, ["Todd Howard"] = new[] { "todd", "tod jauar" }, ["Triple Baka"] = new[] { "baka" },
            ["SeaDrive"] = new[] { "sea drive", "si draiv" }, ["Soft Fuzzy Man"] = new[] { "fuzzy man" }, ["Evil Scary"] = new[] { "evil" },
            ["Lei Heng"] = new[] { "lei" }, ["Weathergirl"] = new[] { "weather girl", "la chica del tiempo" },
        };
        // solo escritos (en la Hablar): si se metieran arriba, la voz los confundiría con otras
        static readonly Dictionary<string, string[]> Escritos = new Dictionary<string, string[]> { ["c00lgui"] = new[] { "coolkid", "coolkidd", "cool kid", "cool kidd", "culkid", "kulkid", "colkid", "coolkit" }, ["Static Miku"] = new[] { "static" }, ["Guillotina"] = new[] { "guillo" } };
        /// solo si se llama justo así (o uno de sus apodos)
        public static string SkinExacta(string t) { var q = Limpia(t); return q == "" ? null : App.OrdenSkins.FirstOrDefault(n => Limpia(n) == q || new[] { Apodos, Escritos }.Any(d => d.TryGetValue(n, out var a) && a.Any(x => Limpia(x) == q))); }
        /// la skin que se llama así (o con uno de sus apodos), o null
        public static string SkinDe(string t) { var q = Limpia(t); if (q == "") return null; return SkinExacta(t) ?? (q.Length < 4 ? null : App.OrdenSkins.FirstOrDefault(n => Limpia(n).Contains(q))); }
        static string Firma()
        {
            var b = App.Botones == null ? "" : string.Join("|", App.Botones.Select(x => x.Nombre));
            var s = App.OrdenSkins == null ? "" : string.Join("|", App.OrdenSkins.Where(n => !App.Archivadas.Contains(n)));
            return b + "#" + s;
        }
        public static List<Orden> Ordenes() { Construir(); return ordenes; }
        static string firmaLista = null;
        static void Construir()
        {
            var f = Firma();
            if (f == firmaLista) return;
            var l = new List<Orden>();
            var P = App.Panel;
            void O(string grupo, string ejemplo, Action<string> hacer, params string[] frases) =>
                l.Add(new Orden { Grupo = grupo, Ejemplo = ejemplo, Hacer = hacer, Frases = frases.Select(Limpia).ToArray() });
            void Di(string t) { var p = App.Panel; if (p != null && !p.Escondido && !p.Ocupado) p.Decir(t); }
            void Herr(string que) { var p = App.Panel; var frase = Herramientas.Abrir(que, null); Di(frase); }

            // el panel
            O("Panel", "aparece", s => App.Panel?.Reaparecer(), "aparece", "ven", "ven aquí", "abre el panel", "enséñate", "muéstrate");
            O("Panel", "escóndete", s => App.Panel?.Esconder(), "escóndete", "vete", "esconde el panel", "a la bandeja");
            O("Panel", "salta la intro", s => { var p = App.Panel; if (p != null && p.IntroActiva) p.SaltarIntro(); }, "salta la intro", "saltar intro", "sáltate la intro", "salta");
            O("Panel", "cállate", s => { Sonidos.Callar(); App.Panel?.CallarYa(); }, "cállate", "silencio", "calla");
            O("Panel", "no molestar» · «ya puedes molestar", s => { NoMolestar.Poner(60); Di("Vale, una hora sin molestar."); }, "no molestar", "no me molestes", "modo no molestar");
            O("Panel", null, s => { NoMolestar.Quitar(); Di("Ya estoy de vuelta."); }, "ya puedes molestar", "quita no molestar", "quita el no molestar");
            O("Panel", "qué hora es» · «qué día es", s => { var h = DateTime.Now.ToString("HH:mm"); Di("Son las " + h + "."); VozAviso.Poner("Son las " + h, false); }, "qué hora es", "dime la hora", "la hora");
            O("Panel", "pantalla completa", s => Grande.Alternar(), "pantalla completa", "modo móvil", "pon la pantalla completa", "quita la pantalla completa");
            O("Panel", "abre los ajustes", s => { App.Panel?.Reaparecer(); VentanaAjustes.Mostrar(); }, "abre los ajustes", "ajustes", "abre ajustes");
            O("Panel", "qué puedo decir", s => VozVentana.Mostrar(), "qué puedo decir", "ayuda", "comandos de voz", "qué puedo hacer");
            O("Panel", null, s => { var d = DateTime.Now.ToString("dddd d 'de' MMMM", new CultureInfo("es-ES")); Di("Hoy es " + d + "."); VozAviso.Poner("Hoy es " + d, false); }, "qué día es", "qué día es hoy", "dime la fecha", "la fecha");
            // el PC (v8.1)
            O("PC", "sube el volumen» · «baja el volumen", s => { for (int i = 0; i < 5; i++) Tecla_.Pulsar(0xAF); VozAviso.Poner("✔ Volumen más alto", false); }, "sube el volumen", "más volumen", "sube el sonido");
            O("PC", null, s => { for (int i = 0; i < 5; i++) Tecla_.Pulsar(0xAE); VozAviso.Poner("✔ Volumen más bajo", false); }, "baja el volumen", "menos volumen", "baja el sonido");
            O("PC", "quita el sonido", s => { Tecla_.Pulsar(0xAD); VozAviso.Poner("✔ Sonido del PC quitado / puesto", false); }, "quita el sonido", "silencia el pc", "pon el sonido", "mutea", "desmutea");
            O("PC", "haz una captura", s => { try { System.Diagnostics.Process.Start("ms-screenclip:"); } catch (Exception ex) { App.Log("voz captura", ex); } }, "haz una captura", "captura de pantalla", "haz captura", "recorte de pantalla");
            O("PC", "abre el administrador de tareas", s => { try { System.Diagnostics.Process.Start("taskmgr.exe"); } catch (Exception ex) { App.Log("voz taskmgr", ex); } }, "abre el administrador de tareas", "administrador de tareas");
            O("Herramientas", null, s => YouTube.CerrarTodo(), "cierra el navegador", "cierra el browser", "cierra youtube");
            // luces LED
            async void Luz(string q) { try { var (bien, t) = await Luces.Pedir(q); Di(t + "."); VozAviso.Poner((bien ? "✔ " : "✖ ") + t, false); } catch (Exception ex) { App.Log("voz luces", ex); } }
            O("Luces", "luces del color de la skin", s => Luz("skin"), "luces del color de la skin", "luces de la skin", "pon las luces de la skin", "luces a juego");
            O("Luces", "luces de arcoíris", s => Luz("arcoíris"), "luces de arcoíris", "luces arcoíris", "pon las luces de arcoíris", "luces de colores", "pon las luces de colores", "luces rgb", "modo gamer");
            O("Luces", "deja las luces solas", s => Luz("suelta"), "deja las luces solas", "suelta las luces", "luces normales");
            O("Luces", "pon las luces moradas» · «luces rojas", s => Luz("morado"), "luces moradas", "pon las luces moradas", "luces violetas", "pon las luces violetas", "luces lilas");
            foreach (var (co, fem) in new[] { ("rojo", "rojas"), ("naranja", "naranjas"), ("amarillo", "amarillas"), ("verde", "verdes"), ("turquesa", "turquesas"), ("azul", "azules"), ("rosa", "rosas"), ("blanco", "blancas") }) O("Luces", null, s => Luz(co), "luces " + fem, "pon las luces " + fem, "luces en " + co);
            O("Luces", "apaga las luces", s => Luz("negro"), "apaga las luces", "luces apagadas", "quita las luces");
            // skins
            O("Skins", "skin al azar", s =>
            {
                var libres = App.OrdenSkins.Where(n => !App.Archivadas.Contains(n) && n != App.Panel?.SkinNombre).ToList();
                if (libres.Count > 0) App.Panel?.SkinDesdeBandeja(libres[App.Rnd.Next(libres.Count)]);
            }, "skin al azar", "cambia de skin", "otra skin", "sorpréndeme");
            if (App.Skins.ContainsKey("c00lgui"))
                O("Skins", "vuelve a la normal", s => App.Panel?.SkinDesdeBandeja("c00lgui"), "vuelve a la normal", "vuelve a la de siempre", "vuelve a la roja", "vuelve a culgui", "la de siempre");
            bool primeraSkin = true;
            foreach (var n in App.OrdenSkins.Where(n => !App.Archivadas.Contains(n)))
            {
                var nn = n;
                var nombres = new List<string> { n };
                if (Apodos.TryGetValue(n, out var ap)) nombres.AddRange(ap);
                var frases = nombres.SelectMany(x => new[] { "cambia a " + x, "pon a " + x, "pon la skin de " + x, "skin " + x }).ToArray();
                O("Skins", primeraSkin ? "cambia a culgui (todo junto)" : null, s => App.Panel?.SkinDesdeBandeja(nn), frases);
                if (!primeraSkin) l.Last().EnLista = false;
                primeraSkin = false;
            }
            // música
            O("Música", "pon música» · «pausa la música", s =>
            {
                _ = Musica.Seguir();   // lo tuyo o YouTube Music, lo último que sonaba
            }, "pon música", "música", "play", "dale a la música", "sigue la música", "reanuda");
            O("Música", null, s => Musica.Pausa(), "pausa", "pausa la música", "para la música", "para", "stop");
            O("Música", "siguiente canción» · «canción anterior", s => _ = Musica.Otra(1), "siguiente", "siguiente canción", "pasa de canción", "otra canción", "salta canción");
            O("Música", null, s => _ = Musica.Otra(-1), "anterior", "canción anterior", "la de antes");
            // YouTube (dictado: lo que se dice detrás)
            l.Add(new Orden
            {
                Grupo = "YouTube", Ejemplo = "busca en YouTube gatos graciosos", Dictado = true,
                Frases = new[] { "busca en youtube", "pon en youtube", "buscar en youtube", "youtube" }.Select(Limpia).ToArray(),
                Hacer = q =>
                {
                    q = (q ?? "").Trim();
                    if (q == "") { YouTube.Mostrar(); return; }
                    if (YouTube.Vista != null && YouTube.Vista.Listo) { YouTube.Mostrar(); YouTube.Buscar(q); }
                    else YouTube.Mostrar("https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(q));
                }
            });
            // herramientas (además de su botón)
            O("Herramientas", "abre el navegador» · «cierra el navegador", s => Herr("youtube"), "abre el navegador", "abre el browser", "browser integrado", "youtube sin anuncios", "abre el browser integrado");
            O("Herramientas", "abre los torrents", s => Herr("torrent"), "abre los torrents", "abre torrents", "abre el torrent", "torrents");
            O("Herramientas", "abre los drivers", s => Herr("drivers"), "abre los drivers", "abre drivers", "abre los controladores", "drivers y actualizaciones", "abre las actualizaciones");
            O("Herramientas", "quiero hablar contigo", s => Herr("hablar"), "quiero hablar contigo", "habla conmigo", "vamos a hablar", "abre hablar");
            O("Herramientas", "busca actualizaciones", s => Herr("actualizar"), "busca actualizaciones", "actualízate", "hay versión nueva", "actualiza el panel");
            O("Herramientas", "qué llena mi disco", s => Herr("disco"), "abre mi disco", "mi disco", "qué llena mi disco", "qué ocupa más", "limpia mi disco");
            O("Herramientas", "abre mis navegadores", s => Herr("navegadores"), "abre mis navegadores", "abre los navegadores", "mis navegadores", "mis cuentas", "abre mis cuentas");
            O("Herramientas", "clipéalo» · «guarda el clip", s => _ = Clips.Guardar(), "clipéalo", "clipea", "guarda el clip", "guarda clip", "haz un clip");
            O("Herramientas", "abre los clips» · «juegos gratis", s => Herr("clips"), "abre los clips", "abre clips", "mis clips");
            O("Herramientas", null, s => Herr("juegos"), "juegos gratis", "abre juegos gratis", "abre los juegos gratis", "qué juegos regalan");
            O("Herramientas", "a qué juego» · «traduce la pantalla", s => Herr("ruleta"), "a qué juego", "elige un juego", "elígeme un juego", "la ruleta de juegos", "abre la ruleta");
            O("Herramientas", null, s => _ = Traductor.Ya(), "traduce la pantalla", "traduce esto", "tradúceme esto", "qué pone aquí");
            O("Herramientas", null, s => Herr("traductor"), "abre el traductor");
            O("Herramientas", "pon la letra» · «quita la letra", s => Letra.Poner(true), "pon la letra", "enciende la letra", "letra flotante");
            O("Herramientas", "abre el karaoke", s => { if (!Letra.EnKaraoke) Letra.AbrirKaraoke(); }, "abre el karaoke", "pon el karaoke", "quiero cantar", "karaoke");
            O("Herramientas", null, s => { if (Letra.EnKaraoke) Letra.AbrirKaraoke(); else Letra.Poner(false); }, "quita la letra", "apaga la letra", "quita el karaoke");
            O("Herramientas", "está caído» · «avísame si baja", s => Herr("caido"), "está caído", "mira si está caído", "se ha caído", "mira los servidores");
            O("Herramientas", "qué arranca con windows» · «pasa un audio a texto", s => Herr("arranque"), "qué arranca con windows", "qué se abre al encender", "programas de inicio");
            O("Herramientas", null, s => Herr("atexto"), "pasa un audio a texto", "audio a texto", "escribe este audio");
            O("Herramientas", "quita la ubicación» · «se ha filtrado mi contraseña", s => Herr("fotolimpia"), "quita la ubicación", "quita la ubicación de una foto", "foto sin ubicación");
            O("Herramientas", null, s => Herr("clave"), "se ha filtrado mi contraseña", "mira mi contraseña", "contraseña robada");
            O("Herramientas", null, s => Herr("precios"), "avísame si baja", "mira los precios", "precios de juegos", "abre los precios");
            // avisos y notas de palabra (26/12/2026). Los minutos van escritos en la lista: con dictado, Windows se equivoca más
            if (Lab.Todo)
            {
            void Avisa(string q) { var a = Avisos.Poner(q); if (a == null) { Avisos.Mostrar(); return; } var c = Avisos.Confirma(a); Di(c); VozAviso.Poner("✔ " + c, false); }
            bool pri = true; foreach (var (di, q) in new[] { ("un minuto", "1 min"), ("dos minutos", "2 min"), ("tres minutos", "3 min"), ("cuatro minutos", "4 min"), ("cinco minutos", "5 min"), ("seis minutos", "6 min"), ("siete minutos", "7 min"), ("ocho minutos", "8 min"), ("nueve minutos", "9 min"), ("diez minutos", "10 min"), ("doce minutos", "12 min"), ("quince minutos", "15 min"), ("veinte minutos", "20 min"), ("veinticinco minutos", "25 min"), ("media hora", "30 min"), ("treinta minutos", "30 min"), ("cuarenta minutos", "40 min"), ("cuarenta y cinco minutos", "45 min"), ("tres cuartos de hora", "45 min"), ("una hora", "60 min"), ("hora y media", "90 min"), ("una hora y media", "90 min"), ("dos horas", "120 min"), ("tres horas", "180 min") })
            { O("Avisos y notas", pri ? "avísame en diez minutos» · «temporizador de media hora" : null, s => Avisa("en " + q), "avísame en " + di, "avísame dentro de " + di, "temporizador de " + di, "pon un temporizador de " + di, "ponme un temporizador de " + di); if (!pri) l.Last().EnLista = false; pri = false; }
            O("Avisos y notas", "cuánto queda", s => { var a = Avisos.Lista.FirstOrDefault(); var t = a == null ? "No hay ningún aviso puesto." : "Quedan " + Cuando.Largo(a.Cuando - DateTime.Now) + (a.Texto == "" ? "." : " para «" + a.Texto + "»."); Di(t); VozAviso.Poner(t, false); }, "cuánto queda", "cuánto falta", "cuánto le queda al temporizador");
            l.Add(new Orden { Grupo = "Avisos y notas", Ejemplo = "apunta comprar pan", Dictado = true, Frases = new[] { "apunta", "apúntame", "nota nueva" }.Select(Limpia).ToArray(), Hacer = q => { q = (q ?? "").Trim(); if (q == "") { Notas.Mostrar(); return; } Notas.Nueva(char.ToUpper(q[0]) + q.Substring(1)); VozAviso.Poner("✔ Apuntado", false); } });
            l.Add(new Orden { Grupo = "Avisos y notas", Ejemplo = "recuérdame a las ocho llamar", Dictado = true, Frases = new[] { "recuérdame" }.Select(Limpia).ToArray(), Hacer = q => { q = (q ?? "").Trim(); if (Avisos.Poner(q) is Avisos.Aviso a) { var c = Avisos.Confirma(a); Di(c); VozAviso.Poner("✔ " + c, false); } else { Avisos.Mostrar(); Avisos.Caja.Text = q; } } });
            foreach (var r in Rutinas.Lista) { var rr = r; O("Herramientas", "rutina " + r.Nombre.ToLower(), s => _ = Rutinas.Hacer(rr), "rutina " + r.Nombre.ToLower()); }
            }
            foreach (var h in Nuevas.Todas) { var hh = h; O("Herramientas", h.Voz[0], s => Herr(hh.Clave), h.Voz); }
            O("Herramientas", "windows sin anuncios", s => Herr("limpio"), "windows sin anuncios", "quita los anuncios de windows", "limpia windows de anuncios");
            O("Herramientas", "abre el descargador", s => Herr("descargador"), "abre el descargador", "descargar vídeos", "abre descargar vídeos");
            O("Herramientas", "abre la música", s => Herr("musica"), "abre la música", "abre el reproductor");
            O("Herramientas", "abre el taller» · «abre el editor", s => Herr("taller"), "abre el taller");
            O("Herramientas", null, s => Herr("editor"), "abre el editor");
            O("Herramientas", "abre los fondos", s => Herr("fondos"), "abre los fondos", "abre fondos", "fondo animado", "abre el fondo animado");
            O("Herramientas", "busca virus» · «anti anuncios", s => Herr("escaner"), "abre el escáner", "busca virus", "escáner de virus", "abre el escáner de virus");
            O("Herramientas", null, s => Herr("dns"), "anti anuncios", "abre anti anuncios", "abre el dns");
            // los botones del panel ("abre Word", "abre Discord"...)
            bool primero = true;
            if (App.Botones != null)
                foreach (var b in App.Botones)
                {
                    var bb = b;
                    var nom = Limpia(b.Nombre);
                    if (nom.Length < 2) continue;
                    O("Botones del panel", primero ? "abre " + b.Nombre : null, s => { var p = App.Panel; if (p == null) return; p.Reaparecer(); p.Lanzar(bb); }, "abre " + nom, "abrir " + nom, "abre el " + nom, "abre la " + nom);
                    if (!primero) l.Last().EnLista = false;
                    primero = false;
                }
            // la primera que salga gana (una frase repetida = la orden de arriba)
            porFrase.Clear();
            foreach (var o in l) if (!o.Dictado) foreach (var fr in o.Frases) if (!porFrase.ContainsKey(fr)) porFrase[fr] = o;
            ordenes = l; firmaLista = f;
        }

        // ---------- la tecla Ctrl+Alt+V (en todo Windows) ----------
        class Tecla_ : NativeWindow
        {
            [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
            [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
            [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
            /// una tecla multimedia (volumen) como si se pulsara en el teclado
            public static void Pulsar(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); }
            const int ID = 0xC001; const uint ALT = 1, CTRL = 2, NOREPEAT = 0x4000;
            public bool Puesta;
            public Tecla_()
            {
                CreateHandle(new CreateParams());
                Puesta = RegisterHotKey(Handle, ID, CTRL | ALT | NOREPEAT, (uint)Keys.V);
                if (!Puesta) Problema = "Otro programa ya usa " + Tecla + ".";
            }
            public void Quitar() { try { if (Puesta) UnregisterHotKey(Handle, ID); DestroyHandle(); } catch { } Puesta = false; }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x0312 && (int)m.WParam == ID) { try { Escuchar(); } catch (Exception ex) { App.Log("voz tecla", ex); } return; }
                base.WndProc(ref m);
            }
        }
    }
}
