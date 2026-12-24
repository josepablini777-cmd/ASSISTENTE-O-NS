// Prueba de las cuatro prácticas: ¿Qué arranca?, Audio a texto, Foto sin ubicación y ¿Contraseña robada? Ventanas en X = -5000.
// Pásala con: bash pruebas/practicas.sh <carpeta nueva>. Nunca cambia lo que arranca de verdad (registro y carpetas de mentira).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace Exe.Pruebas
{
    public static class PruebaPracticas
    {
        static readonly string Parte = Environment.GetEnvironmentVariable("EXE_PRA_PARTE") ?? "a", Tmp = Path.GetTempPath(); static int fallos; static readonly object candado = new object();
        static void Ok(bool ok, string t) { lock (candado) { if (!ok) fallos++; File.AppendAllText(Path.Combine(Tmp, "resultado.txt"), (ok ? "OK    " : "FALLO ") + t + "\r\n"); } }
        static void Dato(string t) { lock (candado) File.AppendAllText(Path.Combine(Tmp, "resultado.txt"), "      " + t + "\r\n"); }
        static async Task<bool> Esperar(Func<bool> f, int ms = 8000) { int t = Environment.TickCount; while (!f()) { if (Environment.TickCount - t > ms) return false; await Task.Delay(50); } return true; }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static void Clic(Form f, string t) { var b = Todos(f).OfType<Button>().FirstOrDefault(x => x.Text.StartsWith(t)); if (b == null) Ok(false, "falta el botón " + t); else b.PerformClick(); }
        static void Foto(Form f, string n) { Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size)); b.Save(Path.Combine(Tmp, n + ".png")); } }

        // ---------- qué arranca ----------
        static readonly string Reg = @"Software\c00lgui_prueba_" + System.Diagnostics.Process.GetCurrentProcess().Id;
        static void Pon(string k, string v, object x) { using (var r = Registry.CurrentUser.CreateSubKey(Reg + "\\" + k)) r.SetValue(v, x); }
        static byte[] Lee(string k, string v) { using (var r = Registry.CurrentUser.OpenSubKey(Reg + "\\" + k)) return r?.GetValue(v) as byte[]; }
        static async Task Arr()
        {
            const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Apr = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\", Mod = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\";
            string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe"), dir = Environment.GetEnvironmentVariable("EXE_ARR_DIR"), esp = Path.Combine(dir, "con espacios"); foreach (var d in new[] { "mio", "todos", "con espacios" }) Directory.CreateDirectory(Path.Combine(dir, d)); File.Copy(cmd, Path.Combine(esp, "mi programa.exe"), true);
            Pon("HKCU\\" + Run, "Steam", "\"" + cmd + "\" -silent"); Pon("HKCU\\" + Run, "Discord", cmd + " --start"); Pon("HKCU\\" + Run, "SinComillas", Path.Combine(esp, "mi programa.exe") + " /x"); Pon("HKCU\\" + Run, "Fantasma", "\"C:\\no existe\\nada.exe\""); Pon("HKCU\\" + Run, "Apagado", cmd); Pon("HKCU\\" + Apr + "Run", "Apagado", new byte[] { 3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 });
            Pon("HKLM\\" + Run, "SecurityHealth", cmd); Pon("HKLM\\" + Apr + "Run", "SecurityHealth", new byte[] { 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }); Pon("HKLM32\\" + Run, "RadminVPN", cmd); File.WriteAllText(Path.Combine(dir, "mio", "Cosa.bat"), ""); File.WriteAllText(Path.Combine(dir, "todos", "Otra.bat"), ""); File.WriteAllText(Path.Combine(dir, "mio", "desktop.ini"), "");
            Pon("HKCU\\" + Mod + @"Repository\Packages\5319275A.WhatsAppDesktop_2.1_x64__abc", "DisplayName", "WhatsApp"); Pon("HKCU\\" + Mod + @"SystemAppData\5319275A.WhatsAppDesktop_abc\tarea", "State", 2); Pon("HKCU\\" + Mod + @"SystemAppData\Vieja.App_abc\tarea", "State", 2);
            var l = Arranques.Leer(); Arranques.Cosa C(string v) => l.FirstOrDefault(c => c.Id.EndsWith(v)); foreach (var c in l) Dato((c.Si ? "[x] " : "[ ] ") + c.Nombre + " | " + c.Va + " | " + c.Que);
            Ok(l.Count == 10, "salen las 10 (sin desktop.ini ni la app quitada): " + l.Count); Ok(!C("Apagado").Si && C("SecurityHealth").Si && C("Steam").Si, "sabe cuál está apagada (03 = no, 04 = sí)"); Ok(C("Fantasma").Falta && C("Fantasma").Va == Arranques.Consejo.Quita, "programa que ya no está"); Ok(!C("SinComillas").Falta && C("SinComillas").Ruta.EndsWith("mi programa.exe"), "ruta con espacios y sin comillas: " + C("SinComillas").Ruta);
            Ok(C("SecurityHealth").Va == Arranques.Consejo.Deja && C("SecurityHealth").Admin && !C("Steam").Admin, "la de Windows, mejor dejarla, y pide permiso");
            foreach (var c in l.ToList()) { bool era = c.Si; Ok(Arranques.Poner(c, !era) == null, "cambia " + c.Nombre); Ok(Arranques.Leer().First(x => x.Id == c.Id).Si == !era, "   y se lee cambiada"); Ok(Arranques.Poner(c, era) == null && Arranques.Leer().First(x => x.Id == c.Id).Si == era, "   y vuelve"); }
            Arranques.Poner(C("Steam"), false); var b = Lee("HKCU\\" + Apr + "Run", "Steam"); Ok(b != null && b.Length == 12 && b[0] == 3 && Math.Abs((DateTime.FromFileTimeUtc(BitConverter.ToInt64(b, 4)) - DateTime.UtcNow).TotalMinutes) < 1, "apagado como lo escribe Windows"); Arranques.Poner(C("RadminVPN"), false); Ok(Lee("HKLM\\" + Apr + "Run32", "RadminVPN")?[0] == 3, "los de 32 bits van a Run32"); Arranques.Poner(C("Steam"), true); Arranques.Poner(C("RadminVPN"), true);
            var f = await Abrir("arranque", () => Arranques.Ventana); await Esperar(() => !Arranques.Mirando); Foto(f, "a_ventana"); var i = Todos(f).OfType<Interruptor>().First(x => x.Text == "Steam"); i.Checked = false; await Esperar(() => !Arranques.Cambiando); Ok(Lee("HKCU\\" + Apr + "Run", "Steam")[0] == 3 && Arranques.Dicho.Contains("ya no arrancará"), "con el interruptor: " + Arranques.Dicho); Foto(f, "a_apagado");
            // la nuestra: es el mismo acceso directo que Ajustes
            Ok(VentanaAjustes.IniciarConWindows(true) == null, "c00lgui en Inicio"); await Arranques.Mirar(); i = Todos(f).OfType<Interruptor>().FirstOrDefault(x => x.Text == "c00lgui"); Ok(i != null && i.Checked, "sale c00lgui"); i.Checked = false; await Esperar(() => !Arranques.Cambiando); Ok(!File.Exists(Path.Combine(dir, "mio", "ASSISTENTE-O-NS.lnk")), "apagarla quita el acceso directo"); i.Checked = true; await Esperar(() => !Arranques.Cambiando); Ok(File.Exists(Path.Combine(dir, "mio", "ASSISTENTE-O-NS.lnk")), "y encenderla lo pone");
        }
        static async Task Real()
        {
            int t = Environment.TickCount; var l = Arranques.Leer(); Dato("en " + (Environment.TickCount - t) + " ms"); foreach (var c in l) Dato((c.Si ? "[x] " : "[ ] ") + c.Nombre + " | " + c.Va + (c.Admin ? " | admin" : "") + " | " + c.Que); Ok(l.Count > 5, "lee este PC: " + l.Count);
            Ok(Arranques.Poner(l[0], false) != null && Arranques.Leer().Count(c => c.Si) == l.Count(c => c.Si), "sin DeVerdad no cambia nada"); var f = await Abrir("arranque", () => Arranques.Ventana); await Esperar(() => !Arranques.Mirando); Foto(f, "r_ventana");
        }

        // ---------- contraseña ----------
        static readonly List<string> pedidos = new List<string>(); static string respuesta = ""; static int codigo = 200;
        static void Servidor(int puerto)
        {
            var s = new TcpListener(IPAddress.Loopback, puerto); s.Start(); new Thread(() => { while (true) try { using (var c = s.AcceptTcpClient()) using (var n = c.GetStream()) { var b = new byte[8192]; int k = n.Read(b, 0, b.Length); lock (pedidos) pedidos.Add(Encoding.UTF8.GetString(b, 0, k)); var d = Encoding.UTF8.GetBytes(respuesta); var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + codigo + " X\r\nContent-Length: " + d.Length + "\r\nConnection: close\r\n\r\n"); n.Write(h, 0, h.Length); n.Write(d, 0, d.Length); } } catch { } }) { IsBackground = true }.Start();
        }
        static async Task Cla()
        {
            // SHA-1("password") = 5BAA6 1E4C9B93F3F0682250B6CF8331B7EE68FD8
            var f = await Abrir("clave", () => Filtrada.Ventana); Ok(Filtrada.Caja.UseSystemPasswordChar, "sale con puntos"); Foto(f, "c_vacia"); respuesta = "0018A45C4D1DEF81644B54AB7F969B88D65:3\r\n1E4C9B93F3F0682250B6CF8331B7EE68FD8:1234567\r\n011053FD0102E94D6AE2F8B83D76FAF94F6:0"; Filtrada.Caja.Text = "password"; Clic(f, "MIRAR"); await Esperar(() => !Filtrada.Mirando); Ok(Filtrada.Titulo.Contains("567 veces"), Filtrada.Titulo); Foto(f, "c_robada");
            string p; lock (pedidos) p = pedidos[0]; Ok(p.StartsWith("GET /range/5BAA6 HTTP") && p.Contains("Add-Padding: true") && !p.ToLower().Contains("password") && !p.ToUpper().Contains("1E4C9"), "solo salen 5 letras: " + p.Replace("\r\n", " / ")); Ok(Filtrada.Caja.Text == "" && Filtrada.Caja.UseSystemPasswordChar, "la caja se vacía");
            respuesta = "1E4C9B93F3F0682250B6CF8331B7EE68FD8:0\r\n"; Ok(await Filtrada.Veces("password") == 0, "el relleno (0 veces) no cuenta"); respuesta = "0018A45C4D1DEF81644B54AB7F969B88D65:3"; Filtrada.Caja.Text = "otra-Ñandú-cosa"; await Filtrada.Mirar(); Ok(Filtrada.Titulo.StartsWith("No sale"), Filtrada.Titulo); Foto(f, "c_limpia");
            respuesta = "<html>Entra en la wifi</html>"; Filtrada.Caja.Text = "otra-Ñandú-cosa"; await Filtrada.Mirar(); Ok(Filtrada.Titulo.StartsWith("No he podido"), "una wifi con página de entrada no es «no sale»"); codigo = 503; Filtrada.Caja.Text = "otra-Ñandú-cosa"; await Filtrada.Mirar(); Ok(Filtrada.Titulo.StartsWith("No he podido"), "web caída"); Foto(f, "c_fallo");
            var log = Path.Combine(Tmp, "exe_errores.txt"); Ok(File.Exists(log) && !File.ReadAllText(log).Contains("andú"), "el registro de errores no la lleva"); File.Delete(log);   // los dos errores son a propósito
            Filtrada.Caja.Text = "a medias"; f.Hide(); Ok(Filtrada.Caja.Text == "" && Filtrada.Titulo == "", "al cerrar no queda nada");
            Environment.SetEnvironmentVariable("EXE_CLA_URL", null); try { var n = await Filtrada.Veces("password"); Ok(n > 1000000, "de verdad, «password»: " + n); Ok(await Filtrada.Veces(Guid.NewGuid() + "c00l") == 0, "de verdad, una inventada: no sale"); } catch (Exception ex) { Ok(false, "la web de verdad: " + ex.Message); }
        }

        // ---------- fotos ----------
        static byte[] B(params object[] x) { var m = new MemoryStream(); foreach (var o in x) { var b = o is string s ? Encoding.GetEncoding(28591).GetBytes(s) : o is byte[] y ? y : o is ushort u ? new[] { (byte)(u >> 8), (byte)u } : o is uint w ? new[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w } : new[] { (byte)(int)o }; m.Write(b, 0, b.Length); } return m.ToArray(); }
        // Exif con marca, modelo, giro 6, fecha y GPS (40° 25' 0.48" N, 3° 42' 13.68" O: la Puerta del Sol)
        static byte[] ExifTiff()
        {
            ushort S(int v) => (ushort)v; uint L(int v) => (uint)v; byte[] E(int k, int t, int n, object v) => B(S(k), S(t), L(n), v);
            // hoja 0 en 8: 5 entradas (66 bytes) → datos en 74
            int marca = 74, fecha = 74 + 6, gps = fecha + 20, lat = gps + 2 + 4 * 12 + 4, lon = lat + 24;
            return B("MM", S(42), L(8), S(5), E(0x10F, 2, 6, L(marca)), E(0x110, 2, 4, "X1\0\0"), E(0x112, 3, 1, B(S(6), S(0))), E(0x132, 2, 20, L(fecha)), E(0x8825, 4, 1, L(gps)), L(0), "Movil\0", "2026:12:20 18:30:00\0",
                S(4), E(1, 2, 2, "N\0\0\0"), E(2, 5, 3, L(lat)), E(3, 2, 2, "W\0\0\0"), E(4, 5, 3, L(lon)), L(0), L(40), L(1), L(25), L(1), L(48), L(100), L(3), L(1), L(42), L(1), L(1368), L(100));
        }
        static byte[] Seg(int m, byte[] d) => B(0xFF, m, (ushort)(d.Length + 2), d);
        static byte[] Caja(string t, params object[] x) { var d = B(x); return B((uint)(d.Length + 8), t, d); }
        static Bitmap Dibujo() { var b = new Bitmap(400, 300); using (var g = Graphics.FromImage(b)) { g.Clear(Color.SkyBlue); g.FillEllipse(Brushes.Gold, 250, 20, 90, 90); g.FillRectangle(Brushes.SeaGreen, 0, 200, 400, 100); g.FillRectangle(Brushes.Firebrick, 60, 110, 120, 110); } return b; }
        static string Ff(string args) { using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Motor.Ff, "-y -nostdin -v error " + args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })) { var e = p.StandardError.ReadToEndAsync(); var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); if (p.ExitCode != 0) Dato("ffmpeg " + args + ": " + e.Result.Trim()); return o; } }
        static async Task Fot()
        {
            var dir = Path.Combine(Tmp, "fotos ñ"); Directory.CreateDirectory(dir); string R(string n) => Path.Combine(dir, n); byte[] ex = ExifTiff(), jpg, png; var xmp = B("http://ns.adobe.com/xap/1.0/\0", "<x exif:GPSLatitude=\"40,25N\"/>");
            using (var d = Dibujo()) { using (var m = new MemoryStream()) { d.Save(m, System.Drawing.Imaging.ImageFormat.Jpeg); jpg = m.ToArray(); } using (var m = new MemoryStream()) { d.Save(m, System.Drawing.Imaging.ImageFormat.Png); png = m.ToArray(); } }
            byte[] cuerpo = jpg.Skip(2).ToArray(), icc = Seg(0xE2, B("ICC_PROFILE\0", 1, 1, new byte[200])), video = B(new byte[100], Caja("ftyp", "mp42", (uint)0), Caja("moov", Caja("udta", Caja("\u00a9xyz", "+40.4168-003.7038/"))));
            File.WriteAllBytes(R("playa.jpg"), B(0xFF, 0xD8, Seg(0xE1, B("Exif\0\0", ex)), Seg(0xE1, xmp), icc, Seg(0xE2, B("MPF\0MM\0*", (uint)8, new byte[6])), Seg(0xED, "Photoshop".u()), Seg(0xFE, "hecha en casa".u()), cuerpo, video)); File.WriteAllBytes(R("limpia.jpg"), jpg);
            var dd = FotoLimpia.Mirar(R("playa.jpg")); Ok(dd.Sitio && Math.Abs(dd.Lat.Value - 40.4168) < 0.0001 && Math.Abs(dd.Lon.Value + 3.7038) < 0.0001 && dd.Camara == "Movil X1" && dd.Fecha == "2026:12:20 18:30:00" && dd.Giro == 6, "lee la foto: " + dd.Lat + " " + dd.Lon + " " + dd.Camara + " " + dd.Fecha + " giro " + dd.Giro);
            Ok(!FotoLimpia.Mirar(R("limpia.jpg")).Algo, "una foto sin datos: nada"); var antes = File.ReadAllBytes(R("playa.jpg")); var s = FotoLimpia.Limpiar(R("playa.jpg")); var n = File.ReadAllBytes(s); Dato(Path.GetFileName(s) + ": " + antes.Length + " → " + n.Length); Ok(antes.SequenceEqual(File.ReadAllBytes(R("playa.jpg"))), "la original no se toca");
            var tx = Encoding.GetEncoding(28591).GetString(n); Ok(!new[] { "Movil", "GPS", "2026:12", "xap/1.0", "Photoshop", "casa", "\u00a9xyz", "MPF" }.Any(tx.Contains) && tx.Contains("ICC_PROFILE"), "en la copia no queda nada, y los colores sí");
            using (var i = Image.FromFile(s)) { Dato("Windows ve: " + string.Join(" ", i.PropertyIdList.Select(x => x.ToString("X")))); Ok(i.PropertyIdList.Contains(0x112) && i.GetPropertyItem(0x112).Value[0] == 6 && !i.PropertyIdList.Any(x => x < 0x20 || x == 0x10F || x == 0x132), "Windows la abre, con su giro y sin nada más"); }
            File.WriteAllBytes(R("sinmpf.jpg"), B(0xFF, 0xD8, Seg(0xE1, B("Exif\0\0", ex)), icc, cuerpo)); Ok(Ff("-i \"" + R("sinmpf.jpg") + "\" -f md5 -").Trim() is var h1 && h1 != "" && h1 == Ff("-i \"" + s + "\" -f md5 -").Trim(), "la misma imagen, punto por punto"); Ok(Path.GetFileName(FotoLimpia.Limpiar(R("playa.jpg"))) == "playa (sin ubicación 2).jpg", "la segunda no pisa la primera");
            // progresiva (varios trozos de imagen)
            var cod = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders().First(x => x.MimeType == "image/jpeg"); using (var d = Dibujo()) { var pr = new System.Drawing.Imaging.EncoderParameters(2); pr.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.RenderMethod, (long)System.Drawing.Imaging.EncoderValue.RenderProgressive); pr.Param[1] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.ScanMethod, (long)System.Drawing.Imaging.EncoderValue.ScanMethodInterlaced); using (var m = new MemoryStream()) { d.Save(m, cod, pr); var q = m.ToArray(); Dato("trozos de imagen: " + Enumerable.Range(0, q.Length - 1).Count(i => q[i] == 0xFF && q[i + 1] == 0xDA)); File.WriteAllBytes(R("prog.jpg"), B(0xFF, 0xD8, Seg(0xE1, B("Exif\0\0", ex)), q.Skip(2).ToArray())); } } s = FotoLimpia.Limpiar(R("prog.jpg")); Ok(!FotoLimpia.Mirar(s).Algo, "JPG progresivo");
            // PNG: las sumas de control no se miran al quitar trozos
            File.WriteAllBytes(R("captura.png"), B(png.Take(33).ToArray(), (uint)ex.Length, "eXIf", ex, (uint)0, (uint)9, "tEXtAutor\0yo\0", (uint)0, png.Skip(33).ToArray())); File.WriteAllBytes(R("captura.png"), B(png.Take(33).ToArray(), (uint)ex.Length, "eXIf", ex, (uint)0, (uint)8, "tEXtAutor\0yo", (uint)0, png.Skip(33).ToArray())); Ok(FotoLimpia.Mirar(R("captura.png")).Sitio, "PNG con ubicación"); s = FotoLimpia.Limpiar(R("captura.png")); Ok(!FotoLimpia.Mirar(s).Algo && !Encoding.ASCII.GetString(File.ReadAllBytes(s)).Contains("Autor"), "PNG limpio");
            // WebP y AVIF hechos por ffmpeg
            Ff("-i \"" + R("limpia.jpg") + "\" -c:v libwebp \"" + R("w.webp") + "\""); if (File.Exists(R("w.webp")))
            {
                var w = File.ReadAllBytes(R("w.webp")); var v8 = Encoding.ASCII.GetString(w, 12, 4) == "VP8X" ? w.Skip(30).ToArray() : w.Skip(12).ToArray(); byte[] LE(int v) => BitConverter.GetBytes(v); var pad = ex.Length % 2 == 1 ? new byte[1] : new byte[0]; var c = B("VP8X", LE(10), 8, 0, 0, 0, 143, 1, 0, 43, 1, 0, v8, "EXIF", LE(ex.Length), ex, pad); File.WriteAllBytes(R("foto.webp"), B("RIFF", LE(c.Length + 4), "WEBP", c));
                Ok(FotoLimpia.Mirar(R("foto.webp")).Sitio, "WebP con ubicación"); s = FotoLimpia.Limpiar(R("foto.webp")); Ok(!FotoLimpia.Mirar(s).Algo && Ff("-i \"" + R("w.webp") + "\" -f md5 -") == Ff("-i \"" + s + "\" -f md5 -"), "WebP limpio, la misma imagen");
            }
            Ff("-i \"" + R("limpia.jpg") + "\" -frames:v 1 -c:v libsvtav1 -pix_fmt yuv420p \"" + R("a.avif") + "\""); if (File.Exists(R("a.avif"))) Ok(!FotoLimpia.Mirar(R("a.avif")).Algo, "AVIF de verdad sin datos"); else Dato("sin AVIF: este ffmpeg no lo hace");
            // HEIC como los del iPhone, hecho a mano: Exif en mdat y XMP en idat
            foreach (var enIdat in new[] { false, true })
            {
                var exh = B((uint)6, "Exif\0\0", ex); byte[] ft = Caja("ftyp", "heic", (uint)0, "mif1heic"); byte[] Inf(int id, string t, string m = "") => Caja("infe", (uint)0x02000000, (ushort)id, (ushort)0, t, 0, m); int medio = 0; byte[] Meta() => Caja("meta", (uint)0, Caja("hdlr", (uint)0, (uint)0, "pict", new byte[13]), Caja("iinf", (uint)0, (ushort)3, Inf(1, "hvc1"), Inf(2, "Exif"), Inf(3, "mime", "application/rdf+xml\0")), Caja("idat", xmp, enIdat ? exh : new byte[0]),
                    Caja("iloc", (uint)0x01000000, 0x44, 0x00, (ushort)3, (ushort)1, (ushort)0, (ushort)0, (ushort)1, (uint)medio, (uint)50, (ushort)2, (ushort)(enIdat ? 1 : 0), (ushort)0, (ushort)1, (uint)(enIdat ? xmp.Length : medio + 50), (uint)exh.Length, (ushort)3, (ushort)1, (ushort)0, (ushort)1, (uint)0, (uint)xmp.Length));
                medio = ft.Length + Meta().Length + 8; var imagen = Enumerable.Range(1, 50).Select(i => (byte)i).ToArray(); var ru = R(enIdat ? "iphone2.heic" : "iphone.heic"); File.WriteAllBytes(ru, B(ft, Meta(), Caja("mdat", imagen, enIdat ? new byte[0] : exh), Caja("mpvd", video)));
                var dh = FotoLimpia.Mirar(ru); Ok(dh.Sitio && dh.Camara == "Movil X1" && dh.Lat != null, "HEIC: lee la ubicación"); s = FotoLimpia.Limpiar(ru); n = File.ReadAllBytes(s); tx = Encoding.GetEncoding(28591).GetString(n); Ok(!FotoLimpia.Mirar(s).Algo && !tx.Contains("Movil") && !tx.Contains("GPS") && !tx.Contains("\u00a9xyz") && n.Length == new FileInfo(ru).Length && n.Skip(medio).Take(50).SequenceEqual(imagen), "HEIC limpio, la imagen en su sitio");
            }
            foreach (var (no, da) in new[] { ("rota.jpg", antes.Take(300).ToArray()), ("nada.jpg", new byte[0]), ("texto.png", B("hola, esto no es una foto")), ("corta.png", png.Take(80).ToArray()) }) { File.WriteAllBytes(R(no), da); try { FotoLimpia.Limpiar(R(no)); Ok(false, no + " tenía que decir que no"); } catch (FotoLimpia.NoVale e) { Ok(true, no + ": " + e.Message); } }
            // la foto cortada al azar: nunca un error raro
            var az = new Random(5); int raros = 0; foreach (var ar in new[] { "playa.jpg", "captura.png", "foto.webp", "iphone.heic" }) if (File.Exists(R(ar))) for (int k = 0; k < 400; k++) { var q = File.ReadAllBytes(R(ar)); for (int j = 0; j < 4; j++) q[az.Next(Math.Min(q.Length, 700))] = (byte)az.Next(256); File.WriteAllBytes(R("azar.bin"), q); try { FotoLimpia.Mirar(R("azar.bin")); } catch (FotoLimpia.NoVale) { } catch (Exception e) { if (raros++ < 3) Dato(ar + " " + e.GetType().Name + " " + e.StackTrace.Split('\n')[0]); } } Ok(raros == 0, "1600 fotos estropeadas sin errores raros: " + raros); File.Delete(R("azar.bin"));
            var f = await Abrir("fotolimpia", () => FotoLimpia.Ventana); Foto(f, "f_vacia"); foreach (var x in Directory.GetFiles(dir, "*sin ubicación*")) File.Delete(x); await FotoLimpia.Añadir(new[] { "playa.jpg", "limpia.jpg", "iphone.heic", "rota.jpg" }.Select(R).ToArray()); Foto(f, "f_miradas"); Clic(f, "HACER 2"); await Esperar(() => !FotoLimpia.Ocupado && FotoLimpia.Copias.Count == 2); await Task.Delay(100); Ok(FotoLimpia.Copias.Count == 2 && FotoLimpia.Copias.All(File.Exists), "dos copias desde la ventana"); Foto(f, "f_hechas");
            var me = App.Panel.SoltarArchivos(new[] { R("playa.jpg") }); Ok(me.Items.Cast<ToolStripItem>().Any(x => x.Text == "Quitar la ubicación de la foto") && !me.Items.Cast<ToolStripItem>().Any(x => x.Text.StartsWith("Pasar a texto")), "al soltarla en el panel");
        }
        static byte[] u(this string s) => Encoding.ASCII.GetBytes(s);

        // ---------- a texto ----------
        static async Task Tex()
        {
            var par = ATexto.Parrafos(new List<object[]> { new object[] { 0.0, 0.5, "Hola" }, new object[] { 0.5, 1.0, "," }, new object[] { 1.0, 1.5, "clase." }, new object[] { 7.0, 7.5, "Seguimos" } }); Ok(par.Count == 2 && par[0].Texto == "Hola, clase." && par[1].Desde == 7, "párrafos: " + string.Join(" / ", par.Select(p => p.Texto)));
            var wav = Path.Combine(Tmp, "clase de año.wav"); using (var v = new System.Speech.Synthesis.SpeechSynthesizer()) { v.SelectVoiceByHints(System.Speech.Synthesis.VoiceGender.NotSet, System.Speech.Synthesis.VoiceAge.NotSet, 0, new System.Globalization.CultureInfo("es-ES")); v.SetOutputToWaveFile(wav); var p = new System.Speech.Synthesis.PromptBuilder(new System.Globalization.CultureInfo("es-ES")); p.AppendText("Buenos días. Hoy vamos a hablar de los volcanes. Un volcán es una abertura en la tierra por donde sale la lava."); p.AppendBreak(TimeSpan.FromSeconds(6)); p.AppendText("El examen es el martes, y entran los temas tres y cuatro."); v.Speak(p); }
            var mudo = Path.Combine(Tmp, "mudo.mp4"); Ff("-f lavfi -i color=blue:s=64x64:d=1 -pix_fmt yuv420p \"" + mudo + "\""); var silencio = Path.Combine(Tmp, "silencio.wav"); Ff("-f lavfi -i anullsrc=r=16000:cl=mono -t 5 \"" + silencio + "\""); var roto = Path.Combine(Tmp, "roto.mp3"); File.WriteAllText(roto, "esto no es un mp3");
            var f = await Abrir("atexto", () => ATexto.Ventana); await Task.Delay(500); Foto(f, "t_vacia"); if (!Subs.Lista) { Ok(false, "no hay IA para probar"); return; }
            var me = App.Panel.SoltarArchivos(new[] { wav }); var it = me.Items.Cast<ToolStripItem>().FirstOrDefault(x => x.Text.StartsWith("Pasar a texto")); Ok(it != null, "al soltarlo en el panel"); int t = Environment.TickCount; it.PerformClick(); await Esperar(() => ATexto.Trabajando); await Task.Delay(600); Foto(f, "t_oyendo"); Ok(await Esperar(() => !ATexto.Trabajando, 70000), "acaba en " + (Environment.TickCount - t) / 1000.0 + " s"); var tx = ATexto.Hoja.Text; Dato(tx.Replace("\r\n", " ⏎ ")); Ok(tx.Contains("volcán") && tx.Contains("lava") && tx.Contains("examen") && tx.Contains("\r\n\r\n") && tx.Length < 260, "lo ha escrito, en dos párrafos"); Foto(f, "t_hecho");
            Clic(f, "CON LOS"); Ok(ATexto.Hoja.Text.StartsWith("[0:0") && ATexto.Hoja.Text.Contains("\n[0:1"), "con los minutos: " + ATexto.Hoja.Text.Substring(0, 30)); Foto(f, "t_minutos"); var sal = Path.Combine(Tmp, "sale.txt"); ATexto.Guardar(sal); Ok(File.ReadAllText(sal) == ATexto.Hoja.Text, "guardar"); ATexto.Hoja.Text += " mío"; Clic(f, "CON LOS"); Ok(ATexto.Hoja.Text.EndsWith(" mío"), "lo cambiado a mano no se pierde sin avisar"); ATexto.Añadir(new[] { roto }); await Esperar(() => !ATexto.Trabajando, 20000); 
            foreach (var (a, d) in new[] { (mudo, "no tiene sonido"), (silencio, "No he oído"), (roto, "No he podido abrir") }) { ATexto.Añadir(new[] { a }); await Esperar(() => !ATexto.Trabajando, 20000); await Task.Delay(50); Ok(ATexto.Dicho.Contains(d), Path.GetFileName(a) + ": " + ATexto.Dicho); }
            var log = Path.Combine(Tmp, "exe_errores.txt"); File.Delete(log);   // los de arriba son a propósito
            ATexto.Añadir(new[] { wav, mudo }); await Task.Delay(700); Clic(f, "CANCELAR"); Ok(await Esperar(() => !ATexto.Trabajando, 5000) && ATexto.Dicho == "Cancelado.", "cancelar: " + ATexto.Dicho); ATexto.Añadir(new[] { mudo, wav }); await Esperar(() => !ATexto.Trabajando, 70000); await Task.Delay(50); Ok(ATexto.Hoja.Text.Contains("=== mudo.mp4 ===") && ATexto.Hoja.Text.Contains("examen") && ATexto.Dicho == "Hechos 1 de 2.", "dos seguidos: " + ATexto.Dicho); File.Delete(log);
            Ok(!Directory.GetFiles(Subs.Dir, "texto_*").Any() && !Directory.GetFiles(Tmp, "texto_*").Any(), "no deja archivos tirados");
        }

        // ---------- botones, voz y skins ----------
        static async Task Ven(VentanaPanel p)
        {
            foreach (var a in new[] { "arranque", "atexto", "fotolimpia", "clave" }) Ok(Botones.DeSerie.Count(b => b.Abrir == "c00lgui:" + a) == 1, "botón " + a); var fr = Voz.Ordenes().SelectMany(x => x.Frases).ToList(); foreach (var o in new[] { "qué arranca con windows", "pasa un audio a texto", "quita la ubicación", "se ha filtrado mi contraseña" }) Ok(fr.Count(x => x == o) == 1, "voz: " + o); Dato("frases de voz repetidas: " + string.Join(", ", fr.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key)));
            File.WriteAllText(App.Ruta("botones.txt"), "Taller | c00lgui:taller\r\nEscáner | c00lgui:escaner\r\nMío | notepad.exe\r\n"); App.Aj.BotonesV = 11; App.Aj.OrdenBotones = "mano"; var nb = string.Join("|", Botones.Cargar().Select(b => b.Nombre)); Ok(nb == "Taller|Audio a texto|Foto sin ubicación|Escáner|¿Contraseña robada?|Mío|¿Qué arranca?" && App.Aj.OrdenBotones == "mano", "botones.txt de antes: " + nb); File.Delete(App.Ruta("botones.txt")); App.Aj.BotonesV = 11; Botones.Cargar(); Ok(App.Aj.OrdenBotones == "mano", "quien eligió su orden, se lo queda");
            foreach (var sk in new[] { "SeaDrive", "Static Miku", "c00lgui" })
            {
                p.AplicarSkin(sk); await Esperar(() => !p.Ocupado && !p.IntroActiva); await Task.Delay(200);
                foreach (var (k, v) in new (string, Func<Form>)[] { ("arranque", () => Arranques.Ventana), ("atexto", () => ATexto.Ventana), ("fotolimpia", () => FotoLimpia.Ventana), ("clave", () => Filtrada.Ventana) }) { var f = await Abrir(k, v); if (k == "arranque") await Esperar(() => !Arranques.Mirando); await Task.Delay(120); Foto(f, "v_" + sk.Replace(" ", "") + "_" + k); }
            }
            App.K = 1.4f; Herramientas.Reescalar(); await Esperar(() => !Arranques.Mirando); await Task.Delay(200); Foto(Arranques.Ventana, "v_grande_arranque"); Foto(ATexto.Ventana, "v_grande_atexto"); Foto(FotoLimpia.Ventana, "v_grande_foto"); Foto(Filtrada.Ventana, "v_grande_clave"); Ok(Arranques.Ventana.Width > 800, "cambiar de tamaño");
        }
        static async Task<Form> Abrir(string k, Func<Form> v) { Herramientas.Abrir(k, null); await Task.Delay(150); Ok(v() != null && v().Visible && v().Left < -4000, "abre " + k); return v(); }

        static async Task Pasos(VentanaPanel p)
        {
            try { if (Parte == "a") await Arr(); else if (Parte == "r") await Real(); else if (Parte == "c") await Cla(); else if (Parte == "f") await Fot(); else if (Parte == "t") await Tex(); else await Ven(p); }
            catch (Exception ex) { Ok(false, "la prueba ha reventado: " + ex); }
            var log = Path.Combine(Tmp, "exe_errores.txt"); Ok(!File.Exists(log), "0 errores internos" + (File.Exists(log) ? ": " + File.ReadAllText(log) : "")); Ok(fallos == 0, "TOTAL fallos: " + fallos); Herramientas.CerrarTodo(); p.Close(); Application.ExitThread();
        }
        [STAThread]
        static void Main()
        {
            File.Delete(Path.Combine(Tmp, "exe_errores.txt")); if (Parte == "c") { Servidor(41990); Environment.SetEnvironmentVariable("EXE_CLA_URL", "http://127.0.0.1:41990"); }
            if (Parte != "r") { Environment.SetEnvironmentVariable("EXE_ARR_REG", Reg); Environment.SetEnvironmentVariable("EXE_ARR_DIR", Path.Combine(Tmp, "inicio")); } Environment.SetEnvironmentVariable("EXE_INICIO", Path.Combine(Tmp, "inicio", "mio"));
            if (Parte == "v") { Pon(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "Steam", Path.Combine(Environment.SystemDirectory, "cmd.exe")); Pon(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "OneDrive", Path.Combine(Environment.SystemDirectory, "cmd.exe")); Pon(@"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", "SecurityHealth", Path.Combine(Environment.SystemDirectory, "cmd.exe")); }
            try
            {
                Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; App.Aj.Posicion = false; App.Aj.Invitados = false; App.Aj.Charla = "nunca"; App.Aj.JuegosAviso = false; App.Aj.MusVolumen = 0;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false); bool ya = false; var t = new Timer { Interval = 200 };
                t.Tick += (s, e) => { var cont = Todos(p).OfType<Button>().FirstOrDefault(b => b.Text.Contains("CONTINUAR")); if (cont != null) { cont.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; t.Stop(); _ = Pasos(p); }; p.Shown += (s, e) => t.Start(); Application.Run(p);
            }
            finally { try { Registry.CurrentUser.DeleteSubKeyTree(Reg, false); } catch { } }
        }
    }
}
