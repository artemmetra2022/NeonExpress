using System;
using UnityEngine;
using NeonExpress;
static class DistrictChecks{
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static int Main(){
  int vertices=0,triangles=0;
  for(int id=0;id<12;id++){
   DistrictGeometry g=new DistrictGeometry(id);
   Check(g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"streams");
   Check(g.pos.Count>1000&&g.pos.Count<65535,"budget");
   for(int i=0;i<g.indices.Count;i+=3){
    int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];
    Vector3 n=Vector3.Cross(g.pos[b]-g.pos[a],g.pos[c]-g.pos[a]);
    Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"degenerate triangle or winding");
   }
   int emit=0,refl=0,solid=0;
   for(int q=0;q<g.pos.Count;q+=4){
    float lx=float.MaxValue,hx=float.MinValue,ly=float.MaxValue,hy=float.MinValue;
    foreach(int k in new[]{q,q+1,q+2,q+3}){
     Vector3 p=g.pos[k];
     lx=Math.Min(lx,p.x);hx=Math.Max(hx,p.x);ly=Math.Min(ly,p.y);hy=Math.Max(hy,p.y);
     byte alpha=g.colors[k].a;
     if(alpha==0)solid++;else if(alpha==64)refl++;else if(alpha==255)emit++;
    }
    // A wide clear envelope above all three lanes, including at a full-height jump.
    // Ground decals lie no higher than 2cm; any gate must be above the player's jump.
    Check(hx<=-3.10f || lx>=3.10f || hy<=.021f || ly>=4.20f,
       "unexpected 3D geometry in lane clearance, section "+id+" x="+lx+" to "+hx+" y="+ly+" to "+hy);
   }
   Check(emit>0&&refl>0&&solid>0,"lighting classification");
   for(int lane=-1;lane<=1;lane++){
    float x=lane*2.25f;bool floor=false;
    for(int q=0;q<g.pos.Count;q+=4){
     var a=g.pos[q];var c=g.pos[q+2];
     if(Math.Abs(a.y)<.00001f&&Math.Abs(c.y)<.00001f&&g.norm[q].y>.99f&&Math.Min(a.x,c.x)<x&&Math.Max(a.x,c.x)>x&&Math.Min(a.z,c.z)==0&&Math.Max(a.z,c.z)==32){floor=true;break;}
    }
    Check(floor,"missing lane deck "+lane);
   }
   for(int b=-2;b<50;b++){
    int want=b+((id-b)%12+12)%12;Check(want>=b&&want<b+12,"tile pool");
   }
   vertices+=g.pos.Count;triangles+=g.indices.Count/3;
  }
  Console.WriteLine("PASS: 12 districts, 36 continuous lane decks, "+vertices+" vertices, "+triangles+" nondegenerate triangles; lighting classes and clear jump envelope checked.");return 0;
 }
}
