// TORRENTS: la ventana (botón "Torrents" del panel, c00lgui:torrent). La lista la lleva TorrentLista.cs; el motor, Aria2.cs.
// Rehecha el 23/12/2026: filtros, detalle con gráfica y explicación de qué pasa, elegir archivos y carpeta, OPCIONES aparte.
// REGLA de la frase de abajo (Frase): los avisos caducan solos, y si no hay aviso se dice lo que está pasando DE VERDAD. Antes se quedaba
// puesto «el motor no contesta» mientras bajaba.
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
        public const int TW = 760, TH = 680;
        const int YL = 186, YD = 484, FilaH = 62;          // la lista, el detalle y el alto de cada fila
        public static Form Ventana, Elige;                 // Elige = la ventanita de elegir archivos
        static TextBox tEnlace; static Button bPausar, bAbrirSel, bArchivos, bComprobar, bQuitar, bMotor, bOpciones; static Button[] bFiltro;
        static readonly List<(Button b, Func<bool> si)> marcas = new List<(Button, Func<bool>)>();
        static System.Windows.Forms.Panel opciones; static PictureBox lista; static Timer reloj; static string elegido, confirmar; static int scroll, filtro, confirmarHasta;
        static bool saliendo, enganchado; static string mensaje = ""; static bool mensajeMal; static int mensajeHasta;
        static readonly Color Claro = Color.FromArgb(225, 225, 225), Verde = Color.FromArgb(80, 220, 120), Rojo = Color.FromArgb(255, 110, 100), Ambar = Color.FromArgb(255, 200, 90);

        static void Decir(string t, bool mal = false, int ms = 9000) { mensaje = t; mensajeMal = mal; mensajeHasta = Environment.TickCount + ms; Refrescar(); }
        /// lo que pone abajo: un aviso reciente o, si no, lo que pasa ahora mismo
        public static string Frase(out Color c)
        {
            c = Claro; if (mensaje != "" && unchecked(Environment.TickCount - mensajeHasta) < 0) { c = mensajeMal ? Rojo : Claro; return mensaje; }
            var l = TorrentLista.Fichas; int n = l.Count(f => f.Activo);
            if (!Aria2.Hay) return n > 0 ? "Falta el motor de torrents: pulsa INSTALAR MOTOR y siguen solos." : "La primera vez se baja el motor de torrents (aria2, 2,4 MB). Pega un magnet y dale a AÑADIR.";
            if (TorrentLista.Ocupado) { c = Ambar; return n > 0 ? "Sigue bajando. El disco está ocupado escribiendo y los números tardan en ponerse al día." : "El motor está ocupado con el disco. Un momento."; }
            if (n > 0) { c = Verde; return (n == 1 ? "Bajando 1 torrent" : $"Bajando {n} torrents") + (l.Sum(f => f.Vel) is long v && v > 0 ? $" a {Util.Tam(v)}/s" : ": buscando a quien lo tenga") + "."; }
            int e = l.Count(f => f.Estado == "elegir"), s = l.Count(f => f.Estado == "sitio"), m = l.Count(f => f.Estado == "error");
            if (s > 0) { c = Ambar; return "Falta sitio en el disco. Libera espacio y sigue."; }
            if (e > 0) return "Hay uno esperando a que elijas qué bajar."; if (m > 0) { c = Rojo; return "Hay uno que ha fallado: púlsalo para ver por qué."; }
            return "";
        }

        static void Enganchar()
        {
            if (enganchado) return; enganchado = true;
            TorrentLista.AlAvisar += t => Decir(t);
            TorrentLista.AlAcabar += f => { Decir("✔ terminado: " + f.Nombre); Gratis.Avisar("Torrent terminado: " + f.Nombre); };
            TorrentLista.AlElegir += f =>
            {
                elegido = f.Hash; Refrescar(); if (Ventana != null && Ventana.Visible) { ElegirArchivos(f); return; }
                Tarjeta.Poner(new Tarjeta.Datos { Titulo = "Torrent listo para elegir", Texto = f.Nombre + " · " + Util.Tam(f.Total), Ms = 15000, Botones = new (string, Action)[] { ("ELEGIR QUÉ BAJAR", () => { Mostrar(); ElegirArchivos(f); }) } });
            };
        }

        public static void Mostrar()
        {
            Enganchar(); TorrentLista.Leer();
            if (Ventana != null && !Ventana.IsDisposed) { Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); EmpezarReloj(); Refrescar(); return; }
            saliendo = false; marcas.Clear(); Tema.Recolorear(); var f = VentanaHerr.Nueva("Torrents", TW, TH, Pintar, () => saliendo); f.AllowDrop = true; var tt = new ToolTip();
            Button B(Control donde, string t, int x, int y, int w, int h, Action a, double tam, string ayuda = null) { var b = HBoton.Nuevo(t, x, y, w, h, a, tam); donde.Controls.Add(b); if (ayuda != null) tt.SetToolTip(b, ayuda); return b; }
            // el enlace
            var marco = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(16, 76), Size = new Size(470, 30) }; var dentro = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(468, 28) };
            tEnlace = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(7, 6), Size = new Size(456, 18), MaxLength = 0 };
            dentro.Controls.Add(tEnlace); marco.Controls.Add(dentro); f.Controls.Add(marco); tt.SetToolTip(tEnlace, "Pega un enlace magnet (magnet:?xt=...) o el de un archivo .torrent");
            tEnlace.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Añadir(tEnlace.Text); } };
            B(f, "AÑADIR", 494, 76, 100, 30, () => Añadir(tEnlace.Text), 9); B(f, "ABRIR .TORRENT…", 602, 76, 142, 30, ElegirArchivo, 8.5, "También puedes soltar el archivo encima de esta ventana o del panel");
            B(f, "CAMBIAR", 552, 116, 92, 26, () => { var c = PedirCarpeta(f, Aria2.Carpeta()); if (c != null) { App.Aj.TorCarpeta = c; App.Aj.Guardar(); Decir("Carpeta cambiada para los próximos torrents."); } }, 8.5);
            B(f, "ABRIR", 652, 116, 92, 26, () => AbrirRuta(Aria2.Carpeta()), 8.5);
            bFiltro = new Button[3]; for (int i = 0; i < 3; i++) { int k = i; bFiltro[i] = B(f, "", 16 + i * 136, 152, 130, 26, () => { filtro = k; scroll = 0; opciones.Visible = false; lista.Visible = true; Refrescar(); }, 8.5); }
            bOpciones = B(f, "OPCIONES", 614, 152, 130, 26, () => { opciones.Visible = !opciones.Visible; lista.Visible = !opciones.Visible; Refrescar(); }, 8.5);

            // la lista
            lista = new PictureBox { BackColor = Tema.F, Location = new Point(16, YL), Size = new Size(TW - 32, YD - YL - 8), Cursor = Cursors.Hand };
            lista.Paint += (s, e) => { try { PintarLista(e.Graphics); } catch (Exception ex) { App.Log("torrent lista", ex); } };
            lista.MouseDown += (s, e) => { int i = (int)(e.Y / App.K + scroll) / FilaH; var v = Vistas; elegido = i >= 0 && i < v.Count ? v[i].Hash : null; confirmar = null; Refrescar(); if (e.Clicks == 2 && Sel != null) { if (Sel.Estado == "elegir") ElegirArchivos(Sel); else AbrirRuta(Sel.Carpeta); } };
            lista.MouseWheel += (s, e) => { scroll = Math.Max(0, Math.Min(Math.Max(0, Vistas.Count * FilaH - (YD - YL - 8)), scroll - Math.Sign(e.Delta) * FilaH)); lista.Invalidate(); }; lista.MouseEnter += (s, e) => lista.Focus(); f.Controls.Add(lista);

            // opciones (en el sitio de la lista)
            opciones = VentanaHerr.Zona(16, YL, TW - 32, YD - YL - 8); opciones.Visible = false; f.Controls.Add(opciones); int y = 10;
            void Fila(string t, string ayuda, params (string t, Func<bool> si, Action pon)[] l)
            {
                opciones.Controls.Add(VentanaHerr.Texto(t, 10, y + 2, 250, 18, 9, Color.White, FontStyle.Bold)); opciones.Controls.Add(VentanaHerr.Texto(ayuda, 10, y + 21, 260, 30, 8, VentanaHerr.Gris));
                for (int i = 0; i < l.Length; i++) { var o = l[i]; marcas.Add((B(opciones, o.t, 280 + i * 108, y + 6, 102, 28, () => { o.pon(); App.Aj.Guardar(); _ = Aria2.Opciones(); Refrescar(); }, 8.5), o.si)); }
                y += 62;
            }
            (string, Func<bool>, Action) O(string t, int v, Func<int> lee, Action<int> pon) => (t, () => lee() == v, () => pon(v));
            Fila("LÍMITE DE BAJADA", "Para que no te frene los juegos.", new[] { (0, "SIN LÍMITE"), (10240, "10 MB/s"), (5120, "5 MB/s"), (1024, "1 MB/s") }.Select(q => O(q.Item2, q.Item1, () => App.Aj.TorLimite, v => App.Aj.TorLimite = v)).ToArray());
            Fila("LÍMITE DE SUBIDA", "Lo que mandas tú a los demás.", new[] { (0, "SIN LÍMITE"), (5120, "5 MB/s"), (1024, "1 MB/s"), (200, "200 KB/s") }.Select(q => O(q.Item2, q.Item1, () => App.Aj.TorSubida, v => App.Aj.TorSubida = v)).ToArray());
            Fila("AL ACABAR, COMPARTIR", "Seguir mandándolo a quien lo pida.", new[] { (0, "NADA"), (30, "30 MIN"), (120, "2 HORAS"), (-1, "SIEMPRE") }.Select(q => O(q.Item2, q.Item1, () => App.Aj.TorCompartir, v => App.Aj.TorCompartir = v)).ToArray());
            Fila("QUE EL PC NO SE DUERMA", "Solo mientras está bajando algo. La pantalla sí se apaga.", ("SÍ", () => App.Aj.TorDespierto, () => App.Aj.TorDespierto = true), ("NO", () => !App.Aj.TorDespierto, () => App.Aj.TorDespierto = false));

            // botones del elegido
            int yb = TH - 100; bPausar = B(f, "PAUSAR", 16, yb, 130, 32, () => { var s = Sel; if (s != null) Hacer(() => s.Activo || s.Acabado && s.Comparte ? TorrentLista.Pausar(s) : TorrentLista.Seguir(s)); }, 9);
            bAbrirSel = B(f, "ABRIR CARPETA", 154, yb, 140, 32, () => { if (Sel != null) AbrirRuta(Sel.Carpeta); }, 9); bArchivos = B(f, "ARCHIVOS…", 302, yb, 120, 32, () => { if (Sel != null && Sel.Total > 0) ElegirArchivos(Sel); }, 9, "Elegir qué archivos del torrent se bajan");
            bComprobar = B(f, "COMPROBAR", 430, yb, 120, 32, () => { var s = Sel; if (s != null && s.Rutas != null) Hacer(() => TorrentLista.Empezar(s, true)); }, 9, "Repasa lo bajado trozo a trozo y vuelve a bajar lo que esté mal o falte");
            bQuitar = B(f, "QUITAR", 558, yb, 186, 32, QuitarSel, 9, "Sin terminar: la para y borra lo bajado a medias. Terminado: solo sale de la lista, los archivos se quedan");
            bMotor = B(f, "INSTALAR MOTOR", 584, TH - 62, 160, 26, () => _ = Instalar(), 8.5);
            DragEventHandler entra = (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Text) ? DragDropEffects.Copy : DragDropEffects.None;
            DragEventHandler suelta = (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] rutas) foreach (var r in rutas.Where(Aria2.EsTorrent)) Añadir(r); else if (e.Data.GetData(DataFormats.Text) is string t) Añadir(t); };
            foreach (var c in new Control[] { f, lista }) { c.AllowDrop = true; c.DragEnter += entra; c.DragDrop += suelta; }
            f.Disposed += (s, e) => { tt.Dispose(); if (Ventana == f) Ventana = null; };
            Ventana = f; Refrescar(); VentanaHerr.Colocar(f); EmpezarReloj(); f.Show();
        }

        /// al arrancar c00lgui: lo que quedó a medias sigue bajando (aunque no se abra la ventana)
        public static void AlArrancar()
        {
            try { Enganchar(); TorrentLista.Leer(); if (TorrentLista.HayTrabajo || TorrentLista.EsperanSitio) EmpezarReloj(); } catch (Exception ex) { App.Log("torrent arrancar", ex); }
        }
        static void EmpezarReloj() { if (reloj != null) return; reloj = new Timer { Interval = 1000 }; reloj.Tick += async (s, e) => await Actualizar(); reloj.Start(); }
        public static async Task Actualizar() { await TorrentLista.Actualizar(); if (Ventana != null && Ventana.Visible) Refrescar(); }

        static async Task<bool> Instalar()
        {
            if (Aria2.Hay) return true; bool ok = await Aria2.Instalar(t => Decir(t, false, 60000)); if (ok) Decir("Motor listo ✓", false, 4000); else if (Aria2.UltimoError != "") Decir(Aria2.UltimoError, true, 20000); return ok;
        }
        // una orden de un botón: si el motor tarda, no es un fallo
        static async void Hacer(Func<Task> que)
        {
            try { Refrescar(); await que(); } catch (TaskCanceledException) { Decir("El motor está ocupado con el disco: prueba otra vez en un momento."); } catch (Exception ex) { App.Log("torrent orden", ex); Decir("No se ha podido: " + ex.Message, true); }
            await Actualizar(); Refrescar();
        }
        /// añadir un magnet, enlace .torrent o archivo .torrent (instala el motor si hace falta)
        public static async void Añadir(string que)
        {
            Enganchar(); que = (que ?? "").Trim(); if (que == "") { Decir("Pega primero un enlace magnet o elige un .torrent."); return; }
            bool web = que.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || que.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!Aria2.EsMagnet(que) && !web && !File.Exists(que.Trim('"'))) { Decir("Eso no parece un magnet ni un .torrent (un magnet empieza por «magnet:?»).", true); return; }
            if (!await Instalar()) return;
            try
            {
                Decir("Añadiendo…", false, 60000); var f = await TorrentLista.Añadir(que); elegido = f.Hash; filtro = 0; if (tEnlace != null && !tEnlace.IsDisposed && tEnlace.Text.Trim() == que) tEnlace.Text = "";
                if (mensaje == "Añadiendo…") Decir(f.Estado == "info" ? "Añadido: pidiendo la lista de archivos." : f.Estado == "error" ? f.Error : "Añadido ✓", f.Estado == "error", 5000); EmpezarReloj(); await Actualizar();
            }
            catch (TaskCanceledException) { Decir("El motor está ocupado con el disco. El torrent está en la lista y empieza solo."); }
            catch (Exception ex) { App.Log("torrent añadir", ex); Decir("No se ha podido añadir: " + ex.Message, true, 15000); }
        }
        static void ElegirArchivo()
        {
            using (var d = new OpenFileDialog { Filter = "Torrents (*.torrent)|*.torrent", Multiselect = true, Title = "Elige uno o varios .torrent" }) if (d.ShowDialog(Ventana) == DialogResult.OK) foreach (var r in d.FileNames) Añadir(r);
        }
        static string PedirCarpeta(Form de, string ahora) { using (var d = new FolderBrowserDialog { Description = "Dónde se guardan los torrents", SelectedPath = ahora }) return d.ShowDialog(de) == DialogResult.OK ? d.SelectedPath : null; }
        static void AbrirRuta(string r) { try { if (!string.IsNullOrEmpty(r) && Directory.Exists(r)) Process.Start(new ProcessStartInfo("explorer.exe", Util.Arg(r)) { UseShellExecute = true }); } catch (Exception ex) { App.Log("torrent abrir carpeta", ex); } }

        static List<FichaTor> Vistas => TorrentLista.Fichas.Where(f => filtro == 0 || filtro == 2 == f.Acabado).ToList();
        static FichaTor Sel => TorrentLista.Fichas.FirstOrDefault(f => f.Hash == elegido);
        public static void Elegir(string hash) { elegido = hash; Refrescar(); }
        public static bool Confirmando => confirmar != null && confirmar == elegido && unchecked(Environment.TickCount - confirmarHasta) < 0;
        /// sin terminar: CANCELAR (segundo clic para confirmar; borra lo bajado). Terminado: QUITAR DE LA LISTA (los archivos se quedan)
        static void QuitarSel()
        {
            var f = Sel; if (f == null) return; bool borra = !f.Acabado && f.Rutas != null;
            if (borra && !Confirmando) { confirmar = f.Hash; confirmarHasta = Environment.TickCount + 5000; Decir("¿Cancelar «" + f.Nombre + "»? Se borra lo bajado. Pulsa otra vez para confirmar.", true, 5000); return; }
            confirmar = null; Hacer(async () => { bool b = await TorrentLista.Quitar(f, borra); if (elegido == f.Hash) elegido = null; Decir(borra ? "Cancelado" + (b ? " y borrado lo que había bajado." : ".") : "Quitado de la lista." + (f.Acabado ? " Los archivos siguen en su carpeta." : "")); });
        }

        // ---------- elegir archivos ----------
        class LineaTor { public string T; public override string ToString() => T; }
        public static void ElegirArchivos(FichaTor f)
        {
            var m = TorrentLista.Meta(f); if (m == null) { Decir("No encuentro el .torrent de ese: vuelve a añadirlo.", true); return; }
            if (Elige != null && !Elige.IsDisposed) Elige.Close();
            const int w = 620, h = 520; string dir = f.Dir; bool empezada = f.Rutas != null, listo = false; var v = VentanaHerr.Nueva("Qué bajar", w, h, null2, () => true); Elige = v; v.Controls.OfType<Button>().First().Click += (s, e) => v.Close(); v.VisibleChanged += (s, e) => { if (listo && !v.Visible && !v.IsDisposed) v.BeginInvoke((Action)v.Close); };
            var total = VentanaHerr.Texto("", 16, h - 86, w - 32, 32, 9, Claro, FontStyle.Bold); var donde = VentanaHerr.Texto("", 16, 80, w - 160, 18, 8.5, VentanaHerr.Gris); v.Controls.Add(VentanaHerr.Texto(f.Nombre, 16, 56, w - 32, 20, 10, Color.White, FontStyle.Bold));
            var cl = new CheckedListBox { Location = new Point(16, 136), Size = new Size(w - 32, h - 230), BackColor = Tema.F, ForeColor = Claro, BorderStyle = BorderStyle.FixedSingle, CheckOnClick = true, IntegralHeight = false, Font = G.Fnt("Arial", 9), HorizontalScrollbar = true };
            var sel = f.Sel == null ? null : new HashSet<int>(f.Sel); cl.BeginUpdate(); for (int i = 0; i < m.Archivos.Count; i++) cl.Items.Add(new LineaTor { T = $"{Util.Tam(m.Archivos[i].Tam),10}   {m.Archivos[i].Ruta}" }, sel == null || sel.Contains(i + 1)); cl.EndUpdate();
            Button bajar = null; bool cambiando = false;
            void Cuenta()
            {
                if (cambiando) return; long q = cl.CheckedIndices.Cast<int>().Sum(i => m.Archivos[i].Tam); int n = cl.CheckedIndices.Count; var no = n == 0 ? "Marca al menos un archivo." : TorrentLista.NoCabe(dir, Math.Max(0, q - (empezada ? f.Hecho : 0)), f);
                donde.Text = "Se guarda en " + dir; total.Text = no != "" ? no : $"{n} de {m.Archivos.Count} archivos · {Util.Tam(q)} · te quedarán {Util.Tam(Math.Max(0, TorrentLista.Libre(dir) - q))} libres"; total.ForeColor = no != "" ? Rojo : Verde; HBoton.Marcar(bajar, no == "", no != ""); bajar.Tag = no == "";
            }
            void Todos(bool si) { cambiando = true; cl.BeginUpdate(); for (int i = 0; i < cl.Items.Count; i++) cl.SetItemChecked(i, si); cl.EndUpdate(); cambiando = false; Cuenta(); }
            bajar = HBoton.Nuevo("BAJAR", w - 176, h - 46, 160, 32, () => { if (!(bajar.Tag is true)) return; var l = cl.CheckedIndices.Cast<int>().Select(i => i + 1).ToList(); v.Close(); Hacer(() => TorrentLista.Elegido(f, l, dir)); }, 10);
            var otra = HBoton.Nuevo("OTRA CARPETA", w - 136, 78, 120, 24, () => { var c = PedirCarpeta(v, dir); if (c != null) { dir = c; Cuenta(); } }, 8); otra.Visible = !empezada;
            v.Controls.AddRange(new Control[] { donde, total, cl, bajar, otra, HBoton.Nuevo("TODO", 16, 106, 80, 24, () => Todos(true), 8.5), HBoton.Nuevo("NADA", 104, 106, 80, 24, () => Todos(false), 8.5), HBoton.Nuevo("AHORA NO", 16, h - 46, 120, 32, () => v.Close(), 9) });
            cl.ItemCheck += (s, e) => { if (!cambiando) v.BeginInvoke((Action)Cuenta); }; Cuenta(); VentanaHerr.Colocar(v);
            if (Ventana != null && Ventana.Visible) { v.Owner = Ventana; v.Location = new Point(Ventana.Left + (Ventana.Width - v.Width) / 2, Ventana.Top + (Ventana.Height - v.Height) / 2); }
            v.Disposed += (s, e) => { if (Elige == v) Elige = null; }; v.Show(); listo = true; try { Tema.Transparentar(); } catch (Exception ex) { App.Log("torrent elegir", ex); }
        }
        static void null2(Graphics g) { }

        public static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; if (Ventana.InvokeRequired) { try { Ventana.BeginInvoke((Action)Refrescar); } catch (InvalidOperationException) { } return; }
            var l = TorrentLista.Fichas; var f = Sel; int ac = l.Count(x => x.Acabado); scroll = Math.Max(0, Math.Min(scroll, Vistas.Count * FilaH - (YD - YL - 8))); foreach (var (b, si) in marcas) HBoton.Marcar(b, si());
            bFiltro[0].Text = $"TODOS ({l.Count})"; bFiltro[1].Text = $"SIN ACABAR ({l.Count - ac})"; bFiltro[2].Text = $"ACABADOS ({ac})"; for (int i = 0; i < 3; i++) HBoton.Marcar(bFiltro[i], filtro == i && !opciones.Visible); HBoton.Marcar(bOpciones, opciones.Visible);
            bPausar.Text = f == null ? "PAUSAR" : f.Estado == "elegir" ? "ELEGIR…" : f.Acabado ? "NO COMPARTIR" : f.Activo ? "PAUSAR" : f.Estado == "error" ? "REINTENTAR" : "SEGUIR"; HBoton.Marcar(bPausar, f?.Estado == "elegir", f == null || f.Empezando || f.Acabado && !f.Comparte);
            HBoton.Marcar(bAbrirSel, false, f == null); HBoton.Marcar(bArchivos, false, f == null || f.Total == 0 || f.Archivos < 2 && f.Rutas != null); HBoton.Marcar(bComprobar, false, f == null || f.Rutas == null || f.Comprobando || f.Empezando);
            bool cancela = f != null && !f.Acabado && f.Rutas != null, seguro = cancela && Confirmando; HBoton.Marcar(bQuitar, seguro, f == null); bQuitar.Text = seguro ? "¿SEGURO? OTRA VEZ" : cancela ? "CANCELAR DESCARGA" : "QUITAR DE LA LISTA";
            bMotor.Visible = !Aria2.Hay; HBoton.Marcar(bMotor, Aria2.Instalando); Ventana.Invalidate(); lista.Invalidate();
        }

        public static void CerrarTodo()
        {
            reloj?.Dispose(); reloj = null; if (Elige != null && !Elige.IsDisposed) Elige.Close();
            if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; Ventana.Close(); Ventana?.Dispose(); } Ventana = null;
        }
        /// al salir del programa: guarda lo que va a medias y cierra aria2
        public static void Parar() { CerrarTodo(); TorrentLista.Guardar(); Aria2.Parar(); }

        // ---------- pintar ----------
        static string Falta(double s) => s < 60 ? $"{Math.Max(1, (int)s)} s" : s < 3600 ? $"{(int)s / 60} min" : s < 86400 ? $"{(int)s / 3600} h {(int)s % 3600 / 60} min" : s < 86400 * 60 ? $"{(int)(s / 86400)} días y {(int)(s % 86400 / 3600)} h" : "muchísimo";
        // la etiqueta de la derecha
        static (string, Color) Etiqueta(FichaTor f)
        {
            if (f.Empezando) return ("EMPEZANDO…", Tema.TC(255)); if (f.Comprobando) return ("COMPROBANDO", Tema.TC(255));
            switch (f.Estado)
            {
                case "error": return ("HA FALLADO", Rojo); case "sitio": return ("FALTA SITIO", Ambar); case "pausa": return ("EN PAUSA", VentanaHerr.Gris); case "elegir": return ("ELIGE QUÉ BAJAR", Ambar); case "info": return ("PIDIENDO DATOS…", Tema.TC(255));
                case "hecho": return (f.Comparte ? "✔ COMPARTIENDO" : "✔ ACABADO", Verde);
                default: return f.Vel > 0 ? (Util.Tam(f.Vel) + "/s", Verde) : TorrentLista.Ocupado ? ("ESCRIBIENDO…", Ambar) : f.Conexiones > 0 ? ("ESPERANDO DATOS…", Tema.TC(255)) : ("BUSCANDO GENTE…", Tema.TC(255));
            }
        }
        /// qué está pasando con este, en cristiano
        public static string Explica(FichaTor f)
        {
            if (f.Comprobando) return "Repasando lo que ya hay en el disco" + (f.Comprobado > 0 && f.Total > 0 ? $": {100.0 * f.Comprobado / f.Total:0} %." : ". Con archivos grandes tarda unos minutos.");
            switch (f.Estado)
            {
                case "error": return "Ha fallado: " + f.Error.TrimEnd('.') + (f.Total > 0 && f.Rutas == null ? ". Con ARCHIVOS… puedes cambiar de carpeta." : ". Pulsa REINTENTAR" + (f.Hecho > 0 ? ": lo que ya tenías no se pierde." : ".")); case "sitio": return f.Error; case "elegir": return f.Archivos > 1 ? $"Trae {f.Archivos} archivos. Pulsa ELEGIR para decir cuáles quieres y dónde." : TorrentLista.NoCabe(f.Dir, f.Quiere, f) is string n && n != "" ? n : "Pulsa ELEGIR para empezar.";
                case "pausa": return "En pausa. Lo bajado está guardado."; case "info": return f.SinNadie > 90 ? "Nadie contesta todavía. Si el enlace es viejo, puede que ya no lo tenga nadie. Lo sigo intentando." : "Pidiendo la lista de archivos a la gente que lo tiene. Puede tardar un par de minutos.";
                case "hecho": return f.Comparte ? "Terminado. Lo estás compartiendo con los demás: puedes usarlo ya." : "Terminado. Está en su carpeta.";
                default: return f.Vel > 0 ? f.Media > 0 ? "Falta " + Falta((f.Quiere - f.Hecho) / f.Media) + "." : "Bajando." : TorrentLista.Ocupado ? "Escribiendo en el disco. Sigue bajando." : f.Conexiones > 0 ? "Hay gente conectada, pero ahora mismo nadie manda nada. Suele arrancar solo." : f.SinNadie > 90 ? "No encuentro a nadie que lo tenga ahora mismo. Lo sigo intentando; prueba también a otra hora." : "Buscando a gente que lo tenga.";
            }
        }
        static StringFormat Corta() => new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        static void Pintar(Graphics g)
        {
            using (var fe = G.FntP("Arial", 9, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var ac = new SolidBrush(Tema.TC(255))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var cl = new SolidBrush(Claro)) using (var sf = Corta())
            using (var sr = new StringFormat { Trimming = StringTrimming.EllipsisPath, FormatFlags = StringFormatFlags.NoWrap })
            {
                if (Tema.ConMarco) using (var fo = new SolidBrush(Color.FromArgb(215, Tema.F))) { g.FillRectangle(fo, 16, YD, TW - 32, 86); g.FillRectangle(fo, 12, TH - 60, TW - 24, 52); g.FillRectangle(fo, 12, 54, 340, 20); g.FillRectangle(fo, 12, 117, 532, 24); }
                g.DrawString("PEGA UN MAGNET, O SUELTA AQUÍ UN .TORRENT", fe, ac, 16, 56); g.DrawString("SE GUARDA EN", fe, ac, 16, 121); var dir = Aria2.Carpeta(); long li = TorrentLista.Libre(dir); g.DrawString(dir, fp, cl, new RectangleF(118, 121, 290, 16), sr); if (li >= 0) g.DrawString(Util.Tam(li) + " libres", fp, gr, 420, 121);
                var f = Sel; using (var pen = new Pen(Tema.TC(90), 1)) { g.DrawRectangle(pen, 16, YD, TW - 32, 86); g.DrawLine(pen, 12, TH - 32, TW - 12, TH - 32); }
                if (f == null) g.DrawString(TorrentLista.Fichas.Count == 0 ? "Úsalo para cosas legales: lo que bajas también lo compartes mientras baja." : "Pulsa uno de la lista para ver cómo va.", fp, gr, 26, YD + 34);
                else
                {
                    g.DrawString(Explica(f), fe, cl, new RectangleF(26, YD + 8, 440, 32), new StringFormat { Trimming = StringTrimming.EllipsisCharacter });
                    var s = f.Activo ? $"{f.Conexiones} {(f.Conexiones == 1 ? "conectado" : "conectados")}, {f.Semillas} {(f.Semillas == 1 ? "lo tiene" : "lo tienen")} entero" : ""; if (f.Subido > 0) s += (s != "" ? "  ·  " : "") + "compartido " + Util.Tam(f.Subido); if (f.Subida > 0) s += $"  ·  ↑ {Util.Tam(f.Subida)}/s";
                    g.DrawString(s, fp, gr, new RectangleF(26, YD + 45, 440, 16), sf); g.DrawString(f.Dir + (f.Sel != null ? $"  ·  {f.Sel.Count} de {f.Archivos} archivos" : f.Archivos > 1 ? $"  ·  {f.Archivos} archivos" : ""), fp, gr, new RectangleF(26, YD + 63, 440, 16), sf);
                    // la gráfica de los últimos 2 minutos
                    float gx = 490, gy = YD + 24, gw = 244, gh = 54; long mx = Math.Max(1, f.Historia.DefaultIfEmpty(0).Max()); g.DrawString("ÚLTIMOS 2 MIN" + (mx > 1 ? "  ·  máximo " + Util.Tam(mx) + "/s" : ""), fp, gr, gx - 2, YD + 7);
                    using (var fo = new SolidBrush(Tema.TC(35))) g.FillRectangle(fo, gx, gy, gw, gh);
                    if (f.Historia.Count > 1 && mx > 1)
                    {
                        var p = f.Historia.Select((q, i) => new PointF(gx + gw * (120 - f.Historia.Count + i) / 119f, gy + gh - (gh - 4) * q / mx)).ToList(); using (var li2 = new Pen(ac.Color, 1.6f)) g.DrawLines(li2, p.ToArray());
                        p.Insert(0, new PointF(p[0].X, gy + gh)); p.Add(new PointF(p[p.Count - 1].X, gy + gh)); using (var re = new SolidBrush(Color.FromArgb(70, ac.Color))) g.FillPolygon(re, p.ToArray());
                    }
                }
                var t = Frase(out var c); using (var b = new SolidBrush(c)) g.DrawString(t, fe, b, new RectangleF(16, TH - 56, Aria2.Hay ? TW - 32 : 560, 18), sf);
                long ve = TorrentLista.Fichas.Sum(x => x.Vel), su = TorrentLista.Fichas.Sum(x => x.Subida); g.DrawString($"↓ {Util.Tam(ve)}/s    ↑ {Util.Tam(su)}/s" + (App.Aj.TorLimite > 0 ? $"    ·    límite de bajada {Util.Tam(App.Aj.TorLimite * 1024.0)}/s" : "") + (Aria2.Hay ? $"    ·    motor aria2 {Aria2.Version}" : "    ·    motor sin instalar"), fp, gr, 16, TH - 24);
            }
        }
        static void PintarLista(Graphics g)
        {
            g.ScaleTransform(App.K, App.K); g.TextRenderingHint = TextRenderingHint.AntiAlias; float W = lista.Width / App.K, H = lista.Height / App.K; var v = Vistas;
            using (var fn = G.FntP("Arial", 9.5, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var fb = G.FntP("Arial", 8.5, FontStyle.Bold)) using (var cl = new SolidBrush(Claro)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ac = new SolidBrush(Tema.TC(255)))
            using (var se = new SolidBrush(Tema.TC(50))) using (var fo = new SolidBrush(Tema.TC(40))) using (var pen = new Pen(Tema.TC(80), 1)) using (var sf = Corta()) using (var de = new StringFormat { Alignment = StringAlignment.Far })
            {
                if (v.Count == 0)
                    using (var f1 = G.FntP("Arial Black", 13)) using (var c = new StringFormat { Alignment = StringAlignment.Center })
                    { g.DrawString(filtro == 2 ? "NADA ACABADO TODAVÍA" : "NADA BAJANDO", f1, ac, W / 2, H / 2 - 34, c); g.DrawString("pega un enlace magnet arriba y pulsa AÑADIR,\no suelta un archivo .torrent encima de esta ventana o del panel", fp, gr, W / 2, H / 2 - 6, c); }
                for (int i = 0; i < v.Count; i++)
                {
                    float y = i * FilaH - scroll; if (y + FilaH < 0 || y > H) continue; var f = v[i]; if (f.Hash == elegido) g.FillRectangle(se, 1, y + 1, W - 2, FilaH - 2);
                    var (et, c) = Etiqueta(f); using (var b = new SolidBrush(c))
                    {
                        g.DrawString(f.Nombre, fn, cl, new RectangleF(10, y + 7, W - 170, 18), sf); g.DrawString(et, fb, b, W - 10, y + 8, de); g.FillRectangle(fo, 10, y + 29, W - 20, 8);
                        double pa = f.Comprobando && f.Total > 0 ? f.Comprobado / (double)f.Total : f.Parte; g.FillRectangle(b, 10, y + 29, (float)((W - 20) * pa), 8);
                    }
                    var d = f.Total == 0 ? "todavía no se sabe cuánto ocupa" : f.Acabado ? Util.Tam(f.Quiere) + "  ·  " + new DateTime(f.Fecha, DateTimeKind.Utc).ToLocalTime().ToString("d MMM, HH:mm", new System.Globalization.CultureInfo("es-ES")) : f.Estado == "elegir" ? Util.Tam(f.Total) : $"{Util.Tam(f.Hecho)} de {Util.Tam(f.Quiere)}  ·  {f.Parte * 100:0.0} %" + (f.Vel > 0 && f.Media > 0 ? "  ·  falta " + Falta((f.Quiere - f.Hecho) / f.Media) : "");
                    g.DrawString(d, fp, gr, new RectangleF(10, y + 41, W - 20, 16), sf); g.DrawLine(pen, 6, y + FilaH - 1, W - 6, y + FilaH - 1);
                }
                using (var p2 = new Pen(Tema.TC(120), 1)) g.DrawRectangle(p2, 0, 0, W - 1, H - 1);
            }
        }
    }
}
