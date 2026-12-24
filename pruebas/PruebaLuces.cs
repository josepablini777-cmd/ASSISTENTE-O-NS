// Prueba de las luces LED (Nucleo\Luces.cs) SIN tocar ninguna de verdad: aparatos de mentira y un OpenRGB de mentira en 127.0.0.1. Ventanas en X = -5000.
// Pásala con: bash pruebas/luces.sh <carpeta nueva>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    public static class PruebaLuces
    {
        static int fallos; static string dir;
        static void Ok(bool ok, string t) { if (!ok) fallos++; File.AppendAllText(Path.Combine(dir, "luces.txt"), (ok ? "OK    " : "FALLO ") + t + "\r\n"); }
        static async Task<bool> Esperar(Func<bool> f, int ms = 6000) { int t = Environment.TickCount; while (!f()) { if (Environment.TickCount - t > ms) return false; await Task.Delay(50); } return true; }
        static List<string> Ap() { lock (Luces.Apuntado) return Luces.Apuntado.ToList(); }
        static void Limpiar() { lock (Luces.Apuntado) Luces.Apuntado.Clear(); lock (recibido) recibido.Clear(); }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
        static void Foto(Form f, string n) { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size)); b.Save(Path.Combine(dir, n + ".png")); } }

        // ---------- OpenRGB de mentira: una placa (tipo 0), un teclado (5) con 3 luces, zona con matriz y trozos, y algo sin luces ----------
        static readonly List<string> recibido = new List<string>();
        static byte[] Ficha(int tipo, string nombre, int leds)
        {
            var m = new MemoryStream(); var w = new BinaryWriter(m); void T(string t) { var b = Encoding.UTF8.GetBytes(t + "\0"); w.Write((ushort)b.Length); w.Write(b); }
            w.Write(0); w.Write(tipo); T(nombre); T("Marca"); T("Descripción"); T("1.0"); T("S" + tipo); T("HID: " + tipo); w.Write((ushort)2); w.Write(0);
            foreach (var mo in new[] { "Direct", "Rainbow Wave" }) { T(mo); for (int i = 0; i < 12; i++) w.Write(i); w.Write((ushort)2); w.Write(1); w.Write(2); }
            w.Write((ushort)1); T("Zona"); w.Write(2); w.Write(leds); w.Write(leds); w.Write(leds); w.Write((ushort)(8 + 4 * leds)); w.Write(1); w.Write(leds); for (int i = 0; i < leds; i++) w.Write(i); w.Write((ushort)1); T("Trozo"); w.Write(0); w.Write(0); w.Write(leds);
            w.Write((ushort)leds); for (int i = 0; i < leds; i++) { T("Tecla ñ" + i); w.Write(i); } w.Write((ushort)leds); for (int i = 0; i < leds; i++) w.Write(0); var r = m.ToArray(); BitConverter.GetBytes(r.Length).CopyTo(r, 0); return r;
        }
        static void Servir(TcpListener l)
        {
            while (true)
            {
                TcpClient c; try { c = l.AcceptTcpClient(); } catch { return; }
                new Thread(() =>
                {
                    try
                    {
                        using (c)
                        {
                            var s = c.GetStream(); byte[] Lee(int n) { var b = new byte[n]; for (int i = 0; i < n;) { int k = s.Read(b, i, n - i); if (k <= 0) throw new EndOfStreamException(); i += k; } return b; }
                            void Da(int dev, int id, byte[] d) { var b = Encoding.ASCII.GetBytes("ORGB").Concat(BitConverter.GetBytes(dev)).Concat(BitConverter.GetBytes(id)).Concat(BitConverter.GetBytes(d.Length)).Concat(d).ToArray(); s.Write(b, 0, b.Length); }
                            while (true)
                            {
                                var h = Lee(16); int dev = BitConverter.ToInt32(h, 4), id = BitConverter.ToInt32(h, 8); var d = Lee(BitConverter.ToInt32(h, 12));
                                if (id == 40) { Da(0, 100, new byte[0]); Da(0, 40, BitConverter.GetBytes(5)); } else if (id == 0) Da(0, 0, BitConverter.GetBytes(3)); else if (id == 1) Da(dev, 1, dev == 0 ? Ficha(0, "Placa", 2) : dev == 1 ? Ficha(5, "Teclado|raro", 3) : Ficha(6, "Sin luces", 0));
                                else if (id != 50) lock (recibido) recibido.Add(dev + " " + id + " " + BitConverter.ToString(d));
                            }
                        }
                    }
                    catch { }
                }) { IsBackground = true }.Start();
            }
        }

        [STAThread]
        public static void Main()
        {
            dir = Path.GetTempPath();
            if (Environment.GetEnvironmentVariable("EXE_LUCES_PARTE") == "r")   // este PC de verdad: solo mira qué hay (LucesActivo = false: no manda nada)
            {
                Programa.Iniciar(); App.Aj.LucesActivo = false; Luces.DeVerdad = true; int t = Environment.TickCount; var l = Luces.YaBuscado().Result; Ok(Luces.Buscado, "busca en " + (Environment.TickCount - t) + " ms: " + string.Join(", ", l.Select(x => x.Id + " " + x.Nombre + " / " + x.Tipo + " / " + x.Via))); return;
            } var srv = new TcpListener(IPAddress.Loopback, 0); bool solo2 = Environment.GetEnvironmentVariable("EXE_LUCES_PARTE") == "b", solo1 = Environment.GetEnvironmentVariable("EXE_LUCES_PARTE") == "a";
            Programa.Iniciar(); var a = App.Aj; a.Sonido = false; a.Posicion = false; a.Intros = false; a.Guia = true; a.Encima = false; a.Charla = "nunca"; a.Invitados = false;
            var p = App.Panel = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
            p.Shown += async (s, e) =>
            {
                try
                {
                    await Task.Delay(500); if (p.AvisoAbierto) Todos(p).OfType<Button>().First(x => x.Text.Contains("CONTINUAR")).PerformClick(); await Esperar(() => !p.Ocupado, 15000);
                    async Task Skin(string n) { p.AplicarSkin(n); await Esperar(() => p.SkinNombre == n && !p.Ocupado, 15000); }
                    Ok(!Luces.DeVerdad, "en las pruebas no se tocan luces de verdad"); await Skin("SeaDrive"); await Skin("c00lgui"); await Task.Delay(400); Ok(Ap().Count == 0 && !Luces.Buscado, "de serie apagado: ni busca ni cambia nada");
                    // color de la skin
                    a.LucesActivo = true; Luces.Aplicar(); await Esperar(() => Ap().Count >= 2); Ok(string.Join(",", Ap()) == "p1 FF0000,p2 FF0000", "c00lgui: rojo en los dos: " + string.Join(",", Ap()));
                    Limpiar(); Luces.Aplicar(); await Task.Delay(400); Ok(Ap().Count == 0, "el mismo color no se manda otra vez"); await Skin("SeaDrive"); await Esperar(() => Ap().Count >= 2); Ok(Ap().Count == 2 && !Ap()[0].EndsWith("FF0000"), "SeaDrive: cambia: " + string.Join(",", Ap()));
                    if (!solo2) {
                    var cols = new List<string>(); foreach (var n in App.OrdenSkins.Where(x => !App.Archivadas.Contains(x))) { await Skin(n); var c = Luces.DeSkin(); cols.Add(n + "=" + Luces.Hexa(c)); if (Math.Max(c.R, Math.Max(c.G, c.B)) < 200) Ok(false, n + ": color demasiado oscuro"); } Ok(cols.Count > 30, "colores: " + string.Join(" ", cols));
                    await Skin("c00lgui"); await Task.Delay(400); Limpiar(); for (int i = 0; i < 60; i++) { a.LucesModo = "fijo"; a.LucesColor = i % 2 == 0 ? "00FF00" : "0000FF"; Luces.Aplicar(); } await Task.Delay(500); Ok(Ap().Last().EndsWith("0000FF") && Ap().Count < 40, "60 cambios seguidos: gana el último, " + Ap().Count + " envíos");
                    // por aparato, y soltar
                    Limpiar(); var ra = Luces.Lista[0]; Luces.Usar(ra, false); await Esperar(() => Ap().Count >= 1); Ok(string.Join(",", Ap()) == "p1 suelta", "quitar uno: solo ese vuelve a lo suyo"); Limpiar(); Luces.Usar(ra, true); await Esperar(() => Ap().Count >= 1); Ok(string.Join(",", Ap()) == "p1 0000FF", "volver a ponerlo");
                    // hablando
                    foreach (var (q, bien, fin) in new[] { ("morado", true, "9600FF"), ("Moradas", true, "9600FF"), ("un azul clarito", true, "0000FF"), ("negro", true, "000000"), ("skin", true, "FF0000"), ("arcoíris", true, "arco"), ("rgb", true, "arco"), ("rojo", true, "FF0000"), ("suelta", true, "suelta"), ("marrón pocho", false, ""), ("", true, "FF0000") })
                    { Limpiar(); var r = await Luces.Pedir(q); await Task.Delay(300); Ok(r.bien == bien && (fin == "" ? Ap().Count == 0 : Ap().Count == 2 && Ap().All(x => x.EndsWith(fin))), "pedir «" + q + "»: " + r.texto + " → " + string.Join(",", Ap())); }
                    Limpiar(); Ok(Voz.Hacer("pon las luces verdes"), "la voz lo entiende"); await Esperar(() => Ap().Count >= 2); Ok(Ap().All(x => x.EndsWith("00FF00")), "y las pone verdes: " + string.Join(",", Ap())); Ok(Voz.Hacer("apaga las luces") && Voz.Hacer("deja las luces solas"), "apagar y dejar solas"); await Esperar(() => !a.LucesActivo); Ok(!a.LucesActivo, "solas = c00lgui ya no manda");
                    }
                    // OpenRGB de mentira
                    if (!solo1) {
                    srv.Start(); var hs = new Thread(() => Servir(srv)) { IsBackground = true }; hs.Start(); Environment.SetEnvironmentVariable("EXE_LUCES_PUERTO", ((IPEndPoint)srv.LocalEndpoint).Port.ToString()); Limpiar(); a.LucesActivo = true; a.LucesModo = "fijo"; a.LucesColor = "FF5000"; Luces.Aplicar(true);
                    await Esperar(() => Luces.Lista.Count == 4 && recibido.Count >= 2); Ok(Luces.Lista.Count == 4, "OpenRGB: " + string.Join(", ", Luces.Lista.Select(x => x.Nombre + "/" + x.Tipo + "/" + x.Delicada)));
                    var pl = Luces.Lista.FirstOrDefault(x => x.Nombre == "Placa"); Ok(pl != null && pl.Delicada && !Luces.Usa(pl), "la placa base sale, pero sin marcar"); List<string> re; lock (recibido) re = recibido.ToList();
                    Ok(string.Join("|", re) == "1 1100 |1 1050 12-00-00-00-03-00-FF-50-00-00-FF-50-00-00-FF-50-00-00", "al teclado le llega el naranja, y a la placa nada: " + string.Join("|", re));
                    Limpiar(); a.LucesModo = "arco"; Luces.Aplicar(); await Esperar(() => recibido.Count >= 1); lock (recibido) re = recibido.ToList(); Ok(re.Count == 1 && re[0].StartsWith("1 1101 51-00-00-00-01-00-00-00-0D-00-52-61-69-6E"), "arcoíris: le pide su propio efecto, el modo 1: " + string.Join("|", re)); a.LucesModo = "fijo"; Luces.Aplicar(); await Esperar(() => recibido.Count >= 3);
                    Limpiar(); Luces.Usar(pl, true); await Esperar(() => recibido.Count >= 2); Ok(recibido.Count == 2 && recibido.All(x => x.StartsWith("0 ")), "marcada a mano, la placa también"); Luces.Usar(pl, false);
                    // iCUE de mentira (pruebas\icue_falso.cpp, compilado con la cabecera oficial): 2 barras de RAM y un aparato sin luces
                    if (Environment.GetEnvironmentVariable("ICUE_FALSO") is string ic && ic != "")
                    {
                        var ap = Path.Combine(dir, "icue.txt"); string[] Ic() { try { return File.ReadAllLines(ap); } catch { return new string[0]; } } Environment.SetEnvironmentVariable("EXE_LUCES_ICUE", ic); Luces.Aplicar(); await Esperar(() => Luces.Lista.Count(x => x.Via == "iCUE") == 2 && Ic().Length >= 2, 9000);
                        Ok(Luces.Lista.Count(x => x.Via == "iCUE" && x.Tipo == "memoria RAM" && x.Nombre == "VENGEANCE RGB DDR5 ñ" && Luces.Usa(x)) == 2, "iCUE: salen las dos barras de RAM"); Ok(Ic().Length == 2 && Ic().All(x => x.EndsWith("10 luces: FF5000FF*10")), "y se ponen naranjas: " + string.Join(" | ", Ic()));
                        File.Delete(ap); await Luces.Pedir("arcoíris"); await Esperar(() => Ic().Length >= 2); Ok(Ic().Length == 2 && Ic()[0].Contains("FF0000FF") && Ic()[0].Split(' ').Length > 9, "arcoíris repartido: " + Ic().FirstOrDefault());
                        File.Delete(ap); Luces.Usar(Luces.Lista.First(x => x.Via == "iCUE"), false); await Esperar(() => Ic().Length >= 1); Ok(Ic().Length == 1 && Ic()[0].EndsWith("00000000*10"), "quitar una: vuelve a lo de iCUE: " + string.Join(" | ", Ic())); a.LucesNo = ""; a.LucesModo = "fijo"; a.LucesColor = "FF5000"; Luces.Aplicar();
                    }
                    int cuantos = Luces.Lista.Count;
                    // Ajustes > Luces
                    foreach (var sk in new[] { "c00lgui", "SeaDrive", "Static Miku" }) { await Skin(sk); VentanaAjustes.Mostrar("luces"); var v = VentanaAjustes.VAj; v.Location = new Point(-5000, 500); await Task.Delay(1300); Foto(v, "aj_" + sk.Replace(" ", "")); if (sk != "Static Miku") VentanaAjustes.CerrarAjustes(); }
                    var va = VentanaAjustes.VAj; var its = Todos(va).OfType<Interruptor>().Where(x => x.Tag is Luces.Luz).ToList(); Ok(its.Count == cuantos && its.Count(x => x.Checked) == cuantos - 1, "salen los " + cuantos + ", la placa sin marcar");
                    var nav = va.Controls.OfType<Button>().Where(x => x.Left < 100).OrderBy(x => x.Top).ToList(); Ok(nav.Count == 11 && nav.Zip(nav.Skip(1), (x, y) => y.Top >= x.Bottom).All(x => x) && nav.Last().Bottom < va.ClientSize.Height, "las 10 secciones caben sin pisarse");
                    var pg = its[0].Parent.Parent; Ok(pg.Controls.Cast<Control>().All(c => c.Bottom <= pg.Height), "la página cabe: " + pg.Controls.Cast<Control>().Max(c => c.Bottom) + " de " + pg.Height);
                    Limpiar(); Todos(va).OfType<Button>().First(x => (x.Tag as string) == "luz rosa").PerformClick(); await Esperar(() => Ap().Count >= 2); Ok(Ap().All(x => x.EndsWith("FF0078")), "pulsar el rosa: " + string.Join(",", Ap()));
                    // el teclado de Bloq Despl (de mentira: solo se apunta)
                    Todos(va).OfType<Button>().First(x => x.Text.StartsWith("¿Falta")).PerformClick(); var vt = VentanaAjustes.VTec; vt.Location = new Point(-5000, 500); Limpiar(); Button B(string t) => Todos(vt).OfType<Button>().First(x => x.Text == t); B("PROBAR").PerformClick(); await Task.Delay(700); Foto(vt, "teclado1"); await Esperar(() => B("NO").Visible, 9000); Foto(vt, "teclado2");
                    bool ini = Luces.BloqPuesto; Ok(string.Join(",", Ap()) == $"bloq {!ini},bloq {ini},bloq {!ini},bloq {ini}", "PROBAR: 4 cambios y queda como estaba"); Limpiar(); B("SÍ, CAMBIA").PerformClick(); Ok(a.LucesTecla && Ap().Contains("bloq True"), "SÍ: la luz del teclado va con las demás"); Limpiar(); await Luces.Pedir("negro"); Ok(Ap().Contains("bloq False"), "apagar las luces lo apaga"); Limpiar(); await Luces.Pedir("azul"); Ok(Ap().Contains("bloq True"), "y un color lo enciende");
                    Limpiar(); await Luces.Pedir("suelta"); await Task.Delay(300); Ok(Ap().Contains("bloq False") && Ap().Contains("p1 suelta"), "soltar: " + string.Join(",", Ap())); vt.Close(); VentanaAjustes.CerrarAjustes();
                    srv.Stop(); a.LucesActivo = true; Luces.BuscarOtraVez(); await Esperar(() => Luces.Lista.All(x => x.Via != "OpenRGB"), 9000); Ok(Luces.Lista.Count == cuantos - 2, "se cierra OpenRGB: sus aparatos se van de la lista");
                    }
                    var err = Path.Combine(dir, "exe_errores.txt"); Ok(!File.Exists(err), "errores internos: " + (File.Exists(err) ? File.ReadAllText(err) : "0"));
                }
                catch (Exception ex) { Ok(false, ex.ToString()); }
                Ok(fallos == 0, "fallos: " + fallos); Herramientas.CerrarTodo(); Application.ExitThread();
            };
            Application.Run(p);
        }
    }
}
