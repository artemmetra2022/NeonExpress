using System;
using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
    // Two authored regional routes. Like the original districts, each 32m section is
    // a single static indexed mesh; no additional physics bodies, lights or updates.
    public sealed partial class ExpandedWorld {
        public readonly List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
        public readonly List<Color32> colors=new List<Color32>();
        public readonly List<int> indices=new List<int>();
        readonly int district; readonly bool detailed,snow; readonly System.Random rng;
        public ExpandedWorld(int variant,bool detailed,bool snow){
            district=(variant%12+12)%12;this.detailed=detailed;this.snow=snow;
            rng=new System.Random(73700+district*177+(snow?0:10000));
            Track();if(snow)Winter();else Canyon();SkylineCrossing();
        }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Color32 C(int hex,byte l=0)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,l);
        Color32 Rock(int hex)=>C(hex,(byte)(snow?0:41));
        Color32 Wall(int hex)=>C(hex,(byte)(snow?0:40));
        Color32 Metal(int hex)=>C(hex,(byte)(snow?0:43));
        float R(float min,float max)=>min+(float)rng.NextDouble()*(max-min);
        void Face(Vector3 a,Vector3 b,Vector3 c,Color32 col){
            int k=pos.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);for(int j=0;j<3;j++){norm.Add(n);colors.Add(col);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
            int k=pos.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);for(int j=0;j<4;j++){norm.Add(n);colors.Add(col);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        void Box(float x,float y,float z,float w,float h,float l,Color32 col){
            float a=x-w*.5f,b=x+w*.5f,c=y-h*.5f,d=y+h*.5f,e=z-l*.5f,f=z+l*.5f;
            Vector3 p000=V(a,c,e),p001=V(a,c,f),p010=V(a,d,e),p011=V(a,d,f),p100=V(b,c,e),p101=V(b,c,f),p110=V(b,d,e),p111=V(b,d,f);
            Quad(p010,p011,p111,p110,col);Quad(p000,p100,p101,p001,col);Quad(p000,p010,p110,p100,col);
            Quad(p001,p101,p111,p011,col);Quad(p000,p001,p011,p010,col);Quad(p100,p110,p111,p101,col);
        }
        void Floor(float x,float y,float z,float w,float l,Color32 col){
            Quad(V(x-w*.5f,y,z-l*.5f),V(x-w*.5f,y,z+l*.5f),V(x+w*.5f,y,z+l*.5f),V(x+w*.5f,y,z-l*.5f),col);
        }
        void Front(float x,float y,float z,float w,float h,Color32 col){
            Quad(V(x-w*.5f,y-h*.5f,z),V(x-w*.5f,y+h*.5f,z),V(x+w*.5f,y+h*.5f,z),V(x+w*.5f,y-h*.5f,z),col);
        }
        void Side(int s,float x,float y,float z,float w,float h,Color32 col){
            Vector3 a=V(x,y-h*.5f,z-w*.5f),b=V(x,y-h*.5f,z+w*.5f),
                c=V(x,y+h*.5f,z+w*.5f),d=V(x,y+h*.5f,z-w*.5f);
            if(s>0)Quad(a,b,c,d,col);else Quad(d,c,b,a,col);
        }
        void Tube(Vector3 a,Vector3 b,float ra,float rb,int sides,Color32 col){
            Vector3 u=(b-a).normalized,axis=Vector3.Cross(u,Mathf.Abs(u.z)>.94f?Vector3.right:Vector3.forward).normalized,other=Vector3.Cross(u,axis).normalized;
            for(int i=0;i<sides;i++){
                float s=i*Mathf.PI*2/sides,t=(i+1)*Mathf.PI*2/sides;Vector3 p=axis*Mathf.Cos(s)+other*Mathf.Sin(s),q=axis*Mathf.Cos(t)+other*Mathf.Sin(t);
                if(rb>0.0001f)Quad(a+p*ra,a+q*ra,b+q*rb,b+p*rb,col);
                else Face(a+p*ra,a+q*ra,b,col);
            }
        }
        void Beam(Vector3 a,Vector3 b,float width,Color32 col)=>Tube(a,b,width,width,4,col);
        void Track(){
            Color32 asphalt=C(snow?0x32465b:0x8e8170),shoulder=Rock(snow?0x637b8f:0xb79866),
              rail=Metal(snow?0x65819a:0x687a80),trim=Wall(snow?0xbbd8e6:0xf0dcac);
            Box(0,-.52f,16,8.48f,1,32,shoulder);Box(0,-1.03f,16,5.75f,.36f,32,rail);
            for(int lane=-1;lane<=1;lane++){
                float x=lane*2.25f;Box(x,-.07f,16,2.24f,.14f,32,asphalt);
                for(int j=0;j<4;j++){
                    Floor(x-.10f,.003f,4+8*j,.024f,1.73f,rail);
                    Floor(x+.10f,.003f,4+8*j,.024f,1.73f,rail);
                    Floor(x,.001f,1.35f+8*j,1.9f,.014f,rail);
                }
            }
            for(int s=-1;s<=1;s+=2){
                Floor(s*1.125f,.005f,16,.049f,32,trim);
                Floor(s*3.395f,.005f,16,.071f,32,trim);
                for(int j=0;j<8;j++)Floor(s*1.125f,.008f,.9f+j*4,.082f,.80f,trim);
                Box(s*3.81f,.045f,16,.54f,.25f,32,trim);
                Box(s*4.17f,.54f,16,.092f,.10f,32,rail);Box(s*4.17f,.25f,16,.046f,.06f,32,rail);
                for(int j=0;j<5;j++){
                    float z=2.8f+j*6.6f;
                    Box(s*4.17f,.30f,z,.15f,.59f,.16f,rail);
                    Box(s*3.81f,.175f,z,.44f,.04f,1.56f,C(snow?0x5ea6bc:0xce8743));
                }
            }
        }
        void Platform(int s,float width,float surface,Color32 col){
            Box(s*(4.42f+width*.5f),surface-.55f,16,width,1.10f,32,col);
        }
    }
}
