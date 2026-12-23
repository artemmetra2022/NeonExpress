using UnityEngine;
namespace NeonExpress {
 public sealed partial class ExpandedWorld {
    static readonly Color32 Snow=C(0xb9d3e2),SnowShade=C(0x7796af),SnowWhite=C(0xe4f0f8),
      Cold=C(0x557c9c),Pine=C(0x284b50),PineShade=C(0x20385a),Gold=C(0xffc48a,255),
      IceLight=C(0x92d6ef,32),Black=C(0x243b51),Stone=C(0x566879);
    void Drift(float x,float y,float z,float rx,float rz,float h){
        int n=detailed?12:8;Vector3 tip=V(x+.12f,y+h,z-.17f);
        for(int i=0;i<n;i++){
            float a=i*6.283185f/n,b=(i+1)*6.283185f/n;
            Vector3 p=V(x+rx*Mathf.Cos(a),y,z+rz*Mathf.Sin(a)),q=V(x+rx*Mathf.Cos(b),y,z+rz*Mathf.Sin(b));
            Face(p,tip,q,i<n/2?Snow:SnowShade);
        }
    }
    void Fir(float x,float y,float z,float h){
        Tube(V(x,y,z),V(x,y+h*.78f,z),h*.028f,h*.018f,6,C(0x655350));
        int tiers=detailed?6:4,n=detailed?12:8;
        float phase=(x*.71f+z*.37f+district*.91f),lean=.14f*Mathf.Sin(phase);
        for(int k=0;k<tiers;k++){
            float t=k/(float)tiers,root=y+h*(.12f+.69f*t),radius=h*(.265f-.21f*t)*(1+.11f*Mathf.Sin(phase+k*2.7f));
            float peak=Mathf.Min(y+h,root+h*(.28f-.06f*t));
            Vector3 top=V(x+lean*t,peak,z+.10f*t*Mathf.Sin(phase));
            float rotation=phase+k*1.63f;
            for(int j=0;j<n;j++){
                int next=(j+1)%n;float a=rotation+j*6.283185f/n,b=rotation+next*6.283185f/n;
                float r0=radius*(.80f+.21f*Mathf.Sin(phase+j*2.17f+k*1.13f)),r1=radius*(.80f+.21f*Mathf.Sin(phase+next*2.17f+k*1.13f));
                Vector3 p=V(x+r0*Mathf.Cos(a),root+.030f*h*Mathf.Sin(phase+j*1.87f+k),z+r0*Mathf.Sin(a));
                Vector3 q=V(x+r1*Mathf.Cos(b),root+.030f*h*Mathf.Sin(phase+next*1.87f+k),z+r1*Mathf.Sin(b));
                Color32 shade=(j+k)%3==0?PineShade:(j+k)%3==1?C(0x355d59):Pine;
                Face(p,top,q,shade);
                // Irregular snow patches gather only on select upward faces, never a full cone ring.
                if(Mathf.Sin(phase+j*1.9f+k*.72f)>.05f || (k==tiers-1&&j%3!=0)){
                    Vector3 pp=Vector3.Lerp(p,top,.09f+.07f*Mathf.Sin(j+k))+V(0,.041f,0),qq=Vector3.Lerp(q,top,.14f+.08f*Mathf.Cos(j+k))+V(0,.041f,0);
                    Vector3 tt=Vector3.Lerp((p+q)*.5f,top,.66f)+V(0,.044f,0);
                    Face(pp,tt,qq,(j+k)%4==0?SnowWhite:Snow);
                }
                // Pointed secondary branch tips break the uniform triangular envelope.
                if(j%2==0&&k<tiers-1){
                    Vector3 mid=(p+q)*.5f,tip=mid+V(Mathf.Cos((a+b)*.5f)*radius*.27f,-h*.038f,Mathf.Sin((a+b)*.5f)*radius*.27f);
                    Face(p,top,tip,shade);Face(tip,top,q,Pine);
                }
            }
        }
    }
    void Gable(float x,float z,float w,float l,float bottom,float h,Color32 wall){
        float lo=x-w*.5f,hi=x+w*.5f,a=z-l*.5f,b=z+l*.5f;
        Face(V(lo,bottom,a),V(x,bottom+h,a),V(hi,bottom,a),wall);
        Face(V(lo,bottom,b),V(hi,bottom,b),V(x,bottom+h,b),wall);
        Quad(V(lo,bottom,a),V(lo,bottom,b),V(x,bottom+h,b),V(x,bottom+h,a),Snow);
        Quad(V(x,bottom+h,a),V(x,bottom+h,b),V(hi,bottom,b),V(hi,bottom,a),SnowWhite);
        Box(lo,bottom-.04f,z,.18f,.15f,l+.16f,SnowShade);Box(hi,bottom-.04f,z,.18f,.15f,l+.16f,SnowShade);
        for(int j=0;j<(detailed?12:7);j++){
            float zz=z-l*.46f+j*l*.92f/(detailed?11:6);
            Box(lo,bottom-.18f,zz,.07f,.23f+(j%3)*.10f,.075f,SnowWhite);
        }
    }
    void SnowHouse(int s,float x,float z,float w,float l,float h,int phase){
        float b=-.50f,top=b+h;float face=x-s*w*.5f;
        Color32 wall=C(phase%2==0?0x705d65:0x546577);
        Box(x,b+h*.5f,z,w,h,l,wall);Box(x,b+.20f,z,w+.14f,.40f,l+.12f,Stone);
        if(phase%5==1){
            // Mansard / flat-roof wing: contrasting silhouette, stepped cornice and parapet.
            Box(x,top+.11f,z,w+.40f,.22f,l+.44f,Stone);
            Box(x,top+.27f,z,w+.27f,.10f,l+.31f,SnowWhite);
            Box(x,top+.66f,z,w*.63f,.78f,l*.70f,Cold);
            Box(x,top+1.10f,z,w*.73f,.13f,l*.80f,Snow);
        }else Gable(x,z,w+.38f,l+.50f,top,1.25f+(phase%4)*.50f,wall);
        Box(x+s*.95f,top+1.35f,z-.9f,.62f,2.1f,.72f,C(0x654e50));Box(x+s*.95f,top+2.42f,z-.9f,.79f,.13f,.89f,Snow);
        int floors=Mathf.Max(1,(int)(h/2.5f));
        for(int f=0;f<floors;f++){
            float yy=b+1.50f+f*2.35f;
            for(int j=0;j<4;j++){
                float zz=z-l*.37f+j*l*.245f;
                Side(s,face-s*.012f,yy,zz,1.19f,1.56f,Black);
                Side(s,face-s*.024f,yy,zz,1.00f,1.32f,C((j+f+phase)%4==0?0x567b91:0xa27b59,32));
                Box(face-s*.04f,yy,zz,.04f,1.4f,.055f,Stone);
                Box(face-s*.04f,yy-.68f,zz,.26f,.13f,1.26f,Snow);
                if((j+f)%3!=0)Side(s,face-s*.032f,yy+.56f,zz,.84f,.063f,Gold);
            }
            Box(x,yy+.94f,z,w+.13f,.10f,l+.10f,Stone);
        }
        Front(x,b+1.2f,z-l*.5f-.01f,w*.40f,2.20f,Black);
        Front(x,b+1.42f,z-l*.5f-.018f,w*.28f,1.64f,C(0x937759,32));
    }
    void WinterPlatformLamp(int s,float z){
        float x=s*5.30f;
        Box(x,1.95f,z,.14f,4.90f,.14f,Black);
        Box(x,4.24f,z,.55f,.42f,.55f,Gold);
        Box(x,4.48f,z,.74f,.11f,.74f,SnowWhite);
        Box(x,4.04f,z,.70f,.11f,.70f,Black);
        Drift(x,-.51f,z,.55f,.68f,.24f);
    }
    void WinterStation(){
        for(int s=-1;s<=1;s+=2){
            // Short stone bays follow the curved ribbon without clipping glazing into walls.
            for(int bay=0;bay<3;bay++){
                float zz=5.30f+bay*10.60f;
                if((district==2&&s<0&&bay==1)||(district==3&&s>0&&bay==0)){
                    // Open public gazebo rather than a fourth repeated station block.
                    for(int e=-1;e<=1;e+=2)for(int f=-1;f<=1;f+=2)Box(s*9.0f+e*1.43f,1.20f,zz+f*2.25f,.19f,3.4f,.19f,Stone);
                    Gable(s*9.0f,zz,3.54f,5.28f,2.95f,1.30f,Cold);
                    Box(s*9.0f,-.27f,zz,3.2f,.45f,4.85f,Stone);
                    Box(s*9.0f,2.79f,zz,.42f,.16f,.48f,Gold);
                    continue;
                }
                float level=district==0?6.65f:district==1?4.8f:district==2?5.3f:4.15f;
                SnowHouse(s,s*(10.15f+(bay%2)*.38f),zz,6.1f,9.78f,level+(bay%2)*.65f,district+bay+(s<0?2:0));
                Box(s*6.92f,3.83f,zz,.28f,.47f,3.30f,Black);
                Side(s,s*6.77f,3.84f,zz,3.08f,.30f,C(0x779aac,32));
                Side(s,s*6.76f,3.84f,zz,2.38f,.072f,Gold);
                // Slatted timber bench and snow-cleared service path by the station.
                Box(s*5.96f,.03f,zz, .68f,.18f,2.0f,C(0x735b52));
                Box(s*6.23f,.32f,zz,.10f,.42f,2.0f,C(0x735b52));
                for(int e=-1;e<=1;e+=2)Box(s*5.96f,-.27f,zz+e*.72f,.09f,.48f,.09f,Black);
            }
            // Open steel arcade, facing route; snow above roof, warm lantern beneath.
            for(int j=0;j<5;j++){
                float z=2.5f+j*6.6f;
                Box(s*5.8f,1.98f,z,.21f,4.8f,.21f,Black);
                Beam(V(s*5.8f,3.8f,z),V(s*6.8f,4.89f,z),.13f,Stone);
                Box(s*6.7f,4.43f,z,.50f,.14f,.45f,Gold);
                Box(s*5.8f,.05f,z,1.03f,.25f,.76f,Snow);
            }
            for(int j=0;j<4;j++){
                Box(s*6.75f,4.83f,4+8*j,2.45f,.23f,8,Cold);
                Box(s*6.75f,4.99f,4+8*j,2.60f,.10f,8,Snow);
            }
        }
        // Tall station clock tower anchored to platform, steep spire, readable clock face from running camera.
        if(district==0){
            float x=8.9f,z=24.2f;
            Box(x,6.2f,z,3.6f,12.4f,3.6f,C(0x6e6271));
            Box(x,12.5f,z,4.0f,.20f,4.0f,SnowWhite);
            Tube(V(x,12.6f,z),V(x,16.3f,z),2.3f,.03f,8,Cold);
            Tube(V(x,12.69f,z),V(x,16.36f,z),2.0f,.03f,8,Snow);
            for(int j=0;j<16;j++){
                float a=j*6.283185f/16,b=(j+1)*6.283185f/16;
                Face(V(x,10.8f,z-1.812f),V(x+.86f*Mathf.Cos(b),10.8f+.86f*Mathf.Sin(b),z-1.812f),V(x+.86f*Mathf.Cos(a),10.8f+.86f*Mathf.Sin(a),z-1.812f),Gold);
            }
            Front(x,11.02f,z-1.827f,.067f,.51f,Black);Front(x+.19f,10.80f,z-1.827f,.39f,.075f,Black);
        }
    }
    void WinterCanal(){
        // Exposed continuous frozen river to west; polygon frost striations remain flat.
        Floor(-23,-2.61f,16,36,32,C(0x547b9c,32));
        for(int i=0;i<20;i++){
            float z=.7f+i*1.52f,x=-11.0f-(i%6)*3.2f;
            Vector3 a=V(x,-2.603f,z),b=V(x-2.1f,-2.603f,z+.50f),c=V(x-.6f,-2.603f,z+.16f);
            Face(a,b,c,IceLight);
            Floor(x-1.65f,-2.600f,z+.45f,.049f,1.2f,SnowShade);
        }
        for(int j=0;j<4;j++){
            float z=4+j*8;
            if(district!=6||j%2==0)SnowHouse(1,11.0f,z,6.1f,7.56f,3.9f+(j%2)*1.5f+(district==5?1.1f:0),district+j);
            else {Fir(10.3f,-.5f,z,4.9f);Drift(8.7f,-.5f,z,.9f,1.6f,.52f);}
            Fir(-7.45f,-.5f,z+1.25f,3.9f+(j%2)*.7f);
            Drift(-5.4f,-.5f,z,1.0f,1.65f,.43f);
        }
        if(district==4){
            // Snow covered lattice bridge towers sit out of the three lane deck.
            for(int s=-1;s<=1;s+=2)Box(s*5.4f,3.10f,24,.60f,7.15f,.76f,Stone);
            Box(0,6.55f,24,11.4f,.25f,.90f,Cold);Box(0,6.72f,24,11.4f,.095f,.95f,Snow);
            for(int i=0;i<8;i++){
                float x=-5.4f+i*1.35f;
                Beam(V(x,6.7f,24),V(x+1.35f,8.05f,24),.09f,Stone);
                Beam(V(x,8.05f,24),V(x+1.35f,6.7f,24),.09f,Stone);
            }
            Box(0,8.1f,24,11.4f,.15f,.35f,Stone);
        }
    }
    void WinterForest(){
        for(int s=-1;s<=1;s+=2){
            Floor(s*28,-1.7f,16,38,32,SnowShade);
            for(int row=0;row<3;row++)for(int j=0;j<(detailed?5:4);j++){
                float x=s*(6.6f+row*5.4f+R(-.25f,.70f)),z=2.5f+j*(detailed?6.6f:8.4f);
                Fir(x,Mathf.Abs(x)<(s<0?9.22f:13.72f)?-.50f:-1.70f,z,R(3.9f,7.2f));
                if(row==0)Drift(x,-.50f,z,.95f,1.1f,.45f);
            }
            if((district==8&&s>0)||(district==10&&s<0))SnowHouse(s,s*14.3f,18.3f,5.4f,11.4f,3.2f,district+s);
            else if(district==9&&s>0){
                Box(s*8.15f,.31f,16,2.65f,1.62f,4.45f,Stone);Gable(s*8.15f,16,2.94f,4.85f,1.12f,1.15f,Cold);
                Side(s,s*6.813f,.48f,16,2.06f,.79f,C(0xa27b59,32));
            }
        }
    }
    void Winter(){
        Platform(-1,4.8f,-.50f,Snow);Platform(1,9.3f,-.50f,Snow);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++)Drift(s*4.92f,-.5f,3.2f+j*8,.44f,2.2f,.25f+(j%2)*.14f);
            if(district<8){
                // One sculpted lantern per side, the simpler platform lamp at the other bay.
                HeritageLamp(s,10.4f);WinterPlatformLamp(s,27.3f);
            }else {WinterPlatformLamp(s,10.4f);WinterPlatformLamp(s,27.3f);}
        }
        if(district<4)WinterStation();else if(district<8)WinterCanal();else WinterForest();
    }
 }
}
