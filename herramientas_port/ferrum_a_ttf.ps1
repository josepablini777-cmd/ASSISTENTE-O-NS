# Ferrum (Sora Sagano / Dot Colon, dotcolon.net/fonts/ferrum, CC0 = dominio público) viene en .otf y GDI+ solo lee .ttf.
# Esto la convierte y le añade tildes, ñ, ü, ç, ¿ ¡ « » … —. Se llama «Ferrum c00l» para no confundirla con la original.
#   powershell -ExecutionPolicy Bypass -File herramientas_port\ferrum_a_ttf.ps1 ferrum.otf skins\fuentes\ferrum-c00l.ttf
param($otf, $ttf)
Add-Type -ReferencedAssemblies PresentationCore,WindowsBase,System.Xaml -TypeDefinition @'
using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text;using System.Windows;using System.Windows.Media;
public static class Conv{
 class P{public double x,y;public bool on;public P(double a,double b,bool o){x=a;y=b;on=o;}}
 class Gl{public List<List<P>> c=new List<List<P>>();public int av;}
 static GlyphTypeface f;
 static Gl De(char ch){var g=new Gl();ushort k=f.CharacterToGlyphMap[ch];g.av=(int)Math.Round(f.AdvanceWidths[k]*1000);
  var pg=PathGeometry.CreateFromGeometry(f.GetGlyphOutline(k,1000,1000));
  foreach(var fig in pg.Figures){var l=new List<P>();Point a=fig.StartPoint;l.Add(new P(a.X,-a.Y,true));
   Action<Point> lin=q=>{l.Add(new P(q.X,-q.Y,true));a=q;};
   Action<Point,Point> qua=(c,q)=>{l.Add(new P(c.X,-c.Y,false));lin(q);};
   Action<Point,Point,Point> cub=(p1,p2,p3)=>{Point p0=a;const int N=4;Func<double,Point> B=t=>{double u=1-t;return new Point(u*u*u*p0.X+3*u*u*t*p1.X+3*u*t*t*p2.X+t*t*t*p3.X,u*u*u*p0.Y+3*u*u*t*p1.Y+3*u*t*t*p2.Y+t*t*t*p3.Y);};
     Func<double,Vector> D=t=>{double u=1-t;return 3*u*u*(p1-p0)+6*u*t*(p2-p1)+3*t*t*(p3-p2);};
     for(int i=0;i<N;i++){double t0=i/(double)N,t1=(i+1)/(double)N;Point s=B(t0),e=B(t1);Vector ds=D(t0)/N,de=D(t1)/N;Point c=new Point((s.X+e.X)/2+(ds.X-de.X)/4,(s.Y+e.Y)/2+(ds.Y-de.Y)/4);qua(c,i==N-1?p3:e);}};
   foreach(var s in fig.Segments){
    if(s is LineSegment)lin(((LineSegment)s).Point);
    else if(s is PolyLineSegment)foreach(var q in ((PolyLineSegment)s).Points)lin(q);
    else if(s is BezierSegment){var b=(BezierSegment)s;cub(b.Point1,b.Point2,b.Point3);}
    else if(s is PolyBezierSegment){var q=((PolyBezierSegment)s).Points;for(int i=0;i+2<q.Count;i+=3)cub(q[i],q[i+1],q[i+2]);}
    else if(s is QuadraticBezierSegment){var b=(QuadraticBezierSegment)s;qua(b.Point1,b.Point2);}
    else if(s is PolyQuadraticBezierSegment){var q=((PolyQuadraticBezierSegment)s).Points;for(int i=0;i+1<q.Count;i+=2)qua(q[i],q[i+1]);}
    else throw new Exception(s.GetType().Name);}
   if(l.Count>1&&Math.Abs(l[0].x-l[l.Count-1].x)<.5&&Math.Abs(l[0].y-l[l.Count-1].y)<.5)l.RemoveAt(l.Count-1);
   if(l.Count<3)continue; l.Reverse(); while(!l[0].on){var q=l[0];l.RemoveAt(0);l.Add(q);} g.c.Add(l);}
  return g;}
 static List<P> Pol(params double[] v){var l=new List<P>();double ar=0;for(int i=0;i<v.Length;i+=2){int j=(i+2)%v.Length;ar+=v[i]*v[j+1]-v[j]*v[i+1];l.Add(new P(v[i],v[i+1],true));}if(ar>0)l.Reverse();return l;}
 static double[] Caja(Gl g){var a=g.c.SelectMany(x=>x);return new[]{a.Min(p=>p.x),a.Min(p=>p.y),a.Max(p=>p.x),a.Max(p=>p.y)};}
 static Gl Con(char b,char m){var g=De(b);var k=Caja(g);double x=(k[0]+k[2])/2,y=Math.Max(k[3],char.IsUpper(b)?838:582)+34;
  if(m=='\'')g.c.Add(Pol(x-34,y,x-8,y,x+58,y+128,x+8,y+128));
  if(m=='`')g.c.Add(Pol(x+34,y,x+8,y,x-58,y+128,x-8,y+128));
  if(m=='^')g.c.Add(Pol(x-84,y,x-56,y,x,y+74,x+56,y,x+84,y,x+16,y+124,x-16,y+124));
  if(m==':')foreach(int s in new[]{-1,1}){double c=x+s*48,r=30;g.c.Add(Pol(c,y+8,c+r,y+8+r,c,y+8+2*r,c-r,y+8+r));}
  if(m=='~')g.c.Add(Pol(x-96,y+10,x-78,y+10,x-46,y+58,x+44,y+14,x+66,y+20,x+96,y+86,x+78,y+86,x+48,y+46,x-42,y+90,x-66,y+82));
  if(m==','){double q=k[1];g.c.Add(Pol(x-14,q+6,x+16,q+6,x+10,q-34,x+50,q-70,x+24,q-132,x-42,q-146,x-42,q-126,x-2,q-108,x+10,q-78,x-22,q-52));}
  return g;}
 static Gl Gira(char b){var g=De(b);var k=Caja(g);foreach(var c in g.c)foreach(var p in c){p.x=k[0]+k[2]-p.x;p.y=582-p.y+0;}return g;}
 static Gl Varias(char b,int n,double paso){var r=new Gl();var o=De(b);for(int i=0;i<n;i++)foreach(var c in o.c)r.c.Add(c.Select(p=>new P(p.x+i*paso,p.y,p.on)).ToList());r.av=(int)(o.av+(n-1)*paso);return r;}
 class W:MemoryStream{public void u8(int v){WriteByte((byte)v);}public void u16(int v){u8(v>>8);u8(v);}public void u32(long v){u16((int)(v>>16));u16((int)v);}public void s(string t){var b=Encoding.ASCII.GetBytes(t);Write(b,0,b.Length);}}
 static uint Suma(byte[] b){uint s=0;for(int i=0;i<b.Length;i+=4)s+=(uint)((b[i]<<24)|((i+1<b.Length?b[i+1]:0)<<16)|((i+2<b.Length?b[i+2]:0)<<8)|(i+3<b.Length?b[i+3]:0));return s;}
 public static void Go(string otf,string ttf){
  f=new GlyphTypeface(new Uri(otf));var m=new SortedDictionary<int,Gl>();
  foreach(var k in f.CharacterToGlyphMap.Keys)if(k>=32&&k<0xFFFF)m[k]=De((char)k);
  string bases="aeiouAEIOU";
  string[] t={"\u00E1\u00E9\u00ED\u00F3\u00FA\u00C1\u00C9\u00CD\u00D3\u00DA","\u00E0\u00E8\u00EC\u00F2\u00F9\u00C0\u00C8\u00CC\u00D2\u00D9","\u00E2\u00EA\u00EE\u00F4\u00FB\u00C2\u00CA\u00CE\u00D4\u00DB","\u00E4\u00EB\u00EF\u00F6\u00FC\u00C4\u00CB\u00CF\u00D6\u00DC"};string ms="'`^:";
  for(int a=0;a<4;a++)for(int i=0;i<10;i++)m[t[a][i]]=Con(bases[i],ms[a]);
  m[0xF1]=Con('n','~');m[0xD1]=Con('N','~');m[0xE3]=Con('a','~');m[0xC3]=Con('A','~');m[0xF5]=Con('o','~');m[0xD5]=Con('O','~');m[0xE7]=Con('c',',');m[0xC7]=Con('C',',');m[0xFD]=Con('y','\'');m[0xDD]=Con('Y','\'');
  m[0xBF]=Gira('?');m[0xA1]=Gira('!');m[0x2026]=Varias('.',3,De('.').av);
  if(!m.ContainsKey(0x2019)){m[0x2019]=De('\'');}if(!m.ContainsKey(0x2018))m[0x2018]=De('\'');if(!m.ContainsKey(0x201C))m[0x201C]=De('"');if(!m.ContainsKey(0x201D))m[0x201D]=De('"');
  foreach(var q in new[]{0x2013,0x2014}){var g=De('-');var k=Caja(g);double an=q==0x2013?420:640;var n=new Gl();n.c.Add(Pol(40,k[1],40+an,k[1],40+an,k[3],40,k[3]));n.av=(int)an+80;m[q]=n;}
  m[0xAB]=Varias('<',2,De('<').av*.55);m[0xBB]=Varias('>',2,De('>').av*.55);m[0xA0]=De(' ');
  var gs=new List<Gl>{new Gl{av=400}};var cm=new List<int[]>();foreach(var kv in m){cm.Add(new[]{kv.Key,gs.Count});gs.Add(kv.Value);}
  W gly=new W(),loca=new W(),hm=new W();int mp=0,mc=0,X0=9999,Y0=9999,X1=-9999,Y1=-9999,ma=0;
  foreach(var g in gs){loca.u32(gly.Length);int xm=0;if(g.c.Count>0){var pts=g.c.SelectMany(c=>c).ToList();int[] xs=pts.Select(p=>(int)Math.Round(p.x)).ToArray(),ys=pts.Select(p=>(int)Math.Round(p.y)).ToArray();xm=xs.Min();
    X0=Math.Min(X0,xm);Y0=Math.Min(Y0,ys.Min());X1=Math.Max(X1,xs.Max());Y1=Math.Max(Y1,ys.Max());mp=Math.Max(mp,pts.Count);mc=Math.Max(mc,g.c.Count);
    gly.u16(g.c.Count);gly.u16(xm);gly.u16(ys.Min());gly.u16(xs.Max());gly.u16(ys.Max());int e=-1;foreach(var c in g.c){e+=c.Count;gly.u16(e);}gly.u16(0);
    foreach(var p in pts)gly.u8(p.on?1:0);int an=0;foreach(var v in xs){gly.u16(v-an);an=v;}an=0;foreach(var v in ys){gly.u16(v-an);an=v;}while(gly.Length%4!=0)gly.u8(0);}
   hm.u16(g.av);hm.u16(xm);ma=Math.Max(ma,g.av);}
  loca.u32(gly.Length);
  int asc=Math.Max(1010,Y1),des=Math.Max(240,-Y0);var T=new SortedDictionary<string,W>(StringComparer.Ordinal);T["glyf"]=gly;T["loca"]=loca;T["hmtx"]=hm;
  var h=new W();h.u32(0x10000);h.u32(0x10000);h.u32(0);h.u32(0x5F0F3CF5);h.u16(3);h.u16(1000);h.u32(0);h.u32(3600000000);h.u32(0);h.u32(3600000000);h.u16(X0);h.u16(Y0);h.u16(X1);h.u16(Y1);h.u16(0);h.u16(8);h.u16(2);h.u16(1);h.u16(0);T["head"]=h;
  var hh=new W();hh.u32(0x10000);hh.u16(asc);hh.u16(-des);hh.u16(0);hh.u16(ma);hh.u16(0);hh.u16(0);hh.u16(X1);hh.u16(1);for(int i=0;i<7;i++)hh.u16(0);hh.u16(gs.Count);T["hhea"]=hh;
  var mx=new W();mx.u32(0x10000);mx.u16(gs.Count);mx.u16(mp);mx.u16(mc);mx.u16(0);mx.u16(0);mx.u16(2);for(int i=0;i<8;i++)mx.u16(0);T["maxp"]=mx;
  var os=new W();os.u16(3);os.u16(ma/2);os.u16(400);os.u16(5);os.u16(0);foreach(var v in new[]{650,600,0,75,650,600,0,350,50,300,0})os.u16(v);for(int i=0;i<10;i++)os.u8(0);os.u32(3);os.u32(0);os.u32(0);os.u32(0);os.s("c00l");os.u16(0x40);os.u16(32);os.u16(0x2026);os.u16(asc);os.u16(-des);os.u16(0);os.u16(asc);os.u16(des);os.u32(1);os.u32(0);os.u16(582);os.u16(838);os.u16(0);os.u16(32);os.u16(1);T["OS/2"]=os;
  var seg=new List<int[]>(cm);int n2=seg.Count+1;var cp=new W();cp.u16(0);cp.u16(1);cp.u16(3);cp.u16(1);cp.u32(12);cp.u16(4);cp.u16(16+8*n2);cp.u16(0);cp.u16(n2*2);int lg=(int)Math.Floor(Math.Log(n2,2)),sr=2*(1<<lg);cp.u16(sr);cp.u16(lg);cp.u16(2*n2-sr);
  foreach(var s in seg)cp.u16(s[0]);cp.u16(0xFFFF);cp.u16(0);foreach(var s in seg)cp.u16(s[0]);cp.u16(0xFFFF);foreach(var s in seg)cp.u16(s[1]-s[0]);cp.u16(1);for(int i=0;i<n2;i++)cp.u16(0);T["cmap"]=cp;
  var nom=new Dictionary<int,string>{{0,"Ferrum, Sora Sagano (dotcolon.net), CC0 1.0. Accents added for c00lgui."},{1,"Ferrum c00l"},{2,"Regular"},{3,"Ferrum c00l 1"},{4,"Ferrum c00l"},{5,"Version 1.0"},{6,"FerrumC00l"},{13,"CC0 1.0"},{14,"https://creativecommons.org/publicdomain/zero/1.0/"}};
  var na=new W();na.u16(0);na.u16(nom.Count);na.u16(6+12*nom.Count);int of=0;foreach(var kv in nom){na.u16(3);na.u16(1);na.u16(0x409);na.u16(kv.Key);na.u16(kv.Value.Length*2);na.u16(of);of+=kv.Value.Length*2;}foreach(var kv in nom)foreach(char c in kv.Value)na.u16(c);T["name"]=na;
  var po=new W();po.u32(0x30000);for(int i=0;i<7;i++)po.u32(0);T["post"]=po;
  var o=new W();int nt=T.Count,l2=(int)Math.Floor(Math.Log(nt,2)),s2=16*(1<<l2);o.u32(0x10000);o.u16(nt);o.u16(s2);o.u16(l2);o.u16(nt*16-s2);long pos=12+16*nt;long ph=0;
  foreach(var kv in T){var b=kv.Value.ToArray();if(kv.Key=="head")ph=pos;o.s(kv.Key);o.u32(Suma(b));o.u32(pos);o.u32(b.Length);pos+=(b.Length+3)/4*4;}
  foreach(var kv in T){var b=kv.Value.ToArray();o.Write(b,0,b.Length);while(o.Length%4!=0)o.u8(0);}
  var r=o.ToArray();uint aj=0xB1B0AFBA-Suma(r);r[ph+8]=(byte)(aj>>24);r[ph+9]=(byte)(aj>>16);r[ph+10]=(byte)(aj>>8);r[ph+11]=(byte)aj;File.WriteAllBytes(ttf,r);Console.WriteLine(gs.Count+" letras, "+r.Length+" bytes, arriba "+Y1+" abajo "+Y0);}
}
'@
[Conv]::Go([IO.Path]::GetFullPath($otf), [IO.Path]::GetFullPath((Join-Path (Get-Location) $ttf)))
