// Calculadora, y los botones de Documentos y Hojas en el panel (26/12/2026). Fuera de la pantalla y con carpeta de datos aparte: bash pruebas/calculadora.sh <carpeta nueva>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe.Pruebas
{
    static class PruebaCalculadora
    {
        static readonly string Tmp = Path.GetTempPath(); static int mal; static void Ok(string q, bool b, string mas = "") { if (!b) mal++; File.AppendAllText(Path.Combine(Tmp, "resultado.txt"), (b ? "OK    " : "FALLO ") + q + (b ? "" : "  " + mas) + "\r\n"); }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        static void Letras(string s) { foreach (var c in s) SendMessage(Calculadora.Caja.Handle, 0x102, (IntPtr)c, IntPtr.Zero); }
        static void Foto(Form f, string n) { Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size)); b.Save(Path.Combine(Tmp, n + ".png")); } }
        static async Task<bool> Hasta(Func<bool> f, int ms = 12000) { int t = App.Ahora; while (!f()) { if (App.Ahora - t > ms) return false; await Task.Delay(30); } return true; }

        static void Cuentas_()
        {
            var c = new Calculo { Ans = 7, M = 5 }; void Cu(string t, string r) { string q; try { q = Calculo.Bonito(c.Hacer(t)); } catch (Calculo.Mal ex) { q = "! " + ex.Message; } Ok(t, q == r || r == "!" && q.StartsWith("!"), $"= {q} y no {r}"); }
            foreach (var x in new[] { "2+2=4", "0,1+0,2=0,3", "0,3-0,1-0,2=0", "2+3×4=14", "-2^2=−4", "(-2)^2=4", "2^3^2=512", "2^-1=0,5", "10÷4=2,5", "1÷3=0,333333333333", "3x4=12", "2(3+4)=14", "2π=6,28318530718", "60-20%=48", "60+10%=66", "20%×60=12", "50%=0,5", "200×10%=20", "5!=120", "0!=1", "170!=7,25741561531 × 10^306", "5 nCr 2=10", "5 nPr 2=20", "50nCr6=15.890.700", "3 nCr 5=0", "10 mod 3=1", "-3 mod 5=2", "√9=3", "√(2)=1,41421356237", "2√9=6", "√9+1=4", "∛(-8)=−2", "∛27=3", "(-8)^(1÷3)=−2", "3ʸ√(125)=5", "10ʸ√1024=2", "9²=81", "2³=8", "4⁻¹=0,25", "1,5E3=1.500", "2E-3=0,002", "2e3=2.000", "2e=5,43656365692", "1.234,5+1=1.235,5", "1.234.567=1.234.567", "3.5×2=7", "Ans×2=14", "2Ans=14", "M+1=6", "|".Length > 9 ? "" : "abs(-3)=3", "((2+3)×2=10", "999999999999999=999.999.999.999.999", "2^60=1,15292150461 × 10^18", "123456789×9=1.111.111.101", "100000×0,07=7.000", "1,1×1,1=1,21", "4,35×100=435", "1÷3×3=1", "10^-12=1 × 10^−12" }) { int k = x.LastIndexOf('='); Cu(x.Substring(0, k), x.Substring(k + 1)); }
            foreach (var x in new[] { "sen 30=0,5", "sen(30)^2=0,25", "sen(180)=0", "cos 90=0", "cos 60=0,5", "cos(120)=−0,5", "tan 45=1", "tan 135=−1", "tan 60=1,73205080757", "tan(-45)=−1", "sen 45=0,707106781187", "sen -30=−0,5", "asen 0,5=30", "acos 0=90", "atan 1=45", "asen 1=90", "ln e=1", "log 1000=3", "log2 8=3", "log(2×50)=2", "senh 0=0", "cosh 0=1", "tanh(1)=0,761594155956", "asenh(senh(2))=2", "acosh(cosh 2)=2", "atanh(tanh 0,5)=0,5", "exp 1=2,71828182846", "2sen(30)=1", "sen(30)+cos(60)=1", "sen(30)²+cos(30)²=1", "e^(ln 5)=5" }) { int k = x.LastIndexOf('='); Cu(x.Substring(0, k), x.Substring(k + 1)); }
            c.Grados = false; foreach (var x in new[] { "sen π=0", "cos(π÷2)=0", "cos π=−1", "sen(π÷6)=0,5", "sen 90°=1", "atan(1)×4÷π=1", "tan(π÷4)=1", "sen 0,0000000001=1 × 10^−10" }) { int k = x.LastIndexOf('='); Cu(x.Substring(0, k), x.Substring(k + 1)); } Cu("tan(π÷2)", "!"); c.Grados = true;
            foreach (var x in new[] { "1÷0", "tan 90", "√-4", "ln 0", "log -1", "171!", "2,5!", "(-1)!", "asen 2", "2+", "2)", "()", "hola", "2 3", "×3", "10^400", "0^0", "sen", "$", "1,2,3+", "2.5 nCr 2", new string('(', 900) + "1", new string('-', 900) + "1", string.Concat(Enumerable.Repeat("√", 900)) + "4", string.Concat(Enumerable.Repeat("2^", 700)) + "1", "" }) Cu(x, "!");
            c.X = 3; Ok("x²", c.Hacer("x²-3x+1") == 1 && c.UsaX); Ok("sin x", c.Hacer("3x4") == 12 && !c.UsaX); foreach (var (v, r) in new[] { (.75, "3/4"), (1 / 3.0, "1/3"), (-2.5, "−5/2"), (3.0, null), (Math.PI, null), (.1 + .2, "3/10") }) Ok("fracción " + r, Calculo.Fraccion(v) == r, Calculo.Fraccion(v));
            var az = new Random(5); var al = "0123456789,.+-×÷^()!%²√πexMAnssencoslnE x"; for (int i = 0; i < 60000; i++) { var s = new string(Enumerable.Range(0, az.Next(1, 14)).Select(_ => al[az.Next(al.Length)]).ToArray()); try { c.Hacer(s); } catch (Calculo.Mal) { } catch (Exception ex) { Ok("al azar «" + s + "»", false, ex.Message); break; } }
        }
        static async Task Ventana_(VentanaPanel p)
        {
            Nuevas.De("calculadora").Mostrar(); var f = Calculadora.Ventana; Ok("se abre fuera de la pantalla", f != null && f.Left < -4000); Foto(f, "vacia"); var c = Calculadora.Caja;
            Letras("12*3.5"); Ok("teclado", c.Text == "12×3,5" && Calculadora.Dice == "42", c.Text + " " + Calculadora.Dice); Letras("\r"); Ok("intro", c.Text == "42" && Calculadora.Hechas.Count == 1, c.Text); Letras("/"); Ok("sigue con el resultado", c.Text == "Ans÷", c.Text); Letras("4="); Ok("10,5", c.Text == "10,5", c.Text); Letras("7"); Ok("un número empieza otra", c.Text == "7", c.Text);
            Calculadora.Tocar("C"); Letras("1/3="); Letras("*3="); Ok("un tercio por 3 es 1", c.Text == "1", c.Text); Calculadora.Tocar("C"); foreach (var t in new[] { "sen", "3", "0", ")", "+", "√", "1", "6", "=" }) Calculadora.Tocar(t); Ok("con los botones", c.Text == "4,5", c.Text);
            Calculadora.Tocar("C"); Calculadora.Tocar("INV"); Calculadora.Tocar("asen"); Calculadora.Tocar("1"); Calculadora.Tocar("="); Ok("INV", c.Text == "90", c.Text); Foto(f, "inv"); Calculadora.Tocar("INV"); Calculadora.Tocar("GRADOS"); Calculadora.Tocar("C"); Calculadora.Tocar("cos"); Calculadora.Tocar("π"); Ok("radianes", Calculadora.Dice == "−1" && !App.Aj.CalGrados, Calculadora.Dice); Calculadora.Tocar("RAD"); Calculadora.Tocar("⌫"); Calculadora.Tocar("⌫"); Ok("⌫ se lleva «cos(» entero", c.Text == "", c.Text);
            Calculadora.Tocar("5"); Calculadora.Tocar("M+"); Calculadora.Tocar("C"); Calculadora.Tocar("MR"); Ok("memoria", Calculadora.Dice == "5", Calculadora.Dice); Calculadora.Tocar("MC"); Calculadora.Tocar("C"); Letras("1/0="); Ok("el fallo se explica y no se pierde", c.Text == "1÷0", c.Text); Foto(f, "fallo"); Calculadora.Tocar("C"); Letras("100-30%="); Foto(f, "lista");
            Calculadora.Tocar("C"); Letras("x²-3"); Ok("la x saca la gráfica", Calculadora.ConGrafica); Foto(f, "grafica"); Calculadora.Tocar("C"); Letras("tan(x)"); Foto(f, "tangente"); Calculadora.Tocar("C"); Letras("1/x"); Foto(f, "entre_x"); var r = System.Diagnostics.Stopwatch.StartNew(); Calculadora.Tocar("C"); Letras("sen(x)×e^(-x²÷99999)+ln(x)"); Foto(f, "larga"); Ok("rápida: " + r.ElapsedMilliseconds + " ms", r.ElapsedMilliseconds < 700); Calculadora.Tocar("C"); Letras("2+2="); Ok("vuelve la lista", !Calculadora.ConGrafica);
            App.K = 1.5f; Herramientas.Reescalar(); Ok("otro tamaño", Calculadora.Ventana != null && Calculadora.Ventana.Width > 900); Foto(Calculadora.Ventana, "grande"); App.K = 1; Herramientas.Reescalar();
            var a1 = p.SoltarArchivos(new[] { Hacer("hola.txt", "hola") }); var it = a1.Items.Cast<ToolStripItem>().FirstOrDefault(x => x.Text == "Abrir en Documentos"); Ok("soltar un texto", it != null); it?.PerformClick(); Ok("lo abre", await Hasta(() => Oficina.Ventanas.Count == 1 && Oficina.Ventanas[0].V?.Listo == true) && Oficina.Ventanas[0].Ruta?.EndsWith("hola.txt") == true && Oficina.Ventanas[0].Left < -4000);
            Nuevas.De("hojas").Mostrar(); Ok("botón de hojas", await Hasta(() => Oficina.Ventanas.Count == 2 && Oficina.Ventanas[1].V?.Listo == true)); await Task.Delay(700); var l = await Ahorro.Partes(); Ok("sale en Qué gasta", l.Any(x => x.Nombre.StartsWith("Documentos, hojas")));
            foreach (var s in new[] { "SeaDrive", "Static Miku", "Asha", "Weathergirl" }) { var k = App.OrdenSkins.FirstOrDefault(x => x.ToLowerInvariant().Contains(s.ToLowerInvariant())); if (k == null) { Ok("skin " + s, false); continue; } p.AplicarSkin(k); await Hasta(() => !p.Ocupado && !p.IntroActiva); Tema.Recolorear(); await Task.Delay(250); Foto(Calculadora.Ventana, "skin_" + s.Replace(" ", "")); await Oficina.Ventanas[1].V.Foto(Path.Combine(Tmp, "hoja_" + s.Replace(" ", "") + ".png")); if (s == "SeaDrive") await Oficina.Ventanas[0].V.Foto(Path.Combine(Tmp, "doc_" + s + ".png")); }
            Nuevas.CerrarTodo(); Ok("todo cerrado", Oficina.Ventanas.Count == 0 && Calculadora.Ventana == null); foreach (var k in new[] { "documentos", "hojas", "presentaciones", "calculadora" }) Ok("botón " + k, Botones.Cargar().Any(b => b.Abrir == "c00lgui:" + k)); Ok("voz", Voz.Ordenes().Any(o => o.Frases.Any(x => x.Contains("calculadora"))));
        }
        static string Hacer(string n, string t) { var r = Path.Combine(Tmp, n); File.WriteAllText(r, t); return r; }
        [STAThread]
        static int Main()
        {
            var err = Path.Combine(Tmp, "exe_errores.txt"); File.Delete(err); Environment.SetEnvironmentVariable("EXE_OFI_PRUEBA", "1"); Programa.Iniciar(); App.Aj.Sonido = false; App.Aj.Guia = true; App.Aj.Intros = false; if (!Lab.Prueba) { Console.WriteLine("falta EXE_LAB_DIR"); return 2; }
            Cuentas_(); var p = new VentanaPanel { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) }; bool ya = false; var t = new Timer { Interval = 60 };
            t.Tick += async (s, e) => { var b = Todos(p).OfType<Button>().FirstOrDefault(x => x.Text.Contains("CONTINUAR")); if (b != null) { b.PerformClick(); return; } if (ya || p.Ocupado || p.IntroActiva) return; ya = true; t.Stop(); try { await Ventana_(p); } catch (Exception ex) { Ok("sin caerse", false, ex.ToString()); } Application.ExitThread(); };
            p.Shown += (s, e) => t.Start(); Application.Run(p); if (File.Exists(err)) Ok("0 errores internos", false, File.ReadAllText(err)); Console.WriteLine(mal + " fallos"); return mal;
        }
        static IEnumerable<Control> Todos(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Todos(x)));
    }
}
