// ajustes.txt y botones.txt, con el mismo formato que c00lgui (se pueden copiar de un panel al otro).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Exe
{
    public class Ajustes
    {
        public bool Sonido = true; public int Volumen = 100; public bool Invitados = true; public bool Intros = true; public string Charla = "normal";
        public bool Encima = false; public double Tamano = 1.2; public int Opacidad = 100; public bool Posicion = true; public bool Inicio = false; public string X = ""; public string Y = "";
        public bool Guia = false;          // si ya se ha visto la guía del panda
        public string AlCerrar = "esconder"; // la X del panel: "esconder" (junto al reloj) o "salir"
        public string OrdenBotones = "uso"; // botones del panel: "mano" (el orden de Editar botones) o "uso" (los más usados primero)
        public string PanelAspecto = "nuevo"; // "nuevo" (pestañas, buscador, CPU y RAM) u "og" (páginas con < y >, y c00lgui como era antes)
        public string PanelBotones = "basico"; // "basico" (lo principal, lo que ya has usado y VER MÁS) o "todos". Quien ya tenía c00lgui se queda con todos (Cargar)
        public bool Epilepsia = false;     // modo seguro: sin destellos, parpadeos, temblores ni intros
        public bool SonidosAzar = true;    // los sonidos que salen solos (frases sueltas, glitch, charlas que empiezan solas)
        public int KnightVictorias = 0;    // victorias en el minijuego del Roaring Knight
        public int AngelaDia = 1;          // día de Lobotomy Corporation en la skin de Angela
        public string DscCarpeta = ""; public string DscModo = "video"; public string DscCalidad = "max"; public string DscKbps = "0";
        public string MusCarpeta = ""; public int MusVolumen = 70; public bool MusAleatorio = false; public string MusRepetir = "todas"; public string MusUltCarpeta = ""; public int MusFundido = 6; public bool MusIgualar = true;
        public string TalModo = "comprimir"; public int TalTam = 20; public string TalGif = "normal"; public string TalZip = "zip"; public int TalTrozo = 0;
        public string FonArchivo = ""; public bool FonActivo = false; public string FonModo = "cubrir"; public int FonVelocidad = 100; public bool FonPausar = true; public string FonRecientes = "";
        public string VtClave = "";        // clave gratis de VirusTotal (escáner de virus): solo en este PC
        // YouTube sin anuncios (navegador mini): capa uBlock, H.264, pausar al minimizar, el botón YouTube del panel abre ahí,
        // dónde estaba la ventana, cuándo se miró si hay uBlock nuevo y los anuncios quitados en total
        public int BotonesV = 0;           // botones nuevos ya añadidos a un botones.txt viejo (1 = Browser integrado, 2 = Comandos de voz, 3 = Torrents, 4 = Drivers, 5 = Mis navegadores, 6 = Clips y Juegos gratis, 7 = Mi disco, 8 = Hablar, 9 = Ruleta, Traductor y Windows sin anuncios, 10 = Letra flotante, Avísame si baja y ¿Está caído?, 11 = ordenados por uso, 12 = ¿Qué arranca?, Audio a texto, Foto sin ubicación y ¿Contraseña robada?)
        // torrents (aria2): carpeta, minutos compartiendo al acabar (0 = nada), límite de bajada en KB/s (0 = sin límite), y las descargas de antes
        public string TorCarpeta = ""; public int TorCompartir = 30; public int TorLimite = 0; public int TorSubida = 0; public bool TorDespierto = true;
        public bool AhorroMemoria = true;  // YouTube Music y el Browser gastan menos cuando no se ven (Nucleo\Ahorro.cs)
        public bool VozTecla = true;       // comandos de voz: Ctrl+Alt+V escucha una orden
        public bool VozMagica = false;     // comandos de voz: escuchar siempre (solo con "oye cool …")
        public string MicroId = "", MicroNombre = "";   // el micro elegido, para todo ("" = el de Windows): Nucleo\MiMicro.cs
        public string VozMicro = "";       // comandos de voz: el micro elegido ("" = el de Windows por defecto)
        public bool YtAyuda = false;       // ya vio la ayuda del Browser integrado
        public string Sentado = "escondido"; // personaje en la barra de tareas: "escondido" (con el panel escondido), "siempre" o "nunca"
        public string PantallaAvisos = "auto"; // con varias pantallas, dónde van los avisos y el personaje de la barra: "auto" (donde no se juega), "principal" u "otra" (Pantallas.cs)
        public bool SentadoJuegos = true;  // también encima de juegos a pantalla completa (en vídeos nunca)
        public double SentadoX = -1;       // dónde está a lo largo de la barra (0..1 del ancho; -1 = la esquina de la derecha)
        public double SentadoTam = 1;      // tamaño del personaje de la barra (0.7 / 1 / 1.4)
        public bool SentadoAsoma = true;   // si una ventana ocupa su sitio, asoma la cabeza (si no, se esconde del todo)
        public bool SentadoHuye = false;   // asomado, se esconde si acercas el ratón (de serie no: no se podría coger)
        // clips (¡clipéalo!): apagado de serie; ClipSiempre = toda la pantalla, y no solo el juego; ClipCalidad = 720 / 1080 / original
        public bool ClipActivo = false; public bool ClipSiempre = false; public int ClipSeg = 30; public string ClipCalidad = "1080"; public int ClipFps = 60; public bool ClipMicro = false; public bool ClipPistas = true; public bool ClipAbrir = true; public string ClipTecla = "Ctrl+Alt+G"; public bool ClipResumen = false; public bool ClipVertical = true; public string ClipMusica = "";   // ClipMusica: "" = la de c00lgui, "no" = sin música, o un archivo
        public bool GrandeBola = true;     // pantalla completa: la bolita para volver mientras miras otra ventana
        public bool JuegosAviso = true;    // avisar cuando regalan un juego en Epic, Steam o GOG
        public string RulNo = "";          // ¿a qué juego?: los que no quiere que salgan, separados por |
        public bool LetActivo = false; public bool LetJuegos = true; public double LetTam = 1; public double LetX = -1; public double LetY = -1; public double LetRetraso = 0; public bool LetFuera = true; public bool LetOirSola = false; public bool LetDePruebas = false;   // letra flotante: apagada de serie (manda el título a LRCLIB); también jugando, tamaño y sitio (0..1 de la pantalla; -1 = abajo en medio)
        public string TraTecla = "Ctrl+Alt+T"; public string TraDe = "en";   // traducir la pantalla: la tecla y el idioma del juego
        public bool ActAviso = true; public string ActVisto = "";   // avisar de versiones nuevas de c00lgui, y la última de la que ya se avisó
        // perfil de Discord (Nucleo\PerfilDiscord.cs): apagado de serie. PerfilId = el Application ID (público) de la aplicación que crea la persona
        public bool PerfilActivo = false; public string PerfilId = ""; public bool PerfilMusica = true; public bool PerfilBoton = true;
        // luces LED (Nucleo\Luces.cs): apagado de serie. LucesModo = "skin", "fijo" o "arco"; LucesNo = aparatos quitados; LucesSi = placa, RAM y gráfica marcadas a mano; LucesTecla = la luz del teclado va con Bloq Despl
        public bool LucesActivo = false; public string LucesModo = "skin"; public string LucesColor = "FF0000"; public string LucesNo = ""; public string LucesSi = ""; public bool LucesTecla = false; public bool LucesReacciona = true;
        public bool CharlaGuardar = false; // guardar en un documento lo hablado con SeaDrive y c00lgui (Nucleo\Apuntes.cs)
        public bool YtUblock = true; public bool YtH264 = false; public bool YtPausar = false; public bool YtPanel = false; public string YtVentana = ""; public string YtMirado = ""; public int YtQuitados = 0;

        // lo del 26/12/2026 (Nuevas.cs): las teclas, el portapapeles (apagado de serie: es algo privado), cuánto juego, la carpeta de las capturas, la skin al abrir y la letra traducida
        public string TecBuscador = "Ctrl+Alt+Space"; public string TecRecorte = "Ctrl+Alt+S"; public string TecPortapapeles = "Ctrl+Alt+C"; public bool PorActivo = false; public bool PorPegar = true;
        public bool CalGrados = true; public bool JugContar = true; public bool EscContar = true; public int JugAviso = 0; public string RecCarpeta = ""; public string OrdCarpeta = ""; public string SkinAlAbrir = "ultima"; public string SkinDia = ""; public bool LetTraducir = false; public bool LetEstribillo = false; public string TecLetra = "Ctrl+Alt+L"; public string TecKaraoke = "Ctrl+Alt+K"; public int SilencioNoche = 0; public bool LetUsada = false;   // LetUsada: las teclas de la letra no se cogen hasta que la usa alguna vez

        // lo del 27/12/2026 (Vista.cs y sus herramientas). FpsActivo, apagado de serie; FpsSitio = ai / ad / bi / bd; FpsQue = solo / mas / todo
        public bool FpsActivo = false; public bool FpsPedido = false; public string FpsSitio = "ai"; public string FpsQue = "mas"; public string FpsTam = "2"; public string TecFps = ""; public string TecBrillo = ""; public int RadVol = 60; public string TecVozViva = "Ctrl+Alt+B"; public bool DecUsada = false; public string TecDecir = "Ctrl+Alt+D", TecLeer = "Ctrl+Alt+R"; public bool DicUsada = false; public string TecDictar = "Ctrl+Alt+H"; public string TecTraduce = "Ctrl+Alt+I"; public string TecCroPulsa = "NumPad1", TecCroDeshaz = "NumPad8", TecCroSalta = "NumPad2", TecCroPausa = "NumPad5", TecCroReinicia = "NumPad3"; public string SueCuando = "jugar"; public string SueSitio = "ad"; public string SueTam = "2"; public int SueSeg = 7; public bool SueOtros = true;   // el disco de «Ahora está sonando» (Suena.cs)
        static string Archivo => App.Ruta("ajustes.txt");
        // el orden de los campos es el del archivo (igual que el [ordered] de c00lgui)
        static IEnumerable<System.Reflection.FieldInfo> Campos => typeof(Ajustes).GetFields().Where(f => !f.IsStatic);

        public static Ajustes Cargar()
        {
            var a = new Ajustes();
            if (!File.Exists(Archivo)) return a;
            a.PanelBotones = "todos";   // un ajustes.txt de antes no trae esta línea: que no le desaparezcan botones a nadie
            string[] todo; try { todo = App.Lineas(Archivo); } catch (Exception ex) { App.Log("ajustes.txt", ex); a.BotonesV = int.MaxValue; return a; }   // sin saber su versión, no se le tocan los botones
            foreach (var l in todo)
            {
                var m = Regex.Match(l, @"^\s*(\w+)\s*=\s*(.*)$"); if (!m.Success) continue;
                var f = typeof(Ajustes).GetField(m.Groups[1].Value); if (f == null) continue;
                var v = m.Groups[2].Value.Trim();
                if (f.FieldType == typeof(bool)) f.SetValue(a, v == "si");
                else if (f.FieldType == typeof(int)) { if (int.TryParse(v, out var n)) f.SetValue(a, n); }
                else if (f.FieldType == typeof(double)) { if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) f.SetValue(a, d); }
                else f.SetValue(a, v);
            }
            // un archivo tocado a mano con números imposibles dejaba el panel invisible o sin tamaño
            a.Tamano = Entre(a.Tamano, .5, 3, 1.2); a.SentadoTam = Entre(a.SentadoTam, .3, 3, 1); a.LetTam = Entre(a.LetTam, .2, 5, 1);
            a.Opacidad = Math.Max(30, Math.Min(100, a.Opacidad)); a.Volumen = Math.Max(0, Math.Min(100, a.Volumen)); a.MusVolumen = Math.Max(0, Math.Min(100, a.MusVolumen));
            return a;
        }
        static double Entre(double v, double min, double max, double serie) => double.IsNaN(v) || v <= 0 ? serie : Math.Max(min, Math.Min(max, v));
        public void Guardar()
        {
            var l = Campos.Select(f =>
            {
                var v = f.GetValue(this);
                string t = v is bool b ? (b ? "si" : "no") : v is double d ? d.ToString(CultureInfo.InvariantCulture) : Convert.ToString(v, CultureInfo.InvariantCulture);
                return $"{f.Name} = {t}";
            });
            try { App.Escribir(Archivo, l, new UTF8Encoding(true)); } catch (Exception ex) { App.Log("ajustes.txt", ex); }
        }
    }

    // un botón del panel: Nombre | qué abre | web si el programa no está
    public class BotonDef
    {
        public string Nombre, Abrir, Web; public string Que; public Action Hacer;   // Que y Hacer: solo lo que sale al buscar (una cuenta, una skin…), que no es un botón de verdad
        public BotonDef(string n, string a, string w = "") { Nombre = n; Abrir = a; Web = w ?? ""; }
        public BotonDef Copia() => new BotonDef(Nombre, Abrir, Web);
    }

    public static class Botones
    {
        public static BotonDef[] DeSerie => Serie().ToArray();
        static readonly BotonDef[] Base =
        {
            new BotonDef("YouTube", "https://www.youtube.com"),
            new BotonDef("Browser integrado", "c00lgui:youtube"),
            new BotonDef("Mis navegadores", "c00lgui:navegadores"),
            new BotonDef("Descargar vídeos", "c00lgui:descargador"),
            new BotonDef("Torrents", "c00lgui:torrent"),
            new BotonDef("Música", "c00lgui:musica"),
            new BotonDef("Letra flotante", "c00lgui:letra"),
            new BotonDef("Taller", "c00lgui:taller"),
            new BotonDef("Audio a texto", "c00lgui:atexto"),
            new BotonDef("Foto sin ubicación", "c00lgui:fotolimpia"),
            new BotonDef("Editor", "c00lgui:editor"),
            new BotonDef("Clips", "c00lgui:clips"),
            new BotonDef("Juegos gratis", "c00lgui:juegos"),
            new BotonDef("Avísame si baja", "c00lgui:precios"),
            new BotonDef("¿A qué juego?", "c00lgui:ruleta"),
            new BotonDef("Traductor", "c00lgui:traductor"),
            new BotonDef("¿Está caído?", "c00lgui:caido"),
            new BotonDef("Fondos", "c00lgui:fondos"),
            new BotonDef("Escáner", "c00lgui:escaner"),
            new BotonDef("¿Contraseña robada?", "c00lgui:clave"),
            new BotonDef("Drivers", "c00lgui:drivers"),
            new BotonDef("¿Qué arranca?", "c00lgui:arranque"),
            new BotonDef("Mi disco", "c00lgui:disco"),
            new BotonDef("Hablar", "c00lgui:hablar"),
            new BotonDef("Anti-anuncios PC", "c00lgui:dns"),
            new BotonDef("Windows sin anuncios", "c00lgui:limpio"),
            new BotonDef("Comandos de voz", "c00lgui:voz"),
            new BotonDef("Word", "winword.exe", "https://www.office.com/launch/word"),
            new BotonDef("Excel", "excel.exe", "https://www.office.com/launch/excel"),
            new BotonDef("PowerPoint", "powerpnt.exe", "https://www.office.com/launch/powerpoint"),
            new BotonDef("Outlook", "outlook.exe", "https://outlook.live.com"),
            new BotonDef("OneNote", "onenote.exe", "https://www.onenote.com/notebooks"),
            new BotonDef("Access", "msaccess.exe"),
            new BotonDef("Publisher", "mspub.exe"),
            new BotonDef("Teams", "ms-teams:", "https://teams.microsoft.com"),
            new BotonDef("OneDrive", "https://onedrive.live.com"),
            new BotonDef("Office Web", "https://www.office.com"),
            new BotonDef("Bloc de notas", "notepad.exe"),
            new BotonDef("Calculadora", "calc.exe"),
            new BotonDef("Explorador", "explorer.exe"),
            new BotonDef("CMD", "cmd.exe"),
            new BotonDef("GitHub", "https://github.com"),
            new BotonDef("Wikipedia", "https://es.wikipedia.org"),
        };
        static string Archivo => App.Ruta("botones.txt");

        public static List<BotonDef> Cargar()
        {
            var l0 = CargarArchivo();
            // botones nuevos para quien ya tenía su botones.txt (una sola vez: si lo quita, no vuelve)
            if (App.Aj != null && App.Aj.BotonesV < 20)
            {
                if (File.Exists(Archivo))
                {
                    if (App.Aj.BotonesV < 1)
                    {
                        foreach (var b in l0) if (b.Abrir == "c00lgui:dns" && b.Nombre == "Sin anuncios") b.Nombre = "Anti-anuncios PC";
                        if (!l0.Any(b => b.Abrir == "c00lgui:youtube"))
                        {
                            int i = l0.FindIndex(b => b.Abrir.Contains("youtube.com"));
                            l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Browser integrado", "c00lgui:youtube"));
                        }
                    }
                    if (App.Aj.BotonesV < 2 && !l0.Any(b => b.Abrir == "c00lgui:voz"))
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:dns");
                        l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Comandos de voz", "c00lgui:voz"));
                    }
                    if (App.Aj.BotonesV < 3 && !l0.Any(b => b.Abrir == "c00lgui:torrent"))
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:descargador");
                        l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Torrents", "c00lgui:torrent"));
                    }
                    if (App.Aj.BotonesV < 4 && !l0.Any(b => b.Abrir == "c00lgui:drivers"))
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:escaner");
                        l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Drivers", "c00lgui:drivers"));
                    }
                    if (App.Aj.BotonesV < 5 && !l0.Any(b => b.Abrir == "c00lgui:navegadores"))
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:youtube");
                        l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Mis navegadores", "c00lgui:navegadores"));
                    }
                    if (App.Aj.BotonesV < 6)
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:editor"); if (i < 0) i = l0.Count - 1;
                        foreach (var (n, a) in new[] { ("Clips", "c00lgui:clips"), ("Juegos gratis", "c00lgui:juegos") }) if (!l0.Any(b => b.Abrir == a)) l0.Insert(++i, new BotonDef(n, a));
                    }
                    if (App.Aj.BotonesV < 7 && !l0.Any(b => b.Abrir == "c00lgui:disco"))
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:drivers");
                        l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Mi disco", "c00lgui:disco"));
                    }
                    if (App.Aj.BotonesV < 8 && !l0.Any(b => b.Abrir == "c00lgui:hablar"))
                    {
                        int i = l0.FindIndex(b => b.Abrir == "c00lgui:disco");
                        l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef("Hablar", "c00lgui:hablar"));
                    }
                    var nue = new List<(string n, string a, string tras)>(); if (App.Aj.BotonesV < 9) nue.AddRange(new[] { ("¿A qué juego?", "c00lgui:ruleta", "c00lgui:juegos"), ("Traductor", "c00lgui:traductor", "c00lgui:ruleta"), ("Windows sin anuncios", "c00lgui:limpio", "c00lgui:dns") });
                    if (App.Aj.BotonesV < 10) nue.AddRange(new[] { ("Letra flotante", "c00lgui:letra", "c00lgui:musica"), ("Avísame si baja", "c00lgui:precios", "c00lgui:juegos"), ("¿Está caído?", "c00lgui:caido", "c00lgui:traductor") });
                    if (App.Aj.BotonesV < 12) nue.AddRange(new[] { ("Audio a texto", "c00lgui:atexto", "c00lgui:taller"), ("Foto sin ubicación", "c00lgui:fotolimpia", "c00lgui:atexto"), ("¿Contraseña robada?", "c00lgui:clave", "c00lgui:escaner"), ("¿Qué arranca?", "c00lgui:arranque", "c00lgui:drivers") });
                    if (App.Aj.BotonesV < 13) nue.AddRange(Nuevas.Todas.Where(h => !h.SinBoton).Select(h => (h.Nombre, h.Abrir, "c00lgui:voz")));
                    else nue.AddRange((App.Aj.BotonesV < 14 ? new[] { "documentos", "hojas", "presentaciones", "calculadora", "minecraft" } : App.Aj.BotonesV < 15 ? new[] { "presentaciones", "minecraft" } : App.Aj.BotonesV < 16 ? new[] { "minecraft" } : new string[0]).Concat(App.Aj.BotonesV < 17 ? new[] { "fps", "novedades", "gente", "radio", "cancion", "velocidad", "capitulos", "deanime", "crono", "vozviva", "personaje" } : new string[0]).Concat(App.Aj.BotonesV < 18 ? new[] { "brillo", "mandar", "pdf", "partes", "agrandar", "movil" } : new string[0]).Concat(App.Aj.BotonesV < 19 ? new[] { "botonera", "envivo", "dictar", "decir", "chat", "directo" } : new string[0]).Concat(new[] { "partidas", "miskin", "juntos" }).Select(Nuevas.De).Where(h => h != null).Select(h => (h.Nombre, h.Abrir, "c00lgui:voz")));   // 14 = Documentos, Hojas de cálculo y Calculadora; 15 = Presentaciones; 16 = Servidor de Minecraft; 17, 18 y 19 = las de la 9.6
                    foreach (var (n, a, tras) in nue)
                        if (!l0.Any(b => b.Abrir == a)) { int i = l0.FindIndex(b => b.Abrir == tras); l0.Insert(i >= 0 ? i + 1 : l0.Count, new BotonDef(n, a)); }
                    Guardar(l0);
                }
                else if (App.Aj.BotonesV < 11) App.Aj.OrdenBotones = "uso";   // 24/12/2026: los más usados primero, de serie. Quien se hizo su propia lista (botones.txt) se queda con su orden
                App.Aj.BotonesV = 20; App.Aj.Guardar();
            }
            return l0;
        }
        static List<BotonDef> Serie() { var l = Base.Select(b => b.Copia()).ToList(); l.InsertRange(l.FindIndex(b => b.Abrir == "c00lgui:voz") + 1, Nuevas.Todas.Where(h => !h.SinBoton).Select(h => new BotonDef(h.Nombre, h.Abrir))); return l; }
        static List<BotonDef> CargarArchivo()
        {
            if (!File.Exists(Archivo)) return Serie();
            var l = new List<BotonDef>();
            string[] todo; try { todo = App.Lineas(Archivo); } catch (Exception ex) { App.Log("botones.txt", ex); return Serie(); }
            foreach (var t in todo)
            {
                if (Regex.IsMatch(t, @"^\s*(#|$)")) continue;
                var p = t.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length < 2 || p[0] == "" || p[1] == "") continue;
                l.Add(new BotonDef(p[0].StartsWith("\\#") ? p[0].Substring(1) : p[0], p[1], p.Length >= 3 ? p[2] : ""));
            }
            return l.Count == 0 ? Serie() : l;
        }
        public static bool Guardar(List<BotonDef> lista)
        {
            var l = new List<string>
            {
                "# Botones del panel, en orden. Una línea por botón:",
                "#   Nombre | qué abre (web, programa, archivo o carpeta) | web si el programa no está instalado (opcional)",
                "# Se puede cambiar desde el panel: Ajustes > Editar botones. Borra este archivo para volver a los de serie.",
                ""
            };
            string N(string n) => n.StartsWith("#") ? "\\" + n : n;   // un nombre que empieza por # no es un comentario
            l.AddRange(lista.Select(b => new BotonDef(N(b.Nombre), b.Abrir, b.Web)).Select(b => string.IsNullOrEmpty(b.Web) ? $"{b.Nombre} | {b.Abrir}" : $"{b.Nombre} | {b.Abrir} | {b.Web}"));
            try { App.Escribir(Archivo, l, new UTF8Encoding(true)); return true; } catch (Exception ex) { App.Log("botones.txt", ex); return false; }
        }
    }
}
