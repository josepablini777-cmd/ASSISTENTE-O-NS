// =====================================================================
//  APUNTES: guardar en un documento lo hablado con SeaDrive y c00lgui, para enseñárselo a quien los mejora (lo pidió el usuario).
//  - Apagado de serie (ajuste CharlaGuardar). Un .txt por sesión (= desde que se abre c00lgui) en %LOCALAPPDATA%\ASSISTENTE-O-NS\charla\charlas. No sale del PC.
//    NO en Documentos ni en el Escritorio: con OneDrive esas carpetas se suben solas a la nube (al usuario le pasó).
//  - Además de lo dicho, apunta lo que la IA ENTENDIÓ y lo que HIZO: así se ve si falló al entender, al hacerlo o al contarlo.
//  - La sesión se lleva siempre en memoria: si se enciende a mitad, el documento sale desde el principio. «Respuesta mala» marca la última.
//  En pruebas: EXE_HAB_DIR.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace Exe
{
    public static class Apuntes
    {
        class Vez { public DateTime Hora; public string Skin, Dice; public bool Voz, Corte; public int Ms; public Cerebro.Linea R; }
        static readonly List<Vez> sesion = new List<Vez>(); static readonly DateTime empezo = DateTime.Now; static string escrito;
        public static string Dir => Environment.GetEnvironmentVariable("EXE_HAB_DIR") is string d && d != "" ? Path.Combine(d, "charlas") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASSISTENTE-O-NS", "charla", "charlas");
        public static string Archivo => Path.Combine(Dir, "Charla " + empezo.ToString("yyyy-MM-dd HH.mm.ss") + ".txt");
        public static bool Activo => App.Aj.CharlaGuardar;

        public static void Respuesta(string skin, string dice, bool voz, Cerebro.Linea r, DateTime hora, int ms) { sesion.Add(new Vez { Hora = hora, Skin = skin, Dice = dice, Voz = voz, R = r, Ms = ms }); Guardar(); }
        /// «empezar de nuevo»: la IA ya no se acuerda de lo de antes
        public static void Corte(string skin) { var u = sesion.LastOrDefault(x => x.Skin == skin); if (u == null || u.Corte) return; sesion.Add(new Vez { Hora = DateTime.Now, Skin = skin, Corte = true }); Guardar(); }
        /// marca (o desmarca) la última respuesta de ese personaje. null = no hay ninguna
        public static bool? Mala(string skin) { var u = sesion.LastOrDefault(x => x.Skin == skin && !x.Corte); if (u == null) return null; u.R.Mala = !u.R.Mala; Guardar(); return u.R.Mala; }
        /// enciende o apaga. false = no se ha podido escribir
        public static bool Poner(bool si) { App.Aj.CharlaGuardar = si; App.Aj.Guardar(); return !si || Guardar(); }
        public static bool Guardar()
        {
            if (!Activo || sesion.Count == 0) return true;
            try { Directory.CreateDirectory(Dir); File.WriteAllText(Archivo, Texto(), new UTF8Encoding(true)); escrito = Archivo; return true; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { App.Log("apuntes guardar", ex); return false; }
        }
        /// abre la carpeta con el documento de hoy elegido
        public static void Abrir() { Directory.CreateDirectory(Dir); if (Environment.GetEnvironmentVariable("EXE_HAB_DIR") is string d && d != "") return; Process.Start("explorer.exe", escrito != null && File.Exists(escrito) ? "/select,\"" + escrito + "\"" : "\"" + Dir + "\""); }

        public static string Texto()
        {
            var s = new StringBuilder(); s.AppendLine("CHARLAS DE c00lgui · sesión del " + empezo.ToString("dd/MM/yyyy HH:mm")).AppendLine($"c00lgui {EstaVersion.Num} · {Cerebro.Texto} · el nombre de la persona {(Nombre.Es != "" ? "lo sabe" : "no lo sabe")}").AppendLine("ENTENDIÓ = lo que la IA creyó que se le pedía. HIZO = lo que pasó de verdad. Marcadas como malas: " + sesion.Count(x => x.R != null && x.R.Mala)); string skin = "";
            foreach (var v in sesion)
            {
                if (v.Skin != skin) { skin = v.Skin; s.AppendLine().AppendLine("======== " + skin + " ========"); }
                if (v.Corte) { s.AppendLine().AppendLine("-------- charla nueva (se olvida lo de antes) --------"); continue; }
                s.AppendLine().AppendLine($"[{v.Hora:HH:mm:ss}] TÚ{(v.Voz ? " (por el micro)" : "")}: {v.Dice}"); if (v.R.Entendido != "") s.AppendLine("  ENTENDIÓ: " + v.R.Entendido);
                foreach (var h in v.R.Hechos) s.AppendLine($"  HIZO: {(h.Bien ? "bien" : "NO")} · {(h.Texto != "" ? h.Texto : h.Nota)}"); if (v.R.Dibujo != "") s.AppendLine("  DIBUJO: " + v.R.Dibujo);
                s.AppendLine($"  {skin.ToUpperInvariant()}: {(v.R.Texto != "" ? v.R.Texto : "(nada)")}{(v.R.Mal ? "  <- no llegó a contestar" : "")}   ({v.Ms / 1000.0:0.0} s)"); if (v.R.Mala) s.AppendLine("  >>>>>> MARCADA COMO MALA <<<<<<");
            }
            return s.ToString();
        }
    }
}
