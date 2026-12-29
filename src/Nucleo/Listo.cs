// EL BUSCADOR LISTO (26/12/2026): de lo que se escribe saca respuestas y cosas que hacer. Lo usan el buscador del panel (la barra de abajo) y la ventana Buscador.
// Una cosa nueva = un bloque en Pensar(). Orden: lo que está claro (una cuenta, un aviso, una orden) va primero; luego skins, juegos, programas, archivos y la web.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    /// Tipo: el dibujito (cuenta, aviso, orden, skin, juego, programa, archivo, carpeta, web, boton, color)
    public class Cosa { public string Nombre = "", Que = "", Tipo = "orden", Ruta, Clave; public Action Hacer; public Color? Color; }

    public static class Listo
    {
        public static Cosa DeBoton(BotonDef b) => new Cosa { Tipo = "boton", Clave = "boton:" + b.Nombre, Nombre = b.Nombre, Que = Temas.Que(b), Hacer = () => { Usos.Contar(b); if (b.Abrir.StartsWith("c00lgui:")) Herramientas.Abrir(b.Abrir.Substring(8), null); else App.Panel?.Lanzar(b); } };
        public static Cosa DeSkin(string n) => new Cosa { Tipo = "skin", Clave = "skin:" + n, Nombre = n, Que = n == App.Panel?.SkinNombre ? "es la que llevas puesta" : "ponerse esta skin", Hacer = () => App.Panel?.SkinDesdeBandeja(n) };
        public static Cosa DeArchivo(string ruta, string nombre, bool carpeta) => new Cosa { Tipo = carpeta ? "carpeta" : "archivo", Clave = "archivo:" + ruta, Nombre = nombre, Que = Path.GetDirectoryName(ruta), Ruta = ruta, Hacer = () => { if (carpeta || !Peligro(ruta)) Abrir(ruta, null); else Enseñar(ruta); } };

        /// las pruebas ponen aquí uno que solo apunta
        public static Action<string, string> Abrir = (que, args) => { using (Process.Start(new ProcessStartInfo(que, args ?? "") { UseShellExecute = true })) { } };
        public static string Copiado = "";
        public static void Copiar(string t, bool secreto = false)
        {
            Copiado = t; if (Lab.Prueba) return;
            try { var d = new DataObject(); d.SetText(t, TextDataFormat.UnicodeText); if (secreto) foreach (var f in new[] { "ExcludeClipboardContentFromMonitorProcessing", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" }) d.SetData(f, false, new MemoryStream(new byte[4])); Clipboard.SetDataObject(d, true, 5, 60); } catch (Exception ex) { App.Log("copiar", ex); }
        }
        static void Di(string t) { var p = App.Panel; if (p != null && !p.Escondido && !p.Ocupado && !p.IntroActiva) p.Decir(t); else if (p != null && p.Escondido) Tarjeta.Poner(new Tarjeta.Datos { Titulo = "c00lgui", Texto = t, Ms = 4000 }); }
        static string Corta(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1).TrimEnd() + "…";
        static readonly RNGCryptoServiceProvider azar = new RNGCryptoServiceProvider();
        /// azar del bueno, de 0 a n-1, sin favorecer a los primeros
        static int Azar(int n) { var b = new byte[4]; uint tope = uint.MaxValue - uint.MaxValue % (uint)n; uint v; do { azar.GetBytes(b); v = BitConverter.ToUInt32(b, 0); } while (v >= tope); return (int)(v % (uint)n); }
        public static string Clave(int n) { const string l = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!#$%&*+-=?@"; while (true) { var s = new string(Enumerable.Range(0, n).Select(_ => l[Azar(l.Length)]).ToArray()); if (n < 6 || s.Any(char.IsUpper) && s.Any(char.IsLower) && s.Any(char.IsDigit) && s.Any(c => !char.IsLetterOrDigit(c))) return s; } }
        static readonly Dictionary<string, string> bangs = new Dictionary<string, string> { ["yt"] = "YouTube|https://www.youtube.com/results?search_query=", ["youtube"] = "YouTube|https://www.youtube.com/results?search_query=", ["g"] = "Google|https://www.google.com/search?q=", ["google"] = "Google|https://www.google.com/search?q=", ["wiki"] = "Wikipedia|https://es.wikipedia.org/w/index.php?search=", ["steam"] = "Steam|https://store.steampowered.com/search/?term=", ["maps"] = "Google Maps|https://www.google.com/maps/search/", ["reddit"] = "Reddit|https://www.reddit.com/search/?q=", ["twitch"] = "Twitch|https://www.twitch.tv/search?term=", ["amazon"] = "Amazon|https://www.amazon.es/s?k=", ["imagenes"] = "Google Imágenes|https://www.google.com/search?tbm=isch&q=" };

        /// lo claro: la respuesta a lo que se ha escrito. No mira botones, programas ni archivos
        public static List<Cosa> Pensar(string texto)
        {
            var l = new List<Cosa>(); var t = (texto ?? "").Trim(); if (t == "") return l; var q = Temas.Llano(t); void Pon(string tipo, string n, string que, Action h, Color? c = null) => l.Add(new Cosa { Tipo = tipo, Nombre = n, Que = que, Hacer = h, Color = c });
            // cuentas, unidades y monedas: Intro copia el resultado
            var din = Cuentas.Dinero(t); if (din != null) Pon("cuenta", din == "" ? "Mirando el cambio…" : din, din == "" ? "un momento" : "cambio del Banco Central Europeo" + (Cuentas.FechaCambio != "" ? " (" + Cuentas.FechaCambio + ")" : "") + ". Intro lo copia", () => { if (din != "") { Copiar(din); Di("Copiado: " + din); } });
            else
            {
                var u = Cuentas.Unidades(t); if (u != null) Pon("cuenta", u, "Intro lo copia", () => { Copiar(u); Di("Copiado: " + u); });
                else if (Cuentas.Echar(t) is double v) { var b = Cuentas.Bonito(v); Pon("cuenta", "= " + b, "Intro lo copia", () => { Copiar(b); Di("Copiado: " + b); }); }
            }
            // un color
            var co = Regex.Match(t, "^#?([0-9a-fA-F]{6})$"); if (co.Success && (t[0] == '#' || t.Any(char.IsLetter) && t.Any(char.IsDigit))) { var h = co.Groups[1].Value.ToUpper(); var c = ColorTranslator.FromHtml("#" + h); Pon("color", "#" + h, $"rojo {c.R}, verde {c.G}, azul {c.B}. Intro lo copia", () => Copiar("#" + h), c); }
            // apagar luego: antes que los avisos («apaga el pc en 1 hora»)
            var ap = Regex.Match(q, @"^(apaga|apagar|suspende|suspender|bloquea|bloquear)\b(?:\s+(?:el\s+)?(?:pc|ordenador|equipo))?\s*(.*)$");
            if (!Lab.Todo) { } else if (ap.Success)
            {
                string que = ap.Groups[1].Value.TrimEnd('r'); que = que == "apaga" ? "apagar" : que == "suspende" ? "suspender" : "bloquear"; var resto = ap.Groups[2].Value.Trim(); string Ver(string x) => char.ToUpper(x[0]) + x.Substring(1);
                if (Regex.IsMatch(resto, "torrent")) Pon("orden", Ver(que) + " al acabar los torrents", "te aviso un minuto antes", () => { Apagar.PonerAlAcabar(que, "torrents"); Di(Apagar.Estado); });
                else if (Regex.IsMatch(resto, "descarga|video")) Pon("orden", Ver(que) + " al acabar los vídeos", "te aviso un minuto antes", () => { Apagar.PonerAlAcabar(que, "descargas"); Di(Apagar.Estado); });
                else { var m = resto == "" ? null : Cuando.Entender(resto, DateTime.Now); if (m != null) Pon("orden", Ver(que) + " " + (m.Cuenta ? "en " + Cuando.Largo(m.Hora - DateTime.Now) : Cuando.EnCristiano(m.Hora, DateTime.Now)), "te aviso un minuto antes y lo puedes parar", () => { Apagar.Poner(que, m.Hora); Di(Apagar.Estado); }); else if (resto == "" && que == "bloquear") Pon("orden", "Bloquear el PC", "pide tu contraseña para volver", () => Apagar.Poner("bloquear", DateTime.Now)); else if (resto == "") Pon("orden", "Apagar solo", "elige cuándo", Apagar.Mostrar); }
            }
            else
            {
                var m = Cuando.Entender(t, DateTime.Now); if (m != null) Pon("aviso", m.Texto == "" ? "Avisarme " + (m.Cuenta ? "en " + Cuando.Largo(m.Hora - DateTime.Now) : Cuando.EnCristiano(m.Hora, DateTime.Now)) : m.Texto, (m.Cuenta ? "te aviso en " + Cuando.Largo(m.Hora - DateTime.Now) : "te aviso " + Cuando.EnCristiano(m.Hora, DateTime.Now)) + (m.Repite == "dia" ? ", cada día" : m.Repite == "sem" ? ", cada semana" : ""), () => Di(Avisos.Confirma(Avisos.Poner(m))));
                else if (Regex.IsMatch(q, "^(temporizador|avisame|recuerdame|alarma|cuenta atras)")) Pon("aviso", "Avísame luego", "di cuándo: «en 20 min», «a las 18:30»", Avisos.Mostrar);
            }
            var no = Regex.Match(t, @"^(?:nota|apunta|apuntar)\s*:?\s+(.+)$", RegexOptions.IgnoreCase); if (no.Success && Lab.Todo) { var x = no.Groups[1].Value; Pon("orden", "Apuntar: " + x, "en un papelito", () => { Notas.Nueva(x); Di("Apuntado."); }); }
            var vo = Regex.Match(q, @"^(?:vol|volumen)\s+(?:al\s+)?(\d{1,3})\s*%?$"); if (vo.Success) { int n = Math.Min(100, int.Parse(vo.Groups[1].Value)); Pon("orden", "Volumen al " + n + " %", "el de todo el PC", () => VolumenPc.Valor = n); }
            var cl = Regex.Match(q, @"^(?:contrasena|clave|password)(?:\s+(\d{1,2}))?$"); if (cl.Success) { int n = cl.Groups[1].Success ? Math.Max(8, Math.Min(64, int.Parse(cl.Groups[1].Value))) : 16; Pon("orden", "Contraseña nueva de " + n + " letras", "la copia, y no se guarda en ningún sitio", () => { Copiar(Clave(n), true); Di("Copiada. Pégala donde la necesites."); }); }
            var da = Regex.Match(q, @"^(?:dado|d)\s*(\d{1,3})?$"); if (da.Success && (q.StartsWith("dado") || da.Groups[1].Success)) { int n = da.Groups[1].Success ? Math.Max(2, int.Parse(da.Groups[1].Value)) : 6; Pon("orden", "Tirar un dado de " + n, "a ver qué sale", () => Di("Dado de " + n + ": ha salido " + (Azar(n) + 1) + ".")); }
            if (Regex.IsMatch(q, "^(cara o cruz|moneda)$")) Pon("orden", "Cara o cruz", "lanzo la moneda", () => Di("Ha salido " + (Azar(2) == 0 ? "cara." : "cruz.")));
            if (Regex.IsMatch(q, "^(no molestar|silencio)$")) Pon("orden", NoMolestar.Activo ? "Quitar «No molestar»" : "No molestar 1 hora", "ni frases ni ruidos", () => { if (NoMolestar.Activo) NoMolestar.Quitar(); else NoMolestar.Poner(60); });
            if (Regex.IsMatch(q, "^(skin al azar|al azar|sorpresa)$")) Pon("skin", "Skin al azar", "a ver quién viene", () => { var li = App.OrdenSkins.Where(n => !App.Archivadas.Contains(n) && n != App.Panel?.SkinNombre).ToList(); if (li.Count > 0) App.Panel?.SkinDesdeBandeja(App.Azar(li)); });
            if (Lab.Todo) foreach (var r in Rutinas.Lista) { var n = Temas.Llano(r.Nombre); if (q.Length > 2 && (n.StartsWith(q) || q == "rutina" || q.StartsWith("rutina ") && n.StartsWith(q.Substring(7)) || n.StartsWith("a ") && n.Substring(2).StartsWith(q))) { var rr = r; Pon("orden", r.Nombre, "rutina: " + string.Join(", ", r.Pasos.Take(3).Select(p => Rutinas.Dice(p).ToLower())), () => _ = Rutinas.Hacer(rr)); } }
            // «yt gatos», «wiki madrid»
            var w = Regex.Match(t, @"^(\S+)\s+(.+)$"); if (w.Success && bangs.TryGetValue(Temas.Llano(w.Groups[1].Value).TrimStart('!'), out var ba)) { var p = ba.Split('|'); var x = w.Groups[2].Value; Pon("web", x, "buscar en " + p[0], () => Abrir(p[1] + Uri.EscapeDataString(x), null)); }
            else if (Regex.IsMatch(t, @"^(https?://)?([\w-]+\.)+[a-z]{2,}(/\S*)?$", RegexOptions.IgnoreCase) && !Regex.IsMatch(t, @"\.(exe|txt|png|jpe?g|mp[34]|zip|pdf|docx?|cs|js|json|ini|log|bat|dll|rar|7z|gif|wav|mkv)$", RegexOptions.IgnoreCase)) Pon("web", t, "abrir la página", () => Abrir(t.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? t : "https://" + t, null));
            return l;
        }
        public static Cosa Web(string t) => new Cosa { Tipo = "web", Nombre = "Buscar «" + Corta(t, 40) + "» en internet", Que = "Google", Hacer = () => Abrir("https://www.google.com/search?q=" + Uri.EscapeDataString(t), null) };
        static IEnumerable<Cosa> Skins(string t)
        {
            var q = Temas.Llano(t); q = Regex.Replace(q, @"^(skin|pon a|cambia a|pon)\s+", ""); if (q.Length < 3) yield break;
            foreach (var n in App.OrdenSkins.Where(n => !App.Archivadas.Contains(n) && Temas.Llano(n).Split(' ', '-').Concat(new[] { Temas.Llano(n) }).Any(p => p.StartsWith(q))).Take(3)) yield return DeSkin(n);
        }
        static IEnumerable<Cosa> DelPc(string t, int programas, int archivos, bool panel = false)
        {
            var q = Temas.Llano(t); q = Regex.Replace(q, @"^(abre|abrir|juega a|jugar a|jugar)\s+", "").Trim(); if (q.Length < 2) yield break; var ps = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var js = new HashSet<string>();
            foreach (var j in Indice.Juegos.Select(j => (j, n: Indice.Nota(Temas.Llano(j.Nombre), ps))).Where(x => x.n < 2).OrderBy(x => x.n).Take(3)) { var jj = j.j; js.Add(Temas.Llano(jj.Nombre)); yield return new Cosa { Tipo = "juego", Clave = "juego:" + jj.Jugar, Nombre = jj.Nombre, Que = "jugar" + (jj.De != "" ? " (" + jj.De + ")" : ""), Hacer = () => Abrir(jj.Jugar, null) }; }
            foreach (var p in Indice.BuscarProgramas(q, programas)) { if (!js.Add(p.Llano)) continue; var pp = p; yield return new Cosa { Tipo = "programa", Clave = "programa:" + pp.Id, Nombre = p.Nombre, Que = "abrir el programa", Hacer = () => Abrir("explorer.exe", "shell:AppsFolder\\" + pp.Id) }; }
            if (panel && q.Length < 3) yield break; foreach (var a in Indice.BuscarArchivos(q, archivos + 4, panel ? 1 : 2).Where(a => !Regex.IsMatch(a.Llano, @"\.(lnk|url)$") || !js.Contains(a.Llano.Substring(0, a.Llano.Length - 4))).Take(archivos))   // el acceso directo del escritorio, si ya sale su programa, sobra
                yield return DeArchivo(a.Ruta, a.Nombre, a.Carpeta);
        }
        /// un programa suelto en Descargas no se abre por escribir dos letras: se enseña en su carpeta
        static bool Peligro(string r) => Regex.IsMatch(r, @"\.(exe|msi|bat|cmd|ps1|vbs|js|scr|com|reg|hta|jar|lnk|url)$", RegexOptions.IgnoreCase);
        public static void Enseñar(string r) => Abrir("explorer.exe", "/select,\"" + r + "\"");

        /// para la ventana Buscador: todo junto
        public static List<Cosa> Todo(string t, int max)
        {
            t = (t ?? "").Trim(); if (t == "") return Recientes.Ultimas(6); var l = Pensar(t); bool claro = l.Count > 0; if (!claro && Recientes.Aprendido(t) is Cosa ya) l.Add(ya);
            l.AddRange(Temas.Buscar(App.Botones, t).Take(claro ? 2 : 3).Select(DeBoton)); if (!claro) l.AddRange(Sinonimos.Buscar(t).Take(2).Select(Sinonimos.DeClave).Where(c => c != null));
            l.AddRange(Skins(t)); l.AddRange(DelPc(t, 4, max)); var vistos = new HashSet<string>(); l = l.Where(c => vistos.Add((c.Tipo == "programa" || c.Tipo == "boton" || c.Tipo == "juego" ? "app" : c.Tipo) + "|" + Temas.Llano(c.Nombre) + "|" + c.Ruta)).Take(max - 1).ToList(); if (!l.Any(c => c.Tipo == "web")) l.Add(Web(t)); return l;
        }
        /// para el buscador del panel: lo que se añade a los botones que ya salen (caben 12)
        public static List<BotonDef> ParaPanel(string t, int hay)
        {
            BotonDef De(Cosa c) => new BotonDef(Corta(c.Nombre, 34), "listo:" + c.Tipo) { Que = c.Que, Hacer = c.Hacer };
            return Pensar(t).Select(De).ToList();
        }
        public static List<BotonDef> ParaPanelDetras(string t, int max) => max <= 0 ? new List<BotonDef>() : Skins(t).Concat(DelPc(t, 3, 2, true)).Take(Math.Max(0, max - 1)).Concat(new[] { Web(t) }).Select(c => new BotonDef(Corta(c.Tipo == "web" ? "Buscar en internet" : c.Nombre, 34), "listo:" + c.Tipo) { Que = c.Tipo == "web" ? "«" + Corta(t, 24) + "» en Google" : c.Que, Hacer = c.Hacer }).ToList();
    }
}
