// =====================================================================
//  Hablar con el personaje (botón «Hablar», c00lgui:hablar): escribirle o hablarle y que conteste a su manera. La IA es Nucleo\Cerebro.cs.
//  - Solo hablan SeaDrive y c00lgui (Cerebro.ConIa). Cada uno tiene su página: HablarHowTo.cs y HablarTerminal.cs. Sin la IA puesta, o con
//    otra skin, sale HablarElegir.cs. Toca() dice cuál va ahora y Tic() la cambia sola (Rehacer), en el mismo sitio.
//  - Se habla con la skin puesta; al cambiar de skin, cambia la charla (cada una tiene la suya). Lo que dice sale también en su bocadillo.
//  - 🎤 = graba (Micro.Llega) hasta que te callas y lo pasa a texto con la IA de subtítulos (Whisper, extensión «subs»). Nada sale del PC.
//  - La charla no se guarda, salvo que se encienda «guardar charla» (Nucleo\Apuntes.cs).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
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
        public static PaginaHablar Ventana; static bool saliendo; public static TextBox Texto => Ventana?.Texto; static Timer reloj; static string skin = "", tipo = "";
        static VentanaPanel P => App.Panel; public static PaginaHowTo HowTo => Ventana as PaginaHowTo; public static PaginaTerminal Terminal => Ventana as PaginaTerminal; public static PaginaElegir Elegir => Ventana as PaginaElegir; static bool Viva => Ventana != null && !Ventana.IsDisposed;
        public static string Skin => skin;
        /// qué página va ahora
        static string Toca() { var s = P?.SkinNombre ?? ""; return PaginaElegir.Sigue || !Cerebro.Lista || !Cerebro.Habla(s) ? "elegir" : s == "SeaDrive" ? "howto" : "terminal"; }

        public static void Mostrar()
        {
            if (Viva && Toca() != tipo) Rehacer();
            if (!Viva)
            {
                saliendo = false; tipo = Toca(); int alto = Math.Max(480, Math.Min(620, (int)((P != null ? Screen.FromControl(P) : Screen.PrimaryScreen).WorkingArea.Height / App.K) - 4)); var f = tipo == "howto" ? new PaginaHowTo(alto) : tipo == "terminal" ? new PaginaTerminal(alto) : (PaginaHablar)new PaginaElegir(alto);
                f.FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing && !saliendo) { e.Cancel = true; f.Hide(); } }; Enganchar(f);
            }
            CambiarSkin(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Texto?.Focus(); if (tipo != "elegir" && !Cerebro.Jugando) _ = Cerebro.Arrancar();   // que se vaya despertando mientras escribes
        }
        static void Enganchar(PaginaHablar f)
        {
            reloj = new Timer { Interval = 250 }; reloj.Tick += (s, e) => Tic(); reloj.Start(); var rel = reloj; Cerebro.Cambio += Refrescar; f.Disposed += (s, e) => { rel.Dispose(); Cerebro.Cambio -= Refrescar; PararMicro(); if (Ventana == f) Ventana = null; }; f.VisibleChanged += (s, e) => { if (!f.Visible) PararMicro(); };
            Ventana = f; VentanaHerr.Colocar(f); skin = ""; Cerebro.EnPantalla = h => { var p = App.Panel; if (p == null || p.IsDisposed || !p.InvokeRequired) return h(); var t = new TaskCompletionSource<bool>(); p.BeginInvoke((Action)(async () => { try { await h(); t.TrySetResult(true); } catch (Exception ex) { t.TrySetException(ex); } })); return t.Task; };
        }
        // de una página a otra, en el mismo sitio
        static void Rehacer() { var v = Ventana; var c = new Point(v.Left + v.Width / 2, v.Top); bool se = v.Visible; saliendo = true; try { v.Close(); v.Dispose(); } catch { } Ventana = null; saliendo = false; if (!se) return; Mostrar(); if (Ventana.Left > -4000) { var wa = Screen.FromPoint(c).WorkingArea; Ventana.Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - Ventana.Width, c.X - Ventana.Width / 2)), Math.Max(wa.Top, Math.Min(wa.Bottom - Ventana.Height, c.Y))); } }
        static void Abajo() => Ventana?.AlFinal();
        public static void AlFrente() { if (Viva && Ventana.Visible) { Ventana.Activate(); Texto?.Focus(); } }
        public static void Seguro(Action a) { try { a(); } catch (Exception ex) { App.Log("hablar", ex); } }
        /// algo que dice ella sin pasar por la IA
        public static void Suelta(string t) { if (Cerebro.Pensando || string.IsNullOrEmpty(t)) return; Cerebro.Charla(skin).Add(new Cerebro.Linea { Texto = t, Local = true }); Refrescar(); Abajo(); }
        public static void Ayuda() => Suelta(skin == "SeaDrive" ? "Lo que hago, si me lo pides: poner, parar o pasar música. Subir o bajar el volumen. Bajar canciones y vídeos. Buscar en YouTube. Abrir las herramientas y los botones del panel. Cambiar de skin. Guardar un clip. Cambiar el color de las luces LED. Algo guay, si me pillas con ganas. Acordarme de tu nombre. Mandarte dibujos. Lo que no hago: borrar, comprar, instalar ni apagarte el PC. De nada."
            : "> música: ponla, párala, pásala. volumen: sube y baja.\n> bajar canciones y vídeos. buscar en youtube.\n> abrir herramientas y botones del panel. cambiar de skin. guardar un clip.\n> luces led: dime un color.\n> di \"haz algo guay\". bajo tu responsabilidad.\n> dime tu nombre y me lo quedo.\n> comandos: cls (empezar de cero), guardar, exit.\n> no borro, no compro, no instalo y no apago tu pc. soy malware con principios.");
        /// guardar la charla en un documento: sí o no (Apuntes)
        public static void AlternarGuardar()
        {
            bool si = !Apuntes.Activo, va = Apuntes.Poner(si), sea = skin == "SeaDrive"; Suelta(!va ? "No he podido escribir en " + Apuntes.Dir : si ? (sea ? "Vale, lo apunto todo en un documento, desde el principio de hoy. Lo tienes en «Abrir carpeta». Que conste en acta." : "> log ON. guardo la charla de hoy. está en [abrir carpeta]. no sale de tu pc.")
                : sea ? "Ya no apunto nada. Lo de antes sigue en su carpeta." : "> log OFF. lo de antes sigue en su carpeta."); Refrescar();
        }
        /// marca la última respuesta para que quien lea el documento la vea
        public static void Mala()
        {
            var m = Apuntes.Mala(skin); bool sea = skin == "SeaDrive"; var como = Apuntes.Activo ? "" : sea ? " Pero no estoy guardando la charla: enciéndelo al lado." : " pero el log está OFF: enciéndelo al lado.";
            Suelta(m == null ? (sea ? "Todavía no he dicho nada. Ya me criticas por adelantado." : "> aún no he dicho nada. 0 errores. perfecto.") : m == true ? (sea ? "Apuntada como mala. Tomo nota, qué remedio." : "> respuesta marcada como fallo.") + como : sea ? "Vale, ya no está marcada. Sabía que recapacitarías." : "> marca quitada. sabía que era buena."); Refrescar();
        }
        public static string Privado => Apuntes.Activo ? "Guardando la charla." : "La charla no se guarda.";
        /// lo que dice el panel al abrirla
        public static string Frase => !Cerebro.Lista ? "Para hablar hay que bajar la IA. Elige con quién." : !Cerebro.Habla(P?.SkinNombre ?? "") ? "Yo todavía no sé hablar. De momento hablan SeaDrive y c00lgui." : Cerebro.Jugando ? "Estás jugando: hablamos cuando cierres el juego." : Cerebro.Charla(skin).LastOrDefault(x => !x.Tuya && !x.Mal && x.Texto != "")?.Texto ?? "Dime.";
        public static void CerrarTodo() { Cerebro.Cancelar(); Cerebro.Parar(); if (Viva) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void CambiarSkin()
        {
            var s = P?.SkinNombre ?? ""; if (s == skin || !App.Skins.ContainsKey(s)) { Refrescar(); return; } if (Cerebro.Pensando) Cerebro.Callar(); skin = s; Saludo(); Refrescar(); Abajo();
        }
        static void Saludo() { var l = Cerebro.Charla(skin); if (l.Count == 0 && Cerebro.Habla(skin) && App.Skins[skin].Hola.Count > 0) l.Add(new Cerebro.Linea { Texto = App.Azar(App.Skins[skin].Hola).Replace("{usuario}", Estilo.PcUsuario) }); }
        public static void Nuevo() { Cerebro.Callar(); Apuntes.Corte(skin); Cerebro.Olvidar(skin); Pedido.Olvidar(); Saludo(); Refrescar(); Abajo(); Texto?.Focus(); }
        public static string Estado()
        {
            if (!Cerebro.Lista || !Cerebro.Habla(skin)) return ""; if (Grabando) return "Te escucho… Cállate un momento y te contesto."; if (oyendo) return "Entendiendo lo que has dicho…"; if (Cerebro.Pensando) return Cerebro.Listo ? "Está escribiendo…" : "Despertando… (la primera vez tarda un poco)";
            if (Cerebro.Jugando) return "Estás jugando: hablamos cuando cierres el juego."; string o = skin == "SeaDrive" ? "a" : "o"; return Cerebro.Listo ? "Despiert" + o : Cerebro.Vivo ? "Despertando…" : "Dormid" + o + ": se despierta al hablarle";
        }
        static string estadoEra = "";
        static void Tic()
        {
            if (!Viva || !Ventana.Visible) return; if (P != null && !P.Ocupado && Toca() != tipo) { if (Cerebro.Pensando) Cerebro.Callar(); Rehacer(); return; }
            if (P != null && P.SkinNombre != skin && !P.Ocupado) CambiarSkin(); var es = Estado(); if (es != estadoEra) { estadoEra = es; Refrescar(); } if (Grabando) VerSilencio();
        }
        static void Refrescar() { if (Viva) Ventana.Refrescar(); }

        // ---------- hablar ----------
        public static void Enviar() { var t = Texto?.Text.Trim() ?? ""; if (t == "" || Cerebro.Pensando || !Cerebro.Lista || !Cerebro.Habla(skin)) return; Texto.Clear(); if (!Ventana.Orden(t)) _ = Decir(t); }
        public static async Task Decir(string t, bool voz = false)
        {
            if (Cerebro.Pensando) return; var s = skin; var hora = DateTime.Now; int desde0 = Environment.TickCount; var l = Cerebro.Charla(s); l.Add(new Cerebro.Linea { Tuya = true, Texto = t }); var tarea = Cerebro.Contestar(s, out var r); if (!l.Contains(r)) l.Add(r); Refrescar(); Abajo();
            r.Cambia = () => { try { if (Viva && s == skin) Ventana.BeginInvoke((Action)(() => { if (!Viva || s != skin) return; bool fin = Ventana.EnElFinal; Ventana.Medir(); if (fin) Abajo(); })); } catch (InvalidOperationException) { } };
            var res = await tarea; if (res != null) { r.Texto = res; if (r.Dibujo == "patitas" || r.Dibujo == "risa") Ventana?.Alegre(3000); if (P != null && !P.IsDisposed && !P.Escondido && P.SkinNombre == s && !P.Ocupado) P.DecirFijo(res); }
            else { if (r.Texto == "") { r.Mal = true; r.Texto = Cerebro.Problema; } }
            Apuntes.Respuesta(s, t, voz, r, hora, Environment.TickCount - desde0); if (Viva) { Refrescar(); if (s == skin) Abajo(); }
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
            if (t == "") { Cerebro.Charla(skin).Add(new Cerebro.Linea { Mal = true, Texto = "No te he entendido. Prueba otra vez, más cerca del micro." }); Refrescar(); Abajo(); } else if (Texto == null) return; else if (Cerebro.Pensando) Texto.Text = t; else await Decir(t, true);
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
    }
}
