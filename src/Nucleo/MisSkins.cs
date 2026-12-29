// =====================================================================
//  HAZ TU PROPIA SKIN (29/12/2026, lo eligió el usuario: «pones una foto, eliges colores, escribes unas frases y ya tienes tu personaje; luego se la pasas a un amigo en un archivo»).
//  Aquí: lo que se guarda, cómo se convierte en una skin normal y el archivo para el amigo. La ventana es Herramientas\MiSkin.cs y lo que pinta, Estilos\Mia.cs.
//   - Cada una en misskins\<id>\ (skin.json y sus fotos), en los datos de c00lgui: al actualizar no se pierde. Va en la copia de lo tuyo.
//   - Una foto nueva es siempre un archivo nuevo: el panel tiene cogida la que se está viendo. Lo que sobra se barre al arrancar.
//   - Borrar = apuntar la fecha. Se borra de verdad a los 30 días.
//   - EL ARCHIVO DE UN AMIGO (.c00lskin, un zip) NO ES DE FIAR: solo se leen los nombres conocidos, con tope de tamaño; el json pasa por Limpia() y las fotos se vuelven a hacer.
//     Dentro no hay programas ni enlaces: solo texto, colores y fotos. No lleva el nombre de Windows de nadie.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using WI = System.Windows.Media.Imaging;
using WM = System.Windows.Media;

namespace Exe
{
    public static class MisSkins
    {
        public const string Grupo = "Mis skins", Ext = ".c00lskin"; const int V = 1, LADO = 900, TOPE = 12 << 20;
        public class Una
        {
            public int Version = V; public string Id = "", Nombre = "", De = "", Fondo = "#17122B", Color = "#FF7AC8", Forma = "marco", Dibujo = "degradado", Mueve = "respira", Sale = "♥", Letra = "Segoe UI", Botones = "redondos", Caracter = "alegre", Foto = "", Hablando = "", Antes = "", Ficha = "", Viene = "", Borrada = "";
            public double Zoom = 1, X = 0, Y = 0; public bool SusColores = true; public List<string> Hola = new List<string>(), Abrir = new List<string>(), Sola = new List<string>(), Clic = new List<string>();
        }
        public static readonly (string id, string n)[] Formas = { ("suelta", "SUELTA"), ("marco", "CON MARCO"), ("redonda", "REDONDA") }, Dibujos = { ("degradado", "DEGRADADO"), ("puntos", "PUNTOS"), ("rayas", "RAYAS"), ("cuadros", "CUADROS"), ("estrellas", "ESTRELLAS"), ("corazones", "CORAZONES"), ("foto", "SU FOTO") }, Mueves = { ("respira", "RESPIRA"), ("baila", "BAILA"), ("quieta", "QUIETA") }, Sales = { ("♥", "♥"), ("★", "★"), ("♪", "♪"), ("!", "!"), ("?", "?"), ("", "NADA") }, Letras = { ("Segoe UI", "NORMAL"), ("Comic Sans MS", "CÓMIC"), ("Impact", "GORDA"), ("Georgia", "LIBRO"), ("Consolas", "MÁQUINA"), ("Bahnschrift", "MODERNA") }, Bots = { ("redondos", "REDONDOS"), ("rectos", "RECTOS") };
        /// fondo y principal, de un clic
        public static readonly (string f, string c)[] Paletas = { ("#17122B", "#FF7AC8"), ("#0B1B33", "#3EC6FF"), ("#0E1F16", "#5BE08A"), ("#240D12", "#FF5A5A"), ("#1F1606", "#FFC23D"), ("#1B1030", "#B08CFF"), ("#101214", "#E8EAED"), ("#FFF3F8", "#E0408A"), ("#EEF6FF", "#1F6FD6"), ("#FFF7E3", "#C2620E"), ("#EFFAF0", "#1D8A46"), ("#0A0A0A", "#FF2E2E") };
        public static readonly List<Una> Todas = new List<Una>(); static string Carpeta => Lab.Ruta("misskins"); public static string Dir(Una u) => Path.Combine(Carpeta, u.Id);
        public static string RutaDe(Una u, string archivo) => string.IsNullOrEmpty(archivo) ? null : Path.Combine(Dir(u), archivo);
        public static Una De(string nombre) => Todas.FirstOrDefault(u => u.Borrada == "" && u.Nombre == nombre); static string Azar => Guid.NewGuid().ToString("N").Substring(0, 10);

        // ---------- leer, guardar y meterlas entre las demás skins ----------
        /// al arrancar: después de las de siempre y antes del vault
        public static void Cargar()
        {
            Todas.Clear(); try
            {
                if (Directory.Exists(Carpeta)) foreach (var d in Directory.GetDirectories(Carpeta).OrderBy(x => new DirectoryInfo(x).CreationTimeUtc))
                {
                    var id = Path.GetFileName(d); if (!Regex.IsMatch(id, "^[0-9a-f]{10}$") || !File.Exists(Path.Combine(d, "skin.json"))) continue; var u = Almacen.Leer<Una>("misskins/" + id + "/skin.json"); u.Id = id; Limpia(u); if (u.Nombre == "") u.Nombre = "Mi skin";
                    if (u.Borrada != "" && DateTime.TryParse(u.Borrada, out var c) && (DateTime.Now - c).TotalDays > 30) { try { Directory.Delete(d, true); } catch { } continue; }
                    Todas.Add(u); Barre(u);
                }
            }
            catch (Exception ex) { App.Log("mis skins", ex); }
            Registra();
        }
        static void Barre(Una u) { var si = new[] { "skin.json", u.Foto, u.Hablando, u.Antes, u.Ficha }; foreach (var f in Directory.GetFiles(Dir(u))) if (!si.Contains(Path.GetFileName(f)) && Regex.IsMatch(Path.GetFileName(f), @"^(foto|ficha)-[0-9a-f]{10}\.(png|gif|jpg)$")) try { File.Delete(f); } catch { } }
        public static void Registra()
        {
            foreach (var n in App.Skins.Where(k => k.Value.Estilo == "mia").Select(k => k.Key).ToList()) { App.Skins.Remove(n); App.OrdenSkins.Remove(n); }
            var g = new Dictionary<string, string>(); var orden = new List<string>();
            foreach (var u in Todas.Where(x => x.Borrada == "")) { u.Nombre = Libre(u.Nombre, u); App.Skins[u.Nombre] = new Skin(u.Nombre, ADatos(u)); App.OrdenSkins.Add(u.Nombre); g[u.Nombre] = u.De == "" ? "" : "de " + u.De; orden.Add(u.Nombre); }
            App.Grupos[Grupo] = g; App.OrdenEnGrupo[Grupo] = orden; if (!App.OrdenGrupos.Contains(Grupo)) App.OrdenGrupos.Add(Grupo);
        }
        /// un nombre que no tenga otra (ni una de las de siempre)
        public static string Libre(string n, Una u) { n = Linea(n, 24); if (n == "") n = "Mi skin"; var b = n; for (int i = 2; App.Skins.Any(k => k.Key.Equals(n, StringComparison.OrdinalIgnoreCase) && k.Value.Estilo != "mia") || Todas.Any(x => x != u && x.Borrada == "" && x.Nombre.Equals(n, StringComparison.OrdinalIgnoreCase)); i++) n = b + " " + i; return n; }
        public static Una Nueva() { var u = new Una { Id = Azar, Nombre = "" }; u.Nombre = Libre("Mi skin", u); Pon(u, "alegre"); Todas.Add(u); Guarda(u); return u; }
        /// guarda y la vuelve a meter en la lista. antes = cómo se llamaba (si la lleva puesta o está en el vault, se sigue con el nombre nuevo)
        public static void Guarda(Una u, string antes = null)
        {
            Limpia(u); u.Nombre = Libre(u.Nombre, u); try { PonFicha(u); } catch (Exception ex) { App.Log("mi skin: ficha", ex); } Almacen.Guardar("misskins/" + u.Id + "/skin.json", u); Registra(); VentanaGrande.OlvidaFoto(antes); VentanaGrande.OlvidaFoto(u.Nombre);
            if (antes != null && antes != u.Nombre) { if (App.Archivadas.Remove(antes)) { App.Archivadas.Add(u.Nombre); Cargador.GuardarArchivadas(); } var p = App.Panel; if (p != null && p.SkinNombre == antes) { p.SkinNombre = u.Nombre; ApuntaPuesta(u.Nombre); } }
        }
        static void ApuntaPuesta(string n) { try { App.Escribir(App.Ruta("skin.txt"), new[] { n }, new UTF8Encoding(true)); } catch (Exception ex) { App.Log("skin.txt", ex); } }
        /// false = ahora no se puede (el panel está cambiando de skin)
        public static bool Borra(Una u) { var p = App.Panel; if (p != null && p.SkinNombre == u.Nombre) { if (p.Ocupado) return false; p.AplicarSkin(App.OrdenSkins.First(n => n != u.Nombre && !App.Archivadas.Contains(n))); } u.Borrada = DateTime.Now.ToString("s"); if (App.Archivadas.Remove(u.Nombre)) Cargador.GuardarArchivadas(); Almacen.Guardar("misskins/" + u.Id + "/skin.json", u); Registra(); return true; }
        public static void Recupera(Una u) { u.Borrada = ""; Guarda(u); }

        // ---------- que todo lo que venga de fuera tenga sentido ----------
        static string Linea(string t, int max) { t = new string((t ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim().TrimStart('#').Trim(); t = Regex.Replace(t, " {2,}", " "); if (t.Length > max) t = t.Substring(0, char.IsHighSurrogate(t[max - 1]) ? max - 1 : max).Trim(); return t; }
        static string DeEstas((string id, string n)[] l, string v) => l.Any(x => x.id == v) ? v : l[0].id; static string Hex(string v, string si) => Regex.IsMatch(v ?? "", "^#[0-9A-Fa-f]{6}$") ? v.ToUpperInvariant() : si; static double Entre(double v, double a, double b, double si) => double.IsNaN(v) || double.IsInfinity(v) ? si : Math.Max(a, Math.Min(b, v));
        public static List<string> Frases(IEnumerable<string> l) => (l ?? new string[0]).Select(x => Linea(x, 220)).Where(x => x != "").Take(60).ToList();
        public static void Limpia(Una u)
        {
            u.Nombre = Linea(u.Nombre, 24); u.De = Linea(u.De, 24); u.Fondo = Hex(u.Fondo, "#17122B"); u.Color = Hex(u.Color, "#FF7AC8"); u.Forma = DeEstas(Formas, u.Forma); u.Dibujo = DeEstas(Dibujos, u.Dibujo); u.Mueve = DeEstas(Mueves, u.Mueve); u.Sale = DeEstas(Sales, u.Sale); u.Letra = DeEstas(Letras, u.Letra); u.Botones = DeEstas(Bots, u.Botones); if (!Caracteres.ContainsKey(u.Caracter ?? "")) u.Caracter = "alegre";
            u.Zoom = Entre(u.Zoom, 0.3, 4, 1); u.X = Entre(u.X, -1.5, 1.5, 0); u.Y = Entre(u.Y, -1.5, 1.5, 0); u.Hola = Frases(u.Hola); u.Abrir = Frases(u.Abrir); u.Sola = Frases(u.Sola); u.Clic = Frases(u.Clic); u.Viene = u.Viene ?? ""; u.Borrada = u.Borrada ?? "";
            string F(string f) => Regex.IsMatch(f ?? "", @"^(foto|ficha)-[0-9a-f]{10}\.(png|gif|jpg)$") ? f : ""; u.Foto = F(u.Foto); u.Hablando = F(u.Hablando); u.Antes = F(u.Antes); u.Ficha = F(u.Ficha);
        }

        // ---------- colores ----------
        public static Color C(string h) => Color.FromArgb(unchecked((int)(0xFF000000 | Convert.ToUInt32(h.Substring(1), 16)))); public static string H(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}"; static string HA(Color c) => $"#FF{c.R:X2}{c.G:X2}{c.B:X2}";
        public static Color Mezcla(Color a, Color b, double p) => Color.FromArgb((int)(a.R + (b.R - a.R) * p), (int)(a.G + (b.G - a.G) * p), (int)(a.B + (b.B - a.B) * p));
        static double Luz(Color c) { double L(int v) { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); } return 0.2126 * L(c.R) + 0.7152 * L(c.G) + 0.0722 * L(c.B); }
        public static double Contraste(Color a, Color b) { double x = Luz(a), y = Luz(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        /// blanco o casi negro: lo que mejor se lea encima
        public static Color Encima(Color f) { Color b = Color.White, n = Color.FromArgb(20, 18, 26); return Contraste(b, f) >= Contraste(n, f) ? b : n; }
        /// el mismo color, tirando a blanco o a negro hasta que se lea sobre f
        public static Color QueSeLea(Color c, Color f, double minimo = 4.5) { var hacia = Encima(f); for (double p = 0; p < 1; p += 0.08) { var x = Mezcla(c, hacia, p); if (Contraste(x, f) >= minimo) return x; } return hacia; }
        public class Colores { public Color F, C, Cab, Letra, Titulo, Sub, Boton, BotonLetra, Borde, Bur, BurLetra; }
        public static Colores DeUna(Una u)
        {
            var k = new Colores { F = C(u.Fondo), C = C(u.Color) }; k.Cab = Mezcla(k.F, k.C, 0.16); k.Letra = Encima(k.F); k.Titulo = QueSeLea(k.C, k.Cab); k.Sub = QueSeLea(Mezcla(k.Letra, k.F, 0.3), k.Cab); k.Boton = Mezcla(k.F, k.C, 0.2); k.BotonLetra = Encima(k.Boton); k.Borde = QueSeLea(k.C, k.F, 2); k.Bur = Mezcla(k.F, Luz(k.F) > 0.4 ? Color.White : Color.Black, 0.35); k.BurLetra = Encima(k.Bur); return k;
        }

        // ---------- una skin como las demás ----------
        public static readonly Rectangle Zona = new Rectangle(410, 74, 340, 188), Burbuja = new Rectangle(424, 272, 312, 40);
        static object[] R(Rectangle r) => new object[] { r.X, r.Y, r.Width, r.Height }; static object[] L(List<string> l, string si) => (l.Count > 0 ? l : new List<string> { si }).Cast<object>().ToArray();
        static Dictionary<string, object> ADatos(Una u)
        {
            var k = DeUna(u); var ac = new Dictionary<string, object> { ["Id"] = "M", ["Gif"] = RutaDe(u, u.Foto), ["Rect"] = R(Zona), ["Respira"] = u.Mueve == "respira", ["Baila"] = u.Mueve == "baila" }; if (u.Hablando != "") ac["Extra"] = new Dictionary<string, object> { ["habla"] = RutaDe(u, u.Hablando) };
            return new Dictionary<string, object>
            {
                ["Estilo"] = "mia", ["Titulo"] = u.Nombre, ["Sub"] = u.De == "" ? "mi skin" : "de " + u.De, ["Alto"] = 320, ["Ancho"] = 760, ["Velocidad"] = 1, ["Opacidad"] = 1, ["BtnBordeAncho"] = 2, ["Fuente"] = u.Letra, ["FuenteTitulo"] = u.Letra == "Segoe UI" ? "Arial Black" : u.Letra, ["BurFuente"] = u.Letra == "Impact" ? "Segoe UI" : u.Letra, ["Burbuja"] = R(Burbuja), ["Actores"] = new object[] { ac }, ["Gif"] = RutaDe(u, u.Foto), ["VaultFoto"] = RutaDe(u, u.Ficha),
                ["Fondo"] = HA(k.F), ["InvFondo"] = HA(k.Bur), ["Acento"] = HA(k.C), ["Tema"] = HA(QueSeLea(k.C, Color.FromArgb(20, 18, 26), 3)), ["Borde"] = HA(k.Borde), ["TituloColor"] = HA(k.Titulo), ["SubColor"] = HA(k.Sub), ["BtnFondo"] = HA(k.Boton), ["BtnTexto"] = HA(k.BotonLetra), ["BtnTextoHover"] = HA(Encima(k.C)), ["BarraBtnTexto"] = HA(k.BotonLetra), ["BtnBorde"] = HA(k.Borde), ["BtnHover"] = HA(k.C), ["BtnPress"] = HA(Mezcla(k.C, Color.White, 0.35)), ["StatusColor"] = HA(k.Letra), ["BurTexto"] = HA(k.BurLetra),
                ["Hola"] = L(u.Hola, "¡Hola!"), ["Yo"] = L(u.Hola, "¡Hola!"), ["Frases"] = L(u.Abrir, "Ahí lo tienes."), ["Idle"] = L(u.Sola, "..."), ["Clic"] = L(u.Clic, "¿Sí?")
            };
        }

        // ---------- fotos ----------
        public static readonly string[] ExtFoto = { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".jfif", ".heic" };
        const string NoSe = "no sé abrir esa foto. Prueba con un JPG o un PNG.";
        /// la mete en su carpeta, derecha y a buen tamaño, y dice cómo se llama ahora. Los GIF que se mueven se quedan como son. Lanza Web.Error si no vale
        public static string Mete(Una u, byte[] b)
        {
            if (b.Length > 60 << 20) throw new Web.Error(0, "esa foto pesa demasiado."); Directory.CreateDirectory(Dir(u)); string n;
            if (b.Length > 6 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && Cuadros(b) > 1) { if (b.Length > TOPE) throw new Web.Error(0, "ese GIF pesa demasiado (como mucho, 12 MB)."); n = "foto-" + Azar + ".gif"; File.WriteAllBytes(Path.Combine(Dir(u), n), b); return n; }
            WI.BitmapSource s; try
            {
                using (var m = new MemoryStream(b)) { var c = WI.BitmapDecoder.Create(m, WI.BitmapCreateOptions.DelayCreation | WI.BitmapCreateOptions.IgnoreColorProfile, WI.BitmapCacheOption.None).Frames[0]; if ((long)c.PixelWidth * c.PixelHeight > 120000000) throw new Web.Error(0, "esa foto es demasiado grande."); }
                using (var m = new MemoryStream(b)) s = Agrandar.Derecha(m); double k = Math.Min(1.0, (double)LADO / Math.Max(s.PixelWidth, s.PixelHeight)); if (k < 1) s = new WI.TransformedBitmap(s, new WM.ScaleTransform(k, k)); s = Ajusta(s);
            }
            catch (Web.Error) { throw; } catch (Exception) { throw new Web.Error(0, NoSe); }
            n = "foto-" + Azar + ".png"; var e = new WI.PngBitmapEncoder(); e.Frames.Add(WI.BitmapFrame.Create(s)); using (var f = File.Create(Path.Combine(Dir(u), n))) e.Save(f); return n;
        }
        /// cuántos cuadros tiene un GIF. Lanza si es enorme: en memoria va entero
        static int Cuadros(byte[] b) { int w = b.Length > 10 ? b[6] | b[7] << 8 : 0, h = b.Length > 10 ? b[8] | b[9] << 8 : 0; if (w > 1600 || h > 1600) throw new Web.Error(0, "ese GIF es demasiado grande."); try { using (var m = new MemoryStream(b)) using (var i = Image.FromStream(m)) { int n = i.GetFrameCount(FrameDimension.Time); if (n > 600) throw new Web.Error(0, "ese GIF es demasiado largo."); return n; } } catch (Web.Error) { throw; } catch (Exception) { throw new Web.Error(0, NoSe); } }
        /// quita el borde transparente que sobra: así el personaje sale grande desde el principio
        static WI.BitmapSource Ajusta(WI.BitmapSource s)
        {
            s = new WI.FormatConvertedBitmap(s, WM.PixelFormats.Bgra32, null, 0); int w = s.PixelWidth, h = s.PixelHeight, x0 = w, y0 = h, x1 = -1, y1 = -1; var p = new byte[w * h * 4]; s.CopyPixels(p, w * 4, 0);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (p[(y * w + x) * 4 + 3] > 16) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < x0) throw new Web.Error(0, "esa foto está vacía: es toda transparente."); return x0 == 0 && y0 == 0 && x1 == w - 1 && y1 == h - 1 ? s : new WI.CroppedBitmap(s, new System.Windows.Int32Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
        }
        /// copia suelta de una foto (sin tener cogido el archivo)
        public static Bitmap Abre(Una u, string n) { var r = RutaDe(u, n); if (r == null || !File.Exists(r)) return null; try { using (var m = new MemoryStream(File.ReadAllBytes(r))) using (var i = Image.FromStream(m)) return new Bitmap(i); } catch { return null; } }
        public static bool Transparente(Bitmap b) { int hay = 0, n = 0; for (int y = 0; y < b.Height; y += Math.Max(1, b.Height / 40)) for (int x = 0; x < b.Width; x += Math.Max(1, b.Width / 40)) { n++; if (b.GetPixel(x, y).A < 128) hay++; } return hay > n * 0.06; }
        /// la foto principal: además elige la forma y, si no los ha cambiado la persona, los colores
        public static void PonFoto(Una u, byte[] b) { var n = Mete(u, b); u.Foto = n; u.Antes = ""; u.Zoom = 1; u.X = u.Y = 0; using (var i = Abre(u, n)) { if (i == null) throw new Web.Error(0, NoSe); u.Forma = Transparente(i) ? "suelta" : u.Forma == "redonda" ? "redonda" : "marco"; if (u.SusColores) DeLaFoto(u, i); } }
        public static void DeLaFoto(Una u, Bitmap i) { var p = LetraPaleta.Sacar(i); var f = p.Oscuro; for (int q = 0; q < 20 && Luz(f) > 0.02; q++) f = Mezcla(f, Color.Black, 0.15); if (f.R + f.G + f.B < 24) f = Mezcla(f, p.A, 0.1); var a = p.A; if (a.GetSaturation() > 0.08 && a.GetSaturation() < 0.5) { double g = (a.R + a.G + a.B) / 3.0; int M(int v) => (int)Math.Max(0, Math.Min(255, g + (v - g) * 1.7)); a = Color.FromArgb(M(a.R), M(a.G), M(a.B)); } /* una foto apagada: el mismo color, más vivo */ u.Fondo = H(f); u.Color = H(QueSeLea(a, f, 4)); }
        /// la tarjetita del vault y de «¿Con quién empiezas?»
        static void PonFicha(Una u) { using (var i = Abre(u, u.Foto)) using (var b = new Bitmap(400, 225)) { using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; var z = new RectangleF(0, 0, 400, 225); Mia.Fondo(g, u, i, z); Mia.Foto(g, u, i, new RectangleF(20, 8, 360, 217), 0, 0); } Directory.CreateDirectory(Dir(u)); var n = "ficha-" + Azar + ".jpg"; b.Save(Path.Combine(Dir(u), n), ImageFormat.Jpeg); var v = RutaDe(u, u.Ficha); u.Ficha = n; if (v != null) try { File.Delete(v); } catch { } } }

        // ---------- pasársela a un amigo ----------
        static readonly (string q, Func<Una, string> lee, Action<Una, string> pon)[] Fotos_ = { ("foto", u => u.Foto, (u, v) => u.Foto = v), ("hablando", u => u.Hablando, (u, v) => u.Hablando = v) };
        public static string NombreArchivo(Una u) { var n = new string(u.Nombre.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray()).Trim(' ', '.'); return (n == "" ? "skin" : n) + Ext; }
        public static void Exporta(Una u, string destino)
        {
            var tmp = destino + ".tmp"; try
            {
                using (var fs = File.Create(tmp)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create, false, Encoding.UTF8))
                {
                    void Mete_(string n, byte[] b) { using (var s = z.CreateEntry(n).Open()) s.Write(b, 0, b.Length); }
                    var c = Web.Js.Deserialize<Una>(Web.Js.Serialize(u)); c.Id = c.Antes = c.Ficha = c.Viene = c.Borrada = c.Foto = c.Hablando = ""; Mete_("skin.json", Encoding.UTF8.GetBytes(Web.Js.Serialize(c)));
                    foreach (var (q, lee, _) in Fotos_) { var r = RutaDe(u, lee(u)); if (r != null && File.Exists(r)) Mete_(q + Path.GetExtension(r), File.ReadAllBytes(r)); }
                }
                if (File.Exists(destino)) File.Delete(destino); File.Move(tmp, destino);
            }
            catch { try { File.Delete(tmp); } catch { } throw; }
        }
        const string Rota = "ese archivo no es una skin de c00lgui, o está estropeado.";
        /// la mete como nueva (nunca encima de otra). Si ya la tenías, devuelve la que hay
        public static Una Importa(string ruta, out bool ya)
        {
            ya = false; if (new FileInfo(ruta).Length > 3 * TOPE) throw new Web.Error(0, "ese archivo pesa demasiado para ser una skin."); var todo = File.ReadAllBytes(ruta); var huella = Almacen.Sha256(todo); var hay = Todas.FirstOrDefault(x => x.Borrada == "" && x.Viene == huella); if (hay != null) { ya = true; return hay; }
            Una u; var fotos = new Dictionary<string, byte[]>(); try
            {
                using (var m = new MemoryStream(todo)) using (var z = new ZipArchive(m, ZipArchiveMode.Read))
                {
                    byte[] Lee(string n, int tope) { var e = z.GetEntry(n); if (e == null) return null; using (var s = e.Open()) using (var o = new MemoryStream()) { var b = new byte[65536]; int k; while ((k = s.Read(b, 0, b.Length)) > 0) { o.Write(b, 0, k); if (o.Length > tope) throw new Web.Error(0, Rota); } return o.ToArray(); } }
                    var j = Lee("skin.json", 200000) ?? throw new Web.Error(0, Rota); u = Web.Js.Deserialize<Una>(Encoding.UTF8.GetString(j).TrimStart('\uFEFF')) ?? throw new Web.Error(0, Rota); if (u.Version > V) throw new Web.Error(0, "esa skin está hecha con un c00lgui más nuevo. Actualiza el tuyo.");
                    foreach (var (q, _, _) in Fotos_) { var b = Lee(q + ".png", TOPE) ?? Lee(q + ".gif", TOPE); if (b != null) fotos[q] = b; }
                }
            }
            catch (Web.Error) { throw; } catch (Exception) { throw new Web.Error(0, Rota); }
            u.Foto = u.Hablando = u.Antes = u.Ficha = u.Borrada = ""; Limpia(u); u.Id = Azar; u.Viene = huella; u.SusColores = false; try { foreach (var (q, _, pon) in Fotos_) if (fotos.TryGetValue(q, out var b)) pon(u, Mete(u, b)); } catch { try { Directory.Delete(Dir(u), true); } catch { } throw; }
            u.Nombre = Libre(u.Nombre, u); Todas.Add(u); Guarda(u); return u;
        }

        // ---------- frases para quien no sabe qué poner ----------
        public static readonly Dictionary<string, string[][]> Caracteres = new Dictionary<string, string[][]>
        {
            ["alegre"] = new[] { new[] { "¡Buenas! Ya estoy aquí.", "¡Hombre, por fin! Te estaba esperando.", "Hola, hola. ¿Qué hacemos hoy?" }, new[] { "¡Marchando!", "Ahí lo tienes.", "Abierto. ¡A disfrutar!", "Hecho. ¿Algo más?" }, new[] { "Qué bien se está aquí.", "Oye, ¿has bebido agua hoy?", "Si te aburres, hazme clic.", "Estoy de buen humor. No lo estropees.", "¿Jugamos a algo?" }, new[] { "¡Ey, que tengo cosquillas!", "¿Qué pasa?", "¡Jajaja, para!", "Aquí sigo." } },
            ["borde"] = new[] { new[] { "Ah. Eres tú.", "¿Ya estás aquí otra vez?", "Venga, di qué quieres." }, new[] { "Toma. De nada.", "Abierto. La próxima lo abres tú.", "Ya está. ¿Algo más?", "Voy, voy. Qué prisas." }, new[] { "¿No tenías cosas que hacer?", "Te estoy viendo no hacer nada.", "Menudo escritorio tienes.", "Hay gente que a esta hora duerme.", "No me mires tanto." }, new[] { "No me toques.", "¿Te aburres?", "Otra vez y me voy.", "Las manos quietas." } },
            ["tranqui"] = new[] { new[] { "Hola. Sin prisa.", "Buenas. Ponte a gusto.", "Aquí estamos." }, new[] { "Ya lo tienes.", "Listo. Con calma.", "Abierto." }, new[] { "Se está bien así.", "Descansa un poco la vista.", "No hay prisa.", "Hoy pega música tranquila.", "Respira. Ya saldrá." }, new[] { "Dime.", "Mmm... ¿sí?", "Casi me duermo.", "Aquí estoy." } },
            ["caos"] = new[] { new[] { "¡HE VUELTO! ¿Quién me ha dejado entrar?", "¡Hola! No toques nada. Bueno, sí. Tócalo todo.", "¡Traigo planes y ninguno es bueno!" }, new[] { "¡ABIERTO! No me hago responsable.", "¡Pum! Ahí va.", "Igual ha explotado algo. Tú sigue.", "¡Más! ¡Abre otro!" }, new[] { "He contado los píxeles. Falta uno.", "¿Y si lo apagamos todo y nos vamos a la playa?", "Tengo una idea malísima.", "Oigo a la papelera. Tiene hambre.", "Nadie se ha dado cuenta de lo que he hecho. Bien." }, new[] { "¡AAAH! Qué susto.", "¡Otra vez, otra vez!", "¡Eso era el botón rojo!", "¡Ataque de cosquillas!" } }
        };
        public static void Pon(Una u, string caracter) { var c = Caracteres[caracter]; u.Caracter = caracter; u.Hola = c[0].ToList(); u.Abrir = c[1].ToList(); u.Sola = c[2].ToList(); u.Clic = c[3].ToList(); }
        /// ¿sus frases son las que vienen hechas? (si no, cambiarlas pide un segundo clic)
        public static bool DeSerie(Una u) => Caracteres.Values.Any(c => u.Hola.SequenceEqual(c[0]) && u.Abrir.SequenceEqual(c[1]) && u.Sola.SequenceEqual(c[2]) && u.Clic.SequenceEqual(c[3]));
    }
}
