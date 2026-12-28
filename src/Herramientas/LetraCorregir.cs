// CORREGIR LA LETRA A MANO (28/12/2026, idea nuestra que el usuario dio por buena; botón CORREGIR de la LETRA ENTERA): clic en una frase, se escribe encima e Intro la guarda.
//   - Las palabras que no cambian conservan su segundo; las nuevas se reparten entre las que tienen al lado (Cambiar). Si la frase iba a ojo, sigue a ojo.
//   - La misma frase repetida (el estribillo) se cambia en todas partes. Vacía = se quita esa. DESHACER vuelve atrás, una a una.
//   - Guardada.Corregida: si luego el PC vuelve a escuchar la canción, parte de lo corregido y no de lo que oyó.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Letra
    {
        static bool corrige; static TextBox caja; static int cajaI = -1; static string cajaDe = ""; static Cancion cajaC; static Guardada cajaG; static readonly List<(string clave, string lrc)> atras = new List<(string, string)>(); static Button eCorr, eDes;
        public static bool Corrigiendo => corrige; public static TextBox PruebaCaja => caja;

        /// la misma frase con otro texto: cada palabra que sigue estando se queda en su segundo y las demás se reparten
        public static Linea Cambiar(Linea x, string nuevo)
        {
            nuevo = Regex.Replace(Regex.Replace(nuevo ?? "", @"[<>\[\]]", " "), @"\s+", " ").Trim(); var r = new Linea { T = x.T, Fin = x.Fin, Texto = nuevo, DeVerdad = x.DeVerdad }; if (!x.DeVerdad || nuevo == "") { r.Fin = 0; r.Pals.Clear(); r.DeVerdad = false; return r; }
            var va = Regex.Matches(x.Texto, @"\S+").Cast<Match>().Select(m => Pedido.Plano(m.Value)).ToArray(); var ta = PorPalabras(x); var nu = Regex.Matches(nuevo, @"\S+").Cast<Match>().ToList(); var vb = nu.Select(m => Pedido.Plano(m.Value)).ToArray(); int n = va.Length, k = vb.Length; var t = Enumerable.Repeat(-1.0, k).ToArray();
            if (n == k) t = ta.ToArray();   // solo se han cambiado palabras por otras: cada una en el sitio de la de antes
            else
            {
                var d = new int[n + 1, k + 1]; for (int i = n - 1; i >= 0; i--) for (int j = k - 1; j >= 0; j--) d[i, j] = va[i] == vb[j] ? d[i + 1, j + 1] + 1 : Math.Max(d[i + 1, j], d[i, j + 1]);
                for (int i = 0, j = 0; i < n && j < k;) if (va[i] == vb[j]) t[j++] = ta[i++]; else if (d[i + 1, j] >= d[i, j + 1]) i++; else j++;
                t[0] = x.T;
            }
            double fin = x.Fin > ta[n - 1] ? x.Fin : ta[n - 1] + 0.4;
            for (int i = 0; i < k;) { int j = i + 1; while (j < k && t[j] < 0) j++; double a = t[i], b = j < k ? t[j] : fin, su = 0; for (int q = i; q < j; q++) su += Peso_(vb[q]); double lleva = 0; for (int q = i; q < j; q++) { t[q] = a + (b - a) * lleva / su; lleva += Peso_(vb[q]); } i = j; }
            for (int i = 0; i < k; i++) r.Pals.Add((t[i], i == 0 ? 0 : nu[i].Index)); r.Fin = fin; return r;
        }

        static void PonerCorregir(bool si)
        {
            if (si && (lineas.Count == 0 || guardada == null)) { Dice_("Pon antes una canción con letra."); return; } if (!si) GuardarCaja(); corrige = si; if (si) Dice_("Haz clic en la frase que esté mal, escríbela bien y pulsa INTRO."); else diceE = ""; RefrescarEntera();
        }
        static void PonBotonesCorregir()
        {
            if (eCorr == null || eCorr.IsDisposed) return; if (corrige && (Marcando || lineas.Count == 0)) { QuitarCaja(); corrige = false; } eCorr.Visible = !Marcando; eCorr.Text = corrige ? "YA ESTÁ" : "CORREGIR"; HBoton.Marcar(eCorr, corrige, lineas.Count == 0);
            bool hay = corrige && atras.Any(x => x.clave == clave); eDes.Visible = corrige; eCopiar.Visible = !corrige; HBoton.Marcar(eDes, false, !hay);
        }
        static int FraseEn(int y) { y -= listaE.AutoScrollPosition.Y; for (int i = 0; i < altosE.Count; i++) { if (y < altosE[i]) return i; y -= altosE[i]; } return -1; }
        static void Escribir_(int i)
        {
            GuardarCaja(); if (i < 0 || i >= lineas.Count || guardada == null) return; MedirE(); cajaI = i; cajaDe = clave; cajaC = actual; cajaG = guardada; int y = altosE.Take(i).Sum() + listaE.AutoScrollPosition.Y;
            caja = new TextBox { BorderStyle = BorderStyle.FixedSingle, BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, Font = G.Fnt("Segoe UI", 12, FontStyle.Bold), Text = lineas[i].Texto, MaxLength = 300, Location = new Point(G.Z(8), y), Width = listaE.ClientSize.Width - G.Z(18), AccessibleName = "la frase" };
            caja.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; GuardarCaja(); } else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = e.Handled = true; QuitarCaja(); Dice_("Sin cambios."); } else if (e.KeyCode == Keys.F2) { e.SuppressKeyPress = true; IrA(Math.Max(0, lineas[cajaI].T - 0.4)); } };
            Entera.Tag = "escribiendo"; listaE.Controls.Add(caja); caja.BringToFront(); caja.Focus(); caja.SelectionStart = caja.Text.Length; Dice_("INTRO la guarda · ESC la deja como estaba · F2 la vuelve a oír · vacía la quita");
        }
        static void QuitarCaja() { var c = caja; caja = null; cajaI = -1; if (c != null && Entera != null) Entera.Tag = null; if (c != null && !c.IsDisposed) c.Dispose(); listaE?.Invalidate(); }
        /// guarda lo escrito en la canción de la que era, aunque ya suene otra
        static void GuardarCaja()
        {
            if (caja == null) return; var nuevo = caja.Text; int i = cajaI; var g0 = cajaG; var c = cajaC; var k = cajaDe; QuitarCaja(); if (k == clave && !ReferenceEquals(g0, guardada)) g0 = guardada; if (g0 == null || c == null) return;
            var l = Leer(g0.Lrc); if (i < 0 || i >= l.Count) return; var viejo = l[i].Texto; var bien = Cambiar(l[i], nuevo).Texto; if (bien == viejo) { if (k == clave) Dice_("Sin cambios."); return; }
            int veces = 0; if (bien == "") l.RemoveAt(i); else for (int j = 0; j < l.Count; j++) if (j == i || l[j].Texto == viejo) { l[j] = Cambiar(l[j], bien); veces++; }
            if (!l.Any(x => x.Texto != "")) { Dice_("Es la única que queda: no la quito."); return; }
            atras.Add((k, g0.Lrc)); if (atras.Count > 60) atras.RemoveAt(0); Corregida(c, g0, ALrc(l), k); if (k == clave) Dice_(bien == "" ? "Quitada." : veces > 1 ? "Guardada. Salía " + veces + " veces: cambiada en todas." : "Guardada.");
        }
        static void Corregida(Cancion c, Guardada g0, string lrc, string k)
        {
            var g = new Guardada { Lrc = lrc, Ajuste = g0.Ajuste, Estilo = g0.Estilo, Elegida = true, Oida = g0.Oida, Antes = g0.Antes, AjusteAntes = g0.AjusteAntes, Corregida = true, Texto = string.Join("\n", Leer(lrc).Where(x => x.Texto != "").Select(x => x.Texto)) }; Guardar(c, g); if (k != clave) return;
            int m = manoE, y = listaE != null ? -listaE.AutoScrollPosition.Y : 0; trad = new Dictionary<string, string>(); Ponla(g); MedirE(); listaE.AutoScrollPosition = new Point(0, y); manoE = App.Ahora | 1; if (App.Aj.LetTraducir) _ = TraducirTodo();
        }
        static void Deshacer()
        {
            QuitarCaja(); int i = atras.FindLastIndex(x => x.clave == clave); if (i < 0 || guardada == null) return; var l = atras[i].lrc; atras.RemoveAt(i); Corregida(actual, guardada, l, clave); Dice_("Como estaba.");
        }
    }
}
