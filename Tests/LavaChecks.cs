using System;
using NeonExpress;
static class LavaChecks {
 static int n;
 static void Check(bool ok,string s){n++;if(!ok)throw new Exception(s);}
 static void Main(){
  LavaSpec first;Check(LavaPlan.TryAt(0,out first)&&first.Z==142,"tutorial retained");
  var gear=new GadgetState();var state=new LavaRun();
  bool hit;Check(LavaPlan.Sweep(0,0,0,0,-12,12,first,out hit)&&hit,"no tunnel through lava");
  Check(!LavaPlan.Sweep(first.SafeLane*2.25f,first.SafeLane*2.25f,0,0,-12,12,first,out hit)&&!hit,"free lane");
  Check(LavaPlan.Sweep(0,0,1.5f,1.1f,-4,4,first,out hit)&&!hit,"airborne pass");
  Check(!LavaPlan.Sweep(0,0,0,0,-5,-3,first,out hit)&&!hit,"distant lava ignored");
  Check(!LavaPlan.Sweep(first.SafeLane*2.25f,0,0,0,-1.2f,10,first,out hit)&&!hit,"diagonal misses when x and z intervals separated");
  // Exhaustive near-corner stationary oracle; use true rectangle distance.
  for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
   for(int a=-10;a<=50;a++)for(int b=-10;b<=50;b++){
    float dx=a*.01f,dz=b*.01f,x=first.X+sx*(LavaPlan.HalfWidth+dx),z=sz*(LavaPlan.HalfDepth+dz);
    double r2=Math.Max(0,dx)*Math.Max(0,dx)+Math.Max(0,dz)*Math.Max(0,dz);
    bool expected=r2<(double)LavaPlan.FootRadius*LavaPlan.FootRadius;
    if(Math.Abs(r2-(double)LavaPlan.FootRadius*LavaPlan.FootRadius)>1e-6){
     bool result=LavaPlan.Sweep(x,x,0,0,z,z,first,out hit);
     Check(result==expected&&hit==expected,"exact visible-corner distance "+sx+"/"+sz+" "+dx+","+dz);
    }
   }
   float cx=first.X+sx*LavaPlan.HalfWidth,cz=sz*LavaPlan.HalfDepth;
   float t=(float)(LavaPlan.FootRadius/Math.Sqrt(2));
   Check(!LavaPlan.Sweep(cx+sx*.30f,cx+sx*.30f,0,0,cz+sz*.30f,cz+sz*.30f,first,out hit)&&!hit,"old box corner false positive");
   // Diagonal line tangent to rounded cap (normal=(sx,sz)/sqrt(2)), endpoints outside.
   float tx=cx+sx*t,tz=cz+sz*t,e=.045f;
   Check(LavaPlan.Sweep(tx+sx*e,tx-sx*e,0,0,tz-sz*e,tz+sz*e,first,out hit)&&hit,"tangent trajectory");
   Check(!LavaPlan.Sweep(tx+sx*(e+.0008f),tx+sx*(-e+.0008f),0,0,tz+sz*(-e+.0008f),tz+sz*(e+.0008f),first,out hit)&&!hit,"just beyond tangent");
   Check(LavaPlan.Sweep(tx+sx*(e-.0008f),tx+sx*(-e-.0008f),1,1,tz+sz*(-e-.0008f),tz+sz*(e-.0008f),first,out hit)&&!hit,"inside tangent but safely airborne");
   // Slightly inner diagonal crossing is hit only while inside cap; false positive at low endpoint forbidden.
   float u=t-.012f;
   Check(LavaPlan.Sweep(cx+sx*(u+.3f),cx+sx*(u-.3f),0,1.3f,cz+sz*(u-.3f),cz+sz*(u+.3f),first,out hit)&&!hit,"vertical clearance evaluated within actual disk");
  }
  // Randomized sweep oracle: dense samples over true signed distance, with margin to avoid
  // sampling uncertainty at tangencies. Independent closed-form collision cases above cover those.
  var random=new Random(431);
  for(int i=0;i<2000;i++){
   float x0=first.X+(float)(random.NextDouble()*8-4),x1=first.X+(float)(random.NextDouble()*8-4);
   float z0=(float)(random.NextDouble()*4-2),z1=(float)(random.NextDouble()*4-2),y0=(float)random.NextDouble(),y1=(float)random.NextDouble();
   double min=10,minLow=10;
   for(int j=0;j<=4000;j++){
    float f=j/4000f,dx=Math.Max(0,Math.Abs(x0+(x1-x0)*f-first.X)-LavaPlan.HalfWidth),dz=Math.Max(0,Math.Abs(z0+(z1-z0)*f)-LavaPlan.HalfDepth);
    double d=Math.Sqrt(dx*dx+dz*dz)-LavaPlan.FootRadius;min=Math.Min(min,d);
    if(y0+(y1-y0)*f<=LavaPlan.ClearHeight)minLow=Math.Min(minLow,d);
   }
   bool touched=LavaPlan.Sweep(x0,x1,y0,y1,z0,z1,first,out hit);
   if(Math.Abs(min)>.004)Check(touched==(min<0),"random rounded sweep");
   if(Math.Abs(minLow)>.004)Check(hit==(minLow<0),"random swept height");
  }
  // Earliest contact controls score/time/pose on a hitch frame, not the end of CC movement.
  float hitT;Check(LavaPlan.Sweep(0,0,0,0,-4,5,first,out hit,out hitT)&&hit,"fatal hitch");
  double contact=138+9*hitT;Check(Math.Abs(contact-(142-LavaPlan.HalfDepth-LavaPlan.FootRadius))<1e-5,"fatal first contact");
  var fatalProgress=new RunProgress();fatalProgress.Advance(0,138,0,0,10);
  fatalProgress.Advance(138,contact,0,0,.3f*hitT);
  Check(fatalProgress.Score==(int)Math.Floor(contact)&&fatalProgress.Distance==contact,"no fatal-frame extra distance points");
  var fatalRules=new RunRules();Check(fatalRules.Begin()&&fatalRules.Crash(HazardKind.Lava,contact)&&!fatalRules.Resume()&&!fatalRules.Crash(HazardKind.Lava,147)&&fatalRules.EndDistance==contact,"crashed run cannot advance");
  var fatalMotor=new RunnerKinematics();fatalMotor.Contact(true,false,147);
  fatalMotor.ClampFatalTravel(contact);Check(fatalMotor.Distance==contact,"pose chainage clamp");
  fatalMotor.ClampFatalTravel(147);Check(fatalMotor.Distance==contact,"pose chainage cannot advance during clamp");
  Check(LavaPlan.Sweep(0,0,.8f,-.2f,-1,1,first,out hit,out hitT)&&hit&&Math.Abs(hitT-.62f)<1e-5,"descending foot earliest contact time");
  Check(LavaPlan.Sweep(0,0,.4f,.7f,-3,3,first,out hit,out hitT)&&!hit&&float.IsPositiveInfinity(hitT),"clean trajectory has no fatal time");
  var fullProgress=new RunProgress();fullProgress.Advance(138,147,0,0,.3f);Check(fullProgress.Distance==147&&fullProgress.Score==147,"nonfatal crossing advances full frame");
  Check(!state.Observe(first,true,true,gear),"unshielded crash");
  gear.Select(GadgetKind.Shield);state=new LavaRun();
  Check(state.Observe(first,true,true,gear)&&gear.ShieldBlocks==1,"shield consumes");Check(state.Observe(first,true,true,gear)&&gear.ShieldBlocks==1,"same-pool shield persists");
  Check(!state.Finish(first),"shield not a combo");LavaSpec next;Check(LavaPlan.TryAt(2,out next),"next pool");
  Check(!state.Observe(next,true,true,gear),"one use shield next pool death");
  state=new LavaRun();Check(state.Observe(first,true,false,gear)&&state.Finish(first)&&!state.Finish(first),"clean jump awarded once");
  state=new LavaRun();Check(state.Observe(first,false,false,gear)&&!state.Finish(first),"bypass no award");
  var progress=new RunProgress();for(int i=0;i<4;i++)progress.TryCollect(i,0);
  Check(progress.TryDash()&&!progress.TryBreak(HazardKind.Lava,1,0),"dash cannot neutralize lava");
  progress.AwardLavaJump();Check(progress.Combo==1&&progress.NearMissCount==1&&progress.BlocksBroken==0,"lava combo ordinary score");
  int pools=0,left=0,right=0;for(int i=0;i<4096;i++){
   LavaSpec s;if(!LavaPlan.TryAt(i,out s))continue;pools++;
   if(s.SafeLane<0)left++;else right++;
   int row=EncounterPlan.Upcoming(s.Z);
   Check(EncounterPlan.Z(row)-s.Z>=28.9f&&s.Z-EncounterPlan.Z(row-1)>=28.9f,"separated from regular rows");
   int fork=EncounterPlan.ForkIndexForRow(row);if(fork>=0)Check(Math.Abs(EncounterPlan.ForkZ(fork)-s.Z)>30,"fork separation");
   Check(!LavaPlan.Sweep(s.SafeLane*2.25f,s.SafeLane*2.25f,0,0,-2,2,s,out hit)&&!hit,"safe lane every pool");
  }
  Check(pools>3000&&left>300&&right>300,"both variations");
  foreach(float fps in new[]{15f,20f,24f,30f,60f,90f,120f,144f})for(float speed=3;speed<=30;speed+=.5f)for(int offset=0;offset<8;offset++)foreach(bool shoes in new[]{false,true}){
    float dt=1/fps;var k=new RunnerKinematics();k.Contact(true,false,0);
    float z=-30+offset*speed*dt/8,y=0;bool launched=false,over=false,crash=false;
    int frames=0;while(z<3&&++frames<3000){
      var input=new RunnerInputFrame();if(!launched&&z>=-.43f*speed){input.Jump=true;launched=true;}
      var step=k.Advance(input,0,dt,k.Grounded,speed,2.25f,13,shoes?2.05f*1.25f:2.05f,24,.72f);
      float y2=Math.Max(0,y+step.Y),z2=z+step.Z;
      bool inside=LavaPlan.Sweep(0,0,y,y2,z,z2,first,out hit);
      over|=inside;crash|=hit;k.Contact(y2<=0,false,step.Z);y=y2;z=z2;
    }
    Check(launched&&over&&!crash,"ordinary "+speed+"m/s at "+fps+"fps offset "+offset+" shoes "+shoes);
  }
  Console.WriteLine("PASS Canyon lava: "+n+" geometry, sweep, gear, lane, jump checks; 15–144fps, speed 3–30m/s, 8 subframe launch phases, both jump profiles.");
 }
}
