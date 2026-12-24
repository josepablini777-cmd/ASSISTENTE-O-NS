// TUTORIAL (una hoja en blanco): Tut-Fuente, Tut-Color, Tut-Maquetar, Mostrar-Tutorial.
// Una hoja de cuaderno con los pasos para personalizar los botones. Si no cabe, la hoja se mueve con la rueda del ratón.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VTut;
        // tipos: titulo, paso, normal, codigo, nota y hueco (línea en blanco)
        static readonly string[][] TextoTutorial =
        {
            new[] { "titulo", "Cómo poner tus propios botones" },
            new[] { "normal", "Puedes cambiar el orden de los botones del panel y añadir los tuyos: páginas web, programas, juegos, archivos o carpetas." },
            new[] { "hueco", "" },
            new[] { "paso", "1. Abre el editor" },
            new[] { "normal", "Pulsa el botón Ajustes (arriba del panel) y luego \"Editar botones...\". Verás la lista de todos tus botones, en orden." },
            new[] { "hueco", "" },
            new[] { "paso", "2. Cambia el orden" },
            new[] { "normal", "Haz clic en un botón de la lista y pulsa ▲ Subir o ▼ Bajar. El de arriba del todo es el primero del panel. Cada botón sale también en la pestaña de su tema (VÍDEO, JUEGOS, MI PC o WEB)." },
            new[] { "hueco", "" },
            new[] { "paso", "3. Añade un botón tuyo" },
            new[] { "normal", "Pulsa + Añadir y rellena:" },
            new[] { "normal", "•  Nombre: lo que pondrá en el botón. Mejor corto (unas 12 letras)." },
            new[] { "normal", "•  Qué abre: puede ser..." },
            new[] { "codigo", "una web:          roblox.com" },
            new[] { "codigo", "un programa:      notepad.exe   (o \"Archivo...\")" },
            new[] { "codigo", "una carpeta:      %USERPROFILE%\\Downloads" },
            new[] { "codigo", "un juego Steam:   steam://rungameid/730" },
            new[] { "normal", "•  Web por si no está instalado: opcional. Si el programa no está en el ordenador, se abre esta web." },
            new[] { "normal", "Pulsa Probar para comprobar que abre lo que quieres, y luego Aceptar." },
            new[] { "nota", "El botón nuevo aparece debajo del que tenías elegido en la lista." },
            new[] { "hueco", "" },
            new[] { "paso", "4. Edita o quita botones" },
            new[] { "normal", "Elige uno y pulsa Editar (o haz doble clic) para cambiarlo, o Quitar para borrarlo." },
            new[] { "hueco", "" },
            new[] { "paso", "5. Guarda" },
            new[] { "normal", "Pulsa Guardar y el panel se actualiza al momento. Si pulsas Cancelar, no cambia nada." },
            new[] { "hueco", "" },
            new[] { "paso", "¿Te has liado?" },
            new[] { "normal", "Pulsa \"De serie\" en el editor y vuelven los botones de siempre (YouTube, Word, Excel...)." },
            new[] { "hueco", "" },
            new[] { "paso", "Truco: con el Bloc de notas" },
            new[] { "normal", "Tus botones se guardan en botones.txt, en la carpeta del panel. Ábrelo con el Bloc de notas: una línea por botón, así:" },
            new[] { "codigo", "Nombre | qué abre | web si no está" },
            new[] { "codigo", "YouTube | https://www.youtube.com" },
            new[] { "codigo", "Discord | discord: | https://discord.com/app" },
            new[] { "codigo", "Descargas | %USERPROFILE%\\Downloads" },
            new[] { "nota", "Si borras botones.txt, vuelven los botones de serie. Cierra y abre el panel para ver los cambios hechos a mano." },
        };
        class LineaTut { public string T, K; public Font F; public RectangleF R; }
        static List<LineaTut> tutPos = new List<LineaTut>();

        static Font TutFuente(string tipo)
        {
            switch (tipo)
            {
                case "titulo": return G.Fnt("Segoe Print", 15, FontStyle.Bold);
                case "paso": return G.Fnt("Segoe UI", 11, FontStyle.Bold);
                case "codigo": return G.Fnt("Consolas", 9.5);
                case "nota": return G.Fnt("Segoe UI", 9, FontStyle.Italic);
                default: return G.Fnt("Segoe UI", 10);
            }
        }
        static Color TutColor(string tipo)
        {
            switch (tipo) { case "titulo": return G.C(30, 40, 120); case "paso": return G.C(200, 30, 60); case "codigo": return G.C(20, 90, 150); case "nota": return G.C(110, 110, 120); default: return G.C(30, 30, 36); }
        }
        // coloca cada línea en la hoja (en píxeles) y devuelve el alto total
        static int TutMaquetar(Control papel)
        {
            float Z = App.K; float x = 56 * Z, ancho = papel.Width - x - 18 * Z, y = 16 * Z;
            foreach (var l in tutPos) l.F?.Dispose();
            tutPos = new List<LineaTut>();
            using (var g = papel.CreateGraphics())
                foreach (var l in TextoTutorial)
                {
                    string tipo = l[0], txt = l[1];
                    if (tipo == "hueco") { y += 10 * Z; continue; }
                    var f = TutFuente(tipo);
                    float xx = tipo == "codigo" ? x + 16 * Z : x;
                    float h = g.MeasureString(txt, f, (int)(ancho - (xx - x))).Height;
                    tutPos.Add(new LineaTut { T = txt, K = tipo, F = f, R = new RectangleF(xx, y, ancho - (xx - x), h + 2) });
                    y += h + (tipo == "titulo" || tipo == "paso" ? 4 * Z : 2 * Z);
                }
            return (int)(y + 20 * Z);
        }

        public static void MostrarTutorial()
        {
            if (VTut != null && !VTut.IsDisposed) { VentanaHerr.AlaVista(VTut); VTut.Activate(); return; }
            var f = Nueva("Tutorial: tus botones", 520, 500); f.BackColor = G.C(206, 198, 186);
            // marco con barra de desplazamiento y, dentro, la hoja de papel
            var marco = new System.Windows.Forms.Panel { Location = new Point(16, 14), Size = new Size(488, 434), BackColor = Color.White, AutoScroll = true };
            var papel = new System.Windows.Forms.Panel { Location = Point.Empty, Size = new Size(468, 434), BackColor = Color.White };
            G.DobleBuffer(papel);
            papel.Paint += (s, e) => Seguro(() =>
            {
                var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; float Z = App.K;
                // rayas azules, margen rojo y agujeros de cuaderno
                using (var lin = new Pen(G.C(205, 222, 242), Z))
                    for (float yy = 30 * Z; yy < papel.Height; yy += 22 * Z) g.DrawLine(lin, 0, yy, papel.Width, yy);
                using (var mg = new Pen(G.C(236, 120, 130), 1.5f * Z)) g.DrawLine(mg, 42 * Z, 0, 42 * Z, papel.Height);
                using (var ag = new SolidBrush(G.C(206, 198, 186)))
                    for (float yy = 110 * Z; yy < papel.Height; yy += 260 * Z) g.FillEllipse(ag, 14 * Z, yy, 16 * Z, 16 * Z);
                foreach (var p in tutPos)
                {
                    if (p.K == "codigo") using (var fd = new SolidBrush(G.C(160, 238, 244, 252))) g.FillRectangle(fd, p.R.X - 6 * Z, p.R.Y, p.R.Width + 6 * Z, p.R.Height);
                    using (var br = new SolidBrush(TutColor(p.K))) g.DrawString(p.T, p.F, br, p.R);
                }
            });
            marco.Controls.Add(papel);
            // la rueda del ratón mueve la hoja aunque el ratón esté encima del papel
            papel.MouseEnter += (s, e) => marco.Focus();
            var cer = Boton("Cerrar", 404, 460, 100, () => VTut.Close());
            var edi = Boton("Abrir el editor", 254, 460, 140, () => MostrarEditorBotones(), G.C(255, 200, 90)); edi.ForeColor = G.C(20, 20, 24);
            f.Controls.AddRange(new Control[] { marco, cer, edi });
            G.Escalar(f);
            // la hoja ocupa todo el ancho (menos la barra) y tan alta como el texto
            papel.Width = marco.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            papel.Height = Math.Max(marco.ClientSize.Height, TutMaquetar(papel));
            VTut = f; TutMarco = marco;
            f.FormClosed += (s, e) => { if (VTut == f) VTut = null; foreach (var l in tutPos) l.F?.Dispose(); tutPos = new List<LineaTut>(); };
            Centrar(f);
            f.Show();
        }
        public static System.Windows.Forms.Panel TutMarco;
    }
}
