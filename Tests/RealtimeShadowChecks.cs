using System;
using UnityEngine;
using NeonExpress;
static class RealtimeShadowChecks {
 static int n;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);n++;}
 static void Near(float a,float b,float eps,string msg)=>Check(Math.Abs(a-b)<eps,msg);
 static void Main(){
  foreach(bool ultra in new[]{false,true})
   foreach(bool wanted in new[]{false,true})
    foreach(bool supported in new[]{false,true})
     foreach(bool direct in new[]{false,true}){
      var p=RealtimeShadowPolicy.Choose(ultra,wanted,supported,direct);
      Check(p.Active==(ultra&&wanted&&supported),"effective gate exactly Ultra + preference + capability");
      Check(p.Cascades==(p.Active&&!direct?2:0),"mobile/direct map single; desktop 2 if active");
      Check(p.Resolution==(direct?1024:2048),"atlas budget");
      Check(p.Distance==(direct?48:64),"maximum live distance");
      Check(p.Split>0&&p.Split<1,"valid split");
     }
  Vector3[] source={new Vector3(-.63f,.69f,-.35f),new Vector3(-.64f,.52f,.56f),new Vector3(-.47f,.72f,-.38f),new Vector3(.63f,.66f,-.41f)};
  float[] strengths={.55f,.78f,.72f,.80f};
  for(int i=0;i<4;i++){
   var t=(RouteTheme)i;var d=RealtimeShadowPolicy.Direction(t);
   Near(d.magnitude,1,1e-5f,"unit key direction");
   Check(d.y>.45f,"light above world");
   Check(Vector3.Dot(d,source[i].normalized)>.99999f,"exact art direction");
   Near(RealtimeShadowPolicy.Strength(t),strengths[i],1e-5f,"theme strength");
   // Projection from a meaningful physical object top back to y=0. Shader light
   // and real caster travel in opposite direction, away from key.
   float h=2;Vector3 projection=-d*h/d.y;
   Near(projection.y,-h,1e-5f,"ground projection");
   Check(Vector3.Dot(new Vector3(projection.x,0,projection.z),new Vector3(d.x,0,d.z))<0,"shadow casts away from directional key");
   Check(projection.magnitude<5,"short useful physical footprint");
  }
  Check(RealtimeShadowPolicy.Bias>0&&RealtimeShadowPolicy.Bias<.1f,"conservative depth bias");
  Check(RealtimeShadowPolicy.NormalBias>0&&RealtimeShadowPolicy.NormalBias<.4f,"normal bias bounds");
  Console.WriteLine("PASS: "+n+" effective-shadow/atlas/direction checks (no Unity PlayMode or mobile FPS claim).");
 }
}
