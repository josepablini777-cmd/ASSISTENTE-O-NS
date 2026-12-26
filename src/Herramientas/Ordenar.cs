// =====================================================================
//  ORDENAR DESCARGAS (26/12/2026; botón c00lgui:ordenar). Enseña qué movería y, si dices que sí, mete cada archivo suelto en su carpeta (Vídeos, Fotos, Música...). DESHACER lo deja como estaba.
//  Reglas: solo archivos sueltos (nunca carpetas ni lo de dentro), nada a medio bajar ni de las últimas 24 horas (lo estarás usando), nunca borra ni pisa: si ya hay uno igual, le pone (2).
//  El diario (ordenado.json) se escribe ANTES de mover: aunque se vaya la luz, DESHACER sabe qué hacer. Pruebas: Ordenar.PruebaCarpeta.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Ordenar
    {
        public class Paso { public string De, A; public long Tam; } public static string PruebaCarpeta;
        static readonly (string carpeta, string ext)[] Tipos =
        {
            ("Vídeos", ".mp4 .mkv .avi .mov .wmv .webm .flv .m4v .mpg .mpeg .ts .3gp"), ("Fotos", ".jpg .jpeg .png .gif .bmp .webp .heic .avif .tif .tiff .jfif .svg .ico .psd"), ("Música", ".mp3 .wav .flac .ogg .m4a .aac .opus .wma .mid .midi"), ("Documentos", ".pdf .doc .docx .xls .xlsx .ppt .pptx .txt .odt .ods .odp .csv .rtf .epub .md"),
            ("Comprimidos", ".zip .rar .7z .tar .gz .xz .bz2 .iso"), ("Instaladores", ".exe .msi .msix .appx .msixbundle .appinstaller"), ("Torrents", ".torrent"), ("Fuentes", ".ttf .otf .woff .woff2"), ("Mods y juegos", ".jar .mrpack .litemod .osz .osk .sav .pak .vpk"),
        };
        static readonly HashSet<string> Medias = new HashSet<string>(".part .crdownload .tmp .aria2 .partial .download .opdownload .ytdl".Split(' '), StringComparer.OrdinalIgnoreCase);
        public static string Carpeta => PruebaCarpeta ?? (App.Aj.OrdCarpeta != "" && Directory.Exists(App.Aj.OrdCarpeta) ? App.Aj.OrdCarpeta : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")); static string Diario => Lab.Ruta("ordenado.json");
        public static List<Paso> Plan = new List<Paso>(); public static int Recientes; public static bool Haciendo;
        public static void Mirar()
        {
            Plan = new List<Paso>(); Recientes = 0; var d = new DirectoryInfo(Carpeta); if (!d.Exists) return; var tope = DateTime.Now.AddHours(-24); var a = d.GetFiles();
            foreach (var f in a)
            {
                if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0 || Medias.Contains(f.Extension) || a.Any(x => x.Name.Equals(f.Name + ".aria2", StringComparison.OrdinalIgnoreCase) || x.Name.Equals(f.Name + ".part", StringComparison.OrdinalIgnoreCase))) continue; var t = Tipos.FirstOrDefault(x => x.ext.Split(' ').Contains(f.Extension.ToLowerInvariant())); if (t.carpeta == null) continue;
                if (f.CreationTime > tope || f.LastWriteTime > tope && f.LastWriteTime < DateTime.Now.AddDays(1)) { Recientes++; continue; } Plan.Add(new Paso { De = f.FullName, A = Path.Combine(Carpeta, t.carpeta, f.Name), Tam = f.Length });
            }
        }
        static string Libre(string r) { if (!File.Exists(r) && !Directory.Exists(r)) return r; var d = Path.GetDirectoryName(r); var n = Path.GetFileNameWithoutExtension(r); var e = Path.GetExtension(r); for (int i = 2; ; i++) { var q = Path.Combine(d, n + " (" + i + ")" + e); if (!File.Exists(q) && !Directory.Exists(q)) return q; } }
        static List<Paso> LeerDiario() { try { if (File.Exists(Diario)) return new JavaScriptSerializer { MaxJsonLength = 50000000 }.Deserialize<List<Paso>>(File.ReadAllText(Diario, Encoding.UTF8)); } catch (Exception ex) { App.Log("ordenar", ex); } return null; }
        public static bool SePuedeDeshacer => LeerDiario() is List<Paso> l && l.Any(p => File.Exists(p.A));
        public static async Task<(int bien, int mal)> Hacer()
        {
            if (Haciendo || Plan.Count == 0) return (0, 0); Haciendo = true; int b = 0, m = 0; var pl = Plan.ToList();
            try
            {
                await Task.Run(() =>
                {
                    var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var p in pl) { p.A = Libre(p.A); while (!usados.Add(p.A)) p.A = Libre(p.A + "_"); } Directory.CreateDirectory(Path.GetDirectoryName(Diario)); App.Escribir(Diario, new[] { new JavaScriptSerializer { MaxJsonLength = 50000000 }.Serialize(pl) }, new UTF8Encoding(false));
                    foreach (var p in pl) try { Directory.CreateDirectory(Path.GetDirectoryName(p.A)); File.Move(p.De, p.A); b++; } catch (Exception ex) { m++; App.Log("ordenar: " + Path.GetExtension(p.De), ex); }
                });
            }
            finally { Haciendo = false; }
            return (b, m);
        }
        public static async Task<(int bien, int mal)> Deshacer()
        {
            var l = LeerDiario(); if (l == null || Haciendo) return (0, 0); Haciendo = true; int b = 0, m = 0; var quedan = new List<Paso>();
            try
            {
                await Task.Run(() =>
                {
                    foreach (var p in l) { if (!File.Exists(p.A)) continue; try { File.Move(p.A, Libre(p.De)); b++; } catch (Exception ex) { m++; quedan.Add(p); App.Log("ordenar: deshacer", ex); } }
                    foreach (var d in l.Select(p => Path.GetDirectoryName(p.A)).Distinct()) try { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { }   // solo si se ha quedado vacía
                    if (quedan.Count == 0) File.Delete(Diario); else App.Escribir(Diario, new[] { new JavaScriptSerializer().Serialize(quedan) }, new UTF8Encoding(false));
                });
            }
            finally { Haciendo = false; }
            return (b, m);
        }

        const int OW = 560, OH = 500; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel hoja; static Button bHacer, bDes; static string dicho = ""; static bool mal;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Ordenar Descargas", OW, OH, Pinta, () => saliendo); hoja = VentanaHerr.Zona(16, 112, OW - 32, 290); hoja.Paint += Lista; f.Controls.Add(hoja);
                bHacer = HBoton.Nuevo("", 16, 414, 220, 36, async () => { var (b, m) = await Hacer(); mal = m > 0; dicho = $"Hecho: {b} en su sitio" + (m > 0 ? $" y {m} que estaban abiertos se quedan donde estaban." : "."); Mirar(); Refrescar(); }, 10); bDes = HBoton.Nuevo("DESHACER", 246, 414, 130, 36, async () => { var (b, m) = await Deshacer(); mal = m > 0; dicho = $"Deshecho: {b} otra vez donde estaban" + (m > 0 ? $" ({m} no se han podido mover)." : "."); Mirar(); Refrescar(); }, 9.5); f.Controls.Add(bHacer); f.Controls.Add(bDes);
                f.Controls.Add(HBoton.Nuevo("OTRA CARPETA…", 386, 414, 158, 36, () => { using (var d = new FolderBrowserDialog { SelectedPath = Carpeta, Description = "¿Qué carpeta ordeno?" }) if (d.ShowDialog(Ventana) == DialogResult.OK) { if (Prohibida(d.SelectedPath)) { mal = true; dicho = "Esa no: es de Windows o de un programa."; Refrescar(); return; } App.Aj.OrdCarpeta = d.SelectedPath; App.Aj.Guardar(); dicho = ""; Mirar(); Refrescar(); } }, 9));
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; hoja = null; } }; Ventana = f; VentanaHerr.Colocar(f);
            }
            dicho = ""; try { Mirar(); } catch (Exception ex) { App.Log("ordenar", ex); mal = true; dicho = "No puedo leer esa carpeta."; } Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        /// ni la raíz de un disco, ni Windows, ni los programas, ni la de c00lgui: allí los archivos sueltos hacen falta donde están
        public static bool Prohibida(string r)
        {
            r = Path.GetFullPath(r).TrimEnd('\\'); if (r.Length <= 3) return true; bool En(string b) => b != "" && (r + "\\").StartsWith(b.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); return new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData }.Select(Environment.GetFolderPath).Any(En) || En(App.Raiz) || r.Equals(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), StringComparison.OrdinalIgnoreCase) || r.IndexOf(@"\steamapps", StringComparison.OrdinalIgnoreCase) >= 0 || File.Exists(Path.Combine(r, "EXE.exe"));
        }
        const int FILA = 40; static List<IGrouping<string, Paso>> Grupos => Plan.GroupBy(p => Path.GetFileName(Path.GetDirectoryName(p.A))).OrderByDescending(g => g.Count()).ToList();
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed || hoja == null) return; bHacer.Text = Plan.Count == 0 ? "NADA QUE ORDENAR" : "ORDENAR " + Plan.Count + (Plan.Count == 1 ? " ARCHIVO" : " ARCHIVOS"); HBoton.Marcar(bHacer, Plan.Count > 0, Plan.Count == 0); HBoton.Marcar(bDes, false, !SePuedeDeshacer); hoja.AutoScrollMinSize = new Size(0, (int)(Grupos.Count * FILA * App.K)); hoja.Invalidate(); Ventana.Invalidate(); }
        static void Pinta(Graphics g)
        {
            using (var fb = G.FntP("Arial", 10.5, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var di = new SolidBrush(mal ? Color.FromArgb(255, 150, 130) : Color.FromArgb(130, 230, 150))) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisPath, FormatFlags = StringFormatFlags.NoWrap })
            { g.DrawString(Plan.Count == 0 ? "Ya está ordenada." : "Esto haría. Todavía no he movido nada.", fb, Brushes.White, 14, 58); g.DrawString(Carpeta, fp, gr, new RectangleF(14, 80, OW - 28, 18), sf); g.DrawString(dicho != "" ? dicho : "No borro nada ni toco tus carpetas." + (Recientes > 0 ? $" Lo de las últimas 24 horas ({Recientes}) lo dejo quieto." : ""), fp, dicho != "" ? di : gr, 14, 464); }
        }
        static void Lista(object o, PaintEventArgs e)
        {
            var g = e.Graphics; g.TranslateTransform(0, hoja.AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float w = hoja.ClientSize.Width / App.K; int y = 0;
            using (var fb = G.FntP("Arial", 10.5, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8)) using (var fi = G.FntP("Segoe MDL2 Assets", 13)) using (var ac = new SolidBrush(Tema.TC(255))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var pe = new Pen(Tema.TC(60), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                foreach (var x in Grupos) { g.DrawString("\uE8B7", fi, ac, 4, y + 9); g.DrawString(x.Key, fb, Brushes.White, 32, y + 3); g.DrawString(string.Join(", ", x.Take(6).Select(p => Path.GetFileName(p.De))), fp, gr, new RectangleF(33, y + 21, w - 150, 15), sf); g.DrawString(x.Count() + " · " + Util.Tam(x.Sum(p => (double)p.Tam)), fb, ac, new RectangleF(w - 118, y + 10, 116, 18), sf); g.DrawLine(pe, 0, y + FILA - 1, w, y + FILA - 1); y += FILA; }
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
