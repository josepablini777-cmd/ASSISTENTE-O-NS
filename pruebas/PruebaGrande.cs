// Prueba de la pantalla completa (Grande.cs), fuera de la pantalla y sin tocar el volumen ni las teclas del PC.
//   EXE_GRANDE_PARTE=a : tocar, deslizar, volumen, pestañas, cambiar de resolución, salir. Capturas a varios tamaños.
//   EXE_GRANDE_PARTE=0/3, 1/3, 2/3 : la foto de cada skin (panel y pantalla completa) y que el botón ⛶ no pise el título.
// Uso: bash pruebas/grande.sh <carpeta nueva>. Capturas en %TEMP%\exe_pruebas\grande\.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaGrande
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_GRANDE_PARTE") ?? "a", Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "grande");
        static readonly List<string> log = new List<string>(); static int fallos;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(50); } return true; }
        static Bitmap Foto(Control f) { var b = new Bitmap(f.Width, f.Height); f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); return b; }
        static void Foto(Control f, string n) { using (var b = Foto(f)) b.Save(Path.Combine(Sal, n + ".jpg"), ImageFormat.Jpeg); }
        static VentanaGrande V => Grande.Ventana;
        static void Raton(string m, Point p) => typeof(VentanaGrande).GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(V, new object[] { new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0) });
        static Point Medio(Rectangle r) => new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        static bool Toca(string que) { var z = V.Mapa().FirstOrDefault(x => x.que == que); if (z.que == null) { L("   no está: " + que); return false; } Raton("OnMouseDown", Medio(z.r)); if (Grande.Abierta) Raton("OnMouseUp", Medio(z.r)); return true; }

        static async Task Todo(VentanaPanel p)
        {
            Ok(p.Controls.OfType<Button>().Any(b => b.Text == "⛶"), "el panel tiene el botón ⛶"); Ok(Voz.Ordenes().Any(o => o.Frases.Contains("pantalla completa")), "voz: «pantalla completa»");
            App.Aj.Encima = true; p.TopMost = true; p.Controls.OfType<Button>().First(b => b.Text == "⛶").PerformClick(); Ok(Grande.Abierta && V.Size == new Size(1920, 1080), "se abre a 1920x1080"); Ok(!p.TopMost, "el panel deja de estar siempre encima mientras tanto"); await Task.Delay(1500);
            using (var b = new Bitmap(1920, 1080)) using (var gb = Graphics.FromImage(b)) { var es0 = typeof(VentanaGrande).GetMethod("Escena", BindingFlags.Instance | BindingFlags.NonPublic); var r = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) es0.Invoke(V, new object[] { gb }); L($"   pintar la escena (20 veces por segundo): {r.ElapsedMilliseconds / 20.0:0.0} ms"); } 
            Foto(V, "a_botones"); var m = V.Mapa(); var cl = new Rectangle(Point.Empty, V.ClientSize); Ok(m.All(z => cl.Contains(z.r)), "nada se sale de la pantalla");
            var solapan = (from x in m from y in m where string.CompareOrdinal(x.que, y.que) < 0 && Rectangle.Inflate(x.r, -3, -3).IntersectsWith(Rectangle.Inflate(y.r, -3, -3)) select x.que + "/" + y.que).ToList(); Ok(solapan.Count == 0, "nada se pisa " + string.Join(" ", solapan));
            Ok(m.Where(z => z.que != "escena" && z.que != "volumen").All(z => z.r.Width >= 90 && z.r.Height >= 70), "todo es grande para el dedo (el más pequeño, " + m.Min(z => Math.Min(z.r.Width, z.r.Height)) + " px)");
            // botones y páginas
            Ok(Toca("Taller") && await Esperar(() => Taller.Ventana != null && Taller.Ventana.Visible, 3000), "tocar Taller lo abre"); Taller.Ventana?.Hide(); int pa = V.Pagina; Toca("▶"); Ok(V.Pagina == pa + 1, "▶ pasa de página"); 
            var g = V.Mapa(); Raton("OnMouseDown", new Point(1000, 500)); Raton("OnMouseMove", new Point(1300, 510)); Raton("OnMouseUp", new Point(1400, 510)); V.Mapa(); Ok(V.Pagina == pa, "deslizar a la derecha vuelve a la anterior (y no abre nada)");
            Grande.Ultima = ""; var z0 = V.Mapa().First(z => z.que == "Música").r; Raton("OnMouseDown", Medio(z0)); Raton("OnMouseUp", new Point(Medio(z0).X, Medio(z0).Y + 200)); Ok(Grande.Ultima == "", "si te arrepientes (sueltas en otro sitio) no se abre");
            // volumen y música
            var vo = V.Mapa().First(z => z.que == "volumen").r; Raton("OnMouseDown", new Point(vo.X + vo.Width / 4, Medio(vo).Y)); Raton("OnMouseMove", new Point(vo.Right - 5, Medio(vo).Y)); Raton("OnMouseUp", new Point(vo.Right - 5, Medio(vo).Y)); Ok(VolumenPc.Valor == 100, "la barra del volumen se arrastra: " + VolumenPc.Valor); Toca("−"); Ok(VolumenPc.Valor == 95, "− baja 5"); Toca("+"); Ok(VolumenPc.Valor == 100, "+ sube 5");
            Toca("⏭"); Ok(Grande.Ultima == "teclas 176", "⏭ = tecla de siguiente (Spotify, YouTube…)"); await Task.Delay(300);
            // cambiar cosas
            Toca("CAMBIAR COSAS"); await Task.Delay(300); Foto(V, "a_cosas"); Ok(Toca("No molestar") && NoMolestar.Activo, "No molestar se enciende"); Foto(V, "a_cosas_si"); Toca("No molestar"); Ok(!NoMolestar.Activo, "y se apaga"); bool so = App.Aj.Sonido; Toca("Sonido de los personajes"); Ok(App.Aj.Sonido != so, "Sonido cambia"); App.Aj.Sonido = false;
            Toca("Cambiar de ventana"); Ok(Grande.Ultima == "teclas 91,9", "Cambiar de ventana = Win+Tab"); Toca("Todos los ajustes"); Ok(VentanaAjustes.VAj != null, "Todos los ajustes"); VentanaAjustes.CerrarAjustes();
            // skins
            Toca("SKINS"); Ok(V.Mapa().Any(z => z.que == p.SkinNombre), "SKINS se abre por la página de la que tienes"); while (V.Pagina > 0) Toca("◀"); await Task.Delay(300); Foto(V, "a_skins"); Toca("▶"); Foto(V, "a_skins2");
            int n = 0; for (; n < V.Paginas && !V.Mapa().Any(z => z.que == "Kalo"); n++) Toca("▶"); App.Aj.Intros = true; Toca("Kalo"); Ok(p.SkinNombre == "Kalo" && !p.IntroActiva && App.Aj.Intros, "tocar una skin la pone, sin intro detrás"); App.Aj.Intros = false; await Task.Delay(2500); Toca("BOTONES"); Foto(V, "a_kalo");
            var es = V.Mapa().First(z => z.que == "escena").r; var antes = p.TextoBocadillo; bool hablo = false; for (int i = 1; i < 9 && !hablo; i++) { var q = new Point(es.X + es.Width * i / 9, es.Y + es.Height * 3 / 5); Raton("OnMouseDown", q); Raton("OnMouseUp", q); await Task.Delay(150); hablo = p.TextoBocadillo != antes; } Ok(hablo, "tocar al personaje le hace hablar: " + p.TextoBocadillo);
            // tamaños: móvil tumbado, de pie, ventana pequeña
            foreach (var (w, h) in new[] { (2340, 1080), (1080, 2340), (1280, 720), (3840, 2160), (1024, 768) })
            {
                typeof(Grande).GetField("Prueba", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, w + "x" + h); await Esperar(() => V.Size == new Size(w, h), 2500); await Task.Delay(200); cl = new Rectangle(Point.Empty, V.ClientSize);
                foreach (var t in new[] { "CAMBIAR COSAS", "SKINS", "BOTONES" }) { Toca(t); m = V.Mapa(); solapan = (from x in m from y in m where string.CompareOrdinal(x.que, y.que) < 0 && Rectangle.Inflate(x.r, -3, -3).IntersectsWith(Rectangle.Inflate(y.r, -3, -3)) select x.que + "/" + y.que).ToList(); Ok(V.Size == new Size(w, h) && m.All(z => cl.Contains(z.r)) && solapan.Count == 0, $"{w}x{h} {t}: cabe todo {string.Join(" ", solapan)}"); if (w != 3840 && t != "CAMBIAR COSAS") Foto(V, $"b_{w}x{h}_{t.ToLower()}"); }
            }
            Toca("✕"); Ok(!Grande.Abierta && p.TopMost && p.Visible, "✕ sale, y el panel vuelve a como estaba"); App.Aj.Encima = false; p.TopMost = false;
            Bandeja.UltimoGlobo = ""; p.Esconder(); Grande.Abrir(); Ok(Grande.Abierta && !p.Escondido, "con el panel escondido (desde el icono) también se abre"); await Task.Delay(300); typeof(Control).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(V, new object[] { new KeyEventArgs(Keys.Escape) }); Ok(!Grande.Abierta, "Esc sale");
        }

        static async Task Skins(VentanaPanel p)
        {
            var q = Parte.Split('/').Select(int.Parse).ToArray(); var l = App.OrdenSkins.Where((x, i) => i % q[1] == q[0]).ToList(); Grande.Abrir(); int cx = 0; Bitmap hoja = null; Graphics g = null; int nh = 0;
            void Cierra() { if (hoja == null) return; g.Dispose(); hoja.Save(Path.Combine(Sal, $"s{q[0]}_{nh++}.jpg"), ImageFormat.Jpeg); hoja.Dispose(); hoja = null; cx = 0; }
            foreach (var n in l)
            {
                p.AplicarSkin(n); await Esperar(() => p.SkinNombre == n && !p.Ocupado && !p.IntroActiva, 12000); await Task.Delay(1300); V.Mapa(); using (var b = new Bitmap(1920, 1080)) using (var gb = Graphics.FromImage(b)) { var es0 = typeof(VentanaGrande).GetMethod("Escena", BindingFlags.Instance | BindingFlags.NonPublic); var r = Stopwatch.StartNew(); for (int i = 0; i < 5; i++) try { es0.Invoke(V, new object[] { gb }); } catch (Exception ex) { var m = gb.Transform.Elements; Ok(false, $"{n}: pintar {i}: {ex.InnerException?.Message} matriz {string.Join(" ", m)} Z={typeof(VentanaGrande).GetField("Z", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(V)} {V.Bounds} cl={V.ClientSize} {V.WindowState} vis={V.Visible} min={V.MinimumSize}"); break; } if (r.ElapsedMilliseconds / 5 > 25) L($"LENTA {n}: {r.ElapsedMilliseconds / 5} ms"); }
                var bg = p.Controls.OfType<Button>().First(b => b.Text == "⛶"); foreach (var c in p.Controls.OfType<Label>().Where(x => x.Top < 52 * App.K && x.Text != "" && x.Visible)) if (c.Right - 4 * App.K > bg.Left && c.Left < bg.Right) L($"PISA  {n}: «{c.Text}» llega a {c.Right / App.K:0}, el botón empieza en {bg.Left / App.K:0}");
                if (hoja == null) { hoja = new Bitmap(1520, 1290); g = Graphics.FromImage(hoja); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; }
                int x0 = cx % 2 * 760, y0 = cx / 2 * 430; using (var b = Foto(V)) g.DrawImage(b, new Rectangle(x0, y0, 755, 425)); using (var b = Foto(p)) g.DrawImage(b, new Rectangle(x0 + 470, y0 + 335, 285, 90), new Rectangle(0, 0, b.Width, Math.Min(b.Height, b.Width * 90 / 285)), GraphicsUnit.Pixel); cx++; if (cx == 6) Cierra();
            }
            Cierra(); Ok(true, l.Count + " skins"); Grande.Cerrar();
        }

        static byte[] Copia(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;
        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) Directory.Delete(Sal, true); Directory.CreateDirectory(Sal); var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            foreach (var (k, v) in new[] { ("EXE_GRANDE_PRUEBA", "1920x1080"), ("EXE_VOZ_PRUEBA", "1"), ("EXE_UNICO", "EXE-prueba-grande-" + Parte.Replace("/", "")), ("EXE_SENTADO_PRUEBA", "1"), ("EXE_CLIP_DIR", Path.Combine(Sal, "clips")), ("EXE_USUARIO", "jugador") }) Environment.SetEnvironmentVariable(k, v);
            var guard = new[] { "skin.txt", "ajustes.txt", "usos.txt", "botones.txt", "archivadas.txt" }.ToDictionary(a => Path.Combine(App.Raiz, a), a => Copia(Path.Combine(App.Raiz, a)));
            try
            {
                Programa.Iniciar(); App.Archivadas.Remove("Kalo");   // está en el vault, y esta prueba la usa
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; App.Aj.Tamano = 1.2; App.K = (float)(App.DpiBase * 1.2);
                File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui"); var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var reloj = new Timer { Interval = 300 };
                reloj.Tick += async (s, e) =>
                {
                    var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { Grande.Abrir(); Ok(!Grande.Abierta, "con el aviso de epilepsia puesto, espera"); cont.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; reloj.Stop();
                    try { if (Parte == "a") await Todo(p); else await Skins(p); } catch (Exception ex) { Ok(false, "excepción: " + ex); }
                    L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos"); L($"FIN: {fallos} fallos"); Grande.Cerrar(); p.Close(); Application.ExitThread();
                };
                p.Shown += (s, e) => reloj.Start(); Application.Run(p);
            }
            finally { foreach (var kv in guard) if (kv.Value != null) File.WriteAllBytes(kv.Key, kv.Value); else if (File.Exists(kv.Key)) File.Delete(kv.Key); Bandeja.Quitar(); }
        }
    }
}
