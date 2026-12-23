using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
    // All actors are part of the existing coloured street mesh; no runtime transforms,
    // Animator instances, materials or physics. Pose variation is in the actual vertices.
    public static class StreetStoryGeometry {
        public enum Pose { Walk, Wave, Talk, Read, Carry, Seat }
        static readonly Color32[] DayCloth={C(0x418579,43),C(0x875a50,43),C(0xefcb87,40)};
        static readonly Color32[] NightCloth={C(0x637b83),C(0x9b6b5b),C(0xa6a6a2)};
        static Color32 C(int rgb,byte t=0)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,t);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Quad(List<Vector3> p,List<Vector3> n,List<Color32> c,List<int> ix,Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color32 col){
            int k=p.Count;Vector3 normal=Vector3.Cross(b-a,d-a).normalized;
            p.Add(a);p.Add(b);p.Add(d);p.Add(e);for(int i=0;i<4;i++){n.Add(normal);c.Add(col);}
            ix.Add(k);ix.Add(k+1);ix.Add(k+2);ix.Add(k);ix.Add(k+2);ix.Add(k+3);
        }
        public static void Shadow(List<Vector3> p,List<Vector3> n,List<Color32> c,List<int> ix,float x,float y,float z,float rx,float rz,Color32 edge,Color32 ink,int segments=8){
            int k=p.Count;p.Add(V(x,y,z));n.Add(Vector3.up);c.Add(ink);
            for(int j=0;j<segments;j++){
                float a=j*Mathf.PI*2/segments;
                p.Add(V(x+rx*Mathf.Cos(a),y,z+rz*Mathf.Sin(a)));n.Add(Vector3.up);c.Add(edge);
            }
            // Gradient edges use exactly the pavement palette and same material tag;
            // alpha remains material data, not alpha blending. No z-fighting on floor.
            for(int j=0;j<segments;j++){ix.Add(k);ix.Add(k+1+(j+1)%segments);ix.Add(k+1+j);}
        }
        sealed class Figure {
            readonly List<Vector3> p,n; readonly List<Color32> c; readonly List<int> ix;
            readonly Vector3 origin; readonly float sin,cos;
            public Figure(List<Vector3> p,List<Vector3> n,List<Color32> c,List<int> ix,Vector3 origin,float degrees){
                this.p=p;this.n=n;this.c=c;this.ix=ix;this.origin=origin;sin=Mathf.Sin(degrees*Mathf.Deg2Rad);cos=Mathf.Cos(degrees*Mathf.Deg2Rad);
            }
            public Vector3 T(Vector3 v)=>origin+V(cos*v.x+sin*v.z,v.y,-sin*v.x+cos*v.z);
            public void Tube(Vector3 a,Vector3 b,float ra,float rb,int sides,Color32 col){
                a=T(a);b=T(b);Vector3 u=(b-a).normalized,axis=Vector3.Cross(u,Mathf.Abs(u.z)>.94f?Vector3.right:Vector3.forward).normalized,other=Vector3.Cross(u,axis).normalized;
                for(int j=0;j<sides;j++){
                    float f=j*Mathf.PI*2/sides,g=(j+1)*Mathf.PI*2/sides;
                    Vector3 r=axis*Mathf.Cos(f)+other*Mathf.Sin(f),s=axis*Mathf.Cos(g)+other*Mathf.Sin(g);
                    Quad(p,n,c,ix,a+r*ra,a+s*ra,b+s*rb,b+r*rb,col);
                }
            }
            public void Box(Vector3 center,float w,float h,float l,Color32 col){
                float a=center.x-w*.5f,b=center.x+w*.5f,y=center.y-h*.5f,z=center.y+h*.5f,e=center.z-l*.5f,f=center.z+l*.5f;
                Vector3 p000=T(V(a,y,e)),p001=T(V(a,y,f)),p010=T(V(a,z,e)),p011=T(V(a,z,f)),p100=T(V(b,y,e)),p101=T(V(b,y,f)),p110=T(V(b,z,e)),p111=T(V(b,z,f));
                Quad(p,n,c,ix,p010,p011,p111,p110,col);Quad(p,n,c,ix,p000,p100,p101,p001,col);
                Quad(p,n,c,ix,p000,p010,p110,p100,col);Quad(p,n,c,ix,p001,p101,p111,p011,col);
                Quad(p,n,c,ix,p000,p001,p011,p010,col);Quad(p,n,c,ix,p100,p110,p111,p101,col);
            }
        }
        public static void Actor(List<Vector3> p,List<Vector3> n,List<Color32> c,List<int> ix,Vector3 origin,float degrees,int outfit,Pose pose,bool day,bool detailed,List<StreetMotion.Mark> motions=null){
            var figure=new Figure(p,n,c,ix,origin,degrees);
            var cloth=(day?DayCloth:NightCloth)[outfit%3];
            Color32 trousers=C(outfit%2==0?0x435369:0x77705e,day?(byte)43:(byte)0),
                skin=C(outfit%2==0?0xd4a477:0xb67956,day?(byte)42:(byte)0),hair=C(0x59443b,day?(byte)42:(byte)0),
                shoe=C(0x485054,day?(byte)43:(byte)0),bag=C(0x9a6c45,day?(byte)42:(byte)0);
            bool seated=pose==Pose.Seat;float hipY=seated?.59f:.83f, shoulderY=hipY+.47f, frontLean=seated?.055f:0;
            int limb=detailed?6:4,body=detailed?8:6;
            for(int s=-1;s<=1;s+=2){
                float stride=pose==Pose.Walk||pose==Pose.Carry?s*.16f:pose==Pose.Talk?s*.045f:0;
                Vector3 hip=V(s*.092f,hipY,0),knee=V(s*.10f,seated?.51f:.43f,seated?-.28f:stride*.55f),foot=V(s*.10f,.065f,seated?-.33f:stride);
                figure.Tube(hip,knee,.091f,.069f,limb,trousers);figure.Tube(knee,foot,.065f,.048f,limb,trousers);
                figure.Box(foot+V(0,-.013f,-.062f),.13f,.095f,.24f,shoe);
                Vector3 shoulder=V(s*.18f,shoulderY,-frontLean),elbow=V(s*.22f,shoulderY-.22f,-stride*.52f),hand=V(s*.22f,shoulderY-.38f,-stride*.8f);
                if(pose==Pose.Wave&&s>0){elbow=V(.30f,shoulderY+.03f,-.10f);hand=V(.34f,shoulderY+.34f,-.12f);}
                if(pose==Pose.Talk&&s>0){elbow=V(.25f,shoulderY-.22f,-.04f);hand=V(.15f,shoulderY-.08f,-.26f);}
                if(pose==Pose.Read){elbow=V(s*.23f,shoulderY-.23f,-.05f);hand=V(s*.09f,shoulderY-.18f,-.30f);}
                if(seated){elbow=V(s*.20f,shoulderY-.19f,-.12f);hand=V(s*.11f,hipY+.10f,-.30f);}
                figure.Tube(shoulder,elbow,.072f,.053f,limb,cloth);
                int first=p.Count;
                figure.Tube(elbow,hand,.051f,.037f,limb,skin);
                // The exact same vertices form the gesture, not a second animated actor.
                // Rotate around the fixed elbow; torso, hips/shoes and contact decal are unchanged.
                if(motions!=null&&s>0&&(pose==Pose.Wave||pose==Pose.Talk))motions.Add(new StreetMotion.Mark(first,p.Count-first,figure.T(elbow),degrees,pose==Pose.Wave));
            }
            figure.Tube(V(0,hipY,0),V(0,shoulderY+.035f,-frontLean),.13f,.22f,body,cloth);
            figure.Tube(V(0,shoulderY+.02f,-frontLean),V(0,shoulderY+.14f,-frontLean),.068f,.058f,limb,skin);
            figure.Tube(V(0,shoulderY+.12f,-frontLean),V(0,shoulderY+.30f,-frontLean),.090f,.112f,body,skin);
            figure.Tube(V(0,shoulderY+.30f,-frontLean),V(0,shoulderY+.39f,-frontLean),.113f,.075f,body,hair);
            if(detailed){figure.Box(V(0,shoulderY+.39f,-frontLean),.14f,.036f,.14f,hair);figure.Box(V(0,shoulderY+.24f,-frontLean-.112f),.028f,.033f,.027f,skin);}
            if(pose==Pose.Read)figure.Box(V(0,shoulderY-.15f,-.29f),.18f,.035f,.14f,shoe);
            if(pose==Pose.Carry){
                figure.Box(V(.29f,.30f,.045f),.20f,.44f,.31f,bag);
                figure.Tube(V(.29f,.52f,.045f),V(.23f,shoulderY-.38f,.06f),.017f,.017f,limb,shoe);
            }
        }
    }
}
