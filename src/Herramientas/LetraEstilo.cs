// =====================================================================
//  LETRA FLOTANTE, el aspecto: LetraEstilo = todo lo que se puede cambiar (se guarda en letras\estilo.json) y los estilos ya hechos;
//  LetraPintor = quien la dibuja. Lo usan igual la pantalla y la vista previa, así que lo que se ve en la ventana es lo que sale.
//  Pintar solo depende de la canción (línea y segundo) y de un reloj: el mismo momento da siempre el mismo dibujo.
//  Rápido a propósito: lo caro de cada letra (sombra, brillo y borde) se dibuja una vez y se guarda (Pieza.Bajo); en cada cuadro solo se coloca y se rellena.
//  Con el modo epilepsia no hay temblores, glitch, latidos, partículas ni arcoíris en marcha: solo aparecer y el relleno del karaoke.
//  Un efecto nuevo = su nombre en Entradas / Movimientos / Particulas y su cuenta en Colocar (por letra) o Fila (la línea entera).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Exe
{
    public class LetraEstilo
    {
        public string Nombre = "CLÁSICA", Fuente = "Segoe UI"; public bool Negrita = true, Cursiva, Mayus;
        public int Tam = 100, Ancho = 52, Lineas = 3, Alinear = 1;   // Tam y Ancho en %; Lineas 1 = la que toca, 2 = y la siguiente, 3 = y la anterior; Alinear 0 izquierda, 1 centro, 2 derecha
        public string Modo = "skin", Color1 = "78FFFF", Color2 = "FF5AC8", Sin = "FFFFFF", Otras = "FFFFFF", ColBorde = "000000", ColBrillo = "", ColFondo = "000000";   // ColBrillo vacío = el de la letra
        public int Borde = 50, Sombra = 30, Brillo = 0, Opaco = 100, Opaco2 = 70, FondoOpaco = 60; public string Fondo = "nada";
        public string Entrada = "aparecer", Karaoke = "nada", Mueve = "nada", Particulas = "nada"; public int Fuerza = 100;
        // Reparto = dónde sale (ver Repartos); Salida = cómo se va la frase cantada; AltoLado = a qué altura en los modos de los lados (%); Tonos = los de la portada para el arcoíris (no se guarda)
        public string Reparto = "uno", Salida = "nada"; public string Corte = "cartel", Fuente2 = "", Fuente3 = "", ColTinta = "2B2A33";   // solo en MONTAJE (LetraMontaje.cs): cuál, la fuente de las palabras pequeñas, la manuscrita y la tinta sobre papel claro
        public int AltoLado = 45; internal Color[] Tonos;
        /// cada frase en su ventanita, sin las de antes y después
        public bool Suelta => Reparto == "lados" || Reparto == "turnos" || Reparto == "sitios";
        public static readonly (string id, string t)[] Repartos = { ("uno", "EN SU SITIO"), ("hondo", "PROFUNDIDAD"), ("lados", "LOS DOS LADOS"), ("turnos", "UN LADO Y OTRO"), ("sitios", "EN VARIOS SITIOS"), ("montaje", "MONTAJE") };
        public static readonly (string id, string t)[] Cortes = { ("cartel", "CARTEL"), ("postal", "POSTAL"), ("recortes", "RECORTES"), ("memoria", "MEMORIA"), ("pixel", "PÍXELES"), ("cubo", "CUBO"), ("dialogo", "DIÁLOGO"), ("chat", "CHAT"), ("galaxia", "GALAXIA"), ("vhs", "VHS") };
        public static readonly (string id, string t)[] Salidas = { ("nada", "SIN MÁS"), ("apagar", "SE APAGA"), ("cerca", "VIENE HACIA TI"), ("lejos", "SE ALEJA"), ("caer", "SE CAE"), ("romper", "SE DESHACE"), ("abrir", "SE ABRE") };
        public LetraEstilo Copia() => (LetraEstilo)MemberwiseClone();

        public static readonly (string id, string t)[] Modos = { ("skin", "EL DE LA SKIN"), ("fijo", "UN COLOR"), ("abajo", "DEGRADADO ↓"), ("lado", "DEGRADADO →"), ("arco", "ARCOÍRIS") };
        public static readonly (string id, string t)[] Fondos = { ("nada", "NINGUNO"), ("pastilla", "PASTILLA"), ("caja", "CAJA"), ("franja", "FRANJA"), ("terminal", "TERMINAL") };
        public static readonly (string id, string t)[] Entradas = { ("nada", "DE GOLPE"), ("aparecer", "APARECER"), ("subir", "SUBIR"), ("rodar", "RODAR"), ("zoom", "ZOOM"), ("maquina", "MÁQUINA"), ("caer", "CAER"), ("voltear", "VOLTERETA"), ("juntar", "JUNTARSE"), ("estirar", "ESTIRAR"), ("lejos", "DESDE LEJOS"), ("cerca", "DESDE CERCA"), ("lados", "DE LOS LADOS"), ("centro", "DESDE EL CENTRO"), ("azar", "CADA VEZ UNA") };
        public static readonly (string id, string t)[] Karaokes = { ("nada", "NO"), ("relleno", "SE RELLENA"), ("palabra", "SALTA LA PALABRA"), ("saltito", "SALTAN LAS LETRAS") };
        public static readonly (string id, string t)[] Movimientos = { ("nada", "QUIETA"), ("onda", "ONDA"), ("latido", "LATIDO"), ("flotar", "FLOTAR"), ("temblor", "TEMBLOR"), ("glitch", "GLITCH"), ("columpio", "COLUMPIO"), ("fondo", "VA Y VIENE") };
        public static readonly (string id, string t)[] Particulas_ = { ("nada", "NADA"), ("notas", "NOTAS"), ("estrellas", "ESTRELLAS"), ("corazones", "CORAZONES"), ("burbujas", "BURBUJAS"), ("nieve", "NIEVE"), ("chispas", "CHISPAS"), ("petalos", "PÉTALOS") };

        static LetraEstilo E(string n, string fuente, Action<LetraEstilo> pon) { var e = new LetraEstilo { Nombre = n, Fuente = fuente }; pon(e); return e; }
        /// los ya hechos. Fuente = la primera que haya en el PC (las de Office no las tiene todo el mundo)
        public static readonly LetraEstilo[] Hechos =
        {
            E("CLÁSICA", "Segoe UI", e => { }),
            E("KARAOKE", "Arial Black|Segoe UI Black", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "28B4FF"; e.Borde = 70; e.ColBorde = "FFFFFF"; e.Sin = "1E1E32"; e.Otras = "3C3C5A"; e.Karaoke = "relleno"; e.Entrada = "nada"; e.Lineas = 2; e.Sombra = 60; }),
            E("NEÓN", "Bauhaus 93|Bahnschrift", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FFD2F5"; e.ColBrillo = "FF28C8"; e.Brillo = 90; e.Borde = 12; e.ColBorde = "FF28C8"; e.Otras = "8CDCFF"; e.Sombra = 0; e.Karaoke = "relleno"; e.Sin = "7A3C70"; }),
            E("RODANTE", "Segoe UI Black|Segoe UI", e => { e.Entrada = "rodar"; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.Sin = "8C8C96"; e.Karaoke = "relleno"; e.Borde = 30; e.Alinear = 0; e.Opaco2 = 50; }),
            E("CINE", "Arial", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.Borde = 0; e.Sombra = 0; e.Fondo = "pastilla"; e.FondoOpaco = 70; e.Lineas = 1; e.Entrada = "nada"; e.Tam = 90; }),
            E("ARCOÍRIS", "Cooper Black|Arial Black", e => { e.Negrita = false; e.Modo = "arco"; e.Borde = 60; e.Mueve = "onda"; e.Entrada = "aparecer"; }),
            E("CÓMIC", "Showcard Gothic|Comic Sans MS", e => { e.Negrita = false; e.Modo = "abajo"; e.Color1 = "FFF03C"; e.Color2 = "FF7814"; e.Borde = 90; e.Sombra = 80; e.Entrada = "zoom"; e.Karaoke = "palabra"; e.Sin = "FFFFFF"; }),
            E("TERMINAL", "Consolas", e => { e.Modo = "fijo"; e.Color1 = "3CFF50"; e.Otras = "28A03C"; e.Borde = 0; e.Brillo = 25; e.Fondo = "caja"; e.FondoOpaco = 78; e.Entrada = "maquina"; e.Alinear = 0; }),
            E("TERROR", "Chiller|Impact", e => { e.Modo = "abajo"; e.Color1 = "FF5046"; e.Color2 = "BE1414"; e.Otras = "B4A0A0"; e.Borde = 40; e.Brillo = 40; e.ColBrillo = "A00000"; e.Mueve = "temblor"; e.Tam = 130; }),
            E("DORADA", "Monotype Corsiva|Gabriola|Georgia", e => { e.Modo = "abajo"; e.Color1 = "FFF5BE"; e.Color2 = "D2961E"; e.ColBorde = "3C2800"; e.Borde = 35; e.Brillo = 25; e.ColBrillo = "FFC83C"; e.Entrada = "estirar"; e.Particulas = "chispas"; e.Tam = 125; }),
            E("ACUARIO", "Segoe UI Semibold|Segoe UI", e => { e.Modo = "abajo"; e.Color1 = "FFFFFF"; e.Color2 = "28C8F0"; e.ColBorde = "004678"; e.Borde = 45; e.Brillo = 50; e.ColBrillo = "00AAE6"; e.Mueve = "flotar"; e.Particulas = "burbujas"; e.Entrada = "subir"; }),
            E("MLG", "Impact", e => { e.Negrita = false; e.Mayus = true; e.Modo = "arco"; e.Borde = 75; e.Mueve = "glitch"; e.Entrada = "voltear"; e.Tam = 120; }),
            E("KAWAII", "Kristen ITC|Comic Sans MS", e => { e.Modo = "abajo"; e.Color1 = "FFFFFF"; e.Color2 = "FF8CC8"; e.ColBorde = "D23C8C"; e.Borde = 65; e.Particulas = "corazones"; e.Karaoke = "saltito"; e.Sin = "FFC8E1"; e.Entrada = "caer"; }),
            E("DISCOTECA", "Broadway|Arial Black", e => { e.Negrita = false; e.Modo = "lado"; e.Color1 = "FF3CB4"; e.Color2 = "3CC8FF"; e.Borde = 50; e.Brillo = 40; e.ColBrillo = "8C3CFF"; e.Mueve = "latido"; e.Particulas = "estrellas"; e.Entrada = "zoom"; }),
            E("DISCRETA", "Segoe UI", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.Tam = 60; e.Lineas = 1; e.Borde = 30; e.Sombra = 0; e.Opaco = 85; }),
            E("PROFUNDA", "Bahnschrift|Segoe UI", e => { e.Reparto = "hondo"; e.Modo = "abajo"; e.Color1 = "FFFFFF"; e.Color2 = "96C8FF"; e.Otras = "B4D2FF"; e.ColBorde = "0A1432"; e.Borde = 55; e.Brillo = 30; e.ColBrillo = "3C78FF"; e.Karaoke = "relleno"; e.Sin = "6E82AA"; e.Tam = 115; }),
            E("ESTÉREO", "Arial Black|Segoe UI Black", e => { e.Negrita = false; e.Reparto = "lados"; e.Modo = "abajo"; e.Color1 = "FFF03C"; e.Color2 = "FF46A0"; e.ColBorde = "28003C"; e.Borde = 70; e.Entrada = "zoom"; e.Salida = "apagar"; e.Mueve = "latido"; e.Karaoke = "palabra"; e.Sin = "FFFFFF"; }),
            E("FANTASMA", "Segoe UI", e => { e.Negrita = false; e.Reparto = "sitios"; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.ColBorde = "0A1432"; e.Borde = 45; e.Brillo = 40; e.ColBrillo = "5A8CFF"; e.Entrada = "lejos"; e.Salida = "cerca"; e.Mueve = "flotar"; e.Tam = 110; }),
            E("SAKURA", "Segoe Print|Ink Free|Segoe UI", e => { e.Reparto = "turnos"; e.Modo = "abajo"; e.Color1 = "FFFFFF"; e.Color2 = "FFAAD2"; e.ColBorde = "78284B"; e.Borde = 50; e.Entrada = "centro"; e.Salida = "romper"; e.Particulas = "petalos"; e.Karaoke = "relleno"; e.Sin = "C896AF"; }),
            E("TRÁILER", "Impact|Arial Black", e => { e.Negrita = false; e.Mayus = true; e.Modo = "abajo"; e.Color1 = "FFFFFF"; e.Color2 = "A0AABE"; e.Lineas = 1; e.Entrada = "lados"; e.Salida = "abrir"; e.Borde = 45; e.Sombra = 70; e.Tam = 140; }),
            // la terminal de c00lgui, como los rótulos del tráiler: ventanita que se adapta a la frase, se escribe sola y se pone roja al cantarla
            E("C00LGUI", "Consolas", e => { e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FF2D2D"; e.Sin = "FFFFFF"; e.Otras = "C83C3C"; e.Karaoke = "relleno"; e.Entrada = "maquina"; e.Fondo = "terminal"; e.ColFondo = "080000"; e.FondoOpaco = 88; e.ColBorde = "780000"; e.Borde = 12; e.Sombra = 0; e.Lineas = 1; }),
            // los de MONTAJE: la frase compuesta como en un videoclip con letra
            E("CARTEL", "Haettenschweiler|Impact", e => { e.Reparto = "montaje"; e.Corte = "cartel"; e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFE11E"; e.Color2 = "FFE11E"; e.Borde = 14; e.ColBorde = "14100A"; e.Sombra = 55; e.Tam = 130; }),
            E("POSTAL", "Bodoni MT|Constantia|Georgia", e => { e.Reparto = "montaje"; e.Corte = "postal"; e.Fuente2 = "Berlin Sans FB|Segoe UI Semibold"; e.Fuente3 = "Brush Script MT|Segoe Script"; e.Negrita = false; e.Cursiva = true; e.Modo = "fijo"; e.Color1 = "FFF0DC"; e.Color2 = "FFB432"; e.ColBorde = "28235A"; e.Borde = 30; e.Sombra = 25; e.Tam = 130; }),
            E("RECORTES", "Gill Sans Ultra Bold|Arial Black", e => { e.Reparto = "montaje"; e.Corte = "recortes"; e.Negrita = false; e.Modo = "fijo"; e.Color1 = "EB145A"; e.Color2 = "F59632"; e.Otras = "FFC8D2"; e.Sin = "2D827D"; e.ColBorde = "FFF0DC"; e.Borde = 60; e.Sombra = 90; e.Tam = 125; }),
            E("MEMORY MERGE", "Berlin Sans FB Demi|Trebuchet MS", e => { e.Reparto = "montaje"; e.Corte = "memoria"; e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FF1E55"; e.Color2 = "28E6B4"; e.Otras = "F0EBFF"; e.ColBorde = "1E143C"; e.Borde = 45; e.Sombra = 25; e.Tam = 130; }),
            E("TOP 10", "Tahoma|Verdana", e => { e.Reparto = "montaje"; e.Corte = "pixel"; e.Modo = "fijo"; e.Color1 = "78DC32"; e.Color2 = "FFBE1E"; e.Otras = "FFB414"; e.Sin = "6EAA3C"; e.ColBorde = "FFFFFF"; e.ColFondo = "143C82"; e.Borde = 95; e.Sombra = 100; e.Tam = 130; }),
            // escenas (LetraEscenas.cs)
            E("GEOMETRY DASH", "Franklin Gothic Heavy|Arial Black|Segoe UI Black", e => { e.Reparto = "montaje"; e.Corte = "cubo"; e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "3CF03C"; e.Color2 = "28DCFF"; e.Sin = "9BB9FF"; e.ColFondo = "0F1E78"; e.ColBorde = "FFFFFF"; e.Borde = 50; e.Tam = 120; }),
            E("DIÁLOGO", "Consolas", e => { e.Reparto = "montaje"; e.Corte = "dialogo"; e.Modo = "skin"; e.Color1 = "FFE650"; e.Otras = "FFFFFF"; e.ColBorde = "FFFFFF"; e.ColFondo = "000000"; e.FondoOpaco = 90; e.Tam = 125; }),
            E("CHAT", "Segoe UI Semibold|Segoe UI", e => { e.Reparto = "montaje"; e.Corte = "chat"; e.Negrita = false; e.Modo = "fijo"; e.Color1 = "2882FF"; e.ColFondo = "EBEBF0"; e.Sombra = 60; e.Tam = 125; }),
            E("GALAXIA", "Franklin Gothic Heavy|Arial Black", e => { e.Reparto = "montaje"; e.Corte = "galaxia"; e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFDC28"; e.Sin = "8C7828"; e.ColBorde = "000000"; e.Borde = 60; e.Tam = 130; }),
            E("VHS", "Arial Black|Segoe UI Black", e => { e.Reparto = "montaje"; e.Corte = "vhs"; e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.Color2 = "FF2850"; e.ColBrillo = "28F0FF"; e.Otras = "FFFFFF"; e.Sombra = 60; e.Tam = 125; }),
            // la letra de los títulos de Rabbit and Steel es Ferrum, de Sora Sagano (dotcolon.net, CC0): va en skins\fuentes, con tildes puestas (herramientas_port\ferrum_a_ttf.ps1)
            E("RABBIT AND STEEL", "Ferrum c00l|Candara", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FFF7B2"; e.Sin = "FFFFFF"; e.Otras = "8CFFD2"; e.ColBorde = "000000"; e.Borde = 95; e.Sombra = 45; e.Karaoke = "palabra"; e.Entrada = "subir"; e.Particulas = "estrellas"; e.Lineas = 2; e.Tam = 145; }),
            // inspirados en los videoclips de kennyoung (lo pidió el usuario): cada canción suya lleva otra letra. Las fuentes son libres y parecidas, no las suyas (skins\fuentes\LEEME.txt)
            E("IDGAS", "Road Rage|Haettenschweiler|Impact", e => { e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FF9628"; e.Sin = "FFD2A0"; e.Otras = "FF4688"; e.ColBorde = "28000F"; e.Borde = 55; e.Sombra = 60; e.Karaoke = "palabra"; e.Entrada = "nada"; e.Lineas = 2; e.Tam = 165; }),
            E("IDGAS BROCHA", "Protest Revolution|Segoe Print", e => { e.Reparto = "montaje"; e.Corte = "recortes"; e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FF8C28"; e.Color2 = "0C0306"; e.Otras = "0C0306"; e.Sin = "0C0306"; e.ColBorde = "E6145A"; e.Borde = 20; e.Sombra = 60; e.Tam = 135; }),
            E("LONER", "Just Another Hand|Ink Free", e => { e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.Otras = "A0B4E6"; e.ColBorde = "0A0F28"; e.Borde = 45; e.Brillo = 35; e.ColBrillo = "4664C8"; e.Alinear = 0; e.Entrada = "aparecer"; e.Salida = "apagar"; e.Lineas = 2; e.Tam = 170; }),
            E("PEOPLE ONLINE", "VT323|Consolas", e => { e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFC8A0"; e.Sin = "B4643C"; e.Otras = "FF7828"; e.ColBorde = "501400"; e.Borde = 25; e.Brillo = 85; e.ColBrillo = "FF5000"; e.Sombra = 0; e.Karaoke = "relleno"; e.Entrada = "maquina"; e.Lineas = 2; e.Tam = 140; }),
            E("SEE YOU!", "Boogaloo|Comic Sans MS", e => { e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFF58C"; e.Sin = "FFFFFF"; e.Otras = "FFFFFF"; e.ColBorde = "3C5AE6"; e.Borde = 60; e.Sombra = 50; e.Karaoke = "saltito"; e.Entrada = "zoom"; e.Mueve = "flotar"; e.Lineas = 2; e.Tam = 135; }),
            E("I USED TO", "Caveat Brush|Segoe Print", e => { e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFD264"; e.Otras = "FFF0D2"; e.ColBorde = "281414"; e.Borde = 75; e.Sombra = 20; e.Entrada = "aparecer"; e.Lineas = 2; e.Tam = 130; }),
            E("BULLET", "Special Elite|Rockwell", e => { e.Negrita = false; e.Mayus = true; e.Modo = "fijo"; e.Color1 = "FFFFFF"; e.Sin = "FFFFFF"; e.Otras = "28F0A0"; e.ColBorde = "FF1450"; e.Borde = 30; e.Sombra = 70; e.Mueve = "glitch"; e.Fuerza = 60; e.Entrada = "nada"; e.Lineas = 2; e.Tam = 115; }),
            // 27/12/2026: para llenar las categorías (LetraFamilias.cs)
            E("MINECRAFT", "VT323|Consolas", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FFFF3C"; e.Sin = "FFFFFF"; e.Otras = "BEBEBE"; e.ColBorde = "3C3C00"; e.Borde = 35; e.Sombra = 100; e.Mueve = "latido"; e.Fuerza = 60; e.Karaoke = "relleno"; e.Entrada = "nada"; e.Lineas = 2; e.Tam = 155; }),
            E("ARCADE", "VT323|Consolas", e => { e.Negrita = false; e.Mayus = true; e.Modo = "abajo"; e.Color1 = "FFF05A"; e.Color2 = "FF3C78"; e.Sin = "50DCFF"; e.Otras = "50DCFF"; e.ColBorde = "14143C"; e.Borde = 60; e.Brillo = 35; e.ColBrillo = "FF3C78"; e.Karaoke = "saltito"; e.Entrada = "maquina"; e.Particulas = "estrellas"; e.Lineas = 2; e.Tam = 155; }),
            E("LO-FI", "Special Elite|Segoe Print", e => { e.Negrita = false; e.Modo = "fijo"; e.Color1 = "FFE1BE"; e.Sin = "BE9696"; e.Otras = "C8AAB4"; e.ColBorde = "3C2332"; e.Borde = 40; e.Sombra = 20; e.Brillo = 20; e.ColBrillo = "FFAA78"; e.Karaoke = "relleno"; e.Entrada = "aparecer"; e.Salida = "apagar"; e.Mueve = "flotar"; e.Fuerza = 50; e.Particulas = "notas"; e.Lineas = 2; e.Tam = 105; }),
            E("NIEVE", "Segoe UI Semibold|Segoe UI", e => { e.Negrita = false; e.Modo = "abajo"; e.Color1 = "FFFFFF"; e.Color2 = "AADCFF"; e.Sin = "8CAFD2"; e.Otras = "D2EBFF"; e.ColBorde = "1E3C6E"; e.Borde = 50; e.Brillo = 45; e.ColBrillo = "78BEFF"; e.Karaoke = "relleno"; e.Entrada = "caer"; e.Salida = "romper"; e.Particulas = "nieve"; e.Tam = 110; }),
            E("FUEGO", "Haettenschweiler|Impact", e => { e.Negrita = false; e.Mayus = true; e.Modo = "abajo"; e.Color1 = "FFF078"; e.Color2 = "FF3C00"; e.Sin = "FFE6C8"; e.Otras = "FFAA64"; e.ColBorde = "3C0000"; e.Borde = 55; e.Brillo = 80; e.ColBrillo = "FF5000"; e.Karaoke = "relleno"; e.Entrada = "subir"; e.Salida = "apagar"; e.Mueve = "onda"; e.Fuerza = 40; e.Particulas = "chispas"; e.Lineas = 2; e.Tam = 145; }),
        };
        static string Al(
params string[] l) => l[App.Rnd.Next(l.Length)];
        /// al azar, pero que se pueda leer: letra clara con borde oscuro
        public static LetraEstilo Sorpresa()
        {
            string Vivo() { double h = App.Rnd.NextDouble() * 360; var c = LetraPintor.Tono(h, 0.35 + App.Rnd.NextDouble() * 0.5); return Luces.Hexa(c); }
            var fs = LetraFuentes.Buenas(); var a = Vivo();
            return new LetraEstilo { Nombre = "SORPRESA", Fuente = fs[App.Rnd.Next(fs.Count)], Negrita = App.Rnd.Next(2) == 0, Modo = Al("fijo", "abajo", "abajo", "lado", "arco"), Color1 = a, Color2 = Vivo(), Otras = "FFFFFF", Sin = Al("FFFFFF", "787882"), ColBorde = Al("000000", "14143C", "280014"), Borde = App.Rnd.Next(35, 90), Sombra = App.Rnd.Next(0, 80), Brillo = Al("0", "0", "40", "80") == "0" ? 0 : App.Rnd.Next(30, 90), ColBrillo = a,
                Entrada = Entradas[App.Rnd.Next(1, Entradas.Length)].id, Karaoke = Al("nada", "relleno", "palabra", "saltito"), Mueve = Al("nada", "nada", "onda", "latido", "flotar", "columpio", "glitch"), Reparto = Al("uno", "uno", "uno", "hondo", "lados", "turnos", "sitios"), Salida = Salidas[App.Rnd.Next(Salidas.Length)].id, Particulas = Al("nada", "nada", "petalos", "notas", "estrellas", "corazones", "burbujas", "chispas"), Tam = 110 };
        }
    }

    /// las fuentes: las del PC, las de las skins y las que traiga el usuario (.ttf / .otf copiados a letras\fuentes)
    public static class LetraFuentes
    {
        static readonly string[] Elegidas = { "Segoe UI", "Segoe UI Black", "Arial", "Arial Black", "Impact", "Bahnschrift", "Haettenschweiler", "Franklin Gothic Heavy", "Rockwell Extra Bold", "Gill Sans Ultra Bold", "Cooper Black", "Berlin Sans FB Demi", "Bauhaus 93", "Broadway", "Magneto", "Agency FB", "Comic Sans MS", "Kristen ITC", "Showcard Gothic", "Snap ITC", "Ravie", "Jokerman", "Curlz MT", "Juice ITC", "Chiller", "Viner Hand ITC", "Old English Text MT", "Algerian", "Stencil", "Playbill", "Consolas", "Courier New", "OCR A Extended", "Ink Free", "Segoe Print", "Segoe Script", "MV Boli", "Bradley Hand ITC", "Lucida Handwriting", "Mistral", "Forte", "Brush Script MT", "Harlow Solid Italic", "Monotype Corsiva", "Gabriola", "Edwardian Script ITC", "Vivaldi", "Papyrus", "Tempus Sans ITC", "Matura MT Script Capitals", "Trebuchet MS", "Verdana", "Georgia", "Times New Roman", "Bodoni MT Black", "Elephant" };
        static HashSet<string> pc; static readonly Dictionary<string, FontFamily> suyas = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase); static PrivateFontCollection col; static bool leidas;
        static HashSet<string> Pc { get { if (pc == null) { using (var c = new InstalledFontCollection()) pc = new HashSet<string>(c.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase); } return pc; } }
        static string Dir => Path.Combine(Letra.Carpeta, "fuentes");
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int AddFontResourceEx(string f, uint fl, IntPtr r);
        static void Leer()
        {
            if (leidas) return; leidas = true; try { var n = App.Ruta(@"skins\fuentes"); if (Directory.Exists(n)) foreach (var f in Directory.GetFiles(n, "*.ttf")) Meter(f); if (Directory.Exists(Dir)) foreach (var f in Directory.GetFiles(Dir)) Meter(f); } catch (Exception ex) { App.Log("letra fuentes", ex); }
        }
        static string Meter(string f)
        {
            // de una en una: si un archivo está mal, los demás siguen valiendo
            var c = new PrivateFontCollection(); c.AddFontFile(f); if (c.Families.Length == 0) throw new Exception("ese archivo no es una fuente."); AddFontResourceEx(f, 0x10, IntPtr.Zero); col = c; todas.Add(c); foreach (var x in c.Families) suyas[x.Name] = x; return c.Families[0].Name;
        }
        static readonly List<PrivateFontCollection> todas = new List<PrivateFontCollection>();   // si se sueltan, la fuente deja de valer
        /// copia el .ttf / .otf a los datos de c00lgui y devuelve su nombre
        public static string Traer(string f) { Leer(); Directory.CreateDirectory(Dir); var d = Path.Combine(Dir, Path.GetFileName(f)); if (!File.Exists(d)) File.Copy(f, d); try { return Meter(d); } catch { try { File.Delete(d); } catch { } throw; } }
        public static bool Hay(string n) { Leer(); return suyas.ContainsKey(n) || Pc.Contains(n); }
        public static List<string> Buenas() { Leer(); return suyas.Keys.OrderBy(x => x).Concat(Elegidas.Where(Pc.Contains)).ToList(); }
        public static List<string> Todas() { Leer(); return suyas.Keys.Concat(Pc).Where(n => !Regex.IsMatch(n, "Symbol|Icons|MDL2|Wingdings|Webdings|Marlett|Emoji|Specialty|^MT Extra|^MS Outlook|ExtB|ExtG|^@")).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(); }
        /// «Una|Otra|La última»: la primera que haya
        public static FontFamily De(string n)
        {
            Leer(); foreach (var x in (n ?? "").Split('|')) { if (suyas.TryGetValue(x, out var s)) return s; if (Pc.Contains(x)) try { return G.Familia(x); } catch { } }
            return G.Familia("Segoe UI");
        }
        public static FontStyle Estilo(FontFamily f, bool n, bool c) { var q = (n ? FontStyle.Bold : 0) | (c ? FontStyle.Italic : 0); foreach (var e in new[] { q, n ? FontStyle.Bold : FontStyle.Regular, FontStyle.Regular, FontStyle.Bold, FontStyle.Italic, FontStyle.Bold | FontStyle.Italic }) if (f.IsStyleAvailable(e)) return e; return FontStyle.Regular; }

        // ---------- ¿tiene esa letra? (muchas fuentes bonitas no traen ñ, japonés…) ----------
        static readonly Dictionary<string, bool> tiene = new Dictionary<string, bool>();
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern uint GetGlyphIndicesW(IntPtr dc, string s, int n, [Out] ushort[] g, uint fl); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr h, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
        public static bool Tiene(FontFamily f, string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return true; var k = f.Name + "\u0001" + s; if (tiene.TryGetValue(k, out var v)) return v; if (tiene.Count > 6000) tiene.Clear();
            try { using (var fo = new Font(f, 20, Estilo(f, false, false), GraphicsUnit.Pixel)) { IntPtr dc = CreateCompatibleDC(IntPtr.Zero), h = fo.ToHfont(), a = SelectObject(dc, h); var g = new ushort[s.Length]; uint r = GetGlyphIndicesW(dc, s, s.Length, g, 1); SelectObject(dc, a); DeleteObject(h); DeleteDC(dc); v = r != 0xFFFFFFFF && g.All(x => x != 0xFFFF); } } catch { v = true; }
            return tiene[k] = v;
        }
        static readonly string[] Repuesto = { "Segoe UI", "Yu Gothic UI", "Malgun Gothic", "Microsoft YaHei UI", "Nirmala UI", "Leelawadee UI", "Segoe UI Symbol", "Segoe UI Emoji" };
        public static FontFamily Para(FontFamily f, string s) { if (Tiene(f, s)) return f; foreach (var r in Repuesto) if (Pc.Contains(r) && Tiene(G.Familia(r), s)) return G.Familia(r); return f; }
    }

    public partial class LetraPintor : IDisposable
    {
        class Pieza : IDisposable { public GraphicsPath P; public Bitmap Bajo; public float Bx, By, X0, X1, Dc; public double T0, T1; public int Pal; public bool Izq; public void Dispose() { P.Dispose(); Bajo?.Dispose(); } }
        class Fila_ : IDisposable { public List<Pieza> L = new List<Pieza>(); public float X0, X1, Em; public void Dispose() { foreach (var p in L) p.Dispose(); } }
        class Bloque : IDisposable { public List<Fila_> F = new List<Fila_>(); public float Em; public int Letras; public void Dispose() { foreach (var f in F) f.Dispose(); } }
        readonly Dictionary<(Letra.Linea, bool), Bloque> hechos = new Dictionary<(Letra.Linea, bool), Bloque>(); LetraEstilo e = new LetraEstilo(); float em, W, H; Color skin; Bitmap capa; int hecho; string entra = "nada"; double sale = -1;
        /// para las frases sueltas (a los lados, por sitios): renglones que caben y hacia dónde se pega (-1 izquierda, 0 centro, 1 derecha)
        public bool Sola, SinSalida; public int Filas = 2, Lado;
        int Al => Sola ? Lado + 1 : e.Alinear;

        public static Color Hex(string h, int a = 255) { try { var v = Convert.ToInt32(h, 16); return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255); } catch { return Color.FromArgb(a, 255, 255, 255); } }
        public static Color Tono(double h, double luz = 0.6) { h = (h % 360 + 360) % 360; double c = 1 - Math.Abs(2 * luz - 1), x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = luz - c / 2; var (r, g, b) = h < 60 ? (c, x, 0.0) : h < 120 ? (x, c, 0.0) : h < 180 ? (0.0, c, x) : h < 240 ? (0.0, x, c) : h < 300 ? (x, 0.0, c) : (c, 0.0, x); return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255)); }
        static Color Con(Color c, double a) => Color.FromArgb((int)Math.Max(0, Math.Min(255, a * 255)), c.R, c.G, c.B);
        static double Azar(int n) { unchecked { uint x = (uint)n * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xFFFFFF) / (double)0x1000000; } }   // siempre el mismo para el mismo número
        static double Lim(double x) => x < 0 ? 0 : x > 1 ? 1 : x; static double Suave(double x) { x = Lim(x); return 1 - Math.Pow(1 - x, 3); } static double Rebote(double x) { x = Lim(x); double c = 1.9; return 1 + (c + 1) * Math.Pow(x - 1, 3) + c * Math.Pow(x - 1, 2); }

        public void Vaciar() { foreach (var b in hechos.Values) b.Dispose(); hechos.Clear(); VaciarMontados(); }
        public void Dispose() { Vaciar(); capa?.Dispose(); capa = null; lienzo?.Dispose(); lienzo = null; }
        /// em = alto de la letra que toca, en píxeles. Alto que hace falta para que quepa todo (dos renglones si la frase es larga)
        public static int AltoSola(float em, int filas) => (int)(em * (1.2 * filas + 1.6));
        public static int Alto(LetraEstilo e, float em) => (int)(em * (e.Reparto == "hondo" ? 6.4 : e.Reparto == "montaje" ? 5.4 : e.Lineas == 1 ? 3.6 : e.Lineas == 2 ? 4.7 : 5.6) + (e.Fondo == "terminal" ? em * 1.2f : 0));
        public static bool Quieto => App.Aj != null && App.Aj.Epilepsia;
        /// ¿hay que seguir dibujando aunque no cambie la línea?
        public static bool Anima(LetraEstilo e, double lleva, bool conLetra) => e.Reparto == "montaje" || e.Entrada != "nada" && lleva < (e.Entrada == "azar" || e.Entrada == "maquina" || e.Entrada == "caer" || e.Entrada == "voltear" || e.Entrada == "juntar" ? 2.2 : 0.7) || (e.Salida != "nada" || e.Suelta || e.Reparto == "hondo") && lleva < 0.8 || e.Karaoke != "nada" && conLetra || !Quieto && (e.Mueve != "nada" || e.Modo == "arco" || e.Particulas != "nada" || e.Fondo == "terminal");

        // ---------- preparar una línea ----------
        static bool Junta(string t) => Regex.IsMatch(t, @"[\u0590-\u08FF\u0900-\u0DFF]");   // árabe, hebreo, hindi…: las letras se unen o van al revés; la frase va entera
        Bloque Hacer(Letra.Linea l, bool actual)
        {
            if (hechos.TryGetValue((l, actual), out var b)) return b;
            b = new Bloque(); hechos[(l, actual)] = b; var t = e.Mayus ? l.Texto.ToUpper(new CultureInfo("es-ES")) : l.Texto; if (t.Length != l.Texto.Length) t = l.Texto; if (string.IsNullOrWhiteSpace(t)) return b;
            float tam = actual ? em : em * 0.56f, sitio = W - em * 0.9f; var fam = LetraFuentes.De(e.Fuente); var el = new List<(string s, int i, float w, FontFamily f)>();
            using (var bm = new Bitmap(1, 1)) using (var g = Graphics.FromImage(bm)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormat.GenericTypographic.FormatFlags | StringFormatFlags.MeasureTrailingSpaces })
            {
                var trozos = new List<(string, int)>(); if (Junta(t)) trozos.Add((t, 0)); else { var en = StringInfo.GetTextElementEnumerator(t); while (en.MoveNext()) trozos.Add((en.GetTextElement(), en.ElementIndex)); }
                foreach (var (s, i) in trozos) { var f = LetraFuentes.Para(fam, s); using (var fo = new Font(f, 100, LetraFuentes.Estilo(f, e.Negrita, e.Cursiva), GraphicsUnit.Pixel)) el.Add((s, i, g.MeasureString(s, fo, PointF.Empty, sf).Width / 100, f)); }
            }
            float total = el.Sum(x => x.w); int corte = -1;
            // muy larga: en dos renglones, partida por el espacio más cercano a la mitad; y si aún no cabe, más pequeña
            if (actual && total * tam > sitio) { float va = 0, mejor = float.MaxValue; for (int i = 0; i < el.Count; i++) { va += el[i].w; if (el[i].s == " " && Math.Abs(va - total / 2) < mejor) { mejor = Math.Abs(va - total / 2); corte = i; } } }
            var filas = corte < 0 ? new List<List<(string s, int i, float w, FontFamily f)>> { el } : new List<List<(string s, int i, float w, FontFamily f)>> { el.Take(corte).ToList(), el.Skip(corte + 1).ToList() }; float mayor = filas.Max(f => f.Sum(x => x.w)) * tam; if (mayor > sitio) tam *= sitio / mayor; b.Em = tam;
            if (actual && Sola && total * el.Count > 0) (filas, b.Em) = Renglones(el, em, sitio); if (Sola && actual) tam = b.Em; float ancha = filas.Count == 0 ? 0 : filas.Max(f => f.Sum(x => x.w)) * tam;   // en la terminal los renglones empiezan todos a la izquierda
            foreach (var fi in filas)
            {
                float an = fi.Sum(x => x.w) * tam, x0 = Al == 0 ? -sitio / 2 : Al == 2 ? sitio / 2 - an : actual && e.Fondo == "terminal" ? -ancha / 2 : -an / 2, x = x0; var r = new Fila_ { X0 = x0, X1 = x0 + an, Em = tam }; b.F.Add(r);
                foreach (var (s, i, w, f) in fi)
                {
                    float w2 = w * tam; if (!string.IsNullOrWhiteSpace(s))
                    {
                        var st = LetraFuentes.Estilo(f, e.Negrita, e.Cursiva); var p = new GraphicsPath(FillMode.Winding); float sube = f.GetCellAscent(st) / (float)f.GetEmHeight(st) * tam; p.AddString(s, f, (int)st, tam, new PointF(x, -sube), StringFormat.GenericTypographic);
                        var z = new Pieza { P = p, X0 = x, X1 = x + w2, Dc = x + w2 / 2 - (x0 + an / 2) }; (z.T0, z.T1, z.Pal) = l.Cuando(i, s.Length); Bajo(z, tam, actual); r.L.Add(z); b.Letras++;
                    }
                    x += w2;
                }
                // por qué lado entra o se abre: por palabras enteras (con una sola palabra, por letras)
                bool una = r.L.Select(z => z.Pal).Distinct().Count() < 2; foreach (var gr in r.L.GroupBy(z => una ? z.X0 : z.Pal)) { bool iz = gr.Min(z => z.X0) + gr.Max(z => z.X1) < r.X0 + r.X1; foreach (var z in gr) z.Izq = iz; }
            }
            return b;
        }
        /// parte la frase en los renglones que hagan falta (hasta Filas); si no cabe, letra más pequeña
        (List<List<(string s, int i, float w, FontFamily f)>>, float) Renglones(List<(string s, int i, float w, FontFamily f)> el, float tam, float sitio)
        {
            for (; ; tam *= 0.93f)
            {
                var r = new List<List<(string s, int i, float w, FontFamily f)>>(); float total = el.Sum(x => x.w) * tam, meta = Math.Min(sitio, Math.Max(total / Math.Max(1, (float)Math.Ceiling(total / sitio)) * 1.12f, sitio * 0.55f)); var fi = new List<(string s, int i, float w, FontFamily f)>(); float va = 0; bool cabe = true;
                for (int i = 0; i < el.Count;)
                {
                    int j = i; float an = 0; while (j < el.Count && el[j].s != " ") an += el[j++].w * tam; if (an > sitio) cabe = false;
                    if (fi.Count > 0 && va + an > meta) { r.Add(fi); fi = new List<(string s, int i, float w, FontFamily f)>(); va = 0; }
                    if (fi.Count > 0) { fi.Add(el[i - 1]); va += el[i - 1].w * tam; } for (int k = i; k < j; k++) fi.Add(el[k]); va += an; i = j + 1;
                }
                if (fi.Count > 0) r.Add(fi); if (cabe && r.Count <= Filas || tam < 7) return (r, tam);
            }
        }
        Color Brillante => e.ColBrillo != "" ? Hex(e.ColBrillo) : e.Modo == "skin" ? skin : Hex(e.Color1);
        void Bajo(Pieza z, float tam, bool actual)
        {
            var r = z.P.GetBounds(); if (r.Width <= 0 || r.Height <= 0) return; float bo = tam * 0.17f * e.Borde / 100, br = actual ? tam * 0.55f * e.Brillo / 100 : tam * 0.3f * e.Brillo / 100, so = tam * 0.1f * e.Sombra / 100, pad = bo + br + so + 3; if (bo + br + so <= 0) return;
            z.Bajo = new Bitmap((int)Math.Ceiling(r.Width + pad * 2), (int)Math.Ceiling(r.Height + pad * 2), PixelFormat.Format32bppPArgb); z.Bx = r.X - pad; z.By = r.Y - pad;
            using (var g = Graphics.FromImage(z.Bajo))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; void Trazo(Color c, float an) { using (var p = new Pen(c, an) { LineJoin = LineJoin.Round }) g.DrawPath(p, z.P); }
                if (br > 0) { g.TranslateTransform(-z.Bx, -z.By); for (int i = 5; i >= 1; i--) Trazo(Con(Brillante, 0.09 + 0.05 * (5 - i)), bo + br * 2 * i / 5f); g.ResetTransform(); }
                if (so > 0) { g.TranslateTransform(-z.Bx + so, -z.By + so); Trazo(Color.FromArgb(110, 0, 0, 0), Math.Max(1, bo)); using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillPath(b, z.P); g.ResetTransform(); }
                g.TranslateTransform(-z.Bx, -z.By); if (bo > 0) Trazo(Hex(e.ColBorde), bo);
            }
        }

        // ---------- pintar ----------
        Brush Pincel(Fila_ f, double t)
        {
            float a = f.Em * 0.8f, d = f.Em * 0.12f; RectangleF V() => new RectangleF(f.X0 - 2, -a, Math.Max(4, f.X1 - f.X0 + 4), a + d);
            switch (e.Modo)
            {
                case "fijo": return new SolidBrush(Hex(e.Color1));
                case "abajo": return new LinearGradientBrush(V(), Hex(e.Color1), Hex(e.Color2), LinearGradientMode.Vertical) { WrapMode = WrapMode.TileFlipXY };
                case "lado": return new LinearGradientBrush(V(), Hex(e.Color1), Hex(e.Color2), LinearGradientMode.Horizontal) { WrapMode = WrapMode.TileFlipXY };
                case "arco": { float w = Math.Max(em * 9, 60); var b = new LinearGradientBrush(new RectangleF(0, -a, w, a + d), Color.Red, Color.Red, LinearGradientMode.Horizontal) { InterpolationColors = new ColorBlend { Colors = Enumerable.Range(0, 7).Select(i => e.Tonos != null ? e.Tonos[i % 6 % e.Tonos.Length] : Tono(i * 60, 0.66)).ToArray(), Positions = Enumerable.Range(0, 7).Select(i => i / 6f).ToArray() } }; b.TranslateTransform((float)((Quieto ? 0 : t * em * 1.6) % w), 0); return b; }
                default: return new SolidBrush(skin);
            }
        }
        /// dónde va cada letra: (mueve x, mueve y, gira, escala). Escala 0 = aún no se ve
        (float, float, float, float) Colocar(Pieza z, int i, int n, double lleva, double dura, double seg, double t, bool actual)
        {
            double x = 0, y = 0, g = 0, s = 1, f = e.Fuerza / 100.0; if (!actual) return (0, 0, 0, 1);
            double pasa = Math.Min(0.05, 0.7 / Math.Max(1, n)), v = lleva - i * pasa; bool q = Quieto;
            if (!q && sale >= 0) switch (e.Salida)
            {
                case "caer": { double k = Lim(sale * 1.3 - Azar(i * 3) * 0.3); y += k * k * em * 2.2; g += k * (Azar(i * 5) - 0.5) * 70; break; }
                case "romper": { double k = sale * sale; x += k * (Azar(i * 7 + 1) - 0.5) * em * 7 * f; y += k * (Azar(i * 7 + 2) - 0.7) * em * 3 * f; g += k * (Azar(i * 7 + 3) - 0.5) * 300; s = Math.Max(0.05, 1 - k * 0.6); break; }
                case "abrir": x += (z.Izq ? -1 : 1) * sale * sale * W * 0.45; break;
            }
            else if (!q) switch (entra)
            {
                case "lados": { double k = 1 - Suave(lleva / 0.5); x += (z.Izq ? -1 : 1) * k * W * 0.55; break; }
                case "centro": { double k = Suave(lleva / 0.45); x -= (1 - k) * z.Dc; s = Math.Max(0.05, 0.3 + 0.7 * k); break; }
                case "maquina": { double c = Math.Min(0.055, Math.Max(0.3, dura * 0.6) / Math.Max(1, n)); if (lleva < i * c) s = 0; break; }
                case "caer": if (v < 0) s = 0; else { double k = Lim(v / 0.45); y -= em * 1.3 * (1 - Rebote(k)) * Math.Min(1.4, f); } break;
                case "voltear": { double k = Suave(v / 0.4); if (v < 0) s = 0; else { s = Math.Max(0.01, k); g += (1 - k) * -200; } break; }
                case "juntar": { double k = Suave(lleva / 0.55); x += (1 - k) * (Azar(i * 7 + 1) - 0.5) * em * 9 * f; y += (1 - k) * (Azar(i * 7 + 2) - 0.5) * em * 2.6 * f; g += (1 - k) * (Azar(i * 7 + 3) - 0.5) * 240; break; }
            }
            double canta = Lim((seg - z.T0) / Math.Max(0.05, z.T1 - z.T0));
            if (!q && e.Karaoke == "saltito" && seg > z.T0) y -= em * 0.3 * f * Math.Sin(Math.PI * Lim((seg - z.T0) / 0.3));
            if (!q) switch (e.Mueve)
            {
                case "onda": y += Math.Sin(t * 4.2 - i * 0.45) * em * 0.1 * f; break;
                case "temblor": { int k = (int)(t * 14); x += (Azar(i * 31 + k * 17) - 0.5) * em * 0.09 * f; y += (Azar(i * 37 + k * 13) - 0.5) * em * 0.09 * f; g += (Azar(i * 41 + k * 11) - 0.5) * 7 * f; break; }
                case "fondo": s *= 1 + 0.2 * Math.Min(1.5, f) * Math.Sin(t * 2.8 - i * 0.4); break;
                case "columpio": g += Math.Sin(t * 2.6 + i * 0.5) * 9 * f; break;
            }
            return ((float)x, (float)y, (float)g, (float)s);
        }
        void Pon(Graphics g, Matrix m, Pieza z, (float x, float y, float g, float s) c, float extra)
        {
            using (var k = m.Clone()) { float s = c.s * extra; if (c.x != 0 || c.y != 0 || c.g != 0 || s != 1) { float cx = (z.X0 + z.X1) / 2, cy = -em * 0.35f; k.Translate(cx + c.x, cy + c.y); if (c.g != 0) k.Rotate(c.g); if (s != 1) k.Scale(s, s); k.Translate(-cx, -cy); } g.Transform = k; }
        }
        /// un renglón de la frase que toca (o de las otras). m = dónde va
        void Pinta(Graphics g, Bloque b, Fila_ f, Matrix m, int desde, double lleva, double dura, double seg, double t, bool actual)
        {
            bool kar = actual && e.Karaoke != "nada"; int n = b.Letras; var cs = new (float, float, float, float)[f.L.Count]; var ex = new float[f.L.Count];
            // la palabra que se canta ahora, un poco más grande
            for (int i = 0; i < cs.Length; i++) { var z = f.L[i]; cs[i] = Colocar(z, desde + i, n, lleva, dura, seg, t, actual); ex[i] = 1; }
            if (kar && e.Karaoke == "palabra" && !Quieto) foreach (var gr in f.L.Select((z, i) => (z, i)).GroupBy(x => x.z.Pal))
            {
                double a = gr.Min(x => x.z.T0), c = gr.Max(x => x.z.T1); double k = seg < a ? 0 : seg < c ? Lim((seg - a) / 0.09) : 1 - Lim((seg - c) / 0.15); if (k <= 0) continue; float s = 1 + (float)(0.16 * k * e.Fuerza / 100), cx = (gr.Min(x => x.z.X0) + gr.Max(x => x.z.X1)) / 2;
                foreach (var (z, i) in gr) { ex[i] = s; var q = cs[i]; q.Item1 += ((z.X0 + z.X1) / 2 - cx) * (s - 1); q.Item2 -= (float)(em * 0.06 * k); cs[i] = q; }
                float hueco = (gr.Max(x => x.z.X1) - gr.Min(x => x.z.X0)) * (s - 1) / 2; for (int i = 0; i < cs.Length; i++) if (f.L[i].Pal != gr.Key) cs[i].Item1 += f.L[i].X0 < cx ? -hueco : hueco;   // las de al lado le hacen sitio
            }
            for (int i = 0; i < cs.Length; i++) { var z = f.L[i]; if (z.Bajo == null || cs[i].Item4 <= 0) continue; Pon(g, m, z, cs[i], ex[i]); g.DrawImage(z.Bajo, z.Bx, z.By, z.Bajo.Width, z.Bajo.Height); }
            bool gl = actual && !Quieto && e.Mueve == "glitch"; int tic = (int)(t * 9); float roto = actual && fu > 0.02 ? (float)(em * 0.09 * fu) : gl && Azar(tic) < 0.45 ? (float)((0.04 + 0.1 * Azar(tic + 99)) * em * e.Fuerza / 100) : gl ? em * 0.025f : 0;
            using (var pi = actual ? Pincel(f, t) : new SolidBrush(Hex(e.Otras))) using (var sin = new SolidBrush(Hex(e.Sin))) using (var ro = new SolidBrush(Color.FromArgb(190, 255, 30, 60))) using (var ci = new SolidBrush(Color.FromArgb(190, 30, 240, 255)))
                for (int i = 0; i < cs.Length; i++)
                {
                    var z = f.L[i]; if (cs[i].Item4 <= 0) continue;
                    if (roto > 0) { var q = cs[i]; q.Item1 -= roto; Pon(g, m, z, q, ex[i]); g.FillPath(ci, z.P); q.Item1 += roto * 2; Pon(g, m, z, q, ex[i]); g.FillPath(ro, z.P); }
                    Pon(g, m, z, cs[i], ex[i]); double c = kar ? Lim((seg - z.T0) / Math.Max(0.02, z.T1 - z.T0)) : 1;
                    if (c >= 1) g.FillPath(pi, z.P); else { g.FillPath(sin, z.P); if (c > 0) { var r = z.P.GetBounds(); using (var cl = g.Clip) { g.SetClip(new RectangleF(r.X - 2, r.Y - 2, (float)((r.Width + 4) * c), r.Height + 4), CombineMode.Intersect); g.FillPath(pi, z.P); g.Clip = cl; } } }
                }
        }
        void Bloque_(Graphics g, Bloque b, float cy, float escala, double opaco, double lleva, double dura, double seg, double t, bool actual)
        {
            if (b.F.Count == 0 || opaco <= 0.01) return; var gg = g; bool aparte = opaco < 0.99; if (escala * b.Em < 3) return;
            // solo la franja donde está la frase: con varias a la vez (PROFUNDIDAD), limpiar y copiar el lienzo entero era lo que más gastaba
            float media = actual ? em * 3.2f * Math.Max(1, escala) + b.F.Count * b.Em * escala : b.Em * escala * 1.7f + 4; int f0 = (int)Math.Max(0, cy - media), f1 = (int)Math.Min(H, cy + media + 1); if (f1 <= f0) return; var franja = new Rectangle(0, f0, (int)W, f1 - f0);
            // medio transparente: se pinta aparte y se pone de una vez (si no, se verían unas letras a través de otras)
            if (aparte) { if (capa == null || capa.Width != (int)W || capa.Height != (int)H) { capa?.Dispose(); capa = new Bitmap((int)W, (int)H, PixelFormat.Format32bppPArgb); } gg = Graphics.FromImage(capa); gg.SetClip(franja); gg.Clear(Color.Transparent); gg.SmoothingMode = SmoothingMode.AntiAlias; gg.PixelOffsetMode = PixelOffsetMode.HighQuality; gg.InterpolationMode = InterpolationMode.Bilinear; }
            float paso = b.Em * 1.2f, alto = (b.F.Count - 1) * paso; int van = 0; double giro = 0, dy = 0; float sx = 1;
            if (actual && !Quieto)
            {
                double f = e.Fuerza / 100.0; if (e.Mueve == "latido") { double go = Letra.Golpes(); escala *= (float)(1 + 0.11 * f * Math.Exp(-5 * (go - Math.Floor(go)))); } if (e.Mueve == "flotar") { giro = Math.Sin(t * 1.1) * 1.4 * f; dy = Math.Sin(t * 1.7) * em * 0.12 * f; }
                if (entra == "lejos") escala *= (float)(0.06 + 0.94 * Suave(lleva / 0.55)); if (entra == "cerca") escala *= (float)(2.6 - 1.6 * Suave(lleva / 0.4)); if (sale >= 0 && e.Salida == "cerca") escala *= (float)(1 + (Sola ? 0.5 : 1.3) * sale * sale); if (sale >= 0 && e.Salida == "lejos") escala *= (float)(1 - 0.9 * sale);
                if (entra == "zoom") escala *= (float)Math.Max(0.05, 0.4 + 0.6 * Rebote(lleva / 0.35)); if (entra == "estirar") sx = (float)(0.15 + 0.85 * Suave(lleva / 0.45)); if (entra == "subir") dy += em * 0.8 * (1 - Suave(lleva / 0.35));
            }
            foreach (var f in b.F) { using (var m = new Matrix()) { m.Translate(W / 2, cy + (float)dy); if (giro != 0) m.Rotate((float)giro); if (escala != 1 || sx != 1) { float an = Al == 0 ? f.X0 : Al == 2 ? f.X1 : 0; if (entra == "lejos" || entra == "cerca" || sale >= 0) an = (f.X0 + f.X1) / 2; m.Translate(an, 0); m.Scale(escala * sx, escala); m.Translate(-an, 0); } m.Translate(0, -alto / 2 + b.F.IndexOf(f) * paso + b.Em * 0.35f); Pinta(gg, b, f, m, van, lleva, dura, seg, t, actual); } van += f.L.Count; }
            gg.ResetTransform(); if (!aparte) return; gg.Dispose(); using (var ia = new ImageAttributes()) { ia.SetColorMatrix(new ColorMatrix { Matrix33 = (float)opaco }); g.DrawImage(capa, franja, 0, franja.Y, franja.Width, franja.Height, GraphicsUnit.Pixel, ia); }
        }
        static void Redonda(GraphicsPath p, RectangleF r, float q) { q = Math.Min(q, Math.Min(r.Width, r.Height)); p.AddArc(r.X, r.Y, q, q, 180, 90); p.AddArc(r.Right - q, r.Y, q, q, 270, 90); p.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); p.AddArc(r.X, r.Bottom - q, q, q, 90, 90); p.CloseFigure(); }

        // ---------- fondo TERMINAL: la ventanita de c00lgui ----------
        Bitmap lienzo; double fu; bool dentro;   // fu = cuánto glitch hay ahora mismo
        Color Acento => e.Modo == "skin" ? skin : Hex(e.Color1); static Color Oscuro(Color c, double k, int a) => Color.FromArgb(a, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k));
        /// ráfagas cortas: al entrar la frase y de vez en cuando. Nunca con epilepsia
        double Rafaga(double lleva, double t) { if (Quieto) return 0; int k = (int)Math.Floor(t * 5); double a = lleva < 0.28 ? 1 - lleva / 0.28 : 0, b = Azar(k * 7 + 3) < 0.07 ? 0.6 : 0; return Math.Max(a, b) * Math.Min(1.5, e.Fuerza / 100.0); }
        void Ventanita(Graphics g, RectangleF r, float hd, double opaco)
        {
            if (r.Width < 4 || r.Height < 4) return; var st = g.Save(); g.SetClip(r, CombineMode.Intersect); g.TextRenderingHint = TextRenderingHint.AntiAlias; float ba = hd * 0.42f, gr = Math.Max(1, em * 0.05f), m = em * 0.4f; int al = (int)(255 * opaco);
            using (var b = new SolidBrush(Hex(e.ColFondo, (int)(e.FondoOpaco * 2.55 * opaco)))) g.FillRectangle(b, r); using (var b = new SolidBrush(Oscuro(Acento, 0.8, al))) g.FillRectangle(b, r.X, r.Y, r.Width, ba);
            using (var fo = new Font("Consolas", Math.Max(5, ba * 0.76f), FontStyle.Bold, GraphicsUnit.Pixel)) using (var fp = new Font("Consolas", Math.Max(5, hd * 0.36f), FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces }) using (var ne = new SolidBrush(Color.FromArgb(al, 0, 0, 0))) using (var ac = new SolidBrush(Color.FromArgb(al, Acento))) using (var bl = new SolidBrush(Color.FromArgb(al, 255, 255, 255)))
            {
                g.DrawString("c00lgui", fo, ne, r.X + m * 0.6f, r.Y + ba * 0.1f, sf); const string bo = "_ □ X"; g.DrawString(bo, fo, ne, r.Right - m * 0.6f - g.MeasureString(bo, fo, 9999, sf).Width, r.Y + ba * 0.1f, sf);
                string pr = "root@c00lgui:~# "; const string or = "./letra"; float a = g.MeasureString("x", fp, 9999, sf).Width; if (a * (pr.Length + or.Length) > r.Width - m * 2) pr = "~# "; float y = r.Y + ba + hd * 0.12f; g.DrawString(pr, fp, ac, r.X + m, y, sf); g.DrawString(or, fp, bl, r.X + m + a * pr.Length, y, sf);
            }
            using (var p = new Pen(Oscuro(Acento, 0.86, al), gr)) g.DrawRectangle(p, r.X + gr / 2, r.Y + gr / 2, r.Width - gr, r.Height - gr); g.Restore(st);
        }
        /// el cursor detrás de la última letra escrita y las rayas de pantalla vieja
        void CursorYRayas(Graphics g, Bloque b, RectangleF r, float medio, double lleva, double dura, double t, double opaco)
        {
            bool esc = entra == "maquina" && !Quieto; int ven = b.Letras; if (esc) { double c = Math.Min(0.055, Math.Max(0.3, dura * 0.6) / Math.Max(1, b.Letras)); ven = Math.Min(ven, (int)(lleva / c) + 1); } bool escribe = ven < b.Letras; int va = 0; float paso = b.Em * 1.2f, alto = (b.F.Count - 1) * paso;
            if (escribe || Quieto || (int)(t * 2.2) % 2 == 0) for (int i = 0; i < b.F.Count; i++) { var f = b.F[i]; if (f.L.Count == 0) continue; if (ven > va + f.L.Count && i < b.F.Count - 1) { va += f.L.Count; continue; } float x = W / 2 + f.L[Math.Max(0, Math.Min(f.L.Count, ven - va) - 1)].X1 + b.Em * 0.06f, y = medio - alto / 2 + i * paso + b.Em * 0.35f, an = Math.Min(b.Em * 0.34f, r.Right - em * 0.1f - x); if (an > 1) using (var br = new SolidBrush(Color.FromArgb((int)(255 * opaco), Acento))) g.FillRectangle(br, x, y - b.Em * 0.7f, an, b.Em * 0.82f); break; }
            float d = Math.Max(3, (float)Math.Round(em * 0.08f)); using (var br = new SolidBrush(Color.FromArgb((int)(48 * opaco), 0, 0, 0))) for (float y = (float)Math.Ceiling(r.Y); y < r.Bottom; y += d) g.FillRectangle(br, r.X, y, r.Width, Math.Max(1, d / 3));
        }
        /// se pinta aparte y se pone a tiras, unas corridas a un lado y otras a otro
        void ATiras(Graphics g, double t)
        {
            int k = (int)(t * 20), w = (int)W, h = (int)H; g.CompositingMode = CompositingMode.SourceOver; for (int y = 0, i = 0; y < h; i++) { int al = Math.Max(2, (int)(em * (0.12 + 0.6 * Azar(k * 131 + i * 17)))); al = Math.Min(al, h - y); int dd = Azar(k * 37 + i * 53) < 0.55 ? (int)((Azar(k * 71 + i * 29) - 0.5) * em * 2.2 * fu) : 0; g.DrawImage(lienzo, new Rectangle(dd, y, w, al), 0, y, w, al, GraphicsUnit.Pixel); y += al; }
        }

        /// ls y n = la letra y la línea que toca (-1 = el título); seg = segundo de la canción; t = reloj para lo que se mueve siempre
        public void Pintar(Graphics g, float w, float h, float em_, LetraEstilo es, IList<Letra.Linea> ls, int n, double seg, double t, Color skin_, double yendose = -1, double apaga = 1)
        {
            if (es != e || w != W || h != H || em_ != em || skin_ != skin || hecho != Lado * 100 + Filas + (Sola ? 1000 : 0) || hechos.Count > 14) { Vaciar(); e = es; W = w; H = h; em = em_; skin = skin_; hecho = Lado * 100 + Filas + (Sola ? 1000 : 0); }
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.Bilinear; g.CompositingQuality = CompositingQuality.HighSpeed;
            if (n < 0 || n >= ls.Count) return; var l = ls[n]; double lleva = Math.Max(0, seg - l.T); if (e.Reparto == "montaje" && Escena(e.Corte) && ls.All(z => !Junta(z.Texto))) { Escena_(g, ls, n, n + 1 < ls.Count ? ls[n + 1].T - l.T : 5, seg, t, n + 1 < ls.Count); return; } if (e.Reparto == "montaje" && !Escena(e.Corte) && SePuede(l.Texto)) { Montaje_(g, l, n, n + 1 < ls.Count ? ls[n + 1].T - l.T : 5, seg, t, n + 1 < ls.Count); return; }
            bool ter = e.Fondo == "terminal" && e.Reparto != "hondo"; fu = ter ? Rafaga(yendose >= 0 ? 9 : lleva, t) : 0;
            if (fu > 0.02 && !dentro) { if (lienzo == null || lienzo.Width != (int)w || lienzo.Height != (int)h) { lienzo?.Dispose(); lienzo = new Bitmap(Math.Max(1, (int)w), Math.Max(1, (int)h), PixelFormat.Format32bppPArgb); } dentro = true; try { using (var gl = Graphics.FromImage(lienzo)) { gl.Clear(Color.Transparent); Pintar(gl, w, h, em_, es, ls, n, seg, t, skin_, yendose, apaga); } } finally { dentro = false; } ATiras(g, t); return; }
            double dura = n + 1 < ls.Count ? ls[n + 1].T - l.T : 5; var b = Hacer(l, true); bool q = Quieto; sale = -1;
            entra = e.Entrada != "azar" ? e.Entrada : Al_[(int)(Azar((int)(l.T * 100)) * Al_.Length)]; if (yendose >= 0) { sale = q ? -1 : Lim(yendose); apaga *= 1 - Lim(yendose); lleva = 9; entra = "nada"; if (apaga <= 0) return; }
            if (e.Reparto == "hondo") { Hondo(g, ls, n, seg, t, lleva, dura); return; }
            Bloque a = !Sola && e.Lineas >= 3 && n > 0 ? Hacer(ls[n - 1], false) : null, s = !Sola && e.Lineas >= 2 && n + 1 < ls.Count ? Hacer(ls[n + 1], false) : null; float medio = e.Lineas == 2 && !Sola ? h / 2 - em * 0.55f : h / 2, mitad = Math.Max(1, b.F.Count) * b.Em * 0.6f, otra = mitad + em * 0.62f, hd = ter ? em * 0.95f : 0; medio += hd / 2; var caja = RectangleF.Empty; double op = e.Opaco / 100.0 * apaga, op2 = e.Opaco2 / 100.0;
            if (ter)
            {
                RectangleF Hueco(Bloque x) { var fi = x.F.Concat(a?.F ?? new List<Fila_>()).Concat(s?.F ?? new List<Fila_>()).ToList(); if (fi.Count == 0) return RectangleF.Empty; float mi = Math.Max(1, x.F.Count) * x.Em * 0.6f, x0 = w / 2 + fi.Min(z => z.X0) - em * 0.4f, x1 = w / 2 + fi.Max(z => z.X1) + em * 0.4f, falta = em * 6 - (x1 - x0); if (falta > 0) { if (Al != 0) x0 -= Al == 1 ? falta / 2 : falta; if (Al != 2) x1 += Al == 1 ? falta / 2 : falta; } else x1 += em * 0.3f; x0 = Math.Max(1, x0); x1 = Math.Min(w - 1, x1); float y0 = Math.Max(1, medio - hd - (a != null ? otra + em * 0.45f : mi + em * 0.1f)), y1 = Math.Min(h - 1, medio + (s != null ? otra + em * 0.45f : mi + em * 0.2f)); return new RectangleF(x0, y0, x1 - x0, y1 - y0); }
                caja = Hueco(b); double k = q || yendose >= 0 ? 1 : Suave(lleva / 0.2); if (k < 1 && caja.Width > 0) { var an = !Sola && n > 0 ? Hueco(Hacer(ls[n - 1], true)) : RectangleF.Empty; if (an.Width <= 0) an = new RectangleF(caja.X, caja.Y + caja.Height / 2, caja.Width, 1); float K = (float)k; float M(float p, float r) => p + (r - p) * K; caja = RectangleF.FromLTRB(M(an.Left, caja.Left), M(an.Top, caja.Top), M(an.Right, caja.Right), M(an.Bottom, caja.Bottom)); }
                Ventanita(g, caja, hd, apaga);
            }
            else if (e.Fondo != "nada")
            {
                var fi = b.F.Concat(a?.F ?? new List<Fila_>()).Concat(s?.F ?? new List<Fila_>()).ToList(); if (fi.Count > 0) using (var br = new SolidBrush(Hex(e.ColFondo, (int)(e.FondoOpaco * 2.55 * apaga)))) using (var p = new GraphicsPath())
                {
                    if (e.Fondo == "franja") g.FillRectangle(br, 0, medio - (a != null ? otra + em * 0.5f : mitad + em * 0.25f), w, (a != null ? otra + em * 0.5f : mitad + em * 0.25f) + (s != null ? otra + em * 0.5f : mitad + em * 0.25f));
                    else if (e.Fondo == "caja") { float ar = medio - (a != null ? otra + em * 0.45f : mitad + em * 0.25f), ab = medio + (s != null ? otra + em * 0.45f : mitad + em * 0.25f); Redonda(p, new RectangleF(em * 0.08f, ar, w - em * 0.16f, ab - ar), em * 0.6f); g.FillPath(br, p); }
                    else if (b.F.Count > 0) { float x0 = b.F.Min(x => x.X0), x1 = b.F.Max(x => x.X1); Redonda(p, new RectangleF(w / 2 + x0 - em * 0.4f, medio - mitad - em * 0.12f, x1 - x0 + em * 0.8f, mitad * 2 + em * 0.24f), em * 0.9f); g.FillPath(br, p); }
                }
            }
            if (!q && e.Particulas != "nada" && yendose < 0 && apaga > 0.99) Particulas(g, t);
            // la que se acaba de cantar se va a su manera mientras entra la nueva
            if (!q && yendose < 0 && e.Salida != "nada" && !(Sola && SinSalida) && entra != "rodar" && n > 0 && lleva < 0.5) { sale = lleva / 0.5; var en = entra; entra = "nada"; Bloque_(g, Hacer(ls[n - 1], true), medio, 1, op * 0.75 * Math.Pow(1 - sale, 1.8), 9, 9, seg, t, true); sale = -1; entra = en; }
            if (entra == "rodar" && !q && !Sola)
            {   // como un marcador: la de abajo sube a su sitio y crece, y la que tocaba se va arriba
                double k = Suave(lleva / 0.4); if (a != null) Bloque_(g, a, (float)(medio - otra * k), (float)(1 / 0.56 + (1 - 1 / 0.56) * k), op2 * (0.4 + 0.6 * k), 9, 9, seg, t, false);
                if (s != null) Bloque_(g, s, (float)(medio + otra + em * (1 - k)), 1, op2 * k, 9, 9, seg, t, false); Bloque_(g, b, (float)(medio + otra * (1 - k)), (float)(0.56 + 0.44 * k), op * (0.6 + 0.4 * k), 9, dura, seg, t, true); return;
            }
            double ap = entra == "nada" || entra == "maquina" && !q ? 1 : Lim(lleva / 0.22); if (a != null) Bloque_(g, a, medio - otra, 1, op2 * 0.8, 9, 9, seg, t, false); if (s != null) Bloque_(g, s, medio + otra, 1, op2 * (entra == "nada" ? 1 : 0.3 + 0.7 * ap), 9, 9, seg, t, false); Bloque_(g, b, medio, 1, op * ap, lleva, dura, seg, t, true);
            if (ter && caja.Width > 0) CursorYRayas(g, b, caja, medio, lleva, dura, t, apaga);
        }

        static readonly string[] Al_ = { "subir", "zoom", "caer", "voltear", "juntar", "estirar", "lejos", "cerca", "lados", "centro" };
        /// las frases vienen del fondo: las que faltan, pequeñas y lejos; la cantada pasa por tu lado y se va
        void Hondo(Graphics g, IList<Letra.Linea> ls, int n, double seg, double t, double lleva, double dura)
        {
            bool q = Quieto; double k = q ? 1 : Suave(lleva / 0.55), op = e.Opaco / 100.0, op2 = e.Opaco2 / 100.0; float suelo = H * 0.7f; entra = "nada";
            if (!q && e.Particulas != "nada") Particulas(g, t);
            (float y, float s) En(double d) { float s = (float)(1 / (1 + 0.8 * d)); return (suelo - em * 3.6f * (1 - s) * (1 - s) - em * 1.55f * (1 - s), s); }
            for (int i = Math.Min(ls.Count - 1, n + (e.Lineas >= 3 ? 4 : e.Lineas == 2 ? 2 : 1)); i > n; i--)
            {
                double d = i - n + 1 - k; var (y, s) = En(d); if (e.Lineas == 1 && i > n) continue; var b = Hacer(ls[i], false); Bloque_(g, b, y - Math.Max(0, Hacer(ls[n], true).F.Count - 1) * em * 0.55f, s * em / Math.Max(1, em * 0.56f), op2 * Math.Pow(s, 0.75) * Lim(5 - d), 9, 9, seg, t, false);
            }
            var (y0, s0) = En(1 - k); Bloque_(g, Hacer(ls[n], true), y0, s0, op * (0.5 + 0.5 * k), 9, dura, seg, t, true);
            if (n > 0 && k < 0.98) { double z = k; Bloque_(g, Hacer(ls[n - 1], true), suelo + (float)(em * 1.1 * z), (float)(1 + 0.9 * z), op * Math.Pow(1 - z, 2), 9, 9, seg, t, true); }
        }

        void Particulas(Graphics g, double t)
        {
            int n = (int)(16 * Math.Max(0.5, e.Fuerza / 100.0)); bool cae = e.Particulas == "nieve" || e.Particulas == "petalos"; var c1 = e.Modo == "skin" ? skin : Hex(e.Color1);
            for (int i = 0; i < n; i++)
            {
                double vida = 2.6 + 2.4 * Azar(i * 5 + 1), p = t / vida + Azar(i * 5 + 2), v = p - Math.Floor(p); int vez = (int)Math.Floor(p); double x = Azar(i * 5 + 3 + vez * 101) * W, tam = em * (0.12 + 0.2 * Azar(i * 5 + 4)); x += Math.Sin(t * 1.3 + i) * em * 0.35; double y = cae ? v * H : H * (1 - v), al = Math.Sin(Math.PI * v) * 0.9; float X = (float)x, Y = (float)y, T = (float)tam;
                var c = e.Modo == "arco" ? Tono(i * 47, 0.7) : i % 2 == 0 || e.Modo == "skin" || e.Modo == "fijo" ? c1 : Hex(e.Color2);
                using (var b = new SolidBrush(Con(c, al))) using (var o = new Pen(Color.FromArgb((int)(al * 150), 0, 0, 0), Math.Max(1, T * 0.14f)) { LineJoin = LineJoin.Round }) using (var r = new GraphicsPath(FillMode.Winding))
                {
                    switch (e.Particulas)
                    {
                        case "burbujas": using (var pe = new Pen(Con(c, al), Math.Max(1, T * 0.16f))) { g.DrawEllipse(pe, X - T, Y - T, T * 2, T * 2); g.FillEllipse(b, X - T * 0.5f, Y - T * 0.6f, T * 0.5f, T * 0.4f); } continue;
                        case "nieve": using (var bl = new SolidBrush(Color.FromArgb((int)(al * 255), 255, 255, 255))) g.FillEllipse(bl, X - T / 2, Y - T / 2, T, T); continue;
                        case "petalos": { var st = g.Save(); g.TranslateTransform(X, Y); g.RotateTransform((float)(t * 50 + i * 67) % 360); float fl = T * (float)(0.35 + 0.45 * Math.Abs(Math.Sin(t * 1.6 + i))); r.AddBezier(0, -T * 1.2f, fl * 1.6f, -T * 0.6f, fl * 1.2f, T * 0.8f, 0, T); r.AddBezier(0, T, -fl * 1.2f, T * 0.8f, -fl * 1.6f, -T * 0.6f, 0, -T * 1.2f); g.FillPath(b, r); g.Restore(st); continue; }
                        case "chispas": { float k = T * (float)(0.5 + 0.7 * Math.Abs(Math.Sin(t * 2 + i * 2))); r.AddPolygon(Estrella(X, Y, k * 1.4f, k * 0.28f, 4, 0)); g.FillPath(b, r); continue; }
                        case "estrellas": r.AddPolygon(Estrella(X, Y, T * 1.2f, T * 0.55f, 5, (float)(t * 0.8 + i))); break;
                        case "corazones": r.AddBezier(X, Y + T, X - T * 2.1f, Y - T * 0.3f, X - T * 0.8f, Y - T * 1.6f, X, Y - T * 0.4f); r.AddBezier(X, Y - T * 0.4f, X + T * 0.8f, Y - T * 1.6f, X + T * 2.1f, Y - T * 0.3f, X, Y + T); break;
                        default: { bool dos = i % 3 == 0; r.AddEllipse(X - T, Y + T * 0.3f, T * 1.1f, T * 0.85f); r.AddRectangle(new RectangleF(X - T * 0.08f, Y - T * 1.7f, T * 0.2f, T * 2.4f)); if (dos) { r.AddEllipse(X + T * 0.4f, Y + T * 0.1f, T * 1.1f, T * 0.85f); r.AddRectangle(new RectangleF(X + T * 1.32f, Y - T * 1.9f, T * 0.2f, T * 2.4f)); r.AddPolygon(new[] { new PointF(X - T * 0.08f, Y - T * 1.7f), new PointF(X + T * 1.52f, Y - T * 1.9f), new PointF(X + T * 1.52f, Y - T * 1.4f), new PointF(X - T * 0.08f, Y - T * 1.2f) }); } else r.AddPolygon(new[] { new PointF(X + T * 0.1f, Y - T * 1.7f), new PointF(X + T * 0.95f, Y - T * 0.8f), new PointF(X + T * 0.8f, Y - T * 0.3f), new PointF(X + T * 0.1f, Y - T * 1.05f) }); break; }
                    }
                    g.DrawPath(o, r); g.FillPath(b, r);
                }
            }
        }
        static PointF[] Estrella(float x, float y, float r1, float r2, int n, float gi) => Enumerable.Range(0, n * 2).Select(i => { double a = gi - Math.PI / 2 + i * Math.PI / n; float r = i % 2 == 0 ? r1 : r2; return new PointF(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r); }).ToArray();
    }
}
