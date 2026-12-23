// El resumen de la partida (Herramientas\ClipsResumen.cs). Pásala con: bash pruebas/resumen.sh <carpeta nueva>
//   EXE_CLIP_PARTE=m: el detector con sonidos inventados, y el montaje con clips de mentira (un destello en cada subidón: se mide que caiga en el golpe).
//   EXE_CLIP_PARTE=p: una partida entera de mentira: graba una ventana mía, salen los momentos, se cierra el «juego» y se monta solo. Y las ventanas.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaResumen
    {
        static int fallos; static readonly string Sal = Path.GetTempPath();
        static void L(string t) { Console.WriteLine(t); File.AppendAllText(Path.Combine(Sal, "resumen.txt"), t + "\r\n"); }
        static void Ok(bool c, string t) { if (!c) fallos++; L((c ? "OK    " : "FALLO ") + t); }
        static async Task<bool> Esperar(Func<bool> c, int ms) { int t = Environment.TickCount + ms; while (!c()) { if (Environment.TickCount > t) return false; await Task.Delay(50); } return true; }
        static void Foto(Control f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(Sal, n + ".png")); } }
        static byte[] Ff(string args, out string err) { using (var p = Process.Start(new ProcessStartInfo(Motor.Ff, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })) { var e = p.StandardError.ReadToEndAsync(); var m = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(m); p.WaitForExit(); err = e.Result; return m.ToArray(); } }

        static List<(double t, double p)> Oye(Func<double, double> j, Func<double, double> m, double dur) { var o = new Oido(); var l = new List<(double, double)>(); for (double t = 0; t < dur; t += .25) if (o.Mete(t, j(t), m(t)) is var (a, b)) l.Add((a, b)); return l; }
        static void Detector()
        {
            var az = new Random(1); double R(double x) => x + az.NextDouble() * 4 - 2; string D(List<(double t, double p)> l) => string.Join(" ", l.Select(x => $"{x.t:0.0}s({x.p:0})"));
            var a = Oye(t => R(-30), t => -90, 300); Ok(a.Count == 0, "sonido normal, 5 minutos: ningún momento " + D(a));
            a = Oye(t => R(-12), t => -90, 300); Ok(a.Count == 0, "todo muy alto pero seguido: ninguno " + D(a));
            a = Oye(t => R(t >= 60 && t < 63 || t >= 150 && t < 152 ? -12 : -32), t => -90, 300); Ok(a.Count == 2 && Math.Abs(a[0].t - 61) < 2 && Math.Abs(a[1].t - 151) < 2, "dos explosiones: " + D(a));
            a = Oye(t => R(-30), t => R(t >= 100 && t < 102 ? -15 : -55), 300); Ok(a.Count == 1 && Math.Abs(a[0].t - 101) < 2, "un grito en el micro: " + D(a));
            a = Oye(t => Math.Abs(t - 80) < .1 ? -10 : R(-30), t => -90, 200); Ok(a.Count == 0, "un clic suelto no cuenta " + D(a));
            a = Oye(t => R(t < 60 ? -70 : -28), t => -90, 300); Ok(a.Count <= 1, "pasar del menú callado a la partida: como mucho uno " + D(a));
            a = Oye(t => R(t % 20 < 2 && t > 30 ? -10 : -32), t => -90, 120); Ok(a.Count >= 4 && a.Zip(a.Skip(1), (x, y) => y.t - x.t).All(x => x >= 10), "un tiroteo: varios, separados: " + D(a));
        }
        static void Montaje()
        {
            var d = Path.Combine(Sal, "m"); Directory.CreateDirectory(d); Directory.CreateDirectory(Path.Combine(Sal, "c00lgui_clips")); var l = new List<Clips.Momento>();
            for (int i = 0; i < 9; i++)
            {
                double pico = i == 2 ? 1.5 : 7.9; var r = Path.Combine(d, i + ".mp4"); double p = i == 5 ? 1000 : 8 + i;   // el 0 es el más flojo (no cabe); el 5 lo guardó la persona
                Ff($"-y -loglevel error -f lavfi -i \"testsrc2=s={(i == 3 ? "1280x960" : "1920x1080")}:r=60,drawbox=x=0:y=0:w=iw:h=ih/3:c=black:t=fill,drawbox=x=0:y=0:w=iw:h=ih/3:c=white:t=fill:enable='between(t,{pico.ToString(System.Globalization.CultureInfo.InvariantCulture)},{(pico + .15).ToString(System.Globalization.CultureInfo.InvariantCulture)})'\" -f lavfi -i \"sine=f=300:r=48000,volume=0.05\" -t 12.2 -c:v libx264 -preset ultrafast -pix_fmt yuv420p -c:a aac \"{r}\"", out var e); if (e != "") L(e);
                l.Add(new Clips.Momento { Ruta = r, Pico = pico, Dur = 12.2, Puntos = p, Hora = DateTime.Now.AddMinutes(i), Suyo = i == 5 });
            }
            foreach (var (nom, mus, calma) in new[] { ("bien", "", false), ("calma", "no", true) })
            {
                string h = Path.Combine(d, nom + ".mp4"), v = nom == "bien" ? Path.Combine(d, nom + "_pie.mp4") : null; int t0 = Environment.TickCount; var forma = GrabaVideo.Buscar(Motor.Ff);
                Clips.Montar(l, "Juego de prueba", h, v, Color.FromArgb(255, 60, 60), mus, calma, 1080, 60, nom == "bien" ? forma : null); L($"   {nom}: montado en {(Environment.TickCount - t0) / 1000.0:0.0} s con {(nom == "bien" ? forma?.Nombre : "procesador")}");
                var i = Medio.Info(h); int golpes = 7 * 16 - 8 + 24; Ok(Math.Abs(i.Dur - golpes * Clips.Pulso) < .15 && i.W == 1920 && i.H == 1080 && Math.Abs(i.Fps - 60) < .1 && i.ACod == "aac", $"{nom}: {i.Dur:0.00} s (tocan {golpes * Clips.Pulso:0.00}), {i.W}x{i.H}, {i.Fps:0.#} fps, {Util.Tam(i.Tam)}");
                if (v != null) { var j = Medio.Info(v); Ok(Math.Abs(j.Dur - i.Dur) < .1 && j.W == 1080 && j.H == 1920, $"de pie: {j.W}x{j.H}, {j.Dur:0.00} s, {Util.Tam(j.Tam)}"); }
                var img = Ff($"-loglevel error -i \"{h}\" -vf \"crop=iw/8:ih/10:iw/3:ih/20,scale=4:4:flags=area,format=gray\" -f rawvideo pipe:1", out _); var bl = new List<double>(); bool on = false; for (int k = 0; k < img.Length / 16; k++) { bool b = img[k * 16 + 5] > 128; if (b && !on) bl.Add(k / 60.0); on = b; }
                var fuera = bl.Select(x => { double g = x / Clips.Pulso; return Math.Abs(g - Math.Round(g)) * Clips.Pulso; }).ToList(); Ok(bl.Count == 8 && fuera.All(x => x < .05), $"{nom}: los 8 subidones se ven y caen en el golpe (se van {fuera.DefaultIfEmpty(9).Max() * 1000:0} ms como mucho): " + string.Join(" ", bl.Select(x => x.ToString("0.00"))));
                Ff($"-hide_banner -nostats -i \"{h}\" -map 0:a -af ebur128=peak=true -f null -", out var eb); var m = System.Text.RegularExpressions.Regex.Matches(eb, @"I:\s+(-?[\d.]+) LUFS|Peak:\s+(-?[\d.]+) dBFS"); L("   sonido: " + string.Join("  ", m.Cast<System.Text.RegularExpressions.Match>().Reverse().Take(2).Reverse().Select(x => x.Value)));
                foreach (var t in new[] { "1", "20" }) { Ff($"-y -loglevel error -ss {t} -i \"{h}\" -frames:v 1 -vf scale=960:-2 \"{Path.Combine(Sal, nom + "_" + t + ".png")}\"", out _); if (v != null) Ff($"-y -loglevel error -ss {t} -i \"{v}\" -frames:v 1 -vf scale=360:-2 \"{Path.Combine(Sal, nom + "_pie_" + t + ".png")}\"", out _); }
            }
            Ok(Directory.GetFiles(Path.Combine(Sal, "c00lgui_clips")).Length == 0, "no quedan archivos a medias");
        }
        class Juego : Form
        {
            readonly Timer t = new Timer { Interval = 15 }; int k;
            public Juego() { FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ClientSize = new Size(1280, 720); Location = new Point(100, 100); Opacity = 0.01; ShowInTaskbar = false; DoubleBuffered = true; t.Tick += (s, e) => { k++; Invalidate(); }; t.Start(); }
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x20 | 0x80; return cp; } }
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
            protected override void OnShown(EventArgs e) { base.OnShown(e); SetWindowPos(Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); }
            protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Color.FromArgb(30, 60, 90)); e.Graphics.FillRectangle(Brushes.Orange, k * 7 % 1200, 300, 80, 80); }
        }
        static async Task Partida(VentanaPanel p)
        {
            var aj = App.Aj; aj.ClipSeg = 15; aj.ClipCalidad = "720"; aj.ClipFps = 60; aj.ClipSiempre = aj.ClipActivo = aj.ClipMicro = aj.ClipAbrir = false; aj.ClipResumen = true; aj.ClipVertical = true; aj.ClipMusica = ""; aj.LucesActivo = true; aj.LucesModo = "fijo"; aj.LucesColor = "FF0000"; Clips.EsperaFin = 2000;
            var j = new Juego(); j.Show(); double[] picos = { 23, 35, 47 }; Clips.PruebaNivel = t => (picos.Any(x => t >= x && t < x + 1.5) ? -8 : -30, -90);
            Clips.PruebaJugando = true; Clips.PruebaObjetivo = new Objetivo { Hwnd = j.Handle, Tam = j.ClientSize, Nombre = "Juego de prueba" }; Clips.Activar(true); Ok(await Esperar(() => Clips.Grabando, 20000), "graba el juego de mentira");
            Ok(await Esperar(() => Clips.Momentos == 1, 40000), "sale el primer momento"); Clips.Mostrar(); await Task.Delay(700); foreach (var s in new[] { "c00lgui", "Static Miku" }) { p.AplicarSkin(s); await Esperar(() => p.SkinNombre == s && !p.Ocupado, 9000); await Task.Delay(300); Clips.Ventana.Refresh(); Foto(Clips.Ventana, "ventana_" + s.Replace(" ", "")); }
            Ok(await Esperar(() => Clips.Momentos == 3, 40000), "y los otros dos"); var dm = Path.Combine(Clips.Carpeta, "mini", "momentos"); var fs = Directory.GetFiles(dm, "*", SearchOption.AllDirectories); Ok(fs.Length == 3 && fs.All(x => x.EndsWith(".mp4")) && fs.All(x => { var i = Medio.Info(x); return i.Dur > 9 && i.Dur < 15; }), "en el disco, solo esos 3 trocitos: " + string.Join(", ", fs.Select(x => Medio.Info(x).Dur.ToString("0.0") + " s " + Util.Tam(new FileInfo(x).Length))));
            lock (Luces.Apuntado) Luces.Apuntado.Clear(); var c = await Clips.Guardar(); await Task.Delay(400); List<string> Ap() { lock (Luces.Apuntado) return Luces.Apuntado.ToList(); } Ok(c != null && Clips.Momentos == 4, "el clip que guardas tú también cuenta"); Ok(Ap().Count == 2 && Ap().All(x => x.EndsWith("00FF00")), "y las luces se ponen verdes: " + string.Join(",", Ap())); await Task.Delay(3000); Ok(Ap().Count == 4 && Ap().Skip(2).All(x => x.EndsWith("FF0000")), "y vuelven a su rojo: " + string.Join(",", Ap()));
            lock (Luces.Apuntado) Luces.Apuntado.Clear(); Luces.Reaccion(Color.Lime); await Task.Delay(300); Ok(Ap().Count == 0, "dos seguidas: la segunda no (nada de parpadeos)"); aj.LucesColor = "000000"; Luces.Aplicar(); await Task.Delay(4500); lock (Luces.Apuntado) Luces.Apuntado.Clear(); await Esperar(() => false, 1500); Luces.Reaccion(Color.Lime); await Task.Delay(300); Ok(Ap().Count == 0, "si están apagadas, no se encienden"); aj.LucesColor = "FF0000";
            Clips.PruebaJugando = false; Clips.PruebaObjetivo = null; j.Close(); int t0 = Environment.TickCount; Ok(await Esperar(() => Clips.Montando, 9000), "al cerrar el juego empieza a montar"); Clips.Ventana.Refresh(); Ok(await Esperar(() => Clips.UltimoResumen != null || !Clips.Montando, 60000) && Clips.UltimoResumen != null, $"resumen listo en {(Environment.TickCount - t0) / 1000.0:0.0} s: {Clips.UltimoAviso}"); if (Clips.UltimoResumen == null) return;
            var r = Medio.Info(Clips.UltimoResumen); Ok(r.Dur > 20 && r.Dur < 40 && r.H == 720, $"{r.Dur:0.0} s, {r.W}x{r.H}"); Ok(Directory.GetFiles(Clips.Carpeta, "*.mp4").Length == 3, "en la carpeta: el clip, el resumen y el de pie"); await Task.Delay(500); if (Tarjeta.Visible) Foto(Tarjeta.Ventana, "tarjeta"); await Esperar(() => !Clips.Montando, 3000); Ok(!Directory.Exists(dm) || Directory.GetFiles(dm, "*", SearchOption.AllDirectories).Length == 0, "los trocitos se borran"); Clips.Ventana.Refresh(); Foto(Clips.Ventana, "ventana_fin");
            Clips.Activar(false);
            aj.LucesActivo = true; VentanaAjustes.Mostrar("luces"); VentanaAjustes.VAj.Location = new Point(-5000, 500); await Task.Delay(1200); Foto(VentanaAjustes.VAj, "luces"); var pg = VentanaAjustes.VAj.Controls.OfType<Panel>().First(x => x.Visible && x.Controls.Count > 8); Ok(pg.Controls.Cast<Control>().All(x => x.Bottom <= pg.Height), "Ajustes > Luces cabe: " + pg.Controls.Cast<Control>().Max(x => x.Bottom) + " de " + pg.Height); VentanaAjustes.CerrarAjustes();
        }

        [STAThread]
        public static void Main()
        {
            Programa.Iniciar(); var a = App.Aj; a.Sonido = false; a.Posicion = false; a.Intros = false; a.Guia = true; a.Encima = false; a.Charla = "nunca"; a.Invitados = false;
            if (Environment.GetEnvironmentVariable("EXE_CLIP_PARTE") == "m") { try { Detector(); Montaje(); } catch (Exception ex) { Ok(false, ex.ToString()); } Fin(); return; }
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            p.Shown += async (s, e) =>
            {
                try { await Task.Delay(500); IEnumerable<Control> T(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(T(x))); if (p.AvisoAbierto) T(p).OfType<Button>().First(x => x.Text.Contains("CONTINUAR")).PerformClick(); await Esperar(() => !p.Ocupado, 15000); await Partida(p); } catch (Exception ex) { Ok(false, ex.ToString()); }
                Fin(); Herramientas.CerrarTodo(); Application.ExitThread();
            };
            Application.Run(p);
        }
        static void Fin() { var err = Path.Combine(Sal, "exe_errores.txt"); Ok(!File.Exists(err), "errores internos: " + (File.Exists(err) ? File.ReadAllText(err) : "0")); L("fallos: " + fallos); }
    }
}
