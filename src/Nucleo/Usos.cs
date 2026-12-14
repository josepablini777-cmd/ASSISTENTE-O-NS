// BOTONES ORDENADOS POR USO (FUTURO.md #3): cuántas veces se pulsa cada botón del panel, por días.
// Va en usos.txt (aparte de botones.txt, para no romper el formato que lee c00lgui). Una línea por botón:
//   Nombre|20261214:3;20261213:1
// Solo cuentan los últimos 30 días: un botón que usaste mucho hace meses no se queda arriba para siempre.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Exe
{
    public static class Usos
    {
        public const int Dias = 30;
        static Dictionary<string, Dictionary<int, int>> usos;
        /// cambia cada vez que se cuenta un clic (el panel lo mira para saber si tiene que reordenar)
        public static int Version { get; private set; }
        static string Archivo => App.Ruta("usos.txt");
        static int Hoy => int.Parse(DateTime.Today.ToString("yyyyMMdd"));
        static int Limite => int.Parse(DateTime.Today.AddDays(-(Dias - 1)).ToString("yyyyMMdd"));

        static void Cargar()
        {
            if (usos != null) return;
            usos = new Dictionary<string, Dictionary<int, int>>();
            try
            {
                if (!File.Exists(Archivo)) return;
                foreach (var l in File.ReadAllLines(Archivo, Encoding.UTF8))
                {
                    if (l.StartsWith("#")) continue;
                    var i = l.LastIndexOf('|'); if (i <= 0) continue;
                    var d = new Dictionary<int, int>();
                    foreach (var par in l.Substring(i + 1).Split(';'))
                    {
                        var p = par.Split(':');
                        if (p.Length == 2 && int.TryParse(p[0], out var dia) && int.TryParse(p[1], out var n) && n > 0) d[dia] = n;
                    }
                    usos[l.Substring(0, i).TrimStart('﻿')] = d;
                }
            }
            catch (Exception ex) { App.Log("usos.txt", ex); }
        }
        static void Guardar()
        {
            int lim = Limite;
            var l = new List<string> { "# Cuántas veces se pulsa cada botón del panel, por días (solo cuentan los últimos 30). Lo usa \"Ordenar botones: por uso\"." };
            foreach (var kv in usos)
            {
                var dias = kv.Value.Where(x => x.Key >= lim).OrderByDescending(x => x.Key).Select(x => $"{x.Key}:{x.Value}").ToList();
                if (dias.Count > 0) l.Add(kv.Key + "|" + string.Join(";", dias));
            }
            try { File.WriteAllLines(Archivo, l, new UTF8Encoding(true)); } catch (Exception ex) { App.Log("usos.txt", ex); }
        }

        /// se ha pulsado este botón
        public static void Contar(BotonDef b)
        {
            if (b == null || string.IsNullOrEmpty(b.Nombre)) return;
            Cargar();
            if (!usos.TryGetValue(b.Nombre, out var d)) usos[b.Nombre] = d = new Dictionary<int, int>();
            d.TryGetValue(Hoy, out var n); d[Hoy] = n + 1;
            Version++;
            Guardar();
        }
        /// clics de los últimos 30 días
        public static int Puntos(string nombre)
        {
            Cargar();
            int lim = Limite;
            return usos.TryGetValue(nombre ?? "", out var d) ? d.Where(x => x.Key >= lim).Sum(x => x.Value) : 0;
        }
        /// los botones, el más usado primero (a igual uso, el orden de siempre)
        public static List<BotonDef> Ordenar(IEnumerable<BotonDef> botones) => botones.OrderByDescending(b => Puntos(b.Nombre)).ToList();
        /// para las pruebas: olvidar lo cargado (vuelve a leer usos.txt)
        public static void Recargar() { usos = null; Version++; }
    }
}
