// VER JUNTOS, la ventana (cómo funciona, en Nucleo\Juntos.cs). INVITAR: eliges el vídeo, sale un código y se lo pasas a tus amigos. ME HAN INVITADO: pegas el código y eliges tu copia del mismo vídeo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static class VerJuntos
    {
        public class Datos { public string Nombre = ""; } static Datos datos; public static Datos D_ => datos ??= Almacen.Leer<Datos>("juntos.json");
        public static readonly string[] Ext = VentanaPanel.ExtVideo.Concat(Medio.MasVideo).Distinct().ToArray(); public static Sala S { get; private set; } public static Repro R { get; private set; } static JuntosPeli peli; static string pag = "i", pega = ""; static bool mirando;
        /// las skins callan mientras se ve algo
        public static bool Suena => R != null && R.Listo && S != null && S.Ahora().toca;
        public static readonly Vista V = new Vista("Ver juntos", 700, 600, Construir) { Pie = () => S == null ? "Cada uno pone su copia del vídeo: por internet solo va cuándo se pausa y por dónde vais." : S.Casa ? "No cierres c00lgui: la sala está en tu PC." : "Estás en la sala de un amigo.", Soltar = a => V.Hacer(() => Elige(a.FirstOrDefault(EsVideo))) };
        public static bool EsVideo(string r) => File.Exists(r) && Ext.Contains(Path.GetExtension(r).ToLowerInvariant());
        public static void Mostrar() => V.Mostrar(); public static void MostrarCon(string r) { V.Mostrar(); V.Hacer(() => Elige(r)); }
        public static void CerrarTodo() { S?.SalirYa(); S = null; R?.Cerrar(); R = null; peli = null; V.Cerrar(); JuntosPeli.Limpia(); }

        static void Engancha(Sala s) { S = s; s.Cambia += () => { if (V.F != null && V.F.IsHandleCreated) try { V.F.BeginInvoke((Action)(() => { if (S == s && s.Estado == "fuera") { if (s.Fallo != "") V.Di(s.Fallo, true); S = null; } V.Construir(); })); } catch { } }; s.Dice += t => { if (V.SeVe) try { V.F.BeginInvoke((Action)(() => V.Di(t))); } catch { } }; }
        static void Apunta() { D_.Nombre = Sala.Limpio(D_.Nombre, 24); Almacen.Guardar("juntos.json", D_); }
        public static async Task Elige(string r)
        {
            if (r == null) throw new Web.Error(0, "eso no es un vídeo que sepa abrir."); if (mirando) return; mirando = true; V.Construir(); JuntosPeli p; try { p = await Task.Run(() => JuntosPeli.Mira(r)); } finally { mirando = false; V.Construir(); }
            if (S == null) { if (pag == "e") throw new Web.Error(0, "primero pega el código y entra en la sala."); Apunta(); Engancha(Sala.Crea(D_.Nombre, new Sala.Peli { Nombre = p.Nombre, Huella = p.Huella, Dur = p.Dur })); }
            else if (S.Casa) S.OtraPeli(new Sala.Peli { Nombre = p.Nombre, Huella = p.Huella, Dur = p.Dur });
            if (peli != null && peli.Huella != p.Huella && R != null) { R.Cerrar(); await Task.Delay(300); JuntosPeli.Limpia(); } peli = p; await Ver();
        }
        static async Task Ver()
        {
            if (peli == null || S == null) return; if (R == null) { var r = R = new Repro(S); r.Cambia = () => V.Construir(); r.Cerrado = () => { if (R == r) R = null; V.Construir(); }; V.Construir(); try { await r.Abrir(peli.Nombre); } catch (Exception ex) { App.Log("juntos ventana", ex); r.Cerrar(); throw new Web.Error(0, "falta WebView2, que viene con Edge. Actualiza Windows."); } }
            await R.Pon(peli); R?.F.Activate();
        }
        public static void Entra(string codigo) { if (S != null) return; Apunta(); peli = null; Engancha(Sala.Entra(codigo, D_.Nombre)); pega = ""; V.Construir(); }
        static void Sale() { var s = S; S = null; s?.Salir(); R?.Cerrar(); peli = null; Task.Delay(1500).ContinueWith(_ => { if (R == null) JuntosPeli.Limpia(); }); V.Construir(); }
        static void Busca() { using (var d = new OpenFileDialog { Title = "¿Qué vídeo?", Filter = "Vídeos|" + string.Join(";", Ext.Select(e => "*" + e)) + "|Todo|*.*" }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) V.Hacer(() => Elige(d.FileName)); }

        static void Construir()
        {
            int w = V.Ancho - 24, y = 6; V.Sitio = S == null ? pag : "sala"; if (S == null) { Fuera(w, y); return; }
            var La = S.La; V.T(La.Nombre == "" ? "Un vídeo" : La.Nombre, 6, y, w - 150, 24, 13, Color.White, true); V.T(La.Dur > 0 ? "Dura " + Util.Reloj(La.Dur) : "", w - 140, y + 3, 136, 20, 10, Vista.Gris); y += 34;
            if (S.Casa)
            {
                if (S.Estado == "abriendo") { V.T("Abriendo la sala… (la primera vez baja 3 MB)", 6, y + 8, w, 22, 10.5, Vista.Blanco); y += 44; }
                else { V.B("COPIAR EL CÓDIGO", 4, y, 220, 40, () => V.Copiar(S.Codigo, "Copiado. Pégaselo a tus amigos."), 10.5, true); V.T("Pásaselo a tus amigos por Discord o por donde sea.", 236, y + 11, w - 240, 20, 10, Vista.Gris); y += 52; }
            }
            else if (S.Estado == "buscando" || S.Estado == "abriendo") { V.T("Buscando la sala de tu amigo…", 6, y + 4, w, 22, 11, Vista.Ambar); y += 36; }
            else if (peli == null) { y = V.Parrafo("Elige tu copia de ese mismo vídeo. Si no lo tienes, pídele que te lo mande con «Mandar archivos».", 6, y, w, 10.5, Vista.Blanco) + 2; }
            // mi vídeo
            int x = 4; bool hace = mirando || R != null && R.Haciendo != ""; if (peli != null) { V.B(R == null ? "VER EL VÍDEO" : "IR AL VÍDEO", x, y, 160, 36, () => { if (R != null) { R.F.WindowState = R.F.WindowState == FormWindowState.Minimized ? FormWindowState.Normal : R.F.WindowState; R.F.Activate(); } else V.Hacer(Ver); }, 10, true); x += 168; }
            V.B(peli == null ? "ELEGIR MI VÍDEO" : "CAMBIAR DE VÍDEO", x, y, 180, 36, Busca, 9.5, peli == null); x += 188; if (S.Casa && peli != null) V.B("MANDARLES EL VÍDEO", x, y, 190, 36, () => { var r = peli.Ruta; if (!Lab.Prueba) Mandar.MostrarCon(new[] { r }); }, 9.5); y += 44;
            if (hace) { V.T(R != null && R.Haciendo != "" ? $"{R.Haciendo} tu vídeo…  {R.Va * 100:0} %" : "Mirando el vídeo…", 6, y, w, 20, 10, Vista.Ambar); y += 24; } if (R != null && R.Fallo != "") { V.T(R.Fallo, 6, y, w, 20, 10, Vista.Rojo); y += 24; }
            var yo = S.Gente.FirstOrDefault(p => p.Id == S.Yo); if (!S.Casa && yo != null && S.Cuadra(yo) == "otro") y = V.Parrafo($"Tu vídeo no es la misma versión: el tuyo dura {Util.Reloj(yo.Dur)} y el suyo {Util.Reloj(S.La.Dur)}. Se puede ver, pero si va corrido, muévelo con «Ajustar», en la ventana del vídeo.", 6, y, w, 10, Vista.Ambar);
            // la gente
            y += 6; var g = S.Gente; V.T(g.Count <= 1 ? "EN LA SALA: SOLO TÚ, DE MOMENTO" : "EN LA SALA: " + g.Count, 6, y, w, 20, 10, Vista.Acento, true); y += 24;
            foreach (var p in g) { var q = S.Cuadra(p); string e = p.Estado == "lista" ? q == "igual" || q == "" ? "listo" : q == "parece" ? "listo (dura lo mismo)" : "listo, pero es otra versión: dura " + Util.Reloj(p.Dur) : p.Estado == "preparando" ? "preparando su vídeo" : p.Estado == "cerrado" ? "ha cerrado el vídeo" : "eligiendo su vídeo"; V.T(p.Nombre + (p.Id == S.Yo ? " (tú)" : p.Casa ? " (quien invita)" : ""), 14, y, 290, 20, 10.5, Color.White, true); V.T(e, 310, y + 1, w - 314, 20, 10, p.Estado == "lista" ? q == "otro" ? Vista.Ambar : Vista.Verde : Vista.Gris); y += 24; }
            y += 8; if (S.Casa) { V.Si("Que todos puedan pausar y saltar", S.Todos, 4, y, 400, S.PonTodos); y += 38; } else if (!S.Todos) { V.T("Aquí solo puede pausar quien invita.", 6, y, w, 20, 10, Vista.Gris); y += 26; }
            V.B(S.Casa ? V.Pregunta("sal") ? "¿SEGURO? SE CIERRA PARA TODOS" : "CERRAR LA SALA" : "SALIR DE LA SALA", 4, y, S.Casa && V.Pregunta("sal") ? 270 : 180, 32, () => { if (S == null || !S.Casa || S.Gente.Count <= 1 || V.Seguro("sal")) Sale(); }, 9);
        }
        static void Fuera(int w, int y)
        {
            V.Fila(new[] { ("i", "INVITAR"), ("e", "ME HAN INVITADO") }, pag, 4, y, 190, v => pag = v, 34); y += 50; V.T("Tu nombre, para tus amigos:", 6, y + 6, 200, 20, 10, Vista.Blanco); V.Caja("nombre", D_.Nombre, "Cómo te llaman", 212, y, 230, 24, t => D_.Nombre = t); y += 46;
            if (pag == "i")
            {
                V.B(mirando ? "MIRÁNDOLO…" : "ELEGIR EL VÍDEO", 4, y, 220, 42, Busca, 11, true, mirando); V.T("o suéltalo aquí encima", 238, y + 12, 260, 20, 10, Vista.Gris); y += 58;
                y = V.Parrafo("1.  Elige el vídeo que vais a ver: una película, un capítulo, un clip…\n2.  Copia el código y pásaselo a tus amigos.\n3.  Cada uno pone su copia del mismo vídeo. Si alguien no la tiene, se la mandas desde aquí.\n4.  Dale a seguir. Si uno pausa o salta, se pausa o salta para todos.", 6, y, w, 10.5, Vista.Blanco) + 6;
            }
            else
            {
                var c = Sala.LeeCodigo(pega); V.Caja("codigo", pega, "Pega aquí el código que te ha pasado", 4, y, 440, 2000, t => { bool a = Sala.LeeCodigo(pega) != null; pega = t; if (a != (Sala.LeeCodigo(t) != null)) V.F.BeginInvoke((Action)V.Construir); }, t => V.Hacer(() => { Entra(pega); return Task.FromResult(0); })); V.B("PEGAR", 452, y, 90, 30, () => { try { pega = Lab.Prueba ? pega : Clipboard.GetText(); } catch { } if (Sala.LeeCodigo(pega) == null) V.Di(Mandar.Leer(pega) != null ? "Ese código es de «Mandar archivos»." : "Eso no es un código para ver juntos.", true); V.Construir(); }, 9); y += 42;
                if (c != null) { V.T("Te invitan a ver  «" + (c.Value.nombre == "" ? "un vídeo" : c.Value.nombre) + "»", 6, y + 8, w - 170, 24, 11, Color.White, true); V.B("ENTRAR", 500, y, 150, 38, () => V.Hacer(() => { Entra(pega); return Task.FromResult(0); }), 10.5, true); y += 52; }
                y = V.Parrafo("Entra en la sala y pon tu copia del mismo vídeo. Tu amigo tiene que tener su c00lgui abierto.", 6, y, w, 10.5, Vista.Blanco) + 6;
            }
            y = V.Parrafo("Hasta 13 personas. Quien tenga el código puede entrar mientras la sala esté abierta y, al ir directo, tus amigos podrían ver tu dirección de internet: pásalo solo a gente de confianza.", 6, y, w, 9.5, Vista.Gris);
            if (Environment.GetEnvironmentVariable("EXE_MAN_LOCAL") != "1" && !File.Exists(Path.Combine(Sala.Dir, "dumbpipe.exe"))) V.Parrafo("La primera vez, Windows puede preguntar si deja que «dumbpipe» use la red. Dile que sí: es lo que os une.", 6, y, w, 9.5, Vista.Ambar);
        }
    }
}
