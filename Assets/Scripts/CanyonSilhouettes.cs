using UnityEngine;
namespace NeonExpress {
 public sealed partial class ExpandedWorld {
    // Periodic, chapter-varying far ridge. Shared edge samples are identical at all
    // section boundaries (including 383.999->0) in each profile. The near deck is unchanged.
    public static float CanyonRidgeHeight(int section,int column,float localZ,int side){
        if(column==0)return -2.6f;
        float phase=((section%12+12)%12)*32f+localZ;
        phase-=384f*Mathf.Floor(phase/384f);float t=phase*6.28318530718f/384f;
        float reach=column/6f,asym=side<0?.84f:-.63f;
        float swell=1.6f*Mathf.Sin(t+asym)+2.3f*Mathf.Sin(t*2f-1.11f+asym)+.80f*Mathf.Sin(t*5f+column*.79f+asym);
        float fracture=Mathf.Sin(t*7f+column*1.27f+asym)*.78f;
        // Several stratified benches rise and fall, while the far spine has broad asymmetric peaks.
        float regular=(column/2)*3.1f;
        return -2.60f+regular+reach*(swell+fracture)+(column>=4?reach*3.1f*Mathf.Sin(t*3f+asym):0);
    }
    public static bool UsesSandstoneOutcrop(int id)=>id==0||id==1||id==4||id==5||id==8||id==11;
    static readonly Color32 ArchTop=C(0xd79c6f,41),ArchRed=C(0xb46c49,41),ArchDark=C(0x875540,41),ArchPale=C(0xe4bc94,41),
        NeedleFace=C(0xc18155,41),NeedleCap=C(0xe9bb8a,41),NeedleDark=C(0x815341,41),AquaStone=C(0xceb08a,41),AquaRim=C(0xb58b60,41);
    public int NewSilhouetteTriangles{get;private set;}
    public int NewSilhouetteVertices{get;private set;}
    public static int SilhouetteKind(int id)=>id==2?1:id==7?2:id==9?3:0;
    // Individual irregular erosional towers; taper, tilt and layer heights differ by seed.
    // This primitive is reused at a distance for varied shapes, not a row of identical mesa cylinders.
    void RockNeedle(float x,float z,float bottom,float height,float rx,float rz,int seed,bool narrow){
        int n=detailed?10:7,levels=narrow?7:6;var ring=new Vector3[levels,n];float shift=Mathf.Sin(seed*2.7f)*rx*.42f;
        for(int k=0;k<levels;k++){
            float t=k/(float)(levels-1),width=narrow?Mathf.Lerp(1.0f,.19f,t):Mathf.Lerp(1.0f,.48f,t);
            width*=1+.13f*Mathf.Sin(k*2.20f+seed*.5f);
            for(int j=0;j<n;j++){
                float a=j*6.28318530718f/n+.10f*k,rr=1+.13f*Mathf.Sin(j*2.9f+seed*.63f)+.065f*Mathf.Cos(k+j*1.7f);
                ring[k,j]=V(x+rx*width*rr*Mathf.Cos(a)+shift*t,bottom+height*t+.16f*Mathf.Sin(j*2.1f+seed),z+rz*width*rr*Mathf.Sin(a)+t*.35f*Mathf.Sin(seed));
            }
        }
        for(int k=0;k<levels-1;k++)for(int j=0;j<n;j++){
            int l=(j+1)%n;Color32 col=(k+seed)%4==0?NeedleDark:(k+seed)%4==1?ArchPale:NeedleFace;
            Face(ring[k,j],ring[k+1,j],ring[k+1,l],col);Face(ring[k,j],ring[k+1,l],ring[k,l],col);
        }
        Vector3 peak=V(x+shift,bottom+height+.30f,z+.35f*Mathf.Sin(seed));
        for(int j=0;j<n;j++)Face(peak,ring[levels-1,(j+1)%n],ring[levels-1,j],NeedleCap);
    }
    void VariedFarRocks(){
      // Deliberately change quantity, scale, side and silhouette as the train line advances.
      // Each position stays fully inside its own tile; broad ridge behind joins across ends.
      if(UsesSandstoneOutcrop(district))SandstoneOutcrop(-1,12.8f,9.3f+(district%3)*3.1f,3.0f+(district%4)*.24f,.40f+district*.71f);
      switch(district){
      case 0: RockNeedle(18.6f,16.0f,-2.62f,10.9f,5.3f,7.1f,2,false); RockNeedle(-29f,22f,-2.6f,15.2f,4.7f,6.1f,8,false);break;
      case 1: RockNeedle(-19.1f,18.3f,-2.62f,14.4f,6.1f,7.4f,4,false);break;
      case 2: RockNeedle(24.8f,23,-2.62f,13.3f,6.7f,5.5f,11,false);break;
      case 3: RockNeedle(16.1f,10.7f,-2.62f,12.6f,4.4f,5.4f,18,true); RockNeedle(25.2f,20.0f,-2.62f,16.8f,5.1f,6.4f,9,false);break;
      case 4: RockNeedle(-24.6f,16,-2.62f,18.3f,7.0f,9.2f,12,false);break;
      case 5: RockNeedle(25.0f,18.5f,-2.62f,13.4f,6.2f,7.4f,21,false);break;
      case 6: RockNeedle(-23.6f,15.0f,-2.62f,15.7f,5.0f,6.8f,6,true);break;
      case 7: RockNeedle(-19.3f,21.8f,-2.62f,12.5f,4.0f,6.1f,25,false);break;
      case 8: RockNeedle(22.8f,19.5f,-2.62f,17.4f,6.0f,7.1f,27,false);break;
      case 9: RockNeedle(26.0f,10.5f,-2.62f,17.1f,5.8f,5.9f,31,false);break;
      case 10: RockNeedle(-25.5f,16.2f,-2.62f,16.7f,7.5f,8.5f,34,false);break;
      default: RockNeedle(17.5f,15.2f,-2.62f,12.6f,4.4f,6.7f,40,true);break;
      }
    }
    Vector3 ArchPoint(float t,bool outer,bool rear){
        float a=t*Mathf.PI,sn=Mathf.Sin(a),cs=Mathf.Cos(a);
        // Both rock shoulders differ: the western buttress is wider; the inner slot
        // leans east at its crest, while the outer brow projects forward into the canyon.
        float rx=outer?(cs<0?12.4f:10.1f):(cs<0?6.35f:7.0f),ry=outer?16.8f:10.1f;
        float x=cs*rx+sn*(outer?-.52f:1.04f)+.41f*Mathf.Sin(a*3f)+(outer?.67f:.24f)*Mathf.Sin(a*9.6f);
        float y=-1.42f+sn*ry+sn*cs*(outer?-2.1f:1.38f)+(outer?1.06f:.47f)*Mathf.Sin(a*7f)*sn;
        float z=17.1f+(rear?2.45f:-2.70f)+(outer?.88f:-.36f)*Mathf.Sin(a*4.3f);
        if(!rear&&outer)z-=Mathf.Max(0f,-cs)*sn*1.6f; // projecting western overhang
        return V(x,y,z);
    }
    void RockQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){Face(a,b,c,col);Face(a,c,d,col);}
    void NaturalArch(){
        // A freestanding, naturally irregular load-bearing arch, open through its full depth.
        // Both rock buttresses are outside the 3.1m lane envelope; aperture height is ~8m+.
        int n=detailed?24:16;
        for(int i=0;i<n;i++){
          float a=i/(float)n,b=(i+1f)/n;Vector3 af=ArchPoint(a,false,false),bf=ArchPoint(b,false,false),of=ArchPoint(a,true,false),pf=ArchPoint(b,true,false),ar=ArchPoint(a,false,true),br=ArchPoint(b,false,true),orr=ArchPoint(a,true,true),pr=ArchPoint(b,true,true);
          // Real stepped strata on the visible front/rear surface, with one bevel band near the opening.
          float f0=.16f+.095f*Mathf.Sin(a*24f),f1=.16f+.095f*Mathf.Sin(b*24f);
          Vector3 mid0=Vector3.Lerp(af,of,f0)+V(0,0,-.12f),mid1=Vector3.Lerp(bf,pf,f1)+V(0,0,-.12f);
          Vector3 midR0=Vector3.Lerp(ar,orr,f0)+V(0,0,.12f),midR1=Vector3.Lerp(br,pr,f1)+V(0,0,.12f);
          float elevation=(of.y+pf.y)*.5f;
          Color32 col=elevation<4.2f?ArchRed:elevation<8f?C(0xca885e,41):elevation<12f?ArchPale:ArchTop;
          RockQuad(af,bf,mid1,mid0,elevation<7f?ArchRed:C(0xc18962,41));RockQuad(mid0,mid1,pf,of,col);
          RockQuad(ar,midR0,midR1,br,ArchRed);RockQuad(midR0,orr,pr,midR1,col);
          RockQuad(af,ar,br,bf,ArchDark);RockQuad(of,pf,pr,orr,ArchTop);
        }
        // Pedestal tongues connect the arch into the ground beyond the track without another arch repeat.
        RockNeedle(-10.6f,17.0f,-2.6f,5.1f,3.8f,4.1f,52,false);RockNeedle(10.3f,18.4f,-2.6f,5.5f,3.5f,4.3f,58,false);
        // Talus fragments break the otherwise clean arch footing; off-road only.
        RockNeedle(-6.40f,13.50f,-.5f,1.35f,.83f,.72f,88,false);
        RockNeedle(-7.23f,21.10f,-.52f,.96f,.71f,.55f,89,false);
        RockNeedle(6.41f,13.41f,-.52f,.86f,.72f,.60f,90,false);
        if(detailed)RockNeedle(8.13f,20.15f,-.55f,1.05f,.82f,.81f,91,false);
    }
    void NeedleGarden(){
        // Uneven bifurcated spires above a low saddle, arranged in a diagonal skyline.
        RockNeedle(11.9f,12.9f,-2.6f,16.8f,2.0f,2.8f,71,true);
        RockNeedle(15.7f,18.9f,-2.6f,22.0f,2.3f,2.9f,64,true);
        RockNeedle(19.2f,26.1f,-2.6f,19.4f,1.7f,2.4f,19,true);
        RockNeedle(10.3f,23.9f,-2.6f,10.1f,1.4f,1.9f,81,true);
        RockNeedle(-13.8f,9.7f,-2.6f,14.6f,3.1f,3.2f,23,true);
    }
    void LostAqueduct(){
        // Abandoned masonry aqueduct follows the left cliff, not the player path. Five
        // open off-road bays; arches are actual geometry rather than painted textures.
        const float x=-11.55f,depth=1.8f,baseY=-2.62f,spring=4.35f,span=5.1f,rz=2.16f,ry=3.12f;
        int n=detailed?16:10;
        for(int j=0;j<5;j++){
          float z=5.1f+j*span;
          Box(x,(baseY+spring)*.5f,z-span*.5f,depth,spring-baseY,.92f,AquaStone);
          Box(x,(baseY+spring)*.5f,z+span*.5f,depth,spring-baseY,.92f,AquaStone);
          Box(x,spring+.05f,z-span*.5f,depth+.22f,.19f,1.12f,AquaRim);
          for(int k=0;k<n;k++){
            float a=k*Mathf.PI/n,b=(k+1f)*Mathf.PI/n;
            float za=z+rz*Mathf.Cos(a),zb=z+rz*Mathf.Cos(b),ya=spring+ry*Mathf.Sin(a),yb=spring+ry*Mathf.Sin(b);
            float zao=z+(rz+.44f)*Mathf.Cos(a),zbo=z+(rz+.44f)*Mathf.Cos(b),yao=spring+(ry+.53f)*Mathf.Sin(a),ybo=spring+(ry+.53f)*Mathf.Sin(b);
            Vector3 al=V(x-depth*.5f,ya,za),bl=V(x-depth*.5f,yb,zb),ol=V(x-depth*.5f,yao,zao),pl=V(x-depth*.5f,ybo,zbo);
            Vector3 ar=V(x+depth*.5f,ya,za),br=V(x+depth*.5f,yb,zb),orr=V(x+depth*.5f,yao,zao),pr=V(x+depth*.5f,ybo,zbo);
            Color32 c=k%3==0?AquaRim:AquaStone;
            Quad(al,bl,pl,ol,c);Quad(ar,orr,pr,br,c);Quad(al,ar,br,bl,AquaRim);
            // Solid masonry spandrels: the top wall is supported, not a floating beam.
            Quad(ol,pl,V(x-depth*.5f,8.16f,zbo),V(x-depth*.5f,8.16f,zao),AquaStone);
            Quad(orr,V(x+depth*.5f,8.16f,zao),V(x+depth*.5f,8.16f,zbo),pr,AquaStone);
          }
          // Solid top wall above the arch ring, slightly varying weathering and a broken final parapet.
          Box(x,8.28f,z,depth,.24f,span,j%2==0?AquaStone:AquaRim);
          Box(x,8.48f,z,depth+.25f,.19f,span+.025f,AquaRim);
          if(j<4)Box(x,8.73f,z,depth+.15f,.31f,span,AquaStone);
          else Box(x,8.70f,z-.90f,depth+.18f,.24f,1.90f,AquaStone);
          if(detailed)for(int k=0;k<4;k++)Side(-1,x+.913f,8.27f,z-span*.37f+k*span*.24f,.035f,.17f,AquaRim);
        }
    }
    void UniqueCanyonSilhouettes(){
        int start=pos.Count,tris=indices.Count/3;
        switch(SilhouetteKind(district)){case 1:NaturalArch();break;case 2:NeedleGarden();break;case 3:LostAqueduct();break;}
        NewSilhouetteTriangles=indices.Count/3-tris;NewSilhouetteVertices=pos.Count-start;
    }
 }
}
