// VERSIÓN DE PRUEBAS (26/12/2026): la misma c00lgui, pero que no se mezcla con la de siempre. Se activa si junto a EXE.exe hay un «laboratorio.txt».
//   - Sus cosas van a %LOCALAPPDATA%\c00lgui-PRUEBAS (la normal usa ASSISTENTE-O-NS) y se puede abrir a la vez que la normal (otro candado).
//   - La primera línea del archivo puede ser la carpeta «herramientas» de la normal: se usan sus motores e IA sin copiarlos (8 GB). Desde aquí no se borran ni se bajan.
//   - No se actualiza sola ni se pone en el Inicio de Windows (pisaría a la normal).
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Exe
{
    public static class Lab
    {
        static readonly string ficha = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "laboratorio.txt");
        public static readonly bool Activo = File.Exists(ficha);
        /// la carpeta «herramientas» prestada, o null
        public static readonly string Herramientas = Leer();
        static string Leer() { if (!Activo) return null; try { var l = File.ReadAllLines(ficha, Encoding.UTF8).Select(x => x.Trim()).FirstOrDefault(x => x != "" && !x.StartsWith("#")); return l != null && Directory.Exists(l) ? l : null; } catch { return null; } }
        /// lo que el usuario NO eligió para c00lgui (27/12/2026) solo existe en la versión de pruebas: ni botón, ni tecla, ni voz, ni arranca
        public static readonly bool Todo = Activo || Environment.GetEnvironmentVariable("EXE_LAB_TODO") == "1";
        public static string Nombre => Activo ? "c00lgui PRUEBAS" : "ASSISTENTE-O-NS";
        /// la carpeta de datos dentro de %LOCALAPPDATA%
        public static string Datos => Activo ? "c00lgui-PRUEBAS" : "ASSISTENTE-O-NS";
        /// una carpeta (o archivo) de los datos del programa. En pruebas, EXE_LAB_DIR
        public static string Ruta(params string[] p)
        {
            var d = Environment.GetEnvironmentVariable("EXE_LAB_DIR"); if (string.IsNullOrEmpty(d)) d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Datos);
            return Path.Combine(new[] { d }.Concat(p).ToArray());
        }
        public static bool Prueba => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXE_LAB_DIR"));
    }
}
