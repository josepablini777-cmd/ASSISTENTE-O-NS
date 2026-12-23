// Prueba de «Actualizar» (bash pruebas/actualizar.sh <carpeta nueva>). Un GitHub de mentira y c00lgui pequeños en carpetas aparte, a la vez:
//  bien · seguido de volver a la anterior | corte = internet se corta a mitad | danado = la huella no coincide | rota = la nueva se cierra sola | colgada = la nueva no contesta
//  luz, luz2 = se va la luz a mitad de cambiar (y otra vez al deshacer) | cogido = un archivo que no se deja cambiar | raro = .zip con rutas de fuera | codigo = carpeta con .git
//  ActPrograma = el c00lgui de esas carpetas (hace lo que ponga en orden.txt y lo cuenta en traza.txt). PruebaActualizarVer = fotos, textos y la versión publicada de verdad.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class ActPrograma
    {
        static void Traza(string t) { for (int i = 0; i < 40; i++) try { File.AppendAllText(App.Ruta("traza.txt"), t + "\r\n"); return; } catch (IOException) { Thread.Sleep(20); } }
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--ayudante") { Programa.Main(args); return; }
            Traza("abre " + EstaVersion.Num);
            new Thread(() =>
            {
                while (App.Panel == null || !App.Panel.IsHandleCreated) Thread.Sleep(50); Thread.Sleep(500); Traza("lista " + EstaVersion.Num); var o = App.Ruta("orden.txt");
                while (true)
                {
                    Thread.Sleep(100); string q; try { if (!File.Exists(o)) continue; q = File.ReadAllText(o); File.Delete(o); } catch (IOException) { continue; }
                    App.Panel.BeginInvoke((Action)(async () =>
                    {
                        if (q == "salir") { App.Panel.Salir(); return; } if (q == "volver") { Traza("volver " + Cambiazo.LaDeAntes); if (!Actualizar.Reiniciar(true)) Traza("error " + Actualizar.Error); return; }
                        await Actualizar.Mirar(); Traza("hay " + Actualizar.Ultima?.Num + " " + Actualizar.NoPuede); await Actualizar.Bajar(); if (Cambiazo.Preparada == "") { Traza("error " + Actualizar.Error); return; } if (!Actualizar.Reiniciar()) Traza("error " + Actualizar.Error);
                    }));
                }
            }) { IsBackground = true }.Start();
            Programa.Main(args); Traza("cierra " + EstaVersion.Num);
        }
    }
    public static class ActRota { static void Main(string[] a) { if (a.Length > 0 && a[0] == "--ayudante") Programa.Main(a); } }
    public static class ActColgada { static void Main(string[] a) { if (a.Length > 0 && a[0] == "--ayudante") Programa.Main(a); else Thread.Sleep(120000); } }

    public static class PruebaActualizar
    {
        static string B, Base; static int fallos; static readonly object l = new object();
        static void Ok(string q, bool c, string t) { lock (l) { if (!c) fallos++; Console.WriteLine((c ? "OK    " : "FALLO ") + q + ": " + t); } }
        static readonly string[] Suyo = { "skin.txt", "ajustes.txt", "botones.txt", "archivadas.txt", @"herramientas\charla\ia.gguf" };
        static void CopiarDir(string a, string b) { foreach (var f in Directory.GetFiles(a, "*", SearchOption.AllDirectories)) { var d = Path.Combine(b, f.Substring(a.Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(d)); File.Copy(f, d, true); } }
        static string Sha(byte[] b) { using (var h = SHA256.Create()) return string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))); }
        static Dictionary<string, string> Huellas(string d) => Directory.GetFiles(d, "*", SearchOption.AllDirectories).Select(f => f.Substring(d.Length + 1)).Where(r => !r.StartsWith(@"actualizar\") && !r.StartsWith(@"tmp\") && !Regex.IsMatch(r, @"^(traza|orden|usos|ajustes)\.txt$|^musica\.cache$")).ToDictionary(r => r, r => { using (var f = new FileStream(Path.Combine(d, r), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(f)); });

        static byte[] Zip(string exe, bool raro)
        {
            var m = new MemoryStream(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true))
            {
                void P(string n, byte[] b) { using (var s = z.CreateEntry(n, CompressionLevel.Fastest).Open()) s.Write(b, 0, b.Length); } void T(string n, string t) => P(n, Encoding.UTF8.GetBytes(t));
                foreach (var f in Directory.GetFiles(Base, "*", SearchOption.AllDirectories)) { var r = f.Substring(Base.Length + 1).Replace('\\', '/'); if (r != "EXE.exe" && r != "lore/cambia.md") P(r, File.ReadAllBytes(f)); }
                T("lore/cambia.md", "NUEVO"); T("lore/estreno/uno.md", "NUEVO"); T("skins/estreno.txt", "NUEVO"); T("README.md", "NUEVO"); T("src/x.cs", "NUEVO"); T("herramientas/charla/ia.gguf", "MAL"); foreach (var s in Suyo.Take(4)) T(s, "MAL");
                if (raro) T("../fuera.txt", "MAL"); P("EXE.exe", File.ReadAllBytes(Path.Combine(B, exe)));
            }
            return m.ToArray();
        }
        static (string url, Func<int> veces) Servidor(byte[] zip, bool corte, bool danado)
        {
            var srv = new TcpListener(IPAddress.Loopback, 0); srv.Start(); var u = "http://127.0.0.1:" + ((IPEndPoint)srv.LocalEndpoint).Port; int veces = 0; var sha = Sha(zip); if (danado) { zip = (byte[])zip.Clone(); zip[zip.Length / 2] ^= 255; }
            new Thread(() =>
            {
                while (true) { var c = srv.AcceptTcpClient(); Task.Run(() => { try { using (c) using (var s = c.GetStream()) {
                    var r = new StreamReader(s, Encoding.ASCII); var q = r.ReadLine() ?? ""; string x; long de = 0; while (!string.IsNullOrEmpty(x = r.ReadLine())) { var m = Regex.Match(x, @"^Range: bytes=(\d+)-", RegexOptions.IgnoreCase); if (m.Success) de = long.Parse(m.Groups[1].Value); }
                    byte[] b; bool z = q.Contains(".zip"); if (z) { b = zip; veces++; } else b = Encoding.UTF8.GetBytes("{\"tag_name\":\"v9.9\",\"name\":\"c00lgui v9.9\",\"body\":\"## Hola\",\"assets\":[{\"name\":\"c00lgui-v9.9.zip\",\"size\":" + zip.Length + ",\"digest\":\"sha256:" + sha + "\",\"browser_download_url\":\"" + u + "/c00lgui-v9.9.zip\"}]}");
                    var h = Encoding.ASCII.GetBytes($"HTTP/1.1 {(de > 0 ? "206 Partial" : "200 OK")}\r\nContent-Length: {b.Length - de}\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length); long n = b.Length - de; if (z && corte && veces < 3) n /= 3; s.Write(b, (int)de, (int)n); s.Flush();
                } } catch (IOException) { } }); }
            }) { IsBackground = true }.Start(); return (u, () => veces);
        }
        static bool Esperar(Func<bool> c, int s) { for (int t = Environment.TickCount; Environment.TickCount - t < s * 1000; Thread.Sleep(100)) if (c()) return true; return false; }

        static void Caso(string q, string exe, int corteLuz = -1)
        {
            var d = Path.Combine(B, "casos", q, "c00l gui ñ"); CopiarDir(Base, d); File.Copy(Path.Combine(B, "vieja.exe"), Path.Combine(d, "EXE.exe"), true); string R(string x) => Path.Combine(d, x); void W(string x, string t) { Directory.CreateDirectory(Path.GetDirectoryName(R(x))); File.WriteAllText(R(x), t, new UTF8Encoding(true)); }
            W("skin.txt", "c00lgui"); W("ajustes.txt", "Sonido = no\r\nIntros = no\r\nGuia = si\r\nJuegosAviso = no\r\nActAviso = no\r\nSentado = nunca\r\nVozTecla = no\r\nVolumen = 37\r\n"); W("botones.txt", "Mío | notepad.exe\r\n"); W("archivadas.txt", "Kalo\r\n"); W(@"herramientas\charla\ia.gguf", "LA IA"); W("lore\\cambia.md", "VIEJO"); W("mio.txt", "algo del usuario"); Directory.CreateDirectory(R("tmp")); if (q == "codigo") Directory.CreateDirectory(R(".git"));
            var (url, veces) = Servidor(Zip(exe, q == "raro"), q == "corte", q == "danado"); var env = new Dictionary<string, string> { ["TEMP"] = R("tmp"), ["TMP"] = R("tmp"), ["EXE_ACT_URL"] = url + "/ultima", ["EXE_ACT_PRUEBA"] = "1", ["EXE_ACT_ESPERA"] = "9", ["EXE_UNICO"] = "act" + q, ["EXE_VOZ_PRUEBA"] = "1", ["EXE_TOR_DATOS"] = R(@"tmp\tor"), ["EXE_TOR_LOCAL"] = "1", ["EXE_DRV_FALSO"] = R(@"tmp\no.json"), ["EXE_DRV_RES"] = R(@"tmp\no.txt"), ["EXE_JUE_DIR"] = R(@"tmp\jue"), ["EXE_CLIP_DIR"] = R(@"tmp\clip"), ["EXE_INICIO"] = R(@"tmp\inicio") }; if (corteLuz >= 0) env["EXE_ACT_CORTE"] = corteLuz.ToString();
            Process Abre() { var i = new ProcessStartInfo(R("EXE.exe"), "--segundo-plano") { UseShellExecute = false, WorkingDirectory = d }; foreach (var kv in env) i.EnvironmentVariables[kv.Key] = kv.Value; return Process.Start(i); }
            string Traza() { try { using (var f = new StreamReader(new FileStream(R("traza.txt"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))) return f.ReadToEnd(); } catch (IOException) { return ""; } } int Veces(string t) => Regex.Matches(Traza(), Regex.Escape(t)).Count; void Orden(string t) => File.WriteAllText(R("orden.txt"), t); string Est() { try { return File.ReadAllLines(R(@"actualizar\diario.txt"))[0]; } catch { return ""; } }
            bool Vivos() => Process.GetProcesses().Any(p => { try { return (p.ProcessName == "EXE" || p.ProcessName == "ayudante") && p.MainModule.FileName.StartsWith(d, StringComparison.OrdinalIgnoreCase); } catch { return false; } });
            FileStream cogido = null; try
            {
                Abre(); Ok(q, Esperar(() => Veces("lista 9.3") == 1, 25), "abre la vieja"); var antes = Huellas(d); if (q == "cogido") cogido = new FileStream(R("lore\\cambia.md"), FileMode.Open, FileAccess.Read, FileShare.Read); Orden("actualizar");
                bool Suyos() => File.ReadAllText(R("skin.txt")) == "c00lgui" && File.ReadAllText(R("ajustes.txt")).Contains("Volumen = 37") && File.ReadAllText(R("botones.txt")).Contains("Mío") && File.ReadAllText(R("archivadas.txt")).Contains("Kalo") && File.ReadAllText(R(@"herramientas\charla\ia.gguf")) == "LA IA" && File.Exists(R("mio.txt"));
                bool Igual(out string dif) { var h = Huellas(d); dif = string.Join(", ", antes.Keys.Union(h.Keys).Where(k => !antes.TryGetValue(k, out var a) || !h.TryGetValue(k, out var b) || a != b)); return dif == ""; }
                if (q == "bien" || q == "corte")
                {
                    Ok(q, Esperar(() => Veces("lista 9.9") == 1, 40), "se cierra, se cambia y abre la nueva"); Ok(q, Esperar(() => Est().StartsWith("bien|9.3|9.9"), 12), "la nueva dice que va: " + Est()); Ok(q, File.ReadAllText(R("lore\\cambia.md")) == "NUEVO" && File.Exists(R(@"lore\estreno\uno.md")) && File.Exists(R(@"skins\estreno.txt")), "archivos cambiados y nuevos"); Ok(q, Suyos(), "lo del usuario y la IA, igual"); Ok(q, !Directory.Exists(R("src")), "no pone el código si no estaba");
                    if (q == "corte") { Ok(q, veces() == 3, "la descarga siguió por donde iba (" + veces() + " veces)"); return; }
                    Ok(q, Esperar(() => !Directory.Exists(R(@"actualizar\nueva")) && !File.Exists(R(@"actualizar\ayudante.exe")), 25), "limpia lo que sobra"); Ok(q, Directory.GetFiles(R(@"actualizar\anterior"), "*", SearchOption.AllDirectories).Length < 8, "solo guarda lo que cambió: " + string.Join(", ", Directory.GetFiles(R(@"actualizar\anterior"), "*", SearchOption.AllDirectories).Select(Path.GetFileName)));
                    Orden("volver"); Ok(q, Esperar(() => Veces("lista 9.3") == 2, 30), "VOLVER A LA ANTERIOR la abre"); Ok(q, Igual(out var di), "y todo queda como al principio " + di); Ok(q, Suyos(), "lo del usuario sigue"); return;
                }
                if (q == "luz" || q == "luz2") { Ok(q, Esperar(() => Est().StartsWith("cambiando") && !Vivos(), 30), "se corta a medias: " + Est()); Ok(q, !Igual(out _), "quedó a medio cambiar"); env.Remove("EXE_ACT_CORTE"); if (q == "luz2") { env["EXE_ACT_CORTE2"] = "3"; Abre(); Ok(q, Esperar(() => Est().StartsWith("deshaciendo") && !Vivos(), 25), "se corta también al deshacer: " + Est()); env.Remove("EXE_ACT_CORTE2"); } Abre(); }
                if (q == "danado" || q == "raro" || q == "codigo") { Ok(q, Esperar(() => Veces("error ") == 1, 40), "lo dice: " + Regex.Match(Traza(), "error .*").Value.Trim() + Regex.Match(Traza(), "hay 9.9.*").Value.Trim().Substring(7)); Ok(q, Veces("abre ") == 1, "no se ha cerrado"); Ok(q, !File.Exists(Path.Combine(d, "..", "fuera.txt")) && !File.Exists(R(@"actualizar\fuera.txt")), "nada fuera de su sitio"); }
                else { Ok(q, Esperar(() => Veces("lista 9.3") == 2, 50), "vuelve a abrir la de antes"); Esperar(() => !File.Exists(R(@"actualizar\diario.txt")), 12); }
                if (cogido != null) { cogido.Dispose(); cogido = null; } Ok(q, Igual(out var dif), "todo como al principio " + dif); Ok(q, Suyos(), "lo del usuario y la IA, igual"); if (q != "danado" && q != "raro" && q != "codigo") Ok(q, File.ReadAllText(R("ajustes.txt")).Contains("ActVisto = 9.9"), "no vuelve a insistir con esa versión");
            }
            catch (Exception ex) { Ok(q, false, ex.ToString()); }
            finally { cogido?.Dispose(); Orden("salir"); Ok(q, Esperar(() => !Vivos(), 20), "al salir no queda nada abierto"); var er = R(@"tmp\exe_errores.txt"); lock (l) Console.WriteLine("      " + q + " errores internos: " + (File.Exists(er) ? string.Join(" // ", File.ReadAllLines(er).Where(x => Regex.IsMatch(x, @"^\d{4}-")).Select(x => x.Length > 230 ? x.Substring(20, 210) : x.Substring(20))) : "0")); }
        }
        static void Main(string[] a)
        {
            B = a[0]; Base = Path.Combine(B, "base"); var solo = a.Length > 1 ? a[1].Split(',') : null; var t = new List<Thread>();
            foreach (var (q, exe, c) in new[] { ("bien", "nueva.exe", -1), ("corte", "nueva.exe", -1), ("danado", "nueva.exe", -1), ("rota", "rota.exe", -1), ("colgada", "colgada.exe", -1), ("luz", "nueva.exe", 2), ("luz2", "nueva.exe", 4), ("cogido", "nueva.exe", -1), ("raro", "nueva.exe", -1), ("codigo", "nueva.exe", -1) })
                if (solo == null || solo.Contains(q)) { var h = new Thread(() => Caso(q, exe, c)); h.Start(); t.Add(h); Thread.Sleep(400); }
            foreach (var h in t) h.Join(); Console.WriteLine("FIN: " + fallos + " fallos"); Environment.Exit(fallos == 0 ? 0 : 1);
        }
    }
}
