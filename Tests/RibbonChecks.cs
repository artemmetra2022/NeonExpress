using System;
using UnityEngine;
using NeonExpress;
static class RibbonChecks{
 static int n;
 static void Check(bool v,string m){n++;if(!v)throw new Exception(m);}
 static void Close(float a,float b,float e,string m){Check(Math.Abs(a-b)<e,m);}
 public static void Main(){
  float lo=0,hi=0;
  for(int j=-1536;j<=3072;j++){float z=j*.25f;float cx=RouteRibbon.Center(z);lo=Math.Min(cx,lo);hi=Math.Max(cx,hi);
   Close(RouteRibbon.Center(z+384),cx,.00002f,"rebase periodic");
   for(int l=-1;l<=1;l++){var pt=RouteRibbon.ToWorld(l*2.25f,0,z);var local=RouteRibbon.ToTrack(pt);Close(local.x,l*2.25f,.000003f,"lane inverse");Close(local.z,z,.000003f,"chainage");Check(Math.Abs(pt.x)+.32f<RouteRibbon.GroundWidth*.5f,"under physical floor");}
   Check(Math.Abs(RouteRibbon.Slope(z))<.32f,"bounded lateral grade");
  }
  Check(hi-lo>30,"real physical lateral excursion");
  for(int i=0;i<12;i++){
   float z=32*i;Close(RouteRibbon.Center(z-.0001f),RouteRibbon.Center(z+.0001f),.0001f,"continuous curve joint");
   for(int l=-1;l<=1;l++){var g=new System.Collections.Generic.List<Vector3>{new Vector3(l*2.25f,0,0),new Vector3(l*2.25f,0,32)};
     var normals=new System.Collections.Generic.List<Vector3>{Vector3.up,Vector3.up};
     RouteRibbon.Bake(g,normals,i);for(int k=0;k<2;k++)Close(g[k].x,RouteRibbon.ToWorld(l*2.25f,0,z+32*k).x,.00001f,"render mesh and physical track coincide");}
  }
  int postMax=0;long worldTris=0;long[] modeTris=new long[3];
  for(int mode=0;mode<3;mode++)for(int section=0;section<12;section++){
   System.Collections.Generic.List<Vector3> pos,nrm;System.Collections.Generic.List<int> ix;System.Collections.Generic.List<Color32> col;
   if(mode==0){var d=new DistrictGeometry(section);pos=d.pos;nrm=d.norm;ix=d.indices;col=d.colors;}
   else{var d=new SolarDistrict(section,mode==2);pos=d.pos;nrm=d.norm;ix=d.indices;col=d.colors;}
   RouteRibbon.Bake(pos,nrm,section,col,ix);postMax=Math.Max(postMax,pos.Count);worldTris+=ix.Count/3;modeTris[mode]+=ix.Count/3;
   Check(pos.Count==col.Count&&pos.Count==nrm.Count&&ix.Count%3==0,"complete curved vertex streams");
   for(int ti=0;ti<ix.Count;ti+=3){
    int a=ix[ti],b=ix[ti+1],c=ix[ti+2];Check(a>=0&&b>=0&&c>=0&&a<pos.Count&&b<pos.Count&&c<pos.Count,"valid actual indices");
    Vector3 x=pos[a],y=pos[b],v=pos[c];Check(Vector3.Cross(y-x,v-x).sqrMagnitude>5e-17f,"post-slice nondegenerate");
    float absZ=section*32;float lx=x.x-RouteRibbon.Center(absZ+x.z),ly=y.x-RouteRibbon.Center(absZ+y.z),lv=v.x-RouteRibbon.Center(absZ+v.z);
    if(Math.Abs(x.y)<.025f&&Math.Abs(y.y)<.025f&&Math.Abs(v.y)<.025f&&Math.Abs(lx)<3.42f&&Math.Abs(ly)<3.42f&&Math.Abs(lv)<3.42f){
     float zz=absZ+(x.z+y.z+v.z)/3f,me=(x.x+y.x+v.x)/3f-(lx+ly+lv)/3f;
     Close(me,RouteRibbon.Center(zz),.025f,"rendered curved lane stays within 2.5cm of collision coordinates");
    }
   }
   Check(pos.Count<65535,"post-bend mobile section fits 16bit");
  }
  Console.WriteLine("Baked triangles: night "+modeTris[0]+", solar Balanced "+modeTris[1]+", solar Ultra "+modeTris[2]+".");
  for(int k=0;k<12;k++)Close(RouteRibbon.Slope(k*32-.0001f),RouteRibbon.Slope(k*32+.0001f),.00001f,"C1 tangent across section");
  Console.WriteLine("Physical baked meshes across Night and both solar LOD: "+worldTris+" triangles, maximum "+postMax+" vertices per section.");
  foreach(int hz in new int[]{30,60,120})foreach(float speed in new float[]{13,23,30}){
   var m=new RunnerKinematics();float x=0,z=0;int lastCommand=-1;var dt=1f/hz;float maxErr=0;
   for(int j=0;j<hz*92;j++){
    var cmd=new RunnerInputFrame();int section=(int)Math.Floor((m.Distance+12)/72);
    if(section!=lastCommand){cmd.Lane=section%4==0||section%4==3?1:-1;lastCommand=section;}
    float loc=RouteRibbon.ToTrack(new Vector3(x,0,z)).x;var step=m.Advance(cmd,loc,dt,true,speed,2.25f,13,2.05f,24,.72f);
    x+=step.X+RouteRibbon.Center(z+step.Z)-RouteRibbon.Center(z);z+=step.Z;
    if(z>=384)z-=384;m.Contact(true,false,step.Z);
    var recover=RouteRibbon.ToTrack(new Vector3(x,0,z)).x;
    maxErr=Math.Max(maxErr,Math.Abs(recover-(loc+step.X)));
    Check(Math.Abs(recover)<2.251f&&Math.Abs(x)+.32f<23,"3-lane containment");
   }
   Check(maxErr<.00002f,"no drift during rebase/motion");
  }
  Console.WriteLine("PASS: "+n+" physical ribbon/mesh/lane/rebase assertions, 3 rates × 3 speeds; visible excursion "+(hi-lo).ToString("F1")+" m. No Unity Physics/phone claim.");
 }
}
