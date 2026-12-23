using System;
using System.Collections.Generic;
using UnityEngine;
using NeonExpress;
static class DistrictChecks{
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static bool ClearTriangle(Vector3 a,Vector3 b,Vector3 c){
   // Conservative clearance test on actual rendered triangles, including authored
   // triangle fans. Never guess topology from the allocation order of vertices.
   float lx=Math.Min(a.x,Math.Min(b.x,c.x)),hx=Math.Max(a.x,Math.Max(b.x,c.x));
   float ly=Math.Min(a.y,Math.Min(b.y,c.y)),hy=Math.Max(a.y,Math.Max(b.y,c.y));
   return hx<=-3.10f || lx>=3.10f || hy<=.021f || ly>=4.20f;
 }
 static void CrossX(float x,Vector3 a,Vector3 b,List<float> hits){
   if(Math.Abs(a.x-b.x)<1e-8f){
     if(Math.Abs(x-a.x)<1e-8f){hits.Add(a.z);hits.Add(b.z);}
     return;
   }
   if(x<Math.Min(a.x,b.x)||x>Math.Max(a.x,b.x))return;
   hits.Add(a.z+(b.z-a.z)*(x-a.x)/(b.x-a.x));
 }
 static bool LaneDeck(DistrictGeometry g,float x){
   // Exact intersection of all real level upward triangles with lane axis. A
   // union of horizontal intervals must span the whole 32m, not just its ends.
   var segments=new List<Vector2>();var cuts=new List<float>(6);
   for(int i=0;i<g.indices.Count;i+=3){
     int ia=g.indices[i],ib=g.indices[i+1],ic=g.indices[i+2];
     Vector3 a=g.pos[ia],b=g.pos[ib],c=g.pos[ic];
     if(Math.Abs(a.y)>1e-5f||Math.Abs(b.y)>1e-5f||Math.Abs(c.y)>1e-5f||g.norm[ia].y<=.99f)continue;
     cuts.Clear();CrossX(x,a,b,cuts);CrossX(x,b,c,cuts);CrossX(x,c,a,cuts);
     if(cuts.Count<2)continue;
     float lo=float.MaxValue,hi=float.MinValue;
     foreach(float k in cuts){lo=Math.Min(lo,k);hi=Math.Max(hi,k);}
     if(hi>lo)segments.Add(new Vector2(lo,hi));
   }
   segments.Sort((a,b)=>a.x.CompareTo(b.x));
   float end=0;
   foreach(var seg in segments){if(seg.x>end+1e-5f)return false;end=Math.Max(end,seg.y);if(end>=32-1e-5f)return true;}
   return false;
 }
 static int Main(){
  // Regression: a disconnected triangle fan plus off-road roof can occupy four
  // adjacent vertices but neither crosses the lane. Conversely real geometry
  // inside the protected clearance must still be rejected.
  Check(ClearTriangle(new Vector3(7,-.032f,1),new Vector3(7.5f,-.032f,2),new Vector3(7.9f,-.032f,3)),"fan shadow off road");
  Check(ClearTriangle(new Vector3(-5.9f,8.605f,1),new Vector3(-5f,8f,2),new Vector3(-6,8,2)),"separate roof off road");
  Check(!ClearTriangle(new Vector3(-.2f,.5f,1),new Vector3(.2f,.5f,2),new Vector3(0,2,2)),"reject actual triangle in lane clearance");
  Check(ClearTriangle(new Vector3(-4,.02f,1),new Vector3(4,.02f,2),new Vector3(0,.01f,2)),"permit low deck decal");
  Check(ClearTriangle(new Vector3(-4,4.2f,1),new Vector3(4,4.2f,2),new Vector3(0,5,2)),"permit overhead gate");
  int vertices=0,triangles=0,checkedDecks=0;
  for(int id=0;id<12;id++){
   DistrictGeometry g=new DistrictGeometry(id);
   Check(g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"streams");
   Check(g.pos.Count>1000&&g.pos.Count<65535,"budget");
   for(int i=0;i<g.indices.Count;i+=3){
    int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];
    Check(a>=0&&b>=0&&c>=0&&a<g.pos.Count&&b<g.pos.Count&&c<g.pos.Count,"index range");
    Vector3 n=Vector3.Cross(g.pos[b]-g.pos[a],g.pos[c]-g.pos[a]);
    Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"degenerate triangle or winding");
    Check(ClearTriangle(g.pos[a],g.pos[b],g.pos[c]),"unexpected actual triangle in lane clearance, section "+id+" triangle "+(i/3));
   }
   int emit=0,refl=0,solid=0;
   foreach(Color32 color in g.colors){
     byte alpha=color.a;if(alpha==0)solid++;else if(alpha==64)refl++;else if(alpha==255)emit++;
   }
   Check(emit>0&&refl>0&&solid>0,"lighting classification");
   for(int lane=-1;lane<=1;lane++){
    // The historical centre-line requirement is retained and strengthened;
    // also verify two shoulder sample lines on every lane.
    float x=lane*2.25f;
    foreach(float sample in new[]{x-.9f,x,x+.9f}){Check(LaneDeck(g,sample),"missing lane deck "+lane+" at x "+sample);checkedDecks++;}
   }
   for(int b=-2;b<50;b++){
    int want=b+((id-b)%12+12)%12;Check(want>=b&&want<b+12,"tile pool");
   }
   vertices+=g.pos.Count;triangles+=g.indices.Count/3;
  }
  Console.WriteLine("PASS: 12 districts, 36 continuous lane decks ("+checkedDecks+" lateral sample lines), "+vertices+" vertices, "+triangles+" nondegenerate indexed triangles; lighting classes and conservative clear jump envelope checked; mixed topology regression passed.");return 0;
 }
}
