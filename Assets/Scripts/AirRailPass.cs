using UnityEngine;
namespace NeonExpress {
 public sealed partial class DistrictGeometry{
  // Closed capsule-profiled light rail cars use the same material and palette as their surroundings.
  private DistrictGeometry(){district=0;}
  public static DistrictGeometry AirCars(){
   var d=new DistrictGeometry();d.TramCar(-3.52f,-1);d.TramCar(3.52f,1);
   for(int f=0;f<5;f++)d.Box(-.35f+.17f*f,1.17f,0,.115f,1.55f,1.72f,darkBellows);
   return d;
  }
  static readonly Color32 darkBellows=C(0x273340),tramGlass=C(0x567d86,32),tramBody=C(0xe4ddbb),
      tramTeal=C(0x287a82),tramTrim=C(0x69767a),tramWarm=L(0xffcd86);
  void TramCar(float x,int direction){
   // Ring cross section chamfered around walls, skirts and roof. The cab noses taper in plan.
   float[] ax={-3.19f,-2.99f,-2.68f,-2.22f,2.22f,2.68f,2.99f,3.19f};
   float[] yy={.28f,.28f,.57f,1.82f,2.16f,2.27f,2.27f,2.16f,1.82f,.57f};
   float[] zz={-.78f,.78f,1.09f,1.09f,.99f,.76f,-.76f,-.99f,-1.09f,-1.09f};
   bool forward=direction>0;
   for(int i=0;i<ax.Length-1;i++){
    float a=ax[i]*direction,b=ax[i+1]*direction;
    float fa=i>=5?1-(i-4)*.105f:1,fb=i+1>=5?1-(i-3)*.105f:1;
    for(int k=0;k<10;k++){
     int l=(k+1)%10;
     Vector3 v=V(x+a,yy[k]*(.94f+.06f*fa),zz[k]*fa),w=V(x+b,yy[k]*(.94f+.06f*fb),zz[k]*fb);
     Vector3 u=V(x+a,yy[l]*(.94f+.06f*fa),zz[l]*fa),t=V(x+b,yy[l]*(.94f+.06f*fb),zz[l]*fb);
     Color32 col=(k==2||k==8)?tramTeal:(k==0||k==9||k==1)?tramTrim:tramBody;
     if(forward)Quad(v,w,t,u,col);else Quad(u,t,w,v,col);
    }
   }
   for(int end=-1;end<=1;end+=2){
    float scale=end>0?.685f:1, xx=x+end*direction*3.194f;
    // Fill each band of the bevelled nose all the way to its side edge.
    int[] band={0,1,2,3};float[] ys={.28f,.57f,1.82f,2.16f,2.27f},rs={.78f,1.09f,1.09f,.99f,.76f};
    foreach(int k in band){
     float f=.94f+.06f*scale;
     Vector3 l0=V(xx,ys[k]*f,-rs[k]*scale),r0=V(xx,ys[k]*f,rs[k]*scale);
     Vector3 l1=V(xx,ys[k+1]*f,-rs[k+1]*scale),r1=V(xx,ys[k+1]*f,rs[k+1]*scale);
     if(direction*end>0)Quad(l0,l1,r1,r0,tramBody);else Quad(r0,r1,l1,l0,tramBody);
    }
    // Projected equipment skin, cab screen and two marker lamps in front of this closure.
    Box(xx,1.19f,0,.04f,1.77f,1.62f*scale,tramBody);
    Box(xx+end*direction*.031f,1.58f,0,.05f,.65f,1.54f*scale,tramGlass);
    for(int side=-1;side<=1;side+=2)
     Box(xx+end*direction*.065f,.73f,side*.54f*scale,.045f,.095f,.28f,tramWarm);
   }
   for(int side=-1;side<=1;side+=2){
    float z=side*1.092f;
    for(int j=0;j<7;j++){
     float xx=x+direction*(-2.42f+.737f*j);
     Box(xx,1.43f,z,.625f,.77f,.032f,Ink);
     Box(xx,1.46f,z+side*.019f,.55f,.63f,.016f,tramGlass);
     Box(xx,1.725f,z+side*.030f,.52f,.065f,.012f,tramWarm);
     if(j==1||j==5){
      Box(xx,.70f,z+.015f*side,.62f,.60f,.028f,tramBody);
      Box(xx,.76f,z+.032f*side,.028f,.82f,.015f,tramTrim);
     }
    }
    Box(x,.98f,side*1.112f,4.32f,.048f,.028f,tramWarm);
   }
   for(int j=-1;j<=1;j+=2){
    Box(x+2.06f*j,.22f,0,.94f,.31f,1.61f,Ink);
    Box(x+1.57f*j,2.30f,0,.85f,.17f,1.09f,tramTrim);
   }
  }
  void AirRailBridge(){
   const float z=AirRailMotion.TileZ;
   Box(0,7.37f,z,49.5f,.45f,2.67f,C(0x606d79));
   for(int side=-1;side<=1;side+=2){
    Box(0,7.65f,z+side*.60f,49.5f,.075f,.070f,C(0x998e7c));
    Box(0,7.27f,z+side*1.36f,49.5f,.063f,.050f,C(0x87a9ac,32));
    for(int j=0;j<4;j++){
     float x=side*(5.2f+j*5.7f);
     Box(x,3.48f,z,.44f,7.76f,.58f,Steel);
     Beam(V(x,6.37f,z),V(x+side*1.13f,7.18f,z),.23f,Steel);
     Box(x,.28f,z,.75f,.63f,.89f,Metal);
    }
   }
  }
 }
 public static class AirRailMotion{
  public const float TileZ=10f,Chainage=5*32f+TileZ,Height=7.49f,Reach=16.95f,Period=22f;
  public static float X(float seconds){
   // No teleport at the turnback: position, velocity and acceleration are all continuous.
   return (float)(Reach*System.Math.Sin(seconds*(2*System.Math.PI/Period)));
  }
  public static int FirstCopy(float z)=>(int)System.Math.Floor((z-Chainage)/RouteRibbon.Period);
 }
 [DefaultExecutionOrder(49)]
 public sealed class AirRailPass:MonoBehaviour{
  RunnerMotor runner;Transform[] trains=new Transform[2];Mesh shared;float timer;bool shown;
  public static void Install(RunnerMotor r){
   if(!r||r.GetComponent<AirRailPass>())return;
   var c=r.gameObject.AddComponent<AirRailPass>();c.runner=r;
  }
  void Ensure(){
   if(shared)return;
   var section=FindFirstObjectByType<CitySection>();if(!section)return;
   var mr=section.GetComponent<MeshRenderer>();if(!mr||!mr.sharedMaterial)return;
   var d=DistrictGeometry.AirCars();
   shared=DistrictMesh.Create("Silverline two-car skytram",d.pos,d.norm,d.colors,d.indices);
   for(int i=0;i<2;i++){
    var o=new GameObject("Silverline night skytram");o.SetActive(false);trains[i]=o.transform;
    o.AddComponent<MeshFilter>().sharedMesh=shared;var rend=o.AddComponent<MeshRenderer>();rend.sharedMaterial=mr.sharedMaterial;
    rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;rend.receiveShadows=true;
   }
  }
  void LateUpdate(){
   if(!runner)return;
   bool night=PresentationSelection.Theme==RouteTheme.Night;
   if(!night){if(shown){foreach(var t in trains)if(t)t.gameObject.SetActive(false);shown=false;}return;}
   Ensure();if(!shared)return;
   timer=Mathf.Repeat(timer+Time.deltaTime,AirRailMotion.Period);
   float z=runner.transform.position.z;
   int first=AirRailMotion.FirstCopy(z);
   for(int i=0;i<2;i++){
    float cz=AirRailMotion.Chainage+(first+i)*RouteRibbon.Period;
    bool visible=cz>=z-17&&cz<=z+282;
    var t=trains[i];if(visible)t.position=RouteRibbon.ToWorld(AirRailMotion.X(timer),AirRailMotion.Height,cz);
    if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
   }shown=true;
  }
  void OnDestroy(){foreach(var t in trains)if(t)Destroy(t.gameObject);if(shared)Destroy(shared);}
 }
}
