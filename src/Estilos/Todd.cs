// c00lgui (Estilo 'todd'): Todd Howard, "It Just Works" (The Chalkeaters). Marioneta de papel recortado sobre el escenario del E3,
// sello IT JUST WORKS en cada app, bugs en el escenario, un Skyrim nuevo cada 5 apps y gesto de presentador al clic.
// (La intro "Transicion-Todd" es a pantalla completa: fuera de este port.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static Exe.G;

namespace Exe
{
    [EstiloDe("todd")]
    public class Todd : Estilo
    {
        const int TGesto = 1300, TSello = 1500, TBug = 4200, TEdicion = 4200, CadaSkyrim = 5, BugProb = 35, TBoca = 130;
        const float Escala = 0.43f;
        static readonly string[] Bugs = { "T-POSE", "CABALLO EN EL TEJADO", "GIGANTE AL ESPACIO", "NPC DENTRO DE LA PARED", "TEXTURA SIN CARGAR", "CUBO EN LA CABEZA", "CARRO VOLADOR", "NPC DUPLICADO" };
        static readonly string[] Ediciones = { "Edición Nevera", "para tu microondas", "en una calculadora", "Edición Legendaria Aniversario", "para Alexa", "en un test de embarazo", "VR 2", "para el reloj de tu abuela" };

        class Pieza { public Bitmap I; public float W, H; }
        Dictionary<string, Pieza> piezas;
        int apps, bugs, skyrims, gesto, sello;
        string bugTxt; int bugT0, bugX, bugY;
        string edTxt; int edT0;

        public override void Salir()
        {
            if (piezas != null) { foreach (var pz in piezas.Values) pz.I.Dispose(); piezas = null; }
            apps = bugs = skyrims = gesto = sello = 0; bugTxt = null; edTxt = null;
        }

        Dictionary<string, Pieza> Piezas()
        {
            if (piezas != null) return piezas;
            piezas = new Dictionary<string, Pieza>();
            float f = Escala * App.K;
            foreach (var n in new[] { "cabeza", "cabeza_habla", "cuerpo", "mano", "mano_izq" })
            {
                var org = Img("skins\\todd\\" + n + ".png"); if (org == null) continue;
                var bmp = new Bitmap((int)Math.Max(1, org.Width * f), (int)Math.Max(1, org.Height * f), PixelFormat.Format32bppPArgb);
                using (var gb = Graphics.FromImage(bmp)) { gb.InterpolationMode = InterpolationMode.HighQualityBicubic; gb.PixelOffsetMode = PixelOffsetMode.HighQuality; gb.DrawImage(org, 0, 0, bmp.Width, bmp.Height); }
                org.Dispose();
                piezas[n] = new Pieza { I = bmp, W = bmp.Width / App.K, H = bmp.Height / App.K };
            }
            return piezas;
        }

        // Transicion-Todd: el principio del videoclip "It Just Works" (fotogramas skins\todd\intro a 15 fps + audio intro.mp3)
        const int TdFin = 16000;
        Image hwImg; int hwIdx = -1, hwT0;
        public override bool Intro(string msg)
        {
            hwImg = null; hwIdx = -1; hwT0 = 0;
            int fotos = K.I("IntroFotos"), fps = K.I("IntroFps"); string carpeta = K.S("IntroCarpeta");
            if (fotos <= 0 || fps <= 0 || string.IsNullOrEmpty(carpeta)) return false;
            P.IRecursos.Add(new Intros.Lib(() => { hwImg?.Dispose(); hwImg = null; }));
            P.IntroOverlay(420, (g, W, H, p) =>
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ms = hwT0 > 0 ? Environment.TickCount - hwT0 : 0;
                g.Clear(C(10, 6, 6));
                int idx = Math.Min(fotos - 1, (int)Math.Floor(ms * fps / 1000.0));
                if (idx != hwIdx)
                {
                    var nueva = Img(carpeta + "\\" + (idx + 1).ToString("000") + ".jpg");
                    if (nueva != null) { hwImg?.Dispose(); hwImg = nueva; hwIdx = idx; }
                }
                if (hwImg != null) { float ih = H, iw = ih * hwImg.Width / hwImg.Height; g.DrawImage(hwImg, W / 2f - iw / 2, 0, iw, ih); }
                int resta = TdFin - ms;
                if (resta < 500) using (var b = new SolidBrush(C((int)(255 * Math.Max(0.0, Math.Min(1.0, 1 - resta / 500.0))), 10, 6, 6))) g.FillRectangle(b, 0, 0, W, H);
            }, (ov, p) =>
            {
                if (p == 1) { hwT0 = Environment.TickCount; Sonido("intro"); }
                int ms = Environment.TickCount - hwT0;
                if (ms > TdFin && P.IPaso < P.ITotal - 1) P.IPaso = P.ITotal - 1;
            }, msg);
            return true;
        }

        void Bug()
        {
            bugs++; bugTxt = Azar(Bugs); bugT0 = Environment.TickCount; bugX = 410 + Rnd.Next(0, 16); bugY = 62 + Rnd.Next(0, 14);
        }
        void Gesto() { gesto = Environment.TickCount; P.InvalidarEscena(); }

        public override void AlAbrirApp(BotonDef b, string linea)
        {
            int ahora = Environment.TickCount; apps++; gesto = ahora; sello = ahora;
            Sonido("works");
            if (apps % CadaSkyrim == 0)
            {
                skyrims++; var ed = Azar(Ediciones);
                edTxt = "SKYRIM " + ed.ToUpper(); edT0 = ahora;
                DecirFijo(string.Format(Azar(K.L("Relanzar")), "Skyrim " + ed), "x", 1500);
            }
            else if (Rnd.Next(100) < BugProb) { Bug(); Decir(Azar(K.L("Bug"))); }
            else Decir(linea);
            P.InvalidarEscena();
        }
        public override void AbreWeb(BotonDef b) => Decir($"¿No tienes {b.Nombre}? Te abro la web. Dieciséis veces más detalle. It just works.");
        public override void NoEncontrada(BotonDef b) { Bug(); Decir($"{b.Nombre} no está. No es un bug: es una característica. Ya lo arreglarán los modders. Gratis."); }
        public override void ClicActor(string id) { Gesto(); Decir(Azar(K.Clic)); }
        public override void Idle(int r) { Gesto(); Decir(Azar(K.Idle)); }

        public override void Tick(int dt)
        {
            int ahora = Environment.TickCount;
            if (bugTxt != null && ahora - bugT0 > TBug) bugTxt = null;
            if (edTxt != null && ahora - edT0 > TEdicion) edTxt = null;
            P.InvalidarEscena();   // la marioneta se mueve siempre
        }

        public override void PintarEscena(Graphics g, int W, int H)
        {
            // el escenario del videoclip (la gala del E3): oscurecido detrás de los botones y entero en la escena
            var k = K; var fondo = k.S("FondoImg");
            g.Clear(C(20, 10, 10));
            ImagenCubrir(g, fondo, 0, 0, W, H, 0.5f, 0.5f);
            using (var b = new SolidBrush(C(175, 12, 6, 6))) g.FillRectangle(b, 0, 0, W, H);
            ImagenCubrir(g, fondo, 404, 56, 352, 220, 0.5f, 0.45f);
            using (var pen = new Pen(C(245, 245, 245), 3)) g.DrawRectangle(pen, 404, 56, 352, 220);
            using (var pan = RutaRedonda(8, 60, 394, H - 66, 6))
            {
                using (var b = new SolidBrush(C(215, 16, 12, 12))) g.FillPath(b, pan);
                using (var pen = new Pen(C(245, 245, 245), 2)) g.DrawPath(pen, pan);
            }
            // barra de arriba: el telón rojo del escenario con sus focos
            Degradado(g, 0, 0, W, 52, C(150, 24, 24), C(70, 8, 10), 90);
            using (var pl = new Pen(C(70, 0, 0, 0), 3)) for (int x = 6; x < W; x += 22) g.DrawLine(pl, x, 0, x, 50);
            foreach (int fo in new[] { 520, 610, 700 }) using (var b = new SolidBrush(C(220, 240, 248, 255))) g.FillEllipse(b, fo - 7, 2, 14, 9);
            using (var b = new SolidBrush(C(245, 245, 245))) g.FillRectangle(b, 0, 50, W, 3);

            P.PintarActores(g);
            Marioneta(g);
            if (!string.IsNullOrEmpty(P.Status?.Text)) Burbuja(g);
            P.PintarFlotantes(g);
        }

        void Burbuja(Graphics g)
        {
            var bb = K.Burbuja; if (bb.IsEmpty) return;
            using (var r = RutaRedonda(bb.X, bb.Y, bb.Width, bb.Height, 8))
            {
                using (var b = new SolidBrush(C(250, 255, 255, 255))) g.FillPath(b, r);
                using (var pen = new Pen(C(150, 24, 24), 2)) g.DrawPath(pen, r);
            }
        }

        void Marioneta(Graphics g)
        {
            int ahora = Environment.TickCount;
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.Bilinear;
            bool hablando = P.Escribiendo;
            float cx = 600f; var pz = Piezas(); float Kz = App.K;
            pz.TryGetValue("cuerpo", out var cue); pz.TryGetValue("mano", out var mD); pz.TryGetValue("mano_izq", out var mI);
            Pieza cab; if (!(hablando && (ahora / TBoca) % 2 == 1 && pz.TryGetValue("cabeza_habla", out cab))) pz.TryGetValue("cabeza", out cab);
            double qg = (ahora - gesto) / (double)TGesto;
            double gest = gesto > 0 && qg >= 0 && qg < 1 ? Math.Sin(qg * Math.PI) : 0.0;
            double by = 160 + Math.Sin(ahora / 450.0) * 1.5;
            double hb = hablando ? -4 * Math.Abs(Math.Sin(ahora / 160.0)) : 1.5 * Math.Sin(ahora / 520.0);
            double mdx = cx - 128 - 22 * gest, mdy = 196 - 36 * gest + 2 * Math.Sin(ahora / 380.0);
            double mix = cx + 50, miy = 204 + 2 * Math.Sin(ahora / 410.0 + 1);
            var gs = g.Save();
            g.SetClip(new RectangleF(404, 56, 352, 220));
            g.TranslateTransform((float)Math.Round(4 * Math.Sin(ahora / 700.0)), 0);
            using (var palo = new Pen(C(245, 245, 245), 4))
            {
                if (mD != null) { double px = mdx + mD.W * 0.83; g.DrawLine(palo, (float)px, (float)(mdy + mD.H - 4), (float)(px + 6), 290); }
                if (mI != null) { double px = mix + mI.W * 0.17; g.DrawLine(palo, (float)px, (float)(miy + mI.H - 4), (float)(px - 6), 290); }
            }
            Func<double, float> R = v => (float)(Math.Round(v * Kz) / Kz);
            if (cue != null) g.DrawImage(cue.I, R(cx - cue.W / 2), R(by), cue.W, cue.H);
            if (cab != null) g.DrawImage(cab.I, R(cx - cab.W / 2 + 2), R(by - 102 + hb), cab.W, cab.H);
            if (mI != null) g.DrawImage(mI.I, R(mix), R(miy), mI.W, mI.H);
            if (mD != null) g.DrawImage(mD.I, R(mdx), R(mdy), mD.W, mD.H);
            g.Restore(gs);
            // sello IT JUST WORKS
            int qs = ahora - sello;
            if (sello > 0 && qs < TSello)
            {
                int al = (int)(255 * Math.Max(0.0, Math.Min(1.0, (TSello - qs) / 400.0)));
                float sc = (float)(1.0 + 0.6 * Math.Max(0.0, 1 - qs / 160.0));
                gs = g.Save(); g.TranslateTransform(500, 96); g.RotateTransform(-9); g.ScaleTransform(sc, sc);
                TextoContorno(g, "IT JUST WORKS", "Arial Black", 20, -92, -16, C(245, 245, 245), 6, al);
                g.Restore(gs);
            }
            // el bug: un cartel de aviso que tiembla en el escenario
            if (bugTxt != null)
            {
                int dx = App.Aj.Epilepsia ? 0 : Rnd.Next(-2, 3);
                string txb = "BUG: " + bugTxt;
                using (var fb = FntP("Arial Black", 8))
                {
                    float tw = g.MeasureString(txb, fb).Width + 10, bx = bugX + dx;
                    using (var b = new SolidBrush(C(20, 10, 10))) g.FillRectangle(b, bx, bugY, tw, 20);
                    using (var pen = new Pen(C(230, 50, 40), 2)) g.DrawRectangle(pen, bx, bugY, tw, 20);
                    using (var b = new SolidBrush(C(255, 220, 80))) g.DrawString(txb, fb, b, bx + 5, bugY + 3);
                }
            }
            // nueva edición de Skyrim: un rótulo abajo en la escena
            if (edTxt != null)
            {
                int qe = ahora - edT0; double q = Math.Max(0.0, Math.Min(1.0, Math.Min(qe / 220.0, (TEdicion - qe) / 300.0)));
                float ry = (float)(228 + 48 * (1 - q));
                gs = g.Save(); g.SetClip(new RectangleF(404, 56, 352, 220));
                using (var b = new SolidBrush(C(10, 10, 12))) g.FillRectangle(b, 404, ry, 352, 48);
                using (var b = new SolidBrush(C(230, 190, 90))) g.FillRectangle(b, 404, ry, 352, 3);
                using (var f8 = FntP("Arial Black", 8)) using (var b = new SolidBrush(C(230, 190, 90))) g.DrawString("¡NUEVO LANZAMIENTO!", f8, b, 412, ry + 4);
                using (var f9 = FntP("Arial Black", 9)) using (var b = new SolidBrush(C(245, 245, 245))) g.DrawString(edTxt, f9, b, new RectangleF(412, ry + 20, 340, 24));
                g.Restore(gs);
            }
            // abajo a la izquierda: los bugs y los Skyrims que lleva
            if (g.IsVisible(new RectangleF(8, 270, 402, 50)))
            {
                TextoContorno(g, "BUGS: " + bugs, "Arial Black", 11, 16, 280, C(255, 220, 80), 3);
                TextoContorno(g, "SKYRIMS LANZADOS: " + skyrims, "Arial Black", 11, 130, 280, C(245, 245, 245), 3);
                using (var fi = FntP("Segoe UI", 8, FontStyle.Italic)) using (var b = new SolidBrush(C(230, 190, 90))) g.DrawString("«It just works.»", fi, b, 16, 300);
            }
        }

        // botón de esmoquin: negro con borde blanco de papel; al pasar el ratón, dorado
        public override bool PintarBoton(Graphics g, Button b, bool hover)
        {
            float Z = App.K; int W = b.Width, H = b.Height; bool enBarra = EnBarra(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(enBarra ? C(20, 10, 10) : C(16, 12, 12));
            using (var rr = RutaRedonda(1.5f * Z, 1.5f * Z, W - 4 * Z, H - 4 * Z, Math.Min(H - 4 * Z, 5 * Z)))
            {
                using (var br = new SolidBrush(hover ? C(230, 190, 90) : C(22, 20, 22))) g.FillPath(br, rr);
                using (var pen = new Pen(C(245, 245, 245), 1.8f * Z)) g.DrawPath(pen, rr);
            }
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(hover ? C(20, 14, 10) : C(245, 245, 245))) g.DrawString(b.Text, b.Font, br, new RectangleF(0, 0, W, H), fmt);
            return true;
        }
    }
}
