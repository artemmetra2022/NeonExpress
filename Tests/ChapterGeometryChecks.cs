using System;
using System.Collections.Generic;
using UnityEngine;
using NeonExpress;
static class ChapterGeometryChecks{
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static bool ColorIs(Color32 c,int hex,byte alpha){
  return c.r==(byte)(hex>>16)&&c.g==(byte)(hex>>8)&&c.b==(byte)hex&&c.a==alpha;
 }
 static bool HasCliffEdge(SolarDistrict g,float x,float y,float z){
  for(int i=0;i<g.pos.Count;i++){Vector3 p=g.pos[i];if(Math.Abs(p.x-x)<.0001f&&Math.Abs(p.y-y)<.0001f&&Math.Abs(p.z-z)<.0001f)return true;}
  return false;
 }
 static int Main(){
  int ultra=0,balanced=0,utri=0,btri=0,sea=0;
  int[] signatures={0,0,0};SolarDistrict priorCliff=null;
  for(int id=0;id<12;id++){
   CoastChapter chapter=SolarDistrict.ChapterOf(id);
   Check((int)chapter==id/4&&SolarDistrict.ChapterOf(id+12)==chapter&&SolarDistrict.ChapterOf(id-12)==chapter,"chapter ledger "+id);
   SolarDistrict U=new SolarDistrict(id,true),B=new SolarDistrict(id,false);
   Check(U.pos.Count<=65534&&B.pos.Count<=65534&&B.pos.Count<U.pos.Count,"mobile mesh budget/LOD "+id);
   ultra+=U.pos.Count;balanced+=B.pos.Count;utri+=U.indices.Count/3;btri+=B.indices.Count/3;
   foreach(SolarDistrict g in new[]{U,B}){
    Check(g.pos.Count>1000&&g.pos.Count==g.norm.Count&&g.pos.Count==g.colors.Count&&g.indices.Count%3==0,"streams "+id);
    int marina=0,botanical=0,viaduct=0,waves=0,overhead=0,marineMasts=0,greenRoof=0;
    bool[] deck=new bool[3];
    for(int q=0;q<g.pos.Count;q++){
     Color32 c=g.colors[q];Vector3 p=g.pos[q];
     if(ColorIs(c,0x9ca8a9,43)){marina++;if(p.x< -15&&p.y>4.3f)marineMasts++;}
     if(ColorIs(c,0x537a6d,43)){botanical++;if(p.x>12&&p.y>6.1f)greenRoof++;}
     if(ColorIs(c,0xe4ddca,40)){viaduct++;if(Math.Abs(p.x)<3.15f&&p.y>4.2f)overhead++;}
    }
    for(int i=0;i<g.indices.Count;i+=3){
     int a=g.indices[i],b=g.indices[i+1],c=g.indices[i+2];
     Check(a>=0&&b>=0&&c>=0&&a<g.pos.Count&&b<g.pos.Count&&c<g.pos.Count,"indices");
     Vector3 p=g.pos[a],q=g.pos[b],r=g.pos[c];
     Vector3 n=Vector3.Cross(q-p,r-p);
     Check(n.sqrMagnitude>1e-14f&&Vector3.Dot(n.normalized,g.norm[a])>.99f,"degenerate triangle or winding "+id);
     float lx=Math.Min(p.x,Math.Min(q.x,r.x)),hx=Math.Max(p.x,Math.Max(q.x,r.x)),ly=Math.Min(p.y,Math.Min(q.y,r.y)),hy=Math.Max(p.y,Math.Max(q.y,r.y));
     Check(hx<=-3.10f || lx>=3.10f || hy<=.021f || ly>=4.20f,"solid in lane clearance "+id);
     if(Math.Abs(ly)<.00001f&&Math.Abs(hy)<.00001f&&Math.Abs(p.z)+Math.Abs(q.z)+Math.Abs(r.z)>=32f&&g.norm[a].y>.99f)
      for(int lane=-1;lane<=1;lane++)if(lx<lane*2.25f&&hx>lane*2.25f)deck[lane+1]=true;
     if(g.colors[a].a==103){
      Check(Math.Abs(p.y+2.61f)<.0001f&&Math.Abs(q.y+2.61f)<.0001f&&Math.Abs(r.y+2.61f)<.0001f,"water datum "+id);
      Check(p.x< -8.8f&&q.x< -8.8f&&r.x< -8.8f&&g.norm[a].y>.99f,"water orientation and shoreline "+id);
      waves++;
     }
    }
    for(int i=0;i<3;i++)Check(deck[i],"missing lane "+id+"/"+i);
    Check(waves==6,"continuous 3-plane sea "+id);sea+=waves;
    if(chapter==CoastChapter.Harbour){
     Check(marina>300&&marineMasts>20&&botanical==0&&viaduct==0,"harbour real mast geometry "+id);
     signatures[0]+=marina;
    }else if(chapter==CoastChapter.Botanical){
     Check(botanical>650&&greenRoof>100&&marina==0&&viaduct==0,"greenhouse real roof ribs "+id);
     signatures[1]+=botanical;
    }else{
     Check(viaduct>800&&marina==0&&botanical==0,"viaduct actual structural arches "+id);
     if(id==8)Check(overhead>25,"central aqueduct over road");
     signatures[2]+=viaduct;
    }
   }
   if(chapter==CoastChapter.Viaduct){
    // Rocky terrain grid has exact shared edge heights on the chapter's internal boundaries.
    if(priorCliff!=null){
     int checks=0;
     foreach(Vector3 p in priorCliff.pos){
      if(Math.Abs(p.z-32f)>.0001f||p.x<6.015f)continue;
      float[] nodes={6.02f,10f,14.8f,21f,28.5f,38.4f,51f,69f};
      bool cliffNode=false;
      foreach(float x in nodes)if(Math.Abs(x-p.x)<.0001f){cliffNode=true;break;}
      if(!cliffNode)continue;
      Check(HasCliffEdge(U,p.x,p.y,0),"shared cliff edge "+(id-1)+"→"+id);
      checks++;
     }
     Check(checks>=8,"cliff edge count "+id);
    }
    priorCliff=U;
   }
   Console.WriteLine("Chapter "+chapter+" "+id+": "+U.pos.Count+"/"+B.pos.Count+" vertices, "+U.indices.Count/3+"/"+B.indices.Count/3+" triangles (Ultra/Balanced)");
  }
  Check(balanced<ultra*.92f,"meaningful Balanced geometry reduction");
  Console.WriteLine("PASS: 3 distinct chapter geometry signatures "+string.Join(",",signatures)+", 24 section meshes, 72 continuous lane decks, "+sea+" sea triangles, "+ultra+"/"+balanced+" vertices and "+utri+"/"+btri+" triangles (Ultra/Balanced), clear jump envelope and adjacent cliff seams.");
  return 0;
 }
}
