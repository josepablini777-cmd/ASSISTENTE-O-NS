// Prueba de las discusiones con invitado (src\Panel\Discusion.cs), FUERA de la pantalla (panel en X=-5000, el invitado sale pegado a él).
// Capturas (mitad de tamaño) en %TEMP%\exe_pruebas\discusion\.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaDiscusion
    {
        static readonly string Sal = Path.Combine(Path.GetTempPath(), "exe_pruebas", "discusion");
        static readonly List<string> log = new List<string>();
        static void L(string t) { log.Add(t); File.WriteAllLines(Path.Combine(Sal, "resultado.txt"), log); }
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
        static T Campo<T>(object o, string n) => (T)o.GetType().GetField(n, BF).GetValue(o);
        static void Foto(Control c, string nombre)
        {
            if (c == null || c.IsDisposed || c.Width < 1) return;
            using (var b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); using (var h = new Bitmap(b, Math.Max(1, b.Width / 2), Math.Max(1, b.Height / 2))) h.Save(Path.Combine(Sal, nombre + ".png")); }
        }
        static string Seg(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray());

        [STAThread]
        public static void Main()
        {
            Directory.CreateDirectory(Sal); foreach (var f in Directory.GetFiles(Sal)) File.Delete(f);
            Directory.CreateDirectory(Path.Combine(Sal, "galeria")); foreach (var f in Directory.GetFiles(Path.Combine(Sal, "galeria"))) File.Delete(f);
            var errores = Path.Combine(Path.GetTempPath(), "exe_errores.txt");
            long errIni = File.Exists(errores) ? new FileInfo(errores).Length : 0;
            var skT = Path.Combine(App.Raiz, "skin.txt"); var skG = File.Exists(skT) ? File.ReadAllBytes(skT) : null;
            var ajT = Path.Combine(App.Raiz, "ajustes.txt"); var ajG = File.Exists(ajT) ? File.ReadAllBytes(ajT) : null;
            try
            {
                Programa.Iniciar();
                App.Aj.Sonido = false; App.Aj.Posicion = false; App.Aj.Intros = false; App.Aj.Epilepsia = false; App.Aj.Invitados = true; App.Aj.Guia = true;
                var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
                var reloj = new Timer { Interval = 50 };
                IEnumerator<int> co = null;
                reloj.Tick += (s, e) =>
                {
                    try
                    {
                        p.Location = new Point(-5000, 100);
                        if (co == null) return;
                        if (!co.MoveNext()) { reloj.Stop(); p.Close(); }
                    }
                    catch (Exception ex) { L("FALLO: " + ex); reloj.Stop(); p.Close(); }
                };
                p.Shown += (s, e) => { co = Guion(p); reloj.Start(); };
                Application.Run(p);
            }
            catch (Exception ex) { L("FALLO: " + ex); }
            finally
            {
                if (skG != null) File.WriteAllBytes(skT, skG); else if (File.Exists(skT)) File.Delete(skT);
                if (ajG != null) File.WriteAllBytes(ajT, ajG); else if (File.Exists(ajT)) File.Delete(ajT);
                string nuevo = "";
                try { if (File.Exists(errores)) { using (var fs = new FileStream(errores, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { fs.Seek(Math.Min(errIni, fs.Length), SeekOrigin.Begin); nuevo = new StreamReader(fs).ReadToEnd(); } } } catch { }
                L("errores internos nuevos: " + nuevo.Length + " bytes" + (nuevo.Length > 0 ? "\n" + nuevo : ""));
            }
        }

        static bool Libre(VentanaPanel p) => !p.Ocupado && !p.IntroActiva && !p.AvisoAbierto;
        static IEnumerable<int> Espera(int ms) { int t0 = Environment.TickCount; while (Environment.TickCount - t0 < ms) yield return 0; }
        static IEnumerable<int> HastaLibre(VentanaPanel p, int max = 20000) { int t0 = Environment.TickCount; while (!Libre(p) && Environment.TickCount - t0 < max) yield return 0; }
        static IEnumerable<int> PonerSkin(VentanaPanel p, string sk)
        {
            foreach (var x in HastaLibre(p)) yield return x;
            if (p.SkinNombre != sk) p.AplicarSkin(sk);
            yield return 0;
            foreach (var x in HastaLibre(p)) yield return x;
            foreach (var x in Espera(2700)) yield return x;   // dFin: 2500 ms entre discusiones
        }
        static IEnumerator<int> Guion(VentanaPanel p)
        {
            // aviso de epilepsia
            int t0 = Environment.TickCount;
            while (!p.AvisoAbierto && Environment.TickCount - t0 < 3000) yield return 0;
            if (p.AvisoAbierto) p.CerrarAviso();
            foreach (var x in Espera(1500)) yield return x;

            // ---- 1) discusiones completas en varias skins ----
            // EXE_DISCU = 1 (dos skins), 2 (otras tres), 3 (todo lo demás); sin nada, entera
            var parte = Environment.GetEnvironmentVariable("EXE_DISCU"); App.Archivadas.Remove("Kalo");
            foreach (var sk in parte == "3" ? new string[0] : parte == "1" ? new[] { "c00lgui", "Angela" } : parte == "2" ? new[] { "Kasane Teto", "Kalo", "Static Miku" } : new[] { "c00lgui", "Angela", "Kasane Teto", "Kalo", "Static Miku" })
            {
                foreach (var x in PonerSkin(p, sk)) yield return x;
                while (p.TextoBloqueado) yield return 0;
                p.IniciarDiscusion();
                if (!p.Discutiendo || p.Inv == null) { L($"[{sk}] NO arrancó (¿sin charlas?)"); continue; }
                string inv = p.InvNombre; var dl = Campo<List<string[]>>(p, "dLineas");
                int t1 = Environment.TickCount, fotos = 0, ult = -1;
                L($"[{sk}] discusión con '{inv}', {dl.Count} líneas");
                // clic derecho otra vez a mitad: no debe abrir otra
                bool repetido = false; var invForm = p.Inv;
                while (p.Discutiendo || p.Inv != null)
                {
                    int ms = Environment.TickCount - t1;
                    int idx = Campo<int>(p, "dIdx");
                    if (idx != ult && idx > 0 && p.Inv != null && ms > 1000)
                    {
                        ult = idx;
                        if (fotos < 3) { fotos++; Foto(p.Inv, $"{Seg(sk)}_{Seg(inv)}_inv{fotos}"); Foto(p, $"{Seg(sk)}_{Seg(inv)}_panel{fotos}"); }
                        if (!repetido && idx == 2) { p.IniciarDiscusion(); repetido = true; L($"  clic derecho repetido: mismo invitado={ReferenceEquals(invForm, p.Inv)}"); }
                    }
                    if (ms > 120000) { L("  TIMEOUT"); break; }
                    yield return 0;
                }
                L($"  terminada a {Environment.TickCount - t1} ms, Inv cerrado={p.Inv == null}, texto='{p.Status?.Text}'");
            }

            if (parte == "1" || parte == "2") yield break;
            // ---- 2) cambio de skin a mitad de discusión ----
            foreach (var x in PonerSkin(p, "Angela")) yield return x;
            while (p.TextoBloqueado) yield return 0;
            p.IniciarDiscusion();
            L($"[interrumpir] arrancó={p.Discutiendo}, inv={p.InvNombre}");
            foreach (var x in Espera(2200)) yield return x;
            var posAntes = p.Inv != null ? p.Inv.Location : Point.Empty; var anchoPanel = p.Right;
            L($"  invitado pegado al panel: panel.Right={p.Right} inv.Left={p.Inv?.Left} (esperado ~{p.Right + (int)(8 * App.K)})");
            p.AplicarSkin("Kasane Teto");
            L($"  tras AplicarSkin: Discutiendo={p.Discutiendo}, Inv={(p.Inv == null ? "cerrado" : "ABIERTO")}");
            foreach (var x in HastaLibre(p)) yield return x;
            foreach (var x in Espera(3000)) yield return x;
            L($"  3 s después: Discutiendo={p.Discutiendo}, Inv={(p.Inv == null ? "cerrado" : "ABIERTO")}");

            // ---- 3) Invitados = false ----
            App.Aj.Invitados = false;
            foreach (var x in Espera(2700)) yield return x;
            p.IniciarDiscusion();
            L($"[Invitados=false] Discutiendo={p.Discutiendo}, Inv={(p.Inv == null ? "ninguno" : "ABIERTO")}");
            App.Aj.Invitados = true;

            // ---- 4) modo seguro (Epilepsia): una discusión sin destellos ni temblores ----
            App.Aj.Epilepsia = true;
            foreach (var x in PonerSkin(p, "Kalo")) yield return x;
            while (p.TextoBloqueado) yield return 0;
            p.IniciarDiscusion();
            if (p.Inv != null)
            {
                int t2 = Environment.TickCount; L($"[modo seguro] invitado '{p.InvNombre}'");
                bool foto = false;
                while (p.Discutiendo || p.Inv != null) { if (!foto && Environment.TickCount - t2 > 600) { foto = true; Foto(p.Inv, "seguro_inv"); } if (Environment.TickCount - t2 > 120000) break; yield return 0; }
                L($"  terminada, Inv cerrado={p.Inv == null}");
            }
            App.Aj.Epilepsia = false;

            // ---- 5) galería: cada skin como invitada (pinta todas las ramas de Pintar-Invitado) ----
            foreach (var x in PonerSkin(p, "SeaDrive")) yield return x;
            var abrir = typeof(VentanaPanel).GetMethod("AbrirInvitado", BF); var cerrar = typeof(VentanaPanel).GetMethod("CerrarInvitado", BF);
            var fDImg = typeof(VentanaPanel).GetField("dImg", BF); var fTexto = typeof(VentanaPanel).GetField("invTexto", BF); var fPos = typeof(VentanaPanel).GetField("invPos", BF);
            int n = 0;
            foreach (var nombre in App.OrdenSkins)
            {
                if (nombre == "SeaDrive") continue;
                fDImg.SetValue(p, G.Img(App.Skins[nombre].S("Gif")));
                abrir.Invoke(p, new object[] { nombre });
                var txt = "Hola, esto es una frase de prueba un poco larga para ver cómo se ajusta el texto.";
                fTexto.SetValue(p, txt);
                for (int i = 0; i < 6; i++) yield return 0;
                Foto(p.Inv, "galeria\\" + (++n).ToString("00") + "_" + Seg(nombre));
                if (p.Inv.Width < 100) L("  galería: ventana rara en " + nombre);
                cerrar.Invoke(p, null);
            }
            L($"galería: {n} invitados pintados");
            foreach (var x in Espera(500)) yield return x;
        }
    }
}
