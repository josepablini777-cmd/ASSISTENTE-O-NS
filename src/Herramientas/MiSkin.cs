// =====================================================================
//  HAZ TU SKIN: la ventana (29/12/2026). Lo que es cada cosa está en Nucleo\MisSkins.cs y lo que se pinta, en Estilos\Mia.cs.
//  Con una foto ya está hecha: los colores salen de ella y las frases vienen puestas. Lo demás es para quien quiera seguir. Se guarda sola; si la llevas puesta, el panel cambia a la vez.
//  Mover la foto = arrastrarla en la vista previa; la rueda la agranda. Quitar el fondo usa la IA del Taller, y solo se baja si la persona lo pide (dos clics).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class MiSkin
    {
        public static readonly Vista V = new Vista("Haz tu skin", 860, 606, Construir) { Pie = () => u == null ? "Se guardan en tu PC. Nadie las ve si tú no las pasas." : "Se guarda sola.", Soltar = a => V.Hacer(() => Suelta(a)), AlEsconder = Ya };
        static MisSkins.Una u; static MisSkins.Una Borrada => MisSkins.Todas.Where(x => x.Borrada != "").OrderByDescending(x => x.Borrada, StringComparer.Ordinal).FirstOrDefault(); static string pest = "foto", antes; static Bitmap foto; static string fotoDe = ""; static Lienzo previa; static int frase; static Timer reloj; static bool debe, panel, trabajando;
        public static MisSkins.Una Cual => u;
        public static void Mostrar() { if (u != null && !MisSkins.Todas.Contains(u)) u = null; V.Mostrar(); }
        public static void MostrarCon(string skin) { V.Mostrar(); V.Hacer(() => { Mete(skin); return Task.CompletedTask; }); }
        public static void CerrarTodo() { Ya(); V.Cerrar(); foto?.Dispose(); foto = null; fotoDe = ""; u = null; }

        // ---------- guardar solo, medio segundo después del último cambio ----------
        /// alPanel = cambia lo que se ve: si la lleva puesta, se rehace el panel
        static void Toca(bool alPanel) { debe = true; panel |= alPanel; antes = antes ?? u.Nombre; previa?.Invalidate(); if (reloj == null) { reloj = new Timer { Interval = 500 }; reloj.Tick += (s, e) => Ya(); } reloj.Stop(); reloj.Start(); }
        public static void Ya()
        {
            reloj?.Stop(); if (!debe || u == null) return; var p = App.Panel; bool puesta = p != null && p.SkinNombre == (antes ?? u.Nombre); if (puesta && p.Ocupado) { reloj?.Start(); return; }
            debe = false; try { MisSkins.Guarda(u, antes); if (puesta && !p.IsDisposed) { if (panel) { p.Construir(); p.Decir(Frase()); } else p.Sk = App.Skins[u.Nombre]; } } catch (Exception ex) { App.Log("mi skin: guardar", ex); V.Di("No he podido guardarla: " + Web.Explicar(ex), true); } antes = null; panel = false;
        }
        static void Edita(MisSkins.Una x) { Ya(); u = x; pest = "foto"; frase = 0; V.Sitio = x?.Id ?? ""; V.Construir(); }
        static Bitmap LaFoto() { if (u == null) return null; var k = u.Id + u.Foto; if (fotoDe != k) { foto?.Dispose(); foto = MisSkins.Abre(u, u.Foto); fotoDe = k; } return foto; }

        // ---------- fotos y archivos ----------
        static Task Suelta(string[] a)
        {
            var s = a.FirstOrDefault(EsSkin); if (s != null) { Mete(s); return Task.CompletedTask; } var f = a.FirstOrDefault(x => MisSkins.ExtFoto.Contains(Path.GetExtension(x).ToLowerInvariant())); if (f == null) throw new Web.Error(0, "eso no es una foto ni una skin."); if (u == null) Edita(MisSkins.Nueva()); return PonFoto(f, false);
        }
        public static bool EsSkin(string r) => Path.GetExtension(r).Equals(MisSkins.Ext, StringComparison.OrdinalIgnoreCase) && File.Exists(r);
        static void Mete(string r) { Ya(); var x = MisSkins.Importa(r, out var ya); Edita(x); V.Di(ya ? "Esa ya la tenías." : "Ya tienes a " + x.Nombre + ". Pulsa PONÉRMELA para verla."); }
        public static async Task PonFoto(string r, bool hablando)
        {
            if (trabajando) return; trabajando = true; var x = u; V.Di("Abriendo la foto…"); V.Construir();
            try { var b = await Task.Run(() => File.ReadAllBytes(r)); if (hablando) { var n = await Task.Run(() => MisSkins.Mete(x, b)); x.Hablando = n; } else await Task.Run(() => MisSkins.PonFoto(x, b)); if (x == u) Toca(true); V.Di(hablando ? "Moverá la boca al hablar." : "Arrástrala en el panel de la derecha para moverla."); }
            finally { trabajando = false; V.Construir(); }
        }
        static void Elige(bool hablando) { using (var o = new OpenFileDialog { Title = hablando ? "La foto con la boca abierta" : "La foto de tu skin", Filter = "Fotos y GIF|" + string.Join(";", MisSkins.ExtFoto.Select(e => "*" + e)) }) if (o.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => PonFoto(o.FileName, hablando)); }
        public static async Task SinFondo()
        {
            if (trabajando || u == null || u.Foto == "") return; if (u.Foto.EndsWith(".gif")) throw new Web.Error(0, "a un GIF no sé quitarle el fondo.");
            if (!Taller.KitListo("fondo")) { if (!V.Seguro("ia")) return; V.Construir(); if (Lab.Prueba) { V.Di("(prueba) se instalaría"); return; } Taller.InstalarKit("fondo"); V.Di("Se está instalando en el Taller. Cuando acabe, vuelve a pulsar QUITAR EL FONDO."); return; }
            trabajando = true; var x = u; var sal = Path.Combine(Path.GetTempPath(), "exe_mi_skin_" + Guid.NewGuid().ToString("N") + ".png"); V.Di("Quitando el fondo… (unos segundos)"); V.Construir();
            try { if (!await Taller.SinFondo(MisSkins.RutaDe(x, x.Foto), sal)) throw new Web.Error(0, "la IA no ha sabido quitarle el fondo."); var vieja = x.Foto; var n = await Task.Run(() => MisSkins.Mete(x, File.ReadAllBytes(sal))); x.Antes = vieja; x.Foto = n; x.Forma = "suelta"; x.Zoom = 1; x.X = x.Y = 0; if (x == u) Toca(true); V.Di("Listo."); }
            finally { trabajando = false; try { File.Delete(sal); } catch { } V.Construir(); }
        }
        static void Pasa()
        {
            Ya(); if (u.Foto == "") { V.Di("Antes ponle una foto.", true); return; } using (var s = new SaveFileDialog { Title = "Guardar la skin para un amigo", FileName = MisSkins.NombreArchivo(u), Filter = "Skin de c00lgui|*" + MisSkins.Ext, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop) }) if (s.ShowDialog(V.F) == DialogResult.OK) { MisSkins.Exporta(u, s.FileName); V.Di("Guardada. Mándasela a quien quieras: la suelta en su panel y ya la tiene."); }
        }
        static void Ponte() { Ya(); var p = App.Panel; if (p == null || p.Ocupado) return; if (p.SkinNombre == u.Nombre) { V.Di("Ya la llevas puesta."); return; } if (App.Archivadas.Remove(u.Nombre)) Cargador.GuardarArchivadas(); p.AplicarSkin(u.Nombre); V.Construir(); }

        // ---------- la ventana ----------
        static void Construir() { previa = null; if (u == null) Lista(); else Editor_(); }
        static void Lista()
        {
            int w = V.Ancho - 24, y = 6; var l = MisSkins.Todas.Where(x => x.Borrada == "").ToList(); y = V.Parrafo(l.Count == 0 ? "Pon una foto y ya tienes tu propio personaje en el panel." : "Tus skins", 6, y, w, 14, Color.White, true); if (l.Count == 0) y = V.Parrafo("Puede ser tu perro, un dibujo tuyo, un colega o un GIF. Los colores salen de la foto y las frases vienen puestas; luego cambias lo que quieras.", 6, y, w, 11, Vista.Blanco) + 6;
            V.B("＋ HACER UNA", 4, y, 220, 42, () => Edita(MisSkins.Nueva()), 12, true); V.B("ABRIR LA DE UN AMIGO", 232, y, 220, 42, () => { using (var o = new OpenFileDialog { Title = "La skin que te han pasado", Filter = "Skin de c00lgui|*" + MisSkins.Ext }) if (o.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => { Mete(o.FileName); return Task.CompletedTask; }); }, 10); if (Borrada is MisSkins.Una bo) V.B("RECUPERAR " + bo.Nombre.ToUpper(), 460, y, 300, 42, () => { MisSkins.Recupera(bo); V.Construir(); }, 9); y += 56;
            const int CW = 196, CH = 172; int cols = Math.Max(1, w / CW); for (int i = 0; i < l.Count; i++)
            {
                var x = l[i]; int px = 4 + i % cols * CW, py = y + i / cols * CH; var f = new FichaVault(x.Nombre, false) { Location = new Point(px + 30, py) }; f.Elegir += () => Edita(x); V.Mete(f); int q = py + f.Height + 4; V.B("CAMBIARLA", px, q, 90, 28, () => Edita(x), 8.5); V.B("PONÉRMELA", px + 94, q, 92, 28, () => { u = x; Ponte(); u = null; V.Construir(); }, 8.5, App.Panel?.SkinNombre == x.Nombre);
            }
        }
        static void Editor_()
        {
            const int IZ = 410, DX = 426; int w = V.Ancho - 24, dw = w - DX; V.B("‹ MIS SKINS", 4, 4, 110, 30, () => Edita(null), 9); V.Caja("nombre", u.Nombre, "¿Cómo se llama?", 122, 4, IZ - 122, 24, t => { if (t.Trim() == "") return; Toca(true); u.Nombre = t; });
            V.Fila(new[] { ("foto", "FOTO"), ("colores", "COLORES"), ("frases", "FRASES") }, pest, 4, 44, 131, v => pest = v, 30); if (pest == "foto") Foto_(IZ); else if (pest == "colores") Colores_(IZ); else Frases_(IZ);
            // el panel, en pequeño: se ve cómo va quedando
            float k = dw / 760f; int ph = (int)(354 * k); previa = V.Pinta(DX, 4, dw, ph, g => { g.ScaleTransform(k, k); Mia.Mini(g, u, LaFoto(), Frase()); }); Arrastra(previa, k); int y = 4 + ph + 8;
            if (u.Foto != "") { V.B("−", DX, y, 34, 28, () => Zoom(1 / 1.12), 12); V.B("＋", DX + 38, y, 34, 28, () => Zoom(1.12), 12); V.B("CENTRAR", DX + 76, y, 84, 28, () => { u.Zoom = 1; u.X = u.Y = 0; Toca(true); }, 8.5); V.T("Arrastra la foto para moverla.", DX + 168, y + 6, dw - 168, 18, 9, Vista.Gris); } y += 42;
            V.B("PONÉRMELA", DX, y, dw, 40, Ponte, 12, true); y += 48; V.B("PASÁRSELA A UN AMIGO", DX, y, dw, 34, () => { try { Pasa(); } catch (Exception ex) { App.Log("mi skin: pasar", ex); V.Di("No he podido guardarla: " + Web.Explicar(ex), true); } }, 10); y += 42; V.T("Tu amigo la suelta en su panel. Lleva la foto, los colores y las frases.", DX + 2, y, dw, 18, 9, Vista.Gris); y += 26;
            V.T("Hecha por", DX + 2, y + 6, 80, 18, 9.5, Vista.Blanco); V.Caja("de", u.De, "tu apodo, si quieres", DX + 84, y, dw - 84, 24, t => { Toca(true); u.De = t; }); y += 42;
            V.B(V.Pregunta("borrar") ? "¿SEGURO?" : "BORRARLA", DX + dw - 120, y, 120, 28, () => { if (!V.Seguro("borrar")) return; debe = false; reloj?.Stop(); var x = u; if (!MisSkins.Borra(x)) { V.Di("Espera a que el panel acabe de cambiar.", true); return; } Edita(null); V.Di("Borrada. Tienes 30 días para recuperarla aquí."); }, 8.5);
        }
        static string Frase() { var l = u.Hola.Concat(u.Clic).Concat(u.Abrir).ToList(); return l.Count == 0 ? "¡Hola!" : l[frase % l.Count]; }
        static void Zoom(double k) { u.Zoom = Math.Max(u.Forma == "suelta" ? 0.3 : 1, Math.Min(4, u.Zoom * k)); Toca(true); }
        static void Arrastra(Lienzo c, float k)
        {
            Point p0 = Point.Empty; double x0 = 0, y0 = 0; bool va = false; c.Cursor = Cursors.SizeAll; c.MouseDown += (s, e) => { va = e.Button == MouseButtons.Left && u?.Foto != ""; p0 = e.Location; x0 = u.X; y0 = u.Y; }; c.MouseUp += (s, e) => va = false; c.MouseEnter += (s, e) => c.Focus();
            c.MouseMove += (s, e) => { var i = LaFoto(); if (!va || u == null || i == null) return; var z = (RectangleF)MisSkins.Zona; var r = u.Forma == "suelta" ? z : Mia.Caja(u, i, z); double t = App.K * k; u.X = Math.Max(-1.5, Math.Min(1.5, x0 + (e.X - p0.X) / t / r.Width)); u.Y = Math.Max(-1.5, Math.Min(1.5, y0 + (e.Y - p0.Y) / t / r.Height)); if (u.Forma != "suelta") { u.X = Tope(u.X, i.Width, i.Height, r.Width, r.Height); u.Y = Tope(u.Y, i.Height, i.Width, r.Height, r.Width); } Toca(true); };
            c.MouseWheel += (s, e) => { if (u != null && u.Foto != "") Zoom(e.Delta > 0 ? 1.08 : 1 / 1.08); if (e is HandledMouseEventArgs h) h.Handled = true; };
        }
        /// con marco no se puede mover más allá del borde de la foto
        static double Tope(double v, float a, float b, float ra, float rb) { double k = Math.Max(ra / a, rb / b) * Math.Max(1, u.Zoom), sobra = Math.Max(0, (a * k - ra) / 2 / ra); return Math.Max(-sobra, Math.Min(sobra, v)); }

        static void Foto_(int w)
        {
            int y = 88; V.B(u.Foto == "" ? "ELEGIR LA FOTO" : "CAMBIAR LA FOTO", 4, y, w - 4, 44, () => Elige(false), 12, u.Foto == "", trabajando); y += 52; if (u.Foto == "") { V.Parrafo("También puedes soltarla aquí encima. Vale un GIF que se mueva.", 6, y, w - 8, 10.5, Vista.Blanco); return; }
            bool gif = u.Foto.EndsWith(".gif"); if (u.Antes != "") V.B("DEVOLVERLE EL FONDO", 4, y, w - 4, 34, () => { u.Foto = u.Antes; u.Antes = ""; u.Forma = "marco"; u.Zoom = 1; u.X = u.Y = 0; Toca(true); V.Construir(); }, 10, false, trabajando); else if (!gif) V.B(V.Pregunta("ia") ? "BAJA " + Taller.KitMb("fondo") + " MB, UNA SOLA VEZ. ¿VALE?" : "QUITAR EL FONDO", 4, y, w - 4, 34, () => V.Hacer(SinFondo), 10, false, trabajando); if (!gif || u.Antes != "") y += 46;
            y = Titulo("Cómo sale", y); V.Fila(MisSkins.Formas, u.Forma, 4, y, 131, v => { u.Forma = v; u.X = u.Y = 0; u.Zoom = 1; Toca(true); }); y += 40; y = Titulo("Cómo se mueve", y); V.Fila(MisSkins.Mueves, u.Mueve, 4, y, 131, v => { u.Mueve = v; Toca(true); }); y += 40; y = Titulo("Lo que suelta al tocarla", y); V.Fila(MisSkins.Sales, u.Sale, 4, y, 62, v => { u.Sale = v; Toca(false); }); y += 44;
            y = Titulo("Otra foto con la boca abierta (si quieres)", y); V.B(u.Hablando == "" ? "PONERLA: ASÍ MUEVE LA BOCA AL HABLAR" : "CAMBIARLA", 4, y, u.Hablando == "" ? w - 4 : 200, 32, () => Elige(true), 9, false, trabajando); if (u.Hablando != "") V.B("QUITARLA", 210, y, 120, 32, () => { u.Hablando = ""; Toca(true); V.Construir(); }, 9);
        }
        static int Titulo(string t, int y) { V.T(t, 4, y, 400, 18, 10, Color.White, true); return y + 21; }
        static void Colores_(int w)
        {
            int y = 88; if (u.Foto != "") { V.B("LOS DE LA FOTO", 4, y, w - 4, 30, () => { var i = LaFoto(); if (i == null) return; MisSkins.DeLaFoto(u, i); u.SusColores = true; Toca(true); V.Construir(); }, 10.5, u.SusColores); y += 36; } y = Titulo("O unos hechos", y);
            for (int i = 0; i < MisSkins.Paletas.Length; i++) { var (f, c) = MisSkins.Paletas[i]; bool es = u.Fondo == f && u.Color == c; V.Pinta(4 + i % 6 * 68, y + i / 6 * 35, 62, 30, g => { using (var b = new SolidBrush(MisSkins.C(f))) g.FillRectangle(b, 0, 0, 62, 30); using (var b = new SolidBrush(MisSkins.C(c))) g.FillEllipse(b, 21, 5, 20, 20); using (var p = new Pen(es ? Color.White : Tema.TC(110), es ? 4 : 1)) g.DrawRectangle(p, 1, 1, 60, 28); }, () => { u.Fondo = f; u.Color = c; u.SusColores = false; Toca(true); V.Construir(); }); }
            y += 74; void Otro(string t, int x, Func<string> lee, Action<string> pon) { V.B(t, x, y, 200, 28, () => { using (var d = new ColorDialog { FullOpen = true, Color = MisSkins.C(lee()) }) if (d.ShowDialog(V.F) == DialogResult.OK) { pon(MisSkins.H(d.Color)); u.SusColores = false; Toca(true); V.Construir(); } }, 9); } Otro("ELEGIR EL FONDO…", 4, () => u.Fondo, v => u.Fondo = v); Otro("ELEGIR EL OTRO COLOR…", 210, () => u.Color, v => u.Color = v); y += 35;
            y = Titulo("Detrás de la foto", y); V.Fila(MisSkins.Dibujos.Take(4), u.Dibujo, 4, y, 97, v => { u.Dibujo = v; Toca(true); }); y += 34; V.Fila(MisSkins.Dibujos.Skip(4), u.Dibujo, 4, y, 131, v => { u.Dibujo = v; Toca(true); }); y += 34; y = Titulo("Letra", y); V.Fila(MisSkins.Letras.Take(3), u.Letra, 4, y, 131, v => { u.Letra = v; Toca(true); }); y += 34; V.Fila(MisSkins.Letras.Skip(3), u.Letra, 4, y, 131, v => { u.Letra = v; Toca(true); }); y += 34; y = Titulo("Botones", y); V.Fila(MisSkins.Bots, u.Botones, 4, y, 199, v => { u.Botones = v; Toca(true); });
        }
        static void Frases_(int w)
        {
            int y = 84; V.T("¿No sabes qué poner? Elige cómo es:", 4, y, w, 18, 10, Color.White, true); y += 21; V.Fila(new[] { ("alegre", "ALEGRE"), ("borde", "BORDE"), ("tranqui", "TRANQUI"), ("caos", "CAOS") }.Select(c => (c.Item1, V.Pregunta("car " + c.Item1) ? "¿CAMBIAR?" : c.Item2)), MisSkins.DeSerie(u) ? u.Caracter : "", 4, y, 97, v => { if (!MisSkins.DeSerie(u) && !V.Seguro("car " + v)) return; MisSkins.Pon(u, v); frase++; Toca(false); }); y += 36; V.T("Escribe las tuyas, una en cada línea.", 4, y, w, 16, 9, Vista.Gris); y += 20;
            void Caja(string n, string t, List<string> l, Action<List<string>> pon) { V.T(t, 4, y, w, 17, 9.5, Vista.Blanco, true); y += 18; Varias(n, l, 4, y, w - 4, 62, x => { pon(MisSkins.Frases(x)); Toca(false); }); y += 68; }
            Caja("hola", "Al llegar", u.Hola, x => u.Hola = x); Caja("abrir", "Al abrirte algo", u.Abrir, x => u.Abrir = x); Caja("sola", "De vez en cuando", u.Sola, x => u.Sola = x); Caja("clic", "Al tocarla", u.Clic, x => u.Clic = x);
        }
        static void Varias(string nombre, List<string> l, int x, int y, int w, int h, Action<string[]> cambia)
        {
            var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(x, y), Size = new Size(w, h) }; var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(w - 2, h - 2) };
            var t = new TextBox { Name = nombre, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Segoe UI", 9.5), Location = new Point(6, 4), Size = new Size(w - 10, h - 8), MaxLength = 8000, Text = string.Join("\r\n", l) }; t.TextChanged += (s, e) => cambia(t.Lines); db.Controls.Add(t); mb.Controls.Add(db); V.Mete(mb);
        }
    }
}
