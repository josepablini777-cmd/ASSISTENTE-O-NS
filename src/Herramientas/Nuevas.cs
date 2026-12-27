// LISTA DE HERRAMIENTAS NUEVAS (26/12/2026). Antes, un botón nuevo se apuntaba en 8 sitios; estas se apuntan aquí en una línea y todos lo leen:
//   botones de serie (Botones), abrir (Herramientas.Abrir), tema y explicación (Temas), menú del icono, voz, cambio de tamaño y cierre.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public class HerrNueva
    {
        public string Clave, Nombre, Tema, Que, Frase; public Action Mostrar, Cerrar; public Func<Form> Ventana; public string[] Voz;
        public string Abrir => "c00lgui:" + Clave;
    }
    public static class Nuevas
    {
        /// las que el usuario eligió el 26/12/2026; las demás, solo en la versión de pruebas (Lab.Todo)
        static readonly string[] elegidas = { "documentos", "hojas", "presentaciones", "calculadora", "buscador", "volumen", "jugado", "escuchado", "minecraft", "fps", "novedades", "gente", "radio", "cancion", "velocidad" };
        public static HerrNueva[] Todas => todas ??= Hechas.Where(h => Lab.Todo || elegidas.Contains(h.Clave)).ToArray(); static HerrNueva[] todas;
        static readonly HerrNueva[] Hechas =
        {
            new HerrNueva { Clave = "documentos", Nombre = "Documentos", Tema = "MI PC", Que = "lee y escribe archivos de Word", Frase = "Para escribir. Abre los de Word y los guarda igual.", Mostrar = Oficina.Documentos, Ventana = () => null, Cerrar = Oficina.CerrarTodo, Voz = new[] { "abre los documentos", "nuevo documento" } },
            new HerrNueva { Clave = "hojas", Nombre = "Hojas de cálculo", Tema = "MI PC", Que = "lee y hace archivos de Excel, con fórmulas", Frase = "Tablas con fórmulas. Abre los de Excel y los guarda igual.", Mostrar = Oficina.Hojas, Ventana = () => null, Cerrar = Oficina.CerrarTodo, Voz = new[] { "abre las hojas de cálculo", "nueva hoja de cálculo" } },
            new HerrNueva { Clave = "presentaciones", Nombre = "Presentaciones", Tema = "MI PC", Que = "hace y abre presentaciones de PowerPoint", Frase = "Para hacer diapositivas. Abre las de PowerPoint y las guarda igual.", Mostrar = Oficina.Presentaciones, Ventana = () => null, Cerrar = Oficina.CerrarTodo, Voz = new[] { "abre las presentaciones", "nueva presentación" } },
            new HerrNueva { Clave = "calculadora", Nombre = "Calculadora", Tema = "MI PC", Que = "científica y con gráficas", Frase = "Escribe la cuenta. Si lleva una x, te dibujo la gráfica.", Mostrar = Calculadora.Mostrar, Ventana = () => Calculadora.Ventana, Cerrar = Calculadora.CerrarTodo, Voz = new[] { "abre la calculadora", "calculadora" } },
            new HerrNueva { Clave = "buscador", Nombre = "Buscador", Tema = "MI PC", Que = "cuentas, archivos, juegos y órdenes", Frase = "Escribe lo que sea: una cuenta, un archivo, un juego o una orden.", Mostrar = Buscador.Mostrar, Ventana = () => Buscador.Ventana, Cerrar = Buscador.CerrarTodo, Voz = new[] { "abre el buscador", "busca en mi pc" } },
            new HerrNueva { Clave = "portapapeles", Nombre = "Portapapeles", Tema = "MI PC", Que = "todo lo último que has copiado", Frase = "Aquí sale lo que vas copiando: un clic y lo tienes otra vez.", Mostrar = Portapapeles.Mostrar, Ventana = () => Portapapeles.Ventana, Cerrar = Portapapeles.CerrarTodo, Voz = new[] { "abre el portapapeles", "qué he copiado" } },
            new HerrNueva { Clave = "recorte", Nombre = "Recortar pantalla", Tema = "MI PC", Que = "copia un trozo, su texto o su color", Frase = "Marca con el ratón el trozo de pantalla que quieras. Esc para salir.", Mostrar = Recorte.Mostrar, Ventana = () => null, Cerrar = Recorte.CerrarTodo, Voz = new[] { "recorta la pantalla", "haz una captura", "copia el texto de la pantalla" } },
            new HerrNueva { Clave = "avisos", Nombre = "Avísame luego", Tema = "MI PC", Que = "temporizadores y recordatorios", Frase = "Dime cuándo y qué: «pizza en 12 min» o «a las 18:30 llamar».", Mostrar = Avisos.Mostrar, Ventana = () => Avisos.Ventana, Cerrar = Avisos.CerrarTodo, Voz = new[] { "pon un temporizador", "abre los avisos", "recuérdame algo" } },
            new HerrNueva { Clave = "notas", Nombre = "Notas", Tema = "MI PC", Que = "papelitos en la pantalla", Frase = "Tus papelitos. Se guardan solos mientras escribes.", Mostrar = Notas.Mostrar, Ventana = () => Notas.Ventana, Cerrar = Notas.CerrarTodo, Voz = new[] { "abre las notas", "mis notas" } },
            new HerrNueva { Clave = "rutinas", Nombre = "Rutinas", Tema = "MI PC", Que = "un botón que hace varias cosas", Frase = "Una rutina abre varias cosas de una vez. Prueba «A jugar».", Mostrar = Rutinas.Mostrar, Ventana = () => Rutinas.Ventana, Cerrar = Rutinas.CerrarTodo, Voz = new[] { "abre las rutinas", "mis rutinas" } },
            new HerrNueva { Clave = "volumen", Nombre = "Volumen por app", Tema = "MI PC", Que = "baja Discord sin bajar el juego", Frase = "Cada programa con su volumen.", Mostrar = Mezclador.Mostrar, Ventana = () => Mezclador.Ventana, Cerrar = Mezclador.CerrarTodo, Voz = new[] { "volumen de cada app", "abre el mezclador" } },
            new HerrNueva { Clave = "jugado", Nombre = "¿Cuánto juego?", Tema = "JUEGOS", Que = "tus horas de cada juego", Frase = "Lo que has jugado esta semana. Solo lo ves tú.", Mostrar = Jugado.Mostrar, Ventana = () => Jugado.Ventana, Cerrar = Jugado.CerrarTodo, Voz = new[] { "cuánto juego", "cuánto he jugado" } },
            new HerrNueva { Clave = "minecraft", Nombre = "Servidor de Minecraft", Tema = "JUEGOS", Que = "crea uno en tu PC, con mods y para tus amigos", Frase = "Elige versión y mods, y yo lo monto. Tus amigos entran con una dirección.", Mostrar = Minecraft.Mostrar, Ventana = () => Minecraft.Ventana, Cerrar = Minecraft.CerrarTodo, Voz = new[] { "abre el servidor de minecraft", "mi servidor de minecraft", "servidor de minecraft" } },
            new HerrNueva { Clave = "novedades", Nombre = "¿Qué ha cambiado?", Tema = "JUEGOS", Que = "los parches de tus juegos, en español", Frase = "Lo nuevo de tus juegos de Steam, traducido.", Mostrar = SteamCosas.Novedades, Ventana = () => SteamCosas.N.F, Cerrar = SteamCosas.CerrarTodo, Voz = new[] { "qué ha cambiado en mis juegos", "novedades de mis juegos" } },
            new HerrNueva { Clave = "gente", Nombre = "¿Está muerto?", Tema = "JUEGOS", Que = "cuánta gente juega ahora a un juego", Frase = "Dime un juego y te digo si queda alguien.", Mostrar = SteamCosas.Gente, Ventana = () => SteamCosas.M.F, Cerrar = SteamCosas.CerrarTodo, Voz = new[] { "está muerto este juego", "cuánta gente juega" } },
            new HerrNueva { Clave = "radio", Nombre = "Radio", Tema = "VÍDEO", Que = "emisoras de todo el mundo, sin cuenta", Frase = "Elige país o estilo. Las que te gusten, con un corazón.", Mostrar = Radio.Mostrar, Ventana = () => Radio.V.F, Cerrar = Radio.CerrarTodo, Voz = new[] { "abre la radio", "pon la radio" } },
            new HerrNueva { Clave = "cancion", Nombre = "¿Qué canción es?", Tema = "VÍDEO", Que = "oye lo que suena y te dice cuál es", Frase = "Pon la canción y dale a escuchar.", Mostrar = Cancion.Mostrar, Ventana = () => Cancion.V.F, Cerrar = Cancion.CerrarTodo, Voz = new[] { "qué canción es esta", "qué canción es", "cómo se llama esta canción" } },
            new HerrNueva { Clave = "velocidad", Nombre = "Test de velocidad", Tema = "WEB", Que = "lo rápido que va tu internet y para qué te da", Frase = "Veinte segundos y te digo para qué te da.", Mostrar = Velocidad.Mostrar, Ventana = () => Velocidad.V.F, Cerrar = Velocidad.CerrarTodo, Voz = new[] { "test de velocidad", "cómo va internet" } },
            new HerrNueva { Clave = "fps", Nombre = "FPS en pantalla", Tema = "JUEGOS", Que = "los FPS y los tirones mientras juegas", Frase = "Te pongo los FPS en una esquina. Al acabar, un resumen.", Mostrar = Fps.Mostrar, Ventana = () => Fps.V.F, Cerrar = Fps.CerrarTodo, Voz = new[] { "pon los fps", "abre los fps" } },
            new HerrNueva { Clave = "escuchado", Nombre = "Lo que más escuchas", Tema = "VÍDEO", Que = "tus canciones y artistas, como un resumen", Frase = "Esto es lo que más pones. Un clic en una canción y suena.", Mostrar = Escuchado.Mostrar, Ventana = () => Escuchado.Ventana, Cerrar = Escuchado.CerrarTodo, Voz = new[] { "lo que más escucho", "mis canciones más escuchadas" } },
            new HerrNueva { Clave = "ensenalo", Nombre = "Enséñalo", Tema = "VÍDEO", Que = "foto o vídeo de tu panel para TikTok", Frase = "Una foto o un vídeo de mí, listo para enseñar.", Mostrar = Ensenalo.Mostrar, Ventana = () => Ensenalo.Ventana, Cerrar = Ensenalo.CerrarTodo, Voz = new[] { "enseña el panel", "graba el panel" } },
            new HerrNueva { Clave = "ordenar", Nombre = "Ordenar Descargas", Tema = "MI PC", Que = "cada archivo a su carpeta, y se deshace", Frase = "Te enseño qué movería. No toco nada hasta que digas que sí.", Mostrar = Ordenar.Mostrar, Ventana = () => Ordenar.Ventana, Cerrar = Ordenar.CerrarTodo, Voz = new[] { "ordena mis descargas", "ordenar descargas" } },
            new HerrNueva { Clave = "apagar", Nombre = "Apagar solo", Tema = "MI PC", Que = "apaga el PC a una hora o al acabar", Frase = "Apago el PC cuando me digas, o cuando acaben las descargas.", Mostrar = Apagar.Mostrar, Ventana = () => Apagar.Ventana, Cerrar = Apagar.CerrarTodo, Voz = new[] { "apaga el pc luego", "apagar solo" } },
        };
        public static HerrNueva De(string clave) => Todas.FirstOrDefault(h => h.Clave == clave);
        /// lo que tiene que estar en marcha desde que se abre c00lgui
        public static void AlArrancar() { foreach (var a in Lab.Todo ? new Action[] { Avisos.AlArrancar, Notas.AlArrancar, Portapapeles.AlArrancar, Jugado.AlArrancar, Escuchado.AlArrancar, Rutinas.AlArrancar, Fps.AlArrancar, Teclas.AlArrancar } : new Action[] { Jugado.AlArrancar, Escuchado.AlArrancar, Fps.AlArrancar, Teclas.AlArrancar }) try { a(); } catch (Exception ex) { App.Log("nuevas: arrancar", ex); } }
        public static void CerrarTodo() { foreach (var h in Todas) try { h.Cerrar(); } catch (Exception ex) { App.Log("nuevas: cerrar " + h.Clave, ex); } try { Teclas.Quitar(); } catch { } }
    }
}
