// LA LETRA ENTERA (26/12/2026; botón LETRA ENTERA de la letra flotante): toda la canción, con la frase que toca marcada; un clic salta a esa frase.
//   - TRADUCIR: debajo de cada frase, y también debajo de la letra flotante (ajuste LetTraducir). Con el traductor que va en el PC (TraductorMotor): la letra no sale de aquí. Se guarda con la canción.
//   - PEGAR LETRA: para las canciones que LRCLIB no tiene. Si lo pegado lleva tiempos (.lrc) vale tal cual; si no, se marca a mano: ESPACIO cuando empieza cada frase.
// Sigue en Letra.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Letra
    {
        // ---------- traducir ----------
        static string tradDice = ""; static bool traduciendo; public static string TradDice => tradDice; static Dictionary<string, string> trad = new Dictionary<string, string>();
        /// null = no hace falta o no se sabe
        public static string Traducida(string frase) => trad.TryGetValue(frase, out var t) && t != "" && !t.Equals(frase, StringComparison.OrdinalIgnoreCase) ? t : null;
        /// de qué idioma es: por las letras (japonés, ruso…) o por las palabras cortas que más salen. "" = no se sabe
        public static string Idioma(string t)
        {
            int kana = t.Count(c => c >= 0x3040 && c <= 0x30ff), han = t.Count(c => c >= 0x4e00 && c <= 0x9fff), hang = t.Count(c => c >= 0xac00 && c <= 0xd7af), cir = t.Count(c => c >= 0x400 && c <= 0x4ff), n = Math.Max(1, t.Count(char.IsLetter));
            if (kana > n * 0.12) return "ja"; if (hang > n * 0.25) return "ko"; if (han > n * 0.4) return "zh"; if (cir > n * 0.4) return "ru";
            var ps = Regex.Matches(t.ToLowerInvariant(), @"[\p{L}']+").Cast<Match>().Select(m => m.Value).ToList(); if (ps.Count == 0) return ""; string mejor = ""; int max = 0;
            foreach (var (id, l) in cortas) { int k = ps.Count(l.Contains); if (k > max) { max = k; mejor = id; } } return max >= Math.Max(2, ps.Count * 0.06) ? mejor : "";
        }
        static readonly (string id, HashSet<string> l)[] cortas = new[]
        {
            ("es", "que de no la el y en lo un por qué me una te se con para mi está si bien pero yo eso las sí su tu aquí del al como le más esto ya todo esta vamos muy hay ahora algo estoy tengo nos nada cuando él los soy"),
            ("en", "you i the to a and it of that in is me what this for my on your we don't be do i'm it's no are have not all know with can was like just get but here up so out if about they she he when will one"),
            ("fr", "je de est pas le vous la tu que un il et à a ne les ce en on ça une ai pour des moi qui nous mais y me dans du bien elle si tout plus non mon suis te au avec va oui toi"),
            ("de", "ich sie das ist du nicht die und es der was wir zu ein er in ja mir mit wie den mich auf dass aber eine hat so hier war für von dich wenn nur"),
            ("it", "non che di e la il un a per è in una mi sono ho ma l' lo ha le si ti i con cosa se io come da ci no questo qui hai sei del bene tu sì me più al mio c'è"),
            ("pt", "que não o de a é você e eu um para se me uma está com do por te os bem em ele isso mas da as no na sim mais meu aqui tudo ela sua muito minha estou"),
        }.Select(x => (x.Item1, new HashSet<string>(x.Item2.Split(' ')))).ToArray();
        static void DiTrad(string t) { tradDice = t; RefrescarEntera(); if (movida != null && pestana == "sitio" && hoja != null && !hoja.IsDisposed) hoja.Controls.OfType<Label>().Where(l => Equals(l.Tag, "trad")).ToList().ForEach(l => l.Text = tradDice); }
        public static void PonerTraducir(bool si) { App.Aj.LetTraducir = si; App.Aj.Guardar(); vista = int.MinValue; if (si) _ = TraducirTodo(); else DiTrad(""); RefrescarEntera(); }
        public static Func<string, string[], Task<string[]>> PruebaTraductor;
        static async Task TraducirTodo()
        {
            if (!App.Aj.LetTraducir || traduciendo) return; if (lineas.Count == 0 || guardada == null) { DiTrad("Pon una canción con letra."); return; }
            var g = guardada; var c = actual; var todas_ = lineas.Select(l => l.Texto).Where(t => t.Any(char.IsLetter)).Distinct().ToList();
            if (g.Trad != null && g.Trad.Count > 0) { trad = g.Trad; vista = int.MinValue; DiTrad("Traducida."); return; }
            var de = Idioma(string.Join("\n", todas_)); if (de == "es") { DiTrad("Esta ya está en español."); return; } if (de == "") { DiTrad("No sé en qué idioma está."); return; }
            var nom = TraductorMotor.De(de).Nombre.ToLower(); if (PruebaTraductor == null && !TraductorMotor.Lista(de)) { DiTrad("Está en " + nom + ": baja ese idioma en el Traductor."); return; }
            traduciendo = true; DiTrad("Traduciendo del " + nom + "…");
            try
            {
                var r = PruebaTraductor != null ? await PruebaTraductor(de, todas_.ToArray()) : await TraductorMotor.Traducir(de, todas_.ToArray()); if (guardada != g) return;
                var d = new Dictionary<string, string>(); for (int i = 0; i < todas_.Count && i < r.Length; i++) d[todas_[i]] = (r[i] ?? "").Trim(); trad = g.Trad = d; Guardar(c, g); vista = int.MinValue; DiTrad("Traducida del " + nom + ". La hace el PC: a ratos se equivoca.");
            }
            catch (Exception ex) { App.Log("letra traducir", ex); DiTrad("No he podido traducirla."); } finally { traduciendo = false; if (guardada != g && lineas.Count > 0) _ = TraducirTodo(); }
        }
        /// la tira de la traducción, debajo de la letra
        static int AltoTrad(float em) => App.Aj.LetTraducir && trad.Count > 0 ? (int)(em * 1.25f) : 0;
        static void PintarTrad(Graphics g, string frase, int w, int y, int alto, float em, LetraEstilo e, int lado)
        {
            var t = Traducida(frase); if (t == null) return; g.ResetTransform(); g.SmoothingMode = SmoothingMode.AntiAlias; float tam = em * 0.62f; y -= (int)(em * 0.4f);
            using (var p = new GraphicsPath()) using (var f = new FontFamily("Segoe UI")) using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                p.AddString(t, f, (int)(FontStyle.Italic | FontStyle.Bold), tam, new PointF(0, 0), sf); var b = p.GetBounds(); if (b.Width <= 0) return; float k = Math.Min(1, (w - tam) / b.Width); int al = lado != 0 ? lado : e.Alinear == 0 ? -1 : e.Alinear == 2 ? 1 : 0; float x = al < 0 ? tam / 2 - b.Left * k : al > 0 ? w - tam / 2 - b.Right * k : w / 2f - (b.Left + b.Right) / 2 * k;
                using (var m = new Matrix(k, 0, 0, k, x, y + alto / 2f)) p.Transform(m); using (var pen = new Pen(Color.FromArgb(215, 0, 0, 0), Math.Max(2.5f, tam * 0.2f)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p); using (var br = new SolidBrush(Color.FromArgb(240, 255, 255, 255))) g.FillPath(br, p);
            }
        }

        // ---------- la ventana ----------
        const int EW = 540, EH = 620; public static Form Entera; static bool saliendoE; static System.Windows.Forms.Panel listaE; static Button eTrad, ePegar, eCopiar, eMarca, eAtras, eOir; static readonly Timer relojE = new Timer { Interval = 120 }; static int tocaE = -2, manoE, anchoE; static List<int> altosE = new List<int>();
        static List<string> porMarcar; static readonly List<double> marcas = new List<double>(); static string diceE = ""; public static int Marcadas => marcas.Count; public static bool Marcando => porMarcar != null;
        public static void MostrarEntera()
        {
            if (Entera == null || Entera.IsDisposed)
            {
                saliendoE = false; var f = VentanaHerr.Nueva("Letra entera", EW, EH, PintaE, () => saliendoE);
                eTrad = HBoton.Nuevo("TRADUCIR", 14, 56, 122, 30, () => PonerTraducir(!App.Aj.LetTraducir), 8.5); eCopiar = HBoton.Nuevo("COPIAR", 142, 56, 100, 30, () => { Listo.Copiar(TextoEntero()); Dice_("Copiada entera."); }, 8.5); ePegar = HBoton.Nuevo("PEGAR LETRA", 248, 56, 130, 30, () => { if (Marcando) { DejarDeMarcar(); Dice_("Dejado como estaba."); } else Pegar(Clipboard.ContainsText() ? Clipboard.GetText() : ""); }, 8.5);
                eCorr = HBoton.Nuevo("CORREGIR", 384, 56, 142, 30, () => PonerCorregir(!corrige), 8.5); eDes = HBoton.Nuevo("DESHACER", 142, 56, 100, 30, Deshacer, 8.5); eDes.TabStop = false;
                eMarca = HBoton.Nuevo("¡AHORA! (ESPACIO)", 14, EH - 82, 250, 40, Marcar, 11); eAtras = HBoton.Nuevo("UNA ATRÁS", 272, EH - 82, 120, 40, Desmarcar, 9); eOir = HBoton.Nuevo("QUE LO HAGA MI PC", 400, EH - 82, 126, 40, () => { var t = string.Join("\n", porMarcar ?? new List<string>()); DejarDeMarcar(); if (t != "") _ = Escuchar(t); }, 8); eMarca.TabStop = eAtras.TabStop = eOir.TabStop = false;
                listaE = VentanaHerr.Zona(12, 94, EW - 24, EH - 94 - 44); listaE.Paint += PintaListaE; listaE.MouseWheel += (s, e) => { manoE = App.Ahora | 1; listaE.Invalidate(); }; listaE.Scroll += (s, e) => { manoE = App.Ahora | 1; listaE.Invalidate(); };
                listaE.MouseClick += (s, e) => { if (corrige && !Marcando) { Escribir_(FraseEn(e.Y)); return; } int y = e.Y - listaE.AutoScrollPosition.Y, i = 0; foreach (var h in altosE) { if (y < h) break; y -= h; i++; } if (!Marcando && i < lineas.Count) IrA(lineas[i].T); };
                f.KeyPreview = true; f.KeyDown += (s, e) => { if (Marcando && e.KeyCode == Keys.Space) { e.Handled = e.SuppressKeyPress = true; Marcar(); } else if (Marcando && e.KeyCode == Keys.Back) { e.Handled = true; Desmarcar(); } };
                if (!Lab.Todo) { eTrad.Visible = false; eCopiar.Left = eDes.Left = 14; ePegar.Left = 120; eCorr.Left = 256; } f.Controls.AddRange(new Control[] { eTrad, eCopiar, ePegar, eCorr, eDes, eMarca, eAtras, eOir, listaE }); f.VisibleChanged += (s, e) => { if (!f.Visible) { GuardarCaja(); corrige = false; DejarDeMarcar(); relojE.Stop(); } }; f.Disposed += (s, e) => { if (Entera == f) { Entera = null; listaE = null; relojE.Stop(); } }; Entera = f; VentanaHerr.Colocar(f);
                if (!relojListo) { relojListo = true; relojE.Tick += (s, e) => { try { PasoE(); } catch (Exception ex) { App.Log("letra entera", ex); } }; }
            }
            RefrescarEntera(); Entera.Show(); VentanaHerr.AlaVista(Entera); Entera.Activate(); relojE.Start();
        }
        static bool relojListo; static int diceT; static void Dice_(string t) { diceE = t; diceT = App.Ahora; Entera?.Invalidate(); }
        static string TextoEntero() { var sb = new StringBuilder(); if (actual != null) sb.AppendLine(Nombre(actual)).AppendLine(); foreach (var l in lineas) { sb.AppendLine(l.Texto); var t = App.Aj.LetTraducir ? Traducida(l.Texto) : null; if (t != null) sb.AppendLine("   (" + t + ")"); } return sb.ToString().TrimEnd(); }
        static void RefrescarEntera()
        {
            if (Entera == null || Entera.IsDisposed || listaE == null) return; bool hay = lineas.Count > 0; PonBotonesCorregir(); HBoton.Marcar(eTrad, App.Aj.LetTraducir); HBoton.Marcar(eCopiar, false, !hay); ePegar.Text = Marcando ? "DEJARLO" : "PEGAR LETRA"; eMarca.Visible = eAtras.Visible = eOir.Visible = Marcando; int alto = (int)((EH - 94 - (Marcando ? 92 : 44)) * App.K); if (listaE.Height != alto) listaE.Height = alto; anchoE = 0; tocaE = -2; Entera.Invalidate(); listaE.Invalidate();
        }
        static IEnumerable<string> FrasesE => Marcando ? porMarcar : lineas.Select(l => l.Texto == "" ? "♪" : l.Texto);
        static void MedirE()
        {
            if (anchoE == listaE.ClientSize.Width) return; anchoE = listaE.ClientSize.Width; altosE = new List<int>(); float w = anchoE / App.K - 24;
            using (var bm = new Bitmap(1, 1)) using (var g = Graphics.FromImage(bm)) using (var ft = G.FntP("Segoe UI", 13, FontStyle.Bold)) using (var fp = G.FntP("Segoe UI", 9.5, FontStyle.Italic)) foreach (var t in FrasesE) { float h = g.MeasureString(t, ft, (int)w).Height + 8; var r = App.Aj.LetTraducir && !Marcando ? Traducida(t) : null; if (r != null) h += g.MeasureString(r, fp, (int)w).Height; altosE.Add((int)(h * App.K)); }
            listaE.AutoScrollMinSize = new Size(0, altosE.Sum() + listaE.Height / 3);
        }
        static void PasoE()
        {
            if (Entera == null || !Entera.Visible || listaE == null) return; if (caja != null && cajaDe != clave) GuardarCaja(); if (caja == null && diceE != "" && unchecked(App.Ahora - diceT) > 7000) { diceE = ""; Entera.Invalidate(); } MedirE(); int n = Marcando ? marcas.Count : lineas.Count == 0 || actual == null ? -1 : Toca(lineas, va + Ajuste + 0.05); if (n == tocaE) return; tocaE = n;
            if (caja == null && n >= 0 && n < altosE.Count && (manoE == 0 || unchecked(App.Ahora - manoE) > 5000)) { int y = altosE.Take(n).Sum() + altosE[n] / 2 - listaE.ClientSize.Height / 2; listaE.AutoScrollPosition = new Point(0, Math.Max(0, y)); } listaE.Invalidate(); Entera.Invalidate();
        }
        static void PintaE(Graphics g)
        {
            using (var fp = G.FntP("Arial", 9)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(Marcando ? "Pon la canción desde el principio y pulsa ESPACIO justo cuando empiece cada frase. Van " + marcas.Count + " de " + porMarcar.Count + "." : diceE != "" ? diceE : App.Aj.LetTraducir && tradDice != "" ? tradDice : !App.Aj.LetActivo ? "Enciende la letra flotante y pon algo en Música." : lineas.Count == 0 ? (estado == "" ? "Pon algo en Música." : estado) + " Si tienes la letra, cópiala y pulsa PEGAR LETRA." : corrige ? "Haz clic en la frase que esté mal, escríbela bien y pulsa INTRO." : "Un clic en una frase salta ahí.", fp, gr, new RectangleF(14, EH - 36, EW - 28, 30), sf);
        }
        static void PintaListaE(object s, PaintEventArgs e)
        {
            try
            {
                MedirE(); var g = e.Graphics; g.TranslateTransform(0, listaE.AutoScrollPosition.Y); g.ScaleTransform(App.K, App.K); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float w = listaE.ClientSize.Width / App.K - 24, y = 0, sube = -listaE.AutoScrollPosition.Y / App.K, hv = listaE.ClientSize.Height / App.K; int i = 0;
                using (var ft = G.FntP("Segoe UI", 13, FontStyle.Bold)) using (var fp = G.FntP("Segoe UI", 9.5, FontStyle.Italic)) using (var ac = new SolidBrush(Claro())) using (var ya = new SolidBrush(Color.FromArgb(150, 150, 162))) using (var tr = new SolidBrush(Color.FromArgb(170, 200, 205, 215)))
                    foreach (var t in FrasesE)
                    {
                        float h = altosE[i] / App.K; if (y + h > sube && y < sube + hv) { g.DrawString(t, ft, i == tocaE ? ac : i < tocaE ? ya : Brushes.White, new RectangleF(10, y + 2, w, h)); var r = App.Aj.LetTraducir && !Marcando ? Traducida(t) : null; if (r != null) { float ht = g.MeasureString(t, ft, (int)w).Height; g.DrawString(r, fp, tr, new RectangleF(11, y + ht, w, h - ht + 4)); } } y += h; i++;
                    }
            }
            catch (Exception ex) { App.Log("letra entera pinta", ex); }
        }
        /// salta a ese segundo de la canción (lo tuyo o YouTube Music)
        public static Action<double> PruebaSalto; static void IrA(double seg) { seg = Math.Max(0, seg - Ajuste); if (PruebaSalto != null) PruebaSalto(seg); else Musica.SaltarA(seg); vista = int.MinValue; manoE = 0; }

        // ---------- pegar una letra ----------
        /// lo que se copia de una web de letras trae rótulos («[Estribillo]»), que no se cantan
        public static List<string> Frases(string t) => (t ?? "").Replace("\r", "").Split('\n').Select(x => Regex.Replace(x, @"\s+", " ").Trim()).Where(x => x != "" && !Regex.IsMatch(x, @"^[\[\(].{1,40}[\]\)]$")).Take(400).Select(x => x.Length > 200 ? x.Substring(0, 200) : x).ToList();
        public static void Pegar(string t)
        {
            if (actual == null || !App.Aj.LetActivo) { Dice_("Primero enciende la letra flotante y pon la canción."); return; } if ((t ?? "").Trim() == "") { Dice_("No hay nada copiado. Copia la letra y pulsa otra vez."); return; }
            if (t.Length > 200000) { Dice_("Eso es demasiado largo para ser una letra."); return; } if (Leer(t).Count > 2) { PonerLetra(t); Dice_("Puesta: ya traía los tiempos."); return; }
            var l = Frases(t); if (l.Count < 2) { Dice_("Eso no parece una letra: necesito una frase en cada línea."); return; } porMarcar = l; marcas.Clear(); diceE = ""; claveMarca = clave; manoE = 0; RefrescarEntera(); Entera?.Focus();
        }
        static string claveMarca = "";
        public static void Marcar()
        {
            if (!Marcando) return; if (clave != claveMarca) { DejarDeMarcar(); Dice_("Has cambiado de canción: la letra no se ha guardado."); return; } double t = Math.Max(0, va - 0.12); if (marcas.Count > 0 && t <= marcas[marcas.Count - 1]) return;   // 0,12 = lo que se tarda en pulsar
            marcas.Add(t); if (marcas.Count < porMarcar.Count) { PasoE(); return; } var sb = new StringBuilder(); for (int i = 0; i < marcas.Count; i++) sb.Append('[').Append(((int)(marcas[i] / 60)).ToString("00")).Append(':').Append((marcas[i] % 60).ToString("00.00", CultureInfo.InvariantCulture)).Append(']').Append(porMarcar[i]).Append('\n');
            porMarcar = null; PonerLetra(sb.ToString()); Dice_("¡Hecha! Se guarda para esta canción.");
        }
        public static void Desmarcar() { if (marcas.Count > 0) { marcas.RemoveAt(marcas.Count - 1); PasoE(); } }
        static void DejarDeMarcar() { if (!Marcando) return; porMarcar = null; marcas.Clear(); RefrescarEntera(); }
        static void PonerLetra(string lrc) { guardada = new Guardada { Lrc = lrc, Elegida = true, Estilo = guardada?.Estilo }; Guardar(actual, guardada); pedida = true; trad = new Dictionary<string, string>(); lineas = Leer(lrc); PonerVistas(); vista = int.MinValue; Di("Letra puesta: " + Nombre(actual)); Refrescar(); RefrescarEntera(); if (App.Aj.LetTraducir) _ = TraducirTodo(); }

        // ---------- pasar un estilo a un amigo ----------
        const string MARCA = "c00l1:";
        public static string Codigo(LetraEstilo e) { var b = Encoding.UTF8.GetBytes(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(e)); using (var m = new System.IO.MemoryStream()) { using (var z = new System.IO.Compression.DeflateStream(m, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(b, 0, b.Length); return MARCA + Convert.ToBase64String(m.ToArray()); } }
        /// null si no vale. Lo que venga de fuera se repasa entero: solo valores que existen y números en su sitio
        public static LetraEstilo DeCodigo(string t)
        {
            try
            {
                var m = Regex.Match(t ?? "", @"c00l1:([A-Za-z0-9+/=]{20,6000})"); if (!m.Success) return null; string j; using (var s = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(Convert.FromBase64String(m.Groups[1].Value)), System.IO.Compression.CompressionMode.Decompress)) { var b = new byte[20001]; int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k; if (n > 20000) return null; j = Encoding.UTF8.GetString(b, 0, n); }
                var e = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<LetraEstilo>(j); if (e == null) return null; var d = new LetraEstilo(); string De(string v, (string id, string t)[] l, string serie) => l.Any(x => x.id == v) ? v : serie; string Co(string v, string serie) => Regex.IsMatch(v ?? "", "^[0-9A-Fa-f]{6}$") ? v : serie; string Fu(string v) => new string((v ?? "").Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == ',' || c == '|' || c == '.').Take(120).ToArray()); int En(int v, int a, int b) => Math.Max(a, Math.Min(b, v));
                e.Nombre = "DE UN AMIGO"; e.Fuente = Fu(e.Fuente) == "" ? d.Fuente : Fu(e.Fuente); e.Fuente2 = Fu(e.Fuente2); e.Fuente3 = Fu(e.Fuente3); e.Tam = En(e.Tam, 40, 250); e.Ancho = En(e.Ancho, 25, 100); e.Lineas = En(e.Lineas, 1, 3); e.Alinear = En(e.Alinear, 0, 2);
                e.Modo = De(e.Modo, LetraEstilo.Modos, d.Modo); e.Fondo = De(e.Fondo, LetraEstilo.Fondos, d.Fondo); e.Entrada = De(e.Entrada, LetraEstilo.Entradas, d.Entrada); e.Karaoke = De(e.Karaoke, LetraEstilo.Karaokes, d.Karaoke); e.Mueve = De(e.Mueve, LetraEstilo.Movimientos, d.Mueve); e.Particulas = De(e.Particulas, LetraEstilo.Particulas_, d.Particulas); e.Reparto = De(e.Reparto, LetraEstilo.Repartos, d.Reparto); e.Salida = De(e.Salida, LetraEstilo.Salidas, d.Salida); e.Corte = De(e.Corte, LetraEstilo.Cortes, d.Corte);
                e.Color1 = Co(e.Color1, d.Color1); e.Color2 = Co(e.Color2, d.Color2); e.Sin = Co(e.Sin, d.Sin); e.Otras = Co(e.Otras, d.Otras); e.ColBorde = Co(e.ColBorde, d.ColBorde); e.ColBrillo = Co(e.ColBrillo, ""); e.ColFondo = Co(e.ColFondo, d.ColFondo); e.ColTinta = Co(e.ColTinta, d.ColTinta);
                e.Borde = En(e.Borde, 0, 100); e.Sombra = En(e.Sombra, 0, 100); e.Brillo = En(e.Brillo, 0, 100); e.Opaco = En(e.Opaco, 20, 100); e.Opaco2 = En(e.Opaco2, 0, 100); e.FondoOpaco = En(e.FondoOpaco, 10, 100); e.Fuerza = En(e.Fuerza, 20, 200); e.AltoLado = En(e.AltoLado, 10, 90); return e;
            }
            catch { return null; }
        }
    }
}
