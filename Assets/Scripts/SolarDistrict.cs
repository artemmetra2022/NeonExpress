using System;
using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress{
    // Solar Coast: a surf-blue shoreline and white transit architecture, not a reskinned city.
    // Same 32 metre tile metric, flat lane decks at y=0, no gameplay geometry inside the lane envelope.
    public sealed partial class SolarDistrict{
        public readonly List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
        public readonly List<Color32> colors=new List<Color32>();
        public readonly List<int> indices=new List<int>();
        readonly int district;readonly bool detailed;System.Random rng;
        static Color32 C(int hex,byte l=0)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,l);
        static Color32 L(int hex)=>C(hex,255);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static readonly Color32 Road=C(0x697984),Outer=C(0x72828c),Cream=C(0xe9e0ca,40),White=C(0xf4f3e7,40),
          Steel=C(0x6d8d96,43),Slate=C(0x405e6d,43),OceanBlue=C(0x418caa),RailBlue=C(0x46bdc1),
          Amber=C(0xd79c49),WarmWall=C(0xd5c4a0,40),Glass=C(0x397d92),
          Sand=C(0xe6ca8c,52),Beach=C(0xe9dcac,52),Sea1=C(0x39b6bd,103),
          Sea2=C(0x168caa,103),Sea3=C(0x2d83ad,103),Leaf=C(0x4c885c,54),LeafBright=C(0x86b45e,54),
          LeafDark=C(0x345e48,54),Grass=C(0x78966a,53),Ground=C(0xafa788,52),Bark=C(0xa58361,42);
        float R(float min,float max)=>min+(float)rng.NextDouble()*(max-min);
        void Face(Vector3 a,Vector3 b,Vector3 c,Color32 col,bool reverse=false){
            int k=pos.Count;
            if(reverse){Vector3 t=b;b=c;c=t;}
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);
            for(int j=0;j<3;j++){norm.Add(n);colors.Add(col);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
            int k=pos.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
            for(int j=0;j<4;j++){norm.Add(n);colors.Add(col);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        void Box(float x,float y,float z,float w,float h,float depth,Color32 col){
            float a=x-w*.5f,b=x+w*.5f,c=y-h*.5f,d=y+h*.5f,e=z-depth*.5f,f=z+depth*.5f;
            Vector3 p000=V(a,c,e),p001=V(a,c,f),p010=V(a,d,e),p011=V(a,d,f),p100=V(b,c,e),p101=V(b,c,f),p110=V(b,d,e),p111=V(b,d,f);
            Quad(p010,p011,p111,p110,col);Quad(p000,p100,p101,p001,col);Quad(p000,p010,p110,p100,col);
            Quad(p001,p101,p111,p011,col);Quad(p000,p001,p011,p010,col);Quad(p100,p110,p111,p101,col);
        }
        void Floor(float x,float z,float w,float d,float y,Color32 col){
            Quad(V(x-w*.5f,y,z-d*.5f),V(x-w*.5f,y,z+d*.5f),V(x+w*.5f,y,z+d*.5f),V(x+w*.5f,y,z-d*.5f),col);
        }
        void Front(float x,float y,float z,float w,float h,Color32 col){
            Quad(V(x-w*.5f,y-h*.5f,z),V(x-w*.5f,y+h*.5f,z),V(x+w*.5f,y+h*.5f,z),V(x+w*.5f,y-h*.5f,z),col);
        }
        void Inward(float x,float y,float z,float d,float h,Color32 col){
            Quad(V(x,y-h*.5f,z-d*.5f),V(x,y-h*.5f,z+d*.5f),V(x,y+h*.5f,z+d*.5f),V(x,y+h*.5f,z-d*.5f),col);
        }
        void Cylinder(Vector3 a,Vector3 b,float ra,float rb,int sides,Color32 col){
            if(!detailed&&Mathf.Max(ra,rb)<.08f&&Mathf.Abs(a.x)>4.5f&&Mathf.Abs(b.x)>4.5f)sides=Mathf.Min(sides,4);
            Vector3 u=(b-a).normalized,axis=Vector3.Cross(u,Mathf.Abs(u.z)>.94f?Vector3.right:Vector3.forward).normalized,other=Vector3.Cross(u,axis).normalized;
            for(int i=0;i<sides;i++){
                float s=i*Mathf.PI*2/sides,t=(i+1)*Mathf.PI*2/sides;
                Vector3 p=axis*Mathf.Cos(s)+other*Mathf.Sin(s),q=axis*Mathf.Cos(t)+other*Mathf.Sin(t);
                Quad(a+p*ra,a+q*ra,b+q*rb,b+p*rb,col);
            }
        }
        // The coastal sunlight is static. Bake its palm silhouettes as flat, clipped decals
        // from the actual palm model. No shadow map, alpha blending or per-frame CPU cost.
        static Vector3 ProjectShadow(Vector3 p)=>V(p.x+p.y*(.64f/.52f),.0023f,p.z-p.y*(.56f/.52f));
        static List<Vector3> ClipShadow(List<Vector3> input,int axis,float edge,bool keepGreater){
            var output=new List<Vector3>(input.Count+1);
            if(input.Count==0)return output;
            Vector3 a=input[input.Count-1];float av=axis==0?a.x:a.z;
            bool ain=keepGreater?av>=edge:av<=edge;
            foreach(Vector3 b in input){
                float bv=axis==0?b.x:b.z;
                bool bin=keepGreater?bv>=edge:bv<=edge;
                if(ain!=bin){
                    float t=(edge-av)/(bv-av);
                    output.Add(a+(b-a)*t);
                }
                if(bin)output.Add(b);
                a=b;av=bv;ain=bin;
            }
            return output;
        }
        void ShadowTri(Vector3 a,Vector3 b,Vector3 c){
            if(a.x>4.2f&&b.x>4.2f&&c.x>4.2f&&a.y>=0&&b.y>=0&&c.y>=0)return;
            var polygon=new List<Vector3>{ProjectShadow(a),ProjectShadow(b),ProjectShadow(c)};
            polygon=ClipShadow(polygon,0,-3.34f,true);
            polygon=ClipShadow(polygon,0,3.34f,false);
            polygon=ClipShadow(polygon,2,.014f,true);
            polygon=ClipShadow(polygon,2,31.986f,false);
            for(int i=1;i+1<polygon.Count;i++){
                Vector3 p=polygon[0],q=polygon[i],r=polygon[i+1],n=Vector3.Cross(q-p,r-p);
                if(n.sqrMagnitude<=1e-10f)continue;
                Face(p,q,r,C(0x5e707b,90),n.y<0);
            }
        }
        // A pinnate palm is built as an arching rachis and distinct tapered, folded leaflets.
        // Fine geometry, no alpha-card shimmer. Nearby palms cast their actual leaflet silhouettes.
        Vector3 FrondPoint(Vector3 root,Vector3 along,float length,float rise,float t)
            =>root+along*(length*t)+Vector3.up*(rise*Mathf.Sin(t*Mathf.PI)-.81f*t*t);
        void Leaflet(Vector3 root,Vector3 tip,Vector3 across,float width,Color32 light,Color32 shade,bool shadow){
            // Two tapered halves meet along a raised rachis. Four triangles (two-sided)
            // instead of eight preserve the detailed outline at half the vertex cost.
            Vector3 mid=root+(tip-root)*.43f;
            Vector3 left=mid-across*width-Vector3.up*.053f,right=mid+across*width-Vector3.up*.045f;
            Face(root,tip,left,light);Face(root,right,tip,shade);
            Face(root,left,tip,shade);Face(root,tip,right,shade);
            if(shadow){ShadowTri(root,tip,left);ShadowTri(root,right,tip);}
        }
        void Frond(Vector3 root,float az,float length,float rise,float spread,Color32 light,Color32 shade,bool precise){
            Vector3 along=V(Mathf.Sin(az),0,Mathf.Cos(az)),side=V(Mathf.Cos(az),0,-Mathf.Sin(az));int joints=precise?10:7;
            for(int j=0;j<joints;j++){
                float a=j/(float)joints,b=(j+1f)/joints;
                Vector3 p=FrondPoint(root,along,length,rise,a),q=FrondPoint(root,along,length,rise,b);
                float wa=.024f*(1-a)+.006f,wb=.024f*(1-b)+.006f;
                Quad(p-side*wa,q-side*wb,q+side*wb,p+side*wa,C(0x9b9f53,54));
                Quad(p+side*wa,q+side*wb,q-side*wb,p-side*wa,shade);
                float width=spread*Mathf.Sin((.08f+a*.91f)*Mathf.PI);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 origin=p+side*(sign*.012f);
                    Vector3 tip=origin+side*(sign*width*R(.86f,1.15f))+along*(length*(.105f+R(-.024f,.024f)))-Vector3.up*(width*.52f);
                    // Preserve authored random draws and rachis silhouette, but omit alternating fine leaflets.
                    if(detailed||j%2==0||j==joints-1)Leaflet(origin,tip,along,width*.31f,light,shade,precise&&root.x<-4.5f);
                }
            }
        }
        void Palm(float x,float z,float baseY,float height,bool tall){
            bool precise=Mathf.Abs(x)<12;
            Color32 trunk=C(0xa58a67,42),ring=C(0x917455,42);
            float lean=R(-.63f,.63f),side=R(-.50f,.50f);Vector3 last=V(x,baseY,z);float radius=height*.035f;
            int joints=precise?16:9,sides=precise?12:8;
            for(int i=1;i<=joints;i++){
                float t=i/(float)joints,old=(i-1f)/joints;
                Vector3 q=V(x+lean*t*t,baseY+height*t,z+side*t*t);
                float ra=radius*(1.17f-.53f*old),rb=radius*(1.17f-.53f*t);
                Cylinder(last,q,ra,rb,sides,i%3==0?Bark:trunk);
                if(precise&&i%2==0&&(detailed||i%4==0)){
                    Vector3 band=last+(q-last)*.13f;
                    Cylinder(last,band,ra*1.065f,ra*1.035f,sides,ring);
                }
                if(x<-4.5f&&precise){Vector3 d=V(radius*.55f,0,-radius*.55f);ShadowTri(last-d,last+d,q+d);ShadowTri(last-d,q+d,q-d);}
                last=q;
            }
            Cylinder(last-Vector3.up*.22f,last+Vector3.up*.31f,radius*.79f,radius*1.42f,12,C(0x686b3c,54));
            float roll=R(0,6.28f);int count=tall?16:13;
            for(int i=0;i<count;i++){
                float az=roll+i*6.283185f/count+R(-.10f,.10f);
                Frond(last+Vector3.up*R(-.16f,.12f),az,R(1.46f,2.38f),R(.25f,.76f),R(.48f,.65f),
                    i%4==0?C(0x8db054,54):C(0x4a8452,54),i%3==0?C(0x5c8145,54):C(0x355d42,54),precise);
            }
            for(int i=0;i<5;i++)Frond(last+Vector3.up*.14f,roll+i*1.25663f+.42f,R(.95f,1.38f),R(.74f,1.29f),R(.29f,.42f),C(0x86a84f,54),C(0x577e48,54),precise);
            if(precise){
                for(int i=0;i<5;i++)Frond(last-Vector3.up*.14f,roll+i*1.25663f+.21f,
                    R(1.38f,1.91f),R(.06f,.30f),R(.37f,.54f),C(0x66844a,54),C(0x486541,54),true);
            }
        }
        // Layered rounded leaf groups with individual pointed foliage on their perimeter.
        // Slight, deterministic silhouette variation avoids twelve copies of the same topiary.
        void Crown(float x,float y,float z,float rx,float ry,float rz,Color32 col,bool rich){
            bool canopy=col.a==54 && rx>.47f; if(canopy)col.a=55;
            int bands=rich?6:4,segments=rich?13:9;
            Vector3[,] rings=new Vector3[bands-1,segments];
            for(int b=1;b<bands;b++){
                float theta=b*Mathf.PI/bands;
                for(int c=0;c<segments;c++){
                    float a=c*6.283185f/segments,w=R(.88f,1.10f);
                    rings[b-1,c]=V(x+rx*Mathf.Sin(theta)*Mathf.Cos(a)*w,
                        y+ry*Mathf.Cos(theta)*R(.93f,1.06f),
                        z+rz*Mathf.Sin(theta)*Mathf.Sin(a)*w);
                }
            }
            if(!detailed&&rx<=.13f&&ry<=.12f){
                // Small flower heads: retain position, color and outer envelope using six
                // authored middle-ring points. All RNG draws above are kept, so scenery
                // placed after the bloom is identical to Ultra.
                const int petals=6;int mid=(bands-1)/2;
                for(int c=0;c<petals;c++){
                    int a=c*segments/petals,b=((c+1)%petals)*segments/petals;
                    Face(V(x,y+ry,z),rings[mid,b],rings[mid,a],col);
                    Face(V(x,y-ry,z),rings[mid,a],rings[mid,b],C(0x365e40,54));
                }
                return;
            }
            for(int c=0;c<segments;c++){
                int j=(c+1)%segments;
                Face(V(x,y+ry,z),rings[0,j],rings[0,c],col);
                Face(V(x,y-ry,z),rings[bands-2,c],rings[bands-2,j],C(0x365e40,(byte)(canopy?55:54)));
                for(int b=0;b<bands-2;b++){
                    Vector3 p=rings[b,c],q=rings[b,j],r=rings[b+1,j],t=rings[b+1,c];
                    Color32 sh=b>bands/2?LeafDark:(c+b)%4==0?LeafBright:col;
                    if(canopy){sh=col;sh.a=55;}
                    Face(p,q,r,sh);Face(p,r,t,sh);
                }
            }
            if(rich){
                for(int k=0;k<segments*2;k++){
                    float a=R(0,6.283185f),theta=R(.26f,2.55f);
                    Vector3 p=V(x+rx*Mathf.Sin(theta)*Mathf.Cos(a),y+ry*Mathf.Cos(theta),z+rz*Mathf.Sin(theta)*Mathf.Sin(a)),
                        normal=V(Mathf.Cos(a),R(.25f,.65f),Mathf.Sin(a)).normalized,
                        tip=p+normal*R(.20f,.38f),axis=Vector3.Cross(normal,Vector3.up).normalized;
                    float leafletWidth=R(.06f,.12f);
                    if(detailed||k%3==0)Leaflet(p,tip,axis,leafletWidth,col,LeafDark,false);
                }
            }
        }
        void GardenTree(float x,float z,float baseY,float height){
            float r=height*.041f,twist=R(-.37f,.37f),zTwist=R(-.32f,.32f);Vector3 foot=V(x,baseY,z),trunk=V(x+twist,baseY+height*.56f,z+zTwist);
            Cylinder(foot,trunk,r,r*.49f,12,C(0x7d715a,42));
            int limbs=5;
            for(int k=0;k<limbs;k++){
                float a=k*1.25663f+twist;Vector3 tip=trunk+V(Mathf.Cos(a)*R(.66f,1.35f),R(.62f,1.10f),Mathf.Sin(a)*R(.66f,1.35f));
                Cylinder(trunk-Vector3.up*R(.14f,.38f),tip,r*.40f,r*.13f,8,C(0x88755e,42));
                Crown(tip.x,tip.y+.22f,tip.z,R(.82f,1.07f),R(.61f,.84f),R(.84f,1.09f),k%2==0?C(0x528650,54):C(0x668d50,54),true);
                // Diffuse crown shade projected as a few broad, overlapping silhouettes.
                if(x<-4.5f){
                    Vector3 a0=tip+V(-.88f,.1f,-.87f),b0=tip+V(.89f,.2f,-.75f),
                            c0=tip+V(.85f,.1f,.88f),d0=tip+V(-.78f,.1f,.91f);
                    ShadowTri(a0,b0,c0);ShadowTri(a0,c0,d0);
                }
            }
            Crown(trunk.x,trunk.y+height*.36f,trunk.z,1.27f,.88f,1.19f,C(0x6a9857,54),true);
        }
        void Shrub(float x,float y,float z,float radius,Color32 c){
            Crown(x,y+radius*.31f,z,radius,Mathf.Max(.12f,radius*.70f),radius*R(.81f,1.13f),c,radius>.42f);
        }
        void GardenPatch(float x,float y,float z,float rx,float rz,Color32 col){
            const int N=14;float off=R(0,6.28f);Vector3[] ring=new Vector3[N];
            for(int i=0;i<N;i++){float a=off+6.283185f*i/N,rr=R(.89f,1.13f);ring[i]=V(x+Mathf.Cos(a)*rx*rr,y,z+Mathf.Sin(a)*rz*rr);}
            for(int i=0;i<N;i++){
                int j=(i+1)%N;Face(V(x,y,z),ring[j],ring[i],col);
                if(i%2==0){Vector3 p=ring[i],q=ring[j];Cylinder(p-Vector3.up*.03f,q-Vector3.up*.025f,.056f,.050f,5,C(0xc8bd9e,40));}
            }
        }
        void Planting(float x,float z,float y,int seed){
            GardenPatch(x,y+.010f,z,1.05f,1.16f,C(0x8c785a,52));
            for(int k=0;k<5;k++){
                float a=k*1.25f,rad=.53f+R(-.12f,.10f);
                Shrub(x+Mathf.Cos(a)*rad,y+.015f,z+Mathf.Sin(a)*rad,R(.22f,.39f),k%2==0?Leaf:LeafBright);
            }
            // Small dry-grass clumps and stones around the planting, not a featureless rectangle of green.
            for(int k=0;k<6;k++){
                float a=R(0,6.283185f),rad=R(.62f,.96f);Vector3 foot=V(x+Mathf.Cos(a)*rad,y+.018f,z+Mathf.Sin(a)*rad);
                for(int j=0;j<3;j++){
                    float angle=a+j*2.0944f;
                    Vector3 tip=foot+V(Mathf.Cos(angle)*.10f,R(.10f,.20f),Mathf.Sin(angle)*.10f);
                    Vector3 d=V(Mathf.Sin(angle)*.027f,0,-Mathf.Cos(angle)*.027f);
                    Face(foot-d,tip,foot+d,C(0x9d9c65,54));Face(foot+d,tip,foot-d,LeafDark);
                }
            }
        }
        void Planter(float x,float y,float z,float w){
            Box(x,y+.11f,z,w,.22f,2.14f,C(0xc8bfa9,40));
            Box(x,y+.23f,z,w-.08f,.055f,2.04f,C(0x857a56,52));
            for(int i=0;i<3;i++)Shrub(x+(i-1)*w*.22f,y+.26f,z+R(-.31f,.31f),R(.28f,.42f),i==1?LeafBright:Leaf);
        }
        void FloralBed(float x,float y,float z,int variant){
            // Deliberate sculptural planting: blue agave foliage, roses and dry grasses in a stone oval.
            GardenPatch(x,y+.010f,z,.67f,1.04f,C(0x9b8666,52));
            for(int row=0;row<2;row++){
                float xx=x+(row==0?-.19f:.20f),zz=z+(row==0?-.28f:.19f);
                Vector3 root=V(xx,y+.04f,zz);
                for(int n=0;n<9;n++){
                    float a=n*.698132f+variant*.22f;
                    Vector3 tip=root+V(Mathf.Sin(a)*R(.23f,.39f),R(.28f,.61f),Mathf.Cos(a)*R(.22f,.40f));
                    Leaflet(root,tip,V(Mathf.Cos(a),0,-Mathf.Sin(a)),R(.054f,.090f),C(0x72a59b,54),C(0x436d67,54),false);
                }
            }
            Color32 flower=variant%3==0?C(0xca6e66,54):variant%3==1?C(0xe4c587,54):C(0xb46a88,54);
            for(int k=0;k<8;k++){
                float a=k*.785398f+.3f,rad=.53f+R(-.07f,.06f);
                float xx=x+Mathf.Cos(a)*rad*.84f,zz=z+Mathf.Sin(a)*rad*1.26f;
                Vector3 foot=V(xx,y+.03f,zz),head=foot+Vector3.up*R(.12f,.29f);
                Cylinder(foot,head,.012f,.008f,5,C(0x607a42,54));
                Crown(head.x,head.y+.025f,head.z,.10f,.058f,.093f,flower,false);
            }
        }
        void PromenadeBench(float x,float y,float z){
            foreach(int s in new[]{-1,1}){
                Box(x,y+.16f,z+s*.66f,.50f,.32f,.11f,C(0x646e6d,43));
                Box(x+.18f,y+.62f,z+s*.66f,.065f,.68f,.065f,C(0x646e6d,43));
            }
            for(int i=0;i<4;i++)Box(x-.19f+i*.12f,y+.36f,z,.106f,.05f,1.65f,C(0x97795d,42));
            for(int i=0;i<3;i++)Box(x+.25f,y+.61f+i*.115f,z,.052f,.10f,1.65f,C(0x9e8367,42));
        }
        void TableSet(float x,float y,float z,bool cloth){
            Cylinder(V(x,y+.05f,z),V(x,y+.67f,z),.052f,.05f,8,Steel);
            Cylinder(V(x,y+.039f,z),V(x,y+.087f,z),.23f,.23f,8,Steel);
            Box(x,y+.72f,z,.72f,.068f,.72f,cloth?C(0xf1dfb8,42):C(0x937759,42));
            Box(x-.12f,y+.77f,z+.08f,.13f,.043f,.13f,White);
            for(int side=-1;side<=1;side+=2){
                float xx=x+side*.79f;
                for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2)
                    Box(xx+sx*.17f,y+.21f,z+sz*.18f,.035f,.43f,.035f,Steel);
                Box(xx,y+.46f,z,.43f,.055f,.44f,C(0x967451,42));
                Box(xx+side*.19f,y+.68f,z,.055f,.42f,.44f,C(0xb39570,42));
            }
        }
        void Awning(float x,float y,float z,float w,float d,bool striped){
            // Retractable fabric with sloping, in-frame valance and slender support brackets.
            int stripes=striped?7:1;
            for(int i=0;i<stripes;i++){
                float a=z-d*.5f+i*d/stripes,b=z-d*.5f+(i+1f)*d/stripes;
                Color32 col=(striped&&i%2==1)?C(0xe4c6a0,42):C(0xd58b5d,42);
                Vector3 p=V(x,y,a),q=V(x-w,y-.32f,a),r=V(x-w,y-.32f,b),t=V(x,y,b);
                Quad(p,t,r,q,col);Quad(p,q,r,t,C(0xbe825c,42));
                Inward(x-w-.006f,y-.40f,(a+b)*.5f,b-a,.16f,col);
            }
            Cylinder(V(x-w,y-.32f,z-d*.5f),V(x-w,y-.32f,z+d*.5f),.022f,.022f,8,Steel);
            foreach(int k in new[]{-1,1}){
                float zz=z+k*d*.39f;
                Cylinder(V(x,y-.22f,zz),V(x-w,y-.36f,zz),.027f,.021f,6,Steel);
            }
        }
        // A café kiosk with pass-through counter, furniture and the pergola's real slats.
        void Pavilion(float x,float y,float z,float w,float d,bool amber){
            float top=y+2.9f;
            Box(x,y+.08f,z,w+.50f,.16f,d+.56f,C(0xcabea7,40));
            for(int i=0;i<3;i++)Box(x-w*.5f-.25f,y+.04f+i*.052f,z-w*.36f,.42f,.081f,1.28f,Cream);
            for(int s=-1;s<=1;s+=2)for(int e=-1;e<=1;e+=2){
                Box(x+s*(w*.5f-.24f),y+1.40f,z+e*(d*.5f-.24f),.16f,2.80f,.17f,C(0x89765a,42));
            }
            Box(x+w*.33f,y+.98f,z,w*.31f,1.92f,d*.86f,C(0xcec4af,40));
            Box(x+w*.08f,y+2.25f,z,w*.19f,.16f,d*.90f,C(0x536069,43));
            Box(x+w*.15f,y+.97f,z,w*.22f,.15f,d*.86f,C(0xa48664,42));
            Box(x,top-.12f,z,w+.29f,.19f,d+.29f,White);
            for(int j=0;j<9;j++)Box(x-w*.48f+j*w*.12f,top+.035f,z,.08f,.14f,d+.38f,C(0xa48664,42));
            Box(x,top+.14f,z,w*.84f,.12f,d+.29f,C(0xf1eee2,40));
            Awning(x-w*.37f,top-.22f,z,w*.55f,d*.77f,amber);
            for(int k=0;k<2;k++)TableSet(x-w*.32f,y+.16f,z+(k==0?-1:1)*d*.25f,true);
        }
        // Local facade coordinate u (width direction), v (height), d (recess depth).
        // side=false: camera-facing/front (-Z); side=true: track-facing/inward (-X).
        Vector3 BayPoint(bool side,float along,float plane,float u,float y,float d)
            =>side?V(plane+d,y,along+u):V(along+u,y,plane+d);
        void BayQuad(bool side,float along,float plane,float u0,float y0,float d0,float u1,float y1,float d1,float u2,float y2,float d2,float u3,float y3,float d3,Color32 col){
            Vector3 a=BayPoint(side,along,plane,u0,y0,d0),b=BayPoint(side,along,plane,u1,y1,d1),
                c=BayPoint(side,along,plane,u2,y2,d2),d=BayPoint(side,along,plane,u3,y3,d3);
            if(side)Quad(d,c,b,a,col);else Quad(a,b,c,d,col);
        }
        void BayRect(bool side,float along,float plane,float lo,float hi,float bottom,float top,float depth,Color32 c){
            if(top-bottom<.006f||hi-lo<.006f)return;
            BayQuad(side,along,plane,lo,bottom,depth,lo,top,depth,hi,top,depth,hi,bottom,depth,c);
        }
        void RecessedBay(bool side,float along,float plane,float w,float floor,float h,Color32 plaster,int detailType){
            float u=w*.5f,b=floor+.46f,t=floor+h-.41f,ap=Mathf.Min(u-.19f,u*.77f),deep=detailType==0?.21f:.34f;
            Color32 reveal=C(0xb3ada0,40),trim=C(0x455b62,43),glazing=detailType==2?C(0x638d9a,32):C(0x729da7,32);
            // Real outer wall with a hole, not a solid face underneath a window decal.
            BayRect(side,along,plane,-u,u,floor,b,0,plaster);
            BayRect(side,along,plane,-u,u,t,floor+h,0,plaster);
            BayRect(side,along,plane,-u,-ap,b,t,0,plaster);BayRect(side,along,plane,ap,u,b,t,0,plaster);
            BayQuad(side,along,plane,-ap,b,0,-ap,t,0,-ap,t,deep,-ap,b,deep,reveal);
            BayQuad(side,along,plane,ap,b,deep,ap,t,deep,ap,t,0,ap,b,0,reveal);
            BayQuad(side,along,plane,-ap,b,deep,ap,b,deep,ap,b,0,-ap,b,0,reveal);
            BayQuad(side,along,plane,-ap,t,0,ap,t,0,ap,t,deep,-ap,t,deep,reveal);
            BayRect(side,along,plane,-ap+.018f,ap-.018f,b+.018f,t-.018f,deep,trim);
            BayRect(side,along,plane,-ap+.075f,ap-.075f,b+.075f,t-.075f,deep-.006f,glazing);
            BayRect(side,along,plane,-.023f,.023f,b+.064f,t-.06f,deep-.014f,trim);
            if(detailType!=0)BayRect(side,along,plane,-ap+.07f,ap-.07f,b+(t-b)*.42f,b+(t-b)*.42f+.044f,deep-.013f,trim);
            // Deep sill and sunshade are 3D projections, casting visible recess contrast.
            if(side){Box(plane-.09f,b-.075f,along,.33f,.10f,w*.80f,Cream);if(detailType==1)Box(plane-.17f,t+.075f,along,.43f,.10f,w*.91f,Cream);}
            else{Box(along,b-.075f,plane-.09f,w*.80f,.10f,.33f,Cream);if(detailType==1)Box(along,t+.075f,plane-.17f,w*.91f,.10f,.43f,Cream);}
        }
        // Geometric letter strokes for signs, using compact 3x5 masks.
        static readonly string[] Glyphs={"111100100100111","010101111101101","111100110100100","111100110100111","101101111101101","111101101101111","111010010010010","110101110100100","110101110101101","110101110101110","101101101101111","100100100100111","101111111101101"};
        static readonly string GlyphChars="CAFEHOTPRBULM";
        void ShopSign(bool side,float along,float plane,float y,string text,Color32 c){
            float cell=.095f,total=text.Length*4*cell;
            BayRect(side,along,plane,-total*.5f-.16f,total*.5f+.05f,y-.10f,y+cell*5+.10f,0,C(0x354b54,43));
            for(int i=0;i<text.Length;i++){
                int idx=GlyphChars.IndexOf(text[i]);if(idx<0)continue;
                string mask=Glyphs[idx];float cx=-total*.5f+i*4*cell;
                for(int j=0;j<15;j++)if(mask[j]=='1'){
                    float px=cx+(j%3)*cell,py=y+(4-j/3)*cell;
                    // Inward (-X) facade is viewed with world +Z on the viewer's left.
                    // Reverse only the glyph coordinates (not its outward face normal).
                    float lo=side?-px-cell*.90f:px,hi=side?-px:px+cell*.90f;
                    BayRect(side,along,plane,lo,hi,py,py+cell*.90f,-.012f,c);
                }
            }
        }
        void GroundArcade(float x,float z,float w,float d,float y,bool cafe){
            // A recessed continuous ground gallery, open behind its shade canopy and columns.
            float nearX=x-w*.5f,frontZ=z-d*.5f;
            Box(x+.46f,y+1.36f,z+.46f,w-.92f,2.72f,d-.92f,C(0xa8a497,40));
            Box(x,y+.11f,z,w+.27f,.22f,d+.28f,Cream);
            Box(x,y+3.16f,z,w+.68f,.27f,d+.69f,White);
            for(int i=0;i<4;i++){
                float zz=z-d*.5f+.55f+i*(d-1.10f)/3;
                Cylinder(V(nearX,y+.22f,zz),V(nearX,y+3.02f,zz),.15f,.12f,10,C(0xcec6b7,40));
                if(i<3){
                    float cz=zz+(d-1.10f)/6;float dw=(d-1.10f)/3-.26f;
                    Inward(nearX+.43f,y+1.43f,cz,dw,2.13f,C(0x394f56,43));
                    for(int e=-1;e<=1;e+=2)Inward(nearX+.421f,y+1.47f,cz+e*dw*.25f,dw*.43f,1.97f,C((i+e)%2==0?0x759ca5:0x68828a,32));
                    Inward(nearX+.417f,y+1.42f,cz,.047f,1.97f,C(0xb4bbb2,43));
                    Inward(nearX+.413f,y+1.38f,cz+dw*.06f,.035f,.26f,White);
                }
            }
            for(int i=0;i<4;i++){
                float xx=x-w*.5f+.52f+i*(w-1.04f)/3;
                Cylinder(V(xx,y+.22f,frontZ),V(xx,y+3.02f,frontZ),.14f,.12f,10,C(0xcec6b7,40));
                if(i<3){
                    float cx=xx+(w-1.04f)/6,ww=(w-1.04f)/3-.25f;
                    Front(cx,y+1.44f,frontZ+.42f,ww,2.13f,C(0x354a53,43));
                    Front(cx,y+1.44f,frontZ+.41f,ww-.14f,2.0f,C(0x759ca5,32));
                    Front(cx,y+1.44f,frontZ+.40f,.045f,2.0f,C(0xb6b8ad,43));
                }
            }
            ShopSign(true,z,nearX-.24f,y+2.46f,cafe?"CAFE":"HOTEL",White);
            ShopSign(false,x,frontZ-.24f,y+2.46f,cafe?"CAFE":"HOTEL",White);
            if(cafe){
                Awning(nearX+.04f,y+2.84f,z,1.45f,d*.72f,true);
                for(int j=0;j<3;j++)TableSet(nearX-1.39f,y+.12f,z+(j-1)*d*.28f,j%2==0);
            }else{
                Box(nearX-.41f,y+.08f,z,.81f,.15f,d*.43f,Cream);
                Box(nearX-.80f,y+.035f,z,.81f,.070f,d*.42f,C(0xd6cbb4,40));
                for(int j=0;j<2;j++)Planter(nearX-.88f,y,z+(j==0?-1:1)*d*.39f,1.10f);
            }
        }
        void Balcony(bool side,float along,float plane,float width,float y,bool timber){
            // Real open balcony with slab-edge shadow, railings and posts.
            float ext=.71f;
            if(side){
                Box(plane-ext*.5f,y+.14f,along,ext,.17f,width,White);
                Box(plane-ext,y+.95f,along,.047f,.055f,width,Steel);
                for(int j=0;j<4;j++)Box(plane-ext,y+.57f,along-width*.45f+j*width*.30f,.042f,.87f,.042f,Steel);
                Box(plane-ext+.015f,y+.25f,along,.045f,.058f,width,Slate);
                if(timber)Box(plane-ext*.54f,y+.26f,along+width*.29f,.40f,.24f,width*.28f,C(0xa78a65,42));
            }else{
                Box(along,y+.14f,plane-ext*.5f,width,.17f,ext,White);
                Box(along,y+.95f,plane-ext,width,.055f,.047f,Steel);
                for(int j=0;j<4;j++)Box(along-width*.45f+j*width*.30f,y+.57f,plane-ext,.042f,.87f,.042f,Steel);
                Box(along,y+.25f,plane-ext+.015f,width,.058f,.045f,Slate);
            }
        }
        void Resort(float x,float z,float width,float depth,int levels,int variant,bool near=true){
            float bottom=near?-.20f:-2.40f;
            Color32 shell=variant==1?C(0xddd0b6,40):variant==2?C(0xe8e5db,40):C(0xe6e1d4,40);
            if(!near){
                // More atmospheric second plan: simple setbacks and larger glazing bands,
                // preserve its mass and varied roofline without thousands of invisible mullions.
                float h=levels*3.13f;Box(x,bottom+h*.5f,z,width,h,depth,shell);
                for(int f=0;f<levels;f++){
                    float farY=bottom+f*3.13f;
                    Front(x,farY+1.55f,z-depth*.5f-.013f,width*.87f,1.84f,C(0x73949c,32));
                    Inward(x-width*.5f-.013f,farY+1.55f,z,depth*.84f,1.84f,C(0x6994a0,32));
                    Box(x,farY+.30f,z,width+.28f,.14f,depth+.28f,White);
                    for(int c=0;c<5;c++){
                        float xx=x-width*.40f+c*width*.20f,zz=z-depth*.40f+c*depth*.20f;
                        Front(xx,farY+1.55f,z-depth*.5f-.017f,.065f,1.84f,Steel);
                        Inward(x-width*.5f-.017f,farY+1.55f,zz,.07f,1.84f,Steel);
                    }
                }
                Box(x,bottom+h+.33f,z,width+.40f,.60f,depth+.39f,White);
                Box(x+width*.12f,bottom+h+2f,z,width*.68f,3.04f,depth*.70f,shell);
                return;
            }
            GroundArcade(x,z,width,depth,bottom,(district+variant)%3==0);
            float y=bottom+3.3f;
            for(int level=1;level<levels;level++){
                float h=3.0f;float setback=(variant==2&&level>levels*.49f)?1.05f:0;
                if(variant==1&&level>=levels-2)setback=.70f;
                float px=x+setback*.5f,pz=z+setback*.22f,w=width-setback,d=depth-setback*.68f;
                float front=pz-d*.5f,inward=px-w*.5f;
                // The inner building mass starts behind the glass and truly recessed opening surrounds.
                Box(px+.225f,y+h*.5f,pz+.225f,w-.45f,h,d-.45f,C(0xd2c6af,40));
                Box(px,y+.11f,pz,w+.18f,.22f,d+.17f,White);
                Box(px,y+h-.10f,pz,w+.14f,.16f,d+.14f,Cream);
                int cols=Mathf.Clamp((int)(w/2.0f),3,6),sideCols=Mathf.Clamp((int)(d/2.25f),3,6);
                for(int c=0;c<cols;c++){
                    float cx=px-w*.5f+(c+.50f)*w/cols;
                    RecessedBay(false,cx,front,w/cols,y,h,shell,(level+c+variant)%3==0?2:1);
                    if((variant==1&&c%2==0)||(variant==2&&level%2==0&&c==cols-1))
                        Balcony(false,cx,front,w/cols*.85f,y,true);
                }
                for(int c=0;c<sideCols;c++){
                    float cz=pz-d*.5f+(c+.50f)*d/sideCols;
                    RecessedBay(true,cz,inward,d/sideCols,y,h,shell,(level+c+variant)%3==0?2:1);
                    if((variant!=0&&c%2==0)||(variant==0&&(level+c)%4==1))
                        Balcony(true,cz,inward,d/sideCols*.86f,y,(c+level)%2==0);
                }
                y+=h;
            }
            Box(x,y+.14f,z,width+.43f,.28f,depth+.41f,White);
            Box(x+width*.09f,y+.58f,z,width*.62f,.70f,depth*.62f,C(0xaaa79c,40));
            Floor(x+width*.09f,z,width*.59f,depth*.59f,y+.945f,Grass);
            for(int j=0;j<4;j++)Shrub(x-width*.18f+j*width*.16f,y+.95f,z-depth*.16f,R(.40f,.58f),j%2==0?Leaf:LeafBright);
            if(variant==2){
                for(int k=0;k<5;k++)Box(x-width*.26f+k*width*.13f,y+1.66f,z,.12f,1.34f,depth*.47f,White);
                Box(x,y+2.28f,z,width*.76f,.19f,depth*.54f,White);
            }
        }
        // Fine geometric sea foam and beach boardwalks; no water shader geometry collider.
        void Coast(){
            Floor(-21f,16,24,32,-2.61f,Sea1);
            Floor(-53f,16,40,32,-2.61f,Sea2);
            Floor(-116f,16,86,32,-2.61f,Sea3);
            // Shoreline shifts gradually in x while reaching the same cross-tile coordinates.
            float shore0=-14.0f+(float)Math.Sin(district*Math.PI/6)*1.1f;
            float shore1=-14.0f+(float)Math.Sin((district+1)*Math.PI/6)*1.1f;
            for(int i=0;i<4;i++){
                float a=i*8f,b=(i+1)*8f,t=i/4f,tt=(i+1)/4f;
                float x0=shore0+(shore1-shore0)*t,x1=shore0+(shore1-shore0)*tt;
                Quad(V(x0,-2.58f,a),V(x1,-2.58f,b),V(-4.3f,-2.58f,b),V(-4.3f,-2.58f,a),Sand);
                Quad(V(x0-1.10f,-2.59f,a),V(x1-1.10f,-2.59f,b),V(x1+.18f,-2.59f,b),V(x0+.18f,-2.59f,a),Beach);
            }
            Box(-7.15f,-2.46f,16,2.4f,.20f,32,C(0xb19370,42));
            for(int j=0;j<20;j++){
                Floor(-7.15f,j*1.6f+.40f,2.30f,.032f,-2.357f,C(0x7d6a53,42));
            }
            Box(-5.96f,-1.30f,16,2.94f,1.94f,32,C(0xc9bdab,40));
            Box(-5.96f,-.35f,16,3.03f,.14f,32,C(0xe6dcc5,41));
            // Continuous stone coping and slender deck fencing at the seaward edge.
            Box(-7.47f,-.22f,16,.20f,.22f,32,Cream);
            Box(-7.56f,.62f,16,.048f,.061f,32,Steel);
            Box(-7.56f,.32f,16,.033f,.045f,32,Steel);
            for(int j=0;j<7;j++){
                Box(-7.56f,.30f,j*4.55f+1.6f,.054f,.66f,.054f,Steel);
                Floor(-5.94f,j*4.55f+1.60f,2.87f,.019f,-.273f,C(0xafaa99,41));
            }
            if(ChapterOf(district)==CoastChapter.Botanical&&district%3==1){
                // Small resort umbrellas and low loungers directly on sand, not the running track.
                for(int j=0;j<3;j++){
                    float x=-11.2f,z=6+j*8;
                    Cylinder(V(x,-2.57f,z),V(x,-.25f,z),.045f,.045f,8,Steel);
                    for(int n=0;n<10;n++){
                        float a=n*.6283185f,b=(n+1)*.6283185f;
                        Face(V(x,-.12f,z),V(x+Mathf.Sin(a)*1.18f,-.58f,z+Mathf.Cos(a)*1.18f),
                             V(x+Mathf.Sin(b)*1.18f,-.58f,z+Mathf.Cos(b)*1.18f),n%2==0?White:RailBlue);
                    }
                    Box(x+.65f,-2.34f,z-1.40f,.51f,.22f,1.48f,White);
                    Box(x+.65f,-2.18f,z-1.40f,.48f,.10f,1.33f,RailBlue);
                }
            }
        }
        // A little rocky lighthouse island anchors the sea horizon. Built in tile 02
        // so it can already be recognised from the route entrance, but never touches the deck.
        void LighthouseIsland(){
            const float cx=-25.5f,cz=16f,rx=9.6f,rz=12.4f;
            const int count=22;
            Vector3 centre=V(cx,1.15f,cz);
            Vector3[] shore=new Vector3[count],ridge=new Vector3[count],inner=new Vector3[count];
            for(int i=0;i<count;i++){
                float a=i*6.283185f/count;
                float wiggle=.93f+.10f*(float)Math.Sin(a*5+.6f);
                shore[i]=V(cx+Mathf.Cos(a)*rx*wiggle,-2.36f,cz+Mathf.Sin(a)*rz*wiggle);
                ridge[i]=V(cx+Mathf.Cos(a)*rx*.86f*wiggle,-.71f+R(-.26f,.26f),cz+Mathf.Sin(a)*rz*.86f*wiggle);
                inner[i]=V(cx+Mathf.Cos(a)*rx*.43f*wiggle,.72f+R(-.18f,.18f),cz+Mathf.Sin(a)*rz*.43f*wiggle);
            }
            for(int i=0;i<count;i++){
                int j=(i+1)%count;
                Face(shore[i],ridge[j],shore[j],i%3==0?WarmWall:C(0x9f9e89));
                Face(shore[i],ridge[i],ridge[j],i%3==1?Cream:C(0xb7af8e));
                Face(ridge[i],inner[j],ridge[j],Grass);
                Face(ridge[i],inner[i],inner[j],i%4==0?C(0x99a980):Grass);
                Face(centre,inner[j],inner[i],Grass);
            }
            Box(cx,1.31f,cz,3.8f,.34f,3.8f,White);
            float bottom=1.47f;
            Color32 coral=C(0xcb6e59);
            for(int band=0;band<6;band++){
                float y=bottom+band*1.52f;
                float ra=.97f-band*.082f,rb=.97f-(band+1)*.082f;
                Cylinder(V(cx,y,cz),V(cx,y+1.52f,cz),ra,rb,16,(band%3)==1?coral:White);
            }
            float head=bottom+9.12f;
            Cylinder(V(cx,head-.11f,cz),V(cx,head+.11f,cz),.79f,.79f,18,Steel);
            Cylinder(V(cx,head+.11f,cz),V(cx,head+1.18f,cz),.55f,.52f,14,Glass);
            for(int i=0;i<8;i++){
                float a=i*6.283185f/8;
                Box(cx+Mathf.Sin(a)*.55f,head+.64f,cz+Mathf.Cos(a)*.55f,.055f,1.06f,.055f,White);
                Box(cx+Mathf.Sin(a)*.80f,head+.43f,cz+Mathf.Cos(a)*.80f,.035f,.64f,.035f,Steel);
                float b=(i+1)*6.283185f/8;
                Cylinder(V(cx+Mathf.Sin(a)*.8f,head+.73f,cz+Mathf.Cos(a)*.8f),
                         V(cx+Mathf.Sin(b)*.8f,head+.73f,cz+Mathf.Cos(b)*.8f),.024f,.024f,5,Steel);
            }
            Cylinder(V(cx,head+1.16f,cz),V(cx,head+1.78f,cz),.72f,.06f,18,coral);
            Cylinder(V(cx,head+1.78f,cz),V(cx,head+2.10f,cz),.045f,.030f,8,Steel);
            for(int i=0;i<4;i++)Shrub(cx-4.25f+i*2.35f,.48f,cz+3.1f,R(.37f,.61f),Leaf);
        }
        // A connected distant headland rises behind the lighthouse instead of a flat empty horizon.
        void Headland(){
            if(district<3||district>6)return;
            float[] xx={-122f,-105f,-87f,-69f,-53f,-45f};
            Vector3[,] grid=new Vector3[xx.Length,9];
            for(int i=0;i<xx.Length;i++)for(int j=0;j<=8;j++){
                float t=((district-3)*32f+j*4f)/128f;
                float arch=Mathf.Sin(Mathf.PI*t);
                float y=-2.56f+(i==0||i==xx.Length-1?0:Mathf.Sin(Mathf.PI*i/(xx.Length-1))*(11.5f+6*Mathf.Sin(3.2f+t*8.6f+i*.65f))*arch);
                if(j>0&&j<8&&i>0&&i<xx.Length-1)y+=Mathf.Sin(j*1.35f+i*1.4f)*.65f*arch;
                grid[i,j]=V(xx[i],y,j*4f);
            }
            for(int i=0;i<xx.Length-1;i++)for(int j=0;j<8;j++){
                Vector3 p=grid[i,j],q=grid[i,j+1],r=grid[i+1,j+1],u=grid[i+1,j];
                Color32 col=i==0||i>=xx.Length-2?C(0xb4b3a2,40):C(0x829c84,53);
                Face(p,q,r,col);Face(p,r,u,(i+j)%3==0?C(0x8e9f88,53):col);
            }
        }
        Vector3 GatePoint(float theta,float rx,float ry,float z)=>V(rx*Mathf.Cos(theta),1.08f+ry*Mathf.Sin(theta),z);
        void GateRib(float z,float outerX,float outerY,float innerX,float innerY,Color32 col,bool frontRib){
            const int count=32;
            float front=z-.30f,back=z+.30f;
            for(int i=0;i<count;i++){
                float a=i*Mathf.PI/count,b=(i+1)*Mathf.PI/count;
                Vector3 of0=GatePoint(a,outerX,outerY,front),of1=GatePoint(b,outerX,outerY,front);
                Vector3 in0=GatePoint(a,innerX,innerY,front),in1=GatePoint(b,innerX,innerY,front);
                Vector3 ob0=GatePoint(a,outerX,outerY,back),ob1=GatePoint(b,outerX,outerY,back);
                Vector3 ib0=GatePoint(a,innerX,innerY,back),ib1=GatePoint(b,innerX,innerY,back);
                Quad(in0,in1,of1,of0,col);Quad(ib0,ob0,ob1,ib1,col);
                Quad(of0,of1,ob1,ob0,White);Quad(in0,ib0,ib1,in1,C(0x9ca8a7,43));
                if(frontRib){
                    float xr=innerX+.12f,yr=innerY+.16f;
                    Vector3 p=GatePoint(a,xr,yr,front-.009f),q=GatePoint(b,xr,yr,front-.009f),
                        r=GatePoint(b,xr+.055f,yr+.071f,front-.009f),s=GatePoint(a,xr+.055f,yr+.071f,front-.009f);
                    Quad(p,q,r,s,C(0xbf8737,43));
                    ShadowTri(in0,in1,of1);ShadowTri(in0,of1,of0);
                }
            }
        }
        void Disc(float x,float y,float z,float r,Color32 color){
            const int sides=36;
            for(int i=0;i<sides;i++){
                float a=i*6.283185f/sides,b=(i+1)*6.283185f/sides;
                Face(V(x,y,z),V(x+r*Mathf.Cos(b),y+r*Mathf.Sin(b),z),V(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a),z),color);
            }
        }
        void GateEmblem(float y,float z){
            Disc(0,y,z,1.05f,C(0x324d59,43));
            Disc(0,y,z-.014f,.92f,C(0xebe4d3,40));
            Disc(0,y,z-.029f,.83f,C(0x3e6373,43));
            Disc(0,y,z-.051f,.325f,C(0xe4b45c,43));
            for(int i=0;i<12;i++){
                float a=i*6.283185f/12,b=a+.055f,cc=a-.055f;
                Quad(V(Mathf.Cos(cc)*.41f,y+Mathf.Sin(cc)*.41f,z-.055f),
                     V(Mathf.Cos(b)*.41f,y+Mathf.Sin(b)*.41f,z-.055f),
                     V(Mathf.Cos(b)*.70f,y+Mathf.Sin(b)*.70f,z-.055f),
                     V(Mathf.Cos(cc)*.70f,y+Mathf.Sin(cc)*.70f,z-.055f),C(0xecd28d,43));
            }
        }
        void SailLandmark(){
            // The Solaris Gate, a paired laminated arch with solar lamellae, open central emblem,
            // slim structural cross-members and bronze fittings: unmistakable first-view focal point.
            float z=24.2f,rx=5.86f,ry=8.33f,ix=5.28f,iy=7.65f;
            for(int s=-1;s<=1;s+=2){
                Box(s*5.58f,-.21f,z,1.32f,1.18f,2.52f,C(0xc9c1b2,40));
                Box(s*5.58f,.78f,z,1.03f,1.15f,2.16f,White);
                Box(s*5.58f,1.05f,z,1.12f,.29f,2.27f,C(0x8e9a98,43));
            }
            GateRib(z-1.0f,rx,ry,ix,iy,White,true);
            GateRib(z+1.0f,rx-.06f,ry+.18f,ix-.05f,iy+.12f,C(0xe7e2d4,40),false);
            for(int i=3;i<30;i++){
                float a=i*Mathf.PI/32f;
                Vector3 a0=GatePoint(a,rx-.22f,ry-.29f,z-.66f),a1=GatePoint(a,rx-.25f,ry-.20f,z+.66f);
                Cylinder(a0,a1,.055f,.055f,8,C(0x627578,43));
                if(i%2==0){
                    float b=(i+1f)*Mathf.PI/32f;
                    Vector3 f0=GatePoint(a,rx+.025f,ry+.025f,z-.69f),f1=GatePoint(b,rx+.025f,ry+.025f,z-.69f),
                        r0=GatePoint(a,rx-.035f,ry+.205f,z+.69f),r1=GatePoint(b,rx-.035f,ry+.205f,z+.69f);
                    Face(f0,f1,r1,C(0x48677b,32));Face(f0,r1,r0,C(0x48677b,32));
                    Cylinder(f0,r0,.023f,.023f,6,Steel);Cylinder(f1,r1,.023f,.023f,6,Steel);
                }
            }
            // Suspended sign on a narrow brace, fully above the four-metre jump envelope.
            Cylinder(V(0,8.73f,z-1.25f),V(0,7.77f,z-1.25f),.055f,.055f,8,Steel);
            Cylinder(V(-.54f,8.58f,z-.99f),V(-.49f,7.81f,z-1.28f),.036f,.036f,7,Steel);
            Cylinder(V(.54f,8.58f,z-.99f),V(.49f,7.81f,z-1.28f),.036f,.036f,7,Steel);
            GateEmblem(7.05f,z-1.40f);
        }
        public SolarDistrict(int variant,bool detailed=true){
            district=variant;this.detailed=detailed;rng=new System.Random(76400+district*177);Build();CoastStreetGeometry.Add(this,district);
        }
        void Build(){
            Box(0,-.52f,16,8.48f,1.0f,32,Slate);
            Box(0,-.75f,16,8.58f,.24f,32,Cream);
            Box(0,-1.03f,16,5.75f,.36f,32,White);
            for(int lane=-1;lane<=1;lane++){
                float x=lane*RunnerMotor.LaneWidth;
                Box(x,-.07f,16,2.24f,.14f,32,lane==0?Road:Outer);
                for(int j=0;j<4;j++){
                    float z=j*8+4;
                    Floor(x-.10f,z,.024f,1.73f,.003f,C(0xabb7b5));
                    Floor(x+.10f,z,.024f,1.73f,.003f,C(0xabb7b5));
                    Floor(x,z-2.65f,1.90f,.014f,.001f,C(0x53646d));
                }
            }
            for(int side=-1;side<=1;side+=2){
                Floor(side*1.125f,16,.049f,32,.005f,White);
                Floor(side*3.395f,16,.071f,32,.005f,Amber);
                for(int j=0;j<8;j++)Floor(side*1.125f,j*4+.9f,.082f,.80f,.008f,White);
                Box(side*3.81f,.045f,16,.54f,.25f,32,Cream);
                Box(side*4.17f,.54f,16,.092f,.10f,32,Steel);
                Box(side*4.17f,.25f,16,.046f,.06f,32,Slate);
                for(int j=0;j<5;j++){
                    float z=2.8f+j*6.6f;
                    Box(side*4.17f,.30f,z,.15f,.59f,.16f,Steel);
                    Box(side*3.80f,.175f,z,.44f,.04f,1.56f,OceanBlue);
                }
                for(int j=0;j<2;j++){
                    float z=9+j*16;
                    Cylinder(V(side*2.68f,-2.54f,z),V(side*2.68f,-.73f,z),.58f,.49f,12,White);
                    Box(side*2.68f,-.95f,z,1.26f,.18f,1.35f,Cream);
                }
                // Short amber caps on blue steel lampposts; day and night shaders share the asset.
                if(district%2==0){
                    Cylinder(V(side*4.76f,-.22f,9f),V(side*4.76f,4.0f,9f),.105f,.060f,8,Steel);
                    Cylinder(V(side*4.76f,4.0f,9f),V(side*4.07f,4.3f,9f),.058f,.047f,8,White);
                    Box(side*4.03f,4.3f,9,.55f,.11f,.30f,White);
                    Box(side*4.03f,4.23f,9,.47f,.04f,.23f,L(0xffe6a3));
                    if(side<0){
                        ShadowTri(V(-4.68f,0,9),V(-4.82f,0,9),V(-4.82f,4,9));
                        ShadowTri(V(-4.68f,0,9),V(-4.82f,4,9),V(-4.68f,4,9));
                        ShadowTri(V(-4.0f,4.35f,8.85f),V(-4.28f,4.35f,9.12f),V(-3.75f,4.35f,9.12f));
                    }
                }
            }
            ChapterEnvironment();
        }
    }
}
