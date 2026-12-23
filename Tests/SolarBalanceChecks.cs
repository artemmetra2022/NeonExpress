using System;
using System.Collections.Generic;
using UnityEngine;
using NeonExpress;
static class SolarBalanceChecks {
 static int count;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);count++;}
 static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
 static string Key(Vector3 a,Vector3 b,Vector3 c,Color32 col){
  return a.x.ToString("R")+"|"+a.y.ToString("R")+"|"+a.z.ToString("R")+";"+
         b.x.ToString("R")+"|"+b.y.ToString("R")+"|"+b.z.ToString("R")+";"+
         c.x.ToString("R")+"|"+c.y.ToString("R")+"|"+c.z.ToString("R")+";"+col.r+"|"+col.g+"|"+col.b+"|"+col.a;
 }
 static Dictionary<string,int> Audit(SolarDistrict g,int district){
  Check(g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"mesh streams");
  var invariant=new Dictionary<string,int>();
  bool[] decks=new bool[3];
  for(int i=0;i<g.indices.Count;i+=3){
   int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];
   Check(a>=0&&b>=0&&c>=0&&a<g.pos.Count&&b<g.pos.Count&&c<g.pos.Count,"mesh index");
   Vector3 p=g.pos[a],q=g.pos[b],r=g.pos[c],n=Vector3.Cross(q-p,r-p);
   Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"degenerate triangle or winding, district "+district);
   float lx=Math.Min(p.x,Math.Min(q.x,r.x)),hx=Math.Max(p.x,Math.Max(q.x,r.x)),ly=Math.Min(p.y,Math.Min(q.y,r.y)),hy=Math.Max(p.y,Math.Max(q.y,r.y));
   Check(hx<=-3.10f || lx>=3.10f || hy<=.021f || ly>=4.20f,"unexpected geometry in lane clearance "+district);
   if(Math.Abs(ly)<.00001f&&Math.Abs(hy)<.00001f&&Math.Abs(p.z)+Math.Abs(q.z)+Math.Abs(r.z)>=32f&&g.norm[a].y>.99f){
    for(int lane=-1;lane<=1;lane++)if(lx<lane*2.25f&&hx>lane*2.25f)decks[lane+1]=true;
   }
   // Sea and every original driving-surface / lane-marking face must be byte-equivalent.
   // Leaf projection decals (tag 90) deliberately get lighter with Balanced foliage.
   if(g.colors[a].a==103||(lx<3.41f&&hx>-3.41f&&ly>=-.00001f&&hy<=.021f&&g.colors[a].a!=90)){
    string k=Key(p,q,r,g.colors[a]);int old;invariant.TryGetValue(k,out old);invariant[k]=old+1;
   }
  }
  for(int i=0;i<3;i++)Check(decks[i],"missing lane "+i);
  return invariant;
 }
 static int Main(){
  int hv=0,lv=0,ht=0,lt=0;
  for(int id=0;id<12;id++){
   var high=new SolarDistrict(id);var low=new SolarDistrict(id,false);
   var x=Audit(high,id);var y=Audit(low,id);
   Check(x.Count==y.Count,"identical sea and road face set");
   foreach(var kv in x){int n;Check(y.TryGetValue(kv.Key,out n)&&n==kv.Value,"protected water/lane triangle unchanged");}
   Check(low.indices.Count<high.indices.Count,"every district really reduced");
   Check(low.pos.Count<high.pos.Count,"every district really reduces vertex streams");
   hv+=high.pos.Count;lv+=low.pos.Count;ht+=high.indices.Count/3;lt+=low.indices.Count/3;
   Console.WriteLine("District "+id+": Ultra "+high.indices.Count/3+" tri, Balanced "+low.indices.Count/3+" tri, "+x.Count+" protected road/sea faces");
  }
  Check(lt<ht*.85,"meaningful >15% triangle saving");
  Check(lv<hv*.85,"meaningful >15% vertex saving");
  Console.WriteLine("PASS: "+count+" geometry assertions; Ultra "+hv+" vertices/"+ht+" triangles, Balanced "+lv+"/"+lt+"; triangles reduced "+(100.0*(ht-lt)/ht).ToString("F1")+"%, no lane/water changes.");
  return 0;
 }
}
