using UnityEngine;
namespace NeonExpress {
 public sealed partial class ExpandedWorld {
    static readonly Color32 OreIron=C(0x514b46,43),OreOchre=C(0xb18a51,43),OreOxide=C(0x985444,43),OreGalv=C(0xb3ada0,43),
      OreSignal=C(0xd0a557,43),OreDark=C(0x514b40,43),CutFace=C(0xb87450,41),CutLight=C(0xe4b28b,41),CutShade=C(0x976247,41);
    // Chapter II, one industrial crossing and a different steep exposed masonry cut.
    // Existing valley terrain and rails remain; all new volumes stay outside the jump envelope.
    public int MiddleLandmarkTriangles{get;private set;}
    public int MiddleLandmarkVertices{get;private set;}
    void MiddleCanyonLandmarks(){int first=pos.Count,tris=indices.Count/3;
      if(district==5)OreTransfer();else if(district==6)SignalCut();
      MiddleLandmarkVertices=pos.Count-first;MiddleLandmarkTriangles=indices.Count/3-tris;
    }
    void OreTransfer(){
      const float z=18.6f;
      // Suspended enclosed processing gallery, riveted panels and roof profile; a distinct
      // broad silhouette, unlike the later narrow open twin-pipe bridge at district 10.
      for(int s=-1;s<=1;s+=2){
        float x=s*7.55f;
        for(int j=-1;j<=1;j+=2){
          Box(x,3.35f,z+j*1.41f,.51f,7.40f,.51f,OreIron);
          Box(x,-.06f,z+j*1.41f,1.10f,.85f,1.10f,CanyonPale);
        }
        Beam(V(x,.72f,z-1.42f),V(x,6.53f,z+1.42f),.10f,OreOxide);
        Beam(V(x,.72f,z+1.42f),V(x,6.53f,z-1.42f),.10f,OreOxide);
        Beam(V(x,4.90f,z-1.42f),V(s*5.45f,6.69f,z-1.42f),.14f,OreIron);
        Beam(V(x,4.90f,z+1.42f),V(s*5.45f,6.69f,z+1.42f),.14f,OreIron);
      }
      Box(0,6.74f,z,16.9f,.36f,3.18f,OreIron);
      Box(0,7.90f,z,16.4f,1.94f,2.85f,OreOchre);
      for(int k=0;k<8;k++){
        float x=-7.20f+k*2.05f;
        Box(x,7.90f,z-1.45f,.085f,1.87f,.11f,OreIron);
        Front(x+.92f,8.19f,z-1.463f,1.42f,.48f,C(0x53656a,32));
        for(int i=0;i<3;i++)Front(x+.35f+i*.55f,7.42f,z-1.467f,.09f,.42f,OreOxide);
        Front(x+.92f,7.02f,z-1.471f,1.51f,.055f,OreSignal);
        Box(x,6.45f,z, .30f,.13f,.61f,C(0xffe6aa,255));
        if(detailed)for(int j=0;j<4;j++)Front(x+.12f+j*.52f,8.68f,z-1.47f,.055f,.055f,OreGalv);
      }
      // Real pitched sheet-metal roof, folded eaves and ridgeline.
      Quad(V(-8.52f,8.88f,z-1.66f),V(-8.52f,9.52f,z),V(8.52f,9.52f,z),V(8.52f,8.88f,z-1.66f),OreOxide);
      Quad(V(-8.52f,9.52f,z),V(-8.52f,8.88f,z+1.66f),V(8.52f,8.88f,z+1.66f),V(8.52f,9.52f,z),OreOxide);
      Box(0,9.55f,z,17.1f,.10f,.17f,OreGalv);
      for(int j=0;j<11;j++){
        float x=-8.0f+j*1.60f;
        Beam(V(x,8.89f,z-1.66f),V(x,9.52f,z),.045f,OreIron);
      }
      // Loaded ore chutes and drive drum on the rail side, not across the path.
      for(int j=0;j<2;j++){
        float x=8.85f+j*2.30f,zz=19.0f+j*.62f;
        Box(x,5.62f,zz,2.02f,2.0f,2.11f,OreGalv);
        Tube(V(x,3.45f,zz),V(x,4.66f,zz),.32f,1.02f,detailed?12:8,OreOxide);
        Tube(V(x,2.91f,zz),V(x,3.46f,zz),.29f,.30f,8,OreDark);
        for(int k=-1;k<=1;k+=2)Box(x+k*.93f,1.61f,zz,.19f,3.85f,.2f,OreIron);
      }
      // Open spoke drive wheel and pulley guard, readable silhouette beyond left shoulder.
      float wx=-7.70f,wy=5.45f,wz=z-2.18f;int spokes=detailed?12:8;
      Tube(V(wx,wy,wz-.20f),V(wx,wy,wz+.25f),.29f,.29f,8,OreGalv);
      for(int j=0;j<spokes;j++){
        float a=j*Mathf.PI*2/spokes,b=(j+1)*Mathf.PI*2/spokes;
        Vector3 p=V(wx+1.60f*Mathf.Cos(a),wy+1.60f*Mathf.Sin(a),wz),q=V(wx+1.60f*Mathf.Cos(b),wy+1.60f*Mathf.Sin(b),wz);
        Beam(p,q,.145f,OreOxide);Beam(V(wx,wy,wz),p,.085f,OreIron);
      }
      Box(wx,2.78f,wz,.85f,3.4f,.74f,OreIron);Box(wx,.85f,wz,2.5f,.56f,2.9f,CanyonPale);
    }
    void SignalCut(){
      // Broken ledges taper to the original ground on both tile ends: a short rock-cut, not
      // the broad regular canyon mesas. Shoulder remains outside the lane at every elevation.
      foreach(int s in new[]{-1,1}){
        int n=detailed?12:8;Vector3[,] grid=new Vector3[5,n+1];
        for(int j=0;j<=n;j++){
          float t=j/(float)n,z=32*t,blend=Mathf.Sin(Mathf.PI*t);float crest=blend*(7.1f+1.35f*Mathf.Sin(t*19.7f+s));
          float x=s*(5.78f+.45f*Mathf.Sin(t*17.2f+s));
          grid[0,j]=V(x,-.50f,z);grid[1,j]=V(x+s*(.33f+.28f*Mathf.Sin(t*21.2f)), -.50f+crest*.31f,z);
          grid[2,j]=V(x+s*1.07f,-.5f+crest*.48f,z);grid[3,j]=V(x+s*1.72f,-.5f+crest*.85f,z);
          grid[4,j]=V(x+s*(3.25f+.53f*Mathf.Sin(t*24f)), -.50f+crest,z);
          // Avoid coincident elevations/endpoints while tapering the cut into existing terrain.
          if(j==0||j==n)for(int k=1;k<5;k++)grid[k,j].y=-.50f+k*.11f;
        }
        for(int k=0;k<4;k++)for(int j=0;j<n;j++){
          Vector3 a=grid[k,j],b=grid[k,j+1],c=grid[k+1,j+1],d=grid[k+1,j];Color32 col=k==0||k==2?CutFace:k==1?CutLight:CutShade;
          if(s>0){Face(a,b,c,col);Face(a,c,d,col);}else{Face(a,c,b,col);Face(a,d,c,col);}
        }
        // Stone retaining course and erosion fragments right at the base.
        for(int j=0;j<5;j++){
          float z=4.2f+j*5.6f;
          Box(s*(5.28f+.14f*(j%2)),-.24f,z,.63f,.50f,1.73f,CutShade);
          Box(s*(5.49f+.18f*(j%2)),.04f,z+.22f,.53f,.21f,1.09f,CutLight);
        }
      }
      const float zz=20.6f;
      // Rusty signal gantry is visibly a skeletal three-lane railway signal bridge.
      // Side supports and maintenance ladder are clear of the character and hazards.
      for(int s=-1;s<=1;s+=2){
        float x=s*5.18f;
        Box(x,2.93f,zz,.42f,6.70f,.57f,OreOxide);Box(x,.12f,zz,.73f,.84f,1.0f,CanyonPale);
        for(int j=0;j<7;j++)Box(x-s*.22f,.72f+j*.72f,zz-.37f,.50f,.049f,.08f,OreGalv);
        Beam(V(x,4.68f,zz),V(s*3.87f,6.19f,zz),.12f,OreOxide);
      }
      Box(0,6.20f,zz,11.0f,.19f,.43f,OreOxide);Box(0,7.07f,zz,11.0f,.15f,.23f,OreIron);
      for(int j=0;j<8;j++){
        float x=-5.3f+j*1.33f;
        Beam(V(x,6.31f,zz),V(x+1.33f,6.99f,zz),.075f,OreOxide);
        Beam(V(x,6.99f,zz),V(x+1.33f,6.31f,zz),.075f,OreIron);
      }
      // Non-functional scenery signals, above the 4.2m clear jump envelope.
      for(int lane=-1;lane<=1;lane++){
        float x=lane*2.25f;
        Box(x,5.70f,zz-.17f,.49f,.95f,.25f,OreDark);
        Front(x,5.89f,zz-.303f,.24f,.24f,C(lane==0?0xc7a46a:0x688887,32));
        Front(x,5.57f,zz-.304f,.24f,.24f,C(lane==0?0x88765d:0x819d8f,32));
        Box(x,6.07f,zz-.19f,.54f,.073f,.32f,OreOxide);
      }
    }
 }
}
