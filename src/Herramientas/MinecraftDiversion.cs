// =====================================================================
//  Las páginas DIVERSIÓN y RÉCORDS del servidor de Minecraft, y los plugins y mods de un clic (27/12/2026, «métele más extras»).
//  Lo que hace cada botón está en Nucleo\McJuegos.cs. Uno de un clic nuevo = una línea en UnClic (con el id de Modrinth).
//  A propósito no están los que abren puertas en el PC (mapas en una web, chat de voz): sacan el aviso del cortafuegos.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Minecraft
    {
        static bool Encendido(McServidor s) { if (s.Estado == "encendido") return true; Di("Enciende antes el servidor.", true); return false; }
        static void VDiversion(McServidor s)
        {
            var f = s.F; bool on = s.Estado == "encendido"; int y = 2, m = (CW - 8) / 2; const int al = 178;
            // para todos
            Carta(0, y, m, al, "PARA TODOS LOS QUE ESTÉN DENTRO"); int k = 0, an = (m - 30) / 2; void P(string t, Action a) { B(t, 12 + k % 2 * (an + 6), 36 + k / 2 * 34, an, 28, () => { if (!Encendido(s)) return; if (s.Dentro.Count == 0) { Di("Ahora mismo no hay nadie dentro.", true); return; } a(); }, 8, false, !on); k++; }
            P("REGALO SORPRESA", () => Di("Regalado: " + s.Regalo() + ".")); P("CUENTA ATRÁS", () => { s.CuentaAtras(); Di("5, 4, 3… en grande en su pantalla."); }); bool nueva = s.SabeDatos;
            P("CURAR A TODOS", () => { s.Manda(nueva ? "effect give @a minecraft:instant_health 1 10" : "effect @a 6 1 10"); s.Manda(nueva ? "effect give @a minecraft:saturation 2 10" : "effect @a 23 2 10"); Di("Curados y sin hambre."); });
            if (McWeb.Comparar(f.Mc, "1.9") >= 0) P("QUE BRILLEN 30 s", () => { s.Manda(nueva ? "effect give @a minecraft:glowing 30" : "effect @a 24 30"); Di("Se ven a través de las paredes."); }); P("30 NIVELES A TODOS", () => { s.Manda(nueva ? "experience add @a 30 levels" : "xp 30L @a"); Di("Hecho."); }); P("FUEGOS ARTIFICIALES", () => { s.Manda(nueva ? "execute at @a run summon minecraft:firework_rocket ~ ~1 ~" : "execute @a ~ ~ ~ summon " + (McWeb.Comparar(f.Mc, "1.11") >= 0 ? "fireworks_rocket" : "FireworksRocketEntity") + " ~ ~1 ~"); Di("¡Fiu!"); });
            if (s.Dentro.Count > 1) { T("REUNIRLOS CON", 12, 146, 110, 16, 8, Gris, true); int x0 = 124; foreach (var n in s.Dentro.Take(2)) { var q = n; B(q.Length > 11 ? q.Substring(0, 10) + "…" : q, x0, 140, 116, 28, () => { if (Encendido(s)) { s.Manda("tp @a " + q); Di("Todos con " + q + "."); } }, 8); x0 += 122; } }
            // los suyos
            Carta(m + 8, y, m, al, "TUS BOTONES"); k = 0; foreach (var b in f.Botones.ToList()) { var q = b; int bx = 12 + k % 2 * (an + 6), by = 36 + k / 2 * 34; B(q.N, bx, by, an - 30, 28, () => { if (Encendido(s)) { s.Manda(q.O); Di("Hecho: " + q.O); } }, 8, false, !on); B("✖", bx + an - 26, by, 26, 28, () => { f.Botones.Remove(q); s.Guardar(); Construir(); Di("Quitado."); }, 8); k++; }
            if (f.Botones.Count == 0) T("Haz un botón con la orden que quieras.\nPor ejemplo: SEMILLA y seed, o TRAMPA y summon creeper.", 12, 38, m - 24, 60, 9.5, Blanco);
            if (f.Botones.Count < 6)
            {
                TextBox n = null, o = null; Action mete = () => { var a = n.Text.Trim(); var b = o.Text.Trim().TrimStart('/'); if (a == "" || b == "") { Di("Pon un nombre y la orden.", true); return; } f.Botones.Add(new McBoton { N = a, O = b }); s.Guardar(); n.Text = o.Text = ""; Construir(); Di("Botón puesto."); };
                n = Caja("", "Nombre", 12, 140, 104, 16, null, mete); n.Name = "~bnombre"; o = Caja("", "Orden", 122, 140, m - 122 - 100, 200, null, mete); o.Name = "~borden"; B("AÑADIR", m - 92, 140, 80, 30, mete, 8.5, true);
            }
            Fuera_(); y += al + 8;
            // marcador
            Carta(0, y, CW, 112, "MARCADOR A LA DERECHA DE LA PANTALLA"); int x = 12; foreach (var (id, n) in new[] { ("", "NINGUNO") }.Concat(McServidor.Marcadores.Where(q => McWeb.Comparar(f.Mc, q.desde) >= 0).Select(q => (q.id, q.n)))) { var i = id; B(n, x, 36, 138, 28, () => { s.PonMarcador(i); Construir(); Di(i == "" ? "Quitado." : on ? "Puesto. Cuenta desde ahora." : "Saldrá al encenderlo."); }, 8, f.Marcador == id); x += 144; }
            if (!(s.TieneTab && f.TabPing)) Si("Las vidas de cada uno al pulsar el tabulador", f.VidasTab, 12, 72, 420, v => { s.PonVidas(v); Di(v ? on ? "Puesto. Sale cuando alguien pierda o gane vida." : "Saldrá al encenderlo." : "Quitado."); }); Fuera_(); y += 120;
            // tamaño
            var en = s.Dentro.Count > 0 ? Esta(s.Dentro, elegido) ? elegido : s.Dentro[0] : ""; bool bor = McWeb.Comparar(f.Mc, "1.8") >= 0; if (bor)
            {
                Carta(0, y, CW, 100, "TAMAÑO DEL MUNDO (en bloques, de lado a lado)"); x = 12; foreach (var (l, n) in new[] { (0, "SIN LÍMITE"), (500, "500"), (1000, "1.000"), (2500, "2.500"), (5000, "5.000"), (10000, "10.000") }) { var q = l; B(n, x, 36, 114, 28, () => { if (!Encendido(s)) return; if (q > 0 && en == "") { Di("Entra tú primero: el centro es donde estés.", true); return; } s.PonBorde(q, en); Construir(); Di(q == 0 ? "Sin límite." : "Puesto, con el centro donde está " + en + "."); }, 8.5, f.Borde == l, !on); x += 120; }
                T(en == "" ? "El centro es donde esté quien elijas en JUGADORES. Entra tú y ponte en medio." : "El centro será donde está " + en + " (en el mundo normal). Quien se quede fuera del límite pierde vida.", 12, 72, CW - 24, 18, 9, Gris); Fuera_(); y += 108;
            }
            // kit
            Carta(0, y, CW, 100, "REGALO PARA QUIEN ENTRA POR PRIMERA VEZ"); x = 12; foreach (var (id, n) in new[] { ("", "NADA") }.Concat(McServidor.Kits.Select(q => (q.id, q.n)))) { var i = id; B(n, x, 36, 138, 28, () => { f.Kit = i; s.Guardar(); Construir(); Di(i == "" ? "Quitado." : "Guardado. Se le da una vez a cada uno."); }, 8.5, f.Kit == id); x += 144; }
            var ki = McServidor.Kits.FirstOrDefault(q => q.id == f.Kit); T(ki.id == "comida" ? "32 panes y 16 filetes." : ki.id == "piedra" ? "Espada y herramientas de piedra, pan y antorchas." : ki.id == "hierro" ? "Espada, herramientas y armadura de hierro, filetes y antorchas." : ki.id == "diamante" ? "Espada, herramientas y armadura de diamante, manzanas de oro, filetes y antorchas." : "Para que no empiecen de cero. Estos kits también los puedes dar a mano en JUGADORES.", 12, 72, CW - 24, 18, 9, Gris); Fuera_(); y += 108;
            // anuncios
            Carta(0, y, CW, 158, "ANUNCIOS (uno por línea, salen por turnos en el chat)"); CajaM(f.Anuncios, 12, 34, CW - 24, 76, 1200, t => Pronto(() => { f.Anuncios = t; s.Guardar(); Di("Guardado."); })); x = 12; foreach (var (v, n) in new[] { (0, "NUNCA"), (5, "CADA 5 MIN"), (15, "CADA 15 MIN"), (30, "CADA MEDIA HORA"), (60, "CADA HORA") }) { var q = v; B(n, x, 118, 138, 28, () => { YaGuarda(); f.CadaAnuncio = q; s.Guardar(); Construir(); Di(q == 0 ? "Apagados." : s.LosAnuncios.Length == 0 ? "Escribe arriba lo que quieres que diga." : "Guardado. Solo si hay alguien dentro.", q > 0 && s.LosAnuncios.Length == 0); }, 8, f.CadaAnuncio == v); x += 144; }
            Fuera_();
        }

        // ================= récords =================
        static string mide = "horas";
        static readonly (string id, string n, Func<McRecord, double> v, Func<double, string> t)[] Medidas =
        {
            ("horas", "TIEMPO", r => r.Horas, v => v >= 1 ? v.ToString("0.0") + " h" : (v * 60).ToString("0") + " min"), ("muertes", "MUERTES", r => r.Muertes, v => v.ToString("0")), ("bichos", "BICHOS", r => r.Bichos, v => v.ToString("N0")),
            ("diamantes", "DIAMANTES", r => r.Diamantes, v => v.ToString("N0")), ("bloques", "BLOQUES PICADOS", r => r.Bloques, v => v.ToString("N0")), ("km", "KILÓMETROS", r => r.Km, v => v.ToString("0.0") + " km"), ("duelos", "DUELOS", r => r.Duelos, v => v.ToString("0")),
        };
        static void VRecords(McServidor s)
        {
            int x = 0, y = 2; foreach (var q in Medidas) { var i = q.id; int w = q.n.Length > 11 ? 132 : 98; B(q.n, x, y, w, 30, () => { mide = i; Construir(); }, 8, mide == i); x += w + 6; } y += 40; var me = Medidas.First(q => q.id == mide); List<McRecord> l; try { l = s.Records().OrderByDescending(me.v).ThenBy(r => r.Nombre).Take(30).ToList(); } catch (Exception ex) { App.Log("minecraft récords", ex); l = new List<McRecord>(); }
            if (l.Count == 0) { Carta(0, y, CW, 96, "TODAVÍA NO HAY NADA"); T("Aquí sale quién ha jugado más, quién ha muerto más, los diamantes de cada uno…\nEl juego lo apunta solo: aparece cuando alguien haya jugado un rato y se guarde el mundo.", 12, 36, CW - 24, 44, 10, Blanco); Fuera_(); return; }
            B("ACTUALIZAR", 0, y, 120, 28, async () => { if (s.Estado == "encendido") { s.Manda("save-all"); Di("Guardando el mundo para contar…"); await Task.Delay(1500); } if (vista == "servidor" && pest == "records") { Construir(); Di("Al día."); } }, 8.5);
            B("DECIRLO EN EL CHAT", 128, y, 170, 28, () => { if (!Encendido(s)) return; s.Manda("say " + Podio(me.n, l.Take(3).Select(r => (r.Nombre, me.t(me.v(r)))))); Di("Dicho."); }, 8.5, false, s.Estado != "encendido"); y += 38;
            double max = Math.Max(1e-9, me.v(l[0])); int n = 0; foreach (var r in l) { var q = r; int p = ++n; double v = me.v(q); Pinta(0, y, CW, 44, g => FilaRecord(g, q, p, v / max, me.t(v)), () => { elegido = q.Nombre; Ir("servidor", s, "gente"); }); y += 48; }
        }
        public static string Podio(string que, IEnumerable<(string n, string v)> l) => "Récords (" + que.ToLower() + "): " + string.Join(", ", l.Select((x, i) => (i + 1) + "º " + x.n + " " + x.v));
        static void FilaRecord(Graphics g, McRecord r, int p, double parte, string v)
        {
            using (var b = new SolidBrush(Papel)) g.FillRectangle(b, 0, 0, CW, 44); var c = p == 1 ? Color.FromArgb(255, 205, 70) : p == 2 ? Color.FromArgb(205, 212, 222) : p == 3 ? Color.FromArgb(215, 145, 90) : Gris; Escribe(g, p.ToString(), 14, c, 0, 12, 40, FontStyle.Bold, StringAlignment.Center); Cara(g, r.Nombre, r.Uuid, 44, 6, 32); Escribe(g, r.Nombre, 10.5, Color.White, 88, 14, 170, FontStyle.Bold);
            using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillRectangle(b, 264, 17, CW - 264 - 120, 10); using (var b = new SolidBrush(p <= 3 ? c : Tema.TC(255))) g.FillRectangle(b, 264, 17, (float)((CW - 264 - 120) * parte), 10); Escribe(g, v, 11, Color.White, CW - 112, 13, 100, FontStyle.Bold, StringAlignment.Far);
        }

        // ================= de un clic =================
        public static readonly (string id, string tipos, string n, string que)[] UnClic =
        {
            (McServidor.Essentials, "paper", "Casas y teletransporte", "/sethome guarda tu casa y /home te lleva. /tpa pide ir con otro. (EssentialsX)"),
            ("OhduvhIc", "paper fabric forge neoforge", "Picar la veta entera", "Picas un mineral y caen todos los que están pegados. (Veinminer)"),
            ("P1OZGk5p NpvuJQoq", "paper", "Que entren con otra versión", "Tus amigos entran aunque su Minecraft sea algo más nuevo o más viejo. (ViaVersion y ViaBackwards)"),
            ("Lu3KuzdV", "paper", "Saber quién lo ha roto", "Un admin escribe /co i, pincha un bloque y ve quién lo puso o lo quitó. (CoreProtect)"),
            ("1u6JkXh5", "paper fabric forge neoforge", "Construir a lo grande", "Rellena, copia y borra trozos enteros. Solo para admins. (WorldEdit)"),
            (Chunky, "paper fabric forge neoforge", "Mundo ya preparado", "Dibuja el mapa antes, para que no dé tirones al explorar. (Chunky)"),
            ("gvQqBUqZ", "fabric neoforge", "Que vaya más fluido", "El servidor trabaja menos y todo sigue igual. (Lithium)"),
        };
        const string Chunky = "fALzjamp"; static bool verClic = true;
        static int DeUnClic(McServidor s, int y)
        {
            var l = UnClic.Where(q => q.tipos.Split(' ').Contains(s.F.Tipo)).ToList(); if (l.Count == 0) return y; B((verClic ? "▼" : "▶") + "  LO MÁS ÚTIL, CON UN CLIC", 6, y, 250, 26, () => { verClic = !verClic; Construir(); }, 8.5); y += 34; if (!verClic) return y;
            foreach (var u in l)
            {
                var q = u; var ids = q.id.Split(' '); bool hay = ids.All(s.Tiene); Carta(6, y, CW - 12, 50); T(q.n, 12, 6, 460, 20, 10.5, Color.White, true); T(q.que, 12, 27, CW - 190, 18, 8.5, Gris);
                if (hay && q.id == Chunky && s.Estado == "encendido") B("PREPARARLO", CW - 156, 9, 134, 32, () => { s.Manda("chunky radius 1500"); s.Manda("chunky start"); Di("Preparando 1.500 bloques a la redonda. Tarda un rato: se ve en TERMINAL."); }, 8.5, true); else B(hay ? "✔ PUESTO" : "PONER", CW - 136, 9, 114, 32, hay ? null : (Action)(() => PonerClic(s, q.n, ids)), 8.5, !hay, hay); Fuera_(); y += 56;
            }
            return y + 4;
        }
        static void PonerClic(McServidor s, string nombre, string[] ids) => Hacer(async () =>
        {
            if (s.Haciendo != "") { Di("Espera a que acabe el de antes.", true); return; } try { foreach (var id in ids) if (!s.Tiene(id)) { await s.Poner(await McWeb.Proyecto(id)); if (id == McServidor.Essentials) s.EssentialsParaTodos(); } s.Haciendo = ""; Di("Puesto: " + nombre + (s.Vivo ? ". Apaga y enciende el servidor para que entre." : ".")); } finally { s.Haciendo = ""; Construir(); }
        });

        /// alguien ha entrado y la persona quería saberlo. Jugando no: ya sale en el chat del juego
        public static string UltimoAviso = "";
        public static void HaEntradoAlguien(McServidor s, string n) { UltimoAviso = n; if (McServidor.Prueba || SeVe && Este == s || Clips.Jugando || NoMolestar.Activo) return; Tarjeta.Poner(new Tarjeta.Datos { Titulo = n + " ha entrado", Texto = "En tu servidor de Minecraft\n" + s.F.Nombre, Ms = 7000, Botones = new (string, Action)[] { ("VERLO", () => { Mostrar(); elegido = n; Ir("servidor", s, "gente"); }) } }); }
    }
}
