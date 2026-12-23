// =====================================================================
//  Hablar con el personaje (botón «Hablar», c00lgui:hablar): escribirle o hablarle y que conteste a su manera. La IA es Nucleo\Cerebro.cs.
//  - De momento solo hablan SeaDrive y c00lgui (Cerebro.ConIa): con otra skin, la ventana ofrece cambiar a una de ellas.
//  - Con SeaDrive la ventana es la página «HowTo» (HablarHowTo.cs, `how`); con las demás, la normal de abajo. Se cambia de una a otra sola (Rehacer).
//  - Se habla con la skin puesta; al cambiar de skin, cambia la charla (cada una tiene la suya). Lo que dice sale también en su bocadillo.
//  - 🎤 = graba (Micro.Llega) hasta que te callas y lo pasa a texto con la IA de subtítulos (Whisper, extensión «subs»). Nada sale del PC.
//  - Las burbujas se pintan a mano (ListaCharla). La charla no se guarda: se va al cerrar c00lgui o con EMPEZAR DE NUEVO.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public static class Hablar
    {
        const int DW = 620, YL = 140; static int DH = 640;
        public static Form Ventana; static bool saliendo; static ListaCharla lista; static System.Windows.Forms.Panel caja; public static TextBox Texto; static Button bEnviar, bMicro, bNuevo, bInst; static Timer reloj; static string skin = ""; static bool estabaLista;
        static readonly Color Ambar = Color.FromArgb(255, 200, 90), Verde = Color.FromArgb(90, 225, 130);
        static VentanaPanel P => App.Panel; static PaginaHowTo how; public static PaginaHowTo HowTo => how; static Button bSea, bCool; static bool DeSea => (P?.SkinNombre ?? "") == "SeaDrive"; static bool Viva => Ventana != null && !Ventana.IsDisposed;
        public static string Skin => skin;

        public static void Mostrar()
        {
            if (Viva && DeSea != (how != null)) Rehacer();
            if (!Viva && DeSea)
            {
                var wa = (P != null ? Screen.FromControl(P) : Screen.PrimaryScreen).WorkingArea; saliendo = false; how = new PaginaHowTo(Math.Max(480, Math.Min(620, (int)(wa.Height / App.K) - 4))); var f = how; Texto = how.Texto; f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; f.Hide(); } }; Enganchar(f);
            }
            if (!Viva)
            {
                saliendo = false; DH = Math.Max(480, Math.Min(640, (int)((P != null ? Screen.FromControl(P) : Screen.PrimaryScreen).WorkingArea.Height / App.K) - 4)); var f = VentanaHerr.Nueva("Hablar", DW, DH, Pintar, () => saliendo);
                bNuevo = HBoton.Nuevo("EMPEZAR DE NUEVO", DW - 166, 58, 150, 28, Nuevo, 8); f.Controls.Add(bNuevo);
                lista = new ListaCharla { Location = new Point(14, YL), Size = new Size(DW - 28, DH - YL - 92) }; f.Controls.Add(lista);
                bInst = HBoton.Nuevo("", (DW - 28) / 2 - 150, 200, 300, 40, Instalar, 10); lista.Controls.Add(bInst);
                caja = new System.Windows.Forms.Panel { Location = new Point(14, DH - 82), Size = new Size(DW - 28 - 52 - 112, 46), BackColor = Tema.TC(255), Padding = new Padding(1) };
                var den = new System.Windows.Forms.Panel { Dock = DockStyle.Fill, BackColor = Tema.F, Padding = new Padding(6, 5, 6, 3) }; Texto = new TextBox { Dock = DockStyle.Fill, Multiline = true, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 10), MaxLength = 1000 };
                Texto.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; Enviar(); } }; den.Click += (s, e) => Texto.Focus(); den.Controls.Add(Texto); caja.Controls.Add(den); f.Controls.Add(caja);
                bMicro = HBoton.Nuevo("", DW - 14 - 108 - 52, DH - 82, 46, 46, Micro_, 12); bMicro.Paint += PintarMicro; f.Controls.Add(bMicro); bEnviar = HBoton.Nuevo("ENVIAR", DW - 14 - 108, DH - 82, 108, 46, () => { if (Cerebro.Pensando) Cerebro.Callar(); else Enviar(); }, 9.5); f.Controls.Add(bEnviar);
                bSea = HBoton.Nuevo("HABLAR CON SEADRIVE", (DW - 28) / 2 - 150, 150, 300, 40, () => P?.SkinDesdeBandeja("SeaDrive"), 10); bCool = HBoton.Nuevo("HABLAR CON C00LGUI", (DW - 28) / 2 - 150, 200, 300, 40, () => P?.SkinDesdeBandeja("c00lgui"), 10); lista.Controls.Add(bSea); lista.Controls.Add(bCool);
                Enganchar(f);
            }
            CambiarSkin(); Ventana.Show(); Ventana.Activate(); Texto.Focus(); if (Cerebro.Lista && Cerebro.Habla(skin) && !Cerebro.Jugando) _ = Cerebro.Arrancar();   // que se vaya despertando mientras escribes
        }
        static void Enganchar(Form f)
        {
            reloj = new Timer { Interval = 250 }; reloj.Tick += (s, e) => Tic(); reloj.Start(); var rel = reloj; Cerebro.Cambio += Refrescar; f.Disposed += (s, e) => { rel.Dispose(); Cerebro.Cambio -= Refrescar; PararMicro(); if (Ventana == f) Ventana = null; }; f.VisibleChanged += (s, e) => { if (!f.Visible) PararMicro(); };
            Ventana = f; VentanaHerr.Colocar(f); skin = ""; Cerebro.EnPantalla = h => { var p = App.Panel; if (p == null || p.IsDisposed || !p.InvokeRequired) return h(); var t = new TaskCompletionSource<bool>(); p.BeginInvoke((Action)(async () => { try { await h(); t.TrySetResult(true); } catch (Exception ex) { t.TrySetException(ex); } })); return t.Task; };
        }
        // de la página de SeaDrive a la ventana normal, o al revés: en el mismo sitio
        static void Rehacer() { var v = Ventana; var c = new Point(v.Left + v.Width / 2, v.Top); bool se = v.Visible; saliendo = true; how = null; try { v.Close(); v.Dispose(); } catch { } Ventana = null; saliendo = false; if (!se) return; Mostrar(); if (Ventana.Left > -4000) { var wa = Screen.FromPoint(c).WorkingArea; Ventana.Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - Ventana.Width, c.X - Ventana.Width / 2)), Math.Max(wa.Top, Math.Min(wa.Bottom - Ventana.Height, c.Y))); } }
        static void Abajo() { if (how != null) how.AlFinal(); else lista.AlFinal(); }
        public static void AlFrente() { if (Viva && Ventana.Visible) { Ventana.Activate(); Texto.Focus(); } }
        public static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("hablar", ex); } }
        /// algo que dice ella sin pasar por la IA
        public static void Suelta(string t) { if (Cerebro.Pensando || string.IsNullOrEmpty(t)) return; Cerebro.Charla(skin).Add(new Cerebro.Linea { Texto = t, Local = true }); Refrescar(); Abajo(); }
        public static void Ayuda() => Suelta("Lo que hago, si me lo pides: poner, parar o pasar música. Subir o bajar el volumen. Bajar canciones y vídeos. Buscar en YouTube. Abrir las herramientas y los botones del panel. Cambiar de skin. Guardar un clip. Acordarme de tu nombre. Mandarte dibujos. Lo que no hago: borrar, comprar, instalar ni apagarte el PC. De nada.");
        /// lo que dice el panel al abrirla
        public static string Frase => !Cerebro.Habla(P?.SkinNombre ?? "") ? "Yo todavía no sé hablar. De momento hablan SeaDrive y c00lgui." : !Cerebro.Lista ? "Para hablar conmigo hay que bajar la IA. Es una vez y es gratis." : Cerebro.Jugando ? "Estás jugando: hablamos cuando cierres el juego." : Cerebro.Charla(skin).LastOrDefault(x => !x.Tuya && !x.Mal && x.Texto != "")?.Texto ?? "Dime.";
        public static void CerrarTodo() { Cerebro.Cancelar(); Cerebro.Parar(); if (Viva) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; how = null; }
        static void CambiarSkin()
        {
            var s = P?.SkinNombre ?? ""; if (s == skin || !App.Skins.ContainsKey(s)) { Refrescar(); return; } if (Cerebro.Pensando) Cerebro.Callar(); skin = s; Saludo(); Refrescar(); Abajo();
        }
        static void Saludo() { var l = Cerebro.Charla(skin); if (l.Count == 0 && Cerebro.Habla(skin) && App.Skins[skin].Hola.Count > 0) l.Add(new Cerebro.Linea { Texto = App.Azar(App.Skins[skin].Hola).Replace("{usuario}", Estilo.PcUsuario) }); }
        public static void Nuevo() { Cerebro.Callar(); Cerebro.Olvidar(skin); Saludo(); Refrescar(); Abajo(); Texto.Focus(); }
        public static string TextoInstalar { get { var e = Extensiones.De("charla"); return Extensiones.EnCurso(e) || Extensiones.EnCola(e) ? "CANCELAR" : (Cerebro.UltimoError != "" ? "REINTENTAR" : "BAJAR LA IA") + $" ({Cerebro.Mb / 1000.0:0.0} GB)"; } }
        public static void Instalar() { var e = Extensiones.De("charla"); if (Extensiones.EnCurso(e) || Extensiones.EnCola(e)) Extensiones.Cancelar(e); else Extensiones.Instalar(e); Refrescar(); }
        public static string Estado()
        {
            if (!Cerebro.Lista || !Cerebro.Habla(skin)) return ""; if (Grabando) return "Te escucho… Cállate un momento y te contesto."; if (oyendo) return "Entendiendo lo que has dicho…"; if (Cerebro.Pensando) return Cerebro.Listo ? "Está escribiendo…" : "Despertando… (la primera vez tarda un poco)";
            if (Cerebro.Jugando) return "Estás jugando: hablamos cuando cierres el juego."; string o = how != null ? "a" : "o"; return Cerebro.Listo ? "Despiert" + o : Cerebro.Vivo ? "Despertando…" : "Dormid" + o + ": se despierta al hablarle";
        }
        static string estadoEra = "";
        static void Tic()
        {
            if (!Viva || !Ventana.Visible) return; if ((P?.SkinNombre ?? "") != skin && P != null && !P.Ocupado) { if (DeSea != (how != null)) { if (Cerebro.Pensando) Cerebro.Callar(); Rehacer(); return; } CambiarSkin(); } if (Cerebro.Lista != estabaLista || Cerebro.Instalando || Extensiones.EnCola(Extensiones.De("charla"))) Refrescar();
            if (Cerebro.Pensando) lista?.Invalidate(); var es = Estado(); if (es != estadoEra) { estadoEra = es; Refrescar(); } if (Grabando) { if (how == null) bMicro.Invalidate(); VerSilencio(); }
        }
        static void Refrescar()
        {
            if (!Viva) return; bool li = estabaLista = Cerebro.Lista; if (how != null) { how.Refrescar(); return; } bool ha = Cerebro.Habla(skin); bSea.Visible = bCool.Visible = !ha; bInst.Visible = ha && !li; li &= ha; bNuevo.Visible = caja.Visible = bMicro.Visible = bEnviar.Visible = li;
            bInst.Text = TextoInstalar;
            bEnviar.Text = Cerebro.Pensando ? "PARAR" : "ENVIAR"; HBoton.Marcar(bMicro, Grabando); caja.BackColor = Tema.TC(255); caja.Controls[0].BackColor = Texto.BackColor = Tema.F; lista.BackColor = Tema.F; lista.Medir(); Ventana.Invalidate();
        }

        // ---------- hablar ----------
        public static void Enviar() { var t = Texto.Text.Trim(); if (t == "" || Cerebro.Pensando || !Cerebro.Lista || !Cerebro.Habla(skin)) return; Texto.Clear(); _ = Decir(t); }
        public static async Task Decir(string t)
        {
            if (Cerebro.Pensando) return; var s = skin; var l = Cerebro.Charla(s); l.Add(new Cerebro.Linea { Tuya = true, Texto = t }); var tarea = Cerebro.Contestar(s, out var r); if (!l.Contains(r)) l.Add(r); Refrescar(); Abajo();
            r.Cambia = () => { try { if (Viva && s == skin) Ventana.BeginInvoke((Action)(() => { if (!Viva || s != skin) return; bool fin = how != null ? how.EnElFinal : lista.EnElFinal; if (how != null) how.Medir(); else lista.Medir(); if (fin) Abajo(); })); } catch (InvalidOperationException) { } };
            var res = await tarea; if (res != null) { r.Texto = res; if (how != null && (r.Dibujo == "patitas" || r.Dibujo == "risa")) how.Alegre(3000); if (P != null && !P.IsDisposed && !P.Escondido && P.SkinNombre == s && !P.Ocupado) P.DecirFijo(res); }
            else { if (r.Texto == "") { r.Mal = true; r.Texto = Cerebro.Problema; } }
            if (Viva) { Refrescar(); if (s == skin) Abajo(); }
        }

        // ---------- el micro ----------
        public static bool Grabando { get; private set; } static bool oyendo; static MemoryStream voz; static int hablo, desde; static float fondo;
        public static void PulsarMicro() => Micro_();
        static void Micro_()
        {
            if (Grabando) { _ = Entender(); return; } if (oyendo || Cerebro.Pensando) return;
            if (!Subs.Lista) { Cerebro.Charla(skin).Add(new Cerebro.Linea { Mal = true, Texto = "Para hablarme con la voz falta «IA: subtítulos». Se baja en Ajustes > Descargas." }); Refrescar(); Abajo(); return; }
            voz = new MemoryStream(); hablo = 0; fondo = 0.02f; desde = Environment.TickCount; Micro.Llega += Llega; if (!Micro.Usar("charla", true)) { PararMicro(); Cerebro.Charla(skin).Add(new Cerebro.Linea { Mal = true, Texto = Micro.Problema }); Refrescar(); Abajo(); return; } Grabando = true; Refrescar();
        }
        static void Llega(byte[] b) { var v = voz; if (v == null) return; lock (v) if (v.Length < Micro.Hz * 2 * 28) v.Write(b, 0, b.Length); }
        static void PararMicro() { Micro.Llega -= Llega; Micro.Usar("charla", false); Grabando = false; }
        // se acaba solo: 1,3 s callado después de hablar, 7 s sin decir nada o 28 s en total
        static void VerSilencio()
        {
            int t = Environment.TickCount; if (Micro.Nivel > Math.Max(0.06f, fondo * 3)) hablo = t | 1; else fondo = fondo * 0.9f + Micro.Nivel * 0.1f;
            if (hablo != 0 && t - hablo > 1300 || t - desde > 28000) _ = Entender(); else if (hablo == 0 && t - desde > 7000) { PararMicro(); Cerebro.Charla(skin).Add(new Cerebro.Linea { Mal = true, Texto = Micro.Mudo ? "El micro está en silencio: mira la privacidad de Windows o elige otro en «Comandos de voz»." : "No te he oído nada." }); Refrescar(); Abajo(); }
        }
        static async Task Entender()
        {
            var v = voz; PararMicro(); voz = null; if (v == null) return; byte[] b; lock (v) b = v.ToArray(); oyendo = true; Refrescar(); string t = ""; try { t = await Task.Run(() => Oir(b)); } catch (Exception ex) { App.Log("hablar oir", ex); } oyendo = false; if (!Viva) return;
            if (t == "") { Cerebro.Charla(skin).Add(new Cerebro.Linea { Mal = true, Texto = "No te he entendido. Prueba otra vez, más cerca del micro." }); Refrescar(); Abajo(); } else if (Cerebro.Pensando) Texto.Text = t; else await Decir(t);
        }
        /// audio (16 kHz mono) → texto, con la IA de subtítulos
        public static string Oir(byte[] pcm)
        {
            if (pcm.Length < Micro.Hz / 2) return ""; int pico = 0; for (int i = 0; i + 1 < pcm.Length; i += 2) pico = Math.Max(pico, Math.Abs((int)BitConverter.ToInt16(pcm, i))); if (pico < 500) return "";   // en silencio, Whisper se inventa un «Gracias.»
            var ff = Subs.Ff(); var mo = Subs.Modelos.Reverse().FirstOrDefault(Subs.HayModelo) ?? Subs.Modelos[0]; var id = "charla_" + Guid.NewGuid().ToString("N").Substring(0, 8); string wav = Path.Combine(Path.GetTempPath(), id + ".wav"), sal = Path.Combine(Subs.Dir, id + ".json"); const int T = 30 * 32000;
            try
            {
                using (var w = new BinaryWriter(File.Create(wav))) { w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + T); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(T); int n = Math.Min(T, pcm.Length); w.Write(pcm, 0, n); w.Write(new byte[T - n]); }
                var psi = new ProcessStartInfo(ff, Util.Args(new List<string> { "-y", "-nostdin", "-hide_banner", "-loglevel", "error", "-i", wav, "-af", $"asetnsamples=n=1600,whisper=model={mo.Archivo}:language=es:queue=30:format=json:destination={id}.json", "-f", "null", "-" })) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Subs.Dir };
                using (var p = Process.Start(psi)) if (!p.WaitForExit(60000)) { p.Kill(); return ""; }
                if (!File.Exists(sal)) return ""; var js = new System.Web.Script.Serialization.JavaScriptSerializer(); var l = new List<string>(); foreach (var x in File.ReadAllLines(sal, Encoding.UTF8)) try { var t = (D.Str(D.Get(D.Dic(js.DeserializeObject(x)), "text")) ?? "").Trim(); if (t != "" && "[(♪*".IndexOf(t[0]) < 0 && t.IndexOf("amara.org", StringComparison.OrdinalIgnoreCase) < 0) l.Add(t); } catch (ArgumentException) { }
                return string.Join(" ", l).Trim();
            }
            finally { foreach (var f in new[] { wav, sal }) try { File.Delete(f); } catch { } }
        }
        static void PintarMicro(object s, PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; float k = App.K, cx = bMicro.Width / 2f, cy = bMicro.Height / 2f - 2 * k; var c = bMicro.ForeColor;
            using (var b = new SolidBrush(c)) using (var p = new Pen(c, 2 * k)) { G_Redondo(g, b, new RectangleF(cx - 4 * k, cy - 11 * k, 8 * k, 15 * k), 4 * k); g.DrawArc(p, cx - 8 * k, cy - 8 * k, 16 * k, 16 * k, 0, 180); g.DrawLine(p, cx, cy + 8 * k, cx, cy + 13 * k); g.DrawLine(p, cx - 5 * k, cy + 13 * k, cx + 5 * k, cy + 13 * k); }
            if (Grabando) using (var b = new SolidBrush(Verde)) { float h = (bMicro.Height - 4 * k) * Math.Min(1, Micro.Nivel * 2); g.FillRectangle(b, 2 * k, bMicro.Height - 2 * k - h, 4 * k, h); }
        }
        static void G_Redondo(Graphics g, Brush b, RectangleF r, float q) { using (var p = new GraphicsPath()) { float d = q * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); g.FillPath(b, p); } }

        // ---------- dibujo ----------
        static void Pintar(Graphics g)
        {
            using (var fo = new SolidBrush(Color.FromArgb(215, Tema.F))) using (var fn = G.FntP("Arial", 13, FontStyle.Bold)) using (var fp = G.FntP("Arial", 9)) using (var fg = G.FntP("Arial", 8.5)) using (var bl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ve = new SolidBrush(Cerebro.Jugando ? Ambar : Cerebro.Listo ? Verde : VentanaHerr.Gris)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.FillRectangle(fo, 10, 52, DW - 20, 84); var im = App.Skins.ContainsKey(skin) ? VentanaGrande.FotoDe(skin) : null; if (im != null) { float s = Math.Min(76f / im.Width, 76f / im.Height); g.DrawImage(im, 18 + (76 - im.Width * s) / 2, 56 + (76 - im.Height * s) / 2, im.Width * s, im.Height * s); }
                g.DrawString(skin, fn, bl, new RectangleF(104, 60, DW - 104 - 180, 24), sf); g.DrawString(Estado(), fp, ve, new RectangleF(106, 86, DW - 130, 18), sf); g.DrawString(App.Skins.TryGetValue(skin, out var k) ? k.Sub : "", fg, gr, new RectangleF(106, 106, DW - 130, 16), sf);
                g.FillRectangle(fo, 10, DH - 32, DW - 20, 22); g.DrawString(!Cerebro.Habla(skin) ? "" : Cerebro.Lista ? "Intro = enviar. Es una IA en tu PC: se inventa cosas a veces. Nada sale a internet ni se guarda." : "Se baja una vez. Luego funciona sin internet y gratis.", fg, gr, new RectangleF(16, DH - 28, DW - 32, 16), sf);
            }
        }

        public class ListaCharla : System.Windows.Forms.Panel
        {
            readonly List<(float y, float h, float w)> sitio = new List<(float, float, float)>(); float total;
            public ListaCharla() { AutoScroll = true; DoubleBuffered = true; ResizeRedraw = true; BackColor = Tema.F; }
            [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
            protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); try { SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { } }
            float An => (Width - SystemInformation.VerticalScrollBarWidth) / App.K; static string De(Cerebro.Linea l) => l.Texto == "" ? "…" : l.Texto;
            public bool EnElFinal => -AutoScrollPosition.Y + ClientSize.Height >= AutoScrollMinSize.Height - 30 * App.K;
            public void Medir()
            {
                sitio.Clear(); float y = 8; using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) using (var f = G.FntP("Arial", 10)) { g.TextRenderingHint = TextRenderingHint.AntiAlias; foreach (var l in Cerebro.Charla(skin).ToList()) { var s = g.MeasureString(De(l), f, (int)(An * 0.74f)); sitio.Add((y, s.Height + 14, s.Width + 20)); y += s.Height + 24; } }
                total = y; var m = new Size(1, G.Z(total)); if (AutoScrollMinSize != m) AutoScrollMinSize = m; Invalidate();
            }
            public void AlFinal() { Medir(); AutoScrollPosition = new Point(0, G.Z(total)); Invalidate(); }
            protected override void OnScroll(ScrollEventArgs e) { base.OnScroll(e); Invalidate(); } protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.TranslateTransform(0, AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; if (!Cerebro.Habla(skin)) { using (var f1 = G.FntP("Arial", 13, FontStyle.Bold)) using (var f2 = G.FntP("Arial", 10)) using (var b1 = new SolidBrush(Color.White)) using (var b2 = new SolidBrush(VentanaHerr.Gris)) using (var ce = new StringFormat { Alignment = StringAlignment.Center }) { g.DrawString(skin + " todavía no habla", f1, b1, new RectangleF(10, 40, Width / App.K - 20, 26), ce); g.DrawString("De momento hablan dos. Elige con quién y te cambio de skin:", f2, b2, new RectangleF(40, 80, Width / App.K - 80, 40), ce); } return; } if (!Cerebro.Lista) { PintarFalta(g); return; }
                var ls = Cerebro.Charla(skin); using (var f = G.FntP("Arial", 10)) using (var bl = new SolidBrush(Color.White)) using (var tx = new SolidBrush(Tema.Txt)) using (var am = new SolidBrush(Ambar)) using (var mia = new SolidBrush(Tema.TC(255))) using (var suya = new SolidBrush(Tema.TC(60))) using (var pen = new Pen(Ambar, 1))
                    for (int i = 0; i < ls.Count && i < sitio.Count; i++)
                    {
                        var l = ls[i]; var (y, h, w) = sitio[i]; float x = l.Tuya ? An - w - 8 : 8; var r = new RectangleF(x, y, w, h); if (!l.Mal) G_Redondo(g, l.Tuya ? mia : suya, r, 9); else g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                        if (l.Texto == "") { int q = Environment.TickCount / 350 % 3; for (int j = 0; j < 3; j++) using (var b = new SolidBrush(Color.FromArgb(j == q ? 255 : 100, Color.White))) g.FillEllipse(b, x + 8 + j * 8, y + h / 2 - 2, 5, 5); } else g.DrawString(l.Texto, f, l.Mal ? am : l.Tuya ? tx : bl, new RectangleF(x + 10, y + 7, w - 18, h));
                    }
            }
            void PintarFalta(Graphics g)
            {
                var ex = Extensiones.De("charla"); bool va = Extensiones.EnCurso(ex) || Extensiones.EnCola(ex); float w = Width / App.K; using (var f1 = G.FntP("Arial", 13, FontStyle.Bold)) using (var f = G.FntP("Arial", 10)) using (var bl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var am = new SolidBrush(Ambar)) using (var ce = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.DrawString("Habla con " + skin, f1, bl, new RectangleF(10, 30, w - 20, 26), ce); g.DrawString("Le escribes o le hablas y te contesta a su manera. Funciona con una IA que se queda en tu PC: gratis, sin cuenta y sin internet. Se apaga sola cuando juegas.", f, gr, new RectangleF(50, 66, w - 100, 70), ce);
                    if (va) { double p = Cerebro.Pct; g.DrawString(Cerebro.Instalando ? $"{(int)(p * 100)} %  ·  {Cerebro.Detalle}" : "En cola…", f, bl, new RectangleF(10, 150, w - 20, 20), ce); using (var a = new SolidBrush(Tema.TC(60))) using (var b = new SolidBrush(Tema.TC(255))) { g.FillRectangle(a, 100, 176, w - 200, 8); g.FillRectangle(b, 100, 176, (float)((w - 200) * p), 8); } }
                    else if (ex.Error != "") g.DrawString(ex.Error, f, am, new RectangleF(40, 146, w - 80, 48), ce);
                }
            }
        }
    }
}
