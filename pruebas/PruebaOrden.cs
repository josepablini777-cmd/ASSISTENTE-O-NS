// Prueba: los botones por uso vienen puestos (24/12/2026). EXE_ORD = a (como el usuario: "mano" de serie y sin lista propia), b (con su botones.txt: se respeta), c (PC nuevo). Se usa con pruebas/orden.sh
using System; using System.IO; using System.Linq;
namespace Exe.Pruebas
{
    public static class PruebaOrden
    {
        [STAThread] static void Main()
        {
            var q = Environment.GetEnvironmentVariable("EXE_ORD"); if (q != "c") File.WriteAllText("ajustes.txt", "OrdenBotones = mano\r\nBotonesV = 10\r\n"); if (q == "b") File.WriteAllText("botones.txt", "Mío | notepad.exe\r\nMúsica | c00lgui:musica\r\n");
            Programa.Iniciar(); var antes = App.Aj.OrdenBotones; bool bien = antes == (q == "b" ? "mano" : "uso") && App.Aj.BotonesV == 19; if (q == "b") { var suyos = Botones.Cargar(); bien &= suyos[0].Nombre == "Mío" && suyos.Count(x => x.Abrir == "c00lgui:musica") == 1; }
            App.Aj.OrdenBotones = "mano"; App.Aj.Guardar(); Programa.Iniciar(); bien &= App.Aj.OrdenBotones == "mano";   // si luego lo quita, no se lo vuelve a poner
            var b = App.Botones; for (int i = 0; i < 3; i++) Usos.Contar(b[b.Count - 1]); bien &= Usos.Ordenar(b)[0] == b[b.Count - 1];
            Console.WriteLine((bien ? "OK    " : "FALLO ") + q + ": " + antes + ", " + App.Aj.BotonesV + ", el más usado primero: " + Usos.Ordenar(b)[0].Nombre);
        }
    }
}
