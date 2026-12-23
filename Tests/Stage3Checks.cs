// Actual production progression and encounter rules compiled against official Unity assemblies.
// Route traversals use deterministic flat-floor RunnerKinematics and conservative collider
// envelopes. They are intentionally NOT represented as Unity Play Mode / real physics tests.
using System;
using UnityEngine;
using NeonExpress;
static class Stage3Checks{
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static void Near(double a,double b,double e,string msg){Check(Math.Abs(a-b)<=e,msg+": "+a+" != "+b);}
 static void Fill(RunProgress p,int row){for(int i=0;i<4;i++)Check(p.TryCollect(row+i/3,i%3),"new charge identity");}
 static void Dash(){
   var p=new RunProgress();Check(!p.CanDash&&!p.TryDash(),"empty charge disallows dash");
   for(int i=0;i<4;i++){
     int row=i/3,slot=i%3;Check(p.TryCollect(row,slot),"charge accepted once");Check(!p.TryCollect(row,slot),"same charge never counted twice");
     Near(p.Energy01,(i+1)*.25,.00001,"energy quarter");
     if(i<3)Check(!p.TryDash(),"partial energy disallows dash");
   }
   Check(p.ChargesCollected==4&&p.Score==100&&p.CanDash,"full charge and pickup score");
   Check(p.TryDash()&&p.Dashing&&!p.CanDash&&!p.TryDash(),"single activation");Near(p.Energy01,0,1e-8,"energy consumed");Near(p.Dash01,1,1e-8,"dash duration fraction");
   Near(p.Speed(13),20.5,.0001,"accelerated motion");Near(p.Speed(30),30,.0001,"hard speed ceiling during dash");
   Check(!p.TryBreak(HazardKind.Barrier,0,0)&&!p.TryBreak(HazardKind.Beam,1,0),"dash protects only one full block");
   Check(p.TryBreak(HazardKind.Block,2,0)&&p.BlocksBroken==1&&p.IsBroken(2,0),"one block destroyed");
   Check(!p.TryBreak(HazardKind.Block,2,0)&&!p.TryBreak(HazardKind.Block,2,1)&&p.BlocksBroken==1,"second block is lethal even on another lane");
   int score=p.Score;float dash=p.Dash01; p.Advance(0,0,0,0,0);Near(p.Dash01,dash,1e-8,"pause freezes dash");Check(p.Score==score,"pause freezes score");
   for(int i=0;i<100;i++)p.Advance(0,0,0,0,1f/60f);
   Check(!p.Dashing&&!p.TryBreak(HazardKind.Block,3,1),"dash times out on gameplay time");Near(p.Speed(13),13,1e-7,"speed restored");
   Fill(p,3);Check(p.TryDash()&&p.TryBreak(HazardKind.Block,5,1)&&p.BlocksBroken==2,"refill permits a new single break");
   var fresh=new RunProgress();Check(fresh.Score==0&&fresh.ChargesCollected==0&&fresh.BlocksBroken==0&&fresh.Combo==0&&fresh.Energy01==0&&!fresh.Dashing,"restart clean progression");
 }
 static void Score(){
   var p=new RunProgress();p.Advance(0,13.89,0,0,.1f);Check(p.Score==13&&p.Distance==13.89,"score uses actual travelled integer metres");p.Advance(13.89,14.01,0,0,.01f);Check(p.Score==14,"distance remainder retained");
   p.Advance(14.01,13,0,0,.01f);Check(p.Score==14&&p.Distance==14.01,"no score rollback");
   p.ObserveNear(0,0,-.2f);p.ObserveNear(0,0,.8f);Check(!p.FinishNear(0,0),"intersecting or distant hazard not near miss");
   for(int row=0;row<12;row++){
     p.ObserveNear(row,0,.28f);p.ObserveNear(row,0,.31f);int before=p.Score;
     Check(p.FinishNear(row,0)&&p.Score-before==60*p.Combo,"near-miss bonus scaled by current combo");
     Check(!p.FinishNear(row,0),"one bonus per obstacle");p.ObserveNear(row,0,.28f);Check(!p.FinishNear(row,0),"cannot re-arm same obstacle");
     Check(p.Combo==Math.Min(row+1,RunProgress.ComboCap),"combo bounded");
   }
   Check(p.NearMissCount==12,"one count per obstacle");
   var precise=new RunProgress();precise.ObservePrecision(0,0,HazardKind.Barrier,0,2.05f,1.94f,.88f,0,.82f);Check(precise.FinishNear(0,0),"high clean centered jump earns precision");
   precise.ObservePrecision(1,0,HazardKind.Beam,0,0,.82f,.88f,1.12f,4.5f);Check(precise.FinishNear(1,0),"clean centered slide earns precision");
   precise.ObservePrecision(2,0,HazardKind.Barrier,2.25f,2.05f,1.94f,.88f,0,.82f);Check(!precise.FinishNear(2,0),"jump in distant lane not awarded");int combo=p.Combo;
   p.Advance(p.Distance,p.Distance,0,0,0);Check(p.Combo==combo,"paused combo timer");
   p.Advance(p.Distance,p.Distance,0,0,RunProgress.ComboWindow+.1f);Check(p.Combo==0,"combo expires");
   Fill(p,10);Check(p.TryDash()&&p.TryBreak(HazardKind.Block,50,1),"prepare broken hazard");p.ObserveNear(50,1,.3f);Check(!p.FinishNear(50,1),"shattered block doesn't also give near miss");
 }
 static void Forks(){
   var a=new RunProgress();var b=new RunProgress();float gate=EncounterPlan.ForkZ(0);
   Near(gate,263,.0001,"first route choice location");
   a.Advance(0,gate-30,0,0,1);Check(a.UpcomingFork&&a.ForkDistance>29.9f,"fork sign ahead");
   a.Advance(gate-30,gate+1,-2.25f,-2.25f,1);b.Advance(0,gate+1,2.25f,2.25f,1);
   Check(a.ForkChoice==-1&&a.CurrentRoute==RouteKind.Safe&&a.ShowForkChoice,"left quieter branch");
   Check(b.ForkChoice==1&&b.CurrentRoute==RouteKind.Risk&&b.ShowForkChoice,"right risk branch");
   int first=EncounterPlan.FirstForkRow;Check(a.HazardAt(first,-1)==HazardKind.None&&b.HazardAt(first,1)==HazardKind.None,"fork chosen lane always safe at first obstacle");
   int sa=0,ri=0,sc=0,rc=0;
   for(int row=first;row<4096;row++){
     int clearS=0,clearR=0;
     for(int lane=-1;lane<=1;lane++){
       if(EncounterPlan.At(row,lane,RouteKind.Safe)==HazardKind.None)clearS++;else sa++;
       if(EncounterPlan.At(row,lane,RouteKind.Risk)==HazardKind.None)clearR++;else ri++;
     }
     Check(clearS==2&&clearR>=1&&clearR<=2,"genuine alternative with guaranteed free lane");
     if((row-first)%EncounterPlan.ForkEvery==0)for(int lane=-1;lane<=1;lane++)Check(EncounterPlan.At(row,lane,RouteKind.Safe)==EncounterPlan.At(row,lane,RouteKind.Risk),"first branch row never pops after choice");
     foreach(var route in new[]{RouteKind.Safe,RouteKind.Risk}){
       int l=EncounterPlan.SafeLane(row,route);Check(l>=-1&&l<=1&&EncounterPlan.At(row,l,route)==HazardKind.None,"reserved open lane");
       if(row>first&&(row-first)%EncounterPlan.ForkEvery!=0)Check(Math.Abs(l-EncounterPlan.SafeLane(row-1,route))<=1,"adjacent safe gap");
       for(int slot=0;slot<EncounterPlan.ChargeSlots;slot++){
         ChargeSpec spec;if(!EncounterPlan.TryCharge(row,slot,route,out spec))continue;
         if(route==RouteKind.Safe)sc++;else rc++;
         Check(spec.Row==row&&spec.Slot==slot&&spec.Lane>=-1&&spec.Lane<=1,"pickup identity");
         Check(EncounterPlan.Z(row)-spec.Z>=8&&EncounterPlan.Z(row)-spec.Z<=38,"pickup clear of obstacle and room to react");
       }
     }
   }
   Check(ri>sa*1.35&&rc==sc*3,"risk branch has more hazards and triple charge opportunities");
   float second=EncounterPlan.ForkZ(1);a.Advance(gate+1,second+1,2.25f,2.25f,3);
   Check(a.CurrentRoute==RouteKind.Risk&&a.RouteForRow(first)==RouteKind.Safe,"old pooled row remembers previous route after next fork");
   a.Advance(second+1,second+1,0,0,3);Check(!a.ShowForkChoice,"selection message times out");
   Console.WriteLine("Forks: safe/risk hazard cells "+sa+"/"+ri+", charge opportunities "+sc+"/"+rc);
 }
 static void Pickups(){
   ChargeSpec c;Check(EncounterPlan.TryCharge(0,0,RouteKind.Training,out c)&&c.Lane==0,"first training charge centered");
   Check(RunProgress.SweepCharge(c.Z-6,c.Z+6,0,0,0,0,RunnerMotor.Standing,c),"swept charge even at dropped frame");
   Check(!RunProgress.SweepCharge(c.Z-6,c.Z+6,2.25f,2.25f,0,0,RunnerMotor.Standing,c),"wrong lane not collected");
   Check(!RunProgress.SweepCharge(c.Z-6,c.Z+6,0,0,1.8f,1.8f,RunnerMotor.Standing,c),"high jump over charge not collected");
   Check(RunProgress.SweepCharge(c.Z-2,c.Z+2,0,0,0,0,RunnerMotor.Sliding,c),"low stance contacts charge");
   Check(!RunProgress.SweepCharge(c.Z,c.Z,0,0,0,0,RunnerMotor.Standing,c),"paused stationary segment no duplicate");
   Near(RunProgress.Clearance(0,0,.82f,0,.88f,1.12f,4.5f),.30f,.0001,"beam precise slide near-miss");
   Check(RunProgress.Clearance(2.25f,0,1.94f,0,.88f,0,4.4f)>.65f,"ordinary neighboring lane is not near miss");
 }
 static void Geometry(){
   int vertices=0,triangles=0;
   foreach(var g in new[]{SignalGeometry.Charge(),SignalGeometry.Gate(false),SignalGeometry.Gate(true),SignalGeometry.Dash(),SignalGeometry.Burst()}){
     Check(g.pos.Count>3&&g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"complete signal geometry streams");int lit=0;
     for(int i=0;i<g.pos.Count;i++){Check(!float.IsNaN(g.pos[i].x)&&!float.IsNaN(g.pos[i].y)&&!float.IsNaN(g.pos[i].z),"finite vertex");if(g.colors[i].a==255)lit++;}
     Check(lit>3,"emissive accent");
     for(int i=0;i<g.indices.Count;i+=3){int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];Vector3 n=Vector3.Cross(g.pos[b]-g.pos[a],g.pos[c]-g.pos[a]);Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"non-degenerate triangle winding");}
     vertices+=g.pos.Count;triangles+=g.indices.Count/3;
   }
   foreach(var v in SignalGeometry.Charge().pos)Check(Math.Abs(v.x)<=.40f&&Math.Abs(v.y)<=.32f&&Math.Abs(v.z)<=.40f,"charge visual fits pickup capsule envelope");
   Console.WriteLine("Charge/route/dash/burst meshes: "+vertices+" vertices, "+triangles+" nondegenerate triangles.");
 }
 static RunnerInputFrame Cmd(int lane){var c=new RunnerInputFrame();if(lane!=0)c.Add(lane<0?Gesture.Left:Gesture.Right);return c;}
 static void RouteRun(int fps,float baseSpeed){
   var p=new RunProgress();var m=new RunnerKinematics();float x=0,y=0,z=0;int wraps=0,row=0,routes=0,frame=0;float dt=1f/fps;
   while(m.Distance<3400){
     double before=m.Distance;float px=x,py=y,pz=z;
     while(EncounterPlan.Z(row)+2<before)row++;
     int target=EncounterPlan.SafeLane(row,p.RouteForRow(row));
     if(p.ForkDistance<24)target=p.NextForkForTest()%2==0?1:-1;
     int lane=target-m.Lane;var step=m.Advance(Cmd(lane),x,dt,y<=1e-5,p.Speed(baseSpeed),2.25f,13,2.05f,24,.72f);
     x+=step.X;y=Math.Max(0,y+step.Y);z+=step.Z;m.Contact(y<=1e-5,false,z-pz);
     int prior=p.ForkIndex;p.Advance(before,m.Distance,px,x,dt);if(p.ForkIndex!=prior)routes++;
     int low=Math.Max(0,row-1);int high=EncounterPlan.Upcoming(m.Distance+40);
     for(int r=low;r<=high;r++){
       for(int slot=0;slot<3;slot++){ChargeSpec c; if(EncounterPlan.TryCharge(r,slot,p.RouteForRow(r),out c)&&RunProgress.SweepCharge(before,m.Distance,px,x,py,y,1.94f,c))p.TryCollect(r,slot);}
       double hz=EncounterPlan.Z(r);
       for(int l=-1;l<=1;l++){
         HazardKind k=p.HazardAt(r,l);if(k==HazardKind.None)continue;var sz=HazardGeometry.ColliderSize(k);var center=HazardGeometry.ColliderCenter(k);float extent=sz.z*.5f+.32f;
         if(m.Distance>=hz-extent&&before<=hz+extent){
           float gap=RunProgress.Clearance(x,y,1.94f,l,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);
           float priorGap=RunProgress.Clearance(px,py,1.94f,l,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);
           Check(gap>0&&priorGap>0,"safe mixed route clipped obstacle row "+r+" at "+baseSpeed+" m/s @"+fps);
         }
       }
     }
     if(z>=384){z-=384;wraps++;}Check(++frame<fps*400,"route finite");
   }
   Check(routes>=6&&wraps>=8&&p.ChargesCollected>15,"long mixed route exercises forks/charges/rebase");
   Check(p.Score>=3400&&p.Speed(baseSpeed)<=30,"long route score and speed constrained");Near(z+wraps*384,m.Distance,.012,"rebase doesn't alter score distance");
 }
 // Same thresholds as the opt-in licensed Linux proof, exercised here without Unity Physics.
 static void ProofTrace(int fps){
   var p=new RunProgress();var m=new RunnerKinematics();float x=0,y=0,z=0,peak=0;float dt=1f/fps;
   bool jump=false,slide=false,slid=false,dash=false,capture=false;int frames=0;
   while(m.Distance<176){
     double before=m.Distance;float px=x,py=y,pz=z,speed=p.Speed(13);var command=new RunnerInputFrame();
     if(!jump&&before>=EncounterPlan.Z(0)-speed*.40f){command.Add(Gesture.Jump);jump=true;}
     if(!slide&&before>=EncounterPlan.Z(1)-speed*.29f){command.Add(Gesture.Slide);slide=true;}
     if(!dash&&before>=EncounterPlan.Z(2)-11){Check(p.ChargesCollected==4&&p.CanDash&&p.TryDash()&&p.Energy01==0,"proof trace full charge then activate");dash=true;speed=p.Speed(13);}
     var step=m.Advance(command,x,dt,y<=1e-5,speed,2.25f,13,2.05f,24,.72f);
     x+=step.X;y=Math.Max(0,y+step.Y);z+=step.Z;m.Contact(y<=1e-5,false,z-pz);peak=Math.Max(peak,y);slid|=m.Sliding;
     float height=m.Sliding?.82f:1.94f;
     for(int row=0;row<3;row++){
       double hz=EncounterPlan.Z(row);HazardKind k=EncounterPlan.At(row,0);var sz=HazardGeometry.ColliderSize(k);var center=HazardGeometry.ColliderCenter(k);float extent=sz.z*.5f+.32f;
       if(p.IsBroken(row,0)||before>hz+extent||m.Distance<hz-extent)continue;
       float t=(float)Math.Max(0,Math.Min(1,(hz-before)/(m.Distance-before)));
       float g=RunProgress.Clearance(px+(x-px)*t,py+(y-py)*t,height,0,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);
       if(g<=0){Check(p.TryBreak(k,row,0),"proof trace must physically clear jump/slide and only break block");capture|=p.Dashing&&p.BlocksBroken==1;}
       else {p.ObserveNear(row,0,g);p.ObservePrecision(row,0,k,px+(x-px)*t,py+(y-py)*t,height,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);if(m.Distance>hz+extent)p.FinishNear(row,0);}
     }
     p.Advance(before,m.Distance,px,x,dt);
     for(int row=0;row<3;row++)for(int slot=0;slot<3;slot++){ChargeSpec c;if(EncounterPlan.TryCharge(row,slot,p.RouteForRow(row),out c)&&RunProgress.SweepCharge(before,m.Distance,px,x,py,y,height,c))p.TryCollect(row,slot);}
     Check(++frames<fps*30,"proof trace terminates");
   }
   Check(jump&&slide&&slid&&peak>1.2f&&dash&&capture&&p.BlocksBroken==1&&p.ChargesCollected==4&&p.NearMissCount>=2&&p.Score>m.Distance,"proof input/timing trace succeeded");
 }
 // Future branch index calculation kept explicit to drive deterministic route selection only.
 static int NextForkForTest(this RunProgress p)=>p.ForkIndex+1;
 static int Main(){
   Dash();Score();Forks();Pickups();Geometry();foreach(int fps in new[]{24,30,60,120})ProofTrace(fps);
   foreach(float speed in new[]{13f,20f,30f})foreach(int fps in new[]{24,60,120})RouteRun(fps,speed);
   Console.WriteLine("PASS: "+checks+" stage-3 assertions; production rule code, deterministic movement and conservative obstacle envelopes, not actual Unity physics.");return 0;
 }
}
