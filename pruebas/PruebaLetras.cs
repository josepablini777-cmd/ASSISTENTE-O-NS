// ¿Se cortan las letras? Todas las skins, todas las páginas de botones y del menú de skins, a 4 tamaños del panel.
// Pinta cada texto en su hueco y otra vez sin límites: si se pierden píxeles, se corta. Fuera de la pantalla.
//   EXE_LETRAS_PARTE=0/4 … 3/4 : skins por partes.   EXE_LETRAS_PARTE=v : los botones de las ventanas de herramientas.
// Uso: bash pruebas/letras.sh <carpeta nueva>. Capturas (panel y menú a 1.2) en %TEMP%\exe_pruebas\letras\.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaLetras
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_LETRAS_PARTE") ?? "0/1", Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "letras");
        static readonly List<string> log = new List<string>(); static int fallos, mirados;
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        static void Ok(bool c, string t) { if (!c) { fallos++; L("FALLO " + t); } }
        static Bitmap Foto(Control f) { var b = new Bitmap(f.Width, f.Height); f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); return b; }

        // píxeles de tinta del texto centrado en r, cortado por r o sin límites
        static int Tinta(string t, Font f, RectangleF r, bool cortado)
        {
            using (var b = new Bitmap((int)r.Width + 80, (int)r.Height + 80, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(b))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.Clear(Color.White); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                if (cortado) g.SetClip(new RectangleF(40, 40, r.Width, r.Height)); else fmt.FormatFlags |= StringFormatFlags.NoClip;
                g.DrawString(t, f, Brushes.Black, new RectangleF(40, 40, r.Width, r.Height), fmt);
                var d = b.LockBits(new Rectangle(Point.Empty, b.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var a = new int[b.Width * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d);
                return a.Count(x => (x & 255) < 128);
            }
        }
        static void Mirar(string donde, string t, Font f, float w, float h)
        {
            mirados++; if (t.Trim() == "") return;
            int todo = Tinta(t, f, new RectangleF(0, 0, w, h), false), sale = Tinta(t, f, new RectangleF(0, 0, w, h), true);
            // palabras partidas por la mitad
            bool partida; using (var g = Graphics.FromHwnd(IntPtr.Zero)) partida = t.Split(' ', '\n').Any(x => x.Length > 0 && g.MeasureString(x, f).Width > w + 1);
            Ok(sale >= todo * 0.985 && !partida, $"{donde}: «{t.Replace("\n", "/")}» {f.Name} {f.Size / App.K * .75:0.0} pt en {w:0}x{h:0}{(partida ? " PARTIDA" : "")} tinta {sale}/{todo}");
        }
        static void Panel(VentanaPanel p, string donde)
        {

            foreach (var b in p.Controls.OfType<Button>().Concat(p.Grid.Controls.OfType<Button>()))
                if (b.Text.Length > 2) { var r = p.Es.HuecoBoton(b); Mirar(donde, b.Text, b.Font, r.Width, r.Height); double pt = b.Font.Size / App.K * .75; if (pt < 6.9) L($"pequeña {pt:0.0} pt {donde}: «{b.Text.Replace("\n", "/")}»"); }
            Mirar(donde + " página", p.LblPag.Text, p.LblPag.Font, p.LblPag.Width, p.LblPag.Height);
        }
        static async Task Skins(VentanaPanel p)
        {
            var q = Parte.Split('/').Select(int.Parse).ToArray(); int i = 0;
            foreach (var n in App.OrdenSkins)
            {
                if (i++ % q[1] != q[0]) continue;
                foreach (var tam in new[] { 1.0, 1.5, 1.8, 1.2 })
                {
                    App.Aj.Tamano = tam; App.K = (float)(App.DpiBase * tam); p.SkinNombre = n; p.ModoSkins = false; p.Pagina = 0; p.Construir();
                    var barra = p.Controls.OfType<Button>().Where(b => b.Top < 40 * App.K).ToList();
                    foreach (var l in p.Controls.OfType<Label>().Where(l => l.AutoSize && l.Visible)) Ok(!barra.Any(b => b.Bounds.IntersectsWith(Rectangle.Inflate(l.Bounds, -2, -2))), $"{n} {tam}: «{l.Text}» pisa un botón de arriba");
                    for (int te = 0; te < Temas.Todos.Length; te++) { p.Pestana = te; p.Pagina = 0; p.MostrarPagina(); for (int pg = 0; pg < p.TotalPaginas; pg++) { p.Pagina = pg; p.MostrarPagina(); Panel(p, $"{n} {tam} {Temas.Todos[te]} {pg + 1}"); } }
                    p.Pestana = 0; p.Pagina = 0; p.MostrarPagina(); if (tam == 1.2) { await Task.Delay(150); Foto(p).Save(Path.Combine(Sal, $"{i - 1:00}a.png")); }
                    p.ModoSkins = true; for (int pg = 0; pg < p.PaginasSkins().Count; pg++) { p.PagSkins = pg; p.MostrarPagina(); Panel(p, $"{n} {tam} menú {pg + 1}"); }
                    p.PagSkins = p.PaginaDeSkin(n); p.MostrarPagina(); if (tam == 1.2) Foto(p).Save(Path.Combine(Sal, $"{i - 1:00}b.png"));
                    if (n == "Sebastian Solace")   // su tienda: dibujo, nombre y precio en cada botón
                    {
                        p.ModoSkins = false; p.Es.GetType().GetMethod("TiendaEntrar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(p.Es, null);
                        Ok(p.LblPag.Text == "Tienda" && p.Grid.Controls.Count > 2, "la tienda se abre");
                        foreach (var b in p.Grid.Controls.OfType<Button>().Where(b => b.Text != "Salir")) Mirar(n + " " + tam + " tienda", b.Text, b.Font, b.Width - (b.Height - 8 * App.K) - 34 * App.K, b.Height);
                        if (tam == 1.2) Foto(p).Save(Path.Combine(Sal, "tienda.png"));
                        p.Es.GetType().GetField("modoTienda", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, false);
                    }
                    // el bocadillo: lo que mide la etiqueta entera, contra lo que se le da
                    p.ModoSkins = false; p.MostrarPagina();
                    foreach (var t in p.Sk.L("Idle").Concat(p.Sk.L("Frases")).OrderByDescending(x => x.Length).Take(2))
                    {
                        p.Status.Text = t; typeof(VentanaPanel).GetMethod("AjustarTexto", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(p, new object[] { false });
                        int hace = p.Status.GetPreferredSize(new Size(p.Status.Width, 0)).Height; Ok(p.Status.Height >= hace, $"{n} {tam} bocadillo {p.Status.Height} < {hace}: {t}"); mirados++;
                    }
                }
            }
        }
        static async Task Ventanas(VentanaPanel p)
        {
            foreach (var q in new[] { "voz", "descargador", "musica", "taller", "fondos", "escaner", "dns", "youtube", "torrent", "drivers", "navegadores", "clips", "disco", "hablar", "actualizar", "juegos" }) { try { Herramientas.Abrir(q, null); } catch (Exception ex) { L("no abre " + q + ": " + ex.Message); } await Task.Delay(150); }
            await Task.Delay(1500);
            foreach (var tam in new[] { 1.2, 1.0, 1.8 }) foreach (var n in new[] { "Static Miku", "c00lgui", "SeaDrive" })
            {
                App.Aj.Tamano = tam; App.K = (float)(App.DpiBase * tam); p.SkinNombre = n; p.Construir(); Herramientas.Reescalar(); await Task.Delay(700);
                foreach (var v in Herramientas.Ventanas.Where(v => !v.IsDisposed).ToList())
                {
                    foreach (var b in Hijos(v).OfType<Button>().Where(b => b.Text.Length > 2))
                    {
                        mirados++; int gr = Math.Max(2, (int)Math.Round(2 * App.K)), sb = Math.Max(2, (int)Math.Round(3 * App.K)); bool pl = n == "Static Miku";
                        int w = b.Width - (pl ? 2 * gr + sb : 2), h = b.Height - (pl ? 2 * gr + sb : 2);
                        using (var f = pl ? (Font)((Font)typeof(Tema).GetMethod("Negrita", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { b.Text, b.Font, w, h })).Clone() : new Font(b.Font, FontStyle.Bold))
                        {
                            var fl = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding; var m = TextRenderer.MeasureText(b.Text, f, new Size(w, 9999), fl);
                            bool parte = b.Text.Split(' ', '\n').Any(x => TextRenderer.MeasureText(x, f, new Size(9999, 9999), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width > w);
                            Ok(m.Height <= h + 2 && !parte, $"{n} {tam} ventana «{v.Text}»: «{b.Text}» {f.Size / App.K * .75:0.0} pt, mide {m.Width}x{m.Height} en {w}x{h}");
                        }
                    }
                    if (tam == 1.2 && n == "Static Miku" && v.Visible) try { Foto(v).Save(Path.Combine(Sal, "v_" + string.Concat(v.Text.Where(char.IsLetter)) + ".png")); } catch { }
                }
            }
        }
        static IEnumerable<Control> Hijos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Hijos(x)));

        [STAThread]
        public static void Main()
        {
            if (Directory.Exists(Sal)) Directory.Delete(Sal, true); Directory.CreateDirectory(Sal); var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); if (File.Exists(errores)) File.Delete(errores);
            foreach (var (k, v) in new[] { ("EXE_VOZ_PRUEBA", "1"), ("EXE_UNICO", "EXE-prueba-letras-" + Parte.Replace("/", "")), ("EXE_SENTADO_PRUEBA", "1"), ("EXE_YT_PRUEBA", "1"), ("EXE_YT_MUDO", "1"), ("EXE_YT_DIR", Path.Combine(Sal, "yt")), ("EXE_NAV_PRUEBA", "1"), ("EXE_CLIP_DIR", Path.Combine(Sal, "clips")), ("EXE_JUE_DIR", Path.Combine(Sal, "jue")), ("EXE_TOR_DATOS", Path.Combine(Sal, "tor")), ("EXE_EDI_DIR", Path.Combine(Sal, "edi")), ("EXE_EDI_PRUEBA", "1"), ("EXE_USUARIO", "jugador") }) Environment.SetEnvironmentVariable(k, v);
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca";
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var reloj = new Timer { Interval = 300 };
            reloj.Tick += async (s, e) =>
            {
                var cont = p.Controls.OfType<Control>().SelectMany(c => new[] { c }.Concat(c.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; }
                if (ya || p.Ocupado || p.IntroActiva) return; ya = true; reloj.Stop();
                try { if (Parte == "v") await Ventanas(p); else await Skins(p); } catch (Exception ex) { Ok(false, "excepción: " + ex); }
                L(File.Exists(errores) ? "ERRORES INTERNOS:\r\n" + File.ReadAllText(errores) : "0 errores internos"); L($"FIN: {mirados} textos, {fallos} fallos"); p.Close(); Application.ExitThread();
            };
            p.Shown += (s, e) => reloj.Start(); Application.Run(p); Bandeja.Quitar();
        }
    }
}
