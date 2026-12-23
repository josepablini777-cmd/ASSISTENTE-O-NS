// La extensión «Luces de más marcas» (Nucleo\LucesMotor.cs) con el OpenRGB de verdad. No cambia ningún color. EXE_MOTOR = carpeta de prueba.
//   EXE_LUCES_PARTE=0: baja, instala y mira el candado (OpenRGB no llega a mirar ningún aparato).   1: lo abre de verdad con el candado y mira qué sale. Pásala con: bash pruebas/luces_motor.sh
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace Exe.Pruebas
{
    public static class PruebaLucesMotor
    {
        static int fallos; static void Ok(bool ok, string t) { if (!ok) fallos++; Console.WriteLine((ok ? "OK    " : "FALLO ") + t); }
        [STAThread]
        public static void Main()
        {
            var parte = Environment.GetEnvironmentVariable("EXE_LUCES_PARTE"); Programa.Iniciar(); App.Aj.LucesActivo = false; var e = Extensiones.De("luces");
            if (parte == "0")
            {
                int t0 = Environment.TickCount; Ok(!Extensiones.Lista(e), "al principio no está"); bool r = LucesMotor.Instalar().Result; Ok(r && Extensiones.Lista(e), "instalada en " + (Environment.TickCount - t0) / 1000 + " s " + LucesMotor.UltimoError);
                var todos = Directory.GetFiles(LucesMotor.Dir, "*", SearchOption.AllDirectories); Ok(todos.All(x => !x.EndsWith(".bin") && !x.EndsWith(".zip")), "sin módulos .bin ni restos; ocupa " + todos.Sum(x => new FileInfo(x).Length) / 1048576 + " MB");
                var f = Path.Combine(LucesMotor.Dir, "p.json"); int n = LucesMotor.Cerrojo(f); var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var d = (Dictionary<string, object>)js.DeserializeObject(File.ReadAllText(Path.Combine(LucesMotor.Dir, "defecto.json"))); var c = (Dictionary<string, object>)((Dictionary<string, object>)((Dictionary<string, object>)js.DeserializeObject(File.ReadAllText(f)))["Detectors"])["detectors"];
                var si = File.ReadAllLines(Path.Combine(App.Raiz, "datos", "luces_si.txt")); Ok(n > 400 && n <= si.Length, d.Count + " nombres, " + n + " encendidos de " + si.Length + " permitidos; no salen: " + string.Join("; ", si.Where(x => !d.ContainsKey(x))));
                Ok(d.Keys.Count(k => k.Contains("Mystic")) > 0 && c.Where(x => System.Text.RegularExpressions.Regex.IsMatch(x.Key, "Mystic|DRAM|DDR|ENE|Motherboard|Aura|GPU|Sinowealth|Fusion|Polychrome|Hue|E1.31")).All(x => !(bool)x.Value), "placas, RAM y gráficas: apagadas (" + d.Keys.Count(k => k.Contains("MSI")) + " de MSI)");
                Ok(Process.GetProcessesByName("OpenRGB").Length == 0, "no queda ninguno abierto");
                // una lista rota no se usa
                var def = Path.Combine(LucesMotor.Dir, "defecto.json"); var b = File.ReadAllText(def); File.WriteAllText(def, "{\"a\":true}"); bool para = false; try { LucesMotor.Cerrojo(f); } catch { para = true; } Ok(para, "con la lista rota no se abre"); File.WriteAllText(def, b); File.Delete(f);
            }
            else if (parte == "1")
            {
                Luces.DeVerdad = true; int t = Environment.TickCount; var l = Luces.YaBuscado().Result; Ok(!Luces.Buscando, "busca en " + (Environment.TickCount - t) + " ms: " + string.Join(", ", l.Select(x => x.Id + " / " + x.Tipo + " / " + x.Via)));
                Thread.Sleep(1500); Ok(!LucesMotor.Vivo && Process.GetProcessesByName("OpenRGB").Length == 0, "con las luces apagadas, después de mirar se cierra");
                Ok(LucesMotor.Abrir(), "se abre otra vez"); Thread.Sleep(3000); using (var p = Process.GetProcessById(LucesMotor.Pid)) { p.Refresh(); double c0 = p.TotalProcessorTime.TotalMilliseconds; Thread.Sleep(5000); p.Refresh(); Ok(p.MainWindowHandle == IntPtr.Zero, $"sin ventana; {p.PrivateMemorySize64 / 1048576} MB ({p.WorkingSet64 / 1048576} a la vista), {(p.TotalProcessorTime.TotalMilliseconds - c0) / 50:0.0} % de un núcleo"); }
                LucesMotor.Parar(); Ok(!LucesMotor.Vivo, "se cierra");
                // su propio diario: qué ha llegado a mirar. Solo lo permitido; a la placa, nada
                var si = new HashSet<string>(File.ReadAllLines(Path.Combine(App.Raiz, "datos", "luces_si.txt"))); var lin = Directory.GetFiles(LucesMotor.Dir, "*.log", SearchOption.AllDirectories).SelectMany(File.ReadAllLines).ToList(); var enc = lin.Select(x => System.Text.RegularExpressions.Regex.Match(x, @"\[DetectionManager\] (.+) is enabled")).Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToList();
                Ok(lin.Any(x => x.Contains("Detecting I2C devices")) && lin.Count(x => x.Contains("is disabled")) > 100, "el diario está: " + lin.Count + " líneas, " + lin.Count(x => x.Contains("is disabled")) + " cosas saltadas"); Ok(enc.All(si.Contains), "encendido solo lo permitido: " + string.Join("; ", enc)); Ok(!lin.Any(x => System.Text.RegularExpressions.Regex.IsMatch(x, "Found Board|read enable packet|Registering RGB controller")), "a la placa no le pregunta nada: " + string.Join("; ", lin.Where(x => x.Contains("Mystic Light Common") || x.Contains("0DB0:")).Select(x => x.Substring(x.IndexOf(']') + 1)).Distinct())); Ok(Extensiones.Borrar(e) == null && !Directory.Exists(LucesMotor.Dir) && !Extensiones.Propia(e), "se borra entera");
            }
            var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); Ok(!File.Exists(err), "errores internos: " + (File.Exists(err) ? File.ReadAllText(err) : "0")); Console.WriteLine("fallos: " + fallos); Environment.Exit(fallos);
        }
    }
}
