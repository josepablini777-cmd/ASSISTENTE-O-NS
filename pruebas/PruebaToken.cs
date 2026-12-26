// La skin Token fuera de la pantalla: intro, cada CD, cada pestaña, hablar, clics. Fotos en %TEMP%\exe_pruebas\asha: PRUEBA=PruebaToken bash pruebas/asha.sh <carpeta nueva>
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Windows.Forms;
namespace Exe.Pruebas
{
    public static class PruebaToken
    {
        [STAThread]
        public static void Main()
        {
            var sal = Path.Combine(Path.GetTempPath(), @"exe_pruebas\asha"); Directory.CreateDirectory(sal); var log = new List<string>(); int fallos = 0, n = 0;
            Programa.Iniciar(); var aj = App.Aj; aj.Sonido = false; aj.Posicion = false; aj.Guia = true; aj.Intros = false; aj.Epilepsia = false; aj.Tamano = 1.2; App.K = 1.2f; VentanaPanel.Arrancar = pi => { };
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            void Foto(string q) { using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(sal, (++n).ToString("00") + " " + q + ".png")); } }
            int paso = 0; long espera = 0; bool intro = false; var t = new Timer { Interval = 60 };
            t.Tick += (s, e) =>
            {
                try
                {
                    p.Location = new Point(-5000, 100); if (p.AvisoAbierto) { p.CerrarAviso(); return; }
                    if (App.Ahora < espera) return;
                    if (intro && p.IntroActiva) { using (var b = new Bitmap(p.IOv.Width, p.IOv.Height)) { p.IOv.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(Path.Combine(sal, "i" + (++n).ToString("00") + ".png")); } espera = App.Ahora + 900; return; }
                    if (p.Ocupado) return;
                    switch (paso++)
                    {
                        case 0: if (p.SkinNombre != "Token") p.AplicarSkin("Token"); espera = App.Ahora + 2500; break;
                        case 1: Foto("llega"); p.Es.ClicActor("K"); espera = App.Ahora + 300; break;
                        case 2: Foto("clic"); espera = App.Ahora + 2500; break;
                        case 3: Foto("tras clic"); p.Es.ClicActor("K"); espera = App.Ahora + 2500; break;
                        case 4: Foto("otro"); p.Pestana = 1; p.MostrarPagina(); p.Es.Idle(0); espera = App.Ahora + 2000; break;
                        case 5: Foto("video"); p.Pestana = 3; p.MostrarPagina(); p.Es.Idle(1); espera = App.Ahora + 2000; break;
                        case 6: Foto("mi pc"); p.Es.AlAbrirApp(App.Botones[0], p.Sk.Frases[1]); espera = App.Ahora + 1500; break;
                        case 7: Foto("abre"); aj.Intros = true; intro = true; p.AplicarSkin("Tetra"); break;
                        case 8: n = 50; p.AplicarSkin("Token"); espera = App.Ahora + 300; break;
                        case 9: espera = App.Ahora + 1500; break;
                        case 10: Foto("tras la intro"); intro = false; aj.Intros = false; for (int i = 0; i < 5; i++) p.Es.ClicActor("K"); espera = App.Ahora + 700; break;
                        case 11: Foto("breakcore 1"); espera = App.Ahora + 1000; break;
                        case 12: Foto("breakcore 2"); espera = App.Ahora + 4500; break;
                        case 13: Foto("tras breakcore"); foreach (Control c in p.Controls) if (c is Button bb && bb.Text == "Skins") { bb.PerformClick(); break; } espera = App.Ahora + 900; break;
                        case 14: Foto("menu de skins"); break;
                        default: t.Stop(); p.Close(); break;
                    }
                }
                catch (Exception ex) { fallos++; log.Add("ERROR " + ex); t.Stop(); p.Close(); }
            };
            p.Shown += (s, e) => t.Start(); Application.Run(p); log.Add(fallos + " fallos"); File.WriteAllLines(Path.Combine(sal, "resultado.txt"), log);
        }
    }
}
