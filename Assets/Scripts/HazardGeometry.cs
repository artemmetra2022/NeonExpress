using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
    // Same geometry feeds the game and offline art audit, with a single mesh per module.
    // Origin is centre of lane, floor level. Forward motion is +Z.
    public sealed class HazardGeometry {
        public readonly List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
        public readonly List<Color32> colors=new List<Color32>();
        public readonly List<int> indices=new List<int>();
        public readonly HazardKind Kind;
        public static Vector3 ColliderSize(HazardKind k){
            switch(k){
                case HazardKind.Barrier:return new Vector3(1.76f,.82f,.66f);
                case HazardKind.Beam:return new Vector3(1.76f,3.38f,.76f);
                case HazardKind.Block:return new Vector3(1.76f,4.40f,.92f);
                default:return Vector3.zero;
            }
        }
        public static Vector3 ColliderCenter(HazardKind k){
            float bottom=k==HazardKind.Beam?1.12f:0;
            return new Vector3(0,bottom+ColliderSize(k).y*.5f,0);
        }
        static readonly Color32 Steel=C(0x485c71),Dark=C(0x151f2d),Slate=C(0x304658),Graph=C(0x263645),
             Warm=C(0x72583e),Cool=C(0x275666),Ruby=C(0x713443),Amber=L(0xffc864),Teal=L(0x75f4e3),
             Red=L(0xff657c),Ivory=L(0xcfe8e2);
        static Color32 C(int hex,byte l=0)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,l);
        static Color32 L(int hex)=>C(hex,255);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public HazardGeometry(HazardKind k){
            Kind=k;
            switch(k){
                case HazardKind.Barrier:Barrier();break;
                case HazardKind.Beam:Beam();break;
                case HazardKind.Block:Block();break;
            }
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
            int k=pos.Count; Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
            for(int j=0;j<4;j++){norm.Add(n);colors.Add(col);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 col){
            int k=pos.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);
            for(int j=0;j<3;j++){norm.Add(n);colors.Add(col);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
        }
        void Box(float x,float y,float z,float w,float h,float depth,Color32 col){
            float a=x-w*.5f,b=x+w*.5f,c=y-h*.5f,d=y+h*.5f,e=z-depth*.5f,f=z+depth*.5f;
            Vector3 p000=V(a,c,e),p001=V(a,c,f),p010=V(a,d,e),p011=V(a,d,f),p100=V(b,c,e),p101=V(b,c,f),p110=V(b,d,e),p111=V(b,d,f);
            Quad(p010,p011,p111,p110,col);Quad(p000,p100,p101,p001,col);Quad(p000,p010,p110,p100,col);
            Quad(p001,p101,p111,p011,col);Quad(p000,p001,p011,p010,col);Quad(p100,p110,p111,p101,col);
        }
        // Eight-sided chamfer-profile extrusion, softer diagonal highlights than a plain cube.
        void Housing(float width,float bottom,float top,float depth,float chamfer,Color32 col){
            float x=width*.5f,z=depth*.5f;
            Vector3[] front={
                V(-x+chamfer,bottom,-z),V(-x,bottom+chamfer,-z),V(-x,top-chamfer,-z),V(-x+chamfer,top,-z),
                V(x-chamfer,top,-z),V(x,top-chamfer,-z),V(x,bottom+chamfer,-z),V(x-chamfer,bottom,-z)
            };
            Vector3 c0=V(0,(bottom+top)*.5f,-z),c1=V(0,(bottom+top)*.5f,z);
            for(int i=0;i<8;i++){
                int j=(i+1)%8;Vector3 a=front[i],b=front[j],ar=a+V(0,0,depth),br=b+V(0,0,depth);
                Tri(c0,a,b,col);Tri(c1,br,ar,col);
                Quad(a,ar,br,b,(i%2)==0?Steel:col);
            }
        }
        void Face(float x,float y,float z,float width,float height,Color32 col){
            Quad(V(x-width*.5f,y-height*.5f,z),V(x-width*.5f,y+height*.5f,z),
                 V(x+width*.5f,y+height*.5f,z),V(x+width*.5f,y-height*.5f,z),col);
        }
        void Slope(float x,float y,float z,float width,float rise,float height,Color32 col){
            // A skewed luminous stripe on the approach-facing inset plate.
            Quad(V(x-width*.5f,y-height*.5f-rise*.5f,z),
                 V(x-width*.5f,y+height*.5f-rise*.5f,z),
                 V(x+width*.5f,y+height*.5f+rise*.5f,z),
                 V(x+width*.5f,y-height*.5f+rise*.5f,z),col);
        }
        void Chevron(float x,float y,float z,float w,float h,float thick,bool down,Color32 col){
            // Explicit silhouette, clear at mobile resolution. Winding corrected on each leg.
            float dy=down?-h:h;
            Vector3 a=V(x-w*.5f,y-dy*.5f,z),b=V(x,y+dy*.5f,z),c=V(x+w*.5f,y-dy*.5f,z);
            Vector3 t=V(0,thick,0);
            Quad(a-t,a,b,b-t,col); Quad(b-t,b,c,c-t,col);
        }
        void Fasteners(float z,float top,float bottom){
            foreach(int s in new[]{-1,1}){
                foreach(float y in new[]{bottom,top}){
                    Face(s*.69f,y,z,.075f,.075f,Steel);
                    Face(s*.69f,y,z-.002f,.025f,.055f,Dark);
                }
            }
        }
        void Barrier(){
            // Low modular safety hurdle: yellow and black, two large upward chevrons.
            Housing(1.72f,.025f,.795f,.60f,.10f,Warm);
            foreach(int s in new[]{-1,1}){
                Box(s*.66f,.075f,0,.37f,.15f,.64f,Graph);
                Box(s*.735f,.41f,0,.12f,.55f,.625f,Steel);
                Box(s*.70f,.75f,0,.27f,.12f,.65f,Steel);
                Face(s*.727f,.445f,-.314f,.047f,.37f,Amber);
            }
            Face(0,.41f,-.307f,1.29f,.49f,Dark);
            Face(0,.206f,-.311f,1.21f,.035f,Amber);
            Face(0,.64f,-.311f,1.21f,.048f,Amber);
            Chevron(-.31f,.45f,-.316f,.42f,.20f,.062f,false,Amber);
            Chevron(.31f,.45f,-.316f,.42f,.20f,.062f,false,Amber);
            Fasteners(-.32f,.59f,.24f);
        }
        void Beam(){
            // Suspended magnetic maintenance gate. No supports at foot level:
            // a real 1.12m visible clearance along its entire lane footprint.
            Housing(1.70f,1.15f,4.47f,.70f,.11f,Cool);
            Box(0,1.18f,0,1.76f,.12f,.75f,Steel);
            Box(0,4.39f,0,1.76f,.21f,.75f,Steel);
            Face(0,2.77f,-.357f,1.31f,2.96f,Dark);
            foreach(int s in new[]{-1,1}){
                Box(s*.763f,2.84f,0,.115f,2.92f,.73f,Steel);
                Face(s*.765f,2.72f,-.37f,.038f,2.62f,Teal);
            }
            for(int q=0;q<7;q++){
                float y=2.28f+q*.272f;Face(0,y,-.365f,1.10f,.16f,Slate);
                Face(0,y+.045f,-.368f,1.04f,.022f,C(0x447081,0));
            }
            Face(0,1.62f,-.369f,1.19f,.77f,Graph);
            Chevron(0,1.94f,-.374f,.78f,.24f,.078f,true,Teal);
            Chevron(0,1.61f,-.374f,.78f,.24f,.078f,true,Teal);
            Face(0,1.174f,-.376f,1.51f,.065f,Teal);
            // Lower illuminated rail is part of the overhead section, never the gap.
            foreach(int s in new[]{-1,1})
                Box(s*.28f,4.28f,-.013f,.31f,.35f,.715f,Dark);
            Face(0,4.39f,-.377f,.30f,.065f,Ivory);
            Fasteners(-.378f,4.17f,1.38f);
        }
        void Block(){
            // Full-height closed power pod with the red diagonal prohibition / evade symbol.
            Housing(1.71f,.04f,4.31f,.84f,.105f,Ruby);
            Box(0,.12f,0,1.76f,.24f,.91f,Steel);
            Box(0,4.29f,0,1.76f,.22f,.91f,Steel);
            Face(0,2.19f,-.426f,1.41f,3.84f,Dark);
            foreach(int s in new[]{-1,1}){
                Box(s*.76f,2.17f,0,.095f,3.98f,.87f,Steel);
                Face(s*.758f,2.20f,-.444f,.043f,3.67f,Red);
                Face(s*.54f,2.26f,-.444f,.15f,2.83f,Ruby);
            }
            Face(0,2.45f,-.434f,1.07f,1.27f,Graph);
            Slope(0,2.70f,-.44f,.60f,.58f,.12f,Red);
            Slope(0,2.70f,-.445f,.60f,-.58f,.12f,Red);
            for(int i=0;i<5;i++){
                Face(0,.55f+i*.17f,-.435f,.93f,.098f,Slate);
                Face(0,.58f+i*.17f,-.438f,.89f,.019f,Steel);
            }
            foreach(int s in new[]{-1,1})
                Slope(s*.32f,3.84f,-.442f,.38f,s*.18f,.12f,Red);
            Face(0,4.13f,-.443f,.88f,.055f,Red);
            Fasteners(-.446f,3.96f,.35f);
        }
    }
}
