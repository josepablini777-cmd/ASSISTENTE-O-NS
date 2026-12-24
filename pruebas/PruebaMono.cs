// Un mono que toca todo al azar en el panel durante EXE_MONO_SEG segundos (60) con la semilla EXE_MONO. No abre programas ni herramientas (ni Intro ni números).
// Al acabar: 0 errores internos, y el panel tiene que seguir contestando.
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Reflection; using System.Windows.Forms;
namespace Exe.Pruebas
{
    static class PruebaMono
    {
        [STAThread]
        static void Main()
        {
            foreach (var (k, v) in new[] { ("EXE_UNICO", "mono" + Environment.GetEnvironmentVariable("EXE_MONO")), ("EXE_VOZ_PRUEBA", "1"), ("EXE_FONDO_PRUEBA", "1"), ("EXE_YT_PRUEBA", "1") }) Environment.SetEnvironmentVariable(k, v);
            int semilla = int.Parse(Environment.GetEnvironmentVariable("EXE_MONO") ?? "1"), seg = int.Parse(Environment.GetEnvironmentVariable("EXE_MONO_SEG") ?? "60"); var az = new Random(semilla);
            Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Posicion = false; VentanaPanel.Arrancar = pi => { };
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; Bandeja.Crear(false);
            var skins = App.OrdenSkins.Where(x => !App.Archivadas.Contains(x)).ToList(); var log = new List<string>(); var web = App.Botones.First(b => !b.Abrir.StartsWith("c00lgui:"));
            const BindingFlags T = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var idle = typeof(VentanaPanel).GetMethod("IdleTick", T); var kp = typeof(VentanaPanel).GetMethod("OnKeyPress", T);
            void Fuera() { foreach (var f in Application.OpenForms.Cast<Form>().ToList()) if (f.Visible && f.Left > -3000) f.Location = new Point(-5000, 100); }
            int n = 0, t0 = 0, errAntes = 0; var err = Path.Combine(Path.GetTempPath(), "exe_errores.txt"); var veces = new Dictionary<string, int>();
            var ac = new (string n, int peso, Action a)[]
            {
                ("letra", 12, () => kp.Invoke(p, new object[] { new KeyPressEventArgs("abcdeghimnorstuv ñ"[az.Next(18)]) })),
                ("tecla", 12, () => p.TeclaPanel(new[] { Keys.Escape, Keys.Tab, Keys.Tab | Keys.Shift, Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Back }[az.Next(8)])),
                ("rueda", 8, () => p.Rueda(new Point(az.Next(700), az.Next(400)), az.Next(2) == 0 ? 120 : -120)),
                ("skin", 6, () => p.AplicarSkin(skins[az.Next(skins.Count)])),
                ("menu skins", 3, () => { p.ModoSkins = !p.ModoSkins; p.Pagina = 0; p.MostrarPagina(); }),
                ("charla", 3, () => p.IniciarDiscusion()),
                ("actor", 14, () => { var ids = p.ActorIds.ToList(); if (ids.Count > 0) p.Es.ClicActor(ids[az.Next(ids.Count)]); }),
                ("raton", 10, () => p.Es.RatonAbajo(new PointF(az.Next(20, 760), az.Next(20, 400)), az.Next(4) == 0 ? MouseButtons.Right : MouseButtons.Left)),
                ("abrir app", 8, () => p.Lanzar(web)),
                ("no encontrada", 3, () => p.Es.NoEncontrada(web)),
                ("idle", 8, () => idle.Invoke(p, null)), ("idle skin", 8, () => p.Es.Idle(az.Next(100))),
                ("roto", 1, () => p.Es.AlRomperse()),
                ("saltar", 6, () => p.SaltarIntro()),
                ("glitch", 2, () => p.Glitch(6, "...")),
                ("esconder", 2, () => { if (p.Escondido) p.Reaparecer(); else p.Esconder(); }),
                ("minimizar", 1, () => p.WindowState = p.WindowState == FormWindowState.Minimized ? FormWindowState.Normal : FormWindowState.Minimized),
                ("og", 2, () => { if (p.Ocupado) return; App.Aj.PanelAspecto = Disposicion.Og ? "nuevo" : "og"; p.Construir(); }),
                ("tamaño", 1, () => { if (p.Ocupado) return; App.Aj.Tamano = new[] { 1.0, 1.2, 1.5 }[az.Next(3)]; App.K = (float)(App.DpiBase * App.Aj.Tamano); p.Construir(); Herramientas.Reescalar(); }),
                ("epilepsia", 1, () => App.Aj.Epilepsia = !App.Aj.Epilepsia), ("intros", 1, () => App.Aj.Intros = !App.Aj.Intros), ("orden", 1, () => { App.Aj.OrdenBotones = App.Aj.OrdenBotones == "uso" ? "mano" : "uso"; if (!p.Ocupado) p.MostrarPagina(); }),
                ("no molestar", 1, () => { if (NoMolestar.Activo) NoMolestar.Quitar(); else NoMolestar.Poner(30); }),
                ("ajustes", 1, () => { if (VentanaAjustes.VAj == null) VentanaAjustes.Mostrar(new[] { "panel", "personaje", "barra", "gasta", "descargas" }[az.Next(5)]); else VentanaAjustes.CerrarAjustes(); }),
                ("vault", 1, () => { if (VentanaAjustes.VAr == null) VentanaAjustes.MostrarVault(); else VentanaAjustes.VAr.Close(); }),
            };
            int suma = ac.Sum(x => x.peso); var r = new Timer { Interval = 45 };
            r.Tick += (s, e) =>
            {
                Fuera(); if (p.AvisoAbierto) { p.CerrarAviso(); return; } if (t0 == 0) t0 = App.Ahora;
                if (App.Ahora - t0 > seg * 1000) { r.Stop(); if (p.Escondido) p.Reaparecer(); p.SaltarIntro(); Console.WriteLine($"acciones {n}: " + string.Join(", ", veces.OrderBy(x => x.Key).Select(x => x.Key + " " + x.Value))); Application.ExitThread(); return; }
                int k = az.Next(suma); var x = ac[0]; foreach (var y in ac) { if (k < y.peso) { x = y; break; } k -= y.peso; }
                n++; veces[x.n] = veces.TryGetValue(x.n, out var z) ? z + 1 : 1; log.Add($"{x.n} [{p.SkinNombre}{(Disposicion.Og ? " og" : "")}{(p.IntroActiva ? " intro" : "")}{(p.Escondido ? " escondido" : "")}{(p.Discutiendo ? " charla" : "")}]");
                if (p.Escondido && (x.n == "actor" || x.n == "raton" || x.n.StartsWith("idle"))) return;   // escondido no se puede tocar
                try { x.a(); } catch (Exception ex) { Console.WriteLine("FALLA " + log.Last() + "  tras " + string.Join(" > ", log.Skip(Math.Max(0, log.Count - 6))) + "\n   " + (ex is TargetInvocationException ti ? ti.InnerException : ex)); }
                int hay = File.Exists(err) ? File.ReadAllLines(err).Length : 0; if (hay > errAntes) { Console.WriteLine("ERROR INTERNO tras " + string.Join(" > ", log.Skip(Math.Max(0, log.Count - 6))) + "\n" + string.Join("\n", File.ReadAllLines(err).Skip(errAntes).Take(9))); errAntes = hay; }
            };
            p.Shown += (s, e) => r.Start(); Application.Run(p); Console.WriteLine("FIN semilla " + semilla + ", errores internos: " + (File.Exists(err) ? "SÍ" : "0"));
        }
    }
}
