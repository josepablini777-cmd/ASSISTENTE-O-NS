// c00lgui (Estilo 'lobo'): Angela, de Lobotomy Corporation. Sala de monitores, trabajos con anomalías, cuota de energía por día,
// fusión de Qliphoth, brechas de contención (clic en el monitor), filtro cognitivo y música Neutral/Aviso.
// (La intro "Transicion-Lobo" es una intro a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("lobo")]
    public class Angela : Estilo
    {
        class Brecha { public Dictionary<string, object> A; public int Vida; public int T0; public string Nombre, Riesgo, Codigo, Img; }
        class Trabajo { public string Tipo, Nombre, Res; public int PE; }

        // estado que sobrevive al cambio de skin (el $script:ag de c00lgui)
        static int PE, Qli, Nivel, Trabajos, Trompeta, FinT, Golpe, Rojo, FiltroT, Reprimidas, CaraHasta;
        static bool Completa;
        static double Toques;
        static string CaraAct = "main";
        static Brecha Bre;
        static Trabajo Ultimo;
        static readonly MusicaFondo musica = new MusicaFondo("skins\\angela\\neutral1.mp3", 0.55);

        const int Fusion = 4, FinDia = 100, FiltroMax = 44, Trompeta2 = 25000, Trompeta3 = 50000, Conejo = 90000;
        static readonly string[] Neutral = { "neutral1", "neutral1", "neutral1", "neutral2", "neutral2", "neutral3", "neutral3", "neutral4", "neutral4", "neutral4", "neutral4" };
        static readonly string[] Aviso = { "", "aviso1", "aviso2", "aviso3" };
        static readonly Dictionary<string, string> Bocas = new Dictionary<string, string> { { "main", "habla" }, { "sonrie", "habla" }, { "risa", "habla" }, { "sorpresa", "habla" }, { "molesta", "molesta_habla" }, { "abiertos", "abiertos_habla" }, { "enfado", "enfado_habla" } };
        static readonly Rectangle Monitor = new Rectangle(414, 64, 170, 132);
        const string Bah = "Bahnschrift";

        Image fondo; int acc;
        readonly Dictionary<string, Image> imgs = new Dictionary<string, Image>();

        public override int BordePanel => 3;

        Image AgImg(string rel)
        {
            if (string.IsNullOrEmpty(rel)) return null;
            if (!imgs.TryGetValue(rel, out var im)) { im = Img(rel); imgs[rel] = im; }
            return im;
        }
        static int Cuota => Math.Min(60, 20 + 4 * (App.Aj.AngelaDia - 1));
        static double Volumen => Math.Max(0.0, Math.Min(1.0, 0.55 * App.Aj.Volumen / 100.0));

        // ================= intro (Transicion-Lobo) =================
        static Bitmap hexIntro;
        int aiT0; readonly HashSet<string> aiHechos = new HashSet<string>();
        const int IDia = 2600, IAngela = 5400, INombre = 6000, IFin = 8800;
        static void CadC(Graphics g, string s, double tam, FontStyle st, Color c, RectangleF r)
        {
            using (var f = FntP(Bah, tam, st)) using (var b = new SolidBrush(c)) using (var fmt = new StringFormat { Alignment = StringAlignment.Center }) g.DrawString(s, f, b, r, fmt);
        }
        static void Cad(Graphics g, string s, double tam, FontStyle st, Color c, float x, float y)
        { using (var f = FntP(Bah, tam, st)) using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y); }
        static void Rel(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }

        public override bool Intro(string msg)
        {
            if (hexIntro == null) hexIntro = Intros.Hexagonos(616, 344, C(60, 255, 170, 40));
            var dia = Img(K.S("IntroDia")); var fnd = Img(K.S("FondoImg")); var ang = Img("skins\\angela\\a_angela.png");
            P.IRecursos.Add(dia); P.IRecursos.Add(fnd); P.IRecursos.Add(ang);
            aiT0 = 0; aiHechos.Clear();
            Action<Graphics, int, int, int> pintar = (g, W, H, p) =>
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                int ms = aiT0 > 0 ? Environment.TickCount - aiT0 : 0;
                g.Clear(C(6, 8, 11));
                if (ms < IDia)
                {
                    g.DrawImage(hexIntro, 0, 0, W, H);
                    string t1 = "LOBOTOMY CORPORATION"; int n = Math.Min(t1.Length, Math.Max(0, (ms - 200) / 55));
                    CadC(g, t1.Substring(0, n), 26, FontStyle.Bold, C(255, 176, 50), new RectangleF(0, H / 2 - 64, W, 46));
                    if (ms >= 1500) CadC(g, "Face the Fear, Build the Future", 12, FontStyle.Regular, C(80, 210, 200), new RectangleF(0, H / 2 - 14, W, 24));
                    if (ms >= 1900) Rel(g, C(255, 176, 50), W / 2 - 170, H / 2 + 18, 340, 2);
                }
                else if (ms < IAngela && dia != null)
                {
                    DibujarCubriendo(g, dia, W, H, 1.0f + (ms - IDia) / 12000f, 0.55f, 0.5f);
                    double q = Math.Min(1.0, (ms - IDia) / 350.0);
                    Rel(g, C(196, 36, 36), (float)(24 - (1 - q) * 200), 22, 168, 48);
                    Cad(g, "DÍA " + App.Aj.AngelaDia, 24, FontStyle.Bold, Color.White, (float)(34 - (1 - q) * 200), 24);
                    if (ms >= IDia + 900)
                    {
                        Rel(g, C(170, 6, 8, 11), 0, H - 40, W, 40);
                        Cad(g, "Manager conectado.  Angela: en línea.", 11, FontStyle.Regular, C(220, 232, 240), 24, H - 32);
                    }
                }
                else if (fnd != null)
                {
                    DibujarCubriendo(g, fnd, W, H, 1.0f + (ms - IAngela) / 9000f, 0.6f, 0.5f);
                    Degradado(g, 0, 0, (float)(W * 0.62), H, C(220, 8, 10, 14), C(0, 8, 10, 14), 0);
                    if (ang != null)
                    {
                        double q = Math.Min(1.0, (ms - IAngela) / 600.0), ee = 1 - Math.Pow(1 - q, 3);
                        double nh = H * 0.98, nw = ang.Width * nh / ang.Height;
                        g.DrawImage(ang, (float)(W * 0.78 - nw / 2 + (1 - ee) * W * 0.4), (float)(H - nh + Math.Sin(ms / 600.0) * 2), (float)nw, (float)nh);
                    }
                    if (ms >= INombre)
                    {
                        double q = Math.Min(1.0, (ms - INombre) / 400.0), ee = 1 - Math.Pow(1 - q, 3);
                        TextoColor(g, "ANGELA", Bah, 56, (float)(40 - (1 - ee) * 320), 58, C(236, 240, 244), C(40, 30, 10), 8);
                        Rel(g, C(255, 176, 50), (float)(44 - (1 - ee) * 320), 128, 230, 3);
                        if (ms >= INombre + 450) TextoColor(g, "Asistente IA  ·  Lobotomy Corporation", Bah, 14, 46, 138, C(255, 176, 50), C(20, 14, 4), 4);
                        if (ms >= INombre + 1000)
                        {
                            string txt = "Buenos días, Manager."; int n = Math.Min(txt.Length, (ms - INombre - 1000) / 60);
                            TextoColor(g, txt.Substring(0, n), Bah, 20, 48, 176, C(255, 255, 255), C(30, 40, 50), 5);
                        }
                    }
                }
                if (ms < 500) Rel(g, Color.FromArgb((int)(255 * (1 - ms / 500.0)), 0, 0, 0), 0, 0, W, H);
            };
            Action<System.Windows.Forms.Panel, int> alTick = (ov, p) =>
            {
                if (p == 1) { aiT0 = Environment.TickCount; MusicaOn(); }
                int ms = Environment.TickCount - aiT0;
                foreach (var ev in new[] { Tuple.Create(300, "trabajo"), Tuple.Create(IDia, "pebox"), Tuple.Create(IAngela, "fin") })
                    if (ms >= ev.Item1 && aiHechos.Add(ev.Item2)) Sonido(ev.Item2);
                if (ms > IFin && P.IPaso < P.ITotal - 10) P.IPaso = P.ITotal - 10;
                if (p > P.ITotal - 10)
                {
                    int W = ov.Width, H = ov.Height, banda = W * (p - (P.ITotal - 10)) / 10;
                    var reg = new Region(new Rectangle(0, 0, W, H));
                    reg.Exclude(new Rectangle((W - banda) / 2, 0, banda, H));
                    var viejo = ov.Region; ov.Region = reg; viejo?.Dispose();
                }
            };
            P.IntroOverlay(400, pintar, alTick, msg);
            return true;
        }

        public override void Entrar()
        {
            FiltroT = 0; CaraAct = "main"; CaraHasta = 0; acc = 0;
            fondo = Img(K.S("FondoImg"));
        }
        public override void Salir()
        {
            MusicaOff();
            if (fondo != null) { fondo.Dispose(); fondo = null; }
            foreach (var im in imgs.Values) if (im != null) im.Dispose();
            imgs.Clear();
        }

        // ================= música =================
        void MusicaOn()
        {
            if (!App.Aj.Sonido || Musica.Sonando) return;   // no suena encima del reproductor (como $script:musSonando)
            string p = (Bre != null && Trompeta > 0) ? Aviso[Math.Min(3, Trompeta)] : Neutral[Math.Min(10, Math.Max(0, Nivel))];
            musica.Cambiar("skins\\angela\\" + p + ".mp3");
        }
        static void MusicaOff() { musica.Off(); }

        // ================= caras =================
        void CaraAg(string c, int ms)
        {
            CaraAct = c; CaraHasta = ms > 0 ? Environment.TickCount + ms : 0;
            if (P.Actores.TryGetValue("A", out var a) && a.Imgs.ContainsKey(c) && a.Imgs[c] != null)
            {
                a.Base = c;
                if (a.Hasta == 0) { a.Pose = c; a.Frame = 0; a.SeleccionarFrame(); P.InvalidarEscena(); }
            }
        }
        public override void AlDecir(string texto, string cara)
        {
            string c;
            switch (cara ?? "")
            {
                case "serio": c = "molesta"; break;
                case "ojos": c = "abiertos"; break;
                case "enfado": c = "enfado"; break;
                case "sonrie": c = "sonrie"; break;
                case "abiertos": c = "sonrie"; break;
                case "risa": c = "risa"; break;
                case "sorpresa": c = "sorpresa"; break;
                default: c = ""; break;
            }
            if (c != "") CaraAg(c, 3500);
        }

        // ================= trabajos =================
        public override void AlAbrirApp(BotonDef b, string linea)
        {
            var trs = K["Trabajos"] as object[];
            string tipo = "instinto", nom = "Instinto";
            if (trs != null && trs.Length > 0) { var tr = trs[Rnd.Next(trs.Length)] as object[]; if (tr != null && tr.Length > 1) { tipo = D.Str(tr[0]); nom = D.Str(tr[1]); } }
            int r = Rnd.Next(100);
            string res = r < 50 ? "bueno" : r < 85 ? "normal" : "malo";
            int pe = res == "bueno" ? 4 : res == "normal" ? 2 : 0;
            Trabajos++; PE += pe;
            Ultimo = new Trabajo { Tipo = tipo, Nombre = nom, Res = res, PE = pe };
            Sonido("trabajo"); if (pe > 0) Sonido("pebox");
            P.NuevoFlotante(pe > 0 ? "+" + pe + " PE" : "0 PE", 470, 206, pe > 0 ? C(255, 190, 70) : C(230, 80, 70), 17, Bah);
            Qli += res == "malo" ? 2 : 1;
            bool dicho = false;
            if (!Completa && PE >= Cuota) { CuotaCompleta(); dicho = true; }
            if (Qli >= Fusion) { Qli = 0; if (Completa) Nivel = Math.Min(10, Nivel + 1); else { FusionQ(); dicho = true; } }
            if (!dicho)
            {
                if (res == "bueno") { CaraAg("sonrie", 2600); Decir(linea); }
                else if (res == "normal") Decir(linea);
                else { CaraAg("molesta", 2600); Decir(Fmt(Azar(K.L("TrabajoMalo")), nom)); }
            }
            Invalidar();
        }
        public override void AbreWeb(BotonDef b) => Decir($"{b.Nombre} no está instalado. Redirigiendo a la versión web, Manager.", "serio");
        public override void NoEncontrada(BotonDef b) => Decir($"Error: {b.Nombre} no localizado. Revise la instalación, Manager.", "serio");

        static string Fmt(string f, params object[] a) { try { return string.Format(f ?? "", a); } catch { return f; } }

        void FusionQ()
        {
            Nivel = Math.Min(10, Nivel + 1);
            Sonido("fusion"); P.NuevoFlotante("QLIPHOTH " + Nivel, 426, 100, C(80, 210, 200), 16, Bah);
            if (Bre == null && !Completa && Rnd.Next(100) < 25 + Nivel * 7) { NuevaBrecha(); return; }
            MusicaOn();
            CaraAg("molesta", 2500); DecirFijo(Fmt(Azar(K.L("Fusion")), Nivel), "x", 1500);
        }
        void NuevaBrecha()
        {
            var lista = K["Anomalias"] as object[]; if (lista == null || lista.Length == 0) return;
            var an = D.Dic(lista[Rnd.Next(lista.Length)]);
            Bre = new Brecha { A = an, Vida = D.Int(an.ContainsKey("Vida") ? an["Vida"] : 3, 3), T0 = Environment.TickCount,
                Nombre = D.Str(an["Nombre"]), Riesgo = D.Str(an["Riesgo"]), Codigo = D.Str(an["Codigo"]), Img = D.Str(an["Img"]) };
            Trompeta = 1; Sonido("alarma"); MusicaOn();
            CaraAg("sorpresa", 2500);
            DecirFijo(Fmt(Azar(K.L("Brecha")), Bre.Nombre, Bre.Riesgo), "x");
            Invalidar();
        }
        void GolpeBrecha()
        {
            if (Bre == null) return;
            Bre.Vida--; Golpe = 6; Sonido("golpe");
            P.NuevoFlotante("-1", 480 + Rnd.Next(0, 60), 112 + Rnd.Next(0, 30), C(255, 90, 70), 18, Bah);
            if (Bre.Vida <= 0) Reprimir(false);
            P.InvalidarEscena();
        }
        void Reprimir(bool conejo)
        {
            string n = Bre.Nombre;
            Bre = null; Trompeta = 0; Golpe = 0;
            Sonido("reprimida"); MusicaOn();
            if (conejo) { CaraAg("molesta", 3500); DecirFijo(Fmt(Azar(K.L("Conejo")), n), "x"); }
            else
            {
                Reprimidas++; PE += 3; P.NuevoFlotante("+3 PE", 470, 206, C(255, 190, 70), 17, Bah);
                CaraAg("sonrie", 3500); DecirFijo(Fmt(Azar(K.L("Reprimida")), n), "x");
                if (!Completa && PE >= Cuota) CuotaCompleta();
            }
            Invalidar();
        }
        void CuotaCompleta()
        {
            Completa = true; FinT = FinDia;
            Sonido("fin"); CaraAg("sonrie", 5000);
            DecirFijo(Azar(K.L("Cuota")), "x");
        }
        void NuevoDia()
        {
            App.Aj.AngelaDia++; try { App.Aj.Guardar(); } catch { }
            PE = 0; Qli = 0; Nivel = 0; Completa = false; Bre = null; Trompeta = 0; Ultimo = null;
            MusicaOn(); CaraAg("main", 0);
            DecirFijo(Fmt(Azar(K.L("NuevoDia")), App.Aj.AngelaDia), "x");
        }
        public override void ClicActor(string id)
        {
            if (Bre != null) { CaraAg("molesta", 2000); Decir(Azar(K.L("ClicBrecha"))); return; }
            Toques += 1.0;
            if (Toques >= 6.0) { Toques = 3.0; Rojo = 10; CaraAg("enfado", 4000); DecirFijo(Azar(K.L("ClicEnfado")), "x", 1000); }
            else if (Toques >= 3.0) { CaraAg("molesta", 2600); Decir(Azar(K.L("ClicMolesta"))); }
            else { CaraAg(Azar(new[] { "sonrie", "main", "risa" }), 2200); Decir(Azar(K.Clic)); }
            Invalidar();
        }
        bool Filtro()
        {
            if (App.Aj.Epilepsia) return false;
            FiltroT = FiltroMax; Sonido("filtro"); CaraAg("abiertos", 2600);
            return true;
        }
        public override void Idle(int r)
        {
            if (Bre != null || Completa || FiltroT > 0) return;
            if (r < 44 && Filtro()) { }
            else if (r < 58) { CaraAg("sonrie", 3000); Decir(Azar(K.Idle)); }
            else if (r < 66) { CaraAg("abiertos", 3500); Decir(Azar(K.L("IdleOjos"))); }
            else Decir(Azar(K.Idle));
        }

        // ================= ratón: clic en el monitor durante una brecha =================
        public override bool RatonAbajo(PointF p, MouseButtons b)
        {
            if (b != MouseButtons.Left || !EnMonitor(p)) return false;
            GolpeBrecha(); return true;
        }
        public override bool Pulsable(PointF p) => EnMonitor(p);
        static bool EnMonitor(PointF p) => Bre != null && p.X >= Monitor.X && p.X <= Monitor.Right && p.Y >= Monitor.Y && p.Y <= Monitor.Bottom;

        // ================= reloj (Ag-Tick, cada 50 ms) =================
        public override void Tick(int dt)
        {
            acc += dt;
            while (acc >= 50) { acc -= 50; Paso(); }
        }
        void Paso()
        {
            int ahora = Environment.TickCount;
            if (!App.Aj.Sonido) MusicaOff();
            else if (!musica.Activa) MusicaOn();
            else musica.Tick();
            if (Bre != null)
            {
                int dur = ahora - Bre.T0;
                if (dur > Conejo) Reprimir(true);
                else
                {
                    int nueva = dur > Trompeta3 ? 3 : dur > Trompeta2 ? 2 : 1;
                    if (nueva > Trompeta)
                    {
                        Trompeta = nueva; Sonido("alarma"); MusicaOn();
                        string n = Bre.Nombre;
                        if (nueva == 2) { CaraAg("abiertos", 5000); DecirFijo(Fmt(Azar(K.L("Trompeta2")), n), "x"); }
                        else { CaraAg("enfado", 6000); DecirFijo(Fmt(Azar(K.L("Trompeta3")), n), "x"); }
                    }
                }
            }
            if (FinT > 0) { FinT--; if (FinT == 0) NuevoDia(); }
            if (FiltroT > 0) { FiltroT--; if (FiltroT == 0) Decir(Azar(K.L("Filtro"))); }
            if (Toques > 0.0) Toques = Math.Max(0.0, Toques - 0.02);
            if (Golpe > 0) Golpe--;
            if (Rojo > 0) Rojo--;
            if (CaraHasta > 0 && ahora >= CaraHasta) { CaraHasta = 0; CaraAct = Trompeta >= 2 ? "abiertos" : "main"; }
            if (P.Actores.TryGetValue("A", out var a) && a.Hasta == 0)
            {
                bool hablando = P.Escribiendo;
                string pose = hablando && (ahora / 140) % 2 == 1 && Bocas.ContainsKey(CaraAct) ? Bocas[CaraAct] : CaraAct;
                a.Base = CaraAct;
                if (a.Pose != pose && a.Imgs.ContainsKey(pose) && a.Imgs[pose] != null) { a.Pose = pose; a.Frame = 0; a.SeleccionarFrame(); }
            }
            P.InvalidarEscena();
            float Z = App.K;
            P.Invalidate(new Rectangle(0, (int)(270 * Z), (int)(410 * Z), (int)(50 * Z)));
        }

        // ================= pintura =================
        static void Rc(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        static void Tx(Graphics g, string s, double tam, FontStyle st, Color c, float x, float y)
        { using (var f = FntP(Bah, tam, st)) using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y); }
        static PointF[] Hex(float cx, float cy, float r, double fase)
        {
            var pts = new PointF[6];
            for (int i = 0; i < 6; i++) { double an = Math.PI / 3 * i + fase; pts[i] = new PointF((float)(cx + r * Math.Cos(an)), (float)(cy + r * Math.Sin(an))); }
            return pts;
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C(10, 13, 18));
            if (fondo != null) ImagenCubrir(g, fondo, 0, 0, W, H, 0.6f, 0.5f);
            Degradado(g, 0, 0, 420, H, C(230, 10, 13, 18), C(175, 10, 13, 18), 0);
            Degradado(g, 420, 0, 80, H, C(175, 10, 13, 18), C(0, 10, 13, 18), 0);
            Degradado(g, 400, 240, W - 400, H - 240, C(0, 6, 8, 12), C(170, 6, 8, 12), 90);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 4))
            {
                using (var b = new SolidBrush(C(195, 12, 16, 22))) g.FillPath(b, pan);
                using (var pen = new Pen(C(255, 170, 40), 1.5f)) g.DrawPath(pen, pan);
            }
            using (var pen = new Pen(C(150, 80, 210, 200), 1)) g.DrawLine(pen, 14, 66, 396, 66);
            using (var hx = new Pen(C(22, 255, 176, 50), 1))
                for (int q = 0; q < 7; q++) g.DrawPolygon(hx, Hex(40 + q * 56, 300, 22, 0));
            using (var b = new SolidBrush(C(110, 0, 0, 0))) g.FillEllipse(b, 616, 304, 120, 14);
            Rc(g, C(14, 18, 24), 0, 0, W, 52);
            Rc(g, C(255, 170, 40), 0, 52, W, 2);
            Rc(g, C(80, 210, 200), 0, 55, W, 1);
            {
                var pts = Hex(494, 26, 19, Math.PI / 6);
                using (var b = new SolidBrush(C(22, 26, 32))) g.FillPolygon(b, pts);
                using (var pen = new Pen(C(255, 170, 40), 2)) g.DrawPolygon(pen, pts);
                float tw = AnchoTexto("L", Bah, 18);
                TextoContorno(g, "L", Bah, 18, 494 - tw / 2 - 1, 26 - 12, C(255, 176, 50), 2);
            }

            P.PintarActores(g);
            Superposicion(g, W, H);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        // caja de subtítulos de L Corp con la pestaña ANGELA
        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            float x = bb.X - 6, y = bb.Y - 4, w = bb.Width + 12, h = bb.Height + 8;
            using (var r = RutaRedonda(x, y, w, h, 4))
            {
                using (var b = new SolidBrush(C(225, 10, 13, 18))) g.FillPath(b, r);
                using (var pen = new Pen(C(255, 170, 40), 1.5f)) g.DrawPath(pen, r);
            }
            Rc(g, C(255, 170, 40), x, y + 5, 3, h - 10);
            using (var t2 = RutaRedonda(x + 10, y - 12, 66, 16, 4)) using (var b = new SolidBrush(C(255, 170, 40))) g.FillPath(b, t2);
            Tx(g, "ANGELA", 7.5, FontStyle.Bold, C(12, 14, 18), x + 18, y - 12);
        }

        static void CubrirAlfa(Graphics g, Image img, float x, float y, float w, float h, double alfa)
        {
            double s = Math.Max(w / img.Width, h / img.Height), sw = w / s, sh = h / s;
            var cm = new ColorMatrix { Matrix33 = (float)Math.Max(0.0, Math.Min(1.0, alfa)) };
            using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(cm);
                g.DrawImage(img, new Rectangle((int)x, (int)y, (int)w, (int)h), (float)((img.Width - sw) * 0.6), (float)((img.Height - sh) * 0.5), (float)sw, (float)sh, GraphicsUnit.Pixel, ia);
            }
        }

        void Superposicion(Graphics g, int W, int H)
        {
            if (FiltroT > 0)
            {
                var fi = AgImg(K.S("FiltroImg"));
                if (fi != null) { double q = (FiltroMax - FiltroT) / (double)FiltroMax; CubrirAlfa(g, fi, 404, 56, W - 404, H - 56, Math.Sin(q * Math.PI) * 1.4); }
            }
            if (Trompeta >= 3)
            {
                int pul = App.Aj.Epilepsia ? 45 : 45 + (int)(25 * Math.Sin(Environment.TickCount / 500.0));
                Rc(g, C(pul, 200, 0, 0), 404, 56, W - 404, H - 56);
            }
            if (Rojo > 0) Rc(g, C(Math.Min(255, Rojo * 8), 200, 0, 0), 404, 56, W - 404, H - 56);

            float mx = Monitor.X, my = Monitor.Y, mw = Monitor.Width, mh = Monitor.Height;
            if (Golpe > 0) mx += ((Golpe % 2) * 2 - 1) * 3;
            bool bre = Bre != null;
            Color roj = C(220, 40, 40), amb = C(255, 170, 40), tur = C(80, 210, 200), bla = C(230, 236, 242);
            Rc(g, C(130, 0, 0, 0), mx + 4, my + 4, mw, mh);
            Rc(g, C(235, 8, 11, 15), mx, my, mw, mh);
            Rc(g, bre ? roj : amb, mx, my, mw, 14);
            Tx(g, bre ? "BRECHA DE CONTENCIÓN" : "CCTV  ·  SALA DE CONTROL", 7, FontStyle.Bold, C(12, 14, 18), mx + 4, my + 1);
            if (bre)
            {
                var img = AgImg(Bre.Img);
                if (img != null) g.DrawImage(img, mx + 6, my + 20, 84, 84);
                using (var sc = new Pen(C(45, 0, 0, 0), 1)) for (float yy = my + 20; yy < my + 104; yy += 3) g.DrawLine(sc, mx + 6, yy, mx + 90, yy);
                using (var pen = new Pen(roj, 1)) g.DrawRectangle(pen, mx + 6, my + 20, 84, 84);
                using (var f = FntP(Bah, 8, FontStyle.Bold)) using (var b = new SolidBrush(bla)) g.DrawString(Bre.Nombre, f, b, new RectangleF(mx + 94, my + 18, 74, 30));
                Tx(g, Bre.Codigo + "  " + Bre.Riesgo, 7, FontStyle.Bold, amb, mx + 94, my + 50);
                for (int i = 0; i < Bre.Vida; i++) Rc(g, roj, mx + 95 + i * 13, my + 68, 10, 10);
                for (int i = 0; i < Trompeta; i++)
                {
                    float tx = mx + mw - 12 - i * 11;
                    using (var b = new SolidBrush(C(12, 14, 18))) g.FillPolygon(b, new[] { new PointF(tx, my + 2), new PointF(tx + 5, my + 12), new PointF(tx - 5, my + 12) });
                }
                Tx(g, "¡CLIC PARA REPRIMIR!", 8, FontStyle.Bold, roj, mx + 6, my + mh - 22);
                float grosor = App.Aj.Epilepsia ? 2 : 2 + (float)Math.Abs(Math.Sin(Environment.TickCount / 300.0)) * 2;
                using (var pen = new Pen(roj, grosor)) g.DrawRectangle(pen, mx, my, mw, mh);
            }
            else
            {
                Tx(g, "DÍA " + App.Aj.AngelaDia, 14, FontStyle.Bold, bla, mx + 6, my + 16);
                Tx(g, "FUSIÓN DE QLIPHOTH", 7, FontStyle.Bold, tur, mx + 7, my + 42);
                Tx(g, Nivel.ToString(), 14, FontStyle.Bold, tur, mx + mw - 30, my + 34);
                for (int i = 0; i < Fusion; i++) Rc(g, i < Qli ? tur : C(30, 44, 50), mx + 8 + i * 22, my + 56, 18, 6);
                var u = Ultimo;
                if (u != null)
                {
                    var it = AgImg("skins\\angela\\i_" + u.Tipo + ".png"); if (it != null) g.DrawImage(it, mx + 8, my + 70, 28f * it.Width / it.Height, 28);
                    var ir = AgImg("skins\\angela\\i_" + u.Res + ".png"); if (ir != null) g.DrawImage(ir, mx + 46, my + 70, 28, 28);
                    Tx(g, u.Nombre, 7, FontStyle.Bold, bla, mx + 80, my + 72);
                    string res = u.Res == "bueno" ? "Bueno" : u.Res == "normal" ? "Normal" : "Malo";
                    Tx(g, res + "  ·  +" + u.PE + " PE", 7, FontStyle.Bold, amb, mx + 80, my + 86);
                }
                else Tx(g, "Esperando órdenes, Manager.", 7, FontStyle.Bold, C(140, 150, 160), mx + 8, my + 80);
                Tx(g, "Anomalías reprimidas: " + Reprimidas, 6.5, FontStyle.Regular, C(140, 150, 160), mx + 7, my + mh - 16);
                using (var pen = new Pen(amb, 1.5f)) g.DrawRectangle(pen, mx, my, mw, mh);
            }
            if (Completa)
            {
                Rc(g, C(215, 6, 8, 11), 404, 56, W - 404, 218);
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    using (var f = FntP(Bah, 12, FontStyle.Bold)) using (var b = new SolidBrush(amb)) g.DrawString("CUOTA DE ENERGÍA", f, b, new RectangleF(404, 112, 200, 26), fmt);
                    using (var f = FntP(Bah, 20, FontStyle.Bold)) using (var b = new SolidBrush(bla)) g.DrawString("COMPLETADA", f, b, new RectangleF(404, 132, 200, 36), fmt);
                    using (var f = FntP("Segoe UI Symbol", 9, FontStyle.Bold)) using (var b = new SolidBrush(tur)) g.DrawString("DÍA " + App.Aj.AngelaDia + "  ▶  DÍA " + (App.Aj.AngelaDia + 1), f, b, new RectangleF(404, 174, 200, 20), fmt);
                }
            }
            // abajo: día, energía de la cuota y nivel de Qliphoth (o la alarma)
            Color osc = C(230, 16, 22, 30), cl = C(220, 232, 240);
            YtPastilla(g, 16, 280, 80, 24, osc, "DÍA " + App.Aj.AngelaDia, amb, 8.5f);
            YtPastilla(g, 102, 280, 206, 24, osc, null, Color.Empty, 8);
            Tx(g, "ENERGÍA", 7.5, FontStyle.Bold, cl, 110, 285);
            int cuota = Cuota, pe = Math.Min(PE, cuota);
            using (var p1 = RutaRedonda(160, 287, 90, 10, 5)) using (var b = new SolidBrush(C(40, 32, 14))) g.FillPath(b, p1);
            if (pe > 0) using (var p2 = RutaRedonda(160, 287, (float)Math.Max(10.0, 90.0 * pe / cuota), 10, 5)) using (var b = new SolidBrush(amb)) g.FillPath(b, p2);
            Tx(g, pe + "/" + cuota, 7.5, FontStyle.Bold, amb, 256, 285);
            if (Trompeta > 0) YtPastilla(g, 314, 280, 84, 24, C(235, 150, 20, 20), "▲ ALERTA " + Trompeta, C(255, 255, 255), 8);
            else YtPastilla(g, 314, 280, 84, 24, osc, "QLIPHOTH " + Nivel, tur, 7.5f);
        }

        // botón de la consola de L Corp
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height;
            bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(14, 18, 24) : C(13, 17, 23));
            using (var br = new SolidBrush(hover ? C(255, 176, 50) : C(20, 27, 36))) g.FillRectangle(br, 1.5f * Z, 1.5f * Z, W - 3 * Z, H - 3 * Z);
            using (var pen = new Pen(C(120, 255, 170, 40), Z)) g.DrawRectangle(pen, 1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z);
            using (var esq = new Pen(C(255, 170, 40), 2 * Z))
            {
                float L = 6 * Z;
                g.DrawLines(esq, new[] { new PointF(Z, Z + L), new PointF(Z, Z), new PointF(Z + L, Z) });
                g.DrawLines(esq, new[] { new PointF(W - 2 * Z, H - 2 * Z - L), new PointF(W - 2 * Z, H - 2 * Z), new PointF(W - 2 * Z - L, H - 2 * Z) });
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(12, 14, 18) : C(220, 232, 240))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
