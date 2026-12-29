// Arrastrar archivos al panel: sale un menú con lo que se puede hacer con ellos
//   Abrir en el Taller (cualquier archivo o carpeta) · Abrir en el Editor (vídeo y audio)
//   Pasar a texto (vídeo y audio) · Quitar la ubicación (fotos)
//   Poner de fondo (GIF, imagen o vídeo) · Buscar virus (cualquiera, también varios a la vez)
// Los controles del panel se rehacen al cambiar de skin (Construir): ControlAdded los engancha según aparecen.
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        public static readonly string[] ExtVideo = { ".mp4", ".mkv", ".webm", ".mov", ".avi", ".wmv", ".flv", ".m4v", ".ts" };
        public static readonly string[] ExtAudio = { ".mp3", ".wav", ".flac", ".m4a", ".ogg", ".opus", ".aac", ".wma" };
        public ContextMenuStrip MenuSoltar;   // el último menú (para las pruebas)

        void ActivarSoltar(Control c)
        {
            if (c.AllowDrop) return;   // ya enganchado
            c.AllowDrop = true;
            c.DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            c.DragDrop += (s, e) =>
            {
                if (!(e.Data.GetData(DataFormats.FileDrop) is string[] a) || a.Length == 0) return;
                // el menú después de soltar (si no, Windows sigue a mitad del arrastre)
                BeginInvoke(new Action(() => Seguro(() => SoltarArchivos(a).Show(Cursor.Position))));
            };
            c.ControlAdded += (s, e) => ActivarSoltar(e.Control);
            foreach (Control h in c.Controls) ActivarSoltar(h);
        }

        /// el menú de qué hacer con lo que se ha soltado
        public ContextMenuStrip SoltarArchivos(string[] rutas)
        {
            var m = new ContextMenuStrip();
            var r = rutas[0];
            var ext = Path.GetExtension(r).ToLowerInvariant();
            bool carpeta = Directory.Exists(r);
            string nombre = carpeta ? Path.GetFileName(r.TrimEnd('\\')) : Path.GetFileName(r);
            var titulo = rutas.Length > 1 ? $"{rutas.Length} archivos" : nombre;
            m.Items.Add(new ToolStripLabel(titulo) { Font = new System.Drawing.Font(m.Font, System.Drawing.FontStyle.Bold) });
            m.Items.Add(new ToolStripSeparator());
            var torrents = rutas.Where(Aria2.EsTorrent).ToArray();
            if (torrents.Length > 0)
                m.Items.Add(torrents.Length > 1 ? $"Descargar los {torrents.Length} torrents" : "Descargar el torrent", null, (s, e) => Seguro(() => { Torrent.Mostrar(); foreach (var t in torrents) Torrent.Añadir(t); }));
            var suya = rutas.FirstOrDefault(MiSkin.EsSkin); if (suya != null) { m.Items.Add("Añadir esta skin", null, (s, e) => Seguro(() => MiSkin.MostrarCon(suya))); MenuSoltar = m; return m; }
            m.Items.Add("Abrir en el Taller", null, (s, e) => Seguro(() => { Taller.Mostrar(r); Decir("Al Taller: " + nombre); }));
            if (!carpeta && Medio.DelEditor.Contains(ext))
                m.Items.Add("Abrir en el Editor", null, (s, e) => Seguro(() => { EditorNuevo.Mostrar(r); Decir("Al Editor: " + nombre); }));
            var papeles = rutas.Where(x => Oficina.Es(x) && File.Exists(x)).ToArray();
            if (papeles.Length > 0) m.Items.Add(papeles.Length > 1 ? "Abrirlos para leer y escribir" : "Abrir en " + OfiTipo.DeRuta(papeles[0]).Titulo, null, (s, e) => Seguro(() => { foreach (var x in papeles.Take(6)) Oficina.Abrir(x); }));
            var sonido = rutas.Where(x => ExtVideo.Concat(ExtAudio).Concat(Medio.MasAudio).Contains(Path.GetExtension(x).ToLowerInvariant()) && File.Exists(x)).ToArray();
            if (sonido.Length > 0) m.Items.Add("Pasar a texto lo que se dice", null, (s, e) => Seguro(() => ATexto.Mostrar(sonido)));
            var fotos = rutas.Where(x => FotoLimpia.Ext.Contains(Path.GetExtension(x).ToLowerInvariant()) && File.Exists(x)).ToArray();
            if (fotos.Length > 0) m.Items.Add(fotos.Length > 1 ? "Quitar la ubicación de las fotos" : "Quitar la ubicación de la foto", null, (s, e) => Seguro(() => FotoLimpia.Mostrar(fotos)));
            if (fotos.Length > 0) m.Items.Add(fotos.Length > 1 ? "Agrandar y mejorar las fotos" : "Agrandar y mejorar la foto", null, (s, e) => Seguro(() => Agrandar.MostrarCon(fotos.Where(x => Agrandar.Ext.Contains(Path.GetExtension(x).ToLowerInvariant())).ToArray())));
            var cancion = rutas.FirstOrDefault(x => Partes.Ext.Contains(Path.GetExtension(x).ToLowerInvariant()) && File.Exists(x)); if (cancion != null) m.Items.Add("Separar la canción por instrumentos", null, (s, e) => Seguro(() => Partes.MostrarCon(cancion)));
            var pdfs = rutas.Where(x => Path.GetExtension(x).Equals(".pdf", StringComparison.OrdinalIgnoreCase) && File.Exists(x)).ToArray(); if (pdfs.Length > 0) m.Items.Add(pdfs.Length > 1 ? "Juntar los PDF" : "Rellenar, firmar o cambiar el PDF", null, (s, e) => Seguro(() => Pdf.MostrarCon(pdfs)));
            if (rutas.Length == 1 && VerJuntos.EsVideo(r)) m.Items.Add("Verlo con mis amigos a la vez", null, (s, e) => Seguro(() => VerJuntos.MostrarCon(r)));
            m.Items.Add("Mandárselo a un amigo", null, (s, e) => Seguro(() => Mandar.MostrarCon(rutas)));
            if (!carpeta && (Animacion.Validas.Contains(ext) || FuenteFondo.EsVideo(r)))
                m.Items.Add("Poner de fondo", null, (s, e) => Seguro(() => { Fondo.Mostrar(); Fondo.Elegir(r); }));
            m.Items.Add(rutas.Length > 1 || carpeta ? "Buscar virus (todo)" : "Buscar virus", null, (s, e) => Seguro(() => Escaner.Mostrar(rutas)));
            MenuSoltar = m;
            return m;
        }
    }
}
