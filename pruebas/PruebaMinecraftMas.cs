// Lo añadido el 27/12/2026 al servidor de Minecraft: jugadores, terminal, aspecto y TAB. Lo llama PruebaMinecraft (partes s, v, t, u, w).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static partial class PruebaMinecraft
    {
        static void Colores()
        {
            const string l = "&aHola &lgor<#000000>ab</#FFFFFF> & x"; var tr = McTexto.Partir(l); Ok(McTexto.Liso(l) == "Hola gorab & x" && tr[0].C.G == 255 && tr[1].E == FontStyle.Bold, "colores");
            var vj = McServidor.ConfigTab("header-footer:\n  enabled: true\n  header:\n    - 'a'\n# otro\nscoreboard-teams:\n  enabled: true\nmysql:\n  enabled: false", new McFicha { TabArriba = "x", TabAbajo = "y" });
            Ok(vj.Contains("  header:\n    - 'x'\n  footer:\n    - 'y'") && vj.Contains("scoreboard-teams:\n  enabled: false") && vj.Contains("mysql:\n  enabled: false") && vj.Contains("# otro"), "TAB viejo");
        }
        /// datos de los jugadores, vetar, bienvenida, reglas, reiniciar, apagarse solo
        static async Task Mas()
        {
            var s = Falso("tres"); s.F.Bienvenida = "&aHola \"{nombre}\""; s.F.Mensaje = "&aUna\n&bDos ñ"; s.F.Reglas["keepInventory"] = true; using (var b = new Bitmap(300, 90)) s.PonerIconoDe(b); await s.Encender(); Ok(await Esperar(() => s.Estado == "encendido", 30000), "tercero encendido " + s.Error);
            Ok(File.ReadAllText(Path.Combine(s.Juego, "server.properties")).Contains("motd=\\u00a7aUna\\n\\u00a7bDos \\u00f1"), "dos líneas y colores"); using (var i = Image.FromFile(s.Icono)) Ok(i.Width == 64 && i.Height == 64, "icono de 64");
            Ok(await Esperar(() => Ordenes(s).Contains("gamerule keepInventory true"), 3000), "reglas al encender"); s.PonRegla("playersSleepingPercentage", true); Ok(await Esperar(() => Ordenes(s).Contains("gamerule playersSleepingPercentage 0"), 3000), "regla al momento");
            s.Manda("entra Pepe"); Ok(await Esperar(() => s.Dentro.Contains("Pepe"), 3000) && s.Jugador("Pepe").Uuid.StartsWith("069a79f4"), "se sabe quién es: " + s.Jugador("Pepe").Uuid); Ok(await Esperar(() => Ordenes(s).Contains("tellraw Pepe {\"text\":\"§aHola \\\"Pepe\\\"\"}"), 3000), "bienvenida: " + Ordenes(s).Split('\n').FirstOrDefault(x => x.StartsWith("tellraw")));
            int antes = s.Lineas.Count; s.Preguntar("Pepe"); var j = s.Jugador("Pepe"); Ok(await Esperar(() => j.Mundo != "", 3000) && j.Vida == 14 && j.Comida == 17 && j.Nivel == 12 && j.Modo == 0 && j.Donde == "-121 64 0", $"datos: {j.Vida} {j.Comida} {j.Nivel} {j.Modo} [{j.Donde}] {j.Mundo}"); Ok(s.Lineas.Count == antes, "y no ensucian la terminal");
            s.Manda("raw [Server thread/INFO]: [Not Secure] <Pepe> hola a todos"); s.Manda("raw [Server thread/INFO]: Pepe was slain by Zombie"); s.Manda("raw [Server thread/INFO]: <Pepe> Pepe has the following entity data: 1.0f"); s.Manda("raw [Server thread/INFO]: Pepe has made the advancement [Stone Age]");
            Ok(await Esperar(() => s.Pasa.Any(x => x.texto.Contains("Stone Age")), 3000) && s.Pasa.Any(x => x.que == "chat" && x.texto == "Pepe: hola a todos") && s.Pasa.Any(x => x.texto == "Pepe ha muerto") && j.Vida == 14, "lo que ha pasado: " + string.Join(" | ", s.Pasa.Select(x => x.texto)));
            s.Vetar("Pepe", true); Ok(await Esperar(() => s.Vetados().Contains("Pepe") && s.Dentro.Count == 0, 3000), "expulsado"); s.Vetar("Pepe", false); Ok(await Esperar(() => s.Vetados().Count == 0, 3000), "perdonado"); Ok(s.Procesador != "" && s.Memoria.EndsWith("GB"), "gasta " + s.Memoria + " " + s.Procesador);
            int pid = s.Pid; s.Reiniciar(); Ok(await Esperar(() => s.Estado == "encendido" && s.Pid != pid && s.Pid != 0, 20000), "reiniciar"); s.F.ApagaSolo = 10; Ok(!s.MiraVacio(App.Ahora + 60000) && s.Estado == "encendido", "un minuto vacío: sigue"); s.Manda("entra Ana"); await Esperar(() => s.Dentro.Count == 1, 3000); Ok(!s.MiraVacio(App.Ahora + 700000), "con gente no se apaga");
            s.Manda("sale Ana"); await Esperar(() => s.Dentro.Count == 0, 3000); Ok(s.MiraVacio(App.Ahora + 700000), "vacío 11 minutos: se apaga"); Ok(await Esperar(() => s.Estado == "apagado", 9000) && s.Error == "", "y bien"); await Esperar(() => s.Haciendo == "", 9000); await Task.Delay(300); await s.Eliminar();
        }
        /// TAB de verdad: elige la que va con el Java de cada servidor y deja sus ajustes (los lee luego LeeYml, en minecraft.sh)
        static async Task T_()
        {
            async Task Uno(string tipo, string mc, int java)
            {
                var s = new McServidor(new McFicha { Id = tipo + mc, Nombre = "X", Tipo = tipo, Mc = mc, Java = java, TabArriba = "&a&lL'año: \"x\" #1\n<#FF2D95>a</#2DE2FF>", TabAbajo = "%ping%", TabPing = true, Admins = new List<string> { "Jefa_1" } }, Path.Combine(Dir, "tab", tipo + "-" + mc)); Directory.CreateDirectory(s.Juego);
                var e = await Falla(() => s.PonerTab()); Ok(e == "" && s.TieneTab, $"{tipo} {mc}: TAB {s.F.Mods.FirstOrDefault(m => m.Proyecto == McServidor.TabId)?.VersionNombre} {e}"); if (e != "") return; if (tipo == "fabric") Ok(s.Tiene(McServidor.FabricApi), "con Fabric API");
                var c = Directory.GetFiles(s.Juego, "config.yml", SearchOption.AllDirectories).Single(); var t = File.ReadAllText(c); s.F.TabAbajo = "otro"; s.EscribirTab(); Ok(File.ReadAllText(c) == t.Replace("- '%ping%'", "- 'otro'"), "al cambiarlo, solo cambia eso"); Ok(File.ReadAllText(Path.Combine(Path.GetDirectoryName(c), "users.yml")).Contains("Jefa_1:"), "admins");
                File.Copy(s.Jars().First(x => Path.GetFileName(x).StartsWith("TAB")), Path.Combine(s.Dir, "tab.jar"), true); File.Copy(c, Path.Combine(s.Dir, "config.yml"), true);
            }
            await Task.WhenAll(Uno("paper", "1.21.11", 21), Uno("paper", "1.8.8", 8), Uno("fabric", "1.20.1", 17), Uno("forge", "1.20.1", 17), Uno("neoforge", "1.21.1", 21), Uno("fabric", "1.21.1", 21));
            var f = new McServidor(new McFicha { Id = "f", Tipo = "forge", Mc = "1.19.2", Java = 17 }, Path.Combine(Dir, "tab", "no")); Directory.CreateDirectory(f.Juego); var q = await Falla(() => f.PonerTab()); Ok(q.Contains("no tiene versión") && !f.TieneTab, "si ninguna va, lo dice: " + q);
        }
        static async Task HastaNormas(McServidor s, string que, string busca) { File.Delete(Path.Combine(s.Juego, "eula.txt")); await s.Encender(); Ok(await Esperar(() => s.Estado == "apagado", 120000), "acaba"); var t = string.Join("\n", s.Lineas); Ok(Regex.IsMatch(t, busca) && t.ToLower().Contains("eula"), que + " y pide las normas. " + s.Error); File.WriteAllLines(Path.Combine(Sal, "consola_" + s.F.Tipo + ".txt"), s.Lineas); }
        /// con el servidor de verdad, hasta donde piden las normas: que TAB no lo rompa, y pasar de normal a Paper
        static async Task U() { var s = await Pon("fabric", "1.20.1", "", false); if (s == null) return; await s.PonerTab(); await HastaNormas(s, "Fabric carga TAB", @"- tab \d"); }
        static async Task W()
        {
            var s = await Pon("vanilla", "1.21.11", "", false); if (s == null) return; Directory.CreateDirectory(s.Mundo); File.WriteAllText(Path.Combine(s.Mundo, "level.dat"), "x"); await s.PasarAPaper(); Ok(s.F.Paper && s.LasCopias().Count == 1 && File.Exists(Path.Combine(s.Mundo, "level.dat")) && s.Haciendo == "", "pasa a Paper, con copia y el mismo mundo"); Directory.Delete(s.Mundo, true); await s.PonerTab(); await HastaNormas(s, "Paper arranca", "");
        }
        static async Task Pantallas(Form f, McServidor s)
        {
            McCaras.Prueba = n => n == "Pepe" ? Skin() : null; foreach (var o in new[] { "entra Ana_2", "raw [Server thread/INFO]: <Pepe> ¿alguien tiene hierro?", "raw [Server thread/WARN]: Can't keep up! Is the server overloaded?", "raw [Server thread/ERROR]: Fallo de prueba", "raw [Server thread/INFO]: Pepe has made the advancement [Stone Age]" }) s.Manda(o); await Esperar(() => s.Dentro.Count == 2, 3000); await Task.Delay(300); Foto(f, "p1_inicio");
            foreach (var (p, n) in new[] { ("gente", "p2"), ("consola", "p3"), ("aspecto", "p4"), ("opciones", "p5"), ("copias", "p6") }) { if (p == "copias") await s.Copiar(false); Minecraft.Ir("servidor", s, p); if (p == "gente") { s.Preguntar("Pepe"); await Task.Delay(500); } await Task.Delay(200); Foto(f, n + "_" + p); }
            Minecraft.Ir("servidor", s, "consola"); var ca = Todos(f).OfType<TextBox>().First(x => x.Name == "~orden"); ca.Text = "dia"; await Task.Delay(100); Foto(f, "p7_sugiere"); ca.Text = "time set day"; Clic("ENVIAR"); Ok(await Esperar(() => Ordenes(s).Contains("time set day"), 3000) && ca.Text == "", "la terminal manda"); ca.Text = "tp Pepe <x> <y> <z>"; Clic("ENVIAR"); Ok(ca.SelectedText == "<x>" && !Ordenes(s).Contains("<x>"), "si falta algo, lo marca");
            Clic("CHAT", 1); ca = Todos(f).OfType<TextBox>().First(x => x.Name == "~orden"); ca.Text = "hola gente"; Clic("ENVIAR"); Ok(await Esperar(() => Ordenes(s).Contains("say hola gente"), 3000), "modo chat"); Clic("ORDEN"); Clic("FALLOS"); await Task.Delay(100); var r = Todos(f).OfType<RichTextBox>().First().Text; Ok(r.Contains("Can't keep up") && !r.Contains("hierro"), "filtro de fallos"); Clic("TODO");
            Minecraft.Ir("servidor", s, "gente"); Todos(f).OfType<TextBox>().First(x => x.Name == "~invitar").Text = "Medio"; s.Manda("sale Ana_2"); await Esperar(() => s.Dentro.Count == 1, 3000); await Task.Delay(300); Ok(Todos(f).OfType<TextBox>().First(x => x.Name == "~invitar").Text == "Medio", "si sale alguien, no se borra lo que escribes"); Clic("64 ANTORCHAS"); Ok(await Esperar(() => Ordenes(s).Contains("give Pepe minecraft:torch 64"), 3000), "darle cosas");
            var su = Minecraft.Sugerencias("noche", "1.20.1", new List<string>()); Ok(su.Count > 0 && su[0].o == "time set night", "sugiere en español"); Ok(Minecraft.Sugerencias("gamemode c", "1.20.1", new List<string> { "Pepe" })[0].o == "gamemode creative Pepe", "y con los nombres");
            var tb = Falso("Con TAB", "paper"); Directory.CreateDirectory(tb.CarpetaMods); using (var z = new ZipArchive(new FileStream(Path.Combine(tb.CarpetaMods, "TAB.jar"), FileMode.Create), ZipArchiveMode.Create)) using (var q = new StreamWriter(z.CreateEntry("config/config.yml").Open())) q.Write("header-footer:\n  enabled: true\n  designs:\n    default:\n      header:\n        - 'a'\n");
            tb.F.Mods.Add(new McMod { Proyecto = McServidor.TabId, Nombre = "TAB", Archivo = "TAB.jar" }); tb.Admin("Jefa_1", true); tb.Invitar("Pepe", true); Minecraft.Ir("servidor", tb, "aspecto"); foreach (var mo in Minecraft.Modelos) { Clic(mo.n); await Task.Delay(100); Foto(f, "t_" + mo.n); } Ok(File.ReadAllText(Path.Combine(tb.Juego, "plugins", "TAB", "config.yml")).Contains("> Con TAB_"), "el modelo se escribe");
            var ar = Todos(f).OfType<TextBox>().First(x => x.Multiline); ar.Text = "&bMi texto\r\n\r\nfin"; Ok(await Esperar(() => File.ReadAllText(Path.Combine(tb.Juego, "plugins", "TAB", "config.yml")).Contains("'&bMi texto'\n        - ''\n        - 'fin'"), 3000), "lo escrito a mano se guarda solo"); Minecraft.Ir("servidor", s);
        }
        static Bitmap Skin() { var b = new Bitmap(8, 8); for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) b.SetPixel(x, y, y < 2 || y == 2 && (x == 0 || x == 7) ? Color.FromArgb(70, 44, 24) : y == 4 && (x == 1 || x == 6) ? Color.White : y == 4 && (x == 2 || x == 5) ? Color.FromArgb(80, 60, 160) : y == 6 && x > 1 && x < 6 ? Color.FromArgb(120, 60, 50) : Color.FromArgb(200, 150, 120)); return b; }
    }
}
