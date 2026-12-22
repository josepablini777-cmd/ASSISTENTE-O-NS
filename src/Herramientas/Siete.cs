// 7-ZIP: comprimir (ZIP / 7Z, en trozos, con contraseña) y extraer (.zip, .rar, .7z...) en el Taller (FUTURO.md #6).
// Usa el 7-Zip que ya tenga el PC (Archivos de programa o PATH). Si no hay, se baja el oficial de GitHub (ip7z/7zip, versión fija
// para poder comprobar la huella SHA-256): 7zr.exe (el pequeño, solo sabe .7z) saca 7z.exe + 7z.dll del instalador x64,
// que van a herramientas\7zip. Los dos archivos de la descarga se borran al acabar.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;


using System.Threading.Tasks;

namespace Exe
{
    public static class Siete
    {
        public static string Dir => Path.Combine(Motor.Dir, "7zip");
        public static string Propio => Path.Combine(Dir, "7z.exe");
        /// el 7z.exe que se usa ("" si no hay ninguno)
        public static string Exe
        {
            get
            {
                if (File.Exists(Propio) && File.Exists(Path.Combine(Dir, "7z.dll")) && !Motor.Roto(Propio)) return Propio;
                foreach (var pf in new[] { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetEnvironmentVariable("ProgramFiles(x86)") })
                {
                    if (string.IsNullOrEmpty(pf)) continue;
                    var c = Path.Combine(pf, @"7-Zip\7z.exe"); if (File.Exists(c)) return c;
                }
                foreach (var p in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
                {
                    try { var c = Path.Combine(p.Trim(), "7z.exe"); if (p.Trim() != "" && File.Exists(c)) return c; } catch { }
                }
                return "";
            }
        }
        /// true si se usa el 7-Zip instalado en el PC (no el de herramientas\7zip)
        public static bool DelSistema { get { var e = Exe; return e != "" && !string.Equals(e, Propio, StringComparison.OrdinalIgnoreCase); } }
        public const int Mb = 2;

        // extensiones que se abren con EXTRAER
        static readonly string[] Comprimidos = { ".zip", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".xz", ".cab", ".iso", ".001" };
        public static bool EsComprimido(string ruta) => Comprimidos.Contains(Path.GetExtension(ruta ?? "").ToLowerInvariant());

        // ---- descarga ----
        const string Base = "https://github.com/ip7z/7zip/releases/download/26.06/";
        static readonly (string Nombre, string Sha)[] Piezas =
        {
            ("7zr.exe", "e80db2dad715a6c5adabe292d31ed54e11f4e9b99ca349827b50573b175891bc"),
            ("7z2606-x64.exe", "9b697f65ecc2d9b0152f5ee96d72dde522a7827690349d9307935dacf40f42ec"),
        };
        public static bool Instalando { get; private set; }
        public static string UltimoError { get; private set; } = "";

        /// baja 7-Zip a herramientas\7zip. estado = textos para enseñar; fin(true) si ha ido bien
        public static async void Instalar(Action<string> estado, Action<bool> fin)
        {
            if (Instalando) return;
            Instalando = true; UltimoError = "";
            bool ok = false;
            try
            {
                Directory.CreateDirectory(Dir);
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                foreach (var (nombre, sha) in Piezas)
                {
                    estado?.Invoke($"bajando {nombre} de GitHub...");
                    File.WriteAllBytes(Path.Combine(Dir, nombre), await Red.Bajar(Base + nombre, sha));
                }
                estado?.Invoke("sacando 7z.exe del instalador...");
                string r7 = Path.Combine(Dir, "7zr.exe"), ins = Path.Combine(Dir, Piezas[1].Nombre);
                int cod = await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo(r7, Util.Args(new[] { "x", ins, "-o" + Dir, "7z.exe", "7z.dll", "-y" })) { UseShellExecute = false, CreateNoWindow = true };
                    using (var p = Process.Start(psi)) { p.WaitForExit(60000); return p.HasExited ? p.ExitCode : -1; }
                });
                Motor.PonerRoto(Propio, false);
                ok = cod == 0 && File.Exists(Propio) && File.Exists(Path.Combine(Dir, "7z.dll"));
                if (!ok) { UltimoError = "No se ha podido sacar 7z.exe del instalador (¿el antivirus?)."; estado?.Invoke(UltimoError); }
            }
            catch (Exception ex) { App.Log("7-Zip instalar", ex); UltimoError = "No se ha podido bajar 7-Zip: " + Red.Explicar(ex); estado?.Invoke(UltimoError); }
            finally
            {
                Instalando = false;
                foreach (var (nombre, _) in Piezas) try { File.Delete(Path.Combine(Dir, nombre)); } catch { }
                if (!ok) try { Borrar(); } catch { }   // nada a medias
                try { fin?.Invoke(ok); } catch (Exception ex) { App.Log("7-Zip fin", ex); }
            }
        }

        /// borra el 7-Zip propio (el del PC no se toca)
        public static void Borrar() { if (Directory.Exists(Dir)) Directory.Delete(Dir, true); }
    }
}
