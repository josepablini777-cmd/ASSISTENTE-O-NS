// La parte de ENCOGER JUEGOS de la ventana «Mi disco» (el trabajo, en Nucleo\Encoger.cs, que explica las reglas).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Exe
{
    public static partial class MiDisco
    {
        static bool encoger; static readonly List<Encoger.Ficha> fichas = new List<Encoger.Ficha>(); static CancellationTokenSource miraEnc; static Encoger.Marcha marcha; static int vezEnc;
        public static bool MirandoEnc => miraEnc != null; public static Encoger.Marcha Marcha => marcha; public static IReadOnlyList<Encoger.Ficha> Fichas => fichas;
        static void VerEncoger(bool si) { encoger = si; Construir(); lista.AutoScrollPosition = System.Drawing.Point.Empty; if (si && fichas.Count == 0 && miraEnc == null) _ = MirarEnc(); }
        static void OlvidaEnc() { miraEnc?.Cancel(); if (marcha == null) fichas.Clear(); }
        static Task<T> Hilo<T>(Func<T> f) { var fin = new TaskCompletionSource<T>(); new Thread(() => { try { fin.SetResult(f()); } catch (OperationCanceledException) { fin.SetCanceled(); } catch (Exception ex) { fin.SetException(ex); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start(); return fin.Task; }
        static async Task MirarEnc()
        {
            if (Res == null || Mirando || marcha != null) return; var c = miraEnc = new CancellationTokenSource(); fichas.Clear();
            fichas.AddRange(Res.Juegos.Where(j => !j.Programa && j.Tam >= (Disco.Prueba ? 0 : 500L << 20)).Select(j => new Encoger.Ficha { J = j })); Construir();
            try { for (int i = 0; i < fichas.Count; i++) { var j = fichas[i].J; Encoger.Ficha f; try { f = await Hilo(() => Encoger.Mirar(j, c.Token)); } catch (OperationCanceledException) { throw; } catch (Exception ex) { App.Log("encoger mirar", ex); f = new Encoger.Ficha { J = j, Mirado = true, No = "no he podido mirarlo" }; } if (c.IsCancellationRequested) break; fichas[i] = f; if (encoger && Pestana == "juegos") Construir(); } }
            catch (OperationCanceledException) { } finally { if (miraEnc == c) miraEnc = null; if (c.IsCancellationRequested) fichas.Clear(); Construir(); }
        }
        static async Task HacerEnc(Encoger.Ficha f, bool deshacer)
        {
            if (marcha != null || miraEnc != null || borrando) return; var m = marcha = new Encoger.Marcha { F = f, Deshacer = deshacer }; msg = ""; Construir(); lista.AutoScrollPosition = System.Drawing.Point.Empty; Encoger.Ficha n = f;
            try { n = await Hilo(() => Encoger.Hacer(m)); } catch (Exception ex) { App.Log("encoger", ex); m.Fallo = "Windows no me ha dejado: " + ex.Message; }
            bool parado = m.Corta.IsCancellationRequested; marcha = null; int i = fichas.FindIndex(x => x.J == f.J); if (i >= 0) fichas[i] = n; if (Res != null) { Disco.Ajusta(Res, f.J, n.Ganado - f.Ganado); Libre(); }
            var hay = deshacer ? $"{f.J.Nombre} vuelve a estar como antes." : m.Gana > 0 ? $"{f.J.Nombre} ocupa {Util.Tam(m.Gana)} menos. Se juega igual." : "No se ha ganado nada."; if (m.Saltados > 0 && m.Fallo == "" && !parado) hay += m.Saltados == 1 ? " Un archivo no se ha dejado." : $" {m.Saltados} archivos no se han dejado.";
            Decir(m.Fallo != "" ? m.Fallo : parado ? "Parado. " + (deshacer ? "Lo que falta sigue encogido." : "Lo que ya estaba hecho se queda encogido.") : hay, m.Fallo != "", 25000); Construir();
            if (m.Fallo == "" && !parado && (!Viva || !Ventana.Visible)) Bandeja.Globo("Mi disco: " + hay); var p = App.Panel; if (m.Fallo == "" && !parado && p != null && !p.Escondido && !p.Ocupado) p.Decir(hay);
        }
        static string SubMarcha() { var m = marcha; return m.Corta.IsCancellationRequested ? "Parando: acabo el archivo que tengo a medias…" : m.Espera != "" ? "En pausa: " + m.Espera : $"{m.Parte * 100:0} %" + (m.Deshacer ? "" : $"  ·  {Util.Tam(Math.Max(0, m.Gana))} ganados") + "  ·  puedes seguir usando el PC"; }
        static void TicEnc() { if (marcha == null || !encoger || Pestana != "juegos" || lista.Filas.Count == 0) return; lista.Filas[0].Sub = SubMarcha(); lista.Filas[0].Parte = marcha.Parte; if (++vezEnc % 2 == 0) lista.Invalidate(); }
        static void FilasEnc(List<Fila> l)
        {
            var m = marcha; if (m != null) l.Add(new Fila { T = (m.Deshacer ? "Dejando como estaba: " : "Encogiendo: ") + m.F.J.Nombre, Sub = SubMarcha(), Parte = m.Parte, Col = Verde, Boton = "PARAR", Hacer = () => m.Corta.Cancel() });
            bool libre = m == null && miraEnc == null; var q = fichas.Where(f => m == null || f != m.F).ToList();
            var si = q.Where(f => f.Mirado && f.No == "" && f.Merece).OrderByDescending(f => f.Puede).ToList(); var ya = q.Where(f => f.Mirado && f.Ganado > 0).OrderByDescending(f => f.Ganado).ToList(); var va = q.Count(f => !f.Mirado);
            if (va > 0) l.Add(new Fila { T = "Probando cuánto se puede encoger cada juego…", Sub = $"Quedan {va}. Solo leo unos trocitos, no cambio nada" });
            if (si.Count > 0) { l.Add(new Fila { Cab = true, T = $"SE PUEDEN ENCOGER  ·  GANARÍAS UNOS {Util.Tam(si.Sum(f => f.Puede))}  ·  se juegan igual y se puede deshacer" }); foreach (var f in si) { var ff = f; l.Add(new Fila { T = f.J.Nombre, Sub = $"ocupa {Util.Tam(f.Ocupa)}  ·  se quedaría en unos {Util.Tam(f.Ocupa - f.Puede)}" + (f.Ganado > 0 ? "  ·  queda una parte sin encoger" : ""), Tam = f.Puede, Parte = f.Puede / (double)Math.Max(1, f.Ocupa), Col = Verde, Boton = !libre ? null : f.Ganado > 0 ? "REPETIR" : "ENCOGER", Hacer = () => _ = HacerEnc(ff, false) }); } }
            if (ya.Count > 0) { l.Add(new Fila { Cab = true, T = $"ENCOGIDOS  ·  HAS GANADO {Util.Tam(ya.Sum(f => f.Ganado))}" }); foreach (var f in ya) { var ff = f; l.Add(new Fila { T = f.J.Nombre, Sub = $"ocupa {Util.Tam(f.Ocupa)} en vez de {Util.Tam(f.Tam)}", Tam = f.Ganado, Parte = f.Ganado / (double)Math.Max(1, f.Tam), Col = CPro, Boton = libre ? "DESHACER" : null, Hacer = () => _ = HacerEnc(ff, true) }); } }
            var ap = q.Where(f => f.Mirado && f.No == "" && !f.Merece && f.Ganado == 0).ToList(); if (ap.Count > 0) { l.Add(new Fila { Cab = true, T = "YA VIENEN APRETADOS  ·  no se ganaría casi nada" }); foreach (var f in ap) l.Add(new Fila { T = f.J.Nombre, Sub = "ocupa " + Util.Tam(f.Tam) }); }
            var no = q.Where(f => f.Mirado && f.No != "").ToList(); if (no.Count > 0) { l.Add(new Fila { Cab = true, T = "ESTOS NO LOS TOCO" }); foreach (var f in no) l.Add(new Fila { T = f.J.Nombre, Sub = f.No }); }
            if (fichas.Count == 0 && miraEnc == null) l.Add(new Fila { T = "No he encontrado juegos grandes en este disco." });
        }
    }
}
