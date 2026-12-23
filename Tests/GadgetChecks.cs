using System;
using NeonExpress;
static class GadgetChecks {
 static int n;
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);n++;}
 static void Near(double a,double b,double e,string msg)=>Check(Math.Abs(a-b)<e,msg+" "+a);
 static void Shield(){
  var g=new GadgetState();var p=new RunProgress();
  Check(g.Select(GadgetKind.Shield)&&g.Active&&g.Status01==1,"ready");
  Check(!p.TryShield(HazardKind.None,3,0,g)&&g.ShieldReady,"invalid hazard cannot spend shield");
  for(int i=0;i<4;i++)p.TryCollect(i,0);
  Check(p.TryDash()&&p.TryBreak(HazardKind.Block,3,0),"dash takes first eligible block");
  Check(g.ShieldBlocks==0&&p.BlocksBroken==1,"dash doesn't consume shield");
  int score=p.Score;
  Check(p.TryShield(HazardKind.Beam,4,0,g),"beam shield");
  Check(!g.Active&&g.Status01==0&&g.ShieldBlocks==1&&p.IsBroken(4,0),"one shield");
  Check(p.Score==score&&p.BlocksBroken==1&&!p.FinishNear(4,0),"shield no score, no combo");
  Check(!p.TryShield(HazardKind.Barrier,5,0,g)&&!p.TryShield(HazardKind.Beam,4,0,g),"can't spend twice");
  g.Advance(100);Check(!g.ShieldReady,"no recharge in same run");
  var fresh=new GadgetState();fresh.Select(GadgetKind.Shield);Check(fresh.ShieldReady,"next run restored");
 }
 static void Magnet(int fps){
  var g=new GadgetState();g.Select(GadgetKind.Magnet);var progress=new RunProgress();
  float dt=1f/fps;double distance=0;
  // ChargeSpec constructor API is validated by normal compilation.
  int caught=0;double[] z={26,78,182,234,338}; bool[] hit=new bool[z.Length];
  // Use same pure gate across 2s, 6s, 14s, 18s, 26s at 13m/s.
  for(int i=0;i<fps*28;i++){
   double after=distance+13.0*dt;
   for(int k=0;k<z.Length;k++){
     var c=new ChargeSpec(1,0,1,(float)z[k]);
     if(!hit[k]&&g.MagnetSweep(distance,after,0,0,0,0,1.94f,c,dt)){
        Check(progress.TryCollect(k,0),"magnetic pickup uses real progression");
        Check(!progress.TryCollect(k,0),"same magnetic pickup cannot pay twice");
        g.RecordMagnetCharge();hit[k]=true;caught++;
     }
     var remote=new ChargeSpec(1,0,1,(float)z[k]);
     Check(!g.MagnetSweep(distance,after,-2.25f,-2.25f,0,0,1.94f,remote,dt),"opposite lane excluded");
   }
   g.Advance(dt);distance=after;
  }
  Check(caught==3&&g.MagnetCharges==3&&hit[0]&&!hit[1]&&hit[2]&&!hit[3]&&hit[4],"periodic magnet");
  Check(progress.ChargesCollected==3&&progress.Score==75&&progress.Energy01==.75f,"exact same pickup score and dash energy");
  double paused=g.Elapsed;g.Advance(0);Near(paused,g.Elapsed,1e-8,"paused clock stable");
  Check(!g.MagnetAt(4)&&g.MagnetAt(12)&&!g.MagnetAt(16),"pulse edge exact");
 }
 static void Shoes(int fps){
  var g=new GadgetState();g.Select(GadgetKind.JetShoes);var model=new RunnerKinematics();var normal=new RunnerKinematics();
  float dt=1f/fps,baseH=2.05f,gravity=24,y=0,z=0,peak=0,normalY=0,normalPeak=0;
  model.Contact(true,false,0);normal.Contact(true,false,0);
  for(int i=0;i<fps*2;i++){
   var cmd=new RunnerInputFrame();if(i==0)cmd.Add(Gesture.Jump);
   var a=model.Advance(cmd,0,dt,y<=0,13,2.25f,13,g.JumpHeight(baseH),gravity,.72f);
   var b=normal.Advance(cmd,0,dt,normalY<=0,13,2.25f,13,baseH,gravity,.72f);
   y=Math.Max(0,y+a.Y);normalY=Math.Max(0,normalY+b.Y);model.Contact(y<=0,false,a.Z);normal.Contact(normalY<=0,false,b.Z);
   g.ObserveJump(i==0,y<=0);
   if(i==0)Check(g.Active,"boosted jump marked active");
   peak=Math.Max(peak,y);normalPeak=Math.Max(normalPeak,normalY);z+=a.Z;
   Near(a.Z,b.Z,1e-6,"shoes not dash speed");
  }
  Near(peak/normalPeak,1.25,.025,"25 percent jump boost");
  Check(!g.Active&&g.Status01==1,"ready after landing, passive");
 }
 static void Main(){
  Shield();
  foreach(int fps in new[]{20,24,30,60,90,120,144}){Magnet(fps);Shoes(fps);}
  var g0=new GadgetState();Check(!g0.Select((GadgetKind)99)&&g0.Kind==GadgetKind.None&&!g0.Active&&g0.JumpHeight(2)==2,"invalid/None no gameplay changes");
  Console.WriteLine("PASS: "+n+" gadget lifecycle, charge, shield and jump assertions across 20..144 FPS (pure gameplay model; no phone measurement).");
 }
}
