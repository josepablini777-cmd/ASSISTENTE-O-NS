// =====================================================================
//  ACTUALIZAR c00lgui (menú del icono, Ajustes > Ayuda, c00lgui:actualizar): mira si hay versión nueva en GitHub, la baja y la pone.
//  - Mira al minuto y medio de abrir y cada 12 horas (ActAviso; sin él, solo al abrir la ventana). No manda nada tuyo. Avisa una vez por versión.
//  - NUNCA se actualiza solo: hay que pulsar. La descarga sigue por donde iba si se corta (Subs.Bajar) y se comprueba con la huella de GitHub.
//  - El cambio de archivos lo hace Nucleo\Cambiazo.cs con c00lgui cerrado; si la nueva no abre, vuelve la de antes.
//  - En la carpeta del código (.git) no se actualiza: se cargaría lo que se está haciendo.
//  Pruebas: EXE_ACT_URL (otra dirección para la última versión), EXE_ACT_PRUEBA.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Exe
{
    public static class Actualizar
    {
        const string Repo = "josepablini777-cmd/ASSISTENTE-O-NS", Web = "https://github.com/" + Repo + "/releases"; static readonly string UrlPrueba = Environment.GetEnvironmentVariable("EXE_ACT_URL") ?? "";
        public class Info { public string Num = "", Nombre = "", Notas = "", Zip = "", Sha = ""; public long Tam; }
        public static Info Ultima; public static bool Mirando, Bajando; public static string Error = ""; static double pct; static string detalle = ""; static CancellationTokenSource corta; static int cuenta; static DateTime mirado = DateTime.MinValue;
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 8000000 };

        /// 9.10 es más nueva que 9.9
        public static int Comparar(string a, string b) { var x = a.Split('.').Select(int.Parse).ToArray(); var y = b.Split('.').Select(int.Parse).ToArray(); for (int i = 0; i < Math.Max(x.Length, y.Length); i++) { int c = (i < x.Length ? x[i] : 0).CompareTo(i < y.Length ? y[i] : 0); if (c != 0) return c; } return 0; }
        public static bool HayNueva => Ultima != null && Comparar(Ultima.Num, EstaVersion.Num) > 0;
        static bool Lista => HayNueva && Cambiazo.Preparada == Ultima.Num;

        // ---------- al abrir ----------
        static Timer reloj; static DateTime toca;
        public static void AlArrancar()
        {
            var t = new Timer { Interval = 4000 }; t.Tick += (s, e) => { t.Dispose(); try { Confirmar(); } catch (Exception ex) { App.Log("actualizar confirmar", ex); } }; t.Start();
            toca = DateTime.Now.AddSeconds(90); reloj = new Timer { Interval = 30000 }; reloj.Tick += async (s, e) => { try { await Vuelta(); } catch (Exception ex) { App.Log("actualizar", ex); } }; reloj.Start();
        }
        /// ha abierto bien (o se cierra sin problemas): el ayudante ya no tiene que volver a la de antes
        public static void Confirmar()
        {
            var b = Cambiazo.Confirmar(); if (b != null)
            {
                if (b.Estado == "bien") Contar($"¡Actualizado! Ahora soy la {b.A}. Lo tuyo sigue como estaba.", $"c00lgui {b.A}", "Ya estás en la última versión.", ("QUÉ HAY NUEVO", Mostrar));
                else { App.Aj.ActVisto = b.A; App.Aj.Guardar(); if (b.Estado == "vuelta") Contar($"Hecho: vuelvo a ser la {b.De}.", "Versión anterior", "Has vuelto a la " + b.De + "."); else Contar($"No he podido ponerme la {b.A}: {b.Motivo.TrimEnd('.')}. Sigo siendo la {b.De} y no has perdido nada.", "No se ha actualizado", "Sigues en la " + b.De + ". " + b.Motivo, ("VER", Mostrar)); }
            }
            var q = new Timer { Interval = 8000 }; q.Tick += (s, e) => { q.Dispose(); Task.Run(Cambiazo.Limpiar); }; q.Start();   // cuando el ayudante ya se ha ido
        }
        static void Contar(string frase, string titulo, string texto, params (string, Action)[] bot)
        {
            var p = App.Panel; if (p == null) return; if (p.Escondido) { Bandeja.UltimoGlobo = frase; Sentado.Avisar(frase); } else if (!p.Ocupado && !p.IntroActiva) p.Decir(frase); Tarjeta.Poner(new Tarjeta.Datos { Titulo = titulo, Texto = texto, Ms = 15000, Botones = bot });
        }
        static async Task Vuelta() { if (App.Aj.ActAviso && DateTime.Now >= toca && !Mirando && !Bajando) { toca = DateTime.Now.AddHours(12); await Mirar(); if (Error != "") toca = DateTime.Now.AddMinutes(60); } Avisar(); }
        /// lo dice el personaje + una tarjeta, una vez por versión y sin molestar si juegas
        public static string Avisar()
        {
            var p = App.Panel; if (!App.Aj.ActAviso || p == null || !HayNueva || Bajando || App.Aj.ActVisto == Ultima.Num || NoPuede != "" || Viva && Ventana.Visible) return null;
            if (NoMolestar.Activo || Sentado.Completa() != "" || Clips.Jugando || Tarjeta.Visible || !p.Escondido && p.Ocupado) return null;
            App.Aj.ActVisto = Ultima.Num; App.Aj.Guardar(); var t = $"¡Hay una versión nueva de c00lgui, la {Ultima.Num}! ¿Me actualizas?";
            Contar(t, "¡Hay versión nueva!", $"c00lgui {Ultima.Num}. Tú tienes la {EstaVersion.Num}. La IA y tus ajustes no se tocan.", ("LUEGO", null), ("VERLA", Mostrar)); return t;
        }

        // ---------- mirar y bajar ----------
        public static async Task Mirar()
        {
            if (Mirando || Bajando) return; Mirando = true; Error = ""; Refrescar();
            try
            {
                System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
                using (var q = new HttpRequestMessage(HttpMethod.Get, UrlPrueba != "" ? UrlPrueba : $"https://api.github.com/repos/{Repo}/releases/latest")) { q.Headers.UserAgent.ParseAdd("c00lgui"); using (var r = await http.SendAsync(q)) { r.EnsureSuccessStatusCode(); Ultima = Leer(await r.Content.ReadAsStringAsync()); mirado = DateTime.Now; } }
            }
            catch (Exception ex) { Error = "No he podido mirarlo: " + Red.Explicar(ex); }
            finally { Mirando = false; Refrescar(); }
        }
        public static Info Leer(string json)
        {
            var d = D.Dic(new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(json)); string S(object o, string k) => D.Str(D.Get(D.Dic(o), k)) ?? "";
            var m = Regex.Match(S(d, "tag_name"), @"^v?(\d{1,4}(\.\d{1,4}){1,3})$"); if (!m.Success) throw new Exception("no entiendo el número de la versión nueva."); var n = new Info { Num = m.Groups[1].Value, Nombre = S(d, "name"), Notas = Limpio(S(d, "body")) };
            string bien = UrlPrueba != "" ? new Uri(UrlPrueba).GetLeftPart(UriPartial.Authority) + "/" : Web + "/download/";
            foreach (var a in D.Arr(D.Get(d, "assets")))
            {
                var h = Regex.Match(S(a, "digest"), "^sha256:([0-9a-f]{64})$"); var u = S(a, "browser_download_url"); if (!Regex.IsMatch(S(a, "name"), @"^c00lgui.*\.zip$", RegexOptions.IgnoreCase) || !h.Success || !u.StartsWith(bien, StringComparison.Ordinal)) continue;
                n.Zip = u; n.Sha = h.Groups[1].Value; n.Tam = Convert.ToInt64(D.Get(D.Dic(a), "size")); break;
            }
            return n;
        }
        /// las notas de GitHub, sin los signos raros ni las fotos
        public static string Limpio(string t)
        {
            t = t.Replace("\r", ""); t = Regex.Replace(t, @"!\[[^\]]*\]\([^)]*\)|<[^>]+>", ""); t = Regex.Replace(t, @"\[([^\]]+)\]\([^)]*\)", "$1"); t = Regex.Replace(t, @"(?m)^\s*\|?[\s:|-]+\|[\s:|-]*$", ""); t = Regex.Replace(t, @"(?m)^\s*\|(.*)\|\s*$", x => x.Groups[1].Value.Replace("|", " · ").Trim(' ', '·'));
            t = Regex.Replace(t, @"(?m)^#+\s*(.+)$", x => x.Groups[1].Value.ToUpperInvariant()); t = Regex.Replace(t, @"(?m)^(\s*)[-*]\s+", "$1• "); t = Regex.Replace(t, @"\*\*|`|(?m)^>\s?", ""); t = Regex.Replace(t, @"(?<![\w*])\*([^*\n]+)\*(?![\w*])", "$1"); t = Regex.Replace(t, @"(?m)^\s*Descarga:.*$", "");   // cómo bajar el .zip a mano: aquí no hace falta
            t = Regex.Replace(t, @"[\uD83C-\uDBFF][\uDC00-\uDFFF]|\uFE0F|\u200D", ""); t = Regex.Replace(t, @"(?m)^[ \t]+(?=\S)(?!•)|[ \t]+$", ""); return Regex.Replace(t, @"\n{3,}", "\n\n").Trim();
        }
        /// por qué aquí no se puede actualizar solo ("" = se puede)
        public static string NoPuede => Lab.Activo ? "Esta es la versión de pruebas: no se actualiza sola." : Directory.Exists(App.Ruta(".git")) || File.Exists(App.Ruta(".git")) ? "Esta es la carpeta del código: aquí no me actualizo solo." : !string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(App.Ruta("EXE.exe")), StringComparison.OrdinalIgnoreCase) ? "No estoy en mi carpeta: baja el .zip de GitHub." : Ultima != null && Ultima.Zip == "" ? "Esta versión no trae un .zip que pueda comprobar: bájala de GitHub." : "";
        /// qué se cortaría si me cierro ahora ("" = nada)
        public static string Ocupado() =>
            Clips.Jugando ? "Estás jugando" : Descargador.EstaOcupado ? "El Descargador está trabajando" : Taller.Trabajando ? "El Taller está trabajando" : EditorNuevo.Trabajando || Editor.E != null && Editor.E.Trabajo != null ? "El Editor está trabajando" : EditorNuevo.Ventana != null && !EditorNuevo.Ventana.IsDisposed && EditorNuevo.Ventana.Visible ? "Tienes el Editor abierto: ciérralo" :
            Extensiones.Trabajando || Cerebro.Instalando || Subs.Instalando ? "Se está bajando algo en Descargas" : Escaner.Trabajando ? "El escáner está trabajando" : SinAnuncios.Trabajando ? "Se está cambiando el DNS" : "";

        public static async Task Bajar()
        {
            if (Bajando || Mirando || !HayNueva || NoPuede != "") return; Bajando = true; Error = ""; pct = 0; detalle = "Empezando…"; cuenta = 0; var c = corta = new CancellationTokenSource(); var u = Ultima; Refrescar();
            try
            {
                if (!Lista)
                {
                    Directory.CreateDirectory(Cambiazo.Dir); if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(App.Raiz))).AvailableFreeSpace < u.Tam * 3 + (300L << 20)) throw new IOException("espacio en disco");
                    var zip = Path.Combine(Cambiazo.Dir, "c00lgui-" + u.Num + ".zip"); foreach (var v in Directory.GetFiles(Cambiazo.Dir, "c00lgui-*.zip*")) if (!v.StartsWith(zip, StringComparison.OrdinalIgnoreCase)) File.Delete(v);   // restos de otra versión
                    await Subs.Bajar(u.Zip, zip, u.Tam, u.Sha, l => { pct = l / (double)Math.Max(1, u.Tam); detalle = $"{Util.Tam(l)} de {Util.Tam(u.Tam)}"; }, c.Token); detalle = "Preparando los archivos…";
                    await Task.Run(() => Cambiazo.Preparar(zip, u.Num, c.Token)); File.Delete(zip);
                }
                if (Viva && Ventana.Visible && Ocupado() == "") cuenta = App.Ahora + 8000 | 1; else if (!(Viva && Ventana.Visible)) Contar($"Ya tengo la {u.Num}. Cuando quieras me cierro y me la pongo.", "Lista para actualizar", "c00lgui " + u.Num + " ya está bajada.", ("LUEGO", null), ("VERLA", Mostrar));
            }
            catch (Exception) when (c.IsCancellationRequested) { Error = "Cancelado. Lo bajado se queda guardado."; }
            catch (Exception ex) { App.Log("actualizar bajar", ex); Error = "No se ha podido: " + Red.Explicar(ex); }
            finally { Bajando = false; corta = null; c.Dispose(); Refrescar(); }
        }
        /// se cierra y se la pone (o vuelve a la de antes)
        public static bool Reiniciar(bool volver = false)
        {
            cuenta = 0; var o = Ocupado(); if (o != "") { Error = o + ". Cuando acabe, pulsa otra vez."; Refrescar(); return false; }
            try { Cambiazo.Lanzar(volver, App.Panel.Escondido); } catch (Exception ex) { App.Log("actualizar lanzar", ex); Error = "No se ha podido: " + Red.Explicar(ex); Refrescar(); return false; }
            App.Panel.Salir(); return true;
        }

        // ---------- la ventana ----------
        const int DW = 560, DH = 520; public static Form Ventana; static bool saliendo; static Button bSi, bNo, bWeb, bAntes; static TextBox notas; static Timer rv; static int confirma; static bool Viva => Ventana != null && !Ventana.IsDisposed;
        public static void Mostrar()
        {
            if (!Viva)
            {
                saliendo = false; var f = VentanaHerr.Nueva("Actualizar", DW, DH, Pintar, () => saliendo);
                notas = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Tema.F, ForeColor = Color.FromArgb(225, 225, 225), Font = G.Fnt("Arial", 9.5), Location = new Point(20, 176), Size = new Size(DW - 40, DH - 176 - 100), TabStop = false }; f.Controls.Add(notas);
                bSi = HBoton.Nuevo("", DW - 246, DH - 84, 230, 40, Si, 10); bNo = HBoton.Nuevo("", DW - 386, DH - 84, 130, 40, () => { if (Bajando) corta?.Cancel(); else { cuenta = 0; f.Hide(); } Refrescar(); }, 9); bWeb = HBoton.Nuevo("VER EN GITHUB", 16, DH - 84, 140, 40, () => { if (!Cambiazo.Prueba) Process.Start(new ProcessStartInfo(Web) { UseShellExecute = true }); }, 8.5);
                bAntes = HBoton.Nuevo("", DW - 246, 58, 230, 28, () => { if (confirma == 0) { confirma = App.Ahora + 5000 | 1; Refrescar(); } else Reiniciar(true); }, 8); foreach (var b in new[] { bSi, bNo, bWeb, bAntes }) f.Controls.Add(b);
                rv = new Timer { Interval = 200 }; rv.Tick += (s, e) => Tic(); rv.Start(); var r = rv; f.Disposed += (s, e) => { r.Dispose(); if (Ventana == f) Ventana = null; }; f.VisibleChanged += (s, e) => { if (!f.Visible) cuenta = 0; }; Ventana = f; VentanaHerr.Colocar(f);
            }
            if (App.Aj.ActVisto != (Ultima?.Num ?? "") && HayNueva) { App.Aj.ActVisto = Ultima.Num; App.Aj.Guardar(); }
            Refrescar(); Ventana.Show(); VentanaHerr.AlaVista(Ventana); Ventana.Activate(); if ((DateTime.Now - mirado).TotalMinutes > 10) _ = Mirar();
        }
        static void Si() { if (Lista) Reiniciar(); else if (HayNueva) _ = Bajar(); else _ = Mirar(); }
        static void Tic()
        {
            if (!Viva || !Ventana.Visible) return; if (Bajando) Ventana.Invalidate(); if (confirma != 0 && unchecked(App.Ahora - confirma) > 0) { confirma = 0; Refrescar(); }
            if (cuenta != 0) { if (unchecked(App.Ahora - cuenta) > 0) Reiniciar(); else Refrescar(); }
        }
        public static string Estado => Bajando ? "Bajando la " + Ultima.Num + "…" : Mirando ? "Mirando si hay una nueva…" : cuenta != 0 ? $"Lista. Me cierro y vuelvo en {Math.Max(1, unchecked(cuenta - App.Ahora) / 1000 + 1)}…" : Lista ? $"La {Ultima.Num} ya está bajada. Falta cerrar y volver a abrir." : HayNueva ? $"¡Hay una versión nueva, la {Ultima.Num}!" : Ultima != null ? "Tienes la última." : "";
        static void Refrescar()
        {
            if (!Viva) return; if (Ventana.InvokeRequired) { Ventana.BeginInvoke((Action)Refrescar); return; } bool nueva = HayNueva, si = !nueva || NoPuede == "";
            void T(Button b, string t, bool v) { if (b.Text != t) b.Text = t; b.Visible = v; }   // siempre: con la ventana sin enseñar, Visible dice que no aunque luego salga
            T(bSi, Lista ? "CERRAR Y ACTUALIZAR" : nueva ? $"ACTUALIZAR ({Util.Tam(Ultima.Tam)})" : "MIRAR OTRA VEZ", si && !Bajando && !Mirando); T(bNo, Bajando ? "CANCELAR" : "LUEGO", Bajando || nueva); var an = Bajando ? "" : Cambiazo.LaDeAntes; T(bAntes, confirma != 0 ? "¿SEGURO? PULSA OTRA VEZ" : "VOLVER A LA " + an, an != "");
            var n = Ultima == null ? "" : ((nueva ? "" : "LO QUE TRAJO LA " + Ultima.Num + "\n\n") + Ultima.Notas).Replace("\n", "\r\n"); if (notas.Text != n) { notas.Text = n; notas.Select(0, 0); } notas.BackColor = Tema.F; notas.Visible = n != ""; Ventana.Invalidate();
        }
        static void Pintar(Graphics g)
        {
            using (var fo = new SolidBrush(Color.FromArgb(215, Tema.F))) using (var f1 = G.FntP("Arial", 13, FontStyle.Bold)) using (var f = G.FntP("Arial", 9.5)) using (var fg = G.FntP("Arial", 8.5)) using (var bl = new SolidBrush(Color.White)) using (var gr = new SolidBrush(VentanaHerr.Gris)) using (var am = new SolidBrush(Color.FromArgb(255, 200, 90))) using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            {
                g.FillRectangle(fo, 10, 52, DW - 20, 112); g.FillRectangle(fo, 10, 170, DW - 20, DH - 264); g.DrawString("Tienes la " + EstaVersion.Num, f, gr, 18, 64); g.DrawString(Estado, f1, bl, new RectangleF(17, 90, DW - 34, 24), sf);
                if (Bajando) { using (var a = new SolidBrush(Tema.TC(60))) using (var b = new SolidBrush(Tema.TC(255))) { g.FillRectangle(a, 20, 122, DW - 40, 10); g.FillRectangle(b, 20, 122, (float)((DW - 40) * Math.Min(1, pct)), 10); } g.DrawString(detalle + "  ·  puedes seguir usando c00lgui", fg, gr, 18, 140); }
                else { var m = HayNueva && NoPuede != "" ? NoPuede : Error; g.DrawString(m != "" ? m : HayNueva ? "Me cierro, me cambio y vuelvo a abrirme. Guardo la de ahora por si la nueva falla." : "", f, m != "" ? am : gr, new RectangleF(18, 120, DW - 36, 38), sf); }
                g.FillRectangle(fo, 10, DH - 34, DW - 20, 24); g.DrawString("No toco tus ajustes, tus botones, tu vault de skins, la IA ni lo que hayas bajado.", fg, gr, new RectangleF(16, DH - 29, DW - 32, 16), sf);
            }
        }
        public static void CerrarTodo() { reloj?.Stop(); try { corta?.Cancel(); } catch (ObjectDisposedException) { } if (Viva) { saliendo = true; try { Ventana.Close(); Ventana.Dispose(); } catch { } } Ventana = null; }
    }
}
