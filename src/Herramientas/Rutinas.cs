// =====================================================================
//  RUTINAS (26/12/2026; botón c00lgui:rutinas; en el buscador, su nombre; voz «rutina a jugar»). Un botón que hace varias cosas seguidas: abrir programas y páginas, skin, volumen, no molestar, música, letra y luces.
//  Vienen tres de muestra (A JUGAR, A ESTUDIAR, A DORMIR) que se pueden cambiar o quitar. Una acción nueva = una línea en Acciones. Nada borra, compra ni instala.
//  Pruebas: Listo.Abrir (apunta en vez de abrir) y EXE_LAB_DIR.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Exe
{
    public static class Rutinas
    {
        public class Paso { public string Que = "", Dato = "", Nombre = ""; } public class Rutina { public string Nombre = ""; public List<Paso> Pasos = new List<Paso>(); }
        static List<Rutina> lista; public static List<Rutina> Lista => lista ??= Leer(); static string Ruta => Lab.Ruta("rutinas.json"); public static readonly List<string> Hecho = new List<string>();
        static List<Rutina> DeSerie() => new List<Rutina>
        {
            new Rutina { Nombre = "A jugar", Pasos = { new Paso { Que = "abrir", Dato = "steam://open/main", Nombre = "Steam" }, new Paso { Que = "abrir", Dato = "discord://", Nombre = "Discord" }, new Paso { Que = "molestar", Dato = "120" }, new Paso { Que = "volumen", Dato = "70" } } },
            new Rutina { Nombre = "A estudiar", Pasos = { new Paso { Que = "molestar", Dato = "60" }, new Paso { Que = "aviso", Dato = "Descanso en 50 min" }, new Paso { Que = "volumen", Dato = "30" } } },
            new Rutina { Nombre = "A dormir", Pasos = { new Paso { Que = "musica", Dato = "no" }, new Paso { Que = "luces", Dato = "negro" }, new Paso { Que = "volumen", Dato = "15" }, new Paso { Que = "apagar", Dato = "30" } } },
        };
        static List<Rutina> Leer() { try { if (File.Exists(Ruta)) return new JavaScriptSerializer().Deserialize<List<Rutina>>(File.ReadAllText(Ruta, Encoding.UTF8)) ?? DeSerie(); } catch (Exception ex) { App.Log("rutinas", ex); try { File.Copy(Ruta, Ruta + ".roto", true); } catch { } } return DeSerie(); }
        public static void Guardar() { try { Directory.CreateDirectory(Path.GetDirectoryName(Ruta)); App.Escribir(Ruta, new[] { new JavaScriptSerializer().Serialize(Lista) }, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("rutinas", ex); } }
        public static void AlArrancar() { }

        // clave, cómo se llama en la lista, qué hace
        static readonly Dictionary<string, (Func<Paso, string> dice, Action<Paso> hace)> Acciones = new Dictionary<string, (Func<Paso, string>, Action<Paso>)>
        {
            ["abrir"] = (p => "Abrir " + (p.Nombre != "" ? p.Nombre : p.Dato), p => { if (p.Dato.StartsWith("c00lgui:")) Herramientas.Abrir(p.Dato.Substring(8), null); else if (p.Dato.StartsWith("app:")) Listo.Abrir("explorer.exe", "shell:AppsFolder\\" + p.Dato.Substring(4)); else Listo.Abrir(Environment.ExpandEnvironmentVariables(p.Dato), null); }),
            ["skin"] = (p => "Ponerse la skin " + p.Dato, p => { if (App.Skins.ContainsKey(p.Dato) && App.Panel?.SkinNombre != p.Dato) App.Panel?.AplicarSkin(p.Dato); }),
            ["volumen"] = (p => "Volumen del PC al " + p.Dato + " %", p => { if (!Lab.Prueba) VolumenPc.Valor = Entero(p.Dato, 50); }),
            ["molestar"] = (p => p.Dato == "0" ? "Quitar «No molestar»" : "No molestar durante " + Cuando.Largo(TimeSpan.FromMinutes(Entero(p.Dato, 60))), p => { int m = Entero(p.Dato, 60); if (m == 0) NoMolestar.Quitar(); else NoMolestar.Poner(m); }),
            ["musica"] = (p => p.Dato == "si" ? "Poner música" : "Parar la música", p => { if (Lab.Prueba) return; if (p.Dato == "si") _ = Musica.Seguir(); else Musica.Pausa(); }),
            ["letra"] = (p => p.Dato == "si" ? "Encender la letra flotante" : "Apagar la letra flotante", p => Letra.Poner(p.Dato == "si")),
            ["luces"] = (p => p.Dato == "negro" ? "Apagar las luces LED" : "Luces LED en " + p.Dato, p => { var c = Luces.Colores.FirstOrDefault(x => x.nombre == p.Dato); if (c.nombre == null || !App.Aj.LucesActivo) return; App.Aj.LucesModo = "fijo"; App.Aj.LucesColor = Luces.Hexa(c.color); App.Aj.Guardar(); Luces.Aplicar(); }),
            ["aviso"] = (p => "Avisarme: " + p.Dato, p => Avisos.Poner(p.Dato)),
            ["apagar"] = (p => "Apagar el PC a los " + Cuando.Largo(TimeSpan.FromMinutes(Entero(p.Dato, 30))), p => Apagar.Poner("apagar", DateTime.Now.AddMinutes(Math.Max(2, Entero(p.Dato, 30))))),
            ["esconder"] = (p => "Esconder el panel", p => App.Panel?.Esconder()),
        };
        static int Entero(string s, int n) => int.TryParse(s, out var v) ? Math.Max(0, Math.Min(1440, v)) : n;
        public static string Dice(Paso p) => Acciones.TryGetValue(p.Que, out var a) ? a.dice(p) : p.Que;
        static bool haciendo;
        public static async Task<int> Hacer(Rutina r)
        {
            if (haciendo) return 0; haciendo = true; int mal = 0; Hecho.Clear();
            try { foreach (var p in r.Pasos.ToList()) { try { if (Acciones.TryGetValue(p.Que, out var a)) { a.hace(p); Hecho.Add(Dice(p)); } } catch (Exception ex) { mal++; App.Log("rutina: " + p.Que, ex); } await Task.Delay(Lab.Prueba ? 10 : 350); } } finally { haciendo = false; }
            var t = mal == 0 ? "«" + r.Nombre + "»: hecho." : "«" + r.Nombre + "»: hecho, menos " + mal + (mal == 1 ? " cosa" : " cosas") + " que no " + (mal == 1 ? "ha" : "han") + " querido abrirse."; var pa = App.Panel; if (pa != null && !pa.Escondido && !pa.Ocupado && !pa.IntroActiva) pa.Decir(t); return mal;
        }

        // ---------- la ventana ----------
        const int RW = 640, RH = 500; public static Form Ventana; static bool saliendo; static System.Windows.Forms.Panel izq, der; static int cual; static int seguro;
        public static void Mostrar()
        {
            if (Ventana == null || Ventana.IsDisposed)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Rutinas", RW, RH, Pinta, () => saliendo); izq = VentanaHerr.Zona(16, 60, 190, 380); der = VentanaHerr.Zona(222, 60, RW - 238, 380); f.Controls.Add(izq); f.Controls.Add(der); f.Controls.Add(HBoton.Nuevo("NUEVA RUTINA", 16, 450, 190, 32, () => { Lista.Add(new Rutina { Nombre = "Rutina " + (Lista.Count + 1) }); cual = Lista.Count - 1; Guardar(); Rehacer(); }, 9)); f.Disposed += (s, e) => { if (Ventana == f) Ventana = null; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            Rehacer(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate();
        }
        static void Luego() { if (Ventana != null && !Ventana.IsDisposed) Ventana.BeginInvoke((Action)Rehacer); }
        static void Mas(Paso p) { Lista[cual].Pasos.Add(p); Guardar(); Luego(); }
        static void Rehacer()
        {
            if (Ventana == null || Ventana.IsDisposed) return; cual = Math.Max(0, Math.Min(cual, Lista.Count - 1)); VentanaHerr.Vaciar(izq); VentanaHerr.Vaciar(der); int y = 0; for (int i = 0; i < Lista.Count; i++) { int k = i; var b = HBoton.Nuevo(Lista[i].Nombre, 0, y, 170, 36, () => { cual = k; Luego(); }, 10); HBoton.Marcar(b, i == cual); izq.Controls.Add(b); y += 42; } VentanaHerr.EscalarNuevos(izq);
            if (Lista.Count == 0) { Ventana.Invalidate(); return; } var r = Lista[cual]; var n = new TextBox { Text = r.Nombre, Location = new Point(0, 4), Size = new Size(200, 26), MaxLength = 24, BackColor = Tema.Subir(Tema.F, 26), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = G.Fnt("Arial", 12, FontStyle.Bold) }; n.Leave += (s, e) => { if (n.Text.Trim() != "" && r.Nombre != n.Text.Trim()) { r.Nombre = n.Text.Trim(); Guardar(); Luego(); } }; der.Controls.Add(n); var ya = HBoton.Nuevo("¡HAZLO!", 212, 0, 110, 32, () => _ = Hacer(r), 11); HBoton.Marcar(ya, true); der.Controls.Add(ya);
            Button q = null; q = HBoton.Nuevo("✕", 330, 0, 36, 32, () => { if (unchecked(App.Ahora - seguro) > 3000) { seguro = App.Ahora; q.Text = "¿SÍ?"; return; } Lista.Remove(r); Guardar(); Luego(); }, 9); der.Controls.Add(q); y = 46; if (r.Pasos.Count == 0) { der.Controls.Add(VentanaHerr.Texto("Está vacía. Añade cosas con los botones de abajo.", 0, y, 380, 20, 9.5, VentanaHerr.Gris)); y += 28; }
            for (int i = 0; i < r.Pasos.Count; i++) { int k = i; der.Controls.Add(VentanaHerr.Texto((i + 1) + ". " + Dice(r.Pasos[i]), 0, y + 4, 290, 20, 10, Color.White)); der.Controls.Add(HBoton.Nuevo("↑", 300, y, 28, 24, () => { if (k > 0) { var p = r.Pasos[k]; r.Pasos.RemoveAt(k); r.Pasos.Insert(k - 1, p); Guardar(); Luego(); } }, 9)); der.Controls.Add(HBoton.Nuevo("✕", 334, y, 28, 24, () => { r.Pasos.RemoveAt(k); Guardar(); Luego(); }, 9)); y += 29; }
            y += 8; der.Controls.Add(VentanaHerr.Texto("Añadir", 0, y, 200, 18, 9.5, Tema.TC(255), FontStyle.Bold)); y += 22; int x = 0; void Menu(string t, Func<IEnumerable<(string, Action)>> que) { Button b = null; b = HBoton.Nuevo(t, x, y, 116, 28, () => { var m = new ContextMenuStrip { MaximumSize = new Size(500, 600) }; foreach (var (te, h) in que()) { var hh = h; m.Items.Add(te.Replace("&", "&&"), null, (s, e) => { try { hh(); } catch (Exception ex) { App.Log("rutina: añadir", ex); } }); } m.Show(b, 0, b.Height); }, 8); der.Controls.Add(b); x += 122; if (x > 300) { x = 0; y += 34; } }
            Menu("UN BOTÓN ▾", () => App.Botones.Select(b => (b.Nombre, (Action)(() => Mas(new Paso { Que = "abrir", Dato = b.Abrir, Nombre = b.Nombre }))))); Menu("UN PROGRAMA ▾", () => { Indice.Mirar(); var l = Indice.Programas.OrderBy(p => p.Nombre).ToList(); return l.Count == 0 ? new[] { ("Mirando tus programas… prueba en un momento", (Action)(() => { })) } : l.Select(p => (p.Nombre, (Action)(() => Mas(new Paso { Que = "abrir", Dato = "app:" + p.Id, Nombre = p.Nombre })))); }); Menu("UNA PÁGINA ▾", () => { var t = Lab.Prueba ? "https://example.com" : Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""; return new[] { Uri.TryCreate(t, UriKind.Absolute, out var u) && u.Scheme.StartsWith("http") ? ("La que tengo copiada: " + (t.Length > 60 ? t.Substring(0, 60) + "…" : t), (Action)(() => Mas(new Paso { Que = "abrir", Dato = t, Nombre = u.Host.Replace("www.", "") }))) : ("Copia primero la dirección y vuelve a pulsar", () => { }) }; });
            Menu("UNA SKIN ▾", () => App.OrdenSkins.Where(s => !App.Archivadas.Contains(s)).Select(s => (s, (Action)(() => Mas(new Paso { Que = "skin", Dato = s }))))); Menu("VOLUMEN ▾", () => new[] { 0, 15, 30, 50, 70, 100 }.Select(v => (v + " %", (Action)(() => Mas(new Paso { Que = "volumen", Dato = v.ToString() }))))); Menu("OTRA COSA ▾", () => new[] { ("molestar", "60"), ("molestar", "120"), ("molestar", "0"), ("musica", "si"), ("musica", "no"), ("letra", "si"), ("letra", "no"), ("luces", "morado"), ("luces", "rojo"), ("luces", "negro"), ("aviso", "Descanso en 50 min"), ("apagar", "30"), ("apagar", "60"), ("esconder", "") }.Select(a => (Dice(new Paso { Que = a.Item1, Dato = a.Item2 }), (Action)(() => Mas(new Paso { Que = a.Item1, Dato = a.Item2 })))));
            VentanaHerr.EscalarNuevos(der); Ventana.Invalidate();
        }
        static void Pinta(Graphics g) { using (var fp = G.FntP("Arial", 8.5)) using (var gr = new SolidBrush(VentanaHerr.Gris)) g.DrawString("También puedes escribir su nombre en el buscador, o decir «rutina a jugar».", fp, gr, 220, 458); using (var p = new Pen(Tema.TC(80), 1)) g.DrawLine(p, 212, 60, 212, 440); }
        public static void CerrarTodo() { if (Ventana != null && !Ventana.IsDisposed) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
