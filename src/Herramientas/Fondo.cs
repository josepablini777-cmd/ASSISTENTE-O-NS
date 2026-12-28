// =====================================================================
//  FONDO ANIMADO ("c00lgui wallpap3r"): pon un GIF, una imagen o un vídeo de fondo de escritorio, detrás de los iconos,
//  como Wallpaper Engine. Esta es la ventana; lo que se pega al escritorio está en FondoEscritorio.cs.
//   - ELEGIR o arrastrar un archivo -> vista previa animada -> PONER DE FONDO.
//   - AJUSTE (cubrir / ajustar / estirar / centrar) y VELOCIDAD cambian el fondo puesto en el momento.
//   - PAUSAR SI NO SE VE: con un juego a pantalla completa o todo tapado de ventanas, el GIF se para (no gasta).
//   - Se recuerda: al abrir el programa (o al encender el PC, si arranca con Windows) vuelve a ponerse.
//   - Vídeos (MP4, WEBM...): con ffmpeg (FondoFuentes.cs, VideoFondo), sin sonido, como mucho a 30 cuadros por segundo.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class Fondo
    {
        public const int FW = 560, FH = 640;
        public static Form Ventana;
        static Label lArchivo;
        static Control previa;
        static Button bGo, bPausa;
        static readonly List<Button> bModo = new List<Button>(), bVel = new List<Button>();
        static readonly List<Control> miniaturas = new List<Control>();
        static FuenteFondo prev;         // lo que se ve en la vista previa (puede ser el mismo objeto que el fondo puesto)
        static int pVersion = -1; static readonly System.Diagnostics.Stopwatch pReloj = new System.Diagnostics.Stopwatch();
        static Timer tPrev;
        static string aviso = "";        // mensaje de abajo (errores, "los vídeos aún no"...)
        static Point? arrastre;
        static bool saliendo;
        static readonly Dictionary<string, Bitmap> minis = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        static readonly (string modo, string txt)[] Modos = { ("cubrir", "CUBRIR"), ("ajustar", "AJUSTAR"), ("estirar", "ESTIRAR"), ("centrar", "CENTRAR") };
        static readonly (int vel, string txt)[] Vels = { (50, "0.5x"), (100, "1x"), (200, "2x") };

        static bool enganchado;

        public static string RutaPrevia => prev?.Ruta;   // para las pruebas
        public static FuenteFondo Previa => prev;
        public static string Aviso => aviso;

        public static void Mostrar()
        {
            if (!enganchado) { Escritorio.Cambio += () => { if (Ventana != null && !Ventana.IsDisposed) Refrescar(); }; enganchado = true; }
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); tPrev?.Start(); PausarPrevia(false); Refrescar(); return; }
            saliendo = false;
            Tema.Recolorear();
            var f = new Form
            {
                Text = "c00lgui wallpap3r", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                ClientSize = new Size(FW, FH), AllowDrop = true
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", FW - 40, 10, 28, 28, () => Esconder(), 10); cerrar.ForeColor = Tema.TC(255);

            lArchivo = new Label
            {
                AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.F, ForeColor = Color.FromArgb(200, 200, 200),
                BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Consolas", 9), Location = new Point(84, 56), Size = new Size(Lab.Todo ? 200 : 316, 30), UseMnemonic = false
            };
            var bElegir = HBoton.Nuevo("ELEGIR...", 406, 56, 138, 30, Elegir);

            Button bBaila = null; bBaila = HBoton.Nuevo("♪ QUE BAILE", 290, 56, 110, 30, () => { var m = new ContextMenuStrip(); foreach (var (id, n) in FondoBaila.Estilos) { var i = id; m.Items.Add(n, FondoBaila.Dibujo(i), (s, e) => Seguro(() => Elegir(FondoBaila.Archivo(i)))); } m.ImageScalingSize = new Size(96, 54); m.Closed += (s, e) => m.BeginInvoke((Action)m.Dispose); m.Show(bBaila, new Point(0, bBaila.Height)); }, 9); bBaila.Visible = Lab.Todo;

            // vista previa (16:9) con el GIF moviéndose
            var pv = new PictureBox { BackColor = Color.Black, Location = new Point(16, 96), Size = new Size(528, 297), Cursor = Cursors.Hand };
            pv.Paint += (s, e) => { try { PintarPrevia(e.Graphics, pv.ClientSize); } catch (Exception ex) { App.Log("fondo previa", ex); } };
            pv.Click += (s, e) => Seguro(Elegir);
            previa = pv;

            bModo.Clear();
            int x = 84;
            foreach (var (modo, txt) in Modos) { var m = modo; bModo.Add(HBoton.Nuevo(txt, x, 404, 84, 28, () => PonerModo(m))); x += 90; }
            bVel.Clear();
            x = 84;
            foreach (var (vel, txt) in Vels) { var v = vel; bVel.Add(HBoton.Nuevo(txt, x, 440, 50, 28, () => PonerVel(v))); x += 56; }
            bPausa = HBoton.Nuevo("PAUSAR SI NO SE VE", 264, 440, 280, 28, CambiarPausa);

            bGo = HBoton.Nuevo("PONER DE FONDO", 16, 480, 528, 44, Go, 14);
            bGo.Font = G.Fnt("Arial Black", 14);

            // recientes: 6 miniaturas
            miniaturas.Clear();
            for (int i = 0; i < 6; i++)
            {
                int ii = i;
                var m = new PictureBox { BackColor = Color.FromArgb(12, 12, 12), Location = new Point(16 + i * 89, 552), Size = new Size(84, 47), Cursor = Cursors.Hand };
                m.Paint += (s, e) => { try { PintarMini(e.Graphics, ii, m.ClientSize); } catch (Exception ex) { App.Log("fondo mini", ex); } };
                m.Click += (s, e) => Seguro(() => { var r = Recientes(); if (ii < r.Count) Elegir(r[ii]); });
                miniaturas.Add(m);
            }

            var todos = new List<Control> { cerrar, lArchivo, bElegir, bBaila, pv, bPausa, bGo };
            todos.AddRange(bModo); todos.AddRange(bVel); todos.AddRange(miniaturas);
            f.Controls.AddRange(todos.ToArray());

            // soltar un archivo en cualquier parte de la ventana
            DragEventHandler entra = (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragEventHandler suelta = (s, e) => Seguro(() => { if (e.Data.GetData(DataFormats.FileDrop) is string[] a && a.Length > 0) Elegir(a[0]); });
            f.DragEnter += entra; f.DragDrop += suelta;
            foreach (var c in todos) { c.AllowDrop = true; c.DragEnter += entra; c.DragDrop += suelta; }

            f.Paint += (s, e) => { try { PintarVentana(e.Graphics); } catch (Exception ex) { App.Log("fondo ventana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { Ventana.Left += e.X - arrastre.Value.X; Ventana.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Esconder(); };
            // cerrar = esconder (el fondo sigue puesto); al cerrar el panel, CerrarTodo la cierra de verdad
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Esconder(); } };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; tPrev?.Stop(); };

            G.Escalar(f);
            var p = App.Panel;
            if (p != null && !p.IsDisposed)
            {
                var wa = Screen.FromControl(p).WorkingArea;
                int xx = p.Right + f.Width + 8 <= wa.Right ? p.Right + 8 : Math.Max(wa.Left, p.Left - f.Width - 8);
                f.Location = new Point(xx, Math.Max(wa.Top, Math.Min(p.Top, wa.Bottom - f.Height)));
            }
            else
            {
                var wa = Screen.PrimaryScreen.WorkingArea;
                f.Location = new Point(wa.Left + (wa.Width - f.Width) / 2, wa.Top + (wa.Height - f.Height) / 2);
            }
            Ventana = f;
            Herramientas.Registrar(f);

            if (tPrev == null) { tPrev = new Timer { Interval = 20 }; tPrev.Tick += (s, e) => AvanzarPrevia(); }
            // la vista previa empieza con lo que hay puesto (o con el último elegido)
            if (prev == null)
            {
                if (Escritorio.Fuente != null) prev = Escritorio.Fuente;
                else if (File.Exists(App.Aj.FonArchivo)) { try { prev = FuenteFondo.Abrir(App.Aj.FonArchivo, 640, 360); } catch { } }
            }
            pReloj.Restart(); tPrev.Start();
            aviso = "";
            Refrescar();
            f.Show();
        }

        static void Esconder() { Ventana?.Hide(); tPrev?.Stop(); PausarPrevia(true); }
        // un vídeo de la vista previa no gasta con la ventana cerrada (el del fondo puesto no se toca)
        static void PausarPrevia(bool si) { if (prev != null && prev != Escritorio.Fuente) prev.Pausar(si); }
        static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("fondo", ex); } }

        public static void CerrarTodo()
        {
            tPrev?.Stop();
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
            if (prev != null && prev != Escritorio.Fuente) prev.Dispose();
            prev = null;
            foreach (var b in minis.Values) b.Dispose();
            minis.Clear();
            Escritorio.CerrarTodo();
        }

        // ---------- elegir el archivo ----------
        static void Elegir()
        {
            using (var d = new OpenFileDialog
            {
                Title = "Elige un GIF, una imagen o un vídeo para el fondo",
                Filter = "GIF, imágenes y vídeos|*.gif;*.png;*.jpg;*.jpeg;*.jfif;*.bmp;*.tif;*.tiff;*.mp4;*.webm;*.mov;*.mkv;*.avi;*.m4v;*.wmv|Todos los archivos|*.*"
            })
            {
                try { var c = Path.GetDirectoryName(App.Aj.FonArchivo); if (!string.IsNullOrEmpty(c) && Directory.Exists(c)) d.InitialDirectory = c; } catch { }
                if (d.ShowDialog(Ventana) == DialogResult.OK) Elegir(d.FileName);
            }
        }

        /// pone un archivo en la vista previa (no lo pone de fondo hasta pulsar PONER)
        public static void Elegir(string ruta)
        {
            var ext = Path.GetExtension(ruta ?? "").ToLowerInvariant();
            if (ext == ".webp") { aviso = "WEBP no vale. Pásalo a GIF o PNG en el Taller y ponlo aquí."; Refrescar(); return; }
            if (!FondoBaila.Es(ruta) && !Animacion.Validas.Contains(ext) && !FuenteFondo.EsVideo(ruta)) { aviso = "Ese formato no vale: usa GIF, PNG, JPG o un vídeo MP4."; Refrescar(); return; }
            if (!File.Exists(ruta)) { aviso = "No encuentro ese archivo."; Refrescar(); return; }
            FuenteFondo nueva;
            var f = Escritorio.Fuente;
            if (f != null && !f.Liberada && string.Equals(f.Ruta, ruta, StringComparison.OrdinalIgnoreCase)) nueva = f;
            else
            {
                var antes = Cursor.Current; Cursor.Current = Cursors.WaitCursor;
                // un vídeo en la vista previa va pequeño (gasta poco); al ponerlo de fondo se abre al tamaño de la pantalla
                try { nueva = FuenteFondo.Abrir(ruta, 640, 360); }
                catch (VideoFondo.FaltaMotor) { aviso = "Para vídeos hace falta el motor (ffmpeg): instálalo en Ajustes > Descargas."; Refrescar(); return; }
                catch (FormatException) { aviso = "No he podido abrir ese archivo (¿está roto?)."; Refrescar(); return; }
                catch (Exception ex) { App.Log("fondo elegir", ex); aviso = "No he podido abrir ese archivo (¿está roto?)."; Refrescar(); return; }
                finally { Cursor.Current = antes; }
            }
            if (prev != null && prev != nueva && prev != Escritorio.Fuente) prev.Dispose();
            prev = nueva; pVersion = -1; pReloj.Restart();
            aviso = "";
            Refrescar();
        }

        // ---------- el botón grande ----------
        static void Go()
        {
            if (prev == null) { Elegir(); return; }
            if (EsElPuesto) { Escritorio.Quitar(); aviso = "Fondo quitado: vuelve el de Windows."; Refrescar(); return; }
            if (!Escritorio.Poner(prev.Ruta, prev)) { aviso = Escritorio.Error; Refrescar(); return; }
            var vieja = prev;
            prev = Escritorio.Fuente;   // el mismo objeto que el fondo (un vídeo de la vista previa se cambia por el grande)
            if (vieja != prev) vieja.Dispose();
            AnadirReciente(prev.Ruta);
            aviso = "";
            Refrescar();
            Gratis.Avisar("Fondo animado puesto detrás de los iconos. Wallpaper Engine cuesta dinero; este no.");
        }
        /// el fondo puesto ha cambiado de camino (de la gráfica a ffmpeg o al revés): la vista previa se queda con el nuevo
        static void MismoFondo() { var f = Escritorio.Fuente; if (prev == null || f == null || prev == f || !Escritorio.Activo || !string.Equals(prev.Ruta, f.Ruta, StringComparison.OrdinalIgnoreCase)) return; var v = prev; prev = f; v.Dispose(); pVersion = -1; }
        public static bool EnPrevia(FuenteFondo a) => a != null && a == prev;
        static bool EsElPuesto => Escritorio.Activo && prev != null && prev == Escritorio.Fuente;
        public static bool EsVideo(string ruta) => FuenteFondo.EsVideo(ruta);

        static void PonerModo(string m) { App.Aj.FonModo = m; App.Aj.Guardar(); Escritorio.Refrescar(); Refrescar(); }
        static void PonerVel(int v) { App.Aj.FonVelocidad = v; App.Aj.Guardar(); Refrescar(); }
        static void CambiarPausa() { App.Aj.FonPausar = !App.Aj.FonPausar; App.Aj.Guardar(); Refrescar(); }

        // ---------- recientes ----------
        public static List<string> Recientes() =>
            (App.Aj.FonRecientes ?? "").Split('|').Where(r => r.Length > 0 && File.Exists(r)).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList();
        static void AnadirReciente(string ruta)
        {
            var l = Recientes(); l.RemoveAll(r => string.Equals(r, ruta, StringComparison.OrdinalIgnoreCase)); l.Insert(0, ruta);
            App.Aj.FonRecientes = string.Join("|", l.Take(6)); App.Aj.Guardar();
        }
        static Bitmap Mini(string ruta)
        {
            if (minis.TryGetValue(ruta, out var b)) return b;
            if (FuenteFondo.EsVideo(ruta)) { try { b = VideoFondo.Miniatura(ruta, 168, 94); } catch { b = null; } minis[ruta] = b; return b; }
            if (FondoBaila.Es(ruta)) return FondoBaila.Dibujo(FondoBaila.Estilos.FirstOrDefault(e => e.n == Path.GetFileNameWithoutExtension(ruta)).id ?? "barras");
            try
            {
                using (var ms = new MemoryStream(File.ReadAllBytes(ruta)))
                using (var img = Image.FromStream(ms))
                {
                    b = new Bitmap(168, 94);
                    using (var g = Graphics.FromImage(b))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        var (dst, src) = Animacion.Encajar(img.Width, img.Height, new RectangleF(0, 0, 168, 94), "cubrir");
                        g.DrawImage(img, dst, src, GraphicsUnit.Pixel);
                    }
                }
            }
            catch { b = null; }
            minis[ruta] = b;
            return b;
        }

        // ---------- dibujo ----------
        static void AvanzarPrevia()
        {
            var a = prev; if (a == null || Ventana == null || !Ventana.Visible) return;
            double ms = pReloj.Elapsed.TotalMilliseconds; pReloj.Restart();
            // si es el fondo puesto y se está moviendo, lo mueve el escritorio (si no, iría el doble de rápido)
            bool loMueveElFondo = a == Escritorio.Fuente && Escritorio.Activo && !Escritorio.Pausado;
            if (!loMueveElFondo) a.Avanzar(ms, Math.Max(0.25, App.Aj.FonVelocidad / 100.0));
            if (a.Version != pVersion) previa?.Invalidate();
        }

        static void PintarPrevia(Graphics g, Size tam)
        {
            g.Clear(Color.Black);
            var a = prev;
            if (a != null) { pVersion = a.Version; a.Pintar(g, new RectangleF(0, 0, tam.Width, tam.Height), App.Aj.FonModo); g.CompositingMode = CompositingMode.SourceOver; }
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            float W = tam.Width / App.K, H = tam.Height / App.K;
            if (a == null)
            {
                using (var pen = new Pen(Tema.TC(120), 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(pen, 10, 10, W - 20, H - 20);
                using (var f1 = G.FntP("Arial Black", 16)) using (var f2 = G.FntP("Arial", 9)) using (var br = new SolidBrush(Tema.TC(255))) using (var gr = new SolidBrush(Color.FromArgb(150, 150, 150)))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.DrawString("ARRASTRA AQUÍ UN GIF", f1, br, W / 2, H / 2 - 30, sf);
                    g.DrawString("o una imagen (PNG, JPG) o un vídeo (MP4) · o pulsa ELEGIR", f2, gr, W / 2, H / 2 + 6, sf);
                }
                return;
            }
            // etiqueta: qué es y si está puesto
            var txt = a.Info;
            if (EsElPuesto) txt = "PUESTO DE FONDO · " + txt;
            using (var f = G.FntP("Consolas", 8, FontStyle.Bold))
            {
                var sz = g.MeasureString(txt, f);
                using (var fondo = new SolidBrush(Color.FromArgb(190, 0, 0, 0))) g.FillRectangle(fondo, 6, H - sz.Height - 10, sz.Width + 8, sz.Height + 4);
                using (var br = new SolidBrush(EsElPuesto ? Tema.TC(255) : Color.FromArgb(220, 220, 220))) g.DrawString(txt, f, br, 10, H - sz.Height - 8);
            }
        }

        static void PintarMini(Graphics g, int i, Size tam)
        {
            var r = Recientes();
            g.Clear(Color.FromArgb(12, 12, 12));
            if (i >= r.Count) { using (var pen = new Pen(Color.FromArgb(40, 40, 40))) g.DrawRectangle(pen, 0, 0, tam.Width - 1, tam.Height - 1); return; }
            var b = Mini(r[i]);
            if (b != null) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(b, 0, 0, tam.Width, tam.Height); }
            bool elegido = prev != null && string.Equals(prev.Ruta, r[i], StringComparison.OrdinalIgnoreCase);
            using (var pen = new Pen(elegido ? Tema.TC(255) : Tema.TC(70), elegido ? 3 : 1)) g.DrawRectangle(pen, elegido ? 1 : 0, elegido ? 1 : 0, tam.Width - (elegido ? 3 : 1), tam.Height - (elegido ? 3 : 1));
        }

        static void PintarVentana(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, FW, FH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, FW - 2, FH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, FW - 12, 46); g.DrawLine(pen, 12, 534, FW - 12, 534); }
            var nombre = "Fondos animados";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, FW - 190);
            using (var sombra = new SolidBrush(Tema.TC(90)))
            using (var br = new SolidBrush(acento))
            using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140)))
            using (var fe = G.FntP("Consolas", 9, FontStyle.Bold))
            using (var fp = G.FntP("Arial", 7.5))
            using (var gris = new SolidBrush(Color.FromArgb(130, 130, 130)))
            using (var claro = new SolidBrush(Color.FromArgb(215, 215, 215)))
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                foreach (var (t, y) in new[] { ("FONDO", 63), ("AJUSTE", 410), ("VELOC.", 446) }) g.DrawString(t, fe, br, 14, y);
                g.DrawString("RECIENTES", fp, gris, 16, 539);
                // abajo: cómo está el fondo, y avisos
                string l1, l2 = "";
                if (Escritorio.Activo && Escritorio.Fuente != null)
                {
                    l1 = "PUESTO: " + Path.GetFileName(Escritorio.Fuente.Ruta);
                    l2 = Escritorio.Pausado ? "En pausa: " + Escritorio.MotivoPausa + " (no gasta nada)." : "Moviéndose detrás de los iconos.";
                }
                else l1 = "Ningún fondo puesto: se ve el de Windows.";
                if (aviso != "") l2 = aviso;
                else
                {
                    var otros = Escritorio.OtrosFondos();
                    if (otros.Count > 0) l2 = "Ojo: tienes otro fondo animado puesto (" + otros[0] + "). Ciérralo si no ves este.";
                }
                g.DrawString(l1, fe, claro, 16, 607);
                g.DrawString(l2, fp, aviso != "" ? br : gris, 16, 623);
            }
        }

        /// pone botones y textos como están ahora
        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; MismoFondo();
            lArchivo.Text = prev != null ? " " + Path.GetFileName(prev.Ruta) : " (nada elegido)";
            for (int i = 0; i < Modos.Length; i++) HBoton.Marcar(bModo[i], Modos[i].modo == App.Aj.FonModo);
            for (int i = 0; i < Vels.Length; i++) HBoton.Marcar(bVel[i], Vels[i].vel == App.Aj.FonVelocidad);
            HBoton.Marcar(bPausa, App.Aj.FonPausar);
            bPausa.Text = (App.Aj.FonPausar ? "✔ " : "") + "PAUSAR SI NO SE VE";
            bGo.Text = prev == null ? "ELEGIR UN GIF" : EsElPuesto ? "QUITAR FONDO" : "PONER DE FONDO";
            foreach (var m in miniaturas) m.Invalidate();
            previa.Invalidate();
            Ventana.Invalidate();
        }
    }
}
