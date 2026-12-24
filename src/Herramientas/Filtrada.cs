// =====================================================================
//  ¿SE HA FILTRADO MI CONTRASEÑA? (botón «¿Contraseña robada?», c00lgui:clave; voz «se ha filtrado mi contraseña»)
//  Lista de Have I Been Pwned (Pwned Passwords: gratis, sin clave ni cuenta), con su forma de preguntar sin decirla:
//   1. Aquí se hace la huella de la contraseña (SHA-1, 40 letras y números). No se puede volver atrás desde el trozo que sale.
//   2. Se mandan SOLO las 5 primeras. La web contesta con cientos de huellas que empiezan igual, y se busca la tuya AQUÍ.
//  «Add-Padding» = la web añade líneas de relleno (con 0 veces) para que ni el tamaño de la respuesta diga nada.
//  Reglas: la contraseña no se guarda, no se apunta en ningún registro y se borra de la caja al mirar. Nunca se dice «es segura»: no salir en la lista no lo demuestra.
//  Pruebas: EXE_CLA_URL (otra web).
// =====================================================================
using System;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class Filtrada
    {
        static string Url => Environment.GetEnvironmentVariable("EXE_CLA_URL") is string u && u != "" ? u : "https://api.pwnedpasswords.com";
        static readonly HttpClient http = Cliente();
        static HttpClient Cliente() { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var h = new HttpClient { Timeout = TimeSpan.FromSeconds(15) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("c00lgui"); h.DefaultRequestHeaders.Add("Add-Padding", "true"); return h; }

        /// cuántas veces sale en robos. Si no se puede mirar, lanza
        public static async Task<long> Veces(string clave)
        {
            string h; using (var s = SHA1.Create()) h = string.Concat(s.ComputeHash(Encoding.UTF8.GetBytes(clave)).Select(b => b.ToString("X2")));
            var t = await http.GetStringAsync(Url + "/range/" + h.Substring(0, 5)); var resto = h.Substring(5); bool bien = false;
            foreach (var l in t.Split('\n'))
            {
                var p = l.Trim().Split(':'); if (p.Length != 2 || p[0].Length != 35 || !long.TryParse(p[1], out var n)) continue;
                bien = true; if (p[0].Equals(resto, StringComparison.OrdinalIgnoreCase)) return n;
            }
            if (!bien) throw new FormatException("la respuesta no es una lista de huellas");   // una wifi con página de entrada contesta otra cosa: eso no es «no sale»
            return 0;
        }

        // ---------- la ventana ----------
        const int W = 560, H = 330; public static Form Ventana; static bool saliendo; public static TextBox Caja; static Button bVer, bMirar; static bool mirando; static Color color = Color.White;
        public static string Titulo = "", Detalle = ""; public static bool Mirando => mirando;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
        static void Ver(bool si) { if (Caja == null || Caja.IsDisposed) return; Caja.UseSystemPasswordChar = !si; bVer.Text = si ? "ESCONDER" : "VER"; HBoton.Marcar(bVer, si); }
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("¿Se ha filtrado mi contraseña?", W, H, Pintar, () => saliendo);
                var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(16, 60), Size = new Size(330, 32) }; var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(328, 30) };
                Caja = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 11), Location = new Point(8, 6), Size = new Size(312, 20), MaxLength = 256, UseSystemPasswordChar = true };
                Caja.HandleCreated += (s, e) => SendMessage(Caja.Handle, 0x1501, (IntPtr)1, "Escribe una contraseña"); Caja.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = Mirar(); } }; db.Controls.Add(Caja); mb.Controls.Add(db); f.Controls.Add(mb);
                bVer = HBoton.Nuevo("VER", 354, 60, 92, 32, () => Ver(Caja.UseSystemPasswordChar), 8.5); bMirar = HBoton.Nuevo("MIRAR", 452, 60, 92, 32, () => _ = Mirar(), 9); f.Controls.Add(bVer); f.Controls.Add(bMirar); HBoton.Marcar(bMirar, true);
                f.VisibleChanged += (s, e) => { if (!f.Visible) Limpia(); }; f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Caja.Focus();
        }
        // al esconder la ventana no queda nada escrito
        static void Limpia() { if (Caja != null && !Caja.IsDisposed) { Caja.Clear(); Caja.ClearUndo(); Ver(false); } Titulo = Detalle = ""; }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        public static async Task Mirar()
        {
            if (mirando || Caja == null || Caja.IsDisposed) return; var c = Caja.Text; if (c == "") { Caja.Focus(); return; }
            mirando = true; Caja.Clear(); Caja.ClearUndo(); Ver(false); Titulo = "Mirando…"; Detalle = ""; color = Color.White; bMirar.Text = "MIRANDO…"; Ventana.Invalidate();
            try
            {
                long n = await Veces(c);
                if (n > 0) { Titulo = "Sí: sale " + (n == 1 ? "1 vez" : n.ToString("N0") + " veces") + " en robos."; Detalle = "Cámbiala en todos los sitios donde la uses. Los ladrones prueban primero estas listas. No quiere decir que te hayan entrado a ti: puede que otra persona usara la misma."; color = Color.FromArgb(255, 120, 105); }
                else { Titulo = "No sale en las listas de robos."; Detalle = "Buena señal, pero no demuestra que sea segura: hay robos que aún no se conocen. Lo mejor es una distinta para cada sitio y activar el código del móvil (verificación en dos pasos)."; color = Color.FromArgb(120, 230, 130); }
            }
            catch (Exception ex) { App.Log("filtrada", ex); Titulo = "No he podido mirarlo."; Detalle = "La web de las listas no contesta, o no tienes internet. No sé si sale o no: prueba otra vez en un rato."; color = Color.FromArgb(255, 205, 90); }
            finally { mirando = false; c = null; }
            if (Ventana == null || Ventana.IsDisposed) return; if (!Ventana.Visible) { Titulo = Detalle = ""; return; } bMirar.Text = "MIRAR"; Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var ft = G.FntP("Arial", 14, FontStyle.Bold)) using (var fd = G.FntP("Arial", 10)) using (var fp = G.FntP("Arial", 9)) using (var co = new SolidBrush(color)) using (var cl = new SolidBrush(Color.FromArgb(228, 228, 228))) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var pen = new Pen(Tema.TC(90), 1))
            {
                if (Titulo == "") g.DrawString("Cuando roban una web, las contraseñas acaban en listas que usan los ladrones. Aquí miras si la tuya está en alguna.", fd, cl, new RectangleF(14, 112, W - 28, 60));
                else { g.DrawString(Titulo, ft, co, new RectangleF(14, 108, W - 28, 26)); g.DrawString(Detalle, fd, cl, new RectangleF(14, 140, W - 28, 90)); }
                g.DrawLine(pen, 12, H - 84, W - 12, H - 84);
                g.DrawString("Tu contraseña no sale del PC. Se convierte en una huella de 40 letras y números, y solo se mandan las 5 primeras: con eso nadie puede saber cuál es. No se guarda en ningún sitio.\nListas de haveibeenpwned.com.", fp, gr, new RectangleF(14, H - 76, W - 28, 66));
            }
        }
    }
}
