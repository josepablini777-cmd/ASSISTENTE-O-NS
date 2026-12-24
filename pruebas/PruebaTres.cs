// Prueba de «¿A qué juego?», «Windows sin anuncios» y «Traductor». Partes (EXE_TRES_PARTE):
// r = ruleta (disco de mentira) · l = qué juegos encuentra en este PC (solo leer, no abre nada) · w = anuncios (clave de registro de mentira) · t = traducir una pantalla de mentira y frases
// i = bajar el traductor de verdad (42 MB), cancelar y borrar · f = fotos de las tres ventanas con varias skins, botones y voz
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Exe.Pruebas
{
    public static class PruebaTres
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "tres"), F = Path.Combine(Path.GetTempPath(), "falso"), Parte = Environment.GetEnvironmentVariable("EXE_TRES_PARTE") ?? "f";
        static readonly List<string> log = new List<string>(); static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(40); } return true; }
        static void Foto(Form f, string n) { f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static Button Bot(Form f, string t) => f.Controls.OfType<Button>().First(b => b.Text.Contains(t));
        static void Clic(Form f, string t) => typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Bot(f, t), new object[] { EventArgs.Empty });

        // ---------- ruleta ----------
        static void Disco_()
        {
            var st = F + @"\Program Files (x86)\Steam\"; var col = new[] { Color.Firebrick, Color.SeaGreen, Color.RoyalBlue, Color.DarkOrange, Color.Purple }; int i = 0;
            void J(string id, string n, int dias, bool foto)
            {
                Directory.CreateDirectory(st + @"steamapps\common\j" + id); File.WriteAllText(st + "steamapps\\appmanifest_" + id + ".acf", "\"appid\"\t\"" + id + "\"\n\"name\"\t\"" + n + "\"\n\"installdir\"\t\"j" + id + "\"\n\"LastPlayed\"\t\"" + (dias < 0 ? 0 : DateTimeOffset.Now.AddDays(-dias).ToUnixTimeSeconds()) + "\"\n");
                if (!foto) return; var d = st + @"appcache\librarycache\" + id; Directory.CreateDirectory(d); using (var b = new Bitmap(300, 450)) { using (var g = Graphics.FromImage(b)) using (var fu = new Font("Arial", 34, FontStyle.Bold)) { g.Clear(col[i++ % 5]); g.DrawString(n, fu, Brushes.White, new RectangleF(20, 150, 260, 280)); } b.Save(d + @"\library_600x900.jpg", System.Drawing.Imaging.ImageFormat.Jpeg); }
            }
            J("11", "Dinosaurios", 200, true); J("22", "Naves", 2, true); J("33", "Granja", 0, true); J("44", "El juego con el nombre más largo que se le ha ocurrido nunca a nadie en el mundo", -1, false); J("55", "Coches", 800, true); J("66", "Proton Experimental", 1, false); J("228980", "Steamworks Common", 1, false); Directory.CreateDirectory(F + @"\XboxGames\Caballeros");
        }
        static async Task Rul()
        {
            Herramientas.Abrir("ruleta", null); var f = Ruleta.Ventana; f.Location = new Point(-5000, 50); Ok(await Esperar(() => !Ruleta.Mirando && Ruleta.Juegos != null, 8000), "mira los juegos"); await Task.Delay(100);
            Ok(Ruleta.Juegos.Count == 6 && !Ruleta.Juegos.Any(j => j.Nombre.Contains("Proton") || j.Nombre.Contains("Steamworks")), "6 juegos, sin Proton ni Steamworks: " + string.Join(", ", Ruleta.Juegos.Select(j => j.Nombre.Split(' ')[0]))); Foto(f, "r_parada");
            Ruleta.Jugar(); Ok(Ruleta.UltimoAbierto == "", "sin girar, JUGAR no hace nada"); Clic(f, "GIRAR"); Ok(Ruleta.Girando, "gira"); await Task.Delay(700); Foto(f, "r_girando"); Ruleta.Jugar(); Ok(Ruleta.UltimoAbierto == "", "girando tampoco"); Ok(await Esperar(() => !Ruleta.Girando, 6000) && Ruleta.Elegido != null, "para: " + Ruleta.Elegido?.Nombre); Foto(f, "r_sale");
            Ok(f.Controls.OfType<Ruleta.Carrete>().First().EnMedio == Ruleta.Elegido, "lo que hay en medio es lo que dice"); 
            App.Aj.Epilepsia = true; var cuenta = new Dictionary<string, int>(); Disco.Juego antes = Ruleta.Elegido; bool rep = false;
            for (int i = 0; i < 300; i++) { Ruleta.Girar(); if (Ruleta.Girando) { Ok(false, "con epilepsia no debe girar"); break; } if (Ruleta.Elegido == antes) rep = true; antes = Ruleta.Elegido; cuenta[antes.Nombre] = cuenta.TryGetValue(antes.Nombre, out var c) ? c + 1 : 1; if (f.Controls.OfType<Ruleta.Carrete>().First().EnMedio != antes) Ok(false, "no cuadra"); }
            Ok(!rep, "nunca el mismo dos veces"); Ok(cuenta.Count == 6 && cuenta.Values.Min() > 25, "salen todos parecido: " + string.Join(" ", cuenta.Values));
            while (Ruleta.Elegido.Nombre != "Dinosaurios") Ruleta.Girar(); Ok(Ruleta.Hace(Ruleta.Elegido) == "hace 6 meses que no lo tocas", Ruleta.Hace(Ruleta.Elegido)); Clic(f, "JUGAR"); Ok(Ruleta.UltimoAbierto == "steam://rungameid/11", "abre por Steam: " + Ruleta.UltimoAbierto);
            while (Ruleta.Elegido.Nombre != "Caballeros") Ruleta.Girar(); Clic(f, "VER SU CARPETA"); Ok(Ruleta.UltimoAbierto.EndsWith(@"XboxGames\Caballeros"), "el que no sé abrir: su carpeta"); Foto(f, "r_carpeta");
            Clic(f, "NO ME LO PONGAS"); Ok(Ruleta.Bombo.Count == 5 && App.Aj.RulNo == "Caballeros" && Ruleta.Elegido == null, "quitado"); Clic(f, "OLVIDADOS"); Ok(string.Join("|", Ruleta.Bombo.Select(j => j.Nombre.Split(' ')[0]).OrderBy(x => x)) == "Coches|Dinosaurios|El", "olvidados: los de más de 1 mes o nunca"); while (!(Ruleta.Elegido?.Nombre.StartsWith("El ") ?? false)) Ruleta.Girar(); Foto(f, "r_largo"); Clic(f, "NO ME LO PONGAS"); Ok(Ruleta.Bombo.Count == 2, "quedan 2"); Foto(f, "r_quitados"); Clic(f, "DEVOLVER LOS 2"); Clic(f, "TODOS"); Ok(Ruleta.Bombo.Count == 6 && App.Aj.RulNo == "", "vuelven");
            App.Aj.RulNo = string.Join("|", Ruleta.Juegos.Skip(1).Select(j => j.Nombre)); Ruleta.Girar(); Ruleta.Girar(); Ok(Ruleta.Elegido == Ruleta.Juegos[0], "con uno solo, sale ese"); App.Aj.RulNo = string.Join("|", Ruleta.Juegos.Select(j => j.Nombre)); Clic(f, "OLVIDADOS"); Ruleta.Girar(); Foto(f, "r_ninguno"); App.Aj.RulNo = ""; App.Aj.Epilepsia = false; Clic(f, "TODOS"); Ruleta.Girar(); Ruleta.CerrarTodo(); await Task.Delay(300); Ok(true, "cerrar girando no rompe");
        }
        static void Mirar() { { var s = Stopwatch.StartNew(); var de = (Rectangle)typeof(Traductor).GetMethod("Delante", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null); using (var b = (Bitmap)typeof(Traductor).GetMethod("Sacar", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { de })) Ok(b.Width == de.Width && de.Width >= 80, "foto de lo que hay delante (no se guarda): " + de.Size + " en " + s.ElapsedMilliseconds + " ms, negra " + typeof(Traductor).GetMethod("Negra", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { b })); } foreach (var j in Disco.BuscarJuegos().Where(j => !j.Programa)) L($"{j.De,-10} {j.Nombre}  ->  {(j.Jugar == "" ? "(menú Inicio o carpeta)" : j.Jugar)}  {(j.Foto != "" ? "con carátula" : "")}  {Ruleta.Hace(j)}"); }

        // ---------- anuncios ----------
        static string Reg => Environment.GetEnvironmentVariable("EXE_WIN_REG");
        static string Volcar() { var l = new List<string>(); void V(string k) { using (var r = Registry.CurrentUser.OpenSubKey(k)) { if (r == null) return; foreach (var n in r.GetValueNames()) l.Add(k + "\\" + n + "=" + r.GetValueKind(n) + ":" + r.GetValue(n)); foreach (var s in r.GetSubKeyNames()) V(k + "\\" + s); } } V(Reg); return string.Join("\n", l.OrderBy(x => x)); }
        static void Win()
        {
            if (string.IsNullOrEmpty(Reg) || !Reg.StartsWith(@"Software\c00lgui_prueba")) { Ok(false, "sin clave de mentira no se prueba"); return; }
            Registry.CurrentUser.DeleteSubKeyTree(Reg, false); string De() { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager")) return k == null ? "" : string.Join("|", k.GetValueNames().OrderBy(x => x).Select(n => n + "=" + k.GetValue(n))); } var real = De();
            using (var k = Registry.CurrentUser.CreateSubKey(Reg + @"\ContentDeliveryManager")) { k.SetValue("SilentInstalledAppsEnabled", 1); k.SetValue("PreInstalledAppsEnabled", 0); k.SetValue("SoftLandingEnabled", 0); k.SetValue("SubscribedContent-338389Enabled", 0); k.SetValue("RotatingLockScreenOverlayEnabled", "raro"); k.SetValue("Otra", 7); }
            using (var k = Registry.CurrentUser.CreateSubKey(Reg + @"\Privacy")) k.SetValue("TailoredExperiencesWithDiagnosticDataEnabled", 2); var antes = Volcar();
            Herramientas.Abrir("limpio", null); var f = WindowsLimpio.Ventana; f.Location = new Point(-5000, 50); Ok(WindowsLimpio.Fuera == 1 && Volcar() == antes, "al abrir solo mira: 1 quitado de serie"); Foto(f, "w_antes"); Clic(f, "COMO ESTABA"); Ok(Volcar() == antes, "sin copia, no toca nada");
            Clic(f, "QUITARLO TODO"); Ok(WindowsLimpio.Fuera == WindowsLimpio.Todo.Length, "todo quitado"); Ok(Volcar().Contains("RotatingLockScreenOverlayEnabled=String:raro") && Volcar().Contains("Otra=DWord:7"), "lo que no es suyo o es raro, ni tocarlo"); Foto(f, "w_todo"); Clic(f, "TODO QUITADO"); Clic(f, "COMO ESTABA"); Ok(Volcar() == antes, "DEJAR COMO ESTABA: exactamente igual" + (Volcar() == antes ? "" : "\n" + antes + "\n---\n" + Volcar())); Ok(!WindowsLimpio.HayCopia, "y la copia se tira");
            var i = f.Controls.OfType<Interruptor>().ToList(); i[1].Checked = true; Ok(WindowsLimpio.Quitado(WindowsLimpio.Todo[1]) && WindowsLimpio.Fuera == 2, "uno a uno"); i[1].Checked = false; Ok(Volcar() == antes, "y vuelve igual"); i[2].Checked = false; Ok(!WindowsLimpio.Quitado(WindowsLimpio.Todo[2]), "uno que ya venía quitado se puede encender"); Clic(f, "COMO ESTABA"); Ok(Volcar() == antes, "y luego como estaba");
            WindowsLimpio.QuitarTodo(); var copia = Path.Combine(Environment.GetEnvironmentVariable("EXE_WIN_DIR"), "antes.json"); File.WriteAllText(copia, "{roto"); var ya = Volcar(); Clic(f, "COMO ESTABA"); Ok(Volcar() == ya && File.Exists(copia), "copia rota: no toca nada y lo dice"); i[0].Checked = false; Ok(Volcar() == ya, "ni cambia nada nuevo"); Foto(f, "w_roto"); File.Delete(Path.Combine(Path.GetTempPath(), "exe_errores.txt")); Ok(De() == real, "el Windows de verdad, sin tocar"); Registry.CurrentUser.DeleteSubKeyTree(Reg, false);
        }

        // ---------- traductor ----------
        static Bitmap Juego(int w, int h)
        {
            var b = new Bitmap(w, h); using (var g = Graphics.FromImage(b)) { using (var fo = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(40, 60, 90), Color.FromArgb(15, 20, 30), 90f)) g.FillRectangle(fo, 0, 0, w, h); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var t = new Font("Georgia", 40, FontStyle.Bold, GraphicsUnit.Pixel)) using (var m = new Font("Arial", 28, FontStyle.Bold, GraphicsUnit.Pixel)) using (var d = new Font("Verdana", 24, GraphicsUnit.Pixel)) using (var p = new Font("Arial", 15, GraphicsUnit.Pixel))
                {
                    g.DrawString("THE LOST KINGDOM", t, Brushes.Gold, 90, 60); int y = 190; foreach (var x in new[] { "New Game", "Continue", "Settings", "Quit to Desktop" }) { g.DrawString(x, m, Brushes.White, 90, y); y += 58; }
                    g.FillRectangle(Brushes.Black, 200, h - 260, w - 400, 180); g.DrawString("You should not have come here, traveler. The bridge\nto the north is broken and the wolves are hungry.\nTake this sword. You will need it.", d, Brushes.White, 230, h - 235);
                    g.DrawString("Press E to open the door", p, Brushes.LightGray, w - 330, 330); g.DrawString("Health 87/100", p, Brushes.LightGreen, w - 200, 40); g.FillRectangle(Brushes.Beige, w - 520, 120, 460, 110); g.DrawString("Quest: Find the old man's key", d, Brushes.SaddleBrown, w - 505, 155);
                } } return b;
        }
        static async Task Tra()
        {
            Ok(TraductorMotor.Lista("en") && TraductorMotor.Lista("ja"), "modelos de prueba: inglés y japonés"); L("lector: latino " + LectorOcr.Hay("latino") + ", japonés " + LectorOcr.Hay("ja")); int t = Environment.TickCount; var r = await TraductorMotor.Traducir("en", new[] { "Take this sword. You will need it.", "NEW GAME", "The save file is corrupted." }); L($"primera vez {unchecked(Environment.TickCount - t)} ms: " + string.Join(" | ", r)); Ok(r.Length == 3 && r[0].ToLower().Contains("espada") && r[1] == r[1].ToUpper(), "inglés");
            t = Environment.TickCount; r = await TraductorMotor.Traducir("ja", new[] { "この剣を持って行け。北の橋は壊れている。", "セーブデータが壊れています。", "新しいゲームを始める", "体力が足りない！" }); L($"japonés {unchecked(Environment.TickCount - t)} ms: " + string.Join(" | ", r)); Ok(r[0].ToLower().Contains("espada"), "japonés");
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
            {
                Traductor.PruebaFoto = () => Juego(w, h); var ta = Traductor.Ya(); Ok(Traductor.Vista != null, "la vista sale al momento"); await ta; var v = Traductor.Vista; L($"{w}x{h}: " + Traductor.Ultimo); if (v?.Trozos == null) { Ok(false, "sin textos"); continue; }
                foreach (var x in v.Trozos) L("   " + x.Texto + "  =>  " + x.En + "   " + Rectangle.Round(x.Caja)); var to = string.Join("\n", v.Trozos.Select(x => x.Texto)); Ok(v.Trozos.Any(x => x.Texto.Contains("Continue") && !x.Texto.Contains("Settings")), "el menú, cada opción por su lado"); Ok(v.Trozos.Any(x => x.En == "Salir al escritorio"), "la chuleta de los menús"); Ok(v.Trozos.Any(x => x.Texto.Contains("bridge to the north")), "la frase partida en dos líneas, junta"); Foto(v, "t_" + w); 
                void Pulsa(string n) { var q = (Rectangle)typeof(VistaTraducida).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(v); typeof(Control).GetMethod("OnMouseDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(v, new object[] { new MouseEventArgs(MouseButtons.Left, 1, q.X + q.Width / 2, q.Y + q.Height / 2, 0) }); }
                Pulsa("rVer"); Foto(v, "t_" + w + "_original"); Ok(Traductor.Vista == v, "VER ORIGINAL no la cierra"); await Traductor.Ya(); Ok(Traductor.Vista == null && v.IsDisposed, "la misma tecla la quita");
            }
            Traductor.PruebaFoto = () => new Bitmap(800, 600); await Traductor.Ya(); Ok(Traductor.Ultimo == "negra", "pantalla negra: lo dice"); Foto(Traductor.Vista, "t_negra"); Ok(await Esperar(() => Traductor.Vista == null, 6000), "y se va sola"); Traductor.PruebaFoto = () => { var b = new Bitmap(800, 600); using (var g = Graphics.FromImage(b)) g.Clear(Color.Olive); return b; }; await Traductor.Ya(); Ok(Traductor.Ultimo == "nada", "sin texto: lo dice"); Traductor.Quitar();
            Traductor.PruebaFoto = () => Juego(1280, 720); var tb = Traductor.Ya(); Traductor.Quitar(); await tb; Ok(Traductor.Vista == null, "quitarla a medias no rompe"); var pr = (await Ahorro.Partes()).FirstOrDefault(x => x.Nombre == "Traductor"); Ok(pr != null, "sale en Qué gasta: " + (pr == null ? "" : pr.MB.ToString("0") + " MB")); TraductorMotor.CerrarMs = 500; Ok(await Esperar(() => !TraductorMotor.Vivo, 9000), "se cierra solo si no se usa"); r = await TraductorMotor.Traducir("en", new[] { "Hello, my friend." }); Ok(r[0].Contains("amig"), "y vuelve: " + r[0]);
        }
        static async Task Ins()
        {
            var e = Extensiones.De("traducir"); Ok(!Extensiones.Lista(e) && Extensiones.Mb(e) > 30, "no está: " + Extensiones.Mb(e) + " MB"); Herramientas.Abrir("traductor", null); var f = Traductor.Ventana; f.Location = new Point(-5000, 50); Foto(f, "i_antes"); Clic(f, "BAJAR EL INGL"); Ok(await Esperar(() => TraductorMotor.Pct > 0.2, 40000), "baja"); await Task.Delay(400); Foto(f, "i_bajando"); Clic(f, "PARAR"); Ok(await Esperar(() => TraductorMotor.Instalando == "", 5000) && !TraductorMotor.Lista("en"), "se para");
            Clic(f, "BAJAR EL INGL"); Ok(await Esperar(() => TraductorMotor.Instalando == "" && TraductorMotor.Lista("en"), 60000), "instalado, con sus huellas: " + TraductorMotor.UltimoError); await Task.Delay(400); Foto(f, "i_listo"); Ok(Extensiones.Lista(e) && Extensiones.Versiones(e).Contains("inglés"), "sale en Descargas: " + Extensiones.Versiones(e)); var r = await TraductorMotor.Traducir("en", new[] { "Open the door." }); Ok(r[0].ToLower().Contains("puerta"), r[0]);
            var x = Extensiones.Borrar(e); Ok(x == null && !Directory.Exists(TraductorMotor.Dir), "borrado con el motor abierto: " + x);
        }

        static async Task Pasos(VentanaPanel p)
        {
            try
            {
                if (Parte == "r") await Rul(); else if (Parte == "l") Mirar(); else if (Parte == "w") Win(); else if (Parte == "t") await Tra(); else if (Parte == "i") await Ins();
                else
                {
                    foreach (var a in new[] { "ruleta", "traductor", "limpio" }) Ok(Botones.DeSerie.Count(b => b.Abrir == "c00lgui:" + a) == 1, "botón " + a); foreach (var o in new[] { "a qué juego", "traduce la pantalla", "windows sin anuncios" }) Ok(Voz.Ordenes().Any(x => x.Frases.Contains(o)), "voz: " + o);
                    File.WriteAllText(App.Ruta("botones.txt"), "Juegos gratis | c00lgui:juegos\r\nAnti | c00lgui:dns\r\nMío | notepad.exe\r\n"); App.Aj.BotonesV = 8; Ok(string.Join("|", Botones.Cargar().Select(b => b.Nombre)) == "Juegos gratis|Avísame si baja|¿A qué juego?|Traductor|¿Está caído?|Anti|Windows sin anuncios|Mío|Letra flotante|Audio a texto|Foto sin ubicación|¿Contraseña robada?|¿Qué arranca?", "un botones.txt de antes: los tres nuevos en su sitio, y no vuelve Mi disco si lo quitaste");
                    foreach (var (sk, k) in new[] { ("c00lgui", 1.0), ("Static Miku", 1.2), ("SeaDrive", 1.2), ("Mikaela", 1.8), ("Kalo", 0.85) })
                    {
                        if (!App.Skins.ContainsKey(sk)) { Ok(false, "no hay skin " + sk); continue; } Ruleta.CerrarTodo(); WindowsLimpio.CerrarTodo(); Traductor.CerrarTodo(); App.K = (float)k; p.AplicarSkin(sk); await Esperar(() => !p.Ocupado && !p.IntroActiva, 8000);
                        Herramientas.Abrir("ruleta", null); await Esperar(() => !Ruleta.Mirando, 6000); App.Aj.Epilepsia = true; Ruleta.Girar(); App.Aj.Epilepsia = false; Foto(Ruleta.Ventana, "f_" + sk + "_ruleta"); Herramientas.Abrir("limpio", null); Foto(WindowsLimpio.Ventana, "f_" + sk + "_limpio"); App.Aj.TraDe = "en"; Herramientas.Abrir("traductor", null); Foto(Traductor.Ventana, "f_" + sk + "_traductor"); App.Aj.TraDe = "ja"; Traductor.Refrescar(); Foto(Traductor.Ventana, "f_" + sk + "_traductor_ja");
                    }
                }
            }
            catch (Exception ex) { Ok(false, ex.ToString()); }
            finally { Ruleta.CerrarTodo(); WindowsLimpio.CerrarTodo(); Traductor.CerrarTodo(); var er = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); L($"FIN {Parte}: {fallos} fallos, errores internos: {(File.Exists(er) ? File.ReadAllText(er) : "0")}"); Bandeja.Quitar(); Application.Exit(); }
        }
        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); if (Parte != "l") { Environment.SetEnvironmentVariable("EXE_DIS_RAIZ", F); Disco_(); } Environment.SetEnvironmentVariable("EXE_TRA_PRUEBA", "1"); if (string.IsNullOrEmpty(Reg)) Environment.SetEnvironmentVariable("EXE_WIN_REG", @"Software\c00lgui_prueba_nada");
            var guard = new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }.Select(a => Path.Combine(App.Raiz, a)).ToDictionary(a => a, a => File.Exists(a) ? File.ReadAllBytes(a) : null);
            try
            {
                Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; App.Aj.Posicion = false; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var t = new Timer { Interval = 200 };
                t.Tick += (s, e) => { var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; t.Stop(); _ = Pasos(p); }; p.Shown += (s, e) => t.Start(); Application.Run(p);
            }
            finally { foreach (var kv in guard) if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); }
        }
    }
}
