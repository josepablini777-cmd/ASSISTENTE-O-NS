// =====================================================================
//  ¿CUÁNTO JUEGO? (26/12/2026; botón c00lgui:jugado). Apunta el tiempo que tienes un juego delante (el mismo ojo que Clips: JuegoDelante), por días. Solo en este PC (jugado.json).
//  Vale para todos: Steam, Epic, Roblox, Minecraft... No cuenta si llevas 5 min sin tocar nada ni si el juego está detrás.
//  AVISO (JugAviso, minutos seguidos; 0 = no): una tarjeta, sin quitarte del juego. Se apaga del todo con «Apuntar lo que juego».
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Jugado
    {
        const int CADA = 5; static Dictionary<string, Dictionary<string, int>> dias; static string Ruta => Lab.Ruta("jugado.json"); static Timer reloj; static int sinGuardar, seguidos, fuera, avisado; public static Func<string> PruebaJuego; public static Func<DateTime> PruebaAhora; public static string UltimoAviso = "";
        static DateTime Ahora => PruebaAhora?.Invoke() ?? DateTime.Now; public static Dictionary<string, Dictionary<string, int>> Dias => dias ??= Juntar(Leer());   // «2026-12-26» -> juego -> segundos
        static Dictionary<string, Dictionary<string, int>> Leer() { try { if (File.Exists(Ruta)) return new JavaScriptSerializer { MaxJsonLength = 50000000 }.Deserialize<Dictionary<string, Dictionary<string, int>>>(File.ReadAllText(Ruta, Encoding.UTF8)) ?? new Dictionary<string, Dictionary<string, int>>(); } catch (Exception ex) { App.Log("jugado", ex); try { File.Copy(Ruta, Ruta + ".roto", true); } catch { } } return new Dictionary<string, Dictionary<string, int>>(); }
        /// lo apuntado antes con los FPS en el nombre se suma en un solo juego
        public static Dictionary<string, Dictionary<string, int>> Juntar(Dictionary<string, Dictionary<string, int>> v) => v.ToDictionary(d => d.Key, d => d.Value.GroupBy(x => Clips.SinMarcador(x.Key) is var n && n.Length > 1 ? n : x.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Value)));
        static void Guardar() { sinGuardar = 0; try { Directory.CreateDirectory(Path.GetDirectoryName(Ruta)); App.Escribir(Ruta, new[] { new JavaScriptSerializer { MaxJsonLength = 50000000 }.Serialize(Dias) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("jugado", ex); } }
        public static void AlArrancar() { if (Lab.Prueba) return; reloj = new Timer { Interval = CADA * 1000 }; reloj.Tick += (s, e) => { try { Mirar(); } catch (Exception ex) { App.Log("jugado", ex); } }; reloj.Start(); }
        [StructLayout(LayoutKind.Sequential)] struct Ult { public uint T; public uint Hora; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Ult u);
        static bool Quieto() { if (Lab.Prueba) return false; var u = new Ult { T = 8 }; return GetLastInputInfo(ref u) && unchecked((uint)Environment.TickCount - u.Hora) > 300000 && !Mando_.Tocado(); }
        /// los mandos no cuentan como «tocar el PC» para Windows
        static class Mando_
        {
            [StructLayout(LayoutKind.Sequential)] struct Est { public uint N; public ushort B; public byte L, R; public short A, C, D, E; } [DllImport("xinput1_4.dll")] static extern int XInputGetState(int i, out Est e); static readonly uint[] vistos = new uint[4]; static int cuando = -400000;
            public static void Mirar() { try { for (int i = 0; i < 4; i++) if (XInputGetState(i, out var e) == 0 && e.N != vistos[i]) { vistos[i] = e.N; cuando = App.Ahora; } } catch { } } public static bool Tocado() => unchecked(App.Ahora - cuando) < 300000;
        }
        /// cada 5 s: ¿hay un juego delante?
        public static void Mirar()
        {
            if (!App.Aj.JugContar) return; if (!Lab.Prueba) Mando_.Mirar(); var j = PruebaJuego != null ? PruebaJuego() : Clips.NombreJuego;
            if (j == null || Quieto()) { if (++fuera * CADA >= 600) { seguidos = 0; avisado = 0; } if (sinGuardar > 0 && fuera == 3) Guardar(); return; }
            fuera = 0; seguidos += CADA; var d = Ahora.ToString("yyyy-MM-dd"); if (!Dias.TryGetValue(d, out var x)) Dias[d] = x = new Dictionary<string, int>(); x[j] = (x.TryGetValue(j, out var n) ? n : 0) + CADA; if ((sinGuardar += CADA) >= 120) Guardar();
            int cada = App.Aj.JugAviso * 60; if (cada > 0 && seguidos / cada > avisado) { avisado = seguidos / cada; UltimoAviso = "Llevas " + Cuando.Largo(TimeSpan.FromSeconds(seguidos)) + " jugando seguido"; Tarjeta.Poner(new Tarjeta.Datos { Titulo = UltimoAviso, Texto = "Un vaso de agua y estira la espalda. ¡Luego sigues!", Ms = 9000 }); }
        }
        /// juego -> segundos, desde ese día (incluido)
        public static List<(string j, int s)> Desde(DateTime d) { var k = d.ToString("yyyy-MM-dd"); return Dias.Where(x => string.CompareOrdinal(x.Key, k) >= 0).SelectMany(x => x.Value).GroupBy(x => x.Key).Select(g => (g.Key, g.Sum(x => x.Value))).OrderByDescending(x => x.Item2).ToList(); }
        static int DelDia(DateTime d) => Dias.TryGetValue(d.ToString("yyyy-MM-dd"), out var x) ? x.Values.Sum() : 0;
        public static string Horas(int s) => s < 60 ? "0 min" : s < 3600 ? s / 60 + " min" : s / 3600 + " h" + (s % 3600 / 60 > 0 ? " " + s % 3600 / 60 + " min" : "");

        const int JW = 560, JH = 520; public static Form Ventana; static bool saliendo; static string ver = "semana"; static Button bS, bM, bT; static int hastaBorrar;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("¿Cuánto juego?", JW, JH, Pinta, () => saliendo); bS = HBoton.Nuevo("7 DÍAS", 16, 58, 100, 28, () => { ver = "semana"; Refrescar(); }); bM = HBoton.Nuevo("30 DÍAS", 124, 58, 100, 28, () => { ver = "mes"; Refrescar(); }); bT = HBoton.Nuevo("SIEMPRE", 232, 58, 100, 28, () => { ver = "todo"; Refrescar(); }); f.Controls.Add(bS); f.Controls.Add(bM); f.Controls.Add(bT);
                var i = new Interruptor { Text = "Apuntar lo que juego", Checked = App.Aj.JugContar, Location = new Point(16, 426), Size = new Size(230, 38), BackColor = Tema.F }; i.CheckedChanged += (s, e) => { App.Aj.JugContar = i.Checked; App.Aj.Guardar(); Refrescar(); }; f.Controls.Add(i);
                var valores = new[] { 0, 60, 120, 180 }; var o = new Opciones("Avísame si llevo seguido", new[] { "No", "1 h", "2 h", "3 h" }, 270) { Location = new Point(272, 426), BackColor = Tema.F }; o.Poner(Math.Max(0, Array.IndexOf(valores, App.Aj.JugAviso))); o.Cambia += (s, e) => { App.Aj.JugAviso = valores[o.Elegido]; App.Aj.Guardar(); avisado = App.Aj.JugAviso > 0 ? seguidos / (App.Aj.JugAviso * 60) : 0; }; f.Controls.Add(o);
                Button b = null; b = HBoton.Nuevo("BORRAR TODO LO APUNTADO", 16, 480, 190, 26, () => { if (hastaBorrar == 0 || unchecked(App.Ahora - hastaBorrar) > 0) { hastaBorrar = App.Ahora + 4000; b.Text = "¿SEGURO? PULSA OTRA VEZ"; return; } hastaBorrar = 0; b.Text = "BORRAR TODO LO APUNTADO"; Dias.Clear(); Guardar(); Refrescar(); }, 8); f.Controls.Add(b);
                f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed) return; HBoton.Marcar(bS, ver == "semana"); HBoton.Marcar(bM, ver == "mes"); HBoton.Marcar(bT, ver == "todo"); Ventana.Invalidate(); }
        static void Pinta(Graphics g)
        {
            var hoy = Ahora.Date; int n = ver == "semana" ? 7 : 30; var de = ver == "todo" ? DateTime.MinValue.AddYears(1) : hoy.AddDays(1 - n); var l = Desde(de); int total = l.Sum(x => x.s); var ac = Tema.TC(255); g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ft = G.FntP("Arial", 20, FontStyle.Bold)) using (var fb = G.FntP("Arial", 9.5, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8)) using (var bb = new SolidBrush(ac)) using (var fl = new SolidBrush(Tema.TC(70))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ce = new StringFormat { Alignment = StringAlignment.Center }) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (var dr = new StringFormat { Alignment = StringAlignment.Far })
            {
                g.DrawString(Horas(total), ft, Brushes.White, 14, 98); g.DrawString(total == 0 ? (App.Aj.JugContar ? "Aún no hay nada: juega un rato y vuelve." : "Está apagado.") : ver == "semana" ? "en los últimos 7 días" : ver == "mes" ? "en los últimos 30 días" : "desde que lo apunto", fp, gr, 17, 130);
                // las barras, un día cada una
                int nb = ver == "semana" ? 7 : 30; float x0 = 16, w = (JW - 32f) / nb, yb = 236; int max = Math.Max(3600, Enumerable.Range(0, nb).Max(i => DelDia(hoy.AddDays(i - nb + 1)))); for (int i = 0; i < nb; i++) { var d = hoy.AddDays(i - nb + 1); int s = DelDia(d); float h = 72f * s / max; g.FillRectangle(fl, x0 + i * w + 2, yb - 1, w - 4, 1); if (s > 0) g.FillRectangle(bb, x0 + i * w + (nb == 7 ? 14 : 2), yb - Math.Max(2, h), w - (nb == 7 ? 28 : 4), Math.Max(2, h)); if (nb == 7) { g.DrawString(d == hoy ? "hoy" : d.ToString("ddd", new System.Globalization.CultureInfo("es-ES")).TrimEnd('.'), fp, gr, x0 + i * w + w / 2, yb + 3, ce); if (s >= 60) g.DrawString(Horas(s), fp, Brushes.White, x0 + i * w + w / 2, yb - h - 14, ce); } else if (i % 5 == 4) g.DrawString(d.Day.ToString(), fp, gr, x0 + i * w + w / 2, yb + 3, ce); }
                float y = 266; foreach (var (j, s) in l.Take(5)) { g.DrawString(j, fb, Brushes.White, new RectangleF(14, y, 200, 18), sf); g.FillRectangle(fl, 220, y + 4, 230, 8); g.FillRectangle(bb, 220, y + 4, Math.Max(2, 230f * s / Math.Max(1, l[0].s)), 8); g.DrawString(Horas(s), fb, Brushes.White, new RectangleF(452, y, 94, 18), dr); y += 28; } if (l.Count > 5) g.DrawString("y " + (l.Count - 5) + " más (" + Horas(l.Skip(5).Sum(q => q.s)) + ")", fp, gr, 16, y);
                g.DrawString("No sale de tu PC. Cuenta mientras el juego está delante.", fp, gr, 220, 487);
            }
        }
        public static void CerrarTodo() { reloj?.Stop(); if (sinGuardar > 0) Guardar(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
