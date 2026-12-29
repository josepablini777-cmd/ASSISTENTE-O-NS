// Lectura de datos: skins.json (sacado de c00lgui.ps1 con herramientas_port\exportar_skins.ps1), los diálogos y las archivadas.
// El JSON se lee con JavaScriptSerializer: los objetos llegan como Dictionary<string, object> y las listas como object[].
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Exe
{
    public static class Json
    {
        public static object Leer(string ruta)
        {
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };
            return js.DeserializeObject(File.ReadAllText(ruta, Encoding.UTF8));
        }
        public static string Escribir(object o) => new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(o);
    }

    // Ayudas para leer valores sueltos del JSON sin pelearse con los tipos
    public static class D
    {
        public static string Str(object o) => o == null ? null : Convert.ToString(o, CultureInfo.InvariantCulture);
        public static double Num(object o, double def = 0)
        {
            if (o == null) return def;
            if (o is string s) return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : def;
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return def; }
        }
        public static int Int(object o, int def = 0) => (int)Math.Round(Num(o, def));
        public static bool Bool(object o) => o is bool b ? b : (o != null && !(o is string s && s.Length == 0) && Num(o, 1) != 0);
        // "#AARRGGBB" -> Color
        public static Color Col(object o, Color def = default)
        {
            var s = Str(o);
            if (string.IsNullOrEmpty(s) || s[0] != '#') return def;
            uint v = uint.Parse(s.Substring(1), NumberStyles.HexNumber);
            if (s.Length == 7) v |= 0xFF000000;
            return Color.FromArgb(unchecked((int)v));
        }
        public static bool EsCol(object o) => o is string s && s.Length == 9 && s[0] == '#';
        public static object[] Arr(object o) => o is object[] a ? a : o is ArrayList al ? al.ToArray() : o == null ? new object[0] : new[] { o };
        public static Dictionary<string, object> Dic(object o) => o as Dictionary<string, object>;
        // valor de una clave (null si no hay diccionario o no está la clave)
        public static object Get(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) ? v : null;
        public static List<string> Lista(object o) => Arr(o).Select(Str).Where(x => x != null).ToList();
        public static int[] Ints(object o) => Arr(o).Select(x => Int(x)).ToArray();
        public static Rectangle Rect(object o) { var r = Ints(o); return r.Length >= 4 ? new Rectangle(r[0], r[1], r[2], r[3]) : Rectangle.Empty; }
    }

    // Una skin: los campos de su entrada en $Skins + las frases de dialogos\<nombre>.json, todo en el mismo diccionario (Datos).
    // Lo común está en propiedades; lo propio de cada estilo se lee con S("Campo"), N("Campo"), Col("Campo"), L("Lista"), Dic("Tabla").
    public class Skin
    {
        public string Nombre;
        public Dictionary<string, object> Datos;
        public Skin(string nombre, Dictionary<string, object> d) { Nombre = nombre; Datos = d; }

        public object this[string k] => Datos.TryGetValue(k, out var v) ? v : null;
        public bool Tiene(string k) => Datos.TryGetValue(k, out var v) && v != null && !(v is string s && s.Length == 0) && !(v is object[] a && a.Length == 0);
        public string S(string k, string def = null) => D.Str(this[k]) ?? def;
        public double N(string k, double def = 0) => D.Num(this[k], def);
        public int I(string k, int def = 0) => D.Int(this[k], def);
        public bool B(string k) => D.Bool(this[k]);
        public Color Col(string k, Color def = default) => D.Col(this[k], def);
        public List<string> L(string k) => D.Lista(this[k]);
        public Dictionary<string, object> Dic(string k) => D.Dic(this[k]) ?? new Dictionary<string, object>();
        public Rectangle R(string k) => D.Rect(this[k]);

        public string Estilo => S("Estilo", "");
        public string Titulo => S("Titulo", "");
        public string Sub => S("Sub", "");
        public int Alto => Disposicion.Og && Tiene("AltoOG") ? I("AltoOG") : I("Alto", 312);
        public int Top => I("Top", 0);
        public Color Fondo => Col("Fondo", Color.Black);
        public Color Borde => Col("Borde", Color.Red);
        public Color Sombra => Col("Sombra", Color.FromArgb(90, 0, 0));
        public Color TituloColor => Col("TituloColor", Color.White);
        public Color SubColor => Col("SubColor", Color.Gray);
        public Color BtnFondo => Col("BtnFondo", Color.Black);
        public Color BtnTexto => Col("BtnTexto", Color.White);
        public Color BtnTextoHover => Col("BtnTextoHover", BtnTexto);
        public Color BtnBorde => Col("BtnBorde", Color.Red);
        public int BtnBordeAncho => I("BtnBordeAncho", 1);
        public Color BtnHover => Col("BtnHover", Color.DarkRed);
        public Color BtnPress => Col("BtnPress", Color.Red);
        public Color BarraBtnTexto => Col("BarraBtnTexto", BtnTexto);
        public Color StatusColor => Col("StatusColor", Color.White);
        public string Fuente => S("Fuente", "Arial");
        public string FuenteTitulo => S("FuenteTitulo", "Arial Black");
        public double Opacidad => N("Opacidad", 1.0);
        public int Velocidad => Math.Max(1, I("Velocidad", 1));
        public bool ConActores => Tiene("Actores");
        public bool ConGif => Tiene("Gif") && !ConActores;
        public int Ancho => Disposicion.Og && Tiene("AnchoOG") ? I("AnchoOG") : Tiene("Ancho") ? I("Ancho") : ConGif ? 616 : 408;
        public Rectangle Burbuja => R("Burbuja");
        public Color BurTexto => Col("BurTexto", Color.White);
        public string BurFuente => S("BurFuente", Fuente);

        // frases
        public List<string> Hola => L("Hola");
        public List<string> Yo => L("Yo");
        public List<string> Frases => L("Frases");
        public List<string> Idle => L("Idle");
        public List<string> Clic => L("Clic");
        public List<string> PorApp(string boton) => D.Lista(Dic("PorApp").TryGetValue(boton, out var v) ? v : null);
        public string AlVenirDe(string otra) => Dic("AlVenirDe").TryGetValue(otra ?? "", out var v) ? D.Str(v is object[] a ? App.Azar(D.Lista(a)) : v) : null;
        public List<string> Opina(string otra) => D.Lista(Dic("Opina").TryGetValue(otra ?? "", out var v) ? v : null);
    }

    public static class Cargador
    {
        public static void Todo()
        {
            var raiz = D.Dic(Json.Leer(App.Ruta(@"datos\skins.json")));
            var sk = D.Dic(raiz["Skins"]);
            App.Skins = new Dictionary<string, Skin>(); App.OrdenSkins = new List<string>();
            foreach (var kv in sk) { App.Skins[kv.Key] = new Skin(kv.Key, D.Dic(kv.Value)); App.OrdenSkins.Add(kv.Key); }
            App.Grupos = new Dictionary<string, Dictionary<string, string>>();
            App.OrdenGrupos = new List<string>();
            foreach (var kv in D.Dic(raiz["Grupos"]))
            {
                var g = new Dictionary<string, string>(); var orden = new List<string>();
                foreach (var s in D.Dic(kv.Value)) { g[s.Key] = D.Str(s.Value) ?? ""; orden.Add(s.Key); }
                App.Grupos[kv.Key] = g; App.OrdenGrupos.Add(kv.Key); App.OrdenEnGrupo[kv.Key] = orden;
            }
            App.DatosExtra = D.Dic(raiz["Datos"]) ?? new Dictionary<string, object>();
            Dialogos();
            MisSkins.Cargar();   // las que ha hecho la persona
            Archivadas();
        }

        // dialogos\<skin>.json: cada clave se mete en los datos de la skin (como Cargar-Dialogos)
        public static void Dialogos()
        {
            var dir = App.Ruta("dialogos");
            foreach (var s in App.Skins.Values)
            {
                var f = Path.Combine(dir, s.Nombre + ".json");
                if (!File.Exists(f)) continue;
                try { foreach (var kv in D.Dic(Json.Leer(f))) s.Datos[kv.Key] = kv.Value; }
                catch (Exception ex) { App.Log("DIALOGOS " + s.Nombre, ex); }
            }
            var fc = Path.Combine(dir, "_charlas.json");
            App.Charlas.Clear();
            if (File.Exists(fc))
                try
                {
                    foreach (var ch in D.Arr(D.Dic(Json.Leer(fc))["charlas"]))
                        App.Charlas.Add(D.Arr(ch).Select(l => D.Lista(l).ToArray()).Where(l => l.Length >= 2).ToList());
                }
                catch (Exception ex) { App.Log("CHARLAS", ex); }
        }

        public static void Archivadas()
        {
            App.Archivadas.Clear();
            var f = App.Ruta("archivadas.txt");
            if (!File.Exists(f)) return;
            string[] todo; try { todo = App.Lineas(f); } catch (Exception ex) { App.Log("archivadas.txt", ex); return; }
            foreach (var l in todo)
            {
                var n = l.Trim();
                if (n.Length > 0 && !n.StartsWith("#") && App.Skins.ContainsKey(n)) App.Archivadas.Add(n);
            }
        }
        public static void GuardarArchivadas()
        {
            var l = new List<string> { "# Vault de skins: las guardadas no salen en el menú Skins ni en las charlas. Se sacan desde Ajustes > Personaje > Vault de skins.", "# Un nombre por línea (el nombre exacto de la skin)." };
            l.AddRange(App.OrdenSkins.Where(App.Archivadas.Contains));
            try { App.Escribir(App.Ruta("archivadas.txt"), l, new UTF8Encoding(false)); } catch (Exception ex) { App.Log("archivadas.txt", ex); }
        }
    }
}
