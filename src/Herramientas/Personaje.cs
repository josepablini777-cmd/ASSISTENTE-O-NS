// =====================================================================
//  TU PERSONAJE HABLA (27/12/2026; botón c00lgui:personaje): un personaje que mueve la boca con tu micro. SeaDrive, Static Miku (sus dibujos de la barra, ver Sentado.cs) o dos fotos de la persona (callado y hablando).
//  Dos sitios: encima del juego (Capa, los clics la atraviesan) y una ventana de fondo liso para OBS o para compartir en Discord. Apagado de serie. Solo mide cuánto suena el micro: no graba ni guarda nada.
//  Dibuja() es el único que pinta: la vista previa, el juego y la ventana salen iguales.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class Personaje
    {
        public class Datos { public string Cual = "seadrive", Callado = "", Hablando = "", Sitio = "bd", Tam = "2", Fondo = "rosa"; public int Sens = 2; public bool Salta = true; public double X = -1, Y = -1; public string Pantalla = ""; }
        static Datos d; public static Datos D_ => d ??= Almacen.Leer<Datos>("personaje.json"); static void Guarda() => Almacen.Guardar("personaje.json", D_); public static readonly Vista V = new Vista("Tu personaje habla", 620, 650, Construir) { AlEsconder = () => Mirar() };
        static readonly (string id, string n)[] Quien = { ("seadrive", "SEADRIVE"), ("staticmiku", "STATIC MIKU"), ("mio", "EL MÍO") };
        static readonly Dictionary<string, Bitmap[]> dibujos = new Dictionary<string, Bitmap[]>(); static string cargado = ""; static Oreja oreja; static double nivel, alto, salto; static int abre, parpadeo, hastaMira, feliz, golpe, encima; static string lado = ""; static bool boca; static Timer reloj; static Capa capa; static Form ven; static Lienzo previa;
        public static bool EnJuego => capa != null; public static bool EnVentana => ven != null; public static Func<double> PruebaNivel; public static bool Habla => boca; public static Bitmap Prueba => capa?.Ultima; public static string Cara { get; private set; } = "normal";

        // para OBS (Directo.cs): qué dibujos hay, cada uno en png, y cuál toca ahora
        public static void MirarWeb() => Mirar(); public static (string, double) Ahora_ => (dibujos.ContainsKey(Cara) ? Cara : "normal", salto); public static object Web_() => new Dictionary<string, object> { ["k"] = Math.Abs(cargado.GetHashCode()), ["f"] = D_.Cual == "staticmiku" ? 12 : 6, ["c"] = dibujos.ToDictionary(x => x.Key, x => (object)x.Value.Length) }; public static byte[] Png(string cara, int n) { if (!dibujos.TryGetValue(cara, out var l) || n < 0 || n >= l.Length) return null; using (var m = new MemoryStream()) { l[n].Save(m, System.Drawing.Imaging.ImageFormat.Png); return m.ToArray(); } }
        static void Cargar()
        {
            string c = D_.Cual + "|" + D_.Callado + "|" + D_.Hablando; if (c == cargado) return; cargado = c; foreach (var b in dibujos.Values.SelectMany(x => x)) b.Dispose(); dibujos.Clear();
            try
            {
                if (D_.Cual == "mio") { foreach (var (k, r) in new[] { ("normal", D_.Callado), ("normal-habla", D_.Hablando) }) if (r != "" && File.Exists(r)) using (var i = Web.Leer(File.ReadAllBytes(r), 900)) if (i != null) dibujos[k] = new[] { new Bitmap(i) }; if (!dibujos.ContainsKey("normal") && dibujos.TryGetValue("normal-habla", out var h)) dibujos["normal"] = new[] { new Bitmap(h[0]) }; return; }
                foreach (var g in Directory.GetFiles(App.Ruta("skins\\" + D_.Cual + "\\barra"), "*_??.png").OrderBy(f => f, StringComparer.Ordinal).GroupBy(f => Path.GetFileName(f).Substring(0, Path.GetFileName(f).Length - 7))) dibujos[g.Key] = g.Select(f => { using (var i = Image.FromFile(f)) return new Bitmap(i); }).ToArray();
            }
            catch (Exception ex) { App.Log("personaje", ex); }
        }
        /// hace falta el micro solo si se ve en algún sitio
        static void Mirar()
        {
            bool hace = EnJuego || EnVentana || V.SeVe || Directo.Mira("personaje"); if (hace) { Cargar(); if (reloj == null) { reloj = new Timer { Interval = 40 }; reloj.Tick += (s, e) => { try { Paso(); } catch (Exception ex) { App.Log("personaje", ex); } }; } reloj.Start(); if (oreja == null && PruebaNivel == null) oreja = new Oreja(Llega, MiMicro.Vale()); } else { reloj?.Stop(); oreja?.Parar(); oreja = null; nivel = 0; }
        }
        public static void OtroMicroYa() { if (oreja == null) return; oreja.Parar(); oreja = null; Mirar(); }
        static void Llega(short[] b, int n) { double s = 0; for (int i = 0; i < n; i++) { double v = (b[i * 2] + b[i * 2 + 1]) / 65536.0; s += v * v; } double r = Math.Sqrt(s / Math.Max(1, n)); nivel = Math.Max(r, nivel * 0.7); }
        static void Paso()
        {
            int t = App.Ahora; double r = PruebaNivel?.Invoke() ?? nivel, lim = 0.045 / Math.Pow(2, D_.Sens), dice = Botonera.NivelVoz(); if (dice > 0.012) r = Math.Max(r, lim * Math.Min(7, 1.5 + dice * 40)); alto += (r - alto) * 0.3; bool suena = r > lim; if (suena) { if (!boca) { golpe = t; } abre = t + 160; } boca = unchecked(abre - t) > 0; if (r > lim * 9) feliz = t + 900;
            if (parpadeo == 0 || unchecked(t - parpadeo) > 160) parpadeo = t + App.Rnd.Next(2500, 6000);   // parpadeo = cuando empieza el siguiente
            if (unchecked(t - hastaMira) > 0) { lado = lado == "" && App.Rnd.Next(0, 3) == 0 ? App.Rnd.Next(0, 2) == 0 ? "izq" : "der" : ""; hastaMira = t + (lado == "" ? App.Rnd.Next(2500, 6000) : App.Rnd.Next(700, 1500)); }
            string c = unchecked(t - feliz) < 0 && dibujos.ContainsKey("feliz") ? "feliz" : unchecked(t - parpadeo) >= 0 && dibujos.ContainsKey("cerrados") ? "cerrados" : lado != "" && dibujos.ContainsKey(lado) ? lado : "normal"; Cara = c + (boca && dibujos.ContainsKey(c + "-habla") ? "-habla" : "");
            double meta = D_.Salta && !App.Aj.Epilepsia ? Math.Min(1, boca ? 0.35 + alto / lim * 0.06 : 0) * Math.Abs(Math.Sin(unchecked(t - golpe) / 95.0)) : 0; salto += (meta - salto) * 0.5; previa?.Invalidate(); if (capa != null) EnElJuego(); ven?.Invalidate(); if (capa != null && unchecked(t - encima) > 2000) { encima = t; capa.Encima(); }
        }
        /// el personaje dentro de w x h, con los pies abajo
        public static void Dibuja(Graphics g, float w, float h)
        {
            if (!dibujos.TryGetValue(Cara, out var l) && !dibujos.TryGetValue("normal", out l)) return; int fps = D_.Cual == "staticmiku" ? 12 : 6; var b = l[(int)((uint)App.Ahora * (long)fps / 1000 % l.Length)]; float sube = h * 0.07f, k = Math.Min(w / b.Width, (h - sube) / b.Height), bw = b.Width * k, bh = b.Height * k, est = (float)(salto * 0.03), y = h - bh - (float)salto * sube; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var r = new RectangleF((w - bw * (1 - est)) / 2, y - bh * est, bw * (1 - est), bh * (1 + est)); g.DrawImage(b, r);
        }
        static Point? coge; static Point inicio, sitio; public static bool Moviendo { get; private set; } static int Alto_ => (D_.Tam == "1" ? 150 : D_.Tam == "3" ? 360 : D_.Tam == "4" ? 520 : 240);
        static void EnElJuego()
        {
            int h = Alto_, w = h; if (dibujos.TryGetValue("normal", out var l)) w = (int)Math.Min(h * 1.8, Math.Max(h * 0.5, (double)h * l[0].Width / l[0].Height + 8)); if (coge == null) { var a = Pantallas.DelJuego(D_.X < 0 ? "" : D_.Pantalla); if (D_.X >= 0) sitio = new Point(a.X + (int)(D_.X * a.Width), a.Y + (int)(D_.Y * a.Height)); else sitio = new Point(D_.Sitio.EndsWith("i") ? a.X + 12 : a.Right - w - 12, D_.Sitio.StartsWith("a") ? a.Y + 12 : a.Bottom - h); sitio.X = Math.Max(a.X - w / 3, Math.Min(sitio.X, a.Right - w * 2 / 3)); sitio.Y = Math.Max(a.Y, Math.Min(sitio.Y, a.Bottom - h / 2)); }
            capa.Pinta(sitio.X, sitio.Y, w, h, g => { if (Moviendo) using (var p = new Pen(Color.White, 2) { DashStyle = DashStyle.Dash }) using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) { g.FillRectangle(b, 1, 1, w - 2, h - 2); g.DrawRectangle(p, 1, 1, w - 3, h - 3); } Dibuja(g, w, h); });
        }
        public static void PonJuego(bool si)
        {
            if (si == EnJuego) return; Cargar(); if (si) { capa = new Capa("Tu personaje"); capa.MouseDown += (s, e) => { coge = Cursor.Position; inicio = capa.Donde; }; capa.MouseMove += (s, e) => { if (coge is Point p) { sitio = new Point(inicio.X + Cursor.Position.X - p.X, inicio.Y + Cursor.Position.Y - p.Y); EnElJuego(); } }; capa.MouseUp += (s, e) => { if (coge == null) return; coge = null; D_.Pantalla = Pantallas.Dejada(new Point(sitio.X + capa.Width / 2, sitio.Y + capa.Height / 2)); var a = Screen.FromPoint(new Point(sitio.X + capa.Width / 2, sitio.Y + capa.Height / 2)).Bounds; D_.X = Math.Max(0, (sitio.X - a.X) / (double)a.Width); D_.Y = Math.Max(0, (sitio.Y - a.Y) / (double)a.Height); Guarda(); }; EnElJuego(); }
            else { Moviendo = false; coge = null; capa.Close(); capa.Dispose(); capa = null; } Mirar();
        }
        static void Mover(bool si) { Moviendo = si && EnJuego; if (capa != null) capa.Clics = Moviendo; }
        static Color Liso => D_.Fondo == "azul" ? Color.FromArgb(0, 71, 255) : D_.Fondo == "rosa" ? Color.FromArgb(255, 0, 255) : D_.Fondo == "negro" ? Color.Black : Color.FromArgb(0, 255, 0);
        class Ven : Form { public Ven() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); } protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Liso); Dibuja(e.Graphics, ClientSize.Width, ClientSize.Height); } }
        public static void PonVentana(bool si)
        {
            if (si == EnVentana) return; if (si) { Cargar(); ven = new Ven { Text = "Personaje de c00lgui", ClientSize = new Size(420, 480), StartPosition = FormStartPosition.Manual, ShowIcon = false, MinimumSize = new Size(160, 180) }; if (Capa.Fuera) ven.Location = new Point(-9000, 100); else { var a = Screen.FromControl(V.F ?? (Control)App.Panel).WorkingArea; ven.Location = new Point(a.Right - ven.Width - 20, a.Bottom - ven.Height - 20); } ven.FormClosed += (s, e) => { ven = null; Mirar(); if (V.SeVe) V.Construir(); }; ven.Show(); }
            else ven.Close(); Mirar();
        }
        public static Form LaVentana => ven;
        public static void Mostrar() { V.Mostrar(); Mirar(); }
        public static void CerrarTodo() { PonJuego(false); PonVentana(false); V.Cerrar(); Mirar(); }
        static void Foto(bool habla) { using (var o = new OpenFileDialog { Title = habla ? "La foto hablando" : "La foto callado", Filter = "Imágenes|*.png;*.webp;*.jpg;*.jpeg;*.gif;*.bmp" }) if (o.ShowDialog(V.F) == DialogResult.OK) PonFoto(o.FileName, habla); }
        public static void PonFoto(string r, bool habla) { if (habla) D_.Hablando = r; else D_.Callado = r; D_.Cual = "mio"; Guarda(); Cargar(); V.Construir(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; previa = V.Pinta(4, y, 220, 250, g => { using (var b = new SolidBrush(Tema.TC(35))) g.FillRectangle(b, 0, 0, 220, 250); g.TranslateTransform(5, 5); Dibuja(g, 210, 240); g.TranslateTransform(-5, -5); double lim = 0.045 / Math.Pow(2, D_.Sens), q = Math.Min(1, (PruebaNivel?.Invoke() ?? nivel) / (lim * 4)); using (var b = new SolidBrush(boca ? Vista.Verde : Vista.Gris)) g.FillRectangle(b, 0, 246, (float)(220 * q), 4); });
            int x = 240; V.T("¿QUIÉN?", x, y, 200, 20, 9, Vista.Gris, true); V.Fila(Quien, D_.Cual, x, y + 20, 108, i => { D_.Cual = i; Guarda(); Cargar(); }); y += 60;
            if (D_.Cual == "mio") { V.B(D_.Callado == "" ? "FOTO CALLADO…" : "✔ CALLADO", x, y, 164, 30, () => Foto(false), 9); V.B(D_.Hablando == "" ? "FOTO HABLANDO…" : "✔ HABLANDO", x + 170, y, 164, 30, () => Foto(true), 9); y += 36; V.T("Mejor en PNG sin fondo. Con una sola también vale.", x, y, w - x, 18, 9, Vista.Gris); y += 26; }
            V.T("SE LE MUEVE LA BOCA…", x, y, 300, 20, 9, Vista.Gris, true); y += 20; V.Fila(new[] { ("1", "SI GRITO"), ("2", "NORMAL"), ("4", "CON NADA") }, D_.Sens + "", x, y, 108, i => { D_.Sens = int.Parse(i); Guarda(); }); y += 38; V.Si("Da saltitos al hablar", D_.Salta, x, y, 300, on => { D_.Salta = on; Guarda(); }); V.Mete(MiMicro.Boton(x, y + 38, 336, 28)); y = Math.Max(270, y + 76);
            V.B(EnJuego ? "QUITARLO DEL JUEGO" : "PONERLO ENCIMA DEL JUEGO", 4, y, 270, 36, () => { PonJuego(!EnJuego); V.Construir(); }, 10, EnJuego); V.T("Lo ves tú y quien vea tu pantalla.", 284, y + 9, w - 284, 20, 9.5, Vista.Gris); y += 44;
            V.T("TAMAÑO", 6, y + 4, 80, 20, 9, Vista.Gris, true); V.Fila(new[] { ("1", "PEQUEÑO"), ("2", "NORMAL"), ("3", "GRANDE"), ("4", "ENORME") }, D_.Tam, 90, y, 104, i => { D_.Tam = i; Guarda(); if (EnJuego) EnElJuego(); }); y += 34; V.T("DÓNDE", 6, y + 4, 80, 20, 9, Vista.Gris, true); int x2 = V.Fila(new[] { ("bi", "ABAJO IZQ."), ("bd", "ABAJO DER."), ("ai", "ARRIBA IZQ."), ("ad", "ARRIBA DER.") }, D_.X >= 0 ? "" : D_.Sitio, 90, y, 104, i => { D_.Sitio = i; D_.X = -1; Guarda(); if (EnJuego) EnElJuego(); }); y += 34; if (EnJuego) V.B(Moviendo ? "YA ESTÁ" : "MOVERLO CON EL RATÓN", 90, y, 214, 28, () => { Mover(!Moviendo); V.Construir(); }, 8.5, Moviendo); y += EnJuego ? 40 : 8;
            V.B(EnVentana ? "CERRAR SU VENTANA" : "UNA VENTANA PARA OBS O DISCORD", 4, y, 270, 36, () => { PonVentana(!EnVentana); V.Construir(); }, 9.5, EnVentana); V.T("Para directos y vídeos.", 284, y + 9, w - 284, 20, 9.5, Vista.Gris); y += 44; V.T("FONDO", 6, y + 4, 80, 20, 9, Vista.Gris, true); V.Fila(new[] { ("rosa", "ROSA"), ("verde", "VERDE"), ("azul", "AZUL"), ("negro", "NEGRO") }, D_.Fondo, 90, y, 104, i => { D_.Fondo = i; Guarda(); }); y += 36;
            V.Parrafo("En OBS: añade «Captura de ventana», elige «Personaje de c00lgui» y ponle el filtro «Clave de color». El fondo desaparece y queda solo el personaje. Tu voz no se graba: solo miro si suena. (SeaDrive va de verde: con ella, mejor el fondo rosa.)", 6, y, w - 10, 9.5, Vista.Gris);
        }
    }
}
