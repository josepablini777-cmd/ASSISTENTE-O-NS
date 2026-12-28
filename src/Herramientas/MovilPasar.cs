// EL MÓVIL: PASAR ARCHIVOS Y TEXTO (28/12/2026; parte de Movil.cs, solo con D_.Pasar, apagado de serie). Del móvil al PC: fotos, vídeos, música y documentos a Descargas\Del móvil, y texto para copiarlo o que lo diga una voz. Del PC al móvil: solo el archivo que el usuario elige aquí, media hora.
//   SEGURIDAD (no quitar): lista cerrada de tipos (Vale: nada que se pueda ejecutar), el nombre se limpia y nunca pisa otro (Libre), nada se abre solo, y hay que dejar sitio en el disco. Va dentro de la red de casa, sin cifrar.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Exe
{
    public static partial class Movil
    {
        static readonly HashSet<string> tipos = new HashSet<string>(".jpg .jpeg .png .gif .webp .heic .heif .avif .bmp .dng .mp4 .mov .m4v .mkv .webm .avi .3gp .mp3 .m4a .aac .wav .ogg .opus .flac .pdf .txt .docx .xlsx .pptx .odt .epub .srt .zip .rar .7z .mcpack .mcworld".Split(' '), StringComparer.OrdinalIgnoreCase);
        public static bool Vale(string n) => tipos.Contains(Path.GetExtension(n ?? "")); public static string Carpeta => Lab.Prueba ? Path.Combine(Path.GetTempPath(), "Del móvil") : Path.Combine(Disco.Descargas, "Del móvil"); const long TOPE = 20L << 30; static bool Pasa => Lab.Todo && D_.Pasar;
        /// el nombre, sin nada raro
        public static string Limpio(string n) { n = Regex.Replace(n ?? "", @"[\x00-\x1F\x7F<>:""/\\|?*\u202A-\u202E\u2066-\u2069]", "_").Trim(' ', '.'); var e = Path.GetExtension(n); var b = Path.GetFileNameWithoutExtension(n).Trim(' ', '.'); if (b.Length > 100) b = b.Substring(0, 100); if (b == "" || Regex.IsMatch(b, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase)) b = "archivo " + b; return b.Trim() + e; }
        static readonly object cerrojo = new object(); static string Libre(string n) { lock (cerrojo) { Directory.CreateDirectory(Carpeta); string b = Path.GetFileNameWithoutExtension(n), e = Path.GetExtension(n), r = Path.Combine(Carpeta, n); for (int i = 2; File.Exists(r) || File.Exists(r + ".parte"); i++) r = Path.Combine(Carpeta, b + " (" + i + ")" + e); File.Create(r + ".parte").Close(); return r; } }
        public static string Mide(long b) => b >= 1L << 30 ? (b / 1073741824.0).ToString("0.0") + " GB" : b >= 1 << 20 ? (b / 1048576.0).ToString("0.0") + " MB" : Math.Max(1, b / 1024) + " KB";
        class Prestado { public string Id, Ruta; public long Tam; public DateTime Hasta; } static readonly List<Prestado> prestados = new List<Prestado>(); static List<Prestado> Prestados { get { lock (prestados) { prestados.RemoveAll(x => DateTime.UtcNow > x.Hasta || !File.Exists(x.Ruta)); return prestados.ToList(); } } }
        public static void Prestar(string[] rs) { int n = 0; foreach (var r in rs.Where(File.Exists)) { lock (prestados) { prestados.RemoveAll(x => x.Ruta == r); prestados.Add(new Prestado { Id = Nueva(), Ruta = r, Tam = new FileInfo(r).Length, Hasta = DateTime.UtcNow.AddMinutes(30) }); } n++; } if (n == 0) V.Di("Eso no es un archivo. Una carpeta no se puede mandar así.", true); else V.Di(n == 1 ? "Ya sale en el móvil. Tócalo allí para guardarlo." : "Ya salen en el móvil."); V.Construir(); }
        static readonly List<string> llegados = new List<string>(); static int avisado;

        /// lo que llega con cuerpo: /sube/nombre, /texto/copiar y /texto/decir. ya = lo del cuerpo que vino pegado a la cabecera
        static async Task Recibe(TcpClient c, NetworkStream s, string cab, byte[] ya, string que, string arg)
        {
            var m = Regex.Match(cab, @"\r\nContent-Length: *(\d{1,15})\r\n", RegexOptions.IgnoreCase); if (!m.Success) { await Da(s, 411, "text/plain", "No"); return; } long tam = long.Parse(m.Groups[1].Value); int ult = App.Ahora;
            using (var corta = new System.Threading.Timer(_ => { if (unchecked(App.Ahora - ult) > 20000) try { c.Close(); } catch { } }, null, 5000, 5000))
            {
                async Task Tira() { var b = new byte[65536]; long q = Math.Min(tam, 64 << 20) - ya.Length; while (q > 0) { int k = await s.ReadAsync(b, 0, (int)Math.Min(q, b.Length)).ConfigureAwait(false); if (k == 0) return; q -= k; ult = App.Ahora; } }   // si se contesta sin leerlo, el móvil ve «se ha cortado» en vez del motivo
                if (que == "texto")
                {
                    if (tam > 20000) { await Tira(); await Da(s, 200, "text/plain", "Es demasiado largo."); return; } var b = new byte[tam]; int n = Math.Min(ya.Length, b.Length); Array.Copy(ya, b, n); while (n < b.Length) { int k = await s.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k == 0) return; n += k; ult = App.Ahora; } var t = Encoding.UTF8.GetString(b).Trim(); if (t == "") { await Da(s, 200, "text/plain", "Escribe algo antes."); return; }
                    await Da(s, 200, "text/plain", await EnVentana(() => { if (Lab.Prueba) { Hecho.Add(arg + ":" + t); return "ok"; } if (arg == "copiar") { try { Clipboard.SetText(t); return "Copiado en el PC: pégalo donde quieras."; } catch (System.Runtime.InteropServices.ExternalException) { return "El PC está ocupado. Prueba otra vez."; } } _ = Habla(t.Length > 600 ? t.Substring(0, 600) : t); return "Diciéndolo…"; })); return;
                }
                var nom = Limpio(arg); if (!Vale(nom)) { await Tira(); await Da(s, 200, "text/plain", "Ese tipo de archivo no lo cojo, por seguridad."); return; } string r; try { r = Libre(nom); } catch (Exception ex) { App.Log("móvil: guardar", ex); await Tira(); await Da(s, 200, "text/plain", "El PC no me deja guardar ahí."); return; } var p = r + ".parte"; bool bien = false;
                try
                {
                    if (tam > TOPE || new DriveInfo(Path.GetPathRoot(p)).AvailableFreeSpace < tam + (2L << 30)) { await Tira(); await Da(s, 200, "text/plain", "No cabe en el PC."); return; }
                    using (var f = new FileStream(p, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, true)) { long va = Math.Min(ya.Length, tam); await f.WriteAsync(ya, 0, (int)va).ConfigureAwait(false); var b = new byte[1 << 16]; while (va < tam) { int k = await s.ReadAsync(b, 0, (int)Math.Min(b.Length, tam - va)).ConfigureAwait(false); if (k == 0) return; await f.WriteAsync(b, 0, k).ConfigureAwait(false); va += k; ult = App.Ahora; } }
                    lock (cerrojo) File.Move(p, r); bien = true;
                }
                finally { if (!bien) try { File.Delete(p); } catch { } }
                App.Panel?.BeginInvoke((Action)(() => { llegados.Add(r); int v = ++avisado; V.Construir(); var t = new System.Windows.Forms.Timer { Interval = 1500 }; t.Tick += (o, e) => { t.Dispose(); if (v != avisado) return; int n = llegados.Count; var u = llegados[n - 1]; llegados.Clear(); if (!Lab.Prueba) Avisito.Poner("DEL MÓVIL", n == 1 ? Path.GetFileName(u) : "Han llegado " + n + " archivos", "En Descargas, carpeta «Del móvil»", null, ("VER", () => Vista.Abrir(Carpeta))); }; t.Start(); })); await Da(s, 200, "text/plain", "ok");   // si llegan 30 fotos, un solo aviso al final
            }
        }
        static async Task Habla(string t) { try { await Decir.Di(t, Botonera.Amigos, true); } catch (Exception ex) { App.Log("móvil: decir", ex); Di("No he podido: " + Web.Explicar(ex)); } }
        static async Task Baja(TcpClient c, NetworkStream s, string id)
        {
            var x = Prestados.FirstOrDefault(q => Igual(q.Id, id)); if (x == null) { await Da(s, 404, "text/plain", "Ese archivo ya no está. Pide que te lo manden otra vez."); return; } using (var f = new FileStream(x.Ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, true))
            {
                var h = Encoding.ASCII.GetBytes("HTTP/1.1 200 x\r\nContent-Type: application/octet-stream\r\nContent-Length: " + f.Length + "\r\nContent-Disposition: attachment; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(x.Ruta)).Replace("'", "%27") + "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n"); await s.WriteAsync(h, 0, h.Length).ConfigureAwait(false); int ult = App.Ahora;
                using (var corta = new System.Threading.Timer(_ => { if (unchecked(App.Ahora - ult) > 60000) try { c.Close(); } catch { } }, null, 5000, 5000)) { var b = new byte[1 << 16]; long q = f.Length; while (q > 0) { int k = await f.ReadAsync(b, 0, (int)Math.Min(b.Length, q)).ConfigureAwait(false); if (k == 0) return; await s.WriteAsync(b, 0, k).ConfigureAwait(false); q -= k; ult = App.Ahora; } } await s.FlushAsync().ConfigureAwait(false);
            }
        }
        static object ParaMovil() => Pasa ? Prestados.Select(x => new[] { x.Id, Path.GetFileName(x.Ruta), Mide(x.Tam) }).ToArray() : new string[0][];
        static string PaginaPasar() => !Pasa ? "" : @"<h2>Pasar al PC</h2><label class=b for=f>📷 Fotos y archivos<input id=f type=file multiple hidden></label><div id=p role=status></div><textarea id=w rows=2 maxlength=5000 placeholder='Escribe o pega un texto o un enlace' aria-label='Texto para el PC'></textarea><div class=dos><button id=wc>📋 Copiar en el PC</button><button id=wd>💬 Que lo diga</button></div><div id=l></div>";
        const string JsPasar = @"
if($('f')){const E=t=>$('p').textContent=t;
$('f').onchange=async()=>{const l=[...$('f').files];let mal=[];for(let i=0;i<l.length;i++){const f=l[i],r=await new Promise(z=>{const x=new XMLHttpRequest();x.open('POST',b+'/sube/'+encodeURIComponent(f.name));x.upload.onprogress=e=>E((l.length>1?(i+1)+' de '+l.length+' · ':'')+f.name+' · '+Math.floor(100*e.loaded/Math.max(1,e.total))+' %');x.onload=()=>z(x.status==200?x.responseText:'El PC ha dicho que no.');x.onerror=()=>z('Se ha cortado.');x.send(f)});if(r!='ok')mal.push(f.name+': '+r)}
$('f').value='';E(mal.length?(l.length>mal.length?(l.length-mal.length)+' ya en el PC. ':'')+mal.join(' '):l.length==1?'Ya está en el PC ✓':'Los '+l.length+' ya están en el PC ✓')};
const M=q=>async()=>{try{const r=await fetch(b+'/texto/'+q,{method:'POST',body:$('w').value});E(await r.text())}catch(e){E('No encuentro el PC.')}};$('wc').onclick=M('copiar');$('wd').onclick=M('decir')}
let lk='';function archivos(l){if(!$('l'))return;const k=JSON.stringify(l);if(k==lk)return;lk=k;$('l').textContent='';if(l.length){const h=document.createElement('h2');h.textContent='Del PC para ti';$('l').append(h)}for(const[i,n,t]of l){const a=document.createElement('a');a.className='b';a.href=b+'/baja/'+i;a.textContent='⬇ '+n+' · '+t;$('l').append(a)}}";
        static int VentanaPasar(int y, int w)
        {
            V.Si("Pasar archivos y texto entre el móvil y el PC", D_.Pasar, 6, y, w, si => { D_.Pasar = si; Guardar(); if (!si) lock (prestados) prestados.Clear(); V.Di(si ? "Recarga la página en el móvil y verás los botones nuevos." : "Quitado."); V.Construir(); }); y += 34; if (!D_.Pasar) return y;
            V.B("MANDAR UN ARCHIVO AL MÓVIL", 4, y, 250, 34, () => { using (var d = new OpenFileDialog { Multiselect = true, Title = "¿Qué mandas al móvil?" }) if (!Lab.Prueba && d.ShowDialog(V.F) == DialogResult.OK) Prestar(d.FileNames); }, 9.5, true); V.B("VER LO QUE HA LLEGADO", 262, y, 210, 34, () => { Directory.CreateDirectory(Carpeta); Vista.Abrir(Carpeta); }, 9.5); y += 42; var l = Prestados; return V.Parrafo(l.Count == 0 ? "También puedes soltar aquí el archivo. Lo que mandes desde el móvil va a Descargas, carpeta «Del móvil»." : "En el móvil, media hora: " + string.Join(", ", l.Take(3).Select(x => Path.GetFileName(x.Ruta))) + (l.Count > 3 ? " y " + (l.Count - 3) + " más" : ""), 6, y, w, 9.5, Vista.Gris) + 6;
        }
    }
}
