// =====================================================================
//  McExtras: lo que se añadió al servidor de Minecraft el 27/12/2026 (lo pidió el usuario: terminal, jugadores, aspecto).
//   - McTexto: los colores de Minecraft (&a, &l, <#RRGGBB>…</#RRGGBB>) para pintar las muestras.
//   - McServidor (el resto de la clase): jugadores y lo que pasa, vetados, reglas, bienvenida, reinicio, apagarse solo, icono y TAB.
//   - McCaras: la cara de cada jugador. Solo se pregunta a Mojang (que ya los conoce: el servidor también le pregunta al entrar).
//  TAB (github.com/NEZNAMY/TAB, Apache 2.0) es lo que cambia la lista del tabulador: el juego normal no sabe. Solo va en el servidor.
//   Trampa: la última versión puede pedir un Java más nuevo que el del servidor y no lo deja arrancar: ValeTab mira el .jar por dentro.
//   Su config.yml cambió: hasta la 5.2 «header:» va suelto; luego, dentro de «designs: default:». Se parte del que trae el .jar o del que haya.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static class McTexto
    {
        public static readonly (char c, Color color, string nombre)[] Colores =
        {
            ('0', Color.FromArgb(0, 0, 0), "negro"), ('1', Color.FromArgb(0, 0, 170), "azul oscuro"), ('2', Color.FromArgb(0, 170, 0), "verde oscuro"), ('3', Color.FromArgb(0, 170, 170), "turquesa"),
            ('4', Color.FromArgb(170, 0, 0), "rojo oscuro"), ('5', Color.FromArgb(170, 0, 170), "morado"), ('6', Color.FromArgb(255, 170, 0), "dorado"), ('7', Color.FromArgb(170, 170, 170), "gris"),
            ('8', Color.FromArgb(85, 85, 85), "gris oscuro"), ('9', Color.FromArgb(85, 85, 255), "azul"), ('a', Color.FromArgb(85, 255, 85), "verde"), ('b', Color.FromArgb(85, 255, 255), "celeste"),
            ('c', Color.FromArgb(255, 85, 85), "rojo"), ('d', Color.FromArgb(255, 85, 255), "rosa"), ('e', Color.FromArgb(255, 255, 85), "amarillo"), ('f', Color.FromArgb(255, 255, 255), "blanco"),
        };
        public class Trozo { public string T = ""; public Color C = Color.White; public FontStyle E; }
        static Color Hex(string h) => Color.FromArgb(255, Color.FromArgb(Convert.ToInt32(h, 16)));
        /// parte una línea en trozos de un color. Un degradado sale letra a letra
        public static List<Trozo> Partir(string t)
        {
            var l = new List<Trozo>(); var c = Color.White; var e = FontStyle.Regular; int i = 0; t = t ?? "";
            void Pon(string x, Color k) { if (l.Count > 0 && l[l.Count - 1].C == k && l[l.Count - 1].E == e) l[l.Count - 1].T += x; else l.Add(new Trozo { T = x, C = k, E = e }); }
            bool Cod(char k)
            {
                k = char.ToLowerInvariant(k); var q = Colores.Where(x => x.c == k).ToArray(); if (q.Length > 0) { c = q[0].color; e = FontStyle.Regular; return true; }
                if (k == 'l') e |= FontStyle.Bold; else if (k == 'o') e |= FontStyle.Italic; else if (k == 'n') e |= FontStyle.Underline; else if (k == 'm') e |= FontStyle.Strikeout; else if (k == 'r') { c = Color.White; e = FontStyle.Regular; } else if (k != 'k') return false; return true;
            }
            while (i < t.Length)
            {
                if ((t[i] == '&' || t[i] == '§') && i + 1 < t.Length && Cod(t[i + 1])) { i += 2; continue; }
                var m = t[i] == '<' ? Regex.Match(t.Substring(i), @"^<#([0-9a-fA-F]{6})>(.*?)</#([0-9a-fA-F]{6})>") : Match.Empty;
                if (m.Success)
                {
                    Color a = Hex(m.Groups[1].Value), b = Hex(m.Groups[3].Value); var d = m.Groups[2].Value; var letras = new List<(char, FontStyle)>(); for (int k = 0; k < d.Length; k++) { if (d[k] == '&' && k + 1 < d.Length && Cod(d[k + 1])) { k++; continue; } letras.Add((d[k], e)); }
                    for (int k = 0; k < letras.Count; k++) { double p = letras.Count < 2 ? 0 : k / (letras.Count - 1.0); e = letras[k].Item2; Pon(letras[k].Item1.ToString(), Color.FromArgb((int)(a.R + (b.R - a.R) * p), (int)(a.G + (b.G - a.G) * p), (int)(a.B + (b.B - a.B) * p))); }
                    c = b; i += m.Length; continue;
                }
                Pon(t[i].ToString(), c); i++;
            }
            return l;
        }
        public static string Liso(string t) => string.Concat(Partir(t).Select(x => x.T));
        /// &a -> §a (lo que entiende server.properties y el chat)
        public static string Parrafos(string t) => Regex.Replace(t ?? "", "&([0-9a-fk-orA-FK-OR])", "§$1");
    }

    /// un jugador que está dentro
    public class McJugador { public string Nombre = "", Uuid = ""; public int Desde; public double Vida = -1; public int Comida = -1, Nivel = -1, Modo = -1; public string Donde = "", Mundo = ""; }

    public partial class McServidor
    {
        // ================= los jugadores y lo que pasa =================
        public readonly Dictionary<string, McJugador> Fichas = new Dictionary<string, McJugador>(StringComparer.OrdinalIgnoreCase); public readonly List<(DateTime h, string que, string texto)> Pasa = new List<(DateTime, string, string)>();
        public McJugador Jugador(string n) { if (!Fichas.TryGetValue(n, out var j)) Fichas[n] = j = new McJugador { Nombre = n, Uuid = UuidDe(n) }; return j; }
        void Apunta(string que, string t) { Pasa.Add((DateTime.Now, que, t)); if (Pasa.Count > 200) Pasa.RemoveRange(0, 50); }
        static readonly Regex Uuid_ = new Regex(@"\]: UUID of player (\w{1,16}) is ([0-9a-fA-F-]{32,36})$"), Dato = new Regex(@"\]: (\w{1,16}) has the following entity data: (.+)$"), Charla = new Regex(@"\]: (?:\[Not Secure\] )?<(\w{1,16})> (.+)$"), Suelta = new Regex(@"\]: (\w{1,16}) (.+)$"),
            Logro = new Regex(@"^has (?:made the advancement|completed the challenge|reached the goal|just earned the achievement) \[(.+)\]$"), Muerte = new Regex(@"^(?:was |died|drowned|fell |burned|burnt|tried to swim|hit the ground|blew up|went up in|went off|starved|froze|suffocated|walked into|withered|experienced kinetic|discovered the floor|didn't want to live|left the confines)"),
            Vacio = new Regex(@"\]: (?:No entity was found|Found no elements matching .+)$");
        int sondeo; string sondeado = "";   // hasta cuándo se callan las respuestas de lo que pregunta la ventana
        /// mira una línea de la consola. true = es la respuesta a algo que ha preguntado la ventana: no se enseña
        bool Mira(string t)
        {
            Match m; if ((m = Dato.Match(t)).Success)
            {
                var j = Jugador(m.Groups[1].Value); var v = m.Groups[2].Value; bool mio = sondeo != 0 && unchecked(App.Ahora - sondeo) < 0 && j.Nombre.Equals(sondeado, StringComparison.OrdinalIgnoreCase); if (!mio) return false; int k = toca++ % 6; var n = Regex.Match(v, @"^-?\d+(\.\d+)?"); double x = n.Success ? double.Parse(n.Value, System.Globalization.CultureInfo.InvariantCulture) : -1;
                if (v.StartsWith("[")) { var p = Regex.Matches(v, @"-?\d+(?:\.\d+)?(?:E-?\d+)?(?=d)"); if (p.Count == 3) j.Donde = string.Join(" ", p.Cast<Match>().Select(q => Math.Floor(double.Parse(q.Value, System.Globalization.CultureInfo.InvariantCulture)).ToString("0"))); }
                else if (v.StartsWith("\"")) j.Mundo = v.Trim('"'); else if (v.EndsWith("f")) j.Vida = x; else if (k == 1) j.Comida = (int)x; else if (k == 2) j.Nivel = (int)x; else if (k == 3) j.Modo = (int)x; return true;
            }
            if (sondeo != 0 && unchecked(App.Ahora - sondeo) < 0 && Vacio.IsMatch(t)) { toca++; return true; }
            if ((m = Uuid_.Match(t)).Success) Jugador(m.Groups[1].Value).Uuid = m.Groups[2].Value;
            else if ((m = Charla.Match(t)).Success) Apunta("chat", m.Groups[1].Value + ": " + m.Groups[2].Value);
            else if ((m = Suelta.Match(t)).Success && Dentro.Contains(m.Groups[1].Value)) { var r = m.Groups[2].Value; var g = Logro.Match(r); if (g.Success) Apunta("logro", m.Groups[1].Value + " ha conseguido " + g.Groups[1].Value); else if (Muerte.IsMatch(r)) Apunta("muerte", m.Groups[1].Value + " ha muerto"); }
            return false;
        }
        int toca; public bool SabeDatos => McWeb.Comparar(F.Mc, "1.13") >= 0;
        /// pregunta al servidor cómo está un jugador (vida, comida, nivel, modo, dónde). Las respuestas no salen en la terminal
        public void Preguntar(string n) { if (Estado != "encendido" || !SabeDatos || !NombreBien(n) || !Dentro.Contains(n)) return; sondeado = n; sondeo = unchecked(App.Ahora + 3000) | 1; toca = 0; foreach (var k in new[] { "Health", "foodLevel", "XpLevel", "playerGameType", "Pos", "Dimension" }) Manda("data get entity " + n + " " + k); }
        void HaEntrado(string n)
        {
            var u = Jugador(n).Uuid; Fichas[n] = new McJugador { Nombre = n, Uuid = u, Desde = App.Ahora }; vacio = 0; Apunta("entra", n + " ha entrado"); if (u != "" && (!F.Nombres.TryGetValue(u, out var ya) || ya != n)) { F.Nombres[u] = n; Guardar(); } KitNuevo(n); if (F.AvisaEntra) Minecraft.HaEntradoAlguien(this, n); if (F.Bienvenida.Trim() == "" || McWeb.Comparar(F.Mc, "1.7.2") < 0) return;
            var t = "tellraw " + n + " " + Js.Serialize(new Dictionary<string, object> { ["text"] = McTexto.Parrafos(F.Bienvenida.Replace("{nombre}", n)) }); Task.Delay(Prueba ? 100 : 1500).ContinueWith(_ => Ui(() => { if (Dentro.Contains(n)) Manda(t); }));
        }
        void HaSalido(string n) { Apunta("sale", n + " se ha ido"); if (Dentro.Count == 0) vacio = App.Ahora | 1; }
        Dictionary<string, string> uuids; DateTime uuidsDe;
        string UuidDe(string n)
        {
            try
            {
                var r = Path.Combine(Juego, "usercache.json"); if (!File.Exists(r)) return ""; var d = File.GetLastWriteTimeUtc(r);
                if (uuids == null || d != uuidsDe) { uuidsDe = d; uuids = D.Arr(Js.DeserializeObject(Leer(r))).Select(D.Dic).Where(x => x != null && D.Str(D.Get(x, "name")) != null).GroupBy(x => D.Str(D.Get(x, "name")).ToLowerInvariant()).ToDictionary(g => g.Key, g => D.Str(D.Get(g.First(), "uuid")) ?? ""); }
                return uuids.TryGetValue(n.ToLowerInvariant(), out var u) ? u : "";
            }
            catch { return ""; }
        }
        static string Leer(string r) { using (var l = new StreamReader(new FileStream(r, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8)) return l.ReadToEnd(); }
        /// los que no pueden volver a entrar (lo apunta el propio servidor)
        public List<string> Vetados() { try { var r = Path.Combine(Juego, "banned-players.json"); return File.Exists(r) ? D.Arr(Js.DeserializeObject(Leer(r))).Select(D.Dic).Select(x => D.Str(D.Get(x, "name"))).Where(NombreBien).ToList() : new List<string>(); } catch { return new List<string>(); } }
        public void Vetar(string n, bool si) { if (!NombreBien(n) || Estado != "encendido") return; Manda((si ? "ban " : "pardon ") + n); }

        // ================= cuánto gasta =================
        public string Memoria { get { try { if (proc == null) return ""; proc.Refresh(); return (proc.WorkingSet64 / 1073741824.0).ToString("0.0") + " GB"; } catch { return ""; } } }
        TimeSpan cpuAntes; int cpuCuando; double cpu;
        public string Procesador { get { try { if (proc == null) return ""; var c = proc.TotalProcessorTime; int t = App.Ahora, q = unchecked(t - cpuCuando); if (q > 900) { if (cpuCuando != 0 && c >= cpuAntes) cpu = (c - cpuAntes).TotalMilliseconds / q / Environment.ProcessorCount * 100; cpuAntes = c; cpuCuando = t; } return Math.Min(100, cpu).ToString("0") + " %"; } catch { return ""; } } }
        public string Lleva { get { if (Estado != "encendido") return ""; return Rato(unchecked(App.Ahora - arrancado)); } }
        public static string Rato(int ms) { var t = TimeSpan.FromMilliseconds(Math.Max(0, ms)); return t.TotalHours >= 1 ? (int)t.TotalHours + " h " + t.Minutes + " min" : t.TotalMinutes >= 1 ? t.Minutes + " min" : t.Seconds + " s"; }

        // ================= reiniciar y apagarse solo =================
        bool otraVez; int vacio;
        public void Reiniciar() { if (Estado != "encendido") return; otraVez = true; if (Dentro.Count > 0) Manda("say El servidor se reinicia. Vuelve a entrar en un minuto."); Apagar(); }
        /// cada rato: si lleva vacío lo que ha puesto la persona, se apaga (guardando)
        public bool MiraVacio(int ahora) { if (Estado != "encendido" || F.ApagaSolo <= 0 || vacio == 0 || Dentro.Count > 0 || unchecked(ahora - vacio) < F.ApagaSolo * 60000) return false; Apunta("aviso", "Se ha apagado solo: no había nadie"); Apagar(); return true; }

        // ================= reglas del juego =================
        /// id de siempre, el de la 1.21.11 en adelante, desde qué versión, cómo se llama, de serie
        public static readonly (string id, string nuevo, string desde, string nombre, bool serie)[] Reglas =
        {
            ("keepInventory", "keep_inventory", "1.4.2", "No perder las cosas al morir", false), ("mobGriefing", "mob_griefing", "1.4.2", "Los creepers rompen bloques", true), ("doMobSpawning", "spawn_mobs", "1.4.2", "Aparecen monstruos y animales", true),
            ("doDaylightCycle", "advance_time", "1.6.1", "Pasa el tiempo (día y noche)", true), ("doImmediateRespawn", "immediate_respawn", "1.15", "Reaparecer sin pantalla de muerte", false), ("playersSleepingPercentage", "players_sleeping_percentage", "1.17", "Con que duerma uno, se hace de día", false),
        };
        public bool Regla(string id) => F.Reglas.TryGetValue(id, out var v) ? v : Reglas.First(r => r.id == id).serie;
        string OrdenRegla(string id) { var r = Reglas.First(x => x.id == id); bool v = Regla(id); return "gamerule " + (McWeb.Comparar(F.Mc, "1.21.11") >= 0 ? r.nuevo : r.id) + " " + (id == "playersSleepingPercentage" ? v ? "0" : "100" : Si(v)); }
        public void PonRegla(string id, bool v) { F.Reglas[id] = v; Guardar(); if (Estado == "encendido") Manda(OrdenRegla(id)); }

        // ================= el icono =================
        public string Icono => Path.Combine(Juego, "server-icon.png");
        /// 64×64 PNG, lo que pide Minecraft. La foto se recorta por el centro
        public void PonerIcono(string foto) { using (var i = Image.FromFile(foto)) PonerIconoDe(i); }
        public void PonerIconoDe(Image i)
        {
            using (var b = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) { bool chica = i.Width <= 64 && i.Height <= 64; g.InterpolationMode = chica ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; float k = Math.Max(64f / i.Width, 64f / i.Height), w = i.Width * k, h = i.Height * k; g.DrawImage(i, new RectangleF((64 - w) / 2, (64 - h) / 2, w, h)); }
                PonerIcono(b);
            }
        }
        public void PonerIcono(Bitmap b) { Directory.CreateDirectory(Juego); b.Save(Icono + ".nuevo", ImageFormat.Png); if (File.Exists(Icono)) File.Delete(Icono); File.Move(Icono + ".nuevo", Icono); }

        // ================= TAB: lo que se ve al pulsar el tabulador =================
        public const string TabId = "gG7VFbG0", FabricApi = "P7dR8mSH"; string DirTab => Path.Combine(Juego, F.Paper ? "plugins" : "config", F.Paper ? "TAB" : "tab"); string JarTab => F.Mods.Where(m => m.Proyecto == TabId).Select(m => Path.Combine(CarpetaMods, m.Archivo)).FirstOrDefault(File.Exists);
        public bool AdmiteTab => F.Paper || F.ConMods; public bool TieneTab => JarTab != null;
        /// ¿ese .jar de TAB va con este servidor? (que traiga lo suyo y que no pida un Java más nuevo)
        public static bool ValeTab(string jar, string tipo, int java)
        {
            var q = tipo == "paper" ? "bukkit/BukkitTAB" : tipo == "fabric" ? "fabric/FabricTAB" : tipo == "forge" ? "forge/ForgeTAB" : "neoforge/NeoForgeTAB";
            using (var z = ZipFile.OpenRead(jar))
            {
                var e = z.GetEntry("me/neznamy/tab/platforms/" + q + ".class"); if (e == null || z.GetEntry("config/config.yml") == null) return false; var b = new byte[8]; using (var s = e.Open()) { int n = 0, k; while (n < 8 && (k = s.Read(b, n, 8 - n)) > 0) n += k; if (n < 8) return false; } if (b[6] * 256 + b[7] - 44 > java) return false;
                if (tipo == "fabric" && z.GetEntry("fabric.mod.json") is ZipArchiveEntry f) using (var l = new StreamReader(f.Open())) { var m = Regex.Match(l.ReadToEnd(), "\"java\"\\s*:\\s*\">=(\\d+)"); if (m.Success && int.Parse(m.Groups[1].Value) > java) return false; }
                return true;
            }
        }
        /// busca la versión más nueva de TAB que vaya con este servidor, la baja y la deja puesta
        public async Task PonerTab(CancellationToken ct = default)
        {
            if (!AdmiteTab) throw new Exception("este servidor es el normal y no admite TAB."); if (TieneTab) { EscribirTab(); return; }
            try
            {
                Dice("Buscando TAB para " + Minecraft.NombreTipo(F.Tipo) + " " + F.Mc + "…"); var l = await McWeb.Todas(TabId, F.Tipo, F.Mc, ct); var tmp = Path.Combine(Dir, "tab.jar"); bool puesto = false;
                foreach (var v in l.Take(6))
                {
                    if (v.Sha512 == "" || !McWeb.SitioDePack(v.Url)) continue; await McWeb.Archivo(v.Url, tmp, "sha512", v.Sha512, null, ct); bool vale; try { vale = ValeTab(tmp, F.Tipo, F.Java); } catch { vale = false; } finally { try { File.Delete(tmp); } catch { } }
                    if (vale) { Dice("Poniendo TAB…"); await Baja(TabId, "TAB", "unsupported", v, ct); puesto = true; break; }
                }
                if (!puesto) throw new Exception("TAB no tiene versión que vaya con " + Minecraft.NombreTipo(F.Tipo) + " " + F.Mc + ".");
                if (F.Tipo == "fabric" && !Tiene(FabricApi)) await Poner(await McWeb.Proyecto(FabricApi, ct), ct);
                EscribirTab(); Guardar();
            }
            finally { Dice(""); }
        }
        static string Yml(string t) => "'" + Regex.Replace(t ?? "", @"[\x00-\x1f\x7f]", "").Replace("'", "''") + "'";
        static List<string> Lineas_(string t) => (t ?? "").Replace("\r", "").Split('\n').Take(12).ToList();
        /// cambia en su config.yml solo lo nuestro: el texto de arriba y abajo, el ping y los nombres. Lo demás se respeta
        public static string ConfigTab(string yml, McFicha f)
        {
            var l = yml.Replace("\r", "").Split('\n').ToList(); var sale = new List<string>(); string bloque = ""; bool viejo = true, hecho = false; int ini = l.FindIndex(x => x.StartsWith("header-footer:")); if (ini >= 0) for (int i = ini + 1; i < l.Count && (l[i] == "" || l[i][0] == ' ' || l[i][0] == '#'); i++) if (Regex.IsMatch(l[i], @"^\s+designs:")) viejo = false;
            void Nuestro()
            {
                hecho = true; var s = viejo ? "  " : "      "; sale.Add("header-footer:"); sale.Add("  enabled: true"); if (!viejo) { sale.Add("  designs:"); sale.Add("    default:"); }
                foreach (var (k, t) in new[] { ("header", f.TabArriba), ("footer", f.TabAbajo) }) { sale.Add(s + k + ":"); foreach (var x in Lineas_(t)) sale.Add(s + "  - " + Yml(x)); } sale.Add("");
            }
            foreach (var x in l)
            {
                if (x != "" && x[0] != ' ' && x[0] != '#' && x[0] != '-') { bloque = x.Split(':')[0]; if (bloque == "header-footer") { Nuestro(); continue; } }
                if (bloque == "header-footer") { if (x.StartsWith("#")) { bloque = ""; sale.Add(x); } continue; }
                if (x.StartsWith("  enabled:")) { if (bloque == "tablist-name-formatting") { sale.Add("  enabled: " + Si(f.TabAdmins)); continue; } if (bloque == "playerlist-objective") { sale.Add("  enabled: " + Si(f.TabPing)); continue; } if (bloque == "scoreboard-teams") { sale.Add("  enabled: false"); continue; } }
                if (bloque == "placeholders" && x.StartsWith("  time-format:")) { sale.Add("  time-format: 'HH:mm'"); continue; }
                sale.Add(x);
            }
            if (!hecho) Nuestro(); return string.Join("\n", sale);
        }
        const string Nuestra = "# lo escribe c00lgui: los admins";
        /// deja TAB como se ha elegido y, si está encendido, que lo coja ya
        public void EscribirTab()
        {
            var jar = JarTab; if (jar == null) return; var r = Path.Combine(DirTab, "config.yml"); string de = null, us = null; if (File.Exists(r)) de = Leer(r);
            using (var z = ZipFile.OpenRead(jar)) { string E(string n) { var e = z.GetEntry("config/" + n); if (e == null) return null; using (var s = new StreamReader(e.Open(), Encoding.UTF8)) return s.ReadToEnd(); } de = de ?? E("config.yml") ?? throw new Exception("ese TAB no trae sus ajustes."); us = E("users.yml"); }
            Directory.CreateDirectory(DirTab); var enc = new UTF8Encoding(false); File.WriteAllText(r, ConfigTab(de, F), enc);
            var u = Path.Combine(DirTab, "users.yml"); var ya = File.Exists(u) ? Leer(u) : null;   // si la persona ha tocado el suyo a mano, no se toca
            if (ya == null || ya.StartsWith(Nuestra) || us != null && ya.Replace("\r", "").Trim() == us.Replace("\r", "").Trim()) File.WriteAllText(u, Nuestra + "\n" + string.Concat(F.Admins.Where(NombreBien).Select(n => n + ":\n  tabprefix: '&6★ &e'\n")), enc);
            if (Estado == "encendido" && tabDentro) Manda("tab reload");
        }
        bool tabDentro;   // TAB estaba puesto al encender: solo así entiende «tab reload»
        public bool TabEspera => Estado == "encendido" && TieneTab && !tabDentro;

        // ================= de normal a Paper =================
        /// el mismo mundo, con Paper: así admite TAB y plugins. Antes se guarda una copia
        public async Task PasarAPaper(CancellationToken ct = default)
        {
            if (Vivo) throw new Exception("primero apágalo."); if (F.Tipo != "vanilla") throw new Exception("esto es solo para el servidor normal.");
            if (!(await McWeb.Versiones("paper", ct)).Contains(F.Mc)) throw new Exception("Paper no tiene versión para Minecraft " + F.Mc + "."); if (Mundos().Length > 0) await Copiar(false); var tmp = Path.Combine(Dir, "paper");
            try
            {
                Borra(tmp); var a = await McWeb.Servidor("paper", F.Mc, "", tmp, "", Dice, ct); var ex = new List<string> { "-Dlog4j2.formatMsgNoLookups=true" }; var jar = Path.Combine(Juego, "server.jar"); if (File.Exists(jar)) File.Delete(jar); File.Move(Path.Combine(tmp, "server.jar"), jar); F.Tipo = "paper"; F.Arranca = a; F.Extra = ex; Guardar();
            }
            finally { Borra(tmp); Dice(""); }
        }
    }

    /// las caras de los jugadores
    public static class McCaras
    {
        static readonly Dictionary<string, Bitmap> hay = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase); static readonly HashSet<string> pedidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase); public static Func<string, Bitmap> Prueba; public static event Action Llega;
        /// la cara (8×8 puntos) o null si aún no ha llegado; entonces la pide una vez
        public static Bitmap Ya(string nombre, string uuid) { if (hay.TryGetValue(nombre, out var b)) return b; if (McServidor.Prueba) { b = Prueba?.Invoke(nombre); if (b != null) hay[nombre] = b; return b; } if (McServidor.NombreBien(nombre) && pedidas.Add(nombre)) _ = Pide(nombre, uuid ?? ""); return null; }
        static async Task Pide(string n, string uuid)
        {
            try
            {
                if (uuid == "") uuid = D.Str(D.Get(D.Dic(await Web.Json("https://api.mojang.com/users/profiles/minecraft/" + n)), "id")) ?? ""; uuid = uuid.Replace("-", ""); if (!Regex.IsMatch(uuid, "^[0-9a-fA-F]{32}$")) return;
                var p = D.Dic(await Web.Json("https://sessionserver.mojang.com/session/minecraft/profile/" + uuid)); var v = D.Arr(D.Get(p, "properties")).Select(D.Dic).Where(x => D.Str(D.Get(x, "name")) == "textures").Select(x => D.Str(D.Get(x, "value"))).FirstOrDefault(); if (v == null) return;
                var t = D.Dic(D.Get(D.Dic(D.Get(D.Dic(Web.Js.DeserializeObject(Encoding.UTF8.GetString(Convert.FromBase64String(v)))), "textures")), "SKIN")); var u = Regex.Match(D.Str(D.Get(t, "url")) ?? "", @"^https?://textures\.minecraft\.net/texture/([0-9a-fA-F]+)$"); if (!u.Success) return;
                var b = Cara(await Web.Bytes("https://textures.minecraft.net/texture/" + u.Groups[1].Value, null, 1 << 20)); if (b != null) { hay[n] = b; Llega?.Invoke(); }
            }
            catch (Exception ex) { if (!(ex is Web.Error)) App.Log("minecraft cara", ex); }   // sin cara sale su inicial
        }
        /// la cara de una skin de 64×64 (o 64×32): la cabeza y, encima, el gorro
        public static Bitmap Cara(byte[] png)
        {
            using (var m = new MemoryStream(png)) using (var s = new Bitmap(m))
            {
                if (s.Width < 64 || s.Height < 32) return null; int k = s.Width / 64; var b = new Bitmap(8, 8, PixelFormat.Format32bppArgb);
                for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) { var c = s.GetPixel((8 + x) * k, (8 + y) * k); var g = s.GetPixel((40 + x) * k, (8 + y) * k); b.SetPixel(x, y, g.A > 127 ? Color.FromArgb(255, g) : Color.FromArgb(255, c)); } return b;
            }
        }
    }
}
