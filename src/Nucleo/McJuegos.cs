// =====================================================================
//  McJuegos: los extras del servidor de Minecraft (27/12/2026, «métele más extras»). Casi todo son órdenes del juego: valen en el normal.
//   - Marcador a un lado (muertes, bichos, duelos, nivel) y las vidas en el tabulador.  - Tamaño del mundo, con el centro en un jugador.
//   - Kit para quien entra por primera vez, anuncios cada rato, copia cada rato con gente dentro.
//   - Récords: lee las estadísticas que ya guarda el mundo (world\stats, o world\players\stats en las nuevas).
//   - En grande, cuenta atrás, regalos.   - Mundo nuevo (guardando antes el de ahora).
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Exe
{
    public class McBoton { public string N = "", O = ""; }
    /// lo que ha hecho cada uno en este mundo
    public class McRecord { public string Uuid = "", Nombre = ""; public double Horas, Muertes, Bichos, Duelos, Diamantes, Bloques, Km; }

    public partial class McServidor
    {
        bool Desde(string v) => McWeb.Comparar(F.Mc, v) >= 0;
        string Txt(string t, string color = "") { var d = new Dictionary<string, object> { ["text"] = McTexto.Parrafos(t) }; if (color != "") d["color"] = color; return Js.Serialize(d); }

        // ================= para todos =================
        public bool SabeTitulos => Desde("1.8");
        public void EnGrande(string t) { if (SabeTitulos) Manda("title @a title " + Txt(t)); else Manda("say " + t); }
        bool contando;
        /// 5, 4, 3, 2, 1, ¡YA!
        public async void CuentaAtras(int n = 5)
        {
            if (contando || Estado != "encendido") return; contando = true; try { if (SabeTitulos) Manda("title @a times 0 25 5"); for (int i = n; i > 0 && Estado == "encendido"; i--) { EnGrande((i <= 1 ? "&c" : i <= 3 ? "&e" : "&f") + i); await Task.Delay(1000); } if (Estado == "encendido") { EnGrande("&a&l¡YA!"); await Task.Delay(1500); if (SabeTitulos) Manda("title @a reset"); } } catch (Exception ex) { App.Log("minecraft cuenta", ex); } finally { contando = false; }
        }
        static readonly (string id, int c, string n)[] Regalos_ = { ("diamond", 3, "3 diamantes"), ("golden_apple", 2, "2 manzanas de oro"), ("cooked_beef", 16, "16 filetes"), ("ender_pearl", 4, "4 perlas"), ("cake", 1, "una tarta"), ("emerald", 8, "8 esmeraldas"), ("experience_bottle", 16, "16 botellas de experiencia"), ("tnt", 5, "5 de TNT. Con cuidado"), ("saddle", 1, "una silla de montar"), ("name_tag", 1, "una etiqueta") };
        public string Regalo() { var (id, c, n) = Regalos_[App.Rnd.Next(Regalos_.Length)]; Manda("give @a minecraft:" + id + " " + c); Manda("say Regalo para todos: " + n + "."); return n; }

        // ================= kits =================
        public static readonly (string id, string n, string cosas)[] Kits =
        {
            ("comida", "COMIDA", "bread 32|cooked_beef 16"), ("piedra", "PIEDRA", "stone_sword 1|stone_pickaxe 1|stone_axe 1|stone_shovel 1|bread 16|torch 16"),
            ("hierro", "HIERRO", "iron_sword 1|iron_pickaxe 1|iron_axe 1|iron_shovel 1|iron_helmet 1|iron_chestplate 1|iron_leggings 1|iron_boots 1|cooked_beef 32|torch 32"),
            ("diamante", "DIAMANTE", "diamond_sword 1|diamond_pickaxe 1|diamond_axe 1|diamond_shovel 1|diamond_helmet 1|diamond_chestplate 1|diamond_leggings 1|diamond_boots 1|golden_apple 4|cooked_beef 64|torch 64"),
        };
        public void DarKit(string n, string kit) { if (!NombreBien(n)) return; var k = Kits.FirstOrDefault(x => x.id == kit); if (k.id == null) return; foreach (var c in k.cosas.Split('|')) Manda("give " + n + " minecraft:" + c); }
        void KitNuevo(string n) { if (F.Kit == "" || Esta(F.KitDados, n)) return; F.KitDados.Add(n); Guardar(); Task.Delay(Prueba ? 100 : 2500).ContinueWith(_ => Ui(() => { if (Dentro.Contains(n)) DarKit(n, F.Kit); else { F.KitDados.Remove(n); Guardar(); } })); }

        // ================= el marcador =================
        public static readonly (string id, string n, string mide, string titulo, string desde)[] Marcadores = { ("muertes", "MUERTES", "deathCount", "Muertes", "1.5"), ("bichos", "BICHOS MATADOS", "totalKillCount", "Bichos matados", "1.5"), ("duelos", "DUELOS GANADOS", "playerKillCount", "Duelos ganados", "1.5"), ("nivel", "NIVEL", "level", "Nivel", "1.9") };
        void Objetivo(string id, string mide, string titulo) => Manda("scoreboard objectives add c00l_" + id + " " + mide + " " + (Desde("1.13") ? Txt(titulo, "gold") : titulo));
        void MandaMarcador() { var m = Marcadores.FirstOrDefault(x => x.id == F.Marcador); if (m.id != null && Desde(m.desde)) { Objetivo(m.id, m.mide, m.titulo); Manda("scoreboard objectives setdisplay sidebar c00l_" + m.id); } }
        void MandaVidas() { Objetivo("vida", "health", "Vida"); if (Desde("1.13")) Manda("scoreboard objectives modify c00l_vida rendertype hearts"); Manda("scoreboard objectives setdisplay list c00l_vida"); }
        public void PonMarcador(string id) { F.Marcador = id; Guardar(); if (Estado != "encendido") return; if (id == "") Manda("scoreboard objectives setdisplay sidebar"); else MandaMarcador(); }
        public void PonVidas(bool si) { F.VidasTab = si; Guardar(); if (Estado != "encendido") return; if (si) MandaVidas(); else Manda("scoreboard objectives setdisplay list"); }

        // ================= el tamaño del mundo =================
        public const int SinBorde = 59999968;
        /// lado = bloques de lado a lado (0 = sin límite); centro = el jugador que está en medio
        public void PonBorde(int lado, string centro) { if (Estado != "encendido" || lado > 0 && !NombreBien(centro)) return; if (lado > 0) Manda(Desde("1.13") ? "execute at " + centro + " run worldborder center ~ ~" : "execute " + centro + " ~ ~ ~ worldborder center ~ ~"); Manda("worldborder set " + (lado > 0 ? lado : SinBorde)); F.Borde = lado; Guardar(); }

        // ================= cada rato: anuncios y copias =================
        int anuncioDe, copiaDe, cualAnuncio;
        public string[] LosAnuncios => (F.Anuncios ?? "").Replace("\r", "").Split('\n').Select(x => x.Trim()).Where(x => x != "").ToArray();
        void AlEncenderExtras() { anuncioDe = copiaDe = App.Ahora; if (F.Marcador != "") MandaMarcador(); if (F.VidasTab) MandaVidas(); }
        /// lo llama Vigila cada 45 s. Con el servidor vacío no hace nada
        public void MiraRato(int ahora)
        {
            if (Estado != "encendido") return; if (Dentro.Count == 0) { anuncioDe = ahora; return; } var an = LosAnuncios;
            if (F.CadaAnuncio > 0 && an.Length > 0 && unchecked(ahora - anuncioDe) >= F.CadaAnuncio * 60000) { anuncioDe = ahora; var t = an[cualAnuncio++ % an.Length]; if (Desde("1.7.2")) Manda("tellraw @a " + Txt(t)); else Manda("say " + t); }
            if (F.CopiaCada > 0 && Haciendo == "" && unchecked(ahora - copiaDe) >= F.CopiaCada * 60000) { copiaDe = ahora; _ = CopiaRato(); }
        }
        async Task CopiaRato() { try { await Copiar(true, "rato "); } catch (Exception ex) { Apunta("aviso", "No he podido hacer la copia: " + Red.Explicar(ex)); if (!(ex is McWeb.SinSitio)) App.Log("minecraft copia", ex); } }

        // ================= récords =================
        string[] DirStats => new[] { Path.Combine(Mundo, "stats"), Path.Combine(Mundo, "players", "stats") };
        /// uno por jugador que haya entrado en este mundo
        public List<McRecord> Records()
        {
            var l = new List<McRecord>(); var nombres = new Dictionary<string, string>(F.Nombres, StringComparer.OrdinalIgnoreCase); UuidDe("x"); if (uuids != null) foreach (var p in D.Arr(LeeCache())) { var x = D.Dic(p); var u = D.Str(D.Get(x, "uuid")); var n = D.Str(D.Get(x, "name")); if (u != null && NombreBien(n)) nombres[u] = n; }
            foreach (var r in DirStats.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.json")).GroupBy(Path.GetFileName).Select(g => g.OrderByDescending(File.GetLastWriteTimeUtc).First()))
                try { var u = Path.GetFileNameWithoutExtension(r); var x = Record(Js.DeserializeObject(Leer(r))); x.Uuid = u; x.Nombre = nombres.TryGetValue(u, out var n) ? n : ""; if (x.Nombre != "") l.Add(x); } catch (Exception ex) { App.Log("minecraft récord", ex); }
            return l;
        }
        object LeeCache() { try { var r = Path.Combine(Juego, "usercache.json"); return File.Exists(r) ? Js.DeserializeObject(Leer(r)) : null; } catch { return null; } }
        /// el archivo de un jugador, en cualquiera de sus formas (desde la 1.13 va por apartados; antes, todo suelto)
        public static McRecord Record(object json)
        {
            var d = D.Dic(json); var s = D.Dic(D.Get(d, "stats")); var r = new McRecord(); double N(object o) { try { return o == null ? 0 : Convert.ToDouble(o, System.Globalization.CultureInfo.InvariantCulture); } catch { return 0; } }
            if (s != null)
            {
                var c = D.Dic(D.Get(s, "minecraft:custom")) ?? new Dictionary<string, object>(); var m = D.Dic(D.Get(s, "minecraft:mined")) ?? new Dictionary<string, object>(); double C(string k) => N(D.Get(c, "minecraft:" + k)); double t = C("play_time"); if (t == 0) t = C("play_one_minute"); r.Horas = t / 72000; r.Muertes = C("deaths"); r.Bichos = C("mob_kills"); r.Duelos = C("player_kills");
                r.Km = c.Where(k => k.Key.EndsWith("_one_cm") && !k.Key.EndsWith("fall_one_cm")).Sum(k => N(k.Value)) / 100000; r.Bloques = m.Values.Sum(N); r.Diamantes = m.Where(k => k.Key.EndsWith("diamond_ore")).Sum(k => N(k.Value));
            }
            else if (d != null)
            {
                double C(string k) => N(D.Get(d, "stat." + k)); r.Horas = C("playOneMinute") / 72000; r.Muertes = C("deaths"); r.Bichos = C("mobKills"); r.Duelos = C("playerKills"); r.Km = d.Where(k => k.Key.EndsWith("OneCm") && k.Key != "stat.fallOneCm").Sum(k => N(k.Value)) / 100000;
                r.Bloques = d.Where(k => k.Key.StartsWith("stat.mineBlock.")).Sum(k => N(k.Value)); r.Diamantes = d.Where(k => k.Key.StartsWith("stat.mineBlock.") && k.Key.EndsWith("diamond_ore")).Sum(k => N(k.Value));
            }
            return r;
        }

        // ================= EssentialsX =================
        public const string Essentials = "hXiIvTyT", LuckPerms = "Vebnzrzj";
        /// de fábrica solo deja /home y /tpa a los admins: con esto valen para todos (su lista «player-commands»). Si ya hay ajustes o LuckPerms, no se toca
        public bool EssentialsParaTodos()
        {
            var jar = F.Mods.Where(m => m.Proyecto == Essentials).Select(m => Path.Combine(CarpetaMods, m.Archivo)).FirstOrDefault(File.Exists); var r = Path.Combine(Juego, "plugins", "Essentials", "config.yml"); if (jar == null || File.Exists(r) || Tiene(LuckPerms)) return false;
            string t; using (var z = ZipFile.OpenRead(jar)) { var e = z.GetEntry("config.yml"); if (e == null) return false; using (var l = new StreamReader(e.Open(), System.Text.Encoding.UTF8)) t = l.ReadToEnd(); }
            var n = Regex.Replace(t, @"(?m)^use-bukkit-permissions: true", "use-bukkit-permissions: false"); if (n == t) return false; Directory.CreateDirectory(Path.GetDirectoryName(r)); File.WriteAllText(r, n, new System.Text.UTF8Encoding(false)); return true;
        }

        // ================= mundo nuevo =================
        /// el de ahora se guarda como copia y se empieza otro (con esa semilla, o al azar)
        public async Task MundoNuevo(string semilla)
        {
            if (Vivo) throw new Exception("primero apágalo."); if (Mundos().Length > 0) await Copiar(false); try { Dice("Quitando el mundo de antes…"); await Task.Run(() => { foreach (var m in Mundos()) Borra(Path.Combine(Juego, m)); }); F.Semilla = (semilla ?? "").Trim(); F.Borde = 0; F.KitDados.Clear(); Guardar(); } finally { Dice(""); }
        }
    }
}
