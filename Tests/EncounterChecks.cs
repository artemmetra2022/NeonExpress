// Deterministic encounter-plan and trajectory checks. No Physics/Play Mode here.
// This actually exercises RunnerKinematics and EncounterPlan, not an independent copy of their rules.
using System;
using NeonExpress;
using UnityEngine;
static class EncounterChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes) throw new Exception(msg);checks++;}
 static void Near(double a,double b,double e,string msg){Check(Math.Abs(a-b)<=e,msg+": "+a+" != "+b);}
 static RunnerInputFrame Cmd(Gesture g){var c=new RunnerInputFrame();c.Add(g);return c;}
 const float Stand=1.94f,Slide=.82f,Radius=.32f,LaneWidth=2.25f,Rebase=384f;
 static float HalfDepth(HazardKind h)=>HazardGeometry.ColliderSize(h).z*.5f;
 static float HalfWidth(HazardKind h)=>HazardGeometry.ColliderSize(h).x*.5f;
 static float Lower(HazardKind h)=>HazardGeometry.ColliderCenter(h).y-HazardGeometry.ColliderSize(h).y*.5f;
 static float Upper(HazardKind h)=>HazardGeometry.ColliderCenter(h).y+HazardGeometry.ColliderSize(h).y*.5f;
 static void Geometry(){
   Near(Upper(HazardKind.Barrier),.82,.0001,"low barrier top");
   Check(Lower(HazardKind.Beam)>=1.08f&&Lower(HazardKind.Beam)-Slide>.20f,"real overhead clearance");
   Check(Upper(HazardKind.Block)>4.2f&&Upper(HazardKind.Beam)>2.05f+Stand,"jump cannot go over overhead or block");
   foreach(HazardKind h in new[]{HazardKind.Barrier,HazardKind.Beam,HazardKind.Block}){
     var g=new HazardGeometry(h);Check(g.pos.Count>50&&g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"valid visual mesh streams");
     float minY=float.PositiveInfinity,maxY=float.NegativeInfinity,maxX=0,maxZ=0;
     foreach(var v in g.pos){minY=Math.Min(minY,v.y);maxY=Math.Max(maxY,v.y);maxX=Math.Max(maxX,Math.Abs(v.x));maxZ=Math.Max(maxZ,Math.Abs(v.z));
       Check(v.y>=Lower(h)-.03f&&v.y<=Upper(h)+.03f,"mesh y inside collision envelope");
       Check(Math.Abs(v.x)<=HalfWidth(h)+.025f&&Math.Abs(v.z)<=HalfDepth(h)+.025f,"mesh xz inside collision envelope");}
     Near(minY,Lower(h),.04,"visible lower edge");Near(maxY,Upper(h),.04,"visible top");Near(maxX,HalfWidth(h),.04,"visible width");Near(maxZ,HalfDepth(h),.04,"visible length");
     Check(HalfWidth(h)+Radius<LaneWidth-.8f,"adjacent lane clearance");
     for(int i=0;i<g.indices.Count;i+=3){
       int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];Check(a>=0&&a<g.pos.Count&&b>=0&&b<g.pos.Count&&c>=0&&c<g.pos.Count,"triangle indices");
       Vector3 n=Vector3.Cross(g.pos[b]-g.pos[a],g.pos[c]-g.pos[a]);Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"triangle winding and area");
     }
     Console.WriteLine(h+": collider "+HazardGeometry.ColliderSize(h)+", gap "+Lower(h)+".."+Upper(h)+"; mesh "+g.pos.Count+" vertices, "+g.indices.Count/3+" triangles");
   }
 }
 sealed class Run {
   public readonly RunnerKinematics K=new RunnerKinematics();
   public float x,y,z,peak; public int wraps; public double D=>K.Distance;
   public bool Sliding=>K.Sliding;
   public void Tick(float dt,float speed,Gesture gesture=Gesture.None){
     if(dt<=0)return; // same guard as live RunnerMotor.Update
     var m=K.Advance(Cmd(gesture),x,dt,y<=.00001f,speed,LaneWidth,13,2.05f,24,.72f);
     x+=m.X;y=Math.Max(0,y+m.Y);peak=Math.Max(peak,y);float localBefore=z;z+=m.Z;K.Contact(y<=.00001f,false,z-localBefore);
     if(z>=Rebase){z-=Rebase;wraps++;}
   }
 }
 // Conservative swept envelope (capsule vs box replaced by enclosing prism). Actual Unity contacts are unverified.
 static bool Envelope(Run r,HazardKind h,int lane){
   if(h==HazardKind.None)return false;
   if(Math.Abs(r.x-lane*LaneWidth)>=Radius+HalfWidth(h))return false;
   return r.y<Upper(h)&&r.y+(r.Sliding?Slide:Stand)>Lower(h);
 }
 static bool Swept(Run r,double previousDistance,float previousX,float previousY,bool previousSlide,int row,int lane){
   HazardKind h=EncounterPlan.At(row,lane); if(h==HazardKind.None)return false;
   float rz=EncounterPlan.Z(row),ext=HalfDepth(h)+Radius;
   if(r.D<rz-ext||previousDistance>rz+ext)return false;
   // Swept z segment intersection. For close-to-obstacle frames, require both endpoints
   // clear of the obstacle's width/height. This intentionally overestimates collisions.
   bool current=Envelope(r,h,lane);
   bool prior=Math.Abs(previousX-lane*LaneWidth)<Radius+HalfWidth(h)&&previousY<Upper(h)&&previousY+(previousSlide?Slide:Stand)>Lower(h);
   return current||prior;
 }
 static void Plan(){
   Near(EncounterPlan.First,55,1e-5,"first encounter start");Near(EncounterPlan.Spacing,58,1e-5,"spacing");
   Check(EncounterPlan.At(0,0)==HazardKind.Barrier,"first row rehearses jump");
   Check(EncounterPlan.At(1,0)==HazardKind.Beam,"second row rehearses slide");
   Check(EncounterPlan.At(2,0)==HazardKind.Block,"third row rehearses lane shift");
   int[] counts=new int[4];float last=0;
   for(int row=0;row<4096;row++){
     float z=EncounterPlan.Z(row);Near(z,55+58*row,.001,"monotone world coordinates row "+row);
     Check(z>last,"strict ordering");last=z;int clear=0;
     for(int lane=-1;lane<=1;lane++){
       HazardKind h=EncounterPlan.At(row,lane);int hi=(int)h;Check(hi>=0&&hi<=3,"known hazard id");
       if(h==HazardKind.None)clear++;counts[hi]++;
       Check(h==EncounterPlan.At(row,lane),"deterministic plan");
     }
     Check(clear>=1&&clear<3,"row "+row+" contains both hazard and free lane");
   }
   for(int i=1;i<=3;i++)Check(counts[i]>=200,"balanced encounter type "+(HazardKind)i);
   double react=(EncounterPlan.Spacing-2*(HalfDepth(HazardKind.Block)+Radius))/30.0;Check(react>1.5,"reaction time between worst envelopes");
   Console.WriteLine("Plan: 4096 rows, hazard counts BARRIER/BEAM/BLOCK="+counts[1]+"/"+counts[2]+"/"+counts[3]+", maximum-speed inter-row clearance "+react.ToString("0.000")+" s");
 }
 static void Trajectory(float speed,int fps,HazardKind desired,bool correct){
   float dt=1f/fps; var r=new Run();int row=desired==HazardKind.Barrier?0:desired==HazardKind.Beam?1:2;double line=EncounterPlan.Z(row);
   bool action=false,collision=false;int max=(int)(fps*(line+10)/speed)+100;
   // Set up an isolated approach to the selected hazard; earlier encounters are intentionally ignored by this test.
   for(int f=0;f<max&&r.D<line+HalfDepth(desired)+Radius+.5;f++){
     double before=r.D;float x=r.x,y=r.y;bool sliding=r.Sliding;Gesture g=Gesture.None;
     if(correct&&!action){
       // Jump apex reaches the near side around the middle of the arc, slide from just before entry.
       double lead=desired==HazardKind.Barrier?speed*.40:desired==HazardKind.Beam?speed*.29:speed*.50;
       if(before>=line-lead){
         if(desired==HazardKind.Barrier)g=Gesture.Jump;
         else if(desired==HazardKind.Beam)g=Gesture.Slide;
         else {
           int safe=EncounterPlan.At(row,-1)==HazardKind.None?-1:1;
           Check(EncounterPlan.At(row,safe)==HazardKind.None,"intro block has safe side");g=safe<0?Gesture.Left:Gesture.Right;
         }
         action=true;
       }
     }
     r.Tick(dt,speed,g);collision|=Swept(r,before,x,y,sliding,row,0);
     if(correct&&desired==HazardKind.Block){
       for(int l=-1;l<=1;l++)collision|=Swept(r,before,x,y,sliding,row,l);
     }
   }
   Check(r.D>=line+HalfDepth(desired)+Radius,"passed hazard plane");
   Check(collision!=correct,desired+" speed="+speed+" fps="+fps+" correct="+correct+" collision="+collision);
   if(correct)Check(action,"command triggered");
 }
 static void EscapeRoute(float speed,int fps){
   float dt=1f/fps;var r=new Run();int row=0,side=0,lastRow=-1;double wait=0;int shifts=0;
   const int EndRow=75;int frames=0;
   while(row<EndRow){
     double before=r.D;float x=r.x,y=r.y;bool sliding=r.Sliding;float z=EncounterPlan.Z(row);
     // Wait briefly after the prior row; then react to the next visible row. No single-frame teleport.
     if(lastRow!=row){
       lastRow=row;int best=99;int d=99;
       for(int l=-1;l<=1;l++)if(EncounterPlan.At(row,l)==HazardKind.None&&Math.Abs(l-r.K.Lane)<d){best=l;d=Math.Abs(l-r.K.Lane);}
       Check(best>=-1&&best<=1,"escape lane available");side=best;wait=.25;
     }
     wait-=dt;Gesture g=Gesture.None;if(wait<=0&&side!=r.K.Lane){g=side<r.K.Lane?Gesture.Left:Gesture.Right;shifts++;wait=.11;}
     r.Tick(dt,speed,g);
     for(int l=-1;l<=1;l++)Check(!Swept(r,before,x,y,sliding,row,l),"safe route clipped hazard row "+row+", speed "+speed+", fps "+fps);
     if(r.D>z+HalfDepth(HazardKind.Block)+Radius+1)row++;
     Check(++frames<EndRow*800,"finite route");
   }
   Check(r.wraps>=10&&shifts>0,"route exercises floating origin and lane changes");
   Near(r.z+r.wraps*Rebase,r.D,.06,"world/local translation consistency");
 }
 static void PoolWindow(){
   // Numeric audit of the runtime pool mapping, including exact threshold/rebase crossings.
   int capacity=HazardCourse.Capacity;Check(capacity==6,"bounded six-row pool");var tags=new int[capacity];for(int i=0;i<capacity;i++)tags[i]=int.MinValue;
   int last=int.MinValue,recycles=0,wraps=0;
   for(double distance=0;distance<26000;distance+=.83){
     int first=HazardCourse.FirstPooledRow(distance);
     if(first!=last){last=first;for(int n=0;n<capacity;n++){int row=first+n,slot=row%capacity;if(tags[slot]!=row){tags[slot]=row;recycles++;}}}
     int cycle=(int)(distance/Rebase);float local=(float)(distance-cycle*Rebase);double offset=distance-local;
     if(cycle!=wraps)wraps=cycle;
     int next=Math.Max(0,(int)Math.Ceiling((distance-EncounterPlan.First)/EncounterPlan.Spacing));
     for(int n=0;n<capacity;n++){
       int expected=first+n;Check(tags[expected%capacity]==expected,"no stale pooled row");
       double global=EncounterPlan.Z(expected),localZ=HazardCourse.LocalZ(expected,offset);
       Near(localZ-local,global-distance,.0001,"pooled row survives coordinate rebase");
     }
     Check(tags[next%capacity]==next&&tags[(next+3)%capacity]==next+3,"live next row and 3 forward rows");
   }
   Check(recycles>400&&wraps>60,"pool audit recycled and rebased");
 }
 static void Rules(){
   var r=new RunRules();Check(r.Phase==RunPhase.Ready,"ready initial phase");
   Check(!r.Pause()&&!r.Resume()&&!r.Crash(HazardKind.Barrier,3),"Ready rejects other commands");
   Check(r.Begin()&&r.Phase==RunPhase.Running,"start");Check(!r.Begin()&&!r.Resume(),"no duplicate start or resume");
   Check(!r.Crash(HazardKind.None,13)&&r.Phase==RunPhase.Running,"no fake death from clear lane");
   Check(r.Pause()&&r.Phase==RunPhase.Paused,"pause");Check(!r.Pause()&&!r.Begin()&&!r.Crash(HazardKind.Beam,11),"paused ignores collisions and duplicate start");
   Check(r.Resume()&&r.Phase==RunPhase.Running,"resume");
   Check(r.Crash(HazardKind.Block,113.25)&&r.Phase==RunPhase.Crashed,"crash");
   Check(r.HitKind==HazardKind.Block&&Math.Abs(r.EndDistance-113.25)<1e-7,"first crash result");
   Check(!r.Crash(HazardKind.Barrier,999)&&!r.Begin()&&!r.Pause()&&!r.Resume(),"crash terminal");
   Check(r.HitKind==HazardKind.Block&&Math.Abs(r.EndDistance-113.25)<1e-7,"cannot overwrite result");
   var restart=new RunRules();Check(restart.Phase==RunPhase.Ready&&restart.EndDistance==0&&restart.HitKind==HazardKind.None&&restart.Begin(),"new scene state then begin");
   Check(restart.Crash(HazardKind.Beam,-.01)&&restart.EndDistance==0,"negative score clamp");
 }
 static void PauseRestart(){
   var r=new Run();r.Tick(1f/60,13);r.Tick(1f/60,13,Gesture.Slide);Check(r.Sliding,"begin slide");
   float x=r.x,y=r.y,z=r.z;double d=r.D;
   // Zero simulation delta represents the documented gameplay pause freeze.
   for(int i=0;i<60;i++)r.Tick(0,13,Gesture.Right);
   Near(r.x,x,1e-7,"pause x");Near(r.y,y,1e-7,"pause y");Near(r.z,z,1e-7,"pause z");Near(r.D,d,1e-8,"pause distance");Check(r.Sliding,"pause slide timer frozen");
   for(int i=0;i<60;i++)r.Tick(1f/60,13);Check(!r.Sliding,"resumed physics timer");
   var restarted=new Run();Near(restarted.D,0,1e-8,"restart distance");Check(restarted.K.Lane==0&&!restarted.Sliding&&restarted.wraps==0,"fresh state");
   Check(EncounterPlan.At(0,0)==HazardKind.Barrier,"restart deterministic plan");
 }
 static int Main(){
   Geometry();Plan();
   foreach(float speed in new[]{13f,20f,30f})foreach(int fps in new[]{24,30,60,90,120}){
     foreach(HazardKind h in new[]{HazardKind.Barrier,HazardKind.Beam,HazardKind.Block}){Trajectory(speed,fps,h,true);Trajectory(speed,fps,h,false);}
     EscapeRoute(speed,fps);
   }
   Rules();PoolWindow();PauseRestart();Console.WriteLine("PASS: "+checks+" encounter trajectory/planning assertions; pure movement model + conservative obstacle envelope, not Unity Physics or Play Mode.");return 0;
 }
}
