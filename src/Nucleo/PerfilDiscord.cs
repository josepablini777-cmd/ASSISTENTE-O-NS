// =====================================================================
//  PERFIL DE DISCORD: «join the revolution c00lgui» mientras c00lgui está abierto y «Escuchando...» con lo que suena en Música.
//  Apagado de serie (PerfilActivo): lo ve toda la gente que ve tu perfil. Ajustes > Discord.
//  Cómo va: la app de Discord del PC escucha en una tubería (\\.\pipe\discord-ipc-0 a 9). Se le manda el número (Application ID, es público) de una
//  aplicación que la persona crea gratis en la web de Discord, y luego SET_ACTIVITY. Al cerrar la tubería, Discord lo quita solo.
//  No se usa ni se guarda ninguna contraseña, token o «secret»: PegarNumero solo acepta 17-20 cifras.
//  Solo se manda cuando cambia algo y como mucho cada 4 s (Discord admite unas 5 veces cada 20 s).
//  Letra.Ahora() solo se puede leer desde el hilo de la ventana: por eso lo mira un Timer y la tubería va en otro hilo.
//  El Discord de verdad solo se toca con DeVerdad = true (lo pone Programa.Main). En pruebas: EXE_PERFIL_TUBO = principio del nombre de una tubería de mentira.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Exe
{
    public static class PerfilDiscord
    {
        public const string Frase = "join the revolution c00lgui", Web = "https://discord.com/developers/applications", Boton = "Join the revolution", Descarga = "https://github.com/josepablini777-cmd/ASSISTENTE-O-NS/releases/latest";
        public static bool DeVerdad;
        static string Tubo => Environment.GetEnvironmentVariable("EXE_PERFIL_TUBO") ?? "";
        static bool Prueba => Tubo != "";
        /// apagado, falta (el número), buscando (Discord cerrado), puesto, numero (no existe), error
        public static string Estado => estado; static volatile string estado = "apagado";
        /// ms entre un envío y otro, y espera para volver a buscar Discord (las pruebas lo acortan)
        public static int Hueco = 4000, Reintento = 10000;

        class Acto { public string Clave = ""; public double Ini; public Dictionary<string, object> D; }
        static volatile Acto quiero; static System.Windows.Forms.Timer reloj; static CancellationTokenSource corta; static string conNumero = "";
        static readonly long abierto = Hora(); static int ultimaVez; static Acto ultima;
        static long Hora() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static bool NumeroBien(string t) => Regex.IsMatch(t ?? "", @"^\d{17,20}$");

        // ---------- encender y apagar (siempre desde el hilo de la ventana) ----------
        public static void AlArrancar() => Aplicar();
        public static void Aplicar()
        {
            string n = !App.Aj.PerfilActivo || !(DeVerdad || Prueba) ? "" : NumeroBien(App.Aj.PerfilId) ? App.Aj.PerfilId : "";
            if (n == "") { Parar(); estado = App.Aj.PerfilActivo ? "falta" : "apagado"; return; }
            Mirar();
            if (n == conNumero && corta != null) return;
            Parar(); conNumero = n; estado = "buscando"; var c = corta = new CancellationTokenSource(); Task.Run(() => Vida(n, c.Token));
            if (reloj == null) { reloj = new System.Windows.Forms.Timer { Interval = 1000 }; reloj.Tick += (s, e) => { try { Mirar(); } catch (Exception ex) { App.Log("perfil de Discord", ex); } }; }
            reloj.Start();
        }
        public static void Parar() { reloj?.Stop(); corta?.Cancel(); corta = null; conNumero = ""; }

        /// lo copiado en la web de Discord. Devuelve qué decirle a la persona
        public static string PegarNumero(string t)
        {
            t = (t ?? "").Trim(); if (t == "") return "No hay nada copiado. En la web de Discord, pulsa Copy.";
            if (!NumeroBien(t)) return "Eso no es el Application ID: son solo números (17 a 20).";
            App.Aj.PerfilId = t; App.Aj.PerfilActivo = true; App.Aj.Guardar(); Aplicar(); return "Número guardado.";
        }
        public static string EnCristiano()
        {
            switch (estado)
            {
                case "falta": return "Falta el número: sigue los pasos de abajo.";
                case "buscando": return "Esperando a que abras Discord (la app, no la web).";
                case "puesto": return "✔ Conectado con Discord.";
                case "numero": return "✖ Discord dice que ese número no existe. Cópialo otra vez.";
                case "error": return "✖ Discord no ha querido ponerlo. Prueba a quitarlo y ponerlo.";
                default: return "Apagado: no sale nada en tu perfil.";
            }
        }

        // ---------- qué poner ----------
        /// Discord pide de 2 a 128 letras
        static string Corto(string t) { t = (t ?? "").Trim(); if (t.Length > 128) { t = t.Substring(0, 127); if (char.IsHighSurrogate(t[126])) t = t.Substring(0, 126); t += "…"; } return t.Length == 1 ? t + "\u200b" : t; }
        static void Mirar()
        {
            var a = App.Aj.PerfilMusica ? Cancion() : null;
            // entre canción y canción hay un hueco: no se cambia a la frase hasta pasados 3 s
            if (a != null) { ultima = a; ultimaVez = Environment.TickCount; }
            else if (App.Aj.PerfilMusica && ultima != null && unchecked(Environment.TickCount - ultimaVez) < 3000) return;
            else { ultima = null; a = new Acto { Clave = "", Ini = abierto, D = new Dictionary<string, object> { ["type"] = 0, ["details"] = Frase, ["status_display_type"] = 2, ["timestamps"] = new Dictionary<string, object> { ["start"] = abierto } } }; }
            // el botón lleva a la descarga (enseña el usuario de GitHub del proyecto: el usuario dijo que sí el 24/12/2026)
            if (App.Aj.PerfilBoton) { a.D["buttons"] = new object[] { new Dictionary<string, object> { ["label"] = Boton, ["url"] = Descarga } }; a.Clave += "|boton"; }
            quiero = a;
        }
        static Acto Cancion()
        {
            var c = Letra.Ahora(); if (c == null || !c.Suena || string.IsNullOrWhiteSpace(c.Titulo)) return null;
            bool foto = c.Foto != "" && c.Foto.Length <= 256 && Letra.DeGoogle(c.Foto), dura = c.Dura > 0 && c.Dura < 86400; string art = (c.Artista ?? "").Trim();
            double ini = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 - Math.Max(0, c.Va);
            var t = new Dictionary<string, object> { ["start"] = (long)ini }; if (dura) t["end"] = (long)(ini + c.Dura);
            // status_display_type 2: en la lista de amigos sale el título. Con portada, la frase sale debajo; sin ella, junto al artista
            var d = new Dictionary<string, object> { ["type"] = 2, ["details"] = Corto(c.Titulo), ["status_display_type"] = 2, ["timestamps"] = t, ["state"] = foto && art != "" ? Corto(art) : Corto(art == "" ? Frase : (art.Length > 95 ? art.Substring(0, 95) : art) + " · " + Frase) };
            if (foto) d["assets"] = new Dictionary<string, object> { ["large_image"] = c.Foto, ["large_text"] = Frase };
            return new Acto { Clave = c.Titulo + "|" + art + "|" + (foto ? c.Foto : "") + "|" + (dura ? Math.Round(c.Dura) : 0), Ini = ini, D = d };
        }
        /// lo mismo que ya está puesto (3 s de margen: así, saltar dentro de la canción sí se manda)
        static bool Igual(Acto a, Acto b) => a != null && b != null && a.Clave == b.Clave && Math.Abs(a.Ini - b.Ini) < 3;

        // ---------- la tubería ----------
        static async Task Vida(string numero, CancellationToken t)
        {
            void Di(string e) { if (!t.IsCancellationRequested) estado = e; }
            while (!t.IsCancellationRequested)
            {
                bool malo = false;
                try { using (var p = Conectar()) if (p != null) malo = await Hablar(p, numero, Di, t); }
                catch (Exception ex) { if (!t.IsCancellationRequested && !(ex is IOException || ex is ObjectDisposedException || ex is OperationCanceledException)) App.Log("perfil de Discord", ex); }
                if (malo) { Di("numero"); return; }   // con ese número no va a ir nunca: se espera a que ponga otro
                Di(estado == "error" ? "error" : "buscando");
                try { await Task.Delay(Reintento, t); } catch { return; }
            }
        }
        static NamedPipeClientStream Conectar()
        {
            for (int i = 0; i < 10; i++)
            {
                var p = new NamedPipeClientStream(".", (Prueba ? Tubo : "discord-ipc-") + i, PipeDirection.InOut, PipeOptions.Asynchronous);
                try { p.Connect(0); return p; } catch (Exception ex) when (ex is TimeoutException || ex is IOException || ex is UnauthorizedAccessException) { p.Dispose(); }
            }
            return null;
        }
        static async Task Manda(Stream p, int op, object o, CancellationToken t)
        {
            var d = o as byte[] ?? Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(o)); var b = new byte[8 + d.Length];
            BitConverter.GetBytes(op).CopyTo(b, 0); BitConverter.GetBytes(d.Length).CopyTo(b, 4); d.CopyTo(b, 8); await p.WriteAsync(b, 0, b.Length, t);
        }
        static async Task<(int op, byte[] d)> Lee(Stream p, CancellationToken t)
        {
            async Task<byte[]> N(int n) { var b = new byte[n]; for (int i = 0; i < n;) { int k = await p.ReadAsync(b, i, n - i, t); if (k <= 0) throw new EndOfStreamException(); i += k; } return b; }
            var h = await N(8); int l = BitConverter.ToInt32(h, 4); if (l < 0 || l > 1 << 20) throw new IOException("trozo raro"); return (BitConverter.ToInt32(h, 0), await N(l));
        }
        /// true = Discord no conoce ese número
        static async Task<bool> Hablar(Stream p, string numero, Action<string> di, CancellationToken t)
        {
            using (t.Register(p.Dispose))
            {
                await Manda(p, 0, new Dictionary<string, object> { ["v"] = 1, ["client_id"] = numero }, t);
                bool listo = false, simple = false; Acto puesto = null; int cuando = Environment.TickCount - Hueco, entro = Environment.TickCount; var lee = Lee(p, t);
                while (true)
                {
                    await Task.WhenAny(lee, Task.Delay(250, t)); t.ThrowIfCancellationRequested();
                    if (lee.IsCompleted)
                    {
                        var (op, d) = await lee; lee = Lee(p, t);
                        if (op == 3) { await Manda(p, 4, d, t); continue; }
                        if (op != 1 && op != 2) continue;
                        var j = D.Dic(new JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(d)));
                        if (op == 2) { if (D.Str(D.Get(j, "code")) == "4000") return true; if (!listo) di("error"); return false; }
                        string evt = D.Str(D.Get(j, "evt"));
                        if (evt == "READY") listo = true;
                        else if (evt == "ERROR")
                        {
                            // un Discord viejo puede no conocer algún campo: se prueba con lo justo antes de rendirse
                            App.Log("perfil de Discord", new Exception(D.Str(D.Get(D.Dic(D.Get(j, "data")), "message")))); if (!simple) { simple = true; puesto = null; } else di("error");
                        }
                        else if (D.Str(D.Get(j, "cmd")) == "SET_ACTIVITY") di("puesto");
                    }
                    if (!listo) { if (unchecked(Environment.TickCount - entro) > 15000) return false; continue; }
                    var q = quiero; if (q == null || Igual(q, puesto) || unchecked(Environment.TickCount - cuando) < Hueco) continue;
                    var a = new Dictionary<string, object>(q.D); if (simple) { a.Remove("status_display_type"); a.Remove("assets"); a.Remove("buttons"); }
                    puesto = q; cuando = Environment.TickCount;
                    await Manda(p, 1, new Dictionary<string, object> { ["cmd"] = "SET_ACTIVITY", ["nonce"] = Guid.NewGuid().ToString(), ["args"] = new Dictionary<string, object> { ["pid"] = Process.GetCurrentProcess().Id, ["activity"] = a } }, t);
                }
            }
        }
    }
}
