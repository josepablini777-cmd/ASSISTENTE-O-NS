// AJUSTES > DESCARGAS, la ventana: una ficha por extensión con cómo está, su versión, lo que ocupa y los botones que valen ahora.
// El progreso y los errores salen en la ficha (ya no hay que ir a mirar al Descargador o al Taller). Lo que hace cada botón está en
// Nucleo\Extensiones.cs. En pruebas: EXE_MOTOR (otra carpeta), EXE_MOTOR_SOLO=1 (como si el PC no tuviera nada) y Extensiones.Probar.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VDes;
        const int DesW = 580, FichaH = 72;
        static Timer desTimer;
        static List<Ficha> fichas;
        static Label desTotal, desPython, desAviso; static Button desTodo, desProbar, desRestos;

        class Ficha
        {
            public Extension E; public System.Windows.Forms.Panel Caja; public Label Estado, Linea; public Button Hacer, Quitar; public int ConfirmarHasta; public double Pct = -2;
        }

        public static void MostrarDescargas()
        {
            if (VDes != null && !VDes.IsDisposed) { VDes.Show(); VentanaHerr.AlaVista(VDes); VDes.Activate(); return; }
            var f = Nueva("Descargas", DesW, 400);
            var fondo = Tema.ConMarco ? Tema.F : Tema.Subir(Tema.F, 10);
            desTotal = Texto("", 14, 14, 250); desTotal.Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold); desTotal.ForeColor = Color.White;
            desProbar = HBoton.Nuevo("Comprobar", DesW - 14 - 110, 8, 110, 30, () => { Extensiones.Revisar(true); Extensiones.Medir(); });
            desTodo = HBoton.Nuevo("Bajar todo lo que falta", DesW - 14 - 110 - 8 - 176, 8, 176, 30, Extensiones.InstalarTodo);
            f.Controls.AddRange(new Control[] { desTotal, desProbar, desTodo });

            // la lista: si no cabe en la pantalla (tamaño Enorme), se desplaza
            var wa = Screen.FromControl(App.Panel).WorkingArea;
            int todo = Extensiones.Todas.Length * (FichaH + 6), cabe = (int)(wa.Height / App.K) - CabA - 46 - 86, alto = Math.Min(todo, Math.Max(FichaH * 2, cabe));
            var lista = new System.Windows.Forms.Panel { Location = new Point(14, 46), Size = new Size(DesW - 28, alto), AutoScroll = todo > alto, BackColor = Tema.ConMarco ? Tema.F : f.BackColor };
            G.DobleBuffer(lista); f.Controls.Add(lista);
            int w = DesW - 28 - (todo > alto ? 20 : 0), y = 0;
            fichas = new List<Ficha>();
            foreach (var e in Extensiones.Todas)
            {
                var k = new Ficha { E = e };
                var caja = k.Caja = new System.Windows.Forms.Panel { Location = new Point(0, y), Size = new Size(w, FichaH), BackColor = Tema.ConMarco ? Tema.Subir(Tema.F, 14) : fondo };
                G.DobleBuffer(caja);
                var n = Texto(e.Nombre, 12, 7, w - 156); n.Font = G.Fnt("Segoe UI", 10, FontStyle.Bold); n.ForeColor = Color.White;
                k.Estado = Texto("", 12, 28, w - 156); k.Estado.AutoEllipsis = true;
                k.Linea = Texto(e.Para, 12, 47, w - 156, true, 18); k.Linea.AutoEllipsis = true;
                k.Hacer = HBoton.Nuevo("Descargar", w - 134, 8, 124, 28, () => Hacer(k));
                k.Quitar = HBoton.Nuevo("Borrar", w - 134, 40, 124, 28, () => Quitar(k));
                k.Hacer.TabStop = k.Quitar.TabStop = true;
                caja.Controls.AddRange(new Control[] { n, k.Estado, k.Linea, k.Hacer, k.Quitar });
                caja.Paint += (s, ev) => Seguro(() =>
                {
                    if (k.Pct < -1.5) return;
                    var g = ev.Graphics; float W = caja.Width, h = 4 * App.K, Y = caja.Height - h;
                    using (var b = new SolidBrush(Tema.Subir(Tema.F, 60))) g.FillRectangle(b, 0, Y, W, h);
                    // sin saber cuánto falta: un trozo que va y viene
                    double t = (Environment.TickCount & 0x7fffffff) % 2400 / 1200.0; if (t > 1) t = 2 - t;
                    using (var b = new SolidBrush(Tema.TC(255))) if (k.Pct >= 0) g.FillRectangle(b, 0, Y, (float)(W * k.Pct), h); else g.FillRectangle(b, (float)(W * 0.75 * t), Y, W * 0.25f, h);
                });
                lista.Controls.Add(caja); fichas.Add(k); y += FichaH + 6;
            }
            y = 46 + alto + 4;
            desPython = Texto("", 14, y + 3, DesW - 28 - 150, false, 20); desPython.ForeColor = Tema.ConMarco ? Color.White : Mando.Gris;
            desRestos = HBoton.Nuevo("Borrar restos", DesW - 14 - 134, y, 134, 26, () => Aviso(Extensiones.BorrarRestosIa() ?? "Restos borrados."));
            y += 30;
            desAviso = Texto("", 14, y, DesW - 28 - 262, false, 34); desAviso.ForeColor = Amarillo; desAviso.TextAlign = ContentAlignment.MiddleLeft;
            var carpeta = HBoton.Nuevo("Abrir la carpeta", DesW - 14 - 100 - 8 - 146, y + 1, 146, 32, AbrirCarpeta);
            var cerrar = HBoton.Nuevo("Cerrar", DesW - 14 - 100, y + 1, 100, 32, () => VDes.Close());
            f.Controls.AddRange(new Control[] { desPython, desRestos, desAviso, carpeta, cerrar });
            f.ClientSize = new Size(DesW, y + 44);
            if (Tema.ConMarco) foreach (var l in f.Controls.OfType<Label>()) l.BackColor = Color.Transparent;
            G.Escalar(f);
            VDes = f;
            desTimer?.Dispose(); desTimer = new Timer { Interval = 500 };
            desTimer.Tick += (s, e) => Seguro(DesRefrescar);
            Extensiones.Cambio += DesRefrescar; Extensiones.Mensaje += Aviso;
            f.FormClosed += (s, e) => { Extensiones.Cambio -= DesRefrescar; Extensiones.Mensaje -= Aviso; if (VDes == f) { VDes = null; desTimer?.Stop(); } };
            DesRefrescar();
            Centrar(f); f.Top = Math.Max(Screen.FromControl(App.Panel).WorkingArea.Top, f.Top - (int)(CabA * App.K / 2));
            f.Show(); desTimer.Start();
            Extensiones.Medir(); Extensiones.Revisar();
        }

        /// cómo está una extensión, en una línea y con su color (también lo usa la sección Descargas de Ajustes)
        static (string, Color) TextoEstado(Extension e)
        {
            if (Extensiones.EnCurso(e)) { double p = Extensiones.Avance(e); return ((p >= 0 ? $"{(int)(p * 100)} %  ·  " : "") + Extensiones.Detalle(e), Amarillo); }
            if (Extensiones.EnCola(e)) return ("En cola" + (Extensiones.Espera(e) is string m ? $": {m}" : "..."), Amarillo);
            string tam = e.Bytes > 0 ? "  ·  " + Mb(e.Bytes) : "";
            if (Extensiones.Lista(e))
            {
                var pc = Extensiones.DelPc(e);
                if (e.Clave == "7zip" && pc.Length > 0) return ("✔ Listo: usa el 7-Zip de tu PC", Verde);
                return ("✔ Listo" + (pc.Length > 0 ? $": usa {string.Join(" y ", pc)} de tu PC" : "") + tam, Verde);
            }
            if (e.Error != "") return ("✖ No se ha podido instalar", Rojo);
            if (Extensiones.Danada(e)) return ("⚠ Está, pero no arranca. Pulsa Reparar", Rojo);
            if (e.Clave == "motor" && Descargador.LoQueFalta.Length < 3) return ($"◐ Falta {string.Join(" y ", Descargador.LoQueFalta)}  ·  unos {Extensiones.Mb(e)} MB", Amarillo);
            if (Extensiones.Propia(e)) return ("◐ Se quedó a medias" + tam, Amarillo);
            return ($"No instalado  ·  baja unos {Extensiones.Mb(e)} MB", Mando.Gris);
        }

        static void DesRefrescar()
        {
            if (VDes == null || VDes.IsDisposed) return;
            foreach (var k in fichas)
            {
                var e = k.E; bool curso = Extensiones.EnCurso(e), cola = Extensiones.EnCola(e), lista = Extensiones.Lista(e), propia = Extensiones.Propia(e);
                var (t, c) = TextoEstado(e); Cambiar(k.Estado, t); k.Estado.ForeColor = c;
                var ver = Extensiones.Versiones(e);
                Cambiar(k.Linea, e.Error != "" ? e.Error : lista && ver != "" ? ver : e.Para); k.Linea.ForeColor = e.Error != "" ? Amarillo : Mando.Gris;
                // solo se ven los botones que sirven ahora
                string hacer = curso || cola ? (Extensiones.SePuedeCancelar(e) ? "Cancelar" : "") : lista ? (e.Clave == "motor" ? "Actualizar" : "")
                    : e.Error != "" ? "Reintentar" : Extensiones.Danada(e) ? "Reparar" : propia || e.Clave == "motor" && Descargador.LoQueFalta.Length < 3 ? "Terminar" : "Descargar";
                Cambiar(k.Hacer, hacer); k.Hacer.Visible = hacer != "";
                HBoton.Marcar(k.Hacer, !curso && !cola && !lista);
                k.Quitar.Visible = propia && !curso && !cola;
                if (k.ConfirmarHasta != 0 && unchecked(Environment.TickCount - k.ConfirmarHasta) > 0) { k.ConfirmarHasta = 0; }
                Cambiar(k.Quitar, k.ConfirmarHasta != 0 ? "Pulsa otra vez" : "Borrar");
                double pct = curso ? Extensiones.Avance(e) : -2;
                if (pct != k.Pct || curso) { k.Pct = pct; k.Caja.Invalidate(new Rectangle(0, k.Caja.Height - (int)(4 * App.K) - 1, k.Caja.Width, (int)(4 * App.K) + 2)); }
            }
            Cambiar(desTotal, Extensiones.BytesTotal < 0 ? "Midiendo..." : Extensiones.BytesTotal == 0 ? "No ocupa nada" : "En total ocupa " + Mb(Extensiones.BytesTotal));
            desTodo.Visible = fichas.Any(k => k.E.Clave != "charla" && k.E.Clave != "luces" && k.E.Clave != "traducir" && !Extensiones.Lista(k.E) && !Extensiones.EnCurso(k.E) && !Extensiones.EnCola(k.E));
            Cambiar(desProbar, Extensiones.Revisando ? "Probando..." : "Comprobar"); HBoton.Marcar(desProbar, false, Extensiones.Revisando || Extensiones.Trabajando);
            bool restos = Extensiones.HayRestosIa;
            desRestos.Visible = restos;
            var py = Extensiones.BytesPython > 0 ? Mb(Extensiones.BytesPython) : "";
            Cambiar(desPython, restos ? "Quedan restos de una IA a medias" + (py != "" ? $" ({py})." : ".") : py != "" ? $"Fondos y voces comparten Python ({py}): se va con la última." : "Fondos y voces comparten Python: se baja con la primera.");
        }
        static void Cambiar(Control c, string t) { if (c.Text != t) c.Text = t; }
        static string Mb(long b) => b >= 1024L * 1024 * 1024 ? $"{b / 1073741824.0:0.0} GB" : $"{Math.Max(1, (int)Math.Round(b / 1048576.0))} MB";

        static void Hacer(Ficha k)
        {
            var e = k.E; Aviso("");
            if (Extensiones.EnCurso(e) || Extensiones.EnCola(e)) Extensiones.Cancelar(e);
            else if (Extensiones.Lista(e)) Extensiones.Actualizar(e);
            else Extensiones.Instalar(e);
            DesRefrescar();
        }
        static void Quitar(Ficha k)
        {
            var uso = Extensiones.EnUso(k.E); if (uso != null) { Aviso($"Ahora no se puede borrar: {uso}."); return; }
            if (k.ConfirmarHasta == 0)
            {
                k.ConfirmarHasta = Environment.TickCount + 4000;
                Aviso(k.E.Clave == "motor" ? "Borra solo lo del panel. Sin motor no se pueden bajar vídeos." : k.E.Clave == "torrent" ? "Se pararán los torrents que estén bajando." : "Lo puedes volver a bajar cuando quieras.");
                DesRefrescar(); return;
            }
            k.ConfirmarHasta = 0; Aviso(Extensiones.Borrar(k.E) ?? k.E.Nombre + ": borrado."); DesRefrescar();
        }
        static void Aviso(string t) { if (desAviso != null && !desAviso.IsDisposed) desAviso.Text = t; }
        static void AbrirCarpeta()
        {
            try { Directory.CreateDirectory(Motor.Dir); System.Diagnostics.Process.Start("explorer.exe", "\"" + Motor.Dir + "\""); }
            catch (Exception ex) { Aviso("No se puede abrir la carpeta: " + Red.Explicar(ex)); }
        }
    }
}
