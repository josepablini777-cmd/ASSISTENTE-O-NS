// =====================================================================
//  AVÍSAME LUEGO (26/12/2026; botón c00lgui:avisos; voz «pon un temporizador»; también desde el buscador: «pizza en 12 min»)
//  Temporizadores y recordatorios escritos como se habla (Cuando.Entender). Se guardan en avisos.json: si apagas el PC, los que tocaban salen al abrir («se te pasó»).
//  Al llegar la hora: una tarjeta junto al reloj (no quita el foco: jugando no te saca del juego), lo dice el personaje y suena. +5 MIN lo repite.
//  Pruebas: EXE_LAB_DIR (carpeta), Avisos.PruebaAhora (qué hora es).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Avisos
    {
        public class Aviso { public string Texto = "", Repite = ""; public long Hora, Desde; public bool Cuenta; [ScriptIgnore] public DateTime Cuando { get => new DateTime(Hora); set => Hora = value.Ticks; } }
        static List<Aviso> lista; public static List<Aviso> Lista => lista ??= Leer(); static string Ruta => Lab.Ruta("avisos.json"); static Timer reloj; public static Func<DateTime> PruebaAhora; public static string UltimoAviso = "";
        static DateTime Ahora => PruebaAhora?.Invoke() ?? DateTime.Now;
        static List<Aviso> Leer() { try { if (File.Exists(Ruta)) return new JavaScriptSerializer().Deserialize<List<Aviso>>(File.ReadAllText(Ruta, Encoding.UTF8)) ?? new List<Aviso>(); } catch (Exception ex) { App.Log("avisos", ex); try { File.Copy(Ruta, Ruta + ".roto", true); } catch { } } return new List<Aviso>(); }
        static void Guardar() { try { Directory.CreateDirectory(Path.GetDirectoryName(Ruta)); App.Escribir(Ruta, new[] { new JavaScriptSerializer().Serialize(Lista) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("avisos", ex); } }

        public static void AlArrancar() { if (Lista.Count > 0) Encender(); }
        static void Encender() { if (reloj == null) { reloj = new Timer { Interval = 500 }; reloj.Tick += (s, e) => { try { Mirar(); if (Ventana != null && Ventana.Visible) hoja?.Invalidate(); } catch (Exception ex) { App.Log("avisos", ex); } }; } reloj.Start(); }
        /// lo apunta. null si no entiende cuándo
        public static Aviso Poner(string texto) { var m = Cuando.Entender(texto, Ahora); return m == null ? null : Poner(m); }
        public static Aviso Poner(Momento m) { var a = new Aviso { Texto = m.Texto, Repite = m.Repite, Cuando = m.Hora, Desde = Ahora.Ticks, Cuenta = m.Cuenta }; Lista.Add(a); Lista.Sort((x, y) => x.Hora.CompareTo(y.Hora)); Guardar(); Encender(); Refrescar(); return a; }
        public static void Quitar(Aviso a) { Lista.Remove(a); Guardar(); Refrescar(); }
        public static string Confirma(Aviso a) => (a.Cuenta ? "Te aviso dentro de " + Cuando.Largo(a.Cuando - new DateTime(a.Desde)) : "Te aviso " + (a.Repite == "dia" ? "cada día a las " + a.Cuando.ToString("HH:mm") : Cuando.EnCristiano(a.Cuando, Ahora) + (a.Repite == "sem" ? ", y así cada semana" : ""))) + (a.Texto == "" ? "." : ": " + a.Texto + ".");

        public static void Mirar()
        {
            var ya = Ahora; var tocan = Lista.Where(a => a.Cuando <= ya).ToList(); if (tocan.Count == 0) { if (Lista.Count == 0) reloj?.Stop(); return; }
            foreach (var a in tocan)
            {
                bool tarde = (ya - a.Cuando).TotalMinutes > 3; var h = a.Cuando;
                if (a.Repite == "") Lista.Remove(a); else { var s = TimeSpan.FromDays(a.Repite == "sem" ? 7 : 1); while (a.Cuando <= ya) a.Cuando = a.Cuando.Date.Add(s).Add(a.Cuando.TimeOfDay); }
                Sonar(a.Texto, tarde ? "Se te pasó: era " + Cuando.EnCristiano(h, ya) + "." : a.Cuenta ? "Se acabó el tiempo (" + Cuando.Largo(h - new DateTime(a.Desde)) + ")." : "Son las " + h.ToString("HH:mm") + ".");
            }
            Lista.Sort((x, y) => x.Hora.CompareTo(y.Hora)); Guardar(); Refrescar();
        }
        static void Sonar(string que, string sub)
        {
            var t = que == "" ? "¡Tiempo!" : "¡" + que + "!"; UltimoAviso = t + " | " + sub; var p = App.Panel;
            if (p != null) { if (p.Escondido) { Bandeja.UltimoGlobo = t; Sentado.Avisar(t); } else if (!p.Ocupado && !p.IntroActiva) p.Decir(t); }
            Tarjeta.Poner(new Tarjeta.Datos { Titulo = t, Texto = sub, Ms = 60000, Botones = new (string, Action)[] { ("5 MIN MÁS", () => Poner(new Momento { Hora = Ahora.AddMinutes(5), Texto = que, Cuenta = true })), ("VALE", null) } });
            if (App.Aj.Sonido) Pitar();   // es un aviso que has pedido tú: suena aunque esté «No molestar», pero no si has quitado el sonido
        }
        /// tres campanitas hechas con matemáticas (nada de archivos)
        static System.Media.SoundPlayer pito;
        static void Pitar()
        {
            try
            {
                int hz = 22050, n = hz * 2; var m = new MemoryStream(); var w = new BinaryWriter(m); double vol = 0.35 * App.Aj.Volumen / 100;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                for (int i = 0; i < n; i++) { double t = i / (double)hz, v = 0; for (int k = 0; k < 3; k++) { double u = t - k * 0.32; if (u > 0) { double f = new[] { 784, 988, 1319 }[k]; v += Math.Exp(-u * 5) * (Math.Sin(2 * Math.PI * f * u) + 0.3 * Math.Sin(4 * Math.PI * f * u)) * Math.Min(1, u * 200); } } w.Write((short)Math.Max(-32000, Math.Min(32000, v * vol * 32767))); }
                m.Position = 0; pito?.Dispose(); pito = new System.Media.SoundPlayer(m); pito.Play();
            }
            catch (Exception ex) { App.Log("avisos sonido", ex); }
        }

        // ---------- la ventana ----------
        const int AW = 560, AH = 470; public static Form Ventana; public static TextBox Caja; static bool saliendo; static System.Windows.Forms.Panel hoja; static string dicho = ""; static bool mal;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; dicho = ""; var f = VentanaHerr.Nueva("Avísame luego", AW, AH, Pinta, () => saliendo);
                Caja = new TextBox { Location = new Point(16, 80), Size = new Size(AW - 32 - 118, 28), BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Arial", 12) }; f.Controls.Add(Caja);
                Caja.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Apunta(); } }; f.Controls.Add(HBoton.Nuevo("AVÍSAME", AW - 126, 79, 110, 29, Apunta, 9.5)); int x = 16;
                foreach (var (t, m) in new[] { ("5 MIN", 5), ("10 MIN", 10), ("15 MIN", 15), ("30 MIN", 30), ("1 HORA", 60), ("2 HORAS", 120) }) { int mm = m; f.Controls.Add(HBoton.Nuevo(t, x, 140, 83, 28, () => { Di(Confirma(Poner(new Momento { Hora = Ahora.AddMinutes(mm), Texto = Cuando.Entender(Caja.Text, Ahora) == null ? Caja.Text.Trim() : "", Cuenta = true })), false); Caja.Text = ""; }, 8.5)); x += 89; }
                hoja = VentanaHerr.Zona(16, 200, AW - 32, AH - 216); hoja.Paint += PintaLista; hoja.MouseClick += (s, e) => { int i = (int)((e.Y / App.K - hoja.AutoScrollPosition.Y / App.K) / FILA); if (i >= 0 && i < Lista.Count && e.X > hoja.ClientSize.Width - 40 * App.K) Quitar(Lista[i]); };
                hoja.MouseMove += (s, e) => hoja.Cursor = e.X > hoja.ClientSize.Width - 40 * App.K && e.Y / App.K < Lista.Count * FILA ? Cursors.Hand : Cursors.Default; f.Controls.Add(hoja);
                f.Disposed += (s, e) => { if (Ventana == f) { Ventana = null; hoja = null; } }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); if (Lista.Count > 0) Encender(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Caja.Focus();
        }
        static void Apunta() { var a = Poner(Caja.Text); if (a == null) { Di(Caja.Text.Trim() == "" ? "Escribe cuándo y qué." : "No sé cuándo. Prueba «en 20 min» o «a las 18:30».", true); return; } Caja.Text = ""; Di(Confirma(a), false); }
        static void Di(string t, bool m) { dicho = t; mal = m; Ventana?.Invalidate(); }
        const int FILA = 42;
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed || hoja == null) return; hoja.AutoScrollMinSize = new Size(0, (int)(Lista.Count * FILA * App.K)); hoja.Invalidate(); }
        static void Pinta(Graphics g)
        {
            using (var fp = G.FntP("Arial", 9)) using (var fp0 = G.FntP("Arial", 8)) using (var fb = G.FntP("Arial", 9, FontStyle.Bold)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var bl = new SolidBrush(mal ? Color.FromArgb(255, 150, 130) : Color.FromArgb(130, 230, 150))) using (var ac = new SolidBrush(Tema.TC(255)))
            { g.DrawString("Cuándo y qué, como lo dirías: «pizza en 12 min», «a las 18:30 llamar», «cada día a las 17 diarias»", fp0, gr, 14, 58); g.DrawString(dicho, fb, bl, 14, 117); g.DrawString(Lista.Count == 0 ? "No tienes nada apuntado." : "Apuntado:", fb, ac, 14, 180); }
        }
        static void PintaLista(object s, PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics; g.TranslateTransform(0, hoja.AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float w = hoja.ClientSize.Width / App.K; var ya = Ahora; int y = 0;
                using (var ft = G.FntP("Arial", 11, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var fr = G.FntP("Consolas", 14, FontStyle.Bold)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ac = new SolidBrush(Tema.TC(255))) using (var ba = new SolidBrush(Tema.TC(55))) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (var de = new StringFormat { Alignment = StringAlignment.Far })
                    foreach (var a in Lista)
                    {
                        double todo = Math.Max(1, (a.Cuando - new DateTime(a.Desde)).TotalSeconds), va = Math.Max(0, Math.Min(1, 1 - (a.Cuando - ya).TotalSeconds / todo)); if (a.Cuenta) g.FillRectangle(ba, 0, y + FILA - 5, (float)(w * va), 2);
                        g.DrawString(a.Texto == "" ? "Temporizador" : a.Texto, ft, Brushes.White, new RectangleF(4, y + 3, w - 170, 20), sf); g.DrawString(a.Repite == "dia" ? "cada día a las " + a.Cuando.ToString("HH:mm") : (a.Repite == "sem" ? "cada semana, " : "") + Cuando.EnCristiano(a.Cuando, ya), fp, gr, 4, y + 21);
                        g.DrawString(Cuando.Falta(a.Cuando - ya), fr, ac, new RectangleF(w - 180, y + 7, 140, 26), de); g.DrawString("✕", ft, gr, w - 28, y + 9); y += FILA;
                    }
            }
            catch (Exception ex) { App.Log("avisos lista", ex); }
        }
        public static void CerrarTodo() { reloj?.Stop(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
