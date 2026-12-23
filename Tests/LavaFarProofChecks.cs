using System;
using UnityEngine;
using NeonExpress;
static class LavaFarProofChecks {
 static int n;
 static void Check(bool yes,string m){if(!yes)throw new Exception(m);n++;}
 static Vector3 Want(Vector3 p)=>RouteRibbon.ToWorld(RouteRibbon.ToTrack(p).x*.36f,3.05f+p.y*.25f,p.z-5.05f);
 static Vector3 Look(Vector3 p)=>RouteRibbon.ToWorld(RouteRibbon.ToTrack(p).x*.24f,1.34f+p.y*.20f,p.z+7.7f);
 static bool Blocked(Vector3 cam,Vector3 target){
  float z=EncounterPlan.Z(1), yaw=RouteRibbon.Yaw(z)*Mathf.Deg2Rad, c=Mathf.Cos(yaw),s=Mathf.Sin(yaw);
  Vector3 center=RouteRibbon.ToWorld(0,0,z)+HazardGeometry.ColliderCenter(HazardKind.Beam),half=HazardGeometry.ColliderSize(HazardKind.Beam)*.5f;
  Vector3 a=cam-center,b=target-center;
  a=new Vector3(c*a.x-s*a.z,a.y,s*a.x+c*a.z);b=new Vector3(c*b.x-s*b.z,b.y,s*b.x+c*b.z);
  float lo=0,hi=1;
  for(int axis=0;axis<3;axis++){
   float av=a[axis],dv=b[axis]-av;
   if(Mathf.Abs(dv)<1e-6f){if(Mathf.Abs(av)>half[axis])return false;continue;}
   float l=(-half[axis]-av)/dv,h=(half[axis]-av)/dv;if(l>h){float t=l;l=h;h=t;}
   lo=Mathf.Max(lo,l);hi=Mathf.Min(hi,h);if(lo>hi)return false;
  }
  return true;
 }
 static void Probe(Vector3 cam,Vector3 p,LavaSpec pool,int lane,float w,float h,float dpi,bool shadowOnly=false){
  Vector3 f=(Look(p)-cam).normalized,right=Vector3.Cross(Vector3.up,f).normalized,up=Vector3.Cross(f,right).normalized;
  float aspect=w/h, fov=Mathf.Clamp(2*Mathf.Atan(Mathf.Tan(24.5f*Mathf.Deg2Rad)/Mathf.Max(.42f,aspect))*Mathf.Rad2Deg,53,89);
  float tan=Mathf.Tan(fov*Mathf.Deg2Rad*.5f);
  var layout=HudLayout.Create(new Rect(0,0,w,h),dpi);int clear=0,masked=0,blocked=0,inside=0;
  float minX=100000,maxX=-100000,minY=100000,maxY=-100000;
  for(int iz=2;iz<=10;iz+=2)for(int ix=2;ix<=18;ix+=2){
    Vector2 tex;Vector3 v=LavaCourse.VisualPoint(ix,iz,pool,(float)pool.Z,out tex);Vector3 world=new Vector3(v.x,v.y,(float)pool.Z+v.z), delta=world-cam;
    float depth=Vector3.Dot(delta,f);float x=(.5f+.5f*Vector3.Dot(delta,right)/(depth*tan*aspect))*w,y=(.5f+.5f*Vector3.Dot(delta,up)/(depth*tan))*h;
    if(depth<=0||x<2||y<2||x>=w-2||y>=h-2)continue;inside++;
    if(!ProofCapture.FarLavaHudFree(layout,layout.LocalPoint(new Vector2(x,y)),false)){masked++;continue;}
    if(Blocked(cam,world)){blocked++;if(!shadowOnly)continue;}
    clear++;minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);
  }
  Check(inside>=20&&masked==0&&clear>=5,"far pool is not hidden by HUD or overhead beam");
  Check(maxX-minX>=14&&maxY-minY>=.5f,"projected lava span");
  Console.WriteLine((shadowOnly?"reveal ":"far ")+"model lane "+lane+" "+w+"x"+h+": inside "+inside+" masked "+masked+" beam blocked "+blocked+" clear "+clear+" projected "+(maxX-minX).ToString("F1")+"x"+(maxY-minY).ToString("F1"));
 }
 static void Run(int fps){
  RouteRibbon.SetTheme(RouteTheme.Canyon);LavaSpec pool;Check(LavaPlan.TryAt(0,out pool)&&pool.X>0,"first pool");
  var model=new RunnerKinematics();model.Contact(true,false,0);var progress=new RunProgress();
  Vector3 p=RouteRibbon.ToWorld(0,0,0),cam=Want(p),velocity=Vector3.zero;
  float dt=1f/fps;bool first=false,arch=false,side=false,slide=false,far=false,center=false,reveal=false,near=false,jump=false,overlap=false;
  while(model.Distance<pool.Z+4){
   double d=model.Distance;var input=new RunnerInputFrame();float speed=progress.Speed(13);
   if(!first&&d>=EncounterPlan.Z(0)-speed*.4f){input.Add(Gesture.Jump);first=true;}
   if(!arch&&d>=62){
    var f=(Look(p)-cam).normalized;var r=Vector3.Cross(Vector3.up,f).normalized;var u=Vector3.Cross(f,r).normalized;
    Vector3 delta=RouteRibbon.ToWorld(0,3.8f,81.1f)-cam;float depth=Vector3.Dot(delta,f),asp=.6f,tan=Mathf.Tan(24.5f*Mathf.Deg2Rad)/asp;
    float x=.5f+.5f*Vector3.Dot(delta,r)/(depth*tan*asp),y=.5f+.5f*Vector3.Dot(delta,u)/(depth*tan);
    Check(model.Lane==0&&depth>0&&x>.08f&&x<.92f&&y>.10f&&y<.85f,"actual 81.1m natural arch fits normal camera");
    arch=true;
   }
   if(!side&&d>=EncounterPlan.Z(0)+18){input.Add(Gesture.Right);side=true;}
   if(!slide&&d>=EncounterPlan.Z(1)-speed*.29f){input.Add(Gesture.Slide);slide=true;}
   if(!far&&d>=pool.Z-30){
    Check(model.Lane==1&&pool.Z-d>=29&&pool.Z-d<=30.01,"ordinary side lane at actual 30m");
    Probe(cam,p,pool,model.Lane,768,1280,160);
    Probe(cam,p,pool,model.Lane,1260,2750,460);
    far=true;
   }
   if(far&&!center&&d>=EncounterPlan.Z(1)+3){input.Add(Gesture.Left);center=true;}
   if(!reveal&&d>=pool.Z-24){
    Check(model.Lane==0&&d>=EncounterPlan.Z(1)+5&&d<=EncounterPlan.Z(1)+6&&d<EncounterPlan.Z(2),"normal 24m reveal after beam before future block");
    Probe(cam,p,pool,model.Lane,768,1280,160,true);
    Probe(cam,p,pool,model.Lane,1260,2750,460,true);
    reveal=true;
   }
   if(!near&&d>=pool.Z-10){Check(model.Lane==0,"returns ordinary centre for near frame");near=true;}
   if(!jump&&d>=pool.Z-speed*.43){input.Add(Gesture.Jump);jump=true;}
   var a=RouteRibbon.ToTrack(p);
   var step=model.Advance(input,a.x,dt,p.y<=.001f,speed,RunnerMotor.LaneWidth,13,2.05f,24,.72f);
   var next=p+new Vector3(step.X+RouteRibbon.Center(p.z+step.Z)-RouteRibbon.Center(p.z),step.Y,step.Z);next.y=Mathf.Max(0,next.y);
   model.Contact(next.y<=.001f,false,next.z-p.z);
   Vector3 b=RouteRibbon.ToTrack(next);bool struck;
   if(LavaPlan.Sweep(a.x,b.x,p.y,next.y,(float)(d-pool.Z),(float)(model.Distance-pool.Z),pool,out struck)){
     overlap=true;Check(!struck,"ordinary jump clears actual lava sweep");
   }
   progress.Advance(d,model.Distance,a.x,b.x,dt);
   p=next;cam=Vector3.SmoothDamp(cam,Want(p),ref velocity,.16f,Mathf.Infinity,dt);
  }
  Check(first&&arch&&side&&slide&&far&&center&&reveal&&near&&jump&&overlap,"all genuine proof movement phases");
 }
 static void Main(){
  Color hot=new Color(.91f,.64f,.08f),dark=new Color(.27f,.15f,.08f),road=new Color(.80f,.47f,.15f);
  Check(!ProofCapture.FarLavaPixelChanged(road,road),"unchanged warm road cannot fake the lava");
  Check(!ProofCapture.FarLavaPixelChanged(hot,hot),"identical zero-geometry control fails");
  Check(!ProofCapture.FarLavaPixelChanged(dark,dark),"black/fully occluded negative fails");
  Check(ProofCapture.FarLavaPixelChanged(hot,dark),"actual hot delta passes");
  Check(!ProofCapture.FarLavaDistribution(0,0,0,82),"no visible pool fails");
  Check(!ProofCapture.FarLavaDistribution(15,1,7,82),"small bright false positive fails despite enough pixels");
  Check(!ProofCapture.FarLavaDistribution(7,4,50,82),"insufficient hot delta fails");
  Check(ProofCapture.FarLavaDistribution(22,4,52,82),"broad hot lava delta passes");
  Run(20);Run(24);Run(60);Run(120);
  Console.WriteLine("PASS: "+n+" ordinary route, HUD/beam projection and paired framebuffer predicate checks; no Unity render or actual Android FPS claim.");
 }
}
