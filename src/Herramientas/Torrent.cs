// TORRENTS: la ventana (botón "Torrents" del panel, c00lgui:torrent). Pegas un magnet o sueltas un .torrent y aria2 (Aria2.cs) lo baja.
// Lista con progreso, velocidad, lo que falta y semillas; pausar / seguir / quitar / abrir carpeta. Al acabar avisa (o globo si el
// panel está escondido). Compartir al acabar: nada / 30 min / 2 h / siempre (TorCompartir). Límite de bajada para no frenar los juegos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Torrent
    {
        public const int TW = 660, TH = 630;
        const int YL = 244, FilaH = 62;          // dónde empieza la lista y alto de cada fila
        public static Form Ventana;
        static TextBox tEnlace;
        static Button bAñadir, bArchivo, bCarpeta, bAbrirCarpeta, bPausar, bAbrirSel, bQuitar, bMotor;
        static Button[] bCompartir, bLimite, bSubida;
        static readonly int[] Subidas = { 0, 5120, 1024, 200 };
        static readonly string[] SubidasTxt = { "SIN LÍMITE", "5 MB/s", "1 MB/s", "200 KB/s" };
        static readonly int[] Compartir = { 0, 30, 120, -1 };
        static readonly string[] CompartirTxt = { "NADA", "30 MIN", "2 HORAS", "SIEMPRE" };
        static readonly int[] Limites = { 0, 10240, 5120, 1024 };
        static readonly string[] LimitesTxt = { "SIN LÍMITE", "10 MB/s", "5 MB/s", "1 MB/s" };
        static PictureBox lista;
        static Timer reloj;
        static List<Aria2.Item> items = new List<Aria2.Item>();
        static readonly HashSet<string> avisados = new HashSet<string>();
        static string elegido;
        static int scroll;
        static string estado = "";
        static bool pidiendo, saliendo;
        static Point? arrastre;

        public static void Mostrar()
        {
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); Ventana.Activate(); Refrescar(); return; }
            saliendo = false;
            Tema.Recolorear();
            var f = new Form
            {
                Text = "c00lgui torrents", FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9), Owner = App.Panel, TopMost = App.Aj.Encima, KeyPreview = true,
                AllowDrop = true, ClientSize = new Size(TW, TH)
            };
            G.DobleBuffer(f);
            var cerrar = HBoton.Nuevo("X", TW - 40, 10, 28, 28, () => Ventana.Hide(), 10); cerrar.ForeColor = Tema.TC(255);
            // el enlace
            var marco = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(16, 76), Size = new Size(380, 30) };
            var dentro = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(378, 28) };
            tEnlace = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(7, 6), Size = new Size(366, 18) };
            dentro.Controls.Add(tEnlace); marco.Controls.Add(dentro);
            tEnlace.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Añadir(tEnlace.Text); } };
            bAñadir = HBoton.Nuevo("AÑADIR", 404, 76, 96, 30, () => Añadir(tEnlace.Text), 9);
            bArchivo = HBoton.Nuevo("ABRIR .TORRENT…", 508, 76, 136, 30, ElegirArchivo, 8.5);
            // carpeta
            bCarpeta = HBoton.Nuevo("CAMBIAR", 452, 116, 92, 26, ElegirCarpeta, 8.5);
            bAbrirCarpeta = HBoton.Nuevo("ABRIR", 552, 116, 92, 26, () => AbrirRuta(Aria2.Carpeta()), 8.5);
            // compartir al acabar y límite
            bCompartir = new Button[4]; bLimite = new Button[4]; bSubida = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                bCompartir[i] = HBoton.Nuevo(CompartirTxt[i], 196 + i * 92, 150, 86, 24, () => { App.Aj.TorCompartir = Compartir[k]; App.Aj.Guardar(); _ = Aria2.Opciones(); estado = "compartir al acabar: " + CompartirTxt[k].ToLowerInvariant() + " (también para lo que ya está en la lista)"; Refrescar(); }, 8);
                bLimite[i] = HBoton.Nuevo(LimitesTxt[i], 196 + i * 92, 180, 86, 24, () => { App.Aj.TorLimite = Limites[k]; App.Aj.Guardar(); _ = Aria2.Opciones(); Refrescar(); }, 8);
                bSubida[i] = HBoton.Nuevo(SubidasTxt[i], 196 + i * 92, 210, 86, 24, () => { App.Aj.TorSubida = Subidas[k]; App.Aj.Guardar(); _ = Aria2.Opciones(); Refrescar(); }, 8);
            }
            // la lista
            lista = new PictureBox { BackColor = Tema.F, Location = new Point(16, YL), Size = new Size(TW - 32, TH - YL - 96), Cursor = Cursors.Hand };
            lista.Paint += (s, e) => { try { PintarLista(e.Graphics); } catch (Exception ex) { App.Log("torrent lista", ex); } };
            lista.MouseDown += (s, e) =>
            {
                int i = (int)(e.Y / App.K + scroll) / FilaH;
                elegido = i >= 0 && i < items.Count ? items[i].Gid : null; Refrescar();
                if (e.Clicks == 2 && elegido != null) AbrirSel();
            };
            lista.MouseWheel += (s, e) => { scroll = Math.Max(0, Math.Min(Math.Max(0, items.Count * FilaH - (TH - YL - 96)), scroll - Math.Sign(e.Delta) * FilaH)); lista.Invalidate(); };
            lista.MouseEnter += (s, e) => lista.Focus();
            // botones de la fila elegida
            int yb = TH - 74;
            bPausar = HBoton.Nuevo("PAUSAR", 16, yb, 120, 30, PausarSel, 9);
            bAbrirSel = HBoton.Nuevo("ABRIR CARPETA", 144, yb, 140, 30, AbrirSel, 9);
            bQuitar = HBoton.Nuevo("QUITAR DE LA LISTA", 292, yb, 170, 30, QuitarSel, 9);
            bMotor = HBoton.Nuevo("INSTALAR MOTOR", TW - 176, yb, 160, 30, () => _ = Instalar(null), 8.5);
            var tt = new ToolTip();
            tt.SetToolTip(tEnlace, "Pega aquí un enlace magnet (magnet:?xt=...) o el enlace de un archivo .torrent");
            tt.SetToolTip(bArchivo, "Elige un archivo .torrent de tu PC (también puedes soltarlo encima de esta ventana o del panel)");
            tt.SetToolTip(bQuitar, "Sin terminar: CANCELAR (la para y borra lo bajado a medias; pide confirmar). Terminado: lo quita de la lista y los archivos se quedan");
            for (int i = 0; i < 4; i++) tt.SetToolTip(bCompartir[i], "Al acabar, seguir compartiendo con los demás: " + CompartirTxt[i].ToLowerInvariant());
            for (int i = 0; i < 4; i++) tt.SetToolTip(bSubida[i], "Velocidad máxima de subida (lo que compartes con los demás; bajarla deja más internet libre): " + SubidasTxt[i].ToLowerInvariant());
            for (int i = 0; i < 4; i++) tt.SetToolTip(bLimite[i], "Velocidad máxima de bajada (para que no te frene los juegos): " + LimitesTxt[i].ToLowerInvariant());
            f.Controls.AddRange(new Control[] { cerrar, marco, bAñadir, bArchivo, bCarpeta, bAbrirCarpeta, lista, bPausar, bAbrirSel, bQuitar, bMotor });
            f.Controls.AddRange(bCompartir); f.Controls.AddRange(bLimite); f.Controls.AddRange(bSubida);
            // soltar .torrent o un magnet (texto) encima
            DragEventHandler entra = (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Text) ? DragDropEffects.Copy : DragDropEffects.None;
            DragEventHandler suelta = (s, e) =>
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] rutas) foreach (var r in rutas.Where(Aria2.EsTorrent)) Añadir(r);
                else if (e.Data.GetData(DataFormats.Text) is string t) Añadir(t);
            };
            foreach (var c in new Control[] { f, lista }) { c.AllowDrop = true; c.DragEnter += entra; c.DragDrop += suelta; }
            f.Paint += (s, e) => { try { Pintar(e.Graphics); } catch (Exception ex) { App.Log("torrent ventana", ex); } };
            f.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) arrastre = e.Location; };
            f.MouseMove += (s, e) => { if (arrastre != null && e.Button == MouseButtons.Left) { Ventana.Left += e.X - arrastre.Value.X; Ventana.Top += e.Y - arrastre.Value.Y; } };
            f.MouseUp += (s, e) => arrastre = null;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Ventana.Hide(); };
            f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; Ventana.Hide(); } };
            f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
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
            EmpezarReloj();
            if (!Aria2.Hay) estado = "La primera vez se baja el motor de torrents (aria2, 2,4 MB). Pega un magnet y dale a AÑADIR.";
            Refrescar();
            f.Show();
        }

        /// al arrancar c00lgui: si quedaron torrents a medias, siguen bajando (aunque no se abra la ventana)
        public static void AlArrancar()
        {
            try { if (Aria2.Hay && Aria2.HaySesion && Aria2.Arrancar()) EmpezarReloj(); } catch (Exception ex) { App.Log("torrent arrancar", ex); }
        }
        static void EmpezarReloj()
        {
            if (reloj != null) return;
            reloj = new Timer { Interval = 1000 };
            reloj.Tick += async (s, e) => { if (!pidiendo) await Actualizar(); };
            reloj.Start();
        }
        /// pregunta a aria2 cómo va todo y avisa de lo que ha acabado
        public static async Task Actualizar()
        {
            if (!Aria2.Vivo) { items.Clear(); Refrescar(); return; }
            pidiendo = true;
            try
            {
                items = await Aria2.Lista();
                foreach (var it in items.Where(i => i.Acabado && !i.SoloInfo))
                    if (avisados.Add(it.Gid) && primeraVuelta == false) Acabado(it);
                primeraVuelta = false;
            }
            catch (Exception ex) { estado = "el motor no contesta: " + ex.Message; }
            finally { pidiendo = false; }
            Refrescar();
        }
        static bool primeraVuelta = true;
        public static event Action<Aria2.Item> AlAcabar;
        static void Acabado(Aria2.Item it)
        {
            estado = "✔ terminado: " + it.Nombre;
            Gratis.Avisar("Torrent terminado: " + it.Nombre);
            try { AlAcabar?.Invoke(it); } catch { }
        }

        static async Task<bool> Instalar(Action luego)
        {
            if (Aria2.Hay) { luego?.Invoke(); return true; }
            bool ok = await Aria2.Instalar(t => { estado = t; Refrescar(); });
            Refrescar();
            if (ok) luego?.Invoke();
            return ok;
        }
        /// añadir un magnet, enlace .torrent o archivo .torrent (instala el motor si hace falta)
        public static async void Añadir(string que)
        {
            que = (que ?? "").Trim();
            if (que == "") { estado = "Pega primero un enlace magnet o elige un .torrent."; Refrescar(); return; }
            if (!Aria2.EsMagnet(que) && !Aria2.EsTorrent(que) && !File.Exists(que.Trim('"')))
            {
                estado = "Eso no parece un magnet ni un .torrent (un magnet empieza por «magnet:?»)."; Refrescar(); return;
            }
            if (!await Instalar(null)) return;
            try
            {
                var gid = await Aria2.Añadir(que);
                elegido = gid;
                if (tEnlace != null && !tEnlace.IsDisposed && tEnlace.Text.Trim() == que) tEnlace.Text = "";
                estado = Aria2.EsMagnet(que) ? "añadido: buscando la información del magnet…" : "añadido ✓";
                EmpezarReloj();
                await Actualizar();
            }
            catch (Exception ex) { estado = "no se pudo añadir: " + ex.Message; App.Log("torrent añadir", ex); Refrescar(); }
        }
        static void ElegirArchivo()
        {
            using (var d = new OpenFileDialog { Filter = "Torrents (*.torrent)|*.torrent", Multiselect = true, Title = "Elige uno o varios .torrent" })
                if (d.ShowDialog(Ventana) == DialogResult.OK) foreach (var r in d.FileNames) Añadir(r);
        }
        static void ElegirCarpeta()
        {
            using (var d = new FolderBrowserDialog { Description = "Dónde se guardan los torrents", SelectedPath = Aria2.Carpeta() })
                if (d.ShowDialog(Ventana) == DialogResult.OK) { App.Aj.TorCarpeta = d.SelectedPath; App.Aj.Guardar(); estado = "carpeta cambiada (para lo que añadas desde ahora)"; Refrescar(); }
        }
        static Aria2.Item Sel => items.FirstOrDefault(i => i.Gid == elegido);
        static async void PausarSel()
        {
            var it = Sel; if (it == null) return;
            try { if (it.Estado == "paused") await Aria2.Seguir(it.Gid); else await Aria2.Pausar(it.Gid); } catch (Exception ex) { estado = ex.Message; }
            await Actualizar();
        }
        static void AbrirSel() { var it = Sel; if (it != null) AbrirRuta(Directory.Exists(it.Carpeta ?? "") ? it.Carpeta : it.Dir); }
        static string confirmar; static int confirmarHasta;
        /// sin terminar: CANCELAR (segundo clic para confirmar; borra lo bajado a medias). Terminado: QUITAR DE LA LISTA (los archivos se quedan)
        static async void QuitarSel()
        {
            var it = Sel; if (it == null) return;
            if (!it.Acabado)
            {
                if (confirmar != it.Gid || Environment.TickCount > confirmarHasta)
                {
                    confirmar = it.Gid; confirmarHasta = Environment.TickCount + 4000;
                    estado = "¿Cancelar «" + it.Nombre + "»? Se borra lo bajado a medias. Pulsa otra vez para confirmar.";
                    Refrescar();
                    var t = new Timer { Interval = 4100 }; t.Tick += (s, e) => { t.Stop(); t.Dispose(); Refrescar(); }; t.Start();
                    return;
                }
                confirmar = null;
                int n = await Aria2.Cancelar(it); elegido = null;
                estado = "✖ cancelado: " + it.Nombre + (n > 0 ? $" (borrado lo bajado a medias)" : "");
            }
            else { await Aria2.Quitar(it); elegido = null; estado = "quitado de la lista (los archivos siguen en la carpeta)"; }
            await Actualizar();
        }
        /// elegir una fila (también para las pruebas)
        public static void Elegir(string gid) { elegido = gid; Refrescar(); }
        public static bool Confirmando => confirmar != null && Environment.TickCount <= confirmarHasta;
        static void AbrirRuta(string r)
        {
            try { if (!string.IsNullOrEmpty(r) && Directory.Exists(r)) Process.Start(new ProcessStartInfo("explorer.exe", Util.Arg(r)) { UseShellExecute = true }); }
            catch (Exception ex) { App.Log("torrent abrir carpeta", ex); }
        }

        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return;
            if (Ventana.InvokeRequired) { try { Ventana.BeginInvoke((Action)Refrescar); } catch { } return; }
            for (int i = 0; i < 4; i++) { HBoton.Marcar(bCompartir[i], App.Aj.TorCompartir == Compartir[i]); HBoton.Marcar(bLimite[i], App.Aj.TorLimite == Limites[i]); HBoton.Marcar(bSubida[i], App.Aj.TorSubida == Subidas[i]); }
            var it = Sel;
            HBoton.Marcar(bPausar, false, it == null); bPausar.Text = it?.Estado == "paused" ? "SEGUIR" : "PAUSAR";
            HBoton.Marcar(bAbrirSel, false, it == null);
            bool cancelar = it != null && !it.Acabado, seguro = cancelar && Confirmando && confirmar == it.Gid;
            HBoton.Marcar(bQuitar, seguro, it == null);
            bQuitar.Text = seguro ? "¿SEGURO? OTRA VEZ" : cancelar ? "CANCELAR DESCARGA" : "QUITAR DE LA LISTA";
            bMotor.Visible = !Aria2.Hay; HBoton.Marcar(bMotor, Aria2.Instalando);
            HBoton.Marcar(bAñadir, false); HBoton.Marcar(bArchivo, false); HBoton.Marcar(bCarpeta, false); HBoton.Marcar(bAbrirCarpeta, false);
            Ventana.Invalidate(); lista.Invalidate();
        }

        public static void CerrarTodo()
        {
            try { reloj?.Stop(); reloj?.Dispose(); } catch { }
            reloj = null;
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } }
            Ventana = null;
        }
        /// al salir del programa: guarda lo que va a medias y cierra aria2
        public static void Parar() { CerrarTodo(); Aria2.Parar(); }

        // ---------- pintar ----------
        static void Pintar(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var acento = Tema.TC(255);
            Tema.Marco(g, TW, TH);
            using (var pen = new Pen(acento, 2)) g.DrawRectangle(pen, 1, 1, TW - 2, TH - 2);
            using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawLine(pen, 12, 46, TW - 12, 46); g.DrawLine(pen, 12, TH - 36, TW - 12, TH - 36); }
            var nombre = "Torrents";
            var (ft, ty) = Tema.FuenteNombre(g, nombre, TW - 210);
            using (var sombra = new SolidBrush(Tema.TC(90))) using (var br = new SolidBrush(acento)) using (var fs = G.FntP("Arial", 8, FontStyle.Bold))
            using (var os = new SolidBrush(Tema.TC(140))) using (var fe = G.FntP("Consolas", 9, FontStyle.Bold)) using (var fp = G.FntP("Arial", 7.5f))
            using (var gris = new SolidBrush(Color.FromArgb(150, 150, 150))) using (var claro = new SolidBrush(Color.FromArgb(215, 215, 215)))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisPath, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(nombre, ft, Tema.PincelSombra(sombra), 16, ty + 2);
                g.DrawString(nombre, ft, Tema.PincelNombre(br), 14, ty);
                float wt = g.MeasureString(nombre, ft).Width;
                g.DrawString("· " + Tema.Nombre(), fs, Tema.PincelSub(os), 14 + wt, 23);
                g.DrawString("MAGNET O .TORRENT (pega el enlace, o suelta el archivo aquí)", fe, br, 16, 56);
                g.DrawString("CARPETA", fe, br, 16, 122);
                g.DrawString(Aria2.Carpeta(), fp, claro, new RectangleF(90, 123, 354, 16), sf);
                g.DrawString("AL ACABAR, COMPARTIR", fe, br, 16, 155);
                g.DrawString("LÍMITE DE BAJADA", fe, br, 16, 185);
                g.DrawString("LÍMITE DE SUBIDA", fe, br, 16, 215);
                // abajo: el estado y lo que baja en total
                long vel = items.Sum(i => i.Vel), sub = items.Sum(i => i.Subida);
                var motor = Aria2.Hay ? $"motor: aria2 {Aria2.Version} ✓" : "motor: sin instalar";
                var tot = items.Count > 0 ? $"   ·   ↓ {Util.Tam(vel)}/s   ↑ {Util.Tam(sub)}/s   ·   {items.Count(i => !i.Acabado)} bajando, {items.Count(i => i.Acabado)} acabados" : "";
                g.DrawString(motor + tot, fp, gris, 16, TH - 28);
                if (!string.IsNullOrEmpty(estado))
                    g.DrawString(estado, fp, claro, new RectangleF(16, TH - 94, TW - 32, 16), new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
            }
        }
        static void PintarLista(Graphics g)
        {
            g.ScaleTransform(App.K, App.K);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            float W = lista.Width / App.K, H = lista.Height / App.K;
            var acento = Tema.TC(255);
            using (var pen = new Pen(Tema.TC(120), 1)) g.DrawRectangle(pen, 0, 0, W - 1, H - 1);
            using (var fn = G.FntP("Arial", 9, FontStyle.Bold)) using (var fp = G.FntP("Arial", 7.5f)) using (var fb = G.FntP("Arial", 7.5f, FontStyle.Bold))
            using (var claro = new SolidBrush(Color.FromArgb(225, 225, 225))) using (var gris = new SolidBrush(Color.FromArgb(150, 150, 150)))
            using (var br = new SolidBrush(acento)) using (var verde = new SolidBrush(Color.FromArgb(80, 220, 120))) using (var rojo = new SolidBrush(Color.FromArgb(255, 90, 90)))
            using (var sel = new SolidBrush(Tema.TC(50))) using (var fondoBarra = new SolidBrush(Tema.TC(40)))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                if (items.Count == 0)
                {
                    using (var f1 = G.FntP("Arial Black", 13)) using (var c = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        g.DrawString("NADA BAJANDO", f1, br, W / 2, H / 2 - 34, c);
                        g.DrawString("pega un enlace magnet arriba y pulsa AÑADIR,\no suelta un archivo .torrent encima de esta ventana o del panel", fp, gris, W / 2, H / 2 - 6, c);
                    }
                    return;
                }
                for (int i = 0; i < items.Count; i++)
                {
                    float y = i * FilaH - scroll; if (y + FilaH < 0 || y > H) continue;
                    var it = items[i];
                    if (it.Gid == elegido) g.FillRectangle(sel, 1, y + 1, W - 2, FilaH - 2);
                    g.DrawString(it.Nombre, fn, claro, new RectangleF(10, y + 6, W - 150, 18), sf);
                    // estado a la derecha
                    string est; Brush be = gris;
                    if (it.Estado == "error") { est = "ERROR"; be = rojo; }
                    else if (it.Estado == "paused") est = "EN PAUSA";
                    else if (it.Estado == "waiting") est = "EN COLA";
                    else if (it.SoloInfo) est = "BUSCANDO…";
                    else if (it.Acabado && it.Estado == "active") { est = "✔ COMPARTIENDO"; be = verde; }
                    else if (it.Acabado) { est = "✔ ACABADO"; be = verde; }
                    else { est = it.Vel > 0 ? Util.Tam(it.Vel) + "/s" : "conectando…"; be = br; }
                    using (var d = new StringFormat { Alignment = StringAlignment.Far }) g.DrawString(est, fb, be, W - 10, y + 7, d);
                    // barra
                    float bx = 10, by = y + 28, bw = W - 20, bh = 8;
                    g.FillRectangle(fondoBarra, bx, by, bw, bh);
                    g.FillRectangle(it.Acabado ? verde : it.Estado == "error" ? rojo : br, bx, by, (float)(bw * it.Parte), bh);
                    // detalle
                    string det;
                    if (it.Estado == "error") det = "falló: " + (it.Error ?? "sin explicación");
                    else if (it.SoloInfo) det = "pidiendo la lista de archivos a la gente que lo tiene (puede tardar un poco)";
                    else
                    {
                        det = $"{Util.Tam(it.Hecho)} de {Util.Tam(it.Total)} ({it.Parte * 100:0.0} %)";
                        if (!it.Acabado && it.Vel > 0) det += $"   ·   faltan {Util.Reloj((it.Total - it.Hecho) / (double)it.Vel)}";
                        det += $"   ·   {it.Conexiones} conexiones, {it.Semillas} semillas";
                        if (it.Subido > 0) det += $"   ·   compartido {Util.Tam(it.Subido)}";
                    }
                    g.DrawString(det, fp, gris, new RectangleF(10, y + 40, W - 20, 16), sf);
                    using (var pen = new Pen(Tema.TC(70), 1)) g.DrawLine(pen, 6, y + FilaH - 1, W - 6, y + FilaH - 1);
                }
            }
        }
    }
}
