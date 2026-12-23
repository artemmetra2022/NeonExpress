using System;
using UnityEngine;
using NeonExpress;
static class ForkGantryChecks{
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static int Main(){
  var draft=ForkGantry.BuildDraft();
  Check(draft.pos.Count>100&&draft.pos.Count<1024,"one small waypoint mesh");
  Check(draft.pos.Count==draft.norm.Count&&draft.pos.Count==draft.colors.Count&&draft.indices.Count%3==0,"streams aligned");
  float xmin=float.MaxValue,xmax=-float.MaxValue,ymin=float.MaxValue,ymax=-float.MaxValue;
  int ice=0,gold=0,paper=0;
  for(int i=0;i<draft.pos.Count;i++){
   var v=draft.pos[i];var c=draft.colors[i];xmin=Math.Min(xmin,v.x);xmax=Math.Max(xmax,v.x);ymin=Math.Min(ymin,v.y);ymax=Math.Max(ymax,v.y);
   Check(v.y>4.5f&&Math.Abs(v.x)<3.7f&&v.z<=0&&v.z>=-.06f,"gantry above jump envelope, close to branch marker");
   if(c.a==255&&c.r==108)ice++;
   if(c.a==255&&c.r==255)gold++;
   if(c.a==255&&c.r==237)paper++;
  }
  Check(xmin<-3.5f&&xmax>3.5f&&ymin>=4.75f&&ymax<=6.2f,"wide, elevated sign bounds");
  Check(ice>16&&gold>16&&paper>96,"both route colours, dense vector Cyrillic lettering");
  for(int i=0;i<draft.indices.Count;i+=3){
   int a=draft.indices[i],b=draft.indices[i+1],c=draft.indices[i+2];
   Check(a>=0&&b>=0&&c>=0&&a<draft.pos.Count&&b<draft.pos.Count&&c<draft.pos.Count,"triangle valid");
   Vector3 n=Vector3.Cross(draft.pos[b]-draft.pos[a],draft.pos[c]-draft.pos[a]);
   Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,Vector3.back)>.999f,"front-facing nondegenerate lettering");
  }
  Console.WriteLine("PASS: fork gantry one draw mesh, "+draft.pos.Count+" vertices/"+draft.indices.Count/3+" triangles, y="+ymin+".."+ymax+"m, cyan/gold/paper strokes.");
  return 0;
 }
}
