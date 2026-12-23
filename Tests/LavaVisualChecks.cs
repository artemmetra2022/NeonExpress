using System;
using UnityEngine;
using NeonExpress;
// Pure check against the actual game mesh vertex generator and declared collision footprint.
// This verifies no part of the physical molten rectangle is hidden by the safe outer rim.
static class LavaVisualChecks {
 static int n;
 static void Check(bool yes,string s){if(!yes)throw new Exception(s);++n;}
 static void Near(float a,float b,float e,string s)=>Check(Math.Abs(a-b)<e,s);
 static float Area(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
 static void Main(){
  RouteRibbon.SetTheme(RouteTheme.Canyon);
  int scenarios=0;
  for(int index=0;index<120;index++){
   LavaSpec spec;if(!LavaPlan.TryAt(index,out spec))continue;
   float z=(float)(spec.Z%RouteRibbon.Period);var local=new Vector2[21*13];int raised=0,low=0;
   for(int j=0;j<=12;j++)for(int i=0;i<=20;i++){
    Vector2 uv;Vector3 v=LavaCourse.VisualPoint(i,j,spec,z,out uv);
    float x=v.x-RouteRibbon.Center(z+v.z)-spec.X;
    Near(uv.x,x/(2*LavaPlan.HalfWidth)+.5f,3e-6f,"physical x=>UV with curvature");
    Near(uv.y,v.z/(2*LavaPlan.HalfDepth)+.5f,3e-6f,"physical z=>UV");
    Check(v.y>.005f && v.y+.012f<.18f,"visual crest plus bounded animation stays below clear jump height");
    if(i==0||i==20||j==0||j==12)Check(v.y<.04f,"safe basalt rim is low, not a decoy marker");
    if(i==0){Check(x<-LavaPlan.HalfWidth-.033f,"left border outward");Check(x>=-LavaPlan.HalfWidth-.122f,"left border bound");}
    if(i==20){Check(x>LavaPlan.HalfWidth+.033f,"right border outward");Check(x<=LavaPlan.HalfWidth+.122f,"right border bound");}
    if(j==0){Check(v.z<-LavaPlan.HalfDepth-.033f,"near border outward");Check(v.z>=-LavaPlan.HalfDepth-.122f,"near border bound");}
    if(j==12){Check(v.z>LavaPlan.HalfDepth+.033f,"far border outward");Check(v.z<=LavaPlan.HalfDepth+.122f,"far border bound");}
    if(i>0&&i<20&&j>0&&j<12)Check(uv.x>0&&uv.x<1&&uv.y>0&&uv.y<1,"interior remains molten");
    if(i>0&&i<20&&j>0&&j<12){if(v.y>.09f)raised++;if(v.y<.07f)low++;}
    local[j*21+i]=new Vector2(x,v.z);
   }
   Check(raised>=8&&low>30,"real interior relief and lower liquid coexist");
   for(int j=0;j<12;j++)for(int i=0;i<20;i++){
    int a=j*21+i,b=a+21;
    Check(Area(local[a],local[b],local[a+1])<-.00001f,"unfolded first triangle");
    Check(Area(local[a+1],local[b],local[b+1])<-.00001f,"unfolded second triangle");
   }
   // Explicitly test physical collision rectangle coverage, including all boundary
   // grid points. Triangles interpolate the same UV mapping linearly.
   if(scenarios<12)for(int j=0;j<=20;j++)for(int i=0;i<=40;i++){
    var p=new Vector2((i/20f-1)*LavaPlan.HalfWidth,(j/10f-1)*LavaPlan.HalfDepth);
    bool covered=false;
    for(int jj=0;jj<12&&!covered;jj++)for(int ii=0;ii<20&&!covered;ii++){
     int a=jj*21+ii,b=a+21;
     covered=(Area(local[a],local[b],p)<=.00001f&&Area(local[b],local[a+1],p)<=.00001f&&Area(local[a+1],local[a],p)<=.00001f)||
      (Area(local[a+1],local[b],p)<=.00001f&&Area(local[b],local[b+1],p)<=.00001f&&Area(local[b+1],local[a+1],p)<=.00001f);
    }
    Check(covered,"all lethal ground including corners visible on mesh");
   }
   scenarios++;
  }
  Console.WriteLine("PASS: "+n+" authentic lava mesh UV, outward safe rim, height, winding and collision coverage checks, "+scenarios+" pools.");
 }
}
