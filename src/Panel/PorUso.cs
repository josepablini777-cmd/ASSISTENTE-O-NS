// BOTONES ORDENADOS POR USO (Ajustes > "Ordenar botones": a mano / por uso). Los clics se cuentan en Nucleo\Usos.cs.
// Para que un botón no se mueva justo cuando vas a pulsarlo, el orden nuevo solo se aplica con el ratón fuera del panel.
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public partial class VentanaPanel
    {
        List<BotonDef> ordenUso; int ordenVer = -1;
        Timer usoTimer;

        /// los botones del panel en el orden en que se ven
        public List<BotonDef> BotonesEnOrden()
        {
            if (App.Aj.OrdenBotones != "uso") { ordenUso = null; return App.Botones; }
            // primera vez, o se han editado los botones (Ajustes > Editar botones): se calcula ya
            if (ordenUso == null || ordenUso.Count != App.Botones.Count || !ordenUso.All(App.Botones.Contains))
            { ordenUso = Usos.Ordenar(App.Botones); ordenVer = Usos.Version; }
            if (usoTimer == null) { usoTimer = new Timer { Interval = 1000 }; usoTimer.Tick += (s, e) => Seguro(RevisarOrden); usoTimer.Start(); }
            return ordenUso;
        }

        // cada segundo: si ha cambiado el orden y el ratón no está encima del panel, se vuelve a dibujar la página
        void RevisarOrden()
        {
            if (App.Aj.OrdenBotones != "uso" || ordenUso == null || ordenVer == Usos.Version) return;
            if (Escondido || !Visible || ModoSkins || Ocupado || IntroActiva) return;
            if (Bounds.Contains(Cursor.Position)) return;
            var nuevo = Usos.Ordenar(App.Botones); ordenVer = Usos.Version;
            if (nuevo.SequenceEqual(ordenUso)) return;
            ordenUso = nuevo;
            MostrarPagina();
        }
    }
}
