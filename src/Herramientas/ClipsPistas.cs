// =====================================================================
//  Clips: TUS AMIGOS EN OTRA PISTA (28/12/2026; ajuste ClipPistas). El clip se oye igual que siempre (pista 1 = todo), pero dentro lleva además
//  «Juego» (todo menos el programa de hablar), «Amigos» (solo ese programa) y «Tu voz» si el micro está puesto. Así después se puede bajar o quitar a los amigos (SONIDO, en la lista).
//  Cómo: Windows 10 20348 / 11 deja escuchar un solo programa y sus hijos («process loopback»), o todo menos él. Sin instalar nada. Discord dentro del navegador no se puede separar.
//  Si el programa de hablar no está abierto o Windows no deja, el clip sale como siempre.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    /// abre la escucha de un solo programa (con sus hijos), o de todo menos él
    static class SonidoDe
    {
        [StructLayout(LayoutKind.Sequential)] struct Que { public int Tipo; public int Pid; public int Modo; }
        [StructLayout(LayoutKind.Sequential)] struct Prop { public ushort Vt, A, B, C; public int Cb; public IntPtr Datos; }
        [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IOper { [PreserveSig] int GetActivateResult(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFin { void ActivateCompleted(IOper op); }
        [ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAgil { }
        [DllImport("mmdevapi.dll", ExactSpelling = true)] static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string id, ref Guid iid, ref Prop p, IFin fin, out IOper op);
        class Fin : IFin, IAgil { public readonly ManualResetEventSlim Ya = new ManualResetEventSlim(); public void ActivateCompleted(IOper op) => Ya.Set(); }
        public static bool SePuede => Environment.OSVersion.Version.Build >= 20348;

        public static object Abrir(int pid, bool menosEl)
        {
            var q = new Que { Tipo = 1, Pid = pid, Modo = menosEl ? 1 : 0 }; var m = Marshal.AllocHGlobal(Marshal.SizeOf<Que>());
            try
            {
                Marshal.StructureToPtr(q, m, false); var p = new Prop { Vt = 65 /* un bloque de datos */, Cb = Marshal.SizeOf<Que>(), Datos = m }; var iid = typeof(GrabaSonido.IAudioClient).GUID; var fin = new Fin();
                Altavoz.Ok(ActivateAudioInterfaceAsync(@"VAD\Process_Loopback", ref iid, ref p, fin, out var op)); if (!fin.Ya.Wait(4000)) throw new Exception("Windows no contesta al pedir el sonido de un programa."); Altavoz.Ok(op.GetActivateResult(out int hr, out var o)); Altavoz.Ok(hr); return o;
            }
            finally { Marshal.FreeHGlobal(m); }
        }
        static readonly string[] DeHablar = { "Discord", "DiscordPTB", "DiscordCanary", "Vesktop", "ts3client_win64", "TeamSpeak", "mumble", "Guilded" };
        /// el programa de hablar que esté abierto (el primero de los suyos: los demás son hijos). 0 = ninguno
        public static int PidAmigos()
        {
            // una sola pasada por los procesos: preguntar por cada nombre los recorría todos ocho veces
            int pid = 0, cual = int.MaxValue; var antes = DateTime.MaxValue; foreach (var p in Process.GetProcesses()) using (p) try { int i = Array.FindIndex(DeHablar, n => n.Equals(p.ProcessName, StringComparison.OrdinalIgnoreCase)); if (i < 0 || i > cual) continue; var de = p.StartTime; if (i < cual || de < antes) { cual = i; antes = de; pid = p.Id; } } catch { }
            return pid;
        }
        public static bool Vivo(int pid) { try { using (var p = Process.GetProcessById(pid)) return !p.HasExited; } catch { return false; } }
    }

    public static partial class Clips
    {
        static GrabaSonido amigos, resto; static int pidAmigos, mirarAmigos; public static Func<int> PruebaAmigos;
        public static bool AmigosAparte => amigos != null && amigos.Abierto && resto != null && resto.Abierto;
        static bool QuierePistas => App.Aj.ClipPistas && SonidoDe.SePuede;
        /// se ha abierto o cerrado Discord mientras se graba. Lo que se busca, fuera del hilo de las ventanas
        static async void MirarAmigos()
        {
            if (!QuierePistas || video == null || Guardando || unchecked(App.Ahora - mirarAmigos) < 0) return; mirarAmigos = App.Ahora + 5000;
            try
            {
                var v = video; int era = pidAmigos; int pid = await Task.Run(() => era != 0 && SonidoDe.Vivo(era) ? era : PruebaAmigos?.Invoke() ?? SonidoDe.PidAmigos()); if (v != video || video == null || pid == pidAmigos || Guardando) return;
                PararPistas(); pidAmigos = pid; if (pid == 0) return; int s = App.Aj.ClipSeg + Margen; amigos = new GrabaSonido(pid, false, video.Q0, s); resto = new GrabaSonido(pid, true, video.Q0, s);
            }
            catch (Exception ex) { App.Log("clips amigos", ex); }
        }
        static void PararPistas() { amigos?.Parar(); resto?.Parar(); amigos = resto = null; pidAmigos = 0; }

        /// las pistas de más de un clip: (nombre, sonido). Vacía si no hay nada que separar
        static List<(string n, int[] a)> Pistas(GrabaSonido so, GrabaSonido mi, GrabaSonido am, GrabaSonido re, double de, int largo)
        {
            var l = new List<(string, int[])>(); if (am == null || re == null || am.Recibidas == 0 || am.Nivel(de, de + largo / 2 / (double)GrabaSonido.Hz) < -80) return l;
            int[] Saca(GrabaSonido g) { var a = new int[largo]; g.Sumar(a, de); return a; }
            var r = Saca(re); int hueco = (int)Math.Max(0, Math.Min(largo / 2, (Math.Max(am.Primera, re.Primera) - de) * GrabaSonido.Hz)) * 2; if (hueco > 0 && so != null) { var t = Saca(so); Array.Copy(t, 0, r, 0, hueco); }   // de antes de abrirse Discord: lo que sonaba era todo juego
            l.Add(("Juego", r)); l.Add(("Amigos", Saca(am))); if (mi != null) l.Add(("Tu voz", Saca(mi))); return l;
        }
        static (int cod, string err) UnirPistas(string ts, string wav, List<(string n, string wav)> p, string sal)
        {
            var a = new List<string> { "-y", "-hide_banner", "-loglevel", "error", "-nostdin", "-i", ts, "-i", wav }; foreach (var x in p) { a.Add("-i"); a.Add(x.wav); }
            a.AddRange(new[] { "-map", "0:v", "-map", "1:a" }); for (int i = 0; i < p.Count; i++) { a.Add("-map"); a.Add(i + 2 + ":a"); }
            a.AddRange(new[] { "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-metadata:s:a:0", "handler_name=Todo", "-disposition:a:0", "default" }); for (int i = 0; i < p.Count; i++) a.AddRange(new[] { "-metadata:s:a:" + (i + 1), "handler_name=" + p[i].n, "-disposition:a:" + (i + 1), "0" });
            a.AddRange(new[] { "-movflags", "+faststart", sal }); return Correr(a, 60000);
        }
        static string FichaPistas(string clip) => Path.ChangeExtension(MiniDe(clip), ".pistas");
        public static string[] PistasDe(string clip) { try { var f = FichaPistas(clip); return File.Exists(f) ? File.ReadAllLines(f) : new string[0]; } catch { return new string[0]; } }

        static bool cambiando;
        /// otro clip igual, con los amigos a ese volumen (0 = sin ellos) y el juego a ese. El de antes no se toca
        public static async Task<string> OtroSonido(string clip, double juego, double amig, string coletilla)
        {
            if (cambiando) return null; cambiando = true; Estado("Cambiando el sonido…", false, 60000);
            try
            {
                var pi = PistasDe(clip); if (pi.Length < 2) throw new Exception("ese clip no lleva a tus amigos aparte."); var bas = Path.Combine(Carpeta, Path.GetFileNameWithoutExtension(clip) + " (" + coletilla + ")"); var sal = bas + ".mp4"; for (int i = 2; File.Exists(sal); i++) sal = bas + " " + i + ".mp4"; string N(double x) => x.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                var f = $"[0:a:1]volume={N(juego)}[a];[0:a:2]volume={N(amig)}[b];" + (pi.Length > 2 ? "[a][b][0:a:3]amix=inputs=3" : "[a][b]amix=inputs=2") + ":duration=longest:normalize=0,alimiter=limit=0.97:level=0[s]"; var parte = Path.Combine(Tmp, Guid.NewGuid().ToString("N") + ".mp4"); Directory.CreateDirectory(Tmp);
                await Task.Run(() => { try { var (cod, err) = Correr(new[] { "-y", "-hide_banner", "-loglevel", "error", "-nostdin", "-i", clip, "-filter_complex", f, "-map", "0:v", "-map", "[s]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", parte }, 120000); if (cod != 0) throw new Exception("el motor de vídeos ha fallado. " + err); File.Move(parte, sal); Mini(sal); } finally { try { File.Delete(parte); } catch { } } });
                Estado("Hecho: " + Path.GetFileName(sal), false); Lista(); return sal;
            }
            catch (Exception ex) { App.Log("clips sonido", ex); Estado("No he podido: " + ex.Message, true); return null; }
            finally { cambiando = false; }
        }
        static void MenuSonido(string clip, Control c)
        {
            var m = new ContextMenuStrip(); void P(string t, double j, double a, string co) => m.Items.Add(t, null, (s, e) => _ = OtroSonido(clip, j, a, co));
            P("Sin mis amigos", 1, 0, "sin amigos"); P("Mis amigos más bajos", 1, 0.35, "amigos bajos"); P("El juego más bajo", 0.35, 1, "juego bajo"); P("Solo mis amigos, sin el juego", 0, 1, "solo amigos"); m.Items.Add(new ToolStripSeparator()); m.Items.Add(new ToolStripMenuItem("Hace un clip nuevo: este no se toca") { Enabled = false });
            m.Closed += (s, e) => m.BeginInvoke((Action)m.Dispose); m.Show(c, new Point(0, c.Height));
        }
    }
}
