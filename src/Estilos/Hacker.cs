// c00lgui (Estilo 'hacker'): la skin base. Rehecha el 24/12/2026 con las maquetas que eligió el usuario:
// - detrás de los botones, la foto de c00lkidd (skins\c00lgui\cielo.jpg), QUIETA (lo pidió: que no se mueva), y encima código que se va escribiendo
// - glitch: el título, y a veces un botón, se parten en tiras que se corren y cambian letras. Mueve, no destella
// - registro de lo último que ha pasado encima del texto
// - intro: líneas de carga y debajo c00lkidd escrito con letras, de arriba a abajo, SIN el texto de la camiseta (lo pidió)
// Con epilepsia, todo quieto. El fondo es una imagen ya hecha (lienzo) y solo se repinta la letra nueva: apenas gasta.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("hacker")]
    public class Hacker : Estilo
    {
        static readonly Color Rojo = C(255, 0, 0), Oscuro = C(153, 0, 0), Claro = C(255, 102, 102);
        const int Y0 = 84, Y1 = 372;   // la zona de los botones: aquí van la foto y el código
        protected override Disposicion DispNueva => new Disposicion { Pestanas = new Rectangle(8, 55, 544, 27), Grid = new Point(10, 92), Boton = new Size(174, 62), PasoX = 183, PasoY = 70, Barra = 58 };
        public override string Consola => "root@c00lgui:~#";
        public override bool IntroEntera => true;
        public override float MargenBoton => 10;
        public override bool TextoHover => false;
        static bool Quieto => App.Aj.Epilepsia;

        // ================= fondo: la foto y el código =================
        static readonly string[] Cod = @"-- c00lgui.lua
local gui = Instance.new(""ScreenGui"")
gui.Name = ""c00lgui""
gui.Parent = game.CoreGui

local skins = cargar(""skins/"")
local tools = cargar(""herramientas/"")
print(""skins: "" .. #skins)

function pintar(boton)
    boton.BorderColor3 = Color3.new(1, 0, 0)
    boton.BackgroundTransparency = 0.5
    boton.Font = Enum.Font.Code
end

for i, t in ipairs(tools) do
    local b = Instance.new(""TextButton"")
    b.Text = t.nombre
    b.Position = UDim2.new(i % 3 / 3, 0, 0, i * 36)
    b.Parent = gui
    pintar(b)
    b.MouseButton1Click:Connect(function()
        log(""./"" .. t.nombre .. "" ... abriendo"")
        t:abrir()
    end)
end

local cielo = Instance.new(""Sky"")
cielo.SkyboxBk = ""c00lkidd""
cielo.SkyboxFt = ""c00lkidd""
cielo.Parent = game.Lighting

while gui.Parent do
    leer_pc(cpu, ram)
    if musica.sonando then
        barras:mover(musica.ritmo)
    end
    task.wait(1)
end
".Replace("\r", "").Split('\n');
        static readonly Regex Partes = new Regex(@"(--.*|""[^""]*""?|\b(?:local|function|end|for|in|do|while|if|then)\b|\d+(?:\.\d+)?)");
        const float Alto = 15.6f; const int MaxLineas = 18;
        Bitmap foto, lienzo; float kLienzo; readonly List<int> hechas = new List<int>(); int linea, letra, espera, acum; Font fCod; float ancho;

        void Preparar()
        {
            Soltar(); kLienzo = App.K; int w = P.ClientSize.Width, h = (int)Math.Ceiling((Y1 - Y0) * App.K); if (w < 50) w = (int)(K.Ancho * App.K);   // minimizado mide 0
            foto = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(foto)) using (var im = Img(@"skins\c00lgui\cielo.jpg"))
            {
                g.Clear(Color.Black); g.InterpolationMode = InterpolationMode.HighQualityBicubic; float a = 392 * App.K, x = (w - a) / 2;
                if (im != null) g.DrawImage(im, x, -26 * App.K, a, a);
                using (var b = new SolidBrush(Color.FromArgb(84, 0, 0, 0))) g.FillRectangle(b, 0, 0, w, h);
                using (var b = new SolidBrush(Color.FromArgb(46, 0, 0, 0))) for (float y = 0; y < h; y += 4 * App.K) g.FillRectangle(b, 0, y, w, App.K);   // rayas de monitor
            }
            fCod = new Font("Consolas", 12.5f * App.K, GraphicsUnit.Pixel); lienzo = new Bitmap(foto);
            using (var g = Graphics.FromImage(lienzo)) ancho = g.MeasureString(new string('x', 50), fCod, 9999, StringFormat.GenericTypographic).Width / 50;
            if (hechas.Count == 0 && linea == 0 && letra == 0) for (int i = 0; i < (Quieto ? 17 : 5); i++) { hechas.Add(linea); linea++; }
            Rehacer();
        }
        void Soltar() { foto?.Dispose(); lienzo?.Dispose(); fCod?.Dispose(); foto = lienzo = null; fCod = null; }
        static IEnumerable<(int en, string t, Color c)> Colores(string l)
        {
            int x = 0; foreach (var s in Partes.Split(l)) { if (s != "") yield return (x, s, s[0] == '"' ? C(198, 60, 60) : s.StartsWith("--") ? C(98, 24, 24) : Partes.IsMatch(s) ? C(216, 0, 0) : C(150, 14, 14)); x += s.Length; }
        }
        void Escribir(Graphics g, string l, int fila, int de, int hasta)
        {
            foreach (var (en, t, c) in Colores(l)) using (var b = new SolidBrush(c))
                for (int i = 0; i < t.Length; i++) if (en + i >= de && en + i < hasta && t[i] != ' ') g.DrawString(t[i].ToString(), fCod, b, 12 * App.K + (en + i) * ancho, (5 + fila * Alto) * App.K, StringFormat.GenericTypographic);
        }
        void Rehacer()
        {
            using (var g = Graphics.FromImage(lienzo)) { g.DrawImageUnscaled(foto, 0, 0); g.TextRenderingHint = TextRenderingHint.AntiAlias; for (int i = 0; i < hechas.Count; i++) Escribir(g, Cod[hechas[i]], i, 0, 999); Escribir(g, Cod[linea], hechas.Count, 0, letra); Cursor(g, true); }
        }
        RectangleF Celda(int col, int fila) => new RectangleF(12 * App.K + col * ancho, (5 + fila * Alto) * App.K, ancho, Alto * App.K);
        void Cursor(Graphics g, bool pon)
        {
            var r = Celda(letra, hechas.Count); if (pon) using (var b = new SolidBrush(C(200, 0, 0))) g.FillRectangle(b, r.X + 1, r.Y + App.K, r.Width - 1, r.Height - 2 * App.K);
            else { var q = Rectangle.Ceiling(r); q.Inflate(1, 0); g.DrawImage(foto, q, q, GraphicsUnit.Pixel); }
        }
        void Teclear()
        {
            if (espera > 0) { espera--; return; }
            var l = Cod[linea]; int f = hechas.Count;
            if (letra < l.Length)
            {
                int de = letra; using (var g = Graphics.FromImage(lienzo))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias; Cursor(g, false);
                    if (l.Take(letra + 1).All(c => c == ' ')) letra = l.TakeWhile(c => c == ' ').Count(); letra = Math.Min(l.Length, letra + (Rnd.Next(100) < 45 ? 2 : 1));
                    Escribir(g, l, f, Math.Max(0, de - 1), letra); Cursor(g, true);
                }
                if (Rnd.Next(100) < 3) espera = 6; var a = Celda(Math.Max(0, de - 1), f); var z = Celda(letra + 1, f); Repintar(Rectangle.Ceiling(RectangleF.Union(a, z))); return;
            }
            hechas.Add(linea); if (hechas.Count >= MaxLineas) hechas.RemoveAt(0); linea = (linea + 1) % Cod.Length; letra = 0; espera = l == "" ? 2 : 6; Rehacer(); Repintar(new Rectangle(0, 0, lienzo.Width, lienzo.Height));
        }
        // r, en el lienzo; repinta también los botones de encima
        void Repintar(Rectangle r) { r.Offset(0, (int)(Y0 * App.K)); r.Inflate(1, 1); P.Invalidate(r, true); }

        // ================= glitch =================
        int tTitulo = 2000, pasosT, tBoton = 3500, pasosB, tPaso; Button roto; string version = "";
        const string Raras = "01<>/{}$#%&@";
        static string Rota(string t) => new string(t.Select(c => c != ' ' && c != '\n' && Rnd.Next(100) < 22 ? Raras[Rnd.Next(Raras.Length)] : c).ToArray());
        /// el texto partido en tres tiras corridas, con los bordes azul y rosa
        static void Tiras(Graphics g, string t, Font f, RectangleF r, StringFormat fm, float fuerza)
        {
            t = Rota(t); float y = r.Y; for (int i = 0; i < 3; i++)
            {
                float al = i == 2 ? r.Bottom - y : r.Height * (.24f + .16f * (float)Rnd.NextDouble()), dx = ((float)Rnd.NextDouble() * 2 - 1) * fuerza; var st = g.Save(); g.SetClip(new RectangleF(r.X - 20, y, r.Width + 40, al), CombineMode.Intersect);
                foreach (var (d, c) in new[] { (-fuerza * .55f, Color.FromArgb(210, 0, 255, 255)), (fuerza * .55f, Color.FromArgb(210, 255, 0, 255)), (0f, Color.White) }) using (var b = new SolidBrush(c)) g.DrawString(t, f, b, new RectangleF(r.X + dx + d, r.Y, r.Width, r.Height), fm);
                g.Restore(st); y += al;
            }
        }
        void Glitches(int dt)
        {
            if (Quieto) return; tPaso -= dt; tTitulo -= dt; tBoton -= dt;
            if (tTitulo <= 0) { tTitulo = 2600; pasosT = 4 + Rnd.Next(3); }
            if (tBoton <= 0) { tBoton = 4100; var l = P.Grid.Controls.OfType<Button>().Where(b => b.Tag is BotonDef && b != P.Elegido && !b.ClientRectangle.Contains(b.PointToClient(System.Windows.Forms.Cursor.Position))).ToList(); if (l.Count > 0) { roto = l[Rnd.Next(l.Count)]; pasosB = 4; } }
            if (tPaso > 0) return; tPaso = 85;
            if (pasosT > 0) { pasosT--; P.Invalidate(new Rectangle(0, 0, (int)(230 * App.K), (int)(50 * App.K))); }
            if (pasosB > 0) { pasosB--; if (roto != null && !roto.IsDisposed) roto.Invalidate(); if (pasosB == 0) roto = null; }
        }

        // ================= montar, pintar =================
        public override void Entrar()
        {
            version = "v" + EstaVersion.Num; Preparar(); registro.Clear();
            // el título lo pinta la escena (para poder romperlo)
            foreach (var l in P.Controls.OfType<Label>().Where(l => l.Text == K.Titulo || l.Text == K.Sub)) l.Visible = false;
        }
        public override void Salir() => Soltar();
        public override void Tick(int dt)
        {
            if (P.Ocupado || lienzo == null || P.ClientSize.Width < 50) return; if (kLienzo != App.K || lienzo.Width != P.ClientSize.Width) Preparar();
            Glitches(dt); if (Quieto) return; acum += dt; if (acum >= 40) { acum = 0; Teclear(); }
        }
        public override void PintarEscena(Graphics g, int W, int H)
        {
            var st = g.Save(); g.ResetTransform(); if (lienzo != null) g.DrawImageUnscaled(lienzo, 0, (int)(Y0 * App.K)); g.Restore(st);
            using (var b = new SolidBrush(Color.Black)) { g.FillRectangle(b, 0, 0, W, Y0); g.FillRectangle(b, 0, Y1, W, H - Y1); }
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var f = FntP(K.FuenteTitulo, 20, FontStyle.Bold)) using (var fs = FntP("Consolas", 8)) using (var b = new SolidBrush(Oscuro)) using (var fm = new StringFormat { FormatFlags = StringFormatFlags.NoWrap })
            {
                var r = new RectangleF(10, 6, 200, 40); float a = g.MeasureString(K.Titulo, f).Width;
                if (pasosT > 0) Tiras(g, K.Titulo, f, r, fm, 7);
                else
                {
                    g.DrawString(K.Titulo, f, b, new RectangleF(12, 10, 200, 40), fm);
                    foreach (var (d, c) in new[] { (-2.2f, Color.FromArgb(170, 0, 255, 255)), (2.2f, Color.FromArgb(170, 255, 0, 255)), (0f, Color.White) }) using (var bc = new SolidBrush(c)) g.DrawString(K.Titulo, f, bc, new RectangleF(r.X + d, r.Y, r.Width, r.Height), fm);
                }
                g.DrawString(version, fs, b, 12 + a, 28);
                using (var bl = new SolidBrush(C(170, 60, 60))) for (int i = 0; i < registro.Count; i++) g.DrawString(registro[i], fs, bl, new RectangleF(11, Y1 + 4 + i * 13, W - 22, 13), fm);
            }
            using (var p = new Pen(Rojo, 2)) { g.DrawLine(p, 0, 50, W, 50); g.DrawLine(p, 0, Y0 + 1, W, Y0 + 1); g.DrawLine(p, 0, Y1, W, Y1); }
        }
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            if (b.Parent != P.Grid || lienzo == null) return false;
            float w = b.Width / App.K, h = b.Height / App.K; bool pulsado = hover && (Control.MouseButtons & MouseButtons.Left) != 0 && b.ClientRectangle.Contains(b.PointToClient(System.Windows.Forms.Cursor.Position));
            g.DrawImageUnscaled(lienzo, -(P.Grid.Left + b.Left), (int)(Y0 * App.K) - P.Grid.Top - b.Top);
            using (var f = new SolidBrush(pulsado ? Rojo : hover ? Color.FromArgb(205, 90, 0, 0) : Color.FromArgb(132, 0, 0, 0))) g.FillRectangle(f, b.ClientRectangle);
            var r = HuecoBoton(b); g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var fm = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                if (b == roto && pasosB > 0) Tiras(g, b.Text, b.Font, r, fm, 5 * App.K);
                else
                {
                    if (!pulsado) using (var s = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) foreach (var (x, y) in new[] { (1.3f, 1.3f), (-1.3f, 1f), (1f, -1.3f), (-1f, -1f) }) g.DrawString(b.Text, b.Font, s, Corrido(r, x * App.K, y * App.K), fm);
                    using (var t = new SolidBrush(pulsado ? Color.Black : Color.White)) g.DrawString(b.Text, b.Font, t, r, fm);
                }
            }
            // marco fino y esquinas de mirilla, más largas al pasar el ratón
            g.ScaleTransform(App.K, App.K); using (var p = new Pen(hover ? Rojo : C(130, 0, 0), 1)) g.DrawRectangle(p, .5f, .5f, w - 1.5f, h - 1.5f);
            float lx = hover ? 26 : 11, ly = hover ? 20 : 11; using (var p = new Pen(Rojo, 2.4f)) { g.DrawLines(p, new[] { new PointF(1, ly), new PointF(1, 1), new PointF(lx, 1) }); g.DrawLines(p, new[] { new PointF(w - 1.6f, h - ly), new PointF(w - 1.6f, h - 1.6f), new PointF(w - lx, h - 1.6f) }); }
            return true;
        }

        // ================= el registro =================
        readonly List<string> registro = new List<string>(); string ultimo = "";
        public override void AlDecir(string texto, string cara)
        {
            if (ultimo != "") { registro.Clear(); registro.Add(ultimo); P.Invalidate(new Rectangle(0, (int)(Y1 * App.K), P.ClientSize.Width, (int)(20 * App.K))); }
            ultimo = $"[{DateTime.Now:HH:mm}] {(texto ?? "").Replace('\n', ' ')}";
        }

        // ================= pantalla de carga =================
        const int Co = 64, Fi = 42;
        /// c00lkidd en letras: 64 x 42, sacado de la foto. La camiseta, lisa.
        static (char c, int l)[,] Dibujo()
        {
            var d = new (char, int)[Fi, Co];
            using (var im = Img(@"skins\c00lgui\cielo.jpg")) using (var b = new Bitmap(Co * 4, Fi * 4, PixelFormat.Format24bppRgb))
            {
                if (im == null) return d; using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; float e = im.Width / 420f; g.DrawImage(im, new Rectangle(0, 0, b.Width, b.Height), new RectangleF(80 * e, 20 * e, 285 * e, 345 * e), GraphicsUnit.Pixel); }
                for (int y = 0; y < Fi; y++) for (int x = 0; x < Co; x++)
                    {
                        double s = 0, m = 1; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { double q = b.GetPixel(x * 4 + i, y * 4 + j).R / 255.0; s += q; m = Math.Min(m, q); }
                        bool cara = y < 12; double v = cara ? (s / 16 + m) / 2 : s / 16; int n = v < .2 ? 0 : v < .36 ? (cara ? 0 : 1) : v < .5 ? 2 : v < .66 ? 3 : v < .78 ? 4 : v < .9 ? 5 : 6;
                        d[y, x] = (" .:+x#@"[n], new[] { 0, 115, 148, 180, 212, 240, 255 }[n]);
                    }
            }
            foreach (int y in new[] { 16, 21 }) for (int j = y - 2; j <= y + 2; j++) for (int x = 7; x < 51; x++) if (d[j, x].Item1 != ' ' || j < y + 2 && x < 49) d[j, x] = ('x', 190);
            return d;
        }
        public override bool Intro(string msg)
        {
            const int PA = 170, TD = 2400, FIN = 900; const float CW = 5.3f, CH = 8.4f, AY = 118; var dib = Dibujo(); int t0 = App.Ahora, puestas = 0, skins = App.Skins.Count - App.Archivadas.Count, tools = App.Botones.Count;
            var l = new[] { ("c00lgui v" + EstaVersion.Num, ""), ("> cargando skins ............ ", skins.ToString()), ("> cargando herramientas ..... ", tools.ToString()), ("> inyectando panel .......... ", "OK"), ("> dibujando c00lkidd ........ ", "") };
            var hoja = new Bitmap(P.ClientSize.Width, P.ClientSize.Height, PixelFormat.Format32bppPArgb); P.IRecursos.Add(hoja); int t() => App.Ahora - t0 - l.Length * PA;
            P.IntroOverlay(600, (g, W, H, paso) =>
            {
                float x0 = (W - Co * CW) / 2; int hasta = Math.Max(0, Math.Min(Co * Fi, (int)((long)Co * Fi * t() / TD)));
                if (paso >= P.ITotal - 1) hasta = Co * Fi;
                if (hasta > puestas) using (var h = Graphics.FromImage(hoja)) using (var f = new Font("Consolas", 9.2f, FontStyle.Bold, GraphicsUnit.Pixel))
                    { h.ScaleTransform(App.K, App.K); h.TextRenderingHint = TextRenderingHint.AntiAlias; for (; puestas < hasta; puestas++) { var (c, v) = dib[puestas / Co, puestas % Co]; if (c > ' ') using (var b = new SolidBrush(C(v, 0, 0))) h.DrawString(c.ToString(), f, b, x0 + puestas % Co * CW, AY + puestas / Co * CH, StringFormat.GenericTypographic); } }
                var st = g.Save(); g.ResetTransform(); g.DrawImageUnscaled(hoja, 0, 0); g.Restore(st); g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var f = FntP("Consolas", 10)) using (var bl = new SolidBrush(Claro)) using (var bb = new SolidBrush(Color.White)) using (var br = new SolidBrush(Rojo)) using (var p = new Pen(Rojo, 3))
                {
                    int n = Math.Min(l.Length, 1 + (App.Ahora - t0) / PA); float a = g.MeasureString(new string('x', 50), f, 9999, StringFormat.GenericTypographic).Width / 50;
                    for (int i = 0; i < n; i++) { g.DrawString(l[i].Item1, f, bl, 20, 14 + i * 19, StringFormat.GenericTypographic); g.DrawString(i < 4 ? l[i].Item2 : hasta >= Co * Fi ? "OK" : hasta * 100 / (Co * Fi) + "%", f, i < 4 || hasta >= Co * Fi ? bb : bl, 20 + l[i].Item1.Length * a, 14 + i * 19, StringFormat.GenericTypographic); }
                    if (hasta > 0 && hasta < Co * Fi) g.FillRectangle(br, x0 + hasta % Co * CW, AY + hasta / Co * CH, CW, CH - 1);
                    g.DrawRectangle(p, 1, 1, W - 3, H - 3);
                }
            }, (ov, paso) => { if (t() > TD + FIN && P.IPaso < P.ITotal - 2) P.IPaso = P.ITotal - 2; }, msg);
            P.IClic = P.SaltarIntro; return true;
        }

        // ================= lo de siempre =================
        public override void Llegar(string prev)
        {
            if (App.Aj.Intros && !App.Aj.Epilepsia && P.ClientSize.Width > 50 && Intro(P.MensajeEntrada(prev))) return; P.Glitch(10, P.MensajeEntrada(prev));
        }
        public override void AlAbrirApp(BotonDef b, string linea) => P.Glitch(3, linea);
        public override void AbreWeb(BotonDef b) => Decir($"> {b.Nombre} not found. redirecting to web...");
        public override void NoEncontrada(BotonDef b) => P.Glitch(6, $"> ERROR: {b.Nombre} resisted the hack");
        public override bool DecirHerramienta(string linea) { P.Glitch(3, linea); return true; }
        public override void AlRomperse() => P.Glitch(8, "> error interceptado. todo bajo control.");
        public override void Idle(int r) { if (r < 50) P.Glitch(6, Azar(K.Idle)); else Decir(Azar(K.Idle)); }
    }
}
