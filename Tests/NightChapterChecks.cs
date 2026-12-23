using System;
using UnityEngine;
using NeonExpress;
static class NightChapterChecks {
 static int count;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);count++;}
 static bool RGB(Color32 c,int hex,byte alpha=255)=>c.r==(byte)(hex>>16)&&c.g==(byte)(hex>>8)&&c.b==(byte)hex&&c.a==alpha;
 static int Main(){
  int[] countV=new int[3],countT=new int[3];
  for(int id=0;id<12;id++){
   var g=new DistrictGeometry(id);NightChapter chapter=DistrictGeometry.ChapterFor(id);
   Check((int)chapter==id/4,"three contiguous four-tile chapters");
   Check(DistrictGeometry.ChapterFor(id+12)==chapter&&DistrictGeometry.ChapterFor(id-12)==chapter,"floating origin chapter repetition");
   int stationLamp=0,stationRoof=0,plazaPink=0,plazaCyan=0,portWater=0,crane=0,portBridge=0;
   for(int i=0;i<g.pos.Count;i++){
    Vector3 p=g.pos[i];Color32 c=g.colors[i];
    Check(!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&
          !float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z),"finite vertex");
    if(RGB(c,0xffc88a)&&Math.Abs(p.x)<3.1f&&p.y>6.25f)stationLamp++;
    if(RGB(c,0x202c3b,0)&&Math.Abs(p.x)<3.1f&&p.y>7.5f)stationRoof++;
    if(RGB(c,0xf48bc0)&&Math.Abs(p.x)>4.4f&&p.y>2.5f)plazaPink++;
    if(RGB(c,0x4bd4e4)&&Math.Abs(p.x)>4.4f&&p.y>2.5f)plazaCyan++;
    if(RGB(c,0x183246,0)&&p.x<-4.9f&&Math.Abs(p.y+2.62f)<.001f)portWater++;
    if(RGB(c,0x72594e,0)&&p.x<-12&&p.y>10)crane++;
    if(RGB(c,0x82cddd)&&Math.Abs(p.x)<3.1f&&p.y>5.7f)portBridge++;
   }
   if(chapter==NightChapter.Station){
    Check(stationLamp>=16&&stationRoof>=16,"actual suspended warm lights and vault ceiling over track");
    Check(portWater==0&&crane==0&&plazaPink==0,"station does not masquerade as other chapter");
   }else if(chapter==NightChapter.Plaza){
    Check(plazaPink>=16&&plazaCyan>=16,"actual tall colorful transit blades");
    Check(stationRoof==0&&portWater==0&&crane==0,"plaza retains open urban view");
   }else{
    Check(portWater>=4&&crane>=16,"actual open water and high lattice cranes");
    Check(stationRoof==0&&plazaPink==0,"port not dense station/building chapter");
    if(id==8||id==10)Check(portBridge>=16,"actual illuminated overhead truss");
   }
   countV[(int)chapter]+=g.pos.Count;countT[(int)chapter]+=g.indices.Count/3;
  }
  for(int i=0;i<3;i++){
   Check(countV[i]<65535,"4-tile chapter vertex budget");
   Console.WriteLine(DistrictGeometry.ChapterName(4*i)+": "+countV[i]+" vertices / "+countT[i]+" triangles");
  }
  Console.WriteLine("PASS: "+count+" chapter, palette, authored silhouette and finite-geometry assertions; original DistrictChecks retains exact lane/winding audit.");
  return 0;
 }
}
