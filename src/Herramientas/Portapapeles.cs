// =====================================================================
//  PORTAPAPELES (26/12/2026; botón c00lgui:portapapeles; tecla TecPortapapeles, de serie Ctrl+Alt+C). Los últimos textos, fotos y archivos que has copiado.
//  Apagado de serie: es algo privado y lo enciende la persona. Lo normal vive solo en la memoria y se va al cerrar; al disco solo va lo que se fija (📌).
//  Lo que los gestores de contraseñas marcan como secreto no se guarda nunca (las tres marcas de Windows), ni lo copiado mientras está en pausa.
//  Con la tecla: sale junto al ratón, eliges y lo pega donde estabas (PorPegar). Con el botón: solo lo copia.
//  Pruebas: EXE_LAB_DIR. Llega(IDataObject) es la entrada, así no hace falta tocar el portapapeles de verdad.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Portapapeles
    {
        public class Ficha { public string Tipo = "texto", Texto = "", Huella = ""; public bool Fijo; public long Hora; public string[] Archivos; [ScriptIgnore] public byte[] Png; [ScriptIgnore] public Image Mini; [ScriptIgnore] public Size Tam; }
        const int MAX = 60, LARGO = 200000; const long PESO = 80L << 20;   // 80 MB de fotos como mucho
        static List<Ficha> lista; public static List<Ficha> Lista => lista ??= Leer(); static string Dir => Lab.Ruta("portapapeles"); static string RutaL => Path.Combine(Dir, "fijos.json");
        static List<Ficha> Leer()
        {
            try { if (File.Exists(RutaL)) { var l = new JavaScriptSerializer { MaxJsonLength = 50000000 }.Deserialize<List<Ficha>>(File.ReadAllText(RutaL, Encoding.UTF8)) ?? new List<Ficha>(); foreach (var f in l.Where(f => f.Tipo == "foto").ToList()) try { f.Png = File.ReadAllBytes(Path.Combine(Dir, f.Huella + ".png")); Achica(f); } catch { l.Remove(f); } return l; } } catch (Exception ex) { App.Log("portapapeles", ex); }
            return new List<Ficha>();
        }
        static void Guardar()
        {
            try
            {
                var fs = Lista.Where(f => f.Fijo).ToList(); Directory.CreateDirectory(Dir); foreach (var f in fs.Where(f => f.Png != null)) { var r = Path.Combine(Dir, f.Huella + ".png"); if (!File.Exists(r)) File.WriteAllBytes(r, f.Png); }
                App.Escribir(RutaL, new[] { new JavaScriptSerializer { MaxJsonLength = 50000000 }.Serialize(fs) }, new UTF8Encoding(false)); var si = new HashSet<string>(fs.Select(f => f.Huella + ".png")); foreach (var r in Directory.GetFiles(Dir, "*.png")) if (!si.Contains(Path.GetFileName(r))) File.Delete(r);
            }
            catch (Exception ex) { App.Log("portapapeles", ex); }
        }

        // ---------- escuchar ----------
        class Oreja : NativeWindow
        {
            public Oreja() { CreateHandle(new CreateParams()); AddClipboardFormatListener(Handle); } public void Quitar() { try { RemoveClipboardFormatListener(Handle); DestroyHandle(); } catch { } }
            protected override void WndProc(ref Message m) { if (m.Msg == 0x031D) { try { Cambio(); } catch (Exception ex) { App.Log("portapapeles", ex); } return; } base.WndProc(ref m); }
        }
        static Oreja oreja; static Timer respiro; static int intentos; public static bool Pausa;
        public static void AlArrancar() { if (App.Aj.PorActivo) Encender(true); }
        public static void Encender(bool si)
        {
            if (App.Aj.PorActivo != si) { App.Aj.PorActivo = si; App.Aj.Guardar(); } oreja?.Quitar(); oreja = null; if (si && !Lab.Prueba) oreja = new Oreja(); if (!si) { Lista.RemoveAll(f => !f.Fijo); Guardar(); } Teclas.Poner(); Refrescar();
        }
        /// el que copia puede tener el portapapeles cogido un momento: se espera un poco y se reintenta
        static void Cambio() { intentos = 0; if (respiro == null) { respiro = new Timer { Interval = 90 }; respiro.Tick += (s, e) => { respiro.Stop(); try { Llega(Clipboard.GetDataObject()); } catch (ExternalException) { if (++intentos < 6) respiro.Start(); } catch (Exception ex) { App.Log("portapapeles", ex); } }; } respiro.Stop(); respiro.Start(); }
        static bool Secreto(IDataObject d)
        {
            if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing", false) || d.GetDataPresent("Clipboard Viewer Ignore", false)) return true;
            if (!d.GetDataPresent("CanIncludeInClipboardHistory", false)) return false; try { return d.GetData("CanIncludeInClipboardHistory", false) is MemoryStream m && m.Length >= 4 && BitConverter.ToInt32(m.ToArray(), 0) == 0; } catch { return true; }
        }
        static string Huella(byte[] b) { using (var s = SHA1.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").Substring(0, 20); }
        public static void Llega(IDataObject d)
        {
            if (d == null || Pausa || !App.Aj.PorActivo || Secreto(d)) return; Ficha f = null;
            if (d.GetDataPresent(DataFormats.FileDrop)) { if (d.GetData(DataFormats.FileDrop) is string[] a && a.Length > 0) f = new Ficha { Tipo = "archivos", Archivos = a, Texto = string.Join(", ", a.Select(Path.GetFileName)), Huella = Huella(Encoding.UTF8.GetBytes(string.Join("|", a))) }; }
            else if (d.GetDataPresent(DataFormats.UnicodeText)) { var t = d.GetData(DataFormats.UnicodeText) as string; if (!string.IsNullOrWhiteSpace(t) && t.Length <= LARGO) f = new Ficha { Texto = t, Huella = Huella(Encoding.UTF8.GetBytes(t)) }; }
            else if (d.GetDataPresent(DataFormats.Bitmap))
            {
                using (var im = (d.GetDataPresent("PNG") && d.GetData("PNG") is MemoryStream p ? Image.FromStream(p) : d.GetData(DataFormats.Bitmap) as Image)) { if (im == null || (long)im.Width * im.Height > 40000000) return; var m = new MemoryStream(); im.Save(m, ImageFormat.Png); f = new Ficha { Tipo = "foto", Png = m.ToArray() }; f.Huella = Huella(f.Png); Achica(f); f.Texto = $"Foto de {f.Tam.Width} × {f.Tam.Height}"; }
            }
            if (f == null) return; f.Hora = DateTime.Now.Ticks; var ya = Lista.FirstOrDefault(x => x.Huella == f.Huella && x.Tipo == f.Tipo); if (ya != null) { ya.Hora = f.Hora; f.Mini?.Dispose(); Lista.Remove(ya); f = ya; } Lista.Insert(0, f);
            while (Lista.Count(x => !x.Fijo) > MAX || Lista.Where(x => !x.Fijo && x.Png != null).Sum(x => (long)x.Png.Length) > PESO && Lista.Count(x => !x.Fijo) > 1) { var v = Lista.Last(x => !x.Fijo && (Lista.Count(y => !y.Fijo) > MAX || x.Png != null)); Lista.Remove(v); v.Mini?.Dispose(); } Refrescar();
        }
        static void Achica(Ficha f) { using (var m = new MemoryStream(f.Png)) using (var im = Image.FromStream(m)) { f.Tam = im.Size; float k = Math.Min(1, Math.Min(150f / im.Width, 92f / im.Height)); var b = new Bitmap(Math.Max(1, (int)(im.Width * k)), Math.Max(1, (int)(im.Height * k))); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(im, 0, 0, b.Width, b.Height); } f.Mini = b; } }

        // ---------- volver a copiar ----------
        public static string UltimoPuesto = ""; static IntPtr antes;
        public static void Usar(Ficha f, bool pegar)
        {
            UltimoPuesto = f.Tipo + "|" + f.Texto; var d = new DataObject(); if (f.Tipo == "texto") d.SetText(f.Texto, TextDataFormat.UnicodeText); else if (f.Tipo == "archivos") { var l = new System.Collections.Specialized.StringCollection(); l.AddRange(f.Archivos); d.SetFileDropList(l); } else { using (var m = new MemoryStream(f.Png)) using (var i = Image.FromStream(m)) d.SetImage(new Bitmap(i)); d.SetData("PNG", false, new MemoryStream(f.Png)); }
            if (Lab.Prueba) return; try { Clipboard.SetDataObject(d, true, 5, 60); } catch (Exception ex) { App.Log("portapapeles", ex); return; }
            if (!pegar || !App.Aj.PorPegar || antes == IntPtr.Zero) return; var h = antes; Ventana?.Hide(); SetForegroundWindow(h); var t = new Timer { Interval = 120 }; t.Tick += (s, e) => { t.Dispose(); if (GetForegroundWindow() == h) SendKeys.SendWait("^v"); }; t.Start();   // solo si de verdad has vuelto a donde estabas
        }
        public static void Fijar(Ficha f) { f.Fijo = !f.Fijo; Guardar(); Refrescar(); }
        public static void Quitar(Ficha f) { Lista.Remove(f); f.Mini?.Dispose(); if (f.Fijo) Guardar(); Refrescar(); }
        public static void Vaciar() { foreach (var f in Lista.Where(f => !f.Fijo).ToList()) { Lista.Remove(f); f.Mini?.Dispose(); } Refrescar(); }

        // ---------- la ventana ----------
        const int PW = 520, PH = 560; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel hoja; static TextBox caja; static Button bOn, bPausa, bVacia; static int sobre = -1;
        public static List<Ficha> Vistas { get { var q = Temas.Llano(caja?.Text ?? "").Trim(); return Lista.Where(f => q == "" || Temas.Llano(f.Texto).Contains(q)).OrderByDescending(f => f.Fijo).ThenByDescending(f => f.Hora).ToList(); } }
        static int Alto(Ficha f) => f.Tipo == "foto" ? 104 : 54;
        public static void Mostrar() { antes = IntPtr.Zero; Abrir(false); }
        /// con la tecla: junto al ratón, y lo elegido se pega donde estabas
        public static void ConTecla() { if (Ventana != null && Ventana.Visible) { Ventana.Hide(); return; } antes = GetForegroundWindow(); Abrir(true); }
        static void Abrir(bool raton)
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Portapapeles", PW, PH, Pinta, () => saliendo); bOn = HBoton.Nuevo("", 16, 56, 150, 28, () => { Encender(!App.Aj.PorActivo); }, 8.5); bPausa = HBoton.Nuevo("", 174, 56, 110, 28, () => { Pausa = !Pausa; Refrescar(); }, 8.5); bVacia = HBoton.Nuevo("VACIAR", 292, 56, 90, 28, Vaciar, 8.5); f.Controls.Add(bOn); f.Controls.Add(bPausa); f.Controls.Add(bVacia);
                var pe = HBoton.Nuevo("", 390, 56, 114, 28, null, 8); void P() { pe.Text = "PEGAR SOLO: " + (App.Aj.PorPegar ? "SÍ" : "NO"); HBoton.Marcar(pe, App.Aj.PorPegar); } pe.Click += (s, e) => { App.Aj.PorPegar = !App.Aj.PorPegar; App.Aj.Guardar(); P(); }; P(); f.Controls.Add(pe);
                caja = new TextBox { Location = new Point(16, 94), Size = new Size(PW - 32, 24), BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Arial", 10.5) }; caja.TextChanged += (s, e) => Refrescar(); caja.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; var v = Vistas; if (v.Count > 0) Elegir(v[0]); } }; f.Controls.Add(caja);
                hoja = VentanaHerr.Zona(16, 128, PW - 32, PH - 170); hoja.Paint += PintaLista; f.Controls.Add(hoja);
                (Ficha f, int y) En(int y) { int q = (int)(-hoja.AutoScrollPosition.Y / App.K), yy = (int)(y / App.K) + q, a = 0; foreach (var x in Vistas) { if (yy >= a && yy < a + Alto(x)) return (x, a); a += Alto(x); } return (null, 0); }
                hoja.MouseMove += (s, e) => { var (x, _) = En(e.Y); int i = x == null ? -1 : Vistas.IndexOf(x); hoja.Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; if (i != sobre) { sobre = i; hoja.Invalidate(); } }; hoja.MouseLeave += (s, e) => { sobre = -1; hoja.Invalidate(); };
                hoja.MouseClick += (s, e) => { var (x, _) = En(e.Y); if (x == null) return; float w = hoja.ClientSize.Width / App.K, xx = e.X / App.K; if (xx > w - 30) Quitar(x); else if (xx > w - 62) Fijar(x); else Elegir(x); };
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; hoja = null; caja = null; } }; Ventana = f; VentanaHerr.Colocar(f);
            }
            caja.Text = ""; Refrescar(); if (raton) { var wa = Screen.FromPoint(Cursor.Position).WorkingArea; Ventana.Location = new Point(Math.Max(wa.Left, Math.Min(Cursor.Position.X - 40, wa.Right - Ventana.Width)), Math.Max(wa.Top, Math.Min(Cursor.Position.Y - 60, wa.Bottom - Ventana.Height))); Ventana.TopMost = true; }
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); caja.Focus();
        }
        static void Elegir(Ficha f) { bool pega = antes != IntPtr.Zero; Usar(f, pega); if (pega) Ventana.Hide(); else { dicho = "Copiado: pégalo con Ctrl+V."; Ventana.Invalidate(); } }
        static string dicho = "";
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed || hoja == null) return; bool on = App.Aj.PorActivo; bOn.Text = on ? "APAGAR" : "ENCENDER"; HBoton.Marcar(bOn, !on); bPausa.Text = Pausa ? "SEGUIR" : "PAUSA"; HBoton.Marcar(bPausa, Pausa, !on); HBoton.Marcar(bVacia, false, !Lista.Any(f => !f.Fijo)); if (!on) dicho = "";
            hoja.AutoScrollMinSize = new Size(0, (int)(Vistas.Sum(Alto) * App.K)); hoja.Invalidate(); Ventana.Invalidate();
        }
        static void Pinta(Graphics g)
        {
            using (var fp = G.FntP("Arial", 8.5)) using (var gr = new SolidBrush(VentanaHerr.Gris)) g.DrawString(dicho != "" ? dicho : !App.Aj.PorActivo ? "Apagado: no miro nada de lo que copias." : Pausa ? "En pausa: lo que copies ahora no se apunta." : "Un clic lo copia. Al cerrar c00lgui se olvida todo menos lo que fijes con la chincheta. Las contraseñas de tu gestor no salen.", fp, gr, new RectangleF(14, PH - 36, PW - 28, 30));
        }
        static void PintaLista(object o, PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.TranslateTransform(0, hoja.AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float w = hoja.ClientSize.Width / App.K; int y = 0, i = 0; var vs = Vistas; var ya = DateTime.Now;
                using (var ft = G.FntP("Arial", 9.5)) using (var fp = G.FntP("Arial", 7.5)) using (var fi = G.FntP("Segoe MDL2 Assets", 11)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ac = new SolidBrush(Tema.TC(255))) using (var ba = new SolidBrush(Tema.TC(45))) using (var pe = new Pen(Tema.TC(60), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                {
                    if (vs.Count == 0) g.DrawString(!App.Aj.PorActivo ? "Enciéndelo y aquí saldrá todo lo que copies: textos, fotos y archivos." : caja.Text != "" ? "Nada con eso." : "Copia algo y saldrá aquí.", ft, gr, new RectangleF(6, 10, w - 12, 40));
                    foreach (var f in vs)
                    {
                        int h = Alto(f); if (i == sobre) g.FillRectangle(ba, 0, y, w, h - 1); g.DrawLine(pe, 0, y + h - 1, w, y + h - 1); var hh = new DateTime(f.Hora); var min = (ya - hh).TotalMinutes; string hace = min < 1 ? "ahora" : min < 60 ? "hace " + (int)min + " min" : hh.Date == ya.Date ? hh.ToString("HH:mm") : hh.ToString("d MMM");
                        if (f.Mini != null) { g.DrawImage(f.Mini, 6, y + 6, f.Mini.Width, f.Mini.Height); g.DrawString(f.Texto, ft, Brushes.White, new RectangleF(168, y + 8, w - 240, 34), sf); }
                        else { var t = f.Texto.Length > 300 ? f.Texto.Substring(0, 300) : f.Texto; t = System.Text.RegularExpressions.Regex.Replace(t, @"\s+", " ").Trim(); g.DrawString((f.Tipo == "archivos" ? "Archivos: " : "") + t, ft, Brushes.White, new RectangleF(6, y + 5, w - 76, 31), sf); }
                        g.DrawString(hace + (f.Tipo == "texto" && f.Texto.Length > 90 ? " · " + f.Texto.Length + " letras" : ""), fp, gr, f.Mini != null ? 168 : 6, y + h - 16); g.DrawString(f.Fijo ? "\uE841" : "\uE718", fi, f.Fijo ? ac : gr, w - 60, y + 8); g.DrawString("\uE711", fi, gr, w - 28, y + 8); y += h; i++;
                    }
                }
            }
            catch (Exception ex) { App.Log("portapapeles lista", ex); }
        }
        public static void CerrarTodo() { oreja?.Quitar(); oreja = null; respiro?.Dispose(); respiro = null; if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h); [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr h); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    }
}
