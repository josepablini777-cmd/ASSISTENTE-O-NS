// =====================================================================
//  MÚSICA: favoritas, listas, «sonar después», ordenar, apagar sola y las teclas de música del teclado (27/12/2026, el usuario pidió refinarla).
//  Las listas salen en la columna de CARPETAS como carpetas de mentira: su Ruta no es una ruta (FAV, NUEVAS, COLA o LISTA + nombre) y Filtrar las rellena con DeLista. No copian ni mueven archivos: solo apuntan rutas (musica_listas.json).
//  Todo lo de una canción está en su clic derecho; lo de la ventana, en el botón MÁS.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Musica
    {
        public class Listas { public List<string> Fav = new List<string>(); public Dictionary<string, List<string>> L = new Dictionary<string, List<string>>(); public string Orden = ""; }
        const string FAV = "\u2665", NUEVAS = "\u2605", COLA = "\u2026", LISTA = "\u2630"; static Listas listas; internal static Listas Li => listas ??= Almacen.Leer<Listas>("musica_listas.json"); static void GuardaLi() => Almacen.Guardar("musica_listas.json", Li);
        internal static bool DeMentira(string r) => r == FAV || r == NUEVAS || r == COLA || r != null && r.StartsWith(LISTA) && Li.L.ContainsKey(r.Substring(1));
        /// la carpeta de verdad donde cae lo que se baje
        static string DirSel => Sel == "" || DeMentira(Sel) ? CarpetaMusica() : Sel;
        static IEnumerable<Cancion> Son(IEnumerable<string> rutas) { var d = new Dictionary<string, Cancion>(StringComparer.OrdinalIgnoreCase); foreach (var c in Todas) d[c.Ruta] = c; return rutas.Where(d.ContainsKey).Select(r => d[r]); }
        static IEnumerable<Cancion> DeLista(string r) => r == FAV ? Son(Li.Fav) : r == NUEVAS ? Todas.OrderByDescending(c => c.Ticks).Take(50) : r == COLA ? Cola == null ? Enumerable.Empty<Cancion>() : Orden.Skip(Pos + 1).Take(100).Select(i => Cola[i]) : Son(Li.L[r.Substring(1)]);
        /// las que van encima de las carpetas. Solo salen las que tienen algo: quien no las use, ve lo de siempre
        static List<Carpeta> LasListas()
        {
            var l = new List<Carpeta>(); void M(string r, string n) { int k = DeLista(r).Count(); if (k > 0 || r.StartsWith(LISTA)) l.Add(new Carpeta { Ruta = r, Nombre = n, Nivel = 0, N = k }); } M(FAV, "♥ FAVORITAS"); if (Todas.Count > 50) M(NUEVAS, "★ LAS ÚLTIMAS"); foreach (var n in Li.L.Keys.OrderBy(x => x)) M(LISTA + n, "☰ " + n); if (Cola != null && Cola.Count > 1) M(COLA, "▶ A CONTINUACIÓN"); return l;
        }
        static void RehacerListas() { if (Todas == null || Carpetas == null) return; var reales = Carpetas.Where(c => !(c.Ruta == FAV || c.Ruta == NUEVAS || c.Ruta == COLA || c.Ruta.StartsWith(LISTA))).ToList(); reales.InsertRange(Math.Min(1, reales.Count), LasListas()); Carpetas = reales; if (!Directory.Exists(Sel) && !DeMentira(Sel)) Sel = Raiz; RefrescarCarpetas(); Filtrar(); }
        static string cuantas = "";
        /// cada segundo, con la ventana a la vista: si la lista de «a continuación» ha cambiado, se pone al día
        static void MirarCola() { if (!Vivo || !v.Visible || modoYt) return; var h = (Cola?.Count ?? 0) + "/" + Pos + "/" + (Orden != null && Pos + 1 < Orden.Count ? Orden[Pos + 1] : -1); if (h == cuantas) return; bool habia = Carpetas != null && Carpetas.Any(c => c.Ruta == COLA), hay = Cola != null && Pos + 1 < Cola.Count; cuantas = h; if (habia != hay || Sel == COLA) RehacerListas(); }

        // ---- favoritas y listas ----
        internal static bool EsFav(Cancion c) => c != null && Li.Fav.Contains(c.Ruta);
        internal static void Fav(Cancion c) { if (c == null) return; if (!Li.Fav.Remove(c.Ruta)) Li.Fav.Insert(0, c.Ruta); GuardaLi(); RehacerListas(); PonerCorazon(); lista?.Invalidate(); }
        internal static void MeterEn(string n, Cancion c) { if (!Li.L.TryGetValue(n, out var l)) l = Li.L[n] = new List<string>(); if (c != null && !l.Contains(c.Ruta)) l.Add(c.Ruta); GuardaLi(); RehacerListas(); if (c != null) MostrarAviso("Puesta en «" + n + "»."); }
        internal static void QuitarDe(string n, Cancion c) { if (Li.L.TryGetValue(n, out var l)) { l.Remove(c.Ruta); GuardaLi(); RehacerListas(); } }
        internal static void BorrarLista(string n) { Li.L.Remove(n); if (Sel == LISTA + n) Sel = Raiz; GuardaLi(); RehacerListas(); }
        static void NuevaLista(Cancion c) { var n = Preguntar_("¿Cómo se llama la lista?", ""); if (n == "") return; if (Li.L.ContainsKey(n)) { MostrarAviso("Ya hay una lista con ese nombre."); if (c == null) return; } MeterEn(n, c); }
        static string Preguntar_(string que, string era)
        {
            using (var f = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false, BackColor = Tema.F, ClientSize = new Size(360, 116), KeyPreview = true, TopMost = v != null && v.TopMost })
            {
                var t = new TextBox { Location = new Point(16, 42), Size = new Size(328, 24), MaxLength = 40, Text = era, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 11), BorderStyle = BorderStyle.FixedSingle }; string r = ""; void Vale() { r = Regex.Replace(t.Text, @"\s+", " ").Trim(); f.Close(); } f.Controls.Add(VentanaHerr.Texto(que, 14, 12, 330, 22, 11, Color.White, FontStyle.Bold)); f.Controls.Add(t); f.Controls.Add(HBoton.Nuevo("VALE", 234, 78, 110, 28, Vale, 9)); f.Controls.Add(HBoton.Nuevo("CANCELAR", 118, 78, 110, 28, () => f.Close(), 9)); f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Vale(); } else if (e.KeyCode == Keys.Escape) f.Close(); }; f.Paint += (s, e) => { using (var p = new Pen(Tema.TC(255), 2)) e.Graphics.DrawRectangle(p, 1, 1, f.ClientSize.Width - 2, f.ClientSize.Height - 2); }; G.Escalar(f); f.ShowDialog(v); return r;
            }
        }

        // ---- sonar después ----
        static readonly List<int> puestas = new List<int>();
        /// se cuela detrás de la que suena (y detrás de las que ya se han colado así)
        internal static void Despues(Cancion c)
        {
            if (Cola == null || Actual == null || Orden == null) { TocarLista(new List<Cancion> { c }, 0); return; } int en = Pos + 1; while (en < Orden.Count && puestas.Contains(Orden[en])) en++; Cola.Add(c); puestas.Add(Cola.Count - 1); Orden.Insert(en, Cola.Count - 1); Plan = null; SoltarPre(); AnaPedir(c, true); MostrarAviso(en == Pos + 1 ? "Suena después de esta." : "A la cola: suena dentro de " + (en - Pos) + "."); MirarCola();
        }

        // ---- ordenar ----
        static IEnumerable<Cancion> Ordenadas(IEnumerable<Cancion> l) { var cmp = StringComparer.CurrentCultureIgnoreCase; return DeMentira(Sel) && !Sel.StartsWith(LISTA) && Sel != FAV ? l : Li.Orden == "titulo" ? l.OrderBy(c => Bonito(c.Titulo), cmp) : Li.Orden == "artista" ? l.OrderBy(c => c.Artista == "").ThenBy(c => c.Artista, cmp).ThenBy(c => c.Titulo, cmp) : Li.Orden == "nuevas" ? l.OrderByDescending(c => c.Ticks) : l; }
        /// el título sin las coletillas de YouTube («#shorts», «(Official Video)»…). Solo para enseñarlo: por dentro sigue siendo el de siempre
        public static string Bonito(string t) { var r = Regex.Replace(t ?? "", @"\s*[\(\[]\s*(official|video|lyrics?|audio|letra|visuali[sz]er|hd|hq|4k|mv|m/v)[^\)\]]*[\)\]]|\s+#[^\s#]+", "", RegexOptions.IgnoreCase); r = Regex.Replace(r, @"[\s\-–|]+$", "").Trim(); return r.Length < 2 ? t : r; }

        // ---- apagarse sola ----
        static Timer dormir; static int duermeEn; internal static string Duerme = "";
        internal static void Dormir(int min) { if (dormir != null && mp != null) mp.Volume = Vol(Actual); dormir?.Dispose(); dormir = null; Duerme = ""; if (min <= 0) { MostrarAviso("La música ya no se apaga sola."); return; } duermeEn = App.Ahora + min * 60000; Duerme = "hasta las " + DateTime.Now.AddMinutes(min).ToString("HH:mm"); MostrarAviso("La música se apaga sola a las " + DateTime.Now.AddMinutes(min).ToString("HH:mm") + "."); dormir = new Timer { Interval = 500 }; dormir.Tick += (s, e) => { try { PasoDormir(); } catch (Exception ex) { App.Log("musica dormir", ex); } }; dormir.Start(); }
        /// los últimos 8 segundos va bajando (la tuya); luego se para y el volumen queda como estaba
        static void PasoDormir() { int q = unchecked(duermeEn - App.Ahora); if (q > 8000) return; if (q > 0) { if (sonando && mp != null) mp.Volume = Vol(Actual) * q / 8000.0; return; } dormir.Dispose(); dormir = null; Duerme = ""; if (Sonando) Pausa(); if (mp != null) mp.Volume = Vol(Actual); }

        // ---- teclas de música del teclado (⏯ ⏭ ⏮) para lo tuyo. YouTube Music ya las tiene. Se cogen solo mientras suena o recién pausada: así no se las quita a Spotify ----
        static readonly List<Teclas.Global> medios = new List<Teclas.Global>(); static int sonoHace;
        static void MirarMedios()
        {
            if (sonando) sonoHace = App.Ahora | 1; bool si = Teclas.DeVerdad && Actual != null && sonoHace != 0 && !ytSuena && unchecked(App.Ahora - sonoHace) < 600000; if (si == medios.Count > 0) return; foreach (var m in medios) m.Quitar(); medios.Clear(); if (!si) return;
            medios.Add(new Teclas.Global(0xC0A1, 0, Keys.MediaPlayPause, PlayPausa)); medios.Add(new Teclas.Global(0xC0A2, 0, Keys.MediaNextTrack, () => Siguiente(false))); medios.Add(new Teclas.Global(0xC0A3, 0, Keys.MediaPreviousTrack, Anterior));
        }

        // ---- menús ----
        static Button bMas, bCor; static Timer mira;
        static Control[] Extras()
        {
            bMas = HBoton.Nuevo("MÁS…", 758, 56, 126, 28, () => MenuMas().Show(bMas, new Point(0, bMas.Height)), 8); bCor = HBoton.Nuevo("♡", 664, 492, 32, 28, () => Fav(Actual), 11); bCor.Font = G.Fnt("Segoe UI Symbol", 11);
            lista.MouseUp += (s, e) => { if (e.Button != MouseButtons.Right) return; int i = lista.IndexFromPoint(e.Location); if (i < 0 || i >= lista.Items.Count || (int)lista.Items[i] < 0) return; lista.SelectedIndex = i; MenuCancion(Vista[(int)lista.Items[i]]).Show(lista, e.Location); };
            carps.MouseUp += (s, e) => { if (e.Button != MouseButtons.Right) return; int i = carps.IndexFromPoint(e.Location); if (i < 0 || i >= carps.Items.Count) return; var c = Carpetas[(int)carps.Items[i]]; carps.SelectedIndex = i; MenuCarpeta(c)?.Show(carps, e.Location); };
            mira?.Dispose(); mira = new Timer { Interval = 1000 }; mira.Tick += (s, e) => { try { MirarCola(); MirarMedios(); PonerCorazon(); } catch (Exception ex) { App.Log("musica listas", ex); } }; mira.Start(); return new Control[] { bMas, bCor };
        }
        static void PonerCorazon() { if (bCor == null || bCor.IsDisposed) return; var t = EsFav(Actual) ? "♥" : "♡"; if (bCor.Text != t) bCor.Text = t; bool si = Actual != null && !modoYt; if (bCor.Visible != si) bCor.Visible = si; }
        static ContextMenuStrip Menu_() => new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = true }; static void Pon_(ToolStripItemCollection m, string t, Action a, bool si = false) { var i = new ToolStripMenuItem(t.Replace("&", "&&")) { Checked = si }; i.Click += (s, e) => { try { a(); } catch (Exception ex) { App.Log("musica menu", ex); } }; m.Add(i); }
        internal static ContextMenuStrip MenuCancion(Cancion c)
        {
            var m = Menu_(); Pon_(m.Items, "Poner ahora", () => { int i = Vista.IndexOf(c); if (i >= 0) TocarLista(Vista, i); }); Pon_(m.Items, "Sonar después de esta", () => Despues(c)); m.Items.Add(new ToolStripSeparator()); Pon_(m.Items, EsFav(c) ? "Quitar de favoritas" : "♥ Favorita", () => Fav(c));
            var a = new ToolStripMenuItem("Meter en una lista"); foreach (var n in Li.L.Keys.OrderBy(x => x)) { var q = n; Pon_(a.DropDownItems, n, () => MeterEn(q, c), Li.L[n].Contains(c.Ruta)); } if (Li.L.Count > 0) a.DropDownItems.Add(new ToolStripSeparator()); Pon_(a.DropDownItems, "Lista nueva…", () => NuevaLista(c)); m.Items.Add(a); if (Sel.StartsWith(LISTA)) { var n = Sel.Substring(1); Pon_(m.Items, "Quitar de «" + n + "»", () => QuitarDe(n, c)); }
            m.Items.Add(new ToolStripSeparator()); Pon_(m.Items, "Enseñármela en su carpeta", () => { if (Lab.Prueba) return; Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + c.Ruta + "\"") { UseShellExecute = true }); }); return m;
        }
        static ContextMenuStrip MenuCarpeta(Carpeta c)
        {
            var m = Menu_(); Pon_(m.Items, "Poner entera", () => { if (Vista.Count > 0) TocarLista(Vista, Aj.MusAleatorio ? App.Rnd.Next(Vista.Count) : 0); }); if (c.Ruta.StartsWith(LISTA))
            {
                var n = c.Ruta.Substring(1); Pon_(m.Items, "Cambiarle el nombre…", () => { var x = Preguntar_("¿Cómo se llama ahora?", n); if (x == "" || x == n) return; if (Li.L.ContainsKey(x)) { MostrarAviso("Ya hay una lista con ese nombre."); return; } Li.L[x] = Li.L[n]; Li.L.Remove(n); Sel = LISTA + x; GuardaLi(); RehacerListas(); }); var b = new ToolStripMenuItem("Borrar la lista"); Pon_(b.DropDownItems, "Sí, bórrala (las canciones no se tocan)", () => BorrarLista(n)); m.Items.Add(b);
            }
            return m;
        }
        internal static ContextMenuStrip MenuMas()
        {
            var m = Menu_(); void O(string id, string n) => Pon_(m.Items, n, () => { Li.Orden = id; GuardaLi(); Filtrar(); }, Li.Orden == id); O("", "Ordenar por carpeta"); O("titulo", "Ordenar por título"); O("artista", "Ordenar por artista"); O("nuevas", "Las últimas primero"); m.Items.Add(new ToolStripSeparator()); Pon_(m.Items, "Lista nueva…", () => NuevaLista(null)); m.Items.Add(new ToolStripSeparator());
            var d = new ToolStripMenuItem(Duerme == "" ? "Apagar la música sola" : "Se apaga sola (" + Duerme + ")"); foreach (var k in new[] { 15, 30, 60, 90 }) { var q = k; Pon_(d.DropDownItems, "En " + k + " minutos", () => Dormir(q)); } if (Duerme != "") Pon_(d.DropDownItems, "No, que siga", () => Dormir(0)); m.Items.Add(d); m.Items.Add(new ToolStripSeparator()); Pon_(m.Items, "El disco que sale al cambiar de canción", Suena.Mostrar); Pon_(m.Items, "Letra flotante", Letra.Mostrar); Pon_(m.Items, "Lo que más escuchas", Escuchado.Mostrar); return m;
        }
    }
}
