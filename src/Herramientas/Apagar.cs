// =====================================================================
//  APAGAR SOLO (26/12/2026; botón c00lgui:apagar). Apaga, suspende o bloquea el PC a una hora, o cuando acaben los torrents o las descargas de vídeos.
//  Un minuto antes sale una tarjeta con NO APAGUES y la cuenta atrás. Nunca fuerza: si algo está sin guardar, Windows pregunta y espera.
//  Solo apaga de verdad con DeVerdad (lo pone Main): las pruebas no pueden. No se guarda: si cierras c00lgui, se olvida.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Exe
{
    public static class Apagar
    {
        public static bool DeVerdad; public static string UltimoHecho = ""; public static Func<DateTime> PruebaAhora; public static Func<string, bool> PruebaOcupado; static DateTime Ahora => PruebaAhora?.Invoke() ?? DateTime.Now;
        public static string Que = "apagar", Cuando_ = ""; public static DateTime? Hora; static bool visto; static DateTime? quieto; static Timer reloj; static bool avisado;   // Cuando_: "", "hora", "torrents" o "descargas"
        public static bool Puesto => Cuando_ != "";
        static bool Trabaja(string que) => PruebaOcupado != null ? PruebaOcupado(que) : que == "torrents" ? TorrentLista.HayTrabajo && TorrentLista.Fichas.Any(f => f.Activo) : Descargador.EstaOcupado;
        public static void Poner(string que, DateTime hora) { Que = que; Hora = hora; Cuando_ = "hora"; avisado = false; Encender(); }
        public static void PonerAlAcabar(string que, string de) { Que = que; Hora = null; Cuando_ = de; avisado = false; visto = Trabaja(de); quieto = null; Encender(); }
        public static void Quitar() { Cuando_ = ""; Hora = null; avisado = false; reloj?.Stop(); Refrescar(); }
        static void Encender() { if (reloj == null) { reloj = new Timer { Interval = 1000 }; reloj.Tick += (s, e) => { try { Mirar(); } catch (Exception ex) { App.Log("apagar", ex); } }; } reloj.Start(); Refrescar(); }
        static string Verbo => Que == "suspender" ? "suspendo" : Que == "bloquear" ? "bloqueo" : "apago";
        public static void Mirar()
        {
            if (!Puesto) return; var ya = Ahora;
            if (Cuando_ != "hora" && Hora == null)
            {   // al acabar: tiene que haber visto trabajar algo, y llevar 30 s quieto (entre un vídeo y el siguiente de la lista hay un respiro)
                if (Trabaja(Cuando_)) { visto = true; quieto = null; } else if (visto) { quieto ??= ya; if ((ya - quieto.Value).TotalSeconds >= 30) Hora = ya.AddSeconds(60); }
            }
            else if (Cuando_ != "hora" && Trabaja(Cuando_)) { Hora = null; quieto = null; avisado = false; }   // ha vuelto a bajar algo: se espera otra vez
            if (Hora != null)
            {
                double f = (Hora.Value - ya).TotalSeconds;
                if (f <= -120) { Quitar(); UltimoHecho = "tarde"; return; }   // el PC estaba dormido a esa hora: no se apaga de repente al despertarlo
                if (f <= 0) { var q = Que; Quitar(); Hacer(q); return; }
                if (f <= 60 && !avisado) { avisado = true; Tarjeta.Poner(new Tarjeta.Datos { Titulo = "En un minuto " + Verbo + " el PC", Texto = "Guarda lo que tengas a medias.", Ms = (int)(f * 1000), Botones = new (string, Action)[] { ("NO, DÉJALO", () => { Quitar(); App.Panel?.Decir("Vale, lo dejo encendido."); }), ("10 MIN MÁS", () => Poner(Que, Ahora.AddMinutes(10))) } }); }
            }
            Refrescar();
        }
        static void Hacer(string q)
        {
            UltimoHecho = q; if (!DeVerdad) return;
            if (q == "bloquear") LockWorkStation(); else if (q == "suspender") Application.SetSuspendState(PowerState.Suspend, false, false);
            else using (Process.Start(new ProcessStartInfo("shutdown.exe", "/s /t 0") { UseShellExecute = false, CreateNoWindow = true })) { }   // sin /f: no cierra a la fuerza lo que esté sin guardar
        }
        [DllImport("user32.dll")] static extern bool LockWorkStation();
        public static string Estado => !Puesto ? "No hay nada puesto: el PC se queda como está." : Hora != null ? "El PC se " + (Que == "apagar" ? "apaga" : Que == "suspender" ? "suspende" : "bloquea") + " " + (Cuando_ == "hora" ? Cuando.EnCristiano(Hora.Value, Ahora) : "ya mismo") + " (" + Cuando.Falta(Hora.Value - Ahora) + ")."
            : visto ? "Esperando a que acaben " + (Cuando_ == "torrents" ? "los torrents." : "los vídeos.") : "Ahora no hay " + (Cuando_ == "torrents" ? "torrents" : "vídeos") + " bajando. En cuanto empiece uno, espero a que acabe.";

        const int PW = 520, PH = 372; public static Form Ventana; static bool saliendo; static readonly List<(Button b, Func<bool> si)> marcas = new List<(Button, Func<bool>)>(); static string que = "apagar"; static Button bNo; static TextBox caja; static string dicho = "";
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; marcas.Clear(); dicho = ""; que = Que; var f = VentanaHerr.Nueva("Apagar solo", PW, PH, Pinta, () => saliendo); int x = 16;
                foreach (var (t, q) in new[] { ("APAGAR", "apagar"), ("SUSPENDER", "suspender"), ("BLOQUEAR", "bloquear") }) { var qq = q; var b = HBoton.Nuevo(t, x, 80, 156, 32, () => { que = qq; if (Puesto) Que = qq; Refrescar(); }, 9.5); marcas.Add((b, () => que == qq)); f.Controls.Add(b); x += 166; }
                x = 16; foreach (var (t, m) in new[] { ("30 MIN", 30), ("1 HORA", 60), ("2 HORAS", 120), ("3 HORAS", 180) }) { int mm = m; f.Controls.Add(HBoton.Nuevo(t, x, 146, 74, 30, () => { dicho = ""; Poner(que, Ahora.AddMinutes(mm)); }, 8.5)); x += 80; }
                caja = new TextBox { Location = new Point(342, 148), Size = new Size(92, 26), BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Arial", 11), Text = "23:30" }; f.Controls.Add(caja);
                f.Controls.Add(HBoton.Nuevo("PONER", 442, 146, 62, 30, () => { var m = Cuando.Entender(caja.Text, Ahora); if (m == null) { dicho = "No entiendo esa hora. Prueba «23:30» o «45 min»."; Refrescar(); return; } dicho = ""; Poner(que, m.Hora); }, 8.5));
                var b1 = HBoton.Nuevo("CUANDO ACABEN LOS TORRENTS", 16, 212, 238, 32, () => { dicho = ""; PonerAlAcabar(que, "torrents"); }, 8.5); var b2 = HBoton.Nuevo("CUANDO ACABEN LOS VÍDEOS", 266, 212, 238, 32, () => { dicho = ""; PonerAlAcabar(que, "descargas"); }, 8.5); marcas.Add((b1, () => Cuando_ == "torrents")); marcas.Add((b2, () => Cuando_ == "descargas")); f.Controls.Add(b1); f.Controls.Add(b2);
                bNo = HBoton.Nuevo("QUITARLO", 16, 304, 156, 32, () => { dicho = ""; Quitar(); }, 9.5); f.Controls.Add(bNo); f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        static void Refrescar() { if (Ventana == null || Ventana.IsDisposed) return; foreach (var (b, si) in marcas) HBoton.Marcar(b, si()); if (bNo.Visible != Puesto) bNo.Visible = Puesto; Ventana.Invalidate(); }
        static void Pinta(Graphics g)
        {
            using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var ft = G.FntP("Arial", 11, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var ac = new SolidBrush(Tema.TC(255))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ro = new SolidBrush(Color.FromArgb(255, 150, 130)))
            { g.DrawString("Qué hago", fb, ac, 14, 58); g.DrawString("A una hora", fb, ac, 14, 124); g.DrawString("O cuando termine algo", fb, ac, 14, 190); g.DrawString(dicho != "" ? dicho : Estado, ft, dicho != "" ? ro : Brushes.White, new RectangleF(14, 258, PW - 28, 40)); g.DrawString("Un minuto antes te aviso y lo puedes parar. Si algo está sin guardar, Windows espera.", fp, gr, 14, 346); }
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
