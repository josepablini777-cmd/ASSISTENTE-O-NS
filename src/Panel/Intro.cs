// =====================================================================
//  INTROS: la capa negra que tapa el panel mientras dura una intro o una animación
//  (Intro-Overlay, $iTimer y Saltar-Intro de c00lgui).
//  - Avanza un "paso" cada 45 ms hasta 'total'; al acabar se quita, libera IRecursos y
//    ejecuta IDespues (si hay) o dice el texto final.
//  - Botón SALTAR ▶▶ abajo a la derecha: va directo al último paso y corta los sonidos.
//  - FUTURO.md, fase 0: la intro NO bloquea la ventana. Arrastrando sobre ella se mueve el panel;
//    un clic sin arrastrar llega a IClic (las intros que se saltan con un clic, como la de Guillotina).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        public System.Windows.Forms.Panel IOv;            // $script:iOv (null si no hay intro)
        public int IPaso, ITotal;                          // $script:iPaso / $script:iTotal
        public Action IDespues;                            // $script:iDespues: lo que pasa al acabar en vez de decir el final
        public Action IClic;                               // clic (sin arrastrar) sobre la intro
        public readonly List<IDisposable> IRecursos = new List<IDisposable>();   // se liberan al acabar
        public readonly List<System.Windows.Media.MediaPlayer> IReproductores = new List<System.Windows.Media.MediaPlayer>();   // se paran al SALTAR
        public bool IntroActiva => IOv != null;
        public bool IDelPanel;                             // intro del panel (logo, samurái): SALTAR no llama al gancho de la skin
        string iFinal; Action<Graphics, int, int, int> iPintar; Action<System.Windows.Forms.Panel, int> iTick;
        Timer iTimer;

        /// Intro-Overlay: pintar(g, W, H, paso) a tamaño base; alTick(ov, paso) en cada paso; final = lo que se dice al acabar.
        public void IntroOverlay(int total, Action<Graphics, int, int, int> pintar, Action<System.Windows.Forms.Panel, int> alTick, string final)
        {
            if (IOv != null) IntroQuitar(false);
            Transicion = true;
            var ov = new System.Windows.Forms.Panel { Location = Point.Empty, Size = ClientSize, BackColor = Color.Black };
            G.DobleBuffer(ov);
            iPintar = pintar; iTick = alTick; iFinal = final; IPaso = 0; ITotal = total; IDelPanel = false;
            ov.Paint += (s, e) =>
            {
                try { e.Graphics.ScaleTransform(App.K, App.K); iPintar?.Invoke(e.Graphics, (int)(ov.Width / App.K), (int)(ov.Height / App.K) - (Es.IntroEntera && !IDelPanel ? 0 : Es.Disp.Barra), IPaso); }
                catch (Exception ex) { App.Log("intro pintar", ex); }
            };
            // arrastrar la ventana durante la intro; un clic sin moverse es un clic en la intro
            Point d0 = Point.Empty, v0 = Point.Empty; bool abajo = false, movido = false;
            ov.MouseDown += (s, e) => { if (e.Button != MouseButtons.Left) return; abajo = true; movido = false; d0 = Cursor.Position; v0 = Location; };
            ov.MouseMove += (s, e) =>
            {
                if (!abajo) return;
                var c = Cursor.Position;
                if (!movido && Math.Abs(c.X - d0.X) + Math.Abs(c.Y - d0.Y) < 6) return;
                movido = true; Location = new Point(v0.X + c.X - d0.X, v0.Y + c.Y - d0.Y);
            };
            ov.MouseUp += (s, e) => { if (abajo && !movido) Seguro(() => IClic?.Invoke()); abajo = false; };

            var sk = new Button
            {
                Text = "SALTAR  ▶▶", FlatStyle = FlatStyle.Flat, Font = G.Fnt("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.White, BackColor = G.C(18, 18, 22), Cursor = Cursors.Hand, TabStop = false,
                Size = new Size((int)(100 * App.K), (int)(28 * App.K)), Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            sk.FlatAppearance.BorderColor = Color.White; sk.FlatAppearance.BorderSize = Math.Max(1, (int)(1.5 * App.K));
            sk.FlatAppearance.MouseOverBackColor = G.C(70, 70, 84); sk.FlatAppearance.MouseDownBackColor = G.C(120, 120, 140);
            sk.Location = new Point(ov.Width - sk.Width - (int)(12 * App.K), ov.Height - sk.Height - (int)(12 * App.K));
            sk.Click += (s, e) => SaltarIntro();
            ov.Controls.Add(sk);
            Controls.Add(ov); ov.BringToFront();
            IOv = ov;
            if (iTimer == null) { iTimer = new Timer { Interval = 45 }; iTimer.Tick += (s, e) => Seguro(IntroTick); }
            iTimer.Start();
        }

        void IntroTick()
        {
            if (IOv == null) { iTimer.Stop(); return; }
            IPaso++;
            if (IPaso >= ITotal) { IntroQuitar(true); return; }
            // si la ventana cambia de tamaño durante la intro, la intro la sigue
            if (IOv.Top == 0 && IOv.Size != ClientSize) IOv.Size = ClientSize;
            iTick?.Invoke(IOv, IPaso);
            IOv?.Invalidate();
        }

        /// quita la intro; con terminar = true ejecuta IDespues o dice el final (como al acabar el $iTimer)
        public void IntroQuitar(bool terminar)
        {
            iTimer?.Stop();
            if (IOv != null) { Controls.Remove(IOv); IOv.Dispose(); IOv = null; }
            foreach (var r in IRecursos) try { r?.Dispose(); } catch (Exception ex) { App.Log("intro recurso", ex); }
            IRecursos.Clear(); IReproductores.Clear(); IClic = null;
            iPintar = null; iTick = null;
            Transicion = false;
            if (!terminar) return;
            var d = IDespues; IDespues = null;
            if (d != null) Seguro(d); else if (!string.IsNullOrEmpty(iFinal)) Decir(iFinal, "abiertos");
        }

        /// Saltar-Intro: corta los sonidos de la intro y va directo al último paso
        public void SaltarIntro()
        {
            if (IOv == null) return;
            if (!IDelPanel) try { Es.AlSaltarIntro(); } catch (Exception ex) { App.Log("AlSaltarIntro", ex); }
            foreach (var r in IReproductores) try { r.Stop(); } catch (Exception ex) { App.Log("intro parar", ex); }
            if (IPaso < ITotal - 1) IPaso = ITotal - 1;
        }
    }
}
