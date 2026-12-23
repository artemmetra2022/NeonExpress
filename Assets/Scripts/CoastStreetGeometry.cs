using UnityEngine;
namespace NeonExpress {
    // Surface fixtures are baked into the existing district mesh, not instantiated objects.
    // Nothing here has a collider or extends above the clear running envelope.
    public static class CoastStreetGeometry {
        static Color32 C(int rgb,byte t=0)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,t);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Quad(SolarDistrict g,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
            var n=Vector3.Cross(b-a,c-a).normalized;int k=g.pos.Count;
            g.pos.Add(a);g.pos.Add(b);g.pos.Add(c);g.pos.Add(d);for(int i=0;i<4;i++){g.colors.Add(col);g.norm.Add(n);}
            g.indices.Add(k);g.indices.Add(k+1);g.indices.Add(k+2);g.indices.Add(k);g.indices.Add(k+2);g.indices.Add(k+3);
        }
        static void Ground(SolarDistrict g,float x,float y,float z,float w,float l,Color32 col,float skew=0){
            float a=x-w*.5f,b=x+w*.5f,c=z-l*.5f,d=z+l*.5f;
            Quad(g,V(a,y,c-skew),V(a,y,d-skew),V(b,y,d+skew),V(b,y,c+skew),col);
        }
        static void DownFace(SolarDistrict g,float x,float z,float y,float l,float h,int side,Color32 col){
            Vector3 a=V(x,y,z-l*.5f),b=V(x,y+h,z-l*.5f),c=V(x,y+h,z+l*.5f),d=V(x,y,z+l*.5f);
            if(side<0)Quad(g,a,b,c,d,col);else Quad(g,d,c,b,a,col);
        }
        static readonly Color32 Pit=C(0x26373e,43),Steel=C(0x708087,43),Bright=C(0x99a3a0,43),Edge=C(0x53646b,43),
              Rubber=C(0x4a565a),Stone=C(0xb7b9af,41),Bevel=C(0xd0cec1,41),Cover=C(0x69787b,43),Ivory=C(0xc5c5b5,71);
        static void Grate(SolarDistrict g,int s,float z){
            float x=s*3.47f;
            Ground(g,x,.011f,z,.166f,1.35f,Steel);
            Ground(g,x,.013f,z,.124f,1.28f,Pit);
            for(int j=0;j<13;j++){
                float zz=z-.577f+j*.094f;
                Ground(g,x,.015f,zz,.128f,.029f,Edge,.017f);
                Ground(g,x,.016f,zz-.007f,.126f,.008f,Bright,.017f);
            }
            Ground(g,x,.017f,z,.018f,1.28f,Steel);
        }
        static void Lid(SolarDistrict g,int s,float z){
            float x=s*3.016f;
            Ground(g,x,.009f,z,.472f,.922f,Edge);Ground(g,x,.0104f,z,.449f,.897f,Pit);
            Ground(g,x,.0127f,z,.424f,.867f,Cover);
            for(int i=0;i<8;i++){
                for(int j=0;j<2;j++)Ground(g,x+(j-.5f)*.164f,.0141f,z-.334f+i*.096f,.104f,.012f,Steel,j==0?.021f:-.021f);
            }
            for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)Ground(g,x+a*.166f,.016f,z+b*.374f,.035f,.032f,Bright);
            Ground(g,x,.016f,z-.301f,.108f,.026f,Edge);
        }
        public static void Add(SolarDistrict g,int variant){
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<8;i++){
                    float z=.32f+i*4.017f+(variant%3)*.035f;
                    Ground(g,s*3.81f,.172f,z,.53f,.033f,Rubber);
                    DownFace(g,s*3.539f,z,-.064f,.030f,.226f,s,Edge);
                    Ground(g,s*3.574f,.1731f,z+1.91f,.037f,3.756f,Bevel);
                    if((i+variant)%3==0)Ground(g,s*3.78f,.1735f,z+.31f,.135f,.048f,Stone);
                }
                for(int i=0;i<3;i++)Grate(g,s,3.23f+i*10.1f+(s<0?.55f:0));
                if((variant+(s>0?1:0))%3!=1)Lid(g,s,8.35f+(variant%3)*5.05f);
                // Mild visual rhythm outside the track, not a row of danger signs.
                if(variant%3==0){
                    float z=26.23f;
                    DownFace(g,s*3.537f,z,-.002f,.72f,.123f,s,Edge);
                    DownFace(g,s*3.536f,z,.013f,.43f,.030f,s,Ivory);
                }
            }
            if(variant%3!=1){
                float j=11.6f+variant%4*2.85f;
                for(int lane=-1;lane<=1;lane++){
                    Ground(g,lane*2.25f,.0057f,j,2.13f,.028f,Rubber,.015f);
                    Ground(g,lane*2.25f,.0062f,j+.029f,2.13f,.014f,C(0x87908d,44),.015f);
                }
            }
        }
    }
}

