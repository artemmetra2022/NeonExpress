using UnityEngine;
namespace NeonExpress {
    // Architectural storytelling at the actual running-camera height. Entirely static
    // authored solids: one existing mesh/material; no gameplay objects or CPU updates.
    public sealed partial class DistrictGeometry {
        public readonly System.Collections.Generic.List<StreetMotion.Mark> motions=new System.Collections.Generic.List<StreetMotion.Mark>();
        static readonly Color32 MarketBronze=C(0x756052), MarketTerracotta=C(0x916457),
            MarketTeal=C(0x38666b), MarketIvory=L(0xffdfae), MarketGlass=C(0x263e42,32),
            MarketCanvas=C(0x4a536b), MarketApron=C(0x586365);
        void MarketWindow(float x,float y,float z,float width,float height,int style){
            // Actual thickness surrounds the deeply recessed glowing glazing.
            Box(x,y,z,.18f,height+.21f,width+.21f,MarketBronze);
            Side(1,x-.102f,y,z,width,height,MarketGlass);
            for(int j=0;j<3;j++){
                float zz=z+(j-1)*width/3;
                Side(1,x-.113f,y+.08f,zz,width*.27f,height*.70f,C(style==1?0x8d7057:0x507d7d,32));
                Side(1,x-.119f,y+height*.39f,zz,width*.24f,.048f,MarketIvory);
            }
            for(int j=0;j<4;j++)Box(x-.13f,y,z-width*.5f+j*width/3,.07f,height,.048f,Steel);
            Box(x-.16f,y-height*.50f,z,.30f,.065f,width+.15f,MarketBronze);
        }
        // A little paper lantern with a warm centre and red cuffs, not a Unity point light.
        // Six facets are sufficient at the actual running distance, using the existing district draw.
        void MarketLantern(float x,float y,float z){
            var warm=L(0xffcb86);var rose=L(0xe89270);
            Beam(V(x,y+.22f,z),V(x,y+.54f,z),.023f,MarketBronze);
            for(int j=0;j<6;j++){
                float a=j*Mathf.PI/3,b=(j+1)*Mathf.PI/3;
                Vector3 p=V(Mathf.Cos(a),0,Mathf.Sin(a)),q=V(Mathf.Cos(b),0,Mathf.Sin(b));
                Vector3 lo=V(x,y-.23f,z),mid=V(x,y,z),hi=V(x,y+.21f,z);
                Quad(lo+p*.105f,mid+p*.197f,mid+q*.197f,lo+q*.105f,rose,warm,warm,rose);
                Quad(mid+p*.197f,hi+p*.096f,hi+q*.096f,mid+q*.197f,warm,rose,rose,warm);
            }
            Box(x,y+.225f,z,.18f,.035f,.15f,MarketBronze);
            Box(x,y-.246f,z,.19f,.032f,.15f,MarketBronze);
        }
        void CoveredMarket(float z,int style){
            float face=8.75f+(style%2)*.34f;
            Color32 shell=style%2==0?MarketTeal:MarketTerracotta;
            float roof=3.63f+(style%3)*.52f;
            // Stepped market hall with working-height recessed storefront, separate upper
            // glazing and projecting roof return, contrasting with tall repeated glass towers.
            Box(face+1.57f,roof*.5f-.09f,z,3.10f,roof+.05f,7.36f,shell);
            if(style%2==0)Box(face+1.75f,roof+.45f,z,2.50f,.88f,5.50f,MarketBronze);
            Box(face+1.57f,roof+.035f,z,3.35f,.17f,7.60f,Steel);
            for(int j=0;j<3;j++)MarketWindow(face-.08f,roof-.57f,z+(j-1)*1.80f,1.42f,.68f,j+style);
            // Baked contact occlusion grounds the arcade to its existing plaza floor.
            Ground(face-.76f,z,1.52f,7.20f,-.031f,C(0x282c3a));
            // Ground floor: goods, counters, actual door bay, and narrow transom.
            for(int j=0;j<2;j++){
                float zz=z+(j-.5f)*3.16f;
                MarketWindow(face-.08f,1.50f,zz,2.62f,1.94f,j+style);
                Box(face-.38f,.46f,zz,.58f,.91f,2.22f,MarketBronze);
                Box(face-.43f,.95f,zz,.72f,.13f,2.36f,MarketApron);
                for(int k=0;k<4;k++){
                    Box(face-.46f,1.10f,zz+(k-1.5f)*.49f,.31f,.18f,.31f,k%2==0?MarketTerracotta:MarketTeal);
                    Box(face-.46f,1.22f,zz+(k-1.5f)*.49f,.24f,.06f,.23f,k%2==0?MarketIvory:MarketBronze);
                }
            }
            Box(face-.18f,1.09f,z,.16f,2.10f,.52f,Ink);
            Side(1,face-.267f,1.29f,z,.38f,1.54f,MarketGlass);
            Box(face-.31f,.96f,z+.14f,.065f,.12f,.056f,MarketIvory);
            // Steel and canvas canopy; angled bays, scalloped valance and warm practical lamps.
            float lip=face-1.28f,y=2.65f;
            MarketLantern(lip-.36f,2.18f,z-2.67f);
            for(int j=0;j<8;j++){
                float a=z-3.5f+j*.875f,b=a+.875f;
                Color32 col=j%2==0?MarketCanvas:shell;
                Vector3 p=V(face,y+.42f,a),q=V(face,y+.42f,b),r=V(lip,y,b),s=V(lip,y,a);
                Quad(p,q,r,s,col);Quad(s,r,q,p,col);
                Side(1,lip-.013f,y-.11f,(a+b)*.5f,.87f,.21f,col);
                if(j%2==0)Beam(V(face,y+.45f,a),V(lip,y-.02f,a),.055f,MarketBronze);
            }
            for(int j=-1;j<=1;j++){
                float zz=z+j*3.32f;
                Box(lip,.99f,zz,.075f,2.64f,.075f,Steel);
                Box((lip+face)*.5f,2.79f,zz,.48f,.075f,.22f,MarketIvory);
            }
            Box(face-.06f,3.12f,z,.14f,.33f,3.16f,MarketBronze);
            Side(1,face-.14f,3.12f,z,2.82f,.105f,MarketIvory);
            // One distinct emblem on the sign instead of three identical light blocks.
            Side(1,face-.147f,3.12f,z,.28f,.22f,MarketIvory);
        }
        void NightMarketStreet(){
            // The plaza's right side gives way to a lower covered shopping arcade. The
            // left blades/skyrail and centre landmarks remain untouched and readable.
            CoveredMarket(5.2f,district);CoveredMarket(26.65f,district+2);
            // The same old sidewalk footprint, now with a single low planter/bookcase
            // and a different two-person waiting vignette on alternating tiles.
            float z=18.6f;
            Box(5.93f,.155f,z,.96f,.38f,1.47f,MarketTeal);
            Box(5.93f,.385f,z,.92f,.075f,1.42f,C(0x536d61));
            Color32 pavement=C(0x353048),darkPavement=C(0x222033);
            // Triangular gradient contact shadow remains inside pavement at -0.035m.
            StreetStoryGeometry.Shadow(pos,norm,colors,indices,5.93f,-.033f,z,.70f,.88f,pavement,darkPavement,6);
            float actorZ=11.2f+(district%2)*2.1f;
            StreetStoryGeometry.Pose primary=district%2==0?StreetStoryGeometry.Pose.Wave:StreetStoryGeometry.Pose.Read;
            StreetStoryGeometry.Pose secondary=district%2==0?StreetStoryGeometry.Pose.Talk:StreetStoryGeometry.Pose.Carry;
            StreetStoryGeometry.Actor(pos,norm,colors,indices,V(7.10f,-.035f,actorZ),24f+(district%2)*40,district,primary,false,false,motions);
            StreetStoryGeometry.Actor(pos,norm,colors,indices,V(7.68f,-.035f,actorZ+.80f),195f,district+1,secondary,false,false,motions);
            StreetStoryGeometry.Shadow(pos,norm,colors,indices,7.10f,-.032f,actorZ,.38f,.46f,pavement,darkPavement,6);
            StreetStoryGeometry.Shadow(pos,norm,colors,indices,7.68f,-.032f,actorZ+.8f,.42f,.51f,pavement,darkPavement,6);

        }
    }
    public sealed partial class SolarDistrict {
        public readonly System.Collections.Generic.List<StreetMotion.Mark> motions=new System.Collections.Generic.List<StreetMotion.Mark>();
        static readonly Color32 CafeOchre=C(0xb97e50,40),CafeTerracotta=C(0xb36a52,40),CafeTurquoise=C(0x44877c,43),
            CafeCanvas=C(0xefcb87,40),CafeShadow=C(0x57646b,43),CafeWood=C(0xb88358,42),CafeGlass=C(0x577a81,32),
            CafePlaster=C(0xedd8b6,40),CafeWine=C(0x875a50,43),CafeCeramic=C(0xf4deaa,40);
        void CafeTop(float x,float y,float z,float r,Color32 col){
            Cylinder(V(x,y-.07f,z),V(x,y,z),r,r,detailed?12:8,col);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                Face(V(x,y,z),V(x+r*Mathf.Cos(b),y,z+r*Mathf.Sin(b)),V(x+r*Mathf.Cos(a),y,z+r*Mathf.Sin(a)),col);
            }
        }
        void CafeFurniture(float x,float y,float z,int style){
            // Baked diffuse contact silhouette immediately below each foot/pedestal.
            StreetStoryGeometry.Shadow(pos,norm,colors,indices,x+.19f,y+.0052f,z-.13f,.64f,1.11f,C(0xd5ccba,41),C(0x938e82,41),detailed?12:8);
            // Bistro pedestal, ceramic plate, cups and two actual bentwood-style chairs.
            Cylinder(V(x,y,z),V(x,y+.76f,z),.075f,.04f,8,Slate);
            CafeTop(x,y+.75f,z,.34f,CafeWood);
            CafeTop(x+.13f,y+.78f,z+.08f,.095f,CafeCeramic);
            Cylinder(V(x+.10f,y+.78f,z-.12f),V(x+.10f,y+.88f,z-.12f),.048f,.061f,8,CafeCeramic);
            for(int sign=-1;sign<=1;sign+=2){
                float zz=z+sign*.65f;
                CafeTop(x,y+.44f,zz,.215f,style%2==0?CafeTurquoise:CafeWine);
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                    Cylinder(V(x+a*.13f,y,zz+b*.13f),V(x+a*.14f,y+.44f,zz+b*.14f),.021f,.020f,4,CafeWood);
                for(int a=-1;a<=1;a+=2)Cylinder(V(x+a*.14f,y+.43f,zz+sign*.12f),V(x+a*.14f,y+.86f,zz+sign*.16f),.026f,.022f,6,CafeWood);
                Box(x,y+.76f,zz+sign*.16f,.31f,.19f,.065f,CafeWood);
            }
        }
        void CafeArcade(float x,float z,int style){
            const float floor=-.54f;
            Color32 shell=style%2==0?CafeOchre:CafePlaster,shutter=style%2==0?CafeTurquoise:CafeTerracotta;
            StreetStoryGeometry.Shadow(pos,norm,colors,indices,x-.95f,floor+.0052f,z-.05f,1.28f,2.42f,C(0xd5ccba,41),C(0x8d8980,41),detailed?12:8);
            // Narrow, coastal stucco building on a real sidewalk foundation; striped awning and
            // recessed door/window shapes backed by panes, not a featureless wall block.
            Box(x+1.1f,1.00f,z,2.18f,3.08f,4.42f,shell);
            Box(x+1.27f,2.65f,z,1.86f,.36f,4.02f,CafeTerracotta);
            Box(x+1.10f,2.53f,z,2.30f,.12f,4.59f,CafePlaster);
            for(int j=-1;j<=1;j++){
                float zz=z+j*1.41f;
                Box(x-.035f,.46f,zz,.12f,1.98f,1.10f,CafeShadow);
                Inward(x-.102f,.45f,zz,.86f,1.73f,CafeGlass);
                for(int k=0;k<8;k++){
                    float a=k*Mathf.PI/8,b=(k+1f)*Mathf.PI/8;
                    Vector3 p=V(x-.12f,1.34f+.40f*Mathf.Sin(a),zz+.48f*Mathf.Cos(a)),q=V(x-.12f,1.34f+.40f*Mathf.Sin(b),zz+.48f*Mathf.Cos(b));
                    Cylinder(p,q,.055f,.055f,5,CafeCeramic);
                }
                Box(x-.14f,.45f,zz-.48f,.075f,1.75f,.15f,shutter);
                Box(x-.14f,.45f,zz+.48f,.075f,1.75f,.15f,shutter);
                Box(x-.15f,.70f,zz,.05f,.04f,.78f,CafePlaster);
            }
            // Stripe follows real sloping fabric. Both surfaces are rendered; narrow posts stay outside the road.
            for(int k=0;k<9;k++){
                float a=z-2.25f+k*.50f,b=a+.50f;
                Vector3 p=V(x,2.15f,a),q=V(x,2.15f,b),r=V(x-1.62f,1.83f,b),s=V(x-1.62f,1.83f,a);
                Color32 c=k%2==0?CafeCanvas:CafeTerracotta;
                Quad(p,q,r,s,c);Quad(s,r,q,p,c);
                Inward(x-1.625f,1.72f,(a+b)*.5f,.49f,.23f,c);
            }
            for(int j=-1;j<=1;j+=2)Cylinder(V(x-1.58f,floor,z+j*2.15f),V(x-1.58f,1.82f,z+j*2.15f),.055f,.043f,8,CafeTurquoise);
            CafeFurniture(x-2.23f,floor,z+1.11f,style);
            CafeFurniture(x-2.23f,floor,z-1.11f,style+1);
            // Small tiled menu-board and pots on the open terrace.
            Box(x-2.64f,floor+.49f,z,.08f,.96f,.50f,CafeWood);
            Inward(x-2.685f,floor+.63f,z,.45f,.61f,CafeShadow);
            for(int k=0;k<4;k++)Inward(x-2.69f,floor+.46f+k*.105f,z,.34f,.026f,CafeCeramic);
        }
        void CoastVisitor(float x,float y,float z,int outfit,float yaw,StreetStoryGeometry.Pose pose){
            StreetStoryGeometry.Actor(pos,norm,colors,indices,V(x,y,z),yaw,outfit,pose,true,detailed,motions);
            StreetStoryGeometry.Shadow(pos,norm,colors,indices,x+.20f,y+.0052f,z-.17f,.44f,.56f,C(0xd5ccba,41),C(0x9a9588,41),detailed?10:6);
        }
        void MarinaCafeStreet(){
            CafeArcade(8.57f,3.25f,district);
            // Smaller late-block terrace, clear of the large palms and taller marina club.
            CafeFurniture(6.48f,-.54f,28.75f,district+1);
            // Along the promenade: a greeting between friends and a traveler with
            // luggage. A seated customer is positioned on the pre-existing bentwood chair.
            CoastVisitor(5.34f,-.54f,7.2f,district,60,StreetStoryGeometry.Pose.Wave);
            CoastVisitor(5.95f,-.54f,7.85f,district+1,218,StreetStoryGeometry.Pose.Talk);
            CoastVisitor(5.20f,-.54f,26.8f,district+2,180,StreetStoryGeometry.Pose.Carry);
            CoastVisitor(6.48f,-.54f,29.4f,district,0,StreetStoryGeometry.Pose.Seat);

        }
    }
}
