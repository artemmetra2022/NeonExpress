using System;
using UnityEngine;
using NeonExpress;
static class SilverlineChecks{
 static int n;
 static void Check(bool state,string what){if(!state)throw new Exception(what);n++;}
 public static void Main(){
  double minSpare=9;int sweep=0;
  for(int row=0;row<192;row++){
   double abs=EncounterPlan.Z(row);float z=(float)(abs%384);float yaw=RouteRibbon.Yaw(z);
   double angle=yaw*Math.PI/180,si=Math.Sin(angle),co=Math.Cos(angle);
   foreach(HazardKind k in new[]{HazardKind.Barrier,HazardKind.Beam,HazardKind.Block}){
    var sz=HazardGeometry.ColliderSize(k);float w=sz.x*.5f,d=sz.z*.5f;
    var extent=HazardFrame.DepthExtent(yaw,w,d);
    for(int sign=-1;sign<=1;sign+=2)for(int other=-1;other<=1;other+=2){
     double dx=co*sign*w+si*other*d,dz=-si*sign*w+co*other*d;
     var local=HazardFrame.FromWorld((float)dx,(float)dz,yaw);
     Check(Math.Abs(local.X-sign*w)<.000003 && Math.Abs(local.Z-other*d)<.000003,"collider frame inverts rotated corner");
     Check(Math.Abs(dz)+.32<=extent,"world broadphase contains inflated corner");
    }
    for(int step=0;step<22;step++){
     double zz=-1.05+step*.1;
     var pass=HazardFrame.FromWorld(2.25f+RouteRibbon.Center(z+(float)zz)-RouteRibbon.Center(z),(float)zz,yaw);
     minSpare=Math.Min(minSpare,Math.Abs(pass.X)-w-.32);
    }
    for(int side=-1;side<=1;side+=2){
     HazardFrame.Sample a=new HazardFrame.Sample(side*(w+.34f),-2),b=new HazardFrame.Sample(side*(w+.48f),2);
     float lo,hi,mid;Check(HazardFrame.Sweep(a,b,d,out lo,out hi,out mid),"crossing fast diagonally");
     Check(0<lo&&lo<=mid&&mid<=hi&&hi<1,"near observation bounded to actual longitudinal slab");
     Check(Math.Abs(a.Z+(b.Z-a.Z)*lo+d+.32)<.000005&&Math.Abs(a.Z+(b.Z-a.Z)*hi-d-.32)<.000005,"ordered boundaries");
     var distant=new HazardFrame.Sample(0,d+1);Check(!HazardFrame.Sweep(distant,distant,d,out lo,out hi,out mid),"no award beyond box depth");sweep++;
    }
   }
  }
  Check(minSpare>.89,"each safe adjacent lane fits capsule around curved sites");
  for(int i=0;i<=100;i++)for(int other=1;other<=2;other++){
   float w=i*.01f;BoneWeight a=SolarHeroes.OrderedWeight(other,w);
   Check(a.weight0>=a.weight1&&Math.Abs(a.weight0+a.weight1-1)<.000001,"normalized, decreasing Unity skin weights");
   Check(Math.Abs((a.boneIndex0==other?a.weight0:a.weight1)-w)<.000001,"weight remains on its intended bone");
  }
  var cars=DistrictGeometry.AirCars();
  int lit=0;for(int i=0;i<cars.pos.Count;i++){Vector3 p=cars.pos[i];Check(Math.Abs(p.x)<6.9f&&Math.Abs(p.z)<1.17f&&p.y>.03&&p.y<2.8,"car shell, wheels and roof within gauge");if(cars.colors[i].a==255)lit++;}
  Check(lit>18,"local lights in actual car mesh");
  for(int k=0;k<cars.indices.Count;k+=3){Vector3 a=cars.pos[cars.indices[k]],b=cars.pos[cars.indices[k+1]],c=cars.pos[cars.indices[k+2]];
   Check(Vector3.Cross(b-a,c-a).sqrMagnitude>1e-14,"nondegenerate tram geometry");}
  for(int i=0;i<2200;i++){
   float t=i*.01f,x=AirRailMotion.X(t);Check(Math.Abs(x)+6.85f<24.75f,"cars stay on guideway");
   Check(Math.Abs(x-AirRailMotion.X(t+AirRailMotion.Period))<.0001f,"continuous motion period");
   Check(Math.Abs(x-AirRailMotion.X(t+.01f))<.049f,"no position jumps");}
  for(int k=-1920;k<=1920;k++){float z=k*.25f;int a=AirRailMotion.FirstCopy(z);
   float rear=AirRailMotion.Chainage+a*384;Check(rear<=z+.001&&rear+384>z-.001,"nearby repeated crossing");
   Check(AirRailMotion.FirstCopy(z+384)==a+1,"origin reset preserves crossing");}
  Console.WriteLine("PASS: "+n+" Silverline assertions. 192 curved rows; "+sweep+" local slab crossings; minimum adjacent capsule clearance "+minSpare.ToString("F3")+" m. Tram "+cars.indices.Count/3+" triangles. Not Unity Physics or Android FPS.");
 }
}
