// Compile against NeonExpress.Runtime.dll and official UnityEngine.CoreModule.dll.
// Pure geometry extraction; no Unity Player runtime or invented layouts.
using System;using System.Collections.Generic;using System.IO;using UnityEngine;using NeonExpress;
static class ExportVectorRouteHazards {
 static void Main(string[] args){
  if(args.Length!=1)throw new ArgumentException("mesh output directory");
  foreach(int theme in new[]{0,1,2}){
   RouteRibbon.SetTheme(theme==0?RouteTheme.Snow:RouteTheme.Canyon);
   float distance=theme==0?72f:theme==1?330f:12f;
   var vertices=new List<float>();
   for(int row=HazardCourse.FirstPooledRow(distance);row<HazardCourse.FirstPooledRow(distance)+HazardCourse.Capacity;row++){
    float z=EncounterPlan.Z(row),yaw=RouteRibbon.Yaw(z)*Mathf.Deg2Rad,co=Mathf.Cos(yaw),si=Mathf.Sin(yaw);
    var route=row<EncounterPlan.FirstForkRow?RouteKind.Training:RouteKind.Safe;
    for(int lane=-1;lane<=1;lane++){
     var kind=EncounterPlan.At(row,lane,route);if(kind==HazardKind.None)continue;
     var g=new HazardGeometry(kind);var anchor=RouteRibbon.ToWorld(lane*RunnerMotor.LaneWidth,0,z);
     int begin=vertices.Count;
     foreach(int i in g.indices){
      var v=g.pos[i];var n=g.norm[i];var c=g.colors[i];
      var p=new Vector3(anchor.x+v.x*co+v.z*si,v.y,anchor.z+v.z*co-v.x*si);
      var nn=new Vector3(co*n.x+si*n.z,n.y,co*n.z-si*n.x);var t=RouteRibbon.ToTrack(p);
      vertices.AddRange(new float[]{p.x,p.y,p.z,nn.x,nn.y,nn.z,c.r/255f,c.g/255f,c.b/255f,c.a/255f,t.x,t.y,t.z});
     }
     // Exact subset of the full pooled geometry, for occlusion-reference
     // beauty suppression without affecting depth/shadow data.
     if(theme==2&&row==1&&lane==0){
      using(var subset=new BinaryWriter(File.Create(Path.Combine(args[0],"hazard-2-beam-113.bin")))){
       for(int k=begin;k<vertices.Count;k++)subset.Write(vertices[k]);
      }
     }
     Console.WriteLine(theme+" "+row+" "+lane+" "+kind+" "+z);
    }
   }
   using(var w=new BinaryWriter(File.Create(Path.Combine(args[0],"hazard-"+theme+".bin")))){foreach(float v in vertices)w.Write(v);}
  }
 }
}
