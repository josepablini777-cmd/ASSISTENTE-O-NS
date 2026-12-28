// =====================================================================
//  QUE LO DIGA (28/12/2026; botón c00lgui:decir): escribes y lo dice una voz. Para ti, para tus amigos (si no tienes micro o no puedes hablar) o para guardarlo en un sonido.
//  Las voces, en Nucleo\VozLee.cs. Suena por la Botonera (Botonera.Voz), que ya sabe llevar los sonidos a Discord.
//  Dos teclas, que no se cogen hasta que se usa la herramienta (Ajustes.DecUsada): escribir jugando (una caja pequeña abajo) y leer lo que tengas seleccionado en cualquier programa.
//  Lo que se lee de una selección nunca va a los amigos. El portapapeles se deja como estaba.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Decir
    {
        public class Datos { public string Voz = "", Vel = "1"; public bool Hecha, Chat, Ingles; public List<string> Frases = new List<string>(); }
        static Datos d; public static Datos D_ { get { if (d == null) { d = Almacen.Leer<Datos>("decir.json"); if (!d.Hecha) { d.Hecha = true; d.Frases.AddRange(new[] { "Ahora vuelvo.", "¡Cuidado!", "Buena partida.", "No tengo micro, os escribo." }); } } return d; } } static void Guarda() => Almacen.Guardar("decir.json", D_);
        public static readonly Vista V = new Vista("Que lo diga", 640, 600, Construir) { Pie = () => VozLee.Bajando ? "" : Hablando ? "Hablando…" : "Se hace en tu PC: lo que escribes no sale de aquí." };
        static string texto = ""; static bool cambia, borra; static CancellationTokenSource corta; public static bool Hablando => corta != null; static double Vel => Util.Num(D_.Vel) is double v && v > 0.3 && v < 2.5 ? v : 1; public static VozLee.Lector Lector => VozLee.Cual(D_.Voz);

        /// lo dice. amigos = también a Discord, si está encendido
        public static async Task Di(string t, bool amigos, bool mio = false)
        {
            t = (t ?? "").Trim(); if (t == "") return; Callar(); var c = corta = new CancellationTokenSource(); Ve(); try   // antes de traducir: así, si llega otra, calla a esta
            {
                var v = Lector; if (mio && EnIngles) { t = await Dictar.Pasa(t, "en"); if (c.IsCancellationRequested) return; v = VozLee.DeWindows.First(x => x.Ingles); } if (v == null) { V.Mostrar(); throw new Web.Error(0, "este Windows no tiene ninguna voz. Baja las naturales."); } var tr = VozLee.Trozos(t);
                for (int i = 0; i < tr.Count; i++) { var s = Botonera.Igualar(await VozLee.Di(v, tr[i].t, Vel)); if (c.IsCancellationRequested) return; if (s.Length == 0) continue; int n = i < tr.Count - 1 ? (int)(48000 * tr[i].calla / Vel) * 2 : 0; if (n > 0) Array.Resize(ref s, s.Length + n); Botonera.Voz(s, amigos); while (Botonera.FaltaVoz > 20 && !c.IsCancellationRequested && !Lab.Prueba) await Task.Delay(200); /* un texto largo no se hace entero de golpe */ Dicho.Add(tr[i].t); if (Dicho.Count > 40) Dicho.RemoveAt(0); }
                Botonera.Voz(null, amigos); while (Botonera.Suena("voz") && !c.IsCancellationRequested && !Lab.Prueba) await Task.Delay(80);
            }
            finally { if (!c.IsCancellationRequested) Botonera.Voz(null, amigos); if (corta == c) { corta = null; Ve(); } }
        }
        /// lo que escribes tú (mio) sale en inglés
        public static bool EnIngles => D_.Ingles && TraductorMotor.Lista(">en") && VozLee.DeWindows.Any(x => x.Ingles); public static readonly List<string> Dicho = new List<string>(); public static void Callar() { corta?.Cancel(); corta = null; Botonera.CallarVoz(); Ve(); }
        static Button bDi; static void Ve() { if (bDi != null && !bDi.IsDisposed) bDi.Text = Hablando ? "CALLAR" : "DECIRLO"; V.F?.Invalidate(); }
        static void Dale(string t) => V.Hacer(async () => { if (Hablando) { Callar(); return; } Usada(); await Di(t, true, true); });
        static void Usada() { if (App.Aj.DecUsada) return; App.Aj.DecUsada = true; App.Aj.Guardar(); Teclas.Poner(); }

        /// lo que contesta un personaje en el chat, sin los gestos entre asteriscos (Hablar.cs)
        public static async void Respuesta(string t) { if (!File.Exists(Lab.Ruta("decir.json")) || !D_.Chat) return; try { await Di(System.Text.RegularExpressions.Regex.Replace(t, @"\*[^*]*\*", " "), false); } catch (Exception ex) { App.Log("que lo diga: chat", ex); } }

        // ---------- escribir jugando ----------
        static Form caja; static IntPtr antes; public static Form Caja => caja;
        public static void Escribir() { AbrirCaja(Botonera.Amigos ? "Escribe y pulsa Intro: lo oyen tus amigos" : "Escribe y pulsa Intro. Esc para salir", q => V.Hacer(() => Di(q, true, true))); VozLee.Calienta(); }
        /// una línea para escribir encima del juego. Al pulsar Intro vuelve a la ventana de antes (también la usa Dictar.cs)
        public static void AbrirCaja(string pista, Action<string> hecho)
        {
            if (caja != null && !caja.IsDisposed) { Fuera(); return; } antes = GetForegroundWindow(); var a = Lab.Prueba ? new Rectangle(-5000, 0, 1920, 1080) : Capa.PantallaDelante(); int w = Math.Min(720, a.Width - 80); var f = caja = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, TopMost = true, StartPosition = FormStartPosition.Manual, BackColor = Tema.TC(255), Text = "Que lo diga", Bounds = new Rectangle(a.X + (a.Width - w) / 2, a.Bottom - (int)(a.Height * 0.16) - 54, w, 54), KeyPreview = true };
            var z = new System.Windows.Forms.Panel { BackColor = Color.FromArgb(14, 14, 16), Bounds = new Rectangle(2, 2, w - 4, 50) }; var t = new TextBox { Name = "decir", BorderStyle = BorderStyle.None, BackColor = z.BackColor, ForeColor = Color.White, Font = new Font("Segoe UI", 15), MaxLength = 300, Location = new Point(16, 11), Width = w - 36 }; t.HandleCreated += (s, e) => SendMessage(t.Handle, 0x1501, (IntPtr)1, pista);
            t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Fuera(); } else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; var q = t.Text; Fuera(); hecho(q); } }; z.Controls.Add(t); f.Controls.Add(z); f.Deactivate += (s, e) => { if (!Lab.Prueba) Fuera(false); }; f.Show(); if (!Lab.Prueba) SetForegroundWindow(f.Handle); f.Activate(); t.Focus();
        }
        static void Fuera(bool vuelve = true) { var f = caja; caja = null; if (f == null || f.IsDisposed) return; f.Close(); f.Dispose(); if (vuelve && antes != IntPtr.Zero && !Lab.Prueba) SetForegroundWindow(antes); }

        // ---------- leer lo seleccionado ----------
        public static Func<string> PruebaSel; static bool leyendo;
        public static async void Leer()
        {
            if (Hablando) { Callar(); return; } if (leyendo) return; leyendo = true; try { var t = PruebaSel != null ? PruebaSel() : await Seleccion(); if (t == "") { if (!Lab.Prueba) Avisito.Poner("QUE LO DIGA", "Selecciona antes un texto", "", null); return; } await Di(t.Length > 20000 ? t.Substring(0, 20000) : t, false); } catch (Exception ex) { App.Log("leer", ex); if (!Lab.Prueba) Avisito.Poner("QUE LO DIGA", "No he podido leerlo", "", null); } finally { leyendo = false; }
        }
        /// copia lo seleccionado en el programa de delante y deja el portapapeles como estaba
        public static async Task<string> Seleccion()
        {
            var cl = new System.Text.StringBuilder(80); GetClassName(GetForegroundWindow(), cl, 80); if (cl.ToString() is "ConsoleWindowClass" or "CASCADIA_HOSTING_WINDOW_CLASS") return "";   // en una terminal, Ctrl+C para lo que esté en marcha
            for (int i = 0; i < 40 && new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(k => GetAsyncKeyState(k) < 0); i++) await Task.Delay(25); IDataObject viejo = null; string t = ""; bool pau = Portapapeles.Pausa; Portapapeles.Pausa = true; try
            {
                try { viejo = Guardado(); } catch (ExternalException) { return ""; }
                uint n = GetClipboardSequenceNumber(); keybd_event(0x11, 0, 0, UIntPtr.Zero); keybd_event(0x43, 0, 0, UIntPtr.Zero); keybd_event(0x43, 0, 2, UIntPtr.Zero); keybd_event(0x11, 0, 2, UIntPtr.Zero); for (int i = 0; i < 30 && GetClipboardSequenceNumber() == n; i++) await Task.Delay(20); if (GetClipboardSequenceNumber() == n) return ""; await Task.Delay(40); for (int i = 0; i < 5; i++) try { t = Clipboard.ContainsText() ? Clipboard.GetText() : ""; break; } catch (ExternalException) { await Task.Delay(40); }
                Devuelve(viejo); await Task.Delay(220); return t.Trim();
            }
            finally { Portapapeles.Pausa = pau; }
        }

        static IDataObject Guardado() { var o = Clipboard.GetDataObject(); if (o == null) return null; var g = new DataObject(); foreach (var f in o.GetFormats(false)) try { var x = o.GetData(f, false); if (x != null) g.SetData(f, false, x); } catch { } return g; }
        static void Devuelve(IDataObject v) { try { if (v != null && v.GetFormats().Length > 0) Clipboard.SetDataObject(v, true, 5, 40); else Clipboard.Clear(); } catch (Exception ex) { App.Log("portapapeles", ex); } }
        /// pega un texto de varias líneas en la ventana de delante y deja el portapapeles como estaba (Dictar.cs)
        public static async Task Pegar(string t) { bool pau = Portapapeles.Pausa; Portapapeles.Pausa = true; try { var v = Guardado(); Clipboard.SetText(t); await Task.Delay(40); keybd_event(0x11, 0, 0, UIntPtr.Zero); keybd_event(0x56, 0, 0, UIntPtr.Zero); keybd_event(0x56, 0, 2, UIntPtr.Zero); keybd_event(0x11, 0, 2, UIntPtr.Zero); await Task.Delay(500); Devuelve(v); await Task.Delay(220); } finally { Portapapeles.Pausa = pau; } }

        // ---------- guardarlo ----------
        static async Task Guardar(string ruta) { var t = texto.Trim(); V.Di("Haciéndolo…"); var s = await VozLee.Todo(Lector, t, Vel); if (s.Length == 0) throw new Web.Error(0, "ahí no hay nada que decir."); s = Botonera.Igualar(s); if (ruta.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) await Task.Run(() => Ultimo.Wav(ruta, s)); else { var w = Path.Combine(Path.GetTempPath(), "dec_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".wav"); try { await Task.Run(() => Ultimo.Wav(w, s)); var (c, dijo) = await Piezas.Correr(Motor.Ff, new[] { "-v", "error", "-y", "-i", w, "-c:a", "libmp3lame", "-b:a", "192k", ruta }, null, null, CancellationToken.None); if (c != 0) throw new Exception(dijo); } finally { try { File.Delete(w); } catch { } } } V.Di("Guardado: " + Path.GetFileName(ruta)); }
        static string Nombre() { var n = new string(texto.Trim().Take(40).Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()).Trim(); return n == "" ? "voz" : n; }
        /// un botón más en la botonera
        static async Task ALaBotonera() { var t = texto.Trim(); V.Di("Haciéndolo…"); var s = await VozLee.Todo(Lector, t, Vel); if (s.Length == 0) throw new Web.Error(0, "ahí no hay nada que decir."); var f = Path.Combine(Path.GetTempPath(), Nombre() + ".wav"); try { await Task.Run(() => Ultimo.Wav(f, s)); await Botonera.Meter(new[] { f }); } finally { try { File.Delete(f); } catch { } } V.Di("Ya está en la botonera de sonidos."); }

        // ---------- la ventana ----------
        public static void Mostrar() { VozViva.MicroBueno(); V.Mostrar(); Usada(); if (Lector?.Natural == true) VozLee.Calienta(); } public static void CerrarTodo() { Callar(); Fuera(false); VozLee.Parar(); VozLee.Cerrar(); V.Cerrar(); }
        static void Construir()
        {
            int w = V.Ancho - 24, y = 4; bool am = Botonera.Amigos; bDi = null; var cj = V.Caja("texto", texto, "Escribe lo que quieras que diga", 4, y, w - 134, 4000, t => texto = t, t => Dale(t)); bDi = V.B(Hablando ? "CALLAR" : "DECIRLO", w - 122, y, 122, 30, () => Dale(texto), 10.5, true); y += 40;
            V.B(am ? "✔ LO OYEN MIS AMIGOS" : "QUE LO OIGAN MIS AMIGOS", 4, y, 226, 30, () => { var mal = Botonera.PonerAmigos(!Botonera.Amigos); V.Construir(); if (mal != "") V.Di(mal, true); }, 9, am); V.B("GUARDAR FRASE", 236, y, 138, 30, () => { var t = texto.Trim(); if (t == "") { V.Di("Escribe antes la frase.", true); return; } if (!D_.Frases.Contains(t)) { D_.Frases.Insert(0, t); if (D_.Frases.Count > 40) D_.Frases.RemoveAt(40); Guarda(); } V.Construir(); V.Di("Guardada: un clic y la digo."); }, 9);
            V.B("A LA BOTONERA", 380, y, 128, 30, () => { if (texto.Trim() == "") { V.Di("Escribe antes algo.", true); return; } V.Hacer(ALaBotonera); }, 9); V.B("MP3", 514, y, w - 514, 30, () => { if (texto.Trim() == "") { V.Di("Escribe antes algo.", true); return; } if (Lab.Prueba) return; using (var s = new SaveFileDialog { FileName = Nombre(), Filter = Motor.Ff == "" ? "Sonido WAV|*.wav" : "Sonido MP3|*.mp3|Sonido WAV|*.wav" }) if (s.ShowDialog(V.F) == DialogResult.OK) { var r = s.FileName; V.Hacer(() => Guardar(r)); } }, 9); y += 40;
            if (am) y = V.Parrafo("En Discord o en el juego elige: " + VozViva.MicroDiscord() + ". No es tu micro: es el cable por donde les llega.", 6, y, w, 9.5, Vista.Verde) + 2;
            V.T("TUS FRASES", 6, y + 4, 200, 20, 10, Color.White, true); if (D_.Frases.Count > 0) V.B(cambia ? "YA ESTÁ" : "QUITAR ALGUNA", w - 130, y, 130, 26, () => { cambia = !cambia; V.Construir(); }, 8.5, cambia); y += 32; if (D_.Frases.Count == 0) { cambia = false; V.T("Escribe algo y dale a GUARDAR FRASE.", 6, y, w, 20, 9.5, Vista.Gris); y += 28; }
            int an = (w - 12) / 3, i = 0; foreach (var f in D_.Frases.ToArray()) { var q = f; V.B((cambia ? "✖ " : "") + (q.Length > 26 ? q.Substring(0, 25).TrimEnd() + "…" : q), 4 + i % 3 * (an + 5), y + i / 3 * 38, an, 32, () => { if (cambia) { D_.Frases.Remove(q); Guarda(); V.Construir(); } else V.Hacer(async () => { Usada(); await Di(q, true, true); }); }, 8.5); i++; } y += (i + 2) / 3 * 38 + 8;
            V.T("LA VOZ", 6, y + 4, 200, 20, 10, Color.White, true); if (VozLee.HayNaturales) V.B(borra ? "¿SEGURO? BORRAR" : "BORRAR LAS NATURALES", w - 170, y, 170, 26, () => { if (!borra) { borra = true; V.Construir(); return; } borra = false; Callar(); V.Hacer(async () => { await Task.Run(VozLee.Borrar); V.Construir(); V.Di("Borradas: " + VozLee.MB + " MB libres. Se pueden bajar otra vez."); }); }, 8.5, borra); else borra = false; y += 32; if (VozLee.Bajando) { V.T(VozLee.Fase + "…", 6, y, w, 20, 10, Vista.Blanco); y += 24; Lienzo ba = null; ba = V.Pinta(4, y, w - 120, 24, g => { using (var b = new SolidBrush(Tema.TC(50))) g.FillRectangle(b, 0, 0, w - 120, 24); using (var b = new SolidBrush(Tema.TC(170))) g.FillRectangle(b, 0, 0, (float)((w - 120) * Math.Max(0, Math.Min(1, VozLee.Va))), 24); }); var re = new System.Windows.Forms.Timer { Interval = 200 }; re.Tick += (s, e) => { if (ba.IsDisposed) { re.Stop(); re.Dispose(); } else ba.Invalidate(); }; re.Start(); V.B("PARAR", w - 110, y - 2, 110, 28, VozLee.Parar, 8.5); y += 38; }
            var voces = (VozLee.HayNaturales ? VozLee.Naturales : new VozLee.Lector[0]).Concat(VozLee.DeWindows).ToList(); var cual = Lector; i = 0; int av = (w - 15) / 4; foreach (var v in voces) { var q = v; V.B(v.Nombre + (v.Natural ? "" : v.Ingles ? " (inglés)" : ""), 4 + i % 4 * (av + 5), y + i / 4 * 36, av, 30, () => { D_.Voz = q.Id; Guarda(); V.Construir(); }, 8.5, cual != null && cual.Id == q.Id); i++; } y += (i + 3) / 4 * 36 + 2;
            if (!VozLee.HayNaturales && !VozLee.Bajando) { V.B("BAJAR VOCES NATURALES", 4, y, 210, 32, () => V.Hacer(async () => { await VozLee.Preparar(V.Construir); if (VozLee.HayNaturales) { D_.Voz = "ef_dora"; Guarda(); V.Construir(); V.Di("Listas. Prueba con DECIRLO."); } }), 9.5, true); V.Parrafo("Suenan a persona. " + VozLee.MB + " MB" + (Taller.KitListo("voz") ? "" : " y unos 200 más") + ", una sola vez. Mientras, puedes usar las de Windows.", 224, y, w - 226, 9.5, Vista.Gris); y += 42; }
            V.T("VELOCIDAD", 6, y + 6, 100, 20, 10, Color.White, true); V.Fila(new[] { ("0.8", "LENTA"), ("1", "NORMAL"), ("1.2", "RÁPIDA"), ("1.5", "MUY RÁPIDA") }, D_.Vel, 112, y, 100, v => { D_.Vel = v; Guarda(); }); y += 44;
            if (VozLee.DeWindows.Any(x => x.Ingles)) { V.Si("Yo escribo en español y que se oiga en inglés", D_.Ingles, 4, y, w, on => { D_.Ingles = on; Guarda(); V.Construir(); }); y += 34; if (D_.Ingles && !TraductorMotor.Lista(">en")) y = Dictar.Falta(V, "en", y, w); }
            V.Si("En «Hablar conmigo», que diga en voz alta lo que contesta", D_.Chat, 4, y, w, on => { D_.Chat = on; Guarda(); }); y += 38;
            string Tec(string c) { var t = Teclas.Todas.FirstOrDefault(x => x.Clave == c); return t == null ? "" : Teclas.Bonita(Teclas.Leer(t)); } y = V.Parrafo("Jugando: " + Tec("decir") + " abre una caja pequeña para escribir.\nEn cualquier programa: selecciona un texto, pulsa " + Tec("leer") + " y te lo leo. Otra vez, y me callo.", 6, y, w, 9.5, Vista.Gris);
        }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder t, int n); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber(); [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
    }
}
