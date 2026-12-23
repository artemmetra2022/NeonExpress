using System;
namespace NeonExpress {
 public struct LavaSpec {
  public int Index;public double Z;public float X;
  public LavaSpec(int i,double z,float x){Index=i;Z=z;X=x;}
  public int SafeLane=>X<0?1:-1;
 }
 public static class LavaPlan {
  public const double First=142,Spacing=116;
  public const float HalfWidth=2.15f,HalfDepth=.65f,FootRadius=.335f,ClearHeight=.18f,SweepStep=.12f;
  public static int FirstNear(double distance)=>Math.Max(0,(int)Math.Floor((distance-First)/Spacing));
  public static bool TryAt(int i,out LavaSpec spec){
   spec=default;if(i<0)return false;int next=2*(i+1);
   if(next>=EncounterPlan.FirstForkRow&&(next-EncounterPlan.FirstForkRow)%EncounterPlan.ForkEvery==0)return false;
   uint h=unchecked((uint)(i+1)*2654435761u);spec=new LavaSpec(i,First+i*Spacing,((h^(h>>13))%3u==0?-1f:1f)*1.125f);return true;
  }
  static bool Clip(float a,float b,float min,float max,ref float lo,ref float hi){
   float d=b-a;if(Math.Abs(d)<1e-7f)return a>=min&&a<=max;
   float p=(min-a)/d,q=(max-a)/d;lo=Math.Max(lo,Math.Min(p,q));hi=Math.Min(hi,Math.Max(p,q));return lo<=hi;
  }
  // Exact rounded footprint (rectangle dilated by a circular foot): two strips
  // plus the four corner disks. Every component has its own swept time interval,
  // so vertical clearance is evaluated precisely inside that component, not globally.
  static bool Strip(float x0,float x1,float z0,float z1,float hx,float hz,out float lo,out float hi){
   lo=0;hi=1;return Clip(x0,x1,-hx,hx,ref lo,ref hi)&&Clip(z0,z1,-hz,hz,ref lo,ref hi);
  }
  static bool Disk(float x0,float x1,float z0,float z1,float cx,float cz,out float lo,out float hi){
   double x=x0-cx,z=z0-cz,dx=(double)x1-x0,dz=(double)z1-z0;
   double a=dx*dx+dz*dz,b=x*dx+z*dz,c=x*x+z*z-(double)FootRadius*FootRadius;
   lo=0;hi=1;
   if(a<1e-14)return c<=5e-7;
   double d=b*b-a*c;
   if(d<0){if(d < -5e-7*a)return false;d=0;}
   double root=Math.Sqrt(d),t0=(-b-root)/a,t1=(-b+root)/a;
   if(t1<0||t0>1)return false;
   lo=(float)Math.Max(0,t0);hi=(float)Math.Min(1,t1);return lo<=hi;
  }
  static void FirstLow(float y0,float y1,float lo,float hi,ref float first){
   float dy=y1-y0;
   if(y0+dy*lo<=ClearHeight){first=Math.Min(first,lo);return;}
   if(dy<0&&y0+dy*hi<=ClearHeight)first=Math.Min(first,Math.Max(lo,Math.Min(hi,(ClearHeight-y0)/dy)));
  }
  public static bool Sweep(float x0,float x1,float y0,float y1,float z0,float z1,LavaSpec spec,out bool struck){
   float firstHit;return Sweep(x0,x1,y0,y1,z0,z1,spec,out struck,out firstHit);
  }
  public static bool Sweep(float x0,float x1,float y0,float y1,float z0,float z1,LavaSpec spec,out bool struck,out float firstHit){
   x0-=spec.X;x1-=spec.X;struck=false;firstHit=float.PositiveInfinity;float lo,hi;
   // Cheap rectangle rejection is NOT itself a collision.
   if(!Strip(x0,x1,z0,z1,HalfWidth+FootRadius,HalfDepth+FootRadius,out lo,out hi))return false;
   bool touched=false;
   if(Strip(x0,x1,z0,z1,HalfWidth,HalfDepth+FootRadius,out lo,out hi)){touched=true;FirstLow(y0,y1,lo,hi,ref firstHit);}
   if(Strip(x0,x1,z0,z1,HalfWidth+FootRadius,HalfDepth,out lo,out hi)){touched=true;FirstLow(y0,y1,lo,hi,ref firstHit);}
   for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
    if(Disk(x0,x1,z0,z1,sx*HalfWidth,sz*HalfDepth,out lo,out hi)){
     touched=true;FirstLow(y0,y1,lo,hi,ref firstHit);
    }
   }
   struck=!float.IsPositiveInfinity(firstHit);return touched;
  }
 }
 public sealed class LavaRun {
  int current=-1;bool touched,shielded,complete;
  public bool Observe(LavaSpec spec,bool overlap,bool struck,GadgetState gadget){
   if(spec.Index!=current){current=spec.Index;touched=shielded=complete=false;}
   if(complete)return true;touched|=overlap;
   if(!struck||shielded)return true;
   if(gadget!=null&&gadget.TryAbsorb()){shielded=true;return true;}return false;
  }
  public bool Finish(LavaSpec spec){if(spec.Index!=current||complete)return false;complete=true;return touched&&!shielded;}
 }
}
