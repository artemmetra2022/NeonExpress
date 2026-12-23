// Pure, fixed-60Hz reconstruction of the actual movement and FollowCamera
// formula. This is not a CharacterController or Unity Play Mode test.
using System;
using System.IO;
using System.Globalization;
using UnityEngine;
using NeonExpress;
static class ExportCanyonCameraLane {
 static Vector3 Desired(Vector3 p)=>RouteRibbon.ToWorld(RouteRibbon.ToTrack(p).x*.36f,3.05f+p.y*.25f,p.z-5.05f);
 static Vector3 Aim(Vector3 p)=>RouteRibbon.ToWorld(RouteRibbon.ToTrack(p).x*.24f,1.34f+p.y*.20f,p.z+7.7f);
 static readonly CultureInfo CI=CultureInfo.InvariantCulture;
 static void Write(StreamWriter w, params float[] a){
  for(int i=0;i<a.Length;i++){if(i>0)w.Write(",");w.Write(a[i].ToString("R",CI));}w.WriteLine();
 }
 static void Main(string[] args){
  if(args.Length!=1)throw new ArgumentException("mesh export directory");
  RouteRibbon.SetTheme(RouteTheme.Canyon);
  var beam=new HazardGeometry(HazardKind.Beam);var sz=HazardGeometry.ColliderSize(HazardKind.Beam);var c=HazardGeometry.ColliderCenter(HazardKind.Beam);
  float halfWidth=Mathf.Abs(c.x)+sz.x*.5f,halfDepth=Mathf.Abs(c.z)+sz.z*.5f;
  foreach(Vector3 v in beam.pos){halfWidth=Mathf.Max(halfWidth,Mathf.Abs(v.x));halfDepth=Mathf.Max(halfDepth,Mathf.Abs(v.z));}
  float anchor=EncounterPlan.Z(1),yaw=RouteRibbon.Yaw(anchor);
  using(var w=new StreamWriter(Path.Combine(args[0],"lava-camera-60hz.csv"))){
   w.WriteLine("speed,ahead_label,ahead_actual,lane,runner_x,runner_y,runner_z,cam_x,cam_y,cam_z,desired_x,desired_y,desired_z,aim_x,aim_y,aim_z,track_x,cam_track_x,cam_lag_z,passed_beam_hide,beam_half_width,beam_half_depth,beam_clear_depth");
   foreach(float speed in new[]{13f,30f}){
    var model=new RunnerKinematics();var p=RouteRibbon.ToWorld(0,0,0);
    var cam=Desired(p);Vector3 velocity=Vector3.zero;bool grounded=true;
    bool first=false,side=false,slide=false,center=false;int sample=0;float[] target={112f,118f};const float dt=1f/60f;
    while(sample<target.Length){
     var cmd=new RunnerInputFrame();double d=model.Distance;
     if(!first&&d>=EncounterPlan.Z(0)-speed*.4f){cmd.Add(Gesture.Jump);first=true;}
     if(!side&&d>=EncounterPlan.Z(0)+18){cmd.Add(Gesture.Right);side=true;}
     if(!slide&&d>=EncounterPlan.Z(1)-speed*.29f){cmd.Add(Gesture.Slide);slide=true;}
     if(side&&!center&&d>=EncounterPlan.Z(1)+3){cmd.Add(Gesture.Left);center=true;}
     var s=model.Advance(cmd,RouteRibbon.ToTrack(p).x,dt,grounded,speed,RunnerMotor.LaneWidth,13f,2.05f,24f,.72f);
     var next=new Vector3(p.x+s.X+RouteRibbon.Center(p.z+s.Z)-RouteRibbon.Center(p.z),Mathf.Max(0,p.y+s.Y),p.z+s.Z);
     grounded=next.y<=.00001f;model.Contact(grounded,false,next.z-p.z);p=next;
     Vector3 desired=Desired(p);cam=Vector3.SmoothDamp(cam,desired,ref velocity,.16f,Mathf.Infinity,dt);
     if(model.Distance>=target[sample]){
      var aim=Aim(p);float lag=desired.z-cam.z;
      Write(w,speed,142-target[sample],142-p.z,model.Lane,p.x,p.y,p.z,cam.x,cam.y,cam.z,desired.x,desired.y,desired.z,aim.x,aim.y,aim.z,RouteRibbon.ToTrack(p).x,RouteRibbon.ToTrack(cam).x,lag,HazardCourse.PassedBeamOcclusion(RouteTheme.Canyon,HazardKind.Beam,yaw,p.z,cam.z,anchor,halfWidth,halfDepth)?1f:0f,halfWidth,halfDepth,HazardFrame.DepthExtent(yaw,halfWidth,halfDepth));
      if(lag<.25f||lag>speed*.22f)throw new Exception("unexpected camera lag "+lag);
      sample++;
     }
    }
   }
  }
  Console.WriteLine("Exported actual RunnerKinematics and Vector3.SmoothDamp at 60Hz, 13m/s and 30m/s, with native proof gestures and nominal flat floor contact.");
 }
}
