using System;
using System.Collections.Generic;
using UnityEngine;
using NeonExpress;
static class StreetMotionChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
 static void ActorChecks(){
  foreach(StreetStoryGeometry.Pose pose in Enum.GetValues(typeof(StreetStoryGeometry.Pose)))foreach(bool day in new[]{false,true})foreach(bool high in new[]{false,true}){
   var p=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();var ix=new List<int>();
   var q=new List<Vector3>();var m=new List<Vector3>();var d=new List<Color32>();var jx=new List<int>();var marks=new List<StreetMotion.Mark>();
   StreetStoryGeometry.Actor(p,n,c,ix,new Vector3(6,0,8),73,1,pose,day,high);
   StreetStoryGeometry.Actor(q,m,d,jx,new Vector3(6,0,8),73,1,pose,day,high,marks);
   Check(p.Count==q.Count&&ix.Count==jx.Count,"no actor duplicate or extra triangle");
   for(int i=0;i<p.Count;i++)Check(Same(p[i],q[i])&&Same(n[i],m[i])&&c[i].Equals(d[i]),"static actor vertex data unchanged");
   for(int i=0;i<ix.Count;i++)Check(ix[i]==jx[i],"triangle topology unchanged");
   Check(marks.Count==(pose==StreetStoryGeometry.Pose.Wave||pose==StreetStoryGeometry.Pose.Talk?1:0),"only gesturing forearm marked");
  }
 }
 static void District(List<Vector3> pos,List<Vector3> norm,List<Color32> colors,List<int> indices,List<StreetMotion.Mark> marks,int section,ref long encoded,ref int markedCount,ref float delta,ref float radial){
  int before=pos.Count;RouteRibbon.Bake(pos,norm,section,colors,indices);
  var uv=StreetMotion.MakeUV(pos.Count,marks,section);
  if(marks.Count==0){Check(uv==null,"unmarked tiles incur zero motion vertex payload");return;}
  Check(uv.Count==pos.Count,"complete vertex channel including new sliced road vertices");encoded+=16L*uv.Count;
  int seen=0;foreach(var mark in marks){
   var id=StreetMotion.Bake(mark,section);float code=Mathf.Abs(id.w);Check(code>=2&&code<3,"guard excludes default Unity UV zero/one");
   for(int k=mark.Start;k<mark.Start+mark.Count;k++){
    Check(k<before&&uv[k]==id,"metadata only on original forearm vertices");seen++;
    var p=pos[k];Vector3 pivot=new Vector3(id.x,id.y,id.z);float radius=(p-pivot).magnitude;
    Check(p.y>.20f&&Mathf.Abs(p.x-RouteRibbon.Center(section*32+p.z))>=4.5f,"moving vertices cannot be shoes/road");
    for(int f=0;f<=40;f++){
     float t=f*.25f;Vector3 v=StreetMotion.Rotate(p,id,t),newN=StreetMotion.Rotate(norm[k],id,t,true);
     float err=Mathf.Abs((v-pivot).magnitude-radius);radial=Mathf.Max(radial,err);
     Check(err<.000015f&&Mathf.Abs(newN.magnitude-1)<.000015f,"rigid elbow rotation, normals remain unit");
     Check(Mathf.Abs(v.x-RouteRibbon.Center(section*32+v.z))>=4.5f,"all moving vertices outside runner lanes");
     delta=Mathf.Max(delta,(v-p).magnitude);
    }
   }
  }
  for(int k=0;k<uv.Count;k++){
   if(uv[k].w==0){Check(Same(StreetMotion.Rotate(pos[k],uv[k],3f),pos[k]),"all road, feet and furniture vertices remain exactly static");}
   else Check(uv[k].w>=2||uv[k].w<=-2,"marked semantic range");
  }
  markedCount+=seen;
 }
 static int Main(){
  ActorChecks();
  foreach(RouteTheme theme in new[]{RouteTheme.Night,RouteTheme.Coast}){
   RouteRibbon.SetTheme(theme);
   foreach(bool high in theme==RouteTheme.Night?new[]{false}:new[]{true,false}){
    long extra=0;int marked=0,groups=0;float delta=0,radial=0;
    for(int i=0;i<12;i++){
     if(theme==RouteTheme.Night){var g=new DistrictGeometry(i);groups+=g.motions.Count;District(g.pos,g.norm,g.colors,g.indices,g.motions,i,ref extra,ref marked,ref delta,ref radial);}
     else {var g=new SolarDistrict(i,high);groups+=g.motions.Count;District(g.pos,g.norm,g.colors,g.indices,g.motions,i,ref extra,ref marked,ref delta,ref radial);}
    }
    Check(groups==(theme==RouteTheme.Night?4:8)&&delta>.025f&&delta<.13f,"small meaningful motion; no duplicated actors or moving legs");
    Console.WriteLine(theme+" / "+(high?"Ultra":"default/Balanced")+": "+groups+" gesturing forearms, "+marked+" moving vertices; max displacement="+(delta*1000).ToString("0.0")+"mm, radial error="+(radial*1000).ToString("0.0000")+"mm; optional UV2 payload "+extra+"B; 0 added triangles/draws.");
   }
  }
  foreach(bool high in new[]{true,false})for(int i=0;i<12;i++){
   var g=new ExpandedWorld(i,high,false);bool found=i==5||i==6;Check(found==(g.MiddleLandmarkTriangles>0),"exactly two unique mid-canyon accents");
   if(found){Check(g.MiddleLandmarkVertices>350&&g.MiddleLandmarkTriangles>100,"actual distinct landmark structure");Console.WriteLine("Canyon section "+i+" / "+(high?"Ultra":"Balanced")+": +"+g.MiddleLandmarkTriangles+" triangles, +"+g.MiddleLandmarkVertices+" vertices, 0 added batches");}
  }
  Console.WriteLine("PASS: "+checks+" street motion metadata, fixed feet, rigid transforms, lane clearance and actual landmark payload checks; not Unity Play Mode/GPU timing.");return 0;
 }
}
