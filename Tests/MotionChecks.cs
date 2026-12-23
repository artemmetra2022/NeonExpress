using System;
using NeonExpress;
static class MotionChecks{
 static int n;
 static void Check(bool v,string message){if(!v)throw new Exception(message);n++;}
 static void Near(double a,double b,double e,string s)=>Check(Math.Abs(a-b)<=e,s);
 static RunnerInputFrame Cmd(Gesture g){var c=new RunnerInputFrame();c.Add(g);return c;}
 sealed class FloorRun{
  public readonly RunnerKinematics M=new RunnerKinematics();public float x,y,z,peak;public int rebases;
  public void Tick(float dt,Gesture g=Gesture.None){
   var d=M.Advance(Cmd(g),x,dt,y<=0,13,2.25f,13,2.05f,24,.72f);
   x+=d.X;y=Math.Max(0,y+d.Y);peak=Math.Max(peak,y);z+=d.Z;M.Contact(y<=0,false,d.Z);
   if(z>=384){z-=384;rebases++;}
  }
 }
 static int Main(){
  foreach(int fps in new[]{24,30,60,90,120,144}){
   float dt=1f/fps;var r=new FloorRun();
   for(int f=0;f<fps*3;f++){float before=r.x;r.Tick(dt,Gesture.Right);Check(r.M.Lane==1&&r.x<=2.25f&&r.x>=before,"outer right");}
   Near(r.x,2.25f,.0001,"right centre");
   for(int f=0;f<fps*3;f++)r.Tick(dt,Gesture.Left);
   Near(r.x,-2.25f,.0001,"left centre");
   r.Tick(dt,Gesture.Jump); Check(!r.M.Grounded,"takeoff");
   for(int f=0;f<fps*2;f++)r.Tick(dt,f==3?Gesture.Jump:Gesture.None);
   Near(r.peak,2.05,.014,"single apex, no air jump");Near(r.y,0,.001,"landing");
   r.Tick(dt,Gesture.Slide);Check(r.M.Sliding,"enters slide");
   for(int f=0;f<(int)(.5*fps);f++)r.Tick(dt,Gesture.Jump);
   Check(r.M.Sliding&&r.y==0,"slide locks jump");
   for(int f=0;f<fps;f++)r.Tick(dt);
   Check(!r.M.Sliding,"restored standing pose");
   double beforeDistance=r.M.Distance;
   for(int f=0;f<120*fps;f++)r.Tick(dt);
   Near(r.M.Distance-beforeDistance,1560,.02,"long run actual travelled distance");
   Check(r.rebases>=4&&r.z>=0&&r.z<384,"floating origin");
  }
  Check(RunnerLogic.Swipe(-89,8,50)==Gesture.Left,"left swipe");
  Check(RunnerLogic.Swipe(89,8,50)==Gesture.Right,"right swipe");
  Check(RunnerLogic.Swipe(4,81,50)==Gesture.Jump,"swipe up");
  Check(RunnerLogic.Swipe(-8,-88,50)==Gesture.Slide,"swipe down");
  Check(RunnerLogic.Swipe(25,1,50)==Gesture.None,"tap");
  Check(RunnerLogic.Swipe(70,-68,50)==Gesture.None,"ambiguous swipe");
  var tracker=new SwipeTracker();tracker.Begin(7,100,100);tracker.Begin(8,0,0);
  Check(tracker.Poll(8,300,0,50,false,false)==Gesture.None&&tracker.Finger==7,"ignore second finger");
  Check(tracker.Poll(7,70,100,50,false,false)==Gesture.None,"dead zone");
  Check(tracker.Poll(7,40,100,50,false,false)==Gesture.Left,"finger motion");
  Check(tracker.Poll(7,-90,105,50,false,false)==Gesture.None,"held swipe does not repeat");
  Check(tracker.Poll(7,-110,100,50,true,false)==Gesture.None&&tracker.Finger==-1,"release");
  tracker.Begin(8,10,10);Check(tracker.Poll(8,10,200,50,false,true)==Gesture.None&&tracker.Finger<0,"cancel");
  tracker.Begin(9,10,10);Check(tracker.Poll(9,10,200,50,true,false)==Gesture.Jump&&tracker.Finger<0,"fast swipe on release");
  var dual=Cmd(Gesture.Jump);dual.Add(Gesture.Right);Check(dual.Jump&&dual.Lane==1,"simultaneous commands");
  var floor=new FloorRun();floor.Tick(0,Gesture.Jump);Check(floor.M.Distance==0&&floor.y==0,"zero dt");
  var m=new RunnerKinematics();m.Advance(Cmd(Gesture.Jump),0,.016f,true,13,2.25f,13,2.05f,24,.72f);
  m.Contact(false,true,0);Check(m.VerticalSpeed==0&&m.Distance==0,"ceiling and blocked forward");
  Console.WriteLine("PASS: "+n+" motion/input assertions; deterministic flat-floor model, not Unity physics.");return 0;
 }
}
