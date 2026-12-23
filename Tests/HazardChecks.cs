using System;
using UnityEngine;
using NeonExpress;
static class HazardChecks {
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static int Main(){
  int vertices=0,triangles=0,emissive=0;
  foreach(HazardKind kind in new[]{HazardKind.Barrier,HazardKind.Beam,HazardKind.Block}){
   var g=new HazardGeometry(kind);
   Vector3 size=HazardGeometry.ColliderSize(kind),center=HazardGeometry.ColliderCenter(kind);
   Check(g.pos.Count>50&&g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"mesh streams "+kind);
   const float tolerance=.0025f;
   float lo=float.MaxValue,hi=float.MinValue;
   for(int i=0;i<g.pos.Count;i++){
    Vector3 p=g.pos[i]-center;
    lo=Math.Min(lo,g.pos[i].y);hi=Math.Max(hi,g.pos[i].y);
    Check(Math.Abs(p.x)<=size.x*.5f+tolerance&&Math.Abs(p.y)<=size.y*.5f+tolerance&&Math.Abs(p.z)<=size.z*.5f+tolerance,"visual/collider envelope "+kind+" "+g.pos[i]);
    if(g.colors[i].a==255)emissive++;
   }
   for(int i=0;i<g.indices.Count;i+=3){
    int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];
    Vector3 n=Vector3.Cross(g.pos[b]-g.pos[a],g.pos[c]-g.pos[a]);
    Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"degenerate triangle or winding "+kind);
   }
   Check(size.x*.5f+.32f < 2.25f,"neighbor lane must clear collider");
   if(kind==HazardKind.Barrier)Check(size.y<1.0f&&hi>=.75f,"jump obstacle dimensions");
   if(kind==HazardKind.Beam)
      Check(lo>=.82f+.15f && lo<1.94f && hi>=2.05f+1.94f,"only under-slide or lane change");
   if(kind==HazardKind.Block)Check(lo<=.02f&&hi>=2.05f+1.94f,"lane change obstacle dimensions");
   vertices+=g.pos.Count;triangles+=g.indices.Count/3;
   Console.WriteLine(kind+": "+g.pos.Count+" vertices, "+g.indices.Count/3+" triangles, "+lo+".."+hi+" m");
  }
  Check(emissive>80,"legible obstacle lighting");
  Console.WriteLine("PASS: "+vertices+" vertices, "+triangles+" nondegenerate triangles, aligned colliders, lane clearances, under-slide clearance.");
  return 0;
 }
}
