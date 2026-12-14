// =====================================================================
//  DISCUSIONES CON UN INVITADO (Iniciar-Discusion, Paso-Discusion, Fin-Discusion, Abrir-Invitado, Pintar-Invitado,
//  Colocar-Invitado, Efectos-Linea, Encajar-Invitado y Cerrar-Invitado de c00lgui).
//  - Clic derecho en el personaje / el bocadillo (o a veces solo, desde el idle): otra skin asoma en una ventanita pegada al panel
//    y las dos se dicen una charla de dialogos\_charlas.json (App.Charlas).
//  - La ventanita viaja pegada al panel (al arrastrarlo) y se pinta con el estilo de la skin invitada (tabla de PintarInv).
//  - Respeta App.Aj.Invitados, App.Aj.Sonido y el modo seguro (Epilepsia: sin destellos ni temblores).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Exe
{
    /// La ventanita del invitado: sin bordes y sin robar el foco al panel.
    public class VentanaInvitado : Form
    {
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000; return cp; } }   // WS_EX_NOACTIVATE

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr despuesDe, int x, int y, int w, int alto, uint flags);

        /// la ventanita va justo encima del panel y DEBAJO de todo lo demás (herramientas, Ajustes, otros programas):
        /// al aparecer, Windows la ponía encima de todo y tapaba el taller, el descargador...
        public void PonerJustoEncimaDe(Form panel)
        {
            try
            {
                var encima = GetWindow(panel.Handle, 3);   // GW_HWNDPREV: la ventana que está justo encima del panel
                if (encima == Handle) return;              // ya está en su sitio
                // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE; encima == 0 → HWND_TOP (el panel estaba arriba del todo)
                SetWindowPos(Handle, encima, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
            catch { }
        }
    }

    public partial class VentanaPanel
    {
        // ---- estado ($script:dLineas, $script:inv...) ----
        List<string[]> dLineas, dUltima; int dIdx, dFin = Environment.TickCount - 100000;
        Image dImg;
        Timer dTimer, invTimer, invShkTimer, invHumoTimer;
        bool dAzar;
        public VentanaInvitado Inv;                // $script:inv (null si no hay ventanita)
        public string InvNombre;                   // skin del invitado
        Skin invSkin; PictureBox invPb; Label invLbl;
        string invTexto = ""; int invPos, invFx, invAnim, invLado = 1, invEst, invShkT; bool invSale; Point invShkBase;
        float invTamBase; Bitmap invRuido; Font invFontCambiada;
        Control humoDe; bool disEnganchado;
        Estilo tetoVoz;

        void DiscIniciarTimers()
        {
            if (dTimer != null) return;
            dTimer = new Timer(); dTimer.Tick += (s, e) => Seguro(() => { Sonidos.Azar = dAzar; try { PasoDiscusion(); } finally { Sonidos.Azar = false; } });
            invTimer = new Timer { Interval = 30 }; invTimer.Tick += (s, e) => Seguro(InvTick);
            invShkTimer = new Timer { Interval = 30 }; invShkTimer.Tick += (s, e) => Seguro(InvShkTick);
            invHumoTimer = new Timer { Interval = 1600 }; invHumoTimer.Tick += (s, e) => Seguro(HumoFin);
            if (!disEnganchado)
            {
                disEnganchado = true;
                // el invitado viaja pegado al panel cuando se arrastra (no cuando el panel tiembla solo)
                Move += (s, e) => { if (Inv != null && (Control.MouseButtons & System.Windows.Forms.MouseButtons.Left) != 0) ColocarInvitado(); };
            }
        }

        // ================= Iniciar-Discusion =================
        public void IniciarDiscusion()
        {
            if (!App.Aj.Invitados) return;
            if (Discutiendo || Ocupado || WindowState == FormWindowState.Minimized) return;
            // la ventanita de la anterior todavía se está yendo, o acaba de terminar
            if (Inv != null || Environment.TickCount - dFin < 2500) return;
            if (TextoBloqueado) return;
            DiscIniciarTimers();
            string yo = SkinNombre;
            // las skins archivadas no tienen charlas: ni cuando están puestas ni como invitadas
            if (App.Archivadas.Contains(yo)) return;
            var cands = App.Charlas.Where(c => c.Any(l => l[0] == yo) && !c.Any(l => App.Archivadas.Contains(l[0])) && c.Where(l => l[0] != yo).All(l => App.Skins.ContainsKey(l[0]))).ToList();
            if (cands.Count == 0) { if (!Ocupado) Decir(OpinionAzar(), "abiertos"); return; }
            // no repetir la misma conversación dos veces seguidas
            if (cands.Count > 1) cands = cands.Where(c => !ReferenceEquals(c, dUltima)).ToList();
            dLineas = cands[App.Rnd.Next(cands.Count)]; dUltima = dLineas;
            var invitado = dLineas.Select(l => l[0]).First(n => n != yo);
            dImg?.Dispose(); dImg = G.Img(App.Skins[invitado].S("Gif"));
            dIdx = 0; Discutiendo = true; dAzar = Sonidos.Azar;   // si ha empezado sola (idle), sus sonidos son "aleatorios"
            AbrirInvitado(invitado);
            dTimer.Interval = 450; dTimer.Start();
        }

        // ================= Paso-Discusion =================
        void PasoDiscusion()
        {
            dTimer.Stop();
            if (!Discutiendo) return;
            if (dIdx >= dLineas.Count) { FinDiscusion(); return; }
            var l = dLineas[dIdx]; dIdx++;
            string quien = l[0], txt = l[1];
            if (quien != SkinNombre)
            {
                // habla el invitado, en su ventanita
                invTexto = txt; invPos = 0; EncajarInvitado(txt);
                switch (Sk.Estilo)
                {
                    case "lobo": Es.AlDecir("", "serio"); break;                                       // Ag-Cara 'molesta'
                    case "culto": if (App.Rnd.Next(2) == 0 && ActorIds.Count >= 2) ActorPose(ActorIds[1], "risa", 1600); break;   // Cara2
                    case "pizza": if (App.Rnd.Next(2) == 0) Es.Cara(App.Azar(new[] { "piensa", "chulo", "sudor" }), 1800); break;
                    case "mew": case "mlg": case "tele": case "oeste": if (App.Rnd.Next(2) == 0) Es.Cara("clic", 1600); break;
                }
            }
            else
            {
                if (Sk.Estilo == "hacker") Glitch(3, "> " + txt); else DecirFijo(txt, "abiertos", 0);
            }
            EfectosLinea(quien, txt);
            dTimer.Interval = Math.Max(2400, 1500 + txt.Length * 55);
            dTimer.Start();
        }

        // ================= Fin-Discusion =================
        /// rapido = cerrar ya (cambio de skin, guía), sin animación ni opinión final
        public void FinDiscusion(bool rapido = false)
        {
            dTimer?.Stop();
            bool era = Discutiendo;
            Discutiendo = false; dFin = Environment.TickCount;
            if (rapido) { CerrarInvitado(); return; }
            if (Inv != null) { invSale = true; invTimer.Start(); }
            // a veces el anfitrión remata con su opinión del invitado
            if (era && InvNombre != null && App.Rnd.Next(2) == 0) { var o = Opinion(InvNombre); if (!string.IsNullOrEmpty(o)) Decir(o, "abiertos"); }
        }

        // ================= la ventanita del invitado =================
        void ColocarInvitado()
        {
            var f = Inv; if (f == null || f.IsDisposed) return;
            var b = Bounds; double e = 1 - Math.Pow(1 - Math.Min(1.0, invAnim / 10.0), 3);
            double off = (1 - e) * 40 * App.K;
            double x = invLado > 0 ? b.Right + 8 * App.K - off : b.Left - f.Width - 8 * App.K + off;
            f.Location = new Point((int)x, (int)(b.Top + 30 * App.K));
            f.Opacity = Math.Min(0.99, Math.Max(0.0, e));
            f.Invalidate(true);
        }

        static string SonidoLlegada(string estilo)
        {
            switch (estilo)
            {
                case "oeste": return "bang"; case "mew": return "golpe"; case "mlg": return "apuntar"; case "culto": return "balido";
                case "kaiju": return "pisoton"; case "zorro": return "yip"; case "teto": return "hi"; case "enfosi": return "ding";
                case "femta": return "golpe"; case "pop": return "ping"; case "pizza": return "nam"; case "punk": return "acorde";
                case "abismo": return "brillo"; case "historia": return "pagina"; case "ojo": return "choque"; case "tigre": return "explosion";
                case "capo": return "baston"; case "sfoth": return "espada"; case "mago": return "magia"; case "baka": return "pop";
                case "capri": return "holo"; case "todd": return "works"; case "lobo": return "pebox"; case "arana": return "siseo";
                case "clima": return "gota"; case "pintor": return "blip"; case "evil": return "medio"; case "niebla": return "brillo";
                case "knight": return "encuentro"; case "corrupta": return "tele"; case "boneyard": return "flip"; case "pressure": return "rejilla";
                case "dod": return "acecho";
                default: return null;   // gran: llega en silencio; hacker y el resto: sonido de Windows
            }
        }

        void AbrirInvitado(string nombre)
        {
            var gk = App.Skins[nombre]; invSkin = gk; InvNombre = nombre;
            var f = new VentanaInvitado
            {
                FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Text = "invitado",
                Size = new Size(220, 214), BackColor = gk.Fondo, Opacity = 0
            };
            G.DobleBuffer(f);
            invPb = null;
            if (gk.Tiene("Gif") && dImg != null)
            {
                var pf = gk.Col("PbFondo", Color.Transparent);
                var p = new PictureBox { Location = new Point(10, 36), Size = new Size(200, 108), SizeMode = PictureBoxSizeMode.Zoom, Image = dImg, BackColor = pf };
                f.Controls.Add(p); invPb = p;
            }
            var bur = gk.Tiene("BurFondo") ? gk.Col("BurFondo") : gk.Tiene("InvFondo") ? gk.Col("InvFondo") : Color.Black;
            string fb = gk.Tiene("BurFuente") ? gk.S("BurFuente") : "Consolas";
            var l = new Label
            {
                Location = new Point(10, 150), Size = new Size(200, 56), BackColor = bur,
                ForeColor = gk.Tiene("BurTexto") ? gk.Col("BurTexto") : gk.StatusColor,
                Font = G.Fnt(fb, fb == "Segoe Print" ? 7.5 : 8.5, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(3), UseMnemonic = false
            };
            if (G.EsPrivada(gk.BurFuente)) l.UseCompatibleTextRendering = true;
            f.Controls.Add(l); invLbl = l;
            f.Paint += (s, e) => { try { PintarInv(e.Graphics); } catch (Exception ex) { App.Log("PintarInvitado", ex); } };
            G.Escalar(f);
            f.Owner = this;
            var wa = Screen.FromControl(this).WorkingArea;
            invLado = Right + f.Width + 12 <= wa.Right ? 1 : -1;
            invTamBase = 0; invFontCambiada = null;
            Inv = f; invAnim = 0; invSale = false; invFx = 14; invTexto = ""; invPos = 0; invEst = 0;
            ColocarInvitado();
            f.Show();
            f.PonerJustoEncimaDe(this);   // que no tape las herramientas ni otras ventanas
            // cada invitado llega con su propio sonido
            var clave = SonidoLlegada(gk.Estilo);
            if (clave != null) Sonidos.De(nombre, clave);
            else if (gk.Estilo != "gran") Sonidos.Sistema(gk.Estilo == "hacker" ? System.Media.SystemSounds.Hand : System.Media.SystemSounds.Asterisk);
            invTimer.Start();
        }

        void InvTick()
        {
            if (App.Aj.Epilepsia) { invFx = 0; invEst = 0; }   // Sin-Destellos
            var f = Inv;
            if (f == null || f.IsDisposed) { invTimer.Stop(); return; }
            if (invSale)
            {
                invAnim--; ColocarInvitado();
                if (invAnim <= 0) CerrarInvitado();
                return;
            }
            if (invAnim < 10) { invAnim++; ColocarInvitado(); }
            if (invPos < invTexto.Length) { invPos++; invLbl.Text = invTexto.Substring(0, invPos); }
            if (invEst > 0 && invPb != null)
            {
                invEst--;
                if (invRuido == null) invRuido = StaticMiku.NuevoRuido(64, 40);
                if (invEst > 0) { StaticMiku.LlenarRuido(invRuido); invPb.Image = invRuido; invPb.Invalidate(); } else invPb.Image = dImg;
            }
            if (invFx > 0) { invFx--; f.Invalidate(); }
        }

        void CerrarInvitado()
        {
            invTimer?.Stop(); invShkTimer?.Stop();
            var f = Inv;
            if (f != null && !f.IsDisposed) { if (invPb != null) invPb.Image = null; f.Close(); f.Dispose(); }
            Inv = null; invPb = null; invLbl = null; invSkin = null;
            if (invFontCambiada != null) { invFontCambiada.Dispose(); invFontCambiada = null; }
            dImg?.Dispose(); dImg = null;
            invRuido?.Dispose(); invRuido = null;
        }

        // la frase del invitado siempre cabe: si es larga, la letra se hace un poco más pequeña
        void EncajarInvitado(string txt)
        {
            var l = invLbl; if (l == null) return;
            if (invTamBase <= 0) invTamBase = l.Font.Size;
            var fam = l.Font.FontFamily; var st = l.Font.Style; float tam = invTamBase;
            Font fn = null;
            while (true)
            {
                fn?.Dispose();
                fn = new Font(fam, tam, st, GraphicsUnit.Pixel);
                if (tam <= 6) break;
                int h = TextRenderer.MeasureText(txt, fn, new Size(l.ClientSize.Width - l.Padding.Horizontal, 100000), TextFormatFlags.WordBreak).Height;
                if (h <= l.ClientSize.Height - l.Padding.Vertical) break;
                tam -= 1;
            }
            var vieja = invFontCambiada; l.Font = fn; invFontCambiada = fn; vieja?.Dispose();
        }

        // ================= temblor y humo de la ventanita =================
        void SacudirInv(int ticks)
        {
            var f = Inv;
            if (App.Aj.Epilepsia || f == null || f.IsDisposed || Glitching) return;
            if (invShkTimer.Enabled) { invShkT = Math.Max(invShkT, ticks); return; }
            invShkBase = f.Location; invShkT = ticks; invShkTimer.Start();
        }
        void InvShkTick()
        {
            var f = Inv;
            if (f == null || f.IsDisposed) { invShkTimer.Stop(); return; }
            invShkT--;
            if (invShkT <= 0) { invShkTimer.Stop(); ColocarInvitado(); return; }
            int a = (int)(4 * App.K);
            f.Location = new Point(invShkBase.X + App.Rnd.Next(-a, a + 1), invShkBase.Y + App.Rnd.Next(-a, a + 1));
        }
        void SacudirDe(bool inv, int ticks) { if (inv) SacudirInv(ticks); else Sacudidor.Sacudir(ticks); }
        void Humo(bool inv)
        {
            Control f = inv ? (Control)Inv : this; if (f == null) return;
            ((Form)f).Opacity = 0.3; humoDe = f; invHumoTimer.Stop(); invHumoTimer.Start();
        }
        void HumoFin()
        {
            invHumoTimer.Stop();
            if (humoDe is Form f && !f.IsDisposed) { f.Opacity = f == this ? OpacidadBase : 0.99; f.Invalidate(true); }
        }

        // ================= Efectos-Linea: sonidos y sacudidas según lo que se dice =================
        static bool M(string t, string patron) => Regex.IsMatch(t, patron, RegexOptions.IgnoreCase);
        void EfectosLinea(string quien, string txt)
        {
            if (quien == "Nanachi" && M(txt, "Nnaa")) Sonidos.De("Nanachi", "brillo");
            if (M(txt, "[Ee]stofado")) Sonidos.De("Nanachi", "burbujas");
            if (quien == "Velvet" && M(txt, "[Tt]elaraña|[Ee]scupe")) Sonidos.De("Velvet", "escupe");
            if (quien == "Malkuth")
            {
                if (M(txt, "aiiire|suéltalo|[Rr]espira")) Sonidos.De("Malkuth", "respira");
                else if (M(txt, "[Uu]oh")) Sonidos.De("Malkuth", "tropiezo");
                else if (M(txt, "[Ll]ibro")) Sonidos.De("Malkuth", "pagina");
            }
            if (M(txt, "STALL")) Sonidos.De("Evil Scary", "stall");
            else if (M(txt, "EVIL AND SCARY")) Sonidos.De("Evil Scary", "susto");
            if (M(txt, "FSSS|niebla rosa")) Sonidos.De("Soft Fuzzy Man", "puff");
            if (M(txt, "RUGE|ROAAA")) Sonidos.De("Roaring Knight", "rugido"); else if (M(txt, "Black Knife")) Sonidos.De("Roaring Knight", "tajo");
            bool esInv = quien != SkinNombre;
            if (M(txt, "BANG")) { Sonidos.De("Zodiac", "bang"); Sacudidor.Sacudir(10); SacudirInv(10); if (esInv) invFx = 8; }
            else if (M(txt, "Smokebomb")) { Sonidos.De("Mikaela", "humo"); Humo(esInv); }
            else if (M(txt, "DON'T TOUCH|NO TOQUES|motosierra")) { Sonidos.De("Kevin", M(txt, "motosierra") ? "grito" : "grr"); SacudirDe(esInv, 9); }
            else if (quien == "Kevin" && M(txt, "ÑAM")) Sonidos.De("Kevin", "nam");
            else if (M(txt, "KABOOM|EXPLOTA|explota")) { Sonidos.De("Kennyoung", "kaboom"); Sacudidor.Sacudir(12); SacudirInv(12); }
            else if (M(txt, "ENCORE|público")) Sonidos.De("Kennyoung", "publico");
            else if (M(txt, "Rasguea|acorde|guitarra")) Sonidos.De("Kennyoung", "acorde");
            else if (M(txt, "ÑAM|CHOMP|[Ee]ructa|[Tt]raga")) { Sonidos.De("Guillotina", "comer"); SacudirDe(esInv, 6); }
            else if (M(txt, "Bzz")) { if (esInv) invEst = 12; else CorteSenalPanel(8); }
            else if (M(txt, "GRRRRRAAAARRRGH|AAARGH")) { Sonidos.De("Pyrophina y Zaratana", "pruge"); Sacudidor.Sacudir(8); SacudirInv(8); }
            else if (M(txt, "GRRRR, GRRRRR|Grrrr, burp")) { Sonidos.De("Pyrophina y Zaratana", "zruge"); SacudirDe(esInv, 6); }
            else if (M(txt, "AAAAAAAAH|GRITA")) { Sonidos.De("Cordero y Cabra", "grito"); SacudirDe(esInv, 8); }
            else if (M(txt, "Beee")) Sonidos.De("Cordero y Cabra", "balido");
            else if (M(txt, "NO TE MUEVAS|GRRGH|FURIOSA|denegada")) SacudirDe(esInv, 8);
            if (quien == "Averi" && App.Rnd.Next(2) == 0) Sonidos.De("Averi", "yip");
            if (quien == "Kasane Teto" && esInv) { if (tetoVoz == null) tetoVoz = Estilo.Crear("teto"); tetoVoz.AlDecir(txt, null); }   // Voz-Teto (si es el anfitrión, ya lo hace su AlDecir)
            if (quien == "Pursuer")
            {
                if (M(txt, "CARNE|AÚLLA")) { Sonidos.De("Pursuer", "aullido"); SacudirDe(esInv, 10); }
                else if (M(txt, "te veo|Desaparece")) Sonidos.De("Pursuer", "acecho");
            }
            if (quien == "Mikaela" && M(txt, "mira")) Sonidos.De("Mikaela", "apuntar");
            if (quien == "Guillotina" && M(txt, "boca")) Sonidos.De("Guillotina", "golpe");
            if (quien == "Static Miku" && esInv) invFx = 6;
            if (quien == "c00lgui" && esInv) invFx = 8;
            // Kevin en su Paint pone cara según lo que dice
            if (quien == "Kevin" && !esInv)
            {
                if (M(txt, "motosierra")) ActorPose("V", "motosierra", 1800);
                else if (M(txt, "MUERDO|BITE|muerde")) ActorPose("V", "muerde", 2400);
                else if (M(txt, "DON'T TOUCH|NO TOQUES|cuchillo")) ActorPose("V", "arma", 2200);
                else if (M(txt, "mermelada|jelly")) ActorPose("V", "mermelada", 2400);
                else if (M(txt, "queso azul|huele")) ActorPose("V", "sudor", 2200);
                else if (M(txt, "baila|canta|♪")) ActorPose("V", "baile", 3000);
            }
        }
        // Corte-Senal de la tele de Static Miku (método privado de su estilo: se llama por reflexión)
        void CorteSenalPanel(int ticks)
        {
            if (Sk.Estilo != "tele") return;
            try { Es.GetType().GetMethod("CorteSenal", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(Es, new object[] { ticks }); } catch (Exception ex) { App.Log("CorteSenal", ex); }
        }

        // ================= Pintar-Invitado =================
        static SolidBrush Br(Color c) => new SolidBrush(c);
        static void Rel(Graphics g, Color c, float x, float y, float w, float h) { using (var b = Br(c)) g.FillRectangle(b, x, y, w, h); }
        static void Elp(Graphics g, Color c, float x, float y, float w, float h) { using (var b = Br(c)) g.FillEllipse(b, x, y, w, h); }
        static void Lin(Graphics g, Color c, float grosor, float x1, float y1, float x2, float y2) { using (var p = new Pen(c, grosor)) g.DrawLine(p, x1, y1, x2, y2); }
        static void Degr(Graphics g, int W, int H, Color c1, Color c2)
        {
            var r = new Rectangle(0, 30, W, H - 30);
            using (var br = new LinearGradientBrush(r, c1, c2, 90f)) g.FillRectangle(br, r);
        }
        static Color Alfa(int a, int r, int gg, int b) => Color.FromArgb(Math.Max(0, Math.Min(255, a)), r, gg, b);
        static void HitInv(Graphics g, float x, float y, float s)
        {
            using (var negro = new Pen(Color.Black, 5)) using (var blanco = new Pen(Color.White, 2.5f))
                foreach (var pen in new[] { negro, blanco })
                {
                    g.DrawLine(pen, x - s, y - s, x - s * 0.35f, y - s * 0.35f); g.DrawLine(pen, x + s, y - s, x + s * 0.35f, y - s * 0.35f);
                    g.DrawLine(pen, x - s, y + s, x - s * 0.35f, y + s * 0.35f); g.DrawLine(pen, x + s, y + s, x + s * 0.35f, y + s * 0.35f);
                }
        }
        static void CorazonInv(Graphics g, float x, float y, float s, int alfa)
        {
            using (var p = new GraphicsPath())
            {
                p.AddBezier(x, y + s * 0.3f, x, y - s * 0.3f, x - s * 1.1f, y - s * 0.3f, x - s * 1.1f, y + s * 0.35f);
                p.AddBezier(x - s * 1.1f, y + s * 0.35f, x - s * 1.1f, y + s * 0.8f, x - s * 0.3f, y + s * 1.0f, x, y + s * 1.35f);
                p.AddBezier(x, y + s * 1.35f, x + s * 0.3f, y + s * 1.0f, x + s * 1.1f, y + s * 0.8f, x + s * 1.1f, y + s * 0.35f);
                p.AddBezier(x + s * 1.1f, y + s * 0.35f, x + s * 1.1f, y - s * 0.3f, x, y - s * 0.3f, x, y + s * 0.3f);
                using (var b = Br(Alfa(alfa, 240, 80, 110))) g.FillPath(b, p);
                using (var pen = new Pen(Alfa(alfa, 120, 30, 50), 1.5f)) g.DrawPath(pen, p);
            }
        }
        static void TrozoInv(Graphics g, float x, float y, float s, float ang)
        {
            var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(ang); g.ScaleTransform(s / 20f, s / 20f);
            var pts = new[] { new PointF(0, 12), new PointF(-10, -9), new PointF(10, -9) };
            using (var b = Br(G.C(255, 206, 84))) g.FillPolygon(b, pts);
            using (var p = new Pen(G.C(120, 60, 20), 1.2f)) g.DrawPolygon(p, pts);
            Rel(g, G.C(210, 140, 60), -11, -12, 22, 5);
            using (var p = new Pen(G.C(120, 60, 20), 1.2f)) g.DrawRectangle(p, -11, -12, 22, 5);
            foreach (var q in new[] { new[] { -4, -3 }, new[] { 3, -2 }, new[] { 0, 4 } }) Elp(g, G.C(210, 40, 40), q[0] - 2.2f, q[1] - 2.2f, 4.4f, 4.4f);
            g.Restore(st);
        }
        // Vv-Red: tela de araña
        static void RedInv(Graphics g, float cx, float cy, float radio, Color col, int n, double a1, double a2, int anillos)
        {
            using (var pen = new Pen(col, 1.1f))
            {
                var pts = new List<double[]>();
                for (int i = 0; i < n; i++)
                {
                    double an = (a1 + (a2 - a1) * i / (n - 1)) * Math.PI / 180;
                    pts.Add(new[] { Math.Cos(an), Math.Sin(an) });
                    g.DrawLine(pen, cx, cy, (float)(cx + Math.Cos(an) * radio), (float)(cy + Math.Sin(an) * radio));
                }
                for (int r = 1; r <= anillos; r++)
                {
                    double f = r / (anillos + 0.4);
                    for (int i = 0; i < n - 1; i++)
                    {
                        var p1 = pts[i]; var p2 = pts[i + 1]; double cmb = f * (0.92 + 0.08 * ((i + r) % 2));
                        g.DrawLine(pen, (float)(cx + p1[0] * radio * f), (float)(cy + p1[1] * radio * f), (float)(cx + p2[0] * radio * cmb), (float)(cy + p2[1] * radio * cmb));
                    }
                }
            }
        }

        void PintarInv(Graphics g)
        {
            g.ScaleTransform(App.K, App.K); g.SmoothingMode = SmoothingMode.AntiAlias;
            var gk = invSkin; const int W = 220, H = 214; int fx = invFx;
            if (gk == null) return;
            g.Clear(gk.Fondo);
            // fondo y cabecera con el estilo del invitado
            Color? cab = gk.Fondo; var C = (Func<int, int, int, Color>)G.C;
            switch (gk.Estilo)
            {
                case "hacker": { using (var p = new Pen(C(30, 0, 0), 1)) for (int y = 30; y < H; y += 4) g.DrawLine(p, 0, y, W, y); cab = C(0, 0, 0); break; }
                case "web": { using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, 31), gk.Col("Barra1"), gk.Col("Barra2"), 90f)) g.FillRectangle(br, 0, 0, W, 31); cab = null; break; }
                case "tele": { for (int y = 36; y < H; y += 18) for (int x = 4; x < W; x += 18) Elp(g, C(255, 95, 70), x, y, 5, 5); cab = C(58, 44, 190); break; }
                case "mew": { for (int x = 0; x < W; x += 20) Rel(g, C(62, 44, 52), x, 30, 10, H); cab = C(28, 21, 24); break; }
                case "lobo": { Degr(g, W, H, C(24, 32, 42), C(8, 10, 14)); using (var tl = new Pen(Alfa(60, 80, 210, 200), 1)) for (int y = 40; y < H; y += 8) g.DrawLine(tl, 0, y, W, y); cab = C(14, 18, 24); break; }
                case "mlg": { using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), C(57, 72, 191), C(229, 45, 45), 35f)) g.FillRectangle(br, 0, 0, W, H); cab = C(14, 14, 28); break; }
                case "oeste": Degr(g, W, H, C(238, 128, 62), C(250, 214, 150)); cab = C(90, 52, 28); break;
                case "gunsaw": { using (var p = new Pen(Color.FromArgb(16, 255, 255, 255), 1)) for (int y = 0; y < H; y += 3) g.DrawLine(p, 0, y, W, y); cab = C(18, 9, 22); break; }
                case "culto": { using (var p = new Pen(C(110, 24, 34), 2)) { g.DrawEllipse(p, 40, 30, 140, 140); g.DrawEllipse(p, 50, 40, 120, 120); } cab = C(14, 8, 10); break; }
                case "kaiju": Degr(g, W, H, C(40, 18, 60), C(220, 96, 52)); cab = C(12, 8, 10); break;
                case "pressure": { using (var p = new Pen(C(30, 60, 66), 1)) for (int y = 34; y < H; y += 6) g.DrawLine(p, 0, y, W, y); cab = C(8, 10, 14); break; }
                case "dod": Degr(g, W, H, C(4, 16, 10), C(10, 40, 26)); cab = C(4, 8, 6); break;
                case "zorro": { for (int y = 40; y < H; y += 18) for (double x = ((y / 18.0) % 2) * 9 + 4; x < W; x += 18) Elp(g, C(250, 222, 190), (float)x, y, 5, 5); cab = C(230, 128, 56); break; }
                case "femta":
                    {
                        var rn = new Random(5);
                        for (int i = 0; i < 30; i++) { int a = rn.Next(30, 90); int y = rn.Next(30, H); int h = rn.Next(1, 3); Rel(g, Alfa(a, 230, 20, 40), 0, y, W, h); }
                        cab = C(0, 0, 0); break;
                    }
                case "pop": { Degr(g, W, H, C(40, 14, 80), C(150, 40, 120)); using (var p = new Pen(Alfa(30, 0, 0, 0), 1)) for (int y = 30; y < H; y += 3) g.DrawLine(p, 0, y, W, y); cab = C(40, 12, 70); break; }
                case "gran":
                    {
                        using (var rosa = Br(Alfa(60, 255, 70, 170)))
                            for (int x = -H; x < W; x += 30) g.FillPolygon(rosa, new[] { new PointF(x, H), new PointF(x + 12, H), new PointF(x + 12 + H, 30), new PointF(x + H, 30) });
                        cab = C(0, 0, 0); break;
                    }
                case "evil": Rel(g, C(30, 6, 10), 0, 30, W, H - 30); cab = C(0, 0, 0); break;
                case "knight":
                    {
                        Rel(g, Color.Black, 0, 30, W, H - 30);
                        using (var pg = new Pen(C(52, 18, 82), 1)) { for (int x = 0; x < W; x += 24) g.DrawLine(pg, x, 30, x, H); for (int y = 30; y < H; y += 24) g.DrawLine(pg, 0, y, W, y); }
                        cab = C(0, 0, 0); break;
                    }
                case "boneyard":
                    {
                        Degr(g, W, H, C(70, 78, 92), C(30, 32, 38));
                        foreach (var q in new[] { new[] { 14, 150, 26, 50 }, new[] { 176, 160, 30, 40 } }) Rel(g, Alfa(70, 0, 0, 0), q[0], q[1], q[2], q[3]);
                        cab = C(22, 23, 28); break;
                    }
                case "corrupta": Degr(g, W, H, C(90, 20, 60), C(20, 6, 20)); cab = C(10, 4, 10); break;
                case "niebla": Degr(g, W, H, C(74, 28, 124), C(30, 10, 56)); cab = C(90, 30, 140); break;
                case "abismo": Degr(g, W, H, C(40, 70, 44), C(18, 34, 22)); cab = C(78, 56, 40); break;
                case "pintor": Degr(g, W, H, C(212, 212, 212), C(170, 170, 170)); cab = C(0, 0, 128); break;
                case "clima": Degr(g, W, H, C(106, 122, 168), C(70, 84, 128)); cab = C(38, 48, 92); break;
                case "arana": Degr(g, W, H, C(40, 14, 34), C(10, 4, 8)); RedInv(g, W / 2f, 32, 150, Alfa(60, 230, 225, 235), 9, 10, 170, 5); cab = C(10, 4, 8); break;
                case "historia": { Degr(g, W, H, C(120, 86, 40), C(46, 32, 16)); for (int x = 6; x < W; x += 22) Rel(g, Alfa(50, 0, 0, 0), x, 34, 14, 108); cab = C(72, 50, 22); break; }
                case "baka": Degr(g, W, H, C(255, 230, 240), C(220, 245, 245)); cab = C(230, 70, 110); break;
                case "capri":
                    {
                        Degr(g, W, H, C(30, 8, 26), C(8, 6, 12));
                        using (var pg = new Pen(Alfa(70, 255, 30, 110), 1)) for (int x = 0; x < W; x += 20) g.DrawLine(pg, x, H - 40, W / 2f + (x - W / 2f) * 2, H);
                        cab = C(6, 4, 10); break;
                    }
                case "todd": Degr(g, W, H, C(110, 20, 20), C(24, 8, 8)); cab = C(16, 12, 12); break;
                case "mago": Degr(g, W, H, C(120, 10, 16), C(30, 6, 8)); cab = C(10, 10, 12); break;
                case "sfoth": Degr(g, W, H, C(60, 120, 200), C(20, 40, 80)); cab = C(10, 40, 90); break;
                case "capo": case "tigre": case "ojo": Degr(g, W, H, C(74, 18, 24), C(20, 6, 8)); cab = C(26, 6, 8); break;
                case "enfosi": Degr(g, W, H, C(120, 180, 240), C(200, 230, 255)); cab = C(252, 200, 55); break;
                case "teto": { using (var ray = new Pen(C(252, 232, 236), 8)) for (int x = -H; x < W; x += 26) g.DrawLine(ray, x, 32, x + H, H + 32); cab = C(214, 40, 64); break; }
                case "pizza": { for (int x = 0; x < W; x += 28) Rel(g, Alfa(90, 220, 40, 40), x, 30, 14, H); for (int y = 30; y < H; y += 28) Rel(g, Alfa(90, 220, 40, 40), 0, y, W, 14); cab = C(70, 200, 40); break; }
                case "punk": Degr(g, W, H, C(252, 206, 160), C(244, 150, 110)); cab = C(96, 74, 68); break;
            }
            if (cab.HasValue) Rel(g, cab.Value, 0, 0, W, 30);
            var acento = gk.Tiene("Acento") ? gk.Col("Acento") : gk.Borde;
            Rel(g, acento, 0, 30, W, 2);
            string nom = !string.IsNullOrEmpty(gk.Titulo) ? gk.Titulo : InvNombre;
            var est = gk.FuenteTitulo == "Impact" ? FontStyle.Regular : FontStyle.Bold;
            using (var f = G.FntP(gk.FuenteTitulo, 12, est)) using (var b = Br(gk.TituloColor)) g.DrawString(nom, f, b, 8, 4);
            using (var f = G.FntP("Consolas", 7, FontStyle.Bold)) using (var b = Br(Color.FromArgb(170, 200, 200, 200))) g.DrawString("INVITADO", f, b, W - 62, 10);
            if (invPb == null)
            {
                // c00lgui no tiene retrato: su nombre glitcheado
                int dx = fx > 0 ? App.Rnd.Next(-6, 7) : 0;
                using (var f = G.FntP("Arial Black", 26)) { using (var b = Br(C(90, 0, 0))) g.DrawString("c00lgui", f, b, 24 + dx + 3, 66); g.DrawString("c00lgui", f, Brushes.Red, 24 + dx, 63); }
            }
            // efecto de entrada de cada invitado
            if (fx > 0)
            {
                int a255 = Math.Min(255, fx * 18);
                switch (gk.Estilo)
                {
                    case "hacker": for (int i = 0; i < 4; i++) { var col = new[] { C(255, 0, 0), C(255, 255, 255), C(0, 255, 255) }[App.Rnd.Next(3)]; Rel(g, col, App.Rnd.Next(-40, W), App.Rnd.Next(0, H), App.Rnd.Next(40, 200), App.Rnd.Next(1, 5)); } break;
                    case "tele": Rel(g, Color.White, 0, (int)(H / 2.0 - fx * 6), W, (int)(fx * 12)); break;
                    case "mlg": HitInv(g, W / 2f, 90, Math.Max(10, fx * 3)); Rel(g, Alfa(a255, 255, 255, 255), 0, 0, W, H); break;
                    case "oeste": Elp(g, C(140, 110, 70), W - 52, 52, 22, 22); Elp(g, Color.Black, W - 46, 58, 10, 10); break;
                    case "gunsaw": Rel(g, Alfa(90, 255, 255, 255), 0, (14 - fx) * 16, W, 10); break;
                    case "mew": using (var z = new Pen(C(200, 40, 35), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) for (int i = 0; i < 3; i++) g.DrawLine(z, 40 + i * 40, 40, 90 + i * 40, 150); break;
                    case "web": Rel(g, C(40, 130, 200), 0, 32, (int)(W * (14 - fx) / 14.0), 4); break;
                    case "lobo": if (fx % 4 < 2) using (var am = new Pen(C(255, 170, 40), 3)) g.DrawRectangle(am, 6, 34, W - 12, 112); break;
                    case "culto": Elp(g, Alfa(a255, 200, 20, 30), W / 2f - 30, 90 - fx * 2, 60, fx * 4); break;
                    case "kaiju": Rel(g, Alfa(Math.Min(255, fx * 16), 255, 160, 40), 0, 0, W, H); break;
                    case "pressure": Rel(g, Alfa(Math.Min(255, fx * 16), 70, 190, 200), 0, 0, W, H); break;
                    case "dod": Rel(g, Alfa(Math.Min(255, fx * 16), 200, 0, 0), 0, 0, W, H); break;
                    case "zorro": for (int i = 0; i < 3; i++) CorazonInv(g, 50 + i * 60, 150 - (14 - fx) * 8, 10, a255); break;
                    case "femta": for (int i = 0; i < 4; i++) { var col = new[] { C(230, 20, 40), C(255, 255, 255), C(40, 230, 255) }[App.Rnd.Next(3)]; Rel(g, col, App.Rnd.Next(-40, W), App.Rnd.Next(0, H), App.Rnd.Next(40, 200), App.Rnd.Next(2, 6)); } break;
                    case "pop": Rel(g, Alfa(Math.Min(200, fx * 14), 90, 230, 250), 0, (int)((14 - fx) * 15), W, 10); break;
                    case "gran": Rel(g, Alfa(Math.Min(200, fx * 14), 32, 208, 44), 0, 0, W, H); break;
                    case "evil": Rel(g, Alfa(Math.Min(200, fx * 14), 150, 0, 10), 0, 0, W, H); break;
                    case "knight": Rel(g, Alfa(Math.Min(170, fx * 12), 200, 0, 20), 0, 0, W, H); break;
                    case "boneyard": Rel(g, Alfa(Math.Min(160, fx * 11), 226, 128, 146), (int)(W - (14 - fx) * 18), 0, W, H); break;
                    case "corrupta":
                        {
                            var rn = new Random(fx);
                            for (int i = 0; i < 6; i++) { var col = new[] { C(255, 40, 80), C(90, 230, 255), C(255, 230, 60) }[rn.Next(3)]; int x = rn.Next(0, W), y = rn.Next(30, H), w = rn.Next(10, 40), h = rn.Next(4, 10); Rel(g, col, x, y, w, h); }
                            break;
                        }
                    case "niebla": Rel(g, Alfa(Math.Min(180, fx * 12), 255, 186, 244), 0, 0, W, H); break;
                    case "abismo": using (var p = new Pen(Alfa(Math.Min(220, fx * 16), 210, 255, 220), 2)) for (int i = 0; i < 6; i++) { int xx = 20 + i * 36; g.DrawLine(p, xx, H - (14 - fx) * 14, xx + 6, H - (14 - fx) * 14 - 40); } break;
                    case "pintor": using (var pl = new Pen(Alfa(Math.Min(160, fx * 11), 170, 120, 255), 1.4f)) for (int i = 0; i < 6; i++) { int yy = 34 + ((14 - fx) * 14 + i * 31) % 150; g.DrawLine(pl, 0, yy, W, yy); } break;
                    case "clima": using (var pl = new Pen(Alfa(Math.Min(200, fx * 14), 235, 240, 255), 1.2f)) for (int i = 0; i < 16; i++) { int xx = 8 + i * 15; int yy = 34 + ((14 - fx) * 12 + i * 23) % 120; g.DrawLine(pl, xx, yy, xx - 3, yy + 12); } break;
                    case "arana": RedInv(g, 0, 32, (14 - fx) * 22, Alfa(Math.Min(220, fx * 16), 240, 235, 240), 6, 0, 90, 4); break;
                    case "historia": using (var hj = Br(Alfa(Math.Min(220, fx * 16), 250, 242, 222))) for (int i = 0; i < 4; i++) g.FillRectangle(hj, 24 + i * 50, 34 + (14 - fx) * 11 + (i % 2) * 16, 14, 18); break;
                    case "baka": G.TextoContorno(g, "BAKA!", "Arial Black", 26, 40, 140 - (14 - fx) * 6, C(230, 70, 110), 5, a255); break;
                    case "capri":
                        {
                            var rn = new Random(fx);
                            for (int i = 0; i < 7; i++) Rel(g, Alfa(Math.Min(200, fx * 14), i % 2 == 0 ? 255 : 40, i % 2 == 0 ? 30 : 240, i % 2 == 0 ? 110 : 140), 0, rn.Next(30, H), W, rn.Next(2, 6));
                            break;
                        }
                    case "todd": G.TextoContorno(g, "IT JUST WORKS", "Arial Black", 16, 14, 140 - (14 - fx) * 6, C(245, 245, 245), 4, a255); break;
                    case "mago": for (int i = 0; i < 6; i++) G.TextoContorno(g, "✦", "Segoe UI Symbol", 14, 30 + i * 40, 150 - (14 - fx) * 8 + (i % 2) * 20, C(255, 230, 140), 2, a255); break;
                    case "sfoth": using (var pt = new Pen(Alfa(Math.Min(220, fx * 16), 220, 230, 255), 6)) g.DrawArc(pt, 20, 40, W - 40, H - 60, 220, (14 - fx) * 8); break;
                    case "capo": using (var pt = new Pen(Alfa(Math.Min(220, fx * 16), 240, 170, 70), 3)) g.DrawRectangle(pt, 12, 40, W - 24, H - 56); break;
                    case "tigre": using (var pt = new Pen(Alfa(Math.Min(220, fx * 16), 230, 40, 30), 5)) g.DrawLine(pt, 10, 40, W - 10, H - 20); break;
                    case "ojo": using (var pt = new Pen(Alfa(Math.Min(220, fx * 16), 255, 140, 40), 5)) g.DrawArc(pt, 20, 40, W - 40, H - 60, 200, (14 - fx) * 9); break;
                    case "enfosi": Rel(g, Alfa(Math.Min(200, fx * 14), 255, 214, 60), 0, 0, W, H); break;
                    case "teto": for (int i = 0; i < 3; i++) G.TextoContorno(g, "♪", "Segoe UI Symbol", 20, 40 + i * 60, 130 - (14 - fx) * 7, new[] { C(214, 40, 64), C(246, 170, 30), C(255, 255, 255) }[i], 3, a255); break;
                    case "pizza": for (int i = 0; i < 4; i++) TrozoInv(g, 30 + i * 52, 40 + (14 - fx) * 9 + (i % 2) * 14, 20, fx * 25 + i * 70); break;
                    case "punk": for (int i = 0; i < 3; i++) G.TextoContorno(g, new[] { "♪", "♫", "★" }[i], "Segoe UI Symbol", 22, 40 + i * 60, 130 - (14 - fx) * 7, new[] { C(255, 255, 255), C(255, 80, 160), C(255, 255, 255) }[i], 3, a255); break;
                }
            }
            using (var pen = new Pen(acento, 3)) g.DrawRectangle(pen, 1, 1, W - 3, H - 3);
        }
    }
}
