// Numeric trace of the actual opt-in Linux ProofCapture lane selector through the real
// RunnerKinematics and new RouteRibbon. Conservative AABB contacts, not Unity Physics.
using System;
using UnityEngine;
using NeonExpress;
static class ProofTourChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static void Run(float baseSpeed,int fps){
   var m=new RunnerKinematics();var p=new RunProgress();var world=RouteRibbon.ToWorld(0,0,0);float dt=1f/fps;
   int frames=0,wraps=0,choices=0,shots=0;float[] capture={6,40,134,152,263,268};
   while(m.Distance<820){
      double before=m.Distance;Vector3 start=world;float x=RouteRibbon.ToTrack(start).x;
      int target=ProofCapture.SelectTourLane(m.Lane,before,p.ForkDistance,p.HazardAt);
      Check(target>=-1&&target<=1,"proof selects valid lane");
      var input=new RunnerInputFrame();if(target!=m.Lane){input.Add(target<m.Lane?Gesture.Left:Gesture.Right);choices++;}
      var step=m.Advance(input,x,dt,world.y<=.0001f,p.Speed(baseSpeed),RunnerMotor.LaneWidth,13,2.05f,24,.72f);
      step.X+=RouteRibbon.Center(start.z+step.Z)-RouteRibbon.Center(start.z);
      world+=new Vector3(step.X,step.Y,step.Z);world.y=Math.Max(0,world.y);m.Contact(world.y<=.0001f,false,world.z-start.z);
      Vector3 a=RouteRibbon.ToTrack(start),b=RouteRibbon.ToTrack(world);p.Advance(before,m.Distance,a.x,b.x,dt);
      if(before<EncounterPlan.Z(EncounterPlan.FirstForkRow)+5&&m.Distance>=EncounterPlan.Z(EncounterPlan.FirstForkRow)+5)
          Check(p.ForkChoice==-1&&p.RouteForRow(EncounterPlan.FirstForkRow)==RouteKind.Safe,"actual proof driver picks safe first fork and crosses branch");
      double offset=m.Distance-world.z;int next=EncounterPlan.Upcoming(before-2);
      for(int row=Math.Max(0,next-1);row<=next+1;row++){
         double hz=EncounterPlan.Z(row);float hLocal=(float)(hz-offset);
         for(int l=-1;l<=1;l++){
           HazardKind kind=p.HazardAt(row,l);if(kind==HazardKind.None)continue;
           Vector3 sz=HazardGeometry.ColliderSize(kind),ct=HazardGeometry.ColliderCenter(kind);
           float extent=sz.z*.5f+.32f;
           if(m.Distance<hz-extent||before>hz+extent)continue;
           float worldH=RouteRibbon.ToWorld(l*RunnerMotor.LaneWidth,0,hLocal).x;
           // Check both swept endpoints against the actual curved-world obstacle centre.
           // Over-conservative at the entry/exit of a row; passing establishes margin.
           float lateralA=Math.Abs(start.x-worldH)-(.32f+sz.x*.5f);
           float lateralB=Math.Abs(world.x-worldH)-(.32f+sz.x*.5f);
           float gapA=Math.Max(lateralA,Math.Max(start.y-(ct.y+sz.y*.5f),(ct.y-sz.y*.5f)-(start.y+RunnerMotor.Standing)));
           float gapB=Math.Max(lateralB,Math.Max(world.y-(ct.y+sz.y*.5f),(ct.y-sz.y*.5f)-(world.y+RunnerMotor.Standing)));
           Check(gapA>0&&gapB>0,"proof autopilot clipped curved-world obstacle row "+row+" at "+baseSpeed+"/"+fps);
         }
      }
      if(world.z>=RouteRibbon.Period){world.z-=RouteRibbon.Period;wraps++;}
      while(shots<capture.Length&&m.Distance>=capture[shots]){Check(m.Distance-capture[shots]<2,"capture checkpoint reached without teleport");shots++;}
      Check(++frames<fps*100,"proof route finishes");
   }
   Check(shots==capture.Length&&wraps>=2&&choices>=4,"all six checkpoints, real lane changes and rebase exercised");
   Check(Math.Abs(world.z+wraps*RouteRibbon.Period-m.Distance)<.02,"floating origin preserves chainage");
 }
 // The old first-three-obstacle proof must also survive the actual curved world positions.
 static void CoreChallenge(int fps){
   var m=new RunnerKinematics();var p=new RunProgress();var world=RouteRibbon.ToWorld(0,0,0);float dt=1f/fps,peak=0;
   bool jump=false,slide=false,slid=false,dash=false,capture=false;int frames=0;
   while(m.Distance<176){
      double before=m.Distance;Vector3 start=world;Vector3 a=RouteRibbon.ToTrack(start);float speed=p.Speed(13);
      var input=new RunnerInputFrame();
      if(!jump&&before>=EncounterPlan.Z(0)-speed*.40f){input.Add(Gesture.Jump);jump=true;}
      if(!slide&&before>=EncounterPlan.Z(1)-speed*.29f){input.Add(Gesture.Slide);slide=true;}
      if(!dash&&before>=EncounterPlan.Z(2)-11){Check(p.ChargesCollected==4&&p.CanDash&&p.TryDash()&&p.Energy01==0,"curved core proof fills and activates");dash=true;speed=p.Speed(13);}
      var step=m.Advance(input,a.x,dt,world.y<=.0001f,speed,RunnerMotor.LaneWidth,13,2.05f,24,.72f);
      step.X+=RouteRibbon.Center(start.z+step.Z)-RouteRibbon.Center(start.z);world+=new Vector3(step.X,step.Y,step.Z);world.y=Math.Max(0,world.y);m.Contact(world.y<=.0001f,false,world.z-start.z);
      Vector3 b=RouteRibbon.ToTrack(world);float height=m.Sliding?RunnerMotor.Sliding:RunnerMotor.Standing;peak=Math.Max(peak,world.y);slid|=m.Sliding;
      double offset=m.Distance-world.z;
      for(int row=0;row<3;row++){
          HazardKind k=EncounterPlan.At(row,0);double hz=EncounterPlan.Z(row);var sz=HazardGeometry.ColliderSize(k);var center=HazardGeometry.ColliderCenter(k);float extent=sz.z*.5f+.32f;
          if(p.IsBroken(row,0)||before>hz+extent||m.Distance<hz-extent)continue;
          float t=(float)Math.Max(0,Math.Min(1,(hz-before)/(m.Distance-before)));
          Vector3 point=start+(world-start)*t,canonical=a+(b-a)*t;
          float obstacleX=RouteRibbon.ToWorld(0,0,(float)(hz-offset)).x;
          float g=Math.Max(Math.Abs(point.x-obstacleX)-(.32f+sz.x*.5f),Math.Max(point.y-(center.y+sz.y*.5f),(center.y-sz.y*.5f)-(point.y+height)));
          if(g<=0){Check(p.TryBreak(k,row,0),"curved core jump/slide must clear, only block breaks");capture|=p.Dashing&&p.BlocksBroken==1;}
          else {p.ObserveNear(row,0,g);p.ObservePrecision(row,0,k,canonical.x,canonical.y,height,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);if(m.Distance>hz+extent)p.FinishNear(row,0);}
      }
      p.Advance(before,m.Distance,a.x,b.x,dt);
      for(int row=0;row<3;row++)for(int slot=0;slot<3;slot++){ChargeSpec c;if(EncounterPlan.TryCharge(row,slot,p.RouteForRow(row),out c)&&RunProgress.SweepCharge(before,m.Distance,a.x,b.x,a.y,b.y,height,c))p.TryCollect(row,slot);}
      Check(++frames<fps*30,"curved core proof finite");
   }
   Check(jump&&slide&&slid&&peak>1.2f&&dash&&capture&&p.BlocksBroken==1&&p.ChargesCollected==4&&p.NearMissCount>=2&&p.Score>m.Distance,"curved core proof actual thresholds succeed");
 }
 static int Main(){
   foreach(float speed in new[]{13f,20f,30f})foreach(int fps in new[]{20,24,60})Run(speed,fps);
   foreach(int fps in new[]{20,24,60,120})CoreChallenge(fps);
   Console.WriteLine("PASS: "+checks+" actual proof-selector/curved-world route assertions; nine numeric traces through 820m, six checkpoints and four curved jump/slide/dash traces; actual route and kinematics, not Unity Physics/Play Mode.");return 0;
 }
}
