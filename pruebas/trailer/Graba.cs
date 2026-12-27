// Graba los paneles de verdad (fuera de la pantalla) para el tráiler general. EXE_PARTE = c | 0/3 | 1/3 | 2/3
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Linq; using System.Reflection; using System.Threading.Tasks; using System.Windows.Forms;
namespace Exe.Pruebas { public static class Graba {
  static string Sal; static VentanaPanel p; static readonly ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
  static void L(string s) => File.AppendAllText(Path.Combine(Sal, "log.txt"), s + "\r\n");
  static async Task<bool> Esperar(Func<bool> c, int ms) { int t = App.Ahora + ms; while (!c()) { if (App.Ahora > t) return false; await Task.Delay(20); } return true; }
  static void Letras(string s) { var m = typeof(VentanaPanel).GetMethod("OnKeyPress", BindingFlags.NonPublic | BindingFlags.Instance); foreach (var c in s) m.Invoke(p, new object[] { new KeyPressEventArgs(c) }); }
  static async Task Rec(string n, double dur, (double t, Action a)[] cosas = null) {
    var d = Path.Combine(Sal, n); Directory.CreateDirectory(d); var sw = System.Diagnostics.Stopwatch.StartNew(); var ts = new List<string>(); var tareas = new List<Task>(); int i = 0, k = 0;
    while (sw.Elapsed.TotalSeconds < dur) {
      while (cosas != null && k < cosas.Length && sw.Elapsed.TotalSeconds >= cosas[k].t) cosas[k++].a();
      double t = sw.Elapsed.TotalSeconds; var b = new Bitmap(p.ClientSize.Width, p.ClientSize.Height, PixelFormat.Format24bppRgb); p.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); int j = i++; ts.Add(t.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
      tareas.Add(Task.Run(() => { using (var ps = new EncoderParameters(1)) { ps.Param[0] = new EncoderParameter(Encoder.Quality, 94L); b.Save(Path.Combine(d, j.ToString("0000") + ".jpg"), jpg, ps); } b.Dispose(); }));
      if (tareas.Count(x => !x.IsCompleted) > 12) await Task.WhenAny(tareas.Where(x => !x.IsCompleted)); int falta = (int)(33 - (sw.Elapsed.TotalSeconds - t) * 1000); await Task.Delay(Math.Max(1, falta)); }
    await Task.WhenAll(tareas); File.WriteAllLines(Path.Combine(d, "t.txt"), ts); L(n + ": " + i + " fotos, " + p.ClientSize); }
  static async Task Pasos(string parte) { try {
      if (parte == "c") {
        p.AplicarSkin("Tetra"); await Esperar(() => p.SkinNombre == "Tetra" && !p.Ocupado && !p.IntroActiva, 20000); await Task.Delay(300);
        App.Aj.Intros = true; p.AplicarSkin("c00lgui"); await Esperar(() => p.IntroActiva, 6000); await Rec("intro", 9); App.Aj.Intros = false; await Esperar(() => !p.Ocupado && !p.IntroActiva, 20000);
        p.IrPestana(0); await Task.Delay(500); await Rec("panel", 5);
        var c = new List<(double, Action)>(); double t = .4; foreach (var ch in "editor") { var q = ch.ToString(); c.Add((t, () => Letras(q))); t += .13; } c.Add((2.0, () => p.TeclaPanel(Keys.Escape))); for (int z = 1; z < 5; z++) { int y = z; c.Add((2.0 + z * .43, () => p.IrPestana(y))); }
        await Rec("busca", 4.6, c.ToArray());
      } else if (parte == "a") {
        p.AplicarSkin("Asha"); await Esperar(() => p.SkinNombre == "Asha" && !p.Ocupado && !p.IntroActiva, 20000); await Task.Delay(900); await Rec("asha", 5);
      } else {
        int a = int.Parse(parte.Substring(0, 1)); var lista = App.OrdenSkins.Where(n => !App.Archivadas.Contains(n) && n != "c00lgui").ToList(); if (a == 0) File.WriteAllLines(Path.Combine(Sal, "lista.txt"), lista);
        for (int i = a; i < lista.Count; i += 3) { p.AplicarSkin(lista[i]); if (!await Esperar(() => p.SkinNombre == lista[i] && !p.Ocupado && !p.IntroActiva, 20000)) L("NO: " + lista[i]); await Task.Delay(900); await Rec("s" + i.ToString("00"), 1.9); }
      } } catch (Exception e) { L("ERROR " + e); } finally { L("fin"); p.Close(); Application.ExitThread(); } }
  [STAThread] public static void Main() {
    Sal = Environment.GetEnvironmentVariable("EXE_SALE"); var parte = Environment.GetEnvironmentVariable("EXE_PARTE"); Environment.SetEnvironmentVariable("EXE_UNICO", "EXE-trailer-" + parte.Replace("/", "_")); Environment.SetEnvironmentVariable("EXE_USUARIO", "jugador");
    Environment.SetEnvironmentVariable("EXE_VOZ_PRUEBA", "1"); Environment.SetEnvironmentVariable("EXE_YT_PRUEBA", "1"); Environment.SetEnvironmentVariable("EXE_FONDO_PRUEBA", "1");
    Programa.Iniciar(); App.K = 2f; App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Guia = true; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; File.WriteAllText(Path.Combine(App.Raiz, "skin.txt"), "c00lgui");
    p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var r = new Timer { Interval = 200 };
    r.Tick += (s, e) => { var c = p.Controls.OfType<Control>().SelectMany(x => new[] { x }.Concat(x.Controls.OfType<Control>())).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (c != null) { c.PerformClick(); return; } if (!ya && !p.Ocupado && !p.IntroActiva) { ya = true; r.Stop(); _ = Pasos(parte); } };
    p.Shown += (s, e) => r.Start(); Application.Run(p); Bandeja.Quitar(); } } }
