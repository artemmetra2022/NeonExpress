using UnityEngine;
namespace NeonExpress {
 public sealed partial class ExpandedWorld {
    // One silhouette per world loop, never a repeated gate every section. All parts
    // are batched into their existing district mesh, beyond the player capsule.
    void SkylineCrossing(){
        if(snow && district==2)WinterFootbridge();
        if(!snow&&district==10)OreGallery();
    }
    void WinterFootbridge(){
        const float z=17.5f,y=6.85f;
        Color32 iron=C(0x46576a),rib=C(0x74828a),snowcap=C(0xc0d2df),amber=C(0xf4c987,240),glass=C(0x566879,32);
        for(int s=-1;s<=1;s+=2){
            float x=s*5.7f;
            Box(x,3.22f,z,.63f,7.22f,2.52f,iron);Box(x,.12f,z,1.08f,1.02f,2.98f,rib);
            Beam(V(x,4.42f,z-.87f),V(s*3.65f,6.52f,z-.87f),.16f,rib);
            Beam(V(x,4.42f,z+.87f),V(s*3.65f,6.52f,z+.87f),.16f,rib);
        }
        Box(0,y,z,14.4f,.42f,2.78f,iron);Box(0,y+1.50f,z,14.2f,2.50f,2.08f,glass);
        Box(0,y+2.88f,z,14.65f,.30f,2.95f,snowcap);
        for(int side=-1;side<=1;side+=2){float zz=z+1.065f*side;
            Box(0,y+.53f,zz,14.13f,.10f,.12f,rib);Box(0,y+2.52f,zz,14.13f,.12f,.12f,rib);
            int bays=7;
            for(int i=0;i<bays;i++){float x=-6.93f+i*2.00f;
              Box(x,y+1.54f,zz,.11f,2.15f,.12f,iron);
              Beam(V(x,y+.61f,zz),V(x+1.76f,y+2.41f,zz),.083f,rib);
              if(detailed)Box(x+.89f,y+2.31f,zz+.066f*side,1.36f,.050f,.045f,amber);
            }
        }
        for(int i=0;i<5;i++)Box(-4.4f+i*2.2f,y-.23f,z,.51f,.058f,.23f,amber);
    }
    void OreGallery(){
        const float z=20f;Color32 dark=C(0x494947),oxide=C(0x9a5842),galv=C(0xb7a48a),lamp=C(0xffcc79,255);
        for(int s=-1;s<=1;s+=2){
            float x=s*6.66f,top=s<0?6.70f:8.60f;
            for(int i=-1;i<=1;i+=2){
                Box(x,top*.49f,z+1.13f*i,.30f,top+1f,.30f,oxide);
                Box(x,.02f,z+1.13f*i,.79f,.76f,.79f,galv);
            }
            Beam(V(x,1.08f,z-1.13f),V(x,top-.69f,z+1.13f),.12f,dark);
            Beam(V(x,1.08f,z+1.13f),V(x,top-.69f,z-1.13f),.12f,dark);
        }
        for(int side=-1;side<=1;side+=2){float zz=z+side*1.03f;
            Beam(V(-7.3f,6.61f,zz),V(7.3f,8.69f,zz),.16f,oxide);
            Beam(V(-7.3f,7.95f,zz),V(7.3f,10.03f,zz),.15f,oxide);
            for(int i=0;i<9;i++){
                float xx=-7.2f+i*1.6f,yy=6.62f+i*.228f;
                Beam(V(xx,yy,zz),V(xx,yy+1.30f,zz),.086f,galv);
                Beam(V(xx,yy+.03f,zz),V(xx+1.6f,yy+1.54f,zz),.08f,dark);
            }
        }
        for(int j=-1;j<=1;j+=2){
          Tube(V(-7.25f,7.20f,z+.41f*j),V(7.25f,9.28f,z+.41f*j),.28f,.28f,detailed?12:6,dark);
          if(detailed)for(int k=0;k<8;k++){float x=-6.5f+k*1.88f,y=7.20f+(x+7.25f)*.143f;
             Tube(V(x,y,z+.41f*j),V(x+.12f,y+.017f,z+.41f*j),.315f,.315f,8,galv);}
        }
        Box(6.65f,8.89f,z,2.05f,2.55f,3.1f,oxide);Front(6.65f,9.21f,z-1.56f,1.56f,.59f,C(0x5b7980,32));
        Box(6.65f,10.21f,z,2.33f,.18f,3.50f,galv);Front(6.65f,8.34f,z-1.56f,.85f,.1f,lamp);
    }
 }
}
