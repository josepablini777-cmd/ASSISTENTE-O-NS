// Prueba del perfil de Discord (Nucleo\PerfilDiscord.cs) con un Discord de mentira: nunca habla con el de verdad. Ventanas en X = -5000.
// Pásala con: bash pruebas/perfil.sh <carpeta nueva>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaPerfil
    {
        const string Bueno = "123456789012345678", Malo = "999999999999999999";
        static int fallos; static string dir;
        static readonly object candado = new object();
        static void Ok(bool ok, string t) { lock (candado) { if (!ok) fallos++; File.AppendAllText(Path.Combine(dir, "perfil.txt"), (ok ? "OK    " : "FALLO ") + t + "\r\n"); } }
        static async Task<bool> Esperar(Func<bool> f, int ms = 8000) { int t = Environment.TickCount; while (!f()) { if (Environment.TickCount - t > ms) return false; await Task.Delay(30); } return true; }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static void Foto(Form f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size)); b.Save(Path.Combine(dir, n + ".png")); } }

        // ---------- Discord de mentira ----------
        class Puesto { public int Ms; public Dictionary<string, object> A; public string S(string k) => D.Str(D.Get(A, k)); public Dictionary<string, object> Dic(string k) => D.Dic(D.Get(A, k)); }
        static readonly List<Puesto> l = new List<Puesto>(); static readonly List<string> saludos = new List<string>(); static volatile bool abierto, viejo; static volatile NamedPipeServerStream ahora; static volatile int pongs, dentro;
        static List<Puesto> P() { lock (l) return l.ToList(); }
        static void Limpiar() { lock (l) l.Clear(); }
        static void Manda(Stream s, int op, string j) { var d = Encoding.UTF8.GetBytes(j); var b = BitConverter.GetBytes(op).Concat(BitConverter.GetBytes(d.Length)).Concat(d).ToArray(); s.Write(b, 0, b.Length); s.Flush(); }
        static void Servir(string nombre)
        {
            while (true)
            {
                while (!abierto) Thread.Sleep(20);
                try
                {
                    using (var s = new NamedPipeServerStream(nombre, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                    {
                        ahora = s; s.WaitForConnection(); dentro++;
                        byte[] N(int n) { var b = new byte[n]; for (int i = 0; i < n;) { int k = s.Read(b, i, n - i); if (k <= 0) throw new EndOfStreamException(); i += k; } return b; }
                        while (true)
                        {
                            var h = N(8); int op = BitConverter.ToInt32(h, 0); var j = Encoding.UTF8.GetString(N(BitConverter.ToInt32(h, 4)));
                            if (op == 0)
                            {
                                lock (saludos) saludos.Add(j); if (j.Contains(Malo)) { Manda(s, 2, "{\"code\":4000,\"message\":\"Invalid Client ID\"}"); s.WaitForPipeDrain(); continue; }
                                Manda(s, 1, "{\"cmd\":\"DISPATCH\",\"evt\":\"READY\",\"data\":{\"v\":1}}"); Manda(s, 3, "{\"hola\":1}");
                            }
                            else if (op == 4) pongs++;
                            else
                            {
                                var x = D.Dic(new JavaScriptSerializer().DeserializeObject(j)); var ar = D.Dic(D.Get(x, "args")); var p = new Puesto { Ms = Environment.TickCount, A = D.Dic(D.Get(ar, "activity")) }; lock (l) l.Add(p);
                                Ok(D.Str(D.Get(x, "cmd")) == "SET_ACTIVITY" && D.Int(D.Get(ar, "pid")) == System.Diagnostics.Process.GetCurrentProcess().Id && !string.IsNullOrEmpty(D.Str(D.Get(x, "nonce"))), "mensaje bien hecho: " + j);
                                if (viejo && p.A.ContainsKey("status_display_type")) Manda(s, 1, "{\"cmd\":\"SET_ACTIVITY\",\"evt\":\"ERROR\",\"data\":{\"code\":4000,\"message\":\"a proposito\"}}");
                                else Manda(s, 1, "{\"cmd\":\"SET_ACTIVITY\",\"evt\":null,\"data\":{}}");
                            }
                        }
                    }
                }
                catch { }
            }
        }

        [STAThread]
        public static void Main()
        {
            dir = Path.GetTempPath(); string tubo = "exe-perfil-" + System.Diagnostics.Process.GetCurrentProcess().Id + "-"; Environment.SetEnvironmentVariable("EXE_PERFIL_TUBO", tubo);
            Programa.Iniciar(); var a = App.Aj; a.Sonido = false; a.Posicion = false; a.Intros = false; a.Guia = true; a.Encima = false; a.Charla = "nunca"; a.Invitados = false;
            Letra.Cancion can = null; Letra.PruebaFuente = () => can; PerfilDiscord.Reintento = 800; new Thread(() => Servir(tubo + "3")) { IsBackground = true }.Start();
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            p.Shown += async (s, e) =>
            {
                try
                {
                    await Task.Delay(500); if (p.AvisoAbierto) Todos(p).OfType<Button>().First(x => x.Text.Contains("CONTINUAR")).PerformClick(); await Esperar(() => !p.Ocupado, 15000);
                    string E() => PerfilDiscord.Estado; string F = PerfilDiscord.Frase;
                    Ok(F == "join the revolution coolgui", "la frase es la que pidió el usuario"); Ok(!PerfilDiscord.DeVerdad, "en las pruebas no se toca el Discord de verdad");
                    abierto = true; PerfilDiscord.AlArrancar(); await Task.Delay(1500); Ok(!a.PerfilActivo && E() == "apagado" && dentro == 0, "de serie apagado: ni se conecta"); abierto = false; ahora?.Dispose();
                    a.PerfilActivo = true; PerfilDiscord.Aplicar(); Ok(E() == "falta", "sin número: lo dice");
                    foreach (var m in new[] { "", "hola", "12345", new string('a', 64), "MTIz.abc.def" }) { PerfilDiscord.PegarNumero(m); Ok(a.PerfilId == "", "no se guarda «" + m + "»"); }
                    Ok(PerfilDiscord.PegarNumero(" " + Bueno + "\r\n") == "Número guardado." && a.PerfilId == Bueno, "pegar el número bueno"); await Task.Delay(1200); Ok(E() == "buscando", "Discord cerrado: espera");
                    abierto = true; Ok(await Esperar(() => E() == "puesto"), "se abre Discord y se pone solo"); Ok(saludos.Last().Contains("\"v\":1") && saludos.Last().Contains(Bueno), "saludo: " + saludos.Last());
                    Ok(P().Count == 1 && P()[0].S("details") == F && P()[0].S("type") == "0", "sin música: la frase"); await Task.Delay(5000); Ok(P().Count == 1, "no se repite si no cambia nada"); Ok(pongs == 1, "contesta al ping");
                    if (Environment.GetEnvironmentVariable("EXE_PERFIL_PARTE") != "b") {
                    // el botón de descarga
                    string Bo(Puesto x) { var b = D.Dic(D.Arr(D.Get(x.A, "buttons")).FirstOrDefault()); return b == null ? "" : D.Str(D.Get(b, "label")) + " > " + D.Str(D.Get(b, "url")); }
                    Ok(Bo(P()[0]) == "Join the revolution > https://github.com/josepablini777-cmd/ASSISTENTE-O-NS/releases/latest", "botón con la frase: " + Bo(P()[0])); Limpiar(); a.PerfilBoton = false; PerfilDiscord.Aplicar(); await Esperar(() => P().Count >= 1); Ok(P().Count == 1 && Bo(P()[0]) == "", "quitar el botón"); a.PerfilBoton = true; Limpiar(); PerfilDiscord.Aplicar(); await Esperar(() => P().Count >= 1); Ok(Bo(P()[0]) != "", "y ponerlo otra vez");
                    // canción
                    Limpiar(); var t0 = DateTime.UtcNow; can = new Letra.Cancion { Titulo = "Canción ñ «guay»", Artista = "Alguien", Dura = 200, Va = 30, Suena = true, Foto = "https://lh3.googleusercontent.com/abc=w544-h544" }; var va = new System.Windows.Forms.Timer { Interval = 100 }; double ini = 30; va.Tick += (x, y) => { if (can != null) can.Va = ini + (DateTime.UtcNow - t0).TotalSeconds; }; va.Start();
                    await Esperar(() => P().Count >= 1); var u = P()[0]; Ok(Bo(u) != "", "con canción también sale el botón"); long hora = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); var ts = u.Dic("timestamps");
                    Ok(u.S("type") == "2" && u.S("details") == "Canción ñ «guay»" && u.S("state") == "Alguien" && D.Str(D.Get(u.Dic("assets"), "large_text")) == F && D.Str(D.Get(u.Dic("assets"), "large_image")) == can.Foto, "Escuchando, con portada y la frase");
                    Ok(Math.Abs(D.Num(D.Get(ts, "end")) - D.Num(D.Get(ts, "start")) - 200) <= 1 && Math.Abs(hora - 31 - D.Num(D.Get(ts, "start"))) < 5, "la barrita va por donde va la canción"); await Task.Delay(5000); Ok(P().Count == 1, "mientras suena no se manda nada más: " + P().Count);
                    Limpiar(); ini += 90; Ok(await Esperar(() => P().Count == 1), "saltar dentro de la canción se nota");
                    // cambiar deprisa: nunca más de 5 en 20 s
                    Limpiar(); for (int i = 0; i < 90; i++) { can = new Letra.Cancion { Titulo = "Tema " + i, Artista = "X", Dura = 100, Suena = true }; await Task.Delay(130); } await Esperar(() => P().Count > 0 && P().Last().S("details") == "Tema 89"); var q = P();
                    Ok(q.Zip(q.Skip(1), (x, y) => y.Ms - x.Ms).All(x => x > 3800) && q.Last().S("details") == "Tema 89", "cambiando de canción muy deprisa: " + q.Count + " envíos y queda la última"); Ok(!q.Last().A.ContainsKey("assets") && q.Last().S("state") == "X · " + F, "sin portada, la frase va con el artista");
                    // raros
                    async Task<Puesto> Pon(Letra.Cancion c) { Limpiar(); can = c; await Esperar(() => P().Count >= 1); return P().LastOrDefault(); }
                    u = await Pon(new Letra.Cancion { Titulo = "7", Artista = new string('w', 300), Suena = true, Foto = "https://otra.web/x.jpg" }); Ok(u.S("details").Length == 2 && u.S("state").Length <= 128 && u.S("state").EndsWith(F) && !u.A.ContainsKey("assets") && !u.Dic("timestamps").ContainsKey("end"), "título de una letra, artista larguísimo, foto de fuera y sin duración");
                    u = await Pon(new Letra.Cancion { Titulo = new string('a', 126) + "😀😀😀", Suena = true }); Ok(u.S("details").Length <= 128 && u.S("state") == F && !u.S("details").Any(ch => ch == '\ufffd'), "título larguísimo con emojis");
                    // pausa, y no enseñar canciones
                    Limpiar(); can.Suena = false; await Task.Delay(1500); Ok(P().Count == 0, "un hueco corto no cambia nada"); await Esperar(() => P().Count >= 1); Ok(P().Last().S("details") == F, "en pausa: la frase");
                    can.Suena = true; await Esperar(() => P().Count >= 2); Limpiar(); a.PerfilMusica = false; PerfilDiscord.Aplicar(); await Esperar(() => P().Count >= 1); Ok(P().Count == 1 && P()[0].S("details") == F, "sin enseñar canciones: solo la frase"); a.PerfilMusica = true; can = null;
                    // Discord se cierra y vuelve
                    abierto = false; ahora.Dispose(); Ok(await Esperar(() => E() == "buscando"), "se cierra Discord: espera"); Limpiar(); abierto = true; Ok(await Esperar(() => P().Count >= 1 && E() == "puesto"), "vuelve Discord: se pone otra vez");
                    // Discord viejo
                    viejo = true; u = await Pon(new Letra.Cancion { Titulo = "Vieja", Artista = "Y", Suena = true }); await Esperar(() => P().Count >= 2); Ok(P().Count == 2 && !P()[1].A.ContainsKey("status_display_type") && Bo(P()[1]) == "" && P()[1].S("details") == "Vieja", "si Discord no conoce un campo, se manda lo justo"); await Esperar(() => E() == "puesto"); Ok(E() == "puesto", "y queda puesto"); viejo = false; can = null;
                    }
                    if (Environment.GetEnvironmentVariable("EXE_PERFIL_PARTE") != "a") {
                    // Ajustes
                    async Task Skin(string n) { p.AplicarSkin(n); await Esperar(() => p.SkinNombre == n && !p.Ocupado, 15000); }
                    foreach (var sk in new[] { "c00lgui", "SeaDrive", "Static Miku" })
                    {
                        await Skin(sk); VentanaAjustes.Mostrar("discord"); var v = VentanaAjustes.VAj; v.Location = new Point(-5000, 500); await Task.Delay(1300); Foto(v, "ajustes_" + sk.Replace(" ", ""));
                        var nav = v.Controls.OfType<Button>().Where(x => x.Left < 100).OrderBy(x => x.Top).ToList(); var ce = v.Controls.OfType<Button>().First(x => x.Text == "Cerrar"); Ok(nav.Count == 11 && nav.Last().Bottom <= v.ClientSize.Height && nav.Zip(nav.Skip(1), (x, y) => y.Top >= x.Bottom).All(x => x), sk + ": caben las 11 secciones");
                        var pg = Todos(v).OfType<Interruptor>().First(x => x.Tag as string == "PerfilActivo").Parent; Ok(pg.Controls.Cast<Control>().All(c => c.Bottom <= pg.Height), "la página cabe: " + pg.Controls.Cast<Control>().Max(c => c.Bottom) + " de " + pg.Height);
                        foreach (var lb in pg.Controls.OfType<Label>()) { var m = TextRenderer.MeasureText(lb.Text, lb.Font, new Size(lb.Width, 9999), TextFormatFlags.WordBreak); Ok(m.Height <= lb.Height + 4, "se lee entero: " + lb.Text.Split('\n')[0] + " " + m.Height + "/" + lb.Height); }
                        if (sk != "Static Miku") VentanaAjustes.CerrarAjustes();
                    }
                    var it = Todos(VentanaAjustes.VAj).OfType<Interruptor>().First(x => x.Tag as string == "PerfilActivo"); it.Checked = false; Ok(E() == "apagado" && await Esperar(() => ahora != null && !ahora.IsConnected), "apagarlo corta con Discord (y se quita del perfil)"); int d0 = dentro; await Task.Delay(1500); Ok(dentro == d0, "y no vuelve a entrar");
                    // número que no existe
                    PerfilDiscord.PegarNumero(Malo); Ok(await Esperar(() => E() == "numero"), "número que no existe: lo dice"); d0 = dentro; await Task.Delay(2000); Ok(dentro == d0, "y no insiste"); Limpiar(); PerfilDiscord.PegarNumero(Bueno); Ok(await Esperar(() => E() == "puesto"), "con el bueno, va"); }
                    PerfilDiscord.Parar();
                    var err = Path.Combine(dir, "exe_errores.txt"); var er = File.Exists(err) ? File.ReadAllText(err) : ""; int ap = er.Split(new[] { "a proposito" }, StringSplitOptions.None).Length - 1, to = er.Split(new[] { "perfil de Discord" }, StringSplitOptions.None).Length - 1; Ok(er == "" || ap >= 1 && to <= ap, "errores internos (menos el de a propósito): " + er);
                }
                catch (Exception ex) { Ok(false, ex.ToString()); }
                Ok(fallos == 0, "fallos: " + fallos); Herramientas.CerrarTodo(); Application.ExitThread();
            };
            Application.Run(p);
        }
    }
}
