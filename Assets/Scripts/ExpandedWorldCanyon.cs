using UnityEngine;
namespace NeonExpress {
 public sealed partial class ExpandedWorld {
    static readonly Color32 CanyonSand=C(0xd5b18a,41),CanyonGold=C(0xce9b64,41),
      CanyonRed=C(0xb8754f,41),CanyonPale=C(0xe4c6a0,41),CanyonDark=C(0x865844,41),
      CanyonSteel=C(0x657879,43),DryGreen=C(0x76845b,54),DryBrown=C(0x997d54,42);
    void Cliff(bool right){
        int s=right?1:-1;float[] x={7.8f,10.4f,14.4f,19.1f,25.8f,35.5f,48f};
        int n=detailed?12:8;Vector3[,] grid=new Vector3[x.Length,n+1];
        for(int i=0;i<x.Length;i++)for(int j=0;j<=n;j++){
            float z=32f*j/n;
            float y=CanyonRidgeHeight(district,i,z,s);
            grid[i,j]=V(s*x[i],y,z);
        }
        for(int i=0;i<x.Length-1;i++)for(int j=0;j<n;j++){
            Vector3 a=grid[i,j],b=grid[i,j+1],c=grid[i+1,j+1],d=grid[i+1,j];
            Color32 col=i%3==0?CanyonSand:i%3==1?CanyonRed:CanyonGold;
            if(right){Face(a,b,c,col);Face(a,c,d,col);}
            else{Face(a,c,b,col);Face(a,d,c,col);}
        }
    }
    void Mesa(float x,float z,float bottom,float h,float rx,float rz){
        int n=detailed?12:8;float[] yy={0,.18f,.31f,.48f,.65f,.73f,.92f,1},ww={1.1f,1f,.88f,.95f,.72f,.66f,.57f,.44f};
        Vector3[,] p=new Vector3[yy.Length,n];
        for(int k=0;k<yy.Length;k++)for(int j=0;j<n;j++){
            float a=j*Mathf.PI*2/n,irr=1+.09f*Mathf.Sin(j*2.7f+district);
            p[k,j]=V(x+rx*ww[k]*irr*Mathf.Cos(a)+k*.13f,bottom+yy[k]*h+Mathf.Sin(j*1.6f)*.16f,z+rz*ww[k]*irr*Mathf.Sin(a));
        }
        for(int k=0;k<yy.Length-1;k++)for(int j=0;j<n;j++){
            int b=(j+1)%n;Color32 c=k%3==0?CanyonRed:k%3==1?CanyonPale:CanyonGold;
            Face(p[k,j],p[k+1,j],p[k+1,b],c);Face(p[k,j],p[k+1,b],p[k,b],c);
        }
        for(int j=0;j<n;j++)Face(V(x+7*.13f,bottom+h+.11f,z),p[yy.Length-1,(j+1)%n],p[yy.Length-1,j],CanyonPale);
    }
    void Yucca(float x,float y,float z,float h){
        Tube(V(x,y,z),V(x,y+h*.54f,z),h*.08f,h*.035f,6,DryBrown);
        int n=detailed?11:7;
        for(int i=0;i<n;i++){
            float a=i*6.283185f/n;Vector3 p=V(x,y+h*.54f,z),q=p+V(Mathf.Cos(a)*h*.49f,h*.28f+(i%2)*h*.22f,Mathf.Sin(a)*h*.49f);
            Vector3 side=V(-Mathf.Sin(a)*h*.11f,0,Mathf.Cos(a)*h*.11f);
            Face(p,p+(q-p)*.51f+side,q,DryGreen);Face(p,q,p+(q-p)*.51f-side,C(0x939560,54));
            Face(p,q,p+(q-p)*.51f+side,DryGreen);Face(p,p+(q-p)*.51f-side,q,DryGreen);
        }
    }
    void DryRail(float x){
        Floor(x,-.45f,16,3.8f,32,CanyonDark);
        for(int i=0;i<32;i++)Box(x,-.36f,.5f+i,2.38f,.17f,.22f,DryBrown);
        foreach(int s in new[]{-1,1}){
            Box(x+s*.80f,-.21f,16,.10f,.13f,32,CanyonSteel);
            Box(x+s*.80f,-.132f,16,.15f,.033f,32,C(0x9caba8,43));
        }
    }
    void RailCar(float x,float z,bool engine,int col){
        Color32 body=C(col,40),trim=C(0xdbc294,40),win=C(0x41616e,32);
        Box(x,.43f,z,2.52f,.35f,8.35f,CanyonSteel);
        Box(x,1.76f,z,2.63f,2.38f,8.0f,body);
        Box(x,3.02f,z,2.50f,.29f,7.88f,trim);
        Box(x,3.20f,z,2.16f,.10f,7.65f,CanyonSteel);
        for(int s=-1;s<=1;s+=2){
            float xx=x+s*1.33f;
            for(int j=0;j<5;j++){
                float zz=z-3.05f+j*1.52f;
                Side(-s,xx,2.25f,zz,1.20f,.75f,win);
                Side(-s,xx+s*.003f,2.57f,zz,1.12f,.075f,C(0xa6c2c2,32));
                Box(x+s*1.26f,1.3f,zz,.10f,.13f,1.26f,trim);
            }
            for(int k=0;k<4;k++){
                float zz=z+(k<2?-2.65f:2.65f)+(k%2==0?-.64f:.64f);
                Tube(V(x+s*1.10f,.18f,zz),V(x+s*.83f,.18f,zz),.32f,.32f,10,C(0x454947,43));
            }
        }
        Front(x,2.24f,z-4.01f,engine?2.16f:1.04f,.79f,win);
        Box(x,.69f,z-4.14f,2.5f,.12f,.16f,C(0xe7d2a7,43));
        if(engine){
            // Recognizable cab glazing, pilot, buffer beam and grille, with a different roof profile.
            Box(x,2.99f,z-2.67f,2.76f,.38f,2.31f,CanyonSteel);
            Box(x,2.99f,z+.73f,1.73f,.23f,3.23f,C(0x86664f,43));
            Box(x,.38f,z-4.25f,2.69f,.29f,.42f,C(0x9b563d,43));
            for(int side=-1;side<=1;side+=2){
                Side(-side,x+side*1.319f,1.52f,z+1.50f,2.15f,.60f,C(0x605a50,43));
                for(int k=0;k<8;k++)Box(x+side*1.34f,1.52f,z+.58f+k*.25f,.055f,.57f,.06f,C(0xae8b61,43));
            }
            Front(x-.87f,1.24f,z-4.019f,.27f,.24f,C(0xffe6a4,255));
            Front(x+.87f,1.24f,z-4.019f,.27f,.24f,C(0xffe6a4,255));
        }
    }
    void CanyonTrain(){
        DryRail(7.85f);
        if(district==0){ExternalRailCar(7.85f,5.0f,0);ExternalRailCar(7.85f,14.0f,2);ExternalRailCar(7.85f,23.0f,3);}
        else if(district==1){ExternalRailCar(7.85f,5.0f,1);ExternalRailCar(7.85f,14.0f,3);ExternalRailCar(7.85f,23.0f,2);}
        else if(district==2){ExternalRailCar(7.85f,5.0f,1);ExternalRailCar(7.85f,14.0f,2);}
        else {Box(8.5f,.62f,11,2.9f,2.22f,5.2f,CanyonPale);Box(8.5f,1.81f,11,3.22f,.16f,5.40f,CanyonRed);Side(1,7.04f,.78f,11,1.92f,1.42f,CanyonSteel);}
        // Long trackside maintenance canopy with open platform beyond the running envelope.
        for(int j=0;j<4;j++)Box(10.65f,1.9f,4+8*j,.20f,4.7f,.20f,CanyonSteel);
        Box(11.45f,4.1f,16,2.60f,.18f,32,CanyonRed);
        for(int j=0;j<4;j++)Box(10.94f,3.99f,4+8*j,.63f,.055f,.32f,C(0xffe2b6,255));
    }
    void CanyonBridge(){
        // Off-track stone arches supporting the deck over the deep side gorge.
        for(int s=-1;s<=1;s+=2){
            Box(s*6.3f,-1.0f,16,1.15f,.62f,32,CanyonPale);
            for(int j=0;j<4;j++){
                float z=4+j*8;
                Box(s*6.3f,-3.15f,z-3.7f,.95f,5.4f,.68f,CanyonGold);
                for(int k=0;k<16;k++){
                    float a=k*Mathf.PI/16,b=(k+1)*Mathf.PI/16;
                    Vector3 p=V(s*6.3f,-4.8f+3.45f*Mathf.Sin(a),z+3.55f*Mathf.Cos(a));
                    Vector3 q=V(s*6.3f,-4.8f+3.45f*Mathf.Sin(b),z+3.55f*Mathf.Cos(b));
                    Beam(p,q,.32f,k%2==0?CanyonPale:CanyonGold);
                }
            }
        }
        // High crossing iron truss: bottom chord >5.9m from road.
        if(district==4){
            float z=21.4f;
            for(int s=-1;s<=1;s+=2)Box(s*5.7f,3.2f,z,.68f,6.40f,.68f,CanyonGold);
            Box(0,6.05f,z,12.6f,.24f,.62f,CanyonSteel);
            Box(0,7.74f,z,12.6f,.20f,.62f,CanyonSteel);
            for(int k=0;k<9;k++){
                float a=-6.1f+k*1.35f,b=a+1.35f;
                Beam(V(a,6.28f,z),V(b,7.63f,z),.10f,CanyonRed);
                Beam(V(a,7.63f,z),V(b,6.28f,z),.10f,CanyonSteel);
            }
        }
    }
    void CanyonTower(){
        float x=8.65f,z=19.5f;
        for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
            Vector3 a=V(x+sx*1.40f,-.50f,z+sz*1.4f),b=V(x+sx*.93f,6f,z+sz*.93f);
            Beam(a,b,.12f,CanyonSteel);
        }
        for(int j=0;j<3;j++){
            float y=j*1.9f+.20f,h=y+1.9f;
            Beam(V(x-1.22f,y,z-1.18f),V(x+.97f,h,z-1.05f),.08f,CanyonSteel);
            Beam(V(x+1.22f,y,z-1.18f),V(x-.97f,h,z-1.05f),.08f,CanyonSteel);
        }
        Tube(V(x,6,z),V(x,8.4f,z),1.85f,1.85f,16,C(0xad8a60,43));
        Tube(V(x,8.4f,z),V(x,9.3f,z),1.90f,.15f,16,CanyonRed);
        for(int j=0;j<5;j++)Tube(V(x,6.15f+j*.52f,z),V(x,6.20f+j*.52f,z),1.88f,1.88f,16,CanyonSteel);
        for(int j=0;j<9;j++)Box(x-1.3f,j*.56f+.38f,z-1.25f,.40f,.036f,.07f,CanyonSteel);
        Box(x+2.7f,.7f,z,2.4f,2.5f,3.0f,CanyonPale);
        Box(x+2.7f,2.02f,z,2.7f,.18f,3.25f,CanyonRed);
    }
    void CanyonUtility(){
        float x=8.8f;
        switch(district){
        case 9:
            // Twin fuel cylinders, pipework and masonry pump house rather than a second tower.
            for(int j=0;j<2;j++){
                float zz=8.2f+8.6f*j;
                Box(x,-.25f,zz,3.14f,.50f,5.0f,CanyonPale);
                Tube(V(x,1.35f,zz-2.20f),V(x,1.35f,zz+2.20f),1.04f,1.04f,16,C(0xb4a180,43));
                Tube(V(x,1.35f,zz-2.72f),V(x,1.35f,zz-2.19f),.27f,1.04f,16,CanyonSteel);
                Tube(V(x,1.35f,zz+2.20f),V(x,1.35f,zz+2.72f),1.04f,.27f,16,CanyonSteel);
                for(int k=-1;k<=1;k+=2)Box(x,.12f,zz+k*1.21f,1.62f,.35f,.48f,CanyonSteel);
                Tube(V(x,2.35f,zz),V(x,2.75f,zz),.11f,.11f,8,CanyonSteel);
            }
            Box(x,.77f,26,3.2f,2.54f,5.11f,CanyonPale);Box(x,2.11f,26,3.45f,.17f,5.32f,CanyonRed);Side(1,x-1.611f,.66f,26,2.3f,1.7f,CanyonSteel);
            break;
        case 10:
            // Rock inspection stair, handrail and elevated service hut.
            Box(x+2.9f,1.30f,18,4.40f,3.6f,7.3f,CanyonGold);
            for(int i=0;i<10;i++){
                Box(x-.65f,(-.5f+.32f*i)*.5f,8.5f+i*.65f,1.40f,.5f+.32f*i,.67f,CanyonPale);
                if(i%2==0)Box(x-.05f,.28f+i*.32f,8.5f+i*.65f,.075f,.87f,.075f,CanyonSteel);
            }
            Beam(V(x-.05f,.70f,8.5f),V(x-.05f,3.58f,14.35f),.05f,CanyonSteel);
            Box(x+2.9f,4.21f,18,3.65f,2.2f,5.2f,CanyonPale);Box(x+2.9f,5.4f,18,3.98f,.15f,5.6f,CanyonRed);
            Front(x+2.9f,4.33f,15.389f,2.45f,.74f,C(0x597781,32));
            break;
        default:
            // Utility cabinet and overhead cable posts; no obstruction over the running route.
            Box(x,.60f,17,3.8f,2.20f,6.5f,CanyonPale);Box(x,1.80f,17,4.04f,.20f,6.72f,CanyonRed);
            for(int j=0;j<3;j++){
                float zz=4.0f+j*10.0f;Box(x+1.9f,2.50f,zz,.21f,6.0f,.21f,CanyonSteel);
                Box(x+1.9f,5.30f,zz,2.7f,.13f,.19f,CanyonSteel);
                for(int k=-1;k<=1;k++)Box(x+1.9f+k*.92f,5.48f,zz,.10f,.23f,.10f,CanyonRed);
            }
            for(int j=0;j<2;j++)for(int k=-1;k<=1;k++){
                float zz=4+j*10,xx=x+1.9f+k*.92f;
                Beam(V(xx,5.6f,zz),V(xx,5.23f,zz+5),.016f,CanyonSteel);Beam(V(xx,5.23f,zz+5),V(xx,5.6f,zz+10),.016f,CanyonSteel);
            }
            break;
        }
    }
    void Canyon(){
        Platform(-1,2.7f,-.50f,CanyonSand);Platform(1,6.9f,-.50f,CanyonSand);
        Cliff(false);Cliff(true);
        VariedFarRocks();UniqueCanyonSilhouettes();
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++){
                float z=3.0f+j*7.8f,x=s*(5.2f+.31f*(j%2));
                Yucca(x,-.5f,z,.9f+(j%3)*.33f);
                Box(x+s*.66f,-.31f,z+.91f,.64f,.38f,1.1f,CanyonGold);
            }
        }
        if(district<4)CanyonTrain();else if(district<8)CanyonBridge();else if(district==8)CanyonTower();else CanyonUtility();
        MiddleCanyonLandmarks();
    }
 }
}
