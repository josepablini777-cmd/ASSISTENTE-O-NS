// =====================================================================
//  LETRA FLOTANTE, modo MONTAJE (Reparto = "montaje"): cada frase se compone como un cartel, al estilo de los videoclips con letra (estudiados: los de YonKaGor).
//  Lo que hace que funcionen: una palabra clave enorme y las demás pequeñas; renglones escalonados y apretados; cada palabra sale cuando se canta y se queda;
//  al final se van en cascada; y todo se acerca muy despacio, nunca está quieto del todo.
//  Corte = cuál: "cartel" (letra estrecha, golpe seco), "postal" (tres fuentes, la manuscrita cruza por encima, se dibuja sola), "recortes" (papelitos torcidos).
//  Colores: Color1 = la palabra clave, Color2 = la que acompaña, Otras = las pequeñas; en "recortes" los papeles son Color2, Otras y Sin.
//  Todo sale de la frase y del segundo: el mismo momento da siempre el mismo dibujo. Con epilepsia, las palabras solo aparecen.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace Exe
{
    public partial class LetraPintor
    {
        class Palabra_ { public string S; public Pieza Z; public Fila_ F; public float X, Y, An, Em, Giro, Alta; public double T0, T1; public int Rol; public Color Tinta; public Color? Papel; public PointF[] Hoja; public List<Pieza> Le; public bool Trozos; public float Alto, Bajo_; public int Sem; }   // Rol 0 pequeña, 1 destacada, 2 clave, 3 manuscrita, 4 el número. Le = sus letras sueltas (memoria y pixel)
        class Montado : IDisposable { public List<Palabra_> L = new List<Palabra_>(); public RectangleF R; public float Escala = 1, Giro; public void Dispose() { foreach (var p in L) { p.F.Dispose(); if (p.Le != null) foreach (var z in p.Le) z.Dispose(); } } }
        readonly Dictionary<Letra.Linea, Montado> montados = new Dictionary<Letra.Linea, Montado>();
        void VaciarMontados() { foreach (var m in montados.Values) m.Dispose(); montados.Clear(); VaciarEscritas(); }

        // las que nunca son la importante
        static readonly HashSet<string> Flojas = new HashSet<string>(("a al ante aunque con como cual cuando de del desde donde e el ella ellas ellos en entre era eran eres es esa ese eso esta este esto está están fue ha han has hay he hasta la las le les lo los me mi mis más muy ni no nos o para pero por porque pues que qué se sea ser si sí sin sobre son soy su sus también tan te ti tu tus tú u un una uno unos unas va voy y ya yo " +
            "the a an and or but of to in on at by for from with as is are was were be been am i i'm i'll i've i'd you you're your he she it it's its we they them their my me us our this that that's these those so if then than do does did don't not can can't could would will just like about into up down out all there here what when where who how let's got get").Split(' '), StringComparer.OrdinalIgnoreCase);
        static string Limpia(string s) => new string(s.Replace('’', '\'').Where(c => char.IsLetterOrDigit(c) || c == '\'').ToArray()).Trim('\'');
        static bool Floja(string s) { var l = Limpia(s); return l.Length == 0 || Flojas.Contains(l); }
        /// ¿se puede componer? El árabe o el hindi van unidos, y una frase sin espacios (japonés) no tiene palabras que repartir: esas salen como siempre
        static bool SePuede(string t) => !string.IsNullOrWhiteSpace(t) && !Junta(t) && t.Split(' ').All(x => x.Length <= 22);

        static readonly string[] DeRecorte = { "Cooper Black|Arial Black", "Rockwell Extra Bold|Rockwell|Georgia", "Impact", "Britannic Bold|Trebuchet MS", "Bernard MT Condensed|Impact", "Segoe Print|Comic Sans MS", "Gill Sans Ultra Bold|Arial Black" };

        /// lo alta que es la palabra sin contar tildes: si no, una É separaba su renglón del de arriba
        static float SinTildes(string s, FontFamily fam, FontStyle st, float tam)
        {
            var l = new string(s.Normalize(System.Text.NormalizationForm.FormD).Where(c => char.IsLetterOrDigit(c)).ToArray()); if (l == "") l = "x"; using (var p = new GraphicsPath()) { p.AddString(l, fam, (int)st, tam, new PointF(0, -fam.GetCellAscent(st) / (float)fam.GetEmHeight(st) * tam), StringFormat.GenericTypographic); return Math.Max(tam * 0.3f, -p.GetBounds().Top); }
        }
        Montado Montar(Letra.Linea l, int num)
        {
            if (montados.TryGetValue(l, out var mo)) return mo; if (montados.Count > 5) VaciarMontados(); mo = new Montado(); montados[l] = mo;
            var ps = new List<(string s, double t0, double t1)>(); int i = 0;
            foreach (var s in l.Texto.Split(' ')) { if (s != "") { var (a, _, _) = l.Cuando(i, 1); var (_, b, _) = l.Cuando(i + s.Length - 1, 1); if (l.Pals.Count == 0) { a = l.T + ps.Count * 0.06; b = a + 0.2; } ps.Add((s, a, Math.Max(b, a + 0.05))); } i += s.Length + 1; }
            // un guion o una admiración sueltos van con la de al lado
            for (int k = ps.Count - 1; k > 0; k--) if (Limpia(ps[k].s) == "") { ps[k - 1] = (ps[k - 1].s + " " + ps[k].s, ps[k - 1].t0, ps[k].t1); ps.RemoveAt(k); }
            int n = ps.Count, sem = (int)(l.T * 100) + n * 7; if (n == 0) return mo;
            // la palabra clave: la larga, la que se canta más rato y mejor si es la última
            double Peso(int k) => (Floja(ps[k].s) ? 0 : 10) + Math.Min(9, Limpia(ps[k].s).Length) + Math.Min(1.4, ps[k].t1 - ps[k].t0) * 4 + (k == n - 1 ? 1.5 : 0);
            var orden = Enumerable.Range(0, n).OrderByDescending(Peso).ToList(); int cl = orden[0], se = n >= 5 && !Floja(ps[orden[1]].s) ? orden[1] : -1;
            bool postal = e.Corte == "postal", rec = e.Corte == "recortes", mem = e.Corte == "memoria", pix = e.Corte == "pixel"; bool trozos = mem && Azar(sem) < 0.3; float sitio = W - em * 0.9f, grande = em * (postal ? 2.05f : rec ? 1.8f : mem ? 1.9f : pix ? 1.75f : 2.5f), chica = em * (postal ? 0.72f : rec ? 0.78f : mem ? 0.92f : pix ? 0.95f : 0.98f), junto = rec ? em * 0.16f : pix ? em * 0.4f : em * 0.24f;

            Palabra_ Nueva(int k, int rol)
            {
                var (s, t0, t1) = k < 0 ? (num.ToString(), l.T, l.T + 0.1) : ps[k]; bool may = e.Mayus || (postal || rec || pix) && rol == 2; if (may) s = s.ToUpper(); else if (rec && Azar(sem + k * 5) < 0.35) s = s.ToUpper();
                float tam = rol == 2 ? grande : rol == 3 ? em * 1.25f : rol == 1 ? chica * 1.25f : rec ? chica * (0.82f + 0.4f * (float)Azar(sem + k * 11)) : chica;
                string fu = rol == 2 ? e.Fuente : rec ? DeRecorte[(int)(Azar(sem + k * 13) * DeRecorte.Length)] : rol == 3 ? e.Fuente3 : e.Fuente2; if (string.IsNullOrEmpty(fu)) fu = e.Fuente;
                var fam = LetraFuentes.Para(LetraFuentes.De(fu), s); var st = LetraFuentes.Estilo(fam, (rol == 2 || mem) && e.Negrita, rol == 2 && e.Cursiva);
                if (mem || pix)
                {
                    bool tr = trozos && rol == 2; var (pa, alta, le) = EnLetras(s, fam, st, tam, pix, tr ? tam * 0.13f : 0); var rb = pa.GetBounds(); var zz = new Pieza { P = pa, X0 = 0, X1 = rb.Width }; var ff = new Fila_ { X0 = 0, X1 = rb.Width, Em = tam }; ff.L.Add(zz);
                    var wl = new Palabra_ { S = s, Z = zz, F = ff, An = rb.Width, Em = tam, Alta = alta, T0 = t0, T1 = t1, Rol = rol, Le = le, Trozos = tr, Sem = sem + k * 29, Alto = -rb.Top, Bajo_ = Math.Max(0, rb.Bottom), Tinta = rol == 4 ? Color.White : Hex(rol == 1 ? mem ? e.Color2 : e.Color1 : e.Otras) };
                    if (rol == 1 && pix && e.Modo == "skin") wl.Tinta = skin;
                    if (rol == 4) { foreach (var z4 in le) { z4.Bajo?.Dispose(); z4.Bajo = null; } wl.Papel = Hex(e.Sin); float o = tam * 0.24f, c4 = tam * 0.1f, x0 = -o, x1 = rb.Width + o, a0 = -alta - o * 0.8f, a1 = o * 0.8f; wl.Hoja = new[] { new PointF(x0 + c4, a0), new PointF(x1 - c4, a0), new PointF(x1, a0 + c4), new PointF(x1, a1 - c4), new PointF(x1 - c4, a1), new PointF(x0 + c4, a1), new PointF(x0, a1 - c4), new PointF(x0, a0 + c4) }; }
                    mo.L.Add(wl); return wl;
                }
                var p = new GraphicsPath(FillMode.Winding); float sube = fam.GetCellAscent(st) / (float)fam.GetEmHeight(st) * tam;
                p.AddString(s, fam, (int)st, tam, new PointF(0, -sube), StringFormat.GenericTypographic); var r = p.GetBounds(); if (r.Width <= 0) r = new RectangleF(0, -tam * 0.7f, tam * 0.3f, tam * 0.7f);
                using (var m = new Matrix()) { m.Translate(-r.X, 0); p.Transform(m); }   // empieza justo en 0: los renglones se alinean por la tinta, no por el hueco de la fuente
                var z = new Pieza { P = p, X0 = 0, X1 = r.Width }; var f = new Fila_ { X0 = 0, X1 = r.Width, Em = tam }; f.L.Add(z);
                var w = new Palabra_ { S = s, Z = z, F = f, An = r.Width, Em = tam, Alta = SinTildes(s, fam, st, tam), T0 = t0, T1 = t1, Rol = rol, Tinta = Hex(rol == 1 ? e.Color1 : rol == 3 ? e.Color2 : e.Otras) };
                if (rol == 1 && e.Modo == "skin") w.Tinta = skin;
                if (rec)
                {
                    w.Giro = (float)(Azar(sem + k * 17) - 0.5) * (rol == 2 ? 7 : 12);
                    if (rol != 2)
                    {   // el papelito: cuatro lados, los de los lados un poco rasgados
                        var pa = Hex(new[] { e.Color2, e.Otras, e.Sin }[(int)(Azar(sem + k * 19) * 3)]); w.Papel = pa; w.Tinta = pa.R * 0.3 + pa.G * 0.59 + pa.B * 0.11 > 135 ? Hex(e.ColTinta) : Hex("FFF4E4");
                        float mx = tam * 0.24f, my = tam * 0.16f; var c = RectangleF.FromLTRB(-mx, r.Top - my, r.Width + mx, r.Bottom + my); var pts = new List<PointF>(); float J(int q) => (float)(Azar(sem + k * 23 + q) - 0.5) * tam * 0.13f; pts.Add(new PointF(c.Left, c.Top + J(1))); pts.Add(new PointF(c.Right, c.Top + J(2)));
                        for (int q = 1; q < 5; q++) pts.Add(new PointF(c.Right + J(q + 2), c.Top + c.Height * q / 5)); pts.Add(new PointF(c.Right, c.Bottom + J(8))); pts.Add(new PointF(c.Left, c.Bottom + J(9))); for (int q = 4; q > 0; q--) pts.Add(new PointF(c.Left + J(q + 9), c.Top + c.Height * q / 5)); w.Hoja = pts.ToArray();
                    }
                }
                if (w.Papel == null) Bajo(z, tam, true); mo.L.Add(w); return w;
            }
            float Ancho(List<Palabra_> f) => f.Sum(x => x.An + (x.Papel != null ? x.Em * 0.48f : 0)) + junto * (f.Count - 1);
            void Poner(List<Palabra_> f, float x, float y) { foreach (var w in f) { float mx = w.Papel != null ? w.Em * 0.24f : 0; w.X = x + mx; w.Y = y; x += w.An + mx * 2 + junto; } }

            // qué va en el renglón de la clave
            int ini = cl, fin = cl; var manu = new List<Palabra_>(); if (postal) { while (ini > 0 && cl - ini < 3 && Floja(ps[ini - 1].s)) ini--; } else if (cl > 0 && Floja(ps[cl - 1].s)) { ini--; if (ini == 1 && Floja(ps[0].s)) ini--; } if (!postal && cl == n - 2 && Floja(ps[n - 1].s)) fin++;
            for (int k = ini; k < cl && postal; k++) manu.Add(Nueva(k, 3));
            var suya = new List<Palabra_>(); for (int k = postal ? cl : ini; k <= fin; k++) suya.Add(Nueva(k, k == cl ? 2 : 0)); float anc = Ancho(suya), tope = Math.Min(sitio, Math.Max(anc * 1.15f, em * 7.5f));
            List<List<Palabra_>> Renglones_(int a, int b)
            {
                var r = new List<List<Palabra_>>(); var f = new List<Palabra_>(); for (int k = a; k < b; k++) { var w = Nueva(k, k == se && !rec ? 1 : 0); f.Add(w); if (f.Count > 1 && Ancho(f) > tope) { f.RemoveAt(f.Count - 1); r.Add(f); f = new List<Palabra_> { w }; } } if (f.Count > 0) r.Add(f);
                if (r.Count > 1 && r[r.Count - 1].Count == 1 && r[r.Count - 2].Count > 2) { var u = r[r.Count - 2]; var w = u[u.Count - 1]; u.RemoveAt(u.Count - 1); r[r.Count - 1].Insert(0, w); }   // una sola abajo queda coja
                return r;
            }
            var antes = Renglones_(0, ini); var luego = Renglones_(fin + 1, n); if (pix) (antes.Count > 0 ? antes[0] : suya).Insert(0, Nueva(-1, 4));
            // colocar de arriba abajo, apretado: cada renglón según lo alta que es su tinta
            float Sube(List<Palabra_> f) => f.Max(w => (w.Papel != null ? -w.Z.P.GetBounds().Top : w.Alta) + (w.Papel != null ? w.Em * 0.16f : w.Trozos ? w.Em * 0.2f : 0)); float Baja(List<Palabra_> f) => Math.Max(0, f.Max(w => w.Z.P.GetBounds().Bottom + (w.Papel != null ? w.Em * 0.16f : w.Trozos ? w.Em * 0.2f : 0)));
            float y0 = 0, aire = em * (rec ? 0.1f : pix ? 0.34f : mem ? 0.26f : 0.2f), sang = em * 0.45f; int va = 0;
            foreach (var f in antes) { y0 += Sube(f); Poner(f, va++ % 2 == 0 ? 0 : sang, y0); y0 += Baja(f) + aire; }
            float xc = antes.Count > 0 && !postal ? sang * (va % 2 == 0 ? 0.2f : 1) : 0; if (manu.Count > 0) xc = Math.Max(em * 0.3f, Math.Min(Ancho(manu) * 0.62f, em * 2f)); y0 += Sube(suya); Poner(suya, xc, y0);
            if (manu.Count > 0) Poner(manu, 0, y0 - grande * 0.12f); y0 += Baja(suya) + aire * (luego.Count > 0 && postal ? 1.3f : 1);
            va = 0; foreach (var f in luego) { y0 += Sube(f); float a = Ancho(f); Poner(f, Math.Max(va == 0 ? sang : 0, xc + anc - a - (va % 2 == 0 ? 0 : sang)), y0); va++; y0 += Baja(f) + aire; }

            if (mem)
            {   // centrados unos sobre otros, un poco a su aire, y todo algo torcido
                float c0 = suya[0].X + anc / 2; int nf = 0; foreach (var f in antes.Concat(luego)) { float mu = c0 + (float)(Azar(sem + 50 + nf++) - 0.5) * em * 0.9f - (f[0].X + Ancho(f) / 2); foreach (var w in f) w.X += mu; } mo.Giro = (float)(Azar(sem + 60) - 0.5) * 7;
            }
            foreach (var w in mo.L)
            {   // lo que ocupa de verdad, con el papel y torcida
                var b = w.Papel != null ? new RectangleF(-w.Em * 0.3f, w.Z.P.GetBounds().Top - w.Em * 0.22f, w.An + w.Em * 0.6f, w.Z.P.GetBounds().Height + w.Em * 0.44f) : w.Z.P.GetBounds(); float mas = (float)Math.Abs(Math.Sin(w.Giro * Math.PI / 180)) * b.Width / 2; b.Inflate(0, mas); b.Offset(w.X, w.Y); mo.R = mo.R.IsEmpty ? b : RectangleF.Union(mo.R, b);
            }
            float borde = em * (rec ? 0.7f : mem ? 0.8f : pix ? 0.75f : 0.4f); mo.Escala = Math.Min(1, Math.Min((W - borde * 2) / (mo.R.Width * 1.05f), (H - borde * 2) / (mo.R.Height * 1.05f))); return mo;
        }

        static Brush Transparente(Brush b, Color c, double a)
        {
            if (a >= 0.99) return b; if (b is LinearGradientBrush l && l.Blend != null) { l.LinearColors = l.LinearColors.Select(x => Con(x, a)).ToArray(); return l; }
            b.Dispose(); return new SolidBrush(Con(c, a));
        }
        void PintaPalabra(Graphics g, Palabra_ w, double a, double t)
        {
            if (a <= 0.01) return; if (w.Hoja != null) { using (var so = new SolidBrush(Con(Color.Black, 0.35 * a))) { g.TranslateTransform(w.Em * 0.07f, w.Em * 0.09f); g.FillPolygon(so, w.Hoja); g.TranslateTransform(-w.Em * 0.07f, -w.Em * 0.09f); } using (var pa = new SolidBrush(Con(w.Papel.Value, a))) g.FillPolygon(pa, w.Hoja); }
            var z = w.Z; if (z.Bajo != null) { if (a >= 0.99) g.DrawImage(z.Bajo, z.Bx, z.By, z.Bajo.Width, z.Bajo.Height); else using (var ia = new ImageAttributes()) { ia.SetColorMatrix(new ColorMatrix { Matrix33 = (float)a }); g.DrawImage(z.Bajo, new[] { new PointF(z.Bx, z.By), new PointF(z.Bx + z.Bajo.Width, z.By), new PointF(z.Bx, z.By + z.Bajo.Height) }, new RectangleF(0, 0, z.Bajo.Width, z.Bajo.Height), GraphicsUnit.Pixel, ia); } }
            var c = w.Rol == 2 ? e.Modo == "skin" ? skin : Hex(e.Color1) : w.Tinta; using (var b = Transparente(w.Rol == 2 ? Pincel(w.F, t) : new SolidBrush(w.Tinta), c, a)) g.FillPath(b, z.P);
        }

        /// cuándo se va la frase: justo antes de la siguiente, sin comerse lo que aún se canta
        static double SeVa(Letra.Linea l, double sig) => Math.Min(Math.Max(l.Fin, sig - 0.34), sig - 0.16);
        void Montaje_(Graphics g, Letra.Linea l, int cual, double dura, double seg, double t, bool hayMas)
        {
            var mo = Montar(l, cual % 10 + 1); if (mo.L.Count == 0) return; bool q = Quieto; double op = e.Opaco / 100.0, f = e.Fuerza / 100.0, lleva = seg - l.T, sig = l.T + dura, va = hayMas ? SeVa(l, sig) : double.MaxValue; int n = mo.L.Count;
            float esc = mo.Escala * (q ? 1 : 1 + 0.045f * (float)Math.Min(1, f) * (float)Lim(lleva / Math.Max(1.5, Math.Min(dura, 8)))), x = e.Alinear == 0 ? em * 0.35f + mo.R.Width * mo.Escala / 2 : e.Alinear == 2 ? W - em * 0.35f - mo.R.Width * mo.Escala / 2 : W / 2;
            var orden = mo.L.OrderBy(w => w.T0).ToList();
            using (var m = new Matrix())
            {
                m.Translate(x, H / 2); m.Scale(esc, esc); if (mo.Giro != 0) m.Rotate(mo.Giro); m.Translate(-(mo.R.X + mo.R.Width / 2), -(mo.R.Y + mo.R.Height / 2));
                int sem = (int)(l.T * 100); double queda = op * (hayMas ? 1 - Lim((seg - va) / Math.Max(0.05, sig - va)) : 1); g.Transform = m; if (e.Corte == "memoria") Hilos(g, mo, sem, lleva, queda, t); else if (e.Corte == "pixel" && !q) ChispasPixel(g, mo, sem, lleva, queda);
                foreach (var w in mo.L.OrderBy(z => z.Rol == 3 ? 1 : 0))   // la manuscrita, por encima de la clave
                {
                    double pasa = seg - w.T0; if (pasa < 0) continue; double a = op; int tic = (int)(t * 6), id = orden.IndexOf(w); if (e.Corte == "pixel") id = n - 1 - id;   // los renglones se caen empezando por el último
                    // en cascada, de la primera a la última; todas fuera cuando empieza la siguiente
                    double fuera = hayMas ? Lim((seg - va - id * (sig - va) * 0.5 / n) / Math.Max(0.05, (sig - va) * 0.5)) : 0; if (w.Le == null || q) a *= 1 - fuera; if (a <= 0.01 || fuera >= 1) continue;
                    using (var k = m.Clone())
                    {
                        k.Translate(w.X, w.Y); float cx = w.An / 2, cy = -w.Em * 0.35f; float gi = w.Giro; if (e.Corte == "recortes" && !q) gi += (float)((Azar(id * 31 + tic * 17) - 0.5) * 2.2 * f);   // a saltitos, como hecho foto a foto
                        if (gi != 0) k.RotateAt(gi, new PointF(cx, cy)); if (q && w.Le != null) { if (w.Hoja != null) { g.Transform = k; using (var hb = new SolidBrush(Con(w.Papel.Value, a * Lim(pasa / 0.2)))) g.FillPolygon(hb, w.Hoja); } PintaLetras(g, k, w, a * Lim(pasa / 0.2), t, null); continue; }
                        if (e.Corte == "pixel") { float yp = (float)(H / 2 + (w.Y - mo.R.Y - mo.R.Height / 2) * esc); PalabraPixel(g, k, w, a, pasa, fuera, (H - em * 0.3f - yp - w.Em * 0.45f * esc) / esc, t, f); continue; }
                        if (e.Corte == "memoria") { PalabraMemoria(g, k, w, a, pasa, fuera, t, f); continue; }
                        if (q) { g.Transform = k; PintaPalabra(g, w, a * Lim(pasa / 0.2), t); continue; }
                        if (e.Corte == "postal")
                        {   // se dibuja de izquierda a derecha mientras se canta
                            double c = Suave(pasa / Math.Max(0.28, Math.Min(0.8, w.T1 - w.T0))); g.Transform = k; if (c >= 0.999) { PintaPalabra(g, w, a, t); continue; }
                            var st = g.Save(); float ma = w.Em * 0.6f; g.SetClip(new RectangleF(-ma, -w.Em * 1.6f, ma + (w.An + ma) * (float)c, w.Em * 2.6f), CombineMode.Intersect); PintaPalabra(g, w, a, t); g.Restore(st);
                        }
                        else if (e.Corte == "recortes")
                        {   // cae como una pegatina: grande y torcida, y se asienta
                            double c = Lim(pasa / 0.2); float s = (float)(1 + (w.Rol == 2 ? 0.35 : 0.45) * Math.Min(1.3, f) * (1 - Rebote(c))); if (c < 1) { k.RotateAt((float)((1 - Suave(c)) * (Azar(id * 41) - 0.5) * (w.Rol == 2 ? 12 : 30)), new PointF(cx, cy)); k.Translate(cx, cy); k.Scale(Math.Max(0.05f, s), Math.Max(0.05f, s)); k.Translate(-cx, -cy); }
                            g.Transform = k; PintaPalabra(g, w, a * Lim(pasa / 0.06), t);
                        }
                        else
                        {   // golpe: entra estirada de arriba abajo, con estela, y queda clavada
                            double c = Suave(pasa / 0.14); if (c < 0.98)
                            {
                                var co = w.Rol == 2 ? e.Modo == "skin" ? skin : Hex(e.Color1) : w.Tinta; using (var b = new SolidBrush(Con(co, a * 0.22))) for (int j = -2; j <= 2; j++) if (j != 0) using (var k2 = k.Clone()) { k2.Translate(0, (float)(j * w.Em * 0.17 * f * (1 - c))); g.Transform = k2; g.FillPath(b, w.Z.P); }
                                k.Translate(0, cy); k.Scale(1, (float)(1 + 0.55 * f * (1 - c))); k.Translate(0, -cy);
                            }
                            g.Transform = k; PintaPalabra(g, w, a * (0.45 + 0.55 * c), t);
                        }
                    }
                }
            }
            g.ResetTransform();
        }
    }
}
