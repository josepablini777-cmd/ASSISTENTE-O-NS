// =====================================================================
//  JUEGOS GRATIS (botón «Juegos gratis», c00lgui:juegos): qué regalan ahora en Epic, Steam y GOG, y un aviso cuando sale uno nuevo.
//  Los datos son de GamerPower (API gratis; pide que se diga de dónde salen: está en la ventana). Se mira al minuto de abrir y cada 6 horas,
//  sin mandar nada tuyo. El aviso (JuegosAviso) = lo dice el personaje + una Tarjeta con IR A POR ÉL; espera si estás jugando o en «No molestar».
//  Solo se abren direcciones de gamerpower.com, que llevan a la tienda. Los que son «clave» piden registrarse en otra web: se marcan y no avisan.
//  Pruebas: EXE_JUE_DIR (carpeta de datos; no abre webs), EXE_JUE_URL (otra dirección para la lista).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class JuegosGratis
    {
        public class Juego { public int Id; public string Nombre = "", Tienda = "", Precio = "", Url = "", Foto = "", De = ""; public DateTime? Fin; public bool Clave; }
        static readonly string DirPrueba = Environment.GetEnvironmentVariable("EXE_JUE_DIR") ?? "", UrlPrueba = Environment.GetEnvironmentVariable("EXE_JUE_URL") ?? "";
        static bool Prueba => DirPrueba != "";
        static string Dir => Prueba ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "juegos");
        static string Archivo => Path.Combine(Dir, "lista.json"); static string Vistos => Path.Combine(Dir, "vistos.txt");
        const string Web = "https://www.gamerpower.com/";
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 8000000 };

        public static List<Juego> Todos = new List<Juego>(); public static string Error = ""; public static bool Mirando;
        public static string UltimoAbierto, UltimoAviso;
        static Timer reloj; static DateTime reintento = DateTime.MinValue;

        // ---------- al abrir c00lgui, y cada minuto ----------
        public static void AlArrancar()
        {
            reloj = new Timer { Interval = 60000 }; reloj.Tick += async (s, e) => { try { await Vuelta(); } catch (Exception ex) { App.Log("juegos gratis", ex); } }; reloj.Start();
        }
        public static async Task Vuelta()
        {
            if (!App.Aj.JuegosAviso) return;   // sin avisos no se conecta solo: únicamente al abrir la ventana
            if (Todos.Count == 0) Cargar();
            if (Caducada && DateTime.Now > reintento) await Mirar();
            Avisar();
        }
        static bool Caducada { get { try { var t = DateTime.Now - File.GetLastWriteTime(Archivo); return !File.Exists(Archivo) || t.TotalHours > 6 || t.TotalHours < 0; } catch { return true; } } }
        static void Cargar() { try { if (File.Exists(Archivo)) Todos = Leer(File.ReadAllText(Archivo, Encoding.UTF8)); } catch (Exception ex) { App.Log("juegos leer", ex); } }

        public static async Task Mirar()
        {
            if (Mirando) return; Mirando = true; Error = ""; Ventana?.Invalidate();
            try
            {
                System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
                var t = await http.GetStringAsync(UrlPrueba != "" ? UrlPrueba : Web + "api/filter?platform=epic-games-store.steam.gog&type=game");
                Todos = Leer(t); Directory.CreateDirectory(Dir); File.WriteAllText(Archivo, t, Encoding.UTF8);
                await Task.WhenAll(Todos.Select(Bajar));
            }
            catch (Exception ex) { Error = "No he podido mirarlo: " + Red.Explicar(ex); reintento = DateTime.Now.AddMinutes(30); if (Todos.Count == 0) Cargar(); }
            finally { Mirando = false; Construir(); }
        }
        static bool Vale(string u) => u.StartsWith(Web, StringComparison.OrdinalIgnoreCase) || UrlPrueba != "" && u.StartsWith(new Uri(UrlPrueba).GetLeftPart(UriPartial.Authority) + "/");
        static string FotoDe(Juego j) => Path.Combine(Dir, j.Id + ".jpg");
        static async Task Bajar(Juego j)
        {
            try { if (!File.Exists(FotoDe(j)) && Vale(j.Foto)) { var b = await http.GetByteArrayAsync(j.Foto); File.WriteAllBytes(FotoDe(j), b); } } catch { }   // sin foto también vale
        }

        /// de la respuesta de GamerPower a la lista (solo lo que se juega en el PC)
        public static List<Juego> Leer(string json)
        {
            var l = new List<Juego>(); if (!(new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(json) is object[] a)) return l;   // sin regalos contesta {"status":0}
            foreach (var o in a)
            {
                var d = D.Dic(o); string S(string k) => System.Net.WebUtility.HtmlDecode(D.Str(D.Get(d, k)) ?? "").Trim();
                var pl = S("platforms"); var url = S("open_giveaway_url"); var t = S("title"); if (!Vale(url) || !Regex.IsMatch(pl, @"\bPC\b") || t == "") continue;
                var j = new Juego { Id = D.Int(D.Get(d, "id")), Url = url, Foto = S("thumbnail"), De = S("description"), Clave = Regex.IsMatch(t, @"\bkey\b", RegexOptions.IgnoreCase),
                    Tienda = pl.Contains("Epic") ? "Epic Games" : pl.Contains("GOG") ? "GOG" : "Steam" };
                j.Nombre = Regex.Replace(Regex.Replace(t, @"\s*(Steam\s+)?(Key\s+)?Giveaway\s*$", "", RegexOptions.IgnoreCase), @"\s*\((Epic|Steam|GOG|PC|IndieGala|Itch)[^)]*\)\s*$", "", RegexOptions.IgnoreCase).Trim();
                var m = Regex.Match(S("worth"), @"^\$(\d+)\.(\d+)$"); if (m.Success) j.Precio = m.Groups[1].Value + "," + m.Groups[2].Value + " $";
                if (DateTime.TryParseExact(S("end_date"), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)) { if (f < DateTime.Now) continue; j.Fin = f; }
                l.Add(j);
            }
            return l.OrderBy(j => j.Clave).ThenBy(j => j.Fin ?? DateTime.MaxValue).ToList();
        }
        public static string Acaba(Juego j)
        {
            if (j.Fin == null) return ""; int d = (j.Fin.Value.Date - DateTime.Now.Date).Days;
            return d <= 0 ? "acaba HOY" : d == 1 ? "acaba mañana" : "hasta el " + j.Fin.Value.ToString("d 'de' MMMM", new CultureInfo("es-ES"));
        }

        // ---------- el aviso ----------
        /// dice los nuevos (una vez cada uno). Devuelve lo dicho, o null si no hay nada o no es buen momento
        public static string Avisar()
        {
            var p = App.Panel; if (!App.Aj.JuegosAviso || p == null || Todos.Count == 0) return null;
            var ya = File.Exists(Vistos) ? new HashSet<string>(File.ReadAllLines(Vistos)) : new HashSet<string>();
            var n = Todos.Where(j => !j.Clave && !ya.Contains(j.Id.ToString()) && (j.Fin == null || j.Fin > DateTime.Now)).ToList(); if (n.Count == 0) return null;
            if (NoMolestar.Activo || Sentado.Completa() != "" || Clips.Jugando || Tarjeta.Visible || !p.Escondido && p.Ocupado) return null;   // jugando, con un vídeo...: ya lo dirá luego
            Directory.CreateDirectory(Dir); File.WriteAllLines(Vistos, Todos.Select(j => j.Id.ToString()).Union(ya).Take(500));
            var u = n[0]; var fin = Acaba(u);
            var t = n.Count == 1 ? $"¡{u.Nombre} está gratis en {u.Tienda}!" + (fin != "" ? " " + char.ToUpper(fin[0]) + fin.Substring(1) + "." : "") : $"¡Hay {n.Count} juegos gratis! " + string.Join(", ", n.Take(3).Select(j => j.Nombre)) + (n.Count > 3 ? "…" : ".");
            if (p.Escondido) { Bandeja.UltimoGlobo = t; Sentado.Avisar(t); } else p.Decir(t);
            Luces.Reaccion(System.Drawing.Color.FromArgb(255, 190, 0)); Tarjeta.Poner(new Tarjeta.Datos
            {
                Titulo = n.Count == 1 ? "¡Juego gratis!" : $"¡{n.Count} juegos gratis!", Texto = n.Count == 1 ? u.Nombre + "\n" + u.Tienda + (u.Precio != "" ? " · antes " + u.Precio : "") + (fin != "" ? " · " + fin : "") : string.Join(" · ", n.Select(j => j.Nombre)),
                Foto = FotoDe(u), Ms = 20000, Botones = n.Count == 1 ? new (string, Action)[] { ("VER TODOS", Mostrar), ("IR A POR ÉL", () => Ir(u)) } : new (string, Action)[] { ("LUEGO", null), ("VERLOS", Mostrar) }
            });
            return UltimoAviso = t;
        }
        public static void Ir(Juego j) { if (!Vale(j.Url)) return; UltimoAbierto = j.Url; if (!Prueba) Process.Start(new ProcessStartInfo(j.Url) { UseShellExecute = true }); }

        // ---------- la ventana ----------
        const int JW = 640, JH = 620; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel lista; static Button bAviso;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Juegos gratis", JW, JH, Pintar, () => saliendo);
                var r = HBoton.Nuevo("↻", JW - 286, 56, 32, 30, () => _ = Mirar(), 11); r.ForeColor = Tema.TC(255); f.Controls.Add(r);
                bAviso = HBoton.Nuevo("", JW - 246, 56, 230, 30, () => { App.Aj.JuegosAviso = !App.Aj.JuegosAviso; App.Aj.Guardar(); Refrescar(); }, 8.5); f.Controls.Add(bAviso);
                lista = VentanaHerr.Zona(12, 98, JW - 24, JH - 98 - 34); f.Controls.Add(lista);
                f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
                Ventana = f; VentanaHerr.Colocar(f);
            }
            if (Todos.Count == 0) Cargar(); Refrescar(); Construir(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
            if (Caducada || Todos.Count == 0) _ = Mirar();
        }
        public static void CerrarTodo() { reloj?.Stop(); Tarjeta.Quitar(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Refrescar() { if (bAviso == null || bAviso.IsDisposed) return; bAviso.Text = App.Aj.JuegosAviso ? "✔ AVISARME DE LOS NUEVOS" : "AVISARME DE LOS NUEVOS"; HBoton.Marcar(bAviso, App.Aj.JuegosAviso); }
        static void Pintar(Graphics g)
        {
            using (var fp = G.FntP("Arial", 8.5)) using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var cl = new SolidBrush(Color.FromArgb(225, 225, 225))) using (var ro = new SolidBrush(Color.FromArgb(255, 120, 110))) using (var pen = new Pen(Tema.TC(90), 1))
            {
                int n = Todos.Count(j => !j.Clave); g.DrawString(Mirando ? "Mirando…" : n == 0 ? "Ahora mismo, ninguno" : n == 1 ? "1 juego gratis ahora mismo" : n + " juegos gratis ahora mismo", fb, cl, 16, 56);
                g.DrawString(Error != "" ? Error : "Los coges una vez y son tuyos para siempre.", fp, Error != "" ? ro : gr, new RectangleF(16, 76, 330, 16));
                g.DrawLine(pen, 12, JH - 30, JW - 12, JH - 30); g.DrawString("Datos de GamerPower.com. Tienes que entrar con tu cuenta de la tienda.", fp, gr, 16, JH - 23);
            }
        }
        static void Construir()
        {
            if (lista == null || lista.IsDisposed || Ventana == null) return;
            lista.SuspendLayout(); VentanaHerr.Vaciar(lista); int y = 2; bool claves = false; var gris = VentanaHerr.Gris;
            if (Todos.Count == 0 && !Mirando) lista.Controls.Add(VentanaHerr.Texto("No hay ningún juego regalado ahora. Epic suele poner uno nuevo cada jueves: te aviso.", 4, 8, 570, 40, 9, Color.White));
            foreach (var j in Todos)
            {
                var jj = j;
                if (j.Clave && !claves) { claves = true; lista.Controls.Add(VentanaHerr.Texto("CON CLAVE (hay que registrarse en otra web para que te la den)", 4, y + 4, 570, 18, 9, Tema.TC(255), FontStyle.Bold)); y += 28; }
                lista.Controls.Add(new PictureBox { Location = new Point(4, y), Size = new Size(150, 70), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Image = Tarjeta.Leer(FotoDe(j)) });
                lista.Controls.Add(VentanaHerr.Texto(j.Nombre, 164, y, 270, 20, 10.5, Color.White, FontStyle.Bold));
                lista.Controls.Add(VentanaHerr.Texto(j.Tienda + (j.Precio != "" ? "  ·  antes " + j.Precio : ""), 164, y + 22, 270, 17, 9, Color.FromArgb(225, 225, 225)));
                var fin = Acaba(j); lista.Controls.Add(VentanaHerr.Texto(fin == "" ? "sin fecha de fin" : fin, 164, y + 41, 270, 17, 9, fin.Contains("HOY") || fin.Contains("mañana") ? Color.FromArgb(255, 200, 90) : gris));
                lista.Controls.Add(HBoton.Nuevo(j.Clave ? "VER LA WEB" : "IR A POR ÉL", 444, y + 16, 136, 36, () => Ir(jj)));
                y += 84;
            }
            VentanaHerr.EscalarNuevos(lista); lista.ResumeLayout(); try { Tema.Transparentar(); } catch { } Ventana.Invalidate();
        }
    }
}
