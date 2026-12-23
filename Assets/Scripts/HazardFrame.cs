using System;
namespace NeonExpress {
 // Local X/Z of a tangent-oriented Unity box. Matches inverse Y-axis quaternion rotation.
 public static class HazardFrame {
  public struct Sample { public float X,Z; public Sample(float x,float z){X=x;Z=z;} }
  const double Deg=Math.PI/180.0;public const float Radius=.32f;
  public static Sample FromWorld(float x,float z,float yaw){
   double co=Math.Cos(yaw*Deg),si=Math.Sin(yaw*Deg);
   return new Sample((float)(co*x-si*z),(float)(si*x+co*z));
  }
  public static float DepthExtent(float yaw,float halfWidth,float halfDepth){
   return (float)(Math.Abs(Math.Sin(yaw*Deg))*halfWidth+Math.Abs(Math.Cos(yaw*Deg))*halfDepth)+Radius+.025f;
  }
  public static bool Sweep(Sample a,Sample b,float halfDepth,out float lo,out float hi,out float closest){
   lo=0;hi=1;closest=0;float r=halfDepth+Radius,dz=b.Z-a.Z;
   if(Math.Abs(dz)<1e-6f){if(Math.Abs(a.Z)>r)return false;}
   else {float t0=(-r-a.Z)/dz,t1=(r-a.Z)/dz;
    lo=Math.Max(0,Math.Min(t0,t1));hi=Math.Min(1,Math.Max(t0,t1));if(hi<lo)return false;}
   float dx=b.X-a.X;
   closest=Math.Abs(dx)<1e-6f?(lo+hi)*.5f:Math.Max(lo,Math.Min(hi,-a.X/dx));
   return true;
  }
 }
}
