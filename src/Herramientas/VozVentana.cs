// =====================================================================
//  COMANDOS DE VOZ: la ventana ("c0mandos de v0z": escuchar, la tecla, la palabra mágica y qué se puede decir)
//  y el avisito junto al reloj ("te escucho…" / lo que ha entendido). El motor está en Nucleo\Voz.cs.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class VozVentana
    {
        public const int VW = 600, VH = 790;
        const int YM = 244;                // dónde empieza la sección MICRÓFONO
        const int YL = 376;                // dónde empieza QUÉ PUEDES DECIR
        public static Form Ventana;
        static Button bEscuchar, bTecla, bMagica, bProbar, bPrivacidad, bSonido;
        static ComboBox cMicro;
        static Timer medidor;
        static float picoVisto;
        public static bool Probando { get; private set; }
        const string PorDefecto = "El micro de Windows (el que tengas por defecto)";
        static Point? arrastre;
        static bool saliendo;

        public static void Mostrar()
        {
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Refrescar(); return; }
            saliendo = false;
            Tema.Recolorear();
            var f = new Form
            {
                Text = "c00lgui voz", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(VW, VH)
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", VW - 40, 10, 28, 28, () => Ventana.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            bEscuchar = HBoton.Nuevo("ESCUCHAR AHORA", 16, 100, 210, 36, Voz.Escuchar, 9.5);
            bTecla = HBoton.Nuevo("TECLA " + Voz.Tecla, 16, 144, 210, 36, () =>
            {
                App.Aj.VozTecla = !App.Aj.VozTecla; App.Aj.Guardar();
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_PRUEBA"))) Voz.PonerTecla(App.Aj.VozTecla);
                Refrescar();
            });
            bMagica = HBoton.Nuevo("PALABRA MÁGICA", 16, 188, 210, 36, () => { App.Aj.VozMagica = !App.Aj.VozMagica; App.Aj.Guardar(); Voz.Siempre(App.Aj.VozMagica); Refrescar(); });
            // MICRÓFONO
            cMicro = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Tema.F, ForeColor = Color.White,
                Font = G.Fnt("Arial", 9.5), Location = new Point(16, YM + 24), Size = new Size(340, 26)
            };
            LlenarMicros();
            cMicro.DropDown += (s, e) => LlenarMicros();
            cMicro.SelectionChangeCommitted += (s, e) =>
            {
                picoVisto = 0; int i = cMicro.SelectedIndex - 1; MiMicro.Poner(i < 0 || i >= enLista.Count ? "" : enLista[i]); Refrescar();
            };
            bProbar = HBoton.Nuevo("PROBAR MICRO", 366, YM + 22, 218, 30, () => Probar(!Probando), 9);
            bPrivacidad = HBoton.Nuevo("PERMISO DEL MICRO (WINDOWS)", 16, YM + 92, 260, 30, () => AbrirWindows("ms-settings:privacy-microphone"), 8.5);
            bSonido = HBoton.Nuevo("SONIDO DE WINDOWS", 284, YM + 92, 190, 30, () => AbrirWindows("ms-settings:sound"), 8.5);
            var tt = new ToolTip();
            tt.SetToolTip(cMicro, "Con qué micrófono te escucha c00lgui");
            tt.SetToolTip(bProbar, "Enciende la barrita: habla y mira si se mueve");
            tt.SetToolTip(bPrivacidad, "Configuración > Privacidad > Micrófono: deja que lo usen las aplicaciones de escritorio");
            tt.SetToolTip(bSonido, "Configuración > Sonido: el micro por defecto y su volumen");
            f.Controls.AddRange(new Control[] { cerrar, bEscuchar, bTecla, bMagica, cMicro, bProbar, bPrivacidad, bSonido });
            medidor = new Timer { Interval = 60 };
            medidor.Tick += (s, e) =>
            {
                if (Ventana == null || Ventana.IsDisposed) { medidor.Stop(); return; }
                picoVisto = Math.Max(Micro.Nivel, picoVisto * 0.85f);
                Ventana.Invalidate(new Rectangle(0, G.Z(YM), Ventana.Width, G.Z(YL - YM - 8)));
            };
            medidor.Start();
            f.VisibleChanged += (s, e) => { if (!f.Visible) Probar(false); };
            f.Paint += (s, e) => { try { Pintar(e.Graphics); } catch (Exception ex) { App.Log("voz ventana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { Ventana.Left += e.X - arrastre.Value.X; Ventana.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Ventana.Hide(); };
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Ventana.Hide(); } };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
            Action cambio = () => { try { if (Ventana != null && !Ventana.IsDisposed) Ventana.BeginInvoke((Action)Refrescar); } catch { } };
            Voz.Cambio += cambio; Action otro = LlenarMicros; MiMicro.Cambio += otro;
            f.Disposed += (s, e) => { Voz.Cambio -= cambio; MiMicro.Cambio -= otro; };
            G.Escalar(f);
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int x = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(x, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else { var wa = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2); }
            Ventana = f;
            Herramientas.Registrar(f);
            Refrescar();
            f.Show();
        }

        public static void CerrarTodo()
        {
            Probar(false);
            try { medidor?.Stop(); } catch { }
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }
        static List<string> enLista = new List<string>();
        static void LlenarMicros()
        {
            var l = MiMicro.Lista(); enLista = l.Select(m => m.id).ToList();
            cMicro.BeginUpdate();
            cMicro.Items.Clear();
            cMicro.Items.Add(PorDefecto);
            foreach (var m in l) cMicro.Items.Add(m.nombre);
            int i = enLista.IndexOf(MiMicro.Vale()) + 1;
            cMicro.SelectedIndex = Math.Max(0, i);
            cMicro.EndUpdate();
        }
        /// PROBAR MICRO: la barrita se mueve con lo que llega (el micro solo está abierto mientras)
        public static void Probar(bool si)
        {
            if (si == Probando) return;
            if (si && !Micro.Usar("ventana", true)) { Probando = false; Refrescar(); return; }
            if (!si) Micro.Usar("ventana", false);
            Probando = si; picoVisto = 0;
            Refrescar();
        }
        static void AbrirWindows(string que)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(que) { UseShellExecute = true }); }
            catch (Exception ex) { App.Log("voz abrir " + que, ex); }
        }

        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return;
            HBoton.Marcar(bEscuchar, Voz.Escuchando);
            bEscuchar.Text = Voz.Escuchando ? "TE ESCUCHO…" : "ESCUCHAR AHORA";
            HBoton.Marcar(bTecla, App.Aj.VozTecla);
            bTecla.Text = (App.Aj.VozTecla ? "✔ " : "") + "TECLA " + Voz.Tecla;
            HBoton.Marcar(bMagica, App.Aj.VozMagica);
            bMagica.Text = (App.Aj.VozMagica ? "✔ " : "") + "PALABRA MÁGICA";
            HBoton.Marcar(bProbar, Probando);
            bProbar.Text = Probando ? "■ PARAR LA PRUEBA" : "PROBAR MICRO";
            HBoton.Marcar(bPrivacidad, false); HBoton.Marcar(bSonido, false);
            Ventana.Invalidate();
        }

        static void Pintar(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, VW, VH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, VW - 2, VH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, VW - 12, 46); g.DrawLine(pen, 12, 236, VW - 12, 236); g.DrawLine(pen, 12, YL - 8, VW - 12, YL - 8); g.DrawLine(pen, 12, VH - 74, VW - 12, VH - 74); }
            var nombre = "Comandos de voz";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, VW - 230);
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fe = G.FntP("Arial", 9, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8))
            using (var fpp = G.FntP("Arial", 7.5f)) using (var fg = G.FntP("Arial", 8.5f, FontStyle.Bold))
            using (var gris = new SolidBrush(Color.FromArgb(150, 150, 150))) using (var claro = new SolidBrush(Color.FromArgb(225, 225, 225)))
            using (var verde = new SolidBrush(Color.FromArgb(70, 220, 110))) using (var rojo = new SolidBrush(Color.FromArgb(255, 100, 100)))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                // cómo está
                string estado; Brush ce;
                if (Voz.Reconocedor() == null) { estado = "Windows no tiene el reconocimiento de voz en español. Configuración > Hora e idioma > Voz."; ce = rojo; }
                else if (Voz.Problema != "") { estado = Voz.Problema; ce = rojo; }
                else if (Voz.Escuchando) { estado = "Te escucho… di una orden."; ce = verde; }
                else { estado = App.Aj.VozTecla ? $"Listo: pulsa {Voz.Tecla} en cualquier sitio (también jugando), espera el «te escucho» y habla." : "Listo: pulsa ESCUCHAR AHORA y habla."; ce = claro; }
                g.DrawString(estado, fe, ce, new RectangleF(16, 54, VW - 32, 34), sf);
                if (Voz.Ultimo != "") g.DrawString("Lo último que entendí: «" + Voz.Ultimo + "»", fpp, gris, 16, 84);
                // los botones
                g.DrawString("Escucha una orden ahora mismo.", fp, gris, 236, 111);
                g.DrawString("Pulsas la tecla, hablas y listo. No escucha nada más.", fp, gris, 236, 155);
                g.DrawString("Escucha siempre, pero solo hace caso si empiezas", fp, gris, 236, 191);
                g.DrawString("con «" + Voz.MagicaCorta + "…». Ej.: «" + Voz.MagicaCorta + ", abre YouTube».", fp, gris, 236, 205);
                // el micrófono
                g.DrawString("MICRÓFONO", fe, br, 16, YM);
                bool midiendo = Probando || Voz.Escuchando;
                var rb = new RectangleF(16, YM + 58, 340, 16);
                using (var fondoBarra = new SolidBrush(Color.FromArgb(25, 25, 25))) g.FillRectangle(fondoBarra, rb);
                if (midiendo && picoVisto > 0) g.FillRectangle(picoVisto > 0.9f ? rojo : br, rb.X, rb.Y, rb.Width * picoVisto, rb.Height);
                using (var pen = new Pen(Tema.TC(90), 1)) g.DrawRectangle(pen, rb.X, rb.Y, rb.Width, rb.Height);
                string ayudaMic; Brush cm;
                if (!midiendo) { ayudaMic = "Pulsa PROBAR MICRO y habla: la barra se tiene que mover."; cm = gris; }
                else if (Micro.Problema != "") { ayudaMic = Micro.Problema; cm = rojo; }
                else if (Micro.Mudo) { ayudaMic = "No llega sonido: Windows no deja usar el micro o está silenciado. Mira PERMISO DEL MICRO."; cm = rojo; }
                else if (picoVisto > 0.9f) { ayudaMic = "¡Muy alto! Baja el volumen del micro en SONIDO DE WINDOWS."; cm = rojo; }
                else if (picoVisto > 0.06f) { ayudaMic = "¡Te oigo! Así está bien."; cm = verde; }
                else { ayudaMic = "Habla… (si la barra casi no se mueve, sube el volumen del micro)"; cm = claro; }
                g.DrawString(ayudaMic, fp, cm, new RectangleF(366, YM + 56, VW - 382, 34), sf);
                // qué se puede decir
                g.DrawString("QUÉ PUEDES DECIR", fe, br, 16, YL);
                var grupos = Voz.Ordenes().Where(o => o.EnLista && o.Ejemplo != null).GroupBy(o => o.Grupo).ToList();
                float[] colY = { YL + 22, YL + 22 }; float colW = (VW - 48) / 2f;
                int c = 0;
                List<string> Ejem(IGrouping<string, Voz.Orden> q, int n) { var l = q.Select(o => "«" + o.Ejemplo + "»").ToList(); return l.Count <= n ? l : l.Take(n).ToList(); }
                // que quepa encima del pie: si no, menos ejemplos de los grupos largos
                int tope = 99; for (; tope > 2; tope--) { var al = new float[2]; foreach (var q in grupos) { int k = al[0] <= al[1] ? 0 : 1; al[k] += 26 + 15 * (Ejem(q, tope).Count + (q.Key == "Botones del panel" || q.Key == "Skins" || q.Key == "YouTube" ? 1 : 0)); } if (al.Max() <= VH - 74 - YL - 22) break; }
                foreach (var gr in grupos)
                {
                    var ejemplos = Ejem(gr, tope);
                    if (gr.Key == "Botones del panel") ejemplos.Add("(«abre» + el nombre de cualquier botón)");
                    if (gr.Key == "Skins") ejemplos.Add("(«cambia a» + el nombre de la skin)");
                    if (gr.Key == "YouTube") ejemplos.Add("(abre el Browser integrado con la búsqueda)");
                    float alto = 18 + ejemplos.Count * 15 + 8;
                    c = colY[0] <= colY[1] ? 0 : 1;
                    float x = 16 + c * (colW + 16), y = colY[c];
                    g.DrawString(gr.Key.ToUpperInvariant(), fg, claro, x, y);
                    y += 18;
                    foreach (var e in ejemplos) { g.DrawString(e, fp, e.StartsWith("(") ? os : gris, new RectangleF(x + 6, y, colW - 6, 15), sf); y += 15; }
                    colY[c] += alto;
                }
                float yy = VH - 66;
                foreach (var t in new[]
                {
                    "· Todo pasa en tu PC: tu voz no sale a internet.",
                    "· Habla normal, sin gritar. Si no te entiende, acércate al micro o dilo más despacio.",
                    "· El micro solo se abre mientras escucha una orden o pruebas el micro (o siempre, con la palabra mágica).",
                }) { g.DrawString(t, fpp, gris, new RectangleF(16, yy, VW - 32, 20), sf); yy += 18; }
            }
        }
    }

    // ===== el avisito junto al reloj: "🎤 te escucho…" y lo que ha entendido =====
    public static class VozAviso
    {
        public const int AW = 380, AH = 62;
        static Form f;
        static Timer reloj;
        static string texto = "";
        static bool mal, escuchando;
        static int hasta, t0;
        public static string Texto => texto;
        public static bool Visible => f != null && !f.IsDisposed && f.Visible;

        class Ventanita : Form
        {
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams
            {
                get { var cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x8; return cp; }   // sin barra de tareas, sin quitar el foco, encima
            }
        }

        static void Crear()
        {
            if (f != null && !f.IsDisposed) return;
            f = new Ventanita { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, BackColor = Tema.F, TopMost = true, ClientSize = new Size(G.Z(AW), G.Z(AH)) };
            G.DobleBuffer(f);
            f.Paint += (s, e) => { try { Pintar(e.Graphics); } catch (Exception ex) { App.Log("voz aviso", ex); } };
            f.Click += (s, e) => f.Hide();
            reloj = new Timer { Interval = 50 };
            reloj.Tick += (s, e) =>
            {
                if (f == null || f.IsDisposed) { reloj.Stop(); return; }
                if (escuchando && !Voz.Escuchando) escuchando = false;
                if (!escuchando && App.Ahora - hasta > 0) { f.Hide(); reloj.Stop(); return; }
                f.Invalidate();
            };
        }
        static void Enseñar()
        {
            Crear();
            var wa = Pantallas.Avisos().WorkingArea;
            f.Location = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_VOZ_PRUEBA"))
                ? new Point(wa.Right - f.Width - G.Z(16), wa.Bottom - f.Height - G.Z(16)) : new Point(-5000, 300);
            if (!f.Visible) f.Show();
            f.Invalidate();
            reloj.Start();
        }
        public static void Escucho() { texto = "Te escucho…"; mal = false; escuchando = true; t0 = App.Ahora; hasta = App.Ahora + 8000; Enseñar(); }
        public static void Poner(string t, bool esMal)
        {
            texto = t; mal = esMal; escuchando = false;
            hasta = App.Ahora + (esMal ? 4500 : 2500);
            Enseñar();
        }
        public static void CerrarTodo() { try { reloj?.Stop(); f?.Dispose(); } catch { } f = null; }

        static void Pintar(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var acento = Tema.TC(255);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, AW - 2, AH - 2);
            // el micro: late mientras escucha
            float r = 18;
            if (escuchando) r += 4 * (float)Math.Abs(Math.Sin((App.Ahora - t0) / 180.0));
            using (var b = new SolidBrush(escuchando ? acento : mal ? Color.FromArgb(120, 40, 40) : Tema.TC(90))) g.FillEllipse(b, 31 - r, 31 - r, r * 2, r * 2);
            using (var fi = G.FntP("Segoe UI Emoji", 12)) using (var bl = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("🎤", fi, bl, new RectangleF(11, 11, 40, 40), sf);
            using (var ft = G.FntP("Arial", 9.5f, FontStyle.Bold)) using (var fp = G.FntP("Arial", 7.5f))
            using (var claro = new SolidBrush(mal ? Color.FromArgb(255, 120, 120) : escuchando ? Color.White : Color.FromArgb(90, 230, 120)))
            using (var gris = new SolidBrush(Color.FromArgb(150, 150, 150)))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(texto, ft, claro, new RectangleF(60, escuchando ? 12 : 10, AW - 70, escuchando ? 18 : 42), sf);
                if (escuchando) g.DrawString("di una orden… («qué puedo decir» si no sabes)", fp, gris, new RectangleF(60, 33, AW - 70, 16), sf);
            }
        }
    }
}
