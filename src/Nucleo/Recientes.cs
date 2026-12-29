// EL BUSCADOR SE ACUERDA Y ENTIENDE OTRAS PALABRAS (28/12/2026).
//   - Recientes: lo último que abriste desde el buscador. Sale con la caja vacía, y lo que ya elegiste escribiendo «fo» sale el primero la próxima vez que escribas «fo». Supr quita uno. Se guarda en recientes.json, solo en este PC.
//   - Sinonimos: «bajar vídeo» lleva a Descargar vídeos aunque el botón no se llame así. Una herramienta nueva = una línea en Otras.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Exe
{
    public static class Recientes
    {
        public class R { public string Clave = "", Nombre = "", Que = "", Q = ""; }
        const int TOPE = 40; static List<R> l; public static List<R> Lista => l ??= Almacen.Leer<List<R>>("recientes.json"); public static void Olvidar() => l = null;
        static void Guardar() => Almacen.Guardar("recientes.json", Lista);
        /// se ha abierto esto escribiendo eso. Lo que no se puede repetir (cuentas, avisos, órdenes) no se apunta
        public static void Apuntar(Cosa c, string escrito)
        {
            if (string.IsNullOrEmpty(c?.Clave)) return; var q = Temas.Llano(escrito ?? "").Trim(); var viejo = Lista.FirstOrDefault(x => x.Clave == c.Clave); if (q == "" && viejo != null) q = viejo.Q;
            Lista.RemoveAll(x => x.Clave == c.Clave); Lista.Insert(0, new R { Clave = c.Clave, Nombre = c.Nombre, Que = c.Que, Q = q }); if (Lista.Count > TOPE) Lista.RemoveRange(TOPE, Lista.Count - TOPE); Guardar();
        }
        public static void Quitar(string clave) { if (Lista.RemoveAll(x => x.Clave == clave) > 0) Guardar(); }
        /// otra vez la misma cosa, o null si ya no está (un archivo borrado, un botón quitado…)
        static Cosa Otra(R r)
        {
            int i = r.Clave.IndexOf(':'); if (i < 0) return null; string t = r.Clave.Substring(0, i), v = r.Clave.Substring(i + 1);
            switch (t)
            {
                case "boton": { var b = App.Botones.FirstOrDefault(x => x.Nombre == v); return b == null ? null : Listo.DeBoton(b); }
                case "herr": return Sinonimos.DeClave(v);
                case "skin": return App.OrdenSkins.Contains(v) && !App.Archivadas.Contains(v) ? Listo.DeSkin(v) : null;
                case "juego": return new Cosa { Tipo = "juego", Clave = r.Clave, Nombre = r.Nombre, Que = r.Que, Hacer = () => Listo.Abrir(v, null) };
                case "programa": return new Cosa { Tipo = "programa", Clave = r.Clave, Nombre = r.Nombre, Que = r.Que, Hacer = () => Listo.Abrir("explorer.exe", "shell:AppsFolder\\" + v) };
                case "archivo": bool c = Directory.Exists(v); return c || File.Exists(v) ? Listo.DeArchivo(v, r.Nombre, c) : null;
            }
            return null;
        }
        public static List<Cosa> Ultimas(int n) => Lista.Select(Otra).Where(c => c != null).Take(n).ToList();
        /// lo que elegiste otra vez escribiendo esto (o el principio de esto)
        public static Cosa Aprendido(string t) { var q = Temas.Llano(t ?? "").Trim(); if (q.Length < 2) return null; foreach (var r in Lista.Where(x => x.Q.StartsWith(q))) { var c = Otra(r); if (c != null) return c; } return null; }
    }

    public static class Sinonimos
    {
        // clave de la herramienta | cómo la llamaría alguien que no sabe su nombre (sin tildes). Palabras sueltas o frases, separadas por comas
        static readonly (string clave, string frases)[] Otras =
        {
            ("descargador", "bajar video, bajar musica, descargar youtube, youtube a mp3, bajar cancion, descargar mp3, bajar tiktok, bajar twitch"), ("torrent", "magnet, bajar pelicula, utorrent, qbittorrent"), ("letra", "lyrics, karaoke, subtitulos de cancion, cantar"), ("musica", "canciones, reproductor, spotify, mp3"),
            ("editor", "editar video, cortar video, capcut, premiere, montar video, recortar video"), ("taller", "convertir video, convertir foto, pasar a mp4, pasar a mp3, gif, comprimir video, quitar fondo"), ("clips", "grabar pantalla, grabar juego, medal, shadowplay, grabar partida, capturar video"),
            ("disco", "limpiar pc, liberar espacio, espacio, disco lleno, borrar basura, limpieza, encoger juegos, comprimir juegos, que ocupen menos"), ("escaner", "virus, antivirus, malware, analizar archivo"), ("drivers", "controladores, actualizar grafica, nvidia, amd"), ("arranque", "inicio de windows, programas al encender, el pc tarda en encender, arranca lento"),
            ("dns", "bloquear anuncios, adblock, quitar anuncios, sin publicidad"), ("limpio", "quitar publicidad de windows, bing, copilot, bloatware"), ("caido", "no funciona, servidores, no me va discord, no carga"), ("clave", "contrasena filtrada, hackeado, me han robado la cuenta"), ("fotolimpia", "quitar ubicacion, metadatos, exif, donde se hizo la foto"),
            ("juegos", "epic, regalan, gratis, free"), ("ruleta", "no se a que jugar, aburrido, elegir juego"), ("precios", "ofertas, rebajas, steam barato, descuento"), ("atexto", "transcribir, pasar audio a texto, nota de voz, whatsapp audio"), ("traductor", "traducir, ingles, japones, idioma"), ("fondos", "wallpaper, fondo de pantalla, fondo animado"),
            ("hablar", "chatgpt, ia, preguntar, asistente"), ("voz", "ordenes de voz, hablar al pc, microfono"), ("navegadores", "chrome, firefox, edge, historial"),
            ("documentos", "word, escribir, carta, trabajo de clase"), ("hojas", "excel, tabla, formulas, gastos"), ("presentaciones", "powerpoint, diapositivas, exposicion"), ("calculadora", "sumar, grafica, ecuacion, matematicas"), ("portapapeles", "copiar y pegar, lo que copie, ctrl v"), ("recorte", "captura, pantallazo, screenshot, copiar texto de una imagen, color de la pantalla, cuentagotas"),
            ("avisos", "alarma, temporizador, recordatorio, cuenta atras, despertador"), ("notas", "apuntar, lista de tareas, tareas, post it, papelito, lista de la compra"), ("rutinas", "automatizar, abrir varias cosas, modo juego"), ("volumen", "bajar discord, mezclador, subir el juego, sonido de cada programa"), ("jugado", "horas jugadas, tiempo de juego, vicio"),
            ("minecraft", "server, jugar con amigos, mods, aternos"), ("novedades", "parche, actualizacion del juego, notas del parche"), ("gente", "jugadores, steamdb, cuanta gente, steam charts"), ("radio", "emisora, fm, noticias"), ("cancion", "shazam, reconocer musica, que suena"), ("velocidad", "speedtest, ping, wifi lento, megas, internet lento"),
            ("capitulos", "anime, estreno, crunchyroll, proximo capitulo"), ("deanime", "de donde es esta imagen, buscar anime por foto, sauce"), ("crono", "livesplit, speedrun, tiempo"), ("vozviva", "voicemod, cambiador de voz, voz de robot, voz de chica, autotune, quitar ruido del micro"), ("botonera", "soundboard, efectos de sonido, sonidos para discord, bocina"), ("personaje", "vtuber, pngtuber, avatar"),
            ("juntos", "peli con amigos, pelicula, serie, cine, watch party, teleparty, syncplay, sincronizar video, maraton"), ("fps", "rendimiento, va lento, tirones, afterburner, rivatuner"), ("brillo", "pantalla oscura, modo noche, luz azul, monitor"), ("miskin", "crear personaje, mi personaje, personalizar, foto, avatar, skin propia, colores del panel"), ("partidas", "save, saves, guardado, copia de partida, ludusavi, se me ha borrado la partida"), ("mandar", "wetransfer, archivo grande, enviar, pasar archivos"), ("pdf", "firmar, juntar pdf, rellenar formulario, dni"), ("partes", "quitar voz, instrumental, acapella, stems, remix"), ("agrandar", "mejorar calidad, foto borrosa, upscale, 4k, mas resolucion"),
            ("envivo", "traducir video, traducir discord, live caption, closed captions, transcribir en vivo, que dicen, no oigo"), ("dictar", "dictado, voz a texto, speech to text, escribir hablando, transcribir lo que digo, traducir lo que escribo, chat en ingles, hablar en ingles, escribir en ingles"), ("decir", "tts, texto a voz, text to speech, leer en voz alta, no tengo micro, locutor, narrador, loquendo, hablar escribiendo"), ("chat", "twitch, chat de twitch, streamer, un solo monitor, leer el chat, tts chat, chat overlay"), ("directo", "obs, stream, streaming, twitch, overlay, retransmitir, cuenta atras del directo"), ("movil", "mando a distancia, control remoto, telefono"), ("escuchado", "wrapped, canciones mas escuchadas, resumen de musica"), ("ensenalo", "tiktok, compartir skin, grabar panel"), ("ordenar", "limpiar descargas, carpeta desordenada, organizar"), ("apagar", "apagar pc, dormir, suspender, apagar luego"),
        };
        public static IEnumerable<string> Claves => Otras.Select(o => o.clave);
        static readonly HashSet<string> paja = new HashSet<string>("el la los las un una unos de del a al en por para con que me mi mis quiero como se puedo hacer mas mucho y o es".Split(' '));
        public static string[] Palabras(string t) => Temas.Llano(t ?? "").Split(" ,.;:!¡()«»\"".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).Where(p => !paja.Contains(p)).ToArray();
        static bool Casa(string p, string f) { if (f.StartsWith(p)) return true; int n = 0, m = Math.Min(p.Length, f.Length); while (n < m && p[n] == f[n]) n++; return n >= 4 && n >= m - 1; }   // «grabando» y «grabar», «juego» y «juegos»
        /// las herramientas que encajan, la que mejor primero
        public static List<string> Buscar(string t)
        {
            var q = Palabras(t); if (q.Length == 0 || q.Sum(p => p.Length) < 3) return new List<string>();
            double Nota(string clave, string frases)
            {
                var fs = frases.Split(',').Select(Palabras).ToList(); fs.Add(Palabras((App.Botones.FirstOrDefault(b => b.Abrir == "c00lgui:" + clave)?.Nombre ?? Nuevas.De(clave)?.Nombre))); double en = q.Count(p => fs.Any(w => w.Any(x => Casa(p, x)))) / (double)q.Length; if (en < 0.66) return 0;
                return en + fs.Where(w => w.Length > 0).Max(w => { int k = q.Count(p => w.Any(x => Casa(p, x))); return k / (double)q.Length + k / (double)w.Length; });   // mejor cuanto más se parezca a una sola frase
            }
            return Otras.Select(o => (o.clave, n: Nota(o.clave, o.frases))).Where(x => x.n > 0).OrderByDescending(x => x.n).Select(x => x.clave).ToList();
        }
        public static Cosa DeClave(string clave)
        {
            var b = App.Botones.FirstOrDefault(x => x.Abrir == "c00lgui:" + clave); if (b != null) return Listo.DeBoton(b); var h = Nuevas.De(clave); if (h == null) return null;
            return new Cosa { Tipo = "boton", Clave = "herr:" + clave, Nombre = h.Nombre, Que = h.Que, Hacer = () => Herramientas.Abrir(clave, null) };
        }
    }
}
