// Prueba de las herramientas del 27/12/2026 (Vista.cs). EXE_NOC = qué parte (la clave de la herramienta). Se usa con pruebas/noche.sh. Las partes con internet solo leen; nada se abre ni suena.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static partial class PruebaNoche
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_NOC") ?? "fps", Tmp = Path.GetTempPath(), Sal = Path.Combine(Tmp, "noche"); static int fallos;
        static void L(string t) { File.AppendAllText(Path.Combine(Sal, "resultado.txt"), t + "\r\n"); }
        static void Ok(bool si, string que) { if (!si) fallos++; L((si ? "OK    " : "FALLO ") + que); }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static bool Hay(Vista v, string t) => v.F != null && Todos(v.F).Any(c => c.Text.Contains(t)); static void Clic(Vista v, string t) { var b = Todos(v.F).OfType<Button>().FirstOrDefault(x => x.Text.StartsWith(t)); if (b == null) { Ok(false, "no hay botón " + t); return; } typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, new object[] { EventArgs.Empty }); }
        static void Escribe(Vista v, string caja, string t) { var c = Todos(v.F).OfType<TextBox>().First(x => x.Name == caja); c.Text = t; } static void Intro(Vista v, string caja) { var c = Todos(v.F).OfType<TextBox>().First(x => x.Name == caja); typeof(Control).GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { new KeyEventArgs(Keys.Enter) }); }
        static async Task<bool> Esperar(Func<bool> f, int ms) { int t = App.Ahora; while (App.Ahora - t < ms) { if (f()) return true; await Task.Delay(100); } return f(); }
        static async Task<string> Falla(Func<Task> f) { try { await f(); return ""; } catch (Exception ex) { return Web.Explicar(ex); } }
        static void Foto(Vista v, string n) { try { v.F.Update(); using (var b = new Bitmap(v.F.Width, v.F.Height)) { v.F.DrawToBitmap(b, new Rectangle(Point.Empty, v.F.Size)); b.Save(Path.Combine(Sal, n + ".png")); } } catch (Exception ex) { Ok(false, "foto " + n + ": " + ex.Message); } }
        static void Cortados(Vista v) { foreach (var l in Todos(v.F).OfType<Label>().Where(x => x.Visible && x.AutoEllipsis)) { var s = TextRenderer.MeasureText(l.Text, l.Font, new Size(l.Width, 9999), TextFormatFlags.WordBreak); if (l.Text != "" && s.Height > l.Height + l.Font.Height * 0.7) L("      cortado: " + l.Text); } }

        static async Task fps()
        {
            var m = new Fps.Medidor(); m.Linea("\uFEFFApplication,ProcessID,SwapChainAddress,PresentRuntime,SyncInterval,PresentFlags,AllowsTearing,PresentMode,TimeInMs,MsBetweenSimulationStart,MsBetweenPresents,MsBetweenDisplayChange"); string F(string cad, double ms) => "juego.exe,1," + cad + ",DXGI,0,0,0,Composed: Flip,1,NA," + ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",9";
            for (int i = 0; i < 1000; i++) { m.Linea(F("0x1", i % 100 == 99 ? 40 : 10)); if (i % 10 == 0) m.Linea(F("0x2", 100)); } m.Linea("basura"); m.Linea(F("0x1", 9000)); m.Linea("juego.exe,1,0x1,DXGI,0,0,0,x,1,NA,NA,9");
            Ok(Math.Abs(m.Ahora - 97) < 3, "FPS de ahora: " + m.Ahora.ToString("0.0")); Ok(Math.Abs(m.Peor - 25) < 1, "lo peor: " + m.Peor.ToString("0.0")); Ok(m.Total >= 980 && m.TironesMin == 10 && m.Tirones == 10, "tirones: " + m.TironesMin + ", fotogramas " + m.Total); Ok(Math.Abs(m.Media - 97) < 1.5 && Math.Abs(m.PeorTotal - 25) < 1, "toda la partida: " + m.Media.ToString("0.0") + " y " + m.PeorTotal.ToString("0.0"));
            var real = Environment.GetEnvironmentVariable("EXE_NOC_CSV"); if (real != null) foreach (var a in new[] { "v1.csv", "v2.csv" }) { var x = new Fps.Medidor(); foreach (var l in File.ReadLines(Path.Combine(real, a)).Where(q => !q.StartsWith("dwm"))) x.Linea(l); Ok(x.Total > 50 && x.Media > 2 && x.Media < 200, "datos de verdad (" + a + "): " + x.Total + " fotogramas, media " + x.Media.ToString("0.0")); }
            Ok(new Fps.Medidor().Ahora == -1, "sin datos"); Fps.Apuntar(m, "Corto", 30); Fps.Apuntar(m, "Juego de prueba con un nombre larguísimo que no cabe", 3700); Ok(Fps.D_.L.Count == 1 && Almacen.Leer<Fps.Datos>("fps/partidas.json").L[0].Media == 97, "se apunta la partida, y las cortas no"); L("      permiso de verdad: " + Fps.Permiso + ", apuntado: " + Fps.Pedido);
            Fps.PruebaPermiso = false; Fps.Mostrar(); Foto(Fps.V, "fps1"); Ok(Hay(Fps.V, "DAR PERMISO"), "pide permiso"); Clic(Fps.V, "DAR PERMISO"); Ok(Hay(Fps.V, "FALTA UN PASO"), "falta reiniciar"); Clic(Fps.V, "ENCENDER"); Ok(await Esperar(() => App.Aj.FpsActivo, 30000) && Fps.Hay, "se enciende y baja el contador"); Clic(Fps.V, "+ GRÁFICA"); Cortados(Fps.V); Foto(Fps.V, "fps2"); Fps.PruebaPermiso = true; Clic(Fps.V, "GRANDE"); Clic(Fps.V, "QUITAR"); Ok(Hay(Fps.V, "¿SEGURO?"), "pregunta antes de quitar"); Foto(Fps.V, "fps3"); Clic(Fps.V, "ENCENDIDO"); Ok(!App.Aj.FpsActivo, "se apaga");
        }

        [STAThread]
        static void Main()
        {
            Directory.CreateDirectory(Sal); var err = Path.Combine(Tmp, "exe_errores.txt"); Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; var p = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; bool ya = false; var t = new System.Windows.Forms.Timer { Interval = 200 };
            t.Tick += async (o, e) =>
            {
                if (ya) return; var c = Todos(p).OfType<Button>().FirstOrDefault(b => b.Text.StartsWith("CONTINUAR") && b.Visible); if (c != null) { typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { EventArgs.Empty }); return; } if (p.Ocupado || p.IntroActiva) return; ya = true; t.Stop();
                var sk = Environment.GetEnvironmentVariable("EXE_NOC_SKIN") ?? "SeaDrive"; App.Archivadas.Remove(sk); App.Panel.AplicarSkin(sk); await Task.Delay(1200);
                try { await (Task)typeof(PruebaNoche).GetMethod(Parte, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null); } catch (Exception ex) { Ok(false, "se ha roto: " + ex); }
                Ok(!File.Exists(err), "sin errores internos" + (File.Exists(err) ? "\n" + File.ReadAllText(err) : "")); L("FALLOS: " + fallos); try { Nuevas.CerrarTodo(); } catch { } p.Hide(); Application.ExitThread();
            };
            t.Start(); Application.Run(p); Environment.Exit(fallos);
        }
    }
}
