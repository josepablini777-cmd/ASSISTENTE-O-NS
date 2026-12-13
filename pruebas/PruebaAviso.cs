// Prueba del aviso de epilepsia FUERA de la pantalla: captura, pulsa "modo seguro" dos veces y "continuar".
// compilar.ps1 -Salida pruebas\bin\PruebaAviso.exe -Extra pruebas\PruebaAviso.cs -Main Exe.Pruebas.PruebaAviso
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaAviso
    {
        [STAThread]
        public static void Main()
        {
            var sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "aviso"); Directory.CreateDirectory(sal);
            var aj = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(aj) ? File.ReadAllBytes(aj) : null;
            var res = new System.Collections.Generic.List<string>();
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                int paso = 0;
                var t = new Timer { Interval = 400 };
                t.Tick += (s, e) =>
                {
                    p.Location = new Point(-5000, 100);
                    var bs = p.Controls.OfType<Panel>().SelectMany(x => x.Controls.OfType<Button>()).Where(b => b.Text.Contains("MODO SEGURO") || b.Text.Contains("CONTINUAR")).ToList();
                    void Foto(string n) { using (var bmp = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(bmp, new Rectangle(0, 0, p.Width, p.Height)); bmp.Save(Path.Combine(sal, n + ".png")); } }
                    switch (paso++)
                    {
                        case 1:
                            var ov = (Control)bs[0].Parent;
                            res.Add($"abierto={p.AvisoAbierto} ocupado={p.Ocupado} botones={bs.Count} epi={App.Aj.Epilepsia} delante={p.Controls.GetChildIndex(ov) == 0} tapa={ov.Size == p.ClientSize}");
                            using (var bo = new Bitmap(ov.Width, ov.Height)) { ov.DrawToBitmap(bo, new Rectangle(0, 0, ov.Width, ov.Height)); bo.Save(Path.Combine(sal, "1_aviso.png")); } bs[0].PerformClick(); break;
                        case 2: res.Add($"tras clic1: epi={App.Aj.Epilepsia} texto='{bs[0].Text}'"); Foto("2_seguro"); bs[0].PerformClick(); break;
                        case 3: res.Add($"tras clic2: epi={App.Aj.Epilepsia} texto='{bs[0].Text}'"); bs[1].PerformClick(); break;
                        case 5: res.Add($"tras continuar: abierto={p.AvisoAbierto} ocupado={p.Ocupado}"); Foto("3_panel"); t.Stop(); p.Close(); break;
                    }
                };
                p.Shown += (s, e) => t.Start();
                Application.Run(p);
            }
            catch (Exception ex) { res.Add("FALLO: " + ex); }
            finally { if (ajG != null) File.WriteAllBytes(aj, ajG); else if (File.Exists(aj)) File.Delete(aj); }
            var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
            if (File.Exists(err)) res.Add("errores: " + File.ReadAllText(err));
            File.WriteAllLines(Path.Combine(sal, "resultado.txt"), res);
        }
    }
}
