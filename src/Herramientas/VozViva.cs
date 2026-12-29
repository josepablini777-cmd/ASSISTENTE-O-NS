// =====================================================================
//  TU VOZ EN DIRECTO (27/12/2026; botón c00lgui:vozviva): micro -> voz elegida -> cable virtual; en Discord o en el juego se elige el micro de ese cable. Apagada de serie; nunca se enciende sola al abrir c00lgui.
//  No instala nada: usa el cable que haya (Cables: el de Steam, VB-Cable, Voicemeeter). Las voces y las cuentas, en Nucleo\VozEfectos.cs. No graba ni guarda nada de lo que se dice.
//  Si no hay cable, se puede probar igual con OÍRME.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Exe
{
    public static class VozViva
    {
        public class Datos { public string Voz = "chica", Micro = "", Salida = "", Cat = "personas"; public int Semis, Volumen = 100, Puerta = 2; public bool Oirme, Limpia = true, Ruido; public List<string> Favs = new List<string>(); }
        static Datos d; public static Datos D_ => d ??= Almacen.Leer<Datos>("vozviva.json"); static void Guarda() => Almacen.Guardar("vozviva.json", D_);
        public static readonly Vista V = new Vista("Tu voz en directo", 640, 620, Construir) { AlEsconder = VozMias.CerrarTodo, Pie = () => Viva ? "" : "Está apagada: tu micro va como siempre." };
        // ---- el sonido ----
        static Oreja oreja; static Altavoz sale, cascos; static Tubo tSale, tCascos; static volatile VozEfectos fx; static double baja = 1; static int aguanta; static readonly float[] m = new float[96000]; static double nivel, puerta; static VozEfectos hp; public static bool Viva => oreja != null; public static bool Normal { get; private set; } public static double Nivel => nivel; static Timer reloj; static Lienzo barra;
        /// los cables que se conocen: cómo se llama su altavoz y qué micro hay que elegir en Discord
        static readonly (string altavoz, string micro)[] Cables = { ("CABLE Input", "CABLE Output"), ("VoiceMeeter Input", "Voicemeeter Out"), ("Voicemeeter In", "Voicemeeter Out"), ("Steam Streaming Microphone", "Steam Streaming Microphone"), ("Virtual Audio Cable", "Virtual Audio Cable"), ("Virtual Cable", "Virtual Cable") };
        public static Func<bool, List<(string id, string nombre)>> PruebaAparatos; static List<(string id, string nombre)> Aparatos(bool alt) => PruebaAparatos != null ? PruebaAparatos(alt) : Altavoz.Lista(alt);
        static bool EsCable(string n) => Cables.Any(c => n.IndexOf(c.altavoz, StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf(c.micro, StringComparison.OrdinalIgnoreCase) >= 0);
        static List<(string id, string nombre)> cables = new List<(string, string)>(), micros = new List<(string, string)>(); static void Mira() { oidos = null; cables = Aparatos(true).Where(a => EsCable(a.nombre)).OrderBy(a => { int i = Array.FindIndex(Cables, c => a.nombre.IndexOf(c.altavoz, StringComparison.OrdinalIgnoreCase) >= 0); return i < 0 ? 99 : i; }).ToList(); micros = Aparatos(false).Where(a => !EsCable(a.nombre)).ToList(); }
        static string Cable => cables.Any(c => c.id == D_.Salida) ? D_.Salida : cables.FirstOrDefault().id ?? "";
        /// el micro que hay que elegir en Discord, con el nombre que le pone Windows
        // lo pregunta la botonera ocho veces por segundo mientras suena algo: la lista de aparatos vale 5 s
        static List<(string id, string nombre)> oidos; static int oidosDe; static List<(string id, string nombre)> Oidos() { var l = oidos; if (l != null && PruebaAparatos == null && unchecked(App.Ahora - oidosDe) < 5000) return l; l = Aparatos(false); oidosDe = App.Ahora; return oidos = l; }
        public static string MicroDiscord() { var n = cables.FirstOrDefault(c => c.id == Cable).nombre; if (n == null) return ""; var q = Cables.FirstOrDefault(c => n.IndexOf(c.altavoz, StringComparison.OrdinalIgnoreCase) >= 0).micro ?? ""; return Oidos().Select(a => a.nombre).FirstOrDefault(x => q != "" && x.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ?? q; }
        static void NuevaVoz() => fx = new VozEfectos(Normal ? null : VozLista.De(D_.Voz), Normal ? 0 : D_.Semis);
        /// el micro nunca puede ser el propio cable: se oiría a sí mismo sin parar
        static string Micro_ { get { var v = MiMicro.Vale(); return micros.Any(x => x.id == v) ? v : ""; } }
        /// han elegido otro micro: si está encendida, se engancha a él
        public static void OtroMicroYa() { if (D_.Micro != "") { D_.Micro = ""; Guarda(); } if (Viva) { bool n = Normal; Apagar(); if (n) EncenderNormal(); else Encender(); } if (V.SeVe) V.Construir(); }
        /// el micro de verdad de la persona, nunca el cable. null = no hay ninguno
        public static string MicroBueno() { Mira(); if (micros.Count == 0) return null; var mi = Micro_; return mi != "" || PruebaAparatos == null && MicroDeSiempreVale() ? mi : micros[0].id; }
        /// otro micro distinto (karaoke de dos). null = solo hay uno
        public static string OtroMicro(string mi) { Mira(); if (mi == "") { object enu = null; GrabaSonido.IMMDevice dev = null; try { enu = new GrabaSonido.MMDeviceEnumerator(); if (((GrabaSonido.IMMDeviceEnumerator)enu).GetDefaultAudioEndpoint(1, 0, out dev) >= 0) dev.GetId(out mi); } catch (Exception ex) { App.Log("otro micro", ex); } finally { if (dev != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(dev); if (enu != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(enu); } } return micros.Where(m => m.id != mi).Select(m => m.id).FirstOrDefault(); }
        public static void Encender()
        {
            if (Viva) return; Mira(); if (micros.Count == 0) { V.Di("No encuentro ningún micro enchufado.", true); return; } if (Cable == "" && !D_.Oirme) { V.Di("No hay cable virtual. Mira el paso 1, o enciende OÍRME para probar.", true); return; }
            Normal = false; NuevaVoz(); hp = new VozEfectos(new VozLista.Voz { Pasos = new object[] { new object[] { "hp", 80 } } }); puerta = 0; PonRuido(); tSale = tCascos = null; string mi = Micro_; if (mi == "") { mi = micros[0].id; var de = Aparatos(false); if (PruebaAparatos == null && MicroDeSiempreVale()) mi = ""; }
            if (Cable != "") { var mc = MicroDiscord(); mc = Aparatos(false).FirstOrDefault(a => a.nombre == mc).id; baja = mc == null ? 1 : Compensa(mc); tSale = new Tubo(9600); sale = new Altavoz((b, n) => Dar(tSale, b, n), Cable, 40, baja); } PonerCascos(); oreja = new Oreja(Llega, mi); reloj ??= Hace(); reloj.Start(); Teclas.Poner();
        }
        public const string FaltaCable = "Hace falta un «cable virtual»: ábrelo en Tu voz en directo > PONERLO EN DISCORD.";
        /// el cable, y cuánto hay que bajarle, para quien no tiene micro
        public static (string id, double baja) CableSolo() { Mira(); if (Cable == "") return ("", 1); var mc = MicroDiscord(); mc = Aparatos(false).FirstOrDefault(a => a.nombre == mc).id; return (Cable, mc == null || Lab.Prueba ? 1 : Compensa(mc)); }
        /// solo pasar el micro, con tu voz de siempre (lo usa la botonera). "" = encendida; si no, por qué no
        public static string EncenderNormal() { if (!Viva) { Mira(); if (micros.Count == 0) return "No encuentro ningún micro enchufado."; if (Cable == "") return FaltaCable; Encender(); Normal = true; NuevaVoz(); } return ""; }
        /// el micro del cable puede venir con el volumen subidísimo (el de Steam, +30 dB: ×32, y saturaba todo): se lee y se manda más bajo. No se cambia nada de Windows
        public static double Compensa(string microId)
        {
            GrabaSonido.IMMDevice dev = null; object o = null; try { Altavoz.Ok(((Altavoz.IEnu2)new GrabaSonido.MMDeviceEnumerator()).GetDevice(microId, out dev)); var iid = typeof(VolumenPc.IAudioEndpointVolume).GUID; Altavoz.Ok(dev.Activate(ref iid, 23, IntPtr.Zero, out o)); var v = (VolumenPc.IAudioEndpointVolume)o; Altavoz.Ok(v.GetMasterVolumeLevel(out float db)); return db <= 0 ? 1 : Math.Max(0.01, Math.Pow(10, -db / 20)); }
            catch (Exception ex) { App.Log("volumen del cable", ex); return 1; } finally { foreach (var x in new[] { o, dev }) if (x != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(x); }
        }
        static bool MicroDeSiempreVale() { try { var enu = (GrabaSonido.IMMDeviceEnumerator)new GrabaSonido.MMDeviceEnumerator(); if (enu.GetDefaultAudioEndpoint(1, 0, out var dev) < 0) return false; dev.GetId(out var id); return micros.Any(x => x.id == id); } catch { return false; } }
        static void PonerCascos() { if (D_.Oirme && cascos == null) { tCascos = new Tubo(9600); cascos = new Altavoz((b, n) => Dar(tCascos, b, n), "", 40); } else if (!D_.Oirme && cascos != null) { tCascos = null; cascos.Parar(); cascos = null; } }
        public static void Apagar() { bool estaba = Viva; oreja?.Parar(); oreja = null; sale?.Parar(); sale = null; cascos?.Parar(); cascos = null; tSale = tCascos = null; nivel = 0; reloj?.Stop(); if (estaba) Teclas.Poner(); }
        static Timer Hace() { var t = new Timer { Interval = 60 }; string antes = ""; t.Tick += (s, e) => { barra?.Invalidate(); var er = oreja?.Error is string a && a != "" ? "No puedo oír tu micro. Mira que esté enchufado y que Windows deje usarlo." : sale?.Error is string b && b != "" ? "No puedo mandar la voz al cable. Prueba a apagar y encender." : ""; if (er != antes) { antes = er; V.Di(er, er != ""); } }; return t; }
        /// da lo que haya; si se acumula (los dos relojes no van exactos), se salta un poco para no ir tarde
        static void Dar(Tubo t, short[] b, int n) { if (t == null) { Array.Clear(b, 0, n * 2); return; } if (t.Hay > n + 2880) { var x = new short[(t.Hay - n - 960) * 2]; t.Sacar(x, x.Length / 2); } t.Sacar(b, n); }
        /// quitar el ruido con la red (Nucleo\QuitaRuido.cs). Si el modelo no está o está roto, el micro va como siempre
        static volatile QuitaRuido rui; static void PonRuido() { if (!D_.Ruido) { rui = null; return; } try { rui = new QuitaRuido(System.IO.Path.Combine(App.Ruta("editor"), "ia", "sh.rnnn")); } catch (Exception ex) { App.Log("quitar el ruido", ex); rui = null; V.Di("No encuentro la IA que quita el ruido (carpeta editor).", true); } }
        /// otro igual para «¿cómo sueno?» (cada uno lleva su memoria); null si está apagado
        internal static QuitaRuido OtroQuita() { if (!D_.Ruido) return null; try { return new QuitaRuido(System.IO.Path.Combine(App.Ruta("editor"), "ia", "sh.rnnn")); } catch { return null; } }
        /// lo que llega del micro. Público para la prueba
        public static void Llega(short[] b, int n)
        {
            var f = fx; if (f == null || n * 2 > b.Length || n > m.Length) return; double s = 0; for (int i = 0; i < n; i++) m[i] = (b[i * 2] + b[i * 2 + 1]) / 65536f; hp?.Va(m, n); rui?.Va(m, n); for (int i = 0; i < n; i++) s += m[i] * m[i]; double r = Math.Sqrt(s / Math.Max(1, n)); nivel = Math.Max(r, nivel * 0.8);
            // con tu voz de siempre (la botonera) no se calla nada: se comía lo flojito y los finales. Con otra voz, aguanta 0,3 s antes de callar (29/12)
            if (D_.Limpia && !Normal) { double lim = 0.0015 * Math.Pow(2, D_.Puerta); aguanta = nivel > lim ? 14400 : Math.Max(0, aguanta - n); double va = aguanta > 0 ? 1 : 0; for (int i = 0; i < n; i++) { puerta += (va - puerta) * (va > puerta ? 0.01 : 0.0004); m[i] *= (float)puerta; } }
            f.Va(m, n); float v = D_.Volumen / 100f; for (int i = 0; i < n; i++) { int q = (int)(Math.Max(-1f, Math.Min(1f, m[i] * v)) * 32767); b[i * 2] = b[i * 2 + 1] = (short)q; } tCascos?.Meter(b, n); if (tSale != null) { Botonera.Suyos(b, n); tSale?.Meter(b, n); }
        }
        /// la tecla: tu voz de verdad o la elegida
        public static void Alternar() { Normal = !Normal; NuevaVoz(); if (!Lab.Prueba) Avisito.Poner("TU VOZ", Normal ? "La tuya de verdad" : VozLista.De(D_.Voz)?.Nombre ?? "", "", null); if (V.SeVe) V.Construir(); }
        public static void Mostrar() { Mira(); V.Mostrar(); }
        public static void CerrarTodo() { VozMias.CerrarTodo(); Apagar(); V.Cerrar(); }

        internal static void Pon(string id) { D_.Voz = id; Normal = false; NuevaVoz(); Guarda(); VozMias.Otra(); V.Construir(); }
        /// mientras se arrastra una barra de «tus voces»
        internal static void Refresca() { if (!Normal) NuevaVoz(); }
        internal static void Construir()
        {
            int w = V.Ancho - 24, y = 4; var voz = VozLista.De(D_.Voz);
            V.B(Viva ? "APAGAR" : "ENCENDER", 4, y, 150, 40, () => { if (Viva) Apagar(); else Encender(); V.Construir(); }, 12, Viva); V.T(Viva ? Normal ? "Ahora sale tu voz de verdad" : "Ahora suenas como: " + voz?.Nombre : "Elige una voz y enciéndela", 166, y + 2, w - 170, 20, 11, Viva && !Normal ? Vista.Verde : Vista.Blanco, true);
            barra = V.Pinta(168, y + 26, w - 180, 10, g => { using (var b = new System.Drawing.SolidBrush(Tema.TC(45))) g.FillRectangle(b, 0, 0, w - 180, 8); double q = Math.Min(1, Math.Pow(nivel * 3, 0.5)); if (q > 0.01) using (var b = new System.Drawing.SolidBrush(q > 0.95 ? Vista.Rojo : Vista.Verde)) g.FillRectangle(b, 0, 0, (float)((w - 180) * q), 8); }); y += 52;
            V.B("LAS VOCES", 4, y, 130, 28, () => { V.Sitio = ""; V.Construir(); }, 9, V.Sitio == "" || V.Sitio == "mia"); V.B("PONERLO EN DISCORD", 140, y, 190, 28, () => { V.Sitio = "como"; Mira(); V.Construir(); }, 9, V.Sitio == "como"); V.B("AJUSTES", 336, y, 110, 28, () => { V.Sitio = "ajustes"; Mira(); V.Construir(); }, 9, V.Sitio == "ajustes"); if (Viva) V.B(Normal ? "PONER LA VOZ" : "MI VOZ NORMAL", 452, y, w - 452, 28, Alternar, 8.5); y += 40;
            if (V.Sitio == "mia") VozMias.Editor(y, w); else if (V.Sitio == "como") Como(y, w); else if (V.Sitio == "ajustes") Ajusta(y, w); else Voces(y, w);
        }
        static void Voces(int y, int w)
        {
            var cats = new List<(string id, string n)>(VozLista.Cats); if (D_.Favs.Count > 0) cats.Insert(0, ("favs", "♥ MÍAS")); cats.Add(("mias", "LAS TUYAS")); int x = 4; foreach (var (id, n) in cats) { var i = id; int an = 26 + n.Length * 8; if (x + an > w) { x = 4; y += 32; } V.B(n, x, y, an, 26, () => { D_.Cat = i; Guarda(); V.Construir(); }, 8, D_.Cat == i); x += an + 5; } y += 38; if (D_.Cat == "mias") { y = VozMias.Lista(y, w) + 10; Abajo(y, w); return; }
            var l = D_.Cat == "favs" ? D_.Favs.Select(VozLista.De).Where(v => v != null).ToList() : VozLista.Todas.Where(v => v.Cat == D_.Cat).ToList(); int c = 0, bw = (w - 18) / 3; foreach (var v in l) { var q = v; int bx = 4 + c % 3 * (bw + 6), by = y + c / 3 * 40; V.B(v.Nombre, bx, by, bw - 34, 34, () => Pon(q.Id), 9, v.Id == D_.Voz); V.B(D_.Favs.Contains(v.Id) ? "♥" : "♡", bx + bw - 32, by, 30, 34, () => { if (!D_.Favs.Remove(q.Id)) D_.Favs.Add(q.Id); if (D_.Favs.Count == 0 && D_.Cat == "favs") D_.Cat = "personas"; Guarda(); V.Construir(); }, 10, D_.Favs.Contains(v.Id)); c++; } y += (c + 2) / 3 * 40 + 10; Abajo(y, w);
        }
        static void Abajo(int y, int w)
        {
            VozMias.Probador(y, w); y += 44;
            V.T("MÁS GRAVE O MÁS AGUDA", 6, y, 220, 20, 9, Vista.Gris, true); V.B("−", 230, y - 4, 36, 28, () => Tono(-1), 12); V.T(D_.Semis == 0 ? "como viene" : (D_.Semis > 0 ? "+" : "") + D_.Semis, 272, y, 100, 20, 10, Vista.Blanco, true); V.B("+", 376, y - 4, 36, 28, () => Tono(1), 12); y += 36; V.Si("Oírme en los cascos (con altavoces pitaría)", D_.Oirme, 4, y, 380, on => { D_.Oirme = on; Guarda(); if (Viva) PonerCascos(); }); V.Si("Quitar el ruido con IA: ventilador, teclado, calle… (vale también con tu voz normal)", D_.Ruido, 4, y + 34, 600, on => { D_.Ruido = on; Guarda(); if (Viva) PonRuido(); VozMias.Otra(); });
        }
        static void Tono(int k) { D_.Semis = Math.Max(-12, Math.Min(12, D_.Semis + k)); NuevaVoz(); Guarda(); VozMias.Otra(); V.Construir(); }
        static void Como(int y, int w)
        {
            var cab = cables.FirstOrDefault(c => c.id == Cable).nombre; void P(string n, string t, bool ok) { V.T(n, 6, y, 30, 30, 18, Vista.Acento, true); y = V.Parrafo(t, 40, y + 3, w - 44, 10.5, ok ? Vista.Verde : Vista.Blanco) + 4; }
            if (cab != null) P("1", "El cable virtual ya lo tienes: «" + cab + "». No hay que instalar nada.", true); else { P("1", "Hace falta un «cable virtual»: un micro de mentira por donde sale tu voz cambiada. El más conocido es VB-Cable, gratis. Se instala una vez y hay que reiniciar el PC.", false); V.B("ABRIR SU WEB", 40, y, 150, 28, () => Vista.Abrir("https://vb-audio.com/Cable/"), 9); V.B("YA LO TENGO", 196, y, 150, 28, () => { Mira(); V.Di(cables.Count > 0 ? "¡Ahí está!" : "Sigo sin verlo. ¿Has reiniciado?", cables.Count == 0); V.Construir(); }, 9); y += 40; }
            P("2", "Aquí, elige una voz y dale a ENCENDER." + (Viva ? " Ya está encendida." : ""), Viva); P("3", "En Discord: Ajustes > Voz y vídeo > Dispositivo de entrada, y elige:", false); var mi = MicroDiscord(); y = V.Parrafo(mi == "" ? "(saldrá aquí cuando haya cable)" : mi, 40, y, w - 44, 12, Vista.Acento, true) + 4;
            y = V.Parrafo("En un juego es igual: en sus ajustes de voz, ese mismo micro. Si a tus amigos les llega entrecortada, quita en Discord la «supresión de ruido»: cree que las voces raras son ruido.", 40, y, w - 44, 9.5, Vista.Gris) + 4; y = V.Parrafo("Al terminar, vuelve a elegir tu micro de siempre en Discord: con esto apagado, por el cable no sale nada.", 40, y, w - 44, 9.5, Vista.Ambar);
        }
        static void Ajusta(int y, int w)
        {
            void Otra() { bool v = Viva; if (v) { Apagar(); Encender(); } Guarda(); V.Construir(); }
            V.T("TU MICRO", 6, y, 300, 20, 9, Vista.Gris, true); y += 22; V.Mete(MiMicro.Boton(4, y, w - 8, 30, 9)); y += 40;
            if (cables.Count > 1) { V.T("POR QUÉ CABLE SALE", 6, y, 300, 20, 9, Vista.Gris, true); y += 22; foreach (var (id, n) in cables) { var i = id; V.B(n, 4, y, w - 8, 28, () => { D_.Salida = i; Otra(); }, 9, Cable == id); y += 32; } y += 6; }
            V.T("VOLUMEN", 6, y + 4, 90, 20, 9, Vista.Gris, true); V.Fila(new[] { ("60", "BAJO"), ("100", "NORMAL"), ("150", "ALTO"), ("220", "MUY ALTO") }, D_.Volumen + "", 110, y, 100, v => { D_.Volumen = int.Parse(v); Guarda(); }); y += 40;
            V.Si("Callar el ruido de fondo cuando no hablo", D_.Limpia, 4, y, 400, on => { D_.Limpia = on; Guarda(); V.Construir(); }); y += 36; if (D_.Limpia) { V.T("CUÁNTO", 6, y + 4, 90, 20, 9, Vista.Gris, true); V.Fila(new[] { ("1", "POCO"), ("2", "NORMAL"), ("4", "MUCHO") }, D_.Puerta + "", 110, y, 100, v => { D_.Puerta = int.Parse(v); Guarda(); }); y += 40; }
            var te = Teclas.Todas.First(t => t.Clave == "vozviva"); V.T("Tecla: tu voz normal o la cambiada", 6, y + 4, 270, 20, 10, Vista.Blanco); V.T(Teclas.Bonita(Teclas.Leer(te)), 280, y + 4, 150, 20, 10, Vista.Acento, true); V.B("CAMBIARLA", 440, y, 110, 28, () => VentanaAjustes.Mostrar("teclas"), 8.5); y += 34; V.Parrafo("Solo funciona con la voz encendida. Tu voz no se guarda ni sale de tu PC: solo va al cable.", 6, y, w - 10, 9, Vista.Gris);
        }
    }
}
