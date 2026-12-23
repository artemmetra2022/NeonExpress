using UnityEngine;
using NeonExpress;
using System;
using System.IO;
static class ExpandedWorldChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static void Main(string[] args){
  int max=0;
  for(int mode=0;mode<2;mode++)for(int id=0;id<12;id++){
   int[] counts=new int[2];
   for(int lod=0;lod<2;lod++){
    var g=new ExpandedWorld(id,lod==0,mode==0);counts[lod]=g.pos.Count;
    int v=g.pos.Count;max=Math.Max(max,v);Check(v<60000&&v>1500&&g.norm.Count==v&&g.colors.Count==v,"section streams "+mode+"/"+id);
    bool[] deck=new bool[3];
    for(int k=0;k<g.indices.Count;k+=3){
     int a=g.indices[k],b=g.indices[k+1],c=g.indices[k+2];Check(a>=0&&b>=0&&c>=0&&a<v&&b<v&&c<v,"indices");
     Vector3 p=g.pos[a],q=g.pos[b],r=g.pos[c];Vector3 n=Vector3.Cross(q-p,r-p);
     Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.75f,"winding "+mode+"/"+id+"/"+k);
     float lx=Math.Min(p.x,Math.Min(q.x,r.x)),hx=Math.Max(p.x,Math.Max(q.x,r.x)),ly=Math.Min(p.y,Math.Min(q.y,r.y)),hy=Math.Max(p.y,Math.Max(q.y,r.y));
     Check(hx<=-3.10f || lx>=3.10f || hy<=.021f || ly>=4.20f,"running clearance "+mode+"/"+id+"/"+k);
     if(Math.Abs(ly)<.00001f&&Math.Abs(hy)<.00001f&&Math.Abs(p.z)+Math.Abs(q.z)+Math.Abs(r.z)>=32f&&g.norm[a].y>.99f)
      for(int lane=-1;lane<=1;lane++)if(lx<lane*2.25f&&hx>lane*2.25f)deck[lane+1]=true;
    }
    foreach(bool d in deck)Check(d,"lane floor continuous");
    RouteRibbon.SetTheme(mode==0?RouteTheme.Snow:RouteTheme.Canyon);
    RouteRibbon.Bake(g.pos,g.norm,id,g.colors,g.indices);v=g.pos.Count;max=Math.Max(max,v);
    Check(v<65535,"baked section 16bit budget");
    if(args.Length>0&&lod==0){using(var w=new BinaryWriter(File.Create(Path.Combine(args[0],mode+"_"+id+".bin")))){
       w.Write(v);w.Write(g.indices.Count);for(int k=0;k<v;k++){Vector3 p=g.pos[k],n=g.norm[k];Color32 c=g.colors[k];w.Write(p.x);w.Write(p.y);w.Write(p.z);w.Write(n.x);w.Write(n.y);w.Write(n.z);w.Write(c.r/255f);w.Write(c.g/255f);w.Write(c.b/255f);w.Write(c.a/255f);}foreach(int i in g.indices)w.Write(i);
    }}
   }
   Check(counts[0]>counts[1],"Balanced LOD savings "+mode+"/"+id);Console.WriteLine("Theme "+mode+" section "+id+" vertices Ultra/Balanced "+counts[0]+"/"+counts[1]);
  }
  Console.WriteLine("PASS: "+checks+" expanded world indices, winding, running and quality checks. "+max+" max section vertices (after bake).");
 }
}
