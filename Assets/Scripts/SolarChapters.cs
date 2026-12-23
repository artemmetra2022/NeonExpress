using System;
using UnityEngine;
namespace NeonExpress {
    public enum CoastChapter { Harbour, Botanical, Viaduct }
    public sealed partial class SolarDistrict {
        public static CoastChapter ChapterOf(int variant) {
            int tile=((variant%12)+12)%12;
            return (CoastChapter)(tile/4);
        }
        // Three geographically distinct chapter signatures; all use the same three-lane datum and batched mesh.
        static readonly Color32 MarinaMast=C(0x9ca8a9,43),MarinaDeck=C(0xb69570,42),
            GardenFrame=C(0x537a6d,43),GardenStone=C(0xd9d3be,40),
            ViaductIvory=C(0xe4ddca,40),CliffRock=C(0xa6a29a,41);
        void ChapterEnvironment(){
            Coast();
            // The authored offshore landform runs continuously between districts 03–06,
            // including the harbour-to-garden boundary.
            Headland();
            switch(ChapterOf(district)){
                case CoastChapter.Harbour:Harbour();break;
                case CoastChapter.Botanical:Botanical();break;
                case CoastChapter.Viaduct:Viaduct();break;
            }
        }
        void RightPlatform(float centre,float width,float surface,Color32 top){
            float bottom=-2.63f;
            Box(centre,(bottom+surface)*.5f,16,width,surface-bottom,32,GardenStone);
            Floor(centre,16,width-.035f,31.998f,surface+.003f,top);
        }
        void Bollard(float x,float y,float z,float h=.50f){
            Cylinder(V(x,y,z),V(x,y+h,z),.088f,.084f,10,Slate);
            Cylinder(V(x,y+h-.085f,z),V(x,y+h,z),.135f,.135f,10,Steel);
            Box(x,y+.035f,z,.30f,.07f,.27f,Steel);
        }
        void Rope(Vector3 a,Vector3 b,float sag){
            Vector3 prev=a;
            for(int j=1;j<=6;j++){
                float t=j/6f;Vector3 q=a+(b-a)*t-Vector3.up*(sag*Mathf.Sin(t*Mathf.PI));
                Cylinder(prev,q,.020f,.020f,5,C(0x968d79,42));prev=q;
            }
        }
        void Ring(float x,float y,float z,float radius,bool side=false){
            int count=14;
            for(int i=0;i<count;i++){
                float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
                Vector3 p=side?V(x,y+radius*Mathf.Sin(a),z+radius*Mathf.Cos(a)):V(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),z);
                Vector3 q=side?V(x,y+radius*Mathf.Sin(b),z+radius*Mathf.Cos(b)):V(x+radius*Mathf.Cos(b),y+radius*Mathf.Sin(b),z);
                Cylinder(p,q,.055f,.055f,6,i%5<2?White:C(0xe07b48,43));
            }
        }
        // Curved sailing hull: bow tapers to a narrow stem, beam swells amidships,
        // smooth raised sheer and angled chines. Deck, cockpit and rigging are actual volumes.
        void Yacht(float x,float z,float length,float width,float mastHeight,bool sails,bool motor,int palette){
            float[] shape={.13f,.61f,.93f,1f,.88f,.54f,.055f};
            float[] dz={-.5f,-.37f,-.17f,.08f,.28f,.42f,.5f};
            const int rings=7;
            Vector3[,] hull=new Vector3[rings,5];
            const float top=-1.65f;
            Color32 shell=palette%2==0?C(0xeae6dc,40):C(0xd9e2df,40);
            for(int i=0;i<rings;i++){
                float zz=z+dz[i]*length,w=shape[i]*width*.5f;
                float sheer=top+(i==6?.20f:(i==0?.08f:0));
                hull[i,0]=V(x-w,sheer,zz);
                hull[i,1]=V(x-w*.73f,-2.46f,zz);
                hull[i,2]=V(x,-2.79f,zz);
                hull[i,3]=V(x+w*.73f,-2.46f,zz);
                hull[i,4]=V(x+w,sheer,zz);
            }
            for(int i=0;i<rings-1;i++){
                for(int s=0;s<4;s++){
                    Vector3 a=hull[i,s],b=hull[i+1,s],c=hull[i+1,s+1],d=hull[i,s+1];
                    Face(a,c,b,s==0||s==3?shell:C(0x3e6577,43));Face(a,d,c,s==0||s==3?shell:C(0x3e6577,43));
                }
                Quad(hull[i,0],hull[i+1,0],hull[i+1,4],hull[i,4],MarinaDeck);
                // Slim fashion stripe near the sheerline, visible from the promenade.
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 a=hull[i,sign<0?0:4],b=hull[i+1,sign<0?0:4];
                    Vector3 aa=a+V(sign*.014f,-.11f,0),bb=b+V(sign*.014f,-.11f,0);
                    Vector3 cc=bb-Vector3.up*.075f,dd=aa-Vector3.up*.075f;
                    if(sign<0)Quad(aa,bb,cc,dd,OceanBlue);else Quad(dd,cc,bb,aa,OceanBlue);
                }
            }
            foreach(int edge in new[]{0,rings-1}){
                Vector3 centre=V(x,-2.14f,hull[edge,0].z);
                for(int s=0;s<5;s++){
                    int j=(s+1)%5;Face(centre,hull[edge,j],hull[edge,s],shell,edge==rings-1);
                }
            }
            // Deck rails, bench seats, wheelhouse; no hidden cabin meshes.
            float half=width*.43f;
            for(int sign=-1;sign<=1;sign+=2){
                for(int j=0;j<4;j++){
                    float zz=z-length*.31f+j*length*.17f;
                    Cylinder(V(x+sign*half,top+.035f,zz),V(x+sign*half,top+.42f,zz),.025f,.022f,6,MarinaMast);
                    if(j<3)Cylinder(V(x+sign*half,top+.42f,zz),V(x+sign*half,top+.42f,zz+length*.17f),.018f,.018f,6,MarinaMast);
                }
                Box(x+sign*width*.20f,top+.20f,z-length*.27f,width*.23f,.27f,length*.18f,C(0xb7b9b1,40));
                Box(x+sign*width*.20f,top+.36f,z-length*.27f,width*.20f,.075f,length*.16f,C(0x3e777e,32));
            }
            float cabinZ=z+length*.08f;
            Box(x,top+.31f,cabinZ,width*.64f,.60f,length*.28f,shell);
            Box(x,top+.67f,cabinZ,width*.69f,.14f,length*.30f,White);
            Inward(x-width*.323f,top+.38f,cabinZ,length*.23f,.32f,C(0x547b89,32));
            Front(x,top+.38f,cabinZ-length*.141f,width*.49f,.31f,C(0x547b89,32));
            if(motor){
                Box(x,top+.86f,cabinZ,width*.50f,.20f,length*.21f,C(0x557683,32));
                Box(x,top+1.00f,cabinZ,width*.63f,.10f,length*.33f,White);
                Cylinder(V(x,top+1f,cabinZ),V(x,top+1.87f,cabinZ),.043f,.025f,8,MarinaMast);
                return;
            }
            float mastZ=z+length*.10f,head=top+mastHeight;
            Cylinder(V(x,top+.08f,mastZ),V(x,head,mastZ),.069f,.039f,10,MarinaMast);
            Cylinder(V(x,top+.83f,mastZ),V(x,top+.83f,z-length*.40f),.055f,.036f,8,MarinaMast);
            Rope(V(x,head-.08f,mastZ),V(x,top+.08f,z+length*.47f),.09f);
            Rope(V(x,head-.08f,mastZ),V(x,top+.10f,z-length*.45f),.07f);
            foreach(int sign in new[]{-1,1}){
                Rope(V(x,head-.20f,mastZ),V(x+sign*width*.46f,top+.05f,z-length*.02f),.07f);
                Cylinder(V(x+sign*.17f,head-.55f,mastZ),V(x-sign*.17f,head-.55f,mastZ),.019f,.019f,6,MarinaMast);
            }
            if(sails){
                // Curved sail panels with camber and panel stitching; doubled faces because fabric is thin.
                Vector3 a=V(x,head-.18f,mastZ),b=V(x,top+.89f,mastZ),c=V(x,top+.94f,z-length*.43f),
                    m=V(x+.30f,top+mastHeight*.43f,(mastZ+z-length*.43f)*.5f);
                SailPanel(a,b,c,m,White);
                Vector3 j0=V(x,head-.52f,mastZ),j1=V(x,top+.52f,z+length*.45f),
                    j2=V(x,top+mastHeight*.19f,mastZ+.22f),jm=V(x-.20f,top+mastHeight*.35f,z+length*.23f);
                SailPanel(j0,j1,j2,jm,C(0xe9e6d9,40));
            }else{
                // A furled main in a blue weather cover, visibly not the same raised sail silhouette.
                Cylinder(V(x,top+.86f,mastZ),V(x,top+.87f,z-length*.39f),.13f,.105f,10,C(0x446c76,42));
                Cylinder(V(x,top+.50f,z+length*.46f),V(x,head-.51f,mastZ),.048f,.031f,8,C(0x7d8d85,42));
            }
        }
        void SailPanel(Vector3 a,Vector3 b,Vector3 c,Vector3 m,Color32 col){
            for(int i=0;i<2;i++){
                bool rev=i==1;
                Face(a,b,m,col,rev);Face(b,c,m,col,rev);Face(c,a,m,col,rev);
            }
            Cylinder(b,m,.010f,.010f,5,C(0xc0b89f,42));
            Cylinder(c,m,.010f,.010f,5,C(0xc0b89f,42));
        }
        void HarbourDock(float z){
            float y=-1.70f;
            Box(-17.8f,y-.12f,z,7.80f,.24f,1.72f,MarinaDeck);
            Box(-17.8f,y-.01f,z- .82f,7.82f,.12f,.10f,C(0x81705a,42));
            Box(-17.8f,y-.01f,z+ .82f,7.82f,.12f,.10f,C(0x81705a,42));
            for(int j=0;j<22;j++)Floor(-21.50f+j*.347f,z,.025f,1.59f,y+.005f,C(0x85745b,42));
            foreach(int xx in new[]{-14,-18,-21}){
                foreach(int s in new[]{-1,1}){
                    Cylinder(V(xx,-2.82f,z+s*.80f),V(xx,y+.71f,z+s*.80f),.105f,.095f,8,MarinaMast);
                    Cylinder(V(xx,y+.62f,z+s*.80f),V(xx,y+.75f,z+s*.80f),.12f,.12f,8,White);
                }
            }
            Bollard(-21.30f,y,z+.45f,.40f);
        }
        void MarinaClub(float x,float z,float w,float d){
            float y=-.21f;
            GroundArcade(x,z,w,d,y,true);
            float top=y+3.3f;
            // low, open observation terrace gives expansive harbour sightlines, not another high hotel
            Box(x,top+.14f,z,w+.70f,.26f,d+.56f,C(0xede6d7,40));
            Floor(x,z,w*.88f,d*.86f,top+.282f,MarinaDeck);
            Box(x,top+.80f,z,w*.88f,.10f,.090f,Steel);
            foreach(int s in new[]{-1,1}){
                Box(x+s*w*.45f,top+.80f,z,.055f,.065f,d*.90f,Steel);
                for(int j=0;j<7;j++)Box(x+s*w*.45f,top+.50f,z-d*.42f+j*d*.14f,.049f,.68f,.049f,Steel);
            }
            for(int j=0;j<3;j++)TableSet(x-w*.21f,top+.28f,z+(j-1)*d*.24f,j%2==0);
            Box(x+w*.30f,top+1.10f,z,w*.24f,1.65f,d*.47f,C(0xbba68c,40));
            Box(x+w*.30f,top+1.96f,z,w*.31f,.18f,d*.55f,White);
            Awning(x+w*.19f,top+1.82f,z,w*.43f,d*.50f,false);
        }
        void HarbourTower(float x,float z){
            float y=-.15f;
            Box(x,y+.22f,z,3.8f,.44f,3.55f,Cream);
            Cylinder(V(x,y+.44f,z),V(x,y+6.05f,z),1.25f,1.02f,12,C(0xddd8ca,40));
            Cylinder(V(x,y+5.82f,z),V(x,y+6.02f,z),1.54f,1.54f,16,Slate);
            Cylinder(V(x,y+6.02f,z),V(x,y+7.82f,z),1.32f,1.21f,14,C(0x5e8792,32));
            for(int n=0;n<12;n++){
                float a=n*6.283185f/12;
                Cylinder(V(x+1.32f*Mathf.Cos(a),y+6.03f,z+1.32f*Mathf.Sin(a)),V(x+1.22f*Mathf.Cos(a),y+7.82f,z+1.22f*Mathf.Sin(a)),.045f,.043f,6,MarinaMast);
            }
            Cylinder(V(x,y+7.78f,z),V(x,y+8.11f,z),1.55f,1.52f,14,White);
            Cylinder(V(x,y+8.10f,z),V(x,y+8.92f,z),.05f,.04f,8,MarinaMast);
            for(int j=0;j<3;j++)Box(x,y+1.45f+j*1.52f,z-1.11f,.75f,.39f,.033f,C(0x587881,32));
        }
        // Alternating-cloth coastal sail canopy. A tensioned saddle span between four
        // masts with its own underside, hems and real corner attachments. Above the jump envelope.
        Vector3 SailPoint(float u,float v,float z){
            float x=Mathf.Lerp(-4.75f,4.75f,u), zz=z+Mathf.Lerp(-3.7f,3.7f,v);
            float h=6.0f+1.02f*(2*u-1)*(2*v-1)-.37f*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*Mathf.PI);
            return V(x,h,zz);
        }
        void RegattaSail(float z){
            int nx=detailed?12:6,nz=detailed?10:5;
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                float u=i/(float)nx,v=j/(float)nz,du=1f/nx,dv=1f/nz;
                Vector3 a=SailPoint(u,v,z),b=SailPoint(u,v+dv,z),c=SailPoint(u+du,v+dv,z),d=SailPoint(u+du,v,z);
                int stripe=i*6/nx;
                Color32 cloth=stripe==0||stripe==5?C(0xefaa60,40):stripe==2?C(0x80bfb8,40):C(0xf7e5c2,40);
                // Triangular panels are planar per face even where the fabric curves.
                Face(a,b,c,cloth);Face(a,c,d,cloth);
                Vector3 off=V(0,-.025f,0);
                Face(a+off,c+off,b+off,cloth);Face(a+off,d+off,c+off,cloth);
            }
            for(int j=0;j<2;j++)for(int k=0;k<2;k++){
                Vector3 q=SailPoint(j,k,z),end=q+V((j*2-1)*.52f,.29f,(k*2-1)*.37f);
                Cylinder(V(end.x,-.33f,end.z),end,.086f,.050f,8,MarinaMast);
                Cylinder(q,end,.025f,.025f,6,Slate);
                Box(end.x,.02f,end.z,.36f,.25f,.36f,Cream);
            }
            for(int i=0;i<=6;i++){
                float u=i/6f;
                for(int j=0;j<nz;j++){
                   Vector3 a=SailPoint(u,j/(float)nz,z)-V(0,.038f,0),b=SailPoint(u,(j+1f)/nz,z)-V(0,.038f,0);
                   Cylinder(a,b,.012f,.012f,4,C(0xb69c79,42));
                }
            }
        }
        void Harbour(){
            if(district==1||district==3)RegattaSail(17);
            // Continuous quay over the sandy side apron; the water shader and datum are unchanged.
            Box(-13.68f,-1.98f,16,2.32f,.92f,32,C(0xc6beb0,41));
            Box(-13.68f,-1.47f,16,2.39f,.17f,32,Cream);
            Floor(-13.68f,16,2.27f,31.998f,-1.381f,C(0xc7c0b0,41));
            for(int j=0;j<7;j++){
                float zz=2.15f+j*4.55f;
                Bollard(-14.63f,-1.38f,zz,.42f);
                Floor(-13.68f,zz,2.20f,.019f,-1.379f,C(0x9d9a8f,41));
            }
            HarbourDock(5.3f);HarbourDock(24.6f);
            float boatX=-19.20f-(district%2)*2.65f,boatZ=15.3f;
            Yacht(boatX,boatZ,9.3f+district*.35f,2.65f,7.85f+(district%2)*.7f,district!=1,false,district);
            Rope(V(boatX-1.10f,-1.45f,boatZ-3.0f),V(-21.30f,-1.26f,5.75f),.29f);
            Rope(V(boatX-1.10f,-1.45f,boatZ+3.1f),V(-21.30f,-1.26f,25.05f),.23f);
            if(district%2==0)Yacht(-27.2f,25.3f,7.0f,2.23f,6.35f,false,true,1);
            else Yacht(-29.5f,10.2f,9.4f,2.45f,7.65f,true,false,1);
            if(district==2)LighthouseIsland();
            RightPlatform(7.84f,6.73f,-.54f,C(0xd5ccba,41));
            RightPlatform(13.45f,5.0f,-.21f,C(0xe1d6c1,41));
            Floor(48f,16,87,32,-2.63f,Ground);
            // Occasional planted coastal trees rather than a wall of hotels.
            if(district==0||district==3)Palm(8.65f,10.3f,-.54f,5.36f,true);
            else GardenTree(8.8f,6.8f,-.54f,4.0f);
            Planting(7.3f,25.2f,-.54f,district);
            FloralBed(7.2f,-.54f,15.8f,district);
            PromenadeBench(6.23f,-.54f,18.3f);
            if(district%2==0){MarinaClub(17.2f,21.5f,9.8f,15.2f);Pavilion(13.7f,-.21f,5.7f,4.0f,5.6f,true);}
            else{MarinaClub(15.8f,9.5f,9.0f,15.2f);HarbourTower(16.0f,24.3f);}
            // One distant warehouse silhouette, rather than a repeating high-rise wall.
            Box(34.5f,.52f,19,12,6.25f,20,C(0xd5cdbc,40));
            Box(34.5f,3.82f,19,12.4f,.42f,20.3f,Slate);
            Inward(28.48f,1.55f,19,17.4f,2.15f,C(0x7f9ca0,32));
            for(int j=0;j<8;j++)Box(28.44f,1.55f,11.0f+j*2.35f,.085f,2.30f,.10f,Steel);
            // Harbour life ring and an occasional boardwalk palm add depth on both sides.
            Cylinder(V(-7.12f,-.25f,18.7f),V(-7.12f,1.62f,18.7f),.048f,.048f,7,MarinaMast);
            Ring(-7.10f,1.35f,18.7f,.28f,true);
            if(district%2==0){Palm(-8.04f,27.0f,-2.36f,4.7f,false);PromenadeBench(-5.83f,-.273f,12.4f);}
            MarinaCafeStreet();
            if(district==0)SailLandmark();
        }
        // Stepped garden walls, terrace staircases, and sky-lit conservatory buildings.
        void Terrace(float lo,float hi,float y){
            float baseY=-2.63f;
            Box((lo+hi)*.5f,(baseY+y)*.5f,16,hi-lo,y-baseY,32,GardenStone);
            Floor((lo+hi)*.5f,16,hi-lo-.12f,31.998f,y+.008f,C(0x78966a,53));
            Box(lo+.05f,y-.11f,16,.22f,.26f,32,C(0xe4ddc9,40));
            for(int j=0;j<12;j++){
                float z=1.30f+j*2.65f;
                Inward(lo-.011f,y-.48f,z,.018f,.70f,C(0xa5a394,41));
            }
            if(y>1){
                Box(lo+.08f,y+.66f,16,.058f,.067f,32,GardenFrame);
                for(int j=0;j<8;j++)Box(lo+.08f,y+.33f,2+j*4,.051f,.69f,.051f,GardenFrame);
            }
        }
        void GardenSteps(float start,float end,float y0,float y1,float z){
            const int n=12;
            for(int j=0;j<n;j++){
                float a=start+(end-start)*j/n,b=start+(end-start)*(j+1)/n;
                float high=y0+(y1-y0)*(j+1)/n;
                Box((a+b)*.5f,(high+y0)*.5f,z,b-a,high-y0,2.08f,C(0xded7c5,40));
                Box((a+b)*.5f,high+.014f,z,b-a,.028f,2.11f,Cream);
            }
            foreach(int s in new[]{-1,1}){
                Cylinder(V(start,y0+.80f,z+s*1.1f),V(end,y1+.80f,z+s*1.1f),.039f,.039f,8,GardenFrame);
                for(int i=0;i<5;i++){
                    float t=i/4f,x=start+(end-start)*t,y=y0+(y1-y0)*t;
                    Cylinder(V(x,y,z+s*1.10f),V(x,y+.80f,z+s*1.10f),.030f,.028f,6,GardenFrame);
                }
            }
        }
        Vector3 GreenPoint(float x,float y,float z,float rx,float ry,float theta)
          =>V(x+rx*Mathf.Cos(theta),y+.70f+ry*Mathf.Sin(theta),z);
        void TerraceTree(float x,float z,float y,float h){
            Vector3 foot=V(x,y,z),fork=V(x+.12f,y+h*.54f,z-.15f);
            Cylinder(foot,fork,h*.038f,h*.016f,10,Bark);
            for(int j=0;j<4;j++){
                float a=j*1.5707963f+R(-.15f,.15f);
                Vector3 tip=fork+V(Mathf.Cos(a)*R(.55f,.96f),R(.43f,.86f),Mathf.Sin(a)*R(.55f,.96f));
                Cylinder(fork-Vector3.up*.12f,tip,h*.015f,h*.006f,7,Bark);
                Crown(tip.x,tip.y+.22f,tip.z,R(.73f,.98f),R(.62f,.76f),R(.72f,.96f),Leaf,false);
            }
            Crown(fork.x,fork.y+h*.31f,fork.z,.90f,.72f,.87f,LeafBright,false);
        }
        void Conservatory(float x,float y,float z,float rx,float ry,float length){
            // Open botanical pavilion: curved metal greenhouse ribs, alternating glazed roof
            // panels, genuinely open sides so the inner bed of tropical plants remains visible.
            int ribs=6,segments=16;
            float z0=z-length*.50f;
            Box(x,y+.12f,z,rx*2+.45f,.24f,length+.36f,GardenStone);
            Floor(x,z,rx*2-.18f,length-.35f,y+.25f,C(0xb6b8a4,41));
            for(int k=0;k<ribs;k++){
                float zz=z0+length*k/(ribs-1);
                for(int sign=-1;sign<=1;sign+=2){
                    Cylinder(V(x+sign*rx,y+.25f,zz),V(x+sign*rx,y+.70f,zz),.095f,.095f,8,GardenFrame);
                    Box(x+sign*rx,y+.26f,zz,.28f,.15f,.28f,White);
                }
                for(int j=0;j<segments;j++){
                    float a=j*Mathf.PI/segments,b=(j+1)*Mathf.PI/segments;
                    Vector3 p=GreenPoint(x,y,zz,rx,ry,a),q=GreenPoint(x,y,zz,rx,ry,b);
                    Cylinder(p,q,.064f,.064f,7,GardenFrame);
                    if(k==ribs-1)continue;
                    float next=z0+length*(k+1)/(ribs-1);
                    Vector3 p1=GreenPoint(x,y,next,rx,ry,a),q1=GreenPoint(x,y,next,rx,ry,b);
                    if(j%2==0)Cylinder(p,p1,.035f,.035f,6,GardenFrame);
                    // Upper, lightly tinted glazing. Side openings allow a real view into the greenhouse.
                    if(j>=3&&j<=12&&(j+k)%4!=0){
                        Color32 pane=C((j+k)%3==0?0x9dbdc3:0x8eafb7,32);
                        Quad(p,q,q1,p1,pane);Quad(p1,q1,q,p,pane);
                    }
                }
            }
            // Three planted beds of different heights under the open canopy.
            for(int j=0;j<3;j++){
                float zz=z-length*.32f+j*length*.32f;
                Box(x,y+.34f,zz,rx*1.10f,.19f,2.92f,C(0xa59981,40));
                Floor(x,zz,rx*1.04f,2.82f,y+.445f,C(0x817659,52));
                for(int i=0;i<3;i++){
                    float xx=x-rx*.36f+i*rx*.36f;
                    Shrub(xx,y+.46f,zz+R(-.68f,.68f),R(.25f,.36f),i%2==0?LeafBright:Leaf);
                }
                if(j%2==0){
                    float lx=x+rx*.31f;
                    GardenPatch(lx,y+.26f,zz,1.03f,1.12f,C(0x8b8067,52));
                    TerraceTree(lx,zz,y+.27f,ry*.64f);
                }else{
                    Palm(x,zz,y+.46f,ry*.62f,false);
                }
            }
            // Pale ceramic entry steps at the front of the glass hall.
            for(int j=0;j<4;j++)Box(x,y+.04f+j*.053f,z0-.62f+j*.16f,rx*1.35f,.082f,.37f,Cream);
        }
        void GardenGateway(){
            // Square trellis gate and hanging leaf ornament, deliberately unlike the marina's solar disc.
            const float z=18.0f;
            foreach(int s in new[]{-1,1}){
                Box(s*5.15f,-.02f,z,1.18f,1.14f,1.60f,GardenStone);
                Box(s*5.15f,3.12f,z,.60f,6.20f,.60f,GardenFrame);
                Box(s*4.85f,3.00f,z,.12f,5.70f,.91f,White);
                for(int j=0;j<6;j++){
                    float yy=1.20f+j*.77f;
                    Crown(s*5.33f,yy,z+((j%2)==0?.25f:-.25f),.39f,.48f,.56f,Leaf,false);
                }
            }
            for(int j=0;j<6;j++){
                float zz=z-.94f+j*.37f;
                Box(0,6.02f,zz,10.88f,.28f,.19f,GardenFrame);
            }
            Box(0,5.70f,z-.90f,3.40f,.54f,.20f,GardenStone);
            // Stylised botanical symbol, two contrasting folded leaves on a dark green panel.
            Front(0,5.70f,z-1.01f,3.13f,.43f,C(0x456456,43));
            Face(V(-.44f,5.60f,z-1.025f),V(-.98f,5.89f,z-1.025f),V(-.15f,5.78f,z-1.025f),C(0xc1db99,54));
            Face(V(.44f,5.60f,z-1.025f),V(.15f,5.78f,z-1.025f),V(.98f,5.89f,z-1.025f),C(0x9abe74,54));
            Front(0,5.69f,z-1.023f,.055f,.32f,C(0xc9d8b0,54));
        }
        void Cascade(float z){
            // A sequence of stepped reflecting basins, water-lip and planting walls.
            float[] xx={9.9f,15.8f,21.8f};
            float[] yy={-.47f,1.93f,4.54f};
            for(int i=0;i<3;i++){
                float x=xx[i],y=yy[i];
                Box(x,y-.07f,z,3.60f,.18f,5.1f,GardenStone);
                Box(x,y+.04f,z,3.30f,.09f,4.73f,C(0x77b8b2,32));
                Box(x-1.68f,y+.12f,z,.18f,.24f,4.86f,White);
                Box(x,y+.12f,z-2.37f,3.35f,.24f,.18f,White);
                Box(x,y+.12f,z+2.37f,3.35f,.24f,.18f,White);
                if(i==0)continue;
                float bank=x-1.72f,lower=yy[i-1]+.10f,upper=y+.11f;
                Inward(bank,lower+(upper-lower)*.5f,z,1.55f,upper-lower,C(0x93c6c6,32));
                for(int j=0;j<7;j++)Inward(bank-.006f,lower+(upper-lower)*.5f,z-.70f+j*.23f,.036f,upper-lower,C(0xb7d8d2,32));
            }
        }
        void Botanical(){
            Floor(48f,16,87,32,-2.63f,Ground);
            Terrace(4.44f,10.40f,-.54f);
            Terrace(10.40f,16.3f,1.92f);
            Terrace(16.3f,22.5f,4.53f);
            Terrace(22.5f,32.8f,7.30f);
            Terrace(32.8f,43.8f,9.2f);
            GardenSteps(5.65f,10.42f,-.54f,1.92f,district%2==0?5.20f:25.85f);
            GardenSteps(11.02f,16.32f,1.92f,4.53f,district%2==0?26.15f:6.05f);
            GardenSteps(17.0f,22.52f,4.53f,7.30f,14.4f);
            // Terraces alternate high glass houses and outdoor tropical plant collections.
            Conservatory(19.55f,4.53f,district%2==0?9.5f:22.3f,2.75f,4.60f,14.0f);
            Conservatory(28.00f,7.30f,district%2==0?22.1f:9.55f,4.05f,5.36f,15.0f);
            GardenTree(8.48f,8.1f,-.54f,4.45f);
            TerraceTree(13.35f,18.6f,1.92f,4.11f);
            if(district%2==0)Palm(12.35f,25.0f,1.92f,4.75f,true);
            else TerraceTree(8.15f,25.2f,-.54f,3.72f);
            Planting(7.70f,14.6f,-.54f,district);
            FloralBed(6.25f,-.54f,21.9f,district+1);
            Planting(13.7f,7.8f,1.92f,district+2);
            Planting(20.1f,26.8f,4.53f,district+3);
            // A broad, elevated botanical silhouette behind the greenhouse roofs.
            Crown(39.2f,12.2f,8.5f,3.4f,2.45f,3.1f,Leaf,false);
            Crown(40.0f,11.7f,24.2f,3.0f,2.26f,2.7f,Leaf,false);
            if(district==4)GardenGateway();
            if(district==5||district==7)Cascade(15.5f);
            if(district==6)Pavilion(-10.2f,-2.45f,17.3f,4.6f,6.8f,false);
            // The promenade now has clustered palms and flowering planters framing the bay.
            Palm(-7.05f,district%2==0?11.2f:23.0f,-.273f,4.35f,false);
            PromenadeBench(-5.86f,-.273f,district%2==0?23.2f:11.0f);
        }
        // Limestone viaduct over a rocky coastal cutting: deterministic ridge heights along the 32m tile seams.
        float CliffHeight(int column,float z){
            float[] offsets={0f,-7.7f,-5.7f,2.1f,11.9f,18.8f,11.0f,6.0f};
            float t=((district-8)*32f+z)/128f;
            float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.10f))*(1f-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.86f)/.14f)));
            float wave=(float)Math.Sin((district*32f+z)*.11f+column*1.67f)*2.1f;
            return -2.63f+blend*(offsets[column]+(column==0?0:wave*(.42f+column*.10f)));
        }
        void CliffRidge(){
            float[] xx={6.02f,10.0f,14.8f,21.0f,28.5f,38.4f,51f,69f};
            Vector3[,] p=new Vector3[xx.Length,9];
            for(int i=0;i<xx.Length;i++)for(int j=0;j<9;j++)p[i,j]=V(xx[i],CliffHeight(i,j*4f),j*4f);
            for(int i=0;i<xx.Length-1;i++)for(int j=0;j<8;j++){
                Color32 col=i<2?C(0xaaa79a,41):((i+j)%3==0?C(0xb3a99b,41):CliffRock);
                if(i>=4&&(i+j)%4==0)col=C(0x8f9b77,53);
                Face(p[i,j],p[i,j+1],p[i+1,j+1],col);
                Face(p[i,j],p[i+1,j+1],p[i+1,j],i==2?C(0x938e83,41):col);
            }
            // Broken layered buttresses in the gorge and cracks across upper ridges.
            for(int j=0;j<6;j++){
                float z=3.0f+j*5.0f,x=17.4f+(j%2)*2.05f;
                float h=CliffHeight(3,z)+2.5f;
                RockStack(x,z,-7.80f-((j+district)%2),h+7.8f,2.15f+(j%3)*.35f,1.6f,false);
            }
        }
        void RockStack(float x,float z,float bottom,float height,float rx,float rz,bool coastal){
            int sides=9;float angle=(district+1)*.31f;Vector3[,] rings=new Vector3[5,sides];
            float[] heights={0,.25f,.51f,.79f,1f};float[] widths={1.18f,1.00f,.86f,.69f,.36f};
            for(int level=0;level<5;level++)for(int i=0;i<sides;i++){
                float a=angle+i*6.283185f/sides,irregular=R(.79f,1.21f),r=widths[level]*irregular;
                rings[level,i]=V(x+rx*r*Mathf.Cos(a)+height*.065f*level/4f,bottom+height*heights[level]+(level==0?0:R(-.22f,.23f)),z+rz*r*Mathf.Sin(a));
            }
            for(int l=0;l<4;l++)for(int i=0;i<sides;i++){
                int j=(i+1)%sides;Vector3 a=rings[l,i],b=rings[l,j],c=rings[l+1,j],d=rings[l+1,i];
                Color32 col= l==0?C(0x817f75,41):coastal?((l+i)%2==0?CliffRock:C(0xb4a58c,41)):CliffRock;
                Face(a,c,b,col);Face(a,d,c,(l+i)%3==0?C(0x958b7e,41):col);
            }
            Vector3 top=V(x+height*.065f,bottom+height+.05f,z);
            for(int i=0;i<sides;i++){
                int j=(i+1)%sides;
                Face(top,rings[4,j],rings[4,i],coastal?C(0x899875,53):C(0x9e9a87,41));
            }
        }
        // Low side retaining arches are part of the actual viaduct's structure. The track lies
        // above their crown; the side arch holes open on the gorge rather than painted decals.
        void SideViaduct(){
            foreach(int s in new[]{-1,1}){
                float x=s*3.82f;
                Box(x,-.79f,16,.66f,.30f,32,ViaductIvory);
                for(int j=0;j<3;j++){
                    float z=5.33f+j*10.67f;
                    const float radius=4.37f,centre=-5.15f;
                    // vertical pier base and true hollow curved voussoir ring.
                    Box(x,-7.0f,z-radius,.70f,4.70f,.84f,ViaductIvory);
                    Box(x,-7.0f,z+radius,.70f,4.70f,.84f,ViaductIvory);
                    for(int i=0;i<18;i++){
                        float a=i*Mathf.PI/18,b=(i+1)*Mathf.PI/18;
                        Vector3 f0=V(x-.35f,centre+radius*Mathf.Sin(a),z+radius*Mathf.Cos(a));
                        Vector3 f1=V(x-.35f,centre+radius*Mathf.Sin(b),z+radius*Mathf.Cos(b));
                        Vector3 o0=V(x-.35f,centre+(radius+.48f)*Mathf.Sin(a),z+(radius+.48f)*Mathf.Cos(a));
                        Vector3 o1=V(x-.35f,centre+(radius+.48f)*Mathf.Sin(b),z+(radius+.48f)*Mathf.Cos(b));
                        Vector3 shift=V(.70f,0,0);
                        Quad(f0,f1,o1,o0,ViaductIvory);Quad(f0+shift,o0+shift,o1+shift,f1+shift,ViaductIvory);
                        Quad(f0,o0,o0+shift,f0+shift,Cream);Quad(f1,f1+shift,o1+shift,o1,Cream);
                        Quad(f0,f0+shift,f1+shift,f1,Cream);
                    }
                }
            }
        }
        Vector3 AquPoint(float x,float y,float z,float rx,float ry,float a)
            =>V(x+rx*Mathf.Cos(a),y+ry*Mathf.Sin(a),z);
        void MasonrySpan(float x,float z,float radius,float spring,float rise,float thickness,float top){
            // 22 true limestone voussoirs plus spandrel masonry. The arch opening is hollow.
            const int n=22;float front=z-1.00f,back=z+1.00f;
            for(int i=0;i<n;i++){
                // A slightly recessed continuous mortar ring closes the light leaks between
                // the individual front voussoirs. Joints are dark stone, not holes to sky.
                float ma=i*Mathf.PI/n,mb=(i+1)*Mathf.PI/n;
                float mf=front+.026f,md=back-front-.052f;
                Vector3 mp=AquPoint(x,spring,mf,radius+.014f,rise+.014f,ma),mq=AquPoint(x,spring,mf,radius+.014f,rise+.014f,mb),
                    mP=AquPoint(x,spring,mf,radius+thickness-.010f,rise+thickness-.010f,ma),
                    mQ=AquPoint(x,spring,mf,radius+thickness-.010f,rise+thickness-.010f,mb),ms=V(0,0,md);
                Color32 mortar=C(0x9e9a8d,41);
                Quad(mp,mq,mQ,mP,mortar);Quad(mp+ms,mP+ms,mQ+ms,mq+ms,mortar);
                Quad(mp,mp+ms,mq+ms,mq,mortar);
                float a=i*Mathf.PI/n+.004f,b=(i+1)*Mathf.PI/n-.004f;
                Vector3 p=AquPoint(x,spring,front,radius,rise,a),q=AquPoint(x,spring,front,radius,rise,b),
                    P=AquPoint(x,spring,front,radius+thickness,rise+thickness,a),Q=AquPoint(x,spring,front,radius+thickness,rise+thickness,b);
                Vector3 s=V(0,0,back-front);
                Color32 stone=i%3==0?Cream:ViaductIvory;
                Quad(p,q,Q,P,stone);Quad(p+s,P+s,Q+s,q+s,stone);
                Quad(p,p+s,q+s,q,C(0xc6c0b2,40));
                Quad(P,Q,Q+s,P+s,White);
                Quad(p,P,P+s,p+s,GardenStone);Quad(q,q+s,Q+s,Q,GardenStone);
            }
            // Continuous upper wall, connecting the ring crown to the horizontal cornice.
            for(int i=0;i<n;i++){
                float a=i*Mathf.PI/n,b=(i+1)*Mathf.PI/n;
                Vector3 A=AquPoint(x,spring,front,radius+thickness,rise+thickness,a),B=AquPoint(x,spring,front,radius+thickness,rise+thickness,b);
                Vector3 u=V(A.x,top,front),v=V(B.x,top,front),s=V(0,0,back-front);
                // Keep spandrels above the real arch ring (not a box filling its opening).
                Quad(A,B,v,u,ViaductIvory);Quad(A+s,u+s,v+s,B+s,ViaductIvory);
                if(i%4==0)Front((A.x+B.x)*.5f,top-.24f,front-.009f,Mathf.Abs(A.x-B.x),.025f,C(0xa7a291,40));
            }
        }
        void Aqueduct(){
            const float z=20.0f,top=9.02f;
            // A dominant triple-span aqueduct, with the central opening wide/clear enough
            // for full standing jump in any lane. Its straight cornice contrasts with Solaris.
            MasonrySpan(0,z,4.64f,2.05f,5.12f,.52f,top);
            MasonrySpan(-9.0f,z,3.42f,2.05f,3.85f,.48f,top);
            MasonrySpan(9.0f,z,3.42f,2.05f,3.85f,.48f,top);
            foreach(float x in new[]{-12.77f,-5.17f,5.17f,12.77f}){
                Box(x,-.18f,z,1.22f,4.46f,2.20f,ViaductIvory);
                Box(x,1.99f,z,1.43f,.35f,2.33f,Cream);
                Box(x,-2.17f,z,1.55f,.52f,2.58f,GardenStone);
            }
            Box(0,9.12f,z,26.8f,.42f,2.21f,ViaductIvory);
            Box(0,9.42f,z-.96f,26.9f,.23f,.32f,Cream);
            Box(0,9.42f,z+.96f,26.9f,.23f,.32f,Cream);
            for(int j=0;j<14;j++){
                float x=-12.3f+j*1.89f;
                Box(x,9.65f,z-.96f,.20f,.40f,.29f,White);
                Box(x,9.65f,z+.96f,.20f,.40f,.29f,White);
            }
            Front(0,8.68f,z-1.015f,2.50f,.36f,C(0x8c998d,43));
            Front(0,8.68f,z-1.022f,2.29f,.07f,C(0xe4dbba,40));
        }
        void Viaduct(){
            // Narrow walkway above the cut; there are no hotels or garden rectangles here.
            RightPlatform(5.14f,1.42f,-.54f,StonePathColor());
            CliffRidge();
            SideViaduct();
            if(district==8)Aqueduct();
            // Isolated rock pinnacles rise directly from the surf, their silhouettes replace yachts.
            RockStack(-17.6f,8.5f,-3.15f,6.34f+(district%3)*.70f,3.00f,3.55f,true);
            RockStack(-27.8f,24.2f,-3.22f,9.15f+(district%2)*1.2f,4.30f,3.64f,true);
            RockStack(-12.1f,20.1f,-2.65f,2.75f,2.12f,2.45f,true);
            // Lookout recessed outside the running lane, with stone parapets and a bench.
            if(district%2==1){
                Box(8.35f,-.65f,21.2f,5.2f,.37f,5.3f,ViaductIvory);
                Floor(8.35f,21.2f,5.0f,5.1f,-.458f,C(0xd0c8b7,41));
                Box(10.83f,-.05f,21.2f,.22f,.82f,5.3f,ViaductIvory);
                Box(10.83f,.39f,21.2f,.31f,.15f,5.45f,Cream);
                PromenadeBench(8.95f,-.45f,21.2f);
            }
            // Sparse crevice planting at different elevations instead of rows of identical trees.
            Planting(5.32f,8.2f,-.54f,district);
            Palm(-8.22f,27.05f,-2.36f,3.65f,false);
            Crown(20.7f,CliffHeight(3,14)+.7f,14.0f,1.45f,1.10f,1.25f,Leaf,false);
            Crown(28.6f,CliffHeight(4,23.1f)+.55f,23.1f,1.75f,1.13f,1.4f,Leaf,false);
            if(district==11){PromenadeBench(-5.86f,-.273f,17.7f);}
        }
        Color32 StonePathColor()=>C(0xd4cbb8,41);
    }
}
