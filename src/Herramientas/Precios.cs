// =====================================================================
//  AVÍSAME SI BAJA (botón «Avísame si baja», c00lgui:precios; voz «avísame si baja»): apuntas juegos de Steam y te avisa cuando bajan de precio.
//  Precios de la tienda de Steam, en la moneda de tu país (sin clave ni cuenta; solo se manda el número de los juegos y el país de Windows).
//  Solo Steam: son los que se pueden mirar gratis en euros. Se mira al abrir c00lgui y cada 6 horas, y solo si has apuntado alguno.
//  Avisa UNA vez por bajada (Pendiente): espera si estás jugando, con un vídeo o en «No molestar», y si vuelve a subir antes de decirlo, no dice nada.
//  Pruebas: EXE_PRE_DIR (carpeta de datos; no abre webs), EXE_PRE_URL (otra tienda).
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
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Precios
    {
        /// precios en céntimos; -1 = sin precio (gratis o sin salir a la venta). Cuando = descuento mínimo para avisar (0 = cualquier bajada)
        public class Juego { public int Id; public string Nombre = "", Foto = "", Moneda = "EUR", Dia = ""; public int Normal = -1, Ahora = -1, Minimo = -1, Antes = -1, Cuando; public bool Pendiente, Fuera; public int Rebaja => Normal > 0 && Ahora >= 0 && Ahora < Normal ? (int)Math.Round(100.0 * (Normal - Ahora) / Normal) : 0; }
        static readonly string DirPrueba = Environment.GetEnvironmentVariable("EXE_PRE_DIR") ?? "", Tienda = Environment.GetEnvironmentVariable("EXE_PRE_URL") ?? "https://store.steampowered.com"; static bool Prueba => DirPrueba != "";
        static string Dir => Prueba ? DirPrueba : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "precios"); static string Archivo => Path.Combine(Dir, "lista.json");
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 4000000 };
        static JavaScriptSerializer Js => new JavaScriptSerializer { MaxJsonLength = 4000000 };

        public static List<Juego> Lista = new List<Juego>(); static List<Juego> hallados; static bool cargada, mirando, buscando, estropeada; static DateTime mirado = DateTime.MinValue, reintento = DateTime.MinValue; static string error = "", buscado = "";
        public static string UltimoAbierto = "", UltimoAviso = ""; public static bool Mirando => mirando || buscando; public static string Error => error; public static List<Juego> Hallados => hallados;
        static Timer reloj;
        static string Pais { get { try { var p = RegionInfo.CurrentRegion.TwoLetterISORegionName.ToLowerInvariant(); return Regex.IsMatch(p, "^[a-z]{2}$") ? p : "es"; } catch { return "es"; } } }

        // ---------- la lista ----------
        public static void Cargar()
        {
            if (cargada) return; cargada = true;
            try { if (File.Exists(Archivo)) { Lista = Js.Deserialize<List<Juego>>(File.ReadAllText(Archivo, Encoding.UTF8)) ?? new List<Juego>(); mirado = File.GetLastWriteTime(Archivo); } }
            catch (Exception ex) { App.Log("precios leer", ex); estropeada = true; }
        }
        static void Guardar()
        {
            try
            {
                Directory.CreateDirectory(Dir); if (estropeada && File.Exists(Archivo)) { File.Copy(Archivo, Archivo + ".mal", true); estropeada = false; }   // la que no se pudo leer no se pierde
                File.WriteAllText(Archivo + ".tmp", Js.Serialize(Lista), Encoding.UTF8); if (File.Exists(Archivo)) File.Replace(Archivo + ".tmp", Archivo, null); else File.Move(Archivo + ".tmp", Archivo);
            }
            catch (Exception ex) { App.Log("precios guardar", ex); error = "No he podido guardar la lista: " + Red.Explicar(ex); }
        }
        public static string Dinero(int c, string moneda)
        {
            if (c < 0) return "—"; if (c == 0) return "GRATIS"; var n = (c / 100.0).ToString("0.00", new CultureInfo("es-ES"));
            return moneda == "EUR" ? n + " €" : moneda == "USD" ? n + " $" : moneda == "GBP" ? n + " £" : n + " " + moneda;
        }

        // ---------- mirar ----------
        /// apunta el precio nuevo y decide si hay que avisar
        public static void Apuntar(Juego j, int normal, int ahora, string moneda)
        {
            if (moneda != "" && moneda != j.Moneda && j.Ahora >= 0) { j.Minimo = -1; j.Pendiente = false; j.Ahora = ahora; }   // ha cambiado de país: no se comparan euros con otra cosa
            int era = j.Ahora; if (moneda != "") j.Moneda = moneda; j.Normal = normal; j.Ahora = ahora; j.Fuera = false;
            if (ahora < 0) { j.Pendiente = false; return; }
            if (j.Minimo < 0 || ahora < j.Minimo) { j.Minimo = ahora; j.Dia = DateTime.Now.ToString("yyyy-MM-dd"); }
            if (j.Pendiente && (ahora >= j.Antes || j.Rebaja < j.Cuando)) j.Pendiente = false;
            if (era >= 0 && ahora < era && j.Rebaja >= j.Cuando) { if (!j.Pendiente) j.Antes = era; j.Pendiente = true; }
        }
        static async Task<string> Pedir(string u) { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; return await http.GetStringAsync(Tienda + u); }
        public static async Task Mirar()
        {
            Cargar(); if (mirando || Lista.Count == 0) return; mirando = true; error = ""; Ventana?.Invalidate();
            try
            {
                foreach (var trozo in Lista.ToList().Select((j, i) => (j, i)).GroupBy(x => x.i / 40).Select(g => g.Select(x => x.j).ToList()))
                {
                    var d = D.Dic(Js.DeserializeObject(await Pedir("/api/appdetails?appids=" + string.Join(",", trozo.Select(j => j.Id)) + "&cc=" + Pais + "&filters=price_overview"))); if (d == null) throw new Exception("Steam no ha contestado bien. Prueba en un rato.");
                    foreach (var j in trozo)
                    {
                        var x = D.Dic(D.Get(d, j.Id.ToString())); if (x == null) continue; if (!(D.Get(x, "success") is bool b && b)) { j.Fuera = true; continue; }
                        var p = D.Dic(D.Get(x, "data") as Dictionary<string, object>); p = p == null ? null : D.Dic(D.Get(p, "price_overview"));   // sin precio, data es una lista vacía
                        if (p == null) Apuntar(j, -1, -1, ""); else Apuntar(j, D.Int(D.Get(p, "initial")), D.Int(D.Get(p, "final")), D.Str(D.Get(p, "currency")) ?? "");
                    }
                }
                mirado = DateTime.Now; Guardar();
            }
            catch (Exception ex) { error = "No he podido mirar los precios: " + Porque(ex); reintento = DateTime.Now.AddMinutes(30); }
            finally { mirando = false; Construir(); }
        }
        static string Porque(Exception ex) => Regex.IsMatch(ex.Message, @"\b(429|403)\b") ? "Steam pide que espere un rato." : Regex.IsMatch(ex.Message, @"\b5\d\d\b") ? "Steam está fallando ahora." : Red.Explicar(ex);
        public static async Task Buscar(string que)
        {
            que = (que ?? "").Trim(); if (que == "" || buscando) return; buscando = true; error = ""; buscado = que; Construir();
            try
            {
                var m = Regex.Match(que, @"store\.steampowered\.com/app/(\d+)(?:/([^/?\s]+))?"); if (m.Success) que = m.Groups[2].Success ? Uri.UnescapeDataString(m.Groups[2].Value).Replace('_', ' ') : m.Groups[1].Value;   // también vale pegar el enlace
                var d = D.Dic(Js.DeserializeObject(await Pedir("/api/storesearch/?term=" + Uri.EscapeDataString(que) + "&l=spanish&cc=" + Pais))); var l = new List<Juego>();
                foreach (var o in D.Get(d, "items") as object[] ?? new object[0])
                {
                    var x = D.Dic(o); if (x == null || (D.Str(D.Get(x, "type")) ?? "app") != "app") continue; var p = D.Dic(D.Get(x, "price") as Dictionary<string, object>); int id = D.Int(D.Get(x, "id")); if (id <= 0) continue;
                    l.Add(new Juego { Id = id, Nombre = System.Net.WebUtility.HtmlDecode(D.Str(D.Get(x, "name")) ?? ""), Foto = D.Str(D.Get(x, "tiny_image")) ?? "", Normal = p == null ? -1 : D.Int(D.Get(p, "initial")), Ahora = p == null ? -1 : D.Int(D.Get(p, "final")), Moneda = p == null ? "EUR" : D.Str(D.Get(p, "currency")) ?? "EUR" });
                }
                if (m.Success) { var uno = l.Where(j => j.Id.ToString() == m.Groups[1].Value).ToList(); if (uno.Count > 0) l = uno; }
                await Task.WhenAll(l.Select(Bajar)); hallados = l;
            }
            catch (Exception ex) { error = "No he podido buscar: " + Porque(ex); hallados = null; }
            finally { buscando = false; Construir(); }
        }
        static bool ValeFoto(string u) => Uri.TryCreate(u, UriKind.Absolute, out var x) && (x.Scheme == "https" && x.Host.EndsWith(".steamstatic.com") || Prueba && u.StartsWith(Tienda + "/"));
        static string FotoDe(Juego j) => Path.Combine(Dir, j.Id + ".jpg");
        static async Task Bajar(Juego j) { try { if (!File.Exists(FotoDe(j)) && ValeFoto(j.Foto)) { var b = await http.GetByteArrayAsync(j.Foto); Directory.CreateDirectory(Dir); File.WriteAllBytes(FotoDe(j), b); } } catch { } }   // sin foto también vale

        public static bool Sigue(int id) => Lista.Any(j => j.Id == id);
        public static void Seguir(Juego j) { Cargar(); if (Sigue(j.Id)) return; if (j.Ahora >= 0) { j.Minimo = j.Ahora; j.Dia = DateTime.Now.ToString("yyyy-MM-dd"); } Lista.Insert(0, j); if (Lista.Count == 1) mirado = DateTime.Now; Guardar(); Construir(); }
        public static void Quitar(Juego j) { Lista.RemoveAll(x => x.Id == j.Id); Guardar(); try { File.Delete(FotoDe(j)); } catch { } Construir(); }
        public static void Cambiar(Juego j) { j.Cuando = j.Cuando == 0 ? 50 : j.Cuando == 50 ? 75 : 0; if (j.Rebaja < j.Cuando) j.Pendiente = false; Guardar(); Construir(); }
        public static void Ver(Juego j) { UltimoAbierto = "https://store.steampowered.com/app/" + j.Id; if (!Prueba) Process.Start(new ProcessStartInfo(UltimoAbierto) { UseShellExecute = true }); }

        // ---------- solo ----------
        public static void AlArrancar() { reloj = new Timer { Interval = 60000 }; reloj.Tick += async (s, e) => { try { await Vuelta(); } catch (Exception ex) { App.Log("precios", ex); } }; reloj.Start(); }
        public static async Task Vuelta() { Cargar(); if (Lista.Count == 0) return; var t = DateTime.Now - mirado; if ((t.TotalHours > 6 || t.TotalHours < 0) && DateTime.Now > reintento) await Mirar(); Avisar(); }
        /// dice las bajadas que aún no ha dicho. Devuelve lo dicho, o null
        public static string Avisar()
        {
            var p = App.Panel; var n = Lista.Where(j => j.Pendiente).OrderByDescending(j => j.Rebaja).ToList(); if (p == null || n.Count == 0) return null;
            if (NoMolestar.Activo || Sentado.Completa() != "" || Clips.Jugando || Tarjeta.Visible || !p.Escondido && p.Ocupado) return null;   // ya lo dirá luego
            foreach (var j in n) j.Pendiente = false; Guardar(); var u = n[0]; string Pre(Juego j) => Dinero(j.Ahora, j.Moneda);
            var t = n.Count == 1 ? $"¡{u.Nombre} ha bajado! " + (u.Ahora == 0 ? "¡Ahora es GRATIS!" : "Ahora cuesta " + Pre(u) + ".") : $"¡Han bajado {n.Count} juegos de tu lista! " + string.Join(", ", n.Take(3).Select(j => j.Nombre)) + (n.Count > 3 ? "…" : ".");
            if (p.Escondido) { Bandeja.UltimoGlobo = t; Sentado.Avisar(t); } else p.Decir(t);
            Luces.Reaccion(Color.FromArgb(0, 210, 90)); Tarjeta.Poner(new Tarjeta.Datos
            {
                Titulo = n.Count == 1 ? "¡Ha bajado de precio!" : $"¡Han bajado {n.Count} juegos!", Texto = n.Count == 1 ? u.Nombre + "\n" + Pre(u) + " · antes " + Dinero(u.Antes, u.Moneda) + (u.Rebaja > 0 ? " · −" + u.Rebaja + " %" : "") : string.Join(" · ", n.Select(j => j.Nombre + " " + Pre(j))),
                Foto = FotoDe(u), Ms = 20000, Botones = n.Count == 1 ? new (string, Action)[] { ("MI LISTA", Mostrar), ("VERLO EN STEAM", () => Ver(u)) } : new (string, Action)[] { ("LUEGO", null), ("VERLOS", Mostrar) }
            });
            Construir(); return UltimoAviso = t;
        }

        // ---------- la ventana ----------
        const int PW = 660, PH = 620; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel lista; public static TextBox Caja; static Button bVolver, bMirar;
        public static void Mostrar()
        {
            Cargar();
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Avísame si baja", PW, PH, Pintar, () => saliendo);
                var mb = new System.Windows.Forms.Panel { BackColor = Tema.TC(255), Location = new Point(16, 58), Size = new Size(430, 30) }; var db = new System.Windows.Forms.Panel { BackColor = Tema.F, Location = new Point(1, 1), Size = new Size(428, 28) };
                Caja = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.White, Font = G.Fnt("Consolas", 10), Location = new Point(8, 6), Size = new Size(412, 18), MaxLength = 200 };
                Caja.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = Buscar(Caja.Text); } }; Caja.HandleCreated += (s, e) => SendMessage(Caja.Handle, 0x1501, (IntPtr)1, "¿Qué juego quieres? (o pega su enlace de Steam)"); db.Controls.Add(Caja); mb.Controls.Add(db); f.Controls.Add(mb);
                f.Controls.Add(HBoton.Nuevo("BUSCAR", 454, 58, 92, 30, () => _ = Buscar(Caja.Text), 9)); bMirar = HBoton.Nuevo("↻", 612, 58, 32, 30, () => _ = Mirar(), 11); f.Controls.Add(bMirar);
                bVolver = HBoton.Nuevo("◀ MI LISTA", 500, 94, 144, 26, () => { hallados = null; error = ""; Caja.Text = ""; Construir(); }, 8.5); f.Controls.Add(bVolver);
                lista = VentanaHerr.Zona(12, 128, PW - 24, PH - 128 - 36); f.Controls.Add(lista); f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; };
                Ventana = f; VentanaHerr.Colocar(f);
            }
            hallados = null; Construir(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); Caja.Focus();
            if (Lista.Count > 0 && Math.Abs((DateTime.Now - mirado).TotalMinutes) > 30) _ = Mirar();
        }
        public static void CerrarTodo() { reloj?.Stop(); if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
        static void Pintar(Graphics g)
        {
            using (var fp = G.FntP("Arial", 9)) using (var fb = G.FntP("Arial", 10, FontStyle.Bold)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var cl = new SolidBrush(Color.FromArgb(230, 230, 230))) using (var ro = new SolidBrush(Color.FromArgb(255, 130, 120))) using (var pen = new Pen(Tema.TC(90), 1)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                var t = error != "" ? error : buscando ? "Buscando «" + buscado + "»…" : mirando ? "Mirando los precios…" : hallados != null ? (hallados.Count == 0 ? "No hay nada con «" + buscado + "» en Steam." : "Resultados de «" + buscado + "»") : Lista.Count == 0 ? "" : Lista.Count == 1 ? "Vigilo 1 juego" : "Vigilo " + Lista.Count + " juegos";
                g.DrawString(t, fb, error != "" ? ro : cl, new RectangleF(16, 99, bVolver != null && bVolver.Visible ? 476 : PW - 32, 18), sf);
                g.DrawLine(pen, 12, PH - 32, PW - 12, PH - 32); g.DrawString("Precios de la tienda de Steam. Miro cada 6 horas con c00lgui abierto, aunque esté escondido.", fp, gr, 16, PH - 25);
            }
        }
        static void Construir()
        {
            if (lista == null || lista.IsDisposed || Ventana == null) return; bool res = hallados != null; bVolver.Visible = res; HBoton.Marcar(bMirar, false, Lista.Count == 0 || mirando);
            lista.SuspendLayout(); VentanaHerr.Vaciar(lista); int y = 2; var gris = VentanaHerr.Gris; var verde = Color.FromArgb(120, 230, 130);
            if (!res && Lista.Count == 0) lista.Controls.Add(VentanaHerr.Texto("Todavía no vigilo ningún juego.\n\nEscribe arriba el que quieras, dale a BUSCAR y luego a AVÍSAME. Cuando baje de precio en Steam, te lo digo.", 6, 10, 590, 90, 10, Color.White));
            foreach (var j in res ? hallados : Lista)
            {
                var jj = j; bool ya = Sigue(j.Id); int re = j.Rebaja;
                lista.Controls.Add(new PictureBox { Location = new Point(4, y), Size = new Size(150, 57), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Image = Tarjeta.Leer(FotoDe(j)) });
                lista.Controls.Add(VentanaHerr.Texto(j.Nombre, 164, y, 262, 19, 10.5, Color.White, FontStyle.Bold));
                lista.Controls.Add(VentanaHerr.Texto(j.Fuera ? "Ya no está en la tienda" : j.Ahora < 0 ? "Gratis o sin precio todavía" : Dinero(j.Ahora, j.Moneda) + (re > 0 ? "   −" + re + " %  (normal " + Dinero(j.Normal, j.Moneda) + ")" : ""), 164, y + 20, 262, 18, 9.5, re > 0 ? verde : Color.FromArgb(225, 225, 225), re > 0 ? FontStyle.Bold : FontStyle.Regular));
                if (res) { var b = HBoton.Nuevo(ya ? "✔ YA LO VIGILO" : "AVÍSAME", 440, y + 10, 160, 36, () => Seguir(jj)); lista.Controls.Add(b); HBoton.Marcar(b, !ya, ya); }
                else
                {
                    lista.Controls.Add(VentanaHerr.Texto(j.Minimo < 0 ? "" : j.Minimo == j.Ahora ? "Lo más barato desde que lo vigilo" : "Lo más barato que lo he visto: " + Dinero(j.Minimo, j.Moneda), 164, y + 39, 262, 17, 8.5, gris));
                    lista.Controls.Add(HBoton.Nuevo("VER", 434, y, 62, 26, () => Ver(jj), 8.5)); lista.Controls.Add(HBoton.Nuevo("QUITAR", 502, y, 98, 26, () => Quitar(jj), 8.5)); lista.Controls.Add(HBoton.Nuevo(j.Cuando == 0 ? "AVISO: SI BAJA ALGO" : "AVISO: −" + j.Cuando + " % O MÁS", 434, y + 30, 166, 26, () => Cambiar(jj), 8));
                }
                y += 70;
            }
            VentanaHerr.EscalarNuevos(lista); lista.ResumeLayout(); try { Tema.Transparentar(); } catch { } Ventana.Invalidate();
        }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
    }
}
