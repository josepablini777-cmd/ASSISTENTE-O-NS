// =====================================================================
//  LO QUE MÁS ESCUCHAS (26/12/2026; botón c00lgui:escuchado). Cada 5 s mira qué suena en Música (lo tuyo o YouTube Music: Letra.Ahora) y lo apunta por días. Solo en este PC (escuchado.json).
//  Una canción cuenta como «puesta» a los 30 s. Un clic en una canción la pone. COPIAR COMO FOTO = una tarjeta con los colores de la skin, para Discord.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Escuchado
    {
        const int CADA = 5; const char SEP = '\t'; static Dictionary<string, Dictionary<string, int[]>> dias; static string Ruta => Lab.Ruta("escuchado.json"); static Timer reloj; static int sinGuardar, lleva; static string cual = ""; static double iba; static bool contada;
        public static Func<DateTime> PruebaAhora; public static string UltimaPuesta = ""; static DateTime Ahora => PruebaAhora?.Invoke() ?? DateTime.Now;
        public static Dictionary<string, Dictionary<string, int[]>> Dias => dias ??= Leer();   // «2026-12-26» -> «artista\ttítulo» -> [segundos, veces]
        static JavaScriptSerializer Js => new JavaScriptSerializer { MaxJsonLength = 100000000 };
        static Dictionary<string, Dictionary<string, int[]>> Leer() { try { if (File.Exists(Ruta)) return Js.Deserialize<Dictionary<string, Dictionary<string, int[]>>>(File.ReadAllText(Ruta, Encoding.UTF8)) ?? new Dictionary<string, Dictionary<string, int[]>>(); } catch (Exception ex) { App.Log("escuchado", ex); try { File.Copy(Ruta, Ruta + ".roto", true); } catch { } } return new Dictionary<string, Dictionary<string, int[]>>(); }
        static void Guardar() { sinGuardar = 0; try { Directory.CreateDirectory(Path.GetDirectoryName(Ruta)); App.Escribir(Ruta, new[] { Js.Serialize(Dias) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("escuchado", ex); } }
        public static void AlArrancar() { if (Lab.Prueba) return; reloj = new Timer { Interval = CADA * 1000 }; reloj.Tick += (s, e) => { try { Mirar(); } catch (Exception ex) { App.Log("escuchado", ex); } }; reloj.Start(); }
        /// «Never Gonna Give You Up (Official Video)» y «Never Gonna Give You Up» son la misma
        public static string Limpio(string t) => Regex.Replace(Regex.Replace(Regex.Replace((t ?? "").Replace(SEP, ' '), @"\s*[\(\[][^\)\]]*(official|oficial|video|vídeo|audio|lyric|letra|visuali[sz]er|remaster|\bhd\b|\b4k\b|\bmv\b)[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase), @"\s+-\s+Topic$", "", RegexOptions.IgnoreCase), @"\s+", " ").Trim();
        /// cada 5 s: ¿qué suena?
        public static void Mirar()
        {
            var c = App.Aj.EscContar ? Letra.Ahora() : null; if (c == null || !c.Suena || (c.Titulo ?? "") == "") { if (sinGuardar > 0) Guardar(); return; }
            var k = Limpio(c.Artista) + SEP + Limpio(c.Titulo); if (k != cual || c.Va < iba - 20 && c.Va < 10) { cual = k; lleva = 0; contada = false; } iba = c.Va; lleva += CADA;   // otra canción, o la misma otra vez desde el principio
            var d = Ahora.ToString("yyyy-MM-dd"); if (!Dias.TryGetValue(d, out var x)) Dias[d] = x = new Dictionary<string, int[]>(); if (!x.TryGetValue(k, out var v) || v.Length < 2) x[k] = v = new int[2]; v[0] += CADA; if (!contada && lleva >= 30) { contada = true; v[1]++; } if ((sinGuardar += CADA) >= 120) Guardar();
        }
        static IEnumerable<(string a, string t, int s, int n)> Todo(DateTime de) { var k = de.ToString("yyyy-MM-dd"); return Dias.Where(x => string.CompareOrdinal(x.Key, k) >= 0).SelectMany(x => x.Value).Select(x => { var i = x.Key.IndexOf(SEP); return (i < 0 ? "" : x.Key.Substring(0, i), x.Key.Substring(i + 1), x.Value[0], x.Value.Length > 1 ? x.Value[1] : 0); }); }
        public static List<(string a, string t, int s, int n)> Canciones(DateTime de) => Todo(de).GroupBy(x => (x.a, x.t)).Select(g => (g.Key.a, g.Key.t, g.Sum(x => x.s), g.Sum(x => x.n))).Where(x => x.Item4 > 0).OrderByDescending(x => x.Item4).ThenByDescending(x => x.Item3).ToList();
        public static List<(string a, int s, int n)> Artistas(DateTime de) => Todo(de).Where(x => x.a != "").GroupBy(x => x.a, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, g.Sum(x => x.s), g.Sum(x => x.n))).OrderByDescending(x => x.Item2).ToList();
        public static int Total(DateTime de) => Todo(de).Sum(x => x.s);

        const int EW = 620, EH = 500, Y0 = 196, FILA = 40; public static Form Ventana; static bool saliendo; static string ver = "mes", dicho = ""; static Button bS, bM, bT; static int hastaBorrar, encima = -1;
        static DateTime De => ver == "semana" ? Ahora.Date.AddDays(-6) : ver == "mes" ? Ahora.Date.AddDays(-29) : new DateTime(2000, 1, 1); static string Cuando_ => ver == "semana" ? "en los últimos 7 días" : ver == "mes" ? "en los últimos 30 días" : "desde que lo apunto";
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Lo que más escuchas", EW, EH, Pinta, () => saliendo); bS = HBoton.Nuevo("7 DÍAS", 16, 58, 100, 28, () => { ver = "semana"; Refrescar(); }); bM = HBoton.Nuevo("30 DÍAS", 124, 58, 100, 28, () => { ver = "mes"; Refrescar(); }); bT = HBoton.Nuevo("SIEMPRE", 232, 58, 100, 28, () => { ver = "todo"; Refrescar(); }); f.Controls.Add(bS); f.Controls.Add(bM); f.Controls.Add(bT);
                f.Controls.Add(HBoton.Nuevo("COPIAR COMO FOTO", EW - 196, 58, 180, 28, () => { if (Canciones(De).Count == 0) { Di("Aún no hay nada que copiar."); return; } using (var b = Foto_()) Recorte.Copiar(b); Di("Copiada. Pégala en Discord con Ctrl+V."); }));
                var i = new Interruptor { Text = "Apuntar lo que escucho", Checked = App.Aj.EscContar, Location = new Point(16, EH - 54), Size = new Size(240, 38), BackColor = Tema.F }; i.CheckedChanged += (s, e) => { App.Aj.EscContar = i.Checked; App.Aj.Guardar(); Refrescar(); }; f.Controls.Add(i);
                Button b2 = null; b2 = HBoton.Nuevo("BORRARLO TODO", EW - 176, EH - 48, 160, 26, () => { if (hastaBorrar == 0 || unchecked(App.Ahora - hastaBorrar) > 0) { hastaBorrar = App.Ahora + 4000; b2.Text = "¿SEGURO? OTRA VEZ"; return; } hastaBorrar = 0; b2.Text = "BORRARLO TODO"; Dias.Clear(); Guardar(); Refrescar(); }, 8); f.Controls.Add(b2);
                f.MouseMove += (s, e) => { var h = Cual(e.Location); if (h != encima) { encima = h; f.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; f.Invalidate(); } }; f.MouseClick += (s, e) => { var h = Cual(e.Location); if (h >= 0) Poner(Canciones(De)[h]); };
                f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            dicho = ""; Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        static int Cual(Point p) { float x = p.X / (float)App.K, y = p.Y / (float)App.K; int i = (int)Math.Floor((y - Y0) / FILA); return x > EW / 2 && x < EW - 10 && i >= 0 && i < Math.Min(5, Canciones(De).Count) ? i : -1; }
        static async void Poner((string a, string t, int s, int n) c) { UltimaPuesta = (c.a + " " + c.t).Trim(); if (Lab.Prueba) return; try { Di("Poniendo «" + c.t + "»…"); var h = await Obedecer.Hacer("musica_poner", UltimaPuesta); Di(h.Texto); } catch (Exception ex) { App.Log("escuchado poner", ex); } }
        static void Di(string t) { dicho = t; Ventana?.Invalidate(); }
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed) return; HBoton.Marcar(bS, ver == "semana"); HBoton.Marcar(bM, ver == "mes"); HBoton.Marcar(bT, ver == "todo"); encima = -1; Ventana.Invalidate(); }
        static string Veces(int n) => n == 1 ? "1 vez" : n + " veces";
        static void Pinta(Graphics g)
        {
            var ca = Canciones(De); var ar = Artistas(De); int total = Total(De); var ac = Tema.TC(255); g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ft = G.FntP("Arial", 20, FontStyle.Bold)) using (var fn = G.FntP("Arial", 15, FontStyle.Bold)) using (var fb = G.FntP("Arial", 9.5, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8)) using (var bb = new SolidBrush(ac)) using (var fl = new SolidBrush(Tema.TC(45))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ce = new StringFormat { Alignment = StringAlignment.Center }) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(Jugado.Horas(total), ft, Brushes.White, 14, 98); g.DrawString(ca.Count == 0 ? (App.Aj.EscContar ? "Aún no hay nada: pon algo en Música y vuelve." : "Está apagado.") : "de música " + Cuando_, fp, gr, 17, 130);
                if (ca.Count > 0) { g.DrawString("ARTISTAS", fb, bb, 14, 168); g.DrawString("CANCIONES (un clic la pone)", fb, bb, EW / 2 + 4, 168); }
                for (int i = 0; i < Math.Min(5, ar.Count); i++) { float y = Y0 + i * FILA; g.DrawString((i + 1).ToString(), fn, bb, 28, y + 5, ce); g.DrawString(ar[i].a, fb, Brushes.White, new RectangleF(48, y + 4, EW / 2 - 66, 17), sf); g.DrawString(Jugado.Horas(ar[i].s), fp, gr, 48, y + 20); }
                for (int i = 0; i < Math.Min(5, ca.Count); i++) { float y = Y0 + i * FILA, x = EW / 2; if (i == encima) g.FillRectangle(fl, x, y, EW / 2 - 12, FILA - 3); g.DrawString((i + 1).ToString(), fn, bb, x + 18, y + 5, ce); g.DrawString(ca[i].t, fb, Brushes.White, new RectangleF(x + 38, y + 4, EW / 2 - 56, 17), sf); g.DrawString((ca[i].a == "" ? "" : ca[i].a + " · ") + Veces(ca[i].n), fp, gr, new RectangleF(x + 38, y + 20, EW / 2 - 56, 15), sf); }
                g.DrawString(dicho != "" ? dicho : "Solo cuenta lo que pones en Música de c00lgui. No sale de tu PC.", fp, dicho != "" ? Brushes.White : gr, new RectangleF(17, 410, EW - 34, 16), sf);
            }
        }
        /// la tarjeta para enseñar (1080 x 1350)
        public static Bitmap Foto_()
        {
            var ca = Canciones(De); var ar = Artistas(De); var b = new Bitmap(1080, 1350); var ac = Tema.TC(255); var f0 = Tema.F;
            using (var g = Graphics.FromImage(b)) using (var fo = new LinearGradientBrush(new Rectangle(0, 0, 1080, 1350), f0, Color.FromArgb(255, (f0.R * 2 + ac.R) / 3, (f0.G * 2 + ac.G) / 3, (f0.B * 2 + ac.B) / 3), 70f)) using (var bb = new SolidBrush(ac)) using (var pe = new Pen(ac, 10)) using (var gr = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
            using (var t1 = new Font("Arial Black", 58, GraphicsUnit.Pixel)) using (var t2 = new Font("Arial Black", 130, GraphicsUnit.Pixel)) using (var t3 = new Font("Arial", 34, FontStyle.Bold, GraphicsUnit.Pixel)) using (var t4 = new Font("Arial", 40, FontStyle.Bold, GraphicsUnit.Pixel)) using (var t5 = new Font("Arial", 28, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (var ce = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.FillRectangle(fo, 0, 0, 1080, 1350); g.DrawRectangle(pe, 5, 5, 1070, 1340);
                g.DrawString("LO QUE MÁS ESCUCHO", t1, Brushes.White, 60, 60); float ta = 130; var h = Jugado.Horas(Total(De)); g.DrawString(h, t2, bb, 48, 140); g.DrawString("de música " + Cuando_, t3, gr, 64, 310); _ = ta;
                g.DrawString("CANCIONES", t3, bb, 64, 410); for (int i = 0; i < Math.Min(5, ca.Count); i++) { float y = 465 + i * 92; g.DrawString((i + 1).ToString(), t4, bb, 90, y + 14, ce); g.DrawString(ca[i].t, t4, Brushes.White, new RectangleF(130, y, 880, 48), sf); g.DrawString((ca[i].a == "" ? "" : ca[i].a + " · ") + Veces(ca[i].n), t5, gr, new RectangleF(132, y + 47, 880, 36), sf); }
                g.DrawString("ARTISTAS", t3, bb, 64, 950); for (int i = 0; i < Math.Min(5, ar.Count); i++) { float y = 1005 + i * 54; g.DrawString((i + 1).ToString(), t3, bb, 90, y, ce); g.DrawString(ar[i].a, t3, Brushes.White, new RectangleF(130, y, 640, 42), sf); g.DrawString(Jugado.Horas(ar[i].s), t5, gr, 790, y + 5); }
                g.DrawString("c00lgui", t3, bb, 890, 1285);
            }
            return b;
        }
        public static void CerrarTodo() { reloj?.Stop(); if (sinGuardar > 0) Guardar(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
