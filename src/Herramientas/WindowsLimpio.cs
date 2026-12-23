// =====================================================================
//  WINDOWS SIN ANUNCIOS (botón del panel, c00lgui:limpio): apaga la publicidad y las pesadeces que trae Windows 11, y las devuelve.
//  Son los mismos interruptores que tiene Windows en Configuración, repartidos por veinte sitios. Aquí NO se borra ninguna pieza de Windows,
//  no hace falta ser administrador y no se toca nada de otros usuarios: solo números en HKCU\...\CurrentVersion.
//  Antes del primer cambio se apunta cómo estaba cada número (antes.json; «no existía» también) y DEJAR COMO ESTABA lo devuelve igual.
//  Si no se puede guardar esa copia, no se cambia nada. Un anuncio nuevo = una línea en Todo (solo números 0/1 de HKCU).
//  Pruebas: EXE_WIN_REG = otra clave de HKCU en vez de la de verdad (¡obligatoria!), EXE_WIN_DIR = carpeta de la copia.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Exe
{
    public static class WindowsLimpio
    {
        public class Cosa { public string Nombre, Explica; public string[] Valores; }   // Valores: "clave\nombre"; en todos, 0 = quitado
        const string CDM = @"ContentDeliveryManager\", ADV = @"Explorer\Advanced\";
        public static readonly Cosa[] Todo =
        {
            new Cosa { Nombre = "Anuncios en el menú Inicio", Explica = "Apps y juegos que Windows te recomienda sin que se lo pidas.", Valores = new[] { ADV + "Start_IrisRecommendations", CDM + "SystemPaneSuggestionsEnabled", CDM + "SubscribedContent-338388Enabled" } },
            new Cosa { Nombre = "Apps que se instalan solas", Explica = "Juegos y apps de relleno que aparecen en tu PC. Las que ya tengas no se borran.", Valores = new[] { CDM + "SilentInstalledAppsEnabled", CDM + "PreInstalledAppsEnabled", CDM + "OemPreInstalledAppsEnabled" } },
            new Cosa { Nombre = "Consejos y trucos", Explica = "Los avisos de «¿sabías que…?» y «prueba Edge».", Valores = new[] { CDM + "SoftLandingEnabled", CDM + "SubscribedContent-338389Enabled" } },
            new Cosa { Nombre = "«Termina de configurar tu PC»", Explica = "La pantalla que sale al encender para venderte OneDrive y Microsoft 365.", Valores = new[] { @"UserProfileEngagement\ScoobeSystemSettingEnabled", CDM + "SubscribedContent-310093Enabled" } },
            new Cosa { Nombre = "Anuncios en Configuración", Explica = "Las sugerencias que salen dentro de los ajustes de Windows.", Valores = new[] { CDM + "SubscribedContent-338393Enabled", CDM + "SubscribedContent-353694Enabled", CDM + "SubscribedContent-353696Enabled" } },
            new Cosa { Nombre = "Textos en la pantalla de bloqueo", Explica = "Trucos y datos encima de la foto. La foto se queda.", Valores = new[] { CDM + "RotatingLockScreenOverlayEnabled", CDM + "SubscribedContent-338387Enabled" } },
            new Cosa { Nombre = "Anuncios en el Explorador", Explica = "Los de OneDrive, encima de tus carpetas.", Valores = new[] { ADV + "ShowSyncProviderNotifications" } },
            new Cosa { Nombre = "Avisos de tu cuenta en Inicio", Explica = "El puntito en tu foto para que actives cosas de Microsoft.", Valores = new[] { ADV + "Start_AccountNotifications" } },
            new Cosa { Nombre = "Anuncios a tu medida", Explica = "Que las apps usen tu número de publicidad y tus datos para elegir anuncios.", Valores = new[] { @"AdvertisingInfo\Enabled", @"Privacy\TailoredExperiencesWithDiagnosticDataEnabled" } },
            new Cosa { Nombre = "Dibujos en el buscador", Explica = "El dibujito y las noticias del día en la barra de buscar.", Valores = new[] { @"SearchSettings\IsDynamicSearchBoxEnabled" } },
        };

        // ---------- el registro ----------
        static readonly string RegPrueba = Environment.GetEnvironmentVariable("EXE_WIN_REG") ?? "", DirPrueba = Environment.GetEnvironmentVariable("EXE_WIN_DIR") ?? "";
        static string Raiz => RegPrueba != "" ? RegPrueba : @"Software\Microsoft\Windows\CurrentVersion";
        static string Copia => Path.Combine(DirPrueba != "" ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "windows"), "antes.json");
        static (string clave, string nombre) Partir(string v) { int i = v.LastIndexOf('\\'); return (Raiz + "\\" + v.Substring(0, i), v.Substring(i + 1)); }
        /// el número que hay (null = no existe). raro = existe pero no es un número: no se toca
        static int? Leer(string v, out bool raro)
        {
            raro = false; var (c, n) = Partir(v);
            using (var k = Registry.CurrentUser.OpenSubKey(c)) { var o = k?.GetValue(n); if (o == null) return null; if (o is int x) return x; raro = true; return null; }
        }
        static void Poner(string v, int? x)
        {
            var (c, n) = Partir(v);
            if (x == null) { using (var k = Registry.CurrentUser.OpenSubKey(c, true)) k?.DeleteValue(n, false); }
            else using (var k = Registry.CurrentUser.CreateSubKey(c)) k.SetValue(n, x.Value, RegistryValueKind.DWord);
        }
        public static bool Quitado(Cosa c) => c.Valores.All(v => Leer(v, out var raro) == 0 || raro);
        public static int Fuera => Todo.Count(Quitado);

        // ---------- la copia de cómo estaba ----------
        static Dictionary<string, object> LeerCopia() => File.Exists(Copia) ? Json.Leer(Copia) as Dictionary<string, object> ?? throw new Exception("la copia de cómo estaba no se puede leer: " + Copia) : new Dictionary<string, object>();
        public static bool HayCopia => File.Exists(Copia);
        static Dictionary<string, object> Apuntar(IEnumerable<string> vs)
        {
            var d = LeerCopia(); bool nuevo = false;
            foreach (var v in vs) if (!d.ContainsKey(v)) { var x = Leer(v, out var raro); if (raro) continue; d[v] = x; nuevo = true; }
            if (nuevo) { Directory.CreateDirectory(Path.GetDirectoryName(Copia)); var t = Copia + ".nuevo"; File.WriteAllText(t, Json.Escribir(d), new UTF8Encoding(false)); if (File.Exists(Copia)) File.Replace(t, Copia, null); else File.Move(t, Copia); }
            return d;
        }
        /// quitar = que no salga. Si no, vuelve como estaba; y si ya venía quitado, como lo trae Windows
        public static void Cambiar(Cosa c, bool quitar)
        {
            var d = Apuntar(c.Valores);
            foreach (var v in c.Valores) { if (!d.ContainsKey(v)) continue; if (quitar) Poner(v, 0); else Poner(v, Num(d[v])); }
            if (!quitar && Quitado(c)) foreach (var v in c.Valores) if (d.ContainsKey(v)) Poner(v, null);
        }
        static int? Num(object o) => o == null ? (int?)null : Convert.ToInt32(o);
        public static void QuitarTodo() { Apuntar(Todo.SelectMany(c => c.Valores)); foreach (var c in Todo) if (!Quitado(c)) Cambiar(c, true); }
        /// cada número, igual que el primer día. La copia solo se tira cuando ha salido todo bien
        public static void ComoEstaba()
        {
            var ok = new HashSet<string>(Todo.SelectMany(c => c.Valores)); foreach (var x in LeerCopia()) if (ok.Contains(x.Key)) Poner(x.Key, Num(x.Value)); File.Delete(Copia);
        }

        // ---------- la ventana ----------
        const int LW = 620, LH = 600; public static Form Ventana; static bool saliendo, poniendo; static Button bTodo, bAntes; static readonly List<(Interruptor i, Cosa c)> filas = new List<(Interruptor, Cosa)>(); static string aviso = ""; static bool mal;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; filas.Clear(); aviso = ""; var f = VentanaHerr.Nueva("Windows sin anuncios", LW, LH, Pintar, () => saliendo); int y = 104;
                foreach (var c in Todo)
                {
                    var cc = c; var i = new Interruptor { Text = c.Nombre, Explica = c.Explica, Location = new Point(20, y), Size = new Size(LW - 40, 40), BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Arial", 9) };
                    i.CheckedChanged += (s, e) => { if (!poniendo) Hacer(() => Cambiar(cc, i.Checked), i.Checked ? "Quitado: " + cc.Nombre + "." : "Vuelve a salir: " + cc.Nombre + "."); }; filas.Add((i, c)); f.Controls.Add(i); y += 40;
                }
                bTodo = HBoton.Nuevo("QUITARLO TODO", 20, LH - 86, 280, 40, () => Hacer(QuitarTodo, "¡Listo! Lo que siga saliendo se va al reiniciar el PC."), 11); bAntes = HBoton.Nuevo("DEJAR COMO ESTABA", 320, LH - 86, 280, 40, () => { if (HayCopia) Hacer(ComoEstaba, "Todo como estaba antes de usar esto."); else { aviso = "No he cambiado nada: ya está como estaba."; mal = false; Refrescar(); } }, 11);
                f.Controls.Add(bTodo); f.Controls.Add(bAntes); f.Activated += (s, e) => Refrescar(); f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
                Ventana = f; VentanaHerr.Colocar(f);
            }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        static void Hacer(Action a, string bien)
        {
            try { a(); aviso = bien; mal = false; } catch (Exception ex) { App.Log("windows limpio", ex); mal = true; aviso = ex is UnauthorizedAccessException || ex is System.Security.SecurityException ? "Windows no me ha dejado cambiar alguna cosa." : "No ha salido bien: " + ex.Message; }
            Refrescar();
        }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Refrescar()
        {
            if (Ventana == null || Ventana.IsDisposed) return; poniendo = true;
            try { foreach (var (i, c) in filas) i.Checked = Quitado(c); } catch (Exception ex) { App.Log("windows limpio mirar", ex); } finally { poniendo = false; }
            bool todo = filas.All(x => x.i.Checked); bTodo.Text = todo ? "✔ TODO QUITADO" : "QUITARLO TODO"; HBoton.Marcar(bTodo, !todo, todo); HBoton.Marcar(bAntes, false, !HayCopia); Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var fp = G.FntP("Arial", 8.5)) using (var cl = new SolidBrush(Color.FromArgb(230, 230, 230))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var ro = new SolidBrush(Color.FromArgb(255, 130, 120))) using (var ac = new SolidBrush(Tema.TC(255)))
            {
                int n = filas.Count(x => x.i.Checked); g.DrawString(n == filas.Count ? "Windows ya no te da la lata." : $"Encendido = quitado. Llevas {n} de {filas.Count}.", fb, cl, 18, 58);
                g.DrawString("Son ajustes normales de Windows: no se borra nada y se puede deshacer cuando quieras.", fp, gr, 18, 78);
                g.DrawString(aviso != "" ? aviso : "Una actualización grande de Windows puede volver a encender alguno: si pasa, lo verás aquí.", fp, aviso == "" ? gr : mal ? ro : ac, new RectangleF(18, LH - 34, LW - 36, 18));
            }
        }
    }
}
