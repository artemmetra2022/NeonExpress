using System;
using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
 // Track chainage stays in metres along Z, across twelve recycled 32 m sections.
 // Lateral world positions physically follow the same C1-continuous Hermite track as
 // the meshes and collision shapes. No camera-only/post-process bend.
 public static class RouteRibbon {
  public const float Period=384f, Span=32f, GroundWidth=46f;
  static readonly float[] Knots = {0f,1.3f,5.6f,12.6f,16.9f,13.2f,5.9f,-2.5f,-10.6f,-14.5f,-10.8f,-4.4f,0f};
  // Different continuous routes, not recolours of the same track. Control points stay inside the physics ground.
  static readonly float[] PolarKnots={0,3.8f,9f,12.4f,11.8f,6.1f,0f,-3.6f,-4f,.9f,4.2f,2.1f};
  static readonly float[] CanyonKnots={0,-2.8f,-9.6f,-15.8f,-16f,-10.4f,-3.1f,3.7f,9.9f,12.8f,10f,4.1f};
  static float[] current=Knots;
  public static void SetTheme(RouteTheme theme){current=theme==RouteTheme.Snow?PolarKnots:theme==RouteTheme.Canyon?CanyonKnots:Knots;}
  public static int Section(float z){int k=(int)Math.Floor(z/Span);return (k%12+12)%12;}
  static int Wrap(int i){return (i%12+12)%12;}
  static float Knot(int i){return current[Wrap(i)];}
  static float Hermite(int i,float t,bool derivative){
   float p=Knot(i),q=Knot(i+1),m=(q-Knot(i-1))*.5f,n=(Knot(i+2)-p)*.5f;
   float a=2*p-2*q+m+n,b=-3*p+3*q-2*m-n;
   return derivative?(3*a*t*t+2*b*t+m)/Span:((a*t+b)*t+m)*t+p;
  }
  public static float Center(float z){float s=z/Span;int i=(int)Math.Floor(s);return Hermite(i,s-i,false);}
  public static float Slope(float z){float s=z/Span;int i=(int)Math.Floor(s);return Hermite(i,s-i,true);}
  public static float Yaw(float z){return (float)(Math.Atan((Center(z+2f)-Center(z-2f))*.25f)*180.0/Math.PI);}
  public static Vector3 ToTrack(Vector3 world){world.x-=Center(world.z);return world;}
  public static Vector3 ToWorld(float laneX,float y,float z){return new Vector3(laneX+Center(z),y,z);}
  struct EdgeVertex{public Vector3 p,n;public Color32 c;}
  static int Clip(EdgeVertex[] src,int count,EdgeVertex[] dst,float z,bool above){
   int k=0;
   for(int a=count-1,b=0;b<count;a=b++){
    EdgeVertex x=src[a],y=src[b];bool ax=above?x.p.z>=z:x.p.z<=z,by=above?y.p.z>=z:y.p.z<=z;
    if(ax!=by){float t=(z-x.p.z)/(y.p.z-x.p.z);
     dst[k++]=new EdgeVertex{p=Vector3.LerpUnclamped(x.p,y.p,t),n=Vector3.LerpUnclamped(x.n,y.n,t).normalized,c=Color32.Lerp(x.c,y.c,t)};}
    if(by)dst[k++]=y;
   }return k;
  }
  // The original carriageway and edge marking faces may span an entire 32m
  // section. Slice these few near-road triangles every 4m before curvature;
  // the rest of the city stays in a single batch with untouched index topology.
  static void SliceDeck(List<Vector3> pos,List<Vector3> normals,List<Color32> colors,List<int> indices){
   var dst=new List<int>(indices.Count+640);var a=new EdgeVertex[8];var b=new EdgeVertex[8];var c=new EdgeVertex[8];
   for(int t=0;t<indices.Count;t+=3){
    int ia=indices[t],ib=indices[t+1],ic=indices[t+2];
    Vector3 p=pos[ia],q=pos[ib],r=pos[ic];float zlo=Mathf.Min(p.z,Mathf.Min(q.z,r.z)), zhi=Mathf.Max(p.z,Mathf.Max(q.z,r.z));
    bool low=Mathf.Max(Mathf.Abs(p.y),Mathf.Max(Mathf.Abs(q.y),Mathf.Abs(r.y)))<.52f;
    bool track=Mathf.Min(Mathf.Abs(p.x),Mathf.Min(Mathf.Abs(q.x),Mathf.Abs(r.x)))<5.4f;
    if(!low||!track||zhi-zlo<4.01f){dst.Add(ia);dst.Add(ib);dst.Add(ic);continue;}
    a[0]=new EdgeVertex{p=p,n=normals[ia],c=colors[ia]};a[1]=new EdgeVertex{p=q,n=normals[ib],c=colors[ib]};a[2]=new EdgeVertex{p=r,n=normals[ic],c=colors[ic]};
    int first=(int)Math.Floor(zlo/4f),last=(int)Math.Ceiling(zhi/4f);
    for(int i=first;i<last;i++){int j=Clip(a,3,b,4f*i,true);if(j<3)continue;
     int k=Clip(b,j,c,4f*i+4f,false);if(k<3)continue;
     int unique=0;
     for(int e=0;e<k;e++)if(unique==0||(c[e].p-c[unique-1].p).sqrMagnitude>1e-14f)c[unique++]=c[e];
     if(unique>1&&(c[unique-1].p-c[0].p).sqrMagnitude<=1e-14f)unique--;
     k=unique;if(k<3)continue;
     int begin=pos.Count;for(int e=0;e<k;e++){pos.Add(c[e].p);normals.Add(c[e].n);colors.Add(c[e].c);}
     for(int e=1;e+1<k;e++){if(Vector3.Cross(c[e].p-c[0].p,c[e+1].p-c[0].p).sqrMagnitude<1e-14f)continue;
      dst.Add(begin);dst.Add(begin+e);dst.Add(begin+e+1);}
    }
   }indices.Clear();indices.AddRange(dst);
  }
  public static void Bake(List<Vector3> pos,List<Vector3> normals,int section,List<Color32> colors=null,List<int> indices=null){
   if(colors!=null&&indices!=null)SliceDeck(pos,normals,colors,indices);
   for(int j=0;j<pos.Count;j++){Vector3 p=pos[j],n=normals[j];float z=section*Span+p.z;
    p.x+=Center(z);pos[j]=p;n.z-=Slope(z)*n.x;normals[j]=n.normalized;
   }
  }
 }
}
