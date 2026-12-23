using System;
using UnityEngine;
using NeonExpress;
static class SolarDistrictChecks{
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static int Main(){
  int vertices=0,triangles=0,sea=0;
  for(int id=0;id<12;id++){
   var g=new SolarDistrict(id);
   Check(g.pos.Count>1000&&g.pos.Count<65535&&g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"streams budget");
   bool[] decks=new bool[3];
   for(int i=0;i<g.indices.Count;i+=3){
    int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];
    Vector3 p=g.pos[a],q=g.pos[b],r=g.pos[c];
    Vector3 n=Vector3.Cross(q-p,r-p);
    Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"degenerate triangle or winding, district "+id);
    float lx=Math.Min(p.x,Math.Min(q.x,r.x)),hx=Math.Max(p.x,Math.Max(q.x,r.x)),ly=Math.Min(p.y,Math.Min(q.y,r.y)),hy=Math.Max(p.y,Math.Max(q.y,r.y));
    Check(hx<=-3.10f || lx>=3.10f || hy<=.021f || ly>=4.20f,"unexpected geometry in lane clearance "+id+" x="+lx+" to "+hx+" y="+ly+" to "+hy);
    if(Math.Abs(ly)<.00001f&&Math.Abs(hy)<.00001f&&Math.Abs(p.z)+Math.Abs(q.z)+Math.Abs(r.z)>=32f&&g.norm[a].y>.99f){
      for(int lane=-1;lane<=1;lane++)if(lx<lane*2.25f&&hx>lane*2.25f)decks[lane+1]=true;
    }
    if(g.colors[a].a==103)sea++;
   }
   for(int i=0;i<3;i++)Check(decks[i],"missing lane "+i);
   vertices+=g.pos.Count;triangles+=g.indices.Count/3;
   Console.WriteLine("Solar "+id+": "+g.pos.Count+" vertices, "+g.indices.Count/3+" triangles");
  }
  Check(sea>=12*6,"coastal shader class");
  Console.WriteLine("PASS: "+vertices+" vertices, "+triangles+" nondegenerate triangles, 36 lane decks, "+sea+" sea triangles, jump envelope.");
  return 0;
 }
}
