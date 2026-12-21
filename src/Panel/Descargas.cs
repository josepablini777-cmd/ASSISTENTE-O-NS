// AJUSTES > DESCARGAS: lo que el panel baja de internet (todo va en herramientas\, o en EXE_MOTOR en las pruebas).
//  - Motor de vídeos: yt-dlp + ffmpeg (con ffprobe) + deno. Lo instala el Descargador.
//  - Compresor 7-Zip (Taller: ZIP / 7Z, EXTRAER): si el PC ya tiene 7-Zip se usa ese y aquí no ocupa nada.
//  - IA "quitar fondos" (Taller) e IA "separar voces" (Editor): un modelo cada una + su marca <kit>.ok en herramientas\ia.
//    Las dos comparten la base de Python (uv, python, venv): se borra al quitar la última IA.
// Descargar abre la herramienta que lo instala (el progreso se ve allí). Borrar pide un segundo clic y no deja si se está usando.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class VentanaAjustes
    {
        public static Form VDes;
        static Timer desTimer;
        static bool desMidiendo;

        class Componente
        {
            public string Clave, Nombre, Para;
            public Label Estado; public Button Bajar, Borrar;
            public int ConfirmarHasta;               // Borrar: hay que pulsar otra vez antes de este momento
            public long Bytes = -1;                  // medido en segundo plano
        }
        static List<Componente> desComp;
        static Label desBase, desAviso;

        static string IaDir => Path.Combine(Motor.Dir, "ia");

        public static void MostrarDescargas()
        {
            if (VDes != null && !VDes.IsDisposed) { VDes.Show(); VDes.Activate(); return; }
            var f = Nueva("Descargas", 470, 380);
            var t = Texto("DESCARGAS", 14, 10, 440); t.Font = G.Fnt("Segoe UI", 11, FontStyle.Bold); t.ForeColor = Tema.TCL(60);
            f.Controls.Add(t);
            f.Controls.Add(Texto("Lo que el panel baja de internet para sus herramientas. Puedes bajarlo aquí o borrar lo que no uses.", 14, 36, 440, true, 34));
            desComp = new List<Componente>
            {
                new Componente { Clave = "motor", Nombre = "Motor de vídeos", Para = "yt-dlp, ffmpeg y deno. Para el Descargador; ffmpeg también lo usan Música, Taller y Editor." },
                new Componente { Clave = "fondo", Nombre = "IA: quitar fondos", Para = "Para el Taller: quita el fondo de fotos y vídeos." },
                new Componente { Clave = "voz", Nombre = "IA: separar voces", Para = "Para el Editor: los botones SIN VOZ y SOLO VOZ." },
                new Componente { Clave = "7zip", Nombre = "Compresor (7-Zip)", Para = "Para el Taller: ZIP / 7Z y EXTRAER (.zip, .rar, .7z...)." },
            };
            int y = 78;
            foreach (var c in desComp)
            {
                var cc = c;
                var n = Texto(c.Nombre, 14, y, 300); n.Font = G.Fnt("Segoe UI", 9.5, FontStyle.Bold);
                var d = Texto(c.Para, 14, y + 20, 300, true, 32);
                c.Estado = Texto("...", 14, y + 52, 300);
                c.Bajar = Boton("Descargar", 326, y + 4, 130, () => Bajar(cc), G.C(40, 110, 60));
                c.Borrar = Boton("Borrar", 326, y + 40, 130, () => Borrar(cc), G.C(120, 40, 46));
                c.Bajar.ForeColor = c.Borrar.ForeColor = Color.White;
                f.Controls.AddRange(new Control[] { n, d, c.Estado, c.Bajar, c.Borrar });
                y += 84;
            }
            desBase = Texto("", 14, y, 440, true, 20); y += 22;
            desAviso = Texto("", 14, y, 440, false, 20); desAviso.ForeColor = Amarillo; y += 26;
            f.Controls.AddRange(new Control[] { desBase, desAviso,
                Boton("Abrir la carpeta", 14, y, 150, AbrirCarpeta),
                Boton("Cerrar", 366, y, 90, () => VDes.Close()) });
            f.ClientSize = new Size(470, y + 42);
            G.Escalar(f);
            VDes = f;
            desTimer?.Dispose();
            desTimer = new Timer { Interval = 1000 };
            int vuelta = 0;
            desTimer.Tick += (s, e) => Seguro(() => { DesRefrescar(); if (++vuelta % 4 == 0) Medir(); });
            f.FormClosed += (s, e) => { if (VDes == f) { VDes = null; desTimer?.Stop(); } };
            DesRefrescar(); Medir();
            Centrar(f);
            f.Show();
            desTimer.Start();
        }

        // ---------- qué hay ----------
        static string[] MotorPiezas => new[] { Path.Combine(Motor.Dir, "yt-dlp.exe"), Path.Combine(Motor.Dir, @"ffmpeg\ffmpeg.exe"), Path.Combine(Motor.Dir, "deno.exe") };
        static readonly string[] MotorNombres = { "yt-dlp", "ffmpeg", "deno" };
        static bool Hay(Componente c) => c.Clave == "motor" ? MotorPiezas.All(File.Exists) : c.Clave == "7zip" ? Siete.Exe != "" : Taller.KitListo(c.Clave);
        static bool Algo(Componente c) => c.Clave == "7zip" ? Directory.Exists(Siete.Dir) : c.Clave == "motor" ? MotorPiezas.Any(File.Exists) || Directory.Exists(Path.Combine(Motor.Dir, "ffmpeg"))
            : File.Exists(Path.Combine(IaDir, c.Clave + ".ok")) || Taller.KitModelos(c.Clave).Any(m => File.Exists(Path.Combine(IaDir, "modelos", m)));
        static int Estimado(Componente c) => c.Clave == "motor" ? 23 + 88 + 42 : c.Clave == "7zip" ? Siete.Mb : Taller.KitMb(c.Clave);

        // lo que está instalando o usando ahora mismo cada herramienta
        static string Ocupado(Componente c)
        {
            if (c.Clave == "7zip") return Taller.Trabajando ? "el Taller está trabajando" : null;
            if (c.Clave == "motor")
            {
                if (Descargador.EstaOcupado) return "el Descargador está trabajando";
                if (Taller.Trabajando) return "el Taller está trabajando";
                if (EditorNuevo.Trabajando || Editor.E != null && Editor.E.Trabajo != null) return "el Editor está trabajando";
                if (Musica.Sonando) return "Música está sonando";
                return null;
            }
            if (Taller.Trabajando) return "el Taller está trabajando";
            if (EditorNuevo.Trabajando || Editor.E != null && Editor.E.Trabajo != null) return "el Editor está trabajando";
            return null;
        }
        static string Instalando(Componente c)
        {
            if (c.Clave == "7zip") return Siete.Instalando ? "Descargando..." : null;
            if (c.Clave == "motor") return Descargador.EstaOcupado && !MotorPiezas.All(File.Exists) && Descargador.Instalando ? "Descargando... (mira el Descargador)" : null;
            if (Taller.Trabajando && Taller.InstalandoKit == c.Clave) return "Descargando... (mira el Taller)";
            return null;
        }

        static void DesRefrescar()
        {
            if (VDes == null || VDes.IsDisposed) return;
            foreach (var c in desComp)
            {
                bool hay = Hay(c), algo = Algo(c);
                var ins = Instalando(c);
                string tam = c.Bytes > 0 ? Mb(c.Bytes) : null;
                if (ins != null) { c.Estado.Text = ins; c.Estado.ForeColor = Amarillo; }
                else if (hay && c.Clave == "7zip" && Siete.DelSistema) { c.Estado.Text = "✔ Usa el 7-Zip de tu PC (aquí no ocupa nada)"; c.Estado.ForeColor = G.C(120, 220, 130); }
                else if (hay) { c.Estado.Text = "✔ Instalado" + (tam != null ? "  ·  " + tam : ""); c.Estado.ForeColor = G.C(120, 220, 130); }
                else if (algo)
                {
                    var falta = c.Clave == "motor" ? " (falta " + string.Join(", ", MotorNombres.Where((n, i) => !File.Exists(MotorPiezas[i]))) + ")" : " (sin terminar)";
                    c.Estado.Text = "◐ A medias" + falta + (tam != null ? "  ·  " + tam : ""); c.Estado.ForeColor = Amarillo;
                }
                else { c.Estado.Text = $"✖ No instalado  ·  ocupa unos {Estimado(c)} MB"; c.Estado.ForeColor = G.C(160, 160, 176); }
                c.Bajar.Enabled = ins == null && !hay;
                c.Bajar.Text = algo && !hay ? "Terminar" : "Descargar";
                c.Borrar.Enabled = ins == null && algo;
                c.Bajar.BackColor = c.Bajar.Enabled ? G.C(40, 110, 60) : G.C(44, 52, 48);
                c.Borrar.BackColor = c.Borrar.Enabled ? G.C(120, 40, 46) : G.C(52, 44, 46);
                if (Environment.TickCount - c.ConfirmarHasta > 0 && c.Borrar.Text != "Borrar") c.Borrar.Text = "Borrar";
            }
            long baseB = BaseBytes;
            desBase.Text = Directory.Exists(IaDir) && baseB > 0
                ? $"Las dos IA comparten Python ({Mb(baseB)}). Se borra solo al quitar la última."
                : "Las dos IA comparten Python: se baja con la primera que instales.";
        }
        static string Mb(long b) => b >= 1024L * 1024 * 1024 ? $"{b / 1073741824.0:0.0} GB" : $"{Math.Max(1, (int)Math.Round(b / 1048576.0))} MB";

        // tamaños: en segundo plano (venv tiene miles de archivos)
        static long BaseBytes = -1;
        static void Medir()
        {
            if (desMidiendo || VDes == null) return;
            desMidiendo = true;
            var lista = desComp.ToList(); string dir = Motor.Dir, ia = IaDir;
            Task.Run(() =>
            {
                var r = new Dictionary<string, long>();
                long Arch(string p) { try { return File.Exists(p) ? new FileInfo(p).Length : 0; } catch { return 0; } }
                long Carp(string p) { try { return Directory.Exists(p) ? new DirectoryInfo(p).EnumerateFiles("*", SearchOption.AllDirectories).Sum(x => { try { return x.Length; } catch { return 0L; } }) : 0; } catch { return 0; } }
                r["motor"] = Arch(Path.Combine(dir, "yt-dlp.exe")) + Carp(Path.Combine(dir, "ffmpeg")) + Arch(Path.Combine(dir, "deno.exe"));
                long modelos = 0;
                foreach (var k in new[] { "fondo", "voz" }) { long s = Taller.KitModelos(k).Sum(m => Arch(Path.Combine(ia, "modelos", m))); r[k] = s; modelos += s; }
                r["7zip"] = Carp(Path.Combine(dir, "7zip"));
                r["base"] = Math.Max(0, Carp(ia) - modelos);
                return r;
            }).ContinueWith(tk =>
            {
                desMidiendo = false;
                var f = VDes; if (f == null || f.IsDisposed || tk.IsFaulted) return;
                try
                {
                    f.BeginInvoke(new Action(() => Seguro(() =>
                    {
                        foreach (var c in desComp) c.Bytes = tk.Result.TryGetValue(c.Clave, out var v) ? v : -1;
                        BaseBytes = tk.Result["base"];
                        DesRefrescar();
                    })));
                }
                catch { }
            });
        }

        // ---------- acciones ----------
        static void Bajar(Componente c)
        {
            var oc = Ocupado(c);
            if (c.Clave != "motor" && oc != null) { Aviso($"Ahora no: {oc}. Espera a que acabe."); return; }
            if (c.Clave == "7zip")
            {
                Siete.Instalar(t => Aviso(t), ok => Seguro(() => { Aviso(ok ? "7-Zip instalado." : "No se ha podido bajar 7-Zip. ¿Hay internet?"); DesRefrescar(); Medir(); }));
                Aviso("Descargando 7-Zip..."); DesRefrescar(); return;
            }
            if (c.Clave == "motor") Descargador.InstalarMotor(); else Taller.InstalarKit(c.Clave);
            Aviso(c.Clave == "motor" ? "Descargando el motor: el progreso sale en el Descargador." : "Descargando la IA: el progreso sale en el Taller. Tarda unos minutos.");
            DesRefrescar();
        }
        static void Borrar(Componente c)
        {
            var oc = Ocupado(c);
            if (oc != null) { Aviso($"Ahora no se puede borrar: {oc}."); return; }
            if (Environment.TickCount - c.ConfirmarHasta > 0)
            {
                c.ConfirmarHasta = Environment.TickCount + 4000; c.Borrar.Text = "Pulsa otra vez";
                Aviso(c.Clave == "motor" ? "Sin el motor no se pueden bajar vídeos (ni convertir en Taller y Editor)." : $"Se borrará {c.Nombre}. Puedes volver a bajarla cuando quieras.");
                return;
            }
            c.ConfirmarHasta = 0; c.Borrar.Text = "Borrar";
            var fallos = new List<string>();
            void Fuera(string p)
            {
                try
                {
                    if (File.Exists(p)) File.Delete(p);
                    else if (Directory.Exists(p)) Directory.Delete(p, true);
                }
                catch (Exception ex) { fallos.Add(Path.GetFileName(p)); App.Log("borrar " + p, ex); }
            }
            if (c.Clave == "7zip") Fuera(Siete.Dir);
            else             if (c.Clave == "motor")
            {
                Fuera(Path.Combine(Motor.Dir, "yt-dlp.exe")); Fuera(Path.Combine(Motor.Dir, "ffmpeg")); Fuera(Path.Combine(Motor.Dir, "deno.exe"));
            }
            else
            {
                foreach (var m in Taller.KitModelos(c.Clave)) Fuera(Path.Combine(IaDir, "modelos", m));
                Fuera(Path.Combine(IaDir, c.Clave + ".ok"));
                // si ya no queda ninguna IA, fuera también la base de Python (la carpeta ia entera)
                var otra = c.Clave == "fondo" ? "voz" : "fondo";
                if (!Algo(desComp.First(x => x.Clave == otra))) Fuera(IaDir);
            }
            Aviso(fallos.Count == 0 ? $"{c.Nombre}: borrado." : "No se ha podido borrar todo (" + string.Join(", ", fallos.Distinct()) + "): ¿está abierto? Cierra las herramientas y prueba otra vez.");
            DesRefrescar(); Medir();
        }
        static void Aviso(string t) { if (desAviso != null && !desAviso.IsDisposed) desAviso.Text = t; }
        static void AbrirCarpeta()
        {
            try { Directory.CreateDirectory(Motor.Dir); System.Diagnostics.Process.Start("explorer.exe", "\"" + Motor.Dir + "\""); }
            catch (Exception ex) { Aviso("No se puede abrir la carpeta: " + ex.Message); }
        }
    }
}
